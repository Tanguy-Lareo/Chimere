using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>Nage : la caudale bat de côté (poisson) ou de haut en bas (cétacé) selon sa forme, les nageoires rament ou gouvernent.</summary>
public partial class ProceduralWalker
{
    /// <summary>Montée (+) ou descente (−) voulue sous l'eau, de −1 à 1 : les nageoires gouvernent.</summary>
    public float Gouverne;
    bool _plate;          // caudale à plat : battement vertical
    float _caudale;       // 1 : la queue pousse seule ; 0 : elle suit
    float _ardeur, _pli, _finTurn, _finPitch;

    void PrepareNage()
    {
        _plate = false; _caudale = 0;
        var bout = _c.TailSegments.LastOrDefault() as MeshInstance3D;
        if (bout?.Mesh == null) return;
        var b = bout.Mesh.GetAabb().Size;
        _plate = b.X > 1.5f * b.Y;
        // Une vraie caudale est une lame : bien plus large qu'épaisse.
        float large = Mathf.Max(b.X, b.Y), mince = Mathf.Min(b.X, b.Y);
        _caudale = _c.Fins.Count > 0 ? Mathf.Clamp((large / Mathf.Max(mince, 0.01f) - 1.6f) / 1.4f, 0, 1) : 0f;
    }

    /// <summary>Battement : une grande bête bat lentement.</summary>
    float Cadence(float speed) => (3.5f + speed * 1.6f) / Mathf.Lerp(1f, Mathf.Max(1f, 0.75f * Mathf.Sqrt(Mathf.Max(0.5f, _c.BodyLength))), _caudale);

    void SolveFins(float speed, float dt)
    {
        float k = 1f - Mathf.Exp(-4f * dt);
        _ardeur = Mathf.Lerp(_ardeur, Swimming ? Mathf.Clamp(speed / Mathf.Max(1.5f, _c.SwimSpeed), 0, 1.3f) : 0f, k);
        if (_c.Fins.Count == 0) return;
        _pli = Mathf.Lerp(_pli, Swimming || Airborne ? 0f : 1f, k);
        _finTurn = Mathf.Lerp(_finTurn, _turn.X, k); _finPitch = Mathf.Lerp(_finPitch, Gouverne, k);
        // Sans caudale (tortue), les battoirs avant font tout le travail ; sinon ils planent et gouvernent.
        float rame = (1f - _caudale) * (0.25f + 0.75f * _ardeur), plane = _caudale;
        foreach (var f in _c.Fins)
        {
            float s = f.Left ? 1f : -1f, ph = _swimPhase * 0.62f + (f.Front ? 0f : Mathf.Pi * (f.Left ? 0.5f : 1.5f));
            // Coup de battoir : l'abattée est plus vive que la remontée, le bout suit avec retard.
            float coup = Mathf.Sin(ph + 0.4f * Mathf.Sin(ph)), suit = Mathf.Sin(ph - 0.8f), fort = f.Front ? 1f : 0.35f;
            float leve = rame * fort * (0.10f + 0.55f * coup) + plane * (0.05f * Mathf.Sin(_time * 1.3f + (f.Front ? 0 : 1)) + 0.03f * Mathf.Sin(_swimPhase * 0.9f) + 0.16f * s * Mathf.Clamp(_finTurn * 0.4f, -1, 1));
            float vrille = rame * fort * 0.45f * Mathf.Cos(ph) - (f.Front ? 0.35f : -0.15f) * _finPitch;
            float balaie = rame * fort * 0.25f * Mathf.Cos(ph + 0.5f);
            // À terre : plaquées contre le flanc, et de petites poussées pour se traîner.
            float traine = _pli * Mathf.Clamp(speed, 0, 1) * 0.35f * Mathf.Sin(_time * 7f + (f.Left ? 0 : 0.5f));
            leve = Mathf.Lerp(leve, 0.18f, _pli); balaie += 0.35f * _pli + traine;
            f.Upper.Basis = new Basis(f.Aim) * new Basis(Vector3.Up, balaie) * new Basis(Vector3.Back, leve) * new Basis(Vector3.Right, vrille);
            f.Lower.Basis = new Basis(Vector3.Back, rame * fort * 0.35f * suit + plane * 0.04f * Mathf.Sin(_time * 1.3f - 0.7f));
        }
    }
}
