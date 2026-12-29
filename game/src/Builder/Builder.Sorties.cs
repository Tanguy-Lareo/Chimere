using Godot;
using Chimere.Core;

namespace Chimere.BuilderUi;

/// <summary>Au pied des statistiques : les réglages, et le chemin du retour à l'écran titre.</summary>
public partial class Builder
{
    void BuildSorties(VBoxContainer box)
    {
        var l = new HBoxContainer(); l.AddThemeConstantOverride("separation", 8); box.AddChild(l);
        var r = Ui.Bouton_("Réglages", 14); r.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; r.Pressed += () => EcranReglages.Ouvre(this, r); l.AddChild(r);
        var t = Ui.Bouton_("Écran titre", 14); t.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; l.AddChild(t);
        t.TooltipText = L == null ? "Une créature non sauvegardée sera perdue" : "Ta lignée est gardée, pas les changements en cours";
        bool sur = false; t.MouseExited += () => { sur = false; t.Text = "Écran titre"; };
        t.Pressed += () => { if (sur) GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"); else { sur = true; t.Text = "Vraiment ?"; Toast(t.TooltipText + ". Clique encore pour partir."); } };
    }
}
