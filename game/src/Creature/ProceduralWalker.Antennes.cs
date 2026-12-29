using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Ce qui guette et ce qui s'ouvre. Les antennes sont des bras souples (mêmes brins, mêmes ressorts que les tentacules) plantés sur une
/// pièce posée : elles gardent leur pose modelée, l'air les couche, elles ondulent, se dressent à la menace et fouettent la proie.
/// Les volets (collerette, portes d'une gueule) s'ouvrent à la menace, à l'attaque, et pour manger. Rien ici ne suppose un veilleur.
/// </summary>
public partial class ProceduralWalker
{
    readonly List<Brin> _guets = new();
    Spring _ouvre, _porte, _dresse;
    Vector3 _curieux; float _tCurieux;

    /// <summary>Ouverture de la collerette, de 0 (plaquée) à 1.</summary>
    public float Ouverture => _ouvre.X;

    /// <summary>Une « corne » faite de bras souples ou de volets n'est pas une arme : la bête ne charge pas tête baissée avec.</summary>
    static bool Inerte(Node3D piece) => piece.FindChild("Bras1", true, false) != null || piece.FindChild("Volet1", true, false) != null;

    void PrepareAntennes()
    {
        _guets.Clear(); _ouvre = _porte = _dresse = default; int k = 0;
        foreach (var t in _c.Antennes)
        {
            var b = new Brin { T = t, Long = new float[t.N], U = new float[t.N], D = new Vector3[t.N], V = new Vector3[t.N], Phase = Mathf.PosMod(k++ * 0.382f, 1f), Sens = t.Membre.Left ? 1f : -1f };
            for (int i = 0; i < t.N; i++) { b.Long[i] = t.Pas[i].Length() * t.Membre.Scale; b.U[i] = b.L + b.Long[i] * 0.5f; b.L += b.Long[i]; }
            for (int i = 0; i < t.N; i++) b.U[i] /= b.L;
            _guets.Add(b);
        }
        Evase(_guets.Where(b => b.T.Pend).ToList());
    }

