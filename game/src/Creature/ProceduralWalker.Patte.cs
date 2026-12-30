using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Oiseaux à échasses. Leur arme est le pied : la bête se dresse sur une patte, l'autre monte, doigts fermés, puis
/// s'abat sur la proie (serpentaire) ou part droit devant, à hauteur de poitrine (casoar). Elle tient, puis repose le pied.
/// En marche, ils lèvent haut la patte et referment les doigts.
/// </summary>
public partial class ProceduralWalker
{
    /// <summary>Pattes qui tuent : l'arme vient d'elles, quel que soit le corps qui les porte. Vrai : elles ruent vers l'avant.</summary>
    static readonly Dictionary<string, bool> Frappeuses = new() { ["serpentaire"] = false, ["casoar"] = true };

    const float Tenue = 0.50f, Rappel = 0.41f;   // fin de l'appui sur la proie ; fin de la ruade tendue
    AttackKind _arme;
    FootState _patte;          // celle qui frappe, le temps du coup
    Vector3 _patteDe;          // d'où elle part (espace créature)
    bool _rue, _planteP;
    float _echassier = -1f;
    readonly List<Vector2> _dessous = new();   // dessous du corps devant les hanches (z, hauteur), pose de repos
    Spring _report, _cambre;

    /// <summary>Animal d'où vient cette patte.</summary>
    string Race(LegRig l) => _c.Blueprint.Def(Slots.Membres[l.Rang])?.Animal ?? "";

    /// <summary>Deux pattes frappeuses, et rien d'autre pour se battre : ni autre appui, ni bras.</summary>
    bool FrappeDuPied() => _c.Legs.Count == 2 && _c.Arms.Count == 0 && _c.Legs.All(l => !l.Souple && Frappeuses.ContainsKey(Race(l)));

    /// <summary>Le pied s'est abattu sur la proie au lieu de la projeter.</summary>
    public bool Ecrase => Attack == AttackKind.Patte && !_rue;

    /// <summary>Longueur utile de la patte au repos (m) : pliée sous un corps bas, elle ne porte pas aussi loin qu'elle est longue.</summary>
    float _jambe = 0.5f;

    /// <summary>Du centre du corps à l'endroit où le pied s'abat.</summary>
    float AllongePatte => Mathf.Max(0.35f, _feet.Max(f => f.HomeLocal.Z + (Frappeuses.GetValueOrDefault(Race(f.Leg)) ? 0.85f : 0.55f) * _jambe));

    /// <summary>Relève le dessous du corps, tranche par tranche : le pied levé passe dessous, jamais au travers.</summary>
    void MesureDessous()
    {
        _dessous.Clear(); if (_arme != AttackKind.Patte || !_c.Parts.TryGetValue(Slots.Corps, out var corps)) return;
        _jambe = Mathf.Max(0.1f, _feet.Min(f => Mathf.Min(f.Leg.RestDrop, 1.05f * RestHip(f.Leg))));
        float cote = _feet.Max(f => Mathf.Abs(f.HomeLocal.X)) + 0.08f;
        var bas = new Dictionary<int, float>();
        foreach (var m in SeamFuser.OwnMeshes(corps))
        {
            var xf = PartValidator.RelativeTransform(m, _c);
            foreach (var v in m.Mesh.GetFaces())
            {
                var p = xf * v; if (Mathf.Abs(p.X) > cote) continue;
                int k = Mathf.RoundToInt(p.Z * 12f); if (!bas.TryGetValue(k, out float y) || p.Y < y) bas[k] = p.Y;
            }
        }
        foreach (var (k, y) in bas) _dessous.Add(new Vector2(k / 12f, y));
    }

    /// <summary>Hauteur que le pied peut prendre à cette profondeur sans entrer dans le ventre.</summary>
    float Plafond(float z, float marge)
    {
        float y = float.MaxValue;
        foreach (var d in _dessous) y = Mathf.Min(y, d.Y + 1.6f * Mathf.Max(0f, Mathf.Abs(d.X - z) - 0.08f));
        return y - marge;
    }

