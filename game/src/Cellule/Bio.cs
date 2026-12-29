using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

/// <summary>Organites que l'on pose sur sa cellule. Les trois premiers sont des bouches : elles décident du régime.</summary>
public enum Organite { Filtre, Machoire, Trompe, Flagelle, Cils, Piquant, Tache, Toxine, Paroi, Chloroplaste }

public enum Regime { Algues, Chair, Deux }

/// <summary>Fiche d'un organite. « Interne » : pas d'angle, il flotte dans le corps.</summary>
public record FicheOrganite(Organite O, string Nom, int Cout, int Max, bool Interne, string Effet, string Source);

public static class Organites
{
    public static readonly FicheOrganite[] Tous =
    {
        new(Organite.Filtre, "Entonnoir cilié", 12, 1, false, "Bouche. Aspire et broute les algues, rejette la chair.", "connu"),
        new(Organite.Machoire, "Crochets", 14, 1, false, "Bouche. Avale les proies, mord les plus grosses. Pas d’algues.", "connu"),
        new(Organite.Trompe, "Trompe", 18, 1, false, "Bouche. Prend tout, mais n’en tire que les deux tiers.", "connu"),
        new(Organite.Flagelle, "Flagelle", 10, 3, false, "Pousse à l’opposé de sa racine : à l’arrière, plein effet ; à l’avant, presque rien.", "connu"),
        new(Organite.Cils, "Cils", 8, 3, false, "Virages plus vifs, arrêt net, et un courant qui rabat la nourriture.", "connu"),
        new(Organite.Tache, "Tache oculaire", 9, 1, false, "Voit plus loin et signale les menaces au bord de l’écran.", "connu"),
        new(Organite.Piquant, "Piquant", 12, 5, false, "Blesse ce qui le touche. Ne protège que son côté.", "Rayonnée, ou capsule"),
        new(Organite.Toxine, "Poche à toxine", 16, 2, true, "Lâche un nuage qui ronge et fait fuir. Coûte du souffle.", "Suceuse, ou capsule"),
        new(Organite.Paroi, "Membrane épaisse", 14, 2, true, "Encaisse beaucoup plus. Alourdit la nage.", "Amibe, ou capsule"),
        new(Organite.Chloroplaste, "Algue captive", 16, 2, true, "Une algue avalée mais jamais digérée : nourrit tant qu’il y a de la lumière.", "Algue dorée"),
    };

    public static FicheOrganite Fiche(Organite o) => Tous[(int)o];
    public static bool Bouche(Organite o) => o <= Organite.Trompe;
    public static readonly Organite[] ConnusAuDepart = { Organite.Filtre, Organite.Machoire, Organite.Trompe, Organite.Flagelle, Organite.Cils, Organite.Tache };
}

/// <summary>Un organite posé ; angle en radians depuis le nez, sens trigonométrique.</summary>
public record struct Pose(Organite O, float Angle);

/// <summary>Ce que le corps sait faire, déduit des organites et des mutations.</summary>
public struct Traits
{
    public float Vitesse, Maniement, Vie, Degats, Vue, Aspiration, Photosynthese, Souffle, Rendement;
    public int Toxines;
    public Regime Regime;
    /// <summary>Rayon de l'écran, en unités du plan de jeu.</summary>
    public readonly bool Voit => Vue > 1.05f;
}

/// <summary>Défaut ou don subi à la renaissance : jamais choisi.</summary>
public record Mutation(string Nom, string Effet, Action<Mutable> Agit);
public class Mutable { public Traits T; }

/// <summary>Plan d'une cellule : ses organites. Sert au joueur comme aux autres espèces.</summary>
public class Plan
{
    public readonly List<Pose> Poses = new();
    public readonly List<Mutation> Mutations = new();

    public Plan() { }
    public Plan(params (Organite O, float Degres)[] p) { foreach (var (o, d) in p) Poses.Add(new Pose(o, Mathf.DegToRad(d))); }

    public Plan Copie() { var p = new Plan(); p.Poses.AddRange(Poses); p.Mutations.AddRange(Mutations); return p; }
    public int Nombre(Organite o) => Poses.Count(p => p.O == o);
    public float AngleBouche => Poses.Where(p => Organites.Bouche(p.O)).Select(p => p.Angle).FirstOrDefault();
    public Regime Regime => Nombre(Organite.Trompe) > 0 ? Regime.Deux : Nombre(Organite.Machoire) > 0 ? Regime.Chair : Regime.Algues;

