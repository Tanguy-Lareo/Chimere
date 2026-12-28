using System.Collections.Generic;

namespace Chimere.Core;

/// <summary>Slots d'ancre et clés de stats connus (spec §3.1 et §4.4).</summary>
public static class Slots
{
    public const string Corps = "corps", Cou = "cou", Tete = "tete", Bouche = "bouche", Yeux = "yeux",
        Oreilles = "oreilles", Avant = "avant", Arriere = "arriere", Queue = "queue", Dos = "dos",
        PiedAvant = "pied_avant", PiedArriere = "pied_arriere",
        Milieu = "milieu", PiedMilieu = "pied_milieu",   // paire de pattes facultative, entre les deux autres
        Accessoires = "accessoires";

    /// <summary>Pseudo-slot signalé manquant quand aucune paire de membres ne touche le sol.</summary>
    public const string Appui = "appui";

    /// <summary>Ordre d'affichage et d'assemblage (parents avant enfants).</summary>
    public static readonly string[] All = { Corps, Cou, Tete, Bouche, Yeux, Oreilles, Avant, PiedAvant, Milieu, PiedMilieu, Arriere, PiedArriere, Queue, Dos, Accessoires };

    /// <summary>Paires de membres, d'avant en arrière ; l'indice est le rang du membre (LegRig.Rang).</summary>
    public static readonly string[] Membres = { Avant, Milieu, Arriere };

    public static readonly string[] Required = { Corps, Tete, Bouche };

    /// <summary>
    /// Détails : posés librement sur la créature, autant de fois qu'on veut. Le premier d'une catégorie a pour
    /// clé le slot lui-même (« oreilles »), les suivants « oreilles#2 », « oreilles#3 »…
    /// </summary>
    public static readonly string[] Details = { Yeux, Oreilles, Accessoires };
    public const int MaxDetails = 24;

    public static bool IsDetail(string key) => Base(key) is Yeux or Oreilles or Accessoires;

    /// <summary>Slot d'une clé de pièce : « oreilles#2 » → « oreilles ».</summary>
    public static string Base(string key)
    {
        int i = key?.IndexOf('#') ?? -1;
        return i < 0 ? key : key[..i];
    }

    public static bool IsPaired(string slot) => Base(slot) is Yeux or Oreilles or Accessoires || IsLeg(slot) || IsFoot(slot);

    public static bool IsLeg(string slot) => slot is Avant or Milieu or Arriere;

    public static bool IsFoot(string slot) => slot is PiedAvant or PiedMilieu or PiedArriere;

    /// <summary>Slot d'extrémité (pied ou main) d'un slot de membre.</summary>
    public static string FootOf(string legSlot) => legSlot switch { Avant => PiedAvant, Milieu => PiedMilieu, _ => PiedArriere };

    public static string LegOf(string footSlot) => footSlot switch { PiedAvant => Avant, PiedMilieu => Milieu, _ => Arriere };

    public static string Natural(PartType t) => t switch
    {
        PartType.Corps => Corps, PartType.Cou => Cou, PartType.Tete => Tete, PartType.Bouche => Bouche,
        PartType.Yeux => Yeux, PartType.Oreilles => Oreilles, PartType.MembreAvant => Avant,
        PartType.MembreArriere => Arriere, PartType.Queue => Queue, PartType.Dos => Dos,
        PartType.PiedAvant => PiedAvant, PartType.PiedArriere => PiedArriere, PartType.Accessoire => Accessoires, _ => "",
    };

    public static string Label(string slot) => Base(slot) switch
    {
        Corps => "Corps", Cou => "Cou", Tete => "Tête", Bouche => "Bouche", Yeux => "Yeux",
        Oreilles => "Oreilles / cornes", Accessoires => "Accessoires", Avant => "Membres avant", Arriere => "Membres arrière",
        Queue => "Queue", Dos => "Dos", PiedAvant => "Extrémités avant", PiedArriere => "Extrémités arrière",
        Milieu => "Membres du milieu", PiedMilieu => "Extrémités du milieu",
        Appui => "une paire de membres posée au sol, ou des nageoires", _ => slot,
    };

    /// <summary>Ancres qu'un type de pièce doit exposer dans son .glb.</summary>
    public static string[] ExposedAnchors(PartType t) => t switch
    {
        PartType.Corps => new[] { "Anchor_cou", "Anchor_queue", "Anchor_dos", "Anchor_avant_L", "Anchor_arriere_L" },
        PartType.Cou => new[] { "Anchor_tete" },
        PartType.Tete => new[] { "Anchor_bouche", "Anchor_yeux_L", "Anchor_oreilles_L" },
        _ => System.Array.Empty<string>(),
    };

    public static string AnchorNodeName(string slot) => IsPaired(slot) ? $"Anchor_{slot}_L" : $"Anchor_{slot}";
}

public static class StatKeys
{
    public const string Vitesse = "vitesse", Nage = "nage", Endurance = "endurance", Portee = "portee",
        ReserveEau = "reserve_eau", Saut = "saut", Portance = "portance", Resistance = "resistance";

    public static readonly string[] All = { Vitesse, Nage, Endurance, Portee, ReserveEau, Saut, Portance, Resistance };

    /// <summary>Stats affichées en barres dans le builder, avec leur maximum d'affichage.</summary>
    public static readonly (string key, string label, float max)[] Display =
    {
        (Vitesse, "Vitesse", 10f), (Nage, "Nage", 10f), (Endurance, "Endurance", 10f),
        (Portee, "Portée", 10f), (ReserveEau, "Réserve d'eau", 10f), (Saut, "Saut", 10f),
        (Resistance, "Résistance", 10f),
    };

    public static readonly HashSet<string> Known = new(All);
}
