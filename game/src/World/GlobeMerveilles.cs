using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Pose des merveilles : maillages et collisions par morceaux, eaux, vapeurs, geysers. Même principe que les lieux mystérieux.</summary>
public partial class Globe
{
    class MerveillePose { public Merveille M; public Node3D N; public bool EnCours; public MeshInstance3D Appel; }
    readonly List<MerveillePose> _merveilles = new();
    ShaderMaterial _chute, _nappe, _vapeur, _jet; QuadMesh _quadVapeur; ArrayMesh _eclats;
    /// <summary>Temps du dernier calcul (ms) et triangles d'une merveille, pour les mesures.</summary>
    public readonly Dictionary<Merveille, (double ms, int tri)> MesuresMerveilles = new();

    /// <summary>Plus longue action de pose sur le fil du jeu (ms).</summary>
    public double PireMerveille;

    void PrepareMerveilles()
    {
        foreach (var m in P.Merveilles.Toutes) _merveilles.Add(new MerveillePose { M = m });
        // Dessinées après la mer (transparente elle aussi), sinon elle les efface.
        _chute = Mat("merveille_chute"); _chute.RenderPriority = 2; _nappe = Mat("merveille_nappe"); _nappe.RenderPriority = 1; _vapeur = Mat("merveille_vapeur"); _vapeur.RenderPriority = 4; _jet = Mat("merveille_jet");
        _quadVapeur = new QuadMesh { Size = Vector2.One, Material = _vapeur };
        Eclats();
        if (OS.GetCmdlineUserArgs().Contains("--eruption")) { _vapeur.SetShaderParameter("toujours", 1f); _jet.SetShaderParameter("toujours", 1f); }
    }

    /// <summary>Éclats d'un jet : des tétraèdres déformés par le shader.</summary>
    ArrayMesh Eclats()
    {
        if (_eclats != null) return _eclats;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var r = new Random(5); Vector3[] t = { new(0, 1, 0), new(0.94f, -0.33f, 0), new(-0.47f, -0.33f, 0.82f), new(-0.47f, -0.33f, -0.82f) };
        for (int i = 0; i < 760; i++)
        {
            var col = new Color((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); float s = 0.06f + 0.24f * Mathf.Pow((float)r.NextDouble(), 2.5f); var b = new Basis(Vector3.Up, (float)r.NextDouble() * 6.28f);
            foreach (var (x, y, z) in new[] { (0, 1, 2), (0, 2, 3), (0, 3, 1), (1, 3, 2) }) { Vector3 p = b * t[x], q = b * t[y], w = b * t[z]; var nr = (w - p).Cross(q - p).Normalized(); if (nr.Dot(p + q + w) < 0) { (q, w) = (w, q); nr = -nr; } foreach (var g in new[] { p, q, w }) { v.Add(g); n.Add(nr); c.Add(col); uv.Add(new Vector2(s, 0)); } }
        }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        _eclats = new ArrayMesh(); _eclats.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); _eclats.SurfaceSetMaterial(0, _jet); return _eclats;
    }

    ModeleMerveille Mesure(Merveille m)
    {
        var t = System.Diagnostics.Stopwatch.StartNew(); var r = m.Construit(); lock (MesuresMerveilles) MesuresMerveilles[m] = (t.Elapsed.TotalMilliseconds, r.Triangles); return r;
    }

