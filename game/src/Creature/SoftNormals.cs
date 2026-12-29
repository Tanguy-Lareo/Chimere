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
    public static float Skin = 0.93f, Hard = 0.60f, Robe = 0.30f, Poil = 0.15f;
    const float CosFold = 0.42f;   // ≈ 65°

    static readonly Dictionary<string, ArrayMesh> _cache = new();
    /// <summary>Oublie les modèles adoucis (changement de scène) : la créature suivante n'adoucit que les siens.</summary>
    public static void Oublie() => _cache.Clear();

    /// <summary>
    /// Matière d'une surface, d'après le nom du matériau du .glb. « Peau » : teinte de la créature modulée par le
    /// modèle. « Robe » : chair aux couleurs d'origine de l'animal. « Poil » : mèches, écailles, duvet posés, jamais
    /// soudés. « Plume » : grandes plumes plates (ailes, queue, collerette), comme « Poil » mais presque sans liseré. « Dur » : cornes, griffes, dents, yeux. Les numéros sont lus par le shader de peau (CUSTOM1.w).
    /// </summary>
    public enum Matter { Hard = 0, Peau = 1, Robe = 2, Poil = 3, Plume = 4 }

    public static Matter MatterOf(Mesh m, int surface)
    {
        string n = m.SurfaceGetMaterial(surface)?.ResourceName ?? "";
        return n.StartsWith("Dur") ? Matter.Hard : n.StartsWith("Robe") ? Matter.Robe : n.StartsWith("Poil") ? Matter.Poil : n.StartsWith("Plume") ? Matter.Plume : Matter.Peau;
    }

    public static float SoftOf(Matter k) => k switch { Matter.Hard => Hard, Matter.Robe => Robe, Matter.Poil or Matter.Plume => Poil, _ => Skin };

    public static readonly Mesh.ArrayFormat RestFormat = (Mesh.ArrayFormat)(((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)
        | ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift));

    /// <summary>Nom sous lequel un maillage se retrouve d'un assemblage à l'autre : son fichier, ou celui qu'on lui a donné après l'avoir déformé.</summary>
    public static string Cle(Mesh m) => m.ResourcePath is { Length: > 0 } f ? f : m.HasMeta("cle") ? m.GetMeta("cle").AsString() : "";
    public static Mesh Nomme(Mesh m, string cle) { m.SetMeta("cle", cle); return m; }

    public static void Apply(IEnumerable<MeshInstance3D> meshes)
    {
        // Lecture et écriture des maillages ici ; le calcul, indépendant pour chacun, est réparti sur les cœurs.
        var todo = new List<(MeshInstance3D mi, Mesh src, Data[] data)>();
        var twins = new List<(MeshInstance3D mi, string path)>();
        foreach (var mi in meshes)
        {
            if (mi.Mesh == null) continue;
            string path = Cle(mi.Mesh);   // vide pour un raccord ou un corps plié : maillage unique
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
                if (data[s].Kind is Matter.Robe or Matter.Poil or Matter.Plume)
                {
                    // Aperçu d'une pièce seule : le shader lit la matière au même endroit que sur la peau continue.
                    var c0 = new float[data[s].P.Length * 4]; var c1 = new float[c0.Length];
                    for (int i = 0; i < data[s].P.Length; i++)
                    {
                        var (p, n) = (data[s].P[i], data[s].N[i]);
                        (c0[4 * i], c0[4 * i + 1], c0[4 * i + 2]) = (p.X, p.Y, p.Z);
                        (c1[4 * i], c1[4 * i + 1], c1[4 * i + 2], c1[4 * i + 3]) = (n.X, n.Y, n.Z, (float)data[s].Kind);
                    }
                    arr[(int)Mesh.ArrayType.Custom0] = c0; arr[(int)Mesh.ArrayType.Custom1] = c1;
                    res.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, RestFormat);
                }
                else res.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
                res.SurfaceSetMaterial(s, src.SurfaceGetMaterial(s));
            }
            if (Cle(src) is { Length: > 0 } cle) _cache[cle] = res;
            mi.Mesh = res;
        }
        foreach (var (mi, path) in twins) mi.Mesh = _cache[path];
    }

    /// <summary>Une surface : coins des triangles, normales d'entrée (par coin) puis de sortie, couleurs.</summary>
    class Data { public Vector3[] P, N; public Color[] C; public float Soft; public float[] SoftAt; public Matter Kind; }

    /// <summary>Normales adoucies d'une liste de triangles (faces avant dans le sens horaire).</summary>
    /// <param name="softAt">Douceur par facette ; sinon la même partout.</param>
    public static Vector3[] Of(Vector3[] p, float soft, float[] softAt = null)
    {
        var d = new Data { P = p, N = new Vector3[p.Length], Soft = soft, SoftAt = softAt };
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
        var kind = MatterOf(m, s);
        var d = new Data { P = v, N = nr, C = col, Kind = kind, Soft = SoftOf(kind) };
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
            on[c] = sum.LengthSquared() > 1e-10f ? fn.Lerp(sum.Normalized(), data.SoftAt?[c / 3] ?? data.Soft).Normalized() : fn;
        }
        data.N = on;
    }
}
