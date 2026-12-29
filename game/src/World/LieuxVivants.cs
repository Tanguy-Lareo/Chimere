using System;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Le gouffre : il règle le souffle de sa chair, brasse la vase, et tire ou repousse la bête qui nage au-dessus.</summary>
public partial class Respiration : Node3D
{
    public ShaderMaterial Chair; public float Phase;
    /// <summary>Ce que la bête subit en ce moment (m/s) : positif, elle est aspirée.</summary>
    public float Force { get; private set; }
    CpuParticles3D _sort, _entre; float _t; Monde _m;
    const float Tour = 9.5f;

    /// <summary>-1 : tout est soufflé ; 1 : grande ouverte. Inspire longuement, retient, expire d'un coup.</summary>
    public static float Souffle(float t)
    {
        t = Mathf.PosMod(t, Tour) / Tour;
        return t < 0.42f ? Mathf.Lerp(-1, 1, Bruit.Lisse(0, 0.42f, t)) : t < 0.56f ? 1f + 0.06f * Mathf.Sin(t * 180f) : t < 0.74f ? Mathf.Lerp(1, -1, Bruit.Lisse(0.56f, 0.74f, t)) : -1f;
    }

    public override void _Ready()
    {
        _m = GetTree().CurrentScene as Monde; _t = Phase; var boue = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.PerVertex, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = new GradientTexture2D { Width = 32, Height = 32, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0.02f), Gradient = new Gradient { Colors = new[] { Colors.White, new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 0.55f, 1f } } }, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        CpuParticles3D Grains(int n, float vie, float taille, Color c) { var fondu = new Gradient(); fondu.SetColor(0, c with { A = 0 }); fondu.SetColor(1, c with { A = 0 }); fondu.AddPoint(0.2f, c); fondu.AddPoint(0.6f, c with { A = c.A * 0.6f }); var p = new CpuParticles3D { Amount = n, Lifetime = vie, Emitting = false, LocalCoords = true, Mesh = new QuadMesh { Size = Vector2.One * taille, Material = boue }, ScaleAmountMin = 0.4f, ScaleAmountMax = 1.4f, ColorRamp = fondu, Randomness = 0.5f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere }; AddChild(p); return p; }
        _sort = Grains(150, 4.2f, 0.17f, new Color(0.42f, 0.38f, 0.30f, 0.7f)); _sort.Position = Vector3.Up * 4.5f; _sort.EmissionSphereRadius = 2.0f; _sort.Direction = Vector3.Up; _sort.Spread = 24; _sort.InitialVelocityMin = 3f; _sort.InitialVelocityMax = 7.5f; _sort.DampingMin = 1.0f; _sort.DampingMax = 1.8f; _sort.Gravity = Vector3.Down * 0.25f;
        _entre = Grains(110, 3.4f, 0.10f, new Color(0.44f, 0.42f, 0.35f, 0.55f)); _entre.Position = Vector3.Up * 7f; _entre.EmissionSphereRadius = 11f; _entre.Gravity = Vector3.Zero; _entre.InitialVelocityMin = 0; _entre.InitialVelocityMax = 0.3f; _entre.RadialAccelMin = -2.6f; _entre.RadialAccelMax = -1.6f;
    }

    public override void _Process(double dt)
    {
        float avant = Souffle(_t); _t += (float)dt; float s = Souffle(_t), v = (s - avant) / Mathf.Max((float)dt, 1e-4f); Chair.SetShaderParameter("souffle", s); _sort.Emitting = v < -0.35f; _entre.Emitting = v > 0.12f;
        // Le courant ne prend que ce qui plonge, et jamais assez pour retenir une bête qui veut partir.
        Force = 0; if (_m?.Joueur is not { Plonge: true } j) return; var c = GlobalTransform * new Vector3(0, Mysteres.BoucheGouffre, 0); var e = j.GlobalPosition - c; float d = e.Length(); if (d > 19f) return;
        // Au bord des lèvres ou avalée dans la gorge : elle n'est plus tirée plus bas, et le souffle suivant la recrache.
        bool avalee = e.Y < 1f && new Vector2(e.X, e.Z).Length() < Mysteres.RayonGouffre; if (e.Y < -3f && !avalee) return; if (avalee) { d = Mathf.Max(d, 0.1f); e = Vector3.Up * d; }
        Force = Mathf.Clamp(v * (v > 0 ? 2.0f : 0.85f), -2.6f, 0.75f) * Bruit.Lisse(19f, 6f, d); if (avalee && Force > 0) Force = 0; j.Courant = -e / d * Force;
    }
}

