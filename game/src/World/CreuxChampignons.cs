using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Espèces de champignons des profondeurs.</summary>
public enum Sorte { Geant, Pourri, Cloche, Etagere, Langue, Tapis, Couvee, Fils }

/// <summary>Champignons qui éclairent : seule lumière des profondeurs. P : cœur de la lueur ; Pied : attache, au sol, à la voûte ou sur la paroi. x et z dans le plan du massif, y = altitude.</summary>
public class Foyer
{
    public Vector3 P, Pied, Vers = Vector3.Up; public Color Teinte; public float Portee, Force, Taille = 1f; public int Id; public Sorte Sorte;
}

/// <summary>
/// Les champignons des montagnes creuses : où ils poussent, et leur chair. Tous éclairent par le dedans, lames et plaies,
/// et s'éteignent vers le bord. L'opacité des couleurs dit la lueur propre : 1 = éteint, 0 = pleine lueur.
/// </summary>
public partial class Entrailles
{
    /// <summary>Pieds des géants, durs comme la roche : (centre, rayon).</summary>
    public readonly List<(Vector2 p, float r)> Pieds = new();

    static readonly Color Froid = new(0.345f, 0.505f, 0.465f), Vert = new(0.47f, 0.50f, 0.30f), Bleu = new(0.34f, 0.41f, 0.56f);
    static readonly Color Chair = new(0.42f, 0.37f, 0.35f), Plaie = new(0.34f, 0.115f, 0.10f), Os = new(0.62f, 0.57f, 0.47f), Peau = new(0.235f, 0.185f, 0.195f);
    static Color Lueur(Color c, float l) => c with { A = 1f - l };
    /// <summary>Teinte poussée : plus elle est forte, plus elle pâlit, comme une chair trop pleine.</summary>
    static Color Vif(Color c, float f, float l) { var p = c.Lerp(new Color(0.56f, 0.55f, 0.46f), Mathf.Clamp((f - 1f) * 0.65f, 0, 0.6f)); f = Mathf.Min(f, 1f) + Mathf.Max(0, f - 1f) * 0.62f; return new(p.R * f, p.G * f, p.B * f, 1f - l); }

    // ---------- Où ils poussent ----------

    /// <summary>Point de la paroi la plus proche, à cette altitude ; n : vers le vide.</summary>
    bool Paroi(Vector2 q, float y, out Vector3 p, out Vector3 n)
    {
        p = n = default; const float e = 0.6f; float W(Vector2 a) => M.Lit(a, out var c) ? c.W : -9f;
        var g = new Vector2(W(q + new Vector2(e, 0)) - W(q - new Vector2(e, 0)), W(q + new Vector2(0, e)) - W(q - new Vector2(0, e))); if (g.LengthSquared() < 1e-5f) return false; g = g.Normalized();
        for (float s = 0; s < 9f; s += 0.15f)
        {
            var a = q - g * s; if (!M.Lit(a, out var c)) return false; if (M.Vide(a, y, c) < -0.05f) continue;
            if (s == 0) return false; p = new Vector3(a.X, y, a.Y); n = new Vector3(g.X, 0, g.Y); return true;
        }
        return false;
    }