    public static readonly Mutation[] Defauts =
    {
        new("Membrane fine", "+14 % de vitesse, −20 % de membrane", m => { m.T.Vitesse *= 1.14f; m.T.Vie *= 0.80f; }),
        new("Noyau double", "+25 % de membrane, −8 % de vitesse", m => { m.T.Vie *= 1.25f; m.T.Vitesse *= 0.92f; }),
        new("Appétit creux", "+18 % de nutrition, −15 % de souffle", m => { m.T.Rendement *= 1.18f; m.T.Souffle *= 0.85f; }),
        new("Sang acide", "+30 % de dégâts, −10 % de membrane", m => { m.T.Degats *= 1.30f; m.T.Vie *= 0.90f; }),
        new("Nage tordue", "+35 % de maniement, −7 % de vitesse", m => { m.T.Maniement *= 1.35f; m.T.Vitesse *= 0.93f; }),
    };

    /// <summary>Poussée d'un flagelle selon l'endroit où il est planté : 1 à l'arrière, 0,15 à l'avant.</summary>
    public static float Poussee(float angle) => Mathf.Max(0.15f, -Mathf.Cos(angle));

    public Traits Calcule()
    {
        var t = new Traits { Vitesse = 5.4f, Maniement = 3.4f, Vie = 100, Degats = 14, Vue = 1f, Aspiration = 0.5f, Souffle = 100, Rendement = 1f, Regime = Regime };
        float pousse = 0; foreach (var p in Poses.Where(p => p.O == Organite.Flagelle)) pousse += Poussee(p.Angle);
        t.Vitesse += 2.6f * pousse / (1f + 0.35f * Mathf.Max(0, pousse - 1f));
        int c = Nombre(Organite.Cils); t.Maniement += 1.7f * c; t.Aspiration += 0.55f * c; t.Vitesse += 0.35f * c;
        int e = Nombre(Organite.Paroi); t.Vie += 60 * e; t.Vitesse *= 1f - 0.09f * e;
        t.Degats += Nombre(Organite.Machoire) * 14; t.Rendement = Nombre(Organite.Trompe) > 0 ? 0.68f : 1f;
        t.Aspiration += Nombre(Organite.Filtre) * 0.6f;
        t.Vue += 0.28f * Nombre(Organite.Tache); t.Toxines = Nombre(Organite.Toxine); t.Photosynthese = Nombre(Organite.Chloroplaste);
        var m = new Mutable { T = t }; foreach (var x in Mutations) x.Agit(m); return m.T;
    }

    /// <summary>Dégâts de contact rendus dans une direction (radians depuis le nez).</summary>
    public float Epine(float angle)
    {
        float d = 0; foreach (var p in Poses) if (p.O == Organite.Piquant && Mathf.Abs(Mathf.AngleDifference(p.Angle, angle)) < 0.62f) d += 16;
        return Mathf.Min(d, PiqureMax);
    }
    /// <summary>Au-delà de deux piquants côte à côte, un de plus ne blesse pas davantage : une rayonnée ne tue pas en deux contacts.</summary>
    public const float PiqureMax = 30f;
}

/// <summary>Couleurs d'une cellule (sRGB).</summary>
public class Teintes
{
    public Color Clair = new(0.82f, 0.74f, 0.61f), Ombre = new(0.36f, 0.39f, 0.32f), Lisere = new(0.98f, 0.91f, 0.74f), Dessous = new(0.92f, 0.73f, 0.45f);
    public Color Noyau = new(0.57f, 0.39f, 0.29f), Vacuole = new(0.74f, 0.65f, 0.47f), Cil = new(0.84f, 0.76f, 0.57f), Flagelle = new(0.74f, 0.75f, 0.54f);
    public float Opacite = 0.26f;
}

public enum Conduite { Joueur, Broute, Fuit, Chasse, Guette, Parasite, Derive }

public class Espece
{
    public string Nom, Article; public Conduite Conduite; public Forme Forme; public Plan Plan; public Teintes Teintes = new();
    public float Vitesse, Vie, Degats, RMin, RMax; public int Palier; public Organite? Livre;
    /// <summary>Poids de tirage selon le palier (0 à 4).</summary>
    public float[] Densite;
    /// <summary>Sommets des grandes facettes.</summary>
    public int Frequence = 44;
}

