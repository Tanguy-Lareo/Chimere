using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Bras portés à pinces. Ils ne pendent pas : ils gardent la pose modelée, coudes ouverts, et chaque geste en est un écart (lacet et tangage de
/// l'épaule, coude, poignet), rejoint par ressorts. Les doigts mobiles (« Volet » d'une extrémité) claquent à la menace, se referment quand le
/// coup porte, et portent la nourriture à la bouche. La pince seule se greffe à n'importe quelle patte : elle claque là aussi.
/// </summary>
public partial class ProceduralWalker
{
    class Garde2 { public LegRig L; public Spring Lacet, Tangage, Coude, Poing, Leve; }
    readonly List<Garde2> _bras2 = new();
    Spring[] _doigts = Array.Empty<Spring>(); bool[] _clos = Array.Empty<bool>();
    /// <summary>Une pince vient de claquer : où, et avec quelle force (0 à 1).</summary>
    public event Action<Vector3, float> Claque;

    /// <summary>Bras dont le coude sort du plan d'une patte ordinaire, ou petit bras armé d'une pince : il garde sa pose modelée.</summary>
    static bool Direct(LegRig l) => !l.Souple && (l.Replie && l.Foot.FindChild("Volet*", true, false) != null || Mathf.Abs(l.Knee.X) > 0.45f * l.Knee.Length());

    void PreparePinces()
    {
        _bras2.Clear(); foreach (var l in _c.Arms.Where(Direct)) _bras2.Add(new Garde2 { L = l });
        _doigts = new Spring[_c.Volets.Count]; _clos = new bool[_c.Volets.Count]; Array.Fill(_clos, true);
    }

    bool Arme2(LegRig l) => l.Left == (_strikeArm % 2 == 0);

    /// <summary>Pose un bras à pince. « speed » : allure (m/s).</summary>
    void PosePince(Garde2 g, float speed, float dt)
    {
        var l = g.L; var racine = PartValidator.RelativeTransform(l.Root, _c); var inv = _c.IsInsideTree() ? _c.GlobalTransform.AffineInverse() : Transform3D.Identity;
        Vector3 k = l.Aim * l.Knee, p = l.Aim * l.Ankle, m = l.Aim * l.TipOffset, bras = k + p + m; float s = l.Left ? 1f : -1f;
        // Vers un point du monde : lacet et tangage de l'épaule qui y mènent le bout de la pince.
        (float lacet, float tangage, float loin) Vers(Vector3 but)
        {
            var d = racine.AffineInverse() * but - l.Upper.Position; float a = Mathf.Atan2(d.X, Mathf.Max(0.05f, d.Z)) - Mathf.Atan2(bras.X, bras.Z);
            float e = Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length()) - Mathf.Atan2(bras.Y, new Vector2(bras.X, bras.Z).Length());
            return (Mathf.Clamp(a, -1.0f, 0.9f), Mathf.Clamp(-e, -0.9f, 0.7f), d.Length() / bras.Length());
        }
        float pas = 0; int n = 0; foreach (var f in _feet) if (f.Leg.Left == l.Left) { pas += f.Ahead; n++; }
        float marche = Mathf.Clamp(speed / 1.5f, 0, 1), vie = _dt > 0 ? 1f : 0f, t0 = _time + (l.Left ? 0f : 1.9f);
        // Au repos, elles se balancent à peine, une plus haut que l'autre.
        float lacet = vie * (0.05f * Mathf.Sin(t0 * 0.7f) + 0.05f * marche * Mathf.Sin(t0 * 5f)), tangage = vie * (0.05f * Mathf.Sin(t0 * 0.9f + 1f) - 0.06f * marche), coude = 0, poing = 0.06f * vie * Mathf.Sin(t0 * 0.6f), om = 6f;
        if (n > 0) lacet -= 0.10f * marche * pas / n;
        if (Swimming || Airborne) { lacet = -0.16f; tangage = -0.34f + 0.05f * Mathf.Sin(t0 * 1.7f); coude = 0.45f * (Swimming ? _ardeur : 0.4f); poing = 0.1f; }
        if (_garde.X > 0.01f && !Striking)
        {
            // Menace : bras levés et ouverts, l'un après l'autre un peu plus haut.
            float w = _garde.X * (Airborne ? 0.4f : 1f), b = Mathf.Sin(_time * 3.1f + (l.Left ? 0 : Mathf.Pi));
            lacet = Mathf.Lerp(lacet, 0.42f + 0.12f * b, w); tangage = Mathf.Lerp(tangage, -0.88f - 0.18f * b, w); coude = Mathf.Lerp(coude, -0.25f, w); poing = Mathf.Lerp(poing, -0.30f, w); om = 8f;
        }
        bool mange = (_reachHold > 0 || _chew > 0) && !Striking && !Airborne;
        if (mange)
        {
            // Une pince ramasse pendant que l'autre porte à la bouche.
            float c = 0.5f + 0.5f * Mathf.Sin(_time * 2.6f + (l.Left ? 0 : Mathf.Pi)); var bouche = Vers(MouthPoint() + new Vector3(0.05f * s, -0.03f, 0.05f)); var but = _reachHold > 0 ? Vers(inv * _reachAt) : (-0.15f, 0.25f, 1f);
            lacet = Mathf.Lerp(but.Item1, bouche.lacet, c); tangage = Mathf.Lerp(but.Item2, bouche.tangage, c); coude = Mathf.Lerp(0.15f, -0.45f, c); poing = 0; om = 7f;
        }
        if (Striking)
        {
            var but = Vers(_strikeAt is { } w ? inv * w : MouthPoint() + new Vector3(0, 0, 0.6f)); bool arme = Arme2(l);
            if (_strikeT < Windup) { lacet = arme ? 0.45f : 0.15f; tangage = arme ? -0.95f : -0.35f; coude = arme ? -0.45f : 0; poing = arme ? -0.3f : 0; om = 17f; }
            else if (_strikeT < Impact + 0.10f) { lacet = but.lacet + (arme ? 0 : 0.10f); tangage = but.tangage; coude = arme ? 0.9f : 0.5f; poing = 0.05f; om = arme ? 34f : 20f; }
            else { lacet = 0; tangage = -0.1f; coude = 0; om = 8f; }
        }
        if (dt > 0) { lacet = g.Lacet.Step(lacet, om, dt); tangage = g.Tangage.Step(tangage, om, dt); coude = g.Coude.Step(coude, om, dt); poing = g.Poing.Step(poing, om, dt); }
        void Place(float leve)
        {
            var haut = new Basis(Vector3.Up, lacet) * new Basis(Vector3.Right, tangage + leve) * new Basis(l.Aim);
            // Le coude s'ouvre (vers 1) ou se ferme (vers −1) dans le plan du bras.
            var axe = l.Knee.Cross(l.Ankle); float pli = l.Knee.AngleTo(l.Ankle); var bas = axe.LengthSquared() < 1e-6f ? Basis.Identity : new Basis(axe.Normalized(), -coude * (coude > 0 ? 0.85f * pli : 0.8f));
            l.Upper.Basis = haut.Orthonormalized(); l.Lower.Basis = bas;
            // La main garde l'essentiel de son orientation quand le coude travaille.
            l.Foot.Basis = new Basis(Quaternion.Identity.Slerp(bas.GetRotationQuaternion().Inverse(), coude > 0 ? 0.75f : 0.1f)) * new Basis(Vector3.Right, poing);
        }
        Place(g.Leve.X);
        if (Swimming) { g.Leve = default; return; }
        // Le bout ne traverse pas le sol : l'épaule se relève.
        var bout = racine * (l.Upper.Transform * (l.Lower.Transform * (l.Foot.Transform * l.TipOffset))); var ep = racine * l.Upper.Position; var gt = _c.IsInsideTree() ? _c.GlobalTransform : Transform3D.Identity;
        float sol = dt > 0 ? Ground(gt * bout, gt.Origin.Y).Y - gt.Origin.Y : 0f, marge = 0.05f * l.Length, rayon = Mathf.Max(0.05f, (bout - ep).Length()), manque = Mathf.Clamp((sol + marge - bout.Y) / rayon, -0.5f, 0.9f), veut = Mathf.Min(0f, g.Leve.X - manque);
        if (dt > 0) g.Leve.Step(veut, 20f, dt); else g.Leve = new Spring { X = veut };
        Place(g.Leve.X);
    }

    /// <summary>Doigts mobiles : ouverts à l'armé, clos quand le coup porte ; ils claquent tour à tour pour menacer, et remuent au repos.</summary>
    void UpdatePinces(float dt)
    {
        for (int i = 0; i < _c.Volets.Count && i < _doigts.Length; i++)
        {
            var v = _c.Volets[i]; if (!v.Pince) continue;
            float s = v.Left ? 0f : 0.5f, veut, om = 9f, c = Mathf.PosMod(_time * 1.55f + s, 1f);
            var pied = _feet.FirstOrDefault(f => f.Leg.Rang == v.Rang && f.Leg.Left == v.Left);
            if (Striking && _strikeT < Impact - 0.02f) { veut = 1.12f; om = 26f; }
            else if (Striking) { veut = -0.38f; om = 75f; }
            else if (_menace > 0) { veut = c < 0.74f ? 1.08f : -0.38f; om = c < 0.74f ? 13f : 75f; }
            else if (_reachHold > 0 || _chew > 0) { veut = 0.25f + 0.35f * Mathf.Sin(_time * 5.2f + s * Mathf.Tau); om = 14f; }
            else if (pied != null) { veut = pied.Stepping && !Swimming ? 0.55f : 0.05f; om = 16f; }   // la pince sert de pied : elle s'ouvre en l'air, se referme en touchant
            else veut = 0.16f + 0.14f * Mathf.Sin(_time * 0.8f + s * 7f) + (Mathf.PosMod(_time * 0.21f + s, 1f) < 0.05f ? 0.6f : 0f);
            float x = _doigts[i].Step(veut, om, dt);
            if (x > 0.7f) _clos[i] = false; else if (!_clos[i] && x < -0.2f) { _clos[i] = true; Claque?.Invoke(v.Node.GlobalPosition, Striking ? 1f : 0.6f); }
            v.Node.Basis = new Basis(v.Axe, v.Angle * Mathf.Clamp(x, -0.38f, 1.15f)) * v.Repos;
        }
    }
}
