using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Godot;

namespace Chimere.World;

/// <summary>
/// Règle du générateur : on ressort à pied, ou à la nage, de toute cuvette. Là où le relief n'offre pas de sortie, un cône d'éboulis
/// descend du point le plus bas du bord jusqu'au fond ; rien ne bouge ailleurs, et le bord lui-même reste en place.
/// La règle ne dépend que du relief : chaque parcelle la calcule de son côté et trouve la même chose que ses voisines, dans n'importe
/// quel ordre et sur n'importe quel fil.
/// </summary>
public partial class Planete
{
    /// <summary>Pente (tangente) où toute bête tient debout : 45 degrés. Pente des éboulis : 32.</summary>
    public const float Raide = 1f; const float Talus = 0.62f;
    /// <summary>Au-delà de tant de sommets atteints (deux hectares), on est dans le pays, plus dans un trou.</summary>
    const int Vaste = 3000;
    /// <summary>Dans la roche taillée d'une merveille, seules les entailles se comblent ; un grand creux y est voulu, avec ses rampes.</summary>
    const int Entaille = 60;

    /// <summary>Une parcelle avant éboulis : ses sommets, l'altitude où l'on y va (l'eau porte), ses facettes.</summary>
    class Terrain
    {
        public Vector3[] P; public float[] Y;
        /// <summary>Sommets dont une autre règle répond : roche posée ou taillée d'une merveille, bouche d'une montagne creuse.</summary>
        public Regle[] Regles;
        /// <summary>Par facette : 0 à 2, le coin le plus bas ; plus 4 si l'on y tient debout ; plus 8 si la maille est coupée dans l'autre sens.</summary>
        public byte[] F;
        /// <summary>Un sommet du gros de la parcelle ; ceux d'où l'on y vient et ceux où l'on va de là, sans quitter la parcelle.</summary>
        public int Racine; public bool[] Vient, Va; public bool Entier;
        /// <summary>De la racine, sort-on ? 0 : pas encore cherché ; 1 : oui.</summary>
        public int Sort;
    }
    Terrain[] _terrain;

    Terrain TerrainDe(int f, int a, int b)
    {
        int k = Cle(f, a, b); var t = Volatile.Read(ref _terrain[k]); if (t != null) return t;
        const int L = C + 1; t = new Terrain { P = new Vector3[L * L], Y = new float[L * L], F = new byte[C * C * 2] };
        for (int i = 0; i < L; i++) for (int j = 0; j < L; j++) t.P[i * L + j] = Calcule(f, a * C + i, b * C + j);
        for (int q = 0; q < L * L; q++) { float l = t.P[q].Length(), alt = l - Rayon; t.Y[q] = Mathf.Max(alt, -0.5f); if (AutreRegle(t.P[q] / l) is var re && re != Regle.Aucune) (t.Regles ??= new Regle[L * L])[q] = re; }
        for (int i = 0; i < C; i++) for (int j = 0; j < C; j++) for (int s = 0; s < 2; s++)
        {
            Coins(f, a * C + i, b * C + j, s, out int x, out int y, out int z); int o = i * L + j; int A = o + (x >> 1) * L + (x & 1), B = o + (y >> 1) * L + (y & 1), D = o + (z >> 1) * L + (z & 1);
            t.F[(i * C + j) * 2 + s] = (byte)(Juge(t.P[A], t.P[B], t.P[D], t.Y[A], t.Y[B], t.Y[D]) + (B - o == L && D - o == 1 || A - o == L ? 0 : 8));
        }
        // Le gros de la parcelle : d'un sommet central, sinon d'un autre qui n'y mène pas.
        int mieux = 0; for (int e = 0, dep = L * L / 2; e < 4 && dep >= 0 && mieux < 400; e++)
        {
            var v = Parcours(t.F, dep, true); int n = 0, autre = -1; for (int q = 0; q < v.Length; q++) if (v[q]) n++; else if (autre < 0 || Bruit.Alea(q, e, 7) < 0.02f) autre = q;
            if (n > mieux) { mieux = n; t.Racine = dep; t.Vient = v; } dep = autre;
        }
        t.Entier = mieux == L * L; t.Va = Parcours(t.F, t.Racine, false);
        Volatile.Write(ref _terrain[k], t); return t;
    }

