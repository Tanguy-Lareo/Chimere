using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.BuilderUi;
using Chimere.World;

namespace Chimere.Cellule;

/// <summary>Barre fine et légende, dans l'esprit des jauges du monde.</summary>
public partial class JaugeCellule : Control
{
    public string Nom; public Color Teinte; public float Valeur, Montre; public int Crans; public string Droite = "";
    static readonly Color Fond = new(0.02f, 0.03f, 0.035f, 0.55f), Ivoire = new(0.94f, 0.92f, 0.86f, 0.92f);
    public override void _Ready() { CustomMinimumSize = new Vector2(230, 27); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d) { Montre = Mathf.Lerp(Montre, Valeur, 1f - Mathf.Exp(-7f * (float)d)); QueueRedraw(); }
    public override void _Draw()
    {
        var f = ThemeDB.FallbackFont; float w = Size.X;
        DrawString(f, new Vector2(1, 14), Nom, HorizontalAlignment.Left, -1, 13, new Color(0, 0, 0, 0.6f)); DrawString(f, new Vector2(0, 13), Nom, HorizontalAlignment.Left, -1, 13, Ivoire);
        if (Droite != "") DrawString(f, new Vector2(0, 13), Droite, HorizontalAlignment.Right, w, 13, Ivoire);
        DrawRect(new Rect2(0, 19, w, 5), Fond); DrawRect(new Rect2(0, 19, w * Mathf.Clamp(Montre, 0, 1), 5), Teinte);
        for (int i = 1; i < Crans; i++) DrawRect(new Rect2(w * i / Crans, 19, 1, 5), new Color(0, 0, 0, 0.5f));
    }
}

/// <summary>Écran de jeu, menus, écran d'organites et choix final du mode cellule.</summary>
public partial class InterfaceCellule : CanvasLayer
{
    PhaseCellule _m; Control _racine, _jeu, _calque; JaugeCellule _croissance, _vie, _souffle; Label _adn, _taille, _palier, _titre, _sous, _aide, _alerte; ColorRect _noir;
    readonly List<(Label L, Vector2 P, float T, int Adn)> _mots = new(); float _tTitre = 99, _tNoir = 1; bool _noirVoulu;
    Control _ecran; public bool Ecran => _ecran != null;
    static readonly Color Ivoire = new(0.96f, 0.94f, 0.88f), Pale = new(0.78f, 0.77f, 0.71f);

