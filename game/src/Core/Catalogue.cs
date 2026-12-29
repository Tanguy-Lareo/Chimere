using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Chimere.Core;

[Flags]
public enum Milieu { Aucun = 0, Terre = 1, Air = 2, Mer = 4 }

/// <summary>
/// Classement des bêtes et des pièces pour s'y retrouver quand le bestiaire grandit. Tout se déduit des fiches :
/// un nouvel animal se range seul, aucun nom n'est écrit ici.
/// </summary>
public static class Catalogue
{
    /// <summary>
    /// Milieux d'un animal. Mer : il a des nageoires, des branchies ou une queue qui nage. Air : il a des ailes.
    /// Terre : il marche, sauf l'oiseau, qui n'a qu'une paire de pattes sous ses ailes.
    /// </summary>
    public static Milieu MilieuDe(string animal)
    {
        if (string.IsNullOrEmpty(animal)) return Milieu.Aucun;
        if (_milieux.TryGetValue(animal, out var m)) return m;
        var d = PartRegistry.All.Where(p => p.Animal == animal).ToList();
        int pattes = d.Count(p => p.Type is PartType.MembreAvant or PartType.MembreArriere && !p.Nageoire); bool ailes = d.Any(p => p.Voilure > 0);
        if (ailes) m |= Milieu.Air;
        if (d.Any(p => p.Nageoire || p.Capabilities.Contains("branchies") || p.Capabilities.Contains("nage"))) m |= Milieu.Mer;
        if (pattes >= 2 || pattes == 1 && !ailes || m == 0) m |= Milieu.Terre;
        return _milieux[animal] = m;
    }
    static readonly Dictionary<string, Milieu> _milieux = new();

    /// <summary>
    /// Bêtes qui ne sont pas de ce monde : aucune espèce sauvage n'en descend, et une lignée n'en apprend les pièces que du
    /// Moissonneur. Jusque-là, l'atelier ne les montre pas. L'atelier libre, lui, n'a pas de secret. À compléter à chaque alien.
    /// </summary>
    static readonly HashSet<string> _ailleurs = new() { "coureur", "blinde", "veilleur", "corolle", "souffleur", "enlaceur", "linceul", "avaleur", "cisaille", "cimier" };
    public static bool DAilleurs(string animal) => _ailleurs.Contains(animal);

    public static bool Vit(string animal, Milieu voulu) => voulu == Milieu.Aucun || (MilieuDe(animal) & voulu) != 0;

    /// <summary>Sorte d'une pièce à l'intérieur de son emplacement : jambe, bras, nageoire, pied, main, oreille, corne, aile, échine ; vide s'il n'y en a qu'une.</summary>
    public static string Sorte(PartDef d) => d.Category != "" ? d.Category : d.Voilure > 0 ? "aile" : d.Type == PartType.Dos ? "échine" : "";

    public static string Pluriel(string sorte) => sorte switch { "bras" => "Bras", "" => "", _ => char.ToUpperInvariant(sorte[0]) + sorte[1..] + "s" };

    /// <summary>Vrai si chaque mot cherché commence un mot de la pièce : nom, animal, emplacement, sorte ou capacité.</summary>
    public static bool Trouve(PartDef d, string[] mots, Func<string, string> capacite = null)
    {
        if (mots.Length == 0) return true;
        if (!_index.TryGetValue(d.Id, out var i))
            _index[d.Id] = i = Mots($"{d.DisplayName} {d.Animal} {Sorte(d)} {Slots.Label(Slots.Natural(d.Type))} {string.Join(' ', d.Capabilities.Select(c => capacite?.Invoke(c) ?? c))}");
        return Trouve(i, mots);
    }
    static readonly Dictionary<string, string[]> _index = new();

    public static bool Trouve(string[] index, string[] mots) => mots.All(m => index.Any(i => i.StartsWith(m)));

    /// <summary>Mots d'un texte, sans accents ni majuscules ni marque du pluriel.</summary>
    public static string[] Mots(string texte)
    {
        var s = new StringBuilder();
        foreach (char c in (texte ?? "").Replace("œ", "oe").Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) s.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        return s.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(m => m is not ("de" or "du" or "d" or "a" or "la" or "le" or "l")).Select(m => m.Length > 3 && m[^1] is 's' or 'x' ? m[..^1] : m).ToArray();
    }
}
