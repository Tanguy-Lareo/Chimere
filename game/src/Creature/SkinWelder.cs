using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Soude les pièces en une seule surface fermée. L'union exacte des volumes supprime tout ce qui est caché à
/// l'intérieur ; puis, autour de chaque jonction, la surface est remaillée en triangles réguliers et arrondie en
/// congé, comme un raccord sculpté. Il ne reste ni pièce qui en traverse une autre, ni lèvre, ni fente.
/// </summary>
public static class SkinWelder
{
    /// <summary>Volume fermé à souder, en triangles (espace créature, faces avant dans le sens horaire de Godot).</summary>
    public class Shell
    {
        public Vector3[] P; public Color[] C; public int Tag; public float Edge;
        /// <summary>Une couleur franche par facette (matière « Robe ») au lieu d'un dégradé entre sommets.</summary>
        public bool Flat;
    }

    /// <summary>
    /// Surface soudée : sommets partagés. Le dernier nombre d'un triangle désigne sa facette d'origine dans Src, qui
    /// donne l'étiquette de sa pièce et, pour une robe, sa couleur : elle survit au remaillage des jonctions.
    /// </summary>
    public class Result
    {
        public List<Vector3> P = new(); public List<Color> C = new(); public List<int> Own = new();
        public List<(int a, int b, int c, int src)> T = new();
        public List<(int tag, bool flat, Color color)> Src = new();
        public int Tag(int src) => Src[src].tag;
        /// <summary>Proximité d'une jonction : 0 dessus, 1 au bord du congé, plus loin au-delà.</summary>
        public List<float> D = new();
        public Ring Neighbours;
    }

    static Vector3I Key(Vector3 p) => new(Mathf.RoundToInt(p.X * 20000f), Mathf.RoundToInt(p.Y * 20000f), Mathf.RoundToInt(p.Z * 20000f));

    /// <param name="radius">Rayon du congé entre deux étiquettes ; 0 si elles ne doivent pas se toucher.</param>
    /// <param name="tris">Union des volumes, obtenue par <see cref="Union"/>. Tout le reste est un calcul pur.</param>
    public static Result Weld(List<Shell> shells, List<(Vector3[] p, int shell, int tri)> tris, Func<int, int, float> radius, Func<int, Vector3, bool> keep = null)
    {
        if (tris == null) return null;
        var r = new Result();
        var ids = new Dictionary<Vector3I, int>();
        int Id(Vector3 p, Color c, int own)
        {
            var k = Key(p);
            if (ids.TryGetValue(k, out int i)) return i;
            ids[k] = i = r.P.Count; r.P.Add(p); r.C.Add(c); r.Own.Add(own); r.D.Add(99f);
            return i;
        }
        var known = new Dictionary<(int, int), int>();
        var flat = shells.GroupBy(s => s.Tag).ToDictionary(g => g.Key, g => g.Any(s => s.Flat));
        foreach (var (p, sh, src) in tris)
        {
            var s = shells[sh];
            if (!known.TryGetValue((sh, src), out int from))
            {
                known[(sh, src)] = from = r.Src.Count;
                r.Src.Add((s.Tag, s.Flat, (s.C[src] + s.C[src + 1] + s.C[src + 2]) / 3f));
            }
            Vector3 a = s.P[src], b = s.P[src + 1], c = s.P[src + 2];
            var v = new int[3];
            for (int j = 0; j < 3; j++)
            {
                var w = Barycentric(p[j], a, b, c);
                v[j] = Id(p[j], s.C[src] * w.X + s.C[src + 1] * w.Y + s.C[src + 2] * w.Z, s.Tag);
            }
            if (v[0] != v[1] && v[1] != v[2] && v[0] != v[2]) r.T.Add((v[0], v[1], v[2], from));
        }
        var edge = shells.GroupBy(s => s.Tag).ToDictionary(g => g.Key, g => g.Average(s => s.Edge));
        Blend(r, radius, edge, flat, keep);
        return r;
    }

    // ------------------------------------------------------------------ union exacte

