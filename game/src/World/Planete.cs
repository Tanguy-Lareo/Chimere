using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Ce qui définit une planète. La même graine et les mêmes réglages donnent toujours le même monde.</summary>
public class ParamPlanete
{
    public int Graine = 20261;
    /// <summary>Rayon au niveau de la mer (m).</summary>
    public float Rayon = 1000f;
    /// <summary>Point d'arrivée choisi sur le globe ; nul : le départ conseillé. Ne change pas le monde.</summary>
    public Vector3? Arrivee;
    /// <summary>Réglages de 0 à 1 ; 0,5 = tempéré.</summary>
    public float Eau = 0.45f, Temperature = 0.5f, Humidite = 0.5f, Relief = 0.5f, Etrangete = 0.15f;

    public static ParamPlanete Hasard(int graine)
    {
        var r = new Random(graine);
        float A(float a, float b) => a + (float)r.NextDouble() * (b - a);
        return new ParamPlanete
        {
            Graine = graine, Rayon = new[] { 700f, 1000f, 1000f, 1400f }[r.Next(4)], Eau = A(0.15f, 0.8f), Temperature = A(0.15f, 0.85f), Humidite = A(0.15f, 0.85f),
            Relief = A(0.15f, 1f), Etrangete = Mathf.Pow(A(0, 1), 1.6f),
        };
    }

    public string Nom => Noms.Planete(Graine);
    public ParamPlanete Copie() => (ParamPlanete)MemberwiseClone();
    /// <summary>Clé de sauvegarde : les découvertes appartiennent à une planète précise.</summary>
    public string Cle => FormattableString.Invariant($"{Graine}_{Rayon:0}_{Eau:0.00}_{Temperature:0.00}_{Humidite:0.00}_{Relief:0.00}_{Etrangete:0.00}").Replace('.', '-');
}

/// <summary>Noms propres inventés, stables pour une graine.</summary>
public static class Noms
{
    static readonly string[] A = { "Kar", "Vel", "Oru", "Tha", "Mor", "Ily", "Dra", "Sor", "Nae", "Bal", "Zhe", "Ur", "Gha", "Ael", "Rok", "Ysh", "Om", "Fen", "Cal", "Hes" };
    static readonly string[] B = { "a", "o", "u", "ae", "i", "e", "ou", "ia" };
    static readonly string[] C = { "ndra", "th", "run", "lis", "mek", "gor", "vash", "nn", "ssa", "dor", "lk", "reth", "mar", "x", "vyr", "kha", "len", "zul" };
    public static string Mot(Random r) => A[r.Next(A.Length)] + (r.NextDouble() < 0.45 ? B[r.Next(B.Length)] : "") + C[r.Next(C.Length)];
    public static string Planete(int graine)
    {
        var r = new Random(graine * 31 + 7);
        var m = Mot(r);
        return r.NextDouble() < 0.35 ? m + " " + new[] { "II", "III", "IV", "Prime", "Mineure" }[r.Next(5)] : m;
    }
}

/// <summary>Une région : un centre sur la sphère, un biome, un nom.</summary>
public class Region
{
    public Vector3 Dir;
    public Zone Zone;
    public string Nom;
    /// <summary>Climat local (0 à 1) et submersion (0 = terre ferme).</summary>
    public float Chaud, Humide, Mer;
    /// <summary>Mètres gagnés sur les voisines ; nul, sauf pour un pays qui serait trop petit.</summary>
    public float Elan;
}

/// <summary>Un lieu à découvrir.</summary>
public class Lieu
{
    public int Id, Graine;
    public GenreMystere Genre;
    public Vector3 Dir;
    public float Altitude, Emprise;
    public string Nom, Recit;
    public int Region;
    /// <summary>Formation naturelle ; nul pour un lieu mystérieux.</summary>
    public Merveille Merveille;
    /// <summary>Au fond de la mer : il faut plonger.</summary>
    public bool Marin;
    /// <summary>Au fond d'une montagne creuse : maillé avec elle.</summary>
    public Massif Fond;
    /// <summary>On n'y va pas tout droit à pied.</summary>
    public bool Cache => Marin || Fond != null;
}

/// <summary>
/// Planète ronde procédurale. Le terrain est une fonction continue de la direction ; elle est échantillonnée sur un cube
/// projeté sur la sphère. Altitude 0 = niveau de la mer = <see cref="Rayon"/>. « Haut » est partout la direction du centre vers soi.
/// </summary>
public partial class Planete
{
    public const float Pas = 2.6f;
    /// <summary>Mailles par côté de parcelle.</summary>
    public const int C = 24;

    public readonly ParamPlanete Param;
    public readonly float Rayon;
    /// <summary>Mailles et parcelles par côté de face.</summary>
    public readonly int N, NP;
    public readonly List<Region> Regions = new();
    /// <summary>Lieux mystérieux, à découvrir.</summary>
    public readonly List<Lieu> Lieux = new();
    /// <summary>Formations naturelles, sculptées dans le relief ; nul pour un aperçu rapide.</summary>
    public readonly Merveilles Merveilles;
    /// <summary>Sentiers : couples de régions voisines.</summary>
    public readonly List<(int a, int b)> Sentiers = new();
    (Vector3 a, Vector3 m, Vector3 t, float l, int i, int j)[] _pistes = Array.Empty<(Vector3, Vector3, Vector3, float, int, int)>();
    public Vector3 Depart { get; private set; }
    public readonly Climat[] Climats = new Climat[Biomes.Nb];
    readonly int _g;
    readonly Vector3[][] _parc;
    readonly float _pas;
    float _seuil;
    readonly float _teinteFlore, _teinteCiel;

    // Repère de chaque face du cube : normale, puis deux axes ; u × v = n.
    static readonly (Vector3 n, Vector3 u, Vector3 v)[] Faces =
    {
        (Vector3.Right, Vector3.Up, Vector3.Back), (Vector3.Left, Vector3.Back, Vector3.Up), (Vector3.Up, Vector3.Back, Vector3.Right),
        (Vector3.Down, Vector3.Right, Vector3.Back), (Vector3.Back, Vector3.Right, Vector3.Up), (Vector3.Forward, Vector3.Up, Vector3.Right),
    };

