using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>Une plante : bois (collision au tronc), partie souple bercée par le vent, partie lumineuse.</summary>
public class ModelePlante
{
    public Facettes Bois = new(), Feuilles = new(), Lueur = new();
    public float RayonTronc, HauteurTronc;
    /// <summary>Points d'où peut pendre un fruit.</summary>
    public readonly List<Vector3> Fruits = new();
}

/// <summary>Végétation et reliefs propres à chaque biome, générés par code.</summary>
public static partial class Modeles
{
    // ---------- Briques ----------

    static readonly int[] Icosa = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
    static readonly (Vector3[] v, int[] t) Boule = Icosphere();

    static (Vector3[], int[]) Icosphere()
    {
        float p = 1.618034f;
        var v = new List<Vector3> { new(-1, p, 0), new(1, p, 0), new(-1, -p, 0), new(1, -p, 0), new(0, -1, p), new(0, 1, p), new(0, -1, -p), new(0, 1, -p), new(p, 0, -1), new(p, 0, 1), new(-p, 0, -1), new(-p, 0, 1) };
        for (int i = 0; i < 12; i++) v[i] = v[i].Normalized();
        var f = Icosa;
        var t = new List<int>(); var mil = new Dictionary<(int, int), int>();
        int M(int a, int b)
        {
            var k = a < b ? (a, b) : (b, a);
            if (!mil.TryGetValue(k, out int m)) { m = v.Count; v.Add(((v[a] + v[b]) / 2).Normalized()); mil[k] = m; }
            return m;
        }
        for (int i = 0; i < f.Length; i += 3)
        {
            int a = f[i], b = f[i + 1], c = f[i + 2], ab = M(a, b), bc = M(b, c), ca = M(c, a);
            t.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
        }
        return (v.ToArray(), t.ToArray());
    }

