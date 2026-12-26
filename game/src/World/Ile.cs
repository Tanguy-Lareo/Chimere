using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

public enum Zone { Prairie, Marais, Desert, Bosquet, Mer }

/// <summary>
/// Île procédurale : carte de hauteur (bruit + masque insulaire + quatre zones), maillage facetté à grille
/// irrégulière, collision. Le niveau de l'eau (mer et marais) est y = 0. Nord = -Z, est = +X.
/// </summary>
public partial class Ile : Node3D
{
    public const float NiveauEau = 0f;
    public const int Cellules = 192;
    public const float Pas = 2.5f;
    public const float Demi = Cellules * Pas / 2f;
    const int Morceau = 24;

    public static readonly Vector2 CentreMarais = new(-98, 4), CentreDesert = new(104, 2), CentreBosquet = new(-4, -112);
    public static readonly Vector2 Depart = new(4, 12);

    readonly int _graine;
    readonly Vector3[,] _p = new Vector3[Cellules + 1, Cellules + 1];

    public Ile() : this(20261) { }
    public Ile(int graine) { _graine = graine; Name = "Ile"; }

    // ---------- Fonctions continues ----------

    /// <summary>Poids des quatre zones (somme = 1), frontières déformées par du bruit.</summary>
    public void Poids(float x, float z, Span<float> w)
    {
        float wx = x + 26f * Bruit.Fbm(x / 62f, z / 62f, 2, _graine + 5), wz = z + 26f * Bruit.Fbm(x / 62f, z / 62f, 2, _graine + 9);
        float D(Vector2 c) => Mathf.Sqrt((wx - c.X) * (wx - c.X) + (wz - c.Y) * (wz - c.Y));
        w[0] = 1f;
        w[1] = Mathf.Exp((72f - D(CentreMarais)) / 7f);
        w[2] = Mathf.Exp((80f - D(CentreDesert)) / 8f);
        w[3] = Mathf.Exp((74f - D(CentreBosquet)) / 7f);
        float s = w[0] + w[1] + w[2] + w[3];
        for (int i = 0; i < 4; i++) w[i] /= s;
    }

    public Zone ZoneAt(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        if (r > 165f && HeightAt(x, z) < -0.5f) return Zone.Mer;
        Span<float> w = stackalloc float[4];
        Poids(x, z, w);
        int best = 0;
        for (int i = 1; i < 4; i++) if (w[i] > w[best]) best = i;
        return (Zone)best;
    }

    /// <summary>Axe du ruisseau qui relie le marais à la côte sud ; renvoie la distance à son lit.</summary>
    static float DistRuisseau(float x, float z)
    {
        if (z < 0 || z > 215) return 999;
        float cx = -46f + 26f * Mathf.Sin(z / 27f) + z * 0.22f;
        float pente = 26f / 27f * Mathf.Cos(z / 27f) + 0.22f;
        return Mathf.Abs(x - cx) / Mathf.Sqrt(1 + pente * pente);
    }

