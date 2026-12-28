using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Décor propre à chaque biome : reliefs, arbres, sous-bois, fleurs, coraux, champignons.</summary>
public partial class Decor
{
    /// <summary>Exemplaires d'un même modèle, posés en une fois.</summary>
    class Semis
    {
        public readonly List<Transform3D> T = new(); public readonly List<Color> C = new();
        public void Add(Transform3D t, Color c) { T.Add(t); C.Add(c); }
        public void Add(Transform3D t) => Add(t, Colors.White);
    }

    /// <summary>Un MultiMesh par carré de 64 m : seuls les carrés proches sont dessinés.</summary>
    void Lot(Mesh mesh, Semis s, float portee, bool ombre)
    {
        foreach (var g in Enumerable.Range(0, s.T.Count).GroupBy(i => (Mathf.FloorToInt(s.T[i].Origin.X / 64f), Mathf.FloorToInt(s.T[i].Origin.Z / 64f))))
        {
            var ids = g.ToArray(); var c = new Vector3((g.Key.Item1 + 0.5f) * 64f, 0, (g.Key.Item2 + 0.5f) * 64f);
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = ids.Length };
            for (int k = 0; k < ids.Length; k++) { var t = s.T[ids[k]]; t.Origin -= c; mm.SetInstanceTransform(k, t); mm.SetInstanceColor(k, s.C[ids[k]]); }
            AddChild(new MultiMeshInstance3D
            {
                Multimesh = mm, Position = c, VisibilityRangeEnd = portee + 45f,
                CastShadow = ombre ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }

    readonly Dictionary<Facettes, Mesh> _maillages = new();
    Mesh Maille(Facettes f, Material m)
    {
        if (!_maillages.TryGetValue(f, out var r)) _maillages[f] = r = f.Maillage(m);
        return r;
    }

    /// <summary>Sol le plus bas sous une emprise : rien ne flotte sur une pente.</summary>
    float Assise(float x, float z, float r)
    {
        float h = _ile.HeightAt(x, z);
        for (int k = 0; k < 6; k++) h = Mathf.Min(h, _ile.HeightAt(x + Mathf.Cos(k * 1.047f) * r, z + Mathf.Sin(k * 1.047f) * r));
        return h;
    }

    Transform3D Plante(ModelePlante m, float x, float z, float ech, float tour, float portee = 380f)
    {
        var t = new Transform3D(new Basis(Vector3.Up, tour).Scaled(Vector3.One * ech), new Vector3(x, Assise(x, z, Mathf.Max(0.4f, m.RayonTronc * ech)), z));
        foreach (var (f, mat) in new[] { (m.Bois, _solide), (m.Feuilles, _feuillage), (m.Lueur, _lueur) })
            if (f.V.Count > 0) AddChild(new MeshInstance3D { Mesh = Maille(f, mat), Transform = t, VisibilityRangeEnd = portee });
        if (m.RayonTronc > 0)
        {
            float h = m.HauteurTronc * ech, r = m.RayonTronc * ech * 1.05f;
            Forme(new CapsuleShape3D { Radius = r, Height = Mathf.Max(h + 1.5f, r * 2.1f) }, new Transform3D(Basis.Identity, t.Origin + Vector3.Up * h * 0.5f));
            _occupe.Add((new Vector2(x, z), m.RayonTronc * ech * 1.6f));
        }
        return t;
    }

    /// <summary>Sème n plantes dans un biome. libre : écart minimal ; sol : altitudes admises ; amas : 0 = régulier, 1 = par paquets.</summary>
    void SemeArbres(Zone zone, int n, ModelePlante[] m, float emin, float emax, float libre, float solMin, float solMax, float pente = 0.86f, float amas = 0f, Action<ModelePlante, Transform3D> fait = null)
    {
        var b = Biomes.De(zone);
        float ray = zone == Zone.Prairie ? 255f : b.Rayon * 1.3f;
        Span<float> w = stackalloc float[Biomes.Nb];
        for (int essai = 0, k = 0; essai < n * 60 && k < n; essai++)
        {
            float a = R(0, Mathf.Tau), d = Mathf.Sqrt(R(0, 1)) * ray, x = b.Centre.X + Mathf.Cos(a) * d, z = b.Centre.Y + Mathf.Sin(a) * d, h = _ile.HeightAt(x, z);
            if (h < solMin || h > solMax || !Libre(x, z, libre)) continue;
            _ile.Poids(x, z, w);
            if (R(0, 1) > w[(int)zone] * w[(int)zone] || _ile.Sentier(x, z) < 2.4f || _ile.NormalAt(x, z).Y < pente) continue;
            if (amas > 0 && R(0, 1) < amas && Bruit.Perlin(x / 23f, z / 23f, 88 + (int)zone) < 0.1f) continue;
            var q = m[_rng.Next(m.Length)];
            var t = Plante(q, x, z, R(emin, emax), R(0, Mathf.Tau));
            fait?.Invoke(q, t);
            k++;
        }
    }

    static T[] Fais<T>(int n, Func<int, T> f) { var r = new T[n]; Parallel.For(0, n, i => r[i] = f(i)); return r; }

    // ---------- Reliefs ----------

    void PoseReliefs()
    {
        void Grand(Facettes f, float x, float z, float tour, float enfonce, float emprise)
        {
            var m = new MeshInstance3D { Mesh = f.Maillage(_solide) };
            AddChild(m);
            m.Transform = new Transform3D(new Basis(Vector3.Up, tour), new Vector3(x, Assise(x, z, emprise * 0.6f) - enfonce, z));
            Forme(new ConcavePolygonShape3D { Data = f.V.ToArray() }, m.Transform);
            _occupe.Add((new Vector2(x, z), emprise));
        }
        // Mesas de la savane ; les plus grandes ferment l'horizon côté mer.
        (float x, float z, float r, float h)[] mesas = { (216, 176, 17, 30), (236, 118, 13, 22), (170, 218, 15, 25), (142, 178, 6, 10), (196, 122, 5, 9), (124, 136, 4.5f, 7), (204, 214, 8, 14) };
        for (int i = 0; i < mesas.Length; i++) { var (x, z, r, h) = mesas[i]; Grand(Modeles.Mesa(40 + i, r, h), x, z, i * 1.3f, 0.8f, r * 1.55f); }
        // Rochers rouges dressés dans le désert.
        (float x, float z, float r, float h)[] rouges = { (134, -34, 4.5f, 8), (146, 22, 6, 11), (86, 40, 3, 5) };
        for (int i = 0; i < rouges.Length; i++) { var (x, z, r, h) = rouges[i]; Grand(Modeles.Mesa(60 + i, r, h), x, z, i * 2.1f, 0.8f, r * 1.55f); }
        // Couronne de pics autour du lac gelé, ouverte vers l'île.
        (float x, float z, float r, float h)[] pics = { (186, -208, 24, 58), (150, -226, 21, 46), (216, -168, 20, 44), (112, -212, 15, 30), (214, -126, 14, 27), (198, -186, 13, 34) };
        for (int i = 0; i < pics.Length; i++) { var (x, z, r, h) = pics[i]; Grand(Modeles.Pic(20 + i, r, h), x, z, i * 1.1f, 1.5f, r * 0.95f); }
    }

    // ---------- Arbres ----------

    void PoseArbres()
    {
        // Le marais garde ses arbres morts ; quelques-uns errent ailleurs.
        var morts = Fais(7, i => { var a = Modeles.Arbre(500 + i * 13, 8.5f + i % 4 * 1.7f, 0.42f + 0.07f * (i % 3), 0.25f, new Color(0.19f, 0.175f, 0.16f)); return new ModelePlante { Bois = a.Bois, RayonTronc = a.RayonTronc, HauteurTronc = a.HauteurTronc }; });
        var chenes = Fais(5, i => Modeles.Feuillu(1100 + i * 17, 9.5f + i % 3 * 1.6f, 0.52f + 0.07f * (i % 2), new Color(0.36f, 0.26f, 0.19f), new Color[] { new(0.38f, 0.48f, 0.17f), new(0.46f, 0.50f, 0.18f), new(0.34f, 0.43f, 0.17f), new(0.56f, 0.49f, 0.18f), new(0.42f, 0.47f, 0.18f) }[i], 1.05f));
        var fruitiers = Fais(5, i => Modeles.Feuillu(900 + i * 7, 7.4f + i % 3 * 1.1f, 0.60f + 0.08f * (i % 2), new Color(0.33f, 0.24f, 0.18f), new Color[] { new(0.30f, 0.41f, 0.15f), new(0.36f, 0.45f, 0.16f), new(0.27f, 0.37f, 0.16f), new(0.40f, 0.44f, 0.16f), new(0.32f, 0.42f, 0.18f) }[i], 0.95f));
        var acacias = Fais(5, i => Modeles.Acacia(70 + i, 5.6f + i * 0.8f));
        var baobabs = Fais(2, i => Modeles.Baobab(80 + i, 11f + i * 3f));
        var geants = Fais(5, i => Modeles.Geant(140 + i, 17f + i * 2.2f));
        var palmes = Fais(5, i => Modeles.Palmier(160 + i, 6f + i * 0.9f, new Color(0.36f, 0.50f, 0.17f)));
        var palmesJ = Fais(3, i => Modeles.Palmier(170 + i, 4.5f + i * 1.2f, new Color(0.22f, 0.43f, 0.14f)));
        var sapins = Fais(5, i => Modeles.Sapin(180 + i, 6.5f + i * 1.5f, 0.75f));
        var cactus = Fais(4, i => Modeles.Cactus(190 + i, 2.6f + i * 0.7f));
        Color[] chap = { new(0.42f, 0.18f, 0.27f), new(0.20f, 0.33f, 0.40f), new(0.56f, 0.25f, 0.19f), new(0.32f, 0.24f, 0.42f), new(0.20f, 0.38f, 0.34f), new(0.48f, 0.33f, 0.24f) };
        Color[] lue = { new(0.90f, 0.46f, 0.50f), new(0.36f, 0.84f, 0.86f), new(0.96f, 0.64f, 0.32f), new(0.62f, 0.56f, 0.90f), new(0.46f, 0.90f, 0.62f), new(0.92f, 0.78f, 0.44f) };
        var champis = Fais(6, i => Modeles.Champignon(210 + i, 5.5f + i * 1.5f, chap[i], lue[i], i % 2 == 0 ? 1.05f : 0.7f));
        var moyens = Fais(6, i => Modeles.Champignon(230 + i, 1.5f + i * 0.35f, chap[(i + 2) % 6], lue[(i + 2) % 6], 1.2f));

        // Trois grands arbres composent la vue du départ.
        Plante(chenes[1], -9.5f, -5f, 1.15f, 0.6f);
        Plante(chenes[3], 27f, -26f, 1.0f, 2.1f);
        Plante(morts[5], -26f, -34f, 0.95f, 4f);

        var fruit = Modeles.Fruit(3).Maillage(_solide);
        void Fruits(ModelePlante m, Transform3D t)
        {
            int pose = 0;
            foreach (var p in m.Fruits)
            {
                if (pose >= 6) break;
                var g = t * p; float ha = g.Y - 0.4f - _ile.HeightAt(g.X, g.Z);
                // Un rameau chargé pend un peu plus bas.
                if (ha > 2.6f && R(0, 1) < 0.45f) { float b = Mathf.Min(R(0.3f, 1.3f), ha - 1.5f); g.Y -= b; ha -= b; Liane(g + Vector3.Up * b, g); }
                if (ha < 1.2f || ha > 5.4f || R(0, 1) > 0.75f) continue;
                var f = new MeshInstance3D { Mesh = fruit, VisibilityRangeEnd = 110f };
                AddChild(f);
                f.Position = g + Vector3.Down * 0.40f; f.Rotation = new Vector3(0, R(0, Mathf.Tau), 0); f.Scale = Vector3.One * R(0.95f, 1.3f);
                _ile.Ressources.Add(new PointRessource { Aliment = "fruit", Noeud = f });
                pose++;
            }
        }

        SemeArbres(Zone.Marais, 74, morts, 0.65f, 1.15f, 6.5f, -0.7f, 9f, 0.7f);
        SemeArbres(Zone.Prairie, 62, chenes, 0.65f, 1.15f, 9f, 0.8f, 9f, 0.86f, 0.75f, Fruits);
        SemeArbres(Zone.Prairie, 7, morts, 0.7f, 1f, 12f, 0.8f, 9f);
        SemeArbres(Zone.Bosquet, 64, fruitiers, 0.85f, 1.2f, 6f, 0.8f, 20f, 0.86f, 0f, Fruits);
        SemeArbres(Zone.Desert, 26, cactus, 0.8f, 1.35f, 7f, 1f, 20f);
        SemeArbres(Zone.Savane, 5, baobabs, 0.85f, 1.1f, 15f, 1f, 9f);
        SemeArbres(Zone.Savane, 42, acacias, 0.75f, 1.25f, 9f, 1f, 9f, 0.86f, 0.4f);
        SemeArbres(Zone.Jungle, 58, geants, 0.7f, 1.12f, 7.5f, 0.3f, 12f, 0.8f, 0f, Fruits);
        SemeArbres(Zone.Jungle, 60, palmesJ, 0.7f, 1.2f, 3.6f, 0.2f, 12f, 0.8f, 0f);
        SemeArbres(Zone.Neige, 95, sapins, 0.6f, 1.25f, 4.6f, 1f, 22f, 0.78f, 0.6f);
        SemeArbres(Zone.Lagon, 60, palmes, 0.75f, 1.2f, 4.2f, 0.35f, 9f, 0.8f, 0.4f);
        SemeArbres(Zone.Champignons, 46, champis, 0.7f, 1.3f, 7.5f, 0.2f, 14f, 0.8f);
        SemeArbres(Zone.Champignons, 80, moyens, 0.7f, 1.3f, 2.6f, 0.1f, 14f, 0.75f);
    }

    /// <summary>Rameau pendant, d'un point à un autre.</summary>
    void Liane(Vector3 de, Vector3 a)
    {
        var f = new Facettes();
        f.Tube(new[] { Vector3.Zero, a - de + Vector3.Down * 0.02f }, new[] { 0.018f, 0.012f }, 3, new Color(0.26f, 0.24f, 0.13f), _rng);
        AddChild(new MeshInstance3D { Mesh = f.Maillage(_solide), Position = de, VisibilityRangeEnd = 70f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // ---------- Sous-bois ----------

    /// <summary>Sème de petites plantes par lots. poids : densité locale, d'après les poids des biomes et l'altitude.</summary>
    void SemeLots(Mesh[] m, int n, float emin, float emax, float portee, bool ombre, Func<float[], float, float> poids, Func<Random, Color> teinte = null, float niveau = float.NaN, int graine = 1, float grappe = 0f, float sol = -9f)
    {
        var lots = m.Select(_ => new Semis()).ToArray();
        var rng = new Random(graine); var w = new float[Biomes.Nb];
        float A(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (int essai = 0, k = 0; essai < n * 45 && k < n; essai++)
        {
            float a = A(0, Mathf.Tau), d = Mathf.Sqrt(A(0, 1)) * 315f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, h = _ile.HeightAt(x, z);
            if (h < sol) continue;
            _ile.Poids(x, z, w);
            float p = poids(w, h);
            if (p <= 0.01f) continue;
            if (grappe > 0) p *= Bruit.Lisse(0.5f - grappe * 0.5f, 0.5f + grappe * 0.35f, Bruit.Perlin(x / 9f, z / 9f, graine + 400) * 0.5f + 0.5f);
            if (A(0, 1) > p || !Libre(x, z, 0.25f) || (h > 0 && (_ile.Sentier(x, z) < 1.9f || _ile.NormalAt(x, z).Y < 0.74f))) continue;
            float e = A(emin, emax);
            lots[rng.Next(m.Length)].Add(new Transform3D(new Basis(Vector3.Up, A(0, Mathf.Tau)).Scaled(Vector3.One * e), new Vector3(x, float.IsNaN(niveau) ? h - 0.03f : niveau, z)), teinte == null ? Colors.White : teinte(rng) with { A = Bruit.Alea(essai, graine, 12) });
            k++;
        }
        for (int i = 0; i < m.Length; i++) Lot(m[i], lots[i], portee, ombre);
    }

    void PoseSousBois()
    {
        const int J = (int)Zone.Jungle, B = (int)Zone.Bosquet, P = (int)Zone.Prairie, S = (int)Zone.Savane, N = (int)Zone.Neige, L = (int)Zone.Lagon, H = (int)Zone.Champignons, D = (int)Zone.Desert, M = (int)Zone.Marais;
        Mesh[] Mailles(int n, Func<int, Facettes> f, Material mat) => Fais(n, f).Select(x => (Mesh)x.Maillage(mat)).ToArray();
        static float Sec(float h) => Bruit.Lisse(0.15f, 0.6f, h);
        var tige = MatHerbe(75f, 0.07f);

        // Jungle : fougères, bananiers, buissons. Fougères et buissons aussi au bosquet.
        SemeLots(Mailles(3, i => Modeles.Fougere(20 + i, new Color(0.26f, 0.46f, 0.15f)), _feuillage), 1500, 0.7f, 1.5f, 95f, false, (w, h) => (w[J] + 0.5f * w[B]) * Sec(h), null, float.NaN, 1, 0.5f);
        SemeLots(Mailles(3, i => Modeles.GrandesFeuilles(30 + i, new Color(0.27f, 0.50f, 0.16f)), _feuillage), 420, 0.7f, 1.35f, 130f, true, (w, h) => w[J] * Sec(h), null, float.NaN, 2, 0.4f);
        SemeLots(Mailles(3, i => Modeles.Buisson(40 + i, new Color(0.35f, 0.44f, 0.17f)), _feuillage), 420, 0.6f, 1.4f, 140f, true, (w, h) => (0.8f * w[B] + 0.6f * w[J] + 0.22f * w[P]) * Sec(h), null, float.NaN, 3, 0.4f);
        SemeLots(Mailles(3, i => Modeles.Buisson(50 + i, new Color(0.56f, 0.46f, 0.22f)), _feuillage), 200, 0.5f, 1.2f, 140f, true, (w, h) => (0.9f * w[S] + 0.12f * w[D]) * Sec(h), null, float.NaN, 4, 0.3f);
        // Fleurs, en nappes.
        Color[] champ = { new(0.98f, 0.96f, 0.90f), new(0.98f, 0.96f, 0.90f), new(0.98f, 0.82f, 0.36f), new(0.86f, 0.40f, 0.30f) }, violet = { new(0.62f, 0.44f, 0.78f), new(0.74f, 0.52f, 0.82f) }, chaud = { new(0.95f, 0.36f, 0.24f), new(0.98f, 0.60f, 0.24f), new(0.94f, 0.42f, 0.58f) };
        SemeLots(Mailles(3, i => Modeles.Fleurs(60 + i, 0.40f, 6, false), tige), 2600, 0.8f, 1.4f, 60f, false, (w, h) => (w[P] + 0.6f * w[B]) * Sec(h), r => champ[r.Next(4)], float.NaN, 5, 0.75f);
        SemeLots(Mailles(3, i => Modeles.Fleurs(70 + i, 0.62f, 5, true), tige), 1300, 0.8f, 1.4f, 60f, false, (w, h) => (0.8f * w[P] + 0.7f * w[B] + 0.5f * w[H]) * Sec(h), r => violet[r.Next(2)], float.NaN, 6, 0.85f);
        SemeLots(Mailles(3, i => Modeles.Fleurs(80 + i, 0.70f, 5, true), tige), 700, 0.9f, 1.6f, 60f, false, (w, h) => (w[J] + 0.25f * w[D] + 0.2f * w[S]) * Sec(h), r => chaud[r.Next(3)], float.NaN, 7, 0.6f);
        // Sur l'eau calme.
        SemeLots(Mailles(4, Modeles.Nenuphar, _solide), 260, 0.8f, 1.5f, 90f, false, (w, h) => h is < -0.25f and > -1.6f ? w[J] + 0.6f * w[P] + 0.25f * w[M] + 0.5f * w[B] : 0, null, 0.0f, 8, 0.5f);
        // Lagon : coraux sous la surface, sur les fonds clairs.
        Color[] cor = { new(0.92f, 0.42f, 0.38f), new(0.95f, 0.64f, 0.34f), new(0.82f, 0.44f, 0.70f), new(0.90f, 0.82f, 0.62f), new(0.46f, 0.52f, 0.86f) };
        for (int c = 0; c < 5; c++) { int q = c; SemeLots(Mailles(2, i => Modeles.Corail(90 + q * 3 + i, cor[q]), _solide), 80, 0.6f, 1.5f, 80f, false, (w, h) => h is < -0.7f and > -3.2f ? w[L] : 0, null, float.NaN, 20 + c, 0.7f); }
        // Vallée des spores : bouquets lumineux.
        Color[] ch = { new(0.46f, 0.20f, 0.28f), new(0.22f, 0.38f, 0.44f), new(0.60f, 0.32f, 0.20f) }, lu = { new(0.92f, 0.50f, 0.52f), new(0.40f, 0.92f, 0.88f), new(0.98f, 0.70f, 0.36f) };
        SemeLots(Mailles(3, i => Modeles.Bouquet(3 + i, ch[i], lu[i]).Lueur, _lueur), 520, 0.7f, 1.7f, 100f, false, (w, h) => (w[H] + 0.05f * w[J]) * Sec(h), null, float.NaN, 9, 0.5f);

        // Obstacles isolés : cristaux de glace, termitières.
        Bloc(Zone.Neige, 34, Fais(4, i => Modeles.Cristaux(10 + i, 1.8f + i * 0.5f)), 0.6f, 1.5f, 0.35f, 1.6f);
        Bloc(Zone.Savane, 26, Fais(3, i => Modeles.Termitiere(10 + i, 1.7f + i * 0.6f)), 0.7f, 1.3f, 0.45f, 1.5f);
    }

    void Bloc(Zone zone, int n, Facettes[] m, float emin, float emax, float rayon, float haut)
    {
        var plantes = m.Select(f => new ModelePlante { Bois = f, RayonTronc = rayon, HauteurTronc = haut * 0.5f }).ToArray();
        SemeArbres(zone, n, plantes, emin, emax, 4f, 0.5f, 24f, 0.7f);
    }
}
