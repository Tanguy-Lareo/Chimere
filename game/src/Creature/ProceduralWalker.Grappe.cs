using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Grappes de pattes raides (homard, et demain crabe ou araignée). Un membre porte plusieurs pattes ; chacune est une chaîne de nœuds, comme
/// un bras souple, mais ne plie qu'au genou : deux tronçons rigides, le genou en haut et vers le dehors. Une seule horloge les mène, chacune
/// avec son décalage : une vague court d'arrière en avant, un côté à contretemps de l'autre. Le corps repose, comme pour les bras souples, sur
/// deux jambes imaginaires (« Charpente »).
/// </summary>
public partial class ProceduralWalker
{
    class Patin
    {
        public Tentacule T;
        public Vector3 Place;              // appui de repos (créature)
        public float A, B, Phase, Cote, Recul;    // longueurs hanche-genou et genou-pointe (m), décalage dans la vague, côté
        public Basis Cadre;                // repère du plan de la patte, telle que modelée (racine)
        public Vector3 DirA, DirB;         // les deux tronçons dans ce repère
        public Vector3 Appui, De, Vers, Avant, Allure; public bool Connu, Leve;
        public float Pas, Duree = 0.2f, Attente, Haut;
        public Vector3 Nage; public bool Mouille;   // pointe en pleine eau (créature), suivie avec du retard
    }

    const int Genou = 2;                   // articulation qui plie, dans la chaîne
    readonly List<Patin> _patins = new();
    float _vague, _tape8 = 2f, _sonPatte; Spring _ferme8; int _sonde8;

    /// <summary>Elle ne tient que sur une grappe de pattes : le tronc n'a pas le roulis d'un bipède, il glisse.</summary>
    bool Grappe => _patins.Count > 0 && _c.Legs.All(l => l.Raide);
    /// <summary>Carapace d'une pièce, tête comprise : la tête de l'animal d'origine ne se tourne presque pas sur ce corps.</summary>
    bool _soudee;

    void PreparePatins()
    {
        _patins.Clear(); _ferme8 = new Spring { X = 1 }; _vague = 0;
        foreach (var leg in _c.Legs.Concat(_c.Arms).Where(l => l.Raide))
        {
            var racine = PartValidator.RelativeTransform(leg.Root, _c); int k = 0;
            foreach (var t in leg.Bras)
            {
                Vector3 a = Somme(t, 0, Genou), b = Somme(t, Genou, t.N), d = (a + b).Normalized(), s = (a - d * a.Dot(d)).Normalized();
                var p = new Patin { T = t, A = a.Length() * leg.Scale, B = b.Length() * leg.Scale, Cote = leg.Left ? 1f : -1f, Cadre = new Basis(d, s, d.Cross(s)) };
                p.DirA = p.Cadre.Inverse() * a; p.DirB = p.Cadre.Inverse() * b;
                p.Phase = Mathf.PosMod(0.5f * ((k + (leg.Left ? 0 : 1)) % 2) + 0.09f * k + 0.37f * leg.Rang, 1f);
                // Place de repos : là où la patte modelée touche ; moins loin si l'épaule est haute, pour garder de quoi enjamber.
                var pied = racine * t.Os[0].Position; var bout = racine * (t.Os[0].Position + leg.Aim * (a + b)); var plat = new Vector3(bout.X - pied.X, 0, bout.Z - pied.Z);
                float porte = 0.92f * (p.A + p.B), haut = Mathf.Max(0.02f, pied.Y), loin = Mathf.Sqrt(Mathf.Max(0.05f * porte * porte, porte * porte - haut * haut));
                p.Place = new Vector3(pied.X, 0, pied.Z) + plat.LimitLength(loin);
                p.Recul = 0.55f * (pied.Z - p.Place.Z) / (p.A + p.B);
                _patins.Add(p); k++;
            }
        }
        string tete = _c.Blueprint.Def(Slots.Tete)?.Animal;
        _soudee = _patins.Count > 0 && _c.Neck == null && _c.Head != null && tete == _c.Blueprint.Def(Slots.Corps)?.Animal && tete == _c.Blueprint.Def(Slots.Membres[_patins[0].T.Membre.Rang])?.Animal;
    }

    static Vector3 Somme(Tentacule t, int de, int a) { var s = Vector3.Zero; for (int i = de; i < a; i++) s += t.Pas[i]; return s; }

