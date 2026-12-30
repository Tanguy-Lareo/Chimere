using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Formations naturelles à voir, sculptées dans la planète elle-même.</summary>
public enum GenreMerveille { Canyon, Cascade, Geysers, Caldeira, Pitons, Gouffre, Arches }

/// <summary>Surface d'eau en altitude : cascade, vasque, ruisseau. UV : largeur et longueur en mètres. L'alpha du sommet est l'opacité.</summary>
public class Eaux
{
    public readonly List<Vector3> V = new(), N = new(); public readonly List<Vector2> UV = new(); public readonly List<Color> C = new();
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Color ca, Color cb, Color cc)
    {
        var n = (c - a).Cross(b - a); if (n.LengthSquared() < 1e-10f) return; n = n.Normalized();
        if (n.Y < -0.2f) { (b, c) = (c, b); (ub, uc) = (uc, ub); (cb, cc) = (cc, cb); n = -n; }
        V.Add(a); V.Add(b); V.Add(c); UV.Add(ua); UV.Add(ub); UV.Add(uc); C.Add(ca); C.Add(cb); C.Add(cc); N.Add(n); N.Add(n); N.Add(n);
    }
    public ArrayMesh Maillage()
    {
        var m = new ArrayMesh(); if (V.Count == 0) return m;
        var t = new Godot.Collections.Array(); t.Resize((int)Mesh.ArrayType.Max);
        t[(int)Mesh.ArrayType.Vertex] = V.ToArray(); t[(int)Mesh.ArrayType.Normal] = N.ToArray(); t[(int)Mesh.ArrayType.TexUV] = UV.ToArray(); t[(int)Mesh.ArrayType.Color] = C.ToArray();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, t); return m;
    }
}

/// <summary>Voile de vapeur ou d'embruns : panneau tourné vers la caméra. Période nulle : permanent.</summary>
public record struct Panache(Vector3 Pied, float Large, float Haut, float Force, float Montee, float Periode, float Phase);
/// <summary>Geyser : pied, hauteur du jet, rayon à la base, période (s), phase (0 à 1).</summary>
public record struct Jet(Vector3 Pied, float Haut, float Rayon, float Periode, float Phase);

/// <summary>Une merveille prête à poser : roches par morceaux (affichage et collision), eaux, vapeurs. Tout est dans le repère du lieu.</summary>
public class ModeleMerveille
{
    public readonly List<Facettes> Durs = new();
    /// <summary>Decor : solide, sans collision (troncs, arbustes secs).</summary>
    public readonly Facettes Feuilles = new(), Lueur = new(), Decor = new();
    public readonly Eaux Chutes = new(), Nappes = new();
    /// <summary>Témoins de la recette (plan local) : roche qui doit se voir, bords qui doivent être sous terre.</summary>
    public readonly List<Vector3> Visibles = new(), Enfouis = new();
    public readonly List<Panache> Panaches = new(); public readonly List<Jet> Jets = new();
    public int Triangles => Durs.Sum(f => f.Triangles) + Feuilles.Triangles + Lueur.Triangles + Decor.Triangles + (Chutes.V.Count + Nappes.V.Count) / 3;
}

/// <summary>
/// Une merveille : un pays rond de la planète dont elle redessine le relief. Tout se calcule dans un plan local (x, z en mètres,
/// y = altitude), enroulé ensuite sur la sphère. Les parois sont des maillages à strates ; le terrain, trop grossier pour un
/// à-pic, reste en retrait derrière elles.
/// </summary>
public abstract class Merveille
{
    public readonly Planete P; public readonly int Graine; public readonly Vector3 Dir; public readonly Basis B; public readonly Zone Zone;
    readonly Basis _inv; public readonly float CosRayon;
    public Lieu Lieu;
    public abstract GenreMerveille Genre { get; }
    /// <summary>Au-delà, la planète reprend son relief naturel (m).</summary>
    public readonly float Rayon;
    /// <summary>Points où la merveille se découvre : plan local, y = altitude.</summary>
    public readonly List<Vector3> Coeurs = new();
    /// <summary>Promenades que l'essai automatique refait à pied. Un seul point : on y va de la campagne, par le chemin que l'essai trouve.</summary>
    public readonly List<(string nom, Vector2[] pts)> Parcours = new();
    /// <summary>Points de vue des captures (plan local, y = altitude).</summary>
    public readonly List<(string nom, Vector3 oeil, Vector3 cible, float fov)> Vues = new();
    protected readonly int G; protected readonly Color Roche, Sol1, Sol2, Greve, Mousse;

    protected Merveille(Planete p, Vector3 dir, float tour, int graine, Zone zone, float rayon)
    {
        P = p; Dir = dir; Graine = graine; Zone = zone; Rayon = rayon; G = graine & 0xffff;
        B = Planete.Base(dir) * new Basis(Vector3.Up, tour); _inv = B.Transposed(); CosRayon = Mathf.Cos(rayon / p.Rayon);
        var b = Biomes.De(zone); Roche = b.Roche; Sol1 = p.Flore(b.Sol1); Sol2 = p.Flore(b.Sol2); Greve = b.Greve; Mousse = p.Flore(b.Sol2.Lerp(b.Herbe1, 0.5f));
    }

    // ---------- Plan local ↔ sphère ----------

    public Vector2 Local(Vector3 d)
    {
        var a = _inv * d; float l = Mathf.Sqrt(a.X * a.X + a.Z * a.Z); if (l < 1e-7f) return Vector2.Zero;
        float t = Mathf.Atan2(l, a.Y) * P.Rayon / l; return new Vector2(a.X * t, a.Z * t);
    }
    public Vector3 Direction(Vector2 l)
    {
        float r = l.Length(); if (r < 1e-5f) return Dir;
        float t = r / P.Rayon, s = Mathf.Sin(t) / r; return (B * new Vector3(l.X * s, Mathf.Cos(t), l.Y * s)).Normalized();
    }
    /// <summary>Plan local → repère du nœud posé au niveau de la mer sous le centre.</summary>
    public Vector3 Courbe(Vector3 p)
    {
        float r = Mathf.Sqrt(p.X * p.X + p.Z * p.Z), t = r / P.Rayon, h = P.Rayon + p.Y, s = r < 1e-5f ? 0 : Mathf.Sin(t) / r * h;
        return new Vector3(p.X * s, Mathf.Cos(t) * h - P.Rayon, p.Z * s);
    }
    public Transform3D Pose => new(B, Dir * P.Rayon);
    public Vector3 Monde(Vector3 p) => Pose * Courbe(p);
    /// <summary>Altitude naturelle, sans la merveille.</summary>
    public float Naturel(Vector2 l) => P.Brute(Direction(l));

    // ---------- Ce que chaque merveille définit ----------

    /// <summary>Altitude du terrain.</summary>
    public abstract float Relief(Vector2 l, float h0);
    /// <summary>Altitude où l'on marche quand un maillage recouvre le terrain ; jamais au-dessus de lui.</summary>
    public virtual float Marche(Vector2 l, float terrain) => terrain;
    /// <summary>Paroi posée sur le terrain, que le relief seul ne montre pas : on la contourne à pied.</summary>
    public virtual bool Barre(Vector2 l) => false;
    /// <summary>Peut-on y semer un objet de ce rayon ?</summary>
    public abstract bool Libre(Vector2 l, float r);
    /// <summary>Herbe rase jusqu'au bord du vide, là où rien de plus gros ne se sème.</summary>
    public virtual bool Herbe(Vector2 l, float h) => false;
    /// <summary>Densité de brume maximale : on doit voir la merveille en entier.</summary>
    public virtual float Brume => 0.0036f;
    public virtual Color Teinte(Vector2 l, float alt, float plat, Color c) => c;
    /// <summary>Teinte de l'eau douce : a = turbidité ÷ 3 ; alpha négatif : inchangée.</summary>
    public virtual Color? Eau(Vector2 l) => null;
    protected abstract void Construit(ModeleMerveille m, Random r);

