using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

public enum Regime { Herbivore, Omnivore, Carnivore }

/// <summary>Tempérament : ce que fait une bête quand on l'approche ou qu'on la blesse.</summary>
public enum Humeur { Craintive, Fiere, Territoriale, Predatrice }

/// <summary>Une espèce sauvage d'une planète : sa fiche de créature, son régime, son caractère, son pays.</summary>
public class Espece
{
    public int Id;
    /// <summary>Vit au fond des montagnes creuses ; et n'a pas d'yeux, mais entend.</summary>
    public bool Grotte, Aveugle;
    public string Nom;
    public CreatureBlueprint Plan;
    public CreatureStats Stats;
    public Regime Regime;
    public Humeur Humeur;
    public Zone Pays;
    /// <summary>Taille d'un groupe.</summary>
    public int Min, Max;
    public float Vie, Degats;
    public float Poids => Stats.Weight;
    /// <summary>Seule de son espèce, elle porte un nom propre : le grand prédateur.</summary>
    public bool Unique;
    /// <summary>Son nom dans une phrase : « le X des bois », ou son nom propre.</summary>
    public string Avec(string article) => Unique ? Nom : $"{article} {Nom}";
    public bool Chasse => Regime != Regime.Herbivore;
    /// <summary>Points d'ADN gagnés à la vaincre, une bouchée à la fois.</summary>
    public int Adn => Unique ? 120 : Mathf.Clamp(Mathf.RoundToInt(2 + Vie * 0.03f + Degats * 0.08f), 2, 14);
}

/// <summary>Règles de combat communes au joueur et aux bêtes sauvages : tout vient de la fiche de la créature.</summary>
public static class Combat
{
    public static float Vie(CreatureStats s) => Mathf.Clamp(38f + s[StatKeys.Resistance] * 7f + s.Weight * 0.09f, 35f, 280f);

    public static float Degats(CreatureBlueprint b, CreatureStats s)
    {
        float cornes = b.DetailKeys(Slots.Oreilles).Count(k => b.Def(k)?.Category == "corne"), d = 6f + Mathf.Sqrt(s.Weight) * 0.55f;
        if (s.Diet.Contains("proie")) d += s.Diet.Contains("fruit") ? 4f : 9f;
        return d + Mathf.Min(cornes, 4) * 3f + (s.Has("saisie") ? 2f : 0f);
    }

    public static Regime Regime(CreatureStats s) => !s.Diet.Contains("proie") ? World.Regime.Herbivore : s.Diet.Contains("fruit") || s.Diet.Contains("herbe") ? World.Regime.Omnivore : World.Regime.Carnivore;

    public static string Dit(Regime r) => r switch { World.Regime.Herbivore => "herbivore", World.Regime.Omnivore => "omnivore", _ => "carnivore" };
}

