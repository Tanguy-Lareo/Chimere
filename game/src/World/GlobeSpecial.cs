using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Triangles d'une nappe : position, coordonnées en mètres, distance à la rive, vitesse ou rayon, teinte.</summary>
class Voile
{
    public readonly List<Vector3> V = new(); public readonly List<Vector2> A = new(), B = new(); public readonly List<Color> C = new();
    public void Tri((Vector3 v, Vector2 a, Vector2 b) p, (Vector3 v, Vector2 a, Vector2 b) q, (Vector3 v, Vector2 a, Vector2 b) r, Color c)
    { foreach (var (v, a, b) in new[] { p, q, r }) { V.Add(v); A.Add(a); B.Add(b); C.Add(c); } }
    public ArrayMesh Maillage(Material m)
    {
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = V.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = A.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = B.ToArray(); arr[(int)Mesh.ArrayType.Color] = C.ToArray();
        var r = new ArrayMesh(); r.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); r.SurfaceSetMaterial(0, m); return r;
    }
}

/// <summary>Ce qui se voit d'un geyser et que <see cref="Dangers"/> anime.</summary>
public class GeyserPose { public Geyser G; public Node3D N; public ShaderMaterial Jet, Vapeur, Cercle; public float Avancee, Force; }

/// <summary>Biomes spéciaux dans la scène : nappes de lave et d'eau chaude, panaches, gerbes. Rattachés à la planète, chargés à l'approche.</summary>
public partial class Globe
{
    const float PorteeContree = 760f;
    class ContreePose { public Node3D N; public bool EnCours; public readonly List<GeyserPose> Geysers = new(); }
    ContreePose[] _contrees;
    static readonly QuadMesh Carre = new() { Size = Vector2.One };

    /// <summary>Geysers présents dans la scène.</summary>
    public IEnumerable<GeyserPose> Geysers => _contrees == null ? Enumerable.Empty<GeyserPose>() : _contrees.Where(c => c.N != null).SelectMany(c => c.Geysers);

    void SuitContrees(bool tout)
    {
        _contrees ??= P.Contrees.Select(_ => new ContreePose()).ToArray();
        var haut = _inv * Vector3.Up;
        for (int i = 0; i < _contrees.Length; i++)
        {
            var q = _contrees[i]; var c = P.Contrees[i]; float d = Mathf.Acos(Mathf.Clamp(c.Plan.Dir.Dot(haut), -1, 1)) * _r;
            if (q.N != null) { if (d > PorteeContree * 1.15f) { q.N.QueueFree(); q.N = null; q.Geysers.Clear(); } continue; }
            if (d > PorteeContree || q.EnCours || c.Zone == Zone.Cristal) continue;
            if (tout) { var (l, b) = Nappes(c); PoseContree(q, c, l, b); continue; }
            q.EnCours = true;
            Task.Run(() => { var (l, b) = Nappes(c); _faits.Enqueue(() => { q.EnCours = false; if (!_fini && q.N == null) PoseContree(q, c, l, b); }); });
        }
    }

    (Voile lave, Voile bassins) Nappes(Contree c)
    {
        var lave = new Voile(); var eau = new Voile(); var o = c.Plan.Dir * _r;
        foreach (var n in c.Nappes)
        {
            const int k = 48; float[] t = { 0f, 0.3f, 0.6f, 0.85f, 1f }; var pl = n.Plan; var v = n.Lave ? lave : eau;
            (Vector3, Vector2, Vector2) S(int i, int j)
            {
                float a = i % k * Mathf.Tau / k, cs = Mathf.Cos(a), sn = Mathf.Sin(a), r = n.Rive(cs, sn), l = j < t.Length ? r * t[j] : r + 3f; var p = new Vector2(cs, sn) * l;
                return (pl.De(p) * (_r + n.Niveau) - o, n.Lave ? p + pl.Vers(o.Normalized()) : p, new Vector2(l - r, n.Lave ? 0.10f : n.Rayon));
            }
            var col = new Color(n.Teinte, 0, 0);
            for (int j = 0; j < t.Length; j++) for (int i = 0; i < k; i++) { v.Tri(S(i, j), S(i, j + 1), S(i + 1, j + 1), col); if (j > 0) v.Tri(S(i, j), S(i + 1, j + 1), S(i + 1, j), col); }
        }
        foreach (var l in c.Coulees)
        {
            float s = 0; float[] t = { -1f, -0.5f, 0f, 0.5f, 1f }; var prev = new (Vector3, Vector2, Vector2)[7];
            for (int i = 0; i < l.P.Count; i++)
            {
                if (i > 0) s += l.P[i].DistanceTo(l.P[i - 1]);
                var d = (l.P[Mathf.Min(i + 1, l.P.Count - 1)] - l.P[Mathf.Max(i - 1, 0)]).Normalized(); var n = new Vector2(-d.Y, d.X); var cur = new (Vector3, Vector2, Vector2)[7];
                for (int j = 0; j < 7; j++) { float x = j == 0 ? -l.L[i] - 2.6f : j == 6 ? l.L[i] + 2.6f : t[j - 1] * l.L[i]; cur[j] = (l.Plan.De(l.P[i] + n * x) * (_r + l.S[i] + 0.03f) - o, new Vector2(s, x), new Vector2(Mathf.Abs(x) - l.L[i], 0.85f)); }
                if (i > 0) for (int j = 0; j < 6; j++) { lave.Tri(prev[j], cur[j], cur[j + 1], Colors.Black); lave.Tri(prev[j], cur[j + 1], prev[j + 1], Colors.Black); }
                prev = cur;
            }
        }
        return (lave, eau);
    }