public static class Bestiaire
{
    public static readonly Espece Joueur = new() { Nom = "Toi", Article = "toi", Conduite = Conduite.Joueur, Forme = Forme.Fuseau, Frequence = 46 };

    public static readonly Espece Pantoufle = new()
    {
        Nom = "Brouteuse", Article = "une brouteuse", Conduite = Conduite.Broute, Forme = Forme.Pantoufle, Frequence = 64, Vitesse = 3.4f, Vie = 60, Degats = 8, RMin = 0.45f, RMax = 1.5f, Livre = Organite.Cils,
        Plan = new((Organite.Filtre, 0)), Densite = new[] { 1f, 1.5f, 1.1f, 0.6f, 0.9f },
        Teintes = new() { Clair = new(0.55f, 0.57f, 0.55f), Ombre = new(0.23f, 0.28f, 0.30f), Lisere = new(0.93f, 0.84f, 0.66f), Dessous = new(0.72f, 0.60f, 0.42f), Noyau = new(0.80f, 0.74f, 0.58f), Vacuole = new(0.60f, 0.58f, 0.50f), Cil = new(0.76f, 0.71f, 0.57f), Opacite = 0.56f },
    };
    public static readonly Espece Goutte = new()
    {
        Nom = "Fuyante", Article = "une fuyante", Conduite = Conduite.Fuit, Forme = Forme.Goutte, Vitesse = 5.0f, Vie = 26, Degats = 0, RMin = 0.28f, RMax = 0.72f, Livre = Organite.Flagelle,
        Plan = new((Organite.Filtre, 0), (Organite.Flagelle, 180)), Densite = new[] { 2.2f, 1.6f, 1.6f, 1.2f, 1.3f }, Frequence = 24,
        Teintes = new() { Opacite = 0.42f, Noyau = new(0.74f, 0.48f, 0.34f), Flagelle = new(0.82f, 0.78f, 0.60f) },
    };
    public static readonly Espece Lance = new()
    {
        Nom = "Chasseresse", Article = "une chasseresse", Conduite = Conduite.Chasse, Forme = Forme.Lance, Vitesse = 5.7f, Vie = 90, Degats = 25, RMin = 0.8f, RMax = 2.1f, Livre = Organite.Machoire,
        Plan = new((Organite.Machoire, 0), (Organite.Flagelle, 172), (Organite.Flagelle, 188), (Organite.Tache, 38)), Densite = new[] { 0.7f, 1.1f, 1.4f, 1.3f, 1.8f },
        Teintes = new() { Clair = new(0.60f, 0.45f, 0.41f), Ombre = new(0.17f, 0.14f, 0.17f), Lisere = new(0.96f, 0.72f, 0.55f), Dessous = new(0.70f, 0.34f, 0.24f), Noyau = new(0.46f, 0.17f, 0.16f), Vacuole = new(0.52f, 0.36f, 0.34f), Cil = new(0.80f, 0.62f, 0.50f), Flagelle = new(0.62f, 0.46f, 0.42f), Opacite = 0.68f },
    };
    public static readonly Espece Amibe = new()
    {
        Nom = "Amibe", Article = "une amibe", Conduite = Conduite.Guette, Forme = Forme.Amibe, Vitesse = 1.5f, Vie = 150, Degats = 14, RMin = 1.0f, RMax = 2.6f, Livre = Organite.Paroi, Frequence = 120,
        Plan = new((Organite.Machoire, 0)), Densite = new[] { 0.25f, 0.8f, 0.8f, 1.4f, 0.8f },
        Teintes = new() { Clair = new(0.80f, 0.74f, 0.67f), Ombre = new(0.40f, 0.40f, 0.36f), Noyau = new(0.76f, 0.46f, 0.26f), Dessous = new(0.90f, 0.72f, 0.46f), Opacite = 0.36f },
    };
    public static readonly Espece Larve = new()
    {
        Nom = "Suceuse", Article = "une suceuse", Conduite = Conduite.Parasite, Forme = Forme.Larve, Vitesse = 5.6f, Vie = 16, Degats = 3, RMin = 0.24f, RMax = 0.34f, Livre = Organite.Toxine, Frequence = 24,
        Plan = new((Organite.Trompe, 0)), Densite = new[] { 0f, 0.5f, 0.7f, 1.4f, 0.7f },
        Teintes = new() { Clair = new(0.64f, 0.52f, 0.54f), Ombre = new(0.24f, 0.16f, 0.21f), Lisere = new(0.92f, 0.74f, 0.70f), Dessous = new(0.58f, 0.30f, 0.28f), Noyau = new(0.55f, 0.12f, 0.16f), Vacuole = new(0.62f, 0.30f, 0.36f), Cil = new(0.78f, 0.58f, 0.60f), Flagelle = new(0.74f, 0.52f, 0.56f), Opacite = 0.72f },
    };
    public static readonly Espece Astre = new()
    {
        Nom = "Rayonnée", Article = "une rayonnée", Conduite = Conduite.Derive, Forme = Forme.Astre, Vitesse = 0.5f, Vie = 70, Degats = 0, RMin = 0.55f, RMax = 1.35f, Livre = Organite.Piquant, Frequence = 40,
        Plan = new(Enumerable.Range(0, 16).Select(i => (Organite.Piquant, i * 22.5f + 9f)).ToArray()), Densite = new[] { 0.3f, 0.7f, 0.8f, 0.8f, 0.9f },
        Teintes = new() { Clair = new(0.72f, 0.76f, 0.70f), Ombre = new(0.24f, 0.33f, 0.36f), Lisere = new(0.90f, 0.95f, 0.86f), Dessous = new(0.60f, 0.66f, 0.50f), Noyau = new(0.80f, 0.62f, 0.30f), Vacuole = new(0.55f, 0.62f, 0.55f), Cil = new(0.86f, 0.86f, 0.74f), Opacite = 0.45f },
    };

