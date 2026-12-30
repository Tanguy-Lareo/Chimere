using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Grand canyon : un plateau soulevé, fendu d'un bout à l'autre par une gorge sinueuse. Une rivière au fond, des vires, deux rampes
/// en écharpe, un pont naturel d'un bord à l'autre. On y entre aussi de plain-pied par les deux bouches.
/// </summary>
public class Canyon : Merveille
{
    const float H = 37f;
    static float Taille(Planete p) => Mathf.Clamp(p.Rayon / 1000f, 0.86f, 1.18f);
    public static float Portee(Planete p) => 122f * Taille(p) + 92f;
    public override GenreMerveille Genre => GenreMerveille.Canyon;
    readonly float _l, _ph, _ph2, _amp, _onde; readonly FalaiseAxe[] _f = new FalaiseAxe[2];

    public Canyon(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee(p))
    {
        var r = new Random(graine); _l = 122f * Taille(p); _ph = A(r, 0, 6.28f); _ph2 = A(r, 0, 6.28f); _amp = A(r, 16, 19.5f); _onde = A(r, 225, 250) * Mathf.Sqrt(Taille(p));
        Color rouge = Roche.Lerp(new Color(0.58f, 0.31f, 0.20f), 0.6f), ocre = new Color(0.70f, 0.46f, 0.28f).Lerp(Sol2, 0.2f), creme = new Color(0.78f, 0.62f, 0.44f), sombre = new Color(0.40f, 0.235f, 0.18f), rose = new Color(0.64f, 0.40f, 0.31f), eboulis = rouge.Lerp(Sol1, 0.5f);
        for (int c = 0; c < 2; c++)
        {
            int g = G + 100 * (c + 1);
            float D(float u) => 13.5f + 4.6f * Bruit.Perlin(u / 58f, c * 9.1f, g) + 2.2f * Bruit.Perlin(u / 12.5f, 3.3f, g + 1) - 4.2f * Mathf.Exp(-u * u / 900f);
            var f = _f[c] = new FalaiseAxe(this, g, Axe, D, c == 0 ? -1 : 1, -Fin, Fin) { Haut = Plateau, Fond = Fond, Vires = Dessus, Pas = 3.0f };
            f.Bancs = new Banc[]
            {
                new(-1f, -0.5f, eboulis), new(1.4f, 0.6f, eboulis), new(5.0f, 4.0f, eboulis, false, 0.5f),
                new(7.9f, 0.40f, sombre), new(10.2f, 0.55f, rouge), new(11.6f, -0.35f, creme), new(14.0f, 0.65f, rouge),
                new(14.4f, 3.3f, ocre, true), new(17.2f, 2.3f, eboulis, false, 0.45f),
                new(19.8f, 0.35f, ocre), new(21.0f, -0.40f, sombre), new(24.4f, 0.80f, rose), new(26.8f, 0.30f, rouge),
                new(27.2f, 2.5f, creme, true), new(28.6f, 1.1f, eboulis),
                new(31.2f, 0.35f, creme), new(32.3f, -0.35f, sombre), new(35.2f, 0.70f, rouge), new(39.5f, 0.35f, ocre), new(47f, 0.6f, ocre),
            };
            // Une rampe par rive, tête-bêche : 16 à 17 degrés.
            float a = -(_l - 13f), b = a + 127f, sens = c == 0 ? 1 : -1;
            f.RAlt = u => Mele(39f, 1.55f, Mathf.Clamp((u * sens - a) / (b - a), 0, 1)); f.RLarge = u => 5.8f * Lisse(a - 10f, a - 2f, u * sens) * Lisse(b + 9f, b + 1f, u * sens);
        }
        Coeurs.Add(V3(new Vector2(0, Axe(0)), 1.5f)); Coeurs.Add(V3(_f[0].Point(-(_l - 13f), 22f), H)); Coeurs.Add(V3(_f[1].Point(_l - 13f, 22f), H)); Coeurs.Add(V3(new Vector2(0, Axe(0)), H + 2.5f));
        foreach (float u in new[] { -_l * 0.7f, _l * 0.7f }) Coeurs.Add(V3(new Vector2(u, Axe(u)), 1.5f));
        // Descente par une rampe, traversée du fond, remontée par l'autre ; puis sortie par la bouche ; puis le pont.
        var descend = new List<Vector2> { _f[0].Point(-(_l - 13f), 36f), _f[0].Rampe(-(_l - 13f) + 3) }; for (float u = -(_l - 13f) + 12; u < -(_l - 13f) + 124; u += 7f) descend.Add(_f[0].Rampe(u)); float fin = -(_l - 13f) + 134; descend.Add(_f[0].Point(fin, -3f)); descend.Add(Riviere(fin + 9)); descend.Add(_f[1].Point(fin + 4, -3f));
        var monte = new List<Vector2>(); for (float u = -(_l - 13f) + 124; u > -(_l - 13f) + 5; u -= 7f) monte.Add(_f[1].Rampe(-u)); monte.Add(_f[1].Rampe(_l - 13f - 3)); monte.Add(_f[1].Point(_l - 13f, 36f));
        descend.Add(_f[1].Point(-(-(_l - 13f) + 134), -3f)); descend.AddRange(monte); Parcours.Add(("descend dans la gorge et en ressort par l'autre rive", descend.ToArray()));
        var fond = new List<Vector2>(); for (float u = -Fin + 4; u <= Fin - 4; u += 10f) fond.Add(_f[0].Point(u, Mathf.Max(-4.6f, -_f[0].Demi(u) * 0.42f))); Parcours.Add(("traverse la gorge d'une bouche à l'autre", fond.ToArray()));
        var pont = new List<Vector2>(); for (float v = -44; v <= 44; v += 8f) pont.Add(new Vector2(0, Axe(0)) + Nor0 * v); Parcours.Add(("passe le pont", pont.ToArray()));
        Vector3 Bord(float u, int c, float q, float h) => V3(_f[c].Point(u, q), H + h);
        Vues.Add(("fond", V3(new Vector2(-46, Axe(-46) - 3), 4.2f), V3(new Vector2(4, Axe(4)), 17f), 66)); Vues.Add(("bord", Bord(-62, 0, 21f, 4.5f), V3(new Vector2(10, Axe(10)), 12f), 66));
        Vues.Add(("ciel", new Vector3(-_l - 40, 118, 128), new Vector3(0, 8, 0), 60)); Vues.Add(("bouche", V3(new Vector2(-_l - 74, Axe(-_l - 74) + 2), 5f), V3(new Vector2(-_l + 20, Axe(-_l + 20)), 17f), 58)); Vues.Add(("pont", Bord(-17, 1, 19f, 6f), V3(new Vector2(8, Axe(8)), 27f), 70));
    }

    float Fin => _l + 74f;
    Vector2 Nor0 { get { float p = (Axe(1) - Axe(-1)) * 0.5f; return new Vector2(-p, 1).Normalized(); } }
    float Axe(float u) => _amp * Mathf.Sin(u * Mathf.Tau / _onde + _ph) + 1.3f * Mathf.Sin(u * Mathf.Tau * 2.2f / _onde + _ph2);
    float Lit(float u) => 4.6f * Mathf.Sin(u / 21f + _ph2);
    Vector2 Riviere(float u) => new Vector2(u, Axe(u) + Lit(u));

    float Masse(Vector2 l)
    {
        float du = Mathf.Max(0, Mathf.Abs(l.X) - _l) / 50f, dv = Mathf.Max(0, Mathf.Abs(l.Y - Axe(Mathf.Clamp(l.X, -_l, _l)) * 0.55f) - 58f) / 108f;
        return Lisse(1f, 0f, Mathf.Sqrt(du * du + dv * dv) + 0.10f * Fb(l, 34f, 2, 5) * Mathf.Min(1, (du + dv) * 3));
    }
    float Plateau(Vector2 l) => Plateau(l, Naturel(l));
    float Plateau(Vector2 l, float h0)
    {
        float m = Masse(l); if (m <= 0) return h0;
        float t = Mele(h0, H + 1.7f * Fb(l, 42f, 2, 7), m);
        // Le flanc extérieur descend par gradins, coupés de passages doux.
        float gradin = 5.6f, k = Mathf.Floor(t / gradin), f = t / gradin - k; return Mele(t, (k + Lisse(0.30f, 0.95f, f)) * gradin, 0.42f * Lisse(-0.1f, 0.35f, Br(l, 38f, 9)) * Lisse(0, 0.15f, m) * Lisse(0.985f, 0.9f, m));
    }
    float Fond(Vector2 l) => Fond(l, Naturel(l), Plateau(l));
    float Fond(Vector2 l, float h0, float haut)
    {
        float m = Lisse(_l + 72f, _l + 26f, Mathf.Abs(l.X)); if (m <= 0) return Mathf.Min(h0, haut);
        float lit = Mathf.Abs(l.Y - Axe(l.X) - Lit(l.X)) - 0.7f * Bruit.Perlin(l.X / 9f, 1.5f, G + 3), sol = 1.65f + 0.35f * Fb(l, 9f, 2, 4) - 2.75f * Lisse(7.4f, 2.0f, lit);
        return Mathf.Min(haut, Mele(h0, sol, m));
    }

    public override float Relief(Vector2 l, float h0)
    {
        float haut = Plateau(l, h0), fond = Fond(l, h0, haut); foreach (var f in _f) if (f.Projette(l, out float s, out float q)) return f.Terrain(s, q - f.Retrait, haut, fond);
        return Mathf.Abs(l.X) < Fin ? fond : h0;
    }
    public override float Marche(Vector2 l, float terrain)
    {
        foreach (var f in _f) if (f.Projette(l, out float s, out float q)) { if (q is < 1.3f or > 42f) return terrain; return f.Dessus(s, q - 1.3f, Plateau(l), terrain); }
        return terrain;
    }
    public override bool Libre(Vector2 l, float r)
    {
        foreach (var f in _f) if (f.Projette(l, out float s, out float q)) return q < -1.5f - r || q > 32f + r;
        return true;
    }
    public override bool Herbe(Vector2 l, float h) => h > H - 7 && Marche(l, h) - h < 0.2f;
    Color Dessus(Vector3 p, Vector3 n) => Sol1.Lerp(new Color(0.66f, 0.45f, 0.30f), 0.55f);
    public override Color Teinte(Vector2 l, float alt, float plat, Color c)
    {
        float m = Masse(l); foreach (var f in _f) if (f.Projette(l, out _, out float q) && q < 6f && Mathf.Abs(l.X) < _l + 40f) { c = c.Lerp(new Color(0.66f, 0.49f, 0.33f), 0.5f * Lisse(_l + 40f, _l, Mathf.Abs(l.X))); return alt < 0.3f ? c.Lerp(new Color(0.36f, 0.27f, 0.20f), Lisse(0.35f, -0.4f, alt)) : c; }
        var st = _f[0].Strate(alt + 1.2f * Br(l, 30f, 6)).Lerp(new Color(0.58f, 0.34f, 0.22f), 0.6f); return c.Lerp(st, Lisse(0.955f, 0.86f, plat) * Lisse(0.02f, 0.2f, m) * 0.75f);
    }

