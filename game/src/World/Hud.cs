using System;
using Godot;

namespace Chimere.World;

/// <summary>Interface du monde : vignette, nom de zone, rappel des commandes, invite, pause, écran de mort.</summary>
public partial class Hud : CanvasLayer
{
    public event Action Reprendre, RetourBuilder, Quitter, Reapparaitre;

    static readonly Color Ivoire = new(0.96f, 0.94f, 0.88f);

    ShaderMaterial _vignette;
    /// <summary>Assombrissement des bords : net au marais, à peine sensible sous un ciel clair.</summary>
    public void Vignette(float force) => _vignette.SetShaderParameter("force", force);

    Label _zone, _aide, _invite, _titre, _soustitre;
    ColorRect _voile, _noir;
    VBoxContainer _menu;
    Control _racine;
    Button _btnPrincipal;
    float _tZone = 99, _tAide, _tNoir = 1;
    bool _mort;
    public VBoxContainer Jauges { get; private set; }
    public bool AideVisible = true;

    static Font Police(int espace, int graisse = 400)
    {
        var v = new FontVariation { BaseFont = new SystemFont { FontNames = new[] { "Cormorant Garamond", "Georgia", "DejaVu Serif", "serif" }, FontWeight = graisse } };
        v.SetSpacing(TextServer.SpacingType.Glyph, espace);
        return v;
    }

    public static Label Texte(int taille, int espace, Color c)
    {
        var l = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontOverride("font", Police(espace));
        l.AddThemeFontSizeOverride("font_size", taille);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_shadow_color", new Color(0.02f, 0.02f, 0.03f, 0.62f));
        l.AddThemeConstantOverride("shadow_offset_y", 1); l.AddThemeConstantOverride("shadow_offset_x", 0);
        l.AddThemeConstantOverride("shadow_outline_size", 9);
        return l;
    }

    public override void _Ready()
    {
        Layer = 5;
        ProcessMode = ProcessModeEnum.Always;
        _racine = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _racine.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_racine);

        // Vignette discrète.
        var sh = new Shader { Code = "shader_type canvas_item; uniform float force = 0.3; void fragment(){ vec2 u=(UV-0.5)*vec2(1.0,0.92); float d=length(u)*1.42; COLOR=vec4(0.004,0.006,0.009, smoothstep(0.62,1.20,d)*force); }" };
        var vig = new ColorRect { Material = _vignette = new ShaderMaterial { Shader = sh }, MouseFilter = Control.MouseFilterEnum.Ignore };
        vig.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _racine.AddChild(vig);

        _zone = Texte(34, 12, Ivoire);
        _zone.HorizontalAlignment = HorizontalAlignment.Center;
        _zone.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _zone.OffsetTop = 84; _zone.Modulate = Colors.Transparent;
        _racine.AddChild(_zone);

        _invite = Texte(20, 1, Ivoire);
        _invite.HorizontalAlignment = HorizontalAlignment.Center;
        _invite.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _invite.OffsetTop = -150; _invite.OffsetBottom = -120;
        _racine.AddChild(_invite);

        _aide = Texte(15, 1, new Color(0.94f, 0.93f, 0.88f, 0.95f));
        _aide.Text = "ZQSD  se déplacer     Maj  sprint     Espace  saut     E  manger, boire     Clic gauche  attaquer     Molette  distance     Échap  pause";
        _aide.HorizontalAlignment = HorizontalAlignment.Center;
        _aide.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _aide.OffsetTop = -44; _aide.OffsetBottom = -18;
        _racine.AddChild(_aide);

        Jauges = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        Jauges.Position = new Vector2(34, 30);
        Jauges.AddThemeConstantOverride("separation", 9);
        _racine.AddChild(Jauges);

