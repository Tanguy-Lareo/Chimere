using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Bête affalée : des pattes d'un côté, des nageoires de l'autre. Comme une otarie à terre, le tronc bascule jusqu'à ce que
/// les nageoires portent ; elles se plantent l'une après l'autre et hissent le corps, les pattes poussent.
/// </summary>
public partial class ProceduralWalker
{
    sealed class Appui { public LegRig F; public Vector3 Bras, Palme; public float Portee; }   // points bas du bras (repère du bras) et de la palme (repère de la palme)

    readonly List<Appui> _appuis = new();
    bool _affale; float _traction;
    public bool Affalee => _affale;
    /// <summary>Points d'appui des nageoires au repos, repère de la créature.</summary>
    public IEnumerable<Vector3> AppuisNageoires => _appuis.Where(_ => _affale).Select(a => PartValidator.RelativeTransform(a.F.Lower, _c) * a.Palme);
    const float Dresse = -0.72f, Poignet = 0.62f;   // bras tendu vers le bas ; la palme se redresse d'autant, à plat sur le sol

    /// <summary>Tangage et hauteur d'une bête portée par une paire de pattes et une paire de nageoires ; faux si les pattes suffisent à la porter.</summary>
    bool Affale(out float pitch, out float height)
    {
        pitch = height = 0; _appuis.Clear(); _affale = false; var c = _c;
        if (c.Legs.Count == 0 || c.Legs.Any(l => l.Front != c.Legs[0].Front)) return false;
        var nageoires = c.Fins.Where(f => f.Front != c.Legs[0].Front).ToList(); if (nageoires.Count == 0) return false;
        Vector3 Hanche(LegRig l) => PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position;
        float drop = c.Legs.Min(l => Mathf.Min(l.RestDrop, l.Length * 0.985f)); var h = Hanche(c.Legs[0]);
        // D'aplomb sur ses deux pattes (un oiseau à nageoires, un manchot) : elle reste debout.
        float pied = c.Legs.Average(l => Hanche(l).Z + l.RestReach.Z * l.Scale); if (Mathf.Abs(CreatureAssembler.CentreOfMass(c) - pied) < 0.3f * drop) return false;
        foreach (var f in nageoires)
        {
            _appuis.Add(Appuie(f));
        }
        var p = PartValidator.RelativeTransform(_appuis[0].F.Lower, c.BodyPivot) * _appuis[0].Palme;
        // Écart entre l'appui des nageoires et le sol quand les pattes sont posées ; il se referme en basculant vers elles.
        float Vide(float t) => (p.Y - h.Y) * Mathf.Cos(t) - (p.Z - h.Z) * Mathf.Sin(t) + drop;
        float sens = Mathf.Sign(p.Z - h.Z), t0 = 0, max = 0.50f; var ventre = Ventre();
        float Bas(float t) => ventre.Count == 0 ? 0 : ventre.Min(v => v.Y * Mathf.Cos(t) - v.Z * Mathf.Sin(t)) + drop - (h.Y * Mathf.Cos(t) - h.Z * Mathf.Sin(t));
        // Jusqu'aux nageoires, ou jusqu'à ce que la poitrine touche la première.
        while (t0 < max && Vide(sens * t0) > 0f && Bas(sens * t0) > 0.03f) t0 += 0.01f;
        pitch = sens * t0; height = drop - (h.Y * Mathf.Cos(pitch) - h.Z * Mathf.Sin(pitch));
        // Croupe trop haute pour ce corps : les pattes plient et tout le tronc descend sur ses nageoires.
        height = Mathf.Max(height - Mathf.Clamp(Vide(pitch), 0f, 0.55f * drop), height - Mathf.Max(0f, Bas(pitch) - 0.02f));
        return _affale = true;
    }

    /// <summary>Points les plus bas d'une nageoire dressée : ceux par où elle portera.</summary>
    Appui Appuie(LegRig f)
    {
        var a = new Appui { F = f, Portee = Mathf.Max(0.1f, f.Length) }; Pose(f, 0f, Dresse); float bas = float.MaxValue, bas2 = float.MaxValue;
        foreach (var m in f.Upper.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Append(f.Upper as MeshInstance3D))
        {
            if (m?.Mesh == null) continue; bool palme = m == f.Lower || f.Lower.IsAncestorOf(m); var ancre = palme ? f.Lower : f.Upper;
            var t = PartValidator.RelativeTransform(m, _c.BodyPivot); var loc = m == ancre ? Transform3D.Identity : PartValidator.RelativeTransform(m, ancre);
            foreach (var v in m.Mesh.GetFaces()) { float y = (t * v).Y; if (palme && y < bas) { bas = y; a.Palme = loc * v; } else if (!palme && y < bas2) { bas2 = y; a.Bras = loc * v; } }
        }
        if (bas == float.MaxValue) a.Palme = f.Ankle; return a;
    }

