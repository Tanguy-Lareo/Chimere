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
    Material _solide, _feuillage, _lueur;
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
        _feuillage = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/feuillage.gdshader") };
        _lueur = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lueur.gdshader") };
        PoseReliefs();
        PoseArbres();
        PoseRochers();
        PoseOssements();
        PosePlantes();
        PoseSousBois();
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
            m.Position = new Vector3(b.x * 1.62f, 0, b.z * 1.62f);
            m.RotationDegrees = new Vector3(0, g * 37 % 60 - 30, 0);
            g++;
        }
        // Sur l'île : falaises du bosquet et quelques affleurements.
        (float x, float z, float ray, float cote, float h)[] pres =
        {
            (-42, -212, 13, 1.5f, 25), (-14, -226, 15, 1.6f, 31), (20, -218, 12, 1.5f, 22), (46, -196, 9, 1.4f, 15), (-66, -184, 9, 1.4f, 17),
            (-52, -100, 5.5f, 1.2f, 9), (38, -96, 5f, 1.2f, 8), (4, -128, 4.5f, 1.2f, 7), (-178, -58, 8, 1.4f, 15), (60, -58, 4.5f, 1.1f, 6.5f), (-44, 118, 5, 1.2f, 7),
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
        Span<float> w = stackalloc float[Biomes.Nb];
        for (int essai = 0, n = 0; essai < 20000 && n < 620; essai++)
        {
            float a = R(0, Mathf.Tau), d = Mathf.Sqrt(R(0, 1)) * 310f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            float h = _ile.HeightAt(x, z);
            if (h < -2.2f) continue;
            _ile.Poids(x, z, w);
            float rive = _ile.Mer(x, z) > 0.02f && h < 0.8f ? 0.9f : 0f;
            float p = w[3] * 0.9f + w[0] * 0.20f + w[1] * 0.35f + w[2] * 0.20f + w[4] * 0.35f + w[5] * 0.32f + w[6] * 0.5f + w[7] * 0.22f + w[8] * 0.3f + rive;
            if (R(0, 1) > p) continue;
            float t = Mathf.Pow(R(0, 1), 2.2f);
            t = Mathf.Lerp(0.9f, w[3] > 0.5f ? 7.5f : rive > 0 || w[6] > 0.5f ? 5f : 3.4f, t);
            if (!Libre(x, z, t * 0.5f) || (t > 1.2f && _ile.Sentier(x, z) < t * 0.5f + 1f)) continue;
            Color? col = Biomes.Fond(w, b => b.Roche);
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
        var lots = new Semis[4];
        for (int i = 0; i < 4; i++) lots[i] = new();
        for (int i = 0; i < 12000; i++)
        {
            float a = R(0, Mathf.Tau), d = Mathf.Sqrt(R(0, 1)) * 305f, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
            float h = _ile.HeightAt(x, z);
            if (h < -0.6f) continue;
            _ile.Poids(x, z, w);
            float amas = Bruit.Perlin(x / 15f, z / 15f, 8) * 0.5f + 0.5f;
            if (R(0, 1) > (0.4f + w[3] * 0.5f + w[2] * 0.15f - w[6] * 0.2f + (_ile.Mer(x, z) > 0.02f ? 0.6f : 0)) * amas * 1.6f) continue;
            float s = 0.10f + 0.42f * Mathf.Pow(R(0, 1), 3f);
            lots[_rng.Next(4)].Add(new Transform3D(new Basis(Vector3.Up, R(0, Mathf.Tau)).Scaled(new Vector3(s, s, s)), new Vector3(x, h + s * 0.08f, z)), Facettes.Nuance(Biomes.Fond(w, b => b.Roche), 2.4f));
        }
        for (int i = 0; i < 4; i++) Lot(modeles[i], lots[i], 95f, false);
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
        Span<float> w = stackalloc float[Biomes.Nb];
        for (int essai = 0, n = 0; essai < 9000 && n < 110; essai++)
        {
            float x = Ile.CentreDesert.X + R(-85, 160), z = Ile.CentreDesert.Y + R(-85, 230);
            _ile.Poids(x, z, w);
            float h = _ile.HeightAt(x, z);
            if (w[2] + w[5] < 0.6f || h < 1f || (w[5] > 0.5f && R(0, 1) < 0.6f) || !Libre(x, z, 2.2f)) continue;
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

    void PoseHerbes()
    {
        const float maille = 20f;
        const int nb = 32;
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
            if (centre.Length() > 322f) return;
            var rng = new Random(c * 31 + 5);
            float A(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var genes = new List<(Vector2 p, float r)>();
            foreach (var o in occupe) if (o.p.DistanceTo(centre) < 16f + o.r) genes.Add(o);
            Span<float> w = stackalloc float[Biomes.Nb];

            float[] Seme(int essais, int type, Span<float> w)
            {
                var buf = new List<float>();
                for (int i = 0; i < essais; i++)
                {
                    float x = (ci + A(0, 1)) * maille, z = (cj + A(0, 1)) * maille;
                    float h = _ile.HeightAt(x, z);
                    if (h < -0.9f || h > 24f) continue;
                    _ile.Poids(x, z, w);
                    float amas = Bruit.Perlin(x / 7f, z / 7f, 301) * 0.5f + 0.5f, large = Bruit.Fbm(x / 26f, z / 26f, 2, 303) * 0.5f + 0.5f;
                    float greve = Bruit.Lisse(1.0f, 1.9f, h + 1.6f * Bruit.Lisse(0.04f, 0f, _ile.Mer(x, z))), piste = type == 3 ? 1f : Bruit.Lisse(1.2f, 2.4f, _ile.Sentier(x, z));
                    float rase = 0, dense = 0; for (int k = 0; k < Biomes.Nb; k++) { rase += w[k] * Biomes.Tous[k].Rase; dense += w[k] * Biomes.Tous[k].Haute; }
                    float p, s;
                    if (type == 3)
                    {
                        // Roseaux : au ras de l'eau douce.
                        if (_ile.Salee(x, z)) continue;
                        float bande = Bruit.Lisse(-0.8f, -0.25f, h) * Bruit.Lisse(0.42f, 0.1f, h);
                        p = bande * (w[1] + w[0] * 0.8f + w[3] * 0.8f + w[4] * 0.45f) * Bruit.Lisse(0.42f, 0.66f, amas) * 1.3f; s = A(0.6f, 1.15f);
                    }
                    else if (h < 0.1f) continue;
                    else if (type == 2)
                    { p = dense * Bruit.Lisse(0.55f, 0.8f, amas) * greve * piste; s = A(0.55f, 1.15f); }
                    else
                    { p = rase * (0.75f + 0.5f * large) * (0.55f + 0.7f * amas) * greve * piste; s = A(0.65f, 1.3f) * (0.75f + 0.5f * large); }
                    if (rng.NextDouble() > p) continue;
                    var pt = new Vector2(x, z);
                    bool bloque = false;
                    foreach (var g in genes) if (g.p.DistanceSquaredTo(pt) < g.r * g.r * 0.72f) { bloque = true; break; }
                    if (bloque) continue;
                    if (type < 3 && _ile.NormalAt(x, z).Y < 0.8f) continue;

                    float n2 = Bruit.Perlin(x / 8f, z / 8f, 20261 + 73) * 0.5f + 0.5f;
                    float u1 = Bruit.Lisse(0.35f, 0.75f, large), u2 = Bruit.Lisse(0.42f, 0.68f, n2) * 0.7f;
                    var col = Biomes.Fond(w, b => b.Herbe1.Lerp(b.Herbe2, u1).Lerp(b.HerbeTache, u2));
                    if (type == 2) col = col.Lerp(Biomes.Fond(w, b => b.Herbe2), 0.5f);
                    if (type == 3) col = new Color(0.40f, 0.46f, 0.20f).Lerp(new Color(0.27f, 0.245f, 0.165f), w[1]);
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
