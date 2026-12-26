using System.Collections.Generic;
using Godot;
using Chimere.Core;

namespace Chimere.BuilderUi;

/// <summary>
/// Calque au-dessus de la vue 3D : pastilles d'ancre projetées à l'écran, sélection à la souris,
/// caméra orbitale (clic droit + glisser), molette (échelle sur la pièce sélectionnée, zoom ailleurs).
/// </summary>
public partial class AnchorOverlay : Control
{
    public Builder Builder;

    public struct Dot { public string Slot; public Vector2 Pos; public bool Occupied; }
    readonly List<Dot> _dots = new();
    string _hover;
    bool _orbiting;
    double _time;

    public IReadOnlyList<Dot> Dots => _dots;

    public AnchorOverlay()
    {
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.Click;   // un clic dans la vue retire le focus du champ de nom
    }

    public override void _Process(double delta)
    {
        _time += delta;
        ComputeDots();
        QueueRedraw();
    }

    void ComputeDots()
    {
        _dots.Clear();
        var c = Builder?.Creature;
        var cam = Builder?.Stage?.Camera;
        if (c == null || cam == null) return;
        foreach (var a in c.Anchors)
        {
            Add(a.Slot, a.Node, a.Occupied, cam);
            Add(a.Slot, a.MirrorNode, a.Occupied, cam);
        }
    }

    void Add(string slot, Node3D node, bool occupied, Camera3D cam)
    {
        if (node == null || !IsInstanceValid(node) || !node.IsInsideTree()) return;
        var w = node.GlobalPosition;
        if (cam.IsPositionBehind(w)) return;
        var p = cam.UnprojectPosition(w);
        // Deux ancres au même endroit (tête posée sans cou) : on écarte la seconde.
        for (int guard = 0; guard < 4; guard++)
        {
            bool clash = false;
            foreach (var d in _dots) if (d.Pos.DistanceTo(p) < 22f) { clash = true; break; }
            if (!clash) break;
            p += new Vector2(0, -26f);
        }
        _dots.Add(new Dot { Slot = slot, Pos = p, Occupied = occupied });
    }

    string DotAt(Vector2 pos)
    {
        string best = null; float bd = 15f;
        foreach (var d in _dots)
        {
            float dist = d.Pos.DistanceTo(pos);
            if (dist < bd) { bd = dist; best = d.Slot; }
        }
        return best;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (Builder == null) return;
        if (e is InputEventMouseButton mb)
        {
            switch (mb.ButtonIndex)
            {
                case MouseButton.Left when mb.Pressed:
                    Builder.SelectSlot(DotAt(mb.Position) ?? Builder.PickPart(mb.Position));
                    AcceptEvent();
                    break;
                case MouseButton.Right or MouseButton.Middle:
                    _orbiting = mb.Pressed;
                    AcceptEvent();
                    break;
                case MouseButton.WheelUp or MouseButton.WheelDown when mb.Pressed:
                    int dir = mb.ButtonIndex == MouseButton.WheelUp ? 1 : -1;
                    if (!mb.CtrlPressed && Builder.WheelScalesAt(mb.Position)) Builder.NudgeScale(dir);
                    else Builder.Stage.Zoom(dir);
                    AcceptEvent();
                    break;
            }
        }
        else if (e is InputEventMouseMotion mm)
        {
            if (_orbiting) Builder.Stage.Orbit(mm.Relative);
            _hover = _orbiting ? null : DotAt(mm.Position);
            MouseDefaultCursorShape = _hover != null ? CursorShape.PointingHand : (_orbiting ? CursorShape.Drag : CursorShape.Arrow);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationMouseExit) _hover = null;
    }

    public override void _Draw()
    {
        if (Builder == null) return;
        var bp = Builder.Blueprint;
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)_time * 3.2f);
        foreach (var d in _dots)
        {
            bool sel = d.Slot == Builder.Selected, hov = d.Slot == _hover;
            bool missing = !d.Occupied && System.Array.IndexOf(Slots.Required, d.Slot) >= 0;
            var col = sel ? Ui.TurquoiseVif : (missing ? Ui.Rouge.Lightened(0.15f) : Ui.Turquoise);
            if (hov && !sel) col = col.Lightened(0.25f);
            DrawCircle(d.Pos, 9.5f, new Color(0.02f, 0.03f, 0.035f, 0.6f));
            if (sel) DrawArc(d.Pos, 12.5f + pulse * 2.5f, 0, Mathf.Tau, 40, new Color(col, 0.55f + 0.4f * pulse), 2f, true);
            DrawArc(d.Pos, 7f, 0, Mathf.Tau, 32, col, 1.8f, true);
            if (d.Occupied) DrawCircle(d.Pos, 3.8f, col);
        }
        // Étiquette de la pastille survolée.
        if (_hover != null)
        {
            Vector2? at = null;
            foreach (var d in _dots) if (d.Slot == _hover) { at = d.Pos; break; }
            if (at is { } p)
            {
                var def = bp?.Def(_hover);
                string text = Slots.Label(_hover) + (def != null ? " : " + def.DisplayName : " : libre");
                var font = GetThemeDefaultFont();
                var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, 14);
                var box = new Rect2(p + new Vector2(16, -12), size + new Vector2(16, 6));
                if (box.End.X > Size.X - 8) box.Position = new Vector2(p.X - 16 - box.Size.X, box.Position.Y);
                DrawStyleBox(Ui.Plat(new Color(0.04f, 0.043f, 0.047f, 0.95f), Ui.Bord, 3, 0), box);
                DrawString(font, box.Position + new Vector2(8, 18), text, HorizontalAlignment.Left, -1, 14, Ui.Os);
            }
        }
    }
}