    public void Prepare(PhaseCellule m)
    {
        _m = m; Layer = 5; ProcessMode = ProcessModeEnum.Always;
        _racine = Plein(new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Ui.CreerTheme() }); AddChild(_racine);
        var sh = new Shader { Code = "shader_type canvas_item; void fragment(){ vec2 u=(UV-0.5)*vec2(1.0,0.92); COLOR=vec4(0.004,0.012,0.014, smoothstep(0.62,1.20,length(u)*1.42)*0.42); }" };
        _racine.AddChild(Plein(new ColorRect { Material = new ShaderMaterial { Shader = sh }, MouseFilter = Control.MouseFilterEnum.Ignore }));
        _calque = Plein(new Control { MouseFilter = Control.MouseFilterEnum.Ignore }); _calque.Draw += DessineCalque; _racine.AddChild(_calque);
        _jeu = Plein(new Control { MouseFilter = Control.MouseFilterEnum.Ignore }); _racine.AddChild(_jeu);
        var g = new VBoxContainer { Position = new Vector2(34, 30), MouseFilter = Control.MouseFilterEnum.Ignore }; g.AddThemeConstantOverride("separation", 9); _jeu.AddChild(g);
        g.AddChild(_croissance = new JaugeCellule { Nom = "Croissance", Teinte = new Color(0.62f, 0.72f, 0.40f), Crans = 4 }); g.AddChild(_vie = new JaugeCellule { Nom = "Membrane", Teinte = new Color(0.86f, 0.66f, 0.50f) }); g.AddChild(_souffle = new JaugeCellule { Nom = "Souffle", Teinte = new Color(0.44f, 0.72f, 0.70f) });
        _adn = Hud.Texte(24, 1, new Color(0.70f, 0.94f, 0.90f)); g.AddChild(_adn);
        _taille = Hud.Texte(24, 1, Ivoire); _palier = Hud.Texte(16, 2, Pale);
        foreach (var (l, y) in new[] { (_taille, 26f), (_palier, 60f) }) { l.HorizontalAlignment = HorizontalAlignment.Right; l.SetAnchorsPreset(Control.LayoutPreset.TopRight); l.OffsetLeft = -430; l.OffsetRight = -34; l.OffsetTop = y; _jeu.AddChild(l); }
        _titre = Hud.Texte(38, 12, Ivoire); _sous = Hud.Texte(19, 1, new Color(0.88f, 0.86f, 0.80f));
        foreach (var (l, y) in new[] { (_titre, 116f), (_sous, 172f) }) { l.HorizontalAlignment = HorizontalAlignment.Center; l.SetAnchorsPreset(Control.LayoutPreset.TopWide); l.OffsetTop = y; l.Modulate = Colors.Transparent; _jeu.AddChild(l); }
        _alerte = Hud.Texte(20, 1, Ivoire); _aide = Hud.Texte(15, 1, new Color(0.94f, 0.93f, 0.88f, 0.95f));
        Aide();
        foreach (var (l, y) in new[] { (_alerte, -130f), (_aide, -44f) }) { l.HorizontalAlignment = HorizontalAlignment.Center; l.SetAnchorsPreset(Control.LayoutPreset.BottomWide); l.OffsetTop = y; l.OffsetBottom = y + 26; _jeu.AddChild(l); }
        _noir = Plein(new ColorRect { Color = new Color(0.01f, 0.02f, 0.022f), MouseFilter = Control.MouseFilterEnum.Ignore }); AddChild(_noir);
    }

    /// <summary>La toxine n'est citée qu'à celle qui en porte.</summary>
    void Aide() => _aide.Text = $"Souris ou {Core.Clavier.Deplacement}  nager     Clic ou Espace  élan     {(_aToxine ? "Clic droit ou E  toxine     " : "")}O  organites     Échap  pause";
    bool _aToxine;

    static T Plein<T>(T c) where T : Control { c.SetAnchorsPreset(Control.LayoutPreset.FullRect); return c; }
    public void Jeu(bool visible) => _jeu.Visible = visible;
    public bool Noire => _tNoir > 0;
    /// <summary>La scène se prépare encore : le noir tient, le titre du palier attend.</summary>
    public bool Retenue;
    public void SansNoir() { _tNoir = 0; _noir.Visible = false; }
    public void Annonce(string nom, string sous) { _titre.Text = nom.ToUpperInvariant(); _sous.Text = sous; _tTitre = 0; }

    public void Mot(string texte, Vector2 monde, Color c)
    {
        // Plusieurs prises coup sur coup : un seul gain, qui grandit.
        int adn = texte.StartsWith('+') && texte.EndsWith(" ADN") && int.TryParse(texte[1..^4], out int n) ? n : 0;
        if (adn > 0 && _mots.FindIndex(m => m.Adn > 0 && m.T < 0.9f && m.P.DistanceTo(monde) < 6f) is >= 0 and var k)
        {
            var m = _mots[k]; m.Adn += adn; m.L.Text = $"+{m.Adn} ADN"; m.L.ResetSize(); _mots.RemoveAt(k); _mots.Add((m.L, monde, Mathf.Min(m.T, 0.3f), m.Adn)); return;
        }
        var l = Hud.Texte(18, 1, c); l.Text = texte; _jeu.AddChild(l); _mots.Add((l, monde, 0, adn)); if (_mots.Count > 7) { _mots[0].L.QueueFree(); _mots.RemoveAt(0); }
    }

    /// <summary>Deux textes ne se couvrent jamais : le plus récent garde sa place, l'ancien monte ; contre le haut de l'écran, il passe dessous.</summary>
    void Ecarte()
    {
        for (int i = _mots.Count - 2; i >= 0; i--)
        {
            var l = _mots[i].L; float y0 = l.Position.Y, pas = -1;
            for (int essai = 0; essai < 16; essai++)
            {
                var gene = _mots.Skip(i + 1).Select(m => m.L).FirstOrDefault(o => o.GetRect().Intersects(l.GetRect())); if (gene == null) break;
                float y = pas < 0 ? gene.Position.Y - l.Size.Y - 1 : gene.Position.Y + gene.Size.Y + 1; if (pas < 0 && y < 92) { pas = 1; y = y0; }
                l.Position = l.Position with { Y = y };
            }
        }
    }
    /// <summary>Pour les essais : les textes flottants, et combien se couvrent.</summary>
    public (string[] Textes, int Couverts) Flottants() { var l = _mots.Select(m => m.L).ToList(); return (l.Select(x => x.Text).ToArray(), l.SelectMany((a, i) => l.Skip(i + 1).Where(b => a.GetRect().Intersects(b.GetRect()))).Count()); }

    public void EffaceMots() { foreach (var m in _mots) m.L.QueueFree(); _mots.Clear(); }

    Vector2 VersEcran(Vector2 p) => _m.Cam.UnprojectPosition(new Vector3(p.X, p.Y, 0)) * (_racine.Size / _m.GetViewport().GetVisibleRect().Size);

    public override void _Process(double delta)
    {
        _aide.Visible = Core.Reglages.Rappel;
        if (_m?.Eco == null) return; float dt = (float)delta; var e = _m.Eco; var j = e.Joueur;
        if (Retenue) { _tNoir = 1; _tTitre = 0; } else _tNoir = Mathf.Max(0, _tNoir - dt * 0.9f); _noir.Visible = _tNoir > 0; _noir.Color = _noir.Color with { A = _tNoir };
        _croissance.Valeur = e.Croissance; _adn.Text = $"{Mathf.FloorToInt(e.Adn)}  ADN"; if (_aToxine != (e.Plan.Nombre(Organite.Toxine) > 0)) { _aToxine = !_aToxine; Aide(); } if (j != null) { _vie.Valeur = j.Vie / j.VieMax; _souffle.Valeur = j.Souffle / 100f; }
        _taille.Text = Paliers.Mesure(e.Palier, e.Croissance); _palier.Text = $"{e.P.Nom}  ·  {e.Palier + 1} / 5";
        _tTitre += dt; float a = Mathf.Min(Bruit.Lisse(0.3f, 1.6f, _tTitre), Bruit.Lisse(6.5f, 4.8f, _tTitre)); _titre.Modulate = _sous.Modulate = new Color(1, 1, 1, a);
        for (int i = _mots.Count - 1; i >= 0; i--)
        {
            var (l, p, t, adn) = _mots[i]; t += dt; if (t > 2.2f) { l.QueueFree(); _mots.RemoveAt(i); continue; }
            _mots[i] = (l, p, t, adn); var q = VersEcran(p + new Vector2(0, t * 1.1f)); l.Position = new Vector2(Mathf.Clamp(q.X - l.Size.X / 2, 12, _racine.Size.X - l.Size.X - 12), Mathf.Clamp(q.Y - 30, q.X < 400 ? 200 : 92, _racine.Size.Y - 90)); l.Modulate = new Color(1, 1, 1, Mathf.Min(1, (2.2f - t) * 1.4f));
        }
        Ecarte();
        _alerte.Text = e.Vivant && e.Betes.Any(b => b.Hote == j) ? "Quelque chose te boit. Élance-toi, encore et encore." : e.Vivant && j.Vie < j.VieMax * 0.3f ? "Ta membrane cède." : e.Vivant && e.Adn >= 12 && e.Temps < 240 && _m.Eco.Plan.Poses.Count < 3 ? "Assez d’ADN pour un organite : touche O." : e.Vivant && e.Palier == 0 && e.Croissance < 0.06f ? e.Plan.Regime switch { Regime.Chair => "Ce qui est plus petit que toi se mange. Va dessus, la bouche en avant.", Regime.Deux => "Algues, lambeaux, plus petits que toi : tout se mange. Va dessus, la bouche en avant.", _ => "Les algues sont ton repas. Nage dessus, la bouche en avant." } : "";
        _aide.Modulate = new Color(1, 1, 1, Mathf.Lerp(0.6f, 1f, Bruit.Lisse(40f, 30f, e.Temps))); _calque.QueueRedraw();
    }

    // ---------- Menaces au bord de l'écran, et pastilles de l'écran d'organites ----------

    void DessineCalque()
    {
        if (_choix) { DessinePastilles(); return; } if (_ecran != null || !_m.Eco.Vivant || !_m.Eco.Joueur.T.Voit) return;
        var s = _calque.Size; var c = s / 2;
        foreach (var b in _m.Eco.Menaces(34))
        {
            var p = VersEcran(b.Pos); if (new Rect2(Vector2.Zero, s).Grow(-20).HasPoint(p)) continue;
            var d = (p - c).Normalized(); float k = Mathf.Min((c.X - 46) / Mathf.Max(Mathf.Abs(d.X), 1e-3f), (c.Y - 60) / Mathf.Max(Mathf.Abs(d.Y), 1e-3f)); var q = c + d * k; var n = d.Orthogonal(); float l = Mathf.Clamp(1.3f - (b.Pos - _m.Eco.Joueur.Pos).Length() / 34f, 0.25f, 1);
            _calque.DrawColoredPolygon(new[] { q + d * 13, q - d * 5 + n * 9, q - d * 1, q - d * 5 - n * 9 }, new Color(0.88f, 0.42f, 0.32f, l * 0.9f));
        }
    }

    // ---------- Panneaux ----------

    /// <summary>
    /// Boutons sourds un instant. On s'élance d'un clic ou d'un coup d'espace : celui qui part au moment où l'écran paraît choisissait à la place du joueur.
    /// </summary>
    void Sourd(Control c, float duree)
    {
        var l = c.FindChildren("*", "Button", true, false).OfType<Button>().ToArray();
        foreach (var b in l) { b.AddThemeStyleboxOverride("disabled", b.GetThemeStylebox("normal")); b.AddThemeColorOverride("font_disabled_color", b.GetThemeColor("font_color")); b.Disabled = true; }
        GetTree().CreateTimer(duree).Timeout += () => { foreach (var b in l) if (IsInstanceValid(b)) b.Disabled = false; };
    }

    void Ouvre(Control c) { Ferme(); _ecran = c; _racine.AddChild(c); _jeu.Visible = false; }
    public void Ferme() { _ecran?.QueueFree(); _ecran = null; _choix = false; _jeu.Visible = true; _choisi = null; }

    Control Voile(out VBoxContainer col, float opacite = 0.72f, int largeur = 0)
    {
        var v = Plein(new ColorRect { Color = new Color(0.006f, 0.016f, 0.018f, opacite) }); var c = Plein(new CenterContainer()); v.AddChild(c); col = new VBoxContainer { CustomMinimumSize = new Vector2(largeur, 0) }; col.AddThemeConstantOverride("separation", 12); c.AddChild(col); return v;
    }

    static Label Ligne(string t, int taille, int espace, Color c) { var l = Hud.Texte(taille, espace, c); l.Text = t; l.HorizontalAlignment = HorizontalAlignment.Center; return l; }

    Button Choix(string titre, string texte, string bas, Action a)
    {
        var b = new Button { CustomMinimumSize = new Vector2(300, 210), FocusMode = Control.FocusModeEnum.All };
        StyleBoxFlat S(float f, Color bord) { var x = Ui.Plat(new Color(0.045f, 0.06f, 0.064f, f), bord, 4, 14); return x; }
        b.AddThemeStyleboxOverride("normal", S(0.88f, Ui.Bord)); b.AddThemeStyleboxOverride("hover", S(0.97f, Ui.Turquoise)); b.AddThemeStyleboxOverride("pressed", S(1, Ui.TurquoiseVif)); b.AddThemeStyleboxOverride("focus", S(0.0f, Ui.Turquoise));
        var v = Plein(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center }); v.OffsetLeft = 20; v.OffsetRight = -20; v.OffsetTop = 14; v.OffsetBottom = -14; v.AddThemeConstantOverride("separation", 10); b.AddChild(v);
        var t = Ligne(titre, 27, 3, Ivoire); var d = Ligne(texte, 17, 0, new Color(0.84f, 0.82f, 0.76f)); d.AutowrapMode = TextServer.AutowrapMode.WordSmart; d.CustomMinimumSize = new Vector2(250, 0); var e = Ligne(bas, 14, 1, new Color(0.60f, 0.86f, 0.82f)); e.AutowrapMode = TextServer.AutowrapMode.WordSmart; e.CustomMinimumSize = new Vector2(250, 0);
        v.AddChild(t); v.AddChild(d); v.AddChild(e); b.Pressed += a; return b;
    }

    Button Bouton(VBoxContainer col, string t, Action a) { var b = Ui.Bouton_(t, 17); b.CustomMinimumSize = new Vector2(320, 44); b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; b.FocusMode = Control.FocusModeEnum.All; b.Pressed += a; col.AddChild(b); return b; }

    public void Debut(Action<Regime> choisi)
    {
        var v = Voile(out var col, 0.42f); col.AddChild(Ligne("CELLULE", 58, 22, Ivoire)); col.AddChild(Ligne("Au début, il n’y a que la faim. Avec quoi manges-tu ?", 21, 1, Pale)); col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 18) });
        var h = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; h.AddThemeConstantOverride("separation", 22); col.AddChild(h);
        h.AddChild(Choix("Brouteuse", "Un entonnoir de cils. Les algues ne fuient pas, mais tout le monde sait où te trouver.", "Régime : algues", () => choisi(Regime.Algues)));
        h.AddChild(Choix("Chasseresse", "Deux crochets. Ce qui est plus petit que toi est un repas. Le reste te regarde.", "Régime : chair", () => choisi(Regime.Chair)));
        h.AddChild(Choix("Opportuniste", "Une trompe. Algues, lambeaux, vivants : tout passe, mal digéré.", "Régime : les deux, rendement 68 %", () => choisi(Regime.Deux)));
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) }); col.AddChild(Ligne("Mange pour grandir. À la cinquième taille, tu choisiras où vivre : l’eau, la terre ou l’air.", 17, 0, Pale));
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) }); Bouton(col, "Écran titre", () => GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"));
        Ouvre(v);
    }

    public void Mort(string cause, int perdu, bool tueur, Action renaitre, Action quitter)
    {
        var v = Voile(out var col, 0.66f, 620); col.AddChild(Ligne("TA MEMBRANE S’OUVRE", 40, 9, Ivoire)); col.AddChild(Ligne(cause, 21, 1, new Color(0.90f, 0.62f, 0.52f)));
        col.AddChild(Ligne(perdu > 0 ? tueur ? $"Elle emporte {perdu} point{(perdu > 1 ? "s" : "")} d’ADN. Mange-la, et tu les reprends." : perdu > 1 ? $"{perdu} points d’ADN se dispersent." : "Un point d’ADN se disperse." : "Il ne reste rien de toi, sauf une cellule fille.", 18, 0, Pale)); col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        Bouton(col, "Renaître dans une cellule fille", renaitre).CallDeferred(Control.MethodName.GrabFocus); Bouton(col, "Écran titre", quitter); Ouvre(v); Sourd(v, 0.4f);
    }

    public void Pause(Action reprendre, Action recommencer, Action quitter)
    {
        var v = Voile(out var col, 0.66f, 420); col.AddChild(Ligne("PAUSE", 40, 12, Ivoire)); col.AddChild(Ligne("Dehors, rien ne s’arrête vraiment.", 19, 1, Pale)); col.AddChild(Ligne("Ta cellule est gardée. Tu la retrouveras depuis l’écran titre.", 16, 0, Pale)); col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        Bouton(col, "Reprendre", reprendre).CallDeferred(Control.MethodName.GrabFocus); Bouton(col, "Recommencer", recommencer); Bouton(col, "Écran titre", quitter); Ouvre(v);
        Button reglages = null; reglages = Bouton(col, "Réglages", () => Core.EcranReglages.Ouvre(this, reglages)); col.MoveChild(reglages, -2);
    }

    public void Fin(Heritage h, Action<string> choisi)
    {
        var v = Voile(out var col, 0.64f); col.AddChild(Ligne("LE BORD DU MONDE", 50, 14, Ivoire)); col.AddChild(Ligne("Tu n’es plus une cellule. Où iras-tu grandir ?", 21, 1, Pale));
        col.AddChild(Ligne($"Tu emportes : {h.Adn} points d’ADN  ·  régime {h.NomRegime}  ·  {h.Trait}, {h.EffetTrait}", 17, 0, new Color(0.66f, 0.90f, 0.86f))); col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        var b = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; b.AddThemeConstantOverride("separation", 22); col.AddChild(b);
        b.AddChild(Choix("L’eau", "Rester là où tout a commencé. Trois dimensions, et des ombres plus grandes que toi.", "Nageoires, branchies, tentacules", () => choisi("eau"))); b.AddChild(Choix("La terre", "Se hisser sur la vase, sécher, peser. Tenir debout.", "Pattes, sabots, mains", () => choisi("terre"))); b.AddChild(Choix("L’air", "Quitter le sol avant même de l’avoir connu.", "Ailes de plumes, ailes de peau", () => choisi("air"))); Ouvre(v); Sourd(v, 0.9f);
    }

    public void Epilogue(string milieu, Heritage h, Action builder, Action recommencer, Action quitter)
    {
        var v = Voile(out var col, 0.78f, 640); col.AddChild(Ligne(milieu switch { "eau" => "TU RESTES DANS L’EAU", "air" => "TU PRENDS L’AIR", _ => "TU GAGNES LA TERRE" }, 42, 9, Ivoire));
        col.AddChild(Ligne($"Lignée enregistrée : {h.Adn} points d’ADN, régime {h.NomRegime}, {h.Trait.ToLowerInvariant()}. {(h.Morts == 0 ? "Aucune mort" : h.Morts == 1 ? "1 mort" : $"{h.Morts} morts")}, {Mathf.FloorToInt(h.Duree / 60)} min {(int)h.Duree % 60:00}.", 18, 0, Pale)); col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        if (milieu != "terre") col.AddChild(Ligne(milieu == "eau" ? "Des nageoires, des ouïes, et le large. Tu pourras gagner la terre plus tard." : "Des ailes, et le vide sous toi. Tu pourras te poser pour de bon plus tard.", 16, 0, new Color(0.66f, 0.90f, 0.86f)));
        Bouton(col, "Choisir un monde", builder).CallDeferred(Control.MethodName.GrabFocus); Bouton(col, "Recommencer", recommencer); Bouton(col, "Écran titre", quitter); Ouvre(v);
    }

    // ---------- Écran d'organites ----------

    bool _choix; Organite? _choisi; int _pris = -1; float _angleSouris; bool _surCorps; Label _solde, _detail; VBoxContainer _stats, _dedans; readonly Dictionary<Organite, Label> _prix = new(); readonly Dictionary<Organite, Button> _boutons = new(); Action _sortie;
    public bool EnChoix => _choix;

    public void OuvreOrganites(Action sortie)
    {
        _sortie = sortie; var e = _m.Eco; var fond = Plein(new Control { MouseFilter = Control.MouseFilterEnum.Pass }); fond.GuiInput += Souris; Ouvre(fond); _choix = true; _boutons.Clear(); _prix.Clear();
        VBoxContainer Panneau(Control.LayoutPreset ancre, float g, float d)
        {
            var p = new PanelContainer(); p.SetAnchorsPreset(ancre); p.AnchorTop = 0; p.AnchorBottom = 1; p.OffsetTop = 16; p.OffsetBottom = -16; p.OffsetLeft = g; p.OffsetRight = d; fond.AddChild(p); var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 6); p.AddChild(v); return v;
        }
        var l = Panneau(Control.LayoutPreset.LeftWide, 16, 372); l.AddChild(Ui.Titre("Organites")); l.AddChild(_solde = Ui.Texte("", 17, Ui.TurquoiseVif)); l.AddChild(new HSeparator());
        void Groupe(string nom, IEnumerable<FicheOrganite> f)
        {
            l.AddChild(Ui.Intertitre(nom));
            foreach (var o in f)
            {
                var b = Ui.Bouton_("", 15); b.CustomMinimumSize = new Vector2(0, 40); b.ToggleMode = true; bool connu = e.Connus.Contains(o.O); b.Text = connu ? o.Nom : $"À apprendre : {o.Source}"; b.ClipText = true; b.AddThemeColorOverride("font_disabled_color", Ui.OsTerne); b.Alignment = HorizontalAlignment.Left; b.TooltipText = connu ? o.Effet : $"À apprendre : {o.Source}."; b.Disabled = !connu;
                var prix = Ui.Texte(connu ? $"{o.Cout}" : "", 15, Ui.OsTerne); prix.SetAnchorsPreset(Control.LayoutPreset.RightWide); prix.OffsetLeft = -44; prix.OffsetRight = -12; prix.HorizontalAlignment = HorizontalAlignment.Right; prix.VerticalAlignment = VerticalAlignment.Center; prix.MouseFilter = Control.MouseFilterEnum.Ignore; b.AddChild(prix); _prix[o.O] = prix;
                b.Pressed += () => Prend(o.O); l.AddChild(b); _boutons[o.O] = b;
            }
        }
        Groupe("Bouche (une seule)", Organites.Tous.Where(f => Organites.Bouche(f.O))); Groupe("Sur la membrane", Organites.Tous.Where(f => !Organites.Bouche(f.O) && !f.Interne)); Groupe("Dans le corps", Organites.Tous.Where(f => f.Interne));
        l.AddChild(new HSeparator()); _detail = Ui.Texte("Choisis un organite, puis clique sur la membrane.", 15, Ui.OsTerne); _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart; _detail.CustomMinimumSize = new Vector2(320, 84); l.AddChild(_detail);
        var r = Panneau(Control.LayoutPreset.RightWide, -336, -16); r.AddChild(Ui.Titre("Ta cellule")); _stats = new VBoxContainer(); _stats.AddThemeConstantOverride("separation", 7); r.AddChild(_stats); r.AddChild(new HSeparator()); r.AddChild(Ui.Intertitre("Dans le corps")); _dedans = new VBoxContainer(); r.AddChild(_dedans);
        r.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill }); var ok = Ui.Bouton_("Rompre le kyste", 17); ok.CustomMinimumSize = new Vector2(0, 46); ok.Pressed += () => _sortie?.Invoke(); r.AddChild(ok);
        var aide = Ui.Texte("Glisser : déplacer un organite   ·   Clic droit : le retirer, ADN rendu   ·   O : reprendre", 15, Ui.Os); aide.HorizontalAlignment = HorizontalAlignment.Center; aide.SetAnchorsPreset(Control.LayoutPreset.BottomWide); aide.OffsetLeft = 390; aide.OffsetRight = -350; aide.OffsetTop = -44; aide.OffsetBottom = -20; fond.AddChild(aide);
        Actualise();
    }

    void Prend(Organite o)
    {
        var f = Organites.Fiche(o); foreach (var (k, b) in _boutons) b.ButtonPressed = false; _detail.Text = $"{f.Nom} : {f.Effet}"; _detail.AddThemeColorOverride("font_color", Ui.Os);
        if (f.Interne) { Pose(o, 0); _choisi = null; return; }
        _choisi = _choisi == o ? null : o; if (_choisi != null) _boutons[o].ButtonPressed = true;
    }

    /// <summary>Pose et paie. Une bouche remplace l'autre, remboursée. Faux si c'est impossible.</summary>
    public bool Pose(Organite o, float angle)
    {
        var e = _m.Eco; var f = Organites.Fiche(o); var plan = e.Plan; int ancienne = Organites.Bouche(o) ? plan.Poses.FindIndex(p => Organites.Bouche(p.O)) : -1; int rendu = ancienne >= 0 ? Organites.Fiche(plan.Poses[ancienne].O).Cout : 0;
        if (ancienne >= 0 && plan.Poses[ancienne].O == o) return Refus("Déjà posée. Fais-la glisser pour la déplacer."); if (plan.Nombre(o) >= f.Max) return Refus($"Pas plus de {f.Max}."); if (e.Adn + rendu < f.Cout) return Refus($"Il manque {f.Cout - Mathf.FloorToInt(e.Adn + rendu)} points d’ADN.");
        if (!f.Interne && plan.Poses.Where((p, i) => i != ancienne && !Organites.Fiche(p.O).Interne).Any(p => Mathf.Abs(Mathf.AngleDifference(p.Angle, angle)) < 0.16f)) return Refus("Trop près d’un autre organite.");
        if (ancienne >= 0) plan.Poses.RemoveAt(ancienne); e.Adn += rendu - f.Cout; plan.Poses.Add(new Pose(o, angle)); e.Refait(); Actualise(); return true;
    }

    bool Refus(string t) { Son.SonsInterface.Refuse(); _detail.Text = t; _detail.AddThemeColorOverride("font_color", new Color(0.86f, 0.48f, 0.40f)); return false; }

    public void Retire(int i)
    {
        var e = _m.Eco; var p = e.Plan.Poses[i]; if (Organites.Bouche(p.O)) { Refus("Sans bouche, tu mourrais de faim. Remplace-la."); return; }
        e.Plan.Poses.RemoveAt(i); e.Adn += Organites.Fiche(p.O).Cout; e.Refait(); Actualise();
    }

    void Actualise()
    {
        var e = _m.Eco; var t = e.Plan.Calcule(); _solde.Text = $"{Mathf.FloorToInt(e.Adn)} points d’ADN"; foreach (var c in _stats.GetChildren()) c.QueueFree(); foreach (var c in _dedans.GetChildren()) c.QueueFree();
        foreach (var (o, l) in _prix) l.AddThemeColorOverride("font_color", Organites.Fiche(o).Cout <= e.Adn ? Ui.TurquoiseVif : Ui.OsTerne);   // en turquoise, ce que l'on peut payer
        void S(string n, float v, float max, string txt) { var b = new StatCellule { Nom = n, Part = v / max, Texte = txt }; _stats.AddChild(b); }
        S("Vitesse", t.Vitesse, 14, Ui.Nombre(t.Vitesse)); S("Maniement", t.Maniement, 10, Ui.Nombre(t.Maniement)); S("Membrane", t.Vie, 240, Ui.Nombre(t.Vie, "0")); S("Morsure", t.Regime == Regime.Algues ? 0 : t.Degats, 45, t.Regime == Regime.Algues ? "aucune" : Ui.Nombre(t.Degats, "0")); S("Piquants", e.Plan.Nombre(Organite.Piquant), 5, $"{e.Plan.Nombre(Organite.Piquant)} côté(s)"); S("Vue", t.Vue, 1.4f, t.Voit ? "nette, menaces signalées" : "proche"); S("Aspiration", t.Aspiration, 3, Ui.Nombre(t.Aspiration));
        _stats.AddChild(Ui.Intertitre("Régime")); _stats.AddChild(Ui.Texte(t.Regime switch { Regime.Algues => "Algues", Regime.Chair => "Chair", _ => "Algues et chair, rendement 68 %" }, 15)); if (e.Plan.Mutations.Count > 0) { _stats.AddChild(Ui.Intertitre("Mutations subies")); foreach (var m in e.Plan.Mutations) { var x = Ui.Texte($"{m.Nom} : {m.Effet}", 14, Ui.Os); x.AutowrapMode = TextServer.AutowrapMode.WordSmart; x.CustomMinimumSize = new Vector2(290, 0); _stats.AddChild(x); } }
        bool vide = true; for (int i = 0; i < e.Plan.Poses.Count; i++) { var p = e.Plan.Poses[i]; if (!Organites.Fiche(p.O).Interne) continue; vide = false; int k = i; var b = Ui.Bouton_($"{Organites.Fiche(p.O).Nom}   (retirer)", 14); b.Pressed += () => Retire(k); _dedans.AddChild(b); }
        if (vide) _dedans.AddChild(Ui.Texte("Rien d’autre que ton noyau.", 14, Ui.OsTerne));
    }

    (Vector2 Centre, float Unite) Repere() { var j = _m.Eco.Joueur; var c = VersEcran(j.Pos); return (c, (VersEcran(j.Pos + new Vector2(j.R, 0)) - c).Length()); }
    /// <summary>Point de l'écran où cliquer pour viser la membrane (essais).</summary>
    public Vector2 Vise(float a) => Pastille(a);
    public Button Bouton(Organite o) => _boutons[o];
    public Button PremierBouton() => _ecran?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault();
    Vector2 Pastille(float a, float marge = 1.10f) { var (c, u) = Repere(); float r = Mailles.RayonVers(Forme.Fuseau, a) * marge * u; return c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * r; }

    void Souris(InputEvent ev)
    {
        var e = _m.Eco; if (!e.Vivant) return; var (c, u) = Repere(); Vector2 P(InputEventMouse m) => m.Position;
        if (ev is InputEventMouseMotion mv) { var d = P(mv) - c; _angleSouris = Mathf.Atan2(-d.Y, d.X); _surCorps = d.Length() < u * 2.9f; if (_pris >= 0) { e.Plan.Poses[_pris] = e.Plan.Poses[_pris] with { Angle = _angleSouris }; } return; }
        if (ev is not InputEventMouseButton b) return; int proche = -1; float m = 20;
        for (int i = 0; i < e.Plan.Poses.Count; i++) if (!Organites.Fiche(e.Plan.Poses[i].O).Interne) { float d = (Pastille(e.Plan.Poses[i].Angle) - b.Position).Length(); if (d < m) { m = d; proche = i; } }
        if (b.ButtonIndex == MouseButton.Right && b.Pressed && proche >= 0) { Retire(proche); return; }
        if (b.ButtonIndex != MouseButton.Left) return;
        if (!b.Pressed) { if (_pris >= 0) { _pris = -1; e.Refait(); Actualise(); } return; }
        if (_choisi is { } o && proche < 0) { var d = b.Position - c; if (d.Length() < u * 2.9f) Pose(o, Mathf.Atan2(-d.Y, d.X)); } else _pris = proche;
    }

    void DessinePastilles()
    {
        var e = _m.Eco; if (!e.Vivant) return;
        for (int i = 0; i < e.Plan.Poses.Count; i++)
        {
            var p = e.Plan.Poses[i]; if (Organites.Fiche(p.O).Interne) continue; var q = Pastille(p.Angle); bool a = i == _pris;
            _calque.DrawCircle(q, 9, new Color(0.03f, 0.05f, 0.05f, 0.75f)); _calque.DrawArc(q, 8, 0, Mathf.Tau, 24, a ? Ui.TurquoiseVif : Ui.Turquoise, a ? 3 : 2, true); _calque.DrawCircle(q, 3, Ui.TurquoiseVif);
        }
        if (_choisi is not { } o || !_surCorps) return; var s = Pastille(_angleSouris); bool ok = e.Adn >= Organites.Fiche(o).Cout; var cc = ok ? Ui.TurquoiseVif : Ui.Rouge; _calque.DrawArc(s, 12, 0, Mathf.Tau, 28, cc, 2, true); var dd = new Vector2(Mathf.Cos(_angleSouris), -Mathf.Sin(_angleSouris)); _calque.DrawLine(s + dd * 14, s + dd * 34, cc, 2, true);
        if (o == Organite.Flagelle) _calque.DrawString(ThemeDB.FallbackFont, s + dd * 44 + new Vector2(-30, 5), $"poussée {Plan.Poussee(_angleSouris) * 100:0} %", HorizontalAlignment.Left, -1, 14, Ui.Os);
    }
}

/// <summary>Ligne de statistique : nom, valeur, barre, comme dans le builder.</summary>
public partial class StatCellule : Control
{
    public string Nom, Texte; public float Part;
    public override void _Ready() { CustomMinimumSize = new Vector2(290, 30); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        var f = ThemeDB.FallbackFont; DrawString(f, new Vector2(0, 15), Nom, HorizontalAlignment.Left, -1, 15, Ui.Os); DrawString(f, new Vector2(0, 15), Texte, HorizontalAlignment.Right, Size.X, 15, Ui.Os);
        DrawRect(new Rect2(0, 21, Size.X, 7), Ui.FondCreux); DrawRect(new Rect2(0, 21, Size.X * Mathf.Clamp(Part, 0, 1), 7), Ui.Turquoise); DrawRect(new Rect2(0, 21, Size.X, 7), Ui.BordDoux, false, 1);
    }
}
