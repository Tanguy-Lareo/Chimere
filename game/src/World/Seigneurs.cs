using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Le corps et le nom du grand prédateur d'une planète, tirés de sa graine. Une charpente choisie à la main (pour que les membres
/// aillent ensemble), des pièces de fauves et de choses venues d'ailleurs, une robe de nuit. Chaque tirage court la piste du banc :
/// le premier qui marche sans défaut est retenu.
/// </summary>
public static class Seigneurs
{
    /// <summary>Ce qu'une charpente admet. « Pattes » vide : celles du corps. « Double » : ses pattes arrière une fois de plus, au milieu.</summary>
    record Charpente(string Corps, string[] Tetes, string[] Dos, string[] Queues, string Pattes = "", string Bras = "", bool Double = false, float Tete = 1.3f, float Taille = 2.4f);
    static readonly Charpente[] Charpentes =
    {
        new("dragon", new[] { "dragon", "coureur", "veilleur", "crocodile", "avaleur" }, new[] { "dragon", "dragon", "blinde" }, new[] { "dragon", "cisaille" }, Tete: 1.1f, Taille: 2.2f),
        new("crocodile", new[] { "crocodile", "dragon", "coureur" }, new[] { "blinde", "veilleur", "crocodile" }, new[] { "dragon", "crocodile" }, "dragon"),
        new("varan", new[] { "dragon", "crocodile", "coureur", "avaleur" }, new[] { "crocodile", "blinde", "veilleur", "corolle", "linceul" }, new[] { "dragon", "varan", "enlaceur" }, Double: true),
        new("ours", new[] { "coureur", "crocodile", "dragon", "avaleur" }, new[] { "blinde", "veilleur", "corolle", "linceul" }, new[] { "dragon", "blinde", "enlaceur", "cisaille" }, Bras: "gorille", Tete: 1.25f, Taille: 2.2f),
        new("gorille", new[] { "crocodile", "coureur", "dragon" }, new[] { "", "blinde", "linceul" }, new[] { "blinde", "dragon" }, Taille: 2.1f),
        new("blinde", new[] { "crocodile", "dragon", "coureur" }, new[] { "blinde", "dragon" }, new[] { "blinde" }, Tete: 1.15f),
    };

    /// <summary>Tirage n° « essai » de cette graine : charpente, pièces, tailles, robe.</summary>
    public static CreatureBlueprint Tire(int graine, int essai, Zone pays, float etrangete = 0.15f)
    {
        var r = new Random(unchecked(graine * 6151 + essai * 389 + 97)); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        bool La(string a) => a == "" || PartRegistry.Animals.Contains(a); string Un(string[] l) { var t = l.Where(La).ToArray(); return t.Length == 0 ? "" : t[r.Next(t.Length)]; }
        var ossatures = Charpentes.Where(c => La(c.Corps)).ToArray(); var ch = ossatures[r.Next(ossatures.Length)];
        string tete = Un(ch.Tetes), dos = Un(ch.Dos), queue = Un(ch.Queues); var dit = ch.Corps;
        if (tete != ch.Corps && tete != "") dit += $"+tete:{tete}"; if (ch.Pattes != "") dit += $"+pattes:{ch.Pattes}"; if (ch.Bras != "") dit += $"+avant:{ch.Bras}"; if (ch.Double) dit += $"+milieu:{ch.Corps}";
        if (dos != "") dit += $"+dos:{dos}"; if (queue != "" && queue != ch.Corps) dit += $"+queue:{queue}";
        // Parfois, ce qui devrait être une gueule s'ouvre en fleur.
        if (tete is "dragon" or "crocodile" && La("corolle") && r.NextDouble() < 0.24) dit += "+bouche:corolle";
        // Une bête d'ailleurs garde ses pièces ; « dos » vide enlève l'échine.
        var b = dit.Contains('+') ? Exemples.Melange(dit) : CreatureBlueprint.Pure(dit); if (dos == "") b.Parts.Remove(Slots.Dos);
        // Le corps donne sa taille à tout ce qu'il porte ; les autres pièces ne reçoivent qu'un accent.
        float t = Mathf.Clamp(ch.Taille * R(0.93f, 1.05f), 1.5f, 2.5f), k = R(ch.Tete * 0.94f, ch.Tete * 1.06f) * (tete == "veilleur" ? 0.72f : 1f);
        foreach (var (slot, e) in b.Parts)
        {
            float a = slot switch { Slots.Corps => t, Slots.Tete => k, Slots.Queue => R(1.1f, 1.3f), Slots.Dos => PartRegistry.Get(e.Id).Voilure > 0 ? 1.25f : 1.1f, _ => 1f };
            var d = PartRegistry.Get(e.Id); e.Scale = Mathf.Clamp(e.Scale * a, d.MinScale, slot == Slots.Corps ? 2.5f : d.MaxScale);   // son tronc dépasse ce que l'atelier permet
        }
        if (OS.GetCmdlineUserArgs().Contains("--trace")) GD.Print($"[seigneur] {graine}.{essai} {dit} x{t:0.00} tête x{k:0.00}");
        foreach (var s in new[] { Slots.Avant, Slots.Arriere }) if (b.Parts.TryGetValue(s, out var e) && !PartRegistry.Get(e.Id).Atrophie) e.Grounded = true;
        Habille(b, r, pays, etrangete, tete); return b;
    }

