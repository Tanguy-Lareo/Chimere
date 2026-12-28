using System.Collections.Generic;
using Godot;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// Décor 3D du builder : un socle de pierre dans la brume, lumière froide rasante, et la caméra orbitale.
/// </summary>
public partial class BuilderStage : Node3D
{
    public Camera3D Camera { get; private set; }

    static readonly Color Brume = new(0.205f, 0.22f, 0.245f);

    // Caméra orbitale
    float _yaw = Mathf.DegToRad(142f), _pitch = Mathf.DegToRad(13f);
    float _zoom = 1f;                       // facteur utilisateur sur la distance de cadrage
    float _fitDist = 5f, _dist = 5f;
    Vector3 _target = new(0, 0.8f, 0), _targetGoal = new(0, 0.8f, 0);
    float _yawGoal, _pitchGoal, _zoomGoal = 1f;
    /// <summary>Zone de l'écran laissée libre par l'interface (pixels du viewport 2D).</summary>
    public Rect2 FreeArea = new(340, 0, 920, 790);

    Node3D _socle, _sol;
    /// <summary>Atelier de peinture : la vue peut passer sous la bête. Le socle s'efface alors, pour laisser voir le ventre.</summary>
    public bool Dessous { get => _dessous; set { _dessous = value; if (!value) _pitchGoal = Mathf.Max(_pitchGoal, Mathf.DegToRad(-4f)); } }
    bool _dessous;
    float _socleScale = 1f, _socleGoal = 1f;
    Creature _creature;

    public override void _Ready()
    {
        _yawGoal = _yaw; _pitchGoal = _pitch;
        var env = new Environment
        {
            BackgroundMode = Environment.BGMode.Sky,
            Sky = new Sky
            {
                SkyMaterial = new ProceduralSkyMaterial
                {
                    SkyTopColor = new Color(0.10f, 0.11f, 0.13f), SkyHorizonColor = Brume, SkyCurve = 0.35f,
                    GroundBottomColor = Brume.Darkened(0.5f), GroundHorizonColor = Brume, SunAngleMax = 0f, SunCurve = 0.001f,
                    SkyEnergyMultiplier = 1f,
                },
            },
            AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.36f, 0.40f, 0.48f),
            AmbientLightEnergy = 0.5f,
            TonemapMode = Environment.ToneMapper.Filmic, TonemapExposure = 1.0f,
            FogEnabled = true, FogLightColor = Brume, FogDensity = 0.04f, FogSkyAffect = 0f,
            FogHeight = -0.2f, FogHeightDensity = 0.35f,
            AdjustmentEnabled = true, AdjustmentSaturation = 0.82f, AdjustmentContrast = 1.06f,
        };
        AddChild(new WorldEnvironment { Environment = env });

        // Lumière principale : froide, basse, de côté.
        var cle = new DirectionalLight3D
        {
            LightColor = new Color(0.80f, 0.86f, 0.97f), LightEnergy = 1.55f, ShadowEnabled = true,
            DirectionalShadowMaxDistance = 30f, ShadowBias = 0.04f, ShadowBlur = 1.5f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
        };
        AddChild(cle);
        cle.RotationDegrees = new Vector3(-30, 118, 0);
        // Contre-jour faible et chaud : l'écho des collines ocre des images de référence.
        var contre = new DirectionalLight3D { LightColor = new Color(0.85f, 0.62f, 0.42f), LightEnergy = 0.38f };
        AddChild(contre);
        contre.RotationDegrees = new Vector3(-12, -70, 0);

        BuildDecor();

