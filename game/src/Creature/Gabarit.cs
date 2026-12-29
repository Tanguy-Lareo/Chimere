using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Repères de peinture d'une créature, relevés sur la pose d'assemblage : où est chaque pièce, où court l'axe du corps (de la
/// queue au museau) et ceux des membres, où sont les yeux. Lu une fois sur le fil du jeu ; ensuite, plus aucun appel au moteur.
/// </summary>
public sealed class Gabarit
{
    /// <summary>Passage de l'espace créature au repère de repos d'une pièce (corps droit, unités du modèle).</summary>
    public class Repere
    {
        public string Cle, Slot, Id; public bool Droite, Paire; public Transform3D Inv, Apres = Transform3D.Identity; public bool Courbe; public float Echelle; public Vector3 Attache;
        internal SpineCurve Colonne;
        public Vector3 Local(Vector3 p) => Courbe ? Apres * Colonne.Undeform(Inv * p) : Inv * p;
        public Vector3 Sens(Vector3 n) => (Inv.Basis * n).Normalized();
    }

    public readonly Dictionary<string, Repere> Reperes = new();
    /// <summary>Axe du corps, du bout de la queue au museau, et abscisse de chaque point (m) ; zéro au bassin.</summary>
    public readonly Vector3[] Axe; public readonly float[] S;
    /// <summary>Hanche, genou, cheville et bout de chaque membre, par clé de pièce (membre et pied).</summary>
    public readonly Dictionary<string, Vector3[]> Membres = new();
    public readonly List<Vector3> Yeux = new();
    /// <summary>Longueur du dos : l'unité des motifs.</summary>
    public readonly float Dos;
    public readonly Vector3 Tete; public readonly bool ATete; public readonly float QueueBase = float.MinValue; readonly int _tronc;

    public Gabarit(Creature c, float dos)
    {
        Dos = Mathf.Max(dos, 0.2f);
        Transform3D Rel(Node3D n) => PartValidator.RelativeTransform(n, c);
        c.Parts.TryGetValue(Slots.Corps, out var corps);
        foreach (var (cle, piece) in c.Parts)
        {
            var t = Rel(piece); bool droite = cle.EndsWith("_R"); string slot = droite ? cle[..^2] : cle;
            var r = new Repere { Cle = cle, Slot = slot, Droite = droite, Paire = c.Parts.ContainsKey(slot + "_R"), Id = piece.GetMeta("part_id", "").AsString(), Inv = t.AffineInverse(), Echelle = Mathf.Max(0.05f, Mathf.Abs(t.Basis.Scale.Y)), Attache = t.Origin };
            if (c.Spine is { Straight: false } && corps != null)
            {
                if (slot == Slots.Corps) { r.Courbe = true; r.Colonne = c.Spine; }
                // Bosse, crête ou ailes : pliées avec le corps, on les redresse avec lui.
                else if (slot == Slots.Dos && piece.GetParent() is Node3D a && a.HasMeta("rest"))
                { r.Courbe = true; r.Colonne = c.Spine; r.Inv = Rel(corps).AffineInverse(); r.Apres = (a.GetMeta("rest").AsTransform3D() * piece.Transform).AffineInverse(); }
            }
            Reperes[cle] = r;
        }

        var axe = new List<Vector3>(); int zero = 0;
        if (c.TailSegments.Count > 0)
        {
            var q = c.TailSegments.Select(s => Rel(s).Origin).ToList();
            if (q.Count > 1) q.Add(q[^1] * 2 - q[^2]);
            q.Reverse(); axe.AddRange(q);
        }
        int finQueue = axe.Count - 1;
        if (corps != null && c.Spine != null) { zero = axe.Count; for (int i = 0; i <= 4; i++) axe.Add(Rel(corps) * c.Spine.PointAt(i / 4f)); }
        if (c.Neck != null) axe.Add(Rel(c.Neck).Origin);
        if (c.Head != null)
        {
            var t = Rel(c.Head); axe.Add(t.Origin); axe.Add(t * new Vector3(0, 0, 0.2f / Mathf.Max(0.05f, t.Basis.Scale.Z)));
            ATete = true; Tete = t.Origin;
        }
        // Deux points confondus n'ont pas de direction ; seul le profil compte, l'écart de côté est effacé d'abord.
        axe = axe.Select(p => new Vector3(0, p.Y, p.Z)).ToList();
        for (int i = axe.Count - 1; i > 0; i--) if (axe[i].DistanceTo(axe[i - 1]) < 0.01f) { axe.RemoveAt(i); if (zero >= i) zero--; if (finQueue >= i) finQueue--; }
        if (axe.Count < 2) axe = new() { Vector3.Zero, Vector3.Back };
        Axe = axe.ToArray(); S = new float[Axe.Length];
        for (int i = 1; i < S.Length; i++) S[i] = S[i - 1] + Axe[i].DistanceTo(Axe[i - 1]);
        float o = S[Mathf.Clamp(zero, 0, S.Length - 1)]; for (int i = 0; i < S.Length; i++) S[i] -= o;
        if (finQueue >= 0) QueueBase = S[finQueue];
        _tronc = Mathf.Clamp(zero, 0, Mathf.Max(0, Axe.Length - 2));

        foreach (var l in c.Legs.Concat(c.Arms))
        {
            var pts = new[] { Rel(l.Upper).Origin, Rel(l.Lower).Origin, Rel(l.Foot).Origin, Rel(l.Tip).Origin };
            if (l.Souple) { var b = l.Bras[0].Os; pts = new[] { b[0], b[b.Length / 4], b[b.Length / 2], b[^1] }.Select(n => Rel(n).Origin).ToArray(); }
            string cle = Slots.Membres[l.Rang], pied = Slots.FootOf(cle), cote = l.Left ? "" : "_R";
            Membres[cle + cote] = pts; Membres[pied + cote] = pts;
        }
        foreach (var (cle, piece) in c.Parts) if (Slots.Base(cle.EndsWith("_R") ? cle[..^2] : cle) == Slots.Yeux) Yeux.Add(Rel(piece).Origin);
    }

