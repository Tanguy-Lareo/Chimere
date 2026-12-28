using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>Modèles des biomes spéciaux : arbres calcinés, bombes de lave, cristaux, arbres fendus, fulgurites, concrétions.</summary>
public static partial class Modeles
{
    // ---------- Terres de feu ----------

    /// <summary>Arbre brûlé debout : écorce noire, bouts cassés, braises dans les fentes du tronc.</summary>
    public static ModelePlante Calcine(int graine, float h)
    {
        var rng = new Random(graine); var noir = new Color(0.125f, 0.112f, 0.112f); var m = new ModelePlante { RayonTronc = h * 0.042f, HauteurTronc = h * 0.6f };
        float r = m.RayonTronc, cap = rng.R(0, 6.28f); var inc = new Vector3(Mathf.Cos(cap), 0, Mathf.Sin(cap)) * h * rng.R(0.03f, 0.12f);
        var pts = new List<Vector3> { new(0, -0.4f, 0), new(0, 0.25f, 0) }; var ray = new List<float> { r * 1.9f, r * 1.25f };
        for (int i = 1; i <= 5; i++) { float t = i / 5f; pts.Add(new Vector3(rng.R(-0.1f, 0.1f), h * 0.92f * t, rng.R(-0.1f, 0.1f)) + inc * t * t); ray.Add(r * Mathf.Lerp(1.05f, 0.34f, t)); }
        m.Bois.Tube(pts, ray, 7, noir, rng, 0.14f, 0.22f);
        // Tête fendue : longues échardes.
        for (int i = 0; i < 4; i++) { float a = i * 1.6f + rng.R(-0.3f, 0.3f); var d = new Vector3(Mathf.Cos(a) * 0.22f, 1, Mathf.Sin(a) * 0.22f).Normalized(); m.Bois.Tube(new[] { pts[^1] - d * 0.3f, pts[^1] + d * h * rng.R(0.05f, 0.14f) }, new[] { r * 0.26f, 0f }, 4, noir, rng); }
        int n = rng.Next(4, 7);
        for (int i = 0; i < n; i++)
        {
            float t = rng.R(0.34f, 0.9f), a = i * 2.4f + rng.R(-0.4f, 0.4f), l = h * rng.R(0.14f, 0.34f) * (1.25f - t); var o = pts[1 + Mathf.Clamp((int)(t * 5), 0, 5)]; var d = new Vector3(Mathf.Cos(a), rng.R(0.25f, 0.9f), Mathf.Sin(a)).Normalized();
            var c = o + d * l * 0.5f + rng.Dir() * l * 0.14f; var b = c + (d + rng.Dir() * 0.5f).Normalized() * l * 0.6f;
            m.Bois.Tube(new[] { o, c, b }, new[] { r * 0.42f, r * 0.26f, r * 0.05f }, 5, Facettes.Nuance(noir, 1.15f), rng, 0.16f);
            if (rng.NextDouble() < 0.6) m.Bois.Tube(new[] { c, c + (d + rng.Dir() * 0.9f).Normalized() * l * 0.45f }, new[] { r * 0.17f, 0f }, 4, noir, rng);
        }
        for (int i = 0; i < 5; i++) { float a = i * 1.2566f + rng.R(-0.2f, 0.2f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); m.Bois.Tube(new[] { d * r * 0.4f + Vector3.Up * r * 1.6f, d * r * 2.0f + Vector3.Up * r * 0.4f, d * r * 4.2f - Vector3.Up * 0.3f }, new[] { r * 0.5f, r * 0.36f, 0f }, 4, noir, rng); }
        // Braises : fines fentes incandescentes, plaquées sur l'écorce.
        for (int i = 0; i < 13; i++)
        {
            float t = 0.02f + 0.55f * rng.R(0, 1) * rng.R(0.2f, 1), a = rng.R(0, 6.28f), l = h * rng.R(0.012f, 0.045f); int k = 1 + Mathf.Clamp((int)(t * 5), 0, 4); var o = pts[k].Lerp(pts[k + 1], t * 5 % 1f); float q = Mathf.Lerp(ray[k], ray[k + 1], t * 5 % 1f) * 1.06f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var u = new Vector3(-d.Z, 0, d.X) * q * rng.R(0.05f, 0.10f); var b = new Color(1f, rng.R(0.24f, 0.40f), 0.07f, 0.1f); var p = o + d * q;
            m.Lueur.TriDehors(p - Vector3.Up * l, p + u, p + Vector3.Up * l * 1.2f, o, b); m.Lueur.TriDehors(p - Vector3.Up * l, p - u, p + Vector3.Up * l * 1.2f, o, b);
        }
        return m;
    }