    protected override void Construit(ModeleMerveille m, Random r)
    {
        foreach (var f in _f) f.Batit(m, m.Durs, 6);
        // Le pont : dalle épaisse prise dans les deux bords.
        var roc = new Facettes(); var pa = _f[0].Point(0, _f[0].Sommet(0)); var pb = _f[1].Point(0, _f[1].Sommet(0)); var axe = (pb - pa).Normalized(); pa -= axe * 11f; pb += axe * 11f;
        const int n = 19; var crete = new Vector3[n]; var large = new float[n]; var ep = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f), x = t * 2 - 1, bout = Lisse(0.72f, 1f, Mathf.Abs(x)); var q = pa.Lerp(pb, t); float sol = Plateau(q), corde = Mele(Plateau(pa), Plateau(pb), t);
            crete[i] = V3(q, Mathf.Max(sol, corde - 1) + Mele(1.9f * (1 - x * x) + 0.55f, -0.45f, Lisse(0.86f, 1f, Mathf.Abs(x)))); large[i] = Mele(7.2f, 13f, Mathf.Pow(Mathf.Abs(x), 2.2f)) + A(r, -0.4f, 0.4f); ep[i] = Mele(5.0f, 17f, Mathf.Pow(Mathf.Abs(x), 2.6f)) + A(r, -0.4f, 0.4f);
        }
        Dalle(roc, r, crete, large, ep, (p, nr) => nr.Y > 0.8f ? Dessus(p, nr) : _f[0].Strate(p.Y));
        // Blocs tombés au pied des parois, jamais sur les rampes ni dans la rivière.
        for (int i = 0; i < 46; i++)
        {
            var f = _f[i % 2]; float u = A(r, -_l, _l), t = Mathf.Pow((float)r.NextDouble(), 2.4f) * 3.6f + 0.7f; if (f.RLarge(u) > 0.1f && f.RAlt(u) < 9f || Mathf.Abs(Mathf.Abs(u) - Mathf.Abs(147f - _l)) < 17f) continue; var l = f.Point(u, Mathf.Max(A(r, -2.6f, 1.5f), 0.95f * t - 3.1f)); // on passe toujours entre le bloc et l'eau
            Bloc(roc, r, l, Fond(l), t, f.Strate(A(r, 8, 30)));
        }
        m.Durs.Add(roc);
        // Arbustes accrochés aux vires.
        for (int i = 0; i < 26; i++)
        {
            var f = _f[i % 2]; float u = A(r, -_l * 0.9f, _l * 0.9f); if (f.RLarge(u) > 0.1f) continue; Span<float> q = stackalloc float[f.Bancs.Length]; f.Colonne(u, q); int k = r.NextDouble() < 0.5 ? 7 : 13; if (q[k] - q[k - 1] < 2f) continue;
            m.Feuilles.Ajoute(Modeles.Buisson(50 + i % 3, new Color(0.50f, 0.44f, 0.22f)), new Transform3D(Basis.FromScale(Vector3.One * A(r, 0.7f, 1.3f)), V3(f.Point(u, (q[k] + q[k - 1]) * 0.5f), f.Bancs[k].Alt - 0.15f)));
        }
    }
}

/// <summary>Caldeira : une montagne effondrée. Couronne de basalte, lac au fond, îlot qui fume. On entre par une brèche ou par la rampe.</summary>
public class Caldeira : Merveille
{
    const float H = 37f; public const float Portee = 186f;
    public override GenreMerveille Genre => GenreMerveille.Caldeira;
    readonly FalaiseRonde _f; readonly float _breche, _ra;
    static float Ecart(float a, float b) => Mathf.Abs(Mathf.AngleDifference(a, b));

    public Caldeira(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee)
    {
        var r = new Random(graine); _breche = 0f; _ra = 1.35f;
        Color basalte = new(0.255f, 0.235f, 0.235f), cendre = new(0.37f, 0.33f, 0.31f), rouille = new(0.47f, 0.25f, 0.175f), soufre = new(0.56f, 0.47f, 0.28f), noir = new(0.185f, 0.175f, 0.18f), eboulis = cendre.Lerp(rouille, 0.3f);
        _f = new FalaiseRonde(this, G + 50, Vector2.Zero, 60f, a => 56f + 4.5f * Tour(a, 2.2f, 1) + 2.4f * Tour(a, 7f, 2) - 0f, false) { Haut = Plateau, Fond = Fond, Vires = (q, n) => cendre.Lerp(q.Y > 20 ? Sol1 : eboulis, 0.4f), Pas = 3.2f };
        _f.Bancs = new Banc[]
        {
            new(-1f, -0.5f, eboulis), new(1.4f, 0.6f, eboulis), new(6.4f, 5.4f, eboulis, false, 0.6f), new(10.2f, 0.5f, noir, false, 0.55f), new(12.4f, 0.4f, basalte, false, 0.55f), new(13.4f, -0.3f, rouille), new(18.0f, 0.8f, basalte, false, 0.6f),
            new(18.4f, 2.2f, cendre, true), new(20.6f, 1.6f, eboulis), new(24.6f, 0.5f, noir, false, 0.55f), new(25.8f, -0.3f, soufre), new(29.6f, 0.7f, basalte, false, 0.6f), new(31f, 0.9f, rouille), new(35.4f, 0.6f, basalte, false, 0.6f), new(41f, 0.7f, cendre), new(52f, 0.8f, basalte),
        };
        float deb = _ra * 60f, lng = 117f;   // à r = 66 m : environ 130 m de rampe
        _f.RAlt = s => Mele(H + 6f, 1.6f, Mathf.Clamp((s - deb) / lng, 0, 1)); _f.RLarge = s => 5.8f * Lisse(deb - 9f, deb - 1f, s) * Lisse(deb + lng + 9f, deb + lng + 1f, s);
        Coeurs.Add(new Vector3(49, 1.5f, 0)); Coeurs.Add(V3(Rond(3.4f, 50), 1.5f)); Coeurs.Add(V3(Rond(_ra, 84), H)); Coeurs.Add(V3(Rond(-1.6f, 84), H)); Coeurs.Add(V3(Rond(3.2f, 84), H));
        var rampe = new List<Vector2> { Rond(_ra, 96) }; for (float s = deb + 2; s < deb + lng - 4; s += 7) rampe.Add(_f.Rampe(s)); rampe.Add(_f.Rampe(deb + lng - 4)); rampe.Add(_f.Rampe(deb + lng - 0.5f, 0.35f)); rampe.Add(_f.Point(deb + lng + 1.5f, -2.5f)); float fin = deb + lng + 10; for (float s = fin; s < _f.Fin + 2; s += 8) rampe.Add(_f.Point(s, -4.5f)); foreach (float x in new[] { 62f, 74f, 90f, 110f, 130f }) rampe.Add(new Vector2(x, 0));
        Parcours.Add(("descend au lac et sort par la brèche", rampe.ToArray())); var remonte = rampe.ToArray(); Array.Reverse(remonte); Parcours.Add(("entre par la brèche et remonte sur la couronne", remonte));
        Vues.Add(("bord", V3(Rond(_ra - 0.35f, 82), H + 9), new Vector3(-12, 3, -8), 68)); Vues.Add(("fond", V3(Rond(0.5f, 49), 4), V3(Rond(3.3f, 60), 17), 68)); Vues.Add(("ciel", new Vector3(150, 118, 95), new Vector3(0, 4, 0), 56)); Vues.Add(("breche", new Vector3(112, 7, 4), new Vector3(0, 12, 0), 58));
    }
    float Tour(float a, float f, int g) => Bruit.Perlin(new Vector3(Mathf.Cos(a) * f, Mathf.Sin(a) * f, g * 3.7f), G + g);
    float Plateau(Vector2 l) => Plateau(l, Naturel(l));
    float Plateau(Vector2 l, float h0)
    {
        float e = l.Length(), a = Mathf.Atan2(l.Y, l.X), t = Mathf.Clamp((e - 84f) / (Portee - 92f), 0, 1), crete = H + 4.6f * Tour(a, 1.7f, 3) + 2.4f * Tour(a, 5.5f, 4) * Lisse(110, 84, e);
        // La brèche : un col au ras du sol, évasé vers l'extérieur.
        float b = Lisse(9f + e * 0.05f, 30f + e * 0.16f, Mathf.Abs(l.Y)); if (l.X < 0) b = 1; crete = Mele(2.4f, crete, b);
        float ravin = 1.5f * Tour(a, 11f, 6) * Lisse(0, 0.25f, t) * Lisse(1f, 0.5f, t) * b;
        return Mele(h0, crete, Mathf.Pow(1 - t, 1.55f)) + ravin;
    }
    float Fond(Vector2 l) => Fond(l, Plateau(l));
    float Fond(Vector2 l, float haut)
    {
        float e = l.Length(), a = Mathf.Atan2(l.Y, l.X), rive = 45f + 2.6f * Tour(a, 3f, 7), h = 1.75f + 0.3f * Br(l, 8f, 8) - 11f * Lisse(rive + 2.5f, rive - 17f, e);
        var i = l - new Vector2(-9, -6); float ei = i.Length() + 1.6f * Br(l, 6f, 9); h = Mathf.Max(h, 9.5f - ei * 0.86f - 3.2f * Lisse(3.6f, 1f, ei));
        return Mathf.Min(h, haut);
    }
    public override float Relief(Vector2 l, float h0) { float haut = Plateau(l, h0); _f.Projette(l, out float s, out float q); return _f.Terrain(s, q - _f.Retrait, haut, Fond(l, haut)); }
    public override float Marche(Vector2 l, float t) { _f.Projette(l, out float s, out float q); return q is < 1.3f or > 42f ? t : _f.Dessus(s, q - 1.3f, Plateau(l), t); }
    public override bool Libre(Vector2 l, float r) { _f.Projette(l, out _, out float q); return (q > 34f + r || (q < -1.5f - r && l.Length() > 40)) && !(l.X > 0 && Mathf.Abs(l.Y) < 9 + r); }
    public override bool Herbe(Vector2 l, float h) => h > H - 7 && Marche(l, h) - h < 0.2f;
    public override Color? Eau(Vector2 l) => new Color(0.055f, 0.235f, 0.245f, 0.62f);
    public override Color Teinte(Vector2 l, float alt, float plat, Color c)
    {
        _f.Projette(l, out _, out float q); var cendre = new Color(0.30f, 0.275f, 0.27f);
        if (q < 6f) return (cendre.Lerp(new Color(0.42f, 0.27f, 0.20f), Lisse(0.1f, 0.6f, Br(l, 11f, 12))).Lerp(new Color(0.17f, 0.16f, 0.165f), Lisse(1.0f, 0.1f, alt) * 0.7f) * (0.95f + 0.1f * Br(l, 5f, 13))) with { A = 1 };
        float m = Lisse(0.15f, 0.62f, 1 - Mathf.Clamp((l.Length() - 84f) / (Portee - 92f), 0, 1)); c = c.Lerp(cendre, m * (0.35f + 0.35f * Lisse(-0.2f, 0.4f, Br(l, 15f, 14)))); float bande = Mathf.PosMod(alt + 2.2f * Br(l, 22f, 15) + 1.1f * Br(l, 7f, 16), 9f) / 9f; var pente = new Color(0.27f, 0.235f, 0.225f).Lerp(new Color(0.38f, 0.245f, 0.19f), Lisse(0.25f, 0.45f, bande) * Lisse(0.95f, 0.7f, bande)); return c.Lerp(pente, m * Lisse(0.93f, 0.82f, plat) * 0.8f);
    }
    protected override void Construit(ModeleMerveille m, Random r)
    {
        _f.Batit(m, m.Durs, 10); var roc = new Facettes();
        for (int i = 0; i < 40; i++) { float a = A(r, 0.35f, 5.9f), s = _f.S(a); if (_f.RLarge(s) > 0.1f && _f.RAlt(s) < 10f) continue; var l = _f.Point(s, A(r, -3.5f, 1.5f)); Bloc(roc, r, l, Fond(l), Mathf.Pow((float)r.NextDouble(), 2.2f) * 4f + 0.8f, _f.Strate(A(r, 8, 30))); }
        // Aiguilles de lave sur l'îlot.
        for (int i = 0; i < 9; i++) { var l = new Vector2(-9, -6) + Rond(i * 0.7f, A(r, 3.2f, 7.5f)); Bloc(roc, r, l, Fond(l), A(r, 1.2f, 2.8f), new Color(0.21f, 0.19f, 0.19f), 1.5f); }
        m.Durs.Add(roc);
        for (int i = 0; i < 3; i++) m.Panaches.Add(new(new Vector3(-9 + i * 1.6f - 1.4f, 4.5f, -6 + i), 9 + i * 3, 24 + i * 7, 0.42f, 0.10f, 0, i * 0.37f));
        for (int i = 0; i < 5; i++) m.Panaches.Add(new(V3(Rond(i * 1.3f + 0.4f, 30), 0.3f), 34, 6, 0.32f, 0.02f, 0, i * 0.21f));
    }
}

