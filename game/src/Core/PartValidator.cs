using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Refuse une pièce dont la fiche ou le gabarit est incorrect (spec §3.4).</summary>
public static class PartValidator
{
    // Plus grande dimension autorisée par type (m, à l'échelle 1) : garde-fou d'échelle commune.
    static float MaxExtent(PartType t) => t switch
    {
        PartType.Corps => 2.6f, PartType.Cou => 1.6f, PartType.Tete => 1.2f, PartType.Bouche => 1.0f,
        PartType.Yeux => 0.3f, PartType.Oreilles => 0.6f, PartType.MembreAvant => 2.2f,
        PartType.MembreArriere => 2.2f, PartType.Queue => 2.4f, PartType.Dos => 2.0f,
        PartType.PiedAvant => 2.2f, PartType.PiedArriere => 2.2f, PartType.Accessoire => 0.6f, _ => 3f,
    };

    public static List<string> Validate(PartDef def)
    {
        var errs = new List<string>();
        if (string.IsNullOrWhiteSpace(def.Id)) errs.Add("identifiant manquant");
        if (def.AcceptedAnchors.Length == 0) errs.Add("aucune ancre acceptée");
        var natural = Slots.Natural(def.Type);
        foreach (var a in def.AcceptedAnchors)
        {
            if (System.Array.IndexOf(Slots.All, a) < 0) errs.Add($"ancre inconnue « {a} »");
            else if (Slots.IsPaired(a) != Slots.IsPaired(natural)) errs.Add($"ancre « {a} » incompatible avec le type {def.Type}");
        }
        if (!(def.MinScale > 0 && def.MinScale <= 1f && def.MaxScale >= 1f)) errs.Add("bornes d'échelle invalides (0 < min ≤ 1 ≤ max)");
        if (def.Weight < 0) errs.Add("poids négatif");
        foreach (var k in def.Stats.Keys)
            if (!StatKeys.Known.Contains(k)) errs.Add($"stat inconnue « {k} »");
        if (def.Type == PartType.Bouche && def.Diet.Length == 0) errs.Add("bouche sans régime");

        if (def.Model == null)
        {
            if (def.Type is not (PartType.Queue or PartType.Dos)) errs.Add("modèle manquant");
            return errs;
        }

        var root = def.Model.Instantiate<Node3D>();
        try { ValidateTemplate(def, root, errs); }
        finally { root.Free(); }
        return errs;
    }

    static void ValidateTemplate(PartDef def, Node3D root, List<string> errs)
    {
        if (!root.Transform.IsEqualApprox(Transform3D.Identity)) errs.Add("la racine du modèle a une transformation");
        foreach (var anchor in Slots.ExposedAnchors(def.Type))
            if (root.FindChild(anchor, true, false) is not Node3D) errs.Add($"ancre « {anchor} » absente du modèle");

        if (def.Type is PartType.MembreAvant or PartType.MembreArriere or PartType.PiedAvant or PartType.PiedArriere)
        {
            var upper = root.FindChild("Upper", true, false) as Node3D;
            var lower = upper?.FindChild("Lower", false, false) as Node3D;
            var foot = lower?.FindChild("Foot", false, false) as Node3D;
            var tip = foot?.FindChild("FootTip", false, false) as Node3D;
            if (def.Tentacule) { if (root.FindChild("Bras1", true, false) is not MeshInstance3D || root.FindChild("Os1_4", true, false) == null) errs.Add("bras souple incorrect (maillage Bras1, chaîne Os1_0 → Os1_n)"); }
            else if (def.Nageoire) { if (lower == null) errs.Add("chaîne de nageoire incorrecte (Upper → Lower)"); }
            else if (upper == null || lower == null || foot == null || tip == null)
                errs.Add("chaîne de membre incorrecte (Upper → Lower → Foot → FootTip)");
            else
            {
                if (lower.Position.Length() < 0.02f || foot.Position.Length() < 0.02f) errs.Add("segment de membre de longueur nulle");
                foreach (var n in new[] { upper, lower, foot })
                    if (!n.Basis.IsEqualApprox(Basis.Identity)) errs.Add($"« {n.Name} » a une rotation ou une échelle");
                if (!def.Atrophie && def.Category != "main" && (lower.Position.Y > 0 || foot.Position.Y > 0)) errs.Add("le membre ne pend pas vers le bas");
            }
        }

        var meshes = root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
        if (meshes.Count == 0) { errs.Add("aucun maillage"); return; }
        Aabb? box = null;
        foreach (var m in meshes)
        {
            var b = RelativeTransform(m, root) * m.GetAabb();
            box = box == null ? b : box.Value.Merge(b);
        }
        float ext = box.Value.GetLongestAxisSize();
        float max = def.Category == "corne" ? 1.4f : MaxExtent(def.Type);   // les bois d'un cerf dépassent toute oreille
        if (ext > max) errs.Add($"trop grand pour son type ({ext:0.00} m > {max:0.00} m)");
        if (ext < 0.01f) errs.Add("maillage dégénéré");
    }

    public static Transform3D RelativeTransform(Node3D node, Node3D ancestor)
    {
        var t = Transform3D.Identity;
        for (Node n = node; n != null && n != ancestor; n = n.GetParent())
            if (n is Node3D n3) t = n3.Transform * t;
        return t;
    }
}
