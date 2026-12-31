using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Mêle deux robes autour de leur raccord. Un cerf à tête de bison ne change pas de couleur au ras du cou : des facettes et des
/// mèches de l'un remontent chez l'autre, de plus en plus rares. Calcul pur, sans appel au moteur.
/// </summary>
public static class Robes
{
    /// <summary>Une surface à couleurs franches : trois coins par facette. « Vert » : sommets soudés, communs aux deux côtés d'un raccord.</summary>
    public record Pan(string Cle, string Animal, bool Poil, Vector3[] P, Color[] C, int[] Vert);

    public static void Mele(List<Pan> pans)
    {
        var chairs = pans.Where(p => !p.Poil && p.Vert != null).ToList(); bool cou = chairs.Any(p => p.Cle == Core.Slots.Cou);
        for (int i = 0; i < chairs.Count; i++)
            for (int j = i + 1; j < chairs.Count; j++)
            {
                var (a, b) = (chairs[i], chairs[j]); if (a.Animal == b.Animal || a.Cle == b.Cle) continue;
                // Le raccord : les sommets que les deux chairs partagent.
                var ici = new Dictionary<int, Vector3>(); for (int k = 0; k < a.Vert.Length; k++) ici[a.Vert[k]] = a.P[k];
                var raccord = b.Vert.Distinct().Where(ici.ContainsKey).Select(v => ici[v]).ToArray(); if (raccord.Length < 4) continue;
                var centre = raccord.Aggregate(Vector3.Zero, (s, p) => s + p) / raccord.Length;
                float portee = Mathf.Clamp(raccord.Average(p => p.DistanceTo(centre)) * 1.25f, 0.05f, 0.38f);
                // Une tête renversée qui touche l'épaule n'y est pas attachée : le cou les sépare, et leurs robes se rencontrent sans se mêler.
                if (cou && (a.Cle, b.Cle) is (Core.Slots.Tete, not Core.Slots.Cou) or (not Core.Slots.Cou, Core.Slots.Tete)) portee = Mathf.Min(portee, 0.05f);
                var chezA = Echantillon(pans, a.Cle, raccord, portee); var chezB = Echantillon(pans, b.Cle, raccord, portee); if (chezA.Count == 0 || chezB.Count == 0) continue;
                float chezLuiA = Mathf.Min(Portee(a.Cle, portee), 0.42f * Etendue(pans, a.Cle, raccord)), chezLuiB = Mathf.Min(Portee(b.Cle, portee), 0.42f * Etendue(pans, b.Cle, raccord));
                foreach (var p in pans) if (p.Cle == a.Cle) Teinte(p, raccord, Collerette(p) ? portee : chezLuiA, chezB); else if (p.Cle == b.Cle) Teinte(p, raccord, Collerette(p) ? portee : chezLuiB, chezA);
            }
    }

    static bool Collerette(Pan p) => p.Poil && p.Cle == Core.Slots.Tete;

    static float Loin(Vector3 p, Vector3[] l) { float d = float.MaxValue; foreach (var q in l) d = Mathf.Min(d, p.DistanceSquaredTo(q)); return Mathf.Sqrt(d); }

    /// <summary>Une hanche étrangère prend la robe du flanc jusqu'au haut de la cuisse.</summary>
    static float Portee(string cle, float portee) => Core.Slots.Membres.Any(cle.StartsWith) ? 1.5f * portee : portee;

    /// <summary>Jusqu'où va une pièce depuis le raccord : une petite tête sur une grosse encolure ne se laisse pas repeindre tout entière.</summary>
    static float Etendue(List<Pan> pans, string cle, Vector3[] raccord)
    {
        float d = 0f; foreach (var p in pans) if (p.Cle == cle && !p.Poil) for (int t = 0; t < p.P.Length; t += 9) d = Mathf.Max(d, Loin(p.P[t], raccord)); return d;
    }

    static List<(Vector3 p, Color c)> Echantillon(List<Pan> pans, string cle, Vector3[] raccord, float portee)
    {
        var l = new List<(Vector3, Color)>();
        foreach (var p in pans) if (p.Cle == cle) for (int t = 0; t < p.P.Length; t += 3) { var m = (p.P[t] + p.P[t + 1] + p.P[t + 2]) / 3; if (Loin(m, raccord) < portee) l.Add((m, p.C[t])); }
        return l;
    }

    static void Teinte(Pan pan, Vector3[] raccord, float portee, List<(Vector3 p, Color c)> voisins)
    {
        // Un visage garde ses traits : le mélange s'arrête à la nuque et à la gorge. La collerette, elle, prend la couleur de l'encolure qu'elle recouvre.
        if (pan.Cle == Core.Slots.Tete) portee *= pan.Poil ? 1.2f : 0.6f;
        // Une mèche change de couleur d'un bloc ; la chair, facette par facette.
        var blocs = pan.Poil ? LivingSkin.Pieces(pan.P) : Enumerable.Range(0, pan.P.Length / 3).Select(t => new[] { t }).ToList();
        foreach (var b in blocs)
        {
            var m = Vector3.Zero; foreach (int t in b) m += pan.P[3 * t] + pan.P[3 * t + 1] + pan.P[3 * t + 2]; m /= 3 * b.Length;
            float d = Loin(m, raccord); if (d >= portee) continue;
            float w = 1f - d / portee; w = w * w * (3 - 2 * w); float sort = Hasard(m);
            // Au raccord même, moitié-moitié ; plus loin, quelques facettes seulement, et une teinte à peine glissée.
            float part = sort < 0.5f * w ? Mathf.Clamp(1.15f * w, 0.5f * w, 0.8f) : 0.5f * w;   // loin du raccord, une facette glissée se devine : franche, elle ferait une tache
            // Teinte d'en face : moyenne des facettes les plus proches, pour ne pas ramasser une tache isolée.
            float sr = 0, sg = 0, sb = 0, sp = 0; foreach (var (q, c) in voisins) { float e = 1f / (0.0004f + q.DistanceSquaredTo(m)); e *= e * e; sr += c.R * e; sg += c.G * e; sb += c.B * e; sp += e; }
            var autre = new Color(sr / sp, sg / sp, sb / sp);
            foreach (int t in b) for (int k = 0; k < 3; k++) { var c = pan.C[3 * t + k]; pan.C[3 * t + k] = c.Lerp(autre, part) with { A = c.A }; }
        }
    }

    static float Hasard(Vector3 p) { float s = Mathf.Sin(p.X * 127.1f + p.Y * 311.7f + p.Z * 74.7f) * 43758.547f; return s - Mathf.Floor(s); }
}
