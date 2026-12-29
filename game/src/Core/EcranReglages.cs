using System;
using Godot;
using Chimere.BuilderUi;
using Chimere.World;

namespace Chimere.Core;

/// <summary>
/// L'écran des réglages, le même depuis le titre et les pauses : image, caméra, son, et toutes les touches. Chaque changement
/// s'applique et se garde aussitôt. Se pose par-dessus l'écran qui l'ouvre, et lui rend la main en se fermant.
/// </summary>
public partial class EcranReglages : CanvasLayer
{
    static readonly Color Ivoire = new(0.95f, 0.93f, 0.87f), Pale = new(0.70f, 0.70f, 0.66f);
    Control _rend; Button _retour, _auto; readonly Button[] _qualites = new Button[3]; Label _ditQualite; CheckButton _plein;

    /// <summary>Ouvre l'écran ; en se fermant, il redonne le clavier au bouton qui l'a ouvert.</summary>
    public static void Ouvre(Node parent, Control rend) => parent.AddChild(new EcranReglages { Name = "Reglages", _rend = rend });

    public override void _Ready()
    {
        Layer = 60; ProcessMode = ProcessModeEnum.Always;
        var u = new ColorRect { Color = new Color(0.008f, 0.01f, 0.013f, 0.95f), Theme = Ui.CreerTheme() }; u.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(u);
        var centre = new CenterContainer(); centre.SetAnchorsPreset(Control.LayoutPreset.FullRect); u.AddChild(centre);
        var tout = new VBoxContainer(); tout.AddThemeConstantOverride("separation", 18); centre.AddChild(tout);
        var t = Hud.Texte(40, 10, Ivoire); t.Text = "RÉGLAGES"; t.HorizontalAlignment = HorizontalAlignment.Center; tout.AddChild(t);
        var rang = new HBoxContainer(); rang.AddThemeConstantOverride("separation", 22); tout.AddChild(rang);
        VBoxContainer Panneau(float large) { var p = new PanelContainer { CustomMinimumSize = new Vector2(large, 0) }; p.AddThemeStyleboxOverride("panel", Ui.Plat(Ui.Fond, Ui.Bord, 4, 24)); rang.AddChild(p); var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); p.AddChild(v); return v; }

        var g = Panneau(540);
        g.AddChild(Ui.Intertitre("Image"));
        var l = new HBoxContainer(); l.AddThemeConstantOverride("separation", 8); g.AddChild(l);
        Button Choix(string nom, Action a) { var b = Ui.Bouton_(nom, 16); b.ToggleMode = true; b.FocusMode = Control.FocusModeEnum.All; b.CustomMinimumSize = new Vector2(0, 40); b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; b.Pressed += () => { a(); Montre(); }; l.AddChild(b); Focus(b); return b; }
        _auto = Choix("Automatique", Reglages.ChoisitAuto);
        foreach (var q in new[] { Qualite.Basse, Qualite.Moyenne, Qualite.Haute }) _qualites[(int)q] = Choix(q.ToString(), () => Reglages.Choisit(q));
        _ditQualite = Ui.Texte("", 14, Ui.OsTerne); _ditQualite.AutowrapMode = TextServer.AutowrapMode.WordSmart; _ditQualite.CustomMinimumSize = new Vector2(480, 42); g.AddChild(_ditQualite);
        _plein = Bascule(g, "Plein écran   (F11)", Reglages.PleinEcran, x => { if (x != Reglages.PleinEcran) Reglages.BasculePleinEcran(); });

