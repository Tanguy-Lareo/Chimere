using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Ce qui tient debout les bêtes délirantes : pattes de toucan sous un cerf, bras deux fois trop longs, ventre énorme sur pattes naines.
/// Rien ici ne touche une bête d'origine : chaque règle part d'un manque mesuré, nul quand les proportions sont saines.
/// </summary>
public partial class ProceduralWalker
{
    /// <summary>Tangage du tronc qui pose les deux paires : écart de hauteur des hanches égal à l'écart de longueur des pattes.</summary>
    static float Tangage(Vector3 s, Vector3 h, float df, float dh)
    {
        // (ys - yh) cos θ - (zs - zh) sin θ = df - dh
        float a = s.Y - h.Y, b = s.Z - h.Z, cc = df - dh, r = Mathf.Sqrt(a * a + b * b), pitch = 0f;
        if (r > 1e-4f)
        {
            float phi = Mathf.Atan2(b, a), ac = Mathf.Acos(Mathf.Clamp(cc / r, -1f, 1f));
            float t1 = Mathf.Wrap(ac - phi, -Mathf.Pi, Mathf.Pi), t2 = Mathf.Wrap(-ac - phi, -Mathf.Pi, Mathf.Pi);
            pitch = Mathf.Abs(t1) < Mathf.Abs(t2) ? t1 : t2;
        }
        // Des bras démesurés redressent la bête plutôt que de se tasser sous elle.
        return Mathf.Clamp(pitch, Mathf.DegToRad(-52f), Mathf.DegToRad(38f));
    }

    static float Descente(LegRig leg) => Mathf.Max(-leg.RestReach.Y, 0.3f * (leg.Knee.Length() + leg.Ankle.Length())) * leg.Scale * 0.985f;

    /// <summary>
    /// Pattes trop courtes pour le corps qui les porte : plutôt que de pédaler dans le vide sous un gros ventre, elles s'attachent plus
    /// bas sur le flanc, et plus au milieu si le corps remonte à ses bouts. À appeler avant la soudure : la peau se referme là où elles
    /// arrivent. Rend vrai si une paire a bougé.
    /// </summary>
    internal static bool AttacheBas(Creature c)
    {
        if (c.Legs.Count == 0 || !c.Parts.TryGetValue(Slots.Corps, out var corps)) return false;
        var v = new List<Vector3>();
        foreach (var m in SeamFuser.OwnMeshes(corps)) { var t = PartValidator.RelativeTransform(m, c.BodyPivot); v.AddRange(m.Mesh.GetFaces().Distinct().Select(p => t * p)); }
        if (v.Count == 0) return false;
        foreach (var l in c.Legs) { l.Scale = Mathf.Abs(PartValidator.RelativeTransform(l.Root, c.BodyPivot).Basis.Scale.Y); l.RestDrop = Descente(l); }
        Vector3 Hanche(LegRig l) => PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position;
        var paires = c.Legs.GroupBy(l => l.Front).Select(g => g.ToList()).ToList(); bool bouge = false;
        float zMin = v.Min(p => p.Z), zMax = v.Max(p => p.Z), pas = 0.09f * (zMax - zMin);
        float Dessous(float z) => v.Where(p => Mathf.Abs(p.Z - z) < pas).Select(p => p.Y).DefaultIfEmpty(float.MaxValue).Min();
        float Large(float z, float y, float e) => v.Where(p => Mathf.Abs(p.Z - z) < pas && Mathf.Abs(p.Y - y) < e).Select(p => Mathf.Abs(p.X)).DefaultIfEmpty(0f).Max();
        for (int tour = 0; tour < 4; tour++)
        {
            var av = paires.FirstOrDefault(p => p[0].Front); var ar = paires.FirstOrDefault(p => !p[0].Front);
            float tang = av != null && ar != null ? Tangage(Hanche(av[0]), Hanche(ar[0]), av[0].RestDrop, ar[0].RestDrop) : 0f, cos = Mathf.Cos(tang), sin = Mathf.Sin(tang);
            float haut = Mathf.Clamp(0.22f * c.Legs.Min(l => l.RestDrop), 0.045f, 0.12f) - v.Min(p => p.Y * cos - p.Z * sin); bool encore = false;
            foreach (var p in paires)
            {
                if (p[0].Souple) continue;
                var h = Hanche(p[0]); float manque = haut + h.Y * cos - h.Z * sin - 0.955f * Mathf.Min(p[0].RestDrop, 0.985f * p[0].Length);
                if (manque < 0.012f) continue;
                // Le long de la verticale du monde, ramenée dans le corps incliné.
                var but = h + new Vector3(0, -manque * cos, manque * sin); float milieu = 0.5f * (zMin + zMax), z = but.Z;
                for (int i = 0; i <= 20 && Dessous(z = Mathf.Lerp(but.Z, milieu, 0.04f * i)) > but.Y - 0.02f; i++) { }
                float avant = Large(h.Z, h.Y, 0.6f * pas + 0.02f), apres = Large(z, but.Y, 0.6f * pas + 0.02f);
                float serre = avant > 0.01f && apres > 0.01f ? Mathf.Clamp(apres / avant, 0.45f, 1.15f) : 1f;
                foreach (var l in p)
                {
                    var ou = Hanche(l); var vers = new Vector3(ou.X * serre, but.Y, z);
                    var parent = PartValidator.RelativeTransform(l.Root.GetParent<Node3D>(), c.BodyPivot);
                    l.Root.Position += parent.Basis.Inverse() * (vers - ou);
                }
                encore = bouge = true;
            }
            if (!encore) break;
        }
        return c.Basse = bouge;
    }

