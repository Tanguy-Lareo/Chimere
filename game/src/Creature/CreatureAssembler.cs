using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Construit une créature à partir d'un blueprint (spec §3 et §4).</summary>
public static class CreatureAssembler
{
    static Shader _skinShader;
    static StandardMaterial3D _hardMaterial;
    // L'ordre suit les numéros de motif du shader de peau.
    static readonly string[] Patterns = { "cuir", "crocodile", "chimpanze", "cheval", "dromadaire" };
    static readonly string[] SkinOrder = { "cheval", "dromadaire", "chimpanze", "crocodile", "cuir" };
    public static IReadOnlyList<string> SkinNames => SkinOrder;

    public static string SkinLabel(string skin) => NormalizeSkin(skin) switch
    {
        "cuir" => "Cuir", "crocodile" => "Crocodile", "chimpanze" => "Chimpanzé", "cheval" => "Cheval",
        "dromadaire" => "Dromadaire", _ => skin,
    };

    /// <summary>Accepte les anciens noms de motif et les noms d'animaux.</summary>
    public static string NormalizeSkin(string skin) => skin switch
    {
        "ecailles" => "crocodile", "pelage" => "chimpanze", "poney" => "cheval",
        "cheval" or "dromadaire" or "chimpanze" or "crocodile" => skin,
        _ => "cuir",
    };

    /// <summary>Teinte naturelle d'une peau (teinte, saturation, valeur).</summary>
    public static (float h, float s, float v) SkinTint(string skin) => NormalizeSkin(skin) switch
    {
        "cheval" => (0.065f, 0.42f, 0.30f),        // bai sombre
        "dromadaire" => (0.095f, 0.30f, 0.50f),    // sable terne
        "chimpanze" => (0.06f, 0.20f, 0.21f),      // brun-noir
        "crocodile" => (0.21f, 0.24f, 0.25f),      // vert de vase
        _ => (0.09f, 0.22f, 0.36f),
    };

    /// <param name="animated">false : créature figée en posture de repos (vignettes, tests).</param>
    public static Creature Build(CreatureBlueprint bp, bool animated = true)
    {
        var c = new Creature { Name = "Creature", Blueprint = bp, Stats = CreatureStats.Compute(bp) };
        c.SkinMaterial = MakeSkin(bp);
        c.BodyPivot = new Node3D { Name = "BodyPivot" };
        c.AddChild(c.BodyPivot);

        var bodyDef = bp.Def(Slots.Corps);
        if (bodyDef?.Model != null)
        {
            var body = Instantiate(bodyDef, bp.ScaleOf(Slots.Corps), c);
            body.Name = "corps";
            c.BodyPivot.AddChild(body);
            c.Parts[Slots.Corps] = body;
            AttachChildren(c, bp, body);
        }
        c.Anchors.Insert(0, new AnchorInfo { Slot = Slots.Corps, Node = c.BodyPivot, Occupied = bodyDef != null });

        SeamFuser.Fuse(c, c.SeamPairs);

        c.Walker = new ProceduralWalker { Name = "Walker", Animated = animated };
        c.AddChild(c.Walker);
        c.Walker.Setup(c);
        Measure(c);
        return c;
    }

