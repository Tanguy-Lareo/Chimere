using System;
using Godot;

namespace Chimere.World;

/// <summary>
/// Ce que l'eau fait à la lumière quand la caméra est dessous : voile de profondeur, rais, neige marine, bulles, souffle de la
/// bête. Tout est éteint à l'air libre.
/// </summary>
public partial class SousMarin : Node3D
{
    readonly Ambiance _a; ShaderMaterial _voile, _neige, _luisante, _bulles; MeshInstance3D _ecran; Node3D _nuee; MultiMesh _souffle; MultiMeshInstance3D _nSouffle;
    float _fonds, _t; bool _dedans;

    public SousMarin(Ambiance a) { _a = a; Name = "SousMarin"; }

    static ShaderMaterial Mat(string nom, int rang) => new() { Shader = GD.Load<Shader>($"res://shaders/{nom}.gdshader"), RenderPriority = rang };
    static readonly Aabb Partout = new(-4000, -4000, -4000, 8000, 8000, 8000);

    MultiMeshInstance3D Nuee(ShaderMaterial m, int n)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One * 2f, Material = m }, InstanceCount = n };
        var r = new Random(n); for (int i = 0; i < n; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble())); }
        var q = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Partout }; _nuee.AddChild(q); return q;
    }

    public override void _Ready()
    {
        if (DisplayServer.GetName() == "headless") return;
        _voile = Mat("immersion", 7);
        _ecran = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One, Material = _voile }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Partout, Visible = false }; AddChild(_ecran);
        _nuee = new Node3D { Visible = false }; AddChild(_nuee);
        // Neige marine : débris clairs qui tombent sans fin ; au plus profond, quelques-uns luisent.
        _neige = Mat("air", 8); _neige.SetShaderParameter("boite", new Vector3(22, 14, 22)); _neige.SetShaderParameter("vent", new Vector3(0.10f, -0.09f, 0.05f)); _neige.SetShaderParameter("taille", 0.011f); _neige.SetShaderParameter("eau", true); Nuee(_neige, 900);
        _luisante = Mat("air", 8); _luisante.SetShaderParameter("boite", new Vector3(40, 22, 40)); _luisante.SetShaderParameter("vent", new Vector3(0.12f, 0.06f, 0.09f)); _luisante.SetShaderParameter("taille", 0.016f); _luisante.SetShaderParameter("eau", true);
        _luisante.SetShaderParameter("teinte", new Color(0.30f, 0.92f, 0.98f, 0.9f)); _luisante.SetShaderParameter("scintille", 1f); _luisante.SetShaderParameter("force", 2.2f); Nuee(_luisante, 260);
        _bulles = Mat("bulles", 8); Nuee(_bulles, 90);
        var libre = Mat("bulles", 8); libre.SetShaderParameter("libres", true); libre.SetShaderParameter("taille", 0.055f); _nSouffle = Nuee(libre, Souffles); _souffle = _nSouffle.Multimesh; _libre = libre;
        for (int i = 0; i < Souffles; i++) _souffle.SetInstanceCustomData(i, new Color(0, 0, 0, 0));
        _nuee.RemoveChild(_nSouffle);
    }

    // ---------- Souffle ----------

    const int Souffles = 36; ShaderMaterial _libre; readonly (Vector3 p, float t, float age)[] _b = new (Vector3, float, float)[Souffles]; int _rang; float _tSouffle; readonly Random _r = new(3);
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    /// <summary>Un poumon qui se vide : quelques bulles quittent la gueule à chaque expiration, plus serrées quand l'air manque.</summary>
    public void Expire(Terrain sol, Vector3 gueule, bool poumons, float reste, float dt)
    {
        if (_souffle == null) return;
        if (_nSouffle.GetParent() == null) sol.AddChild(_nSouffle);   // accrochées au monde : elles restent derrière la bête
        _tSouffle -= dt; float phase = _tSouffle;
        if (poumons && phase < 0.5f && R(0, 1) < dt * 16f) { _b[_rang] = (sol.ToLocal(gueule), R(0.35f, 1f), 0.001f); _rang = (_rang + 1) % Souffles; }
        if (_tSouffle <= 0) _tSouffle = Mathf.Lerp(1.1f, 3.4f, reste);
        var haut = sol.GlobalBasis.Inverse() * Vector3.Up; bool une = false;
        for (int i = 0; i < Souffles; i++)
        {
            var (p, t, age) = _b[i]; if (age <= 0) continue; age += dt; une = true;
            p += haut * (0.7f + 0.8f * t) * dt; p += sol.GlobalBasis.Inverse() * new Vector3(Mathf.Sin(age * 6f + i), 0, Mathf.Cos(age * 5f + i * 2)) * 0.12f * dt;
            if (age > 9f) { age = 0; t = 0; }
            _b[i] = (p, t, age); _souffle.SetInstanceTransform(i, new Transform3D(Basis.Identity, p)); _souffle.SetInstanceCustomData(i, new Color(0, 0, 0, age > 0 ? t * Mathf.Min(1, age * 6f) : 0));
        }
        _nSouffle.Visible = une && _dedans;
    }

    // ---------- Lumière ----------

    /// <summary>Appelé à chaque image. Rend vrai tant que la caméra est sous la surface.</summary>
    public bool Suit(Terrain sol, CameraSuivi cam, in Climat climat, float dt)
    {
        bool dedans = cam.SousEau; var e = _a.Env;
        if (!dedans)
        {
            if (!_dedans) return false;
            _dedans = false; e.FogEnabled = true; if (_ecran != null) { _ecran.Visible = _nuee.Visible = false; _nSouffle.Visible = false; } RenderingServer.GlobalShaderParameterSet("dans_eau", Vector4.Zero); return false;
        }
        var p = cam.GlobalPosition; float fond = Mathf.Max(0, sol.Eau(p.X, p.Z) - p.Y); var t = sol.TeinteEau(p.X, p.Z); float trouble = Mathf.Clamp(t.A * 3f, 0.05f, 3f);
        // Au premier regard, la profondeur est la bonne ; ensuite l'œil met un instant à s'y faire.
        _fonds = _dedans ? Mathf.Lerp(_fonds, fond, 1 - Mathf.Exp(-2.5f * dt)) : fond; _dedans = true;
        float nuit = 0.038f, jour = Mathf.Exp(-_fonds * nuit), k = Mathf.Clamp(0.020f + 0.052f * trouble + 0.00022f * _fonds, 0.022f, 0.30f), soleil = Mathf.Clamp(climat.ForceSoleil / 2.1f, 0.25f, 1.2f) * (1 - 0.35f * climat.Couvert);
        var c = new Color(t.R, t.G, t.B).Lerp(new Color(0.09f, 0.29f, 0.31f), 0.65f).Lerp(new Color(0.055f, 0.16f, 0.24f), Mathf.Clamp(_fonds / 45f, 0, 0.8f)); var l = c.SrgbToLinear(); var teinte = new Vector3(l.R, l.G, l.B) * (0.75f + 0.75f * soleil);
        e.FogEnabled = false;
        e.AmbientLightColor = c.Lerp(new Color(0.55f, 0.78f, 0.80f), 0.55f); e.AmbientLightEnergy = climat.ForceAmbiante * (0.36f + 0.80f * jour);
        _a.Soleil.LightColor = climat.Soleil.Lerp(new Color(0.45f, 0.82f, 0.80f), 0.55f + 0.4f * (1 - jour)); _a.Soleil.LightEnergy = climat.ForceSoleil * (0.02f + 1.0f * jour);
        if (_ecran == null) return true;
        _ecran.Visible = _nuee.Visible = true;
        _voile.SetShaderParameter("teinte", teinte); _voile.SetShaderParameter("trouble", k); _voile.SetShaderParameter("nuit", nuit); _voile.SetShaderParameter("rais", soleil * Mathf.Clamp(1.2f - 0.5f * trouble, 0, 1));
        RenderingServer.GlobalShaderParameterSet("dans_eau", new Vector4(teinte.X * jour, teinte.Y * jour, teinte.Z * jour, k));
        float clair = 0.10f + 0.75f * jour; _neige.SetShaderParameter("teinte", new Color(0.62f * clair, 0.78f * clair, 0.76f * clair, 0.55f)); _luisante.SetShaderParameter("part", Bruit.Lisse(20f, 48f, _fonds));
        var bu = new Vector3(0.30f, 0.62f, 0.62f) * (0.12f + 0.9f * jour); _bulles.SetShaderParameter("teinte", bu); _libre.SetShaderParameter("teinte", bu);
        return true;
    }
}
