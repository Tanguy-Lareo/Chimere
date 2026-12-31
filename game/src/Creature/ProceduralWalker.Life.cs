using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Façon d'attaquer, choisie d'après les pièces portées.</summary>
public enum AttackKind { Morsure, Cornes, Griffes, Patte }

/// <summary>Ce que la bouche fait au point visé.</summary>
public enum MouthUse { Saisir, Brouter, Boire, Flairer, Filtrer }

/// <summary>
/// Le vivant par-dessus la marche : bassin et épaules menés par la place réelle des pattes, tête qui reste
/// stable, respiration, regards, queue qui traîne, et les gestes (manger, boire, attaquer). Chaque grandeur
/// passe par un ressort amorti : elle a de l'inertie et n'est jamais discontinue.
/// </summary>
public partial class ProceduralWalker
{
    /// <summary>Ressort à amortissement critique, stable quel que soit le pas de temps.</summary>
    internal struct Spring
    {
        public float X, V;
        public float Step(float target, float omega, float dt)
        {
            float f = 1f + 2f * dt * omega, oo = omega * omega, det = 1f / (f + dt * dt * oo);
            float x = (f * X + dt * V + dt * dt * oo * target) * det;
            V = (V + dt * oo * (target - X)) * det;
            return X = x;
        }
    }

    Spring _hipYaw, _chestYaw, _hipRoll, _chestRoll, _sway, _flex, _rock, _turn, _surge, _nod, _dip;
    Spring _lookYaw, _lookPitch, _neckP, _headP, _aimYaw, _bowS, _lunge, _jaw, _stand;
    readonly Spring[] _tail = new Spring[4];
    float _lifeYaw, _lifeRoll, _lifePitch, _lifeX, _lifeY, _breath, _effort, _lastCap, _lastSpeed, _lastBodyY, _fall;
    bool _capKnown, _wasAirborne;
    float _legLen = 0.5f, _elong = 1f;
    readonly RandomNumberGenerator _rng = new();

    // Repos : regard et appui changent de temps en temps.
    float _lookT, _lookGoalYaw, _lookGoalPitch, _standT, _standGoal, _earT = 2f, _earPulse = 1f;
    int _earSide;
    readonly List<(Node3D node, Basis rest, bool left)> _ears = new();

    // Gestes.
    Vector3 _mouthLocal;            // bout de la bouche, repère de la tête
    Vector3 _reachAt; MouthUse _reachUse; float _reachHold, _reachTime, _goalN, _goalH, _bow, _chew;
    float _strikeT = -1f; Vector3? _strikeAt; bool _strikeDone; int _strikeArm;
    internal const float Windup = 0.20f, Impact = 0.33f, StrikeEnd = 0.72f;

    /// <summary>Distance du centre du corps à la proie quand le coup porte (bouche tendue, élan du corps compris).</summary>
    public float StrikeReach => Attack == AttackKind.Patte ? AllongePatte : Mathf.Max(Mathf.Max(0.35f, AllongeBras), _mouthBind.Z + (Attack == AttackKind.Griffes ? -0.1f : 0.12f) * _legLen + (_c.Living.Sinueux is { } s ? 0.5f * (s.Longueur - s.Corde) : 0f));
    /// <summary>La gueule tient quelque chose : elle reste refermée dessus, tête un peu basse.</summary>
    public bool Holding;

    /// <summary>La bouche touche ce que la créature veut manger ou boire.</summary>
    public bool MouthThere { get; private set; }
    public bool Striking => _strikeT >= 0f;
    /// <summary>Ce que fait la bouche posée sur son but ; rien si elle n'y est pas.</summary>
    public MouthUse? Bouche => MouthThere && _reachHold > 0 ? _reachUse : null;
    /// <summary>Instant où le coup porte.</summary>
    public event Action StrikeLands;
    public AttackKind Attack { get => _arme == AttackKind.Patte && (Swimming || Airborne) ? AttackKind.Morsure : _arme; private set => _arme = value; }

    /// <summary>Bout de la bouche, en coordonnées monde.</summary>
    public Vector3 Mouth => _c.GlobalTransform * MouthPoint();
    Vector3 MouthPoint() => _c.Head == null ? new Vector3(0, RestHeight, 0.3f) : PartValidator.RelativeTransform(_c.Head, _c) * _mouthLocal;

    /// <summary>Porte la bouche vers un point (monde). À rappeler tant que le geste dure.</summary>
    public void Reach(Vector3 at, MouthUse use) { if (_reachHold <= 0) _reachTime = 0; _reachAt = at; _reachUse = use; _reachHold = 0.12f; }

    /// <summary>Point du sol (ou de l'eau) que la créature broute sans effort, devant elle.</summary>
    public Vector3 GrazePoint(float? level = null)
    {
        var neck = _c.Neck ?? _c.Head;
        var xf = _c.GlobalTransform;
        if (neck == null) return xf * new Vector3(0, 0, 0.5f);
        var at = _c.Living.OnBody(_neckBind);
        float reach = (_mouthBind - _neckBind).Length() + (_c.Living.Sinueux is { } s ? 0.92f * (s.Longueur - s.Corde) : 0f), drop = Mathf.Max(0f, at.Y - 0.02f);
        float z = at.Z + Mathf.Max(0.38f * reach, reach > drop ? 0.97f * Mathf.Sqrt(reach * reach - drop * drop) : 0f);
        var p = xf * new Vector3(0, 0, z);
        p.Y = level ?? Ground(p, xf.Origin.Y).Y;
        return p;
    }
    Vector3 _neckBind, _mouthBind;

    /// <summary>Mâche pendant quelques secondes, tête relevée.</summary>
    public void Chew(float seconds) => _chew = seconds;

    /// <summary>Corrige le point visé pendant l'élan : la proie bouge.</summary>
    public void Aim(Vector3 at) { if (Striking && !_strikeDone) _strikeAt = at; }

