using System;
using System.Linq;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>
/// Écran titre : la dernière créature de la lignée, à contre-jour devant sa planète, et les chemins vers chaque mode.
/// Options : --shot=dossier (une capture puis sortie). Les options de capture de l'atelier y renvoient directement.
/// </summary>
public partial class Titre : Node3D
{
    ApercuGlobe _globe; Camera3D _cam; Creature _bete; Lignee _derniere; float _t, _voile = 1f; bool _pret; public bool Pret => _pret; ColorRect _noir; Label _attente; VBoxContainer _menu; Control _ui;
    static readonly Color Ivoire = new(0.95f, 0.93f, 0.87f), Pale = new(0.70f, 0.70f, 0.66f);

    public override async void _Ready()
    {
        try { await Ouvre(); }
        catch (Exception x)
        {
            // Sans décor, le titre reste un écran où l'on choisit : jamais une « Préparation… » sans fin.
            GD.PushError($"écran titre incomplet : {x}"); if (!Present) return;
            _montage?.Abandonne(); _montage = null; if (_attente != null) _attente.Visible = false; if (!_menuFait && _menu != null) Menu();
        }
    }
    bool _menuFait;

    async System.Threading.Tasks.Task Ouvre()
    {
        var args = OS.GetCmdlineUserArgs(); var shot = args.FirstOrDefault(a => a.StartsWith("--shot="));
        if (args.Any(a => a.StartsWith("--gestes=") || a.StartsWith("--vitrine="))) { GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Builder.tscn"); return; }
        Session.Lignee = null; Session.Heritage = null; Session.Planete = null; Session.Current = null;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        // D'abord une image, la même que celle du moteur (ouverture.png) : tout ce qui suit prend du temps, surtout au premier lancement,
        // où la carte graphique prépare ses programmes. Puis le menu, déjà utilisable, et le décor derrière lui.
        Voile(); if (args.FirstOrDefault(a => a.StartsWith("--ouverture=")) is { } vers) { await Ouverture(vers[12..]); return; }
        Marque("titre commencé"); if (!await Images(2)) return; Marque("première image");
        // Au tout premier lancement, aucune partie à relire : le menu n'attend pas les pièces.
        if (Lignee.Aucune) { Menu(); if (!await Images(1)) return; Marque("menu"); }
        while (!PartRegistry.Avance(8000)) { Avance(0.15f * PartRegistry.Lues); if (!await Images(1)) return; } Marque("pièces lues");
        if (!Lignee.Aucune) { _derniere = Lignee.Toutes().FirstOrDefault(); Menu(); if (!await Images(1)) return; Marque("menu"); }
        if (shot != null) RenderingServer.RenderLoopEnabled = false;
        Loin(); Dessine(false); if (!await Images(1)) return; Crete(); Marque("décor construit"); Pannes.Passe("titre"); if (!await Images(1)) return;
        // La planète et la bête se calculent en même temps, sur d'autres fils ; ici, quelques millisecondes par image.
        _montage = Montage.De(GetTree(), _derniere?.Creature ?? CreatureBlueprint.Pure("loup")); var globe = _globe.Montre(_derniere?.Planete ?? ParamPlanete.Hasard(3), 72);
        while (!_montage.Fini) { Avance(0.15f + 0.65f * _montage.Avance); if (!await Images(1)) return; }
        Bete(_montage.Faite); _montage.QueueFree(); _montage = null; Marque("créature construite");
        while (!globe.IsCompleted) if (!await Images(1)) return;
        await globe; Marque("planète construite"); if (!await Devoile()) return;
        _pret = true; Marque("décor montré"); Gels.Bilan("jusqu'au décor");
        if (shot == null) return;
        for (int i = 0; i < 90 || _noir.Visible; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        RenderingServer.RenderLoopEnabled = true; for (int i = 0; i < 2; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        DirAccess.MakeDirRecursiveAbsolute(shot[7..]); GetViewport().GetTexture().GetImage().SavePng($"{shot[7..]}/titre.png"); GetTree().Quit();
    }

    /// <summary>Laisse passer des images ; faux si l'on a quitté l'écran titre entre-temps.</summary>
    async System.Threading.Tasks.Task<bool> Images(int n) { for (int i = 0; i < n; i++) { if (!Present) return false; var a = GetTree(); await a.ToSignal(a, SceneTree.SignalName.ProcessFrame); } return Present; }
    bool Present => IsInstanceValid(this) && IsInsideTree();

    /// <summary>
    /// Rien du décor n'est dessiné avant d'être complet : le menu répond. La carte graphique prépare un programme pour chaque matière la première
    /// fois qu'elle la voit, et l'image attend. Les objets entrent donc un par un, sous le voile : plusieurs petites attentes au lieu d'une longue.
    /// </summary>
    async System.Threading.Tasks.Task<bool> Devoile()
    {
        var tout = FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>().Where(g => g.Visible && g.Layers != 0).ToList(); var ombres = tout.Select(g => g.CastShadow).ToList(); foreach (var g in tout) g.Visible = false;
        try
        {
            Dessine(true); if (!await Images(2)) return false; int n = 0;
            foreach (var g in tout)
            {
                // La peau de la bête, de loin la plus longue à préparer, entre en deux fois : sans son ombre, puis avec.
                var ombre = g.CastShadow; bool peau = g is MeshInstance3D { Skin: not null }; if (peau) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                Pannes.Passe("titre-devoile"); g.Visible = true; Avance(0.8f + 0.2f * ++n / tout.Count); if (!await Images(1)) return false; if (peau) { g.CastShadow = ombre; if (!await Images(1)) return false; }
            }
        }
        catch (Exception x) { GD.PushError($"dévoilement du titre interrompu : {x}"); for (int i = 0; i < tout.Count; i++) if (IsInstanceValid(tout[i])) { tout[i].Visible = true; tout[i].CastShadow = ombres[i]; } }   // le décor est là : il se montre d'un coup
        return await Images(1);
    }

    Montage _montage; ColorRect _trait;
    /// <summary>Le trait sous le mot d'attente : seul signe d'avancement. Il ne recule jamais.</summary>
    void Avance(float part) { _trait.Size = new Vector2(Mathf.Max(_trait.Size.X, Longueur * Mathf.Clamp(part, 0, 1)), 1); }
    const float Longueur = 150;

    SubViewport _loin;
    void Dessine(bool oui) { GetViewport().Disable3D = !oui; _loin.RenderTargetUpdateMode = oui ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; }
    /// <summary>La scène suivante dessine, elle, dès sa première image.</summary>
    public override void _ExitTree() { GetViewport().Disable3D = false; _montage?.Abandonne(); _montage = null; }

    static readonly bool Mesure = OS.GetCmdlineUserArgs().Contains("--depart");
    static void Marque(string quoi) { Gels.Marque(quoi); if (Mesure && !Gels.Actif) GD.Print($"[départ] {Time.GetTicksMsec(),7} ms  {quoi}"); }

    // ---------- Scène ----------

    /// <summary>Le ciel, la planète et son halo.</summary>
    void Loin()
    {
        var ciel = new Shader { Code = @"shader_type sky;
float h(vec3 p){ p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
void sky(){
	vec3 q = EYEDIR * 190.0; vec3 c = floor(q); vec3 f = fract(q) - 0.5; float a = h(c);
	float e = smoothstep(0.9970, 1.0, a) * smoothstep(0.42, 0.0, length(f));
	COLOR = mix(vec3(0.040, 0.058, 0.066), vec3(0.008, 0.011, 0.016), smoothstep(-0.12, 0.34, EYEDIR.y)) + vec3(0.9, 0.93, 1.0) * e * 1.3 * smoothstep(0.0, 0.25, EYEDIR.y);
}" };
        // Le ciel et la planète ont leur propre scène : l'atmosphère se calcule pour un globe de rayon 1.
        var loin = new SubViewport { OwnWorld3D = true, Size = new Vector2I(1280, 720), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Reglages.Lissage }; AddChild(loin); _loin = loin;
        loin.AddChild(new WorldEnvironment { Environment = Ambiance_(new Color(0.20f, 0.30f, 0.42f), 0.16f, ciel) });
        var s = new DirectionalLight3D { LightColor = new Color(1f, 0.88f, 0.72f), LightEnergy = 3.1f, ShadowEnabled = true, DirectionalShadowMaxDistance = 12f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal };
        loin.AddChild(s); s.LookAtFromPosition(new Vector3(1.0f, 0.62f, -0.95f) * 5f, Vector3.Zero);
        _globe = new ApercuGlobe(); loin.AddChild(_globe);
        var halo = new Shader { Code = @"shader_type spatial; render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled;
uniform vec3 astre; varying vec3 n; void vertex(){ n = normalize(VERTEX); }
void fragment(){
	float bord = 1.0 - abs(dot(NORMAL, VIEW)); float cote = dot(n, normalize(astre));
	float loin = clamp((bord - 0.447) / 0.553, 0.0, 1.0); float air = smoothstep(0.12, 0.447, bord) * pow(1.0 - loin, 2.6);
	ALBEDO = mix(vec3(0.10, 0.34, 0.42), vec3(1.0, 0.70, 0.42), smoothstep(0.25, 0.95, cote)) * air * (0.10 + 1.7 * smoothstep(-0.35, 0.9, cote));
}" };
        var mh = new ShaderMaterial { Shader = halo }; mh.SetShaderParameter("astre", new Vector3(1.0f, 0.62f, -0.95f));
        loin.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.2f, Height = 2.4f, RadialSegments = 96, Rings = 48, Material = mh } });
        var cam = new Camera3D { Fov = 36, Near = 0.02f, Far = 60, Position = new Vector3(-0.62f, -0.62f, 4.1f) }; loin.AddChild(cam); cam.MakeCurrent();
        var toile = new CanvasLayer { Layer = -1 }; AddChild(toile); var image = new TextureRect { Texture = loin.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered }; image.SetAnchorsPreset(Control.LayoutPreset.FullRect); toile.AddChild(image);
        void Ajuste() { loin.Size = (Vector2I)(GetViewport().GetVisibleRect().Size * Reglages.Rendu); loin.Msaa3D = Reglages.Lissage; }
        Ajuste(); GetViewport().SizeChanged += Ajuste; Reglages.Change += Ajuste; TreeExiting += () => { GetViewport().SizeChanged -= Ajuste; Reglages.Change -= Ajuste; };
    }

    void Crete()
    {
        // Contre-jour : la même lumière, derrière la bête, ne laisse que des arêtes.
        AddChild(new WorldEnvironment { Environment = Ambiance_(new Color(0.34f, 0.42f, 0.52f), 0.24f, null) });
        var k0 = new DirectionalLight3D { LightColor = new Color(1f, 0.86f, 0.70f), LightEnergy = 3.4f, ShadowEnabled = true, DirectionalShadowMaxDistance = 24f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal };
        AddChild(k0); k0.LookAtFromPosition(new Vector3(7f, 4.4f, -6f), Vector3.Zero);
        var f = new DirectionalLight3D { LightColor = new Color(0.55f, 0.70f, 0.82f), LightEnergy = 0.28f }; AddChild(f); f.LookAtFromPosition(new Vector3(-4f, 2.5f, 6f), Vector3.Zero);

        // La crête : un éperon de roche sombre où la bête s'arrête.
        var r = new Facettes(); const int n = 46; const float l = 26f;
        Vector3 P(int i, int j)
        {
            float x = (i / (float)n - 0.5f) * l + (Bruit.Alea(i, j, 5) - 0.5f) * 0.3f, z = 5f - j / (float)n * 17f + (Bruit.Alea(i, j, 6) - 0.5f) * 0.3f, d = new Vector2((x - 1.8f) / 2.2f, z / 1.9f).Length();
            float plat = 1f - Mathf.SmoothStep(0.8f, 2.1f, d);
            float h = -0.35f - 0.085f * Mathf.Abs(x - 1.8f) - Mathf.Max(0, -z - 1.5f) * 0.42f + (Bruit.Alea(i / 3, j / 3, 7) - 0.5f) * 0.55f + (Bruit.Alea(i, j, 8) - 0.5f) * 0.34f;
            return new Vector3(x, Mathf.Lerp(h, (Bruit.Alea(i, j, 9) - 0.5f) * 0.03f, plat), z);
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            Vector3 a = P(i, j), b = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); float g = 0.034f + 0.022f * Bruit.Alea(i, j, 10);
            r.Tri(a, d, c, new Color(g * 0.94f, g, g * 1.10f)); r.Tri(a, c, b, new Color(g, g * 1.08f, g * 1.2f));
        }
        AddChild(new MeshInstance3D { Mesh = r.Maillage(new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f, MetallicSpecular = 0.04f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }) });

    }

    void Bete(Creature c)
    {
        _cam = new Camera3D { Fov = 38, Near = 0.05f, Far = 200 }; AddChild(_cam); _cam.MakeCurrent(); Cadre(); if (c == null) return;
        _bete = c; AddChild(_bete); _bete.Position = new Vector3(1.9f, 0, 0); _bete.RotationDegrees = new Vector3(0, -58f, 0);
        float k = Mathf.Clamp(2.05f / Mathf.Max(_bete.TopHeight, _bete.BodyLength * 0.75f), 0.5f, 2.2f); _bete.Scale = Vector3.One * k;
    }

    static Godot.Environment Ambiance_(Color ambiant, float force, Shader ciel)
    {
        var e = new Godot.Environment
        {
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = ambiant, AmbientLightEnergy = force, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.05f, TonemapWhite = 2.4f, GlowEnabled = true, GlowIntensity = 0.4f, GlowBloom = 0.03f,
        };
        if (ciel != null) { e.BackgroundMode = Godot.Environment.BGMode.Sky; e.Sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = ciel }, RadianceSize = Sky.RadianceSizeEnum.Size64 }; }
        else { e.BackgroundMode = Godot.Environment.BGMode.Canvas; e.BackgroundCanvasMaxLayer = -1; e.TonemapMode = Godot.Environment.ToneMapper.Linear; e.GlowEnabled = false; }
        return e;
    }

    void Cadre() { _cam.Position = new Vector3(0.15f + 0.10f * Mathf.Sin(_t * 0.11f), 0.62f + 0.03f * Mathf.Sin(_t * 0.17f), 6.2f); _cam.LookAt(new Vector3(0.25f, 1.12f, 0)); }

    public override void _Process(double delta)
    {
        if (_pret && _noir.Visible)
        {
            _voile -= Mathf.Min((float)delta, 0.05f) * 0.8f; _noir.Modulate = _attente.Modulate = new Color(1, 1, 1, Mathf.Clamp(_voile, 0, 1)); if (_voile <= 0) _noir.Visible = _attente.Visible = false;
        }
        if (_cam == null) return; float dt = (float)delta; _t += dt; Cadre();
        if (_globe.Tourne != null) _globe.Tourne.Basis = new Basis(Vector3.Right, 0.35f) * new Basis(Vector3.Up, _t * 0.012f);
    }

    // ---------- Interface ----------

    /// <summary>Fond de l'image d'ouverture et du voile (application/boot_splash/bg_color).</summary>
    static readonly Color Nuit = new(0.012f, 0.015f, 0.018f);

    /// <summary>Le titre et le mot d'attente sur un fond uni : rien à lire ni à calculer. Ne pas déplacer sans refaire ouverture.png.</summary>
    void Voile()
    {
        var c = new CanvasLayer(); AddChild(c);
        var u = _ui = new Control { Theme = Ui.CreerTheme(), MouseFilter = Control.MouseFilterEnum.Ignore }; u.SetAnchorsPreset(Control.LayoutPreset.FullRect); c.AddChild(u);
        _noir = new ColorRect { Color = Nuit, MouseFilter = Control.MouseFilterEnum.Ignore }; _noir.SetAnchorsPreset(Control.LayoutPreset.FullRect); u.AddChild(_noir);
        var v = _menu = new VBoxContainer { AnchorTop = 0.5f, AnchorBottom = 0.5f, OffsetLeft = 92, OffsetRight = 520, OffsetTop = -262 }; v.AddThemeConstantOverride("separation", 8); u.AddChild(v);
        var t = Hud.Texte(74, 16, Ivoire); t.Text = "CHIMÈRE"; v.AddChild(t);
        var s = Hud.Texte(19, 1, Pale); s.Text = "Rien ici ne t’attend. Tout te regarde."; v.AddChild(s); v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 26) });
        _attente = Hud.Texte(17, 1, Pale); _attente.Text = "Préparation…"; _attente.AnchorTop = _attente.AnchorBottom = 1; _attente.OffsetLeft = 92; _attente.OffsetTop = -74; _attente.OffsetBottom = -44; _attente.GrowVertical = Control.GrowDirection.Begin; u.AddChild(_attente); Traversee.Previens(u);
        _trait = new ColorRect { Color = Pale with { A = 0.55f }, Position = new Vector2(0, 34), Size = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore }; _attente.AddChild(_trait);
    }

    /// <summary>L'image que le moteur montre avant que le jeu n'existe : « Titre.tscn -- --ouverture=fichier.png ».</summary>
    async System.Threading.Tasks.Task Ouverture(string vers)
    {
        await Images(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(vers); GetTree().Quit();
    }

    void Menu()
    {
        _menuFait = true; var v = _menu; Button premier = null;
        void Choix(string nom, string dit, Action a)
        {
            var b = Ui.Bouton_(nom, 19); b.CustomMinimumSize = new Vector2(380, 46); b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; b.TooltipText = dit; b.FocusMode = Control.FocusModeEnum.All; b.Pressed += a; v.AddChild(b); premier ??= b;
        }
        if (_derniere is { } l)
        {
            var c0 = l.Creature; string nom = string.IsNullOrWhiteSpace(c0.Name) ? "ta lignée" : c0.Name;
            Choix($"Reprendre {nom}", $"{l.Planete.Nom}, {l.NomAge}, génération {l.F.Generation}, {l.Adn} ADN", () => { Session.Lignee = l; Session.Planete = l.Planete.Copie(); Session.Current = c0; Va("World"); });
            var d = Hud.Texte(15, 1, Pale); d.Text = $"{l.Planete.Nom}   ·   {l.NomAge}   ·   génération {l.F.Generation}"; v.AddChild(d); v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        }
        if (Cellule.Gardee.Lit() is { } g)
        {
            Choix("Reprendre la cellule", "Retrouver la goutte d’eau où tu l’as laissée", () => { Cellule.Gardee.AReprendre = g; Va("Cellule"); });
            var dg = Hud.Texte(15, 1, Pale); dg.Text = g.Dit; v.AddChild(dg); v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        }
        Choix("Nouvelle lignée", "Commencer au début : une cellule, dans une goutte d’eau", () => Va("Cellule"));
        Choix("Naître sur la terre ferme", "Passer la cellule et choisir tout de suite un monde", () => Va("Generateur"));
        Choix("Atelier libre", "Assembler ce que tu veux, sans compter l’ADN", () => Va("Builder"));
        Button reglages = null; Choix("Réglages", "Image, caméra, son, touches", () => EcranReglages.Ouvre(this, reglages)); reglages = v.GetChild<Button>(-1);
        Choix("Quitter", "", () => GetTree().Quit());
        if (OS.GetCmdlineUserArgs().Contains("--reglages")) EcranReglages.Ouvre(this, reglages);
        premier?.CallDeferred(Control.MethodName.GrabFocus);
    }

    void Va(string scene) { if (scene != "World") Traversee.Va(GetTree(), scene); else GetTree().ChangeSceneToFile($"res://scenes/{scene}.tscn"); }
}