/// <summary>Invente la faune d'une planète, toujours la même pour une graine. Les nouveaux animaux du registre y entrent d'eux-mêmes.</summary>
public static class Especes
{
    static readonly Dictionary<string, Zone[]> Pays = new()
    {
        ["poney"] = new[] { Zone.Prairie, Zone.Savane, Zone.Bosquet }, ["dromadaire"] = new[] { Zone.Desert, Zone.Savane, Zone.Soufre },
        ["crocodile"] = new[] { Zone.Marais, Zone.Lagon, Zone.Jungle, Zone.Soufre }, ["chimpanze"] = new[] { Zone.Jungle, Zone.Bosquet, Zone.Champignons },
        ["loup"] = new[] { Zone.Neige, Zone.Bosquet, Zone.Prairie, Zone.Foudre, Zone.Montagne }, ["bison"] = new[] { Zone.Prairie, Zone.Neige }, ["cerf"] = new[] { Zone.Bosquet, Zone.Prairie, Zone.Cristal },
        ["ours"] = new[] { Zone.Neige, Zone.Bosquet, Zone.Champignons, Zone.Cristal, Zone.Montagne }, ["lion"] = new[] { Zone.Savane, Zone.Desert }, ["rhinoceros"] = new[] { Zone.Savane, Zone.Marais, Zone.Feu },
        ["sanglier"] = new[] { Zone.Bosquet, Zone.Marais, Zone.Champignons, Zone.Foudre }, ["bouquetin"] = new[] { Zone.Neige, Zone.Desert, Zone.Feu, Zone.Foudre, Zone.Montagne }, ["gorille"] = new[] { Zone.Jungle, Zone.Champignons },
        ["varan"] = new[] { Zone.Desert, Zone.Lagon, Zone.Jungle, Zone.Feu, Zone.Soufre }, ["dragon"] = new[] { Zone.Feu }, ["requin"] = new[] { Zone.Mer }, ["requin_marteau"] = new[] { Zone.Mer }, ["aigle"] = new[] { Zone.Neige, Zone.Desert, Zone.Prairie, Zone.Savane, Zone.Montagne },
        ["corbeau"] = new[] { Zone.Bosquet, Zone.Foudre, Zone.Champignons, Zone.Montagne }, ["vautour"] = new[] { Zone.Desert, Zone.Savane, Zone.Feu, Zone.Soufre },
        ["faucon"] = new[] { Zone.Neige, Zone.Savane, Zone.Foudre, Zone.Montagne }, ["serpentaire"] = new[] { Zone.Savane, Zone.Prairie, Zone.Desert }, ["casoar"] = new[] { Zone.Jungle, Zone.Bosquet, Zone.Marais }, ["pelican"] = new[] { Zone.Lagon, Zone.Marais }, ["flamant"] = new[] { Zone.Lagon, Zone.Marais, Zone.Soufre }, ["ara"] = new[] { Zone.Jungle, Zone.Bosquet, Zone.Champignons }, ["albatros"] = new[] { Zone.Lagon, Zone.Neige, Zone.Foudre },
        ["effraie"] = new[] { Zone.Bosquet, Zone.Prairie, Zone.Cristal },
        ["roussette"] = new[] { Zone.Jungle, Zone.Champignons, Zone.Foudre, Zone.Montagne },
        ["raie"] = new[] { Zone.Mer }, ["hippocampe"] = new[] { Zone.Mer }, ["orque"] = new[] { Zone.Mer }, ["phoque"] = new[] { Zone.Mer }, ["rascasse"] = new[] { Zone.Mer }, ["narval"] = new[] { Zone.Mer }, ["tortue"] = new[] { Zone.Mer }, ["poulpe"] = new[] { Zone.Mer }, ["murene"] = new[] { Zone.Mer }, ["homard"] = new[] { Zone.Mer },
        ["toucan"] = new[] { Zone.Jungle, Zone.Lagon },
    };
    static readonly string[] Cornes = { "corne_belier", "corne_bois", "corne_bouc", "corne_rhino", "corne_spirale", "corne_taureau" };

    static string Lieu(Zone z) => z switch
    {
        Zone.Mer => "des profondeurs", Zone.Prairie => "des prairies", Zone.Marais => "des vases", Zone.Desert => "des sables", Zone.Bosquet => "des bois", Zone.Jungle => "des lianes",
        Zone.Savane => "des braises", Zone.Neige => "des neiges", Zone.Lagon => "des lagunes", Zone.Champignons => "des spores",
        Zone.Feu => "des cendres", Zone.Soufre => "du soufre", Zone.Cristal => "des cristaux", Zone.Foudre => "des orages", Zone.Montagne => "des gouffres", _ => "errant",
    };

    /// <summary>Par biome : des herbivores en troupe, une bête de caractère, un prédateur.</summary>
    public static List<Espece> Genere(ParamPlanete p)
    {
        var r = new Random(p.Graine * 17 + 4001); var res = new List<Espece>();
        var animaux = PartRegistry.Animals.Where(a => a.Length > 0 && !Core.Catalogue.DAilleurs(a)).OrderBy(a => a, StringComparer.Ordinal).ToList();
        // Le marin viendra avec son propre milieu ; le dragon hante les terres de feu.
        // Une bête à nageoires vit en mer, et nulle part ailleurs.
        bool Marin(string a) => Pays.TryGetValue(a, out var z) ? z.Contains(Zone.Mer) : PartRegistry.All.Any(d => d.Animal == a && d.Nageoire);
        var terre = animaux.Where(a => !Marin(a)).ToList(); var mer = animaux.Where(Marin).ToList();
        foreach (int z in Biomes.Terres.Where(z => z != Zone.Montagne))
            foreach (var voulu in new[] { Regime.Herbivore, Regime.Omnivore, Regime.Carnivore })
            {
                if (voulu == Regime.Omnivore && r.NextDouble() < 0.35) continue;
                res.Add(Invente(r, p, (Zone)z, voulu, terre, res.Count));
            }
        foreach (var voulu in mer.Select(De).Where(x => x != null).Select(x => x.Value).Distinct().OrderBy(x => x)) res.Add(Invente(r, p, Zone.Mer, voulu, mer, res.Count));
        // Les montagnes viennent en dernier : les autres espèces gardent leur numéro.
        foreach (var voulu in new[] { Regime.Herbivore, Regime.Omnivore, Regime.Carnivore }) res.Add(Invente(r, p, Zone.Montagne, voulu, terre, res.Count));
        // Celles d'en dessous ont leur propre hasard : rien ne change pour les autres.
        var rg = new Random(p.Graine * 41 + 7); foreach (bool ch in new[] { true, false }) if (Blafarde(rg, p, ch, animaux, res.Count) is { } b) res.Add(b);
        return res;
    }

