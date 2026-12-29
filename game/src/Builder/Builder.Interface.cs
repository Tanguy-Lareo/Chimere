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
    Control _blocTaille, _traitTaille, _blocTeinte, _traitTeinte; Label _titreTeinte; Button _robes;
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

        _hint = Ui.Texte("", 14, Ui.Os.Darkened(0.12f));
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
        BuildCouches();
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
        _hint.Visible = freeW > 700; if (Blueprint != null && Aide() is var aide && _hint.Text != aide) _hint.Text = aide;
        PlaceLignee(freeX, freeW);
        if (_toast.Visible)
        {
            _toast.ResetSize();
            _toast.Position = new Vector2(freeX + (freeW - _toast.Size.X) * 0.5f, Marge + 4 + (_bandeau != null ? _bandeau.Size.Y + 8 : 0));
        }
    }

    public void Toast(string text, bool alert = false)
    {
        _toast.Text = text; if (alert) Son.SonsInterface.Refuse();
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

    // ================================================================== gauche : voir Builder.Pieces.cs
    static string ShortLabel(string slot) => slot switch
    {
        Slots.Avant => "Pattes avant", Slots.Arriere => "Pattes arrière", Slots.Dos => "Dos, ailes",
        Slots.Milieu => "Pattes milieu", Slots.PiedMilieu => "Pieds milieu",
        Slots.PiedAvant => "Pieds avant", Slots.PiedArriere => "Pieds arrière", _ => Slots.Label(slot),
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

    static string Pct(float scale) => $"{Mathf.RoundToInt(scale * 100f)} %";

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

    static string AideStat(string cle) => cle switch
    {
        StatKeys.Vitesse => "Vitesse de course à terre", StatKeys.Nage => "Vitesse dans l'eau, et souffle", StatKeys.Endurance => "Temps qu'elle tient l'effort", StatKeys.Portee => "Jusqu'où vont la bouche et les bras",
        StatKeys.ReserveEau => "Temps qu'elle tient sans boire", StatKeys.Saut => "Hauteur de saut", StatKeys.Resistance => "Ce qu'elle encaisse", _ => "",
    };

    /// <summary>Ce que la souris peut faire maintenant, et rien d'autre.</summary>
    string Aide()
    {
        const string tourne = "Clic droit : tourner autour", s = "   ·   ";
        if (ModePeinture)
        {
            if (Pipette) return "Clic : prendre la teinte sous la souris" + s + tourne;
            return OutilChoisi switch
            {
                Outil.Pinceau => "Clic : peindre" + s + "Maj + molette : taille du pinceau", Outil.Gomme => "Clic : effacer la peinture" + s + "Maj + molette : taille de la gomme",
                Outil.Pot => _unePiece ? "Clique la pièce à peindre" : "Clique la bête pour la peindre en entier", _ => _unePiece ? "Choisis un motif, puis clique la pièce à peindre" : "Choisis un motif : il se pose sur toute la bête",
            } + s + tourne + s + "Alt + clic : prélever une teinte";
        }
        if (Selected == null) return "Clique une partie de la bête pour la changer" + s + tourne + s + "Molette : zoom";
        if (Blueprint.Def(Selected) == null) return "Clique une pièce de la liste, ou glisse-la sur la bête" + s + tourne;
        if (Selected == Slots.Corps) return "Choisis un corps dans la liste" + s + "Points blancs : plier le dos" + s + "Molette : sa taille";
        return (Slots.IsDetail(Selected) ? "Glisse-la pour la déplacer" : "Choisis une autre pièce dans la liste") + s + "Anneaux : l'orienter" + s + "Molette : sa taille" + s + "Suppr : la retirer";
    }

    // ================================================================== droite
    void BuildRight()
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        _right.AddChild(box); _statsBox = box;
        box.AddChild(Ui.Titre("Statistiques"));
        foreach (var (key, label, max) in StatKeys.Display)
        {
            var bar = new StatBar { Label = label, Max = max, TooltipText = AideStat(key) };
            _bars[key] = bar;
            box.AddChild(bar);
        }
        box.AddChild(new HSeparator());
        _charge = new ChargeBar { TooltipText = "Au-delà du repère, les pattes ne portent plus le corps : la bête ralentit." };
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
        box.AddChild(_missing); BuildSorties(box);
    }

    void RefreshRight()
    {
        var c = Creature; var s = c.Stats;
        foreach (var (key, _, _) in StatKeys.Display)
            _bars[key].Set(s[key], _prev.TryGetValue(key, out var p) ? p : s[key]);

        _charge.Set(s.Weight, s.Portance, _prevWeight, _prevPortance);
        _charge.Visible = !c.Aquatique;
        if (c.Aquatique)
        {
            _chargeAlert.Text = "";
            _chargeAlert.AddThemeColorOverride("font_color", Ui.OsTerne);
        }
        else if (s.Overloaded)
        {
            _chargeAlert.Text = $"SURCHARGE : les membres ne portent pas ce poids. Vitesse × {Ui.Nombre(s.LoadFactor, "0.00")} ({Mathf.RoundToInt((1f - s.LoadFactor) * 100f)} % plus lent).";
            _chargeAlert.AddThemeColorOverride("font_color", Ui.Rouge.Lightened(0.2f));
        }
        else
        {
            _chargeAlert.Text = s.Portance > 0 ? "" : "Aucune patte ne la porte.";
            _chargeAlert.AddThemeColorOverride("font_color", Ui.OsTerne);
        }

        _chargeAlert.Visible = _chargeAlert.Text != "";
        _measures.Text = $"Course {Ui.Nombre(c.RunSpeed, "0.0")} m/s   ·   Nage {Ui.Nombre(c.SwimSpeed, "0.0")} m/s\n"
                       + $"Portée {Ui.Nombre(c.Reach, "0.0")} m   ·   Saut {Ui.Nombre(c.JumpHeight, "0.0")} m";

        bool mouth = Blueprint.Def(Slots.Bouche) != null;
        _diet.Text = mouth ? Ui.Majuscule(string.Join(", ", s.Diet.Select(Ui.Aliment))) : "Pas de bouche : ne peut rien manger.";
        _diet.AddThemeColorOverride("font_color", mouth ? Ui.Os : Ui.Rouge.Lightened(0.2f));
        _caps.Text = s.Capabilities.Count > 0 ? string.Join("  ·  ", s.Capabilities.Select(Ui.Capacite)) : "Aucune";
        _caps.AddThemeColorOverride("font_color", s.Capabilities.Count > 0 ? Ui.Os : Ui.OsTerne);

        // Rien à signaler : le bouton « Explorer » allumé suffit.
        var missing = Blueprint.Missing(); _missing.Visible = missing.Count > 0 || c.Aquatique || c.Affalee;
        if (missing.Count == 0)
        {
            _missing.Text = c.Aquatique && c.Legs.Count == 0 && c.Stats.Has("rive") ? "Créature viable. Chez elle dans l'eau ; à terre, elle se hisse à coups de reins." : c.Aquatique ? "Créature viable, mais seulement dans l'eau : à terre, elle s'échoue et rampe." : c.Affalee ? "Créature viable. À terre, elle se hisse sur ses nageoires : deux fois plus lente." : "Créature viable. Elle peut explorer.";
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
        _scaleCaption.CustomMinimumSize = new Vector2(212, 0);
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
        row.AddChild(size); _blocTaille = size;
        row.AddChild(_traitTaille = new VSeparator());

        // Teinte : les bêtes portent leurs couleurs ; seuls les ornements et les anciennes peaux unies se teintent.
        var tint = Bloc("Teinte", out _titreTeinte);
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
        _robes = Ui.Bouton_("Robes d'origine", 12); Serre(_robes, 8, 4); _robes.Visible = false;
        _robes.TooltipText = "Cette créature date d'avant l'atelier : une peau unie recouvre les couleurs de ses pièces. Clique pour les lui rendre.";
        _robes.Pressed += () => SetSkin("naturelle"); sw.AddChild(_robes);
        tint.AddChild(sw);
        row.AddChild(tint); _blocTeinte = tint;
        row.AddChild(_traitTeinte = new VSeparator());

        // Nom, sauvegarde, chargement
        var file = Bloc("Nom", out _);
        var fileRow = new HBoxContainer();
        fileRow.AddThemeConstantOverride("separation", 6);
        _nameEdit = new LineEdit { CustomMinimumSize = new Vector2(168, 0), MaxLength = 24, PlaceholderText = "Chimère" };
        _nameEdit.AddThemeFontSizeOverride("font_size", 14);
        _nameEdit.TextChanged += t => { Blueprint.Name = t; _nomSaisi = true; };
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
        // La barre du bas ne montre que ce qui sert : la taille d'une pièce choisie, la teinte s'il y a un ornement à teinter.
        _blocTaille.Visible = _traitTaille.Visible = scalable && !ModePeinture;
        _blocTeinte.Visible = _traitTeinte.Visible = !ModePeinture && (CreatureAssembler.NormalizeSkin(Blueprint.Skin) != "naturelle" || Blueprint.Parts.Keys.Any(k => Blueprint.Def(k) is { Animal: "", Model: not null }));
        _scaleSlider.Editable = scalable;
        _scaleSlider.Modulate = scalable ? Colors.White : new Color(1, 1, 1, 0.4f);
        if (scalable)
        {
            _scaleSlider.MinValue = def.MinScale; _scaleSlider.MaxValue = def.MaxScale;
            _scaleSlider.SetValueNoSignal(Blueprint.ScaleOf(Selected));
            _scalePct.Text = Pct(Blueprint.ScaleOf(Selected));
            _scaleCaption.Text = $"TAILLE : {NomSlot(Selected).ToUpperInvariant()}";
        }
        else
        {
            _scalePct.Text = "—";
            _scaleCaption.Text = Selected == null ? "TAILLE : AUCUNE PIÈCE" : "TAILLE : LIBRE";
        }
        _scalePct.AddThemeColorOverride("font_color", scalable ? Ui.Os : Ui.OsTerne);

        for (int i = 0; i < _swatches.Count; i++)
        {
            var p = Palette[i];
            bool match = Mathf.Abs(p.h - Blueprint.Hue) < 0.005f && Mathf.Abs(p.s - Blueprint.Saturation) < 0.005f && Mathf.Abs(p.v - Blueprint.Value) < 0.005f;
            _swatches[i].SetPressedNoSignal(match);
        }
        bool ancienne = CreatureAssembler.NormalizeSkin(Blueprint.Skin) != "naturelle"; _robes.Visible = ancienne;
        _titreTeinte.Text = ancienne ? $"ANCIENNE PEAU : {CreatureAssembler.SkinLabel(Blueprint.Skin).ToUpperInvariant()}" : "TEINTE DES ORNEMENTS";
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
        // Corps changé pour un oiseau ou un nageur : l'emplacement du milieu n'existe plus, sa liste se referme.
        if (Selected is Slots.Milieu or Slots.PiedMilieu && !PartRegistry.OuvreMilieu(Blueprint.Def(Slots.Corps))) { Selected = null; ApplyHighlight(); }
        RefreshLeft();
        RefreshRight();
        RefreshBottom();
        RefreshLignee();
        RefreshPeinture();
    }
}