    /// <param name="complet">Faux : sans les lieux, pour un aperçu rapide.</param>
    public Planete(ParamPlanete param, float pas = Pas, bool complet = true)
    {
        Param = param; Rayon = param.Rayon; _g = param.Graine;
        NP = Mathf.Max(2, Mathf.RoundToInt(Rayon * Mathf.Pi / 2 / pas / C)); N = NP * C;
        _parc = new Vector3[6 * NP * NP][]; _pas = pas;
        var r = new Random(_g ^ 0x5A5A);
        // Teintes étrangères : au plus la moitié du cercle pour la flore, un quart pour le ciel.
        _teinteFlore = ((float)r.NextDouble() * 2 - 1) * param.Etrangete * 0.5f; _teinteCiel = ((float)r.NextDouble() * 2 - 1) * param.Etrangete * 0.28f;
        for (int i = 0; i < Biomes.Nb; i++) Climats[i] = TeinteClimat(Biomes.Tous[i].Climat);
        Continents(); PlaceRegions(r); Relie(); ChoisitDepart(); Chrono.Marque("planète : régions"); PlaceSpeciaux(); Chrono.Marque("planète : contrées"); PlaceMontagnes(); Chrono.Marque("planète : montagnes"); if (complet) { Merveilles = new Merveilles(this); Chrono.Marque("planète : merveilles"); PlaceLieux(); Merveilles.Inscrit(); Chrono.Marque("planète : lieux"); }
        PlaceFonds(); if (complet) { PlaceLieuxMarins(); PlaceAteliers(); PlaceEtapes(); PlaceSuintements(); PlaceEtapesLointaines(); } Chrono.Marque("planète : fonds, ateliers");
        _lieuxPres = new Voisinages((c, r) => { var l = new List<int>(); for (int i = 0; i < Lieux.Count; i++) if (Lieux[i].Merveille == null && Lieux[i].Fond == null && Lieux[i].Dir.DistanceTo(c) <= r + (Lieux[i].Emprise * 1.9f + 1f) / Rayon) l.Add(i); for (int i = 0; i < Suintements.Count; i++) if (Suintements[i].Dir.DistanceTo(c) <= r + (Suintements[i].Bord + 1f) / Rayon) l.Add(Lieux.Count + i); return l; });
        if (complet && pas == Pas) _terrain = new Terrain[_parc.Length];
    }

    // ---------- Couleurs de la planète ----------

    static Color Tourne(Color c, float t) { if (Mathf.Abs(t) < 0.004f) return c; c.ToHsv(out float h, out float s, out float v); return Color.FromHsv(Mathf.PosMod(h + t, 1f), s, v, c.A); }

    /// <summary>Teinte d'un végétal sur cette planète. Les bruns et les gris bougent peu.</summary>
    public Color Flore(Color c)
    {
        c.ToHsv(out float h, out float s, out _);
        float vert = Bruit.Lisse(0.10f, 0.20f, h) * Bruit.Lisse(0.75f, 0.55f, h) * Bruit.Lisse(0.10f, 0.3f, s);
        return Tourne(c, _teinteFlore * vert);
    }

    Climat TeinteClimat(Climat c)
    {
        float t = _teinteCiel;
        c.CielHaut = Tourne(c.CielHaut, t); c.CielBas = Tourne(c.CielBas, t * 0.6f); c.NuageClair = Tourne(c.NuageClair, t * 0.6f); c.NuageSombre = Tourne(c.NuageSombre, t);
        c.Brume = Tourne(c.Brume, t * 0.8f); c.Ambiante = Tourne(c.Ambiante, t * 0.7f);
        return c;
    }

    // ---------- Continents, régions ----------

    float Continent(Vector3 d) => Bruit.Fbm(d * 1.55f + new Vector3(3.1f, 7.7f, 1.3f), 4, _g + 61);