    /// <summary>Bêtes blêmes des galeries, faites de bêtes connues : un chasseur sans yeux, et ce qu'il mange.</summary>
    static Espece Blafarde(Random r, ParamPlanete p, bool chasse, List<string> animaux, int id)
    {
        // (corps, tête) : des silhouettes basses, qui vont à tâtons ; puis de petites proies.
        var choix = (chasse ? new[] { ("gorille", "crocodile"), ("varan", "crocodile"), ("ours", "roussette"), ("chimpanze", "varan"), ("loup", "crocodile") } : new[] { ("sanglier", "sanglier"), ("bouquetin", "sanglier"), ("poney", "bouquetin"), ("chimpanze", "gorille") }).Where(c => animaux.Contains(c.Item1) && animaux.Contains(c.Item2)).ToList();
        if (choix.Count == 0) return null; var (corps, tete) = choix[r.Next(choix.Count)]; var b = CreatureBlueprint.Pure(corps); var q = CreatureBlueprint.Pure(tete);
        foreach (var k in b.Parts.Keys.Where(k => Slots.Base(k) == Slots.Oreilles).ToList()) b.Parts.Remove(k); foreach (var s in new[] { Slots.Tete, Slots.Bouche, Slots.Oreilles }) if (q.Parts.TryGetValue(s, out var e)) b.Parts[s] = e;
        if (chasse) b.Parts.Remove(Slots.Yeux); else if (q.Parts.TryGetValue(Slots.Yeux, out var y)) b.Parts[Slots.Yeux] = y;
        foreach (var s in new[] { Slots.Avant, Slots.Arriere }) if (b.Parts.TryGetValue(s, out var e)) e.Grounded = true;
        float t = chasse ? 1.28f + 0.2f * (float)r.NextDouble() : 0.62f + 0.12f * (float)r.NextDouble(); foreach (var e in b.Parts.Values) { var d = PartRegistry.Get(e.Id); e.Scale = Mathf.Clamp(e.Scale * t, d.MinScale, d.MaxScale); }
        b.Hue = 0.05f; b.Saturation = 0.10f; b.Value = chasse ? 0.60f : 0.52f; b.Peinture.Couches.AddRange(RobesSauvages.Bleme(r, chasse)); var st = CreatureStats.Compute(b); var reg = Combat.Regime(st);
        var esp = new Espece { Id = id, Plan = b, Stats = st, Regime = reg, Pays = Zone.Montagne, Grotte = true, Aveugle = chasse, Nom = $"{Noms.Mot(r)} {(chasse ? "sans yeux" : "blême")}", Vie = Combat.Vie(st), Degats = Combat.Degats(b, st) * 0.62f, Humeur = chasse ? Humeur.Predatrice : Humeur.Craintive, Min = 1, Max = 3 }; b.Name = esp.Nom; return esp;
    }

    static Regime? De(string animal) => PartRegistry.All.FirstOrDefault(d => d.Animal == animal && d.Type == PartType.Bouche) is { } b
        ? !b.Diet.Contains("proie") ? Regime.Herbivore : b.Diet.Contains("fruit") || b.Diet.Contains("herbe") ? Regime.Omnivore : Regime.Carnivore : null;