    public ModeleMerveille Construit()
    {
        var m = new ModeleMerveille(); Construit(m, new Random(Graine));
        foreach (var f in m.Durs) Enroule(f); Enroule(m.Feuilles); Enroule(m.Lueur); Enroule(m.Decor);
        foreach (var e in new[] { m.Chutes, m.Nappes }) for (int i = 0; i < e.V.Count; i++) { e.N[i] = (Courbe(e.V[i] + e.N[i] * 0.1f) - Courbe(e.V[i])).Normalized(); e.V[i] = Courbe(e.V[i]); }
        for (int i = 0; i < m.Panaches.Count; i++) m.Panaches[i] = m.Panaches[i] with { Pied = Courbe(m.Panaches[i].Pied) };
        for (int i = 0; i < m.Jets.Count; i++) m.Jets[i] = m.Jets[i] with { Pied = Courbe(m.Jets[i].Pied) };
        m.Durs.RemoveAll(f => f.V.Count == 0);
        return m;
    }

    void Enroule(Facettes f)
    {
        for (int i = 0; i < f.V.Count; i += 3)
        {
            Vector3 a = Courbe(f.V[i]), b = Courbe(f.V[i + 1]), c = Courbe(f.V[i + 2]); var n = (c - a).Cross(b - a).Normalized();
            f.V[i] = a; f.V[i + 1] = b; f.V[i + 2] = c; f.N[i] = f.N[i + 1] = f.N[i + 2] = n;
        }
    }

    // ---------- Outils ----------

    protected static float Lisse(float a, float b, float x) => Bruit.Lisse(a, b, x);
    protected static float Mele(float a, float b, float t) => Mathf.Lerp(a, b, t);
    protected float Br(Vector2 l, float e, int g) => Bruit.Perlin(l.X / e, l.Y / e, G + g);
    protected float Fb(Vector2 l, float e, int o, int g) => Bruit.Fbm(l.X / e, l.Y / e, o, G + g);
    internal static Vector2 Rond(float a, float r) => new(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
    protected static Vector3 V3(Vector2 l, float y) => new(l.X, y, l.Y);
    protected static Color Nu(Color c, float f) => Facettes.Nuance(c, f);
    protected static float A(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    /// <summary>Couleur du sol en un point du plan : la même que celle du terrain, pour des raccords invisibles.</summary>
    public Color CouleurSol(Vector2 l, float alt, Vector3 n, float nuance)
    {
        var d = Direction(l); Span<float> w = stackalloc float[Biomes.Nb]; P.Poids(d, w, out _);
        return P.Couleur(d * (P.Rayon + alt), w, P.Mer(d), P.Sentier(d), (B * n).Normalized().Lerp(d, 0.35f).Normalized(), nuance);
    }

    /// <summary>Rocher facetté posé dans le plan local.</summary>
    protected void Bloc(Facettes f, Random r, Vector2 l, float sol, float taille, Color col, float ecrase = 0.7f)
    {
        var pts = new List<Vector3>(); int n = 13; var b = new Basis(Vector3.Up, A(r, 0, 6.28f)) * new Basis(Vector3.Right, A(r, -0.25f, 0.25f));
        for (int i = 0; i < n; i++) { float y = 1 - 2 * (i + 0.5f) / n, a = i * 2.4f + A(r, -0.4f, 0.4f), h = Mathf.Sqrt(1 - y * y); pts.Add(V3(l, sol + taille * 0.18f * ecrase) + b * (new Vector3(Mathf.Cos(a) * h, y * ecrase, Mathf.Sin(a) * h * A(r, 0.7f, 0.95f)) * taille * 0.5f * A(r, 0.85f, 1.12f))); }
        f.Enveloppe(pts, (p, nr) => Nu(nr.Y > 0.75f ? col.Lerp(Sol2, 0.35f) : col, A(r, 0.88f, 1.1f)));
    }

    /// <summary>Pont de pierre : une dalle épaisse le long d'une ligne de crête, plate dessus, voûtée dessous.</summary>
    protected void Dalle(Facettes f, Random r, IList<Vector3> crete, IList<float> large, IList<float> epais, Func<Vector3, Vector3, Color> col)
    {
        var axe = crete[^1] - crete[0]; axe.Y = 0; axe = axe.Normalized(); var c = new Vector3(-axe.Z, 0, axe.X);
        (float x, float y)[] sec = { (-0.5f, -0.10f), (-0.2f, 0.02f), (0.22f, 0f), (0.5f, -0.10f), (0.56f, -0.42f), (0.36f, -0.88f), (-0.05f, -1f), (-0.40f, -0.86f), (-0.55f, -0.45f) };
        Vector3[] prec = null;
        for (int i = 0; i < crete.Count; i++)
        {
            var ici = new Vector3[sec.Length];
            for (int k = 0; k < sec.Length; k++) { bool dessus = k is 1 or 2; ici[k] = crete[i] + c * (sec[k].x * large[i] + (dessus ? 0 : A(r, -0.35f, 0.35f))) + Vector3.Up * (sec[k].y * epais[i] + (dessus ? A(r, -0.05f, 0.05f) : A(r, -0.3f, 0.3f))); }
            if (prec != null)
            {
                var m = (crete[i] + crete[i - 1]) * 0.5f - Vector3.Up * (epais[i] + epais[i - 1]) * 0.25f;
                for (int k = 0; k < sec.Length; k++)
                {
                    int q = (k + 1) % sec.Length;
                    void T(Vector3 a, Vector3 b, Vector3 d) { var n = (d - a).Cross(b - a).Normalized(); var g = (a + b + d) / 3; if (n.Dot(g - m) < 0) n = -n; f.TriDehors(a, b, d, m, Nu(col(g, n), A(r, 0.92f, 1.08f))); }
                    if ((i + k) % 2 == 0) { T(prec[k], prec[q], ici[k]); T(prec[q], ici[q], ici[k]); } else { T(prec[k], prec[q], ici[q]); T(prec[k], ici[q], ici[k]); }
                }
            }
            prec = ici;
        }
    }

    /// <summary>Arche : un boyau de roche le long d'un chemin vertical ; demi-épaisseurs dans le plan de l'arche et en travers.</summary>
    protected void Arc(Facettes f, Random r, IList<Vector3> axe, IList<Vector2> ep, Func<Vector3, Vector3, Color> col, int cotes = 9)
    {
        var plan = axe[^1] - axe[0]; plan.Y = 0; plan = plan.Normalized(); var c = new Vector3(-plan.Z, 0, plan.X); Vector3[] prec = null;
        for (int i = 0; i < axe.Count; i++)
        {
            var t = (axe[Math.Min(i + 1, axe.Count - 1)] - axe[Math.Max(i - 1, 0)]).Normalized(); var u = t.Cross(c).Normalized(); var ici = new Vector3[cotes];
            for (int k = 0; k < cotes; k++) { float a = k * Mathf.Tau / cotes + 0.2f, e = A(r, 0.86f, 1.12f); float ca = Mathf.Cos(a), sa = Mathf.Sin(a); ici[k] = axe[i] + (u * Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.75f) * ep[i].X + c * Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), 0.75f) * ep[i].Y) * e; }
            if (prec != null)
            {
                var m = (axe[i] + axe[i - 1]) * 0.5f;
                for (int k = 0; k < cotes; k++)
                {
                    int q = (k + 1) % cotes;
                    void T(Vector3 a, Vector3 b, Vector3 d) { var n = (d - a).Cross(b - a).Normalized(); var g = (a + b + d) / 3; if (n.Dot(g - m) < 0) n = -n; f.TriDehors(a, b, d, m, Nu(col(g, n), A(r, 0.92f, 1.08f))); }
                    if ((i + k) % 2 == 0) { T(prec[k], prec[q], ici[k]); T(prec[q], ici[q], ici[k]); } else { T(prec[k], prec[q], ici[q]); T(prec[k], ici[q], ici[k]); }
                }
            }
            prec = ici;
        }
    }

    protected void Plante(ModeleMerveille m, ModelePlante a, Vector3 p, float ech, float tour)
    {
        var t = new Transform3D(new Basis(Vector3.Up, tour) * Basis.FromScale(Vector3.One * ech), p); void F(Facettes de, Facettes vers) { if (de == null) return; int i0 = vers.C.Count; vers.Ajoute(de, t); for (int i = i0; i < vers.C.Count; i++) vers.C[i] = P.Flore(vers.C[i]); }
        F(a.Bois, m.Decor); F(a.Feuilles, m.Feuilles); if (a.Lueur != null) m.Lueur.Ajoute(a.Lueur, t);
    }

    /// <summary>Nappe d'eau plate au contour libre, en anneaux colorés du centre au bord.</summary>
    protected void Nappe(Eaux e, Vector2 c, Func<float, float> rayon, float alt, Func<float, Color> teinte, int tours = 28, int anneaux = 4)
    {
        Vector3 S(int i, int k) => V3(c + Rond(i * Mathf.Tau / tours, rayon(i * Mathf.Tau / tours) * k / anneaux), alt);
        for (int k = 0; k < anneaux; k++) for (int i = 0; i < tours; i++)
        {
            Vector3 a = S(i, k), b = S(i + 1, k), g = S(i, k + 1), d = S(i + 1, k + 1); Color c0 = teinte(k / (float)anneaux), c1 = teinte((k + 1f) / anneaux);
            Vector2 U(Vector3 p) => new(p.X + 1000, p.Z);
            e.Tri(a, g, d, U(a), U(g), U(d), c0, c1, c1); if (k > 0) e.Tri(a, d, b, U(a), U(d), U(b), c0, c1, c0);
        }
    }

    /// <summary>Ruisseau : ruban d'eau courante le long d'une ligne (y = altitude de la surface).</summary>
    protected void Ruban(Eaux e, IList<Vector3> pts, IList<float> large, Color col)
    {
        float s = 0; Vector3 pg = default, pd = default; float ps = 0, pl = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            var t = pts[Math.Min(i + 1, pts.Count - 1)] - pts[Math.Max(i - 1, 0)]; t.Y = 0; t = t.Normalized(); var n = new Vector3(-t.Z, 0, t.X); float l = large[i];
            Vector3 g = pts[i] - n * l * 0.5f, d = pts[i] + n * l * 0.5f; if (i > 0) s += pts[i].DistanceTo(pts[i - 1]);
            if (i > 0) { Vector2 a = new(-pl / 2, ps), b = new(pl / 2, ps), c = new(-l / 2, s), h = new(l / 2, s); e.Tri(pg, pd, g, a, b, c, col, col, col); e.Tri(pd, d, g, b, h, c, col, col, col); }
            pg = g; pd = d; ps = s; pl = l;
        }
    }

    /// <summary>Rideau d'eau : tombe d'une lèvre en s'écartant de la roche, en lés décalés qui se recouvrent.</summary>
    /// <param name="levre">Point de la lèvre, de 0 à 1 dans la largeur, et direction du vide.</param>
    protected void Rideau(Eaux e, Random r, Func<float, (Vector2 p, Vector2 vers)> levre, float large, float haut, float bas, float elan, int les, float vague = 0.35f)
    {
        int rangs = Mathf.Clamp(Mathf.RoundToInt((haut - bas) / 2.2f), 3, 12), cols = Mathf.Max(3, Mathf.RoundToInt(large / 1.3f));
        for (int q = 0; q < les; q++)
        {
            float recul = q * 0.45f, serre = q == 0 ? 0 : A(r, 0.05f, 0.3f), cote = A(r, -1, 1) * serre * 0.5f; var ond = new float[cols + 1]; for (int i = 0; i <= cols; i++) ond[i] = A(r, -vague, vague);
            Vector3 S(int i, int k, out Vector2 uv, out float bord)
            {
                float x = i / (float)cols, y = k / (float)rangs, xx = 0.5f + (x - 0.5f) * (1 - serre) + cote, chute = (haut - bas) * y;
                var (p, vers) = levre(xx); p += vers * (elan * Mathf.Sqrt(y) * (1 + 0.15f * ond[i]) + 0.15f + recul + ond[i] * y * 0.8f);
                uv = new Vector2(x * large + q * 7.3f, chute); bord = Lisse(0, 0.24f, Mathf.Min(x, 1 - x) + 0.02f);
                return V3(p, haut - chute + (k == 0 ? 0.12f : 0));
            }
            for (int k = 0; k < rangs; k++) for (int i = 0; i < cols; i++)
            {
                var a = S(i, k, out var ua, out float ba); var b = S(i + 1, k, out var ub, out float bb); var c = S(i, k + 1, out var uc, out float bc); var d = S(i + 1, k + 1, out var ud, out float bd);
                float f = q == 0 ? 1f : 0.7f; Color C(float x) => new(1, 1, 1, x * f);
                e.Tri(a, b, c, ua, ub, uc, C(ba), C(bb), C(bc)); e.Tri(b, d, c, ub, ud, uc, C(bb), C(bd), C(bc));
            }
        }
    }
}

