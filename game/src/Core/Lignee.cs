using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Chimere.World;

namespace Chimere.Core;

/// <summary>
/// Une partie : la lignée du joueur sur une planète. L'ADN gagné en vivant forme un capital ; la créature « vaut » la somme
/// de ses pièces et ne peut pas dépasser ce capital. Retirer une pièce rend donc tout son ADN : on peut toujours se raviser.
/// </summary>
public class Lignee
{
    public class Fiche
    {
        public string Creature { get; set; }
        public int Adn { get; set; } = Depart;
        public int Generation { get; set; }
        public bool Finie { get; set; }
        public int Repas { get; set; }
        public int Victoires { get; set; }
        public int Morts { get; set; }
        /// <summary>A bu au moins une fois : le guide des premiers pas passe à la suite.</summary>
        public bool Bu { get; set; }
        /// <summary>Animal d'origine : toutes ses pièces sont connues d'emblée.</summary>
        public string Origine { get; set; } = "";
        public float[] Nid { get; set; }
        public List<int> Lieux { get; set; } = new();
        public List<int> Regions { get; set; } = new();
        public List<string> Apprises { get; set; } = new();
        public List<int> Especes { get; set; } = new();
        public List<int> Alliees { get; set; } = new();
        /// <summary>Espèces abattues au moins une fois.</summary>
        public List<int> Abattues { get; set; } = new();
        public Dictionary<int, float> Liens { get; set; } = new();
        public DateTime Vue { get; set; }
        /// <summary>Réglages de la planète, pour retrouver la partie depuis l'écran titre.</summary>
        public double[] Monde { get; set; }
        /// <summary>Trait légué par la phase cellule ; vide si la lignée a commencé sur la terre ferme.</summary>
        public string Trait { get; set; } = "";
        /// <summary>Ce que la lignée a obtenu du grand prédateur (World.Seigneur.Fait).</summary>
        public int Seigneur { get; set; }
    }

    /// <summary>De quoi naître : un animal simple, ou un premier mélange modeste.</summary>
    public const int Depart = 130;
    /// <summary>À partir de ce prix, une pièce doit d'abord être apprise d'une bête qui la porte, ou d'un lieu.</summary>
    static int Rare(PartDef d) => d.Type switch { PartType.Corps => 27, PartType.MembreAvant or PartType.MembreArriere => 19, PartType.Bouche => 20, _ => 11 };
    /// <summary>Capital d'ADN qui ouvre chaque âge.</summary>
    public static int[] Seuils => Rythme.Seuils;
    static readonly string[] Noms = { "Premiers pas", "La faim", "La griffe", "La meute", "Le règne", "L’éveil" };

    public readonly Fiche F; public readonly ParamPlanete Planete;
    public event Action Change;

    Lignee(ParamPlanete p, Fiche f) { Planete = p; F = f; }

    public int Adn => F.Adn;
    public int Age { get { int a = 0; while (a + 1 < Seuils.Length && F.Adn >= Seuils[a + 1]) a++; return a; } }
    public string NomAge => Noms[Age];
    /// <summary>Prochain seuil, ou 0 au dernier âge.</summary>
    public int Prochain => Age + 1 < Seuils.Length ? Seuils[Age + 1] : 0;
    public int MaxAllies => Mathf.Min(1 + Age, 4);
    /// <summary>Une lignée ancienne donne des bêtes plus robustes.</summary>
    public float Vigueur => 1f + 0.08f * Age;
    /// <summary>Ce que l'ADN non dépensé ajoute à la vie et à la force de cette créature (0,1 pour un dixième).</summary>
    public float Renfort(CreatureBlueprint b) => Rythme.AdnFortifie && b != null ? Mathf.Clamp(Reste(b) / 100f * Rythme.RenfortPar100, 0f, Rythme.RenfortMax) : 0f;
    /// <summary>« ils te fortifient, +13 % », ou rien.</summary>
    public string DitRenfort(CreatureBlueprint b) => Mathf.RoundToInt(Renfort(b) * 100f) is var n && n > 0 ? $"+{n} % de vie et de force" : "";
    /// <summary>Pièces apprises depuis la « depuis »-ième, plus chères que celle qu'elles remplaceraient, et payables : ce qu'il y a vraiment à changer.</summary>
    public int Formes(CreatureBlueprint b, int depuis) => F.Apprises.Skip(depuis).Select(PartRegistry.Get).Count(d => d?.Model != null && b.Def(Slots.Natural(d.Type)) is { } d0 && d0 != d && Prix(d) > Prix(d0) + 1 && Prix(d) - Prix(d0) <= Reste(b));

