using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Touffe de champignons qui éclaire : seule lumière des profondeurs. Position : x et z dans le plan du massif, y = altitude.</summary>
public class Foyer { public Vector3 P, Vers; public Color Teinte; public float Portee, Force; public int Id; public bool Grand; }

/// <summary>Ce qu'il faut savoir d'un massif avant d'en mailler un morceau : la carte de ses vides et ses foyers. Calculé une fois, hors du fil principal.</summary>
public class Entrailles
{
    public readonly Massif M; public readonly Planete Pl; public readonly List<Foyer> Foyers = new();
    /// <summary>Côté d'un tronçon, et de ses cellules (m).</summary>
    public const float C = 1.2f, Cote = C * N; public const int N = 20;
    const float PasCarte = 1.5f; readonly int _n; readonly float _o; readonly float[] _w;
    public readonly List<(int i, int j, bool bouche)> Troncons = new();

    public Entrailles(Planete pl, Massif m)
    {
        Pl = pl; M = m; _o = -m.A * 1.18f; _n = Mathf.CeilToInt(-2 * _o / PasCarte) + 1; _w = new float[_n * _n];
        for (int i = 0; i < _n; i++) for (int j = 0; j < _n; j++) _w[i * _n + j] = m.Lit(new Vector2(_o + i * PasCarte, _o + j * PasCarte), out var c) ? c.W : -9f;
        int b = Mathf.CeilToInt(m.A * 1.18f / Cote);
        for (int i = -b; i < b; i++) for (int j = -b; j < b; j++)
        {
            bool vide = false, bouche = false;
            for (float x = i * Cote - C; x <= (i + 1) * Cote + C && !(vide && bouche); x += PasCarte) for (float y = j * Cote - C; y <= (j + 1) * Cote + C; y += PasCarte)
            {
                var q = new Vector2(x, y); vide |= Libre(q) > -2.2f; foreach (var e in m.Entrees) bouche |= q.DistanceSquaredTo(e.P) < 1600f && e.Ecart(q) < 4f;
            }
            if (vide || bouche) Troncons.Add((i, j, bouche));
        }
        PlaceFoyers();
    }

    /// <summary>Distance à la paroi, lue sur la carte.</summary>
    public float Libre(Vector2 q) { int i = Mathf.RoundToInt((q.X - _o) / PasCarte), j = Mathf.RoundToInt((q.Y - _o) / PasCarte); return i < 0 || j < 0 || i >= _n || j >= _n ? -9f : _w[i * _n + j]; }

    /// <summary>Se voit-on d'un point à l'autre sans traverser la roche ?</summary>
    public bool EnVue(Vector2 a, Vector2 b)
    {
        float d = a.DistanceTo(b); int n = Mathf.CeilToInt(d / 1.8f);
        for (int i = 1; i < n; i++) if (Libre(a.Lerp(b, i / (float)n)) < -0.5f) return false;
        return true;
    }

    static readonly Color Froid = new(0.27f, 0.53f, 0.51f), Vert = new(0.42f, 0.51f, 0.29f), Bleu = new(0.28f, 0.38f, 0.60f);

