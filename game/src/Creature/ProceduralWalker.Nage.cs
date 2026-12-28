using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Nage : la caudale bat de côté (poisson) ou de haut en bas (cétacé) selon sa forme, les nageoires rament ou gouvernent.</summary>
public partial class ProceduralWalker
{
    /// <summary>Montée (+) ou descente (−) voulue sous l'eau, de −1 à 1 : les nageoires gouvernent.</summary>
    public float Gouverne;
    bool _plate;          // caudale à plat : battement vertical
    float _caudale;       // 1 : la queue pousse seule ; 0 : elle suit
    Quaternion _queueSol = Quaternion.Identity;   // queue relevée au-dessus du sol
    float _voilure;       // longueur des nageoires avant (m)
    float _ardeur, _pli, _finTurn, _finPitch;

    void PrepareNage()
    {
        _plate = false; _caudale = 0; _voilure = 0; if (_affale) _pli = 1f;
        foreach (var f in _c.Fins) if (f.Front) _voilure = Mathf.Max(_voilure, f.Length);
        if (_c.QueueSouple) { _caudale = _c.Fins.Count > 0 ? 1 : 0; return; }
        if (_c.Fins.Count == 0 || _c.TailSegments.LastOrDefault() is not MeshInstance3D { Mesh: { } bout }) return;
        var (large, epais, plate) = Lame(bout.GetFaces());
        // Une vraie caudale est une lame d'un seul tenant : dix fois plus large qu'épaisse. Un fouet courbé ou une queue enroulée n'en est pas une.
        _caudale = Mathf.Clamp((large / Mathf.Max(epais, 0.001f) - 8f) / 4f, 0, 1); _plate = plate && _caudale > 0;
    }

    /// <summary>
    /// Mesure le bout d'une queue, coupé en tranches : largeur de la plus grande section d'un seul tenant, épaisseur moyenne
    /// (deux fois le volume sur la surface), et si la lame est à plat. La boîte englobante ne suffit pas : un fouet qui descend y paraît haut.
    /// </summary>
    static (float large, float epais, bool plate) Lame(Vector3[] t)
    {
        const int Tranches = 12;
        float vol = 0, aire = 0, z0 = float.MaxValue, z1 = float.MinValue;
        for (int i = 0; i + 2 < t.Length; i += 3) { var n = (t[i + 1] - t[i]).Cross(t[i + 2] - t[i]); aire += n.Length() / 2; vol += t[i].Dot(n) / 6; }
        foreach (var v in t) { z0 = Mathf.Min(z0, v.Z); z1 = Mathf.Max(z1, v.Z); }
        float large = 0; bool plate = false; var h = new List<Vector2>(); var l = new List<Vector2>();
        for (int k = 0; k < Tranches; k++)
        {
            float z = Mathf.Lerp(z0, z1, (k + 0.5f) / Tranches); h.Clear(); l.Clear();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var a = new Vector2(float.MaxValue, float.MaxValue); var b = -a; int n = 0;
                for (int e = 0; e < 3; e++)
                {
                    Vector3 p = t[i + e], q = t[i + (e + 1) % 3];
                    if (p.Z > z == q.Z > z) continue;
                    var x = p.Lerp(q, (z - p.Z) / (q.Z - p.Z)); a = a.Min(new Vector2(x.X, x.Y)); b = b.Max(new Vector2(x.X, x.Y)); n++;
                }
                if (n == 2) { l.Add(new Vector2(a.X, b.X)); h.Add(new Vector2(a.Y, b.Y)); }
            }
            float lx = Tenant(l), ly = Tenant(h);
            if (Mathf.Max(lx, ly) > large) { large = Mathf.Max(lx, ly); plate = lx > 1.5f * ly; }
        }
        return (large, aire > 0 ? 2f * Mathf.Abs(vol) / aire : 0, plate);
    }

    /// <summary>Longueur du plus grand morceau d'un seul tenant couvert par des intervalles.</summary>
    static float Tenant(List<Vector2> l)
    {
        l.Sort((a, b) => a.X.CompareTo(b.X)); float mieux = 0, de = 0, a = float.MinValue;
        foreach (var v in l) { if (v.X > a + 0.002f) de = v.X; a = Mathf.Max(a, v.Y); mieux = Mathf.Max(mieux, a - de); }
        return mieux;
    }

    /// <summary>Battement : une grande bête bat lentement ; sans caudale, ce sont les grandes ailes qui donnent le temps (manta : environ 2 s en croisière).</summary>
    float Cadence(float speed) => (3.5f + speed * 1.6f) / Mathf.Lerp(Mathf.Max(1f, 1.75f * Mathf.Sqrt(_voilure / 0.95f)), Mathf.Max(1f, 0.75f * Mathf.Sqrt(Mathf.Max(0.5f, _c.BodyLength))), _caudale);

    void SolveFins(float speed, float dt)
    {
        float k = 1f - Mathf.Exp(-4f * dt);
        _ardeur = Mathf.Lerp(_ardeur, Swimming ? Mathf.Clamp(speed / Mathf.Max(1.5f, _c.SwimSpeed), 0, 1.3f) : 0f, k);
        if (_c.Fins.Count == 0) return;
        _pli = Mathf.Lerp(_pli, Swimming || Airborne ? 0f : 1f, k);
        if (_c.Aquatique && _c.Parts.TryGetValue(Slots.Queue, out var queue)) CreatureAssembler.ApplyRotation(queue, _c.TailBase.Slerp(_queueSol, _pli));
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
        PlanteNageoires(speed, dt);
    }
}