    /// <summary>Chiffres à la vraie taille : dans la fiche, chaque pièce compte pour elle-même, ici tout grandit avec le corps.</summary>
    public static CreatureStats Chiffres(CreatureBlueprint plan)
    {
        var b = plan.Clone(); float t = b.ScaleOf(Slots.Corps); foreach (var (slot, e) in b.Parts) if (slot != Slots.Corps) e.Scale *= t; return CreatureStats.Compute(b);
    }

    /// <summary>Robes de nuit : suie, sang séché, goudron. Le crâne d'os reste parfois nu.</summary>
    static void Habille(CreatureBlueprint b, Random r, Zone pays, float etrangete, string tete)
    {
        float R(float a, float c) => a + (c - a) * (float)r.NextDouble(); var l = b.Peinture.Couches; Color H(float h, float s, float v) => Color.FromHsv(Mathf.PosMod(h, 1f), s, v);
        // La nuit prend un rien de la couleur du pays, jamais assez pour égayer.
        Biomes.Tous[(int)pays].Sol1.ToHsv(out float hp, out _, out _); if (hp is > 0.14f and < 0.46f) hp = 0.09f; float h = Mathf.PosMod(Mathf.Lerp(0.06f, hp, 0.3f), 1f);
        var suie = H(h, R(0.12f, 0.28f), R(0.085f, 0.120f)); var cendre = H(h, 0.16f, R(0.25f, 0.33f)); var os = H(0.10f, 0.20f, R(0.30f, 0.40f));   // vieil os : au soleil, plus clair, il blanchirait
        var sang = H(0.005f, 0.74f, R(0.20f, 0.28f));
        void Mo(Motif m, Color c1, Color? c2, float taille, float densite, float etendue, float force, Effet effet = Effet.Mat, Matieres sur = Matieres.Robe, params string[] pieces) =>
            l.Add(new Couche { Outil = Outil.Motif, Motif = m, C1 = c1, C2 = c2 ?? Colors.Black, Deux = c2 != null, Taille = taille, Densite = densite, Etendue = etendue, Force = force, Effet = effet, Sur = sur, Graine = r.Next(1, 1000), Pieces = pieces });
        bool crane = tete is "coureur" or "veilleur" && r.NextDouble() < 0.65; string[] corps = crane ? new[] { Slots.Corps, Slots.Cou, Slots.Avant, Slots.Arriere, Slots.Milieu, Slots.PiedAvant, Slots.PiedArriere, Slots.PiedMilieu, Slots.Queue, Slots.Dos } : Array.Empty<string>();
        l.Add(new Couche { Outil = Outil.Pot, C1 = suie, Force = R(0.80f, 0.90f), Sur = Matieres.Robe, Pieces = corps });
        if (crane) l.Add(new Couche { Outil = Outil.Pot, C1 = os, Force = 0.80f, Sur = Matieres.Robe, Pieces = new[] { Slots.Tete, Slots.Bouche } });
        // Cornes, plaques et griffes d'os noirci : tout ce qui est dur sauf les dents et les yeux.
        l.Add(new Couche { Outil = Outil.Pot, C1 = H(0.08f, 0.24f, R(0.15f, 0.22f)), Force = 0.82f, Sur = Matieres.Corne, Pieces = b.Parts.Keys.Where(q => Slots.Base(q) is not (Slots.Bouche or Slots.Yeux) && !(crane && Slots.Base(q) == Slots.Tete)).SelectMany(q => new[] { q, Slots.Base(q) }).Append(Slots.Oreilles).Distinct().ToArray() });
        Mo(Motif.Ventre, suie, cendre, 0.5f, R(0.30f, 0.5f), R(0.6f, 0.8f), 0.55f, pieces: corps);
        switch (r.Next(4))
        {
            case 0: Mo(Motif.Craquelures, sang, null, R(0.5f, 0.8f), R(0.05f, 0.09f), R(0.7f, 1f), 0.85f, Effet.Cicatrice, pieces: corps); break;
            case 1: Mo(Motif.Echine, os, null, 0.5f, R(0.10f, 0.22f), R(0.8f, 1f), 0.6f, Effet.Usure, pieces: corps); break;
            case 2: Mo(Motif.Tigre, cendre, null, R(0.4f, 0.7f), R(0.25f, 0.4f), R(0.6f, 0.9f), 0.5f, pieces: corps); break;
            default: Mo(Motif.Marbrure, sang, null, R(0.4f, 0.7f), R(0.2f, 0.32f), R(0.7f, 1f), 0.6f, Effet.Luisant, pieces: corps); break;
        }
        // Du sang sec au museau et aux griffes de devant : on sait ce qu'il vient de faire.
        Mo(Motif.Extremites, sang, null, 0.5f, 0.45f, R(0.24f, 0.34f), 0.85f, Effet.Luisant, Matieres.Robe, Slots.Tete, Slots.Bouche, Slots.PiedAvant);
        // Sur les terres de feu ou les mondes étranges, une braise couve sous la peau.
        if (pays is Zone.Feu or Zone.Soufre || r.NextDouble() < etrangete - 0.35f) Mo(Motif.Craquelures, Color.FromHtml(pays == Zone.Soufre ? "b8851f" : "b83c14"), null, 0.6f, R(0.035f, 0.06f), 0.8f, 0.9f, Effet.Lueur, pieces: corps);
        // Ses yeux luisent : la nuit, on les voit avant lui.
        var iris = Color.FromHtml(new[] { "d9901a", "c43a12", "b8c23a" }[r.Next(3)]); l.Add(new Couche { Outil = Outil.Pot, C1 = iris, Force = 0.75f, Effet = Effet.Lueur, Sur = Matieres.Corne | Matieres.Robe, Pieces = b.Parts.Keys.Where(q => Slots.Base(q) == Slots.Yeux).Append(Slots.Yeux).Distinct().ToArray() });
        (b.Hue, b.Saturation, b.Value) = (h, 0.2f, 0.17f);
    }