    /// <summary>Attaque ; « at » : point visé (monde), sinon droit devant.</summary>
    public bool Strike(Vector3? at)
    {
        if (Striking) return false;
        _strikeT = 0; _strikeAt = at; _strikeDone = false; _strikeArm++; _reachHold = 0; _chew = 0; ArmePatte();
        return true;
    }

    IEnumerable<string> SetupLife()
    {
        var c = _c;
        _legLen = c.Legs.Count > 0 ? Mathf.Max(0.12f, c.Legs.Average(l => l.RestDrop)) : 0.4f;
        // Corps long sur pattes courtes : il ondule davantage (crocodile).
        _sinue = c.Parts.TryGetValue(Slots.Corps, out var tronc) && tronc.FindChild("Sinue", true, false) != null;
        _elong = Mathf.Clamp(c.Living.BackLength / _legLen, 0.6f, 2.6f);
        _rng.Seed = (ulong)(c.Blueprint.Parts.Count * 7919 + (int)(_legLen * 1000));
        _time = _rng.Randf() * 5f; _lookT = 1.2f; _standT = 2f;

        // Bout de la bouche : l'avant des maillages de la bouche, un peu au-dessus du menton.
        if (c.Head != null)
        {
            var head = PartValidator.RelativeTransform(c.Head, c);
            _neckBind = PartValidator.RelativeTransform(c.Neck ?? c.Head, c).Origin;
            var pts = new List<Vector3>();
            if (c.Parts.TryGetValue(Slots.Bouche, out var mouth))
                foreach (var m in SeamFuser.OwnMeshes(mouth))
                {
                    var xf = PartValidator.RelativeTransform(m, c.Head);
                    pts.AddRange(m.Mesh.GetFaces().Select(v => xf * v));
                }
            if (pts.Count == 0) pts.Add(new Vector3(0, 0, 0.3f));
            float zMax = pts.Max(p => p.Z), zMin = pts.Min(p => p.Z);
            var tip = pts.Where(p => p.Z >= zMax - 0.22f * (zMax - zMin)).ToList();
            _mouthLocal = new Vector3(0, Mathf.Lerp(tip.Min(p => p.Y), tip.Max(p => p.Y), 0.2f), zMax - 0.04f * (zMax - zMin));
            _mouthBind = head * _mouthLocal;
        }
        yield return "marche, bouche";
        _ears.Clear();
        bool horns = false; var cornes = new HashSet<string>(); _estoc = 0f;
        foreach (var (key, node) in c.Parts)
        {
            string slot = key.EndsWith("_R") ? key[..^2] : key;
            if (Slots.Base(slot) != Slots.Oreilles || c.Blueprint.Def(slot) is not { } def) continue;
            if (def.Category == "corne") { if (Inerte(node)) continue; if (c.Blueprint.HostOf(slot) is null or Slots.Tete or Slots.Bouche) { horns = true; cornes.Add(def.Animal); _estoc = Mathf.Max(_estoc, Lance(node)); } }
            else _ears.Add((node, node.Basis, !key.EndsWith("_R")));
        }
        // Une bête de proie cornue (dragon) mord d'abord ; ses cornes ne servent d'arme que sur une autre gueule.
        if (horns && c.Blueprint.Def(Slots.Bouche) is { } gueule && gueule.Diet.Contains("proie")) horns = cornes.Any(a => a != gueule.Animal);
        Attack = horns ? AttackKind.Cornes : c.Arms.Any(a => a.Front && !a.Souple && (!a.Replie || Direct(a)) && PorteAssez(a)) ? AttackKind.Griffes : FrappeDuPied() ? AttackKind.Patte : AttackKind.Morsure;
        yield return "marche, armes";
        foreach (var f in _feet) f.Toe = ToeLength(f.Leg);
        yield return "marche, orteils";
        PreparePinces(); yield return "marche, pinces";
        MesureDessous(); yield return "marche, dessous";
    }

    float _estoc;   // 1 : ses cornes sont des lances couchées vers l'avant, comme la dent du narval

    /// <summary>De 0 à 1 : combien une corne, telle qu'elle est plantée, pointe déjà droit devant.</summary>
    float Lance(Node3D corne)
    {
        var bout = SeamFuser.OwnMeshes(corne).SelectMany(m => { var xf = PartValidator.RelativeTransform(m, corne); return m.Mesh.GetFaces().Select(v => xf * v); }).DefaultIfEmpty().MaxBy(v => v.LengthSquared());
        var d = PartValidator.RelativeTransform(corne, _c).Basis * bout; return d.LengthSquared() < 1e-6f ? 0f : Mathf.SmoothStep(0.80f, 0.96f, d.Normalized().Z);
    }

    /// <summary>Du point d'appui au bout de l'orteil ou de la pince (unités du modèle).</summary>
    static float ToeLength(LegRig leg)
    {
        float z = 0;
        foreach (var piece in leg.Foot.GetChildren().OfType<Node3D>().Where(n => n.HasMeta("part_id")))
            foreach (var m in SeamFuser.OwnMeshes(piece))
            {
                var xf = PartValidator.RelativeTransform(m, leg.Foot);
                foreach (var v in m.Mesh.GetFaces()) { var p = xf * v; if (p.Y < leg.TipOffset.Y + 0.05f) z = Mathf.Max(z, p.Z - leg.TipOffset.Z); }
            }
        return Mathf.Clamp(z, 0f, 0.16f);
    }

    // ------------------------------------------------------------------ corps

