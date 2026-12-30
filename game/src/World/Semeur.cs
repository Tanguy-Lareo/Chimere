using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Un modèle du catalogue : jusqu'à trois matières, un obstacle éventuel, des fruits.</summary>
public partial class Modele
{
    public Facettes Bois, Feuilles, Lueur;
    public readonly List<Mesh> Mailles = new();
    /// <summary>Matière imposée (herbes) ; nulle : solide, feuillage, lueur.</summary>
    public Material Matiere;
    /// <summary>Brin souple, que sa matière efface avec la distance : sa portée suit la qualité choisie.</summary>
    public bool Souple;
    /// <summary>Matière de la partie lumineuse, si ce n'est pas la lueur ordinaire (cristaux).</summary>
    public Material Eclat;
    /// <summary>Cime qui attire la foudre (m au-dessus du pied, 0 : aucune) ; couleur de la lumière portée alentour.</summary>
    public float Cime; public Color Foyer = new(0, 0, 0, 0);
    public float RayonTronc, HauteurTronc, Portee = 270f;
    public bool Ombre = true;
    public List<Vector3> Fruits = new();
    /// <summary>Enveloppe de collision d'un rocher, ou triangles d'un grand relief.</summary>
    public Vector3[] Convexe; public bool Concave;
}

/// <summary>Tous les modèles de décor d'une planète, teintés par sa flore. Construits une fois, partagés par les parcelles.</summary>
public partial class Catalogue
{
    public readonly List<Modele> Tous = new();
    public int[] Morts, Chenes, Fruitiers, Acacias, Baobabs, Geants, Palmiers, PalmiersJungle, Sapins, Cactus, Champignons, ChampisMoyens, Rochers, Cailloux, Mesas, MesasPetites, Pics, Basaltes,
        Cristaux, Termitieres, Coriaces, CoriacesSombres, Carcasses, Cranes, Fougeres, GrandesFeuilles, Buissons, BuissonsSecs, Fleurs, Epis, FleursHautes, Nenuphars, Calcines, Bombes, BasaltesNoirs, Cheminees, Croutes, Blanchis, GrandsCristaux, CristauxMoyens, ArbresCristal, Eclats, Fendus, Paratonnerres, Fulgurites, Coraux, Bouquets, Herbe, HerbeLoin, HerbeHaute, Roseaux;
    public Mesh Fruit;
    public Material Solide, Feuillage, Lueur;

    int[] Ajoute(int n, Func<int, Modele> f)
    {
        var r = new Modele[n]; Parallel.For(0, n, i => { bool avant = Facettes.Allege; Facettes.Allege = true; try { r[i] = f(i); } finally { Facettes.Allege = avant; } });
        Tous.AddRange(r); return Enumerable.Range(Tous.Count - n, n).ToArray();
    }
    static Modele De(ModelePlante p, float portee = 270f) => new() { Bois = p.Bois, Feuilles = p.Feuilles, Lueur = p.Lueur, RayonTronc = p.RayonTronc, HauteurTronc = p.HauteurTronc, Fruits = p.Fruits, Portee = portee };
    static Modele Dur(Facettes f, float portee, bool ombre = true) => new() { Bois = f, Portee = portee, Ombre = ombre };
    static Modele Vert(Facettes f, float portee, bool ombre = true) => new() { Feuilles = f, Portee = portee, Ombre = ombre };
    static Modele Brin(Facettes f, Material m, float portee) => new() { Bois = f, Matiere = m, Portee = portee, Ombre = false, Souple = true };