    /// <summary>Dans une parcelle seule : les sommets qui mènent à un autre (à rebours), ou ceux où il mène.</summary>
    static bool[] Parcours(byte[] F, int de, bool rebours)
    {
        const int L = C + 1; var vu = new bool[L * L]; Span<int> file = stackalloc int[L * L]; int n = 0; vu[de] = true; file[n++] = de;
        for (int q = 0; q < n; q++)
        {
            int v = file[q], i = v / L, j = v % L;
            for (int di = -1; di <= 0; di++) for (int dj = -1; dj <= 0; dj++)
            {
                int x = i + di, y = j + dj; if (x < 0 || y < 0 || x >= C || y >= C) continue; int moi = -di * 2 - dj, e = (x * C + y) * 2, o = x * L + y;
                for (int s = 0; s < 2; s++)
                {
                    byte f = F[e + s]; Coins(f, s, out int a, out int b, out int c); if (a != moi && b != moi && c != moi) continue; int bas = (f & 3) switch { 0 => a, 1 => b, _ => c };
                    if ((f & 4) == 0) { if (!rebours) { int w = o + (bas >> 1) * L + (bas & 1); if (!vu[w]) { vu[w] = true; file[n++] = w; } continue; } if (bas != moi) continue; }
                    int k = o + (a >> 1) * L + (a & 1); if (!vu[k]) { vu[k] = true; file[n++] = k; } k = o + (b >> 1) * L + (b & 1); if (!vu[k]) { vu[k] = true; file[n++] = k; } k = o + (c >> 1) * L + (c & 1); if (!vu[k]) { vu[k] = true; file[n++] = k; }
                }
            }
        }
        return vu;
    }
    static void Coins(byte f, int s, out int a, out int b, out int c) { if ((f & 8) == 0) { if (s == 0) { a = 0; b = 2; c = 1; } else { a = 2; b = 3; c = 1; } } else if (s == 0) { a = 0; b = 2; c = 3; } else { a = 0; b = 3; c = 1; } }

    /// <summary>Les trois coins d'une facette, codés 2 × pas en i + pas en j, dans l'ordre de l'affichage.</summary>
    static void Coins(int f, int i, int j, int s, out int a, out int b, out int c)
    {
        if (Bruit.Alea(i + f * 5000, j, 3) < 0.5f) { if (s == 0) { a = 0; b = 2; c = 1; } else { a = 2; b = 3; c = 1; } } else if (s == 0) { a = 0; b = 2; c = 3; } else { a = 0; b = 3; c = 1; }
    }

    byte Juge(Vector3 a, Vector3 b, Vector3 c, float ya, float yb, float yc)
    {
        int bas = ya <= yb && ya <= yc ? 0 : yb <= yc ? 1 : 2; var u = a.Normalized();
        // Sous l'eau, c'est la surface qui compte.
        a = u * (Rayon + ya); b = b.Normalized() * (Rayon + yb); c = c.Normalized() * (Rayon + yc);
        return (byte)(Mathf.Abs((b - a).Cross(c - a).Normalized().Dot(u)) > 1f / Mathf.Sqrt(1f + Raide * Raide) ? bas + 4 : bas);
    }

    public enum Regle : byte { Aucune, Taille, Autre }
    /// <summary>La roche des merveilles et les bouches des montagnes ont leurs propres chemins, essayés à part.</summary>
    public Regle AutreRegle(Vector3 d)
    {
        if (Merveilles?.En(d, out _) is not null)
        {
            float alt = Hauteur(d); if (Merveilles.Marche(d, alt) > alt + 0.1f) return Regle.Autre;
            if (Mathf.Abs(alt - Brute(d)) > 0.6f && !Lieux.Any(l => l.Merveille == null && l.Fond == null && l.Dir.DistanceTo(d) * Rayon < l.Emprise * 1.9f + 1f)) return Regle.Taille;
        }
        return MassifPres(d, out var q)?.EntreePres(q, 3f) != null ? Regle.Autre : Regle.Aucune;
    }

