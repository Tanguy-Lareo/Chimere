using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>
/// Pour chaque case d'une grille posée sur la sphère, les seules régions, lieux et sentiers qui peuvent compter en un de ses points.
/// La liste est large, jamais juste : on calcule moins, on trouve exactement la même chose. L'ordre d'origine est gardé, car les
/// sommes de nombres à virgule en dépendent.
/// </summary>
public class Voisinages
{
    const int G = 28; readonly int[][] _l = new int[6 * G * G][];

    /// <param name="touche">Rend, pour un centre de case et sa portée (corde, sur une sphère de rayon 1), les numéros à garder.</param>
    public Voisinages(Func<Vector3, float, List<int>> touche)
    {
        for (int f = 0; f < 6; f++) for (int i = 0; i < G; i++) for (int j = 0; j < G; j++)
        {
            Vector3 P(float a, float b) { float u = a / G * 2 - 1, v = b / G * 2 - 1; return Sens(f, u, v).Normalized(); }
            var c = P(i + 0.5f, j + 0.5f); float r = 0; for (int k = 0; k < 4; k++) r = Mathf.Max(r, c.DistanceTo(P(i + (k & 1), j + (k >> 1))));
            _l[(f * G + i) * G + j] = touche(c, r * 1.01f + 1e-4f).ToArray();
        }
    }

    static Vector3 Sens(int f, float u, float v) => f switch { 0 => new(1, u, v), 1 => new(-1, u, v), 2 => new(u, 1, v), 3 => new(u, -1, v), 4 => new(u, v, 1), _ => new(u, v, -1) };

    public int[] En(Vector3 d)
    {
        float x = MathF.Abs(d.X), y = MathF.Abs(d.Y), z = MathF.Abs(d.Z), u, v; int f;
        if (x >= y && x >= z) { f = d.X > 0 ? 0 : 1; u = d.Y / x; v = d.Z / x; } else if (y >= z) { f = d.Y > 0 ? 2 : 3; u = d.X / y; v = d.Z / y; } else { f = d.Z > 0 ? 4 : 5; u = d.X / z; v = d.Y / z; }
        int i = Math.Clamp((int)((u + 1) * 0.5f * G), 0, G - 1), j = Math.Clamp((int)((v + 1) * 0.5f * G), 0, G - 1); return _l[(f * G + i) * G + j];
    }
}
