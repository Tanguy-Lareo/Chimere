using System.Linq;
using Godot;

namespace Chimere.Creatures;

public partial class LivingSkin
{
    /// <summary>
    /// Voile en étoile : chaque point suit les deux nervures qui l'encadrent, et sur chacune les deux os voisins. Au centre, la toile tient à la pièce.
    /// </summary>
    void Tisse(Voile v)
    {
        int m = v.Nerfs.Length, b0 = _bones.Count; var inv = Rel(v.Piece).AffineInverse(); _bones.Add(new Bone { Node = v.Piece, BindInv = inv });
        // Rangées par azimut ; rayon de chaque articulation, à plat.
        var l = v.Nerfs.OrderBy(n => Mathf.Atan2(n.Vers.X, n.Vers.Z)).ToArray(); var az = l.Select(n => Mathf.Atan2(n.Vers.X, n.Vers.Z)).ToArray(); var r = new float[m][];
        for (int k = 0; k < m; k++)
        {
            r[k] = new float[4]; var p = Vector3.Zero;
            for (int i = 0; i < 4; i++) { p += l[k].Os[i].Position; r[k][i] = new Vector2(p.X, p.Z).Length(); if (i < 3) _bones.Add(new Bone { Node = l[k].Os[i], BindInv = Rel(l[k].Os[i]).AffineInverse() }); }
        }
        var g = new Group
        {
            Rigid = false,
            Base = (x, w, o) =>
            {
                var q = inv * x; float a = Mathf.Atan2(q.X, q.Z), d = new Vector2(q.X, q.Z).Length(); int k = m - 1; while (k > 0 && az[k] > a) k--;
                if (a < az[0]) { k = m - 1; a += Mathf.Tau; }
                int k2 = (k + 1) % m; float s = Mathf.Clamp((a - az[k]) / Mathf.Max(1e-4f, k2 == 0 ? az[0] + Mathf.Tau - az[k] : az[k2] - az[k]), 0f, 1f);
                float R(int i) => Mathf.Lerp(r[k][i], r[k2][i], s);
                float pris = Mathf.SmoothStep(0.55f * R(0), 1.25f * R(0), d); if (pris < 1f) o.Add(b0, w * (1f - pris)); if (pris <= 0f) return;
                // Passage d'un os au suivant autour de l'articulation, sur un tiers de leur longueur.
                float e1 = 0.17f * (R(2) - R(0)), e2 = 0.17f * (R(3) - R(1)), un = Mathf.SmoothStep(R(1) - e1, R(1) + e1, d), deux = Mathf.SmoothStep(R(2) - e2, R(2) + e2, d);
                float w0 = 1f - un, w1 = un * (1f - deux), w2 = un * deux;
                foreach (var (n, p) in new[] { (k, 1f - s), (k2, s) }) { float f = w * pris * p; o.Add(b0 + 1 + 3 * n, f * w0); o.Add(b0 + 2 + 3 * n, f * w1); o.Add(b0 + 3 + 3 * n, f * w2); }
            },
        };
        _groups[v.Toile] = g; _files.Add((v.Toile, g, b0, 1 + 3 * m));   // le geste du builder l'habille comme une queue souple
    }
}
