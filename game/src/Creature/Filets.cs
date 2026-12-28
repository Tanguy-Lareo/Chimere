using System.Collections.Generic;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Filets des artworks : un trait clair sur les arêtes saillantes de la peau, un trait d'ombre au fond des plis.
/// Réservé aux facettes de « Robe » qui le demandent (alpha 0,6, posé par `filets` dans atelier.py) : cuir et écailles, pas
/// le pelage. Calculé sur la peau soudée, donc juste jusque dans les jonctions. Le shader trace les traits d'après UV et UV2.
/// </summary>
public static class Filets
{
    const float Marque = 0.6f;
    const float Vive = 0.9925f, Nette = 0.94f, Pli = 0.90f;   // cosinus : arête (7°), arête d'une facette recoupée (20°), pli (26°)

    static bool Voulu((int tag, bool flat, Color color) s) => s.flat && (Mathf.Abs(s.color.A - Marque) < 0.06f || Cuirasse(s.color.A));
    /// <summary>Alpha des plaques rigides (hippocampe) : cernées elles aussi, et soudées entre elles sans congé.</summary>
    public static bool Cuirasse(float alpha) => Mathf.Abs(alpha - 0.8f) < 0.06f;

    /// <summary>Par coin de triangle : distance aux trois côtés (UV.x, UV.y, UV2.x) et côtés à tracer (UV2.y, six bits).</summary>
    public static (Vector2[] uv, Vector2[] uv2) De(SkinWelder.Result r)
    {
        int n = r.T.Count;
        var uv = new Vector2[n * 3]; var uv2 = new Vector2[n * 3];
        var bord = new Dictionary<(int, int), (int tri, int cote)>(n * 2);
        var normale = new Vector3[n]; var trait = new int[n];
        for (int t = 0; t < n; t++)
        {
            var q = r.T[t];
            if (!Voulu(r.Src[q.src])) continue;
            Vector3 a = r.P[q.a], b = r.P[q.b], c = r.P[q.c];
            normale[t] = (c - a).Cross(b - a).Normalized();
            for (int j = 0; j < 3; j++)
            {
                var (u, v) = j == 0 ? (q.b, q.c) : j == 1 ? (q.c, q.a) : (q.a, q.b);   // côté opposé au coin j
                var k = u < v ? (u, v) : (v, u);
                if (!bord.TryGetValue(k, out var o)) { bord[k] = (t, j); continue; }
                float d = normale[t].Dot(normale[o.tri]);
                var autre = r.T[o.tri]; int coin = o.cote == 0 ? autre.a : o.cote == 1 ? autre.b : autre.c;
                bool creux = normale[t].Dot(r.P[coin] - r.P[u]) > 0;
                int bit = creux ? d < Pli ? 8 : 0 : d < (autre.src == q.src ? Nette : Vive) ? 1 : 0;
                if (bit == 0) continue;
                trait[t] |= bit << j; trait[o.tri] |= bit << o.cote;
            }
        }
        for (int t = 0; t < n; t++)
        {
            if (trait[t] == 0) continue;
            var q = r.T[t];
            Vector3 a = r.P[q.a], b = r.P[q.b], c = r.P[q.c];
            float aire = (b - a).Cross(c - a).Length();
            float H(Vector3 x, Vector3 y) => aire / Mathf.Max(x.DistanceTo(y), 1e-6f);
            uv[3 * t] = new Vector2(H(b, c), 0); uv[3 * t + 1] = new Vector2(0, H(c, a));
            uv2[3 * t] = uv2[3 * t + 1] = new Vector2(0, trait[t]); uv2[3 * t + 2] = new Vector2(H(a, b), trait[t]);
        }
        return (uv, uv2);
    }
}
