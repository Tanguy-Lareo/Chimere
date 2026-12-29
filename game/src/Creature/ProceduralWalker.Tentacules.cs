using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Bras souples (tentacules). Chaque bras est une chaîne d'os dont on choisit la direction voulue, tronçon par tronçon ; un ressort
/// par tronçon, de plus en plus lent vers la pointe, la rejoint dans le monde : le mouvement part du corps et court jusqu'au bout.
/// Au sol, un bras se pose, tire, puis se relève et va se reposer plus loin. Dans l'eau, ils se rassemblent d'un coup et poussent,
/// puis se rouvrent. En attaque, ils s'ouvrent en couronne et se referment sur la proie. Rien ici ne suppose un poulpe.
/// </summary>
public partial class ProceduralWalker
{
    class Brin
    {
        public Tentacule T;
        public Vector3[] Repos;            // directions modelées, espace créature
        public Vector3[] D, V;             // direction de chaque tronçon et sa vitesse (monde)
        public float[] Long, U;            // longueur (m) et place de chaque tronçon, de 0 (corps) à 1 (pointe)
        public Quaternion[] Q;
        public Vector3 Vers;               // côté où va le bras, à plat (créature)
        public Vector3 Eventail; public float Serre;   // filaments nés d'un museau étroit : côté propre à chacun, et à quel point ils sont serrés (0 à 1)
        public Vector3 Place;              // appui de repos (créature)
        public float L, R, Phase, Sens;    // longueur, distance de l'appui, décalage propre, côté où la pointe s'enroule
        public Vector3 Appui, De, A;       // point d'appui, départ et arrivée d'un pas (monde)
        public float Pas = 1f, Duree = 0.3f, Attente; public bool Leve;
        public Vector3 Avant, Allure; public bool Connu;   // place précédente et vitesse de la place (monde)
        public float SolPied, SolLoin;     // sol sous le corps et sous la pointe (monde), relevés à tour de rôle
        public float[] Sols, Vus;          // sol sous chaque articulation (monde), suivi en douceur : marches, pierres
    }

    readonly List<Brin> _brins = new();
    Spring _aTerre, _prend;
    float _rampe, _jet, _tate = 2f, _couronne;
    int _tour;
    Node3D _manteau; Vector3 _manteauTaille;
    bool _becDessous;     // bouche sous le corps : c'est le corps qui se pose sur la nourriture, pas la tête qui plonge

    /// <summary>Ce que les bras ajoutent à la portée d'une attaque (m) : allongés pour une épaule haute, ils ne portent pas plus loin que chez le poulpe.</summary>
    float AllongeBras => _brins.Count == 0 ? 0f : 0.55f * _brins.Where(b => b.T.Membre.Front).Select(b => b.L / b.T.Allonge).DefaultIfEmpty(0f).Max();

