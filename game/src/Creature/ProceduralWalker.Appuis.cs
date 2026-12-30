using System.Linq;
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
        foreach (var f in _feet) { f.HomeKnown = false; f.HomeVel = Vector3.Zero; f.T = 1f; f.Stepping = false; f.IdleTimer = 0f; f.Sol = float.NaN; f.Pos = Ground(xf * f.HomeLocal, xf.Origin.Y); f.Lue = false; for (int i = 0; i < 24; i++) Incline(f, xf, 1f / 30f); f.Pos = Ground(xf * f.Place, xf.Origin.Y); }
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

    /// <summary>
    /// Part du dévers que prend le tronc. Haute sur pattes, la bête garde le corps droit et plie les pattes d'amont ; au ras du sol, elle se couche avec la pente.
    /// </summary>
    float Devers => _feet.Count <= 2 ? 0.45f : _affale || _libre || _greffe || _inegal || _six ? 0.8f : Mathf.Lerp(0.5f, 0.8f, Mathf.SmoothStep(1.2f, 1.7f, _elong));

    /// <summary>Sur deux pattes, le tronc va contre la pente : penché vers l'amont en montée, retenu en arrière en descente.</summary>
    float PenteBipede(Transform3D xf)
    {
        var z = xf.Basis.Z; float p = _feet.Average(f => f.Pente.X * z.X + f.Pente.Y * z.Z);
        return Mathf.Clamp(p, -0.5f, 0.5f) * (p > 0 ? 0.35f : 0.25f);
    }

    /// <summary>Pente dans le sens de la marche, lissée (positive : elle monte).</summary>
    Spring _cote;

    /// <summary>Pente dans le sens de la marche, telle que la bête la monte et que ses pieds la touchent : la plus douce des deux.</summary>
    float _montee;
    void LitLaMontee()
    {
        var v = new Vector3(Velocity.X, 0, Velocity.Z).Normalized(); float sous = _feet.Average(f => f.Pente.X * v.X + f.Pente.Y * v.Z);
        _montee = sous * _cote.X <= 0f ? 0f : Mathf.Sign(sous) * Mathf.Min(Mathf.Abs(sous), Mathf.Abs(_cote.X));
    }

    /// <summary>
    /// Hauteur du sol à l'aplomb de la place d'un pied. En côte, un pied levé vise loin devant, donc bien plus haut : lue telle quelle, sa hauteur
    /// soulèverait le tronc en pleine course, et les pattes d'appui ne toucheraient plus. On en retire la pente parcourue. Un escalier n'est pas
    /// une pente : ses marches sont plates sous les pieds, et le tronc doit au contraire monter avant de les prendre.
    /// </summary>
    float SousSaPlace(FootState f, Transform3D xf)
    {
        var p = f.Stepping ? f.To : f.Pos; return p.Y - _montee * (p - xf * f.Place).Dot(new Vector3(Velocity.X, 0, Velocity.Z).LimitLength(1f));
    }

    /// <summary>
    /// Le pied posé épouse la pente, de long et de travers. Incliné, il emmène la cheville vers l'aval : sa place remonte d'autant, pour que la hanche
    /// reste au-dessus d'elle. Sans cela, en côte, la patte de derrière manquerait de longueur et décollerait.
    /// </summary>
    void Incline(FootState f, Transform3D xf, float dt)
    {
        var l = f.Leg; bool leve = Swimming || Airborne || f.Stepping && f.T < 0.6f;
        if (!leve && !f.Lue) { f.Pente = Penche(f.Stepping ? f.To : f.Pos, Mathf.Clamp(f.Toe * l.Scale, 0.05f, 0.11f), xf.Origin.Y); f.Lue = true; }
        // Du monde à la créature : le corps peut tourner sur un pied planté.
        var x = xf.Basis.X; var z = xf.Basis.Z; float dx = leve ? 0f : f.Pente.X * x.X + f.Pente.Y * x.Z, dz = leve ? 0f : f.Pente.X * z.X + f.Pente.Y * z.Z;
        const float max = 0.8f; f.Tilt.Step(Mathf.Clamp(dz, -max, max), 30f, dt); f.Travers.Step(Mathf.Clamp(dx, -max, max), 30f, dt);
        if (Mathf.Abs(f.Tilt.X) + Mathf.Abs(f.Travers.X) < 1e-4f) { f.Assise = Basis.Identity; f.Place = f.HomeLocal; return; }
        // Normale du sol, ramenée dans le repère à plat de la patte (miroir du côté droit, puis lacet).
        var n = new Basis(Vector3.Up, -l.Lacet) * new Vector3(-f.Travers.X * l.Mirror, 1f, -f.Tilt.X).Normalized();
        f.Assise = new Basis(new Quaternion(Vector3.Up, n));
        var d = new Basis(Vector3.Up, l.Lacet) * (l.TipOffset - f.Assise * l.TipOffset) * l.Scale;   // déplacement de la cheville
        f.Place = f.HomeLocal - new Vector3(d.X * l.Mirror, 0, d.Z);
    }

    /// <summary>Pente du sol autour d'un appui (dY/dX, dY/dZ). Le nez d'une marche n'est pas une pente : si le milieu n'est pas à mi-hauteur des bords, le pied reste à plat.</summary>
    Vector2 Penche(Vector3 p, float r, float y)
    {
        float c = Ground(p, y).Y;
        float Sur(Vector3 v)
        {
            float a = Ground(p + v * r, y).Y, b = Ground(p - v * r, y).Y, d = a - b, plat = Mathf.Abs(c - 0.5f * (a + b)) / (Mathf.Abs(d) + 0.004f);
            return d / (2f * r) * (1f - Mathf.SmoothStep(0.12f, 0.32f, plat));
        }
        return new Vector2(Sur(Vector3.Right), Sur(Vector3.Back));
    }
}