/// <summary>Un banc de roche : l'altitude de son sommet, son recul par rapport au banc du dessous, sa couleur.</summary>
public record struct Banc(float Alt, float Recul, Color Teinte, bool Vire = false, float Rude = 0.35f);

/// <summary>
/// Paroi à strates le long d'une ligne. s court le long du pied, q s'enfonce dans la roche. Bancs horizontaux, vires, et une rampe
/// éventuelle taillée en écharpe. Donne à la fois le maillage, le terrain (en retrait) et l'altitude de marche.
/// </summary>
public abstract class Falaise
{
    public readonly Merveille M; public Banc[] Bancs; public int G; public float Debut, Fin; public bool Boucle;
    public float Pas = 3.1f;
    /// <summary>Plateau au-dessus et fond en dessous, en altitude.</summary>
    public Func<Vector2, float> Haut, Fond;
    /// <summary>Rampe : altitude et largeur selon s.</summary>
    public Func<float, float> RAlt = _ => 0, RLarge = _ => 0;
    /// <summary>Recul supplémentaire d'un banc (vires plus larges par endroits, surplomb creusé au pied).</summary>
    public Func<float, int, float, float> Module;
    public float Retrait = 5f;
    /// <summary>Largeur de sol refaite au-delà du bord.</summary>
    public float Bord = 12.5f;
    /// <summary>Piton : le bord referme le sommet au lieu de rejoindre le terrain.</summary>
    public bool Coiffe;
    public Func<Vector3, Vector3, Color> Vires;

    protected Falaise(Merveille m, int g) { M = m; G = g; }

    public abstract Vector2 Point(float s, float q);
    public abstract bool Projette(Vector2 l, out float s, out float q);

    /// <summary>Recul cumulé de chaque banc en s.</summary>
    public void Colonne(float s, Span<float> q)
    {
        float x = 0;
        for (int k = 0; k < Bancs.Length; k++)
        {
            float d = Bancs[k].Recul;
            if (Module != null) d = Module(s, k, d); else if (Bancs[k].Vire) d *= Vire(s, k);
            q[k] = x += d;
        }
    }
    public float Vire(float s, int k) => 0.30f + 1.5f * Bruit.Lisse(0.25f, 0.75f, Onde(s, 17f, k * 7.7f, G + 40) * 0.5f + 0.5f);
    /// <summary>Bruit le long de la ligne ; il se referme sur lui-même quand elle est ronde.</summary>
    protected virtual float Onde(float s, float e, float k, int g) => Bruit.Perlin(s / e, k, g);

    /// <summary>Recul de la paroi à une altitude (la première fois qu'on l'atteint).</summary>
    float A(ReadOnlySpan<float> q, float alt)
    {
        if (alt <= Bancs[0].Alt) return q[0];
        for (int k = 1; k < Bancs.Length; k++) if (Bancs[k].Alt > alt) return Mathf.Lerp(q[k - 1], q[k], Mathf.Clamp((alt - Bancs[k - 1].Alt) / (Bancs[k].Alt - Bancs[k - 1].Alt), 0, 1));
        return q[^1];
    }

