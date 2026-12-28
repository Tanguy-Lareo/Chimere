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
        RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
        AddChild(Soleil);
        Soleil.LookAtFromPosition(DirLumiere * 100f, Vector3.Zero);
        var appoint = new DirectionalLight3D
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

    /// <summary>Fond le ciel, la lumière et la brume vers ceux de l'endroit ; « net » : sans transition.</summary>
    public void Suit(Ile ile, Vector3 p, float dt, bool net = false)
    {
        ile.Poids(p.X, p.Z, _poids);
        var but = new Climat();
        for (int i = 0; i < Biomes.Nb; i++) but.Ajoute(Biomes.Tous[i].Climat, _poids[i]);
        if (!_pose || net) { _climat = but; _tCiel = 0; _pose = true; }
        else _climat = Climat.Fondu(_climat, but, 1f - Mathf.Exp(-0.9f * dt));
        _tCiel -= dt;
        Applique(_climat);
        Particules(p, dt);
    }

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
        var v = (Lin(c.CielHaut), Lin(c.CielBas), Lin(c.Brume), c.Couvert);
        if (v == _cielPose) return;
        _cielPose = v;
        RenderingServer.GlobalShaderParameterSet("ciel_haut", v.Item1);
        RenderingServer.GlobalShaderParameterSet("ciel_bas", v.Item2);
        RenderingServer.GlobalShaderParameterSet("brume_air", v.Item3);
        RenderingServer.GlobalShaderParameterSet("nuage_clair", Lin(c.NuageClair));
        RenderingServer.GlobalShaderParameterSet("nuage_sombre", Lin(c.NuageSombre));
        RenderingServer.GlobalShaderParameterSet("astre", Lin(c.Astre));
        RenderingServer.GlobalShaderParameterSet("couvert", c.Couvert);
        _ciel.SetShaderParameter("energie", 1f + 1e-5f * (++_versionCiel % 2));   // marque le ciel comme changé
    }
    (Vector3, Vector3, Vector3, float) _cielPose;

    // ---------- Neige, spores, pollen, sable ----------

    readonly List<(GpuParticles3D p, Func<float[], float> part)> _airs = new();

    void Particules(Vector3 p, float dt)
    {
        if (DisplayServer.GetName() == "headless") return;
        if (_airs.Count == 0)
        {
            float P(float[] w, Zone z) => w[(int)z];
            _airs.Add((Air(1500, 0.045f, new Color(0.95f, 0.97f, 1f, 0.9f), new Vector3(0.9f, -1.7f, 0.5f), 0.5f, 9f, false), w => P(w, Zone.Neige)));
            _airs.Add((Air(420, 0.055f, new Color(0.55f, 1f, 0.92f, 0.95f), new Vector3(0.1f, 0.22f, 0.05f), 0.25f, 9f, true), w => P(w, Zone.Champignons)));
            _airs.Add((Air(260, 0.030f, new Color(1f, 0.92f, 0.62f, 0.8f), new Vector3(0.35f, 0.05f, 0.2f), 0.25f, 9f, true), w => 0.6f * P(w, Zone.Prairie) + 0.7f * P(w, Zone.Bosquet) + P(w, Zone.Jungle)));
            _airs.Add((Air(420, 0.030f, new Color(0.95f, 0.76f, 0.52f, 0.55f), new Vector3(3.2f, 0.12f, 1.9f), 0.8f, 5f, false), w => 0.9f * P(w, Zone.Desert) + 0.6f * P(w, Zone.Savane)));
        }
        foreach (var (a, part) in _airs)
        {
            float w = part(_poids);
            a.Visible = w > 0.03f; a.Emitting = a.Visible;
            if (!a.Visible) continue;
            a.AmountRatio = Mathf.Clamp(w, 0.05f, 1f);
            a.GlobalPosition = p + Vector3.Up * 4f;
        }
    }

    GpuParticles3D Air(int nombre, float taille, Color col, Vector3 vent, float ecart, float vie, bool lueur)
    {
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = col, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, DisableFog = lueur, DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 1.2f, DistanceFadeMaxDistance = 4f, VertexColorUseAsAlbedo = true,
            BlendMode = lueur ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
        };
        // Losange : une facette de plus dans un monde de facettes.
        var quad = new QuadMesh { Size = Vector2.One * taille, Material = mat };
        var fondu = new Curve(); fondu.AddPoint(new Vector2(0, 0)); fondu.AddPoint(new Vector2(0.15f, 1)); fondu.AddPoint(new Vector2(0.85f, 1)); fondu.AddPoint(new Vector2(1, 0));
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(20, 6, 20),
            Direction = vent.Normalized(), Spread = 18f, InitialVelocityMin = vent.Length() * (1 - ecart), InitialVelocityMax = vent.Length() * (1 + ecart), Gravity = Vector3.Zero,
            ScaleMin = 0.5f, ScaleMax = 1.4f, AngleMin = 0, AngleMax = 360, TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.6f, TurbulenceNoiseScale = 4f, TurbulenceInfluenceMin = 0.03f, TurbulenceInfluenceMax = 0.10f,
            ScaleCurve = new CurveTexture { Curve = fondu },
        };
        var g = new GpuParticles3D { Amount = nombre, Lifetime = vie, Preprocess = vie, ProcessMaterial = pm, DrawPass1 = quad, LocalCoords = false, VisibilityAabb = new Aabb(-40, -20, -40, 80, 40, 80), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(g);
        return g;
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
