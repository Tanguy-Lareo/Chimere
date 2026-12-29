using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Créatures types qui servent aux bancs d'essai : animaux purs, bipèdes, colonnes pliées, yeux déplacés.</summary>
public static class Exemples
{
    public static readonly string[] Noms =
    {
        "poney", "crocodile", "dromadaire", "chimpanze", "loup", "lion", "ours", "sanglier", "varan", "dragon", "rhinoceros", "cerf", "bouquetin", "gorille", "bison", "aigle", "corbeau", "vautour", "effraie", "faucon", "serpentaire", "casoar", "pelican", "flamant", "ara", "albatros", "crocodile_dresse", "poney_dresse", "singe_dresse",
        "dos_voute", "gueule_basse", "cyclope", "pattes_ecartees", "cornu", "herisse", "loup_garou", "poney_loup", "gorille_dresse",
        "roussette", "toucan", "requin", "raie", "hippocampe", "orque", "tortue",
        "coureur", "poulpe",
        "loup+milieu:loup", "crocodile+milieu:crocodile", "centaure",   // six pattes, puis quatre et deux bras
        "murene", "homard", "requin_marteau", "phoque", "rascasse", "narval", "blinde", "veilleur", "corolle", "souffleur", "enlaceur", "linceul", "avaleur", "cisaille", "cimier",
    };

    /// <summary>Un mélange dit en une ligne : « cerf+tete:bison+pattes:lion ». « tete » emmène gueule, yeux, oreilles et cornes ;
    /// « pattes » les quatre membres et leurs pieds ; sinon, un emplacement à la fois.</summary>
    public static CreatureBlueprint Melange(string dit)
    {
        var mots = dit.Split('+'); var b = CreatureBlueprint.Pure(mots[0]); b.Name = dit;
        foreach (var m in mots.Skip(1))
        {
            if (m.StartsWith("dos=")) { b.Spine = m[4..].Split('_').Select(x => x.ToFloat()).ToArray(); continue; }   // « dos=0_6_28_26 » : redresse le corps
            // « queue@1.6^-35_0_0 » oriente aussi la pièce : tangage, lacet, roulis en degrés.
            // « tete@2.5 » gonfle la pièce en place ; « tete@2.5:corbeau » la remplace et la gonfle.
            string gauche = m.Split(':')[0], angles = gauche.Contains('^') ? gauche.Split('^')[1] : null; gauche = gauche.Split('^')[0]; string quoi = gauche.Split('@')[0]; float taille = gauche.Contains('@') ? gauche.Split('@')[1].ToFloat() : 1f;
            void Gonfle(string slot) { if (b.Parts.TryGetValue(slot, out var x)) x.Scale = Mathf.Clamp(x.Scale * taille, PartRegistry.Get(x.Id).MinScale, PartRegistry.Get(x.Id).MaxScale); }
            void Tourne(string slot) { if (angles != null && b.Parts.TryGetValue(slot, out var x)) { var a = angles.Split('_'); x.Rot = new Vector3(a[0].ToFloat(), a.Length > 1 ? a[1].ToFloat() : 0, a.Length > 2 ? a[2].ToFloat() : 0); } }
            if (!m.Contains(':')) { foreach (var x in quoi == "pattes" ? new[] { Slots.Avant, Slots.Arriere } : new[] { quoi }) { Gonfle(x); Tourne(x); } continue; }
            string animal = m.Split(':')[1]; var q = CreatureBlueprint.Pure(animal);
            string[] slots = quoi switch
            {
                "tete" => new[] { Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Oreilles }, "avant" => new[] { Slots.Avant, Slots.PiedAvant },
                "arriere" => new[] { Slots.Arriere, Slots.PiedArriere }, "pattes" => new[] { Slots.Avant, Slots.PiedAvant, Slots.Arriere, Slots.PiedArriere }, _ => new[] { quoi },
            };
            if (quoi == Slots.Milieu)   // « loup+milieu:ours » : ses pattes arrière, et leurs pieds, en plus au milieu
            {
                foreach (var (k, s) in new[] { (Slots.Milieu, Slots.Arriere), (Slots.PiedMilieu, Slots.PiedArriere) }) if (q.Parts.TryGetValue(s, out var p)) b.Parts[k] = p.Clone();
                continue;
            }
            if (quoi == "cornes")   // « loup+cornes@2:narval » : ses cornes en plus, plantées sur le front ; une corne unique reste au milieu
            {
                foreach (var e in q.Parts.Values.Where(e => PartRegistry.Get(e.Id)?.Category == "corne").Select(e => e.Clone()))
                {
                    int n = 2; while (b.Parts.ContainsKey($"{Slots.Oreilles}#{n}")) n++;
                    var front = Chimere.Creatures.CreatureAssembler.SiegeCorne(b.Def(Slots.Tete)); if (Mathf.Abs(PartRegistry.Get(e.Id).Siege.X) < 0.01f) front.X = 0;
                    e.Host = Slots.Tete; e.Pos = front; b.Parts[$"{Slots.Oreilles}#{n}"] = e; Gonfle($"{Slots.Oreilles}#{n}");
                }
                continue;
            }
            bool Vise(string k) => slots.Contains(Slots.Base(k));   // cornes et yeux de plus suivent la tête
            foreach (var k in b.Parts.Keys.Where(Vise).ToList()) b.Parts.Remove(k);
            foreach (var (k, e) in q.Parts) if (Vise(k)) { b.Parts[k] = e; if (e.Host == Slots.Tete && slots[0] != Slots.Tete) e.Pos = Chimere.Creatures.CreatureAssembler.SiegeSur(PartRegistry.Get(e.Id), b.Def(Slots.Tete)); }
            foreach (var x in quoi == "pattes" ? new[] { Slots.Avant, Slots.Arriere } : new[] { slots[0] }) { Gonfle(x); Tourne(x); }
        }
        return b;
    }

