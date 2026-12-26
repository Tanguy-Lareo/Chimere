using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// Réglages à la souris sur la créature : anneaux d'orientation, vertèbres, yeux à glisser.
/// Pendant un geste, la créature est reconstruite sans fusion des raccords (plus rapide) ; la fusion
/// revient au relâchement.
/// </summary>
public partial class Builder
{
    public enum Geste { Aucun, Anneau, Vertebre, Yeux }

    public Geste EnCours { get; private set; }
    /// <summary>Axe de l'anneau (0 tangage, 1 lacet, 2 roulis) ou vertèbre en cours de réglage.</summary>
    public int Prise { get; private set; } = -1;

    Transform3D _cadre;          // repère figé au début du geste
    Quaternion _rotDepart;
    float _angleDepart, _angleSuivi, _vertebreDepart, _degresPrise;
    Vector2 _sourisDepart;
    bool _deFace, _bouge;
    Vector2? _sourisVoulue;
    bool _fin;

    // ------------------------------------------------------------------ anneaux
    public bool HasRings(string slot) =>
        slot != null && slot != Slots.Corps && Blueprint.Def(slot)?.Model != null && PartNodes(slot).Any();

    /// <summary>Repère des anneaux d'une pièce (colonnes normées, miroir conservé) et leur rayon en mètres.</summary>
    public bool RingFrame(string slot, out Transform3D frame, out float radius)
    {
        frame = Transform3D.Identity; radius = 0;
        if (!HasRings(slot)) return false;
        if (EnCours == Geste.Anneau) { frame = _cadre; radius = _rayon; return true; }
        var cam = Stage.Camera;
        // Des deux côtés d'une paire, celui qui fait face à la caméra.
        Node3D node = PartNodes(slot).OrderBy(n => n.GlobalPosition.DistanceSquaredTo(cam.GlobalPosition)).First();
        if (Slots.IsLeg(slot))
        {
            var leg = Creature.Legs.Concat(Creature.Arms).FirstOrDefault(l => l.Root == node);
            if (leg == null) return false;
            frame = new Transform3D(Creature.GlobalBasis * Basis.FromScale(new Vector3(leg.Mirror, 1, 1)), leg.Upper.GlobalPosition);
        }
        else if (slot is Slots.Cou or Slots.Tete)
            frame = new Transform3D(Normed(node.GlobalBasis) * new Basis(Blueprint.RotOf(slot).Inverse()), node.GlobalPosition);
        else
            frame = new Transform3D(Normed(((Node3D)node.GetParent()).GlobalBasis), node.GlobalPosition);

        float size = 0.05f;
        foreach (var m in SeamFuser.OwnMeshes(node)) size = Mathf.Max(size, (m.GlobalBasis * m.GetAabb().Size).Length() * 0.5f);
        float px = PixelsPerMetre(frame.Origin);
        radius = Mathf.Clamp(size * px * 0.8f, 52f, 118f) / px;
        _rayon = radius;
        return true;
    }
    float _rayon;

    static Basis Normed(Basis b) => new(b.Column0.Normalized(), b.Column1.Normalized(), b.Column2.Normalized());

    float PixelsPerMetre(Vector3 at)
    {
        var cam = Stage.Camera;
        return Mathf.Max(1f, cam.UnprojectPosition(at).DistanceTo(cam.UnprojectPosition(at + cam.GlobalBasis.X * 0.1f)) * 10f);
    }

    /// <summary>Point d'un anneau : l'angle tourne dans le sens d'une rotation positive autour de l'axe.</summary>
    public static Vector3 RingPoint(Transform3D f, float r, int axis, float a)
    {
        var u = f.Basis[(axis + 1) % 3]; var v = f.Basis[(axis + 2) % 3];
        return f.Origin + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r;
    }

    float? AngleSousSouris(int axis, Vector2 mouse)
    {
        var cam = Stage.Camera;
        var n = _cadre.Basis[axis];
        var from = cam.ProjectRayOrigin(mouse); var dir = cam.ProjectRayNormal(mouse);
        float d = dir.Dot(n);
        if (Mathf.Abs(d) < 0.05f) return null;
        var p = from + dir * ((_cadre.Origin - from).Dot(n) / d) - _cadre.Origin;
        return Mathf.Atan2(p.Dot(_cadre.Basis[(axis + 2) % 3]), p.Dot(_cadre.Basis[(axis + 1) % 3]));
    }