    // Une racine posée hors du fil du jeu ne doit laisser aucun message au moteur : à l'image suivante, il referait l'union sur le fil du jeu,
    // sur des nœuds que l'autre fil est en train de remplir ou de détruire. Un nœud de géométrie n'envoie ce message que s'il se croyait à jour ;
    // en passant un instant sous un parent, celle-ci se sait à refaire sans l'avoir dit. Elles naissent et meurent sur le fil du jeu.
    static readonly System.Collections.Concurrent.ConcurrentQueue<CsgCombiner3D> _racines = new(), _rendues = new(); const int Reserve = 4;

    static CsgCombiner3D Racine()
    {
        var parent = new CsgCombiner3D(); var r = new CsgCombiner3D { UseCollision = false }; parent.AddChild(r); parent.RemoveChild(r); parent.Free(); return r;
    }

    /// <summary>Le fil du jeu répond aux unions des autres fils : à chaque image, et sans relâche tant qu'il attend l'une d'elles.</summary>
    public static void Sert(bool attend)
    {
        while (_rendues.TryDequeue(out var r)) r.Free(); while (_racines.Count < Reserve) _racines.Enqueue(Racine());
        while (_demandes.TryDequeue(out var d)) { try { d.Rend.SetResult(Union(d.Volumes)); } catch (Exception x) { d.Rend.SetException(x); } }
        if (attend) RenderingServer.ForceSync();
    }
    /// <summary>Plus aucune union en cours : rend les racines.</summary>
    public static void Ferme() { while (_rendues.TryDequeue(out var r)) r.Free(); while (_racines.TryDequeue(out var r)) r.Free(); }
    /// <summary>
    /// Les unions des autres fils se font sur celui du jeu, dans « Sert ». Sans écran, le moteur range ses maillages sans aucun verrou (RID_Owner du rendu
    /// factice, Godot 4.5.1) : deux fils qui en créent ensemble y abîment des maillages. Avec un vrai rendu, ce verrou existe et rien ne change.
    /// </summary>
    public static bool ParLeJeu;
    static readonly System.Collections.Concurrent.ConcurrentQueue<(List<Shell> Volumes, System.Threading.Tasks.TaskCompletionSource<List<(Vector3[] p, int shell, int tri)>> Rend)> _demandes = new();
    static bool FilDuJeu => OS.GetThreadCallerId() == OS.GetMainThreadId();

