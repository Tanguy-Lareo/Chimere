using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Dev;

/// <summary>
/// « World.tscn -- --etal » : ce que l'atelier d'une lignée offre d'utile à chaque âge, avec l'ADN et les pièces qu'elle a d'ordinaire.
/// Achète comme quelqu'un qui cherche à devenir plus fort : la pièce connue, ou la pièce grossie, qui rapporte le plus par ADN. Dit ce qui reste sans emploi.
/// </summary>
static class Etal
{
    static float Force(CreatureBlueprint b) { var s = CreatureStats.Compute(b); return World.Combat.Vie(s) * World.Combat.Degats(b, s) * (1 + 0.06f * s[StatKeys.Vitesse]) * (1 + 0.03f * s[StatKeys.Endurance]) * (1 + 0.02f * s[StatKeys.ReserveEau]) * s.LoadFactor; }

    public static void Lance()
    {
        foreach (var origine in new[] { "poney", "loup", "corbeau", "orque" }) for (int age = 1; age < Lignee.Seuils.Length; age++)
        {
            var l = Lignee.Ouvre(World.ParamPlanete.Hasard(900 + age)); var b = l.Ancetre(origine); l.F.Origine = origine; b = l.Ancetre(origine); var hasard = new Random(age * 7 + 1); l.F.Adn = Lignee.Seuils[age];
            for (int i = 0; i < 4 * age; i++) l.Revele(hasard.Next()); var betes = PartRegistry.Animals.Where(a => Lignee.Fonde(a) && PartRegistry.Get(a + "_corps") != null).ToList(); for (int i = 0; i < 3 * age; i++) l.Apprend(CreatureBlueprint.Pure(betes[hasard.Next(betes.Count)]), 1);
            var pur = CreatureBlueprint.Pure(origine); if (l.Permet(pur)) b = pur; int valeur = Lignee.Valeur(b), libre = l.Reste(b), connues = PartRegistry.All.Count(l.Connait), abordables = PartRegistry.All.Count(d => d.Model != null && l.Connait(d) && Lignee.Prix(d) <= libre); float f0 = Force(b);
            var (fini, achats, pieces, tailles) = Achete(l, b); b = fini;
            var gros = b.Clone(); foreach (var e in gros.Parts.Values) e.Scale = PartRegistry.Get(e.Id)?.MaxScale ?? e.Scale;
            GD.Print($"[etal] {origine} âge {age + 1} : {Lignee.Seuils[age]} ADN, corps de départ {valeur}, {libre} libres ; {connues} pièces connues, {abordables} abordables ; {pieces} pièce(s) et {tailles} grossissement(s), force ×{Force(b) / f0:0.0}, reste {l.Reste(b)} ({l.DitRenfort(b)}) ; corps final au plus gros {Lignee.Valeur(gros)} ADN");
            GD.Print("[etal]    " + string.Join(" ; ", achats.Take(14)));
        }
    }

    /// <summary>Achète tant qu'une pièce ou un grossissement rend la bête plus forte, le meilleur marché d'abord, sans lui ôter son milieu ni toute sa nourriture.</summary>
    public static (CreatureBlueprint b, List<string> achats, int pieces, int tailles) Achete(Lignee l, CreatureBlueprint b)
    {
        float f = Force(b); var achats = new List<string>(); int pieces = 0, tailles = 0; var s0 = CreatureStats.Compute(b); bool vol = s0.Aisance >= 1f; var regime = s0.Diet; var milieu = new[] { "nage", "branchies", "fond" }.Where(s0.Has).ToList();
        for (int n = 0; n < 60; n++)
        {
            CreatureBlueprint mieux = null; float note = 1e-4f, fm = f; string quoi = ""; bool taille = false;
            void Essaie(CreatureBlueprint c, string dit, bool t)
            {
                if (!c.IsPlayable || !l.Permet(c)) return; var s = CreatureStats.Compute(c); if (vol && s.Aisance < 1.03f || !s.Diet.Overlaps(regime) || milieu.Any(x => !s.Has(x))) return;
                float g = Force(c), k = (g / f - 1f) / Mathf.Max(1, l.Reste(b) - l.Reste(c)); if (g / f > 1.015f && k > note) { note = k; mieux = c; fm = g; quoi = $"{dit} ({l.Reste(b) - l.Reste(c)} ADN, ×{g / f:0.00})"; taille = t; }
            }
            foreach (var (slot, e) in b.Parts.ToList())
            {
                if (PartRegistry.Get(e.Id) is not { } d0) continue;
                foreach (var d in PartRegistry.All.Where(d => d.Model != null && d != d0 && d.Accepts(slot) && l.Connait(d))) { var c = b.Clone(); c.Parts[slot].Id = d.Id; c.Parts[slot].Scale = Mathf.Clamp(e.Scale, d.MinScale, d.MaxScale); Essaie(c, d.DisplayName, false); }
                if (e.Scale + 0.1f <= d0.MaxScale) { var c = b.Clone(); c.Parts[slot].Scale += 0.1f; Essaie(c, d0.DisplayName + " grossi", true); }
            }
            if (mieux == null) break; b = mieux; f = fm; if (taille) tailles++; else pieces++; achats.Add(quoi);
        }
        return (b, achats, pieces, tailles);
    }
}
