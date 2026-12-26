using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

public class PartEntry
{
    public string Id = "";
    public float Scale = 1f;
    /// <summary>Pour un membre : posé au sol (il marche avec) ou porté en l'air.</summary>
    public bool Grounded = true;
}

/// <summary>Sauvegarde d'une créature : identifiants, ancres, échelles (spec §4.1).</summary>
public class CreatureBlueprint
{
    public const string Dir = "user://creatures";

    public string Name = "Chimère";
    public float Hue = 0.09f, Saturation = 0.22f, Value = 0.36f;
    public string Skin = "cuir";
    /// <summary>Slot d'ancre → pièce.</summary>
    public Dictionary<string, PartEntry> Parts = new();

    public Color Tint => Color.FromHsv(Hue, Saturation, Value);

    public CreatureBlueprint Clone() => new()
    {
        Name = Name, Hue = Hue, Saturation = Saturation, Value = Value, Skin = Skin,
        Parts = Parts.ToDictionary(kv => kv.Key, kv => new PartEntry { Id = kv.Value.Id, Scale = kv.Value.Scale, Grounded = kv.Value.Grounded }),
    };

    public PartDef Def(string slot) => Parts.TryGetValue(slot, out var e) ? PartRegistry.Get(e.Id) : null;

    public float ScaleOf(string slot) => Parts.TryGetValue(slot, out var e) ? e.Scale : 1f;

    /// <summary>Slots obligatoires manquants (spec §4.2).</summary>
    public List<string> Missing()
    {
        var m = Slots.Required.Where(s => Def(s) == null).ToList();
        if (!IsGrounded(Slots.Avant) && !IsGrounded(Slots.Arriere)) m.Add(Slots.Appui);
        return m;
    }

    /// <summary>Vrai si ce slot de membre porte un membre posé au sol.</summary>
    public bool IsGrounded(string legSlot) => Parts.TryGetValue(legSlot, out var e) && e.Grounded && PartRegistry.Get(e.Id)?.Model != null;

    public bool IsPlayable => Missing().Count == 0;

    /// <summary>Animal pur : les dix pièces d'un même animal.</summary>
    public static CreatureBlueprint Pure(string animal)
    {
        // Un animal pur porte sa propre peau et sa teinte naturelle.
        var bp = new CreatureBlueprint { Name = animal, Skin = Chimere.Creatures.CreatureAssembler.NormalizeSkin(animal) };
        (bp.Hue, bp.Saturation, bp.Value) = Chimere.Creatures.CreatureAssembler.SkinTint(animal);
        foreach (var slot in Slots.All)
        {
            var def = PartRegistry.All.FirstOrDefault(d => d.Animal == animal && Slots.Natural(d.Type) == slot);
            if (def != null) bp.Parts[slot] = new PartEntry { Id = def.Id, Scale = 1f };
        }
        return bp;
    }

    /// <summary>Extrémité d'origine d'un membre (le sabot du poney pour une jambe de poney).</summary>
    public static PartDef NaturalFoot(PartDef leg) => leg == null ? null : PartRegistry.All.FirstOrDefault(d =>
        d.Animal == leg.Animal && d.Type == (leg.Type == PartType.MembreAvant ? PartType.PiedAvant : PartType.PiedArriere));

    public static CreatureBlueprint Random(RandomNumberGenerator rng)
    {
        var bp = new CreatureBlueprint { Name = "Chimère" };
        foreach (var slot in Slots.All)
        {
            var options = PartRegistry.ForSlot(slot).Where(d => Slots.Natural(d.Type) == slot).ToList();
            if (options.Count == 0) continue;
            var def = options[(int)(rng.Randi() % (uint)options.Count)];
            bp.Parts[slot] = new PartEntry { Id = def.Id, Scale = Mathf.Snapped(rng.RandfRange(Mathf.Max(def.MinScale, 0.85f), Mathf.Min(def.MaxScale, 1.2f)), 0.05f) };
        }
        // Teintes ternes : terres, ocres, verts de vase, ardoises.
        bp.Hue = rng.Randf() < 0.75f ? rng.RandfRange(0.03f, 0.22f) : rng.RandfRange(0.5f, 0.62f);
        bp.Saturation = rng.RandfRange(0.08f, 0.26f); bp.Value = rng.RandfRange(0.24f, 0.42f);
        var skins = new[] { "cuir", "cheval", "dromadaire", "chimpanze", "crocodile" };
        bp.Skin = skins[rng.Randi() % skins.Length];
        return bp;
    }