    /// <summary>Défauts relevés par la piste du banc, joués d'un trait, sans affichage. Le plan est jugé avec ses vraies tailles.</summary>
    public static List<string> Juge(Node hote, CreatureBlueprint plan)
    {
        var c = new Chimere.Banc.Coureur { Plan = plan, Cru = true, Visible = false, ProcessMode = Node.ProcessModeEnum.Disabled }; hote.AddChild(c); const double dt = 1 / 60.0;
        for (int i = 0; i < 6000 && !c.Fini; i++) { c.Bete.Walker._Process(dt); c._Process(dt); if (i % 4 == 0) Sauvages.Moteur(); }
        var d = new List<string>(); var b = c.Bete; if (!c.Fini) d.Add("n'arrive pas au bout de la piste");
        // Les seuils du banc valent pour des pattes de 60 cm : les écarts en centimètres et les à-coups se jugent à la taille de la bête.
        float k = b.Legs.Count == 0 ? 1f : Mathf.Clamp(b.Legs.Average(l => l.Length) / 0.6f, 1f, 2.2f);
        foreach (var r in c.Releves)
        {
            string ou = Chimere.Banc.Piste.Epreuves[r.Epreuve].Nom; void Si(bool mal, string quoi) { if (mal) d.Add($"{ou} : {quoi}"); }
            Si(r.TauxDecolle > 8f * k, $"pieds décollés {r.TauxDecolle:0} %"); Si(!r.Course && r.TauxVol > 20f, $"sautille {r.TauxVol:0} %"); Si(r.Enfonce > 0.08f * k, $"pied enfoncé de {r.Enfonce * 100:0} cm"); Si(r.GlisseParMetre > 8f, $"patine {r.GlisseParMetre:0} cm/m");
            Si(r.Genou > (r.Course ? 52f : 45f), $"patte qui claque {r.Genou:0}°"); Si(r.Secousse > (r.Course ? 75f : 45f) * k, $"tête secouée {r.Secousse:0} m/s²"); Si(r.VentreMin < -0.03f, $"ventre dans le sol {-r.VentreMin * 100:0} cm");
            if (r.Epreuve == Chimere.Banc.Piste.Place) { Si(r.Pas > 1, "piétine à l'arrêt"); Si(r.Vie > 0.17f * k, "gigote à l'arrêt"); }
            if (r.Epreuve == Chimere.Banc.Piste.Gestes) { Si(!r.Touche || r.Allonge < 0.2f, $"attaque sans allonge {r.Allonge * 100:0} cm"); Si(r.TeteMin < -0.05f * k, $"tête dans le sol {-r.TeteMin * 100:0} cm"); }
        }
        // Une bête de cauchemar n'est ni courtaude ni bancale.
        if (b.BalanceMargin < -0.12f) d.Add($"déséquilibrée de {-b.BalanceMargin * 100:0} cm"); if (Mathf.Max(b.BodyLength * 0.55f, b.TopHeight) < 2.1f) d.Add($"trop petite ({b.BodyLength:0.0} m de long, {b.TopHeight:0.0} m de haut)");
        hote.RemoveChild(c); c.Free(); return d;
    }

