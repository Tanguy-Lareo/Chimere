using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Reptation d'une bête sans pattes à palmes griffues (« rive » : phoque). À terre, elle ne se débat pas : les deux palmes avant se plantent
/// ensemble et hissent le poitrail, puis une bosse court dans les reins jusqu'à la croupe et la jette en avant. Chaque coup de reins
/// couvre une part de la longueur du corps : une petite bête en donne beaucoup, une grande peu. Rien ici ne suppose un phoque.
/// </summary>
public partial class ProceduralWalker
{
    bool _rive;
    float _hisse, _reins, _reinsL = 1f;   // force du mouvement (0 à 1), phase du coup de reins, longueur couverte par un coup (m)

    void PrepareRive()
    {
        _hisse = 0; _rive = _c.Legs.Count == 0 && !_c.QueueSouple && _c.Fins.Any(f => f.Front) && _c.Stats.Has("rive"); if (!_rive) return;
        _appuis.Clear(); foreach (var f in _c.Fins.Where(f => f.Front)) { _appuis.Add(Appuie(f)); Pose(f, 0f, 0f); }
        _reinsL = 0.62f * Mathf.Max(0.3f, _c.Living.BackLength);
    }

    /// <summary>Tangage et flexion du dos pendant un coup de reins ; le tronc remonte de ce que le ventre enfoncerait.</summary>
    float Reptation(Transform3D xf, float dt, float speed)
    {
        if (!_rive) return 0f;
        bool terre = !Swimming && !Airborne;
        _hisse = Mathf.MoveToward(_hisse, terre ? Mathf.Clamp(speed / 0.45f, 0f, 1f) : 0f, dt * 4f);
        _reins = Mathf.PosMod(_reins + dt * Mathf.Tau * Mathf.Min(2.6f, speed / _reinsL), Mathf.Tau);
        if (!terre) return 0f;
        // Pente du sol sous le poitrail et sous la croupe.
        float d = 0.5f * _c.Living.BackLength, oy = xf.Origin.Y;
        float av = Mathf.Clamp(Ground(xf * new Vector3(0, 0, d), oy).Y - oy, -0.6f, 0.6f), ar = Mathf.Clamp(Ground(xf * new Vector3(0, 0, -d), oy).Y - oy, -0.6f, 0.6f);
        _penteRive.Step(-Mathf.Atan2(av - ar, 2f * d), 9f, dt); _hautRive.Step(0.5f * (av + ar), 12f, dt);
        _lifePitch += _penteRive.X - _hisse * (0.05f + 0.15f * Mathf.Sin(_reins));
        float flex = _hisse * (0.10f + 0.34f * Mathf.Sin(_reins - 1.9f)), bas = 0f; var lean = new Basis(Vector3.Right, PosturePitch + _lifePitch);
        foreach (var b in _belly) { var p = lean * b; float arc = 0.5f * flex * (p.Z * p.Z / d - 0.35f * d); bas = Mathf.Min(bas, RestHeight + p.Y - arc - _penteRive.X * -p.Z); }
        _lifeY += _hautRive.X - bas + 0.05f * d * _hisse * Mathf.Max(0f, Mathf.Sin(_reins - 0.6f));
        return flex;
    }
    Spring _penteRive, _hautRive;

    /// <summary>La croupe suit la bosse avec du retard, puis fouette vers le bas pour pousser.</summary>
    float QueueRive(int i) => _rive ? _hisse * (0.07f + 0.20f * Mathf.Sin(_reins - 2.7f - 0.7f * i)) : 0f;
}
