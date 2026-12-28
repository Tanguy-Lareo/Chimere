using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Milieux sous-marins, du rivage au plus profond.</summary>
public enum Milieu { Aucun, Plateau, Herbier, Recif, Lagon, Varech, Talus, Plaine, Ossuaire, Abysse, Fosse, Sources }

/// <summary>Une fosse noire : une entaille longue et sinueuse dans la plaine profonde.</summary>
public class Fosse
{
    public Plan Plan; public Vector2 Axe; public float Longueur, Largeur, Fond; public string Nom; public int Graine;
    /// <summary>Cheminées noires posées au fond.</summary>
    public readonly List<(Vector3 dir, float force)> Sources = new();
    /// <summary>Distance à l'axe, en largeurs : 0 au plus creux, 1 au bord.</summary>
    public float Ecart(Vector3 d)
    {
        var q = Plan.Vers(d); float t = q.Dot(Axe), c = q.Dot(new Vector2(-Axe.Y, Axe.X));
        c -= 11f * Mathf.Sin(t / 31f + Graine) + 4f * Mathf.Sin(t / 12f + Graine * 0.7f);
        float bout = Mathf.Max(0, Mathf.Abs(t) - Longueur * 0.5f);
        return Mathf.Sqrt(c * c + bout * bout) / Largeur;
    }
}

/// <summary>Là où les géants viennent mourir : un squelette immense, des os à demi ensevelis.</summary>
public class Ossuaire { public Plan Plan; public string Nom; public int Graine; public const float Rayon = 58f; }

/// <summary>Où une bête marine élirait domicile (les bêtes elles-mêmes viendront avec leurs modèles).</summary>
public class NidMarin { public Vector3 Dir; public float Profondeur; public Milieu Milieu; public string Habitant; }

/// <summary>Part de chaque milieu en un point du fond, 0 à 1.</summary>
public struct PartsMarines { public float Varech, Recif, Herbier, Ossuaire, Abysse, Sources, Roche; }

/// <summary>Le relief sous la mer. Rien de ce qui est à terre, ni la ligne de rivage, n'en dépend.</summary>
public partial class Planete
{
    public readonly List<Fosse> Fosses = new(); public readonly List<Ossuaire> Ossuaires = new();
    /// <summary>Écart du champ des continents entre le rivage et la plaine profonde.</summary>
    float _talus = 0.12f, _creux;
    /// <summary>Le relief profond ne s'ouvre qu'une fois tout le reste placé : à graine égale, rien ne bouge à terre.</summary>
    bool _ouverts;
    /// <summary>En deçà, tout est comme avant : le rivage et les premiers pas dans l'eau ne bougent pas.</summary>
    const float Rivage0 = -1.3f;

    float Large(Vector3 d) => (_seuil - Continent(d)) / _talus;