    /// <summary>Union exacte des volumes, par le moteur. Hors du fil du jeu, il faut que celui-ci appelle « Sert ».</summary>
    public static List<(Vector3[] p, int shell, int tri)> Union(List<Shell> shells)
    {
        // Le module de géométrie constructive de Godot fait l'union ; chaque face garde, dans son UV, le numéro
        // du triangle d'où elle vient, ce qui permet de retrouver couleurs et pièce ensuite.
        bool ici = FilDuJeu; if (!ici && ParLeJeu) { var d = new System.Threading.Tasks.TaskCompletionSource<List<(Vector3[] p, int shell, int tri)>>(); _demandes.Enqueue((shells, d)); return d.Task.GetAwaiter().GetResult(); }
        CsgCombiner3D root; if (ici) root = Racine(); else while (!_racines.TryDequeue(out root)) System.Threading.Thread.Sleep(1);
        var starts = new List<int>();
        int n = 0;
        foreach (var s in shells)
        {
            starts.Add(n);
            var uv = new Vector2[s.P.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(n + i / 3 + 0.25f, 0);
            n += s.P.Length / 3;
            var arr = new Godot.Collections.Array();
            arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = s.P;
            arr[(int)Mesh.ArrayType.TexUV] = uv;
            var m = new ArrayMesh();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            var volume = new CsgMesh3D(); root.AddChild(volume); volume.Mesh = m;
        }
        root.Call("_update_shape");
        var baked = root.BakeStaticMesh();
        List<(Vector3[], int, int)> res = null;
        if (baked != null && baked.GetSurfaceCount() > 0)
        {
            res = new();
            for (int s = 0; s < baked.GetSurfaceCount(); s++)
            {
                var a = baked.SurfaceGetArrays(s);
                var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var uv = a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                var idx = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array();
                int count = idx?.Length ?? v.Length;
                for (int i = 0; i + 2 < count; i += 3)
                {
                    int i0 = idx?[i] ?? i, i1 = idx?[i + 1] ?? i + 1, i2 = idx?[i + 2] ?? i + 2;
                    int t = Mathf.Clamp((int)uv[i0].X, 0, n - 1), sh = starts.Count - 1;
                    while (starts[sh] > t) sh--;
                    res.Add((new[] { v[i0], v[i1], v[i2] }, sh, (t - starts[sh]) * 3));
                }
            }
        }
        if (ici) root.Free(); else _rendues.Enqueue(root);
        // Une union vide ou amputée : on y renonce plutôt que d'afficher une créature trouée.
        return res != null && res.Count > n / 3 ? res : null;
    }

    /// <summary>
    /// Ajoute à une peau celle d'une autre couche. Les pièces invitées dans cette couche y passent un cheveu devant leur propre peau. Le tronc
    /// n'y laisse que le congé qui le relie aux siennes ; un haut de patte y reste entier : le tronc l'a peut-être mangé dans sa couche à lui,
    /// et on verrait à travers une fois la patte écartée.
    /// </summary>
    /// <param name="invitee">Vrai pour une étiquette déjà présente dans une couche précédente.</param>
    /// <param name="tronc">Vrai pour une étiquette du tronc.</param>
    public static void Ajoute(Result r, Result couche, Func<int, bool> invitee, Func<int, bool> tronc)
    {
        var nrm = new Vector3[couche.P.Count];
        foreach (var (a, b, c, _) in couche.T) { var n = Normal(couche.P[a], couche.P[b], couche.P[c]); nrm[a] += n; nrm[b] += n; nrm[c] += n; }
        couche.T.RemoveAll(t => invitee(couche.Tag(t.src)) && tronc(couche.Tag(t.src)) && Mathf.Min(couche.D[t.a], Mathf.Min(couche.D[t.b], couche.D[t.c])) > Active);
        for (int i = 0; i < couche.P.Count; i++) if (invitee(couche.Own[i]) && nrm[i].LengthSquared() > 1e-16f) couche.P[i] += nrm[i].Normalized() * 0.0008f;
        Compact(couche);
        int v = r.P.Count, s = r.Src.Count;
        r.P.AddRange(couche.P); r.C.AddRange(couche.C); r.Own.AddRange(couche.Own); r.D.AddRange(couche.D); r.Src.AddRange(couche.Src);
        foreach (var (a, b, c, src) in couche.T) r.T.Add((a + v, b + v, c + v, src + s));
        r.Neighbours = Around(r);
    }

    static Vector3 Barycentric(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 v0 = b - a, v1 = c - a, v2 = p - a;
        float d00 = v0.Dot(v0), d01 = v0.Dot(v1), d11 = v1.Dot(v1), d20 = v2.Dot(v0), d21 = v2.Dot(v1), den = d00 * d11 - d01 * d01;
        if (Mathf.Abs(den) < 1e-14f) return new Vector3(1, 0, 0);
        float v = Mathf.Clamp((d11 * d20 - d01 * d21) / den, 0, 1), w = Mathf.Clamp((d00 * d21 - d01 * d20) / den, 0, 1 - v);
        return new Vector3(1 - v - w, v, w);
    }

    // ------------------------------------------------------------------ congés

    static long E(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

    static void Blend(Result r, Func<int, int, float> radius, Dictionary<int, float> edge, Dictionary<int, bool> flat, Func<int, Vector3, bool> keep)
    {
        // Jonctions : arêtes entre deux triangles de pièces différentes.
        var first = new Dictionary<long, int>();
        var size = new float[r.P.Count];   // longueur d'arête voulue près de la jonction
        var rad = new float[r.P.Count];
        foreach (var (a, b, c, src) in r.T)
            foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) })
            {
                int tag = r.Tag(src);
                if (!first.TryAdd(E(x, y), tag)) 
                {
                    int o = first[E(x, y)];
                    if (o == tag) continue;
                    float k = Mathf.Max(radius(o, tag), 0.012f), l = Mathf.Clamp(Mathf.Min(0.5f * (edge[o] + edge[tag]), (flat[o] && flat[tag] ? 0.95f : 0.62f) * k), 0.014f, flat[o] && flat[tag] ? 0.11f : 0.07f);   // robes : grands plans
                    foreach (int v in new[] { x, y }) { r.D[v] = 0; rad[v] = Mathf.Max(rad[v], k); size[v] = size[v] == 0 ? l : Mathf.Min(size[v], l); }
                }
            }
        // Distance à la jonction le long de la surface, en rayons de congé.
        var near = Around(r);
        var queue = new PriorityQueue<int, float>();
        for (int i = 0; i < r.P.Count; i++) if (r.D[i] == 0) queue.Enqueue(i, 0);
        while (queue.TryDequeue(out int v, out float d))
        {
            if (d > r.D[v] + 1e-6f || d > 1.4f) continue;
            foreach (int o in near.Of(v))
            {
                if (keep != null && keep(r.Own[o], r.P[o])) continue;   // forme à ne pas refondre (bord des lèvres)
                float nd = d + r.P[v].DistanceTo(r.P[o]) / rad[v];
                if (nd < r.D[o] - 1e-5f) { r.D[o] = nd; rad[o] = rad[v]; size[o] = size[v]; queue.Enqueue(o, nd); }
            }
        }
        var L = size.ToList();
        for (int pass = 0; pass < 4; pass++)
        {
            Split(r, L);
            Collapse(r, L);
            Flip(r);
            Smooth(r, 3, pass == 3);
        }
        Compact(r);
        r.Neighbours = Around(r);
        for (int it = 0; it < 3; it++)
        {
            // La teinte passe d'une pièce à l'autre en dégradé ; la zone (alpha) garde son tracé.
            var c = r.C.ToArray();
            for (int i = 0; i < c.Length; i++)
            {
                if (r.D[i] > 1.2f || r.Neighbours.Count(i) == 0) continue;
                // Une robe porte ses vraies couleurs, une peau une simple modulation : on ne mêle pas les deux.
                if (flat[r.Own[i]]) continue;
                var m = new Vector3(); int count = 0;
                foreach (int o in r.Neighbours.Of(i)) if (!flat[r.Own[o]]) { m += new Vector3(c[o].R, c[o].G, c[o].B); count++; }
                if (count == 0) continue;
                m /= count;
                float w = 0.5f * Mathf.Clamp(1.2f - r.D[i], 0, 1);
                r.C[i] = new Color(Mathf.Lerp(c[i].R, m.X, w), Mathf.Lerp(c[i].G, m.Y, w), Mathf.Lerp(c[i].B, m.Z, w), c[i].A);
            }
        }
    }

    /// <summary>
    /// Voisinage d'un maillage fermé, en tableaux compacts : autour d'un sommet, chaque triangle apporte
    /// exactement un voisin (le suivant dans son enroulement).
    /// </summary>
    public class Ring
    {
        public int[] Start, V, T;
        public int Count(int v) => Start[v + 1] - Start[v];
        public ReadOnlySpan<int> Of(int v) => new(V, Start[v], Start[v + 1] - Start[v]);
        public ReadOnlySpan<int> Tris(int v) => new(T, Start[v], Start[v + 1] - Start[v]);
    }

    static Ring Around(Result r)
    {
        int n = r.P.Count;
        var g = new Ring { Start = new int[n + 1], V = new int[r.T.Count * 3], T = new int[r.T.Count * 3] };
        foreach (var (a, b, c, _) in r.T) { g.Start[a + 1]++; g.Start[b + 1]++; g.Start[c + 1]++; }
        for (int i = 0; i < n; i++) g.Start[i + 1] += g.Start[i];
        var at = new int[n]; Array.Copy(g.Start, at, n);
        for (int t = 0; t < r.T.Count; t++)
        {
            var (a, b, c, _) = r.T[t];
            g.V[at[a]] = b; g.T[at[a]++] = t; g.V[at[b]] = c; g.T[at[b]++] = t; g.V[at[c]] = a; g.T[at[c]++] = t;
        }
        return g;
    }

    const float Active = 1.15f;

    /// <summary>Coupe les arêtes trop longues de la zone ; deux triangles voisins coupent la leur au même endroit.</summary>
    static void Split(Result r, List<float> L)
    {
        for (int turn = 0; turn < 3; turn++)
        {
            var mid = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                float d = Mathf.Min(r.D[a], r.D[b]);
                if (d > Active) return -1;
                long e = E(a, b);
                if (mid.TryGetValue(e, out int m)) return m;
                float l = Mathf.Min(L[a] > 0 ? L[a] : 9f, L[b] > 0 ? L[b] : 9f) * (1f + 1.2f * Mathf.Clamp(d, 0, 1.2f));
                if (r.P[a].DistanceTo(r.P[b]) < 1.45f * l) return mid[e] = -1;
                m = r.P.Count;
                r.P.Add((r.P[a] + r.P[b]) * 0.5f); r.C.Add(r.C[a].Lerp(r.C[b], 0.5f));
                r.D.Add(Mathf.Max(r.D[a], r.D[b]) > 90f ? d + 0.5f : (r.D[a] + r.D[b]) * 0.5f);
                r.Own.Add(r.D[a] > r.D[b] ? r.Own[a] : r.Own[b]);
                L.Add(L[a] > 0 && L[b] > 0 ? (L[a] + L[b]) * 0.5f : Mathf.Max(L[a], L[b]));
                return mid[e] = m;
            }
            var t = new List<(int, int, int, int)>(r.T.Count);
            foreach (var (a, b, c, g) in r.T)
            {
                int x = Mid(a, b), y = Mid(b, c), z = Mid(c, a);
                int n = (x >= 0 ? 1 : 0) + (y >= 0 ? 1 : 0) + (z >= 0 ? 1 : 0);
                if (n == 0) t.Add((a, b, c, g));
                else if (n == 3) { t.Add((a, x, z, g)); t.Add((x, b, y, g)); t.Add((z, y, c, g)); t.Add((x, y, z, g)); }
                else if (n == 1)
                {
                    if (x >= 0) { t.Add((a, x, c, g)); t.Add((x, b, c, g)); }
                    else if (y >= 0) { t.Add((b, y, a, g)); t.Add((y, c, a, g)); }
                    else { t.Add((c, z, b, g)); t.Add((z, a, b, g)); }
                }
                else
                {
                    // Une seule arête intacte (i-j), sommet opposé o.
                    int i, j, o, mj, mi;
                    if (x < 0) { i = a; j = b; o = c; mj = y; mi = z; }
                    else if (y < 0) { i = b; j = c; o = a; mj = z; mi = x; }
                    else { i = c; j = a; o = b; mj = x; mi = y; }
                    t.Add((o, mi, mj, g));
                    if (r.P[i].DistanceSquaredTo(r.P[mj]) < r.P[j].DistanceSquaredTo(r.P[mi])) { t.Add((i, j, mj, g)); t.Add((i, mj, mi, g)); }
                    else { t.Add((i, j, mi, g)); t.Add((j, mj, mi, g)); }
                }
            }
            bool done = t.Count == r.T.Count;
            r.T = t;
            if (done) break;
        }
    }

    static Vector3 Normal(Vector3 a, Vector3 b, Vector3 c) => (c - a).Cross(b - a);

    /// <summary>Referme les arêtes trop courtes (éclats laissés par la coupe) sans jamais retourner une facette.</summary>
    static void Collapse(Result r, List<float> L)
    {
        for (int turn = 0; turn < 4; turn++)
        {
            var near = Around(r);
            var list = new List<(float len, int a, int b)>();
            for (int a = 0; a < r.P.Count; a++)
                if (r.D[a] < 90f) foreach (int b in near.Of(a))
                {
                    if ((b < a && r.D[b] < 90f) || Mathf.Min(r.D[a], r.D[b]) > Active) continue;
                    float l = Mathf.Max(L[a], L[b]) * (0.62f + 0.5f * Mathf.Clamp(Mathf.Min(r.D[a], r.D[b]), 0, 1)), len = r.P[a].DistanceTo(r.P[b]);
                    if (Mathf.Max(r.D[a], r.D[b]) > 90f) l *= 0.5f;
                    if (len < l) list.Add((len, a, b));
                }
            if (list.Count == 0) return;
            list.Sort((x, y) => x.len.CompareTo(y.len));
            var locked = new bool[r.P.Count]; var dead = new bool[r.T.Count]; var into = new Dictionary<int, int>();
            foreach (var (_, a, b) in list)
            {
                if (locked[a] || locked[b]) continue;
                int common = 0; foreach (int o in near.Of(a)) if (near.Of(b).Contains(o)) common++;
                if (common != 2) continue;
                // Un sommet hors de la zone ne bouge pas.
                bool fa = r.D[a] > Active, fb = r.D[b] > Active;
                var p = fa ? r.P[a] : fb ? r.P[b] : (r.P[a] + r.P[b]) * 0.5f;
                bool ok = true;
                foreach (var (v, w) in new[] { (a, b), (b, a) })
                    foreach (int t in near.Tris(v))
                    {
                        var (x, y, z, _) = r.T[t];
                        if (x == w || y == w || z == w) continue;
                        var n0 = Normal(r.P[x], r.P[y], r.P[z]);
                        var n1 = Normal(x == v ? p : r.P[x], y == v ? p : r.P[y], z == v ? p : r.P[z]);
                        if (n0.LengthSquared() > 1e-14f && n1.Normalized().Dot(n0.Normalized()) < 0.35f) { ok = false; break; }
                    }
                if (!ok) continue;
                r.P[a] = p; r.C[a] = fa ? r.C[a] : fb ? r.C[b] : r.C[a].Lerp(r.C[b], 0.5f);
                // La zone reste celle d'un des deux sommets : jamais de teinte intermédiaire inventée.
                if (!fa && !fb) r.C[a] = new Color(r.C[a], (r.D[a] <= r.D[b] ? r.C[a] : r.C[b]).A);
                // La zone ne s'étend pas : sinon, de proche en proche, elle simplifierait toute la pièce.
                bool seam = r.D[a] == 0 || r.D[b] == 0;
                r.D[a] = fa ? r.D[a] : fb ? r.D[b] : seam ? 0f : (r.D[a] + r.D[b]) * 0.5f; L[a] = Mathf.Max(L[a], L[b]);
                into[b] = a;
                foreach (int o in near.Of(a)) locked[o] = true;
                foreach (int o in near.Of(b)) locked[o] = true;
                locked[a] = locked[b] = true;
            }
            if (into.Count == 0) return;
            int M(int v) => into.TryGetValue(v, out int w) ? w : v;
            var res = new List<(int, int, int, int)>(r.T.Count);
            foreach (var (a, b, c, g) in r.T)
            {
                int x = M(a), y = M(b), z = M(c);
                if (x != y && y != z && x != z) res.Add((x, y, z, g));
            }
            r.T = res;
        }
    }

    /// <summary>Retourne les arêtes qui donnent des triangles effilés.</summary>
    static void Flip(Result r)
    {
        for (int turn = 0; turn < 2; turn++)
        {
            var near = Around(r);
            var at = new Dictionary<long, (int t0, int t1)>();
            for (int t = 0; t < r.T.Count; t++)
            {
                var (a, b, c, _) = r.T[t];
                if (r.D[a] > Active && r.D[b] > Active && r.D[c] > Active) continue;
                foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) })
                    at[E(x, y)] = at.TryGetValue(E(x, y), out var f) ? (f.t0, t) : (t, -1);
            }
            var locked = new HashSet<int>(); var fresh = new HashSet<long>();
            int count = 0;
            foreach (var (e, (t0, t1)) in at)
            {
                if (t1 < 0 || locked.Contains(t0) || locked.Contains(t1)) continue;
                int a = (int)(e >> 32), b = (int)(e & 0xffffffff);
                if (Mathf.Max(r.D[a], r.D[b]) > Active) continue;
                int Opp((int a, int b, int c, int g) t) => t.a != a && t.a != b ? t.a : t.b != a && t.b != b ? t.b : t.c;
                int c0 = Opp(r.T[t0]), c1 = Opp(r.T[t1]);
                if (c0 == c1 || near.Of(c0).Contains(c1) || near.Of(c1).Contains(c0) || fresh.Contains(E(c0, c1))) continue;
                float Angle(int o, int x, int y) => (r.P[x] - r.P[o]).AngleTo(r.P[y] - r.P[o]);
                // Critère de Delaunay : la somme des angles opposés ne dépasse pas π.
                if (Angle(c0, a, b) + Angle(c1, a, b) < Mathf.Pi * 1.04f) continue;
                var (x0, y0, z0, g0) = r.T[t0]; var (x1, y1, z1, g1) = r.T[t1];
                var n0 = Normal(r.P[x0], r.P[y0], r.P[z0]).Normalized(); var n1 = Normal(r.P[x1], r.P[y1], r.P[z1]).Normalized();
                // a → b dans t0 ? garde l'enroulement.
                bool fwd = (x0 == a && y0 == b) || (y0 == a && z0 == b) || (z0 == a && x0 == b);
                int p = fwd ? a : b, q = fwd ? b : a;
                var m0 = Normal(r.P[p], r.P[c1], r.P[c0]); var m1 = Normal(r.P[c1], r.P[q], r.P[c0]);
                var n = (n0 + n1).Normalized();
                if (m0.Normalized().Dot(n) < 0.6f || m1.Normalized().Dot(n) < 0.6f) continue;
                r.T[t0] = (p, c1, c0, g0); r.T[t1] = (c1, q, c0, g1);
                fresh.Add(E(c0, c1));
                locked.Add(t0); locked.Add(t1); count++;
            }
            if (count == 0) return;
        }
    }

    /// <summary>Arrondit la jonction : les creux se comblent librement, les bosses ne s'usent qu'à peine.</summary>
    static void Smooth(Result r, int rounds, bool last)
    {
        var near = Around(r);
        for (int it = 0; it < rounds; it++)
        {
            var nrm = new Vector3[r.P.Count];
            foreach (var (a, b, c, _) in r.T) { var n = Normal(r.P[a], r.P[b], r.P[c]); nrm[a] += n; nrm[b] += n; nrm[c] += n; }
            var p = r.P.ToArray();
            for (int i = 0; i < p.Length; i++)
            {
                if (r.D[i] > Active || near.Count(i) < 3) continue;
                var m = Vector3.Zero; foreach (int o in near.Of(i)) m += p[o];
                var d = m / near.Count(i) - p[i];
                var n = nrm[i].LengthSquared() > 1e-16f ? nrm[i].Normalized() : Vector3.Zero;
                float up = d.Dot(n), w = 1f - Mathf.SmoothStep(0.25f, Active, r.D[i]);
                var flat = d - n * up;
                r.P[i] = p[i] + flat * (0.45f * Mathf.Max(w, 0.35f)) + n * (up * (up > 0 ? 0.62f : 0.05f) * w);
            }
        }
    }

    static void Compact(Result r)
    {
        var map = new int[r.P.Count]; Array.Fill(map, -1);
        var P = new List<Vector3>(); var C = new List<Color>(); var O = new List<int>(); var D = new List<float>();
        int M(int v) { if (map[v] < 0) { map[v] = P.Count; P.Add(r.P[v]); C.Add(r.C[v]); O.Add(r.Own[v]); D.Add(r.D[v]); } return map[v]; }
        var T = new List<(int, int, int, int)>(r.T.Count);
        foreach (var (a, b, c, g) in r.T) T.Add((M(a), M(b), M(c), g));
        r.P = P; r.C = C; r.Own = O; r.D = D; r.T = T;
    }
}