    public Catalogue(Planete p, Func<float, float, ShaderMaterial> matHerbe, Material solide, Material feuillage, Material lueur, Material cristal)
    {
        Solide = solide; Feuillage = feuillage; Lueur = lueur;
        Morts = Ajoute(7, i => { var a = Modeles.Arbre(500 + i * 13, 8.5f + i % 4 * 1.7f, 0.42f + 0.07f * (i % 3), 0.25f, new Color(0.19f, 0.175f, 0.16f)); return new Modele { Bois = a.Bois, RayonTronc = a.RayonTronc, HauteurTronc = a.HauteurTronc }; });
        Chenes = Ajoute(5, i => De(Modeles.Feuillu(1100 + i * 17, 9.5f + i % 3 * 1.6f, 0.52f + 0.07f * (i % 2), new Color(0.36f, 0.26f, 0.19f), new Color[] { new(0.38f, 0.48f, 0.17f), new(0.46f, 0.50f, 0.18f), new(0.34f, 0.43f, 0.17f), new(0.56f, 0.49f, 0.18f), new(0.42f, 0.47f, 0.18f) }[i], 1.05f)));
        Fruitiers = Ajoute(5, i => De(Modeles.Feuillu(900 + i * 7, 7.4f + i % 3 * 1.1f, 0.60f + 0.08f * (i % 2), new Color(0.33f, 0.24f, 0.18f), new Color[] { new(0.30f, 0.41f, 0.15f), new(0.36f, 0.45f, 0.16f), new(0.27f, 0.37f, 0.16f), new(0.40f, 0.44f, 0.16f), new(0.32f, 0.42f, 0.18f) }[i], 0.95f)));
        Acacias = Ajoute(5, i => De(Modeles.Acacia(70 + i, 5.6f + i * 0.8f)));
        Baobabs = Ajoute(2, i => De(Modeles.Baobab(80 + i, 11f + i * 3f)));
        Geants = Ajoute(5, i => De(Modeles.Geant(140 + i, 17f + i * 2.2f), 300f));
        Palmiers = Ajoute(5, i => De(Modeles.Palmier(160 + i, 6f + i * 0.9f, new Color(0.36f, 0.50f, 0.17f))));
        PalmiersJungle = Ajoute(3, i => De(Modeles.Palmier(170 + i, 4.5f + i * 1.2f, new Color(0.22f, 0.43f, 0.14f))));
        Sapins = Ajoute(5, i => De(Modeles.Sapin(180 + i, 6.5f + i * 1.5f, 0.75f)));
        Cactus = Ajoute(4, i => De(Modeles.Cactus(190 + i, 2.6f + i * 0.7f), 190f));
        Color[] chap = { new(0.42f, 0.18f, 0.27f), new(0.20f, 0.33f, 0.40f), new(0.56f, 0.25f, 0.19f), new(0.32f, 0.24f, 0.42f), new(0.20f, 0.38f, 0.34f), new(0.48f, 0.33f, 0.24f) };
        Color[] lue = { new(0.90f, 0.46f, 0.50f), new(0.36f, 0.84f, 0.86f), new(0.96f, 0.64f, 0.32f), new(0.62f, 0.56f, 0.90f), new(0.46f, 0.90f, 0.62f), new(0.92f, 0.78f, 0.44f) };
        Champignons = Ajoute(6, i => De(Modeles.Champignon(210 + i, 5.5f + i * 1.5f, chap[i], lue[i], i % 2 == 0 ? 1.05f : 0.7f)));
        ChampisMoyens = Ajoute(6, i => De(Modeles.Champignon(230 + i, 1.5f + i * 0.35f, chap[(i + 2) % 6], lue[(i + 2) % 6], 1.2f), 170f));
        Color[] ch = { new(0.46f, 0.20f, 0.28f), new(0.22f, 0.38f, 0.44f), new(0.60f, 0.32f, 0.20f) }, lu = { new(0.92f, 0.50f, 0.52f), new(0.40f, 0.92f, 0.88f), new(0.98f, 0.70f, 0.36f) };
        Bouquets = Ajoute(3, i => new Modele { Lueur = Modeles.Bouquet(3 + i, ch[i], lu[i]).Lueur, Portee = 100f, Ombre = false });

        // Rochers gris : la teinte du pays vient de l'instance.
        var gris = new Color(0.46f, 0.455f, 0.46f);
        Rochers = Ajoute(12, i => { var r = Modeles.Rocher(300 + i * 7, new Vector3(1, 0.5f + 0.09f * (i % 4), 0.68f + 0.09f * (i % 5)), 13 + i % 6, gris); return new Modele { Bois = r.Forme, Convexe = r.Points, Portee = 240f }; });
        Cailloux = Ajoute(4, i => Dur(Modeles.Rocher(60 + i, new Vector3(1, 0.62f, 0.85f), 11, gris).Forme, 85f, false));
        Mesas = Ajoute(4, i => new Modele { Bois = Modeles.Mesa(40 + i, 11 + i * 3, 17 + i * 5), Concave = true, RayonTronc = 11 + i * 3, Portee = 520f });
        MesasPetites = Ajoute(4, i => new Modele { Bois = Modeles.Mesa(60 + i, 4 + i, 6 + i * 2), Concave = true, RayonTronc = 4 + i, Portee = 380f });
        Pics = Ajoute(4, i => new Modele { Bois = Modeles.Pic(20 + i, 10 + i * 3, 22 + i * 8), Concave = true, RayonTronc = 10 + i * 3, Portee = 560f });
        Basaltes = Ajoute(5, i => new Modele { Bois = Modeles.Basalte(320 + i, 5 + i * 2.4f, 1.2f + i * 0.1f, 8 + i * 5, 1.35f), Concave = true, RayonTronc = 5 + i * 2.4f, Portee = 520f });
        Cristaux = Ajoute(4, i => new Modele { Bois = Modeles.Cristaux(10 + i, 1.8f + i * 0.5f), RayonTronc = 0.35f, HauteurTronc = 0.8f, Portee = 170f });
        Termitieres = Ajoute(3, i => new Modele { Bois = Modeles.Termitiere(10 + i, 1.7f + i * 0.6f), RayonTronc = 0.45f, HauteurTronc = 0.75f, Portee = 170f });
        Carcasses = Ajoute(3, i => Dur(Modeles.Carcasse(1 + i, 0.8f + i * 0.4f), 200f));
        Cranes = Ajoute(3, i => Dur(Modeles.Crane(20 + i), 90f));
        Coriaces = Ajoute(3, i => Dur(Modeles.PlanteCoriace(70 + i), 130f));
        // Variété des pays hostiles : feuilles presque noires, pointes rousses.
        CoriacesSombres = Ajoute(3, i => Dur(Modeles.PlanteCoriace(170 + i).Repeint(c => new Color(0.10f, 0.075f, 0.07f).Lerp(new Color(0.46f, 0.22f, 0.12f), Mathf.Clamp(c.Luminance * 1.3f, 0, 1)) with { A = c.A }), 130f));

        Fougeres = Ajoute(3, i => Vert(Modeles.Fougere(20 + i, new Color(0.26f, 0.46f, 0.15f)), 85f, false));
        GrandesFeuilles = Ajoute(3, i => Vert(Modeles.GrandesFeuilles(30 + i, new Color(0.27f, 0.50f, 0.16f)), 115f));
        Buissons = Ajoute(3, i => Vert(Modeles.Buisson(40 + i, new Color(0.35f, 0.44f, 0.17f)), 115f));
        BuissonsSecs = Ajoute(3, i => Vert(Modeles.Buisson(50 + i, new Color(0.56f, 0.46f, 0.22f)), 115f));
        Nenuphars = Ajoute(4, i => Dur(Modeles.Nenuphar(i), 85f, false));
        Color[] cor = { new(0.92f, 0.42f, 0.38f), new(0.95f, 0.64f, 0.34f), new(0.82f, 0.44f, 0.70f), new(0.90f, 0.82f, 0.62f), new(0.46f, 0.52f, 0.86f) };
        Coraux = Ajoute(10, i => Dur(Modeles.Corail(90 + i, cor[i / 2]), 75f, false));

        // ---------- Biomes spéciaux ----------
        static float Cime(Facettes f) { float h = 0; foreach (var v in f.V) h = Mathf.Max(h, v.Y); return h; }
        Calcines = Ajoute(6, i => { var m = De(Modeles.Calcine(700 + i, 5.5f + i * 0.9f), 300f); m.Cime = Cime(m.Bois); return m; });
        Bombes = Ajoute(5, i => De(Modeles.Bombe(720 + i, 0.8f + i * 0.45f), 200f));
        BasaltesNoirs = Ajoute(5, i => { var f = Modeles.Basalte(740 + i, 4 + i * 1.8f, 1.05f + i * 0.08f, 5 + i * 3.6f, 1.25f, 0.42f); return new Modele { Bois = f, Concave = true, RayonTronc = 4 + i * 1.8f, Portee = 520f }; });
        Cheminees = Ajoute(5, i => De(Modeles.Cheminee(760 + i, 1.5f + i * 0.65f), 260f));
        Croutes = Ajoute(4, i => Dur(Modeles.Croute(780 + i), 90f, false));
        Blanchis = Ajoute(4, i => { var a = Modeles.Arbre(800 + i * 13, 6.5f + i * 1.1f, 0.30f + 0.05f * i, 0.1f, new Color(0.62f, 0.57f, 0.47f)); return new Modele { Bois = a.Bois, RayonTronc = a.RayonTronc, HauteurTronc = a.HauteurTronc }; });
        Color[] cc = { new(0.26f, 0.55f, 0.80f), new(0.42f, 0.32f, 0.76f), new(0.22f, 0.68f, 0.72f), new(0.32f, 0.39f, 0.80f), new(0.50f, 0.30f, 0.68f), new(0.27f, 0.49f, 0.80f) }, cs = { new(0.46f, 0.33f, 0.78f), new(0.28f, 0.64f, 0.78f), new(0.37f, 0.42f, 0.80f), new(0.70f, 0.34f, 0.60f), new(0.30f, 0.52f, 0.80f), new(0.22f, 0.72f, 0.68f) };
        GrandsCristaux = Ajoute(6, i => { var m = De(Modeles.GrandCristal(820 + i, 7f + i * 2.0f, cc[i], cs[i]), 420f); m.Eclat = cristal; m.Foyer = cc[i]; return m; });
        CristauxMoyens = Ajoute(6, i => { var m = De(Modeles.GrandCristal(840 + i, 1.5f + i * 0.55f, cc[(i + 3) % 6], cs[(i + 3) % 6]), 230f); m.Eclat = cristal; return m; });
        ArbresCristal = Ajoute(6, i => { var m = De(Modeles.ArbreCristal(860 + i, 6f + i * 1.0f, cc[(i + 1) % 6], cs[(i + 1) % 6]), 330f); m.Eclat = cristal; return m; });
        Eclats = Ajoute(4, i => new Modele { Lueur = Modeles.Eclats(880 + i, cc[i]), Portee = 95f, Ombre = false });
        Fendus = Ajoute(6, i => { var m = De(Modeles.Fendu(900 + i, 6.5f + i * 0.9f), 300f); m.Cime = Cime(m.Bois); return m; });
        Paratonnerres = Ajoute(5, i => { var m = De(Modeles.Paratonnerre(920 + i, 6f + i * 2.1f), 460f); m.Cime = Cime(m.Bois); return m; });
        Fulgurites = Ajoute(5, i => De(Modeles.Fulgurite(940 + i, 1.1f + i * 0.42f), 170f));

        // La flore prend la teinte de la planète ; roches, os et lueurs gardent la leur.
        foreach (var m in Tous) foreach (var f in new[] { m.Bois, m.Feuilles }) f?.Repeint(p.Flore);

        var tige = matHerbe(70f, 0.07f);
        Fleurs = Ajoute(3, i => Brin(Modeles.Fleurs(60 + i, 0.40f, 6, false), tige, 70f));
        Epis = Ajoute(3, i => Brin(Modeles.Fleurs(70 + i, 0.62f, 5, true), tige, 70f));
        FleursHautes = Ajoute(3, i => Brin(Modeles.Fleurs(80 + i, 0.70f, 5, true), tige, 70f));
        var pres = matHerbe(58f, 0.11f); var loin = matHerbe(120f, 0.07f); loin.SetShaderParameter("approche", 43f); var haute = matHerbe(80f, 0.10f); var ros = matHerbe(105f, 0.05f);
        Herbe = Ajoute(3, i => Brin(Modeles.Touffe(200 + i, 12, 0.46f, 0.36f, 0.030f, true), pres, 62f));
        HerbeLoin = Ajoute(1, i => Brin(Modeles.Touffe(210, 8, 0.52f, 0.75f, 0.10f, false), loin, 125f));
        HerbeHaute = Ajoute(2, i => Brin(Modeles.Touffe(220 + i, 11, 1.15f, 0.26f, 0.048f, true), haute, 85f));
        Roseaux = Ajoute(3, i => Brin(Modeles.Roseaux(230 + i), ros, 110f));

        Marins(p);
        foreach (var ids in new[] { Herbe, HerbeLoin, HerbeHaute, Roseaux, HerbeMarine, HerbeMarineLoin }) foreach (int i in ids) Tous[i].Tapis = true;
        // Les maillages se créent sur le fil principal ; les formes de loin, à la première rencontre.
        foreach (var m in Tous)
        {
            void M(Facettes f, Material mat) { if (f is { V.Count: > 0 }) m.Mailles.Add(f.Maillage(mat)); }
            M(m.Bois, m.Matiere ?? solide); M(m.Feuilles, feuillage); M(m.Lueur, m.Eclat ?? lueur);
            m.Prepare(m.Matiere ?? solide, feuillage, m.Eclat ?? lueur);
        }
        Fruit = Modeles.Fruit(3).Maillage(solide);
    }
}

