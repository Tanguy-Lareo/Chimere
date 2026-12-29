using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Se rendre d'un point à l'autre des galeries : un graphe de repères de passage, posé une fois pour toutes.</summary>
public partial class Entrailles
{
    readonly List<Vector2> _reperes = new(); readonly List<List<(int j, float l)>> _liens = new();
    public IReadOnlyList<Vector2> Reperes => _reperes;

    /// <summary>Une bête à pied tient-elle ici ? Ni paroi, ni pied de géant, ni eau profonde.</summary>
    public bool Praticable(Vector2 q)
    {
        if (Libre(q) < 0.7f || M.LacR > 0 && q.DistanceTo(M.Lac) < M.LacR * 0.74f) return false; foreach (var (p, r) in Pieds) if (q.DistanceTo(p) < r + 0.5f) return false; return true;
    }

    bool Droit(Vector2 a, Vector2 b) { float d = a.DistanceTo(b); int n = Mathf.CeilToInt(d / 1.4f); for (int i = 1; i <= n; i++) if (!Praticable(a.Lerp(b, i / (float)n))) return false; return true; }

    void PoseReperes()
    {
        void Pose(Vector2 q) { if (Praticable(q) && _reperes.All(o => o.DistanceTo(q) > 2.2f)) _reperes.Add(q); }
        foreach (var g in M.Galeries) for (int i = 0; i < g.P.Count; i++) Pose(g.P[i]);
        foreach (var o in M.Salles) { Pose(o.P); foreach (float l in o.Majeure ? new[] { 0.35f, 0.62f, 0.85f } : new[] { 0.6f }) for (int i = 0; i < (o.Majeure ? 12 : 6); i++) Pose(o.P + Vector2.FromAngle(i * Mathf.Tau / (o.Majeure ? 12 : 6)) * o.R * l); }
        for (int i = 0; i < _reperes.Count; i++) _liens.Add(new());
        for (int i = 0; i < _reperes.Count; i++) for (int j = i + 1; j < _reperes.Count; j++) { float d = _reperes[i].DistanceTo(_reperes[j]); if (d < 13f && Droit(_reperes[i], _reperes[j])) { _liens[i].Add((j, d)); _liens[j].Add((i, d)); } }
    }

    int Pres(Vector2 q)
    {
        int m = -1; float d = 1e9f; for (int e = 0; e < 2 && m < 0; e++) for (int i = 0; i < _reperes.Count; i++) { float l = _reperes[i].DistanceSquaredTo(q); if (l < d && (e == 1 || l < 260f && EnVue(q, _reperes[i]))) { d = l; m = i; } } return m;
    }

    /// <summary>Où marcher d'abord pour aller de a à b, et la longueur du trajet ; b lui-même s'il est en vue.</summary>
    public Vector2 Etape(Vector2 a, Vector2 b, out float longueur)
    {
        longueur = a.DistanceTo(b); if (Droit(a, b)) return b; int de = Pres(a), vers = Pres(b); if (de < 0 || vers < 0) return b;
        // Depuis l'arrivée : chaque repère sait alors par où continuer.
        int n = _reperes.Count; var d = new float[n]; Array.Fill(d, 1e9f); var suite = new int[n]; var fait = new bool[n]; d[vers] = 0; suite[vers] = -1; var file = new PriorityQueue<int, float>(); file.Enqueue(vers, 0);
        while (file.TryDequeue(out int i, out _)) { if (fait[i]) continue; fait[i] = true; if (i == de) break; foreach (var (j, l) in _liens[i]) if (d[i] + l < d[j]) { d[j] = d[i] + l; suite[j] = i; file.Enqueue(j, d[j]); } }
        if (d[de] > 1e8f) return b; longueur = d[de] + a.DistanceTo(_reperes[de]) + b.DistanceTo(_reperes[vers]);
        int k = de; for (int e = 0; e < 5 && suite[k] >= 0 && Droit(a, _reperes[suite[k]]); e++) k = suite[k]; return _reperes[k];
    }