/// <summary>Gouffre : un puits dans une colline, assez large pour avoir sa propre forêt au bord. Rampe en colimaçon, eau très profonde.</summary>
public class Gouffre : Merveille
{
    const float H = 34f; public const float Portee = 158f;
    public override GenreMerveille Genre => GenreMerveille.Gouffre;
    readonly FalaiseRonde _f; readonly float _chute = 4.75f;

    public Gouffre(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee)
    {
        Color calcaire = new Color(0.56f, 0.535f, 0.47f).Lerp(Roche, 0.35f), gris = calcaire.Darkened(0.22f), sombre = calcaire.Darkened(0.48f).Lerp(Mousse, 0.25f), mousse = Mousse.Darkened(0.15f), pale = calcaire.Lightened(0.12f);
        _f = new FalaiseRonde(this, G + 60, Vector2.Zero, 24f, a => 21.5f + 1.7f * Tour(a, 1.8f, 1) + 1.1f * Tour(a, 5.5f, 2) - 7.5f * Mathf.Exp(-Mathf.Pow(Mathf.AngleDifference(a, _chute), 2) * 11f), false) { Haut = Plateau, Fond = Fond, Vires = (q, n) => Mousse.Lerp(calcaire, 0.3f), Pas = 2.5f };
        _f.Bancs = new Banc[]
        {
            new(-1f, -0.5f, sombre), new(1.4f, 0.6f, sombre), new(3.8f, 1.9f, sombre, false, 0.45f), new(6.4f, 0.3f, gris), new(8.8f, 0.4f, calcaire), new(9.9f, -0.45f, sombre), new(12.9f, 0.7f, pale), new(13.2f, 1.7f, mousse, true),
            new(16.4f, 0.4f, gris), new(18.8f, 0.35f, calcaire), new(19.9f, -0.5f, sombre), new(22.9f, 0.75f, gris), new(23.2f, 1.6f, mousse, true), new(26.2f, 0.35f, pale), new(27.2f, -0.45f, sombre), new(30.2f, 0.35f, calcaire), new(33.4f, 0.2f, gris), new(38f, 0.35f, pale), new(46f, 0.5f, calcaire),
        };
        // Derrière la chute, la paroi tombe d'aplomb : l'eau ne touche rien avant le lac.
        _f.Module = (s, k, dq) => { float v = Lisse(0.36f, 0.16f, Mathf.Abs(Mathf.AngleDifference(_f.Angle(s), _chute))), d0 = _f.Bancs[k].Vire ? dq * _f.Vire(s, k) : dq; return Mele(d0, dq * 0.16f, v); };
        float deb = 5.9f - Mathf.Tau, a0 = deb + 0.05f; const float tr = 4.35f;   // en radians
        float Tr(float s) => Mathf.PosMod(_f.Angle(s) - a0 + 0.35f, Mathf.Tau) - 0.35f;
        _f.RAlt = s => Mele(H + 2f, 1.6f, Mathf.Clamp(Tr(s) / tr, 0, 1)); _f.RLarge = s => 4.9f * Lisse(-0.24f, -0.02f, Tr(s)) * Lisse(tr + 0.3f, tr + 0.03f, Tr(s));
        Vector2 Ra(float t) => _f.Rampe(_f.S(a0 + t));
        Coeurs.Add(V3(Rond(a0, 40), H)); Coeurs.Add(V3(Rond(a0 + 2.1f, 40), H)); Coeurs.Add(V3(Rond(a0 + tr, 17), 1.5f)); Coeurs.Add(V3(Rond(1.4f, 17.5f), 1.5f)); Coeurs.Add(V3(Rond(3.2f, 40), H));
        var va = new List<Vector2> { Rond(a0 - 0.1f, 56), Rond(a0 - 0.05f, 46) }; for (float t = 0.05f; t < tr - 0.05f; t += 0.21f) va.Add(Ra(t)); va.Add(_f.Point(_f.S(a0 + tr + 0.35f), -3f)); Parcours.Add(("descend au fond par la rampe", va.ToArray())); var re = va.ToArray(); Array.Reverse(re); Parcours.Add(("remonte à la lumière", re));
        Vues.Add(("bord", V3(Rond(_chute + 2.6f, 37), H + 5.5f), V3(Rond(_chute, 12), 5), 74)); Vues.Add(("fond", V3(Rond(_chute + 2.7f, 17.5f), 3.2f), V3(Rond(_chute, 19), 17), 78)); Vues.Add(("ciel", new Vector3(18, 116, 74), new Vector3(0, 14, 0), 52));
    }
    float Tour(float a, float f, int g) => Bruit.Perlin(new Vector3(Mathf.Cos(a) * f, Mathf.Sin(a) * f, g * 3.7f), G + g);
    float Plateau(Vector2 l) => Plateau(l, Naturel(l));
    float Plateau(Vector2 l, float h0)
    {
        float e = l.Length(), m = Lisse(Portee - 6f, 48f, e + 7f * Fb(l, 36f, 2, 5)); float h = Mele(h0, H + 1.3f * Fb(l, 24f, 2, 6) * Lisse(26, 60, e), m);
        // Le ruisseau qui se jette dans le trou.
        return h - 0.95f * Lisse(3.4f, 1.6f, Cours(l)) * m;
    }
    float Cours(Vector2 l) { var v = l.Rotated(-_chute); return v.X < 0 || v.X > 78 ? 99 : Mathf.Abs(v.Y - 3.2f * Mathf.Sin(v.X / 11f + G) * Lisse(26, 44, v.X)) + 2.6f * Lisse(68, 78, v.X); }
    float Fond(Vector2 l) => Fond(l, Plateau(l));
    float Fond(Vector2 l, float haut) { float e = l.Length(), a = Mathf.Atan2(l.Y, l.X), rive = 13.2f + 0.9f * Tour(a, 3f, 7); return Mathf.Min(haut, 1.7f + 0.3f * Br(l, 6f, 8) - 16f * Lisse(rive + 1.6f, rive - 6.5f, e)); }
    public override float Relief(Vector2 l, float h0) { float haut = Plateau(l, h0); _f.Projette(l, out float s, out float q); return _f.Terrain(s, q - _f.Retrait, haut, Fond(l, haut)); }
    public override float Marche(Vector2 l, float t) { _f.Projette(l, out float s, out float q); return q is < 1.3f or > 36f ? t : _f.Dessus(s, q - 1.3f, Plateau(l), t); }
    public override bool Libre(Vector2 l, float r) { _f.Projette(l, out _, out float q); return q > 26f + r && Cours(l) > 3.6f + r; }
    public override bool Herbe(Vector2 l, float h) => h > H - 7 && Marche(l, h) - h < 0.2f && Cours(l) > 2.6f;
    public override Color? Eau(Vector2 l) => new Color(0.006f, 0.17f, 0.40f, 0.22f);
    public override Color Teinte(Vector2 l, float alt, float plat, Color c)
    {
        _f.Projette(l, out _, out float q); if (q < 6f) return new Color(0.36f, 0.35f, 0.30f).Lerp(Mousse, 0.35f + 0.3f * Br(l, 6f, 12)).Lerp(new Color(0.09f, 0.14f, 0.17f), Lisse(0.6f, -1f, alt) * 0.8f);
        return Cours(l) < 3f ? c.Lerp(new Color(0.27f, 0.26f, 0.21f), 0.7f) : c;
    }
    protected override void Construit(ModeleMerveille m, Random r)
    {
        _f.Batit(m, m.Durs, 8); var roc = new Facettes(); float sc = _f.S(_chute), rim = _f.Sommet(sc);
        for (int i = 0; i < 16; i++) { float s = _f.S(A(r, 0, 6.28f)); if (_f.RLarge(s) > 0.1f && _f.RAlt(s) < 9f || Mathf.Abs(Mathf.AngleDifference(_f.Angle(s), _chute)) < 0.5f) continue; var l = _f.Point(s, A(r, -1.2f, 1.2f)); Bloc(roc, r, l, Fond(l), A(r, 0.7f, 2.2f), _f.Strate(A(r, 6, 30))); }
        // Le filet d'eau : ruisseau, lèvre, chute libre jusqu'au lac.
        var dir = Rond(_chute, 1); var cote = new Vector2(-dir.Y, dir.X); var bord = _f.Point(sc, rim); float hb = Plateau(bord) + 0.55f;
        var pts = new List<Vector3>(); var la = new List<float>(); for (float x = 76; x > bord.Length() - 1.4f; x -= 3.5f) { var q = Rond(0, x) + new Vector2(0, 3.2f * Mathf.Sin(x / 11f + G) * Lisse(26, 44, x)); q = q.Rotated(_chute); pts.Add(V3(q, Mathf.Max(hb, Plateau(q) + 0.55f))); la.Add(Mele(3.6f, 1.2f, Lisse(66, 76, x))); }
        var levre = bord - dir * 1.6f; pts.Add(V3(levre, hb)); la.Add(3.4f); Ruban(m.Nappes, pts, la, new Color(0.10f, 0.20f, 0.19f, 0.75f));
        Rideau(m.Chutes, r, t => (levre + cote * (t - 0.5f) * 3.4f, -dir), 3.4f, hb, 0f, 2.6f, 3, 0.3f);
        var bas = levre - dir * 2.8f; m.Panaches.Add(new(V3(bas, 0), 11, 9, 0.55f, 0.16f, 0, 0.3f)); m.Panaches.Add(new(V3(bas, 0), 17, 16, 0.30f, 0.08f, 0, 0.8f)); Nappe(m.Chutes, bas, a => 3.6f + 0.6f * Mathf.Sin(a * 5), 0.05f, t => new Color(1, 1, 1, 0.8f * (1 - t)), 16, 3);
        // Racines et lianes pendues au bord.
        for (int i = 0; i < 64; i++)
        {
            float a = A(r, 0, 6.28f), s = _f.S(a); float q = _f.Sommet(s); if (_f.RLarge(s) > 0.2f && _f.RAlt(s) > H - 9f) continue; var p0 = _f.Point(s, q + 0.8f); var p1 = _f.Point(s, q - A(r, 0.5f, 1.3f)); float y = Plateau(p0), lg = Mathf.Pow((float)r.NextDouble(), 1.6f) * 19f + 3f; if (_f.RLarge(s) > 0.2f) lg = Mathf.Min(lg, y - _f.RAlt(s) - 5f);
            // Elle sort de terre en biais, sans bout coupé, puis bascule dans le vide.
            var pt = _f.Point(s + A(r, -0.7f, 0.7f), q + 2.4f); var l = new List<Vector3> { V3(pt, Plateau(pt) - 0.3f), V3(p0, y - 0.02f), V3(_f.Point(s, q + 0.1f), y - 0.06f), V3(p1, y - 0.75f) }; var e = new List<float> { 0.05f, 0.11f, 0.12f, 0.10f }; int nn = 4; for (int k = 1; k <= nn; k++) { l.Add(V3(p1 + new Vector2(A(r, -0.25f, 0.25f), A(r, -0.25f, 0.25f)), y - 0.5f - lg * k / nn)); e.Add(k == nn ? 0f : 0.10f - 0.018f * k); }
            roc_Tube(m, l, e, r, i);
        }
        m.Durs.Add(roc);
        for (int i = 0; i < 40; i++) { float s = _f.S(A(r, 0, 6.28f)); if (_f.RLarge(s) > 0.1f) continue; Span<float> q = stackalloc float[_f.Bancs.Length]; _f.Colonne(s, q); int k = r.NextDouble() < 0.5 ? 7 : 12; if (q[k] - q[k - 1] < 0.9f) continue; m.Feuilles.Ajoute(i % 3 == 0 ? Modeles.Buisson(40 + i % 3, P.Flore(new Color(0.32f, 0.42f, 0.17f))) : Modeles.Fougere(20 + i % 3, P.Flore(new Color(0.26f, 0.46f, 0.15f))), new Transform3D(new Basis(Vector3.Up, A(r, 0, 6)) * Basis.FromScale(Vector3.One * A(r, 0.9f, 1.8f)), V3(_f.Point(s, (q[k] + q[k - 1]) * 0.5f), _f.Bancs[k].Alt - 0.1f))); }
    }
    void roc_Tube(ModeleMerveille m, List<Vector3> l, List<float> e, Random r, int i)
    {
        m.Feuilles.Tube(l, e, 4, new Color(0.23f, 0.19f, 0.13f), r); if (i % 2 == 0) return; var vert = P.Flore(new Color(0.24f, 0.38f, 0.14f));
        for (int k = 1; k < l.Count - 1; k++) for (int j = 0; j < 3; j++) { var p = l[k].Lerp(l[k + 1], j / 3f); float a = A(r, 0, 6.28f); var d = new Vector3(Mathf.Cos(a), -0.7f, Mathf.Sin(a)).Normalized(); m.Feuilles.Feuille(p, d, d.Cross(Vector3.Up).Normalized(), A(r, 0.5f, 1.0f), 0.4f, Nu(vert, A(r, 0.8f, 1.15f))); }
    }
}

