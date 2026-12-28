using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Chimere.World;
using Godot;

namespace Chimere.Dev;

/// <summary>
/// Galerie des lieux à découvrir : un lieu sur un sol bosselé et légèrement courbe, le climat d'un de ses biomes, des bêtes de 1,5 m pour l'échelle.
/// « --shot=dossier » enregistre les vues ; « --genre=Nid,Puits », « --graine=3 » (ou 1,2,3), « --vues=loin,pres,coeur,dessus », « --zone=Desert », « --azimut=90 » (tourne le lieu, en degrés).
/// « --bilan=20 » : triangles, temps, déterminisme et accès au cœur sur 20 graines, sans image.
/// </summary>
public partial class GalerieMysteres : Node3D
{
    string _dossier; int[] _graines = { 1 }; string[] _vues = { "loin", "pres", "coeur" }; int _bilan; Zone? _zone; float _tourne;
    GenreMystere[] _genres = Enum.GetValues<GenreMystere>();
    Node3D _lieu; Camera3D _cam; Godot.Environment _env; DirectionalLight3D _soleil; ShaderMaterial _ciel; int _version;
    Material _solide, _feuilles, _lueur;
    const float RayonPlanete = 320;

    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            string V(string cle) => a.StartsWith(cle) ? a[cle.Length..] : null;
            _dossier = V("--shot=") ?? _dossier;
            if (V("--genre=") is string g) _genres = Array.ConvertAll(g.Split(','), Enum.Parse<GenreMystere>);
            if (V("--graine=") is string s) _graines = Array.ConvertAll(s.Split(','), int.Parse);
            if (V("--vues=") is string v) _vues = v.Split(',');
            if (V("--bilan=") is string b) _bilan = int.Parse(b);
            if (V("--azimut=") is string az) _tourne = Mathf.DegToRad(float.Parse(az, System.Globalization.CultureInfo.InvariantCulture));
            if (V("--zone=") is string z) _zone = Enum.Parse<Zone>(z);
        }
        if (_bilan > 0) { await Bilan(); GetTree().Quit(); return; }
        Decor();
        if (_dossier == null) { Pose(_genres[0], _graines[0]); _orbite = true; return; }
        DirAccess.MakeDirRecursiveAbsolute(_dossier);
        foreach (var g in _genres) foreach (int s in _graines)
        {
            var m = Pose(g, s);
            foreach (var vue in _vues) { Cadre(vue, m); await Images(4); GetViewport().GetTexture().GetImage().SavePng($"{_dossier}/{g}-{s}-{vue}.png"); GD.Print($"[capture] {g}-{s}-{vue}"); }
        }
        GetTree().Quit();
    }

    async Task Images(int n) { for (int i = 0; i < n; i++) { RenderingServer.RenderLoopEnabled = i >= n - 2; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } }

    // ---------- Décor ----------

    void Decor()
    {
        _ciel = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ciel.gdshader") };
        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _ciel, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 0.35f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 2.2f, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogAerialPerspective = 0.35f, FogSkyAffect = 0f, FogSunScatter = 0.03f,
            SsaoEnabled = true, SsaoRadius = 1.4f, SsaoIntensity = 2.2f, GlowEnabled = true, GlowIntensity = 0.35f, GlowBloom = 0.02f, GlowHdrThreshold = 0.85f, AdjustmentEnabled = true, AdjustmentContrast = 1.06f,
        };
        AddChild(new WorldEnvironment { Environment = _env });
        _soleil = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMaxDistance = 140, ShadowNormalBias = 2.2f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
        AddChild(_soleil); _soleil.LookAtFromPosition(new Vector3(0.6225f, 0.36f, -0.7762f) * 100, Vector3.Zero);
        var appoint = new DirectionalLight3D { LightColor = new Color(0.72f, 0.77f, 0.85f), LightEnergy = 0.24f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
        AddChild(appoint); appoint.LookAtFromPosition(new Vector3(-75, 75, 45), Vector3.Zero);
        AddChild(_cam = new Camera3D { Fov = 60, Far = 900, Current = true });
        Material M(string n) => new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{n}.gdshader") };
        _solide = M("solide"); _feuilles = M("feuillage"); _lueur = M("lueur"); ((ShaderMaterial)_solide).SetShaderParameter("humidite", 0f);
    }

    static float Sol(float x, float z) => -(x * x + z * z) / (2 * RayonPlanete) + 0.35f * Bruit.Fbm(x * 0.09f, z * 0.09f, 2, 5) * Mathf.Clamp((new Vector2(x, z).Length() - 2) / 8f, 0, 1);

    static Facettes Terrain(Biome b)
    {
        var f = new Facettes(); var rng = new Random(3); const int n = 90; float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
        var g = new Vector3[n + 1, n + 1];
        for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) { float u = i * 2f / n - 1, v = j * 2f / n - 1, x = u * 45 + u * u * u * 150 + R(-0.6f, 0.6f), z = v * 45 + v * v * v * 150 + R(-0.6f, 0.6f); g[i, j] = new Vector3(x, Sol(x, z), z); }
        Color C(Vector3 a, Vector3 c, Vector3 d) { var p = (a + c + d) / 3; var k = b.Sol1.Lerp(b.Sol2, Bruit.Lisse(-0.3f, 0.3f, Bruit.Fbm(p.X * 0.04f, p.Z * 0.04f, 2, 9))).Lerp(b.Tache, 0.7f * Bruit.Lisse(0.15f, 0.4f, Bruit.Fbm(p.X * 0.07f, p.Z * 0.07f, 2, 21))); return Facettes.Nuance(k, R(0.93f, 1.06f)); }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            Vector3 a = g[i, j], c = g[i + 1, j], d = g[i, j + 1], e = g[i + 1, j + 1], bas = Vector3.Down * 900;
            f.TriDehors(a, c, d, bas, C(a, c, d)); f.TriDehors(c, e, d, bas, C(c, e, d));
        }
        return f;
    }

    /// <summary>Bête de 1,5 m au garrot, réduite à sa silhouette.</summary>
    static Facettes Bete()
    {
        var f = new Facettes(); var r = new Random(1); var c = new Color(0.36f, 0.27f, 0.2f); Vector3 V(float x, float y, float z) => new(x, y, z);
        f.Tube(new[] { V(0, 1.05f, -0.95f), V(0, 1.12f, -0.6f), V(0, 1.1f, 0.3f), V(0, 1.15f, 0.7f), V(0, 1.55f, 1.05f), V(0, 1.62f, 1.2f), V(0, 1.5f, 1.75f), V(0, 1.46f, 1.8f) }, new[] { 0f, 0.34f, 0.38f, 0.33f, 0.17f, 0.17f, 0.10f, 0f }, 8, c, r, 0.05f);
        f.Tube(new[] { V(0, 1.1f, -0.85f), V(0, 0.8f, -1.3f), V(0, 0.5f, -1.8f) }, new[] { 0.14f, 0.08f, 0f }, 5, c, r);
        foreach (float x in new[] { -0.22f, 0.22f }) foreach (float z in new[] { -0.6f, 0.55f }) f.Tube(new[] { V(x, 1.0f, z), V(x, 0.5f, z + 0.06f), V(x, 0f, z) }, new[] { 0.15f, 0.09f, 0.08f }, 5, c, r, 0.05f);
        return f;
    }

    static Vector3 Lin(Color c) { c = c.SrgbToLinear(); return new Vector3(c.R, c.G, c.B); }

    ModeleMystere Pose(GenreMystere g, int graine)
    {
        _lieu?.QueueFree(); AddChild(_lieu = new Node3D()); 
        var zones = Mysteres.Biomes(g); var b = Chimere.World.Biomes.De(_zone ?? zones[graine % zones.Length]); var c = b.Climat;
        void S(string n, Variant v) => RenderingServer.GlobalShaderParameterSet(n, v);
        S("ciel_haut", Lin(c.CielHaut)); S("ciel_bas", Lin(c.CielBas)); S("brume_air", Lin(c.Brume)); S("nuage_clair", Lin(c.NuageClair)); S("nuage_sombre", Lin(c.NuageSombre)); S("astre", Lin(c.Astre)); S("couvert", c.Couvert);
        _ciel.SetShaderParameter("energie", 1f + 1e-5f * (++_version % 2));
        _soleil.LightColor = c.Soleil; _soleil.LightEnergy = c.ForceSoleil; _env.AmbientLightColor = c.Ambiante; _env.AmbientLightEnergy = c.ForceAmbiante; _env.FogLightColor = c.Brume; _env.FogDensity = c.Densite; _env.AdjustmentSaturation = c.Saturation; _env.TonemapExposure = c.Exposition;
        void Mesh(Facettes f, Material mat, Transform3D t) { if (f.V.Count > 0) _lieu.AddChild(new MeshInstance3D { Mesh = f.Maillage(mat), Transform = t }); }
        var m = Mysteres.Construit(g, graine, b.Zone);
        Mesh(m.Solide, _solide, Transform3D.Identity); Mesh(m.Feuilles, _feuilles, Transform3D.Identity); Mesh(m.Lueur, _lueur, Transform3D.Identity); Mesh(Terrain(b), _solide, Transform3D.Identity);
        var be = Bete(); var az = AzimutVue(m); _lieu.Rotation = new Vector3(0, az - AzMonde, 0);
        Mesh(be, _solide, new Transform3D(new Basis(Vector3.Up, 0.6f), m.Coeur));
        var p = new Vector3(Mathf.Cos(az + 0.25f), 0, Mathf.Sin(az + 0.25f)) * (m.Emprise + 5); p.Y = Sol(p.X, p.Z); Mesh(be, _solide, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-p.X, -p.Z)), p));
        var rng = new Random(graine); GD.Print($"[lieu] {g} graine {graine} : {Tris(m)} triangles, hauteur {m.Hauteur:0.0}, emprise {m.Emprise:0.0} — {Mysteres.Nom(g, rng)} — {Mysteres.Recit(g, rng)}");
        return m;
    }

    static int Tris(ModeleMystere m) => m.Solide.Triangles + m.Feuilles.Triangles + m.Lueur.Triangles;

    /// <summary>De face quand le cœur est d'un côté, sinon de trois quarts, soleil dans le dos ou de côté.</summary>
    const float AzMonde = 0.15f;   // la caméra reste là ; c'est le lieu qui tourne, pour garder le soleil de côté
    float AzimutVue(ModeleMystere m) => _tourne + (new Vector2(m.Coeur.X, m.Coeur.Z).Length() > 1.5f ? Mathf.Atan2(m.Coeur.Z, m.Coeur.X) + 0.45f : 1.25f);

    void Cadre(string vue, ModeleMystere m)
    {
        float az = AzimutVue(m); Vector3 D(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
        void Vise(Vector3 o, Vector3 but, float fov) { o.Y += Sol(o.X, o.Z); o = _lieu.Basis * o; but = _lieu.Basis * but; _cam.Fov = fov; _cam.LookAtFromPosition(o, but, Vector3.Up); }
        float d = Mathf.Max(m.Hauteur * 1.45f, m.Emprise * 1.55f) + 6;
        switch (vue)
        {
            case "horizon": Vise(D(az) * 130 + Vector3.Up * 3.2f, Vector3.Up * m.Hauteur * 0.45f, 50); break;
            case "loin": Vise(D(az) * d + Vector3.Up * 3.2f, Vector3.Up * m.Hauteur * 0.44f, 58); break;
            case "derriere": Vise(D(az + 2.6f) * d + Vector3.Up * 3.2f, Vector3.Up * m.Hauteur * 0.44f, 58); break;
            case "pres": Vise(D(az - 0.2f) * (m.Emprise * 0.55f + 4) + Vector3.Up * 2.6f, new Vector3(0, Mathf.Min(m.Hauteur * 0.25f, 5), 0), 72); break;
            case "coeur": Vise(m.Coeur + D(az - 0.35f) * 6.0f + Vector3.Up * 2.4f, m.Coeur + Vector3.Up * 2.4f, 70); break;
            case "axe": Vise(new Vector3(1.2f, 2.2f, 7), new Vector3(0, 4.5f, -6), 78); break;
            case "haut": Vise(D(az + 0.2f) * (m.Hauteur * 0.6f + 5) + Vector3.Up * m.Hauteur * 0.85f, Vector3.Up * m.Hauteur * 0.75f, 60); break;
            case "dessus": Vise(D(az) * d * 0.75f + Vector3.Up * d * 0.75f, Vector3.Up * m.Hauteur * 0.2f, 55); break;
        }
    }

    bool _orbite; float _t;
    public override void _Process(double dt)
    {
        if (!_orbite) return;
        _t += (float)dt * 0.25f; var o = new Vector3(Mathf.Cos(_t), 0, Mathf.Sin(_t)) * 42; o.Y = 6; _cam.LookAtFromPosition(o, Vector3.Up * 9, Vector3.Up);
    }

    // ---------- Bilan ----------

    async Task Bilan()
    {
        var sol = Terrain(Chimere.World.Biomes.Tous[0]); int defauts = 0;
        foreach (var g in _genres)
        {
            int min = int.MaxValue, max = 0, bloques = 0; float hmin = 999, hmax = 0, emax = 0, bas = -99; double ms = 0, pire = 0; string note = "";
            for (int s = 0; s < _bilan; s++)
            {
                var ch = Stopwatch.StartNew(); var m = await Task.Run(() => Mysteres.Construit(g, s)); double t = ch.Elapsed.TotalMilliseconds; ms += t; pire = Math.Max(pire, t);
                int n = Tris(m); min = Math.Min(min, n); max = Math.Max(max, n); hmin = Mathf.Min(hmin, m.Hauteur); hmax = Mathf.Max(hmax, m.Hauteur); emax = Mathf.Max(emax, m.Emprise);
                float y = 0; foreach (var p in m.Solide.V) y = Mathf.Min(y, p.Y); bas = Mathf.Max(bas, y);
                foreach (var f in new[] { m.Solide, m.Feuilles, m.Lueur }) foreach (var p in f.V) if (!p.IsFinite()) { note += $" NaN@{s}"; break; }
                if (s < 3) { var autre = System.Threading.Tasks.Task.Run(() => Mysteres.Construit(g, s + 100, Zone.Desert)); var m2 = System.Threading.Tasks.Task.Run(() => Mysteres.Construit(g, s)).Result; autre.Wait(); bool pareil = m2.Solide.V.Count == m.Solide.V.Count && m2.Lueur.V.Count == m.Lueur.V.Count; for (int i = 0; pareil && i < m.Solide.V.Count; i++) pareil = m.Solide.V[i] == m2.Solide.V[i] && m.Solide.C[i] == m2.Solide.C[i]; if (!pareil) note += $" non déterministe@{s}"; }
                if (!await Accessible(m, sol)) { bloques++; note += $" coeur bloqué@{s}"; }
            }
            defauts += bloques + (min < 1500 || max > 12000 ? 1 : 0);
            GD.Print($"[bilan] {g,-16} triangles {min}–{max}  hauteur {hmin:0}–{hmax:0} m  emprise max {emax:0} m  socle {bas:0.0} m  {ms / _bilan:0} ms (pire {pire:0}){note}");
        }
        GD.Print($"[bilan] défauts : {defauts}");
    }

    /// <summary>Une bête de rayon 0,75 m peut-elle marcher de l'extérieur jusqu'au cœur ? Parcours en largeur, pas de 0,5 m, pente de 45° au plus.</summary>
    async Task<bool> Accessible(ModeleMystere m, Facettes sol)
    {
        var corps = new StaticBody3D();
        foreach (var f in new[] { m.Solide, sol }) corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f.V.ToArray(), BackfaceCollision = true } });
        AddChild(corps); await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        var esp = GetWorld3D().DirectSpaceState; using var boule = new SphereShape3D { Radius = 0.75f };
        // Une seule requête réutilisée : des milliers d'objets oubliés faisaient planter la fermeture.
        using var rayon = new PhysicsRayQueryParameters3D(); using var volume = new PhysicsShapeQueryParameters3D { Shape = boule }; var vu = new HashSet<(int, int)>(); var file = new Queue<(int, int, float)>();
        float? Pied(float x, float z, float y) 
        {
            rayon.From = new Vector3(x, y + 1.3f, z); rayon.To = new Vector3(x, y - 1.5f, z);
            using var r = esp.IntersectRay(rayon); return r.Count > 0 ? ((Vector3)r["position"]).Y : null;
        }
        bool Libre(float x, float y, float z) 
        {
            foreach (float h in new[] { 1.45f, 2.2f }) { volume.Transform = new Transform3D(Basis.Identity, new Vector3(x, y + h, z)); if (esp.IntersectShape(volume, 1).Count > 0) return false; }
            return true;
        }
        const float pas = 0.5f; int R = Mathf.CeilToInt((m.Emprise + 3) / pas); bool ok = false;
        // Du cœur vers l'extérieur : même chemin, moins de cases.
        int cx = Mathf.RoundToInt(m.Coeur.X / pas), cz = Mathf.RoundToInt(m.Coeur.Z / pas);
        if (Pied(cx * pas, cz * pas, m.Coeur.Y) is float y0 && Libre(cx * pas, y0, cz * pas)) { file.Enqueue((cx, cz, y0)); vu.Add((cx, cz)); }
        while (file.Count > 0 && !ok)
        {
            var (i, j, y) = file.Dequeue(); if (i * i + j * j > R * R) { ok = true; break; }
            foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var k = (i + a, j + b); if (vu.Contains(k)) continue;
                if (Pied(k.Item1 * pas, k.Item2 * pas, y) is not float y2 || Mathf.Abs(y2 - y) > 0.55f || !Libre(k.Item1 * pas, y2, k.Item2 * pas)) continue;
                vu.Add(k); file.Enqueue((k.Item1, k.Item2, y2));
            }
        }
        corps.QueueFree(); await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        return ok;
    }
}