    public void BeginRing(int axis, float ringAngle, Vector2 mouse)
    {
        if (EnCours != Geste.Aucun || !RingFrame(Selected, out var f, out var r)) return;
        _cadre = f; _rayon = r;
        _rotDepart = Blueprint.RotOf(Selected);
        _angleDepart = _angleSuivi = SuitCercle(axis, ringAngle, mouse);
        Debut(Geste.Anneau, axis, mouse);
    }

    /// <summary>
    /// Le point saisi glisse le long de l'anneau vers la souris, de proche en proche : fiable même quand
    /// l'anneau est vu presque par la tranche, où ses deux moitiés se superposent à l'écran.
    /// </summary>
    float SuitCercle(int axis, float angle, Vector2 mouse)
    {
        var cam = Stage.Camera;
        for (int tour = 0; tour < 16; tour++)
        {
            float best = angle, bd = float.MaxValue;
            for (int i = -20; i <= 20; i++)
            {
                float a = angle + i * 0.02f;
                float d = cam.UnprojectPosition(RingPoint(_cadre, _rayon, axis, a)).DistanceTo(mouse) + Mathf.Abs(i) * 0.002f;
                if (d < bd) { bd = d; best = a; }
            }
            if (Mathf.Abs(best - angle) < 0.39f) return best;
            angle = best;
        }
        return angle;
    }

    void SuitAnneau(Vector2 mouse, bool fin)
    {
        _angleSuivi = SuitCercle(Prise, _angleSuivi, mouse);
        float deg = Mathf.Snapped(Mathf.RadToDeg(_angleSuivi - _angleDepart), fin ? 1f : 5f);
        if (Mathf.IsEqualApprox(deg, _degresPrise)) return;
        _degresPrise = deg;
        var axis = Prise == 0 ? Vector3.Right : Prise == 1 ? Vector3.Up : Vector3.Back;
        SetRotation(Selected, new Quaternion(axis, Mathf.DegToRad(deg)) * _rotDepart);
    }

    /// <summary>Angle ajouté par le geste en cours, pour l'étiquette.</summary>
    public float DegresPrise => _degresPrise;

    public void SetRotation(string slot, Quaternion q)
    {
        var e = new Basis(q.Normalized()).GetEuler() * (180f / Mathf.Pi);
        SetRotation(slot, new Vector3(Mathf.Snapped(e.X, 0.1f), Mathf.Snapped(e.Y, 0.1f), Mathf.Snapped(e.Z, 0.1f)));
    }

    /// <summary>Orientation d'une pièce : tangage, lacet, roulis en degrés.</summary>
    public void SetRotation(string slot, Vector3 degrees)
    {
        if (slot == null || slot == Slots.Corps || !Blueprint.Parts.TryGetValue(slot, out var entry) || entry.Rot == degrees) return;
        Change("rotation:" + slot, () => entry.Rot = degrees);
    }

    // ------------------------------------------------------------------ colonne
    /// <summary>Position monde d'une vertèbre ; SpineCurve.Count = bout de la colonne.</summary>
    public Vector3? SpinePoint(int i) =>
        Creature?.Spine != null && Creature.Parts.TryGetValue(Slots.Corps, out var body) ? body.GlobalTransform * Creature.Spine.JointPoint(i) : null;

    public Vector3? SpineAlong(float t) =>
        Creature?.Spine != null && Creature.Parts.TryGetValue(Slots.Corps, out var body) ? body.GlobalTransform * Creature.Spine.PointAt(t) : null;

    /// <summary>Tire la poignée placée au bout du segment i : la vertèbre i plie, tout l'avant suit.</summary>
    public void BeginSpine(int i, Vector2 mouse)
    {
        if (EnCours != Geste.Aucun || SpinePoint(i) is not { } pivot) return;
        _cadre = new Transform3D(Normed(Creature.Parts[Slots.Corps].GlobalBasis), pivot);
        var cam = Stage.Camera;
        _deFace = Mathf.Abs((pivot - cam.GlobalPosition).Normalized().Dot(_cadre.Basis.X)) < 0.35f;
        _angleDepart = AngleSousSouris(0, mouse) ?? 0f;
        _vertebreDepart = Blueprint.Spine[i];
        Debut(Geste.Vertebre, i, mouse);
    }

