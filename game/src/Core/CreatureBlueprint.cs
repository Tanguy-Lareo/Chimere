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
    /// <summary>Orientation ajoutée par le joueur : tangage, lacet, roulis en degrés (anneaux du builder).</summary>
    public Vector3 Rot;
    /// <summary>Pour un détail (yeux, oreilles, cornes, accessoires) : pièce qui le porte ; vide = emplacement prévu par la tête.</summary>
    public string Host = "";
    /// <summary>Point de pose dans le repère de la pièce hôte (corps droit, côté gauche).</summary>
    public Vector3 Pos;

    public Quaternion Quat => Basis.FromEuler(Rot * (Mathf.Pi / 180f)).GetRotationQuaternion();

    public PartEntry Clone() => (PartEntry)MemberwiseClone();
}

/// <summary>Sauvegarde d'une créature : identifiants, ancres, échelles (spec §4.1).</summary>
public class CreatureBlueprint
{
    public const string Dir = "user://creatures";

    public string Name = "Chimère";
    public float Hue = 0.09f, Saturation = 0.22f, Value = 0.36f;
    public string Skin = "cuir";
    /// <summary>Slot d'ancre → pièce. Les détails posés en plusieurs exemplaires ont une clé numérotée (« oreilles#2 »).</summary>
    public Dictionary<string, PartEntry> Parts = new();

    public const int SpineJoints = 4;
    public const float SpineLimit = 32f;
    /// <summary>Angle de chaque vertèbre, du bassin aux épaules, en degrés ; positif = l'avant se redresse.</summary>
    public float[] Spine = new float[SpineJoints];

    /// <summary>Peinture posée par-dessus la peau, dans l'atelier.</summary>
    public Peinture Peinture = new();

    public Color Tint => Color.FromHsv(Hue, Saturation, Value);

    public CreatureBlueprint Clone() => new()
    {
        Name = Name, Hue = Hue, Saturation = Saturation, Value = Value, Skin = Skin,
        Spine = (float[])Spine.Clone(), Peinture = Peinture.Clone(),
        Parts = Parts.ToDictionary(kv => kv.Key, kv => kv.Value.Clone()),
    };

    public PartDef Def(string slot) => Parts.TryGetValue(slot, out var e) ? PartRegistry.Get(e.Id) : null;

    public Quaternion RotOf(string slot) => Parts.TryGetValue(slot, out var e) ? e.Quat : Quaternion.Identity;

    /// <summary>Clés de toutes les pièces, dans l'ordre des slots ; les détails multiples suivent le premier.</summary>
    public IEnumerable<string> Keys() => Slots.All.SelectMany(s => Slots.IsDetail(s) ? DetailKeys(s) : Parts.ContainsKey(s) ? new[] { s } : System.Array.Empty<string>());

    static int Rank(string key) { int i = key.IndexOf('#'); return i < 0 ? 1 : int.TryParse(key[(i + 1)..], out int n) ? n : int.MaxValue; }

    /// <summary>Détails posés d'une catégorie (yeux, oreilles / cornes, accessoires).</summary>
    public IEnumerable<string> DetailKeys(string slot) => Parts.Keys.Where(k => Slots.Base(k) == slot).OrderBy(Rank).ToList();

    public int DetailCount => Parts.Keys.Count(Slots.IsDetail);

    /// <summary>Première clé libre d'une catégorie de détails.</summary>
    public string FreeKey(string slot)
    {
        if (!Parts.ContainsKey(slot)) return slot;
        for (int i = 2; ; i++) if (!Parts.ContainsKey($"{slot}#{i}")) return $"{slot}#{i}";
    }

    /// <summary>Pièce qui porte un détail posé librement, ou null s'il suit l'ancre de la tête (ou n'a plus de support).</summary>
    public string HostOf(string key)
    {
        if (!Slots.IsDetail(key) || !Parts.TryGetValue(key, out var e) || e.Host == "" || Slots.IsDetail(e.Host)) return null;
        return Def(e.Host)?.Model != null && IsMounted(e.Host) ? e.Host : null;
    }

    /// <summary>Vrai pour un détail posé sur l'axe du corps : un seul exemplaire au milieu, pas de paire.</summary>
    public bool IsSingle(string key) => HostOf(key) is { } h && !Slots.IsLeg(h) && !Slots.IsFoot(h) && Mathf.Abs(Parts[key].Pos.X) < 0.014f;