    /// <summary>Sommets du tronc, repère du pivot.</summary>
    List<Vector3> Ventre()
    {
        var l = new List<Vector3>(); if (!_c.Parts.TryGetValue(Slots.Corps, out var corps)) return l;
        foreach (var m in corps.FindChildren("*", "MeshInstance3D", false, false).Cast<MeshInstance3D>()) { var t = PartValidator.RelativeTransform(m, _c.BodyPivot); l.AddRange(m.Mesh.GetFaces().Distinct().Select(v => t * v)); }
        return l;
    }

    static void Pose(LegRig f, float balaie, float leve)
    {
        f.Upper.Basis = new Basis(f.Aim) * new Basis(Vector3.Up, balaie) * new Basis(Vector3.Back, leve);
        f.Lower.Basis = new Basis(Vector3.Back, -Poignet * leve);
    }

    /// <summary>Pente du sol entre les pattes et l'épaule des nageoires (la palme peut traîner loin derrière), en tangage.</summary>
    float PenteAffalee(Transform3D xf, float sousPattes)
    {
        if (!_affale) return 0f; float y = 0, z = 0;
        foreach (var a in _appuis) { var q = PartValidator.RelativeTransform(a.F.Root, _c) * a.F.Upper.Position; y += (Ground(xf * q, xf.Origin.Y).Y - xf.Origin.Y) / _appuis.Count; z += q.Z / _appuis.Count; }
        float ecart = z - _feet.Average(f => f.HomeLocal.Z); return Mathf.Abs(ecart) < 0.05f ? 0f : -Mathf.Clamp(Mathf.Atan((y - sousPattes) / ecart), -0.5f, 0.5f);
    }

    /// <summary>Nageoires plantées au sol : l'une tire pendant que l'autre se lève et se replace devant.</summary>
    void PlanteNageoires(float speed, float dt)
    {
        if (!_affale && !_rive || _pli < 0.01f) return;
        float portee = _appuis.Max(a => a.Portee), ampleur = 0.42f * Mathf.Clamp(speed / 0.5f, 0, 1);
        _traction += dt * Mathf.Min(1.9f, 0.6f * speed / Mathf.Max(0.05f, 2f * 0.42f * portee));
        var monde = _c.IsInsideTree() ? _c.GlobalTransform : Transform3D.Identity;
        foreach (var a in _appuis)
        {
            var f = a.F; float u = _rive ? Mathf.PosMod(_reins / Mathf.Tau + (f.Left ? 0.02f : -0.02f), 1f) : Mathf.PosMod(_traction + (f.Left ? 0f : 0.5f), 1f), vol = u < 0.6f ? 0f : Mathf.Sin((u - 0.6f) / 0.4f * Mathf.Pi);
            float t = u < 0.6f ? u / 0.6f : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.6f) / 0.4f), balaie = 0.12f + ampleur * (2f * t - 1f);
            var (haut, bas) = (f.Upper.Basis, f.Lower.Basis); var racine = monde * PartValidator.RelativeTransform(f.Root, _c);
            // Le bras cherche la hauteur où sa palme touche : elle suit bosses et pentes.
            float l0 = -1.25f, l1 = 0.5f;
            for (int i = 0; i < 9; i++)
            {
                float l = (l0 + l1) / 2; var bras = racine * new Transform3D(new Basis(f.Aim) * new Basis(Vector3.Up, balaie) * new Basis(Vector3.Back, l), f.Upper.Position);
                var q = bras * new Transform3D(new Basis(Vector3.Back, -Poignet * l), f.Lower.Position) * a.Palme; var r = bras * a.Bras;
                if (q.Y < Ground(q, monde.Origin.Y).Y || r.Y < Ground(r, monde.Origin.Y).Y) l0 = l; else l1 = l;
            }
            Pose(f, balaie, l1 + 0.38f * vol * Mathf.Min(1f, ampleur * 2.5f));
            if (_pli < 0.99f) { f.Upper.Basis = new Basis(haut.GetRotationQuaternion().Slerp(f.Upper.Basis.GetRotationQuaternion(), _pli)); f.Lower.Basis = new Basis(bas.GetRotationQuaternion().Slerp(f.Lower.Basis.GetRotationQuaternion(), _pli)); }
        }
    }
}
