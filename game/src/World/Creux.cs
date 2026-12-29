using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Salle d'une montagne creuse, dans le plan du massif : rayon, sol (altitude) et hauteur sous voûte.</summary>
public class Salle
{
    public Vector2 P; public float R, F, H;
    /// <summary>La grande salle du massif ; la salle du fond, à l'écart des entrées.</summary>
    public bool Majeure, Fond;
    public readonly List<(Vector2 p, float r)> Colonnes = new();
}

/// <summary>Galerie : une ligne sinueuse, avec demi-largeur, sol, hauteur et profondeur depuis le jour en chaque point.</summary>
public class Galerie
{
    public readonly List<Vector2> P = new(); public readonly List<float> L = new(), F = new(), H = new(), S = new();
    /// <summary>Salles reliées ; -1 : le dehors.</summary>
    public int De, Vers;
    /// <summary>Assez vaste pour les très grandes bêtes.</summary>
    public bool Large;
    public Vector2 Milieu; public float Portee;

    public void Ferme()
    {
        Milieu = Vector2.Zero; foreach (var p in P) Milieu += p; Milieu /= P.Count;
        Portee = P.Max(p => p.DistanceTo(Milieu)) + L.Max();
    }
}

/// <summary>Bouche du massif : on y entre à pied. U : direction qui s'enfonce dans la roche.</summary>
public class Entree
{
    public Vector2 P, U; public Vector3 Dir; public float Alt; public bool Principale; public Galerie G;
    /// <summary>Nombre de points de la galerie encore à fleur de pente : là, le sol est découpé et la roche refaite.</summary>
    public int Fleur;

    /// <summary>Distance signée (m) au bord du sol découpé, négative dedans.</summary>
    public float Ecart(Vector2 q)
    {
        float mieux = 1e9f; var a = P - U * 1.5f;
        for (int i = 0; i <= Fleur; i++)
        {
            var b = G.P[i]; var v = b - a; float t = v.LengthSquared() < 1e-4f ? 0 : Mathf.Clamp((q - a).Dot(v) / v.LengthSquared(), 0, 1);
            mieux = Mathf.Min(mieux, q.DistanceTo(a + v * t) - G.L[i]); a = b;
        }
        return mieux - 4.2f;
    }
}

/// <summary>Coupe du réseau en un point du plan : distance à la paroi (positive dedans), sol, hauteur sous voûte, demi-largeur, profondeur.</summary>
public struct Coupe { public float W, F, H, R, S; public float Voute => F + H; }

/// <summary>
/// Une montagne creuse : son relief, ses salles et ses galeries. Le réseau tient dans un plan : au plus un sol dehors et un
/// sol dedans. Le relief, les collisions, l'affichage et le jeu lisent les mêmes formules.
/// </summary>
public class Massif
{
    public Plan Plan; public float A, B, H, Tour, Plaine; public int Graine; public int Region;
    public readonly List<Salle> Salles = new(); public readonly List<Galerie> Galeries = new(); public readonly List<Entree> Entrees = new();
    public float Portee => A * 1.55f;
    public Salle Grande => Salles[0];
    /// <summary>L'atelier, au bout de la grande salle : son centre, et la direction d'où on y vient.</summary>
    public Vector2 Atelier, AtelierU; public bool AUnAtelier;
    /// <summary>Le lac noir de la grande salle ; rayon nul : pas de lac.</summary>
    public Vector2 Lac; public float LacR;
    /// <summary>Tanières des bêtes d'en bas, dans les petites salles.</summary>
    public readonly List<(Vector2 p, bool chasse)> Tanieres = new();

    /// <summary>Distance aux passages d'une salle : du débouché de chaque galerie au centre.</summary>
    public float Passage(Salle o, Vector2 q)
    {
        float m = 99f; int i = Salles.IndexOf(o);
        foreach (var g in Galeries)
        {
            if (g.De != i && g.Vers != i) continue; var a = g.P[g.De == i ? 0 : ^1]; float large = g.Large ? 4f : 0f;
            m = Mathf.Min(m, Dist(q, a, o.P, out _) - large); foreach (var x in g.P) m = Mathf.Min(m, q.DistanceTo(x) - large);
        }
        return m;
    }

    // ---------- La montagne ----------

    Vector2 Axes(Vector2 q) => new(q.X * Mathf.Cos(Tour) + q.Y * Mathf.Sin(Tour), -q.X * Mathf.Sin(Tour) + q.Y * Mathf.Cos(Tour));
    /// <summary>Du repère des axes vers le plan.</summary>
    public Vector2 Place(float a, float part) { var u = new Vector2(Mathf.Cos(a) * A, Mathf.Sin(a) * B) * part; return new(u.X * Mathf.Cos(Tour) - u.Y * Mathf.Sin(Tour), u.X * Mathf.Sin(Tour) + u.Y * Mathf.Cos(Tour)); }

