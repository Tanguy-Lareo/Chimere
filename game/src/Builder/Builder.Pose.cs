using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// Réglages à la souris sur la créature : anneaux d'orientation, vertèbres, détails à glisser.
/// Pendant un geste, la créature est reconstruite sans fusion des raccords (plus rapide) ; la fusion
/// revient au relâchement.
/// </summary>
public partial class Builder
{
    public enum Geste { Aucun, Anneau, Vertebre, Detail }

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
            var leg = Creature.Legs.Concat(Creature.Arms).Concat(Creature.Fins).FirstOrDefault(l => l.Root == node);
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

    /// <summary>Met le corps debout sur sa paire de pattes la plus en arrière ; celles de devant et du milieu sont portées.</summary>
    public void StandUp()
    {
        var portes = Slots.Membres.Where(Blueprint.IsGrounded).SkipLast(1).ToList();
        Change(null, () =>
        {
            // Le corps du chimpanzé penche déjà : on ne rajoute que ce qui manque pour être dressé.
            float need = Mathf.Clamp(80f - Mathf.RadToDeg(Creature?.Spine?.Tilt ?? 0f), 10f, 90f);
            Blueprint.Spine = new[] { need * 0.33f, need * 0.31f, need * 0.23f, need * 0.13f }.Select(a => Mathf.Snapped(a, 0.5f)).ToArray();
            foreach (var s in portes) Blueprint.Parts[s].Grounded = false;
        });
        if (portes.Count > 0) Toast(portes.Contains(Slots.Milieu) ? "Corps dressé : seules les pattes arrière touchent encore le sol." : "Corps dressé : les membres avant ne touchent plus le sol.");
    }

    // ------------------------------------------------------------------ détails posés librement
    static readonly string[] DetailHosts = Slots.All.Where(k => !Slots.IsDetail(k)).ToArray();

    /// <summary>Point de la créature sous la souris où un détail peut se poser.</summary>
    public (string host, Vector3 pos)? DetailSpot(Vector2 mouse)
    {
        var cam = Stage.Camera;
        return DetailSpot(cam.ProjectRayOrigin(mouse), cam.ProjectRayNormal(mouse));
    }

    (string host, Vector3 pos)? DetailSpot(Vector3 from, Vector3 dir)
    {
        (string, Vector3)? best = null; float bd = float.MaxValue;
        foreach (var slot in DetailHosts)
            foreach (var node in PartNodes(slot))
            {
                if (Surface.Ray(node, from, dir) is not { } hit || hit.distance >= bd) continue;
                bd = hit.distance;
                var p = slot == Slots.Corps ? Creature.Spine.Undeform(hit.rest) : hit.rest;
                // Près de l'axe du corps : un seul exemplaire, au milieu. Sur un membre, toujours la paire.
                if (!Slots.IsLeg(slot) && !Slots.IsFoot(slot)) p.X = Mathf.Abs(p.X) < 0.022f ? 0f : Mathf.Max(Mathf.Abs(p.X), 0.0145f);
                best = (slot, p);
            }
        return best;
    }

    public void BeginDetail(Vector2 mouse)
    {
        if (EnCours != Geste.Aucun || !Slots.IsDetail(Selected) || Blueprint.Def(Selected) == null) return;
        Debut(Geste.Detail, -1, mouse);
    }

    void MoveDetail(Vector2 mouse) { if (DetailSpot(mouse) is { } s) SetDetail(Selected, s.host, s.pos); }

    public void SetDetail(string key, string host, Vector3 pos)
    {
        if (!Slots.IsDetail(key) || !Blueprint.Parts.TryGetValue(key, out var e) || (e.Host == host && e.Pos.IsEqualApprox(pos))) return;
        Change("detail:" + key, () => { e.Host = host; e.Pos = pos; });
    }