        g.AddChild(new HSeparator()); g.AddChild(Ui.Intertitre("Caméra"));
        var s = new HBoxContainer(); s.AddThemeConstantOverride("separation", 14); g.AddChild(s);
        var nomS = Ui.Texte("Sensibilité", 16); nomS.CustomMinimumSize = new Vector2(120, 0); s.AddChild(nomS);
        var c = new HSlider { MinValue = 0.2, MaxValue = 3, Step = 0.05, Value = Reglages.Sensibilite, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, 26) }; s.AddChild(c); Focus(c);
        var val = Ui.Texte("", 15, Ui.TurquoiseVif); val.CustomMinimumSize = new Vector2(52, 0); val.HorizontalAlignment = HorizontalAlignment.Right; s.AddChild(val);
        void Dit() => val.Text = $"{Reglages.Sensibilite * 100:0} %"; Dit(); c.ValueChanged += x => { Reglages.Sensibilite = (float)x; Dit(); };
        Bascule(g, "Inverser haut et bas", Reglages.InverseY, x => Reglages.InverseY = x);
        Bascule(g, "Rappel des touches au bas de l’écran", Reglages.Rappel, x => Reglages.Rappel = x);

        g.AddChild(new HSeparator()); g.AddChild(Ui.Intertitre("Son")); g.AddChild(new Son.ReglagesSon());

        var d = Panneau(430);
        void Touches(string titre, params (string touche, string quoi)[] lignes)
        {
            if (d.GetChildCount() > 0) d.AddChild(new HSeparator()); d.AddChild(Ui.Intertitre(titre));
            var gr = new GridContainer { Columns = 2 }; gr.AddThemeConstantOverride("h_separation", 18); gr.AddThemeConstantOverride("v_separation", 5); d.AddChild(gr);
            foreach (var (to, q) in lignes) { var a = Ui.Texte(to, 15, Ui.TurquoiseVif); a.CustomMinimumSize = new Vector2(150, 0); gr.AddChild(a); gr.AddChild(Ui.Texte(q, 15)); }
        }
        string z = Clavier.Deplacement;
        Touches("Sur la planète", ($"{z} ou flèches", "avancer, tourner"), ("Souris, molette", "regarder, s’éloigner"), ("Maj", "courir"), ("Espace", "sauter, s’envoler, remonter"), ("Ctrl", "à pas de loup, piquer, plonger"), ("E, tenir", "manger, boire"),
            ("Clic gauche ou F", "attaquer"), ("C", "appeler une bête"), ("X", "menacer"), ("N", "trouver le nid, y évoluer"), ("M", "carte"));
        Touches("Partout", ("Échap", "pause, retour"), ("F11", "plein écran"));
        d = Panneau(430);
        Touches("Cellule", ($"Souris ou {z}", "nager"), ("Clic ou Espace", "élan"), ("Clic droit ou E", "toxine"), ("O", "organites"));
        Touches("Atelier", ("Clic", "choisir une partie, la peindre"), ("Clic droit, tenir", "tourner autour de la bête"), ("Molette", "zoom, ou taille de la pièce"), ("Suppr", "retirer la pièce"), ("Ctrl + Z", "annuler"), ("Ctrl + F", "chercher une pièce"), ("Tab", "pièces ou peinture"));

        _retour = Ui.Bouton_("Retour", 19); _retour.CustomMinimumSize = new Vector2(320, 46); _retour.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; _retour.FocusMode = Control.FocusModeEnum.All; _retour.Pressed += Ferme; tout.AddChild(_retour); Focus(_retour);
        Montre(); _retour.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Le thème de l'atelier n'a pas de contour de sélection : au clavier, il en faut un.</summary>
    static void Focus(Control c) { if (c is Button) c.AddThemeStyleboxOverride("focus", Ui.Plat(Colors.Transparent, Ui.TurquoiseVif, 3, 0)); }

    CheckButton Bascule(VBoxContainer v, string nom, bool oui, Action<bool> a)
    {
        var b = new CheckButton { Text = nom, ButtonPressed = oui, FocusMode = Control.FocusModeEnum.All }; b.AddThemeFontSizeOverride("font_size", 16);
        foreach (var e in new[] { "font_color", "font_pressed_color", "font_hover_color", "font_hover_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(e, Ui.Os);
        foreach (var e in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(e, new StyleBoxEmpty());
        b.Toggled += x => a(x); v.AddChild(b); Focus(b); return b;
    }

    void Montre()
    {
        _auto.SetPressedNoSignal(Reglages.Auto); for (int i = 0; i < 3; i++) _qualites[i].SetPressedNoSignal(!Reglages.Auto && i == (int)Reglages.Qualite);
        string quoi = Reglages.Qualite switch { Qualite.Basse => "Image calculée à 62 %, ombres courtes, herbe clairsemée. Pour un ordinateur portable.", Qualite.Moyenne => "Image calculée à 85 %, ombres et herbe moins lointaines.", _ => "Tout. Demande une vraie carte graphique." };
        _ditQualite.Text = Reglages.Auto ? $"{Reglages.Qualite}, d’après ta carte ({Reglages.Carte}). {quoi}" : quoi;
    }

    public override void _Process(double delta) { if (_plein.ButtonPressed != Reglages.PleinEcran) _plein.SetPressedNoSignal(Reglages.PleinEcran); }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) { GetViewport().SetInputAsHandled(); Ferme(); }
    }

    void Ferme() { Reglages.Garde(); QueueFree(); if (IsInstanceValid(_rend) && _rend.IsVisibleInTree()) _rend.GrabFocus(); }
}
