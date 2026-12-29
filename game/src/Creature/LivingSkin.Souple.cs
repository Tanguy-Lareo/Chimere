using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Chairs souples (queue ondulante, bras de poulpe) pendant un geste du builder. La peau continue n'existe pas alors, et ces chairs sont
/// d'un seul bloc sur une file d'os : sans squelette, elles resteraient raides dans leur pose de modèle pendant que l'on tourne l'anneau.
/// Chacune reçoit donc son petit squelette, avec la même répartition d'os que la peau finale. Le nœud de la pièce ne change pas :
/// surbrillance, sélection et peinture d'aperçu marchent comme pour les autres pièces.
/// </summary>
public partial class LivingSkin
{
    readonly List<(Node3D chair, Group g, int b0, int n)> _files = new();
    readonly List<(MeshInstance3D chair, Transform3D repos, Skeleton3D os, int b0, int n)> _souples = new();
    static readonly Dictionary<ulong, ArrayMesh> _habilles = new();   // le même modèle ressert à chaque image du geste

    /// <summary>Oublie les modèles habillés pour le geste (changement de scène).</summary>
    public static void Oublie() => _habilles.Clear();

    void Assouplit()
    {
        foreach (var (noeud, g, b0, n) in _files)
        {
            if (noeud is not MeshInstance3D { Mesh: ArrayMesh nu } chair) continue;
            var repos = Rel(chair); ulong id = nu.GetInstanceId();
            if (_habilles.Count > 64) _habilles.Clear();
            if (!_habilles.TryGetValue(id, out var habille)) _habilles[id] = habille = Habille(nu, repos, g, b0, n);
            var os = new Skeleton3D { Name = "SqueletteSouple" }; var skin = new Skin();
            for (int i = 0; i < n; i++) { os.AddBone($"os{i}"); skin.AddBind(i, Transform3D.Identity); }
            chair.AddChild(os); chair.Mesh = habille; chair.Skin = skin; chair.Skeleton = chair.GetPathTo(os); chair.ExtraCullMargin = 1.5f;
            _souples.Add((chair, repos, os, b0, n));
        }
    }

    /// <summary>Le même maillage, chaque sommet lié aux deux os voisins de sa file.</summary>
    static ArrayMesh Habille(ArrayMesh nu, Transform3D repos, Group g, int b0, int n)
    {
        var res = new ArrayMesh();
        for (int s = 0; s < nu.GetSurfaceCount(); s++)
        {
            var a = nu.SurfaceGetArrays(s); var p = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); var ob = new int[4 * p.Length]; var ow = new float[4 * p.Length];
            Parallel.For(0, p.Length, i =>
            {
                var m = _tmp ??= new Mix(); m.Clear(); g.Base(repos * p[i], 1f, m);
                for (int k = 0; k < m.N && k < 4; k++) (ob[4 * i + k], ow[4 * i + k]) = (m.I[k] - b0, m.W[k]);
                if (m.N == 0) ow[4 * i] = 1f;
            });
            a[(int)Godot.Mesh.ArrayType.Bones] = ob; a[(int)Godot.Mesh.ArrayType.Weights] = ow;
            bool vivante = a[(int)Godot.Mesh.ArrayType.Custom0].VariantType != Variant.Type.Nil;
            if (vivante) res.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a, null, null, SoftNormals.RestFormat); else res.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a);
            res.SurfaceSetMaterial(s, nu.SurfaceGetMaterial(s));
        }
        return res;
    }

    /// <summary>Pose des chairs souples : celle de leurs os, vue depuis la pièce qui les porte.</summary>
    void PoseSouples()
    {
        foreach (var (chair, repos, os, b0, n) in _souples)
        {
            var vers = Rel(chair).AffineInverse();
            for (int i = 0; i < n; i++) os.SetBonePose(i, vers * _bones[b0 + i].Now * repos);
        }
    }
}
