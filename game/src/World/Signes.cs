using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Ce que le grand prédateur laisse derrière lui : carcasses rongées, arbres couchés, empreintes. Semés sur sa ronde et sur le
/// chemin de l'arrivée, toujours aux mêmes endroits ; levés à l'approche, effacés au loin.
/// </summary>
public class Signes
{
    public enum Genre { Carcasse, Troncs, Empreintes }
    public class Site { public Genre G; public Vector3 Dir; public float Cap; public int Graine; public Node3D N; /// <summary>Herbe arrachée : points du site et rayons.</summary>
        public readonly List<(Vector3 P, float R)> Foulees = new(); }
    public readonly List<Site> Sites = new(); public int Leves => Sites.Count(s => s.N != null);

    const float Portee = 165f; readonly Globe _g; readonly float _taille; float _t; readonly HashSet<Genre> _dits = new(); bool _eteint; readonly Material _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/solide.gdshader") };

    public Signes(Globe g, IReadOnlyList<Vector3> ronde, Vector3 centre, int graine, float poids)
    {
        _g = g; _taille = Mathf.Clamp(Mathf.Pow(poids / 700f, 0.33f), 0.8f, 1.5f); var p = g.P; var r = new Random(graine * 71 + 9); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        void Pose(Genre q, Vector3 d, Vector3 vers)
        {
            for (int i = 0; i < 8; i++)
            {
                var b = Planete.Base(d); float a = R(0, Mathf.Tau), l = R(3f, 9f + 5f * i); var e = (d * p.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
                if (p.AltitudeNue(e) < 0.7f || p.AplombNu(e) < 0.86f || p.Danger(e) < 2f || p.Lieux.Any(x => x.Dir.DistanceTo(e) * p.Rayon < x.Emprise + 6f) || Sites.Any(x => x.Dir.DistanceTo(e) * p.Rayon < 14f)) continue;
                var c = Planete.Base(e); var v = vers - e; Sites.Add(new Site { G = q, Dir = e, Cap = Mathf.Atan2(v.Dot(c.X), v.Dot(c.Z)), Graine = r.Next() }); return;
            }
        }
        for (int i = 0; i < ronde.Count; i++) { var suite = ronde[(i + 1) % ronde.Count]; Pose((Genre)(i % 3), ronde[i], suite); if (i % 2 == 0) Pose(Genre.Empreintes, ronde[i].Slerp(suite, 0.5f).Normalized(), suite); }
        // Quelques avant-postes sur le chemin de l'arrivée : on le devine bien avant d'entrer chez lui.
        for (int i = 0; i < 4; i++) Pose(i switch { 0 or 2 => Genre.Empreintes, 1 => Genre.Carcasse, _ => Genre.Troncs }, g.Arrivee.Slerp(centre, 0.30f + 0.13f * i).Normalized(), centre);
    }

    /// <summary>Sans maître ni ronde : pour sculpter un reste isolé (Vestiges.cs).</summary>
    public Signes(Globe g, float taille) { _g = g; _taille = taille; }

    /// <summary>Il est mort : plus rien à deviner.</summary>
    public void Eteint() => _eteint = true;

    public void Suit(Vector3 ici, float dt)
    {
        if ((_t -= dt) > 0) return; _t = 0.35f; Site prochain = null; float mieux = Portee;
        foreach (var s in Sites) { float d = s.Dir.DistanceTo(ici) * _g.P.Rayon; if (s.N != null && d > Portee * 1.18f) { s.N.QueueFree(); s.N = null; } else if (s.N == null && d < mieux) { mieux = d; prochain = s; } }
        if (prochain != null) Leve(prochain);
    }

    readonly Vector4[] _foulees = new Vector4[10]; bool _foule;
    /// <summary>À chaque image : l'herbe manque là où il a marché ou mangé, sur le site le plus proche.</summary>
    public void Foule(Vector3 ici)
    {
        Site s = null; float mieux = 55f; foreach (var o in Sites) if (o.N != null && o.Foulees.Count > 0 && o.Dir.DistanceTo(ici) * _g.P.Rayon is var d && d < mieux) { mieux = d; s = o; }
        if (s == null) { if (_foule) _g.Foule(0, _foulees, 0); _foule = false; return; }
        var t = s.N.GlobalTransform; int n = Mathf.Min(s.Foulees.Count, _foulees.Length); for (int i = 0; i < n; i++) { var q = t * s.Foulees[i].P; _foulees[i] = new Vector4(q.X, q.Y, q.Z, s.Foulees[i].R); }
        _g.Foule(0, _foulees, n); _foule = true;
    }

    /// <summary>Premier signe de chaque sorte rencontré de près : ce qu'on en pense.</summary>
    public string Croise(Vector3 ici)
    {
        if (_eteint || _dits.Count == 3) return null;
        foreach (var s in Sites) if (s.N != null && !_dits.Contains(s.G) && s.Dir.DistanceTo(ici) * _g.P.Rayon < 6f) { _dits.Add(s.G); return s.G switch { Genre.Carcasse => "Des os broyés. Rien d’ici n’a une gueule pareille.", Genre.Troncs => "Les troncs sont couchés, tous du même côté.", _ => "Une empreinte. Tu tiens tout entière dedans." }; }
        return null;
    }

    // ---------- Formes ----------

    static readonly Color Os = new(0.62f, 0.57f, 0.46f), Sang = new(0.30f, 0.036f, 0.028f), Boue = new(0.055f, 0.047f, 0.040f), Bois = new(0.17f, 0.125f, 0.095f), Coeur = new(0.46f, 0.33f, 0.20f);

    public void Leve(Site s)
    {
        var f = new Facettes(); var r = new Random(s.Graine); var p = _g.P; var b = Planete.Base(s.Dir) * new Basis(Vector3.Up, s.Cap); float y0 = p.Rayon + p.Altitude(s.Dir); var inv = b.Inverse(); s.N = new Node3D { Name = "Signe" + s.G, Transform = new Transform3D(b, s.Dir * y0) };
        // Un point du sol, « h » au-dessus, vu depuis le site : z devant, x à gauche.
        Vector3 S(float x, float z, float h) { var d = (s.Dir * p.Rayon + b.X * x + b.Z * z).Normalized(); return inv * (d * (p.Rayon + p.Altitude(d) + h) - s.Dir * y0); }
        float R(float a, float c) => a + (c - a) * (float)r.NextDouble(); s.Foulees.Clear(); Color N(Color c, float e = 0.25f) => Facettes.Nuance(c, R(1 - e, 1 + e));
        void Flaque(float x, float z, float q, Color c, float etire, float h)
        {
            int n = 13; var l = Enumerable.Range(0, n).Select(_ => q * R(0.62f, 1.15f)).ToArray(); var o = S(x, z, h); var sous = new Vector3(0, -20, 0);
            for (int i = 0; i < n; i++) { int k = (i + 1) % n; float a = Mathf.Tau * i / n, e = Mathf.Tau * k / n; f.TriDehors(o, S(x + Mathf.Cos(a) * l[i], z + Mathf.Sin(a) * l[i] * etire, h), S(x + Mathf.Cos(e) * l[k], z + Mathf.Sin(e) * l[k] * etire, h), sous, N(c)); }
        }
        switch (s.G)
        {
            case Genre.Carcasse:
            {
                // Couchée sur le dos : l'échine à terre, les côtes dressées comme des crocs, ouvertes par le milieu.
                float t = R(1.35f, 1.9f) * _taille; s.Foulees.Add((S(0, 0, 0), 1.9f * t)); Flaque(R(-0.3f, 0.3f), 0.1f, 1.15f * t, Sang, 1.45f, 0.045f); Flaque(R(-0.9f, 0.9f), -2.0f * t, 0.42f * t, Sang, 2.2f, 0.05f); for (int i = 0; i < 6; i++) { float a = R(0, Mathf.Tau); Flaque(Mathf.Cos(a) * R(1.2f, 2f) * t, Mathf.Sin(a) * R(1.4f, 2.4f) * t, R(0.06f, 0.2f) * t, Sang, R(1f, 1.8f), 0.05f); }
                int n = 11; var dos = new List<Vector3>(); float courbe = R(0.25f, 0.6f) * (r.Next(2) == 0 ? 1 : -1);
                for (int i = 0; i <= n + 3; i++) { float u = i / (float)n; dos.Add(S(courbe * t * (u - 0.4f) * (u - 0.4f), Mathf.Lerp(1.35f, -1.35f, u) * t, 0) + Vector3.Up * t * 0.07f); }
                f.Tube(dos, dos.Select((_, i) => (i > n ? 0.055f : 0.085f) * t).ToArray(), 6, N(Os), r); for (int i = 0; i < dos.Count; i++) foreach (int c in new[] { -1, 1 }) f.Tube(new[] { dos[i], dos[i] + new Vector3(c * 0.17f, 0.05f, 0) * t }, new[] { 0.05f * t, 0.015f * t }, 4, N(Os), r);
                for (int i = 0; i < n; i++) foreach (int c in new[] { -1, 1 })
                {
                    double sort = r.NextDouble(); if (sort < 0.10) continue; float u = i / (n - 1f), g = t * (0.62f + 0.40f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(0.18f + 0.74f * u, 0, 1))), couche = R(-0.10f, 0.10f), rec = -0.22f - 0.25f * u; var q = dos[i];
                    Vector3 C(float x, float y) => q + new Vector3(c * (x + couche * y), y, rec * y) * g; var pts = new List<Vector3> { q, C(0.34f, 0.05f), C(0.66f, 0.34f), C(0.76f, 0.74f), C(0.62f, 1.12f), C(0.36f, 1.36f) }; int garde = sort < 0.30 ? 3 : sort < 0.42 ? 4 : 6;
                    f.Tube(pts.Take(garde).ToList(), new[] { 0.055f, 0.052f, 0.048f, 0.040f, 0.030f, 0.008f }.Take(garde).Select((w, k) => (garde < 6 && k == garde - 1 ? 0.012f : w) * t).ToArray(), 5, N(i % 4 == 1 ? Os.Lerp(Sang, 0.4f) : Os), r);
                }
                // Des lambeaux restent entre deux côtes, noirs de sang séché.
                for (int k = 0; k < 4; k++) { int i = r.Next(1, n - 2); float c = r.Next(2) == 0 ? 1 : -1; var a = dos[i] + new Vector3(c * 0.52f, 0.20f, -0.05f) * t; var b0 = dos[i + 1] + new Vector3(c * 0.52f, 0.20f, -0.05f) * t; var bas = (a + b0) / 2 + new Vector3(c * 0.10f, R(0.25f, 0.5f), 0) * t; var chair = N(Sang, 0.4f); f.Tri(a, b0, bas, chair); f.Tri(b0, a, bas, chair); }
                // Le bassin et un fémur encore en place.
                { var h = dos[n]; foreach (int c in new[] { -1, 1 }) f.Tube(new[] { h, h + new Vector3(c * 0.30f, 0.30f, 0.05f) * t, h + new Vector3(c * 0.40f, 0.42f, -0.22f) * t }, new[] { 0.09f * t, 0.085f * t, 0.03f * t }, 5, N(Os), r); f.Tube(new[] { h + new Vector3(0.36f, 0.20f, -0.05f) * t, h + new Vector3(0.95f, 0.42f, -0.30f) * t, S(1.55f * t, -1.75f * t, 0.05f) }, new[] { 0.075f * t, 0.05f * t, 0.06f * t }, 5, N(Os), r); }
                // Le crâne, tourné, mâchoire arrachée à côté.
                { t *= 1.25f; var o = S(R(-0.5f, 0.5f) * t, 1.75f * t, 0) + Vector3.Up * 0.20f * t; var q = new Basis(Vector3.Up, R(-0.9f, 0.9f)) * new Basis(Vector3.Back, R(-0.5f, 0.5f)); var c = new List<Vector3>(); foreach (var (z, l, h) in new[] { (-0.36f, 0.17f, 0.15f), (-0.10f, 0.25f, 0.24f), (0.22f, 0.13f, 0.13f), (0.62f, 0.075f, 0.06f) }) for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6 + 0.5f; c.Add(o + q * new Vector3(Mathf.Cos(a) * l, Mathf.Sin(a) * h, z) * t); }
                  f.Enveloppe(c, (m, v) => N(Os)); foreach (int k in new[] { -1, 1 }) { f.Tube(new[] { o + q * new Vector3(k * 0.16f, 0.10f, -0.02f) * t, o + q * new Vector3(k * 0.262f, 0.12f, 0.02f) * t }, new[] { 0.085f * t, 0.06f * t }, 6, Sang, r); }
                  var m0 = S(0.85f * t, 1.35f * t, 0); f.Tube(new[] { m0 + new Vector3(-0.25f, 0.06f, -0.3f) * t, m0 + new Vector3(0, 0.05f, 0.35f) * t, m0 + new Vector3(0.25f, 0.06f, -0.3f) * t }, new[] { 0.05f * t, 0.035f * t, 0.05f * t }, 5, N(Os), r); }
                for (int i = 0; i < 7; i++) { var o = S(R(-2.4f, 2.4f) * t, R(-2.6f, 2.6f) * t, 0.05f); float a = R(0, Mathf.Tau), l = R(0.18f, 0.42f) * t; var d = new Vector3(Mathf.Cos(a), R(-0.05f, 0.2f), Mathf.Sin(a)) * l; f.Tube(new[] { o - d, o, o + d }, new[] { 0.055f * t, 0.032f * t, 0.05f * t }, 5, N(Os), r); }
                break;
            }
            case Genre.Troncs:
            {
                bool nu = p.ZoneAt(s.Dir) is Zone.Desert or Zone.Feu or Zone.Soufre or Zone.Cristal or Zone.Lagon; int n = r.Next(3, 5);
                // Pas d'arbres ici : des rochers labourés de quatre griffes.
                if (nu) { for (int i = 0; i < n; i++) Rocher(new Vector2(R(-3.5f, 3.5f), (i - n / 2f) * 2.7f)); break; }
                for (int i = 0; i < n; i++)
                {
                    float x = (i - (n - 1) / 2f) * R(2.0f, 3.0f), z = R(-2.5f, 2.5f), l = R(5.5f, 9f), e = R(0.20f, 0.36f), dev = R(-0.3f, 0.3f); var c = N(Bois, 0.2f); Vector3 A(float u) => S(x + dev * u, z + u, e * Mathf.Lerp(1.15f, 0.5f, u / l) + 0.05f);
                    f.Tube(new[] { A(0), A(l * 0.33f), A(l * 0.66f), A(l) }, new[] { e, e * 0.85f, e * 0.62f, e * 0.28f }, 7, c, r);
                    // La souche restée debout, éclatée, et le bois clair de la cassure.
                    var so = S(x - dev * 0.8f, z - 1.0f, -0.15f); float hs = R(0.5f, 1.1f); f.Tube(new[] { so, so + Vector3.Up * hs * 0.5f, so + Vector3.Up * hs }, new[] { e * 1.5f, e * 1.1f, e * 1.0f }, 7, c, r);
                    for (int k = 0; k < 6; k++) { float a = Mathf.Tau * k / 6 + R(-0.2f, 0.2f); var q = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * e * 0.62f; f.Tube(new[] { so + q + Vector3.Up * (hs - 0.1f), so + q * 1.1f + new Vector3(0, hs + R(0.12f, 0.55f), 0.18f) }, new[] { e * 0.36f, 0.01f }, 4, N(Coeur), r); f.Tube(new[] { A(0.1f) + new Vector3(q.X, q.X * 0.4f + e * 0.3f * Mathf.Sin(a), 0), A(0) + new Vector3(q.X, 0.7f * e * Mathf.Sin(a), -R(0.2f, 0.7f)) }, new[] { e * 0.34f, 0.01f }, 4, N(Coeur), r); }
                    for (int k = 0; k < 4; k++) { float u = l * R(0.45f, 0.95f), cote = k % 2 == 0 ? 1 : -1; var q = A(u); f.Tube(new[] { q, q + new Vector3(cote * R(0.4f, 0.8f), R(0.2f, 0.7f), R(0.3f, 0.8f)), q + new Vector3(cote * R(0.8f, 1.5f), R(0.2f, 1.1f), R(0.9f, 1.6f)) }, new[] { e * 0.28f, e * 0.18f, 0.012f }, 4, c, r); }
                    var axe = A(l) - A(0); var corps = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0, Position = (A(0) + A(l)) / 2 }; corps.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(e * 1.5f, e * 1.5f, axe.Length()) } }); s.N.AddChild(corps); corps.Basis = Basis.LookingAt(-axe.Normalized(), Vector3.Up);
                }
                break;
            }
            default:
                float pas = 2.3f * _taille, q0 = 0.42f * _taille;
                for (int i = -4; i <= 4; i++)
                {
                    float c = i % 2 == 0 ? 0.55f : -0.55f, x = c * _taille + 0.25f * Mathf.Sin(i * 0.5f), z = i * pas; Flaque(x, z, q0, Boue, 1.15f, 0.05f); s.Foulees.Add((S(x, z + q0 * 0.7f, 0), q0 * 2.5f));
                    for (int k = -1; k <= 1; k++) { float a = 0.5f * k; float X(float l, float e) => x + Mathf.Sin(a) * l + Mathf.Cos(a) * e; float Z(float l, float e) => z + Mathf.Cos(a) * l * 1.1f - Mathf.Sin(a) * e; float w = 0.15f * _taille; f.TriDehors(S(X(q0 * 0.7f, -w), Z(q0 * 0.7f, -w), 0.055f), S(X(q0 * 0.7f, w), Z(q0 * 0.7f, w), 0.055f), S(X(q0 * 2.35f, 0), Z(q0 * 2.35f, 0), 0.055f), new Vector3(0, -20, 0), N(Boue)); }
                    if (i % 3 == 0) Flaque(x + R(-0.7f, 0.7f), z + R(0.5f, 1.1f), 0.16f, Sang, 1.6f, 0.05f);
                }
                break;
        }
        void Rocher(Vector2 o)
        {
            float t = R(0.8f, 1.6f) * _taille; var c0 = Biomes.Tous[(int)p.ZoneAt(s.Dir)].Roche; var pied = S(o.X, o.Y, 0); var c = new List<Vector3>(); for (int k = 0; k < 22; k++) { float a = Mathf.Tau * k / 11 + R(-0.2f, 0.2f), h = k < 11 ? -0.2f : R(0.7f, 1.2f), l = k < 11 ? R(0.9f, 1.1f) : R(0.45f, 0.7f); c.Add(pied + new Vector3(Mathf.Cos(a) * l, h, Mathf.Sin(a) * l) * t); }
            f.Enveloppe(c, (m, v) => N(c0, 0.15f)); for (int k = 0; k < 4; k++) { float x = (k - 1.5f) * 0.20f; f.Tube(new[] { pied + new Vector3(x * 1.2f, 1.02f, -0.35f) * t, pied + new Vector3(x, 0.86f, 0.62f) * t, pied + new Vector3(x * 0.9f, 0.30f, 0.90f) * t }, new[] { 0.02f * t, 0.05f * t, 0.015f * t }, 4, Facettes.Nuance(c0, 0.28f), r); }
        }
        s.N.AddChild(new MeshInstance3D { Mesh = f.Maillage(_mat), VisibilityRangeEnd = Portee * 0.95f }); _g.AddChild(s.N);
    }
}