    /// <summary>Emplacement d'un des trois sommets, du plus haut au plus bas.</summary>
    public Vector2 Pic(int i) { if (_pics == null) { var p = new Vector2[3]; for (int k = 0; k < 3; k++) p[k] = Place(Graine * 0.77f + k * 2.2f, 0.20f + 0.09f * k + 0.05f * Mathf.Sin(Graine + k)); _pics = p; } return _pics[i]; }
    Vector2[] _pics;

    /// <summary>Hauteur au-dessus de la plaine ; « abri » : 1 là où la plaine et la mer s'effacent.</summary>
    public float Relief(Vector2 q, out float abri)
    {
        abri = 0; var u = Axes(q); var n = new Vector2(u.X / A, u.Y / B); float e = n.Length(); if (e > 1.5f) return 0;
        float c = e < 0.01f ? 1 : n.X / e, s = e < 0.01f ? 0 : n.Y / e; int g = Graine;
        e *= 1f + 0.09f * Bruit.Perlin(c * 1.5f + 3.1f, s * 1.5f, g) + 0.05f * Bruit.Perlin(c * 3.7f, s * 3.7f + 1.7f, g + 1);
        abri = Bruit.Lisse(1.34f, 1.06f, e); if (e >= 1f) return 0;
        // Un pied raide, plus doux par endroits : c'est par là qu'on monte. Puis des arêtes coupées de cols.
        float doux = Bruit.Lisse(0.05f, 0.45f, Bruit.Perlin(c * 2.2f + 7.7f, s * 2.2f, g + 2)), pied = Bruit.Lisse(1f, Mathf.Lerp(0.80f, 0.58f, doux), e), corps = Mathf.Clamp((0.93f - e) / 0.93f, 0, 1);
        float ar = 1f - Mathf.Abs(Bruit.Perlin(q.X / 47f, q.Y / 47f, g + 3)), fin = 1f - Mathf.Abs(Bruit.Perlin(q.X / 17f, q.Y / 17f, g + 4));
        float col = 0.80f + 0.20f * Mathf.Cos(u.X / A * 5.2f + (g % 7) * 0.4f);
        float h = H * (0.27f * pied + 0.36f * corps * col * (0.45f + 0.55f * ar * ar * ar)) + (5.5f * fin * fin * fin - 2.2f) * Bruit.Lisse(0.05f, 0.45f, corps);
        // Trois sommets en dents, aux flancs coupés d'arêtes : c'est eux qu'on voit de loin.
        for (int i = 0; i < 3; i++)
        {
            var v = q - Pic(i); float r = A * (0.40f - 0.05f * i), d = v.Length(); if (d > r * 1.3f) continue; var w = d < 0.1f ? Vector2.Right : v / d;
            d *= 1f - 0.24f * Mathf.Min(1f, d / 9f) * (1f - 2f * Mathf.Abs(Bruit.Perlin(w.X * 2.1f + i * 5f, w.Y * 2.1f, g + 5))) ; if (d >= r) continue;
            h = Max(h, H * (1f - 0.17f * i) * Mathf.Pow(1f - d / r, 1.25f) * (0.93f + 0.14f * fin), 5f);
        }
        return h;
    }

    // ---------- Le réseau ----------

    static float Dist(Vector2 q, Vector2 a, Vector2 b, out float t) { var v = b - a; t = Mathf.Clamp((q - a).Dot(v) / Mathf.Max(v.LengthSquared(), 1e-4f), 0, 1); return q.DistanceTo(a + v * t); }

