using Godot;
using Chimere.World;

namespace Chimere.Son;

/// <summary>Les volumes, dans la pause : un curseur par bus, gardés d'une partie à l'autre.</summary>
public partial class ReglagesSon : VBoxContainer
{
    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4); MouseFilter = MouseFilterEnum.Ignore;
        foreach (var (bus, nom) in new[] { ("Master", "Volume"), (Sons.Musique, "Musique"), (Sons.Ambiance, "Ambiance"), (Sons.Betes, "Bêtes"), (Sons.Interface, "Interface") })
        {
            var l = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; l.AddThemeConstantOverride("separation", 14); AddChild(l);
            var t = Hud.Texte(16, 1, new Color(0.62f, 0.61f, 0.57f)); t.Text = nom; t.CustomMinimumSize = new Vector2(96, 0); l.AddChild(t);
            var c = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = Sons.Moi?.Volume(bus) ?? 1, CustomMinimumSize = new Vector2(240, 26), SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            StyleBoxFlat S(Color x) => new() { BgColor = x, ContentMarginTop = 2, ContentMarginBottom = 2 };
            c.AddThemeStyleboxOverride("slider", S(new Color(0.16f, 0.17f, 0.18f))); c.AddThemeStyleboxOverride("grabber_area", S(new Color(0.45f, 0.42f, 0.36f))); c.AddThemeStyleboxOverride("grabber_area_highlight", S(new Color(0.72f, 0.67f, 0.56f)));
            c.ValueChanged += v => Sons.Moi?.Regle(bus, (float)v); c.DragEnded += _ => Sons.Moi?.Garde(); c.FocusExited += () => Sons.Moi?.Garde(); l.AddChild(c);
        }
    }
}