    void PrepareTentacules()
    {
        _brins.Clear(); _aTerre = new Spring { X = 1 }; _prend = default; _rampe = _jet = 0;
        _manteau = _c.Neck == null && _c.Tentacules.Any(t => !t.Membre.Raide) && _c.Blueprint.Def(Slots.Tete)?.Animal == _c.Blueprint.Def(Slots.Avant)?.Animal ? _c.Head : null;
        if (_manteau != null) _manteauTaille = _manteau.Scale;
        var corps = _c.BodyPivot.Transform; int k = 0;
        foreach (var t in _c.Tentacules)
        {
            if (t.Membre.Raide) continue;
            var racine = PartValidator.RelativeTransform(t.Membre.Root, _c);
            var b = new Brin { T = t, Long = new float[t.N], U = new float[t.N], D = new Vector3[t.N], V = new Vector3[t.N], Q = new Quaternion[t.N], Repos = new Vector3[t.N], Sols = new float[t.N], Vus = new float[t.N] };
            System.Array.Fill(b.Sols, float.MinValue); System.Array.Fill(b.Vus, float.MinValue);
            var somme = Vector3.Zero;
            for (int i = 0; i < t.N; i++)
            {
                b.Long[i] = t.Pas[i].Length() * t.Membre.Scale; b.U[i] = b.L + b.Long[i] * 0.5f; b.L += b.Long[i];
                b.Repos[i] = (racine.Basis * (t.Membre.Aim * t.Pas[i])).Normalized();
                if (b.U[i] < 0.5f * t.Longueur) somme += b.Repos[i] * b.Long[i];
            }
            for (int i = 0; i < t.N; i++) b.U[i] /= b.L;
            somme.Y = 0; b.Vers = somme.LengthSquared() > 1e-6f ? somme.Normalized() : Vector3.Back;
            float g = t.Membre.Left ? 1f : -1f;
            // Sur un autre corps, les bras avant s'écartent davantage : le premier passe à côté du cou, le second part de côté.
            bool greffe = t.Membre.Front && _c.Blueprint.Def(Slots.Avant)?.Animal != _c.Blueprint.Def(Slots.Corps)?.Animal;
            if (greffe)
            {
                float az = 1.85f * Mathf.Atan2(Mathf.Abs(b.Vers.X), b.Vers.Z); b.Vers = new Vector3(g * Mathf.Sin(az), 0, Mathf.Cos(az));
            }
            b.Phase = Mathf.PosMod(k * 0.382f, 1f); b.Sens = g * (greffe || b.Vers.Z > 0.5f ? 1f : -1f);
            // Appui : assez loin pour tirer, assez près pour que le bras y arrive avec du reste.
            var pied = racine * t.Os[0].Position; float haut = Mathf.Max(0.05f, pied.Y), porte = 0.86f * b.L, tendu = Mathf.Lerp(0.60f, 0.46f, Mathf.SmoothStep(0.27f, 0.40f, haut / b.L));
            b.R = tendu * Mathf.Sqrt(Mathf.Max(0.04f * b.L * b.L, porte * porte - haut * haut)) * (0.92f + 0.16f * Mathf.PosMod(k * 0.618f, 1f));
            b.Place = new Vector3(pied.X, 0, pied.Z) + b.Vers * b.R;
            _brins.Add(b); k++;
        }
        _becDessous = _brins.Count > 0 && _c.Neck == null && _c.Head != null && _mouthLocal.Y < -0.1f && _mouthLocal.Z < 0.6f * -_mouthLocal.Y;
    }

    // ------------------------------------------------------------------ appuis

    float? Sous(Vector3 p, float pres)
    {
        if (GroundProbe != null) return GroundProbe(p);
        var w3d = _c.IsInsideTree() ? _c.GetWorld3D() : null; if (w3d == null || GroundMask == 0) return null;
        var de = new Vector3(p.X, pres + 1.2f, p.Z);
        using var q = PhysicsRayQueryParameters3D.Create(de, de + Vector3.Down * 3.4f, GroundMask); using var h = w3d.DirectSpaceState.IntersectRay(q);
        return h.Count > 0 ? h["position"].AsVector3().Y : null;
    }

