using Godot;

namespace Chimere.World;

/// <summary>Caméra troisième personne : orbite à la souris, molette = distance, évite terrain et rochers.</summary>
public partial class CameraSuivi : Camera3D
{
    public Joueur Cible;
    public Terrain Sol;
    /// <summary>Faux : caméra posée à la main (captures).</summary>
    public bool Suit = true;
    public float Lacet = 0.35f, Tangage = 0.14f, Distance = 5.5f;
    float _serre = 1f, _leve, _dist, _distMin = 2f, _distMax = 14f, _lacet, _tangage;
    /// <summary>La caméra est sous la surface.</summary>
    public bool SousEau { get; private set; }
    Vector3 _pivot;
    bool _init;

    public void Cadre(Joueur j, Terrain sol)
    {
        Cible = j; Sol = sol;
        Fov = 58; Near = 0.08f; Far = 1400f;
        float gabarit = Mathf.Max(Mathf.Max(j.Longueur, j.Largeur * 0.8f), j.Sommet * 1.15f);
        Distance = _dist = Mathf.Clamp(gabarit * 1.3f + 1.6f, 3.2f, 18f);
        _distMin = Mathf.Max(1.4f, gabarit * 0.8f); _distMax = Distance * 2.4f;
        _init = false;
    }

    public void Souris(Vector2 rel)
    {
        rel *= Core.Reglages.Sensibilite; if (Core.Reglages.InverseY) rel.Y = -rel.Y;
        Lacet -= rel.X * 0.0026f;
        Tangage = Mathf.Clamp(Tangage + rel.Y * 0.0022f, Cible?.Plonge == true ? -1.1f : -0.35f, 1.25f);
    }

    /// <summary>Secousse d'un coup donné ou reçu, de 0 à 1.</summary>
    public void Secoue(float force) => _secousse = Mathf.Max(_secousse, force);
    float _secousse, _tSec;

    public void Molette(float pas) => Distance = Mathf.Clamp(Distance * Mathf.Pow(1.12f, pas), _distMin, _distMax);

    /// <summary>Vecteurs avant et droite de la caméra dans le plan du sol.</summary>
    public (Vector3 avant, Vector3 droite) Plan()
    {
        var a = new Vector3(-Mathf.Sin(Lacet), 0, -Mathf.Cos(Lacet));
        return (a, new Vector3(-a.Z, 0, a.X));
    }

    /// <summary>La planète a roulé : le pivot suit.</summary>
    public void Rebase(Transform3D t) => _pivot = t * _pivot;

    Vector3 Sens(float tangage) => new(Mathf.Sin(_lacet) * Mathf.Cos(tangage), Mathf.Sin(tangage), Mathf.Cos(_lacet) * Mathf.Cos(tangage));

    /// <summary>De combien la caméra peut-elle reculer dans cette direction ?</summary>
    float Libre(Vector3 dir, float recul)
    {
        using var q = PhysicsRayQueryParameters3D.Create(_pivot, _pivot + dir * (recul + 0.35f), 1);
        using var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count > 0 ? Mathf.Max(0.9f, _pivot.DistanceTo(hit["position"].AsVector3()) - 0.35f) : recul;
    }

    public override void _Process(double delta)
    {
        using var _poste = Chrono.Poste("caméra");
        if (!Suit || Cible == null) return;
        float dt = (float)delta;
        var but = Cible.PositionAffichee + Vector3.Up * Mathf.Max(Cible.HauteurCorps * 1.18f, 0.55f);
        if (!_init) { _pivot = but; _lacet = Lacet; _tangage = Tangage; _init = true; }
        // Dans une galerie, elle se serre derrière la bête et descend sous la voûte.
        float serre = 1f;
        if (Sol.Boyau(Cible.PositionAffichee, out var b) && b.Profond > 0)
        {
            float etroit = Bruit.Lisse(16f, 5f, b.Haut) * Bruit.Lisse(1f, 9f, b.Profond), voute = Sol.Plafond(but.X, but.Z, Cible.PositionAffichee.Y + 0.3f); serre = Mathf.Lerp(1f, 0.62f, etroit);
            but.Y = Mathf.Min(but.Y, Mathf.Lerp(Cible.PositionAffichee.Y, voute, 0.62f));
        }
        _serre = Mathf.Lerp(_serre, serre, _init ? 1f - Mathf.Exp(-2.5f * dt) : 1f);
        float kx = 1f - Mathf.Exp(-11f * dt), ky = 1f - Mathf.Exp(-6f * dt), kr = 1f - Mathf.Exp(-24f * dt);
        _pivot = new Vector3(Mathf.Lerp(_pivot.X, but.X, kx), Mathf.Lerp(_pivot.Y, but.Y, ky), Mathf.Lerp(_pivot.Z, but.Z, kx));
        _lacet = Mathf.LerpAngle(_lacet, Lacet, kr); _tangage = Mathf.Lerp(_tangage, Tangage, kr);

        // Recul libre : rochers par lancer de rayon ; se rapproche vite, s'éloigne doucement.
        float recul = Mathf.Max(Distance * _serre, Mathf.Min(Distance, _distMin * 0.8f)), d = recul;
        d = Libre(Sens(_tangage), recul);
        // Dos au talus ou au rocher, elle finirait dans le pelage : elle prend de la hauteur, si le ciel est libre.
        float leve = 0f, assez = Mathf.Min(recul, _distMin * 0.95f);
        if (d < assez)
            for (float a = 0.2f; a < 1.05f; a += 0.2f)
            {
                float haut = Mathf.Min(_tangage + a, 1.25f), l = Libre(Sens(haut), recul);
                if (l >= assez) { leve = haut - _tangage; d = l; break; }
                if (haut >= 1.25f) break;
            }
        _leve = Mathf.Lerp(_leve, leve, 1f - Mathf.Exp(-(leve > _leve ? 8f : 2f) * dt)); var dir = Sens(_tangage + _leve);
        _dist = d < _dist ? Mathf.Lerp(_dist, d, 1f - Mathf.Exp(-18f * dt)) : Mathf.Lerp(_dist, d, 1f - Mathf.Exp(-3.5f * dt));
        var p = _pivot + dir * _dist;
        // Sous l'eau, elle suit ; elle ne reste jamais à cheval sur la surface.
        float eau = Sol.Eau(p.X, p.Z), fond = Sol.HeightAt(p.X, p.Z, _pivot.Y); bool noye = eau > fond;
        if (Cible.Plonge && Cible.Fond > 0.4f) SousEau = true; else if (!Cible.Plonge) SousEau = false;
        if (SousEau && noye) p.Y = Mathf.Clamp(p.Y, Mathf.Min(fond + 0.35f, eau - 0.5f), eau - 0.45f);
        else { SousEau &= noye; p.Y = Mathf.Max(p.Y, Mathf.Max(fond, eau) + 0.38f); }
        p.Y = Mathf.Min(p.Y, Mathf.Max(fond + 0.3f, Sol.Plafond(p.X, p.Z, _pivot.Y) - 0.25f));
        GlobalPosition = p;
        LookAt(_pivot + Vector3.Up * _dist * 0.07f, Vector3.Up);
        if (_secousse > 0.01f)
        {
            _tSec += dt; _secousse *= Mathf.Exp(-7f * dt); float a = _secousse * 0.035f;
            RotateObjectLocal(Vector3.Right, a * Mathf.Sin(_tSec * 61f)); RotateObjectLocal(Vector3.Up, a * Mathf.Sin(_tSec * 47f + 1f)); RotateObjectLocal(Vector3.Back, a * 0.6f * Mathf.Sin(_tSec * 53f + 2f));
        }
    }
}
