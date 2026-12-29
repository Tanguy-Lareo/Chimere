using Godot;

namespace Chimere.Core;

/// <summary>
/// Le rythme d'une partie sur une planète : tout ce qui décide de la durée des âges et du secours apporté à une bête en détresse.
/// Un seul endroit, exprès : changer un nombre ici suffit. Pour en voir l'effet : « tools/ages.sh » (voir docs/spec-poc.md, 7.2).
/// </summary>
public static class Rythme
{
    // ---------- Âges ----------

    /// <summary>Capital d'ADN qui ouvre chaque âge, du premier au sixième.</summary>
    public static readonly int[] Seuils = { 0, 220, 360, 560, 840, 1200 };
    /// <summary>Tout gain d'ADN est multiplié par ce nombre, selon l'âge où l'on est : les âges coûtent de plus en plus, une lignée ancienne apprend plus vite.</summary>
    public static readonly float[] Elan = { 1f, 1f, 1.3f, 1.5f, 1.8f, 1.8f };
    public static int Gain(int adn, int age) => adn <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(adn * Elan[Mathf.Clamp(age, 0, Elan.Length - 1)]));

    // ---------- Gains ----------

    public const int Fruit = 2, Plante = 3, Proie = 3, Poisson = 3, Carcasse = 3;
    /// <summary>En plus du repas : première bouchée d'une espèce.</summary>
    public const int Gout = 8;
    public const int Alliance = 25, AllianceConnue = 6;
    /// <summary>Une bête abattue rapporte son propre prix (Espece.Adn, de 2 à 14) multiplié par ceci.</summary>
    public const float Victoire = 2f;
    public const int Lieu = 20, LieuProfond = 45, LieuCarcasse = 15, LieuGouffre = 40, LieuOeufs = 20, LieuEnlises = 15;
    public const int Terre = 5;

    // ---------- Mort ----------

    /// <summary>Part de l'ADN non dépensé que la mort emporte, et ce qu'elle ne dépasse jamais : un lieu à retrouver, pas une demi-heure à refaire.</summary>
    public const float MortPart = 0.2f; public const int MortMax = 25;

    /// <summary>ADN en réserve à partir duquel le conseil rappelle qu'il se perd et se dépense au nid.</summary>
    public const int Reserve = 120;

    // ---------- Besoins ----------

    /// <summary>Secondes pour vider cent points de jauge, sans courir, dans un pays tempéré (le désert et les terres brûlées vont jusqu'à deux fois plus vite, voir Biomes).</summary>
    public const float FaimVide = 480f, SoifVide = 500f;
    /// <summary>Courir creuse et assèche d'autant plus vite.</summary>
    public const float FaimEffort = 1.9f, SoifEffort = 1.7f;

    // ---------- Secours du monde (World/Pistes.cs) ----------

    /// <summary>Part de la jauge de soif sous laquelle les traces des bêtes qui vont boire, la nuée et les oiseaux se remarquent.</summary>
    public const float SoifTraces = 0.65f;
    /// <summary>Parts de soif et de faim sous lesquelles une bête arrêtée flaire ce qui lui manque.</summary>
    public const float SoifOdeur = 0.40f, FaimOdeur = 0.35f;
    /// <summary>Immobilité avant de flairer, durée de l'odeur visible, repos avant la suivante (s).</summary>
    public const float OdeurArret = 0.8f, OdeurDuree = 6f, OdeurRepos = 3f;
    /// <summary>Distance de marche jusqu'où l'on devine une eau douce (m), et jusqu'où porte l'odeur de la nourriture (m).</summary>
    public const float PorteeEau = 1000f, PorteeOdeurFaim = 160f;
}
