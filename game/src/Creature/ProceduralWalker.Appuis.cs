using Godot;

namespace Chimere.Creatures;

/// <summary>Garder les pieds au sol quand la bête ne marche pas : elle vient d'être posée ailleurs, ou le sol a changé sous elle.</summary>
public partial class ProceduralWalker
{
    bool _arrive; int _veille;

    /// <summary>La bête vient d'être posée ailleurs d'un coup : à la prochaine image, ses pieds et son tronc prennent ce sol-là, sans élan ni souvenir de l'ancien.</summary>
    public void Arrive() => _arrive = true;

    void Atterrit(Transform3D xf)
    {
        _arrive = _started = false; Velocity = Vector3.Zero; _lastOy = xf.Origin.Y; _bodyV = _crouch = _crouchHold = 0f; _crouchS = _climbV = _rise = default;
        foreach (var f in _feet) { f.HomeKnown = false; f.HomeVel = Vector3.Zero; f.T = 1f; f.Stepping = false; f.IdleTimer = 0f; f.Sol = float.NaN; f.Pos = Ground(xf * f.HomeLocal, xf.Origin.Y); }
        if (Swimming || Airborne || _feet.Count == 0) return;
        for (int i = 0; i < 24; i++) UpdateBody(xf, 1f / 30f, 0f);   // le tronc trouve sa hauteur et sa pente avant qu'on le voie
    }

    /// <summary>
    /// Au repos, chaque pied relit le sol à tour de rôle. Un écart infime se rattrape en glissant ; au-delà, vrai : le pied doit refaire un pas.
    /// Un décor qui finit de se charger, une souche qui disparaît, et la bête resterait sinon perchée sur du vide.
    /// </summary>
    bool Decolle(FootState f, Transform3D xf, float dt)
    {
        if (_feet[_veille % _feet.Count] == f) f.Sol = Ground(f.Pos, xf.Origin.Y).Y;
        if (_feet[^1] == f) _veille++;
        if (!float.IsFinite(f.Sol)) return false;
        float ecart = f.Sol - f.Pos.Y; if (Mathf.Abs(ecart) > 0.015f + 0.02f * f.Leg.Length) return true;
        f.Pos.Y = Mathf.MoveToward(f.Pos.Y, f.Sol, 0.15f * dt); return false;
    }
}