    void SuitVertebre(Vector2 mouse, bool fin)
    {
        // Vue de face ou de dos : monter la souris redresse. De profil : la poignée suit la souris.
        float d = _deFace
            ? (_sourisDepart.Y - mouse.Y) * 0.3f
            : -Mathf.RadToDeg(Mathf.Wrap((AngleSousSouris(0, mouse) ?? _angleDepart) - _angleDepart, -Mathf.Pi, Mathf.Pi));
        float deg = Mathf.Snapped(_vertebreDepart + d, fin ? 0.5f : 2f);
        SetSpine(Prise, deg);
    }

    public void SetSpine(int i, float degrees)
    {
        degrees = Mathf.Clamp(degrees, -CreatureBlueprint.SpineLimit, CreatureBlueprint.SpineLimit);
        if (i < 0 || i >= Blueprint.Spine.Length || Mathf.IsEqualApprox(Blueprint.Spine[i], degrees)) return;
        Change("colonne:" + i, () => Blueprint.Spine[i] = degrees);
    }

    public void StraightSpine() => Change(null, () => Array.Clear(Blueprint.Spine));

    public void ArchSpine() => Change(null, () => Blueprint.Spine = new[] { 12f, -18f, -18f, 10f });

    /// <summary>Met le corps debout. S'il reste des pattes arrière posées, les membres avant sont portés.</summary>
    public void StandUp()
    {
        bool lift = Blueprint.IsGrounded(Slots.Avant) && Blueprint.IsGrounded(Slots.Arriere);
        Change(null, () =>
        {
            // Le corps du chimpanzé penche déjà : on ne rajoute que ce qui manque pour être dressé.
            float need = Mathf.Clamp(80f - Mathf.RadToDeg(Creature?.Spine?.Tilt ?? 0f), 10f, 90f);
            Blueprint.Spine = new[] { need * 0.33f, need * 0.31f, need * 0.23f, need * 0.13f }.Select(a => Mathf.Snapped(a, 0.5f)).ToArray();
            if (lift) Blueprint.Parts[Slots.Avant].Grounded = false;
        });
        if (lift) Toast("Corps dressé : les membres avant ne touchent plus le sol.");
    }

    // ------------------------------------------------------------------ yeux libres
    /// <summary>Point de la créature sous la souris où des yeux peuvent se poser.</summary>
    (string host, Vector3 pos)? EyeSpot(Vector2 mouse)
    {
        var cam = Stage.Camera;
        var from = cam.ProjectRayOrigin(mouse); var dir = cam.ProjectRayNormal(mouse);
        (string, Vector3)? best = null; float bd = float.MaxValue;
        foreach (var slot in CreatureBlueprint.EyeHosts)
        {
            if (!Creature.Parts.TryGetValue(slot, out var host)) continue;
            var inv = host.GlobalTransform.AffineInverse();
            var lf = inv * from; var ld = (inv.Basis * dir).Normalized();
            if (Surface.Ray(host, lf, ld) is not { } t) continue;
            var p = lf + ld * t;
            float d = (host.GlobalTransform * p).DistanceTo(from);
            if (d >= bd) continue;
            bd = d;
            if (slot == Slots.Corps) p = Creature.Spine.Undeform(p);
            p.X = Mathf.Abs(p.X) < 0.022f ? 0f : Mathf.Abs(p.X);   // près de l'axe : un seul œil, au milieu
            best = (slot, p);
        }
        return best;
    }

    public void BeginEyes(Vector2 mouse)
    {
        if (EnCours != Geste.Aucun || Blueprint.Def(Slots.Yeux) == null) return;
        Debut(Geste.Yeux, -1, mouse);
    }

    public void MoveEyes(Vector2 mouse) { if (EyeSpot(mouse) is { } s) SetEyes(s.host, s.pos); }

