using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Un objet comestible posé par le décor (fruit, plante coriace).</summary>
public class PointRessource
{
    public string Aliment;
    public Vector3 Position;
    public Node3D Noeud;
}

/// <summary>Pose du décor sur l'île : arbres, rochers, orgues basaltiques, herbes, roseaux, ossements.</summary>
public partial class Decor : Node3D
{
    public readonly List<PointRessource> Ressources = new();
    public readonly List<ShaderMaterial> Herbes = new();

    Ile _ile;
    Material _solide;
    StaticBody3D _obstacles;
    readonly List<(Vector2 p, float r)> _occupe = new();
    Random _rng = new(77);

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    bool Libre(float x, float z, float r)
    {
        foreach (var (p, q) in _occupe) if (p.DistanceSquaredTo(new Vector2(x, z)) < (r + q) * (r + q)) return false;
        return true;
    }

    void Forme(Shape3D s, Transform3D t)
    {
        var c = new CollisionShape3D { Shape = s };
        _obstacles.AddChild(c);
        c.Transform = t;
    }

    public void Pose(Ile ile, Material solide)
    {
        Name = "Decor";
        _ile = ile; _solide = solide;
        _obstacles = new StaticBody3D { Name = "Obstacles", CollisionLayer = 1, CollisionMask = 0 };
        AddChild(_obstacles);
        _occupe.Add((Ile.Depart, 3.2f));
        PoseBasalte();
        PoseArbres();
        PoseRochers();
        PoseOssements();
        PosePlantes();
        PoseHerbes();
    }

    // ---------- Orgues basaltiques ----------

