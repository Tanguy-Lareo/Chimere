using System;
using Godot;

namespace Chimere.World;

/// <summary>Ciel, lumière et brume d'un biome. Couleurs en sRGB ; tout se mélange d'un biome à l'autre.</summary>
public struct Climat
{
    public Color CielHaut, CielBas, NuageClair, NuageSombre, Astre, Brume, Soleil, Ambiante;
    /// <summary>Part du ciel couverte de nuages, 0 à 1.</summary>
    public float Couvert;
    public float ForceSoleil, ForceAmbiante, Densite, Saturation, Exposition;
    /// <summary>Étoiles et voiles d'aurore dans un ciel sombre, 0 à 1.</summary>
    public float Aurore;

    static Color M(Color a, Color b, float p) => new(a.R + b.R * p, a.G + b.G * p, a.B + b.B * p);

    /// <summary>Ajoute un climat pondéré (somme des poids = 1).</summary>
    public void Ajoute(in Climat c, float p)
    {
        CielHaut = M(CielHaut, c.CielHaut, p); CielBas = M(CielBas, c.CielBas, p); NuageClair = M(NuageClair, c.NuageClair, p); NuageSombre = M(NuageSombre, c.NuageSombre, p);
        Astre = M(Astre, c.Astre, p); Brume = M(Brume, c.Brume, p); Soleil = M(Soleil, c.Soleil, p); Ambiante = M(Ambiante, c.Ambiante, p);
        Couvert += c.Couvert * p; ForceSoleil += c.ForceSoleil * p; ForceAmbiante += c.ForceAmbiante * p;
        Densite += c.Densite * p; Saturation += c.Saturation * p; Exposition += c.Exposition * p; Aurore += c.Aurore * p;
    }

    public static Climat Fondu(in Climat a, in Climat b, float t)
    {
        var r = new Climat();
        r.Ajoute(a, 1 - t); r.Ajoute(b, t);
        return r;
    }
}

/// <summary>Un biome : place sur l'île, couleurs du sol et de l'herbe, eau, climat, effet sur la survie.</summary>
public class Biome
{
    public Zone Zone;
    public string Nom;
    public Vector2 Centre;
    /// <summary>Rayon et largeur de frontière (m).</summary>
    public float Rayon, Fondu = 7f;
    /// <summary>Sol : deux teintes en grandes plages, une troisième en taches.</summary>
    public Color Sol1, Sol2, Tache;
    public Color Greve = new(0.40f, 0.37f, 0.32f), Roche = new(0.36f, 0.355f, 0.36f);
    public Color Herbe1, Herbe2, HerbeTache;
    /// <summary>Densité de l'herbe rase et des herbes hautes, 0 à 1.</summary>
    public float Rase, Haute;
    public Color Eau; public float Trouble = 1.2f;
    /// <summary>La bête peut y brouter.</summary>
    public bool Broute;
    public float Soif = 1f, Faim = 1f, Repos = 1f;
    /// <summary>Pelage des proies ; transparent : pas de proies ici.</summary>
    public Color Pelage = new(0, 0, 0, 0);
    public Climat Climat;
}

/// <summary>
/// Table des biomes, dans l'ordre de l'énumération <see cref="Zone"/>. Palette tirée des images 02, 04 et 06 ;
/// le marais garde celle des images 07 et 08.
/// </summary>
public static class Biomes
{
    static Color C(float r, float g, float b) => new(r, g, b);