    /// <summary>Lit la coupe du réseau en un point du plan ; faux : trop loin de toute galerie.</summary>
    public bool Lit(Vector2 q, out Coupe c)
    {
        c = default; const float Loin = 9f; float tot = 0, somme = 0;
        void Pese(ref Coupe c, float w, float f, float h, float r, float s)
        {
            if (w < -Loin) return;
            float p = Mathf.Exp(w / 2.2f), m = Mathf.Exp(w / 1.1f); tot += p; somme += m; c.F += p * f; c.H += p * h; c.R += p * r; c.S += p * s;
        }
        foreach (var o in Salles) { float d = q.DistanceTo(o.P); if (d < o.R + Loin) Pese(ref c, o.R - d, o.F, o.H, o.R, 60f); }
        foreach (var g in Galeries)
        {
            if (q.DistanceTo(g.Milieu) > g.Portee + Loin) continue;
            float mieux = -1e9f, f = 0, h = 0, r = 0, s = 0;
            for (int i = 1; i < g.P.Count; i++)
            {
                float d = Dist(q, g.P[i - 1], g.P[i], out float t), l = Mathf.Lerp(g.L[i - 1], g.L[i], t); if (l - d <= mieux) continue;
                mieux = l - d; f = Mathf.Lerp(g.F[i - 1], g.F[i], t); h = Mathf.Lerp(g.H[i - 1], g.H[i], t); r = l; s = Mathf.Lerp(g.S[i - 1], g.S[i], t);
            }
            Pese(ref c, mieux, f, h, r, s);
        }
        if (tot <= 0) return false;
        c.F /= tot; c.H /= tot; c.R /= tot; c.S /= tot; int gr = Graine;
        // Parois irrégulières, sol bosselé, voûte inégale ; à la bouche, tout reste franc.
        float dedans = Bruit.Lisse(1f, 9f, c.S);
        c.W = 1.1f * Mathf.Log(somme) + (0.75f * Bruit.Perlin(q.X / 6.5f, q.Y / 6.5f, gr + 11) + 0.35f * Bruit.Perlin(q.X / 2.8f, q.Y / 2.8f, gr + 12)) * Mathf.Clamp(c.R / 6f, 0.45f, 1f);
        c.F += dedans * (0.30f * Bruit.Perlin(q.X / 10f, q.Y / 10f, gr + 13) + 0.09f * Bruit.Perlin(q.X / 3.7f, q.Y / 3.7f, gr + 14));
        // Le lac : la roche plonge sous le niveau de la mer, l'eau y monte d'elle-même.
        if (LacR > 0 && q.DistanceTo(Lac) is var dl && dl < LacR * 1.4f) { float av = c.F; /* une grève en pente égale : qui y tombe en ressort à pied */ c.F = Mathf.Lerp(-Mathf.Min(2.6f, LacR * 0.32f), c.F, Mathf.Clamp((dl * (1f + 0.10f * Bruit.Perlin(q.X / 5f, q.Y / 5f, gr + 17)) / LacR - 0.18f) / 0.92f, 0, 1)); c.H += av - c.F; }
        c.H *= 1f + 0.15f * dedans * Bruit.Perlin(q.X / 8f, q.Y / 8f, gr + 15);
        foreach (var o in Salles) foreach (var (p, r) in o.Colonnes)
        {
            float d = q.DistanceTo(p); if (d > r + 14f) continue;
            c.W = Mathf.Min(c.W, d - r * (1f + 0.22f * Bruit.Perlin(q.X / 1.7f, q.Y / 1.7f, gr + 16)));
        }
        return true;
    }

    static float Max(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0); return Mathf.Max(a, b) + h * h / (4f * k); }
    static float Arrondi(in Coupe c) => Mathf.Max(1.2f, Mathf.Min(c.H * 0.70f, c.R));

    /// <summary>Distance signée au vide des galeries, négative dans le vide ; « brut » : sans les aspérités de la roche.</summary>
    public float Vide(Vector2 q, float y, in Coupe c, bool brut = false)
    {
        float d = Max(-c.W, y - c.Voute, Arrondi(c)); d = Max(d, c.F - y, 0.6f);
        if (brut || Mathf.Abs(d) > 2.5f) return d;
        var p = new Vector3(q.X, y, q.Y);
        float gueule = 1f + 1.6f * Bruit.Lisse(11f, 3f, c.S);
        return d + gueule * (0.50f * Bruit.Perlin(p / 3.1f, Graine + 21) + 0.22f * Bruit.Perlin(p / 1.35f, Graine + 22)) * Bruit.Lisse(0.25f, 1.5f, y - c.F);
    }

    /// <summary>Altitude de la voûte à la verticale d'un point intérieur, aspérités comprises (par défaut).</summary>
    public float Plafond(Vector2 q, in Coupe c)
    {
        float a = c.F + 0.3f, b = c.Voute + 0.8f;
        for (int i = 0; i < 9; i++) { float m = (a + b) * 0.5f; if (Vide(q, m, c, true) < 0) a = m; else b = m; }
        return a - 0.35f;
    }

    /// <summary>La roche rapportée qui coiffe une entrée ; négative dedans.</summary>
    public float Porche(Entree e, Vector2 q, float y, in Coupe c, float vide)
    {
        var v = q - e.P; float s = v.Dot(e.U), l = v.Dot(new Vector2(-e.U.Y, e.U.X)); if (s < -4f || s > 34f || Mathf.Abs(l) > 22f) return 9f;
        var p = new Vector3(q.X, y, q.Y); float n = Bruit.Perlin(p / 4.3f, Graine + 31), n2 = Bruit.Perlin(p / 1.9f, Graine + 32), n3 = Bruit.Perlin(q.X / 5f, q.Y / 5f, Graine + 33);
        // Une coque épaisse et bosselée autour du vide ; la face avant penche et se déchire.
        float h = y - c.F, pan = Bruit.Perlin(l / 6.5f, y / 7f, Graine + 34);
        float coque = vide - (2.0f + 2.4f * n + 0.8f * n2 + 1.6f * n3 + 2.6f * Bruit.Lisse(5f, -1f, h)), face = 3.2f + 0.30f * h + 3.4f * pan + 1.6f * n + 0.7f * n2 - s;
        return Max(Max(coque, face, 0.8f), s - e.G.S[Mathf.Min(e.Fleur + 1, e.G.P.Count - 1)] - 1f, 0.8f);
    }

    public Entree EntreePres(Vector2 q, float marge) { foreach (var e in Entrees) if (e.Ecart(q) < marge) return e; return null; }
}