/// <summary>Ce qu'une parcelle porte, en coordonnées de la planète. Calculé hors du fil principal, sans toucher à la scène.</summary>
public class Semences
{
    /// <summary>Exemplaires par modèle : base (9), origine (3), couleur (4), dans l'ordre attendu par MultiMesh.</summary>
    public readonly Dictionary<(int modele, int quart), List<float>> Lots = new();
    public readonly List<(int modele, Transform3D t)> Obstacles = new();
    public readonly List<(string aliment, Transform3D t, int modele)> Vivres = new();
    public readonly List<(Vector3 p, float large, float haut)> Brumes = new();
    public readonly List<(Vector3 p, float r)> Occupe = new();
    public Facettes Lianes = new();
    /// <summary>Cimes qui attirent la foudre ; objets qui éclairent alentour (position, couleur).</summary>
    public readonly List<Vector3> Cimes = new(); public readonly List<(Vector3 p, Color c)> Foyers = new();
    /// <summary>Origine des lots : centre de la parcelle.</summary>
    public Vector3 Centre;

    public void Ajoute(int modele, Transform3D t, Color c, int quart = 0)
    {
        ref var l = ref CollectionsMarshal.GetValueRefOrAddDefault(Lots, (modele, quart), out _); l ??= new();
        var o = t.Origin - Centre; ref readonly var b = ref t.Basis; int n = l.Count; CollectionsMarshal.SetCount(l, n + 16); var s = CollectionsMarshal.AsSpan(l)[n..];
        s[15] = c.A; s[0] = b.X.X; s[1] = b.Y.X; s[2] = b.Z.X; s[3] = o.X; s[4] = b.X.Y; s[5] = b.Y.Y; s[6] = b.Z.Y; s[7] = o.Y; s[8] = b.X.Z; s[9] = b.Y.Z; s[10] = b.Z.Z; s[11] = o.Z; s[12] = c.R; s[13] = c.G; s[14] = c.B;
    }
}

/// <summary>Champs lus aux sommets d'une parcelle : biomes, mer, sentier, pente, altitude.</summary>
public class Champs
{
    public const int L = Planete.C + 1;
    public readonly float[] W = new float[L * L * Biomes.Nb], Mer = new float[L * L], Sentier = new float[L * L], Aplomb = new float[L * L], Alt = new float[L * L];
    /// <summary>Un biome spécial est présent ici.</summary>
    public readonly bool Speciale;
    public readonly Vector3[] P; public readonly Vector3[] N = new Vector3[L * L];

    public Champs(Planete pl, int f, int a, int b)
    {
        P = pl.Parcelle(f, a, b);
        for (int i = 0; i < L; i++) for (int j = 0; j < L; j++)
        {
            int k = i * L + j; var d = P[k].Normalized();
            pl.Poids(d, W.AsSpan(k * Biomes.Nb, Biomes.Nb), out _); foreach (var z in Biomes.Speciaux) Speciale |= W[k * Biomes.Nb + (int)z] > 0.01f;
            Mer[k] = pl.Mer(d); Sentier[k] = pl.Sentier(d); Alt[k] = P[k].Length() - pl.Rayon;
            var u = P[Mathf.Min(i + 1, L - 1) * L + j] - P[Mathf.Max(i - 1, 0) * L + j]; var v = P[i * L + Mathf.Min(j + 1, L - 1)] - P[i * L + Mathf.Max(j - 1, 0)];
            var n = u.Cross(v).Normalized(); if (n.Dot(d) < 0) n = -n;
            N[k] = n; Aplomb[k] = n.Dot(d); Alt[k] = pl.Merveilles.Vue(d, Alt[k]);
        }
    }
    public ReadOnlySpan<float> Poids(int k) => W.AsSpan(k * Biomes.Nb, Biomes.Nb);
}

