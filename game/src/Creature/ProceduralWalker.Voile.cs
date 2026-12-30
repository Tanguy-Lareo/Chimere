using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// La voile en étoile du linceul. Sous elle, une bête sans pattes flotte au ras du sol : la toile se contracte comme une cloche, le corps monte
/// d'un coup puis redescend lentement, penché vers où il va. Sur le dos d'une bête qui marche, elle retombe en suaire le long des flancs, à la
/// forme de ce qui se trouve dessous, se soulève à la course et s'ouvre d'un coup à la menace. Rien ici ne suppose un linceul.
/// </summary>
public partial class ProceduralWalker
{
    float _tPouls, _pouls, _planeV; Spring _etale;

    /// <summary>Ouverture de la voile, de 0 (suaire) à 1 (étoile).</summary>
    public float Etale => _etale.X;
    /// <summary>Contraction de la cloche, de 0 à 1 : le corps monte juste après.</summary>
    public float Pouls => _pouls;

    /// <summary>Hauteur du tronc d'une bête suspendue : ses plus longs filaments traînent juste à terre ; sans eux, un ventre à mi-jambe d'homme.</summary>
    float Suspend()
    {
        var c = _c; float haut = 0f;
        foreach (var t in c.Antennes) if (t.Pend) haut = Mathf.Max(haut, 0.95f * t.Longueur - PartValidator.RelativeTransform(t.Membre.Root, c.BodyPivot).Origin.Y);
        if (haut > 0f) return Mathf.Min(haut, 3.2f);
        return 0.45f * Mathf.Clamp(c.Blueprint.ScaleOf(Slots.Corps), 0.6f, 2f);
    }

    IEnumerable<string> PrepareVoile()
    {
        _tPouls = _pouls = _planeV = 0; _etale = default; if (_c.Voile is not { } v) yield break;
        foreach (var n in v.Nerfs) n.Taille = 1f;
        if (_c.Suspendue) { _etale.X = 1f; foreach (var n in v.Nerfs) System.Array.Clear(n.Suaire); }
        else foreach (var pas in Suaire(v)) yield return pas;
        PoseVoile(); yield return "marche, voile";
    }

