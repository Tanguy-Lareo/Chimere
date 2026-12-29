using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// Un lieu à terre se rejoint-il à pied ? On cherche un vrai chemin sur le relief, de proche en proche, en tâtant le sol tous les deux mètres :
/// ni paroi, ni feu ; l'eau se passe à la nage si le bras est court. « --volet=chemins [--lieu=nom] [--marche] » (World.tscn, --essai).
/// </summary>
public static class Acces
{
    /// <summary>Pente (tangente) montée au pas par toute bête à pattes : 40 degrés, sous les 47 que le jeu admet.</summary>
    public const float Pente = 0.85f;
    /// <summary>Flanc le plus raide où l'on passe de travers sans glisser (cosinus, 45 degrés) : un chemin peut monter doucement au bord d'un versant intenable.</summary>
    public const float Tient = 0.71f;
    /// <summary>Le plus long bras d'eau traversé d'une traite (m).</summary>
    public const float Bras = 60f;
    /// <summary>Largeur du pays d'où l'on doit pouvoir venir (m).</summary>
    public const float Pays = 150f;

    /// <summary>Le chemin le moins raide de « de » à moins de « touche » mètres de « but », en directions de la planète ; null s'il n'y en a pas.</summary>
    public static List<Vector3> Chemin(Planete p, Vector3 de, Vector3 but, float touche = 6f, float pas = 4f, float pente = Pente, int max = 60000)
    {
        var pl = new Plan(de, p.Rayon); var fin = pl.Vers(but); var l = Avance(p, pl, Vector2.Zero, v => v.DistanceTo(fin) < touche, v => v.DistanceTo(fin), pas, pente, max, false, out _); return l?.Select(v => pl.De(v)).ToList();
    }

    /// <summary>Où il faut poser le pied pour découvrir ce lieu : ses cœurs si c'est une merveille, son centre sinon.</summary>
    public static Vector3[] Buts(Lieu l) => l.Merveille is { Coeurs.Count: > 0 } m ? m.Coeurs.Select(c => m.Monde(c).Normalized()).ToArray() : new[] { l.Dir };

    /// <summary>Peut-on venir au lieu depuis le pays alentour ? On remonte le chemin à l'envers, du lieu vers le large. « loin » : jusqu'où l'on a pu remonter.</summary>
    public static bool Ouvert(Planete p, Lieu l, out float loin, float pente = Pente)
    {
        loin = 0; float r = l.Emprise * 0.5f; foreach (var b in Buts(l)) { bool ok = Avance(p, new Plan(b, p.Rayon), Vector2.Zero, v => v.Length() > r + Pays, v => -v.Length() * 0.5f, 4f, pente, 40000, true, out float x) != null; loin = Mathf.Max(loin, x); if (ok) return true; } return false;
    }

