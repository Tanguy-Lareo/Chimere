using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>Ciel, lumière rasante, brume et étalonnage, propres à chaque biome et fondus de l'un à l'autre.</summary>
public partial class Ambiance : Node3D
{
    /// <summary>Direction de la trouée pâle ; même azimut que DIR_TROUEE dans monde_commun.gdshaderinc.</summary>
    public static readonly Vector3 DirLumiere = new Vector3(0.6225f, 0.36f, -0.7762f).Normalized();

    public DirectionalLight3D Soleil;
    public Godot.Environment Env;
    DirectionalLight3D _appoint;

    public override void _Ready()
    {
        var ciel = new Sky
        {
            SkyMaterial = _ciel = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ciel.gdshader") },
            ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128,
        };
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = ciel,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 0.35f,
            AmbientLightColor = new Color(0.40f, 0.42f, 0.46f), AmbientLightEnergy = 2.0f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.15f, TonemapWhite = 2.2f,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.0085f,
            FogLightColor = new Color(0.283f, 0.304f, 0.323f), FogLightEnergy = 1f, FogSunScatter = 0.03f,
            FogAerialPerspective = 0.35f, FogSkyAffect = 0f,
            SsaoEnabled = true, SsaoRadius = 1.4f, SsaoIntensity = 2.2f, SsaoPower = 1.5f,
            GlowEnabled = true, GlowIntensity = 0.35f, GlowBloom = 0.02f, GlowHdrThreshold = 0.85f,
            AdjustmentEnabled = true, AdjustmentSaturation = 0.88f, AdjustmentContrast = 1.06f, AdjustmentBrightness = 1f,
        };
        AddChild(new WorldEnvironment { Environment = Env });