    static Espece Invente(Random r, ParamPlanete p, Zone z, Regime voulu, List<string> animaux, int id)
    {
        string Tire(IEnumerable<string> l) { var t = l.ToList(); return t[r.Next(t.Count)]; }
        var gueules = animaux.Where(a => De(a) == voulu).ToList(); if (gueules.Count == 0) gueules = animaux;
        var chezEux = animaux.Where(a => Pays.TryGetValue(a, out var q) && q.Contains(z)).ToList(); if (chezEux.Count == 0) chezEux = animaux;
        // La gueule fait le régime ; le corps vient du pays, ou de la même bête quand elle y vit déjà.
        var g = gueules.Where(chezEux.Contains).ToList(); var tete = Tire(g.Count > 0 && r.NextDouble() < 0.9 ? g : gueules);
        // Des bêtes crédibles d'abord ; les mélanges se multiplient avec l'étrangeté du monde.
        bool pur = r.NextDouble() > 0.12 + 0.75 * p.Etrangete;
        var corps = pur ? tete : Tire(chezEux);
        var b = CreatureBlueprint.Pure(corps); b.Name = "";
        void Prend(string animal, params string[] slots)
        {
            var q = CreatureBlueprint.Pure(animal);
            foreach (var s in slots) if (q.Parts.TryGetValue(s, out var e)) b.Parts[s] = e; else if (!Slots.Required.Contains(s)) b.Parts.Remove(s);
            // Une tête emmène ses cornes et ses bois, et laisse ceux de l'autre.
            if (!slots.Contains(Slots.Oreilles)) return;
            foreach (var k in b.Parts.Keys.Where(k => k != Slots.Oreilles && Slots.Base(k) == Slots.Oreilles).ToList()) b.Parts.Remove(k);
            foreach (var (k, e) in q.Parts) if (k != Slots.Oreilles && Slots.Base(k) == Slots.Oreilles) b.Parts[k] = e;
        }
        if (tete != corps) Prend(tete, Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Oreilles);
        if (!pur)
        {
            if (r.NextDouble() < 0.35) Prend(Tire(chezEux), Slots.Queue);
            if (r.NextDouble() < 0.30) Prend(Tire(animaux), Slots.Dos);
            if (r.NextDouble() < 0.30) Prend(Tire(chezEux), Slots.Arriere, Slots.PiedArriere, Slots.Avant, Slots.PiedAvant);
        }
        foreach (var s in new[] { Slots.Avant, Slots.Arriere }) if (b.Parts.TryGetValue(s, out var e)) e.Grounded = true;
        if (voulu != Regime.Carnivore && z != Zone.Mer && !b.Parts.Values.Any(e => PartRegistry.Get(e.Id).Category == "corne") && r.NextDouble() < 0.4 && Cornes.Where(c => PartRegistry.Get(c) != null).ToList() is { Count: > 0 } cs) b.Parts[b.FreeKey(Slots.Oreilles)] = new PartEntry { Id = cs[r.Next(cs.Count)], Host = Slots.Tete, Pos = Chimere.Creatures.CreatureAssembler.SiegeCorne(b.Def(Slots.Tete)), Scale = 0.9f + 0.7f * (float)r.NextDouble() };
        // Taille de l'espèce.
        float t = 0.82f + 0.4f * (float)r.NextDouble();
        foreach (var e in b.Parts.Values) { var d = PartRegistry.Get(e.Id); e.Scale = Mathf.Clamp(e.Scale * t, d.MinScale, d.MaxScale); }
        // Des ailes assez larges pour la porter, si elles peuvent l'être.
        if (b.Parts.TryGetValue(Slots.Dos, out var ailes) && PartRegistry.Get(ailes.Id) is { Voilure: > 0 } da)
            for (int i = 0; i < 12 && CreatureStats.Compute(b).Aisance < 1.08f && ailes.Scale < 1.4f; i++) ailes.Scale = Mathf.Min(1.4f, ailes.Scale * 1.06f);
        var pays = z == Zone.Mer ? Zone.Lagon : z;
        // Robe : celle du pays (voir RobesSauvages) ; cette teinte-ci ne touche que les cornes et les ornements.
        var sol = Biomes.Tous[(int)pays].Sol1.Lerp(Biomes.Tous[(int)pays].Pelage with { A = 1 }, Biomes.Tous[(int)pays].Pelage.A * 0.5f).Lerp(b.Tint, 0.45f); sol.ToHsv(out float h, out float sa, out float v);
        b.Hue = Mathf.PosMod(h + ((float)r.NextDouble() - 0.5f) * (0.06f + 0.4f * p.Etrangete), 1f); b.Saturation = Mathf.Clamp(sa * (0.7f + 0.5f * (float)r.NextDouble()) + 0.15f * p.Etrangete, 0.05f, 0.5f);
        b.Value = Mathf.Clamp(v * (voulu == Regime.Carnivore ? 0.68f : 0.95f), 0.17f, 0.62f);
        b.Peinture.Couches.AddRange(RobesSauvages.Tire(p, pays, voulu, id, pur && chezEux.Contains(corps)));
        var st = CreatureStats.Compute(b); var reg = Combat.Regime(st); bool grosse = st.Weight > 430f || b.Parts.Values.Any(e => PartRegistry.Get(e.Id).Category == "corne");
        var esp = new Espece
        {
            Id = id, Plan = b, Stats = st, Regime = reg, Pays = z, Nom = $"{Noms.Mot(r)} {Lieu(z)}", Vie = Combat.Vie(st), Degats = Combat.Degats(b, st) * 0.62f,
            Humeur = reg switch { Regime.Carnivore => Humeur.Predatrice, Regime.Omnivore => Humeur.Territoriale, _ => grosse ? Humeur.Fiere : Humeur.Craintive },
            Min = reg == Regime.Herbivore ? 3 : reg == Regime.Omnivore ? 2 : 1, Max = reg == Regime.Herbivore ? 5 : reg == Regime.Omnivore ? 3 : 2,
        };
        b.Name = esp.Nom;
        return esp;
    }
}