    /// <summary>Reptation : chaque bras a son horloge. Il tient son point d'appui pendant que le corps passe, puis le lâche et va se poser devant.</summary>
    void Rampe(Transform3D xf, float dt)
    {
        float allure = 0, porte = 0, y = xf.Origin.Y;
        foreach (var b in _brins)
        {
            var h = xf * b.Place; if (!b.Connu && !b.Leve) b.Appui = Ground(h, y);   // naissance, retour à terre : le bras est déjà posé chez lui
            var v = b.Connu ? (h - b.Avant) / dt : Vector3.Zero; v.Y = 0; if (v.Length() > 30f) v = Vector3.Zero;
            b.Allure = b.Allure.Lerp(v, 1f - Mathf.Exp(-10f * dt)); b.Avant = h; b.Connu = true; allure += b.Allure.Length() / _brins.Count; porte += b.R / _brins.Count;
        }
        bool bouge = allure > 0.10f; const float Leve = 0.36f;
        float demi = porte * Mathf.Min(0.36f, 0.20f + 0.12f * allure), periode = Mathf.Clamp(2f * demi / (Mathf.Max(allure, 0.12f) * (1f - Leve)), 0.42f, 2.2f);
        if (bouge) _rampe = Mathf.PosMod(_rampe + dt / periode, 1f);
        _tate -= dt; int hasard = -1; if (!bouge && _tate <= 0) { _tate = _rng.RandfRange(1.4f, 4.5f); hasard = _rng.RandiRange(0, _brins.Count - 1); }
        int enLAir = _brins.Count(b => b.Leve), n = 0;
        foreach (var b in _brins)
        {
            var place = xf * b.Place;
            if (b.Leve)
            {
                b.Pas += dt / b.Duree; float reste = Mathf.Max(0, 1 - b.Pas) * b.Duree;
                if (bouge) b.A = Ground(place + b.Allure * reste + (b.Allure * (periode * (1 - Leve) * 0.5f)).LimitLength(0.42f * b.R), y);
                b.Appui = b.De.Lerp(b.A, Mathf.SmoothStep(0, 1, b.Pas));
                if (b.Pas >= 1) { b.Leve = false; b.Appui = b.A; }
            }
            else
            {
                float loin = new Vector2(b.Appui.X - place.X, b.Appui.Z - place.Z).Length();
                if (loin > 2f * b.L + 0.5f) { b.Appui = Ground(place, y); loin = 0; }
                b.Attente = loin > 0.30f * b.R ? b.Attente + dt : 0;
                bool tour = bouge ? Mathf.PosMod(_rampe - b.Phase, 1f) < 0.22f : b.Attente > 0.25f && enLAir < 2 || n == hasard;
                if (tour || loin > 0.8f * b.R)
                {
                    b.Leve = true; b.Pas = 0; b.De = b.Appui; b.Attente = 0; b.Duree = bouge ? Mathf.Clamp(Leve * periode, 0.2f, 0.7f) : 0.75f; enLAir++;
                    // À l'arrêt, une pointe se lève parfois et va tâter plus loin.
                    if (!bouge) b.A = Ground(xf * (b.Place + (n == hasard ? new Vector3(_rng.RandfRange(-0.22f, 0.22f), 0, _rng.RandfRange(-0.22f, 0.22f)) * b.R : Vector3.Zero)), y);
                }
            }
            // Un rayon par bras et par image, tantôt sous le corps, tantôt sous la pointe.
            if ((_tour + n) % 2 == 0) b.SolPied = Ground(xf * new Vector3(b.Place.X - b.Vers.X * b.R, 0, b.Place.Z - b.Vers.Z * b.R), y).Y;
            else { var d = b.Appui - xf.Origin; d.Y = 0; b.SolLoin = Ground(b.Appui + d.Normalized() * 0.3f * b.L, b.Appui.Y).Y; }
            n++;
        }
        _tour++;
    }

