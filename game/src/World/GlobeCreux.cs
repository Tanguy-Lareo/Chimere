using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// Les montagnes creuses dans la scène : leurs tronçons se chargent à l'approche, comme les parcelles. Le sol a deux étages,
/// dehors et dedans ; la hauteur d'où l'on demande dit lequel. Hors des galeries, tout répond comme avant.
/// </summary>
public partial class Globe
{
    const float PorteeCreux = 240f, PorteeBouche = 330f;
    class Troncon { public int I, J; public bool Bouche, EnCours, Pret; public MeshInstance3D Roche, Terre, Spores; public StaticBody3D Corps; public Vector2 Milieu; }
    class Antre { public Massif M; public Entrailles E; public bool EnCours; public List<Troncon> T = new(); public Dictionary<Entree, MeshInstance3D> Rideaux = new(); public MeshInstance3D Lac; }
    List<Antre> _antres; int _taille; Material _creux, _spores;
    readonly OmniLight3D[] _lampes = new OmniLight3D[4];

    /// <summary>Tronçons posés, tronçons en attente (essais).</summary>
    public (int poses, int attente) Creux => _antres == null ? (0, 0) : (_antres.Sum(a => a.T.Count(t => t.Pret)), _taille);
    public Entrailles EntraillesDe(Massif m) => _antres?.FirstOrDefault(a => a.M == m)?.E;

    void PrepareAntre(Antre a, Entrailles e)
    {
        a.E = e; a.EnCours = false;
        foreach (var (i, j, b) in e.Troncons) a.T.Add(new Troncon { I = i, J = j, Bouche = b, Milieu = new Vector2((i + 0.5f) * Entrailles.Cote, (j + 0.5f) * Entrailles.Cote) });
    }

    bool Voulu(Troncon t, Vector2 q, float marge = 1f) => q.DistanceTo(t.Milieu) < (t.Bouche ? PorteeBouche : PorteeCreux) * marge;

    void SuitCreux(bool tout)
    {
        if (P.Massifs.Count == 0) return;
        _antres ??= P.Massifs.Select(m => new Antre { M = m }).ToList(); _creux ??= Mat("creux");
        var haut = _inv * Vector3.Up; var cam = tout ? null : GetViewport()?.GetCamera3D(); bool dessous = cam != null ? Dedans(cam.GlobalPosition) > 0.55f : Dedans(Vector3.Zero) > 0.55f;
        foreach (var a in _antres)
        {
            float d = a.M.Plan.Dir.DistanceTo(haut) * _r;
            if (d > a.M.A + PorteeBouche * 1.2f) { if (a.T.Any(t => t.Pret)) foreach (var t in a.T) Retire(t); continue; }
            if (a.E == null)
            {
                if (tout) PrepareAntre(a, new Entrailles(P, a.M));
                else if (!a.EnCours) { a.EnCours = true; Task.Run(() => { try { var e = new Entrailles(P, a.M); _faits.Enqueue(() => PrepareAntre(a, e)); } catch (Exception x) { _faits.Enqueue(() => GD.PushError($"montagne creuse : {x}")); } }); }
                if (a.E == null) continue;
            }
            var q = a.M.Plan.Vers(haut); if (a.Lac == null && a.M.LacR > 0) a.Lac = Nappe(a); if (a.Lac != null) { a.Lac.Visible = dessous; if (dessous) ((ShaderMaterial)a.Lac.MaterialOverride).SetShaderParameter("onde", new Vector4(Onde.X, Onde.Y, Onde.Z, OndeF)); }
            // Du dehors, on voit un peu de la galerie par la bouche la plus proche ; de loin, un rideau noir suffit. Du fond aussi : le jour ne perce qu'en approchant.
            var pres = a.M.Entrees.MinBy(e => e.P.DistanceTo(q)); var seuil = pres.G.P[Mathf.Min(pres.Fleur + 4, pres.G.P.Count - 1)]; float porte = pres.P.DistanceTo(q);
            foreach (var e in a.M.Entrees) { if (!a.Rideaux.TryGetValue(e, out var ri)) a.Rideaux[e] = ri = Rideau(a.M, e); ri.Visible = Clos || e.P.DistanceTo(q) > 28f; }
            if (tout)
            {
                var l = a.T.Where(t => !t.Pret && !t.EnCours && Voulu(t, q)).ToArray(); var faits = new Entrailles.Piece[l.Length];
                Parallel.For(0, l.Length, i => faits[i] = a.E.Taille(l[i].I, l[i].J)); for (int i = 0; i < l.Length; i++) Pose(a, l[i], faits[i]);
            }
            foreach (var t in a.T.OrderBy(t => t.Pret ? 1e9f : q.DistanceSquaredTo(t.Milieu)))
            {
                if (t.Pret)
                {
                    if (!Voulu(t, q, 1.15f)) { Retire(t); continue; }
                    // Du dehors, on ne montre que les bouches ; du dedans, ce qui est à portée de vue.
                    bool vu = t.Roche != null && (dessous || t.Bouche || porte < 45f || porte < 95f && seuil.DistanceTo(t.Milieu) < 64f); if (t.Roche != null && t.Roche.Visible != vu) { t.Roche.Visible = vu; if (t.Spores != null) t.Spores.Visible = vu; }
                    if (t.Terre != null) { var om = Ombre(q.DistanceTo(t.Milieu) < 130f); if (t.Terre.CastShadow != om) t.Terre.CastShadow = om; }
                    continue;
                }
                if (t.EnCours || _taille >= 2 || !Voulu(t, q)) continue;
                t.EnCours = true; _taille++;
                Task.Run(() =>
                {
                    try { var p = a.E.Taille(t.I, t.J); _faits.Enqueue(() => { t.EnCours = false; _taille--; if (!_fini) Pose(a, t, p); }); }
                    catch (Exception x) { _faits.Enqueue(() => { t.EnCours = false; _taille--; GD.PushError($"tronçon {t.I}/{t.J} : {x}"); }); }
                });
            }
        }
        Lampes(haut); Ferme(cam, tout);
    }

