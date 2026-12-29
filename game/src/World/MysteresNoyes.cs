using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

public partial class ModeleMystere
{
    /// <summary>Ce qui se répète et bouge : un maillage, ses places, son shader. « Pose » : chacun suit le relief du fond.</summary>
    public record Semis(Facettes F, List<Transform3D> T, string Matiere, bool Pose);
    /// <summary>Une statue à part, qui peut se tourner. « Regarde » : elle le fait, quand on ne la voit pas.</summary>
    public record Figure(ModeleMystere M, Vector3 Pied, float Cap, bool Regarde);

    public List<Semis> Semes; public List<Figure> Figures;
    /// <summary>Chair qui respire (vivant.gdshader) : l'alpha du sommet dit de combien il suit le souffle.</summary>
    public Facettes Vif;
}

/// <summary>Quatre autres lieux du large. Aucun n'est tout à fait mort.</summary>
public static partial class Mysteres
{
    public static bool Noye(GenreMystere g) => g >= GenreMystere.CouveeNoyee;

    // ---------- La carcasse habitée ----------

    /// <summary>Une bête de trente mètres, ouverte au flanc. Ce qui la mange y vit, et se retire quand on approche.</summary>
    static void Carcasse(ModeleMystere m, Random rng)
    {
        int g = rng.Next(9999); float cote = rng.Oui(0.5f) ? 1 : -1; var f = m.Solide;
        var peau = rng.Un(C(0.30f, 0.33f, 0.35f), C(0.33f, 0.30f, 0.30f), C(0.27f, 0.31f, 0.29f)); var ventre = C(0.55f, 0.52f, 0.45f); var chair = C(0.56f, 0.19f, 0.15f); var graisse = C(0.66f, 0.55f, 0.43f); var os = C(0.70f, 0.65f, 0.54f);
        Vector3 P(float x, float y, float z) => V(x * cote, y, z);
        var v = new Volume { Graine = g, Relief = 0.24f, Frequence = 0.42f, Fond = -4f }; var plaie = new Volume { Fond = -99, Graine = g, Relief = 0.24f, Frequence = 0.42f };
        void Creuse(Vector3 c, Vector3 r, float k) { v.Ellipse(c, r, k, creuse: true); plaie.Ellipse(c, r, 0.2f); }
        // Le tronc, affaissé sur la vase, et la queue qui se tord.
        v.Ellipse(P(0, 2.6f, -2.5f), V(4.4f, 3.9f, 7.5f), 1.5f).Ellipse(P(0, 2.9f, 4.2f), V(4.2f, 4.1f, 5.4f), 1.6f);
        v.Chemin(1.2f, 0, (P(0, 2.4f, -8f), 2.7f), (P(-1.2f, 1.5f, -12.5f), 1.75f), (P(-4.2f, 1.0f, -16.2f), 1.05f), (P(-7.6f, 0.9f, -17.8f), 0.6f));
        v.Ellipse(P(-9.4f, 1.0f, -16.6f), V(1.0f, 0.26f, 2.5f), 0.5f, 0, new Basis(Vector3.Up, 0.5f * cote)).Ellipse(P(-9.0f, 0.9f, -19.4f), V(1.0f, 0.26f, 2.4f), 0.5f, 0, new Basis(Vector3.Up, -0.7f * cote));
        // La tête, gueule béante : la mâchoire du bas s'est décrochée.
        v.Ellipse(P(0, 3.0f, 9.6f), V(3.0f, 2.8f, 4.0f), 1.4f).Chemin(0.9f, 0, (P(0, 3.6f, 11f), 2.2f), (P(0.3f, 3.5f, 14.5f), 1.45f), (P(0.5f, 3.0f, 18f), 0.85f));
        v.Chemin(0.7f, 0, (P(-0.6f, 1.3f, 9.5f), 1.6f), (P(-1.9f, 0.3f, 13.5f), 1.05f), (P(-2.7f, 0.2f, 16.8f), 0.6f));
        v.Ellipse(P(-4.9f, 0.9f, 5.8f), V(3.2f, 0.4f, 1.3f), 0.6f, 0, new Basis(Vector3.Up, 0.5f * cote)).Ellipse(P(4.6f, 0.4f, 7.2f), V(2.8f, 0.4f, 1.2f), 0.6f, 0, new Basis(Vector3.Up, -0.7f * cote));
        // Ouverte : le flanc, puis tout ce qu'il y avait derrière ; deux trous de sortie, l'œil, la gorge.
        Creuse(P(0.2f, 3.0f, 1f), V(3.3f, 2.9f, 7.6f), 0.25f); Creuse(P(4.4f, 4.0f, 1.2f), V(3.6f, 3.3f, 5.2f), 0.35f); Creuse(P(-1.4f, 6.4f, -4.2f), V(1.0f, 1.6f, 1.4f), 0.3f); Creuse(P(-3.9f, 3.3f, 3.0f), V(1.4f, 0.8f, 1.0f), 0.3f);
        Creuse(P(-0.6f, 2.3f, 12.6f), V(1.15f, 1.1f, 4.6f), 0.35f);
        for (int s = -1; s <= 1; s += 2) Creuse(P(s * 2.5f, 3.9f, 10.8f), V(0.75f, 0.62f, 0.85f), 0.2f);
        int de = f.V.Count;
        v.Taille(0.42f, 3400).Verse(f, (p, n) =>
        {
            float b = Bruit3(p * 0.55f, g + 2), b2 = Bruit3(p * 1.9f, g + 3), dp = plaie.D(p);
            // Du dehors au dedans : cuir, liseré de graisse pâle, viande.
            if (dp < 0.10f) return Nu(Fondu(chair, C(0.24f, 0.10f, 0.10f), Mathf.Clamp(0.40f - 0.3f * n.Y + 0.5f * b, 0, 1)), (0.72f + 0.35f * b2) * rng.R(0.9f, 1.1f)) with { A = 0.55f };
            var c = Fondu(peau, ventre, Lisse(2.4f, 0.6f, p.Y + b)); c = Fondu(c, graisse, 0.85f * Lisse(0.75f, 0.15f, dp + 0.25f * b2));
            // Plaques de cuir parti, gris de vase sur le dos.
            c = Fondu(c, C(0.50f, 0.36f, 0.31f), 0.7f * Lisse(0.30f, 0.55f, b)); c = Fondu(c, C(0.36f, 0.36f, 0.31f), 0.55f * Lisse(0.6f, 0.95f, n.Y + 0.3f * b2));
            return Nu(c, (0.62f + 0.45f * Mathf.Max(n.Y, 0) + 0.14f * b2) * rng.R(0.92f, 1.08f));
        });
        int fin = f.V.Count;
        // La couture qui tenait la tête : ce n'était pas la sienne.
        Couture(m, de, fin, P(0, 3.0f, 7.6f), V(0, 0.12f, 1), 9f, Fil, 0.17f, 40, 0, Mathf.Tau, 6f);
        // Côtes : elles repassent devant la plaie. Quelques-unes ont cédé.
        for (int i = 0; i < 9; i++)
        {
            float z = -4.4f + i * 1.35f, e = 1 - Mathf.Pow((z - 1f) / 8.4f, 2) * 0.35f; bool cassee = rng.Oui(0.33f); int n = cassee ? rng.Next(3, 5) : 7; var c = new List<Vector3>();
            for (int k = 0; k < n; k++) { float a = Mathf.Lerp(1.75f, -1.0f, k / 6f); c.Add(P(Mathf.Cos(a) * 4.35f * e, 2.9f + Mathf.Sin(a) * 4.0f * e, z + 0.35f * Mathf.Sin(a * 2) + rng.R(-0.1f, 0.1f))); }
            Tube(f, rng, c, Rayons(n, t => (cassee && t > 0.9f ? 0.05f : 0.24f - 0.08f * t) * e), 6, Nu(os, rng.R(0.8f, 1.05f)), 0.10f, (p, nn, cc) => Fondu(cc, chair, 0.6f * Lisse(0.25f, 0.6f, Bruit3(p * 1.1f, g + 8))));
        }
        // Fanons ou dents : on ne sait pas trop.
        for (int i = 0; i < 15; i++) { float t = i / 14f, z = Mathf.Lerp(11.5f, 17.6f, t); foreach (int s in new[] { -1, 1 }) { var p = P(0.4f * t + s * Mathf.Lerp(1.5f, 0.55f, t), 2.75f - 0.1f * t, z); float l = rng.R(0.5f, 1.5f) * (1 - 0.4f * t); if (!rng.Oui(0.2f)) Tube(f, rng, new[] { p + V(0, 0.4f, 0), p - V(0, l * 0.5f, 0), p - V(-s * 0.12f, l, 0.1f) }, new[] { 0.13f, 0.09f, 0f }, 4, Nu(os, rng.R(0.7f, 1f)), 0.1f); } }
        for (int i = 0; i < 16; i++) { float a = rng.R(0, 6.28f), d = rng.R(9, 14); Masse(f, rng, V(Mathf.Cos(a) * d * 0.72f, -0.4f, Mathf.Sin(a) * d * 1.3f), V(rng.R(0.5f, 1.5f), rng.R(0.5f, 0.9f), rng.R(0.5f, 1.4f)), 0.25f, y => Nu(Fondu(graisse, Granit, 0.6f), 0.55f + 0.2f * y)); }
        // Les habitants : des vers pâles, plantés dans la viande et dans le cuir, et des yeux au fond.
        var ver = Ver(rng); var places = new List<Transform3D>(); var yeux = new List<Transform3D>(); int essais = 0; var faces = Enumerable.Range(0, (fin - de) / 3).Select(i => de + i * 3).ToArray();
        while (places.Count < 170 && essais++ < 6000)
        {
            int i = faces[rng.Next(faces.Length)]; var p = (f.V[i] + f.V[i + 1] + f.V[i + 2]) / 3f; var n = f.N[i]; bool viande = plaie.D(p) < 0.12f; if (p.Y < 0.4f || n.Y < (viande ? -0.55f : -0.1f) || p.Z > 9.5f && viande || Bruit3(p * 0.5f, g + 11) < (viande ? -0.25f : 0.22f)) continue;
            var y = (n + V(0, 0.35f, 0) + rng.Dir() * 0.35f).Normalized(); var x = y.Cross(rng.Dir()).Normalized(); float l = viande ? rng.R(0.7f, 1.7f) : rng.R(0.5f, 1.1f);
            if (places.Any(t => t.Origin.DistanceSquaredTo(p) < 0.12f)) continue;
            places.Add(new Transform3D(new Basis(x, y, x.Cross(y)).Scaled(V(l, l, l)), p - n * 0.05f));
        }
        for (essais = 0; yeux.Count < 22 && essais < 4000; essais++)
        {
            int i = faces[rng.Next(faces.Length)]; var p = (f.V[i] + f.V[i + 1] + f.V[i + 2]) / 3f; var n = f.N[i]; if (plaie.D(p) > 0.05f || p.X * cote > 1.2f || p.Y < 1f || p.Z is > 8.5f or < -5.5f || yeux.Any(t => t.Origin.DistanceTo(p) < 0.7f)) continue;
            var x = n.Cross(Vector3.Up).Normalized(); if (x.LengthSquared() < 0.5f) continue; float l = rng.R(0.05f, 0.10f); var b = new Basis(x, n.Cross(x).Normalized() * -1, n).Scaled(V(l, l, l));
            for (int s = -1; s <= 1; s += 2) yeux.Add(new Transform3D(b, p + n * 0.05f + x * s * l * 1.7f));
        }
        m.Semes = new() { new(ver, places, "ver", false), new(Regard(), yeux, "regard", false) };
        m.Coeur = P(1.6f, 2.2f, 1.2f);
    }

