using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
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
    public static float Alea(int x, int y, int z, int seed) => (Hash(x, y, z, seed) & 0xffffff) / 16777215f;

    static float Grad(int ix, int iy, float dx, float dy, int seed)
    {
        uint a = Hash(ix, iy, seed) & 0xffff;
        return _cos[a] * dx + _sin[a] * dy;
    }
    // Les 65 536 directions possibles, une fois pour toutes.
    static readonly float[] _cos = Table(Mathf.Cos), _sin = Table(Mathf.Sin);
    static float[] Table(Func<float, float> f) { var t = new float[65536]; for (int i = 0; i < t.Length; i++) t[i] = f(i / 65535f * Mathf.Tau); return t; }

    /// <summary>Bruit de Perlin, environ -1 à 1.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static float Perlin(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
        float a = Mathf.Lerp(Grad(ix, iy, fx, fy, seed), Grad(ix + 1, iy, fx - 1, fy, seed), u);
        float b = Mathf.Lerp(Grad(ix, iy + 1, fx, fy - 1, seed), Grad(ix + 1, iy + 1, fx - 1, fy - 1, seed), u);
        return Mathf.Lerp(a, b, v) * 1.5f;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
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

    static uint Hash(int x, int y, int z, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683 + seed * 974634777);
            h = (h ^ (h >> 13)) * 1274126177u;
            h = (h ^ (h >> 15)) * 2246822519u;
            return h ^ (h >> 16);
        }
    }

    static float Grad(int x, int y, int z, float dx, float dy, float dz, int seed)
    {
        // Douze arêtes du cube (Perlin 2002).
        uint h = Hash(x, y, z, seed) & 15;
        float u = h < 8 ? dx : dy, v = h < 4 ? dy : h is 12 or 14 ? dx : dz;
        return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
    }

    // Ces fonctions servent des millions de fois dès la première seconde : on les compile pour de bon tout de suite. Au premier jet du
    // compilateur, chaque opération sur huit nombres serait un appel.

    /// <summary>Bruit de Perlin 3D, environ -1 à 1. Huit coins d'un coup quand le processeur le permet ; mêmes opérations, même résultat au bit près.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static float Perlin(Vector3 p, int seed)
    {
        if (!Vector256.IsHardwareAccelerated) return PerlinLent(p, seed);
        float gx = MathF.Floor(p.X), gy = MathF.Floor(p.Y), gz = MathF.Floor(p.Z); int ix = (int)gx, iy = (int)gy, iz = (int)gz;
        float fx = p.X - ix, fy = p.Y - iy, fz = p.Z - iz;
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10), w = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        unchecked
        {
            // Les huit coins du cube, x puis y puis z.
            var Cx = Vector256.Create(0, 1, 0, 1, 0, 1, 0, 1); var Cy = Vector256.Create(0, 0, 1, 1, 0, 0, 1, 1); var Cz = Vector256.Create(0, 0, 0, 0, 1, 1, 1, 1);
            var h = (Vector256.Create(ix * 374761393 + iy * 668265263 + iz * 1440662683 + seed * 974634777) + Cx * 374761393 + Cy * 668265263 + Cz * 1440662683).AsUInt32();
            h = (h ^ Vector256.ShiftRightLogical(h, 13)) * 1274126177u; h = (h ^ Vector256.ShiftRightLogical(h, 15)) * 2246822519u; h = (h ^ Vector256.ShiftRightLogical(h, 16)) & Vector256.Create(15u);
            var dx = Vector256.Create(fx) - Vector256.ConvertToSingle(Cx); var dy = Vector256.Create(fy) - Vector256.ConvertToSingle(Cy); var dz = Vector256.Create(fz) - Vector256.ConvertToSingle(Cz);
            var a = Vector256.ConditionalSelect(Vector256.LessThan(h, Vector256.Create(8u)).AsSingle(), dx, dy);
            var b = Vector256.ConditionalSelect(Vector256.LessThan(h, Vector256.Create(4u)).AsSingle(), dy, Vector256.ConditionalSelect(Vector256.Equals(h & Vector256.Create(13u), Vector256.Create(12u)).AsSingle(), dx, dz));
            a = (a.AsUInt32() ^ Vector256.ShiftLeft(h & Vector256.Create(1u), 31)).AsSingle(); b = (b.AsUInt32() ^ Vector256.ShiftLeft(h & Vector256.Create(2u), 30)).AsSingle();
            var g = a + b;
            // Les quatre arêtes en x, les deux en y, puis en z.
            float x0 = g[0] + (g[1] - g[0]) * u, x1 = g[2] + (g[3] - g[2]) * u, x2 = g[4] + (g[5] - g[4]) * u, x3 = g[6] + (g[7] - g[6]) * u;
            float y0 = x0 + (x1 - x0) * v, y1 = x2 + (x3 - x2) * v; return (y0 + (y1 - y0) * w) * 1.15f;
        }
    }

    static float PerlinLent(Vector3 p, int seed)
    {
        int ix = Mathf.FloorToInt(p.X), iy = Mathf.FloorToInt(p.Y), iz = Mathf.FloorToInt(p.Z);
        float fx = p.X - ix, fy = p.Y - iy, fz = p.Z - iz;
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10), w = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        float F(int k)
        {
            float z = fz - k; int q = iz + k;
            float a = Mathf.Lerp(Grad(ix, iy, q, fx, fy, z, seed), Grad(ix + 1, iy, q, fx - 1, fy, z, seed), u);
            float b = Mathf.Lerp(Grad(ix, iy + 1, q, fx, fy - 1, z, seed), Grad(ix + 1, iy + 1, q, fx - 1, fy - 1, z, seed), u);
            return Mathf.Lerp(a, b, v);
        }
        return Mathf.Lerp(F(0), F(1), w) * 1.15f;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static float Fbm(Vector3 p, int octaves, int seed)
    {
        float s = 0, amp = 0.5f, n = 0;
        for (int i = 0; i < octaves; i++) { s += Perlin(p, seed + i * 17) * amp; n += amp; amp *= 0.5f; p *= 2.03f; }
        return s / n;
    }

    public static float Lisse(float a, float b, float x)
    {
        float t = Mathf.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
