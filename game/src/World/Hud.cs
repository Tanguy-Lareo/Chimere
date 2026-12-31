using System;
using Godot;

namespace Chimere.World;

/// <summary>Interface du monde : vignette, nom de zone, rappel des commandes, invite, pause, écran de mort.</summary>
public partial class Hud : CanvasLayer
{
    public event Action Reprendre, RetourBuilder, Quitter, Titre, Reapparaitre, AutreMonde;

    static readonly Color Ivoire = new(0.96f, 0.94f, 0.88f);

    ShaderMaterial _vignette;
    /// <summary>Assombrissement des bords : net au marais, à peine sensible sous un ciel clair.</summary>
    public void Vignette(float force) => _vignette.Regle("force", force);

    Label _sousZone, _nomLieu, _recit, _rangLieu, _compteur; ColorRect _filet; VBoxContainer _panneau; float _tLieu = 99; string _monde; Button _btnMonde, _btnAtelier; bool _partie; Control _son;
    Label _zone, _aide, _invite, _titre, _soustitre;
    ColorRect _voile, _noir;
    VBoxContainer _menu;
    Control _racine;
    Button _btnPrincipal;
    float _tZone = 99, _tAide, _tNoir = 1;
    bool _mort;
    public VBoxContainer Jauges { get; private set; }
    /// <summary>Rappel des touches : le joueur peut l'éteindre dans les réglages.</summary>
    public bool AideVisible { get => _aideVoulue && Core.Reglages.Rappel; set => _aideVoulue = value; }
    bool _aideVoulue = true;

    static Font Police(int espace, int graisse = 400)
    {
        var v = new FontVariation { BaseFont = new SystemFont { FontNames = new[] { "Cormorant Garamond", "Georgia", "DejaVu Serif", "serif" }, FontWeight = graisse } };
        v.SetSpacing(TextServer.SpacingType.Glyph, espace);
        return v;
    }

