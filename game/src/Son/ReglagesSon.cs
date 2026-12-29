using Godot;
using Chimere.BuilderUi;

namespace Chimere.Son;

/// <summary>Les volumes, dans l'écran des réglages : un curseur par bus, gardés d'une partie à l'autre.</summary>
public partial class ReglagesSon : VBoxContainer
{
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4); MouseFilter = MouseFilterEnum.Ignore;
        foreach (var (bus, nom) in new[] { ("Master", "Volume"), (Sons.Musique, "Musique"), (Sons.Ambiance, "Ambiance"), (Sons.Betes, "Bêtes"), (Sons.Interface, "Interface") })
        {
            var l = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; l.AddThemeConstantOverride("separation", 14); AddChild(l);
            var t = Ui.Texte(nom, 16); t.CustomMinimumSize = new Vector2(120, 0); l.AddChild(t);
            var c = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = Sons.Moi?.Volume(bus) ?? 1, CustomMinimumSize = new Vector2(240, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            c.ValueChanged += v => Sons.Moi?.Regle(bus, (float)v); c.DragEnded += _ => Sons.Moi?.Garde(); c.FocusExited += () => Sons.Moi?.Garde(); l.AddChild(c);
        }
    }
}