    /// <summary>Fosses et ossuaires : choisis au plus loin des côtes, pour que chaque océan ait les siens.</summary>
    void PlaceFonds()
    {
        _talus = Mathf.Clamp((_seuil - _creux) * 0.40f, 0.075f, 0.19f);
        var r = new Random(_g * 13 + 211); const int n = 1600;
        var large = Enumerable.Range(0, n).Select(i => Fibonacci(i, n)).Select(d => (d, u: Large(d))).Where(x => x.u > 0.95f && Libre(x.d, 60f)).OrderByDescending(x => x.u).ToArray();
        foreach (var (d, u) in large)
        {
            if (Fosses.Count >= 5 || u < 1.25f) break;
            if (Fosses.Any(f => f.Plan.Dir.DistanceTo(d) * Rayon < 430f)) continue;
            if (!Libre(d, 130f)) continue;
            // L'axe qui reste le plus longtemps au large.
            var pl = new Plan(d, Rayon); Vector2 axe = default; float mieux = -1;
            for (int k = 0; k < 9; k++) { float a = k * Mathf.Pi / 9 + 0.1f; var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); float m = Mathf.Min(Large(pl.De(v * 95f)), Large(pl.De(-v * 95f))); if (m > mieux) { mieux = m; axe = v; } }
            Fosses.Add(new Fosse { Plan = pl, Axe = axe, Longueur = mieux > 1.1f ? Mathf.Lerp(150f, 230f, (float)r.NextDouble()) : 70f, Largeur = Mathf.Lerp(26f, 38f, (float)r.NextDouble()), Fond = Mathf.Lerp(-66f, -84f, (float)r.NextDouble()), Nom = Noms.Mot(r), Graine = r.Next(1000) });
        }
        foreach (var f in Fosses)
            for (int k = 0; k < 4; k++)
            {
                float t = (k - 1.5f) / 4f * f.Longueur; var c = f.Axe * t; var tr = new Vector2(-f.Axe.Y, f.Axe.X);
                // Recentré sur le plus creux, puis un peu écarté.
                var mieux = c; float e = 9; for (int j = -9; j <= 9; j++) { var q = c + tr * j * 2f; float x = f.Ecart(f.Plan.De(q)); if (x < e) { e = x; mieux = q; } }
                f.Sources.Add((f.Plan.De(mieux + tr * Mathf.Lerp(-5f, 5f, (float)r.NextDouble())), Mathf.Lerp(0.7f, 1.3f, (float)r.NextDouble())));
            }
        foreach (var (d, u) in large.OrderBy(x => Mathf.Abs(x.u - 1.25f)))
        {
            if (Ossuaires.Count >= 4) break;
            if (Fosses.Any(f => f.Ecart(d) * f.Largeur < Ossuaire.Rayon + f.Largeur + 12f) || Ossuaires.Any(o => o.Plan.Dir.DistanceTo(d) * Rayon < 380f)) continue;
            Ossuaires.Add(new Ossuaire { Plan = new Plan(d, Rayon), Nom = Noms.Mot(r), Graine = r.Next(1000) });
        }
        _ouverts = true;
        // Ni lagon ni île volcanique alentour : la mer y serait peu profonde.
        bool Libre(Vector3 d, float loin)
        {
            var pl = new Plan(d, Rayon); Span<float> w = stackalloc float[Biomes.Nb];
            for (int k = 0; k < 7; k++) { Poids(k == 6 ? d : pl.De(new Vector2(Mathf.Cos(k * 1.047f), Mathf.Sin(k * 1.047f)) * loin), w, out _); if (w[(int)Zone.Lagon] > 0.04f) return false; }
            return Contrees.All(c => c.Volcans.All(v => v.Plan.Dir.DistanceTo(d) * Rayon > v.R * 1.6f + loin));
        }
    }

    /// <summary>Creuse la mer à partir de l'ancien fond : plateau, talus entaillé de canyons, plaine, crêtes, fosses.</summary>
    float FondMarin(Vector3 d, Vector3 p, float h, float mer, float lagon)
    {
        if (!_ouverts || h >= Rivage0) return h;
        float bord = Bruit.Lisse(Rivage0, -5.5f, h);
        // Lagon : des passes et des cuvettes bleues entre les hauts-fonds.
        if (lagon > 0.01f) h -= lagon * Bruit.Lisse(Rivage0, -2.6f, h) * (1.5f + 7.5f * Bruit.Lisse(-0.15f, 0.42f, Bruit.Perlin(p / 41f, _g + 201)));
        float ouvert = Bruit.Lisse(0.35f, 0.9f, mer) * bord; if (ouvert <= 0.001f) return h;
        float u = Large(d), k = 1f - Mathf.Abs(Bruit.Perlin(p / 150f, _g + 203));
        float uu = u + 0.26f * Bruit.Fbm(p / 80f, 2, _g + 205), talus = Bruit.Lisse(0.42f, 1.05f, uu);
        // Plateau : dos de sable et cuvettes ; puis la pente, puis la plaine qui s'enfonce encore.
        float plateau = h + 1.5f * Bruit.Perlin(p / 21f, _g + 207), plaine = -37f - 6f * Bruit.Fbm(p / 110f, 2, _g + 209) - 10f * Bruit.Lisse(1.1f, 2.4f, u) + 1.1f * Bruit.Perlin(p / 15f, _g + 207);
        float f = Mathf.Lerp(plateau, plaine, talus);
        // Canyons : ils entaillent le talus et s'ouvrent dans la plaine.
        float canyon = Bruit.Lisse(0.88f, 0.985f, k) * Bruit.Lisse(0.22f, 0.55f, uu) * Bruit.Lisse(1.9f, 1.15f, uu);
        f -= 15f * canyon * (1f - 0.55f * talus);
        // Crêtes de roche : longues échines, plus basses près des côtes ; jamais à fleur d'eau.
        float arete = 1f - Mathf.Abs(Bruit.Perlin(p / 88f, _g + 213)), serie = Bruit.Lisse(-0.05f, 0.30f, Bruit.Perlin(p / 175f, _g + 215));
        float crete = Bruit.Lisse(0.84f, 0.975f, arete) * serie * (1f - canyon) * Bruit.Lisse(0.30f, 0.8f, uu);
        if (crete > 0.001f) f += crete * (13f + 5f * Bruit.Perlin(p / 19f, _g + 217));
        // Marches de roche sur les pentes : des corniches où s'abriter.
        if (talus is > 0.02f and < 0.98f) { const float m = 4.5f; float q = f / m, e = Mathf.Floor(q), t = q - e; f = Mathf.Lerp(f, (e + Bruit.Lisse(0.35f, 0.9f, t)) * m, 0.65f * Bruit.Lisse(0f, 0.2f, talus) * Bruit.Lisse(1f, 0.8f, talus)); }
        foreach (var o in Ossuaires) { float e = o.Plan.Dir.DistanceTo(d) * Rayon; if (e < Ossuaire.Rayon * 1.6f) f = Mathf.Lerp(-39f + 0.8f * Bruit.Perlin(p / 13f, _g + 219), f, Bruit.Lisse(Ossuaire.Rayon * 0.55f, Ossuaire.Rayon * 1.6f, e)); }
        foreach (var o in Fosses)
        {
            if (o.Plan.Dir.Dot(d) < 0.94f) continue; float e = o.Ecart(d); if (e > 1.35f) continue;
            f = Mathf.Lerp(f, Mathf.Min(f, o.Fond + 3.5f * Bruit.Perlin(p / 17f, _g + 221)), Bruit.Lisse(1.35f, 0.42f, e + 0.10f * Bruit.Perlin(p / 9f, _g + 223)));
        }
        return Mathf.Lerp(h, Mathf.Min(f, -3.2f), ouvert);
    }

    // ---------- Milieux ----------

    /// <summary>Chaleur de l'eau, 0 à 1 : même loi que le climat des régions, ourlée de courants.</summary>
    public float ChaleurEau(Vector3 d) => Mathf.Clamp(1.02f - 1.05f * Mathf.Pow(Mathf.Abs(d.Y), 1.3f) + 0.16f * Bruit.Perlin(d * 2.3f, _g + 101) + 0.20f * Bruit.Perlin(d * 5.1f, _g + 225) + (Param.Temperature - 0.5f) * 0.6f, 0, 1);

    /// <summary>Ce qui pousse ou gît en un point du fond.</summary>
    public PartsMarines Parts(Vector3 d, float alt, float mer, float lagon, float plat = 1f)
    {
        var r = new PartsMarines(); float eau = Mathf.Max(Bruit.Lisse(0.15f, 0.5f, mer), lagon); if (alt > -0.8f || eau < 0.05f) return r;
        var p = d * Rayon; float chaud = ChaleurEau(d);
        r.Roche = Bruit.Lisse(0.90f, 0.76f, plat);
        float corail = Bruit.Lisse(0.47f, 0.57f, chaud) * Bruit.Lisse(-1.4f, -2.6f, alt) * Bruit.Lisse(-21f, -15f, alt) * Bruit.Lisse(-0.32f, 0.02f, Bruit.Perlin(p / 40f, _g + 227) + 0.5f * r.Roche);
        r.Recif = Mathf.Max(corail, lagon * Bruit.Lisse(-1.0f, -1.9f, alt) * Bruit.Lisse(-0.45f, -0.1f, Bruit.Perlin(p / 26f, _g + 227))) * eau;
        r.Varech = Bruit.Lisse(0.60f, 0.50f, chaud) * (1f - lagon) * Bruit.Lisse(-5f, -7.5f, alt) * Bruit.Lisse(-31f, -25f, alt) * Bruit.Lisse(-0.42f, -0.12f, Bruit.Perlin(p / 66f, _g + 229)) * eau;
        r.Herbier = Bruit.Lisse(-1.5f, -2.6f, alt) * Bruit.Lisse(-17f, -11f, alt) * Bruit.Lisse(-0.02f, 0.22f, Bruit.Perlin(p / 43f, _g + 231)) * (1f - 0.75f * r.Recif) * (1f - 0.85f * r.Varech) * (1f - r.Roche) * eau;
        r.Abysse = Bruit.Lisse(-37f, -47f, alt);
        foreach (var o in Ossuaires) { float e = o.Plan.Dir.DistanceTo(d) * Rayon; if (e < Ossuaire.Rayon * 1.3f) r.Ossuaire = Bruit.Lisse(Ossuaire.Rayon * 1.3f, Ossuaire.Rayon * 0.7f, e) * Bruit.Lisse(-25f, -33f, alt); }
        foreach (var f in Fosses) if (f.Plan.Dir.Dot(d) > 0.94f) foreach (var (q, force) in f.Sources) r.Sources = Mathf.Max(r.Sources, Bruit.Lisse(27f, 9f, q.DistanceTo(d) * Rayon));
        return r;
    }

    /// <summary>Milieu dominant sous un point ; <see cref="Milieu.Aucun"/> hors de la mer. Le nom propre accompagne les fosses et les ossuaires.</summary>
    public Milieu MilieuAt(Vector3 p, out string nom)
    {
        nom = ""; var d = p.Normalized(); float alt = Altitude(d); Span<float> w = stackalloc float[Biomes.Nb]; Poids(d, w, out _); float lagon = w[(int)Zone.Lagon], mer = Mer(d);
        if (alt > -1.2f || mer < 0.15f && lagon < 0.4f) return Milieu.Aucun;
        var q = Parts(d, alt, mer, lagon, Aplomb(p)); foreach (var f in Fosses) if (f.Plan.Dir.Dot(d) > 0.94f && f.Ecart(d) < 0.95f) { nom = $"Fosse de {f.Nom}"; return q.Sources > 0.35f ? Milieu.Sources : Milieu.Fosse; }
        if (q.Ossuaire > 0.4f) { nom = $"Les os de {Ossuaires.MinBy(o => o.Plan.Dir.DistanceTo(d)).Nom}"; return Milieu.Ossuaire; }
        if (q.Varech > 0.4f) return Milieu.Varech;
        if (q.Recif > 0.4f) return lagon > 0.5f ? Milieu.Lagon : Milieu.Recif;
        if (q.Herbier > 0.4f) return Milieu.Herbier;
        if (lagon > 0.5f) return Milieu.Lagon;
        float u = Large(d); return alt < -44f ? Milieu.Abysse : u > 1f || alt < -33f ? Milieu.Plaine : alt < -16f ? Milieu.Talus : Milieu.Plateau;
    }

    public static string NomMilieu(Milieu m) => m switch
    {
        Milieu.Varech => "La forêt de varech", Milieu.Recif => "Le récif", Milieu.Lagon => "Les jardins du lagon", Milieu.Herbier => "La prairie noyée", Milieu.Plateau => "Les hauts-fonds", Milieu.Talus => "Le grand talus",
        Milieu.Plaine => "La plaine morte", Milieu.Ossuaire => "Le cimetière des géants", Milieu.Abysse => "Le grand noir", Milieu.Fosse => "La fosse", Milieu.Sources => "Les cheminées noires", _ => "",
    };

    static readonly Color SableMer = new(0.62f, 0.56f, 0.43f), VaseMer = new(0.27f, 0.285f, 0.29f), VaseNoire = new(0.12f, 0.125f, 0.145f), RocheMer = new(0.235f, 0.225f, 0.215f), RocheNoire = new(0.10f, 0.10f, 0.115f),
        SolVarech = new(0.27f, 0.235f, 0.135f), SolRecif = new(0.60f, 0.47f, 0.40f), SolHerbier = new(0.29f, 0.34f, 0.17f), Os = new(0.55f, 0.53f, 0.46f);

    /// <summary>Couleur du fond : sable près des côtes, vase bleue puis noire, roche sur les pentes, et la trace du milieu.</summary>
    Color CouleurFond(Color sol, Vector3 d, float alt, float plat, float n1, float mer, float lagon)
    {
        float part = Mathf.Max(Bruit.Lisse(0.25f, 0.7f, mer), lagon) * Bruit.Lisse(-1.2f, -4.5f, alt); if (part <= 0.001f) return sol;
        var q = Parts(d, alt, mer, lagon, plat);
        var c = sol.Lerp(SableMer, 0.55f).Lerp(VaseMer, Bruit.Lisse(-13f, -30f, alt - 4f * n1)).Lerp(VaseNoire, Bruit.Lisse(-34f, -58f, alt - 3f * n1));
        c = c.Lerp(SolRecif * (0.82f + 0.3f * n1), q.Recif * 0.65f).Lerp(Flore(SolHerbier), q.Herbier * 0.8f).Lerp(Flore(SolVarech), q.Varech * 0.7f).Lerp(Os, q.Ossuaire * 0.35f * n1).Lerp(VaseNoire * 0.7f, q.Sources * 0.8f);
        c = c.Lerp(RocheMer.Lerp(RocheNoire, Bruit.Lisse(-22f, -50f, alt)), q.Roche * (lagon > 0.5f ? 0.45f : 0.9f));
        return sol.Lerp(c, part);
    }

    // ---------- Domiciles des grandes bêtes à venir ----------

    List<NidMarin> _nidsMarins;
    /// <summary>Domiciles possibles des grandes bêtes marines, calculés à la première demande : loin les uns des autres, au milieu qui leur convient.</summary>
    public IReadOnlyList<NidMarin> NidsMarins
    {
        get
        {
            if (_nidsMarins != null) return _nidsMarins;
            var l = new List<NidMarin>(); const int n = 2600; Span<float> w = stackalloc float[Biomes.Nb];
            for (int i = 0; i < n; i++)
            {
                var d = Fibonacci((int)(i * 1597L % n), n); if (Mer(d) < 0.3f && Continent(d) > _seuil + 0.1f) continue;
                float h = Hauteur(d); if (h > -2.5f) continue; Poids(d, w, out _); float mer = Mer(d), lagon = w[(int)Zone.Lagon]; if (mer < 0.4f && lagon < 0.6f) continue;
                var q = Parts(d, h, mer, lagon); float froid = 1 - ChaleurEau(d); var (qui, m) = q switch
                {
                    _ when q.Recif > 0.6f => (i % 3 == 0 ? "requin" : "tortue", lagon > 0.5f ? Milieu.Lagon : Milieu.Recif), _ when q.Herbier > 0.6f => ("tortue", Milieu.Herbier), _ when q.Varech > 0.6f => (i % 2 == 0 ? "raie" : "requin", Milieu.Varech),
                    _ when h < -30 && h > -46 => (froid > 0.5f ? "orque" : "requin", Milieu.Plaine), _ when h > -16 => ("raie", Milieu.Plateau), _ when h > -30 => (froid > 0.5f ? "orque" : "requin", Milieu.Talus), _ => ("", Milieu.Aucun),
                };
                if (m == Milieu.Aucun || l.Any(o => o.Dir.DistanceTo(d) * Rayon < (o.Habitant == qui ? 190f : 95f))) continue;
                l.Add(new NidMarin { Dir = d, Profondeur = -h, Milieu = m, Habitant = qui });
            }
            return _nidsMarins = l;
        }
    }
}