    /// <summary>Ajoute un œil, une oreille, une corne ou un accessoire, sans toucher à ceux déjà posés.</summary>
    /// <param name="spot">Où le poser ; null : l'emplacement prévu par la tête, sinon une place libre voisine.</param>
    public string AddDetail(string id, (string host, Vector3 pos)? spot = null, PartEntry model = null, string copie = null)
    {
        var def = PartRegistry.Get(id);
        string slot = def == null ? null : Slots.Natural(def.Type);
        if (!Slots.IsDetail(slot)) return null;
        if (Blueprint.DetailCount >= Slots.MaxDetails) { Toast($"{Slots.MaxDetails} détails au maximum : retires-en un d'abord.", true); return null; }
        string key = Blueprint.FreeKey(slot);
        var entry = model?.Clone() ?? new PartEntry();
        entry.Id = id; entry.Host = "";
        // Le premier œil et la première oreille vont d'eux-mêmes à leur place sur la tête ; les cornes se posent au-dessus.
        bool natural = key != Slots.Accessoires && key == slot && def.Category != "corne" && Blueprint.Def(Slots.Tete) != null;
        // La première paire de cornes va à sa place sur le crâne : celle de son animal, ou en dedans des oreilles de celui-ci.
        if (spot == null && def.Category == "corne" && Blueprint.Def(Slots.Tete) is { Model: not null } tete && Blueprint.DetailKeys(Slots.Oreilles).All(k => Blueprint.Def(k)?.Category != "corne"))
            spot = (Slots.Tete, tete.Animal == def.Animal && def.Siege != Vector3.Zero ? def.Siege : def.Levre ? CreatureAssembler.SiegeSur(def, tete) : CreatureAssembler.SiegeCorne(tete));
        if (spot == null && !natural) spot = FreeSpot(slot);
        if (spot is { } s) { entry.Host = s.host; entry.Pos = s.pos; }
        Selected = key;
        Change(null, () => { Blueprint.Parts[key] = entry; if (copie != null) Blueprint.Peinture.Double(copie, key); });
        return key;
    }

    /// <summary>Copie le détail choisi, à côté de lui.</summary>
    public void DuplicateDetail()
    {
        if (!Slots.IsDetail(Selected) || !Blueprint.Parts.TryGetValue(Selected, out var e)) return;
        AddDetail(e.Id, FreeSpot(Slots.Base(Selected), Selected), e, Selected);
    }

    /// <summary>Place libre pour un détail de plus : près de « near » s'il est donné, sinon sur la tête ou l'échine.</summary>
    (string host, Vector3 pos) FreeSpot(string slot, string near = null)
    {
        var down = Vector3.Down;
        var taken = Creature.Anchors.Where(a => a.Occupied && Slots.IsDetail(a.Slot)).SelectMany(a => new[] { a.Node, a.MirrorNode }).Where(n => n != null).Select(n => n.GlobalPosition).ToList();
        bool Free(Vector3 w, float gap) => taken.All(t => t.DistanceTo(w) > gap);
        var head = Creature.Parts.GetValueOrDefault(Slots.Tete);
        string host = slot != Slots.Accessoires && head != null ? Slots.Tete : Slots.Corps;
        Vector3? around = null;
        if (near != null && Creature.Parts.TryGetValue(near, out var node))
        {
            string h = Blueprint.HostOf(near) ?? Slots.Tete;
            if (Creature.Parts.TryGetValue(h, out var piece) && !Slots.IsLeg(h) && !Slots.IsFoot(h)) { host = h; around = piece.GlobalTransform.AffineInverse() * node.GlobalPosition; }
            else return (h, Blueprint.Parts[near].Pos + new Vector3(0, -0.09f, 0));
        }
        if (host == Slots.Tete || around != null)
        {
            var piece = Creature.Parts[host];
            var skin = Surface.Triangles(piece);
            var anchor = piece.FindChild($"Anchor_{(slot == Slots.Yeux ? Slots.Yeux : Slots.Oreilles)}_L", true, false) as Node3D;
            var c = around ?? anchor?.Position ?? new Vector3(0.05f, 0.08f, 0.05f);
            for (float r = 0.07f; r < 0.6f; r += 0.05f)
                foreach (var d in new[] { new Vector3(0, 0, 1), new Vector3(0, 1, 0.3f), new Vector3(0, 0, -1), new Vector3(0, -1, 0), new Vector3(-1, 0, 0.4f) })
                {
                    var p = Surface.Closest(skin, c + d.Normalized() * r).point;
                    if (!Free(piece.GlobalTransform * p, 0.055f)) continue;
                    p.X = Mathf.Abs(p.X) < 0.022f ? 0f : Mathf.Abs(p.X);
                    return (host, host == Slots.Corps ? Creature.Spine.Undeform(p) : p);
                }
        }
        // Échine : une rangée au milieu du dos, de l'avant vers l'arrière, sur ce qui dépasse le plus (bosse comprise).
        var body = Creature.Parts[Slots.Corps];
        for (float t = 0.92f; t > 0.02f; t -= 0.10f)
        {
            var top = body.GlobalTransform * Creature.Spine.PointAt(t);
            var hit = DetailSpot(top + Vector3.Up * 5f, down);
            if (hit is not { } s || !Creature.Parts.TryGetValue(s.host, out var on)) continue;
            var w = on.GlobalTransform * (s.host == Slots.Corps ? Creature.Spine.Deform(s.pos) : s.pos);
            if (Free(w, 0.085f)) return s;
        }
        return (Slots.Corps, new Vector3(0.2f, 0.1f, 0.5f));
    }

