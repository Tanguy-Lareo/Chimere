using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>Interface du builder, construite en code : pièces à gauche, stats à droite, barre en bas.</summary>
public partial class Builder
{
    const float PanelW = 328f, BarH = 92f, Marge = 16f;

    Control _ui;
    AnchorOverlay _overlay;
    PartThumbnailer _thumbs;
    PanelContainer _left, _right, _bar;
    Label _hint, _toast;
    double _toastTime;

    // gauche
    readonly Dictionary<string, Button> _slotButtons = new();
    Label _slotTitle, _slotCurrent;
    Button _removeButton;
    CheckBox _groundedBox;
    VBoxContainer _piecesBox;
    string _piecesSignature;
    static ImageTexture _dotFull, _dotEmpty, _dotMissing;

    // droite
    readonly Dictionary<string, StatBar> _bars = new();
    ChargeBar _charge;
    Label _chargeAlert, _measures, _diet, _caps, _missing;

    // bas
    HSlider _scaleSlider;
    Label _scaleCaption, _scalePct, _exploreReason;
    readonly List<Button> _swatches = new();
    readonly Dictionary<string, Button> _skinButtons = new();
    LineEdit _nameEdit;
    Button _exploreButton, _walkButton, _ileButton, _loadButton;
    PopupMenu _loadMenu;
    List<string> _loadPaths = new();

    void BuildInterface()
    {
        var layer = new CanvasLayer { Name = "Interface" };
        AddChild(layer);
        _ui = new Control { Name = "Racine", Theme = Ui.CreerTheme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        _ui.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_ui);

        // Vignettage : assombrit les bords, renforce l'isolement du socle.
        var vignette = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore };
        vignette.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        vignette.Material = new ShaderMaterial
        {
            Shader = new Shader
            {
                Code = "shader_type canvas_item;\nvoid fragment(){ vec2 p = UV - vec2(0.5, 0.46); float d = length(p * vec2(1.0, 1.25));"
                     + " COLOR = vec4(0.012, 0.015, 0.02, smoothstep(0.30, 0.86, d) * 0.8); }",
            },
        };
        _ui.AddChild(vignette);

        _overlay = new AnchorOverlay { Builder = this, Name = "Pastilles" };
        _overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _ui.AddChild(_overlay);

        _thumbs = new PartThumbnailer { Name = "Vignettes" };
        AddChild(_thumbs);