    public static CreatureBlueprint Get(string nom)
    {
        CreatureBlueprint b;
        void Put(string slot, string id, bool grounded = true) => b.Parts[slot] = new PartEntry { Id = id, Grounded = grounded };
        void Turn(string slot, float x, float y = 0, float z = 0) { if (b.Parts.TryGetValue(slot, out var e)) e.Rot = new Vector3(x, y, z); }
        // Ajoute un détail posé librement, sans remplacer ceux qui y sont.
        void Pose(string id, string on, float x, float y, float z, float scale) =>
            b.Parts[b.FreeKey(Slots.Natural(PartRegistry.Get(id).Type))] = new PartEntry { Id = id, Host = on, Pos = new Vector3(x, y, z), Scale = scale };
        if (nom.StartsWith("seigneur")) { var q = nom[8..].Split('.'); b = World.Seigneurs.Tire(q[0].ToInt(), q.Length > 1 ? q[1].ToInt() : 0, q.Length > 2 ? (World.Zone)q[2].ToInt() : World.Zone.Prairie); b.Name = nom; return b; }   // « seigneur7.0 » : graine, tirage
        if (nom.Contains('+')) return Melange(nom);
        switch (nom)
        {
            case "crocodile_dresse":
                b = CreatureBlueprint.Pure("crocodile");
                b.Spine = new[] { 26f, 24f, 18f, 10f };
                Put(Slots.Arriere, "dromadaire_arriere"); Put(Slots.PiedArriere, "dromadaire_pied_arriere");
                Put(Slots.Avant, "chimpanze_avant", false); Put(Slots.PiedAvant, "chimpanze_pied_avant");
                Turn(Slots.Avant, -35);
                break;
            case "poney_dresse":
                b = CreatureBlueprint.Pure("poney");
                b.Spine = new[] { 28f, 26f, 18f, 8f };
                Put(Slots.Avant, "chimpanze_avant", false); Put(Slots.PiedAvant, "chimpanze_pied_avant");
                break;
            case "singe_dresse":
                b = CreatureBlueprint.Pure("chimpanze");
                b.Spine = new[] { 16f, 14f, 10f, 6f };
                b.Parts[Slots.Avant].Grounded = false;
                break;
            case "gorille_dresse":   // le ventre le plus lourd sur les jambes les plus courtes
                b = CreatureBlueprint.Pure("gorille");
                b.Spine = new[] { 16f, 14f, 10f, 6f };
                b.Parts[Slots.Avant].Grounded = false;
                break;
            case "dos_voute":
                b = CreatureBlueprint.Pure("crocodile");
                b.Spine = new[] { 14f, -20f, -20f, 10f };
                break;
            case "gueule_basse":
                b = CreatureBlueprint.Pure("poney");
                Put(Slots.Bouche, "crocodile_bouche");
                Turn(Slots.Cou, 25); Turn(Slots.Tete, 20); Turn(Slots.Bouche, 18); Turn(Slots.Oreilles, -30, 0, -20);
                break;
            case "cyclope":
                b = CreatureBlueprint.Pure("dromadaire");
                b.Parts[Slots.Yeux] = new PartEntry { Id = "crocodile_yeux", Scale = 2.2f, Host = Slots.Tete, Pos = new Vector3(0, 0.2f, 0.3f) };
                break;
            case "pattes_ecartees":
                b = CreatureBlueprint.Pure("dromadaire");
                Turn(Slots.Avant, 0, 20, 22); Turn(Slots.Arriere, 15, 15, 18);
                b.Parts[Slots.Yeux] = new PartEntry { Id = "crocodile_yeux", Scale = 2f, Host = Slots.Corps, Pos = new Vector3(0.2f, 0.1f, 0.6f) };
                break;
            case "poney_cornu":   // oreilles et cornes, comme en portent les espèces sauvages
            case "ours_cornu":
                b = CreatureBlueprint.Pure(nom.Split('_')[0]); var front = Chimere.Creatures.CreatureAssembler.SiegeCorne(b.Def(Slots.Tete)); Pose(nom[0] == 'p' ? "corne_belier" : "corne_taureau", Slots.Tete, front.X, front.Y, front.Z, 1.2f);
                break;
            case "cornu":   // plusieurs paires de cornes, une corne au milieu, deux paires d'oreilles
                b = CreatureBlueprint.Pure("poney");
                foreach (var s in new[] { Slots.Tete, Slots.Bouche, Slots.Yeux }) Put(s, "crocodile_" + s);
                Pose("corne_belier", Slots.Tete, 0.09f, 0.13f, 0.04f, 1.1f);
                Pose("corne_bouc", Slots.Tete, 0.085f, 0.10f, 0.17f, 0.85f);
                Pose("corne_rhino", Slots.Tete, 0f, 0.12f, 0.52f, 0.7f);
                Pose("poney_oreilles", Slots.Cou, 0.12f, 0.35f, 0.20f, 1.5f);
                Pose("acc_defense", Slots.Bouche, 0.07f, -0.02f, 0.30f, 0.9f);
                b.Skin = "cuir"; b.Hue = 0.03f; b.Saturation = 0.30f; b.Value = 0.30f;
                break;
            case "herisse":   // accessoires partout : échine, queue, pattes, bosse
                b = CreatureBlueprint.Pure("dromadaire");
                Put(Slots.Queue, "crocodile_queue"); Put(Slots.Oreilles, "chimpanze_oreilles");
                Pose("crocodile_yeux", Slots.Tete, 0.09f, 0.10f, 0.33f, 0.9f);
                Pose("corne_bois", Slots.Tete, 0.05f, 0.16f, 0.16f, 1.1f);
                for (int i = 0; i < 4; i++) Pose("acc_plaque", Slots.Cou, 0f, 0.25f + 0.15f * i, 0.02f + 0.09f * i, 0.8f);
                Pose("acc_epine", Slots.Dos, 0f, 0.4f, 0f, 1.6f);
                Pose("acc_epine", Slots.Dos, 0.12f, 0.25f, 0.1f, 1.2f);
                Pose("acc_voile", Slots.Queue, 0f, 0.05f, -1.0f, 0.8f);
                Pose("acc_epine", Slots.Avant, 0.12f, -0.62f, 0f, 1f);
                Pose("acc_bubons", Slots.Corps, 0.28f, 0f, -0.1f, 1.4f);
                Pose("acc_crins", Slots.Corps, 0f, -0.3f, 0.45f, 1.5f);
                break;
            case "loup_garou":   // loup dressé : bras et mains de chimpanzé, cornes, teinte unique par-dessus la robe
                b = CreatureBlueprint.Pure("loup");
                b.Spine = new[] { 26f, 24f, 18f, 8f };
                Put(Slots.Avant, "chimpanze_avant", false); Put(Slots.PiedAvant, "chimpanze_pied_avant");
                Pose("corne_bouc", Slots.Tete, 0.035f, 0.10f, 0.06f, 0.7f);
                b.Skin = "chimpanze"; b.Hue = 0.05f; b.Saturation = 0.20f; b.Value = 0.26f;
                break;
            case "poney_loup":   // corps ancien, tête, cou, queue et pattes avant de loup : robe et peau côte à côte
                b = CreatureBlueprint.Pure("poney");
                foreach (var s in new[] { Slots.Cou, Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Oreilles, Slots.Queue, Slots.Avant, Slots.PiedAvant }) Put(s, "loup_" + s);
                b.Skin = "naturelle";
                break;
            case "centaure":   // corps de poney relevé devant, bras de chimpanzé, pattes avant de poney au milieu
                b = CreatureBlueprint.Pure("poney");
                b.Spine = new[] { 0f, 6f, 28f, 26f };
                Put(Slots.Avant, "chimpanze_avant", false); Put(Slots.PiedAvant, "chimpanze_pied_avant");
                Put(Slots.Milieu, "poney_avant"); Put(Slots.PiedMilieu, "poney_pied_avant");
                break;
            case "image07":   // la chimère de l'image de référence 07
                b = CreatureBlueprint.Pure("dromadaire");
                foreach (var s in new[] { Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Queue }) Put(s, "crocodile_" + s);
                Put(Slots.Cou, "poney_cou"); Put(Slots.Oreilles, "chimpanze_oreilles");
                foreach (var s in new[] { Slots.Avant, Slots.Arriere, Slots.PiedAvant, Slots.PiedArriere }) Put(s, "poney_" + s);
                b.Skin = "cuir"; b.Hue = 0.11f; b.Saturation = 0.24f; b.Value = 0.42f;
                break;
            // « hasard7 », ou « mix-corps-tête-avant-arrière-queue[-milieu] » : mélange direct d'espèces.
            case var h when h.StartsWith("hasard") && int.TryParse(h[6..], out int graine): return Hasard(graine);
            case var x when x.StartsWith("extreme") && int.TryParse(x[7..], out int numero): return Extreme(numero);
            case var m when m.StartsWith("mix-"):
                var e = m.Split('-');
                b = CreatureBlueprint.Pure(e[1]);
                foreach (var s in new[] { Slots.Cou, Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Oreilles }) { b.Parts.Remove(s); if (PartRegistry.Get($"{e[2]}_{s}") != null) Put(s, $"{e[2]}_{s}"); }
                foreach (var (s, k) in new[] { (Slots.Avant, 3), (Slots.PiedAvant, 3), (Slots.Arriere, 4), (Slots.PiedArriere, 4), (Slots.Queue, 5) })
                { b.Parts.Remove(s); if (PartRegistry.Get($"{e[k]}_{s}") != null) Put(s, $"{e[k]}_{s}"); }
                if (e.Length > 6) { Put(Slots.Milieu, e[6] + "_arriere"); Put(Slots.PiedMilieu, e[6] + "_pied_arriere"); }
                break;
            default: b = CreatureBlueprint.Pure(nom); break;
        }
        b.Name = nom;
        return b;
    }

