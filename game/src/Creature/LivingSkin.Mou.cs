using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Chairs molles : barbillons, poches. Un maillage nommé « Mou… » pend de son origine comme une petite corde ; un maillage
/// nommé « Poche… » reste cousu par le haut et ballotte par le bas ; un maillage nommé « Vessie… » tient au dos par son pied, tremble comme une outre et se gonfle. Rien d'autre à déclarer : la chair voyage avec sa pièce,
/// donc elle se greffe partout, à toutes les tailles.
/// </summary>
public partial class LivingSkin
{
    class Chair
    {
        public Vector3 At, Dir; public float L;      // racine, direction et longueur au repos (espace créature)
        public (int bone, float w)[] Hote;           // os de la peau qui la porte, à sa racine
        public int Os, N; public bool Poche, Vessie;         // premier os, nombre d'os
        public Vector3[] P, V; public Vector3 Racine; public bool Prete;   // simulation, dans le monde
    }
    readonly List<Chair> _chairs = new();
    /// <summary>La bête porte une vessie ; et ce qu'elle a pris d'air de plus qu'au repos (0,3 : un tiers plus large).</summary>
    public bool Vessie { get; private set; }
    public float Souffle;
    /// <summary>Durée de l'image, donnée avant Commit par la marche ; nulle : la chair pend, immobile.</summary>
    public float Dt;

    /// <summary>Pour les essais : angle de chaque chair avec son repos (rad), et sa longueur rapportée à celle du repos.</summary>
    public IEnumerable<(float ecart, float tire)> Bouts()
    {
        var g = _c.GlobalTransform; float ech = g.Basis.Y.Length();
        foreach (var c in _chairs) if (c.Prete) { var d = c.P[^1] - c.Racine; float l = c.N == 1 ? d.Length() : c.P[0].DistanceTo(c.Racine) + c.P[1].DistanceTo(c.P[0]); yield return ((g.Basis * c.Dir).AngleTo(d), l / (c.L * ech)); } else yield return (0f, 1f);
    }

    /// <summary>À appeler quand tous les segments sont déclarés.</summary>
    void Pendent()
    {
        foreach (var (key, piece) in _c.Parts)
            foreach (var m in SeamFuser.OwnMeshes(piece).ToList())
            {
                string nom = m.Name; bool vessie = nom.StartsWith("Vessie"), poche = vessie || nom.StartsWith("Poche"); Vessie |= vessie; if (!poche && !nom.StartsWith("Mou") || _groups.ContainsKey(m)) continue;
                if (GroupOf(m.GetParent()) is not { } hote) continue;
                var xf = Rel(m); var pts = Surface.Flesh(m.Mesh).Select(v => xf * v).ToArray(); if (pts.Length == 0) continue;
                var c = new Chair { At = xf.Origin, Os = _bones.Count, N = poche ? 1 : 2, Poche = poche, Vessie = vessie };
                // La poche pend de sa couture vers son milieu ; le barbillon va de sa racine à son point le plus éloigné.
                var bout = pts.MaxBy(p => p.DistanceSquaredTo(c.At)) - c.At; c.Dir = (poche ? pts.Aggregate((a, b) => a + b) / pts.Length - c.At : bout).Normalized();
                c.L = Mathf.Max(0.02f, pts.Max(p => (p - c.At).Dot(c.Dir)));
                var mix = new Mix(); Weigh(hote, c.At, mix); c.Hote = Enumerable.Range(0, mix.N).Select(i => (mix.I[i], mix.W[i])).ToArray();
                for (int i = 0; i < c.N; i++) _bones.Add(new Bone { Node = m, BindInv = xf.AffineInverse() });
                c.P = new Vector3[c.N]; c.V = new Vector3[c.N]; _chairs.Add(c);
                _groups[m] = new Group
                {
                    Rigid = false,
                    Base = (x, w, o) =>
                    {
                        float t = (x - c.At).Dot(c.Dir) / c.L, a = c.Poche ? Mathf.Clamp(t, 0f, 1f) : Mathf.SmoothStep(0.02f, 0.26f, t), b = c.Poche ? 0f : Mathf.SmoothStep(0.34f, 0.70f, t);
                        if (c.Poche) a *= a * (3f - 2f * a);
                        if (a < 1f) foreach (var (k, p) in c.Hote) o.Add(k, p * (1f - a) * w);
                        o.Add(c.Os, a * (1f - b) * w); if (b > 0f) o.Add(c.Os + 1, a * b * w);
                    },
                };
            }
    }

