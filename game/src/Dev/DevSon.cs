using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Son;

namespace Chimere.Dev;

/// <summary>
/// Contrôle du son sans oreilles : tous les noms appelés par le code existent, chaque animal a une voix, et des voix greffées
/// sont écrites en .wav pour être regardées.
/// godot --headless --path game res://scenes/Son.tscn -- --out=/chemin [--greffes=lion+cerf,crocodile+poney] [--cout]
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
        foreach (var (n, k) in new[] { ("nage", 6), ("elan", 5), ("avale", 6), ("broute", 6), ("perle", 4), ("mord", 6), ("subit", 5), ("pique", 4), ("creve", 4), ("ruee", 4), ("accroche", 4), ("succion", 5), ("decharge", 4), ("mue", 4), ("perd", 4), ("enkyste", 2), ("division", 2), ("mort", 2), ("palier", 2), ("passage", 1), ("geant", 4), ("ailleurs", 6) }) V(s.Variantes("cellule/" + n).Length == k, $"cellule/{n}");
        foreach (var n in new[] { "cellule", "geante", "ressac" }) V(Sons.Boucle("ambiance/" + n) != null, $"ambiance/{n} absente");
        foreach (var n in SonsLieux.Nappes) V(Sons.Boucle("ambiance/" + n) != null, $"ambiance/{n} absente");
        foreach (var n in SonsLieux.Isoles) V(s.Variantes("loin/" + n).Length >= 2, $"loin/{n} absent");
        var animaux = PartRegistry.All.Select(p => p.Animal).Where(a => !string.IsNullOrEmpty(a)).Distinct().OrderBy(a => a).ToList();
        foreach (var a in animaux) foreach (var c in new[] { "appel", "menace", "douleur", "mort", "reponse" }) V(s.Variantes($"voix/{Voix.Famille(a)}_{c}").Length >= 2, $"voix de {a} ({Voix.Famille(a)}) : {c}");
        GD.Print($"[son] {pas} pas, {animaux.Count} animaux : " + string.Join(", ", animaux.Select(a => $"{a}→{Voix.Famille(a)}")));
        // Hauteur de la voix selon le poids, sur des bêtes pures puis mêlées.
        foreach (var a in animaux) { var bp = CreatureBlueprint.Pure(a); var v = new Voix(bp, CreatureStats.Compute(bp), 3); V(v.Ton is > 0.85f and < 1.18f, $"{a} pur transposé de {v.Ton:0.00}"); V(!v.Melee, $"{a} pur a une voix mêlée"); }
        // La voix suit les tailles réglées : grosse tête et gros coffre, plus grave et plus forte ; une patte gonflée n'y change rien.
        foreach (var a in new[] { "loup", "corbeau", "poulpe" })
        {
            Voix Taille(float tete, float corps, float patte) { var bp = CreatureBlueprint.Pure(a); foreach (var (k, e) in bp.Parts) e.Scale = k == Slots.Tete ? tete : k == Slots.Corps ? corps : Slots.IsLeg(k) ? patte : 1; return new Voix(bp, CreatureStats.Compute(bp), 3); }
            var un = Taille(1, 1, 1); var t3 = Taille(3, 1, 1); var t0 = Taille(0.4f, 1, 1); var c3 = Taille(1, 3, 1); var tout = Taille(3, 3, 3); var petite = Taille(0.4f, 0.4f, 0.4f); var p3 = Taille(1, 1, 3);
            GD.Print($"[son] voix de {a} selon la taille : tête ×3 {t3.Ton / un.Ton:0.00} et {t3.Force:+0.0;-0.0} dB, tête ×0,4 {t0.Ton / un.Ton:0.00} et {t0.Force:+0.0;-0.0} dB, corps ×3 {c3.Ton / un.Ton:0.00}, tout ×3 {tout.Ton / un.Ton:0.00}, tout ×0,4 {petite.Ton / un.Ton:0.00}, pattes ×3 {p3.Ton / un.Ton:0.00}");
            V(t3.Ton < un.Ton * 0.75f && t0.Ton > un.Ton * 1.25f && c3.Ton < un.Ton * 0.85f && tout.Ton < t3.Ton && petite.Ton > t0.Ton && Mathf.Abs(p3.Ton / un.Ton - 1) < 0.02f && t3.Force > 2 && t0.Force < -2, $"voix de {a} : la taille n'est pas suivie");
        }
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
        Partition(s); if (OS.GetCmdlineUserArgs().Contains("--cout")) await Cout(s);
        // Un bouton né après coup sonne de lui-même ; un curseur aussi ; un refus d'atelier passe devant le bouton.
        async System.Threading.Tasks.Task Image() { for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        int Fois(string n) => s.Compte.GetValueOrDefault("interface/" + n);
        var bt = new Button(); AddChild(bt); await Image(); bt.EmitSignal(BaseButton.SignalName.Pressed); await Image(); V(Fois("bouton") == 1, $"bouton : {Fois("bouton")}");
        bt.EmitSignal(BaseButton.SignalName.Pressed); SonsInterface.Refuse(); await Image(); V(Fois("bouton") == 1 && Fois("refuse") == 1, "refus couvert par le bouton");
        var bete = CreatureBlueprint.Pure("loup"); var pieces = SonsInterface.Pieces(bete); var ote = bete.Clone(); ote.Parts.Remove(ote.Parts.Keys.First(k => k != Slots.Corps)); SonsInterface.Change(pieces, ote); V(Fois("retire") == 1, "pièce retirée muette");
        SonsInterface.Change(SonsInterface.Pieces(ote), bete); V(Fois("pose_os") + Fois("pose_peau") == 1, "pièce posée muette"); SonsInterface.Change(pieces, bete); V(Fois("tourne") == 1, "pièce tournée muette"); bt.QueueFree();
        // Plus de sons que de places : la réserve tient, les cris passent devant les pas.
        for (int i = 0; i < 200; i++) s.Joue("pas/sabot_roche", new Vector3(i * 0.05f, 0, 0), 0, 1, 5, 0); s.Joue("corps/chute", Vector3.Zero, 0, 1, 5, 4); V(s.Journal.Last() == "corps/chute", "un son important n'a pas trouvé de place");
        await ToSignal(GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout); s.Silence();
        GD.Print(_fautes == 0 ? "[son] TOUT EST BON" : $"[son] {_fautes} FAUTE(S)"); GetTree().Quit(_fautes == 0 ? 0 : 1);
    }

    /// <summary>Temps processeur du mixage à vitesse normale : rien, une scène ordinaire, puis tout ce que le jeu peut jouer à la fois.</summary>
    async System.Threading.Tasks.Task Cout(Sons s)
    {
        Engine.MaxFps = 60; var cam = new Camera3D(); AddChild(cam); cam.MakeCurrent(); var moi = System.Diagnostics.Process.GetCurrentProcess();
        async System.Threading.Tasks.Task<double> Mesure(string quoi, int boucles, int voix, int musique)
        {
            var l = new List<Node>(); var noms = SonsLieux.Nappes.ToArray();
            for (int i = 0; i < boucles; i++) { var n = new AudioStreamPlayer { Stream = Sons.Boucle("ambiance/" + noms[i % noms.Length]), VolumeDb = -12, Bus = Sons.Ambiance }; AddChild(n); n.Play(); l.Add(n); }
            for (int i = 0; i < musique; i++) { var n = new AudioStreamPlayer { Stream = s.Variantes("musique/titre")[i % 3], Bus = Sons.Musique }; AddChild(n); n.Play(); l.Add(n); }
            void Remplit() { for (int i = s.Actifs; i < voix; i++) s.Joue("voix/loup_appel", new Vector3((float)GD.RandRange(-20.0, 20.0), 0, (float)GD.RandRange(-20.0, 20.0)), -6, 1, 20, 3); }
            Remplit(); await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout); moi.Refresh(); var c0 = moi.TotalProcessorTime; ulong t0 = Time.GetTicksUsec(); int actifs = 0, k = 0;
            for (int i = 0; i < 48; i++) { await ToSignal(GetTree().CreateTimer(0.25), SceneTreeTimer.SignalName.Timeout); actifs += s.Actifs; k++; Remplit(); }
            moi.Refresh(); double part = (moi.TotalProcessorTime - c0).TotalSeconds / ((Time.GetTicksUsec() - t0) / 1e6); foreach (var n in l) n.QueueFree(); s.Silence();
            GD.Print($"[son] coût, {quoi} ({boucles} boucles, {actifs / k} sons 3D, {musique} musiques) : {100 * part:0.0} % d'un cœur"); return part;
        }
        GD.Print($"[son] pilote {AudioServer.GetDriverName()}, {AudioServer.GetMixRate():0} Hz"); for (int i = 0; i < 2; i++) { await Mesure("silence", 0, 0, 0); await Mesure("scène ordinaire", 5, 6, 0); await Mesure("scène chargée", 8, 14, 2); await Mesure("maximum", 14, 30, 6); }
    }

    /// <summary>Déroule douze heures de jeu tirées au hasard et vérifie les règles de la musique : silence, écart, oubli.</summary>
    void Partition(Sons s)
    {
        foreach (var (n, k) in new[] { ("nappe", 4), ("phrase", 8), ("nuit", 3), ("lieu", 4), ("mort", 2), ("titre", 3), ("coup", 6), ("tenue", 6), ("raclure", 5) }) V(s.Variantes("musique/" + n).Length == k, $"musique/{n}");
        var m = new Musique(11, true); var r = new System.Random(4); m.Monde(true); double danger = 0; const float dt = 1 / 20f; const int heures = 12;
        for (int i = 0; i < heures * 3600 * 20; i++)
        {
            if (i % 20 == 0) { if (danger > 0) danger -= 1; else if (r.NextDouble() < 1 / 260.0) danger = 8 + r.Next(80); m.Danger = danger > 0 ? 0.45f + 0.5f * (float)r.NextDouble() : 0; if (i % 24000 == 0) m.Obscurite = (float)r.NextDouble(); if (r.NextDouble() < 1 / 400.0) m.Lieu(); if (r.NextDouble() < 1 / 2400.0) { m.Mort(); danger = 0; } }
            m.Avance(dt);
        }
        var e = m.Evenements; double sonne = e.Sum(x => x.A - x.De), serre = 1e9; for (int i = 1; i < e.Count; i++) if (e[i].G != Musique.Genre.Mort && !(e[i].G == Musique.Genre.Danger && e[i].De - e[i - 1].A < 0.2)) serre = System.Math.Min(serre, e[i].De - e[i - 1].A);
        double revient = 1e9; foreach (var g in m.Fragments.Where(f => !(f.n.StartsWith("coup") || f.n.StartsWith("tenue") || f.n.StartsWith("raclure"))).GroupBy(f => f.n)) { var t = g.Select(f => f.t).ToList(); for (int i = 1; i < t.Count; i++) revient = System.Math.Min(revient, t[i] - t[i - 1]); }
        // Chasse : la plus longue suite de coups (fragment et écart) qui se retrouve à l'identique en moins de trois minutes.
        var c = m.Fragments.Where(f => f.n.StartsWith("coup")).ToList(); int suite = 0; for (int i = 0; i < c.Count; i++) for (int j = i + 1; j < c.Count && c[j].t - c[i].t < 180; j++) { int k = 0; while (j + k + 1 < c.Count && c[i + k].n == c[j + k].n && System.Math.Abs(c[i + k + 1].t - c[i + k].t - (c[j + k + 1].t - c[j + k].t)) < 0.06) k++; suite = System.Math.Max(suite, k); }
        GD.Print($"[son] musique, {heures} h : {e.Count} événements ({string.Join(", ", e.GroupBy(x => x.G).Select(g => $"{g.Key} {g.Count()}"))}), {100 * sonne / (heures * 3600):0} % du temps ; écart le plus court {serre:0} s ; un fragment revient au plus tôt après {revient / 60:0.0} min ; {suite} coups de suite identiques au plus");
        V(serre >= Musique.Ecart - 0.2, "événements musicaux trop rapprochés"); V(revient > 180, "fragment répété en moins de trois minutes"); V(suite < 5, "motif de chasse répété"); V(sonne < 0.4 * heures * 3600, "trop de musique"); m.Free();
    }
}
