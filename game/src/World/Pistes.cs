using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Une bête qui a soif ou faim n'a pas de flèche pour la guider : elle a le monde. Quand la soif monte, on remarque les traces de
/// toutes les bêtes qui vont boire, qui se rejoignent à mesure qu'on approche ; au-dessus de l'eau, une nuée d'insectes et des
/// oiseaux noirs. À l'arrêt, elle flaire : pendant quelques secondes, l'odeur de l'eau, du sang ou d'un fruit rampe jusqu'à elle.
/// Les réglages sont dans Core/Rythme.cs.
/// </summary>
public partial class Pistes : Node
{
    /// <summary>Le chemin qu'une bête à pattes prendrait jusqu'à l'eau douce : points unitaires de la planète, du départ à la rive.</summary>
    public class Chemin
    {
        public List<Vector3> Pts = new(); public readonly List<List<Vector3>> Autres = new(); public Vector3 But; public float Long; public Flair Quoi;
        public Transform3D[] Pas; public Color[] Sorte;
    }

    public enum Flair { Rien, Eau, Sang, Fruit, Poisson, Herbe, Vase }

    /// <summary>L'eau que les traces indiquent, ou rien.</summary>
    public Chemin Eau { get; private set; }
    /// <summary>Visibilité des traces, de 0 à 1.</summary>
    public float Traces { get; private set; }
    /// <summary>Ce que la bête est en train de flairer.</summary>
    public Flair Odeur { get; private set; }
    /// <summary>Direction de l'odeur, sur la planète.</summary>
    public Vector3 Source { get; private set; }
    public bool Active = true;
    /// <summary>Le conseil dit de boire avant un long trajet : les traces se montrent sans attendre la soif.</summary>
    public bool Voulue;

    Monde _m; Globe _g; Joueur _j; volatile Chemin _trouve; volatile bool _cherche; bool _rien, _fini, _dit; Vector3 _dici; float _tCherche, _t, _arret, _repos, _tOdeur = 99f, _nuees, _vautours; Vector3? _charogne;
    MultiMeshInstance3D _pas; MeshInstance3D _nuee, _oiseaux, _charognards, _filets; ShaderMaterial _mPas, _mNuee, _mOiseaux, _mCharognards, _mFilets; readonly Vector4[] _foulees = new Vector4[14]; readonly Random _r = new(311);