    static void AttachChildren(Creature c, CreatureBlueprint bp, Node3D parent)
    {
        // Les ancres directes de cette pièce (pas celles de pièces filles déjà posées).
        foreach (var anchor in OwnAnchors(parent))
        {
            string name = anchor.Name;
            string slot = name.Substring("Anchor_".Length);
            bool paired = slot.EndsWith("_L");
            if (paired) slot = slot[..^2];
            var info = new AnchorInfo { Slot = slot, Node = anchor };
            c.Anchors.Add(info);

            Node3D mirror = null;
            if (paired)
            {
                // Côté droit : miroir de l'ancre sur le plan X = 0 de la pièce parente.
                mirror = new Node3D { Name = $"Anchor_{slot}_R" };
                anchor.GetParent().AddChild(mirror);
                mirror.Transform = new Transform3D(Basis.FromScale(new Vector3(-1, 1, 1)), Vector3.Zero) * anchor.Transform;
                info.MirrorNode = mirror;
            }

            var def = bp.Def(slot);
            // Tête sans cou : elle se pose directement sur l'ancre du cou.
            if (slot == Slots.Cou && def == null && bp.Def(Slots.Tete) is { } headDef && headDef.Accepts(Slots.Cou))
            {
                info.Slot = Slots.Cou;
                var head = Place(c, headDef, bp.ScaleOf(Slots.Tete), anchor, Slots.Tete);
                c.Head = head;
                AddJoint(c, head, Slots.Tete);
                AttachChildren(c, bp, head);
                // L'ancre du cou reste proposée (libre) ; la tête est signalée occupée via son propre slot.
                c.Anchors.Add(new AnchorInfo { Slot = Slots.Tete, Node = anchor, Occupied = true });
                continue;
            }
            if (def == null || !def.Accepts(slot)) continue;
            info.Occupied = true;
            if (def.Model == null) continue;   // pièce vide

            float scale = bp.ScaleOf(slot);
            var inst = Place(c, def, scale, anchor, slot);
            if (slot == Slots.Cou) c.Neck = inst;
            if (slot == Slots.Tete) c.Head = inst;
            if (slot == Slots.Bouche) c.Jaw = inst.FindChild("Jaw", true, false) as Node3D;
            if (slot == Slots.Queue)
            {
                Node3D seg = inst.FindChild("Seg1", true, false) as Node3D;
                int i = 1;
                while (seg != null) { c.TailSegments.Add(seg); i++; seg = seg.FindChild($"Seg{i}", false, false) as Node3D; }
            }
            Node3D instR = mirror != null ? Place(c, def, scale, mirror, slot + "_R") : null;
            // Les extrémités (pieds, mains) se greffent avant de déclarer les raccords.
            if (Slots.IsLeg(slot)) AttachFeet(c, bp, slot, inst, instR);
            AddJoint(c, inst, slot);
            if (instR != null) AddJoint(c, instR, slot);
            AttachChildren(c, bp, inst);
        }
    }

    /// <summary>Déclare le raccord d'une pièce avec son parent (et ses genoux) pour le fondu du shader.</summary>
    static void AddJoint(Creature c, Node3D inst, string slot)
    {
        if (slot is Slots.Bouche or Slots.Yeux or Slots.Oreilles) return;
        // Pièce parente : le premier ancêtre qui est une pièce.
        Node3D parentPiece = null;
        for (Node n = inst.GetParent(); n != null && parentPiece == null; n = n.GetParent())
            if (n.HasMeta("part_id")) parentPiece = n as Node3D;
        float ws = Mathf.Abs(PartValidator.RelativeTransform(inst, c).Basis.Scale.Y);
        // La bosse se pose sur le dos par une ligne nette : la fondre crée un surplomb.
        if (slot == Slots.Dos) return;
        float Thickness(Node3D n)
        {
            var m = n as MeshInstance3D ?? n.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().FirstOrDefault();
            if (m?.Mesh == null) return 0.2f;
            var b = m.GetAabb();
            return Slots.IsLeg(slot) ? Mathf.Max(b.Size.X, b.Size.Z * 0.8f) : Mathf.Max(b.Size.X, b.Size.Y * 0.8f);
        }
        float t = Thickness(inst);
        c.Joints.Add((inst, t * JointScale(slot)));
        if (parentPiece != null) c.SeamPairs.Add((inst, parentPiece, Mathf.Clamp(0.5f * t * ws, 0.04f, 0.26f)));
        if (Slots.IsLeg(slot))
        {
            var lower = inst.FindChild("Lower", true, false) as Node3D;
            var foot = lower?.FindChild("Foot", false, false) as Node3D;
            var upper = inst.FindChild("Upper", true, false) as Node3D;
            if (lower != null) c.Joints.Add((lower, Thickness(lower) * 0.8f));
            var footPiece = foot?.GetChildren().OfType<Node3D>().FirstOrDefault(n => n.HasMeta("part_id"));
            if (footPiece != null) c.Joints.Add((foot, Thickness(footPiece) * 0.7f));
            if (upper != null && lower != null) c.SeamPairs.Add((upper, lower, Mathf.Clamp(0.6f * Thickness(lower) * ws, 0.03f, 0.16f)));
            if (lower != null && footPiece != null) c.SeamPairs.Add((footPiece, lower, Mathf.Clamp(0.5f * Thickness(lower) * ws, 0.025f, 0.13f)));
        }
        if (slot == Slots.Queue)
        {
            Node3D prev = inst.FindChild("Seg1", true, false) as Node3D;
            foreach (var seg in new[] { "Seg2", "Seg3" })
                if (inst.FindChild(seg, true, false) is Node3D sn)
                {
                    c.Joints.Add((sn, Thickness(sn) * 0.9f));
                    if (prev != null) c.SeamPairs.Add((prev, sn, Mathf.Clamp(0.4f * Thickness(sn) * ws, 0.02f, 0.12f)));
                    prev = sn;
                }
        }
    }

