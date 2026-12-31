using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Un marin en pleine eau s'étire dans l'axe de sa route. Modelé sur sa plage ou en plein saut, il aurait gardé le poitrail dressé et la queue
/// pendante : elle battrait de l'horizontale à la verticale au lieu de battre autour de l'axe du corps.
/// </summary>
public partial class ProceduralWalker
{
    float _croise;                     // 0 : à terre ou la gueule occupée ; 1 : en route, étiré dans l'axe
    bool _axeConnu; float _axeQueue, _axeTronc, _axeCou;   // ce qu'il faut redresser (rad)

    void EnCroisiere(bool occupee, float dt)
    {
        if (!_c.Aquatique || _c.Fins.Count == 0) return;
        if (Swimming && !_axeConnu && _pli < 0.5f) MesureAxe();
        _croise = Mathf.Lerp(_croise, Swimming && _axeConnu && !occupee ? 1f : 0f, 1f - Mathf.Exp(-(occupee ? 9f : 3f) * dt));
    }

    void MesureAxe()
    {
        _axeConnu = true; _axeQueue = _axeTronc = _axeCou = 0f;
        if (!_plate || _c.TailSegments.Count == 0 || _c.Head == null) return;
        // La queue telle que modelée, segments droits : du premier os au milieu de la lame.
        var t = PartValidator.RelativeTransform(_c.TailSegments[0].GetParent<Node3D>(), _c.BodyPivot); var racine = t * _c.TailSegments[0].Position;
        foreach (var s in _c.TailSegments) t *= new Transform3D(Basis.FromScale(s.Scale), s.Position);
        var bout = Vector3.Zero; if (_c.TailSegments[^1] is MeshInstance3D { Mesh: { } m }) { var v = m.GetFaces(); if (v.Length > 0) { float z = v.Min(p => p.Z); var l = v.Where(p => p.Z < 0.6f * z).ToList(); if (l.Count > 0) bout = l.Aggregate(Vector3.Zero, (a, b) => a + b) / l.Count; } }
        var q = t * bout - racine; float queue = Mathf.Atan2(q.Y, Mathf.Max(0.01f, -q.Z));
        var cou = PartValidator.RelativeTransform(_c.Neck ?? _c.Head, _c.BodyPivot).Origin; var d = cou - racine;
        float tronc = Mathf.Atan2(d.Y, Mathf.Max(0.01f, d.Z));
        _axeTronc = Mathf.Clamp(1.3f * tronc, 0f, 0.55f) * Mathf.SmoothStep(0.05f, 0.2f, tronc);
        _axeQueue = 0.22f - Mathf.Clamp(queue + _axeTronc, -1.1f, 0.6f);   // un rien au-dessus de l'axe : le coup vers le bas porte plus loin que la remontée
        if (_c.Neck == null) return;
        var long_ = PartValidator.RelativeTransform(_c.Head, _c).Origin - PartValidator.RelativeTransform(_c.Neck, _c).Origin;
        _axeCou = Mathf.Clamp(Mathf.Atan2(long_.Y, Mathf.Max(0.01f, long_.Z)) - 0.28f, 0f, 0.7f);
    }

    /// <summary>Coup de queue vertical d'un cétacé : la base mène, la lame suit et fouette davantage. L'ensemble reste sous 45° de part et d'autre de l'axe.</summary>
    float CoupVertical(int i)
    {
        int n = Mathf.Max(1, _c.TailSegments.Count); float part = n < 2 ? 1f : Mathf.Lerp(0.75f, 1.25f, i / (n - 1f));
        return _axeQueue / n * _croise + (0.18f + 0.55f * _caudale * (0.35f + 0.65f * _ardeur)) * part / n * Mathf.Sin(_swimPhase * 0.9f - 0.8f - 0.9f * i);
    }
}
