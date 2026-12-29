using System;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Le Moissonneur : une chose venue d'ailleurs descend sans bruit au-dessus d'un troupeau, prend une bête et repart. Rare, jamais
/// expliqué. Il ne reste qu'un cercle dans l'herbe, et un peu de ce qu'il a perdu. Entrer dans la lumière à la place de la proie a
/// ses conséquences.
/// </summary>
public partial class Visiteurs : Node
{
    public enum Phase { Loin, Approche, Leve, Repart }
    public Phase Ou { get; private set; } = Phase.Loin;
    /// <summary>Temps avant la prochaine venue ; bêtes prises depuis le début ; joueur pris puis rejeté.</summary>
    public float Attente = 260f; public int Prises { get; private set; } public bool Gouta { get; private set; }
    /// <summary>Ouverture du faisceau (0 à 1) et point du sol qu'il touche, dans la scène : pour le son.</summary>
    public float Ouvert => _ouvert; public Vector3 Pied => _g.VersScene(_dir * (_g.P.Rayon + _y0));
    public Sauvage Proie { get; private set; } public Vector3 Cercle { get; private set; }

    const float Haut = 23f, RayonSol = 3.4f; Monde _m; Globe _g; Node3D _nef, _corps, _trace; MeshInstance3D _faisceau; ShaderMaterial _mat, _gorge; SpotLight3D _lampe; float _t, _ouvert, _y0; Vector3 _dir; bool _cueilli = true, _porte; readonly Random _r = new();