        _hint = Ui.Texte("Glisser une pièce : la poser   ·   Anneaux : l'orienter (Maj : précis)   ·   Clic droit : tourner la vue   ·   Molette : zoom ou taille   ·   Suppr : retirer", 13, Ui.OsTerne.Lightened(0.15f));
        _hint.HorizontalAlignment = HorizontalAlignment.Center;
        _hint.MouseFilter = Control.MouseFilterEnum.Ignore;
        _hint.AddThemeConstantOverride("outline_size", 5);
        _hint.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.025f, 0.03f, 0.75f));
        _ui.AddChild(_hint);

        _toast = Ui.Texte("", 16, Ui.Os);
        _toast.HorizontalAlignment = HorizontalAlignment.Center;
        _toast.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toast.AddThemeStyleboxOverride("normal", Ui.Plat(new Color(0.04f, 0.045f, 0.05f, 0.9f), Ui.Bord, 3, 10));
        _toast.Visible = false;
        _ui.AddChild(_toast);

        _left = new PanelContainer { Name = "Pieces" };
        _ui.AddChild(_left);
        BuildLeft();
        _right = new PanelContainer { Name = "Stats" };
        _ui.AddChild(_right);
        BuildRight();
        _bar = new PanelContainer { Name = "Barre" };
        _bar.AddThemeStyleboxOverride("panel", Ui.Plat(Ui.Fond, Ui.Bord, 4, 12));
        _ui.AddChild(_bar);
        BuildBar();
        BuildLignee();
        UpdateLayout();
    }

    /// <summary>Place les panneaux selon la taille du viewport et indique au décor la zone libre.</summary>
    void UpdateLayout()
    {
        if (_ui == null) return;
        var vp = GetViewport().GetVisibleRect().Size;
        float barTop = vp.Y - Marge - BarH;
        float panelH = barTop - Marge - 10f;
        _left.Position = new Vector2(Marge, Marge); _left.Size = new Vector2(PanelW, panelH);
        _right.Position = new Vector2(vp.X - Marge - PanelW, Marge); _right.Size = new Vector2(PanelW, panelH);
        _bar.Position = new Vector2(Marge, barTop); _bar.Size = new Vector2(vp.X - 2 * Marge, BarH);
        float freeX = Marge + PanelW, freeW = vp.X - 2 * freeX;
        Stage.FreeArea = new Rect2(freeX, 0, freeW, barTop - 36f);   // au-dessus de la ligne d'aide
        _hint.Position = new Vector2(freeX + 10, barTop - 34); _hint.Size = new Vector2(freeW - 20, 22);
        _hint.Visible = freeW > 900;
        PlaceLignee(freeX, freeW);
        if (_toast.Visible)
        {
            _toast.ResetSize();
            _toast.Position = new Vector2(freeX + (freeW - _toast.Size.X) * 0.5f, Marge + 4 + (_bandeau != null ? _bandeau.Size.Y + 8 : 0));
        }
    }

    public void Toast(string text, bool alert = false)
    {
        _toast.Text = text;
        _toast.AddThemeColorOverride("font_color", alert ? Ui.Rouge.Lightened(0.25f) : Ui.Os);
        _toast.Visible = true;
        _toast.Modulate = Colors.White;
        _toastTime = 3.5;
    }

    void UpdateToast(double delta)
    {
        if (!_toast.Visible) return;
        _toastTime -= delta;
        _toast.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_toastTime * 2f, 0, 1));
        if (_toastTime <= 0) _toast.Visible = false;
    }

    // ================================================================== gauche
    void BuildLeft()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 7);
        _left.AddChild(box);
        box.AddChild(Ui.Titre("Pièces"));

        bool entiere = L == null || Naissance;
        if (entiere) box.AddChild(Ui.Intertitre(L == null ? "Créature entière" : "Origine de la lignée"));
        var animals = PartRegistry.Animals.ToList();
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 5); grid.AddThemeConstantOverride("v_separation", 5);
        foreach (var a in animals)
        {
            var b = Ui.Bouton_(Ui.Animal(a), 13);
            Serre(b, 6);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.TooltipText = $"Repartir d'un {Ui.Animal(a).ToLowerInvariant()} pur";
            string animal = a;
            b.Pressed += () => LoadPure(animal);
            grid.AddChild(b);
        }
        if (entiere) box.AddChild(grid);
        if (animals.Count == 0)
            box.AddChild(Wrapped("Aucune pièce valide dans res://parts. Vérifie les fiches (.tres) et les modèles (.glb).", Ui.Rouge.Lightened(0.2f)));
        var hasard = Ui.Bouton_("Au hasard", 13);
        Serre(hasard, 6);
        hasard.TooltipText = "Chimère tirée au sort";
        hasard.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        hasard.Disabled = animals.Count == 0;
        hasard.Pressed += () => RandomChimera();
        if (L == null) grid.AddChild(hasard);

        if (entiere) box.AddChild(new HSeparator());
        box.AddChild(Ui.Intertitre("Emplacements"));
        var slots = new GridContainer { Columns = 3 };
        slots.AddThemeConstantOverride("h_separation", 5); slots.AddThemeConstantOverride("v_separation", 5);
        _dotFull ??= Pastille(Ui.Turquoise, true); _dotEmpty ??= Pastille(Ui.OsTerne, false); _dotMissing ??= Pastille(Ui.Rouge.Lightened(0.15f), false);
        var details = new HBoxContainer();
        details.AddThemeConstantOverride("separation", 5);
        foreach (var slot in Slots.All)
        {
            var b = Ui.Bouton_(ShortLabel(slot), 12);
            Serre(b, 6, Slots.IsDetail(slot) ? 8 : 6);
            b.ToggleMode = true;
            b.Alignment = HorizontalAlignment.Left;
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AddThemeConstantOverride("h_separation", 5);
            string s = slot;
            if (Slots.IsDetail(slot))
            {
                b.Alignment = HorizontalAlignment.Center;
                b.Pressed += () => SelectSlot(Slots.Base(Selected) == s ? null : Blueprint.DetailKeys(s).FirstOrDefault() ?? s);
                details.AddChild(b);
            }
            else
            {
                b.Pressed += () => SelectSlot(Selected == s ? null : s);
                slots.AddChild(b);
            }
            _slotButtons[slot] = b;
        }
        box.AddChild(slots);
        box.AddChild(Ui.Intertitre("Détails à poser librement"));
        box.AddChild(details);

        box.AddChild(new HSeparator());
        var head = new HBoxContainer();
        var titles = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        titles.AddThemeConstantOverride("separation", 1);
        _slotTitle = Ui.Texte("", 16, Ui.TurquoiseVif);
        _slotCurrent = Ui.Texte("", 13, Ui.OsTerne);
        _slotCurrent.ClipText = true;
        titles.AddChild(_slotTitle); titles.AddChild(_slotCurrent);
        head.AddChild(titles);
        _removeButton = Ui.Bouton_("Retirer", 13);
        _removeButton.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _removeButton.TooltipText = "Retirer la pièce de cet emplacement (Suppr)";
        _removeButton.Pressed += () => RemovePart(Selected);
        _duplicate = Ui.Bouton_("Dupliquer", 13);
        _duplicate.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _duplicate.TooltipText = "Pose une copie à côté (Ctrl+D)";
        _duplicate.Pressed += DuplicateDetail;
        head.AddThemeConstantOverride("separation", 5);
        head.AddChild(_duplicate);
        head.AddChild(_removeButton);
        box.AddChild(head);
        _groundedBox = new CheckBox { Text = "Posé au sol (marche avec)", Visible = false };
        _groundedBox.AddThemeFontSizeOverride("font_size", 13);
        _groundedBox.TooltipText = "Coché : ce membre touche le sol et sert à marcher. Décoché : il est porté, comme un bras.";
        _groundedBox.Toggled += on => SetGrounded(Selected, on);
        box.AddChild(_groundedBox);
        BuildPosePanel(box);

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _piecesBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _piecesBox.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(_piecesBox);
        box.AddChild(scroll);
    }

    static string ShortLabel(string slot) => slot switch
    {
        Slots.Avant => "Pattes av.", Slots.Arriere => "Pattes arr.",
        Slots.Oreilles => "Oreilles / cornes",
        Slots.PiedAvant => "Pieds av.", Slots.PiedArriere => "Pieds arr.", _ => Slots.Label(slot),
    };

    static Label Wrapped(string text, Color color, int size = 14)
    {
        var l = Ui.Texte(text, size, color);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(120, 0);
        return l;
    }

    /// <summary>Petite pastille (pleine ou creuse) servant d'icône aux boutons d'emplacement.</summary>
    static ImageTexture Pastille(Color c, bool full)
    {
        const int n = 14; const float r = 5.6f;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).Length();
                float a = Mathf.Clamp(r - d + 0.5f, 0, 1);
                if (!full) a *= Mathf.Clamp(d - (r - 2.2f) + 0.5f, 0, 1);
                img.SetPixel(x, y, new Color(c, a));
            }
        return ImageTexture.CreateFromImage(img);
    }

    void RefreshLeft()
    {
        foreach (var (slot, b) in _slotButtons)
        {
            if (Slots.IsDetail(slot))
            {
                int n = Blueprint.DetailKeys(slot).Count();
                b.Text = ShortLabel(slot) + (n > 0 ? $" {n}" : "");
                b.SetPressedNoSignal(Slots.Base(Selected) == slot);
                b.TooltipText = n == 0 ? "Aucun posé" : $"{n} posé{(n > 1 ? "s" : "")} : clique-les sur la créature pour les déplacer";
                continue;
            }
            var def = Blueprint.Def(slot);
            bool required = System.Array.IndexOf(Slots.Required, slot) >= 0;
            b.Icon = def != null ? _dotFull : (required ? _dotMissing : _dotEmpty);
            b.SetPressedNoSignal(slot == Selected);
            b.TooltipText = Slots.Label(slot) + " : " + (def != null ? $"{def.DisplayName} ({Pct(Blueprint.ScaleOf(slot))})" : (required ? "manquant (obligatoire)" : "libre"));
        }

        if (Selected == null)
        {
            _slotTitle.Text = "Aucun emplacement choisi";
            _slotTitle.AddThemeColorOverride("font_color", Ui.OsTerne);
            _slotCurrent.Text = "";
            _removeButton.Visible = false;
            _groundedBox.Visible = false;
        }
        else
        {
            var def = Blueprint.Def(Selected);
            _slotTitle.Text = Slots.Label(Selected);
            _slotTitle.AddThemeColorOverride("font_color", Ui.TurquoiseVif);
            _slotCurrent.Text = def != null ? def.DisplayName : Slots.IsDetail(Selected) ? "Rien de posé" : "Libre";
            _removeButton.Visible = Selected != Slots.Corps;
            _removeButton.Disabled = !CanRemove(Selected);
            string legSlot = Slots.IsFoot(Selected) ? Slots.LegOf(Selected) : Selected;
            bool limb = Slots.IsLeg(legSlot) && Blueprint.Parts.ContainsKey(legSlot);
            _groundedBox.Visible = limb;
            if (limb) _groundedBox.SetPressedNoSignal(Blueprint.Parts[legSlot].Grounded);
        }
        RefreshPose();
        RefreshPieces();
    }

    static string Pct(float scale) => $"{Mathf.RoundToInt(scale * 100f)} %";

    void RefreshPieces()
    {
        string sig = $"{Selected}|{(Selected != null && Blueprint.Parts.TryGetValue(Selected, out var e) ? e.Id : "")}|{PartRegistry.All.Count}|{(L != null ? L.Reste(Blueprint) + L.F.Origine : "")}";
        if (sig == _piecesSignature) return;
        _piecesSignature = sig;
        foreach (var child in _piecesBox.GetChildren()) { _piecesBox.RemoveChild(child); child.QueueFree(); }

        if (Selected == null)
        {
            _piecesBox.AddChild(Wrapped("Clique une pastille sur la créature, ou un emplacement ci-dessus, pour voir les pièces qui s'y clipsent.", Ui.OsTerne));
            return;
        }
        if (Slots.IsDetail(Selected)) { DetailTiles(Slots.Base(Selected)); return; }
        var groups = PartRegistry.ForSlot(Selected).GroupBy(d => d.Animal).ToList();
        if (groups.Count == 0)
        {
            _piecesBox.AddChild(Wrapped("Aucune pièce compatible avec cet emplacement.", Ui.OsTerne));
            return;
        }
        string currentId = Blueprint.Parts.TryGetValue(Selected, out var cur) ? cur.Id : null;
        var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 10);
        foreach (var g in groups)
        {
            var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cell.AddThemeConstantOverride("separation", 4);
            cell.AddChild(Ui.Intertitre(Ui.Animal(g.Key)));
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 5);
            // La pièce naturelle du slot d'abord.
            var defs = g.OrderBy(d => Slots.Natural(d.Type) == Selected ? 0 : 1).ToList();
            foreach (var def in defs) row.AddChild(MakeTile(def, def.Id == currentId, defs.Count > 1));
            cell.AddChild(row);
            grid.AddChild(cell);
        }
        _piecesBox.AddChild(grid);
    }

    /// <summary>Liste d'une catégorie de détails, par sorte : tout se clique (ajouter) ou se glisse (poser).</summary>
    void DetailTiles(string slot)
    {
        string current = Blueprint.Parts.TryGetValue(Selected, out var cur) ? cur.Id : null;
        foreach (var g in PartRegistry.ForSlot(slot).GroupBy(d => d.Category).OrderByDescending(g => g.Key))
        {
            if (g.Key != "") _piecesBox.AddChild(Ui.Intertitre(g.Key switch { "corne" => "Cornes", "oreille" => "Oreilles", _ => Ui.Majuscule(g.Key) }));
            var grid = new GridContainer { Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", 5); grid.AddThemeConstantOverride("v_separation", 5);
            foreach (var def in g) grid.AddChild(MakeTile(def, def.Id == current, false));
            _piecesBox.AddChild(grid);
        }
    }

    /// <summary>Place à l'écran de la vignette d'une pièce, si elle est dans la liste ouverte.</summary>
    public Rect2? TileRect(string id) => FindTile(id)?.GetGlobalRect();

    /// <summary>Fait défiler la liste jusqu'à la vignette d'une pièce.</summary>
    public void ShowTile(string id) { if (FindTile(id) is { } t) _piecesBox.GetParent<ScrollContainer>().EnsureControlVisible(t); }

    Tile FindTile(string id) => _piecesBox.FindChildren("*", "Button", true, false).OfType<Tile>().FirstOrDefault(t => t.Id == id);

    /// <summary>Vignette de pièce : un clic l'ajoute ou la clipse, un glisser la pose sous la souris.</summary>
    partial class Tile : Button
    {
        public string Id;
        public TextureRect Picture;

        public override Variant _GetDragData(Vector2 at)
        {
            if (Picture?.Texture == null) return default;
            var ghost = new TextureRect
            {
                Texture = Picture.Texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = new Vector2(64, 64), Position = new Vector2(12, 12), Modulate = new Color(1, 1, 1, 0.75f), MouseFilter = MouseFilterEnum.Ignore,
            };
            var holder = new Control(); holder.AddChild(ghost);
            SetDragPreview(holder);
            return Id;
        }
    }

    static StyleBoxFlat _tileNormal, _tileHover, _tileCurrent;

    Control MakeTile(PartDef def, bool current, bool caption)
    {
        _tileNormal ??= Ui.Plat(new Color(0.035f, 0.038f, 0.042f, 0.9f), Ui.BordDoux, 3, 3);
        _tileHover ??= Ui.Plat(new Color(0.07f, 0.08f, 0.085f, 0.95f), Ui.OsTerne, 3, 3);
        _tileCurrent ??= Ui.Plat(new Color(0.06f, 0.11f, 0.11f, 0.95f), Ui.TurquoiseVif, 3, 3, 2);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 2);
        var b = new Tile
        {
            Id = def.Id, CustomMinimumSize = new Vector2(68, 68), FocusMode = Control.FocusModeEnum.None, TooltipText = PartTooltip(def),
            ClipContents = true,
        };
        b.AddThemeStyleboxOverride("normal", current ? _tileCurrent : _tileNormal);
        b.AddThemeStyleboxOverride("hover", current ? _tileCurrent : _tileHover);
        b.AddThemeStyleboxOverride("pressed", _tileCurrent);
        string id = def.Id;
        b.Pressed += () => { if (Slots.IsDetail(Selected)) AddDetail(id); else PlacePart(id); };
        if (def.Model == null)
        {
            b.Text = "Aucune";
            b.AddThemeFontSizeOverride("font_size", 13);
            b.AddThemeColorOverride("font_color", Ui.OsTerne);
        }
        else
        {
            var tex = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            tex.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            tex.OffsetLeft = tex.OffsetTop = 3; tex.OffsetRight = tex.OffsetBottom = -3;
            b.AddChild(tex);
            b.Picture = tex;
            _thumbs.Request(def, t => { if (IsInstanceValid(tex)) tex.Texture = t; });
        }
        Etiquette(b, def, current);
        box.AddChild(b);
        if (caption)
        {
            var l = Ui.Texte(def.Category != "" ? $"{def.Category} {(def.Type is PartType.MembreAvant or PartType.PiedAvant ? "av." : "arr.")}" : TypeShort(def.Type), 12, current ? Ui.TurquoiseVif : Ui.OsTerne);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            box.AddChild(l);
        }
        return box;
    }

    static string TypeShort(PartType t) => t switch
    {
        PartType.MembreAvant => "avant", PartType.MembreArriere => "arrière", PartType.Tete => "tête",
        PartType.PiedAvant => "extr. avant", PartType.PiedArriere => "extr. arrière",
        _ => Slots.Label(Slots.Natural(t)).ToLowerInvariant(),
    };

    /// <summary>Infobulle d'une pièce : poids, stats, capacités, régime, plage d'échelle.</summary>
    public static string PartTooltip(PartDef def)
    {
        var lines = new List<string> { def.DisplayName, $"Poids : {Ui.Nombre(def.Weight)} kg" };
        var stats = new List<string>();
        foreach (var (key, label, _) in StatKeys.Display)
            if (def.Stats.TryGetValue(key, out var v) && v != 0) stats.Add($"{label} {(v > 0 ? "+" : "−")}{Ui.Nombre(Mathf.Abs(v))}");
        if (def.Stats.TryGetValue(StatKeys.Portance, out var p) && p != 0) stats.Add($"Portance +{Ui.Nombre(p)} kg par membre");
        if (stats.Count > 0) lines.Add(string.Join("\n", stats));
        if (def.Capabilities.Length > 0) lines.Add("Capacité : " + string.Join(", ", def.Capabilities.Select(Ui.Capacite)));
        if (def.Diet.Length > 0) lines.Add("Mange : " + string.Join(", ", def.Diet.Select(Ui.Aliment)));
        if (def.Type == PartType.Corps) lines.Add(def.Posture == Posture.SemiDresse ? "Posture semi-dressée" : "Posture quadrupède");
        lines.Add($"Taille : {Pct(def.MinScale)} à {Pct(def.MaxScale)}");
        return string.Join("\n", lines);
    }

    // ================================================================== droite
    void BuildRight()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        _right.AddChild(box);
        box.AddChild(Ui.Titre("Statistiques"));
        foreach (var (key, label, max) in StatKeys.Display)
        {
            var bar = new StatBar { Label = label, Max = max };
            _bars[key] = bar;
            box.AddChild(bar);
        }
        box.AddChild(new HSeparator());
        box.AddChild(Ui.Intertitre("Charge"));
        _charge = new ChargeBar();
        box.AddChild(_charge);
        _chargeAlert = Wrapped("", Ui.OsTerne, 13);
        box.AddChild(_chargeAlert);

        box.AddChild(new HSeparator());
        box.AddChild(Ui.Intertitre("Sur le terrain"));
        _measures = Wrapped("", Ui.Os, 14);
        box.AddChild(_measures);
        box.AddChild(Ui.Intertitre("Régime"));
        _diet = Wrapped("", Ui.Os, 14);
        box.AddChild(_diet);
        box.AddChild(Ui.Intertitre("Capacités"));
        _caps = Wrapped("", Ui.Os, 14);
        box.AddChild(_caps);

        box.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        _missing = Wrapped("", Ui.Rouge, 14);
        _missing.AddThemeStyleboxOverride("normal", Ui.Plat(Ui.FondCreux, Ui.BordDoux, 3, 9));
        box.AddChild(_missing);
    }

    void RefreshRight()
    {
        var c = Creature; var s = c.Stats;
        foreach (var (key, _, _) in StatKeys.Display)
            _bars[key].Set(s[key], _prev.TryGetValue(key, out var p) ? p : s[key]);

        _charge.Set(s.Weight, s.Portance, _prevWeight, _prevPortance);
        if (s.Overloaded)
        {
            _chargeAlert.Text = $"SURCHARGE : les membres ne portent pas ce poids. Vitesse × {Ui.Nombre(s.LoadFactor, "0.00")} ({Mathf.RoundToInt((1f - s.LoadFactor) * 100f)} % plus lent).";
            _chargeAlert.AddThemeColorOverride("font_color", Ui.Rouge.Lightened(0.2f));
        }
        else
        {
            _chargeAlert.Text = s.Portance > 0 ? $"Charge : {Mathf.RoundToInt(s.Weight / s.Portance * 100f)} % de la portance. Pas de ralentissement." : "Aucun membre porteur.";
            _chargeAlert.AddThemeColorOverride("font_color", Ui.OsTerne);
        }

        _measures.Text = $"Course {Ui.Nombre(c.RunSpeed, "0.0")} m/s   ·   Nage {Ui.Nombre(c.SwimSpeed, "0.0")} m/s\n"
                       + $"Portée {Ui.Nombre(c.Reach, "0.0")} m   ·   Saut {Ui.Nombre(c.JumpHeight, "0.0")} m";

        bool mouth = Blueprint.Def(Slots.Bouche) != null;
        _diet.Text = mouth ? Ui.Majuscule(string.Join(", ", s.Diet.Select(Ui.Aliment))) : "Pas de bouche : ne peut rien manger.";
        _diet.AddThemeColorOverride("font_color", mouth ? Ui.Os : Ui.Rouge.Lightened(0.2f));
        _caps.Text = s.Capabilities.Count > 0 ? string.Join("  ·  ", s.Capabilities.Select(Ui.Capacite)) : "Aucune";
        _caps.AddThemeColorOverride("font_color", s.Capabilities.Count > 0 ? Ui.Os : Ui.OsTerne);

        var missing = Blueprint.Missing();
        if (missing.Count == 0)
        {
            _missing.Text = "Créature viable. Elle peut explorer.";
            _missing.AddThemeColorOverride("font_color", Ui.Vert);
        }
        else
        {
            _missing.Text = "Il manque : " + string.Join(", ", missing.Select(m => Slots.Label(m).ToLowerInvariant())) + ".";
            _missing.AddThemeColorOverride("font_color", Ui.Rouge.Lightened(0.2f));
        }
    }

    // ================================================================== bas
    static VBoxContainer Bloc(string caption, out Label captionLabel)
    {
        var v = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        v.AddThemeConstantOverride("separation", 6);
        captionLabel = Ui.Intertitre(caption);
        v.AddChild(captionLabel);
        return v;
    }

    void BuildBar()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        _bar.AddChild(row);

        // Taille de la pièce sélectionnée
        var size = Bloc("Taille", out _scaleCaption);
        _scaleCaption.CustomMinimumSize = new Vector2(190, 0);
        _scaleCaption.ClipText = true;
        var sizeRow = new HBoxContainer();
        sizeRow.AddThemeConstantOverride("separation", 10);
        _scaleSlider = new HSlider
        {
            CustomMinimumSize = new Vector2(128, 24), Step = ScaleStep, MinValue = 0.7, MaxValue = 1.4, Value = 1,
            FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        _scaleSlider.ValueChanged += v => SetScale((float)v);
        sizeRow.AddChild(_scaleSlider);
        _scalePct = Ui.Texte("100 %", 16, Ui.Os);
        _scalePct.CustomMinimumSize = new Vector2(52, 0);
        _scalePct.HorizontalAlignment = HorizontalAlignment.Right;
        sizeRow.AddChild(_scalePct);
        size.AddChild(sizeRow);
        row.AddChild(size);
        row.AddChild(new VSeparator());

        // Teinte
        var tint = Bloc("Teinte", out _);
        var sw = new HBoxContainer();
        sw.AddThemeConstantOverride("separation", 5);
        for (int i = 0; i < Palette.Length; i++)
        {
            var p = Palette[i];
            var b = new Button { CustomMinimumSize = new Vector2(27, 27), FocusMode = Control.FocusModeEnum.None, TooltipText = p.name, ToggleMode = true };
            var col = Color.FromHsv(p.h, p.s, p.v);
            b.AddThemeStyleboxOverride("normal", Ui.Plat(col, new Color(0, 0, 0, 0.6f), 14, 0));
            b.AddThemeStyleboxOverride("hover", Ui.Plat(col.Lightened(0.08f), Ui.OsTerne, 14, 0));
            b.AddThemeStyleboxOverride("pressed", Ui.Plat(col, Ui.TurquoiseVif, 14, 0, 2));
            b.AddThemeStyleboxOverride("hover_pressed", Ui.Plat(col, Ui.TurquoiseVif, 14, 0, 2));
            int index = i;
            b.Pressed += () => SetTint(index);
            sw.AddChild(b);
            _swatches.Add(b);
        }
        tint.AddChild(sw);
        row.AddChild(tint);
        row.AddChild(new VSeparator());

        // Motif de peau
        var skin = Bloc("Peau", out _);
        var skins = new GridContainer { Columns = 3 };
        skins.AddThemeConstantOverride("h_separation", 4); skins.AddThemeConstantOverride("v_separation", 3);
        foreach (var name in CreatureAssembler.SkinNames)
        {
            var b = Ui.Bouton_(CreatureAssembler.SkinLabel(name), 12);
            Serre(b);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.ToggleMode = true;
            string n = name;
            b.Pressed += () => SetSkin(n);
            skins.AddChild(b);
            _skinButtons[name] = b;
        }
        skin.AddChild(skins);
        row.AddChild(skin);
        row.AddChild(new VSeparator());

        // Nom, sauvegarde, chargement
        var file = Bloc("Nom", out _);
        var fileRow = new HBoxContainer();
        fileRow.AddThemeConstantOverride("separation", 6);
        _nameEdit = new LineEdit { CustomMinimumSize = new Vector2(128, 0), MaxLength = 24, PlaceholderText = "Chimère" };
        _nameEdit.AddThemeFontSizeOverride("font_size", 14);
        _nameEdit.TextChanged += t => Blueprint.Name = t;
        _nameEdit.TextSubmitted += _ => _nameEdit.ReleaseFocus();
        fileRow.AddChild(_nameEdit);
        var save = Ui.Bouton_("Sauvegarder", 14);
        save.Pressed += () => SaveCurrent();
        fileRow.AddChild(save);
        _loadButton = Ui.Bouton_("Charger", 14);
        _loadButton.Pressed += OpenLoadMenu;
        fileRow.AddChild(_loadButton);
        file.AddChild(fileRow);
        row.AddChild(file);

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });

        // Explorer
        var go = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        go.AddThemeConstantOverride("separation", 4);
        _exploreReason = Ui.Texte("", 12, Ui.Rouge.Lightened(0.2f));
        _exploreReason.HorizontalAlignment = HorizontalAlignment.Right;
        _exploreReason.CustomMinimumSize = new Vector2(310, 0);
        _exploreReason.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        go.AddChild(_exploreReason);
        _exploreButton = Ui.Bouton_("EXPLORER", 17);
        _exploreButton.AddThemeFontOverride("font", Ui.Capitales);
        _exploreButton.CustomMinimumSize = new Vector2(150, 42);
        _exploreButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        _walkButton = Ui.Bouton_("Tester la marche", 14);
        _walkButton.CustomMinimumSize = new Vector2(0, 42);
        _walkButton.Pressed += TestWalk;
        _ileButton = Ui.Bouton_("Île d’essai", 14);
        _ileButton.CustomMinimumSize = new Vector2(0, 42);
        _ileButton.Pressed += Explore;
        var on = Ui.Plat(Ui.TurquoiseSombre, Ui.Turquoise, 3, 8);
        var onHover = Ui.Plat(Ui.TurquoiseSombre.Lightened(0.08f), Ui.TurquoiseVif, 3, 8);
        _exploreButton.AddThemeStyleboxOverride("normal", on);
        _exploreButton.AddThemeStyleboxOverride("hover", onHover);
        _exploreButton.AddThemeColorOverride("font_color", Ui.TurquoiseVif);
        _exploreButton.TooltipText = "Choisir ou créer une planète";
        _exploreButton.Pressed += ChoisitMonde;
        var goRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        goRow.AddThemeConstantOverride("separation", 8);
        goRow.AddChild(_walkButton); goRow.AddChild(_ileButton); goRow.AddChild(_exploreButton);
        go.AddChild(goRow);
        row.AddChild(go);

        _loadMenu = new PopupMenu();
        _loadMenu.IdPressed += id => { if (id >= 0 && id < _loadPaths.Count) LoadFrom(_loadPaths[(int)id]); };
        _ui.AddChild(_loadMenu);
    }

    /// <summary>Bouton bas, pour deux rangées dans la barre.</summary>
    void Serre(Button b, int side = 8, int top = 2)
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            var sb = (StyleBoxFlat)_ui.Theme.GetStylebox(state, "Button").Duplicate();
            sb.ContentMarginTop = sb.ContentMarginBottom = top; sb.ContentMarginLeft = sb.ContentMarginRight = side;
            b.AddThemeStyleboxOverride(state, sb);
        }
    }

    /// <summary>Ouvre la liste des sauvegardes au-dessus du bouton « Charger ».</summary>
    public void OpenLoadMenu()
    {
        _loadPaths = CreatureBlueprint.ListSaved();
        _loadMenu.Clear();
        if (_loadPaths.Count == 0)
        {
            _loadMenu.AddItem("Aucune sauvegarde", 0);
            _loadMenu.SetItemDisabled(0, true);
        }
        for (int i = 0; i < _loadPaths.Count; i++)
            _loadMenu.AddItem(_loadPaths[i].GetFile().GetBaseName(), i);
        _loadMenu.ResetSize();
        var scale = GetViewport().GetScreenTransform().Scale;
        var origin = _loadButton.GetScreenPosition();
        var size = _loadMenu.GetContentsMinimumSize() * scale;
        _loadMenu.Popup(new Rect2I((Vector2I)(origin - new Vector2(0, size.Y + 6)), Vector2I.Zero));
    }

    public void CloseLoadMenu() => _loadMenu.Hide();

    void RefreshBottom()
    {
        if (_scaleSlider == null) return;
        var def = Selected != null ? Blueprint.Def(Selected) : null;
        bool scalable = def != null && Blueprint.Parts.ContainsKey(Selected);
        _scaleSlider.Editable = scalable;
        _scaleSlider.Modulate = scalable ? Colors.White : new Color(1, 1, 1, 0.4f);
        if (scalable)
        {
            _scaleSlider.MinValue = def.MinScale; _scaleSlider.MaxValue = def.MaxScale;
            _scaleSlider.SetValueNoSignal(Blueprint.ScaleOf(Selected));
            _scalePct.Text = Pct(Blueprint.ScaleOf(Selected));
            _scaleCaption.Text = Slots.IsDetail(Selected) ? "TAILLE : DÉTAIL CHOISI" : $"TAILLE : {Slots.Label(Selected).ToUpperInvariant()}";
        }
        else
        {
            _scalePct.Text = "—";
            _scaleCaption.Text = Selected == null ? "TAILLE : CHOISIS UNE PIÈCE" : "TAILLE : EMPLACEMENT LIBRE";
        }
        _scalePct.AddThemeColorOverride("font_color", scalable ? Ui.Os : Ui.OsTerne);

        for (int i = 0; i < _swatches.Count; i++)
        {
            var p = Palette[i];
            bool match = Mathf.Abs(p.h - Blueprint.Hue) < 0.005f && Mathf.Abs(p.s - Blueprint.Saturation) < 0.005f && Mathf.Abs(p.v - Blueprint.Value) < 0.005f;
            _swatches[i].SetPressedNoSignal(match);
        }
        foreach (var (name, b) in _skinButtons) b.SetPressedNoSignal(name == CreatureAssembler.NormalizeSkin(Blueprint.Skin));
        if (_nameEdit.Text != Blueprint.Name && !_nameEdit.HasFocus()) _nameEdit.Text = Blueprint.Name;

        var missing = Blueprint.Missing();
        bool ok = missing.Count == 0;
        _exploreButton.Disabled = !ok; _walkButton.Disabled = !ok; _ileButton.Disabled = !ok && L == null;
        _walkButton.TooltipText = ok ? "Piste d'essai : plat, course, bosses, pentes, marches, virage, avec un bilan chiffré" : "";
        _exploreReason.Text = ok ? "" : "Manque : " + string.Join(", ", missing.Select(m => ShortLabel(m).ToLowerInvariant()));
        _exploreButton.TooltipText = ok ? "Choisir ou créer une planète" : _exploreReason.Text;
        _exploreReason.TooltipText = _exploreReason.Text;
    }

    void RefreshAll()
    {
        if (_ui == null || Creature == null) return;
        RefreshLeft();
        RefreshRight();
        RefreshBottom();
        RefreshLignee();
    }
}