    /// <summary>Pente du sol sous les pattes, le long du corps : la bête qui n'a qu'elles la suit.</summary>
    float PentePatins(Transform3D xf)
    {
        if (!Grappe) return 0f;
        float n = 0, zm = 0, ym = 0, num = 0, den = 0; var inv = xf.AffineInverse();
        foreach (var p in _patins) { var a = inv * (p.Leve ? p.Vers : p.Appui); zm += p.Place.Z; ym += a.Y; n++; }
        zm /= n; ym /= n;
        foreach (var p in _patins) { var a = inv * (p.Leve ? p.Vers : p.Appui); num += (p.Place.Z - zm) * (a.Y - ym); den += (p.Place.Z - zm) * (p.Place.Z - zm); }
        // Elle se cabre un peu pour menacer.
        return (den > 1e-4f ? -Mathf.Clamp(Mathf.Atan(num / den), -0.6f, 0.6f) : 0f) - 0.20f * _posture;
    }

    /// <summary>Place de la patte à l'allure du moment : en courant, celles de derrière se rapprochent pour ne pas traîner.</summary>
    Vector3 Chez(Patin p) => p.Place + new Vector3(0, 0, _presse8 * (0.05f + Mathf.Max(0f, p.Recul)) * (p.A + p.B));
    float _presse8;

