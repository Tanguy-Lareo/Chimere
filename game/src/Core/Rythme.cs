using Godot;

namespace Chimere.Core;

/// <summary>Où vit la bête jouée ; l'ordre est celui des lignes de <see cref="Rythme.Elan"/>.</summary>
public enum Vie { Terre, Eau, Air }

/// <summary>
/// Le rythme d'une partie sur une planète : tout ce qui décide de la durée des âges et du secours apporté à une bête en détresse.
/// Un seul endroit, exprès : changer un nombre ici suffit. Pour en voir l'effet : « tools/ages.sh » (voir docs/spec-poc.md, 7.2).
/// </summary>
public static class Rythme
{
    // ---------- Âges ----------

    /// <summary>Capital d'ADN qui ouvre chaque âge, du premier au sixième.</summary>
    public static readonly int[] Seuils = { 0, 220, 360, 560, 840, 1200 };
    /// <summary>Tout gain d'ADN est multiplié par ce nombre, selon le milieu de la bête et l'âge où elle en est (du premier au sixième). Les derniers âges coûtent davantage : une lignée ancienne apprend plus vite.
    /// En vol, un lieu n'est jamais loin : chacun apprend moins.</summary>
    public static readonly float[][] Elan =
    {
        new[] { 1f, 1f, 0.85f, 0.8f, 1.1f, 1.1f },   // terre
        new[] { 1f, 1f, 1.0f, 1.1f, 1.3f, 1.3f },   // eau
        new[] { 1f, 0.8f, 0.4f, 0.6f, 0.75f, 0.75f },   // air
    };
    public static int Gain(int adn, int age, Vie vie = Vie.Terre) { var e = Elan[(int)vie]; return adn <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(adn * e[Mathf.Clamp(age, 0, e.Length - 1)])); }

    // ---------- Gains ----------

    public const int Fruit = 2, Plante = 3, Proie = 3, Poisson = 3, Carcasse = 3;
    /// <summary>En plus du repas : première bouchée d'une espèce.</summary>
    public const int Gout = 8;
    public const int Alliance = 25, AllianceConnue = 6;
    /// <summary>Une bête abattue rapporte son propre prix (Espece.Adn, de 2 à 14) multiplié par ceci.</summary>
    public const float Victoire = 2f;
    /// <summary>Alliances et victoires, multipliées encore par ceci selon le milieu et l'âge : à terre, où tout est loin, une rencontre vaut presque un lieu.</summary>
    public static readonly float[][] Rencontres =
    {
        new[] { 1f, 1f, 1f, 1.3f, 1.3f, 1.3f },   // terre
        new[] { 1f, 1f, 1f, 1f, 1f, 1f },   // eau
        new[] { 1f, 1f, 1f, 1f, 1f, 1f },   // air
    };
    /// <summary>Première victoire sur une espèce, en plus du prix de la bête, et l'âge (0 pour le premier) à partir duquel elle compte.</summary>
    public const int Premiere = 12, PremiereDes = 3;
    public const int Lieu = 20, LieuProfond = 45, LieuCarcasse = 15, LieuGouffre = 40, LieuOeufs = 20, LieuEnlises = 15;
    public const int Terre = 5;
    /// <summary>Un lieu loin du nid apprend davantage, car il faut y aller et en revenir : au-delà de LoinDe mètres, un ADN de plus tous les LoinPas mètres (terre, eau, air), LoinMax au plus.
    /// Sans cela, un monde aux lieux écartés demande trois fois plus de temps qu'un autre.</summary>
    public const float LoinDe = 250f; public static readonly float[] LoinPas = { 40f, 40f, 80f }; public const int LoinMax = 20;
    public static int Loin(float metres, Vie vie) => Mathf.Clamp(Mathf.FloorToInt((metres - LoinDe) / LoinPas[(int)vie]), 0, LoinMax);

    // ---------- Le monde autour du nid (World/Etapes.cs) : ces nombres changent les planètes ----------

    /// <summary>Lieux ajoutés à terre autour du premier nid : combien, de quelle distance à quelle distance (m), et l'écart qu'ils gardent entre eux et avec les autres.</summary>
    public const int LieuxProches = 9; public const float ProcheDe = 170f, ProcheA = 620f, ProcheEcart = 115f;
    /// <summary>Et ceux des derniers âges, plus loin : combien, entre quelles distances (m), et leurs écarts, le plus grand d'abord : ils comblent les vides. Ils viennent en dernier dans la liste : une partie gardée retrouve ses lieux.</summary>
    public const int LieuxSuivants = 14; public const float SuivantDe = 300f, SuivantA = 1050f; public static readonly float[] SuivantEcarts = { 300f, 230f, 160f };
    /// <summary>Dans un pays qui assoiffe (feu, soufre, désert, savane), jamais plus de cette distance entre deux eaux douces (m), si le terrain s'y prête.</summary>
    public const float EcartEau = 230f;

    // ---------- Mort ----------

    /// <summary>Part de l'ADN non dépensé que la mort emporte, et ce qu'elle ne dépasse jamais : un lieu à retrouver, pas une demi-heure à refaire.</summary>
    public const float MortPart = 0.2f; public const int MortMax = 25;

    // ---------- ADN non dépensé (Core/Lignee.cs, Renfort) ----------

    /// <summary>L'ADN qu'une bête garde en elle la fortifie : part de vie et de force gagnée par cent ADN libres, et ce qu'elle ne dépasse jamais. Faux : il dort sans rien faire.
    /// Les pièces ne coûtent que leur différence avec l'ancienne : dès le troisième âge, il en reste toujours beaucoup.</summary>
    public static bool AdnFortifie = true; public const float RenfortPar100 = 0.04f, RenfortMax = 0.20f;
    /// <summary>Nombre de pièces apprises depuis la dernière naissance, plus fortes que celles qu'elle porte, à partir duquel le conseil parle de changer de corps.</summary>
    public const int FormesNeuves = 3;

    // ---------- Besoins ----------

    /// <summary>Secondes pour vider cent points de jauge, sans courir, dans un pays tempéré (le désert et les terres brûlées vont jusqu'à deux fois plus vite, voir Biomes).</summary>
    public const float FaimVide = 480f, SoifVide = 500f;
    /// <summary>Courir creuse et assèche d'autant plus vite.</summary>
    public const float FaimEffort = 1.9f, SoifEffort = 1.7f;

    /// <summary>Tomber à l'eau à bout de souffle (World/Survie.Nage.cs) : répit le plus long (s), temps avant qu'un autre soit accordé (s), et distance jusqu'où une rive compte (m).</summary>
    public const float RepitMax = 20f, RepitEcart = 60f, RiveVue = 60f;

    // ---------- Où aller (World/Guide.Cap.cs) ----------

    /// <summary>Distance jusqu'où le conseil cherche un lieu (m), et une rencontre.</summary>
    public const float CapPortee = 900f, CapRencontreLoin = 330f;
    /// <summary>Une rencontre passe devant un lieu si son chemin est plus court que celui du lieu multiplié par ceci : après un lieu, et après une rencontre. L'exploration reste au centre.</summary>
    public const float CapRencontre = 1.1f, CapExplore = 0.45f;
    /// <summary>Un lieu plus éloigné que cela (m) laisserait trois minutes vides : une rencontre à mi-chemin passe devant, même deux fois de suite.</summary>
    public const float CapLongue = 300f;
    /// <summary>En route vers un lieu, une rencontre dont le chemin ne dépasse pas cette longueur (m) vaut le détour ; on y regarde à cet intervalle (s).</summary>
    public const float CapDetour = 120f, CapRegard = 20f;
    /// <summary>Sans rien de neuf depuis ce temps (s), une espèce déjà abattue compte de nouveau parmi les rencontres du chemin.</summary>
    public const float CapVide = 75f;
    /// <summary>Part de gourde ou de faim, d'une eau ou d'un repas à l'autre, imprévus non compris, au-delà de laquelle un but est loin ; et celle qu'aucune bête ne tient.</summary>
    public const float CapLoin = 0.65f, CapPerdu = 0.95f;
    /// <summary>Ce que dure une poursuite (s) : la gourde doit y suffire en plus du chemin. Au désert, un prédateur a mené plus d'une bête mourir de soif.</summary>
    public const float CapPoursuite = 45f;
    /// <summary>Sans progrès pendant ce temps (s), le conseil propose autre chose, et ne revient pas à ce but avant ce délai (s).</summary>
    public const float CapPatience = 100f, CapOubli = 300f;
    /// <summary>Au-delà (s), la chasse proposée n'a pas abouti : le conseil passe à autre chose.</summary>
    public const float CapChasse = 150f;

    // ---------- Au bord du chemin (World/Vestiges.cs) ----------

    /// <summary>Sans rien vivre depuis ce temps (s), quelque chose attend plus loin sur la route ; distance (m) à laquelle on l'a trouvé.</summary>
    public const float VestigeVide = 65f, VestigeVue = 9f;
    /// <summary>Ce qu'une trouvaille apprend : presque rien. Part de la gourde qu'une source cachée rend.</summary>
    public const int Vestige = 2; public const float VestigeGorgee = 0.15f;

    // ---------- Changer de corps (World/Aventure.cs) ----------

    /// <summary>Une espèce alliée (lien plein, nid encore habité) laisse la lignée changer de corps chez elle. Faux : seulement au nid d'origine. On renaît toujours au nid d'origine.</summary>
    public static bool EvolueChezAllies = true;

    // ---------- Secours du monde (World/Pistes.cs) ----------

    /// <summary>Part de la jauge de soif sous laquelle les traces des bêtes qui vont boire, la nuée et les oiseaux se remarquent.</summary>
    public const float SoifTraces = 0.65f;
    /// <summary>La même chose, au plus, quand l'eau est loin : dans un pays qui assoiffe, on la cherche dès cette part.</summary>
    public const float SoifSec = 0.97f;
    /// <summary>Longueur (m) au-delà de laquelle une piste en pente douce cède la place à un raccourci plus raide, s'il y en a un.</summary>
    public const float PisteDetour = 220f;
    /// <summary>Écart à la piste (m) au-delà duquel la bête en remarque une autre, partie d'où elle est.</summary>
    public const float PisteLoin = 45f;
    /// <summary>Parts de soif et de faim sous lesquelles une bête arrêtée flaire ce qui lui manque.</summary>
    public const float SoifOdeur = 0.40f, FaimOdeur = 0.35f;
    /// <summary>Part de faim sous laquelle le conseil avertit, et marge gardée quand le premier repas est loin. Une bête que rien ne nourrit dans le pays où elle est sent son pays nourricier dès la part « cherche », jusqu'à cette distance de marche (m).</summary>
    public const float FaimAlerte = 0.25f, FaimMarge = 0.12f, FaimCherche = 0.70f, PorteeVivres = 1500f;
    /// <summary>La même chose pour la soif : part de la gourde sous laquelle le conseil avertit, et marge gardée quand l'eau est loin.</summary>
    public const float SoifAlerte = 0.30f, SoifMarge = 0.10f;
    /// <summary>Immobilité avant de flairer, durée de l'odeur visible, repos avant la suivante (s).</summary>
    public const float OdeurArret = 0.8f, OdeurDuree = 6f, OdeurRepos = 3f;
    /// <summary>Distance de marche jusqu'où l'on devine une eau douce (m), et jusqu'où porte l'odeur de la nourriture (m).</summary>
    public const float PorteeEau = 1000f, PorteeOdeurFaim = 160f;
}
