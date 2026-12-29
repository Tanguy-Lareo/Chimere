using System;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Deux lieux qui ne se trouvent qu'en plongeant, dans le même esprit que ceux de la terre : la suture, et quelqu'un qui n'est plus là.</summary>
public static partial class Mysteres
{
    /// <summary>Des œufs cousus, retenus au fond par des câbles, qui battent encore.</summary>
    static void Couvee(ModeleMystere m, Random rng)
    {
        var cuir = C(0.38f, 0.29f, 0.265f); var cable = C(0.20f, 0.175f, 0.155f);
        Color Peau(Vector3 p, Vector3 n) => Nu(cuir, (0.80f + 0.35f * n.Y) * (0.82f + 0.36f * (Bruit3(p * 0.8f, 5) * 0.5f + 0.5f)));
        void Oeuf(Vector3 c, float r, float h, bool plein)
        {
            int de = m.Solide.V.Count; var pts = new System.Collections.Generic.List<Vector3>(); int k = plein ? 30 : 22;
            for (int i = 0; i < k; i++) { float y = 1 - 2 * (i + 0.5f) / k, a = i * 2.39996f, q = Mathf.Sqrt(1 - y * y); pts.Add(c + V(Mathf.Cos(a) * q * r * (y < 0 ? 1.06f : 0.92f), y * h, Mathf.Sin(a) * q * r * (y < 0 ? 1.06f : 0.92f)) * rng.R(0.93f, 1.05f)); }
            m.Solide.Enveloppe(pts, Peau); int fin = m.Solide.V.Count; float t = rng.R(0, Mathf.Tau), l = 0.10f + r * 0.035f;
            // Couture d'un pôle à l'autre, puis une ceinture de travers.
            Couture(m, de, fin, c, V(Mathf.Cos(t), 0.12f, Mathf.Sin(t)), h * 1.6f, Fil, l, plein ? 26 : 14); if (plein) Couture(m, de, fin, c - V(0, h * 0.25f, 0), V(0.25f, 1, 0.1f), r * 1.6f, Fil, l * 0.8f, 20, 0.4f, 4.6f);
            var f = new Facettes(); for (int i = de; i < fin; i += 3) f.Tri(m.Solide.V[i], m.Solide.V[i + 1], m.Solide.V[i + 2], Colors.White);
            Veines(m.Lueur, m.Solide, de, fin, p => Bruit3((p - c) * 1.1f / Mathf.Max(r * 0.4f, 0.6f), 77) + 0.12f, 0.035f + 0.014f * r, p => (p - c).Y < h * 0.35f ? C(0.62f, 0.16f, 0.14f, 0.45f) : null);
        }
        void Cable(Vector3 haut, Vector3 pied, float r)
        {
            var mi = haut.Lerp(pied, 0.5f) + V(rng.R(-0.5f, 0.5f), -0.4f, rng.R(-0.5f, 0.5f)); var c = Courbe(4, haut, mi, pied, pied - V(0, 1.6f, 0)); m.Solide.Tube(c, Rayons(c.Count, t => r * (1.25f - 0.5f * Mathf.Sin(t * Mathf.Pi))), 5, cable, rng, 0.2f, 0.2f);
            Masse(m.Solide, rng, pied - V(0, 0.1f, 0), V(1, 0.5f, 1) * r * 5.5f, 0.3f, y => Nu(Granit, 0.55f + 0.2f * y));
        }
        float hc = 11.5f; Oeuf(V(0, hc, 0), 3.3f, 4.7f, true); for (int i = 0; i < 4; i++) { var d = Rond(i * 1.5708f + rng.R(-0.25f, 0.25f), 1); Cable(V(0, hc - 3.9f, 0) + d * 1.3f, d * rng.R(6.5f, 9f), 0.17f); }
        int n = rng.Next(5, 8); float a0 = rng.R(0, 6.28f);
        for (int i = 0; i < n; i++) { float a = a0 + i * Mathf.Tau / n + rng.R(-0.2f, 0.2f), r = rng.R(0.75f, 1.35f), y = rng.R(3.2f, 9.5f); var p = Rond(a, rng.R(6.5f, 10f)); Oeuf(p + V(0, y, 0), r, r * 1.45f, false); Cable(p + V(0, y - r * 1.3f, 0), p * rng.R(0.95f, 1.06f), 0.075f); }
        // L'un d'eux s'est ouvert de l'intérieur : deux coques vides sur la vase.
        for (int s = -1; s <= 1; s += 2)
        {
            var c = V(s * 1.5f, 0.35f, 4.6f); var b = new Basis(Vector3.Back, s * 1.1f); const int k = 9;
            for (int j = 0; j < 3; j++) for (int i = 0; i < k; i++)
            {
                Vector3 S(int u, int v) { float g = u * Mathf.Tau / k, f = v / 3f * 1.5f; return c + b * (V(Mathf.Cos(g) * Mathf.Sin(f), 1 - Mathf.Cos(f) - 0.4f, Mathf.Sin(g) * Mathf.Sin(f)) * 1.75f * (v == 3 ? 0.9f + 0.22f * Bruit.Alea(u % k, s, 4) : 1f)); }
                void Double(Vector3 p, Vector3 q, Vector3 r) { m.Solide.TriDehors(p, q, r, c + b * V(0, 2, 0), Nu(cuir, 0.9f)); m.Solide.TriDehors(p, r, q, c - b * V(0, 4, 0), C(0.40f, 0.16f, 0.15f)); }
                Double(S(i, j), S(i + 1, j), S(i + 1, j + 1)); Double(S(i, j), S(i + 1, j + 1), S(i, j + 1));
            }
        }
        m.Coeur = V(0, 6f, 0);
    }

