using System;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Threading;
using Godot;

namespace Chimere.Core;

/// <summary>
/// Rend la mémoire de la scène quittée avant que la suivante se construise, et celle que la marche jette en route.
///
/// Un monde laisse derrière lui ses tableaux de sommets (C#) et ses maillages, que le moteur garde tant que le ramasse-miettes n'est pas
/// passé ; or celui-ci règle son appétit sur la mémoire de la machine et attend volontiers un gigaoctet. Sans ce ménage, le monde suivant
/// se construit par-dessus le précédent.
/// </summary>
public partial class Menage : Node
{
    /// <summary>Ce qu'une planète peut jeter avant qu'une passe complète parte, sur son propre fil.</summary>
    const long Jete = 160L << 20;

    /// <summary>Croissance admise au-dessus de la plus petite mémoire utile relevée, avant de juger la dernière mesure gonflée par un travail en cours.</summary>
    const long Jeu = 40L << 20;

    /// <summary>Trous que l'on laisse au ramasse-miettes avant de profiter d'une pause pour tasser, et délai entre deux tassements (ms).</summary>
    const long Trous = 128L << 20; const ulong Delai = 60000;
    static int _repos; ulong _tassee;

    /// <summary>Le joueur s'arrête (pause, carte) : un dixième de seconde d'arrêt ne se voit pas. En jeu, les passes ne tassent jamais.</summary>
    public static void Repos() => _repos = 3;

