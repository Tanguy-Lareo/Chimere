using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Carapace de tuiles posée sur un autre dos que le sien : chaque tuile est replantée sur la peau du nouveau corps, à la même
/// place le long de l'échine et autour du flanc, puis mise à sa mesure. Une taille au-dessus de 1 gonfle les tuiles sur place ;
/// au-dessous, la carapace se resserre sur le haut du dos. Calcul pur.
/// </summary>
public sealed class Carapace
{
    /// <summary>De l'espace créature vers celui du modèle (taille de la pièce comprise).</summary>
    public Transform3D VersModele;
    /// <summary>Racines de la queue et du cou de l'hôte (espace créature).</summary>
    public Vector3 Queue, Cou;
    public float Taille = 1f;
    /// <summary>Sur le dos d'origine, colonne droite : les tuiles restent à leur place, seule leur taille change.</summary>
    public bool Chez;

    /// <summary>Dos d'anneaux : le corps qui les portait (chair, racines de queue et de cou, dans l'espace du modèle). Nul pour des tuiles.</summary>
    public (Vector3[] chair, Vector3 queue, Vector3 cou)? Anneaux;

    const int Pas = 9;
    const float Arriere = 0.19f, Avant = 0.98f, Tombe = 1.3f, GrandeLong = 0.36f, GrandeHaut = 1.15f;   // le blindé est bas et large : ailleurs, le flanc est plus haut et la carapace y descend davantage