    /// <summary>Mouvements du tronc qui suivent les pattes. À appeler après la mise à jour des pas.</summary>
    void UpdateLife(Transform3D xf, float dt, float speed)
    {
        var inv = xf.AffineInverse();
        bool afoot = !Swimming && !Airborne && _feet.Count > 0;
        // Écart gauche-droite et avant-arrière des pieds, et levers, pour chaque paire.
        float zf = 0, zh = 0, rf = 0, rh = 0, meanF = 0, meanH = 0, upF = 0, upH = 0, side = 0; int nf = 0, nh = 0;
        foreach (var f in _feet)
        {
            var d = inv * f.Pos - f.Place;
            float s = f.Leg.Left ? 1f : -1f, up = f.Stepping ? Mathf.Sin(Mathf.Clamp(f.T, 0, 1) * Mathf.Pi) : 0f;
            f.Ahead = Mathf.Clamp(d.Z / _legLen, -0.8f, 0.8f);
            if (f.Leg.Front) { zf += s * f.Ahead; rf += s * up; meanF += f.Ahead; upF += up; nf++; }
            else if (f.Leg.Hind) { zh += s * f.Ahead; rh += s * up; meanH += f.Ahead; upH += up; nh++; }
            side += up * f.HomeLocal.X;
        }
        if (nf > 0) { meanF /= nf; upF /= nf; }
        if (nh > 0) { meanH /= nh; upH /= nh; }
        float k = 0.10f + 0.10f * (_elong - 0.6f), kr = 0.055f / Mathf.Max(1f, _elong);
        float hipY = -k * zh, chestY = -k * zf, hipR = -kr * rh, chestR = -kr * rf;
        bool two = nf == 0 || nh == 0;
        // Bipède : l'autre bout du tronc tourne à contretemps, comme les épaules d'un marcheur.
        if (nf == 0) { chestY = -0.8f * hipY; chestR = -0.5f * hipR; }
        else if (nh == 0) { hipY = -0.8f * chestY; hipR = -0.5f * chestR; }
        float flex = 0, rock = 0;
        if (afoot && !two)
        {
            flex = 0.42f * _gallop * (meanH - meanF);        // pattes rassemblées : le dos s'arrondit
            rock = -0.13f * _gallop * (upF - upH);           // avant levé : le poitrail monte
        }
        if (Grappe) { hipY *= 0.15f; chestY *= 0.15f; hipR *= 0.15f; chestR *= 0.15f; side *= 0.15f; }   // huit appuis : le tronc glisse, il ne se dandine pas
        if (Swimming) { float a = (_plate ? 0.02f : 0.05f + 0.03f * _ardeur * _caudale) * _elong * _elong, w = Mathf.Sin(_swimPhase * 0.9f); hipY = -a * w; chestY = a * w * 0.7f; hipR = chestR = 0; }
        else if (!afoot) hipY = chestY = hipR = chestR = 0;
        // Échine de lézard : au repos elle garde une courbe, que la marche défait et refait d'un pas sur l'autre.
        if (_sinue && afoot) { float pose = 0.19f * Mathf.Clamp(1f - speed * 1.4f, 0f, 1f) * (1f - 0.4f * _posture); hipY = 1.7f * hipY - pose; chestY = 1.7f * chestY + pose; }

        float cap = Mathf.Atan2(xf.Basis.Z.X, xf.Basis.Z.Z);
        float rate = _capKnown ? Mathf.Clamp(Mathf.AngleDifference(_lastCap, cap) / dt, -6f, 6f) : 0f;
        _lastCap = cap; _capKnown = true;
        _turn.Step(rate, 9f, dt);
        _surge.Step(Mathf.Clamp((speed - _lastSpeed) / dt, -12f, 12f), 7f, dt); _lastSpeed = speed;
        float bendTurn = Mathf.Clamp(_turn.X * 0.10f * Mathf.Min(1.6f, _elong), -0.26f, 0.26f);

        // À l'arrêt, le poids passe d'un côté à l'autre.
        _standT -= dt;
        if (_standT <= 0) { _standT = _rng.RandfRange(3.5f, 8f); _standGoal = _rng.RandfRange(0.3f, 1f) * (_standGoal > 0 ? -1f : 1f); }
        float calm = afoot ? Mathf.Clamp(1f - speed * 2.5f, 0f, 1f) * (Mathf.Abs(rate) < 0.2f ? 1f : 0f) : 0f;
        _stand.Step(_standGoal * calm, 1.6f, dt);
        float half = _feet.Count > 0 ? _feet.Average(f => Mathf.Abs(f.HomeLocal.X)) : 0.1f;
        float lean = _stand.X * half * 0.22f;

        _hipYaw.Step(hipY, 15f, dt); _chestYaw.Step(chestY, 15f, dt);
        _hipRoll.Step(hipR + _stand.X * 0.035f, 11f, dt); _chestRoll.Step(chestR - _stand.X * 0.012f, 11f, dt);
        _sway.Step(-side / Mathf.Max(1, _feet.Count) * (two ? 0.62f : 0.5f), 10f, dt);
        _flex.Step(flex, 16f, dt); _rock.Step(rock, 13f, dt);
        AvanceFile(xf, dt, speed);

        // Souffle : court après un effort, lent au repos.
        _effort = Mathf.MoveToward(_effort, Mathf.Clamp(speed / Mathf.Max(1f, _c.RunSpeed), 0, 1), dt * (speed > 1f ? 0.25f : 0.07f));
        _breath += dt * (1.5f + 5.5f * _effort);
        float air = 0.5f + 0.5f * Mathf.Sin(_breath);

        // Réception d'un saut : les pattes amortissent.
        if (Airborne) _fall = Mathf.Min(_fall, Velocity.Y);
        else if (_wasAirborne) { _dip.V -= Mathf.Clamp(-_fall, 0f, 7f) * 0.32f; _fall = 0; }
        _wasAirborne = Airborne;
        _dip.Step(0, 11f, dt);

        _lifeYaw = (_hipYaw.X + _chestYaw.X) * 0.5f;
        _lifeRoll = (_hipRoll.X + _chestRoll.X) * 0.5f - Mathf.Clamp(_turn.X * speed * 0.016f, -0.15f, 0.15f);
        _lifePitch = _rock.X - Mathf.Clamp(_surge.X * 0.010f, -0.07f, 0.07f);
        _lifeX = _sway.X + lean;
        Penche(dt, ref _lifeX, ref _lifeRoll);
        _lifeY = Mathf.Max(_dip.X, -0.28f * _legLen) + (air - 0.5f) * 0.008f * (1f + _effort);
        float dos = _flex.X + Reptation(xf, dt, speed);
        var bend = new Vector3(dos, _chestYaw.X - _hipYaw.X + bendTurn, _chestRoll.X - _hipRoll.X);
        _c.Living.Elan = _eventail && _dive > 0.1f ? _wingFly : 0f;
        Coulisse(dt, Velocity.Length());
        _c.Living.BendSpine(bend, (air - 0.35f) * (0.7f + 0.8f * _effort));
        _chestTwist = new Vector3(dos * 0.5f, _lifeYaw + bend.Y * 0.5f, _lifeRoll + bend.Z * 0.5f);
    }
    Vector3 _chestTwist;
    float _gallop; bool _sinue;