    void PlaceFoyers()
    {
        var r = new Random(M.Graine * 7 + 5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        // Une teinte domine le massif, une autre se glisse par endroits.
        var t1 = Froid.Lerp(Vert, R(0, 0.45f)); var t2 = r.NextDouble() < 0.5 ? Bleu : Vert;
        bool Loin(Vector3 p, float d) => Foyers.All(o => o.P.DistanceTo(p) > d);
        bool Pose(Sorte s, Vector2 q, float taille, float portee, float force, float ecart)
        {
            if (!M.Lit(q, out var c) || c.W < 0.35f || c.S < 13f || M.EntreePres(q, 1f) != null) return false;
            if (s is not (Sorte.Etagere or Sorte.Cloche) && (c.F < 0.5f || M.AUnAtelier && q.DistanceTo(M.Atelier) < (s is Sorte.Geant or Sorte.Pourri ? 10.5f : 7f) || M.Tanieres.Any(x => x.p.DistanceTo(q) < 3.4f))) return false;
            float haut = M.Plafond(q, c); var f = new Foyer { Sorte = s, Taille = taille, Portee = portee, Force = force * R(0.85f, 1.15f), Teinte = r.NextDouble() < 0.22 ? t2 : t1, Pied = new Vector3(q.X, c.F, q.Y) };
            switch (s)
            {
                case Sorte.Geant: if (haut - c.F < taille * 1.45f || c.W < taille * 0.34f) return false; f.P = f.Pied + Vector3.Up * taille * 0.78f; break;
                case Sorte.Pourri: f.P = f.Pied + Vector3.Up * taille * 0.42f; break;
                case Sorte.Cloche:
                    // Jamais à hauteur des têtes, sauf contre la paroi.
                    float garde = c.F + (c.R > 5f || c.H > 8f ? Mathf.Max(3.6f, c.H * (c.R > 12f ? 0.26f : 0.66f)) : c.W < 1.3f ? 1.5f : 2.7f); if (haut - garde < 0.8f) return false;
                    f.Pied = new Vector3(q.X, haut + 0.9f, q.Y); f.P = new Vector3(q.X, Mathf.Lerp(garde, haut, c.R > 12f ? R(0.05f, 0.45f) : R(0f, 0.25f)) + 0.2f, q.Y); f.Taille = Mathf.Min(taille, (haut - garde) * 0.6f); break;
                case Sorte.Etagere:
                    if (!Paroi(q, c.F + Mathf.Min(c.H * 0.42f, R(1.4f, 1.9f) * taille), out var p, out var n)) return false; f.Pied = p; f.Vers = n; f.P = p + n * (0.7f + 0.35f * taille); break;
                default: f.P = f.Pied + Vector3.Up * 0.55f; break;
            }
            if (!Loin(f.P, ecart)) return false; f.Id = Foyers.Count; Foyers.Add(f); if (s == Sorte.Geant) Pieds.Add((q, taille * 0.12f)); return true;
        }
        Sorte Tire(Sorte[] l) => l[r.Next(l.Length)];
        foreach (var o in M.Salles)
        {
            // Les géants d'abord, à l'écart des passages ; puis un vieux, tombé ; puis le menu peuple autour.
            int veut = o.Majeure ? 6 : 1, n = 0; bool tombe = !o.Majeure && r.NextDouble() < 0.6; float ph = R(0, 6.28f);
            Vector2 Tournesol(int i, int k, float large) { float a = ph + i * 2.39996f; return o.P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (o.R * large * Mathf.Sqrt((i + 0.5f) / k)); }
            for (int i = 47; i >= 0 && (n < veut || !tombe); i--)
            {
                var q = Tournesol((i * 29) % 48, 48, 0.9f); float libre = M.Passage(o, q); if (libre < 3.4f || o.Colonnes.Any(k => k.p.DistanceTo(q) < k.r + 3.2f) || o.Majeure && q.DistanceTo(o.P) < 7f) continue;
                if (o.Majeure && n >= 2 && !tombe && libre > 4.5f && Pieds.All(x => x.p.DistanceTo(q) > 9f)) { tombe = Pose(Sorte.Pourri, q, 5.5f, 13f, 1.15f, 7f); if (tombe) continue; }
                if (!o.Majeure && tombe && n == 0) { if (Pose(Sorte.Pourri, q, Mathf.Min(3.6f, o.H * 0.45f), 11f, 1.05f, 5f)) n++; continue; }
                if (n < veut && Pieds.All(x => x.p.DistanceTo(q) > (o.Majeure ? 9.5f : 5f))) { float h = o.Majeure ? (n < 2 ? R(7.6f, 9.4f) : R(4.2f, 7f)) : Mathf.Min(R(2.8f, 4f), o.H * 0.5f); if (Pose(Sorte.Geant, q, h, o.Majeure ? 13f + h : 13f, o.Majeure ? 1.25f + h * 0.07f : 1.2f, 6f)) n++; }
            }
            // Étagères : sur chaque pilier, et sur le pourtour.
            foreach (var (p, ray) in o.Colonnes) { float a = R(0, 6.28f); for (int i = 0; i < 2; i++) { a += R(2f, 3.6f); Pose(Sorte.Etagere, p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ray + 0.9f), R(1.5f, 2.3f), 11f, 1.05f, 4.5f); } }
            int tour = o.Majeure ? 14 : 5; for (int i = 0; i < tour; i++) { float a = ph + (i + R(-0.3f, 0.3f)) * Mathf.Tau / tour; Pose(Tire(new[] { Sorte.Etagere, Sorte.Etagere, Sorte.Langue, Sorte.Tapis }), o.P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (o.R - 1.6f), o.Majeure ? R(1.4f, 2.6f) : R(1f, 1.6f), 11f, 1.05f, 6f); }
            int menu = o.Majeure ? 34 : 5; for (int i = 0; i < menu; i++)
            {
                var s = o.Majeure ? Tire(new[] { Sorte.Cloche, Sorte.Cloche, Sorte.Couvee, Sorte.Langue, Sorte.Tapis }) : Tire(new[] { Sorte.Cloche, Sorte.Couvee, Sorte.Langue, Sorte.Tapis });
                Pose(s, Tournesol(i, menu, 0.93f), o.Majeure ? s == Sorte.Cloche ? R(1.5f, 2.8f) : R(1.2f, 1.9f) : s == Sorte.Cloche ? R(0.8f, 1.3f) : R(0.9f, 1.3f), o.Majeure ? 13f : 12f, s == Sorte.Tapis ? 0.9f : 1.2f, o.Majeure ? 6.2f : 5f);
            }
        }
        // L'atelier a sa propre lumière, turquoise et basse : celle de ses fils.
        if (M.AUnAtelier && M.Lit(M.Atelier, out var ca)) foreach (var (s, y, fo) in new[] { (2.6f, 2.6f, 1.5f), (-2.2f, 6.2f, 0.9f) }) { var q = M.Atelier + M.AtelierU * s; Foyers.Add(new Foyer { Id = Foyers.Count, Sorte = Sorte.Fils, Teinte = new Color(0.27f, 0.53f, 0.49f), Portee = 15f, Force = fo, P = new Vector3(q.X, ca.F + y, q.Y), Pied = new Vector3(q.X, ca.F, q.Y) }); }
        foreach (var g in M.Galeries)
        {
            // Chaque galerie a son espèce, les autres s'y mêlent.
            var chez = Tire(new[] { Sorte.Etagere, Sorte.Cloche, Sorte.Langue, Sorte.Couvee, Sorte.Tapis }); float s = R(5, 9), cote = r.NextDouble() < 0.5 ? 1 : -1;
            for (int i = 1; i < g.P.Count; i++)
            {
                s -= g.P[i].DistanceTo(g.P[i - 1]); if (s > 0) continue; s = R(8.5f, 14f); cote = r.NextDouble() < 0.75 ? -cote : cote;
                var so = r.NextDouble() < 0.5 ? chez : Tire(new[] { Sorte.Etagere, Sorte.Etagere, Sorte.Cloche, Sorte.Langue, Sorte.Couvee, Sorte.Tapis }); if (so == Sorte.Couvee && !g.Large && r.NextDouble() < 0.5) so = Sorte.Etagere;
                var u = (g.P[i] - g.P[i - 1]).Normalized(); var v = new Vector2(-u.Y, u.X) * cote; float t = g.Large ? R(1.2f, 1.9f) : R(0.7f, 1.05f), po = g.Large ? 15f : 11f, fo = (g.Large ? 1.4f : 1.1f) * (so == Sorte.Tapis ? 0.8f : 1f);
                if (so == Sorte.Cloche && Pose(so, g.P[i] + v * g.L[i] * R(0.2f, 0.65f), t, po, fo, 5.5f)) continue; if (so == Sorte.Cloche) so = Sorte.Etagere;
                for (float l = g.L[i] + 1f; l > 0.8f; l -= 0.3f) if (M.Lit(g.P[i] + v * l, out var c) && c.W > (so == Sorte.Etagere ? 0.5f : 0.75f)) { Pose(so, g.P[i] + v * l, t, po, fo, 5.5f); break; }
            }
        }
    }

    // ---------- Leur chair ----------

    /// <summary>Tronçon en cours de garnissage, sur ce fil.</summary>
    [ThreadStatic] static Piece _ici;
    float Sol(Vector2 q, float repli)
    {
        if (!M.Lit(q, out var c) || c.W < 0.05f) return repli; float t = _ici?.Frappe(new Vector3(q.X, c.F + 1.2f, q.Y), Vector3.Down, 2.6f, out _) ?? -1f; return t > 0 ? c.F + 1.2f - t : c.F;
    }

    void Pousse(Facettes dur, Facettes f, Foyer e, Piece piece)
    {
        var r = new Random(M.Graine + e.Id * 977);
        switch (e.Sorte)
        {
            case Sorte.Geant: Geant(dur, f, r, e); Spores(piece, e.P, e.Taille * 0.46f, e.Taille * 0.8f, 46, e.Teinte, r); break;
            case Sorte.Pourri: Pourri(dur, f, r, e); Spores(piece, e.P + Vector3.Up * 0.8f, 2.4f, 2f, 16, e.Teinte, r); break;
            case Sorte.Cloche: Cloches(f, r, e); Spores(piece, e.P, 0.5f * e.Taille, Mathf.Min(e.P.Y - Sol(new Vector2(e.P.X, e.P.Z), e.P.Y - 4f), 9f), 14, e.Teinte, r); break;
            case Sorte.Etagere: Etageres(f, r, e); Spores(piece, e.P, 0.7f, 1.6f, 9, e.Teinte, r); break;
            case Sorte.Langue: Langues(f, r, e); break;
            case Sorte.Tapis: Fils(f, r, e.Pied, e.Taille * 1.9f, e.Teinte, 1f, true); break;
            case Sorte.Couvee: Couvee(f, r, e); break;
        }
    }

