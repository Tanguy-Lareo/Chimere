using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

public enum Zone { Prairie, Marais, Desert, Bosquet, Jungle, Savane, Neige, Lagon, Champignons, Mer }

/// <summary>
/// Île procédurale : carte de hauteur (bruit + masque insulaire + biomes), maillage facetté à grille
/// irrégulière, collision. Le niveau de l'eau (mer et marais) est y = 0. Nord = -Z, est = +X.
/// </summary>
public partial class Ile : Node3D
{
    public const float NiveauEau = 0f;
    public const int Cellules = 288;
    public const float Pas = 2.5f;
    public const float Demi = Cellules * Pas / 2f;
    const int Morceau = 24;

    /// <summary>Rayon moyen de la côte.</summary>
    public const float Cote = 292f;

    public static readonly Vector2 CentreMarais = Biomes.Tous[(int)Zone.Marais].Centre, CentreDesert = Biomes.Tous[(int)Zone.Desert].Centre,
        CentreBosquet = Biomes.Tous[(int)Zone.Bosquet].Centre, CentreNeige = Biomes.Tous[(int)Zone.Neige].Centre;
    public static readonly Vector2 Depart = new(4, 12);

    readonly int _graine;
    readonly Vector3[,] _p = new Vector3[Cellules + 1, Cellules + 1];

    public Ile() : this(20261) { }
    public Ile(int graine) { _graine = graine; Name = "Ile"; }

    // ---------- Fonctions continues ----------

    /// <summary>Poids des biomes (somme = 1), frontières déformées par du bruit. w : Biomes.Nb cases.</summary>
    public void Poids(float x, float z, Span<float> w)
    {
        float wx = x + 26f * Bruit.Fbm(x / 62f, z / 62f, 2, _graine + 5), wz = z + 26f * Bruit.Fbm(x / 62f, z / 62f, 2, _graine + 9);
        float s = w[0] = 1f;
        for (int i = 1; i < Biomes.Nb; i++)
        {
            var b = Biomes.Tous[i];
            float dx = wx - b.Centre.X, dz = wz - b.Centre.Y;
            // Le bosquet s'étire jusqu'aux falaises du nord.
            if (i == (int)Zone.Bosquet && dz < 0) dz *= 0.6f;
            s += w[i] = Mathf.Exp(Mathf.Min((b.Rayon - Mathf.Sqrt(dx * dx + dz * dz)) / b.Fondu, 12f));
        }
        for (int i = 0; i < Biomes.Nb; i++) w[i] /= s;
    }

    /// <summary>Submersion par la mer : 0 à l'intérieur des terres, 1 au large.</summary>
    public float Mer(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        if (r < 190f) return 0;
        float cx = x / r, cz = z / r, nord = Bruit.Lisse(0.84f, 0.98f, -cz);
        float bord = Cote - 46f * nord + 34f * Bruit.Fbm(cx * 1.7f + 7, cz * 1.7f + 3, 3, _graine + 61);
        float large = Mathf.Lerp(46f, 13f, nord);
        return Bruit.Lisse(bord - large, bord + large * 0.45f, r);
    }

    public Zone ZoneAt(float x, float z)
    {
        if (Mer(x, z) > 0.3f && HeightAt(x, z) < -0.5f) return Zone.Mer;
        Span<float> w = stackalloc float[Biomes.Nb];
        Poids(x, z, w);
        int best = 0;
        for (int i = 1; i < w.Length; i++) if (w[i] > w[best]) best = i;
        return (Zone)best;
    }

    /// <summary>Axe du ruisseau qui relie le marais à la côte sud ; renvoie la distance à son lit.</summary>
    static float DistRuisseau(float x, float z)
    {
        if (z < 0 || z > 222) return 999;
        float cx = -46f + 26f * Mathf.Sin(z / 27f) + z * 0.22f;
        float pente = 26f / 27f * Mathf.Cos(z / 27f) + 0.22f;
        return Mathf.Abs(x - cx) / Mathf.Sqrt(1 + pente * pente);
    }

    /// <summary>Altitude du lac gelé des cimes, parfaitement plat.</summary>
    public const float AltitudeLac = 14.2f;