    // ------------------------------------------------------------------ tête et cou

    /// <summary>
    /// Oriente cou et tête. « neck » et « head » : tangages ajoutés ; « yaw » : lacet dans l'espace créature.
    /// La base du cou prend une part de l'angle, les vertèbres le reste : le cou se courbe au lieu de pivoter.
    /// </summary>
    void PoseHead(float bodyPitch, float neck, float head, float yaw)
    {
        float level = -(bodyPitch + _chestTwist.X) * 0.75f, back = -_chestTwist.Y * 0.9f, roll = -_chestTwist.Z * 0.85f;
        bool supple = _c.Living.HasNeck && _c.Living.Mesh != null;
        var s = _c.Living.Sinueux; if (s != null) s.Deplie = Mathf.Clamp(Mathf.Max(_deplie.X, _wingFly), 0, 1);
        neck += ((s != null ? 0.12f : 0.6f) + 0.45f * _dive) * _wingFly; head -= (0.5f + 0.75f * _dive) * _wingFly;   // en vol : cou tendu, regard droit devant
        if (_c.Neck != null)
        {
            neck -= _grosseTete - _axeCou * _croise; head += 0.85f * (_grosseTete - _axeCou * _croise);
            float share = supple ? 0.52f : 1f;
            Turn(_c.Neck, _c.NeckBase, level + neck * share, (back + yaw * 0.7f) * share, roll * 0.5f);
            if (supple) _c.Living.BendNeck(new Vector3(neck * (1 - share), (back + yaw * 0.7f) * (1 - share), 0));
            if (_c.Head != null) Turn(_c.Head, _c.HeadBase, head, yaw * 0.3f, roll * 0.5f);
        }
        else if (_c.Head != null) Turn(_c.Head, _c.HeadBase, level + neck + head, back + yaw, roll);
    }

    /// <summary>Tangage dans le repère du parent ; lacet et roulis autour des axes de la créature.</summary>
    void Turn(Node3D n, Quaternion rest, float pitch, float yaw, float roll)
    {
        var q = new Quaternion(Vector3.Right, pitch) * rest;
        if (yaw != 0 || roll != 0)
        {
            var pb = PartValidator.RelativeTransform((Node3D)n.GetParent(), _c).Basis.Orthonormalized().GetRotationQuaternion();
            q = pb.Inverse() * new Quaternion(Vector3.Up, yaw) * new Quaternion(Vector3.Back, roll) * pb * q;
        }
        CreatureAssembler.ApplyRotation(n, q);
    }

    static float PitchTo(Vector3 a, Vector3 b) => Mathf.Atan2(a.Y * b.Z - a.Z * b.Y, a.Y * b.Y + a.Z * b.Z);