    /// <summary>Numéros d'un sommet : un seul en général, deux sur une arête du cube, trois à un coin. Le plus petit fait foi.</summary>
    int Jumeaux(int o, Span<int> r)
    {
        int m = N + 1, j = o % m, i = o / m % m, f = o / m / m; r[0] = o; if (i > 0 && j > 0 && i < N && j < N) return 1;
        var d = Direction(f, i / (float)N * 2 - 1, j / (float)N * 2 - 1); float haut = Mathf.Max(Mathf.Abs(d.X), Mathf.Max(Mathf.Abs(d.Y), Mathf.Abs(d.Z))) - 1e-4f; int nb = 0;
        for (int g = 0; g < 6; g++)
        {
            var (n, u, v) = Faces[g]; float q = d.Dot(n); if (q < haut) continue;
            int x = Mathf.RoundToInt((Mathf.Atan(d.Dot(u) / q) * 4 / Mathf.Pi + 1) / 2 * N), y = Mathf.RoundToInt((Mathf.Atan(d.Dot(v) / q) * 4 / Mathf.Pi + 1) / 2 * N); r[nb++] = (g * m + x) * m + y;
        }
        return nb;
    }

    /// <summary>
    /// Recherche des trous autour d'une parcelle. Un sommet mène aux trois coins de chaque facette voisine où l'on tient debout, et au
    /// seul point bas des facettes trop raides : on y glisse.
    /// </summary>
    class Fouille
    {
        readonly Planete _p; readonly int _m; readonly Dictionary<int, Case> _cases = new(); Case _la; int _cle = -1, _tour;
        class Case { public Terrain T; public int F, A, B; public readonly byte[] Etat = new byte[(C + 1) * (C + 1)]; public readonly int[] Vu = new int[(C + 1) * (C + 1)]; }
        const byte Inconnu = 0, Sort = 1, Pris = 2;
        /// <summary>Altitudes corrigées, sommet par sommet.</summary>
        public readonly Dictionary<int, float> Neuf = new();
        public Fouille(Planete p) { _p = p; _m = p.N + 1; }

        Case Cas(int f, int a, int b)
        {
            int k = _p.Cle(f, a, b); if (k == _cle) return _la; if (!_cases.TryGetValue(k, out var c)) _cases[k] = c = new Case { T = _p.TerrainDe(f, a, b), F = f, A = a, B = b }; _cle = k; return _la = c;
        }
        /// <summary>Un sommet n'a qu'une case : celle de son plus petit numéro.</summary>
        Case Cas(int o, out int q)
        {
            int j = o % _m, i = o / _m % _m, f = o / _m / _m, a = Math.Min(i / C, _p.NP - 1), b = Math.Min(j / C, _p.NP - 1); q = (i - a * C) * (C + 1) + j - b * C; return Cas(f, a, b);
        }
        int Un(int o) { int j = o % _m, i = o / _m % _m; if (i > 0 && j > 0 && i < _p.N && j < _p.N) return o; Span<int> r = stackalloc int[6]; int n = _p.Jumeaux(o, r); int u = r[0]; for (int k = 1; k < n; k++) u = Math.Min(u, r[k]); return u; }

        /// <summary>Facettes autour d'un sommet : leurs trois coins (numéros uniques), leur jugement et leur numéro.</summary>
        int Autour(int o, Span<(int a, int b, int c, byte f, int x)> r)
        {
            Span<int> js = stackalloc int[6]; int nj = _p.Jumeaux(o, js), nb = 0, n = _p.N;
            for (int g = 0; g < nj; g++)
            {
                int q = js[g], j = q % _m, i = q / _m % _m, f = q / _m / _m;
                for (int di = -1; di <= 0; di++) for (int dj = -1; dj <= 0; dj++)
                {
                    int x = i + di, y = j + dj; if (x < 0 || y < 0 || x >= n || y >= n ) continue; int moi = -di * 2 - dj;
                    var c = Cas(f, x / C, y / C); int e = ((x - c.A * C) * C + y - c.B * C) * 2, o0 = (f * _m + x) * _m + y;
                    for (int s = 0; s < 2; s++)
                    {
                        byte fa = c.T.F[e + s]; Coins(fa, s, out int k0, out int k1, out int k2); if (k0 != moi && k1 != moi && k2 != moi) continue;
                        r[nb++] = (Un(o0 + (k0 >> 1) * _m + (k0 & 1)), Un(o0 + (k1 >> 1) * _m + (k1 & 1)), Un(o0 + (k2 >> 1) * _m + (k2 & 1)), fa, ((f * n + x) * n + y) * 2 + s);
                    }
                }
            }
            return nb;
        }
        static int Bas((int a, int b, int c, byte f, int x) t) => (t.f & 3) switch { 0 => t.a, 1 => t.b, _ => t.c };