/// <summary>Les montagnes creuses : une à trois par planète.</summary>
public partial class Planete
{
    public readonly List<Massif> Massifs = new();

    /// <summary>Attribue une à trois régions aux montagnes creuses, après tous les autres biomes spéciaux, qui n'en sont pas dérangés.</summary>
    void ChoisitMontagnes(int[] compte)
    {
        var r = new Random(_g ^ 0x3A17); int k = Regions.Count, veut = Mathf.Clamp(1 + (int)(k / 60f + Param.Relief * 0.7f + (float)r.NextDouble() * 0.8f), 1, 3); float pas = 3.5f / Mathf.Sqrt(k);
        for (int t = 0; t < veut; t++)
        {
            int mieux = -1; float note = 1e9f;
            for (int j = 0; j < k; j++)
            {
                var q = Regions[j]; if ((int)q.Zone >= 0) continue; var pl = new Plan(q.Dir, Rayon); float mer = 0;
                for (int i = 0; i < 16; i++) mer += Mer(pl.De(Polaire(i * 2.4f, 30 + 10 * i))) / 16;
                float n = mer * 5f + 0.35f * Mathf.Abs(q.Chaud - 0.36f) + 0.2f * (float)r.NextDouble();
                foreach (var o in Regions) { float d = o == q ? 9f : o.Dir.DistanceTo(q.Dir) / pas; if (d < 1.5f) n += o.Zone == Zone.Montagne ? 0.8f : o.Zone == Zone.Feu ? 0.3f : 0f; }
                if (n < note) { note = n; mieux = j; }
            }
            if (mieux < 0 || t > 0 && note > 0.9f) return;
            Regions[mieux].Zone = Zone.Montagne; compte[(int)Zone.Montagne]++;
        }
    }

    void PlaceMontagnes()
    {
        foreach (var c in Contrees.Where(c => c.Zone == Zone.Montagne))
        {
            var r = new Random(_g * 389 + c.Region * 6151);
            float a = Entre(r, 132, 146), b = Entre(r, 104, 116); Vector2 mieux = default; float note = -1e9f;
            for (int i = 0; i < 44; i++)
            {
                var p = Polaire(i * 2.4f + Entre(r, 0, 0.3f), Entre(r, 20, 118)); var d = c.Plan.De(p); float n = Mathf.Min(Coeur(c.Plan, p, 95f, Zone.Montagne), 0.9f) * 50f;
                for (int j = 0; j < 9; j++) n += Mathf.Min(Sentier(c.Plan.De(p + Polaire(j * 0.785f, j == 0 ? 0 : 60f))), 24f) * (j == 0 ? 1f : 0.4f);
                n -= 200f * Bruit.Lisse(250, 180, d.DistanceTo(Depart) * Rayon);
                foreach (var o in Contrees) foreach (var v in o.Volcans) n -= 120f * Bruit.Lisse(20, -20, v.Plan.Dir.DistanceTo(d) * Rayon - v.R - a);
                if (n > note) { note = n; mieux = p; }
            }
            var m = new Massif { Plan = new Plan(c.Plan.De(mieux), Rayon), A = a, B = b, H = Mathf.Lerp(56, 65, Param.Relief) + Entre(r, 0, 5), Tour = Entre(r, 0, 3.14f), Plaine = 6.2f, Graine = r.Next(1000, 9000), Region = c.Region };
            // La hauteur demandée est celle du plus haut sommet, plaine comprise.
            float pic = 0; for (int i = 0; i < 900; i++) pic = Mathf.Max(pic, m.Relief(Polaire(i * 2.4f, a * 0.9f * Mathf.Sqrt(i / 900f)), out _)); m.H *= (m.H - m.Plaine) / Mathf.Max(pic, 1f);
            Massifs.Add(m); int g = r.Next();
            for (int e = 0; e < 60; e++) if (Reseau(m, new Random(g + e * 101), e)) break;
        }
    }