    /// <summary>Un ver debout, haut de 1 : anneaux, et une couronne de crochets mous. L'alpha dit s'il s'agit de la couronne.</summary>
    static Facettes Ver(Random rng)
    {
        var f = new Facettes(); const int n = 9, k = 6; var c0 = C(0.40f, 0.20f, 0.17f, 0); var c1 = C(0.80f, 0.70f, 0.58f, 0);
        Vector3 A(int i, int j) { float t = i / (float)n, a = j * Mathf.Tau / k + i * 0.18f; return Rond(a, (0.075f - 0.035f * t) * (i % 2 == 0 ? 1.12f : 0.88f), t * 0.9f); }
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) { var c = Nu(Fondu(c0, c1, Mathf.Clamp(i / 3.5f, 0, 1)), i % 2 == 0 ? 1f : 0.86f); var o = V(0, (i + 0.5f) / n * 0.9f, 0); f.TriDehors(A(i, j), A(i, j + 1), A(i + 1, j + 1), o, c); f.TriDehors(A(i, j), A(i + 1, j + 1), A(i + 1, j), o, c); }
        for (int j = 0; j < 7; j++)
        {
            float a = j * Mathf.Tau / 7; Vector3 d = Rond(a, 1), l = Rond(a + Mathf.Pi / 2, 0.016f), p0 = d * 0.025f + V(0, 0.88f, 0), p1 = d * 0.12f + V(0, 1.0f, 0), p2 = d * 0.15f + V(0, 1.13f, 0); var r = C(0.46f, 0.16f, 0.13f, 1); var r2 = C(0.66f, 0.42f, 0.33f, 1);
            foreach (int s in new[] { -1, 1 }) { var dd = V(0, 1f, 0) * (s * 9f); f.TriDehors(p0 - l, p0 + l, p1 + l, dd, r); f.TriDehors(p0 - l, p1 + l, p1 - l, dd, r); f.TriDehors(p1 - l, p1 + l, p2, dd, r2); }
        }
        return f;
    }

    static Facettes Regard()
    {
        var f = new Facettes(); for (int i = 0; i < 8; i++) { float a = i * Mathf.Tau / 8, b = (i + 1) * Mathf.Tau / 8; f.TriDehors(V(0, 0, 0.35f), V(Mathf.Cos(a), Mathf.Sin(a) * 0.75f, 0), V(Mathf.Cos(b), Mathf.Sin(b) * 0.75f, 0), V(0, 0, -1), C(0.75f, 0.80f, 0.55f)); }
        return f;
    }

    // ---------- Le gouffre qui respire ----------

    /// <summary>Rayon du bord et hauteur de la bouche : au-delà commence ce qui bouge.</summary>
    public const float RayonGouffre = 4.6f, BoucheGouffre = 6.2f;

    /// <summary>Une bouche de chair au sommet d'une butte de vase. Elle aspire, retient, puis souffle.</summary>
    static void Gouffre(ModeleMystere m, Random rng)
    {
        int g = rng.Next(9999); var vase = C(0.33f, 0.315f, 0.275f); var levre = C(0.52f, 0.25f, 0.215f); var gorge = C(0.17f, 0.045f, 0.05f); m.Vif = new Facettes();
        // La butte : de la vase soulevée, crevassée, que des racines de chair tiennent par en dessous.
        var v = new Volume { Graine = g, Relief = 0.62f, Frequence = 0.30f, Fond = -6f }; v.Capsule(V(0, -6f, 0), V(0, 5.2f, 0), 20f, 7.2f, 0.5f);
        for (int i = 0; i < 5; i++) { float a = i * 1.26f + rng.R(-0.4f, 0.4f), d = rng.R(9.5f, 13f); v.Ellipse(Rond(a, d, -0.6f), V(rng.R(2.4f, 4f), rng.R(1.3f, 2.4f), rng.R(2.4f, 4f)), 2.2f); }
        v.Tranche(V(0, 5.2f, 0), V(0, 1, 0), 1.2f).Capsule(V(0, -4, 0), V(0, 12, 0), 5.3f, 5.3f, 0.6f, 0, true); var terre = Pierre(rng, vase, C(0.40f, 0.385f, 0.33f), 0.6f, 2f);
        v.Taille(0.62f, 1900).Verse(m.Solide, (p, n) => { float d = V(p.X, 0, p.Z).Length(); return Fondu(terre(p, n), Nu(levre, 0.62f), 0.8f * Lisse(8.6f, 6.0f, d + 0.8f * Bruit3(p * 0.9f, g + 1))); });
        const int k = 66; float ovale = rng.R(0.74f, 0.84f); float R0(int i) => 1 + 0.10f * Bruit3(Rond(i % k * Mathf.Tau / k, 1.6f), g) + 0.05f * Bruit3(Rond(i % k * Mathf.Tau / k, 5f), g + 1);
        // Bourrelet, lèvre, puis la gorge annelée jusqu'au noir. (rayon, hauteur, souffle)
        (float r, float y, float a)[] pro = { (8.4f, 2.6f, 0), (7.5f, 4.7f, 0.08f), (6.7f, 5.9f, 0.25f), (5.9f, 6.5f, 0.55f), (5.1f, 6.5f, 0.85f), (4.45f, 5.9f, 1f), (4.2f, 5.2f, 1f), (4.55f, 4.7f, 0.95f), (3.7f, 4.1f, 0.92f), (4.0f, 3.6f, 0.86f), (3.1f, 3.0f, 0.8f), (3.4f, 2.5f, 0.72f), (2.4f, 1.9f, 0.66f), (2.6f, 1.4f, 0.55f), (1.4f, 0.8f, 0.5f), (0.02f, 0.4f, 0.4f) };
        Vector3 S(int i, int j)
        {
            var (r, y, a) = pro[j]; float an = i % k * Mathf.Tau / k, o = Mathf.Sin(an * 13f + 4f * Bruit3(Rond(an, 1.3f), g + 4)); float pli = j is > 0 and < 15 ? (0.5f * o + 0.5f * o * Mathf.Abs(o)) * 0.42f * Mathf.Clamp(r / 4f, 0, 1) : 0;
            var p = Rond(an, r * R0(i) + pli, y + pli * 0.55f * (j < 6 ? 1f : 0.3f) + (j is > 1 and < 7 ? 0.75f * Bruit3(Rond(an, 1.1f), g + 7) : 0)); p.Z *= Mathf.Lerp(1f, ovale, Lisse(0, 4, j)); return p;
        }
        for (int j = 0; j < pro.Length - 1; j++) for (int i = 0; i < k; i++)
        {
            Vector3 a = S(i, j), b = S(i + 1, j), c = S(i + 1, j + 1), d = S(i, j + 1); bool dedans = j >= 5; var f = m.Vif;
            Color T(int jj) { var col = Fondu(Fondu(Nu(levre, 0.62f), levre, Lisse(0.5f, 3f, jj)), gorge, Lisse(5f, 9f, jj)); return Alpha(Nu(col, Mathf.Lerp(1f, 0.10f, Lisse(7f, 13f, jj))), pro[jj].a); }
            float n = rng.R(0.95f, 1.05f) * (1.05f + 0.30f * Bruit3((a + c) * 0.45f, g + 9)); Color ca = Nu(T(j), n), cc = Nu(T(j + 1), n); var vers = V(0, (a.Y + c.Y) * 0.5f + 2.5f, 0);
            void Tr(Vector3 p, Vector3 q, Vector3 r, Color x, Color y, Color z) { if (!dedans) { f.TriDehors(p, q, r, (p + r) * 0.5f * 0.6f + V(0, -4f, 0), x, y, z); return; } if ((r - p).Cross(q - p).Dot(vers - (p + q + r) / 3f) >= 0) f.Tri(p, q, r, x, y, z); else f.Tri(p, r, q, x, z, y); }
            Tr(a, b, c, ca, ca, cc); Tr(a, c, d, ca, cc, cc);
        }
        // Crochets couchés vers le dedans : on entre, on ne ressort pas.
        for (int e = 0; e < 3; e++) for (int i = 0, n = 27 - e * 6; i < n; i++)
        {
            float a = (i + 0.5f * e) * Mathf.Tau / n + rng.R(-0.07f, 0.07f), r = new[] { 4.55f, 4.0f, 3.3f }[e], y = new[] { 6.0f, 4.55f, 3.3f }[e], l = rng.R(0.55f, 1.15f) * (1 - 0.15f * e); var z = V(1, 1, ovale); var os = Alpha(Nu(C(0.66f, 0.58f, 0.44f), rng.R(0.6f, 1f) * (1 - 0.25f * e)), 1f);
            m.Vif.Tube(new[] { Rond(a, r + 0.25f, y - 0.1f) * z, Rond(a, r - l * 0.42f, y + 0.10f) * z, Rond(a, r - l * 0.85f, y - l * 0.42f) * z }, new[] { 0.13f * l + 0.03f, 0.085f * l + 0.02f, 0f }, 5, os, rng, 0.1f, 0.12f);
        }
        // Les racines : elles descendent de la lèvre et entrent dans la vase, grosses de ce qui y passe.
        for (int i = 0, n = rng.Next(7, 10); i < n; i++)
        {
            float a = i * Mathf.Tau / n + rng.R(-0.2f, 0.2f), t = rng.R(-0.35f, 0.35f), y0 = 5.6f; Vector3 Q(float an, float d) { float y = 7f; while (y > -5f && v.D(Rond(an, d, y)) > 0) y -= 0.2f; return Rond(an, d, y); }
            var c = Courbe(4, Rond(a, 6.4f, y0) * V(1, 1, ovale), Q(a + t * 0.3f, 8.3f) + V(0, 0.25f, 0), Q(a + t * 0.8f, 10.6f) + V(0, 0.15f, 0), Q(a + t * 1.3f, 13f), Q(a + t * 1.5f, 15f) - V(0, 0.9f, 0)); float gr = rng.R(0.32f, 0.62f); int i0 = m.Vif.C.Count;
            m.Vif.Tube(c, Rayons(c.Count, u => gr * (1.15f - 0.75f * u) * (1 + 0.16f * Mathf.Sin(u * 21f))), 7, Nu(levre, 0.72f), rng, 0.16f, 0.2f); for (int q = i0; q < m.Vif.C.Count; q++) m.Vif.C[q] = Alpha(m.Vif.C[q], 0.10f * Lisse(9f, 6.4f, V(m.Vif.V[q].X, 0, m.Vif.V[q].Z).Length()));
        }
        // Ce qu'elle a recraché : des os, tout autour, rangés par la houle du souffle.
        for (int i = 0; i < 46; i++)
        {
            float a = rng.R(0, 6.28f), d = rng.R(8.5f, 15f), y = 7f, l = rng.R(0.5f, 1.6f); while (y > -3f && v.D(Rond(a, d, y)) > 0) y -= 0.12f; var p = Rond(a, d, y + 0.08f); var t = Rond(a + rng.R(-0.5f, 0.5f) + (i % 3 == 0 ? 1.5f : 0), l * 0.5f, i % 3 == 0 ? 0 : -l * 0.24f); var os = Nu(OsPale, rng.R(0.6f, 0.95f));
            if (i % 7 == 0) { Masse(m.Solide, rng, p, V(0.42f, 0.34f, 0.55f) * rng.R(0.8f, 1.5f), 0.12f, yy => Nu(os, 0.8f + 0.2f * yy), true); } else OsLong(m.Solide, rng, p - t, p + t, 0.055f + 0.04f * l, os, (_, _, c) => c);
        }
        // On l'a recousue une fois : les fils pendent, rompus, de part et d'autre.
        for (int i = 0; i < 9; i++) { float a = i * 0.7f + rng.R(-0.15f, 0.15f); var p = Rond(a, 5.6f, 6.45f) * V(1, 1, ovale); var q = Rond(a + rng.R(-0.1f, 0.1f), 7.9f, 4.9f + rng.R(-0.2f, 0.2f)); var w = Rond(a + Mathf.Pi / 2, 0.045f); Ruban(m.Lueur, p, p.Lerp(q, 0.5f) + V(0, 0.30f, 0), w, V(0, 1, 0), Alpha(Fil, 0.25f)); Ruban(m.Lueur, p.Lerp(q, 0.5f) + V(0, 0.30f, 0), q + V(0, 0.15f, 0), w, V(0, 1, 0), Alpha(Fil, 0.25f)); }
        m.Coeur = V(0, BoucheGouffre + 2.4f, 0);
    }

    // ---------- Les enlisés ----------

    /// <summary>Un cercle de statues prises dans la vase jusqu'au menton. Elles se tournent, mais jamais sous les yeux.</summary>
    static void Enlises(ModeleMystere m, Random rng)
    {
        m.Figures = new(); int n = rng.Next(7, 9), couchee = rng.Next(n), manque = (couchee + 3) % n; float a0 = rng.R(0, 6.28f); var pierre = rng.Un(C(0.47f, 0.46f, 0.42f), C(0.42f, 0.43f, 0.42f), C(0.50f, 0.45f, 0.38f));
        for (int i = 0; i < n; i++)
        {
            float a = a0 + i * Mathf.Tau / n + rng.R(-0.10f, 0.10f), r = rng.R(9.5f, 11.5f); var p = Rond(a, r);
            if (i == manque)
            {
                // Une place vide : un creux bordé, et une main qui en sort encore.
                for (int k = 0; k < 13; k++) { float b = k * Mathf.Tau / 13; Masse(m.Solide, rng, p + Rond(b, 2.0f, -0.25f), V(0.75f, rng.R(0.4f, 0.7f), 0.75f), 0.25f, y => Nu(C(0.36f, 0.34f, 0.29f), 0.7f + 0.2f * y)); }
                Main(m, rng, p, -a - Mathf.Pi / 2, 1.5f, pierre); continue;
            }
            // Cap : la statue regarde le centre (+Z local vers l'intérieur).
            m.Figures.Add(new(Tete(rng, i == couchee, pierre), p, Mathf.Atan2(-p.X, -p.Z), i != couchee));
        }
        for (int i = 0; i < 3; i++) { float a = a0 + (i * 2 + 0.5f) * Mathf.Tau / n; Main(m, rng, Rond(a, rng.R(12f, 14.5f)), rng.R(0, 6.28f), rng.R(1.1f, 1.7f), pierre); }
        // Au milieu, ce qu'ils entourent : une dalle nue, et leur signe.
        int de = m.Solide.V.Count; Dalle(m.Solide, rng, new Transform3D(Basis.Identity, V(0, 0.5f, 0)), 3.0f, 2.7f, 3.5f, Pierre(rng, Nu(pierre, 0.7f), C(0.36f, 0.35f, 0.28f), 0.5f, 1f), 9); Signe(m, de, m.Solide.V.Count, Oeil, V(0, 4, 0), Vector3.Down, V(0, 0, 1), 3.4f, Alpha(Fil, 0.25f), 0.13f);
        for (int i = 0; i < 14; i++) { float a = rng.R(0, 6.28f), d = rng.R(4.5f, 15f), t = rng.R(0.25f, 0.8f); Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 6)), Rond(a, d, -0.1f)), V(t, t * 0.7f, t), Pierre(rng, pierre, C(0.36f, 0.35f, 0.28f), 0.5f, 1f), 11); }
        m.Coeur = V(0, 1.6f, 0);
    }

    /// <summary>Tête colossale, visage vers +Z : longue, lisse, sans regard, la bouche cousue. Couchée, elle repose sur la joue.</summary>
    static ModeleMystere Tete(Random rng, bool couchee, Color pierre)
    {
        var l = new ModeleMystere(); int g = rng.Next(9999); float e = rng.R(1.25f, 1.95f), lon = rng.R(0.9f, 1.25f), pen = rng.R(-0.10f, 0.22f), incl = rng.R(-0.16f, 0.16f), fonce = rng.R(-1.6f, 0.2f); int type = rng.Next(3);
        var v = new Volume { Graine = g, Relief = 0.085f * e, Frequence = 0.85f / e, Fond = couchee ? -2.6f : -5f }; var trous = new Volume { Fond = -99 };
        var b = couchee ? new Basis(Vector3.Up, 0.6f) * new Basis(Vector3.Back, 1.35f) : new Basis(Vector3.Right, pen) * new Basis(Vector3.Back, incl); var o = couchee ? V(0.8f, 1.2f, 0) * e : V(0, fonce, 0);
        Vector3 T(float x, float y, float z) => o + b * (V(x, y, z) * e); Vector3 E(float x, float y, float z) => V(x, y, z) * e;
        // Crâne étiré vers l'arrière, longue face plate, menton lourd.
        v.Ellipse(T(0, 3.6f * lon, -0.35f), E(1.25f, 1.55f, 1.65f), 0.6f * e, 1, b).Capsule(T(0, 3.2f * lon, 0.35f), T(0, 1.35f, 0.62f), 1.02f * e, 0.78f * e, 0.6f * e, 1).Capsule(T(0, 1.1f, 0.72f), T(0, 0.85f, 0.85f), 0.70f * e, 0.55f * e, 0.4f * e, 1);
        v.Capsule(T(-0.95f, 3.15f * lon, 0.95f), T(0.95f, 3.15f * lon, 0.95f), 0.30f * e, 0.30f * e, 0.35f * e, 1);   // l'arcade, d'une tempe à l'autre
        v.Chemin(0.3f * e, 1, (T(0, 3.05f * lon, 1.2f), 0.20f * e), (T(0, 1.95f * lon, 1.62f), 0.30f * e));   // l'arête du nez
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 c = T(s * 0.56f, 2.72f * lon, 1.42f), r = E(0.40f, 0.30f, 0.62f); v.Ellipse(c, r, 0.14f * e, 0, b, true); trous.Ellipse(c, r, 0.01f, 0, b);
            v.Capsule(T(s * 0.80f, 2.2f * lon, 1.05f), T(s * 0.62f, 1.5f, 1.15f), 0.26f * e, 0.18f * e, 0.35f * e, 1);
            if (type == 0) v.Chemin(0.2f * e, 2, (T(s * 0.9f, 4.4f * lon, -0.2f), 0.42f * e), (T(s * 1.7f, 5.2f * lon, -0.7f), 0.28f * e), (T(s * 1.9f, 6.2f * lon, -0.4f), 0.05f * e));   // cornes
            if (type == 1) v.Ellipse(T(s * 1.35f, 2.9f * lon, -0.1f), E(0.18f, 0.9f, 0.45f), 0.2f * e, 2, b * new Basis(Vector3.Back, -s * 0.25f));   // oreilles plaquées
        }
        if (type == 2) for (int i = 0; i < 5; i++) v.Capsule(T(0, (4.9f - i * 0.12f) * lon, 0.6f - i * 0.55f), T(0, (5.5f - Mathf.Abs(i - 1.5f) * 0.18f) * lon, 0.4f - i * 0.6f), 0.24f * e, 0.10f * e, 0.15f * e, 2);   // crête
        v.Boite(T(0, 1.38f, 1.5f), E(0.52f, 0.055f, 0.5f), 0.04f, 0.08f * e, 0, b, true); trous.Boite(T(0, 1.38f, 1.5f), E(0.52f, 0.055f, 0.5f), 0.04f, 0.01f, 0, b);
        if (!couchee) v.Capsule(T(0, 1.2f, -0.5f), T(0, -1.2f, -0.6f), 0.95f * e, 1.15f * e, 0.5f * e, 3).Capsule(T(-2.3f, -1.5f, -0.6f), T(2.3f, -1.5f, -0.6f), 1.05f * e, 1.05f * e, 0.9f * e, 3);
        else v.Boite(T(0, -0.9f, -0.4f), E(3, 0.9f, 3), 0.05f, 0.1f, 0, b * new Basis(Vector3.Back, 0.2f), true);
        if (rng.Oui(0.35f)) { float s = rng.Oui(0.5f) ? 1 : -1; v.Boite(T(s * 1.7f, 4.9f * lon, 0.4f), E(1.1f, 1.0f, 1.6f), 0.05f, 0.1f, 0, b * new Basis(Vector3.Back, s * 0.5f), true); }
        var pi = Pierre(rng, pierre, C(0.38f, 0.38f, 0.28f), 0.85f, 1.5f);
        v.Taille(0.17f * e, couchee ? 900 : 1150).Verse(l.Solide, (p, n) => trous.D(p) < 0.05f * e ? Nu(C(0.035f, 0.035f, 0.04f), rng.R(0.8f, 1.2f)) : Fondu(pi(p, n), C(0.20f, 0.22f, 0.18f), 0.5f * Lisse(0.1f, 0.5f, Bruit3(p * V(1.1f, 0.35f, 1.1f), g + 9)) * Lisse(0.6f, 0.1f, n.Y)));
        // La bouche, cousue à grands points.
        for (int i = 0; i < 6; i++) { float x = Mathf.Lerp(-0.46f, 0.46f, i / 5f); Trait(l.Lueur, l.Solide, 0, l.Solide.V.Count, T(x - 0.05f, 1.62f, 4f), T(x + 0.05f, 1.12f, 4f), -(b * Vector3.Back), 0.05f * e, Alpha(Fil, 0.3f), 0.14f); }
        // Coquillages et vers calcaires sur la nuque.
        for (int i = 0; i < 26; i++) if (Lancer(l.Solide, 0, l.Solide.V.Count, T(rng.R(-1.4f, 1.4f), rng.R(1f, 5f), -8f), b * Vector3.Back, out var q, out var nq)) Masse(l.Solide, rng, q, V(1, 0.7f, 1) * rng.R(0.10f, 0.24f) * e, 0.3f, y => Nu(C(0.56f, 0.52f, 0.44f), 0.7f + 0.3f * y));
        return l;
    }

    /// <summary>Main de pierre dressée hors de la vase, doigts à demi repliés.</summary>
    static void Main(ModeleMystere m, Random rng, Vector3 p, float cap, float e, Color pierre)
    {
        var b = new Basis(Vector3.Up, cap) * new Basis(Vector3.Right, rng.R(-0.25f, 0.25f)); Vector3 T(float x, float y, float z) => p + b * (V(x, y, z) * e); float plie = rng.R(0.3f, 1f);
        var v = new Volume { Graine = rng.Next(9999), Relief = 0.05f * e, Frequence = 1.3f / e, Fond = -4f }; v.Capsule(T(0, -2.6f, 0), T(0, 0.2f, 0), 0.52f * e, 0.42f * e, 0.3f * e).Ellipse(T(0, 0.95f, 0), V(0.72f, 0.80f, 0.34f) * e, 0.3f * e, 0, b);
        for (int i = 0; i < 4; i++) { float x = (i - 1.5f) * 0.36f, l = (i is 1 or 2 ? 1f : 0.82f) * rng.R(0.85f, 1.1f); bool casse = rng.Oui(0.2f); v.Capsule(T(x, 1.45f, 0), T(x * 1.35f, 1.45f + 0.75f * l, 0.25f * plie), 0.185f * e, 0.16f * e, 0.12f * e); if (!casse) v.Capsule(T(x * 1.35f, 1.45f + 0.75f * l, 0.25f * plie), T(x * 1.4f, 1.45f + (1.45f - 0.5f * plie) * l, 0.95f * plie), 0.16f * e, 0.09f * e, 0.08f * e); }
        v.Chemin(0.12f * e, 0, (T(-0.6f, 0.7f, 0.1f), 0.2f * e), (T(-1.1f, 1.15f, 0.35f), 0.17f * e), (T(-1.15f, 1.65f, 0.6f), 0.09f * e)); v.Taille(0.12f * e, 420).Verse(m.Solide, Pierre(rng, Nu(pierre, 0.95f), C(0.38f, 0.38f, 0.28f), 0.8f, 1f));
    }

    // ---------- Le champ d'œufs ----------

    /// <summary>Des œufs clairs comme de l'eau, par centaines, autour d'une grande coque vide. Ce qu'ils contiennent a déjà des yeux.</summary>
    static void Champ(ModeleMystere m, Random rng)
    {
        var (bv, bt) = Boule2; var oeuf = new Facettes(); var s = bv.Select(p => { float y = p.Y, q = 1 - 0.20f * y; return V(p.X * 0.40f * q, 0.52f + y * 0.52f, p.Z * 0.40f * q) * (1 + 0.035f * Bruit3(p * 3f, 3)); }).ToArray();
        for (int i = 0; i < bt.Length; i += 3) oeuf.TriDehors(s[bt[i]], s[bt[i + 1]], s[bt[i + 2]], V(0, 0.5f, 0), Colors.White);
        // Par pontes serrées, en spirale : quelqu'un tournait en les posant.
        var l = new List<Transform3D>(); var pris = new List<(Vector2 p, float r)>(); float sens = rng.Oui(0.5f) ? 1 : -1, a0 = rng.R(0, 6.28f);
        for (int essai = 0; essai < 5200 && l.Count < 300; essai++)
        {
            float t = Mathf.Sqrt(rng.R(0, 1)), d = Mathf.Lerp(4.2f, 17f, t), bras = rng.Next(3) * Mathf.Tau / 3, a = a0 + sens * d * 0.34f + bras + rng.R(-1, 1) * rng.R(0, 1) * (0.62f - 0.012f * d), r = rng.R(0.55f, 1.25f) * (d < 7 ? 1.15f : 1f); if (rng.Oui(0.06f)) r *= 1.6f; var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d; float e = r * 0.40f;
            if (pris.Any(q => q.p.DistanceTo(p) < (q.r + e) * 0.93f)) continue; pris.Add((p, e)); l.Add(new Transform3D(new Basis(rng.Dir(), rng.R(0, 0.22f)) * new Basis(Vector3.Up, rng.R(0, 6.28f)) * Basis.FromScale(V(r, r * rng.R(0.95f, 1.2f), r)), V(p.X, -0.07f * r, p.Y)));
        }
        m.Semes = new() { new(oeuf, l, "oeuf", true) };
        // La coque du milieu : haute comme une maison, crevée du dedans, ses éclats autour.
        var cuir = C(0.44f, 0.42f, 0.34f); const int nu = 22, nv = 12; int g = rng.Next(999);
        Vector3 S(int i, int j, float ep) { float a = i % nu * Mathf.Tau / nu, f = j / (float)nv; float bord = 0.70f + 0.16f * Bruit3(Rond(a, 1.6f), g) + 0.12f * (Bruit.Alea(i % nu, 4, g) - 0.5f) - 0.26f * Lisse(0.2f, 1f, Mathf.Cos(a - 1f)); float th = Mathf.Min(f, 1) * bord * Mathf.Pi; return V(Mathf.Cos(a) * Mathf.Sin(th) * (2.7f - ep), 2.9f - Mathf.Cos(th) * (3.6f - ep), Mathf.Sin(a) * Mathf.Sin(th) * (2.7f - ep)); }
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
        {
            var c = V(0, 2.9f, 0); Color ce = Nu(cuir, (0.55f + 0.45f * j / nv) * rng.R(0.9f, 1.1f)) with { A = 0.35f }, ci = Nu(C(0.40f, 0.20f, 0.17f), (0.35f + 0.65f * j / nv) * rng.R(0.9f, 1.1f)) with { A = 0.25f };
            Vector3 a = S(i, j, 0), b = S(i + 1, j, 0), d = S(i + 1, j + 1, 0), e = S(i, j + 1, 0); m.Solide.TriDehors(a, b, d, c, ce); m.Solide.TriDehors(a, d, e, c, ce);
            Vector3 a1 = S(i, j, 0.12f), b1 = S(i + 1, j, 0.12f), d1 = S(i + 1, j + 1, 0.12f), e1 = S(i, j + 1, 0.12f); void I(Vector3 x, Vector3 y, Vector3 z) { var n = (z - x).Cross(y - x); if (n.Dot(c - x) >= 0) m.Solide.Tri(x, y, z, ci); else m.Solide.Tri(x, z, y, ci); } I(a1, b1, d1); I(a1, d1, e1);
            if (j == nv - 1) { m.Solide.TriDehors(e, d, d1, c, Nu(cuir, 1.3f)); m.Solide.TriDehors(e, d1, e1, c, Nu(cuir, 1.3f)); }
        }
        int nd = m.Solide.V.Count; Couture(m, 0, nd, V(0, 2.2f, 0), V(0.1f, 1, 0.05f), 6f, Fil, 0.09f, 26, 2.2f, 5.6f);
        for (int i = 0; i < 7; i++) { float a = 1f + rng.R(-0.9f, 0.9f), d = rng.R(3.3f, 5.2f); Dalle(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0.1f, 0.5f)), Rond(a, d, 0.15f)), rng.R(0.4f, 0.9f), rng.R(0.3f, 0.7f), 0.10f, (_, n) => n.Y > 0 ? Nu(C(0.40f, 0.20f, 0.17f), 0.8f) : Nu(cuir, 0.8f), 6); }
        // Le cordon : il sort de la coque et s'en va dans la vase.
        var co = Courbe(5, V(0.6f, 0.9f, 0.9f), V(1.9f, 2.3f, 2.4f), V(2.8f, 0.6f, 4.3f), V(4.6f, 0.15f, 5.0f), V(6.4f, -0.9f, 6.6f)); Tube(m.Solide, rng, co, Rayons(co.Count, t => 0.30f - 0.14f * t), 7, C(0.42f, 0.16f, 0.15f, 0.4f), 0.16f);
        m.Coeur = V(0, 6.2f, 0);
    }

    static string NomNoye(GenreMystere g, Random rng) => g switch
    {
        GenreMystere.CarcasseHabitee => Tire(rng, "La Table dressée", "Celle qu’on partage", "La Nef de viande", "Le Festin lent", "Le Flanc ouvert", "L’Hôte"),
        GenreMystere.GouffreQuiRespire => Tire(rng, "Le Souffle", "La Bouche d’en bas", "Celle qui retient son souffle", "Le Dormeur sous la vase", "La Trachée", "L’Aspirante"),
        GenreMystere.Enlises => Tire(rng, "Les Enlisés", "Ceux qui se tournent", "Le Conseil noyé", "Les Bouches cousues", "Les Patients", "Ceux du menton"),
        _ => Tire(rng, "Le Champ clair", "La Ponte sans fin", "Les Veilleurs d’eau", "La Spirale", "Ceux qui attendent la mère", "Le Verger aveugle"),
    };

    static string RecitNoye(GenreMystere g, Random rng) => g switch
    {
        GenreMystere.CarcasseHabitee => Tire(rng, "Elle est morte depuis des saisons. La viande est encore tiède.", "Ce qui la mange prend grand soin de ne pas la finir.", "Le cœur manque. Tout le reste a été laissé, proprement rangé.", "Quelque chose, là-dedans, a fait de la place pour toi."),
        GenreMystere.GouffreQuiRespire => Tire(rng, "La vase se soulève, attend, retombe. Le sol entier suit, jusqu’à l’horizon.", "Les os sont rangés par taille. Elle recrache ce qui ne sert pas.", "Elle a senti ton odeur. Elle inspire un peu plus longtemps.", "Compte entre deux souffles. À chaque fois, un peu moins."),
        GenreMystere.Enlises => Tire(rng, "Aucun ne bouge. Aucun n’est tourné comme tout à l’heure.", "Ils se sont enlisés debout, sans lutter, pour garder les yeux au-dessus.", "Il en manque un. La vase, à sa place, n’est pas retombée.", "On leur a cousu la bouche. Pas pour les faire taire : pour garder ce qu’il y a dedans."),
        _ => Tire(rng, "Ils n’ont pas d’yeux tant qu’on ne les regarde pas.", "La grande coque s’est ouverte la première. Sa trace dans la vase fait le tour, puis s’arrête.", "Ils se tournent tous vers toi. Ils te prennent pour elle.", "Certains sont vides. La peau est intacte."),
    };
}
