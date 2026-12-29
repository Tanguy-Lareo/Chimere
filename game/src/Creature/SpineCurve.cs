using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Colonne vertébrale d'un corps : une courbe dans le plan sagittal, du bassin aux épaules, pliée
/// par quelques vertèbres. Le bassin ne bouge pas ; un angle positif redresse l'avant. Le maillage
/// du corps, ses ancres et la pièce de dos suivent la courbe. Tout est en repère local du corps.
/// </summary>
public class SpineCurve
{
    public const int Count = CreatureBlueprint.SpineJoints;
    const int Steps = 160;

    readonly float[] _angles = new float[Count];   // radians
    readonly float[] _joint = new float[Count];    // abscisse de chaque vertèbre
    readonly float _y0, _z0, _tilt, _length, _spread;
    readonly Vector2[] _curve = new Vector2[Steps + 1];   // (y, z)
    readonly float[] _theta = new float[Steps + 1];

    /// <summary>Pente du corps d'origine, du bassin aux épaules (radians).</summary>
    public float Tilt => _tilt;
    public bool Straight { get; }
    /// <summary>Redressement total des épaules par rapport au bassin (radians).</summary>
    public float Total { get; }

    /// <param name="hind">Ancre des membres arrière.</param>
    /// <param name="front">Ancre des membres avant.</param>
    /// <param name="height">Hauteur du corps : la colonne court près du dos.</param>
    public SpineCurve(Vector3 hind, Vector3 front, float height, float[] degrees)
    {
        var d = new Vector2(front.Y - hind.Y, front.Z - hind.Z);
        _length = Mathf.Max(d.Length(), 0.05f);
        _tilt = Mathf.Atan2(d.X, d.Y);
        _y0 = hind.Y + Mathf.Cos(_tilt) * height * 0.12f;
        _z0 = hind.Z - Mathf.Sin(_tilt) * height * 0.12f;
        float gap = _length / Count;
        _spread = gap * 0.8f;
        Straight = true;
        for (int i = 0; i < Count; i++)
        {
            _joint[i] = gap * (i + 0.5f);
            _angles[i] = Mathf.DegToRad(degrees != null && i < degrees.Length ? degrees[i] : 0f);
            if (Mathf.Abs(_angles[i]) > 1e-4f) Straight = false;
            Total += _angles[i];
        }
        _curve[0] = new Vector2(_y0, _z0) + Along(0) * Start;
        float h = Span / Steps;
        for (int k = 0; k <= Steps; k++)
        {
            float s = Start + k * h;
            _theta[k] = Bend(s);
            if (k > 0) _curve[k] = _curve[k - 1] + Along((_theta[k] + _theta[k - 1]) * 0.5f) * h;
        }
    }

    // La zone pliée déborde un peu du bassin et des épaules ; au-delà, tout est rigide.
    float Start => _joint[0] - _spread;
    float Span => _joint[Count - 1] + _spread - Start;

    Vector2 Along(float theta) => new(Mathf.Sin(_tilt + theta), Mathf.Cos(_tilt + theta));
    Vector2 Up(float theta) => new(Mathf.Cos(_tilt + theta), -Mathf.Sin(_tilt + theta));

    float Bend(float s)
    {
        float t = 0;
        for (int i = 0; i < Count; i++) t += _angles[i] * Mathf.SmoothStep(_joint[i] - _spread, _joint[i] + _spread, s);
        return t;
    }

    float Curvature(float s) => (Bend(s + 0.004f) - Bend(s - 0.004f)) / 0.008f;

    (Vector2 p, float theta) At(float s)
    {
        float u = (s - Start) / Span * Steps;
        if (u <= 0) return (_curve[0] + Along(0) * (s - Start), 0);
        if (u >= Steps) return (_curve[Steps] + Along(_theta[Steps]) * (s - Start - Span), _theta[Steps]);
        int k = (int)u; float f = u - k;
        return (_curve[k].Lerp(_curve[k + 1], f), Mathf.Lerp(_theta[k], _theta[k + 1], f));
    }

    // Côté creux d'un pli serré, la matière se tasse au lieu de se retourner.
    const float Knee = 0.55f, Room = 0.35f;
    static float Squash(float n, float k)
    {
        float x = n * k;
        return x <= Knee ? n : (Knee + Room * Mathf.Tanh((x - Knee) / Room)) / k;
    }
    static float Unsquash(float n, float k)
    {
        float x = n * k;
        return x <= Knee ? n : (Knee + Room * Mathf.Atanh(Mathf.Min((x - Knee) / Room, 0.98f))) / k;
    }

    (float s, float n) Coords(Vector3 p)
    {
        var d = new Vector2(p.Y - _y0, p.Z - _z0);
        return (d.Dot(Along(0)), d.Dot(Up(0)));
    }

    public Vector3 Deform(Vector3 p)
    {
        if (Straight) return p;
        var (s, n) = Coords(p);
        var (c, th) = At(s);
        var q = c + Up(th) * Squash(n, Curvature(s));
        return new Vector3(p.X, q.X, q.Y);
    }

