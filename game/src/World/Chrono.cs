using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Ce que coûte l'entrée dans un monde, étape par étape : « --chrono ». Deux nombres : le temps de calcul du seul fil du jeu, qui ne
/// dépend pas des autres programmes, et le temps passé à la montre. Après l'entrée, la bête marche et l'on relève l'image la plus longue.
/// </summary>
public static class Chrono
{
    public static readonly bool Actif = OS.GetCmdlineUserArgs().Contains("--chrono");
    static readonly Dictionary<string, (double fil, double montre, double tous, int n)> _l = new(); static readonly List<string> _ordre = new();
    static ulong _fil, _montre; static double _tous; static double Tous() => System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;

    /// <summary>Mémoire que le moteur garde après chaque étape (Mo).</summary>
    static readonly Dictionary<string, double> _mo = new(); static double _moteur; static readonly bool _carte = OS.GetCmdlineUserArgs().Contains("--carte");
    /// <summary>« --carte » : les tampons de la carte graphique plutôt que la mémoire du moteur.</summary>
    static double Moteur() => Performance.GetMonitor(_carte ? Performance.Monitor.RenderBufferMemUsed : Performance.Monitor.MemoryStatic) / 1048576;

    public static void Debut() { if (!Actif) return; _mo.Clear(); _moteur = Moteur(); _l.Clear(); _ordre.Clear(); _fil = Sauvages.Depart(); _montre = Time.GetTicksUsec(); _tous = Tous(); }

    /// <summary>Range sous ce nom ce qui s'est passé depuis la marque précédente.</summary>
    public static void Marque(string nom)
    {
        Patience.Etape(nom); if (!Actif) return; ulong f = Sauvages.Depart(), m = Time.GetTicksUsec(); double c = Tous();
        if (!_l.TryGetValue(nom, out var v)) _ordre.Add(nom);
        double moteur = Moteur(); _mo[nom] = _mo.GetValueOrDefault(nom) + moteur - _moteur; _moteur = moteur;
        _l[nom] = (v.fil + (f - _fil) / 1000.0, v.montre + (m - _montre) / 1000.0, v.tous + c - _tous, v.n + 1); (_fil, _montre, _tous) = (f, m, c);
    }

    // ---------- Image par image : quel poste a pris le temps du fil du jeu ? ----------

    static readonly Dictionary<string, double> _image = new(); static readonly int _filDuJeu = System.Environment.CurrentManagedThreadId;

    /// <summary>« using var _ = Chrono.Poste("sol"); » : range la durée du bloc sous ce nom, pour l'image en cours. Sans effet hors de « --chrono ».</summary>
    public static Mesure Poste(string nom) => new(Actif && System.Environment.CurrentManagedThreadId == _filDuJeu ? nom : null);
    public readonly struct Mesure : System.IDisposable
    {
        readonly string _nom; readonly ulong _t0;
        public Mesure(string nom) { _nom = nom; _t0 = nom == null ? 0 : Sauvages.Depart(); }
        public void Dispose() { if (_nom != null) _image[_nom] = _image.GetValueOrDefault(_nom) + (Sauvages.Depart() - _t0) / 1000.0; }
    }

    public static void Publie()
    {
        if (!Actif) return;
        foreach (var n in _ordre) GD.Print($"[chrono] {n,-34} {_l[n].fil,7:0} ms de fil {_l[n].montre,7:0} ms à la montre {_l[n].tous,7:0} ms tous fils  {_mo[n],6:+0.0;-0.0;0} Mo de moteur  ×{_l[n].n}");
        GD.Print($"[chrono] ramasse-miettes : {System.GC.GetTotalPauseDuration().TotalMilliseconds:0} ms d'arrêt depuis le lancement, {System.GC.CollectionCount(2)} passes complètes ; {System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds:0.0} s de calcul, tous fils réunis ; {Creatures.LivingSkin.Relues} peaux relues");
        GD.Print($"[chrono] {"ENTRÉE",-34} {_l.Values.Sum(v => v.fil),7:0} ms de fil {_l.Values.Sum(v => v.montre),7:0} ms à la montre");
    }

    /// <summary>Marche après l'entrée : images longues, et moment où toutes les espèces sont prêtes.</summary>
    public static async System.Threading.Tasks.Task Marche(Monde m)
    {
        var l = new List<double>(); ulong avant = Sauvages.Depart(), t0 = Time.GetTicksMsec(); int prets = -1; m.Joueur.Voulu = Vector3.Forward;
        double arretAvant = System.GC.GetTotalPauseDuration().TotalMilliseconds; int passesAvant = System.GC.CollectionCount(2);
        if (m.Survie != null) m.Survie.Insensible = true;
        for (int i = 0; i < 1800; i++)
        {
            m.Joueur.Voulu = i % 600 < 480 ? Vector3.Forward : Vector3.Zero;   // une halte de deux secondes de temps à autre
            await m.ToSignal(m.GetTree(), SceneTree.SignalName.ProcessFrame);
            ulong t = Sauvages.Depart(); l.Add((t - avant) / 1000.0); avant = t; double arret = System.GC.GetTotalPauseDuration().TotalMilliseconds; int passes = System.GC.CollectionCount(2);
            if (l[^1] > 15) GD.Print($"[chrono] image n° {i} : {l[^1]:0} ms de fil, dont ramasse-miettes {arret - arretAvant:0} ms ({passes - passesAvant} passe complète) ; {string.Join(", ", _image.Where(p => p.Value > 0.8).OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value:0.0}"))}"); _image.Clear(); (arretAvant, passesAvant) = (arret, passes);
            if (prets < 0 && m.Sauvages is not { EnChantier: > 0 }) { prets = i; GD.Print($"[chrono] toutes les espèces prêtes à l'image {i}, {Time.GetTicksMsec() - t0} ms à la montre après l'entrée"); }
        }
        var tri = l.OrderByDescending(x => x).ToList();
        GD.Print($"[chrono] marche : pires images {string.Join(", ", tri.Take(8).Select(x => $"{x:0}"))} ms de fil, médiane {tri[tri.Count / 2]:0.0} ms, {l.Count(x => x > 30)} au-dessus de 30 ms ; naissance au pire {m.Sauvages?.PireNaissance:0} ms ({m.Sauvages?.PireEtape})");
        m.GetTree().Quit();
    }
}
