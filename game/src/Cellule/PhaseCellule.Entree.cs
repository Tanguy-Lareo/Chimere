using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Cellule;

/// <summary>
/// L'entrée dans la goutte d'eau, la première chose que voit un nouveau joueur : les maillages se taillent sur d'autres fils, se posent quelques
/// millisecondes par image, puis les matières entrent une par une. Pendant ce temps, le noir du passage montre où l'on en est.
/// </summary>
public partial class PhaseCellule
{
    /// <summary>L'entrée est en cours : ni jeu, ni touches.</summary>
    bool _entre; const ulong Budget = 5000;
    public Task Entree { get; private set; }

    async Task Entre(int graine)
    {
        _entre = true; var garde = Gardee.AReprendre; Gardee.AReprendre = null; int palier = garde?.Palier ?? 0;
        async Task<bool> Image() { if (!IsInstanceValid(this) || !IsInsideTree()) return false; var a = GetTree(); await a.ToSignal(a, SceneTree.SignalName.ProcessFrame); return IsInstanceValid(this) && IsInsideTree(); }
        async Task<bool> Fait(List<(Task<Mailles.Toile> T, Action<Mailles.Toile> Range)> tout, float de, float a)
        {
            int n = tout.Count, fait = 0;
            while (tout.Count > 0)
            {
                ulong t0 = Sauvages.Depart();
                for (int i = 0; i < tout.Count && Sauvages.Depart() - t0 < Budget;) { if (!tout[i].T.IsCompleted) { i++; continue; } tout[i].Range(tout[i].T.GetAwaiter().GetResult()); tout.RemoveAt(i); fait++; }
                Traversee.Avance(Mathf.Lerp(de, a, (float)fait / n)); if (!await Image()) return false;
            }
            return true;
        }
        try
        {
            var decor = Enumerable.Range(-Eau.Autour, 2 * Eau.Autour + 1).Select(i => (Task.Run(() => { if (i == 0) Pannes.Passe("cellule-calcul"); return Eau.Taille(palier, i); }), new Action<Mailles.Toile>(t => Eau.Pose(i, t)))).ToList();
            if (!await Fait(Apparence.Pieces().Select(p => (Task.Run(p.Taille), p.Range)).ToList(), 0, 0.3f)) return; Gels.Marque("cellule : maillages");
            Monte(graine); Ui.Retenue = true; Eau.Pose(palier); if (!await Image()) return; Gels.Marque("cellule : eau, interface, sons");
            if (!await Fait(decor, 0.3f, 0.4f)) return; Gels.Marque("cellule : décor");
            if (garde != null) Retrouve(garde); else Eco.Commence(PlanDe(Regime.Algues));
            Eco.Presente(0); Cadre(1 / 60f); Gels.Marque("cellule : vie"); Pannes.Passe("cellule"); if (!await Traversee.Devoile(this, 0.4f)) return;
            if (garde == null) Ui.Debut(x => Lance(x)); Ui.Retenue = false;
        }
        // À moitié prête, elle ne doit rien écrire par-dessus la cellule gardée ; le passage dit l'erreur et ramène au titre.
        catch { Fige = true; throw; }
        finally { if (IsInstanceValid(this)) _entre = false; }
    }
}