    /// <summary>Point du corps droit qui donne ce point du corps plié.</summary>
    public Vector3 Undeform(Vector3 p)
    {
        if (Straight) return p;
        var q = new Vector2(p.Y, p.Z);
        float best = float.MaxValue, bs = 0;
        for (int k = 0; k <= 240; k++)
        {
            float s = Mathf.Lerp(Start - _length, Start + Span + _length, k / 240f);
            var (c, th) = At(s);
            var d = q - c;
            float off = Mathf.Abs(d.Dot(Along(th))) * 3f + d.Length() * 0.05f;
            if (off < best) { best = off; bs = s; }
        }
        for (int it = 0; it < 6; it++) { var (c, th) = At(bs); bs += (q - c).Dot(Along(th)) * 0.7f; }
        var (c2, t2) = At(bs);
        float n = Unsquash((q - c2).Dot(Up(t2)), Curvature(bs));
        var r = new Vector2(_y0, _z0) + Along(0) * bs + Up(0) * n;
        return new Vector3(p.X, r.X, r.Y);
    }

    /// <summary>Rotation locale de la colonne au droit d'un point du corps droit.</summary>
    public Basis RotationAt(Vector3 p) => Straight ? Basis.Identity : new Basis(Vector3.Right, -At(Coords(p).s).theta);

    public Transform3D Deform(Transform3D t) =>
        Straight ? t : new Transform3D(RotationAt(t.Origin) * t.Basis, Deform(t.Origin));

    /// <summary>Position d'une vertèbre ; l'indice Count donne le bout de la colonne, aux épaules.</summary>
    public Vector3 JointPoint(int i)
    {
        var (c, _) = At(i < Count ? _joint[i] : _length);
        return new Vector3(0, c.X, c.Y);
    }

    /// <summary>Place d'un point du corps le long de la colonne : 0 au bassin, 1 aux épaules (non borné).</summary>
    public float Fraction(Vector3 p) => Coords(Straight ? p : Undeform(p)).s / _length;

    public Vector3 PointAt(float t) { var (c, _) = At(t * _length); return new Vector3(0, c.X, c.Y); }

    /// <summary>Déforme un maillage dont « toBody » donne la place dans le corps droit, et « back » le retour.</summary>
    public ArrayMesh Deform(Mesh src, Transform3D toBody, Transform3D back) => Warp(src, v => back * Deform(toBody * v));

    /// <summary>Copie d'un maillage dont chaque sommet est déplacé, facettes recalculées.</summary>
    public static ArrayMesh Warp(Mesh src, System.Func<Vector3, Vector3> move)
    {
        var res = new ArrayMesh();
        for (int s = 0; s < src.GetSurfaceCount(); s++)
        {
            var a = src.SurfaceGetArrays(s);
            var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var nr = a[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var col = a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Color].AsColorArray();
            var idx = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array();
            // Places repliées des ailes (Ailes.Places) : elles voyagent dans les deux jeux d'UV.
            Vector2[] Uv(Mesh.ArrayType k) => a[(int)k].VariantType == Variant.Type.Nil ? null : a[(int)k].AsVector2Array();
            var u0 = Uv(Mesh.ArrayType.TexUV); var u1 = Uv(Mesh.ArrayType.TexUV2);
            int count = idx?.Length ?? v.Length;
            var moved = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) moved[i] = move(v[i]);
            var ov = new Vector3[count]; var on = new Vector3[count]; var oc = col != null ? new Color[count] : null;
            var ou0 = u0 != null && u1 != null ? new Vector2[count] : null; var ou1 = ou0 != null ? new Vector2[count] : null;
            for (int t = 0; t + 2 < count; t += 3)
            {
                int i0 = idx?[t] ?? t, i1 = idx?[t + 1] ?? t + 1, i2 = idx?[t + 2] ?? t + 2;
                // Sens de la facette : celui qu'avait la normale d'origine par rapport à l'enroulement.
                float side = Mathf.Sign((v[i1] - v[i0]).Cross(v[i2] - v[i0]).Dot(nr[i0] + nr[i1] + nr[i2]));
                var fn = (moved[i1] - moved[i0]).Cross(moved[i2] - moved[i0]) * (side == 0 ? 1 : side);
                fn = fn.LengthSquared() > 1e-16f ? fn.Normalized() : nr[i0];
                int j = 0;
                foreach (int i in new[] { i0, i1, i2 }) { ov[t + j] = moved[i]; on[t + j] = fn; if (oc != null) oc[t + j] = col[i]; if (ou0 != null) (ou0[t + j], ou1[t + j]) = (u0[i], u1[i]); j++; }
            }
            var arr = new Godot.Collections.Array();
            arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = ov;
            arr[(int)Mesh.ArrayType.Normal] = on;
            if (oc != null) arr[(int)Mesh.ArrayType.Color] = oc;
            if (ou0 != null) (arr[(int)Mesh.ArrayType.TexUV], arr[(int)Mesh.ArrayType.TexUV2]) = (ou0, ou1);
            res.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            res.SurfaceSetMaterial(s, src.SurfaceGetMaterial(s));
        }
        return res;
    }
}

