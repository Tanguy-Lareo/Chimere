using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Outil de génération de mondes : réglages, aperçu tournant, bilan des biomes, point d'arrivée au clic, planètes gardées.
/// Options : --shot=dossier (captures puis sortie), --graine=n, --essai (vérifie l'écran de bout en bout).
/// </summary>
public partial class Generateur : Node3D, ISeMonte
{
    ParamPlanete _p = new();
    ApercuGlobe _globe; Camera3D _cam; Control _ui; Calque _calque;
    Label _nom, _sous, _etat, _bilan, _survol; LineEdit _graine; VBoxContainer _biomes, _gardees;
    readonly List<(HSlider s, Label v, Func<float> lit, Action<float> ecrit, Func<float, string> dit)> _curseurs = new();
    Button _explorer, _vivre;
    float _lacet = 0.6f, _tangage = 0.25f, _dist = 4.25f, _vLacet = 0.12f, _tCalme = 99, _tDemande = -1;
    bool _glisse, _bouge, _silence, _versArrivee; Vector2 _clic;
    string _captures; bool _essai;

    public bool Montee { get; private set; }
    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--shot=")) _captures = a[7..]; if (a == "--essai") _essai = true;
            if (a.StartsWith("--graine=")) _p = ParamPlanete.Hasard(int.Parse(a[9..]));
        }
        if (Session.Planete != null) _p = Session.Planete.Copie();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        Decor(); Interface(); Affiche(); Garde(); Montee = true;
        if (_captures != null) { await Captures(); return; }
        if (_essai) { await Essai(); return; }
        await Calcule(72, true);
    }

    // ---------- Scène ----------

    void Decor()
    {
        var ciel = new Shader { Code = @"shader_type sky;
float h(vec3 p){ p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
void sky(){
	vec3 q = EYEDIR * 190.0; vec3 c = floor(q); vec3 f = fract(q) - 0.5; float a = h(c);
	float e = smoothstep(0.9965, 1.0, a) * smoothstep(0.42, 0.0, length(f));
	COLOR = mix(vec3(0.010, 0.013, 0.020), vec3(0.030, 0.034, 0.044), smoothstep(-0.7, 0.8, EYEDIR.y + EYEDIR.x * 0.4)) + vec3(0.9, 0.93, 1.0) * e * 1.6;
}" };
        AddChild(new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = ciel }, RadianceSize = Sky.RadianceSizeEnum.Size64 },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.42f, 0.50f, 0.64f), AmbientLightEnergy = 0.55f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.05f, TonemapWhite = 2.4f,
            GlowEnabled = true, GlowIntensity = 0.25f, GlowBloom = 0.02f,
        } });
        var s = new DirectionalLight3D { LightColor = new Color(1f, 0.93f, 0.82f), LightEnergy = 1.75f, ShadowEnabled = true, DirectionalShadowMaxDistance = 8f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, ShadowBias = 0.02f, ShadowNormalBias = 0.6f, LightAngularDistance = 0.3f };
        AddChild(s); s.LookAtFromPosition(new Vector3(0.55f, 0.45f, 0.70f) * 5f, Vector3.Zero);
        _globe = new ApercuGlobe(); AddChild(_globe); _globe.Pret += Bilan;
        _cam = new Camera3D { Fov = 36, Near = 0.02f, Far = 60 }; AddChild(_cam); _cam.MakeCurrent();
        Cadre();
    }

    void Cadre()
    {
        var d = new Vector3(Mathf.Sin(_lacet) * Mathf.Cos(_tangage), Mathf.Sin(_tangage), Mathf.Cos(_lacet) * Mathf.Cos(_tangage));
        _globe.Tourne.Quaternion = Quaternion.Identity;
        // La lumière reste fixe à l'écran : c'est le globe qui tourne, pas la caméra.
        _globe.Tourne.Basis = new Basis(Vector3.Right, _tangage) * new Basis(Vector3.Up, -_lacet);
        _cam.Position = new Vector3(0, 0, _dist); _cam.HOffset = 0; _ = d;
    }

    // ---------- Interface ----------

    static PanelContainer Panneau(float large)
    {
        var p = new PanelContainer { CustomMinimumSize = new Vector2(large, 0) };
        return p;
    }

    void Interface()
    {
        var couche = new CanvasLayer(); AddChild(couche);
        _calque = new Calque { G = this, MouseFilter = Control.MouseFilterEnum.Ignore }; _calque.SetAnchorsPreset(Control.LayoutPreset.FullRect); couche.AddChild(_calque);
        _ui = new MarginContainer { Theme = Ui.CreerTheme(), MouseFilter = Control.MouseFilterEnum.Ignore }; _ui.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        foreach (var c in new[] { "left", "right", "top", "bottom" }) _ui.AddThemeConstantOverride("margin_" + c, 22);
        couche.AddChild(_ui);
        var rang = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; _ui.AddChild(rang);

        // À gauche : les réglages.
        var g = Panneau(318); g.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; rang.AddChild(g);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 9); g.AddChild(v);
        v.AddChild(Ui.Intertitre("Générateur de mondes"));
        _nom = Ui.Texte("", 34); _nom.AddThemeFontOverride("font", Ui.Capitales); v.AddChild(_nom);
        _sous = Ui.Texte("", 13, Ui.OsTerne); v.AddChild(_sous);
        v.AddChild(new HSeparator());
        var lg = new HBoxContainer(); lg.AddThemeConstantOverride("separation", 8); v.AddChild(lg);
        var tg = Ui.Texte("Graine", 15); tg.CustomMinimumSize = new Vector2(82, 0); lg.AddChild(tg);
        _graine = new LineEdit { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MaxLength = 24, TooltipText = "Un nombre ou un mot : la même graine donne toujours le même monde." };
        _graine.TextSubmitted += t => { _graine.ReleaseFocus(); Graine(t); }; _graine.FocusExited += () => Graine(_graine.Text); lg.AddChild(_graine);
        Curseur(v, "Taille", 600, 1500, 50, () => _p.Rayon, x => _p.Rayon = x, x => $"{x * Mathf.Tau / 1000:0.0} km de tour");
        Curseur(v, "Mers", 0, 1, 0.01f, () => _p.Eau, x => _p.Eau = x, x => Mot(x, "aride", "quelques lacs", "équilibrées", "vastes", "océan"));
        Curseur(v, "Chaleur", 0, 1, 0.01f, () => _p.Temperature, x => _p.Temperature = x, x => Mot(x, "glaciale", "froide", "tempérée", "chaude", "brûlante"));
        Curseur(v, "Humidité", 0, 1, 0.01f, () => _p.Humidite, x => _p.Humidite = x, x => Mot(x, "sèche", "peu humide", "moyenne", "humide", "détrempée"));
        Curseur(v, "Relief", 0, 1, 0.01f, () => _p.Relief, x => _p.Relief = x, x => Mot(x, "plat", "doux", "vallonné", "escarpé", "vertigineux"));
        Curseur(v, "Étrangeté", 0, 1, 0.01f, () => _p.Etrangete, x => _p.Etrangete = x, x => Mot(x, "familière", "à peine", "dépaysante", "étrange", "autre monde"));
        var autre = Ui.Bouton_("Autre planète", 16); autre.CustomMinimumSize = new Vector2(0, 40); autre.Pressed += Autre; v.AddChild(autre);
        var deux = new HBoxContainer(); deux.AddThemeConstantOverride("separation", 8); v.AddChild(deux);
        var garder = Ui.Bouton_("Garder", 14); garder.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; garder.TooltipText = "Ajoute ce monde à la liste de droite."; garder.Pressed += () => { var c = new Carnet(_p); c.F.TotalLieux = _globe.P?.Lieux.Count ?? c.F.TotalLieux; c.Enregistre(); Garde(); }; deux.AddChild(garder);
        var retour = Ui.Bouton_("Écran titre", 14); retour.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; retour.Pressed += () => GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"); deux.AddChild(retour);

        // Au centre : le globe, et une aide.
        var mil = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore }; rang.AddChild(mil);
        _survol = Ui.Texte("", 18); _survol.HorizontalAlignment = HorizontalAlignment.Center; mil.AddChild(_survol);
        _etat = Ui.Texte("", 14, Ui.Os); _etat.HorizontalAlignment = HorizontalAlignment.Center; mil.AddChild(_etat);

        // À droite : le bilan, les mondes gardés, le départ.
        var d = Panneau(286); d.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; rang.AddChild(d);
        var w = new VBoxContainer(); w.AddThemeConstantOverride("separation", 7); d.AddChild(w);
        w.AddChild(Ui.Intertitre("Biomes"));
        _biomes = new VBoxContainer(); _biomes.AddThemeConstantOverride("separation", 4); w.AddChild(_biomes);
        foreach (var z in Rangs)
        {
            var l = new HBoxContainer(); l.AddThemeConstantOverride("separation", 8);
            var t = Ui.Texte(Biomes.Tous[(int)z].Nom, 13); t.CustomMinimumSize = new Vector2(138, 0); l.AddChild(t);
            var fond = new ColorRect { Color = Ui.FondCreux, CustomMinimumSize = new Vector2(74, 7), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }; fond.AddChild(new ColorRect { Name = "Barre", Size = new Vector2(0, 7) }); l.AddChild(fond);
            var n = Ui.Texte("", 12, Ui.OsTerne); n.Name = "Part"; n.CustomMinimumSize = new Vector2(34, 0); n.HorizontalAlignment = HorizontalAlignment.Right; l.AddChild(n);
            _biomes.AddChild(l);
        }
        w.AddChild(new HSeparator());
        _bilan = Ui.Texte("", 13, Ui.OsTerne); w.AddChild(_bilan);
        w.AddChild(new HSeparator());
        w.AddChild(Ui.Intertitre("Mondes gardés"));
        var def = new ScrollContainer { CustomMinimumSize = new Vector2(0, 104), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; w.AddChild(def);
        _gardees = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; _gardees.AddThemeConstantOverride("separation", 4); def.AddChild(_gardees);
        _vivre = Ui.Bouton_("", 19); _vivre.AddThemeFontOverride("font", Ui.Capitales); _vivre.CustomMinimumSize = new Vector2(0, 50); _vivre.TooltipText = "Une vraie partie : ADN, nid, évolution, alliances";
        _vivre.AddThemeStyleboxOverride("normal", Ui.Plat(Ui.TurquoiseSombre, Ui.Turquoise)); _vivre.AddThemeStyleboxOverride("hover", Ui.Plat(Ui.TurquoiseSombre.Lightened(0.08f), Ui.TurquoiseVif)); _vivre.AddThemeColorOverride("font_color", Ui.TurquoiseVif);
        _vivre.Pressed += Vit; w.AddChild(_vivre);
        _explorer = Ui.Bouton_("Explorer librement", 14); _explorer.TooltipText = "Avec la créature de l’atelier, sans partie en cours"; _explorer.Pressed += Explore; w.AddChild(_explorer);
    }

    static string Mot(float x, params string[] m) => m[Mathf.Clamp((int)(x * m.Length), 0, m.Length - 1)];

    void Curseur(VBoxContainer v, string nom, float min, float max, float pas, Func<float> lit, Action<float> ecrit, Func<float, string> dit)
    {
        var haut = new HBoxContainer(); var t = Ui.Texte(nom, 15); t.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; haut.AddChild(t);
        var val = Ui.Texte("", 13, Ui.TurquoiseVif); haut.AddChild(val);
        var s = new HSlider { MinValue = min, MaxValue = max, Step = pas, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 20) };
        s.ValueChanged += x => { if (_silence) return; ecrit((float)x); _p.Arrivee = null; val.Text = dit((float)x); Demande(); };
        var bloc = new VBoxContainer(); bloc.AddThemeConstantOverride("separation", 1); bloc.AddChild(haut); bloc.AddChild(s); v.AddChild(bloc);
        _curseurs.Add((s, val, lit, ecrit, dit));
    }

    /// <summary>Recopie les réglages dans l'interface.</summary>
    void Affiche()
    {
        _silence = true;
        foreach (var (s, v, lit, _, dit) in _curseurs) { s.Value = lit(); v.Text = dit(lit()); }
        _graine.Text = _p.Graine.ToString(); _nom.Text = _p.Nom.ToUpperInvariant();
        _silence = false; Vivre();
    }

    void Graine(string t)
    {
        t = t.Trim(); if (t == _p.Graine.ToString() || t.Length == 0) { _graine.Text = _p.Graine.ToString(); return; }
        // Un mot donne une graine stable (FNV-1a).
        if (!int.TryParse(t, out int g)) { uint h = 2166136261; foreach (char c in t.ToLowerInvariant()) h = unchecked((h ^ c) * 16777619); g = (int)(h % 1000000); }
        _p.Graine = Mathf.Abs(g % 100000000); _p.Arrivee = null; Affiche(); Demande();
    }

    void Autre() { _p = ParamPlanete.Hasard((int)(GD.Randi() % 1000000)); Affiche(); Demande(); }

    void Garde()
    {
        foreach (var n in _gardees.GetChildren()) n.QueueFree();
        var toutes = Carnet.Toutes();
        if (toutes.Count == 0) { _gardees.AddChild(Ui.Texte("Aucun pour l’instant.", 13, Ui.OsTerne)); return; }
        foreach (var f in toutes)
        {
            var l = new HBoxContainer(); l.AddThemeConstantOverride("separation", 4); _gardees.AddChild(l);
            var b = Ui.Bouton_($"{f.Nom}   {f.Lieux.Count}/{f.TotalLieux} lieux", 13); b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; b.Alignment = HorizontalAlignment.Left; b.ClipText = true;
            var par = f.Param(); b.Pressed += () => { _p = par.Copie(); Affiche(); Demande(); }; l.AddChild(b);
            var x = Ui.Bouton_("×", 13); x.TooltipText = "Oublier ce monde, ses découvertes et la lignée qui y vit"; int fois = 0;
            x.Pressed += () => { if (fois++ == 0) { x.Text = "oublier ?"; return; } Carnet.Oublie(par); Lignee.Oublie(par); Garde(); Vivre(); }; l.AddChild(x);
        }
    }

    // ---------- Calcul ----------

    /// <summary>Aperçu grossier tout de suite, version fine quand les curseurs se taisent.</summary>
    void Vivre() => _vivre.Text = Lignee.Existe(_p) ? "REPRENDRE MA LIGNÉE" : "VIVRE ICI";

    void Demande() { Vivre(); _nom.Text = _p.Nom.ToUpperInvariant(); _tDemande = 0.35f; _ = Calcule(26, false); }

    async Task Calcule(int maille, bool complet)
    {
        _etat.Text = complet ? "Le monde se forme…" : "";
        await _globe.Montre(_p.Copie(), maille, complet);
    }

    /// <summary>Ordre du bilan : les biomes, les pays spéciaux, la mer.</summary>
    static readonly Zone[] Rangs = Biomes.Terres.Append(Zone.Mer).ToArray();

    void Bilan()
    {
        var p = _globe.P; const int n = 3000; var c = new int[Biomes.Nb]; Span<float> w = stackalloc float[Biomes.Nb];
        for (int i = 0; i < n; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / n, k = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(k) * h, y, Mathf.Sin(k) * h);
            p.Poids(d, w, out _); int b = 0; for (int j = 1; j < w.Length; j++) if (w[j] > w[b]) b = j;
            c[p.Mer(d) > 0.5f && b != (int)Zone.Lagon ? (int)Zone.Mer : b]++;
        }
        float max = c.Max();
        for (int k = 0; k < Rangs.Length; k++)
        {
            int i = (int)Rangs[k]; var l = _biomes.GetChild(k); var b = (ColorRect)l.GetChild(1).GetChild(0); b.Size = new Vector2(74f * c[i] / max, 7);
            b.Color = Rangs[k] switch { Zone.Mer => Biomes.EauMer.Lightened(0.15f), Zone.Feu => new Color(0.92f, 0.36f, 0.10f), Zone.Soufre => new Color(0.86f, 0.74f, 0.24f), Zone.Cristal => new Color(0.52f, 0.44f, 0.90f), Zone.Foudre => new Color(0.58f, 0.72f, 0.96f), Zone.Montagne => new Color(0.50f, 0.55f, 0.62f), _ => (Zone)i is Zone.Lagon ? Biomes.Tous[i].Eau : Biomes.Tous[i].Sol1.Lerp(Biomes.Tous[i].Herbe1, Mathf.Min(1, Biomes.Tous[i].Rase)).Lightened(0.12f) };
            ((Label)l.GetChild(2)).Text = $"{100f * c[i] / n:0} %";
        }
        if (p.Lieux.Count > 0)
        {
            _sous.Text = $"{p.Regions.Count} régions, {p.Lieux.Count} lieux à découvrir";
            _bilan.Text = $"Tour du monde : {p.Rayon * Mathf.Tau / 1000:0.0} km, environ {p.Rayon * Mathf.Tau / 6.5f / 60:0} min de course\nSommet le plus haut : {Sommet(p):0} m";
            _etat.Text = "Glisser : tourner     Molette : approcher     Clic : " + (Session.Heritage?.Milieu == "eau" ? "choisir une rive où naître" : "choisir où arriver");
            if (_versArrivee) _versArrivee = false; else Tourne(p.Depart);
        }
    }

    static float Sommet(Planete p) { float m = 0; for (int i = 0; i < 4000; i++) { float y = 1 - 2 * (i + 0.5f) / 4000, k = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); m = Mathf.Max(m, p.Hauteur(new Vector3(Mathf.Cos(k) * h, y, Mathf.Sin(k) * h))); } return m; }

    void Tourne(Vector3 d) { if (_tCalme < 4f) return; _lacet = Mathf.Atan2(d.X, d.Z) - 0.5f; _tangage = Mathf.Clamp(Mathf.Asin(d.Y) * 0.7f, -0.9f, 0.9f); }

    /// <summary>Commence ou reprend la lignée de cette planète.</summary>
    public bool Pret => _globe is { EnCalcul: false, P.Lieux.Count: > 0 };
    public void Vit()
    {
        if (_globe.EnCalcul && _globe.P == null) return;
        var l = Lignee.Ouvre(_p.Copie()); Session.Lignee = l; Session.Planete = l.Planete.Copie();
        if (l.Creature is { IsPlayable: true } c) { Session.Current = c; GetTree().ChangeSceneToFile("res://scenes/World.tscn"); return; }
        l.F.Generation = 0; l.Herite(Session.Heritage); Session.Current = l.Ancetre(Lignee.AnimalDe(Session.Heritage)); Session.Current.Name = ""; Traversee.Va(GetTree(), "Builder");
    }

    void Explore()
    {
        if (_globe.EnCalcul && _globe.P == null) return;
        Session.Planete = _p.Copie(); Session.Lignee = null;
        GetTree().ChangeSceneToFile("res://scenes/World.tscn");
    }

    // ---------- Souris ----------

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Left)
            {
                if (b.Pressed) { _glisse = true; _bouge = false; _clic = b.Position; _graine.ReleaseFocus(); }
                else { if (_glisse && !_bouge) Arrive(b.Position); _glisse = false; }
            }
            if (b.Pressed && b.ButtonIndex == MouseButton.WheelUp) _dist = Mathf.Max(1.9f, _dist * 0.93f);
            if (b.Pressed && b.ButtonIndex == MouseButton.WheelDown) _dist = Mathf.Min(6f, _dist * 1.075f);
        }
        if (e is InputEventMouseMotion m)
        {
            if (_glisse)
            {
                if (m.Position.DistanceTo(_clic) > 5) _bouge = true;
                float k = 0.0042f * (_dist - 0.9f) / 2.4f; _lacet -= m.Relative.X * k; _tangage = Mathf.Clamp(_tangage + m.Relative.Y * k, -1.35f, 1.35f); _vLacet = 0; _tCalme = 0;
            }
            Survole(m.Position);
        }
    }

    void Survole(Vector2 ecran)
    {
        if (_globe.P == null || _globe.Vise(_cam, ecran) is not { } d) { _survol.Text = ""; return; }
        var p = _globe.P; Span<float> w = stackalloc float[Biomes.Nb]; int r = p.Poids(d, w, out _);
        _survol.Text = p.Mer(d) > 0.5f && p.Regions[r].Zone != Zone.Lagon ? "La mer" : $"{Biomes.Nom(p.Regions[r].Zone)} de {p.Regions[r].Nom}";
    }

    /// <summary>Choisit le point d'arrivée, s'il est à terre et praticable.</summary>
    bool Arrive(Vector2 ecran)
    {
        var p = _globe.P; if (p == null || _globe.Vise(_cam, ecran) is not { } d) return false;
        float h = p.Hauteur(d);
        if (h < 0.6f) { _etat.Text = Session.Heritage?.Milieu == "eau" ? "Vise une rive : tu naîtras dans l’eau, au plus près." : "On n’arrive pas dans l’eau."; return false; }
        // Un clic sur le globe vise à plusieurs mètres près : on se pose sur le replat le plus proche, et on ne refuse que s'il n'y en a pas.
        if (h > 30f || Replat(p, d) is not { } pose) { _etat.Text = "Trop escarpé pour arriver là."; return false; }
        d = pose;
        _p.Arrivee = d; _tCalme = 0; Survole(ecran); _etat.Text = "Arrivée ici : " + _survol.Text;
        return true;
    }

    /// <summary>Le sol praticable le plus proche de « d », à 30 m au plus ; rien si tout est à pic ou sous l'eau.</summary>
    static Vector3? Replat(Planete p, Vector3 d)
    {
        var b = Planete.Base(d);
        for (int i = 0; i < 90; i++)
        {
            float a = i * 2.39996f, l = 30f * Mathf.Sqrt(i / 90f); var q = (d * p.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
            if (p.Hauteur(q) >= 0.6f && p.Aplomb(q) >= 0.8f) return q;
        }
        return null;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta; _tCalme += dt;
        if (_tDemande > 0) { _tDemande -= dt; if (_tDemande <= 0) _ = Calcule(72, true); }
        if (!_glisse) { _vLacet = Mathf.MoveToward(_vLacet, _tCalme > 3f ? 0.07f : 0f, 0.05f * dt); if (_captures == null) _lacet += _vLacet * dt; }
        Cadre(); _calque.QueueRedraw();
    }

    /// <summary>Repère du point d'arrivée, dessiné par-dessus le globe.</summary>
    partial class Calque : Control
    {
        public Generateur G;
        public override void _Draw()
        {
            var p = G._globe.P; if (p == null) return;
            var d = G._p.Arrivee ?? p.Depart; var m = G._globe.Tourne.GlobalTransform * G._globe.Point(d);
            if ((G._globe.Tourne.GlobalBasis * d).Dot((G._cam.GlobalPosition - m).Normalized()) < 0.05f) return;
            var e = G._cam.UnprojectPosition(m); var c = Ui.TurquoiseVif;
            DrawCircle(e, 4.5f, new Color(0, 0, 0, 0.55f)); DrawCircle(e, 3f, c);
            DrawArc(e, 10f, 0, Mathf.Tau, 32, c, 1.6f, true);
            DrawLine(e + new Vector2(0, -10), e + new Vector2(0, -34), c, 1.6f, true);
            DrawString(Ui.Capitales, e + new Vector2(-100, -41), "ARRIVÉE", HorizontalAlignment.Center, 200, 12, c);
        }
    }

    // ---------- Captures et essai ----------

    async Task Images(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    async Task Captures()
    {
        DirAccess.MakeDirRecursiveAbsolute(_captures);
        foreach (int g in new[] { 0, 11, 23, 4 })
        {
            if (g > 0) { _p = ParamPlanete.Hasard(g); if (g == 23) _p.Etrangete = 1; Affiche(); }
            _tCalme = 99; await _globe.Montre(_p.Copie(), 72); await Images(4);
            GetViewport().GetTexture().GetImage().SavePng($"{_captures}/generateur-{g}.png"); GD.Print($"[capture] generateur-{g}");
        }
        GetTree().Quit();
    }

    /// <summary>Parcourt l'écran comme un joueur : graine, curseurs, garder, reprendre, clic d'arrivée, oubli, exploration.</summary>
    async Task Essai()
    {
        int mal = 0; void V(string quoi, bool ok, string d = "") { if (!ok) mal++; GD.Print($"[essai] {(ok ? "OK   " : "ÉCHEC")} {quoi} {d}"); }
        async Task Pret() { for (int i = 0; i < 900 && (_tDemande > 0 || _globe.EnCalcul || _globe.P == null || _globe.P.Lieux.Count == 0); i++) { await Images(1); OS.DelayMsec(10); } }
        await Calcule(26, true); await Pret();
        V("aperçu", _globe.P != null && _globe.P.Lieux.Count > 5, $"{_globe.P?.Lieux.Count} lieux");
        _graine.Text = "xylophage"; Graine(_graine.Text); int g1 = _p.Graine; await Pret(); string n1 = _p.Nom;
        Graine("17"); await Pret(); Graine("Xylophage"); await Pret();
        V("graine en toutes lettres", _p.Graine == g1 && _p.Nom == n1 && g1 != 17, $"{g1} « {n1} »");
        float mer0 = Part(); _curseurs[1].s.Value = 1; await Pret(); float mer1 = Part(); _curseurs[1].s.Value = 0; await Pret(); float mer2 = Part();
        V("curseur des mers", mer1 > mer0 && mer0 >= mer2 && _globe.P.Param.Eau == 0, $"{mer2:0} < {mer0:0} < {mer1:0} %");
        // Rafale de réglages : seule la dernière demande compte.
        for (int i = 0; i < 25; i++) { _curseurs[4].s.Value = i / 25f; await Images(1); } _curseurs[0].s.Value = 700; await Pret();
        V("rafale de réglages", _globe.P.Param.Rayon == 700 && Mathf.Abs(_globe.P.Param.Relief - 0.96f) < 0.001f, $"r={_globe.P.Param.Rayon} relief={_globe.P.Param.Relief}");
        int avant = Carnet.Toutes().Count; var gardee = _p.Copie(); new Carnet(_p) { }.Enregistre(); Garde();
        Autre(); await Pret(); var f = Carnet.Toutes().FirstOrDefault(x => x.Graine == gardee.Graine);
        V("garder puis reprendre", Carnet.Toutes().Count == avant + 1 && f != null && f.Param().Cle == gardee.Cle);
        _p = f.Param(); Affiche(); Demande(); await Pret();
        // Arrivée : à terre oui, en mer non.
        bool terre = false, mer = false; int deplacees = 0, raides = 0, hauts = 0; float loin = 0, plat = 1;
        foreach (var (lac, tan) in Enumerable.Range(0, 60).Select(i => (i * 0.7f, 0.9f * Mathf.Sin(i * 1.3f))))
        {
            _lacet = lac; _tangage = tan; Cadre(); await Images(1); _lacet = lac; _tangage = tan; Cadre();
            var c = GetViewport().GetVisibleRect().Size / 2; var d = _globe.Vise(_cam, c).Value; _p.Arrivee = null; bool ok = Arrive(c); float h = _globe.P.Hauteur(d);
            if (ok) { var q = _p.Arrivee.Value; float l = q.DistanceTo(d) * _globe.P.Rayon; if (l > 0.5f) deplacees++; loin = Mathf.Max(loin, l); plat = Mathf.Min(plat, _globe.P.Aplomb(q)); } else if (h >= 0.6f) { raides++; if (h > 30f) hauts++; }
            if (ok && h >= 0.6f) terre = true; if (!ok && h < 0.6f) mer = true; if (ok && h < 0.6f) V("arrivée refusée en mer", false);
        }
        V("arrivée sur un replat", plat >= 0.8f && loin < 31f, $"{deplacees} déplacée(s), {loin:0.0} m au plus, aplomb {plat:0.00} au moins, {raides} refus à terre, dont {hauts} trop haut");
        V("choix de l'arrivée", terre && (mer || _p.Eau < 0.1f), $"à terre {terre}, refus en mer {mer}");
        Carnet.Oublie(gardee); V("oublier un monde", Carnet.Toutes().Count == avant);
        GD.Print($"[essai] générateur terminé, {mal} échec(s)"); GetTree().Quit(mal == 0 ? 0 : 1);
    }
    float Part() => _biomes.GetChild(Rangs.Length - 1).GetChild<Label>(2).Text.Replace(" %", "").ToFloat();
}