    float Hauteur(float x, float z)
    {
        Span<float> w = stackalloc float[Biomes.Nb];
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

        // Mares de la jungle et de la vallée des spores.
        float mare = Bruit.Lisse(-0.34f, -0.62f, Bruit.Perlin(x / 31f, z / 31f, g + 81));
        float jungle = Mathf.Lerp(3.0f + 3.6f * Bruit.Fbm(x / 34f, z / 34f, 3, g + 83), -1.15f, mare);
        float spores = Mathf.Lerp(3.2f + 3.0f * Bruit.Fbm(x / 27f, z / 27f, 3, g + 85), -1.0f, mare);
        float savane = 2.7f + 1.7f * Bruit.Fbm(x / 64f, z / 64f, 3, g + 87);

        // Cimes : un massif crêté autour d'un lac gelé.
        float dn = new Vector2(x, z).DistanceTo(CentreNeige) + 9f * Bruit.Perlin(x / 26f, z / 26f, g + 91);
        float crete = 1f - Mathf.Abs(Bruit.Perlin(x / 30f, z / 30f, g + 93));
        float neige = 3.4f + 12.5f * Bruit.Lisse(96, 30, dn) + 4.6f * crete * crete * Bruit.Lisse(24, 46, dn);
        neige = Mathf.Lerp(AltitudeLac, neige, Bruit.Lisse(20, 31, dn));

        float lagon = -0.75f + 3.1f * Bruit.Fbm(x / 27f, z / 27f, 3, g + 95);

        float h = prairie * w[0] + marais * w[1] + desert * w[2] + bosquet * w[3] + jungle * w[4] + savane * w[5] + neige * w[6] + lagon * w[7] + spores * w[8];

        float dr = DistRuisseau(x, z) + 1.6f * Bruit.Perlin(x / 9f, z / 9f, g + 51);
        if (dr < 16f) h = Mathf.Lerp(Mathf.Min(h, -0.75f), h, Bruit.Lisse(1.5f, 11f, dr));

        // Masque insulaire : falaises au nord, grèves ailleurs.
        return Mathf.Lerp(h, -11f, Mer(x, z));
    }