    static float R(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static Color Nu(Random r, Color c, float d = 0.13f) => Facettes.Nuance(c, 1f + R(r, -d, d));

    /// <summary>Anneau de n points autour d'un axe.</summary>
    static Vector3[] Anneau(Vector3 o, Basis b, int n, float ph, Func<int, float> ray, Func<int, float> h)
    {
        var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = ph + i * Mathf.Tau / n; p[i] = o + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * ray(i) + b.Y * h(i); } return p;
    }

    /// <summary>Peau entre deux anneaux ; « dedans » : vue de l'intérieur.</summary>
    static void Bande(Facettes f, Random r, Vector3[] bas, Vector3[] haut, Color cb, Color ch, bool dedans = false, float d = 0.13f, Func<int, bool> trou = null)
    {
        int n = bas.Length;
        for (int i = 0; i < n; i++)
        {
            if (trou != null && trou(i)) continue; int k = (i + 1) % n; float x = 1f + R(r, -d, d), y = 1f + R(r, -d, d);
            Color B(float g) => Facettes.Nuance(cb, g); Color H(float g) => Facettes.Nuance(ch, g);
            if (dedans) { f.Tri(bas[i], haut[i], bas[k], B(x), H(x), B(x)); f.Tri(bas[k], haut[i], haut[k], B(y), H(y), H(y)); }
            else { f.Tri(bas[i], bas[k], haut[i], B(x), B(x), H(x)); f.Tri(bas[k], haut[k], haut[i], B(y), H(y), H(y)); }
        }
    }

    static void Deux(Facettes f, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc) { f.Tri(a, b, c, ca, cb, cc); f.Tri(a, c, b, ca, cc, cb); }

    /// <summary>Bave : un fil qui pend et sa goutte.</summary>
    static void Bave(Facettes f, Random r, Vector3 p, float l, float t, Color lueur)
    {
        var c = Vif(lueur, 0.75f, 0.32f); var b = p + Vector3.Down * l + new Vector3(R(r, -0.04f, 0.04f), 0, R(r, -0.04f, 0.04f)) * l;
        f.Tube(new[] { p + Vector3.Up * t, p.Lerp(b, 0.35f), p.Lerp(b, 0.86f), b + Vector3.Down * t * 1.2f, b + Vector3.Down * t * 2.4f }, new[] { t * 1.3f, t * 0.38f, t * 0.30f, t * 1.05f, 0f }, 3, c, r, 0.1f, 0.05f);
    }

    /// <summary>Plaie : une fente dans la chair, dont le fond luit.</summary>
    static void Fente(Facettes f, Random r, Vector3 p, Vector3 n, Vector3 u, float l, float t, Color lueur)
    {
        var v = n.Cross(u).Normalized(); var a = p + u * l; var b = p - u * l; var c = p + v * t * R(r, 0.7f, 1.2f); var d = p - v * t * R(r, 0.7f, 1.2f); p += n * t * 0.15f; var co = Vif(lueur, 1.7f, 0.85f); var bo = Lueur(Plaie, 0.06f);
        foreach (var (x, y) in new[] { (a, c), (c, b), (b, d), (d, a) }) f.TriDehors(p, x, y, p - n, co, bo, bo);
    }

    /// <summary>Lambeau de chair : une bande effilochée qui pend.</summary>
    static void Lambeau(Facettes f, Random r, Vector3 p, Vector3 v, Vector3 n, float l, float t, Color c)
    {
        var a = p + v * t; var b = p - v * t; var m = p + Vector3.Down * l * 0.55f + n * l * R(r, 0.02f, 0.22f) + v * t * R(r, -0.4f, 0.4f); var g = m + v * t * 0.6f; var d = m - v * t * 0.5f; var e = p + Vector3.Down * l + n * l * R(r, -0.08f, 0.16f);
        var s = Facettes.Nuance(c.Lerp(Plaie, 0.5f), 0.7f) with { A = 1 }; Deux(f, a, b, g, c, c, s); Deux(f, b, d, g, c, s, s); Deux(f, g, d, e, s, s, s);
    }

    /// <summary>
    /// Chapeau de géant : dôme bosselé, bord déchiré, et par-dessous de vraies lames, claires au pied et noires au bord.
    /// « ruine » : 0 sain, 1 crevé et presque éteint.
    /// </summary>
    static void Coiffe(Facettes f, Random r, Vector3 o, Vector3 axe, float t, Color teinte, float ruine, int lames)
    {
        const int n = 15; var b = Planete.Base(axe); float ph = R(r, 0, 6.28f); var l = new float[n]; var y = new float[n]; var bosse = new float[n];
        for (int i = 0; i < n; i++) { l[i] = t * R(r, 0.84f, 1.12f); y[i] = -t * R(r, 0.14f, 0.34f); bosse[i] = R(r, 0.85f, 1.15f); if (r.NextDouble() < 0.14 + 0.25 * ruine) { l[i] *= R(r, 0.62f, 0.80f); y[i] *= 0.35f; } }
        bool Creve(int i) => ruine > 0.3f && ((i * 7 + 3) % 15) < 15 * ruine * 0.42f;
        var peau = Peau.Lerp(teinte, 0.07f); if (ruine > 0) peau = peau.Lerp(new Color(0.25f, 0.205f, 0.175f), 0.7f * ruine); var pale = peau.Lerp(Chair, 0.55f);
        var som = o + axe * t * 0.34f; var A = Anneau(o, b, n, ph, i => t * 0.33f * bosse[i], i => t * 0.29f); var B = Anneau(o, b, n, ph, i => l[i] * 0.70f, i => t * 0.13f * bosse[i]); var C = Anneau(o, b, n, ph, i => l[i], i => y[i]); var D = Anneau(o, b, n, ph, i => l[i] * 0.94f, i => y[i] - t * 0.045f);
        var E = Anneau(o, b, n, ph, i => l[i] * 0.55f, i => -t * 0.045f); var F = Anneau(o, b, n, ph, i => t * 0.13f, i => -t * 0.02f); float vie = 1f - 0.6f * ruine;
        for (int i = 0; i < n; i++) if (!Creve(i)) f.Tri(A[i], A[(i + 1) % n], som, Nu(r, Facettes.Nuance(peau, 0.72f)));
        Bande(f, r, B, A, peau, Facettes.Nuance(peau, 0.8f), false, 0.16f, Creve); Bande(f, r, C, B, Lueur(pale, 0.03f), peau, false, 0.16f, Creve); Bande(f, r, D, C, Lueur(Plaie.Lerp(peau, 0.4f), 0.04f), pale);
        // Dessous : le fond entre les lames.
        Bande(f, r, D, E, peau, Vif(teinte, 0.75f, 0.30f * vie), true, 0.08f, Creve); Bande(f, r, E, F, Vif(teinte, 0.75f, 0.30f * vie), Vif(teinte, 1.9f, 0.95f * vie), true, 0.08f);
        for (int m = 0; m < lames; m++)
        {
            float s = (m + R(r, -0.2f, 0.2f)) * n / lames; s = (s % n + n) % n; int i = (int)s % n, k = (i + 1) % n; float u = s - (int)s; if (ruine > 0 && r.NextDouble() < 0.4 * ruine) continue;
            Vector3 I(Vector3[] a) => a[i].Lerp(a[k], u); var d1 = I(D); var e1 = I(E); var f1 = I(F); float chute = t * R(r, 0.10f, 0.17f) * (m % 2 == 0 ? 1f : 0.62f); var bas = e1.Lerp(f1, 0.25f) - axe * chute; var coin = d1.Lerp(e1, 0.35f) - axe * chute * 0.55f;
            Color cf = Vif(teinte, 1.75f, 0.9f * vie), cm = Vif(teinte, 1.15f, 0.55f * vie), cb = Vif(teinte, 0.55f, 0.14f * vie), cd = Lueur(peau, 0.02f);
            Deux(f, f1, e1, bas, cf, cm, cm); Deux(f, e1, coin, bas, cm, cb, cm); Deux(f, e1, d1, coin, cm, cd, cb);
        }
        // Croûtes sur le dessus, lambeaux et bave au bord.
        for (int i = 0; i < 9; i++) { int k = r.Next(n); if (Creve(k)) continue; var p = A[k].Lerp(B[(k + r.Next(2)) % n], R(r, 0.1f, 0.95f)); Croute(f, r, p - axe * t * 0.012f, axe, t * R(r, 0.035f, 0.075f), pale); }
        for (int i = 0; i < n; i++)
        {
            var hors = (C[i] - o); hors -= axe * hors.Dot(axe); hors = hors.Normalized(); var v = axe.Cross(hors).Normalized(); double x = r.NextDouble();
            if (x < 0.30) Lambeau(f, r, D[i], v, hors, t * R(r, 0.14f, 0.36f), t * R(r, 0.03f, 0.07f), pale); else if (x < 0.62 - 0.2 * ruine) Bave(f, r, D[i], t * R(r, 0.12f, 0.62f), Mathf.Min(0.035f, t * 0.012f), teinte);
        }
    }

