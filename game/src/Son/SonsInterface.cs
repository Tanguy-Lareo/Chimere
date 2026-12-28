using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Son;

/// <summary>
/// Os, peau et pierre sous la souris. Tout bouton et tout curseur qui paraît à l'écran sonne de lui-même, sans une ligne ailleurs ;
/// un bouton qui ne doit rien dire porte la méta « muet ». Un clic qui pose, retire ou refuse laisse parler la pièce, pas le bouton.
/// </summary>
public partial class SonsInterface : Node
{
    static SonsInterface _moi; bool _clic, _parle; ulong _survol, _curseur, _cran, _refus;

    public override void _EnterTree() { _moi = this; ProcessMode = ProcessModeEnum.Always; GetTree().NodeAdded += Ecoute; }
    public override void _ExitTree() { _moi = null; GetTree().NodeAdded -= Ecoute; }

    void Ecoute(Node n)
    {
        if (n is not (BaseButton or Slider) || n.HasMeta("son")) return; n.SetMeta("son", true);
        if (n is BaseButton b) { b.Pressed += () => { if (!b.HasMeta("muet")) _clic = true; }; b.MouseEntered += () => { if (!b.Disabled && !b.HasMeta("muet") && Libre(ref _survol, 60)) Sons.Moi?.Plat("interface/survol"); }; }
        else if (n is Slider s) s.ValueChanged += _ => { if (s.IsVisibleInTree() && (s.HasFocus() || Input.IsMouseButtonPressed(MouseButton.Left)) && Libre(ref _curseur, 85)) Sons.Moi?.Plat("interface/curseur", 0, 0.9f + 0.25f * (float)s.Ratio); };
    }

    /// <summary>Vrai si le dernier son de cette sorte est assez loin (ms).</summary>
    static bool Libre(ref ulong t, ulong ecart) { ulong ici = Time.GetTicksMsec(); if (ici - t < ecart) return false; t = ici; return true; }

    public override void _Process(double delta) { if (_clic && !_parle) Sons.Moi?.Plat("interface/bouton"); _clic = _parle = false; }

    static void Dit(string nom, float ton = 1, float db = 0) { if (_moi == null) return; _moi._parle = true; Sons.Moi?.Plat("interface/" + nom, db, ton, Sons.Interface, 0.04f); }

    // ---------- L'atelier ----------

    /// <summary>Ce que porte une créature, à comparer après un changement.</summary>
    public static Dictionary<string, string> Pieces(CreatureBlueprint b) => b.Parts.ToDictionary(p => p.Key, p => p.Value.Id);

    /// <summary>L'atelier vient de changer la créature : pièce posée, retirée, ou simplement tournée.</summary>
    public static void Change(Dictionary<string, string> avant, CreatureBlueprint apres)
    {
        if (_moi == null) return; var neuves = apres.Parts.Where(p => !avant.TryGetValue(p.Key, out var i) || i != p.Value.Id).Select(p => PartRegistry.Get(p.Value.Id)).Where(d => d != null).ToList();
        if (neuves.Count > 0)
        {
            // La plus lourde parle pour toutes ; plus elle pèse, plus elle descend.
            var d = neuves.OrderByDescending(d => d.Weight).First(); bool molle = d.Type is PartType.Yeux or PartType.Oreilles or PartType.Queue or PartType.Dos && d.Category != "corne" || d.Category == "tentacule" || d.Nageoire;
            Dit(molle ? "pose_peau" : "pose_os", Mathf.Clamp(Mathf.Pow(14f / Mathf.Max(0.5f, d.Weight), 0.10f), 0.78f, 1.3f));
        }
        else if (avant.Keys.Any(k => !apres.Parts.ContainsKey(k))) Dit("retire");
        else if (Libre(ref _moi._cran, 75)) Dit("tourne");
    }

    /// <summary>Ça ne prend pas.</summary>
    public static void Refuse() { if (_moi != null && Libre(ref _moi._refus, 250)) Dit("refuse"); }
}