    void PoseBasalte()
    {
        // Au large et sur la côte nord : silhouettes monumentales dans la brume (image 07).
        (float x, float z, float ray, float cote, float h, float al)[] loin =
        {
            (-150, -250, 46, 5.2f, 122, 2.1f), (-70, -246, 32, 4.6f, 82, 2.0f), (-222, -188, 38, 5f, 96, 1.7f), (0, -268, 28, 4.6f, 52, 2.4f),
            (-262, -100, 32, 5f, 74, 1.3f), (-275, 20, 26, 4.6f, 52, 1.4f), (62, -275, 26, 4.4f, 40, 1.7f), (205, -215, 24, 4.4f, 34, 1.6f),
            (268, 60, 26, 4.8f, 58, 1.4f), (225, 175, 24, 4.4f, 44, 1.5f), (40, 285, 30, 4.8f, 62, 1.6f), (-120, 260, 30, 4.8f, 74, 1.4f), (-225, 160, 26, 4.6f, 50, 1.4f),
        };
        var falaise = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/falaise.gdshader") };
        int g = 1;
        foreach (var b in loin)
        {
            var m = new MeshInstance3D { Mesh = Modeles.Basalte(100 + g, b.ray, b.cote * 0.62f, b.h, b.al).Maillage(falaise), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(m);
            m.Position = new Vector3(b.x, 0, b.z);
            m.RotationDegrees = new Vector3(0, g * 37 % 60 - 30, 0);
            g++;
        }
        // Sur l'île : falaises du bosquet et quelques affleurements.
        (float x, float z, float ray, float cote, float h)[] pres =
        {
            (-38, -158, 13, 1.5f, 25), (-14, -172, 15, 1.6f, 31), (18, -166, 12, 1.5f, 22), (44, -148, 9, 1.4f, 15), (-62, -138, 9, 1.4f, 17),
            (-52, -100, 5.5f, 1.2f, 9), (38, -96, 5f, 1.2f, 8), (4, -128, 4.5f, 1.2f, 7), (-150, -52, 8, 1.4f, 15), (60, -58, 4.5f, 1.1f, 6.5f), (150, 58, 7, 1.4f, 12), (-30, 128, 5, 1.2f, 7),
        };
        foreach (var b in pres)
        {
            var f = Modeles.Basalte(300 + g, b.ray, b.cote, b.h, 1.35f);
            var pos = new Vector3(b.x, _ile.HeightAt(b.x, b.z) - 1.2f, b.z);
            var m = new MeshInstance3D { Mesh = f.Maillage(_solide) };
            AddChild(m);
            m.Position = pos; m.RotationDegrees = new Vector3(0, g * 53 % 180, 0);
            Forme(new ConcavePolygonShape3D { Data = f.V.ToArray() }, m.Transform);
            _occupe.Add((new Vector2(b.x, b.z), b.ray * 1.15f));
            g++;
        }
    }

    // ---------- Arbres ----------

    void PoseArbres()
    {
        var ecorceMorte = new Color(0.165f, 0.15f, 0.14f);
        var ecorceNoueuse = new Color(0.185f, 0.155f, 0.14f);
        var morts = new ModeleArbre[7]; var mortsM = new Mesh[7];
        var noueux = new ModeleArbre[5]; var noueuxM = new Mesh[5]; var feuilles = new Mesh[5];
        var matFeuille = new ShaderMaterial { Shader = _solide is ShaderMaterial sm ? sm.Shader : null };
        Parallel.For(0, 7, i => morts[i] = Modeles.Arbre(500 + i * 13, 8.5f + i % 4 * 1.7f, 0.42f + 0.07f * (i % 3), 0.25f, ecorceMorte));
        Parallel.For(0, 5, i => noueux[i] = Modeles.Arbre(900 + i * 7, 7.2f + i % 3 * 1.2f, 0.58f + 0.08f * (i % 2), 1f, ecorceNoueuse));
        for (int i = 0; i < 7; i++) mortsM[i] = morts[i].Bois.Maillage(_solide);
        for (int i = 0; i < 5; i++)
        {
            noueuxM[i] = noueux[i].Bois.Maillage(_solide);
            feuilles[i] = Modeles.Feuillage(noueux[i], 40 + i, 0.85f, new Color(0.20f, 0.185f, 0.12f)).Maillage(matFeuille);
        }
        var fruit = Modeles.Fruit(3).Maillage(matFeuille);

        Node3D Plante(Mesh mesh, ModeleArbre a, float x, float z, float ech, float tour)
        {
            var m = new MeshInstance3D { Mesh = mesh };
            AddChild(m);
            float y = Mathf.Min(_ile.HeightAt(x, z), Mathf.Min(_ile.HeightAt(x + 0.6f, z), _ile.HeightAt(x, z + 0.6f)));
            m.Transform = new Transform3D(new Basis(Vector3.Up, tour).Scaled(Vector3.One * ech), new Vector3(x, y, z));
            Forme(new CapsuleShape3D { Radius = a.RayonTronc * ech * 1.05f, Height = a.HauteurTronc * ech + 1.5f }, new Transform3D(Basis.Identity, new Vector3(x, y + a.HauteurTronc * ech * 0.5f, z)));
            _occupe.Add((new Vector2(x, z), a.RayonTronc * ech * 1.6f));
            return m;
        }

        // Grands arbres morts composant la vue du départ.
        Plante(mortsM[3], morts[3], -8.5f, -2f, 1.15f, 0.6f);
        Plante(mortsM[1], morts[1], 27f, -26f, 1.0f, 2.1f);
        Plante(mortsM[5], morts[5], -26f, -34f, 0.95f, 4f);

        Span<float> w = stackalloc float[4];
        for (int essai = 0, n = 0; essai < 6000 && n < 88; essai++)
        {
            float a = R(0, Mathf.Tau), d = Mathf.Sqrt(R(0, 1)) * 180f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            float h = _ile.HeightAt(x, z);
            if (h < -0.7f || !Libre(x, z, 6.5f)) continue;
            _ile.Poids(x, z, w);
            float p = w[1] * 1f + w[0] * 0.13f + w[2] * 0.025f + w[3] * 0.10f;
            if (R(0, 1) > p || (h < 0.1f && w[1] < 0.4f)) continue;
            int k = _rng.Next(7);
            Plante(mortsM[k], morts[k], x, z, R(0.65f, 1.15f), R(0, Mathf.Tau));
            n++;
        }
        for (int essai = 0, n = 0; essai < 6000 && n < 46; essai++)
        {
            float x = Ile.CentreBosquet.X + R(-85, 85), z = Ile.CentreBosquet.Y + R(-75, 80);
            float h = _ile.HeightAt(x, z);
            if (h < 0.8f || _ile.NormalAt(x, z).Y < 0.88f || !Libre(x, z, 5.5f)) continue;
            _ile.Poids(x, z, w);
            if (R(0, 1) > w[3]) continue;
            int k = _rng.Next(5);
            float ech = R(0.85f, 1.2f);
            var arbre = Plante(noueuxM[k], noueux[k], x, z, ech, R(0, Mathf.Tau));
            arbre.AddChild(new MeshInstance3D { Mesh = feuilles[k] });
            n++;
            // Fruits suspendus aux rameaux les plus bas (2 à 5 m du sol).
            int pose = 0;
            foreach (var (bout, _) in noueux[k].Bouts)
            {
                if (pose >= 5) break;
                var g = arbre.Transform * bout;
                float ha = g.Y - 0.4f - _ile.HeightAt(g.X, g.Z);
                if (ha < 1.7f || ha > 5.2f || R(0, 1) > (ha < 3.2f ? 0.8f : 0.4f)) continue;
                var f = new MeshInstance3D { Mesh = fruit, VisibilityRangeEnd = 110f };
                AddChild(f);
                f.Position = g + Vector3.Down * 0.40f;
                f.Rotation = new Vector3(0, R(0, Mathf.Tau), 0);
                f.Scale = Vector3.One * R(0.9f, 1.25f);
                Ressources.Add(new PointRessource { Aliment = "fruit", Position = f.Position, Noeud = f });
                pose++;
            }
        }
    }

    // ---------- Rochers ----------

    void Rocher(float x, float z, Vector3 taille, Color? teinte = null, float enfonce = 0.17f)
    {
        var r = Modeles.Rocher(_rng.Next(), taille, _rng.Next(13, 20), teinte);
        var m = new MeshInstance3D { Mesh = r.Forme.Maillage(_solide) };
        AddChild(m);
        // Assis sur le point le plus bas de son emprise : aucun rocher ne flotte sur une pente.
        float e = taille.X * 0.34f, sol = _ile.HeightAt(x, z);
        for (int k = 0; k < 6; k++) sol = Mathf.Min(sol, _ile.HeightAt(x + Mathf.Cos(k * 1.047f) * e, z + Mathf.Sin(k * 1.047f) * e) + taille.Y * 0.06f);
        var n = _ile.NormalAt(x, z, 1.5f);
        var q = new Quaternion(Vector3.Up, n.Lerp(Vector3.Up, 0.5f).Normalized());
        m.Transform = new Transform3D(new Basis(q) * new Basis(Vector3.Up, R(0, Mathf.Tau)), new Vector3(x, sol + taille.Y * (0.25f - enfonce), z));
        if (taille.X > 1.0f) Forme(new ConvexPolygonShape3D { Points = r.Points }, m.Transform);
        _occupe.Add((new Vector2(x, z), taille.X * 0.42f));
    }

    void PoseRochers()
    {
        // Premier plan du départ.
        Rocher(-4.5f, 6.5f, new Vector3(2.6f, 1.5f, 2.1f));
        Rocher(11.5f, 7f, new Vector3(2.2f, 1.2f, 1.7f));
        Rocher(13.2f, 8.6f, new Vector3(1.2f, 0.7f, 1.3f));
        Span<float> w = stackalloc float[4];
        for (int essai = 0, n = 0; essai < 9000 && n < 330; essai++)
        {
            float a = R(0, Mathf.Tau), d = Mathf.Sqrt(R(0, 1)) * 205f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            float h = _ile.HeightAt(x, z);
            if (h < -2.2f) continue;
            _ile.Poids(x, z, w);
            float p = w[3] * 0.9f + w[0] * 0.22f + w[1] * 0.35f + w[2] * 0.20f + (h < 0.8f && d > 160 ? 0.9f : 0f);
            if (R(0, 1) > p) continue;
            float t = Mathf.Pow(R(0, 1), 2.2f);
            t = Mathf.Lerp(0.9f, w[3] > 0.5f ? 7.5f : d > 165 ? 5f : 3.4f, t);
            if (!Libre(x, z, t * 0.5f)) continue;
            var col = w[2] > 0.5f ? new Color(0.27f, 0.235f, 0.205f) : w[1] > 0.5f ? new Color(0.165f, 0.17f, 0.178f) : (Color?)null;
            float plat = w[1] > 0.5f ? 0.42f : R(0.5f, 0.85f);
            Rocher(x, z, new Vector3(t, t * plat, t * R(0.65f, 1.05f)), col);
            n++;
            // Éclats au pied des gros blocs.
            if (t > 2f)
                for (int k = 0; k < 3; k++)
                {
                    float b = R(0, Mathf.Tau), e = t * R(0.6f, 0.85f), s = t * R(0.16f, 0.36f);
                    Rocher(x + Mathf.Cos(b) * e, z + Mathf.Sin(b) * e, new Vector3(s, s * 0.65f, s * 0.9f), col);
                }
        }
        // Cailloux en MultiMesh.
        var modeles = new List<Mesh>();
        for (int i = 0; i < 4; i++) modeles.Add(Modeles.Rocher(60 + i, new Vector3(1, 0.62f, 0.85f), 11).Forme.Maillage(_solide));
        var lots = new List<Transform3D>[4];
        for (int i = 0; i < 4; i++) lots[i] = new();
        for (int i = 0; i < 5200; i++)
        {
            float a = R(0, Mathf.Tau), d = Mathf.Sqrt(R(0, 1)) * 200f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            float h = _ile.HeightAt(x, z);
            if (h < -0.6f) continue;
            _ile.Poids(x, z, w);
            float amas = Bruit.Perlin(x / 15f, z / 15f, 8) * 0.5f + 0.5f;
            if (R(0, 1) > (w[3] * 0.9f + w[0] * 0.35f + w[1] * 0.5f + w[2] * 0.55f + (d > 165 ? 1 : 0)) * amas * 1.6f) continue;
            float s = 0.10f + 0.42f * Mathf.Pow(R(0, 1), 3f);
            lots[_rng.Next(4)].Add(new Transform3D(new Basis(Vector3.Up, R(0, Mathf.Tau)).Scaled(new Vector3(s, s, s)), new Vector3(x, h + s * 0.08f, z)));
        }
        for (int i = 0; i < 4; i++) AddChild(Lot(modeles[i], lots[i], 95f, false));
    }

    static MultiMeshInstance3D Lot(Mesh mesh, List<Transform3D> t, float portee, bool ombre)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = t.Count };
        for (int i = 0; i < t.Count; i++) mm.SetInstanceTransform(i, t[i]);
        return new MultiMeshInstance3D { Multimesh = mm, CastShadow = ombre ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
    }