    static void Croute(Facettes f, Random r, Vector3 p, Vector3 axe, float t, Color c)
    {
        var a = Anneau(p, Planete.Base(axe), 4, R(r, 0, 6), _ => t * R(r, 0.8f, 1.3f), _ => -t * 0.25f); var s = p + axe * t * R(r, 0.35f, 0.7f); for (int i = 0; i < 4; i++) f.Tri(a[i], a[(i + 1) % 4], s, Nu(r, c, 0.2f));
    }

    void Geant(Facettes dur, Facettes f, Random r, Foyer e)
    {
        float h = e.Taille; var o = e.Pied; float a = R(r, 0, 6.28f); var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var v = new Vector3(-u.Z, 0, u.X); float t = h * R(r, 0.40f, 0.52f), pli = R(r, 0.04f, 0.10f);
        Vector3 P(float y) => o + Vector3.Up * h * y + u * h * pli * Mathf.Sin(y * 4.4f) + v * h * 0.05f * Mathf.Sin(y * 7f);
        // Pied gonflé comme une outre, étranglé au-dessus, puis qui s'évase sous le chapeau.
        var ys = new[] { -0.04f, 0.03f, 0.11f, 0.20f, 0.31f, 0.50f, 0.70f, 0.83f }; var rs = new[] { 0.095f, 0.128f, 0.134f, 0.100f, 0.058f, 0.044f, 0.046f, 0.078f }; float gros = R(r, 0.85f, 1.15f);
        dur.Tube(ys.Select(P).ToArray(), rs.Select((x, i) => x * h * (i < 4 ? gros : 1f)).ToArray(), 9, Chair, r, 0.13f, 0.14f); var tete = P(0.83f); var axe = (P(0.83f) - P(0.66f)).Normalized().Lerp(Vector3.Up, 0.5f).Normalized();
        Coiffe(f, r, tete - axe * h * 0.015f, axe, t, e.Teinte, 0, (int)Mathf.Lerp(30, 46, Mathf.Clamp((h - 3f) / 5f, 0, 1)));
        // Plaies du pied : la chair a craqué en gonflant.
        for (int i = 0; i < 7; i++) { float y = R(r, 0.05f, 0.24f), b = i * 0.9f + R(r, 0, 0.5f), ray = (y < 0.15f ? 0.132f : 0.106f) * h * gros * 1.02f; var n = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); Fente(f, r, P(y) + n * ray, n, (Vector3.Up + n.Cross(Vector3.Up) * R(r, -0.3f, 0.3f)).Normalized(), h * R(r, 0.03f, 0.07f), h * R(r, 0.006f, 0.014f), e.Teinte); }
        // Reste du voile : une collerette en loques.
        var c0 = P(0.67f); for (int i = 0; i < 11; i++) { float b = i * Mathf.Tau / 11; var n = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); var w = new Vector3(-n.Z, 0, n.X); var p = c0 + n * h * 0.045f; var q = c0 + n * h * R(r, 0.085f, 0.12f) + Vector3.Down * h * 0.02f; var c = Nu(r, Chair); Deux(f, p - w * h * 0.014f, p + w * h * 0.014f, q + w * h * 0.03f, c, c, c); Deux(f, p - w * h * 0.014f, q + w * h * 0.03f, q - w * h * 0.03f, c, c, c); if (r.NextDouble() < 0.75) Lambeau(f, r, q, w, n, h * R(r, 0.04f, 0.15f), h * 0.026f, c); }
        // À son pied, ses petits, et les fils qui le nourrissent.
        for (int i = 0; i < 4; i++) { float b = R(r, 0, 6.28f), l = h * R(r, 0.17f, 0.26f); var q = new Vector2(o.X + Mathf.Cos(b) * l, o.Z + Mathf.Sin(b) * l); Oeuf(f, r, new Vector3(q.X, Sol(q, o.Y), q.Y), h * R(r, 0.035f, 0.075f), e.Teinte); }
        Fils(f, r, o, h * 0.55f, e.Teinte, 0.6f, false);
    }

    /// <summary>Un vieux géant abattu : souche éclatée, tronc couché, chapeau crevé posé sur la tranche, et tout ce qui le mange.</summary>
    void Pourri(Facettes dur, Facettes f, Random r, Foyer e)
    {
        float h = e.Taille, a = 0, mieux = -9f; var o = new Vector2(e.Pied.X, e.Pied.Z); for (int i = 0; i < 12; i++) { float b = i * 0.5236f, m = 9f; for (int k = 1; k < 5; k++) m = Mathf.Min(m, Libre(o + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * h * 0.27f * k)); if (m > mieux) { mieux = m; a = b; } }
        var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var v = new Vector3(-u.Z, 0, u.X); var noir = Chair.Lerp(new Color(0.25f, 0.20f, 0.165f), 0.7f); Vector3 Au(float s, float y, float l = 0) { var p = e.Pied + u * s * h + v * l * h; p.Y = Sol(new Vector2(p.X, p.Z), e.Pied.Y) + y * h; return p; }
        // La souche, ouverte en couronne de pointes.
        var b0 = Basis.Identity; float ray = 0.12f * h; var S0 = Anneau(e.Pied, b0, 10, 0, _ => ray * 1.05f, _ => -0.04f * h); var S1 = Anneau(e.Pied, b0, 10, 0.3f, _ => ray * R(r, 1f, 1.2f), _ => 0.07f * h); var S2 = Anneau(e.Pied, b0, 10, 0.6f, _ => ray * R(r, 0.72f, 0.95f), i => h * (i % 2 == 0 ? R(r, 0.17f, 0.34f) : R(r, 0.09f, 0.15f))); var S3 = Anneau(e.Pied, b0, 10, 0.6f, _ => ray * 0.45f, _ => 0.05f * h);
        Bande(dur, r, S0, S1, noir, noir); Bande(dur, r, S1, S2, noir, Plaie.Lerp(noir, 0.4f)); Bande(f, r, S3, S2, Vif(e.Teinte, 1.1f, 0.5f), Plaie.Lerp(noir, 0.3f), true); for (int i = 0; i < 10; i++) f.Tri(S3[i], e.Pied + Vector3.Up * 0.03f * h, S3[(i + 1) % 10], Vif(e.Teinte, 1.5f, 0.75f));
        // Le tronc, cassé net, qui s'est creusé en séchant.
        var tr = new[] { Au(0.15f, 0.12f), Au(0.32f, 0.085f, 0.02f), Au(0.52f, 0.055f, 0.05f), Au(0.72f, 0.06f, 0.05f), Au(0.86f, 0.10f, 0.04f) }; dur.Tube(tr, new[] { 0.082f * h, 0.070f * h, 0.058f * h, 0.052f * h, 0.06f * h }, 8, noir, r, 0.22f, 0.18f);
        for (int i = 0; i < 8; i++) { var p = tr[0]; float b = i * 0.785f; var n = v * Mathf.Cos(b) + Vector3.Up * Mathf.Sin(b); var w = (v * -Mathf.Sin(b) + Vector3.Up * Mathf.Cos(b)); var q = p + n * 0.07f * h; Deux(f, q - w * 0.03f * h, q + w * 0.03f * h, q - u * h * R(r, 0.05f, 0.14f) + n * 0.02f * h, noir, noir, Plaie); }
        // Le chapeau, sur la tranche : on voit dans ses lames.
        float t = h * 0.44f; var axe = (u * 0.80f + Vector3.Up * 0.50f + v * 0.25f).Normalized(); var ce = Au(0.92f, 0); ce.Y += t * 0.62f; Coiffe(f, r, ce, axe, t, e.Teinte, 0.5f, 34);
        // Des côtes de bête prises dessous.
        for (int i = 0; i < 6; i++) { var p = Au(0.40f + i * 0.055f, -0.01f, -0.16f - 0.01f * i); float l = h * (0.17f - 0.012f * Mathf.Abs(i - 2)); f.Tube(new[] { p, p + Vector3.Up * l * 0.8f - v * l * 0.25f, p + Vector3.Up * l * 1.1f + v * l * 0.35f, p + Vector3.Up * l * 0.8f + v * l * 0.85f }, new[] { 0.034f, 0.030f, 0.022f, 0f }, 4, Nu(r, Os), r, 0.1f); }
        for (int i = 0; i < 9; i++) { var p = Au(R(r, 0.15f, 0.9f), 0.07f, R(r, -0.05f, 0.05f)); Oeuf(f, r, p, h * R(r, 0.014f, 0.034f), e.Teinte); }
        Fils(f, r, Au(0.45f, 0), h * 0.75f, e.Teinte, 0.75f, false);
    }

    /// <summary>Œuf de champignon : une outre à demi enfouie, fendue sur sa lueur.</summary>
    static void Oeuf(Facettes f, Random r, Vector3 p, float t, Color teinte)
    {
        const int n = 7; var axe = (Vector3.Up + new Vector3(R(r, -0.3f, 0.3f), 0, R(r, -0.3f, 0.3f))).Normalized(); var b = Planete.Base(axe); float ph = R(r, 0, 6); var pale = Nu(r, Chair, 0.2f); float h = t * R(r, 1.5f, 2.3f); bool fendu = r.NextDouble() < 0.7;
        var A = Anneau(p, b, n, ph, _ => t * 0.8f, _ => -t * 0.3f); var B = Anneau(p, b, n, ph, _ => t * R(r, 0.95f, 1.12f), _ => h * 0.36f); var C = Anneau(p, b, n, ph, i => t * R(r, 0.55f, 0.72f), i => h * (fendu && i % 2 == 0 ? R(r, 0.85f, 1.05f) : 0.76f));
        Bande(f, r, A, B, Facettes.Nuance(pale, 0.65f), pale); Bande(f, r, B, C, pale, Lueur(Plaie.Lerp(pale, 0.3f), 0.08f)); var fond = p + axe * h * (fendu ? 0.42f : 0.95f); var c = fendu ? Vif(teinte, 1.9f, 0.95f) : Vif(teinte, 0.5f, 0.10f);
        for (int i = 0; i < n; i++) f.Tri(C[i], C[(i + 1) % n], fond, Lueur(Plaie, 0.1f), Lueur(Plaie, 0.1f), c);
        if (fendu && t > 0.12f) Bave(f, r, C[0], h * 0.6f, 0.014f, teinte);
    }

    void Couvee(Facettes f, Random r, Foyer e)
    {
        int n = 9; for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f + R(r, -0.4f, 0.4f), l = 0.85f * e.Taille * Mathf.Sqrt((i + 0.2f) / n); var q = new Vector2(e.Pied.X + Mathf.Cos(a) * l, e.Pied.Z + Mathf.Sin(a) * l); if (Libre(q) < 0.2f) continue; var p = new Vector3(q.X, Sol(q, e.Pied.Y), q.Y); float t = e.Taille * Mathf.Lerp(0.30f, 0.10f, i / (float)n) * R(r, 0.8f, 1.2f);
            // L'un d'eux est éclos : un chapeau mou, encore plié, sur un pied trop fin.
            if (i is 1 or 4) { float h = e.Taille * R(r, 0.8f, 1.15f); var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Oeuf(f, r, p, t * 0.8f, e.Teinte); var tete = p + Vector3.Up * h + u * h * 0.22f; f.Tube(new[] { p, p + Vector3.Up * h * 0.5f - u * h * 0.05f, tete }, new[] { h * 0.06f, h * 0.035f, h * 0.045f }, 5, Chair, r, 0.15f); Coiffe(f, r, tete, (Vector3.Up + u * 0.55f).Normalized(), h * 0.36f, e.Teinte, 0, 13); }
            else Oeuf(f, r, p, t, e.Teinte);
        }
        Fils(f, r, e.Pied, 1.5f * e.Taille, e.Teinte, 0.6f, false);
    }

    /// <summary>Grappe de cloches pendues à leurs cordons, gueule en bas ; la chair n'est claire qu'au fond de la gorge.</summary>
    void Cloches(Facettes f, Random r, Foyer e)
    {
        int n = e.Taille > 1.4f ? 4 : 5; for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f + R(r, 0, 1), l = i == 0 ? 0 : e.Taille * R(r, 0.55f, 1.2f), t = e.Taille * (i == 0 ? 1f : R(r, 0.35f, 0.7f)); var q = new Vector2(e.Pied.X + Mathf.Cos(a) * l, e.Pied.Z + Mathf.Sin(a) * l); if (!M.Lit(q, out var c) || c.W < 0.25f) continue;
            float v = M.Plafond(q, c) + 1.1f, y = i == 0 ? e.P.Y : Mathf.Lerp(e.P.Y, v, R(r, 0.12f, 0.6f)); if (v - y < t * 1.4f) continue; Cloche(f, r, new Vector3(q.X, v, q.Y), y, t, e.Teinte);
        }
    }

    static void Cloche(Facettes f, Random r, Vector3 haut, float bas, float t, Color teinte)
    {
        const int n = 9; var axe = (Vector3.Up + new Vector3(R(r, -0.16f, 0.16f), 0, R(r, -0.16f, 0.16f))).Normalized(); var b = Planete.Base(axe); float ph = R(r, 0, 6), h = t * 1.15f, l = t * 0.42f; var g = new Vector3(haut.X, bas, haut.Z); var cou = g + axe * h; var peau = Peau.Lerp(teinte, 0.10f);
        f.Tube(new[] { haut, haut + Vector3.Down * 0.9f, haut.Lerp(cou, 0.55f) + new Vector3(R(r, -0.1f, 0.1f), 0, R(r, -0.1f, 0.1f)) * t, cou }, new[] { t * 0.16f + 0.05f, t * 0.05f + 0.015f, t * 0.035f + 0.012f, t * 0.06f }, 4, Facettes.Nuance(Chair, 0.75f), r, 0.2f);
        float[] ev = new float[n]; for (int i = 0; i < n; i++) ev[i] = R(r, 0.9f, 1.28f); bool Trou(int i) => i == n - 1 && t > 0.7f;
        var A = Anneau(g, b, n, ph, _ => l * 0.52f, _ => h * 0.90f); var B = Anneau(g, b, n, ph, i => l * 0.98f, _ => h * 0.58f); var C = Anneau(g, b, n, ph, i => l * 0.80f, _ => h * 0.24f); var D = Anneau(g, b, n, ph, i => l * 1.18f * ev[i], i => -h * 0.10f * (ev[i] - 0.8f) * 3f);
        for (int i = 0; i < n; i++) f.Tri(A[i], A[(i + 1) % n], cou, Nu(r, peau));
        Bande(f, r, B, A, Vif(peau.Lerp(teinte, 0.35f), 1f, 0.16f), Vif(peau, 0.9f, 0.05f)); Bande(f, r, C, B, peau, Vif(peau.Lerp(teinte, 0.35f), 1f, 0.16f), false, 0.13f, Trou); Bande(f, r, D, C, peau.Lerp(Chair, 0.45f), peau, false, 0.13f, Trou);
        // Le dedans : gorge claire, lames debout, et une langue qui goutte.
        Bande(f, r, D, C, Lueur(peau.Lerp(Plaie, 0.6f), 0.05f), Vif(teinte, 0.8f, 0.35f), true, 0.08f, Trou); Bande(f, r, C, B, Vif(teinte, 0.8f, 0.35f), Vif(teinte, 1.6f, 0.8f), true, 0.08f, Trou); var fond = g + axe * h * 0.62f; for (int i = 0; i < n; i++) f.Tri(B[(i + 1) % n], B[i], fond, Vif(teinte, 1.9f, 0.95f));
        for (int i = 0; i < n; i++) { var x = B[i].Lerp(fond, 0.62f); var w = C[i].Lerp(g + axe * h * 0.2f, 0.45f); Deux(f, B[i], C[i], x, Vif(teinte, 1.5f, 0.75f), Vif(teinte, 0.7f, 0.25f), Vif(teinte, 1.8f, 0.9f)); Deux(f, x, C[i], w, Vif(teinte, 1.8f, 0.9f), Vif(teinte, 0.7f, 0.25f), Vif(teinte, 0.8f, 0.3f)); }
        f.Tube(new[] { fond, g + axe * h * 0.1f, g - axe * h * 0.16f, g - axe * h * 0.30f }, new[] { l * 0.12f, l * 0.10f, l * 0.17f, 0f }, 4, Vif(teinte.Lerp(Plaie, 0.35f), 1.2f, 0.5f), r, 0.15f); Bave(f, r, g - axe * h * 0.26f, h * R(r, 0.3f, 1.1f), Mathf.Min(0.02f, t * 0.018f), teinte);
        for (int i = 0; i < n; i += 2) if (r.NextDouble() < 0.6) { var hors = (D[i] - g).Normalized(); Lambeau(f, r, D[i], axe.Cross(hors).Normalized(), hors, h * R(r, 0.12f, 0.35f), l * 0.14f, peau.Lerp(Chair, 0.45f)); }
    }

    /// <summary>Étagères : demi-disques charnus étagés sur la roche, lames dessous, lueur du côté de la paroi.</summary>
    void Etageres(Facettes f, Random r, Foyer e)
    {
        var v = new Vector3(-e.Vers.Z, 0, e.Vers.X); M.Lit(new Vector2(e.P.X, e.P.Z), out var cp); float bas = cp.F + 0.25f, haut = cp.F + cp.H * 0.75f, x = R(r, -0.4f, 0.4f), y = Mathf.Max(bas + 0.3f, e.Pied.Y - 0.9f * e.Taille);
        void Un(float x, float y, float t) { var c = e.P + v * x * e.Taille; if (y < bas || y > haut || !Paroi(new Vector2(c.X, c.Z), y, out var p, out var m)) return;
            // La roche maillée, elle, n'est pas tout à fait où le dit la formule : on la touche. Rien à toucher : rien n'y pousse.
            var o = p + m * 1.6f; if (_ici != null) { float l = _ici.Frappe(o, -m, 4f, out var n); if (l < 0) { if (_ici.Frappe(p + m * 0.6f, -m, 3f, out n) is var l2 && l2 < 0) return; else l = l2 + 1f; } p = o - m * l; if (new Vector3(n.X, 0, n.Z) is var h && h.Length() > 0.4f) m = h.Normalized(); }
            Etagere(f, r, p - m * (0.05f + 0.16f * t), m, t, e.Teinte);
        }
        // Des paquets : une grande, vieille, et les siennes qui se chevauchent dessous et de côté ; de la roche nue entre deux.
        for (int i = 0; i < (e.Taille > 1.3f ? 4 : 3); i++)
        {
            float t = e.Taille * R(r, 0.55f, 1.05f) * (i == 1 ? 1.15f : 0.8f); Un(x, y, t); int k = r.Next(2, 5); for (int j = 0; j < k; j++) { float c = r.NextDouble() < 0.5 ? 1 : -1; Un(x + c * t / e.Taille * R(r, 0.3f, 0.95f), y - t * R(r, 0.10f, 0.55f), t * R(r, 0.22f, 0.55f)); }
            y += t * R(r, 0.7f, 1.5f); x = Mathf.Clamp(x + R(r, -1f, 1f), -1.2f, 1.2f);
        }
    }

    static void Etagere(Facettes f, Random r, Vector3 p, Vector3 n, float t, Color teinte)
    {
        const int k = 8; var v = Vector3.Up.Cross(n).Normalized(); var bord = new Vector3[k + 1]; var mi = new Vector3[k + 1]; var sous = new Vector3[k + 1]; var peau = Nu(r, Peau.Lerp(teinte, 0.06f), 0.2f); var bande = peau.Lerp(Chair, 0.5f); float pente = R(r, 0.04f, 0.42f), devers = R(r, -0.22f, 0.22f); var onde = new float[k + 1]; for (int i = 0; i <= k; i++) onde[i] = R(r, -0.07f, 0.07f);
        for (int i = 0; i <= k; i++) { float a = Mathf.Lerp(-1.75f, 1.75f, i / (float)k), l = t * R(r, 0.86f, 1.1f) * (r.NextDouble() < 0.12 ? 0.72f : 1f); var u = n * Mathf.Cos(a) + v * Mathf.Sin(a) * 1.12f + Vector3.Up * (devers * Mathf.Sin(a) + onde[i]); bord[i] = p + u * l - Vector3.Up * t * pente; mi[i] = p + u * l * 0.6f + Vector3.Up * t * (0.10f + R(r, -0.02f, 0.03f)); sous[i] = p + u * l * 0.90f - Vector3.Up * t * (pente + 0.085f); }
        var som = p + Vector3.Up * t * 0.19f; var creux = p - Vector3.Up * t * 0.26f; Color coeur = Vif(teinte, 1.8f, 0.92f), moyen = Vif(teinte, 0.9f, 0.42f), fin = Lueur(peau, 0.04f), lisere = Lueur(bande, 0.09f);
        for (int i = 0; i < k; i++)
        {
            float x = R(r, 0.86f, 1.14f); Color Q(Color c) => Facettes.Nuance(c, x); f.TriDehors(som, mi[i], mi[i + 1], creux, Q(Facettes.Nuance(peau, 0.75f))); f.TriDehors(mi[i], bord[i], bord[i + 1], creux, Q(peau), Q(lisere), Q(lisere)); f.TriDehors(mi[i], bord[i + 1], mi[i + 1], creux, Q(peau), Q(lisere), Q(peau));
            f.TriDehors(bord[i], sous[i], sous[i + 1], som, Q(lisere), fin, fin); f.TriDehors(bord[i], sous[i + 1], bord[i + 1], som, Q(lisere), fin, Q(lisere)); f.TriDehors(sous[i], creux, sous[i + 1], som, fin, coeur, fin);
        }
        // Deux lames par pan.
        for (int i = 0; i < k * 2; i++) { var a = sous[i / 2].Lerp(sous[i / 2 + 1], i % 2 * 0.5f + 0.25f); var m = a.Lerp(creux, 0.5f) - Vector3.Up * t * 0.10f; Deux(f, a, creux, m, fin, coeur, moyen); Deux(f, creux, creux - Vector3.Up * t * 0.07f, m, coeur, coeur, moyen); }
        for (int i = 1; i < k; i++) if (r.NextDouble() < 0.22) Bave(f, r, sous[i], t * R(r, 0.2f, 0.9f), 0.012f, teinte);
    }

    /// <summary>Langues : des doigts de chair dressés, fendus, clairs au creux et noirs au bout.</summary>
    void Langues(Facettes f, Random r, Foyer e)
    {
        int n = 13; for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f + R(r, -0.4f, 0.4f), l = 0.75f * e.Taille * Mathf.Sqrt((i + 0.1f) / n), h = e.Taille * Mathf.Lerp(1.35f, 0.45f, i / (float)n) * R(r, 0.75f, 1.2f); var q = new Vector2(e.Pied.X + Mathf.Cos(a) * l, e.Pied.Z + Mathf.Sin(a) * l); if (Libre(q) < 0.15f) continue;
            var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Langue(f, r, new Vector3(q.X, Sol(q, e.Pied.Y) - 0.06f, q.Y), u.Rotated(Vector3.Up, R(r, -0.7f, 0.7f)), h, h * R(r, 0.10f, 0.15f), e.Teinte, h > 0.7f ? 1 : 0);
        }
        Fils(f, r, e.Pied, 1.4f * e.Taille, e.Teinte, 0.55f, false);
    }

    static void Langue(Facettes f, Random r, Vector3 p, Vector3 u, float h, float t, Color teinte, int branche)
    {
        // Section en losange : dos, deux bords, un sillon devant (côté u) qui garde la lueur.
        const int n = 6; var v = new Vector3(-u.Z, 0, u.X); float boucle = R(r, 0.5f, 1.5f), tord = R(r, -0.3f, 0.3f); var dos = Peau.Lerp(Plaie, R(r, 0.25f, 0.6f)); Vector3 c = p, d = Vector3.Up; Vector3[] a0 = null; float g0 = 0;
        for (int i = 0; i <= n; i++)
        {
            float s = i / (float)n, w = t * (0.75f + 0.75f * Mathf.Sin(Mathf.Min(1f, s * 1.25f) * 2.4f)) * (i == n ? 0.08f : 1f); var av = u.Rotated(Vector3.Up, tord * s); var dir = (Vector3.Up + av * (boucle * s * s * 1.6f - 0.12f)).Normalized(); var cote = (v.Rotated(Vector3.Up, tord * s)); var face = cote.Cross(dir).Normalized(); if (face.Dot(av) < 0) face = -face;
            var a = new[] { c - face * w * 0.42f, c + cote * w + face * w * 0.12f, c + face * w * 0.02f, c - cote * w + face * w * 0.12f }; float g = 1f - s; Color S(float x) => Vif(teinte.Lerp(Plaie, 0.55f * (1f - x)), Mathf.Lerp(0.5f, 1.8f, x * x), 0.9f * x * x); Color B(float x) => Lueur(dos.Lerp(Chair, 0.25f), 0.10f * x);
            if (a0 != null)
            {
                float z = R(r, 0.85f, 1.15f); var dc = Facettes.Nuance(dos, z * Mathf.Lerp(0.55f, 1f, g)); var m = c - dir * h / n * 0.5f; void Pan(int x, int y, Color c0, Color c1, Color k0, Color k1, Vector3 dedans) { f.TriDehors(a0[x], a0[y], a[x], dedans, c0, k0, c1); f.TriDehors(a0[y], a[y], a[x], dedans, k0, k1, c1); }
                Pan(0, 1, dc, dc, B(g0), B(g), m); Pan(0, 3, dc, dc, B(g0), B(g), m); Pan(2, 1, S(g0), S(g), B(g0), B(g), m - face * w * 2f); Pan(2, 3, S(g0), S(g), B(g0), B(g), m - face * w * 2f);
            }
            if (branche > 0 && i == 3) Langue(f, r, c, (av + cote * (r.NextDouble() < 0.5 ? 1.3f : -1.3f)).Normalized(), h * 0.42f, t * 0.55f, teinte, 0);
            a0 = a; g0 = g; c += dir * h / n;
        }
    }

    /// <summary>Fils au sol : des veines qui rampent et se divisent, claires au cœur ; avec « os », ce qu'elles digèrent.</summary>
    void Fils(Facettes f, Random r, Vector3 o, float rayon, Color teinte, float force, bool os)
    {
        // Une teinte chaude vire vite à la paille : elle brunit, et n'éclaire presque plus qu'au cœur.
        float chaud = Mathf.Clamp((teinte.R - teinte.B) * 6f, 0, 1); var terni = teinte.Lerp(new Color(0.105f, 0.085f, 0.055f), 0.86f * chaud); float vif = Mathf.Lerp(1.35f, 1f, chaud), braise = 1f - 0.62f * chaud, fin = 1f - 0.45f * chaud;
        void Veine(Vector2 q, float a, float s, float t, int gen)
        {
            const int n = 6; float pas = (rayon - s) / n * R(r, 0.55f, 1f); if (pas < 0.07f) return; Vector3 c0 = default, g0 = default, d0 = default; Color k0 = default;
            for (int i = 0; i <= n; i++)
            {
                float y = Sol(q, -1e6f); if (y < -1e5f) return; float x = Mathf.Clamp(s / rayon, 0, 1), l = t * Mathf.Sqrt(1f - x) * (1f - 0.7f * i / n) + 0.003f; l *= fin; var c = new Vector3(q.X, y + 0.025f - 0.010f * chaud, q.Y); var v = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                var k = Vif(terni, vif, 1f).Lerp(new Color(0.30f, 0.27f, 0.24f) * (1f - 0.68f * chaud), Bruit.Lisse(0.35f, 1f, x)) with { A = 1f - braise * force * 0.72f * (1f - x) * (0.35f + 0.65f * (1f - x)) }; var g = c + v * l + Vector3.Down * 0.035f; var d = c - v * l + Vector3.Down * 0.035f; c += Vector3.Up * l * 0.3f;
                if (i > 0) { var kb = Facettes.Nuance(k, 0.8f); var b0 = Facettes.Nuance(k0, 0.8f); f.Tri(c0, c, g0, k0, k, b0); f.Tri(g0, c, g, b0, k, kb); f.Tri(c0, d0, c, k0, b0, k); f.Tri(d0, d, c, b0, kb, k); }
                if (gen < 2 && i > 0 && i < n && r.NextDouble() < 0.72) Veine(q, a + (r.NextDouble() < 0.5 ? 1 : -1) * R(r, 0.4f, 1.3f), s, t * 0.72f, gen + 1);
                c0 = c; g0 = g; d0 = d; k0 = k; a += R(r, -0.55f, 0.55f); q += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * pas; s += pas;
            }
        }
        int m = os ? 9 : 6; float ph = R(r, 0, 6.28f); var ce = new Vector2(o.X, o.Z); for (int i = 0; i < m; i++) Veine(ce, ph + i * Mathf.Tau / m + R(r, -0.25f, 0.25f), 0.02f, os ? 0.017f + 0.0025f * rayon : 0.017f, os ? 0 : 1);
        if (!os) return;
        // Un nœud de chair au milieu, des fils dressés, des os à demi bus.
        for (int i = 0; i < 26; i++) { float a = R(r, 0, 6.28f), l = rayon * 0.62f * Mathf.Sqrt(R(r, 0, 1)); var q = ce + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l; if (Libre(q) < 0.1f) continue; var p = new Vector3(q.X, Sol(q, o.Y), q.Y); float h = R(r, 0.10f, 0.42f) * (1.2f - l / rayon); var b = p + Vector3.Up * h + new Vector3(R(r, -0.4f, 0.4f), 0, R(r, -0.4f, 0.4f)) * h; f.Tube(new[] { p, p.Lerp(b, 0.6f) + new Vector3(R(r, -0.03f, 0.03f), 0, 0), b, b + Vector3.Up * 0.03f }, new[] { 0.006f, 0.004f, 0.010f, 0f }, 3, Vif(terni, 1.1f * vif, 0.55f * braise * force * (1.1f - l / rayon)), r, 0.1f, 0.05f); }
        if (Libre(ce) > 0.4f && r.NextDouble() < 0.75)
        {
            float a = R(r, 0, 6.28f), t = Mathf.Clamp(rayon * 0.26f, 0.35f, 0.95f); var b = new Basis(Vector3.Up, a); var p = new Vector3(ce.X, o.Y, ce.Y); var lit = new Facettes();
            if (r.NextDouble() < 0.6) lit.Ajoute(Modeles.Carcasse(r.Next(900), t), new Transform3D(b * new Basis(Vector3.Back, R(r, 0.5f, 1.2f)), p + Vector3.Down * t * 0.35f)); else lit.Ajoute(Modeles.Crane(r.Next(900)), new Transform3D((b * new Basis(Vector3.Back, R(r, -0.5f, 0.5f))).Scaled(Vector3.One * t * 1.7f), p + Vector3.Down * 0.05f));
            // Au ras du sol, l'os est pris dans les fils et se met à luire.
            for (int i = 0; i < lit.V.Count; i += 3) { Color K(int j) { var c = lit.C[i + j]; float y = Mathf.Clamp(1f - (lit.V[i + j].Y - o.Y) / (t * 0.45f), 0, 1); return (c * 0.72f).Lerp(teinte, 0.55f * y) with { A = 1f - 0.22f * y * force }; } f.Tri(lit.V[i], lit.V[i + 1], lit.V[i + 2], K(0), K(1), K(2)); }
        }
    }

    /// <summary>Spores qui tombent de p, dans un rayon et sur une hauteur donnés ; tout le mouvement est dans le shader.</summary>
    void Spores(Piece piece, Vector3 p, float rayon, float chute, int n, Color teinte, Random r)
    {
        var o = M.Plan.De(new Vector2(p.X, p.Z)) * (Pl.Rayon + p.Y); var c = Vif(teinte, 1.5f, 0);
        for (int i = 0; i < n; i++)
        {
            float g = (float)r.NextDouble(), t = R(r, 0.012f, 0.026f), v = R(r, 0.10f, 0.32f); for (int k = 0; k < 3; k++) { piece.SV.Add(o); piece.SC.Add(c with { A = g }); piece.SU.Add(k == 0 ? new Vector2(-1.75f, -1) : k == 1 ? new Vector2(0, 2) : new Vector2(1.75f, -1)); piece.SL.Add(chute); piece.SL.Add(rayon); piece.SL.Add(v); piece.SL.Add(t); }
        }
    }
}