    /// <summary>
    /// Trace le réseau : la grande salle au cœur, un anneau de salles autour, coupé à un endroit, des liaisons vers le cœur
    /// et trois à cinq entrées. Chaque salle garde deux issues. Rend faux si deux galeries se frôlent ou si la roche manque au-dessus.
    /// </summary>
    bool Reseau(Massif m, Random r, int essai)
    {
        m.Salles.Clear(); m.Galeries.Clear(); m.Entrees.Clear(); m.Tanieres.Clear(); m.LacR = 0; m.AUnAtelier = false;
        float mou = Bruit.Lisse(59, 20, essai);   // de plus en plus sage au fil des essais
        int n = 4 + r.Next(essai < 30 ? 4 : 2); float depart = Entre(r, 0, Mathf.Tau);
        m.Salles.Add(new Salle { P = m.Place(Entre(r, 0, 6.28f), 0.05f), R = Entre(r, 22, 26), F = 1.7f, H = Entre(r, 19, 23), Majeure = true });
        for (int i = 0; i < n; i++)
        {
            float a = depart + (i + Entre(r, -0.16f, 0.16f) * mou) * Mathf.Tau / n;
            m.Salles.Add(new Salle { P = m.Place(a, Entre(r, 0.55f, 0.62f)), R = Entre(r, 7.5f, 11.5f), F = Entre(r, 2.4f, 4.6f), H = Entre(r, 6f, 9f) });
        }
        int S(int i) => 1 + (i % n + n) % n;
        // Deux portes principales à l'opposé l'une de l'autre, une ou deux petites ; la salle sans porte ni lien direct est celle du fond.
        int p1 = 0, p2 = n / 2; var portes = new List<int> { p1, p2 }; foreach (int i in Enumerable.Range(0, n).OrderBy(_ => r.Next())) if (!portes.Contains(i) && portes.Count < (n >= 6 ? 4 : 3)) portes.Add(i);
        var liens = new HashSet<int> { p1, p2 }; int coupe = -1;
        for (int i = 0; i < n; i++) if (!portes.Contains(i) && !portes.Contains((i + 1) % n)) coupe = i;
        if (coupe < 0) coupe = (p2 + n - 1) % n;
        // Les deux salles de part et d'autre de la coupure gardent chacune deux issues.
        foreach (int i in new[] { coupe, (coupe + 1) % n }) if (!portes.Contains(i)) liens.Add(i);
        foreach (int i in new[] { p1, p2 }) { var o = m.Salles[S(i)]; o.R = Mathf.Max(o.R, 11.5f); o.H = Mathf.Max(o.H, 13f); }
        var fond = Enumerable.Range(0, n).Where(i => !portes.Contains(i)).OrderBy(i => liens.Contains(i)).ToList(); if (fond.Count > 0) m.Salles[S(fond[0])].Fond = true;
        for (int i = 0; i < n; i++) if (i != coupe) Creuse(m, r, S(i), S(i + 1), Entre(r, 2.5f, 3.4f), Entre(r, 3.6f, 5.0f), false, mou);
        foreach (int i in liens) { bool l = i == p1 || i == p2; Creuse(m, r, S(i), 0, l ? 7.6f : Entre(r, 2.6f, 3.4f), l ? 11.2f : Entre(r, 3.8f, 5.2f), l, mou); }
        foreach (int i in portes) if (!Perce(m, r, S(i), i == p1 || i == p2, mou)) return false;
        // Piliers de la grande salle : jamais dans le passage des grandes bêtes.
        var g = m.Salles[0]; Amenage(m); var bouts = m.Galeries.Where(q => q.Large && (q.De == 0 || q.Vers == 0)).Select(q => q.De == 0 ? q.P[0] : q.P[^1]).ToList();
        // D'une grande galerie à l'autre, une allée que rien n'encombre : la plus large des bêtes y passe sans frotter.
        float Allee(Vector2 p) { float d = 99f; for (int i = 0; i < bouts.Count; i++) for (int k = i + 1; k < bouts.Count; k++) d = Mathf.Min(d, p.DistanceTo(Geometry2D.GetClosestPointToSegment(p, bouts[i], bouts[k]))); return d; }
        for (int e = 0; e < 140 && g.Colonnes.Count < 5; e++)
        {
            var p = g.P + Polaire(Entre(r, 0, Mathf.Tau), Entre(r, 0.25f, 0.72f) * g.R); float ray = Entre(r, 1.3f, 2.4f);
            if (g.Colonnes.Any(o => o.p.DistanceTo(p) < 9f) || Allee(p) < ray * 1.2f + 7f || m.AUnAtelier && m.Atelier.DistanceTo(p) < ray + 8.5f || m.Galeries.Any(q => q.P.Any(x => x.DistanceTo(p) < ray + (q.Large ? 9f : 4.5f)))) continue;
            g.Colonnes.Add((p, ray));
        }
        // De la grande salle, on ne voit pas le jour : il faut l'avoir perdu pour que les champignons éclairent.
        return Tient(m) && (essai > 45 || !m.Entrees.Any(e => Droit(m, m.Grande.P, e.G.P[1]) || Droit(m, m.Grande.P, e.G.P[3])));
    }