    // ---------- Héritage de la cellule ----------

    /// <summary>Ce que la cellule emporte sur la terre ferme : un peu d'ADN, un trait, et l'animal le plus proche de son régime.</summary>
    public const int DonMax = 60;
    public void Herite(Cellule.Heritage h) { if (h == null || F.Generation > 0 || F.Trait != "") return; F.Trait = h.Trait; F.Adn += Mathf.Clamp(h.Adn, 0, DonMax); }
    public static string AnimalDe(Cellule.Heritage h) => (h?.Milieu, h?.Regime) switch
    {
        ("eau", "Chair") => Existe("requin", "orque"), ("eau", "Deux") => Existe("orque", "tortue", "requin"), ("eau", _) => Existe("tortue", "raie", "requin"),
        ("air", "Chair") => Existe("aigle"), ("air", "Deux") => Existe("corbeau", "aigle"), ("air", _) => Existe("toucan", "roussette", "aigle"),
        (_, "Chair") => "loup", (_, "Deux") => "chimpanze", _ => "poney",
    };
    /// <summary>Le premier de ces animaux que le bestiaire connaît.</summary>
    static string Existe(params string[] noms) => noms.FirstOrDefault(n => PartRegistry.Animals.Contains(n)) ?? "poney";
    public bool A(string trait) => F.Trait == trait;

    public CreatureBlueprint Creature => string.IsNullOrEmpty(F.Creature) ? null : CreatureBlueprint.FromJson(F.Creature);

    // ---------- Prix ----------

    /// <summary>Prix d'une pièce à taille normale : ce qu'elle apporte, quel que soit l'animal.</summary>
    public static int Prix(PartDef d)
    {
        if (d == null || d.Model == null) return 0;
        float p = d.Type switch { PartType.Corps => 14, PartType.Tete => 6, PartType.Bouche => 6, PartType.Cou => 3, PartType.MembreAvant or PartType.MembreArriere => 5, _ => 2 };
        foreach (var (k, v) in d.Stats) p += k switch { StatKeys.Portance => v * 0.02f, StatKeys.Vitesse => v * 2.6f, StatKeys.Resistance => v * 2.4f, _ => v * 1.7f };
        p += d.Capabilities.Length * 5;
        if (d.Diet.Contains("proie")) p += 9;
        if (d.Category == "corne") p += 6;
        return Mathf.Max(1, Mathf.RoundToInt(p));
    }

    /// <summary>Prix d'une pièce posée : plus elle est grande, plus elle coûte.</summary>
    public static int Prix(PartEntry e) => Mathf.RoundToInt(Prix(PartRegistry.Get(e.Id)) * Mathf.Lerp(1f, e.Scale, 0.8f));

    public static int Valeur(CreatureBlueprint b) => b.Parts.Values.Sum(Prix);
    public int Reste(CreatureBlueprint b) => F.Adn - Valeur(b);

    public bool Connait(PartDef d) => d == null || F.Apprises.Contains(d.Id) || !Catalogue.DAilleurs(d.Animal) && (Prix(d) < Rare(d) || d.Animal == F.Origine);
    /// <summary>Ce que l'atelier laisse voir : tout, sauf les pièces venues d'ailleurs dont la lignée ignore encore l'existence.</summary>
    public bool Soupconne(PartDef d) => !Catalogue.DAilleurs(d.Animal) || Connait(d);
    /// <summary>Une bête d'ailleurs ne peut pas fonder une lignée.</summary>
    public static bool Fonde(string animal) => !Catalogue.DAilleurs(animal);
    public bool Permet(CreatureBlueprint b) => Reste(b) >= 0 && b.Parts.Values.All(e => Connait(PartRegistry.Get(e.Id)));