    static ShaderMaterial Mat(string n) => new() { Shader = GD.Load<Shader>($"res://shaders/{n}.gdshader") };

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; _j = m.Joueur; _mPas = Mat("traces"); _mNuee = Mat("nuee"); _mOiseaux = Mat("ronde"); _mCharognards = Mat("ronde"); _mFilets = Mat("odeur"); _mCharognards.SetShaderParameter("haut", 15f); _mCharognards.SetShaderParameter("rayon", 7f);
        _pas = new MultiMeshInstance3D { Name = "Traces", Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _g.AddChild(_pas);
        var boite = new Aabb(new Vector3(-30, 0, -30), new Vector3(60, 60, 60));
        MeshInstance3D Pose(string nom, Mesh f, Material mat) { var n = new MeshInstance3D { Name = nom, Mesh = f, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = boite }; _g.AddChild(n); return n; }
        _nuee = Pose("Nuee", Grains(620), _mNuee); _oiseaux = Pose("Oiseaux", Vol(8), _mOiseaux); _charognards = Pose("Charognards", Vol(6), _mCharognards);
        _filets = new MeshInstance3D { Name = "Odeur", MaterialOverride = _mFilets, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _g.AddChild(_filets);
    }

    public override void _ExitTree() => _fini = true;

    // ---------- À chaque image ----------

    public override void _Process(double delta)
    {
        if (_m?.Survie is not { } s) return; float dt = (float)delta; var p = _j.GlobalPosition; var ici = _g.Ici(p); bool dessous = _g.Dedans(p + Vector3.Up * 0.3f) > 0.3f, vit = Active && !s.Mort && !dessous;
        if (_trouve is { } c) { _trouve = null; Pose(c); }
        float soif = _j.Aquatique ? 1f : s.Soif / s.SoifMax, faim = s.Faim / s.FaimMax; bool sec = !s.Sobre && Biomes.De(_g.P.ZoneAt(ici))?.Soif > 1.1f, veut = vit && !_j.Aquatique, piste = veut && soif < (sec || Voulue ? Rythme.SoifSec : Rythme.SoifTraces), cherche = veut && soif < (Voulue ? Rythme.SoifSec : SoifVue);
        if (piste && !_cherche && (_tCherche -= dt) <= 0) { _tCherche = 1f; if ((!_rien || ici.DistanceTo(_dici) * _g.P.Rayon > (Eau == null ? 60f : 20f)) && (Eau == null || Ecart(Eau, ici) > Rythme.PisteLoin || Traces < 0.02f && ici.DistanceTo(_dici) * _g.P.Rayon > 60f)) Lance(ici); }   // tant que les traces ne se montrent pas, l'eau la plus proche se relit en chemin
        // Bue, l'eau ne se remarque plus ; les traces s'effacent.
        Traces = Mathf.MoveToward(Traces, Eau != null && vit && (cherche || Traces > 0.02f && soif < 0.85f) ? 1f : 0f, dt * 0.4f); _pas.Visible = Traces > 0.01f; _mPas.SetShaderParameter("force", Traces);
        _nuees = Mathf.MoveToward(_nuees, Eau != null && vit && (cherche || soif < 0.85f) ? 1f : 0f, dt * 0.25f); _nuee.Visible = _oiseaux.Visible = _nuees > 0.01f; _mNuee.SetShaderParameter("force", _nuees); _mOiseaux.SetShaderParameter("force", _nuees);
        if (Traces >= 1f && !_dit && Eau != null) { _dit = true; if (cherche) _m.Hud.Note("Des traces fraîches. Toutes vont du même côté."); }
        if ((_t -= dt) <= 0) { _t = 0.25f; Couche(p); Charogne(p, vit && faim < 0.6f && s.Mangeables.Contains("proie")); }
        _vautours = Mathf.MoveToward(_vautours, _charogne != null ? 1f : 0f, dt * 0.4f); _charognards.Visible = _vautours > 0.01f; _mCharognards.SetShaderParameter("force", _vautours);
        Affame(ici, faim, vit, dt); Flaire(ici, soif, faim, vit, dt);
    }

    /// <summary>Où en est la recherche, pour les essais.</summary>
    public string Etat(Vector3 ici) => $"{(_cherche ? "cherche encore" : _rien ? "rien trouvé" : "trouvé")}, {(Eau == null ? "aucune piste" : $"piste à {Ecart(Eau, ici):0} m d'ici")}, visible à {Traces:0.0}";

    float Ecart(Chemin c, Vector3 ici) { float m = 9f; foreach (var q in c.Pts) m = Mathf.Min(m, q.DistanceTo(ici)); return m * _g.P.Rayon; }

    void Lance(Vector3 ici)
    {
        _cherche = true; _dici = ici; var p = _g.P; bool vole = _j.Aisance >= 1f; int graine = _r.Next(); var durs = Durs(_g, ici);
        Task.Run(() =>
        {
            Chemin c = null; try { c = Trouve(p, ici, vole, graine, durs); } catch (Exception e) { GD.PushError("pistes : " + e); }
            if (!_fini) { _rien = c == null; if (c != null) _trouve = c; } _cherche = false;
        });
    }

    /// <summary>Ce qui se contourne autour d'ici : troncs, rochers, et les lieux, à travers lesquels les bêtes ne vont pas boire.</summary>
    public static List<(Vector3 p, float r)> Durs(Globe g, Vector3 ici)
    {
        var p = g.P; var durs = g.Encombrement(); foreach (var l in p.Lieux) if (!l.Marin && l.Fond == null && l.Merveille == null && l.Dir.DistanceTo(ici) * p.Rayon < Rythme.PorteeEau + 40f) durs.Add((l.Dir * p.Rayon, l.Emprise * 0.85f)); return durs;
    }

    void Pose(Chemin c)
    {
        Eau = c; Traces = 0; _dit = false;
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One, Orientation = PlaneMesh.OrientationEnum.Y, Material = _mPas }, InstanceCount = c.Pas.Length };
        for (int i = 0; i < c.Pas.Length; i++) { mm.SetInstanceTransform(i, c.Pas[i]); mm.SetInstanceCustomData(i, c.Sorte[i]); }
        _pas.Multimesh = mm; var t = new Transform3D(Planete.Base(c.But), c.But * _g.P.Rayon); _nuee.Transform = _oiseaux.Transform = t;
    }

    /// <summary>L'herbe est couchée là où tant de bêtes sont passées : sans cela, la piste resterait cachée dessous.</summary>
    void Couche(Vector3 p)
    {
        if (Traces < 0.05f || Eau == null) { _g.Foule(1, _foulees, 0); return; }
        var ici = _g.Ici(p); float r = _g.P.Rayon; int n = 0; Vector3 avant = Vector3.Zero;
        foreach (var l in Eau.Autres.Prepend(Eau.Pts)) foreach (var q in l) { if (n >= _foulees.Length) break; if (q.DistanceTo(ici) * r > 22f || avant != Vector3.Zero && q.DistanceTo(avant) * r < 1.5f) continue; avant = q; var x = _g.VersScene(q * (r + _g.P.Altitude(q))); _foulees[n++] = new Vector4(x.X, x.Y, x.Z, 0.95f * Traces); }
        _g.Foule(1, _foulees, n);
    }

    /// <summary>Des charognards tournent sur la carcasse la plus proche : qui mange de la chair sait ce que cela veut dire.</summary>
    void Charogne(Vector3 p, bool veut)
    {
        var s = !veut || _m.Sauvages == null ? null : _m.Sauvages.Betes.Where(b => !b.Vivante && b.Viande > 0 && !b.Marine && !b.Dessous).OrderBy(b => b.Pos.DistanceTo(p)).FirstOrDefault(); if (s == null) { _charogne = null; return; }
        _charogne = s.Pos; var d = _g.Ici(s.Pos); _charognards.Transform = new Transform3D(Planete.Base(d), _g.VersPlanete(s.Pos));
    }

    // ---------- Flairer ----------

    void Flaire(Vector3 ici, float soif, float faim, bool vit, float dt)
    {
        _tOdeur += dt; _repos -= dt; bool arret = vit && _j.VitesseSol < 0.25f && !_j.EnVol; _arret = arret ? _arret + dt : 0;
        if (_tOdeur < Rythme.OdeurDuree) { float f = Mathf.Min(Bruit.Lisse(0f, 0.8f, _tOdeur), Bruit.Lisse(Rythme.OdeurDuree, Rythme.OdeurDuree - 1.6f, _tOdeur)); _mFilets.SetShaderParameter("force", f); _mFilets.SetShaderParameter("age", _tOdeur); return; }
        if (Odeur != Flair.Rien) { Odeur = Flair.Rien; _filets.Visible = false; }
        if (_arret < Rythme.OdeurArret || _repos > 0) return;
        string offre = _m.Survie.Invite; bool aSoif = soif < Mathf.Max(Rythme.SoifOdeur, SoifSeuil + 0.05f) && !offre.Contains("boire"), aFaim = faim < Mathf.Max(Rythme.FaimOdeur, FaimSeuil + 0.05f) && !offre.StartsWith("E ");   // ce qu'elle a sous le nez, elle n'a pas à le chercher
         if (!aSoif && !aFaim) return;
        List<Vector3> l = null; var quoi = Flair.Rien;
        if (aSoif && (!aFaim || !FaimPresse(soif, faim)) && Eau != null) { quoi = Flair.Eau; l = Suite(Eau, ici); }
        else if (aFaim && !Vain(ici) && Repas(ici) is { } r)
        {
            // À pattes, l'odeur suit le chemin qu'elle peut prendre : droit devant, elle menait parfois au pied d'une paroi.
            if (_j.Aisance < 1f && !_j.Aquatique) { if (_approche is not { } a || a.Pts[0].DistanceTo(ici) * _g.P.Rayon > 2f) { Approche(ici); return; } _approche = null; quoi = a.Quoi; l = Suite(a, ici); Source = a.But; }
            else { quoi = r.quoi; int n = 24; float loin = Mathf.Min(34f, ici.DistanceTo(r.d) * _g.P.Rayon), u = loin / Mathf.Max(0.5f, ici.DistanceTo(r.d) * _g.P.Rayon); l = Enumerable.Range(0, n + 1).Select(i => ici.Slerp(r.d, u * i / n).Normalized()).ToList(); Source = r.d; }
        }
        else if (aFaim && Vivres != null) { quoi = Vivres.Quoi; l = Suite(Vivres, ici); Source = Vivres.But; }
        else if (aSoif && Eau != null) { quoi = Flair.Eau; l = Suite(Eau, ici); }
        if (l == null || l.Count < 3) { _repos = 1f; return; }
        if (quoi == Flair.Eau) Source = Eau.But; Odeur = quoi; _tOdeur = 0; _repos = Rythme.OdeurDuree + Rythme.OdeurRepos; Tisse(l, quoi);
    }

    /// <summary>De la bête au chemin de l'eau ou de la nourriture, puis trente mètres de ce chemin.</summary>
    List<Vector3> Suite(Chemin c, Vector3 ici)
    {
        var p = c.Pts; float r = _g.P.Rayon; int k = 0; float m = 9f; for (int i = 0; i < p.Count; i++) if (p[i].DistanceTo(ici) is var d && d < m) { m = d; k = i; }
        var l = new List<Vector3> { ici }; float fait = 0; for (int i = Mathf.Min(k + 2, p.Count - 1); i < p.Count && fait < 34f; i++) { fait += p[i].DistanceTo(l[^1]) * r; if (p[i].DistanceTo(l[^1]) * r > 0.4f) l.Add(p[i]); }
        // Trois points au moins, à pas réguliers.
        var f = new List<Vector3>(); for (int i = 0; i + 1 < l.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(l[i].DistanceTo(l[i + 1]) * r / 1.4f)); for (int q = 0; q < n; q++) f.Add(l[i].Slerp(l[i + 1], q / (float)n).Normalized()); } if (l.Count > 1) f.Add(l[^1]); return f;
    }

    /// <summary>Ce que cette bouche peut manger de plus proche, et à quoi cela sent.</summary>
    public (Vector3 d, Flair quoi)? Repas(Vector3 ici) { var l = Mets(); return l.Count > 0 ? (_g.Ici(l[0].x), l[0].quoi) : null; }

    /// <summary>Tout ce que cette bouche peut manger à portée de flair, du plus tentant au moins tentant.</summary>
    List<(Vector3 x, Flair quoi, float d)> Mets()
    {
        var s = _m.Survie; var p = _j.GlobalPosition; bool vole = _j.Aisance >= 1f; var l = new List<(Vector3 x, Flair quoi, float d)>();
        void Vois(Vector3 x, Flair f, float poids) { float d = new Vector2(x.X - p.X, x.Z - p.Z).Length() * poids; if (d < Rythme.PorteeOdeurFaim) l.Add((x, f, d)); }
        foreach (var r in _g.Ressources) if (r.Present && s.Mangeables.Contains(r.Aliment)) { var x = r.Position; if (vole || x.Y - Mathf.Max(_g.HeightAt(x.X, x.Z), _g.Eau(x.X, x.Z)) < _j.Portee) Vois(x, Flair.Fruit, 1f); }
        if (_m.Faune != null) foreach (var a in _m.Faune.Betes) if (a.Absent <= 0 && !a.Dessous && s.Mangeables.Contains(a.Aliment)) Vois(a.Pos, a.Aliment == "poisson" ? Flair.Poisson : Flair.Sang, 1.3f);
        if (_m.Sauvages != null && s.Mangeables.Contains("proie")) foreach (var b in _m.Sauvages.Betes) if (!b.Vivante && b.Viande > 0 && b.Dessous == false) Vois(b.Pos, Flair.Sang, 0.5f);
        l.Sort((a, b) => a.d.CompareTo(b.d)); return l;
    }

    static Color Teinte(Flair f) => f switch { Flair.Eau => new(0.46f, 0.72f, 0.76f), Flair.Sang => new(0.52f, 0.10f, 0.07f), Flair.Fruit => new(0.74f, 0.58f, 0.22f), Flair.Herbe => new(0.20f, 0.42f, 0.10f), Flair.Vase => new(0.44f, 0.38f, 0.28f), _ => new(0.50f, 0.62f, 0.44f) };

    void Tisse(List<Vector3> l, Flair quoi)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); float R = _g.P.Rayon, total = 0; for (int i = 1; i < l.Count; i++) total += l[i].DistanceTo(l[i - 1]) * R; var p0 = _j.GlobalPosition; bool nage = _j.Plonge;
        float hBete = _g.VersPlanete(p0).Length();
        for (int k = 0; k < 5; k++)
        {
            float h = (float)_r.NextDouble(), haut = 0.16f + 0.17f * k, cote = (k - 2) * 0.38f, large = 0.17f + 0.16f * (float)_r.NextDouble(), x = 0; var pts = new List<Vector3>(); var xs = new List<float>();
            for (int i = 0; i < l.Count; i++)
            {
                if (i > 0) x += l[i].DistanceTo(l[i - 1]) * R; var d = l[i]; var av = (l[Mathf.Min(i + 1, l.Count - 1)] - l[Mathf.Max(i - 1, 0)]).Normalized(); var c = av.Cross(d).Normalized();
                float sol = nage ? hBete + 0.3f : R + Mathf.Max(0, _g.P.Altitude(d)), onde = Mathf.Sin(x * 0.35f + h * 9f) * 0.55f; pts.Add((d * R + c * (cote * (0.4f + x * 0.03f) + onde)).Normalized() * (sol + haut + 0.12f * Mathf.Sin(x * 0.5f + h * 5f))); xs.Add(x);
            }
            void S(int i, float y) { st.SetNormal((pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).Normalized()); st.SetUV(new Vector2(xs[i], y)); st.SetUV2(new Vector2(h, large)); st.AddVertex(pts[i]); }
            for (int i = 0; i + 1 < pts.Count; i++) { S(i, -1); S(i + 1, -1); S(i + 1, 1); S(i, -1); S(i + 1, 1); S(i, 1); }
        }
        _filets.Mesh = st.Commit(); var t = Teinte(quoi); _mFilets.SetShaderParameter("teinte", new Vector3(t.R, t.G, t.B)); _mFilets.SetShaderParameter("longueur", total); _mFilets.SetShaderParameter("force", 0f); _filets.Visible = true;
    }

    // ---------- Chercher l'eau, hors du fil principal ----------

    /// <summary>L'eau douce la plus proche à pied, et les pistes qui y mènent de partout. Rien si l'on n'en trouve pas dans la portée.</summary>
    public static Chemin Trouve(Planete p, Vector3 ici, bool vole, int graine, List<(Vector3 p, float r)> durs = null)
    {
        var c = Doux(p, ici, vole, graine, durs);
        // Prise entre des troncs serrés : elle y est entrée, elle en sortira ; on ne compte plus que ceux d'après.
        if (c == null && durs != null) { float R = p.Rayon; c = Doux(p, ici, vole, graine, durs.Where(o => o.r > 3f || o.p.Normalized().DistanceTo(ici) * R > 14f).ToList()) ?? Doux(p, ici, vole, graine, durs = durs.Where(o => o.p.Normalized().DistanceTo(ici) * R > 14f + o.r).ToList()); }
        // Un pas en dévers ou contre une pierre, entre deux points tâtés : on le contourne aussi, et l'on recommence, si le détour reste court.
        for (int k = 0; k < 3 && !vole && c != null && Juge(p, c, durs, out var faux) is var (a, b, d, _) && a + b + d > 0; k++) { var evite = new List<(Vector3 p, float r)>(durs ?? new()) { (faux * p.Rayon, 1.6f) }; if (Doux(p, ici, vole, graine, evite) is not { } autre || autre.Long > c.Long * 1.3f + 30f) break; c = autre; durs = evite; }
        if (vole || c is not { Long: > Rythme.PisteDetour }) return c;
        // Un si long détour en pente douce : une bête qui meurt de soif coupe plus raide, tant qu'elle ne glisse pas.
        var gene = new Gene(new Plan(ici, p.Rayon), durs); var l = Acces.Jusqu(p, ici, (d, h) => h < -0.10f && p.EauDouce(d), 5f, 30000, gene.En, Acces.BrasSur); if (l is not { Count: > 1 }) return c;
        var r = new Chemin { But = l[^1], Pts = l }; for (int k = 1; k < l.Count; k++) r.Long += l[k].DistanceTo(l[k - 1]) * p.Rayon; if (r.Long > c.Long * 0.8f || Juge(p, r, durs) is var (ra, de, ge, _) && ra + de + ge > 0) return c; Empreint(p, r, new Random(graine)); return r;
    }

    static Chemin Doux(Planete p, Vector3 ici, bool vole, int graine, List<(Vector3 p, float r)> durs)
    {
        // De près d'abord, au plus fin ; puis de plus loin ; perchée sur un plateau, la bête finit par en dévaler le bord.
        var pl = new Plan(ici, p.Rayon); var gene = new Gene(pl, durs); var l = Marche(p, pl, gene, Vector2.Zero, 7f, 300f, vole, true) ?? Marche(p, pl, gene, Vector2.Zero, 10f, 620f, vole, true) ?? Marche(p, pl, gene, Vector2.Zero, 18f, Rythme.PorteeEau, vole, true)
            ?? Marche(p, pl, gene, Vector2.Zero, 10f, 620f, vole, true, true) ?? Marche(p, pl, gene, Vector2.Zero, 4f, 420f, vole, true, true)
            ?? Marche(p, pl, gene, Vector2.Zero, 2.3f, 170f, vole, true, true);   // une berge haute, où l'on ne descend qu'entre deux pierres
        if (l == null)
        {
            // Sur une île, rien ne mène à l'eau douce à pied : le chemin passe à la nage, par les bras d'eau les plus courts.
            bool Douce(Vector3 d, float h) => h < -0.10f && p.EauDouce(d);
            if (vole || (Acces.Jusqu(p, ici, Douce, 6f, 40000, gene.En) ?? Acces.Jusqu(p, ici, Douce, 3f, 40000, gene.En) ?? Acces.Jusqu(p, ici, Douce, 6f, 40000)) is not { Count: > 1 } gue) return null;
            var i = new Chemin { But = gue[^1], Pts = gue }; for (int k = 1; k < gue.Count; k++) i.Long += gue[k].DistanceTo(gue[k - 1]) * p.Rayon; if (i.Long > Rythme.PorteeEau) return null; Empreint(p, i, new Random(graine)); return i;
        }
        var but = l[0][^1]; if (l[0].Count > 1) { var a = l[0][^2]; for (int i = 1; i <= 24; i++) { var q = a.Lerp(l[0][^1], i / 24f); if (p.Altitude(pl.De(q)) < -0.02f) { but = q; break; } } l[0][^1] = but; }
        var c = new Chemin { But = pl.De(but), Pts = Courbe(l[0], p, pl, gene, vole).Select(pl.De).ToList() }; for (int i = 1; i < c.Pts.Count; i++) c.Long += c.Pts[i].DistanceTo(c.Pts[i - 1]) * p.Rayon;
        // D'où viennent les autres : cinq pistes parties d'ailleurs, qui se fondent en approchant.
        var arrive = l[0].Count > 1 ? (l[0][Mathf.Max(0, l[0].Count - 6)] - but).Angle() : 0f; var r = new Random(graine);
        if (l[0].Count > 1 && Marche(p, pl, gene, l[0][^2], 7f, 125f, false, false) is { } autres) foreach (var g in autres.Where(o => o.Count > 7).OrderBy(_ => r.Next()).GroupBy(o => Mathf.RoundToInt(Mathf.AngleDifference(arrive, (o[^1] - but).Angle()) / 0.9f)).Where(g => g.Key != 0).Take(5)) { var o = g.OrderByDescending(x => x.Count).First(); o.Reverse(); o.Add(but); c.Autres.Add(Courbe(o, p, pl, gene, false).Select(pl.De).ToList()); }
        Empreint(p, c, r); return c;
    }

    /// <summary>Ce qui clocherait pour une bête qui suit ce chemin pas à pas : montées trop raides, dévers où l'on glisse, points dans un obstacle.</summary>
    public static (int raides, int devers, int genes, string ou) Juge(Planete p, Chemin c, List<(Vector3 p, float r)> durs) => Juge(p, c, durs, out _);
    /// <param name="faux">Le premier de ces points.</param>
    static (int raides, int devers, int genes, string ou) Juge(Planete p, Chemin c, List<(Vector3 p, float r)> durs, out Vector3 faux)
    {
        faux = c.But;
        var pl = new Plan(c.Pts[0], p.Rayon); var gene = new Gene(pl, durs); int a = 0, b = 0, d = 0; string ou = ""; var l = c.Pts.Select(pl.Vers).ToList(); float avant = p.Altitude(c.Pts[0]), reste = 1.5f; var q0 = l[0];
        for (int i = 0; i + 1 < l.Count; i++)
        {
            float L = l[i].DistanceTo(l[i + 1]); for (; reste <= L; reste += 1.5f)
            {
                var q = l[i].Lerp(l[i + 1], reste / L); var u = pl.De(q); float h = p.Altitude(u), pente = (h - avant) / Mathf.Max(0.5f, q.DistanceTo(q0)); avant = h; q0 = q; if (h < 0.1f) continue;
                bool raide = pente > 1f, devers = pente > -0.45f && p.Aplomb(u) < 0.69f, g = gene.En(q); if (raide) a++; if (devers) b++; if (g) d++; if ((raide || devers || g) && ou == "") faux = u; if ((raide || devers || g) && ou == "") ou = $"à {q.Length():0} m du départ : pente {pente:0.00}, aplomb {p.Aplomb(u):0.00}, obstacle {g}";
            }
            reste -= L;
        }
        return (a, b, d, ou);
    }

    /// <summary>Ce qu'une bête à pattes contourne, rangé par cases de douze mètres. Ce qui touche déjà le départ se resserre pour l'en laisser sortir.</summary>
    class Gene
    {
        readonly Dictionary<(int, int), List<(Vector2 p, float r)>> _c = new();
        public Gene(Plan pl, List<(Vector3 p, float r)> l)
        {
            if (l == null) return; foreach (var (q, r0) in l) { var d = q.Normalized(); if (d.Dot(pl.Dir) < 0.5f) continue; var p = pl.Vers(d); float r = r0 + 0.9f; if (p.Length() < r + 1f && (r = p.Length() - 1f) < 0.3f) continue; int n = Mathf.CeilToInt(r / 12f); var (i, j) = K(p); for (int a = -n; a <= n; a++) for (int b = -n; b <= n; b++) { if (!_c.TryGetValue((i + a, j + b), out var c)) _c[(i + a, j + b)] = c = new(); c.Add((p, r)); } }
        }
        static (int, int) K(Vector2 p) => (Mathf.FloorToInt(p.X / 12f), Mathf.FloorToInt(p.Y / 12f));
        /// <summary>D'un point à l'autre, touche-t-on quelque chose ? Au plus juste : un coin rogné entre deux points tâtés suffisait à mener la bête contre une pierre.</summary>
        public bool Barre(Vector2 a, Vector2 b)
        {
            var (i0, j0) = K(new Vector2(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y))); var (i1, j1) = K(new Vector2(Mathf.Max(a.X, b.X), Mathf.Max(a.Y, b.Y)));
            for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) if (_c.TryGetValue((i, j), out var l)) foreach (var (p, r) in l) if (Geometry2D.GetClosestPointToSegment(p, a, b).DistanceSquaredTo(p) < r * r) return true; return false;
        }
        public bool En(Vector2 x) { if (_c.TryGetValue(K(x), out var l)) foreach (var (p, r) in l) if (p.DistanceSquaredTo(x) < r * r) return true; return false; }
    }

    /// <summary>
    /// Une bête à pattes va-t-elle droit de « a » à « b » ? Le sol se tâte tous les deux mètres : une marche ne se voit pas à la seule différence des bouts, et sur un
    /// flanc trop raide (47 degrés et plus, voir Joueur) elle glisse, même de travers. Le descendre est permis. « retour » : le chemin sera suivi de « b » vers « a ».
    /// </summary>
    static bool Passe(Planete p, Plan pl, Gene gene, Vector2 a, Vector2 b, float ha, float hb, bool vole, bool eau, bool retour, bool devale = false)
    {
        if (gene.Barre(a, b)) return false; int m = Mathf.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 2.2f)); float avant = ha, u = a.DistanceTo(b) / m;
        for (int i = 1; i <= m; i++)
        {
            var q = a.Lerp(b, i / (float)m); float x = i == m ? hb : p.Altitude(pl.De(q)), monte = retour ? avant - x : x - avant; if (monte > 0.66f * u + 0.02f || -monte > (devale ? 1.5f : 0.66f) * u + 0.02f || eau && x < -0.8f && i < m) return false; avant = x;
            if (!vole && x > 0f && monte > -0.45f * u && p.Aplomb(pl.De(q)) < Tient) return false;
        }
        return true;
    }
    /// <summary>Flanc le plus raide où une piste passe de travers (cosinus, 44 degrés).</summary>
    const float Tient = 0.72f;

    /// <summary>
    /// Avance de proche en proche depuis un point, comme une bête à pattes : ni mer, ni feu, ni paroi. Avec « eau », s'arrête à la première
    /// eau douce (ou au premier point que « but » admet) et rend ce seul chemin ; « mer » : elle nage et ne quitte pas l'eau ; sinon rend un chemin par bout de la zone atteinte.
    /// </summary>
    static List<List<Vector2>> Marche(Planete p, Plan pl, Gene gene, Vector2 de, float pas, float portee, bool vole, bool eau, bool devale = false, Func<Vector3, float, bool> but = null, bool mer = false)
    {
        bool libre = vole || mer;
        int n = Mathf.CeilToInt(portee / pas), w = 2 * n + 1; var alt = new float[w * w]; Array.Fill(alt, float.NaN); var cout = new float[w * w]; Array.Fill(cout, 1e9f); var vient = new int[w * w]; var pris = new bool[w * w];
        Vector2 V(int i) => de + new Vector2(i % w - n, i / w - n) * pas; float A(int i) => float.IsNaN(alt[i]) ? alt[i] = p.Altitude(pl.De(V(i))) : alt[i];
        List<Vector2> Remonte(int i) { var l = new List<Vector2>(); for (int k = i; ; k = vient[k]) { l.Add(V(k)); if (k == vient[k]) break; } l.Reverse(); return l; }
        var q = new PriorityQueue<int, float>(); int o = n * w + n; cout[o] = 0; vient[o] = o; q.Enqueue(o, 0); var bouts = new List<List<Vector2>>();
        while (q.TryDequeue(out int i, out float c))
        {
            if (pris[i]) continue; pris[i] = true; if (c > portee * 1.6f) break; float h = A(i); var d = pl.De(V(i));
            if (eau && (but != null ? but(d, h) : h < -0.10f && p.EauDouce(d))) return new() { Remonte(i) };
            if (i != o && !vole && (mer ? h > -1.5f : h < -0.35f || p.Danger(d) < 1.5f)) continue;
            int x = i % w, y = i / w; bool bord = false;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                if (a == 0 && b == 0) continue; int u = x + a, v = y + b; if (u < 0 || v < 0 || u >= w || v >= w) { bord = true; continue; } int k = v * w + u; if (pris[k]) continue; float L = pas * (a != 0 && b != 0 ? 1.414f : 1f), raide = Mathf.Abs(A(k) - h) / L; bool descend = devale && A(k) < h;
                if (!libre && raide > (descend ? 1.4f : 0.62f)) continue; float e = c + L * (1f + (libre ? 0.1f : 2.5f) * raide * raide); if (e < cout[k] && (libre || Passe(p, pl, gene, V(i), V(k), h, A(k), false, eau, !eau, devale))) { cout[k] = e; vient[k] = i; q.Enqueue(k, e); }
            }
            if (!eau && (bord || c > portee * 0.75f)) bouts.Add(Remonte(i));
        }
        return eau ? null : bouts;
    }

    /// <summary>Adoucit un chemin de cases en une trace de bête. Un angle ne se coupe que là où la bête passe : sinon la courbe mordait sur les rochers et les versants que le chemin évitait.</summary>
    static List<Vector2> Courbe(List<Vector2> l, Planete p, Plan pl, Gene gene, bool vole)
    {
        bool Coupe(Vector2 a, Vector2 b) => vole || Passe(p, pl, gene, a, b, p.Altitude(pl.De(a)), p.Altitude(pl.De(b)), false, true, false, true);
        for (int k = 0; k < 3 && l.Count > 2; k++)
        {
            var m = new List<Vector2> { l[0] }; for (int i = 1; i + 1 < l.Count; i++) { var a = l[i - 1].Lerp(l[i], 0.75f); var b = l[i].Lerp(l[i + 1], 0.25f); m.Add(a); if (!Coupe(a, b)) m.Add(l[i]); m.Add(b); } m.Add(l[^1]); l = m;
        }
        return l;
    }

    static void Empreint(Planete p, Chemin c, Random r)
    {
        var t = new List<Transform3D>(); var s = new List<Color>(); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        void Suit(List<Vector3> l, float decale, float foulee, float taille, bool patte)
        {
            float reste = R(0, foulee), fait = 0; bool gauche = false; float total = 0; for (int i = 1; i < l.Count; i++) total += l[i].DistanceTo(l[i - 1]) * p.Rayon;
            for (int i = 0; i + 1 < l.Count; i++)
            {
                float L = l[i].DistanceTo(l[i + 1]) * p.Rayon; for (; reste < L; reste += foulee * R(0.85f, 1.15f))
                {
                    if (t.Count > 2600) return; gauche = !gauche; if (R(0, 1) < 0.14f) continue; var d = l[i].Lerp(l[i + 1], reste / L).Normalized(); var av = (l[i + 1] - l[i]).Normalized(); var cote = av.Cross(d).Normalized(); float x = fait + reste;
                    d = (d + cote * (decale + 0.35f * Mathf.Sin(x * 0.22f + decale * 5f) + (gauche ? 0.15f : -0.15f) * taille * 3f) / p.Rayon).Normalized(); float h = p.Altitude(d); if (h < -0.03f) continue;
                    var n = p.Normale(d); var f = (av - n * av.Dot(n)).Rotated(n, R(-0.22f, 0.22f)).Normalized(); float k = taille * R(0.9f, 1.12f);
                    t.Add(new Transform3D(new Basis(f.Cross(n).Normalized() * -k, n, f * -k * 1.12f), d * (p.Rayon + h + 0.03f))); s.Add(new Color(patte ? 1 : 0, R(0.35f, 1f), Mathf.Clamp(1.2f - (total - x) / 22f, 0, 1), 1));
                }
                reste -= L; fait += L;
            }
        }
        Suit(c.Pts, 0.05f, 0.62f, 0.22f, false); Suit(c.Pts, -0.40f, 0.78f, 0.27f, true); Suit(c.Pts, 0.48f, 0.50f, 0.16f, false);
        for (int i = 0; i < c.Autres.Count; i++) { Suit(c.Autres[i], 0.1f, 0.66f, 0.18f + 0.03f * (i % 3), i % 2 == 1); Suit(c.Autres[i], -0.35f, 0.58f, 0.17f, i % 3 == 0); }
        c.Pas = t.ToArray(); c.Sorte = s.ToArray();
    }

    // ---------- Formes ----------

    Mesh Grains(int n)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); var u = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
        for (int i = 0; i < n; i++) { var c = new Color((float)_r.NextDouble(), (float)_r.NextDouble(), (float)_r.NextDouble(), (float)_r.NextDouble()); foreach (var v in u) { st.SetColor(c); st.SetUV(v); st.AddVertex(Vector3.Zero); } } return st.Commit();
    }

    /// <summary>Une bande d'oiseaux : deux ailes coudées, une tête, une queue.</summary>
    Mesh Vol(int n)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < n; i++)
        {
            var c = new Color((i + (float)_r.NextDouble() * 0.6f) / n, (float)_r.NextDouble(), (float)_r.NextDouble()); float t = 0.62f + 0.22f * (float)_r.NextDouble();
            void T(params (float x, float z)[] q) { foreach (var (x, z) in q) { st.SetColor(c); st.AddVertex(new Vector3(x, 0, z) * t); } }
            foreach (int k in new[] { -1, 1 }) { T((0, -0.16f), (0, 0.14f), (k * 0.52f, -0.14f)); T((0, 0.14f), (k * 0.52f, -0.14f), (k * 0.50f, 0.10f)); T((k * 0.52f, -0.14f), (k * 0.50f, 0.10f), (k * 1.05f, 0.16f)); }
            T((-0.07f, -0.10f), (0.07f, -0.10f), (0, -0.38f)); T((-0.05f, 0.08f), (0.05f, 0.08f), (0.13f, 0.44f)); T((-0.05f, 0.08f), (0.13f, 0.44f), (-0.13f, 0.44f));
        }
        return st.Commit();
    }
}