/// <summary>Grande cascade : trois sauts au fond d'un cirque. Le dernier, le plus haut, tombe devant une galerie que l'on traverse à sec.</summary>
public class Cascade : Merveille
{
    const float H = 43f, V1 = 24f, V2 = 33.5f, R0 = 25f, Creux = 7f; public const float Portee = 182f;
    public override GenreMerveille Genre => GenreMerveille.Cascade;
    readonly FalaiseRonde _f; const float Fd = 4.712389f;   // la chute, du côté -z

    static float Arc(float a) => Mathf.AngleDifference(Fd, a) * R0;   // écart à l'axe de la chute, en mètres le long du pied
    public Cascade(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee)
    {
        Color grise = new Color(0.36f, 0.365f, 0.36f).Lerp(Roche, 0.45f), sombre = grise.Darkened(0.42f), brune = grise.Lerp(new Color(0.34f, 0.27f, 0.20f), 0.5f), pale = grise.Lightened(0.12f), mousse = Mousse.Darkened(0.2f), terre = grise.Lerp(Mousse, 0.45f);
        _f = new FalaiseRonde(this, G + 70, Vector2.Zero, R0, a => R0 + (1.6f * Tour(a, 2.4f, 1) + 1.3f * Tour(a, 8f, 2)) * Lisse(9f, 16f, Mathf.Abs(Arc(a))) + Creux * Lisse(13.5f, 9.5f, Mathf.Abs(Arc(a))), false) { Haut = Plateau, Fond = Fond, Vires = (q, n) => Mousse.Lerp(grise, 0.25f), Pas = 2.3f, Bord = 13f };
        _f.Bancs = new Banc[]
        {
            new(-1f, -0.5f, sombre), new(1.3f, 0.5f, sombre), new(4.2f, 0.7f, sombre), new(6.4f, 0.1f, brune), new(8.8f, 0.1f, sombre), new(10.6f, 0.2f, brune, false, 0.25f), new(14.2f, 0.45f, grise, false, 0.5f), new(15.3f, -0.35f, sombre), new(19.4f, 0.7f, grise, false, 0.5f), new(23.4f, 0.4f, brune, false, 0.5f),
            new(V1, 1.6f, mousse, true, 0.2f), new(27.2f, 0.4f, sombre), new(30.6f, 0.4f, grise, false, 0.5f), new(33f, 0.4f, brune), new(V2, 1.3f, mousse, true, 0.2f), new(36.8f, 0.4f, sombre), new(40.2f, 0.4f, grise, false, 0.5f), new(46f, 0.4f, pale), new(54f, 0.4f, grise),
        };
        _f.Module = (s, k, dq) =>
        {
            float x = Mathf.Abs(Arc(_f.Angle(s))), c = Lisse(13.5f, 9.5f, x), v = Lisse(15f, 8f, x);
            return k switch { 3 => dq - Creux * 0.22f * c, 4 => dq - Creux * 0.43f * c, 5 => dq - Creux * 0.35f * c, 10 => dq * _f.Vire(s, k) * (1 - v) + 9.0f * v, 14 => dq * _f.Vire(s, k) * (1 - v) + 7.5f * v, _ => dq };
        };
        Coeurs.Add(new Vector3(0, 1.7f, -(R0 + 3.5f))); Coeurs.Add(new Vector3(17, 1.7f, 4)); Coeurs.Add(new Vector3(-17, 1.7f, 4)); Coeurs.Add(new Vector3(15, H, -58)); Coeurs.Add(new Vector3(-15, H, -58));
        var g = new List<Vector2> { new(-13, 96), new(-13, 74), new(-13.5f, 52), new(-14, 32), new(-15.5f, 20), new(-18.5f, 11) }; for (float a = Fd - 1.15f; a <= Fd + 1.16f; a += 0.13f) { float x = Mathf.Abs(Arc(a)); g.Add(Rond(a, Mele(R0 - 3.6f, R0 + 3.6f, Lisse(15f, 9f, x)))); }
        g.AddRange(new Vector2[] { new(18.5f, 11), new(15.5f, 20), new(14, 32), new(13.5f, 52), new(13, 74) }); Parcours.Add(("passe derrière le rideau", g.ToArray()));
        Parcours.Add(("monte en haut des chutes", new Vector2[] { new(15, -58) }));
        Vues.Add(("face", new Vector3(15, 6, 60), new Vector3(0, 20, -30), 60)); Vues.Add(("derriere", new Vector3(8.5f, 4.0f, -(R0 + 5.0f)), new Vector3(-7, 6.5f, -10), 78)); Vues.Add(("haut", new Vector3(17, H + 6, -52), new Vector3(-6, 14, 12), 72)); Vues.Add(("ciel", new Vector3(70, 105, 125), new Vector3(0, 14, -30), 56)); Vues.Add(("bassin", new Vector3(-17, 4, 8), new Vector3(3, 15, -32), 74));
    }
    float Tour(float a, float f, int g) => Bruit.Perlin(new Vector3(Mathf.Cos(a) * f, Mathf.Sin(a) * f, g * 3.7f), G + g);
    static float Cours(Vector2 l) => l.Y > -34 || l.Y < -118 ? 99 : Mathf.Abs(l.X - 5f * Mathf.Sin((l.Y + 40) / 17f) * Lisse(-46, -70, l.Y)) - 1.5f * Lisse(-100, -112, l.Y);
    float Plateau(Vector2 l) => Plateau(l, Naturel(l));
    float Plateau(Vector2 l, float h0)
    {
        float e = new Vector2(l.X - Mathf.Clamp(l.X, -42, 42), l.Y + 52).Length() + 6f * Fb(l, 34f, 2, 5), m = Lisse(127f, 42f, e), z = Mathf.Max(l.Y, 0);
        m *= Mele(1, Lisse(15f + 0.3f * z, 64f + 0.5f * z, Mathf.Abs(l.X)), Lisse(-12f, 24f, l.Y));
        float c = Cours(l), h = Mele(Vallee(l, h0), H + 1.6f * Fb(l, 26f, 2, 6) * Lisse(6, 20, c), m);
        // Les flancs descendent par paliers boisés.
        const float gr = 8.2f; float k = Mathf.Floor(h / gr), f = h / gr - k; h = Mele(h, (k + Lisse(0.30f, 0.85f, f)) * gr, 0.75f * Lisse(-0.25f, 0.1f, Br(l, 40f, 10)) * Lisse(0, 0.12f, m) * Lisse(0.97f, 0.88f, m)); return h - 1.15f * Lisse(4.6f, 2.4f, c) * Lisse(-118f, -107f, l.Y) * m;
    }
    /// <summary>Le pays au pied des chutes : un vallon presque plat où court le ruisseau.</summary>
    float Vallee(Vector2 l, float h0)
    {
        // Une chaîne de montagnes qui passe là s'efface sous la falaise : plus haute que ses vires, elle en crèverait la roche.
        h0 = Mathf.Min(h0, 14f + 110f * Lisse(62f, 125f, l.Length()));
        float m = Lisse(118, 60, l.Y) * Lisse(62, 26, Mathf.Abs(l.X)) * Lisse(-60, -30, l.Y); if (m <= 0) return h0;
        float lit = Mathf.Abs(l.X - 5f * Mathf.Sin(l.Y / 15f) * Lisse(16, 36, l.Y)) - 1.2f * Br(l, 12f, 9);
        return Mele(h0, 1.75f + 0.25f * Br(l, 7f, 8) - 2.7f * Lisse(7.6f, 2.4f, lit) * Lisse(8, 14, l.Y), m);
    }
    float Fond(Vector2 l) { float h0 = Naturel(l); return Fond(l, h0, Plateau(l, h0)); }
    float Fond(Vector2 l, float h0, float haut)
    {
        // Le bassin mord jusque sous le rideau.
        float a = Mathf.Atan2(l.Y, l.X), x = Mathf.Abs(Arc(a)), rive = Mele(18.8f, R0 - 0.4f, Lisse(19f, 7.5f, x)) + 0.7f * Tour(a, 4f, 7) * Lisse(9, 15, x);
        return Mathf.Min(haut, Vallee(l, h0) - 5.2f * Lisse(rive + 2.0f, rive - 8.5f, l.Length()));
    }
    public override float Relief(Vector2 l, float h0) { float haut = Plateau(l, h0); _f.Projette(l, out float s, out float q); return _f.Terrain(s, q - _f.Retrait, haut, Fond(l, h0, haut)); }
    public override float Marche(Vector2 l, float t) { _f.Projette(l, out float s, out float q); return q is < 1.3f or > 44f ? t : _f.Dessus(s, q - 1.3f, Plateau(l), t); }
    public override bool Libre(Vector2 l, float r)
    {
        _f.Projette(l, out _, out float q); if (Cours(l) < 6 + r) return false; if (l.Y > 62) return Mathf.Abs(l.X) > 4 + r; if (l.Y > 8 && Mathf.Abs(l.X) < 21 + r) return false; return q > 36f + r;
    }
    public override bool Herbe(Vector2 l, float h) => h > H - 7 ? Marche(l, h) - h < 0.2f && Cours(l) > 3.6f : l.Y > 14 && Mathf.Abs(l.X) < 40 && h > 1.1f && h < 5 && Marche(l, h) - h < 0.1f;
    public override Color? Eau(Vector2 l) => new Color(0.06f, 0.185f, 0.19f, 0.42f);
    public override Color Teinte(Vector2 l, float alt, float plat, Color c)
    {
        _f.Projette(l, out _, out float q); if (l.Y < 58 && q < 6f) return new Color(0.30f, 0.29f, 0.255f).Lerp(Mousse, 0.4f + 0.3f * Br(l, 7f, 12) - 0.4f * Lisse(-9, -4, q)).Lerp(new Color(0.15f, 0.155f, 0.14f), Lisse(1.0f, 0.1f, alt) * 0.7f);
        return Cours(l) < 4.5f ? c.Lerp(new Color(0.24f, 0.23f, 0.20f), 0.75f) : c;
    }
    protected override void Construit(ModeleMerveille m, Random r)
    {
        _f.Batit(m, m.Durs, 8); var roc = new Facettes(); float sc = _f.S(Fd); Span<float> q = stackalloc float[_f.Bancs.Length]; _f.Colonne(sc, q);
        Vector2 P0(float x, float q) => new(x, -(R0 + Creux) - q); Func<float, (Vector2, Vector2)> L(float x0, float x1, float q) => t => { float ry = R0 + Creux + q, a = Fd + Mele(x0, x1, t) / ry; return (Rond(a, ry), -Rond(a, 1)); }; var eau = new Color(0.12f, 0.24f, 0.24f, 0.72f);
        // Rivière du plateau, puis trois sauts. Les vasques occupent les vires.
        float rim = _f.Sommet(sc), hb = Plateau(P0(0, rim + 2)) + 0.62f; var pts = new List<Vector3>(); var la = new List<float>();
        for (float z = -117; z < -(R0 + Creux + rim) - 1.5f; z += 4) { pts.Add(new Vector3(5f * Mathf.Sin((z + 40) / 17f) * Lisse(-46, -70, z), Mathf.Max(hb, Plateau(new Vector2(5f * Mathf.Sin((z + 40) / 17f) * Lisse(-46, -70, z), z)) + Mele(-0.2f, 0.62f, Lisse(-117f, -107f, z))), z)); la.Add(Mele(8.0f, 2.5f, Lisse(-104, -117, z))); }
        float q3 = rim - 0.7f; pts.Add(V3(P0(0, q3 + 1.5f), hb)); la.Add(8.0f); pts.Add(V3(P0(0, q3), hb)); la.Add(7.6f); Ruban(m.Nappes, pts, la, eau);
        float q2 = q[13] - 0.5f, q1 = q[9] - 0.5f; // lèvres des deux vires
        Rideau(m.Chutes, r, L(-3.8f, 3.8f, q3), 7.6f, hb, V2 + 0.4f, 1.9f, 3);
        Rideau(m.Chutes, r, L(-5.2f, 5.2f, q2), 10.4f, V2 + 0.4f, V1 + 0.4f, 1.9f, 3);
        Rideau(m.Chutes, r, L(-7.4f, 7.4f, q1), 14.8f, V1 + 0.4f, 0f, 2.4f, 4, 0.45f);
        foreach (var (qa, qb, h, l) in new[] { (q2 , q[14] + 0.6f, V2, 6.2f), (q1, q[10] + 0.6f, V1, 9.6f) })
        {
            var c = P0(0, (qa + qb) * 0.5f); float dz = (qb - qa) * 0.5f; Nappe(m.Nappes, c, a => 1f / Mathf.Sqrt(Mathf.Pow(Mathf.Cos(a) / l, 2) + Mathf.Pow(Mathf.Sin(a) / dz, 2)) * (1.0f + 0.12f * Mathf.Abs(Mathf.Sin(2 * a))), h + 0.36f, t => eau, 24, 3);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) { var b = c + new Vector2(s * (l + A(r, -0.3f, 1.2f)), A(r, -dz, dz) ); Bloc(roc, r, b, h, A(r, 1.1f, 2.4f), _f.Strate(A(r, 12, 30)).Lerp(Mousse, 0.25f)); }
        }
        // Écume et embruns au pied de chaque saut.
        float p1 = q1 - 2.9f, p2 = q2 - 2.3f, p3 = q3 - 2.3f; var ecume = new Func<float, Color>(t => new Color(1, 1, 1, 0.95f * (1 - t * t)));
        Nappe(m.Chutes, P0(0, p1), a => 7.6f + 5.6f * Mathf.Abs(Mathf.Cos(a)) + 0.8f * Mathf.Sin(a * 6), 0.06f, ecume, 26, 5); Nappe(m.Chutes, P0(0, p1), a => 4.2f + 5.4f * Mathf.Abs(Mathf.Cos(a)), 0.16f, ecume, 26, 4); for (int i = 0; i < 7; i++) m.Panaches.Add(new(V3(P0(-7.8f + i * 2.6f, p1 - 0.8f), -0.2f), 7, 4.2f + i % 2, 0.85f, 0.30f, 0, i * 0.23f)); Nappe(m.Chutes, P0(0, p2), a => 2.2f + 3.6f * Mathf.Abs(Mathf.Cos(a)), V1 + 0.42f, ecume, 18, 3); Nappe(m.Chutes, P0(0, p3), a => 1.9f + 2.8f * Mathf.Abs(Mathf.Cos(a)), V2 + 0.42f, ecume, 16, 3);
        for (int i = 0; i < 6; i++) m.Panaches.Add(new(V3(P0(-9 + i * 3.6f, p1 - 1.5f - i % 2), 0), 15 + i % 3 * 4, 9 + i % 2 * 5, 0.50f, 0.13f, 0, i * 0.17f)); m.Panaches.Add(new(V3(P0(0, p1 - 6), 0), 44, 24, 0.30f, 0.05f, 0, 0.6f));
        m.Panaches.Add(new(V3(P0(0, p2), V1), 13, 7, 0.42f, 0.12f, 0, 0.1f)); m.Panaches.Add(new(V3(P0(0, p3), V2), 10, 6, 0.42f, 0.12f, 0, 0.5f));
        // Éboulis autour du bassin, gradins de la rivière en contrebas.
        for (int i = 0; i < 44; i++) { float a = A(r, 0, 6.28f), x = Mathf.Abs(Arc(a)); if (x < 24) continue; var l = Rond(a, A(r, 15.5f, 18.5f)); if (Mathf.Abs(l.X) < 7 && l.Y > 0 || l.Y > 24) continue; Bloc(roc, r, l, Fond(l), Mathf.Pow((float)r.NextDouble(), 2f) * 2.6f + 0.6f, _f.Strate(A(r, 5, 30)).Lerp(Mousse, 0.2f)); }
        // La bouche du cirque : blocs descendus des flancs.
        for (int i = 0; i < 46; i++) { float sg = i % 2 * 2 - 1, z = A(r, 6, 58); var l = new Vector2(sg * (A(r, 17, 34) + z * 0.32f), z); float t = Mathf.Pow((float)r.NextDouble(), 1.8f) * 6.5f + 1.2f; Bloc(roc, r, l, Relief(l, Naturel(l)) - t * 0.12f, t, _f.Strate(A(r, 5, 38)).Lerp(Mousse, 0.12f), 0.8f); }
        m.Durs.Add(roc);
        for (int i = 0; i < 60; i++) { float a = A(r, Fd - 2.2f, Fd + 2.2f), s = _f.S(a); if (Mathf.Abs(Arc(a)) < 13) continue; _f.Colonne(s, q); int k = r.NextDouble() < 0.5 ? 10 : 14; var l = _f.Point(s, (q[k] + q[k - 1]) * 0.5f); if (q[k] - q[k - 1] < 1f || _f.Bancs[k].Alt > Plateau(l) - 2) continue; m.Feuilles.Ajoute(i % 2 == 0 ? Modeles.Buisson(40 + i % 3, P.Flore(new Color(0.30f, 0.38f, 0.17f))) : Modeles.Fougere(20 + i % 3, P.Flore(new Color(0.25f, 0.42f, 0.15f))), new Transform3D(new Basis(Vector3.Up, A(r, 0, 6)) * Basis.FromScale(Vector3.One * A(r, 0.9f, 1.9f)), V3(l, _f.Bancs[k].Alt - 0.1f))); }
    }
}