    // ------------------------------------------------------------------ pièce remplacée
    static readonly Dictionary<string, Aabb> _boites = new();
    readonly Dictionary<string, Aabb> _tailles = new();

    static Aabb Boite(string id)
    {
        if (_boites.TryGetValue(id, out var b)) return b;
        Aabb? t = null;
        if (PartRegistry.Get(id) is { Model: not null } def)
        {
            var n = CreatureAssembler.PreviewInstance(def);
            foreach (var m in n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(n as MeshInstance3D))
                if (m?.Mesh != null) { var q = (m == n ? Transform3D.Identity : PartValidator.RelativeTransform(m, n)) * m.GetAabb(); t = t?.Merge(q) ?? q; }
            n.Free();
        }
        return _boites[id] = t ?? new Aabb(-Vector3.One * 0.1f, Vector3.One * 0.2f);
    }

    /// <summary>Relève, sur le fil du jeu, les proportions des pièces qui portaient la peinture et ont été remplacées.</summary>
    public void Prepare(Peinture p)
    {
        foreach (var t in p.Couches.SelectMany(c => c.Traits))
            foreach (var r in Reperes.Values.Where(r => r.Slot == t.Piece && r.Id != t.Sur)) { _tailles[t.Sur] = Boite(t.Sur); _tailles[r.Id] = Boite(r.Id); }
    }

    /// <summary>Ramène un point peint sur une autre pièce aux proportions de celle qui la remplace. Rend aussi le rapport des tailles.</summary>
    public (Func<Vector3, Vector3> place, float rapport)? Transpose(string de, string vers)
    {
        if (de == vers || !_tailles.TryGetValue(de, out var a) || !_tailles.TryGetValue(vers, out var b)) return null;
        var k = new Vector3(b.Size.X / Mathf.Max(a.Size.X, 0.01f), b.Size.Y / Mathf.Max(a.Size.Y, 0.01f), b.Size.Z / Mathf.Max(a.Size.Z, 0.01f));
        Vector3 ca = a.GetCenter(), cb = b.GetCenter();
        return (p => cb + (p - ca) * k, Mathf.Clamp(Mathf.Pow(Mathf.Abs(k.X * k.Y * k.Z), 1f / 3f), 0.4f, 2.5f));
    }

    // ------------------------------------------------------------------ axes

    /// <summary>
    /// Abscisse le long du corps, écart vers le dos et écart latéral. Les segments voisins sont pondérés par leur proximité : les
    /// rayures tournent sans se rompre à l'encolure. Hors de la queue elle-même, la croupe prolonge le dos : une queue qui pend
    /// ne tire pas les rayures des cuisses.
    /// </summary>
    public (float s, float haut) Long(Vector3 p, bool queue)
    {
        int zero = queue ? 0 : _tronc; var q = new Vector3(0, p.Y, p.Z); int n = Axe.Length - 1; float h = 0.10f * Dos, proche = float.MaxValue;
        Span<float> d = stackalloc float[n], t = stackalloc float[n];
        for (int i = zero; i < n; i++)
        {
            var e = Axe[i + 1] - Axe[i]; float u = (q - Axe[i]).Dot(e) / e.LengthSquared(), v = Mathf.Clamp(u, i == zero ? -9f : 0f, i == n - 1 ? 8f : 1f);
            d[i] = (Axe[i] + e * v).DistanceTo(q); proche = Mathf.Min(proche, d[i]);
            // Au creux d'un coude, chaque segment se prolonge un peu : le poitrail n'est pas une grande plage sans rayure.
            t[i] = Mathf.Clamp(u, i == zero ? -9f : -1.5f, i == n - 1 ? 8f : 2.5f);
        }
        float w = 0, s = 0, o = 0;
        for (int i = zero; i < n; i++)
        {
            float k = Mathf.Exp(-(d[i] - proche) / h * 2.5f); if (k < 0.01f) continue;
            var e = Axe[i + 1] - Axe[i]; var dir = e.Normalized(); var haut = new Vector3(0, dir.Z, -dir.Y);
            w += k; s += k * (S[i] + t[i] * e.Length()); o += k * (q - Axe[i] - e * t[i]).Dot(haut);
        }
        return (s / w, o / w);
    }

    /// <summary>Distance parcourue le long d'un membre (m), longueur totale, et point de l'axe le plus proche.</summary>
    public static (float d, float total, Vector3 axe) Membre(Vector3[] m, Vector3 p)
    {
        float cumul = 0, best = float.MaxValue, d = 0; var axe = m[0];
        for (int i = 0; i + 1 < m.Length; i++)
        {
            var e = m[i + 1] - m[i]; float l = e.Length(); if (l < 1e-4f) continue;
            float u = Mathf.Clamp((p - m[i]).Dot(e) / (l * l), i == 0 ? -1f : 0f, i == m.Length - 2 ? 2f : 1f), k = (m[i] + e * u).DistanceTo(p);
            if (k < best) { best = k; d = cumul + u * l; axe = m[i] + e * u; }
            cumul += l;
        }
        return (d, Mathf.Max(cumul, 0.05f), axe);
    }
}
