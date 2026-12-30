using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Atelier de maillage low poly : chaque triangle a ses propres sommets et sa normale (ombrage plat),
/// la couleur est portée par les sommets. Sert à tout le décor généré par code.
/// </summary>
public partial class Facettes
{
    public readonly List<Vector3> V = new();
    public readonly List<Vector3> N = new();
    public readonly List<Color> C = new();
    /// <summary>Lueurs du sol (rougeoiement, veines) ; vide pour tout le reste du décor.</summary>
    public readonly List<Vector2> U = new();

    /// <summary>Sommets du sol proprement dit, avant les jupes.</summary>
    public int Plein;

    public int Triangles => V.Count / 3;

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        var n = (c - a).Cross(b - a);   // sens horaire = face avant dans Godot
        if (n.LengthSquared() < 1e-12f) return;
        n = n.Normalized();
        V.Add(a); V.Add(b); V.Add(c); N.Add(n); N.Add(n); N.Add(n); C.Add(ca); C.Add(cb); C.Add(cc);
        if (Moyen != null && !_seul) { Moyen.Tri(a, b, c, ca, cb, cc); Loin.Tri(a, b, c, ca, cb, cc); }
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col) => Tri(a, b, c, col, col, col);

    /// <summary>Triangle orienté pour tourner le dos au point intérieur donné.</summary>
    public void TriDehors(Vector3 a, Vector3 b, Vector3 c, Vector3 dedans, Color col) => TriDehors(a, b, c, dedans, col, col, col);

    public void TriDehors(Vector3 a, Vector3 b, Vector3 c, Vector3 dedans, Color ca, Color cb, Color cc)
    {
        var n = (c - a).Cross(b - a);
        if (n.Dot((a + b + c) / 3f - dedans) >= 0) Tri(a, b, c, ca, cb, cc);
        else Tri(a, c, b, ca, cc, cb);
    }

    public void Ajoute(Facettes f, Transform3D t, float teinte = 1f)
    {
        if (Allege && !_seul && (Moyen ?? f.Moyen) != null) { if (Seul(() => Ajoute(f, t, teinte))) { Moyen.Ajoute(f.Moyen ?? f, t, teinte); Loin.Ajoute(f.Loin ?? f, t, teinte); } return; }
        var nb = t.Basis.Inverse().Transposed();
        bool miroir = t.Basis.Determinant() < 0;
        for (int i = 0; i < f.V.Count; i += 3)
            for (int k = 0; k < 3; k++)
            {
                int j = i + (miroir ? (3 - k) % 3 : k);
                V.Add(t * f.V[j]); N.Add((nb * f.N[j]).Normalized()); C.Add(Nuance(f.C[j], teinte));
            }
    }

    public ArrayMesh Maillage(Material mat = null)
    {
        var m = new ArrayMesh();
        if (V.Count == 0) return m;
        var arr = new Godot.Collections.Array();
        arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = V.ToArray();
        arr[(int)Mesh.ArrayType.Normal] = N.ToArray();
        arr[(int)Mesh.ArrayType.Color] = C.ToArray();
        if (U.Count == V.Count) arr[(int)Mesh.ArrayType.TexUV] = U.ToArray();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        if (mat != null) m.SurfaceSetMaterial(0, mat);
        return m;
    }

    /// <summary>Le même maillage en plusieurs surfaces, une par pas : de quoi étaler un grand relief sur plusieurs images. À poser une fois fini.</summary>
    public IEnumerable<bool> MailleParPas(ArrayMesh m, Material mat, int sommets = 24000)
    {
        for (int i = 0; i < V.Count; i += sommets)
        {
            int n = Math.Min(sommets, V.Count - i); var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = V.GetRange(i, n).ToArray(); arr[(int)Mesh.ArrayType.Normal] = N.GetRange(i, n).ToArray(); arr[(int)Mesh.ArrayType.Color] = C.GetRange(i, n).ToArray();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); m.SurfaceSetMaterial(m.GetSurfaceCount() - 1, mat); yield return true;
        }
    }

    public static Color Nuance(Color c, float f) => new(c.R * f, c.G * f, c.B * f, c.A);

    // ---------- Primitives ----------

    /// <summary>
    /// Tube facetté le long d'un chemin, rayons par point ; anneaux irréguliers. Un rayon final nul fait une pointe.
    /// </summary>
    public void Tube(IList<Vector3> pts, IList<float> rayons, int cotes, Color col, Random rng, float irreg = 0.18f, float contraste = 0.18f)
    {
        float phase0 = 0; if (Seul(() => phase0 = TubePlein(pts, rayons, cotes, col, rng, irreg, contraste))) FutsAlleges(pts, rayons, cotes, phase0, col);
    }

    float TubePlein(IList<Vector3> pts, IList<float> rayons, int cotes, Color col, Random rng, float irreg, float contraste)
    {
        int n = pts.Count;
        var dir0 = (pts[1] - pts[0]).Normalized();
        var u = Mathf.Abs(dir0.Y) < 0.9f ? dir0.Cross(Vector3.Up).Normalized() : dir0.Cross(Vector3.Right).Normalized();
        Vector3[] prev = null;
        float phase = (float)rng.NextDouble() * Mathf.Tau;
        for (int i = 0; i < n; i++)
        {
            var d = (i == 0 ? pts[1] - pts[0] : i == n - 1 ? pts[n - 1] - pts[n - 2] : pts[i + 1] - pts[i - 1]).Normalized();
            u = (u - d * u.Dot(d)).Normalized();
            var v = d.Cross(u);
            var ring = new Vector3[cotes];
            for (int k = 0; k < cotes; k++)
            {
                float a = phase + (k + (i % 2) * 0.5f) * Mathf.Tau / cotes;
                float r = rayons[i] * (1f + ((float)rng.NextDouble() * 2 - 1) * irreg);
                ring[k] = pts[i] + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r;
            }
            if (prev != null)
            {
                var axe = (pts[i] + pts[i - 1]) * 0.5f;
                bool pointe = rayons[i] < 1e-3f;
                for (int k = 0; k < cotes; k++)
                {
                    int k1 = (k + 1) % cotes;
                    float t1 = 1f + ((float)rng.NextDouble() - 0.5f) * 2 * contraste, t2 = 1f + ((float)rng.NextDouble() - 0.5f) * 2 * contraste;
                    if (pointe) { TriDehors(prev[k], prev[k1], pts[i], axe, Nuance(col, t1)); continue; }
                    // Anneaux décalés d'un demi-pas : bandes de triangles régulières.
                    if (i % 2 == 1)
                    {
                        TriDehors(prev[k], prev[k1], ring[k], axe, Nuance(col, t1));
                        TriDehors(prev[k1], ring[k1], ring[k], axe, Nuance(col, t2));
                    }
                    else
                    {
                        TriDehors(prev[k], ring[k], ring[k1], axe, Nuance(col, t1));
                        TriDehors(prev[k], prev[k1], ring[k1], axe, Nuance(col, t2));
                    }
                }
            }
            prev = ring;
        }
        if (rayons[n - 1] >= 1e-3f)
            for (int k = 0; k < cotes; k++) TriDehors(prev[k], prev[(k + 1) % cotes], pts[n - 1], pts[n - 2], col);
        return phase;
    }

    /// <summary>Enveloppe convexe d'un nuage de points (force brute, prévu pour moins de 40 points).</summary>
    public void Enveloppe(IList<Vector3> p, Func<Vector3, Vector3, Color> couleur)
    {
        int n = p.Count;
        var centre = Vector3.Zero;
        foreach (var q in p) centre += q;
        centre /= n;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) for (int k = j + 1; k < n; k++)
        {
            var nr = (p[j] - p[i]).Cross(p[k] - p[i]);
            if (nr.LengthSquared() < 1e-9f) continue;
            nr = nr.Normalized();
            if (nr.Dot(p[i] - centre) < 0) nr = -nr;
            float d = nr.Dot(p[i]);
            bool ok = true;
            for (int m = 0; m < n && ok; m++)
                if (m != i && m != j && m != k && nr.Dot(p[m]) > d + 1e-5f) ok = false;
            if (ok) TriDehors(p[i], p[j], p[k], centre, couleur((p[i] + p[j] + p[k]) / 3f, nr));
        }
    }

    /// <summary>Losange plié (feuille), double face.</summary>
    public void Feuille(Vector3 pied, Vector3 axe, Vector3 cote, float longueur, float largeur, Color col)
    {
        var bout = pied + axe * longueur;
        var mil = pied + axe * longueur * 0.45f;
        var pli = axe.Cross(cote).Normalized() * largeur * 0.22f;
        var a = mil + cote * largeur * 0.5f + pli; var b = mil - cote * largeur * 0.5f + pli;
        if (!Seul(() =>
        {
            Tri(pied, a, bout, col); Tri(pied, bout, a, Nuance(col, 0.8f));
            Tri(pied, bout, b, Nuance(col, 0.85f)); Tri(pied, b, bout, Nuance(col, 0.7f));
        })) return;
        // De loin : un seul pan, deux faces.
        var e = cote * largeur * 0.36f; foreach (var f in new[] { Moyen, Loin }) { f.Tri(pied - e, bout, pied + e, Nuance(col, 0.88f)); f.Tri(pied - e, pied + e, bout, Nuance(col, 0.80f)); }
    }
}