    /// <summary>Altitude du dessus de la roche à un recul donné.</summary>
    public float Dessus(float s, float q, float haut, float fond)
    {
        if (q <= 0) return Mathf.Min(fond, haut);
        Span<float> c = stackalloc float[Bancs.Length]; Colonne(s, c); float w = RLarge(s);
        if (w > 0.05f) { float ar = Mathf.Min(RAlt(s), haut), qr = A(c, ar); if (q > qr) { if (q < qr + w) return Mathf.Max(ar, fond); q -= w; } else haut = Mathf.Max(ar, Mathf.Min(fond, haut)); }
        int k = Bancs.Length - 1; while (k >= 0 && c[k] > q) k--;
        if (k < 0) return Mathf.Min(fond, haut); if (k == Bancs.Length - 1) return haut;
        float alt = Mathf.Lerp(Bancs[k].Alt, Bancs[k + 1].Alt, Mathf.Clamp((q - c[k]) / Mathf.Max(c[k + 1] - c[k], 1e-3f), 0, 1));
        return Mathf.Max(Mathf.Min(alt, haut), Mathf.Min(fond, haut));
    }

    /// <summary>Altitude du terrain sous la paroi. Près des bouts d'une rampe, la plus basse des colonnes voisines : la grille est plus grosse que le raccord.</summary>
    public float Terrain(float s, float q, float haut, float fond)
    {
        float h = Dessus(s, q, haut, fond); if (q <= 0 || q > 40) return h;
        foreach (float e in new ReadOnlySpan<float>(Ecarts)) if (Mathf.Abs(RLarge(s + e) - RLarge(s)) > 0.05f) h = Mathf.Min(h, Dessus(s + e, q, haut, fond));
        return h;
    }
    static readonly float[] Ecarts = { -3.2f, -1.6f, 1.6f, 3.2f };

    public float Sommet(float s) { Span<float> c = stackalloc float[Bancs.Length]; Colonne(s, c); return A(c, Haut(Point(s, c[^1] * 0.8f))) + RLarge(s); }
    /// <summary>Milieu de la rampe.</summary>
    public Vector2 Rampe(float s, float part = 0.55f) { Span<float> c = stackalloc float[Bancs.Length]; Colonne(s, c); return Point(s, A(c, RAlt(s)) + RLarge(s) * part); }

    /// <summary>Teinte de la strate à une altitude.</summary>
    public Color Strate(float alt) { for (int k = 1; k < Bancs.Length; k++) if (Bancs[k].Alt >= alt) return Bancs[k].Teinte; return Bancs[^1].Teinte; }

    struct Col { public Vector3[] Bas, Mur, Sol; public Vector3 R0, R1, R2; public float W, H; }

    Col Taille(int i, float s, float ds)
    {
        int n = Bancs.Length; Span<float> c = stackalloc float[n]; Colonne(s, c); float w = RLarge(s); if (w < 0.05f) w = 0;
        float fente = (Bruit.Alea(i, 77, G) - 0.5f) * 0.9f;
        var a = new float[n]; var q = new float[n]; var ss = new float[n];
        for (int k = 0; k < n; k++)
        {
            float rude = Bancs[k].Rude; a[k] = Bancs[k].Alt + (k == 0 ? 0 : (Bruit.Alea(i, k, G + 3) - 0.5f) * 0.35f + 0.5f * Onde(s, 31f, 0.5f, G + 9));
            q[k] = c[k] + (k == 0 ? 0 : (Bruit.Alea(i, k, G + 1) - 0.5f) * 2 * rude + (rude > 0.2f ? fente : 0)); ss[k] = s + (Bruit.Alea(i, k, G + 2) - 0.5f) * ds * 0.45f;
        }
        Vector3 S(float s, float q, float alt) { var p = Point(s, q); return new Vector3(p.X, alt, p.Y); }
        // Mur au-dessus de la rampe (ou mur entier), coupé par le plateau.
        (Vector3[] mur, float bord) Mur(float w, float min, float max)
        {
            var m = new Vector3[n]; float qmin = 0, bord = q[^1] + w; bool fini = false; Vector3 fin = default;
            if (min > -1e8f) { qmin = q[0]; for (int k = 1; k < n; k++) if (a[k] > min) { qmin = Mathf.Lerp(q[k - 1], q[k], Mathf.Clamp((min - a[k - 1]) / Mathf.Max(a[k] - a[k - 1], 1e-3f), 0, 1)); break; } }
            float pa = 0, pq = 0, pt = 0;
            for (int k = 0; k < n; k++)
            {
                if (fini) { m[k] = fin; continue; }
                float ak = a[k], qk = q[k] + w; if (ak < min) { ak = min; qk = qmin + w; }
                float t = Mathf.Min(Haut(Point(ss[k], qk)), max);
                if (ak >= t)
                {
                    float u = k == 0 ? 1 : Mathf.Clamp((pt - pa) / Mathf.Max((ak - pa) - (t - pt), 1e-3f), 0, 1);
                    float qf = k == 0 ? qk : Mathf.Lerp(pq, qk, u), sf = k == 0 ? ss[k] : Mathf.Lerp(ss[k - 1], ss[k], u); fin = S(sf, qf, Mathf.Min(Haut(Point(sf, qf)), max)); bord = qf; m[k] = fin; fini = true; continue;
                }
                m[k] = S(ss[k], qk, ak); pa = ak; pq = qk; pt = t;
            }
            return (m, bord);
        }
        var r = new Col { W = w }; float hf = Fond(Point(s, 0)); r.H = Haut(Point(s, 3f)) - hf;
        if (w > 0)
        {
            float rim = Haut(Point(s, c[^1] * 0.8f)), ar = Mathf.Min(RAlt(s), rim);
            (r.Bas, float qb) = Mur(0, -1e9f, ar); (r.Mur, float b2) = Mur(w, ar, 1e9f);
            if (ar <= Bancs[0].Alt) qb = q[0];
            r.R0 = r.Bas[^1]; r.R2 = S(s, qb + w, ar); r.R2 = r.Mur[0]; r.R1 = S(s, qb + w * 0.5f, ar + (Bruit.Alea(i, 5, G) - 0.5f) * 0.12f); r.Sol = Apron(b2);
        }
        else { (r.Mur, float b) = Mur(0, -1e9f, 1e9f); r.Sol = Apron(b); }
        return r;

        Vector3[] Apron(float qb)
        {
            float haut = Bruit.Lisse(0.3f, 1.6f, r.H); var pas = new[] { 0f, 0.13f, 0.30f, 0.50f, 0.72f, 1f }; var o = new Vector3[pas.Length];
            for (int k = 0; k < o.Length; k++) { float qk = qb + pas[k] * Bord; var p = Point(s, qk); float t = Haut(p); o[k] = new Vector3(p.X, t + (k == 0 || Coiffe ? 0 : k == o.Length - 1 ? -0.5f - 0.8f * (Mathf.Abs(Haut(Point(s, qk + 1.3f)) - t) + Mathf.Abs(Haut(Point(s + 1.5f, qk)) - t)) : Mathf.Lerp(-0.4f, 0.09f, haut)), p.Y); }
            o[0] = r.Mur[^1]; return o;
        }
    }