    /// <param name="tuiles">Triangles des tuiles, déplacés sur place (espace créature).</param>
    /// <param name="corps">Triangles de chair du corps qui les reçoit.</param>
    /// <param name="dessus">Ce qui déborde du corps et noierait les tuiles : pelage, relief, hanches et épaules.</param>
    public void Pose(Vector3[] tuiles, Vector3[] corps, Vector3[] dessus)
    {
        if (tuiles.Length == 0 || Chez && Mathf.IsEqualApprox(Taille, 1f)) return;
        if (Anneaux is { } natif) { Drape(tuiles, natif, corps, dessus); return; }
        var p = tuiles.Select(v => VersModele * v).ToArray(); var retour = VersModele.AffineInverse().ScaledLocal(Vector3.One / Taille);
        var brins = LivingSkin.Pieces(p);
        // Racine : le bord avant de la tuile, celui qui tient à la peau.
        var racines = brins.Select(b =>
        {
            var q = b.SelectMany(t => new[] { p[3 * t], p[3 * t + 1], p[3 * t + 2] }).ToList(); float z1 = q.Max(v => v.Z), z0 = q.Min(v => v.Z);
            var dev = q.Where(v => v.Z >= z1 - 0.2f * (z1 - z0)).ToList(); return dev.Aggregate(Vector3.Zero, (a, v) => a + v) / dev.Count;
        }).ToArray();
        float sol = racines.Min(r => r.Y), z0 = racines.Min(r => r.Z), z1 = racines.Max(r => r.Z);
        if (racines.All(r => Mathf.Abs(r.X) < 0.03f)) sol -= 1f;   // une seule rangée de lames : toutes sur l'échine, la plus basse aussi
        float Angle(Vector3 r) => Mathf.Atan2(r.Y - sol, Mathf.Abs(r.X));
        // Grossie, la tuile se hérisse plus qu'elle ne s'étale : sinon la bête disparaît sous elle.
        var gonfle = Taille <= 1f ? Vector3.One * Taille : new Vector3(Mathf.Pow(Taille, 0.55f), Mathf.Pow(Taille, 0.55f), Mathf.Pow(Taille, 1.5f));
        // Repère de la tuile sur son dos : vers la queue d'après ses voisines du même rang, vers l'échine autour du corps.
        Basis Natif(Vector3 r)
        {
            float a0 = Angle(r), cote = r.X < 0 ? -1f : 1f;
            var rang = racines.Where(q => q.X * cote > 0 && Mathf.Abs(Angle(q) - a0) < 0.22f).OrderBy(q => q.Z).ToList(); int ici = rang.IndexOf(r);
            var vers = ici < 0 ? Vector3.Zero : rang[Mathf.Max(0, ici - 1)] - rang[Mathf.Min(rang.Count - 1, ici + 1)]; if (vers.LengthSquared() < 1e-6f) vers = Vector3.Forward;
            return Repere(vers, new Vector3(-Mathf.Sin(a0) * cote, Mathf.Cos(a0), 0));
        }
        if (Chez)
        {
            for (int i = 0; i < brins.Count; i++)
            {
                var de = Natif(racines[i]);
                foreach (int t in brins[i]) for (int j = 0; j < 3; j++) { var q = p[3 * t + j] - racines[i]; tuiles[3 * t + j] = retour * (racines[i] + de * (new Vector3(q.Dot(de.X), q.Dot(de.Y), q.Dot(de.Z)) * gonfle + new Vector3(0, 0, 0.035f * Mathf.Max(0f, 1f - Taille)))); }     // réduite, elle reste au-dessus de la peau
            }
            return;
        }

        // Le nouveau corps : un axe de la queue au cou, recentré dans la chair, et la peau vue de cet axe.
        var axe = Cou - Queue; float longueur = axe.Length();
        if (corps.Length == 0 || longueur < 0.4f * (corps.Max(v => v.Z) - corps.Min(v => v.Z))) return;   // corps sans échine (poulpe) : la carapace reste comme elle est
        axe /= longueur; var dos = axe.Cross(Vector3.Right).Normalized();
        var centres = new Vector3?[Pas];
        for (int i = 0; i < Pas; i++)
        {
            var o = Queue + axe * longueur * i / (Pas - 1f); float haut = Loin(corps, o - dos * 5f, dos), bas = Loin(corps, o + dos * 5f, -dos);
            if (haut > 0 && bas > 0) centres[i] = o + dos * (haut - bas) * 0.5f;
        }
        if (centres.All(x => x == null)) return;
        Vector3 Centre(float s)
        {
            float k = Mathf.Clamp(s, 0f, 1f) * (Pas - 1); int a = Mathf.Min((int)k, Pas - 2);
            Vector3 Vrai(int i) => centres[Enumerable.Range(0, Pas).Where(j => centres[j] != null).MinBy(j => Mathf.Abs(j - i))].Value;
            var va = Vrai(a); var vb = Vrai(a + 1); float d = (va + (vb - va) * (k - a) - Queue).Dot(dos); return Queue + axe * longueur * s + dos * d;
        }
        // Chair du corps, plus ce qui la couvre, dans une juste mesure : une crinière ou une cuisse ne portent pas les tuiles à bout de bras.
        float Sortie(Vector3 o, Vector3 dir) { float d = Loin(corps, o, dir); return d > 0 ? Mathf.Clamp(Loin(dessus, o, dir), d, d + 0.07f) : 0; }
        Vector3? Peau(float s, float angle, float cote)
        {
            var o = Centre(s); var dir = Vector3.Right * cote * Mathf.Cos(angle) + dos * Mathf.Sin(angle); float d = Sortie(o, dir);
            return d > 0 ? o + dir * d : null;
        }

        float serre = Mathf.Min(1f, Taille), long_ = longueur * (Avant - Arriere) / Mathf.Max(0.05f, z1 - z0);
        for (int i = 0; i < brins.Count; i++)
        {
            var r = racines[i]; float a0 = Angle(r), cote = r.X < 0 ? -1f : 1f;
            float s = Mathf.Lerp(Arriere, Avant, 0.5f + ((r.Z - z0) / Mathf.Max(0.05f, z1 - z0) - 0.5f) * serre), angle = Mathf.Pi / 2 - (Mathf.Pi / 2 - a0) * Tombe * Mathf.Lerp(0.4f, 1f, serre);
            if (Peau(s, angle, cote) is not { } ou) continue;
            var de = Natif(r);
            // Le même, sur la nouvelle peau.
            Vector3 v0 = Peau(s + 0.08f, angle, cote) ?? ou, v1 = Peau(s - 0.08f, angle, cote) ?? ou, w0 = Peau(s, angle - 0.25f, cote) ?? ou, w1 = Peau(s, Mathf.Min(angle + 0.25f, Mathf.Pi / 2), cote) ?? ou;
            var tour = -Vector3.Right * cote * Mathf.Sin(angle) + dos * Mathf.Cos(angle);
            var a = Repere((v1 - v0).LengthSquared() > 1e-6f ? (v1 - v0).Normalized() - axe : -axe, (w1 - w0).LengthSquared() > 1e-6f ? (w1 - w0).Normalized() + tour * 0.5f : tour);
            float large = Mathf.Clamp((ou - Centre(s)).Length() / Mathf.Max(0.05f, new Vector2(r.X, r.Y - sol).Length()), 0.65f * long_, 1.5f * long_) * 1.35f;
            // Une grande plaque reste à la mesure de son hôte : ni plus longue qu'un gros tiers du dos, ni plus haute que le flanc n'est épais.
            float ex = 0.01f, ey0 = 0, ey1 = 0.01f; foreach (int t in brins[i]) for (int j = 0; j < 3; j++) { var q = p[3 * t + j] - r; ex = Mathf.Max(ex, q.Dot(de.X)); ey0 = Mathf.Min(ey0, q.Dot(de.Y)); ey1 = Mathf.Max(ey1, q.Dot(de.Y)); }
            float borneX = Mathf.Min(1f, GrandeLong * longueur / (ex * long_)), borneY = Mathf.Min(1f, GrandeHaut * (ou - Centre(s)).Length() / ((ey1 - ey0) * large));
            var mesure = new Vector3(long_ * borneX, large * borneY, Mathf.Min(long_, large) * Mathf.Lerp(1f, Mathf.Min(borneX, borneY), 0.4f)) * gonfle;   // rabotée, elle garde du relief
            Vector3 Va(Vector3 x) { var q = x - r; return ou + a * (new Vector3(q.Dot(de.X), q.Dot(de.Y), q.Dot(de.Z)) * mesure); }
            // Creux du dos derrière la racine : la tuile se cabre juste assez pour que sa pointe reste à l'air.
            float bout = 0.01f, leve = 0; foreach (int t in brins[i]) for (int j = 0; j < 3; j++) bout = Mathf.Max(bout, (Va(p[3 * t + j]) - ou).Dot(a.X));
            foreach (int t in brins[i]) for (int j = 0; j < 3; j++)
            {
                var v = Va(p[3 * t + j]); float loin = (v - ou).Dot(a.X) / bout; if (loin < 0.45f) continue;
                float s2 = (v - Queue).Dot(axe) / longueur; var o = Centre(s2); var d = v - o; if (d.LengthSquared() < 1e-6f) continue;
                leve = Mathf.Max(leve, (Sortie(o, d.Normalized()) + 0.01f - d.Length()) / loin);
            }
            leve = Mathf.Min(leve, 0.6f * bout);
            foreach (int t in brins[i]) for (int j = 0; j < 3; j++) { var v = Va(p[3 * t + j]); tuiles[3 * t + j] = v + a.Z * leve * Mathf.Max(0, (v - ou).Dot(a.X) / bout); }
        }
    }

