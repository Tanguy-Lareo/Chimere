using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Ce qu'on trouve au bord du chemin, sculpté à la demande. Le sol est donné par « sol » : hauteur du terrain en (x, z), relative au pied. Voir Vestiges.cs.</summary>
static class VestigesFormes
{
    static readonly Color Os = new(0.62f, 0.57f, 0.46f), Sang = new(0.24f, 0.034f, 0.028f), Vase = new(0.075f, 0.066f, 0.052f), Bois = new(0.17f, 0.125f, 0.095f), Peau = new(0.52f, 0.46f, 0.37f), Creux = new(0.030f, 0.028f, 0.030f);

    /// <summary>« dur » arrête la bête ; « fil » luit faiblement ; le rayon est celui de l'herbe couchée.</summary>
    public class Corps { public readonly Facettes Dur = new(), Mou = new(), Fil = new(); public float Rayon = 1.4f; }

    /// <param name="v">La phrase tirée : la gravure et l'œuf la suivent.</param>
    public static Corps Batit(Vestige genre, int graine, int v, Func<float, float, float> sol, Color roche)
    {
        var o = new Corps(); var r = new Random(unchecked(graine * 48271 + 11)); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); Color N(Color c, float e = 0.2f) => Facettes.Nuance(c, R(1 - e, 1 + e)) with { A = 1 };
        Vector3 S(float x, float z, float h = 0) => new(x, sol(x, z) + h, z); static Vector3 P(float a, float l, float y = 0) => new(Mathf.Cos(a) * l, y, Mathf.Sin(a) * l);
        void Bloc(Facettes f, Vector3 pied, float l, float h, float p, Color c, Basis b)
        {
            var q = new List<Vector3>(); for (int k = 0; k < 22; k++) { int e = k < 8 ? 0 : k < 15 ? 1 : 2; float a = Mathf.Tau * k / 7.4f + R(-0.25f, 0.25f), g = e == 0 ? R(0.92f, 1.05f) : e == 1 ? R(0.80f, 1.0f) : R(0.42f, 0.68f), y = e == 0 ? -0.18f : e == 1 ? R(0.35f, 0.62f) : R(0.88f, 1.02f); q.Add(pied + b * new Vector3(Mathf.Cos(a) * l * g, y * h, Mathf.Sin(a) * p * g)); }
            f.Enveloppe(q, (m, n) => N(c, 0.13f));
        }
        void Flaque(Facettes f, float q, Color c, float etire, float h, int n = 13) { var l = Enumerable.Range(0, n).Select(_ => q * R(0.72f, 1.12f)).ToArray(); var m = S(0, 0, h); for (int i = 0; i < n; i++) { int k = (i + 1) % n; float a = Mathf.Tau * i / n, e = Mathf.Tau * k / n; f.TriDehors(m, S(Mathf.Cos(a) * l[i], Mathf.Sin(a) * l[i] * etire, h), S(Mathf.Cos(e) * l[k], Mathf.Sin(e) * l[k] * etire, h), new Vector3(0, -20, 0), N(c, 0.12f)); } }
        // Un crâne long, posé où l'on veut : front, orbites, museau ; la mâchoire manque.
        void Crane(Facettes f, Vector3 ou, Basis b, float t)
        {
            var c = new List<Vector3>(); foreach (var (z, l, h) in new[] { (-0.34f, 0.16f, 0.15f), (-0.08f, 0.24f, 0.23f), (0.24f, 0.13f, 0.13f), (0.66f, 0.075f, 0.06f) }) for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6 + 0.5f; c.Add(ou + b * new Vector3(Mathf.Cos(a) * l, Mathf.Sin(a) * h, z) * t); }
            f.Enveloppe(c, (m, n) => N(Os)); foreach (int k in new[] { -1, 1 }) { f.Tube(new[] { ou + b * new Vector3(k * 0.13f, 0.09f, 0.03f) * t, ou + b * new Vector3(k * 0.235f, 0.12f, 0.07f) * t }, new[] { 0.08f * t, 0.055f * t }, 6, Creux, r); f.Tube(new[] { ou + b * new Vector3(k * 0.13f, 0.16f, -0.18f) * t, ou + b * new Vector3(k * 0.30f, 0.36f, -0.34f) * t, ou + b * new Vector3(k * 0.36f, 0.66f, -0.30f) * t }, new[] { 0.055f * t, 0.04f * t, 0.0005f }, 5, N(Os), r); }
        }
        switch (genre)
        {
            case Vestige.Couvee:
            {
                float q = R(1.25f, 1.6f); Flaque(o.Dur, q * 1.05f, Bois.Lerp(Vase, 0.6f), 1f, 0.05f);
                for (int i = 0; i < 46; i++) { float a = i * Mathf.Tau / 23 + R(-0.12f, 0.12f), t = R(0.45f, 0.95f), l = q * R(0.86f, 1.12f), y = 0.05f + 0.13f * (i % 4); float da = t / q; Vector3 B(float u, float dl, float dy) => S(Mathf.Cos(a + u) * (l + dl), Mathf.Sin(a + u) * (l + dl), y + dy); o.Mou.Tube(new[] { B(-da, R(-0.1f, 0.2f), R(-0.04f, 0.16f)), B(0, 0.08f, 0.10f), B(da, R(-0.12f, 0.25f), R(-0.05f, 0.24f)) }, new[] { 0.03f, 0.05f, 0.014f }, 4, N(r.Next(7) == 0 ? Os : Bois, 0.35f), r); }
                // Des coquilles ouvertes, comme des coupes ; un œuf entier parfois.
                int n = r.Next(4, 7); for (int i = 0; i < n; i++) { bool entier = i == 0 && v == 1; float a = i * Mathf.Tau / n + R(-0.3f, 0.3f), l = entier ? 0.15f : R(0.35f, 0.75f) * q * 0.8f, t = R(0.17f, 0.23f) * (entier ? 1.25f : 1f); var c = S(Mathf.Cos(a) * l, Mathf.Sin(a) * l, 0.06f + t * 0.7f); var b = new Basis(new Vector3(R(-1, 1), R(-0.3f, 0.3f), R(-1, 1)).Normalized(), entier ? 0.5f : R(0.4f, 1.7f)); Coquille(c, b, t, entier); }
                for (int i = 0; i < 16; i++) { float a = R(0, Mathf.Tau), l = R(0.1f, q * 1.5f), t = R(0.04f, 0.11f), k = R(0, 6); var c = S(Mathf.Cos(a) * l, Mathf.Sin(a) * l, 0.09f); o.Mou.Tri(c + P(k, t), c + P(k + 2.1f, t, R(0, 0.06f)), c + P(k + 4.2f, t), N(Os)); o.Mou.Tri(c + P(k, t), c + P(k + 4.2f, t), c + P(k + 2.1f, t, 0.03f), N(Os, 0.3f)); }
                o.Rayon = q * 1.25f; break;
                void Coquille(Vector3 c, Basis b, float t, bool plein)
                {
                    const int m = 9, e = 6; var g = new Vector3[e + 1, m]; for (int i = 0; i <= e; i++) for (int k = 0; k < m; k++) { float f = Mathf.Pi * i / e * (plein ? 1f : 0.56f) + (i == e && !plein ? R(-0.28f, 0.22f) : 0), a = Mathf.Tau * k / m + i * 0.35f; g[i, k] = c + b * (new Vector3(Mathf.Sin(f) * Mathf.Cos(a), -Mathf.Cos(f) * 1.32f, Mathf.Sin(f) * Mathf.Sin(a)) * t); }
                    for (int i = 0; i < e; i++) for (int k = 0; k < m; k++) { int k1 = (k + 1) % m; var x = N(new Color(0.60f, 0.58f, 0.50f), 0.10f); o.Mou.TriDehors(g[i, k], g[i, k1], g[i + 1, k], c, x); o.Mou.TriDehors(g[i, k1], g[i + 1, k1], g[i + 1, k], c, x); if (plein) continue; var y = N(new Color(0.20f, 0.13f, 0.11f)); var haut = c + b * Vector3.Up * 9f; o.Mou.Tri(g[i, k], g[i + 1, k], g[i, k1], y); o.Mou.Tri(g[i, k1], g[i + 1, k], g[i + 1, k1], y); }
                }
            }
            case Vestige.Gravure:
            {
                // Une dalle penchée. Le dessin est creusé dans sa face, noir au fond.
                float l = R(1.05f, 1.3f), h = R(2.1f, 2.6f), e = 0.34f; var b = new Basis(Vector3.Right, -0.16f) * new Basis(Vector3.Back, R(-0.08f, 0.08f)); var pied = S(0, 0); var q = new List<Vector3>();
                foreach (var (x, y) in new[] { (-1f, -0.2f), (1f, -0.2f), (-1.04f, 0.45f), (1.03f, 0.5f), (-0.88f, 0.84f), (0.70f, 0.92f), (-0.25f, 1.03f), (0.25f, 1.0f) }) foreach (int s in new[] { -1, 1 }) q.Add(pied + b * new Vector3(x * l * (s < 0 ? 0.9f : 1f), y * h, s > 0 ? e : -e * R(0.8f, 1.2f)));
                o.Dur.Enveloppe(q, (m, n) => N(roche, 0.10f)); Vector3 F(float x, float y) => pied + b * new Vector3(x * l, y * h, e + 0.012f); var fond = roche.Lerp(Creux, 0.88f);
                void Trait(float g, params (float x, float y)[] p) => o.Mou.Tube(p.Select(k => F(k.x + R(-0.012f, 0.012f), k.y + R(-0.006f, 0.006f))).ToArray(), Enumerable.Range(0, p.Length).Select(i => g * (i == 0 || i == p.Length - 1 ? 0.6f : 1f)).ToArray(), 4, fond, r, 0.25f, 0.1f);
                void Bete(float x, float y, float t, int pattes, bool tete)
                {
                    Trait(0.030f * t + 0.012f, (x - 0.30f * t, y + 0.09f * t), (x - 0.16f * t, y + 0.155f * t), (x + 0.06f * t, y + 0.13f * t), (x + 0.24f * t, y + 0.16f * t), (x + 0.34f * t, y + 0.23f * t)); Trait(0.026f * t + 0.010f, (x - 0.30f * t, y + 0.09f * t), (x - 0.10f * t, y + 0.055f * t), (x + 0.18f * t, y + 0.06f * t), (x + 0.27f * t, y + 0.13f * t));
                    for (int i = 0; i < pattes; i++) { float u = x + Mathf.Lerp(-0.27f, 0.22f, pattes == 1 ? 0 : i / (pattes - 1f)) * t; Trait(0.018f * t + 0.009f, (u, y + 0.07f * t), (u + 0.03f * t, y - 0.03f * t), (u - 0.01f * t, y - 0.115f * t)); }
                    if (tete) { Trait(0.028f * t + 0.010f, (x + 0.34f * t, y + 0.23f * t), (x + 0.44f * t, y + 0.215f * t), (x + 0.52f * t, y + 0.18f * t)); Trait(0.014f, (x + 0.37f * t, y + 0.235f * t), (x + 0.33f * t, y + 0.31f * t), (x + 0.40f * t, y + 0.345f * t)); }
                    Trait(0.014f, (x - 0.30f * t, y + 0.09f * t), (x - 0.40f * t, y + 0.02f * t));
                }
                if (v == 0) Bete(-0.05f, 0.50f, 1.25f, 7, true);
                else if (v == 1) for (int i = 0; i < 5; i++) { float x = i % 2 == 0 ? -0.42f : 0.28f, y = 0.24f + 0.135f * i; Bete(x, y, 0.62f, 4, false); Trait(0.016f, (x + 0.14f, y + 0.18f), (x + 0.32f, y + 0.09f)); Trait(0.016f, (x + 0.15f, y + 0.10f), (x + 0.31f, y + 0.17f)); }
                else if (v == 2) for (int y = 0; y < 6; y++) for (int i = 0; i < 12; i++) { if (y == 5 && i > 6) break; float x = -0.70f + i * 0.125f, yy = 0.80f - y * 0.115f; if (i % 6 == 5) Trait(0.015f, (x - 0.60f, yy - 0.01f), (x - 0.05f, yy + 0.05f)); else Trait(0.016f, (x, yy - 0.035f), (x + 0.01f, yy + 0.045f)); }
                else { Bete(-0.38f, 0.32f, 0.82f, 4, false); Bete(0.24f, 0.62f, 0.82f, 4, true); o.Fil.Tube(new[] { F(-0.12f, 0.50f), F(-0.02f, 0.60f), F(-0.10f, 0.68f), F(0.00f, 0.695f) }, new[] { 0.018f, 0.018f, 0.018f, 0.018f }, 4, SecretsFormes.Fil with { A = 0.2f }, r, 0.1f, 0.05f); }
                for (int i = 0; i < 4; i++) { float a = R(0, Mathf.Tau), d = R(1.0f, 1.6f); Bloc(o.Mou, S(Mathf.Cos(a) * d, Mathf.Sin(a) * d), R(0.16f, 0.34f), R(0.16f, 0.32f), R(0.16f, 0.30f), roche, new Basis(Vector3.Up, a)); } o.Rayon = 1.5f; break;
            }
            case Vestige.Source:
            {
                // Une vasque entre des pierres, une dalle posée dessus à demi ; l'eau est noire.
                for (int i = 0; i < 9; i++) { float a = i * Mathf.Tau / 9 + R(-0.12f, 0.12f); if (i == 2) continue; Bloc(i % 2 == 0 ? o.Dur : o.Mou, S(Mathf.Cos(a) * 1.12f, Mathf.Sin(a) * 1.12f, -0.05f), R(0.34f, 0.5f), R(0.34f, 0.72f) * (i is > 4 and < 8 ? 1.5f : 1f), R(0.26f, 0.38f), roche, new Basis(Vector3.Up, -a + Mathf.Pi / 2)); }
                var dalle = new List<Vector3>(); for (int k = 0; k < 14; k++) { float a = Mathf.Tau * (k % 7) / 7 + 0.2f; dalle.Add(S(0, 0, 0.86f) + new Vector3(Mathf.Cos(a) * R(1.0f, 1.25f) - 0.25f, (k < 7 ? 0 : 0.2f) + Mathf.Cos(a) * -0.20f, Mathf.Sin(a) * R(0.85f, 1.05f) - 0.42f)); } o.Dur.Enveloppe(dalle, (m, n) => N(roche, 0.1f));
                { var m = S(0, 0, 0.16f); const int n = 14; var l = Enumerable.Range(0, n).Select(_ => R(0.86f, 1.0f)).ToArray(); for (int i = 0; i < n; i++) { int k = (i + 1) % n; o.Mou.TriDehors(m, m + P(Mathf.Tau * i / n, l[i]), m + P(Mathf.Tau * k / n, l[k]), m + Vector3.Down * 9f, new Color(0.020f, 0.034f, 0.038f, 0f)); } }   // alpha nul : lisse comme une vitre
                for (int i = 0; i < 9; i++) { float a = 2f * Mathf.Tau / 9 + R(-0.35f, 0.35f), d = R(1.0f, 1.9f); var c = S(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0.03f); o.Mou.Tube(new[] { c, c + P(a + R(-0.3f, 0.3f), R(0.2f, 0.45f)) }, new[] { R(0.05f, 0.11f), 0.02f }, 5, N(Vase), r); } o.Rayon = 1.6f; break;
            }
            case Vestige.Mue: case Vestige.Derive:
            {
                // Un corps vidé : une peau couchée, fendue le long du dos, ou un ventre gonflé qui flotte.
                bool flotte = genre == Vestige.Derive; float t = R(1.5f, 1.9f) * (flotte ? 0.9f : 1f); const int n = 13, m = 10; var g = new Vector3[n + 1, m]; float tord = R(-0.5f, 0.5f); var axe = new Vector3[n + 1];
                float Gros(float u) => (0.10f + 0.34f * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Clamp(0.10f + 0.80f * u, 0, 1)), 1.4f) + 0.09f * Mathf.Exp(-Mathf.Pow((u - 0.86f) / 0.06f, 2))) * t;
                for (int i = 0; i <= n; i++) { float u = i / (float)n, z = Mathf.Lerp(-1.35f, 1.35f, u) * t, x = tord * Mathf.Sin(u * 3.3f) * t * 0.7f, h = flotte ? 1f + 0.12f * Mathf.Sin(u * 21f) : (0.46f + 0.13f * Mathf.Sin(u * 17f) + R(-0.05f, 0.05f)); axe[i] = (flotte ? new Vector3(x, -Gros(u) * 0.12f, z) : S(x, z)) + Vector3.Up * Gros(u) * (flotte ? 0 : h * 0.75f); for (int k = 0; k < m; k++) { float a = Mathf.Tau * k / m; float rr = Gros(u) * R(0.92f, 1.08f); g[i, k] = axe[i] + new Vector3(Mathf.Cos(a) * rr * (flotte ? 1f : 1.18f), Mathf.Sin(a) * rr * h, 0); } }
                var teinte = flotte ? new Color(0.27f, 0.26f, 0.225f) : Peau;
                for (int i = 0; i < n; i++) for (int k = 0; k < m; k++) { int k1 = (k + 1) % m; bool fente = !flotte && k is 2 && i is > 2 and < 11; if (fente) continue; float cote = i % 2 == 0 ? 0.86f : 1.06f; var c = N(teinte, 0.08f); c = Facettes.Nuance(c, cote * (flotte && k > 5 ? 0.5f : 1f)) with { A = flotte ? 0.35f : 0.8f }; foreach (var (a, b, d) in new[] { (g[i, k], g[i, k1], g[i + 1, k]), (g[i, k1], g[i + 1, k1], g[i + 1, k]) }) { o.Mou.TriDehors(a, b, d, axe[i], c); if (!flotte) o.Mou.TriDehors(a, d, b, (a + b + d) / 3f + ((a + b + d) / 3f - axe[i]) * 3f, Facettes.Nuance(teinte, 0.34f)); } }
                // Quatre pattes : gants vides affaissés, ou membres raides dressés hors de l'eau.
                foreach (var (u, s) in new[] { (0.24f, -1), (0.24f, 1), (0.74f, -1), (0.74f, 1) })
                {
                    var c = axe[(int)(u * n)]; float l = R(0.7f, 0.95f) * t, w = Gros(u);
                    if (flotte) o.Mou.Tube(new[] { c + new Vector3(s * w * 0.55f, w * 0.7f, 0), c + new Vector3(s * w * 0.95f, w + l * 0.35f, R(-0.1f, 0.1f)), c + new Vector3(s * (w * 0.9f + R(0, 0.2f)), w + l * 0.75f, R(-0.2f, 0.2f)) }, new[] { 0.13f * t, 0.075f * t, 0.05f * t }, 5, Facettes.Nuance(teinte, 0.72f), r);
                    else { float x = c.X + s * w, z = c.Z + R(-0.15f, 0.15f); o.Mou.Tube(new[] { c + new Vector3(s * w * 0.8f, 0, 0), S(x + s * l * 0.45f, z + 0.10f * l, 0.07f), S(x + s * l * 0.9f, z + R(-0.4f, 0.4f) * l, 0.05f) }, new[] { 0.12f * t, 0.075f * t, 0.055f * t }, 5, Facettes.Nuance(teinte, 0.85f), r, 0.3f); }
                }
                if (flotte) { var c = axe[n]; o.Mou.Tube(new[] { axe[n - 1], c + new Vector3(0, 0.02f, 0.25f * t), c + new Vector3(0.1f, -0.12f * t, 0.62f * t) }, new[] { Gros(0.95f) * 0.9f, 0.13f * t, 0.09f * t }, 6, Facettes.Nuance(teinte, 0.8f), r); } o.Rayon = 1.2f * t; break;
            }
            case Vestige.Pieu:
            {
                // Une perche plantée de travers, un crâne au bout, des dents nouées qui pendent.
                float h = R(2.6f, 3.3f), px = R(-0.35f, 0.35f), pz = R(0.05f, 0.35f); var bas = S(0, 0, -0.3f); Vector3 A(float u) => bas + new Vector3(px * u * u, h * u, pz * u * u); o.Mou.Tube(new[] { A(0), A(0.35f), A(0.7f), A(1f) }, new[] { 0.095f, 0.08f, 0.065f, 0.045f }, 6, N(Bois), r, 0.25f); Crane(o.Mou, A(0.985f) + new Vector3(0, 0.10f, 0.05f), new Basis(Vector3.Right, 0.30f), R(0.95f, 1.2f));
                foreach (int s in new[] { -1, 1 }) o.Mou.Tube(new[] { A(0.80f) - Vector3.Right * s * 0.03f, A(0.80f) + new Vector3(s * 0.55f, 0.07f, R(-0.08f, 0.08f)) }, new[] { 0.035f, 0.02f }, 4, N(Bois), r);
                for (int i = 0; i < 7; i++) { var c = A(0.80f) + new Vector3((i - 3) * 0.16f, 0.02f + 0.022f * Mathf.Abs(i - 3), 0); float l = R(0.22f, 0.62f); if (i == 3) continue; o.Mou.Tube(new[] { c, c + Vector3.Down * l }, new[] { 0.007f, 0.007f }, 3, N(Vase), r); var d = c + Vector3.Down * l; o.Mou.Tube(new[] { d, d + new Vector3(R(-0.02f, 0.02f), -0.08f, 0), d + new Vector3(R(-0.05f, 0.05f), -0.17f, 0.02f) }, new[] { 0.026f, 0.022f, 0.0005f }, 4, N(Os), r); }
                for (int i = 0; i < 5; i++) { float a = i * Mathf.Tau / 5 + R(-0.2f, 0.2f); Bloc(o.Mou, S(Mathf.Cos(a) * 0.26f, Mathf.Sin(a) * 0.26f, -0.04f), R(0.13f, 0.22f), R(0.16f, 0.26f), R(0.13f, 0.2f), roche, new Basis(Vector3.Up, a)); } o.Rayon = 0.9f; break;
            }
            case Vestige.Tertre:
            {
                // Des pierres jetées en tas ; un membre sec dépasse, les doigts ouverts.
                for (int e = 0, k = 0; e < 4; e++) { int n = new[] { 9, 7, 4, 1 }[e]; float l = new[] { 1.15f, 0.72f, 0.36f, 0f }[e]; for (int i = 0; i < n; i++, k++) { float a = i * Mathf.Tau / n + e * 0.4f + R(-0.15f, 0.15f), t = R(0.30f, 0.46f); Bloc(o.Dur, S(Mathf.Cos(a) * l, Mathf.Sin(a) * l * 1.25f, e * 0.33f - 0.05f), t, t * R(0.9f, 1.25f), t * R(0.75f, 1f), roche, new Basis(new Vector3(R(-0.3f, 0.3f), 1, R(-0.3f, 0.3f)).Normalized(), a)); } }
                var ep = S(0.42f, 0.78f, 0.34f); var co = ep + new Vector3(0.42f, 0.36f, 0.42f); var po = co + new Vector3(0.14f, 0.50f, 0.20f); var sec = new Color(0.20f, 0.15f, 0.12f); o.Mou.Tube(new[] { ep - new Vector3(0.3f, 0.1f, 0.4f), ep, co, po }, new[] { 0.13f, 0.10f, 0.065f, 0.055f }, 6, sec, r); for (int i = 0; i < 4; i++) { float a = -0.9f + i * 0.6f; var d = new Vector3(Mathf.Sin(a) * 0.8f, 0.75f, Mathf.Cos(a) * 0.35f).Normalized(); o.Mou.Tube(new[] { po, po + d * 0.17f, po + d * 0.24f + new Vector3(0.10f, -0.06f, 0.10f) }, new[] { 0.034f, 0.024f, 0.0005f }, 4, N(sec), r); } o.Rayon = 1.7f; break;
            }
            case Vestige.Couture:
            {
                // Un rocher fendu de haut en bas, et la fente recousue à gros points.
                float l = R(1.15f, 1.5f), h = R(1.5f, 2.0f); var a1 = new List<Vector3>(); var a2 = new List<Vector3>(); var p = S(0, 0); float Fente(float y) => 0.10f * Mathf.Sin(y * 5f + 1f);
                foreach (float y in new[] { -0.2f, 0.45f, 0.82f, 1f }) { float g = y < 0.5f ? 1f : y < 0.9f ? 0.86f : 0.5f; foreach (var (li, s) in new[] { (a1, -1), (a2, 1) }) { float fe = Fente(y) + s * 0.05f; li.Add(p + new Vector3(fe, y * h, 0.75f * g * l)); li.Add(p + new Vector3(fe, y * h, -0.75f * g * l)); li.Add(p + new Vector3(s * g * l * R(0.85f, 1.05f), y * h * 0.94f, 0.42f * l * g)); li.Add(p + new Vector3(s * g * l * R(0.85f, 1.05f), y * h * 0.94f, -0.42f * l * g)); } }
                o.Dur.Enveloppe(a1, (m, n) => N(roche, 0.12f)); o.Dur.Enveloppe(a2, (m, n) => N(roche, 0.12f)); { var c = Enumerable.Range(0, 5).Select(i => { float y = i / 4f * 0.97f; float g = y < 0.5f ? 1f : y < 0.9f ? 0.86f : 0.5f; return p + new Vector3(Fente(y), y * h, 0.70f * g * l); }).ToArray(); o.Mou.Tube(c, c.Select(_ => 0.06f).ToArray(), 4, Creux, r); }
                for (int i = 0; i < 9; i++) { float y = 0.08f + i * 0.103f, g = y < 0.45f ? 1f : Mathf.Lerp(1f, 0.55f, (y - 0.45f) / 0.55f), z = 0.75f * g * l + 0.035f, x = Fente(y), w = R(0.15f, 0.22f), b = R(-0.05f, 0.05f); var c = p + new Vector3(x, y * h, z); o.Fil.Tube(new[] { c + new Vector3(-w, b - 0.015f, -0.10f * w - 0.05f), c + new Vector3(0, 0.02f, 0.03f), c + new Vector3(w, -b - 0.015f, -0.10f * w - 0.05f) }, new[] { 0.016f, 0.024f, 0.016f }, 4, SecretsFormes.Fil with { A = 0.25f }, r, 0.1f, 0.05f); }
                { var c = p + new Vector3(Fente(1f), h * 1.0f, 0.36f * l); o.Fil.Tube(new[] { c, c + new Vector3(0.12f, 0.02f, 0.26f), c + new Vector3(0.20f, -0.45f, 0.52f), c + new Vector3(0.16f, -0.95f, 0.60f) }, new[] { 0.013f, 0.013f, 0.013f, 0.010f }, 4, SecretsFormes.Fil with { A = 0.25f }, r, 0.1f, 0.05f); } o.Rayon = 1.6f; break;
            }
            case Vestige.Enlisee:
            {
                // Une échine qui sort de la vase, un cou tendu vers le ciel, la gueule ouverte.
                float t = R(1.0f, 1.3f); var noir = new Color(0.155f, 0.130f, 0.100f); Vector3 E(float x, float z, float h) => new Vector3(x, 0, z) * t + Vector3.Up * h * t;   // au-dessus de l'eau, pas du fond
                var dos = Enumerable.Range(0, 9).Select(i => { float u = i / 8f; return E(0.12f * Mathf.Sin(u * 4f), Mathf.Lerp(-1.5f, 0.7f, u), -0.42f + 0.66f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(0.08f + u * 0.9f, 0, 1))); }).ToArray(); o.Mou.Tube(dos, dos.Select((_, i) => (0.16f + 0.17f * Mathf.Sin(Mathf.Pi * (i + 0.6f) / 9f)) * t).ToArray(), 7, N(noir), r); for (int i = 1; i < 8; i++) { float k = (0.16f + 0.17f * Mathf.Sin(Mathf.Pi * (i + 0.6f) / 9f)) * t; o.Mou.Tube(new[] { dos[i] + Vector3.Up * k * 0.8f, dos[i] + new Vector3(0, k + 0.15f * t, -0.05f) }, new[] { 0.055f * t, 0.0005f }, 4, N(Os), r); foreach (int s in new[] { -1, 1 }) if (i is > 2 and < 7) o.Mou.Tube(new[] { dos[i] + new Vector3(s * k * 0.35f, k * 0.85f, 0), dos[i] + new Vector3(s * k * 1.08f, k * 0.15f, 0.02f), dos[i] + new Vector3(s * k * 0.95f, -k * 0.9f, 0.04f) }, new[] { 0.022f * t, 0.032f * t, 0.02f * t }, 4, N(Os.Lerp(noir, 0.35f)), r); }
                var cou = new[] { E(0.05f, 0.65f, -0.05f), E(0.10f, 0.98f, 0.45f), E(0.14f, 1.10f, 0.98f), E(0.10f, 1.18f, 1.36f) }; o.Mou.Tube(cou, new[] { 0.24f * t, 0.16f * t, 0.125f * t, 0.12f * t }, 7, N(noir), r); Crane(o.Mou, cou[3] + new Vector3(0, 0.05f, 0.04f) * t, new Basis(Vector3.Right, -0.62f), 0.95f * t); { var c = cou[3]; o.Mou.Tube(new[] { c + new Vector3(0, -0.04f, 0.08f) * t, c + new Vector3(0, 0.10f, 0.40f) * t, c + new Vector3(0, 0.16f, 0.64f) * t }, new[] { 0.09f * t, 0.055f * t, 0.02f * t }, 5, N(Os), r); }
                { var c = E(0.75f, 0.35f, -0.35f); o.Mou.Tube(new[] { c, c + new Vector3(0.10f, 0.65f, 0.12f) * t, c + new Vector3(0.02f, 1.02f, 0.38f) * t, c + new Vector3(0.05f, 0.90f, 0.62f) * t }, new[] { 0.12f * t, 0.08f * t, 0.055f * t, 0.0005f }, 5, N(noir), r); } o.Rayon = 1.3f; break;
            }
        }
        return o;
    }
}