/// <summary>Forêt de pitons : des colonnes de grès hautes comme dix arbres, les pieds dans la brume. L'une d'elles se gravit, un pont mène à la suivante.</summary>
public class Pitons : Merveille
{
    public const float Portee = 128f; const float H = 27f;
    public override GenreMerveille Genre => GenreMerveille.Pitons;
    readonly List<(Vector2 c, float r, float h, FalaiseRonde f)> _p = new(); readonly Vector2 _voisin, _seuil;

    public Pitons(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee)
    {
        var r = new Random(graine); float av = 0.55f; _voisin = Rond(av, 39f); _seuil = Rond(av + 0.55f + 5.13f, 31);
        Pose(r, Vector2.Zero, 20f, H, true, av); Pose(r, _voisin, 13.5f, H + 0.4f, false, 0);
        for (int e = 0; e < 900 && _p.Count < 24; e++)
        {
            var c = Rond(A(r, 0, 6.28f), 96f * Mathf.Sqrt((float)r.NextDouble())); float ray = Mele(4.6f, 11f, Mathf.Pow((float)r.NextDouble(), 1.4f)), h = ray * A(r, 2.8f, 4.6f) + A(r, 6, 15);
            if (_p.Any(o => o.c.DistanceTo(c) < o.r + ray + (o.r == 20f ? 9f : 6f))) continue;
            // Le pied de la rampe reste dégagé.
            if (c.DistanceTo(_seuil) < ray * 1.35f + 7f) continue;
            // La vue reste ouverte sous le pont et vers l'entrée.
            if (c.X > 20 && Mathf.Abs(c.Y) < 6 + ray || Mathf.Abs(Mathf.AngleDifference(c.Angle(), av)) < 0.35f && c.Length() < 60) continue; Pose(r, c, ray, Mathf.Min(h, 58f), false, 0);
        }
        var f = _p[0].f; float a0 = av + 0.55f; const float tr = 5.15f;
        float Tr(float s) => Mathf.PosMod(f.Angle(s) - a0 + 0.4f, Mathf.Tau) - 0.4f;
        f.RAlt = s => Mele(H + 2f, 2.3f, Mathf.Clamp(Tr(s) / (tr - 0.06f), 0, 1)); f.RLarge = s => 4.8f * Lisse(-0.28f, -0.03f, Tr(s)) * Lisse(tr + 0.34f, tr + 0.03f, Tr(s));
        Coeurs.Add(new Vector3(0, H + 1, 0)); Coeurs.Add(V3(Rond(a0 + tr + 0.5f, 26), 3)); Coeurs.Add(V3(Rond(a0 + 2, 26), 3)); Coeurs.Add(V3(_voisin, H + 1));
        var v = new List<Vector2> { Rond(a0 + tr - 0.02f, 32), Rond(a0 + tr - 0.04f, 26.5f) }; for (float t = tr - 0.1f; t > 0.1f; t -= 0.26f) v.Add(f.Rampe(f.S(a0 + t))); v.Add(f.Rampe(f.S(a0 + 0.03f), 0.7f)); v.Add(Rond(a0 - 0.15f, 7)); v.Add(Rond(av, 4)); for (float x = 9; x < 39; x += 5) v.Add(Rond(av, x)); v.Add(_voisin);
        Parcours.Add(("gravit le grand piton et passe le pont", v.ToArray())); 
        Vues.Add(("rampe", V3(Rond(a0 + tr + 0.1f, 34), 9), V3(Rond(a0 + tr - 0.15f, 19), 4), 60));
        Vues.Add(("pied", new Vector3(62, 6, -4), new Vector3(-8, 24, 2), 70)); Vues.Add(("haut", V3(Rond(av + 2.6f, 8), H + 4.5f), V3(_voisin * 1.3f, H - 1), 74)); Vues.Add(("ciel", new Vector3(110, 92, 80), new Vector3(0, 12, 0), 56)); Vues.Add(("entre", new Vector3(24, 5.5f, -30), new Vector3(-30, 20, 12), 74));
    }