    // ---------- Gains ----------

    public void Gagne(int adn) { if (adn <= 0) return; F.Adn += adn; Change?.Invoke(); }

    /// <summary>Apprend jusqu'à n pièces portées par une bête, les plus chères d'abord. Rend celles qui sont nouvelles.</summary>
    public List<PartDef> Apprend(CreatureBlueprint b, int n) => Retient(b.Parts.Values.Select(e => PartRegistry.Get(e.Id)), n);

    /// <summary>Savoir trouvé dans un lieu : une pièce rare au hasard, la même pour ce lieu.</summary>
    public PartDef Revele(int graine, Func<PartDef, bool> choix = null)
    {
        var l = PartRegistry.All.Where(d => !Connait(d) && !Catalogue.DAilleurs(d.Animal)).OrderBy(d => d.Id, StringComparer.Ordinal).ToList(); if (l.Count == 0) return null;
        if (choix != null && l.Where(choix).ToList() is { Count: > 0 } c) l = c;
        return Retient(new[] { l[new Random(graine).Next(l.Count)] }, 1).FirstOrDefault();
    }

    /// <summary>Ce que laisse le Moissonneur : n pièces qui ne sont pas de ce monde, au hasard.</summary>
    public List<PartDef> Contact(int n, Random r) => Retient(PartRegistry.All.Where(d => Catalogue.DAilleurs(d.Animal) && d.Model != null && !Connait(d)).OrderBy(_ => r.Next()).Take(n).ToList(), n);

    List<PartDef> Retient(IEnumerable<PartDef> defs, int n)
    {
        var l = defs.Where(d => d != null && !Connait(d)).DistinctBy(d => d.Id).OrderByDescending(Prix).Take(n).ToList();
        F.Apprises.AddRange(l.Select(d => d.Id)); return l;
    }

    /// <summary>Mourir coûte un cinquième de l'ADN que la créature n'a pas encore dépensé, sans jamais faire perdre un âge atteint.</summary>
    public int Meurt(CreatureBlueprint b) { int perte = Mathf.Clamp(Mathf.Min(Mathf.FloorToInt(Mathf.Max(0, Reste(b)) * Rythme.MortPart), Rythme.MortMax), 0, Mathf.Max(0, F.Adn - Seuils[Age])); F.Adn -= perte; F.Morts++; Enregistre(); return perte; }

    /// <summary>Une nouvelle génération naît avec ce corps.</summary>
    public bool Evolue(CreatureBlueprint b)
    {
        if (!b.IsPlayable || !Permet(b)) return false;
        F.Creature = b.ToJson(); F.Generation++; if (Planete.Arrivee is { } a) F.Nid ??= new[] { a.X, a.Y, a.Z }; Enregistre(); return true;
    }

    /// <summary>Où la prochaine génération ouvrira les yeux, quand elle a changé de corps chez des alliés ; nul : au nid d'origine. Vaut une fois, et ne se garde pas.</summary>
    public Vector3? Retour;

    // ---------- Fichier ----------

    static string Dossier => Session.DossierEssai is { } e ? Path.Combine(e, "lignees") : OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--lignees=")) is { } a ? a[10..] : ProjectSettings.GlobalizePath("user://lignees");
    static string Chemin(ParamPlanete p) => Path.Combine(Dossier, p.Cle + ".json");
    public static bool Existe(ParamPlanete p) => File.Exists(Chemin(p));
    public static void Oublie(ParamPlanete p) { if (Existe(p)) File.Delete(Chemin(p)); }