    /// <summary>Bombe volcanique : bloc noir craquelé, le cœur encore rouge.</summary>
    public static ModelePlante Bombe(int graine, float t)
    {
        var rng = new Random(graine); var m = new ModelePlante { RayonTronc = t * 0.46f, HauteurTronc = t * 0.35f };
        var braise = new Color(1f, 0.33f, 0.08f, 0.1f);
        var pts = new List<Vector3>(); for (int i = 0; i < 17; i++) { float y = 1 - 2 * (i + 0.5f) / 17, a = i * 2.39996f, q = Mathf.Sqrt(1 - y * y); pts.Add(new Vector3(Mathf.Cos(a) * q, y * 0.8f, Mathf.Sin(a) * q) * t * 0.5f * rng.R(0.86f, 1.06f) + Vector3.Up * t * 0.18f); }
        // Le cœur brille entre des plaques détachées.
        m.Lueur.Enveloppe(pts, (_, _) => Facettes.Nuance(braise, rng.R(0.6f, 1.1f)));
        var croute = new Facettes(); croute.Enveloppe(pts, (_, n) => Facettes.Nuance(new Color(0.105f, 0.095f, 0.095f), rng.R(0.75f, 1.25f) * (0.9f + 0.4f * Mathf.Max(n.Y, 0))));
        for (int i = 0; i < croute.V.Count; i += 3)
        {
            var c = (croute.V[i] + croute.V[i + 1] + croute.V[i + 2]) / 3; var n = croute.N[i]; float s = rng.R(0.80f, 0.95f); Vector3 P(int k) => c + (croute.V[i + k] - c) * s + n * t * 0.045f;
            m.Bois.Tri(P(0), P(1), P(2), croute.C[i]);
            for (int k = 0; k < 3; k++) { var a = P(k); var b = P((k + 1) % 3); var o = c - n * t * 0.05f; m.Bois.TriDehors(a, b, a.Lerp(b, 0.5f) - n * t * 0.09f, o, Facettes.Nuance(croute.C[i], 0.55f)); }
        }
        return m;
    }

    /// <summary>Volcan miniature pour le globe : cône, cratère rouge, coulées.</summary>
    public static ModelePlante VolcanDeLoin(int graine)
    {
        var rng = new Random(graine); var m = new ModelePlante(); const int k = 16; var prev = new Vector3[k]; (float r, float y)[] prof = { (1.05f, -0.03f), (0.74f, 0.20f), (0.47f, 0.50f), (0.28f, 0.86f), (0.22f, 1f), (0.15f, 0.82f) };
        for (int j = 0; j < prof.Length; j++)
        {
            var an = new Vector3[k];
            for (int i = 0; i < k; i++) { float a = (i + (j % 2) * 0.5f) * Mathf.Tau / k; an[i] = new Vector3(Mathf.Cos(a) * prof[j].r, prof[j].y * 0.8f * rng.R(0.95f, 1.05f), Mathf.Sin(a) * prof[j].r) * rng.R(0.95f, 1.05f); }
            if (j > 0) for (int i = 0; i < k; i++)
            {
                int i1 = (i + 1) % k; bool lave = (i is 3 or 9 or 14) && j is < 5; var c = Facettes.Nuance(new Color(0.17f, 0.13f, 0.13f).Lerp(new Color(0.30f, 0.15f, 0.11f), j / 5f), rng.R(0.85f, 1.15f)); var f = lave ? m.Lueur : m.Bois; if (lave) c = new Color(1f, 0.36f, 0.08f, 0f); var ax = new Vector3(0, j == 5 ? 2 : prof[j].y * 0.3f - 0.3f, 0);
                if (j % 2 == 1) { f.TriDehors(prev[i], prev[i1], an[i], ax, c); f.TriDehors(prev[i1], an[i1], an[i], ax, c); } else { f.TriDehors(prev[i], an[i], an[i1], ax, c); f.TriDehors(prev[i], prev[i1], an[i1], ax, c); }
            }
            prev = an;
        }
        for (int i = 0; i < k; i++) m.Lueur.TriDehors(prev[i], prev[(i + 1) % k], new Vector3(0, 0.68f, 0), Vector3.Down, new Color(1f, 0.5f, 0.12f, 0f));
        return m;
    }

