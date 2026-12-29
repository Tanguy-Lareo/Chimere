using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Le sommeil d'une bête : les pattes plient jusqu'à ce que le ventre touche presque le sol, l'encolure s'allonge et pose le
/// museau à terre, la gueule bâille à peine, le flanc se soulève lentement. Au réveil, tout se redresse d'un trait.
/// </summary>
public partial class ProceduralWalker
{
    /// <summary>Demande : la bête dort (vrai) ou se tient debout.</summary>
    public bool Dort;
    Spring _sommeil; float _museau, _ronfle, _paupiere;
    System.Collections.Generic.List<(Node3D N, Transform3D Pose, Vector3 Centre)> _yeuxClos;
    /// <summary>Profondeur du sommeil, de 0 (debout) à 1 (couchée).</summary>
    public float Assoupie => _sommeil.X;

    /// <summary>De combien le tronc descend (m) ; appelé une fois par image, avant la pose du corps.</summary>
    float Affaissement(float dt)
    {
        Paupieres(dt); bool dort = Dort && !Swimming && !Airborne && !Striking && _feet.Count > 0;
        if (!dort && _sommeil.X < 0.002f) { _sommeil = default; _museau = _ronfle = 0; return 0; }
        _sommeil.Step(dort ? 1f : 0f, dort ? 1.7f : 5f, dt); _ronfle += dt * 1.15f;
        return _sommeil.X * _legLen * (0.60f - 0.035f * Mathf.Sin(_ronfle));
    }

    /// <summary>Endormie, l'œil rentre dans l'orbite ; il se rouvre d'un coup au réveil, avant que le corps ne bouge. Réduction égale en tous sens : un os aplati d'un seul côté se déplacerait.</summary>
    void Paupieres(float dt)
    {
        float but = Dort && _sommeil.X > 0.35f ? 1f : 0f; if (but == _paupiere) return;
        _paupiere = Mathf.MoveToward(_paupiere, but, dt * (but > 0 ? 0.8f : 7f));
        if (_yeuxClos == null) { _yeuxClos = new(); foreach (var (cle, n) in _c.Parts) if (Slots.Base(cle.EndsWith("_R") ? cle[..^2] : cle) == Slots.Yeux)
            {
                Aabb? b = null; foreach (var m in SeamFuser.OwnMeshes(n)) { var a = PartValidator.RelativeTransform(m, n) * m.GetAabb(); b = b?.Merge(a) ?? a; }
                if (b is { } boite) _yeuxClos.Add((n, n.Transform, boite.GetCenter()));
            }
        }
        var clos = Basis.FromScale(Vector3.One * (1f - 0.95f * _paupiere));
        foreach (var (n, pose, c) in _yeuxClos) if (IsInstanceValid(n)) n.Transform = pose * new Transform3D(clos, c - clos * c);
        if (_paupiere == 0) _yeuxClos = null;
    }

    /// <summary>L'encolure cherche le sol, la tête reste à plat : le menton se pose.</summary>
    void GesteSommeil(ref float neck, ref float head, ref float yaw, ref float jaw, float dt)
    {
        if (_sommeil.X <= 0) return; float k = Mathf.Clamp(_sommeil.X, 0, 1);
        if (Dort && k > 0.3f) { var bouche = Mouth; float haut = bouche.Y - Ground(bouche, _c.GlobalPosition.Y).Y - 0.08f * _legLen - 0.03f; _museau = Mathf.Clamp(_museau + Mathf.Clamp(haut * 1.4f, -0.6f, 0.6f) * dt, -0.2f, 1.2f); }
        neck = Mathf.Lerp(neck, _museau, k); head = Mathf.Lerp(head, -0.55f * _museau, k); yaw = Mathf.Lerp(yaw, 0.22f, k); jaw = Mathf.Max(jaw, k * 0.05f * (1f + Mathf.Sin(_ronfle)));
    }
}
