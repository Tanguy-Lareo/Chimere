using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Ce que la planète cache. L'ordre est celui des carnets : on n'ajoute qu'à la fin.</summary>
public enum Secret { Eclair, Dormeur, Fil, Cortege, Recousue, Portrait }

/// <summary>
/// Où se tiennent les secrets d'une planète. Calcul pur, à graine égale toujours le même : le semis l'interroge hors du fil du jeu.
/// Chaque monde n'en porte que quatre sur six ; les places sont calculées pour tous, seules celles des secrets portés sont tenues dégagées.
/// </summary>
public class PlacesSecrets
{
    /// <summary>Essais et captures : tous les secrets sur la même planète. À décider avant de charger le monde.</summary>
    public static bool Tous;
    public const int ParMonde = 4;

    public readonly HashSet<Secret> Portes = new();
    /// <summary>Le tertre qui dort : son milieu, l'axe de son échine. Nul si la planète n'a pas de plaine assez calme.</summary>
    public readonly Vector3? Dormeur; public readonly float CapDormeur;
    /// <summary>Le plus haut point où une bête à pattes peut monter.</summary>
    public readonly Vector3? Fil;
    /// <summary>Le socle, aux antipodes de l'arrivée ou presque.</summary>
    public readonly Vector3? Portrait; public readonly float CapPortrait;

    public const float Demi = 13f, EmpriseFil = 3.5f, EmprisePortrait = 5f;

    /// <summary>Ce que le semis laisse libre : point et rayon.</summary>
    public readonly List<(Vector3 dir, float r)> Vides = new();

    readonly Planete _p;

    public PlacesSecrets(Planete p)
    {
        _p = p; var r = new Random(unchecked(p.Param.Graine * 7919 + 4177));
        var ordre = Enum.GetValues<Secret>().OrderBy(_ => r.Next()).ToArray(); for (int i = 0; i < ordre.Length; i++) if (Tous || i < ParMonde) Portes.Add(ordre[i]);
        (Dormeur, CapDormeur) = Plaine(r.Next(1 << 20)); Fil = Sommet(); Portrait = Loin(r.Next(1 << 20)); CapPortrait = (float)r.NextDouble() * Mathf.Tau;
        if (Dormeur is { } d) { if (Portes.Contains(Secret.Dormeur)) foreach (float s in new[] { -10f, -5f, 0f, 5f, 10f }) Vides.Add((Vers(d, CapDormeur, s), 6.5f)); } else Portes.Remove(Secret.Dormeur);
        if (Fil is { } f) { if (Portes.Contains(Secret.Fil)) Vides.Add((f, EmpriseFil)); } else Portes.Remove(Secret.Fil);
        if (Portrait is { } q) { if (Portes.Contains(Secret.Portrait)) Vides.Add((q, EmprisePortrait)); } else Portes.Remove(Secret.Portrait);
    }

    /// <summary>Un pas de « l » mètres depuis un point, dans la direction d'un cap.</summary>
    public Vector3 Vers(Vector3 d, float cap, float l) => new Plan(d, _p.Rayon).De(new Vector2(Mathf.Sin(cap), Mathf.Cos(cap)) * l);

