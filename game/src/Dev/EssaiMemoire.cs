using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Dev;

/// <summary>
/// Le jeu rend-il ce qu'il prend ? Tours complets titre → cellule → choix du monde → atelier → planète, un monde différent à chaque tour,
/// sans arrêter le jeu : « Memoire.tscn -- [--mondes=5] [--sans=cellule,atelier] [--meme] [--marche=600] [--sans-menage] ». Mesure au titre, avant et après un ramassage complet :
/// mémoire du processus, C#, moteur, objets, nœuds, nœuds orphelins, ressources, carte graphique (nulle sans affichage).
/// Échec si la mémoire monte encore après le deuxième tour, ou si une scène quittée reste retenue.
/// </summary>
public partial class EssaiMemoire : Node
{
    public override void _Ready() => GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Tours { Name = "EssaiMemoire" });

    partial class Tours : Node
    {
        readonly List<(string nom, WeakReference r)> _quittes = new(); readonly List<Mesure> _titres = new(); int _echecs;

        record struct Mesure(double Total, double Anonyme, double CSharp, double CSharpReserve, double Moteur, double Video, double Textures, double Tampons, int Objets, int Ressources, int Noeuds, int Orphelins);

        static double P(Performance.Monitor m) => Performance.GetMonitor(m);
        static double Statut(string cle)
        {
            if (!File.Exists("/proc/self/status")) return 0;
            var l = File.ReadLines("/proc/self/status").FirstOrDefault(x => x.StartsWith(cle)); return l == null ? 0 : double.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^2].Split('\t')[^1]) / 1024;
        }
        static Mesure Releve() => new(Statut("VmRSS:"), Statut("RssAnon:"), GC.GetTotalMemory(false) / 1048576.0, GC.GetGCMemoryInfo().TotalCommittedBytes / 1048576.0, P(Performance.Monitor.MemoryStatic) / 1048576,
            P(Performance.Monitor.RenderVideoMemUsed) / 1048576, P(Performance.Monitor.RenderTextureMemUsed) / 1048576, P(Performance.Monitor.RenderBufferMemUsed) / 1048576,
            (int)P(Performance.Monitor.ObjectCount), (int)P(Performance.Monitor.ObjectResourceCount), (int)P(Performance.Monitor.ObjectNodeCount), (int)P(Performance.Monitor.ObjectOrphanNodeCount));
        static void Dit(string ou, Mesure m) => GD.Print($"[mémoire] {ou,-28} processus {m.Total,5:0} Mo (dont {m.Anonyme:0} propres)  C# {m.CSharp,4:0}/{m.CSharpReserve:0}  moteur {m.Moteur,4:0}  carte {m.Video,4:0} (textures {m.Textures:0}, tampons {m.Tampons:0})  objets {m.Objets}  ressources {m.Ressources}  nœuds {m.Noeuds}  orphelins {m.Orphelins}");

        /// <summary>Seules les dernières images sont dessinées : sur une machine sans carte graphique, tout dessiner prendrait des heures.</summary>
        async Task Images(int n)
        {
            for (int i = 0; i < n; i++) { RenderingServer.RenderLoopEnabled = n is > 1 and < 20 || n > 1 && i >= n - 8; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        }

        async Task Va(string scene)
        {
            if (GetTree().CurrentScene is { } s) _quittes.Add((s.GetType().Name, new WeakReference(s)));
            GetTree().Paused = false; GetTree().ChangeSceneToFile($"res://scenes/{scene}.tscn"); await Images(6);
        }

        public override async void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            try { await Lance(); } catch (Exception e) { GD.Print($"[mémoire] ÉCHEC interrompu : {e}"); _echecs++; }
            GD.Print($"[mémoire] terminé, {_echecs} échec(s)"); GetTree().Quit(_echecs == 0 ? 0 : 1);
        }

        async Task Lance()
        {
            var args = OS.GetCmdlineUserArgs(); int n = int.Parse(args.FirstOrDefault(a => a.StartsWith("--mondes="))?[9..] ?? "5"); var sans = (args.FirstOrDefault(a => a.StartsWith("--sans="))?[7..] ?? "").Split(',');
            int marche = int.Parse(args.FirstOrDefault(a => a.StartsWith("--marche="))?[9..] ?? "600");
            bool meme = args.Contains("--meme");   // même monde, même bête : tout ce qui monte est une fuite, pas une réserve qui se remplit
            var betes = new[] { "loup", "cerf", "aigle", "crocodile", "lion", "poulpe", "ours", "corbeau" };
            await Va("Titre"); await Images(60); await Titre("titre, départ");
            for (int t = 0; t < n; t++)
            {
                if (!sans.Contains("cellule")) { await Va("Cellule"); if (GetTree().CurrentScene is Cellule.PhaseCellule c) c.Lance(Cellule.Regime.Deux); await Images(300); Dit($"{t + 1}. cellule", Releve()); }
                if (!sans.Contains("generateur")) { Session.Planete = null; await Va("Generateur"); await Images(120); Dit($"{t + 1}. choix du monde", Releve()); }
                Session.Current = CreatureBlueprint.Pure(betes[meme ? 0 : t % betes.Length]); Session.Planete = World.ParamPlanete.Hasard(101 + (meme ? 0 : t));
                if (!sans.Contains("atelier"))
                {
                    await Va("Builder"); await Images(60);
                    if (GetTree().CurrentScene is BuilderUi.Builder b) { foreach (var p in new[] { "corbeau_tete", "lion_tete", "poney_tete" }) { b.SelectSlot(Slots.Tete); b.PlacePart(p); await Images(20); } }
                    Dit($"{t + 1}. atelier", Releve()); Session.Current = CreatureBlueprint.Pure(betes[meme ? 0 : t % betes.Length]); Session.Planete = World.ParamPlanete.Hasard(101 + (meme ? 0 : t));
                }
                if (!sans.Contains("monde"))
                {
                    await Va("World"); var m = (World.Monde)GetTree().CurrentScene; for (int i = 0; i < 4000 && (i < 200 || m.Globe == null || m.Globe.EnAttente > 0 || m.Sauvages is not { EnChantier: 0 }); i++) { await Images(1); RenderingServer.RenderLoopEnabled = false; }
                    if (m.Survie != null) m.Survie.Insensible = true; if (m.Globe != null) { _quittes.Add(("Globe", new(m.Globe))); _quittes.Add(("Planete", new(m.Globe.P))); }
                    m.Pilotee = true; m.Joueur.Voulu = Vector3.Forward; var arret = GC.GetTotalPauseDuration(); int grandes = GC.CollectionCount(2); double pire = 0;
                    for (int i = 0; i < marche; i += 60) { var a = GC.GetTotalPauseDuration(); int c = GC.CollectionCount(0); await Images(60); if (GC.CollectionCount(0) > c) pire = Math.Max(pire, (GC.GetTotalPauseDuration() - a).TotalMilliseconds / (GC.CollectionCount(0) - c)); }
                    GD.Print($"[mémoire] {t + 1}. marche : {marche / 60} s de jeu, {(GC.GetTotalPauseDuration() - arret).TotalMilliseconds:0} ms d'arrêt en tout, {pire:0.0} ms par passe dans la pire seconde, {GC.CollectionCount(2) - grandes} passe(s) complète(s)");
                    if (args.FirstOrDefault(a => a.StartsWith("--balade=")) is { } bal) await Balade(m, int.Parse(bal[9..]));
                    Dit($"{t + 1}. planète", Releve()); GD.Print($"[mémoire] sommet du processus depuis le lancement : {Statut("VmHWM:"):0} Mo");
                    if (args.Contains("--postes")) Postes.Dit(GetTree());
                    // Le temps de lire le tas de l'extérieur (« dotnet-gcdump collect -p … »).
                    if (args.FirstOrDefault(a => a.StartsWith("--pause=")) is { } arretee) { GD.Print($"[mémoire] pause, processus {System.Environment.ProcessId}"); await Images(60 * int.Parse(arretee[8..])); Dit($"{t + 1}. planète, après la pause", Releve()); }
                }
                Session.Planete = null; Session.Current = null; await Va("Titre"); await Images(120); await Titre($"{t + 1}. titre");
            }
            if (_titres.Count > 3)
            {
                // Le premier tour remplit les réserves (pièces lues, sons, matières) ; ensuite, rien ne doit plus monter.
                void Monte(string quoi, Func<Mesure, double> f, double tolere)
                {
                    double pente = (f(_titres[^1]) - f(_titres[2])) / (_titres.Count - 3); bool ok = pente <= tolere; if (!ok) _echecs++;
                    GD.Print($"[mémoire] {(ok ? "OK   " : "ÉCHEC")} {quoi} : {pente:+0.0;-0.0;0} par monde après le deuxième (toléré {tolere})");
                }
                Monte("processus, Mo", m => m.Total, 25); Monte("C#, Mo", m => m.CSharp, 5); Monte("moteur, Mo", m => m.Moteur, 8); Monte("carte graphique, Mo", m => m.Video, 10);
                Monte("objets", m => m.Objets, 300); Monte("ressources", m => m.Ressources, 100); Monte("nœuds", m => m.Noeuds, 5); Monte("orphelins", m => m.Orphelins, 0);
            }
            foreach (var g in _quittes.SkipLast(1).Where(x => x.r.IsAlive).GroupBy(x => x.nom)) { _echecs++; GD.Print($"[mémoire] ÉCHEC encore retenu en C# : {g.Key} ×{g.Count()}"); }
            if (args.Contains("--orphelins")) PrintOrphanNodes();
        }

        /// <summary>
        /// Une longue promenade (en minutes de jeu, « --balade=60 » avec « --fixed-fps 60 »), mémoire relevée toutes les cinq minutes après un ramassage. La bête change de cap
        /// toutes les vingt secondes ; bloquée, ou chaque minute, elle est portée ailleurs sur la planète : beaucoup plus de pays que n'en verrait un joueur.
        /// </summary>
        async Task Balade(World.Monde m, int minutes)
        {
            var r = new Random(5); double chemin = 0; var l = new List<Mesure>(); int portees = 0; var pays = new HashSet<World.Zone>();
            for (int s = 0; s < minutes * 60 && IsInstanceValid(m); s += 4)
            {
                if (s % 20 == 0) m.Joueur.Voulu = Vector3.Forward.Rotated(Vector3.Up, (float)r.NextDouble() * Mathf.Tau);
                if (s % 60 == 0 && m.Globe is { } g) { for (int k = 0; k < 40; k++) { var d = new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f).Normalized(); if (g.P.Hauteur(d) is > 2f and < 30f) { g.Rejoint(d); m.Joueur.Place(Vector3.Zero, 0); portees++; pays.Add(g.ZoneAt(0, 0)); break; } } }
                var avant = m.Globe.Ici(m.Joueur.GlobalPosition); await Images(240); chemin += m.Globe.Ici(m.Joueur.GlobalPosition).AngleTo(avant) * m.Globe.P.Rayon;
                if (m.Survie != null) m.Survie.Insensible = true; if (GetTree().Paused) GetTree().Paused = false;
                // Un joueur ouvre sa carte ou se met en pause de temps en temps : le jeu en profite pour tasser.
                if ((s + 4) % 1200 == 0 && m.Exploration != null) { m.OuvreCarte(true); await Images(30); m.OuvreCarte(false); await Images(4); }
                if ((s + 4) % 300 == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); await Images(4); l.Add(Releve()); Dit($"balade, {(s + 4) / 60} min", l[^1]); }
            }
            GD.Print($"[mémoire] balade : {minutes} min, {chemin:0} m de marche, {portees} endroits de la planète, {pays.Count} milieux");
            if (l.Count > 5) { int n = l.Count / 3; double a = l.Skip(n).Take(n).Average(x => x.Anonyme), b = l.TakeLast(n).Average(x => x.Anonyme); GD.Print($"[mémoire] {(b - a < 60 ? "OK   " : "ÉCHEC")} balade : {b - a:+0;-0;0} Mo entre le deuxième et le dernier tiers (toléré 60)"); if (b - a >= 60) _echecs++; }
        }

        async Task Titre(string nom)
        {
            // Le titre construit son décor derrière le menu : mesurer avant la fin compterait un chantier.
            var t0 = Time.GetTicksMsec(); while (GetTree().CurrentScene is not World.Titre { Pret: true } && Time.GetTicksMsec() - t0 < 180000) { await Images(1); RenderingServer.RenderLoopEnabled = true; }
            await Images(8); Dit(nom + ", en l'état", Releve());
            for (int i = 0; i < 3; i++) { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); await Images(4); }
            var m = Releve(); _titres.Add(m); Dit(nom + ", ramassé", m);
        }
    }
}