    static float JointScale(string slot) => slot switch
    {
        Slots.Cou => 0.95f, Slots.Tete => 0.8f, Slots.Queue => 1.0f, _ => 0.95f,
    };

    static IEnumerable<Node3D> OwnAnchors(Node3D part) =>
        part.FindChildren("Anchor_*", "Node3D", true, false).Cast<Node3D>()
            .Where(a => !((string)a.Name).EndsWith("_R")).ToList();

    static Node3D Place(Creature c, PartDef def, float scale, Node3D anchor, string key)
    {
        var inst = Instantiate(def, scale, c);
        inst.Name = key;
        anchor.AddChild(inst);
        c.Parts[key] = inst;
        return inst;
    }

    static Node3D Instantiate(PartDef def, float scale, Creature c)
    {
        var inst = def.Model.Instantiate<Node3D>();
        inst.Scale = Vector3.One * scale;
        inst.SetMeta("part_id", def.Id);
        ApplyMaterials(inst, c);
        return inst;
    }

    static void ApplyMaterials(Node3D root, Creature c)
    {
        var all = root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
        if (root is MeshInstance3D self) all.Add(self);
        foreach (var m in all)
        {
            if (m.Mesh == null) continue;
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                var src = m.Mesh.SurfaceGetMaterial(i);
                string n = src?.ResourceName ?? "";
                m.SetSurfaceOverrideMaterial(i, n.StartsWith("Dur") ? HardMaterial() : c.SkinMaterial);
            }
        }
    }

    /// <summary>Retire le pied modelé avec le membre : l'extrémité est une pièce à part.</summary>
    static void StripFoot(Node3D foot)
    {
        if (foot is MeshInstance3D mi) mi.Mesh = null;
        foreach (var ch in foot.GetChildren().OfType<MeshInstance3D>().ToList()) { foot.RemoveChild(ch); ch.Free(); }
    }

    /// <summary>Extrémité (pied ou main) taillée dans le modèle de membre de sa fiche : le nœud « Foot ».</summary>
    static Node3D FootVisual(PartDef def, out Vector3 tip)
    {
        tip = Vector3.Zero;
        var holder = new Node3D();
        var src = def.Model.Instantiate<Node3D>();
        if (src.FindChild("Foot", true, false) is Node3D foot)
        {
            if (foot.FindChild("FootTip", false, false) is Node3D t) tip = t.Position;
            if (foot is MeshInstance3D mi && mi.Mesh != null) holder.AddChild(new MeshInstance3D { Name = "Pied", Mesh = mi.Mesh });
            foreach (var ch in foot.GetChildren().OfType<MeshInstance3D>().ToList()) { foot.RemoveChild(ch); holder.AddChild(ch); }
        }
        src.Free();
        return holder;
    }

    /// <summary>Modèle d'une pièce seule, pour les vignettes : membre sans pied, ou pied seul.</summary>
    public static Node3D PreviewInstance(PartDef def)
    {
        if (def.Type is PartType.PiedAvant or PartType.PiedArriere) return FootVisual(def, out _);
        var inst = def.Model.Instantiate<Node3D>();
        if (def.Type is PartType.MembreAvant or PartType.MembreArriere && inst.FindChild("Foot", true, false) is Node3D)
            StripFoot((Node3D)inst.FindChild("Foot", true, false));
        return inst;
    }

    /// <summary>Greffe les extrémités d'une paire de membres et déclare ceux-ci posés au sol ou portés.</summary>
    static void AttachFeet(Creature c, CreatureBlueprint bp, string legSlot, Node3D legL, Node3D legR)
    {
        string slot = Slots.FootOf(legSlot);
        var def = bp.Def(slot);
        bool has = def != null && def.Accepts(slot) && def.Model != null;
        bool grounded = bp.IsGrounded(legSlot);
        float scale = bp.ScaleOf(slot);
        var info = new AnchorInfo { Slot = slot, Occupied = has };
        foreach (var (leg, left) in new[] { (legL, true), (legR, false) })
        {
            if (leg == null) continue;
            var foot = leg.FindChild("Foot", true, false) as Node3D;
            var tip = foot?.FindChild("FootTip", false, false) as Node3D;
            if (tip == null) continue;
            StripFoot(foot);
            if (left) info.Node = foot; else info.MirrorNode = foot;
            tip.Position = Vector3.Zero;
            if (has)
            {
                var piece = FootVisual(def, out var tipOffset);
                piece.Name = left ? slot : slot + "_R";
                piece.Scale = Vector3.One * scale;
                piece.SetMeta("part_id", def.Id);
                ApplyMaterials(piece, c);
                foot.AddChild(piece);
                c.Parts[piece.Name] = piece;
                tip.Position = tipOffset * scale;
            }
            AddLeg(c, leg, legSlot == Slots.Avant, left, grounded);
        }
        if (info.Node != null) c.Anchors.Add(info);
    }

    static void AddLeg(Creature c, Node3D root, bool front, bool left, bool grounded)
    {
        var upper = root.FindChild("Upper", true, false) as Node3D;
        var lower = upper?.FindChild("Lower", false, false) as Node3D;
        var foot = lower?.FindChild("Foot", false, false) as Node3D;
        var tip = foot?.FindChild("FootTip", false, false) as Node3D;
        if (tip == null) return;
        var leg = new LegRig
        {
            Root = root, Upper = upper, Lower = lower, Foot = foot, Tip = tip, Front = front, Left = left,
            Knee = lower.Position, Ankle = foot.Position, TipOffset = tip.Position, Mirror = left ? 1f : -1f,
        };
        // Sens de pliage : décalage du genou par rapport à la droite hanche → cheville, sinon défaut du type.
        var hipToAnkle = leg.Knee + leg.Ankle;
        float t = Mathf.Abs(hipToAnkle.Y) > 1e-4f ? leg.Knee.Y / hipToAnkle.Y : 0.5f;
        float kneeOff = leg.Knee.Z - hipToAnkle.Z * t;
        leg.BendSign = Mathf.Abs(kneeOff) > 0.01f ? Mathf.Sign(kneeOff) : (front ? -1f : 1f);
        (grounded ? c.Legs : c.Arms).Add(leg);
    }

    static ShaderMaterial MakeSkin(CreatureBlueprint bp)
    {
        _skinShader ??= GD.Load<Shader>("res://shaders/peau.gdshader");
        var mat = new ShaderMaterial { Shader = _skinShader };
        ApplySkin(mat, bp);
        return mat;
    }

    public static void ApplySkin(ShaderMaterial mat, CreatureBlueprint bp)
    {
        mat.SetShaderParameter("tint", bp.Tint);
        mat.SetShaderParameter("pattern", System.Math.Max(0, System.Array.IndexOf(Patterns, NormalizeSkin(bp.Skin))));
    }

    static StandardMaterial3D HardMaterial() => _hardMaterial ??= new StandardMaterial3D
    {
        VertexColorUseAsAlbedo = true, VertexColorIsSrgb = false, Roughness = 0.55f, MetallicSpecular = 0.4f,
    };

    /// <summary>Mesures géométriques en posture debout.</summary>
    static void Measure(Creature c)
    {
        c.Walker.ApplyRestPose();
        var inv = Transform3D.Identity;   // la créature n'est pas encore dans l'arbre : on cumule à la main
        Aabb? box = null;
        foreach (var m in c.Meshes())
        {
            if (m.Mesh == null) continue;
            var b = PartValidator.RelativeTransform(m, c) * m.GetAabb();
            box = box == null ? b : box.Value.Merge(b);
        }
        if (box is { } bb)
        {
            c.TopHeight = bb.End.Y;
            c.BodyLength = bb.Size.Z;
            c.BodyWidth = bb.Size.X;
        }
        c.StandHeight = c.BodyPivot.Position.Y;
        Node3D mouthRef = c.Jaw ?? c.Head;
        c.MouthHeight = mouthRef != null ? PartValidator.RelativeTransform(mouthRef, c).Origin.Y : c.StandHeight;
        c.LegLength = c.Legs.Count > 0 ? c.Legs.Average(l => l.RestDrop) : 0.5f;
        var arms = c.Legs.Concat(c.Arms).Where(l => l.Front).ToList();
        c.ArmLength = arms.Count > 0 ? arms.Average(l => l.Length) : 0f;
    }
}