    public static readonly Biome[] Tous =
    {
        new()
        {
            Zone = Zone.Prairie, Nom = "La grande prairie",
            Sol1 = C(0.36f, 0.40f, 0.17f), Sol2 = C(0.47f, 0.44f, 0.21f), Tache = C(0.45f, 0.33f, 0.19f), Greve = C(0.62f, 0.52f, 0.37f),
            Herbe1 = C(0.42f, 0.50f, 0.19f), Herbe2 = C(0.62f, 0.58f, 0.27f), HerbeTache = C(0.52f, 0.40f, 0.20f), Rase = 1f, Haute = 0.8f,
            Eau = C(0.10f, 0.24f, 0.27f), Trouble = 0.9f, Broute = true, Pelage = C(0.42f, 0.32f, 0.22f),
            Climat = new() { CielHaut = C(0.36f, 0.52f, 0.70f), CielBas = C(0.86f, 0.76f, 0.62f), NuageClair = C(0.98f, 0.90f, 0.78f), NuageSombre = C(0.62f, 0.60f, 0.64f), Astre = C(1f, 0.86f, 0.60f), Brume = C(0.70f, 0.68f, 0.62f),
                Soleil = C(1f, 0.88f, 0.68f), Ambiante = C(0.62f, 0.68f, 0.78f), Couvert = 0.42f, ForceSoleil = 2.3f, ForceAmbiante = 1.0f, Densite = 0.0030f, Saturation = 1.0f, Exposition = 1.0f },
        },
        new()
        {
            Zone = Zone.Marais, Nom = "Le marais noir", Centre = new(-98, 4), Rayon = 72,
            Sol1 = C(0.12f, 0.115f, 0.10f), Sol2 = C(0.21f, 0.205f, 0.13f), Tache = C(0.19f, 0.16f, 0.11f), Greve = C(0.22f, 0.21f, 0.20f), Roche = C(0.21f, 0.215f, 0.225f),
            Herbe1 = C(0.30f, 0.29f, 0.17f), Herbe2 = C(0.37f, 0.33f, 0.20f), HerbeTache = C(0.33f, 0.21f, 0.13f), Rase = 0.75f, Haute = 0.9f,
            Eau = C(0.055f, 0.070f, 0.072f), Trouble = 2.6f, Broute = true,
            Climat = new() { CielHaut = C(0.36f, 0.385f, 0.40f), CielBas = C(0.40f, 0.42f, 0.43f), NuageClair = C(0.17f, 0.185f, 0.20f), NuageSombre = C(0.14f, 0.155f, 0.17f), Astre = C(0.95f, 0.88f, 0.76f), Brume = C(0.31f, 0.335f, 0.345f),
                Soleil = C(1f, 0.92f, 0.78f), Ambiante = C(0.42f, 0.45f, 0.48f), Couvert = 1f, ForceSoleil = 1.6f, ForceAmbiante = 2.0f, Densite = 0.0085f, Saturation = 0.88f, Exposition = 1.18f },
        },
        new()
        {
            Zone = Zone.Desert, Nom = "Le désert d’os", Centre = new(104, 2), Rayon = 80, Fondu = 8,
            Sol1 = C(0.72f, 0.54f, 0.35f), Sol2 = C(0.83f, 0.66f, 0.45f), Tache = C(0.76f, 0.55f, 0.36f), Greve = C(0.80f, 0.66f, 0.47f), Roche = C(0.60f, 0.38f, 0.28f),
            Herbe1 = C(0.58f, 0.50f, 0.28f), Herbe2 = C(0.66f, 0.56f, 0.33f), HerbeTache = C(0.55f, 0.42f, 0.25f), Rase = 0.015f, Haute = 0.05f,
            Eau = C(0.10f, 0.30f, 0.34f), Soif = 2f, Pelage = C(0.68f, 0.53f, 0.36f),
            Climat = new() { CielHaut = C(0.34f, 0.55f, 0.76f), CielBas = C(0.94f, 0.80f, 0.60f), NuageClair = C(1f, 0.93f, 0.82f), NuageSombre = C(0.80f, 0.68f, 0.58f), Astre = C(1f, 0.90f, 0.66f), Brume = C(0.84f, 0.71f, 0.54f),
                Soleil = C(1f, 0.90f, 0.72f), Ambiante = C(0.72f, 0.68f, 0.68f), Couvert = 0.16f, ForceSoleil = 2.3f, ForceAmbiante = 0.95f, Densite = 0.0034f, Saturation = 1.0f, Exposition = 0.95f },
        },
        new()
        {
            Zone = Zone.Bosquet, Nom = "Le bosquet noueux", Centre = new(-4, -112), Rayon = 74,
            Sol1 = C(0.27f, 0.30f, 0.14f), Sol2 = C(0.35f, 0.37f, 0.17f), Tache = C(0.34f, 0.26f, 0.17f), Roche = C(0.40f, 0.39f, 0.385f),
            Herbe1 = C(0.32f, 0.40f, 0.16f), Herbe2 = C(0.45f, 0.48f, 0.21f), HerbeTache = C(0.42f, 0.34f, 0.17f), Rase = 0.7f, Haute = 0.5f,
            Eau = C(0.09f, 0.21f, 0.22f), Broute = true, Pelage = C(0.36f, 0.25f, 0.17f),
            Climat = new() { CielHaut = C(0.38f, 0.52f, 0.62f), CielBas = C(0.80f, 0.76f, 0.62f), NuageClair = C(0.90f, 0.86f, 0.76f), NuageSombre = C(0.52f, 0.54f, 0.56f), Astre = C(1f, 0.88f, 0.64f), Brume = C(0.60f, 0.64f, 0.56f),
                Soleil = C(1f, 0.90f, 0.70f), Ambiante = C(0.60f, 0.68f, 0.66f), Couvert = 0.55f, ForceSoleil = 2.2f, ForceAmbiante = 1.05f, Densite = 0.0042f, Saturation = 1.0f, Exposition = 1.02f },
        },
        new()
        {
            Zone = Zone.Jungle, Nom = "La jungle moite", Centre = new(-172, 142), Rayon = 90,
            Sol1 = C(0.22f, 0.27f, 0.11f), Sol2 = C(0.29f, 0.36f, 0.13f), Tache = C(0.33f, 0.23f, 0.14f), Greve = C(0.66f, 0.56f, 0.40f), Roche = C(0.30f, 0.34f, 0.28f),
            Herbe1 = C(0.22f, 0.42f, 0.15f), Herbe2 = C(0.40f, 0.54f, 0.18f), HerbeTache = C(0.18f, 0.36f, 0.20f), Rase = 0.65f, Haute = 0.75f,
            Eau = C(0.08f, 0.27f, 0.20f), Trouble = 1.1f, Broute = true, Repos = 0.85f, Pelage = C(0.46f, 0.23f, 0.13f),
            Climat = new() { CielHaut = C(0.42f, 0.60f, 0.62f), CielBas = C(0.78f, 0.82f, 0.62f), NuageClair = C(0.94f, 0.94f, 0.82f), NuageSombre = C(0.58f, 0.66f, 0.62f), Astre = C(1f, 0.95f, 0.70f), Brume = C(0.54f, 0.66f, 0.50f),
                Soleil = C(1f, 0.95f, 0.74f), Ambiante = C(0.58f, 0.74f, 0.62f), Couvert = 0.5f, ForceSoleil = 2.3f, ForceAmbiante = 1.15f, Densite = 0.0075f, Saturation = 1.06f, Exposition = 1.05f },
        },
        new()
        {
            Zone = Zone.Savane, Nom = "La savane rouge", Centre = new(176, 152), Rayon = 92,
            Sol1 = C(0.60f, 0.33f, 0.19f), Sol2 = C(0.68f, 0.43f, 0.24f), Tache = C(0.62f, 0.49f, 0.25f), Greve = C(0.74f, 0.53f, 0.35f), Roche = C(0.56f, 0.30f, 0.20f),
            Herbe1 = C(0.70f, 0.54f, 0.24f), Herbe2 = C(0.80f, 0.66f, 0.32f), HerbeTache = C(0.62f, 0.38f, 0.18f), Rase = 0.42f, Haute = 0.65f,
            Eau = C(0.16f, 0.27f, 0.26f), Broute = true, Soif = 1.35f, Pelage = C(0.62f, 0.40f, 0.22f),
            Climat = new() { CielHaut = C(0.46f, 0.47f, 0.66f), CielBas = C(0.98f, 0.66f, 0.42f), NuageClair = C(1f, 0.78f, 0.58f), NuageSombre = C(0.74f, 0.50f, 0.50f), Astre = C(1f, 0.72f, 0.38f), Brume = C(0.84f, 0.58f, 0.42f),
                Soleil = C(1f, 0.76f, 0.50f), Ambiante = C(0.72f, 0.62f, 0.70f), Couvert = 0.36f, ForceSoleil = 2.5f, ForceAmbiante = 1.0f, Densite = 0.0030f, Saturation = 1.02f, Exposition = 1.0f },
        },
        new()
        {
            Zone = Zone.Neige, Nom = "Les cimes blanches", Centre = new(152, -168), Rayon = 92,
            Sol1 = C(0.80f, 0.84f, 0.90f), Sol2 = C(0.90f, 0.92f, 0.95f), Tache = C(0.72f, 0.78f, 0.87f), Greve = C(0.52f, 0.54f, 0.58f), Roche = C(0.40f, 0.43f, 0.49f),
            Herbe1 = C(0.62f, 0.64f, 0.60f), Herbe2 = C(0.74f, 0.75f, 0.70f), HerbeTache = C(0.52f, 0.50f, 0.42f), Rase = 0.03f, Haute = 0.10f,
            Eau = C(0.10f, 0.27f, 0.37f), Trouble = 0.8f, Faim = 1.6f, Repos = 0.7f, Pelage = C(0.86f, 0.87f, 0.90f),
            Climat = new() { CielHaut = C(0.40f, 0.58f, 0.78f), CielBas = C(0.82f, 0.86f, 0.92f), NuageClair = C(0.97f, 0.97f, 0.98f), NuageSombre = C(0.66f, 0.71f, 0.79f), Astre = C(1f, 0.93f, 0.80f), Brume = C(0.74f, 0.80f, 0.88f),
                Soleil = C(1f, 0.92f, 0.80f), Ambiante = C(0.60f, 0.70f, 0.86f), Couvert = 0.5f, ForceSoleil = 1.7f, ForceAmbiante = 0.85f, Densite = 0.0050f, Saturation = 0.96f, Exposition = 0.88f },
        },
        new()
        {
            Zone = Zone.Lagon, Nom = "Le lagon", Centre = new(8, 236), Rayon = 86,
            Sol1 = C(0.84f, 0.76f, 0.58f), Sol2 = C(0.92f, 0.85f, 0.69f), Tache = C(0.80f, 0.70f, 0.52f), Greve = C(0.90f, 0.82f, 0.65f), Roche = C(0.50f, 0.47f, 0.44f),
            Herbe1 = C(0.42f, 0.52f, 0.22f), Herbe2 = C(0.62f, 0.62f, 0.32f), HerbeTache = C(0.52f, 0.52f, 0.26f), Rase = 0.05f, Haute = 0.14f,
            Eau = C(0.13f, 0.62f, 0.62f), Trouble = 0.42f,
            Climat = new() { CielHaut = C(0.28f, 0.56f, 0.80f), CielBas = C(0.82f, 0.88f, 0.86f), NuageClair = C(1f, 0.97f, 0.91f), NuageSombre = C(0.70f, 0.76f, 0.82f), Astre = C(1f, 0.94f, 0.76f), Brume = C(0.72f, 0.82f, 0.84f),
                Soleil = C(1f, 0.94f, 0.80f), Ambiante = C(0.62f, 0.76f, 0.84f), Couvert = 0.28f, ForceSoleil = 2.2f, ForceAmbiante = 1.0f, Densite = 0.0024f, Saturation = 1.06f, Exposition = 0.95f },
        },
        new()
        {
            Zone = Zone.Champignons, Nom = "La vallée des spores", Centre = new(-166, -152), Rayon = 86,
            Sol1 = C(0.25f, 0.27f, 0.29f), Sol2 = C(0.28f, 0.35f, 0.31f), Tache = C(0.36f, 0.29f, 0.32f), Greve = C(0.38f, 0.35f, 0.40f), Roche = C(0.33f, 0.31f, 0.40f),
            Herbe1 = C(0.25f, 0.42f, 0.37f), Herbe2 = C(0.40f, 0.42f, 0.46f), HerbeTache = C(0.48f, 0.34f, 0.40f), Rase = 0.5f, Haute = 0.35f,
            Eau = C(0.08f, 0.38f, 0.42f), Trouble = 0.8f, Broute = true, Pelage = C(0.44f, 0.38f, 0.54f),
            Climat = new() { CielHaut = C(0.30f, 0.38f, 0.50f), CielBas = C(0.66f, 0.60f, 0.62f), NuageClair = C(0.74f, 0.68f, 0.68f), NuageSombre = C(0.36f, 0.40f, 0.48f), Astre = C(1f, 0.78f, 0.66f), Brume = C(0.44f, 0.47f, 0.53f),
                Soleil = C(1f, 0.84f, 0.72f), Ambiante = C(0.54f, 0.62f, 0.72f), Couvert = 0.68f, ForceSoleil = 1.8f, ForceAmbiante = 1.2f, Densite = 0.0068f, Saturation = 1.0f, Exposition = 1.02f },
        },
        // La mer garde sa place dans l'énumération ; son poids reste toujours nul (la submersion se lit avec Mer()).
        new() { Zone = Zone.Mer, Nom = "La mer" },

        // ---------- Biomes spéciaux : seulement sur les planètes, voir Speciaux.cs ----------
        new()
        {
            Zone = Zone.Feu, Nom = "Les terres de feu",
            Sol1 = C(0.115f, 0.108f, 0.112f), Sol2 = C(0.185f, 0.170f, 0.165f), Tache = C(0.215f, 0.135f, 0.105f), Greve = C(0.10f, 0.10f, 0.105f), Roche = C(0.135f, 0.125f, 0.13f),
            Herbe1 = C(0.16f, 0.13f, 0.11f), Herbe2 = C(0.24f, 0.17f, 0.12f), HerbeTache = C(0.30f, 0.14f, 0.07f), Rase = 0.02f, Haute = 0.05f,
            Eau = C(0.05f, 0.09f, 0.10f), Trouble = 2.2f, Soif = 2.1f, Repos = 0.8f, Pelage = C(0.20f, 0.15f, 0.13f),
            Climat = new() { CielHaut = C(0.155f, 0.125f, 0.135f), CielBas = C(0.62f, 0.29f, 0.15f), NuageClair = C(0.40f, 0.24f, 0.19f), NuageSombre = C(0.115f, 0.095f, 0.10f), Astre = C(1f, 0.48f, 0.20f), Brume = C(0.285f, 0.185f, 0.155f),
                Soleil = C(1f, 0.66f, 0.44f), Ambiante = C(0.54f, 0.46f, 0.46f), Couvert = 0.88f, ForceSoleil = 1.5f, ForceAmbiante = 1.7f, Densite = 0.0040f, Saturation = 1.02f, Exposition = 1.12f },
        },
        new()
        {
            Zone = Zone.Soufre, Nom = "Les champs de soufre",
            Sol1 = C(0.70f, 0.60f, 0.27f), Sol2 = C(0.72f, 0.69f, 0.56f), Tache = C(0.55f, 0.36f, 0.17f), Greve = C(0.60f, 0.56f, 0.42f), Roche = C(0.42f, 0.38f, 0.30f),
            Herbe1 = C(0.42f, 0.36f, 0.20f), Herbe2 = C(0.55f, 0.47f, 0.24f), HerbeTache = C(0.40f, 0.26f, 0.14f), Rase = 0.015f, Haute = 0.05f,
            Eau = C(0.12f, 0.36f, 0.36f), Trouble = 1.4f, Soif = 1.5f, Repos = 0.75f, Pelage = C(0.62f, 0.54f, 0.34f),
            Climat = new() { CielHaut = C(0.40f, 0.43f, 0.40f), CielBas = C(0.76f, 0.69f, 0.46f), NuageClair = C(0.74f, 0.70f, 0.55f), NuageSombre = C(0.38f, 0.375f, 0.33f), Astre = C(1f, 0.92f, 0.60f), Brume = C(0.60f, 0.57f, 0.41f),
                Soleil = C(1f, 0.92f, 0.70f), Ambiante = C(0.62f, 0.63f, 0.56f), Couvert = 0.78f, ForceSoleil = 1.8f, ForceAmbiante = 1.05f, Densite = 0.0052f, Saturation = 1.0f, Exposition = 0.95f },
        },
        new()
        {
            Zone = Zone.Cristal, Nom = "La forêt de cristal",
            Sol1 = C(0.215f, 0.225f, 0.255f), Sol2 = C(0.300f, 0.305f, 0.345f), Tache = C(0.245f, 0.280f, 0.305f), Greve = C(0.22f, 0.23f, 0.27f), Roche = C(0.15f, 0.155f, 0.19f),
            Herbe1 = C(0.20f, 0.26f, 0.36f), Herbe2 = C(0.30f, 0.30f, 0.46f), HerbeTache = C(0.22f, 0.36f, 0.42f), Rase = 0f, Haute = 0f,
            Eau = C(0.06f, 0.16f, 0.30f), Trouble = 0.7f, Faim = 1.35f, Repos = 1.7f, Pelage = C(0.42f, 0.44f, 0.60f),
            Climat = new() { CielHaut = C(0.050f, 0.062f, 0.125f), CielBas = C(0.235f, 0.285f, 0.365f), NuageClair = C(0.27f, 0.30f, 0.40f), NuageSombre = C(0.080f, 0.092f, 0.150f), Astre = C(0.72f, 0.84f, 0.96f), Brume = C(0.180f, 0.220f, 0.290f),
                Soleil = C(0.72f, 0.84f, 0.98f), Ambiante = C(0.44f, 0.51f, 0.63f), Couvert = 0.42f, ForceSoleil = 1.35f, ForceAmbiante = 1.80f, Densite = 0.0078f, Saturation = 0.92f, Exposition = 1.14f, Aurore = 0.6f },
        },
        new()
        {
            Zone = Zone.Foudre, Nom = "Les terres foudroyées",
            Sol1 = C(0.080f, 0.083f, 0.096f), Sol2 = C(0.120f, 0.122f, 0.138f), Tache = C(0.145f, 0.138f, 0.140f), Greve = C(0.14f, 0.145f, 0.16f), Roche = C(0.16f, 0.165f, 0.185f),
            Herbe1 = C(0.17f, 0.165f, 0.15f), Herbe2 = C(0.27f, 0.25f, 0.21f), HerbeTache = C(0.13f, 0.13f, 0.14f), Rase = 0.20f, Haute = 0.30f,
            Eau = C(0.05f, 0.07f, 0.09f), Trouble = 2.2f, Repos = 0.8f, Pelage = C(0.26f, 0.27f, 0.31f),
            Climat = new() { CielHaut = C(0.135f, 0.15f, 0.195f), CielBas = C(0.30f, 0.325f, 0.39f), NuageClair = C(0.21f, 0.225f, 0.28f), NuageSombre = C(0.070f, 0.075f, 0.10f), Astre = C(0.60f, 0.70f, 0.95f), Brume = C(0.195f, 0.21f, 0.255f),
                Soleil = C(0.78f, 0.85f, 1f), Ambiante = C(0.40f, 0.44f, 0.55f), Couvert = 1f, ForceSoleil = 1.05f, ForceAmbiante = 1.7f, Densite = 0.0058f, Saturation = 0.92f, Exposition = 1.18f },
        },
        new()
        {
            Zone = Zone.Montagne, Nom = "Les montagnes creuses",
            Sol1 = C(0.27f, 0.275f, 0.255f), Sol2 = C(0.34f, 0.335f, 0.30f), Tache = C(0.23f, 0.235f, 0.245f), Greve = C(0.32f, 0.32f, 0.33f), Roche = C(0.235f, 0.245f, 0.27f),
            Herbe1 = C(0.33f, 0.34f, 0.24f), Herbe2 = C(0.45f, 0.43f, 0.31f), HerbeTache = C(0.36f, 0.30f, 0.22f), Rase = 0.22f, Haute = 0.20f,
            Eau = C(0.030f, 0.042f, 0.052f), Trouble = 2.4f, Broute = true, Soif = 1.1f, Repos = 0.85f, Pelage = C(0.40f, 0.40f, 0.42f),
            Climat = new() { CielHaut = C(0.27f, 0.32f, 0.40f), CielBas = C(0.55f, 0.57f, 0.60f), NuageClair = C(0.56f, 0.58f, 0.62f), NuageSombre = C(0.25f, 0.275f, 0.32f), Astre = C(1f, 0.88f, 0.72f), Brume = C(0.42f, 0.455f, 0.50f),
                Soleil = C(1f, 0.90f, 0.78f), Ambiante = C(0.48f, 0.54f, 0.62f), Couvert = 0.80f, ForceSoleil = 1.75f, ForceAmbiante = 1.35f, Densite = 0.0048f, Saturation = 0.90f, Exposition = 1.08f },
        },
    };