    /// <summary>Angles du cou et de la tête qui amènent la bouche au point voulu (espace créature).</summary>
    void SolveReach(Vector3 target, float dt, bool bow)
    {
        var root = _c.Neck ?? _c.Head;
        if (root == null) return;
        if (_becDessous || _soudee) { _goalN = _goalH = 0; if (bow) _bow = Mathf.MoveToward(_bow, Mathf.Min(0.8f, _flexionMax), dt * 2.5f); return; }
        PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0); Deplie(Flat(target - PartValidator.RelativeTransform(root, _c).Origin).Length(), dt * (Striking ? 5f : 1f));
        for (int i = 0; i < 4; i++)
        {
            PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0);
            var at = PartValidator.RelativeTransform(root, _c).Origin;
            _goalN = Mathf.Clamp(_goalN + PitchTo(Flat(MouthPoint() - at), Flat(target - at)) * 0.7f, -0.9f, Mathf.Min(Mathf.Min(_couMax, _epaules), _c.Neck != null ? 1.75f : 0.75f));
            if (_c.Neck == null) continue;
            PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0);
            at = PartValidator.RelativeTransform(_c.Head, _c).Origin;
            _goalH = Mathf.Clamp(_goalH + PitchTo(Flat(MouthPoint() - at), Flat(target - at)) * 0.45f, -0.75f, 0.7f);
        }
        PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0);
        float miss = MouthPoint().Y - target.Y;
        // Le cou ne suffit pas : l'avant-train s'abaisse.
        if (bow && _reachTime > 0.2f) _bow = Mathf.Clamp(_bow + (miss > 0.025f ? 2.2f : miss < -0.03f ? -1.2f : 0f) * dt, 0f, _flexionMax);
    }

    /// <summary>
    /// Bouche au sol (brouter, boire, flairer) : seule la hauteur compte. L'encolure descend en arc, la tête ne se
    /// tend que si elle est trop courte, et le reste vient de l'avant-train. Tout est visé pour la pose finale, corps
    /// déjà abaissé : la bouche arrive au sol par le haut, sans jamais passer dessous.
    /// </summary>
    void SolveGraze(float ground, float dt)
    {
        var root = _c.Neck ?? _c.Head;
        if (root == null) return;
        if (_becDessous || _soudee) { _goalN = _goalH = 0; _bow = Mathf.MoveToward(_bow, Swimming ? 0 : Mathf.Min(0.8f, _flexionMax), dt * 2.5f); return; }
        bool pair = _feet.Count > 0 && (_feet.All(f => f.Leg.Front) || _feet.All(f => !f.Leg.Front)), can = !Swimming && _feet.Count > 0;
        var at = PartValidator.RelativeTransform(root, _c).Origin;
        float tilt = pair ? 0.55f : 0.26f, now = Bowing;
        // Ce qu'une unité de flexion fait descendre la base du cou.
        float perBow = Mathf.Max(0.05f, 0.20f * _legLen + tilt * Mathf.Max(0f, at.Z - _hips.Z - _bodyZ));
        float high = at.Y + now * perBow - ground, most = Mathf.Min(Mathf.Min(_couMax, _epaules), _c.Aquatique ? 0.65f : _c.Neck != null ? 1.75f : 0.9f);   // marin dressé : le museau ne rentre pas dans le ventre
        PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0);
        Deplie(_c.Living.Sinueux is { } s ? Mathf.Max(high * 1.10f, s.Corde + 0.4f * (s.Longueur - s.Corde)) : 0f, dt); float len = Flat(MouthPoint() - at).Length();
        // Tête tendue seulement s'il manque de la longueur.
        if (_c.Neck != null) 
        {
            float tend = high > len * 0.96f ? -0.55f : 0f;
            // Un bec courbé se pose sur la pointe, il ne se retourne pas sous la gorge. Celui qui filtre la vase, si.
            float crochu = pair ? Mathf.Min(1f, 1.4f * _crochet) : 0f;   // sur deux pattes, tout le corps bascule avec la tête : un bec d'ara se relève d'autant
            if (_reachUse != MouthUse.Filtrer) tend = Mathf.Min(tend, Mathf.Max(-1.4f - 0.6f * crochu, TientLeMuseau(_goalN, tend, -1.45f + 0.35f * crochu)));
            _goalH = Mathf.MoveToward(_goalH, tend, dt * 4f); PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0);
        }
        float want = can ? Mathf.Clamp((high - len * 0.93f) / perBow + _trim, 0f, _flexionMax) : 0f;
        _bow = Mathf.MoveToward(_bow, want, dt * 4f);
        float drop = Mathf.Min(high - _bow * perBow, len * 0.995f);
        var aim = new Vector3(0, -drop, Mathf.Sqrt(Mathf.Max(0.01f, len * len - drop * drop)));
        for (int i = 0; i < 3; i++)
        {
            PoseHead(_pitch + _lifePitch, _goalN, _goalH, 0);
            _goalN = Mathf.Clamp(_goalN + PitchTo(Flat(MouthPoint() - at), aim) - (_bow - now) * tilt, -0.9f, most);
        }
        // Une fois posé, on corrige le petit écart qui reste.
        float miss = MouthAt.Y - ground;
        if (_reachTime > 1f) _trim = Mathf.Clamp(_trim + Mathf.Clamp(miss, -0.1f, 0.1f) * 3f * dt / perBow, -0.8f, 0.8f);
    }
    float _trim;

    Spring _deplie; float _goalD;
    /// <summary>Un cou en S se déplie autant que le but est loin (m), et pas davantage.</summary>
    void Deplie(float loin, float dt)
    {
        if (_c.Living.Sinueux is not { } s) return;
        // Le ressort du cou traîne derrière son but : on compte la longueur qu'il va encore gagner, sinon le cou oscille.
        float ici = Flat(MouthPoint() - PartValidator.RelativeTransform(_c.Neck, _c).Origin).Length() + (s.Longueur - s.Corde) * (_goalD - Mathf.Clamp(_deplie.X, 0f, 1f));
        if (Striking) loin = Mathf.Max(loin, s.Corde + 0.45f * (s.Longueur - s.Corde));   // le coup part toujours loin du poitrail
        _goalD = Mathf.Clamp(_goalD + Mathf.Clamp((loin * 1.03f - ici) * 4f, -2f, 2f) * dt, 0f, 1f);
    }
    /// <summary>Bouche dans la pose affichée à l'image précédente (espace créature).</summary>
    Vector3 MouthAt;

    static Vector3 Flat(Vector3 v) => new(0, v.Y, Mathf.Abs(v.Z) < 1e-4f ? 1e-4f : v.Z);

    float Bowing => _feet.Count == 0 ? 0f : _bowS.X;

    /// <summary>Gestes en cours : avance les minuteries, calcule les buts, déplace les ressorts.</summary>
    void UpdateGestures(Transform3D xf, float dt)
    {
        var inv = xf.AffineInverse();
        float neck = 0, head = 0, yaw = 0, bow = 0, lunge = 0, jaw = 0, om = 6.5f;
        _reachHold -= dt; _chew -= dt;
        bool reaching = _reachHold > 0 && !Striking && !Airborne;
        MouthThere = false;
        if (reaching)
        {
            _reachTime += dt;
            var t = inv * _reachAt;
            if (_reachUse == MouthUse.Saisir) SolveReach(t, dt, !Swimming); else SolveGraze(t.Y, dt);
            neck = _goalN; head = _goalH; bow = _bow;
            yaw = Mathf.Clamp(Mathf.Atan2(t.X, Mathf.Max(t.Z, 0.15f)), -0.6f, 0.6f);
            bool there = _reachTime > 0.35f && Mathf.Abs(_neckP.X - neck) < 0.12f && Mathf.Abs(_bowS.X - bow) < 0.2f && (_reachTime > 0.9f || _bow <= 0 || _becDessous || Mathf.Abs(MouthAt.Y - t.Y) < 0.06f);
            MouthThere = there;
            if (_reachUse == MouthUse.Saisir) jaw = there ? 0.1f : 0.75f;
            else if (_reachUse == MouthUse.Boire)
            {
                jaw = there ? 0.12f + 0.12f * Mathf.Sin(_time * 11f) : 0.05f;
                if (there) head += 0.03f * Mathf.Sin(_time * 5.5f);
            }
            else if (_reachUse == MouthUse.Filtrer)
            {
                // Bec retourné au ras du fond : la mandibule pompe vite, la tête balaie lentement de droite à gauche.
                jaw = there ? 0.10f + 0.08f * Mathf.Sin(_time * 24f) : 0.05f;
                if (there) { yaw += 0.34f * Mathf.Sin(_time * 1.5f); head += 0.05f * Mathf.Sin(_time * 3.1f); }
            }
            else if (_reachUse == MouthUse.Flairer) head += 0.025f * Mathf.Sin(_time * 14f);
            else if (there)
            {
                // Brouter : la mâchoire coupe, la tête tire une touffe puis avance à la suivante.
                float c = Mathf.PosMod(_time * 0.8f, 1f);
                jaw = c < 0.7f ? 0.25f + 0.25f * Mathf.Sin(_time * 12f) : 0.05f;
                head += c > 0.7f ? -0.16f * Mathf.Sin((c - 0.7f) / 0.3f * Mathf.Pi) : 0f;
                yaw += 0.16f * Mathf.Sin(_time * 0.9f);
            }
        }
        else
        {
            if (!Striking) _goalD = 0;
            _goalN = Mathf.Lerp(_goalN, 0, 1 - Mathf.Exp(-5 * dt)); _goalH = Mathf.Lerp(_goalH, 0, 1 - Mathf.Exp(-5 * dt));
            _bow = Mathf.MoveToward(_bow, 0, dt * 2f); _trim = 0;
            if (Holding) { jaw = 0.30f; neck = 0.10f; }
            if (_chew > 0) { jaw = 0.22f + 0.22f * Mathf.Sin(_time * 10f); neck = -0.06f; yaw = 0.07f * Mathf.Sin(_time * 5f); }
        }

        _clawW = 0;
        if (Striking)
        {
            _strikeT += dt; om = _strikeT < Windup ? 16f : _strikeT < Impact + 0.05f ? 30f : 9f;
            var t = _strikeAt is { } w ? inv * w : new Vector3(0, _mouthBind.Y * 0.72f, _mouthBind.Z * 1.25f);
            t.Y = Mathf.Max(t.Y, 0.05f);
            float ty = Mathf.Clamp(Mathf.Atan2(t.X, Mathf.Max(t.Z, 0.1f)), -0.7f, 0.7f);
            bool wind = _strikeT < Windup, hit = !wind && _strikeT < Impact + 0.06f;
            if (_strikeT < Impact && Attack is not (AttackKind.Griffes or AttackKind.Patte)) SolveReach(t, dt, false);
            yaw = wind || hit ? ty : 0;
            lunge = wind ? -0.16f : hit ? 0.42f : 0f;
            switch (Attack)
            {
                case AttackKind.Morsure:
                    neck = wind ? -0.42f : hit ? _goalN + 0.06f : 0; head = wind ? 0.28f : hit ? _goalH : 0;
                    jaw = _strikeT < Impact - 0.02f ? 1.15f : Holding ? 0.30f : 0f;
                    // Prise : la tête secoue ce qu'elle tient.
                    if (!wind && !hit) yaw = ty + 0.24f * Mathf.Sin((_strikeT - Impact) * 30f) * Mathf.Clamp((StrikeEnd - _strikeT) * 4f, 0, 1);
                    break;
                case AttackKind.Patte: GestePatte(ref neck, ref head, ref bow, ref lunge, ref jaw, ref yaw, ty); break;
                case AttackKind.Cornes:
                    // Menton rentré, puis coup de bas en haut.
                    neck = wind ? 0.55f : hit ? -0.30f : 0; head = wind ? 0.62f : hit ? 0.10f : 0;
                    bow = wind ? 0.5f : 0f;
                    // Une lance déjà pointée frappe d'estoc : la tête reste droite, c'est la fente qui porte le coup.
                    neck = Mathf.Lerp(neck, wind ? -0.12f : hit ? 0.05f : 0, _estoc); head = Mathf.Lerp(head, wind ? 0.10f : hit ? -0.03f : 0, _estoc); bow *= 1f - 0.8f * _estoc; if (hit) lunge += 0.22f * _estoc;
                    break;
                default:
                    neck = wind ? -0.15f : hit ? 0.2f : 0; jaw = wind || hit ? 0.6f : 0;
                    _clawW = Mathf.SmoothStep(0, 0.10f, _strikeT) * (1 - Mathf.SmoothStep(Impact + 0.08f, StrikeEnd - 0.08f, _strikeT));
                    break;
            }
            // Bec courbé, tête entre deux bras géants : le museau vise devant, l'encolure ne plonge pas sous les épaules.
            neck = Mathf.Min(neck, _epaules);
            if (_strikeT < Impact + 0.06f && Attack != AttackKind.Cornes) head = TientLeMuseau(neck, head, wind ? Mathf.Min(-0.85f, _museauRepos - _crochet + 0.30f) : Mathf.Clamp(Mathf.Atan2(t.Y - MouthAt.Y, Mathf.Max(0.05f, t.Z - MouthAt.Z)), -1.15f, -0.65f));
            if (!_strikeDone && _strikeT >= Impact) { _strikeDone = true; StrikeLands?.Invoke(); }
            if (_strikeT >= StrikeEnd) _strikeT = -1f;
        }
        if (!Striking && !reaching) { GesteMenace(ref neck, ref head, ref bow, ref lunge, ref jaw, ref yaw); GesteSommeil(ref neck, ref head, ref yaw, ref jaw, dt); }
        float fast = Striking ? om : 7f;
        if (_soudee) { neck *= 0.25f; head *= 0.25f; yaw *= 0.2f; }   // carapace : le devant du corps ne se tourne guère
        if (_becDessous) { neck *= 0.35f; head *= 0.35f; }   // la tête porte le manteau : elle hoche à peine
        if (_c.Poche) head -= 0.26f * Mathf.Clamp(jaw, 0f, 1.2f);
        // Le S respire à chaque pas, s'ouvre un peu à la course, et se ramasse avant de frapper.
        if (_c.Living.Sinueux != null) _deplie.Step(Striking ? _strikeT < Windup ? 0f : _strikeT < Impact + 0.06f ? _goalD : 0f : reaching ? _goalD : 0.05f + _souffleTete * 0.22f * _effort + _souffleTete * 0.03f * Mathf.Sin(_breath), Striking ? om : 5f, dt);
        _neckP.Step(neck, om, dt); _headP.Step(head, om, dt); _aimYaw.Step(yaw, fast, dt);
        _bowS.Step(Mathf.Min(bow, _flexionMax), Striking ? 14f : 6f, dt); _lunge.Step(lunge * Elan(), Striking ? om : 9f, dt);
        if (_serpent && _c.Branchies && !reaching && !Striking && !Holding) jaw = Mathf.Max(jaw, 0.30f + 0.22f * Mathf.Sin(_breath * 0.9f));   // elle respire en bâillant
        _jaw.Step(jaw, reaching || Striking || Holding || _chew > 0 ? 28f : 9f, dt);
        _c.SetJaw(Mathf.Max(0, _jaw.X));

        // Regards : la tête choisit un point, s'y pose, en change. En marche elle regarde devant.
        EnCroisiere(reaching || Striking, dt);
        bool idle = !reaching && !Striking && Velocity.Length() < 0.4f && !Swimming && !Airborne;
        _lookT -= dt;
        if (_lookT <= 0)
        {
            _lookT = _rng.RandfRange(1.6f, 5.5f);
            bool front = _rng.Randf() < 0.35f;
            _lookGoalYaw = front ? 0 : _rng.RandfRange(-0.62f, 0.62f);
            _lookGoalPitch = _rng.RandfRange(-0.10f, 0.16f);
            // Un long cou amplifie tout : le même coup d'œil lui demande moins d'angle.
            float reach = _c.Head == null ? 0f : (_mouthBind - PartValidator.RelativeTransform(_c.Neck ?? _c.Head, _c).Origin).Length();
            float calm = Mathf.Min(1f, (_demesure ? 0.5f : 0.75f) / Mathf.Max(0.1f, reach));
            _lookGoalYaw *= calm; _lookGoalPitch *= calm * _poseTete;
        }
        float away = Dort || _soudee ? 0f : idle ? 1f : reaching || Striking ? 0f : 0.12f;
        _lookYaw.Step(_lookGoalYaw * away * _calme + Mathf.Clamp(_turn.X * 0.16f, -0.4f, 0.4f), idle ? 4.5f : 7f, dt);
        _lookPitch.Step(_lookGoalPitch * away * _calme, 4f * _poseTete, dt);
    }

    /// <summary>Pose finale de la tête : horizon stable, inertie de la foulée, regard, geste en cours.</summary>
    void FinishHead(float dt)
    {
        float rise = dt > 0 ? Mathf.Clamp(_rise.V + (_lifeY - _lastBodyY) / dt, -2f, 2f) : 0f;
        _lastBodyY = _lifeY;
        // Le corps monte, la tête tarde : hochement de l'encolure.
        _nod.Step(Mathf.Clamp(rise * 0.30f, -0.13f, 0.13f), 11f, dt);
        float still = 1f - Mathf.Clamp(Mathf.Abs(_neckP.X) * 1.5f, 0, 1);
        Raise(still);

        MouthAt = MouthPoint();
        // Quoi qu'elle fasse, sa bouche ne traverse pas le sol.
        if (_c.Head == null || Swimming || MouthAt.Y > 0.35f + Mathf.Max(0f, -Mathf.Tan(_pitch)) * Mathf.Max(0f, MouthAt.Z) && !_libre) return;   // en côte, le sol devant elle est plus haut
        var xf = _c.GlobalTransform;
        float under = Ground(xf * MouthAt, xf.Origin.Y).Y - xf.Origin.Y + 0.01f;
        // Tête portée bas : en marche elle voit venir la bosse ou la marche et se relève avant, sans à-coup.
        float vient = under;
        if (_reachHold <= 0 && !Striking && Velocity.Length() > 0.3f)
            for (int i = 1; i <= 3; i++) vient = Mathf.Max(vient, Ground(xf * MouthAt + ElanBouche(xf) * ((_libre ? 0.18f : 0.1f) * i), xf.Origin.Y).Y - xf.Origin.Y + 0.01f - (_libre ? 0.18f : 0.1f) * i * Mathf.Clamp(Velocity.Y, 0f, 0.7f * Velocity.Length()));   // la côte déjà prise ne compte pas
        if (_solTete.X < under - 0.5f) _solTete.X = under;
        _solTete.Step(vient, _libre ? 11f : 14f, dt);
        under = Mathf.Max(_libre && !Striking && _reachHold <= 0 ? under - 0.06f : under, _solTete.X);   // un très long cou effleure l'arête d'une marche plutôt que de sursauter
        var root = PartValidator.RelativeTransform(_c.Neck ?? _c.Head, _c).Origin;
        under = Effleure(under, dt, out float haut);
        for (int i = 0; i < 2 && MouthAt.Y < under; i++)
        {
            var arm = Flat(MouthAt - root); float len = arm.Length(), y = Mathf.Clamp(under - root.Y, -len, haut * len);
            _lift += PitchTo(arm, new Vector3(0, y, Mathf.Sqrt(len * len - y * y)));
            Raise(still);
            MouthAt = MouthPoint();
        }
        _leve = _lift; _lift = 0;
    }

    float _lift;
    Spring _solTete;
    void Raise(float still) =>
        PoseHead(_pitch + _lifePitch, _neckP.X + _lift + (_nod.X + _lookPitch.X * 0.6f + 0.012f * _souffleTete * Mathf.Sin(_breath)) * still,
            _headP.X + (_lookPitch.X * 0.4f - _nod.X * 0.5f) * still, _aimYaw.X + _lookYaw.X * still + Regard);

    // ------------------------------------------------------------------ queue, oreilles

    void UpdateSecondary(float dt, float speed)
    {
        // Queue : chaque segment suit le précédent avec du retard, et se balance.
        float amp = Mathf.DegToRad(4.5f + Mathf.Min(speed, 6f) * 1.2f), freq = 1.3f + Mathf.Min(speed, 6f) * 0.7f;
        float lead = _lastCap + _lifeYaw + (_hipYaw.X - _chestYaw.X) * 0.5f, wave = Swimming ? 0.22f + _caudale * (0.03f + 0.22f * _ardeur) : 0f;
        _tailRest ??= TailHeadings();
        float unroll = Mathf.Max(_queuePend > 0f ? 0.8f : 0f, Mathf.Clamp(speed / 1.2f, 0, 1)), before = 0;   // une queue qui retombe ne reste pas enroulée : elle passerait sous le ventre
        _unroll = Mathf.Lerp(_unroll, unroll, 1 - Mathf.Exp(-2.5f * dt));
        if (_file.Length > 0) PoseFile(_c.GlobalTransform, dt);
        else for (int i = 0; i < _c.TailSegments.Count && i < _tail.Length; i++)
        {
            if (Mathf.Abs(Mathf.AngleDifference(_tail[i].X, lead)) > 1.6f) _tail[i] = new Spring { X = lead };
            float goal = _tail[i].X + Mathf.AngleDifference(_tail[i].X, lead);
            _tail[i].Step(goal, 11f - 2.2f * i, dt);
            float lag = Mathf.Clamp(Mathf.AngleDifference(lead, _tail[i].X), -0.5f, 0.5f);
            float swing = Mathf.Sin(_time * freq - i * 0.9f) * amp * (0.5f + 0.3f * i) + (_plate ? 0f : wave * Mathf.Sin(_swimPhase * 0.9f - 1.2f - i));
            float plat = _plate && Swimming ? CoupVertical(i) : 0f;
            _c.TailSegments[i].Rotation = new Vector3(Mathf.Clamp(_nod.X * 0.9f, -0.12f, 0.12f) + (_tailLow ? 0.10f : -0.05f) * _gallop + QueueEnVol(i) + QueueMenace(i) + QueueRive(i) + QueueLourde(i) + plat, lag + swing * (1f + 1.6f * _garde.X) - (_tailRest[i] - before) * _unroll, 0);
            before = _tailRest[i];
            lead = _tail[i].X;
        }
        SolveFins(speed, dt);
        UpdateWings(dt, speed);
        // Une oreille tressaille de temps en temps.
        if (_ears.Count == 0) return;
        _earT -= dt; _earPulse += dt / 0.22f;
        if (_earT <= 0) { _earT = _rng.RandfRange(1.8f, 6f); _earPulse = 0; _earSide = _rng.RandiRange(0, 2); }
        float flick = _earPulse < 1 ? Mathf.Sin(_earPulse * Mathf.Tau) * (1 - _earPulse) * 0.45f : 0f;
        foreach (var (node, rest, left) in _ears)
            node.Basis = _earSide == 2 || left == (_earSide == 0) ? new Basis(Vector3.Right, flick - 0.75f * _garde.X) * rest : new Basis(Vector3.Right, -0.75f * _garde.X) * rest;
    }

    float[] _tailRest;
    float _unroll;
    bool _tailLow;   // queue qui traîne au sol : au galop elle se relève au lieu de s'abaisser

    /// <summary>Cap de chaque segment d'une queue modelée enroulée (0 = droit derrière) : elle se déroule quand l'animal avance.</summary>
    float[] TailHeadings()
    {
        var segs = _c.TailSegments;
        var h = new float[segs.Count];
        for (int i = 0; i < segs.Count; i++)
        {
            var d = i + 1 < segs.Count ? segs[i + 1].Position : segs[i] is MeshInstance3D { Mesh: not null } m ? m.GetAabb().GetCenter() : Vector3.Zero;
            h[i] = Mathf.Abs(d.X) < 0.02f ? 0 : Mathf.Atan2(-d.X, -d.Z);
        }
        return h;
    }

    // ------------------------------------------------------------------ pied

    /// <summary>Déroulé du pied : le talon se lève en fin d'appui, la pointe traîne, puis se relève pour se poser.</summary>
    float FootPitch(FootState f, float dt)
    {
        float goal;
        if (Swimming) goal = 0.6f;
        else if (!Airborne && PiedPend(f) is { } pend) goal = pend;
        else if (Airborne) goal = !Flying ? 0.5f : _eventail ? Mathf.Lerp(0.12f, 2.3f, Echasse(f.Leg, _c.BodyLength)) : f.Leg.Front ? 0.5f : 1.0f + 0.9f * _dive;
        else if (f.Stepping)
        {
            float t = Mathf.Clamp(f.T, 0, 1), quick = Mathf.Clamp((f.From - f.To).Length() / (0.35f * _legLen), 0, 1);
            goal = quick * (t < 0.3f ? Mathf.Lerp(0.35f, 0.62f, t / 0.3f) : t < 0.8f ? Mathf.Lerp(0.62f, -0.12f, (t - 0.3f) / 0.5f) : Mathf.Lerp(-0.12f, 0f, (t - 0.8f) / 0.2f));
        }
        else
        {
            float lift = Mathf.Clamp((-f.Ahead - 0.08f) / 0.30f, 0, 1) * _gaitEnergyFast;
            goal = Mathf.Min(lift * 0.5f, f.Toe * f.Leg.Scale > 0.01f ? 0.045f / (f.Toe * f.Leg.Scale) : 0.5f);
        }
        // Un pied démesuré se remet à plat avant de toucher, sinon il se pose sur la pointe, talon en l'air.
        if (_libre && f.Stepping && f.T > 0.45f && f != _patte) goal = Mathf.Min(goal, 0.045f / Mathf.Max(0.01f, f.Toe * f.Leg.Scale));
        if (f.Leg.Pince) goal *= 0.3f;
        return f.Roll.Step(goal, 30f, dt);
    }
    float _gaitEnergyFast;

}