    /// <summary>Maille la paroi, en « morceaux » répartis le long de la ligne.</summary>
    public void Batit(ModeleMerveille m, List<Facettes> durs, int morceaux)
    {
        int n = Mathf.Max(8, Mathf.RoundToInt((Fin - Debut) / Pas)); float ds = (Fin - Debut) / n; int nc = Boucle ? n : n + 1; var col = new Col[nc];
        for (int i = 0; i < nc; i++) col[i] = Taille(i, Debut + i * ds, ds);
        // Sens des facettes : vers le vide.
        var p0 = Point(Debut + ds, 0); var ps = Point(Debut + 2 * ds, 0) - p0; var pq = Point(Debut + ds, 1) - p0; bool inverse = ps.X * pq.Y - ps.Y * pq.X < 0;
        var parts = new Facettes[morceaux]; for (int i = 0; i < morceaux; i++) parts[i] = new Facettes();
        for (int i = 0; i < n; i++)
        {
            var a = col[i]; var b = col[(i + 1) % nc]; var f = parts[i * morceaux / n]; int ii = i;
            if (a.H < 0.05f && b.H < 0.05f) continue;
            if (a.H > 4f && b.H > 4f)
            {
                m.Enfouis.Add((a.W > 0 ? a.Bas : a.Mur)[0]); if (!Coiffe) m.Enfouis.Add(a.Sol[^1]); for (int k = 0; k < (Coiffe ? 1 : 4); k++) m.Visibles.Add((a.Sol[k] + b.Sol[k]) * 0.5f);
                foreach (var (x, y) in new[] { (a.Bas, b.Bas), (a.Mur, b.Mur) }) if (x != null && y != null) for (int k = 4; k < x.Length; k++) if (x[k] != x[k - 1]) m.Visibles.Add((x[k] + x[k - 1] + y[k] + y[k - 1]) * 0.25f);
            }
            void T(Vector3 x, Vector3 y, Vector3 z, Color c)
            {
                if (inverse) (y, z) = (z, y); var nr = (z - x).Cross(y - x); if (nr.LengthSquared() < 1e-7f) return; f.Tri(x, y, z, c);
            }
            void Quad(Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, int k, Func<Vector3, Vector3, Color> teinte)
            {
                Color K(Vector3 x, Vector3 y, Vector3 z, int o) { var nr = (z - x).Cross(y - x).Normalized(); if (inverse) nr = -nr; return Facettes.Nuance(teinte((x + y + z) / 3, nr), 0.90f + 0.19f * Bruit.Alea(ii * 2 + o, k, G + 6)); }
                if (Bruit.Alea(ii, k, G + 4) < 0.5f) { T(a0, b0, a1, K(a0, b0, a1, 0)); T(b0, b1, a1, K(b0, b1, a1, 1)); } else { T(a0, b0, b1, K(a0, b0, b1, 0)); T(a0, b1, a1, K(a0, b1, a1, 1)); }
            }
            void Mur(Vector3[] x, Vector3[] y, int g) { for (int k = 1; k < x.Length; k++) { var c = Bancs[k].Teinte; bool vire = Bancs[k].Vire; Quad(x[k - 1], y[k - 1], x[k], y[k], k + g, (p, nr) => nr.Y > 0.72f ? Vires(p, nr) : nr.Y > 0.45f ? c.Lerp(Vires(p, nr), 0.45f) : c); } }
            bool rampe = a.W > 0 || b.W > 0;
            if (rampe)
            {
                if (a.W <= 0) a = Fend(a, b); if (b.W <= 0) b = Fend(b, a);
                Mur(a.Bas, b.Bas, 0); Mur(a.Mur, b.Mur, 40);
                Quad(a.R0, b.R0, a.R1, b.R1, 90, Vires); Quad(a.R1, b.R1, a.R2, b.R2, 91, Vires);
            }
            else Mur(a.Mur, b.Mur, 0);
            for (int k = 1; !Coiffe && k < a.Sol.Length; k++)
            {
                Vector3 a0 = a.Sol[k - 1], b0 = b.Sol[k - 1], a1 = a.Sol[k], b1 = b.Sol[k]; float nu = 0.93f + 0.14f * Bruit.Alea(i, k, G + 8), nv = 0.93f + 0.14f * Bruit.Alea(i, k, G + 11);
                void S(Vector3 x, Vector3 y, Vector3 z, float u)
                {
                    if (inverse) (y, z) = (z, y); var nr = (z - x).Cross(y - x); if (nr.LengthSquared() < 1e-7f) return; nr = nr.Normalized(); if (nr.Y < 0) nr = -nr;
                    Color K(Vector3 p) => M.CouleurSol(new Vector2(p.X, p.Z), p.Y, nr, u); f.Tri(x, y, z, K(x), K(y), K(z));
                }
                if (Bruit.Alea(i, k, G + 12) < 0.5f) { S(a0, b0, a1, nu); S(b0, b1, a1, nv); } else { S(a0, b0, b1, nu); S(a0, b1, a1, nv); }
            }
        }
        if (Coiffe) Sommet(parts[0], col);
        durs.AddRange(parts);
    }

    /// <summary>Dessus d'un piton : les points du bord et un semis intérieur, triangulés d'un seul tenant.</summary>
    void Sommet(Facettes f, Col[] col)
    {
        var bord = new List<Vector2>(); var y = new List<float>(); foreach (var c in col) { var p = c.Sol[0]; var l = new Vector2(p.X, p.Z); if (bord.Count > 0 && bord[^1].DistanceTo(l) < 0.05f) continue; bord.Add(l); y.Add(p.Y); }
        var pts = new List<Vector2>(bord); var poly = bord.ToArray(); Vector2 min = bord[0], max = bord[0]; foreach (var p in bord) { min = min.Min(p); max = max.Max(p); }
        const float pas = 2.7f; int nx = Mathf.CeilToInt((max.X - min.X) / pas), ny = Mathf.CeilToInt((max.Y - min.Y) / pas);
        for (int i = 0; i <= nx; i++) for (int j = 0; j <= ny; j++)
        {
            var p = min + new Vector2(i + (j % 2) * 0.5f + (Bruit.Alea(i, j, G + 21) - 0.5f) * 0.6f, j + (Bruit.Alea(i, j, G + 22) - 0.5f) * 0.6f) * pas; if (!Geometry2D.IsPointInPolygon(p, poly)) continue;
            bool loin = true; for (int k = 0; k < bord.Count && loin; k++) if (Geometry2D.GetClosestPointToSegment(p, bord[k], bord[(k + 1) % bord.Count]).DistanceSquaredTo(p) < 1.3f) loin = false; if (loin) { pts.Add(p); y.Add(Haut(p)); }
        }
        var t = Geometry2D.TriangulateDelaunay(pts.ToArray());
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector2 a = pts[t[i]], b = pts[t[i + 1]], c = pts[t[i + 2]]; var g = (a + b + c) / 3; if (!Geometry2D.IsPointInPolygon(g, poly)) continue;
            Vector3 A3(int k) => new(pts[t[k]].X, y[t[k]], pts[t[k]].Y); Vector3 p = A3(i), q = A3(i + 1), r = A3(i + 2); var n = (r - p).Cross(q - p); if (n.Y < 0) { (q, r) = (r, q); n = -n; } if (n.LengthSquared() < 1e-6f) continue;
            f.Tri(p, q, r, Facettes.Nuance(Vires((p + q + r) / 3, n.Normalized()), 0.92f + 0.15f * Bruit.Alea(i, 3, G + 23)));
        }
    }

    /// <summary>Colonne sans rampe à côté d'une colonne qui en a une : la coupe au même niveau, largeur nulle.</summary>
    Col Fend(Col c, Col voisine)
    {
        float ar = voisine.R1.Y; int n = c.Mur.Length; var bas = new Vector3[n]; var mur = new Vector3[n]; var joint = c.Mur[0]; bool passe = false;
        for (int k = 1; k < n && !passe; k++) if (c.Mur[k].Y >= ar) { joint = c.Mur[k - 1].Lerp(c.Mur[k], Mathf.Clamp((ar - c.Mur[k - 1].Y) / Mathf.Max(c.Mur[k].Y - c.Mur[k - 1].Y, 1e-3f), 0, 1)); passe = true; }
        if (!passe && c.Mur[^1].Y < ar) joint = c.Mur[^1];
        passe = false;
        for (int k = 0; k < n; k++) { if (c.Mur[k].Y >= joint.Y) passe = true; bas[k] = passe ? joint : c.Mur[k]; mur[k] = passe ? c.Mur[k] : joint; }
        if (joint == c.Mur[^1]) for (int k = 0; k < n; k++) { bas[k] = c.Mur[k]; mur[k] = joint; }
        c.Bas = bas; c.Mur = mur; c.R0 = c.R1 = c.R2 = joint; return c;
    }
}

