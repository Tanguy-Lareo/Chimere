using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Ce qui pousse, s'incruste et gît sous la mer, généré par code. L'alpha d'une algue dit combien elle flotte.</summary>
public static partial class Modeles
{
    static readonly Color Epave = new(0.60f, 0.585f, 0.52f);

    /// <summary>Lame souple en trois pans : pincée à l'attache, large au milieu, en pointe au bout.</summary>
    static void Ruban(Facettes f, Vector3 o, Vector3 dir, Vector3 cote, float l, float large, Color c, float jeu0 = 0.15f, float retombe = 0.25f)
    {
        var a = o + dir * l * 0.34f; var b = o + dir * l * 0.70f - Vector3.Up * l * retombe * 0.35f; var t = o + dir * l - Vector3.Up * l * retombe; var pli = dir.Cross(cote).Normalized() * large * 0.18f;
        Color K(float v, float j) => new(c.R * v, c.G * v, c.B * v, j);
        var c0 = K(0.62f, jeu0); var c1 = K(0.88f, Mathf.Lerp(jeu0, 1, 0.35f)); var c2 = K(1.05f, Mathf.Lerp(jeu0, 1, 0.7f)); var c3 = K(1.22f, 1f);
        Vector3 a1 = a - cote * large * 0.5f + pli, a2 = a + cote * large * 0.5f + pli, b1 = b - cote * large * 0.42f - pli, b2 = b + cote * large * 0.42f - pli;
        if (!f.Seul(() => { f.Tri(o, a1, a2, c0, c1, c1); f.Tri(a1, b1, b2, c1, c2, c2); f.Tri(a1, b2, a2, c1, c2, c1); f.Tri(b1, t, b2, c2, c3, c2); })) return;
        // De loin : un cerf-volant, puis un seul pan.
        Vector3 k1 = a.Lerp(b, 0.4f) - cote * large * 0.52f, k2 = a.Lerp(b, 0.4f) + cote * large * 0.52f; f.Moyen.Tri(o, k1, k2, c0, c1, c1); f.Moyen.Tri(k1, t, k2, c1, c3, c1);
        f.Loin.Tri(o, b - cote * large * 0.62f, t + cote * large * 0.3f, c0, c2, c3);
    }

    /// <summary>Varech géant : des tiges de seize mètres accrochées à la roche, garnies de lames jusqu'à la surface.</summary>
    public static Facettes Varech(int graine, float h, Color col)
    {
        var rng = new Random(graine); var f = new Facettes(); var tige = Facettes.Nuance(col, 0.55f) with { A = 0 };
        for (int i = 0; i < 5; i++) { float a = i * 1.2566f + rng.R(-0.3f, 0.3f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); f.Tube(new[] { Vector3.Up * 0.35f, d * 0.28f + Vector3.Up * 0.12f, d * 0.55f - Vector3.Up * 0.2f }, new[] { 0.09f, 0.06f, 0f }, 3, Facettes.Nuance(tige, 0.8f), rng); }
        int n = 2 + graine % 2;
        for (int s = 0; s < n; s++)
        {
            const int k = 8; float a0 = s * Mathf.Tau / n + rng.R(-0.5f, 0.5f), hs = h * (s == 0 ? 1f : rng.R(0.62f, 0.95f)), ecart = rng.R(0.7f, 1.9f), tour = rng.R(1.8f, 4.2f); var pts = new Vector3[k + 1]; var ra = new float[k + 1];
            for (int i = 0; i <= k; i++) { float t = i / (float)k; pts[i] = new Vector3(Mathf.Cos(a0 + t * tour) * ecart * t, 0.1f + t * hs, Mathf.Sin(a0 + t * tour) * ecart * t); ra[i] = Mathf.Lerp(0.052f, 0.022f, t); }
            f.Tube(pts, ra, 3, tige, rng, 0.1f);
            int lames = (int)(hs * 1.9f);
            for (int i = 0; i < lames; i++)
            {
                float t = 0.10f + 0.90f * Mathf.Pow((i + rng.R(0.2f, 0.8f)) / lames, 0.72f), x = t * k; int j = Mathf.Min((int)x, k - 1); var o = pts[j].Lerp(pts[j + 1], x - j); float a = i * 2.4f + rng.R(-0.5f, 0.5f), l = rng.R(1.5f, 2.9f) * (0.60f + 0.65f * t);
                var d = new Vector3(Mathf.Cos(a), rng.R(0.1f, 0.75f), Mathf.Sin(a)).Normalized(); var cote = d.Cross(Vector3.Up).Normalized().Lerp(Vector3.Up, rng.R(0.1f, 0.6f)).Normalized(); Ruban(f, o, d, cote, l, rng.R(0.17f, 0.30f), Facettes.Nuance(col, rng.R(0.7f, 1.2f)), 0.15f, rng.R(0.25f, 0.75f));
            }
        }
        return f;
    }