        readonly List<int> _file = new();
        /// <summary>Sort-on d'ici ? Suit tous les chemins jusqu'à un sommet dont on sort, ou jusqu'au grand pays.</summary>
        bool Sortie(int o)
        {
            var c = Cas(o, out int q); if (c.Etat[q] != Inconnu) return c.Etat[q] == Sort; if (Sur(c, q)) return true;
            _tour++; _file.Clear(); bool sort = false, taille = false; Span<(int, int, int, byte, int)> t = stackalloc (int, int, int, byte, int)[16];
            void Va(int v) { var c = Cas(v, out int q); if (c.Vu[q] == _tour) return; c.Vu[q] = _tour; _file.Add(v); var re = c.T.Regles?[q] ?? Regle.Aucune; taille |= re == Regle.Taille; if (c.Etat[q] == Sort || Sur(c, q) || re == Regle.Autre) sort = true; }
            Va(o); for (int i = 0; i < _file.Count && !sort; i++) { if (_file.Count > Vaste) sort = true; int n = Autour(_file[i], t); for (int k = 0; k < n && !sort; k++) { var x = t[k]; if ((x.Item4 & 4) != 0) { Va(x.Item1); Va(x.Item2); Va(x.Item3); } else Va(Bas(x)); } }
            if (sort || taille && _file.Count > Entaille) { c = Cas(o, out q); c.Etat[q] = Sort; return true; }
            foreach (int v in _file) { var d = Cas(v, out int w); d.Etat[w] = Pris; } return false;
        }
        /// <summary>Déjà su par une autre recherche : ce sommet mène au gros de sa parcelle, et de là on sort.</summary>
        static bool Sur(Case c, int q) => Volatile.Read(ref c.T.Sort) == 1 && c.T.Vient[q];

        /// <summary>Du gros de cette parcelle, sort-on ? D'abord par une voisine où c'est su, sinon en cherchant.</summary>
        bool Gros(int f, int a, int b)
        {
            var c = Cas(f, a, b); var t = c.T; if (Volatile.Read(ref t.Sort) == 1) return true; bool sort = false; const int L = C + 1;
            bool Par(int da, int db)
            {
                if (a + da < 0 || b + db < 0 || a + da >= _p.NP || b + db >= _p.NP) return false; var v = Volatile.Read(ref _p._terrain[_p.Cle(f, a + da, b + db)]); if (v == null || Volatile.Read(ref v.Sort) != 1) return false;
                for (int i = 0; i < L; i++) { int ici = da != 0 ? (da > 0 ? C : 0) * L + i : i * L + (db > 0 ? C : 0), la = da != 0 ? (da > 0 ? 0 : C) * L + i : i * L + (db > 0 ? 0 : C); if (t.Va[ici] && v.Vient[la]) return true; } return false;
            }
            sort = Par(-1, 0) || Par(1, 0) || Par(0, -1) || Par(0, 1) || Sortie(Un((f * _m + a * C + t.Racine / L) * _m + b * C + t.Racine % L)); if (sort) Volatile.Write(ref t.Sort, 1); return sort;
        }