/// <summary>Paroi autour d'un centre : pied à la distance Pied(angle), roche au-dehors (cratère) ou au-dedans (piton).</summary>
public class FalaiseRonde : Falaise
{
    public Vector2 C; public Func<float, float> Pied; public bool Dedans; readonly float _r;
    public FalaiseRonde(Merveille m, int g, Vector2 c, float r, Func<float, float> pied, bool dedans) : base(m, g) { C = c; _r = r; Pied = pied; Dedans = dedans; Debut = 0; Fin = Mathf.Tau * r; Boucle = true; }
    protected override float Onde(float s, float e, float k, int g) { float a = s / _r; return Bruit.Perlin(new Vector3(Mathf.Cos(a) * _r / e, Mathf.Sin(a) * _r / e, k), g); }
    public float Angle(float s) => s / _r;
    public float S(float angle) => Mathf.PosMod(angle, Mathf.Tau) * _r;
    public override Vector2 Point(float s, float q) { float a = s / _r, r = Mathf.Max(Pied(a) + (Dedans ? -q : q), 0); return C + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
    public override bool Projette(Vector2 l, out float s, out float q)
    {
        var v = l - C; float a = Mathf.PosMod(Mathf.Atan2(v.Y, v.X), Mathf.Tau); s = a * _r; q = (v.Length() - Pied(a)) * (Dedans ? -1 : 1); return true;
    }
}

/// <summary>Un des deux flancs d'une gorge : la ligne est l'axe de la gorge, le pied à Demi(u) de cet axe.</summary>
public class FalaiseAxe : Falaise
{
    public Func<float, float> Axe, Demi; public readonly int Cote;
    public FalaiseAxe(Merveille m, int g, Func<float, float> axe, Func<float, float> demi, int cote, float debut, float fin) : base(m, g) { Axe = axe; Demi = demi; Cote = cote; Debut = debut; Fin = fin; }
    Vector2 Normale(float u) { float p = (Axe(u + 1) - Axe(u - 1)) * 0.5f; return new Vector2(-p, 1).Normalized() * Cote; }
    public override Vector2 Point(float s, float q) => new Vector2(s, Axe(s)) + Normale(s) * (Demi(s) + q);
    /// <summary>Position le long de l'axe et écart signé.</summary>
    public static void Pres(Func<float, float> axe, Vector2 l, out float u, out float ecart)
    {
        u = l.X; float mieux = 1e9f, u0 = l.X;
        for (int i = -14; i <= 14; i++) { float x = u0 + i * 5f, d = new Vector2(x - l.X, axe(x) - l.Y).LengthSquared(); if (d < mieux) { mieux = d; u = x; } }
        // Quelques pas de Newton sur la perpendiculaire.
        for (int i = 0; i < 3; i++) { float p = (axe(u + 1) - axe(u - 1)) * 0.5f; u += ((l.X - u) + (l.Y - axe(u)) * p) / (1 + p * p) * 0.8f; }
        ecart = new Vector2(u - l.X, axe(u) - l.Y).Length() * (l.Y >= axe(u) ? 1 : -1);
    }
    public override bool Projette(Vector2 l, out float s, out float q)
    {
        Pres(Axe, l, out s, out float e); q = e * Cote - Demi(s); return e * Cote >= 0 && s > Debut && s < Fin;
    }
}

/// <summary>Les merveilles d'une planète : choix des sites, puis tous les raccords avec le terrain.</summary>
public class Merveilles
{
    public readonly List<Merveille> Toutes = new();
    readonly Planete _p; ILookup<Region, Vector3> _semis;

    static readonly Dictionary<GenreMerveille, Zone[]> Pays = new()
    {
        [GenreMerveille.Canyon] = new[] { Zone.Desert, Zone.Savane },
        [GenreMerveille.Cascade] = new[] { Zone.Jungle, Zone.Bosquet, Zone.Prairie, Zone.Neige },
        [GenreMerveille.Geysers] = new[] { Zone.Prairie, Zone.Neige, Zone.Savane, Zone.Champignons },
        [GenreMerveille.Caldeira] = new[] { Zone.Savane, Zone.Neige, Zone.Prairie, Zone.Champignons },
        [GenreMerveille.Pitons] = new[] { Zone.Jungle, Zone.Bosquet, Zone.Champignons },
        [GenreMerveille.Gouffre] = new[] { Zone.Jungle, Zone.Bosquet, Zone.Champignons, Zone.Prairie },
        [GenreMerveille.Arches] = new[] { Zone.Desert, Zone.Savane },
    };

    static Merveille Cree(GenreMerveille g, Planete p, Vector3 d, float tour, int graine, Zone z) => g switch
    {
        GenreMerveille.Canyon => new Canyon(p, d, tour, graine, z), GenreMerveille.Cascade => new Cascade(p, d, tour, graine, z), GenreMerveille.Geysers => new Geysers(p, d, tour, graine, z),
        GenreMerveille.Caldeira => new Caldeira(p, d, tour, graine, z), GenreMerveille.Pitons => new Pitons(p, d, tour, graine, z), GenreMerveille.Gouffre => new Gouffre(p, d, tour, graine, z), _ => new Arches(p, d, tour, graine, z),
    };
    static float RayonDe(GenreMerveille g, Planete p) => g switch
    {
        GenreMerveille.Canyon => Canyon.Portee(p), GenreMerveille.Cascade => Cascade.Portee, GenreMerveille.Geysers => Geysers.Portee, GenreMerveille.Caldeira => Caldeira.Portee,
        GenreMerveille.Pitons => Pitons.Portee, GenreMerveille.Gouffre => Gouffre.Portee, _ => Arches.Portee,
    };

    public Merveilles(Planete p)
    {
        _p = p; var r = new Random(p.Param.Graine * 11 + 17); int voulu = p.Rayon < 850 ? 5 : p.Rayon < 1200 ? 8 : 12;
        // Une de chaque d'abord, les plus vastes en premier : elles ont le moins de places possibles. Puis des reprises, au hasard.
        var file = Enum.GetValues<GenreMerveille>().OrderBy(g => g == GenreMerveille.Canyon ? -1 : r.NextDouble() - RayonDe(g, p) * 0.004f).ToList(); file.AddRange(Enum.GetValues<GenreMerveille>().OrderBy(_ => r.NextDouble()));
        foreach (var g in file) if (Toutes.Count < voulu) Place(g, r);
        // Petite planète déjà prise par ses montagnes : on retente, les moins vastes d'abord.
        if (p.Param.Eau <= 0.9f) for (int k = 0; k < 3 && Toutes.Count < 3; k++) foreach (var g in file.Distinct().OrderBy(g => RayonDe(g, p)).ToList()) if (Toutes.Count < 3 && Toutes.All(m => m.Genre != g)) Place(g, r, 18f + 6f * k);
        // Terres étroites entre deux mers : le hasard rate les rares places. On les cherche alors partout, les moins vastes d'abord.
        int moins = p.Param.Eau > 0.9f ? 1 : 3;
        foreach (var g in file.Distinct().OrderBy(g => RayonDe(g, p)).ToList()) if (Toutes.Count < moins && Toutes.All(m => m.Genre != g)) Place(g, r, 30f, true);
    }

    /// <summary>Directions (plan local) par où une merveille débouche de plain-pied.</summary>
    static float[] Sorties(GenreMerveille g) => g switch { GenreMerveille.Canyon => new[] { 0f, Mathf.Pi }, GenreMerveille.Caldeira => new[] { 0f }, GenreMerveille.Cascade => new[] { Mathf.Pi / 2 }, _ => Array.Empty<float>() };