    /// <summary>
    /// Forme d'un bras posé : il tombe du corps en s'aplatissant jusqu'à son appui, puis traîne au sol, pointe enroulée. « appui », « pied »
    /// et « loin » : hauteurs du sol, espace créature.
    /// </summary>
    void Pose(Brin b, Vector3 p0, Vector3 appui, float pied, float loin, float leve, Vector3[] d)
    {
        var plat = new Vector3(appui.X - p0.X, 0, appui.Z - p0.Z); float X = Mathf.Max(plat.Length(), 0.12f * b.L); var e = plat.LengthSquared() > 1e-6f ? plat.Normalized() : b.Vers;
        var cote = new Vector3(e.Z, 0, -e.X); float s = b.T.Membre.Scale, bosse = 0.22f * b.L * leve, tempo = _time * 1.1f + b.Phase * 6.28f;
        float H = p0.Y - pied, fin = 0.35f * b.L, x = 0, y = p0.Y, vie = _dt > 0 ? 1f : 0f;
        float haute = Mathf.SmoothStep(0.27f, 0.40f, H / b.L);   // épaule haute : le bras part vers l'extérieur avant de tomber, au lieu de pendre
        float Haut(float q, float r)
        {
            float sol = q < X ? Mathf.Lerp(pied, appui.Y - bosse, q / X) : Mathf.Lerp(appui.Y - bosse, loin, Mathf.Min(1, (q - X) / fin)), t = Mathf.Max(0, 1 - q / X);
            return sol + r + (H - r) * Mathf.Lerp(t * t, t * t * (3 - 2 * t), 0.8f * haute) + bosse * Mathf.Sin(Mathf.Clamp(q / X, 0, 1.6f) * 1.75f);
        }
        for (int i = 0; i < b.Long.Length; i++)
        {
            float l = b.Long[i], r = b.T.Rayon[i + 1] * s * 0.85f, dx = l * 0.8f;
            for (int k = 0; k < 4; k++) { float m = (Haut(x + dx, r) - y) / Mathf.Max(1e-4f, dx); dx = l / Mathf.Sqrt(1 + m * m); }
            float dy = Mathf.Clamp(Haut(x + dx, r) - y, -l, l); dx = Mathf.Sqrt(Mathf.Max(0, l * l - dy * dy));
            // Le bras serpente un peu entre le corps et l'appui ; au-delà, la pointe s'enroule à plat.
            float u = b.U[i], w = Mathf.Max(0, (x + 0.5f * dx - X) / Mathf.Max(0.05f, b.L - X)), a = 0.30f * Mathf.Cos(Mathf.Pi * Mathf.Min(1.3f, x / X)) * Mathf.Sin(tempo * 0.6f + 1f) * (0.4f + 0.6f * vie);
            float bout = Mathf.SmoothStep(0.62f, 1f, u);
            a += b.Sens * (0.5f * w + 3.9f * bout * bout) + vie * (bout * 0.5f * Mathf.Sin(tempo * 1.4f - 4f * u) + 0.32f * Mathf.Min(1, 2.5f * w) * (1 - bout) * Mathf.Sin(tempo * 0.9f - 6f * u));
            d[i] = (e * Mathf.Cos(a) + cote * Mathf.Sin(a)) * dx + Vector3.Up * dy;
            x += w > 0 ? dx * 0.6f : dx; y += dy;
        }
    }

    // ------------------------------------------------------------------ mouvement

    static Vector3 Dir(Vector3 v, Vector3 sinon) => v.LengthSquared() > 1e-6f ? v.Normalized() : sinon;