    void PlaceFoyers()
    {
        var r = new Random(M.Graine * 7 + 5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        // Une teinte domine le massif, une autre se glisse par endroits.
        var t1 = Froid.Lerp(Vert, R(0, 0.45f)); var t2 = r.NextDouble() < 0.5 ? Bleu : Vert;
        void Pose(Vector2 q, float portee, float force, bool grand)
        {
            if (!M.Lit(q, out var c) || c.W < 0.35f || c.S < 13f || Foyers.Any(o => new Vector2(o.P.X, o.P.Z).DistanceTo(q) < (grand ? 7.5f : 6f))) return;
            if (M.EntreePres(q, 1f) != null) return;
            Foyers.Add(new Foyer { Id = Foyers.Count, P = new Vector3(q.X, c.F + (grand ? 1.5f : 0.75f), q.Y), Teinte = r.NextDouble() < 0.2 ? t2 : t1, Portee = portee, Force = force * R(0.8f, 1.15f), Grand = grand });
        }
        foreach (var o in M.Salles)
        {
            int n = o.Majeure ? 26 : 7;
            for (int i = 0; i < n; i++) { float a = i * 2.4f + R(-0.3f, 0.3f), l = o.Majeure ? Mathf.Sqrt((i + 1f) / n) : R(0.6f, 0.95f); Pose(o.P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (o.R - 1f) * l, o.Majeure ? 17f : 12f, o.Majeure ? 1.5f : 1.15f, o.Majeure || i == 0); }
        }
        foreach (var g in M.Galeries)
        {
            float s = R(5, 9); float cote = r.NextDouble() < 0.5 ? 1 : -1;
            for (int i = 1; i < g.P.Count; i++)
            {
                s -= g.P[i].DistanceTo(g.P[i - 1]); if (s > 0) continue; s = R(9.5f, 15f); cote = r.NextDouble() < 0.75 ? -cote : cote;
                var u = (g.P[i] - g.P[i - 1]).Normalized(); var v = new Vector2(-u.Y, u.X) * cote;
                for (float l = g.L[i] + 1f; l > 0.8f; l -= 0.3f) if (M.Lit(g.P[i] + v * l, out var c) && c.W > 0.6f) { Pose(g.P[i] + v * l, g.Large ? 13f : 10f, g.Large ? 1.2f : 1f, false); break; }
            }
        }
    }

    /// <summary>Un tronçon prêt à poser : roche des galeries, terrain refait aux entrées, collisions. Coordonnées de la planète.</summary>
    public class Piece
    {
        public readonly List<Vector3> V = new(), N = new(); public readonly List<Color> C = new(); public readonly List<Vector2> U = new(); public readonly List<float> L = new();
        public readonly Facettes Terre = new(); public readonly List<Vector3> Corps = new(); public Vector3 Centre;

        public ArrayMesh Maillage(Material mat)
        {
            var m = new ArrayMesh(); if (V.Count == 0) return m; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = V.ToArray(); a[(int)Mesh.ArrayType.Normal] = N.ToArray(); a[(int)Mesh.ArrayType.Color] = C.ToArray(); a[(int)Mesh.ArrayType.TexUV] = U.ToArray(); a[(int)Mesh.ArrayType.Custom0] = L.ToArray();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)); m.SurfaceSetMaterial(0, mat);
            return m;
        }
    }

    // ---------- Lumière cuite ----------

    /// <summary>Lumière reçue des foyers en un point de la paroi.</summary>
    Vector3 Eclaire(List<Foyer> pres, Vector3 p, Vector3 n)
    {
        var s = Vector3.Zero; var q = new Vector2(p.X, p.Z);
        foreach (var f in pres)
        {
            var v = f.P + Vector3.Up * 0.4f - p; float d2 = v.LengthSquared(); if (d2 > f.Portee * f.Portee) continue;
            float d = Mathf.Sqrt(d2), k = 1f - d2 / (f.Portee * f.Portee); k = k * k / (1f + d2 / 9f) * f.Force * (0.28f + 0.72f * Mathf.Max(0, n.Dot(v / Mathf.Max(d, 0.05f)))); if (k < 0.002f) continue;
            if (d > 2.5f && !EnVue(q + new Vector2(n.X, n.Z) * 0.8f, new Vector2(f.P.X, f.P.Z))) continue;
            s += new Vector3(f.Teinte.R, f.Teinte.G, f.Teinte.B) * k;
        }
        return s;
    }

    public static float Jour(float s) => Mathf.Exp(-Mathf.Max(0, s - 2.5f) / 5.2f);

    // ---------- Maillage ----------

    /// <summary>Maille un tronçon. Les sommets ne dépendent que de la grille commune : deux tronçons voisins se raccordent exactement.</summary>
    public Piece Taille(int ti, int tj)
    {
        var p = new Piece(); int g = M.Graine; const int L = N + 3; float R = Pl.Rayon; int oi = ti * N - 1, oj = tj * N - 1;
        var milieu = new Vector2((ti + 0.5f) * Cote, (tj + 0.5f) * Cote); p.Centre = M.Plan.De(milieu) * (R + M.Plaine);
        var pres = Foyers.Where(f => new Vector2(f.P.X, f.P.Z).DistanceTo(milieu) < f.Portee + Cote * 0.75f).ToList(); var entree = M.Entrees.FirstOrDefault(e => e.P.DistanceTo(milieu) < 60f && Bord(e, milieu) < 4f);
        // Colonnes : coupe du réseau et altitude du terrain, une fois pour toutes les hauteurs.
        var co = new Coupe[L * L]; var qs = new Vector2[L * L]; var ter = new float[L * L]; float bas = 1e9f, haut = -1e9f;
        for (int i = 0; i < L; i++) for (int k = 0; k < L; k++)
        {
            int a = oi + i, b = oj + k, x = i * L + k; var q = qs[x] = new Vector2((a + 0.5f * (Bruit.Alea(a, b, g) - 0.5f)) * C, (b + 0.5f * (Bruit.Alea(a, b, g + 1) - 0.5f)) * C);
            if (!M.Lit(q, out co[x])) co[x] = new Coupe { W = -9, F = M.Plaine, H = 3, R = 3, S = 60 };
            ter[x] = 1e6f;
            if (entree != null)
            {
                var d = M.Plan.De(q); float e = entree.Ecart(q); ter[x] = Pl.Altitude(d) - (e < 0 && Pl.Coupe(d) ? 0f : 0.10f);
                if (e < 4.2f) { bas = Mathf.Min(bas, ter[x]); haut = Mathf.Max(haut, ter[x]); }
            }
            if (co[x].W > -2.5f) { bas = Mathf.Min(bas, co[x].F); haut = Mathf.Max(haut, co[x].Voute); }
        }
        if (bas > haut) return p;
        int y0 = Mathf.FloorToInt(bas / C) - 2, ny = Mathf.CeilToInt(haut / C) + 3 - y0;
        int I(int i, int y, int k) => (i * L + k) * ny + y;
        float Alt(int i, int y, int k) => (y0 + y + 0.45f * (Bruit.Alea(oi + i, y0 + y, oj + k, g + 2) - 0.5f)) * C;
        float Champ(Vector2 q, float y, in Coupe c, float t, out int genre)
        {
            float v = M.Vide(q, y, c); genre = 0; if (t > 1e5f) return -v;
            float s = (y - t) * 0.75f; genre = 1; float po = M.Porche(entree, q, y, c, v); if (po < s) genre = 2;
            if (po < 5f) { float h = Mathf.Max(1.6f - Mathf.Abs(s - po), 0); s = Mathf.Min(s, po) - h * h / 6.4f; }
            if (-v > s) { genre = 0; return -v; } return s;
        }
        var ch = new float[L * L * ny];
        for (int i = 0; i < L; i++) for (int k = 0; k < L; k++) { int x = i * L + k; for (int y = 0; y < ny; y++) ch[I(i, y, k)] = co[x].W < -6f && entree == null ? -5f : Champ(qs[x], Alt(i, y, k), co[x], ter[x], out _); }
        // Un sommet par cellule traversée : la moyenne des passages.
        var som = new Vector3[(L - 1) * (L - 1) * (ny - 1)]; var plein = new bool[som.Length]; int J(int i, int y, int k) => (i * (L - 1) + k) * (ny - 1) + y;
        Vector3 Pt(int i, int y, int k) { var q = qs[i * L + k]; return new Vector3(q.X, Alt(i, y, k), q.Y); }
        for (int i = 0; i < L - 1; i++) for (int k = 0; k < L - 1; k++) for (int y = 0; y < ny - 1; y++)
        {
            var acc = Vector3.Zero; int n = 0;
            for (int e = 0; e < 12; e++)
            {
                int ax = e >> 2, u = e & 1, v = (e >> 1) & 1, x0 = i + (ax == 0 ? 0 : u), yy = y + (ax == 1 ? 0 : ax == 0 ? u : v), z0 = k + (ax == 2 ? 0 : v);
                int x1 = x0 + (ax == 0 ? 1 : 0), y1 = yy + (ax == 1 ? 1 : 0), z1 = z0 + (ax == 2 ? 1 : 0); float a = ch[I(x0, yy, z0)], b = ch[I(x1, y1, z1)];
                if (a < 0 == b < 0) continue; acc += Pt(x0, yy, z0).Lerp(Pt(x1, y1, z1), a / (a - b)); n++;
            }
            if (n > 0) { som[J(i, y, k)] = acc / n; plein[J(i, y, k)] = true; }
        }
        Vector3 Monde(Vector3 a) => M.Plan.De(new Vector2(a.X, a.Z)) * (R + a.Y);
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            var nr = (c - a).Cross(b - a); if (nr.LengthSquared() < 1e-9f) return; nr = nr.Normalized();
            var m = (a + b + c) / 3f; var q = new Vector2(m.X, m.Z); if (!M.Lit(q, out var cp)) cp = new Coupe { W = -9, S = 60, F = M.Plaine, H = 3, R = 3 };
            int genre = 0; float t = 1e6f; var d = M.Plan.De(q);
            if (entree != null) { t = Pl.Altitude(d); Champ(q, m.Y, cp, t, out genre); if (genre == 1 && (Mathf.Abs(m.Y - t) > 1.4f && cp.W > -1f)) genre = 0; if (genre == 1 && entree.Ecart(q) > 3.4f && !Pl.Coupe(d)) return; }
            Vector3 A = Monde(a), B = Monde(b), D = Monde(c); p.Corps.Add(A); p.Corps.Add(B); p.Corps.Add(D);
            float nu = 0.86f + 0.28f * Bruit.Alea(Mathf.RoundToInt(m.X * 7), Mathf.RoundToInt(m.Y * 7), Mathf.RoundToInt(m.Z * 7), g + 6);
            if (genre != 0) { p.Terre.Tri(A, B, D, genre == 2 ? Facettes.Nuance(Dehors(nr, m), nu) : TeinteSol(A, d, nr, nu), genre == 2 ? Facettes.Nuance(Dehors(nr, m), nu) : TeinteSol(B, d, nr, nu), genre == 2 ? Facettes.Nuance(Dehors(nr, m), nu) : TeinteSol(D, d, nr, nu)); return; }
            var col = Facettes.Nuance(Roche(nr, m), nu); float j = Jour(cp.S); Som(A, a); Som(B, b); Som(D, c);
            void Som(Vector3 w, Vector3 l) { var lu = Eclaire(pres, l, nr); p.V.Add(w); p.N.Add((M.Plan.X * nr.X + d * nr.Y + M.Plan.Z * nr.Z).Normalized()); p.C.Add(col); p.U.Add(new Vector2(j, 0)); p.L.Add(lu.X); p.L.Add(lu.Y); p.L.Add(lu.Z); p.L.Add(0); }
        }
        for (int i = 1; i <= N; i++) for (int k = 1; k <= N; k++) for (int y = 1; y < ny - 1; y++)
        {
            float a = ch[I(i, y, k)]; bool s = a < 0;
            void Quad(int j0, int j1, int j2, int j3, bool envers)
            {
                if (!plein[j0] || !plein[j1] || !plein[j2] || !plein[j3]) return; Vector3 A = som[j0], B = som[j1], D = som[j2], E = som[j3];
                // Le sens vient de la grille, jamais de la forme du triangle : un repli de la roche ne fait pas de trou.
                if (s != envers) (B, E) = (E, B);
                if (A.DistanceSquaredTo(D) < B.DistanceSquaredTo(E)) { Tri(A, B, D); Tri(A, D, E); } else { Tri(A, B, E); Tri(B, D, E); }
            }
            if (s != ch[I(i + 1, y, k)] < 0) Quad(J(i, y - 1, k - 1), J(i, y, k - 1), J(i, y, k), J(i, y - 1, k), false);
            if (s != ch[I(i, y + 1, k)] < 0) Quad(J(i - 1, y, k - 1), J(i, y, k - 1), J(i, y, k), J(i - 1, y, k), true);
            if (s != ch[I(i, y, k + 1)] < 0) Quad(J(i - 1, y - 1, k), J(i, y - 1, k), J(i, y, k), J(i - 1, y, k), false);
        }
        Garnit(p, pres, ti, tj);
        return p;
    }

    static float Bord(Entree e, Vector2 milieu) => e.Ecart(milieu) - Cote * 0.72f;

    Color TeinteSol(Vector3 p, Vector3 d, Vector3 nr, float nu)
    {
        Span<float> w = stackalloc float[Biomes.Nb]; Pl.Poids(d, w, out _); var n = (M.Plan.X * nr.X + d * nr.Y + M.Plan.Z * nr.Z).Normalized();
        return Pl.Couleur(p, w, Pl.Mer(d), Pl.Sentier(d), n, 0.5f + 0.5f * nu);
    }

    /// <summary>Roche des porches : celle de la montagne, lichens sur le dessus.</summary>
    static Color Dehors(Vector3 n, Vector3 p) => new Color(0.225f, 0.235f, 0.26f).Lerp(new Color(0.27f, 0.27f, 0.215f), Bruit.Lisse(0.55f, 0.85f, n.Y) * 0.7f);

    /// <summary>Roche du dedans : bancs sombres, sol poussiéreux.</summary>
    static Color Roche(Vector3 n, Vector3 p)
    {
        float banc = Mathf.Sin(p.Y * 2.1f + 1.4f * Bruit.Perlin(p / 9f, 3)); var c = new Color(0.30f, 0.305f, 0.335f).Lerp(new Color(0.37f, 0.35f, 0.335f), 0.5f + 0.5f * banc);
        return c.Lerp(new Color(0.40f, 0.365f, 0.325f), Bruit.Lisse(0.62f, 0.9f, n.Y) * 0.8f);
    }

    // ---------- Décor des profondeurs ----------

    void Garnit(Piece p, List<Foyer> pres, int ti, int tj)
    {
        var r = new Random(M.Graine * 31 + ti * 733 + tj * 97); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); Vector2 Tire() => new((ti + R(0, 1)) * Cote, (tj + R(0, 1)) * Cote);
        var f = new Facettes(); var pierre = new Color(0.335f, 0.33f, 0.345f);
        // Stalactites, par grappes, là où la voûte est haute ; quelques-unes ont coulé jusqu'à former leur pendant.
        for (int i = 0; i < 70; i++)
        {
            var q = Tire(); if (Libre(q) < 0.6f || Bruit.Perlin(q.X / 6f, q.Y / 6f, M.Graine + 41) < 0.02f || !M.Lit(q, out var c) || c.W < 0.6f || c.S < 3.5f) continue;
            float v = M.Plafond(q, c) + 0.7f, l = (v - c.F) * R(0.08f, 0.32f) * (c.H > 14f ? 1.25f : 1f); l = Mathf.Min(l, v - c.F - Mathf.Max(2.7f, c.H * (c.R > 4.2f && c.H > 8f ? 0.86f : 0.66f))); if (l < 0.5f) continue;
            float ray = l * R(0.09f, 0.16f) + 0.06f; var a = new Vector3(q.X, v + 0.5f, q.Y); var b = a + new Vector3(R(-0.12f, 0.12f) * l, -l - 0.5f, R(-0.12f, 0.12f) * l);
            f.Tube(new[] { a, a.Lerp(b, 0.35f), a.Lerp(b, 0.72f), b }, new[] { ray * 1.7f, ray, ray * 0.55f, 0f }, 5, Facettes.Nuance(pierre, R(0.85f, 1.15f)), r, 0.2f, 0.12f);
            if (l < 1.6f || c.W > 2.4f && c.H < 14f || r.NextDouble() < 0.4 || M.Galeries.Any(g => g.P.Any(x => x.DistanceTo(q) < (g.Large ? 5f : 2.6f)))) continue;   // jamais au milieu d'un passage
            float h = l * R(0.25f, 0.5f), rs = ray * R(1.3f, 1.9f); var s = new Vector3(q.X, c.F - 0.3f, q.Y); f.Tube(new[] { s, s + Vector3.Up * (h * 0.5f + 0.3f), s + Vector3.Up * (h + 0.3f) }, new[] { rs * 1.5f, rs * 0.8f, 0f }, 6, Facettes.Nuance(pierre, R(0.8f, 1.05f)), r, 0.2f, 0.12f);
        }
        int durs = f.V.Count;
        // Blocs tombés, au pied des parois.
        for (int i = 0; i < 26; i++)
        {
            var q = Tire(); if (Libre(q) is < 0.1f or > 2.6f || !M.Lit(q, out var c) || c.W is < 0.2f or > 1.8f || c.S < 5f) continue;
            float t = Mathf.Lerp(0.18f, 0.75f, Mathf.Pow(R(0, 1), 2)) * (c.H > 8f ? 1.4f : 1f); Bloc(f, r, new Vector3(q.X, c.F + t * 0.25f, q.Y), t, Facettes.Nuance(pierre, R(0.75f, 1.05f)));
        }
        // Éboulis de part et d'autre des bouches : ils cachent le raccord avec la pente.
        foreach (var e in M.Entrees)
        {
            if (e.P.DistanceTo(new Vector2((ti + 0.5f) * Cote, (tj + 0.5f) * Cote)) > 45f) continue; var re = new Random(M.Graine + (int)(e.P.X * 13)); float Q(float a, float b) => a + (float)re.NextDouble() * (b - a); var v = new Vector2(-e.U.Y, e.U.X); float l = e.G.L[0];
            for (int i = 0; i < 26; i++)
            {
                float cote = i % 2 == 0 ? 1 : -1, t = Mathf.Lerp(0.35f, l * 0.42f, Mathf.Pow(Q(0, 1), 2.2f)), s = Q(-6f, 7f); var q = e.P + v * cote * (l + t * 0.6f + Q(0.2f, 5.5f)) + e.U * s; int graine = re.Next();
                if (Mathf.FloorToInt(q.X / Cote) != ti || Mathf.FloorToInt(q.Y / Cote) != tj || Libre(q) > 0.3f) continue; var d = M.Plan.De(q); float h = Pl.Altitude(d);
                var b = new Facettes(); Bloc(b, new Random(graine), new Vector3(q.X, h + t * 0.12f, q.Y), t, Dehors(Vector3.Right, default)); for (int k = 0; k < b.V.Count; k += 3) { Vector3 Mo(Vector3 a) => M.Plan.De(new Vector2(a.X, a.Z)) * (Pl.Rayon + a.Y); Vector3 A = Mo(b.V[k]), B = Mo(b.V[k + 1]), D = Mo(b.V[k + 2]); p.Terre.Tri(A, B, D, b.C[k]); if (t > 0.6f) { p.Corps.Add(A); p.Corps.Add(B); p.Corps.Add(D); } }
            }
        }
        foreach (var e in Foyers) if (Mathf.FloorToInt(e.P.X / Cote) == ti && Mathf.FloorToInt(e.P.Z / Cote) == tj) Touffe(f, e);
        float R0 = Pl.Rayon;
        for (int i = 0; i < f.V.Count; i += 3)
        {
            var m = (f.V[i] + f.V[i + 1] + f.V[i + 2]) / 3f; var q = new Vector2(m.X, m.Z); float s = M.Lit(q, out var c) ? c.S : 60f, j = Jour(s); var d = M.Plan.De(q);
            for (int k = 0; k < 3; k++)
            {
                var l = f.V[i + k]; var n = f.N[i + k]; var co = f.C[i + k]; float propre = 1f - co.A; var lu = Eclaire(pres, l, n); p.V.Add(M.Plan.De(new Vector2(l.X, l.Z)) * (R0 + l.Y)); p.N.Add((M.Plan.X * n.X + d * n.Y + M.Plan.Z * n.Z).Normalized());
                co.A = 1; p.C.Add(co); p.U.Add(new Vector2(j, 0)); p.L.Add(lu.X); p.L.Add(lu.Y); p.L.Add(lu.Z); p.L.Add(propre); if (i < durs) p.Corps.Add(p.V[^1]);
            }
        }
    }

    static void Bloc(Facettes f, Random r, Vector3 c, float t, Color col)
    {
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a); const int n = 5; float ph = R(0, 6.28f); var bas = new Vector3[n]; var haut = new Vector3[n];
        for (int i = 0; i < n; i++) { float a = ph + i * Mathf.Tau / n + R(-0.25f, 0.25f), l = t * R(0.8f, 1.2f); bas[i] = c + new Vector3(Mathf.Cos(a) * l, -t * 0.7f, Mathf.Sin(a) * l); haut[i] = c + new Vector3(Mathf.Cos(a + 0.3f) * l * 0.62f, t * R(0.25f, 0.75f), Mathf.Sin(a + 0.3f) * l * 0.62f); }
        var som = c + Vector3.Up * t * R(0.5f, 0.8f);
        for (int i = 0; i < n; i++) { int k = (i + 1) % n; f.TriDehors(bas[i], bas[k], haut[i], c, Facettes.Nuance(col, R(0.85f, 1.1f))); f.TriDehors(bas[k], haut[k], haut[i], c, Facettes.Nuance(col, R(0.85f, 1.1f))); f.TriDehors(haut[i], haut[k], som, c, Facettes.Nuance(col, R(0.95f, 1.2f))); }
    }

    /// <summary>Une touffe : pieds tordus, chapeaux affaissés, lames qui luisent par-dessous.</summary>
    void Touffe(Facettes f, Foyer e)
    {
        var r = new Random(M.Graine + e.Id * 977); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); int n = e.Grand ? 7 : 6; float etale = e.Grand ? 2.1f : 1.1f;
        var chair = new Color(0.40f, 0.36f, 0.35f); var peau = new Color(0.25f, 0.21f, 0.22f).Lerp(e.Teinte, 0.12f);
        for (int i = 0; i < n; i++)
        {
            float a = i * 2.4f + R(-0.4f, 0.4f), l = etale * Mathf.Sqrt((i + 0.2f) / n); var q = new Vector2(e.P.X + Mathf.Cos(a) * l, e.P.Z + Mathf.Sin(a) * l); if (!M.Lit(q, out var c) || c.W < 0.05f) continue;
            float h = (e.Grand ? 2.5f : 1.05f) * Mathf.Lerp(1f, 0.35f, i / (float)n) * R(0.8f, 1.2f), t = h * R(0.30f, 0.46f); var pied = new Vector3(q.X, c.F - 0.1f, q.Y); var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * h * R(0.05f, 0.30f); var v = new Vector3(-u.Z, 0, u.X) * R(-0.8f, 0.8f);
            var tete = pied + Vector3.Up * h + u; f.Tube(new[] { pied, pied + Vector3.Up * h * 0.35f + u * 0.1f + v * 0.5f, pied + Vector3.Up * h * 0.72f + u * 0.45f + v * 0.3f, tete }, new[] { h * 0.085f, h * 0.055f, h * 0.045f, h * 0.05f }, 5, Facettes.Nuance(chair, R(0.7f, 1f)) with { A = 0.93f }, r, 0.2f, 0.15f);
            Chapeau(f, r, tete, (Vector3.Up + u.Normalized() * R(0.1f, 0.45f)).Normalized(), t, peau, e.Teinte);
        }
    }

    static void Chapeau(Facettes f, Random r, Vector3 o, Vector3 haut, float t, Color peau, Color lueur)
    {
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a); const int n = 8; var b = Planete.Base(haut); float ph = R(0, 6.28f); var bord = new Vector3[n]; var mi = new Vector3[n]; var som = o + haut * t * R(0.30f, 0.55f);
        for (int i = 0; i < n; i++)
        {
            float a = ph + i * Mathf.Tau / n, l = t * R(0.82f, 1.15f); var u = b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a);
            bord[i] = o + u * l - haut * t * R(0.10f, 0.42f); mi[i] = o + u * l * 0.62f + haut * t * R(0.18f, 0.34f);
        }
        var clair = Facettes.Nuance(lueur, 1.25f) with { A = 0.12f }; var coeur = Facettes.Nuance(lueur, 0.8f) with { A = 0.45f };
        for (int i = 0; i < n; i++)
        {
            int k = (i + 1) % n; var c = Facettes.Nuance(peau, R(0.75f, 1.15f)) with { A = 0.96f }; f.TriDehors(bord[i], bord[k], mi[i], o, c); f.TriDehors(bord[k], mi[k], mi[i], o, c); f.TriDehors(mi[i], mi[k], som, o, Facettes.Nuance(c, 1.1f) with { A = 0.94f });
            f.TriDehors(o - haut * t * 0.05f, bord[k], bord[i], som, coeur, clair, clair);   // les lames
        }
    }
}
