using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>
/// Une seule bête, assemblée sans arrêter l'écran : ce qui touche au moteur se fait ici, quelques millisecondes par image ; trier les volumes, les unir
/// et souder la peau, de loin le plus long, se fait sur un autre fil. Même résultat que « CreatureAssembler.Build ».
/// Le nœud vit sous la racine et non dans la scène : si le joueur s'en va avant la fin, le calcul commencé doit encore trouver qui lui répond.
/// </summary>
public partial class Montage : Node
{
    /// <summary>Temps du fil du jeu pris à chaque image (µs) ; le morceau commencé se finit.</summary>
    const ulong Part = 6000;

    public Creature Faite { get; private set; }
    /// <summary>Plus rien à faire : la bête est prête, ou n'a pas pu l'être.</summary>
    public bool Fini { get; private set; }
    /// <summary>Avancement, de 0 à 1. Une estimation : le calcul compte pour l'essentiel.</summary>
    public float Avance { get; private set; }

    Creature _c; IEnumerator<string> _pas; Task _tache; bool _abandon; int _faits;

    public static Montage De(SceneTree arbre, CreatureBlueprint plan)
    {
        var m = new Montage { Name = "Montage", ProcessMode = ProcessModeEnum.Always }; m._pas = m.Etapes(plan).GetEnumerator(); arbre.Root.CallDeferred(Node.MethodName.AddChild, m); return m;
    }

    /// <summary>La bête ne sert plus. Un calcul lancé s'arrête à sa prochaine étape, puis tout s'en va.</summary>
    public void Abandonne() => _abandon = true;

    IEnumerable<string> Etapes(CreatureBlueprint plan)
    {
        _c = CreatureAssembler.Ebauche(plan); yield return "matière";
        foreach (var p in CreatureAssembler.BuildParPas(_c, true, null, true, true)) yield return p;
        var peau = _c.Living;
        if (peau.ACalculer) { _tache = Task.Run(() => { peau.Trie(); if (_abandon || peau.ARelire) return; peau.Unit(); if (!_abandon) peau.Soude(); }); yield return "calcul"; }
        if (peau.ARelire) { peau.Unit(); if (!peau.ARelire) { _tache = Task.Run(peau.Soude); yield return "calcul"; } }   // fichier abîmé
        Avance = 0.7f;
        foreach (var p in CreatureAssembler.AcheveParPas(_c)) yield return p;
        // Une pièce écartée en découvre parfois une autre : deux reprises au plus, comme pour une soudure d'un trait.
        for (int i = 0; i < 2; i++)
        {
            bool defait = peau.Defait(); yield return "contacts"; if (!defait) break;
            _tache = Task.Run(() => { peau.Trie(); if (_abandon) return; peau.Unit(); if (!_abandon) peau.Soude(); }); yield return "calcul";
            peau.Finit(); yield return "peau"; peau.Commit(); yield return "pose";
        }
        peau.Garde(); yield return "garde";
    }

    public override void _Process(double delta)
    {
        if (_tache != null)
        {
            SkinWelder.Sert(false); if (!_tache.IsCompleted) { Avance = Mathf.Min(0.68f, Avance + (float)delta * 0.12f); return; }
            var x = _tache.Exception?.InnerException; _tache = null; if (x != null) { Rate(x); return; }
        }
        if (_abandon) { Jette(); return; }
        if (Fini) return;
        ulong t0 = Sauvages.Depart(), avant = t0;
        try
        {
            do
            {
                if (!_pas.MoveNext()) { (Faite, _c, Fini, Avance) = (_c, null, true, 1f); return; }
                ulong t = Sauvages.Depart(); if (t - avant > 10000) Gels.Marque($"bête : {_pas.Current} {(t - avant) / 1000} ms"); avant = t; if (++_faits < 12) Avance = Mathf.Max(Avance, _faits * 0.02f);
            } while (_tache == null && avant - t0 < Part);
        }
        catch (Exception x) { Rate(x); }
    }

    void Rate(Exception x) { GD.PushError($"bête du titre non assemblée : {x}"); _c?.QueueFree(); _c = null; Fini = true; }

    void Jette() { _c?.QueueFree(); _c = null; if (Faite != null && !Faite.IsInsideTree()) Faite.QueueFree(); Faite = null; QueueFree(); }

    /// <summary>Le jeu se ferme pendant le calcul : l'attendre sans lui répondre le bloquerait pour toujours.</summary>
    public override void _ExitTree()
    {
        _abandon = true; while (_tache is { IsCompleted: false }) { Sauvages.Moteur(); System.Threading.Thread.Yield(); }
        _tache = null; _c?.QueueFree(); _c = null; SkinWelder.Ferme();
    }
}