    /// <summary>Vrai si le détail se loge à l'emplacement prévu par la tête : le premier de chaque sorte.</summary>
    public bool OnAnchor(string key) => key is Slots.Yeux or Slots.Oreilles && HostOf(key) == null && Def(key) != null && Def(Slots.Tete) != null;

    /// <summary>Faux pour une pièce présente dans la fiche mais sans support (bouche sans tête, main sans bras).</summary>
    public bool IsMounted(string key) => key switch
    {
        _ when Slots.IsDetail(key) => HostOf(key) != null || OnAnchor(key),
        Slots.Bouche => Def(Slots.Tete) != null,
        Slots.Milieu => PartRegistry.OuvreMilieu(Def(Slots.Corps)),
        Slots.PiedAvant or Slots.PiedMilieu or Slots.PiedArriere => Def(Slots.LegOf(key)) is { Nageoire: false } && IsMounted(Slots.LegOf(key)),
        _ => true,
    };

    public float ScaleOf(string slot) => Parts.TryGetValue(slot, out var e) ? e.Scale : 1f;

    /// <summary>Slots obligatoires manquants (spec §4.2).</summary>
    public List<string> Missing()
    {
        var m = Slots.Required.Where(s => Def(s) == null).ToList();
        if (!Slots.Membres.Any(IsGrounded) && !Nageuse && !Suspendue) m.Add(Slots.Appui);
        return m;
    }

    /// <summary>Vrai si ce slot de membre porte un membre posé au sol.</summary>
    public bool IsGrounded(string legSlot) => Parts.TryGetValue(legSlot, out var e) && e.Grounded && PartRegistry.Get(e.Id) is { Model: not null, Nageoire: false } && IsMounted(legSlot);

    /// <summary>Bête sans appui au sol mais qui a des nageoires : elle vit dans l'eau.</summary>
    public bool Nageuse => Def(Slots.Avant)?.Nageoire == true || Def(Slots.Arriere)?.Nageoire == true;

    /// <summary>Aucune patte au sol, mais une voile qui la tient en l'air.</summary>
    public bool Suspendue => Def(Slots.Dos)?.Category == "voile" && !Slots.Membres.Any(IsGrounded);

    public bool IsPlayable => Missing().Count == 0;