    void PoseContree(ContreePose q, Contree c, Voile lave, Voile eau)
    {
        var o = c.Plan.Dir * _r; q.N = new Node3D { Name = "Contree" + c.Region, Position = o };
        if (lave.V.Count > 0) q.N.AddChild(new MeshInstance3D { Mesh = lave.Maillage(_lave ??= Mat("lave")), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (eau.V.Count > 0) q.N.AddChild(new MeshInstance3D { Mesh = eau.Maillage(_bassin ??= Mat("bassin")), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        Transform3D Pied(Vector3 d, float alt) => new(Planete.Base(d), d * (_r + alt) - o);

        if (c.Zone == Zone.Foudre)
        {
            // Plafond d'orage : une masse noire posée sur le pays, que les éclairs allument. Elle se voit de loin.
            var t = Pied(c.Plan.Dir, 62f); var n = Panache(t, 34, 16f, 40f, 0.75f, 0f, 60f, 0.95f, new Color(0.055f, 0.06f, 0.085f), new Color(0.11f, 0.12f, 0.155f), default, 0, 115f, 0.6f, true); ((ShaderMaterial)n.MaterialOverride).SetShaderParameter("orage", 0.45f); q.N.AddChild(n);
        }
        foreach (var v in c.Volcans)
        {
            if (!v.Actif) continue;
            var t = Pied(v.Plan.Dir, v.Plaine + v.H - 7f);
            // Colonne de cendres, éclairée par le cratère ; gerbes de lave ; braises.
            q.N.AddChild(Panache(t, 90, v.H * 3.1f, v.R * 0.42f, 0.20f, 0.42f, 26f, 1f, new Color(0.10f, 0.078f, 0.076f), new Color(0.20f, 0.165f, 0.16f), new Color(1f, 0.30f, 0.07f, 1f), 0, v.Rc * 0.35f, 0.35f, true));
            q.N.AddChild(Gerbe(t, 150, 17f, 0.17f, 0.42f, new Color(1f, 0.78f, 0.30f), new Color(0.75f, 0.10f, 0.02f), 2.6f, 7f).n);
        }
        foreach (var n in c.Nappes)
        {
            if (n.Cratere) continue;
            var t = Pied(n.Plan.Dir, n.Niveau);
            if (n.Lave)
            {
                q.N.AddChild(Panache(t, 10, 13f, 3.2f + n.Rayon * 0.12f, 0.55f, 0.5f, 9f, 0.45f, new Color(0.20f, 0.14f, 0.13f), new Color(0.24f, 0.19f, 0.18f), new Color(1f, 0.26f, 0.05f, 0.5f), 260f, n.Rayon * 0.8f));
                q.N.AddChild(Gerbe(t, 34, 3.4f, 0.30f, 0.17f, new Color(1f, 0.72f, 0.25f), new Color(0.8f, 0.12f, 0.02f), 2.4f, 3.1f + n.Rayon * 0.2f, 180f).n);
            }
            else q.N.AddChild(Panache(t, 14 + (int)n.Rayon, 5.0f, 1.7f + n.Rayon * 0.07f, 0.5f, 0.35f, 6f, 0.42f, new Color(0.88f, 0.87f, 0.78f), new Color(0.80f, 0.78f, 0.66f), default, 260f, n.Rayon * 0.85f));
        }
        foreach (var f in c.Fumerolles)
        {
            var t = Pied(f.Dir, P.Altitude(f.Dir) - 0.1f); var b = f.Sombre ? new Color(0.24f, 0.19f, 0.18f) : new Color(0.90f, 0.87f, 0.70f); var h = f.Sombre ? new Color(0.30f, 0.25f, 0.24f) : new Color(0.80f, 0.77f, 0.62f);
            q.N.AddChild(Panache(t, 16, 11f * f.Force, 1.9f * f.Force, 0.20f, 0.55f, 5.5f, 0.6f, b, h, f.Sombre ? new Color(1f, 0.25f, 0.05f, 0.25f) : default, 300f));
        }
        foreach (var g in c.Geysers)
        {
            float alt = P.Altitude(g.Dir); var t = Pied(g.Dir, alt - 0.05f); var n = new Node3D { Transform = t }; q.N.AddChild(n);
            var bouche = _bouches[g.Dir.GetHashCode() & 3] ??= Modeles.Bouche(g.Dir.GetHashCode() & 3, 1.05f, 0.95f).Maillage(_solide); n.AddChild(new MeshInstance3D { Mesh = bouche, VisibilityRangeEnd = 260f });
            var la = new Transform3D(Basis.Identity, Vector3.Up * 0.75f); var p = new GeyserPose { G = g, N = n };
            var (jet, mj) = Gerbe(la, 360, g.Haut, 0.080f, 0.34f, new Color(0.96f, 0.98f, 0.96f, 0.95f), new Color(0.80f, 0.86f, 0.84f, 0.7f), 1f, 0f, 420f); p.Jet = mj; n.AddChild(jet);
            var va = Panache(la, 72, g.Haut * 1.15f, g.Haut * 0.26f, 0.26f, 0.38f, 4.2f, 0.95f, new Color(0.95f, 0.95f, 0.90f), new Color(0.84f, 0.82f, 0.72f), default); p.Vapeur = (ShaderMaterial)va.MaterialOverride; p.Vapeur.SetShaderParameter("part", 0.1f); n.AddChild(va);
            var (ce, mc) = Cercle(q.N.Position, g.Dir, g.Danger, 0f, new Color(1f, 0.62f, 0.26f)); p.Cercle = mc; q.N.AddChild(ce);
            q.Geysers.Add(p);
        }
        AddChild(q.N);
    }
    ShaderMaterial _lave, _bassin; readonly Mesh[] _bouches = new Mesh[4];

    /// <summary>Disque posé sur le relief, qui annonce un danger. Position rendue par rapport à « origine ».</summary>
    public (MeshInstance3D n, ShaderMaterial m) Cercle(Vector3 origine, Vector3 dir, float rayon, float foudre, Color teinte)
    {
        const int k = 26, rangs = 5; var pl = new Plan(dir, _r); var v = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>();
        var pts = new Vector3[rangs + 1, k];
        for (int j = 0; j <= rangs; j++) for (int i = 0; i < k; i++) { float a = i * Mathf.Tau / k; var d = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rayon * j / rangs); pts[j, i] = d * (_r + P.Altitude(d) + 0.07f) - origine; }
        void S(int j, int i) { i %= k; float a = i * Mathf.Tau / k; v.Add(pts[j, i]); uv.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * j / rangs); uv2.Add(Vector2.Zero); }
        for (int j = 0; j < rangs; j++) for (int i = 0; i < k; i++) { S(j, i); S(j + 1, i); S(j + 1, i + 1); if (j > 0) { S(j, i); S(j + 1, i + 1); S(j, i + 1); } }
        void J(int i, float h) { i %= k; float a = i * Mathf.Tau / k; v.Add(pts[rangs, i] + dir * h * 1.5f); uv.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); uv2.Add(new Vector2(h + 0.001f, 0)); }
        for (int i = 0; i < k; i++) { J(i, 0); J(i, 1); J(i + 1, 1); J(i, 0); J(i + 1, 1); J(i + 1, 0); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray();
        var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        var m = Mat("cercle"); m.RenderPriority = 3; m.SetShaderParameter("foudre", foudre); var l = teinte.SrgbToLinear(); m.SetShaderParameter("teinte", new Vector3(l.R, l.G, l.B));
        return (new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, m);
    }

    static MultiMesh Essaim(int n)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Carre, InstanceCount = n };
        for (int i = 0; i < n; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color((i + 0.5f * Bruit.Alea(i, n, 1)) / n, Bruit.Alea(i, n, 2), Bruit.Alea(i, n, 3), Bruit.Alea(i, n, 4))); }
        return mm;
    }

    static MultiMeshInstance3D Panache(Transform3D t, int n, float hauteur, float largeur, float pied, float derive, float duree, float opacite, Color bas, Color haut, Color braise, float portee = 0, float etale = 0, float dense = 1, bool loin = false)
    {
        var m = Mat(loin ? "colonne" : "panache"); m.RenderPriority = 5; m.SetShaderParameter("hauteur", hauteur); m.SetShaderParameter("largeur", largeur); m.SetShaderParameter("pied", pied); m.SetShaderParameter("derive", derive); m.SetShaderParameter("duree", duree);
        m.SetShaderParameter("opacite", opacite); m.SetShaderParameter("bas", bas); m.SetShaderParameter("haut", haut); m.SetShaderParameter("braise", braise); m.SetShaderParameter("etale", etale); m.SetShaderParameter("dense", dense);
        return new MultiMeshInstance3D { Multimesh = Essaim(n), MaterialOverride = m, Transform = t, VisibilityRangeEnd = portee, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-hauteur - etale - largeur, -2 - largeur, -hauteur - etale - largeur, 2 * (hauteur + etale + largeur), hauteur * 1.5f + 2 + 2 * largeur, 2 * (hauteur + etale + largeur)) };
    }

    static (MultiMeshInstance3D n, ShaderMaterial m) Gerbe(Transform3D t, int n, float haut, float ouverture, float taille, Color teinte, Color fin, float eclat, float rafale, float portee = 0)
    {
        var m = Mat("jet"); m.RenderPriority = 6; m.SetShaderParameter("haut", haut); m.SetShaderParameter("ouverture", ouverture); m.SetShaderParameter("taille", taille); m.SetShaderParameter("teinte", teinte); m.SetShaderParameter("fin", fin); m.SetShaderParameter("eclat", eclat); m.SetShaderParameter("rafale", rafale);
        return (new MultiMeshInstance3D { Multimesh = Essaim(n), MaterialOverride = m, Transform = t, VisibilityRangeEnd = portee, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-haut, -2, -haut, 2 * haut, haut * 1.4f + 2, 2 * haut) }, m);
    }

    // ---------- Ce que les dangers interrogent ----------

    /// <summary>Cimes qui attirent la foudre, à moins de « rayon » mètres (coordonnées de la planète).</summary>
    public void Cimes(Vector3 p, float rayon, List<Vector3> dans)
    {
        foreach (var q in _actives) { if (q.Semis == null || q.Dist > rayon + 60f) continue; foreach (var c in q.Semis.Cimes) if (c.DistanceSquaredTo(p) < rayon * rayon) dans.Add(c); }
    }

    /// <summary>Sources de lumière voisines : lave et grands cristaux (position, couleur, portée).</summary>
    public void Foyers(Vector3 p, float rayon, List<(Vector3 p, Color c, float portee)> dans)
    {
        foreach (var q in _actives) { if (q.Semis == null || q.Dist > rayon + 60f) continue; foreach (var (c, col) in q.Semis.Foyers) if (c.DistanceSquaredTo(p) < rayon * rayon) dans.Add((c, col, 15f)); }
        var d = p.Normalized(); var feu = new Color(1f, 0.42f, 0.14f);
        foreach (var c in P.Contrees)
        {
            if (c.Zone != Zone.Feu || !c.Proche(d)) continue;
            foreach (var n in c.Nappes)
            {
                // Le point de la rive le plus proche de la bête, ramené un peu au-dessus de la lave.
                var v = n.Plan.Vers(d); float l = v.Length(); var u = l < 0.1f ? Vector2.Right : v / l; float r = Mathf.Min(l, n.Rive(u.X, u.Y) * 0.7f); var q = n.Plan.De(u * r) * (_r + n.Niveau + 2.4f);
                if (q.DistanceTo(p) < rayon) dans.Add((q, feu, 19f + n.Rayon * 0.5f));
            }
            foreach (var co in c.Coulees)
            {
                var v = co.Plan.Vers(d); int m = 0; for (int i = 1; i < co.P.Count; i++) if (co.P[i].DistanceSquaredTo(v) < co.P[m].DistanceSquaredTo(v)) m = i;
                var q = co.Plan.De(co.P[m]) * (_r + co.S[m] + 2.4f); if (q.DistanceTo(p) < rayon) dans.Add((q, feu, 19f));
            }
        }
    }
}
