using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// Builder de créatures (spec §6) : état et actions. L'interface est construite dans Builder.Interface.cs.
/// Toutes les actions sont des méthodes publiques, pilotables par le scénario de capture (--shot=).
/// </summary>
public partial class Builder : Node3D, World.ISeMonte
{
    public const float ScaleStep = 0.05f;

    public CreatureBlueprint Blueprint { get; private set; }
    public Creature Creature { get; private set; }
    /// <summary>Slot sélectionné, ou null.</summary>
    public string Selected { get; private set; }
    public BuilderStage Stage { get; private set; }

    // Stats d'avant le dernier changement, pour afficher les écarts.
    readonly Dictionary<string, float> _prev = new();
    float _prevWeight, _prevPortance;
    string _lastOp;

    ShaderMaterial _highlight;
    readonly RandomNumberGenerator _rng = new();
    double _time;

    /// <summary>Teintes proposées : sombres, désaturées (teinte, saturation, valeur).</summary>
    public static readonly (string name, float h, float s, float v)[] Palette =
    {
        ("Terre", 0.07f, 0.36f, 0.33f), ("Os", 0.11f, 0.17f, 0.60f), ("Vase", 0.21f, 0.30f, 0.29f),
        ("Cendre", 0.60f, 0.03f, 0.40f), ("Rouille", 0.035f, 0.55f, 0.40f), ("Ardoise", 0.60f, 0.22f, 0.33f),
        ("Suie", 0.08f, 0.12f, 0.15f), ("Lichen", 0.38f, 0.20f, 0.36f),
    };

    /// <summary>L'atelier est complet.</summary>
    public bool Montee { get; private set; }

