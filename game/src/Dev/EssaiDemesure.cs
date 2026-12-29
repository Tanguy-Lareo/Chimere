using System;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Peaux de cauchemar : des mélanges tirés au sort dont toutes les pièces sont démesurées ou minuscules, peints, soudés, et relus
/// point par point. E2E.tscn -- --demesure=200 [--graine=1] : aucune exception, aucun sommet perdu à l'infini.
/// </summary>
public static class EssaiDemesure
{
    public static int Passe(Node hote, int combien, int graine)
    {
        int rates = 0; var betes = PartRegistry.Animals.ToArray();
        for (int n = graine; n < graine + combien; n++)
        {
            var r = new Random(n * 7919); string Une() => betes[r.Next(betes.Length)]; string dit = Une();
            foreach (var g in new[] { "tete", "dos", "queue", "avant", "arriere", "milieu" }) if (r.NextDouble() < 0.4) dit += $"+{g}:{Une()}";
            CreatureBlueprint b; try { b = dit.Contains('+') ? Exemples.Melange(dit) : CreatureBlueprint.Pure(dit); } catch (Exception e) { GD.Print($"[démesure] {n} {dit} : {e.Message}"); continue; }
            foreach (var (_, e) in b.Parts) { var d = PartRegistry.Get(e.Id); e.Scale = r.Next(3) switch { 0 => d.MinScale, 1 => d.MaxScale, _ => Mathf.Lerp(d.MinScale, d.MaxScale, (float)r.NextDouble()) }; }
            b.Peinture.Couches.Add(new Couche { Outil = Outil.Motif, Motif = (Motif)r.Next(Enum.GetValues<Motif>().Length), C1 = Colors.Black, Taille = 0.6f, Densite = 0.4f, Etendue = 0.8f, Force = 0.8f });
            if (Verifie(hote, b) is { } mal) { rates++; GD.Print($"[démesure] {n} {string.Join(" ", b.Parts.Select(p => $"{p.Key}={p.Value.Id}@{p.Value.Scale:0.00}"))} : {mal}"); }
        }
        GD.Print($"[démesure] {combien} bêtes, {rates} ratée(s)"); return rates;
    }

    /// <summary>Ce qui ne va pas dans la peau d'une bête, ou rien.</summary>
    public static string Verifie(Node hote, CreatureBlueprint b)
    {
        Creature c = null;
        try
        {
            c = CreatureAssembler.Build(b, false); var g = c.Living?.Reperes; if (g == null) return null;
            if (g.Axe.Any(p => !p.IsFinite()) || g.S.Any(s => !float.IsFinite(s))) return "axe infini";
            for (int i = 1; i < g.Axe.Length; i++) if (g.Axe[i].DistanceTo(g.Axe[i - 1]) < 1e-3f) return $"axe replié au point {i} sur {g.Axe.Length}";
            if (c.Living.Mesh?.Mesh is { } m) for (int s = 0; s < m.GetSurfaceCount(); s++) { var v = m.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Vertex].AsVector3Array(); int k = v.Count(p => !p.IsFinite()); if (k > 0) return $"{k} sommets perdus sur {c.Living.Surfaces[s].key}"; }
            return null;
        }
        catch (Exception e) { var x = e is AggregateException a ? a.InnerException : e; return x.GetType().Name + " " + string.Join(" < ", (x.StackTrace ?? "").Split('\n').Take(3).Select(l => l.Trim().Split(" in ")[0])); }
        finally { c?.Free(); }
    }
}