    void Marche8(Transform3D xf, float dt)
    {
        float allure = 0, portee = 0, y = xf.Origin.Y; int n = _patins.Count;
        foreach (var p in _patins)
        {
            var h = xf * Chez(p); if (!p.Connu) { p.Appui = Ground(h, y); p.Leve = false; }
            var v = p.Connu ? (h - p.Avant) / dt : Vector3.Zero; v.Y = 0; if (v.Length() > 30f) { v = Vector3.Zero; p.Appui = Ground(h, y); p.Leve = false; }
            p.Allure = p.Allure.Lerp(v, 1f - Mathf.Exp(-12f * dt)); p.Avant = h; p.Connu = true; allure += p.Allure.Length() / n; portee += (p.A + p.B) / n;
        }
        bool bouge = allure > 0.06f; _presse8 = Mathf.MoveToward(_presse8, Mathf.SmoothStep(0.5f, 1.8f, allure), 3f * dt); const float Air = 0.38f;
        float demi = portee * Mathf.Min(0.38f, 0.12f + 0.12f * allure / Mathf.Sqrt(Mathf.Max(0.1f, portee))), periode = Mathf.Clamp(2f * demi / (Mathf.Max(allure, 0.08f) * (1f - Air)), 0.19f, 1.5f);
        if (bouge) _vague = Mathf.PosMod(_vague + dt / periode, 1f);
        _sonPatte -= dt;
        _tape8 -= dt; int hasard = -1; if (!bouge && _tape8 <= 0) { _tape8 = _rng.RandfRange(0.7f, 3.2f); hasard = _rng.RandiRange(0, n - 1); }
        int enLAir = _patins.Count(p => p.Leve), i = 0; var inv = xf.AffineInverse();
        foreach (var p in _patins)
        {
            var place = xf * Chez(p);
            if (p.Leve)
            {
                p.Pas += dt / p.Duree; float reste = Mathf.Max(0, 1 - p.Pas) * p.Duree;
                if (bouge) p.Vers = Ground(place + p.Allure * reste + (p.Allure * (periode * (1 - Air) * 0.5f)).LimitLength(1.1f * demi), y);
                float t = Mathf.Clamp(p.Pas, 0, 1), e = t * t * (3 - 2 * t); p.Appui = p.De.Lerp(p.Vers, e);
                p.Haut = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.Pi) * (0.13f * (p.A + p.B) + 0.5f * Mathf.Abs(p.Vers.Y - p.De.Y));
                if (p.Pas >= 1)
                {
                    p.Leve = false; p.Haut = 0; p.Appui = p.Vers;
                    if (_sonPatte <= 0 && (bouge || i % 2 == 0)) { _sonPatte = 0.085f; PiedPose?.Invoke(p.Appui, p.T.Membre.Front, 0.35f * allure); }
                }
            }
            else
            {
                float loin = new Vector2(p.Appui.X - place.X, p.Appui.Z - place.Z).Length();
                p.Attente = loin > 0.10f * (p.A + p.B) ? p.Attente + dt : 0;
                float quand = Mathf.PosMod(_vague - p.Phase, 1f);
                bool tour = bouge ? quand < 0.6f * Air : p.Attente > 0.15f && enLAir < 3 || i == hasard;
                // Au départ de la course, l'appui de l'arrêt file derrière elle : la patte se lève avant d'être tendue.
                float traine = (p.Place.Z - (inv * p.Appui).Z) / (p.A + p.B) + Mathf.Max(0f, p.Recul);
                if (tour || loin > 0.45f * (p.A + p.B) || bouge && traine > 0.40f)
                {
                    p.Leve = true; p.Pas = 0; p.De = p.Appui; p.Attente = 0; p.Duree = bouge ? Mathf.Clamp((Air - (quand < Air ? quand : 0)) * periode, 0.06f, 0.5f) : 0.26f; enLAir++;
                    if (!bouge) p.Vers = Ground(xf * (p.Place + (i == hasard ? new Vector3(_rng.RandfRange(-0.10f, 0.10f), 0, _rng.RandfRange(-0.14f, 0.14f)) * (p.A + p.B) : Vector3.Zero)), y);
                }
            }
            i++;
        }
    }

    /// <summary>Pose toutes les pattes des grappes. À appeler une fois le tronc placé.</summary>
    void UpdatePatins(Transform3D xf, float dt)
    {
        if (_patins.Count == 0) return;
        bool sol = !Swimming && !Airborne; _ferme8.Step(sol ? 1f : 0f, sol ? 16f : 8f, dt);
        if (sol) Marche8(xf, dt); else foreach (var p in _patins) { p.Connu = false; p.Leve = false; p.Haut = 0; }
        var inv = xf.AffineInverse(); int k = 0;
        foreach (var p in _patins)
        {
            var leg = p.T.Membre; var racine = PartValidator.RelativeTransform(leg.Root, _c); var p0 = racine * p.T.Os[0].Position; float L = p.A + p.B; k++;
            var dehors = new Vector3(p.Cote, 0, 0);
            // Portée par l'eau ou l'air : repliées sous elle, un peu en arrière, elles battent l'une après l'autre.
            float bat = Mathf.Sin(_time * (Swimming ? 5.5f + 4f * _ardeur : 13f) - 0.9f * k), file = Swimming ? _ardeur : 0.3f;
            var pend = Dir(dehors * (0.62f - 0.25f * file) + Vector3.Down * 0.62f + Vector3.Back * (Dir(p.Place - p0, Vector3.Back).Z * 0.6f - 0.75f * file + 0.16f * bat), Vector3.Down) * (0.74f + 0.07f * bat) * L;
            var flotte = p0 + _c.BodyPivot.Basis * pend;
            p.Nage = p.Mouille ? p.Nage.Lerp(flotte, 1f - Mathf.Exp(-10f * dt)) : flotte; p.Mouille = true;
            var bout = inv * p.Appui + new Vector3(0, p.Haut, 0);
            if (!_c.Legs.Contains(leg)) bout = p.Nage; else if (_ferme8.X < 0.995f) bout = p.Nage.Lerp(sol ? bout : p.Nage, sol ? Mathf.Clamp(_ferme8.X, 0, 1) : 0f);
            Vise(p, racine, p0, bout);
        }
    }

    /// <summary>Genou en haut et vers le dehors, pointe au but : la loi des cosinus donne le pli, le plan de la patte pivote avec elle.</summary>
    void Vise(Patin p, Transform3D racine, Vector3 p0, Vector3 bout)
    {
        var d = bout - p0; float l = Mathf.Clamp(d.Length(), 1.08f * Mathf.Abs(p.A - p.B) + 0.02f * (p.A + p.B), 0.992f * (p.A + p.B)); var vers = Dir(d, Vector3.Down);
        var pole = Vector3.Up + new Vector3(0.55f * p.Cote, 0, 0); var cote = Dir(pole - vers * pole.Dot(vers), new Vector3(p.Cote, 0, 0));
        float a = (p.A * p.A - p.B * p.B + l * l) / (2 * l), h = Mathf.Sqrt(Mathf.Max(0, p.A * p.A - a * a));
        Vector3 cuisse = vers * a + cote * h, tibia = vers * l - cuisse;
        // Retour dans la racine (miroir compris) : le repère du plan y est refait, puis chaque tronçon y tourne.
        var m = racine.Basis.Inverse(); Vector3 x = (m * vers).Normalized(), y = m * cote; y = (y - x * y.Dot(x)).Normalized(); var plan = new Basis(x, y, x.Cross(y));
        Vector3 ca = (plan.Inverse() * (m * cuisse)).Normalized(), tb = (plan.Inverse() * (m * tibia)).Normalized();
        static float Ang(Vector3 v) => Mathf.Atan2(v.Y, v.X);
        var retour = p.Cadre.Inverse();
        var qa = plan * new Basis(Vector3.Back, Ang(ca) - Ang(p.DirA)) * retour; var qb = plan * new Basis(Vector3.Back, Ang(tb) - Ang(p.DirB)) * retour;
        p.T.Os[0].Basis = qa.Orthonormalized(); p.T.Os[Genou].Basis = (qa.Inverse() * qb).Orthonormalized();
    }

    /// <summary>Pose figée : pattes à leur place au sol, ou repliées en pleine eau.</summary>
    void PosePatins()
    {
        foreach (var p in _patins)
        {
            var racine = PartValidator.RelativeTransform(p.T.Membre.Root, _c); var p0 = racine * p.T.Os[0].Position;
            Vise(p, racine, p0, p.Place + (Swimming || !_c.Legs.Contains(p.T.Membre) ? new Vector3(-0.12f * p.Cote, 0.25f, -0.35f) * (p.A + p.B) : Vector3.Zero));
        }
    }
}