    /// <summary>Lâche une pièce de la liste sur la vue : un détail se pose sous la souris, une autre pièce se clipse.</summary>
    public void DropPart(string id, Vector2 mouse)
    {
        var def = PartRegistry.Get(id);
        if (def == null) return;
        if (Slots.IsDetail(Slots.Natural(def.Type))) { if (DetailSpot(mouse) is { } s) AddDetail(id, s); return; }
        string slot = Selected != null && def.Accepts(Selected) ? Selected : Slots.Natural(def.Type);
        Selected = slot;
        PlacePart(slot, id);
    }

    /// <summary>Retour à l'emplacement d'origine : place prévue sur la tête, orientation neutre.</summary>
    public void ResetPose(string slot)
    {
        if (slot == Slots.Corps) { StraightSpine(); return; }
        if (slot == null || !Blueprint.Parts.TryGetValue(slot, out var e)) return;
        Change(null, () => { e.Rot = Vector3.Zero; if (HasHome(slot)) e.Host = ""; });
    }

    /// <summary>Vrai si la tête prévoit un emplacement pour ce détail (premier œil, première oreille).</summary>
    bool HasHome(string key) => key is Slots.Yeux or Slots.Oreilles && Blueprint.Def(Slots.Tete) != null && Blueprint.Def(key)?.Category != "corne";

    // ------------------------------------------------------------------ geste
    void Debut(Geste g, int prise, Vector2 mouse)
    {
        EnCours = g; Prise = prise; _sourisDepart = mouse; _sourisVoulue = null; _degresPrise = 0; _bouge = false; _lastOp = null;
        if (!Blueprint.Peinture.Vide) Apercu.Modele = Toile;   // les pièces nues gardent leur peinture pendant le geste
    }

    /// <summary>La souris a bougé : appliqué une seule fois par image, dans _Process.</summary>
    public void Drag(Vector2 mouse, bool fine) { if (EnCours != Geste.Aucun) { _sourisVoulue = mouse; _fin = fine; } }

    public void EndDrag()
    {
        if (EnCours == Geste.Aucun) return;
        ApplyDrag();
        bool rebuild = _bouge;
        EnCours = Geste.Aucun; Prise = -1; Apercu.Modele = null;
        if (rebuild) { Rebuild(false); RefreshAll(); }   // version finale, raccords fondus
    }

    void ApplyDrag()
    {
        if (_sourisVoulue is not { } m) return;
        _sourisVoulue = null;
        if (EnCours == Geste.Anneau) SuitAnneau(m, _fin);
        else if (EnCours == Geste.Vertebre) SuitVertebre(m, _fin);
        else if (EnCours == Geste.Detail && (_bouge || m.DistanceTo(_sourisDepart) > 5f)) MoveDetail(m);
    }

    // ------------------------------------------------------------------ panneau
    HBoxContainer _poseBox;
    Label _poseHint;
    Button _poseReset, _duplicate;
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
        bool detail = Slots.IsDetail(Selected);
        _poseHint.Visible = body || detail;
        _poseHint.Text = body ? "Tire les vertèbres sur la créature pour plier ou redresser le corps."
            : "Clic : ajouter. Glisser : poser où tu veux.";
        foreach (var b in _spineButtons) b.Visible = body;
        bool home = detail && part && HasHome(Selected) && entry.Host != "";
        bool moved = part && (entry.Rot != Vector3.Zero || home);
        _poseReset.Visible = moved;
        _poseReset.Text = home ? "Remettre en place" : "Remettre droit";
        _duplicate.Visible = detail && part;
        _poseBox.Visible = body || moved;
    }
}