    /// <summary>Au fond, sans vue sur aucune bouche, le dehors n'est plus dessiné.</summary>
    public bool Clos { get; private set; }
    void Ferme(Camera3D cam, bool tout)
    {
        bool clos = false;
        if (cam != null && Lis(cam.GlobalPosition, out var q, out var c, out _, out _) is { } m && c.W > -1f && c.S > 20f && _antres.FirstOrDefault(a => a.M == m)?.E is { } e)
        { clos = true; foreach (var o in m.Entrees) if (o.P.DistanceTo(q) < 52f) for (int i = 1; i <= o.Fleur + 2 && clos; i += 2) for (int k = -1; k <= 1 && clos; k++) if (e.EnVue(q, o.G.P[i] + o.U.Orthogonal() * k * o.G.L[i] * 0.62f)) clos = false; }
        if (clos == Clos && !tout) { if (clos) foreach (var p in _actives) Cache(p, true); return; }
        Clos = clos; foreach (var p in _actives) Cache(p, clos); if (_eau != null) _eau.Visible = !clos; foreach (var l in _lieux) if (l.N != null) l.N.Visible = !clos;
    }
    static void Cache(Parcelle p, bool oui) { if (p.Sol != null && p.Sol.Visible == oui) p.Sol.Visible = !oui; if (p.Grands != null && p.Grands.Visible == oui) p.Grands.Visible = !oui; if (p.Petits != null && p.Petits.Visible == oui) p.Petits.Visible = !oui; }