    internal static Vector3 Fibonacci(int i, int n, float tour = 0)
    {
        float y = 1 - 2 * (i + 0.5f) / n, a = i * 2.39996f + tour, h = Mathf.Sqrt(1 - y * y);
        return new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h);
    }

    /// <summary>Règle le niveau de la mer pour que la part d'océan soit celle demandée.</summary>
    void Continents()
    {
        var v = new float[3000];
        for (int i = 0; i < v.Length; i++) v[i] = Continent(Fibonacci(i, v.Length));
        Array.Sort(v);
        _seuil = v[Mathf.Clamp((int)(v.Length * Mathf.Lerp(0.04f, 0.72f, Param.Eau)), 0, v.Length - 1)];
        _creux = v[v.Length / 100];
    }

    /// <summary>Submersion par la mer : 0 à l'intérieur des terres, 1 au large.</summary>
    public float Mer(Vector3 d) => Bruit.Lisse(_seuil + 0.045f, _seuil - 0.06f, Continent(d));

    // Climat idéal (chaleur, humidité) de chaque biome.
    static readonly Vector2[] Ideal = { new(0.55f, 0.50f), new(0.45f, 0.85f), new(0.88f, 0.12f), new(0.48f, 0.66f), new(0.90f, 0.86f), new(0.78f, 0.34f), new(0.08f, 0.48f), new(0.80f, 0.60f), new(0.28f, 0.80f) };

    void PlaceRegions(Random r)
    {
        int k = Mathf.Clamp(Mathf.RoundToInt(52 * Mathf.Pow(Rayon / 1000f, 2)), 22, 90);
        float A(float a, float b) => a + (float)r.NextDouble() * (b - a);
        float tour = A(0, 6.28f);
        for (int i = 0; i < k; i++)
        {
            var d = (Fibonacci(i, k, tour) + new Vector3(A(-1, 1), A(-1, 1), A(-1, 1)) * 0.55f / Mathf.Sqrt(k)).Normalized();
            // Un centre tombé en mer glisse vers la côte la plus proche, s'il y en a une à portée.
            for (int e = 0; e < 40 && Mer(d) > 0.05f; e++)
            {
                var q = (d + new Vector3(A(-1, 1), A(-1, 1), A(-1, 1)) * 0.22f).Normalized();
                if (Continent(q) > Continent(d) && Regions.All(o => o.Dir.DistanceTo(q) > 0.9f / Mathf.Sqrt(k))) d = q;
            }
            float lat = Mathf.Abs(d.Y);
            Regions.Add(new Region
            {
                Dir = d, Mer = Mer(d), Zone = (Zone)(-1),
                Chaud = Mathf.Clamp(1.02f - 1.05f * Mathf.Pow(lat, 1.3f) + 0.16f * Bruit.Perlin(d * 2.3f, _g + 101) + (Param.Temperature - 0.5f) * 0.9f, 0, 1),
                Humide = Mathf.Clamp(0.5f + 0.62f * Bruit.Perlin(d * 1.9f + Vector3.One * 5, _g + 103) + (Param.Humidite - 0.5f) * 0.9f, 0, 1),
            });
        }
        // Chaque biome existe au moins une fois, là où le climat lui convient le mieux ; les autres régions suivent leur climat.
        var compte = new int[Biomes.Nb];
        float Ecart(Region q, int b)
        {
            var c = Ideal[b]; float e = new Vector2(q.Chaud - c.X, (q.Humide - c.Y) * 0.8f).Length();
            float cote = Mathf.Abs(Continent(q.Dir) - _seuil);
            if (b == (int)Zone.Lagon) e = e * 0.5f + cote * 3.2f; else e += q.Mer * 0.9f;
            return e;
        }
        foreach (int b in new[] { 7, 6, 2, 4, 1, 5, 8, 0, 3 })
        {
            var q = Regions.Where(x => (int)x.Zone < 0).OrderBy(x => Ecart(x, b)).First();
            q.Zone = (Zone)b; compte[b]++;
        }
        ChoisitSpeciales(compte); ChoisitMontagnes(compte);
        foreach (var q in Regions.Where(x => (int)x.Zone < 0))
        {
            int b = Enumerable.Range(0, Biomes.NbBase).OrderBy(b => Ecart(q, b) + 0.10f * compte[b] + (b is 7 or 8 ? 0.05f : 0)).First();
            q.Zone = (Zone)b; compte[b]++;
        }
        foreach (var q in Regions) q.Nom = Noms.Mot(r);
        Voisine(); Agrandit();
    }
    void Voisine() => _regionsPres = new Voisinages((c, r) =>
    {
        var l = new List<int>(); float min = 9f; foreach (var q in Regions) min = Mathf.Min(min, q.Dir.DistanceTo(c) - q.Elan / Rayon);
        for (int i = 0; i < Regions.Count; i++) if (Regions[i].Dir.DistanceTo(c) - Regions[i].Elan / Rayon <= min + 2 * r + 140f / Rayon) l.Add(i); return l;
    });

    /// <summary>Part de la planète que tout pays couvre au moins, mer déduite.</summary>
    public const float PartMin = 0.006f;

    /// <summary>
    /// Un pays que la mer a mangé repousse ses voisins jusqu'à couvrir sa part. Sa frontière avance de quelques dizaines de mètres ;
    /// aucun voisin ne perd son cœur, et une planète où chacun a déjà sa place ne change pas.
    /// </summary>
    void Agrandit()
    {
        const int n = 6000; var parts = new int[Biomes.Nb];
        for (int tour = 0; tour < 14; tour++)
        {
            Array.Clear(parts); System.Threading.Tasks.Parallel.For(0, 24, bloc =>
            {
                Span<float> w = stackalloc float[Biomes.Nb]; Span<int> ici = stackalloc int[Biomes.Nb]; ici.Clear();
                for (int i = bloc; i < n; i += 24) { var d = Fibonacci(i, n, 0); Poids(d, w, out _); int b = 0; for (int k = 1; k < w.Length; k++) if (w[k] > w[b]) b = k; if (Mer(d) <= 0.5f || b == (int)Zone.Lagon) ici[b]++; }
                for (int k = 0; k < Biomes.Nb; k++) System.Threading.Interlocked.Add(ref parts[k], ici[k]);
            });
            bool bouge = false;
            foreach (var z in Biomes.Terres)
            {
                if (parts[(int)z] >= PartMin * n) continue; bool grandit = false;
                foreach (var q in Regions) if (q.Zone == z) { float place = Regions.Where(o => o != q).Min(o => o.Dir.DistanceTo(q.Dir) * Rayon - o.Elan) * 0.62f; if (q.Elan + 25f <= place) { q.Elan += 25f; grandit = true; } }
                // Cerné par la mer ou par trop près : il prend la région terrestre la plus proche d'un pays ordinaire qui en a d'autres.
                if (!grandit && Regions.Where(o => (int)o.Zone < Biomes.NbBase && o.Zone != z && o.Mer < 0.3f && Regions.Count(x => x.Zone == o.Zone) > 1 && parts[(int)o.Zone] > 3 * PartMin * n).MinBy(o => Regions.Where(q => q.Zone == z).Min(q => q.Dir.DistanceSquaredTo(o.Dir))) is { } prise) { prise.Zone = z; grandit = true; }
                bouge |= grandit;
            }
            if (!bouge) return; Voisine();
        }
    }
    Voisinages _regionsPres, _lieuxPres, _pistesPres;

    void Relie()
    {
        for (int i = 0; i < Regions.Count; i++)
            foreach (int j in Enumerable.Range(0, Regions.Count).Where(j => j != i).OrderBy(j => Regions[j].Dir.DistanceTo(Regions[i].Dir)).Take(3))
                if (!Sentiers.Contains((j, i)) && !Sentiers.Contains((i, j))) Sentiers.Add((i, j));
        _pistes = Sentiers.Select(q => { var a = Regions[q.a].Dir; var b = Regions[q.b].Dir; var m = a.Cross(b).Normalized(); return (a, m, m.Cross(a), a.AngleTo(b) * Rayon, q.a, q.b); }).ToArray();
        // Un sentier compte à 24 m de son arc : on garde ceux dont la bande touche la case.
        _pistesPres = new Voisinages((c, r) =>
        {
            var l = new List<int>(); float marge = r * 1.1f + 30f / Rayon;
            for (int i = 0; i < _pistes.Length; i++) { var q = _pistes[i]; if (Mathf.Abs(c.Dot(q.m)) > marge) continue; float s = Mathf.Atan2(c.Dot(q.t), c.Dot(q.a)); if (s > -marge && s < q.l / Rayon + marge) l.Add(i); }
            return l;
        });
    }

    void ChoisitDepart()
    {
        // Loin de tout biome spécial, si possible.
        var q = Regions.Where(x => x.Zone == Zone.Prairie).OrderBy(x => x.Mer * 3 + Mathf.Abs(x.Dir.Y) + (Regions.Any(o => Biomes.Special(o.Zone) && o.Dir.DistanceTo(x.Dir) * Rayon < 420f) ? 0.5f : 0f)).First();
        var mieux = q.Dir; float note = 1e9f;
        for (int i = 0; i < 160; i++)
        {
            var b = Base(q.Dir); float a = i * 2.4f, l = 0.010f * Mathf.Sqrt(i);
            var d = (q.Dir + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
            float n = Mer(d) * 9 + l * 3;
            if (n < note) { note = n; mieux = d; }
        }
        Depart = mieux;
    }

    // ---------- Champs continus ----------

    /// <summary>Base locale : Y vers le haut, orientation arbitraire mais stable.</summary>
    public static Basis Base(Vector3 haut)
    {
        var x = Mathf.Abs(haut.Y) < 0.95f ? Vector3.Up.Cross(haut).Normalized() : Vector3.Right.Cross(haut).Normalized();
        return new Basis(x, haut, x.Cross(haut));
    }

    /// <summary>Poids des biomes en une direction (somme = 1) ; rend la région dominante et la distance à son centre (m).</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    public int Poids(Vector3 d, Span<float> w, out float distance)
    {
        var p = d * Rayon; var q = p / 88f;
        var gauchi = (p + new Vector3(Bruit.Fbm(q, 2, _g + 5), Bruit.Fbm(q, 2, _g + 9), Bruit.Fbm(q, 2, _g + 13)) * 46f).Normalized();
        // Une région plus loin de 135 m que la plus proche ne pèse rien : seules comptent celles du voisinage.
        var pres = _regionsPres.En(gauchi); Span<float> e = stackalloc float[pres.Length];
        int mieux = 0;
        for (int i = 0; i < e.Length; i++) { e[i] = gauchi.DistanceTo(Regions[pres[i]].Dir) * Rayon - Regions[pres[i]].Elan; if (e[i] < e[mieux]) mieux = i; }
        w.Clear(); float s = 0;
        for (int i = 0; i < e.Length; i++)
        {
            float x = (e[i] - e[mieux]) / 15f;
            if (x > 9f) continue;
            float f = Mathf.Exp(-x); w[(int)Regions[pres[i]].Zone] += f; s += f;
        }
        for (int i = 0; i < w.Length; i++) w[i] /= s;
        distance = e[mieux];
        return pres[mieux];
    }

    /// <summary>Altitude du lac gelé au cœur d'une région de cimes, parfaitement plat.</summary>
    public const float AltitudeLac = 15f;

    /// <summary>Altitude continue, avant maillage.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    public float Hauteur(Vector3 d)
    {
        float h = Brute(d); if (Merveilles != null) h = Merveilles.Relief(d, h);
        // Le terrain s'aplanit autour des lieux : ils s'y posent sans flotter ni s'enfouir.
        if (_lieuxPres is { } pres) foreach (int i in pres.En(d)) h = i < Lieux.Count ? Aplanit(Lieux[i], d, h) : Suinte(Suintements[i - Lieux.Count], d, h); else foreach (var l in Lieux) h = Aplanit(l, d, h);
        return h;
    }

    float Aplanit(Lieu l, Vector3 d, float h)
    {
        {
            if (d.Dot(l.Dir) < 0.99f || l.Merveille != null || l.Fond != null) return h;
            float e = d.DistanceTo(l.Dir) * Rayon;
            if (e < l.Emprise * 1.9f) h = Mathf.Lerp(l.Altitude, h, Bruit.Lisse(l.Emprise * 0.95f, l.Emprise * 1.9f, e));
        }
        return h;
    }

    internal float Brute(Vector3 d)
    {
        Span<float> w = stackalloc float[Biomes.Nb];
        int reg = Poids(d, w, out _); float h = Socle(d, w, reg);
        return w[(int)Zone.Feu] + w[(int)Zone.Soufre] > 0.002f ? Creuse(d, h) : h;
    }

    float SocleSeul(Vector3 d) { Span<float> w = stackalloc float[Biomes.Nb]; int reg = Poids(d, w, out _); return Socle(d, w, reg); }

    /// <summary>Relief avant que la lave et les bassins ne le creusent.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    float Socle(Vector3 d, ReadOnlySpan<float> w, int reg)
    {
        var p = d * Rayon; int g = _g; float h = 0, x;
        float mare = Bruit.Lisse(-0.30f, -0.52f, Bruit.Perlin(p / 33f, g + 81));
        const float Min = 0.002f;
        if ((x = w[(int)Zone.Prairie]) > Min) h += x * Mathf.Lerp(2.6f + 2.4f * Bruit.Fbm(p / 58f, 3, g) + 0.3f * Bruit.Perlin(p / 13f, g + 3), -1.1f, mare);
        if ((x = w[(int)Zone.Marais]) > Min) h += x * (0.05f + 2.1f * Bruit.Fbm(p / 23f, 3, g + 21) - 1.4f * Bruit.Lisse(-0.05f, -0.4f, Bruit.Perlin(p / 60f, g + 23)));
        if ((x = w[(int)Zone.Desert]) > Min)
        {
            // Dunes : rampe douce au vent, versant raide sous le vent.
            float q = p.Dot(new Vector3(0.62f, 0.55f, 0.56f)) / 44f + 0.75f * Bruit.Fbm(p / 70f, 2, g + 31), t = q - Mathf.Floor(q);
            float dune = t < 0.72f ? Bruit.Lisse(0, 0.74f, t) : 1f - Bruit.Lisse(0.70f, 1.0f, t);
            h += x * (2.6f + 8.5f * dune * (0.55f + 0.6f * (Bruit.Perlin(p / 48f, g + 33) * 0.5f + 0.5f)) + 0.35f * Bruit.Perlin(p / 11f, g + 35));
        }
        if ((x = w[(int)Zone.Bosquet]) > Min)
        {
            // Terrasses.
            float b = 6.5f + 8.5f * Bruit.Fbm(p / 85f, 2, g + 41) + 1.4f * Bruit.Fbm(p / 24f, 2, g + 43), marche = 2.7f, k = Mathf.Floor(b / marche), f = b / marche - k;
            h += x * Mathf.Lerp(Mathf.Max(1.2f, Mathf.Lerp(b, (k + Bruit.Lisse(0.55f, 0.95f, f)) * marche, 0.8f)), -1.1f, mare);
        }
        if ((x = w[(int)Zone.Jungle]) > Min) h += x * Mathf.Lerp(3.4f + 3.8f * Bruit.Fbm(p / 34f, 3, g + 83), -1.25f, mare);
        if ((x = w[(int)Zone.Savane]) > Min) h += x * (2.9f + 1.9f * Bruit.Fbm(p / 64f, 3, g + 87));
        if ((x = w[(int)Zone.Neige]) > Min)
        {
            float dn = Regions[reg].Zone == Zone.Neige ? d.DistanceTo(Regions[reg].Dir) * Rayon : 999f;
            dn += 9f * Bruit.Perlin(p / 26f, g + 91);
            float crete = 1f - Mathf.Abs(Bruit.Perlin(p / 30f, g + 93));
            float n = 4.4f + 13f * Bruit.Lisse(150, 34, dn) + 4.6f * crete * crete * Bruit.Lisse(24, 46, dn);
            h += x * Mathf.Lerp(AltitudeLac, n, Bruit.Lisse(20, 31, dn));
        }
        if ((x = w[(int)Zone.Lagon]) > Min) h += x * (-0.75f + 3.1f * Bruit.Fbm(p / 27f, 3, g + 95));
        if ((x = w[(int)Zone.Champignons]) > Min) h += x * Mathf.Lerp(3.4f + 3.2f * Bruit.Fbm(p / 27f, 3, g + 85), -1.1f, mare);

        float special = w[(int)Zone.Feu] + w[(int)Zone.Soufre] + w[(int)Zone.Cristal] + w[(int)Zone.Foudre] + w[(int)Zone.Montagne];
        if (special > Min) h += SolSpecial(w, p, g);

        // Chaînes de montagnes : arêtes longues, coupées de cols ; jamais sur le lagon, le marais ni le départ.
        float lagon = w[(int)Zone.Lagon], dep = d.DistanceTo(Depart) * Rayon;
        float arete = 1f - Mathf.Abs(Bruit.Perlin(p / 230f, g + 111));
        float chaine = Bruit.Lisse(0.66f, 0.99f, arete) * Bruit.Lisse(-0.10f, 0.24f, Bruit.Perlin(p / 170f, g + 113)) * (1f - lagon) * (1f - w[(int)Zone.Marais]) * (1f - Bruit.Lisse(0.1f, 0.7f, special)) * Bruit.Lisse(50, 130, dep);
        if (chaine > 0.001f) h += chaine * Mathf.Lerp(8f, 72f, Param.Relief) * (0.66f + 0.46f * (1f - Mathf.Abs(Bruit.Perlin(p / 41f, g + 115)))) * (0.92f + 0.12f * Bruit.Perlin(p / 13f, g + 117));
        h = Mathf.Lerp(2.2f, h, Bruit.Lisse(7, 24, dep));

        float mer = Mer(d) * (1f - 0.88f * lagon), cone = 0;
        foreach (var m in Massifs)
        {
            if (d.Dot(m.Plan.Dir) < 0.9f) continue; var q = m.Plan.Vers(d); if (q.LengthSquared() > m.Portee * m.Portee) continue;
            float x2 = m.Relief(q, out float abri); h = Mathf.Lerp(h, m.Plaine, abri); mer *= 1 - abri; cone += x2;
        }
        if (w[(int)Zone.Feu] > Min)
            foreach (var c in Contrees)
            {
                if (!c.Proche(d)) continue;
                float bord = Bruit.Lisse(Min, 0.25f, w[(int)Zone.Feu]);
                foreach (var v in c.Volcans) { float x2 = Cone(v, d, out float abri) * bord; abri *= bord; if (abri <= 0 && x2 <= 0) continue; h = Mathf.Lerp(h, v.Plaine, abri); mer *= 1 - abri; cone += x2; }
            }
        return cone + (mer < 0.001f && lagon < 0.01f ? h : FondMarin(d, p, Mathf.Lerp(h, -11f - 9f * Bruit.Fbm(p / 70f, 2, g + 121), mer), mer, lagon));
    }

    // ---------- Lieux ----------

    /// <summary>Un biome spécial accueille aussi les lieux du biome ordinaire qui lui ressemble.</summary>
    static Zone Parent(Zone z) => z switch { Zone.Feu => Zone.Desert, Zone.Soufre => Zone.Savane, Zone.Cristal => Zone.Champignons, Zone.Foudre => Zone.Marais, Zone.Montagne => Zone.Neige, _ => z };

    /// <summary>Un lieu par région au moins, deux dans les grandes ; jamais trop près l'un de l'autre ni du départ.</summary>
    /// <summary>Rayon au sol de chaque genre de lieu, au plus large de ses variantes : construire le modèle serait bien plus long.</summary>
    static readonly float[] Emprises = { 25, 32, 17, 14, 13, 16, 19, 20, 23, 14, 19, 19 };

    void PlaceLieux()
    {
        var rng = new Random(_g * 7 + 3); var compte = new int[Enum.GetValues<GenreMystere>().Length];
        for (int k = 0; k < Regions.Count * 2; k++)
        {
            int ir = k % Regions.Count; var q = Regions[ir];
            if (k >= Regions.Count && rng.NextDouble() < 0.55) continue;
            var genres = Enum.GetValues<GenreMystere>().Where(g => Mysteres.Biomes(g).Contains(q.Zone) || Mysteres.Biomes(g).Contains(Parent(q.Zone))).OrderBy(g => compte[(int)g] + rng.NextDouble() * 0.9).ToArray();
            if (genres.Length == 0) continue;
            var b = Base(q.Dir); Vector3 mieux = default; float note = 1e9f, alt = 0;
            for (int e = 0; e < 70; e++)
            {
                float a = (float)rng.NextDouble() * Mathf.Tau, l = Mathf.Lerp(12f, 190f, Mathf.Sqrt((float)rng.NextDouble())) / Rayon;
                var d = (q.Dir + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
                if (d.DistanceTo(Depart) * Rayon < 70f || Lieux.Any(o => o.Dir.DistanceTo(d) * Rayon < 130f) || Merveilles.Pres(d, 45f)) continue;
                float h = Brute(d); if (h < 0.9f || h > 32f || Danger(d) < 24f || Massifs.Any(m => m.Plan.Dir.DistanceTo(d) * Rayon < m.A * 1.12f + 62f)) continue;
                Span<float> w = stackalloc float[Biomes.Nb]; Poids(d, w, out _);
                if (w[(int)q.Zone] < 0.8f) continue;
                // Un lieu aplanit le sol jusqu'à 1,9 fois son emprise : la lave qu'il raboterait resterait suspendue. Le tirage sauté garde les autres planètes telles quelles.
                if (Danger(d) < Emprises[(int)genres[0]] * 1.9f + 2f) { rng.NextDouble(); continue; }
                // Le plus plat des endroits essayés, un peu à l'écart des sentiers.
                float pente = 0; for (int c = 0; c < 6; c++) pente = Mathf.Max(pente, Mathf.Abs(Brute((d + (b.X * Mathf.Cos(c * 1.047f) + b.Z * Mathf.Sin(c * 1.047f)) * 12f / Rayon).Normalized()) - h));
                float n = pente + Bruit.Lisse(14, 4, Sentier(d)) * 6f + (float)rng.NextDouble() * 1.5f;
                // Les lieux bas se posent sur une hauteur, sinon l'horizon les cache.
                if (genres[0] is GenreMystere.Nid or GenreMystere.Puits or GenreMystere.Meteore) n -= Mathf.Min(h, 14f) * 0.22f;
                if (n < note) { note = n; mieux = d; alt = h; }
            }
            if (note > 9f) continue;
            var genre = genres[0]; compte[(int)genre]++; int graine = rng.Next();
            var rn = new Random(graine);
            Lieux.Add(new Lieu { Id = Lieux.Count, Graine = graine, Genre = genre, Dir = mieux, Altitude = alt, Emprise = Emprises[(int)genre], Region = ir, Nom = Mysteres.Nom(genre, rn), Recit = Mysteres.Recit(genre, rn) });
        }
    }

    // ---------- Grille ----------

    /// <summary>Direction d'un point d'une face, a et b de -1 à 1.</summary>
    public Vector3 Direction(int f, float a, float b)
    {
        var (n, u, v) = Faces[f];
        return (n + u * Mathf.Tan(a * Mathf.Pi / 4) + v * Mathf.Tan(b * Mathf.Pi / 4)).Normalized();
    }

    /// <summary>Sommet calculé sans passer par la mémoire des parcelles.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
    public Vector3 Calcule(int f, int i, int j)
    {
        // Mailles irrégulières, sauf sur les arêtes du cube, partagées par deux faces.
        bool bord = i == 0 || j == 0 || i == N || j == N;
        float di = bord ? 0 : (Bruit.Alea(i + f * 5000, j, 1) - 0.5f) * 0.6f, dj = bord ? 0 : (Bruit.Alea(i + f * 5000, j, 2) - 0.5f) * 0.6f;
        var d = Direction(f, (i + di) / N * 2 - 1, (j + dj) / N * 2 - 1);
        return d * (Rayon + Hauteur(d));
    }

    public int Cle(int f, int a, int b) => (f * NP + a) * NP + b;

    /// <summary>Sommets d'une parcelle, calculés à la première demande.</summary>
    public Vector3[] Parcelle(int f, int a, int b)
    {
        int k = Cle(f, a, b); var p = System.Threading.Volatile.Read(ref _parc[k]);
        if (p != null) return p;
        // Un relief au vrai pas, sur une planète achevée, reçoit ses éboulis ; un aperçu s'en passe.
        if (_terrain != null) { p = AvecEboulis(f, a, b); System.Threading.Volatile.Write(ref _parc[k], p); return p; }
        p = new Vector3[(C + 1) * (C + 1)];
        for (int i = 0; i <= C; i++) for (int j = 0; j <= C; j++) p[i * (C + 1) + j] = Calcule(f, a * C + i, b * C + j);
        System.Threading.Volatile.Write(ref _parc[k], p);
        return p;
    }

    /// <summary>Sommets d'une parcelle s'ils sont déjà calculés, sinon rien.</summary>
    public Vector3[] ParcelleSue(int f, int a, int b) => System.Threading.Volatile.Read(ref _parc[Cle(f, a, b)]);

    /// <summary>Direction du centre d'une parcelle.</summary>
    public Vector3 Centre(int f, int a, int b) => Direction(f, (a + 0.5f) / NP * 2 - 1, (b + 0.5f) / NP * 2 - 1);

    public Vector3 Sommet(int f, int i, int j)
    {
        int a = Mathf.Min(i / C, NP - 1), b = Mathf.Min(j / C, NP - 1);
        return Parcelle(f, a, b)[(i - a * C) * (C + 1) + j - b * C];
    }

    /// <summary>Un des deux triangles d'une maille.</summary>
    public void Triangle(int f, int i, int j, int t, out Vector3 a, out Vector3 b, out Vector3 c, bool nu = false)
    {
        Vector3 p00, p10, p01, p11;
        if (nu) (p00, p10, p01, p11) = (Calcule(f, i, j), Calcule(f, i + 1, j), Calcule(f, i, j + 1), Calcule(f, i + 1, j + 1));
        else { int pa = i / C, pb = j / C, o = (i - pa * C) * (C + 1) + j - pb * C; var p = Parcelle(f, pa, pb); (p00, p10, p01, p11) = (p[o], p[o + C + 1], p[o + 1], p[o + C + 2]); }
        if (Bruit.Alea(i + f * 5000, j, 3) < 0.5f) { if (t == 0) { a = p00; b = p10; c = p01; } else { a = p10; b = p11; c = p01; } }
        else if (t == 0) { a = p00; b = p10; c = p11; }
        else { a = p00; b = p11; c = p01; }
    }

    /// <summary>Face du cube et maille (fractionnaire) sous une direction.</summary>
    public void Maille(Vector3 d, out int f, out float i, out float j)
    {
        float x = Mathf.Abs(d.X), y = Mathf.Abs(d.Y), z = Mathf.Abs(d.Z);
        f = x >= y && x >= z ? (d.X > 0 ? 0 : 1) : y >= z ? (d.Y > 0 ? 2 : 3) : d.Z > 0 ? 4 : 5;
        var (n, u, v) = Faces[f]; float q = d.Dot(n);
        i = (Mathf.Atan(d.Dot(u) / q) * 4 / Mathf.Pi + 1) / 2 * N; j = (Mathf.Atan(d.Dot(v) / q) * 4 / Mathf.Pi + 1) / 2 * N;
    }

    /// <summary>Altitude exacte du maillage affiché, à la verticale d'un point du monde.</summary>
    public float Altitude(Vector3 p) => Altitude(p, false);
    /// <summary>La même avant éboulis, sans calculer de parcelle : pour sonder loin, en quelques points épars.</summary>
    public float AltitudeNue(Vector3 p) => Altitude(p, true);
    float Altitude(Vector3 p, bool nu)
    {
        var d = p.Normalized();
        Maille(d, out int f, out float x, out float y);
        int i = Mathf.Clamp((int)x, 0, N - 1), j = Mathf.Clamp((int)y, 0, N - 1);
        if (Touche(f, i, j, d, 1e-5f, out float t, nu)) return t - Rayon;
        for (int k = Mathf.Max(i - 1, 0); k <= Mathf.Min(i + 1, N - 1); k++) for (int m = Mathf.Max(j - 1, 0); m <= Mathf.Min(j + 1, N - 1); m++)
            if ((k != i || m != j) && Touche(f, k, m, d, 1e-5f, out t, nu)) return t - Rayon;
        for (int k = Mathf.Max(i - 1, 0); k <= Mathf.Min(i + 1, N - 1); k++) for (int m = Mathf.Max(j - 1, 0); m <= Mathf.Min(j + 1, N - 1); m++)
            if (Touche(f, k, m, d, 5e-3f, out t, nu)) return t - Rayon;
        return (nu ? Calcule(f, i, j) : Sommet(f, i, j)).Length() - Rayon;
    }

    /// <summary>Altitude où l'on marche : le terrain, ou la roche d'une merveille posée dessus.</summary>
    public float Marche(Vector3 d) { float h = Altitude(d); return Merveilles == null ? h : Merveilles.Marche(d, h); }

    bool Touche(int f, int i, int j, Vector3 d, float marge, out float t, bool nu)
    {
        for (int k = 0; k < 2; k++)
        {
            Triangle(f, i, j, k, out var a, out var b, out var c, nu);
            Vector3 e1 = b - a, e2 = c - a, h = d.Cross(e2); float det = e1.Dot(h);
            if (Mathf.Abs(det) < 1e-9f) continue;
            float u = -a.Dot(h) / det; if (u < -marge || u > 1 + marge) continue;
            var q = (-a).Cross(e1); float v = d.Dot(q) / det; if (v < -marge || u + v > 1 + marge) continue;
            t = e2.Dot(q) / det;
            if (t > 0) return true;
        }
        t = 0;
        return false;
    }

    /// <summary>Point du sol à la verticale d'un point du monde.</summary>
    public Vector3 Sol(Vector3 p) => Sol(p, false);
    Vector3 Sol(Vector3 p, bool nu) { var d = p.Normalized(); return d * (Rayon + Altitude(d, nu)); }

    /// <summary>Perpendiculaire au sol, tâtée à « e » mètres de part et d'autre. « p » : un point du sol, ou une simple direction, ramenée au rayon.</summary>
    public Vector3 Normale(Vector3 p, float e = 0.9f, bool nu = false)
    {
        if (p.LengthSquared() < 4f) p = p.Normalized() * Rayon;   // une direction : sans cela, « e » vaudrait presque un rayon de planète et toute pente semblerait plate
        var b = Base(p.Normalized());
        var n = (Sol(p + b.Z * e, nu) - Sol(p - b.Z * e, nu)).Cross(Sol(p + b.X * e, nu) - Sol(p - b.X * e, nu));
        return n.Normalized();
    }
    /// <summary>1 = plat, 0 = à pic.</summary>
    public float Aplomb(Vector3 p) => Normale(p).Dot(p.Normalized());
    /// <summary>Le même avant éboulis, sans calculer de parcelle.</summary>
    public float AplombNu(Vector3 p) => Normale(p, nu: true).Dot(p.Normalized());

    // ---------- Requêtes de jeu ----------

    public Zone ZoneAt(Vector3 p)
    {
        var d = p.Normalized();
        Span<float> w = stackalloc float[Biomes.Nb];
        Poids(d, w, out _);
        int best = 0; for (int i = 1; i < w.Length; i++) if (w[i] > w[best]) best = i;
        return Mer(d) > 0.3f && Altitude(d) < -0.5f && best != (int)Zone.Lagon ? Zone.Mer : (Zone)best;
    }

    public Region RegionAt(Vector3 p) { Span<float> w = stackalloc float[Biomes.Nb]; return Regions[Poids(p.Normalized(), w, out _)]; }

    public bool Salee(Vector3 p)
    {
        var d = p.Normalized();
        if (Mer(d) > 0.02f) return true;
        Span<float> w = stackalloc float[Biomes.Nb]; Poids(d, w, out _);
        return w[(int)Zone.Lagon] > 0.5f;
    }

    /// <summary>Eau douce (buvable) : marais et mares ; ni la mer, ni le lagon.</summary>
    public bool EauDouce(Vector3 p) => Altitude(p) < -0.05f && !Salee(p);

    /// <summary>Distance au sentier le plus proche (m).</summary>
    public float Sentier(Vector3 d)
    {
        float mieux = 99f;
        foreach (int ip in _pistesPres.En(d))
        {
            var (a, m, t, l, ia, ib) = _pistes[ip];
            float cote = d.Dot(m) * Rayon;
            if (cote is > 24f or < -24f) continue;
            float s = Mathf.Atan2(d.Dot(t), d.Dot(a)) * Rayon;
            if (s < 0 || s > l) continue;
            cote -= (9f * Mathf.Sin(s / 23f + ia) + 3f * Mathf.Sin(s / 9f + ib)) * Bruit.Lisse(0, 30, s) * Bruit.Lisse(0, 30, l - s);
            mieux = Mathf.Min(mieux, Mathf.Abs(cote));
        }
        return mieux;
    }

    // ---------- Couleurs du sol et de l'eau ----------

    static readonly Color Vase = new(0.20f, 0.18f, 0.14f), Glace = new(0.60f, 0.76f, 0.86f, 0.12f), Neige = new(0.90f, 0.93f, 0.97f);

    /// <summary>Couleur du sol en un sommet. L'alpha porte la matité : 1 = mat, 0 = glace.</summary>
    public Color Couleur(Vector3 p, ReadOnlySpan<float> w, float mer, float sentier, Vector3 n, float nuance) => Couleur(Fond(p, w, mer, sentier), p, w, mer, n, nuance);

    /// <summary>Ce qui, dans la couleur d'un sommet, ne dépend pas de la facette que l'on peint.</summary>
    public struct FondDeSol { public Color Col, Roche; public Vector3 D; public float Vrai, Alt, N1, Lagon, Special; }

    public FondDeSol Fond(Vector3 p, ReadOnlySpan<float> w, float mer, float sentier)
    {
        var d = p.Normalized(); float vrai = p.Length() - Rayon, alt = Merveilles?.Vue(d, vrai) ?? vrai;
        float n1 = Bruit.Lisse(0.35f, 0.65f, Bruit.Fbm(p / 19f, 2, _g + 71) * 0.5f + 0.5f), n2 = Bruit.Lisse(0.55f, 0.80f, Bruit.Perlin(p / 8f, _g + 73) * 0.5f + 0.5f) * 0.8f;
        float lagon = w[(int)Zone.Lagon];
        var col = Flore(Biomes.Fond(w, x => x.Sol1.Lerp(x.Sol2, n1).Lerp(x.Tache, n2)));
        // Terre battue des sentiers, à peine marquée sur le sable et la neige.
        float piste = Bruit.Lisse(2.9f, 1.0f, sentier) * (1f - 0.7f * w[(int)Zone.Desert]) * (1f - 0.75f * w[(int)Zone.Neige]) * (1f - 0.6f * w[(int)Zone.Marais]);
        if (piste > 0.01f) col = col.Lerp(new Color(0.55f, 0.42f, 0.28f).Lerp(Biomes.Fond(w, x => x.Tache) * 1.18f, 0.55f), piste * 0.9f * (1f - 0.55f * Bruit.Lisse(0.2f, 0.8f, w[(int)Zone.Feu] + w[(int)Zone.Cristal] + w[(int)Zone.Foudre])));
        col = col.Lerp(Biomes.Fond(w, x => x.Greve), Bruit.Lisse(1.9f, 0.7f, alt) * Mathf.Max(Bruit.Lisse(0.0f, 0.06f, mer), lagon));
        float special = w[(int)Zone.Feu] + w[(int)Zone.Soufre] + w[(int)Zone.Cristal] + w[(int)Zone.Foudre];
        // Neige d'altitude.
        col = col.Lerp(Neige, Bruit.Lisse(30f, 37f, alt + 4f * n1) * (1f - Bruit.Lisse(0.1f, 0.5f, special)));
        return new FondDeSol { Col = col, Roche = Biomes.Fond(w, x => x.Roche), D = d, Vrai = vrai, Alt = alt, N1 = n1, Lagon = lagon, Special = special };
    }

    public Color Couleur(in FondDeSol q, Vector3 p, ReadOnlySpan<float> w, float mer, Vector3 n, float nuance)
    {
        var d = q.D; var col = q.Col; float vrai = q.Vrai, alt = q.Alt, n1 = q.N1, lagon = q.Lagon, special = q.Special, plat = n.Dot(d);
        // Roche des pentes.
        col = col.Lerp(q.Roche, Bruit.Lisse(0.84f, 0.72f, plat) * (1f - 0.92f * w[(int)Zone.Desert] * Bruit.Lisse(14f, 9f, alt)));
        // Le sable reste clair sous l'eau du lagon et des côtes ; la vase est sombre ailleurs.
        float clair = Mathf.Max(lagon, Bruit.Lisse(0.02f, 0.12f, mer) * 0.8f);
        col = col.Lerp(Vase * (1f - 0.55f * w[(int)Zone.Marais]), Bruit.Lisse(0.15f, -0.6f, alt) * (1f - clair));
        if (special > 0.05f) col = CouleurSpeciale(col, d, n1);
        if (alt < -1.2f && (mer > 0.2f || lagon > 0.2f)) col = CouleurFond(col, d, alt, plat, n1, mer, lagon);
        if (Merveilles != null) col = Merveilles.Teinte(d, vrai, plat, col);
        col = Facettes.Nuance(col, nuance); col.A = 1;
        // Sol vitrifié du cristal, plaques fondues par la foudre.
        if (special > 0.05f) col.A = 1f - 0.45f * w[(int)Zone.Cristal] - 0.2f * w[(int)Zone.Foudre] * Bruit.Lisse(0.50f, 0.8f, Bruit.Perlin(p / 11f, _g + 171) * 0.5f + 0.5f);
        if (w[(int)Zone.Neige] > 0.9f && plat > 0.9992f && Mathf.Abs(alt - AltitudeLac) < 0.03f) col = Glace.Lerp(new Color(0.74f, 0.86f, 0.93f, 0.2f), n1 * 0.8f);
        return col;
    }

    /// <summary>Eau où une bête haute sur pattes a pied : on revient du large vers la terre jusqu'au fond voulu (m).</summary>
    public Vector3 HautFond(Vector3 pres, float fond = 0.3f)
    {
        var a = EauLibre(pres, 3f); for (int i = 0; i <= 4000; i++) { var d = a.Slerp(pres, i / 4000f); if (Altitude(d) is < 0 and var h && h > -fond) return d; }
        return a;
    }

    /// <summary>Eau assez profonde et assez vaste pour nager, au plus près d'un point.</summary>
    public Vector3 EauLibre(Vector3 pres, float fond = 5f)
    {
        var choix = pres; float note = float.MaxValue; const int n = 6000;
        for (int i = 0; i < n; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.3999632f; var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            float loin = d.DistanceTo(pres); if (loin >= note || Altitude(d) > -fond || Merveilles?.Pres(d, 10f) == true) continue;
            var b = Base(d); bool libre = true;
            for (int k = 0; k < 6 && libre; k++) { float t = k * Mathf.Tau / 6; libre = Altitude((d * Rayon + (b.X * Mathf.Cos(t) + b.Z * Mathf.Sin(t)) * 14f).Normalized()) < -fond * 0.6f; }
            if (libre) { note = loin; choix = d; }
        }
        return choix;
    }

    /// <summary>Teinte de l'eau, turbidité (÷ 3) en alpha.</summary>
    public Color Eau(ReadOnlySpan<float> w, float mer)
    {
        float trouble = 0, m = mer * (1f - 0.8f * w[(int)Zone.Lagon]);
        for (int k = 0; k < Biomes.Nb; k++) trouble += w[k] * Biomes.Tous[k].Trouble;
        var c = Tourne(Biomes.Fond(w, b => b.Eau).Lerp(Biomes.EauMer, m), _teinteCiel);
        c.A = Mathf.Lerp(trouble, 0.35f, m) / 3f;
        return c;
    }
}

/// <summary>
/// Repère local plaqué sur la sphère : origine au niveau de la mer sous un point, Y vers le haut. Dans ce repère le jeu se
/// déroule comme sur un sol plat : Y est l'altitude, X et Z sont le plan du sol.
/// </summary>
public static class Repere
{
    /// <summary>Transporte une base jusqu'à la verticale d'un point, sans la faire pivoter sur elle-même.</summary>
    public static Transform3D En(Basis b, Vector3 p, float rayon)
    {
        var haut = p.Normalized(); var y = b.Y.Normalized();
        if (y.Dot(haut) < 0.9999999f && y.Dot(haut) > -0.999f) b = new Basis(new Quaternion(y, haut)) * b;
        b = b.Orthonormalized();
        var z = (b.Z - haut * b.Z.Dot(haut)).Normalized();
        return new Transform3D(new Basis(haut.Cross(z), haut, z), haut * rayon);
    }
}
