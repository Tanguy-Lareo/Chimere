using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>Arbre généré : maillage et extrémités de rameaux (pour les feuilles et les fruits).</summary>
public class ModeleArbre
{
    public Facettes Bois = new();
    public readonly List<(Vector3 pos, Vector3 dir)> Bouts = new();
    public float RayonTronc, HauteurTronc;
}

public class ModeleRocher
{
    public Facettes Forme = new();
    public Vector3[] Points;
}

/// <summary>Modèles 3D du décor, entièrement générés par code (aucun fichier importé).</summary>
public static partial class Modeles
{
    static float R(this Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    static Vector3 Dir(this Random r)
    {
        float y = r.R(-1, 1), a = r.R(0, Mathf.Tau), h = Mathf.Sqrt(1 - y * y);
        return new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h);
    }

    // ---------- Arbres noueux ----------

    /// <param name="etale">0 : élancé ; 1 : branches basses et horizontales (bosquet).</param>
    public static ModeleArbre Arbre(int graine, float hauteur, float rayon, float etale, Color ecorce, bool couvert = false)
    {
        var rng = new Random(graine);
        var m = new ModeleArbre { RayonTronc = rayon }; m.Bois.Couvert = couvert;
        float lt = hauteur * Mathf.Lerp(0.46f, 0.30f, etale);
        m.HauteurTronc = lt;

        // Tronc tordu, qui penche, avec empattement.
        var pts = new List<Vector3>(); var ray = new List<float>();
        float cap = rng.R(0, Mathf.Tau);
        var d = new Vector3(Mathf.Cos(cap) * 0.28f, 1, Mathf.Sin(cap) * 0.28f).Normalized();
        var p = new Vector3(0, -0.5f, 0);
        pts.Add(p); ray.Add(rayon * 1.75f);
        p += new Vector3(0, 0.62f, 0); pts.Add(p); ray.Add(rayon * 1.22f);
        const int seg = 6;
        for (int i = 1; i <= seg; i++)
        {
            d = (d + rng.Dir() * 0.34f + Vector3.Up * 0.16f).Normalized();
            p += d * lt / seg * rng.R(0.85f, 1.15f);
            pts.Add(p); ray.Add(rayon * Mathf.Lerp(1f, 0.66f, i / (float)seg) * rng.R(0.9f, 1.14f));
        }
        m.Bois.Tube(pts, ray, 8, ecorce, rng, 0.14f, 0.16f);

        // Racines qui courent hors du sol.
        int nr = rng.Next(5, 8);
        for (int i = 0; i < nr; i++)
        {
            float a = (i + rng.R(-0.3f, 0.3f)) * Mathf.Tau / nr;
            var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = new Vector3(-o.Z, 0, o.X) * rng.R(-0.5f, 0.5f);
            float l = rayon * rng.R(3.2f, 5.5f);
            m.Bois.Tube(new[] { o * rayon * 0.35f + Vector3.Up * rayon * 2.0f, o * rayon * 1.15f + Vector3.Up * rayon * 0.55f, (o + t * 0.4f) * l * 0.6f + Vector3.Up * 0.03f, (o + t) * l - Vector3.Up * 0.35f },
                new[] { rayon * 0.42f, rayon * 0.40f, rayon * 0.24f, 0f }, 5, Facettes.Nuance(ecorce, 0.92f), rng);
        }

        // Charpentières.
        int nc = rng.Next(4, 6);
        float dec = rng.R(0, Mathf.Tau);
        for (int i = 0; i < nc; i++)
        {
            int k = pts.Count - 1 - (i < 2 ? 0 : rng.Next(0, 3));
            float a = dec + i * Mathf.Tau / nc + rng.R(-0.35f, 0.35f);
            float montee = i == 0 ? rng.R(0.9f, 1.5f) : Mathf.Lerp(rng.R(0.35f, 1.0f), rng.R(0.1f, 0.5f), etale);
            var dir = new Vector3(Mathf.Cos(a), montee, Mathf.Sin(a)).Normalized();
            Branche(m, rng, pts[k] - d * rayon * 0.2f, dir, (hauteur - lt) * rng.R(0.85f, 1.25f) * Mathf.Lerp(1f, 1.15f, etale), ray[k] * rng.R(0.55f, 0.72f), 1, etale, ecorce);
        }
        return m;
    }