    /// <summary>Rayon et enfoncement du globe de l'œil ; sa surface vit dans oeil.gdshader.</summary>
    public const float RayonOeil = 6.2f, CreuxOeil = 2.4f;

    /// <summary>Au plus creux de la fosse, une orbite de pierre. Ce qu'elle contient s'ouvre quand on approche.</summary>
    static void OeilAbime(ModeleMystere m, Random rng)
    {
        var roche = C(0.135f, 0.13f, 0.145f); int de = m.Solide.V.Count;
        // Paupières : deux bourrelets de roche plissée, et des crocs de basalte comme des cils.
        for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++)
        {
            var p = new Vector3[9]; for (int i = 0; i < 9; i++) { float t = i / 8f, a = Mathf.Pi * t; p[i] = V(-Mathf.Cos(a) * (RayonOeil + 0.8f + k * 1.1f), 0.9f * Mathf.Sin(a) - 0.5f * k + rng.R(-0.12f, 0.12f), s * Mathf.Sin(a) * (4.3f + k * 1.35f)); }
            m.Solide.Tube(p, Rayons(9, t => (1.15f - 0.18f * k) * (0.45f + 0.75f * Mathf.Sin(t * Mathf.Pi))), 7, Nu(roche, 1.15f - 0.12f * k), rng, 0.16f, 0.2f);
        }
        for (int i = 0; i < 16; i++) { float a = i * Mathf.Tau / 16 + rng.R(-0.12f, 0.12f), h = rng.R(1.6f, 4.6f) * (0.6f + 0.6f * Mathf.Abs(Mathf.Sin(a))); var o = V(Mathf.Cos(a) * (RayonOeil + 2.6f), -0.4f, Mathf.Sin(a) * 7.8f); var d = V(Mathf.Cos(a) * 0.45f, 1, Mathf.Sin(a) * 0.55f); m.Solide.Tube(new[] { o, o + d * h * 0.6f, o + d * h + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * h * 0.25f }, new[] { h * 0.15f, h * 0.09f, 0f }, 5, Nu(roche, rng.R(0.75f, 1.1f)), rng, 0.15f); }
        int fin = m.Solide.V.Count;
        // Points de suture sur les bords : on a voulu la refermer.
        for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(-4.8f, 4.8f, i / 6f), z = 4.4f * Mathf.Sqrt(Mathf.Max(0, 1 - x * x / 42f)); foreach (int s in new[] { -1, 1 }) Trait(m.Lueur, m.Solide, de, fin, V(x, 9, s * (z - 0.9f)), V(x + rng.R(-0.3f, 0.3f), 9, s * (z + 1.6f)), Vector3.Down, 0.16f, Fil, 0.3f); }
        m.Coeur = V(0, 5.5f, 0);
    }

    static string NomMarin(GenreMystere g, Random rng) => g == GenreMystere.CouveeNoyee
        ? Tire(rng, "La Couvée noyée", "Les Captifs", "Ceux qu’on a retenus", "Le Berceau sous la mer", "Les Cœurs attachés", "Les Lestés", "La Dernière Portée", "Ce qui bat au fond", "Les Jamais nés", "La Nourrice noire", "Les Cousues", "Le Chapelet")
        : Tire(rng, "L’Œil d’en dessous", "Celui qui ne dort pas", "La Paupière", "Le Regard du fond", "Ce que l’on a voulu coudre");

    static string RecitMarin(GenreMystere g, Random rng) => g == GenreMystere.CouveeNoyee
        ? Tire(rng, "Les câbles ne les retiennent pas de couler. Ils les empêchent de remonter.", "Des coutures les tiennent fermés. L’une d’elles a cédé, de l’intérieur, il n’y a pas si longtemps.", "Ils battent tous au même rythme. Le tien vient de s’y accorder.", "Quelqu’un les a comptés. Il en manque un.", "Aucun poisson ne s’approche. Aucun ne s’est jamais approché.", "Les nœuds sont frais.")
        : Tire(rng, "On a tenté de la recoudre. Les fils tiennent encore d’un côté.", "Il ne te suit pas. Il te reconnaît.", "La fosse n’est pas un gouffre. C’est l’endroit où la paupière s’est ouverte.");
}

