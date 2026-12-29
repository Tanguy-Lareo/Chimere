using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

public static partial class CreatureAssembler
{
    /// <summary>Distance du dernier triangle percé par une visée ; 0 si elle n'en touche aucun.</summary>
    static float Vise(Vector3[] tri, Vector3 o, Vector3 dir)
    {
        float loin = 0; for (int t = 0; t + 2 < tri.Length; t += 3) loin = Mathf.Max(loin, Collerette.Touche(o, dir, tri[t], tri[t + 1], tri[t + 2])); return loin;
    }

    const int Larg = 14, Long_ = 44;
    static readonly System.Collections.Generic.Dictionary<string, (float[] h, float x, float z0, float dz)> _dos = new();

    /// <summary>Hauteur du dos d'un animal au-dessus de sa ligne, relevée une fois sur une grille. NaN hors du corps.</summary>
    static System.Func<float, float, float> Relief(string animal, Vector3[] c)
    {
        if (!_dos.TryGetValue(animal, out var g))
        {
            float x1 = c.Max(v => v.X), z0 = c.Min(v => v.Z), z1 = c.Max(v => v.Z); g = (new float[Larg * Long_], x1 / (Larg - 1), z0, (z1 - z0) / (Long_ - 1)); var h = g.h;
            System.Threading.Tasks.Parallel.For(0, h.Length, i => { float d = Vise(c, new Vector3(i / Long_ * g.x, -5f, g.z0 + i % Long_ * g.dz), Vector3.Up); h[i] = d > 0 ? d - 5f : float.NaN; });
            _dos[animal] = g;
        }
        return (x, z) =>
        {
            float u = Mathf.Abs(x) / g.x, v = (z - g.z0) / g.dz; if (u > Larg - 1 || v < 0 || v > Long_ - 1) return float.NaN;
            int i = Mathf.Min((int)u, Larg - 2), j = Mathf.Min((int)v, Long_ - 2); float a = g.h[i * Long_ + j], b = g.h[i * Long_ + j + 1], p = g.h[(i + 1) * Long_ + j], q = g.h[(i + 1) * Long_ + j + 1];
            if (float.IsNaN(a + b)) return float.NaN; if (float.IsNaN(p + q)) (p, q) = (a, b);
            return Mathf.Lerp(Mathf.Lerp(a, b, v - j), Mathf.Lerp(p, q, v - j), u - i);
        };
    }

    /// <summary>
    /// Vessie sur un dos qui n'est pas le sien, ou à une autre taille : son pied épouse l'échine du porteur et se resserre à sa largeur, l'outre garde
    /// son ampleur. Une petite bête en porte une énorme par un col étroit, pas comme un chapeau.
    /// </summary>
    static void AssoitVessie(Node3D inst, PartDef def, PartDef corps, float taille)
    {
        if (corps == null || corps.Animal == def.Animal && Mathf.IsEqualApprox(taille, 1f) || inst.FindChild("Vessie*", true, false) == null) return;
        if (CorpsNatif(def.Animal) is not { } sien || CorpsNatif(corps.Animal) is not { } hote) return;
        float e = Mathf.Snapped(taille, 0.02f); int n = 0; string cle = $"pied {corps.Animal} {e:0.00}";
        // Demi-largeur du dos, au tiers de la hauteur du tronc.
        float Large(Vector3[] c, float h) { if (float.IsNaN(h)) return 0.15f; float b = 5f - Vise(c, new Vector3(0, 5f, 0), Vector3.Down); float l = Vise(c, new Vector3(0, h - 0.30f * Mathf.Max(0.05f, h - b), 0), Vector3.Right); return l > 0.01f ? l : 0.15f; }
        float fx = 0, fz = 0, milieu = 0; System.Func<float, float, float> ici = null, la = null;
        foreach (var m in SeamFuser.OwnMeshes(inst).ToList())
        {
            var k = (def.Id, cle, n++); if (_fitted.TryGetValue(k, out var deja)) { m.Mesh = deja; continue; }
            if (fx == 0)
            {
                ici = Relief(def.Animal, sien.chair); la = Relief(corps.Animal, hote.chair);
                fx = Mathf.Clamp(Large(hote.chair, la(0, 0)) / (Large(sien.chair, ici(0, 0)) * e), 0.16f, 1.25f); fz = Mathf.Clamp(Mathf.Abs(hote.cou.Z - hote.queue.Z) / (Mathf.Abs(sien.cou.Z - sien.queue.Z) * e), 0.22f, 1.15f);
                milieu = la(0, 0); if (float.IsNaN(milieu)) milieu = 0;
            }
            var xf = PartValidator.RelativeTransform(m, inst); var inv = xf.AffineInverse();
            m.Mesh = _fitted[k] = (ArrayMesh)SoftNormals.Nomme(SpineCurve.Warp(m.Mesh, p =>
            {
                var v = xf * p; float peau = ici(v.X, v.Z); if (float.IsNaN(peau)) peau = ici(0, Mathf.Clamp(v.Z, -0.35f, 0.35f)); if (float.IsNaN(peau)) peau = 0;
                float d = v.Y - peau, t = Mathf.SmoothStep(0.03f, 0.24f, v.Y - 0.35f * peau), x = v.X * Mathf.Lerp(fx, 1f, t), z = v.Z * Mathf.Lerp(fz, 1f, t);
                float sol = la(x * e, z * e); if (float.IsNaN(sol)) sol = la(0, z * e); if (float.IsNaN(sol)) sol = milieu;
                return inv * new Vector3(x, Mathf.Lerp(sol / e + Mathf.Clamp(d, -0.06f, 1f) * Mathf.Min(1f, 1.4f / e), v.Y + milieu / e, t), z);
            }), $"{SoftNormals.Cle(m.Mesh)}|{k}");
        }
    }
}