    /// <summary>Reprend la lignée d'une planète, ou en commence une.</summary>
    public static Lignee Ouvre(ParamPlanete p)
    {
        Fiche f = null;
        try { if (Existe(p)) f = JsonSerializer.Deserialize<Fiche>(File.ReadAllText(Chemin(p))); }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // Une partie abîmée est mise de côté, jamais écrasée.
            GD.PushWarning($"lignée illisible, mise de côté : {Chemin(p)}"); try { File.Copy(Chemin(p), Chemin(p) + ".abime", true); } catch (IOException) { }
        }
        f ??= new Fiche(); f.Adn = Mathf.Max(f.Adn, 0); f.Apprises ??= new(); f.Especes ??= new(); f.Alliees ??= new(); f.Liens ??= new(); f.Lieux ??= new(); f.Regions ??= new(); f.Origine ??= "";
        p = p.Copie(); if (f.Nid is { Length: 3 } n) p.Arrivee = new Vector3(n[0], n[1], n[2]).Normalized();   // on renaît toujours au même nid
        return new Lignee(p, f);
    }

    /// <summary>Aucune partie gardée : premier lancement.</summary>
    public static bool Aucune => !Directory.Exists(Dossier) || !Directory.EnumerateFiles(Dossier, "*.json").Any();

    /// <summary>Parties déjà nées, la plus récente d'abord.</summary>
    public static List<Lignee> Toutes()
    {
        var l = new List<Lignee>(); if (!Directory.Exists(Dossier)) return l;
        foreach (var c in Directory.GetFiles(Dossier, "*.json"))
            try
            {
                var f = JsonSerializer.Deserialize<Fiche>(File.ReadAllText(c)); if (f?.Monde is not { Length: 7 } m || f.Generation == 0) continue;
                l.Add(Ouvre(new ParamPlanete { Graine = (int)m[0], Rayon = (float)m[1], Eau = (float)m[2], Temperature = (float)m[3], Humidite = (float)m[4], Relief = (float)m[5], Etrangete = (float)m[6] }));
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { GD.PushWarning($"lignée illisible : {c}"); }
        return l.Where(x => x.Creature is { IsPlayable: true }).OrderByDescending(x => x.F.Vue).ToList();
    }

    public void Enregistre()
    {
        F.Vue = DateTime.UtcNow; var m = Planete; F.Monde = new double[] { m.Graine, m.Rayon, m.Eau, m.Temperature, m.Humidite, m.Relief, m.Etrangete };
        try
        {
            Directory.CreateDirectory(Dossier); var c = Chemin(Planete);
            File.WriteAllText(c + ".tmp", JsonSerializer.Serialize(F, new JsonSerializerOptions { WriteIndented = true })); File.Move(c + ".tmp", c, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PushWarning($"lignée non enregistrée : {e.Message}"); }
    }

    // ---------- Première créature ----------

    /// <summary>Un ancêtre jouable qui tient dans le capital de départ : la bête la plus simple, allégée de ce qui coûte trop.</summary>
    public CreatureBlueprint Ancetre(string animal)
    {
        F.Origine = animal; var b = CreatureBlueprint.Pure(animal);
        foreach (var k in b.Parts.Keys.ToList())
        {
            var d = PartRegistry.Get(b.Parts[k].Id); if (Connait(d)) continue;
            // Pièce trop avancée : la plus chère des pièces communes de même genre la remplace.
            var r = PartRegistry.All.Where(o => o.Type == d.Type && o.Model != null && Connait(o)).OrderByDescending(Prix).FirstOrDefault();
            if (r != null) b.Parts[k].Id = r.Id; else if (!Slots.Required.Contains(k)) b.Parts.Remove(k);
        }
        foreach (var k in new[] { Slots.Oreilles, Slots.Dos, Slots.Queue, Slots.Yeux, Slots.PiedAvant }) if (Reste(b) < 0) b.Parts.Remove(k);
        foreach (var e in b.Parts.Values) if (Reste(b) < 0) e.Scale = Mathf.Max(0.7f, PartRegistry.Get(e.Id).MinScale);
        return b;
    }
}