    static bool Droit(Massif m, Vector2 a, Vector2 b)
    {
        int n = Mathf.CeilToInt(a.DistanceTo(b) / 2f); for (int i = 1; i < n; i++) if (!m.Lit(a.Lerp(b, i / (float)n), out var c) || c.W < -1.1f) return false; return true;
    }

    /// <summary>L'atelier au plus loin des débouchés, le lac de l'autre côté, les tanières dans les petites salles.</summary>
    static void Amenage(Massif m)
    {
        var g = m.Salles[0]; var r = new Random(m.Graine * 13 + 9); float mieux = 0; const int n = 90;
        for (int i = 0; i < n; i++) { var u = Polaire(i * Mathf.Tau / n, 1f); var p = g.P + u * (g.R * 0.60f); float l = m.Passage(g, p); if (l > mieux) { mieux = l; m.Atelier = p; m.AtelierU = -u; } }
        m.AUnAtelier = mieux > 6.5f; mieux = 0;
        for (int i = 0; i < n * 3; i++)
        {
            var p = g.P + Polaire(i * Mathf.Tau / n, g.R * (0.46f + 0.09f * (i / n))); float l = Mathf.Min(m.Passage(g, p) + 0.8f, m.AUnAtelier ? p.DistanceTo(m.Atelier) - 6.5f : 99f); if (l > mieux) { mieux = l; m.Lac = p; }
        }
        m.LacR = mieux > 4.6f ? Mathf.Min(mieux, 9.5f) : 0;
        // Deux tanières de chasseurs, deux de proies, jamais sur un passage ; la salle du fond est à autre chose.
        int k = 0; foreach (var o in m.Salles.Skip(1).Where(o => !o.Fond).OrderBy(_ => r.Next()))
        {
            Vector2 ou = default; float note = -9f; for (int i = 0; i < 24; i++) { var p = o.P + Polaire(i * 0.2618f, o.R * 0.55f); float l = m.Passage(o, p); if (l > note) { note = l; ou = p; } }
            if (note > 1.5f && k < 4) m.Tanieres.Add((ou, k++ % 2 == 0));
        }
    }

    void Creuse(Massif m, Random r, int a, int b, float large, float haut, bool vaste, float mou)
    {
        Salle A = m.Salles[a], B = m.Salles[b]; var g = new Galerie { De = a, Vers = b, Large = vaste };
        Trace(g, r, A.P, B.P, A.R * 0.75f, B.R * 0.8f, A.F, B.F, large, haut, (vaste ? 4f : 6f) * mou, _ => 60f); m.Galeries.Add(g);
    }