    void ArmePatte()
    {
        _patte = null; if (Attack != AttackKind.Patte) return;
        // En pleine foulée, celle qui est déjà en l'air ; à l'arrêt, chacune son tour.
        _patte = _feet.FirstOrDefault(f => f.Stepping) ?? _feet[_strikeArm % 2];
        _patteDe = _c.GlobalTransform.AffineInverse() * _patte.Pos; _planteP = false;
        _rue = Frappeuses.GetValueOrDefault(Race(_patte.Leg));
        // Un adversaire dressé se frappe au corps, pas à ses pieds.
        if (_strikeAt is { } w) _rue |= (_c.GlobalTransform.AffineInverse() * w).Y > 0.5f * _jambe;
    }

    /// <summary>Le pied qui frappe échappe à la foulée. Faux dès qu'elle peut le reprendre.</summary>
    bool PoserPatte(FootState f, Transform3D xf)
    {
        if (f != _patte) return false;
        if (!Striking || _strikeT > (_rue ? Rappel : Tenue)) { _patte = null; Lift(f, _rue ? 0.30f : 0.24f); return true; }
        float t = _strikeT, l = _jambe, cote = f.Leg.Mirror; var h = f.HomeLocal; var inv = xf.AffineInverse();
        if (_planteP && !_rue) return true;      // planté sur la proie : il ne bouge plus dans le monde
        var haut = new Vector3(0.75f * h.X, 0.66f * l, h.Z + (_rue ? 0.26f : 0.16f) * l);
        var vise = _strikeAt is { } w ? inv * w : new Vector3(0.3f * h.X, _rue ? 0.80f * l : 0f, h.Z + (_rue ? 0.85f : 0.55f) * l);
        var but = new Vector3(Mathf.Clamp(vise.X, h.X - 0.45f * l, h.X + 0.45f * l), 0, Mathf.Clamp(vise.Z, h.Z + 0.25f * l, h.Z + (_rue ? 0.88f : 0.66f) * l));
        but.Y = _rue ? Mathf.Clamp(vise.Y, 0.55f * l, 0.92f * l) : (inv * Ground(xf * but, xf.Origin.Y)).Y;
        Vector3 p;
        if (t < Windup)
        {
            // Le pied quitte le sol tout de suite, le genou monte, puis suspend.
            float s = Mathf.SmoothStep(0f, 0.85f * Windup, t);
            p = _patteDe.Lerp(haut, s); p.Y += 0.10f * l * Mathf.Sin(s * Mathf.Pi);
        }
        else
        {
            float u = Mathf.Clamp((t - Windup) / (Impact - Windup), 0f, 1f); u = Mathf.Pow(u, 1.5f);
            var coude = _rue ? new Vector3(but.X, 0.70f * l, Mathf.Lerp(haut.Z, but.Z, 0.4f)) : new Vector3(but.X, 0.80f * l, but.Z);
            p = haut.Lerp(coude, u).Lerp(coude.Lerp(but, u), u);
        }
        p.Y = Mathf.Min(p.Y, Mathf.Max(0.12f * l, Plafond(p.Z, 0.09f * f.Leg.Scale + 0.04f)));
        f.Pos = xf * p; f.To = Ground(xf * h, xf.Origin.Y); f.T = 0.5f; f.Stepping = true; f.Lue = false;
        f.Under = Ground(f.Pos, xf.Origin.Y).Y; f.Pos.Y = Mathf.Max(f.Pos.Y, f.Under);
        if (t >= Impact && !_planteP) { _planteP = true; f.Stepping = _rue; if (!_rue) { f.T = 1f; PiedPose?.Invoke(f.Pos, false, 6f); } }
        return true;
    }

    /// <summary>Tête et tronc pendant le coup. L'armé recule, la frappe se jette, la tenue regarde ce qu'elle écrase.</summary>
    void GestePatte(ref float neck, ref float head, ref float bow, ref float lunge, ref float jaw, ref float yaw, float vers)
    {
        float t = _strikeT; bool wind = t < Windup, hit = !wind && t < Impact + 0.03f, tient = !wind && !hit && t < Tenue + 0.06f;
        yaw = t < Tenue + 0.06f ? vers : 0f;
        if (_rue)
        {
            neck = wind ? -0.10f : hit ? -0.45f : 0f; head = wind ? 0.15f : hit ? 0.45f : 0f; jaw = wind || hit ? 0.7f : 0f;
            bow = wind ? 0.10f : hit ? -0.62f : tient ? -0.15f : 0f; lunge = wind ? -0.08f : hit ? 0.20f : 0f;
        }
        else
        {
            neck = wind ? -0.45f : hit ? 0.05f : tient ? 0.55f : 0f; head = wind ? 0.60f : hit ? 0.65f : tient ? 0.45f : 0f; jaw = hit ? 0.35f : 0f;
            bow = wind ? -0.55f : hit ? 0.25f : tient ? 0.45f : 0f; lunge = wind ? -0.16f : hit || tient ? 0.28f : 0f;
        }
        if (Holding) jaw = 0.30f;
    }