    // ---------- Champs de soufre ----------

    /// <summary>Bouche de geyser : cône de concrétions en gradins, percé d'un puits noir.</summary>
    public static Facettes Bouche(int graine, float r, float h)
    {
        var rng = new Random(graine); var f = new Facettes(); const int k = 13; var prev = new Vector3[k];
        (float r, float y, Color c)[] prof = { (1.9f, -0.35f, new(0.80f, 0.66f, 0.30f)), (1.45f, 0.10f, new(0.84f, 0.74f, 0.44f)), (1.35f, 0.32f, new(0.86f, 0.82f, 0.68f)), (1.02f, 0.40f, new(0.80f, 0.56f, 0.24f)), (0.92f, 0.70f, new(0.86f, 0.82f, 0.70f)), (0.66f, 0.76f, new(0.72f, 0.42f, 0.18f)), (0.56f, 1.0f, new(0.86f, 0.80f, 0.66f)), (0.38f, 0.96f, new(0.55f, 0.36f, 0.20f)), (0.30f, 0.3f, new(0.10f, 0.09f, 0.08f)) };
        var forme = new float[k]; for (int i = 0; i < k; i++) forme[i] = rng.R(0.86f, 1.14f);
        for (int j = 0; j < prof.Length; j++)
        {
            var an = new Vector3[k]; for (int i = 0; i < k; i++) { float a = (i + (j % 2) * 0.5f) * Mathf.Tau / k, q = r * prof[j].r * forme[i] * rng.R(0.96f, 1.04f); an[i] = new Vector3(Mathf.Cos(a) * q, h * prof[j].y * rng.R(0.94f, 1.06f), Mathf.Sin(a) * q); }
            if (j > 0) for (int i = 0; i < k; i++)
            {
                int i1 = (i + 1) % k; var c = Facettes.Nuance(prof[j].c, rng.R(0.86f, 1.08f)); var ax = j == 8 ? new Vector3(0, h * 3f, 0) : new Vector3(0, h * prof[j].y * 0.5f - h * 0.6f, 0); if (j == 8) ax = (an[i] + prev[i]) * 0.5f * 3f;
                if (j % 2 == 1) { f.TriDehors(prev[i], prev[i1], an[i], ax, c); f.TriDehors(prev[i1], an[i1], an[i], ax, c); } else { f.TriDehors(prev[i], an[i], an[i1], ax, c); f.TriDehors(prev[i], prev[i1], an[i1], ax, c); }
            }
            prev = an;
        }
        for (int i = 0; i < k; i++) f.TriDehors(prev[i], prev[(i + 1) % k], new Vector3(0, h * 0.28f, 0), Vector3.Down * 5f, new Color(0.05f, 0.05f, 0.05f));
        return f;
    }

