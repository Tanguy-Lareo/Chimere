using Godot;

namespace Chimere.World;

/// <summary>Bruit de gradient 2D déterministe, en C# pur (rapide, sans appel moteur).</summary>
public static class Bruit
{
    static uint Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 974634777);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }

    /// <summary>Aléa stable d'une cellule, 0 à 1.</summary>
    public static float Alea(int x, int y, int seed) => (Hash(x, y, seed) & 0xffffff) / 16777215f;

    static float Grad(int ix, int iy, float dx, float dy, int seed)
    {
        float a = (Hash(ix, iy, seed) & 0xffff) / 65535f * Mathf.Tau;
        return Mathf.Cos(a) * dx + Mathf.Sin(a) * dy;
    }

    /// <summary>Bruit de Perlin, environ -1 à 1.</summary>
    public static float Perlin(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
        float a = Mathf.Lerp(Grad(ix, iy, fx, fy, seed), Grad(ix + 1, iy, fx - 1, fy, seed), u);
        float b = Mathf.Lerp(Grad(ix, iy + 1, fx, fy - 1, seed), Grad(ix + 1, iy + 1, fx - 1, fy - 1, seed), u);
        return Mathf.Lerp(a, b, v) * 1.5f;
    }

    public static float Fbm(float x, float y, int octaves, int seed)
    {
        float s = 0, amp = 0.5f, n = 0;
        for (int i = 0; i < octaves; i++)
        {
            s += Perlin(x, y, seed + i * 17) * amp;
            n += amp; amp *= 0.5f; x *= 2.03f; y *= 2.03f;
        }
        return s / n;
    }

    public static float Lisse(float a, float b, float x)
    {
        float t = Mathf.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