    /// <summary>Animal pur : les dix pièces d'un même animal.</summary>
    public static CreatureBlueprint Pure(string animal)
    {
        // Un animal pur porte sa propre peau et sa teinte naturelle.
        var bp = new CreatureBlueprint { Name = animal, Skin = Chimere.Creatures.CreatureAssembler.SkinOfAnimal(animal) };
        (bp.Hue, bp.Saturation, bp.Value) = Chimere.Creatures.CreatureAssembler.SkinTint(bp.Skin);
        foreach (var slot in Slots.All)
        {
            if (slot == Slots.Accessoires) continue;
            var def = PartRegistry.All.FirstOrDefault(d => d.Animal == animal && (Slots.Natural(d.Type) == slot || d.AuMilieu && slot == (Slots.IsFoot(Slots.Natural(d.Type)) ? Slots.PiedMilieu : Slots.Milieu)) && d.Category != "corne" && d.Siege == Vector3.Zero);
            if (def != null) bp.Parts[slot] = new PartEntry { Id = def.Id, Scale = 1f, Grounded = !def.Atrophie };
        }
        // Ses cornes ou ses bois s'ajoutent à ses oreilles (« oreilles#2 »), ses yeux de plus à ses yeux, à leur place sur sa tête.
        foreach (var c in PartRegistry.All.Where(d => d.Animal == animal && (d.Category == "corne" || d.Siege != Vector3.Zero)))
            bp.Parts[bp.FreeKey(Slots.Natural(c.Type))] = new PartEntry { Id = c.Id, Scale = 1f, Host = Slots.Tete, Pos = c.Siege };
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
            if (slot == Slots.Accessoires) continue;
            var options = PartRegistry.ForSlot(slot).Where(d => Slots.Natural(d.Type) == slot && d.Category != "corne").ToList();
            if (options.Count == 0) continue;
            var def = options[(int)(rng.Randi() % (uint)options.Count)];
            bp.Parts[slot] = new PartEntry { Id = def.Id, Scale = Mathf.Snapped(rng.RandfRange(Mathf.Max(def.MinScale, 0.85f), Mathf.Min(def.MaxScale, 1.2f)), 0.05f) };
        }
        // Teintes ternes : terres, ocres, verts de vase, ardoises.
        bp.Hue = rng.Randf() < 0.75f ? rng.RandfRange(0.03f, 0.22f) : rng.RandfRange(0.5f, 0.62f);
        bp.Saturation = rng.RandfRange(0.08f, 0.26f); bp.Value = rng.RandfRange(0.24f, 0.42f);
        bp.Skin = "naturelle";   // chaque pièce porte ses couleurs ; la teinte ne touche que les ornements
        return bp;
    }

    public string ToJson()
    {
        var parts = new Godot.Collections.Array();
        foreach (var slot in Keys())
            if (Parts.TryGetValue(slot, out var e))
            {
                var item = new Godot.Collections.Dictionary { ["anchor"] = slot, ["id"] = e.Id, ["scale"] = e.Scale };
                if (Slots.IsLeg(slot)) item["grounded"] = e.Grounded;
                if (e.Rot != Vector3.Zero) item["rot"] = Vec(e.Rot);
                if (e.Host != "") { item["on"] = e.Host; item["at"] = Vec(e.Pos); }
                parts.Add(item);
            }
        var d = new Godot.Collections.Dictionary
        {
            ["version"] = 3, ["name"] = Name, ["hue"] = Hue, ["saturation"] = Saturation, ["value"] = Value,
            ["skin"] = Skin, ["spine"] = new Godot.Collections.Array(Spine.Select(a => Variant.From(a))), ["parts"] = parts,
        };
        if (!Peinture.Vide) d["peinture"] = Peinture.Ecrit();   // absente des sauvegardes plus anciennes
        return Json.Stringify(d, "  ");
    }

    static Godot.Collections.Array Vec(Vector3 v) => new() { Mathf.Snapped(v.X, 0.0001f), Mathf.Snapped(v.Y, 0.0001f), Mathf.Snapped(v.Z, 0.0001f) };

    static Vector3 Vec(Godot.Collections.Dictionary d, string key)
    {
        if (!d.TryGetValue(key, out var v) || v.VariantType != Variant.Type.Array) return Vector3.Zero;
        var a = v.AsGodotArray();
        return a.Count == 3 ? new Vector3(a[0].AsSingle(), a[1].AsSingle(), a[2].AsSingle()) : Vector3.Zero;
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
        if (d.TryGetValue("spine", out var sp) && sp.VariantType == Variant.Type.Array)
        {
            var a = sp.AsGodotArray();
            for (int i = 0; i < SpineJoints && i < a.Count; i++) bp.Spine[i] = Mathf.Clamp(a[i].AsSingle(), -SpineLimit, SpineLimit);
        }
        if (d.TryGetValue("peinture", out var pt)) bp.Peinture = Peinture.Lit(pt);
        if (d.TryGetValue("parts", out var p))
            foreach (var item in p.AsGodotArray())
            {
                var e = item.AsGodotDictionary();
                var slot = e["anchor"].AsString();
                var id = e["id"].AsString();
                var def = PartRegistry.Get(id);
                if (def == null) { GD.PushWarning($"Pièce inconnue ignorée : {id}"); continue; }
                if (System.Array.IndexOf(Slots.All, Slots.Base(slot)) < 0 || slot.Contains('#') && !Slots.IsDetail(slot)) continue;
                if (Slots.IsDetail(slot) && bp.DetailCount >= Slots.MaxDetails) continue;
                float sc = e.TryGetValue("scale", out var scv) ? scv.AsSingle() : 1f;
                bp.Parts[slot] = new PartEntry
                {
                    Id = id, Scale = Mathf.Clamp(sc, def.MinScale, def.MaxScale),
                    Grounded = !e.TryGetValue("grounded", out var gr) || gr.AsBool(),
                    Rot = Vec(e, "rot"), Pos = Vec(e, "at"), Host = e.TryGetValue("on", out var on) ? on.AsString() : "",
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
    /// <summary>Planète choisie dans le générateur ; nulle : l'île de test.</summary>
    public static World.ParamPlanete Planete;
    public static CreatureBlueprint Current;
    /// <summary>Partie en cours ; nulle : exploration libre et atelier sans limite.</summary>
    public static Lignee Lignee;
    /// <summary>Ce que la cellule vient de léguer, en attendant que sa lignée choisisse un monde.</summary>
    public static Cellule.Heritage Heritage;
    /// <summary>Où l'automate de partie range ses lignées et ses carnets, pour ne jamais toucher à ceux du joueur.</summary>
    public static string DossierEssai;
}
