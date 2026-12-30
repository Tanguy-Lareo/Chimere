using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Où pointe le museau, et ce qui ne doit pas passer devant lui. Un bec courbé vers le bas ne se replie pas sur le poitrail ; une tête prise
/// entre deux bras géants ne descend pas sous les épaules ; des ailes démesurées restent pliées pendant le coup ; la voile du dos s'arrête
/// derrière la nuque. Chaque règle part d'une mesure sur la bête montée, nulle quand les proportions sont saines.
/// </summary>
public partial class ProceduralWalker
{
    float _museauRepos;        // direction du museau au repos (rad, 0 = droit devant, négatif = vers le bas)
    float _crochet;            // bec crochu : de combien sa pointe regarde plus bas que la bouche (rad)
    float _epaules = 9f;       // jusqu'où l'encolure plonge sans que la tête s'enfonce entre des bras géants
    float _ailesDevant;        // 0 à 1 : les griffes des ailes ouvertes passent devant la gueule
    float _poseTete = 1f;   // bête démesurée : un cou étiré ou une tête lourde se lèvent moins, et plus lentement
    float _souffleTete = 1f;   // un très long cou amplifie le souffle : il lui faut moins d'angle

    IEnumerable<string> PrepareMuseau()
    {
        _museauRepos = _crochet = 0f; _epaules = 9f; _ailesDevant = 0f; _souffleTete = _poseTete = 1f; if (_c.Head == null) yield break;
        _c.BodyPivot.Transform = new Transform3D(new Basis(Vector3.Right, PosturePitch), new Vector3(0, RestHeight, _bodyZ));
        PoseHead(PosturePitch, 0, 0, 0); _crochet = Crochu(); _museauRepos = Museau(); yield return "marche, museau";
        var bouche = MouthPoint();
        if (_libre)
        {
            float portee = (bouche - PartValidator.RelativeTransform(_c.Neck ?? _c.Head, _c).Origin).Length(), crane = SeamFuser.OwnMeshes(_c.Head).Select(m => (PartValidator.RelativeTransform(m, _c) * m.GetAabb()).Size.Length()).DefaultIfEmpty(0f).Max();
            _poseTete = Mathf.Clamp(Mathf.Min(0.75f / Mathf.Max(0.1f, portee), 0.7f * _c.BodyLength / Mathf.Max(0.1f, crane)), 0.35f, 1f);
        }
        _souffleTete = Mathf.Min(1f, 1.1f / Mathf.Max(0.1f, (bouche - PartValidator.RelativeTransform(_c.Neck ?? _c.Head, _c).Origin).Length()));
        MesureEpaules(); PoseHead(PosturePitch, 0, 0, 0); yield return "marche, épaules";
        // Ailes ouvertes, telles que modelées : jusqu'où vont-elles vers l'avant, près de l'axe et plus haut que le sol ?
        float devant = float.MinValue, tete = Mathf.Max(0.05f, bouche.Z - PartValidator.RelativeTransform(_c.Head, _c).Origin.Z);
        foreach (var a in _c.Wings) foreach (var p in PointsDe(a.Node)) devant = Mathf.Max(devant, p.Z);
        if (_c.Wings.Count > 0) _ailesDevant = Mathf.SmoothStep(-0.5f, 0.3f, (devant - bouche.Z) / tete);
        yield return "marche, ailes devant";
    }

    /// <summary>Direction de la bouche vue de l'articulation de la tête, dans le plan de la bête.</summary>
    float Museau() { var d = MouthPoint() - PartValidator.RelativeTransform(_c.Head, _c).Origin; return Mathf.Atan2(d.Y, d.Z); }

    /// <summary>Bec d'oiseau dont le bout tombe à pic (ara, flamant) : écart entre la direction de la bouche et celle de la pointe, pour les trois quarts.</summary>
    float Crochu()
    {
        if (!Ailes.Oiseau(_c.Blueprint.Def(Slots.Tete)?.Animal ?? "")) return 0f;
        var pts = PointsDe(_c.Head).ToList(); if (pts.Count == 0) return 0f;
        float z1 = pts.Max(p => p.Z), l = z1 - PartValidator.RelativeTransform(_c.Head, _c).Origin.Z; if (l < 0.01f) return 0f;
        var nez = pts.MaxBy(p => p.Z); var pointe = pts.Where(p => p.Z > z1 - 0.35f * l).MinBy(p => p.Y);
        if (nez.Y - pointe.Y < 0.30f * l) return 0f;
        return 0.75f * Mathf.Clamp(Museau() - Mathf.Atan2(pointe.Y - nez.Y, pointe.Z - nez.Z), 0f, 1.2f);
    }

    IEnumerable<Vector3> PointsDe(Node3D piece) =>
        SeamFuser.OwnMeshes(piece).SelectMany(m => { var t = PartValidator.RelativeTransform(m, _c); return m.Mesh.GetFaces().Distinct().Select(v => t * v); });

    /// <summary>Des bras bien plus gros que la tête : on baisse l'encolure jusqu'à ce que le milieu de la tête passe sous le haut des épaules.</summary>
    void MesureEpaules()
    {
        var b = _c.Blueprint; if (!_libre || _c.Neck == null || !b.Parts.ContainsKey(Slots.Avant) || b.ScaleOf(Slots.Avant) < 1.3f * Mathf.Min(b.ScaleOf(Slots.Tete), b.ScaleOf(Slots.Corps))) return;
        var bras = _c.Legs.Concat(_c.Arms).Where(l => l.Front && !l.Souple).SelectMany(l => PointsDe(l.Upper)).ToList(); if (bras.Count == 0) return;
        var tete = SeamFuser.OwnMeshes(_c.Head).SelectMany(m => { var t = PartValidator.RelativeTransform(m, _c.Head); return m.Mesh.GetFaces().Distinct().Select(v => t * v); }).ToList(); if (tete.Count == 0) return;
        var milieu = tete.Aggregate(Vector3.Zero, (x, y) => x + y) / tete.Count; float haut = bras.Max(p => p.Y), avant = bras.Max(p => p.Z);
        for (float a = 0f; a <= 1.75f; a += 0.05f)
        {
            PoseHead(PosturePitch, a, 0, 0); var p = PartValidator.RelativeTransform(_c.Head, _c) * milieu;
            if (p.Y < haut && p.Z < avant + 0.05f) { _epaules = Mathf.Max(0.12f, a - 0.05f); return; }
        }
    }

    /// <summary>
    /// Relève la tête quand le museau pointerait plus bas que « bas » (rad) : un bec courbé frappe devant lui au lieu de se refermer sur le cou.
    /// Rend l'angle de tête corrigé.
    /// </summary>
    float TientLeMuseau(float neck, float head, float bas)
    {
        if (_c.Head == null || _becDessous || _soudee) return head;
        PoseHead(_pitch + _lifePitch, neck, head, 0);
        var d = MouthPoint() - PartValidator.RelativeTransform(_c.Head, _c).Origin; float a = Mathf.Atan2(d.Y, d.Z); if (a > 0.5f * Mathf.Pi + 0.6f) a -= Mathf.Tau;   // passé par-dessous
        a -= _crochet;
        return a < bas ? head - Mathf.Min(bas - a, 1.5f) : head;
    }
}