/// <summary>Sème le décor d'une parcelle : toujours le même pour la même planète.</summary>
public partial class Semeur
{
    readonly Planete _p; readonly Catalogue _c; readonly int _f, _a, _b;
    Random _r; Champs _ch; Semences _s; bool _merveille;

    Semeur(Planete p, Catalogue c, int f, int a, int b) { _p = p; _c = c; _f = f; _a = a; _b = b; }

    float A(float a, float b) => a + (float)_r.NextDouble() * (b - a);
    /// <summary>Case du dernier point tiré, sur seize : les herbes y changent de forme ensemble.</summary>
    int _case;
    int Un(int[] m) => m[_r.Next(m.Length)];

    /// <summary>Tire un point dans la parcelle (ou un quart) ; rend le sommet le plus proche, où lire les champs.</summary>
    Vector3 Point(out int k, int quart = -1)
    {
        float u = A(0, 1), v = A(0, 1);
        if (quart >= 0) { u = (u + quart % 2) / 2; v = (v + quart / 2) / 2; }
        _case = (int)Mathf.Min(u * 4, 3) + 4 * (int)Mathf.Min(v * 4, 3);
        k = Mathf.RoundToInt(u * Planete.C) * Champs.L + Mathf.RoundToInt(v * Planete.C);
        return _p.Direction(_f, (_a + u) / _p.NP * 2 - 1, (_b + v) / _p.NP * 2 - 1);
    }

    /// <summary>Vrai si une contrée spéciale touche cette parcelle : ses dangers restent dégagés.</summary>
    bool _dangers;

    bool Libre(Vector3 p, float r)
    {
        if (_dangers && _p.Danger(p.Normalized()) < 1.2f + r * 0.35f) return false;
        if (_merveille) { if (!_p.Merveilles.Libre(p, r)) return false; p = Sol(p.Normalized()); }
        foreach (var (q, s) in _s.Occupe) if (q.DistanceSquaredTo(p) < (r + s) * (r + s)) return false;
        return true;
    }

    Vector3 Sol(Vector3 d) => d * (_p.Rayon + _p.Altitude(d));

    /// <summary>Point le plus bas sous une emprise : rien ne flotte sur une pente.</summary>
    Vector3 Assise(Vector3 d, float r)
    {
        var b = Planete.Base(d); float h = _p.Altitude(d);
        for (int i = 0; i < 6; i++) h = Mathf.Min(h, _p.Altitude(d * _p.Rayon + (b.X * Mathf.Cos(i * 1.047f) + b.Z * Mathf.Sin(i * 1.047f)) * r));
        return d * (_p.Rayon + h);
    }

    static Basis Tourne(Vector3 haut, float tour) => Planete.Base(haut) * new Basis(Vector3.Up, tour);

    Semences Vide(int sel)
    {
        _r = new Random(unchecked(_p.Param.Graine * 92821 + _p.Cle(_f, _a, _b) * 131 + sel));
        _ch ??= new Champs(_p, _f, _a, _b);
        _s = new Semences { Centre = _p.Centre(_f, _a, _b) * _p.Rayon };
        _dangers = _p.Danger(_p.Centre(_f, _a, _b), 60f);
        // Les lieux et le point de départ restent dégagés.
        _merveille = _p.Merveilles.Pres(_s.Centre / _p.Rayon, 50f);
        foreach (var l in _p.Lieux) if (l.Merveille == null && l.Fond == null && l.Dir.DistanceTo(_s.Centre / _p.Rayon) * _p.Rayon < 75f + l.Emprise) _s.Occupe.Add((l.Dir * (_p.Rayon + l.Altitude), l.Emprise));
        foreach (var m in _p.Massifs) foreach (var e in m.Entrees) if (e.Dir.DistanceTo(_s.Centre / _p.Rayon) * _p.Rayon < 90f) for (int i = 0; i <= e.Fleur; i += 2) _s.Occupe.Add((_p.Sol(m.Plan.De(e.G.P[i])), e.G.L[i] + (i == 0 ? 6.5f : 4.5f)));
        // Le devant des bouches reste libre : on doit les voir, et une grande bête doit pouvoir en sortir.
        foreach (var m in _p.Massifs) foreach (var e in m.Entrees) if (e.Dir.DistanceTo(_s.Centre / _p.Rayon) * _p.Rayon < 90f) for (int i = 1; i < 4; i++) _s.Occupe.Add((_p.Sol(m.Plan.De(e.P - e.U * (7f * i))), e.Principale ? 7f : 5f));
        // Là où l'on arrive : le départ conseillé, et le point choisi sur le globe ou le nid où l'on renaît.
        _arrivees.Clear(); _arrivees.Add(_p.Sol(_p.Depart)); if (_p.Param.Arrivee is { } choisi) _arrivees.Add(_p.Sol(_p.Sauf(choisi.Normalized())));
        _arrivees.RemoveAll(a => a.DistanceTo(_s.Centre) > 130f); foreach (var a in _arrivees) _s.Occupe.Add((a, 3.4f));
        foreach (var (d, r) in _p.Secrets.Vides) if (d.DistanceTo(_s.Centre / _p.Rayon) * _p.Rayon < 75f + r) _s.Occupe.Add((_p.Sol(d), r));
        return _s;
    }

    // ---------- Grands objets : arbres, rochers, reliefs ----------

    /// <summary>Pose jusqu'à « nombre » arbres (moyenne par parcelle entièrement couverte par le biome).</summary>
    void Arbres(Zone zone, float nombre, int[] m, float emin, float emax, float libre, float solMin, float solMax, float pente = 0.86f, float amas = 0f, bool fruits = false, Func<Vector3, Color> teinte = null)
    {
        int n = (int)(nombre * 1.5f + A(0, 1));
        for (int i = 0; i < n; i++)
        {
            var d = Point(out int k); float w = _ch.Poids(k)[(int)zone], h = _ch.Alt[k];
            float t1 = A(0, 1), t2 = A(0, 1), e = A(emin, emax), tour = A(0, Mathf.Tau); int q = Un(m);
            if (t1 > w * w || h < solMin || h > solMax || _ch.Aplomb[k] < pente || _ch.Sentier[k] < 2.6f) continue;
            if (amas > 0 && t2 < amas && Bruit.Perlin(d * _p.Rayon / 23f, 88 + (int)zone) < 0.1f) continue;
            if (!Libre(d * (_p.Rayon + h), libre)) continue;
            Plante(q, d, e, tour, fruits, teinte?.Invoke(d));
        }
    }