    float Hauteur(float x, float z)
    {
        Span<float> w = stackalloc float[4];
        Poids(x, z, w);
        int g = _graine;
        float prairie = 1.7f + 1.3f * Bruit.Fbm(x / 58f, z / 58f, 3, g) + 0.3f * Bruit.Perlin(x / 13f, z / 13f, g + 3);
        float dep = new Vector2(x, z).DistanceTo(Depart);
        prairie = Mathf.Lerp(prairie, 1.7f, 1f - Bruit.Lisse(6, 22, dep));

        float dm = new Vector2(x, z).DistanceTo(CentreMarais);
        float marais = -0.25f + 1.9f * Bruit.Fbm(x / 21f, z / 21f, 3, g + 21) - 2.9f * (1f - Bruit.Lisse(10, 42, dm + 12f * Bruit.Perlin(x / 25f, z / 25f, g + 4)));

        // Dunes : rampe douce au vent, versant raide sous le vent.
        float q = (x * 0.86f + z * 0.5f) / 44f + 0.75f * Bruit.Fbm(x / 70f, z / 70f, 2, g + 31);
        float t = q - Mathf.Floor(q);
        float dune = t < 0.72f ? Bruit.Lisse(0, 0.74f, t) : 1f - Bruit.Lisse(0.70f, 1.0f, t);
        float desert = 2.6f + 8.5f * dune * (0.55f + 0.6f * (Bruit.Perlin(x / 48f, z / 48f, g + 33) * 0.5f + 0.5f)) + 0.35f * Bruit.Perlin(x / 11f, z / 11f, g + 35);

        // Bosquet : terrasses qui montent vers le nord.
        float b = 2.6f + 13f * Bruit.Lisse(-58, -165, z + 16f * Bruit.Fbm(x / 34f, z / 34f, 2, g + 41)) + 1.4f * Bruit.Fbm(x / 24f, z / 24f, 2, g + 43);
        float marche = 2.7f, k = Mathf.Floor(b / marche), f = b / marche - k;
        float bosquet = Mathf.Lerp(b, (k + Bruit.Lisse(0.55f, 0.95f, f)) * marche, 0.8f);

        float h = prairie * w[0] + marais * w[1] + desert * w[2] + bosquet * w[3];

        float dr = DistRuisseau(x, z) + 1.6f * Bruit.Perlin(x / 9f, z / 9f, g + 51);
        if (dr < 16f) h = Mathf.Lerp(Mathf.Min(h, -0.75f), h, Bruit.Lisse(1.5f, 11f, dr));

        // Masque insulaire : falaises au nord, grèves ailleurs.
        float r = Mathf.Sqrt(x * x + z * z), ang = Mathf.Atan2(z, x);
        float bord = 190f + 36f * Bruit.Fbm(Mathf.Cos(ang) * 1.7f + 7, Mathf.Sin(ang) * 1.7f + 3, 3, g + 61);
        float nord = Bruit.Lisse(0.35f, 0.85f, -z / Mathf.Max(r, 1f));
        float large = Mathf.Lerp(46f, 13f, nord);
        float mer = Bruit.Lisse(bord - large, bord + large * 0.45f, r);
        return Mathf.Lerp(h, -11f, mer);
    }

    // ---------- Construction ----------

