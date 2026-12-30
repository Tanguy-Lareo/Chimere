using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

/// <summary>Silhouettes de cellules disponibles.</summary>
public enum Forme { Fuseau, Goutte, Pantoufle, Amibe, Lance, Astre, Larve }

/// <summary>
/// Fabrique de maillages du mode cellule. Un corps est décrit par une distance signée ; une sphère géodésique y est
/// projetée puis détendue (triangles de taille voisine), et chaque grande facette est redécoupée finement : la
/// silhouette est lisse, l'ombrage garde les grandes facettes.
/// </summary>
public static class Mailles
{
    /// <summary>Vide les caches de maillages (à la sortie du mode).</summary>
    public static void Libere() { _corps.Clear(); _boules.Clear(); }

    // ---------- Assemblage bas niveau ----------

    /// <summary>Sommets avec attributs libres (CUSTOM0 et CUSTOM1), triangles non partagés.</summary>
    public class Toile
    {
        public readonly List<Vector3> V = new(), N = new();
        public readonly List<Color> C = new();
        public readonly List<Vector2> U = new();
        public readonly List<float> A = new(), B = new();

        public void Point(Vector3 v, Vector3 n, Color c, Vector2 u, Vector4 a, Vector4 b)
        {
            V.Add(v); N.Add(n); C.Add(c); U.Add(u);
            A.Add(a.X); A.Add(a.Y); A.Add(a.Z); A.Add(a.W); B.Add(b.X); B.Add(b.Y); B.Add(b.Z); B.Add(b.W);
        }

