using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>
/// Robes gardées par le joueur, une par fichier. Ce sont les couches de l'atelier : les motifs se recalculent sur la bête qui les
/// reçoit, et les coups de pinceau, attachés à une pièce, vont à celle qui tient la même place.
/// </summary>
public static class MesRobes
{
    /// <summary>Dossier des robes ; les essais en prennent un autre.</summary>
    public static string Dossier = "user://robes";
    public const int NomMax = 18;

    static string Fichier(string nom) => $"{Dossier}/{string.Concat(nom.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_'))}.json";

    public static List<(string Nom, Couche[] Couches)> Toutes()
    {
        var l = new List<(string, Couche[])>(); if (!DirAccess.DirExistsAbsolute(Dossier)) return l;
        foreach (var f in DirAccess.GetFilesAt(Dossier).Where(f => f.EndsWith(".json")).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var lu = Json.ParseString(FileAccess.GetFileAsString($"{Dossier}/{f}")); if (lu.VariantType != Variant.Type.Dictionary) continue;
            var d = lu.AsGodotDictionary(); var p = Peinture.Lit(d.TryGetValue("peinture", out var v) ? v : default); if (!p.Vide) l.Add((d.TryGetValue("nom", out var n) ? n.AsString() : f.GetBaseName(), p.Couches.ToArray()));
        }
        return l;
    }

    /// <summary>Garde une robe, sans jamais en remplacer une autre : le nom reçoit au besoin un numéro. Rend le nom retenu, ou nul si le disque refuse.</summary>
    public static string Garde(string nom, Peinture p)
    {
        nom = (nom ?? "").Trim(); if (nom == "") nom = "Ma robe"; if (nom.Length > NomMax) nom = nom[..NomMax].Trim(); string voulu = nom;
        DirAccess.MakeDirRecursiveAbsolute(Dossier); for (int i = 2; FileAccess.FileExists(Fichier(nom)); i++) nom = $"{voulu} {i}";
        using var f = FileAccess.Open(Fichier(nom), FileAccess.ModeFlags.Write); if (f == null) return null;
        f.StoreString(Json.Stringify(new Godot.Collections.Dictionary { ["nom"] = nom, ["peinture"] = p.Ecrit() }, "", false)); return nom;
    }

    public static void Jette(string nom) => DirAccess.RemoveAbsolute(Fichier(nom));

    /// <summary>Ce qu'une robe peut peindre sur une bête : ce qui vise des pièces absentes reste dans la robe, pas dans la pile.</summary>
    public static IEnumerable<Couche> Pour(IEnumerable<Couche> robe, CreatureBlueprint bp)
    {
        foreach (var c in robe)
        {
            if (c.Pieces.Length > 0) { var p = c.Pieces.Where(bp.Parts.ContainsKey).ToArray(); if (p.Length > 0) yield return p.Length == c.Pieces.Length ? c : c.Avec(k => k.Pieces = p); continue; }
            if (c.Traits.Count == 0) { yield return c; continue; }
            var t = c.Traits.Where(t => bp.Parts.ContainsKey(t.Piece)).ToList(); if (t.Count > 0) yield return t.Count == c.Traits.Count ? c : c.Avec(k => k.Traits = t);
        }
    }
}