    void Place(GenreMerveille g, Random r, float limite = 14f, bool partout = false)
    {
        float rayon = RayonDe(g, _p); Vector3 mieux = default; float note = limite; Zone zone = default; int graine = r.Next(); float tour = 0;
        Span<float> w = stackalloc float[Biomes.Nb];
        // Partout : un semis régulier de la planète, chaque point pour la région qui le tient.
        if (partout) _semis ??= Enumerable.Range(0, 4000).Select(i => Planete.Fibonacci(i, 4000)).Where(d => _p.Mer(d) <= 0.02f).ToLookup(d => { Span<float> x = stackalloc float[Biomes.Nb]; return _p.Regions[_p.Poids(d, x, out _)]; });
        foreach (var q in _p.Regions.Where(q => Pays[g].Contains(q.Zone)).OrderBy(q => Array.IndexOf(Pays[g], q.Zone) * 0.35 + r.NextDouble()).Take(partout ? 99 : 14))
        {
            var b = Planete.Base(q.Dir); var ici = partout ? _semis[q].ToArray() : null;
            for (int e = 0; e < (partout ? ici.Length : g == GenreMerveille.Canyon ? 40 : 18); e++)
            {
                float cap = (float)r.NextDouble() * Mathf.Tau;
                float a = (float)r.NextDouble() * Mathf.Tau, l = 110f * Mathf.Sqrt((float)r.NextDouble()) / _p.Rayon; var d = (q.Dir + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
                if (partout) d = ici[e];
                if (d.DistanceTo(_p.Depart) * _p.Rayon < rayon + 95f || _p.Mer(d) > 0.02f) continue;
                if (Toutes.Any(o => o.Dir.DistanceTo(d) * _p.Rayon < o.Rayon + rayon + 25f) || _p.Massifs.Any(o => o.Plan.Dir.DistanceTo(d) * _p.Rayon < rayon + o.A * 1.2f + 20f)) continue;
                var c = Planete.Base(d) * new Basis(Vector3.Up, cap); float n = 0, mer = 0;
                // Le cœur reste à sec ; le pourtour peut toucher une côte, au prix d'un moins bon rang.
                for (int k = 0; k < 12; k++) mer += _p.Mer((d + (c.X * Mathf.Cos(k * 0.5236f) + c.Z * Mathf.Sin(k * 0.5236f)) * rayon * (k % 2 == 0 ? 0.72f : 0.4f) / _p.Rayon).Normalized());
                if (mer > 0.05f) continue;
                // Ni lave, ni bassin acide, ni contrée spéciale sous la merveille.
                float feu = 99f; for (int k = 0; k < 48; k++) feu = Mathf.Min(feu, _p.Danger((d + (c.X * Mathf.Cos(k * 2.4f) + c.Z * Mathf.Sin(k * 2.4f)) * (rayon + 6f) * Mathf.Sqrt(k / 47f) / _p.Rayon).Normalized())); if (feu < 24f) continue; float etrange = 0;
                for (int k = 0; k < 8; k++) { _p.Poids((d + (c.X * Mathf.Cos(k * 0.7854f) + c.Z * Mathf.Sin(k * 0.7854f)) * rayon * 0.85f / _p.Rayon).Normalized(), w, out _); for (int z = 0; z < Biomes.Nb; z++) if (Biomes.Special((Zone)z)) etrange += w[z]; }
                if (etrange > 0.8f) continue;
                // Le pourtour doit être bas et régulier, surtout sur l'axe où débouchent gorges et ruisseaux.
                for (int k = 0; k < 16; k++)
                {
                    float x = k * Mathf.Tau / 16; float h = _p.Brute((d + (c.X * Mathf.Cos(x) + c.Z * Mathf.Sin(x)) * rayon * (k % 2 == 0 ? 0.97f : 0.8f) / _p.Rayon).Normalized());
                    n += (h < 0.9f ? Mathf.Min(2.2f * (0.9f - h) + 0.8f, 2.6f) : Mathf.Max(0, h - 7f) * 0.55f) * (k % 4 == 0 ? 1.6f : 1f) * 0.7f;
                }
                // Une colline devant une gorge, une brèche ou un déversoir les boucherait.
                foreach (float x in Sorties(g)) for (int k = -1; k <= 1; k++) { var v = c.X * Mathf.Cos(x + k * 0.1f) + c.Z * Mathf.Sin(x + k * 0.1f); foreach (float t in new[] { 0.8f, 0.92f, 1.04f }) { float h = _p.Brute((d + v * rayon * t / _p.Rayon).Normalized()); n += 3f * Mathf.Max(0, h - 6.5f) + Mathf.Clamp(0.4f - h, 0, 1.6f); } }   // ni la mer devant la bouche
                _p.Poids(d, w, out _); n += (1 - w[(int)q.Zone]) * 8f;
                if (n < note) { note = n; mieux = d; zone = q.Zone; tour = cap; }
                if (n < 1.5f) break;
            }
            if (note < 3f) break;
        }
        if (note >= limite) return;
        Toutes.Add(Cree(g, _p, mieux, tour, graine, zone));
    }

    /// <summary>Inscrit les merveilles parmi les lieux à découvrir, à la suite des autres.</summary>
    public void Inscrit()
    {
        foreach (var m in Toutes)
        {
            var rn = new Random(m.Graine); int reg = 0; for (int i = 1; i < _p.Regions.Count; i++) if (_p.Regions[i].Dir.Dot(m.Dir) > _p.Regions[reg].Dir.Dot(m.Dir)) reg = i;
            m.Lieu = new Lieu { Id = _p.Lieux.Count, Graine = m.Graine, Merveille = m, Dir = m.Dir, Altitude = 0, Emprise = m.Rayon, Region = reg, Nom = Nom(m.Genre, rn), Recit = Recit(m.Genre, rn) };
            _p.Lieux.Add(m.Lieu);
        }
    }

    // ---------- Raccords ----------

    /// <summary>La merveille dont une direction dépend, s'il y en a une.</summary>
    public Merveille En(Vector3 d, out Vector2 l)
    {
        foreach (var m in Toutes) if (d.Dot(m.Dir) > m.CosRayon) { l = m.Local(d); return m; }
        l = default; return null;
    }
    /// <summary>Un cercle touche-t-il le pays d'une merveille ?</summary>
    public bool Pres(Vector3 d, float marge) { foreach (var m in Toutes) if (d.DistanceTo(m.Dir) * _p.Rayon < m.Rayon + marge) return true; return false; }

    public float Relief(Vector3 d, float h0)
    {
        if (En(d, out var l) is not { } m) return h0;
        float h = m.Relief(l, h0), e = l.Length(); return e > m.Rayon - 16f ? Mathf.Lerp(h, h0, Bruit.Lisse(m.Rayon - 16f, m.Rayon, e)) : h;
    }
    public float Marche(Vector3 d, float terrain) => En(d, out var l) is { } m ? Mathf.Max(terrain, m.Marche(l, terrain)) : terrain;
    bool Couvert(Merveille m, Vector3 d, Vector2 l) { float h = _p.Altitude(d); return m.Marche(l, h) - h > 0.6f; }
    public bool Libre(Vector3 p, float r)
    {
        if (En(p.Normalized(), out var l) is not { } m) return true; if (!m.Libre(l, r)) return false;
        // Là où la roche recouvre encore le terrain, rien ne se sème : ce serait dessous.
        if (Couvert(m, p.Normalized(), l)) return false; if (r < 3.5f) return true;
        // Une mesa ou un pic posé sur un flanc laisserait un creux sous son bord aval, où une bête se coince.
        float ici = _p.Altitude(p.Normalized()); for (int i = 0; i < 10; i++) if (Mathf.Abs(_p.Altitude(m.Direction(l + Merveille.Rond(i * 0.628f, r * 1.2f))) - ici) > 0.7f + 0.05f * r) return false; return true;
    }
    public bool Herbe(Vector3 d, float h) => En(d, out var l) is not { } m || m.Libre(l, 0.4f) && m.Marche(l, h) - h < 0.6f || m.Herbe(l, h);
    /// <summary>L'air s'éclaircit à l'approche.</summary>
    public float Brume(Vector3 d, float densite)
    {
        foreach (var m in Toutes) { float e = d.DistanceTo(m.Dir) * _p.Rayon; if (e < m.Rayon + 60f) return Mathf.Lerp(densite, Mathf.Min(densite, m.Brume), Bruit.Lisse(m.Rayon + 60f, m.Rayon * 0.85f, e)); }
        return densite;
    }
    /// <summary>Altitude vue par le climat du sol (neige, herbe, arbres) : un plateau soulevé garde le visage de son pays.</summary>
    public float Vue(Vector3 d, float alt) => alt > 7f && En(d, out var l) is { } m ? Mathf.Lerp(7f + (alt - 7f) * 0.12f, alt, Bruit.Lisse(m.Rayon * 0.9f, m.Rayon, l.Length())) : alt;
    public Color Teinte(Vector3 d, float alt, float plat, Color c) => En(d, out var l) is { } m ? m.Teinte(l, alt, plat, c) : c;
    public Color Eau(Vector3 d, Color c) => En(d, out var l) is { } m ? m.Eau(l) ?? c : c;
    /// <summary>Un nid peut s'y poser : hors des parois, sur du plat.</summary>
    public static bool Nid(Merveille m, Vector3 d)
    {
        var l = m.Local(d); if (l.Length() > m.Rayon + 4) return true; if (!m.Libre(l, 7f)) return false;
        float h = m.P.Hauteur(d); for (int k = 0; k < 6; k++) if (Mathf.Abs(m.P.Hauteur(m.Direction(l + new Vector2(Mathf.Cos(k * 1.047f), Mathf.Sin(k * 1.047f)) * 8f)) - h) > 2.6f) return false; return true;
    }

    // ---------- Noms et récits ----------

    static string Tire(Random r, params string[] t) => t[r.Next(t.Length)];
    public static string Nom(GenreMerveille g, Random r) => g switch
    {
        GenreMerveille.Canyon => Tire(r, "La Grande Entaille", "Les Gorges du Couchant", "La Faille aux Cent Couleurs", "Le Lit du Géant", "La Blessure rouge", "Les Murs du Temps"),
        GenreMerveille.Cascade => Tire(r, "Les Trois Sauts", "Le Voile gris", "La Grande Chute", "Le Tonnerre blanc", "Les Eaux tombées", "Le Rideau"),
        GenreMerveille.Geysers => Tire(r, "Les Souffleurs", "La Plaine qui bout", "Les Marches fumantes", "Les Chaudrons", "L’Haleine du sol", "Les Vasques brûlantes"),
        GenreMerveille.Caldeira => Tire(r, "La Couronne éteinte", "Le Lac du Feu mort", "L’Œil du volcan", "Le Cirque noir", "La Marmite vide", "L’Anneau de cendre"),
        GenreMerveille.Pitons => Tire(r, "La Forêt de pierre", "Les Colonnes du brouillard", "Les Géants debout", "Les Mille Aiguilles", "Les Piliers du ciel", "Le Peuple dressé"),
        GenreMerveille.Gouffre => Tire(r, "Le Gouffre bleu", "La Bouche du monde vert", "Le Puits aux racines", "L’Abîme tranquille", "La Chute des arbres", "L’Œil d’eau"),
        _ => Tire(r, "Les Ponts du vent", "Les Côtes de la terre", "Les Portes rouges", "La Colline percée", "Les Anses", "Le Troupeau de pierre"),
    };
    public static string Recit(GenreMerveille g, Random r) => g switch
    {
        GenreMerveille.Canyon => Tire(r, "Chaque bande de roche est un monde qui a fini. Vous marchez sur le dernier.", "L’eau a mis un million d’années à ouvrir cette plaie. Elle n’a pas terminé.", "D’en haut, la rivière est un fil. D’en bas, c’est le ciel."),
        GenreMerveille.Cascade => Tire(r, "Le bruit couvre tout, même ce qui approche. Derrière l’eau, la roche est creuse.", "L’eau tombe trois fois. À la dernière, elle cache quelque chose : un passage, à sec.", "Les bêtes viennent boire ici le dos à la falaise. Elles n’entendraient rien venir."),
        GenreMerveille.Geysers => Tire(r, "Le sol retient son souffle, longtemps. Puis il crache.", "Les couleurs sont vivantes : des tapis d’êtres minuscules, qui aiment ce qui brûle.", "Des sabots sont pris dans la croûte blanche. Ils pointent tous vers la sortie."),
        GenreMerveille.Caldeira => Tire(r, "Une montagne se tenait là. Elle s’est avalée elle-même.", "Le lac a la forme exacte de ce qui manque.", "L’îlot, au centre, fume encore un peu. Il n’a pas renoncé."),
        GenreMerveille.Pitons => Tire(r, "La plaine était à cette hauteur, autrefois. Il n’en reste que les piliers.", "Le brouillard efface leurs pieds. On croirait qu’ils pendent du ciel.", "Des arbres poussent au sommet, que rien n’a jamais broutés."),
        GenreMerveille.Gouffre => Tire(r, "La terre a cédé d’un coup. Les arbres, tout autour, se penchent encore pour voir.", "L’eau du fond est immobile, et beaucoup plus profonde que le trou.", "Les racines descendent boire. Elles ont mis cent ans à toucher l’eau."),
        _ => Tire(r, "Le vent a gardé les os de la colline et emporté le reste.", "Un jour, l’arche tombera. Ce sera un grand bruit, et personne pour l’entendre.", "On passe dessous sans parler. Même les troupeaux ralentissent."),
    };
}

public static partial class Modeles
{
    /// <summary>Arbre mort, debout, quelques branches cassées.</summary>
    public static ModelePlante ArbreMort(int graine, float h, Color ecorce)
    {
        var r = new Random(graine); var m = new ModelePlante(); float a = r.R(0, 6.28f); var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * h * 0.06f;
        m.Bois.Tube(new List<Vector3> { Vector3.Down * 0.5f, Vector3.Up * 0.3f, v + Vector3.Up * h * 0.4f, v * 0.4f + Vector3.Up * h * 0.75f, v * 1.8f + Vector3.Up * h }, new List<float> { h * 0.05f, h * 0.034f, h * 0.024f, h * 0.014f, 0.01f }, 6, ecorce, r);
        for (int i = 0; i < 7; i++)
        {
            float y = r.R(0.38f, 0.9f), b = i * 2.4f + a, lg = h * r.R(0.12f, 0.30f) * (1.25f - y); var p = v * (1 - Mathf.Abs(y - 0.45f)) + Vector3.Up * h * y; var d = new Vector3(Mathf.Cos(b), r.R(0.2f, 0.7f), Mathf.Sin(b));
            m.Bois.Tube(new List<Vector3> { p, p + d * lg * 0.55f, p + d * lg + Vector3.Up * lg * r.R(-0.3f, 0.5f) }, new List<float> { h * 0.013f, h * 0.008f, 0.008f }, 4, ecorce, r);
        }
        return m;
    }

