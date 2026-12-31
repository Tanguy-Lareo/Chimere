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
    /// <summary>Le bras d'eau que passe d'une traite la moins bonne nageuse : vingt-quatre secondes d'endurance, à un mètre et demi par seconde, et une marge. Une odeur ne mène plus au large que s'il n'y a pas d'autre chemin.</summary>
    public const float BrasSur = 25f;
    /// <summary>Largeur du pays d'où l'on doit pouvoir venir (m).</summary>
    public const float Pays = 150f;

    /// <summary>Le chemin le moins raide de « de » à moins de « touche » mètres de « but », en directions de la planète ; null s'il n'y en a pas. « durs » : rochers et reliefs vus d'ici, à contourner.</summary>
    public static List<Vector3> Chemin(Planete p, Vector3 de, Vector3 but, float touche = 6f, float pas = 4f, float pente = Pente, int max = 60000, bool contourne = false, List<(Vector3 p, float r)> durs = null)
    {
        var pl = new Plan(de, p.Rayon); var fin = pl.Vers(but); var bati = contourne ? Bati(p, de, but) : null; var murs = p.Merveilles?.Toutes.Where(m => (de.DistanceTo(m.Dir) < de.DistanceTo(but) + m.Rayon / p.Rayon) && !m.Barre(m.Local(de)) && !m.Barre(m.Local(but))).ToList() ?? new();
        var gros = durs?.Select(o => (d: o.p.Normalized(), r: (o.r + 1f) / p.Rayon)).Where(o => o.d.DistanceTo(de) > o.r && o.d.DistanceTo(but) > o.r).ToList() ?? new();
        Func<Vector2, bool> gene = bati == null && murs.Count == 0 && gros.Count == 0 ? null : v => { var d = pl.De(v); foreach (var o in gros) if (o.d.DistanceTo(d) < o.r) return true; if (bati?.Invoke(d) == true) return true; foreach (var m in murs) if (m.Dir.DistanceTo(d) * p.Rayon < m.Rayon && m.Barre(m.Local(d))) return true; return false; }; var l = Avance(p, pl, Vector2.Zero, v => v.DistanceTo(fin) < touche, v => v.DistanceTo(fin), pas, pente, max, false, out _, gene); return l?.Select(v => pl.De(v)).ToList();
    }

    /// <summary>Le chemin jusqu'au premier point qui convient, bras d'eau courts compris ; null s'il n'y en a pas. « gene » : ce qui se contourne, dans le plan tangent en « de ».</summary>
    public static List<Vector3> Jusqu(Planete p, Vector3 de, Func<Vector3, float, bool> la, float pas, int max, Func<Vector2, bool> gene = null, float bras = Bras)
    {
        var pl = new Plan(de, p.Rayon); List<Vector2> A(float nage) => Avance(p, pl, Vector2.Zero, v => { var d = pl.De(v); return la(d, p.Altitude(d)); }, _ => 0f, pas, Pente, max, false, out _, gene, nage);
        return (A(BrasSur) ?? (bras > BrasSur ? A(bras) : null))?.Select(pl.De).ToList();   // sur une île, mieux vaut sentir l'autre rive que rien
    }

    /// <summary>Les chemins des « combien » premiers buts atteints à pied, du plus court au plus long, d'une seule recherche. Bras d'eau sûrs d'abord ; à la nage si rien ne se rejoint autrement.</summary>
    public static List<(int but, List<Vector3> pts)> Premiers(Planete p, Vector3 de, List<Vector3> buts, float touche, int combien, float pas, int max, Func<Vector2, bool> gene = null, Func<int, int> groupe = null)
    {
        touche /= p.Rayon; groupe ??= i => i; var pl = new Plan(de, p.Rayon);
        List<(int, List<Vector3>)> A(float nage)
        {
            var pris = new HashSet<int>(); var ordre = new List<int>(); var tous = new List<List<Vector2>>();
            bool La(Vector2 v) { var d = pl.De(v); for (int i = 0; i < buts.Count; i++) if (buts[i].DistanceTo(d) < touche && pris.Add(groupe(i))) { ordre.Add(i); return true; } return false; }
            Avance(p, pl, Vector2.Zero, La, _ => 0f, pas, Pente, max, false, out _, gene, nage, tous, combien); return tous.Select((l, k) => (ordre[k], l.Select(pl.De).ToList())).ToList();
        }
        var r = A(BrasSur); return r.Count > 0 ? r : A(Bras);
    }

    /// <summary>Ce que l'on contourne en chemin : les autres lieux, leurs os et leurs murs. Pas celui où l'on va, ni celui dont on part.</summary>
    static Func<Vector3, bool> Bati(Planete p, Vector3 de, Vector3 but)
    {
        var l = p.Lieux.Where(x => x.Merveille == null && x.Fond == null && !x.Marin && x.Dir.DistanceTo(de) * p.Rayon > x.Emprise && x.Dir.DistanceTo(but) * p.Rayon > x.Emprise).ToList(); return d => l.Any(x => x.Dir.DistanceTo(d) * p.Rayon < x.Emprise * 0.97f);
    }

    /// <summary>Les eaux d'une planète, en points espacés d'une quinzaine de mètres : par où passer à la nage d'un bout à l'autre du monde, là où un plan ne suffit plus.</summary>
    public sealed class Eaux
    {
        const float Fond = 2.2f; readonly Planete _p; readonly List<Vector3> _pts = new(); readonly Dictionary<Vector3I, List<int>> _cases = new(); readonly float _lien; float[] _long; int[] _vient;
        public Eaux(Planete p)
        {
            _p = p; int n = Mathf.RoundToInt(4 * Mathf.Pi * p.Rayon * p.Rayon / 150f); _lien = 21f / p.Rayon;
            for (int i = 0; i < n; i++) { float y = 1 - 2 * (i + 0.5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.3999632f; var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); if (p.Hauteur(d) > -Fond) continue; var c = Case(d); if (!_cases.TryGetValue(c, out var l)) _cases[c] = l = new(); l.Add(_pts.Count); _pts.Add(d); }
        }
        Vector3I Case(Vector3 d) => new(Mathf.FloorToInt(d.X / _lien), Mathf.FloorToInt(d.Y / _lien), Mathf.FloorToInt(d.Z / _lien));
        IEnumerable<int> Autour(Vector3 d) { var c = Case(d); for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (_cases.TryGetValue(c + new Vector3I(x, y, z), out var l)) foreach (int i in l) if (_pts[i].DistanceTo(d) < _lien) yield return i; }
        int Pres(Vector3 d) { int m = -1; float e = 40f / _p.Rayon; for (int i = 0; i < _pts.Count; i++) if (_pts[i].DistanceTo(d) is var x && x < e) { e = x; m = i; } return m; }

        /// <summary>Mesure toutes les distances à la nage depuis ce point.</summary>
        public Eaux Depuis(Vector3 de)
        {
            _long = new float[_pts.Count]; System.Array.Fill(_long, 1e9f); _vient = new int[_pts.Count]; int k = Pres(de); if (k < 0) return this; var q = new PriorityQueue<int, float>(); _long[k] = 0; _vient[k] = -1; q.Enqueue(k, 0);
            while (q.TryDequeue(out int i, out float e)) { if (e > _long[i]) continue; foreach (int j in Autour(_pts[i])) { float x = e + _pts[i].DistanceTo(_pts[j]) * _p.Rayon; if (x < _long[j]) { _long[j] = x; _vient[j] = i; q.Enqueue(j, x); } } }
            return this;
        }
        /// <summary>À quelle eau d'un seul tenant appartient chaque point, et combien elle en compte.</summary>
        (int[] bassin, List<int> tailles) Bassins()
        {
            var bassin = new int[_pts.Count]; var tailles = new List<int> { 0 }; var pile = new Stack<int>();
            for (int i = 0; i < _pts.Count; i++) { if (bassin[i] > 0) continue; int b = tailles.Count, n = 0; bassin[i] = b; pile.Push(i); while (pile.TryPop(out int k)) { n++; foreach (int j in Autour(_pts[k])) if (bassin[j] == 0) { bassin[j] = b; pile.Push(j); } } tailles.Add(n); }
            return (bassin, tailles);
        }
        /// <summary>Le plus près possible de ce point, une eau libre qui communique avec le large : dans un étang, une bête de mer passerait sa vie en prison. Sans mer digne de ce nom, la plus vaste des eaux.</summary>
        public Vector3 Ouverte(Vector3 pres, float fond)
        {
            var (bassin, tailles) = Bassins();
            int grand = tailles.Max(); foreach (int i in Enumerable.Range(0, _pts.Count).Where(i => tailles[bassin[i]] > grand / 3).OrderBy(i => _pts[i].DistanceTo(pres)))
            {
                var d = _pts[i]; if (_p.Altitude(d) > -fond || _p.Merveilles?.Pres(d, 10f) == true) continue; var b = Planete.Base(d); bool libre = true;
                for (int k = 0; k < 6 && libre; k++) { float t = k * Mathf.Tau / 6; libre = _p.Altitude((d * _p.Rayon + (b.X * Mathf.Cos(t) + b.Z * Mathf.Sin(t)) * 14f).Normalized()) < -fond * 0.6f; } if (libre) return d;
            }
            return _p.EauLibre(pres, fond);
        }
        /// <summary>Mètres à la nage jusqu'à ce point ; un milliard s'il est dans une autre eau.</summary>
        public float Jusqu(Vector3 a) => Pres(a) is var k && k < 0 ? 1e9f : _long[k];
        public List<Vector3> Chemin(Vector3 a) { int k = Pres(a); if (k < 0 || _long[k] > 1e8f) return null; var l = new List<Vector3> { a }; for (; k >= 0; k = _vient[k]) l.Add(_pts[k]); l.Reverse(); return l; }
    }

    /// <summary>Où il faut poser le pied pour découvrir ce lieu : ses cœurs si c'est une merveille, son centre sinon.</summary>
    public static Vector3[] Buts(Lieu l) => l.Merveille is { Coeurs.Count: > 0 } m ? m.Coeurs.Select(c => m.Monde(c).Normalized()).ToArray() : new[] { l.Dir };

    /// <summary>Peut-on venir au lieu depuis le pays alentour ? On remonte le chemin à l'envers, du lieu vers le large. « loin » : jusqu'où l'on a pu remonter.</summary>
    public static bool Ouvert(Planete p, Lieu l, out float loin, float pente = Pente)
    {
        loin = 0; float r = l.Emprise * 0.5f; foreach (var b in Buts(l)) { bool ok = Avance(p, new Plan(b, p.Rayon), Vector2.Zero, v => v.Length() > r + Pays, v => -v.Length() * 0.5f, 4f, pente, 40000, true, out float x) != null; loin = Mathf.Max(loin, x); if (ok) return true; } return false;
    }

    static List<Vector2> Avance(Planete p, Plan pl, Vector2 de, Func<Vector2, bool> la, Func<Vector2, float> reste, float pas, float pente, int max, bool envers, out float loin, Func<Vector2, bool> gene = null, float nageMax = Bras, List<List<Vector2>> tous = null, int combien = 1)
    {
        loin = 0; var alt = new Dictionary<(int, int), float>(); var cout = new Dictionary<(int, int), float>(); var vient = new Dictionary<(int, int), (int, int)>(); var nage = new Dictionary<(int, int), float>(); var pris = new HashSet<(int, int)>(); var q = new PriorityQueue<(int, int), float>();
        Vector2 V((int x, int y) c) => de + new Vector2(c.x, c.y) * pas; float Sol(Vector2 v) => p.Altitude(pl.De(v)); float A((int, int) c) { if (!alt.TryGetValue(c, out float h)) alt[c] = h = Sol(V(c)); return h; }
        float tient = 1f;   // le flanc le plus raide tâté au dernier pas
        bool Passe(Vector2 a, Vector2 b, float ha, float hb)
        {
            tient = 1f; int m = Mathf.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 2f)); float u = a.DistanceTo(b) / m, avant = Mathf.Max(ha, 0); for (int i = 1; i <= m; i++) { float x = Mathf.Max(i == m ? hb : Sol(a.Lerp(b, i / (float)m)), 0); if ((envers ? avant - x : x - avant) > u * pente) return false; avant = x; if (x > 0.1f && (tient = Mathf.Min(tient, p.Aplomb(pl.De(a.Lerp(b, i / (float)m))))) < Tient) return false; if (gene != null) for (int k = 1; k <= 3; k++) if (gene(a.Lerp(b, (i - 1 + k / 3f) / m))) return false; }   // descendre est toujours permis : on ne regarde que la montée
            return true;
        }
        cout[(0, 0)] = 0; nage[(0, 0)] = 0; q.Enqueue((0, 0), 0);
        while (q.TryDequeue(out var c, out _))
        {
            if (!pris.Add(c)) continue; loin = Mathf.Max(loin, V(c).DistanceTo(de)); if (la(V(c))) { var l = new List<Vector2>(); for (var k = c; ; k = vient[k]) { l.Add(V(k)); if (k == (0, 0)) break; } l.Reverse(); if (tous == null) return l; tous.Add(l); if (tous.Count >= combien) return l; }
            if (pris.Count > max) return null; float h = A(c);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                if (a == 0 && b == 0) continue; var n = (c.Item1 + a, c.Item2 + b); if (pris.Contains(n)) continue; float L = pas * (a != 0 && b != 0 ? 1.414f : 1f), hn = A(n), bras = hn < -1f ? nage[c] + L : 0; if (bras > nageMax || p.Danger(pl.De(V(n))) < 1.5f) continue;
                float raide = Mathf.Abs(Mathf.Max(hn, 0) - Mathf.Max(h, 0)) / L, e = cout[c] + L * (1f + 3f * raide * raide + (bras > 0 ? 2f : 0f)); if (e >= cout.GetValueOrDefault(n, 1e9f) || !Passe(V(c), V(n), h, hn)) continue;
                // Une corniche passe, mais un faux pas y jette à l'eau, et la nageuse n'en remonte pas : mieux vaut un détour sur du plat et une grève douce.
                e += L * (8f * Mathf.Max(0, 0.86f - tient) + (h < -0.3f && hn > 0 ? 6f * Mathf.Max(0, raide - 0.35f) : 0)); if (e >= cout.GetValueOrDefault(n, 1e9f)) continue;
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
        // « --de=x,y,z » : depuis ce point, par la route que le conseil prendrait.
        var de0 = args.FirstOrDefault(a => a.StartsWith("--de="))?[5..].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var depart = de0 == null ? p.Depart : new Vector3(de0[0], de0[1], de0[2]).Normalized();
        // Et la bête, en vrai, depuis le lieu de naissance : elle suit le chemin trouvé, au pas, sans rien toucher à sa physique.
        var j = m.Joueur; var s = m.Survie; foreach (var l in lieux.OrderBy(l => l.Dir.DistanceTo(depart)).Take(nom == null ? 12 : 1).ToList())
        {
            var but = depart.DistanceTo(l.Dir) * p.Rayon; g.Rejoint(depart); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(60); var ici = g.Ici(j.GlobalPosition); List<Vector3> c = null; var cible = l.Dir; if (de0 != null && Premiers(p, ici, Buts(l).ToList(), 8f, 1, 5f, 60000, Guide.Gene(p, ici, m.Exploration.Carnet.Lieux, Pistes.Durs(g, ici))) is { Count: > 0 } r0) { c = r0[0].pts; cible = Buts(l)[r0[0].but]; } foreach (float raide in new[] { 0.5f, 0.67f, Pente }) foreach (var b in Buts(l).OrderBy(b => b.DistanceTo(ici))) if (c == null) { c = Chemin(p, ici, b, 8f, pente: raide); cible = b; }   // le plus doux d'abord, comme on le ferait if (c == null) { controle($"aller à pied à « {l.Nom} »", false, $"pas de chemin depuis la naissance, à {but:0} m"); continue; }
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
