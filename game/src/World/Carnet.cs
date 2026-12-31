using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Chimere.World;

/// <summary>Ce que le joueur sait d'une planète : lieux découverts, régions vues. Un fichier par planète.</summary>
public class Carnet
{
    public class Fiche
    {
        public string Nom { get; set; }
        public int Graine { get; set; }
        public float Rayon { get; set; }
        public float Eau { get; set; }
        public float Temperature { get; set; }
        public float Humidite { get; set; }
        public float Relief { get; set; }
        public float Etrangete { get; set; }
        public List<int> Lieux { get; set; } = new();
        public List<int> Regions { get; set; } = new();
        /// <summary>Lieux montrés par les enlisés sans qu'on y soit allé.</summary>
        public List<int> Entrevus { get; set; } = new();
        public int TotalLieux { get; set; }
        /// <summary>Le grand prédateur : son nom une fois connu, et ce qu'on lui a fait (World.Seigneur.Fait).</summary>
        public string Seigneur { get; set; }
        public int FaitSeigneur { get; set; }
        /// <summary>Tirage retenu, jugé une fois pour toutes : version × 100 + numéro.</summary>
        public int TirageSeigneur { get; set; }
        /// <summary>Secrets vécus (World.Secret) ; graine de la balafre recousue, zéro si la lignée est intacte.</summary>
        public List<int> Secrets { get; set; } = new();
        public int Couture { get; set; }
        /// <summary>Trouvailles posées au bord du chemin (World.Vestiges) : direction, cap, sorte, graine, phrase, vue ou non.</summary>
        public List<float[]> Vestiges { get; set; } = new();
        /// <summary>Où en est le soleil (part de tour) et l'âge du ciel (s) ; nul avant la première visite.</summary>
        public float? Heure { get; set; }
        public float AgeCiel { get; set; }
        public DateTime Vue { get; set; }

        public ParamPlanete Param() => new() { Graine = Graine, Rayon = Rayon, Eau = Eau, Temperature = Temperature, Humidite = Humidite, Relief = Relief, Etrangete = Etrangete };
    }

    static string Dossier
    {
        get
        {
            if (Core.Session.DossierEssai is { } e) return Path.Combine(e, "planetes");
            foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--carnets=")) return a[10..];
            return ProjectSettings.GlobalizePath("user://planetes");
        }
    }
    static string Chemin(ParamPlanete p) => Path.Combine(Dossier, p.Cle + ".json");

    public readonly Fiche F;
    public readonly HashSet<int> Lieux, Regions, Entrevus;
    readonly ParamPlanete _p;

    public Carnet(ParamPlanete p)
    {
        _p = p; F = Lit(Chemin(p)) ?? new Fiche();
        F.Nom = p.Nom; F.Graine = p.Graine; F.Rayon = p.Rayon; F.Eau = p.Eau; F.Temperature = p.Temperature; F.Humidite = p.Humidite; F.Relief = p.Relief; F.Etrangete = p.Etrangete;
        Lieux = F.Lieux.ToHashSet(); Regions = F.Regions.ToHashSet(); Entrevus = (F.Entrevus ?? new()).ToHashSet();
    }

    static Fiche Lit(string chemin)
    {
        // Un carnet abîmé ne doit jamais empêcher de jouer : il est ignoré.
        try { return File.Exists(chemin) ? JsonSerializer.Deserialize<Fiche>(File.ReadAllText(chemin)) : null; }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { GD.PushWarning($"carnet illisible : {chemin}"); return null; }
    }

    public void Enregistre()
    {
        F.Lieux = Lieux.OrderBy(x => x).ToList(); F.Entrevus = Entrevus.OrderBy(x => x).ToList(); F.Regions = Regions.OrderBy(x => x).ToList(); F.Vue = DateTime.UtcNow;
        try
        {
            Directory.CreateDirectory(Dossier); var c = Chemin(_p);
            File.WriteAllText(c + ".tmp", JsonSerializer.Serialize(F, new JsonSerializerOptions { WriteIndented = true })); File.Move(c + ".tmp", c, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PushWarning($"carnet non enregistré : {e.Message}"); }
    }

    /// <summary>Planètes gardées, la dernière visitée d'abord.</summary>
    public static List<Fiche> Toutes()
    {
        if (!Directory.Exists(Dossier)) return new();
        return Directory.GetFiles(Dossier, "*.json").Select(Lit).Where(f => f != null).OrderByDescending(f => f.Vue).ToList();
    }

    public static void Oublie(ParamPlanete p) { var c = Chemin(p); if (File.Exists(c)) File.Delete(c); }
}