    /// <summary>
    /// Suaire : chaque nervure descend aussi bas qu'elle peut sans entrer dans la bête. Le relief est la silhouette vue de dessus du tronc, du cou,
    /// de la queue et des cuisses ; passé son bord, plus rien ne retient la toile.
    /// </summary>
    IEnumerable<string> Suaire(Voile v)
    {
        const int N = 72; float ech = v.Echelle, demi = v.Nerfs.Max(n => n.L.Sum()) + 0.25f * ech, pas = 2f * demi / N; var o = PartValidator.RelativeTransform(v.Piece, _c).Origin;
        var h = new float[N * N]; System.Array.Fill(h, float.MinValue); var crane = new bool[N * N];
        foreach (var (cle, piece) in _c.Parts)
        {
            string slot = cle.EndsWith("_R") ? cle[..^2] : cle; if (slot == Slots.Dos || Slots.IsDetail(slot) || slot is Slots.Yeux) continue;
            foreach (var m in SeamFuser.OwnMeshes(piece))
            {
                var t = PartValidator.RelativeTransform(m, _c); var f = Surface.Flesh(m.Mesh); yield return "marche, chair du suaire";
                for (int i = 0; i + 2 < f.Length; i += 3)
                {
                    Triangle(slot, t * f[i] - o, t * f[i + 1] - o, t * f[i + 2] - o);
                    if (i % 1500 == 1497) yield return "marche, suaire";
                }
                yield return "marche, suaire";
            }
        }
        void Triangle(string slot, Vector3 a, Vector3 b, Vector3 c)
        {
            float aire = (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
            int x0 = Case(Mathf.Min(a.X, Mathf.Min(b.X, c.X))), x1 = Case(Mathf.Max(a.X, Mathf.Max(b.X, c.X))), z0 = Case(Mathf.Min(a.Z, Mathf.Min(b.Z, c.Z))), z1 = Case(Mathf.Max(a.Z, Mathf.Max(b.Z, c.Z)));
            if (x1 < 0 || z1 < 0 || x0 >= N || z0 >= N) return;
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(N - 1, x1); x++) for (int z = Mathf.Max(0, z0); z <= Mathf.Min(N - 1, z1); z++)
            {
                float px = (x + 0.5f) * pas - demi, pz = (z + 0.5f) * pas - demi, y;
                if (Mathf.Abs(aire) < 1e-7f) y = Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y));
                else
                {
                    float u = ((px - a.X) * (c.Z - a.Z) - (pz - a.Z) * (c.X - a.X)) / aire, w = ((b.X - a.X) * (pz - a.Z) - (b.Z - a.Z) * (px - a.X)) / aire, e = 0.6f * pas * pas / Mathf.Abs(aire);
                    e = Mathf.Min(e, 0.5f); if (u < -e || w < -e || u + w > 1 + e) continue;
                    y = Mathf.Clamp(a.Y + (b.Y - a.Y) * u + (c.Y - a.Y) * w, Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)), Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y)));
                }
                ref float la = ref h[x * N + z]; if (slot != Slots.Oreilles) la = Mathf.Max(la, y); if (slot is Slots.Tete or Slots.Bouche or Slots.Oreilles) crane[x * N + z] = true;
            }
        }
        int Case(float x) => Mathf.FloorToInt((x + demi) / pas);
        float sol = -o.Y + 0.05f * ech, marge = 0.045f * ech;
        bool Libre(Vector3 p)
        {
            if (p.Y < sol) return false; int x = Case(p.X), z = Case(p.Z);
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (x + i >= 0 && z + j >= 0 && x + i < N && z + j < N && p.Y < h[(x + i) * N + z + j] + marge) return false;
            return true;
        }
        var tour = PartValidator.RelativeTransform(v.Piece, _c).Basis.Orthonormalized();
        foreach (var n in v.Nerfs)
        {
            var p = tour * n.Racine * ech; var u = Dir((tour * n.Vers) with { Y = 0 }, Vector3.Forward); float avant = 0f;
            // La tête bouge, la toile non : une nervure qui l'atteindrait, couchée ou levée par la course, s'arrête à la nuque.
            float long_ = 0.94f * n.L.Sum(), libre = long_;
            for (float s = 0.10f * ech; s < long_ + 0.06f * ech; s += 0.5f * pas)
            {
                var q = p + u * s; int x = Case(q.X), z = Case(q.Z); bool touche = false;
                for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) touche |= x + i >= 0 && z + j >= 0 && x + i < N && z + j < N && crane[(x + i) * N + z + j];
                if (touche) { libre = Mathf.Min(long_, s - 0.06f * ech); break; }
            }
            n.Taille = Mathf.Clamp(libre / long_, 0.40f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float mieux = Mathf.DegToRad(50f), L = n.L[i] * n.Taille;
                for (float e = -82f; e < 50f; e += 4f)
                {
                    float r = Mathf.DegToRad(e); var d = u * Mathf.Cos(r) + Vector3.Up * Mathf.Sin(r); bool ok = true;
                    for (int k = i == 0 ? 2 : 1; k <= 5 && ok; k++) ok = Libre(p + d * (L * k / 5f));
                    if (ok) { mieux = r; break; }
                }
                p += (u * Mathf.Cos(mieux) + Vector3.Up * Mathf.Sin(mieux)) * L;
                float bas = n.Pente[i] - mieux; n.Suaire[i] = bas - avant; avant = bas;
            }
            yield return "marche, nervures";
        }
    }

    static Basis Pli(Voile.Nerf n, int i, float a) => i > 0 || n.Taille > 0.999f ? new Basis(n.Axe, a) : new Basis(n.Axe, a) * Basis.FromScale(Vector3.One * n.Taille);

    void PoseVoile()
    {
        if (_c.Voile is not { } v) return;
        foreach (var n in v.Nerfs) for (int i = 0; i < 3; i++) { n.S[i] = default; n.S[i].X = n.Suaire[i]; n.Os[i].Basis = Pli(n, i, n.Suaire[i]); }
    }

    void UpdateVoile(float dt, float speed)
    {
        if (_c.Voile is not { } v) return;
        bool porte = _c.Suspendue; float allure = Mathf.Clamp(speed / Mathf.Max(1f, _c.RunSpeed), 0f, 1.2f), garde = _garde.X;
        // La cloche bat lentement à l'arrêt, plus court quand elle file ; devant une menace elle reste tendue et tremble.
        _tPouls += dt * Mathf.Lerp(0.36f, 0.95f, allure) * (1f - 0.75f * garde); if (Striking) _tPouls = 0.12f;
        float t = _tPouls - Mathf.Floor(_tPouls); _pouls = (t < 0.30f ? Mathf.SmoothStep(0f, 0.30f, t) : 1f - Mathf.SmoothStep(0.30f, 0.95f, t)) * (porte || Swimming || Airborne ? 1f : 0f) * (1f - garde);
        float etale = porte ? 1f : Mathf.Max(garde, Mathf.Max(Airborne ? 1f : Swimming ? 0.75f : 0f, 0.42f * Mathf.SmoothStep(0.35f, 1f, allure)));
        _etale.Step(etale, garde > 0.3f || Airborne ? 9f : 3.2f, dt);
        float force = porte ? Mathf.Lerp(0.55f, 1f, allure) : 0.7f, frappe = Striking ? Mathf.SmoothStep(Windup, Impact, _strikeT) * (1f - Mathf.SmoothStep(Impact + 0.08f, StrikeEnd, _strikeT)) : 0f;
        var vent = _c.GlobalTransform.Basis.Orthonormalized().Inverse() * Velocity; int k = 0;
        foreach (var n in v.Nerfs)
        {
            float ph = k++ * 1.9f;
            // L'air de la course la couche vers l'arrière : devant elle se rabat, derrière elle flotte.
            float face = Mathf.Clamp((n.Vers.X * vent.X + n.Vers.Z * vent.Z) * 0.045f, -0.45f, 0.45f);
            for (int i = 0; i < 3; i++)
            {
                float ti = Mathf.PosMod(_tPouls - 0.055f * i, 1f), c = (ti < 0.30f ? Mathf.SmoothStep(0f, 0.30f, ti) : 1f - Mathf.SmoothStep(0.30f, 0.95f, ti)) * (_pouls > 0f || porte ? 1f - garde : 0f);
                float but = Mathf.Lerp(n.Suaire[i], (i == 0 ? 0.02f : 0.10f) + c * force * (i == 0 ? 0.26f : i == 1 ? 0.50f : 0.46f), _etale.X);
                but += frappe * (i == 0 ? 0.30f : 0.62f) * (porte ? 1f : _etale.X);                                                 // au coup, elle se referme sur la proie
                but -= garde * (i == 0 ? 0.30f : 0.16f) - garde * 0.045f * i * Mathf.Sin(_time * 31f + ph);                          // à la menace, les crocs se relèvent
                but += _etale.X * (0.035f + 0.05f * i) * Mathf.Sin(_time * (1.3f + 0.21f * (k % 3)) + ph - 0.9f * i) * (1f - garde);  // la toile ne se tient jamais tout à fait
                but += face * (i == 0 ? 0.25f : 0.45f) * _etale.X + (1f - _etale.X) * allure * -(0.10f + 0.10f * i) * (1f + 0.5f * Mathf.Sin(_time * 9f + ph - i));
                float x = n.S[i].Step(but, garde > 0.3f || frappe > 0f ? 17f : 9.5f - 2f * i, dt);
                n.Os[i].Basis = Pli(n, i, Mathf.Clamp(x, -1.5f, 2.6f));
            }
        }
    }

    /// <summary>Le tronc sous la voile : il suit de haut les bosses du sol, monte à chaque contraction et penche vers où il va.</summary>
    void TroncSuspendu(Transform3D xf, float dt, float speed, ref float haut, ref float tangage, ref float roulis)
    {
        float oy = xf.Origin.Y, l = 0.35f + 0.18f * speed, sol = 0f; int n = 0;
        foreach (var p in new[] { Vector3.Zero, new Vector3(0, 0, l), new Vector3(0.35f, 0, 0.1f), new Vector3(-0.35f, 0, 0.1f), new Vector3(0, 0, -0.35f) }) { sol += Mathf.Clamp(Ground(xf * p, oy).Y - oy, -0.6f, 0.8f); n++; }
        float allure = Mathf.Clamp(speed / Mathf.Max(1f, _c.RunSpeed), 0f, 1.2f), t = Mathf.PosMod(_tPouls - 0.14f, 1f);
        _planeV = Mathf.Lerp(_planeV, t < 0.32f ? Mathf.SmoothStep(0f, 0.32f, t) : 1f - Mathf.SmoothStep(0.32f, 1f, t), 1f - Mathf.Exp(-9f * dt));
        haut += Mathf.Max(sol / n, 0f) + RestHeight * (0.10f * (_planeV - 0.35f) * (1f - _garde.X) + 0.10f * _garde.X);
        tangage += 0.42f * allure - 0.10f * _garde.X; roulis += 0.05f * Mathf.Sin(_time * 0.7f) * (1f - allure);
    }
}