    public void Genere(Material mat)
    {
        Parallel.For(0, Cellules + 1, i =>
        {
            for (int j = 0; j <= Cellules; j++)
            {
                float x = -Demi + (i + (Bruit.Alea(i, j, 1) - 0.5f) * 0.62f) * Pas;
                float z = -Demi + (j + (Bruit.Alea(i, j, 2) - 0.5f) * 0.62f) * Pas;
                _p[i, j] = new Vector3(x, Hauteur(x, z), z);
            }
        });

        int nm = Cellules / Morceau;
        var morceaux = new Facettes[nm * nm];
        Parallel.For(0, nm * nm, m =>
        {
            var f = new Facettes();
            int i0 = m % nm * Morceau, j0 = m / nm * Morceau;
            for (int i = i0; i < i0 + Morceau; i++) for (int j = j0; j < j0 + Morceau; j++)
                for (int t = 0; t < 2; t++)
                {
                    Triangle(i, j, t, out var a, out var b, out var c);
                    if (a.Y < -10.9f && b.Y < -10.9f && c.Y < -10.9f) continue;
                    f.Tri(a, b, c, Couleur(a, b, c, i, j, t));
                }
            morceaux[m] = f;
        });
        var faces = new List<Vector3>();
        foreach (var f in morceaux)
        {
            if (f.V.Count == 0) continue;
            AddChild(new MeshInstance3D { Mesh = f.Maillage(mat) });
            faces.AddRange(f.V);
        }
        var corps = new StaticBody3D { Name = "Sol", CollisionLayer = 1, CollisionMask = 0 };
        corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = faces.ToArray() } });
        AddChild(corps);
    }

    void Triangle(int i, int j, int t, out Vector3 a, out Vector3 b, out Vector3 c)
    {
        var p00 = _p[i, j]; var p10 = _p[i + 1, j]; var p01 = _p[i, j + 1]; var p11 = _p[i + 1, j + 1];
        if (Bruit.Alea(i, j, 3) < 0.5f)
        {
            if (t == 0) { a = p00; b = p10; c = p01; } else { a = p10; b = p11; c = p01; }
        }
        else if (t == 0) { a = p00; b = p10; c = p11; }
        else { a = p00; b = p11; c = p01; }
    }

    static readonly Color Rouille = new(0.225f, 0.14f, 0.09f), Paille = new(0.235f, 0.19f, 0.13f), Olive = new(0.16f, 0.15f, 0.105f),
        Vase = new(0.095f, 0.09f, 0.082f), Mousse = new(0.165f, 0.155f, 0.10f), Sable = new(0.46f, 0.375f, 0.295f), SableOmbre = new(0.36f, 0.295f, 0.24f),
        Humus = new(0.15f, 0.135f, 0.105f), Roche = new(0.205f, 0.205f, 0.215f), Greve = new(0.215f, 0.205f, 0.195f), Fond = new(0.075f, 0.075f, 0.072f);

    Color Couleur(Vector3 a, Vector3 b, Vector3 c, int i, int j, int t)
    {
        var m = (a + b + c) / 3f;
        var n = (c - a).Cross(b - a).Normalized();
        Span<float> w = stackalloc float[4];
        Poids(m.X, m.Z, w);
        float n1 = Bruit.Fbm(m.X / 19f, m.Z / 19f, 2, _graine + 71) * 0.5f + 0.5f, n2 = Bruit.Perlin(m.X / 8f, m.Z / 8f, _graine + 73) * 0.5f + 0.5f;
        var prairie = Olive.Lerp(Paille, Bruit.Lisse(0.35f, 0.65f, n1)).Lerp(Rouille, Bruit.Lisse(0.5f, 0.75f, n2) * 0.8f);
        var marais = Vase.Lerp(Mousse, Bruit.Lisse(0.25f, 0.9f, m.Y) * (0.5f + 0.5f * n2));
        var desert = SableOmbre.Lerp(Sable, n1);
        var bosquet = Humus.Lerp(Olive, n2 * 0.7f);
        var col = prairie * w[0] + marais * w[1] + desert * w[2] + bosquet * w[3];
        float r = new Vector2(m.X, m.Z).Length();
        col = col.Lerp(Greve, Bruit.Lisse(1.5f, 0.5f, m.Y) * Bruit.Lisse(150, 172, r));
        col = col.Lerp(Roche, Bruit.Lisse(0.86f, 0.74f, n.Y) * (1f - 0.92f * w[2]));
        col = col.Lerp(Fond, Bruit.Lisse(0.15f, -0.6f, m.Y));
        col = Facettes.Nuance(col, 0.88f + 0.24f * Bruit.Alea(i * 2 + t, j, 5));
        col.A = 1;
        return col;
    }

    // ---------- Requêtes ----------

    /// <summary>Hauteur exacte du maillage (mêmes triangles que l'affichage et la collision).</summary>
    public float HeightAt(float x, float z)
    {
        int ci = Mathf.FloorToInt((x + Demi) / Pas), cj = Mathf.FloorToInt((z + Demi) / Pas);
        if (ci < 1 || cj < 1 || ci >= Cellules - 1 || cj >= Cellules - 1) return -11f;
        if (Cellule(ci, cj, x, z, out var y)) return y;
        for (int i = ci - 1; i <= ci + 1; i++) for (int j = cj - 1; j <= cj + 1; j++)
            if ((i != ci || j != cj) && Cellule(i, j, x, z, out y)) return y;
        return _p[ci, cj].Y;
    }

    bool Cellule(int i, int j, float x, float z, out float y)
    {
        for (int t = 0; t < 2; t++)
        {
            Triangle(i, j, t, out var a, out var b, out var c);
            float d = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
            if (Mathf.Abs(d) < 1e-9f) continue;
            float u = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / d;
            float v = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / d;
            if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
            y = u * a.Y + v * b.Y + (1 - u - v) * c.Y;
            return true;
        }
        y = 0;
        return false;
    }

    public Vector3 NormalAt(float x, float z, float e = 0.9f) =>
        new Vector3(HeightAt(x - e, z) - HeightAt(x + e, z), 2 * e, HeightAt(x, z - e) - HeightAt(x, z + e)).Normalized();

    /// <summary>Eau douce (buvable) : marais et ruisseau, pas la mer.</summary>
    public bool EauDouce(float x, float z) => HeightAt(x, z) < -0.05f && x * x + z * z < 158f * 158f;
}
