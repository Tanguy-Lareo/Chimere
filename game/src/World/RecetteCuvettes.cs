using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// D'où que l'on soit sur la planète, on rejoint le départ à pied ou à la nage. Le contrôle parcourt le sol tel que la bête le touche,
/// facette par facette : sur une facette où l'on tient debout, on va partout autour ; sur une trop raide, on glisse à son point bas.
/// </summary>
public static class RecetteCuvettes
{
    /// <summary>Un endroit d'où l'on ne ressort pas : son point bas, ce qu'il compte de facettes, celles où l'on tient debout, et la région.</summary>
    public record struct Cuvette(Vector3 Dir, float Bas, int Facettes, int Debout, string Ou);

    public static List<Cuvette> Cherche(Planete p, out int total, out int decousus)
    {
        int rompus = 0;
        int n = p.N, m = n + 1, t = 6 * m * m, nt = total = 12 * n * n; var pos = new Vector3[t]; var h = new float[t]; var autre = new bool[t]; int NF = p.NP * p.NP;
        Parallel.For(0, 6 * NF, k =>
        {
            int f = k / NF, a = k / p.NP % p.NP, b = k % p.NP; var q = p.Parcelle(f, a, b); const int c = Planete.C;
            // Deux parcelles voisines doivent trouver le même bord, chacune de son côté.
            for (int i = 0; i <= c; i++) { if (a < p.NP - 1 && q[c * (c + 1) + i] != p.Parcelle(f, a + 1, b)[i] || b < p.NP - 1 && q[i * (c + 1) + c] != p.Parcelle(f, a, b + 1)[i * (c + 1)]) System.Threading.Interlocked.Increment(ref rompus); }
            for (int i = 0; i <= c; i++) for (int j = 0; j <= c; j++)
            {
                if (i == c && a < p.NP - 1 || j == c && b < p.NP - 1) continue; var v = q[i * (c + 1) + j]; float l = v.Length(), alt = l - p.Rayon; var d = v / l;
                // Dans l'eau on nage : la surface compte, pas le fond.
                int o = (f * m + a * c + i) * m + b * c + j; float y = Mathf.Max(p.Merveilles?.Marche(d, alt) ?? alt, -0.5f); h[o] = y; autre[o] = p.AutreRegle(d) != Planete.Regle.Aucune; pos[o] = d * (p.Rayon + y);
            }
        });
        // Les arêtes du cube appartiennent à deux faces, les coins à trois : un seul numéro par sommet.
        var un = new int[t]; for (int o = 0; o < t; o++) un[o] = o; var coutures = new Dictionary<Vector3I, int>(); var jumeaux = new Dictionary<int, List<int>>();
        for (int f = 0; f < 6; f++) for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j += i == 0 || i == n ? 1 : n)
        {
            int o = (f * m + i) * m + j; var k = (Vector3I)(pos[o] * 4).Round(); if (!coutures.TryGetValue(k, out int q)) { coutures[k] = q = o; jumeaux[o] = new(); } un[o] = q; jumeaux[q].Add(o);
        }
        foreach (var l in jumeaux.Values) if (l.Count < 2) rompus++; decousus = rompus;
        // Facettes : deux par maille, coupées comme à l'affichage ; leur point bas, et si l'on y tient.
        var bas = new int[nt]; var tient = new bool[nt];
        (int a, int b, int c) Coins(int x)
        {
            int k = x >> 1, j = k % n, i = k / n % n, f = k / n / n, p00 = (f * m + i) * m + j, p10 = p00 + m, p01 = p00 + 1, p11 = p10 + 1; bool deux = (x & 1) == 1;
            return Bruit.Alea(i + f * 5000, j, 3) < 0.5f ? deux ? (p10, p11, p01) : (p00, p10, p01) : deux ? (p00, p11, p01) : (p00, p10, p11);
        }
        Parallel.For(0, nt, x =>
        {
            var (a, b, c) = Coins(x); bas[x] = h[a] <= h[b] && h[a] <= h[c] ? a : h[b] <= h[c] ? b : c; bas[x] = un[bas[x]];
            var nr = (pos[b] - pos[a]).Cross(pos[c] - pos[a]).Normalized(); float y = Mathf.Abs(nr.Dot(pos[a].Normalized())); tient[x] = y > 1f / Mathf.Sqrt(1f + Planete.Raide * Planete.Raide);
        });
        void Autour(int o, Action<int> fait)
        {
            void Une(int o) { int j = o % m, i = o / m % m, f = o / m / m; for (int a = -1; a <= 0; a++) for (int b = -1; b <= 0; b++) { int x = i + a, y = j + b; if (x < 0 || y < 0 || x >= n || y >= n) continue; for (int k = 0; k < 2; k++) { int z = (((f * n + x) * n + y) << 1) + k; var (c0, c1, c2) = Coins(z); if (c0 == o || c1 == o || c2 == o) fait(z); } } }
            if (jumeaux.TryGetValue(un[o], out var l)) foreach (int q in l) Une(q); else Une(o);
        }
        // À rebours depuis le départ : qui peut venir jusqu'ici ?
        var vu = new bool[nt]; var file = new Queue<int>(); void Prend(int x) { if (!vu[x]) { vu[x] = true; file.Enqueue(x); } }
        p.Maille(p.Depart, out int f0, out float x0, out float y0); Prend(((f0 * n + (int)x0) * n + (int)y0) << 1);
        // Merveilles et bouches des montagnes creuses : leurs chemins à eux sont essayés à part.
        for (int o = 0; o < t; o++) if (autre[o]) Autour(o, Prend);
        while (file.TryDequeue(out int x)) { var (a, b, c) = Coins(x); foreach (int o in new[] { a, b, c }) Autour(o, y => { if (!vu[y] && (tient[y] || bas[y] == un[o])) Prend(y); }); }
        var r = new List<Cuvette>(); var dedans = new List<int>();
        for (int x = 0; x < nt; x++)
        {
            if (vu[x]) continue; dedans.Clear(); vu[x] = true; dedans.Add(x); int fond = bas[x], debout = 0;
            for (int i = 0; i < dedans.Count; i++) { int z = dedans[i]; if (tient[z]) debout++; if (h[bas[z]] < h[fond]) fond = bas[z]; var (a, b, c) = Coins(z); foreach (int o in new[] { a, b, c }) Autour(o, y => { if (!vu[y]) { vu[y] = true; dedans.Add(y); } }); }
            var d = pos[fond].Normalized(); string ou = p.Merveilles?.En(d, out _) is { } me ? $"{me.Genre} « {me.Lieu?.Nom} »" : p.Massifs.Any(q => q.Plan.Dir.DistanceTo(d) * p.Rayon < q.Portee) ? "massif" : Biomes.Nom(p.ZoneAt(d));
            r.Add(new Cuvette(d, h[fond], dedans.Count, debout, ou));
        }
        return r;
    }
}