    /// <summary>Ligne sinueuse entre deux points, sans pénétrer au cœur des salles.</summary>
    static void Trace(Galerie g, Random r, Vector2 a, Vector2 b, float ra, float rb, float fa, float fb, float large, float haut, float ampleur, Func<float, float> fondeur)
    {
        var u = (b - a).Normalized(); a += u * ra; b -= u * rb; var v = new Vector2(-u.Y, u.X); float l = a.DistanceTo(b), ph = Entre(r, 0, 6.28f), t2 = Entre(r, 0.8f, 1.5f); int n = Mathf.Max(3, Mathf.CeilToInt(l / 3f)); float s = 0;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, env = Mathf.Sin(t * Mathf.Pi); var p = a + (b - a) * t + v * (ampleur * env * Mathf.Sin(t * Mathf.Tau * t2 + ph)); if (i > 0) s += p.DistanceTo(g.P[^1]);
            float nw = Bruit.Perlin(s / 9f, ph, 5), nh = Bruit.Perlin(s / 7f, ph + 9, 6);
            g.P.Add(p); g.L.Add(large * (1f + (g.Large ? 0.06f : 0.22f) * nw)); g.H.Add(haut * (1f + (g.Large ? 0.05f : 0.20f) * nh)); g.F.Add(Mathf.Lerp(fa, fb, Bruit.Lisse(0.05f, 0.95f, t))); g.S.Add(fondeur(s));
        }
        g.Ferme();
    }

    /// <summary>Perce une entrée depuis une salle vers le pied de la montagne, là où la pente est raide et la plaine sèche.</summary>
    bool Perce(Massif m, Random r, int salle, bool principale, float mou)
    {
        var o = m.Salles[salle]; var de = o.P; float note = 1e9f; Vector2 mieux = default, cap = default;
        for (int i = 0; i < 9; i++)
        {
            var u = de.Normalized().Rotated(((i + 1) / 2) * (i % 2 == 0 ? 0.11f : -0.11f)); float s = o.R; m.Relief(de + u * s, out _);
            while (s < 130f && m.Relief(de + u * s, out _) > 0.35f) s += 1f;
            var p = de + u * (s + 1.2f); float h0 = Brute(m.Plan.De(p)); if (h0 < 2.5f || h0 > 11f) continue;
            // Raide derrière la bouche, plat devant.
            float mur = m.Relief(p - u * 13f, out _), devant = 0; for (int k = 1; k < 5; k++) devant = Mathf.Max(devant, Mathf.Abs(Brute(m.Plan.De(p + u * (k * 3.5f))) - h0));
            float n = Mathf.Abs(i) * 0.25f + Mathf.Max(0, 12f - mur) * 1.2f + devant * 2.2f + Bruit.Lisse(70, 30, s) * 6f + (Mer(m.Plan.De(p)) > 0.05f ? 9f : 0f);
            foreach (var e in m.Entrees) n += Bruit.Lisse(60, 30, e.P.DistanceTo(p)) * 20f;
            if (n < note) { note = n; mieux = p; cap = -u; }
        }
        if (note > 24f) return false;
        float alt = Brute(m.Plan.De(mieux)); var g = new Galerie { De = -1, Vers = salle, Large = principale };
        Trace(g, r, mieux, de, 0, o.R * 0.75f, alt - 0.05f, o.F, principale ? 7.6f : Entre(r, 2.7f, 3.3f), principale ? 11f : Entre(r, 4f, 5f), 0, s => s);
        // Droite sur les premiers mètres, puis sinueuse : du fond, on ne voit plus le jour.
        float l = g.S[^1], ph = r.NextDouble() < 0.5 ? 1 : -1, am = (principale ? 10f : 6.5f) * mou; var c = new Vector2(-cap.Y, cap.X);
        for (int i = 0; i < g.P.Count; i++) { float t = Mathf.Clamp((g.S[i] - 9f) / Mathf.Max(1f, l - 9f), 0, 1); g.P[i] += c * (am * ph * (principale ? 0.9f * Mathf.Sin(t * Mathf.Pi) + 0.25f * Mathf.Sin(t * Mathf.Tau) : Mathf.Sin(t * Mathf.Pi) * Mathf.Sin(t * 4.4f))); }
        g.Ferme();
        var en = new Entree { P = mieux, U = cap, Alt = alt, Dir = m.Plan.De(mieux), Principale = principale, G = g };
        // À fleur de pente tant que la roche ne couvre pas franchement la voûte.
        int f = 1; while (f < g.P.Count - 1 && Brute(m.Plan.De(g.P[f])) < g.F[f] + g.H[f] + 3.2f) f++;
        if (g.S[f] > 27f || g.S[f] > l - 5f) return false;
        en.Fleur = f; m.Galeries.Add(g); m.Entrees.Add(en); return true;
    }

    /// <summary>Le réseau tient-il : assez de roche entre les galeries et au-dessus d'elles ?</summary>
    bool Tient(Massif m)
    {
        const float Roche = 3.2f;
        // La voûte s'abaisse là où la montagne est mince, jusqu'à un certain point.
        foreach (var o in m.Salles)
        {
            float h = 99f; for (int i = 0; i < 13; i++) h = Mathf.Min(h, Brute(m.Plan.De(o.P + Polaire(i * 0.5236f, i == 12 ? 0 : o.R * 0.9f))));
            float libre = h - o.F - 3.5f; if (libre < (o.Majeure ? 14f : 5.5f)) return false; o.H = Mathf.Min(o.H, libre);
        }
        foreach (var g in m.Galeries) for (int i = 0; i < g.P.Count; i++) if ((g.De >= 0 || i > m.Entrees.First(e => e.G == g).Fleur) && Brute(m.Plan.De(g.P[i])) - g.F[i] - g.H[i] < 2.6f) return false;
        for (int i = 0; i < m.Salles.Count; i++) for (int j = i + 1; j < m.Salles.Count; j++) if (m.Salles[i].P.DistanceTo(m.Salles[j].P) < m.Salles[i].R + m.Salles[j].R + 6f) return false;
        for (int i = 0; i < m.Galeries.Count; i++)
        {
            var g = m.Galeries[i];
            for (int k = 0; k < m.Salles.Count; k++) if (k != g.De && k != g.Vers) for (int x = 0; x < g.P.Count; x++) if (g.P[x].DistanceTo(m.Salles[k].P) < m.Salles[k].R + g.L[x] + Roche) return false;
            for (int j = i + 1; j < m.Galeries.Count; j++)
            {
                var q = m.Galeries[j]; int commune = g.De >= 0 && (g.De == q.De || g.De == q.Vers) ? g.De : g.Vers == q.De || g.Vers == q.Vers ? g.Vers : -1; var c = commune >= 0 ? m.Salles[commune] : null;
                for (int x = 0; x < g.P.Count; x++)
                {
                    if (c != null && g.P[x].DistanceTo(c.P) < c.R + 7f) continue;
                    for (int y = 0; y < q.P.Count; y++) if (g.P[x].DistanceTo(q.P[y]) < g.L[x] + q.L[y] + Roche) return false;
                }
            }
        }
        return true;
    }

    /// <summary>Massif dont une galerie passe peut-être ici, et le point dans son plan.</summary>
    public Massif MassifPres(Vector3 d, out Vector2 q)
    {
        q = default;
        foreach (var m in Massifs) if (d.Dot(m.Plan.Dir) > 0.9f) { q = m.Plan.Vers(d); if (q.LengthSquared() < m.A * m.A * 1.3f) return m; }
        return null;
    }

    /// <summary>Le triangle du sol qui passe ici est-il retiré, pour laisser entrer dans la montagne ?</summary>
    public bool Coupe(Vector3 d)
    {
        var m = MassifPres(d, out var q); if (m == null || m.EntreePres(q, 3f) == null) return false;
        Maille(d, out int f, out float x, out float y); int i = Mathf.Clamp((int)x, 0, N - 1), j = Mathf.Clamp((int)y, 0, N - 1);
        for (int a = Mathf.Max(i - 1, 0); a <= Mathf.Min(i + 1, N - 1); a++) for (int b = Mathf.Max(j - 1, 0); b <= Mathf.Min(j + 1, N - 1); b++) for (int t = 0; t < 2; t++)
        {
            Triangle(f, a, b, t, out var A, out var B, out var D); var n = (B - A).Cross(D - A); if (n.Dot(d) < 0) { (B, D) = (D, B); n = -n; }
            if (A.Cross(B).Dot(d) >= 0 && B.Cross(D).Dot(d) >= 0 && D.Cross(A).Dot(d) >= 0) return Retire(m, A, B, D);
        }
        return false;
    }

    /// <summary>Un triangle est retiré si son centre tombe dans l'emprise d'une entrée.</summary>
    public static bool Retire(Massif m, Vector3 a, Vector3 b, Vector3 c) => m.EntreePres(m.Plan.Vers(((a + b + c) / 3f).Normalized()), 0f) != null;

    /// <summary>Une entrée se trouve-t-elle à moins de « marge » mètres ?</summary>
    public bool PercePres(Vector3 d, float marge) { foreach (var m in Massifs) foreach (var e in m.Entrees) if (e.Dir.DistanceTo(d) * Rayon < marge) return true; return false; }

    /// <summary>
    /// Sol de l'étage où se trouve une altitude donnée : dehors, celui de la montagne ; dedans, celui de la galerie.
    /// Loin des galeries, c'est exactement <see cref="Marche"/>.
    /// </summary>
    public float Altitude(Vector3 d, float alt)
    {
        float h = Marche(d); var m = MassifPres(d, out var q);
        if (m == null || !m.Lit(q, out var c) || c.W < -3f) return h;
        return Etage(h, alt, c, out float sol) ? sol : h;
    }

    /// <summary>Vrai si cette altitude est dans la galerie ; rend son sol.</summary>
    static bool Etage(float dehors, float alt, in Coupe c, out float sol)
    {
        sol = Mathf.Min(c.F, dehors);
        if (c.W <= 0) return alt < dehors - 1.2f && alt < c.Voute;   // un pied posé contre la paroi
        return dehors <= c.Voute || alt < (c.Voute + dehors) * 0.5f;
    }

    /// <summary>Ce point est-il dans une montagne ? Rend le massif, le point dans son plan et la coupe à cet endroit.</summary>
    public Massif Dedans(Vector3 d, float alt, out Vector2 q, out Coupe c)
    {
        c = default; var m = MassifPres(d, out q); if (m == null || !m.Lit(q, out c) || c.W < -3f) return null;
        return Etage(Altitude(d), alt, c, out _) ? m : null;
    }

    /// <summary>Voûte au-dessus d'un point, infinie à ciel ouvert.</summary>
    public float Voute(Vector3 d, float alt)
    {
        var m = Dedans(d, alt, out var q, out var c); if (m == null || c.W <= 0) return 1e6f;
        if (Altitude(d) <= c.Voute && !(c.S > 4f && c.S < 59f)) return 1e6f;
        return m.Plafond(q, c);
    }
}