    public void SetEyes(string host, Vector3 pos)
    {
        if (!Blueprint.Parts.TryGetValue(Slots.Yeux, out var e) || (e.Host == host && e.Pos.IsEqualApprox(pos))) return;
        Change("yeux", () => { e.Host = host; e.Pos = pos; });
    }

    /// <summary>Retour à l'emplacement d'origine : orbites de la tête, orientation neutre.</summary>
    public void ResetPose(string slot)
    {
        if (slot == Slots.Corps) { StraightSpine(); return; }
        if (slot == null || !Blueprint.Parts.TryGetValue(slot, out var e)) return;
        Change(null, () => { e.Rot = Vector3.Zero; if (Blueprint.Def(Slots.Tete) != null) e.Host = ""; });
    }

    // ------------------------------------------------------------------ geste
    void Debut(Geste g, int prise, Vector2 mouse)
    {
        EnCours = g; Prise = prise; _sourisDepart = mouse; _sourisVoulue = null; _degresPrise = 0; _bouge = false; _lastOp = null;
    }

    /// <summary>La souris a bougé : appliqué une seule fois par image, dans _Process.</summary>
    public void Drag(Vector2 mouse, bool fine) { if (EnCours != Geste.Aucun) { _sourisVoulue = mouse; _fin = fine; } }

    public void EndDrag()
    {
        if (EnCours == Geste.Aucun) return;
        ApplyDrag();
        bool rebuild = _bouge;
        EnCours = Geste.Aucun; Prise = -1;
        if (rebuild) { Rebuild(false); RefreshAll(); }   // version finale, raccords fondus
    }

    void ApplyDrag()
    {
        if (_sourisVoulue is not { } m) return;
        _sourisVoulue = null;
        if (EnCours == Geste.Anneau) SuitAnneau(m, _fin);
        else if (EnCours == Geste.Vertebre) SuitVertebre(m, _fin);
        else if (EnCours == Geste.Yeux && (_bouge || m.DistanceTo(_sourisDepart) > 5f)) MoveEyes(m);
    }

    // ------------------------------------------------------------------ panneau
    HBoxContainer _poseBox;
    Label _poseHint;
    Button _poseReset;
    readonly List<Button> _spineButtons = new();

    void BuildPosePanel(VBoxContainer box)
    {
        _poseHint = Wrapped("", Ui.OsTerne);
        box.AddChild(_poseHint);
        _poseBox = new HBoxContainer();
        _poseBox.AddThemeConstantOverride("separation", 5);
        void Add(string text, string tip, Action act)
        {
            var b = Ui.Bouton_(text, 13);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.TooltipText = tip;
            b.Pressed += act;
            _poseBox.AddChild(b);
            _spineButtons.Add(b);
        }
        Add("Voûté", "Arrondit le dos", ArchSpine);
        Add("Droit", "Colonne d'origine", StraightSpine);
        Add("Dressé", "Met le corps debout sur ses pattes arrière", StandUp);
        _poseReset = Ui.Bouton_("Remettre droit", 13);
        _poseReset.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _poseReset.Pressed += () => ResetPose(Selected);
        _poseBox.AddChild(_poseReset);
        box.AddChild(_poseBox);
    }

    void RefreshPose()
    {
        bool body = Selected == Slots.Corps;
        PartEntry entry = null;
        bool part = Selected != null && !body && Blueprint.Parts.TryGetValue(Selected, out entry) && HasRings(Selected);
        bool eyes = part && Selected == Slots.Yeux;
        _poseHint.Visible = body || eyes;
        _poseHint.Text = body ? "Tire les vertèbres sur la créature pour plier ou redresser le corps." : "Glisse un œil sur la tête, le cou ou le corps. Au milieu : un œil unique.";
        foreach (var b in _spineButtons) b.Visible = body;
        bool moved = part && (entry.Rot != Vector3.Zero || entry.Host != "");
        _poseReset.Visible = moved;
        _poseReset.Text = eyes && entry.Host != "" && Blueprint.Def(Slots.Tete) != null ? "Remettre dans les orbites" : "Remettre droit";
        _poseBox.Visible = body || moved;
    }
}