    void Pose(Random r, Vector2 c, float ray, float h, bool grand, float av)
    {
        int g = G + 200 + _p.Count * 37; Color gres = new Color(0.52f, 0.435f, 0.35f).Lerp(Roche, 0.35f), rose = new Color(0.56f, 0.39f, 0.31f).Lerp(gres, 0.3f), gris = gres.Darkened(0.25f), noir = gres.Darkened(0.48f), pale = gres.Lightened(0.13f), mousse = Mousse.Darkened(0.12f);
        // Les deux colonnes du pont gardent un sommet large et rond.
        float ex = grand || _p.Count == 1 ? 0.06f : A(r, 0.10f, 0.24f), pe = A(r, 0, 6.28f); var pal = new[] { gres, rose, gris, pale };
        var f = new FalaiseRonde(this, g, c, ray, a => ray * (1 + ex * Mathf.Cos(2 * (a - pe))) + 0.09f * ray * Tour(a, 1.6f, g) + (0.5f + 0.045f * ray) * Tour(a, 4.5f, g + 1), true) { Coiffe = true, Fond = Fond, Vires = (q, n) => Mousse.Lerp(gres, 0.22f), Pas = ray > 14 ? 2.8f : 2.4f };
        float ta = A(r, 0, 60), pic = grand || _p.Count == 1 ? 0.7f : A(r, 0.8f, 2.4f); f.Haut = l => { float e = l.DistanceTo(c) / ray; return h + pic * (1 - e * e) + 0.35f * Bruit.Perlin(l.X / 5f, l.Y / 5f + ta, g); };
        // Les bancs se tassent à mesure qu'on monte ; le sommet déborde un peu.
        var b = new List<Banc> { new(-1.4f, -0.4f, noir), new(2.2f, 0.3f, noir), new(4.6f, 0.13f * ray, gris, false, 0.4f) }; float y = 4.6f; int k = 0;
        while (y < h + 6)
        {
            float e = A(r, 2.4f, 4.4f); if (y < h * 0.94f && y + e > h * 0.94f) e = Mathf.Max(1.2f, h * 0.94f - y); y += e; bool haut = y > h * 0.78f; b.Add(new(y, haut ? -0.05f * ray * 0.3f : A(r, 0.15f, 0.5f), pal[r.Next(4)], false, 0.32f + 0.012f * ray)); k++;
            if (y < h - 4 && k % 3 == 0) { y += 0.35f; b.Add(new(y, 0.065f * ray + 0.35f, mousse, true, 0.25f)); } else if (k % 2 == 0) { y += 0.9f; b.Add(new(y, -0.3f, noir, false, 0.2f)); b.Add(new(y + 0.2f, 0.35f, noir, false, 0.2f)); y += 0.2f; }
        }
        f.Bancs = b.ToArray(); f.Bord = ray * 1.6f; _p.Add((c, ray, h, f));
    }
    float Tour(float a, float f, int g) => Bruit.Perlin(new Vector3(Mathf.Cos(a) * f, Mathf.Sin(a) * f, g * 3.7f), G + g);
    float Fond(Vector2 l) => Relief(l, Naturel(l));
    public override float Relief(Vector2 l, float h0)
    {
        float m = Lisse(Portee - 5f, 92f, l.Length()), pied = 0; foreach (var (c, r, _, _) in _p) pied = Mathf.Max(pied, Lisse(r + 9f, r + 1f, l.DistanceTo(c)));
        // Aucune ravine ne barre l'arrivée à la rampe.
        pied = Mathf.Max(pied, Lisse(17f, 8f, l.DistanceTo(_seuil)));
        return Mele(h0, Mele(2.7f + 1.5f * Fb(l, 21f, 2, 3) - 4.2f * Lisse(0.12f, 0.5f, Br(l, 19f, 4)), 2.6f + 0.3f * Br(l, 7f, 5), pied), m);
    }
    public override float Marche(Vector2 l, float t)
    {
        foreach (var (c, r, _, f) in _p) if (l.DistanceSquaredTo(c) < r * r * 1.8f) { f.Projette(l, out float s, out float q); if (q > 1.3f) return f.Dessus(s, q - 1.3f, f.Haut(l), t); }
        return t;
    }
    public override bool Libre(Vector2 l, float r) { foreach (var o in _p) if (l.DistanceTo(o.c) < o.r * 1.35f + 1.2f + r) return false; return true; }
    protected override void Construit(ModeleMerveille m, Random r)
    {
        var roc = new Facettes(); Color gres = new Color(0.52f, 0.435f, 0.35f).Lerp(Roche, 0.35f);
        foreach (var (c, ray, h, f) in _p)
        {
            var l = new List<Facettes>(); f.Batit(m, l, 1); m.Durs.AddRange(l); bool grand = ray == 20f;
            for (int i = 0; i < (int)(ray * 0.5f); i++) { var q = c + Rond(A(r, 0, 6.28f), ray * A(r, 1.08f, 1.4f)); if (grand) continue; Bloc(roc, r, q, Relief(q, 3), A(r, 0.7f, 2.4f), gres.Darkened(A(r, 0, 0.3f))); }
            // Arbres du sommet, et quelques-uns accrochés aux vires.
            int n = Zone == Zone.Champignons ? (grand ? 2 : ray > 6 ? 1 : 0) : grand ? 3 : 1 + (int)(ray / 5.5f); for (int i = 0; i < n; i++) { var q = c + Rond(i * 2.4f + A(r, 0, 1) + (grand ? 2.6f : c == _voisin ? 0.1f : 0), ray * (grand ? 0.38f : A(r, 0.18f, 0.45f))); if (c == _voisin && q.DistanceTo(Vector2.Zero) < 39f) continue; Plante(m, Arbre(r), V3(q, f.Haut(q) - 0.15f), A(r, 0.6f, 1f), A(r, 0, 6)); }
            Span<float> co = stackalloc float[f.Bancs.Length];
            for (int i = 0; i < (int)(ray * 1.1f); i++) { float s = f.S(A(r, 0, 6.28f)); if (f.RLarge(s) > 0.1f) continue; f.Colonne(s, co); int k = r.Next(3, f.Bancs.Length); if (!f.Bancs[k].Vire || f.Bancs[k].Alt > h - 3) continue; m.Feuilles.Ajoute(Modeles.Buisson(40 + i % 3, P.Flore(new Color(0.33f, 0.40f, 0.18f))), new Transform3D(new Basis(Vector3.Up, i) * Basis.FromScale(Vector3.One * A(r, 0.7f, 1.4f)), V3(f.Point(s, (co[k] + co[k - 1]) * 0.5f), f.Bancs[k].Alt - 0.15f))); }
        }
        // Le pont.
        var dir = _voisin.Normalized(); const int np = 13; var crete = new Vector3[np]; var la = new float[np]; var ep = new float[np]; float x0 = 7.5f, x1 = 36.5f;
        for (int i = 0; i < np; i++) { float t = i / (np - 1f), x = Mathf.Abs(t * 2 - 1); var q = dir * Mele(x0, x1, t); crete[i] = V3(q, H + 0.75f + 0.5f * (1 - x * x) - 0.75f * Lisse(0.75f, 1, x)); la[i] = Mele(4.6f, 8.5f, x * x * x); ep[i] = Mele(2.8f, 9f, Mathf.Pow(x, 2.8f)); }
        Dalle(roc, r, crete, la, ep, (p, n) => n.Y > 0.8f ? Mousse.Lerp(gres, 0.4f) : _p[0].f.Strate(p.Y)); m.Durs.Add(roc);
        for (int i = 0; i < 13; i++) { var q = Rond(i * 2.4f, 20 + i * 5.6f); m.Panaches.Add(new(V3(q, 1.5f + i % 3 * 2.5f), 46 + i % 4 * 12, 11 + i % 3 * 4, 0.42f, 0.012f, 0, i * 0.13f)); }
    }
    ModelePlante Arbre(Random r) => Zone switch
    {
        Zone.Champignons => Modeles.Champignon(230 + r.Next(6), 3.4f, new Color(0.32f, 0.24f, 0.42f), new Color(0.62f, 0.56f, 0.90f), 0.8f),
        Zone.Jungle => Modeles.ArbreAccroche(903 + r.Next(6), 6f, new Color(0.31f, 0.24f, 0.18f), new Color(0.24f, 0.39f, 0.14f)),
        _ => Modeles.ArbreAccroche(1100 + r.Next(6), 6f, new Color(0.33f, 0.25f, 0.19f), new Color(0.33f, 0.39f, 0.17f)),
    };
}

/// <summary>Arches et ponts de pierre : ce que le vent a laissé d'une colline. Une grande arche, une double, deux buttes reliées par un pont.</summary>
public class Arches : Merveille
{
    public const float Portee = 124f; const float H = 25f;
    public override GenreMerveille Genre => GenreMerveille.Arches;
    readonly List<(Vector2 c, float r, FalaiseRonde f)> _b = new(); static readonly Vector2 Ca = new(-44, 40), Cb = new(9, 52); readonly List<(Vector2 c, float r)> _plein = new(); readonly Color[] _bandes;

