using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// La forêt de cristal écoute. Le vacarme de la bête (course, cris, coups) la fait chanter ; quand le chant est plein, le grand cristal le
/// plus proche blanchit et rompt. Et quelque chose s'y tient, qu'on ne voit qu'au travers du verre : le bruit l'attire, le silence l'éloigne.
/// </summary>
public partial class Dangers
{
    public const float RayonEclat = 6.5f, PreavisEclat = 1.7f;
    /// <summary>Part de lumière de l'éclair en cours, de 0 à 1.</summary>
    public float Flash => _eclat;
    /// <summary>De 0 (silence) à 1 (un cristal va rompre).</summary>
    public float Chant { get; private set; }
    /// <summary>Distance de celui du verre (m), et sa présence de 0 à 1.</summary>
    public float HoteA { get; private set; } = 99f; public float Hote { get; private set; }
    /// <summary>Cristaux rompus depuis l'arrivée ; vrai pendant le préavis.</summary>
    public int Rompus { get; private set; } public bool VaRompre => _charge > 0;
    /// <summary>Le pied du cristal menacé (direction).</summary>
    public Vector3 Menace { get; private set; }

    float _charge, _repit, _mort, _tHote = 2f, _tChant; Vector3 _pied, _hote; bool _verre, _part; MeshInstance3D _cercleV; ShaderMaterial _marqueV; GpuParticles3D _eclats;
    readonly List<(Vector3 p, Color c, float portee)> _verres = new();

    static void Verre(string nom, Variant v) => RenderingServer.GlobalShaderParameterSet(nom, v);
    void Eteint() { Verre("verre_hote", Vector4.Zero); Verre("verre_casse", Vector4.Zero); Verre("verre_chant", 0f); }
    public override void _ExitTree() => Eteint();

    /// <summary>À chaque image, après la foudre, qui a relevé les poids des biomes.</summary>
    void SuitCristal(float dt, Vector3 p)
    {
        float ici = Bruit.Lisse(0.35f, 0.8f, _w[(int)Zone.Cristal]); var j = _m.Joueur; if (ici <= 0 && !_verre && _charge <= 0) return;
        bool vif = _m.Survie?.Mort != true && _g.Dedans(j.GlobalPosition + Vector3.Up) < 0.3f; float bruit = vif && (j.EnSprint || j.Vacarme > 0.42f) ? j.Tapage : 0;   // marcher ne réveille rien
        Chant = Mathf.Clamp(bruit > 0.42f ? Chant + (bruit - 0.30f) * 0.20f * ici * dt : Chant - 0.085f * dt, 0, 1); _repit -= dt;
        Rompt(dt, p, ici); Rode(dt, p, ici, vif);
        if ((_tChant -= dt) < 0 && Chant > 0.22f) { _tChant = Mathf.Lerp(1.9f, 0.45f, Chant); var o = _g.VersScene(p) + new Vector3(R(-1, 1), 0.3f, R(-1, 1)) * 9f; Son.Sons.Moi?.Joue("loin/cristal", o, Mathf.Lerp(-14f, 1f, Chant), Mathf.Lerp(0.62f, 1.35f, Chant), 12f); }
        _verre = ici > 0 || Hote > 0 || Chant > 0;
        if (!_verre) { Eteint(); return; }
        Verre("verre_chant", Chant); var h = _g.VersScene(_hote); Verre("verre_hote", new Vector4(h.X, h.Y, h.Z, Hote));
        var c = _g.VersScene(_pied); _mort = Mathf.Max(0, _mort - dt / 40f); Verre("verre_casse", new Vector4(c.X, c.Y, c.Z, _charge > 0 ? 1f - _charge / PreavisEclat : -_mort));
    }

    // ---------- Le verre qui rompt ----------

    void Rompt(float dt, Vector3 p, float ici)
    {
        if (_charge > 0)
        {
            _charge -= dt; _marqueV.SetShaderParameter("avancee", Mathf.Clamp(1f - _charge / PreavisEclat, 0, 1)); if (_charge > 0) return;
            Rompus++; _mort = 1f; _repit = 5f; Chant = 0.35f; float d = p.Normalized().DistanceTo(Menace) * _g.P.Rayon; var o = _g.VersScene(_pied);
            Son.Sons.Moi?.Joue("loin/glace", o + Vector3.Up * 2f, 7f, 0.8f, 26f, 4); Son.Sons.Moi?.Joue("loin/cristal", o + Vector3.Up * 3f, 6f, 0.55f, 26f, 3);
            _eclats.Position = _pied + Menace * 2.6f; _eclats.Restart(); _eclats.Emitting = true; _m.Cam.Secoue(Mathf.Lerp(1.1f, 0.2f, Bruit.Lisse(4f, 22f, d)));
            if (d < RayonEclat && p.Length() - _pied.Length() < 9f)
            {
                Atteint(Mathf.Lerp(38f, 24f, d / RayonEclat), 0.8f, new Color(0.62f, 0.86f, 1f), "Le cristal a rompu : tu fais trop de bruit", "Criblée d’éclats de cristal.");
                var v = _m.Joueur.GlobalPosition - o; v.Y = 0; _m.Joueur.Velocity += (v.LengthSquared() > 0.01f ? v.Normalized() : Vector3.Back) * 5f + Vector3.Up * 3f;
            }
            _cercleV.QueueFree(); _cercleV = null; return;
        }
        if (Chant < 0.97f || _repit > 0 || ici < 0.5f || _m.Joueur.EnVol) return;
        // Il rompt du côté où l'autre se tient, jamais sans grand cristal à portée.
        _verres.Clear(); _g.Foyers(p, 19f, _verres); var hote = (_hote - p).Normalized(); Vector3? but = null; float note = -9f;
        foreach (var (c, col, _) in _verres) { if (col.R > col.B) continue; float l = c.DistanceTo(p), n = (c - p).Normalized().Dot(hote) * 0.6f * Hote - l / 8f; if (n > note) { note = n; but = c; } }
        if (but is not { } b) return;
        Menace = b.Normalized(); _pied = _g.P.Sol(Menace); _charge = PreavisEclat;
        (_cercleV, _marqueV) = _g.Cercle(_pied, Menace, RayonEclat, 1f, new Color(0.62f, 0.90f, 1f)); _cercleV.Position = _pied; _g.AddChild(_cercleV); _eclats ??= Eclats();
        Son.Sons.Moi?.Joue("loin/cristal", _g.VersScene(b), 6f, 1.7f, 22f, 3);
    }

