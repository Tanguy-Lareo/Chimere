using Godot;
using Godot.Collections;

namespace Chimere.Core;

public enum PartType { Corps, Cou, Tete, Bouche, Yeux, Oreilles, MembreAvant, MembreArriere, Queue, Dos, PiedAvant, PiedArriere, Accessoire }

public enum Posture { Quadrupede, SemiDresse }

/// <summary>Fiche d'une pièce (.tres). Voir docs/spec-poc.md §3.3.</summary>
[GlobalClass]
public partial class PartDef : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    [Export] public string Animal { get; set; } = "";
    [Export] public PartType Type { get; set; }
    [Export] public PackedScene Model { get; set; }
    [Export] public string[] AcceptedAnchors { get; set; } = System.Array.Empty<string>();
    [Export] public float MinScale { get; set; } = 0.7f;
    [Export] public float MaxScale { get; set; } = 1.4f;
    [Export] public float Weight { get; set; }
    [Export] public Dictionary<string, float> Stats { get; set; } = new();
    [Export] public string[] Capabilities { get; set; } = System.Array.Empty<string>();
    [Export] public string[] Diet { get; set; } = System.Array.Empty<string>();
    [Export] public Posture Posture { get; set; }
    /// <summary>Catégorie d'un membre ou d'une extrémité : jambe, bras, pied ou main ; d'une pièce du slot « oreilles » : oreille ou corne.</summary>
    [Export] public string Category { get; set; } = "";
    /// <summary>Corne, bois ou œil de plus d'un animal : son point de pose sur la tête de cet animal (repère de la tête). Ailleurs, on le pose où l'on veut.</summary>
    [Export] public Vector3 Siege { get; set; }

    /// <summary>L'animal d'origine a six pattes : il porte cette patte (ou ce pied) au milieu aussi.</summary>
    [Export] public bool AuMilieu { get; set; }

    /// <summary>Pièce de tête qui pousse sur la lèvre (barbillons) : sur une autre tête, elle retrouve la lèvre et non le front.</summary>
    [Export] public bool Levre { get; set; }

    /// <summary>Membre qui nage au lieu de marcher : jamais posé au sol, sans extrémité.</summary>
    public bool Nageoire => Category == "nageoire";

    /// <summary>Faisceau de bras souples : il se pose au sol, rampe et saisit, sans genou ni extrémité à greffer.</summary>
    public bool Tentacule => Category is "tentacule" or "pattes";

    /// <summary>Grappe de pattes raides (homard) : assemblée comme un faisceau de bras, elle marche au lieu de ramper.</summary>
    public bool Raide => Category == "pattes";

    /// <summary>Petit bras qui ne porte rien (« bras » sans portance) : replié contre le corps, jamais posé au sol sur l'animal pur.</summary>
    public bool Atrophie => Category == "bras" && (!Stats.TryGetValue(StatKeys.Portance, out float p) || p <= 0);

    /// <summary>Poids que cette paire d'ailes soulève en vol (kg, à l'échelle 1) ; 0 : ce ne sont pas des ailes.</summary>
    [Export] public float Voilure { get; set; }

    /// <summary>Une patte ou un pied qui se clipse à l'avant ou à l'arrière va aussi au milieu, sans que sa fiche le dise.</summary>
    public bool Accepts(string slot) => slot switch
    {
        Slots.Milieu => Accepts(Slots.Avant) || Accepts(Slots.Arriere),
        Slots.PiedMilieu => Accepts(Slots.PiedAvant) || Accepts(Slots.PiedArriere),
        _ => System.Array.IndexOf(AcceptedAnchors, Slots.Base(slot)) >= 0,
    };
}
