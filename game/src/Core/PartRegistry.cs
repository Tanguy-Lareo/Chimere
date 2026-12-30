using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Scanne res://parts/**/*.tres. Aucune pièce n'est connue du code.</summary>
public static class PartRegistry
{
    public const string Root = "res://parts";
    static readonly Dictionary<string, PartDef> _byId = new();
    static readonly List<PartDef> _all = new();
    static bool _loaded;

    public static readonly List<string> Errors = new();

    public static IReadOnlyList<PartDef> All { get { EnsureLoaded(); return _all; } }

    /// <summary>Animaux complets : ceux qui ont un corps. Les cornes et accessoires n'en forment pas un.</summary>
    public static IEnumerable<string> Animals => All.Where(d => d.Type == PartType.Corps).Select(d => d.Animal).Distinct();

    public static PartDef Get(string id)
    {
        EnsureLoaded();
        return id != null && _byId.TryGetValue(id, out var d) ? d : null;
    }

    public static IEnumerable<PartDef> ForSlot(string slot) => All.Where(d => d.Accepts(slot));

    /// <summary>
    /// Corps qui peut recevoir une paire de pattes de plus au milieu : l'animal d'où il vient marche sur des jambes et porte aussi des
    /// membres avant. Ni les oiseaux et les chauves-souris (des ailes, pas de membres avant), ni les nageurs, ni les bras souples.
    /// </summary>
    public static bool OuvreMilieu(PartDef corps) => corps != null && All.Any(d => d.Animal == corps.Animal && d.Type == PartType.MembreArriere && d.Category == "jambe")
        && All.Any(d => d.Animal == corps.Animal && d.Type == PartType.MembreAvant && d.Category is "jambe" or "bras");

    /// <summary>Toutes les pièces, tout de suite. Une lecture commencée par morceaux se finit d'un trait.</summary>
    public static void EnsureLoaded() { if (_loaded || _dedans) return; _lecture ??= Lit().GetEnumerator(); while (Pas()) { } }

    public static void Reload() { (_loaded, _lecture) = (false, null); EnsureLoaded(); }

    static IEnumerator<bool> _lecture; static bool _dedans;
    /// <summary>Part des pièces déjà lues, de 0 à 1.</summary>
    public static float Lues { get; private set; }

    /// <summary>Lit quelques pièces de plus, pendant le temps donné (µs du fil du jeu) ; vrai quand toutes sont lues. L'écran ne s'arrête pas.</summary>
    public static bool Avance(ulong part)
    {
        if (_loaded) return true; _lecture ??= Lit().GetEnumerator(); ulong t0 = Time.GetTicksUsec(); while (Time.GetTicksUsec() - t0 < part) if (!Pas()) return true; return false;
    }

    static bool Pas() { _dedans = true; try { if (_lecture.MoveNext()) return true; (_loaded, _lecture, Lues) = (true, null, 1f); return false; } finally { _dedans = false; } }

    static IEnumerable<bool> Lit()
    {
        _byId.Clear(); _all.Clear(); Errors.Clear(); int faites = 0;
        var paths = new List<string>();
        Scan(Root, paths);
        paths.Sort();
        foreach (var path in paths)
        {
            Lues = faites++ / (float)paths.Count; yield return true;
            var def = ResourceLoader.Load(path) as PartDef;
            if (def == null) { Errors.Add($"{path} : n'est pas une fiche PartDef"); continue; }
            var errs = PartValidator.Validate(def);
            if (_byId.ContainsKey(def.Id)) errs.Add($"identifiant en double « {def.Id} »");
            if (errs.Count > 0)
            {
                foreach (var e in errs) Errors.Add($"{path} : {e}");
                continue;
            }
            _byId[def.Id] = def;
            _all.Add(def);
        }
        foreach (var e in Errors) GD.PushWarning("[pièces] " + e);
    }

    static void Scan(string dir, List<string> acc)
    {
        using var d = DirAccess.Open(dir);
        if (d == null) return;
        foreach (var sub in d.GetDirectories()) Scan($"{dir}/{sub}", acc);
        foreach (var f in d.GetFiles())
        {
            var name = f.EndsWith(".remap") ? f[..^6] : f;   // builds exportés
            if (name.EndsWith(".tres")) acc.Add($"{dir}/{name}");
        }
    }
}