    /// <summary>Chimère tirée au sort, toujours la même pour une graine donnée : pièces, tailles, colonne et angles.</summary>
    public static CreatureBlueprint Hasard(int graine)
    {
        var r = new Random(graine);
        float Entre(float a, float b) => a + (float)r.NextDouble() * (b - a);
        string[] especes = { "poney", "crocodile", "dromadaire", "chimpanze" };
        var b = CreatureBlueprint.Pure("poney");
        b.Parts.Clear();
        foreach (var slot in Slots.All)
        {
            if (slot is Slots.Milieu or Slots.PiedMilieu) continue;   // ne tire rien : les graines gardent leur bête
            var id = $"{especes[r.Next(4)]}_{slot}";
            var def = PartRegistry.Get(id);
            if (def == null) continue;
            b.Parts[slot] = new PartEntry { Id = id, Scale = Mathf.Clamp(Entre(0.8f, 1.3f), def.MinScale, def.MaxScale) };
        }
        // Quelques détails de plus, n'importe où.
        var libres = new List<PartDef>();
        foreach (var d in PartRegistry.All) if (d.Type is (PartType.Yeux or PartType.Oreilles or PartType.Accessoire) && (string.IsNullOrEmpty(d.Animal) || Array.IndexOf(especes, d.Animal) >= 0)) libres.Add(d);
        string[] hotes = { Slots.Tete, Slots.Cou, Slots.Corps, Slots.Dos, Slots.Queue, Slots.Avant, Slots.PiedArriere };
        for (int i = r.Next(6); i > 0; i--)
        {
            var d = libres[r.Next(libres.Count)];
            b.Parts[b.FreeKey(Slots.Natural(d.Type))] = new PartEntry
            {
                Id = d.Id, Scale = Mathf.Clamp(Entre(0.7f, 1.6f), d.MinScale, d.MaxScale), Host = hotes[r.Next(hotes.Length)],
                Pos = new Vector3(r.Next(3) == 0 ? 0 : Entre(0.05f, 0.3f), Entre(-0.3f, 0.4f), Entre(-0.5f, 0.6f)),
            };
        }
        bool debout = r.Next(3) == 0;
        for (int i = 0; i < b.Spine.Length; i++) b.Spine[i] = debout ? Entre(14, 26) : Entre(-8, 8);
        if (debout) b.Parts[Slots.Avant].Grounded = false;
        foreach (var slot in new[] { Slots.Cou, Slots.Tete, Slots.Bouche, Slots.Queue, Slots.Avant, Slots.Arriere })
            if (b.Parts.TryGetValue(slot, out var e)) e.Rot = new Vector3(Entre(-15, 15), 0, 0);
        b.Name = $"hasard {graine}{(debout ? " debout" : "")}";
        return b;
    }