    ulong _prochaine; bool _dansScene; static long _plancher = long.MaxValue;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        // Ici, l'ancienne scène est détruite et la nouvelle n'a encore rien construit.
        GetTree().Root.ChildEnteredTree += n => { if (n.SceneFilePath.StartsWith("res://scenes/")) { if (_dansScene) Passe(); _dansScene = true; } };
    }

    /// <summary>Passe complète, image arrêtée : entre deux scènes seulement.</summary>
    public void Passe()
    {
        ulong t0 = Time.GetTicksMsec(); long avant = GC.GetTotalMemory(false);
        GCSettings.LatencyMode = GCLatencyMode.Interactive;   // la planète demandera de nouveau des pauses courtes
        _plancher = long.MaxValue; World.Modele.Oublie(); Creatures.LivingSkin.Oublie(); Creatures.SeamFuser.Oublie(); Creatures.SoftNormals.Oublie(); Creatures.CreatureAssembler.Oublie(); BuilderUi.Builder.Oublie();
        // Deux tours : le premier rend les objets du moteur, le second ce qu'ils retenaient.
        for (int i = 0; i < 2; i++) { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); }
        Rend(); _prochaine = Time.GetTicksMsec() + 3000;
        if (OS.GetCmdlineUserArgs().AsSpan().Contains("--menage")) GD.Print($"[ménage] {(avant - GC.GetTotalMemory(false)) >> 20} Mo de C# rendus en {Time.GetTicksMsec() - t0} ms");
    }

    /// <summary>Un long chargement s'achève sous l'écran noir : tout ce qu'il a jeté retourne au système.</summary>
    public static void Tasse()
    {
        _plancher = long.MaxValue;
        GCSettings.LatencyMode = GCLatencyMode.Interactive; for (int i = 0; i < 2; i++) { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); }
        Rend();
    }

    /// <summary>
    /// Le jeu se ferme : la scène est déjà sortie, le moteur se démonte juste après. Un objet rendu par le ramasse-miettes à cet instant précis
    /// arrête net le programme. On attend donc les travaux de fond, on rend tout ce qui peut l'être, puis on interdit toute nouvelle passe.
    /// </summary>
    public override void _ExitTree()
    {
        ulong t0 = Time.GetTicksMsec(); bool calme = false;
        while (!calme && Time.GetTicksMsec() - t0 < 2000)
        {
            ThreadPool.GetMaxThreads(out int max, out _); ThreadPool.GetAvailableThreads(out int libres, out _);
            calme = ThreadPool.PendingWorkItemCount == 0 && libres == max; if (!calme) Thread.Sleep(5);
        }
        ulong file = Ecoule();
        for (int i = 0; i < 2; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
        bool ferme = false; try { ferme = GC.TryStartNoGCRegion(32L << 20); } catch (Exception e) when (e is InvalidOperationException or ArgumentOutOfRangeException) { }
        if (OS.GetCmdlineUserArgs().AsSpan().Contains("--menage")) GD.Print($"[ménage] fermeture en {Time.GetTicksMsec() - t0} ms, travaux finis {calme}, file du moteur vidée en {file} ms, ramasse-miettes arrêté {ferme}");
    }

    /// <summary>
    /// Attend que la file des tâches secondaires du moteur soit vide : nuanceurs demandés à l'ouverture d'une planète, pour l'essentiel. S'il en reste
    /// une quand il se démonte, Godot 4.5 réveille ses ouvriers trop tôt, les laisse se rendormir et attend pour toujours : la fenêtre ne se ferme
    /// jamais. La file sert dans l'ordre : quand notre tâche, posée la dernière, est passée, plus rien n'attend. La tâche est une méthode du moteur,
    /// pour ne pas ouvrir C# sur un ouvrier à cet instant. « --file=12 » pose douze tâches lentes et rejoue le défaut.
    /// </summary>
    static ulong Ecoule()
    {
        ulong t0 = Time.GetTicksMsec(); using var rien = new RefCounted();
        foreach (string a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--file=")) for (int i = 0; i < a["--file=".Length..].ToInt(); i++) WorkerThreadPool.AddTask(Callable.From(() => Thread.Sleep(200)), false);
        WorkerThreadPool.WaitForTaskCompletion(WorkerThreadPool.AddTask(new Callable(rien, RefCounted.MethodName.GetReferenceCount), false));
        return Time.GetTicksMsec() - t0;
    }

    /// <summary>Mémoire encore utile à la dernière passe complète.</summary>
    static long Vivant()
    {
        var a = GC.GetGCMemoryInfo(GCKind.Background); var b = GC.GetGCMemoryInfo(GCKind.FullBlocking); var d = a.Index > b.Index ? a : b;
        return d.HeapSizeBytes - d.FragmentedBytes;
    }

    public override void _Process(double delta)
    {
        ulong t = Time.GetTicksMsec();
        if (_repos > 0 && --_repos == 0)   // l'écran de pause a eu le temps de s'afficher
        {
            if (t - _tassee > Delai && GC.GetGCMemoryInfo().TotalCommittedBytes - Vivant() > Trous) { var latence = GCSettings.LatencyMode; Tasse(); GCSettings.LatencyMode = latence; _tassee = t; if (OS.GetCmdlineUserArgs().AsSpan().Contains("--menage")) GD.Print($"[ménage] tassé en {Time.GetTicksMsec() - t} ms"); return; }
        }
        if (t < _prochaine) return;
        // Une passe tombée pendant l'assemblage d'une bête compte ses brouillons comme utiles, et repousserait la suivante d'autant.
        long utile = Vivant(); _plancher = Math.Min(utile, _plancher); if (utile > _plancher + Jeu) utile = _plancher + Jeu;
        if (GC.GetTotalMemory(false) - utile < Jete) { _prochaine = t + 250; return; }
        _plancher += 8L << 20;   // une planète qui demande vraiment plus n'en paie pas une passe toutes les trois secondes
        GC.Collect(2, GCCollectionMode.Default, false); _prochaine = t + 3000;   // sur son propre fil : pas d'arrêt sensible
    }

    [DllImport("libc", EntryPoint = "malloc_trim")] static extern int Coupe(nuint garde);

    /// <summary>Sous Linux, la bibliothèque C garde pour elle ce que le moteur a libéré ; Windows et macOS le rendent d'eux-mêmes.</summary>
    static void Rend()
    {
        if (!OperatingSystem.IsLinux()) return;
        try { Coupe(0); } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { }
    }
}