    /// <summary>Le résidu du dernier cercle a été ramassé ; il y a un cercle quelque part.</summary>
    public bool Cueilli => _cueilli; public bool ATrace => _trace != null;

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; _nef = new Node3D { Name = "Moissonneur", Visible = false }; _g.AddChild(_nef); _corps = new Node3D(); _nef.AddChild(_corps);
        var solide = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/dur.gdshader") }; _gorge = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lueur.gdshader") }; _gorge.SetShaderParameter("force", 0.6f);
        _corps.AddChild(new MeshInstance3D { Mesh = Coque().Maillage(solide), ExtraCullMargin = 40 }); _corps.AddChild(new MeshInstance3D { Mesh = Gorge().Maillage(_gorge) });
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/faisceau.gdshader") };
        _faisceau = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 1.5f, BottomRadius = RayonSol, Height = 1f, RadialSegments = 40, Rings = 6, CapTop = false, CapBottom = false }, MaterialOverride = _mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; _nef.AddChild(_faisceau);
        _lampe = new SpotLight3D { LightColor = new Color(0.66f, 0.95f, 0.90f), LightEnergy = 0, SpotRange = Haut * 1.5f, SpotAngle = 11f, SpotAttenuation = 0.4f, ShadowEnabled = false, RotationDegrees = new Vector3(-90, 0, 0) }; _nef.AddChild(_lampe);
    }

    // ---------- La forme ----------

    /// <summary>Carapace d'os noir à plaques chevauchées, comme un cloporte géant ; dessous, des côtes recourbées autour d'une gorge.</summary>
    static Facettes Coque()
    {
        var f = new Facettes(); var r = new Random(41); var nuit = new Color(0.055f, 0.058f, 0.068f); var os = new Color(0.30f, 0.28f, 0.25f);
        for (int i = 0; i < 11; i++)
        {
            // De l'avant (large, bas) à la queue (étroite, relevée).
            float t = i / 10f, z = Mathf.Lerp(9f, -13.5f, t), l = 8.6f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(0.16f + 0.78f * t, 0, 1)) + 0.5f, h = 0.42f * l + 0.3f, y = 1.4f + 2.2f * t * t; var p = new System.Collections.Generic.List<Vector3>();
            for (int k = 0; k <= 8; k++)
            {
                float a = Mathf.Pi * k / 8, q = 1f + 0.06f * ((float)r.NextDouble() - 0.5f), x = Mathf.Cos(a) * l * q, yy = Mathf.Pow(Mathf.Sin(a), 0.8f) * h * q;
                p.Add(new Vector3(x, y + yy, z + 1.1f - 0.7f * Mathf.Abs(Mathf.Cos(a)))); p.Add(new Vector3(x * 0.90f, y + yy * 0.86f - 0.2f, z - 2.2f - 1.2f * Mathf.Abs(Mathf.Cos(a))));
            }
            f.Enveloppe(p, (c, n) => Facettes.Nuance(nuit.Lerp(os, Mathf.Clamp(0.30f * n.Y - 0.12f + 0.10f * (float)r.NextDouble(), 0, 1)), 0.8f + 0.5f * (float)r.NextDouble()));
            // Épines latérales, tournées vers l'arrière et vers le bas.
            if (i is > 0 and < 10) foreach (int s in new[] { -1, 1 }) f.Tube(new[] { new Vector3(s * l * 0.94f, y + 0.2f, z), new Vector3(s * (l + 1.7f), y - 0.5f, z - 1.6f), new Vector3(s * (l + 2.2f), y - 2.1f, z - 3.4f) }, new[] { 0.55f, 0.32f, 0.02f }, 5, nuit.Lerp(os, 0.35f), r);
        }
        // Les côtes : douze griffes qui se referment sous la gorge.
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Tau * (i + 0.5f) / 12, c = Mathf.Cos(a), s = Mathf.Sin(a), g = 1f + 0.18f * Mathf.Sin(a * 3f + 1f); Vector3 P(float q, float y) => new(c * q, y, s * q);
            f.Tube(new[] { P(4.4f, 1.8f), P(5.6f * g, -0.6f), P(5.1f * g, -3.2f), P(3.2f * g, -5.2f), P(1.9f, -6.0f) }, new[] { 0.60f, 0.50f, 0.38f, 0.22f, 0.02f }, 5, nuit.Lerp(os, 0.55f), r);
        }
        return f;
    }

    static Facettes Gorge()
    {
        var f = new Facettes(); var r = new Random(7); var c = new Color(0.40f, 0.82f, 0.74f);
        for (int k = 0; k < 3; k++) { float q = 3.4f - 0.95f * k, y = 0.9f + 0.55f * k; for (int i = 0; i < 18; i++) { float a = Mathf.Tau * i / 18, b = Mathf.Tau * (i + 1) / 18; Vector3 P(float z, float w, float h) => new(Mathf.Cos(z) * w, h, Mathf.Sin(z) * w); var t = Facettes.Nuance(c, 0.5f + 0.5f * (float)r.NextDouble()) with { A = 0f }; f.TriDehors(P(a, q, y), P(b, q, y), P(a, q - 0.42f, y - 0.1f), new Vector3(0, 9, 0), t); f.TriDehors(P(b, q, y), P(b, q - 0.42f, y - 0.1f), P(a, q - 0.42f, y - 0.1f), new Vector3(0, 9, 0), t); } }
        return f;
    }

    // ---------- La visite ----------

    /// <summary>Fait venir le visiteur au-dessus d'une bête. Rend faux s'il n'y a rien à prendre.</summary>
    public bool Vient(Sauvage proie = null)
    {
        if (Ou != Phase.Loin || _m.Sauvages is not { } v) return false; var pj = _m.Joueur.GlobalPosition;
        float D(Sauvage s) => new Vector2(s.Pos.X - pj.X, s.Pos.Z - pj.Z).Length();
        Proie = proie ?? v.Betes.Where(s => s.Vivante && !s.Allie && !s.Marine && !s.EnVol && s.Nid.Id < 100000 && s.Etat is not (Etat.Attaque or Etat.Traque) && D(s) is > 14f and < 75f).OrderBy(s => Mathf.Abs(D(s) - 32f)).FirstOrDefault();
        if (Proie == null) return false;
        Ou = Phase.Approche; _t = 0; _ouvert = 0; _porte = false; _nef.Visible = true; _dir = _g.Ici(Proie.Pos); Pose(1f, 0); _m.Hud.Note("Les bêtes se taisent"); return true;
    }

    /// <summary>Place la nef : « loin » de 1 (à l'horizon) à 0 (à l'aplomb).</summary>
    void Pose(float loin, float monte)
    {
        var b = Planete.Base(_dir); float e = loin * loin * (3 - 2 * loin), sol = _g.P.Rayon + Mathf.Max(0, _g.P.Altitude(_dir)); var ici = (_dir * _g.P.Rayon + b.Z * (e * 230f)).Normalized();
        _nef.Transform = new Transform3D(Planete.Base(ici), ici * (sol + Haut + e * 26f + monte)); _corps.Rotation = new Vector3(-0.22f * e + 0.02f * Mathf.Sin(_t * 0.9f), 0, 0.03f * Mathf.Sin(_t * 0.7f));
        _y0 = sol - _g.P.Rayon;
    }

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("visiteurs");
        if (_g == null) return; float dt = (float)delta;
        if (Ou == Phase.Loin)
        {
            if (!_cueilli && _trace != null && _g.VersPlanete(_m.Joueur.GlobalPosition).DistanceTo(Cercle * (_g.P.Rayon + _g.P.Altitude(Cercle))) < 3.5f)
            { _cueilli = true; _m.Aventure?.Contact(8, "un résidu qui n'est pas d'ici", 2, _r); if (_m.Aventure == null) _m.Hud.Note("L’herbe est couchée en cercle. Il y fait froid."); }
            Attente -= dt; if (Attente <= 0) Attente = _g.Dedans(_m.Joueur.GlobalPosition + Vector3.Up) < 0.3f && Vient() ? 420f + 360f * (float)_r.NextDouble() : 20f;
            return;
        }
        _t += dt; var v = _m.Sauvages; var j = _m.Joueur;
        // Le jour s'éteint avant qu'on la voie, et revient lentement.
        _m.Ambiance.Ombre = Mathf.MoveToward(_m.Ambiance.Ombre, Ou == Phase.Repart && _t > 1.5f ? 0 : 1, dt / 3.5f);
        // La proie s'est sauvée du monde (joueur parti au loin, bête morte) : la nef s'en va.
        if (Ou is Phase.Approche or Phase.Leve && Proie != null && !v.Betes.Contains(Proie)) { Ou = Phase.Repart; _t = 0; Proie = null; }
        switch (Ou)
        {
            case Phase.Approche:
                // Elle suit sa proie des yeux jusqu'à l'aplomb ; les autres détalent.
                if (_t < 7.5f) _dir = _dir.Slerp(_g.Ici(Proie.Pos), 1f - Mathf.Exp(-2f * dt)).Normalized();
                Pose(Mathf.Clamp(1f - _t / 9f, 0, 1), 0);
                if (_t > 5f && !Proie.Pris) { Proie.Pris = true; v.Effraie(Proie, 45f); }
                if (_t > 9.6f) { Ou = Phase.Leve; _t = 0; _dir = _g.Ici(Proie.Pos); }
                break;
            case Phase.Leve:
                Pose(0, 0); _ouvert = Mathf.MoveToward(_ouvert, _t > 8.2f ? 0f : 1f, dt / 0.9f);
                var axe = _g.VersScene(_dir * (_g.P.Rayon + _y0)); var pj = j.GlobalPosition; float d = new Vector2(pj.X - axe.X, pj.Z - axe.Z).Length();
                // Le joueur entre dans la lumière : c'est lui qu'elle prend, goûte, et relâche.
                if (!_porte && !Gouta && _t is > 1f and < 5f && d < RayonSol * 0.85f && !j.EnVol && !j.Nage && _g.Dedans(pj + Vector3.Up) < 0.1f && _m.Survie?.Mort != true) { _porte = true; _t = 1f; Proie.Pris = false; Proie = null; _m.Hud.Note("La lumière te soulève"); }
                if (_porte) { j.Porte = _t < 7f ? 2.6f : 0; j.Attire = axe; if (_t >= 7f) { j.Porte = 0; _porte = false; Gouta = true; _t = 8.3f; _m.Aventure?.Contact(14, "Elle t’a goûtée, puis rejetée", 4, _r); if (_m.Aventure == null) _m.Hud.Note("Elle t’a goûtée, puis rejetée"); } }
                else if (Proie != null)
                {
                    float k = Mathf.Clamp((_t - 1.2f) / 6.6f, 0, 1); k = k * k * (3 - 2 * k); var s = Proie; s.Cap += dt * (0.25f + 0.9f * k); var but = axe; but.Y = Mathf.Lerp(_g.HeightAt(axe.X, axe.Z), axe.Y + Haut - 3f, k);
                    s.Pos = s.Pos.Lerp(but, 1f - Mathf.Exp(-5f * dt)); s.Vitesse = 0; s.C.Walker.Airborne = k > 0.01f; s.C.Walker.Animated = true; s.C.Walker.Every = 1; s.Tangage = Mathf.Lerp(s.Tangage, -0.5f * k, 0.05f); s.Roulis = 0.25f * k * Mathf.Sin(_t * 1.3f); v.Oriente(s); s.C.Scale = Vector3.One * Mathf.Lerp(1f, 0.55f, Mathf.Clamp((k - 0.75f) * 4f, 0, 1));
                    if (k >= 1f) { v.Enleve(s); Proie = null; Prises++; }
                }
                if (_t > 9.2f) { Ou = Phase.Repart; _t = 0; Trace(); }
                break;
            case Phase.Repart:
                _ouvert = Mathf.MoveToward(_ouvert, 0, dt / 0.4f); float m = Mathf.Max(0, _t - 1.2f); Pose(0, m * m * m * 9f); _corps.Rotation = new Vector3(-0.3f * Mathf.Min(1, m), m * 0.6f, 0);
                if (_t > 5.2f) { Ou = Phase.Loin; _nef.Visible = false; _m.Ambiance.Ombre = 0; }
                break;
        }
        _faisceau.Visible = _ouvert > 0.01f; float bas = _nef.Transform.Origin.Length() - (_g.P.Rayon + _y0) - 0.1f; _faisceau.Position = new Vector3(0, -bas * 0.5f, 0); _faisceau.Scale = new Vector3(1, bas, 1); _mat.SetShaderParameter("ouvert", _ouvert);
        _lampe.LightEnergy = 9f * _ouvert; _lampe.Visible = _ouvert > 0.01f; _gorge.SetShaderParameter("force", 0.6f + 4f * _ouvert);
    }

    public override void _ExitTree() { if (_m?.Joueur != null && IsInstanceValid(_m.Joueur)) _m.Joueur.Porte = 0; }

    /// <summary>Ce qui reste : l'herbe couchée en anneaux, cendreuse, et quelques éclats.</summary>
    void Trace()
    {
        if (IsInstanceValid(_trace)) _trace.QueueFree(); Cercle = _dir; _cueilli = false; var f = new Facettes(); var r = new Random((int)(_dir.X * 1e5f)); var b = Planete.Base(_dir); var p = _g.P; var cendre = new Color(0.10f, 0.10f, 0.11f); var pale = new Color(0.42f, 0.44f, 0.41f);
        Vector3 S(float a, float q, float h) { var d = (_dir * p.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * q).Normalized(); return b.Inverse() * (d * (p.Rayon + p.Altitude(d) + h) - _dir * (p.Rayon + p.Altitude(_dir))); }
        for (int k = 0; k < 3; k++)
        {
            float q = RayonSol * (0.42f + 0.34f * k), l = 0.34f - 0.06f * k; int n = 22 + 10 * k;
            for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n, c = Mathf.Tau * (i + 1) / n; var t = Facettes.Nuance(k == 1 ? pale : cendre, 0.75f + 0.5f * (float)r.NextDouble()); var dessous = new Vector3(0, -20, 0); f.TriDehors(S(a, q, 0.05f), S(c, q, 0.05f), S(a, q + l, 0.05f), dessous, t); f.TriDehors(S(c, q, 0.05f), S(c, q + l, 0.05f), S(a, q + l, 0.05f), dessous, t); }
        }
        for (int i = 0; i < 7; i++) { float a = (float)r.NextDouble() * Mathf.Tau, q = RayonSol * (0.2f + 0.7f * (float)r.NextDouble()); var o = S(a, q, 0); f.Tube(new[] { o - Vector3.Up * 0.05f, o + new Vector3((float)r.NextDouble() - 0.5f, 1.2f, (float)r.NextDouble() - 0.5f) * (0.18f + 0.3f * (float)r.NextDouble()) }, new[] { 0.05f, 0.004f }, 4, new Color(0.30f, 0.62f, 0.56f), r); }
        _trace = new Node3D { Name = "Cercle", Transform = new Transform3D(b, _dir * (p.Rayon + p.Altitude(_dir))) }; _trace.AddChild(new MeshInstance3D { Mesh = f.Maillage(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/solide.gdshader") }) }); _g.AddChild(_trace);
    }
}
