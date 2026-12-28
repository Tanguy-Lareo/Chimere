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
        ile.Poids(p.X, p.Z, _poids);
        var but = new Climat();
        for (int i = 0; i < Biomes.Nb; i++) but.Ajoute(ile.ClimatDe(i), _poids[i]);
        if (Ombre > 0.001f) but = Climat.Fondu(but, Eclipse(but), Ombre);
        if (!_pose || net) { _climat = but; _tCiel = 0; _pose = true; }
        else _climat = Climat.Fondu(_climat, but, 1f - Mathf.Exp(-0.9f * dt));
        _tCiel -= dt;
        Applique(_climat);
        _eclair = 0;
        Particules();
    }

    float _immerge;
    /// <summary>Caméra sous la surface : l'eau remplace l'air, plus dense et plus noire avec la profondeur.</summary>
    public void Immerge(Terrain sol, CameraSuivi cam, float dt)
    {
        bool dedans = cam.SousEau; var e = Env;
        if (!dedans) { if (_immerge > 0) { _immerge = 0; e.FogDepthCurve = 1; e.FogSkyAffect = 0f; e.FogSunScatter = 0.03f; e.FogAerialPerspective = 0.35f; Applique(_climat); } return; }
        var p = cam.GlobalPosition; float fond = Mathf.Max(0, sol.Eau(p.X, p.Z) - p.Y); var t = sol.TeinteEau(p.X, p.Z);
        _immerge = 1; float nuit = Mathf.Exp(-fond * 0.055f), trouble = t.A * 3f;
        var c = new Color(t.R, t.G, t.B).Lerp(new Color(0.10f, 0.26f, 0.30f), 0.55f);
        e.FogSkyAffect = 1f; e.FogSunScatter = 0; e.FogAerialPerspective = 0;
        e.FogLightColor = c * (0.35f + 0.75f * nuit); e.FogDensity = 0.030f + 0.05f * trouble + 0.0012f * fond;
        e.AmbientLightColor = c.Lerp(new Color(0.55f, 0.75f, 0.78f), 0.45f); e.AmbientLightEnergy = _climat.ForceAmbiante * (0.45f + 0.65f * nuit);
        Soleil.LightColor = _climat.Soleil.Lerp(new Color(0.42f, 0.78f, 0.80f), 0.75f); Soleil.LightEnergy = _climat.ForceSoleil * (0.15f + 0.75f * nuit);
    }

    float _eclair;
    /// <summary>Lueur d'orage : tout le paysage blanchit un instant. Direction de l'éclair, dans la scène.</summary>
    public void Eclair(float force, Vector3 dir)
    {
        if (force < 0.002f && _eclair < 0.002f) return;
        _eclair = force; var c = _climat; var froid = new Color(0.74f, 0.83f, 1f);
        Env.AmbientLightEnergy = c.ForceAmbiante * (1 + 0.8f * force); Env.AmbientLightColor = c.Ambiante.Lerp(froid, 0.7f * force);
        Soleil.LightEnergy = c.ForceSoleil * (1 + 0.8f * force); Env.FogLightColor = c.Brume.Lerp(froid, 0.24f * force);
        RenderingServer.GlobalShaderParameterSet("eclair", new Vector4(dir.X, dir.Y, dir.Z, force));
    }

    public override void _ExitTree() { RenderingServer.GlobalShaderParameterSet("eclair", new Vector4(0, 1, 0, 0)); RenderingServer.GlobalShaderParameterSet("aurore", 0f); }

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
        _ciel.SetShaderParameter("energie", 1f + 1e-5f * (++_versionCiel % 2));   // marque le ciel comme changé
    }
    (Vector3, Vector3, Vector3, float) _cielPose;

    // ---------- Neige, spores, pollen, sable ----------

    readonly List<(MultiMeshInstance3D n, ShaderMaterial m, Func<float[], float> part)> _airs = new();

    void Particules()
    {
        if (DisplayServer.GetName() == "headless") return;
        if (_airs.Count == 0)
        {
            float P(float[] w, Zone z) => w[(int)z];
            Air(1700, 0.045f, new Color(0.95f, 0.97f, 1f, 0.9f), new Vector3(0.9f, -1.7f, 0.5f), w => P(w, Zone.Neige));
            Air(480, 0.055f, new Color(0.55f, 1f, 0.92f, 0.95f), new Vector3(0.1f, 0.22f, 0.05f), w => P(w, Zone.Champignons));
            Air(300, 0.030f, new Color(1f, 0.92f, 0.62f, 0.8f), new Vector3(0.35f, 0.05f, 0.2f), w => 0.6f * P(w, Zone.Prairie) + 0.7f * P(w, Zone.Bosquet) + P(w, Zone.Jungle));
            Air(480, 0.030f, new Color(0.95f, 0.76f, 0.52f, 0.55f), new Vector3(3.2f, 0.12f, 1.9f), w => 0.9f * P(w, Zone.Desert) + 0.6f * P(w, Zone.Savane));
            // Biomes spéciaux : cendres et braises, brume jaune, poussière de cristal, pluie.
            Air(1100, 0.050f, new Color(0.50f, 0.46f, 0.45f, 0.85f), new Vector3(0.7f, -0.75f, 0.35f), w => P(w, Zone.Feu));
            Air(260, 0.036f, new Color(1f, 0.42f, 0.10f, 1f), new Vector3(0.9f, 1.15f, 0.4f), w => P(w, Zone.Feu)).SetShaderParameter("force", 3.4f);
            Air(260, 0.032f, new Color(0.94f, 0.86f, 0.46f, 0.6f), new Vector3(0.8f, 0.25f, 0.5f), w => P(w, Zone.Soufre));
            var eclat = Air(760, 0.046f, new Color(0.60f, 0.84f, 1f, 1f), new Vector3(0.10f, -0.10f, 0.06f), w => P(w, Zone.Cristal)); eclat.SetShaderParameter("force", 2.6f); eclat.SetShaderParameter("scintille", 1f);
            Air(1500, 0.011f, new Color(0.62f, 0.68f, 0.80f, 0.30f), new Vector3(2.2f, -13f, 1.2f), w => P(w, Zone.Foudre)).SetShaderParameter("etire", 0.62f);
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