        // Lumière rasante, pâle, venant de la trouée ; léger remplissage froid opposé pour lire les facettes à l'ombre.
        Soleil = new DirectionalLight3D
        {
            LightColor = new Color(1f, 0.90f, 0.76f), LightEnergy = 1.55f, LightAngularDistance = 0f,
            ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
            DirectionalShadowMaxDistance = 100f, ShadowBias = 0.06f, ShadowNormalBias = 2.2f, ShadowBlur = 1.3f,
            DirectionalShadowFadeStart = 0.7f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly,
        };
        void Regle() { Core.Reglages.Regle(Soleil); Env.SsaoEnabled = Core.Reglages.Occlusion; }
        Regle(); Core.Reglages.Change += Regle; TreeExiting += () => Core.Reglages.Change -= Regle;
        AddChild(Soleil);
        Soleil.LookAtFromPosition(DirLumiere * 100f, Vector3.Zero);
        var appoint = _appoint = new DirectionalLight3D
        {
            LightColor = new Color(0.72f, 0.77f, 0.85f), LightEnergy = 0.24f, ShadowEnabled = false,
            SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, LightSpecular = 0f,
        };
        AddChild(appoint);
        appoint.LookAtFromPosition(new Vector3(-0.75f, 0.75f, 0.45f) * 100f, Vector3.Zero);
        Applique(Biomes.Tous[0].Climat);
    }

    // ---------- Climat ----------

    ShaderMaterial _ciel;
    Climat _climat;
    bool _pose;
    float _tCiel;
    int _versionCiel;
    /// <summary>Vrai : la brume n'est plus réglée par le climat (vues aériennes).</summary>
    public bool BrumeLibre;
    public float Lourdeur => _climat.Couvert;
    readonly float[] _poids = new float[Biomes.Nb];

    /// <summary>Quelque chose passe devant le ciel : 0 rien, 1 le jour s'éteint.</summary>
    public float Ombre;

    static Climat Eclipse(Climat c)
    {
        static Color V(Color c, Color vers, float t) => c.Lerp(vers, t);
        c.CielHaut = V(c.CielHaut, new Color(0.055f, 0.075f, 0.085f), 0.88f); c.CielBas = V(c.CielBas, new Color(0.26f, 0.32f, 0.30f), 0.88f); c.Brume = V(c.Brume, new Color(0.22f, 0.28f, 0.27f), 0.85f);
        c.NuageClair = V(c.NuageClair, new Color(0.24f, 0.28f, 0.27f), 0.9f); c.NuageSombre = V(c.NuageSombre, new Color(0.05f, 0.065f, 0.07f), 0.9f); c.Astre = V(c.Astre, new Color(0.30f, 0.34f, 0.32f), 0.92f);
        c.Couvert = Mathf.Max(c.Couvert, 0.92f); c.ForceSoleil *= 0.22f; c.ForceAmbiante *= 0.62f; c.Densite = Mathf.Max(c.Densite * 1.7f, 0.006f); c.Saturation *= 0.72f; c.Soleil = V(c.Soleil, new Color(0.62f, 0.72f, 0.70f), 0.7f); c.Ambiante = V(c.Ambiante, new Color(0.45f, 0.56f, 0.55f), 0.6f);
        return c;
    }

    /// <summary>Fond le ciel, la lumière et la brume vers ceux de l'endroit ; « net » : sans transition.</summary>
    public void Suit(Terrain ile, Vector3 p, float dt, bool net = false)
    {
        ile.Poids(p.X, p.Z, _poids); _cimes = Bruit.Lisse(22f, 44f, ile.HeightAt(p.X, p.Z)) * (1f - Noir);
        var but = new Climat();
        for (int i = 0; i < Biomes.Nb; i++) but.Ajoute(ile.ClimatDe(i), _poids[i]);
        but.Densite = ile.Brume(p.X, p.Z, but.Densite);
        if (Heures is { Active: true } h) { h.Suit(dt, net); but = h.Teinte(but); Oriente(h); }
        if (Meteo is { Active: true } mt) { mt.Suit((ile as Globe)?.Ici(p) ?? Vector3.Up, dt, net); but = mt.Teinte(but, Obscur); }
        // La nuit a déjà pris l'essentiel de la lumière : ce qui passe devant le ciel n'éteint que le reste.
        if (Ombre > 0.001f) but = Climat.Fondu(but, Eclipse(but), Ombre * (1f - 0.35f * Obscur));
        if (!_pose || net) { _climat = but; _tCiel = 0; _pose = true; }
        else _climat = Climat.Fondu(_climat, but, 1f - Mathf.Exp(-0.9f * dt));
        _tCiel -= dt;
        Applique(_climat);
        _eclair = 0;
        Particules();
    }

    /// <summary>Obscurité de la nuit, zéro quand l'heure est fixe.</summary>
    public float Obscur => Heures is { Active: true } h ? h.Nuit : 0;
    /// <summary>L'heure et le temps qu'il fait ; nul sur l'île, qui n'a qu'un seul jour.</summary>
    public Heures Heures; public Meteo Meteo;

    /// <summary>Tourne la lumière, le ciel et les lunes vers l'heure du lieu.</summary>
    Vector3 _vers;
    void Oriente(Heures h)
    {
        var l = h.Lumiere; if (l.DistanceSquaredTo(_vers) > 3e-6f) _vers = l; l = _vers; Soleil.LookAtFromPosition(l * 100f, Vector3.Zero); _appoint.LookAtFromPosition(new Vector3(-l.X * 0.96f, 0.75f, -l.Z * 0.96f) * 100f, Vector3.Zero); _appoint.LightEnergy = 0.24f * (1 - 0.45f * h.Nuit);
        var c = h.Haut > -0.07f ? h.Soleil : h.Lune; var s = h.Soleil.Lerp(h.Phases, h.Nuit).Normalized();
        RenderingServer.GlobalShaderParameterSet("soleil_dir", new Vector4(c.X, c.Y, c.Z, 0)); RenderingServer.GlobalShaderParameterSet("nuit_ciel", new Vector4(s.X, s.Y, s.Z, h.Nuit));
        RenderingServer.GlobalShaderParameterSet("lune_a", new Vector4(h.Lune.X, h.Lune.Y, h.Lune.Z, Mathf.Cos(0.062f)));
    }

    SousMarin _sousMarin; bool _immerge;
    /// <summary>Caméra sous la surface : l'eau remplace l'air (voir <see cref="SousMarin"/>), et ce qui vole dans l'air disparaît.</summary>
    public void Immerge(Terrain sol, CameraSuivi cam, float dt)
    {
        if (_sousMarin == null) AddChild(_sousMarin = new SousMarin(this));
        bool dedans = _sousMarin.Suit(sol, cam, _climat, dt);
        if (dedans) foreach (var (n, _, _) in _airs) n.Visible = false;
        else if (_immerge) { Applique(_climat); if (_airs.Count > 0) Particules(); }
        _immerge = dedans;
    }
    public void Souffle(Terrain sol, Vector3 gueule, bool poumons, float reste, float dt) => _sousMarin?.Expire(sol, gueule, poumons, reste, dt);

    /// <summary>Force de la neige qui file sur les hauteurs ; obscurité des galeries, de 0 (au jour) à 1.</summary>
    float _cimes; public float Noir { get; private set; }

    /// <summary>Dans une montagne creuse, le ciel, le soleil et la brume s'éteignent à mesure qu'on s'enfonce.</summary>
    public void Enfonce(Terrain sol, Vector3 oeil, float dt)
    {
        float but = sol.Dedans(oeil), avant = Noir; Noir = dt <= 0 || Mathf.Abs(but - Noir) < 0.002f ? but : Mathf.Lerp(Noir, but, 1f - Mathf.Exp(-3.5f * dt));
        if (Noir < 0.002f && avant < 0.002f) return;
        float n = Noir, plein = 1f - n; var c = _climat;
        Env.AmbientLightEnergy = Mathf.Lerp(c.ForceAmbiante, 0.16f, n); Env.AmbientLightColor = c.Ambiante.Lerp(new Color(0.42f, 0.58f, 0.62f), n); Env.AmbientLightSkyContribution = 0.35f * plein * plein;
        Env.ReflectedLightSource = n > 0.6f ? Godot.Environment.ReflectionSource.Disabled : Godot.Environment.ReflectionSource.Sky;
        Env.FogLightColor = c.Brume.Lerp(new Color(0.030f, 0.046f, 0.052f), Mathf.Sqrt(n)); Env.FogDensity = Mathf.Lerp(c.Densite, 0.013f, n); Env.FogSunScatter = 0.03f * plein; Env.FogAerialPerspective = 0.35f * plein;
        Env.AdjustmentSaturation = Mathf.Lerp(c.Saturation, 0.95f, n); Env.TonemapExposure = Mathf.Lerp(c.Exposition, 1.25f, n);
        // Le dehors, vu du dedans, garde son jour : ses matières rajoutent ce que l'obscurité leur retire.
        var perdu = Lin(c.Ambiante) * (c.ForceAmbiante * 0.75f * n); RenderingServer.GlobalShaderParameterSet("jour_dehors", new Vector4(perdu.X, perdu.Y, perdu.Z, n));
        Soleil.Visible = !((sol as Globe)?.Clos ?? false);
        _appoint.LightEnergy = 0.24f * plein; if (n > 0.5f) foreach (var (e, _, _) in _airs) e.Visible = false; else if (avant > 0.5f && _airs.Count > 0) Particules();
    }

    float _eclair;
    /// <summary>Lueur d'orage : tout le paysage blanchit un instant. Direction de l'éclair, dans la scène.</summary>
    public void Eclair(float force, Vector3 dir)
    {
        if (force < 0.002f && _eclair < 0.002f || Noir > 0.3f) return;
        _eclair = force; var c = _climat; var froid = new Color(0.74f, 0.83f, 1f);
        Env.AmbientLightEnergy = c.ForceAmbiante * (1 + 0.8f * force) + 0.9f * force * Obscur; Env.AmbientLightColor = c.Ambiante.Lerp(froid, 0.7f * force);
        Soleil.LightEnergy = c.ForceSoleil * (1 + 0.8f * force); Env.FogLightColor = c.Brume.Lerp(froid, 0.24f * force);
        RenderingServer.GlobalShaderParameterSet("eclair", new Vector4(dir.X, dir.Y, dir.Z, force));
    }

    public override void _ExitTree() { foreach (var n in new[] { "soleil_dir", "nuit_ciel" }) RenderingServer.GlobalShaderParameterSet(n, new Vector4(0.5884f, 0.3403f, -0.7337f, 0)); RenderingServer.GlobalShaderParameterSet("eclair", new Vector4(0, 1, 0, 0)); RenderingServer.GlobalShaderParameterSet("aurore", 0f); RenderingServer.GlobalShaderParameterSet("dans_eau", Vector4.Zero); RenderingServer.GlobalShaderParameterSet("jour_dehors", Vector4.Zero); }

    static Vector3 Lin(Color c) { c = c.SrgbToLinear(); return new Vector3(c.R, c.G, c.B); }

    void Applique(in Climat c)
    {
        Soleil.LightColor = c.Soleil; Soleil.LightEnergy = c.ForceSoleil;
        Env.AmbientLightColor = c.Ambiante; Env.AmbientLightEnergy = c.ForceAmbiante;
        Env.FogLightColor = c.Brume; if (!BrumeLibre) Env.FogDensity = c.Densite;
        Env.AdjustmentSaturation = c.Saturation; Env.TonemapExposure = c.Exposition;
        // Le reflet du ciel est recalculé quand il change : quelques fois par seconde au plus.
        if (_tCiel > 0) return;
        _tCiel = 0.25f;
        var v = (Lin(c.CielHaut), Lin(c.CielBas), Lin(c.Brume), c.Couvert + 10f * c.Aurore);
        if (v == _cielPose) return;
        _cielPose = v;
        RenderingServer.GlobalShaderParameterSet("ciel_haut", v.Item1);
        RenderingServer.GlobalShaderParameterSet("ciel_bas", v.Item2);
        RenderingServer.GlobalShaderParameterSet("brume_air", v.Item3);
        RenderingServer.GlobalShaderParameterSet("nuage_clair", Lin(c.NuageClair));
        RenderingServer.GlobalShaderParameterSet("nuage_sombre", Lin(c.NuageSombre));
        RenderingServer.GlobalShaderParameterSet("astre", Lin(c.Astre));
        RenderingServer.GlobalShaderParameterSet("couvert", c.Couvert); RenderingServer.GlobalShaderParameterSet("aurore", c.Aurore);
        // Le ciel visible suit à chaque fois ; son reflet, plus coûteux, attend que la différence se voie.
        var w = _refletPose; if (_reflet && v.Item1.DistanceTo(w.Item1) + v.Item2.DistanceTo(w.Item2) + v.Item3.DistanceTo(w.Item3) + 0.05f * Mathf.Abs(v.Item4 - w.Item4) < 0.004f) return; _refletPose = v; _reflet = true; Reflets++;
        _ciel.SetShaderParameter("energie", 1f + 1e-5f * (++_versionCiel % 2));   // marque le ciel comme changé
    }
    (Vector3, Vector3, Vector3, float) _cielPose, _refletPose; bool _reflet;
    /// <summary>Reflets du ciel recalculés depuis le début (essais).</summary>
    public int Reflets { get; private set; }

    // ---------- Neige, spores, pollen, sable ----------

    readonly List<(MultiMeshInstance3D n, ShaderMaterial m, Func<float[], float> part)> _airs = new();

    void Particules()
    {
        if (DisplayServer.GetName() == "headless") return;
        if (_airs.Count == 0)
        {
            float P(float[] w, Zone z) => w[(int)z];
            Air(1700, 0.045f, new Color(0.95f, 0.97f, 1f, 0.9f), new Vector3(0.9f, -1.7f, 0.5f), w => Mathf.Max(P(w, Zone.Neige), P(w, Zone.Montagne) * _cimes));
            Air(480, 0.055f, new Color(0.55f, 1f, 0.92f, 0.95f), new Vector3(0.1f, 0.22f, 0.05f), w => P(w, Zone.Champignons));
            Air(300, 0.030f, new Color(1f, 0.92f, 0.62f, 0.8f), new Vector3(0.35f, 0.05f, 0.2f), w => 0.6f * P(w, Zone.Prairie) + 0.7f * P(w, Zone.Bosquet) + P(w, Zone.Jungle));
            Air(480, 0.030f, new Color(0.95f, 0.76f, 0.52f, 0.55f), new Vector3(3.2f, 0.12f, 1.9f), w => 0.9f * P(w, Zone.Desert) + 0.6f * P(w, Zone.Savane));
            // Biomes spéciaux : cendres et braises, brume jaune, poussière de cristal, pluie.
            Air(1100, 0.050f, new Color(0.50f, 0.46f, 0.45f, 0.85f), new Vector3(0.7f, -0.75f, 0.35f), w => P(w, Zone.Feu));
            Air(260, 0.036f, new Color(1f, 0.42f, 0.10f, 1f), new Vector3(0.9f, 1.15f, 0.4f), w => P(w, Zone.Feu)).SetShaderParameter("force", 3.4f);
            Air(260, 0.032f, new Color(0.94f, 0.86f, 0.46f, 0.6f), new Vector3(0.8f, 0.25f, 0.5f), w => P(w, Zone.Soufre));
            var eclat = Air(760, 0.046f, new Color(0.60f, 0.84f, 1f, 1f), new Vector3(0.10f, -0.10f, 0.06f), w => P(w, Zone.Cristal)); eclat.SetShaderParameter("force", 2.6f); eclat.SetShaderParameter("scintille", 1f);
            Air(1500, 0.011f, new Color(0.62f, 0.68f, 0.80f, 0.30f), new Vector3(2.2f, -13f, 1.2f), w => Mathf.Max(P(w, Zone.Foudre), T(Temps.Orage))).SetShaderParameter("etire", 0.62f);
            // Le temps qu'il fait, et les lueurs qui sortent la nuit.
            float T(Temps t) => Meteo is { Active: true } mt ? mt.De(t) : 0; float N(float[] w) => Obscur * (1f - (Meteo is { Active: true } mt ? Mathf.Max(mt.Eau, Mathf.Max(mt.De(Temps.Sable), mt.De(Temps.Neige))) : 0));
            Air(1500, 0.010f, new Color(0.66f, 0.72f, 0.80f, 0.26f), new Vector3(1.0f, -11f, 0.6f), w => T(Temps.Pluie)).SetShaderParameter("etire", 0.48f);
            Air(1500, 0.050f, new Color(0.95f, 0.97f, 1f, 0.9f), new Vector3(2.6f, -1.5f, 1.4f), w => T(Temps.Neige));
            Air(1900, 0.030f, new Color(0.84f, 0.62f, 0.40f, 0.62f), new Vector3(11f, -0.25f, 6.4f), w => T(Temps.Sable)).SetShaderParameter("etire", 0.34f);
            var luciole = Air(200, 0.040f, new Color(0.62f, 0.95f, 0.42f, 1f), new Vector3(0.10f, 0.02f, 0.06f), w => N(w) * (0.55f * P(w, Zone.Prairie) + P(w, Zone.Bosquet) + 0.9f * P(w, Zone.Marais) + P(w, Zone.Jungle) + 0.3f * P(w, Zone.Savane) + 0.4f * P(w, Zone.Lagon))); luciole.SetShaderParameter("force", 2.4f); luciole.SetShaderParameter("scintille", 1f); luciole.SetShaderParameter("boite", new Vector3(36f, 5f, 36f));
        }
        foreach (var (n, m, part) in _airs)
        {
            float w = part(_poids);
            n.Visible = w > 0.03f;
            if (n.Visible) m.SetShaderParameter("part", Mathf.Clamp(w, 0f, 1f));
        }
    }

    ShaderMaterial Air(int nombre, float taille, Color col, Vector3 vent, Func<float[], float> part)
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/air.gdshader"), RenderPriority = 5 };
        mat.SetShaderParameter("taille", taille); mat.SetShaderParameter("teinte", col); mat.SetShaderParameter("vent", vent);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One, Material = mat }, InstanceCount = nombre };
        var r = new Random(nombre);
        for (int i = 0; i < nombre; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble())); }
        var n = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-4000, -4000, -4000, 8000, 8000, 8000) };
        AddChild(n);
        _airs.Add((n, mat, part));
        return mat;
    }

    /// <summary>Nappes de brume basses, plus denses sur le marais, au pied du bosquet et au large.</summary>
    public void PoseBrume(Ile ile)
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/brume.gdshader"), RenderPriority = 4 };
        var quad = new QuadMesh { Size = Vector2.One, Material = mat };
        var rng = new Random(11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        void Nappe(float x, float z, float l, float h)
        {
            float y = Mathf.Max(ile.HeightAt(x, z), 0f);
            var m = new MeshInstance3D { Mesh = quad, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-1, -1, -1, 2, 2, 2) };
            AddChild(m);
            m.Position = new Vector3(x, y + h * 0.28f, z);
            m.Scale = new Vector3(l, h, l);
        }
        // Épaisse sur le marais ; ailleurs, quelques voiles au ras des creux.
        for (int i = 0; i < 20; i++) { float a = R(0, Mathf.Tau), d = R(5, 72); Nappe(Ile.CentreMarais.X + Mathf.Cos(a) * d, Ile.CentreMarais.Y + Mathf.Sin(a) * d, R(38, 70), R(7, 13)); }
        foreach (var (z, n) in new[] { (Zone.Jungle, 9), (Zone.Champignons, 9), (Zone.Bosquet, 4), (Zone.Neige, 4) })
        {
            var c = Biomes.De(z).Centre;
            for (int i = 0; i < n; i++) { float a = R(0, Mathf.Tau), d = R(5, 72); Nappe(c.X + Mathf.Cos(a) * d, c.Y + Mathf.Sin(a) * d, R(38, 66), R(6, 11)); }
        }
        for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.Tau, d = R(400, 500); Nappe(Mathf.Cos(a) * d, Mathf.Sin(a) * d, R(150, 230), R(18, 34)); }
    }
}