    /// <summary>Le poids passe sur l'autre patte : décalage du tronc (m) et roulis du bassin, qui dégage celle qui se lève.</summary>
    void Penche(float dt, ref float x, ref float roulis)
    {
        float seul = _patte is { } p && Striking && (_strikeT < Impact || _rue) ? -p.HomeLocal.X : 0f;
        x += _report.Step(0.62f * seul, 16f, dt); roulis += _cambre.Step(-0.11f * Mathf.Sign(seul), 14f, dt);
    }

    // ------------------------------------------------------------------ marche

    /// <summary>1 pour un oiseau monté sur des échasses, 0 pour tous les autres.</summary>
    float Echassier
    {
        get
        {
            if (_echassier >= 0f || _c.BodyLength <= 0f) return Mathf.Max(0f, _echassier);
            return _echassier = _c.Legs.Count != 2 || _c.Legs.Any(l => l.Souple || !Ailes.Oiseau(Race(l))) ? 0f
                : _c.Legs.All(l => Frappeuses.ContainsKey(Race(l))) ? 1f : _c.Legs.Min(l => Echasse(l, _c.BodyLength));
        }
    }

    /// <summary>Ce que le pied levé gagne en hauteur, en longueurs de patte.</summary>
    float LeverHaut(float course) => Echassier <= 0f ? 0f : Echassier * Mathf.Lerp(0.15f, 0.05f, course);

    /// <summary>Tangage du pied levé : il pend, puis se redresse pour se poser. Rien si la foulée ordinaire convient.</summary>
    float? PiedPend(FootState f)
    {
        if (f == _patte)
        {
            if (_planteP && !_rue) return 0f;
            if (_strikeT < Windup) return 1.0f * Mathf.SmoothStep(0f, 0.10f, _strikeT);
            return _rue ? -1.05f : Mathf.Lerp(1.0f, -0.15f, Mathf.SmoothStep(Windup, Impact - 0.02f, _strikeT));
        }
        if (!f.Stepping || Echassier <= 0f) return null;
        float t = Mathf.Clamp(f.T, 0, 1), vif = Mathf.Clamp((f.From - f.To).Length() / (0.35f * _legLen), 0, 1);
        float haut = t < 0.25f ? Mathf.Lerp(0.35f, 1.0f, t / 0.25f) : t < 0.55f ? Mathf.Lerp(1.0f, 0.85f, (t - 0.25f) / 0.3f) : t < 0.85f ? Mathf.Lerp(0.85f, -0.10f, (t - 0.55f) / 0.3f) : Mathf.Lerp(-0.10f, 0f, (t - 0.85f) / 0.15f);
        float bas = t < 0.3f ? Mathf.Lerp(0.35f, 0.62f, t / 0.3f) : t < 0.8f ? Mathf.Lerp(0.62f, -0.12f, (t - 0.3f) / 0.5f) : Mathf.Lerp(-0.12f, 0f, (t - 0.8f) / 0.2f);
        return vif * Mathf.Lerp(bas, haut, Echassier);
    }

    /// <summary>Les doigts se referment en l'air et se rouvrent pour toucher. À appeler une fois les pattes posées.</summary>
    void Doigts(float dt)
    {
        if (Echassier <= 0f && _patte == null) return;
        foreach (var f in _feet)
        {
            float t = Mathf.Clamp(f.T, 0, 1), ferme = 0f;
            if (f == _patte) ferme = _strikeT < Windup + 0.06f ? 1f : 0f;
            else if (Flying) ferme = 0.8f * Echassier;
            else if (f.Stepping) ferme = t is > 0.05f and < 0.62f ? Echassier : 0f;
            f.Serre = Mathf.MoveToward(f.Serre, ferme, dt * (ferme > f.Serre ? 9f : 12f));
            if (f.Serre > 0.001f) f.Leg.Foot.Basis *= Basis.FromScale(new Vector3(1f - 0.52f * Mathf.SmoothStep(0f, 1f, f.Serre), 1f, 1f));
        }
    }
}
