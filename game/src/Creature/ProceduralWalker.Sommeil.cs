using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Le sommeil d'une bête : les pattes plient jusqu'à ce que le ventre touche presque le sol, l'encolure s'allonge et pose le
/// museau à terre, la gueule bâille à peine, le flanc se soulève lentement. Au réveil, tout se redresse d'un trait.
/// </summary>
public partial class ProceduralWalker
{
    /// <summary>Demande : la bête dort (vrai) ou se tient debout.</summary>
    public bool Dort;
    Spring _sommeil; float _museau, _ronfle;
    /// <summary>Profondeur du sommeil, de 0 (debout) à 1 (couchée).</summary>
    public float Assoupie => _sommeil.X;

    /// <summary>De combien le tronc descend (m) ; appelé une fois par image, avant la pose du corps.</summary>
    float Affaissement(float dt)
    {
        bool dort = Dort && !Swimming && !Airborne && !Striking && _feet.Count > 0;
        if (!dort && _sommeil.X < 0.002f) { _sommeil = default; _museau = _ronfle = 0; return 0; }
        _sommeil.Step(dort ? 1f : 0f, dort ? 1.7f : 5f, dt); _ronfle += dt * 1.15f;
        return _sommeil.X * _legLen * (0.60f - 0.035f * Mathf.Sin(_ronfle));
    }

    /// <summary>L'encolure cherche le sol, la tête reste à plat : le menton se pose.</summary>
    void GesteSommeil(ref float neck, ref float head, ref float yaw, ref float jaw, float dt)
    {
        if (_sommeil.X <= 0) return; float k = Mathf.Clamp(_sommeil.X, 0, 1);
        if (Dort && k > 0.3f) { var bouche = Mouth; float haut = bouche.Y - Ground(bouche, _c.GlobalPosition.Y).Y - 0.08f * _legLen - 0.03f; _museau = Mathf.Clamp(_museau + Mathf.Clamp(haut * 1.4f, -0.6f, 0.6f) * dt, -0.2f, 1.2f); }
        neck = Mathf.Lerp(neck, _museau, k); head = Mathf.Lerp(head, -0.55f * _museau, k); yaw = Mathf.Lerp(yaw, 0.22f, k); jaw = Mathf.Max(jaw, k * 0.05f * (1f + Mathf.Sin(_ronfle)));
    }
}