    /// <summary>Un tronc vu de son axe, de la queue (0) au cou (1) : où passe le milieu de la chair, et à quelle distance est la peau dans chaque direction.</summary>
    sealed class Tronc
    {
        const int Tranches = 40;
        readonly Vector3[][] _chair, _dessus; readonly bool _nu; readonly Vector3 _q, _axe, _dos; readonly float _l; readonly float[] _haut = new float[Pas];
        public bool Bon { get; }
        public Tronc(Vector3[] chair, Vector3[] dessus, Vector3 queue, Vector3 cou)
        {
            _q = queue; _nu = dessus.Length == 0; var a = cou - queue; _l = a.Length(); if (chair.Length == 0 || _l < 0.05f || _l < 0.4f * (chair.Max(v => v.Z) - chair.Min(v => v.Z))) return;
            _axe = a / _l; _dos = _axe.Cross(Vector3.Right).Normalized(); var vu = new bool[Pas];
            for (int i = 0; i < Pas; i++)
            {
                var o = _q + a * (i / (Pas - 1f)); float h = Loin(chair, o - _dos * 5f, _dos), b = Loin(chair, o + _dos * 5f, -_dos); vu[i] = h > 0 && b > 0; _haut[i] = (h - b) * 0.5f;
            }
            _chair = Range(chair); _dessus = Range(dessus); Bon = vu.Any(v => v); if (Bon) for (int i = 0; i < Pas; i++) if (!vu[i]) _haut[i] = _haut[Enumerable.Range(0, Pas).Where(j => vu[j]).MinBy(j => Mathf.Abs(j - i))];
        }
        /// <summary>Triangles rangés par tranche de l'axe (−0,25 à 1,25) : une visée en travers n'en croise que quelques-uns.</summary>
        Vector3[][] Range(Vector3[] tri)
        {
            var l = Enumerable.Range(0, Tranches).Select(_ => new List<Vector3>()).ToArray();
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                float a = Rang(tri[t]), b = Rang(tri[t + 1]), c = Rang(tri[t + 2]); int i0 = Case(Mathf.Min(a, Mathf.Min(b, c)) - 1e-4f), i1 = Case(Mathf.Max(a, Mathf.Max(b, c)) + 1e-4f);
                for (int i = i0; i <= i1; i++) { l[i].Add(tri[t]); l[i].Add(tri[t + 1]); l[i].Add(tri[t + 2]); }
            }
            return l.Select(x => x.ToArray()).ToArray();
        }
        static int Case(float s) => (int)Mathf.Clamp((s + 0.25f) / 1.5f * Tranches, 0f, Tranches - 1f);
        public float Rang(Vector3 v) => (v - _q).Dot(_axe) / _l;
        public Vector3 Centre(float s) { float k = Mathf.Clamp(s, 0f, 1f) * (Pas - 1); int a = Mathf.Min((int)k, Pas - 2); return _q + _axe * (_l * s) + _dos * Mathf.Lerp(_haut[a], _haut[a + 1], k - a); }
        public Vector3 Dir(float angle) => Vector3.Right * Mathf.Sin(angle) + _dos * Mathf.Cos(angle);
        public float Angle(Vector3 d) => Mathf.Atan2(d.X, d.Dot(_dos));
        /// <summary>Rayon de la peau, adouci sur ses voisins ; ce qui la couvre (pelage, cuisse) compte un peu.</summary>
        public float Rayon(float s, float angle)
        {
            float t = 0, n = 0;
            foreach (var (ds, da, w) in new[] { (0f, 0f, 2f), (0.05f, 0f, 1f), (-0.05f, 0f, 1f), (0f, 0.18f, 1f), (0f, -0.18f, 1f) })
            {
                var o = Centre(s + ds); var dir = Dir(angle + da); int i = Case(s + ds); float d = Loin(_chair[i], o, dir); if (d <= 0) continue;
                t += w * (_nu ? d : Mathf.Clamp(Loin(_dessus[i], o, dir), d, d + 0.09f)); n += w;
            }
            return n > 0 ? t / n : 0;
        }
    }

    /// <summary>Des anneaux font le tour du corps : déplacés d'un bloc, ils se disloqueraient. Chaque point garde sa place le long de l'échine, son angle autour d'elle et sa hauteur au-dessus de la peau, sur le nouveau tronc.</summary>
    void Drape(Vector3[] tuiles, (Vector3[] chair, Vector3 queue, Vector3 cou) natif, Vector3[] corps, Vector3[] dessus)
    {
        var retour = VersModele.AffineInverse().ScaledLocal(Vector3.One / Taille);
        var de = new Tronc(natif.chair, System.Array.Empty<Vector3>(), natif.queue, natif.cou); var p = tuiles.Select(v => VersModele * v).ToArray();
        // Le même tronc, à la mesure du modèle : tout se calcule dans cet espace.
        var vers = Chez ? de : new Tronc(corps.Select(v => VersModele * v * Taille).ToArray(), dessus.Select(v => VersModele * v * Taille).ToArray(), VersModele * Queue * Taille, VersModele * Cou * Taille);
        if (!de.Bon || !vers.Bon) return;
        // Petits : les anneaux se resserrent sur le haut du dos ; grands : ils s'épaississent et se soulèvent.
        float petit = Mathf.Min(1f, Taille), le_long = Mathf.Lerp(0.55f, 1f, petit), autour = Mathf.Lerp(0.40f, 1f, petit) * (Chez ? 1f : 0.90f), relief = Taille <= 1f ? Mathf.Lerp(0.5f, 1f, petit) : 1f + 0.9f * (Taille - 1f);
        var vus = new Dictionary<Vector3I, Vector3>(); _sous = vers; _angles = new float[Pas * 2]; _s0 = 9; _s1 = -9;
        for (int i = 0; i < p.Length; i++)
        {
            var v = p[i]; var cle = new Vector3I(Mathf.RoundToInt(v.X * 20000), Mathf.RoundToInt(v.Y * 20000), Mathf.RoundToInt(v.Z * 20000));
            if (!vus.TryGetValue(cle, out var q))
            {
                float s = de.Rang(v); var d = v - de.Centre(s); float a = de.Angle(d), h = d.Length() - de.Rayon(s, a), s2 = 0.52f + (s - 0.52f) * le_long, a2 = a * autour, r = vers.Rayon(Mathf.Clamp(s2, 0.03f, 0.97f), a2);
                _s0 = Mathf.Min(_s0, s2); _s1 = Mathf.Max(_s1, s2); int c = Mathf.Clamp((int)(s2 * _angles.Length), 0, _angles.Length - 1); _angles[c] = Mathf.Max(_angles[c], Mathf.Abs(a2));
                q = r <= 0 ? v : vers.Centre(s2) + vers.Dir(a2) * (r + (h > 0 ? h * relief : h) + (Chez ? 0f : 0.008f));
                vus[cle] = q;
            }
            tuiles[i] = retour * q;
        }
    }

    Tronc _sous; float[] _angles; float _s0, _s1;

    /// <summary>Le pelage pris sous les anneaux s'y couche au lieu de les percer. Devant le premier, la crinière retombe librement.</summary>
    public void Couche(Vector3[] poil)
    {
        if (_sous == null) return; var retour = VersModele.AffineInverse().ScaledLocal(Vector3.One / Taille);
        for (int i = 0; i < poil.Length; i++)
        {
            var v = VersModele * poil[i] * Taille; float s = _sous.Rang(v); if (s < _s0 || s > _s1 - 0.015f) continue;
            var d = v - _sous.Centre(s); float a = _sous.Angle(d); if (Mathf.Abs(a) > _angles[Mathf.Clamp((int)(s * _angles.Length), 0, _angles.Length - 1)] - 0.06f) continue;
            float r = _sous.Rayon(Mathf.Clamp(s, 0.03f, 0.97f), a); if (r > 0 && d.Length() > r + 0.004f) poil[i] = retour * (_sous.Centre(s) + d.Normalized() * (r + 0.004f));
        }
    }

    /// <summary>Vers la queue, vers l'échine, vers le dehors (la main du repère change d'un flanc à l'autre, comme les tuiles).</summary>
    static Basis Repere(Vector3 queue, Vector3 echine)
    {
        var x = queue.Normalized(); var y = (echine - x * echine.Dot(x)).Normalized(); var z = x.Cross(y);
        return new Basis(x, y, z);
    }

    /// <summary>Distance de la dernière surface traversée, 0 si aucune.</summary>
    static float Loin(Vector3[] tri, Vector3 o, Vector3 dir)
    {
        float loin = 0;
        for (int t = 0; t + 2 < tri.Length; t += 3) loin = Mathf.Max(loin, Collerette.Touche(o, dir, tri[t], tri[t + 1], tri[t + 2]));
        return loin;
    }
}