    void Pose(Antre a, Troncon t, Entrailles.Piece p)
    {
        t.Pret = true;
        if (p.V.Count > 0) { t.Roche = new MeshInstance3D { Name = "Creux", Mesh = p.Maillage(_creux), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(t.Roche); }
        if (p.SV.Count > 0) { t.Spores = new MeshInstance3D { Name = "Spores", Mesh = p.Poussiere(_spores ??= Mat("spores")), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 12f, VisibilityRangeEnd = 60f }; AddChild(t.Spores); }
        if (p.Terre.V.Count > 0) { t.Terre = new MeshInstance3D { Name = "Porche", Mesh = p.Terre.Maillage(_solide) }; AddChild(t.Terre); }
        if (p.Corps.Count == 0) return;
        t.Corps = new StaticBody3D { Name = "Roche", CollisionLayer = 1, CollisionMask = 0 }; t.Corps.AddToGroup("creux");
        t.Corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = p.Corps.ToArray(), BackfaceCollision = true } }); AddChild(t.Corps);
    }

    MeshInstance3D Rideau(Massif m, Entree e)
    {
        int i = Mathf.Min(e.Fleur + 2, e.G.P.Count - 2); var u = (e.G.P[i + 1] - e.G.P[i]).Normalized(); float h = e.G.H[i] * 1.5f, l = e.G.L[i] * 2.8f; var d = m.Plan.De(e.G.P[i]); var z = (m.Plan.X * -u.X + m.Plan.Z * -u.Y).Normalized();
        var o = new MeshInstance3D { Name = "Rideau", Mesh = new QuadMesh { Size = new Vector2(l, h), Material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.012f, 0.016f, 0.02f), CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true, DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 28f, DistanceFadeMaxDistance = 48f } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = PorteeBouche };
        z = (z - d * z.Dot(d)).Normalized(); o.Transform = new Transform3D(new Basis(d.Cross(z), d, z), d * (_r + e.G.F[i] + h * 0.42f)); AddChild(o); return o;
    }

    /// <summary>Le lac noir, au niveau de la mer ; sa matière connaît les foyers qui s'y reflètent.</summary>
    MeshInstance3D Nappe(Antre a)
    {
        var m = a.M; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int n = 32, k = 5; Vector3 P(int i, int j) => m.Plan.De(m.Lac + Vector2.FromAngle(i * Mathf.Tau / n) * (m.LacR * 1.25f * j / k)) * (_r + 0.02f);
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) { Vector3 A = P(i, j), B = P(i + 1, j), C = P(i, j + 1), D = P(i + 1, j + 1); foreach (var v in j == 0 ? new[] { A, C, D } : new[] { A, C, D, A, D, B }) { st.SetNormal(v.Normalized()); st.AddVertex(v); } }
        var mat = Mat("lac"); var f = a.E.Foyers.Where(f => new Vector2(f.P.X, f.P.Z).DistanceTo(m.Lac) < m.LacR + 16f).OrderByDescending(f => f.Force * f.Portee / (4f + new Vector2(f.P.X, f.P.Z).DistanceTo(m.Lac))).Take(10).ToList();
        var pos = new Godot.Collections.Array(); var te = new Godot.Collections.Array(); for (int i = 0; i < 10; i++) { if (i >= f.Count) { pos.Add(Vector4.Zero); te.Add(Vector4.Zero); continue; } var p = m.Plan.De(new Vector2(f[i].P.X, f[i].P.Z)) * (_r + f[i].P.Y); pos.Add(new Vector4(p.X, p.Y, p.Z, f[i].Portee)); te.Add(new Vector4(f[i].Teinte.R, f[i].Teinte.G, f[i].Teinte.B, f[i].Force)); }
        mat.SetShaderParameter("foyers", pos); mat.SetShaderParameter("teintes", te); var o = new MeshInstance3D { Name = "Lac", Mesh = st.Commit(), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(o); return o;
    }

    static void Retire(Troncon t)
    {
        t.Roche?.QueueFree(); t.Spores?.QueueFree(); t.Terre?.QueueFree(); t.Corps?.QueueFree(); t.Roche = t.Terre = t.Spores = null; t.Corps = null; t.Pret = false;
    }

    /// <summary>Quatre vraies lampes suivent les foyers les plus proches de la bête, pour elle seule : la roche a sa lumière cuite.</summary>
    void Lampes(Vector3 haut)
    {
        var a = _antres.FirstOrDefault(a => a.E != null && a.M.Plan.Dir.DistanceTo(haut) * _r < a.M.A * 1.2f); var q = a?.M.Plan.Vers(haut) ?? Vector2.Zero;
        var l = a == null || Dedans(Vector3.Zero) < 0.05f ? new List<(Foyer f, float d)>() : a.E.Foyers.Select(f => (f, d: new Vector2(f.P.X, f.P.Z).DistanceTo(q))).Where(x => x.d < 22f && a.E.EnVue(q, new Vector2(x.f.P.X, x.f.P.Z))).OrderBy(x => x.d).Take(5).ToList();
        for (int i = 0; i < 4; i++)
        {
            if (i >= l.Count) { if (_lampes[i] != null) _lampes[i].Visible = false; continue; }
            var o = _lampes[i]; if (o == null) { o = _lampes[i] = new OmniLight3D { ShadowEnabled = false, LightSpecular = 0.15f, OmniAttenuation = 1.1f }; AddChild(o); }
            // La cinquième en partant dit où la dernière doit s'éteindre : aucune ne saute.
            float borne = l.Count > 4 ? l[4].d : 22f, k = Mathf.Clamp((borne - l[i].d) / 4f, 0, 1); var (f, _) = l[i];
            o.Visible = k > 0.01f; o.Position = a.M.Plan.De(new Vector2(f.P.X, f.P.Z)) * (_r + f.P.Y + 0.6f); o.OmniRange = f.Portee * 1.1f; o.LightColor = f.Teinte.Lerp(Colors.White, 0.15f); o.LightEnergy = 2.1f * f.Force * k * Vie(o.Position, haut);
        }
    }

    /// <summary>Réglés par <see cref="Profondeurs"/> : l'effroi des lueurs, et la nuit qui marche.</summary>
    internal float OndeF; internal Vector3 Onde; internal float Peur, NuitR; internal Vector3 NuitP;
    float Vie(Vector3 p, Vector3 haut) => (1f - 0.8f * Peur * Bruit.Lisse(12f, 4f, p.DistanceTo(haut * (p.Length())))) * (NuitR < 0.5f ? 1f : 0.05f + 0.95f * Bruit.Lisse(NuitR - 5f, NuitR + 2f, p.DistanceTo(NuitP)));

    /// <summary>Un foyer éclaire-t-il à moins de tant de mètres ? Les yeux n'aiment que le noir.</summary>
    public bool LueurPres(Vector3 scene, float rayon) { var m = Antre_(scene + Vector3.Up * 0.5f, out var q, out var e); return m != null && e.Foyers.Any(f => new Vector2(f.P.X, f.P.Z).DistanceTo(q) < rayon); }

    // ---------- Le sol à deux étages ----------

    /// <summary>Altitude (selon Y) du point du sol qui se trouve à la verticale, sur l'étage de y.</summary>
    public override float HeightAt(float x, float z, float y)
    {
        var d0 = Dir(x, z); var m = P.MassifPres(d0, out _); if (m == null) return HeightAt(x, z);
        float alt = new Vector3(x, y + _r, z).Length() - _r, h = 0;
        for (int i = 0; i < 6; i++)
        {
            var p = new Vector3(x, h + _r, z); float l = p.Length(), e = l - _r - P.Altitude(_inv * (p / l), alt);
            h -= e * l / p.Y; if (Mathf.Abs(e) < 5e-4f) break;
        }
        return h;
    }

    Massif Lis(Vector3 p, out Vector2 q, out Coupe c, out Vector3 d, out float alt)
    {
        q = default; c = default; d = default; alt = 0; if (P.Massifs.Count == 0) return null;
        var v = VersPlanete(p); float l = v.Length(); d = v / l; alt = l - _r; return P.Dedans(d, alt, out q, out c);
    }

    public override float Plafond(float x, float z, float y)
    {
        var m = Lis(new Vector3(x, y, z), out _, out var c, out var d, out float alt); if (m == null || c.W <= 0) return base.Plafond(x, z, y);
        return y + P.Voute(d, alt) - alt;
    }

    public override float Dedans(Vector3 p)
    {
        var m = Lis(p, out _, out var c, out _, out float alt); if (m == null || c.W < -1.5f || alt > c.Voute + 2f) return 0;
        return Bruit.Lisse(1.5f, 16f, c.S);
    }

    /// <summary>Un pied de géant, ou la chose, à moins de r mètres ? Les bêtes n'ont pas de corps physique : elles en font le tour d'elles-mêmes.</summary>
    public bool Pied(Vector3 p, float r) { var m = Antre_(p, out var q, out var e); if (m != null) foreach (var (o, l) in e.Pieds) if (q.DistanceTo(o) < l + r) return true; return false; }

    public override bool Boyau(Vector3 p, out Passage b)
    {
        b = default; var m = Lis(p, out var q, out var c, out var d, out _); if (m == null) return false;
        const float e = 0.5f; m.Lit(q + new Vector2(e, 0), out var cx); m.Lit(q - new Vector2(e, 0), out var cx2); m.Lit(q + new Vector2(0, e), out var cz); m.Lit(q - new Vector2(0, e), out var cz2);
        var g = new Vector2(cx.W - cx2.W, cz.W - cz2.W); g = g.LengthSquared() > 1e-6f ? g.Normalized() : Vector2.Zero;
        var v = _q * (m.Plan.X * g.X + m.Plan.Z * g.Y); v.Y = 0; b = new Passage { Paroi = c.W, Large = c.R, Haut = c.H, Profond = c.S, Dedans = v.LengthSquared() > 1e-6f ? v.Normalized() : Vector3.Zero };
        return true;
    }

    public override bool Separe(Vector3 a, Vector3 b)
    {
        if (P.Massifs.Count == 0) return false; bool ia = Lis(a, out _, out var ca, out _, out _) != null && ca.W > 0, ib = Lis(b, out _, out var cb, out _, out _) != null && cb.W > 0;
        return ia != ib && !(ia ? ca.S < 12f : cb.S < 12f);
    }
}