    void Plante(int modele, Vector3 d, float ech, float tour, bool fruits, Color? teinte = null)
    {
        var m = _c.Tous[modele];
        var o = Assise(d, Mathf.Max(0.4f, m.RayonTronc * ech));
        var t = new Transform3D(Tourne(d, tour).Scaled(Vector3.One * ech), o);
        t.Basis = Tourne(d, tour) * Basis.FromScale(Vector3.One * ech);
        _s.Ajoute(modele, t, teinte ?? Colors.White);
        if (m.Cime > 0) _s.Cimes.Add(o + d * m.Cime * ech * 0.98f);
        if (m.Foyer.A > 0) _s.Foyers.Add((o + d * 2.2f * ech, m.Foyer * (teinte ?? Colors.White)));
        if (m.RayonTronc > 0) { _s.Obstacles.Add((modele, t)); _s.Occupe.Add((o, m.RayonTronc * ech * 1.6f)); }
        if (!fruits) return;
        int pose = 0;
        foreach (var f in m.Fruits)
        {
            if (pose >= 6) break;
            var g = t * f; var up = g.Normalized(); float ha = g.Length() - _p.Rayon - _p.Altitude(g) - 0.4f;
            // Un rameau chargé pend un peu plus bas.
            if (ha > 2.6f && A(0, 1) < 0.45f) { float b = Mathf.Min(A(0.3f, 1.3f), ha - 1.5f); var de = g; g -= up * b; ha -= b; _s.Lianes.Tube(new[] { de - _s.Centre, g - up * 0.02f - _s.Centre }, new[] { 0.018f, 0.012f }, 3, new Color(0.26f, 0.24f, 0.13f), _r); }
            if (ha < 1.2f || ha > 5.4f || A(0, 1) > 0.75f) continue;
            _s.Vivres.Add(("fruit", new Transform3D(Tourne(up, A(0, Mathf.Tau)) * Basis.FromScale(Vector3.One * A(0.95f, 1.3f)), g - up * 0.40f), -1));
            pose++;
        }
    }

    /// <summary>Points d'arrivée proches. Le talus d'une mésa déborde de deux fois son rayon : une bête posée dedans n'en sortirait plus.</summary>
    readonly List<Vector3> _arrivees = new();

