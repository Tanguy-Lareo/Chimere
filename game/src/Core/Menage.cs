using System;
using System.Runtime;
using System.Runtime.InteropServices;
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

    ulong _derniere; long _apres; int _passes; double _t; bool _dansScene;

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
        World.Modele.Oublie(); Creatures.LivingSkin.Oublie(); Creatures.SeamFuser.Oublie(); Creatures.SoftNormals.Oublie(); Creatures.CreatureAssembler.Oublie(); BuilderUi.Builder.Oublie();
        // Deux tours : le premier rend les objets du moteur, le second ce qu'ils retenaient.
        for (int i = 0; i < 2; i++) { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); }
        Rend(); Note(); _derniere = Time.GetTicksMsec();
        if (OS.GetCmdlineUserArgs().AsSpan().Contains("--menage")) GD.Print($"[ménage] {(avant - _apres) >> 20} Mo de C# rendus en {_derniere - t0} ms");
    }

    void Note() { _apres = GC.GetTotalMemory(false); _passes = GC.CollectionCount(2); }

    public override void _Process(double delta)
    {
        if ((_t += delta) < 1) return; _t = 0;
        if (GC.CollectionCount(2) != _passes) { Note(); return; }
        if (GC.GetTotalMemory(false) - _apres > Jete) GC.Collect(2, GCCollectionMode.Default, false);   // sur son propre fil : pas d'arrêt sensible
    }

    [DllImport("libc", EntryPoint = "malloc_trim")] static extern int Tasse(nuint garde);

    /// <summary>Sous Linux, la bibliothèque C garde pour elle ce que le moteur a libéré ; Windows et macOS le rendent d'eux-mêmes.</summary>
    static void Rend()
    {
        if (!OperatingSystem.IsLinux()) return;
        try { Tasse(0); } catch (EntryPointNotFoundException) { } catch (DllNotFoundException) { }
    }
}
