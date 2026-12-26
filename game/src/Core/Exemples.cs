using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.Core;

/// <summary>Créatures types qui servent aux bancs d'essai : animaux purs, bipèdes, colonnes pliées, yeux déplacés.</summary>
public static class Exemples
{
    public static readonly string[] Noms =
    {
        "poney", "crocodile", "dromadaire", "chimpanze", "crocodile_dresse", "poney_dresse", "singe_dresse",
        "dos_voute", "gueule_basse", "cyclope", "pattes_ecartees",
    };

    public static CreatureBlueprint Get(string nom)
    {
        CreatureBlueprint b;
        void Put(string slot, string id, bool grounded = true) => b.Parts[slot] = new PartEntry { Id = id, Grounded = grounded };
        void Turn(string slot, float x, float y = 0, float z = 0) { if (b.Parts.TryGetValue(slot, out var e)) e.Rot = new Vector3(x, y, z); }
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
            case "image07":   // la chimère de l'image de référence 07
                b = CreatureBlueprint.Pure("dromadaire");
                foreach (var s in new[] { Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Queue }) Put(s, "crocodile_" + s);
                Put(Slots.Cou, "poney_cou"); Put(Slots.Oreilles, "chimpanze_oreilles");
                foreach (var s in new[] { Slots.Avant, Slots.Arriere, Slots.PiedAvant, Slots.PiedArriere }) Put(s, "poney_" + s);
                b.Skin = "cuir"; b.Hue = 0.11f; b.Saturation = 0.24f; b.Value = 0.42f;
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
            var id = $"{especes[r.Next(4)]}_{slot}";
            var def = PartRegistry.Get(id);
            if (def == null) continue;
            b.Parts[slot] = new PartEntry { Id = id, Scale = Mathf.Clamp(Entre(0.8f, 1.3f), def.MinScale, def.MaxScale) };
        }
        bool debout = r.Next(3) == 0;
        for (int i = 0; i < b.Spine.Length; i++) b.Spine[i] = debout ? Entre(14, 26) : Entre(-8, 8);
        if (debout) b.Parts[Slots.Avant].Grounded = false;
        foreach (var slot in new[] { Slots.Cou, Slots.Tete, Slots.Bouche, Slots.Queue, Slots.Avant, Slots.Arriere })
            if (b.Parts.TryGetValue(slot, out var e)) e.Rot = new Vector3(Entre(-15, 15), 0, 0);
        b.Name = $"hasard {graine}{(debout ? " debout" : "")}";
        return b;
    }

    public static bool Existe(string nom) => Array.IndexOf(Noms, nom) >= 0;
}