    public Arches(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee)
    {
        var r = new Random(graine); Color saumon = new Color(0.71f, 0.40f, 0.255f).Lerp(Roche, 0.3f), creme = new(0.80f, 0.60f, 0.42f), rouge = new(0.55f, 0.27f, 0.18f), rose = new(0.70f, 0.45f, 0.33f);
        rouge = rouge.Lerp(saumon, 0.35f); creme = creme.Lerp(saumon, 0.40f); _bandes = new[] { rouge, saumon, saumon, rose, rose, saumon, rouge, saumon, creme, creme, rose, saumon, saumon, rose };
        Butte(r, Ca, a => 21f, H, 21f, 5.5f); Butte(r, Cb, a => 13f, H + 0.3f, 13f, 3f);
        // Ailerons : des lames de grès debout, parallèles, au nord.
        for (int i = 0; i < 5; i++) { float lg = A(r, 11, 18), ep = A(r, 2.8f, 4.2f), a0 = 0.32f + A(r, -0.08f, 0.08f); Butte(r, new Vector2(-62 + i * 13.5f, -52 - (i % 2) * 13 + A(r, -3, 3)), a => 1f / Mathf.Sqrt(Mathf.Pow(Mathf.Cos(a - a0) / ep, 2) + Mathf.Pow(Mathf.Sin(a - a0) / lg, 2)), A(r, 13, 24), lg * 0.62f, 1.1f); }
        var f = _b[0].f; float av = (Cb - Ca).Angle(), a1 = av + 0.6f; const float tr = 4.95f; float Tr(float s) => Mathf.PosMod(f.Angle(s) - a1 + 0.4f, Mathf.Tau) - 0.4f;
        f.RAlt = s => Mele(H + 2f, 3.6f, Mathf.Clamp(Tr(s) / tr, 0, 1)); f.RLarge = s => 5.0f * Lisse(-0.26f, -0.03f, Tr(s)) * Lisse(tr + 0.34f, tr + 0.03f, Tr(s));
        foreach (var (c, e) in new[] { (new Vector2(-28, -8), 8f), (new Vector2(28, -8), 8f), (new Vector2(47, 8), 6f), (new Vector2(66, 32), 6f), (new Vector2(74, 2), 6f) }) _plein.Add((c, e));
        // Épaulements : chaque pied d'arche sort d'un reste de colline.
        Butte(r, new(-37, -10), a => 9.5f, 19f, 9.5f, 2.6f); Butte(r, new(36.5f, -7), a => 7.5f, 11f, 7.5f, 2.2f); Butte(r, new(41, 3), a => 6.5f, 8.5f, 6.5f, 2f); Butte(r, new(80, 0), a => 6.5f, 11f, 6.5f, 2f);
        Coeurs.Add(new Vector3(0, 4, -8)); Coeurs.Add(V3(Ca, H + 1)); Coeurs.Add(new Vector3(58, 4, 17)); Coeurs.Add(V3((Ca + Cb) * 0.5f, 4)); Coeurs.Add(V3((Ca + Cb) * 0.5f, H + 1));
        Parcours.Add(("passe sous la grande arche", new Vector2[] { new(2, -48), new(0, -28), new(0, -8), new(2, 12), new(6, 28) }));
        var v = new List<Vector2> { Ca + Rond(a1 + tr + 0.5f, 28), Ca + Rond(a1 + tr + 0.3f, 24f) }; for (float t = tr - 0.04f; t > 0.1f; t -= 0.25f) v.Add(f.Rampe(f.S(a1 + t))); v.Add(f.Rampe(f.S(a1 + 0.03f), 0.7f)); v.Add(Ca + Rond(a1 - 0.2f, 7)); v.Add(Ca + Rond(av, 4)); for (float x = 9; x < 54; x += 5) v.Add(Ca + Rond(av, x)); v.Add(Cb);
        Parcours.Add(("monte sur la butte et passe le pont", v.ToArray()));
        Vues.Add(("arche", new Vector3(13, 6.5f, 34), new Vector3(-1, 17, -8), 66)); Vues.Add(("pont", new Vector3(-6, 6.5f, 84), new Vector3(-15, 17, 44), 66)); Vues.Add(("double", new Vector3(38, 6, 40), new Vector3(63, 11, 12), 66)); Vues.Add(("ciel", new Vector3(85, 88, 120), new Vector3(0, 8, 0), 56)); Vues.Add(("haut", V3(Ca + Rond(av + 3.0f, 7), H + 5f), new Vector3(20, 14, 10), 72));
    }
    /// <summary>Strates du grès, légèrement ondulées.</summary>
    Color Strate(Vector3 p) { float y = p.Y + 1.1f * Bruit.Perlin(p.X / 26f, p.Z / 26f, G + 11) + 0.12f * p.X * 0.3f; int k = Mathf.FloorToInt(y / 2.1f); return _bandes[Mathf.PosMod(k, _bandes.Length)]; }
    void Butte(Random r, Vector2 c, Func<float, float> pied, float h, float ray, float evase)
    {
        int g = G + 300 + _b.Count * 31; var f = new FalaiseRonde(this, g, c, ray, a => pied(a) * (1 + 0.10f * Tour(a, 1.7f, g) + 0.05f * Tour(a, 5f, g + 1)), true) { Coiffe = true, Fond = Fond, Vires = (q, n) => new Color(0.76f, 0.50f, 0.34f), Pas = ray > 16 ? 2.9f : 2.4f };
        f.Haut = l => h + 0.9f * (1 - Mathf.Pow(l.DistanceTo(c) / ray, 2)) + 0.4f * Bruit.Perlin(l.X / 6f, l.Y / 6f, g); var b = new List<Banc> { new(-1.4f, -0.4f, _bandes[0]), new(2.6f, 0.4f, _bandes[1]), new(6.5f, evase * 0.55f, _bandes[1], false, 0.4f) }; float y = 6.5f; int k = 1;
        while (y < h + 6) { y += A(r, 1.9f, 3.4f); k++; bool haut = y > h * 0.8f; b.Add(new(y, haut ? A(r, 0.25f, 0.6f) * Mathf.Min(1, evase / 2) : k % 3 == 0 ? -0.35f : evase * 0.11f + 0.15f, _bandes[k % _bandes.Length], false, Mathf.Min(0.4f, ray * 0.03f))); }
        f.Bancs = b.ToArray(); f.Bord = ray * 1.7f; _b.Add((c, ray, f));
    }
    float Tour(float a, float f, int g) => Bruit.Perlin(new Vector3(Mathf.Cos(a) * f, Mathf.Sin(a) * f, g * 3.7f), G + g);
    float Fond(Vector2 l) => Relief(l, Naturel(l));
    public override float Relief(Vector2 l, float h0)
    {
        float m = Lisse(Portee - 4f, 84f, l.Length()); float b = 3.8f + 3.4f * Fb(l, 40f, 2, 3), k = Mathf.Floor(b / 1.3f); b = Mele(b, (k + Lisse(0.4f, 0.9f, b / 1.3f - k)) * 1.3f, 0.7f); b = Mathf.Max(b, 1.2f);
        float plat = 0; foreach (var (c, _, f) in _b) { f.Projette(l, out _, out float q); plat = Mathf.Max(plat, Lisse(-9f, -1f, q)); } foreach (var (c, r) in _plein) plat = Mathf.Max(plat, Lisse(r + 8, r, l.DistanceTo(c)));
        return Mele(h0, Mele(b, 3.4f, plat), m);
    }
    public override float Marche(Vector2 l, float t) { foreach (var (c, r, f) in _b) if (l.DistanceSquaredTo(c) < 900) { f.Projette(l, out float s, out float q); if (q > 1.3f) return f.Dessus(s, q - 1.3f, f.Haut(l), t); } return t; }
    public override bool Libre(Vector2 l, float r) { foreach (var o in _b) { if (l.DistanceSquaredTo(o.c) > 1600) continue; o.f.Projette(l, out _, out float q); if (q > -1.8f - r) return false; } foreach (var o in _plein) if (l.DistanceTo(o.c) < o.r + r) return false; return true; }
    public override Color Teinte(Vector2 l, float alt, float plat, Color c) { float m = Lisse(Portee - 10, 70, l.Length()); return c.Lerp(Strate(V3(l, alt * 1.6f)).Lerp(Sol2, 0.45f), m * (0.45f + 0.4f * Lisse(0.98f, 0.9f, plat))); }
    protected override void Construit(ModeleMerveille m, Random r)
    {
        var roc = new Facettes(); foreach (var (c, ray, f) in _b) { var l = new List<Facettes>(); f.Batit(m, l, 1); m.Durs.AddRange(l); }
        Color T(Vector3 p, Vector3 n) => n.Y > 0.82f ? new Color(0.76f, 0.51f, 0.35f) : Strate(p).Lerp(_bandes[1], 0.35f);
        void Une(Vector2 a, Vector2 b, float h, float ep0, float ep1, float trav0, float trav1, float puiss, float penche)
        {
            int n = Mathf.RoundToInt((h * 2 + a.DistanceTo(b)) / 3.2f); var axe = new Vector3[n + 1]; var ep = new Vector2[n + 1]; var cote = (b - a).Normalized().Orthogonal(); float sa = Relief(a, 3), sb = Relief(b, 3);
            for (int i = 0; i <= n; i++) { float t = i / (float)n, an = Mathf.Pi * t, ca = Mathf.Cos(an), x = 0.5f - 0.5f * Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), puiss), y = Mathf.Pow(Mathf.Max(Mathf.Sin(an), 0), 0.82f), pied = Mathf.Pow(1 - y, 1.5f); var q = a.Lerp(b, x) + cote * (penche * y + 2.6f * Bruit.Perlin(t * 4, 0.3f, G + n) * Mathf.Sin(an)); axe[i] = V3(q, Mele(sa, sb, x) - 2.2f + (h + 2.2f) * y * (1 + 0.05f * Mathf.Sin(t * 5) + 0.09f * Bruit.Perlin(t * 6, 5.5f, G + n))); float g = 1 + 0.42f * Bruit.Perlin(t * 5.5f, 2.7f, G + n), large = 1 + 0.35f * Bruit.Perlin(t * 4.2f, 8.1f, G + n); ep[i] = new Vector2(Mele(ep1, ep0, Mathf.Pow(pied, 0.8f)) * g, Mele(trav1, trav0, Mathf.Pow(pied, 0.8f)) * large); }
            Arc(roc, r, axe, ep, T);
        }
        Une(new(-28, -8), new(28, -8), 36f, 6.6f, 2.5f, 5.6f, 3.0f, 0.72f, 2.5f);
        Une(new(47, 8), new(66, 32), 21f, 4.6f, 1.9f, 4.2f, 2.3f, 0.75f, -1.5f); Une(new(47, 8), new(74, 2), 17f, 4.4f, 1.7f, 4.0f, 2.1f, 0.75f, 1.2f);
        var dir = (Cb - Ca).Normalized(); const int np = 17; var crete = new Vector3[np]; var la = new float[np]; var epp = new float[np];
        for (int i = 0; i < np; i++) { float t = i / (np - 1f), x = Mathf.Abs(t * 2 - 1); crete[i] = V3(Ca + dir * Mele(9f, 48f, t), H + 0.75f + 0.9f * (1 - x * x) - 0.8f * Lisse(0.72f, 1, x)); la[i] = Mele(5.0f, 10f, x * x * x); epp[i] = Mele(3.2f, 15f, Mathf.Pow(x, 2.6f)); }
        Dalle(roc, r, crete, la, epp, T);
        // Rochers en équilibre et blocs tombés.
        for (int i = 0; i < 7; i++) { var q = Rond(i * 0.9f + 4.6f, A(r, 58, 80)); if (!Libre(q, 6)) continue; float s = Relief(q, 3), h = A(r, 3, 6); Arc(roc, r, new[] { V3(q, s - 1), V3(q + new Vector2(0.05f, 0), s + h * 0.6f), V3(q + new Vector2(0.1f, 0.02f), s + h) }, new[] { new Vector2(2.2f, 2.2f), new Vector2(1.1f, 1.1f), new Vector2(0.8f, 0.8f) }, T, 7); Bloc(roc, r, q, s + h + 1.0f, A(r, 3.6f, 5.4f), _bandes[3], 0.6f); }
        for (int i = 0; i < 34; i++) { var o = i < 14 ? new Vector2(i % 2 == 0 ? -28 : 28, -8) : _b[i % _b.Count].c; float ro = i < 14 ? 8 : _b[i % _b.Count].r; var q = o + Rond(A(r, 0, 6.28f), ro * A(r, 1.05f, 1.6f)); if (Mathf.Abs(q.X) < 14 && q.Y < 30 || o == Ca || !Libre(q, 0)) continue; Bloc(roc, r, q, Relief(q, 3), Mathf.Pow((float)r.NextDouble(), 2) * 2.8f + 0.6f, Strate(V3(q, A(r, 4, 20)))); }
        m.Durs.Add(roc);
    }
}

/// <summary>Champ de geysers : une croûte pâle, un tertre de vasques en gradins, des sources aux couleurs vives, des jets qui partent à leur heure.</summary>
public class Geysers : Merveille
{
    public const float Portee = 116f; const float Base = 3.4f, Rt = 30f, Marche_ = 1.4f; const int Niv = 6;
    public override GenreMerveille Genre => GenreMerveille.Geysers;
    static readonly Vector2 Tertre = new(-16, -24); static readonly Color Creme = new(0.83f, 0.78f, 0.68f), Orange = new(0.72f, 0.40f, 0.17f), Rouille = new(0.46f, 0.23f, 0.13f), Jaune = new(0.78f, 0.62f, 0.26f), Gris = new(0.62f, 0.60f, 0.56f);
    readonly List<(Vector2 c, float r)> _sources = new(); readonly List<(Vector2 c, float h, float per)> _cones = new(); const float Acces = 0.98f;
    static float R(int k) => Rt - 4.4f * k;
    static float Alt(int k) => Base + Marche_ * (k + 1);

    public Geysers(Planete p, Vector3 d, float tour, int graine, Zone z) : base(p, d, tour, graine, z, Portee)
    {
        var r = new Random(graine); _sources.Add((new Vector2(27, 25), 17f)); _cones.Add((Tertre, 34f, 36f));
        for (int e = 0; e < 300 && _sources.Count < 7; e++) { var c = Rond(A(r, 0, 6.28f), A(r, 20, 72)); float ra = A(r, 3.2f, 6.5f); if (c.DistanceTo(Tertre) > Rt + ra + 8 && _sources.All(o => o.c.DistanceTo(c) > o.r + ra + 7)) _sources.Add((c, ra)); }
        for (int e = 0; e < 300 && _cones.Count < 6; e++) { var c = Rond(A(r, 0, 6.28f), A(r, 18, 70)); if (c.DistanceTo(Tertre) > Rt + 9 && _sources.All(o => o.c.DistanceTo(c) > o.r + 6) && _cones.All(o => o.c.DistanceTo(c) > 16) && c.DistanceTo(new Vector2(4, 48)) > 14 && c.DistanceTo(new Vector2(19, 10)) > 12) _cones.Add((c, A(r, 9, 21), A(r, 13, 26))); }
        Coeurs.Add(V3(new Vector2(4, 2), Base)); Coeurs.Add(V3(Tertre + Rond(Acces, 6), Alt(Niv - 1))); Coeurs.Add(new Vector3(27, Base, 5)); Coeurs.Add(new Vector3(8, Base, 40));
        var haut = Rond(Acces, 1); Parcours.Add(("traverse le champ et monte au sommet des vasques", new[] { new Vector2(2, 96), new(3, 60), new(3, 30), Tertre + haut * 36, Tertre + haut * 30, Tertre + haut * 22, Tertre + haut * 14, Tertre + haut * 6.5f }));
        Vues.Add(("vasques", new Vector3(19, 9, 10), V3(Tertre, 7.5f), 62)); Vues.Add(("source", new Vector3(4, 16, 48), new Vector3(30, 2, 22), 60)); Vues.Add(("ciel", new Vector3(52, 78, 82), new Vector3(0, 2, 0), 56)); Vues.Add(("loin", new Vector3(30, 7, 88), new Vector3(-6, 12, -10), 60));
    }
    public override float Relief(Vector2 l, float h0)
    {
        float m = Lisse(Portee - 4f, 80f, l.Length()), h = Base + 0.35f * Fb(l, 12f, 2, 3), e = l.DistanceTo(Tertre); h = Mele(h, Base, Lisse(Rt + 9, Rt + 3, e));
        foreach (var (c, r) in _sources) { float x = l.DistanceTo(c); h = Mele(h, Base + 0.12f, Lisse(r + 5, r + 1.5f, x)) - (1.0f + 0.05f * r) * Lisse(r + 0.8f, r - 2.6f, x); }
        foreach (var (c, _, _) in _cones) h = Mele(h, Base, Lisse(8, 5, l.DistanceTo(c)));
        if (e < Rt - 4) h = Base + (Rt - 4 - e) * 0.27f; return Mele(h0, h, m);
    }
    public override float Marche(Vector2 l, float t) { float e = l.DistanceTo(Tertre) + 2.2f; if (e > Rt - 1) return t; for (int k = Niv - 1; k >= 0; k--) if (e < R(k) - 0.6f) return Mathf.Max(t, Mathf.Min(Alt(k) - 0.2f, Rampe(e))); return t; }
    /// <summary>Les gradins ne se montent que par la rampe ; les petits cônes se contournent.</summary>
    public override bool Barre(Vector2 l)
    {
        float e = l.DistanceTo(Tertre); if (e < Rt + 2f && Mathf.Abs(Mathf.AngleDifference(Acces, (l - Tertre).Angle())) * e > 3.6f) return true;
        for (int i = 1; i < _cones.Count; i++) if (l.DistanceTo(_cones[i].c) < 5f) return true; return false;
    }
    static float Rampe(float e) => Mele(Base - 0.05f, Alt(Niv - 1), Mathf.Clamp((Rt + 1.5f - e) / (Rt + 1.5f - 7f), 0, 1));
    public override bool Libre(Vector2 l, float r) => l.Length() > 82 + r;
    public override Color Teinte(Vector2 l, float alt, float plat, Color c)
    {
        float m = Lisse(Portee - 12, 72, l.Length() + 9 * Br(l, 17f, 7)); if (m <= 0) return c; var s = Creme.Lerp(Gris, Lisse(-0.1f, 0.5f, Br(l, 9f, 5))).Lerp(new Color(0.70f, 0.58f, 0.42f), Lisse(0.1f, 0.6f, Br(l, 14f, 6)) * 0.7f);
        foreach (var (o, r) in _sources) { float x = (l.DistanceTo(o) - r) / (r * 0.55f + 2f), a = (l - o).Angle(), lg = 0.55f + 0.9f * Lisse(-0.1f, 0.5f, Tour(a, 3.4f, 9)); s = s.Lerp(Jaune.Lerp(Orange, Lisse(0.9f, 0.4f, x / lg)).Lerp(Rouille, Lisse(0.45f, 0.05f, x / lg)), Lisse(1f, 0.55f, x / lg) * 0.92f); }
        float t = (l.DistanceTo(Tertre) - Rt) / 9f; s = s.Lerp(Orange.Lerp(Rouille, 0.4f), Lisse(1f, 0.1f, t + 0.8f * Br(l, 5f, 8)) * 0.6f); return c.Lerp(s, m);
    }
    float Tour(float a, float f, int g) => Bruit.Perlin(new Vector3(Mathf.Cos(a) * f, Mathf.Sin(a) * f, g * 3.7f), G + g);