        // Pause et mort : même panneau.
        _voile = new ColorRect { Color = new Color(0.008f, 0.01f, 0.013f, 0.72f), Visible = false };
        _voile.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_voile);
        var centre = new CenterContainer();
        centre.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _voile.AddChild(centre);
        _menu = new VBoxContainer { CustomMinimumSize = new Vector2(360, 0) };
        _menu.AddThemeConstantOverride("separation", 10);
        centre.AddChild(_menu);
        _titre = Texte(40, 10, Ivoire); _titre.HorizontalAlignment = HorizontalAlignment.Center;
        _soustitre = Texte(19, 1, new Color(0.62f, 0.61f, 0.57f)); _soustitre.HorizontalAlignment = HorizontalAlignment.Center;
        _menu.AddChild(_titre); _menu.AddChild(_soustitre);
        _menu.AddChild(new Control { CustomMinimumSize = new Vector2(0, 22) });
        _btnPrincipal = Bouton("Reprendre", () => { if (_mort) Reapparaitre?.Invoke(); else Reprendre?.Invoke(); });
        Bouton("Retour au builder", () => RetourBuilder?.Invoke());
        Bouton("Quitter", () => Quitter?.Invoke());

        _noir = new ColorRect { Color = new Color(0.01f, 0.012f, 0.015f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _noir.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_noir);
    }

    Button Bouton(string texte, Action action)
    {
        var b = new Button { Text = texte, CustomMinimumSize = new Vector2(0, 46), FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontOverride("font", Police(2));
        b.AddThemeFontSizeOverride("font_size", 20);
        b.AddThemeColorOverride("font_color", new Color(0.72f, 0.70f, 0.65f));
        b.AddThemeColorOverride("font_hover_color", new Color(0.95f, 0.91f, 0.82f));
        b.AddThemeColorOverride("font_focus_color", new Color(0.95f, 0.91f, 0.82f));
        StyleBoxFlat S(float a, float bord) => new() { BgColor = new Color(0.07f, 0.078f, 0.086f, a), BorderColor = new Color(0.45f, 0.42f, 0.36f, bord), BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1 };
        b.AddThemeStyleboxOverride("normal", S(0.75f, 0.25f)); b.AddThemeStyleboxOverride("hover", S(0.95f, 0.8f));
        b.AddThemeStyleboxOverride("pressed", S(1f, 1f)); b.AddThemeStyleboxOverride("focus", S(0f, 0.8f));
        b.Pressed += action;
        _menu.AddChild(b);
        return b;
    }

    public void AnnonceZone(string nom) { _zone.Text = nom.ToUpperInvariant(); _tZone = 0; }
    public void Invite(string texte) { if (_invite.Text != texte) _invite.Text = texte; }
    public void LeveNoir() => _tNoir = 0.999f;
    public void NoirImmediat(bool noir) { _tNoir = noir ? 1f : 0f; _noir.Color = _noir.Color with { A = _tNoir }; }

    public void MontrePause(bool oui)
    {
        _mort = false;
        _titre.Text = "PAUSE"; _soustitre.Text = "L’île attend."; _btnPrincipal.Text = "Reprendre";
        _voile.Visible = oui;
        if (oui) _btnPrincipal.GrabFocus();
    }

    public void MontreMort(string cause)
    {
        _mort = true;
        _titre.Text = "TA CHIMÈRE EST MORTE"; _soustitre.Text = cause; _btnPrincipal.Text = "Renaître";
        _voile.Visible = true; _btnPrincipal.GrabFocus();
    }

    /// <summary>Simule le bouton « Renaître » (essais automatiques).</summary>
    public void Emet() => Reapparaitre?.Invoke();

    public void CacheMort() { _mort = false; _voile.Visible = false; }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _tZone += dt; _tAide += dt;
        float a = Mathf.Min(Bruit.Lisse(0f, 1.2f, _tZone), Bruit.Lisse(5f, 3.2f, _tZone));
        _zone.Modulate = new Color(1, 1, 1, a);
        _aide.Modulate = new Color(1, 1, 1, AideVisible ? Mathf.Lerp(0.32f, 1f, Bruit.Lisse(16f, 11f, _tAide)) : 0f);
        if (_tNoir < 1f && _tNoir > 0f) { _tNoir = Mathf.Max(0, _tNoir - dt * 0.8f); _noir.Color = _noir.Color with { A = _tNoir }; }
        _noir.Visible = _tNoir > 0;
    }
}