/// <summary>Requêtes sur la surface d'une pièce posée : point le plus proche, lancer de rayon.</summary>
public static class Surface
{
    /// <summary>Triangle d'une pièce au repos, dans le repère de la pièce, et maillage auquel il appartient.</summary>
    public readonly record struct Tri(Vector3 A, Vector3 B, Vector3 C, MeshInstance3D Mesh);

    /// <summary>Triangles des maillages propres à une pièce, membres au repos.</summary>
    public static List<Tri> Triangles(Node3D piece)
    {
        var res = new List<Tri>();
        foreach (var m in SeamFuser.OwnMeshes(piece))
        {
            var xf = PartValidator.RelativeTransform(m, piece);
            var f = Flesh(m.Mesh);
            for (int i = 0; i + 2 < f.Length; i += 3) res.Add(new Tri(xf * f[i], xf * f[i + 1], xf * f[i + 2], m));
        }
        return res;
    }

    /// <summary>Triangles d'un maillage sans ses mèches, plumes ou écailles : un œil se pose sur la peau, pas sur un poil.</summary>
    public static Vector3[] Flesh(Mesh m)
    {
        if (!Enumerable.Range(0, m.GetSurfaceCount()).Any(s => SoftNormals.MatterOf(m, s) >= SoftNormals.Matter.Poil)) return m.GetFaces();
        var res = new List<Vector3>();
        for (int s = 0; s < m.GetSurfaceCount(); s++)
        {
            if (SoftNormals.MatterOf(m, s) >= SoftNormals.Matter.Poil) continue;
            var a = m.SurfaceGetArrays(s);
            var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            if (a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil) res.AddRange(v);
            else foreach (int i in a[(int)Mesh.ArrayType.Index].AsInt32Array()) res.Add(v[i]);
        }
        return res.ToArray();
    }

    /// <summary>Point de la surface le plus proche de p (repère de la pièce), normale sortante lissée, maillage touché.</summary>
    public static (Vector3 point, Vector3 normal, MeshInstance3D mesh) Closest(List<Tri> tris, Vector3 p, float smooth = 0.05f)
    {
        float best = float.MaxValue; var at = p; MeshInstance3D mesh = null;
        foreach (var t in tris)
        {
            var q = SeamFuser.ClosestOnTriangle(p, t.A, t.B, t.C);
            float d = q.DistanceSquaredTo(p);
            if (d < best) { best = d; at = q; mesh = t.Mesh; }
        }
        var n = Vector3.Zero;
        foreach (var t in tris)
        {
            float d = SeamFuser.ClosestOnTriangle(at, t.A, t.B, t.C).DistanceTo(at);
            if (d > smooth) continue;
            // Godot enroule les faces avant dans le sens horaire.
            n += (t.C - t.A).Cross(t.B - t.A).Normalized() * (1f - d / smooth + 0.01f);
        }
        return (at, n.LengthSquared() > 1e-8f ? n.Normalized() : Vector3.Right, mesh);
    }

    /// <summary>
    /// Premier impact d'un rayon (monde) sur une pièce telle qu'elle est posée à l'écran, membres pliés compris.
    /// Rend la distance et le point touché ramené dans la pièce au repos.
    /// </summary>
    public static (float distance, Vector3 rest)? Ray(Node3D piece, Vector3 from, Vector3 dir)
    {
        (float, Vector3)? best = null; float bd = float.MaxValue;
        foreach (var m in SeamFuser.OwnMeshes(piece))
        {
            var g = m.GlobalTransform; var inv = g.AffineInverse();
            Vector3 o = inv * from, u = inv.Basis * dir;   // u non normé : t reste une distance monde
            if (!Crosses(m.GetAabb(), o, u)) continue;
            var f = m.Mesh.GetFaces();
            for (int i = 0; i + 2 < f.Length; i += 3)
            {
                Vector3 a = f[i], e1 = f[i + 1] - a, e2 = f[i + 2] - a, h = u.Cross(e2);
                float det = e1.Dot(h);
                if (Mathf.Abs(det) < 1e-12f) continue;
                var s = o - a; float x = s.Dot(h) / det;
                if (x < 0 || x > 1) continue;
                var q = s.Cross(e1); float y = u.Dot(q) / det;
                if (y < 0 || x + y > 1) continue;
                float t = e2.Dot(q) / det;
                if (t <= 1e-5f || t >= bd) continue;
                bd = t;
                var rest = m.HasMeta("repos") ? m.GetMeta("repos").AsTransform3D() : PartValidator.RelativeTransform(m, piece);
                best = (t, rest * (o + u * t));
            }
        }
        return best;
    }

    static bool Crosses(Aabb b, Vector3 o, Vector3 u)
    {
        float lo = 0, hi = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            float a = b.Position[i] - 1e-4f, z = b.End[i] + 1e-4f;
            if (Mathf.Abs(u[i]) < 1e-12f) { if (o[i] < a || o[i] > z) return false; continue; }
            float t0 = (a - o[i]) / u[i], t1 = (z - o[i]) / u[i];
            lo = Mathf.Max(lo, Mathf.Min(t0, t1)); hi = Mathf.Min(hi, Mathf.Max(t0, t1));
        }
        return lo <= hi;
    }
}