    /// <summary>Distance au sentier le plus proche : du point de départ vers chaque biome, en ondulant.</summary>
    public float Sentier(float x, float z)
    {
        float mieux = 99f; var p = new Vector2(x, z);
        for (int i = 1; i < Biomes.Nb; i++)
        {
            var v = Biomes.Tous[i].Centre - Depart; float l = v.Length(); v /= l;
            float s = (p - Depart).Dot(v);
            if (s < -2f || s > l * 0.92f) continue;
            float cote = (p - Depart).Dot(new Vector2(-v.Y, v.X)) - (9f * Mathf.Sin(s / 23f + i) + 3f * Mathf.Sin(s / 9f + i * 2)) * Bruit.Lisse(0, 30, s);
            mieux = Mathf.Min(mieux, Mathf.Abs(cote) + 2.5f * Bruit.Lisse(0.75f, 0.92f, s / l));
        }
        return mieux;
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
                    // Teintes fondues d'un sommet à l'autre ; chaque facette garde sa petite nuance.
                    var n = (c - a).Cross(b - a).Normalized(); float nu = 0.93f + 0.14f * Bruit.Alea(i * 2 + t, j, 5);
                    f.Tri(a, b, c, Couleur(a, n, nu), Couleur(b, n, nu), Couleur(c, n, nu));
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

    static readonly Color Vase = new(0.20f, 0.18f, 0.14f), Glace = new(0.60f, 0.76f, 0.86f, 0.12f);

    /// <summary>Couleur d'une facette. L'alpha porte la matité : 1 = mat, 0 = glace.</summary>
    Color Couleur(Vector3 m, Vector3 n, float nuance)
    {
        Span<float> w = stackalloc float[Biomes.Nb];
        Poids(m.X, m.Z, w);
        float n1 = Bruit.Lisse(0.35f, 0.65f, Bruit.Fbm(m.X / 19f, m.Z / 19f, 2, _graine + 71) * 0.5f + 0.5f), n2 = Bruit.Lisse(0.55f, 0.80f, Bruit.Perlin(m.X / 8f, m.Z / 8f, _graine + 73) * 0.5f + 0.5f) * 0.8f;
        var col = Biomes.Fond(w, x => x.Sol1.Lerp(x.Sol2, n1).Lerp(x.Tache, n2));
        // Terre battue des sentiers, à peine marquée sur le sable et la neige.
        float piste = Bruit.Lisse(2.9f, 1.0f, Sentier(m.X, m.Z)) * (1f - 0.7f * w[(int)Zone.Desert]) * (1f - 0.75f * w[(int)Zone.Neige]) * (1f - 0.6f * w[(int)Zone.Marais]);
        col = col.Lerp(new Color(0.55f, 0.42f, 0.28f).Lerp(Biomes.Fond(w, x => x.Tache) * 1.18f, 0.55f), piste * 0.9f);
        // Grèves, parois rocheuses, fonds : le sable reste clair sous l'eau du lagon, la vase est noire ailleurs.
        col = col.Lerp(Biomes.Fond(w, x => x.Greve), Bruit.Lisse(1.7f, 0.6f, m.Y) * Mathf.Max(Bruit.Lisse(0.0f, 0.06f, Mer(m.X, m.Z)), w[(int)Zone.Lagon]));
        float raide = Bruit.Lisse(0.86f, 0.74f, n.Y) * (1f - 0.92f * w[(int)Zone.Desert]);
        col = col.Lerp(Biomes.Fond(w, x => x.Roche), raide);
        float clair = Mathf.Max(w[(int)Zone.Lagon], Bruit.Lisse(0.02f, 0.12f, Mer(m.X, m.Z)) * 0.8f);
        col = col.Lerp(Vase * (1f - 0.55f * w[(int)Zone.Marais]), Bruit.Lisse(0.15f, -0.6f, m.Y) * (1f - clair));
        col = Facettes.Nuance(col, nuance);
        col.A = 1;
        if (w[(int)Zone.Neige] > 0.9f && n.Y > 0.9995f && Mathf.Abs(m.Y - AltitudeLac) < 0.02f) col = Glace.Lerp(new Color(0.74f, 0.86f, 0.93f, 0.2f), n1 * 0.8f);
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

    /// <summary>Eau douce (buvable) : marais, ruisseau et mares ; ni la mer, ni le lagon.</summary>
    public bool EauDouce(float x, float z) => HeightAt(x, z) < -0.05f && !Salee(x, z);

    public bool Salee(float x, float z)
    {
        if (Mer(x, z) > 0.02f) return true;
        Span<float> w = stackalloc float[Biomes.Nb];
        Poids(x, z, w);
        return w[(int)Zone.Lagon] > 0.5f;
    }

    /// <summary>Teinte de l'eau sur l'île, et sa turbidité en alpha (÷ 3). Le bord de la carte est la mer.</summary>
    public ImageTexture CarteEau()
    {
        const int n = 160;
        var oct = new byte[n * n * 4];
        Parallel.For(0, n, j =>
        {
            Span<float> w = stackalloc float[Biomes.Nb];
            for (int i = 0; i < n; i++)
            {
                float x = ((i + 0.5f) / n * 2 - 1) * Demi, z = ((j + 0.5f) / n * 2 - 1) * Demi;
                Poids(x, z, w);
                float r = new Vector2(x, z).Length(), mer = Mathf.Max(Bruit.Lisse(0.05f, 0.9f, Mer(x, z)), Bruit.Lisse(Cote, Cote + 40, r)), trouble = 0;
                for (int k = 0; k < Biomes.Nb; k++) trouble += w[k] * Biomes.Tous[k].Trouble;
                var c = Biomes.Fond(w, b => b.Eau).Lerp(Biomes.EauMer, mer);
                trouble = Mathf.Lerp(trouble, 0.35f, mer);
                int o = (j * n + i) * 4;
                oct[o] = (byte)(c.R * 255); oct[o + 1] = (byte)(c.G * 255); oct[o + 2] = (byte)(c.B * 255); oct[o + 3] = (byte)(trouble / 3f * 255);
            }
        });
        return ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgba8, oct));
    }
}
