using Godot;

namespace Chimere.Creatures;

/// <summary>Vessie portée sur le dos : elle respire, s'enfle et tremble à la menace, se vide d'un coup quand la bête frappe.</summary>
public partial class ProceduralWalker
{
    Spring _vessie; float _tVessie, _vide;

    /// <summary>Gonflement en cours : 0 au repos, positif quand elle s'enfle, négatif quand elle se vide.</summary>
    public float Gonflement => _vessie.X;

    void UpdateVessie(float dt, float speed)
    {
        if (!_c.Living.Vessie) return;
        // Souffle lent à l'arrêt, court après l'effort ou devant une menace.
        float effort = Mathf.SmoothStep(0.5f, 4f, speed); _tVessie += dt * Mathf.Lerp(1.5f, 4.2f, Mathf.Max(effort, _garde.X * 0.5f));
        float s = Mathf.Sin(_tVessie), souffle = 0.045f * (s + 0.35f * Mathf.Sin(2f * _tVessie + 0.8f)) + 0.05f * Mathf.Max(0f, Mathf.Sin(_tVessie * 0.23f) - 0.75f) * 4f * (1f - effort);
        _vide = Striking ? 1f : Mathf.Max(0f, _vide - dt * 1.4f);
        float but = Mathf.Lerp(souffle, 0.34f + 0.018f * Mathf.Sin(_time * 24f) + 0.03f * s, _garde.X) * (1f - _vide) - 0.17f * _vide;
        _vessie.Step(but, _vide > 0.5f ? 16f : 7f, dt); _c.Living.Souffle = _vessie.X;
    }
}
