using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Chimere.Cellule;

/// <summary>Ce que la cellule lègue à la phase créature. Enregistré dans « user://cellule.json ».</summary>
public class Heritage
{
    /// <summary>Fichier ; les essais en prennent un autre pour ne pas écraser la vraie partie.</summary>
    public static string Chemin = "user://cellule.json";

    public string Milieu { get; set; } = "";
    public int Adn { get; set; }
    public string Regime { get; set; } = "";
    public string Trait { get; set; } = "";
    public string EffetTrait { get; set; } = "";
    public int Morts { get; set; }
    public float Duree { get; set; }
    public Dictionary<string, int> Organites { get; set; } = new();

    public string NomRegime => Regime switch { "Algues" => "herbivore", "Chair" => "carnivore", _ => "omnivore" };

    static readonly (Organite O, string Nom, string Effet)[] Traits =
    {
        (Organite.Flagelle, "Véloce", "+10 % de vitesse"), (Organite.Cils, "Agile", "virages plus vifs"), (Organite.Tache, "Clairvoyante", "repère les bêtes de plus loin"), (Organite.Piquant, "Hérissée", "blesse qui la mord"),
        (Organite.Toxine, "Venimeuse", "sa chair empoisonne"), (Organite.Paroi, "Cuirassée", "+15 % de résistance"), (Organite.Chloroplaste, "Solaire", "la faim vient moins vite en plein jour"),
    };

    /// <summary>Le trait vient des organites où la lignée a mis le plus d'ADN, rapporté au nombre que l'on peut en poser.</summary>
    public static Heritage De(Ecosysteme e)
    {
        var t = Traits.OrderByDescending(x => e.Plan.Nombre(x.O) * Cellule.Organites.Fiche(x.O).Cout / Mathf.Sqrt(Cellule.Organites.Fiche(x.O).Max)).First();
        return new Heritage { Adn = Mathf.FloorToInt(e.Adn) + 20, Regime = e.Plan.Regime.ToString(), Trait = t.Nom, EffetTrait = t.Effet, Morts = e.Morts, Duree = e.Temps, Organites = e.Plan.Poses.GroupBy(p => p.O).ToDictionary(g => g.Key.ToString(), g => g.Count()) };
    }

    public void Enregistre() { using var f = FileAccess.Open(Chemin, FileAccess.ModeFlags.Write); f?.StoreString(JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
    public static Heritage Lit() => FileAccess.FileExists(Chemin) ? JsonSerializer.Deserialize<Heritage>(FileAccess.GetFileAsString(Chemin)) : null;
}