    GpuParticles3D Eclats()
    {
        var f = new Facettes(); var r = new Random(5); var a = new Vector3(0, 0.24f, 0); var b = new Vector3(0, -0.10f, 0); for (int i = 0; i < 3; i++) { Vector3 P(int k) => new(Mathf.Cos(k * Mathf.Tau / 3) * 0.055f, 0, Mathf.Sin(k * Mathf.Tau / 3) * 0.055f); var c = new Color(0.62f, 0.84f, 0.95f, 0.45f) * (0.75f + 0.25f * (float)r.NextDouble()); f.TriDehors(P(i), P(i + 1), a, Vector3.Zero, c); f.TriDehors(P(i), P(i + 1), b, Vector3.Zero, c); }
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lueur.gdshader") }; m.SetShaderParameter("force", 1.3f);
        var q = new ParticleProcessMaterial { Direction = Vector3.Up, Spread = 85f, InitialVelocityMin = 5f, InitialVelocityMax = 17f, Gravity = new Vector3(0, -15f, 0), ScaleMin = 0.6f, ScaleMax = 3.2f, AngularVelocityMin = -540, AngularVelocityMax = 540, AngleMin = 0, AngleMax = 360, EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 1.6f, ParticleFlagRotateY = true };
        var n = new GpuParticles3D { Amount = 130, OneShot = true, Explosiveness = 0.97f, Lifetime = 1.5f, Emitting = false, LocalCoords = false, ProcessMaterial = q, DrawPass1 = f.Maillage(m), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-26, -14, -26), new Vector3(52, 44, 52)) }; _g.AddChild(n); return n;
    }

    // ---------- Celui du verre ----------

    /// <summary>
    /// Il ne marche pas : il s'éteint derrière une pierre et reparaît derrière une autre. Le chant décide de la distance, de trente-cinq mètres
    /// au calme à sept quand la forêt va rompre ; il choisit une pierre que la bête a sous les yeux.
    /// </summary>
    void Rode(float dt, Vector3 p, float ici, bool vif)
    {
        float but = Mathf.Lerp(34f, 7f, Mathf.Pow(Chant, 1.25f)); HoteA = _hote == Vector3.Zero ? 99f : _hote.DistanceTo(p); _tHote -= dt;
        if (_part) { Hote = Mathf.MoveToward(Hote, 0, dt / 0.35f); if (Hote > 0) return; _part = false; _tHote = Mathf.Lerp(3.5f, 0.2f, Mathf.Min(1, Chant * 1.6f)) * R(0.7f, 1.3f); _hote = Vector3.Zero; return; }
        if (_hote != Vector3.Zero)
        {
            Hote = Mathf.MoveToward(Hote, ici, dt / Mathf.Lerp(0.9f, 0.35f, Chant));
            // Trop près de lui, trop loin du compte, ou lassé : il change de pierre.
            if (!vif || ici <= 0 || HoteA < 4.5f || HoteA > 60f || _tHote < 0 || Mathf.Abs(HoteA - but) > 9f && Hote > 0.95f) _part = true; return;
        }
        if (_tHote > 0 || ici < 0.5f || !vif) return; _tHote = 0.25f;
        _verres.Clear(); _g.Foyers(p, 50f, _verres); var av = _m.Cam.Plan().avant; var o = _g.VersScene(p); Vector3? mieux = null; float note = -9f;
        foreach (var (c, col, _) in _verres)
        {
            if (col.R > col.B) continue; var v = _g.VersScene(c) - o; v.Y = 0; float l = v.Length(); if (l < 5f) continue; v /= l;
            float n = v.Dot(av) * 1.6f - Mathf.Abs(l + 2.5f - but) / 5f + R(0, 0.35f); if (v.Dot(av) < 0.35f || n <= note) continue; note = n; mieux = _g.P.Sol(_g.Ici(o + v * (l + 2.6f)));
        }
        if (mieux is not { } q) return; _hote = q; HoteA = q.DistanceTo(p); _tHote = Mathf.Lerp(11f, 2.4f, Chant) * R(0.7f, 1.3f);
        if (Chant > 0.3f) Son.Sons.Moi?.Joue("loin/grince", _g.VersScene(q) + Vector3.Up * 3f, -4f, 0.55f, 18f, 2);
    }

    /// <summary>Essais et captures : le chant à ce point, l'autre derrière la pierre voulue.</summary>
    public void Force(float chant, Vector3? hote = null) { Chant = chant; if (hote is { } h) { _hote = _g.P.Sol(h); Hote = 1f; _tHote = 60f; _part = false; } }
}
