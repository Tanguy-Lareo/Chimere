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
    static float Tangage(Vector3 s, Vector3 h, float df, float dh, bool extreme)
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
        if (!extreme) return Mathf.Clamp(pitch, Mathf.DegToRad(-52f), Mathf.DegToRad(38f));
        // Tailles poussées à bout : au-delà d'une vraie pente, c'est la paire trop longue qui s'ouvre ou plie, pas le tronc qui bascule.
        float max = Mathf.DegToRad(pitch > 0 ? 25f : 38f), libre = 0.55f * max, p = Mathf.Abs(pitch);
        return p <= libre ? pitch : Mathf.Sign(pitch) * (libre + (max - libre) * (1f - Mathf.Exp((libre - p) / (max - libre))));
    }

    /// <summary>Le joueur a poussé les tailles : un membre bien plus gros ou plus petit que le corps, ou que nature.</summary>
    static bool Poussees(CreatureBlueprint b)
    {
        var t = new[] { Slots.Corps, Slots.Avant, Slots.Milieu, Slots.Arriere }.Where(b.Parts.ContainsKey).Select(b.ScaleOf).DefaultIfEmpty(1f).ToList();
        return t.Max() > 1.3f * t.Min() || t.Max() > 1.3f || t.Min() < 0.7f;
    }

    /// <summary>Pattes et corps d'espèces différentes, tailles poussées, ou paire que cet animal a d'ordinaire et qu'on lui a ôtée.</summary>
    internal static bool Depareillee(Creature c)
    {
        string corps = c.Blueprint.Def(Slots.Corps)?.Animal;
        bool Manque(string slot) => !c.Blueprint.Parts.ContainsKey(slot) && PartRegistry.All.Any(d => d.Animal == corps && d.AcceptedAnchors.FirstOrDefault() == slot);
        return Poussees(c.Blueprint) || Manque(Slots.Avant) || Manque(Slots.Arriere) || Slots.Membres.Any(s => c.Blueprint.Def(s) is { } d && d.Animal != corps);
    }

    static float Descente(LegRig leg) => Mathf.Max(-leg.RestReach.Y, 0.3f * (leg.Knee.Length() + leg.Ankle.Length())) * leg.Scale * 0.985f;

    /// <summary>
    /// Pattes trop courtes pour le corps qui les porte : plutôt que de pédaler dans le vide sous un gros ventre, elles s'attachent plus
    /// bas sur le flanc, et plus au milieu si le corps remonte à ses bouts. À appeler avant la soudure : la peau se referme là où elles
    /// arrivent. Rend vrai si une paire a bougé.
    /// </summary>
    internal static bool AttacheBas(Creature c)
    {
        if (c.Legs.Count == 0 || !Depareillee(c) || !c.Parts.TryGetValue(Slots.Corps, out var corps)) return false;
        var v = new List<Vector3>();
        foreach (var m in SeamFuser.OwnMeshes(corps)) { var t = PartValidator.RelativeTransform(m, c.BodyPivot); v.AddRange(m.Mesh.GetFaces().Distinct().Select(p => t * p)); }
        if (v.Count == 0) return false;
        foreach (var l in c.Legs) { l.Scale = Mathf.Abs(PartValidator.RelativeTransform(l.Root, c.BodyPivot).Basis.Scale.Y); l.RestDrop = Descente(l); }
        Vector3 Hanche(LegRig l) => PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position;
        var paires = c.Legs.Where(l => !l.Mediane).GroupBy(l => l.Front).Select(g => g.ToList()).ToList(); bool bouge = false, extreme = Depareillee(c);
        float zMin = v.Min(p => p.Z), zMax = v.Max(p => p.Z), pas = 0.09f * (zMax - zMin);
        float Dessous(float z) => v.Where(p => Mathf.Abs(p.Z - z) < pas).Select(p => p.Y).DefaultIfEmpty(float.MaxValue).Min();
        float Large(float z, float y, float e) => v.Where(p => Mathf.Abs(p.Z - z) < pas && Mathf.Abs(p.Y - y) < e).Select(p => Mathf.Abs(p.X)).DefaultIfEmpty(0f).Max();
        for (int tour = 0; tour < 4; tour++)
        {
            var av = paires.FirstOrDefault(p => p[0].Front); var ar = paires.FirstOrDefault(p => !p[0].Front);
            float tang = av != null && ar != null ? Tangage(Hanche(av[0]), Hanche(ar[0]), av[0].RestDrop, ar[0].RestDrop, extreme) : 0f, cos = Mathf.Cos(tang), sin = Mathf.Sin(tang);
            float haut = Mathf.Clamp(0.22f * paires.SelectMany(p => p).Min(l => l.RestDrop), 0.045f, 0.12f) - v.Min(p => p.Y * cos - p.Z * sin); bool encore = false;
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
        _libre = _c.Legs.Count > 0 && (_demesure || Depareillee(_c)); _jeu = 0f; _presse = false;
        foreach (var l in _c.Legs) l.Pli = null;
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
        float veut = Mathf.Clamp(loin / ((l1 + l2) * 0.95f), 1f, !_libre ? 1.15f : leg.Souple ? 2.6f : 1.8f);   // un tentacule s'étire bien plus qu'une patte
        leg.Etire = _dt > 0 ? Mathf.MoveToward(leg.Etire, veut, 7f * _dt) : veut;
        leg.Lower.Position = leg.Knee * leg.Etire; leg.Foot.Position = leg.Ankle * leg.Etire;
        l1 *= leg.Etire; l2 *= leg.Etire;
    }

    /// <summary>Ce qui porte le tronc à cet instant, pour la trace du banc.</summary>
    public string Tronc() => $"tronc {_bodyY:0.000} flexion {_crouch:0.000} vie {_lifeY:0.000} élan {_lunge.X:0.000} jeu {Mathf.Min(_jeu, 9f):0.000} cou {_neckP.X:0.000} lève {_leve:0.000} hoche {_nod.X:0.000} regard {_lookPitch.X:0.000} bouche {MouthAt.Y - _solTete.X:0.000}{(_presse ? " pressé" : "")}";
    float _leve;   // de combien l'encolure s'est relevée pour passer le sol

    /// <summary>La posture en une ligne, pour le banc : tangage, hauteur, et pour chaque paire la hanche, la patte et l'écart du pied.</summary>
    public string Bilan() => $"tangage {Mathf.RadToDeg(PosturePitch):0}°, hauteur {RestHeight:0.00}, ventre {(_belly.Count > 0 ? RestHeight + _belly.Min(p => (new Basis(Vector3.Right, PosturePitch) * p).Y) : 9):0.00}, flexion {_flexionMax:0.0}, cou {_couMax:0.0}"
        + string.Concat(_feet.Where(f => f.Leg.Left).Select(f => $", {(f.Leg.Front ? "avant" : "arrière")} hanche {RestHip(f.Leg):0.00} patte {f.Leg.RestDrop:0.00} place {f.HomeLocal.X - _hips.X:0.00}/{f.HomeLocal.Z - (PartValidator.RelativeTransform(f.Leg.Root, _c) * f.Leg.Upper.Position).Z:0.00}{(f.Leg.Ecartee ? " écartée" : "")}"))
        + (_affale ? ", affalée" : "") + (_demesure ? ", démesurée" : "") + (_inegal ? ", inégale" : "") + (_c.Basse ? ", attache basse" : "");

    float _jeu; bool _presse;    // place libre sous le ventre (m) ; il va toucher, il faut monter vite

    /// <summary>Dessous du tronc : par tranche, le point le plus bas à plat et ceux qui le deviennent quand elle penche d'un côté ou de l'autre.</summary>
    IEnumerable<string> VentreLarge(Node3D corps, Transform3D rot)
    {
        var bas = new Dictionary<(int, int), (float y, Vector3 p)>();
        foreach (var m in SeamFuser.OwnMeshes(corps))
        {
            var t = PartValidator.RelativeTransform(m, _c.BodyPivot); int fait = 0;
            var f = m.Mesh.GetFaces(); yield return "marche, sommets";
            foreach (var v in f)
            {
                var p = t * v; var q = rot * p; int tranche = Mathf.RoundToInt(q.Z * 7f);
                for (int c = -1; c <= 1; c++) { float y = q.Y + 0.15f * c * q.X; if (!bas.TryGetValue((tranche, c), out var b) || y < b.y) bas[(tranche, c)] = (y, p); }
                if (++fait % 3000 == 0) yield return "marche, ventre large";
            }
            yield return "marche, ventre large";
        }
        _belly.AddRange(bas.Values.Select(b => b.p).Distinct());
    }

    /// <summary>
    /// De combien le tronc doit monter pour que son ventre passe le relief. Il voit venir une marche un tiers de seconde plus tôt et
    /// s'élève en douceur ; il ne se presse que s'il va vraiment toucher.
    /// </summary>
    float VentreDevant(Transform3D xf, float hauteur, float bowed, float dip, float speed)
    {
        float marge = Mathf.Min(0.07f, 0.3f * _legLen), oy = xf.Origin.Y;
        var lean = new Basis(Vector3.Back, _roll + _lifeRoll) * new Basis(Vector3.Right, _pitch + _lifePitch + bowed);
        var tilt = new Basis(Vector3.Right, PosturePitch) * _hips - lean * _hips + new Vector3(0, Mathf.Min(0f, _lifeY) - dip, _bodyZ + _lunge.X);
        float loin = Mathf.Clamp(0.32f * speed, 0f, 1.1f), vient = 0f; _jeu = float.MaxValue;
        float monte = Mathf.Clamp(Velocity.Y / Mathf.Max(0.3f, speed), 0f, 0.5f);   // une côte déjà prise n'est pas une marche
        // Le relief se lit une fois, le long de l'axe : une douzaine de sondes, quel que soit le nombre de points du ventre.
        float z0 = float.MaxValue, z1 = float.MinValue; foreach (var b in _belly) { float z = (lean * b).Z + tilt.Z; z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); }
        const int n = 12; float pas = Mathf.Max(0.02f, (z1 + loin - z0) / (n - 1)); System.Span<float> sol = stackalloc float[n];
        for (int i = 0; i < n; i++) sol[i] = Ground(xf * new Vector3(0, 0, z0 + pas * i), oy).Y - oy;
        foreach (var b in _belly)
        {
            var p = lean * b + tilt; float y = hauteur + p.Y - marge; int i = Mathf.Clamp((int)((p.Z - z0) / pas), 0, n - 2);
            _jeu = Mathf.Min(_jeu, y - Mathf.Max(sol[i], sol[i + 1]));
            for (int k = Mathf.Min(n - 1, i + 1 + (int)(loin / pas)); k > i + 1; k--) vient = Mathf.Max(vient, sol[k] - y - monte * (z0 + pas * k - p.Z));
        }
        float ras = Mathf.Min(Mathf.Max(vient, -_jeu), 0.6f);
        _presse = _bodyY - Mathf.Max(0f, _crouch) < hauteur - _jeu - 0.6f * marge;   // la hauteur affichée est déjà en dessous de ce qu'il faut
        return ras;
    }

    /// <summary>Raideur avec laquelle le tronc rejoint sa hauteur : une grande bête est plus lente, et seule l'urgence la presse.</summary>
    float Reprise(float ecart)
    {
        float lourd = Mathf.Clamp(Mathf.Sqrt(0.8f / Mathf.Max(0.1f, _legLen)), 0.55f, 1f), base_ = _feet.Count > 2 ? 12f : 9f;
        return _presse && ecart < 0f ? 45f : lourd * (ecart >= 0f || _jeu >= 0f ? base_ : 20f);
    }

    Spring _douce;

    /// <summary>Vitesse de la bouche dans le monde : au bout d'un long cou, un virage l'emmène de côté bien plus vite que le corps.</summary>
    Vector3 ElanBouche(Transform3D xf) => _libre ? Velocity + _turn.X * Vector3.Up.Cross(xf.Basis * MouthAt) : Velocity;

    /// <summary>
    /// Hanche → cheville, quand la patte est déjà repliée à fond et que le corps passe au-dessus du pied : le pied glisse vers
    /// l'extérieur à la même hauteur au lieu de s'enfoncer.
    /// </summary>
    static Vector3 Replie(LegRig leg, Vector3 d)
    {
        float min = 0.77f * Folded(leg) * leg.Etire, plat = new Vector2(d.X, d.Z).Length();
        if (d.Length() >= min || Mathf.Abs(d.Y) >= min || plat < 0.12f * min) return d;
        float k = Mathf.Sqrt(min * min - d.Y * d.Y) / plat;
        return new Vector3(d.X * k, d.Y, d.Z * k);
    }

    /// <summary>
    /// Hauteur sous laquelle la bouche ne descend pas. En marche, une bête aux tailles poussées s'en approche en douceur au lieu de buter
    /// dessus, et son encolure ne se dresse jamais tout à fait à la verticale : elle basculerait en arrière d'un coup.
    /// </summary>
    float Effleure(float sol, float dt, out float haut)
    {
        haut = _libre ? 0.85f : 1f; if (!_libre) return sol;
        if (!Striking && _reachHold <= 0) sol += 0.006f * (1f + Mathf.Sin(_breath));   // une tête trop lourde repose presque au sol : le souffle la soulève encore
        float m = Mathf.Max(0f, _douce.Step(Striking || _reachHold > 0 || Velocity.Length() < 0.3f ? 0f : 0.09f, 8f, dt)), x = MouthAt.Y - sol;
        return m < 0.004f || x > 5f * m ? sol : sol + (x < -8f * m ? 0f : m * Mathf.Log(1f + Mathf.Exp(x / m)));
    }

    /// <summary>Un grand tronc bascule plus lentement : au bout d'un long corps, la tête partirait comme un fouet.</summary>
    float Bascule() => !_libre || _c.Head == null ? 1f
        : Mathf.Clamp(Mathf.Sqrt(1.1f / Mathf.Max(0.1f, PartValidator.RelativeTransform(_c.Head, _c.BodyPivot).Origin.DistanceTo(_hips))), 0.6f, 1f);

    /// <summary>Des bras perdus sous une tête énorme ne frappent rien : la gueule arrive bien avant eux, c'est elle l'arme.</summary>
    bool PorteAssez(LegRig a)
    {
        if (!_libre || _c.Head == null) return true;
        var o = PartValidator.RelativeTransform(a.Upper, _c.BodyPivot).Origin;
        return PartValidator.RelativeTransform(a.Tip, _c.BodyPivot).Origin.DistanceTo(o) > 0.7f * (_mouthBind.Z - PartValidator.RelativeTransform(a.Upper, _c).Origin.Z);
    }

    /// <summary>Longueur de l'élan quand elle attaque : celle des pattes, mais telles qu'elles se tiennent, ouvertes ou pliées.</summary>
    float Elan() => !_libre || _feet.Count == 0 ? Mathf.Max(_serpent ? 0.45f * _fileL : _legLen, 0.32f * _c.Living.BackLength)
        : Mathf.Max(0.28f, Mathf.Min(Mathf.Max(_legLen, 0.32f * _c.Living.BackLength), 0.95f * _feet.Average(f => RestHip(f.Leg))));

    /// <summary>Patte trop longue pour la place qui reste, pliée à fond ou pas assez vite : elle se tasse d'un quart au plus, plutôt que d'enfoncer le pied.</summary>
    static void Tasse(LegRig leg, float veut, ref float dist, ref float l1, ref float l2)
    {
        veut += 0.02f * leg.Length; if (dist <= veut) return;   // quelques millimètres ne méritent pas qu'on y touche
        float k = Mathf.Max(0.75f, veut / dist), e = leg.Etire * k; l1 *= k; l2 *= k; dist *= k;
        leg.Lower.Position = leg.Knee * e; leg.Foot.Position = leg.Ankle * e;   // leg.Etire reste tel quel : le tassement ne dure qu'une image, sinon le pied manque le sol en se posant
    }

    bool _greffe;   // un pied d'un autre animal au bout d'une patte : elle n'a plus tout à fait la longueur qu'il faut, elle s'étire un peu
    void PrepareGreffe()
    {
        _greffe = !_six && _c.Blueprint is { } bp && Slots.Membres.Any(s => bp.Def(s) is { } patte && bp.Def("pied_" + s) is { Model: not null } pied && pied.Animal != patte.Animal);
    }

    /// <summary>Le nez d'une marche se franchit en montant d'abord : le pied grimpe contre elle, sans sauter plus haut que la patte ne sait se plier.</summary>
    Vector3 Contremarche(FootState f, Vector3 p, float dt, float haut)
    {
        float max = 15f * dt * f.Leg.Length; if (p.Y - f.Pos.Y <= max || f.Under - f.Pos.Y <= max) return p;
        if (f.Under - Ground(f.Pos, haut).Y < 0.8f * new Vector2(p.X - f.Pos.X, p.Z - f.Pos.Z).Length()) return p;   // une pente, si raide soit-elle, n'est pas une marche
        f.T = Mathf.Min(f.T, 0.98f);   // il finit de monter avant de se poser
        return new Vector3(f.Pos.X, f.Pos.Y + max, f.Pos.Z);
    }

    /// <summary>De combien la hanche sera trop basse quand le pied levé passera dessous, dans les quelques images qui viennent.</summary>
    float Serre(FootState f, Transform3D xf, Transform3D inv)
    {
        float pire = float.MinValue;
        for (int i = 1; i <= 3; i++)
        {
            float d = 0.025f * i, t = Mathf.Min(1f, f.T + d / f.Duration), e = t * t * (3 - 2 * t);
            var p = f.From.Lerp(f.To, e); p.Y = Mathf.Max(p.Y, Ground(p, xf.Origin.Y).Y);
            pire = Mathf.Max(pire, Squash(f, inv * (p - f.HomeVel * d)));   // la bête aussi aura avancé
        }
        return pire;
    }

    /// <summary>Sur deux pattes, au pas, on ne lève pas un pied tant que l'autre n'est pas presque posé.</summary>
    bool AttendLAutre(FootState f, float run) => _feet.Count <= 2 && run < 0.05f && _feet.Any(o => o != f && o.Stepping && o.T < 0.85f);

    /// <summary>Le genou ne tourne pas plus vite qu'un muscle : mieux vaut un pied en retard d'une image qu'une patte qui claque.</summary>
    Quaternion Retient(LegRig leg, Basis pli)
    {
        var q = pli.GetRotationQuaternion();
        if (_dt > 0 && leg.Pli is { } avant && avant.AngleTo(q) is var a)
        {
            float max = 37f * _dt * Mathf.Clamp(Mathf.Sqrt(0.6f / Mathf.Max(0.05f, Mathf.Max(leg.Length, _legLen))), 1f, 1.4f);   // une patte naine sous une grande bête bat au rythme de la bête
            if (a > max) q = avant.Slerp(q, max / a);
        }
        leg.Pli = _dt > 0 ? q : null;
        return q;
    }

    // ------------------------------------------------------------------ assemblage

    static List<Vector3> Points(Creature c, Node3D piece)
    {
        var l = new List<Vector3>();
        foreach (var m in SeamFuser.OwnMeshes(piece)) { var t = PartValidator.RelativeTransform(m, c.BodyPivot); l.AddRange(m.Mesh.GetFaces().Distinct().Select(v => t * v)); }
        return l;
    }

    /// <summary>Distance le long d'un rayon jusqu'au triangle, ou -1.</summary>
    static float Perce(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 e1 = b - a, e2 = c - a, h = d.Cross(e2); float det = e1.Dot(h); if (Mathf.Abs(det) < 1e-9f) return -1f;
        var s = o - a; float u = s.Dot(h) / det; if (u < 0 || u > 1) return -1f;
        var q = s.Cross(e1); float v = d.Dot(q) / det; return v < 0 || u + v > 1 ? -1f : e2.Dot(q) / det;
    }

    /// <summary>
    /// Épaules géantes, ou petite tête sur un corps énorme : le cou, planté dans la masse, s'y noierait avec la tête. Il avance le long de
    /// son axe jusqu'à sortir des bras comme il sortait du poitrail, et assez pour que la tête se voie.
    /// </summary>
    internal static void SortLeCou(Creature c)
    {
        var b = c.Blueprint; float corpsT = b.ScaleOf(Slots.Corps);
        var cou = c.Neck ?? c.Head; if (cou == null || !c.Parts.TryGetValue(Slots.Corps, out var corps)) return;
        if (!Depareillee(c) && Mathf.Min(b.ScaleOf(Slots.Tete), c.Neck == null ? 9f : b.ScaleOf(Slots.Cou)) > 0.75f * corpsT) return;
        // Tête d'un seul tenant avec sa carapace (homard) : des bras de taille ordinaire ne la poussent pas dehors.
        if (c.Neck == null && b.Def(Slots.Tete)?.Animal == b.Def(Slots.Corps)?.Animal && Mathf.Max(b.ScaleOf(Slots.Avant), corpsT) < 1.3f * b.ScaleOf(Slots.Tete)) return;
        var racine = PartValidator.RelativeTransform(cou, c.BodyPivot).Origin; var pts = Points(c, cou); if (pts.Count == 0) return;
        var vers = c.Neck != null && c.Head != null ? PartValidator.RelativeTransform(c.Head, c.BodyPivot).Origin - racine : pts.Aggregate(Vector3.Zero, (x, y) => x + y) / pts.Count - racine;
        if (vers.LengthSquared() < 1e-5f) return; float longueur = vers.Length(); vers /= longueur;
        // Rayon du cou à sa sortie, puis jusqu'où corps et bras montent dans ce tube.
        float R(Vector3 p) { var d = p - racine; return (d - vers * d.Dot(vers)).Length(); }
        var tour = pts.Where(p => (p - racine).Dot(vers) is var s && s > 0 && s < 0.6f * longueur).Select(R).OrderBy(r => r).ToList(); if (tour.Count == 0) return;
        float rayon = 0.6f * tour[tour.Count * 3 / 4]; var cote = vers.Cross(Vector3.Right).Normalized();
        var rayons = new[] { Vector3.Zero, Vector3.Right * rayon, Vector3.Left * rayon, cote * rayon, -cote * rayon };
        float Monte(Node3D piece, Transform3D pose)
        {
            float loin = 0;
            foreach (var m in SeamFuser.OwnMeshes(piece))
            {
                var t = pose * PartValidator.RelativeTransform(m, c.BodyPivot); var f = m.Mesh.GetFaces().Select(v => t * v).ToArray();
                for (int i = 0; i + 2 < f.Length; i += 3) foreach (var r in rayons) loin = Mathf.Max(loin, Perce(racine + r, vers, f[i], f[i + 1], f[i + 2]));
            }
            return loin;
        }
        float poitrail = Monte(corps, Transform3D.Identity), bras = 0f; bool geants = b.ScaleOf(Slots.Avant) >= 1.3f * corpsT;
        foreach (var l in c.Legs.Concat(c.Arms).Where(l => l.Front && !l.Souple))
        {
            // Un bras géant se tient genou haut : on le compte aussi dans cette pose, tourné vers l'avant autour de l'épaule.
            var h = PartValidator.RelativeTransform(l.Upper, c.BodyPivot).Origin;
            foreach (float a in geants && c.Legs.Contains(l) ? new[] { 0f, -0.7f, -1.4f } : new[] { 0f }) { var tourne = new Basis(Vector3.Right, a); bras = Mathf.Max(bras, Monte(l.Upper, new Transform3D(tourne, h - tourne * h))); }
        }
        float sort = Mathf.Max(bras - poitrail, Mathf.Max(bras, poitrail) - 0.35f * longueur);
        // Sans cou, la nuque reste dans le tronc : poussée au-delà d'une carapace, la tête ne tiendrait que par un fil. Seul un corps que sa tête coiffe (poulpe) l'enveloppe et doit la laisser sortir.
        if (c.Neck == null && !geants && CreatureAssembler.Pendant(PartRegistry.Get($"{b.Def(Slots.Corps)?.Animal}_{Slots.Tete}")) <= 0) sort = Mathf.Min(sort, 0.4f * longueur);
        if (sort < 0.03f) return;
        cou.Position += PartValidator.RelativeTransform(cou.GetParent<Node3D>(), c.BodyPivot).Basis.Inverse() * (vers * Mathf.Min(sort, 3f * longueur));
    }

    /// <summary>
    /// Avant la soudure : deux mains ou deux cuisses géantes qui se croisent sous la bête seraient fondues en une seule chair. Les membres s'ouvrent, comme
    /// un mannequin, jusqu'à ne plus se toucher ; la marche les ramène ensuite à leur place.
    /// </summary>
    internal static void Ecarquille(Creature c)
    {
        if (!Depareillee(c)) return;
        var paires = c.Legs.Concat(c.Arms).Where(l => !l.Souple).GroupBy(l => l.Rang).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
        Aabb Boite(Node3D n) { Aabb? b = null; foreach (var p in SeamFuser.OwnMeshes(n).SelectMany(m => { var t = PartValidator.RelativeTransform(m, c.BodyPivot); return m.Mesh.GetFaces().Select(v => t * v); })) b = b?.Expand(p) ?? new Aabb(p, Vector3.Zero); return b ?? new Aabb(); }
        Aabb Bas(LegRig l) { var b = Boite(l.Lower); foreach (var pied in l.Foot.GetChildren().OfType<Node3D>().Where(n => n.HasMeta("part_id"))) b = b.Merge(Boite(pied)); return b; }
        void Tourne(List<LegRig> p, Vector3 axe, float a) { foreach (var l in p) l.Upper.Basis = new Basis(axe, a) * l.Upper.Basis; }
        const float pas = 0.09f;
        foreach (var p in paires)
        {
            if (p.FirstOrDefault(l => l.Left) is not { } g || p.Count < 2) continue;
            for (int i = 0; i < 9 && Bas(g).Merge(Boite(g.Upper)).Position.X < 0.015f; i++) Tourne(p, Vector3.Back, pas);
        }
        // Et l'une derrière l'autre : l'avant s'ouvre vers l'avant, l'arrière vers l'arrière, le milieu ne bouge pas.
        foreach (var (av, ar) in paires.Zip(paires.Skip(1)))
            for (int i = 0; i < 6 && Bas(av[0]).Grow(0.01f).Intersects(Bas(ar[0])); i++)
            {
                if (av[0].Rang == 0) Tourne(av, Vector3.Right, -pas);
                if (ar[0].Rang == 2) Tourne(ar, Vector3.Right, pas);
            }
    }

    float _couMax = 1.75f;   // jusqu'où l'encolure plonge sans que la gueule entre dans le poitrail

    IEnumerable<string> BorneCou()
    {
        _couMax = 1.75f; if (!_libre || _c.Head == null || !_c.Parts.TryGetValue(Slots.Corps, out var corps)) yield break;
        var pose = new Transform3D(new Basis(Vector3.Right, PosturePitch), new Vector3(0, RestHeight, _bodyZ)); var pts = Points(_c, corps).Select(p => pose * p).ToList();
        yield return "marche, cou";
        if (pts.Count == 0) yield break; float bande = Mathf.Max(0.05f, 0.12f * (pts.Max(p => p.Y) - pts.Min(p => p.Y)));
        // Dedans : du corps devant la gueule, et du corps au-dessous d'elle.
        bool Dedans(Vector3 m) => pts.Any(p => Mathf.Abs(p.Y - m.Y) < bande && p.Z > m.Z - 0.02f) && pts.Any(p => Mathf.Abs(p.Z - m.Z) < bande && p.Y < m.Y);
        _c.BodyPivot.Transform = pose;
        for (float a = 0f; a <= 1.75f; a += 0.1f)
        {
            PoseHead(PosturePitch, a, 0, 0);
            if (Dedans(MouthPoint())) { _couMax = a < 0.3f ? 1.75f : a - 0.1f; break; }
            yield return "marche, cou";
        }
        PoseHead(PosturePitch, 0, 0, 0); yield return "marche, cou";
    }

    float _grosseTete;   // de combien l'encolure porte plus haut une tête démesurée (radians)

    /// <summary>Tête bien plus grosse que son corps : l'encolure se redresse juste assez pour qu'elle ne traîne pas au sol, sans la faire regarder le ciel.</summary>
    void PorteHaut()
    {
        _grosseTete = 0f; var b = _c.Blueprint;
        if (_c.Legs.Count == 0 || _c.Neck == null || _c.Head == null || b.ScaleOf(Slots.Tete) < 1.3f * Mathf.Min(1f, b.ScaleOf(Slots.Corps))) return;
        var pts = SeamFuser.OwnMeshes(_c.Head).Concat(_c.Parts.TryGetValue(Slots.Bouche, out var gueule) ? SeamFuser.OwnMeshes(gueule) : System.Array.Empty<MeshInstance3D>()).SelectMany(m => { var t = PartValidator.RelativeTransform(m, _c.Head); return m.Mesh.GetFaces().Distinct().Select(v => t * v); }).ToList();
        if (pts.Count == 0) return;
        _c.BodyPivot.Transform = new Transform3D(new Basis(Vector3.Right, PosturePitch), new Vector3(0, RestHeight, _bodyZ));
        float marge = Mathf.Clamp(0.14f * (pts.Max(p => p.Y) - pts.Min(p => p.Y)) * PartValidator.RelativeTransform(_c.Head, _c).Basis.Scale.Y, 0.05f, 0.16f);   // plus la tête est grosse, plus le menton doit passer haut pour qu'on voie du jour dessous
        float mieux = float.MinValue, garde = 0f;
        for (float a = 0f; a <= 0.81f; a += 0.1f)
        {
            _grosseTete = a; PoseHead(PosturePitch, 0, 0, 0);
            var t = PartValidator.RelativeTransform(_c.Head, _c); float bas = pts.Min(p => (t * p).Y);
            if (bas > mieux + 0.01f) { mieux = bas; garde = a; }
            if (bas > marge) break;
        }
        _grosseTete = garde; PoseHead(PosturePitch, 0, 0, 0);
    }
}