    /// <summary>Cheminées de soufre : colonnettes ventrues, incrustées d'aiguilles jaunes.</summary>
    public static ModelePlante Cheminee(int graine, float h)
    {
        var rng = new Random(graine); var m = new ModelePlante { RayonTronc = h * 0.20f, HauteurTronc = h * 0.5f }; var pierre = new Color(0.60f, 0.53f, 0.38f); var jaune = new Color(0.86f, 0.74f, 0.20f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 2.1f + rng.R(-0.3f, 0.3f), d = i == 0 ? 0 : h * 0.24f, l = h * (i == 0 ? 1f : rng.R(0.3f, 0.65f)), r = h * (i == 0 ? 0.15f : 0.11f); var p = new Vector3(Mathf.Cos(a) * d, -0.25f, Mathf.Sin(a) * d);
            m.Bois.Tube(new[] { p, p + Vector3.Up * l * 0.3f, p + new Vector3(rng.R(-0.04f, 0.04f) * h, l * 0.62f, rng.R(-0.04f, 0.04f) * h), p + new Vector3(rng.R(-0.05f, 0.05f) * h, l, rng.R(-0.05f, 0.05f) * h) }, new[] { r * 1.6f, r * 1.05f, r * 0.92f, r * 0.52f }, 8, Facettes.Nuance(pierre, rng.R(0.85f, 1.15f)), rng, 0.12f, 0.2f);
            for (int k = 0; k < 9; k++) { float b = rng.R(0, 6.28f), y = l * rng.R(0.35f, 1f); var o = p + new Vector3(Mathf.Cos(b) * r * 0.75f, y, Mathf.Sin(b) * r * 0.75f); var dir = (new Vector3(Mathf.Cos(b), rng.R(0.2f, 1.2f), Mathf.Sin(b))).Normalized(); m.Bois.Tube(new[] { o, o + dir * h * rng.R(0.05f, 0.11f) }, new[] { h * 0.030f, 0f }, 4, Facettes.Nuance(jaune, rng.R(0.8f, 1.15f)), rng, 0.05f); }
        }
        return m;
    }