    static List<Vector2> Avance(Planete p, Plan pl, Vector2 de, Func<Vector2, bool> la, Func<Vector2, float> reste, float pas, float pente, int max, bool envers, out float loin, Func<Vector2, bool> gene = null)
    {
        loin = 0; var alt = new Dictionary<(int, int), float>(); var cout = new Dictionary<(int, int), float>(); var vient = new Dictionary<(int, int), (int, int)>(); var nage = new Dictionary<(int, int), float>(); var pris = new HashSet<(int, int)>(); var q = new PriorityQueue<(int, int), float>();
        Vector2 V((int x, int y) c) => de + new Vector2(c.x, c.y) * pas; float Sol(Vector2 v) => p.Altitude(pl.De(v)); float A((int, int) c) { if (!alt.TryGetValue(c, out float h)) alt[c] = h = Sol(V(c)); return h; }
        bool Passe(Vector2 a, Vector2 b, float ha, float hb)
        {
            int m = Mathf.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 2f)); float u = a.DistanceTo(b) / m, avant = Mathf.Max(ha, 0); for (int i = 1; i <= m; i++) { float x = Mathf.Max(i == m ? hb : Sol(a.Lerp(b, i / (float)m)), 0); if ((envers ? avant - x : x - avant) > u * pente) return false; avant = x; if (x > 0.1f && p.Aplomb(pl.De(a.Lerp(b, i / (float)m))) < Tient) return false; if (gene != null && gene(a.Lerp(b, i / (float)m))) return false; }   // descendre est toujours permis : on ne regarde que la montée
            return true;
        }
        cout[(0, 0)] = 0; nage[(0, 0)] = 0; q.Enqueue((0, 0), 0);
        while (q.TryDequeue(out var c, out _))
        {
            if (!pris.Add(c)) continue; loin = Mathf.Max(loin, V(c).DistanceTo(de)); if (la(V(c))) { var l = new List<Vector2>(); for (var k = c; ; k = vient[k]) { l.Add(V(k)); if (k == (0, 0)) break; } l.Reverse(); return l; }
            if (pris.Count > max) return null; float h = A(c);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                if (a == 0 && b == 0) continue; var n = (c.Item1 + a, c.Item2 + b); if (pris.Contains(n)) continue; float L = pas * (a != 0 && b != 0 ? 1.414f : 1f), hn = A(n), bras = hn < -1f ? nage[c] + L : 0; if (bras > Bras || p.Danger(pl.De(V(n))) < 1.5f) continue;
                float raide = Mathf.Abs(Mathf.Max(hn, 0) - Mathf.Max(h, 0)) / L, e = cout[c] + L * (1f + 3f * raide * raide + (bras > 0 ? 2f : 0f)); if (e >= cout.GetValueOrDefault(n, 1e9f) || !Passe(V(c), V(n), h, hn)) continue;
                cout[n] = e; vient[n] = c; nage[n] = bras; q.Enqueue(n, e + reste(V(n)));
            }
        }
        return null;
    }

    /// <summary>Le pas suivant d'une bête qui regarde devant elle : elle voit rochers, troncs et marches à moins de trente mètres et passe à côté. Refait toutes les secondes et demie.</summary>
    public class Oeil
    {
        List<Vector3> _l; int _k; float _t = -9; Vector3 _vers;
        /// <summary>« cible » et le résultat sont des points de la scène ; « temps » en secondes.</summary>
        public Vector3 Regarde(Monde m, Vector3 cible, float temps)
        {
            var g = m.Globe; var p = g.P; var moi = m.Joueur.GlobalPosition; var ici = g.Ici(moi); var vers = g.Ici(cible); if (vers.DistanceTo(ici) * p.Rayon < 3f) return cible;
            if (temps < _t || temps - _t > 1.5f || vers.DistanceTo(_vers) * p.Rayon > 4f)
            {
                _t = temps; _vers = vers; _k = 0; var pl = new Plan(ici, p.Rayon); var fin = pl.Vers(vers); bool loin = fin.Length() > 28f; if (loin) fin = fin.Normalized() * 28f;
                var durs = g.Encombrement().Select(o => (p: pl.Vers(o.p.Normalized()), r: o.r + 0.9f, v: o.p.Normalized().Dot(ici) > 0.9f)).Where(o => o.v && o.p.Length() < 40f + o.r && o.p.Length() > o.r).ToArray(); float touche = loin ? 4f : 2f;
                foreach (var o in durs) if (o.p.DistanceTo(fin) < o.r) touche = Mathf.Max(touche, o.r + 2.5f);
                bool Gene(Vector2 v) { foreach (var o in durs) if (o.p.DistanceSquaredTo(v) < o.r * o.r) return true; return false; }
                List<Vector2> Va(float raide) => Avance(p, pl, Vector2.Zero, v => v.DistanceTo(fin) < touche, v => v.DistanceTo(fin), 1.5f, raide, 1500, false, out _, Gene); _l = (Va(0.62f) ?? Va(0.95f))?.Select(v => pl.De(v)).ToList(); if (_l == null) _t = temps + 1.5f;
            }
            if (_l == null) return cible; while (_k < _l.Count - 1 && _l[_k].DistanceTo(ici) * p.Rayon < 2.2f) _k++; return _k == _l.Count - 1 && _l[_k].DistanceTo(ici) * p.Rayon < 2.2f ? cible : g.VersScene(_l[_k] * p.Rayon);
        }
    }

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var args = OS.GetCmdlineUserArgs(); string nom = args.FirstOrDefault(a => a.StartsWith("--lieu="))?[7..]; var lieux = p.Lieux.Where(l => !l.Marin && l.Fond == null && (nom == null || l.Nom.Contains(nom))).ToList(); var fermes = new List<string>();
        foreach (var l in lieux) if (!Ouvert(p, l, out float loin)) fermes.Add($"{l.Nom} ({l.Merveille?.Genre.ToString() ?? l.Genre.ToString()}) remonté sur {loin:0} m");
        controle("tout lieu à terre se rejoint à pied depuis son pays", fermes.Count == 0, $"{lieux.Count - fermes.Count} sur {lieux.Count} ; {string.Join(" | ", fermes.Take(12))}"); if (!args.Contains("--marche")) return;
        // Et la bête, en vrai, depuis le lieu de naissance : elle suit le chemin trouvé, au pas, sans rien toucher à sa physique.
        var j = m.Joueur; var s = m.Survie; foreach (var l in lieux.OrderBy(l => l.Dir.DistanceTo(p.Depart)).Take(nom == null ? 12 : 1).ToList())
        {
            var but = p.Depart.DistanceTo(l.Dir) * p.Rayon; g.Rejoint(p.Depart); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(60); var ici = g.Ici(j.GlobalPosition); List<Vector3> c = null; var cible = l.Dir; foreach (float raide in new[] { 0.5f, 0.67f, Pente }) foreach (var b in Buts(l).OrderBy(b => b.DistanceTo(ici))) if (c == null) { c = Chemin(p, ici, b, 8f, pente: raide); cible = b; }   // le plus doux d'abord, comme on le ferait if (c == null) { controle($"aller à pied à « {l.Nom} »", false, $"pas de chemin depuis la naissance, à {but:0} m"); continue; }
            float total = 0, monte = 0, pire = 0; for (int i = 1; i < c.Count; i++) { float d = c[i].DistanceTo(c[i - 1]) * p.Rayon, h = Mathf.Max(p.Altitude(c[i]), 0) - Mathf.Max(p.Altitude(c[i - 1]), 0); total += d; monte += Mathf.Max(h, 0); pire = Mathf.Max(pire, h / d); }
            if (args.FirstOrDefault(a => a.StartsWith("--point=")) is { } pt) { int de = int.Parse(pt[8..]); GD.Print("[chemin] " + string.Join(" ; ", Enumerable.Range(de, 26).Where(i => i < c.Count).Select(i => $"{i} : {p.Altitude(c[i]):0.0} m, aplomb {p.Aplomb(c[i]):0.00}"))); c = c.Skip(de).ToList(); g.Rejoint(c[0]); j.Place(Vector3.Zero, 0); await images(60); }   // reprendre le chemin d'un point donné
            m.Aventure?.Lieux.Remove(l.Id); m.Exploration.Carnet.Lieux.Remove(l.Id); var autres = new HashSet<int>(p.Lieux.Where(x => x.Id != l.Id).Select(x => x.Id)); var oeil = new Oeil(); int k = 0, cale = 0; float t = 0, biais = 0, nage = 0; bool ok = false; int loinK = -1; float pasT = args.Any(a => a.StartsWith("--point=")) ? 0.5f : 5f; float tK = 0; if (s != null) s.Insensible = true;
            for (; t < total / Mathf.Max(1f, j.Marche) * 2.5f + 40 && !ok; t += 1 / 60f)
            {
                if (s != null) { s.Faim = s.FaimMax; s.Soif = s.SoifMax; s.Endurance = s.EnduranceMax; } ici = g.Ici(j.GlobalPosition); for (int i = k; i < Mathf.Min(c.Count, k + 12); i++) if (c[i].DistanceTo(ici) <= c[k].DistanceTo(ici) && Mathf.Abs(p.Altitude(c[i]) - p.Altitude(ici)) < 2f) k = i; while (k < c.Count - 1 && c[k].DistanceTo(ici) * p.Rayon < 5f) k++;   // un détour l'a menée plus loin sur le chemin : on repart du point le plus proche if (j.Nage) nage += 1 / 60f;
                var devant = g.VersScene((k == c.Count - 1 ? cible : c[Mathf.Min(k + 3, c.Count - 1)]) * p.Rayon); var v = (j.Nage ? devant : oeil.Regarde(m, devant, t)) - j.GlobalPosition; v.Y = 0; biais -= 1 / 60f; if (biais < -1f && j.VitesseSol < 0.4f && t > 2) { cale++; biais = 1.3f + 0.6f * (cale % 5); }
                j.ToucheSaut = biais > 0 && Mathf.PosMod(t, 0.8f) < 0.15f; j.Voulu = v.Normalized().Rotated(Vector3.Up, biais > 0 ? (cale % 2 == 0 ? 1.1f : -1.1f) : 0); await images(1); ok = g.Touche(j.GlobalPosition, 6f, autres) == l;
                if (k > loinK) { loinK = k; tK = t; } else if (t - tK > 60) break;   // une minute sans avancer : inutile d'insister
                if (args.Contains("--trace") && (int)(t / pasT) != (int)((t - 1 / 60f) / pasT)) GD.Print($"[chemin] {t:0} s, point {k}/{c.Count}, à {c[k].DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0.0} m, moi à {p.Altitude(g.Ici(j.GlobalPosition)):0.0} (corps {j.GlobalPosition.Y - m.Sol.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0} au-dessus, aplomb {p.Aplomb(g.Ici(j.GlobalPosition)):0.00}), point à {p.Altitude(c[k]):0.0}, visé {v.Length():0.0} m plus loin, reste {cible.DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0} m, {j.VitesseSol:0.0} m/s, voulu {j.Voulu.Length():0.0}, sol {j.IsOnFloor()}, vol {j.EnVol}, nage {j.Nage}, retenu {j.Retenu}, {p.ZoneAt(g.Ici(j.GlobalPosition))}, détours {cale}, « {m.Hud.DerniereNote} », {EssaisPistes.Contre(m)}");
            }
            j.Voulu = Vector3.Zero; j.ToucheSaut = false; controle($"aller à pied à « {l.Nom} »", ok, $"{l.Merveille?.Genre.ToString() ?? l.Genre.ToString()}, à {but:0} m, chemin de {total:0} m qui monte de {monte:0} m, pente la plus raide {pire:0.00} ; {t:0} s au pas, {cale} détour(s), {nage:0} s à la nage, reste {cible.DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0} m{(ok ? "" : $", arrêtée au point {k} sur {c.Count}, sol {p.Altitude(g.Ici(j.GlobalPosition)):0.0} puis {string.Join(" ", Enumerable.Range(k, 6).Where(i => i < c.Count).Select(i => p.Altitude(c[i]).ToString("0.0")))}, contre {EssaisPistes.Contre(m)}")}");
        }
    }
}
