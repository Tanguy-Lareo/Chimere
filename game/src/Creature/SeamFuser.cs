using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Masque les raccords entre pièces en déformant la géométrie (pas seulement l'ombrage).
/// Autour de chaque jonction, les sommets d'une pièce proches de la surface de sa voisine sont
/// poussés vers l'extérieur, comme le ferait une union lissée des deux volumes : le creux entre
/// les deux pièces se comble en congé. Les facettes voisines sont subdivisées pour avoir de la
/// matière à déplacer. Tout est calculé une fois, à l'assemblage, en pose de repos.
/// </summary>
public static class SeamFuser
{
    public static bool Enabled = true;
    /// <summary>Amplitude du comblement (1 = union lissée théorique).</summary>
    public static float ChildStrength = 1.05f;
    public static float ParentStrength = 0.85f;
    /// <summary>Finesse des facettes ajoutées au raccord : arête minimale (en largeurs de raccord) et passes.</summary>
    public static float MinEdge = 1.1f;
    public static int Levels = 2;

    class Soup
    {
        public List<Vector3> P = new();     // 3 sommets par triangle, espace créature
        public List<Color> C = new();
        public List<Vector3> N = new();     // normale d'origine, par triangle
    }

    class Target
    {
        public Vector3[] A, B, Cc, N, Ctr;
        public float[] Rad;
        public Aabb Box;
    }

    public static void Fuse(Creature c, List<(Node3D a, Node3D b, float k)> pairs)
    {
        if (!Enabled || pairs.Count == 0) return;
        // Paires de maillages, dans les deux sens.
        var jobs = new Dictionary<MeshInstance3D, List<(MeshInstance3D other, float k, float f)>>();
        void Add(MeshInstance3D a, MeshInstance3D b, float k, float f)
        {
            if (!jobs.TryGetValue(a, out var l)) jobs[a] = l = new();
            l.Add((b, k, f));
        }
        foreach (var (a, b, k) in pairs)
        {
            // Côté enfant : seul le premier maillage touche le parent (haut de patte, base de queue).
            var ma = OwnMeshes(a).FirstOrDefault();
            if (ma == null) continue;
            foreach (var mb in OwnMeshes(b))
            {
                if (ma == mb) continue;
                // Les deux côtés montent presque autant : la fille à peine plus, pour qu'il n'y ait ni lèvre
                // au bord du raccord, ni surfaces exactement confondues (scintillement).
                Add(ma, mb, k, ChildStrength); Add(mb, ma, k, ParentStrength);
            }
        }

        var targets = new Dictionary<MeshInstance3D, Target>();
        Target TargetOf(MeshInstance3D m)
        {
            if (!targets.TryGetValue(m, out var t)) targets[m] = t = BuildTarget(m, PartValidator.RelativeTransform(m, c));
            return t;
        }
        // Les cibles sont lues sur les maillages d'origine, avant toute déformation.
        foreach (var (m, list) in jobs) { TargetOf(m); foreach (var (o, _, _) in list) TargetOf(o); }

        // Lecture des maillages ici, calcul réparti sur les cœurs (chaque maillage est indépendant), écriture ici.
        var work = new List<(MeshInstance3D mesh, Transform3D xf, Soup[] soups, List<(Target t, float k, float f)> near)>();
        foreach (var (mesh, list) in jobs)
        {
            var xf = PartValidator.RelativeTransform(mesh, c);
            var soups = new Soup[mesh.Mesh.GetSurfaceCount()];
            for (int s = 0; s < soups.Length; s++) if (!IsHard(mesh.Mesh, s)) soups[s] = ReadSoup(mesh.Mesh, s, xf);
            work.Add((mesh, xf, soups, list.Select(j => (TargetOf(j.other), j.k, j.f)).ToList()));
        }
        var changed = new bool[work.Count];
        System.Threading.Tasks.Parallel.For(0, work.Count, i =>
        {
            foreach (var soup in work[i].soups)
                if (soup != null) foreach (var (t, k, f) in work[i].near) changed[i] |= Displace(soup, t, k, f);
        });
        for (int i = 0; i < work.Count; i++)
        {
            if (!changed[i]) continue;
            var (mesh, xf, soups, _) = work[i];
            var inv = xf.AffineInverse();
            var src = mesh.Mesh;
            var result = new ArrayMesh();
            for (int s = 0; s < soups.Length; s++)
            {
                result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, soups[s] == null ? src.SurfaceGetArrays(s) : WriteSoup(soups[s], inv));
                result.SurfaceSetMaterial(s, src.SurfaceGetMaterial(s));
            }
            mesh.Mesh = result;
        }
    }

    static bool IsHard(Mesh m, int s) => (m.SurfaceGetMaterial(s)?.ResourceName ?? "").StartsWith("Dur");

    /// <summary>Maillages d'une pièce, sans ceux des pièces filles accrochées à ses ancres.</summary>
    public static IEnumerable<MeshInstance3D> OwnMeshes(Node3D piece)
    {
        if (piece is MeshInstance3D self && self.Mesh != null) { yield return self; yield break; }
        var stack = new Stack<Node>();
        stack.Push(piece);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            foreach (var ch in node.GetChildren())
            {
                if (ch.HasMeta("part_id")) continue;
                if (ch is MeshInstance3D mi && mi.Mesh != null) yield return mi;
                stack.Push(ch);
            }
        }
    }

    // Les maillages des pièces sont partagés et ne changent pas : on ne les relit pas à chaque assemblage.
    static readonly Dictionary<(string path, int surface), Godot.Collections.Array> _read = new();
    /// <summary>Oublie les maillages relus : ils doublent ceux des modèles (changement de scène).</summary>
    public static void Oublie() => _read.Clear();

    static Godot.Collections.Array Arrays(Mesh m, int surface)
    {
        if (string.IsNullOrEmpty(m.ResourcePath)) return m.SurfaceGetArrays(surface);   // corps plié : unique
        if (!_read.TryGetValue((m.ResourcePath, surface), out var a)) _read[(m.ResourcePath, surface)] = a = m.SurfaceGetArrays(surface);
        return a;
    }

    static Soup ReadSoup(Mesh m, int surface, Transform3D xf)
    {
        var arr = Arrays(m, surface);
        var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var nr = arr[(int)Mesh.ArrayType.Normal].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var col = arr[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.Color].AsColorArray();
        var idx = arr[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : arr[(int)Mesh.ArrayType.Index].AsInt32Array();
        int count = idx?.Length ?? v.Length;
        var s = new Soup();
        for (int i = 0; i + 2 < count; i += 3)
        {
            int a = idx?[i] ?? i, b = idx?[i + 1] ?? i + 1, cI = idx?[i + 2] ?? i + 2;
            s.P.Add(xf * v[a]); s.P.Add(xf * v[b]); s.P.Add(xf * v[cI]);
            s.C.Add(col?[a] ?? Colors.White); s.C.Add(col?[b] ?? Colors.White); s.C.Add(col?[cI] ?? Colors.White);
            Vector3 nrm = nr != null ? (xf.Basis * (nr[a] + nr[b] + nr[cI])).Normalized() : Vector3.Up;
            s.N.Add(nrm);
        }
        return s;
    }

    static Godot.Collections.Array WriteSoup(Soup s, Transform3D inv)
    {
        int n = s.P.Count;
        var v = new Vector3[n]; var nr = new Vector3[n]; var col = new Color[n];
        for (int t = 0; t < n / 3; t++)
        {
            Vector3 a = s.P[3 * t], b = s.P[3 * t + 1], c = s.P[3 * t + 2];
            var fn = (b - a).Cross(c - a);
            fn = fn.LengthSquared() > 1e-14f ? fn.Normalized() : s.N[t];
            if (fn.Dot(s.N[t]) < 0) fn = -fn;
            var ln = (inv.Basis * fn).Normalized();
            for (int j = 0; j < 3; j++)
            {
                v[3 * t + j] = inv * s.P[3 * t + j];
                nr[3 * t + j] = ln;
                col[3 * t + j] = s.C[3 * t + j];
            }
        }
        var arr = new Godot.Collections.Array();
        arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v;
        arr[(int)Mesh.ArrayType.Normal] = nr;
        arr[(int)Mesh.ArrayType.Color] = col;
        return arr;
    }

    static Target BuildTarget(MeshInstance3D m, Transform3D xf)
    {
        var a = new List<Vector3>(); var b = new List<Vector3>(); var c = new List<Vector3>(); var n = new List<Vector3>();
        var src = m.Mesh;
        Aabb? box = null;
        for (int s = 0; s < src.GetSurfaceCount(); s++)
        {
            if (IsHard(src, s)) continue;
            var soup = ReadSoup(src, s, xf);
            for (int t = 0; t < soup.N.Count; t++)
            {
                a.Add(soup.P[3 * t]); b.Add(soup.P[3 * t + 1]); c.Add(soup.P[3 * t + 2]); n.Add(soup.N[t]);
                for (int j = 0; j < 3; j++)
                {
                    var p = soup.P[3 * t + j];
                    box = box == null ? new Aabb(p, Vector3.Zero) : box.Value.Expand(p);
                }
            }
        }
        var ctr = new Vector3[a.Count]; var rad = new float[a.Count];
        for (int i = 0; i < a.Count; i++)
        {
            ctr[i] = (a[i] + b[i] + c[i]) / 3f;
            rad[i] = Mathf.Sqrt(Mathf.Max((a[i] - ctr[i]).LengthSquared(), Mathf.Max((b[i] - ctr[i]).LengthSquared(), (c[i] - ctr[i]).LengthSquared())));
        }
        return new Target { A = a.ToArray(), B = b.ToArray(), Cc = c.ToArray(), N = n.ToArray(), Ctr = ctr, Rad = rad, Box = box ?? new Aabb() };
    }

    static Vector3I Key(Vector3 p) => new(Mathf.RoundToInt(p.X * 4000f), Mathf.RoundToInt(p.Y * 4000f), Mathf.RoundToInt(p.Z * 4000f));

    /// <summary>Distance signée à la cible (positive dehors) et direction qui s'en éloigne.</summary>
    static (float d, Vector3 dir) Distance(Target t, Vector3 p, float reach)
    {
        // Au-delà de « reach » la distance exacte ne sert à rien : la recherche part de cette borne.
        float best = reach * reach; Vector3 bestC = p; int bi = -1; float bestAlign = 0, bestLen = reach + 1e-4f;
        for (int i = 0; i < t.A.Length; i++)
        {
            // Borne inférieure par la sphère englobante du triangle : la plupart sont écartés ici.
            float limit = t.Rad[i] + bestLen;
            if ((p - t.Ctr[i]).LengthSquared() > limit * limit) continue;
            var q = ClosestOnTriangle(p, t.A[i], t.B[i], t.Cc[i]);
            float d2 = (p - q).LengthSquared();
            if (d2 < best - 1e-9f) { best = d2; bestLen = Mathf.Sqrt(d2) + 1e-4f; bestC = q; bi = i; bestAlign = -1; }
            else if (Mathf.Abs(d2 - best) <= 1e-9f && bi >= 0)
            {
                // Égalité (arête ou sommet commun) : on garde la face la mieux orientée vers le point.
                var dv = (p - q).Normalized();
                if (bestAlign < 0) bestAlign = Mathf.Abs(dv.Dot(t.N[bi]));
                float al = Mathf.Abs(dv.Dot(t.N[i]));
                if (al > bestAlign) { bestAlign = al; bi = i; bestC = q; }
            }
        }
        if (bi < 0) return (float.MaxValue, Vector3.Up);
        float dist = Mathf.Sqrt(best);
        var away = p - bestC;
        bool outside = away.Dot(t.N[bi]) >= 0;
        var dir = dist > 1e-5f ? away / dist : t.N[bi];
        return outside ? (dist, dir) : (-dist, -dir);
    }

    /// <summary>Triangles de la cible assez proches de la pièce pour compter ; les autres sont écartés d'emblée.</summary>
    static Target Nearby(Target t, Soup s, float reach)
    {
        var box = t.Box.Grow(reach);
        Aabb? near = null;
        foreach (var p in s.P) if (box.HasPoint(p)) near = near == null ? new Aabb(p, Vector3.Zero) : near.Value.Expand(p);
        // Une grande facette peut traverser la zone sans y avoir de sommet : on garde toute son emprise.
        for (int i = 0; i + 2 < s.P.Count; i += 3)
        {
            var b = new Aabb(s.P[i], Vector3.Zero).Expand(s.P[i + 1]).Expand(s.P[i + 2]);
            if (b.Intersects(box)) near = near == null ? b : near.Value.Merge(b);
        }
        if (near is not { } n) return null;
        n = n.Grow(reach);
        var keep = new List<int>();
        for (int i = 0; i < t.A.Length; i++)
        {
            Vector3 c = t.Ctr[i], q = c.Clamp(n.Position, n.End);
            if ((q - c).LengthSquared() <= t.Rad[i] * t.Rad[i]) keep.Add(i);
        }
        if (keep.Count == 0) return null;
        T[] Pick<T>(T[] src) { var r = new T[keep.Count]; for (int i = 0; i < r.Length; i++) r[i] = src[keep[i]]; return r; }
        return new Target { A = Pick(t.A), B = Pick(t.B), Cc = Pick(t.Cc), N = Pick(t.N), Ctr = Pick(t.Ctr), Rad = Pick(t.Rad), Box = t.Box };
    }

    static bool Displace(Soup s, Target t, float k, float strength)
    {
        if (t.A.Length == 0 || k <= 0.001f) return false;
        t = Nearby(t, s, k * 1.15f);
        if (t == null) return false;
        var zone = t.Box.Grow(k * 1.4f);
        var cache = new Dictionary<Vector3I, (float d, Vector3 dir)>();
        (float d, Vector3 dir) D(Vector3 p)
        {
            if (!zone.HasPoint(p)) return (float.MaxValue, Vector3.Up);
            var key = Key(p);
            if (!cache.TryGetValue(key, out var r)) cache[key] = r = Distance(t, p, k * 1.15f);
            return r;
        }
        bool Near(Vector3 p) { float d = D(p).d; return d > -k * 0.7f && d < k * 1.1f; }

        // Subdivision locale, décidée arête par arête : deux facettes voisines coupent leur arête
        // commune au même endroit, donc aucune fente n'apparaît.
        bool any = false;
        float minEdge = k * MinEdge;
        bool Split(Vector3 x, Vector3 y) => (x - y).LengthSquared() > minEdge * minEdge && (Near(x) || Near(y) || Near((x + y) * 0.5f));
        for (int level = 0; level < Levels; level++)
        {
            var P = new List<Vector3>(s.P.Count); var C = new List<Color>(s.C.Count); var N = new List<Vector3>(s.N.Count);
            for (int ti = 0; ti < s.N.Count; ti++)
            {
                var p = new[] { s.P[3 * ti], s.P[3 * ti + 1], s.P[3 * ti + 2] };
                var c = new[] { s.C[3 * ti], s.C[3 * ti + 1], s.C[3 * ti + 2] };
                var nrm = s.N[ti];
                void T(Vector3 x, Vector3 y, Vector3 z, Color cx, Color cy, Color cz) { P.Add(x); P.Add(y); P.Add(z); C.Add(cx); C.Add(cy); C.Add(cz); N.Add(nrm); }
                // e[i] : l'arête entre le sommet i et le sommet i+1 est coupée.
                var e = new[] { Split(p[0], p[1]), Split(p[1], p[2]), Split(p[2], p[0]) };
                int count = (e[0] ? 1 : 0) + (e[1] ? 1 : 0) + (e[2] ? 1 : 0);
                any |= count > 0 || Near(p[0]) || Near(p[1]) || Near(p[2]);
                if (count == 0) { T(p[0], p[1], p[2], c[0], c[1], c[2]); continue; }
                Vector3 M(int i) => (p[i] + p[(i + 1) % 3]) * 0.5f;
                Color Mc(int i) => c[i].Lerp(c[(i + 1) % 3], 0.5f);
                if (count == 3)
                {
                    T(p[0], M(0), M(2), c[0], Mc(0), Mc(2)); T(M(0), p[1], M(1), Mc(0), c[1], Mc(1));
                    T(M(2), M(1), p[2], Mc(2), Mc(1), c[2]); T(M(0), M(1), M(2), Mc(0), Mc(1), Mc(2));
                }
                else if (count == 1)
                {
                    int i = e[0] ? 0 : e[1] ? 1 : 2; int j = (i + 1) % 3, o = (i + 2) % 3;
                    T(p[i], M(i), p[o], c[i], Mc(i), c[o]); T(M(i), p[j], p[o], Mc(i), c[j], c[o]);
                }
                else
                {
                    // Deux arêtes coupées : i est l'arête intacte.
                    int i = !e[0] ? 0 : !e[1] ? 1 : 2; int j = (i + 1) % 3, o = (i + 2) % 3;
                    // sommets : p[i], p[j] (arête intacte), p[o] ; milieux M(j) sur j-o et M(o) sur o-i.
                    T(p[o], M(o), M(j), c[o], Mc(o), Mc(j));
                    T(p[i], p[j], M(j), c[i], c[j], Mc(j));
                    T(p[i], M(j), M(o), c[i], Mc(j), Mc(o));
                }
            }
            s.P = P; s.C = C; s.N = N;
        }
        if (!any) return false;

        // Normale lissée par position (les sommets sont dupliqués par facette).
        var smooth = new Dictionary<Vector3I, Vector3>();
        for (int ti = 0; ti < s.N.Count; ti++)
            for (int j = 0; j < 3; j++)
            {
                var key = Key(s.P[3 * ti + j]);
                smooth[key] = (smooth.TryGetValue(key, out var acc) ? acc : Vector3.Zero) + s.N[ti];
            }
        var moved = new Dictionary<Vector3I, Vector3>();
        bool changed = false;
        for (int i = 0; i < s.P.Count; i++)
        {
            var p = s.P[i];
            var key = Key(p);
            if (!moved.TryGetValue(key, out var np))
            {
                np = p;
                var (d, dir) = D(p);
                if (strength > 1f && d > -k && d < 0.04f * k)
                {
                    // Bout de la fille enfoui, ou à fleur, dans sa voisine : on l'enfonce. Sinon il ressort en
                    // petites pointes entre les grandes facettes.
                    np = p - dir * (0.07f * k * Mathf.Clamp(1f + d / k, 0f, 1f));
                    changed = true;
                }
                else if (d > -k && d < k)
                {
                    // Union lissée (minimum polynomial) : la surface recule de (k - d)² / 4k.
                    // Les sommets juste sous la surface voisine suivent, pour ne pas laisser de lèvre.
                    float dp = Mathf.Max(d, 0f);
                    float delta = (k - dp) * (k - dp) / (4f * k) * strength;
                    if (d < 0) { delta *= Mathf.Clamp(0.85f + 2.2f * d / k, 0f, 1f); dir = -dir; }
                    var nrm = smooth[key];
                    nrm = nrm.LengthSquared() > 1e-10f ? nrm.Normalized() : dir;
                    var push = nrm + dir * (1f - dp / k);
                    push = push.LengthSquared() > 1e-8f ? push.Normalized() : nrm;
                    np = p + push * delta;
                    changed = true;
                }
                moved[key] = np;
            }
            s.P[i] = np;
        }
        return changed;
    }

    public static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a; var ac = c - a; var ap = p - a;
        float d1 = ab.Dot(ap), d2 = ac.Dot(ap);
        if (d1 <= 0 && d2 <= 0) return a;
        var bp = p - b;
        float d3 = ab.Dot(bp), d4 = ac.Dot(bp);
        if (d3 >= 0 && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        var cp = p - c;
        float d5 = ab.Dot(cp), d6 = ac.Dot(cp);
        if (d6 >= 0 && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float denom = 1f / (va + vb + vc);
        return a + ab * (vb * denom) + ac * (vc * denom);
    }
}