    /// <summary>Le pied d'un grand relief descend sous terre : au-dessus d'une galerie peu profonde, il en percerait la voûte et la barrerait.</summary>
    bool SurGalerie(Vector3 d, float r, float enfonce)
    {
        if (_p.MassifPres(d, out _) == null) return false; var b = Planete.Base(d); float fond = r * 0.6f + 3.5f + enfonce;
        for (int i = 0; i <= 24; i++)
        {
            float a = i * Mathf.Tau / 8, l = i == 24 ? 0 : r * (0.55f * (1 + i / 8)) / _p.Rayon; var v = (d + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
            if (_p.MassifPres(v, out var q) is { } m && m.Lit(q, out var c) && c.W > -2f && c.Voute > _p.Altitude(v) - fond) return true;
        }
        return false;
    }

    /// <summary>Grand relief isolé, s'il y a de la place et du plat.</summary>
    // Sur une pente raide, le relief laisserait derrière lui un creux d’où une bête ne sort plus : terrain presque plat seulement.
    void Relief(float chance, int[] m, Func<int, bool> ici, float enfonce)
    {
        if (A(0, 1) > chance) return;
        for (int e = 0; e < 5; e++)
        {
            var d = Point(out int k); int q = Un(m); float r = _c.Tous[q].RayonTronc;
            if (!ici(k) || _ch.Sentier[k] < r * 1.6f + 2f || _ch.Aplomb[k] < 0.92f || !Libre(Sol(d), r * 1.3f) || _arrivees.Exists(a => a.DistanceTo(Sol(d)) < r * 2.3f + 4f) || SurGalerie(d, r, enfonce)) continue;
            var o = Assise(d, r * 0.9f) - d * enfonce; var t = new Transform3D(Tourne(d, A(0, Mathf.Tau)), o);
            _s.Ajoute(q, t, Colors.White); _s.Obstacles.Add((q, t)); _s.Occupe.Add((o, r * 1.25f));
            return;
        }
    }

    void Rocher(Vector3 d, float taille, Color col, float ecrase = 1f)
    {
        int q = Un(_c.Rochers); float e = taille * 0.34f;
        var o = Assise(d, e); var n = _p.Normale(o, 1.5f).Lerp(d, 0.5f).Normalized();
        var t = new Transform3D(Tourne(n, A(0, Mathf.Tau)) * Basis.FromScale(new Vector3(taille, taille * ecrase, taille)), o + d * taille * 0.05f * ecrase);
        _s.Ajoute(q, t, Facettes.Nuance(col, 2.1f));
        if (taille > 1.0f) _s.Obstacles.Add((q, t));
        _s.Occupe.Add((o, taille * 0.42f));
    }

    void Rochers()
    {
        for (int i = 0; i < 26; i++)
        {
            var d = Point(out int k); var w = _ch.Poids(k); float h = _ch.Alt[k], tir = A(0, 1), t = Mathf.Pow(A(0, 1), 2.2f);
            if (h < -2.4f) continue;
            float rive = _ch.Mer[k] > 0.02f && h < 0.9f ? 0.9f : 0f, haut = Bruit.Lisse(12, 26, h);
            float p = w[3] * 0.9f + w[0] * 0.20f + w[1] * 0.35f + w[2] * 0.20f + w[4] * 0.35f + w[5] * 0.32f + w[6] * 0.5f + w[7] * 0.22f + w[8] * 0.3f + w[(int)Zone.Feu] * 0.5f + w[(int)Zone.Soufre] * 0.22f + w[(int)Zone.Cristal] * 0.12f + w[(int)Zone.Foudre] * 0.45f + w[(int)Zone.Montagne] * 0.95f + rive + haut * 0.6f;
            if (tir > p * 0.6f) continue;
            t = Mathf.Lerp(0.9f, w[3] > 0.5f ? 7.0f : rive > 0 || w[6] > 0.5f || haut > 0.5f ? 5f : 3.4f, t);
            var s = d * (_p.Rayon + h);
            if (!Libre(s, t * 0.5f) || (t > 1.2f && _ch.Sentier[k] < t * 0.5f + 1.2f)) continue;
            var col = Biomes.Fond(w, b => b.Roche);
            Rocher(d, t, col, w[1] > 0.5f ? 0.7f : A(0.8f, 1.3f));
            // Éclats au pied des gros blocs.
            if (t > 2f)
                for (int j = 0; j < 3; j++)
                {
                    var b = Planete.Base(d); float a = A(0, Mathf.Tau), e = t * A(0.6f, 0.85f) / _p.Rayon;
                    Rocher((d + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * e).Normalized(), t * A(0.16f, 0.36f), col);
                }
        }
    }

    Semences Grands()
    {
        Vide(1);
        const float P = 0.75f;
        Relief(0.30f, _c.Mesas, k => _ch.Poids(k)[(int)Zone.Savane] > P && _ch.Alt[k] > 1f, 0.8f);
        Relief(0.30f, _c.MesasPetites, k => _ch.Poids(k)[(int)Zone.Savane] + _ch.Poids(k)[(int)Zone.Desert] > P && _ch.Alt[k] > 1f, 0.8f);
        Relief(0.32f, _c.Pics, k => _ch.Poids(k)[(int)Zone.Neige] > P && Mathf.Abs(_ch.Alt[k] - Planete.AltitudeLac) > 0.4f && _ch.Alt[k] > 1f, 1.5f);
        Relief(0.34f, _c.Pics, k => _ch.Poids(k)[(int)Zone.Montagne] > P && _ch.Alt[k] is > 1f and < 40f, 2f);
        Relief(0.16f, _c.Basaltes, k => _ch.Poids(k)[(int)Zone.Bosquet] + _ch.Poids(k)[(int)Zone.Marais] + _ch.Poids(k)[(int)Zone.Champignons] > P || (_ch.Mer[k] > 0.05f && _ch.Alt[k] is > -4f and < 2f && _ch.Poids(k)[(int)Zone.Lagon] < 0.3f), 1.2f);

        Arbres(Zone.Marais, 13, _c.Morts, 0.65f, 1.15f, 5.5f, -0.7f, 12f, 0.7f);
        Arbres(Zone.Prairie, 8, _c.Chenes, 0.65f, 1.15f, 7.5f, 0.8f, 20f, 0.84f, 0.8f, true);
        Arbres(Zone.Prairie, 0.6f, _c.Morts, 0.7f, 1f, 10f, 0.8f, 14f);
        Arbres(Zone.Bosquet, 15, _c.Fruitiers, 0.85f, 1.2f, 5.5f, 0.8f, 26f, 0.84f, 0f, true);
        Arbres(Zone.Desert, 4.5f, _c.Cactus, 0.8f, 1.35f, 6f, 1f, 24f);
        Arbres(Zone.Savane, 0.9f, _c.Baobabs, 0.85f, 1.1f, 13f, 1f, 14f);
        Arbres(Zone.Savane, 7, _c.Acacias, 0.75f, 1.25f, 8f, 1f, 18f, 0.86f, 0.4f);
        Arbres(Zone.Jungle, 13, _c.Geants, 0.7f, 1.12f, 6.5f, 0.3f, 18f, 0.8f, 0f, true);
        Arbres(Zone.Jungle, 13, _c.PalmiersJungle, 0.7f, 1.2f, 3.2f, 0.2f, 18f, 0.8f);
        Arbres(Zone.Neige, 24, _c.Sapins, 0.6f, 1.25f, 4.2f, 1f, 30f, 0.78f, 0.6f);
        Arbres(Zone.Montagne, 7, _c.Sapins, 0.45f, 0.95f, 5f, 1f, 42f, 0.76f, 0.6f);
        Arbres(Zone.Montagne, 6, _c.Morts, 0.45f, 0.85f, 6f, 1f, 46f, 0.74f, 0.3f);
        Arbres(Zone.Lagon, 20, _c.Palmiers, 0.75f, 1.2f, 3.8f, 0.35f, 9f, 0.8f, 0.4f);
        Arbres(Zone.Champignons, 10, _c.Champignons, 0.7f, 1.3f, 6.5f, 0.2f, 20f, 0.8f);
        Arbres(Zone.Champignons, 18, _c.ChampisMoyens, 0.7f, 1.3f, 2.4f, 0.1f, 20f, 0.75f);
        Arbres(Zone.Neige, 6, _c.Cristaux, 0.6f, 1.5f, 3.6f, 0.5f, 40f, 0.7f);
        Arbres(Zone.Savane, 5, _c.Termitieres, 0.7f, 1.3f, 3.6f, 0.5f, 24f, 0.7f);
        GrandsSpeciaux(); GrandsMarins();
        Rochers();
        // Ossements : au désert surtout.
        for (int i = 0; i < 3; i++)
        {
            var d = Point(out int k); var w = _ch.Poids(k); bool grand = i == 0; int q = Un(grand ? _c.Carcasses : _c.Cranes);
            if (A(0, 1) > (w[2] * 0.6f + w[1] * 0.15f + w[5] * 0.25f + 0.18f * (w[(int)Zone.Soufre] + w[(int)Zone.Foudre])) * (grand ? 0.5f : 1f) || _ch.Alt[k] < 0.3f || !Libre(Sol(d), 2.5f)) continue;
            var o = Sol(d); _s.Ajoute(q, new Transform3D(Tourne(_p.Normale(o, 1.5f), A(0, Mathf.Tau)), o - d * (grand ? 0.3f : 0.05f)), Colors.White); _s.Occupe.Add((o, 1.8f));
        }
        // Brume basse des pays humides.
        for (int i = 0; i < 3; i++)
        {
            var d = Point(out int k); var w = _ch.Poids(k);
            if (A(0, 1) > w[1] * 0.9f + w[4] * 0.35f + w[8] * 0.4f + w[3] * 0.12f + w[6] * 0.12f + w[(int)Zone.Soufre] * 0.4f + w[(int)Zone.Foudre] * 0.3f + w[(int)Zone.Cristal] * 0.2f) continue;
            float h = Mathf.Lerp(A(6, 11), A(7, 13), w[1]); _s.Brumes.Add((d * (_p.Rayon + Mathf.Max(_merveille ? _p.Altitude(d) : _ch.Alt[k], 0) + h * 0.28f), A(38, 68), h));
        }
        if (_s.Lianes.V.Count == 0) _s.Lianes = null;
        return _s;
    }

    /// <summary>Décor des biomes spéciaux.</summary>
    void GrandsSpeciaux()
    {
        float W(int k, Zone z) => _ch.Poids(k)[(int)z];
        if (!_ch.Speciale) return;
        Relief(0.34f, _c.BasaltesNoirs, k => W(k, Zone.Feu) > 0.75f && _ch.Alt[k] is > 1f and < 14f, 1.4f);
        Arbres(Zone.Feu, 9, _c.Calcines, 0.75f, 1.35f, 4.6f, 0.8f, 26f, 0.80f, 0.5f);
        Arbres(Zone.Feu, 9, _c.Bombes, 0.6f, 1.3f, 3f, 0.6f, 70f, 0.66f);
        Arbres(Zone.Soufre, 9, _c.Cheminees, 0.7f, 1.35f, 4.2f, 0.7f, 30f, 0.8f, 0.45f);
        Arbres(Zone.Soufre, 4, _c.Blanchis, 0.7f, 1.1f, 6f, 0.8f, 30f, 0.86f, 0.5f);
        // Le bois de cristal change de couleur par grandes nappes.
        Color Nappe(Vector3 d) { float t = Bruit.Lisse(-0.28f, 0.28f, Bruit.Perlin(d * _p.Rayon / 58f, 91)); return new Color(0.62f, 1.04f, 1.0f).Lerp(new Color(1.06f, 0.72f, 1.0f), t); }
        Arbres(Zone.Cristal, 5, _c.GrandsCristaux, 0.75f, 1.35f, 8.5f, 0.6f, 40f, 0.74f, 0f, false, Nappe);
        Arbres(Zone.Cristal, 14, _c.ArbresCristal, 0.75f, 1.3f, 5.2f, 0.6f, 40f, 0.74f, 0.35f, false, Nappe);
        Arbres(Zone.Cristal, 18, _c.CristauxMoyens, 0.6f, 1.3f, 3f, 0.4f, 40f, 0.68f, 0.3f, false, Nappe);
        // Aiguilles ferreuses et arbres fendus : plus nombreux sur les buttes.
        Arbres(Zone.Foudre, 4, _c.Paratonnerres, 0.75f, 1.3f, 9f, 4.2f, 30f, 0.70f);
        Arbres(Zone.Foudre, 1.2f, _c.Paratonnerres, 0.6f, 0.95f, 10f, 0.8f, 30f, 0.76f);
        Arbres(Zone.Foudre, 10, _c.Fendus, 0.7f, 1.25f, 5.2f, 0.7f, 30f, 0.78f, 0.35f);
        Arbres(Zone.Foudre, 3, _c.Morts, 0.55f, 0.85f, 7f, 0.4f, 30f, 0.78f);
        Arbres(Zone.Foudre, 11, _c.Fulgurites, 0.6f, 1.4f, 3.2f, 0.5f, 30f, 0.76f);
    }

    // ---------- Petits objets : herbes, fleurs, sous-bois ----------

    void Lots(int[] m, float nombre, float emin, float emax, int graine, float grappe, Func<int, float> poids, Color[] teintes = null, float niveau = float.NaN)
    {
        int n = (int)(nombre * 1.4f + A(0, 1));
        for (int i = 0; i < n; i++)
        {
            var d = Point(out int k); float tir = A(0, 1), e = A(emin, emax), tour = A(0, Mathf.Tau), p = poids(k); int q = Un(m), c = _r.Next(1000);
            if (p <= 0.01f) continue;
            if (grappe > 0) p *= Bruit.Lisse(0.5f - grappe * 0.5f, 0.5f + grappe * 0.35f, Bruit.Perlin(d * _p.Rayon / 9f, graine + 400) * 0.5f + 0.5f);
            if (tir > p || (_ch.Alt[k] > 0 && (_ch.Sentier[k] < 1.9f || _ch.Aplomb[k] < 0.74f))) continue;
            var o = float.IsNaN(niveau) ? Sol(d) - d * 0.03f : d * (_p.Rayon + niveau);
            if (!float.IsNaN(niveau) && _p.Altitude(d) > -0.2f) continue;
            if (!Libre(o, 0.25f)) continue;
            var col = teintes?[c % teintes.Length] ?? Colors.White; if (teintes != null) col.A = A(0, 1);
            _s.Ajoute(q, new Transform3D(Tourne(d, tour) * Basis.FromScale(Vector3.One * e), o), col);
        }
    }

    static readonly Color[] Champ = { new(0.98f, 0.96f, 0.90f), new(0.98f, 0.96f, 0.90f), new(0.98f, 0.82f, 0.36f), new(0.86f, 0.40f, 0.30f) }, Violet = { new(0.62f, 0.44f, 0.78f), new(0.74f, 0.52f, 0.82f) }, Chaud = { new(0.95f, 0.36f, 0.24f), new(0.98f, 0.60f, 0.24f), new(0.94f, 0.42f, 0.58f) };

    Semences Petits(Semences grands)
    {
        Vide(2); _s.Occupe.AddRange(grands.Occupe);
        const int J = (int)Zone.Jungle, B = (int)Zone.Bosquet, P = (int)Zone.Prairie, S = (int)Zone.Savane, N = (int)Zone.Neige, L = (int)Zone.Lagon, H = (int)Zone.Champignons, D = (int)Zone.Desert, M = (int)Zone.Marais;
        float Sec(int k) => Bruit.Lisse(0.15f, 0.6f, _ch.Alt[k]) * Bruit.Lisse(36f, 28f, _ch.Alt[k]);
        float W(int k, int z) => _ch.W[k * Biomes.Nb + z];
        // Plantes coriaces, comestibles : au désert et en savane.
        for (int i = 0; i < 9; i++)
        {
            var d = Point(out int k); float hostile = W(k, (int)Zone.Feu) + W(k, (int)Zone.Foudre) + W(k, (int)Zone.Soufre); int q = Un(hostile > 0.4f ? _c.CoriacesSombres : _c.Coriaces); float e = A(0.8f, 1.5f), tour = A(0, Mathf.Tau);
            if (A(0, 1) > W(k, D) * 0.8f + W(k, S) * 0.35f + 0.18f * hostile || _ch.Alt[k] < 1f || !Libre(Sol(d), 2.2f)) continue;
            var o = Sol(d); _s.Vivres.Add(("plante_coriace", new Transform3D(Tourne(d, tour) * Basis.FromScale(Vector3.One * e), o - d * 0.03f), q)); _s.Occupe.Add((o, 0.8f));
        }
        Lots(_c.Fougeres, 260, 0.7f, 1.5f, 1, 0.5f, k => (W(k, J) + 0.5f * W(k, B)) * Sec(k));
        Lots(_c.GrandesFeuilles, 75, 0.7f, 1.35f, 2, 0.4f, k => W(k, J) * Sec(k));
        Lots(_c.Buissons, 60, 0.6f, 1.4f, 3, 0.4f, k => (0.8f * W(k, B) + 0.6f * W(k, J) + 0.22f * W(k, P)) * Sec(k));
        Lots(_c.BuissonsSecs, 32, 0.5f, 1.2f, 4, 0.3f, k => (0.9f * W(k, S) + 0.12f * W(k, D)) * Sec(k));
        Lots(_c.Fleurs, 330, 0.8f, 1.4f, 5, 0.75f, k => (W(k, P) + 0.6f * W(k, B)) * Sec(k), Champ);
        Lots(_c.Epis, 190, 0.8f, 1.4f, 6, 0.85f, k => (0.8f * W(k, P) + 0.7f * W(k, B) + 0.5f * W(k, H)) * Sec(k), Violet);
        Lots(_c.FleursHautes, 120, 0.9f, 1.6f, 7, 0.6f, k => (W(k, J) + 0.25f * W(k, D) + 0.2f * W(k, S)) * Sec(k), Chaud);
        Lots(_c.Nenuphars, 110, 0.8f, 1.5f, 8, 0.5f, k => _ch.Alt[k] is < -0.25f and > -1.8f && _ch.Mer[k] < 0.02f ? W(k, J) + 0.6f * W(k, P) + 0.25f * W(k, M) + 0.5f * W(k, B) : 0, null, 0f);
        Lots(_c.Coraux, 130, 0.6f, 1.5f, 20, 0.7f, k => _ch.Alt[k] is < -0.7f and > -4.5f ? W(k, L) + 0.25f * (_ch.Mer[k] > 0.05f && W(k, N) + W(k, M) < 0.2f ? 1 : 0) : 0);
        Lots(_c.Bouquets, 95, 0.7f, 1.7f, 9, 0.5f, k => (W(k, H) + 0.05f * W(k, J)) * Sec(k));
        Lots(_c.Cailloux, 260, 0.10f, 0.42f, 10, 0.6f, k => _ch.Alt[k] < -0.6f ? 0 : 0.35f + W(k, B) * 0.4f + (_ch.Mer[k] > 0.02f ? 0.5f : 0), new Color[] { new(0.9f, 0.88f, 0.86f), new(0.75f, 0.74f, 0.74f), new(1.05f, 1f, 0.95f) });
        if (_ch.Speciale)
        {
            Lots(_c.Eclats, 230, 0.6f, 2.1f, 11, 0.55f, k => W(k, (int)Zone.Cristal));
            Lots(_c.Croutes, 120, 0.5f, 1.6f, 12, 0.6f, k => W(k, (int)Zone.Soufre) * 0.8f);
        }
        PetitsMarins();
        for (int q = 0; q < 4; q++) { Herbes(q, 4900, 0, Un(_c.Herbe)); Herbes(q, 560, 1, _c.HerbeLoin[0]); Herbes(q, 330, 2, Un(_c.HerbeHaute)); Herbes(q, 640, 3, Un(_c.Roseaux)); }
        return _s;
    }

    /// <summary>Ce qui tient déjà le sol, case par case, pour ne comparer un brin qu'à ses voisins.</summary>
    List<(Vector3 p, float r)>[] _genes;
    List<(Vector3 p, float r)>[] Genes(int quart)
    {
        if (_genes != null) return _genes; _genes = new List<(Vector3, float)>[16];
        for (int q = 0; q < 16; q++)
        {
            // Centre et portée de la case, relief compris : large, jamais juste.
            Vector3 D(float u, float v) => _p.Direction(_f, (_a + (q % 4 + u) / 4f) / _p.NP * 2 - 1, (_b + (q / 4 + v) / 4f) / _p.NP * 2 - 1);
            var c = D(0.5f, 0.5f); float r = 0; for (int k = 0; k < 4; k++) r = Mathf.Max(r, c.DistanceTo(D(k & 1, k >> 1))); r *= 1.02f;
            _genes[q] = _s.Occupe.FindAll(o => c.DistanceTo(o.p.Normalized()) - o.r * 1.1f / (_p.Rayon - 90f) <= r);
        }
        return _genes;
    }

    /// <summary>Part d'herbe rase et d'herbe haute à chaque sommet de la parcelle.</summary>
    float[] _rase, _haute;

    void Herbes(int quart, int essais, int type, int modele)
    {
        var genes = Genes(quart);
        if (_rase == null)
        {
            const int n = Champs.L * Champs.L; _rase = new float[n]; _haute = new float[n];
            for (int k = 0; k < n; k++) { var w = _ch.Poids(k); float rase = 0, dense = 0; for (int b = 0; b < Biomes.Nb; b++) { rase += w[b] * Biomes.Tous[b].Rase; dense += w[b] * Biomes.Tous[b].Haute; } _rase[k] = rase; _haute[k] = dense; }
        }
        for (int i = 0; i < essais; i++)
        {
            var d = Point(out int k, quart); float h = _ch.Alt[k], tir = A(0, 1), s0 = A(0, 1), tour = A(0, Mathf.Tau), t = A(0.72f, 1.15f), ey = A(0.8f, 1.25f);
            if (h < -1.2f || h > 34f || (type == 3 && (h > 1.2f || _ch.Mer[k] > 0.02f))) continue;
            float rase = _rase[k], dense = _haute[k];
            if (tir > (type == 3 ? 1f : type == 2 ? dense : rase * 1.6f) || (type < 3 && _ch.Aplomb[k] < 0.8f)) continue;
            var p = d * _p.Rayon;
            float piste = type == 3 ? 1f : Bruit.Lisse(1.2f, 2.6f, _ch.Sentier[k]); if (piste <= 0f) continue;
            float amas = Bruit.Perlin(p / 7f, 301) * 0.5f + 0.5f, large = Bruit.Fbm(p / 26f, 2, 303) * 0.5f + 0.5f, dens, s;
            // Trop clairsemé ici quelle que soit l'altitude : inutile de la chercher.
            if (type < 3 && tir > 1.0001f * piste * (type == 2 ? dense * Bruit.Lisse(0.55f, 0.8f, amas) : rase * (0.75f + 0.5f * large) * (0.55f + 0.7f * amas))) continue;
            var w = _ch.Poids(k);
            h = _p.Altitude(d); if (_merveille && !_p.Merveilles.Herbe(d, h)) continue;
            float vue = _merveille ? _p.Merveilles.Vue(d, h) : h;
            float greve = Bruit.Lisse(1.0f, 1.9f, h + 1.6f * Bruit.Lisse(0.04f, 0f, _ch.Mer[k])) * Bruit.Lisse(34f, 26f, vue);
            if (type == 3) { dens = Bruit.Lisse(-0.8f, -0.25f, h) * Bruit.Lisse(0.42f, 0.1f, h) * (w[1] + w[0] * 0.8f + w[3] * 0.8f + w[4] * 0.45f) * Bruit.Lisse(0.42f, 0.66f, amas) * 1.3f; s = Mathf.Lerp(0.6f, 1.15f, s0); }
            else if (h < 0.1f) continue;
            else if (type == 2) { dens = dense * Bruit.Lisse(0.55f, 0.8f, amas) * greve * piste; s = Mathf.Lerp(0.55f, 1.15f, s0); }
            else { dens = rase * (0.75f + 0.5f * large) * (0.55f + 0.7f * amas) * greve * piste; s = Mathf.Lerp(0.65f, 1.3f, s0) * (0.75f + 0.5f * large); }
            if (tir > dens) continue;
            var o = d * (_p.Rayon + h); bool bloque = false;
            foreach (var (q, r) in genes[_case]) if (q.DistanceSquaredTo(o) < r * r * 0.72f) { bloque = true; break; }
            if (bloque) continue;
            float u1 = Bruit.Lisse(0.35f, 0.75f, large), u2 = Bruit.Lisse(0.42f, 0.68f, Bruit.Perlin(p / 8f, _p.Param.Graine + 73) * 0.5f + 0.5f) * 0.7f;
            float cr = 0, cg = 0, cb = 0; var tous = Biomes.Tous;
            for (int b = 0; b < w.Length; b++) if (w[b] > 0.002f) { var x = tous[b].Herbe1.Lerp(tous[b].Herbe2, u1).Lerp(tous[b].HerbeTache, u2); cr += x.R * w[b]; cg += x.G * w[b]; cb += x.B * w[b]; }
            var col = new Color(cr, cg, cb);
            if (type == 2) col = col.Lerp(Biomes.Fond(w, b => b.Herbe2), 0.5f);
            if (type == 3) col = new Color(0.40f, 0.46f, 0.20f).Lerp(new Color(0.27f, 0.245f, 0.165f), w[1]);
            col = _p.Flore(col) * t; col.A = (float)_r.NextDouble();
            _s.Ajoute(modele, new Transform3D(Tourne(d, tour) * Basis.FromScale(new Vector3(s, s * ey, s)), o), col, _case);
        }
    }

    public static (Semences s, Champs c) SemeGrands(Planete p, Catalogue c, int f, int a, int b, Champs ch) { var s = new Semeur(p, c, f, a, b) { _ch = ch }; return (s.Grands(), s._ch); }
    public static Semences SemePetits(Planete p, Catalogue c, int f, int a, int b, Champs ch, Semences grands) => new Semeur(p, c, f, a, b) { _ch = ch }.Petits(grands);
}
