using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Adoucit le low poly : la forme garde ses facettes, mais la lumière glisse de l'une à l'autre au lieu de
/// casser net. Chaque coin mêle la normale de sa facette et celle, lissée, de ses voisines. Les vrais plis
/// (bord d'oreille, paupière, lèvre) restent francs : une voisine trop inclinée n'est pas comptée.
/// </summary>
public static class SoftNormals
{
    /// <summary>0 = facettes taillées net, 1 = surface entièrement lisse.</summary>
    public static float Skin = 0.93f, Hard = 0.60f;
    const float CosFold = 0.42f;   // ≈ 65°

    static readonly Dictionary<string, ArrayMesh> _cache = new();

    public static void Apply(IEnumerable<MeshInstance3D> meshes)
    {
        // Lecture et écriture des maillages ici ; le calcul, indépendant pour chacun, est réparti sur les cœurs.
        var todo = new List<(MeshInstance3D mi, Mesh src, Data[] data)>();
        var twins = new List<(MeshInstance3D mi, string path)>();
        foreach (var mi in meshes)
        {
            if (mi.Mesh == null) continue;
            string path = mi.Mesh.ResourcePath;   // vide pour un raccord ou un corps plié : maillage unique
            if (!string.IsNullOrEmpty(path))
            {
                twins.Add((mi, path));
                if (!_cache.TryAdd(path, null)) continue;
            }
            var data = new Data[mi.Mesh.GetSurfaceCount()];
            for (int s = 0; s < data.Length; s++) data[s] = Read(mi.Mesh, s);
            todo.Add((mi, mi.Mesh, data));
        }
        Parallel.ForEach(todo.SelectMany(t => t.data), Soften);
        foreach (var (mi, src, data) in todo)
        {
            var res = new ArrayMesh();
            for (int s = 0; s < data.Length; s++)
            {
                var arr = new Godot.Collections.Array();
                arr.Resize((int)Mesh.ArrayType.Max);
                arr[(int)Mesh.ArrayType.Vertex] = data[s].P;
                arr[(int)Mesh.ArrayType.Normal] = data[s].N;
                if (data[s].C != null) arr[(int)Mesh.ArrayType.Color] = data[s].C;
                res.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
                res.SurfaceSetMaterial(s, src.SurfaceGetMaterial(s));
            }
            if (!string.IsNullOrEmpty(src.ResourcePath)) _cache[src.ResourcePath] = res;
            mi.Mesh = res;
        }
        foreach (var (mi, path) in twins) mi.Mesh = _cache[path];
    }

    /// <summary>Une surface : coins des triangles, normales d'entrée (par coin) puis de sortie, couleurs.</summary>
    class Data { public Vector3[] P, N; public Color[] C; public float Soft; }

    /// <summary>Normales adoucies d'une liste de triangles (faces avant dans le sens horaire).</summary>
    public static Vector3[] Of(Vector3[] p, bool hard)
    {
        var d = new Data { P = p, N = new Vector3[p.Length], Soft = hard ? Hard : Skin };
        for (int t = 0; t + 2 < p.Length; t += 3) d.N[t] = d.N[t + 1] = d.N[t + 2] = (p[t + 2] - p[t]).Cross(p[t + 1] - p[t]);
        Soften(d);
        return d.N;
    }

    static Data Read(Mesh m, int s)
    {
        var a = m.SurfaceGetArrays(s);
        var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var nr = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var col = a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Color].AsColorArray();
        var d = new Data { P = v, N = nr, C = col, Soft = (m.SurfaceGetMaterial(s)?.ResourceName ?? "").StartsWith("Dur") ? Hard : Skin };
        if (a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil) return d;
        var idx = a[(int)Mesh.ArrayType.Index].AsInt32Array();
        d.P = new Vector3[idx.Length]; d.N = new Vector3[idx.Length]; d.C = col != null ? new Color[idx.Length] : null;
        for (int i = 0; i < idx.Length; i++) { d.P[i] = v[idx[i]]; d.N[i] = nr[idx[i]]; if (col != null) d.C[i] = col[idx[i]]; }
        return d;
    }

    static Vector3I Key(Vector3 p) => new(Mathf.RoundToInt(p.X * 4000f), Mathf.RoundToInt(p.Y * 4000f), Mathf.RoundToInt(p.Z * 4000f));

    static void Soften(Data data)
    {
        var p = data.P;
        int count = p.Length / 3 * 3;
        var on = new Vector3[p.Length];
        var face = new Vector3[count / 3];     // normale unitaire de la facette
        var corner = new float[count];         // poids du coin : la place que la facette prend autour du point
        var around = new Dictionary<Vector3I, int>(count / 4);
        var next = new int[count];             // coins au même endroit, chaînés
        var keys = new Vector3I[count];
        for (int t = 0; t < count; t += 3)
        {
            var given = data.N[t] + data.N[t + 1] + data.N[t + 2];
            var fn = (p[t + 1] - p[t]).Cross(p[t + 2] - p[t]);
            fn = fn.LengthSquared() > 1e-16f ? fn.Normalized() : given.Normalized();
            face[t / 3] = fn.Dot(given) < 0 ? -fn : fn;
            for (int j = 0; j < 3; j++)
            {
                int c = t + j;
                corner[c] = (p[t + (j + 1) % 3] - p[c]).AngleTo(p[t + (j + 2) % 3] - p[c]);
                var key = keys[c] = Key(p[c]);
                next[c] = around.TryGetValue(key, out int first) ? first : -1;
                around[key] = c;
            }
        }
        for (int c = 0; c < count; c++)
        {
            var fn = face[c / 3];
            var sum = Vector3.Zero;
            for (int o = around[keys[c]]; o >= 0; o = next[o])
            {
                var n = face[o / 3];
                float d = n.Dot(fn);
                if (d > CosFold) sum += n * corner[o] * Mathf.Min(1f, (d - CosFold) * 5f);
            }
            on[c] = sum.LengthSquared() > 1e-10f ? fn.Lerp(sum.Normalized(), data.Soft).Normalized() : fn;
        }
        data.N = on;
    }
}