/// <summary>Les enlisés : chaque statue pivote vers la bête, d'un peu, et seulement quand on ne la regarde pas.</summary>
public partial class Guetteur : Node3D
{
    float _voulu; Monde _m; public float Taille = 6f;
    public override void _Ready() { _m = GetTree().CurrentScene as Monde; _voulu = Rotation.Y; }

    public override void _PhysicsProcess(double dt)
    {
        if (_m?.Joueur is not { } j || GetViewport().GetCamera3D() is not { } cam) return; var c = GlobalPosition + Vector3.Up * Taille * 0.5f; var v = j.GlobalPosition - c; float loin = new Vector2(v.X, v.Z).Length(); if (loin is > 40f or < 1.5f) return;
        // Vue, même du coin de l'œil : elle ne bouge plus.
        var o = c - cam.GlobalPosition; float l = o.Length(); if (l < Taille || -cam.GlobalBasis.Z.Dot(o / l) > Mathf.Cos(Mathf.DegToRad(cam.Fov * 0.95f) + Mathf.Atan(Taille * 0.6f / l)) && l < 45f) return;
        var p = GetParent<Node3D>().GlobalBasis.Inverse() * v; Rotation = Rotation with { Y = Mathf.RotateToward(Rotation.Y, Mathf.LerpAngle(_voulu, Mathf.Atan2(p.X, p.Z), 0.88f), 0.5f * (float)dt) };
    }
}

public partial class Globe
{
    /// <summary>Ce qui bouge dans les lieux noyés : semis d'œufs, de vers ou d'yeux, statues, gorge.</summary>
    void PoseVivant(Lieu l, LieuPose q)
    {
        var (n, m) = (q.N, q.M); var t = n.Transform; var inv = t.AffineInverse();
        float Fond(Vector3 p) { var d = (t * (p with { Y = 0 })).Normalized(); return (inv * (d * (_r + P.Altitude(d)))).Y; }
        void Suivi(ShaderMaterial x) { Herbes.Add(x); n.TreeExited += () => Herbes.Remove(x); }
        foreach (var s in m.Semes ?? new())
        {
            var mat = Mat(s.Matiere); Suivi(mat); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = s.F.Maillage(mat), InstanceCount = s.T.Count }; bool petit = s.Matiere == "regard";
            for (int i = 0; i < s.T.Count; i++) { var x = s.T[i]; if (s.Pose) x.Origin.Y += Fond(x.Origin); mm.SetInstanceTransform(i, x); }
            n.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = petit ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On, VisibilityRangeEnd = 90 });
        }
        if (m.Vif != null)
        {
            var mat = Mat("vivant"); var r = new Respiration { Chair = mat, Phase = l.Graine % 9 }; r.AddChild(new MeshInstance3D { Mesh = m.Vif.Maillage(mat), ExtraCullMargin = 2 }); n.AddChild(r);
            q.Corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = m.Vif.V.ToArray(), BackfaceCollision = true } });
        }
        foreach (var f in m.Figures ?? new())
        {
            Node3D s = f.Regarde ? new Guetteur { Taille = f.M.Solide.V.Max(v => v.Y) } : new Node3D(); s.Position = f.Pied with { Y = Fond(f.Pied) }; s.Rotation = new Vector3(0, f.Cap, 0);
            s.AddChild(new MeshInstance3D { Mesh = f.M.Solide.Maillage(_solide) }); if (f.M.Lueur.V.Count > 0) s.AddChild(new MeshInstance3D { Mesh = f.M.Lueur.Maillage(_lueur) });
            var c = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; c.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f.M.Solide.V.ToArray(), BackfaceCollision = true } }); s.AddChild(c); n.AddChild(s);
        }
    }
}