    /// <summary>Cases des tableaux de poids, indexés par <see cref="Zone"/> (la case de la mer reste vide).</summary>
    public static readonly int Nb = Tous.Length;
    /// <summary>Les neuf premiers biomes : ceux de l'île, et la base de toute planète.</summary>
    public const int NbBase = 9;
    public static readonly Zone[] Speciaux = { Zone.Feu, Zone.Soufre, Zone.Cristal, Zone.Foudre };   // les montagnes creuses ont leurs propres règles : voir Creux.cs
    public static bool Special(Zone z) => z > Zone.Mer;
    /// <summary>Tous les biomes de terre, sans la mer.</summary>
    public static readonly Zone[] Terres = Array.FindAll(Enum.GetValues<Zone>(), z => z != Zone.Mer);
    public static readonly Color EauMer = new(0.07f, 0.30f, 0.42f);
    public static Biome De(Zone z) => z == Zone.Mer ? null : Tous[(int)z];
    public static string Nom(Zone z) => De(z)?.Nom ?? "La mer";

    /// <summary>Mélange de couleurs selon les poids des biomes.</summary>
    public static Color Fond(ReadOnlySpan<float> w, Func<Biome, Color> quoi)
    {
        float r = 0, g = 0, b = 0;
        for (int i = 0; i < Tous.Length; i++) if (w[i] > 0.002f) { var c = quoi(Tous[i]); r += c.R * w[i]; g += c.G * w[i]; b += c.B * w[i]; }
        return new Color(r, g, b);
    }
}
