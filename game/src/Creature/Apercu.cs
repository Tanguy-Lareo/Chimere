using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Peinture pendant un réglage à la souris. La peau continue n'existe pas alors : chaque pièce, montrée telle quelle, prend par
/// facette la teinte de la facette la plus proche de la toile d'avant le geste. La peinture ne clignote donc pas quand on tourne une patte.
/// </summary>
public static class Apercu
{
    static Toile _modele;
    /// <summary>Toile de la dernière peau soudée ; nulle si la bête n'est pas peinte.</summary>
    public static Toile Modele { get => _modele; set { _modele = value; _codes.Clear(); _maillages.Clear(); } }
    static readonly Dictionary<string, float[]> _codes = new();         // par pièce, maillage et surface : ne change pas pendant le geste
    static readonly Dictionary<string, ArrayMesh> _maillages = new();   // pièces rigides : le maillage entier ressert

    public static void Peins(Creature c, float dos)
    {
        if (_modele == null) return; var g = new Gabarit(c, dos);
        foreach (var (cle, piece) in c.Parts)
        {
            if (!g.Reperes.TryGetValue(cle, out var r)) continue; int rang = 0;
            foreach (var mi in SeamFuser.OwnMeshes(piece))
            {
                string nom = $"{cle}|{r.Id}|{rang++}"; bool plie = r.Courbe; if (!plie && _maillages.TryGetValue(nom, out var deja)) { mi.Mesh = deja; continue; }
                var src = mi.Mesh; var res = new ArrayMesh(); var vers = PartValidator.RelativeTransform(mi, c);
                for (int s = 0; s < src.GetSurfaceCount(); s++)
                {
                    var a = src.SurfaceGetArrays(s); var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); bool index = a[(int)Mesh.ArrayType.Index].VariantType != Variant.Type.Nil;
                    if (!index)
                    {
                        if (!_codes.TryGetValue($"{nom}|{s}", out var code)) { code = new float[p.Length / 3]; Parallel.For(0, code.Length, k => code[k] = _modele.Code(cle, r.Local(vers * ((p[3 * k] + p[3 * k + 1] + p[3 * k + 2]) / 3)))); _codes[$"{nom}|{s}"] = code; }
                        bool vivante = a[(int)Mesh.ArrayType.Custom0].VariantType != Variant.Type.Nil; var c0 = vivante ? a[(int)Mesh.ArrayType.Custom0].AsFloat32Array() : new float[4 * p.Length];
                        for (int i = 0; i < p.Length; i++) { if (!vivante) (c0[4 * i], c0[4 * i + 1], c0[4 * i + 2]) = (p[i].X, p[i].Y, p[i].Z); c0[4 * i + 3] = i / 3 < code.Length ? code[i / 3] : 0; }
                        a[(int)Mesh.ArrayType.Custom0] = c0;
                        res.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, vivante ? SoftNormals.RestFormat : (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
                    }
                    else res.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
                    res.SurfaceSetMaterial(s, src.SurfaceGetMaterial(s));
                }
                mi.Mesh = res; if (!plie) _maillages[nom] = res;
            }
        }
    }
}
