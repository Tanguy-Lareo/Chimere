using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

public enum GenreMystere { CercleDePierres, OssuaireGeant, ArbreMonde, Monolithe, Nid, Meteore, Arche, Statue, Epave, Puits, JardinDeCristal, Orgues, CouveeNoyee, OeilDeLAbime, Atelier, CarcasseHabitee, GouffreQuiRespire, Enlises, ChampDOeufs }

/// <summary>Un lieu à découvrir : trois maillages (un par shader) et ses repères au sol.</summary>
public partial class ModeleMystere
{
    /// <summary>solide.gdshader (collision), feuillage.gdshader, lueur.gdshader.</summary>
    public Facettes Solide = new(), Feuilles = new(), Lueur = new();
    /// <summary>Rayon libre à prévoir au sol (m).</summary>
    public float Emprise;
    public float Hauteur;
    /// <summary>Point dégagé, au sol, que la créature doit approcher pour découvrir le lieu.</summary>
    public Vector3 Coeur;
}

/// <summary>
/// Les lieux à découvrir de la planète, entièrement générés par code, déterministes et sans appel au moteur.
/// Motif commun : la suture. Quelqu'un a cousu des bêtes, des pierres et des mondes, et signé d'un trait turquoise.
/// </summary>
public static partial class Mysteres
{
    // ---------- Hasard et repères ----------