    bool _libre;                 // pattes et corps d'espèces ou de tailles différentes : les règles de ce fichier s'appliquent
    float _flexionMax = 1.7f;    // jusqu'où l'avant-train plonge sans que le ventre touche

    void PrepareExtremes()
    {
        var b = _c.Blueprint; string corps = b.Def(Slots.Corps)?.Animal;
        _libre = _demesure || _c.Legs.Any(l => b.Def(l.Front ? Slots.Avant : Slots.Arriere)?.Animal != corps);
        foreach (var l in _c.Legs) l.Etire = 1f;
    }

    /// <summary>Une bête penchée sur une seule paire de pattes piquerait du ventre en broutant : on mesure où s'arrêter.</summary>
    void BorneFlexion()
    {
        _flexionMax = 1.7f; if (!_libre || _belly.Count == 0) return;
        float tilt = _affale || _feet.Any(f => f.Leg.Front) && _feet.Any(f => !f.Leg.Front) ? 0.26f : 0.55f;
        for (float b = 0f; b <= 1.7f; b += 0.05f)
        {
            var lean = new Basis(Vector3.Right, PosturePitch + tilt * b);
            float monte = RestHeight + (new Basis(Vector3.Right, PosturePitch) * _hips - lean * _hips).Y - 0.20f * b * _legLen;
            if (_belly.Min(p => (lean * p).Y) + monte < 0.03f) { _flexionMax = Mathf.Max(0f, b - 0.05f); return; }
        }
    }

    /// <summary>Tronc long sur une seule paire de pattes : il prend la pente du sol qu'il survole au lieu de la heurter.</summary>
    float PenteVentre(Transform3D xf, bool pair)
    {
        if (!pair || !_libre || _belly.Count < 3) return 0f;
        float z0 = _bodyZ + _belly.Min(p => p.Z), z1 = _bodyZ + _belly.Max(p => p.Z), y0 = xf.Origin.Y; if (z1 - z0 < 0.2f) return 0f;
        // Droite des moindres carrés sur cinq points du sol : une marche seule ne la fait pas basculer d'un coup.
        float num = 0, den = 0, zm = 0.5f * (z0 + z1);
        for (int i = 0; i < 5; i++) { float z = Mathf.Lerp(z0, z1, i / 4f) - zm; num += z * (Ground(xf * new Vector3(0, 0, z + zm), y0).Y - y0); den += z * z; }
        return -Mathf.Clamp(Mathf.Atan(num / den), -0.45f, 0.45f);
    }

    /// <summary>
    /// Patte trop courte dans une bosse : elle s'étire un peu plutôt que de pédaler dans le vide. L'étirement prend quelques images,
    /// comme le reste : un muscle ne saute pas d'une longueur à l'autre.
    /// </summary>
    void Allonge(LegRig leg, float loin, ref float l1, ref float l2)
    {
        float veut = Mathf.Clamp(loin / ((l1 + l2) * 0.95f), 1f, 1.8f);
        leg.Etire = _dt > 0 ? Mathf.MoveToward(leg.Etire, veut, 7f * _dt) : veut;
        leg.Lower.Position = leg.Knee * leg.Etire; leg.Foot.Position = leg.Ankle * leg.Etire;
        l1 *= leg.Etire; l2 *= leg.Etire;
    }

    /// <summary>La posture en une ligne, pour le banc : tangage, hauteur, et pour chaque paire la hanche, la patte et l'écart du pied.</summary>
    public string Bilan() => $"tangage {Mathf.RadToDeg(PosturePitch):0}°, hauteur {RestHeight:0.00}, ventre {(_belly.Count > 0 ? RestHeight + _belly.Min(p => (new Basis(Vector3.Right, PosturePitch) * p).Y) : 9):0.00}, flexion {_flexionMax:0.0}"
        + string.Concat(_feet.Where(f => f.Leg.Left).Select(f => $", {(f.Leg.Front ? "avant" : "arrière")} hanche {RestHip(f.Leg):0.00} patte {f.Leg.RestDrop:0.00} place {f.HomeLocal.X - _hips.X:0.00}/{f.HomeLocal.Z - (PartValidator.RelativeTransform(f.Leg.Root, _c) * f.Leg.Upper.Position).Z:0.00}{(f.Leg.Ecartee ? " écartée" : "")}"))
        + (_affale ? ", affalée" : "") + (_demesure ? ", démesurée" : "") + (_inegal ? ", inégale" : "") + (_c.Basse ? ", attache basse" : "");
}