    /// <summary>Courbe tous les bras. À appeler une fois le tronc et la tête placés.</summary>
    void UpdateTentacules(Transform3D xf, float dt, float speed)
    {
        if (_brins.Count == 0) return;
        bool sol = !Swimming && !Airborne;
        _aTerre.Step(sol ? 1f : 0f, sol ? 12f : 9f, dt);
        if (sol) Rampe(xf, dt);
        else foreach (var b in _brins) { b.Appui = xf * b.Place; b.Leve = false; b.Connu = false; System.Array.Fill(b.Sols, float.MinValue); }

        // Nage par à-coups : les bras se ferment d'un coup, filent serrés, puis se rouvrent.
        float ardeur = Swimming ? Mathf.Clamp(_ardeur * 1.25f + 0.5f * Mathf.Abs(Gouverne), 0, 1) : 0f, taille = Mathf.Sqrt(Mathf.Max(0.3f, _brins.Max(b => b.L)));
        _jet = Mathf.PosMod(_jet + dt / (Mathf.Lerp(2.7f, 1.25f, ardeur) * taille), 1f);
        float serre = Mathf.SmoothStep(0f, 0.15f, _jet) * (1 - Mathf.SmoothStep(0.45f, 0.86f, _jet)), ouvre = Mathf.SmoothStep(0.5f, 0.9f, _jet) * (1 - Mathf.SmoothStep(0.94f, 1f, _jet)) + (_jet < 0.05f ? 1 - _jet / 0.05f : 0);
        float serres = serre * Mathf.SmoothStep(0.06f, 0.45f, ardeur), ouverts = ouvre * Mathf.SmoothStep(0.06f, 0.45f, ardeur);
        if (ardeur > 0) _c.BodyPivot.Position += new Vector3(0, 0, 0.09f * taille * ardeur * (Mathf.Sin(_jet * Mathf.Tau - 0.9f)));
        // Le manteau se gonfle quand les bras s'ouvrent, et se vide au coup de siphon ; à l'arrêt, il respire.
        if (_manteau != null)
        {
            float gonfle = Mathf.Lerp(0.022f * Mathf.Sin(_breath), 0.05f * (ouverts - 1.3f * serres), Mathf.Min(1, 2 * ardeur));
            _manteau.Basis = new Basis(_manteau.Basis.Orthonormalized().GetRotationQuaternion()) * Basis.FromScale(_manteauTaille * new Vector3(1 + gonfle, 1 + gonfle, 1 - 0.4f * gonfle));
        }

        var inv = xf.AffineInverse(); var tourne = xf.Basis.Orthonormalized(); var detourne = tourne.Inverse();
        var file = Dir(detourne * Velocity, Vector3.Back); if (speed < 0.25f && Mathf.Abs(Velocity.Y) < 0.25f) file = Vector3.Back;
        float? fond = Swimming ? Sous(xf.Origin, xf.Origin.Y) : null;

        // Attaque : couronne ouverte pendant l'élan, refermée quand le coup porte.
        _couronne = Striking ? Mathf.SmoothStep(0f, 0.10f, _strikeT) * (1 - Mathf.SmoothStep(Impact + 0.16f, StrikeEnd, _strikeT)) : 0f;
        float ferme = Mathf.SmoothStep(Windup - 0.03f, Impact + 0.05f, _strikeT);
        bool saisit = _reachHold > 0 && !Striking && !Airborne; _prend.Step(saisit || _chew > 0 ? 1f : 0f, 7f, dt);
        var coeur = _c.BodyPivot.Transform * _hips;
        var proie = Striking ? (_strikeAt is { } w0 ? inv * w0 : coeur + new Vector3(0, -0.15f, 1f)) : saisit ? inv * _reachAt : coeur + new Vector3(0, Mathf.Lerp(-0.6f, 0.75f, _garde.X), Mathf.Lerp(0.45f, 1f, _garde.X));

        foreach (var b in _brins)
        {
            var leg = b.T.Membre; var racine = PartValidator.RelativeTransform(leg.Root, _c);
            var p0 = racine * b.T.Os[0].Position; int n = b.T.N; float sc = leg.Scale;
            bool pose = _c.Legs.Contains(leg);
            var sur = _but; if (sur.Length < n) sur = _but = new Vector3[n];
            float aSol = pose ? _aTerre.X : 0f;
            Vector3 appui = inv * b.Appui; float pied = (inv * new Vector3(b.Appui.X, b.SolPied, b.Appui.Z)).Y, loin = (inv * new Vector3(b.Appui.X, b.SolLoin, b.Appui.Z)).Y;
            if (aSol > 0.01f) Pose(b, p0, appui, sol ? pied : 0, sol ? loin : 0, b.Leve ? Mathf.Sin(Mathf.Clamp(b.Pas, 0, 1) * Mathf.Pi) : 0f, sur);

            // Couronne : l'éventail des bras bascule du dessous du corps vers la cible.
            var axe = Dir(proie - p0, Vector3.Back); var visee = Dir(proie - coeur, Vector3.Back); visee = Dir(visee + new Vector3(0, -0.12f, 0), Vector3.Back);
            var rayon = new Quaternion(Vector3.Down, visee) * b.Vers;
            float tient = leg.Front || !sol ? 1f : 0.12f, wAtt = Mathf.Max(_couronne, 0.85f * _garde.X * (leg.Front ? 1f : sol ? 0f : 0.6f)) * tient, wPrend = _prend.X * (leg.Front ? b.Vers.Z > 0.7f ? 0.95f : 0.55f : 0f) * (sol ? 1f : 0.9f);
            float tire = 0.5f + 0.5f * Mathf.Sin(_time * 5.2f + b.Phase * 6.28f);
            float t0 = _time * (1.35f + 0.5f * ardeur) + b.Phase * 6.28f; var cote = new Vector3(b.Vers.Z, 0, -b.Vers.X);

            var p = p0; var avant = Quaternion.Identity; var miroir = racine.Basis.Inverse(); var vise = new Basis(leg.Aim);
            for (int i = 0; i < n; i++)
            {
                float u = b.U[i];
                var veut = aSol > 0.01f ? Dir(sur[i], b.Vers) : b.Repos[i];
                if (aSol < 0.99f)
                {
                    // Pleine eau : la pose modelée ondule ; le jet la rassemble derrière, puis l'ouvre en ombrelle.
                    var eau = b.Repos[i] + (Vector3.Up * 0.30f * Mathf.Sin(t0 - 3.6f * u) + cote * 0.26f * Mathf.Sin(t0 * 0.77f - 3f * u + 1f)) * (0.25f + u);
                    if (Airborne) eau = Dir(b.Vers * (1.1f - 0.5f * u) + Vector3.Up * Mathf.Clamp(-Velocity.Y * 0.16f, -0.9f, 0.9f) * (0.3f + u), b.Vers);
                    else if (!pose) eau = Dir(b.Repos[i] + Vector3.Down * 0.5f * (1 - u), Vector3.Down);
                    var file1 = Dir(-file + b.Vers * (0.85f - 1.05f * u) + Vector3.Down * 0.16f, -file);
                    var ombre = Dir(b.Vers * (1.05f - 0.55f * u * u) + file * 0.30f * u + Vector3.Down * (0.15f + 0.55f * u), b.Vers);
                    eau = Dir(eau, b.Vers).Lerp(ombre, ouverts * 0.9f); eau += Vector3.Down * 1.6f * serres * (1 - serres); eau = Dir(eau.Lerp(file1, serres), file1);
                    veut = Dir(eau.Lerp(veut, aSol), veut);
                }
                if (wPrend > 0.01f)
                {
                    // Il va chercher la prise et la ramène sous le corps, vers le bec.
                    var va = Dir(axe + (_becDessous ? Vector3.Up * (0.55f - 1.1f * u) : Vector3.Up * (0.35f - 0.7f * u)), axe);
                    var ramene = Dir(axe * (1.1f - 2.3f * u) + Vector3.Down * (0.1f + 0.35f * u), axe);
                    veut = Dir(veut.Lerp(va.Lerp(ramene, 0.35f + 0.55f * tire), wPrend), veut);
                }
                if (wAtt > 0.01f)
                {
                    var large = Dir(rayon * 1.05f + visee * (0.55f - 1.25f * u * u), rayon); var clos = Dir(axe * 1.15f + rayon * (0.55f - 1.75f * u), axe);
                    veut = Dir(veut.Lerp(Dir(large.Lerp(clos, ferme), clos), wAtt), veut);
                }
                // Retard de proche en proche : ferme au corps, mou à la pointe.
                float vif = Mathf.Lerp(Mathf.Lerp(15f, 6.5f, u), Mathf.Lerp(30f, 11f, u), aSol); vif = Mathf.Lerp(vif, Mathf.Lerp(38f, 20f, u), Mathf.Max(wAtt, 0.4f * serres * (1 - aSol)));
                var but = tourne * veut;
                Suit(b, i, but, vif, dt);

                var d = detourne * b.D[i]; var q = p + d * b.Long[i];
                // Rien ne passe sous le sol.
                float? plancher = sol ? Mathf.Lerp(pied, appui.Y < Mathf.Min(pied, loin) || !b.Leve ? appui.Y : Mathf.Max(pied, loin), Mathf.Min(1, new Vector2(q.X - p0.X, q.Z - p0.Z).Length() / b.R)) : fond is { } y0 ? y0 - xf.Origin.Y : null;
                if (sol)
                {
                    if ((_tour + i) % n == 0) b.Vus[i] = Ground(xf * q, xf.Origin.Y).Y;
                    if (b.Vus[i] > float.MinValue) { b.Sols[i] = Mathf.Abs(b.Sols[i] - b.Vus[i]) > 1f ? b.Vus[i] : Mathf.MoveToward(b.Sols[i], b.Vus[i], 1.6f * dt); plancher = Mathf.Max(plancher ?? -9f, b.Sols[i] - xf.Origin.Y); }
                }
                if (plancher is { } bas && q.Y < bas + b.T.Rayon[i + 1] * sc * 0.8f)
                {
                    float dy = Mathf.Clamp((bas + b.T.Rayon[i + 1] * sc * 0.8f - p.Y) / b.Long[i], -1, 1); var h = Dir(new Vector3(d.X, 0, d.Z), b.Vers);
                    d = h * Mathf.Sqrt(1 - dy * dy) + Vector3.Up * dy; q = p + d * b.Long[i];
                }
                Plie(b, i, miroir, d, ref avant); p = q;
            }
        }
    }
    Vector3[] _but = new Vector3[12];