        /// <summary>Comble les trous qui touchent une parcelle.</summary>
        public void Lance(int f, int a, int b)
        {
            // Le cas courant : toute la parcelle se tient, et l'on en sort. Rien d'autre à faire.
            bool gros = Gros(f, a, b); if (gros && Cas(f, a, b).T.Entier) return;
            var fait = new HashSet<int>(); Span<(int, int, int, byte, int)> t = stackalloc (int, int, int, byte, int)[16];
            for (int i = 0; i <= C; i++) for (int j = 0; j <= C; j++)
            {
                int o = Un((f * _m + a * C + i) * _m + b * C + j); if (Sortie(o) || !fait.Add(o)) continue;
                // Le trou entier, avec ceux qui s'y accolent.
                var trou = new List<int> { o }; for (int k = 0; k < trou.Count && k < 4 * Vaste; k++) { int n = Autour(trou[k], t); for (int q = 0; q < n; q++) { var x = t[q]; foreach (int v in new[] { x.Item1, x.Item2, x.Item3 }) if (!fait.Contains(v) && !Sortie(v)) { fait.Add(v); trou.Add(v); } } }
                if (trou.Count < 4 * Vaste) Comble(trou);
            }
        }

        // ---------- Combler ----------

        void Comble(List<int> trou)
        {
            trou.Sort(); int nb = trou.Count; var rang = new Dictionary<int, int>(nb * 2); for (int i = 0; i < nb; i++) rang[trou[i]] = i;
            // Sommets du trou, puis ceux de son bord ; facettes qui les joignent.
            var pos = new List<Vector3>(); var y = new List<float>(); var fac = new List<(int a, int b, int c)>(); var vues = new HashSet<int>(); Span<(int, int, int, byte, int)> t = stackalloc (int, int, int, byte, int)[16];
            void Sommet(int o) { var c = Cas(o, out int q); pos.Add(c.T.P[q]); y.Add(c.T.Y[q]); }
            foreach (int o in trou) Sommet(o); int Rang(int o) { if (!rang.TryGetValue(o, out int r)) { rang[o] = r = pos.Count; Sommet(o); } return r; }
            foreach (int o in trou) { int n = Autour(o, t); for (int k = 0; k < n; k++) { var x = t[k]; if (vues.Add(x.Item5)) fac.Add((Rang(x.Item1), Rang(x.Item2), Rang(x.Item3))); } }
            var pres = new List<int>[pos.Count]; for (int i = 0; i < pres.Length; i++) pres[i] = new(); for (int k = 0; k < fac.Count; k++) { var (a, b, c) = fac[k]; pres[a].Add(k); pres[b].Add(k); pres[c].Add(k); }
            var u = pos.Select(p => p.Normalized()).ToArray(); var alt = pos.Select(p => p.Length() - _p.Rayon).ToArray(); var fixe = u.Take(nb).Select(d => _p.Lieux.Any(l => l.Merveille == null && l.Fond == null && l.Dir.DistanceTo(d) * _p.Rayon < l.Emprise + 1.5f)).ToArray();
            var j = new byte[fac.Count]; void Rejuge(int k) { var (a, b, c) = fac[k]; j[k] = _p.Juge(u[a], u[b], u[c], y[a], y[b], y[c]); } for (int k = 0; k < j.Length; k++) Rejuge(k);
            int BasDe(int k) => (j[k] & 3) switch { 0 => fac[k].a, 1 => fac[k].b, _ => fac[k].c };
            void Vers(int v, Action<int> va) { foreach (int k in pres[v]) if ((j[k] & 4) != 0) { va(fac[k].a); va(fac[k].b); va(fac[k].c); } else va(BasDe(k)); }

            // Qui sort désormais ? À rebours depuis le bord.
            bool[] Sorts()
            {
                var sort = new bool[pos.Count]; var file = new List<int>(); for (int i = nb; i < sort.Length; i++) { sort[i] = true; file.Add(i); }
                for (int i = 0; i < file.Count; i++) foreach (int k in pres[file[i]]) if ((j[k] & 4) != 0 || BasDe(k) == file[i]) { var (a, b, c) = fac[k]; if (!sort[a]) { sort[a] = true; file.Add(a); } if (!sort[b]) { sort[b] = true; file.Add(b); } if (!sort[c]) { sort[c] = true; file.Add(c); } }
                return sort;
            }
            // De proche en proche : chaque fond déborde sur ce qui l'entoure, jusqu'au dehors.
            bool Proches()
            {
                var abandon = new HashSet<int>();
                for (int tour = 0; tour < 40; tour++)
                {
                    var fonds = Fonds(nb, Sorts(), Vers); if (fonds.Count == 0) return true; fonds.RemoveAll(z => abandon.Contains(z[0])); if (fonds.Count == 0) return false;
                    foreach (var z in fonds) if (!Pose(z)) abandon.Add(z[0]);
                }
                return false;
            }
            var y0 = y.ToArray(); var alt0 = (float[])alt.Clone();
            void Remet() { for (int i = 0; i < nb; i++) { y[i] = y0[i]; alt[i] = alt0[i]; } for (int k = 0; k < j.Length; k++) Rejuge(k); }
            if (!Proches()) { Remet(); if (Eperon()) Proches(); else Remet(); }
            for (int i = 0; i < nb; i++) if (alt[i] > alt0[i] + 0.001f) Neuf[trou[i]] = alt[i];

            // Un cirque entier, aux parois trop raides partout : un éperon d'éboulis descend du col le plus bas vers le fond, crête large de huit mètres.
            bool Eperon()
            {
                var cols = new List<int>(); for (int i = nb; i < pos.Count; i++) cols.Add(i); var fond = Enumerable.Range(0, nb).OrderBy(i => y0[i]).ThenBy(i => i).Take(1 + nb / 8).ToList(); var centre = Vector3.Zero; foreach (int i in fond) centre += u[i]; centre = centre.Normalized();
                int mieux = -1, reste = nb; var essais = new List<int>(); foreach (int c in cols.OrderBy(i => y[i]).ThenBy(i => u[i].X)) if (essais.All(e => u[e].DistanceTo(u[c]) * _p.Rayon > 8f)) { essais.Add(c); if (essais.Count == 16) break; }
                void Dresse(int s)
                {
                    var vers = (centre - u[s]) * _p.Rayon; vers -= u[s] * vers.Dot(u[s]); vers = vers.Normalized();
                    for (int i = 0; i < nb; i++) { if (fixe[i]) continue; var e = (u[i] - u[s]) * _p.Rayon; float l = e.Dot(vers), t = (e - vers * l).Length(), h = y[s] + 0.05f - Talus * Mathf.Max(0f, Mathf.Abs(l) - 2f) - 1.5f * Mathf.Max(0f, t - 4f); if (h > alt[i]) { alt[i] = h; y[i] = Mathf.Max(h, -0.5f); } }
                    for (int k = 0; k < j.Length; k++) Rejuge(k);
                }
                foreach (int s in essais) { Dresse(s); int n = Sorts().Count(x => !x); Remet(); if (n < reste) { reste = n; mieux = s; } if (n < nb / 20) break; }
                if (mieux < 0) return false; Dresse(mieux); return true;
            }

            // Un fond, son bord : le cône part du sommet le plus bas d'où l'on est ailleurs. S'il ne suffit pas, il s'élargit au départ, puis on essaie le sommet suivant.
            bool Pose(List<int> z)
            {
                var dans = new HashSet<int>(z); var bord = new HashSet<int>(); foreach (int v in z) foreach (int k in pres[v]) foreach (int w in new[] { fac[k].a, fac[k].b, fac[k].c }) if (!dans.Contains(w)) bord.Add(w);
                var essais = bord.OrderBy(w => y[w]).ThenBy(w => w < nb ? trou[w] : int.MaxValue).ThenBy(w => u[w].X).Take(24).ToList(); var toutes = z.SelectMany(v => pres[v]).Distinct().ToList(); var avant = z.Select(v => (v, y: y[v], a: alt[v])).ToList();
                for (int e = 0; e < essais.Count * 3; e++)
                {
                    int s = essais[e / 3]; float large = (e % 3) switch { 0 => 0f, 1 => 3.4f, _ => 7f };
                    foreach (int v in z) { if (fixe[v]) continue; float l = u[v].DistanceTo(u[s]) * _p.Rayon, h = y[s] - Talus * Mathf.Max(0, l - large) + (large > 0 ? 0.04f + 0.004f * l : 0f); if (h > alt[v]) { alt[v] = h; y[v] = Mathf.Max(h, -0.5f); } }
                    foreach (int k in toutes) Rejuge(k);
                    // Tout le fond mène-t-il au sommet choisi, ou ailleurs ?
                    var mene = new HashSet<int>(bord); var file = new List<int>(bord); for (int i = 0; i < file.Count; i++) foreach (int k in pres[file[i]]) if ((j[k] & 4) != 0 || BasDe(k) == file[i]) foreach (int v in new[] { fac[k].a, fac[k].b, fac[k].c }) if (dans.Contains(v) && mene.Add(v)) file.Add(v);
                    if (z.All(mene.Contains)) return true;
                    foreach (var (v, h, a) in avant) { y[v] = h; alt[v] = a; } foreach (int k in toutes) Rejuge(k);
                }
                return false;
            }
        }

