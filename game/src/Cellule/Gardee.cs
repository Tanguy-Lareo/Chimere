using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Chimere.Cellule;

/// <summary>
/// La cellule en cours, gardée dans « cellule-en-cours.json » à côté de l'héritage. Écrite à chaque changement d'échelle, à chaque
/// greffe, à chaque renaissance, et quand on met en pause ou que l'on part. Elle disparaît quand la première créature naît :
/// quitter entre la fin de la cellule et cette naissance ne perd donc rien non plus.
/// On ne garde que la lignée ; les voisines sont repeuplées, et la cellule reparaît en paix quelques secondes.
/// </summary>
public class Gardee
{
    public class Piece { public string O { get; set; } = ""; public float Angle { get; set; } }

    public int Version { get; set; } = 1;
    public int Palier { get; set; }
    public float Croissance { get; set; }
    public float Adn { get; set; }
    public float Vie { get; set; } = 1;
    public float Temps { get; set; }
    public float Subis { get; set; }
    public int Morts { get; set; }
    public int Avalees { get; set; }
    public int Mordues { get; set; }
    public List<Piece> Organites { get; set; } = new();
    public List<string> Mutations { get; set; } = new();
    public List<string> Connus { get; set; } = new();

    static string Chemin => Heritage.Chemin.GetBaseDir().PathJoin(Heritage.Chemin.GetFile().GetBaseName() + "-en-cours.json");

    /// <summary>Demandé par l'écran titre : la scène de la cellule reprend celle-ci au lieu d'en commencer une.</summary>
    public static Gardee AReprendre;

    public string Dit => $"{Paliers.Tous[Palier].Nom}   ·   {Mathf.FloorToInt(Croissance * 100)} %   ·   {Mathf.FloorToInt(Adn)} ADN";

    /// <summary>Partie morte, c'est déjà la cellule fille que l'on garde : plus petite, l'ADN perdu reste perdu.</summary>
    public static Gardee De(Ecosysteme e) => new()
    {
        Palier = e.Palier, Croissance = e.Vivant ? e.Croissance : Mathf.Max(0, e.Croissance - 0.35f), Adn = e.Adn, Vie = e.Vivant ? e.Joueur.Vie / e.Joueur.VieMax : 1, Temps = e.Temps, Subis = e.Subis, Morts = e.Morts, Avalees = e.Avalees, Mordues = e.Mordues,
        Organites = e.Plan.Poses.Select(p => new Piece { O = p.O.ToString(), Angle = p.Angle }).ToList(), Mutations = e.Plan.Mutations.Select(m => m.Nom).ToList(), Connus = e.Connus.Select(o => o.ToString()).ToList(),
    };

    public void Enregistre()
    {
        // D'abord à côté, puis à sa place : une coupure au mauvais moment ne laisse jamais un fichier à moitié écrit.
        string but = ProjectSettings.GlobalizePath(Chemin), tmp = but + ".neuf";
        try { System.IO.File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); System.IO.File.Move(tmp, but, true); }
        catch (Exception x) when (x is System.IO.IOException or UnauthorizedAccessException) { GD.PushWarning($"cellule non gardée : {x.Message}"); }
    }

    /// <summary>La cellule gardée, ou rien. Un fichier abîmé ne doit jamais empêcher de jouer : il est ignoré.</summary>
    public static Gardee Lit()
    {
        string c = ProjectSettings.GlobalizePath(Chemin); if (!System.IO.File.Exists(c)) return null;
        try { var g = JsonSerializer.Deserialize<Gardee>(System.IO.File.ReadAllText(c)); return g is { Version: 1, Palier: >= 0 and <= 4 } && g.Plan() != null && float.IsFinite(g.Adn + g.Croissance) ? g : null; }
        catch (Exception x) when (x is JsonException or System.IO.IOException or UnauthorizedAccessException) { GD.PushWarning("cellule gardée illisible, ignorée"); return null; }
    }

    public static void Efface() { string c = ProjectSettings.GlobalizePath(Chemin); if (System.IO.File.Exists(c)) System.IO.File.Delete(c); }

    /// <summary>Le corps gardé ; rien s'il n'a pas de bouche.</summary>
    public Plan Plan()
    {
        var p = new Plan(); foreach (var x in Organites ?? new()) if (Enum.TryParse<Organite>(x.O, out var o)) p.Poses.Add(new Pose(o, x.Angle));
        foreach (var n in Mutations ?? new()) if (Cellule.Plan.Defauts.FirstOrDefault(m => m.Nom == n) is { } m) p.Mutations.Add(m);
        return p.Poses.Any(x => Cellule.Organites.Bouche(x.O)) ? p : null;
    }

    public void Rend(Ecosysteme e)
    {
        e.Connus.Clear(); foreach (var o in Cellule.Organites.ConnusAuDepart) e.Connus.Add(o); foreach (var n in Connus ?? new()) if (Enum.TryParse<Organite>(n, out var o)) e.Connus.Add(o);
        e.Commence(Plan(), Palier, Mathf.Clamp(Croissance, 0, 1)); e.Adn = Mathf.Max(0, Adn); e.Morts = Morts; e.Avalees = Avalees; e.Mordues = Mordues; e.Subis = Subis; e.Temps = Mathf.Max(Temps, 0.01f); e.Joueur.Vie = e.Joueur.VieMax * Mathf.Clamp(Vie, 0.35f, 1);
    }
}