public partial class Planete
{
    /// <summary>Lieux sous-marins, ajoutés après ceux de la terre : ces derniers gardent leur rang et leur hasard.</summary>
    void PlaceLieuxMarins()
    {
        var r = new Random(_g * 17 + 401);
        void Ajoute(GenreMystere g, Vector3 d, float emprise) { var rn = new Random(r.Next()); string nom = Mysteres.Nom(g, rn); for (int t = 0; t < 30 && Lieux.Any(l => l.Nom == nom); t++) nom = Mysteres.Nom(g, rn); Span<float> w = stackalloc float[Biomes.Nb]; Lieux.Add(new Lieu { Id = Lieux.Count, Graine = r.Next(), Genre = g, Dir = d, Altitude = Hauteur(d), Emprise = emprise, Region = Poids(d, w, out _), Marin = true, Nom = nom, Recit = Mysteres.Recit(g, rn) }); }
        if (Fosses.Count > 0) { var f = Fosses.OrderBy(f => f.Plan.Dir.DistanceTo(Depart)).First(); var mieux = f.Plan.Dir; float e = 99; var tr = new Vector2(-f.Axe.Y, f.Axe.X);
            // Au creux de la fosse, mais à l'écart des cheminées : on ne doit pas tomber dessus en venant voir la fumée.
            for (int k = -8; k <= 8; k++) for (int j = -9; j <= 9; j++) { var q = f.Plan.De(f.Axe * k * f.Longueur * 0.09f + tr * j * 2f); float pres = 99f; foreach (var (s, _) in f.Sources) pres = Mathf.Min(pres, s.DistanceTo(q) * Rayon); float note = f.Ecart(q) + Bruit.Lisse(52f, 34f, pres) * 3f; if (note < e) { e = note; mieux = q; } } Ajoute(GenreMystere.OeilDeLAbime, mieux, 13.5f); }
        // Les couvées : à mi-pente, sur un replat, pas trop loin du départ pour qu'on les trouve un jour.
        const int n = 5000; int pose = 0;
        // Le plus proche du départ est une couvée, le second un cercle d'enlisés, puis les autres à tour de rôle : ils ne se répètent jamais deux fois de suite.
        GenreMystere[] tour = { GenreMystere.CouveeNoyee, GenreMystere.Enlises, GenreMystere.CarcasseHabitee, GenreMystere.ChampDOeufs, GenreMystere.GouffreQuiRespire }; int rang = 0;
        // Le vrai rayon des modèles, marge comprise : la recette (« --recette ») refuse un modèle plus large que sa place.
        static float Large(GenreMystere g) => g switch { GenreMystere.CouveeNoyee => 12f, GenreMystere.CarcasseHabitee => 24f, GenreMystere.GouffreQuiRespire => 18f, GenreMystere.Enlises => 18f, _ => 15f };
        // Le sol s'aplanit autour de chacun jusqu'à près de deux fois son emprise : la place de l'un ne mord pas sur celle d'un lieu de la terre.
        float Loin(Lieu l) => Mathf.Max(60f, (Large(tour[rang % tour.Length]) + l.Emprise) * 1.9f + 1f);
        foreach (var d in Enumerable.Range(0, n).Select(i => Fibonacci(i, n)).Where(d => Mer(d) > 0.9f && d.DistanceTo(Depart) * Rayon > 140f).OrderBy(d => d.DistanceTo(Depart)))
        {
            if (pose >= 2) break; float h = Hauteur(d); if (h > -23f || h < -39f || Lieux.Any(l => l.Dir.DistanceTo(d) * Rayon < (l.Marin ? 480f : Loin(l))) || Ossuaires.Any(o => o.Plan.Dir.DistanceTo(d) * Rayon < 110f) || Fosses.Any(f => f.Ecart(d) < 2.2f)) continue;
            if (Parts(d, h, Mer(d), 0).Varech > 0.35f) continue;   // le varech les cacherait
            var pl = new Plan(d, Rayon); float pire = 0; for (int k = 0; k < 6; k++) pire = Mathf.Max(pire, Mathf.Abs(Hauteur(pl.De(new Vector2(Mathf.Cos(k * 1.047f), Mathf.Sin(k * 1.047f)) * 13f)) - h)); if (pire > 5f) continue;
            var ge = tour[rang++ % tour.Length]; Ajoute(ge, d, Large(ge)); pose++;
        }
        // Le reste du large : une bête de mer ne peut pas gagner les lieux de la terre, il lui en faut à elle, où qu'elle naisse.
        void Seme(int combien, float ecart, System.Collections.Generic.IEnumerable<Vector3> points)
        {
            int mis = 0;
            foreach (var d in points)
            {
                if (mis >= combien) break; if (d.DistanceTo(Depart) * Rayon < Large(tour[rang % tour.Length]) * 1.9f + 30f) continue;   // le sol qu'il creuse autour de lui emporterait le départ
                float h = Hauteur(d); if (h > -15f || h < -42f || Lieux.Any(l => l.Dir.DistanceTo(d) * Rayon < (l.Marin ? ecart : Loin(l))) || Ossuaires.Any(o => o.Plan.Dir.DistanceTo(d) * Rayon < 60f) || Fosses.Any(f => f.Ecart(d) < 1.8f)) continue;
                if (Parts(d, h, Mer(d), 0).Varech > 0.35f) continue;   // le varech les cacherait
                var pl = new Plan(d, Rayon); float pire = 0; for (int k = 0; k < 6; k++) pire = Mathf.Max(pire, Mathf.Abs(Hauteur(pl.De(new Vector2(Mathf.Cos(k * 1.047f), Mathf.Sin(k * 1.047f)) * 13f)) - h)); if (pire > 6f) continue;
                var ge = tour[rang++ % tour.Length]; Ajoute(ge, d, Large(ge)); mis++;
            }
        }
        var mer = Enumerable.Range(0, n).Select(i => Fibonacci(i, n)).Where(d => Mer(d) > 0.9f).ToList(); var melee = mer.OrderBy(_ => r.Next()).ToList();
        Seme(10, 320f, melee);
        // Treize lieux laissaient quatre minutes de nage vide entre deux. En voici d'autres, d'abord autour de l'arrivée ; ajoutés à la fin, ils ne changent le rang d'aucun.
        Seme(12, 150f, mer.OrderBy(d => d.DistanceTo(Depart))); Seme(14, 190f, melee);
    }
}

public partial class Globe
{
    /// <summary>Ce qu'un lieu sous-marin a de plus que ses maillages : le globe vivant de l'œil.</summary>
    void PoseLieuMarin(Lieu l, LieuPose q)
    {
        var n = q.N;   // le trait d'appel ne se voit que de la surface : le voile de l'eau (rang 7) le recouvre
        PoseVivant(l, q); if (l.Genre != GenreMystere.OeilDeLAbime) return;
        var m = Mat("oeil"); Herbes.Add(m); m.SetShaderParameter("tour", l.Graine % 628 * 0.01f); float r = Mysteres.RayonOeil;
        n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = r, Height = 2 * r, RadialSegments = 48, Rings = 24 }, MaterialOverride = m, Position = Vector3.Down * Mysteres.CreuxOeil, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        n.TreeExited += () => Herbes.Remove(m);
        var corps = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0, Position = Vector3.Down * Mysteres.CreuxOeil }; corps.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = r } }); n.AddChild(corps);
    }
}