    const int Tirages = 6;
    /// <summary>À augmenter quand les charpentes, les pièces ou le tirage changent : les choix gardés au carnet sont alors refaits.</summary>
    public const int Version = 5;
    /// <summary>Le choix déjà fait à une visite précédente, ou un nouveau.</summary>
    public static (CreatureBlueprint plan, int essai, List<string> defauts) Retrouve(Node hote, ParamPlanete p, Zone pays, float etrangete)
    {
        var defauts = new List<string>(); var essai = Memoire.Garde(p, "seigneur", () => { var c = Choisit(hote, p.Graine, pays, etrangete); defauts = c.defauts; return new[] { c.essai }; })[0];
        return (Tire(p.Graine, essai, pays, etrangete), essai, defauts);
    }

    /// <summary>Le premier tirage sans défaut ; à défaut, le moins mauvais.</summary>
    public static (CreatureBlueprint plan, int essai, List<string> defauts) Choisit(Node hote, int graine, Zone pays, float etrangete)
    {
        (CreatureBlueprint plan, int essai, List<string> defauts) mieux = (null, -1, null);
        for (int i = 0; i < Tirages; i++) { var b = Tire(graine, i, pays, etrangete); var d = Juge(hote, b); if (mieux.plan == null || d.Count < mieux.defauts.Count) mieux = (b, i, d); if (d.Count == 0) break; }
        return mieux;
    }

    /// <summary>Un nom propre, puis ce que les autres bêtes en diraient.</summary>
    public static (string nom, string titre) Nomme(int graine, Zone pays)
    {
        var r = new Random(unchecked(graine * 31337 + 5)); string mot = Noms.Mot(r); while (mot is "Mordor" or "Sauron") mot = Noms.Mot(r);   // déjà pris ailleurs
        var ou = pays switch
        {
            Zone.Marais => "des vases", Zone.Desert => "des sables", Zone.Bosquet => "des bois", Zone.Jungle => "des lianes", Zone.Savane => "des braises", Zone.Neige => "des neiges", Zone.Champignons => "des spores",
            Zone.Feu => "des cendres", Zone.Soufre => "du soufre", Zone.Cristal => "des cristaux", Zone.Foudre => "des orages", _ => "des plaines",
        };
        var t = new[] { $"la Faim {ou}", $"l’Ombre {ou}", $"la Mâchoire {ou}", "le Dernier Cri", "Celui qui reste", "la Fin des troupeaux", $"le Fossoyeur {ou}", "Celle que l’on n’entend pas", "le Roi sans meute", $"la Longue Nuit {ou}", "Celui qui compte les os", "la Dernière Chose vue", $"le Mangeur {ou}", "Celle qui revient", "le Silence qui marche", $"la Vieille Dent {ou}" };
        return (mot, t[(int)((uint)(graine * 2654435761L) >> 8) % t.Length]);   // deux planètes voisines n'ont pas le même titre
    }
}
