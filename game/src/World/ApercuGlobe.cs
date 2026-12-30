using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Planète vue de loin : globe au relief accentué, forêts, nuages, atmosphère. Sert au générateur et à la carte. Rayon affiché : 1.</summary>
public partial class ApercuGlobe : Node3D
{
    public Planete P { get; private set; }
    public Node3D Tourne { get; private set; }
    MeshInstance3D _sol, _air, _nuages; Node3D _decor; ShaderMaterial _matSol, _matAir, _matNuages, _matLueur;
    int _demande; bool _parti;
    /// <summary>Régions connues ; nul : tout est montré.</summary>
    public HashSet<int> Connues;
    public event Action Pret;
    public bool EnCalcul { get; private set; }

    static ShaderMaterial Mat(string nom) => new() { Shader = GD.Load<Shader>($"res://shaders/{nom}.gdshader") };

    public override void _Ready()
    {
        Tourne = new Node3D(); AddChild(Tourne);
        _matSol = Mat("apercu"); _matAir = Mat("atmosphere"); _matNuages = Mat("nuages");
        _sol = new MeshInstance3D(); Tourne.AddChild(_sol); _decor = new Node3D(); Tourne.AddChild(_decor);
        _nuages = new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.085f, Height = 2.17f, RadialSegments = 96, Rings = 48, Material = _matNuages }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Tourne.AddChild(_nuages);
        _air = new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.16f, Height = 2.32f, RadialSegments = 96, Rings = 48, Material = _matAir }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(_air);
    }

    public override void _ExitTree() => _parti = true;

    /// <summary>Altitude affichée, accentuée pour se lire de loin.</summary>
    public static float Accent(float h, float rayon) => h <= 0 ? 0 : Mathf.Pow(h / 40f, 0.8f) * 40f * 1.45f / rayon;
    public Vector3 Point(Vector3 dir) => dir * (1f + Accent(P.Hauteur(dir), P.Rayon));

    /// <summary>Calcule et montre une planète. Une demande plus récente annule la précédente.</summary>
    public async Task Montre(ParamPlanete param, int maille = 72, bool complet = true)
    {
        int id = Interlocked.Increment(ref _demande); EnCalcul = true;
        var (p, f, bois, feuilles, lueurs) = await Task.Run(() =>
        {
            var p = new Planete(param, Planete.Pas, complet);
            if (id != _demande) return (null, null, null, null, null);
            var connues = Connues;
            var (b, v, u) = complet ? Forets(p, connues) : (null, null, null);
            return (p, Globe(p, maille, connues), b, v, u);
        });
        if (p == null || id != _demande || _parti) return;
        // Les maillages se créent sur le fil du jeu : par morceaux, quelques millisecondes par image, puis tout se montre d'un coup.
        var sol = new ArrayMesh(); var bosquets = new List<ArrayMesh>(); ulong t0 = Sauvages.Depart();
        foreach (var (g, m) in new[] { (f, sol), (bois, new ArrayMesh()), (feuilles, new ArrayMesh()) })
        {
            if (g == null || g.V.Count == 0) continue; if (m != sol) bosquets.Add(m);
            foreach (var _ in g.MailleParPas(m, _matSol)) if (Sauvages.Depart() - t0 > 4000) { if (!await Souffle(id)) return; t0 = Sauvages.Depart(); }
        }
        P = p; EnCalcul = false;
        _sol.Mesh = sol;
        foreach (var n in _decor.GetChildren()) n.QueueFree();
        foreach (var g in bosquets) _decor.AddChild(new MeshInstance3D { Mesh = g });
        if (lueurs?.V.Count > 0) _decor.AddChild(new MeshInstance3D { Mesh = lueurs.Maillage(_matLueur ??= Mat("lueur")), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var c = p.Climats[0]; _matAir.SetShaderParameter("teinte", c.CielHaut.Lerp(c.CielBas, 0.35f)); _matNuages.SetShaderParameter("graine", param.Graine % 97 * 1.7f); _matNuages.SetShaderParameter("part", Mathf.Lerp(0f, 0.6f, param.Humidite)); _matNuages.SetShaderParameter("teinte", c.NuageClair.Lerp(new Color(0.93f, 0.96f, 1f), 0.75f));
        Pret?.Invoke();
    }

    /// <summary>Laisse passer une image ; faux si l'aperçu n'est plus là ou montre déjà autre chose.</summary>
    async Task<bool> Souffle(int id) { if (IsInsideTree()) { var a = GetTree(); await a.ToSignal(a, SceneTree.SignalName.ProcessFrame); } return id == _demande && !_parti; }

    /// <summary>Nuages et halo d'air.</summary>
    public bool AirVisible { set => _nuages.Visible = _air.Visible = value; }

    static Facettes Globe(Planete p, int n, HashSet<int> connues)
    {
        int l = n + 1; var faces = new Facettes[6 * n];
        var pos = new Vector3[6][]; var col = new Color[6][];
        for (int f = 0; f < 6; f++) { pos[f] = new Vector3[l * l]; col[f] = new Color[l * l]; }
        Parallel.For(0, 6 * l, new ParallelOptions { MaxDegreeOfParallelism = 3 }, k =>
        {
            int f = k / l, i = k % l; Span<float> w = stackalloc float[Biomes.Nb];
            for (int j = 0; j < l; j++)
            {
                bool bord = i == 0 || j == 0 || i == n || j == n;
                float di = bord ? 0 : (Bruit.Alea(i + f * 500, j, 1) - 0.5f) * 0.6f, dj = bord ? 0 : (Bruit.Alea(i + f * 500, j, 2) - 0.5f) * 0.6f;
                var d = p.Direction(f, (i + di) / n * 2 - 1, (j + dj) / n * 2 - 1); float h = p.Hauteur(d), mer = p.Mer(d); int reg = p.Poids(d, w, out _);
                Color c;
                if (h < 0.05f)
                {
                    c = p.Eau(w, mer); c = c.Lerp(new Color(0.80f, 0.76f, 0.62f), Bruit.Lisse(-1.6f, 0f, h) * 0.45f * (1 - w[(int)Zone.Marais])); c = Facettes.Nuance(c, Mathf.Lerp(1.25f, 0.85f, mer)); c.A = 0.3f;
                }
                else c = p.Couleur(d * (p.Rayon + h), w, mer, 99f, d, 1f) with { A = 1f };
                if (connues != null && !connues.Contains(reg)) { float g = c.Luminance * 0.42f; c = new Color(g * 0.92f, g * 0.97f, g * 1.08f, 1f); }
                pos[f][i * l + j] = d * (1 + Accent(h, p.Rayon)); col[f][i * l + j] = c;
            }
        });
        Parallel.For(0, 6 * n, new ParallelOptions { MaxDegreeOfParallelism = 3 }, k =>
        {
            int f = k / n, i = k % n; var r = new Facettes(); var P = pos[f]; var C = col[f];
            for (int j = 0; j < n; j++)
            {
                int a = i * l + j, b = a + l, c = a + 1, d = b + 1; float nu = 0.95f + 0.1f * Bruit.Alea(i + f * 500, j, 7);
                void T(int x, int y, int z) => r.TriDehors(P[x], P[y], P[z], Vector3.Zero, Facettes.Nuance(C[x], nu), Facettes.Nuance(C[y], nu), Facettes.Nuance(C[z], nu));
                if (Bruit.Alea(i + f * 500, j, 3) < 0.5f) { T(a, b, c); T(b, d, c); } else { T(a, b, d); T(a, d, c); }
            }
            faces[k] = r;
        });
        var tout = new Facettes(); foreach (var r in faces) { tout.V.AddRange(r.V); tout.N.AddRange(r.N); tout.C.AddRange(r.C); }
        return tout;
    }

    /// <summary>Arbres géants vus de l'espace : la silhouette de chaque biome.</summary>
    static (Facettes bois, Facettes feuilles, Facettes lueurs) Forets(Planete p, HashSet<int> connues)
    {
        var bois = new Facettes(); var feuilles = new Facettes(); var lueurs = new Facettes(); var r = new Random(p.Param.Graine + 5);
        ModelePlante F(ModelePlante m) { for (int i = 0; i < m.Feuilles.C.Count; i++) m.Feuilles.C[i] = p.Flore(m.Feuilles.C[i]); return m; }
        ModelePlante M(Facettes f) => new() { Bois = f };
        var vert = new Color(0.36f, 0.45f, 0.17f);
        var jeux = new Dictionary<Zone, (ModelePlante[] m, float n, float h)>
        {
            [Zone.Prairie] = (new[] { F(Modeles.Feuillu(1100, 9.5f, 0.55f, new Color(0.36f, 0.26f, 0.19f), vert)) }, 0.10f, 6.5f),
            [Zone.Bosquet] = (new[] { F(Modeles.Feuillu(907, 8.4f, 0.6f, new Color(0.33f, 0.24f, 0.18f), new Color(0.30f, 0.41f, 0.15f))) }, 0.55f, 6.5f),
            [Zone.Jungle] = (new[] { F(Modeles.Palmier(171, 6f, new Color(0.22f, 0.43f, 0.14f))), F(Modeles.Feuillu(903, 9f, 0.6f, new Color(0.33f, 0.24f, 0.18f), new Color(0.20f, 0.38f, 0.13f))) }, 0.7f, 7f),
            [Zone.Savane] = (new[] { F(Modeles.Acacia(71, 6.4f)), M(Modeles.Mesa(61, 5, 8)) }, 0.13f, 6.5f),
            [Zone.Neige] = (new[] { F(Modeles.Sapin(182, 9f, 0.75f)) }, 0.45f, 6.5f),
            [Zone.Lagon] = (new[] { F(Modeles.Palmier(162, 7.5f, new Color(0.36f, 0.50f, 0.17f))) }, 0.45f, 7f),
            [Zone.Champignons] = (new[] { Modeles.Champignon(211, 7f, new Color(0.20f, 0.33f, 0.40f), new Color(0.36f, 0.84f, 0.86f), 0.7f), Modeles.Champignon(212, 8.5f, new Color(0.56f, 0.25f, 0.19f), new Color(0.96f, 0.64f, 0.32f), 1f) }, 0.4f, 7f),
            [Zone.Marais] = (new[] { new ModelePlante { Bois = Modeles.Arbre(513, 9f, 0.55f, 0.25f, new Color(0.19f, 0.175f, 0.16f)).Bois } }, 0.4f, 7f),
            [Zone.Desert] = (new[] { F(Modeles.Cactus(191, 3.4f)) }, 0.08f, 5f),
            [Zone.Feu] = (new[] { Modeles.Calcine(702, 7f) }, 0.22f, 5.5f),
            [Zone.Soufre] = (new[] { Modeles.Cheminee(762, 3f) }, 0.25f, 3.5f),
            [Zone.Cristal] = (new[] { Modeles.GrandCristal(821, 9f, new Color(0.34f, 0.70f, 0.96f), new Color(0.62f, 0.44f, 0.98f)), Modeles.GrandCristal(824, 9f, new Color(0.62f, 0.44f, 0.96f), new Color(0.36f, 0.80f, 0.96f)) }, 0.7f, 8f),
            [Zone.Montagne] = (new[] { F(Modeles.Sapin(182, 9f, 0.75f)) }, 0.10f, 5.5f),
            [Zone.Foudre] = (new[] { Modeles.Paratonnerre(922, 9f), Modeles.Fendu(902, 8f) }, 0.32f, 6.5f),
        };
        const int n = 2600; Span<float> w = stackalloc float[Biomes.Nb];
        for (int i = 0; i < n; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / n, k = i * 2.39996f + (float)r.NextDouble() * 0.5f, q = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(k) * q, y, Mathf.Sin(k) * q);
            int reg = p.Poids(d, w, out _); int z = 0; for (int j = 1; j < w.Length; j++) if (w[j] > w[z]) z = j;
            var (m, part, haut) = jeux[(Zone)z]; double tir = r.NextDouble(), ech = 0.75 + 0.5 * r.NextDouble(), tour = r.NextDouble() * 6.28;
            float h = p.Hauteur(d); if (tir > part || w[z] < 0.6f || h < 0.8f || h > 26f || (connues != null && !connues.Contains(reg))) continue;
            var mo = m[r.Next(m.Length)]; float hm = 1f; foreach (var v in mo.Bois.V) hm = Mathf.Max(hm, v.Y); foreach (var v in mo.Feuilles.V) hm = Mathf.Max(hm, v.Y); if (Biomes.Special((Zone)z)) foreach (var v in mo.Lueur.V) hm = Mathf.Max(hm, v.Y);
            float s = haut * (float)ech / hm * 0.0085f;
            var t = new Transform3D(Planete.Base(d) * new Basis(Vector3.Up, (float)tour) * Basis.FromScale(Vector3.One * s), d * (1 + Accent(h, p.Rayon) - 0.002f));
            bois.Ajoute(mo.Bois, t); feuilles.Ajoute(mo.Feuilles, t); (Biomes.Special((Zone)z) ? lueurs : feuilles).Ajoute(mo.Lueur, t);
        }
        for (int i = 0; i < feuilles.C.Count; i++) feuilles.C[i] = feuilles.C[i] with { A = 1 };
        // Volcans, lacs de lave et bassins, à leur vraie place.
        foreach (var c in p.Contrees)
        {
            if (connues != null && !connues.Contains(c.Region)) continue;
            foreach (var v in c.Volcans) if (v.Actif) { var d = v.Plan.Dir; float s = 2.0f * v.R / p.Rayon * 0.62f; var t = new Transform3D(Planete.Base(d) * Basis.FromScale(new Vector3(s, s * 1.15f, s)), d * (1 + Accent(v.Plaine, p.Rayon) - 0.002f)); var m = Modeles.VolcanDeLoin(v.Graine); bois.Ajoute(m.Bois, t); lueurs.Ajoute(m.Lueur, t); }
            foreach (var na in c.Nappes)
            {
                if (na.Cratere) continue;
                const int k = 12; var o = na.Plan.Dir * (1 + Accent(p.Hauteur(na.Plan.Dir) + na.Creux + 0.8f, p.Rayon) + 0.004f); var col = na.Lave ? new Color(1f, 0.40f, 0.08f, 0f) : new Color(0.10f, 0.62f, 0.68f, 0.4f); var bord = na.Lave ? new Color(0.85f, 0.18f, 0.03f, 0.1f) : new Color(0.90f, 0.62f, 0.14f, 0.6f);
                Vector3 B(int i) { float a = i % k * Mathf.Tau / k; return o + (na.Plan.X * Mathf.Cos(a) + na.Plan.Z * Mathf.Sin(a)) * na.Rive(Mathf.Cos(a), Mathf.Sin(a)) * 1.35f / p.Rayon; }
                for (int i = 0; i < k; i++) lueurs.TriDehors(o, B(i), B(i + 1), Vector3.Zero, col, bord, bord);
            }
        }
        return (bois, feuilles, lueurs);
    }

    /// <summary>Direction (planète) sous un rayon de la caméra ; rien si l'on vise l'espace.</summary>
    public Vector3? Vise(Camera3D cam, Vector2 ecran)
    {
        var o = Tourne.ToLocal(cam.ProjectRayOrigin(ecran)); var d = (Tourne.GlobalBasis.Inverse() * cam.ProjectRayNormal(ecran)).Normalized();
        float b = o.Dot(d), c = o.LengthSquared() - 1.01f, det = b * b - c; if (det < 0) return null;
        return (o + d * (-b - Mathf.Sqrt(det))).Normalized();
    }
}