    static void Branche(ModeleArbre m, Random rng, Vector3 p, Vector3 dir, float lon, float ray, int niv, float etale, Color col)
    {
        int seg = niv == 1 ? 7 : niv == 2 ? 5 : 3;
        int cotes = niv == 1 ? 6 : niv == 2 ? 4 : 3;
        float coude = niv == 1 ? 0.42f : niv == 2 ? 0.55f : 0.5f;
        float montee = niv == 1 ? Mathf.Lerp(0.10f, 0.02f, etale) : niv == 2 ? 0.08f : 0.05f;
        var pts = new List<Vector3> { p }; var rays = new List<float> { ray };
        var dirs = new List<Vector3> { dir };
        for (int i = 1; i <= seg; i++)
        {
            dir = (dir + rng.Dir() * coude + Vector3.Up * montee).Normalized();
            p += dir * lon / seg * rng.R(0.75f, 1.25f);
            pts.Add(p); dirs.Add(dir);
            rays.Add(i == seg ? 0f : ray * Mathf.Pow(1f - i / (float)seg, 0.8f) * rng.R(0.88f, 1.2f));
        }
        m.Bois.Tube(pts, rays, cotes, Facettes.Nuance(col, niv == 1 ? 0.95f : 0.82f), rng, 0.16f, 0.15f);
        if (niv == 3) { m.Bouts.Add((p, dir)); return; }
        int n = niv == 1 ? rng.Next(5, 7) : rng.Next(3, 5);
        for (int i = 0; i < n; i++)
        {
            int k = 1 + (int)((i + rng.R(0f, 0.9f)) / n * (seg - 1));
            k = Mathf.Clamp(k, 1, seg - 1);
            var lat = rng.Dir(); lat = (lat - dirs[k] * lat.Dot(dirs[k])).Normalized();
            if (niv == 1 && lat.Y < -0.4f) lat.Y *= -0.5f;
            var nd = (dirs[k] * 0.62f + lat * rng.R(0.7f, 1.1f)).Normalized();
            Branche(m, rng, pts[k], nd, lon * rng.R(0.34f, 0.55f), Mathf.Max(rays[k] * rng.R(0.5f, 0.68f), 0.012f), niv + 1, etale, col);
        }
    }

