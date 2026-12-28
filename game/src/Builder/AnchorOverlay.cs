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
    string _hover; Vector2 _sousSouris;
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
        if (Builder is { ModePeinture: true }) return;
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
        for (int guard = 0; guard < 4 && !Slots.IsDetail(slot); guard++)
        {
            bool clash = false;
            foreach (var d in _dots) if (d.Pos.DistanceTo(p) < 22f) { clash = true; break; }
            if (!clash) break;
            p += new Vector2(0, -26f);
        }
        _dots.Add(new Dot { Slot = slot, Pos = p, Occupied = occupied });
    }

    string DotAt(Vector2 pos, float reach = 15f)
    {
        string best = null; float bd = reach;
        foreach (var d in _dots)
        {
            float dist = d.Pos.DistanceTo(pos);
            if (dist < bd) { bd = dist; best = d.Slot; }
        }
        return best;
    }

    // ------------------------------------------------------------------ poignées de réglage
    static readonly Color[] RingColors = { new(0.88f, 0.47f, 0.32f), new(0.60f, 0.78f, 0.42f), new(0.45f, 0.64f, 0.92f) };
    static readonly string[] RingNames = { "Incliner", "Tourner", "Pencher" };
    const int RingSteps = 56;
    int _hoverRing = -1, _hoverSpine = -1;

    /// <summary>Anneau sous la souris (axe, angle du point touché), ou -1.</summary>
    public (int axis, float angle) RingAt(Vector2 pos)
    {
        if (!Builder.RingFrame(Builder.Selected, out var f, out var r)) return (-1, 0);
        var cam = Builder.Stage.Camera;
        int best = -1; float ba = 0, bd = 9f;
        for (int axis = 0; axis < 3; axis++)
            for (int i = 0; i < RingSteps; i++)
            {
                float a = Mathf.Tau * i / RingSteps, b = Mathf.Tau * (i + 1) / RingSteps;
                var p = Builder.RingPoint(f, r, axis, a);
                var q = Geometry2D.GetClosestPointToSegment(pos, cam.UnprojectPosition(p), cam.UnprojectPosition(Builder.RingPoint(f, r, axis, b)));
                float d = q.DistanceTo(pos) + (IsBack(p, f.Origin, r, cam) ? 3f : 0f);
                if (d < bd) { bd = d; best = axis; ba = (a + b) * 0.5f; }
            }
        return (best, ba);
    }

    static bool IsBack(Vector3 p, Vector3 centre, float r, Camera3D cam) => (p - centre).Dot(cam.GlobalPosition - centre) < -0.05f * r;

    /// <summary>Position écran de la poignée qui plie la vertèbre i.</summary>
    public Vector2? SpineHandle(int i) =>
        Builder.SpinePoint(i + 1) is { } w && !Builder.Stage.Camera.IsPositionBehind(w) ? Builder.Stage.Camera.UnprojectPosition(w) : null;

    int SpineAt(Vector2 pos)
    {
        if (Builder.Selected != Slots.Corps) return -1;
        int best = -1; float bd = 15f;
        for (int i = 0; i < CreatureBlueprint.SpineJoints; i++)
            if (SpineHandle(i) is { } p && p.DistanceTo(pos) < bd) { bd = p.DistanceTo(pos); best = i; }
        return best;
    }

    /// <summary>Clic gauche : poignée de réglage d'abord, sinon choix d'une pièce (un détail se saisit aussitôt).</summary>
    void Press(Vector2 pos)
    {
        int s = SpineAt(pos);
        if (s >= 0) { Builder.BeginSpine(s, pos); return; }
        var (axis, angle) = RingAt(pos);
        string dot = DotAt(pos, axis >= 0 ? 7f : 15f);
        if (axis >= 0 && dot == null) { Builder.BeginRing(axis, angle, pos); return; }
        Builder.SelectSlot(dot ?? Builder.PickPart(pos));
        Builder.BeginDetail(pos);
    }

    void DrawSpine()
    {
        if (Builder.Selected != Slots.Corps) return;
        var cam = Builder.Stage.Camera;
        var pts = new List<Vector2>();
        for (int i = 0; i <= 28; i++) if (Builder.SpineAlong(i / 28f) is { } w) pts.Add(cam.UnprojectPosition(w));
        if (pts.Count < 2) return;
        DrawPolyline(pts.ToArray(), new Color(0.02f, 0.03f, 0.035f, 0.7f), 7f, true);
        DrawPolyline(pts.ToArray(), new Color(Ui.Os, 0.9f), 3f, true);
        for (int i = 0; i < CreatureBlueprint.SpineJoints; i++)
        {
            if (SpineHandle(i) is not { } p) continue;
            bool held = Builder.EnCours == Builder.Geste.Vertebre && Builder.Prise == i, on = held || _hoverSpine == i;
            DrawCircle(p, on ? 12f : 10f, new Color(0.02f, 0.03f, 0.035f, 0.85f));
            DrawCircle(p, on ? 9f : 7f, held ? Ui.TurquoiseVif : on ? Colors.White : Ui.Os);
            if (on) Tag(p, $"Vertèbre {i + 1} : {Signed(Builder.Blueprint.Spine[i])}");
        }
    }

    void DrawRings()
    {
        if (Builder.EnCours is Builder.Geste.Detail or Builder.Geste.Vertebre || !Builder.RingFrame(Builder.Selected, out var f, out var r)) return;
        var cam = Builder.Stage.Camera;
        bool held = Builder.EnCours == Builder.Geste.Anneau;
        for (int axis = 0; axis < 3; axis++)
        {
            bool on = held ? Builder.Prise == axis : _hoverRing == axis;
            var col = on ? RingColors[axis].Lightened(0.35f) : RingColors[axis];
            float fade = held && !on ? 0.25f : 1f;
            for (int i = 0; i < RingSteps; i++)
            {
                var a = Builder.RingPoint(f, r, axis, Mathf.Tau * i / RingSteps);
                var b = Builder.RingPoint(f, r, axis, Mathf.Tau * (i + 1) / RingSteps);
                bool back = IsBack((a + b) * 0.5f, f.Origin, r, cam);
                Vector2 pa = cam.UnprojectPosition(a), pb = cam.UnprojectPosition(b);
                if (!back) DrawLine(pa, pb, new Color(0.02f, 0.03f, 0.035f, 0.5f * fade), on ? 7f : 5f, true);
                DrawLine(pa, pb, new Color(col, (back ? 0.28f : 0.95f) * fade), on ? 4f : 2.4f, true);
            }
        }
        int named = held ? Builder.Prise : _hoverRing;
        if (named >= 0) Tag(cam.UnprojectPosition(f.Origin) + new Vector2(0, -r * PxAt(f.Origin) - 14), held ? $"{RingNames[named]} {Signed(Builder.DegresPrise)}" : RingNames[named]);
    }

    float PxAt(Vector3 w)
    {
        var cam = Builder.Stage.Camera;
        return cam.UnprojectPosition(w).DistanceTo(cam.UnprojectPosition(w + cam.GlobalBasis.X * 0.1f)) * 10f;
    }

    static string Signed(float d) => (d > 0 ? "+" : "") + Ui.Nombre(d) + "°";

    void Tag(Vector2 p, string text)
    {
        var font = GetThemeDefaultFont();
        var size = font.GetStringSize(text, HorizontalAlignment.Left, -1, 14);
        var box = new Rect2(p + new Vector2(16, -12), size + new Vector2(16, 6));
        if (box.End.X > Size.X - 8) box.Position = new Vector2(p.X - 16 - box.Size.X, box.Position.Y);
        DrawStyleBox(Ui.Plat(new Color(0.04f, 0.043f, 0.047f, 0.95f), Ui.Bord, 3, 0), box);
        DrawString(font, box.Position + new Vector2(8, 18), text, HorizontalAlignment.Left, -1, 14, Ui.Os);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (Builder == null) return;
        if (Builder.ModePeinture) { Peint(e); return; }
        if (e is InputEventMouseButton mb)
        {
            switch (mb.ButtonIndex)
            {
                case MouseButton.Left when mb.Pressed:
                    Press(mb.Position);
                    AcceptEvent();
                    break;
                case MouseButton.Left:
                    Builder.EndDrag();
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
            else if (Builder.EnCours != Builder.Geste.Aucun) { Builder.Drag(mm.Position, mm.ShiftPressed); _hover = null; return; }
            _hoverSpine = _orbiting ? -1 : SpineAt(mm.Position);
            _hoverRing = _orbiting || _hoverSpine >= 0 ? -1 : RingAt(mm.Position).axis;
            _hover = _orbiting || _hoverSpine >= 0 ? null : DotAt(mm.Position, _hoverRing >= 0 ? 7f : 15f);
            if (_hover != null) _hoverRing = -1;
            // Sans pastille sous la souris : la pièce elle-même se nomme, un clic la choisit.
            _sousSouris = mm.Position; if (_hover == null && !_orbiting && _hoverSpine < 0 && _hoverRing < 0) _hover = Builder.PickPart(mm.Position);
            MouseDefaultCursorShape = _hover != null || _hoverRing >= 0 || _hoverSpine >= 0 ? CursorShape.PointingHand : (_orbiting ? CursorShape.Drag : CursorShape.Arrow);
        }
    }

    // ------------------------------------------------------------------ atelier de peinture
    /// <summary>Clic gauche : peindre (Alt : prélever la teinte). Clic droit : tourner. Molette : zoom, Maj ou Ctrl : taille du pinceau.</summary>
    void Peint(InputEvent e)
    {
        if (e is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Left) { if (mb.Pressed) { Builder.PeintSurvol(mb.Position); Builder.PeintDebut(mb.Position, mb.AltPressed); } else { Builder.PeintVers(mb.Position); Builder.PeintFin(); } }
            else if (mb.ButtonIndex is MouseButton.Right or MouseButton.Middle) { _orbiting = mb.Pressed; Builder.PeintSurvol(mb.Pressed ? null : mb.Position); }
            else if (mb.Pressed && mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { int d = mb.ButtonIndex == MouseButton.WheelUp ? 1 : -1; if (mb.ShiftPressed || mb.CtrlPressed) Builder.ChangeTaille(d); else Builder.Stage.Zoom(d); }
            AcceptEvent();
        }
        else if (e is InputEventMouseMotion mm)
        {
            if (_orbiting) Builder.Stage.Orbit(mm.Relative); else Builder.PeintSurvol(mm.Position);
            MouseDefaultCursorShape = _orbiting ? CursorShape.Drag : CursorShape.Cross;
        }
    }

    // ------------------------------------------------------------------ pièce glissée depuis la liste
    Vector2? _dropAt;
    bool _dropOk;

    public override bool _CanDropData(Vector2 at, Variant data)
    {
        var def = PartRegistry.Get(data.AsString());
        if (def == null || Builder.ModePeinture) return false;
        _dropAt = at;
        return _dropOk = !Slots.IsDetail(Slots.Natural(def.Type)) || Builder.DetailSpot(at) != null;
    }

    public override void _DropData(Vector2 at, Variant data) { _dropAt = null; Builder.DropPart(data.AsString(), at); }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd) _dropAt = null;
        if (what == NotificationMouseExit) { Builder?.PeintSurvol(null); _hover = null; _hoverRing = _hoverSpine = -1; }
    }

    public override void _Draw()
    {
        if (Builder == null || Builder.ModePeinture) return;
        var bp = Builder.Blueprint;
        float pulse = 0.5f + 0.5f * Mathf.Sin((float)_time * 3.2f);
        DrawRings();
        DrawSpine();
        if (_dropAt is { } dp)
        {
            var c = _dropOk ? Ui.TurquoiseVif : Ui.Rouge.Lightened(0.15f);
            DrawArc(dp, 13f, 0, Mathf.Tau, 36, new Color(0.02f, 0.03f, 0.035f, 0.7f), 5f, true);
            DrawArc(dp, 13f, 0, Mathf.Tau, 36, c, 2.4f, true);
            DrawCircle(dp, 2.6f, c);
        }
        if (Builder.EnCours != Builder.Geste.Aucun) return;   // pendant un geste, seule la poignée compte
        foreach (var d in _dots)
        {
            bool sel = d.Slot == Builder.Selected, hov = d.Slot == _hover;
            bool missing = !d.Occupied && System.Array.IndexOf(Slots.Required, d.Slot) >= 0;
            var col = sel ? Ui.TurquoiseVif : (missing ? Ui.Rouge.Lightened(0.15f) : Ui.Turquoise);
            if (hov && !sel) col = col.Lightened(0.25f);
            if (d.Occupied && !sel)
            {
                // Une pièce en place se clique directement : un simple point. Seuls les emplacements libres font un anneau.
                DrawCircle(d.Pos, hov ? 6f : 4.6f, new Color(0.02f, 0.03f, 0.035f, 0.6f));
                DrawCircle(d.Pos, hov ? 4.2f : Slots.IsDetail(d.Slot) ? 2.6f : 3.2f, col);
                continue;
            }
            DrawCircle(d.Pos, 9.5f, new Color(0.02f, 0.03f, 0.035f, 0.6f));
            if (sel) DrawArc(d.Pos, 12.5f + pulse * 2.5f, 0, Mathf.Tau, 40, new Color(col, 0.55f + 0.4f * pulse), 2f, true);
            DrawArc(d.Pos, 7f, 0, Mathf.Tau, 32, col, 1.8f, true);
            if (d.Occupied) DrawCircle(d.Pos, 3.8f, col);
        }
        // Étiquette de la pastille survolée.
        if (_hover != null)
        {
            Vector2? at = null;
            foreach (var d in _dots) if (d.Slot == _hover && (at == null || d.Pos.DistanceTo(_sousSouris) < at.Value.DistanceTo(_sousSouris))) at = d.Pos;
            if (at == null || at.Value.DistanceTo(_sousSouris) > 15f) at = _sousSouris;
            if (at is { } p)
            {
                var def = bp?.Def(_hover);
                string text = def != null ? def.DisplayName : Slots.Label(_hover) + " : libre";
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