    /// <summary>Où fuir : le repère en vue d'où le danger est le plus loin.</summary>
    public Vector2 Abri(Vector2 a, Vector2 danger)
    {
        var m = a; float note = -1e9f; foreach (var q in _reperes) { float d = q.DistanceTo(a); if (d is < 3f or > 15f || !Droit(a, q)) continue; float n = q.DistanceTo(danger) + 6f * (q - a).Normalized().Dot((a - danger).Normalized()); if (n > note) { note = n; m = q; } } return m;
    }
}

public partial class Globe
{
    /// <summary>Le massif où se trouve ce point de la scène, s'il est dans une galerie.</summary>
    public Massif Antre_(Vector3 p, out Vector2 q, out Entrailles e) { var m = Lis(p, out q, out var c, out _, out _); e = m == null || c.W < -1.5f ? null : EntraillesDe(m); return e == null ? null : m; }

    Vector3 Place(Massif m, Vector2 q) { float f = m.Lit(q, out var c) ? c.F : m.Plaine; return VersScene(m.Plan.De(q) * (_r + f)); }

    /// <summary>Prochaine étape d'une bête à pied quand la montagne est sur sa route ; nul : tout droit. Longueur : ce qu'il reste à marcher.</summary>
    public Vector3? Detour(Vector3 de, Vector3 vers, out float longueur)
    {
        longueur = new Vector2(de.X - vers.X, de.Z - vers.Z).Length(); if (P.Massifs.Count == 0) return null; var haut = Vector3.Up * 0.5f;
        var a = Antre_(de + haut, out var qa, out var ea); var b = Antre_(vers + haut, out var qb, out var eb); if (a == null && b == null) return null;
        if (a != null && b != null) { if (a != b) return null; var q = ea.Etape(qa, qb, out longueur); return q == qb ? null : Place(a, q); }
        var m = a ?? b; var e = ea ?? eb; if (a == null) qa = m.Plan.Vers(VersPlanete(de).Normalized()); else qb = m.Plan.Vers(VersPlanete(vers).Normalized());
        // Par la bouche la plus commode.
        Entree par = null; float mieux = 1e9f; foreach (var o in m.Entrees) { var dedans = a != null ? qa : qb; var dehors = a != null ? qb : qa; e.Etape(dedans, o.G.P[Mathf.Min(2, o.G.P.Count - 1)], out float l); l += o.P.DistanceTo(dehors); if (l < mieux) { mieux = l; par = o; } }
        longueur = mieux; var devant = par.P - par.U * 5f; var gorge = par.G.P[Mathf.Min(2, par.G.P.Count - 1)];
        if (a != null) return qa.DistanceTo(gorge) > 5f ? Place(m, e.Etape(qa, gorge, out _)) : Scene(devant); return qa.DistanceTo(devant) > 5f && qa.DistanceTo(gorge) > 9f ? Scene(devant) : Place(m, gorge);
        Vector3 Scene(Vector2 q) { var d = m.Plan.De(q); return VersScene(d * (_r + P.Altitude(d))); }
    }

    public Vector3 Abri(Vector3 de, Vector3 danger)
    {
        var m = Antre_(de + Vector3.Up * 0.5f, out var q, out var e); if (m == null) return de + (de - danger); return Place(m, e.Abri(q, m.Plan.Vers(VersPlanete(danger).Normalized())));
    }

    /// <summary>Un point libre d'une galerie, à une distance donnée de la bête, sur le même étage qu'elle.</summary>
    public Vector3? CoinDeGalerie(Vector3 autour, float min, float max, Random r, bool enVue)
    {
        var m = Antre_(autour + Vector3.Up * 0.5f, out var q, out var e); if (m == null) return null;
        for (int i = 0; i < 30; i++) { var p = e.Reperes[r.Next(e.Reperes.Count)] + Vector2.FromAngle((float)r.NextDouble() * Mathf.Tau) * (float)r.NextDouble() * 3f; float d = p.DistanceTo(q); if (d < min || d > max || !e.Praticable(p) || !m.Lit(p, out var c) || c.S < 12f || enVue && !e.EnVue(q, p)) continue; return Place(m, p); }
        return null;
    }
}