    void PoseOssements()
    {
        void Os(Facettes f, float x, float z, float tour, float leve = 0f)
        {
            var m = new MeshInstance3D { Mesh = f.Maillage(_solide) };
            AddChild(m);
            var n = _ile.NormalAt(x, z, 1.5f);
            m.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, n)) * new Basis(Vector3.Up, tour), new Vector3(x, _ile.HeightAt(x, z) + leve, z));
            _occupe.Add((new Vector2(x, z), 1.8f));
        }
        Os(Modeles.Carcasse(1, 1.35f), 82, 14, 0.7f, -0.25f);
        Os(Modeles.Carcasse(2, 1.0f), 122, -28, 2.4f, -0.3f);
        Os(Modeles.Carcasse(3, 1.7f), 112, 42, 4.1f, -0.5f);
        Os(Modeles.Carcasse(4, 0.8f), -52, 26, 1.1f, -0.2f);
        for (int i = 0; i < 9; i++)
        {
            float a = R(0, Mathf.Tau), d = R(8, 62);
            Os(Modeles.Crane(20 + i), Ile.CentreDesert.X + Mathf.Cos(a) * d, Ile.CentreDesert.Y + Mathf.Sin(a) * d, R(0, Mathf.Tau), -0.05f);
        }
    }

    void PosePlantes()
    {
        var mesh = new Mesh[3];
        for (int i = 0; i < 3; i++) mesh[i] = Modeles.PlanteCoriace(70 + i).Maillage(_solide);
        Span<float> w = stackalloc float[4];
        for (int essai = 0, n = 0; essai < 3000 && n < 60; essai++)
        {
            float x = Ile.CentreDesert.X + R(-85, 85), z = Ile.CentreDesert.Y + R(-85, 85);
            _ile.Poids(x, z, w);
            float h = _ile.HeightAt(x, z);
            if (w[2] < 0.6f || h < 1f || !Libre(x, z, 2.2f)) continue;
            var m = new MeshInstance3D { Mesh = mesh[_rng.Next(3)], VisibilityRangeEnd = 150f };
            AddChild(m);
            m.Position = new Vector3(x, h - 0.03f, z);
            m.Rotation = new Vector3(0, R(0, Mathf.Tau), 0);
            m.Scale = Vector3.One * R(0.8f, 1.5f);
            _occupe.Add((new Vector2(x, z), 0.8f));
            Ressources.Add(new PointRessource { Aliment = "plante_coriace", Position = m.Position + Vector3.Up * 0.3f, Noeud = m });
            n++;
        }
    }

    // ---------- Herbes et roseaux ----------

    ShaderMaterial MatHerbe(float portee, float vent)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/herbe.gdshader") };
        m.SetShaderParameter("portee", portee);
        m.SetShaderParameter("vent", vent);
        Herbes.Add(m);
        return m;
    }

    static readonly Color HRouille = new(0.335f, 0.195f, 0.12f), HPaille = new(0.40f, 0.325f, 0.215f), HBrune = new(0.245f, 0.205f, 0.14f), HMarais = new(0.265f, 0.245f, 0.165f);

    void PoseHerbes()
    {
        const float maille = 20f;
        const int nb = 20;
        var pres = MatHerbe(62f, 0.11f); var loin = MatHerbe(150f, 0.07f); loin.SetShaderParameter("approche", 46f); var haute = MatHerbe(85f, 0.10f); var ros = MatHerbe(120f, 0.05f);
        var mPres = new Mesh[3]; var mHaute = new Mesh[2]; var mRos = new Mesh[3];
        for (int i = 0; i < 3; i++) mPres[i] = Modeles.Touffe(200 + i, 12, 0.46f, 0.36f, 0.030f, true).Maillage(pres);
        var mLoin = Modeles.Touffe(210, 8, 0.52f, 0.75f, 0.10f, false).Maillage(loin);
        for (int i = 0; i < 2; i++) mHaute[i] = Modeles.Touffe(220 + i, 11, 1.15f, 0.26f, 0.048f, true).Maillage(haute);
        for (int i = 0; i < 3; i++) mRos[i] = Modeles.Roseaux(230 + i).Maillage(ros);

        var occupe = _occupe.ToArray();
        var res = new (Mesh mesh, float[] buf, float portee)[nb * nb * 4];
        Parallel.For(0, nb * nb, c =>
        {
            int ci = c % nb - nb / 2, cj = c / nb - nb / 2;
            var centre = new Vector2((ci + 0.5f) * maille, (cj + 0.5f) * maille);
            if (centre.Length() > 212f) return;
            var rng = new Random(c * 31 + 5);
            float A(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var genes = new List<(Vector2 p, float r)>();
            foreach (var o in occupe) if (o.p.DistanceTo(centre) < 16f + o.r) genes.Add(o);
            Span<float> w = stackalloc float[4];

            float[] Seme(int essais, int type, Span<float> w)
            {
                var buf = new List<float>();
                for (int i = 0; i < essais; i++)
                {
                    float x = (ci + A(0, 1)) * maille, z = (cj + A(0, 1)) * maille;
                    float h = _ile.HeightAt(x, z);
                    if (h < -0.9f || h > 14f) continue;
                    _ile.Poids(x, z, w);
                    float amas = Bruit.Perlin(x / 7f, z / 7f, 301) * 0.5f + 0.5f, large = Bruit.Fbm(x / 26f, z / 26f, 2, 303) * 0.5f + 0.5f;
                    float r2 = x * x + z * z, greve = Bruit.Lisse(1.0f, 1.9f, h + (r2 < 160 * 160 ? 1.6f : 0f));
                    float p, s;
                    if (type == 3)
                    {
                        // Roseaux : au ras de l'eau douce.
                        if (r2 > 172 * 172) continue;
                        float bande = Bruit.Lisse(-0.8f, -0.25f, h) * Bruit.Lisse(0.42f, 0.1f, h);
                        p = bande * (w[1] * 1.0f + w[0] * 0.8f) * Bruit.Lisse(0.42f, 0.66f, amas) * 1.3f; s = A(0.6f, 1.15f);
                    }
                    else if (h < 0.1f) continue;
                    else if (type == 2)
                    { p = (w[0] * 0.8f + w[1] * 0.9f + w[3] * 0.45f + w[2] * 0.04f) * Bruit.Lisse(0.55f, 0.8f, amas) * greve; s = A(0.55f, 1.15f); }
                    else
                    { p = (w[0] * (0.75f + 0.5f * large) + w[1] * 0.75f + w[3] * 0.38f + w[2] * 0.015f) * (0.55f + 0.7f * amas) * greve; s = A(0.65f, 1.3f) * (0.75f + 0.5f * large); }
                    if (rng.NextDouble() > p) continue;
                    var pt = new Vector2(x, z);
                    bool bloque = false;
                    foreach (var g in genes) if (g.p.DistanceSquaredTo(pt) < g.r * g.r * 0.72f) { bloque = true; break; }
                    if (bloque) continue;
                    if (type < 3 && _ile.NormalAt(x, z).Y < 0.8f) continue;

                    float n2 = Bruit.Perlin(x / 8f, z / 8f, 20261 + 73) * 0.5f + 0.5f;
                    var col = HBrune.Lerp(HPaille, Bruit.Lisse(0.35f, 0.75f, large)).Lerp(HRouille, Bruit.Lisse(0.42f, 0.68f, n2) * 0.85f);
                    col = col.Lerp(HMarais, w[1] * 0.75f).Lerp(HBrune, w[3] * 0.7f);
                    if (type == 2) col = col.Lerp(HPaille, 0.45f);
                    if (type == 3) col = new Color(0.27f, 0.245f, 0.165f);
                    float t = A(0.72f, 1.15f);
                    float a = A(0, Mathf.Tau), cs = Mathf.Cos(a) * s, sn = Mathf.Sin(a) * s, sy = s * A(0.8f, 1.25f);
                    buf.Add(cs); buf.Add(0); buf.Add(sn); buf.Add(x);
                    buf.Add(0); buf.Add(sy); buf.Add(0); buf.Add(h);
                    buf.Add(-sn); buf.Add(0); buf.Add(cs); buf.Add(z);
                    buf.Add(col.R * t); buf.Add(col.G * t); buf.Add(col.B * t); buf.Add(1);
                }
                return buf.ToArray();
            }
            res[c * 4] = (mPres[c % 3], Seme(2000, 0, w), 62f);
            res[c * 4 + 1] = (mLoin, Seme(230, 1, w), 150f);
            res[c * 4 + 2] = (mHaute[c % 2], Seme(130, 2, w), 85f);
            res[c * 4 + 3] = (mRos[c % 3], Seme(260, 3, w), 120f);
        });
        foreach (var (mesh, buf, portee) in res)
        {
            if (buf == null || buf.Length == 0) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = buf.Length / 16 };
            mm.Buffer = buf;
            AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = portee + 15f });
        }
    }
}