        /// <summary>Les fonds : ensembles de sommets qui mènent tous les uns aux autres, et nulle part ailleurs. Du plus petit numéro au plus grand.</summary>
        static List<List<int>> Fonds(int nb, bool[] sort, Action<int, Action<int>> vers)
        {
            var num = new int[nb]; var bas = new int[nb]; var pile = new Stack<int>(); var sur = new bool[nb]; var groupe = new int[nb]; int compte = 0, groupes = 0; var vois = new List<int>[nb]; var r = new List<List<int>>();
            for (int s = 0; s < nb; s++)
            {
                if (sort[s] || num[s] != 0) continue; var appel = new Stack<(int v, int i)>(); appel.Push((s, 0));
                while (appel.Count > 0)
                {
                    var (v, i) = appel.Pop();
                    if (i == 0) { num[v] = bas[v] = ++compte; pile.Push(v); sur[v] = true; var l = new List<int>(); vers(v, w => { if (w != v && !l.Contains(w)) l.Add(w); }); vois[v] = l; } else bas[v] = Math.Min(bas[v], bas[vois[v][i - 1]]);
                    bool descend = false; for (; i < vois[v].Count; i++) { int w = vois[v][i]; if (num[w] == 0) { appel.Push((v, i + 1)); appel.Push((w, 0)); descend = true; break; } if (sur[w]) bas[v] = Math.Min(bas[v], num[w]); }
                    if (descend || bas[v] != num[v]) continue;
                    var g = new List<int>(); groupes++; int x; do { x = pile.Pop(); sur[x] = false; groupe[x] = groupes; g.Add(x); } while (x != v);
                    if (g.All(q => vois[q].All(w => groupe[w] == groupes))) { g.Sort(); r.Add(g); }
                }
            }
            return r.OrderBy(g => g[0]).ToList();
        }
    }