    public string ToJson()
    {
        var parts = new Godot.Collections.Array();
        foreach (var slot in Slots.All)
            if (Parts.TryGetValue(slot, out var e))
                {
                var item = new Godot.Collections.Dictionary { ["anchor"] = slot, ["id"] = e.Id, ["scale"] = e.Scale };
                if (Slots.IsLeg(slot)) item["grounded"] = e.Grounded;
                parts.Add(item);
            }
        var d = new Godot.Collections.Dictionary
        {
            ["version"] = 2, ["name"] = Name, ["hue"] = Hue, ["saturation"] = Saturation, ["value"] = Value,
            ["skin"] = Skin, ["parts"] = parts,
        };
        return Json.Stringify(d, "  ");
    }

    public static CreatureBlueprint FromJson(string json)
    {
        var parsed = Json.ParseString(json);
        if (parsed.VariantType != Variant.Type.Dictionary) return null;
        var d = parsed.AsGodotDictionary();
        var bp = new CreatureBlueprint
        {
            Name = d.TryGetValue("name", out var n) ? n.AsString() : "Chimère",
            Hue = d.TryGetValue("hue", out var h) ? h.AsSingle() : 0.09f,
            Saturation = d.TryGetValue("saturation", out var s) ? s.AsSingle() : 0.22f,
            Value = d.TryGetValue("value", out var v) ? v.AsSingle() : 0.36f,
            Skin = d.TryGetValue("skin", out var sk) ? sk.AsString() : "cuir",
        };
        if (d.TryGetValue("parts", out var p))
            foreach (var item in p.AsGodotArray())
            {
                var e = item.AsGodotDictionary();
                var slot = e["anchor"].AsString();
                var id = e["id"].AsString();
                var def = PartRegistry.Get(id);
                if (def == null) { GD.PushWarning($"Pièce inconnue ignorée : {id}"); continue; }
                float sc = e.TryGetValue("scale", out var scv) ? scv.AsSingle() : 1f;
                bp.Parts[slot] = new PartEntry
                {
                    Id = id, Scale = Mathf.Clamp(sc, def.MinScale, def.MaxScale),
                    Grounded = !e.TryGetValue("grounded", out var gr) || gr.AsBool(),
                };
            }
        // Anciennes sauvegardes : le pied faisait partie du membre.
        int version = d.TryGetValue("version", out var ver) ? ver.AsInt32() : 1;
        if (version < 2)
            foreach (var leg in new[] { Slots.Avant, Slots.Arriere })
                if (NaturalFoot(bp.Def(leg)) is { } foot && !bp.Parts.ContainsKey(Slots.FootOf(leg)))
                    bp.Parts[Slots.FootOf(leg)] = new PartEntry { Id = foot.Id, Scale = 1f };
        return bp;
    }

    public static string PathFor(string name)
    {
        var safe = new string(name.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_').ToArray());
        if (safe.Length == 0) safe = "chimere";
        return $"{Dir}/{safe}.json";
    }

    public Error Save()
    {
        DirAccess.MakeDirRecursiveAbsolute(Dir);
        using var f = FileAccess.Open(PathFor(Name), FileAccess.ModeFlags.Write);
        if (f == null) return FileAccess.GetOpenError();
        f.StoreString(ToJson());
        return Error.Ok;
    }

    public static CreatureBlueprint Load(string path)
    {
        if (!FileAccess.FileExists(path)) return null;
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return f == null ? null : FromJson(f.GetAsText());
    }

    public static List<string> ListSaved()
    {
        var res = new List<string>();
        using var dir = DirAccess.Open(Dir);
        if (dir == null) return res;
        foreach (var file in dir.GetFiles())
            if (file.EndsWith(".json")) res.Add($"{Dir}/{file}");
        res.Sort();
        return res;
    }
}

/// <summary>Créature en cours, partagée entre le builder et le monde.</summary>
public static class Session
{
    public static CreatureBlueprint Current;
}