    float Ecart(Vector3 a, Vector3 b) => a.DistanceTo(b) * _p.Rayon;
    static Vector3 Point(int i, int n) { float y = 1 - 2 * (i + 0.5f) / n, a = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); return new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h); }

    /// <summary>À l'écart de tout ce qui est bâti, creusé, brûlant, ou semé par une autre règle.</summary>
    bool Vierge(Vector3 d, float marge) => _p.Danger(d) > marge + 10f && !_p.Danger(d, marge) && _p.Merveilles?.Pres(d, marge) != true && _p.Lieux.All(l => Ecart(l.Dir, d) > l.Emprise + marge) && _p.Massifs.All(m => Ecart(m.Plan.Dir, d) > m.Portee + marge);

    /// <summary>Une étendue ouverte et unie, loin des sentiers : on y passe sans raison d'y rester.</summary>
    (Vector3?, float) Plaine(int de)
    {
        const int n = 2600; Vector3? mieux = null; float note = 0.75f, cap = 0;
        for (int i = 0, vus = 0; i < n && vus < 60; i++)
        {
            var d = Point((int)(((long)i * 1009 + de) % n), n); if (Ecart(d, _p.Depart) < 160f) continue;
            if (_p.ZoneAtBrute(d) is not (Zone.Prairie or Zone.Savane or Zone.Desert or Zone.Neige) || _p.Mer(d) > 0.05f || _p.Sentier(d) < 22f || _p.Hauteur(d) is < 2f or > 40f || !Vierge(d, 34f)) continue;
            vus++;
            for (int k = 0; k < 6; k++)
            {
                float c = k * Mathf.Pi / 6, bas = 1e9f, haut = -1e9f; foreach (float s in new[] { -14f, -7f, 0f, 7f, 14f }) { float h = _p.Hauteur(Vers(d, c, s)); bas = Mathf.Min(bas, h); haut = Mathf.Max(haut, h); }
                if (haut - bas < note) { note = haut - bas; mieux = d; cap = c; }
            }
            if (note < 0.35f) break;
        }
        return (mieux, cap);
    }

    /// <summary>La plus haute cime qui se laisse gravir, hors des volcans et des montagnes creuses.</summary>
    Vector3? Sommet()
    {
        const int n = 4200; var hs = new float[n]; System.Threading.Tasks.Parallel.For(0, n, i => hs[i] = _p.Hauteur(Point(i, n)));
        var l = new List<(Vector3 d, float h)>(); for (int i = 0; i < n; i++) if (hs[i] > 6f) l.Add((Point(i, n), hs[i]));
        var pris = new List<Vector3>();
        foreach (var (d0, _) in l.OrderByDescending(x => x.h))
        {
            if (pris.Any(q => Ecart(q, d0) < 45f)) continue; pris.Add(d0); if (pris.Count > 60) break;
            // De proche en proche jusqu'au sommet voisin.
            var d = d0; float h = _p.Hauteur(d); for (float pas = 6f; pas > 0.8f; pas *= 0.6f) for (int e = 0; e < 12; e++) { bool monte = false; for (int k = 0; k < 8; k++) { var q = Vers(d, k * 0.785f, pas); float hq = _p.Hauteur(q); if (hq > h) { h = hq; d = q; monte = true; } } if (!monte) break; }
            if (_p.ZoneAtBrute(d) == Zone.Feu || !Vierge(d, 12f) || Plat(d, 1.5f) > 1.1f || !Gravit(d)) continue;
            return d;
        }
        return null;
    }

    /// <summary>Vrai si l'on peut venir de 60 m sans marche infranchissable, par un côté au moins.</summary>
    bool Gravit(Vector3 d)
    {
        for (int k = 0; k < 16; k++)
        {
            bool ok = true; float h = _p.Hauteur(d); for (float s = 2f; s <= 60f && ok; s += 2f) { float n = _p.Hauteur(Vers(d, k * Mathf.Tau / 16, s)); if (h - n > 2.1f || n < 0.3f) ok = false; h = n; }
            if (ok) return true;
        }
        return false;
    }

    /// <summary>Un replat à l'autre bout du monde.</summary>
    Vector3? Loin(int de)
    {
        const int n = 2600; var l = new List<(Vector3 d, float v)>(); for (int i = 0; i < n; i++) { var d = Point(i, n); float loin = d.DistanceTo(_p.Depart) / 2f; if (loin > 0.62f) l.Add((d, loin * 10f + Bruit.Alea(i, de, 5))); }
        foreach (var (d, _) in l.OrderByDescending(x => x.v))
            if (_p.Mer(d) < 0.05f && _p.ZoneAtBrute(d) is var z && !Biomes.Special(z) && z is not (Zone.Mer or Zone.Lagon or Zone.Marais) && _p.Sentier(d) > 14f && _p.Hauteur(d) is > 2f and < 45f && Vierge(d, 20f) && Plat(d, 4f) < 0.9f) return d;
        return null;
    }

    /// <summary>Dénivelé (m) sur un cercle, relevé sur le relief brut : demander l'aplomb calculerait la parcelle entière.</summary>
    float Plat(Vector3 d, float r) { float h = _p.Hauteur(d), m = 0; for (int k = 0; k < 6; k++) m = Mathf.Max(m, Mathf.Abs(_p.Hauteur(Vers(d, k * Mathf.Tau / 6, r)) - h)); return m; }

    /// <summary>Recette : ce qui ne va pas dans ces places, et leur reproductibilité.</summary>
    public static void Controle(Planete p, Action<bool, string> V)
    {
        var s = p.Secrets; var q = new PlacesSecrets(p);
        V(s.Portes.SetEquals(q.Portes) && s.Dormeur == q.Dormeur && s.Fil == q.Fil && s.Portrait == q.Portrait && s.CapDormeur == q.CapDormeur, "secrets différents à graine égale");
        V(s.Portes.Count >= 2 && s.Portes.Count <= (Tous ? 6 : ParMonde), $"{s.Portes.Count} secrets portés");
        foreach (var (nom, d) in new[] { ("dormeur", s.Dormeur), ("fil", s.Fil), ("portrait", s.Portrait) })
        {
            if (d is not { } o) continue; V(p.Altitude(o) > 1f && p.Aplomb(o) > 0.75f, $"secret « {nom} » mal posé ({p.Altitude(o):0.0} m, aplomb {p.Aplomb(o):0.00})");
            V(p.Danger(o) > 8f && p.Lieux.All(l => l.Dir.DistanceTo(o) * p.Rayon > l.Emprise + 8f), $"secret « {nom} » sur un lieu ou un danger");
        }
    }

    public override string ToString() => $"{string.Join(", ", Portes.OrderBy(x => x))} ; dormeur {(Dormeur is { } d ? $"{_p.ZoneAtBrute(d)}" : "aucun")}, fil {(Fil is { } f ? $"{_p.Altitude(f):0} m" : "aucun")}, portrait {(Portrait is { } o ? $"à {o.AngleTo(_p.Depart) * _p.Rayon:0} m du départ" : "aucun")}";
}

public partial class Planete
{
    readonly object _verrouSecrets = new(); PlacesSecrets _secrets;
    /// <summary>Calculé à la première demande, une seule fois, quel que soit le fil qui demande.</summary>
    public PlacesSecrets Secrets { get { if (_secrets != null) return _secrets; lock (_verrouSecrets) return _secrets ??= new PlacesSecrets(this); } }

    /// <summary>Biome dominant sans demander la parcelle : utile pour balayer la planète.</summary>
    public Zone ZoneAtBrute(Vector3 d)
    {
        Span<float> w = stackalloc float[Biomes.Nb]; Poids(d, w, out _); int b = 0; for (int i = 1; i < w.Length; i++) if (w[i] > w[b]) b = i;
        return Mer(d) > 0.5f && b != (int)Zone.Lagon ? Zone.Mer : (Zone)b;
    }
}