    /// <summary>
    /// Filaments plantés trop près les uns des autres (museau étroit) : chacun reçoit son côté, dans l'ordre où ils sont nés autour de la gueule.
    /// Ils s'ouvrent en éventail et ondulent ensemble, sinon ils se croiseraient.
    /// </summary>
    void Evase(List<Brin> l)
    {
        foreach (var b in l) { b.Serre = 0f; b.Eventail = Vector3.Zero; } if (l.Count < 2) return;
        var o = l.Select(b => { var t = PartValidator.RelativeTransform(b.T.Membre.Root, _c); return t * b.T.Os[0].Position; }).ToList(); var c = o.Aggregate(Vector3.Zero, (x, y) => x + y) / l.Count;
        float serre = 1f - Mathf.SmoothStep(0.10f, 0.26f, o.Average(p => new Vector2(p.X - c.X, p.Z - c.Z).Length()) / l.Average(b => b.L)); if (serre <= 0f) return;
        var ordre = Enumerable.Range(0, l.Count).OrderBy(i => Mathf.Atan2(o[i].X - c.X, o[i].Z - c.Z)).ToList();
        // Les rangs se partagent le tour, calés sur la direction moyenne d'où ils sortent.
        float cale = 0f; Vector2 m = Vector2.Zero;
        for (int r = 0; r < ordre.Count; r++) { float a = Mathf.Atan2(o[ordre[r]].X - c.X, o[ordre[r]].Z - c.Z) - Mathf.Tau * r / ordre.Count; m += new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
        if (m.LengthSquared() > 1e-6f) cale = Mathf.Atan2(m.Y, m.X);
        for (int r = 0; r < ordre.Count; r++) { float a = cale + Mathf.Tau * r / ordre.Count; var b = l[ordre[r]]; b.Serre = serre; b.Eventail = new Vector3(Mathf.Sin(a), 0, 0.75f * Mathf.Cos(a) + 0.20f).Normalized(); }
    }

    /// <summary>Pose figée : antennes telles que modelées, volets clos.</summary>
    void PoseAntennes()
    {
        foreach (var b in _guets) { foreach (var o in b.T.Os) o.Basis = Basis.Identity; System.Array.Clear(b.D); if (b.T.Pend) PosePendante(b); }
        foreach (var v in _c.Volets) v.Node.Basis = v.Repos; PosePetales();
        for (int i = 0; i < _doigts.Length; i++) { _doigts[i] = default; _clos[i] = true; }
    }

    /// <summary>
    /// Filament : il sort évasé, tombe, ondule de haut en bas et traîne loin derrière à la course. À la menace, tous s'écartent en filet, bourgeons
    /// relevés et frémissants ; quand la cloche se contracte, ils s'ouvrent un peu.
    /// </summary>
    Vector3 Tombe(Brin b, Transform3D racine, float u, Vector3 vent, Vector3 sortie)
    {
        var o = b.T.Os[b.T.N].Position; for (int i = b.T.N - 1; i > 0; i--) o = b.T.Os[i].Position + o;
        var dehors = Dir((racine.Basis * o) with { Y = 0 }, new Vector3(b.Sens, 0, 0)); dehors = Dir(dehors * 0.5f + new Vector3(Mathf.Cos(b.Phase * 6.28f) * 0.55f * b.Sens, 0, Mathf.Sin(b.Phase * 6.28f) * 0.8f), dehors);
        if (b.Serre > 0f) dehors = Dir(dehors.Lerp(b.Eventail, b.Serre), b.Eventail); var cote = dehors.Cross(Vector3.Up);
        float t = _time * 0.85f + b.Phase * 6.28f * (1f - 0.9f * b.Serre), ample = 0.42f * (0.30f + u) * (1f - 0.45f * b.Serre);
        var veut = Vector3.Down + dehors * (0.95f * (1f - u) * (1f - u) - 0.05f * u + 0.30f * _pouls * (1f - 0.6f * u)) + (vent * 2.6f).LimitLength(1.5f) * (0.35f + 0.65f * u)
                 + cote * ample * Mathf.Sin(t - 4.2f * u) + dehors * ample * 0.9f * Mathf.Sin(t * 0.71f - 3.6f * u + 1.3f) + sortie * 0.5f;
        if (_dresse.X > 0.01f) veut = veut.Lerp(dehors * (1.25f - 0.35f * u) + Vector3.Down * (0.80f - 1.25f * u) + Vector3.Back * 0.25f + cote * 0.12f * u * Mathf.Sin(_time * 25f + b.Phase * 6.28f), 0.9f * _dresse.X);
        return veut;
    }

    /// <summary>
    /// Un filament qui arrive au sol s'y couche en courbe : plus il en est près, moins il descend. « haut » : hauteur de l'os au-dessus du sol ;
    /// « plat » : sens où il s'allonge, gardé d'un os au suivant pour qu'il ne parte pas en zigzag.
    /// </summary>
    static Vector3 AuSol(Vector3 d, float haut, float pas, ref Vector3 plat, Transform3D racine, Brin b)
    {
        float rayon = 2.4f * Mathf.Max(pas, b.L / b.T.N), h = haut - 0.45f * pas; if (h >= rayon) { plat = new Vector3(d.X, 0, d.Z); return d; }
        float creux = -Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - Mathf.Max(0f, h) / rayon, 2f))), dy = Mathf.Max(Mathf.Max(d.Y, creux), -haut / pas);
        if (haut <= 0) dy = Mathf.Min(0.9f, -haut / pas);
        var dehors = Dir((racine.Basis * b.T.Os[b.T.N].Position) with { Y = 0 }, new Vector3(b.Sens, 0, 0));
        plat = Dir(plat * 1.6f + new Vector3(d.X, 0, d.Z) + dehors * 0.15f, dehors); dy = Mathf.Clamp(dy, -0.98f, 0.95f);
        return plat * Mathf.Sqrt(1f - dy * dy) + Vector3.Up * dy;
    }

    /// <summary>Pose figée d'un filament : il tombe droit, quelle que soit la tête qui le porte, et se couche s'il touche terre.</summary>
    void PosePendante(Brin b)
    {
        var racine = PartValidator.RelativeTransform(b.T.Membre.Root, _c); var p = racine * b.T.Os[0].Position; var avant = Quaternion.Identity; var miroir = racine.Basis.Inverse(); var plat = Vector3.Zero;
        for (int i = 0; i < b.T.N; i++)
        {
            var d = Dir(Tombe(b, racine, b.U[i], Vector3.Zero, i == 0 ? (racine.Basis * b.T.Pas[i]).Normalized() : Vector3.Zero), Vector3.Down); float r = b.T.Rayon[i + 1] * b.T.Membre.Scale;
            d = AuSol(d, p.Y - r, b.Long[i], ref plat, racine, b);
            Plie(b, i, miroir, d, ref avant); p += d * b.Long[i];
        }
    }

    void UpdateAntennes(Transform3D xf, float dt)
    {
        if (_guets.Count == 0 && _c.Volets.Count == 0) return;
        bool frappe = Striking && _strikeT < Impact + 0.22f, garde = _menace > 0;
        _ouvre.Step(frappe || garde ? 1f : 0f, frappe ? 24f : garde ? 11f : 3.2f, dt);
        _porte.Step(frappe || _reachHold > 0 ? 1f : garde ? 0.62f : Mathf.Clamp(_jaw.X / 0.35f, 0f, 0.8f), frappe ? 26f : 12f, dt);
        _dresse.Step(garde && !frappe ? 1f : 0f, 8f, dt);
        // Grande ouverte, la collerette tremble ; au repos, elle suit le souffle.
        float tremble = 0.035f * _ouvre.X * Mathf.Sin(_time * 34f), souffle = 0.02f * (1f + Mathf.Sin(_breath));
        float vite = Mathf.SmoothStep(0.6f, 3.2f, Velocity.Length());
        for (int i = 0; i < _c.Volets.Count; i++)
        {
            var v = _c.Volets[i]; if (v.Petale || v.Pince) continue; float o = v.Porte ? _porte.X : _ouvre.X + souffle * (1 - _ouvre.X) + tremble * (i % 2 == 0 ? 1 : -1);
            // Une lame de nageoire respire en vague d'une lame à l'autre ; à pleine allure elle se couche le long du corps.
            if (v.Couche > 0) o += (1 - _ouvre.X) * (0.13f * Mathf.Sin(_time * 1.7f - (i % 3) * 0.8f) * (1 - vite) - v.Couche * vite);
            v.Node.Basis = new Basis(v.Axe, v.Angle * Mathf.Clamp(o, -v.Couche, 1.08f)) * v.Repos;
        }
        if (_guets.Count == 0) return;

        var inv = xf.AffineInverse(); var tourne = xf.Basis.Orthonormalized(); var detourne = tourne.Inverse();
        // De temps en temps, toutes se tournent vers un même point : quelque chose a bougé.
        _tCurieux -= dt; if (_tCurieux <= 0) { _tCurieux = _rng.RandfRange(2.2f, 6.5f); _curieux = _rng.Randf() < 0.35f ? Vector3.Zero : new Vector3(_rng.RandfRange(-1f, 1f), _rng.RandfRange(-0.1f, 0.5f), _rng.RandfRange(0.1f, 1f)).Normalized(); }
        var vent = (detourne * -Velocity * 0.055f).LimitLength(0.42f);
        float elan = Striking ? Mathf.SmoothStep(0f, 0.12f, _strikeT) * (1 - Mathf.SmoothStep(Windup, Windup + 0.06f, _strikeT)) : 0f;
        float fouet = Striking ? Mathf.SmoothStep(Windup, Impact, _strikeT) * (1 - Mathf.SmoothStep(Impact + 0.10f, StrikeEnd, _strikeT)) : 0f;
        bool mange = _reachHold > 0 && !Striking; var bouche = MouthPoint();
        var proie = Striking ? _strikeAt is { } w0 ? inv * w0 : bouche + new Vector3(0, 0, 0.5f) : mange ? inv * _reachAt : bouche;

        foreach (var b in _guets)
        {
            var racine = PartValidator.RelativeTransform(b.T.Membre.Root, _c); var p = racine * b.T.Os[0].Position; int n = b.T.N;
            var axe = Dir(proie - p, Vector3.Back); var loin = Dir(new Vector3(p.X, 0, 0) + Vector3.Up * 0.02f, Vector3.Up);
            // Sol : seulement s'il est à portée du bras.
            float? bas = p.Y < b.L + 0.05f && !Swimming && !Airborne ? Ground(xf * p, xf.Origin.Y).Y - xf.Origin.Y : null;
            float t0 = _time * 1.1f + b.Phase * 6.28f, tend = mange ? 0.55f * Mathf.Clamp(1.4f - (proie - p).Length() / b.L, 0, 1) : 0f;
            var avant = Quaternion.Identity; var miroir = racine.Basis.Inverse(); var plat = Vector3.Zero;
            for (int i = 0; i < n; i++)
            {
                float u = b.U[i];
                var repos = (racine.Basis * b.T.Pas[i]).Normalized(); var cote = Dir(repos.Cross(Vector3.Up), Vector3.Right); var dessus = cote.Cross(repos);
                var veut = repos + (cote * 0.20f * Mathf.Sin(t0 - 2.6f * u) + dessus * 0.16f * Mathf.Sin(t0 * 0.73f - 2.2f * u + 1f)) * (0.2f + u) + vent * (0.3f + u) + _curieux * 0.24f * u * _calme;
                if (b.T.Pend) veut = Tombe(b, racine, u, vent, i == 0 ? repos : Vector3.Zero);
                else if (_dresse.X > 0.01f)   // menace : dressées en éventail, bourgeons vers l'avant, elles vibrent
                    veut = veut.Lerp(Vector3.Up * (1.05f - 0.75f * u) + loin * (0.75f - 0.5f * u) + Vector3.Back * (1.35f * u * u) + cote * 0.10f * u * Mathf.Sin(_time * 27f + b.Phase * 6.28f), 0.85f * _dresse.X);
                if (elan > 0.01f) veut = veut.Lerp(Vector3.Forward * 0.8f + Vector3.Up * 0.7f + loin * 0.5f, 0.8f * elan);
                if (fouet > 0.01f) veut = veut.Lerp(axe * (0.6f + 0.6f * u) + loin * (0.7f - 0.9f * u) + Vector3.Up * (0.35f - 0.5f * u), 0.92f * fouet);
                if (tend > 0.01f) veut = veut.Lerp(axe + loin * (0.8f - 1.1f * u), tend);
                veut = Dir(veut, repos);
                Suit(b, i, tourne * veut, Mathf.Lerp(Mathf.Lerp(17f, 7.5f, u), Mathf.Lerp(42f, 24f, u), Mathf.Max(fouet, elan)), dt);
                var d = detourne * b.D[i]; var q = p + d * b.Long[i]; float r = b.T.Rayon[i + 1] * b.T.Membre.Scale;
                if (b.T.Pend && bas is { } sol) { d = AuSol(d, p.Y - sol - r, b.Long[i], ref plat, racine, b); q = p + d * b.Long[i]; }
                else if (bas is { } y && q.Y < y + r)
                {
                    float dy = Mathf.Clamp((y + r - p.Y) / b.Long[i], -1, 1);
                    d = Dir(new Vector3(d.X, 0, d.Z), Vector3.Back) * Mathf.Sqrt(1 - dy * dy) + Vector3.Up * dy; q = p + d * b.Long[i];
                }
                Plie(b, i, miroir, d, ref avant); p = q;
            }
        }
    }
}