    /// <summary>Quelques feuilles sèches pendantes au bout des rameaux.</summary>
    public static Facettes Feuillage(ModeleArbre a, int graine, float part, Color col)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        foreach (var (pos, dir) in a.Bouts)
        {
            if (rng.NextDouble() > part) continue;
            int n = rng.Next(2, 5);
            for (int i = 0; i < n; i++)
            {
                var axe = (dir * rng.R(0.2f, 0.9f) + rng.Dir() * 0.7f + Vector3.Down * 0.45f).Normalized();
                var cote = axe.Cross(rng.Dir()).Normalized();
                f.Feuille(pos - dir * rng.R(0f, 0.35f), axe, cote, rng.R(0.26f, 0.44f), rng.R(0.12f, 0.19f), Facettes.Nuance(col, rng.R(0.7f, 1.25f)));
            }
        }
        return f;
    }

    public static Facettes Fruit(int graine)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        var pts = new List<Vector3>();
        for (int i = 0; i < 26; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / 26, a = i * 2.39996f, h = Mathf.Sqrt(1 - y * y);
            pts.Add(new Vector3(Mathf.Cos(a) * h, y * 0.95f, Mathf.Sin(a) * h) * 0.15f * rng.R(0.95f, 1.05f));
        }
        var col = new Color(0.88f, 0.42f, 0.13f);
        f.Enveloppe(pts, (_, _) => Facettes.Nuance(col, rng.R(0.78f, 1.12f)));
        f.Tube(new[] { new Vector3(0, 0.12f, 0), new Vector3(0.02f, 0.24f, 0.01f), new Vector3(0, 0.40f, 0) }, new[] { 0.014f, 0.011f, 0.01f }, 3, new Color(0.1f, 0.085f, 0.075f), rng);
        var vert = new Color(0.30f, 0.40f, 0.15f);
        f.Feuille(new Vector3(0, 0.27f, 0), new Vector3(0.8f, -0.45f, 0.2f).Normalized(), new Vector3(-0.2f, 0, 0.9f).Normalized(), 0.36f, 0.16f, vert);
        f.Feuille(new Vector3(0, 0.30f, 0), new Vector3(-0.7f, -0.3f, -0.5f).Normalized(), new Vector3(0.5f, 0, -0.8f).Normalized(), 0.30f, 0.14f, vert);
        return f;
    }

    // ---------- Pierre ----------

    static readonly Color Gris = new(0.37f, 0.36f, 0.355f);

    /// <summary>Bloc anguleux : enveloppe convexe d'un nuage de points écrasé ; la base est enterrée.</summary>
    public static ModeleRocher Rocher(int graine, Vector3 taille, int points = 17, Color? teinte = null)
    {
        var rng = new Random(graine);
        var col = teinte ?? Gris;
        var m = new ModeleRocher();
        var pts = new List<Vector3>();
        while (pts.Count < points)
        {
            var d = rng.Dir();
            // Super-ellipsoïde : plus proche du bloc que de la boule.
            float f = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.X), 4) + Mathf.Pow(Mathf.Abs(d.Y), 4) + Mathf.Pow(Mathf.Abs(d.Z), 4), -0.25f);
            var q = d * f * rng.R(0.82f, 1.08f);
            q.Y = Mathf.Max(q.Y, -0.5f);
            q.X += q.Y * 0.22f;
            pts.Add(q * taille * 0.5f);
        }
        m.Points = pts.ToArray();
        m.Forme.Enveloppe(pts, (_, n) => Facettes.Nuance(col, rng.R(0.82f, 1.10f) * (0.82f + 0.32f * Mathf.Max(n.Y, 0))));
        return m;
    }

    /// <summary>Orgues basaltiques : prismes hexagonaux serrés, sommets brisés en gradins.</summary>
    public static Facettes Basalte(int graine, float rayon, float cote, float hauteur, float allonge = 1f, float brume = 1f)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        float dx = cote * 1.5f, dz = cote * Mathf.Sqrt(3f);
        int ni = Mathf.CeilToInt(rayon * allonge / dx), nj = Mathf.CeilToInt(rayon / dz);
        for (int i = -ni; i <= ni; i++) for (int j = -nj; j <= nj; j++)
        {
            float x = i * dx, z = (j + (i & 1) * 0.5f) * dz;
            float e = Mathf.Sqrt(x * x / (allonge * allonge) + z * z) / rayon;
            if (e > 1f + rng.R(-0.18f, 0.02f)) continue;
            // Paliers par paquets de colonnes : gradins nets, comme sur l'image 07.
            float bx = x / cote + 1.3f * Bruit.Perlin(x / cote / 3f, z / cote / 3f, graine), bz = z / cote;
            float paquet = Bruit.Alea(Mathf.FloorToInt(bx / 6.5f), Mathf.FloorToInt(bz / 7f), graine);
            float h = hauteur * Mathf.Lerp(1f, 0.30f, Mathf.Pow(e, 2f)) * Mathf.Lerp(0.6f, 1f, paquet) * (rng.NextDouble() < 0.2 ? rng.R(0.72f, 0.92f) : rng.R(0.95f, 1.02f));
            Prisme(f, rng, new Vector3(x, 0, z), cote * rng.R(0.96f, 1.03f), h, brume);
        }
        return f;
    }

    static void Prisme(Facettes f, Random rng, Vector3 c, float r, float h, float brume)
    {
        var bas = new Vector3[6]; var haut = new Vector3[6];
        var pente = new Vector2(rng.R(-0.22f, 0.22f), rng.R(-0.22f, 0.22f));
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.Tau / 6;
            var o = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            bas[k] = c + o + Vector3.Down * 14f;
            haut[k] = c + o * 0.97f + Vector3.Up * (h + o.X * pente.X + o.Z * pente.Y);
        }
        float t = rng.R(0.78f, 1.12f) * brume;
        var axe = c + Vector3.Up * h * 0.5f;
        for (int k = 0; k < 6; k++)
        {
            int k1 = (k + 1) % 6;
            var col = Facettes.Nuance(Gris, t * rng.R(0.72f, 0.98f));
            var pied = Facettes.Nuance(col, 0.75f);
            f.TriDehors(bas[k], bas[k1], haut[k1], axe, pied, pied, col);
            f.TriDehors(bas[k], haut[k1], haut[k], axe, pied, col, col);
        }
        var top = Facettes.Nuance(Gris, t * 1.25f);
        for (int k = 1; k < 5; k++) f.TriDehors(haut[0], haut[k], haut[k + 1], axe, top);
    }

    // ---------- Herbes ----------

    /// <summary>Touffe de lames pointues. Couleurs en dégradé de gris, teintées par l'instance.</summary>
    public static Facettes Touffe(int graine, int lames, float haut, float rayon, float largeur, bool detail)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        for (int i = 0; i < lames; i++)
        {
            float a = rng.R(0, Mathf.Tau), d = Mathf.Sqrt((float)rng.NextDouble()) * rayon;
            var o = new Vector3(Mathf.Cos(a) * d, -0.05f, Mathf.Sin(a) * d);
            float b = rng.R(0, Mathf.Tau);
            var cote = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
            var penche = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rng.R(0.1f, 0.5f) + rng.Dir() * 0.14f;
            float h = haut * rng.R(0.5f, 1.1f), l = largeur * rng.R(0.7f, 1.25f), t = rng.R(0.75f, 1.2f);
            Lame(f, o, cote, penche, h, l, t, detail);
        }
        return f;
    }

    static void Lame(Facettes f, Vector3 o, Vector3 cote, Vector3 penche, float h, float l, float t, bool detail)
    {
        Color G(float v) => new(v * t, v * t, v * t);
        penche.Y = 0;
        var pointe = o + Vector3.Up * h + penche * h;
        if (!detail) { f.Tri(o - cote * l, pointe, o + cote * l, G(0.42f), G(1.05f), G(0.42f)); return; }
        var m = o + Vector3.Up * h * 0.52f + penche * h * 0.30f;
        Vector3 a = o - cote * l * 0.5f, b = o + cote * l * 0.5f, c = m - cote * l * 0.42f, d = m + cote * l * 0.42f;
        if (!f.Seul(() =>
        {
            f.Tri(a, c, b, G(0.36f), G(0.78f), G(0.36f));
            f.Tri(b, c, d, G(0.36f), G(0.78f), G(0.78f));
            f.Tri(c, pointe, d, G(0.78f), G(1.12f), G(0.78f));
        })) return;
        // De loin : un seul pan un peu plus large, puis une lame sur deux, plus large encore.
        f.Moyen.Tri(a - cote * l * 0.15f, pointe, b + cote * l * 0.15f, G(0.38f), G(1.12f), G(0.38f));
        if (f._tour++ % 2 == 0) f.Loin.Tri(a - cote * l * 0.75f, pointe, b + cote * l * 0.75f, G(0.40f), G(1.10f), G(0.40f));
    }

    /// <summary>Bouquet de roseaux : longues lames raides et quelques massettes noires.</summary>
    public static Facettes Roseaux(int graine)
    {
        var rng = new Random(graine);
        var f = Touffe(graine + 1, 11, 1.75f, 0.30f, 0.055f, true);
        int n = rng.Next(1, 4);
        for (int i = 0; i < n; i++)
        {
            float a = rng.R(0, Mathf.Tau);
            var o = new Vector3(Mathf.Cos(a) * 0.2f, -0.2f, Mathf.Sin(a) * 0.2f);
            var haut = o + new Vector3(rng.R(-0.22f, 0.22f), rng.R(1.7f, 2.3f), rng.R(-0.22f, 0.22f));
            f.Tube(new[] { o, haut }, new[] { 0.013f, 0.009f }, 3, new Color(0.6f, 0.6f, 0.6f), rng);
            var axe = (haut - o).Normalized();
            f.Tube(new[] { haut - axe * 0.30f, haut - axe * 0.27f, haut - axe * 0.05f, haut + axe * 0.12f }, new[] { 0.012f, 0.036f, 0.034f, 0f }, 5, new Color(0.30f, 0.24f, 0.22f), rng, 0.05f);
        }
        return f;
    }

    /// <summary>Plante coriace du désert : rosette de dards épais.</summary>
    public static Facettes PlanteCoriace(int graine)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        int n = 15;
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.39996f, inc = Mathf.Lerp(1.35f, 0.25f, i / (float)n);
            var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(inc), Mathf.Cos(inc), Mathf.Sin(a) * Mathf.Sin(inc));
            float l = rng.R(0.5f, 0.85f);
            var col = new Color(0.36f, 0.45f, 0.30f);
            f.Tube(new[] { d * 0.04f, d * l * 0.4f, d * l + Vector3.Up * 0.12f * l }, new[] { 0.035f, 0.062f, 0f }, 3, Facettes.Nuance(col, rng.R(0.75f, 1.25f)), rng);
        }
        return f;
    }

    // ---------- Ossements ----------

    static readonly Color Os = new(0.74f, 0.69f, 0.58f);

    /// <summary>Cage thoracique échouée : échine courbe, côtes en arceaux, quelques-unes brisées.</summary>
    public static Facettes Carcasse(int graine, float t)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        const int n = 13;
        var ech = new Vector3[n]; var re = new float[n];
        for (int i = 0; i < n; i++)
        {
            float s = i / (float)(n - 1);
            ech[i] = new Vector3(Mathf.Sin(s * 2.6f) * 0.35f, 1.05f + 0.35f * Mathf.Sin(s * Mathf.Pi) - 1.15f * s * s * s, (s - 0.5f) * 4.6f) * t;
            re[i] = (i % 2 == 0 ? 0.105f : 0.062f) * t * (1f - 0.55f * s);
        }
        f.Tube(ech, re, 5, Os, rng, 0.12f);
        for (int i = 1; i < 9; i++) for (int c = -1; c <= 1; c += 2)
        {
            float s = i / (float)(n - 1), g = Mathf.Sin((s + 0.12f) * Mathf.Pi) * 0.95f * t;
            bool casse = rng.NextDouble() < 0.28;
            int k = casse ? 3 : 6;
            var pts = new Vector3[k]; var r = new float[k];
            for (int j = 0; j < k; j++)
            {
                float a = j / 5f * 2.45f;
                pts[j] = ech[i] + new Vector3(c * Mathf.Sin(a) * g * 0.82f, (Mathf.Cos(a) - 1) * g * 0.75f, -0.10f * j * t + rng.R(-0.03f, 0.03f));
                r[j] = Mathf.Lerp(0.050f, 0.026f, j / 5f) * t;
            }
            if (!casse) r[k - 1] = 0;
            f.Tube(pts, r, 4, Facettes.Nuance(Os, rng.R(0.82f, 1.05f)), rng, 0.1f);
        }
        f.Ajoute(Crane(graine + 7), new Transform3D(new Basis(Vector3.Up, 0.5f) * new Basis(Vector3.Right, 0.2f), new Vector3(0.55f, 0.18f, -2.95f) * t).ScaledLocal(Vector3.One * t));
        return f;
    }

    /// <summary>Crâne de grande bête à cornes, museau vers -Z.</summary>
    public static Facettes Crane(int graine)
    {
        var rng = new Random(graine);
        var f = new Facettes();
        void Bloc(Vector3[] demi, Color c)
        {
            var p = new List<Vector3>();
            foreach (var q in demi) { p.Add(q); if (Mathf.Abs(q.X) > 0.001f) p.Add(new Vector3(-q.X, q.Y, q.Z)); }
            f.Enveloppe(p, (_, _) => Facettes.Nuance(c, rng.R(0.84f, 1.06f)));
        }
        Bloc(new[] { new Vector3(0.17f, 0.10f, 0.30f), new Vector3(0.12f, 0.34f, 0.26f), new Vector3(0.21f, 0.27f, 0.02f), new Vector3(0.17f, 0.02f, 0.02f), new Vector3(0.10f, 0.36f, 0.0f), new Vector3(0.13f, 0.05f, -0.18f), new Vector3(0.09f, 0.25f, -0.2f) }, Os);
        Bloc(new[] { new Vector3(0.12f, 0.04f, -0.12f), new Vector3(0.09f, 0.26f, -0.14f), new Vector3(0.075f, 0.02f, -0.66f), new Vector3(0.05f, 0.13f, -0.70f), new Vector3(0.0f, 0.15f, -0.62f) }, Facettes.Nuance(Os, 0.94f));
        var noir = new Color(0.05f, 0.045f, 0.04f);
        Bloc(new[] { new Vector3(0.195f, 0.17f, -0.02f), new Vector3(0.195f, 0.25f, -0.05f), new Vector3(0.14f, 0.18f, -0.16f), new Vector3(0.14f, 0.25f, -0.13f), new Vector3(0.205f, 0.21f, 0.05f) }, noir);
        for (int c = -1; c <= 1; c += 2)
            f.Tube(new[] { new Vector3(c * 0.12f, 0.30f, 0.16f), new Vector3(c * 0.34f, 0.44f, 0.24f), new Vector3(c * 0.50f, 0.66f, 0.16f), new Vector3(c * 0.46f, 0.90f, 0.0f) },
                new[] { 0.062f, 0.052f, 0.034f, 0f }, 5, new Color(0.23f, 0.21f, 0.19f), rng, 0.08f);
        return f;
    }
}