    /// <summary>
    /// Bête délirante, toujours la même pour une graine donnée : chaque pièce vient d'une espèce tirée au sort, à une taille prise
    /// dans toute la plage que la molette permet. Bras portés, une seule paire de pattes, nageoires et tentacules compris.
    /// </summary>
    public static CreatureBlueprint Extreme(int graine)
    {
        var r = new Random(graine * 7919);
        var b = CreatureBlueprint.Pure("poney"); b.Parts.Clear(); b.Skin = "naturelle";
        // Autant de chances de rétrécir que de grossir, à rapport égal.
        float Taille(PartDef d) => d.MinScale * Mathf.Pow(d.MaxScale / d.MinScale, (float)r.NextDouble());
        PartDef Tire(string slot, Func<PartDef, bool> veut = null)
        {
            var l = PartRegistry.All.Where(d => d.Model != null && !string.IsNullOrEmpty(d.Animal) && Slots.Natural(d.Type) == slot && d.Category != "corne" && d.Siege == Vector3.Zero && (veut == null || veut(d))).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
            return l.Count == 0 ? null : l[r.Next(l.Count)];
        }
        void Met(string slot, PartDef d) { if (d != null) b.Parts[slot] = new PartEntry { Id = d.Id, Scale = Taille(d), Grounded = !d.Atrophie }; }
        foreach (var slot in Slots.All) if (slot != Slots.Accessoires && !Slots.IsFoot(slot)) Met(slot, Tire(slot));
        // Une bête sur six n'a qu'une paire de membres ; une sur six porte ses membres avant au lieu de marcher dessus.
        int cas = r.Next(6), seule = r.Next(3);
        if (cas == 0) b.Parts.Remove(seule == 0 ? Slots.Arriere : Slots.Avant);
        if (cas == 1) b.Parts[Slots.Avant].Grounded = false;
        if (!b.IsGrounded(Slots.Avant) && !b.IsGrounded(Slots.Arriere))   // il lui faut de quoi marcher
        { var s = b.Parts.ContainsKey(Slots.Arriere) ? Slots.Arriere : Slots.Avant; Met(s, Tire(s, d => !d.Nageoire && !d.Atrophie)); b.Parts[s].Grounded = true; }
        // Le pied de la patte une fois sur deux, sinon celui d'un autre.
        foreach (var s in new[] { Slots.Avant, Slots.Arriere })
        {
            if (b.Def(s) is not { Nageoire: false, Tentacule: false } patte) continue;
            Met(Slots.FootOf(s), r.Next(2) == 0 && CreatureBlueprint.NaturalFoot(patte) is { } sien ? sien : Tire(Slots.FootOf(s)));
        }
        // Une sur six, si le corps s'y prête, a une troisième paire au milieu.
        if (r.Next(6) == 0 && PartRegistry.OuvreMilieu(b.Def(Slots.Corps)))
        {
            Met(Slots.Milieu, Tire(r.Next(2) == 0 ? Slots.Avant : Slots.Arriere, d => d.Accepts(Slots.Milieu) && !d.Atrophie));
            if (b.Def(Slots.Milieu) is { Nageoire: false, Tentacule: false } patte) Met(Slots.PiedMilieu, CreatureBlueprint.NaturalFoot(patte));
        }
        b.Name = $"extreme{graine}";
        return b;
    }

    /// <summary>Une bête en une ligne : l'espèce et la taille de ses pièces principales.</summary>
    public static string Decrit(CreatureBlueprint b) => string.Join(", ", new[] { Slots.Corps, Slots.Cou, Slots.Tete, Slots.Bouche, Slots.Avant, Slots.PiedAvant, Slots.Milieu, Slots.Arriere, Slots.PiedArriere, Slots.Queue }
        .Where(s => s != Slots.Milieu || b.Parts.ContainsKey(s)).Select(s => b.Def(s) is { } d ? $"{s} {d.Animal} {b.ScaleOf(s) * 100:0} %{(Slots.IsLeg(s) && !b.IsGrounded(s) ? " porté" : "")}" : $"sans {s}"));

    public static bool Existe(string nom) => Array.IndexOf(Noms, nom) >= 0;
}