    /// <summary>Touffe d'algues basses : larges lanières couchées par le courant.</summary>
    public static Facettes AlgueBasse(int graine, Color col, float h, float large)
    {
        var rng = new Random(graine); var f = new Facettes(); int n = 7 + graine % 4;
        for (int i = 0; i < n; i++) { float a = i * 2.4f + rng.R(-0.4f, 0.4f); var d = new Vector3(Mathf.Cos(a) * 0.55f, rng.R(0.7f, 1.5f), Mathf.Sin(a) * 0.55f).Normalized(); Ruban(f, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rng.R(0f, 0.12f) * h - Vector3.Up * 0.04f, d, d.Cross(Vector3.Up).Normalized(), h * rng.R(0.6f, 1.15f), large * rng.R(0.7f, 1.2f), Facettes.Nuance(col, rng.R(0.7f, 1.2f)), 0.1f, 0.12f); }
        return f;
    }

    /// <summary>Touffe d'herbes marines : longues feuilles étroites.</summary>
    public static Facettes HerbeMarine(int graine, int n, float h, float etale, float large)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < n; i++)
        {
            float a = rng.R(0, Mathf.Tau), r = Mathf.Sqrt((float)rng.NextDouble()) * etale, b = rng.R(0, Mathf.Tau), l = h * rng.R(0.55f, 1.15f), t = rng.R(0.75f, 1.2f); var o = new Vector3(Mathf.Cos(a) * r, -0.05f, Mathf.Sin(a) * r); var c = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * large * 0.5f; var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * l * rng.R(0.05f, 0.3f);
            Color K(float v, float j) => new(v * t, v * t, v * t, j); var m = o + Vector3.Up * l * 0.55f + p * 0.35f;
            if (!f.Seul(() => { f.Tri(o - c, m - c, m + c, K(0.45f, 0), K(0.85f, 0.4f), K(0.85f, 0.4f)); f.Tri(o - c, m + c, o + c, K(0.45f, 0), K(0.85f, 0.4f), K(0.45f, 0)); f.Tri(m - c, o + Vector3.Up * l + p, m + c, K(0.85f, 0.4f), K(1.2f, 1f), K(0.85f, 0.4f)); })) continue;
            f.Moyen.Tri(o - c * 1.4f, o + Vector3.Up * l + p, o + c * 1.4f, K(0.5f, 0), K(1.15f, 1f), K(0.5f, 0)); if (i % 2 == 0) f.Loin.Tri(o - c * 2.4f, o + Vector3.Up * l + p, o + c * 2.4f, K(0.5f, 0), K(1.15f, 1f), K(0.5f, 0));
        }
        return f;
    }

    /// <summary>Corail en doigts : une poignée de moignons serrés, peu coûteux, à semer par centaines.</summary>
    public static Facettes CorailDoigts(int graine, Color col)
    {
        var rng = new Random(graine); var f = new Facettes(); int n = 9 + graine % 4;
        for (int i = 0; i < n; i++) { float a = i * 2.4f + rng.R(-0.3f, 0.3f), d = 0.075f * Mathf.Sqrt(i), h = rng.R(0.20f, 0.42f), r = rng.R(0.055f, 0.085f); var o = new Vector3(Mathf.Cos(a) * d, -0.08f, Mathf.Sin(a) * d); var t = o + new Vector3(Mathf.Cos(a) * h * 0.34f, h, Mathf.Sin(a) * h * 0.34f); f.Tube(new[] { o, o.Lerp(t, 0.6f), t }, new[] { r, r * 0.9f, r * 0.45f }, 3, Facettes.Nuance(col, rng.R(0.75f, 1.2f)), rng, 0.15f); }
        return f;
    }

    /// <summary>Corail en table : un pied, un ou deux plateaux irréguliers, l'ombre dessous.</summary>
    public static Facettes CorailTable(int graine, Color col)
    {
        var rng = new Random(graine); var f = new Facettes();
        void Plateau(Vector3 c, float r)
        {
            const int n = 11; var ex = new Vector3[n]; var mi = new Vector3[n]; var so = new Vector3[n]; float pa = rng.R(-0.10f, 0.10f), pb = rng.R(-0.10f, 0.10f);
            for (int i = 0; i < n; i++) { float a = i * Mathf.Tau / n, q = r * rng.R(0.82f, 1.14f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); ex[i] = c + d * q + Vector3.Up * (r * 0.10f + d.X * r * pa + d.Z * r * pb); mi[i] = c + d * q * 0.55f + Vector3.Up * (rng.R(0f, 0.05f) * r + (d.X * pa + d.Z * pb) * r * 0.55f); so[i] = c + d * q * 0.93f - Vector3.Up * r * (0.02f - d.X * pa - d.Z * pb); }
            var bas = c - Vector3.Up * r * 0.30f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; var o = c - Vector3.Up * r; float v = rng.R(0.85f, 1.12f);
                f.TriDehors(c, mi[i], mi[j], o, Facettes.Nuance(col, v * 0.92f)); f.TriDehors(mi[i], ex[i], ex[j], o, Facettes.Nuance(col, v)); f.TriDehors(mi[i], ex[j], mi[j], o, Facettes.Nuance(col, v * 1.06f));
                f.TriDehors(ex[i], so[i], so[j], c, Facettes.Nuance(col, 1.35f)); f.TriDehors(ex[i], so[j], ex[j], c, Facettes.Nuance(col, 1.25f)); f.TriDehors(so[i], so[j], bas, c + Vector3.Up * r, Facettes.Nuance(col, 0.42f));
            }
        }
        f.Tube(new[] { new Vector3(0, -0.3f, 0), new Vector3(0.03f, 0.30f, 0), new Vector3(0, 0.62f, 0) }, new[] { 0.30f, 0.17f, 0.24f }, 6, Facettes.Nuance(col, 0.55f), rng);
        Plateau(new Vector3(0, 0.66f, 0), 1f); if (graine % 3 != 0) { float a = rng.R(0, 6.28f); var p = new Vector3(Mathf.Cos(a) * 0.5f, 1.02f, Mathf.Sin(a) * 0.5f); f.Tube(new[] { p - Vector3.Up * 0.42f, p }, new[] { 0.12f, 0.15f }, 5, Facettes.Nuance(col, 0.6f), rng); Plateau(p, 0.55f); }
        return f;
    }

    /// <summary>Gorgone : un éventail de nervures dans un seul plan, tourné en travers du courant.</summary>
    public static Facettes Gorgone(int graine, Color col)
    {
        var rng = new Random(graine); var f = new Facettes();
        void Trait(Vector3 a, Vector3 b, float ra, float rb, float ja, float jb, float v)
        {
            var c = (b - a).Cross(Vector3.Back).Normalized(); Color K(float j) => new(col.R * v, col.G * v, col.B * v, j);
            f.Tri(a - c * ra, b - c * rb, b + c * rb, K(ja), K(jb), K(jb)); f.Tri(a - c * ra, b + c * rb, a + c * ra, K(ja), K(jb), K(ja));
        }
        void Rame(Vector3 p, float angle, float l, float r, int niv, float j)
        {
            var q = p + new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), rng.R(-0.06f, 0.06f)) * l; Trait(p, q, r, r * 0.7f, j, j + 0.12f, rng.R(0.8f, 1.2f)); if (niv == 0) return;
            for (int i = 0; i < 3; i++) Rame(p.Lerp(q, 0.45f + 0.275f * i), angle + (i - 1) * 0.42f + rng.R(-0.16f, 0.16f) + (i == 2 ? 0.1f : -0.05f), l * rng.R(0.62f, 0.78f), r * 0.66f, niv - 1, j + 0.12f);
        }
        Rame(new Vector3(0, -0.08f, 0), 0, 0.42f, 0.042f, 3, 0f); Rame(new Vector3(0, 0.1f, 0), 0.75f, 0.36f, 0.032f, 2, 0f); Rame(new Vector3(0, 0.1f, 0), -0.75f, 0.36f, 0.032f, 2, 0f);
        return f;
    }

    /// <summary>Éponges en tuyaux, creuses et sombres à l'intérieur.</summary>
    public static Facettes Eponge(int graine, Color col)
    {
        var rng = new Random(graine); var f = new Facettes(); int n = 3 + graine % 4;
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f, d = i == 0 ? 0 : 0.22f + 0.05f * i, h = rng.R(0.5f, 1.15f), r = rng.R(0.11f, 0.17f); var p = new Vector3(Mathf.Cos(a) * d, -0.1f, Mathf.Sin(a) * d); var haut = p + new Vector3(Mathf.Cos(a) * 0.12f, h, Mathf.Sin(a) * 0.12f); var c = Facettes.Nuance(col, rng.R(0.82f, 1.12f)); int avant = f.C.Count;
            f.Tube(new[] { p, p.Lerp(haut, 0.5f), haut }, new[] { r * 0.7f, r, r * 1.18f }, 7, c, rng, 0.08f);
            // Le couvercle du tube devient l'ouverture : noire.
            for (int q = f.C.Count - 21; q < f.C.Count; q++) f.C[q] = Facettes.Nuance(col, 0.12f);
            if (f.Moyen != null) for (int q = 0; q < 5; q++) for (int s = 0; s < 3; s++) f.Moyen.C[^(1 + q * 9 + s)] = Facettes.Nuance(col, 0.12f);
        }
        return f;
    }

    /// <summary>Arche de roche, percée par la mer.</summary>
    public static Facettes ArcheMarine(int graine, float large, float haut, Color gris)
    {
        var rng = new Random(graine); var f = new Facettes(); const int n = 10; var p = new Vector3[n + 1]; var r = new float[n + 1]; float biais = rng.R(-0.3f, 0.3f);
        for (int i = 0; i <= n; i++) { float t = i / (float)n, a = Mathf.Pi * t, bord = Mathf.Abs(t - 0.5f) * 2; p[i] = new Vector3(-Mathf.Cos(a) * large * 0.5f + rng.R(-0.4f, 0.4f), Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), 0.75f) * haut - (i is 0 or n ? 6.5f : 0) + rng.R(-0.4f, 0.4f), Mathf.Sin(a * 2) * large * biais * 0.3f + rng.R(-0.5f, 0.5f)); r[i] = large * Mathf.Lerp(0.105f, 0.23f, bord * bord) * rng.R(0.85f, 1.15f); }
        f.Tube(p, r, 8, gris, rng, 0.24f, 0.16f);
        for (int i = 0; i < 5; i++) { float a = rng.R(0, 6.28f); f.Ajoute(Rocher(graine + i, new Vector3(1, 0.7f, 0.8f), 12, gris).Forme, new Transform3D(new Basis(Vector3.Up, a).Scaled(Vector3.One * large * rng.R(0.10f, 0.24f)), new Vector3((i % 2 * 2 - 1) * large * rng.R(0.35f, 0.75f), -0.2f, rng.R(-0.3f, 0.3f) * large))); }
        return f;
    }

    /// <summary>Aiguille de roche rongée, plus large au milieu qu'au pied.</summary>
    public static Facettes AiguilleMarine(int graine, float r, float h, Color gris)
    {
        var rng = new Random(graine); var f = new Facettes(); const int n = 6; var p = new Vector3[n + 1]; var ra = new float[n + 1]; var d = new Vector3(rng.R(-0.25f, 0.25f), 0, rng.R(-0.25f, 0.25f));
        for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = d * h * t * t + new Vector3(rng.R(-0.2f, 0.2f) * r, t * h - (i == 0 ? 2.5f : 0), rng.R(-0.2f, 0.2f) * r); ra[i] = r * Mathf.Lerp(1.05f, 0.30f, Mathf.Pow(t, 1.4f)) * rng.R(0.78f, 1.22f); }
        f.Tube(p, ra, 8, gris, rng, 0.24f, 0.16f); return f;
    }

    /// <summary>Cheminée noire : concrétions de soufre et de fer, une gorge rougeoyante.</summary>
    public static ModelePlante Fumeur(int graine, float h)
    {
        var rng = new Random(graine); var m = new ModelePlante { RayonTronc = h * 0.16f, HauteurTronc = h * 0.9f }; var noir = new Color(0.115f, 0.10f, 0.095f); int n = 2 + graine % 3;
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.2f + rng.R(0, 1), d = i == 0 ? 0 : h * rng.R(0.12f, 0.2f), l = h * (i == 0 ? 1f : rng.R(0.35f, 0.75f)), r = h * rng.R(0.085f, 0.12f); var o = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); const int k = 6; var p = new Vector3[k]; var ra = new float[k];
            for (int j = 0; j < k; j++) { float t = j / (k - 1f); p[j] = o + new Vector3(rng.R(-0.05f, 0.05f) * h, t * l - (j == 0 ? 0.6f : 0), rng.R(-0.05f, 0.05f) * h); ra[j] = r * Mathf.Lerp(1.5f, 0.62f, t) * rng.R(0.75f, 1.3f); }
            m.Bois.Tube(p, ra, 7, Facettes.Nuance(noir, rng.R(0.8f, 1.25f)), rng, 0.25f, 0.35f);
            var g = p[^1] + Vector3.Up * 0.03f; float rg = ra[^1] * 0.62f; for (int j = 0; j < 6; j++) { float b = j * 1.0472f, c = b + 1.0472f; m.Lueur.TriDehors(g, g + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * rg, g + new Vector3(Mathf.Cos(c), 0, Mathf.Sin(c)) * rg, g - Vector3.Up, new Color(1f, 0.42f, 0.12f, 0.1f)); }
            for (int j = 0; j < 7; j++) { float b = rng.R(0, 6.28f), y = rng.R(0.1f, 0.8f); var q = o + new Vector3(Mathf.Cos(b) * r * 0.75f, y * l, Mathf.Sin(b) * r * 0.75f); m.Bois.Tube(new[] { q, q + new Vector3(Mathf.Cos(b), rng.R(0.1f, 0.9f), Mathf.Sin(b)) * h * 0.07f }, new[] { h * 0.028f, 0f }, 4, j % 3 == 0 ? new Color(0.34f, 0.28f, 0.11f) : new Color(0.19f, 0.12f, 0.085f), rng); }
        }
        return m;
    }

    /// <summary>Vers géants : tuyaux blancs, panaches rouges.</summary>
    public static Facettes VersTubes(int graine)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2.4f, d = 0.10f * Mathf.Sqrt(i), h = rng.R(0.5f, 1.25f); var o = new Vector3(Mathf.Cos(a) * d, -0.05f, Mathf.Sin(a) * d); var t = o + new Vector3(Mathf.Cos(a) * 0.25f * h, h, Mathf.Sin(a) * 0.25f * h);
            f.Tube(new[] { o, o.Lerp(t, 0.5f) + Vector3.Up * 0.05f, t }, new[] { 0.035f, 0.03f, 0.034f }, 4, new Color(0.62f, 0.60f, 0.54f, 0.1f), rng, 0.1f);
            for (int k = 0; k < 4; k++) { float b = a + k * 1.57f; var e = new Vector3(Mathf.Cos(b), 1.6f, Mathf.Sin(b)).Normalized(); Ruban(f, t, e, e.Cross(Vector3.Up).Normalized(), 0.26f, 0.09f, new Color(0.60f, 0.07f, 0.06f), 0.3f); }
        }
        return f;
    }

    /// <summary>Lanterne des abysses : une tige courbe, une ampoule froide au bout.</summary>
    public static ModelePlante Lanterne(int graine, Color lueur)
    {
        var rng = new Random(graine); var m = new ModelePlante(); int n = 1 + graine % 3;
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.2f + rng.R(0, 1), h = rng.R(0.9f, 2.1f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = new[] { d * 0.05f - Vector3.Up * 0.1f, d * 0.12f + Vector3.Up * h * 0.55f, d * 0.40f + Vector3.Up * h, d * 0.75f + Vector3.Up * h * 0.92f };
            m.Bois.Tube(p, new[] { 0.055f, 0.035f, 0.024f, 0.014f }, 4, new Color(0.13f, 0.12f, 0.15f), rng);
            var c = p[3] - Vector3.Up * 0.14f; float r = rng.R(0.07f, 0.13f); m.Lueur.Enveloppe(new[] { c + Vector3.Up * r * 1.3f, c - Vector3.Up * r * 1.7f, c + Vector3.Right * r, c + Vector3.Left * r, c + Vector3.Back * r, c + Vector3.Forward * r }, (_, nn) => Facettes.Nuance(lueur, 0.8f + 0.3f * nn.Y) with { A = 0f });
            for (int k = 0; k < 4; k++) { float t = 0.25f + 0.18f * k; var q = p[1].Lerp(p[2], t); m.Lueur.Enveloppe(new[] { q + Vector3.Up * 0.03f, q - Vector3.Up * 0.03f, q + Vector3.Right * 0.045f, q + Vector3.Back * 0.045f, q + Vector3.Left * 0.045f }, (_, _) => lueur with { A = 0.35f }); }
        }
        return m;
    }

    /// <summary>Plume de mer : un rachis et ses barbes, dont le bord luit.</summary>
    public static ModelePlante PlumeDeMer(int graine, Color lueur)
    {
        var rng = new Random(graine); var m = new ModelePlante(); float h = 1.5f; m.Bois.Tube(new[] { new Vector3(0, -0.15f, 0), new Vector3(0.03f, h * 0.5f, 0), new Vector3(0.10f, h, 0.02f) }, new[] { 0.06f, 0.04f, 0.012f }, 5, new Color(0.24f, 0.17f, 0.20f), rng);
        for (int i = 0; i < 11; i++) for (int c = -1; c <= 1; c += 2) { float t = 0.28f + 0.066f * i, l = 0.44f * Mathf.Sin((t - 0.2f) * 3.6f) + 0.05f; var o = new Vector3(0.03f * t, h * t, 0); var d = new Vector3(c * 0.85f, 0.5f, rng.R(-0.12f, 0.12f)).Normalized(); m.Bois.Feuille(o, d, Vector3.Back, l, 0.085f, new Color(0.34f, 0.20f, 0.26f)); var q = o + d * l; m.Lueur.Feuille(q - d * 0.05f, d, Vector3.Back, 0.09f, 0.045f, lueur with { A = 0.1f }); }
        return m;
    }

    /// <summary>Squelette d'un géant échoué au fond, long d'une trentaine de mètres : une nef de côtes, un crâne plus grand qu'une bête.</summary>
    public static Facettes Leviathan(int graine, float t)
    {
        var rng = new Random(graine); var f = new Facettes(); const int n = 26; var e = new Vector3[n]; var re = new float[n];
        for (int i = 0; i < n; i++) { float s = i / (n - 1f); e[i] = new Vector3(Mathf.Sin(s * 2.8f) * 2.2f, 5.6f * Mathf.Sin(Mathf.Clamp(s * 1.35f + 0.42f, 0, 1.9f) * 1.35f) * (1 - 0.85f * s * s * s) - 0.6f * s, (s - 0.36f) * 30f) * t; re[i] = 0.44f * (1 - 0.72f * s) * (i % 2 == 0 ? 1f : 0.66f) * t; }
        f.Tube(e, re, 6, Epave, rng, 0.14f);
        // Vertèbres : une épine dressée sur chacune.
        for (int i = 1; i < n - 1; i++) { float s = i / (n - 1f), h = 1.25f * (1 - 0.7f * s) * t; if (rng.NextDouble() < 0.15) continue; f.Tube(new[] { e[i], e[i] + new Vector3(0, h, 0.35f * t) }, new[] { re[i] * 0.55f, 0.05f * t }, 4, Facettes.Nuance(Epave, rng.R(0.8f, 1.05f)), rng); if (i > 12) for (int c = -1; c <= 1; c += 2) f.Tube(new[] { e[i], e[i] + new Vector3(c * h * 0.8f, -0.1f * t, 0) }, new[] { re[i] * 0.45f, 0.04f * t }, 4, Epave, rng); }
        // Côtes : deux rangées d'arches ; quelques-unes ont cédé.
        for (int i = 2; i < 15; i++) for (int c = -1; c <= 1; c += 2)
        {
            float s = (i - 2) / 12f, g = (3.4f + 1.5f * Mathf.Sin(s * Mathf.Pi)) * t; bool casse = rng.NextDouble() < 0.24; int k = casse ? rng.Next(3, 5) : 8; var p = new Vector3[k]; var r = new float[k];
            for (int j = 0; j < k; j++) { float a = j / 7f * 2.5f; p[j] = e[i] + new Vector3(c * Mathf.Sin(a) * g * 0.86f, (Mathf.Cos(a) - 1) * g * 0.80f, (-0.16f * j + rng.R(-0.05f, 0.05f)) * t); p[j].Y = Mathf.Max(p[j].Y, -1.2f * t); r[j] = Mathf.Lerp(0.23f, 0.10f, j / 7f) * t; }
            f.Tube(p, r, 5, Facettes.Nuance(Epave, rng.R(0.78f, 1.06f)), rng, 0.12f);
            if (casse) { float a = rng.R(0, 6.28f); var q = new Vector3(e[i].X + c * g * rng.R(0.8f, 1.6f), 0.1f, e[i].Z + rng.R(-1, 1) * t); var d = new Vector3(Mathf.Cos(a), 0.08f, Mathf.Sin(a)) * g * 0.5f; f.Tube(new[] { q - d, q + Vector3.Up * 0.35f * t, q + d }, new[] { 0.12f * t, 0.17f * t, 0.08f * t }, 5, Epave, rng); }
        }
        // Crâne : un coin massif, deux orbites, des mâchoires en arc posées sur la vase.
        var o = e[0] + new Vector3(0, -2.0f, -0.6f) * t; var pts = new List<Vector3>(); foreach (var (x, y, z) in new[] { (1.75f, 0.2f, 0.2f), (1.95f, 1.2f, -0.6f), (1.1f, 2.5f, 0.1f), (1.2f, 2.3f, -1.5f), (0.75f, 1.4f, -4.2f), (0.95f, 0.5f, -3.8f), (0.30f, 0.7f, -7.4f), (0.35f, 0.35f, -7.3f), (1.4f, -0.2f, -1.4f) }) { pts.Add(o + new Vector3(x, y, z) * t); pts.Add(o + new Vector3(-x, y, z) * t); }
        f.Enveloppe(pts, (_, nn) => Facettes.Nuance(Epave, (0.84f + 0.22f * nn.Y) * rng.R(0.9f, 1.06f)));
        for (int c = -1; c <= 1; c += 2)
        {
            var oe = o + new Vector3(c * 1.66f, 1.35f, -1.5f) * t; f.Enveloppe(new[] { oe + new Vector3(0, 0.55f, 0) * t, oe - new Vector3(0, 0.45f, 0) * t, oe + new Vector3(0, 0, 0.6f) * t, oe - new Vector3(0, 0, 0.6f) * t, oe + new Vector3(c * 0.16f, 0, 0) * t, oe - new Vector3(c * 0.3f, 0, 0) * t }, (_, _) => new Color(0.05f, 0.05f, 0.055f));
            f.Tube(new[] { o + new Vector3(c * 1.9f, -0.4f, 0.2f) * t, o + new Vector3(c * 2.7f, -1.9f, -2.6f) * t, o + new Vector3(c * 2.0f, -2.6f, -5.6f) * t, o + new Vector3(c * 0.35f, -2.8f, -8.2f) * t }, new[] { 0.30f * t, 0.40f * t, 0.30f * t, 0.12f * t }, 6, Facettes.Nuance(Epave, 0.94f), rng);
        }
        return f;
    }
}