    public static readonly Espece[] Tous = { Pantoufle, Goutte, Lance, Amibe, Larve, Astre };
}

/// <summary>Une échelle du monde : couleurs de l'eau, viscosité, courants, lumière.</summary>
public record Palier(string Nom, string Sous, string Taille, Color Haut, Color Milieu, Color Bas, Color Lueur, float ForceLueur, Color Fond,
    float Viscosite, float Courant, float Obscurite, float Algues, float TailleMin, float TailleMax);

public static class Paliers
{
    // Viscosité : à petite taille l'eau est un sirop (on s'arrête dès qu'on cesse de nager), à grande taille on glisse.
    public static readonly Palier[] Tous =
    {
        new("La goutte", "L’eau est épaisse. Tu t’arrêtes dès que tu cesses de nager.", "µm", C(0x2f5f60), C(0x24585b), C(0x2b6565), C(0xb4d8b4), 1.0f, C(0x6f8f7c), 7.0f, 0.0f, 0.0f, 1.25f, 12, 30),
        new("Le voile vert", "Les algues étouffent la lumière. Quelque chose broute, quelque chose guette.", "µm", C(0x3c6448), C(0x23513f), C(0x1c4238), C(0xc4dc92), 0.95f, C(0x5f7a56), 4.8f, 0.5f, 0.10f, 1.6f, 30, 80),
        new("Le courant", "L’eau se met à courir. Laisse-toi porter, ou lutte.", "µm", C(0x2e6478), C(0x1f4f63), C(0x1c4a58), C(0xa8dce0), 1.0f, C(0x64868a), 3.4f, 2.6f, 0.05f, 1.0f, 80, 210),
        new("La vase", "Plus de jour ici. Ce qui ne bouge pas n’existe pas.", "µm", C(0x2a3a38), C(0x1c2c2e), C(0x231f1c), C(0x9aa67a), 0.45f, C(0x4c4436), 2.5f, 0.6f, 0.88f, 0.8f, 210, 560),
        new("L’estran", "La lumière, le bord du monde. Tu es presque quelqu’un.", "µm", C(0x4d8078), C(0x2b6a6e), C(0x24595c), C(0xffe2ac), 1.25f, C(0x9a8a66), 1.7f, 1.5f, 0.0f, 1.1f, 560, 1500),
    };
    static Color C(uint h) => new(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

    /// <summary>Taille lisible de la cellule, d'après le palier et la croissance.</summary>
    public static string Mesure(int p, float croissance)
    {
        float t = Tous[p].TailleMin * Mathf.Pow(Tous[p].TailleMax / Tous[p].TailleMin, croissance);
        return t < 1000 ? $"{t:0} µm" : $"{(t / 1000f).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))} mm";
    }
}