    /// <summary>Balance les chairs : leur racine suit la peau, leur poids suit le monde, avec du retard.</summary>
    void Ballotte()
    {
        float dt = Mathf.Min(Dt, 0.05f); Dt = 0f; if (_chairs.Count == 0) return;
        var g = _c.IsInsideTree() ? _c.GlobalTransform : _c.Transform; var inv = g.AffineInverse(); float ech = g.Basis.Y.Length();
        foreach (var c in _chairs)
        {
            Vector3 x = Vector3.Zero, y = Vector3.Zero, z = Vector3.Zero, o = Vector3.Zero;
            foreach (var (b, w) in c.Hote) { var t = _bones[b].Now; x += t.Basis.X * w; y += t.Basis.Y * w; z += t.Basis.Z * w; o += t.Origin * w; }
            var hote = new Transform3D(new Basis(x, y, z), o); var tour = hote.Basis.Orthonormalized(); var ici = hote * c.At;
            var racine = g * ici; float l = c.L * ech / c.N;
            // Au repos, un barbillon tombe droit dans le monde, quelle que soit la pose du cou ; une poche tient à sa mâchoire.
            var pend = (g.Basis * (c.Poche ? tour * c.Dir : c.Dir)).Normalized();
            if (!c.Prete || dt <= 0f || racine.DistanceTo(c.Racine) > 0.8f)
            {
                for (int i = 0; i < c.N; i++) { c.P[i] = racine + pend * (l * (i + 1)); c.V[i] = Vector3.Zero; }
                c.Prete = dt > 0f; c.Racine = racine;
            }
            else
            {
                const int Pas = 2; float h = dt / Pas; var v0 = (racine - c.Racine) / dt; var de = c.Racine;
                float k = c.Vessie ? 150f / Mathf.Clamp(l / 0.35f, 0.5f, 3f) : c.Poche ? 110f : Mathf.Clamp(14f / l, 40f, 160f), f = c.Poche ? 5f : 5.5f; var poitrail = g * _bones[Spine - 1].Now; var dedans = poitrail.AffineInverse();
                for (int s = 1; s <= Pas; s++)
                {
                    var haut = de.Lerp(racine, (float)s / Pas); var vh = v0;
                    for (int i = 0; i < c.N; i++)
                    {
                        var avant = c.P[i]; c.V[i] += ((haut + pend * l - c.P[i]) * k - (c.V[i] - vh) * f) * h;
                        var d = c.P[i] + c.V[i] * h - haut;
                        if (c.Poche) d = pend * l + (d - pend * l).LimitLength((c.Vessie ? 0.16f : 0.45f) * l);
                        else
                        {
                            d = d.LengthSquared() > 1e-10f ? d.Normalized() * l : pend * l;
                            float ang = pend.AngleTo(d); if (ang > 0.6f) d = pend.Slerp(d.Normalized(), 0.6f / ang) * l;
                            // Le poitrail l'arrête : il ne recule pas derrière sa place au repos.
                            var q = dedans * (haut + d); float mur = c.At.Z + c.Dir.Z * c.L * (i + 1) / c.N - 0.10f * c.L * (i + 1) / c.N;
                            if (q.Z < mur) d = (poitrail * (q with { Z = mur }) - haut).Normalized() * l;
                        }
                        c.P[i] = haut + d; c.V[i] = (c.P[i] - avant) / h; haut = c.P[i]; vh = c.V[i];
                    }
                }
                c.Racine = racine;
            }
            if (c.Vessie)
            {
                // Elle s'enfle surtout en largeur, autour de son pied.
                var ec = inv.Basis * (c.P[0] - racine - pend * l); var b = hote.Basis * Basis.FromScale(new Vector3(1f + Souffle, 1f + 0.62f * Souffle, 1f + 0.90f * Souffle));
                _bones[c.Os].Now = new Transform3D(b, ici + ec - b * c.At); continue;
            }
            if (c.Poche) { var ecart = inv.Basis * (c.P[0] - racine - pend * l); _bones[c.Os].Now = new Transform3D(hote.Basis, hote.Origin + ecart); continue; }
            var repos = tour * c.Dir; var ou = ici; var pivot = c.At; var h0 = racine;
            for (int i = 0; i < c.N; i++)
            {
                var vers = (inv.Basis * (c.P[i] - h0)).Normalized(); var axe = repos.Cross(vers);
                var r = axe.LengthSquared() < 1e-9f ? Basis.Identity : new Basis(axe.Normalized(), repos.AngleTo(vers));
                var b = r * hote.Basis; _bones[c.Os + i].Now = new Transform3D(b, ou - b * pivot);
                ou = _bones[c.Os + i].Now * (pivot + c.Dir * (c.L / c.N)); pivot += c.Dir * (c.L / c.N); h0 = c.P[i];
            }
        }
    }
}
