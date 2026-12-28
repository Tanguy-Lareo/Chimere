using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Son;

namespace Chimere.Dev;

/// <summary>
/// Contrôle du son sans oreilles : tous les noms appelés par le code existent, chaque animal a une voix, et des voix greffées
/// sont écrites en .wav pour être regardées.
/// godot --headless --path game res://scenes/Son.tscn -- --out=/chemin [--greffes=lion+cerf,crocodile+poney]
/// </summary>
public partial class DevSon : Node
{
    int _fautes;
    void V(bool ok, string quoi) { if (!ok) { _fautes++; GD.PrintErr("[son] FAUTE " + quoi); } }

    public override async void _Ready()
    {
        string sortie = null; var paires = new List<string> { "crocodile+dromadaire", "aigle+lion", "cerf+loup", "orque+corbeau", "gorille+poney" };
        foreach (var a in OS.GetCmdlineUserArgs()) { if (a.StartsWith("--out=")) sortie = a[6..]; if (a.StartsWith("--greffes=")) paires = a[10..].Split(',').ToList(); }
        PartRegistry.EnsureLoaded(); var s = Sons.Moi;
        foreach (var b in new[] { "Musique", "Ambiance", "Betes", "Interface", "Air" }) V(AudioServer.GetBusIndex(b) > 0, $"bus {b}");
        // Tout son fréquent a au moins quatre variantes.
        int pas = 0;
        foreach (var sem in new[] { "sabot", "patte", "griffe", "pied", "ventouse" }) foreach (var sol in new[] { "herbe", "sable", "neige", "roche", "boue", "eau" }) { int n = s.Variantes($"pas/{sem}_{sol}").Length; V(n >= 4, $"pas/{sem}_{sol} : {n} variantes"); pas += n; }
        foreach (var (nom, min) in new[] { ("lourd", 4), ("respire", 4), ("mache_herbe", 4), ("mache_chair", 4), ("mache_fruit", 4), ("boit", 4), ("morsure", 4), ("cornes", 4), ("griffes", 4), ("recu", 4), ("chute", 4), ("elan", 4), ("aile_plume", 4), ("aile_peau", 4), ("envol_plume", 3), ("envol_peau", 3), ("brasse", 4), ("ondule", 4), ("plonge", 3), ("surface", 3), ("retombe", 3), ("bulles", 4), ("glisse", 4), ("rampe", 4), ("jet", 4), ("etreinte", 4) })
        { int n = s.Variantes("corps/" + nom).Length; V(n >= min, $"corps/{nom} : {n} variantes"); }
        foreach (var n in new[] { "pose_os", "pose_peau", "retire", "tourne", "refuse", "bouton", "survol", "curseur", "adn" }) V(s.Variantes("interface/" + n).Length >= 4, $"interface/{n}");
        foreach (var n in new[] { "decouverte", "age" }) V(s.Variantes("interface/" + n).Length >= 2, $"interface/{n}");
        foreach (var n in SonsLieux.Nappes) V(Sons.Boucle("ambiance/" + n) != null, $"ambiance/{n} absente");
        foreach (var n in SonsLieux.Isoles) V(s.Variantes("loin/" + n).Length >= 2, $"loin/{n} absent");
        var animaux = PartRegistry.All.Select(p => p.Animal).Where(a => !string.IsNullOrEmpty(a)).Distinct().OrderBy(a => a).ToList();
        foreach (var a in animaux) foreach (var c in new[] { "appel", "menace", "douleur", "mort", "reponse" }) V(s.Variantes($"voix/{Voix.Famille(a)}_{c}").Length >= 2, $"voix de {a} ({Voix.Famille(a)}) : {c}");
        GD.Print($"[son] {pas} pas, {animaux.Count} animaux : " + string.Join(", ", animaux.Select(a => $"{a}→{Voix.Famille(a)}")));
        // Hauteur de la voix selon le poids, sur des bêtes pures puis mêlées.
        foreach (var a in animaux) { var bp = CreatureBlueprint.Pure(a); var v = new Voix(bp, CreatureStats.Compute(bp), 3); V(v.Ton is > 0.85f and < 1.18f, $"{a} pur transposé de {v.Ton:0.00}"); V(!v.Melee, $"{a} pur a une voix mêlée"); }
        foreach (var p in paires)
        {
            var q = p.Split('+'); foreach (var c in new[] { "appel", "menace" })
            {
                var a = s.Variantes($"voix/{q[0]}_{c}"); var b = s.Variantes($"voix/{q[1]}_{c}"); if (a.Length == 0 || b.Length == 0) continue; ulong t = Time.GetTicksMsec(); Greffe.Cherche(q[0], q[1], c, 0, a[0], b[0]); Greffe.Attend();
                var g = Greffe.Cherche(q[0], q[1], c, 0, a[0], b[0]); V(g != null, $"greffe {p}"); if (g == null) continue; var d = g.Data; int crete = 0; for (int i = 0; i + 1 < d.Length; i += 2) crete = Mathf.Max(crete, Mathf.Abs((int)(short)(d[i] | d[i + 1] << 8)));
                GD.Print($"[son] greffe {p} {c} : {g.GetLength():0.00} s, crête {crete / 32767f:0.00}, {Time.GetTicksMsec() - t} ms"); V(crete is > 1500 and < 32000, $"greffe {p} {c} : crête {crete}");
                if (sortie != null) g.SaveToWav($"{sortie}/greffe_{q[0]}+{q[1]}_{c}.wav");
            }
        }
        // Plus de sons que de places : la réserve tient, les cris passent devant les pas.
        for (int i = 0; i < 200; i++) s.Joue("pas/sabot_roche", new Vector3(i * 0.05f, 0, 0), 0, 1, 5, 0); s.Joue("corps/chute", Vector3.Zero, 0, 1, 5, 4); V(s.Journal.Last() == "corps/chute", "un son important n'a pas trouvé de place");
        await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout); s.Silence();
        GD.Print(_fautes == 0 ? "[son] TOUT EST BON" : $"[son] {_fautes} FAUTE(S)"); GetTree().Quit(_fautes == 0 ? 0 : 1);
    }
}