        public ArrayMesh Maillage()
        {
            var m = new ArrayMesh();
            if (V.Count == 0) return m;
            var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = V.ToArray(); arr[(int)Mesh.ArrayType.Normal] = N.ToArray();
            arr[(int)Mesh.ArrayType.Color] = C.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = U.ToArray();
            arr[(int)Mesh.ArrayType.Custom0] = A.ToArray(); arr[(int)Mesh.ArrayType.Custom1] = B.ToArray();
            long f = ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift);
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, (Mesh.ArrayFormat)f);
            return m;
        }
    }

    /// <summary>Sphère géodésique de fréquence n : sommets soudés et triangles.</summary>
    public static (List<Vector3> V, List<int[]> T) Geode(int n)
    {
        float g = (1f + Mathf.Sqrt(5f)) / 2f;
        var s = new[] { new Vector3(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
        var f = new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        var v = new List<Vector3>(); var t = new List<int[]>(); var dico = new Dictionary<(int, int, int), int>();
        int Ajoute(Vector3 p)
        {
            p = p.Normalized(); var k = (Mathf.RoundToInt(p.X * 4096), Mathf.RoundToInt(p.Y * 4096), Mathf.RoundToInt(p.Z * 4096));
            if (dico.TryGetValue(k, out int i)) return i;
            dico[k] = v.Count; v.Add(p); return v.Count - 1;
        }
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = s[f[i]].Normalized(), b = s[f[i + 1]].Normalized(), c = s[f[i + 2]].Normalized();
            int P(int x, int y) => Ajoute((a * (n - x - y) + b * x + c * y) / n);
            for (int x = 0; x < n; x++) for (int y = 0; y < n - x; y++)
            {
                t.Add(new[] { P(x, y), P(x + 1, y), P(x, y + 1) });
                if (x + y < n - 1) t.Add(new[] { P(x + 1, y), P(x + 1, y + 1), P(x, y + 1) });
            }
        }
        return (v, t);
    }

    /// <summary>Boule irrégulière : enveloppe convexe de n points répartis en spirale et un peu brouillés.</summary>
    public static (List<Vector3> V, List<int[]> T) Polyedre(int n, int graine, float brouille = 0.30f)
    {
        var rng = new Random(graine); var v = new List<Vector3>(); float cote = 3.4f / Mathf.Sqrt(n);
        for (int i = 0; i < n; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f;
            v.Add((new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) + new Vector3(R(rng), R(rng), R(rng)) * cote * brouille).Normalized());
        }
        var t = new List<int[]>();
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) for (int k = j + 1; k < n; k++)
        {
            var nr = (v[j] - v[i]).Cross(v[k] - v[i]); if (nr.LengthSquared() < 1e-10f) continue;
            nr = nr.Normalized(); float d = nr.Dot(v[i]); if (d < 0) { nr = -nr; d = -d; }
            bool ok = true; for (int m = 0; m < n && ok; m++) if (m != i && m != j && m != k && nr.Dot(v[m]) > d + 1e-6f) ok = false;
            if (ok) t.Add(new[] { i, j, k });
        }
        return (v, t);
    }

    // ---------- Formes ----------

    /// <summary>Bouts des pseudopodes de l'amibe au repos.</summary>
    public static readonly Vector3[] BoutsAmibe = { new(-0.95f, 1.45f, 0.10f), new(1.75f, -0.20f, 0.05f), new(-1.45f, -0.95f, 0.05f), new(0.35f, -0.95f, 0.15f) };
    static readonly float[] RayonsAmibe = { 0.40f, 0.31f, 0.48f, 0.55f };

    static readonly System.Collections.Concurrent.ConcurrentDictionary<Forme, Vector2[]> _profils = new();

    /// <summary>Profil de révolution (x, rayon) du nez à la queue.</summary>
    static Vector2[] Profil(Forme f)
    {
        if (_profils.TryGetValue(f, out var p)) return p;
        const int n = 40; p = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = 0.5f - 0.5f * Mathf.Cos(Mathf.Pi * i / n);   // 0 queue, 1 nez
            p[i] = f switch
            {
                Forme.Fuseau => new(Mathf.Lerp(-1.76f, 1.44f, t), 2.24f * Mathf.Pow(t, 0.90f) * Mathf.Pow(1 - t, 0.60f)),
                Forme.Goutte => new(Mathf.Lerp(-1.75f, 1.55f, t), 2.35f * Mathf.Pow(t, 0.92f) * Mathf.Pow(1 - t, 0.78f)),
                Forme.Pantoufle => new(Mathf.Lerp(-1.95f, 1.95f, t), 1.50f * Mathf.Pow(t, 0.50f) * Mathf.Pow(1 - t, 0.62f)),
                Forme.Lance => new(Mathf.Lerp(-2.1f, 1.9f, t), 1.36f * Mathf.Pow(t, 0.80f) * Mathf.Pow(1 - t, 0.42f) * (1f - 0.42f * Mathf.Exp(-Mathf.Pow((t - 0.72f) / 0.10f, 2)))),
                Forme.Larve => new(Mathf.Lerp(-1.5f, 1.2f, t), 1.35f * Mathf.Pow(t, 0.6f) * Mathf.Pow(1 - t, 0.5f) * (0.86f + 0.14f * Mathf.Sin(t * 26f))),
                _ => new(Mathf.Lerp(-1.1f, 1.1f, t), 2.2f * Mathf.Sqrt(t * (1 - t))),
            };
        }
        return _profils[f] = p;
    }

    static float Capsule(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        var ab = b - a; float t = Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0, 1);
        return (p - a - ab * t).Length() - Mathf.Lerp(ra, rb, t);
    }

    /// <summary>Distance signée approchée au corps au repos.</summary>
    public static float Distance(Forme f, Vector3 p)
    {
        if (f == Forme.Amibe)
        {
            float d = p.Length() - 0.74f;
            for (int k = 0; k < BoutsAmibe.Length; k++)
            {
                float e = Capsule(p, BoutsAmibe[k] * 0.18f, BoutsAmibe[k] * (1f - RayonsAmibe[k] / BoutsAmibe[k].Length()), 0.50f, RayonsAmibe[k]);
                const float w = 0.34f; float h = Mathf.Clamp(0.5f + 0.5f * (d - e) / w, 0, 1);
                d = Mathf.Lerp(d, e, h) - w * h * (1 - h);
            }
            return d;
        }
        if (f == Forme.Astre) return p.Length() - 1f;
        var q = new Vector2(p.X, new Vector2(p.Y, p.Z).Length()); var pr = Profil(f);
        float m = float.MaxValue; bool dedans = false;
        for (int i = 0; i < pr.Length - 1; i++)
        {
            var a = pr[i]; var ab = pr[i + 1] - a; float t = Mathf.Clamp((q - a).Dot(ab) / Mathf.Max(ab.LengthSquared(), 1e-9f), 0, 1);
            m = Mathf.Min(m, (q - a - ab * t).LengthSquared());
            if (q.X >= a.X && q.X < pr[i + 1].X) dedans = q.Y < Mathf.Lerp(a.Y, pr[i + 1].Y, (q.X - a.X) / Mathf.Max(ab.X, 1e-6f));
        }
        return dedans ? -Mathf.Sqrt(m) : Mathf.Sqrt(m);
    }

    /// <summary>Révolution : point du profil le plus proche et normale sortante, calculés dans le demi-plan (rapide et exact).</summary>
    static (Vector3 Sur, Vector3 N) Plus(Forme f, Vector3 p)
    {
        var rad = new Vector2(p.Y, p.Z); float r = rad.Length(); var dir = r > 1e-6f ? rad / r : Vector2.Right; var q = new Vector2(p.X, r); var pr = Profil(f); float m = float.MaxValue; var pres = pr[0]; int k = 0;
        for (int i = 0; i < pr.Length - 1; i++)
        {
            var a = pr[i]; var ab = pr[i + 1] - a; float t = Mathf.Clamp((q - a).Dot(ab) / Mathf.Max(ab.LengthSquared(), 1e-9f), 0, 1), d = (q - a - ab * t).LengthSquared(); if (d < m) { m = d; pres = a + ab * t; k = i; }
        }
        // Normale du profil, lissée entre segments voisins.
        Vector2 N(int i) { i = Mathf.Clamp(i, 0, pr.Length - 2); var ab = (pr[i + 1] - pr[i]).Normalized(); return new Vector2(-ab.Y, ab.X); }
        float u = Mathf.Clamp((pres - pr[k]).Length() / Mathf.Max((pr[k + 1] - pr[k]).Length(), 1e-6f), 0, 1); var n = u < 0.5f ? (N(k - 1) * (0.5f - u) + N(k) * (0.5f + u)) : (N(k) * (1.5f - u) + N(k + 1) * (u - 0.5f)); n = n.Normalized();
        return (new Vector3(pres.X, dir.X * pres.Y, dir.Y * pres.Y), new Vector3(n.X, dir.X * n.Y, dir.Y * n.Y).Normalized());
    }

    static Vector3 Gradient(Forme f, Vector3 p)
    {
        if (f == Forme.Astre) return p.Normalized(); if (f != Forme.Amibe) return Plus(f, p).N;
        const float e = 0.012f;
        var g = new Vector3(Distance(f, p + new Vector3(e, 0, 0)) - Distance(f, p - new Vector3(e, 0, 0)),
            Distance(f, p + new Vector3(0, e, 0)) - Distance(f, p - new Vector3(0, e, 0)), Distance(f, p + new Vector3(0, 0, e)) - Distance(f, p - new Vector3(0, 0, e)));
        return g.LengthSquared() < 1e-10f ? p.Normalized() : g.Normalized();
    }

    static Vector3 Projete(Forme f, Vector3 p, int pas = 3)
    {
        if (f == Forme.Astre) return p.Normalized(); if (f != Forme.Amibe) return Plus(f, p).Sur;
        for (int i = 0; i < pas; i++) p -= Gradient(f, p) * Distance(f, p);
        return p;
    }

    /// <summary>Rayon du corps au repos dans le plan de jeu, dans une direction donnée (0 = nez).</summary>
    public static float RayonVers(Forme f, float angle)
    {
        var t = Silhouette(f); float u = Mathf.PosMod(angle / Mathf.Tau, 1f) * t.Length; int i = (int)u % t.Length;
        return Mathf.Lerp(t[i], t[(i + 1) % t.Length], u - Mathf.Floor(u));
    }

    static readonly System.Collections.Concurrent.ConcurrentDictionary<Forme, float[]> _silhouettes = new();
    static float[] Silhouette(Forme f)
    {
        if (_silhouettes.TryGetValue(f, out var t)) return t;
        t = new float[72];
        for (int i = 0; i < t.Length; i++) t[i] = Contour(f, i * Mathf.Tau / t.Length, 0).Length();
        return _silhouettes[f] = t;
    }

    /// <summary>Dernier point du corps sur un rayon issu du centre.</summary>
    static Vector3 Contour(Forme f, float angle, float z)
    {
        var d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), z).Normalized(); float r = 2.6f;
        for (int i = 0; i < 90 && r > 0.05f; i++) { float e = Distance(f, d * r); if (e < 0.004f) break; r -= Mathf.Max(e * 0.7f, 0.004f); }
        return d * r;
    }

    // ---------- Corps ----------

    static readonly Dictionary<(Forme, int), ArrayMesh> _corps = new();

    public static ArrayMesh Corps(Forme f, int frequence) => _corps.TryGetValue((f, frequence), out var deja) ? deja : RangeCorps(f, frequence, TailleCorps(f, frequence));
    public static ArrayMesh RangeCorps(Forme f, int frequence, Toile t) => _corps[(f, frequence)] = t.Maillage();

    /// <summary>Taille un corps ; calcul pur, sans appel au moteur : peut se faire hors du fil du jeu.</summary>
    public static Toile TailleCorps(Forme f, int frequence, int fin = 4)
    {
        var rng = new Random(1234 + (int)f * 7);
        var (v, tris) = f == Forme.Amibe ? Semis(f, frequence, rng) : (null, null); var surface = v;
        if (v == null) (v, tris) = Polyedre(frequence, 50 + (int)f);
        int n = v.Count;
        var vois = new HashSet<int>[n]; for (int i = 0; i < n; i++) vois[i] = new();
        foreach (var t in tris) { vois[t[0]].Add(t[1]); vois[t[1]].Add(t[2]); vois[t[2]].Add(t[0]); vois[t[1]].Add(t[0]); vois[t[2]].Add(t[1]); vois[t[0]].Add(t[2]); }
        // Pré-étirement vers la forme, puis détente.
        var p = new Vector3[n]; var fixe = new bool[n];
        for (int i = 0; i < n; i++)
        {
            var d = v[i];
            p[i] = surface != null ? d : new Vector3(d.X * 1.6f, d.Y, d.Z);
            p[i] = Projete(f, p[i]);
        }
        if (f != Forme.Astre && surface == null)
            foreach (var a in new[] { new Vector3(9, 0, 0), new Vector3(-9, 0, 0) }) { int k = Enumerable.Range(0, n).OrderBy(i => (p[i] - a).LengthSquared()).First(); fixe[k] = true; p[k] = new Vector3(a.X > 0 ? Profil(f)[^1].X : Profil(f)[0].X, 0, 0); }
        if (surface != null) for (int i = 0; i < BoutsAmibe.Length; i++) fixe[i] = true;
        for (int it = 0; it < (surface != null ? 2 : f == Forme.Astre ? 6 : 90); it++)
        {
            var q = (Vector3[])p.Clone();
            for (int i = 0; i < n; i++)
            {
                if (fixe[i]) continue;
                var s = Vector3.Zero; float w = 0;
                foreach (int j in vois[i]) { float l = (p[j] - p[i]).Length() + 0.02f; s += p[j] * l; w += l; }
                q[i] = Projete(f, p[i].Lerp(s / w, surface != null ? 0.3f : 0.6f), 1);
            }
            p = q;
        }
        // Un peu de désordre : les facettes de l'artwork ne sont pas régulières.
        float cote = 0; foreach (var t in tris) cote += (p[t[0]] - p[t[1]]).Length(); cote /= tris.Count;
        for (int i = 0; i < n; i++) if (!fixe[i]) p[i] = Projete(f, p[i] + new Vector3(R(rng), R(rng), R(rng)) * cote * 0.14f);

        // Rattachement aux pseudopodes.
        Vector4 Bras(Vector3 x)
        {
            if (f != Forme.Amibe) return Vector4.Zero;
            int k = 0; float mieux = -1;
            for (int i = 0; i < BoutsAmibe.Length; i++) { float l = BoutsAmibe[i].Length(); float s = x.Dot(BoutsAmibe[i] / l) / l; float lat = (x - BoutsAmibe[i] / l * (s * l)).Length(); s -= lat * 0.35f; if (s > mieux) { mieux = s; k = i; } }
            return new Vector4(k, Mathf.Clamp((mieux - 0.28f) / 0.62f, 0, 1), 0, 0);
        }

        var toile = new Toile();
        foreach (var t in tris)
        {
            Vector3 a = p[t[0]], b = p[t[1]], c = p[t[2]];
            var np = (c - a).Cross(b - a).Normalized(); if (np.Dot(Gradient(f, (a + b + c) / 3f)) < 0) np = -np;
            float alea = (float)rng.NextDouble();
            (Vector3 P, Vector3 N, Color C, Vector4 W) S(int x, int y)
            {
                float u = (float)x / fin, w = (float)y / fin, z = 1f - u - w; var plat = a * z + b * u + c * w;
                var rond = Projete(f, plat, 2); var pt = plat.Lerp(rond, 0.82f);
                return (pt, Gradient(f, rond), new Color(z, u, w, alea), Bras(rond));
            }
            void Tri((Vector3 P, Vector3 N, Color C, Vector4 W) i, (Vector3 P, Vector3 N, Color C, Vector4 W) j, (Vector3 P, Vector3 N, Color C, Vector4 W) k)
            {
                if ((k.P - i.P).Cross(j.P - i.P).Dot(np) < 0) (j, k) = (k, j);
                foreach (var s in new[] { i, j, k }) toile.Point(s.P, np, s.C, new Vector2(s.P.X, s.P.Y), new Vector4(s.N.X, s.N.Y, s.N.Z, 0), s.W);
            }
            for (int x = 0; x < fin; x++) for (int y = 0; y < fin - x; y++)
            {
                Tri(S(x, y), S(x + 1, y), S(x, y + 1));
                if (x + y < fin - 1) Tri(S(x + 1, y), S(x + 1, y + 1), S(x, y + 1));
            }
        }
        return toile;
    }

    /// <summary>Points espacés semés sur une forme étoilée, reliés selon leur direction puis améliorés par bascule d'arêtes.</summary>
    static (List<Vector3>, List<int[]>) Semis(Forme f, int cible, Random rng)
    {
        var v = BoutsAmibe.Select(b => Projete(f, b, 4)).ToList(); float ecart = Mathf.Sqrt(15f / cible);
        for (int i = 0; i < 9000 && v.Count < cible; i++)
        {
            var o = i % 3 == 0 ? new Vector3(R(rng), R(rng), R(rng)) : BoutsAmibe[i % BoutsAmibe.Length] * (0.35f + 0.6f * (float)rng.NextDouble()) + new Vector3(R(rng), R(rng), R(rng)) * 0.6f;
            var p = Projete(f, o, 8); if (Mathf.Abs(Distance(f, p)) > 0.01f) continue;
            bool loin = true; foreach (var q in v) if ((q - p).LengthSquared() < ecart * ecart) { loin = false; break; }
            if (loin) v.Add(p);
        }
        int n = v.Count; var d = v.Select(p => p.Normalized()).ToArray(); var t = new List<int[]>();
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) for (int k = j + 1; k < n; k++)
        {
            var nr = (d[j] - d[i]).Cross(d[k] - d[i]); if (nr.LengthSquared() < 1e-12f) continue;
            nr = nr.Normalized(); float c = nr.Dot(d[i]); if (c < 0) { nr = -nr; c = -c; }
            bool ok = true; for (int m = 0; m < n && ok; m++) if (m != i && m != j && m != k && nr.Dot(d[m]) > c + 1e-6f) ok = false;
            if (ok) t.Add(nr.Dot((d[j] - d[i]).Cross(d[k] - d[i])) > 0 ? new[] { i, j, k } : new[] { i, k, j });
        }
        for (int passe = 0; passe < 24; passe++)
        {
            var aretes = new Dictionary<(int, int), int>(); int bascules = 0;
            for (int i = 0; i < t.Count; i++) for (int k = 0; k < 3; k++) aretes[(t[i][k], t[i][(k + 1) % 3])] = i;
            var touche = new HashSet<int>();
            foreach (var ((a, b), i) in aretes)
            {
                if (a > b || !aretes.TryGetValue((b, a), out int j) || touche.Contains(i) || touche.Contains(j)) continue;
                int c = t[i].First(x => x != a && x != b), e = t[j].First(x => x != a && x != b);
                if (c == e || aretes.ContainsKey((c, e)) || aretes.ContainsKey((e, c)) || (v[c] - v[e]).Length() > (v[a] - v[b]).Length() * 0.97f) continue;
                Vector3 N(int x, int y, int z) => (v[y] - v[x]).Cross(v[z] - v[x]); var g = Gradient(f, (v[a] + v[b]) * 0.5f);
                if (N(a, e, c).Dot(g) <= 0 || N(e, b, c).Dot(g) <= 0) continue;
                t[i] = new[] { a, e, c }; t[j] = new[] { e, b, c }; touche.Add(i); touche.Add(j); bascules++;
            }
            if (bascules == 0) break;
        }
        return (v, t);
    }

    static float R(Random r) => (float)r.NextDouble() * 2 - 1;

    // ---------- Boules à facettes ----------

    static readonly Dictionary<(int, int), ArrayMesh> _boules = new();

    /// <summary>Boule facettée irrégulière de rayon 1, en quelques variantes : noyaux, vacuoles, algues, perles.</summary>
    public static ArrayMesh Boule(int frequence, int variante = 0) => _boules.TryGetValue((frequence, variante), out var m) ? m : RangeBoule(frequence, variante, TailleBoule(frequence, variante));
    public static ArrayMesh RangeBoule(int frequence, int variante, Toile t) => _boules[(frequence, variante)] = t.Maillage();

    /// <summary>Taille une boule ; calcul pur, sans appel au moteur.</summary>
    public static Toile TailleBoule(int frequence, int variante)
    {
        var rng = new Random(77 + variante * 131 + frequence);
        var (v, tris) = Polyedre(frequence switch { 1 => 13, 2 => 28, _ => 48 }, 11 + variante * 17 + frequence);
        var toile = new Toile();
        foreach (var t in tris)
        {
            Vector3 a = v[t[0]], b = v[t[1]], c = v[t[2]]; var n = (c - a).Cross(b - a).Normalized();
            if (n.Dot(a + b + c) < 0) { (b, c) = (c, b); n = -n; }
            float h = (float)rng.NextDouble();
            toile.Point(a, n, new Color(1, 0, 0, h), default, default, default); toile.Point(b, n, new Color(0, 1, 0, h), default, default, default); toile.Point(c, n, new Color(0, 0, 1, h), default, default, default);
        }
        return toile;
    }

    // ---------- Appendices ----------

    public enum Genre { Cil = 0, Flagelle = 1, Rigide = 2, Crochet = 3, Trompe = 4 }

    /// <summary>Racine sur le contour et direction de sortie, dans le plan de jeu.</summary>
    static (Vector3 P, float A) Racine(Forme f, float angle, float z = 0)
    {
        var p = Contour(f, angle, z); var g = Gradient(f, p); float w = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle)), 12);   // aux pôles, on sort dans l'axe
        g = new Vector3(g.X * (1 - w) + Mathf.Cos(angle) * w, g.Y * (1 - w) + Mathf.Sin(angle) * w, 0);
        return (p, Mathf.Atan2(g.Y, g.X));
    }

    /// <summary>Corne courbe de section décroissante, enracinée ; courbure en radians du pied à la pointe.</summary>
    public static void Corne(Toile t, Forme f, float angle, float z, float lg, float rayon, float courbure, Genre genre, float phase, Color c, Color bout, int cotes = 5, int anneaux = 5, float enfonce = 0.06f, float ecart = 0f, float signe = 0f, float puissance = 1f)
    {
        var (rac, a0) = Racine(f, angle, z); a0 += ecart;
        rac -= new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * enfonce;
        var pts = new Vector3[anneaux + 1]; var dirs = new Vector3[anneaux + 1]; var p = rac; float ang = a0;
        for (int i = 0; i <= anneaux; i++)
        {
            float s = (float)i / anneaux; ang = a0 + courbure * s; var d = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), z * 0.6f).Normalized();
            pts[i] = p; dirs[i] = d; p += d * (lg / anneaux);
        }
        var A = new Vector4(rac.X, rac.Y, rac.Z, lg); var B = new Vector4(a0, phase, signe, (float)genre);
        Tubulure(t, pts, dirs, s => rayon * Mathf.Pow(1f - s, puissance), cotes, A, B, c, bout);
    }

    static void Tubulure(Toile t, Vector3[] pts, Vector3[] dirs, Func<float, float> rayon, int cotes, Vector4 A, Vector4 B, Color c, Color bout)
    {
        int m = pts.Length - 1; Vector3 S(int i, int k)
        {
            var cote = Vector3.Back.Cross(dirs[i]).Normalized(); var haut = dirs[i].Cross(cote).Normalized();
            float a = (k + 0.25f) * Mathf.Tau / cotes; return pts[i] + (cote * Mathf.Cos(a) + haut * Mathf.Sin(a)) * rayon((float)i / m);
        }
        for (int i = 0; i < m; i++) for (int k = 0; k < cotes; k++)
        {
            float s0 = (float)i / m, s1 = (float)(i + 1) / m; Vector3 a = S(i, k), b = S(i, k + 1), d = S(i + 1, k), e = S(i + 1, k + 1);
            var axe = (pts[i] + pts[i + 1]) * 0.5f; Color c0 = c.Lerp(bout, s0), c1 = c.Lerp(bout, s1);
            Tri(t, a, b, d, axe, s0, s0, s1, c0, c0, c1, A, B); Tri(t, b, e, d, axe, s0, s1, s1, c0, c1, c1, A, B);
        }
    }

    static void Tri(Toile t, Vector3 a, Vector3 b, Vector3 c, Vector3 dedans, float sa, float sb, float sc, Color ca, Color cb, Color cc, Vector4 A, Vector4 B)
    {
        var n = (c - a).Cross(b - a); if (n.LengthSquared() < 1e-14f) return;
        if (n.Dot((a + b + c) / 3f - dedans) < 0) { (b, c) = (c, b); (sb, sc) = (sc, sb); (cb, cc) = (cc, cb); n = -n; }
        n = n.Normalized();
        t.Point(a, n, ca, new Vector2(sa, 0), A, B); t.Point(b, n, cb, new Vector2(sb, 0), A, B); t.Point(c, n, cc, new Vector2(sc, 0), A, B);
    }

    /// <summary>Flagelle annelé : manchons légèrement évasés emboîtés, construit droit selon +x (le shader le courbe).</summary>
    public static void Flagelle(Toile t, Forme f, float angle, float lg, float rayon, float phase, Color c, Color joint, Genre genre = Genre.Flagelle, int segments = 15)
    {
        var (rac, a0) = Racine(f, angle); rac -= new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * rayon * 1.1f;
        var A = new Vector4(rac.X, rac.Y, rac.Z, lg); var B = new Vector4(a0, phase, 0, (float)genre); const int cotes = 6;
        float Ep(float s) => rayon * (genre == Genre.Trompe ? 0.75f + 0.5f * s : Mathf.Pow(1f - s, 0.80f) * 0.94f + 0.02f);
        // Longueurs décroissantes : anneaux serrés vers la pointe.
        float X(int i) { float u = (float)i / segments; return lg * (genre == Genre.Trompe ? u : 1f - Mathf.Pow(1f - u, 1.25f)); }
        for (int i = 0; i < segments; i++)
        {
            float x0 = X(i), x1 = X(i + 1), xm = (x0 + x1) * 0.5f, r0 = Ep(x0 / lg) * 0.90f, r1 = Ep(x1 / lg) * 1.10f, rm = (r0 + r1) * 0.5f;
            if (i == segments - 1 && genre == Genre.Flagelle) r1 = 0.002f;
            void Bande(float xa, float ra, float xb, float rb, Color ca, Color cb)
            {
                for (int k = 0; k < cotes; k++)
                {
                    Vector3 P(float x, float r, int q) { float a = (q + 0.5f) * Mathf.Tau / cotes; return new Vector3(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
                    Vector3 a = P(xa, ra, k), b = P(xa, ra, k + 1), d = P(xb, rb, k), e = P(xb, rb, k + 1); var axe = new Vector3((xa + xb) * 0.5f, 0, 0);
                    // Vector3 de position : la racine est ajoutée par le shader, d'où un sommet exprimé depuis l'attache.
                    float sa = xa / lg, sb = xb / lg;
                    Tri(t, a, b, d, axe, sa, sa, sb, ca, ca, cb, A, B); Tri(t, b, e, d, axe, sa, sb, sb, ca, cb, cb, A, B);
                }
            }
            float f2 = 1f - 0.10f * (i % 2); var cc = new Color(c.R * f2, c.G * f2, c.B * f2);
            Bande(x0, r0, xm, rm, cc, cc); Bande(xm, rm, x1, r1, cc, joint);
            if (i < segments - 1) Bande(x1, r1, x1 + 0.001f, Ep(x1 / lg) * 0.90f, joint, joint);   // épaulement de l'anneau
        }
    }

    // ---------- Décor ----------

    /// <summary>Rocher à grandes facettes : boule basse fréquence, étirée et cabossée.</summary>
    public static void Rocher(Toile t, Vector3 centre, Vector3 taille, int graine, Color c, int frequence = 2)
    {
        var rng = new Random(graine); var (v, tris) = Geode(frequence); float a = (float)rng.NextDouble() * Mathf.Tau;
        for (int i = 0; i < v.Count; i++)
        {
            var d = v[i]; float b = 1f + 0.42f * World.Bruit.Perlin(d * 1.45f + new Vector3(graine % 97, 3, 7), graine) + R(rng) * 0.11f;
            var q = d.Rotated(Vector3.Up, a) * b; if (q.Y > 0.72f) q.Y = Mathf.Lerp(q.Y, 0.72f, 0.45f);
            v[i] = centre + q * taille;
        }
        foreach (var f in tris) Plaque(t, v[f[0]], v[f[1]], v[f[2]], centre, c * (0.92f + 0.16f * (float)rng.NextDouble()));
    }

    static void Plaque(Toile t, Vector3 a, Vector3 b, Vector3 c, Vector3 dedans, Color col, float sa = 0, float sb = 0, float sc = 0, float ph = 0)
    {
        var n = (c - a).Cross(b - a); if (n.LengthSquared() < 1e-12f) return;
        if (n.Dot((a + b + c) / 3f - dedans) < 0) { (b, c) = (c, b); (sb, sc) = (sc, sb); n = -n; }
        n = n.Normalized();
        t.Point(a, n, col, new Vector2(ph, sa), default, default); t.Point(b, n, col, new Vector2(ph, sb), default, default); t.Point(c, n, col, new Vector2(ph, sc), default, default);
    }

    /// <summary>Algue dressée : tige coudée et feuilles en losange plié, souples vers le haut.</summary>
    public static void Algue(Toile t, Vector3 pied, float haut, int graine, Color c, Color clair, int feuilles = 7, float largeur = 1f)
    {
        var rng = new Random(graine); float ph = (float)rng.NextDouble(); int n = feuilles + 2; float pas = haut / n; float penche = R(rng) * 0.10f;
        var p = pied; float a = penche; float ep = haut * 0.022f * largeur;
        for (int i = 0; i < n; i++)
        {
            a += R(rng) * 0.10f; var q = p + new Vector3(Mathf.Sin(a), Mathf.Cos(a), R(rng) * 0.05f) * pas; float s0 = (float)i / n, s1 = (float)(i + 1) / n;
            float r0 = ep * (1.15f - s0 * 0.8f), r1 = ep * (1.15f - s1 * 0.8f); var axe = (p + q) * 0.5f;
            for (int k = 0; k < 4; k++)
            {
                Vector3 S(Vector3 o, float r, int m) { float g = (m + 0.5f) * Mathf.Tau / 4; return o + new Vector3(Mathf.Cos(g) * r, 0, Mathf.Sin(g) * r); }
                Plaque(t, S(p, r0, k), S(p, r0, k + 1), S(q, r1, k), axe, c, s0 * s0, s0 * s0, s1 * s1, ph); Plaque(t, S(p, r0, k + 1), S(q, r1, k + 1), S(q, r1, k), axe, c, s0 * s0, s1 * s1, s1 * s1, ph);
            }
            if (i >= 1)
            {
                float cote = i % 2 == 0 ? 1 : -1, mont = 0.35f + 0.35f * (float)rng.NextDouble(); bool cime = i == n - 1;
                var axeF = cime ? new Vector3(Mathf.Sin(a) * 0.4f, 1, 0).Normalized() : new Vector3(cote, mont, R(rng) * 0.7f).Normalized();
                Feuille(t, q, axeF, haut * (cime ? 0.24f : 0.30f) * (0.8f + 0.4f * (float)rng.NextDouble()) * (1.1f - 0.35f * s1), haut * 0.046f * largeur * (cime ? 1.15f : 1f), c.Lerp(clair, 0.35f + 0.65f * (float)rng.NextDouble()), s1 * s1, ph);
            }
            p = q;
        }
    }

    /// <summary>Ruban large de varech qui monte hors de l'écran : bande pliée en son milieu, qui se vrille, avec quelques lames.</summary>
    public static void Varech(Toile t, Vector3 pied, float haut, int graine, Color c, Color clair, float largeur)
    {
        var rng = new Random(graine); float ph = (float)rng.NextDouble(), pas = largeur * 1.7f; int n = Mathf.Max(5, Mathf.RoundToInt(haut / pas)); pas = haut / n;
        var p = pied; float a = R(rng) * 0.25f, tw = R(rng) * 3; Vector3 g0 = default, d0 = default, m0 = default;
        for (int i = 0; i <= n; i++)
        {
            float s = (float)i / n, w = largeur * (0.80f + 0.35f * (float)rng.NextDouble()) * Mathf.Pow(1f - s, 0.35f) * (i == 0 ? 0.35f : 1f); tw += 0.55f + 0.5f * (float)rng.NextDouble();
            var h = new Vector3(Mathf.Cos(tw) * 0.85f + 0.25f, 0.10f * R(rng), Mathf.Sin(tw)).Normalized() * w; var pli = h.Cross(Vector3.Up).Normalized() * w * 0.35f;
            Vector3 g = p - h + Vector3.Up * pas * 0.18f * R(rng), d = p + h + Vector3.Up * pas * 0.18f * R(rng), m = p + pli;
            if (i > 0)
            {
                float s0 = (float)(i - 1) / n; var teinte = c.Lerp(clair, 0.65f * (float)rng.NextDouble()); var dos = (p + m0) * 0.5f - pli * 6;
                Plaque(t, g0, m0, g, dos, teinte * 0.86f, s0, s0, s, ph); Plaque(t, m0, m, g, dos, teinte * 0.95f, s0, s, s, ph); Plaque(t, m0, d0, m, dos, teinte, s0, s0, s, ph); Plaque(t, d0, d, m, dos, teinte * 1.10f, s0, s, s, ph);
                if (i % 3 == 1) { float cote = rng.Next(2) * 2 - 1; Feuille(t, cote > 0 ? d : g, new Vector3(cote, 0.75f + 0.5f * (float)rng.NextDouble(), R(rng) * 0.4f).Normalized(), largeur * 2.6f, largeur * 0.42f, c.Lerp(clair, 0.3f + 0.7f * (float)rng.NextDouble()), s, ph); }
            }
            (g0, d0, m0) = (g, d, m); a = Mathf.Lerp(a, R(rng) * 0.34f, 0.5f); p += new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * pas;
        }
    }

    static void Feuille(Toile t, Vector3 pied, Vector3 axe, float lg, float la, Color c, float s, float ph)
    {
        var cote = axe.Cross(Vector3.Back).Normalized(); var bout = pied + axe * lg; var mil = pied + axe * lg * 0.42f; var pli = Vector3.Back * la * 0.30f;
        var a = mil + cote * la - pli * 0.3f; var b = mil - cote * la - pli * 0.3f; var m = mil + pli; float s1 = s + 0.12f; var dos = mil - Vector3.Back * lg;
        Plaque(t, pied, a, m, dos, c, s, s1, s1, ph); Plaque(t, a, bout, m, dos, c * 1.12f, s1, s1, s1, ph);
        Plaque(t, pied, m, b, dos, c * 0.80f, s, s1, s1, ph); Plaque(t, m, bout, b, dos, c * 0.90f, s1, s1, s1, ph);
    }

    /// <summary>Barreau à quatre pans.</summary>
    public static void Barre(Toile t, Vector3 a, Vector3 b, float r, Color c)
    {
        var d = (b - a).Normalized(); var u = (Mathf.Abs(d.Y) < 0.9f ? d.Cross(Vector3.Up) : d.Cross(Vector3.Right)).Normalized() * r; var v = d.Cross(u); var axe = (a + b) * 0.5f;
        var s = new[] { u, v, -u, -v }; a -= d * r * 0.5f; b += d * r * 0.5f;
        for (int k = 0; k < 4; k++) { var m = s[(k + 1) % 4]; Plaque(t, a + s[k], a + m, b + s[k], axe, c); Plaque(t, a + m, b + m, b + s[k], axe, c); }
    }

    /// <summary>Bande de vase en creux et bosses, large de « lx », qui s'enfonce dans la profondeur.</summary>
    public static void Vase(Toile t, float x0, float lx, float zPres, float zLoin, Func<float, float, float> hauteur, Color c, int graine)
    {
        int nx = 10, nz = 9;
        Vector3 S(int i, int j)
        {
            float u = (float)j / nz; float z = Mathf.Lerp(zPres, zLoin, u * u * 0.6f + u * 0.4f), x = x0 + lx * i / nx;
            if (i > 0 && i < nx) x += (World.Bruit.Alea(i + Mathf.RoundToInt(x0), j, graine) - 0.5f) * lx / nx * 0.6f;
            return new Vector3(x, hauteur(x, z), z);
        }
        for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
        {
            Vector3 a = S(i, j), b = S(i + 1, j), d = S(i, j + 1), e = S(i + 1, j + 1); var des = (a + e) * 0.5f + Vector3.Down * 50;
            float n1 = 0.93f + 0.14f * World.Bruit.Alea(i, j, graine + 3), n2 = 0.93f + 0.14f * World.Bruit.Alea(i, j, graine + 4);
            if ((i + j) % 2 == 0) { Plaque(t, a, b, d, des, c * n1); Plaque(t, b, e, d, des, c * n2); } else { Plaque(t, a, b, e, des, c * n1); Plaque(t, a, e, d, des, c * n2); }
        }
    }
}
