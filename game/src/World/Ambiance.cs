using System;
using Godot;

namespace Chimere.World;

/// <summary>Ciel, lumière rasante, brume et étalonnage (références : images 07 et 08).</summary>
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
            SkyMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ciel.gdshader") },
            ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128,
        };
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = ciel,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 0.5f,
            AmbientLightColor = new Color(0.40f, 0.42f, 0.46f), AmbientLightEnergy = 2.0f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 1.15f, TonemapWhite = 1.6f,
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
        for (int i = 0; i < 16; i++) { float a = R(0, Mathf.Tau), d = R(5, 75); Nappe(Ile.CentreMarais.X + Mathf.Cos(a) * d, Ile.CentreMarais.Y + Mathf.Sin(a) * d, R(38, 70), R(7, 13)); }
        for (int i = 0; i < 14; i++) { float a = R(0, Mathf.Tau), d = R(25, 125); Nappe(Mathf.Cos(a) * d, Mathf.Sin(a) * d + 20, R(45, 80), R(7, 12)); }
        for (int i = 0; i < 8; i++) Nappe(R(-70, 70), R(-150, -75), R(45, 80), R(10, 18));
        for (int i = 0; i < 20; i++) { float a = i / 20f * Mathf.Tau, d = R(215, 300); Nappe(Mathf.Cos(a) * d, Mathf.Sin(a) * d, R(110, 190), R(20, 42)); }
    }
}