    /// <summary>Pose une merveille ; « etale » : un morceau par action, pour ne pas figer l'image.</summary>
    void PoseMerveille(MerveillePose q, ModeleMerveille m, bool etale)
    {
        var n = q.N = new Node3D { Name = "Merveille" + q.M.Lieu.Id, Transform = q.M.Pose }; AddChild(n);
        void Fais(Action b) { void a() { var t = System.Diagnostics.Stopwatch.StartNew(); b(); PireMerveille = Math.Max(PireMerveille, t.Elapsed.TotalMilliseconds); } if (!etale) a(); else _faits.Enqueue(() => { if (!_fini && IsInstanceValid(n) && !n.IsQueuedForDeletion()) a(); }); }
        const GeometryInstance3D.ShadowCastingSetting Sans = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var f in m.Durs) Fais(() =>
        {
            n.AddChild(new MeshInstance3D { Mesh = f.Maillage(_solide), CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
        });
        foreach (var f in m.Durs) Fais(() =>
        {
            var c = new StaticBody3D { Name = "Roche", CollisionLayer = 1, CollisionMask = 0 }; c.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f.V.ToArray(), BackfaceCollision = true } }); n.AddChild(c);
        });
        foreach (var (f, mat) in new[] { (m.Decor, _solide), (m.Feuilles, _feuillage), (m.Lueur, _lueur) }) if (f.V.Count > 0) Fais(() => n.AddChild(new MeshInstance3D { Mesh = f.Maillage(mat) }));
        foreach (var (e, mat) in new[] { (m.Nappes, _nappe), (m.Chutes, _chute) }) if (e.V.Count > 0) Fais(() => n.AddChild(new MeshInstance3D { Mesh = e.Maillage(), MaterialOverride = mat, CastShadow = Sans }));
        Fais(() =>
        {
            foreach (var p in m.Panaches)
            {
                float l = Mathf.Max(p.Large, p.Haut); var v = new MeshInstance3D { Mesh = _quadVapeur, CastShadow = Sans, CustomAabb = new Aabb(-1, -1, -1, 2, 2.5f, 2) }; n.AddChild(v);
                var haut = (p.Pied + Vector3.Up * _r).Normalized(); v.Transform = new Transform3D(Planete.Base(haut) * Basis.FromScale(new Vector3(p.Large, p.Haut, p.Large)), p.Pied);
                v.SetInstanceShaderParameter("graine", p.Phase); v.SetInstanceShaderParameter("force", p.Force); v.SetInstanceShaderParameter("montee", p.Montee); v.SetInstanceShaderParameter("periode", p.Periode); v.SetInstanceShaderParameter("phase", p.Phase);
            }
            foreach (var j in m.Jets)
            {
                var haut = (j.Pied + Vector3.Up * _r).Normalized(); var v = new MeshInstance3D { Mesh = Eclats(), CastShadow = Sans, CustomAabb = new Aabb(-j.Haut * 0.4f, -2, -j.Haut * 0.4f, j.Haut * 0.8f, j.Haut + 6, j.Haut * 0.8f), Transform = new Transform3D(Planete.Base(haut), j.Pied) }; n.AddChild(v);
                v.SetInstanceShaderParameter("haut", j.Haut); v.SetInstanceShaderParameter("rayon", j.Rayon); v.SetInstanceShaderParameter("periode", j.Periode); v.SetInstanceShaderParameter("phase", j.Phase);
            }
            // Le même trait de lumière pâle que les autres lieux.
            var b = new CylinderMesh { TopRadius = 1.8f, BottomRadius = 0.8f, Height = 120f, RadialSegments = 12, Rings = 1, CapTop = false, CapBottom = false, Material = _appel ??= Mat("appel") };
            q.Appel = new MeshInstance3D { Mesh = b, Position = q.M.Courbe(q.M.Coeurs[0]) + Vector3.Up * 58f, CastShadow = Sans }; n.AddChild(q.Appel);
        });
    }

    /// <summary>Charge ou oublie les merveilles autour du joueur ; « tout » : sans attendre.</summary>
    void SuitMerveilles(bool tout = false)
    {
        var haut = _inv * Vector3.Up;
        foreach (var q in _merveilles)
        {
            float d = Mathf.Acos(Mathf.Clamp(q.M.Dir.Dot(haut), -1, 1)) * _r - q.M.Rayon;
            if (q.N != null) { if (q.Appel != null) q.Appel.Visible = !Decouverts.Contains(q.M.Lieu.Id); if (d > PorteeLieu * 0.95f) { q.N.QueueFree(); q.N = null; q.Appel = null; } continue; }
            if (q.EnCours || d > PorteeLieu * 0.8f) continue;
            if (tout) { PoseMerveille(q, Mesure(q.M), false); continue; }
            q.EnCours = true; var m = q; Task.Run(() => { try { var r = Mesure(m.M); _faits.Enqueue(() => { m.EnCours = false; if (!_fini && m.N == null) PoseMerveille(m, r, true); }); } catch (Exception e) { _faits.Enqueue(() => GD.PushError($"merveille {m.M.Genre} : {e}")); } });
        }
    }

    /// <summary>Position du cœur d'une merveille le plus proche de la bête, dans la scène.</summary>
    Vector3 CoeurMerveille(Merveille m) => m.Coeurs.Select(c => VersScene(m.Monde(c))).OrderBy(c => c.LengthSquared()).First();

    Lieu ToucheMerveille(Vector3 scene, float rayon, HashSet<int> connus)
    {
        foreach (var q in _merveilles) if (q.N != null && !connus.Contains(q.M.Lieu.Id)) foreach (var c in q.M.Coeurs) if (VersScene(q.M.Monde(c)).DistanceTo(scene) < rayon + 7f) return q.M.Lieu;
        return null;
    }
}