    /// <summary>Petit arbre tordu des sommets battus par le vent : un fût coudé, trois ou quatre étages de feuillage. Léger, posé par dizaines.</summary>
    public static ModelePlante ArbreAccroche(int graine, float h, Color ecorce, Color feuille)
    {
        var r = new Random(graine); var m = new ModelePlante(); float a = r.R(0, 6.28f); var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        var l = new List<Vector3> { Vector3.Down * 0.4f, v * h * 0.05f + Vector3.Up * h * 0.25f, v * h * 0.17f + Vector3.Up * h * 0.52f, v * h * 0.12f + Vector3.Up * h * 0.85f };
        m.Bois.Tube(l, new List<float> { h * 0.045f, h * 0.034f, h * 0.024f, 0.02f }, 5, ecorce, r);
        for (int i = 0; i < 4; i++)
        {
            float b = a + i * 2.3f + r.R(-0.4f, 0.4f), y = h * (0.50f + 0.14f * i), e = h * (i == 3 ? 0.02f : 0.24f - 0.03f * i); var tronc = l[2].Lerp(l[3], Mathf.Clamp((y / h - 0.52f) / 0.33f, 0, 1)); var c = tronc + new Vector3(Mathf.Cos(b) * e, h * 0.05f, Mathf.Sin(b) * e);
            if (i < 3) m.Bois.Tube(new List<Vector3> { tronc - Vector3.Up * h * 0.08f, c }, new List<float> { h * 0.016f, 0.015f }, 4, ecorce, r);
            float s = h * r.R(0.17f, 0.22f) * (1 - 0.08f * i); Masse(m.Feuilles, r, c, new Vector3(1.3f, 0.5f, 1.3f) * s, Facettes.Nuance(feuille, r.R(0.84f, 1.12f)));
        }
        return m;
    }
}