    /// <summary>Masse de feuillage : boule cabossée, claire dessus, sombre dessous.</summary>
    static void Masse(Facettes f, Random rng, Vector3 centre, Vector3 rayon, Color col, float bosse = 0.20f, float dessous = 0.50f)
    {
        var (v, t) = Boule;
        var p = new Vector3[v.Length];
        var q = new Quaternion(rng.Dir(), rng.R(0, 6));
        for (int i = 0; i < v.Length; i++) p[i] = centre + (q * v[i]) * rayon * rng.R(1 - bosse, 1 + bosse * 0.6f);
        bool alleger = f.Seul(() =>
        {
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = p[t[i]], b = p[t[i + 1]], c = p[t[i + 2]];
                var n = ((a + b + c) / 3f - centre) / rayon;
                f.TriDehors(a, b, c, centre, Facettes.Nuance(col, Mathf.Lerp(dessous, 1.12f, Bruit.Lisse(-0.9f, 0.9f, n.Y)) * rng.R(0.90f, 1.10f)));
            }
        });
        if (!alleger) return;
        // De loin : les vingt faces d'origine, aux mêmes bosses ; huit pour ce qui est petit, rien pour l'infime.
        float taille = Mathf.Max(rayon.X, rayon.Z); Color K(Vector3 m, int i) => Facettes.Nuance(col, Mathf.Lerp(dessous, 1.12f, Bruit.Lisse(-0.9f, 0.9f, ((m - centre) / rayon).Y)) * (0.95f + (i * 7 % 5) * 0.025f));
        void Vingt(Facettes g) { for (int i = 0; i < Icosa.Length; i += 3) { Vector3 a = p[Icosa[i]], b = p[Icosa[i + 1]], c = p[Icosa[i + 2]]; g.TriDehors(a, b, c, centre, K((a + b + c) / 3, i / 3)); } }
        void Huit(Facettes g) { for (int i = 0; i < 8; i++) { Vector3 a = centre + Vector3.Right * rayon.X * ((i & 1) * 2 - 1), b = centre + Vector3.Up * rayon.Y * ((i & 2) - 1), c = centre + Vector3.Back * rayon.Z * ((i & 4) / 2 - 1); g.TriDehors(a, b, c, centre, K((a + b + c) / 3, i)); } }
        if (taille > 0.35f) Vingt(f.Moyen); else if (taille > 0.03f) Huit(f.Moyen);
        if (taille > 0.9f) Vingt(f.Loin); else if (taille > 0.10f) Huit(f.Loin);
    }

    /// <summary>Longue feuille pliée en gouttière, en plusieurs segments qui retombent.</summary>
    static void Palme(Facettes f, Vector3 pied, float cap, float montee, float lon, float large, float chute, Color col, int seg = 5, float pli = 0.35f)
    {
        var dir = new Vector3(Mathf.Cos(cap), 0, Mathf.Sin(cap)); var cote = new Vector3(-dir.Z, 0, dir.X);
        Vector3 p = pied, pa = default, pb = default; float ang = montee; var axe = new Vector3[seg + 1]; var ga = new Vector3[seg + 1]; var dr = new Vector3[seg + 1];
        bool alleger = f.Seul(() =>
        {
            for (int i = 0; i <= seg; i++)
            {
                float s = i / (float)seg, l = large * Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Lerp(0.06f, 1f, s), 0.75f));
                var a = p + cote * l - Vector3.Up * l * pli; var b = p - cote * l - Vector3.Up * l * pli; axe[i] = p; ga[i] = a; dr[i] = b;
                if (i > 0)
                {
                    var c = Facettes.Nuance(col, Mathf.Lerp(0.72f, 1.12f, s)); var c2 = Facettes.Nuance(c, 0.84f);
                    var q = _pal;
                    f.Tri(q, p, a, c); f.Tri(q, a, pa, c); f.Tri(q, b, p, c2); f.Tri(q, pb, b, c2);
                }
                _pal = p; pa = a; pb = b;
                p += (dir * Mathf.Cos(ang) + Vector3.Up * Mathf.Sin(ang)) * lon / seg;
                ang -= chute / seg;
            }
        });
        if (!alleger) return;
        // De loin : trois articulations, puis deux pans à plat.
        int m1 = Mathf.Max(1, seg * 2 / 5), m2 = Mathf.Max(m1 + 1, seg * 7 / 10); int[] ids = { 0, m1, Mathf.Min(m2, seg), seg };
        for (int j = 1; j < 4; j++)
        {
            int i = ids[j], h = ids[j - 1]; if (i == h) continue; var c = Facettes.Nuance(col, Mathf.Lerp(0.72f, 1.12f, (i + h) * 0.5f / seg + 0.1f)); var c2 = Facettes.Nuance(c, 0.84f);
            f.Moyen.Tri(axe[h], axe[i], ga[i], c); f.Moyen.Tri(axe[h], ga[i], ga[h], c); f.Moyen.Tri(axe[h], dr[i], axe[i], c2); f.Moyen.Tri(axe[h], dr[h], dr[i], c2);
        }
        int mi = (seg + 1) / 2; f.Loin.Tri(axe[0], dr[mi], ga[mi], Facettes.Nuance(col, 0.84f)); f.Loin.Tri(ga[mi], dr[mi], axe[seg], Facettes.Nuance(col, 0.98f));
    }
    [ThreadStatic] static Vector3 _pal;

    static ModelePlante DeBois(ModeleArbre a) => new() { Bois = a.Bois, RayonTronc = a.RayonTronc, HauteurTronc = a.HauteurTronc };

    // ---------- Arbres ----------

    /// <summary>Grand arbre à houppier plein : masses de feuillage posées au bout des charpentières (images 02 et 06).</summary>
    public static ModelePlante Feuillu(int graine, float hauteur, float rayon, Color ecorce, Color feuille, float ampleur = 1f)
    {
        var rng = new Random(graine);
        var a = Arbre(graine, hauteur, rayon, 0.55f, ecorce, true);
        var m = DeBois(a);
        // Regroupe les bouts de rameaux : une masse par paquet, plus un cœur qui les relie.
        var reste = new List<Vector3>(); foreach (var (p, _) in a.Bouts) if (p.Y > a.HauteurTronc * 0.95f) reste.Add(p);
        var centre = Vector3.Zero; foreach (var p in reste) centre += p; centre /= Mathf.Max(reste.Count, 1);
        float r0 = hauteur * 0.21f * ampleur;
        Masse(m.Feuilles, rng, centre + Vector3.Up * r0 * 0.25f, new Vector3(1.35f, 0.95f, 1.35f) * r0, feuille);
        int n = 0;
        while (reste.Count > 0 && n < 11)
        {
            var g = reste[rng.Next(reste.Count)]; var s = Vector3.Zero; int k = 0;
            for (int i = reste.Count - 1; i >= 0; i--) if (reste[i].DistanceTo(g) < r0 * 1.15f) { s += reste[i]; k++; reste.RemoveAt(i); }
            if (k < 2) continue;
            float r = r0 * rng.R(0.72f, 1.05f);
            var c = centre.Lerp(s / k, 0.84f);
            Masse(m.Feuilles, rng, c, new Vector3(1.12f, 0.78f, 1.12f) * r, Facettes.Nuance(feuille, rng.R(0.86f, 1.12f)));
            for (int i = 0; i < 2; i++) { float t = rng.R(0, 6.28f); m.Fruits.Add(c + new Vector3(Mathf.Cos(t) * r * 0.75f, -r * 0.52f, Mathf.Sin(t) * r * 0.75f)); }
            n++;
        }
        return m;
    }

    /// <summary>Acacia : fût penché, bras ouverts en coupe, étages de feuillage plats.</summary>
    public static ModelePlante Acacia(int graine, float h)
    {
        var rng = new Random(graine);
        var bois = new Color(0.36f, 0.24f, 0.18f); var vert = new Color(0.44f, 0.46f, 0.18f);
        var m = new ModelePlante { RayonTronc = 0.24f * h / 6, HauteurTronc = h * 0.45f };
        float cap = rng.R(0, 6.28f); var inc = new Vector3(Mathf.Cos(cap), 0, Mathf.Sin(cap)) * h * 0.09f;
        var nd = new Vector3(0, h * 0.42f, 0) + inc;
        m.Bois.Tube(new[] { new Vector3(0, -0.4f, 0), new Vector3(0, 0.25f, 0), new Vector3(0, h * 0.2f, 0) + inc * 0.3f, nd }, new[] { m.RayonTronc * 1.7f, m.RayonTronc * 1.15f, m.RayonTronc * 0.9f, m.RayonTronc * 0.8f }, 7, bois, rng, 0.12f);
        int n = rng.Next(4, 6);
        for (int i = 0; i < n; i++)
        {
            float a = cap + i * Mathf.Tau / n + rng.R(-0.3f, 0.3f), e = h * rng.R(0.30f, 0.52f), y = h * rng.R(0.82f, 1.0f);
            var bout = new Vector3(Mathf.Cos(a) * e, y, Mathf.Sin(a) * e) + inc;
            var mi = nd.Lerp(bout, 0.5f) + new Vector3(Mathf.Cos(a), -0.2f, Mathf.Sin(a)) * h * 0.06f;
            m.Bois.Tube(new[] { nd - Vector3.Up * 0.1f, mi, bout }, new[] { m.RayonTronc * 0.62f, m.RayonTronc * 0.4f, m.RayonTronc * 0.18f }, 5, bois, rng, 0.14f);
            float r = h * rng.R(0.24f, 0.34f);
            Masse(m.Feuilles, rng, bout + Vector3.Up * r * 0.08f, new Vector3(r * 1.25f, r * 0.27f, r * 1.25f), Facettes.Nuance(vert, rng.R(0.88f, 1.12f)), 0.16f, 0.42f);
        }
        Masse(m.Feuilles, rng, new Vector3(0, h * 1.03f, 0) + inc, new Vector3(h * 0.36f, h * 0.085f, h * 0.36f), Facettes.Nuance(vert, 1.08f), 0.16f, 0.42f);
        return m;
    }

    /// <summary>Baobab : fût énorme et ventru, couronne maigre.</summary>
    public static ModelePlante Baobab(int graine, float h)
    {
        var rng = new Random(graine);
        var bois = new Color(0.50f, 0.36f, 0.27f);
        float r = h * 0.17f;
        var m = new ModelePlante { RayonTronc = r, HauteurTronc = h * 0.6f };
        m.Bois.Tube(new[] { new Vector3(0, -0.6f, 0), new Vector3(0, 0.2f, 0), new Vector3(0.1f, h * 0.25f, 0), new Vector3(0, h * 0.48f, 0.1f), new Vector3(0, h * 0.62f, 0) }, new[] { r * 1.45f, r * 1.12f, r * 1.05f, r * 0.82f, r * 0.45f }, 10, bois, rng, 0.08f, 0.12f);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.Tau / 7 + rng.R(-0.25f, 0.25f), e = h * rng.R(0.26f, 0.40f);
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var bout = d * e + Vector3.Up * h * rng.R(0.80f, 1.02f);
            m.Bois.Tube(new[] { d * r * 0.3f + Vector3.Up * h * 0.52f, d * e * 0.55f + Vector3.Up * h * 0.68f, bout }, new[] { r * 0.40f, r * 0.24f, r * 0.08f }, 5, bois, rng, 0.14f);
            Masse(m.Feuilles, rng, bout, new Vector3(1.2f, 0.55f, 1.2f) * h * rng.R(0.09f, 0.13f), new Color(0.46f, 0.47f, 0.20f), 0.2f);
        }
        return m;
    }

    /// <summary>Géant de la jungle : contreforts, fût nu, houppiers étagés, lianes.</summary>
    public static ModelePlante Geant(int graine, float h)
    {
        var rng = new Random(graine);
        var bois = new Color(0.32f, 0.25f, 0.18f); var vert = new Color(0.22f, 0.40f, 0.14f);
        float r = h * 0.042f;
        var m = new ModelePlante { RayonTronc = r * 1.2f, HauteurTronc = h * 0.7f };
        var pts = new List<Vector3> { new(0, -0.6f, 0), new(0, 0.5f, 0) }; var ray = new List<float> { r * 1.5f, r * 1.2f };
        for (int i = 1; i <= 5; i++) { pts.Add(new Vector3(rng.R(-0.35f, 0.35f), h * 0.72f * i / 5f, rng.R(-0.35f, 0.35f))); ray.Add(r * Mathf.Lerp(1.05f, 0.6f, i / 5f)); }
        m.Bois.Tube(pts, ray, 8, bois, rng, 0.1f);
        // Contreforts : lames triangulaires au pied.
        int nr = rng.Next(4, 6);
        for (int i = 0; i < nr; i++)
        {
            float a = i * Mathf.Tau / nr + rng.R(-0.2f, 0.2f), l = r * rng.R(3.2f, 4.6f), y = h * rng.R(0.13f, 0.2f);
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var c = new Vector3(-d.Z, 0, d.X) * r * 0.22f;
            Vector3 p0 = d * r * 0.6f + Vector3.Up * y, p1 = d * l - Vector3.Up * 0.4f, p2 = d * r * 0.5f - Vector3.Up * 0.4f, p3 = d * l * 0.45f + Vector3.Up * y * 0.28f;
            foreach (int s in new[] { -1, 1 }) { var o = c * s; var ax = d * l * 0.3f; m.Bois.TriDehors(p0 + o, p3 + o, p2 + o, ax, bois); m.Bois.TriDehors(p3 + o, p1, p2 + o, ax, Facettes.Nuance(bois, 0.85f)); }
            m.Bois.TriDehors(p0 + c, p0 - c, p3 + c, Vector3.Zero, Facettes.Nuance(bois, 1.15f)); m.Bois.TriDehors(p0 - c, p3 - c, p3 + c, Vector3.Zero, Facettes.Nuance(bois, 1.15f)); m.Bois.TriDehors(p3 + c, p3 - c, p1, Vector3.Zero, Facettes.Nuance(bois, 1.1f));
        }
        for (int e = 0; e < 3; e++)
        {
            float y = h * (0.62f + 0.16f * e), am = h * (0.27f - 0.06f * e);
            int n = 5 - e;
            for (int i = 0; i < n; i++)
            {
                float a = e * 0.7f + i * Mathf.Tau / n + rng.R(-0.3f, 0.3f);
                var c = new Vector3(Mathf.Cos(a) * am * 0.8f, y + rng.R(-0.05f, 0.05f) * h, Mathf.Sin(a) * am * 0.8f);
                m.Bois.Tube(new[] { new Vector3(0, y - h * 0.10f, 0), c }, new[] { r * 0.35f, r * 0.14f }, 4, bois, rng);
                float q = am * rng.R(0.62f, 0.82f);
                Masse(m.Feuilles, rng, c, new Vector3(q, q * 0.48f, q), Facettes.Nuance(vert, rng.R(0.8f, 1.25f)), 0.2f, 0.4f);
                // Lianes.
                if (e < 2 && rng.NextDouble() < 0.75)
                {
                    float b = rng.R(0, 6.28f); var p = c + new Vector3(Mathf.Cos(b), -0.2f, Mathf.Sin(b)) * q * 0.55f; float l = y * rng.R(0.45f, 0.85f);
                    m.Feuilles.Tube(new[] { p, p + new Vector3(rng.R(-0.3f, 0.3f), -l * 0.5f, rng.R(-0.3f, 0.3f)), p + new Vector3(rng.R(-0.5f, 0.5f), -l, rng.R(-0.5f, 0.5f)) }, new[] { 0.045f, 0.035f, 0.02f }, 3, new Color(0.24f, 0.31f, 0.13f), rng);
                }
                if (rng.NextDouble() < 0.4) m.Fruits.Add(c + Vector3.Down * q * 0.45f);
            }
        }
        return m;
    }

    /// <summary>Palmier : stipe courbe annelé, couronne de palmes retombantes, noix.</summary>
    public static ModelePlante Palmier(int graine, float h, Color vert)
    {
        var rng = new Random(graine);
        var bois = new Color(0.52f, 0.40f, 0.28f);
        var m = new ModelePlante { RayonTronc = 0.17f, HauteurTronc = h * 0.5f };
        float cap = rng.R(0, 6.28f), courbe = h * rng.R(0.16f, 0.38f);
        var pts = new List<Vector3>(); var ray = new List<float>();
        const int n = 11;
        for (int i = 0; i < n; i++)
        {
            float s = i / (n - 1f), x = courbe * s * s;
            pts.Add(new Vector3(Mathf.Cos(cap) * x, -0.4f + (h + 0.4f) * s, Mathf.Sin(cap) * x));
            ray.Add(Mathf.Lerp(0.21f, 0.12f, s) * (i == 0 ? 1.5f : i % 2 == 0 ? 1.10f : 0.92f));
        }
        m.Bois.Tube(pts, ray, 7, bois, rng, 0.05f, 0.16f);
        var tete = pts[^1];
        int k = rng.Next(10, 13);
        for (int i = 0; i < k; i++)
        {
            bool haut = i % 3 == 0;
            Palme(m.Feuilles, tete, i * Mathf.Tau / k + rng.R(-0.15f, 0.15f), haut ? 1.05f : rng.R(0.25f, 0.6f), h * rng.R(0.38f, 0.48f), h * 0.050f, haut ? 1.7f : 1.75f, Facettes.Nuance(vert, rng.R(0.85f, 1.15f)), 6, 0.55f);
        }
        for (int i = 0; i < 4; i++) { float a = i * 1.6f; Masse(m.Bois, rng, tete + new Vector3(Mathf.Cos(a) * 0.2f, -0.2f, Mathf.Sin(a) * 0.2f), Vector3.One * 0.13f, new Color(0.36f, 0.23f, 0.13f), 0.05f, 0.7f); }
        return m;
    }

    /// <summary>Sapin : étages de jupes dentelées, chargés de neige.</summary>
    public static ModelePlante Sapin(int graine, float h, float neige)
    {
        var rng = new Random(graine);
        var bois = new Color(0.27f, 0.21f, 0.18f); var vert = new Color(0.16f, 0.27f, 0.23f); var blanc = new Color(0.90f, 0.93f, 0.97f);
        var m = new ModelePlante { RayonTronc = h * 0.035f, HauteurTronc = h * 0.4f };
        m.Bois.Tube(new[] { new Vector3(0, -0.4f, 0), new Vector3(0, h * 0.2f, 0), new Vector3(0, h * 0.9f, 0) }, new[] { h * 0.05f, h * 0.034f, 0.02f }, 6, bois, rng);
        int et = 6; const int k = 9;
        for (int e = 0; e < et; e++)
        {
            float s = e / (float)et, y0 = h * Mathf.Lerp(0.14f, 0.84f, s), y1 = y0 + h * 0.26f * (1 - 0.35f * s), r = h * 0.235f * (1 - s * 0.86f) * rng.R(0.92f, 1.08f), ph = rng.R(0, 1);
            if (e == et - 1) y1 = h;
            var som = new Vector3(0, y1, 0); var c = new Vector3(0, (y0 + y1) * 0.5f, 0);
            for (int i = 0; i < k; i++)
            {
                Vector3 P(float u, float q, float dy) { float a = ph + u * Mathf.Tau / k; return new Vector3(Mathf.Cos(a) * q, y0 + dy, Mathf.Sin(a) * q); }
                float r1 = r * rng.R(0.88f, 1.12f);
                Vector3 g = P(i, r * 0.72f, h * 0.035f), d = P(i + 1, r * 0.72f, h * 0.035f), b = P(i + 0.5f, r1, -h * 0.03f), mi = som.Lerp(b, 0.62f) + Vector3.Up * h * 0.004f;
                var v = Facettes.Nuance(vert, rng.R(0.8f, 1.2f)); var cn = rng.NextDouble() < neige ? Facettes.Nuance(blanc, rng.R(0.90f, 1.02f)) : Facettes.Nuance(v, 1.15f);
                if (m.Feuilles.Seul(() =>
                {
                    m.Feuilles.TriDehors(som, som.Lerp(g, 0.62f), mi, c, cn); m.Feuilles.TriDehors(som, mi, som.Lerp(d, 0.62f), c, cn);
                    m.Feuilles.TriDehors(som.Lerp(g, 0.62f), g, b, c, v); m.Feuilles.TriDehors(som.Lerp(g, 0.62f), b, mi, c, v);
                    m.Feuilles.TriDehors(mi, b, d, c, Facettes.Nuance(v, 0.9f)); m.Feuilles.TriDehors(mi, d, som.Lerp(d, 0.62f), c, Facettes.Nuance(v, 0.9f));
                    m.Feuilles.TriDehors(g, d, b, som, Facettes.Nuance(vert, 0.45f));
                    m.Feuilles.TriDehors(new Vector3(0, y0 + h * 0.05f, 0), g, d, som, Facettes.Nuance(vert, 0.4f));
                }))
                {
                    // La neige reste en haut des étages, le vert en bas, à toutes les distances.
                    Vector3 g1 = som.Lerp(g, 0.62f), d1 = som.Lerp(d, 0.62f); var fm = m.Feuilles.Moyen; fm.TriDehors(som, g1, d1, c, cn); fm.TriDehors(g1, g, b, c, v); fm.TriDehors(g1, b, d1, c, v); fm.TriDehors(d1, b, d, c, Facettes.Nuance(v, 0.9f));
                    if (i % 2 == 0)
                    {
                        Vector3 g2 = P(i, r * 0.96f, 0), d2 = P(i == k - 1 ? k : i + 2, r * 0.96f, 0), g3 = som.Lerp(g2, 0.55f), d3 = som.Lerp(d2, 0.55f); var fl = m.Feuilles.Loin;
                        fl.TriDehors(som, g3, d3, c, cn); fl.TriDehors(g3, g2, d2, c, v); fl.TriDehors(g3, d2, d3, c, Facettes.Nuance(v, 0.95f));
                    }
                }
            }
        }
        return m;
    }

    // ---------- Champignons ----------

    /// <summary>Champignon géant : pied renflé, chapeau en dôme, lamelles et taches lumineuses.</summary>
    public static ModelePlante Champignon(int graine, float h, Color chapeau, Color lueur, float plat)
    {
        var rng = new Random(graine);
        var chair = new Color(0.60f, 0.55f, 0.52f);
        float r = h * rng.R(0.42f, 0.54f), rp = h * 0.075f;
        var m = new ModelePlante { RayonTronc = rp * 1.25f, HauteurTronc = h * 0.75f };
        var inc = new Vector3(rng.R(-0.12f, 0.12f), 0, rng.R(-0.12f, 0.12f)) * h;
        m.Bois.Tube(new[] { new Vector3(0, -0.3f, 0), new Vector3(0, h * 0.08f, 0), new Vector3(0, h * 0.35f, 0) + inc * 0.3f, new Vector3(0, h * 0.68f, 0) + inc * 0.8f, new Vector3(0, h * 0.8f, 0) + inc }, new[] { rp * 1.5f, rp * 1.7f, rp, rp * 0.85f, rp * 1.3f }, 9, chair, rng, 0.06f, 0.1f);
        // Collerette.
        var col0 = new Vector3(0, h * 0.60f, 0) + inc * 0.7f;
        const int k = 12;
        for (int i = 0; i < k; i++)
        {
            float a0 = i * Mathf.Tau / k, a1 = a0 + Mathf.Tau / k;
            Vector3 D(float a, float q, float y) => col0 + new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q);
            Vector3 p = D(a0, rp * 0.9f, 0), q = D(a1, rp * 0.9f, 0), u = D((a0 + a1) / 2, rp * 2.1f, -h * 0.05f);
            if (m.Bois.Seul(() => { m.Bois.Tri(p, q, u, chair); m.Bois.Tri(p, u, q, Facettes.Nuance(chair, 0.7f)); }) && h > 1.2f) { m.Bois.Moyen.Tri(p, q, u, chair); m.Bois.Moyen.Tri(p, u, q, Facettes.Nuance(chair, 0.7f)); }
        }
        // Chapeau : anneaux du sommet au bord, puis lamelles en retour.
        var o = new Vector3(0, h * 0.78f, 0) + inc; float hc = h * 0.30f * plat;
        float[] rr = { 0f, 0.36f, 0.70f, 0.93f, 1f }, yy = { 1f, 0.90f, 0.58f, 0.14f, -0.10f };
        var an = new Vector3[5][];
        for (int j = 0; j < 5; j++)
        {
            an[j] = new Vector3[k];
            for (int i = 0; i < k; i++) { float a = (i + (j % 2) * 0.5f) * Mathf.Tau / k, q = r * rr[j] * (j == 0 ? 0 : rng.R(0.95f, 1.05f)); an[j][i] = o + new Vector3(Mathf.Cos(a) * q, yy[j] * hc + (j > 2 ? rng.R(-0.03f, 0.03f) * h : 0), Mathf.Sin(a) * q); }
        }
        var bas = o + Vector3.Down * h * 0.1f;
        var gorge = o + Vector3.Up * h * 0.03f;
        bool alleger = m.Lueur.Seul(() =>
        {
            for (int j = 0; j < 4; j++) for (int i = 0; i < k; i++)
            {
                int i1 = (i + 1) % k; var c = Facettes.Nuance(chapeau, Mathf.Lerp(1.12f, 0.80f, j / 3f) * rng.R(0.92f, 1.08f)); c.A = 1;
                if (j == 0) { m.Lueur.TriDehors(an[0][0], an[1][i], an[1][i1], bas, c); continue; }
                Vector3 a = an[j][i], b = an[j][i1], e = an[j + 1][i], g = an[j + 1][i1];
                if (j % 2 == 1) { m.Lueur.TriDehors(a, b, an[j + 1][i1], bas, c); m.Lueur.TriDehors(a, e, g, bas, Facettes.Nuance(c, 0.94f)); }
                else { m.Lueur.TriDehors(a, b, e, bas, c); m.Lueur.TriDehors(b, g, e, bas, Facettes.Nuance(c, 0.94f)); }
            }
            for (int i = 0; i < k; i++)
            {
                Vector3 a = an[4][i], b = an[4][(i + 1) % k], mi = (a + b) * 0.5f;
                var l1 = lueur; l1.A = 0.25f; var l2 = Facettes.Nuance(lueur, 0.55f); l2.A = 0.45f;
                var haut = o + Vector3.Up * h * 0.9f;
                m.Lueur.TriDehors(gorge, a, mi, haut, l1); m.Lueur.TriDehors(gorge, mi, b, haut, l2);
            }
        });
        if (alleger)
        {
            // Moyenne distance : douze pans, trois anneaux ; au loin, six pans.
            foreach (var (g, saut) in new[] { (m.Lueur.Moyen, 1), (m.Lueur.Loin, 2) }) for (int i = 0; i < k; i += saut)
            {
                int i1 = (i + saut) % k; Color C(float v) { var c = Facettes.Nuance(chapeau, v * (i / saut % 2 == 0 ? 1.03f : 0.97f)); c.A = 1; return c; } var l = Facettes.Nuance(lueur, 0.78f); l.A = 0.35f;
                g.TriDehors(an[0][0], an[2][i], an[2][i1], bas, C(1.05f)); g.TriDehors(an[2][i], an[2][i1], an[4][i1], bas, C(0.88f)); g.TriDehors(an[2][i], an[4][i], an[4][i1], bas, C(0.83f)); g.TriDehors(gorge, an[4][i], an[4][i1], o + Vector3.Up * h * 0.9f, l);
            }
        }
        // Taches bombées.
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f + rng.R(-0.3f, 0.3f), t = rng.R(0.25f, 0.82f); float y = t < 0.36f ? Mathf.Lerp(1f, 0.90f, t / 0.36f) : t < 0.7f ? Mathf.Lerp(0.90f, 0.58f, (t - 0.36f) / 0.34f) : Mathf.Lerp(0.58f, 0.14f, (t - 0.7f) / 0.23f);
            var c = lueur; c.A = 0.35f; float s = r * rng.R(0.06f, 0.13f);
            var pt = o + new Vector3(Mathf.Cos(a) * r * t * 0.97f, y * hc * 0.98f, Mathf.Sin(a) * r * t * 0.97f);
            if (h > 1.2f) Masse(m.Lueur, rng, pt, new Vector3(s, s * 0.45f, s), c, 0.08f, 0.9f);
            else if (i < 5) for (int q = 0; q < 4; q++) { float b = q * 1.5708f; m.Lueur.TriDehors(pt + Vector3.Up * s * 0.8f, pt + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * s, pt + new Vector3(Mathf.Cos(b + 1.5708f), 0, Mathf.Sin(b + 1.5708f)) * s, pt - Vector3.Up * s, c); }
        }
        return m;
    }

    /// <summary>Bouquet de petits champignons lumineux.</summary>
    public static ModelePlante Bouquet(int graine, Color chapeau, Color lueur)
    {
        var rng = new Random(graine);
        var m = new ModelePlante();
        for (int i = 0; i < 5; i++)
        {
            float a = rng.R(0, 6.28f), d = rng.R(0.05f, 0.38f);
            var p = Champignon(graine * 7 + i, rng.R(0.25f, 0.62f), chapeau, lueur, rng.R(0.9f, 1.5f));
            var t = new Transform3D(new Basis(Vector3.Up, a), new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d));
            m.Lueur.Ajoute(p.Bois, t); m.Lueur.Ajoute(p.Lueur, t);
        }
        return m;
    }

    // ---------- Sous-bois, fleurs, rivages ----------

    public static Facettes Fougere(int graine, Color vert)
    {
        var rng = new Random(graine); var f = new Facettes();
        int n = 11;
        for (int i = 0; i < n; i++) Palme(f, new Vector3(0, 0.02f, 0), i * 2.4f + rng.R(-0.2f, 0.2f), rng.R(0.75f, 1.15f), rng.R(0.9f, 1.4f), rng.R(0.09f, 0.13f), rng.R(1.3f, 1.9f), Facettes.Nuance(vert, rng.R(0.8f, 1.2f)), 5, 0.25f);
        return f;
    }

    /// <summary>Touffe de très larges feuilles dressées (bananier).</summary>
    public static Facettes GrandesFeuilles(int graine, Color vert)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 8; i++) Palme(f, new Vector3(0, 0, 0), i * 2.4f + rng.R(-0.2f, 0.2f), rng.R(1.0f, 1.4f), rng.R(1.8f, 2.9f), rng.R(0.24f, 0.36f), rng.R(1.3f, 2.0f), Facettes.Nuance(vert, rng.R(0.82f, 1.2f)), 6, 0.4f);
        return f;
    }

    public static Facettes Buisson(int graine, Color vert)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 4; i++) { float a = i * 1.7f, d = i == 0 ? 0 : 0.5f, r = rng.R(0.42f, 0.68f); Masse(f, rng, new Vector3(Mathf.Cos(a) * d, r * 0.55f, Mathf.Sin(a) * d), new Vector3(r, r * 0.8f, r), Facettes.Nuance(vert, rng.R(0.85f, 1.15f))); }
        return f;
    }

    /// <summary>Quelques fleurs sur tige ; pétales blancs, teintés par l'instance.</summary>
    public static Facettes Fleurs(int graine, float haut, int n, bool epi)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < n; i++)
        {
            float a = rng.R(0, 6.28f), d = rng.R(0.03f, 0.24f), h = haut * rng.R(0.7f, 1.15f);
            var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); var t = p + new Vector3(rng.R(-0.06f, 0.06f), h, rng.R(-0.06f, 0.06f));
            var tige = new Color(0.36f, 0.50f, 0.25f);
            f.Tri(p - Vector3.Right * 0.010f, t, p + Vector3.Right * 0.010f, tige); f.Tri(p - Vector3.Back * 0.010f, t, p + Vector3.Back * 0.010f, tige);
            if (epi) { for (int k = 0; k < 7; k++) { float b = k * 2.4f, q = 0.045f * (1 - k / 9f); f.Feuille(t + Vector3.Down * h * 0.4f * (1 - k / 7f), new Vector3(Mathf.Cos(b), 0.8f, Mathf.Sin(b)).Normalized(), new Vector3(-Mathf.Sin(b), 0, Mathf.Cos(b)), q * 2.2f, q * 1.5f, Facettes.Nuance(Colors.White, rng.R(0.75f, 1f))); } }
            else
            {
                for (int k = 0; k < 5; k++) { float b = k * Mathf.Tau / 5; f.Feuille(t, new Vector3(Mathf.Cos(b), 0.35f, Mathf.Sin(b)).Normalized(), new Vector3(-Mathf.Sin(b), 0, Mathf.Cos(b)), 0.075f, 0.058f, Facettes.Nuance(Colors.White, rng.R(0.88f, 1f))); }
                Masse(f, rng, t + Vector3.Up * 0.012f, new Vector3(0.018f, 0.013f, 0.018f), new Color(1f, 0.78f, 0.30f), 0.05f, 0.8f);
            }
        }
        return f;
    }

    /// <summary>Feuilles de nénuphar flottantes, une fleur au milieu.</summary>
    public static Facettes Nenuphar(int graine)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 5; i++)
        {
            float a = i * 2.4f, d = i == 0 ? 0.1f : rng.R(0.45f, 1.0f), r = rng.R(0.22f, 0.42f), ph = rng.R(0, 6.28f);
            var c = new Vector3(Mathf.Cos(a) * d, 0.015f + i * 0.004f, Mathf.Sin(a) * d); var col = Facettes.Nuance(new Color(0.34f, 0.48f, 0.20f), rng.R(0.75f, 1.15f));
            for (int k = 0; k < 8; k++) { float b0 = ph + k * 0.74f, b1 = b0 + 0.74f; f.Tri(c, c + new Vector3(Mathf.Cos(b0), 0.02f, Mathf.Sin(b0)) * r, c + new Vector3(Mathf.Cos(b1), 0.02f, Mathf.Sin(b1)) * r, Facettes.Nuance(col, k % 2 == 0 ? 1f : 0.9f)); }
        }
        if (graine % 2 == 0)
            for (int k = 0; k < 10; k++) { float b = k * 2.4f, m = 0.35f + 0.09f * k; f.Feuille(new Vector3(0.1f, 0.03f, 0), new Vector3(Mathf.Cos(b) * (1.1f - m * 0.6f), m, Mathf.Sin(b) * (1.1f - m * 0.6f)).Normalized(), new Vector3(-Mathf.Sin(b), 0, Mathf.Cos(b)), 0.17f, 0.085f, Facettes.Nuance(new Color(0.94f, 0.72f, 0.78f), rng.R(0.85f, 1.05f))); }
        return f;
    }

    public static Facettes Corail(int graine, Color col)
    {
        var rng = new Random(graine); var f = new Facettes();
        void Bras(Vector3 p, Vector3 d, float l, float r, int niv)
        {
            var q = p + d * l;
            f.Tube(new[] { p, (p + q) / 2 + rng.Dir() * l * 0.08f, q }, new[] { r, r * 0.85f, niv == 0 ? r * 0.45f : r * 0.7f }, 5, Facettes.Nuance(col, rng.R(0.85f, 1.15f)), rng, 0.1f);
            if (niv == 0) return;
            for (int i = 0; i < 3; i++) Bras(q - d * l * 0.1f * i, (d * 0.8f + rng.Dir() * 0.75f + Vector3.Up * 0.25f).Normalized(), l * 0.72f, r * 0.66f, niv - 1);
        }
        for (int i = 0; i < 3; i++) { float a = i * 2.1f; Bras(new Vector3(0, -0.1f, 0), new Vector3(Mathf.Cos(a) * 0.7f, 1, Mathf.Sin(a) * 0.7f).Normalized(), 0.34f, 0.075f, 2); }
        return f;
    }

    public static ModelePlante Cactus(int graine, float h)
    {
        var rng = new Random(graine); var vert = new Color(0.34f, 0.43f, 0.24f);
        var m = new ModelePlante { RayonTronc = h * 0.075f, HauteurTronc = h * 0.8f }; float r = h * 0.075f;
        void Fut(IList<Vector3> p, float q) { var ra = new float[p.Count]; for (int i = 0; i < ra.Length; i++) ra[i] = i == ra.Length - 1 ? q * 0.45f : q * rng.R(0.94f, 1.06f); m.Bois.Tube(p, ra, 8, vert, rng, 0.05f, 0.22f); }
        Fut(new[] { new Vector3(0, -0.2f, 0), new Vector3(0, h * 0.35f, 0), new Vector3(0.03f, h * 0.7f, 0), new Vector3(0, h * 0.96f, 0), new Vector3(0, h, 0) }, r);
        int n = rng.Next(2, 4);
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.3f + rng.R(0, 0.6f), y = h * rng.R(0.32f, 0.55f), e = h * rng.R(0.16f, 0.24f), l = h * rng.R(0.2f, 0.36f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Fut(new[] { Vector3.Up * y, d * e * 0.8f + Vector3.Up * (y + 0.02f * h), d * e + Vector3.Up * (y + 0.08f * h), d * e + Vector3.Up * (y + l * 0.95f), d * e + Vector3.Up * (y + l) }, r * 0.68f);
        }
        var rose = new Color(0.86f, 0.36f, 0.34f);
        for (int k = 0; k < 6; k++) { float b = k * Mathf.Tau / 6; m.Bois.Feuille(new Vector3(0, h * 0.99f, 0), new Vector3(Mathf.Cos(b), 1.2f, Mathf.Sin(b)).Normalized(), new Vector3(-Mathf.Sin(b), 0, Mathf.Cos(b)), h * 0.07f, h * 0.035f, rose); }
        return m;
    }

    // ---------- Reliefs ----------

    /// <summary>Mesa : plateau à strates, parois en gradins, éboulis au pied.</summary>
    public static Facettes Mesa(int graine, float rayon, float h)
    {
        var rng = new Random(graine); var f = new Facettes();
        Color[] bandes = { new(0.52f, 0.27f, 0.18f), new(0.68f, 0.38f, 0.23f), new(0.78f, 0.51f, 0.32f), new(0.60f, 0.31f, 0.19f), new(0.72f, 0.43f, 0.27f), new(0.55f, 0.28f, 0.18f) };
        const int k = 22;
        var forme = new float[k]; for (int i = 0; i < k; i++) forme[i] = 1f + 0.30f * Bruit.Perlin(Mathf.Cos(i * Mathf.Tau / k) * 1.6f + 5, Mathf.Sin(i * Mathf.Tau / k) * 1.6f, graine) + rng.R(-0.07f, 0.07f);
        // Profil : talus, puis alternance de parois et de corniches.
        (float r, float y)[] prof = { (1.62f, -0.06f), (1.34f, 0.10f), (1.14f, 0.24f), (1.08f, 0.45f), (1.02f, 0.48f), (0.98f, 0.66f), (0.90f, 0.69f), (0.86f, 0.90f), (0.80f, 0.94f), (0.76f, 1f) };
        var prev = new Vector3[k]; Vector3[] pied = null;
        for (int j = 0; j < prof.Length; j++)
        {
            var an = new Vector3[k];
            for (int i = 0; i < k; i++) { float a = (i + (j % 2) * 0.5f) * Mathf.Tau / k, q = rayon * prof[j].r * Mathf.Lerp(forme[i], forme[(i + 1) % k], (j % 2) * 0.5f) * rng.R(0.97f, 1.03f); an[i] = new Vector3(Mathf.Cos(a) * q, prof[j].y * h + (j is > 1 and < 9 ? rng.R(-0.012f, 0.012f) * h : 0), Mathf.Sin(a) * q); }
            if (j > 0)
            {
                var ax = new Vector3(0, prof[j].y * h * 0.5f - h * 0.2f, 0); var c = bandes[Mathf.Min(j - 1, 8) % 6]; if (j < 3) c = new Color(0.63f, 0.37f, 0.22f);
                for (int i = 0; i < k; i++)
                {
                    int i1 = (i + 1) % k; var c1 = Facettes.Nuance(c, rng.R(0.88f, 1.10f)); var c2 = Facettes.Nuance(c, rng.R(0.88f, 1.10f));
                    if (j % 2 == 1) { f.TriDehors(prev[i], prev[i1], an[i], ax, c1); f.TriDehors(prev[i1], an[i1], an[i], ax, c2); }
                    else { f.TriDehors(prev[i], an[i], an[i1], ax, c1); f.TriDehors(prev[i], prev[i1], an[i1], ax, c2); }
                }
            }
            prev = an; pied ??= an;
        }
        Soubassement(f, pied, rayon * 0.6f + 1f, new Color(0.57f, 0.33f, 0.20f)); var haut = new Vector3(0, h * 1.015f, 0);
        for (int i = 0; i < k; i++) f.TriDehors(prev[i], prev[(i + 1) % k], haut, Vector3.Zero, Facettes.Nuance(new Color(0.74f, 0.50f, 0.30f), rng.R(0.92f, 1.08f)));
        return f;
    }

    /// <summary>Le pied d'un grand relief, prolongé sous terre. Sans lui, posé sur une pente, son bord aval reste en l'air : une bête s'y glisse et y reste coincée.</summary>
    static void Soubassement(Facettes f, Vector3[] bord, float profond, Color c)
    {
        for (int i = 0; i < bord.Length; i++)
        {
            Vector3 a = bord[i], b = bord[(i + 1) % bord.Length], c0 = a - Vector3.Up * profond, d = b - Vector3.Up * profond; var axe = new Vector3(0, a.Y - profond * 0.5f, 0); f.TriDehors(a, b, c0, axe, c); f.TriDehors(b, d, c0, axe, c);
        }
    }

    /// <summary>Aiguille rocheuse enneigée : arêtes vives, neige sur tout ce qui n'est pas à pic.</summary>
    public static Facettes Pic(int graine, float rayon, float h)
    {
        var rng = new Random(graine); var f = new Facettes();
        Color roche = new(0.40f, 0.43f, 0.50f), blanc = new(0.92f, 0.94f, 0.98f);
        const int k = 14, nj = 9;
        var gr = new Vector3[nj + 1, k];
        for (int j = 0; j <= nj; j++) for (int i = 0; i < k; i++)
        {
            float s = j / (float)nj, a = (i + (j % 2) * 0.5f) * Mathf.Tau / k;
            float arete = 1f + 0.34f * Mathf.Abs(Mathf.Sin(a * 2.5f + graine)) - 0.1f, q = rayon * Mathf.Pow(1 - s, 1.18f) * arete * rng.R(0.86f, 1.14f);
            gr[j, i] = new Vector3(Mathf.Cos(a) * q + rayon * 0.16f * s, s * h * rng.R(0.97f, 1.03f) - 1.5f, Mathf.Sin(a) * q);
        }
        Soubassement(f, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, k), i => gr[0, i])), rayon * 0.5f + 1f, roche.Darkened(0.15f));
        for (int j = 0; j < nj; j++) for (int i = 0; i < k; i++)
        {
            int i1 = (i + 1) % k; Vector3 a = gr[j, i], b = gr[j, i1], c = gr[j + 1, i], d = gr[j + 1, i1]; var ax = new Vector3(rayon * 0.1f, a.Y - h * 0.25f, 0);
            void T(Vector3 u, Vector3 v, Vector3 w)
            {
                var n = (w - u).Cross(v - u).Normalized(); float hy = (u.Y + v.Y + w.Y) / 3f / h;
                bool neige = Mathf.Abs(n.Y) > Mathf.Lerp(0.66f, 0.26f, hy) + rng.R(-0.07f, 0.07f);
                f.TriDehors(u, v, w, ax, Facettes.Nuance(neige ? blanc : roche, rng.R(neige ? 0.94f : 0.78f, neige ? 1.02f : 1.12f)));
            }
            if (j % 2 == 0) { T(a, b, c); T(b, d, c); } else { T(a, d, c); T(a, b, d); }
        }
        return f;
    }

    /// <summary>Gerbe de cristaux de glace.</summary>
    public static Facettes Cristaux(int graine, float h)
    {
        var rng = new Random(graine); var f = new Facettes();
        int n = rng.Next(5, 9);
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f, inc = i == 0 ? 0.08f : rng.R(0.25f, 0.75f), l = h * (i == 0 ? 1f : rng.R(0.35f, 0.75f)), r = l * rng.R(0.11f, 0.16f);
            var d = new Vector3(Mathf.Cos(a) * Mathf.Sin(inc), Mathf.Cos(inc), Mathf.Sin(a) * Mathf.Sin(inc));
            f.Tube(new[] { d * -0.3f, d * l * 0.78f, d * l }, new[] { r * 0.85f, r, 0f }, 6, new Color(0.62f, 0.82f, 0.94f, 0.1f), rng, 0.06f, 0.16f);
        }
        return f;
    }

    /// <summary>Termitière : cheminées de terre rouge accolées.</summary>
    public static Facettes Termitiere(int graine, float h)
    {
        var rng = new Random(graine); var f = new Facettes();
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.9f, d = i == 0 ? 0 : h * 0.16f, l = h * (i == 0 ? 1f : rng.R(0.4f, 0.75f)), r = h * 0.15f; var p = new Vector3(Mathf.Cos(a) * d, -0.2f, Mathf.Sin(a) * d);
            f.Tube(new[] { p, p + new Vector3(0, l * 0.4f, 0), p + new Vector3(rng.R(-0.08f, 0.08f) * h, l * 0.8f, rng.R(-0.08f, 0.08f) * h), p + new Vector3(rng.R(-0.1f, 0.1f) * h, l, 0) }, new[] { r * 1.5f, r * 1.05f, r * 0.6f, 0f }, 7, new Color(0.62f, 0.33f, 0.20f), rng, 0.16f);
        }
        return f;
    }
}
