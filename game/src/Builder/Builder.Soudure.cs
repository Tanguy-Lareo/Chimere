using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// La peau continue demande une demi-seconde à deux secondes de calcul. L'atelier n'attend pas : la créature changée se montre aussitôt,
/// pièces posées bord à bord comme pendant un geste, et la soudure se fait à côté. Quand elle est prête, elle prend sa place. Les deux
/// longs calculs tournent sur un autre fil ; tout ce qui touche au moteur reste sur celui du jeu, un morceau par image.
/// </summary>
public partial class Builder
{
    /// <summary>« --soudure-directe » : l'atelier attend la peau à chaque changement, comme autrefois. Pour comparer.</summary>
    static readonly bool Directe = OS.GetCmdlineUserArgs().Contains("--soudure-directe");
    /// <summary>Calme demandé avant de souder : une molette qui tourne ne lance pas une soudure par cran.</summary>
    const double Repit = 0.15;

    enum Etape { Repit, Tri, Union, Soude }
    Etape _soudure; double _calme; bool _aSouder; int _reprises; Creature _chantier; Task _tache;
    readonly List<(Creature c, Task t)> _rebut = new();

    /// <summary>La peau de la créature affichée n'est pas encore soudée.</summary>
    public bool EnSoudure => _aSouder;

    void DemandeSoudure() { AbandonneSoudure(); _aSouder = true; _soudure = Etape.Repit; _calme = Repit; }

    /// <summary>La créature a encore changé : le travail en cours ne sert plus. Un calcul lancé va jusqu'au bout, sa bête s'en va ensuite.</summary>
    void AbandonneSoudure()
    {
        if (_chantier != null) _rebut.Add((_chantier, _tache)); _chantier = null; _tache = null; _aSouder = false; VideRebut(false);
    }

    void VideRebut(bool attend)
    {
        for (int i = _rebut.Count - 1; i >= 0; i--)
        {
            var (c, t) = _rebut[i]; if (t is { IsCompleted: false }) { if (!attend) continue; try { t.Wait(); } catch (AggregateException) { } }
            c.Free(); _rebut.RemoveAt(i);
        }
    }

    /// <summary>Finit la soudure sur-le-champ, pour ce qui a besoin de la vraie peau (la peinture).</summary>
    void FinitSoudure() { while (_aSouder) AvanceSoudure(0, true); }

    /// <summary>Un pas de soudure par image, jamais pendant un geste.</summary>
    void AvanceSoudure(double dt, bool attend = false)
    {
        if (_rebut.Count > 0) VideRebut(false);
        if (!_aSouder || EnCours != Geste.Aucun && !attend) return;
        if (_soudure == Etape.Repit && (_calme -= dt) > 0 && !attend) return;
        if (_tache is { IsCompleted: false } && !attend) return;
        try
        {
            _tache?.Wait();
            switch (_soudure)
            {
                case Etape.Repit:
                    // Une copie du plan : l'autre fil la lit pendant que l'interface continue de changer l'original.
                    _reprises = 0; _chantier = CreatureAssembler.Build(Blueprint.Clone(), true, true, null, true, true);
                    if (_chantier.Living.ACalculer) Trie(); else Livre();
                    break;
                case Etape.Tri: _tache = null; _soudure = Etape.Union; break;
                case Etape.Union: if (_chantier.Living.UnitUne()) { _tache = Task.Run(_chantier.Living.Soude); _soudure = Etape.Soude; } break;
                case Etape.Soude:
                    if (_reprises == 0) CreatureAssembler.Acheve(_chantier, true, false); else { _chantier.Living.Finit(); _chantier.Living.Commit(); }
                    // Une pièce écartée en découvre parfois une autre : deux reprises au plus, comme pour une soudure d'un trait.
                    if (_reprises++ < 2 && _chantier.Living.Defait()) Trie(); else { _chantier.Living.Garde(); Livre(); }
                    break;
            }
        }
        catch (Exception x) { GD.PushError($"peau non soudée : {(x as AggregateException)?.InnerException ?? x}"); AbandonneSoudure(); }   // l'aperçu reste en place
    }

    void Trie() { _tache = Task.Run(_chantier.Living.Trie); _soudure = Etape.Tri; }

    void Livre()
    {
        var c = _chantier; _chantier = null; _tache = null; _aSouder = false;
        // Teinte et peinture ont pu changer entre-temps ; tout autre changement aurait recommencé la soudure.
        bool repeint = c.Blueprint.Peinture.Empreinte != Blueprint.Peinture.Empreinte; c.Blueprint = Blueprint; CreatureAssembler.ApplySkin(c.SkinMaterial, Blueprint); if (repeint) c.Living.Repeint(Blueprint.Peinture);
        Montre(c, false, false);
    }

    /// <summary>Met cette créature sur le socle à la place de l'autre.</summary>
    void Montre(Creature c, bool snap, bool geste)
    {
        if (Creature != null) { Stage.RemoveChild(Creature); Creature.QueueFree(); }
        Creature = c; Stage.SetCreature(c, snap, geste);
        _highlight = (ShaderMaterial)c.SkinMaterial.Duplicate(); ApplyHighlight();
        _pose = null; _aRepeindre = false; _apercu = null; if (ModePeinture) Fige();
    }
}
