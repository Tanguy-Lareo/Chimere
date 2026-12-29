using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Cou en S (flamant) : une vertèbre par ancre « Vert » du modèle. Au repos il garde sa courbe ; déplié, ses os s'alignent l'un derrière
/// l'autre, sans s'allonger. En vol il est tendu devant ; pour boire ou tamiser la vase il descend, et la tête se retourne avec lui.
/// </summary>
public class SCou
{
    /// <summary>Ancres « Vert1 », « Vert2 »… d'un cou, de la base à la tête ; aucune pour un cou ordinaire.</summary>
    public static List<Node3D> Vertebres(Node3D cou)
    {
        var l = new List<Node3D>(); if (cou == null) return l;
        for (int i = 1; cou.FindChild($"Vert{i}", true, false) is Node3D v; i++) l.Add(v);
        return l;
    }

    /// <summary>Ligne du cou, de sa racine à l'ancre de la tête, dans le repère de la pièce ; nulle pour un cou ordinaire.</summary>
    public static Vector3[] Ligne(Node3D cou)
    {
        var v = Vertebres(cou); if (v.Count == 0 || cou.FindChild("Anchor_tete", true, false) is not Node3D bout) return null;
        return v.Append(bout).Select(n => Core.PartValidator.RelativeTransform(n, cou).Origin).Prepend(Vector3.Zero).ToArray();
    }

    /// <summary>Point de la ligne au rang q, et distance d'un point à la ligne.</summary>
    public static Vector3 Point(Vector3[] p, float q) { int i = Mathf.Min((int)q, p.Length - 2); return p[i].Lerp(p[i + 1], q - i); }
    public static float Ecart(Vector3[] p, Vector3 x) => x.DistanceTo(Point(p, Rang(p, x)));

    /// <summary>Pente du cou déplié (radians au-dessus de l'horizontale, dans le repère du cou).</summary>
    const float Tendu = 0.22f;

    readonly Vector3[] _p; readonly float[] _angle; readonly Vector3 _axe;
    /// <summary>Longueur du cou le long de sa courbe, et d'un bout à l'autre au repos (m).</summary>
    public readonly float Longueur, Corde;
    /// <summary>0 : courbe de repos ; 1 : tendu.</summary>
    public float Deplie;

    public SCou(Transform3D racine, Vector3[] joints, Vector3 tete)
    {
        _p = new[] { racine.Origin }.Concat(joints).Append(tete).ToArray(); _axe = racine.Basis.X.Normalized();
        var b = racine.Basis.Orthonormalized(); _angle = new float[_p.Length - 1]; float avant = 0;
        for (int i = 0; i < _angle.Length; i++)
        {
            var d = _p[i + 1] - _p[i]; Longueur += d.Length();
            avant += Mathf.AngleDifference(avant, Mathf.Atan2(d.Dot(b.Y), d.Dot(b.Z))); _angle[i] = avant;
        }
        Corde = (tete - racine.Origin).Length();
    }

    /// <summary>Place d'un point le long du cou, en vertèbres : 0 à la base, 1 à la première articulation…</summary>
    public float Rang(Vector3 x) => Rang(_p, x);

    /// <summary>La même, pour une ligne brisée quelconque.</summary>
    public static float Rang(Vector3[] p, Vector3 x)
    {
        float mieux = float.MaxValue, r = 0;
        for (int i = 0; i < p.Length - 1; i++)
        {
            var d = p[i + 1] - p[i]; float t = Mathf.Clamp((x - p[i]).Dot(d) / Mathf.Max(1e-9f, d.LengthSquared()), 0, 1), e = (p[i] + d * t).DistanceSquaredTo(x);
            if (e < mieux) { mieux = e; r = i + t; }
        }
        return r;
    }

    /// <summary>Mouvement de chaque os depuis le repos. « pas » : flexion ajoutée d'un os au suivant.</summary>
    public void Pose(Transform3D[] os, Basis pas)
    {
        var plie = Basis.Identity; var ici = _p[0];
        for (int i = 0; i < os.Length; i++)
        {
            if (i > 0) { plie *= pas; ici = os[i - 1] * _p[i]; }
            // Tangage positif : vers le bas. La courbe s'ouvre d'abord près de la tête, la base suit.
            float u = Mathf.Clamp(Deplie * 1.25f - 0.25f * (1f - i / (os.Length - 1f)), 0, 1);
            var b = plie * new Basis(_axe, u * (_angle[i] - Tendu)); os[i] = new Transform3D(b, ici - b * _p[i]);
        }
    }
}