        Camera = new Camera3D { Fov = 34f, Near = 0.1f, Far = 120f };
        AddChild(Camera);
        UpdateCamera(1f, true);
    }

    // ------------------------------------------------------------------ décor
    void BuildDecor()
    {
        var rng = new RandomNumberGenerator { Seed = 4242 };
        var pierre = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.255f, 0.27f), Roughness = 0.95f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var pierreSombre = new StandardMaterial3D { AlbedoColor = new Color(0.13f, 0.135f, 0.15f), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var sol = new StandardMaterial3D { AlbedoColor = new Color(0.075f, 0.076f, 0.082f), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var herbe = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.40f, 0.32f, 0.19f), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };

        // Sol : grand disque légèrement bosselé qui se perd dans la brume.
        var st = Tool();
        const int rings = 14, seg = 28;
        Vector3 G(int r, int s)
        {
            float rad = r == 0 ? 0f : 1.2f * Mathf.Pow(1.38f, r);
            float a = s * Mathf.Tau / seg + r * 0.11f;
            float h = r < 3 ? 0f : 0.22f * Mathf.Sin(r * 1.7f + s * 0.9f) * Mathf.Min(1f, (r - 2) * 0.3f);
            return new Vector3(Mathf.Cos(a) * rad, -0.85f + h, Mathf.Sin(a) * rad);
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < seg; s++)
            {
                Tri(st, G(r, s), G(r + 1, s + 1), G(r + 1, s));
                if (r > 0) Tri(st, G(r, s), G(r, s + 1), G(r + 1, s + 1));
            }
        _sol = AddMesh(st, sol, this);

        // Socle : deux dalles de pierre taillée, bords irréguliers. Rayon unité, mis à l'échelle selon la créature.
        _socle = new Node3D { Name = "Socle" };
        AddChild(_socle);
        st = Tool();
        Dalle(st, rng, 1.0f, 1.04f, 0f, -0.22f, 11, 0.04f);
        AddMesh(st, pierre, _socle);
        st = Tool();
        Dalle(st, rng, 1.16f, 1.28f, -0.22f, -0.86f, 9, 0.07f);
        AddMesh(st, pierreSombre, _socle);

        // Éboulis autour du socle.
        st = Tool();
        for (int i = 0; i < 16; i++)
        {
            float a = rng.RandfRange(0, Mathf.Tau), d = rng.RandfRange(4.2f, 8.5f), s = rng.RandfRange(0.18f, 0.6f);
            Rocher(st, rng, new Vector3(Mathf.Cos(a) * d, -0.85f, Mathf.Sin(a) * d), new Vector3(s * 1.3f, s, s * 1.1f));
        }
        AddMesh(st, pierreSombre, this);

        // Monolithes dans la brume : silhouettes hautes et penchées.
        st = Tool();
        for (int i = 0; i < 11; i++)
        {
            float a = i * Mathf.Tau / 11f + rng.RandfRange(-0.2f, 0.2f), d = rng.RandfRange(17f, 34f);
            float h = rng.RandfRange(4f, 11f);
            Rocher(st, rng, new Vector3(Mathf.Cos(a) * d, -0.6f, Mathf.Sin(a) * d), new Vector3(h * 0.2f, h, h * 0.16f), 0.2f);
        }
        AddMesh(st, pierreSombre, this);

        // Herbes sèches : lames ocre, par touffes.
        st = Tool();
        for (int t = 0; t < 46; t++)
        {
            float a = rng.RandfRange(0, Mathf.Tau), d = rng.RandfRange(4.2f, 12f);
            var c = new Vector3(Mathf.Cos(a) * d, -0.85f, Mathf.Sin(a) * d);
            int n = rng.RandiRange(5, 11);
            for (int i = 0; i < n; i++)
            {
                var b = c + new Vector3(rng.RandfRange(-0.25f, 0.25f), 0, rng.RandfRange(-0.25f, 0.25f));
                float h = rng.RandfRange(0.35f, 0.95f), w = rng.RandfRange(0.02f, 0.045f), ya = rng.RandfRange(0, Mathf.Tau);
                var side = new Vector3(Mathf.Cos(ya), 0, Mathf.Sin(ya)) * w;
                var lean = new Vector3(rng.RandfRange(-0.3f, 0.3f), 0, rng.RandfRange(-0.3f, 0.3f)) * h;
                Tri(st, b - side, b + side, b + lean + Vector3.Up * h);
            }
        }
        AddMesh(st, herbe, this).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    static SurfaceTool Tool()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);   // facettes franches
        return st;
    }

    static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c) { st.AddVertex(a); st.AddVertex(b); st.AddVertex(c); }

    static MeshInstance3D AddMesh(SurfaceTool st, Material mat, Node parent)
    {
        st.GenerateNormals();
        var mi = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat };
        parent.AddChild(mi);
        return mi;
    }

    /// <summary>Dalle polygonale : dessus à yTop de rayon rTop, base à yBot de rayon rBot.</summary>
    static void Dalle(SurfaceTool st, RandomNumberGenerator rng, float rTop, float rBot, float yTop, float yBot, int n, float jitter)
    {
        var top = new Vector3[n]; var bot = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float a = (i + rng.RandfRange(-0.22f, 0.22f)) * Mathf.Tau / n;
            float k = 1f + rng.RandfRange(-jitter, jitter);
            top[i] = new Vector3(Mathf.Cos(a) * rTop * k, yTop, Mathf.Sin(a) * rTop * k);
            bot[i] = new Vector3(Mathf.Cos(a) * rBot * k, yBot, Mathf.Sin(a) * rBot * k);
        }
        var centre = new Vector3(0, yTop, 0);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Tri(st, centre, top[j], top[i]);
            Tri(st, top[i], top[j], bot[j]);
            Tri(st, top[i], bot[j], bot[i]);
        }
    }

    /// <summary>Bloc anguleux : prisme déformé, posé à « basePos ».</summary>
    static void Rocher(SurfaceTool st, RandomNumberGenerator rng, Vector3 basePos, Vector3 size, float lean = 0f)
    {
        int n = rng.RandiRange(5, 7);
        var bot = new Vector3[n]; var top = new Vector3[n];
        var off = new Vector3(rng.RandfRange(-lean, lean), 0, rng.RandfRange(-lean, lean)) * size.Y;
        float topK = rng.RandfRange(0.35f, 0.7f);
        for (int i = 0; i < n; i++)
        {
            float a = (i + rng.RandfRange(-0.3f, 0.3f)) * Mathf.Tau / n;
            float k = rng.RandfRange(0.75f, 1.15f);
            bot[i] = basePos + new Vector3(Mathf.Cos(a) * size.X * k, 0, Mathf.Sin(a) * size.Z * k);
            top[i] = basePos + off + new Vector3(Mathf.Cos(a) * size.X * k * topK, size.Y * rng.RandfRange(0.8f, 1.1f), Mathf.Sin(a) * size.Z * k * topK);
        }
        var apex = basePos + off + new Vector3(0, size.Y * 1.12f, 0);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Tri(st, bot[i], top[j], bot[j]);
            Tri(st, bot[i], top[i], top[j]);
            Tri(st, apex, top[j], top[i]);
        }
    }

    // ------------------------------------------------------------------ créature et cadrage
    /// <summary>Installe la créature sur le socle et recadre (sans toucher à l'angle ni au zoom choisis).</summary>
    /// <param name="hold">true pendant un geste : le cadrage ne bouge pas sous la souris.</param>
    public void SetCreature(Creature c, bool snap, bool hold = false)
    {
        _creature = c;
        AddChild(c);
        c.Walker.GroundProbe = _ => 0f;   // le dessus du socle
        if (hold) return;
        var box = Bounds(c);
        float r = 0.5f * new Vector3(box.Size.X, box.Size.Y, box.Size.Z).Length();
        r = Mathf.Max(r, 0.45f);
        _targetGoal = new Vector3(0, Mathf.Max(box.GetCenter().Y, 0.25f), box.GetCenter().Z);
        _fitRadius = r;
        float foot = Mathf.Max(Mathf.Max(Mathf.Abs(box.Position.Z), Mathf.Abs(box.End.Z)), box.Size.X * 0.5f);
        _socleGoal = Mathf.Clamp(foot * 0.85f + 0.2f, 0.8f, 3.0f);
        if (snap) { _target = _targetGoal; _socleScale = _socleGoal; UpdateCamera(1f, true); }
    }
    float _fitRadius = 1f;

    static Aabb Bounds(Creature c)
    {
        Aabb? box = null;
        foreach (var m in c.Meshes())
        {
            if (m.Mesh == null) continue;
            var b = Core.PartValidator.RelativeTransform(m, c) * m.GetAabb();
            box = box == null ? b : box.Value.Merge(b);
        }
        return box ?? new Aabb(new Vector3(-0.4f, 0, -0.4f), new Vector3(0.8f, 0.8f, 0.8f));
    }

    public void Orbit(Vector2 pixels)
    {
        _yawGoal -= pixels.X * 0.0075f;
        _pitchGoal = Mathf.Clamp(_pitchGoal + pixels.Y * 0.006f, Mathf.DegToRad(_dessous ? -55f : -4f), Mathf.DegToRad(_dessous ? 80f : 62f));
    }

    public void Zoom(int steps) => _zoomGoal = Mathf.Clamp(_zoomGoal * Mathf.Pow(0.9f, steps), 0.45f, 1.9f);

    public void SetView(float yawDeg, float pitchDeg, float zoom = 1f, bool snap = true)
    {
        _yawGoal = Mathf.DegToRad(yawDeg); _pitchGoal = Mathf.DegToRad(pitchDeg); _zoomGoal = zoom;
        if (snap) { _yaw = _yawGoal; _pitch = _pitchGoal; _zoom = _zoomGoal; _target = _targetGoal; UpdateCamera(1f, true); }
    }

    public override void _Process(double delta) => UpdateCamera((float)delta, false);

    void UpdateCamera(float dt, bool snap)
    {
        if (Camera == null) return;
        float k = snap ? 1f : 1f - Mathf.Exp(-10f * dt);
        _yaw = Mathf.Lerp(_yaw, _yawGoal, k);
        _pitch = Mathf.Lerp(_pitch, _pitchGoal, k);
        _zoom = Mathf.Lerp(_zoom, _zoomGoal, k);
        float k2 = snap ? 1f : 1f - Mathf.Exp(-5f * dt);
        _target = _target.Lerp(_targetGoal, k2);
        _socleScale = Mathf.Lerp(_socleScale, _socleGoal, k2);
        if (_socle != null) _socle.Scale = new Vector3(_socleScale, 1f, _socleScale);

        // Distance pour que la sphère englobante tienne dans la zone libre de l'écran.
        var vp = GetViewport()?.GetVisibleRect().Size ?? new Vector2(1600, 900);
        float tanV = Mathf.Tan(Mathf.DegToRad(Camera.Fov) * 0.5f);
        float tanH = tanV * vp.X / Mathf.Max(1f, vp.Y);
        float availV = Mathf.Atan(tanV * FreeArea.Size.Y / vp.Y);
        float availH = Mathf.Atan(tanH * FreeArea.Size.X / vp.X);
        _fitDist = _fitRadius * 0.84f / Mathf.Sin(Mathf.Min(availV, availH));
        _dist = Mathf.Lerp(_dist, _fitDist, k2);
        float d = _dist * _zoom;

        var dir = new Vector3(Mathf.Sin(_yaw) * Mathf.Cos(_pitch), Mathf.Sin(_pitch), Mathf.Cos(_yaw) * Mathf.Cos(_pitch));
        Camera.Position = _target + dir * d;
        Camera.LookAt(_target, Vector3.Up);
        if (_socle != null) _socle.Visible = _sol.Visible = Camera.Position.Y > 0.02f || !_dessous && _pitch > Mathf.DegToRad(-5f);
        // Décale la vue pour centrer la créature dans la zone libre plutôt que dans la fenêtre.
        var c = FreeArea.GetCenter();
        Camera.HOffset = -(c.X - vp.X * 0.5f) / (vp.X * 0.5f) * tanH * d;
        Camera.VOffset = (c.Y - vp.Y * 0.5f) / (vp.Y * 0.5f) * tanV * d;
    }
}
