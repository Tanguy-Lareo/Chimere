using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Ce qui vit au fond des montagnes creuses et n'est pas une bête ordinaire : les lueurs qui craignent la course, des yeux au
/// loin, et la masse prise dans la paroi, qui respire. Le bruit l'éveille ; s'arrêter et se taire la rendort.
/// </summary>
public partial class Profondeurs : Node3D
{
    Monde _m; Globe _g; Joueur _j; readonly Random _r = new(91); float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    // Lueurs : peur (course), calme (immobile), et le sillage noir, qui se rallume derrière la bête.
    float _onde, _peur, _calme, _arret; Vector3 _sillage;
    // La chose.
    public enum Phase { Dort, Retient, Regarde, Suit }
    public Phase Ou { get; private set; } public float Eveil { get; private set; } public float Silence { get; private set; }
    /// <summary>Où elle est (repère de la planète) quand elle suit, et le rayon qu'elle éteint autour d'elle.</summary>
    public Vector3 Visage { get; private set; }
    public Vector3 Elle { get; private set; } public float Nuit { get; private set; }
    float _tNuit, _tPhase, _repos, _paix, _tSouffle, _souffle, _oeil, _tPas; Massif _chez; MeshInstance3D _masse; ShaderMaterial _mat; Vector3 _siege; readonly MeshInstance3D[] _yeux = new MeshInstance3D[2];
    class Paire { public MeshInstance3D N; public Vector3 P; public float T, TCil, Vu; }
    readonly List<Paire> _paires = new();
    /// <summary>Paires d'yeux ouvertes, en ce moment.</summary>
    public int Yeux => _paires.Count(p => p.N.Visible);
    /// <summary>Essais : où se trouve la masse, dans la scène ; nul si aucun massif n'est chargé.</summary>
    public Vector3? Siege => _chez == null ? null : _g.VersScene(_siege);

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; _j = m.Joueur; for (int i = 0; i < 3; i++) { var n = Regard(0.055f, new Color(0.62f, 0.60f, 0.34f)); n.Visible = false; AddChild(n); _paires.Add(new Paire { N = n, T = R(3, 9) }); }
        _yeux[0] = Regard(0.16f, new Color(0.42f, 0.055f, 0.03f)); _yeux[0].Visible = false; AddChild(_yeux[0]);
    }

    /// <summary>Deux fentes qui luisent, et rien autour.</summary>
    static MeshInstance3D Regard(float t, Color c)
    {
        var f = new Facettes(); for (int s = -1; s <= 1; s += 2) { var o = new Vector3(s * t * 2.3f, 0, 0); var a = o + new Vector3(-s * t * 1.25f, -t * 0.25f, 0); var b = o + new Vector3(s * t * 1.2f, t * 0.35f, 0); var h = o + new Vector3(0, t * 0.55f, 0); var d = o + new Vector3(0, -t * 0.42f, 0); f.Tri(a, h, b, c); f.Tri(a, b, h, c); f.Tri(a, b, d, c); f.Tri(a, d, b, c); }
        return new MeshInstance3D { Mesh = f.Maillage(new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, AlbedoColor = new Color(1.5f, 1.5f, 1.5f), DisableFog = true }), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true };
    }

    static void Global(string nom, Vector3 p, float w) => RenderingServer.GlobalShaderParameterSet(nom, new Vector4(p.X, p.Y, p.Z, w));
    public override void _ExitTree() { foreach (var n in new[] { "creux_bete", "creux_sillage", "creux_nuit" }) Global(n, Vector3.Zero, 0); }

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("profondeurs");
        if (_g == null) return; float dt = (float)delta; _j.Vacarme = Mathf.Max(0, _j.Vacarme - dt / 1.3f); var ici = _g.VersPlanete(_j.GlobalPosition + Vector3.Up * 0.5f); bool dessous = _g.P.Massifs.Count > 0 && _g.Dedans(_j.GlobalPosition + Vector3.Up * 0.5f) > 0.3f;
        // La course éteint ; l'immobilité fait battre.
        float b = _j.Tapage; _peur = Mathf.MoveToward(_peur, dessous ? Bruit.Lisse(0.30f, 0.75f, b) : 0, dt * (b > 0.3f ? 2.6f : 0.45f)); _arret = _j.VitesseSol < 0.15f ? _arret + dt : 0; _calme = Mathf.MoveToward(_calme, dessous && _arret > 2.5f ? 1 : 0, dt * 0.5f);
        _sillage = _sillage == Vector3.Zero || _sillage.DistanceTo(ici) > 40f ? ici : _sillage.Lerp(ici, 1f - Mathf.Exp(-0.45f * dt)); if (_sillage.DistanceTo(ici) > 13f) _sillage = ici + (_sillage - ici).Normalized() * 13f;
        Global("creux_bete", ici, _peur); Global("creux_sillage", _sillage, _calme); _onde = Mathf.MoveToward(_onde, dessous && _j.Nage ? 0.25f + 0.75f * b : 0, dt * 0.8f); if (_onde > 0) { _g.Onde = ici; } _g.OndeF = _onde; _g.Peur = _peur; _g.NuitP = Elle; _g.NuitR = Nuit;
        Guette(dt, dessous, b); Veille(dt, dessous, b, ici); Global("creux_nuit", Elle, Nuit);
    }

    // ---------- Des yeux, au loin ----------

    void Guette(float dt, bool dessous, float bruit)
    {
        foreach (var p in _paires)
        {
            p.T -= dt; if (!dessous) { p.N.Visible = false; p.T = Mathf.Max(p.T, 2f); continue; }
            if (!p.N.Visible)
            {
                if (p.T > 0) continue; p.T = R(1.5f, 4f); Vector3? noir = null; for (int i = 0; i < 6 && noir == null; i++) if (_g.CoinDeGalerie(_j.GlobalPosition, 17f, 46f, _r, true) is { } c && !_g.LueurPres(c, i < 3 ? 7.5f : 5f)) noir = c;
                if (noir is not { } q) continue;
                p.P = _g.VersPlanete(q + Vector3.Up * R(0.35f, 1.7f)); p.N.Visible = true; p.Vu = 0; p.T = R(7f, 20f); p.TCil = R(1f, 4f); continue;
            }
            // Elles se ferment quand on approche, quand on court, ou d'elles-mêmes.
            var s = _g.VersScene(p.P); float d = s.DistanceTo(_j.GlobalPosition); if (p.T <= 0 || d < 13f || bruit > 0.75f) { p.Vu -= dt * 6f; if (p.Vu <= 0) { p.N.Visible = false; p.T = R(6f, 22f); } } else p.Vu = Mathf.Min(1, p.Vu + dt * 1.2f);
            p.TCil -= dt; if (p.TCil < -0.13f) p.TCil = R(1.5f, 6f); float ouvert = p.TCil < 0 ? 0.08f : 1f; var v = _j.GlobalPosition + Vector3.Up - s; if (v.LengthSquared() < 0.01f) continue; float t = Mathf.Clamp(d / 24f, 0.8f, 1.7f); p.N.GlobalTransform = new Transform3D(Basis.LookingAt(-v.Normalized(), Vector3.Up).Scaled(Vector3.One * t) * Basis.FromScale(new Vector3(1, Mathf.Max(0.02f, ouvert * p.Vu), 1)), s);
        }
    }

    // ---------- La chose à ne pas réveiller ----------

    void Pose(Massif m)
    {
        _masse?.QueueFree(); _masse = null; _chez = null; if (m == null || _g.EntraillesDe(m) is not { } e) return; var p = e.Chose(out var siege, out var centre, out var visage); _chez = m; Visage = visage; _siege = siege; Elle = siege;
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/chose.gdshader") }; _mat.SetShaderParameter("centre", centre); _masse = new MeshInstance3D { Name = "Chose", Mesh = p.Maillage(_mat), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _g.AddChild(_masse);
        var corps = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; corps.AddToGroup("creux"); corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = p.Corps.ToArray(), BackfaceCollision = true } }); _masse.AddChild(corps);
    }

    void Change(Phase p) { Ou = p; _tPhase = 0; _paix = 0; }

    void Veille(float dt, bool dessous, float bruit, Vector3 ici)
    {
        _g.Antre_(_j.GlobalPosition + Vector3.Up * 0.5f, out var q, out var e); var m = e?.M; if (m != null && m != _chez) Pose(m); if (_chez == null || _masse == null) { Nuit = 0; Silence = 0; return; }
        _tPhase += dt; _repos -= dt; float loin = 999f; var siegeQ = _chez.Plan.Vers(_siege.Normalized()); if (m == _chez) e.Etape(q, siegeQ, out loin); bool vivant = _m.Survie?.Mort != true;
        _masse.Visible = Ou != Phase.Suit && (_repos <= 0 || loin > 30f || _masse.Visible); if (!vivant || _m.Survie?.Insensible == true && !Essai) { Eveil = 0; if (Ou != Phase.Dort) Change(Phase.Dort); }
        // Elle entend mieux de près, mais tout le massif résonne.
        float porte = m == _chez ? Mathf.Clamp(1.25f - loin / 62f, 0.08f, 1f) : 0; _paix = bruit < 0.10f ? _paix + dt : 0;
        if (Ou != Phase.Suit)
        {
            float monte = _repos > 0 ? 0 : Mathf.Pow(Mathf.Max(0, bruit - 0.12f), 1.4f) * porte / 5.5f; Eveil = Mathf.Clamp(Eveil + (monte > 0.002f ? monte : -1f / 26f) * dt, 0, 1); var veut = Eveil >= 1f ? Phase.Suit : Eveil > 0.62f ? Phase.Regarde : Eveil > 0.30f ? Phase.Retient : Phase.Dort;
            if (veut != Ou)
            {
                var avant = Ou; Change(veut);
                if (veut == Phase.Retient && avant == Phase.Dort) { if (loin < 60f) _m.Hud?.Note("Un souffle, quelque part, vient de s’arrêter."); }
                else if (veut == Phase.Regarde && avant == Phase.Retient) Son.Sons.Moi?.Joue("loin/grince", _g.VersScene(_siege), 0f, 0.5f, 26f, 5, null, 0.05f);
                else if (veut == Phase.Suit) { Elle = _siege; _tNuit = 0; _m.Hud?.Note("Les lueurs s’éteignent. Ne cours plus."); _m.Cam.Secoue(0.7f); Son.Sons.Moi?.Joue("loin/avalanche", _g.VersScene(_siege), 0f, 0.6f, 40f, 6, null, 0.04f); }
            }
        }
        else
        {
            // D'abord la nuit gagne vers la sortie ; puis elle se resserre autour de ce qui marche.
            _tNuit += dt; float veut = _tNuit < 5.5f ? 14f * _tNuit : 15f; Nuit = Mathf.MoveToward(Nuit, veut, dt * (_tNuit < 5.5f ? 16f : 22f)); var elle = _chez.Plan.Vers(Elle.Normalized());
            if (m == _chez && _tNuit > 1.5f)
            {
                var but = e.Etape(elle, q, out float reste); float v = _paix > 0.8f ? 0.5f : Mathf.Max(3.4f, _j.Course * 0.80f); if (reste > 3.2f) { var pas = (but - elle).LimitLength(v * dt); elle += pas; } _chez.Lit(elle, out var c); Elle = _chez.Plan.De(elle) * (_g.P.Rayon + c.F);
                if ((_tPas -= dt) <= 0 && v > 1f) { _tPas = R(0.75f, 1.05f); Son.Sons.Moi?.Joue("loin/pierre", _g.VersScene(Elle), -2f, 0.45f, 22f, 5, null, 0.1f); if (reste < 16f) _m.Cam.Secoue(0.16f); }
                if (reste < 3.4f && _paix < 0.8f) { _m.Hud?.Coup(1f); _m.Survie?.Blesse(38f, "Prise dans le noir, sous la montagne."); Prises++; _m.Cam.Secoue(1f); Rendort(75f); }
            }
            // Immobile et muet, on n'est plus là ; dehors non plus.
            if (_paix > 6f || m != _chez && _tNuit > 6f || _tNuit > 80f) Rendort(35f);
        }
        if (Ou != Phase.Suit) Nuit = Mathf.MoveToward(Nuit, 0, dt * 9f);
        Silence = Mathf.MoveToward(Silence, Ou is Phase.Retient or Phase.Regarde && loin < 60f ? 1 : 0, dt * (Ou == Phase.Dort ? 0.25f : 1.4f));
        // Le souffle : lent, puis retenu.
        _souffle += dt * (Ou == Phase.Dort ? 1f : 0.04f); if (Ou == Phase.Dort && loin < 45f && (_tSouffle -= dt) <= 0) { _tSouffle = Mathf.Tau / 0.85f; Son.Sons.Moi?.Joue("loin/plainte", _g.VersScene(_siege), -7f, 0.36f, 10f, 3, null, 0.02f); }
        _oeil = Mathf.MoveToward(_oeil, Ou == Phase.Regarde ? 1 : 0, dt * 0.9f); _mat.SetShaderParameter("souffle", _souffle); _mat.SetShaderParameter("oeil", _oeil);
        // Ce qu'on voit d'elle quand elle suit : deux fentes, à la hauteur d'une bête qui ne tient pas dans la galerie.
        var y = _yeux[0]; var sc = _g.VersScene(Elle); float de = sc.DistanceTo(_j.GlobalPosition); y.Visible = Ou == Phase.Suit && _tNuit > 2f && de > 2f && _tPhase % 5.3f > 0.18f; if (y.Visible) { var o = sc + Vector3.Up * 2.3f; y.GlobalTransform = new Transform3D(Basis.LookingAt((o - _j.GlobalPosition - Vector3.Up).Normalized(), Vector3.Up), o); }
    }
    /// <summary>Coups reçus d'elle ; et, pour les essais, elle agit même quand le joueur ne craint rien.</summary>
    public int Prises { get; private set; } public bool Essai;

    /// <summary>Prises de vue : la mettre d'emblée dans un état.</summary>
    public void Montre(Phase p) { _repos = 0; Eveil = p == Phase.Suit ? 1 : p == Phase.Regarde ? 0.95f : 0; Change(p); Elle = _siege; _tNuit = p == Phase.Suit ? 5f : 0; Nuit = p == Phase.Suit ? 15f : 0; _paix = 1.5f; }

    void Rendort(float repos) { Eveil = 0; _repos = repos; Change(Phase.Dort); _tNuit = 0; }
}