    static float R(this Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static bool Oui(this Random r, float p) => r.NextDouble() < p;
    static T Un<T>(this Random r, params T[] t) => t[r.Next(t.Length)];

    static Vector3 Dir(this Random r)
    {
        float y = r.R(-1, 1), a = r.R(0, Mathf.Tau), h = Mathf.Sqrt(1 - y * y);
        return new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h);
    }

    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static Vector3 Rond(float a, float r, float y = 0) => new(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
    static Color C(float r, float g, float b, float a = 1) => new(r, g, b, a);
    static Color Nu(Color c, float f) => Facettes.Nuance(c, f);
    static Color Fondu(Color a, Color b, float t) => new(Mathf.Lerp(a.R, b.R, t), Mathf.Lerp(a.G, b.G, t), Mathf.Lerp(a.B, b.B, t), Mathf.Lerp(a.A, b.A, t));
    static Color Alpha(Color c, float a) => new(c.R, c.G, c.B, a);
    static float Lisse(float a, float b, float x) => Bruit.Lisse(a, b, x);

    /// <summary>Base posée au sol dont le +Z regarde dans la direction donnée (azimut a de <see cref="Rond"/>).</summary>
    static Basis Vers(float a) { var z = Rond(a, 1); return new Basis(Vector3.Up.Cross(z), Vector3.Up, z); }

    /// <summary>La couleur de ceux qui ont cousu : la même partout, pour que les lieux se répondent.</summary>
    static readonly Color Fil = C(0.28f, 0.95f, 0.88f, 0f);
    static readonly Color OsPale = C(0.74f, 0.69f, 0.58f), Granit = C(0.40f, 0.39f, 0.385f);

    /// <summary>Ce que le biome dépose sur la matière (mousse, sable, neige), en quelle quantité, et sa terre. Propres au fil d'exécution.</summary>
    [ThreadStatic] static Color Mousse, Terre;
    [ThreadStatic] static float Depot;

    static void Habille(Zone? z) => (Mousse, Depot, Terre) = z switch
    {
        Zone.Prairie => (C(0.36f, 0.39f, 0.18f), 0.85f, C(0.36f, 0.29f, 0.18f)),
        Zone.Marais => (C(0.21f, 0.22f, 0.13f), 1.05f, C(0.17f, 0.155f, 0.13f)),
        Zone.Desert => (C(0.76f, 0.59f, 0.39f), 0.95f, C(0.70f, 0.53f, 0.35f)),
        Zone.Bosquet => (C(0.30f, 0.35f, 0.16f), 1.15f, C(0.30f, 0.25f, 0.16f)),
        Zone.Jungle => (C(0.24f, 0.38f, 0.14f), 1.3f, C(0.25f, 0.22f, 0.13f)),
        Zone.Savane => (C(0.62f, 0.38f, 0.22f), 0.8f, C(0.55f, 0.31f, 0.19f)),
        Zone.Neige => (C(0.88f, 0.91f, 0.95f), 1.9f, C(0.60f, 0.64f, 0.71f)),
        Zone.Lagon => (C(0.78f, 0.71f, 0.54f), 0.6f, C(0.78f, 0.69f, 0.52f)),
        Zone.Champignons => (C(0.31f, 0.42f, 0.38f), 1.0f, C(0.27f, 0.27f, 0.30f)),
        _ => (C(0.44f, 0.42f, 0.31f), 0.6f, C(0.30f, 0.25f, 0.20f)),
    };

    // ---------- Bruit 3D ----------

    static float Coin(int x, int y, int z, int g)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + z * 1440662683 + g * 974634777);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            return (h & 0xffff) / 32767.5f - 1f;
        }
    }

    /// <summary>Bruit de valeur lissé, -1 à 1.</summary>
    static float Bruit3(Vector3 p, int g)
    {
        int x = Mathf.FloorToInt(p.X), y = Mathf.FloorToInt(p.Y), z = Mathf.FloorToInt(p.Z);
        float u = p.X - x, v = p.Y - y, w = p.Z - z;
        u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float L(int j, int k) => Mathf.Lerp(Coin(x, y + j, z + k, g), Coin(x + 1, y + j, z + k, g), u);
        return Mathf.Lerp(Mathf.Lerp(L(0, 0), L(1, 0), v), Mathf.Lerp(L(0, 1), L(1, 1), v), w);
    }

    // ---------- Volumes fusionnés ----------

    /// <summary>
    /// Sculpture par volumes fondus les uns dans les autres (champ de distance), maillée puis décimée :
    /// grandes facettes sur les plats, petites sur les détails.
    /// </summary>
    sealed class Volume
    {
        enum Forme { Capsule, Ellipse, Boite, Plan }
        struct Prim { public Forme F; public Vector3 A, B; public float Ra, Rb, K; public Basis Inv; public bool Creuse; public int Id; public Vector3 Cen; public float Ray; }
        readonly List<Prim> _p = new();
        Vector3 _min = V(1e9f, 1e9f, 1e9f), _max = -V(1e9f, 1e9f, 1e9f);
        /// <summary>Érosion : amplitude (m) et fréquence.</summary>
        public float Relief, Frequence = 0.4f; public int Graine;
        public Func<Vector3, float, float> Retouche;
        /// <summary>Rien ne descend sous ce niveau.</summary>
        public float Fond = -3f;

        void Pose(Prim q)
        {
            (q.Cen, q.Ray) = q.F switch
            {
                Forme.Capsule => ((q.A + q.B) * 0.5f, q.A.DistanceTo(q.B) * 0.5f + Mathf.Max(q.Ra, q.Rb)),
                Forme.Ellipse => (q.A, Mathf.Max(q.B.X, Mathf.Max(q.B.Y, q.B.Z))),
                Forme.Boite => (q.A, q.B.Length()),
                _ => (Vector3.Zero, 1e9f),
            };
            _p.Add(q);
        }

        void Etend(Vector3 c, float r) { _min = _min.Min(c - V(r, r, r)); _max = _max.Max(c + V(r, r, r)); }

        public Volume Capsule(Vector3 a, Vector3 b, float ra, float rb, float k = 0.5f, int id = 0, bool creuse = false)
        {
            Pose(new Prim { F = Forme.Capsule, A = a, B = b, Ra = ra, Rb = rb, K = k, Id = id, Creuse = creuse });
            if (!creuse) { Etend(a, ra); Etend(b, rb); }
            return this;
        }

        public Volume Chemin(float k, int id, params (Vector3 p, float r)[] pts)
        {
            for (int i = 1; i < pts.Length; i++) Capsule(pts[i - 1].p, pts[i].p, pts[i - 1].r, pts[i].r, k, id);
            return this;
        }

        public Volume Ellipse(Vector3 c, Vector3 r, float k = 0.5f, int id = 0, Basis? b = null, bool creuse = false)
        {
            Pose(new Prim { F = Forme.Ellipse, A = c, B = r, K = k, Id = id, Inv = (b ?? Basis.Identity).Transposed(), Creuse = creuse });
            if (!creuse) Etend(c, Mathf.Max(r.X, Mathf.Max(r.Y, r.Z)));
            return this;
        }

        /// <summary>Boîte de demi-côtés d, arêtes adoucies de ra.</summary>
        public Volume Boite(Vector3 c, Vector3 d, float ra, float k = 0.2f, int id = 0, Basis? b = null, bool creuse = false)
        {
            Pose(new Prim { F = Forme.Boite, A = c, B = d, Ra = ra, K = k, Id = id, Inv = (b ?? Basis.Identity).Transposed(), Creuse = creuse });
            if (!creuse) Etend(c, d.Length());
            return this;
        }

        /// <summary>Tranche tout ce qui est du côté de la normale.</summary>
        public Volume Tranche(Vector3 p, Vector3 n, float k = 0.05f)
        {
            Pose(new Prim { F = Forme.Plan, A = p, B = n.Normalized(), K = k, Creuse = true });
            return this;
        }

        static float Dist(in Prim q, Vector3 p)
        {
            switch (q.F)
            {
                case Forme.Capsule:
                {
                    var ba = q.B - q.A; var pa = p - q.A;
                    float h = Mathf.Clamp(pa.Dot(ba) / Mathf.Max(ba.LengthSquared(), 1e-6f), 0, 1);
                    return (pa - ba * h).Length() - Mathf.Lerp(q.Ra, q.Rb, h);
                }
                case Forme.Ellipse:
                {
                    var l = q.Inv * (p - q.A); var u = l / q.B; float k0 = u.Length();
                    if (k0 < 1e-4f) return -Mathf.Min(q.B.X, Mathf.Min(q.B.Y, q.B.Z));
                    return k0 * (k0 - 1) / (u / q.B).Length();
                }
                case Forme.Boite:
                {
                    var l = (q.Inv * (p - q.A)).Abs() - q.B + V(q.Ra, q.Ra, q.Ra);
                    return l.Max(Vector3.Zero).Length() + Mathf.Min(Mathf.Max(l.X, Mathf.Max(l.Y, l.Z)), 0) - q.Ra;
                }
                default: return -(p - q.A).Dot(q.B);
            }
        }

        static float Union(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        public float D(Vector3 p)
        {
            float d = 1e6f;
            foreach (var q in _p)
            {
                float k = Mathf.Max(q.K, 1e-3f), loin = (q.Creuse ? -d : d) + k + q.Ray;
                if (loin < 0 || (p - q.Cen).LengthSquared() > loin * loin) continue;   // trop loin pour compter
                float e = Dist(q, p);
                d = q.Creuse ? -Union(-d, e, k) : Union(d, e, k);
            }
            if (Relief > 0 && Mathf.Abs(d) < Relief * 4)
                d += Relief * (Bruit3(p * Frequence, Graine) * 0.65f + Bruit3(p * Frequence * 2.3f, Graine + 5) * 0.35f);
            if (Retouche != null) d = Retouche(p, d);
            return Mathf.Max(d, Fond - p.Y);
        }

        /// <summary>Repère de la pièce pleine la plus proche (pour teinter chaque morceau).</summary>
        public int Piece(Vector3 p)
        {
            float m = 1e9f; int id = 0;
            foreach (var q in _p) if (!q.Creuse) { float e = Dist(q, p); if (e < m) { m = e; id = q.Id; } }
            return id;
        }

        Vector3 Pente(Vector3 p, float e) => V(D(p + V(e, 0, 0)) - D(p - V(e, 0, 0)), D(p + V(0, e, 0)) - D(p - V(0, e, 0)), D(p + V(0, 0, e)) - D(p - V(0, 0, e))).Normalized();

        /// <summary>Maille la surface (cellules de côté c) puis réduit à environ « cible » triangles.</summary>
        public Maille Taille(float c, int cible)
        {
            var o = _min - V(1, 1, 1) * (c * 2 + Relief); o.Y = Mathf.Max(o.Y, Fond - c * 1.5f);
            var s = _max + V(1, 1, 1) * (c * 2 + Relief) - o;
            int nx = Mathf.CeilToInt(s.X / c) + 1, ny = Mathf.CeilToInt(s.Y / c) + 1, nz = Mathf.CeilToInt(s.Z / c) + 1;
            var d = new float[nx * ny * nz];
            int I(int x, int y, int z) => x + nx * (y + ny * z);
            // Par blocs de 4 : loin de la surface, une seule mesure suffit.
            float franc = 4.8f * c + Relief * 2 + 0.6f;
            for (int bz = 0; bz < nz; bz += 4) for (int by = 0; by < ny; by += 4) for (int bx = 0; bx < nx; bx += 4)
            {
                float centre = D(o + V(bx + 1.5f, by + 1.5f, bz + 1.5f) * c); bool plein = Mathf.Abs(centre) > franc;
                for (int z = bz; z < Mathf.Min(bz + 4, nz); z++) for (int y = by; y < Mathf.Min(by + 4, ny); y++) for (int x = bx; x < Mathf.Min(bx + 4, nx); x++)
                d[I(x, y, z)] = x == 0 || y == 0 || z == 0 || x == nx - 1 || y == ny - 1 || z == nz - 1 ? c : plein ? centre : D(o + V(x, y, z) * c);
            }
            var m = new Maille(); var som = new int[d.Length]; Array.Fill(som, -1);
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
            {
                var acc = Vector3.Zero; int n = 0;
                for (int e = 0; e < 12; e++)
                {
                    int ax = e >> 2, u = e & 1, v = (e >> 1) & 1;
                    int x0 = x + (ax == 0 ? 0 : ax == 1 ? v : u), y0 = y + (ax == 1 ? 0 : ax == 2 ? v : u), z0 = z + (ax == 2 ? 0 : ax == 0 ? v : u);
                    int x1 = x0 + (ax == 0 ? 1 : 0), y1 = y0 + (ax == 1 ? 1 : 0), z1 = z0 + (ax == 2 ? 1 : 0);
                    float a = d[I(x0, y0, z0)], b = d[I(x1, y1, z1)];
                    if (a < 0 == b < 0) continue;
                    float t = a / (a - b);
                    acc += V(x0, y0, z0).Lerp(V(x1, y1, z1), t); n++;
                }
                if (n == 0) continue;
                som[I(x, y, z)] = m.S.Count; m.S.Add(o + acc / n * c);
            }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                bool a = d[I(x, y, z)] < 0;
                void Q(int p, int q, int r, int t, bool dehors)
                {
                    if (p < 0 || q < 0 || r < 0 || t < 0) return;
                    if (!dehors) (q, t) = (t, q);
                    if (m.S[p].DistanceSquaredTo(m.S[r]) < m.S[q].DistanceSquaredTo(m.S[t])) { m.F.Add((p, q, r)); m.F.Add((p, r, t)); }
                    else { m.F.Add((p, q, t)); m.F.Add((q, r, t)); }
                }
                if (a != d[I(x + 1, y, z)] < 0) Q(som[I(x, y - 1, z - 1)], som[I(x, y, z - 1)], som[I(x, y, z)], som[I(x, y - 1, z)], a);
                if (a != d[I(x, y + 1, z)] < 0) Q(som[I(x - 1, y, z - 1)], som[I(x - 1, y, z)], som[I(x, y, z)], som[I(x, y, z - 1)], a);
                if (a != d[I(x, y, z + 1)] < 0) Q(som[I(x - 1, y - 1, z)], som[I(x, y - 1, z)], som[I(x, y, z)], som[I(x - 1, y, z)], a);
            }
            // Recale les sommets sur la surface : retrouve les arêtes que la grille a rabotées.
            for (int i = 0; i < m.S.Count; i++) { var p = m.S[i]; float e = D(p); if (Mathf.Abs(e) < c) m.S[i] = p - Pente(p, c * 0.25f) * Mathf.Clamp(e, -c * 0.5f, c * 0.5f); }
            m.Reduit(cible);
            return m;
        }
    }

    /// <summary>Maillage à sommets partagés, avec réduction par contraction d'arêtes (quadriques d'erreur).</summary>
    sealed class Maille
    {
        public readonly List<Vector3> S = new();
        public readonly List<(int a, int b, int c)> F = new();

        public void Reduit(int cible)
        {
            int n = S.Count, reste = F.Count;
            if (reste <= cible) return;
            var q = new double[n * 10]; var vois = new List<int>[n]; var ver = new int[n]; var mort = new bool[F.Count]; var f = F.ToArray();
            for (int i = 0; i < n; i++) vois[i] = new List<int>(8);
            for (int i = 0; i < f.Length; i++)
            {
                var (a, b, c) = f[i]; vois[a].Add(i); vois[b].Add(i); vois[c].Add(i);
                var nr = (S[b] - S[a]).Cross(S[c] - S[a]); float l = nr.Length(); if (l < 1e-9f) continue;
                nr /= l; double w = l * 0.5, x = nr.X, y = nr.Y, z = nr.Z, d = -nr.Dot(S[a]);
                foreach (int s in new[] { a, b, c })
                {
                    int k = s * 10;
                    q[k] += w * x * x; q[k + 1] += w * x * y; q[k + 2] += w * x * z; q[k + 3] += w * x * d; q[k + 4] += w * y * y;
                    q[k + 5] += w * y * z; q[k + 6] += w * y * d; q[k + 7] += w * z * z; q[k + 8] += w * z * d; q[k + 9] += w * d * d;
                }
            }
            double[] t = new double[10];
            double Err(Vector3 p) { double x = p.X, y = p.Y, z = p.Z; return t[0] * x * x + 2 * t[1] * x * y + 2 * t[2] * x * z + 2 * t[3] * x + t[4] * y * y + 2 * t[5] * y * z + 2 * t[6] * y + t[7] * z * z + 2 * t[8] * z + t[9]; }
            (double, Vector3) Cout(int a, int b)
            {
                for (int i = 0; i < 10; i++) t[i] = q[a * 10 + i] + q[b * 10 + i];
                Vector3 p = (S[a] + S[b]) * 0.5f; double e = Err(p); float l = S[a].DistanceSquaredTo(S[b]);
                double det = t[0] * (t[4] * t[7] - t[5] * t[5]) - t[1] * (t[1] * t[7] - t[5] * t[2]) + t[2] * (t[1] * t[5] - t[4] * t[2]);
                if (Math.Abs(det) > 1e-7)
                {
                    double rx = -t[3], ry = -t[6], rz = -t[8];
                    var u = new Vector3((float)((rx * (t[4] * t[7] - t[5] * t[5]) - t[1] * (ry * t[7] - t[5] * rz) + t[2] * (ry * t[5] - t[4] * rz)) / det),
                        (float)((t[0] * (ry * t[7] - rz * t[5]) - rx * (t[1] * t[7] - t[5] * t[2]) + t[2] * (t[1] * rz - ry * t[2])) / det),
                        (float)((t[0] * (t[4] * rz - t[5] * ry) - t[1] * (t[1] * rz - ry * t[2]) + rx * (t[1] * t[5] - t[4] * t[2])) / det));
                    if (u.DistanceSquaredTo(p) < l) { double eu = Err(u); if (eu < e) { p = u; e = eu; } }
                }
                foreach (var s in new[] { S[a], S[b] }) { double es = Err(s); if (es < e) { p = s; e = es; } }
                return (Math.Max(e, 0) + 0.0012 * l * l, p);
            }
            var file = new PriorityQueue<(int a, int b, int va, int vb, Vector3 p), double>();
            void Pousse(int a, int b) { var (e, p) = Cout(a, b); file.Enqueue((a, b, ver[a], ver[b], p), e); }
            foreach (var (a, b, c) in f) { if (a < b) Pousse(a, b); if (b < c) Pousse(b, c); if (c < a) Pousse(c, a); }
            var mA = new HashSet<int>(); var mB = new HashSet<int>();
            bool Casse(int s, int autre, Vector3 p)
            {
                foreach (int i in vois[s])
                {
                    if (mort[i]) continue;
                    var (a, b, c) = f[i];
                    if (a == autre || b == autre || c == autre) continue;
                    var n0 = (S[b] - S[a]).Cross(S[c] - S[a]);
                    Vector3 A = a == s ? p : S[a], B = b == s ? p : S[b], G = c == s ? p : S[c];
                    var n1 = (B - A).Cross(G - A); float l = n1.Length();
                    if (l < 1e-7f || n1.Dot(n0) < 0.25f * l * n0.Length()) return true;
                    // Pas d'écharde.
                    float m = Mathf.Max((B - A).LengthSquared(), Mathf.Max((G - B).LengthSquared(), (A - G).LengthSquared()));
                    if (l < 0.10f * m && l / m < 0.8f * n0.Length() / Mathf.Max((S[b] - S[a]).LengthSquared(), Mathf.Max((S[c] - S[b]).LengthSquared(), (S[a] - S[c]).LengthSquared()))) return true;
                }
                return false;
            }
            void Voisins(int s, HashSet<int> h) { h.Clear(); foreach (int i in vois[s]) if (!mort[i]) { h.Add(f[i].a); h.Add(f[i].b); h.Add(f[i].c); } h.Remove(s); }
            while (reste > cible && file.TryDequeue(out var e, out _))
            {
                if (ver[e.a] != e.va || ver[e.b] != e.vb) continue;
                Voisins(e.a, mA); Voisins(e.b, mB);
                int com = 0; foreach (int i in mA) if (mB.Contains(i)) com++;
                if (com != 2 || Casse(e.a, e.b, e.p) || Casse(e.b, e.a, e.p)) continue;
                S[e.a] = e.p; ver[e.a]++; ver[e.b]++;
                for (int i = 0; i < 10; i++) q[e.a * 10 + i] += q[e.b * 10 + i];
                foreach (int i in vois[e.b])
                {
                    if (mort[i]) continue;
                    var (a, b, c) = f[i];
                    if (a == e.a || b == e.a || c == e.a) { mort[i] = true; reste--; continue; }
                    f[i] = (a == e.b ? e.a : a, b == e.b ? e.a : b, c == e.b ? e.a : c); vois[e.a].Add(i);
                }
                vois[e.a].RemoveAll(i => mort[i]); vois[e.b].Clear();
                Voisins(e.a, mA);
                // Ordre stable : le résultat ne doit dépendre que de la graine.
                var tri = new List<int>(mA); tri.Sort();
                foreach (int i in tri) Pousse(e.a, i);
            }
            F.Clear();
            for (int i = 0; i < f.Length; i++) if (!mort[i]) F.Add(f[i]);
        }

        /// <summary>Verse dans un atelier de facettes, couleur selon le centre et la normale de chaque face.</summary>
        public void Verse(Facettes sortie, Func<Vector3, Vector3, Color> col, Facettes lueur = null, Func<Vector3, Vector3, Color?> braise = null)
        {
            foreach (var (a, b, c) in F)
            {
                Vector3 A = S[a], B = S[b], G = S[c], n = (B - A).Cross(G - A).Normalized(), m = (A + B + G) / 3f;
                if (braise?.Invoke(m, n) is Color l) lueur.Tri(A + n * 0.02f, G + n * 0.02f, B + n * 0.02f, l);
                sortie.Tri(A, G, B, col(m, n));
            }
        }
    }

    // ---------- Matières ----------

    /// <summary>Pierre usée : dessus clair, pied sombre, coulures, et mousse ou poussière sur ce qui regarde le ciel.</summary>
    static Func<Vector3, Vector3, Color> Pierre(Random rng, Color c, Color dessus, float part, float pied = 2.5f)
    {
        int g = rng.Next(9999);
        return (p, n) =>
        {
            float t = rng.R(0.90f, 1.09f) * (0.80f + 0.26f * Mathf.Max(n.Y, 0) + 0.10f * Bruit3(p * 0.45f, g));
            t *= Mathf.Lerp(0.66f, 1f, Lisse(-0.5f, pied, p.Y));
            float m = Mathf.Min(part * Depot, 0.96f) * Lisse(0.45f, 0.80f, n.Y + 0.35f * Bruit3(p * 0.6f, g + 3));
            var r = Nu(Fondu(c, dessus, m), t); r.A = c.A;
            return r;
        };
    }

    // ---------- Briques ----------

    static readonly (Vector3[] v, int[] t) Boule1 = Icosphere(1), Boule2 = Icosphere(2);

    static (Vector3[], int[]) Icosphere(int niv)
    {
        float p = 1.618034f;
        var v = new List<Vector3> { V(-1, p, 0), V(1, p, 0), V(-1, -p, 0), V(1, -p, 0), V(0, -1, p), V(0, 1, p), V(0, -1, -p), V(0, 1, -p), V(p, 0, -1), V(p, 0, 1), V(-p, 0, -1), V(-p, 0, 1) };
        for (int i = 0; i < 12; i++) v[i] = v[i].Normalized();
        var f = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        for (; niv > 0; niv--)
        {
            var t = new List<int>(); var mil = new Dictionary<(int, int), int>();
            int M(int a, int b)
            {
                var k = a < b ? (a, b) : (b, a);
                if (!mil.TryGetValue(k, out int m)) { m = v.Count; v.Add(((v[a] + v[b]) / 2).Normalized()); mil[k] = m; }
                return m;
            }
            for (int i = 0; i < f.Count; i += 3) { int a = f[i], b = f[i + 1], c = f[i + 2], ab = M(a, b), bc = M(b, c), ca = M(c, a); t.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }); }
            f = t;
        }
        return (v.ToArray(), f.ToArray());
    }

    /// <summary>Boule cabossée ; couleur selon la hauteur sur la boule (-1 dessous, 1 dessus).</summary>
    static void Masse(Facettes f, Random rng, Vector3 c, Vector3 r, float bosse, Func<float, Color> col, bool fin = false)
    {
        var (v, t) = fin ? Boule2 : Boule1;
        var p = new Vector3[v.Length]; var q = new Quaternion(rng.Dir(), rng.R(0, 6));
        for (int i = 0; i < v.Length; i++) p[i] = c + (q * v[i]) * r * rng.R(1 - bosse, 1 + bosse * 0.6f);
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = p[t[i]], b = p[t[i + 1]], d = p[t[i + 2]];
            f.TriDehors(a, b, d, c, col(((a + b + d) / 3f - c).Y / r.Y));
        }
    }

    /// <summary>Houppe de feuillage : claire dessus, sombre dessous.</summary>
    static void Houppe(Facettes f, Random rng, Vector3 c, Vector3 r, Color col, bool fin = false) =>
        Masse(f, rng, c, r, 0.2f, y => Nu(col, Mathf.Lerp(0.42f, 1.14f, Lisse(-0.8f, 0.9f, y)) * rng.R(0.9f, 1.1f)), fin);

    /// <summary>Organe luisant : lobes fondus, peau sombre par plages, veines ardentes.</summary>
    static void Organe(ModeleMystere m, Random rng, Vector3 c, Vector3 r, Color feu, int tris, Action<Volume> plus = null)
    {
        int g = rng.Next(9999); float t = Mathf.Min(r.X, Mathf.Min(r.Y, r.Z)), a = rng.R(0, 6.28f);
        var v = new Volume { Graine = g, Relief = 0.10f * t, Frequence = 1.4f / t, Fond = -99 };
        for (int i = 0; i < 3; i++) v.Ellipse(c + (Rond(a + i * 2.1f, 0.30f) + V(0, (i - 1) * 0.28f, 0)) * r, r * rng.R(0.68f, 0.84f), 0.35f * t);
        plus?.Invoke(v);
        var l = new Facettes();
        v.Taille(0.19f * t, tris).Verse(l, (p, n) => { float q = 0.5f + 0.5f * Bruit3(p * 1.2f / t, g + 2) - 0.25f * n.Y; return Alpha(Nu(feu, Mathf.Clamp(0.28f + 0.42f * q, 0.2f, 0.8f) * rng.R(0.9f, 1.1f)), Mathf.Clamp(0.95f - 0.7f * q, 0.35f, 0.95f)); });
        Veines(m.Lueur, l, 0, l.V.Count, p => Bruit3(p * 1.4f / t, g + 4), 0.06f * t, _ => Alpha(feu, 0f)); m.Lueur.Ajoute(l, Transform3D.Identity);
    }

    /// <summary>Bloc brisé : enveloppe convexe d'un nuage de points sur un pavé arrondi.</summary>
    static void Bloc(Facettes f, Random rng, Transform3D t, Vector3 demi, Func<Vector3, Vector3, Color> col, int n = 14)
    {
        var p = new List<Vector3>();
        while (p.Count < n)
        {
            var d = rng.Dir();
            float e = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.X), 5) + Mathf.Pow(Mathf.Abs(d.Y), 5) + Mathf.Pow(Mathf.Abs(d.Z), 5), -0.2f);
            p.Add(t * (d * e * demi * rng.R(0.86f, 1.06f)));
        }
        f.Enveloppe(p, col);
    }

    /// <summary>Dalle : polygone irrégulier à bord biseauté, posé dans le repère t (Y = dessus).</summary>
    static void Dalle(Facettes f, Random rng, Transform3D t, float rx, float rz, float ep, Func<Vector3, Vector3, Color> col, int k = 7)
    {
        var haut = new Vector3[k]; var bord = new Vector3[k]; var bas = new Vector3[k]; float ph = rng.R(0, 1);
        for (int i = 0; i < k; i++)
        {
            float a = (i + ph + rng.R(-0.25f, 0.25f)) * Mathf.Tau / k, q = rng.R(0.86f, 1.08f);
            var o = V(Mathf.Cos(a) * rx * q, 0, Mathf.Sin(a) * rz * q);
            haut[i] = t * (o * 0.93f + V(0, rng.R(-0.03f, 0.03f) * ep, 0)); bord[i] = t * (o - V(0, ep * 0.16f, 0)); bas[i] = t * (o * 0.9f - V(0, ep, 0));
        }
        var cen = t * V(0, -ep * 0.5f, 0); var som = t * V(0, 0.02f, 0);
        void T(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = (c - a).Cross(b - a).Normalized(); if (n.Dot((a + b + c) / 3f - cen) < 0) n = -n;
            f.TriDehors(a, b, c, cen, col((a + b + c) / 3f, n));
        }
        for (int i = 0; i < k; i++)
        {
            int j = (i + 1) % k;
            T(som, haut[i], haut[j]); T(haut[i], bord[i], bord[j]); T(haut[i], bord[j], haut[j]); T(bord[i], bas[i], bas[j]); T(bord[i], bas[j], bord[j]);
        }
    }

    /// <summary>Tube dont la couleur dépend de la position (os terreux au pied, mousse…).</summary>
    static void Tube(Facettes f, Random rng, IList<Vector3> p, IList<float> r, int cotes, Color c, float irreg = 0.12f, Func<Vector3, Vector3, Color, Color> peint = null)
    {
        int i0 = f.C.Count;
        f.Tube(p, r, cotes, c, rng, irreg, 0.10f);
        if (peint == null) return;
        for (int i = i0; i < f.C.Count; i += 3) for (int j = i; j < i + 3; j++) f.C[j] = peint(f.V[j], f.N[j], f.C[j]);
    }

    /// <summary>Courbe lisse passant par les points (Catmull-Rom), n pas par segment.</summary>
    static List<Vector3> Courbe(int n, params Vector3[] p)
    {
        var r = new List<Vector3>();
        for (int i = 0; i < p.Length - 1; i++)
        {
            Vector3 a = i == 0 ? p[0] * 2 - p[1] : p[i - 1], d = i + 2 < p.Length ? p[i + 2] : p[i + 1] * 2 - p[i];
            for (int k = 0; k < n; k++) r.Add(p[i].CubicInterpolate(p[i + 1], a, d, k / (float)n));
        }
        r.Add(p[^1]);
        return r;
    }

    static float[] Rayons(int n, Func<float, float> r) { var t = new float[n]; for (int i = 0; i < n; i++) t[i] = r(i / (n - 1f)); return t; }

    /// <summary>Cristal : prisme à six pans et pointe décalée ; l'alpha bas le rend brillant.</summary>
    static void Cristal(Facettes f, Random rng, Vector3 p, Vector3 d, float l, float r, Color c, Facettes lueur = null, Color feu = default)
    {
        d = d.Normalized();
        var u = (Mathf.Abs(d.Y) < 0.9f ? d.Cross(Vector3.Up) : d.Cross(Vector3.Right)).Normalized(); var v = d.Cross(u); float ph = rng.R(0, 1);
        var bas = new Vector3[6]; var mil = new Vector3[6]; var ep = new Vector3[6];
        for (int k = 0; k < 6; k++)
        {
            float a = (k + ph + rng.R(-0.12f, 0.12f)) * Mathf.Tau / 6; var o = u * Mathf.Cos(a) + v * Mathf.Sin(a);
            bas[k] = p + o * r * 0.72f; mil[k] = p + d * l * 0.45f + o * r; ep[k] = p + d * l * rng.R(0.70f, 0.82f) + o * r * 0.86f;
        }
        var bout = p + d * l + (u * rng.R(-0.35f, 0.35f) + v * rng.R(-0.35f, 0.35f)) * r; var ax = p + d * l * 0.4f;
        for (int k = 0; k < 6; k++)
        {
            int j = (k + 1) % 6; float t = rng.R(0.58f, 1.18f), vi = rng.R(-0.10f, 0.10f); var ct = C(c.R * (1 + vi), c.G, c.B * (1 - vi), c.A); Color c0 = Nu(ct, t * 0.34f), c1 = Nu(ct, t * 0.74f), c2 = Alpha(Fondu(Nu(ct, t * 1.1f), C(1, 1, 1), 0.22f), c.A);
            // Un pan sur trois garde la lumière en dedans.
            if (lueur != null && k % 3 == 0) { lueur.TriDehors(bas[k], bas[j], mil[j], ax, feu, feu, Alpha(c1, 0.8f)); lueur.TriDehors(bas[k], mil[j], mil[k], ax, feu, Alpha(c1, 0.8f), Alpha(c1, 0.8f)); f.TriDehors(bas[k], bas[j], mil[j], ax - d * 0.03f, c0); f.TriDehors(bas[k], mil[j], mil[k], ax, c0); }
            else { f.TriDehors(bas[k], bas[j], mil[j], ax, c0, c0, c1); f.TriDehors(bas[k], mil[j], mil[k], ax, c0, c1, c1); }
            f.TriDehors(mil[k], mil[j], ep[j], ax, c1, c1, c2); f.TriDehors(mil[k], ep[j], ep[k], ax, c1, c2, c2);
            f.TriDehors(ep[k], ep[j], bout, ax, Nu(c2, 1.12f));
        }
    }

    /// <summary>Colonne hexagonale au sommet incliné ; creuse : tuyau à lèvre et gorge noire.</summary>
    static void Colonne(Facettes f, Random rng, Vector3 c, float r, float h, Color col, bool creuse, float fond = 3f)
    {
        var bas = new Vector3[6]; var haut = new Vector3[6]; var lev = new Vector3[6]; var gor = new Vector3[6];
        float px = rng.R(-0.2f, 0.2f), pz = rng.R(-0.2f, 0.2f), t = rng.R(0.86f, 1.12f);
        for (int k = 0; k < 6; k++)
        {
            var o = Rond(k * Mathf.Tau / 6, r); var y = Vector3.Up * (h + o.X * px + o.Z * pz);
            bas[k] = c + o + Vector3.Down * fond; haut[k] = c + o * 0.97f + y; lev[k] = c + o * 0.66f + y; gor[k] = c + o * 0.60f + y + Vector3.Down * r * 2.2f;
        }
        var ax = c + Vector3.Up * h * 0.5f; var noir = Nu(col, 0.10f);
        for (int k = 0; k < 6; k++)
        {
            int j = (k + 1) % 6; var q = Nu(col, t * rng.R(0.76f, 1.0f)); var pi = Nu(q, 0.62f);
            f.TriDehors(bas[k], bas[j], haut[j], ax, pi, pi, q); f.TriDehors(bas[k], haut[j], haut[k], ax, pi, q, q);
            if (!creuse) continue;
            var l = Nu(Fondu(col, Mousse, Mathf.Clamp((t - 0.80f) * 2.4f * Depot, 0, 0.9f)), t * 1.15f); f.TriDehors(haut[k], haut[j], lev[j], ax, l); f.TriDehors(haut[k], lev[j], lev[k], ax, l);
            var de = c + Rond((k + 0.5f) * Mathf.Tau / 6, r * 3, h); f.TriDehors(lev[k], lev[j], gor[j], de, pi, pi, noir); f.TriDehors(lev[k], gor[j], gor[k], de, pi, noir, noir);
        }
        for (int k = 1; k < 5; k++) if (creuse) f.TriDehors(gor[0], gor[k], gor[k + 1], ax, noir); else f.TriDehors(haut[0], haut[k], haut[k + 1], ax, Nu(Fondu(col, Mousse, Mathf.Clamp((t - 0.80f) * 3.2f * Depot, 0, 0.92f)), t * 1.1f));
    }

    static void Verse(ModeleMystere m, ModeleMystere l, Transform3D t, float teinte = 1f)
    {
        m.Solide.Ajoute(l.Solide, t, teinte); m.Feuilles.Ajoute(l.Feuilles, t, teinte); m.Lueur.Ajoute(l.Lueur, t);
    }

    // ---------- Gravures : signes et sutures, projetés sur la matière ----------

    static bool Lancer(Facettes f, int de, int a, Vector3 o, Vector3 d, out Vector3 p, out Vector3 n)
    {
        float best = 1e9f; p = default; n = default;
        for (int i = de; i < a; i += 3)
        {
            Vector3 v0 = f.V[i], e1 = f.V[i + 1] - v0, e2 = f.V[i + 2] - v0, h = d.Cross(e2); float det = e1.Dot(h);
            if (Mathf.Abs(det) < 1e-8f || f.N[i].Dot(d) > -0.05f) continue;
            var s = o - v0; float u = s.Dot(h) / det; if (u < 0 || u > 1) continue;
            var q = s.Cross(e1); float w = d.Dot(q) / det; if (w < 0 || u + w > 1) continue;
            float t = e2.Dot(q) / det; if (t > 0 && t < best) { best = t; n = f.N[i]; }
        }
        p = o + d * best;
        return best < 1e8f;
    }

    /// <summary>Trait lumineux entre deux points, plaqué sur la surface dans la direction d.</summary>
    static void Trait(Facettes l, Facettes f, int de, int a, Vector3 p, Vector3 q, Vector3 d, float large, Color c, float pas = 0.5f)
    {
        var dir = q - p; float lon = dir.Length(); if (lon < 1e-4f) return;
        int n = Mathf.Max(1, Mathf.CeilToInt(lon / pas)); var cote = dir.Cross(d).Normalized() * large * 0.5f;
        bool ok0 = false; Vector3 a0 = default, b0 = default;
        for (int i = 0; i <= n; i++)
        {
            var m = p + dir * i / n;
            bool ok = Lancer(f, de, a, m - cote, d, out var a1, out var na) & Lancer(f, de, a, m + cote, d, out var b1, out var nb);
            if (ok) { a1 += na * 0.035f; b1 += nb * 0.035f; ok = a1.DistanceTo(b1) < large * 4; }
            if (ok && ok0 && a1.DistanceTo(a0) < pas * 4) { var de2 = (a0 + b1) * 0.5f + d; l.TriDehors(a0, b0, b1, de2, c); l.TriDehors(a0, b1, a1, de2, c); }
            ok0 = ok; a0 = a1; b0 = b1;
        }
    }

    /// <summary>Signes des façonneurs : œil, griffes, échine, mâchoire, œuf fendu, aile, spirale, patte.</summary>
    static readonly Vector2[][][] Signes = Alphabet();
    const int Oeil = 0, Griffe = 1, Echine = 2, Machoire = 3, Fendu = 4, Aile = 5, Spirale = 6, Patte = 7;

    static Vector2[][][] Alphabet()
    {
        Vector2 P(float x, float y) => new(x, y);
        Vector2[] Arc(float cx, float cy, float rx, float ry, float a, float b, int n) { var t = new Vector2[n + 1]; for (int i = 0; i <= n; i++) { float g = Mathf.DegToRad(Mathf.Lerp(a, b, i / (float)n)); t[i] = P(cx + Mathf.Cos(g) * rx, cy + Mathf.Sin(g) * ry); } return t; }
        var spi = new Vector2[15]; for (int i = 0; i < 15; i++) { float g = i * 0.72f, q = 0.12f + i * 0.062f; spi[i] = P(Mathf.Cos(g) * q, Mathf.Sin(g) * q); }
        return new[]
        {
            new[] { Arc(0, -0.75f, 1.25f, 1.25f, 143, 37, 6), Arc(0, 0.75f, 1.25f, 1.25f, 217, 323, 6), new[] { P(0, 0.34f), P(0, -0.34f) } },
            new[] { Arc(-0.9f, -0.9f, 1.1f, 1.8f, 5, 80, 5), Arc(-0.3f, -0.9f, 1.1f, 1.8f, 5, 80, 5), Arc(0.3f, -0.9f, 1.1f, 1.8f, 5, 80, 5) },
            new[] { new[] { P(0, -1), P(0.06f, -0.3f), P(-0.05f, 0.4f), P(0, 1) }, new[] { P(-0.3f, -0.7f), P(0.3f, -0.62f) }, new[] { P(-0.45f, -0.25f), P(0.45f, -0.15f) }, new[] { P(-0.5f, 0.2f), P(0.5f, 0.3f) }, new[] { P(-0.34f, 0.66f), P(0.34f, 0.74f) } },
            new[] { new[] { P(-1, 0.55f), P(1, 0.85f) }, new[] { P(-1, 0.55f), P(0.9f, -0.75f) }, new[] { P(-0.4f, 0.62f), P(-0.25f, 0.25f), P(-0.1f, 0.68f) }, new[] { P(0.25f, 0.72f), P(0.42f, 0.2f), P(0.6f, 0.78f) } },
            new[] { Arc(0, -0.1f, 0.72f, 0.95f, 0, 360, 11), new[] { P(-0.72f, 0.05f), P(-0.36f, 0.32f), P(-0.08f, -0.04f), P(0.22f, 0.34f), P(0.7f, 0.1f) } },
            new[] { new[] { P(-0.9f, -0.9f), P(-0.5f, 0.9f) }, new[] { P(-0.9f, -0.9f), P(0.2f, 0.75f) }, new[] { P(-0.9f, -0.9f), P(0.75f, 0.3f) }, new[] { P(-0.9f, -0.9f), P(0.95f, -0.35f) }, new[] { P(-0.5f, 0.9f), P(0.2f, 0.75f), P(0.75f, 0.3f), P(0.95f, -0.35f) } },
            new[] { spi },
            new[] { Arc(0, -0.45f, 0.5f, 0.42f, 0, 360, 7), new[] { P(-0.75f, 0.1f), P(-0.9f, 0.55f) }, new[] { P(-0.27f, 0.3f), P(-0.32f, 0.95f) }, new[] { P(0.27f, 0.3f), P(0.32f, 0.95f) }, new[] { P(0.75f, 0.1f), P(0.9f, 0.55f) } },
        };
    }

    /// <summary>Grave un signe : posé en p (hors de la matière), projeté selon d, haut du signe selon h.</summary>
    static void Signe(ModeleMystere m, int de, int a, int signe, Vector3 p, Vector3 d, Vector3 h, float taille, Color c, float large = 0.10f)
    {
        d = d.Normalized(); var x = h.Cross(-d).Normalized(); h = (-d).Cross(x).Normalized(); taille *= 0.5f;
        foreach (var ligne in Signes[signe % Signes.Length])
            for (int i = 1; i < ligne.Length; i++)
                Trait(m.Lueur, m.Solide, de, a, p + (x * ligne[i - 1].X + h * ligne[i - 1].Y) * taille, p + (x * ligne[i].X + h * ligne[i].Y) * taille, d, large, c, Mathf.Max(0.3f, taille * 0.4f));
    }

    /// <summary>Couture lumineuse tout autour d'un membre : un trait qui fait le tour, des points qui le croisent.</summary>
    static void Couture(ModeleMystere m, int de, int a, Vector3 c, Vector3 axe, float rayon, Color col, float large, int points = 18, float da = 0, float db = Mathf.Tau, float croix = 5f)
    {
        axe = axe.Normalized();
        var u = (Mathf.Abs(axe.Y) < 0.9f ? axe.Cross(Vector3.Up) : axe.Cross(Vector3.Right)).Normalized(); var v = axe.Cross(u);
        Vector3 av = default; bool ok0 = false; Vector3 n0 = default;
        for (int i = 0; i <= points; i++)
        {
            float g = Mathf.Lerp(da, db, i / (float)points); var o = u * Mathf.Cos(g) + v * Mathf.Sin(g); var zig = axe * (Bruit.Alea(i % points, 3, points) - 0.5f) * 1.6f * large;
            bool ok = Lancer(m.Solide, de, a, c + o * rayon + zig, -o, out var p, out var n);
            if (ok && ok0 && p.DistanceTo(av) < rayon * 1.2f)
            {
                var mi = (p + av) * 0.5f; var nm = (n + n0).Normalized(); var tg = (p - av).Normalized(); var w = nm.Cross(tg).Normalized();
                Ruban(m.Lueur, av + n0 * 0.05f, p + n * 0.05f, w * large * 0.32f, nm, Alpha(col, 0.3f));
                float cr = large * croix * (0.38f + 0.3f * Bruit.Alea(i, 7, points)); var bi = (w + tg * (Bruit.Alea(i, 9, points) - 0.5f) * 0.7f).Normalized();
                Ruban(m.Lueur, mi + nm * 0.06f - bi * cr * 0.7f, mi + nm * 0.06f + bi * cr * 0.7f, tg * large * 0.38f, nm, col);
            }
            ok0 = ok; av = p; n0 = n;
        }
    }

    /// <summary>Veines : trace sur les faces la ligne où le champ s'annule, d'un bord à l'autre de chaque triangle.</summary>
    static void Veines(Facettes l, Facettes f, int de, int a, Func<Vector3, float> champ, float large, Func<Vector3, Color?> col, float saillie = 0.02f)
    {
        Span<float> v = stackalloc float[3];
        for (int i = de; i < a; i += 3)
        {
            Vector3 n = f.N[i], p = default, q = default; int k = 0;
            for (int j = 0; j < 3; j++) v[j] = champ(f.V[i + j]);
            for (int j = 0; j < 3; j++)
            {
                int j1 = (j + 1) % 3; if (v[j] < 0 == v[j1] < 0) continue;
                var x = f.V[i + j].Lerp(f.V[i + j1], v[j] / (v[j] - v[j1])); if (k++ == 0) p = x; else q = x;
            }
            if (k < 2 || p.DistanceSquaredTo(q) < 1e-6f || col((p + q) * 0.5f) is not Color c) continue;
            // Largeur tirée du point lui-même : deux faces voisines se raccordent.
            var w = (q - p).Cross(n).Normalized(); float wp = large * (0.45f + 0.55f * Mathf.Abs(Bruit3(p * 1.7f, 31))), wq = large * (0.45f + 0.55f * Mathf.Abs(Bruit3(q * 1.7f, 31))); var o = n * saillie; var t = (q - p).Normalized() * large * 0.12f; p -= t; q += t;
            var vers = p - n * 9; l.TriDehors(p + o - w * wp, p + o + w * wp, q + o + w * wq, vers, c); l.TriDehors(p + o - w * wp, q + o + w * wq, q + o - w * wq, vers, c);
        }
    }

    /// <summary>Ruban en léger toit, visible de l'extérieur.</summary>
    static void Ruban(Facettes l, Vector3 a, Vector3 b, Vector3 w, Vector3 n, Color c)
    {
        var de = (a + b) * 0.5f - n * 5; var e = n * w.Length() * 0.6f;
        l.TriDehors(a - w, b - w, b + e, de, c); l.TriDehors(a - w, b + e, a + e, de, c);
        l.TriDehors(a + w, b + w, b + e, de, c); l.TriDehors(a + w, b + e, a + e, de, c);
    }

    // ---------- Construction ----------

    /// <summary>
    /// Construit un lieu. Même genre, même graine, même biome : même lieu, sommet pour sommet.
    /// Le biome, facultatif, ne change que les teintes : mousse, sable ou neige déposés, terre remuée.
    /// </summary>
    public static ModeleMystere Construit(GenreMystere g, int graine, Zone? biome = null)
    {
        Habille(biome);
        // Graines voisines, tirages sans rapport : on brasse avant de semer.
        uint h = unchecked((uint)graine * 2654435761u ^ ((uint)g + 1) * 3266489917u); h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13; h = unchecked(h * 3266489917u); h ^= h >> 16;
        var rng = new Random((int)(h & 0x7fffffff));
        var m = new ModeleMystere();
        switch (g)
        {
            case GenreMystere.CercleDePierres: Cercle(m, rng); break;
            case GenreMystere.OssuaireGeant: Ossuaire(m, rng); break;
            case GenreMystere.ArbreMonde: Arbre(m, rng); break;
            case GenreMystere.Monolithe: Monolithe(m, rng); break;
            case GenreMystere.Nid: Nid(m, rng); break;
            case GenreMystere.Meteore: Meteore(m, rng); break;
            case GenreMystere.Arche: Arche(m, rng); break;
            case GenreMystere.Statue: Statue(m, rng); break;
            case GenreMystere.Epave: Epave(m, rng); break;
            case GenreMystere.Puits: Puits(m, rng); break;
            case GenreMystere.JardinDeCristal: Jardin(m, rng); break;
            case GenreMystere.CouveeNoyee: Couvee(m, rng); break;
            case GenreMystere.OeilDeLAbime: OeilAbime(m, rng); break;
            case GenreMystere.CarcasseHabitee: Carcasse(m, rng); break;
            case GenreMystere.GouffreQuiRespire: Gouffre(m, rng); break;
            case GenreMystere.Enlises: Enlises(m, rng); break;
            case GenreMystere.ChampDOeufs: Champ(m, rng); break;
            default: Orgues(m, rng); break;
        }
        foreach (var f in new[] { m.Solide, m.Feuilles, m.Lueur })
            foreach (var p in f.V)
            {
                m.Hauteur = Mathf.Max(m.Hauteur, p.Y);
                if (f == m.Solide && p.Y is > -0.5f and < 4f) m.Emprise = Mathf.Max(m.Emprise, new Vector2(p.X, p.Z).Length());
            }
        m.Emprise += 1f;
        return m;
    }

    // ---------- Cercle de pierres ----------

    /// <summary>Pierre dressée, face gravée vers +Z. 0 : dormeur voûté ; 1 : pilier équarri ; 2 : croc.</summary>
    static ModeleMystere Dressee(Random rng, int type, float h, Color col, int signe, int tris, float part = 0.55f)
    {
        var l = new ModeleMystere();
        var v = new Volume { Graine = rng.Next(9999), Relief = h * 0.022f, Frequence = 4.2f / h, Fond = -2.6f };
        if (type == 0)
        {
            float b = rng.R(0.9f, 1.15f), t = rng.R(-0.03f, 0.03f) * h;
            v.Capsule(V(0, -2.6f, -0.02f * h), V(0, 0.30f * h, 0), 0.19f * h * b, 0.17f * h * b, 0.1f * h);
            v.Ellipse(V(0, 0.58f * h, -0.04f * h), V(0.215f * b, 0.17f, 0.15f) * h, 0.16f * h);
            v.Capsule(V(0, 0.68f * h, -0.02f * h), V(t, 0.86f * h, 0.09f * h), 0.10f * h, 0.075f * h, 0.12f * h);
            v.Ellipse(V(t, 0.89f * h, 0.12f * h), V(0.082f, 0.095f, 0.115f) * h, 0.05f * h);
            v.Capsule(V(t, 0.86f * h, 0.18f * h), V(t * 1.6f, 0.72f * h, 0.27f * h), 0.062f * h, 0.042f * h, 0.05f * h);
            for (int s = -1; s <= 1; s += 2)
            {
                v.Capsule(V(s * 0.19f * b * h, 0.60f * h, 0), V(s * 0.17f * h, 0.34f * h, 0.12f * h), 0.06f * h, 0.05f * h, 0.05f * h);
                v.Capsule(V(s * 0.17f * h, 0.34f * h, 0.12f * h), V(s * 0.03f * h, 0.26f * h, 0.20f * h), 0.05f * h, 0.045f * h, 0.04f * h);
            }
        }
        else if (type == 1)
        {
            v.Boite(V(0, h * 0.5f - 1.3f, 0), V(0.155f * h, h * 0.5f + 1.3f, 0.105f * h), 0.03f * h);
            v.Tranche(V(0.155f * h, h * rng.R(0.3f, 0.8f), 0.10f * h), V(1, rng.R(-0.2f, 0.2f), 0.8f)); v.Tranche(V(-0.15f * h, h * rng.R(0.5f, 0.95f), -0.09f * h), V(-1, rng.R(0.1f, 0.6f), -0.7f));
        }
        else
        {
            float c = rng.R(0.9f, 1.25f);
            v.Chemin(0.08f * h, 0, (V(0, -2.6f, 0), 0.19f * h), (V(0, 0.32f * h, -0.075f * h * c), 0.155f * h), (V(0, 0.66f * h, -0.05f * h * c), 0.105f * h), (V(0, 0.88f * h, 0.05f * h * c), 0.055f * h), (V(0, h, 0.16f * h * c), 0.012f * h));
        }
        v.Taille(Mathf.Max(h * 0.04f, 0.09f), tris).Verse(l.Solide, Pierre(rng, col, Mousse, part));
        if (signe >= 0) Signe(l, 0, l.Solide.V.Count, signe, V(0, (type == 0 ? 0.47f : 0.45f) * h, h), V(0, 0, -1), Vector3.Up, h * (type == 2 ? 0.17f : 0.21f), Alpha(Fil, 0.05f), 0.017f * h);
        return l;
    }

    static void Cercle(ModeleMystere m, Random rng)
    {
        int type = rng.Next(3), n = rng.Next(8, 13);
        var col = rng.Un(Granit, C(0.33f, 0.345f, 0.37f), C(0.47f, 0.41f, 0.35f));
        float r = 7.6f + n * 0.42f, haut = rng.R(6.4f, 8.2f), a0 = rng.R(0, Mathf.Tau);
        int tombe = rng.Next(3, n - 1), rompue = rng.Next(3, n - 1);
        bool grand(int i) => type == 1 ? i < 2 : i == 0;
        var tetes = new (Vector3 p, bool ok, float a)[n];
        for (int i = 0; i < n; i++)
        {
            float a = a0 + (i + rng.R(-0.12f, 0.12f)) * Mathf.Tau / n, h = grand(i) ? haut * 1.5f : haut * (type == 1 ? 1f : rng.R(0.78f, 1.08f));
            var l = Dressee(rng, type, h, Nu(col, rng.R(0.9f, 1.08f)), rng.Next(8), type == 0 ? 250 : 150);
            var b = Vers(a + Mathf.Pi);
            tetes[i] = (Rond(a, r, h - 0.1f), i != tombe && (i != rompue || type != 1), a);
            if (i == tombe)
            {
                // Couchée face contre ciel, à demi mangée par la terre.
                b = Vers(a + Mathf.Pi + rng.R(-0.5f, 0.5f)) * new Basis(Vector3.Right, -rng.R(1.38f, 1.5f));
                Verse(m, l, new Transform3D(b, Rond(a, r + h * 0.45f, h * 0.03f)));
                continue;
            }
            b *= new Basis(Vector3.Right, rng.R(-0.02f, 0.09f)) * new Basis(Vector3.Back, rng.R(-0.07f, 0.07f) * (type == 1 ? 0.2f : 1f));
            Verse(m, l, new Transform3D(b, Rond(a, r)));
        }
        if (type == 1)
            for (int i = 0; i < n; i++)
            {
                var (p, ok, _) = tetes[i]; var (q, ok2, _) = tetes[(i + 1) % n];
                if (!ok || !ok2 || grand(i) != grand((i + 1) % n) || (i > 0 && !rng.Oui(0.62f))) continue;
                var mi = (p + q) * 0.5f; var d = q - p; var x = d.Normalized(); float e = haut * 0.10f;
                Bloc(m.Solide, rng, new Transform3D(new Basis(x, Vector3.Up, x.Cross(Vector3.Up)), mi + Vector3.Up * e), V(d.Length() * 0.5f + haut * 0.14f, e, haut * 0.115f), Pierre(rng, col, Mousse, 0.6f), 18);
            }
        // Dallage gravé et autel fendu, qui luit par la fente.
        var pierre = Pierre(rng, Nu(col, 0.92f), Mousse, 0.35f, 0.4f);
        int nd = 9;
        for (int i = 0; i < nd; i++)
        {
            float a = a0 + i * Mathf.Tau / nd; int de = m.Solide.V.Count;
            Dalle(m.Solide, rng, new Transform3D(Vers(a) * new Basis(Vector3.Right, rng.R(-0.05f, 0.05f)), Rond(a, 3.5f, rng.R(0.12f, 0.26f))), 1.12f, 1.25f, 2.3f, pierre, 6);
            if (i % 2 == 0) Signe(m, de, m.Solide.V.Count, rng.Next(8), Rond(a, 3.5f, 3), Vector3.Down, -Rond(a, 1), 1.25f, Alpha(Fil, 0.25f), 0.08f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var b = Vers(a0); var o = b.X * s;
            Bloc(m.Solide, rng, new Transform3D(b * new Basis(Vector3.Back, -s * 0.13f), o * 0.92f + Vector3.Down * 0.5f), V(0.80f, 1.75f, 0.95f), Pierre(rng, Nu(col, 0.85f), Mousse, 0.2f, 1f), 18);
        }
        Masse(m.Lueur, rng, V(0, 0.45f, 0), V(0.34f, 0.95f, 0.75f), 0.15f, y => Alpha(Nu(Fil, rng.R(0.8f, 1.1f)), 0.1f));
        for (int i = 0; i < 9; i++) { float a = rng.R(0, 6.28f), d = rng.R(5, r + 3.5f), t = rng.R(0.25f, 0.7f); Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 6)), Rond(a, d, t * 0.1f)), V(t, t * 0.8f, t * 0.8f), Pierre(rng, col, Mousse, 0.5f, 0.4f), 9); }
        m.Coeur = Vers(a0).Z * 2.6f + Vector3.Up * 0.2f;
    }

    // ---------- Ossuaire ----------

    static Func<Vector3, Vector3, Color, Color> Terreux(int g) => (p, n, c) =>
    {
        float b = Bruit3(p * 0.7f, g), s = Lisse(-0.3f, 2.6f, p.Y + b * 1.2f);
        c = Fondu(Fondu(c, Nu(Terre, 0.85f), 0.75f), c, s);
        return Nu(Fondu(c, Mousse, Mathf.Min(0.45f * Depot, 0.9f) * Lisse(0.55f, 0.9f, n.Y + b * 0.4f)), 0.84f + 0.22f * Mathf.Max(n.Y, 0));
    };

    /// <summary>Crâne colossal, museau vers +Z, environ 7 m. 0 : gueule longue ; 1 : bélier ; 2 : œil unique et défenses.</summary>
    static Facettes CraneGeant(Random rng, int type, Color os)
    {
        var f = new Facettes(); int g = rng.Next(9999); var ter = Terreux(g); var noir = C(0.07f, 0.06f, 0.05f);
        var v = new Volume { Graine = g, Relief = 0.09f, Frequence = 0.9f, Fond = -2.5f };
        var trous = new Volume { Fond = -9 };
        void Trou(Vector3 c, Vector3 r) { v.Ellipse(c, r, 0.18f, creuse: true); trous.Ellipse(c, r * 0.98f, 0.01f); }
        if (type == 0)
        {
            v.Ellipse(V(0, 1.75f, -0.2f), V(1.75f, 1.05f, 1.7f), 0.5f).Chemin(0.7f, 0, (V(0, 1.75f, 0.8f), 1.15f), (V(0, 1.25f, 3.4f), 0.72f), (V(0, 1.2f, 5.9f), 0.62f)).Ellipse(V(0, 1.45f, 6.1f), V(0.78f, 0.55f, 0.75f), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                v.Capsule(V(s * 0.85f, 2.55f, 0.2f), V(s * 0.72f, 2.35f, 1.7f), 0.38f, 0.22f, 0.3f);
                Trou(V(s * 1.18f, 2.35f, 1.0f), V(0.55f, 0.48f, 0.62f)); Trou(V(s * 1.45f, 1.9f, -0.75f), V(0.55f, 0.5f, 0.6f)); Trou(V(s * 0.32f, 2.0f, 6.25f), V(0.2f, 0.3f, 0.26f));
            }
        }
        else if (type == 1)
        {
            v.Ellipse(V(0, 2.3f, 0), V(1.35f, 1.4f, 1.5f), 0.5f).Chemin(0.8f, 0, (V(0, 2.2f, 0.8f), 1.15f), (V(0, 1.3f, 3.0f), 0.72f), (V(0, 0.8f, 4.7f), 0.55f));
            for (int s = -1; s <= 1; s += 2)
            {
                v.Capsule(V(s * 1.0f, 2.9f, 0.6f), V(s * 1.25f, 2.4f, 1.5f), 0.35f, 0.25f, 0.3f);
                Trou(V(s * 1.15f, 2.2f, 1.15f), V(0.5f, 0.55f, 0.6f)); Trou(V(s * 0.3f, 1.4f, 4.6f), V(0.2f, 0.42f, 0.55f));
                var co = Courbe(4, V(s * 0.8f, 3.2f, -0.2f), V(s * 2.3f, 4.6f, -1.1f), V(s * 4.0f, 4.2f, -0.9f), V(s * 4.6f, 2.5f, 0.6f), V(s * 4.1f, 1.6f, 2.4f));
                Tube(f, rng, co, Rayons(co.Count, t => (t > 0.98f ? 0 : 0.62f * (1 - t * 0.8f)) * (1 + 0.10f * Mathf.Sin(t * 60))), 6, C(0.30f, 0.26f, 0.22f), 0.05f, ter);
            }
        }
        else
        {
            v.Ellipse(V(0, 2.9f, -0.2f), V(1.8f, 1.9f, 1.7f), 0.5f).Chemin(0.7f, 0, (V(0, 2.2f, 0.8f), 1.3f), (V(0, 1.1f, 2.7f), 0.85f)).Capsule(V(-1.1f, 3.5f, 1.0f), V(1.1f, 3.5f, 1.0f), 0.45f, 0.45f, 0.4f);
            Trou(V(0, 2.65f, 1.75f), V(0.82f, 0.72f, 0.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                Trou(V(s * 1.6f, 2.0f, 0), V(0.45f, 0.7f, 0.7f));
                var co = Courbe(4, V(s * 0.7f, 1.2f, 2.4f), V(s * 1.5f, 0.7f, 4.2f), V(s * 2.2f, 1.6f, 6.2f), V(s * 1.6f, 3.6f, 7.4f));
                Tube(f, rng, co, Rayons(co.Count, t => t > 0.98f ? 0 : 0.42f * (1 - t * 0.7f)), 6, Nu(os, 1.05f), 0.05f, ter);
            }
        }
        v.Taille(0.24f, 720).Verse(f, (p, n) => trous.D(p) < 0.06f ? Nu(noir, rng.R(0.8f, 1.3f)) : ter(p, n, Nu(os, rng.R(0.9f, 1.08f))));
        // Mâchoire décrochée et dents.
        var j = new Volume { Graine = g + 1, Relief = 0.06f, Frequence = 1f, Fond = -2.5f }; float lon = type == 0 ? 5.6f : type == 1 ? 3.9f : 2.6f, o = type == 0 ? 0.62f : 0.5f;
        for (int s = -1; s <= 1; s += 2) j.Chemin(0.3f, 0, (V(s * 1.45f, 1.3f, -0.9f), 0.42f), (V(s * 1.25f, 0.1f, 0.4f), 0.46f), (V(s * o, -0.45f, lon), 0.32f));
        j.Capsule(V(-o, -0.45f, lon), V(o, -0.45f, lon), 0.34f, 0.34f, 0.3f);
        j.Taille(0.24f, 260).Verse(f, (p, n) => ter(p, n, Nu(os, rng.R(0.84f, 1.0f))));
        int nd = type == 0 ? 11 : type == 1 ? 5 : 3;
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < nd; i++)
        {
            float t = (i + 0.5f) / nd, z = Mathf.Lerp(type == 0 ? 1.6f : 1.8f, lon + 0.3f, t), l = (type == 0 ? rng.R(0.4f, 0.95f) : 0.35f), x = s * Mathf.Lerp(type == 0 ? 0.95f : 0.7f, type == 0 ? 0.55f : 0.4f, t);
            float y = type == 0 ? Mathf.Lerp(0.95f, 0.75f, t) : Mathf.Lerp(1.0f, 0.45f, t);
            if (!rng.Oui(0.15f)) Tube(f, rng, new[] { V(x, y + 0.15f, z), V(x * 1.06f, y - l * 0.4f, z), V(x * 1.0f, y - l, z - l * 0.15f) }, new[] { l * 0.22f, l * 0.2f, 0 }, 4, Nu(os, 1.1f), 0.05f);
            float yb = Mathf.Lerp(0.15f, -0.2f, t);
            if (!rng.Oui(0.3f)) Tube(f, rng, new[] { V(x * 1.05f, yb, z - 0.2f), V(x * 1.05f, yb + l * 0.7f, z - 0.2f) }, new[] { l * 0.18f, 0 }, 4, Nu(os, 1.05f), 0.05f);
        }
        return f;
    }

    /// <summary>Os long : deux têtes renflées et un fût pincé.</summary>
    static void OsLong(Facettes f, Random rng, Vector3 a, Vector3 b, float r, Color c, Func<Vector3, Vector3, Color, Color> peint)
    {
        var d = (b - a).Normalized(); var bo = rng.Dir() * r * 0.5f;
        Tube(f, rng, new[] { a - d * r * 0.8f, a, a.Lerp(b, 0.14f), a.Lerp(b, 0.42f) + bo, a.Lerp(b, 0.74f) + bo * 0.6f, a.Lerp(b, 0.9f), b, b + d * r * 0.8f }, new[] { r * 0.7f, r * 1.5f, r * 1.25f, r * 0.78f, r * 0.76f, r * 1.2f, r * 1.4f, r * 0.7f }, 7, c, 0.09f, peint);
    }

    static void Ossuaire(ModeleMystere m, Random rng)
    {
        var f = m.Solide; float e = rng.R(1.05f, 1.28f), voile = rng.R(1.3f, 2.3f); int g = rng.Next(9999); var ter = Terreux(g);
        var os = rng.Un(OsPale, C(0.80f, 0.77f, 0.70f), C(0.66f, 0.58f, 0.47f)); var os2 = Fondu(os, C(0.42f, 0.33f, 0.25f), 0.45f);   // l'arrière-train vient d'une autre bête
        float vire = rng.R(-1, 1) > 0 ? 1 : -1, bosse = rng.R(0.9f, 1.15f);
        var ech = Courbe(4, V(-0.5f * vire, 1.6f, -14.5f), V(-0.4f * vire, 5.8f, -11.5f), V(0, 8.8f * bosse, -7.2f), V(0, 9.8f * bosse, -1.8f), V(0.3f * vire, 8.6f * bosse, 3.4f), V(1.2f * vire, 5.6f, 8.2f), V(3.4f * vire, 2.6f, 12.4f), V(7f * vire, 0.7f, 15.6f), V(11f * vire, -0.6f, 17.2f));
        int n = ech.Count, joint = rng.Next(17, 20);
        for (int i = 0; i < n; i++) ech[i] *= e;
        for (int i = 0; i < n - 1; i++)
        {
            float s = i / (n - 1f), r = e * Mathf.Lerp(0.95f, 0.26f, Mathf.Pow(s, 1.3f)) * (i < 5 ? 0.62f + i * 0.08f : 1f);
            Vector3 p = ech[i], d = (ech[i + 1] - ech[Mathf.Max(i - 1, 0)]).Normalized(), lon = ech[i + 1] - p; var x = Vector3.Up.Cross(d).Normalized(); var h = d.Cross(x);
            if (i > 3 && i != joint && rng.Oui(0.04f)) continue;
            var c = Nu(i < joint ? os : os2, rng.R(0.92f, 1.06f));
            Tube(f, rng, new[] { p + lon * 0.04f, p + lon * 0.12f, p + lon * 0.5f, p + lon * 0.86f, p + lon * 0.94f }, new[] { r * 0.6f, r, r * 0.74f, r, r * 0.6f }, 7, c, 0.05f, ter);
            float ap = r * (i is > 4 and < 18 ? 1.6f + voile * 2.2f * Mathf.Sin((i - 4) / 14f * Mathf.Pi) * rng.R(0.86f, 1.08f) : 1.5f);
            var bz = new Basis(x, h, d);
            Bloc(f, rng, new Transform3D(bz * new Basis(Vector3.Right, -0.35f), p + lon * 0.5f + h * (r * 0.7f + ap * 0.45f)), V(r * 0.17f, ap * 0.62f, r * (0.42f + 0.05f * ap / r)), (q, w) => ter(q, w, c), 9);
            foreach (int k in new[] { -1, 1 }) Bloc(f, rng, new Transform3D(bz * new Basis(Vector3.Back, k * -0.35f), p + lon * 0.5f + x * k * r * 1.25f), V(r * 0.6f, r * 0.16f, r * 0.3f), (q, w) => ter(q, w, Nu(c, 0.95f)), 8);
        }
        // Côtes : une nef que l'on traverse.
        int cote0 = 6;
        for (int i = 0; i < 11; i++) foreach (int k in new[] { -1, 1 })
        {
            int j = cote0 + i; float s = i / 10f, large = e * Mathf.Lerp(4.6f, 6.2f, Mathf.Sin(s * Mathf.Pi)) * (1 - 0.25f * s), h0 = ech[j].Y;
            float sort = (float)rng.NextDouble(); bool casse = sort < 0.16f; if (sort > 0.93f) continue;
            int np = casse ? rng.Next(4, 6) : 9; var pts = new List<Vector3>(); float recul = rng.R(-0.5f, 0.5f) + 1.1f;
            for (int q = 0; q < np; q++)
            {
                float t = q / 8f, a = t * 2.55f;
                pts.Add(ech[j] + V(k * Mathf.Sin(Mathf.Min(a, 2.2f)) * large * (1 - 0.12f * t), -(1 - Mathf.Cos(a)) * 0.5f * (h0 + 2.2f) * 1.08f, recul * t * e + rng.R(-0.08f, 0.08f)));
            }
            int de = f.V.Count; var c = Nu(j < joint ? os : os2, rng.R(0.88f, 1.05f));
            float rc = e * rng.R(0.30f, 0.36f);
            Tube(f, rng, pts, Rayons(np, t => rc * (casse ? 1 - t * 0.35f : 1.12f - 0.6f * t)), 6, c, 0.08f, ter);
            if (casse) { var ax = (pts[^1] - pts[^2]).Normalized(); Tube(f, rng, new[] { pts[^1], pts[^1] + ax * 0.5f + rng.Dir() * 0.2f }, new[] { rc * 0.55f, 0 }, 4, Nu(c, 0.8f)); }
            else if (rng.Oui(0.4f)) { int q = rng.Next(2, 5); Couture(m, de, f.V.Count, pts[q], pts[q + 1] - pts[q], 1.2f, Alpha(Fil, 0.05f), 0.10f, 8, croix: 6); }
        }
        // La jointure entre les deux bêtes.
        { int de = 0; var p = ech[joint]; Couture(m, de, f.V.Count, p.Lerp(ech[joint + 1], 0.3f), ech[joint + 1] - p, 2.2f * e, Fil, 0.15f, 10, croix: 7); }
        // Crâne, et parfois un second qui n'a rien à faire là.
        int tc = rng.Next(3);
        var cr = CraneGeant(rng, tc, os);
        f.Ajoute(cr, new Transform3D(new Basis(Vector3.Up, Mathf.Pi + 0.25f * vire) * new Basis(Vector3.Back, 0.12f * vire), V(-0.6f * vire, 0.2f, -16.4f) * e).ScaledLocal(Vector3.One * e * 1.08f));
        if (rng.Oui(0.5f)) f.Ajoute(CraneGeant(rng, (tc + 1) % 3, os2), new Transform3D(new Basis(Vector3.Up, vire * 2.2f) * new Basis(Vector3.Back, 0.5f), V(-9.5f * vire, -0.6f, 6f) * e).ScaledLocal(Vector3.One * 0.72f * e));
        // Un bras trop long, terminé par une main.
        {
            float k = vire; Vector3 S(float x, float y, float z) => V(x * k, y, z) * e;
            OsLong(f, rng, S(4.6f, 6.6f, -7.2f), S(10.2f, 4.6f, -9.6f), 0.55f * e, os, ter); OsLong(f, rng, S(10.6f, 4.3f, -9.6f), S(13.6f, 0.5f, -4.6f), 0.44f * e, os, ter);
            Bloc(f, rng, new Transform3D(new Basis(Vector3.Back, 0.9f * k), S(4.0f, 7.4f, -6.4f)), V(1.5f, 0.25f, 1.2f) * e, (q, w) => ter(q, w, os), 12);
            Bloc(f, rng, new Transform3D(Basis.Identity, S(13.9f, 0.25f, -3.6f)), V(0.9f, 0.4f, 0.9f) * e, (q, w) => ter(q, w, os), 12);
            for (int d = 0; d < 5; d++)
            {
                float a = Mathf.Lerp(0.15f, 1.9f, d / 4f) + (d == 4 ? 0.6f : 0), l = d == 4 ? 1.5f : rng.R(2.2f, 2.8f); var di = V(Mathf.Cos(a) * k, 0, Mathf.Sin(a)); var p = S(13.9f, 0.3f, -3.4f) + di * 0.9f * e;
                OsLong(f, rng, p, p + di * l * 0.55f * e + Vector3.Up * 0.5f * e, 0.17f * e, os, ter);
                OsLong(f, rng, p + (di * l * 0.62f + Vector3.Up * 0.45f) * e, p + (di * l + Vector3.Down * 0.1f) * e, 0.13f * e, os, ter);
                Tube(f, rng, new[] { p + di * l * 1.04f * e, p + (di * (l + 0.55f) + Vector3.Up * 0.1f) * e, p + (di * (l + 1.0f) + Vector3.Down * 0.35f) * e }, new[] { 0.17f * e, 0.12f * e, 0 }, 5, C(0.24f, 0.21f, 0.19f), 0.05f);
            }
        }
        // Le cœur : suspendu dans la nef par ses fibres, encore tiède.
        var co = V(0, 4.9f * e, -1.4f * e); var chaud = rng.Un(C(1f, 0.36f, 0.16f, 0), C(1f, 0.55f, 0.18f, 0), C(0.95f, 0.22f, 0.26f, 0));
        Organe(m, rng, co, V(0.95f, 1.2f, 0.85f) * e, chaud, 440, v => v.Chemin(0.15f, 0, (co + V(-0.1f, 0.7f, 0) * e, 0.30f * e), (co + V(-0.35f, 1.45f, 0.1f) * e, 0.22f * e), (co + V(-0.95f, 1.6f, 0.1f) * e, 0.17f * e)).Capsule(co + V(0.35f, 0.7f, 0) * e, co + V(0.55f, 1.6f, -0.2f) * e, 0.24f * e, 0.17f * e, 0.15f).Ellipse(co + V(0.05f, -0.8f, 0) * e, V(0.45f, 0.65f, 0.42f) * e, 0.5f));
        for (int i = 0; i < 9; i++)
        {
            int j = cote0 + 1 + i; int k = i % 2 == 0 ? 1 : -1; var but = i < 3 ? ech[j + 1] : ech[Mathf.Min(j, 15)] + V(k * 3.9f, -2.6f, 0.3f) * e; var o = (but - co).Normalized();
            Tube(m.Feuilles, rng, new[] { co + o * 0.6f * e, co.Lerp(but, 0.5f) + Vector3.Down * 0.35f, but }, new[] { 0.10f, 0.05f, 0.09f }, 4, C(0.36f, 0.16f, 0.13f));
        }
        for (int i = 0; i < 7; i++) { float a = rng.R(0, 6.28f), d = rng.R(7, 13) * e; var p = Rond(a, d, 0.05f); var q = p + Rond(rng.R(0, 6.28f), rng.R(0.8f, 1.8f), rng.R(-0.1f, 0.3f)); OsLong(f, rng, p, q, rng.R(0.10f, 0.17f), rng.Oui(0.5f) ? os : os2, ter); }
        m.Coeur = V(0, 0, -1.4f * e);
    }

    // ---------- Arbre-monde ----------

    static void Arbre(ModeleMystere m, Random rng)
    {
        float h = rng.R(38, 45); int g = rng.Next(9999); bool mort = rng.Oui(0.2f);
        var ecorce = rng.Un(C(0.31f, 0.245f, 0.19f), C(0.36f, 0.33f, 0.30f), C(0.25f, 0.21f, 0.215f));
        var (feuille, feu) = rng.Un((C(0.25f, 0.37f, 0.14f), C(1f, 0.72f, 0.22f, 0)), (C(0.44f, 0.15f, 0.12f), C(1f, 0.55f, 0.20f, 0)), (C(0.17f, 0.32f, 0.27f), C(0.30f, 0.95f, 0.75f, 0)), (C(0.42f, 0.41f, 0.17f), C(1f, 0.80f, 0.30f, 0)));
        if (mort) feuille = C(0.50f, 0.42f, 0.30f);
        // Tronc porté par ses racines : dessous, une salle.
        var v = new Volume { Graine = g, Relief = 0.28f, Frequence = 0.55f, Fond = -2.6f };
        float pen = rng.R(0, Mathf.Tau); var inc = Rond(pen, h * 0.045f); float ht = h * 0.60f;
        Vector3 Axe(float y) { float s = y / ht; return Rond(pen + s * 2.2f, h * 0.035f * Mathf.Sin(s * 3f)) + inc * s + Vector3.Up * y; }
        v.Chemin(1.2f, 0, (Axe(9.4f), 3.1f), (Axe(h * 0.30f), 2.5f), (Axe(h * 0.44f), 2.15f), (Axe(ht), 1.75f));
        int nr = rng.Next(7, 9); float ph = rng.R(0, 6.28f);
        for (int i = 0; i < nr; i++)
        {
            float a = ph + (i + rng.R(-0.16f, 0.16f)) * Mathf.Tau / nr, l = rng.R(12.5f, 17f), y = rng.R(5.6f, 7.2f), r = rng.R(0.95f, 1.3f), t = rng.R(-0.22f, 0.22f);
            v.Chemin(0.9f, 1, (Axe(rng.R(10.5f, 13.5f)) + Rond(a, 1.2f), r * 1.05f), (Rond(a, 4.6f, y + 1.7f), r * 1.12f), (Rond(a + t * 0.5f, l * 0.56f, y * 0.72f), r * 0.92f), (Rond(a + t, l * 0.82f, 0.8f), r * 0.72f), (Rond(a + t * 1.3f, l, -2.4f), r * 0.55f));
            if (rng.Oui(0.7f)) v.Chemin(0.6f, 1, (Rond(a + t * 0.5f, l * 0.52f, y * 0.75f), r * 0.6f), (Rond(a + t + 0.24f, l * 0.72f, 1.2f), r * 0.48f), (Rond(a + t + 0.36f, l * 0.86f, -2.2f), r * 0.36f));
        }
        // Côtes du bois : rainures qui vrillent autour du fût.
        v.Retouche = (p, d) => { if (p.Y < 6 || d > 1.5f || d < -1.5f) return d; var o = p - Axe(p.Y); return d + 0.20f * Mathf.Sin(Mathf.Atan2(o.Z, o.X) * 7 + p.Y * 0.32f) * Lisse(6, 11, p.Y); };
        float yc = rng.R(15.5f, 17.5f), ac = rng.R(0, Mathf.Tau); var creux = Axe(yc) + Rond(ac, 2.2f); var rc = V(1.35f, 2.3f, 1.35f);
        v.Ellipse(creux, rc, 0.5f, creuse: true);
        // Bourrelet autour du creux.
        var bois = Pierre(rng, ecorce, Mousse, 0.75f, 3f); var trou = new Volume { Fond = -99 }; trou.Ellipse(creux, rc * 1.02f, 0.01f);
        v.Taille(0.52f, 3000).Verse(m.Solide, (p, n) => trou.D(p) < 0.12f ? Nu(ecorce, 0.35f) : bois(p, n), m.Lueur, (p, n) => trou.D(p) < 0.10f ? Alpha(Nu(feu, rng.R(0.7f, 1f)), 0.05f + 0.5f * Mathf.Clamp((p - creux).Length() / 3.4f, 0, 1)) : null);
        // Charpentières et houppes en étages.
        var tete = Axe(ht); int nb = rng.Next(8, 11); float am = h * 0.41f; var bouts = new List<Vector3>();
        for (int i = 0; i < nb; i++)
        {
            float a = ph + i * 2.39996f, s = i / (float)nb, l = am * rng.R(0.70f, 1.05f) * (1 - 0.35f * s), y0 = ht * Mathf.Lerp(0.80f, 0.98f, s), y1 = h * Mathf.Lerp(0.66f, 0.92f, s) + rng.R(-1, 1);
            var p0 = Axe(y0); var p3 = tete + Rond(a, l); p3.Y = y1;
            var c = Courbe(3, p0, p0.Lerp(p3, 0.35f) + V(0, -0.8f, 0) + rng.Dir(), p0.Lerp(p3, 0.7f) + V(0, 0.5f, 0) + rng.Dir() * 1.1f, p3);
            Tube(m.Solide, rng, c, Rayons(c.Count, t => Mathf.Lerp(1.15f, 0.16f, Mathf.Pow(t, 0.8f)) * (1 - 0.3f * s)), 6, ecorce, 0.12f, (p, n, q) => Nu(q, 0.8f + 0.25f * Mathf.Max(n.Y, 0)));
            bouts.Add(p3);
            for (int k = 0; k < (mort ? 5 : 3); k++)
            {
                int j = rng.Next(4, c.Count - 1); var d = (c[j + 1] - c[j]).Normalized(); var q = c[j] + (d * 0.6f + rng.Dir() * 0.75f + Vector3.Up * 0.35f) * rng.R(3f, 5f);
                Tube(m.Solide, rng, new[] { c[j], c[j].Lerp(q, 0.5f) + rng.Dir() * 0.5f, q }, new[] { 0.34f, 0.2f, 0f }, 4, Nu(ecorce, 0.92f)); bouts.Add(q);
            }
        }
        if (!mort)
        {
            Houppe(m.Feuilles, rng, tete + V(0, h * 0.27f, 0), V(1.35f, 0.62f, 1.35f) * h * 0.145f, Nu(feuille, 1.1f), true);
            for (int i = 0; i < bouts.Count; i++)
            {
                bool gros = i % 4 == 0; float r = h * (gros ? rng.R(0.125f, 0.16f) : rng.R(0.065f, 0.095f));
                if (!gros && !rng.Oui(0.7f)) continue;
                Houppe(m.Feuilles, rng, bouts[i] + V(0, r * 0.2f, 0), V(1.25f, 0.46f, 1.25f) * r, Nu(feuille, rng.R(0.84f, 1.14f)), gros && i % 8 == 0);
            }
        }
        // Lianes et fruits-lanternes.
        for (int i = 0; i < 22; i++)
        {
            var b = bouts[rng.Next(bouts.Count)] + Rond(rng.R(0, 6.28f), rng.R(0, 3f), -0.8f); float l = rng.R(0.25f, 0.62f) * b.Y; var bas = b + V(rng.R(-0.8f, 0.8f), -l, rng.R(-0.8f, 0.8f));
            Tube(m.Feuilles, rng, new[] { b, b.Lerp(bas, 0.5f) + rng.Dir() * 0.4f, bas }, new[] { 0.09f, 0.06f, 0.04f }, 3, Nu(mort ? ecorce : feuille, 0.7f));
            if (i % 2 == 0) { float r = rng.R(0.28f, 0.5f); Masse(m.Lueur, rng, bas + V(0, -r, 0), V(r * 0.8f, r * 1.3f, r * 0.8f), 0.08f, y => Alpha(feu, y > 0.55f ? 0.8f : 0.05f)); }
        }
        // Le cœur sous la voûte : un bulbe pendu dans les racines.
        Organe(m, rng, V(0, 5.1f, 0), V(1.1f, 1.5f, 1.1f), feu, 340);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8 + 0.2f; var c = Courbe(2, Rond(a, 2.4f, 8.2f), Rond(a, 1.7f, 6.8f), Rond(a + 0.3f, 1.12f, 5.3f), Rond(a + 0.6f, 0.5f, 3.7f));
            Tube(m.Solide, rng, c, Rayons(c.Count, t => 0.26f * (1 - t * 0.85f)), 4, Nu(ecorce, 0.8f));
        }
        for (int i = 0; i < 9; i++) { float a = rng.R(0, 6.28f), d = rng.R(6, 16), r = rng.R(0.12f, 0.3f); Masse(m.Lueur, rng, Rond(a, d, r * 0.5f), V(r, r * 0.7f, r), 0.1f, y => Alpha(Nu(feu, 0.8f), 0.35f)); }
        m.Coeur = V(0, 0, 0);
    }

    // ---------- Monolithe ----------

    static void Monolithe(ModeleMystere m, Random rng)
    {
        int type = rng.Next(3); float h = rng.R(20, 29);
        var noir = rng.Un(C(0.075f, 0.082f, 0.10f, 0.6f), C(0.095f, 0.08f, 0.095f, 0.6f), C(0.065f, 0.088f, 0.088f, 0.6f));
        Color Poli(Vector3 p, Vector3 n) { var c = Nu(noir, rng.R(0.94f, 1.08f) * (0.9f + 0.4f * Mathf.Max(n.Y, 0))); return Fondu(c, Alpha(Nu(Terre, 0.9f), 1), 0.75f * Lisse(1.6f, -0.2f, p.Y + 0.8f * Bruit3(p * 0.8f, 3))); }
        var feu = Alpha(Fil, 0f);
        // Une écriture serrée : aucun signe répété de suite, certains éteints.
        var eteint = C(0.045f, 0.075f, 0.08f, 1); int der = -1;
        int Suivant() { int k = rng.Next(8); if (k == der) k = (k + 3) % 8; return der = k; }
        Color Encre(bool allume) => allume ? Alpha(Fil, rng.R(0f, 0.35f)) : eteint;
        void Colonne2(int de, int a, float x, float y0, float y1, float t)
        {
            // Une colonne de signes, sur les deux faces.
            foreach (int s in new[] { 1, -1 })
                for (float y = y0; y < y1; y += t * 1.3f) if (!rng.Oui(0.10f)) Signe(m, de, a, Suivant(), V(x, y, s * 12), V(0, 0, -s), Vector3.Up, t, Encre(rng.Oui(0.62f)), 0.075f);
        }
        if (type == 0)
        {
            var v = new Volume { Fond = -3 }; float w = h * 0.105f, d = h * 0.036f;
            v.Boite(V(0, h * 0.5f - 1.5f, 0), V(w, h * 0.5f + 1.5f, d), 0.04f);
            v.Tranche(V(0, h * 0.93f, 0), V(0.75f, 1, 0.1f)).Tranche(V(-w * 0.55f, h * 0.90f, 0), V(-0.9f, 0.8f, -0.25f)).Tranche(V(w, h * 0.55f, d), V(1, 0.12f, 1.2f)).Tranche(V(-w, h * 0.25f, -d), V(-1, -0.1f, -1));
            v.Taille(0.40f, 260).Verse(m.Solide, Poli); int a = m.Solide.V.Count;
            // La suture, de la terre à la cassure.
            foreach (int s in new[] { 1, -1 })
            {
                var p = V(w * 0.45f, 0.2f, s * 12);
                while (p.Y < h * 0.86f) { var q = p + V(rng.R(-0.35f, 0.35f), rng.R(1.0f, 1.6f), 0); q.X = Mathf.Clamp(q.X, w * 0.34f, w * 0.66f); Trait(m.Lueur, m.Solide, 0, a, p, q, V(0, 0, -s), 0.13f, feu); var c = (p + q) / 2; Trait(m.Lueur, m.Solide, 0, a, c - V(0.42f, -0.06f, 0), c + V(0.42f, 0.06f, 0), V(0, 0, -s), 0.10f, feu); p = q; }
            }
            Colonne2(0, a, -w * 0.66f, 2.2f, h * 0.76f, 1.15f); Colonne2(0, a, -w * 0.20f, 2.6f, h * 0.80f, 1.15f);
            m.Coeur = V(0, 0, 3.6f);
        }
        else if (type == 1)
        {
            foreach (int s in new[] { -1, 1 })
            {
                float hs = s > 0 ? h : h * rng.R(0.74f, 0.92f); int de = m.Solide.V.Count; var b = new Basis(Vector3.Back, -s * 0.035f); float w = h * 0.055f;
                var v = new Volume { Fond = -3 }; v.Boite(V(s * (1.7f + w), hs * 0.5f - 1.5f, 0), V(w, hs * 0.5f + 1.5f, h * 0.075f), 0.04f, b: b);
                v.Tranche(V(s * (1.7f + w), hs * 0.93f, 0), V(s * 1.0f, 1, 0.2f)).Tranche(V(s * (1.7f + 2 * w), hs * 0.45f, h * 0.07f), V(s, 0.15f, 0.9f)).Tranche(V(s * (1.7f + 2 * w), hs * 0.75f, -h * 0.07f), V(s, 0.1f, -0.9f));
                v.Taille(0.40f, 220).Verse(m.Solide, Poli); int a = m.Solide.V.Count;
                // Les signes sont sur les faces qui se regardent.
                for (float y = 1.7f; y < hs * 0.86f; y += 1.6f) foreach (int c in new[] { -1, 1 }) if (!rng.Oui(0.1f)) Signe(m, de, a, Suivant(), V(0, y, c * h * 0.032f), V(s, 0, 0), Vector3.Up, 1.25f, Encre(rng.Oui(0.62f)), 0.08f);
            }
            // Le fil tendu entre les deux moitiés.
            float yb = h * 0.62f; Tube(m.Lueur, rng, new[] { V(-1.5f, yb, 0), V(0, yb - 0.5f, 0.1f), V(1.6f, yb + 0.2f, 0) }, new[] { 0.07f, 0.05f, 0.07f }, 4, feu);
            for (int i = 0; i < 9; i++) { float y = Mathf.Lerp(3.4f, h * 0.95f, i / 8f), r = rng.R(0.16f, 0.42f); Bloc(m.Lueur, rng, new Transform3D(new Basis(rng.Dir(), 1), V(rng.R(-0.4f, 0.4f), y, rng.R(-0.6f, 0.6f))), V(r * 0.6f, r * 1.6f, r * 0.6f), (_, _) => Alpha(Nu(Fil, rng.R(0.7f, 1.05f)), 0.05f), 9); }
            m.Coeur = V(0, 0, 0);
        }
        else
        {
            var v = new Volume { Fond = -3 }; float w = h * 0.15f, d = h * 0.04f, yo = h * 0.70f, r = h * 0.095f;
            v.Boite(V(0, h * 0.5f - 1.5f, 0), V(w, h * 0.5f + 1.5f, d), 0.04f).Capsule(V(0, yo, -9), V(0, yo, 9), r, r, 0.05f, creuse: true);
            v.Tranche(V(w * 0.3f, h * 0.965f, 0), V(0.55f, 1, 0)).Tranche(V(-w, h * 0.80f, 0), V(-1, 0.45f, 0.1f)).Tranche(V(w, h * 0.32f, d), V(1, 0.05f, 1)).Tranche(V(-w, h * 0.12f, 0), V(-1, -0.22f, 0));
            v.Taille(0.40f, 480).Verse(m.Solide, Poli, m.Lueur, (p, n) => Mathf.Abs(new Vector2(p.X, p.Y - yo).Length() - r) < 0.12f && Mathf.Abs(n.Z) < 0.4f ? Alpha(Nu(Fil, 0.8f), 0.25f) : null); int a = m.Solide.V.Count;
            foreach (int s in new[] { 1, -1 })
            {
                for (int i = 0; i < 14; i++) { float t = i * Mathf.Tau / 14; var q = V(Mathf.Cos(t), Mathf.Sin(t), 0); var c = V(0, yo, s * 12); Trait(m.Lueur, m.Solide, 0, a, c + q * (r + 0.35f), c + q * (r + (i % 2 == 0 ? 1.15f : 0.75f)), V(0, 0, -s), 0.11f, feu); }
                Trait(m.Lueur, m.Solide, 0, a, V(0, 0.2f, s * 12), V(0, yo - r - 0.5f, s * 12), V(0, 0, -s), 0.12f, feu);
                foreach (float x in new[] { -0.68f, -0.32f, 0.32f, 0.68f }) for (float y = 2.2f; y < yo - r - 1.6f; y += 1.62f) if (!rng.Oui(0.12f)) Signe(m, 0, a, Suivant(), V(x * w, y, s * 12), V(0, 0, -s), Vector3.Up, 1.12f, Encre(rng.Oui(0.62f)), 0.075f);
            }
            // L'éclat qui flotte dans l'anneau.
            Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), 0.3f), V(0, yo, 0)), V(r * 0.30f, r * 0.55f, r * 0.24f), Poli, 12);
            Masse(m.Lueur, rng, V(0, yo, 0), V(r * 0.36f, r * 0.12f, r * 0.30f), 0.1f, _ => feu);
            m.Coeur = V(0, 0, 3.8f);
        }
        // Éclats de la cime, restés en l'air.
        for (int i = 0; i < 9; i++)
        {
            float a = rng.R(0, 6.28f), y = h * rng.R(0.90f, 1.0f) + i * 0.62f, t = rng.R(0.35f, 1.0f) * (1 - i * 0.07f); var p = Rond(a, rng.R(0.6f, 2.8f), y); p.Z *= 0.6f;
            Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 3)), p), V(t * 0.6f, t, t * 0.42f), Poli, 9);
            if (i % 2 == 0) Masse(m.Lueur, rng, p + V(0, -t * 0.55f, 0), V(t * 0.3f, t * 0.18f, t * 0.3f), 0.1f, _ => Alpha(Fil, 0.1f));
        }
        // Le sol soulevé, puis les agenouillés.
        var roche = Pierre(rng, C(0.36f, 0.35f, 0.345f), Mousse, 0.4f, 0.6f);
        for (int i = 0; i < 12; i++)
        {
            float a = (i + 0.5f) * Mathf.Tau / 12; if (Mathf.Abs(Mathf.Cos(a)) < 0.5f) continue;
            Dalle(m.Solide, rng, new Transform3D(Vers(a) * new Basis(Vector3.Right, -rng.R(0.2f, 0.6f)), Rond(a, h * 0.145f + rng.R(0.6f, 1.8f), rng.R(0.15f, 0.6f))), rng.R(0.9f, 1.5f), rng.R(1.0f, 1.7f), 2.6f, roche, 6);
        }
        int nk = rng.Next(9, 14);
        for (int i = 0; i < nk; i++)
        {
            float cote = i % 2 == 0 ? 1 : -1, a = Mathf.Pi * 0.5f * cote + ((i / 2) - (nk / 2 - 1) * 0.5f) * 0.42f + rng.R(-0.05f, 0.05f), t = rng.R(1.7f, 3.0f);
            if (Mathf.Abs(Mathf.Cos(a)) < 0.12f && cote > 0) continue;
            var l = Dressee(rng, 0, t, Nu(C(0.38f, 0.37f, 0.36f), rng.R(0.85f, 1.1f)), -1, 130, 0.45f);
            Verse(m, l, new Transform3D(Vers(a + Mathf.Pi) * new Basis(Vector3.Right, rng.R(0.05f, 0.24f)), Rond(a, h * 0.38f + rng.R(-0.6f, 1.6f))));
        }
    }

    // ---------- Nid ----------

    /// <summary>Œuf de hauteur h posé en p. Éclos : coque ouverte à bord déchiré, vide dedans.</summary>
    static void Oeuf(ModeleMystere m, Random rng, Transform3D t, float h, Color coque, Color tache, Color feu, bool eclos)
    {
        const int k = 12, nj = 9; var f = new Facettes(); int g = rng.Next(9999); float rmax = h * 0.36f, coupe = eclos ? rng.R(0.48f, 0.66f) : 2;
        var gr = new Vector3[nj + 1, k]; var de = new Vector3[nj + 1, k];
        float Dent(int i) => coupe + (i % 2 == 0 ? 0.09f : -0.07f) * (0.6f + 0.8f * Bruit.Alea(i, 1, g));
        for (int j = 0; j <= nj; j++) for (int i = 0; i < k; i++)
        {
            float s = Mathf.Min(j / (float)nj, Dent(i)), an = s * Mathf.Pi, a = (i + (j % 2) * 0.5f) * Mathf.Tau / k, r = Mathf.Sin(an) * rmax * (1 - 0.20f * (1 - Mathf.Cos(an)) * 0.5f + 0.06f) * (1 + 0.02f * Bruit.Alea(i, j, g));
            gr[j, i] = V(Mathf.Cos(a) * r, (1 - Mathf.Cos(an)) * h * 0.5f, Mathf.Sin(a) * r); de[j, i] = (gr[j, i] - V(0, h * 0.5f, 0)) * 0.93f + V(0, h * 0.5f, 0);
        }
        var c = V(0, h * 0.5f, 0);
        for (int j = 0; j < nj; j++) for (int i = 0; i < k; i++)
        {
            int i1 = (i + 1) % k; Vector3 a = gr[j, i], b = gr[j, i1], d = gr[j + 1, i], e = gr[j + 1, i1];
            void T(Vector3 u, Vector3 v, Vector3 w)
            {
                var p = (u + v + w) / 3f; float n = Bruit3(p * 2.6f / h, g), s = p.Y / h;
                var q = Nu(Fondu(coque, tache, Lisse(0.12f, 0.22f, n + 0.12f)), rng.R(0.92f, 1.06f) * Mathf.Lerp(0.72f, 1.08f, s)); q.A = 0.72f;
                f.TriDehors(u, v, w, c, q);
            }
            if (j % 2 == 0) { T(a, b, d); T(b, e, d); } else { T(a, d, e); T(a, b, e); }
            if (!eclos) continue;
            Vector3 a2 = de[j, i], b2 = de[j, i1], d2 = de[j + 1, i], e2 = de[j + 1, i1]; var fo = Nu(coque, Mathf.Lerp(0.18f, 0.55f, j / (float)nj)); var vers = c + V(0, h * 3, 0);
            void I(Vector3 u, Vector3 v, Vector3 w) { var n = (w - u).Cross(v - u); if (n.LengthSquared() < 1e-10f) return; var p = (u + v + w) / 3f; if (n.Dot(c - p) < 0) (v, w) = (w, v); f.Tri(u, v, w, fo); }
            if (j % 2 == 0) { I(a2, b2, d2); I(b2, e2, d2); } else { I(a2, d2, e2); I(a2, b2, e2); }
        }
        if (eclos)
            for (int i = 0; i < k; i++)
            {
                // Lèvre de la cassure.
                int i1 = (i + 1) % k; Vector3 a = gr[nj, i], b = gr[nj, i1], a2 = de[nj, i], b2 = de[nj, i1]; var l = Nu(coque, 1.2f);
                f.TriDehors(a, b, b2, c, l); f.TriDehors(a, b2, a2, c, l);
            }
        // La lumière de dedans passe où la coque est mince.
        if (!eclos) { var l = new Facettes(); Veines(l, f, 0, f.V.Count, p => Bruit3(p * 2.3f / h, g + 9), 0.026f * h, p => p.Y < h * 0.9f ? Alpha(feu, 0.05f) : null, 0.012f); m.Lueur.Ajoute(l, t); }
        m.Solide.Ajoute(f, t);
    }

    static void Nid(ModeleMystere m, Random rng)
    {
        float r = rng.R(7.2f, 8.4f), ouv = rng.R(0, Mathf.Tau); const float baie = 0.42f;   // demi-angle de l'entrée
        var (bois, coque, tache, feu) = rng.Un(
            (C(0.33f, 0.27f, 0.21f), C(0.74f, 0.71f, 0.60f), C(0.36f, 0.30f, 0.24f), C(1f, 0.52f, 0.16f, 0)),
            (C(0.27f, 0.245f, 0.235f), C(0.44f, 0.58f, 0.56f), C(0.18f, 0.27f, 0.30f), C(0.35f, 1f, 0.72f, 0)),
            (C(0.40f, 0.35f, 0.29f), C(0.62f, 0.42f, 0.36f), C(0.30f, 0.15f, 0.16f), C(1f, 0.36f, 0.24f, 0)));
        float Libre(float a) => Mathf.Abs(Mathf.Wrap(a - ouv, -Mathf.Pi, Mathf.Pi));
        var ter = Terreux(rng.Next(9999)); Color Sec(Vector3 p, Vector3 n, Color c) => Nu(c, (0.78f + 0.3f * Mathf.Max(n.Y, 0)) * Mathf.Lerp(0.55f, 1, Lisse(-0.4f, 1.6f, p.Y)));
        // Bourrelet de terre sous le tressage.
        const int kb = 30; (float r, float y)[] prof = { (-1.7f, -0.6f), (-0.9f, 1.0f), (0.1f, 2.0f), (1.2f, 1.1f), (2.5f, -2.2f) }; var av = new Vector3[prof.Length];
        for (int i = 0; i <= kb; i++)
        {
            float a = ouv + baie + i * (Mathf.Tau - 2 * baie) / kb, bout = Lisse(0, 0.12f, Mathf.Min(i, kb - i) / (float)kb); var ac = new Vector3[prof.Length]; var hr = new Random(i * 31 + 7);
            for (int j = 0; j < prof.Length; j++) ac[j] = Rond(a, r + prof[j].r + hr.R(-0.2f, 0.2f), prof[j].y > 0 ? prof[j].y * Mathf.Lerp(0.15f, 1f, bout) + hr.R(-0.2f, 0.2f) : prof[j].y);
            if (i > 0) for (int j = 0; j < prof.Length - 1; j++) { var de = Rond(a, r, -2); var c = Nu(Fondu(C(0.27f, 0.215f, 0.16f), Terre, 0.35f), rng.R(0.75f, 1.1f)); m.Solide.TriDehors(av[j], ac[j], ac[j + 1], de, c); m.Solide.TriDehors(av[j], ac[j + 1], av[j + 1], de, c); }
            av = ac;
        }
        // Litière : le fond du nid, qui descend en pente douce vers l'entrée.
        {
            const int kl = 20; float[] rl = { 0, 2.4f, 4.6f, r - 1.2f, r + 0.6f }; var pr = new Vector3[kl];
            for (int j = 1; j < rl.Length; j++)
            {
                var ac = new Vector3[kl];
                for (int i = 0; i < kl; i++) { float a = (i + (j % 2) * 0.5f) * Mathf.Tau / kl; ac[i] = Rond(a, rl[j] * rng.R(0.95f, 1.05f), j == rl.Length - 1 ? -0.9f : 0.26f + rng.R(-0.05f, 0.06f) - 0.004f * rl[j] * rl[j]); }
                for (int i = 0; i < kl; i++)
                {
                    int i1 = (i + 1) % kl; var bas = V(0, -30, 0); Color K() => Nu(Fondu(bois, Terre, 0.35f), rng.R(0.62f, 1.05f));
                    if (j == 1) { m.Solide.TriDehors(V(0, 0.3f, 0), ac[i], ac[i1], bas, K()); continue; }
                    if (j % 2 == 1) { m.Solide.TriDehors(pr[i], pr[i1], ac[i], bas, K()); m.Solide.TriDehors(pr[i1], ac[i1], ac[i], bas, K()); } else { m.Solide.TriDehors(pr[i], ac[i], ac[i1], bas, K()); m.Solide.TriDehors(pr[i], pr[i1], ac[i1], bas, K()); }
                }
                pr = ac;
            }
        }
        // Tressage : branches et os longs, passés dessus dessous.
        for (int i = 0; i < 190; i++)
        {
            float a = rng.R(0, 6.28f), lon = rng.R(0.35f, 0.85f) * (rng.Oui(0.5f) ? 1 : -1), y0 = i % 3 == 1 ? rng.R(-0.3f, 1.3f) : rng.R(0f, 2.5f), y1 = y0 + rng.R(-0.9f, 1.4f), de0 = i % 3 == 1 ? -1.5f * (1 - y0 / 2.6f) : i % 3 == 2 ? 1.4f * (1 - Mathf.Abs(y0 - 0.2f) / 2.5f) : 0, e0 = rng.R(-0.7f, 1.0f) - de0, e1 = rng.R(-0.5f, 1.2f) - de0, ep = rng.R(0.09f, 0.21f);
            if (Libre(a) < baie + 0.03f || Libre(a + lon) < baie + 0.03f || Libre(a + lon * 0.5f) < baie + 0.05f) continue;
            var p = new Vector3[5];
            for (int j = 0; j < 5; j++) { float t = j / 4f; p[j] = Rond(a + lon * t, r + Mathf.Lerp(e0, e1, t) + 0.45f * Mathf.Sin(t * 6.3f + i), Mathf.Max(Mathf.Lerp(y0, y1, t) + 0.25f * Mathf.Sin(t * 5 + i * 2), -0.3f)); }
            bool blanc = rng.Oui(0.12f);
            Tube(m.Solide, rng, p, Rayons(5, t => ep * (t > 0.99f ? 0.15f : 1.1f - t * 0.6f)), blanc ? 5 : 4, Nu(blanc ? OsPale : bois, rng.R(0.75f, 1.2f)), 0.15f, Sec);
        }
        // Grands crocs plantés autour, comme une main refermée.
        int nc = rng.Next(6, 9); bool cornes = rng.Oui(0.5f); float hc = rng.R(14f, 19f);
        for (int i = 0; i < nc; i++)
        {
            float a = ouv + baie + 0.22f + i * (Mathf.Tau - 2 * baie - 0.44f) / (nc - 1), h = hc * rng.R(0.72f, 1.05f) * (1 - 0.35f * Mathf.Abs(i / (nc - 1f) * 2 - 1)), t = rng.R(-0.15f, 0.15f);
            var c = Courbe(3, Rond(a, r + 0.9f, -2.2f), Rond(a, r + 2.9f, h * 0.28f), Rond(a + t, r + 2.7f, h * 0.65f), Rond(a + t * 2, r - 1.6f, h));
            Tube(m.Solide, rng, c, Rayons(c.Count, s => s > 0.98f ? 0 : (0.25f + h * 0.045f) * (1 - s * 0.75f) * (cornes ? 1 + 0.08f * (Mathf.RoundToInt(s * 9) % 2) : 1)), 7, Nu(cornes ? C(0.30f, 0.265f, 0.24f) : OsPale, rng.R(0.9f, 1.08f)), 0.06f, ter);
        }
        // Couche de brindilles, œufs, coquilles.
        for (int i = 0; i < 26; i++) { float a = rng.R(0, 6.28f), d = rng.R(0.5f, r - 1.6f), b = rng.R(0, 6.28f), l = rng.R(0.8f, 2.0f); var p = Rond(a, d, 0.27f); Tube(m.Feuilles, rng, new[] { p, p + Rond(b, l * 0.5f, 0.14f), p + Rond(b + 0.2f, l, 0.04f) }, new[] { 0.06f, 0.05f, 0.01f }, 3, Nu(bois, rng.R(0.9f, 1.4f))); }
        int no = rng.Next(6, 9), eclo = rng.Next(2, 4);
        for (int i = 0; i < no; i++)
        {
            bool e = i < eclo; float a = ouv + Mathf.Pi + (i - (no - 1) * 0.5f) * Mathf.Min(0.62f, 4.3f / no) + rng.R(-0.05f, 0.05f), d = r - 2.9f - (i % 2) * 1.35f, h = rng.R(1.6f, 2.5f);
            if (i == no / 2) h = 2.6f;
            e = i % 3 == 1 && eclo-- > 0;
            var b = new Basis(Vector3.Up, rng.R(0, 6)) * new Basis(Vector3.Right, rng.R(0.05f, 0.24f));
            Oeuf(m, rng, new Transform3D(b, Rond(a, d, 0.12f - 0.10f * h)), h, Nu(coque, rng.R(0.92f, 1.06f)), tache, feu, e);
            if (e)
                for (int q = 0; q < 5; q++)
                {
                    var p = Rond(a, d) - Rond(a, 1) * rng.R(0.6f, 2.0f) + Rond(rng.R(0, 6), 0.7f); float t = rng.R(0.18f, 0.42f); var bb = new Basis(rng.Dir(), rng.R(0, 0.5f)) * new Basis(Vector3.Up, rng.R(0, 6)); p.Y = 0.32f;
                    m.Solide.TriDehors(p + bb * V(-t, 0, 0), p + bb * V(t, 0, 0.1f * t), p + bb * V(0, 0.25f * t, t), p - Vector3.Up, coque); m.Solide.TriDehors(p + bb * V(-t, 0, 0), p + bb * V(t, 0, 0.1f * t), p + bb * V(0.1f * t, 0.2f * t, -t), p - Vector3.Up, Nu(coque, 0.85f));
                }
        }
        // Plumes de la mère, fichées dans le rebord : aucune aile connue n'en porte de pareilles.
        int np = rng.Next(3, 5);
        for (int i = 0; i < np; i++)
        {
            float a = ouv + Mathf.Pi * (0.45f + 1.1f * i / (np - 1f)) + rng.R(-0.15f, 0.15f), l = rng.R(4.2f, 6.2f); var p = Rond(a, r + 0.6f, 1.2f); var d = (Rond(a, 0.45f, 1) + rng.Dir() * 0.2f).Normalized(); var x = d.Cross(Rond(a, 1)).Normalized();
            var c1 = Nu(feu, 0.42f); c1.A = 1; var c2 = Nu(bois, 0.75f); Vector3 A(float s) => p + d * l * s + Rond(a, 1) * s * s * l * 0.16f;
            Tube(m.Feuilles, rng, new[] { A(0), A(0.5f), A(1) }, new[] { 0.07f, 0.05f, 0.01f }, 4, Nu(OsPale, 0.9f));
            const int nb = 9;
            for (int s = 0; s < nb; s++) foreach (int k in new[] { -1, 1 })
            {
                float t0 = 0.2f + 0.78f * s / nb, t1 = t0 + 0.8f / nb, w = l * 0.13f * Mathf.Sin(Mathf.Pi * Mathf.Pow((s + 0.6f) / nb, 0.8f)) * rng.R(0.85f, 1.1f); var c = Fondu(c2, c1, Lisse(0.45f, 0.85f, t0)); c = Nu(c, rng.R(0.85f, 1.15f));
                Vector3 u = A(t0), v = A(t1), w1 = A(t0 + 0.13f) + x * k * w, w2 = A(t0 + 0.05f) + x * k * w; m.Feuilles.Tri(u, v, w1, c); m.Feuilles.Tri(u, w1, w2, Nu(c, 0.88f));
            }
        }
        m.Coeur = V(0, 0.3f, 0);
    }

    // ---------- Météore ----------

    static void Meteore(ModeleMystere m, Random rng)
    {
        var (feu, verre) = rng.Un((C(1f, 0.42f, 0.10f, 0), C(0.13f, 0.10f, 0.10f, 0.15f)), (C(0.72f, 0.34f, 1f, 0), C(0.15f, 0.11f, 0.20f, 0.15f)), (C(0.62f, 1f, 0.22f, 0), C(0.10f, 0.13f, 0.11f, 0.15f)));
        int type = rng.Next(2), g = rng.Next(9999); float e = rng.R(0.92f, 1.15f);
        // Bourrelet du cratère, ouvert vers +Z.
        const int k = 40; (float r, float y)[] prof = { (6.4f, -2.2f), (7.6f, 0.35f), (9.2f, 2.3f), (10.4f, 2.6f), (12.2f, 1.2f), (15.5f, -2.2f) };
        var gr = new Vector3[prof.Length, k];
        for (int i = 0; i < k; i++)
        {
            float a = i * Mathf.Tau / k, ouvre = Lisse(0.30f, 0.62f, Mathf.Abs(Mathf.Wrap(a - Mathf.Pi / 2, -Mathf.Pi, Mathf.Pi))), dent = 1 + 0.45f * Bruit.Perlin(a * 2.2f, 3, g) + rng.R(-0.12f, 0.12f);
            for (int j = 0; j < prof.Length; j++) gr[j, i] = Rond(a + rng.R(-0.04f, 0.04f), e * prof[j].r * rng.R(0.96f, 1.04f), prof[j].y > 0 ? Mathf.Lerp(-0.4f, prof[j].y * dent * e, ouvre) : prof[j].y);
        }
        var terre = Nu(Terre, 0.9f); var brule = C(0.085f, 0.075f, 0.075f);
        for (int j = 0; j < prof.Length - 1; j++) for (int i = 0; i < k; i++)
        {
            int i1 = (i + 1) % k; Vector3 a = gr[j, i], b = gr[j, i1], c = gr[j + 1, i], d = gr[j + 1, i1], de = Rond((i + 0.5f) * Mathf.Tau / k, 10.5f * e, -6); var q = Fondu(brule, terre, j / 4f);
            m.Solide.TriDehors(a, b, c, de, Nu(q, rng.R(0.8f, 1.15f))); m.Solide.TriDehors(b, d, c, de, Nu(q, rng.R(0.8f, 1.15f)));
        }
        // Plaques de sol retroussées, en couronne.
        var roche = Pierre(rng, C(0.33f, 0.29f, 0.26f), brule, 0.5f, 1.2f);
        for (int i = 0; i < 22; i++)
        {
            float a = Mathf.Pi / 2 + 0.62f + i * (Mathf.Tau - 1.24f) / 21 + rng.R(-0.05f, 0.05f), t = rng.R(0.8f, 1.9f);
            Dalle(m.Solide, rng, new Transform3D(Vers(a) * new Basis(Vector3.Right, -rng.R(0.5f, 1.15f)) * new Basis(Vector3.Up, rng.R(-0.4f, 0.4f)), Rond(a, e * rng.R(8.8f, 11.2f), e * rng.R(2.0f, 3.2f))), t * 0.85f, t * 1.35f, t * 0.7f, roche, 6);
        }
        // Le corps tombé : croûte noire, veines de feu.
        var noir = C(0.12f, 0.105f, 0.105f, 0.8f); float R0 = 4.7f * e; var ce = V(0, R0 * 0.72f, -0.6f);
        Color Croute(Vector3 p, Vector3 n) => Nu(noir, rng.R(0.75f, 1.25f) * (0.85f + 0.45f * Mathf.Max(n.Y, 0)));
        for (int s = type == 0 ? 0 : -1; s <= 1; s += type == 0 ? 2 : 2)
        {
            var v = new Volume { Graine = g + s, Relief = 0.75f, Frequence = 0.42f, Fond = -2.8f };
            var ecart = type == 0 ? Vector3.Zero : V(s * 1.65f, s * 0.35f, 0); var c = ce + ecart;
            v.Ellipse(c, V(1.05f, 0.95f, 0.92f) * R0, 0.5f).Ellipse(c + V(-0.45f, 0.30f, -0.35f) * R0, V(0.66f, 0.62f, 0.7f) * R0, 0.8f).Ellipse(c + V(0.55f, -0.2f, 0.1f) * R0, V(0.62f, 0.7f, 0.66f) * R0, 0.8f);
            if (type == 1) v.Tranche(c, V(-s, -s * 0.12f, rng.R(-0.1f, 0.1f)));
            // La croûte est creuse : quelque chose y était logé.
            var cav = c + (type == 0 ? V(0, -0.12f, 0.62f) * R0 : Vector3.Zero); var rc = (type == 0 ? V(0.50f, 0.56f, 0.62f) : V(0.50f, 0.52f, 0.56f)) * R0; v.Ellipse(cav, rc, 0.35f, creuse: true);
            var creux = new Volume { Fond = -99 }; creux.Ellipse(cav, rc, 0.01f);
            int dv = m.Solide.V.Count;
            v.Taille(0.42f, type == 0 ? 2100 : 1250).Verse(m.Solide, (p, n) => creux.D(p) < 0.35f ? Nu(noir, rng.R(0.5f, 0.8f)) : Croute(p, n), m.Lueur, (p, n) =>
            {
                return creux.D(p) < 0.30f ? Alpha(Nu(feu, 0.62f + 0.25f * Bruit3(p * 0.8f, g + 20)), Mathf.Clamp(0.25f + 0.5f * Bruit3(p * 0.7f, g + 21), 0.1f, 0.75f)) : null;
            });
            Veines(m.Lueur, m.Solide, dv, m.Solide.V.Count, p => Bruit3(p * 0.36f, g + 20), 0.15f, p => Bruit3(p * 0.3f, g + 50) > -0.35f ? feu : null);
            Veines(m.Lueur, m.Solide, dv, m.Solide.V.Count, p => Bruit3(p * 0.62f, g + 25), 0.07f, p => Bruit3(p * 0.3f, g + 50) > -0.1f ? Alpha(feu, 0.2f) : null);
            if (type == 1 && s > 0) continue;
            // L'occupant : lové, inachevé.
            var o = type == 0 ? cav + V(0, -0.12f * R0, -0.05f * R0) : ce + V(0, -0.30f * R0, 0); float t = R0 * 0.30f;
            var em = new Volume { Graine = g + 40, Relief = 0.03f, Frequence = 1.5f, Fond = -2 };
            em.Ellipse(o, V(1.0f, 0.85f, 0.85f) * t, 0.4f).Chemin(0.35f * t, 0, (o + V(0.7f, 0.3f, 0.2f) * t, 0.55f * t), (o + V(0.75f, 0.95f, 0.65f) * t, 0.42f * t), (o + V(0.1f, 1.0f, 1.0f) * t, 0.46f * t), (o + V(-0.35f, 0.55f, 1.25f) * t, 0.22f * t));
            em.Chemin(0.2f * t, 0, (o + V(-0.8f, -0.1f, 0.2f) * t, 0.4f * t), (o + V(-1.2f, -0.5f, 0.9f) * t, 0.22f * t), (o + V(-0.3f, -0.6f, 1.3f) * t, 0.10f * t)).Chemin(0.2f * t, 0, (o + V(0.5f, -0.2f, 0.7f) * t, 0.3f * t), (o + V(0.3f, -0.7f, 1.25f) * t, 0.16f * t));
            int de2 = m.Solide.V.Count; em.Taille(0.11f * t, 620).Verse(m.Solide, (p, n) => Nu(C(0.17f, 0.125f, 0.12f, 0.45f), rng.R(0.85f, 1.15f)));
            Veines(m.Lueur, m.Solide, de2, m.Solide.V.Count, p => Bruit3(p * 1.5f / t, g + 60), 0.035f * t, p => p.Z < o.Z + 0.25f * t || p.Y < o.Y ? Alpha(feu, 0.1f) : null);
        }
        // Aiguilles de verre jaillies à l'impact.
        int na = rng.Next(13, 18);
        for (int i = 0; i < na; i++)
        {
            float a = i * 2.39996f, inc = rng.R(0.15f, 1.15f), l = R0 * rng.R(0.55f, 1.25f) * (1.25f - inc * 0.5f); var d = V(Mathf.Cos(a) * Mathf.Sin(inc), Mathf.Cos(inc), Mathf.Sin(a) * Mathf.Sin(inc) - 0.25f).Normalized();
            var o = ce + d * R0 * 0.72f + (type == 1 ? V(d.X > 0 ? 1.65f : -1.65f, 0, 0) : Vector3.Zero);
            Cristal(m.Solide, rng, o, d, l, l * 0.085f, Nu(verre, 1.5f), i % 3 == 0 ? m.Lueur : null, Alpha(feu, 0.1f));
        }
        // La chute, restée en l'air : des éclats figés le long de la trajectoire.
        var fuite = V(rng.R(-0.5f, 0.5f), 1, -rng.R(0.45f, 0.8f)).Normalized(); int nf = 22; float lf = rng.R(26f, 34f);
        for (int i = 0; i < nf; i++)
        {
            float t = i / (nf - 1f), q = Mathf.Lerp(1.0f, 0.28f, t) * rng.R(0.6f, 1.25f); var p = ce + fuite * (R0 * 1.55f + lf * Mathf.Pow(t, 1.2f)) + rng.Dir() * Mathf.Lerp(1.7f, 0.4f, t); var x = fuite.Cross(rng.Dir()).Normalized();
            Bloc(m.Solide, rng, new Transform3D(new Basis(x, fuite, x.Cross(fuite)), p), V(q * 0.42f, q * 1.15f, q * 0.42f), Croute, 9);
            if (i % 2 == 0) Masse(m.Lueur, rng, p - fuite * q * 1.1f, V(q * 0.32f, q * 0.32f, q * 0.32f), 0.15f, _ => Alpha(feu, 0.05f));
        }
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Pi / 2 + rng.R(0.5f, 5.7f), d = rng.R(5.6f, 8f) * e, t = rng.R(0.3f, 0.9f); var p = Rond(a, d, 0.1f);
            if (i % 3 == 0) Cristal(m.Solide, rng, p - Vector3.Up * 0.5f, Rond(a, 0.5f, 1), t * 3.2f, t * 0.32f, Nu(verre, 1.5f)); else Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 6)), p), V(t, t * 0.8f, t * 0.7f), Croute, 10);
        }
        m.Coeur = type == 0 ? V(0, 0, R0 * 1.35f) : V(0, 0, R0 * 1.25f);
    }

    // ---------- Arche ----------

    static void Arche(ModeleMystere m, Random rng)
    {
        int type = rng.Next(3), g = rng.Next(9999);
        if (type == 0)
        {
            // Pont de roche à strates, recousu là où il a cédé.
            float l = rng.R(9.5f, 12f), h = rng.R(15f, 20f); var col = rng.Un(C(0.50f, 0.36f, 0.28f), C(0.43f, 0.41f, 0.39f), C(0.36f, 0.37f, 0.40f)); var col2 = Fondu(col, C(0.72f, 0.60f, 0.46f), 0.4f);
            var v = new Volume { Graine = g, Relief = 0.42f, Frequence = 0.34f, Fond = -2.8f }; float gite = rng.R(-0.22f, 0.22f);
            Vector3 P(float t) { float a = Mathf.Pi * t; return V(-Mathf.Cos(a) * l, Mathf.Pow(Mathf.Max(Mathf.Sin(a), 0), 0.72f) * h - 2.4f + 1.5f * gite * Mathf.Cos(a), Mathf.Sin(a * 2 + g) * 0.9f); }
            float Strate(Vector3 p) => p.Y * 2.3f + p.X * 0.35f + 2.4f * Bruit3(p * 0.16f, g + 2);
            float Banc(float u) { u -= Mathf.Floor(u); return u < 0.8f ? -u * 0.5f : Mathf.Lerp(-0.4f, 1f, (u - 0.8f) / 0.1f > 1 ? 2 - (u - 0.8f) / 0.1f : (u - 0.8f) / 0.1f); }   // replat, puis joint creusé
            const int n = 11; float Ra(float t) => Mathf.Lerp(3.0f, 1.55f, Mathf.Pow(Mathf.Max(Mathf.Sin(Mathf.Pi * t), 0), 0.8f)) * (1 + 0.35f * gite * (t - 0.5f));
            for (int i = 0; i < n; i++) v.Capsule(P(i / (float)n), P((i + 1) / (float)n), Ra(i / (float)n) * 0.72f, Ra((i + 1) / (float)n) * 0.72f, 1.0f);
            for (int i = 0; i <= 15; i++)
            {
                // Bancs de roche : à plat dans les piles, couchés le long de la voûte.
                float t = i / 15f, q = Ra(t); var d = (P(t + 0.02f) - P(t - 0.02f)).Normalized(); float couche = Lisse(0.35f, 0.9f, Mathf.Abs(d.X)); var axe = V(0, 1, 0).Lerp(V(-d.Y * Mathf.Sign(d.X), Mathf.Abs(d.X), 0), couche).Normalized();
                var x = V(axe.Y, -axe.X, 0); var b = new Basis(x, axe, V(0, 0, 1)) * new Basis(Vector3.Up, rng.R(-0.45f, 0.45f) * (1 - couche * 0.6f));
                v.Boite(P(t) + V(rng.R(-0.35f, 0.35f), 0, rng.R(-0.45f, 0.45f)), V(q * rng.R(0.95f, 1.22f) + couche * 0.7f, q * rng.R(0.42f, 0.62f), q * rng.R(0.85f, 1.15f)), 0.25f, 0.35f, 0, b);
            }
            float sc = rng.Oui(0.5f) ? 1 : -1; v.Ellipse(V(sc * (l + 2.6f), 1.0f, 0.8f), V(3.0f, rng.R(3.5f, 5.5f), 2.6f), 1.2f).Ellipse(V(-sc * (l + 1.2f), 0, -1.6f), V(2.6f, 3.2f, 2.4f), 1.4f);
            v.Retouche = (p, d) => Mathf.Abs(d) > 1.6f ? d : d + 0.17f * Banc(Strate(p) * 0.36f) + 0.14f * Banc(Strate(p) * 0.13f + 0.3f);
            var pi = Pierre(rng, col, Mousse, 0.75f, 3f); var pi2 = Pierre(rng, col2, Mousse, 0.75f, 3f);
            v.Taille(0.42f, 3600).Verse(m.Solide, (p, q) => Mathf.PosMod(Strate(p) * 0.13f + 0.3f, 1) < 0.42f ? pi2(p, q) : pi(p, q)); int fin = m.Solide.V.Count;
            float ts = rng.Un(0.36f, 0.62f); Couture(m, 0, fin, P(ts), P(ts + 0.04f) - P(ts), 5, Fil, 0.20f, 20, croix: 6);
            // Clef de voûte : l'œil regarde qui passe.
            Signe(m, 0, fin, Oeil, P(0.5f) + V(0, 0.1f, 9), V(0, 0, -1), Vector3.Up, 2.3f, Fil, 0.17f); Signe(m, 0, fin, Oeil, P(0.5f) + V(0, 0.1f, -9), V(0, 0, 1), Vector3.Up, 2.3f, Fil, 0.17f);
            var vert = rng.Un(C(0.28f, 0.36f, 0.15f), C(0.38f, 0.35f, 0.17f));
            for (int i = 0; i < 15; i++)
            {
                float t = rng.R(0.22f, 0.78f); var p = P(t) + V(0, -Ra(t) * 0.2f, rng.Un(-1f, 1f) * Ra(t) * 0.95f); float lo = rng.R(0.2f, 0.55f) * p.Y; var bas = p + V(rng.R(-0.4f, 0.4f), -lo, rng.R(-0.2f, 0.2f));
                Tube(m.Feuilles, rng, new[] { p, p.Lerp(bas, 0.5f) + rng.Dir() * 0.2f, bas }, new[] { 0.06f, 0.05f, 0.02f }, 3, Nu(vert, 0.7f));
                for (int q = 0; q < 6; q++) { var d = (rng.Dir() + Vector3.Down * 0.7f).Normalized(); m.Feuilles.Feuille(p.Lerp(bas, (q + 0.6f) / 6f), d, d.Cross(rng.Dir()).Normalized(), rng.R(0.4f, 0.75f), rng.R(0.22f, 0.36f), Nu(vert, rng.R(0.8f, 1.2f))); }
            }
            for (int i = 0; i < 5; i++) { float t = rng.R(0.25f, 0.75f), r = rng.R(0.8f, 1.6f); Houppe(m.Feuilles, rng, P(t) + V(0, Ra(t) + r * 0.1f, rng.R(-0.6f, 0.6f)), V(r * 1.3f, r * 0.6f, r), Nu(vert, rng.R(0.9f, 1.1f))); }
            Eboulis(m, rng, col, 11, l * 0.6f, l + 5, 4f);
        }
        else if (type == 1)
        {
            // Deux cornes sorties de terre, qui se cherchent sans se toucher.
            float l = rng.R(7.5f, 9f), h = rng.R(17f, 22f); var corne = rng.Un(C(0.27f, 0.235f, 0.21f), C(0.62f, 0.55f, 0.45f), C(0.20f, 0.20f, 0.23f)); var ter = Terreux(g);
            foreach (int s in new[] { -1, 1 })
            {
                float hs = h * (s > 0 ? 1 : rng.R(0.86f, 0.97f)); int de = m.Solide.V.Count;
                var c = Courbe(7, V(s * (l - 0.4f), -2.8f, 0), V(s * (l + 1.6f), hs * 0.30f, s * 0.6f), V(s * (l + 0.2f), hs * 0.68f, s * 0.9f), V(s * l * 0.42f, hs * 0.95f, s * 0.4f), V(s * 0.75f, hs * 0.93f, 0));
                Tube(m.Solide, rng, c, Rayons(c.Count, t => t > 0.99f ? 0 : Mathf.Lerp(2.1f, 0.22f, Mathf.Pow(t, 1.1f)) * (1 + 0.075f * (Mathf.RoundToInt(t * (c.Count - 1)) % 2))), 10, corne, 0.035f, (p, n, q) => ter(p, n, Fondu(q, C(0.80f, 0.74f, 0.62f), 0.7f * Lisse(hs * 0.72f, hs * 1.0f, p.Y))));
                int fin = m.Solide.V.Count;
                foreach (int j in new[] { 8, 13 }) Couture(m, de, fin, c[j], c[j + 1] - c[j], 4, Alpha(Fil, 0.05f), 0.15f, 14, croix: 6);
                for (int i = 0; i < 4; i++) Signe(m, de, fin, rng.Next(8), c[5 + i].Lerp(c[6 + i], 0.4f) + V(-s * 8, 0, 0), V(s, 0, 0), Vector3.Up, 1.5f, Alpha(Fil, 0.15f), 0.11f);
                // Bourrelet de terre soulevée au pied.
                for (int i = 0; i < 9; i++) { float a = i * Mathf.Tau / 9, t = rng.R(0.7f, 1.3f); Bloc(m.Solide, rng, new Transform3D(Vers(a) * new Basis(Vector3.Right, -0.5f), V(s * l, -0.1f, 0) + Rond(a, 2.7f)), V(t, t * 0.7f, t * 0.9f), Pierre(rng, Nu(Terre, 0.95f), Mousse, 0.6f, 1f), 11); }
            }
            var o = V(0, h * 0.92f, 0); Masse(m.Lueur, rng, o, V(0.55f, 0.8f, 0.55f), 0.18f, _ => Alpha(Nu(Fil, rng.R(0.8f, 1.1f)), 0.03f), true);
            for (int i = 0; i < 12; i++) { float a = i * 2.4f, y = -i * 0.75f; Bloc(m.Lueur, rng, new Transform3D(new Basis(rng.Dir(), 1), o + Rond(a, 0.5f + i * 0.09f, y - 0.6f)), V(0.09f, 0.2f, 0.09f) * rng.R(0.8f, 1.6f), (_, _) => Alpha(Fil, 0.05f + i * 0.03f), 7); }
        }
        else
        {
            // Anneau dressé, bâti en voussoirs : une porte sans mur.
            float r = rng.R(7f, 8.6f), ep = 1.25f, yc = r * 0.74f; int n = rng.Next(15, 19), manque = rng.Next(3, n / 2 - 1); var col = rng.Un(C(0.35f, 0.355f, 0.37f), C(0.45f, 0.39f, 0.34f), C(0.24f, 0.25f, 0.28f)); float ph = rng.R(0, 1);
            for (int i = 0; i < n; i++)
            {
                float a = (i + ph) * Mathf.Tau / n; var c = V(Mathf.Cos(a) * r, yc + Mathf.Sin(a) * r, 0); if (c.Y < -3f) continue;
                var u = V(Mathf.Cos(a), Mathf.Sin(a), 0); var t = V(-u.Y, u.X, 0); float jeu = 0, tz = rng.R(-0.035f, 0.035f); bool tombe = i == manque;
                if (c.Y > yc + r * 0.5f) { jeu = rng.R(0.05f, 0.5f); }   // en haut, les pierres flottent
                var b = new Basis(t, u, t.Cross(u)) * new Basis(Vector3.Back, tz * 2); var pos = c + u * jeu;
                if (tombe) { b = new Basis(rng.Dir(), 1.0f); pos = V(c.X * 0.55f + 4.2f * Mathf.Sign(c.X), 0.3f, 4.6f); }
                float demi = Mathf.Pi * r / n * 0.94f; int de = m.Solide.V.Count;
                var v = new Volume { Graine = g + i, Relief = 0.10f, Frequence = 0.7f, Fond = -3 }; v.Boite(pos, V(demi, ep, ep * 0.95f), 0.12f, b: b);
                if (rng.Oui(0.4f)) v.Tranche(pos + b * V(demi * 0.8f, ep * 0.8f, ep * 0.6f), b * V(1, 1, rng.R(-1, 1)));
                v.Taille(0.28f, 130).Verse(m.Solide, Pierre(rng, Nu(col, rng.R(0.9f, 1.1f)), Mousse, 0.5f)); int fin = m.Solide.V.Count;
                foreach (int s in new[] { 1, -1 }) Signe(m, de, fin, tombe ? Oeil : (i * 3 + 1) % 8, pos + b * V(0, 0, s * 6), b * V(0, 0, -s), b.Y, 1.35f, Alpha(Fil, tombe ? 0.6f : rng.R(0f, 0.25f)), 0.11f);
                // Entre les pierres, la même lumière.
                if (!tombe && i != (manque + n - 1) % n) { float a2 = a + Mathf.Pi / n; var j = V(Mathf.Cos(a2) * r, yc + Mathf.Sin(a2) * r, 0); if (j.Y > 0.3f) Bloc(m.Lueur, rng, new Transform3D(new Basis(Vector3.Back, a2), j), V(ep * 0.62f, 0.32f, ep * 0.6f), (_, _) => Alpha(Nu(Fil, 0.9f), 0.15f), 10); }
            }
            // Marches usées de part et d'autre.
            for (int i = 0; i < 12; i++) { float x = rng.R(-3.4f, 3.4f), z = (i % 2 == 0 ? 1 : -1) * rng.R(1.8f, 5.5f); Dalle(m.Solide, rng, new Transform3D(new Basis(Vector3.Up, rng.R(-0.2f, 0.2f)), V(x, 0.1f, z)), 1.1f, 0.8f, 2.2f, Pierre(rng, Nu(col, 0.85f), Mousse, 0.5f, 0.3f), 6); }
            Eboulis(m, rng, col, 8, r * 0.9f, r + 3, 2f);
        }
        m.Coeur = V(0, 0, 0);
    }

    static void Eboulis(ModeleMystere m, Random rng, Color col, int n, float r0, float r1, float libre)
    {
        var p = Pierre(rng, col, Mousse, 0.6f, 0.8f);
        for (int i = 0; i < n; i++)
        {
            float a = rng.R(0, 6.28f), d = rng.R(r0, r1), t = rng.R(0.35f, 1.25f); var o = Rond(a, d, -0.05f * t);
            if (Mathf.Abs(o.X) < libre) continue;
            Bloc(m.Solide, rng, new Transform3D(new Basis(Vector3.Up, rng.R(0, 6)) * new Basis(Vector3.Right, rng.R(-0.3f, 0.3f)), o), V(t, t * 0.8f, t * 0.8f), p, 13);
        }
    }

    // ---------- Statue ----------

    /// <summary>Colosse assis, assemblé de bêtes différentes ; il regarde vers +Z. Une partie de lui est tombée.</summary>
    static void Statue(ModeleMystere m, Random rng)
    {
        int g = rng.Next(9999), ruine = rng.Next(3), dos = rng.Next(3), museau = rng.Next(3), front = rng.Next(3); float cote = rng.Oui(0.5f) ? 1 : -1;
        var pierre = rng.Un(C(0.45f, 0.43f, 0.40f), C(0.52f, 0.44f, 0.35f), C(0.35f, 0.37f, 0.385f));
        Color[] teintes = { pierre, Fondu(pierre, C(0.34f, 0.40f, 0.31f), 0.55f), Fondu(pierre, C(0.52f, 0.38f, 0.29f), 0.5f), Fondu(pierre, C(0.33f, 0.32f, 0.36f), 0.45f), Fondu(pierre, C(0.60f, 0.52f, 0.40f), 0.5f) };
        var v = new Volume { Graine = g, Relief = 0.20f, Frequence = 0.34f, Fond = -2.8f }; var coupe = new Volume { Fond = -99 };
        // Bassin, ventre, poitrail.
        v.Capsule(V(0, 4.0f, -4.6f), V(0, 9.2f, 0.4f), 2.9f, 3.0f, 1.2f).Ellipse(V(0, 9.4f, 1.2f), V(3.1f, 3.3f, 2.6f), 1.2f).Boite(V(0, -1.2f, -1.4f), V(4.6f, 1.6f, 5.6f), 0.5f, 0.6f);
        for (int s = -1; s <= 1; s += 2)
        {
            // Cuisses et pieds de cheval ou de fauve, ramassés.
            v.Ellipse(V(s * 3.0f, 3.4f, -3.9f), V(1.9f, 3.0f, 3.4f), 0.8f, 3, new Basis(Vector3.Right, 0.35f)).Chemin(0.5f, 3, (V(s * 3.9f, 2.3f, -1.2f), 1.25f), (V(s * 4.1f, 1.0f, -4.6f), 0.95f), (V(s * 4.2f, 0.5f, -0.4f), 0.85f)).Ellipse(V(s * 4.2f, 0.45f, 0.7f), V(1.05f, 0.75f, 1.4f), 0.3f, 3);
            // Bras droits, poings au sol.
            v.Ellipse(V(s * 3.0f, 9.6f, 1.6f), V(1.5f, 2.1f, 1.7f), 0.8f, 2).Chemin(0.5f, 2, (V(s * 3.3f, 9.0f, 1.8f), 1.35f), (V(s * 3.55f, 5.6f, 1.5f), 1.02f), (V(s * 3.4f, 2.0f, 2.7f), 0.90f), (V(s * 3.4f, 0.7f, 3.3f), 1.0f));
            for (int d = -1; d <= 1; d++) v.Capsule(V(s * 3.4f + d * 0.66f, 0.85f, 3.8f), V(s * 3.4f + d * 0.78f, 0.35f, 4.9f), 0.56f, 0.44f, 0.10f, 2);
        }
        // Tête : bâtie dans son repère, posée sur le cou ou tombée au sol.
        bool chute = ruine == 1; Vector3 nuque = V(0, 15.2f, 2.9f); var bt = chute ? new Basis(Vector3.Up, 0.7f * cote) * new Basis(Vector3.Back, 0.42f * cote) * new Basis(Vector3.Right, 0.12f) : new Basis(Vector3.Right, 0.10f); var ot = chute ? V(8.2f * cote, 1.6f, 6.4f) : nuque;
        Vector3 T(float x, float y, float z) => ot + bt * V(x, y, z);
        var tv = chute ? new Volume { Graine = g + 7, Relief = 0.22f, Frequence = 0.5f, Fond = -2.5f } : v;
        float lm = museau == 0 ? 6.2f : museau == 1 ? 4.6f : 3.8f, rm = museau == 0 ? 0.74f : museau == 1 ? 0.80f : 0.98f;
        tv.Ellipse(T(0, 0.7f, 0.5f), V(1.55f, 1.25f, 2.1f), 0.8f, 1, bt).Chemin(0.7f, 1, (T(0, 0.65f, 1.4f), 1.35f), (T(0, 0.35f, 1.4f + lm * 0.55f), rm), (T(0, 0.25f, 1.2f + lm), rm * 0.92f));
        tv.Chemin(0.35f, 1, (T(0, -0.6f, 0.9f), 0.95f), (T(0, -0.95f, 1.2f + lm * 0.5f), 0.60f), (T(0, -0.85f, 1.0f + lm * 0.92f), 0.48f));   // mâchoire
        for (int s = -1; s <= 1; s += 2)
        {
            tv.Capsule(T(s * 1.25f, 1.75f, 0.3f), T(s * 0.62f, 1.25f, 2.9f), 0.55f, 0.30f, 0.22f, 1);   // arcade lourde, froncée vers le museau
            tv.Ellipse(T(s * 1.38f, 0.92f, 1.75f), V(0.50f, 0.26f, 0.66f), 0.15f, 1, bt * new Basis(Vector3.Right, 0.22f), true);
            if (front == 0) tv.Chemin(0.25f, 4, (T(s * 1.2f, 1.3f, -0.6f), 0.55f), (T(s * 1.9f, 1.9f, -1.7f), 0.42f), (T(s * 2.3f, 2.1f, -3.1f), 0.10f)).Chemin(0.25f, 4, (T(s * 0.6f, 1.7f, -0.6f), 0.45f), (T(s * 0.8f, 2.5f, -1.8f), 0.30f), (T(s * 0.9f, 2.8f, -3.0f), 0.08f));   // oreilles couchées, épines
        }
        if (!chute) v.Chemin(1.0f, 4, (V(0, 10.8f, 1.4f), 2.35f), (V(0, 13.4f, 2.1f), 1.75f), (nuque + V(0, 0.2f, 0), 1.55f));
        else { v.Chemin(1.0f, 4, (V(0, 10.8f, 1.4f), 2.35f), (V(0, 14f, 2.2f), 1.75f)); var b = new Basis(Vector3.Back, 0.28f * cote) * new Basis(Vector3.Right, 0.3f); v.Boite(V(0, 16.0f, 2.2f), V(5, 3f, 5), 0.05f, 0.08f, 0, b, true); coupe.Boite(V(0, 16.0f, 2.2f), V(5, 3f, 5), 0.05f, 0.01f, 0, b); }
        if (ruine == 0)
        {
            // Avant-bras arraché.
            var b = new Basis(Vector3.Back, 0.35f * cote); var c = V(4.0f * cote, 2.6f, 4.05f); v.Boite(c, V(1.9f, 3.0f, 2.9f), 0.05f, 0.08f, 0, b, true); coupe.Boite(c, V(1.9f, 3.0f, 2.9f), 0.05f, 0.01f, 0, b);
        }
        if (ruine == 2)
        {
            // La moitié du visage et l'épaule ont glissé.
            var b = new Basis(Vector3.Back, -0.24f * cote) * new Basis(Vector3.Up, -0.3f * cote); var c = nuque + V(4.35f * cote, 1.6f, 3f); v.Boite(c, V(3.2f, 5.2f, 8f), 0.05f, 0.08f, 0, b, true); coupe.Boite(c, V(3.2f, 5.2f, 8f), 0.05f, 0.01f, 0, b);
        }
        // Dos : bosse, ailes rompues ou crête.
        if (dos == 0) v.Ellipse(V(0, 9.6f, -3.6f), V(1.9f, 2.9f, 2.4f), 1.2f, 4, new Basis(Vector3.Right, -0.5f));
        // Queue de crocodile, enroulée au sol.
        var q = Courbe(3, V(0, 2.6f, -7.0f), V(1.8f * cote, 1.3f, -9.6f), V(5.6f * cote, 0.9f, -9.4f), V(8.4f * cote, 0.6f, -6.0f), V(9.2f * cote, 0.3f, -1.8f));
        for (int i = 1; i < q.Count; i++) v.Capsule(q[i - 1], q[i], Mathf.Lerp(1.7f, 0.25f, (i - 1) / (q.Count - 1f)), Mathf.Lerp(1.7f, 0.25f, i / (q.Count - 1f)), 0.4f, 1);
        // Niche dans le poitrail.
        var ni = V(0, 7.9f, 4.0f); var rn = V(0.62f, 2.0f, 1.2f); v.Ellipse(ni, rn, 0.25f, creuse: true);
        var pin = new Func<Vector3, Vector3, Color>[5]; for (int i = 0; i < 5; i++) pin[i] = Pierre(rng, teintes[i], Mousse, 0.62f, 4f);
        v.Taille(0.36f, 3900).Verse(m.Solide, (p, n) => coupe.D(p) is > -0.30f and < 0.22f ? Nu(pierre, rng.R(0.95f, 1.2f)) : pin[v.Piece(p)](p, n));
        Veines(m.Lueur, m.Solide, 0, m.Solide.V.Count, p => Bruit3(p * 0.62f, g + 11), 0.12f, p => coupe.D(p) is > -0.30f and < 0.22f ? Alpha(Fil, 0.1f) : null);
        int fin = m.Solide.V.Count;
        if (chute) { tv.Taille(0.32f, 1000).Verse(m.Solide, (p, n) => pin[tv.Piece(p)](p, n)); coupe.D(ot); }
        int finTete = m.Solide.V.Count, deT = chute ? fin : 0;
        // Yeux : l'un luit encore.
        foreach (int s in new[] { -1, 1 }) { if (ruine == 2 && s == cote) continue; bool vif = ruine != 1 || s == cote; Masse(m.Lueur, rng, T(s * 1.26f, 0.90f, 1.78f), V(0.20f, 0.11f, 0.36f), 0.05f, _ => Alpha(vif ? Fil : C(0.1f, 0.12f, 0.12f), vif ? 0f : 1f)); }
        // Dents et cornes.
        var ivoire = Fondu(pierre, C(0.78f, 0.74f, 0.66f), 0.55f);
        for (int i = 0; i < (museau == 2 ? 3 : 7); i++) foreach (int s in new[] { -1, 1 })
        {
            if (rng.Oui(0.2f) || (ruine == 2 && s == cote)) continue;
            float z = 2.4f + i * (lm - 1.2f) / 6.5f, x = s * rm * 0.80f, l = rng.R(0.45f, 0.85f); Tube(m.Solide, rng, new[] { T(x, 0.0f, z), T(x * 1.04f, -0.45f * l - 0.1f, z), T(x, -l - 0.1f, z) }, new[] { 0.19f, 0.15f, 0 }, 4, ivoire, 0.05f);
        }
        if (front > 0)
            foreach (int s in new[] { -1, 1 })
            {
                if (ruine == 2 && s == cote) continue;
                bool moignon = s == -cote && rng.Oui(0.45f);
                var c = front == 1 ? Courbe(4, T(s * 0.9f, 1.7f, 0), T(s * 2.3f, 3.3f, -0.9f), T(s * 3.0f, 5.4f, -0.2f), T(s * 2.2f, 7.2f, 1.2f)) : Courbe(4, T(s * 1.1f, 1.5f, -0.2f), T(s * 3.0f, 2.5f, -1.6f), T(s * 3.9f, 0.9f, -0.6f), T(s * 3.3f, -0.6f, 1.4f));
                if (moignon) c.RemoveRange(6, c.Count - 6);
                Tube(m.Solide, rng, c, Rayons(c.Count, t => t > 0.99f && !moignon ? 0 : (moignon ? 0.66f - 0.2f * t : 0.68f * (1 - t * 0.72f)) * (1 + 0.07f * (Mathf.RoundToInt(t * (c.Count - 1)) % 2))), 7, Nu(teintes[3], 0.95f), 0.05f, (p, n, k) => pin[3](p, n));
            }
        if (dos == 1)
            foreach (int s in new[] { -1, 1 })
            {
                // Ailes de pierre : l'une dressée, l'autre brisée.
                bool brisee = s == cote; int np = brisee ? 3 : 7; var ep = V(s * 2.2f, 10.2f, -1.4f);
                OsLong(m.Solide, rng, ep, ep + V(s * 2.4f, 4.2f, -2.2f), 0.72f, teintes[4], (p, n, k) => pin[4](p, n));
                for (int i = 0; i < np; i++)
                {
                    float t = i / 6f, l = Mathf.Lerp(8.6f, 4.0f, t) * (brisee ? rng.R(0.35f, 0.6f) : rng.R(0.92f, 1.05f)); var o = ep + V(s * 2.4f, 4.2f, -2.2f) * (1 - t * 0.85f); var d = V(s * Mathf.Lerp(0.55f, 0.35f, t), Mathf.Lerp(0.95f, -0.45f, t), Mathf.Lerp(-0.45f, -0.9f, t)).Normalized(); var x = d.Cross(V(s, 0.1f, 0.35f)).Normalized();
                    Bloc(m.Solide, rng, new Transform3D(new Basis(x, d, x.Cross(d)), o + d * l * 0.45f), V(0.80f, l * 0.55f, 0.26f), (p, n) => Nu(pin[4](p, n), i % 2 == 0 ? 1.06f : 0.9f), 16);
                }
            }
        if (dos == 2) for (int i = 0; i < 9; i++) { float t = i / 8f; var p = V(0, 13.2f, 0.2f).Lerp(V(0, 5.6f, -7.0f), t) + V(0, 1.2f * Mathf.Sin(t * 3.14f), -1.1f * Mathf.Sin(t * 3.14f)); float l = rng.R(1.3f, 2.1f) * (0.6f + Mathf.Sin(t * 3.14f)); Bloc(m.Solide, rng, new Transform3D(new Basis(Vector3.Right, -0.75f - t * 0.3f), p + V(0, 0.4f, -0.5f) * l), V(0.28f, l, l * 0.5f), pin[1], 11); }
        // Écailles de la queue.
        for (int i = 1; i < q.Count - 1; i++) { float r = Mathf.Lerp(1.7f, 0.25f, i / (q.Count - 1f)); var d = (q[i + 1] - q[i - 1]).Normalized(); Bloc(m.Solide, rng, new Transform3D(new Basis(Vector3.Up.Cross(d).Normalized(), Vector3.Up, d), q[i] + V(0, r * 1.05f, 0)), V(r * 0.16f, r * 0.55f, r * 0.42f), pin[1], 8); }
        // Coutures : là où l'on a joint les morceaux.
        if (!chute) Couture(m, 0, finTete, V(0, 13.2f, 2.0f), V(0, 1, 0.3f), 4.5f, Fil, 0.19f, 22, croix: 6);
        foreach (int s in new[] { -1, 1 }) if (ruine != 0 || s != cote) Couture(m, 0, finTete, V(s * 3.5f, 6.4f, 1.55f), V(0, 1, 0), 3f, Alpha(Fil, 0.05f), 0.16f, 16, croix: 6);
        Couture(m, 0, finTete, q[2], q[3] - q[2], 4f, Alpha(Fil, 0.05f), 0.16f, 16, croix: 6);
        Masse(m.Lueur, rng, ni + V(0, -0.1f, -0.35f), V(0.30f, 1.55f, 0.45f), 0.22f, _ => Alpha(Nu(Fil, rng.R(0.6f, 1.0f)), rng.R(0.05f, 0.4f)));
        // Débris : ce qui est tombé est encore là.
        int nb = rng.Next(12, 17);
        for (int i = 0; i < nb; i++)
        {
            float a = Mathf.Pi / 2 - cote * rng.R(0.35f, 1.9f), d = rng.R(6.5f, 12f), t = rng.R(0.4f, 1.4f); if (i > 9) { a = rng.R(0, 6.28f); d = rng.R(8, 13); }
            var o = Rond(a, d, 0); if (chute && o.DistanceTo(V(ot.X, 0, ot.Z)) < 4.5f) continue; if (Mathf.Abs(o.X) < 2.6f && o.Z > 0) continue;
            Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 6)), o), V(t * 1.2f, t * 0.8f, t * 0.8f), pin[rng.Next(5)], 13);
        }
        if (ruine == 0) { int de = m.Solide.V.Count; var o = V(7.6f * cote, 0.7f, 6.2f); var d = V(cote, 0.12f, 0.8f).Normalized(); var w = new Volume { Graine = g + 3, Relief = 0.2f, Frequence = 0.6f, Fond = -2.4f }; w.Capsule(o - d * 2.0f, o + d * 1.4f, 1.0f, 0.95f, 0.4f, 2); for (int k = -1; k <= 1; k++) w.Capsule(o + d * 1.6f + d.Cross(Vector3.Up) * k * 0.62f, o + d * 3.0f + d.Cross(Vector3.Up) * k * 0.75f + V(0, -0.3f, 0), 0.44f, 0.34f, 0.18f, 2); w.Tranche(o - d * 1.7f, -d + V(0, 0.4f, 0)); w.Taille(0.3f, 420).Verse(m.Solide, pin[2]); }
        for (int i = 0; i < 7; i++) { float a = Mathf.Pi / 2 + (i - 3) * 0.32f; Dalle(m.Solide, rng, new Transform3D(new Basis(Vector3.Up, rng.R(-0.3f, 0.3f)), Rond(a, rng.R(6.5f, 8.5f), 0.08f)), 1.2f, 1.0f, 2.3f, Pierre(rng, Nu(pierre, 0.85f), Mousse, 0.5f, 0.3f), 6); }
        m.Coeur = V(0, 0.2f, 5.6f);
    }

    // ---------- Épave ----------

    static void Epave(ModeleMystere m, Random rng)
    {
        int g = rng.Next(9999); float e = rng.R(0.95f, 1.15f), cote = rng.Oui(0.5f) ? 1 : -1, tors = rng.R(-1, 1) * 3f, R0 = rng.R(5.6f, 6.6f) * e;
        var (peau, nerv, feu) = rng.Un((C(0.20f, 0.21f, 0.27f, 0.55f), C(0.47f, 0.40f, 0.34f), C(0.35f, 0.95f, 0.88f, 0)), (C(0.31f, 0.20f, 0.18f, 0.55f), C(0.62f, 0.54f, 0.42f), C(1f, 0.62f, 0.22f, 0)), (C(0.16f, 0.25f, 0.235f, 0.55f), C(0.55f, 0.52f, 0.42f), C(0.60f, 1f, 0.45f, 0)));
        const int B = 17, K = 22; float L = 34 * e;
        Vector3 Axe(float u) => V(tors * Mathf.Sin(u * 2.6f), Mathf.Lerp(-2.6f, 2.0f, Lisse(0, 0.42f, u)) * e + 9.5f * e * Mathf.Pow(Mathf.Max(u - 0.42f, 0) / 0.58f, 1.7f), (u - 0.48f) * L);
        float Ray(float u) => R0 * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Lerp(0.05f, 0.94f, u), 0.86f)), 0.72f);
        (Vector3 x, Vector3 y, Vector3 z) Rep(float u) { var z = (Axe(u + 0.01f) - Axe(u - 0.01f)).Normalized(); var x = Vector3.Up.Cross(z).Normalized(); return (x, z.Cross(x), z); }
        // Section : quille marquée, flancs pleins.
        Vector3 P(float u, float a, float f) { var (x, y, _) = Rep(u); float q = Ray(u) * f * (1 + 0.07f * Mathf.Cos(a * 2 - Mathf.Pi) + 0.05f * Mathf.Cos(6 * a)); return Axe(u) + x * Mathf.Cos(a) * q * 1.04f + y * Mathf.Sin(a) * q; }
        float cE = cote > 0 ? 0 : Mathf.Pi;   // flanc éventré
        bool Trou(int j, int k)
        {
            float u = (j + 0.5f) / B, a = (k + 0.5f) * Mathf.Tau / K, d = Mathf.Wrap(a - cE, -Mathf.Pi, Mathf.Pi), ru = (u - 0.44f) / 0.145f, ra = (d - 0.12f) / 0.95f;
            if (ru * ru + ra * ra < 1 + 0.55f * Bruit.Perlin(j * 0.9f, k * 0.8f, g)) return true;
            float d2 = Mathf.Wrap(a - Mathf.Pi * 0.5f + cote * 0.6f, -Mathf.Pi, Mathf.Pi); ru = (u - 0.70f) / 0.10f; ra = d2 / 0.62f;
            if (ru * ru + ra * ra < 1 + 0.5f * Bruit.Perlin(j * 0.9f, k * 0.8f, g + 4)) return true;
            return Bruit.Alea(j, k, g) < 0.035f;
        }
        for (int j = 0; j < B; j++) for (int k = 0; k < K; k++)
        {
            if (Trou(j, k)) continue;
            // Écailles : chaque anneau recouvre le suivant.
            float u0 = j / (float)B, u1 = (j + 1.12f) / B, a0 = k * Mathf.Tau / K, a1 = (k + 1) * Mathf.Tau / K, ha = Bruit.Alea(j, k, g + 1), fa = 0.96f, fb = 1.055f + 0.02f * ha;
            Vector3 a = P(u0, a0, fa), b = P(u0, a1, fa), c = P(u1, a0, fb), d = P(u1, a1, fb); if (Mathf.Max(a.Y, d.Y) < -2.6f) continue;
            var ax = Axe((u0 + u1) / 2); float ep = 0.955f; Vector3 I(Vector3 p) => ax.Lerp(p, ep);
            float s = Mathf.Sin((a0 + a1) / 2); var co = Nu(peau, (0.80f + 0.34f * s) * rng.R(0.86f, 1.16f)); co = Fondu(co, Alpha(Nu(Terre, 0.9f), 1), 0.7f * Lisse(1.6f, -0.4f, a.Y + 0.9f * Bruit3(a * 0.5f, g))); var bord = Fondu(Nu(co, 1.35f), nerv, 0.35f); var de = Nu(nerv, 0.42f * rng.R(0.85f, 1.15f));
            if (s > 0.45f) co = Fondu(co, Mousse, Mathf.Min(0.45f * Depot, 0.85f) * Lisse(0.1f, 0.5f, Bruit3(a * 0.35f, g + 6)));
            m.Solide.TriDehors(a, b, d, ax, co, co, bord); m.Solide.TriDehors(a, d, c, ax, co, bord, bord);
            void In(Vector3 p, Vector3 q, Vector3 r) { var n = (r - p).Cross(q - p); if (n.Dot(ax - p) < 0) (q, r) = (r, q); m.Solide.Tri(p, q, r, de); }
            In(I(a), I(b), I(d)); In(I(a), I(d), I(c));
            var ho = ax - (d - a) * 2; m.Solide.TriDehors(c, d, I(d), ho, bord); m.Solide.TriDehors(c, I(d), I(c), ho, bord);
            if (Trou(j, (k + 1) % K)) { m.Solide.TriDehors(b, d, I(d), a, bord); m.Solide.TriDehors(b, I(d), I(b), a, bord); }
            if (Trou(j, (k + K - 1) % K)) { m.Solide.TriDehors(a, c, I(c), b, bord); m.Solide.TriDehors(a, I(c), I(a), b, bord); }
            if (j == 0 || Trou(j - 1, k)) { m.Solide.TriDehors(a, b, I(b), d, bord); m.Solide.TriDehors(a, I(b), I(a), d, bord); }
        }
        // Bout de la poupe : refermé sur un moignon sombre.
        {
            var c = Axe(1.035f); for (int k = 0; k < K; k++) { float a0 = k * Mathf.Tau / K, a1 = a0 + Mathf.Tau / K, u = (B - 0.35f) / B; m.Solide.TriDehors(P(u, a0, 0.97f), P(u, a1, 0.97f), c, Axe(u - 0.05f), Nu(nerv, rng.R(0.40f, 0.62f))); }
        }
        // Membrures : la coque a des côtes, et l'échine court dessous.
        for (int j = 1; j < B; j += 2)
        {
            float u = (j + 0.05f) / B; var p = new List<Vector3>(); float a0 = -0.75f; for (int i = 0; i <= 14; i++) { var q = P(u, a0 + i * (Mathf.Pi + 1.5f) / 14, 0.90f); if (q.Y > -2.4f) p.Add(q); }
            if (p.Count > 2) Tube(m.Solide, rng, p, Rayons(p.Count, _ => 0.055f * R0 * (0.55f + 0.45f * Ray(u) / R0)), 5, Nu(nerv, 0.92f), 0.08f, (q, n, c) => Nu(c, Mathf.Lerp(0.6f, 1, Lisse(-0.5f, 2, q.Y))));
            Masse(m.Lueur, rng, P(u, Mathf.Pi * 0.5f, 0.80f), V(0.22f, 0.30f, 0.42f) * e, 0.1f, _ => Alpha(Nu(feu, 0.9f), 0.1f));
        }
        { var p = new List<Vector3>(); for (int i = 0; i <= 22; i++) p.Add(P(i / 22f, Mathf.Pi / 2, 0.90f)); Tube(m.Solide, rng, p, Rayons(p.Count, t => 0.42f * e * (1 - 0.4f * t) * (1 + 0.15f * (Mathf.RoundToInt(t * 22) % 2))), 6, nerv); }
        // Ligne latérale : des organes qui luisent sur les deux flancs, et la crête.
        for (int j = 2; j < B - 1; j++)
        {
            float u = (j + 0.55f) / B;
            foreach (var a in new[] { 0.52f, Mathf.Pi - 0.52f })
            {
                int k = (int)(a / Mathf.Tau * K); if (Trou(j, k) || rng.Oui(0.15f)) continue; var (_, _, z) = Rep(u); var p = P(u, a, 1.03f); var n = (p - Axe(u)).Normalized(); var h = z.Cross(n); float t = 0.36f * e * Ray(u) / R0 + 0.12f;
                var o = p - n; m.Lueur.TriDehors(p + z * t * 1.5f, p + h * t * 0.6f, p + n * 0.12f, o, feu); m.Lueur.TriDehors(p + z * t * 1.5f, p - h * t * 0.6f, p + n * 0.12f, o, feu); m.Lueur.TriDehors(p - z * t * 1.5f, p + h * t * 0.6f, p + n * 0.12f, o, Nu(feu, 0.8f)); m.Lueur.TriDehors(p - z * t * 1.5f, p - h * t * 0.6f, p + n * 0.12f, o, Nu(feu, 0.8f));
            }
            if (Trou(j, K / 4) || Trou(j, K / 4 - 1)) continue;
            var (x2, y2, z2) = Rep(u); float l = e * (0.7f + 1.5f * Mathf.Sin(u * Mathf.Pi)) * rng.R(0.8f, 1.15f); var ba = P(u, Mathf.Pi / 2, 1.0f); var bz = new Basis(x2, (y2 + z2 * 0.7f).Normalized(), x2.Cross((y2 + z2 * 0.7f).Normalized()));
            Bloc(m.Solide, rng, new Transform3D(bz, ba + (y2 + z2 * 0.7f).Normalized() * l * 0.55f), V(0.16f * e, l * 0.75f, 0.55f * e), (p, n) => Nu(Fondu(peau, nerv, Lisse(0, l, (p - ba).Dot(y2))), rng.R(0.85f, 1.15f)), 9);
        }
        // Poupe : une nageoire en éventail, membrane déchirée entre les rayons.
        {
            var (x, y, z) = Rep(0.97f); var o = Axe(0.95f); const int nr = 7; var pr = new List<Vector3>[nr];
            for (int i = 0; i < nr; i++)
            {
                float t = i / (nr - 1f) * 2 - 1, l = e * (12.5f - 4.5f * t * t) * rng.R(0.86f, 1.08f); var d = (y * Mathf.Cos(t * 1.15f) + x * Mathf.Sin(t * 1.15f) * 0.9f + z * 0.55f).Normalized();
                pr[i] = Courbe(3, o, o + d * l * 0.38f + z * 0.4f, o + d * l * 0.75f + z * l * 0.05f, o + d * l + z * l * 0.24f);
                Tube(m.Solide, rng, pr[i], Rayons(pr[i].Count, s => s > 0.99f ? 0 : 0.42f * e * (1 - s * 0.8f)), 5, nerv, 0.08f);
            }
            for (int i = 0; i < nr - 1; i++) for (int j = 1; j < pr[i].Count - 1; j++)
            {
                if (j > 3 && rng.Oui((j - 3) * 0.11f)) continue; Vector3 a = pr[i][j - 1], b = pr[i][j], c = pr[i + 1][j - 1], d = pr[i + 1][j]; var co = Fondu(Alpha(Nu(peau, rng.R(1.0f, 1.35f)), 1), Alpha(Nu(feu, 0.5f), 1), 0.10f + 0.03f * j);
                m.Feuilles.Tri(a, b, c, co); m.Feuilles.Tri(b, d, c, Nu(co, 0.88f));
            }
        }
        // Terre labourée par la proue.
        var ter = Pierre(rng, Nu(Terre, 0.9f), Mousse, 0.6f, 1f);
        for (int i = 0; i < 20; i++)
        {
            float t = i / 19f, s = i % 2 == 0 ? 1 : -1, u = Mathf.Lerp(0.0f, 0.34f, t), z = (u - 0.48f) * L, d = Ray(u) + rng.R(0.2f, 1.2f), q = rng.R(0.7f, 1.7f); var o = V(Axe(u).X + s * d, -0.1f, z - (i < 3 ? 1.5f : 0));
            Bloc(m.Solide, rng, new Transform3D(new Basis(Vector3.Up, rng.R(0, 6)) * new Basis(Vector3.Right, rng.R(-0.4f, 0.4f)), o), V(q, q * 0.75f, q), ter, 12);
        }
        for (int i = 0; i < 6; i++) { float a = cE + rng.R(-0.9f, 0.9f), d = R0 + rng.R(2.5f, 6f), t = rng.R(0.6f, 1.2f); Dalle(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 0.5f)), V(Axe(0.44f).X, 0.1f, -1.4f) + Rond(a, d)), t, t * 1.4f, 0.22f, (p, n) => Nu(peau, rng.R(0.8f, 1.2f)), 5); }
        // Dedans : un berceau ouvert, vide depuis peu.
        var zc = Axe(0.46f).Z; var ob = V(Axe(0.46f).X - cote * 2.6f, 0, zc);
        for (int i = 0; i < 9; i++) { float a = i * Mathf.Tau / 9; if (Mathf.Abs(Mathf.Wrap(a - cE, -Mathf.Pi, Mathf.Pi)) < 0.5f) continue; var c = Courbe(3, ob + Rond(a, 0.7f, -0.8f), ob + Rond(a, 1.45f, 0.8f), ob + Rond(a, 1.35f, 2.0f), ob + Rond(a, 0.75f, 2.9f)); Tube(m.Solide, rng, c, Rayons(c.Count, t => 0.2f * (1 - t * 0.8f)), 5, nerv); }
        Organe(m, rng, ob + V(0, 0.95f, 0), V(0.85f, 0.8f, 0.85f), feu, 300);
        m.Coeur = V(Axe(0.46f).X + cote * 0.6f, 0, zc);
    }

    // ---------- Puits ----------

    static void Puits(ModeleMystere m, Random rng)
    {
        int g = rng.Next(9999); var col = rng.Un(C(0.37f, 0.365f, 0.375f), C(0.46f, 0.40f, 0.34f), C(0.28f, 0.30f, 0.32f)); var feu = rng.Un(Fil, C(0.42f, 0.62f, 1f, 0), C(0.62f, 1f, 0.55f, 0));
        const float H = 3f, Rb = 5.0f; const int k = 32;
        // Tertre : cône dallé, assez doux pour monter à pied.
        void Anneau(float r0, float y0, float r1, float y1, Func<int, Color> c, Vector3 de, Facettes f)
        {
            for (int i = 0; i < k; i++)
            {
                float a0 = i * Mathf.Tau / k, a1 = (i + 1) * Mathf.Tau / k; Vector3 a = Rond(a0, r0, y0), b = Rond(a1, r0, y0), d = Rond(a0, r1, y1), e = Rond(a1, r1, y1);
                f.TriDehors(a, b, e, de, c(i)); f.TriDehors(a, e, d, de, c(i));
            }
        }
        var sombre = Nu(col, 0.42f); Anneau(Rb + 0.3f, H, 6.4f, H - 0.05f, _ => sombre, V(0, -9, 0), m.Solide); Anneau(6.4f, H - 0.05f, 13.6f, -0.7f, _ => Nu(sombre, rng.R(0.85f, 1.1f)), V(0, -9, 0), m.Solide); Anneau(13.6f, -0.7f, 14.2f, -2.6f, _ => sombre, V(0, -4, 0), m.Solide);
        var pav0 = Pierre(rng, col, Mousse, 0.75f, 1.5f); int gp = rng.Next(9999); Color pav(Vector3 p, Vector3 n) => pav0(p, V(0, 0.42f + 0.5f * Bruit3(p * 0.35f, gp), 0)); float pente = Mathf.Atan2(H - 0.05f + 0.7f, 7.2f);
        float Y(float r) => H - 0.05f - (r - 6.4f) * Mathf.Tan(pente);
        for (int j = 0; j < 5; j++)
        {
            float r0 = 6.35f + j * 1.42f, r1 = r0 + 1.36f; int n = 17 + j * 4; float ph = rng.R(0, 1);
            for (int i = 0; i < n; i++)
            {
                if (rng.Oui(0.02f + j * 0.035f)) continue;
                float a0 = (i + ph) * Mathf.Tau / n, a1 = (i + 1 + ph) * Mathf.Tau / n, jo = 0.06f, e = rng.R(0.07f, 0.17f), pi = rng.R(-0.04f, 0.04f); var haut = new Vector3[4]; var pie = new Vector3[4];
                for (int q = 0; q < 4; q++) { bool d = q is 1 or 2, l = q >= 2; float r = (l ? r1 : r0) + rng.R(-0.06f, 0.06f), a = (d ? a1 : a0) + (d ? -1 : 1) * jo * 0.5f / r + rng.R(-0.05f, 0.05f) / r; haut[q] = Rond(a, r, Y(r) + e + (l ? pi : -pi)); pie[q] = Rond(a, r, Y(r) - 0.1f); }
                var c = (haut[0] + haut[2]) * 0.5f - V(0, 0.5f, 0); var t = pav((haut[0] + haut[2]) * 0.5f, Vector3.Up);
                m.Solide.TriDehors(haut[0], haut[1], haut[2], c, t); m.Solide.TriDehors(haut[0], haut[2], haut[3], c, Nu(t, 0.96f));
                for (int q = 0; q < 4; q++) { int z = (q + 1) % 4; m.Solide.TriDehors(haut[q], haut[z], pie[z], c, Nu(t, 0.6f)); m.Solide.TriDehors(haut[q], pie[z], pie[q], c, Nu(t, 0.6f)); }
            }
        }
        // Margelle gravée, ouverte vers +Z ; un bloc a basculé.
        const int nm = 13; int bas = rng.Next(4, 10);
        for (int i = 1; i < nm; i++)
        {
            float a = Mathf.Pi / 2 + i * Mathf.Tau / nm; var b = Vers(a); var o = Rond(a, Rb + 0.55f, H + 0.35f); int de = m.Solide.V.Count;
            if (i == bas) { b *= new Basis(Vector3.Right, 0.35f) * new Basis(Vector3.Up, 0.2f); o += Rond(a, 0.4f, -0.15f); }
            var v = new Volume { Graine = g + i, Relief = 0.06f, Frequence = 1f }; v.Boite(o, V(1.26f, 0.80f + rng.R(-0.06f, 0.06f), 0.52f), 0.12f, b: b); if (rng.Oui(0.35f)) v.Tranche(o + b * V(rng.Un(-1f, 1f), 0.6f, 0.3f), b * V(rng.R(-1, 1), 1, 0.6f));
            v.Taille(0.17f, 110).Verse(m.Solide, Pierre(rng, Nu(col, rng.R(1.0f, 1.15f)), Mousse, 0.45f, 0.1f)); int fin = m.Solide.V.Count;
            Signe(m, de, fin, i * 5 % 8, o + b.Z * 3 + V(0, 0.12f, 0), -b.Z, Vector3.Up, 0.95f, Alpha(feu, 0.05f), 0.075f); Signe(m, de, fin, i * 3 % 8, o - b.Z * 3 + V(0, 0.1f, 0), b.Z, Vector3.Up, 0.95f, Alpha(feu, 0.05f), 0.075f);
        }
        // Gorge : gradins qui s'enfoncent en vrille ; on peut en ressortir.
        float[] gr = { Rb + 0.3f, 4.35f, 3.6f, 2.9f, 2.25f, 1.7f }, gy = { H, 2.45f, 1.9f, 1.4f, 0.95f, 0.60f };
        for (int j = 0; j < 5; j++) for (int i = 0; i < k; i++)
        {
            float t0 = i * Mathf.Tau / k, t1 = t0 + Mathf.Tau / k, dv = j * 0.10f; Vector3 a = Rond(t0 + dv, gr[j], gy[j]), b = Rond(t1 + dv, gr[j], gy[j]), c = Rond(t0 + dv + 0.10f, gr[j + 1], gy[j + 1]), d = Rond(t1 + dv + 0.10f, gr[j + 1], gy[j + 1]); var h = V(0, 40, 0);
            float n = Mathf.Lerp(0.55f, 0.14f, j / 4f) * (i % 4 == 0 ? 0.55f : 1) * rng.R(0.85f, 1.15f); var q = Nu(col, n); m.Solide.TriDehors(a, b, d, V(0, -30, 0), q); m.Solide.TriDehors(a, d, c, V(0, -30, 0), q);
            // Rainures vrillées, allumées par le fond.
            if (i % 4 == 0) { var up = V(0, 0.04f, 0); var l = Alpha(Nu(feu, Mathf.Lerp(0.35f, 1f, j / 4f)), Mathf.Lerp(0.7f, 0f, j / 4f)); var mi = a.Lerp(b, 0.35f); var mj = c.Lerp(d, 0.35f); m.Lueur.TriDehors(a + up, mi + up, mj + up, V(0, -30, 0), l); m.Lueur.TriDehors(a + up, mj + up, c + up, V(0, -30, 0), l); }
        }
        for (int i = 0; i < k; i++) { float a = i * Mathf.Tau / k, b = a + Mathf.Tau / k; Vector3 p = Rond(a + 0.5f, gr[5], gy[5]), q = Rond(b + 0.5f, gr[5], gy[5]), c = V(0, 0.45f, 0); m.Solide.TriDehors(p, q, c, V(0, -30, 0), sombre); var up = V(0, 0.03f, 0); var br = Alpha(Nu(feu, 0.40f), 0.55f); m.Lueur.TriDehors(p + up, q + up, c + up, V(0, -30, 0), br, br, Alpha(Fondu(feu, C(1, 1, 1), 0.35f), 0f)); }
        // Des doigts de pierre se referment au-dessus.
        int nd = rng.Next(5, 8); float hd = rng.R(12f, 16f); var os = Pierre(rng, Nu(col, 0.88f), Mousse, 0.6f, 4f);
        for (int i = 0; i < nd; i++)
        {
            float a = Mathf.Pi / 2 + (i + 0.5f) * Mathf.Tau / nd + rng.R(-0.06f, 0.06f), h = hd * (nd == 5 && i == 0 ? 0.7f : rng.R(0.85f, 1.05f)), r = rng.R(0.95f, 1.15f); int de = m.Solide.V.Count; bool casse = i == nd / 2 && rng.Oui(0.6f);
            Vector3 p0 = Rond(a, 8.0f, -2.6f), p1 = Rond(a, 9.6f, h * 0.36f), p2 = Rond(a, 8.6f, h * 0.70f), p3 = Rond(a, 5.4f, h * 0.95f), p4 = Rond(a, 2.6f, h * 0.90f);
            var v = new Volume { Graine = g + 60 + i, Relief = 0.16f, Frequence = 0.7f, Fond = -2.6f };
            v.Chemin(0.4f, 0, (p0, r * 1.5f), (p1, r * 1.05f)).Ellipse(p1, V(1.28f, 1.15f, 1.28f) * r, 0.4f); v.Capsule(p1, p2, r * 0.98f, r * 0.84f, 0.3f);
            if (!casse) { v.Ellipse(p2, V(1.08f, 1.0f, 1.08f) * r, 0.35f).Capsule(p2, p3, r * 0.82f, r * 0.68f, 0.3f).Ellipse(p3, V(0.88f, 0.85f, 0.88f) * r, 0.3f).Capsule(p3, p4, r * 0.62f, r * 0.10f, 0.25f); } else v.Tranche(p1.Lerp(p2, 0.75f), V(0.2f, 1, 0.3f));
            v.Taille(0.34f, casse ? 260 : 400).Verse(m.Solide, os); int fin = m.Solide.V.Count;
            Couture(m, de, fin, p1.Lerp(p2, 0.45f), p2 - p1, 3, Alpha(feu, 0.05f), 0.14f, 12, croix: 6); if (!casse) Couture(m, de, fin, p2.Lerp(p3, 0.5f), p3 - p2, 3, Alpha(feu, 0.05f), 0.12f, 12, croix: 6);
        }
        // Ce qui tombe ici monte.
        for (int i = 0; i < 26; i++)
        {
            float t = i / 25f, a = i * 0.9f, d = Mathf.Lerp(2.6f, 0.9f, t), y = Mathf.Lerp(3.4f, hd * 2.1f, Mathf.Pow(t, 1.15f)), s = Mathf.Lerp(0.42f, 0.85f, Mathf.Sin(t * 3.14f)) * (1 - 0.45f * t) * rng.R(0.8f, 1.2f); var p = Rond(a, d, y);
            Bloc(m.Solide, rng, new Transform3D(new Basis(rng.Dir(), rng.R(0, 6)), p), V(s, s * 0.7f, s * 0.8f), (_, n) => Nu(col, rng.R(0.7f, 1f)), 9);
            if (i % 2 == 0 || t > 0.6f) Masse(m.Lueur, rng, p + V(0, -s * 0.75f, 0), V(s * 0.5f, s * 0.25f, s * 0.5f), 0.1f, _ => Alpha(feu, 0.05f));
        }
        m.Coeur = V(0, H - 0.05f - 0.5f * Mathf.Tan(pente), 6.9f);
    }

    // ---------- Jardin de cristal ----------

    static void Jardin(ModeleMystere m, Random rng)
    {
        var (verre, feu) = rng.Un((C(0.50f, 0.74f, 0.88f, 0.12f), C(0.45f, 0.85f, 1f, 0)), (C(0.78f, 0.47f, 0.62f, 0.12f), C(1f, 0.42f, 0.66f, 0)), (C(0.66f, 0.40f, 0.22f, 0.12f), C(1f, 0.55f, 0.16f, 0)), (C(0.44f, 0.70f, 0.56f, 0.12f), C(0.35f, 1f, 0.62f, 0)));
        float a0 = rng.R(0, 6.28f), sens = rng.Oui(0.5f) ? 1 : -1, H = rng.R(16, 23); const float pas = 1.95f; int n = rng.Next(56, 68);
        float Allee(float r) => a0 + sens * r * 0.13f;
        // Trop bien rangé pour être sauvage : la spirale d'une fleur de tournesol.
        for (int i = 8; i < n; i++)
        {
            float r = pas * Mathf.Sqrt(i), a = a0 + sens * i * 2.39996f, t = r / (pas * Mathf.Sqrt(n)); if (Mathf.Abs(Mathf.Wrap(a - Allee(r), -Mathf.Pi, Mathf.Pi)) * r < 2.1f) continue;
            float h = Mathf.Lerp(H * 0.50f, 1.4f, Mathf.Pow(t, 0.75f)) * rng.R(0.7f, 1.25f); h = Mathf.Min(h, (17.8f - r) / 0.55f); var d = (Vector3.Up + Rond(a, 0.10f + 0.35f * t) + rng.Dir() * 0.08f).Normalized(); var p = Rond(a, r, -2.1f); var c = Nu(verre, rng.R(0.85f, 1.1f));
            Cristal(m.Solide, rng, p, d, h + 2.1f, h * rng.R(0.055f, 0.095f) + 0.16f, c, rng.Oui(0.55f) ? m.Lueur : null, Alpha(feu, 0.08f));
            int ns = rng.Next(1, 4);
            for (int k = 0; k < ns; k++) { float b = rng.R(0, 6.28f), hs = h * rng.R(0.25f, 0.5f); Cristal(m.Solide, rng, Rond(a, r, -0.4f) + Rond(b, 0.12f * h * 0.6f + 0.1f), (Vector3.Up + Rond(b, 0.65f)).Normalized(), hs + 0.4f, hs * 0.10f + 0.07f, Nu(c, 0.9f)); }
        }
        // Au centre, les grandes lames s'écartent d'un corps endormi, pris par le cristal.
        int ng = rng.Next(7, 9); float ac = Allee(3.6f);
        for (int i = 0; i < ng; i++)
        {
            float a = ac + Mathf.Pi + (i - (ng - 1) * 0.5f) * 4.5f / ng, h = H * (1 - 0.42f * Mathf.Abs(i / (ng - 1f) * 2 - 1)) * rng.R(0.88f, 1.05f); var p = Rond(a, 3.0f, -2.2f);
            Cristal(m.Solide, rng, p, (Vector3.Up + Rond(a, rng.R(0.24f, 0.46f))).Normalized(), h + 2.2f, h * 0.082f, Nu(verre, rng.R(0.9f, 1.12f)), m.Lueur, feu);
            Cristal(m.Solide, rng, Rond(a + 0.3f, 3.5f, -0.6f), (Vector3.Up + Rond(a + 0.3f, 0.9f)).Normalized(), h * 0.38f, h * 0.045f, Nu(verre, 0.9f));
        }
        var q = Vers(ac); Vector3 S(float x, float y, float z) => q * V(x, y, z);   // tête tournée vers l'allée
        var v = new Volume { Graine = 5, Relief = 0.05f, Frequence = 1.3f, Fond = -2.2f };
        v.Ellipse(S(0, 0.55f, -0.5f), V(1.15f, 0.95f, 1.15f), 0.4f).Ellipse(S(0.55f, 0.75f, -1.1f), V(0.8f, 0.85f, 0.8f), 0.5f).Chemin(0.35f, 0, (S(-0.6f, 0.8f, 0.2f), 0.55f), (S(-0.9f, 0.75f, 0.95f), 0.40f), (S(-0.3f, 0.55f, 1.45f), 0.38f), (S(0.55f, 0.35f, 1.50f), 0.22f));
        v.Chemin(0.2f, 0, (S(0.9f, 0.45f, -0.4f), 0.42f), (S(1.35f, 0.25f, 0.5f), 0.26f), (S(0.7f, 0.12f, 0.95f), 0.17f)).Chemin(0.2f, 0, (S(1.0f, 0.4f, -1.5f), 0.35f), (S(1.8f, 0.2f, -0.9f), 0.2f), (S(1.9f, 0.1f, 0.1f), 0.09f)).Capsule(S(0, 0.2f, 0), S(0, -1.8f, 0), 0.8f, 0.8f, 0.3f);
        int dv = m.Solide.V.Count; v.Taille(0.15f, 700).Verse(m.Solide, (p, w) => Nu(Fondu(verre, C(0.30f, 0.27f, 0.27f, 0.6f), 0.55f), rng.R(0.85f, 1.12f) * (0.75f + 0.35f * Mathf.Max(w.Y, 0))));
        Veines(m.Lueur, m.Solide, dv, m.Solide.V.Count, p => Bruit3(p * 1.1f, 77), 0.045f, _ => feu);
        for (int i = 0; i < 9; i++) { float t = i / 8f; Cristal(m.Solide, rng, S(Mathf.Lerp(-0.7f, 0.6f, t), 1.1f + 0.25f * Mathf.Sin(t * 3.1f), Mathf.Lerp(0.3f, -1.5f, t)), (Vector3.Up + S(Mathf.Lerp(-0.4f, 0.5f, t), 0, Mathf.Lerp(0.3f, -0.6f, t)) + rng.Dir() * 0.2f), rng.R(0.6f, 1.5f), rng.R(0.10f, 0.17f), verre, i % 2 == 0 ? m.Lueur : null, feu); }
        // Poussière de verre au bord de l'allée.
        for (int i = 0; i < 26; i++) { float r = rng.R(4.5f, 15f), a = Allee(r) + rng.Un(-1f, 1f) * rng.R(1.9f, 2.5f) / r, h = rng.R(0.25f, 0.7f); Cristal(i % 3 == 0 ? m.Lueur : m.Solide, rng, Rond(a, r, -0.15f), Vector3.Up + rng.Dir() * 0.7f, h, h * 0.16f, i % 3 == 0 ? Alpha(feu, 0.2f) : verre); }
        m.Coeur = Rond(ac, 3.3f);
    }

    // ---------- Orgues ----------

    static void Orgues(ModeleMystere m, Random rng)
    {
        int g = rng.Next(9999); var col = rng.Un(C(0.35f, 0.345f, 0.355f), C(0.40f, 0.33f, 0.30f), C(0.28f, 0.31f, 0.34f)); float H = rng.R(24, 34), ouv = rng.R(0.60f, 0.80f); var feu = rng.Un(Fil, C(1f, 0.62f, 0.24f, 0));
        const float c = 0.92f; float dx = c * 1.5f, dz = c * Mathf.Sqrt(3f), r0 = 9.2f, r1 = rng.R(15f, 17f); int pics = rng.Next(1, 4);
        // Demi-cercle de colonnes, ouvert vers +Z ; hauteurs réglées comme des tuyaux.
        for (int i = -13; i <= 13; i++) for (int j = -12; j <= 12; j++)
        {
            float x = i * dx, z = (j + (i & 1) * 0.5f) * dz, r = Mathf.Sqrt(x * x + z * z), a = Mathf.Abs(Mathf.Wrap(Mathf.Atan2(x, -z), -Mathf.Pi, Mathf.Pi)) / Mathf.Pi;   // 0 au fond, 1 devant
            float bo = Bruit.Alea(i, j, g); if (r < r0 + bo * 0.7f || r > r1 - bo * 1.6f || a > ouv) continue;
            float s = (r - r0) / (r1 - r0), onde = pics == 1 ? 1 - a / ouv : 0.55f * (1 - a / ouv) + 0.45f * Mathf.Abs(Mathf.Cos(a / ouv * Mathf.Pi * (pics - 0.5f)));
            float h = H * Mathf.Lerp(0.10f, 1f, Mathf.Pow(onde, 1.25f)) * Mathf.Lerp(0.42f, 1f, Lisse(0, 0.55f, s)) * (s > 0.75f ? 0.72f + 0.2f * bo : 1) * Mathf.Lerp(0.88f, 1.06f, Bruit.Alea(j, i, g + 1)); bool creux = h > H * 0.3f && bo < 0.6f;
            var t = Fondu(col, C(0.46f, 0.44f, 0.42f), 0.25f * bo); Colonne(m.Solide, rng, V(x, 0, z), c * rng.R(0.95f, 1.0f), h, t, creux);
            if (creux && h > H * 0.6f && rng.Oui(0.35f)) Masse(m.Lueur, rng, V(x, h - 1.15f, z), V(0.42f, 0.25f, 0.42f), 0.1f, _ => Alpha(feu, 0.1f));
        }
        int fin = m.Solide.V.Count;
        // Bouches : fentes taillées au bas des grands tuyaux, d'où sort le souffle.
        int nb = 11;
        for (int i = 0; i < nb; i++)
        {
            float a = -Mathf.Pi / 2 + (i - (nb - 1) * 0.5f) / (nb - 1f) * Mathf.Tau * ouv * 0.72f; var d = Rond(a, 1); float y = 2.4f + 1.6f * (1 - Mathf.Abs(i - (nb - 1) * 0.5f) / (nb * 0.5f));
            if (!Lancer(m.Solide, 0, fin, V(0, y, 0), d, out var p, out var n)) continue; var x = Vector3.Up.Cross(n).Normalized(); float w = 0.27f, h = 1.35f; var o = p - n;
            Vector3 A = p + n * 0.05f - x * w, B = p + n * 0.05f + x * w; var bas = V(0, -h, 0); var ht = V(0, h, 0);
            m.Lueur.TriDehors(A + bas * 0.5f, B + bas * 0.5f, B + ht * 0.45f, o, feu); m.Lueur.TriDehors(A + bas * 0.5f, B + ht * 0.45f, A + ht * 0.45f, o, feu); m.Lueur.TriDehors(A + ht * 0.45f, B + ht * 0.45f, p + n * 0.05f + ht, o, feu);
            // Lèvre de pierre qui coupe la fente.
            Bloc(m.Solide, rng, new Transform3D(new Basis(x, Vector3.Up, x.Cross(Vector3.Up)), p + n * 0.12f + bas * 0.62f), V(w * 1.5f, 0.13f, 0.24f), (_, q) => Nu(col, 1.1f + 0.2f * q.Y), 9);
        }
        // Colonnes tombées, moignons devant l'ouverture.
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Pi / 2 + (i - 3) * 0.42f + rng.R(-0.1f, 0.1f), d = rng.R(9.5f, 14f); if (i == 3) continue; var p = Rond(a, i % 2 == 0 ? d : Mathf.Min(d, 12.3f));   // couchée, elle reste dans l’emprise
            if (i % 2 == 0) { Colonne(m.Solide, rng, p, c, rng.R(0.6f, 2.4f), col, false); continue; }
            var f = new Facettes(); Colonne(f, rng, Vector3.Zero, c, rng.R(2.5f, 4.5f), col, true, 0); m.Solide.Ajoute(f, new Transform3D(new Basis(Vector3.Up, rng.R(0, 6)) * new Basis(Vector3.Right, 1.5f), p + V(0, 0.4f, 0)));
        }
        // Foyer : dalle sonore, là où tous les tuyaux se répondent.
        int de = m.Solide.V.Count; var pav = Pierre(rng, Nu(col, 0.95f), Mousse, 0.2f, 0.3f);
        Dalle(m.Solide, rng, new Transform3D(Basis.Identity, V(0, 0.22f, 0)), 2.5f, 2.5f, 2.6f, pav, 9);
        for (int i = 0; i < 11; i++) { float a = i * Mathf.Tau / 11; Dalle(m.Solide, rng, new Transform3D(Vers(a), Rond(a, 4.1f, rng.R(0.06f, 0.16f))), 1.05f, 1.15f, 2.3f, pav, 6); }
        Signe(m, de, m.Solide.V.Count, rng.Un(Spirale, Fendu), V(0, 4, 0), Vector3.Down, V(0, 0, -1), 3.4f, Alpha(feu, 0.05f), 0.15f);
        for (int i = 0; i < 11; i += 2) { float a = i * Mathf.Tau / 11; Signe(m, de, m.Solide.V.Count, rng.Next(8), Rond(a, 4.1f, 4), Vector3.Down, -Rond(a, 1), 1.2f, Alpha(feu, 0.3f), 0.08f); }
        m.Coeur = V(0, 0.22f, 0);
    }

    // ---------- Noms, récits, biomes ----------

    static string Tire(Random rng, params string[] t) => t[rng.Next(t.Length)];

    public static string Nom(GenreMystere g, Random rng) => g switch
    {
        >= GenreMystere.CarcasseHabitee => NomNoye(g, rng),
        GenreMystere.CouveeNoyee or GenreMystere.OeilDeLAbime => NomMarin(g, rng),
        GenreMystere.Atelier => Tire(rng, "L’Atelier", "Le Métier", "La Table des coutures", "L’Inachevée", "Là où l’on vous a faits"),
        GenreMystere.CercleDePierres => Tire(rng, "Les Dormeurs", "Le Conseil muet", "La Ronde", "Les Neuf Absents", "Le Cercle des Témoins", "L’Assemblée", "Ceux qui attendent"),
        GenreMystere.OssuaireGeant => Tire(rng, "La Côte du Titan", "La Nef d’os", "Le Grand Gisant", "La Bête recousue", "Le Dernier Pas", "L’Échine", "Celui qui est tombé"),
        GenreMystere.ArbreMonde => Tire(rng, "Le Pilier vert", "La Mère des racines", "L’Arbre-Veilleur", "La Voûte vivante", "Le Très-Vieux", "Celui qui tient le ciel"),
        GenreMystere.Monolithe => Tire(rng, "L’Aiguille", "La Page noire", "Le Doigt levé", "La Stèle sans ombre", "Le Compte", "La Pierre qui sait", "L’Entaille"),
        GenreMystere.Nid => Tire(rng, "Le Berceau", "La Couvée", "Le Nid sans mère", "Les Impatients", "La Ponte tardive", "Le Creux des crocs"),
        GenreMystere.Meteore => Tire(rng, "La Graine noire", "Le Tombé", "La Nuit de feu", "L’Œuf du ciel", "Le Visiteur", "La Plaie"),
        GenreMystere.Arche => Tire(rng, "Le Seuil", "La Porte sans mur", "Le Passage", "Les Bras ouverts", "L’Arche des Partis", "Le Joug"),
        GenreMystere.Statue => Tire(rng, "Le Premier Essai", "Le Roi rapiécé", "L’Idole aux coutures", "La Bête modèle", "Celui qui regarde", "Le Gardien défait"),
        GenreMystere.Epave => Tire(rng, "La Coque", "Le Ventre échoué", "La Nacelle", "Celle qui les portait", "L’Arrivée", "Le Vaisseau de corne"),
        GenreMystere.Puits => Tire(rng, "La Gorge", "La Paume", "Le Puits renversé", "La Bouche du monde", "L’Œil d’en bas", "La Main fermée"),
        GenreMystere.JardinDeCristal => Tire(rng, "Le Jardin rangé", "La Dormeuse de verre", "Les Parterres", "La Moisson froide", "Le Verger de verre", "Le Compte des saisons"),
        _ => Tire(rng, "Les Orgues", "Le Grand Souffle", "Les Tuyaux du vent", "La Voix de basalte", "Le Chœur vide", "La Gamme"),
    };

    public static string Recit(GenreMystere g, Random rng) => g switch
    {
        >= GenreMystere.CarcasseHabitee => RecitNoye(g, rng),
        GenreMystere.CouveeNoyee or GenreMystere.OeilDeLAbime => RecitMarin(g, rng),
        GenreMystere.Atelier => Tire(rng,
            "Elle pend là, à moitié vêtue. Les fils sont encore tendus : quelqu’un tire dessus.",
            "Un harnais vide, au bout de la table. Il est à votre taille.",
            "Six crânes rangés par ordre de grandeur. La septième place est propre.",
            "Le fil est du même turquoise que sous votre peau. La dernière couture n’est pas sèche."),
        GenreMystere.CercleDePierres => Tire(rng,
            "Chaque pierre porte un signe : une griffe, une aile, un œil. La place du dernier est vide.",
            "Elles sont tournées vers le centre, comme penchées sur une table. Ce qu’on y posait respirait encore.",
            "L’herbe ne pousse pas entre les dalles. Quelqu’un, ici, choisissait.",
            "Les entailles sont à hauteur de mufle. Elles n’ont pas été gravées pour des mains."),
        GenreMystere.OssuaireGeant => Tire(rng,
            "Les côtes d’une bête, les reins d’une autre. La jointure est nette, et l’os a repris.",
            "Il était trop grand pour ce monde. On l’a laissé marcher quand même.",
            "Au milieu de la cage, quelque chose bat encore. Très lentement.",
            "Les mêmes points de couture que sous votre peau."),
        GenreMystere.ArbreMonde => Tire(rng,
            "Ses racines ne boivent pas. Elles tiennent quelque chose fermé.",
            "Sous l’écorce, des lignes régulières. Il n’a pas poussé : il a été dessiné.",
            "Il était là avant la première bête. Il se souvient de la main qui l’a planté.",
            "Dans le creux, la lumière baisse quand on s’approche, puis revient. Comme une paupière."),
        GenreMystere.Monolithe => Tire(rng,
            "Une liste. Œil, griffe, échine, aile. Plus bas, des lignes entières ont été grattées.",
            "La pierre est tiède et sans une fissure. Autour, tout s’est agenouillé.",
            "Le dernier signe est frais. Il vous ressemble.",
            "Les éclats du sommet ne sont jamais retombés. Ils attendent la suite."),
        GenreMystere.Nid => Tire(rng,
            "Tous les œufs sont pareils. Aucune des coquilles ouvertes n’a laissé les mêmes traces.",
            "Les plumes sont trop longues pour un oiseau. Et rien, ici, n’a couvé depuis longtemps.",
            "La coque est cousue de l’intérieur.",
            "Ils sont chauds. Personne ne les garde, ou bien vous n’avez rien vu."),
        GenreMystere.Meteore => Tire(rng,
            "Ce n’était pas une pierre. Les pierres n’ont pas de dedans.",
            "Ce qui dort là n’a pas été terminé. On l’a envoyé tout de même.",
            "Le sol a brûlé en cercle parfait. Il en est tombé d’autres, sur d’autres mondes.",
            "Une graine, lancée de très loin, par quelqu’un qui visait bien."),
        GenreMystere.Arche => Tire(rng,
            "Rien ne change de l’autre côté. C’est votre ombre qui met un instant à suivre.",
            "Des milliers de pas ont creusé le seuil. Tous vont dans le même sens.",
            "La pierre a cédé un jour. On l’a recousue, comme le reste.",
            "Les bêtes font un détour pour ne pas passer dessous. Sauf vous."),
        GenreMystere.Statue => Tire(rng,
            "Une tête prise à l’un, des bras pris à l’autre. Ils ont d’abord essayé dans la pierre.",
            "Les coutures luisent plus fort quand vous approchez.",
            "Au pied du colosse, des centaines de petites offrandes : dents, sabots, écailles. Des pièces de rechange.",
            "Ce n’est pas un dieu. C’est un modèle."),
        GenreMystere.Epave => Tire(rng,
            "La coque est faite d’os et de corne. On ne l’a pas construite : on l’a élevée.",
            "Des alvéoles vides, par centaines. Il y en a une à votre taille.",
            "Elle n’est pas tombée. Elle s’est posée, elle a ouvert son flanc, et elle est morte.",
            "Le berceau est encore chaud."),
        GenreMystere.Puits => Tire(rng,
            "Ce qu’on y jette remonte, un peu différent.",
            "Du fond vient un bruit de métier à tisser.",
            "La planète est creuse, ou bien quelqu’un y habite.",
            "La margelle est usée par des langues. On venait y boire la lumière."),
        GenreMystere.JardinDeCristal => Tire(rng,
            "Rien ne pousse aussi droit tout seul. Quelqu’un revenait compter les rangs.",
            "Elle s’est couchée là pour une nuit. Le verre a mis des siècles à la couvrir.",
            "Dans chaque lame, une forme prise. Des essais que l’on n’a pas voulu jeter.",
            "Les cristaux tintent dans l’ordre où l’on passe. Le jardin garde le compte."),
        _ => Tire(rng,
            "Quand le vent tombe, les tuyaux continuent. Ils appellent quelque chose par son nom.",
            "Quatre notes, toujours les mêmes. Les bêtes d’ici naissent en les sachant.",
            "Du centre, on entend un souffle qui n’est pas le vent.",
            "La gamme s’arrête avant la fin. La dernière colonne n’a pas été taillée."),
    };

    /// <summary>Biomes où le lieu peut apparaître.</summary>
    public static Zone[] Biomes(GenreMystere g) => g switch
    {
        >= GenreMystere.CouveeNoyee => Array.Empty<Zone>(),   // sous la mer, placés par PlaceLieuxMarins
        GenreMystere.CercleDePierres => new[] { Zone.Prairie, Zone.Bosquet, Zone.Neige, Zone.Marais },
        GenreMystere.OssuaireGeant => new[] { Zone.Desert, Zone.Savane, Zone.Neige, Zone.Marais },
        GenreMystere.ArbreMonde => new[] { Zone.Bosquet, Zone.Jungle, Zone.Prairie, Zone.Champignons },
        GenreMystere.Monolithe => new[] { Zone.Prairie, Zone.Desert, Zone.Neige, Zone.Savane, Zone.Marais, Zone.Lagon },
        GenreMystere.Nid => new[] { Zone.Savane, Zone.Jungle, Zone.Marais, Zone.Lagon, Zone.Champignons },
        GenreMystere.Meteore => new[] { Zone.Desert, Zone.Savane, Zone.Neige, Zone.Prairie },
        GenreMystere.Arche => new[] { Zone.Lagon, Zone.Desert, Zone.Savane, Zone.Prairie, Zone.Jungle },
        GenreMystere.Statue => new[] { Zone.Jungle, Zone.Desert, Zone.Marais, Zone.Bosquet },
        GenreMystere.Epave => new[] { Zone.Lagon, Zone.Marais, Zone.Desert, Zone.Champignons, Zone.Neige },
        GenreMystere.Puits => new[] { Zone.Champignons, Zone.Marais, Zone.Bosquet, Zone.Savane },
        GenreMystere.JardinDeCristal => new[] { Zone.Neige, Zone.Champignons, Zone.Desert, Zone.Lagon },
        _ => new[] { Zone.Marais, Zone.Prairie, Zone.Neige, Zone.Savane, Zone.Lagon },
    };
}