    /// <summary>Ressort amorti du tronçon i vers la direction « but » (monde).</summary>
    static void Suit(Brin b, int i, Vector3 but, float vif, float dt)
    {
        if (b.D[i] == Vector3.Zero || dt > 0.2f) { b.D[i] = but; b.V[i] = Vector3.Zero; }
        float f = 1 + 2 * dt * vif, oo = vif * vif, det = 1 / (f + dt * dt * oo);
        var x = (f * b.D[i] + dt * b.V[i] + dt * dt * oo * but) * det; b.V[i] = (b.V[i] + dt * oo * (but - b.D[i])) * det; b.D[i] = Dir(x, but);
    }

    /// <summary>Oriente le tronçon i vers « d » (espace créature) par le plus court chemin depuis le précédent : le bras se courbe sans se tordre.</summary>
    static void Plie(Brin b, int i, Basis miroir, Vector3 d, ref Quaternion avant)
    {
        var la = (miroir * d).Normalized(); var ici = avant * b.T.Pas[i].Normalized();
        var q = (Arc(ici, la) * avant).Normalized();
        b.T.Os[i].Basis = new Basis((avant.Inverse() * q).Normalized()); avant = q;
    }

    /// <summary>Pose figée : bras étalés au sol, ou tels que modelés pour une bête en pleine eau.</summary>
    void PoseTentacules()
    {
        foreach (var b in _brins)
        {
            var leg = b.T.Membre; var racine = PartValidator.RelativeTransform(leg.Root, _c); var d = new Vector3[b.T.N];
            if (Swimming || !_c.Legs.Contains(leg)) b.Repos.CopyTo(d, 0); else Pose(b, racine * b.T.Os[0].Position, b.Place, 0, 0, 0, d);
            var avant = Quaternion.Identity; var miroir = racine.Basis.Inverse();
            for (int i = 0; i < d.Length; i++) Plie(b, i, miroir, Dir(d[i], b.Vers), ref avant);
        }
        if (!Swimming || _brins.Count == 0 || !_c.Aquatique) return;
        // En pleine eau, la bête est montée d'autant que ses bras pendent.
        float bas = _brins.SelectMany(b => b.T.Os.Select(o => PartValidator.RelativeTransform(o, _c).Origin.Y)).Min();
        _c.BodyPivot.Position += new Vector3(0, -bas, 0);
    }
}