    protected override void Construit(ModeleMerveille m, Random r)
    {
        // Le tertre : gradins festonnés, coupés d'une rampe.
        const int N = 150; var f = new Facettes(); var phase = Enumerable.Range(0, Niv).Select(_ => A(r, 0, 6)).ToArray();
        float Bord(int k, float a) { int n = Mathf.Max(4, Mathf.RoundToInt(6.28f * R(k) / 7.5f)); return R(k) + 1.7f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * n * 0.5f + phase[k])), 0.6f) - 0.9f + 0.9f * Tour(a, 1.6f, 20 + k); }
        var rangs = new List<(int k, float dr, float dy, int sorte)>(); // sorte : 0 paroi, 1 lèvre, 2 fond
        for (int k = 0; k < Niv; k++) { rangs.Add((k, 0.75f, -Marche_ - (k == 0 ? 0.7f : 0.25f), 2)); rangs.Add((k, 0.42f, -Marche_ * 0.45f, 0)); rangs.Add((k, 0.02f, 0.16f, 0)); rangs.Add((k, -0.42f, 0.14f, 1)); rangs.Add((k, -0.75f, -0.22f, 1)); }
        rangs.Add((Niv, 4.2f, 0f, 2)); rangs.Add((Niv, 2.5f, 0.35f, 3)); rangs.Add((Niv, 1.55f, 1.7f, 3)); rangs.Add((Niv, 1.0f, 2.2f, 3)); rangs.Add((Niv, 0.6f, 1.2f, 3)); rangs.Add((Niv, 0.01f, 0.9f, 3));
        Vector3 S(int i, int q, bool jit = true)
        {
            var (k, dr, dy, _) = rangs[q]; float a = (i % N) * Mathf.Tau / N; if (k == Niv) return V3(Tertre + Rond(a, dr * (1 + 0.12f * (Bruit.Alea(i % N / 6, q, G) - 0.5f))), Alt(Niv - 1) - 0.05f + dy);
            float e = Bord(k, a) + dr, y = Alt(k) + dy + (jit ? (Bruit.Alea(i % N, q, G) - 0.5f) * 0.07f : 0), ec = Mathf.Abs(Mathf.AngleDifference(Acces, a)) * e, voie = Lisse(5.2f, 3.8f, ec); bool pied = k == 0 && q == 0; if (pied) e += 2.7f * voie; // la rampe part du sol, sans marche
            return V3(Tertre + Rond(a, e), Mele(y, pied ? Base - 0.35f : Rampe(e), voie));
        }
        bool Seche(int i, int q) { var p = S(i, q); return Mathf.Abs(Mathf.AngleDifference(Acces, i * Mathf.Tau / N)) * new Vector2(p.X, p.Z).DistanceTo(Tertre) < 5.4f; }
        for (int q = 1; q < rangs.Count; q++) for (int i = 0; i < N; i++)
        {
            Vector3 a = S(i, q - 1), b = S(i + 1, q - 1), c = S(i, q), d = S(i + 1, q); int so = rangs[q].sorte, k = Math.Min(rangs[q].k, Niv - 1); float n = Tour(i * Mathf.Tau / N, 14f, 30 + k); var col = so switch { 0 => rangs[q].dy < 0 ? Creme.Lerp(Orange, 0.42f + 0.30f * n).Lerp(Rouille, 0.18f + 0.25f * Lisse(0f, 0.6f, n)) : Creme.Lerp(Jaune, 0.22f + 0.25f * n).Lerp(Orange, 0.16f), 1 => Creme.Lightened(0.12f), 2 => new Color(0.62f, 0.70f, 0.64f), _ => Gris.Lerp(Creme, 0.4f) }; if (Seche(i, q)) col = Creme.Lerp(Gris, 0.35f);
            var axe = V3(Tertre, -30); f.TriDehors(a, b, c, axe, Nu(col, A(r, 0.93f, 1.07f))); f.TriDehors(b, d, c, axe, Nu(col, A(r, 0.93f, 1.07f)));
        }
        m.Durs.Add(f);
        for (int k = 0; k < Niv - 1; k++)
        {
            Color chaud = new Color(0.10f, 0.50f, 0.56f).Lerp(new Color(0.40f, 0.62f, 0.52f), 1 - k / (float)(Niv - 1)), bord = new Color(0.56f, 0.66f, 0.50f).Lerp(Jaune, 0.35f * (1 - k / 5f)); int qa = k * 5 + 4, qb = (k + 1) * 5;
            for (int i = 0; i < N; i++) { if (Seche(i, qa) || Seche(i + 1, qa)) continue; Vector3 P1(int j, float t) { Vector3 x = S(j, qa, false), y = S(j, qb, false); var z = x.Lerp(y, t); z.Y = Alt(k) + 0.02f; return z; } Vector2 U(Vector3 v) => new(v.X + 1000, v.Z); for (int t = 0; t < 2; t++) { Vector3 a = P1(i, t == 0 ? -0.08f : 0.45f), b = P1(i + 1, t == 0 ? -0.08f : 0.45f), c = P1(i, t == 0 ? 0.45f : 1.03f), d = P1(i + 1, t == 0 ? 0.45f : 1.03f); Color c0 = (t == 0 ? bord : chaud) with { A = 0.86f }, c1 = chaud with { A = 0.9f }; m.Nappes.Tri(a, b, c, U(a), U(b), U(c), c0, c0, c1); m.Nappes.Tri(b, d, c, U(b), U(d), U(c), c0, c1, c1); } }
        }
        // Les sources : du bleu profond au cœur jusqu'à la rouille des bords.
        foreach (var (c, ra) in _sources)
        {
            Color T(float t) => (t < 0.45f ? new Color(0.02f, 0.17f, 0.36f).Lerp(new Color(0.06f, 0.42f, 0.52f), t / 0.45f) : t < 0.68f ? new Color(0.06f, 0.42f, 0.52f).Lerp(new Color(0.42f, 0.56f, 0.22f), (t - 0.45f) / 0.23f) : t < 0.84f ? new Color(0.42f, 0.56f, 0.22f).Lerp(new Color(0.78f, 0.45f, 0.10f), (t - 0.68f) / 0.16f) : new Color(0.78f, 0.45f, 0.10f).Lerp(Rouille, (t - 0.84f) / 0.16f)).Darkened(0.10f) with { A = Mele(0.95f, 0.30f, Lisse(0.72f, 1f, t)) };
            Nappe(m.Nappes, c, a => (ra + 0.5f) * (1 + 0.07f * Tour(a, 2.2f, 41)), Base - 0.03f, T, ra > 9 ? 44 : 22, ra > 9 ? 9 : 6); for (int i = 0; i < (ra > 9 ? 4 : 1); i++) m.Panaches.Add(new(V3(c + Rond(i * 1.7f, ra * 0.4f), Base), ra > 9 ? 24 : 10, ra > 9 ? 22 : 13, 0.5f, 0.07f, 0, i * 0.29f + ra));
        }
        for (int i = 0; i < _cones.Count; i++)
        {
            var (c, h, per) = _cones[i]; float pied = i == 0 ? Alt(Niv - 1) + 1.3f : Base + 0.9f; if (i > 0) { var co = new Facettes(); var pr = new (float r, float y)[] { (4.4f, -0.6f), (3.0f, 0.35f), (1.7f, 0.9f), (1.0f, 1.7f), (0.55f, 1.6f), (0.42f, 0.6f), (0.01f, 0.4f) }; for (int q = 1; q < pr.Length; q++) for (int j = 0; j < 12; j++) { Vector3 K(int u, int v) { u %= 12; float a = u * Mathf.Tau / 12 + v % 2 * 0.26f, e = pr[v].r * (1 + 0.35f * (Bruit.Alea(u, v + i * 9, G) - 0.5f)); return V3(c + Rond(a, e), Base + pr[v].y * (1 + 0.3f * (Bruit.Alea(u, v + 50, G) - 0.5f))); } var axe = V3(c, -4); co.TriDehors(K(j, q - 1), K(j + 1, q - 1), K(j, q), axe, Nu(q < 3 ? Creme.Lerp(Orange, 0.35f) : Gris, A(r, 0.9f, 1.1f))); co.TriDehors(K(j + 1, q - 1), K(j + 1, q), K(j, q), axe, Nu(q < 3 ? Creme : Gris, A(r, 0.9f, 1.1f))); } m.Durs.Add(co); }
            float ph = (float)r.NextDouble(); m.Jets.Add(new(V3(c, pied), h, i == 0 ? 1.0f : 0.55f, per, ph)); m.Panaches.Add(new(V3(c, pied), i == 0 ? 9 : 5, i == 0 ? 24 : 13, 0.62f, 0.14f, 0, ph)); m.Panaches.Add(new(V3(c, pied), h * 0.75f, h * 1.5f, 0.95f, 0.13f, per, ph)); m.Panaches.Add(new(V3(c, pied - 0.3f), h * 0.20f + 0.8f, h * 1.04f, 1.0f, 0.9f, per, ph));
        }
        // Arbres morts, blanchis jusqu'au genou.
        for (int i = 0; i < 13; i++) { var q = Rond(A(r, 0, 6.28f), A(r, 50, 88)); if (_sources.Any(o => o.c.DistanceTo(q) < o.r + 4) || q.DistanceTo(Tertre) < Rt + 6 || _cones.Any(o => o.c.DistanceTo(q) < 7) || Mathf.Abs(q.X - 2) < 5) continue; var a = Modeles.ArbreMort(500 + i * 13, A(r, 5, 8.5f), new Color(0.40f, 0.36f, 0.32f)); int i0 = m.Decor.V.Count; float y = Relief(q, Base); m.Decor.Ajoute(a.Bois, new Transform3D(new Basis(Vector3.Up, i), V3(q, y - 0.15f))); for (int k = i0; k < m.Decor.V.Count; k++) if (m.Decor.V[k].Y < y + 1.1f) m.Decor.C[k] = Creme; }
    }
}
