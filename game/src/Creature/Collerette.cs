using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Collerette de plumes d'un cou de vautour, posée sur un autre corps que le sien. Un poitrail large avalerait le cou et sa
/// collerette : elle remonte jusqu'où le cou sort du corps et s'élargit à la section du corps à cet endroit. Calcul pur.
/// </summary>
public static class Collerette
{
    const int Rayons = 20;

    /// <param name="plumes">Triangles des plumes, déplacés sur place (espace créature).</param>
    /// <param name="corps">Triangles de chair du corps qui reçoit le cou.</param>
    /// <param name="bas">Racine du cou.</param>
    /// <param name="haut">Racine de la tête.</param>
    public static void Pose(Vector3[] plumes, Vector3[] corps, Vector3 bas, Vector3 haut)
    {
        var axe = haut - bas; float longueur = axe.Length();
        if (longueur < 0.02f || plumes.Length == 0 || corps.Length == 0) return;
        axe /= longueur;
        float Le(Vector3 p) => (p - bas).Dot(axe);
        Vector3 Hors(Vector3 p) => p - bas - axe * Le(p);

        // Racine d'une plume : son point le plus proche de l'axe du cou.
        var brins = LivingSkin.Pieces(plumes);
        var racines = brins.Select(b => b.SelectMany(t => new[] { plumes[3 * t], plumes[3 * t + 1], plumes[3 * t + 2] }).MinBy(p => Hors(p).LengthSquared())).ToArray();
        float r0 = racines.Average(p => Hors(p).Length()), s0 = racines.Average(Le);
        if (r0 < 0.005f) return;

        var u = axe.Cross(Vector3.Right); u = (u.LengthSquared() > 1e-4f ? u : axe.Cross(Vector3.Up)).Normalized();
        var v = axe.Cross(u);
        float[] Section(float s)
        {
            var o = bas + axe * s; var d = new float[Rayons];
            for (int k = 0; k < Rayons; k++)
            {
                float a = Mathf.Tau * k / Rayons; var dir = u * Mathf.Cos(a) + v * Mathf.Sin(a); float loin = 0; int fois = 0;
                for (int t = 0; t + 2 < corps.Length; t += 3) { float x = Touche(o, dir, corps[t], corps[t + 1], corps[t + 2]); if (x > 0) { loin = Mathf.Max(loin, x); fois++; } }
                d[k] = fois % 2 == 1 ? loin : 0;     // 0 : le cou est à l'air de ce côté
            }
            return d;
        }

        // Monter tant que le corps déborde de la collerette ; s'arrêter avant de coiffer la tête.
        float cran = longueur * 0.08f, limite = Mathf.Max(s0, longueur * 0.78f), s1 = s0; var sec = Section(s1);
        while (s1 < limite && sec.Average() > 1.9f * r0) { s1 = Mathf.Min(limite, s1 + cran); sec = Section(s1); }
        for (int k = 0; k < Rayons; k++) sec[k] = Mathf.Clamp(sec[k], r0, 1.9f * r0);
        for (int tour = 0; tour < 2; tour++) sec = sec.Select((x, k) => (sec[(k + Rayons - 1) % Rayons] + 2 * x + sec[(k + 1) % Rayons]) / 4).ToArray();

        for (int i = 0; i < brins.Count; i++)
        {
            var racine = racines[i]; var h = Hors(racine); float r = h.Length(); if (r < 1e-4f) continue;
            float a = Mathf.PosMod(Mathf.Atan2(h.Dot(v), h.Dot(u)) / Mathf.Tau * Rayons, Rayons); int k0 = (int)a % Rayons;
            float large = Mathf.Lerp(sec[k0], sec[(k0 + 1) % Rayons], a - (int)a) / r0;
            var ou = racine + axe * (s1 - s0) + h * (large - 1f); float taille = Mathf.Lerp(1f, large, 0.6f);
            foreach (int t in brins[i]) for (int j = 0; j < 3; j++) plumes[3 * t + j] = ou + (plumes[3 * t + j] - racine) * taille;
        }
    }

    /// <summary>Distance d'un rayon à un triangle, ou 0 s'il le manque.</summary>
    internal static float Touche(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 e1 = b - a, e2 = c - a, h = d.Cross(e2); float det = e1.Dot(h);
        if (Mathf.Abs(det) < 1e-12f) return 0;
        var s = o - a; float x = s.Dot(h) / det; if (x < 0 || x > 1) return 0;
        var q = s.Cross(e1); float y = d.Dot(q) / det; if (y < 0 || x + y > 1) return 0;
        return Mathf.Max(0, e2.Dot(q) / det);
    }
}