    /// <summary>Pour la mesure : terrain nu de la parcelle seule, puis le reste, voisines comprises.</summary>
    public (int neufs, double terrain, double fouille) MesureEboulis(int f, int a, int b)
    {
        ulong t0 = Sauvages.Depart(); TerrainDe(f, a, b); ulong t1 = Sauvages.Depart(); var q = new Fouille(this); q.Lance(f, a, b); return (q.Neuf.Count, (t1 - t0) / 1000.0, (Sauvages.Depart() - t1) / 1000.0);
    }

    /// <summary>Sommets d'une parcelle, éboulis compris.</summary>
    Vector3[] AvecEboulis(int f, int a, int b)
    {
        var brut = TerrainDe(f, a, b).P; var q = new Fouille(this); q.Lance(f, a, b); if (q.Neuf.Count == 0) return brut;
        Vector3[] p = null; int m = N + 1; Span<int> js = stackalloc int[6];
        foreach (var (o, h) in q.Neuf)
        {
            int n = Jumeaux(o, js); for (int k = 0; k < n; k++)
            {
                int j = js[k] % m - b * C, i = js[k] / m % m - a * C; if (js[k] / m / m != f || i < 0 || j < 0 || i > C || j > C) continue;
                p ??= (Vector3[])brut.Clone(); p[i * (C + 1) + j] = p[i * (C + 1) + j].Normalized() * (Rayon + h);
            }
        }
        return p ?? brut;
    }
}