    /// <summary>Croûte craquelée : plaques soulevées au bord des sources.</summary>
    public static Facettes Croute(int graine)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.05f + rng.R(-0.3f, 0.3f), d = rng.R(0.35f, 0.75f); var c = new Vector3(Mathf.Cos(a) * d, 0.02f, Mathf.Sin(a) * d); var pente = new Vector3(rng.R(-0.35f, 0.35f), 1, rng.R(-0.35f, 0.35f)).Normalized(); var b = Planete.Base(pente); int n = rng.Next(5, 7); var col = Facettes.Nuance(new Color(0.86f, 0.80f, 0.58f), rng.R(0.82f, 1.08f)); var an = new Vector3[n];
            for (int k = 0; k < n; k++) { float g = k * Mathf.Tau / n; an[k] = c + (b.X * Mathf.Cos(g) + b.Z * Mathf.Sin(g)) * rng.R(0.24f, 0.40f) + pente * 0.07f; }
            for (int k = 0; k < n; k++) { int k1 = (k + 1) % n; f.TriDehors(c + pente * 0.08f, an[k], an[k1], c - pente, col); var bas = (an[k] + an[k1]) * 0.5f - pente * 0.16f; f.TriDehors(an[k], an[k1], bas, c, Facettes.Nuance(new Color(0.62f, 0.42f, 0.18f), rng.R(0.8f, 1.1f))); }
        }
        return f;
    }

    // ---------- Forêt de cristal ----------

    /// <summary>Un cristal : prisme net à pans plats, pointe biseautée. L'alpha descend vers la pointe, plus lumineuse.</summary>
    public static void Aiguille(Facettes f, Random rng, Vector3 pied, Vector3 axe, float l, float r, Color col, float eclat = 1f, int cotes = 6)
    {
        axe = axe.Normalized(); var b = Planete.Base(axe); float ph = rng.R(0, 6.28f); var bas = new Vector3[cotes]; var mi = new Vector3[cotes]; var ep = new Vector3[cotes];
        var pointe = pied + axe * l + (b.X * rng.R(-0.35f, 0.35f) + b.Z * rng.R(-0.35f, 0.35f)) * r;
        for (int k = 0; k < cotes; k++)
        {
            float a = ph + k * Mathf.Tau / cotes, q = r * rng.R(0.84f, 1.12f); var d = b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a);
            bas[k] = pied + d * q * 0.72f; mi[k] = pied + axe * l * 0.40f + d * q * 0.94f; ep[k] = pied + axe * l * rng.R(0.70f, 0.82f) + d * q;
        }
        Color C(float t, float n) { var c = Facettes.Nuance(col, Mathf.Lerp(0.42f, 1.15f, t) * n); c.A = Mathf.Lerp(0.96f, 0.30f, t * eclat); return c; }
        var ax = pied + axe * l * 0.5f;
        if (!f.Seul(() =>
        {
            for (int k = 0; k < cotes; k++)
            {
                int k1 = (k + 1) % cotes; float n = rng.R(0.78f, 1.18f); Color c0 = C(0, n), c1 = C(0.42f, n), c2 = C(0.8f, n), c3 = C(1f, n * 1.05f);
                f.TriDehors(bas[k], bas[k1], mi[k], ax, c0, c0, c1); f.TriDehors(bas[k1], mi[k1], mi[k], ax, c0, c1, c1);
                f.TriDehors(mi[k], mi[k1], ep[k], ax, c1, c1, c2); f.TriDehors(mi[k1], ep[k1], ep[k], ax, c1, c2, c2);
                f.TriDehors(ep[k], ep[k1], pointe, ax, c2, c2, c3);
            }
        })) return;
        // De loin : le même cristal en moins de pans, sans son anneau du milieu, puis sans pied.
        void Reduit(Facettes g, int c, bool pied0)
        {
            for (int k = 0; k < c; k++)
            {
                int a = k * cotes / c, b = (k + 1) % c * cotes / c; float n = 0.86f + (k * 3 % 4) * 0.08f; Color c0 = C(0, n), c2 = C(0.8f, n), c3 = C(1f, n * 1.05f);
                if (pied0) { g.TriDehors(bas[a], bas[b], ep[a], ax, c0, c0, c2); g.TriDehors(bas[b], ep[b], ep[a], ax, c0, c2, c2); } else g.TriDehors(pied, ep[b], ep[a], ax, c0, c2, c2);
                g.TriDehors(ep[a], ep[b], pointe, ax, c2, c2, c3);
            }
        }
        Reduit(f.Moyen, cotes > 5 ? 4 : 3, true); Reduit(f.Loin, 3, l > 2.5f);
    }

    /// <summary>Gerbe de grands cristaux autour d'une lame maîtresse.</summary>
    public static ModelePlante GrandCristal(int graine, float h, Color col, Color second)
    {
        var rng = new Random(graine); var m = new ModelePlante { RayonTronc = h * 0.11f, HauteurTronc = h * 0.6f };
        float a0 = rng.R(0, 6.28f); Aiguille(m.Lueur, rng, Vector3.Down * h * 0.06f, new Vector3(Mathf.Cos(a0) * 0.12f, 1, Mathf.Sin(a0) * 0.12f), h * 1.06f, h * 0.095f, col);
        int n = rng.Next(5, 8);
        for (int i = 0; i < n; i++)
        {
            float a = a0 + i * 2.4f + rng.R(-0.3f, 0.3f), inc = rng.R(0.25f, 0.85f), l = h * rng.R(0.22f, 0.62f) * (1.15f - inc * 0.4f); var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(inc), Mathf.Cos(inc), Mathf.Sin(a) * Mathf.Sin(inc));
            Aiguille(m.Lueur, rng, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * h * 0.075f - Vector3.Up * h * 0.05f, d, l, l * rng.R(0.09f, 0.14f), i % 3 == 1 ? second : col);
        }
        // Socle de roche éclatée.
        for (int i = 0; i < 5; i++) { float a = i * 1.2566f + rng.R(-0.3f, 0.3f), r = h * rng.R(0.07f, 0.12f); Masse(m.Bois, rng, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * h * 0.14f, new Vector3(r, r * 0.55f, r), new Color(0.13f, 0.13f, 0.19f, 1f), 0.3f, 0.6f); }
        return m;
    }

    /// <summary>Arbre pétrifié : fût de pierre sombre et brillante, houppier d'éclats dressés.</summary>
    public static ModelePlante ArbreCristal(int graine, float h, Color col, Color second)
    {
        var rng = new Random(graine); var pierre = new Color(0.17f, 0.165f, 0.24f, 0.35f); float r = h * 0.040f; var m = new ModelePlante { RayonTronc = r * 1.2f, HauteurTronc = h * 0.5f };
        float cap = rng.R(0, 6.28f); var inc = new Vector3(Mathf.Cos(cap), 0, Mathf.Sin(cap)) * h * 0.07f; var nd = new Vector3(0, h * 0.44f, 0) + inc;
        m.Bois.Tube(new[] { new Vector3(0, -0.4f, 0), new Vector3(0, 0.3f, 0), new Vector3(0, h * 0.2f, 0) + inc * 0.2f, nd }, new[] { r * 2f, r * 1.25f, r * 0.95f, r * 0.8f }, 6, pierre, rng, 0.10f, 0.25f);
        for (int i = 0; i < 5; i++) { float a = i * 1.2566f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); m.Bois.Tube(new[] { d * r * 0.4f + Vector3.Up * r * 1.8f, d * r * 2.2f + Vector3.Up * r * 0.4f, d * r * 4.6f - Vector3.Up * 0.3f }, new[] { r * 0.5f, r * 0.36f, 0f }, 4, pierre, rng); }
        int n = rng.Next(5, 7);
        for (int i = 0; i < n; i++)
        {
            float a = cap + i * Mathf.Tau / n + rng.R(-0.3f, 0.3f), e = h * rng.R(0.14f, 0.30f), y = h * rng.R(0.58f, 0.78f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var bout = i == 0 ? nd + Vector3.Up * h * 0.26f : d * e + Vector3.Up * y + inc;
            m.Bois.Tube(new[] { nd - Vector3.Up * 0.1f, nd.Lerp(bout, 0.5f) + d * h * 0.02f, bout }, new[] { r * 0.62f, r * 0.42f, r * 0.25f }, 5, pierre, rng, 0.12f, 0.25f);
            int k = rng.Next(6, 9);
            for (int j = 0; j < k; j++)
            {
                float b = j * 2.4f, v = j == 0 ? 0.1f : rng.R(0.35f, 1.35f), l = h * rng.R(0.11f, 0.24f) * (j == 0 ? 1.25f : 1f); var q = (d * 0.35f + new Vector3(Mathf.Cos(b) * Mathf.Sin(v), Mathf.Cos(v), Mathf.Sin(b) * Mathf.Sin(v))).Normalized();
                Aiguille(m.Lueur, rng, bout - q * l * 0.12f, q, l, l * rng.R(0.10f, 0.15f), rng.NextDouble() < 0.25 ? second : col, 1f, 5);
            }
        }
        return m;
    }

    /// <summary>Tapis de petits éclats.</summary>
    public static Facettes Eclats(int graine, Color col)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 6; i++) { float a = i * 2.4f, d = rng.R(0.02f, 0.34f), l = rng.R(0.16f, 0.55f), v = rng.R(0.05f, 0.7f); Aiguille(f, rng, new Vector3(Mathf.Cos(a) * d, -0.05f, Mathf.Sin(a) * d), new Vector3(Mathf.Cos(a) * Mathf.Sin(v), Mathf.Cos(v), Mathf.Sin(a) * Mathf.Sin(v)), l, l * 0.13f, col, 1.1f, 4); }
        return f;
    }

    // ---------- Terres foudroyées ----------

    /// <summary>Arbre fendu par la foudre : deux moitiés écartées, bois clair à vif, cœur rougeoyant.</summary>
    public static ModelePlante Fendu(int graine, float h)
    {
        var rng = new Random(graine); var ecorce = new Color(0.125f, 0.118f, 0.122f); var chair = new Color(0.46f, 0.37f, 0.27f); float r = h * 0.055f; var m = new ModelePlante { RayonTronc = r * 1.15f, HauteurTronc = h * 0.42f };
        float cap = rng.R(0, 6.28f), yf = h * rng.R(0.16f, 0.28f); var cote = new Vector3(Mathf.Cos(cap), 0, Mathf.Sin(cap));
        m.Bois.Tube(new[] { new Vector3(0, -0.4f, 0), new Vector3(0, 0.3f, 0), new Vector3(0, yf, 0) }, new[] { r * 1.9f, r * 1.25f, r * 1.05f }, 8, ecorce, rng, 0.13f, 0.2f);
        for (int s = -1; s <= 1; s += 2)
        {
            float l = h * rng.R(0.5f, 0.78f), ec = rng.R(0.20f, 0.52f); var pts = new List<Vector3>(); var ray = new List<float>();
            for (int i = 0; i <= 5; i++) { float t = i / 5f; pts.Add(cote * s * (r * 0.5f + ec * l * Mathf.Pow(t, 1.5f)) + new Vector3(0, yf - 0.25f + l * (t - 0.18f * t * t * ec * 2), 0) + rng.Dir() * h * 0.014f * i); ray.Add(i == 5 ? 0 : r * Mathf.Lerp(0.82f, 0.22f, t)); }
            m.Bois.Tube(pts, ray, 6, ecorce, rng, 0.16f, 0.2f);
            // Face interne à vif, tournée vers l'autre moitié : lame de bois clair, veine de braise.
            var w = cote.Cross(Vector3.Up);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = pts[i] - cote * s * ray[i] * 0.93f, q = pts[i + 1] - cote * s * ray[i + 1] * 0.93f; float a = ray[i] * 0.78f, b = ray[i + 1] * 0.78f; var dd = pts[i] + cote * s; var c = Facettes.Nuance(chair, Mathf.Lerp(0.55f, 1.05f, i / 3f) * rng.R(0.9f, 1.1f));
                m.Bois.TriDehors(p - w * a, p + w * a, q + w * b, dd, c); m.Bois.TriDehors(p - w * a, q + w * b, q - w * b, dd, c);
                if (i < 2) { var br = new Color(1f, 0.40f, 0.14f, 0.15f); var o = -cote * s * 0.012f; m.Lueur.TriDehors(p + o - w * a * 0.22f, p + o + w * a * 0.22f, q + o, dd, br); }
            }
            for (int i = 0; i < 4; i++) { int k = rng.Next(2, 5); var d = (cote * s * 0.6f + rng.Dir() * 0.8f + Vector3.Up * 0.35f).Normalized(); float lb = h * rng.R(0.08f, 0.22f); var c = pts[k] + d * lb * 0.55f; m.Bois.Tube(new[] { pts[k], c, c + (d + rng.Dir() * 0.7f).Normalized() * lb * 0.5f }, new[] { ray[k] * 0.55f + 0.01f, ray[k] * 0.3f + 0.01f, 0f }, 4, ecorce, rng, 0.15f); }
        }
        for (int i = 0; i < 6; i++) { float a = i * 1.05f + rng.R(-0.2f, 0.2f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); m.Bois.Tube(new[] { d * r * 0.4f + Vector3.Up * r * 1.8f, d * r * 2.1f + Vector3.Up * r * 0.4f, d * r * 4.8f - Vector3.Up * 0.35f }, new[] { r * 0.5f, r * 0.36f, 0f }, 4, ecorce, rng); }
        // Échardes au pied.
        for (int i = 0; i < 5; i++) { float a = rng.R(0, 6.28f), d = rng.R(0.12f, 0.3f) * h; var p = new Vector3(Mathf.Cos(a) * d, 0.03f, Mathf.Sin(a) * d); m.Bois.Tube(new[] { p, p + (rng.Dir() * new Vector3(1, 0.25f, 1)).Normalized() * h * 0.08f }, new[] { r * 0.14f, 0f }, 3, Facettes.Nuance(chair, 0.8f), rng); }
        return m;
    }

    /// <summary>Aiguille de roche ferreuse, striée de verre : la foudre la préfère à tout.</summary>
    public static ModelePlante Paratonnerre(int graine, float h)
    {
        var rng = new Random(graine); var m = new ModelePlante { RayonTronc = h * 0.12f, HauteurTronc = h * 0.6f }; var roche = new Color(0.135f, 0.14f, 0.16f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 2.4f, l = h * (i == 0 ? 1f : rng.R(0.22f, 0.62f)), v = i == 0 ? 0.05f : rng.R(0.10f, 0.38f); var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(v), Mathf.Cos(v), Mathf.Sin(a) * Mathf.Sin(v));
            Aiguille(m.Bois, rng, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (i == 0 ? 0 : h * 0.09f) - Vector3.Up * 0.6f, d, l, l * (i == 0 ? 0.095f : 0.14f), roche, 0f, 5);
        }
        m.Bois.Repeint(c => c with { A = 0.8f });
        // Traînées vitrifiées qui descendent de la pointe.
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f + rng.R(-0.4f, 0.4f); var p = new Vector3(0, h * 0.86f, 0); var pts = new List<Vector3>(); var ray = new List<float>();
            for (int k = 0; k < 7; k++) { float t = k / 6f, q = h * Mathf.Lerp(0.022f, 0.088f, Mathf.Min(1, t * 1.3f)); pts.Add(new Vector3(Mathf.Cos(a) * q, h * Mathf.Lerp(0.90f, 0.25f, t), Mathf.Sin(a) * q)); ray.Add(k == 6 ? 0 : h * 0.0075f); a += rng.R(-0.35f, 0.35f); }
            m.Lueur.Tube(pts, ray, 4, new Color(0.52f, 0.68f, 0.95f, 0.55f), rng, 0.3f);
        }
        return m;
    }

    /// <summary>Fulgurite : la foudre figée dans le sol, tubes de verre ramifiés.</summary>
    public static ModelePlante Fulgurite(int graine, float h)
    {
        var rng = new Random(graine); var m = new ModelePlante { RayonTronc = h * 0.09f, HauteurTronc = h * 0.4f }; var verre = new Color(0.27f, 0.36f, 0.48f, 0.80f);
        void Bras(Vector3 p, Vector3 d, float l, float r, int niv)
        {
            var pts = new List<Vector3> { p }; var ray = new List<float> { r }; int n = 3;
            for (int i = 1; i <= n; i++) { d = (d + rng.Dir() * 0.55f + Vector3.Up * 0.14f).Normalized(); p += d * l / n; pts.Add(p); ray.Add(niv == 0 && i == n ? 0 : r * Mathf.Lerp(1, 0.6f, i / (float)n)); }
            m.Lueur.Tube(pts, ray, 5, verre with { A = niv == 0 ? 0.45f : 0.85f }, rng, 0.26f, 0.3f);
            if (niv == 0) return;
            int b = rng.Next(2, 4); for (int i = 0; i < b; i++) Bras(pts[^1] - d * l * 0.12f * i, (d * 0.6f + rng.Dir() * 0.9f + Vector3.Up * 0.3f).Normalized(), l * rng.R(0.55f, 0.8f), r * 0.6f, niv - 1);
        }
        Bras(Vector3.Down * 0.15f, Vector3.Up, h * 0.42f, h * 0.075f, 2); if (rng.NextDouble() < 0.6) Bras(new Vector3(h * 0.12f, -0.15f, 0), new Vector3(0.6f, 1, 0.2f).Normalized(), h * 0.28f, h * 0.05f, 1);
        // Sable fondu, en flaque noire et brillante.
        const int k = 11; var an = new Vector3[k]; for (int i = 0; i < k; i++) { float a = i * Mathf.Tau / k, q = h * rng.R(0.32f, 0.62f); an[i] = new Vector3(Mathf.Cos(a) * q, 0.035f, Mathf.Sin(a) * q); }
        for (int i = 0; i < k; i++) m.Bois.TriDehors(new Vector3(0, 0.10f, 0), an[i], an[(i + 1) % k], Vector3.Down, new Color(0.10f, 0.115f, 0.14f, 0.55f));
        return m;
    }
}