    public override void _Ready()
    {
        PartRegistry.EnsureLoaded(); LivingSkin.GardeToile = true;
        _rng.Randomize();
        Stage = new BuilderStage { Name = "Decor" };
        AddChild(Stage);
        BuildInterface();

        // Retour du monde : on reprend la créature en cours. Premier lancement : un animal pur.
        Blueprint = Session.Current?.Clone() ?? DefaultBlueprint();
        if (Blueprint.Def(Slots.Corps) == null && DefaultBlueprint().Parts.TryGetValue(Slots.Corps, out var body))
            Blueprint.Parts[Slots.Corps] = body;   // jamais de créature sans corps
        Rebuild(true);
        SnapshotPrevious();
        RefreshAll(); Pannes.Passe("atelier"); Montee = true;

        if (OS.GetCmdlineUserArgs().Contains("--essai-lignee")) { _ = EssaiLignee.Atelier(this); return; }
        if (OS.GetCmdlineUserArgs().Contains("--essai-pieces")) { _ = EssaiPieces.Atelier(this); return; }
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--essai-atelier"))) { _ = Dev.EssaiAtelier.Joue(this); return; }
        if (OS.GetCmdlineUserArgs().Contains("--essai-peinture")) { _ = EssaiPeinture.Atelier(this); return; }
        var shot = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shot="));
        var gestes = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--gestes="));
        if (gestes != null) AddChild(new BuilderShot { Builder = this, OutDir = gestes["--gestes=".Length..], Gestes = true });
        // Vitrine d'un animal : pièces en vignettes, sélection, aperçu pendant un geste. --vitrine=/dossier --creature=loup
        var vitrine = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vitrine="));
        if (vitrine != null) AddChild(new BuilderShot { Builder = this, OutDir = vitrine["--vitrine=".Length..], Vitrine = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--creature="))?[11..] ?? "loup" });
        if (shot != null) AddChild(new BuilderShot { Builder = this, OutDir = shot["--shot=".Length..] });
    }

    public override void _ExitTree() { AbandonneSoudure(); VideRebut(true); LivingSkin.GardeToile = false; Apercu.Modele = null; }

    static CreatureBlueprint DefaultBlueprint()
    {
        var animals = PartRegistry.Animals.ToList();
        if (animals.Count == 0) return new CreatureBlueprint();
        string a = animals.Contains("poney") ? "poney" : animals[0];
        var bp = CreatureBlueprint.Pure(a);
        bp.Name = Ui.Animal(a);
        return bp;
    }

    // ------------------------------------------------------------------ actions
    public void SelectSlot(string slot)
    {
        if (slot != null && Array.IndexOf(Slots.All, Slots.Base(slot)) < 0) slot = null;
        Selected = slot;
        ApplyHighlight();
        RefreshAll();
    }

    /// <summary>Clipse une pièce sur le slot sélectionné (remplace l'existante, garde son échelle).</summary>
    public void PlacePart(string id) => PlacePart(Selected, id);

    public void PlacePart(string slot, string id)
    {
        var def = PartRegistry.Get(id);
        if (slot == null || def == null || !def.Accepts(slot)) return;
        if (slot is Slots.Milieu or Slots.PiedMilieu && !PartRegistry.OuvreMilieu(Blueprint.Def(Slots.Corps))) { Toast("Ce corps n'a pas de place pour des pattes au milieu.", true); return; }
        if (Slots.IsDetail(slot) && !Blueprint.Parts.ContainsKey(slot)) { AddDetail(id); return; }
        Change(null, () =>
        {
            bool had = Blueprint.Parts.TryGetValue(slot, out var old);
            float scale = had ? old.Scale : 1f;
            // La nouvelle pièce reprend l'échelle, l'orientation et la place de l'ancienne.
            var entry = had ? old.Clone() : new PartEntry();
            entry.Id = id; entry.Scale = Mathf.Clamp(scale, def.MinScale, def.MaxScale);
            if (Slots.IsLeg(slot))
            {
                // Une jambe se pose au sol, un bras se porte ; la case « Posé au sol » permet de changer.
                bool sameKind = had && PartRegistry.Get(old.Id)?.Category == def.Category;
                entry.Grounded = sameKind ? old.Grounded : def.Category != "bras";
                // Un membre posé sur un emplacement vide vient avec son extrémité d'origine.
                string footSlot = Slots.FootOf(slot);
                if (def.Nageoire) Blueprint.Parts.Remove(footSlot);
                else if ((!had || PartRegistry.Get(old.Id) is { Nageoire: true }) && !Blueprint.Parts.ContainsKey(footSlot) && CreatureBlueprint.NaturalFoot(def) is { } foot)
                    Blueprint.Parts[footSlot] = new PartEntry { Id = foot.Id, Scale = 1f };
            }
            Blueprint.Parts[slot] = entry;
        });
    }

    /// <summary>Case « Posé au sol » d'une paire de membres (slot de membre ou de son extrémité).</summary>
    public void SetGrounded(string slot, bool grounded)
    {
        if (slot != null && Slots.IsFoot(slot)) slot = Slots.LegOf(slot);
        if (slot == null || !Slots.IsLeg(slot) || !Blueprint.Parts.TryGetValue(slot, out var entry) || entry.Grounded == grounded) return;
        Change(null, () => entry.Grounded = grounded);
    }

    public bool CanRemove(string slot) => slot != null && slot != Slots.Corps && Blueprint.Parts.ContainsKey(slot);

    public void RemovePart(string slot)
    {
        if (!CanRemove(slot)) return;
        // Un détail retiré laisse la main au suivant de sa catégorie.
        if (Selected == slot && Slots.IsDetail(slot)) Selected = Blueprint.DetailKeys(Slots.Base(slot)).FirstOrDefault(k => k != slot) ?? Slots.Base(slot);
        Change(null, () =>
        {
            Blueprint.Parts.Remove(slot);
            // Un détail retiré emporte sa peinture ; une pièce du corps la laisse en attente de la suivante.
            if (Slots.IsDetail(slot)) Blueprint.Peinture.Oublie(slot);
            if (Slots.IsLeg(slot)) Blueprint.Parts.Remove(Slots.FootOf(slot));
        });
    }

    /// <summary>Échelle de la pièce du slot sélectionné, bornée par sa fiche et arrondie au pas de 5 %.</summary>
    public void SetScale(float scale)
    {
        if (Selected == null || Blueprint.Def(Selected) is not { } def || !Blueprint.Parts.TryGetValue(Selected, out var entry)) return;
        scale = Mathf.Clamp(Mathf.Snapped(scale, ScaleStep), def.MinScale, def.MaxScale);
        if (Mathf.IsEqualApprox(scale, entry.Scale)) return;
        Change("echelle:" + Selected, () => entry.Scale = scale);
    }

    public void NudgeScale(int steps) => Cran(steps);

    /// <summary>Un cran de molette : 7 % de la taille actuelle, pour gonfler ou réduire aussi vite à toutes les échelles.</summary>
    void Cran(int steps)
    {
        float s = Blueprint.ScaleOf(Selected);
        SetScale(s + Mathf.Sign(steps) * Mathf.Max(ScaleStep, Mathf.Snapped(s * 0.07f, ScaleStep)) * Mathf.Abs(steps));
    }

    public void SetTint(float h, float s, float v)
    {
        Note("teinte");
        Blueprint.Hue = h; Blueprint.Saturation = s; Blueprint.Value = v;
        ApplySkin();
    }

    public void SetTint(int paletteIndex)
    {
        var p = Palette[Mathf.Clamp(paletteIndex, 0, Palette.Length - 1)];
        SetTint(p.h, p.s, p.v);
    }

    public void SetSkin(string skin)
    {
        Note("peau");
        Blueprint.Skin = CreatureAssembler.NormalizeSkin(skin);
        // Choisir une peau applique sa teinte naturelle ; la palette permet ensuite de la changer.
        (Blueprint.Hue, Blueprint.Saturation, Blueprint.Value) = CreatureAssembler.SkinTint(skin);
        ApplySkin();
    }

    void ApplySkin()
    {
        if (Creature != null)
        {
            CreatureAssembler.ApplySkin(Creature.SkinMaterial, Blueprint);
            if (_highlight != null) CreatureAssembler.ApplySkin(_highlight, Blueprint);
        }
        RefreshBottom();
    }

    public void Rename(string name) { Blueprint.Name = name; RefreshBottom(); }

    public void LoadPure(string animal)
    {
        if (L != null)
        {
            if (!Naissance) return;
            string nom = Blueprint.Name; var a = L.Ancetre(animal); a.Name = nom; SetBlueprint(a); return;
        }
        var bp = CreatureBlueprint.Pure(animal);
        bp.Name = Ui.Animal(animal);
        SetBlueprint(bp);
    }

    public void RandomChimera(ulong? seed = null)
    {
        if (seed is { } s) _rng.Seed = s;
        if (PartRegistry.All.Count == 0) return;
        var bp = CreatureBlueprint.Random(_rng);
        // Teinte : on reste dans la palette sombre plutôt qu'une teinte quelconque.
        var p = Palette[_rng.Randi() % Palette.Length];
        bp.Hue = p.h; bp.Saturation = p.s; bp.Value = p.v;
        SetBlueprint(bp);
    }

    /// <summary>Remplace toute la créature (préréglage, hasard, chargement).</summary>
    public void SetBlueprint(CreatureBlueprint bp)
    {
        // Le détail numéroté qui était choisi n'existe peut-être pas dans la nouvelle créature.
        if (Selected != null && !bp.Parts.ContainsKey(Selected)) Selected = Slots.Base(Selected);
        _nomSaisi = false;
        Change(null, () => Blueprint = bp);
        SnapshotPrevious(); RefreshRight();   // une autre bête, pas une autre pièce : aucun écart à lire
    }

    public bool SaveCurrent()
    {
        if (string.IsNullOrWhiteSpace(Blueprint.Name)) Blueprint.Name = "Chimère";
        var err = Blueprint.Save();
        Toast(err == Error.Ok ? $"« {Blueprint.Name} » sauvegardée." : $"Échec de la sauvegarde ({err}).", err != Error.Ok);
        RefreshBottom();
        return err == Error.Ok;
    }

    public bool LoadFrom(string path)
    {
        var bp = CreatureBlueprint.Load(path);
        if (bp == null) { Toast("Sauvegarde illisible.", true); return false; }
        if (bp.Def(Slots.Corps) == null)
        {
            Toast("Sauvegarde sans corps valide : ignorée.", true);
            return false;
        }
        SetBlueprint(bp);
        var missing = bp.Missing();
        Toast(missing.Count == 0 ? $"« {bp.Name} » chargée." : $"« {bp.Name} » chargée, mais incomplète.", missing.Count > 0);
        return true;
    }

    /// <summary>Emmène la créature sur la piste d'essai de marche.</summary>
    public void TestWalk()
    {
        if (!Blueprint.IsPlayable) return;
        Session.Current = Blueprint.Clone();
        GetTree().ChangeSceneToFile("res://scenes/Banc.tscn");
    }

    /// <summary>Choix du monde : le générateur de planètes.</summary>
    public void ChoisitMonde()
    {
        if (L != null) { Renait(); return; }
        if (!Blueprint.IsPlayable) return;
        Session.Current = Blueprint.Clone();
        GetTree().ChangeSceneToFile("res://scenes/Generateur.tscn");
    }

    /// <summary>L'île de test, petite et toujours la même.</summary>
    public void Explore()
    {
        if (L != null) { Renonce(); return; }
        if (!Blueprint.IsPlayable) return;
        const string world = "res://scenes/World.tscn";
        if (!ResourceLoader.Exists(world)) { Toast("Le monde n'est pas encore disponible.", true); return; }
        Session.Current = Blueprint.Clone(); Session.Planete = null;
        GetTree().ChangeSceneToFile(world);
    }

    // ------------------------------------------------------------------ mécanique interne
    /// <summary>
    /// Applique un changement de pièces. « op » identifie une opération continue (molette d'échelle) :
    /// tant qu'elle se répète, l'écart affiché reste mesuré depuis son début.
    /// </summary>
    void Change(string op, Action mutate)
    {
        bool note = op == null || op != _lastOp;
        if (note) { SnapshotPrevious(); Note(); }
        _lastOp = op;
        var avant = L != null ? Blueprint.Clone() : null; var pieces = Son.SonsInterface.Pieces(Blueprint);
        mutate();
        if (avant != null && !Accepte(avant))
        {
            Blueprint = avant; if (Selected != null && Slots.IsDetail(Selected) && !avant.Parts.ContainsKey(Selected)) Selected = avant.DetailKeys(Slots.Base(Selected)).FirstOrDefault() ?? Slots.Base(Selected);
            if (note) OublieDernier();
            RefreshAll(); return;
        }
        _bouge = true; _couche = -1; Son.SonsInterface.Change(pieces, Blueprint);
        Rebuild(false);
        RefreshAll();
    }

    void SnapshotPrevious()
    {
        if (Creature == null) return;
        foreach (var (key, _, _) in StatKeys.Display) _prev[key] = Creature.Stats[key];
        _prevWeight = Creature.Stats.Weight;
        _prevPortance = Creature.Stats.Portance;
    }

    void Rebuild(bool snap)
    {
        // Pendant un geste, un aperçu ; ensuite, un aperçu que la peau soudée remplace dès qu'elle est prête. Le peintre a besoin de la vraie.
        bool geste = EnCours != Geste.Aucun, directe = !geste && (snap || ModePeinture || Directe);
        AbandonneSoudure(); Montre(CreatureAssembler.Build(Blueprint, true, directe), snap, geste);
        if (!geste && !directe) DemandeSoudure();
    }

    /// <summary>Maillages propres à une pièce (sans ceux des pièces qu'elle porte).</summary>
    static void OwnMeshes(Node node, List<MeshInstance3D> acc)
    {
        if (node is MeshInstance3D mi && mi.Mesh != null) acc.Add(mi);
        foreach (var child in node.GetChildren())
            if (!child.HasMeta("part_id")) OwnMeshes(child, acc);
    }

    IEnumerable<Node3D> PartNodes(string slot)
    {
        if (Creature == null || slot == null) yield break;
        if (Creature.Parts.TryGetValue(slot, out var l) && IsInstanceValid(l)) yield return l;
        if (Creature.Parts.TryGetValue(slot + "_R", out var r) && IsInstanceValid(r)) yield return r;
    }

    void ApplyHighlight()
    {
        if (Creature == null) return;
        Creature.Living?.Colle(_highlight);
        var selected = new HashSet<MeshInstance3D>();
        foreach (var n in PartNodes(Selected))
        {
            var acc = new List<MeshInstance3D>();
            OwnMeshes(n, acc);
            foreach (var m in acc) selected.Add(m);
        }
        if (Creature.Living?.Mesh is { } skin)
        {
            var keys = Creature.Living.Surfaces;
            for (int i = 0; i < keys.Count; i++)
                if (!keys[i].hard) skin.SetSurfaceOverrideMaterial(i, Selected != null && (keys[i].key == Selected || keys[i].key == Selected + "_R") ? _highlight : null);
            return;
        }
        foreach (var m in Creature.Meshes())
        {
            if (m.Mesh == null) continue;
            bool on = selected.Contains(m);
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                var cur = m.GetSurfaceOverrideMaterial(i);
                if (on && cur == Creature.SkinMaterial) m.SetSurfaceOverrideMaterial(i, _highlight);
                else if (!on && cur == _highlight) m.SetSurfaceOverrideMaterial(i, Creature.SkinMaterial);
            }
        }
    }

    /// <summary>Rectangles écran (un par côté) occupés par la pièce d'un slot.</summary>
    public List<Rect2> PartScreenRects(string slot)
    {
        var res = new List<Rect2>();
        var cam = Stage.Camera;
        foreach (var n in PartNodes(slot))
        {
            var acc = new List<MeshInstance3D>();
            OwnMeshes(n, acc);
            Rect2? rect = null;
            foreach (var m in acc)
            {
                var box = m.GetAabb(); var xf = m.GlobalTransform;
                for (int i = 0; i < 8; i++)
                {
                    var w = xf * box.GetEndpoint(i);
                    if (cam.IsPositionBehind(w)) continue;
                    var p = cam.UnprojectPosition(w);
                    rect = rect == null ? new Rect2(p, Vector2.Zero) : rect.Value.Expand(p);
                }
            }
            if (rect != null) res.Add(rect.Value);
        }
        return res;
    }

    static readonly Dictionary<ulong, Vector3[]> _faces = new();   // triangles des modèles, lus une fois
    /// <summary>Oublie les triangles lus pour viser (changement de scène).</summary>
    public static void Oublie() => _faces.Clear();

    /// <summary>Slot de la pièce que l'on voit sous le point écran ; à quelques pixels près, pour les plus fines.</summary>
    public string PickPart(Vector2 screen)
    {
        if (Creature == null) return null;
        if (_faces.Count > 400) _faces.Clear(); if (Touche(screen) is { } net) return net;
        for (int i = 0; i < 8; i++) if (Touche(screen + Vector2.FromAngle(Mathf.Tau * i / 8) * 9f) is { } pres) return pres;
        return null;
    }

    string Touche(Vector2 screen)
    {
        var cam = Stage.Camera; Vector3 de = cam.ProjectRayOrigin(screen), dir = cam.ProjectRayNormal(screen); string mieux = null; float loin = float.MaxValue;
        foreach (var slot in Blueprint.Keys())
            foreach (var n in PartNodes(slot))
            {
                var l = new List<MeshInstance3D>(); OwnMeshes(n, l);
                foreach (var m in l)
                {
                    if (m.Mesh == null) continue; var inv = m.GlobalTransform.AffineInverse(); Vector3 o = inv * de, d = inv.Basis * dir;   // même longueur de rayon d'une pièce à l'autre : pas de mise à l'échelle
                    if (!m.Mesh.GetAabb().Grow(0.002f).IntersectsSegment(o, o + d * 200f)) continue;
                    if (!_faces.TryGetValue(m.Mesh.GetInstanceId(), out var f)) _faces[m.Mesh.GetInstanceId()] = f = m.Mesh.GetFaces();
                    for (int i = 0; i + 2 < f.Length; i += 3)
                    {
                        Vector3 e1 = f[i + 1] - f[i], e2 = f[i + 2] - f[i], h = d.Cross(e2); float det = e1.Dot(h); if (Mathf.Abs(det) < 1e-12f) continue;
                        var s = o - f[i]; float x = s.Dot(h) / det; if (x < 0 || x > 1) continue; var q = s.Cross(e1); float y = d.Dot(q) / det; if (y < 0 || x + y > 1) continue;
                        float t = e2.Dot(q) / det; if (t > 1e-4f && t < loin) { loin = t; mieux = slot; }
                    }
                }
            }
        return mieux;
    }

    /// <summary>Vrai si la molette, à cet endroit, doit régler l'échelle de la pièce sélectionnée (sinon : zoom).</summary>
    public bool WheelScalesAt(Vector2 screen)
    {
        if (Selected == null || Blueprint.Def(Selected)?.Model == null) return false;
        return PartScreenRects(Selected).Any(r => r.Grow(14).HasPoint(screen));
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _highlight?.SetShaderParameter("highlight", 0.14f + 0.07f * Mathf.Sin((float)_time * 3.2f));
        ApplyDrag(); AvanceSoudure(delta);
        SuitPinceau();
        UpdateLayout();
        UpdateToast(delta);
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        switch (k.Keycode)
        {
            case Key.Z when k.IsCommandOrControlPressed() && !k.ShiftPressed: Annule(); break;
            case Key.Z or Key.Y when k.IsCommandOrControlPressed(): Retablit(); break;
            case Key.Tab: OuvrePeinture(!ModePeinture); break;
            case Key.Delete or Key.Backspace when ModePeinture: if (CoucheChoisie != null) Retire(_couche, 1); break;
            case Key.Escape when ModePeinture: Pipette = false; ChoisitCouche(-1); break;
            case Key.Plus or Key.KpAdd or Key.Equal when ModePeinture: ChangeTaille(1); break;
            case Key.Minus or Key.KpSubtract when ModePeinture: ChangeTaille(-1); break;
            case Key.B when ModePeinture: ChoisitOutil(Outil.Pinceau); break;
            case Key.G when ModePeinture: ChoisitOutil(Outil.Gomme); break;
            case Key.P when ModePeinture: ChoisitOutil(Outil.Pot); break;
            case Key.M when ModePeinture: ChoisitOutil(Outil.Motif); break;
            case Key.I when ModePeinture: PrendPipette(); break;
            case Key.Delete or Key.Backspace: RemovePart(Selected); break;
            case Key.Escape: SelectSlot(null); break;
            case Key.F when k.IsCommandOrControlPressed() && !ModePeinture: _cherche.GrabFocus(); _cherche.SelectAll(); break;
            case Key.D when k.CtrlPressed && !ModePeinture: DuplicateDetail(); break;
            case Key.R when !ModePeinture: ResetPose(Selected); break;
            case Key.Plus or Key.KpAdd or Key.Equal: NudgeScale(1); break;
            case Key.Minus or Key.KpSubtract: NudgeScale(-1); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
}