    /// <summary>Un peu de nuit sous les textes : en plein soleil, sur le feuillage, ils se perdaient. En coin (jauges) ou en pied (aide).</summary>
    static TextureRect Ombre(bool coin) => new()
    {
        MouseFilter = Control.MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
        Texture = new GradientTexture2D
        {
            Width = 128, Height = 128, Fill = coin ? GradientTexture2D.FillEnum.Radial : GradientTexture2D.FillEnum.Linear, FillFrom = coin ? Vector2.Zero : new Vector2(0, 1), FillTo = coin ? new Vector2(1, 0) : Vector2.Zero,
            Gradient = new Gradient { Offsets = new[] { 0f, 0.55f, 1f }, Colors = new[] { new Color(0.02f, 0.02f, 0.03f, coin ? 0.62f : 0.55f), new Color(0.02f, 0.02f, 0.03f, coin ? 0.42f : 0.26f), new Color(0.02f, 0.02f, 0.03f, 0) } },
        },
    };
    TextureRect _pied;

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
        _sang = new ColorRect { Material = new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; uniform float force = 0.0; void fragment(){ vec2 u=(UV-0.5)*vec2(1.0,0.92); float d=length(u)*1.42; COLOR=vec4(0.42,0.03,0.02, smoothstep(0.35,1.05,d)*force); }" } }, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _sang.SetAnchorsPreset(Control.LayoutPreset.FullRect); _racine.AddChild(_sang);
        _etiquettes = new Etiquette { MouseFilter = Control.MouseFilterEnum.Ignore }; _etiquettes.SetAnchorsPreset(Control.LayoutPreset.FullRect); _racine.AddChild(_etiquettes);
        _note = Texte(18, 1, new Color(0.62f, 0.90f, 0.86f)); _note.HorizontalAlignment = HorizontalAlignment.Center; _note.SetAnchorsPreset(Control.LayoutPreset.BottomWide); _note.OffsetTop = -186; _note.OffsetBottom = -160; _racine.AddChild(_note);

        _zone = Texte(34, 12, Ivoire);
        _zone.HorizontalAlignment = HorizontalAlignment.Center;
        _zone.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _zone.OffsetTop = 84; _zone.Modulate = Colors.Transparent;
        _racine.AddChild(_zone);

        _sousZone = Texte(18, 3, new Color(0.88f, 0.86f, 0.80f)); _sousZone.HorizontalAlignment = HorizontalAlignment.Center; _sousZone.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _sousZone.OffsetTop = 132; _sousZone.Modulate = Colors.Transparent; _racine.AddChild(_sousZone);
        _compteur = Texte(17, 1, new Color(0.94f, 0.93f, 0.88f, 0.9f)); _compteur.HorizontalAlignment = HorizontalAlignment.Right; _compteur.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        _compteur.OffsetLeft = -330; _compteur.OffsetRight = -34; _compteur.OffsetTop = 28; _racine.AddChild(_compteur);

        // Découverte : bandeau bas, nom du lieu et quelques mots.
        _panneau = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End, Modulate = Colors.Transparent }; _panneau.AddThemeConstantOverride("separation", 6);
        _panneau.SetAnchorsPreset(Control.LayoutPreset.BottomWide); _panneau.OffsetTop = -330; _panneau.OffsetBottom = -96; _racine.AddChild(_panneau);
        _rangLieu = Texte(15, 5, new Color(0.62f, 0.90f, 0.86f)); _nomLieu = Texte(36, 4, Ivoire); _recit = Texte(20, 0, new Color(0.90f, 0.88f, 0.82f));
        _filet = new ColorRect { Color = new Color(0.62f, 0.90f, 0.86f, 0.7f), CustomMinimumSize = new Vector2(120, 1), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        _recit.AutowrapMode = TextServer.AutowrapMode.WordSmart; _recit.CustomMinimumSize = new Vector2(720, 0); _recit.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        foreach (var l in new[] { _rangLieu, _nomLieu, _recit }) l.HorizontalAlignment = HorizontalAlignment.Center;
        _panneau.AddChild(_rangLieu); _panneau.AddChild(_nomLieu); _panneau.AddChild(_filet); _panneau.AddChild(_recit);

        _invite = Texte(20, 1, Ivoire);
        _invite.HorizontalAlignment = HorizontalAlignment.Center;
        _invite.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _invite.OffsetTop = -150; _invite.OffsetBottom = -120;
        _racine.AddChild(_invite);

        var pied = Ombre(false); pied.SetAnchorsPreset(Control.LayoutPreset.BottomWide); pied.OffsetTop = -96; _racine.AddChild(pied); _pied = pied;
        _aide = Texte(15, 1, new Color(0.94f, 0.93f, 0.88f, 0.95f));
        _aide.Text = Core.Clavier.Deplacement + "  se déplacer     Maj  sprint     Ctrl  pas de loup     Espace  saut     E  manger, boire     Clic  attaquer     X  menacer     Molette  distance     Échap  pause";
        _aide.HorizontalAlignment = HorizontalAlignment.Center;
        _aide.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _aide.OffsetTop = -44; _aide.OffsetBottom = -18; _aide.OffsetLeft = 40; _aide.OffsetRight = -40; _aide.AutowrapMode = TextServer.AutowrapMode.WordSmart; _aide.GrowVertical = Control.GrowDirection.Begin; _aide.VerticalAlignment = VerticalAlignment.Bottom;
        _racine.AddChild(_aide);

        Jauges = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        Jauges.Position = new Vector2(34, 30);
        Jauges.AddThemeConstantOverride("separation", 9);
        var ombre = Ombre(true); _racine.AddChild(ombre); _racine.AddChild(Jauges);
        Jauges.Resized += () => ombre.Size = new Vector2(Jauges.Size.X * 1.5f + 100, Jauges.Size.Y * 1.35f + 90);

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
        _btnAtelier = Bouton("Retour à l’atelier", () => RetourBuilder?.Invoke());
        _btnMonde = Bouton("Autre planète", () => AutreMonde?.Invoke()); _btnMonde.Visible = false;
        Button reglages = null; _son = reglages = Bouton("Réglages", () => Core.EcranReglages.Ouvre(this, reglages));
        Bouton("Écran titre", () => Titre?.Invoke()); Bouton("Quitter le jeu", () => Quitter?.Invoke());

        _noir = new ColorRect { Color = new Color(0.01f, 0.012f, 0.015f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _noir.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_noir);
        // Sans un mot, un écran noir de quelques secondes ressemble à un plantage.
        _forme = Texte(24, 3, new Color(0.70f, 0.70f, 0.66f)); _forme.Text = Core.Session.Planete is { } p ? $"{p.Nom} se forme…" : ""; _forme.HorizontalAlignment = HorizontalAlignment.Center; _forme.VerticalAlignment = VerticalAlignment.Center;
        _forme.SetAnchorsPreset(Control.LayoutPreset.FullRect); _noir.AddChild(_forme);
    }
    Label _forme;
    /// <summary>L'écran noir de l'entrée.</summary>
    public Control Noir => _noir;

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

    public void AnnonceZone(string nom, string sous = "") { _zone.Text = nom.ToUpperInvariant(); _sousZone.Text = sous; _tZone = 0; }
    /// <summary>Coup reçu : les bords rougissent.</summary>
    public void Coup(float force) => _coup = Mathf.Max(_coup, force);
    float _coup, _tNote = 99; ColorRect _sang; Label _note; Etiquette _etiquettes;
    public string DerniereNote => _note.Text;
    /// <summary>Message court, au-dessus de l'invite.</summary>
    /// <param name="tient">Secondes de plus à l'écran, pour ce qui se lit.</param>
    public void Note(string texte, float tient = 0) { _note.Text = texte; _tNote = -tient; }

    public void Etiquettes(Sauvages s, Camera3D cam, Joueur j) { _etiquettes.S = s; _etiquettes.Cam = cam; _etiquettes.J = j; if (s != null) _etiquettes.QueueRedraw(); }

    /// <summary>Nom, régime et vie des bêtes proches ou blessées.</summary>
    partial class Etiquette : Control
    {
        public Sauvages S; public Camera3D Cam; public Joueur J; readonly Font _p = Police(1);
        public override void _Draw()
        {
            if (S == null || Cam == null || !GodotObject.IsInstanceValid(Cam)) return;
            var vise = S.Devant(13f, 1.1f);   // aussi loin que porte l'appel : la jauge de confiance se remplit sous les yeux
            foreach (var b in S.Betes)
            {
                if (!b.Vivante) continue; float d = b.Pos.DistanceTo(J.GlobalPosition); bool nomme = b == vise || b.Allie && d < 9f, combat = b.TBlesse < 6f || b.Joueur && b.Etat is Etat.Attaque or Etat.Traque or Etat.Menace && d < 26f; if (!nomme && !combat || d > 40f) continue;
                var tete = b.Pos + Vector3.Up * (b.C.TopHeight + 0.35f); if (Cam.IsPositionBehind(tete)) continue; var e = Cam.UnprojectPosition(tete); float a = Mathf.Clamp((40f - d) / 12f, 0, 1);
                var c = b.Allie ? new Color(0.62f, 0.90f, 0.86f, a) : b.Joueur && b.Etat is Etat.Attaque or Etat.Traque or Etat.Menace ? new Color(0.95f, 0.45f, 0.34f, a) : new Color(0.96f, 0.94f, 0.88f, a);
                if (nomme || combat) DrawStringOutline(_p, e + new Vector2(-150, -9), $"{b.E.Nom}", HorizontalAlignment.Center, 300, 16, 6, new Color(0.02f, 0.02f, 0.03f, 0.5f * a));
                DrawString(_p, e + new Vector2(-150, -9), $"{b.E.Nom}", HorizontalAlignment.Center, 300, 16, c);
                if (nomme) { var t = b.Allie ? "alliée" : b.E.Unique ? "grand prédateur" : Combat.Dit(b.E.Regime); DrawStringOutline(_p, e + new Vector2(-150, 6), t, HorizontalAlignment.Center, 300, 13, 5, new Color(0.02f, 0.02f, 0.03f, 0.5f * a)); DrawString(_p, e + new Vector2(-150, 6), t, HorizontalAlignment.Center, 300, 13, c with { A = 0.85f * a }); }
                if (b.Vie < b.E.Vie - 0.5f || combat) { DrawRect(new Rect2(e.X - 36, e.Y + 11, 72, 5), new Color(0.02f, 0.024f, 0.028f, 0.7f * a)); DrawRect(new Rect2(e.X - 35, e.Y + 12, 70 * Mathf.Clamp(b.Vie / b.E.Vie, 0, 1), 3), new Color(0.80f, 0.26f, 0.22f, a)); }
                float l = S.Lien(b.E); if (nomme && !b.Allie && l > 0.02f) { DrawRect(new Rect2(e.X - 36, e.Y + 19, 72, 6), new Color(0.02f, 0.024f, 0.028f, 0.6f * a)); DrawRect(new Rect2(e.X - 35, e.Y + 20, 70 * l, 4), new Color(0.45f, 0.85f, 0.78f, a)); }
            }
        }
    }
    public void Compteur(string texte) => _compteur.Text = texte;
    public void Decouverte(string nom, string recit, string rang) { _rangLieu.Text = $"DÉCOUVERTE  {rang}"; _nomLieu.Text = nom; _recit.Text = recit; _tLieu = 0; }
    /// <summary>Grand événement, dans le même bandeau qu'une découverte.</summary>
    public void Annonce(string rang, string nom, string recit) { _rangLieu.Text = rang; _nomLieu.Text = nom; _recit.Text = recit; _tLieu = 0; }
    string _nidDit;
    /// <summary>Aide de la touche N, qui change quand on est au nid.</summary>
    public void AideNid(string t) { _aide.Text = _nidDit == null ? _aide.Text.Replace("Échap  pause", t + "     Échap  pause") : _aide.Text.Replace(_nidDit, t); _nidDit = t; }
    /// <summary>Retire à l'instant le bandeau de découverte (prises de vue).</summary>
    public void EffaceDecouverte() => _tLieu = 99;
    /// <summary>Dernier titre annoncé (lieu, âge, événement).</summary>
    public string Bandeau => _nomLieu.Text;
    public bool DecouverteVisible => _tLieu < 9f;
    /// <summary>Nom de la planète, ou rien sur l'île de test.</summary>
    public void Monde(string nom)
    {
        _monde = nom; _btnMonde.Visible = nom != null;
        if (nom != null) _aide.Text = _aide.Text.Replace("Molette  distance", "C  appeler     M  carte");
    }
    /// <summary>La bête a des ailes : l'aide le dit.</summary>
    public void AideVol(bool vole) => _aide.Text = _aide.Text.Replace("     Ctrl  pas de loup", "").Replace("Espace  saut", vole ? "Espace  saut, vol     Ctrl  piquer" : "Espace  saut, planer     Ctrl  piquer");
    /// <summary>La bête vit dans l'eau : l'aide le dit.</summary>
    public void AideNage() => _aide.Text = _aide.Text.Replace("     Ctrl  pas de loup", "").Replace("Espace  saut", "Ctrl  plonger     Espace  monter");
    public void Invite(string texte) { if (_invite.Text != texte) _invite.Text = texte; }
    public void LeveNoir() => _tNoir = 0.999f;
    public void NoirImmediat(bool noir) { _tNoir = noir ? 1f : 0f; _noir.Color = _noir.Color with { A = _tNoir }; }

    /// <summary>Une lignée est en jeu : pas de détour par l'atelier libre, qui l'abandonnerait, et la pause dit que tout est gardé.</summary>
    public void EnPartie() { _partie = true; _btnAtelier.Visible = false; }

    public void MontrePause(bool oui)
    {
        _mort = false; _son.Visible = true;
        _titre.Text = "PAUSE"; _soustitre.Text = _monde == null ? "L’île attend." : _partie ? $"{_monde} attend. Ta partie est gardée." : $"{_monde} attend."; _btnPrincipal.Text = "Reprendre";
        _voile.Visible = oui;
        if (oui) _btnPrincipal.GrabFocus();
    }

    public void MontreMort(string cause)
    {
        _mort = true; _son.Visible = false;
        _titre.Text = "TA CHIMÈRE EST MORTE"; _soustitre.Text = cause; _btnPrincipal.Text = "Renaître";
        _voile.Visible = true; _btnPrincipal.GrabFocus();
        // Un saut ou un coup lancé à l'instant de la mort ne doit pas faire renaître avant qu'on ait lu pourquoi.
        var l = new System.Collections.Generic.List<Button>(); foreach (var n in _menu.GetChildren()) if (n is Button { Disabled: false } b) l.Add(b);
        foreach (var b in l) { b.AddThemeStyleboxOverride("disabled", b.GetThemeStylebox("normal")); b.AddThemeColorOverride("font_disabled_color", b.GetThemeColor("font_color")); b.Disabled = true; }
        GetTree().CreateTimer(0.6f).Timeout += () => { foreach (var b in l) if (IsInstanceValid(b)) b.Disabled = false; };
    }

    /// <summary>Simule le bouton « Renaître » (essais automatiques).</summary>
    public void Emet() => Reapparaitre?.Invoke();

    public void CacheMort() { _mort = false; _voile.Visible = false; }

    public override void _Process(double delta)
    {
        using var _poste = Chrono.Poste("interface");
        float dt = (float)delta;
        _tZone += dt; _tAide += dt;
        float a = Mathf.Min(Bruit.Lisse(0f, 1.2f, _tZone), Bruit.Lisse(5f, 3.2f, _tZone));
        _zone.Modulate = _sousZone.Modulate = new Color(1, 1, 1, a);
        _coup = Mathf.MoveToward(_coup, 0, dt * 1.6f); _sang.Visible = _coup > 0.01f; ((ShaderMaterial)_sang.Material).Regle("force", _coup);
        _tNote += dt; float haut = _tLieu < 9f ? -372 : -186; _note.OffsetTop = haut; _note.OffsetBottom = haut + 26; _note.Modulate = new Color(1, 1, 1, Bruit.Lisse(3.2f, 2.3f, _tNote));
        _tLieu += dt; float d = Mathf.Min(Bruit.Lisse(0f, 0.8f, _tLieu), Bruit.Lisse(9f, 7.4f, _tLieu)); _panneau.Modulate = new Color(1, 1, 1, d); _invite.Modulate = new Color(1, 1, 1, Mathf.Max(0, 1 - 8 * d));   // l'invite attend que le bandeau, au même endroit, soit effacé
        _aide.Modulate = new Color(1, 1, 1, AideVisible ? Mathf.Lerp(0.6f, 1f, Bruit.Lisse(40f, 30f, _tAide)) : 0f); _pied.Modulate = _aide.Modulate;
        if (_tNoir < 1f && _tNoir > 0f) { _tNoir = Mathf.Max(0, _tNoir - dt * 0.8f); _noir.Color = _noir.Color with { A = _tNoir }; }
        _noir.Visible = _tNoir > 0; _forme.Modulate = new Color(1, 1, 1, _tNoir >= 1f ? 1f : Bruit.Lisse(0.6f, 1f, _tNoir));
    }
}
