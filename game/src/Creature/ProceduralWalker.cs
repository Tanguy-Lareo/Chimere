using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Marche procédurale par cinématique inverse (spec §5). Pilote n'importe quelle créature assemblée :
/// posture résolue d'après la longueur des pattes, pas par diagonales, IK deux os analytique.
/// La vitesse est déduite du déplacement de la créature : il suffit de bouger le nœud Creature.
/// </summary>
public partial class ProceduralWalker : Node
{
    public bool Animated = true;
    /// <summary>Vrai quand la créature flotte : les pattes pagayent.</summary>
    public bool Swimming;
    /// <summary>Vrai en l'air (saut, chute) : les pattes se replient.</summary>
    public bool Airborne;
    /// <summary>Hauteur du sol (monde) sous un point ; null = lancer de rayon sur le masque GroundMask.</summary>
    public Func<Vector3, float?> GroundProbe;
    public uint GroundMask = 1;

    /// <summary>Tangage ajouté au corps pour égaliser pattes avant et arrière (radians).</summary>
    public float PosturePitch { get; private set; }
    public float RestHeight { get; private set; }
    public Vector3 Velocity { get; private set; }

    class FootState
    {
        public LegRig Leg;
        public Vector3 HomeLocal;      // position de repos du pied, espace créature
        public Vector3 Pos;            // position courante (monde)
        public Vector3 From, To;
        public float T = 1f, Duration = 0.2f;
        public bool Stepping;
        public int Group;             // diagonale, pour la nage
        public float IdleTimer;
        public Vector3 LastHome, HomeVel;
        public bool HomeKnown;
        public float RestGap;          // jeu de la patte au repos (m), pour repérer une patte écrasée
        public float Stretch;          // ce qui manque à la patte tendue pour atteindre son appui (m)
    }

    Creature _c;
    readonly List<FootState> _feet = new();
    Vector3 _lastPos;
    bool _started;
    float _time, _bodyY, _pitch, _roll, _bob, _swimPhase, _gaitEnergy, _bodyZ, _crouch, _phase, _slant;
    Vector3 _hips;   // milieu des hanches, repère du tronc

    /// <summary>État des pieds, pour le banc d'essai : patte, pas en cours, point d'appui voulu (monde).</summary>
    public IEnumerable<(LegRig leg, bool stepping, Vector3 target)> Feet => _feet.Select(f => (f.Leg, f.Stepping, f.Pos));

    public void Setup(Creature c)
    {
        _c = c;
        _feet.Clear();
        SolvePosture();
        _hips = Vector3.Zero; _crouch = 0;
        foreach (var leg in c.Legs) _hips += PartValidator.RelativeTransform(leg.Root, c.BodyPivot) * leg.Upper.Position / c.Legs.Count;
        foreach (var leg in c.Legs)
        {
            var rootT = PartValidator.RelativeTransform(leg.Root, c);
            var hip = rootT * leg.Upper.Position;
            var off = leg.RestReach * leg.Scale;
            _feet.Add(new FootState
            {
                Leg = leg,
                HomeLocal = new Vector3(hip.X + off.X * leg.Mirror, 0, hip.Z + off.Z),
                Group = leg.Front == leg.Left ? 0 : 1,
            });
        }
        // Une seule paire d'appui : les pieds se placent sous le centre de masse, autant que la longueur des
        // pattes le permet (les genoux plient un peu), et la créature est centrée sur eux pour pivoter autour.
        _bodyZ = 0f; _slant = 0f;
        if (_feet.Count > 0 && (_feet.All(f => f.Leg.Front) || _feet.All(f => !f.Leg.Front)))
        {
            float drop = _feet.Min(f => f.Leg.RestDrop), feet = _feet.Average(f => f.HomeLocal.Z);
            float shift = Mathf.Clamp(CreatureAssembler.CentreOfMass(c) - feet, -0.5f * drop, 0.5f * drop);
            foreach (var f in _feet) f.HomeLocal.Z += shift;
            _slant = Mathf.Abs(shift) / drop;   // pattes déjà obliques : les enjambées raccourcissent
            RestHeight -= drop - Mathf.Sqrt(drop * drop - shift * shift);
            _bodyY = RestHeight;
            _bodyZ = -(feet + shift);
            foreach (var f in _feet) f.HomeLocal.Z += _bodyZ;
            c.BodyPivot.Position = new Vector3(0, RestHeight, _bodyZ);
        }
        foreach (var f in _feet) f.RestGap = Mathf.Max(0f, -Stretch(f.Leg, f.HomeLocal));
    }

    /// <summary>Hauteur et tangage du tronc pour que chaque paire de pattes touche le sol (spec §5.2).</summary>
    void SolvePosture()
    {
        var c = _c;
        c.BodyPivot.Transform = Transform3D.Identity;
        foreach (var leg in c.Legs.Concat(c.Arms))
        {
            var rt = PartValidator.RelativeTransform(leg.Root, c.BodyPivot);
            leg.Scale = Mathf.Abs(rt.Basis.Scale.Y);
            leg.RestDrop = Mathf.Max(-leg.RestReach.Y, 0.3f * (leg.Knee.Length() + leg.Ankle.Length())) * leg.Scale * 0.985f;
        }
        Vector3 Hip(LegRig l) => PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position;
        var front = c.Legs.Where(l => l.Front).ToList();
        var hind = c.Legs.Where(l => !l.Front).ToList();
        float pitch = 0f, height;
        if (front.Count > 0 && hind.Count > 0)
        {
            var s = Hip(front[0]); var h = Hip(hind[0]);
            float df = front[0].RestDrop, dh = hind[0].RestDrop;
            // (ys - yh) cos θ - (zs - zh) sin θ = df - dh
            float a = s.Y - h.Y, b = s.Z - h.Z, cc = df - dh;
            float r = Mathf.Sqrt(a * a + b * b);
            if (r > 1e-4f)
            {
                float phi = Mathf.Atan2(b, a);
                float ac = Mathf.Acos(Mathf.Clamp(cc / r, -1f, 1f));
                float t1 = ac - phi, t2 = -ac - phi;
                t1 = Mathf.Wrap(t1, -Mathf.Pi, Mathf.Pi); t2 = Mathf.Wrap(t2, -Mathf.Pi, Mathf.Pi);
                pitch = Mathf.Abs(t1) < Mathf.Abs(t2) ? t1 : t2;
            }
            pitch = Mathf.Clamp(pitch, Mathf.DegToRad(-38f), Mathf.DegToRad(38f));
            float hf = df - (s.Y * Mathf.Cos(pitch) - s.Z * Mathf.Sin(pitch));
            float hh = dh - (h.Y * Mathf.Cos(pitch) - h.Z * Mathf.Sin(pitch));
            height = Mathf.Min(hf, hh);   // les pattes trop longues plient
        }
        else if (c.Legs.Count > 0)
        {
            var l = c.Legs[0];
            height = l.RestDrop - Hip(l).Y;
        }
        else height = 0f;   // sans pattes : le ventre repose au sol

        // Le ventre ne doit pas traverser le sol.
        if (c.Parts.TryGetValue(Slots.Corps, out var body))
        {
            float low = 0f;
            _belly.Clear();
            var under = new Dictionary<int, Vector3>();
            var rot = new Transform3D(new Basis(Vector3.Right, pitch), Vector3.Zero);
            foreach (var m in body.FindChildren("*", "MeshInstance3D", false, false).Cast<MeshInstance3D>())
            {
                // Vrais sommets : la boîte d'un corps incliné descend bien plus bas que le ventre.
                var t = rot * PartValidator.RelativeTransform(m, c.BodyPivot);
                for (int k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                    foreach (var v in m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                    {
                        var p = t * v;
                        low = Mathf.Min(low, p.Y);
                        int bin = Mathf.RoundToInt(p.Z * 7f);
                        if (!under.TryGetValue(bin, out var q) || p.Y < q.Y) under[bin] = p;
                    }
            }
            height = Mathf.Max(height, 0.02f - low);
            // Corps bas sur pattes : on surveillera ces points sous le ventre pendant la marche.
            if (height + low < 0.35f) foreach (var p in under.Values) _belly.Add(rot.Inverse() * p);
        }
        PosturePitch = pitch;
        RestHeight = height;
        _bodyY = height; _pitch = pitch; _roll = 0;
        c.BodyPivot.Transform = new Transform3D(new Basis(Vector3.Right, pitch), new Vector3(0, height, 0));
        ApplyHeadLevel(pitch);
        LiftTail();
    }

    /// <summary>Relève la queue si elle traverserait le sol (longue queue sur corps bas ou dressé).</summary>
    void LiftTail()
    {
        if (!_c.Parts.TryGetValue(Slots.Queue, out var tail)) return;
        CreatureAssembler.ApplyRotation(tail, _c.TailBase);
        for (int pass = 0; pass < 3; pass++)
        {
            var origin = PartValidator.RelativeTransform(tail, _c).Origin;
            float low = float.MaxValue, reach = 0.1f;
            foreach (var m in tail.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            {
                var box = PartValidator.RelativeTransform(m, _c) * m.GetAabb();
                low = Mathf.Min(low, box.Position.Y);
                reach = Mathf.Max(reach, origin.Z - box.Position.Z);
            }
            float deficit = 0.06f - low;
            if (low == float.MaxValue || deficit <= 0.005f) break;
            tail.RotateX(Mathf.Min(Mathf.Atan2(deficit, reach) * 1.15f, 0.5f));
        }
    }

    void ApplyHeadLevel(float pitch)
    {
        // Le cou compense une partie du tangage pour que la tête ne pointe pas vers le ciel ou le sol.
        var n = _c.Neck ?? _c.Head;
        if (n != null) CreatureAssembler.ApplyRotation(n, new Quaternion(Vector3.Right, -pitch * 0.75f) * (n == _c.Neck ? _c.NeckBase : _c.HeadBase));
    }

    /// <summary>Pose statique : pieds à leur position de repos.</summary>
    public void ApplyRestPose()
    {
        _c.BodyPivot.Transform = new Transform3D(new Basis(Vector3.Right, PosturePitch), new Vector3(0, RestHeight, _bodyZ));
        ApplyHeadLevel(PosturePitch);
        foreach (var f in _feet) SolveLeg(f.Leg, f.HomeLocal);
        SolveArms(0f);
    }

    public override void _Process(double delta)
    {
        if (_c == null || !Animated || !_c.IsInsideTree()) return;
        float dt = (float)delta;
        if (dt <= 0) return;
        _time += dt;
        var xf = _c.GlobalTransform;
        if (!_started)
        {
            _started = true; _lastPos = xf.Origin;
            foreach (var f in _feet) { f.Pos = Ground(xf * f.HomeLocal, xf.Origin.Y); f.Stepping = false; }
        }
        var rawVel = (xf.Origin - _lastPos) / dt;
        _lastPos = xf.Origin;
        if (rawVel.Length() > 60f) { rawVel = Vector3.Zero; foreach (var f in _feet) f.Pos = Ground(xf * f.HomeLocal, xf.Origin.Y); }
        Velocity = Velocity.Lerp(rawVel, 1f - Mathf.Exp(-12f * dt));
        var velH = new Vector3(Velocity.X, 0, Velocity.Z);
        float speed = velH.Length();

        if (Swimming || Airborne) UpdateFloating(xf, dt, speed);
        else UpdateSteps(xf, dt);

        UpdateBody(xf, dt, speed);
        var inv = xf.AffineInverse();
        foreach (var f in _feet) SolveLeg(f.Leg, inv * f.Pos);
        SolveArms(speed);
        UpdateSecondary(dt, speed);
        _c.UpdateJoints();
    }

    /// <summary>
    /// Foulée réglée par une horloge commune. Lentement : pas à quatre temps, toujours un appui au sol.
    /// Plus vite : trot par diagonales, puis course avec un temps de suspension. L'appui est symétrique
    /// autour de la hanche, donc la patte ne s'étire jamais plus derrière que devant.
    /// </summary>
    void UpdateSteps(Transform3D xf, float dt)
    {
        if (_feet.Count == 0) return;
        float leg = Mathf.Max(0.12f, _feet.Average(f => f.Leg.RestDrop));
        float pace = 0f;
        foreach (var f in _feet)
        {
            var h = xf * f.HomeLocal;
            var v = f.HomeKnown ? (h - f.LastHome) / dt : Vector3.Zero;
            v.Y = 0;
            if (v.Length() > 40f) v = Vector3.Zero;
            f.HomeVel = f.HomeVel.Lerp(v, 1f - Mathf.Exp(-14f * dt));
            f.LastHome = h; f.HomeKnown = true;
            pace += f.HomeVel.Length() / _feet.Count;   // un demi-tour sur place compte aussi
        }
        bool moving = pace > 0.12f;
        // Allure rapportée à la taille : une petite créature trotte à une vitesse où une grande marche.
        float gait = pace / Mathf.Sqrt(9.8f * leg);
        float trot = Mathf.SmoothStep(0.45f, 0.95f, gait), run = Mathf.SmoothStep(1.25f, 2.5f, gait);
        float duty = Mathf.Lerp(Mathf.Lerp(0.66f, 0.54f, trot), 0.32f, run);   // part du cycle au sol
        float half = leg * Mathf.Min(0.42f, 0.16f + 0.14f * gait) * (1f - _slant);             // demi-longueur d'appui
        float period = Mathf.Clamp(2f * half / (Mathf.Max(pace, 0.12f) * duty), 0.16f, 1.6f);
        float swing = 1f - duty, stance = duty * period;
        if (moving) _phase = Mathf.PosMod(_phase + dt / period, 1f);

        foreach (var f in _feet)
        {
            var home = xf * f.HomeLocal;
            if (f.Stepping)
            {
                f.T += dt / f.Duration;
                float left = Mathf.Max(0f, 1f - f.T) * f.Duration;
                var reach = f.HomeVel * (stance * 0.5f);
                f.To = Ground(home + f.HomeVel * left + (moving ? reach.LimitLength(half * 1.1f) : Vector3.Zero), xf.Origin.Y);
                float t = Mathf.Clamp(f.T, 0, 1);
                float e = t * t * (3 - 2 * t);
                var p = f.From.Lerp(f.To, e);
                p.Y += Mathf.Sin(t * Mathf.Pi) * Mathf.Clamp(0.2f * leg, 0.04f, 0.3f);
                p.Y = Mathf.Max(p.Y, Ground(p, xf.Origin.Y).Y);   // passe par-dessus une marche ou une bosse
                f.Pos = p;
                if (f.T >= 1f) { f.Stepping = false; f.Pos = f.To; }
                continue;
            }
            float dist = new Vector2(f.Pos.X - home.X, f.Pos.Z - home.Z).Length();
            if (dist > leg * 2.5f + 0.5f) { f.Pos = Ground(home, xf.Origin.Y); continue; }   // téléportation
            if (moving)
            {
                f.IdleTimer = 0;
                float ph = Mathf.PosMod(_phase - Offset(f.Leg, trot), 1f) / swing;   // 0..1 : temps de lever
                // Rattrapage : démarrage au milieu d'un cycle, ou virage brusque.
                bool late = f.Stretch > 0.03f && dist > half * 1.35f && !_feet.Any(o => o != f && o.Stepping);
                if (ph < 0.6f || late) Lift(f, swing * period * (ph < 0.6f ? 1f - ph : 0.8f));
            }
            else
            {
                // À l'arrêt, les pieds mal placés reviennent un par un.
                f.IdleTimer = dist > 0.04f + 0.06f * leg ? f.IdleTimer + dt : 0f;
                if (f.IdleTimer > 0.2f && !_feet.Any(o => o.Stepping)) Lift(f, 0.24f);
            }
        }
    }

    static void Lift(FootState f, float duration)
    {
        f.Stepping = true; f.T = 0; f.From = f.Pos; f.IdleTimer = 0;
        f.Duration = Mathf.Max(0.07f, duration);
    }

    /// <summary>Décalage d'une patte dans le cycle : du pas à quatre temps (0) au trot diagonal (1).</summary>
    float Offset(LegRig leg, float trot)
    {
        bool biped = _feet.Count <= 2;
        if (biped || !leg.Front) return leg.Left ? 0f : 0.5f;
        return Mathf.Lerp(leg.Left ? 0.25f : 0.75f, leg.Left ? 0.5f : 1f, trot);
    }

    void UpdateFloating(Transform3D xf, float dt, float speed)
    {
        _swimPhase += dt * (Swimming ? 3.5f + speed * 1.6f : 0f);
        foreach (var f in _feet)
        {
            float len = Mathf.Max(0.15f, f.Leg.RestDrop);
            float ph = _swimPhase + f.Group * Mathf.Pi;
            Vector3 local = f.HomeLocal;
            if (Swimming)
            {
                local.Y = RestHeight - len * 0.72f + Mathf.Sin(ph) * len * 0.14f;
                local.Z += Mathf.Cos(ph) * len * 0.32f;
            }
            else
            {
                local.Y = RestHeight - len * 0.8f;   // replié en l'air
                local.Z += (f.Leg.Front ? 0.2f : -0.2f) * len;
            }
            var target = xf * local;
            f.Pos = f.Pos.Lerp(target, 1f - Mathf.Exp(-14f * dt));
            f.Stepping = false;
        }
    }

    readonly List<Vector3> _belly = new();   // points bas du corps (repère du pivot), si le ventre est près du sol

    void UpdateBody(Transform3D xf, float dt, float speed)
    {
        float targetY = RestHeight, pitch = PosturePitch, roll = 0f, ras = 0f;
        if (!Swimming && !Airborne && _feet.Count > 0)
        {
            float oy = xf.Origin.Y;
            float Avg(Func<FootState, bool> sel)
            {
                float s = 0; int n = 0;
                foreach (var f in _feet) if (sel(f)) { s += (f.Stepping ? f.To.Y : f.Pos.Y) - oy; n++; }
                return n > 0 ? s / n : float.NaN;
            }
            float all = Avg(_ => true);
            float fr = Avg(f => f.Leg.Front), hd = Avg(f => !f.Leg.Front);
            float lf = Avg(f => f.Leg.Left), rt = Avg(f => !f.Leg.Left);
            targetY += Mathf.Clamp(all, -0.5f, 0.5f);
            // Crête sous le ventre : le corps monte un peu.
            float z0 = _feet.Min(f => f.HomeLocal.Z), z1 = _feet.Max(f => f.HomeLocal.Z), crest = 0f;
            for (int i = 1; i <= 3 && z1 - z0 > 0.2f; i++)
            {
                float line = float.IsNaN(fr) || float.IsNaN(hd) ? all : Mathf.Lerp(hd, fr, i / 4f);
                crest = Mathf.Max(crest, Ground(xf * new Vector3(0, 0, Mathf.Lerp(z0, z1, i / 4f)), oy).Y - oy - line);
            }
            targetY += Mathf.Min(crest, 0.25f);
            if (!float.IsNaN(fr) && !float.IsNaN(hd))
            {
                float zf = _feet.Where(f => f.Leg.Front).Average(f => f.HomeLocal.Z);
                float zh = _feet.Where(f => !f.Leg.Front).Average(f => f.HomeLocal.Z);
                if (Mathf.Abs(zf - zh) > 0.05f) pitch -= Mathf.Clamp(Mathf.Atan((fr - hd) / (zf - zh)), -0.5f, 0.5f);
            }
            if (!float.IsNaN(lf) && !float.IsNaN(rt))
            {
                float w = Mathf.Max(0.2f, _feet.Max(f => f.HomeLocal.X) - _feet.Min(f => f.HomeLocal.X));
                roll = Mathf.Clamp(Mathf.Atan((lf - rt) / w), -0.35f, 0.35f) * 0.8f;
            }
            // Ventre au ras du sol : il se soulève par-dessus marches et bosses au lieu de les traverser.
            if (_belly.Count > 0)
            {
                var lean = new Basis(Vector3.Right, pitch);
                // Même bascule autour des hanches que plus bas : elle monte ou descend tout le tronc.
                var tilt = new Basis(Vector3.Right, PosturePitch) * _hips - lean * _hips + new Vector3(0, 0, _bodyZ);
                foreach (var b in _belly)
                {
                    var p = lean * b + tilt;
                    // Un peu en avant : le corps commence à monter avant d'être sur la marche.
                    ras = Mathf.Max(ras, Ground(xf * new Vector3(0, 0, p.Z + 0.18f * speed), oy).Y - oy + 0.025f - (targetY + p.Y));
                    ras = Mathf.Max(ras, Ground(xf * new Vector3(0, 0, p.Z), oy).Y - oy + 0.025f - (targetY + p.Y));
                }
                ras = Mathf.Min(ras, 0.25f);
                targetY += ras;
            }
            // Rebond de la foulée et respiration.
            _gaitEnergy = Mathf.Lerp(_gaitEnergy, Mathf.Clamp(speed / 3f, 0, 1), 1f - Mathf.Exp(-6f * dt));
            float lift = 0;
            foreach (var f in _feet) if (f.Stepping) lift += Mathf.Sin(Mathf.Clamp(f.T, 0, 1) * Mathf.Pi);
            _bob = Mathf.Lerp(_bob, lift / _feet.Count * 0.09f * _c.LegLength * (0.4f + _gaitEnergy), 1f - Mathf.Exp(-18f * dt));
            targetY += _bob - 0.012f * _gaitEnergy + Mathf.Sin(_time * 1.3f) * 0.006f;
        }
        else if (Swimming)
        {
            targetY += Mathf.Sin(_time * 1.6f) * 0.03f;
            pitch = PosturePitch * 0.4f;
            roll = Mathf.Sin(_time * 1.1f) * 0.03f;
        }
        float k = 1f - Mathf.Exp(-10f * dt);
        _bodyY = Mathf.Lerp(_bodyY, targetY, ras > 0f && targetY > _bodyY ? 1f - Mathf.Exp(-24f * dt) : k);
        _pitch = Mathf.Lerp(_pitch, pitch, k);
        _roll = Mathf.Lerp(_roll, roll, k);
        var basis = new Basis(Vector3.Back, _roll) * new Basis(Vector3.Right, _pitch);
        // Le tronc bascule autour de ses hanches : elles restent au-dessus des pieds en pente.
        var pos = new Vector3(0, _bodyY, _bodyZ) + new Basis(Vector3.Right, PosturePitch) * _hips - basis * _hips;
        _c.BodyPivot.Transform = new Transform3D(basis, pos - new Vector3(0, _crouch, 0));
        // Le bassin descend quand une patte en appui serait trop courte.
        float need = float.MinValue, low = 0f;
        var inv = xf.AffineInverse();
        foreach (var f in _feet)
        {
            f.Stretch = 0f;
            if (f.Stepping || Swimming || Airborne) continue;
            f.Stretch = Stretch(f.Leg, inv * f.Pos);
            need = Mathf.Max(need, f.Stretch + _crouch);
            // Et il remonte quand une patte serait écrasée (pied déjà sur la marche du dessus).
            float gap = f.RestGap + 0.4f * Mathf.Max(0f, f.Leg.Length - f.RestGap);
            low = Mathf.Max(low, -f.Stretch - gap - _crouch);
        }
        need = need > 0f ? Mathf.Min(need, 0.2f * _c.LegLength) : -Mathf.Min(low, 0.3f * _c.LegLength);
        if (ras > 0f) need = Mathf.Min(need, 0f);   // jamais de flexion qui enfonce le ventre
        float before = _crouch;
        _crouch = Mathf.Lerp(_crouch, need, 1f - Mathf.Exp(-(need > _crouch || need < 0f ? 40f : 7f) * dt));
        _c.BodyPivot.Position = pos - new Vector3(0, _crouch, 0);
        foreach (var f in _feet) if (f.Stretch > 0) f.Stretch -= _crouch - before;
        ApplyHeadLevel(_pitch);
    }

    /// <summary>De combien la hanche est trop haute pour que la patte touche « tip » (négatif : elle a du jeu).</summary>
    float Stretch(LegRig leg, Vector3 tip)
    {
        var hip = PartValidator.RelativeTransform(leg.Root, _c) * leg.Upper.Position;
        float s = leg.Scale, max = leg.Length * 0.998f;
        var ankle = tip - Basis.FromScale(new Vector3(leg.Mirror * s, s, s)) * new Basis(Vector3.Up, leg.Yaw) * leg.TipOffset;
        float flat = new Vector2(hip.X - ankle.X, hip.Z - ankle.Z).LengthSquared();
        return hip.Y - ankle.Y - Mathf.Sqrt(Mathf.Max(0f, max * max - flat));
    }

    void UpdateSecondary(float dt, float speed)
    {
        float amp = Mathf.DegToRad(5f + Mathf.Min(speed, 6f) * 2.2f);
        float freq = 1.4f + Mathf.Min(speed, 6f) * 0.9f;
        for (int i = 0; i < _c.TailSegments.Count; i++)
        {
            var seg = _c.TailSegments[i];
            seg.Rotation = new Vector3(0, Mathf.Sin(_time * freq - i * 0.9f) * amp * (0.6f + 0.3f * i), 0);
        }
    }

    /// <summary>Membres portés : ils pendent sans toucher le sol et balancent avec l'allure.</summary>
    void SolveArms(float speed)
    {
        float gait = Mathf.Clamp(speed / 3f, 0f, 1f);
        float freq = 2.2f + Mathf.Min(speed, 6f) * 1.1f;
        foreach (var arm in _c.Arms)
        {
            var hip = PartValidator.RelativeTransform(arm.Root, _c) * arm.Upper.Position;
            float len = arm.Length;
            float tipDrop = -arm.TipOffset.Y * arm.Scale;
            // Le bout du membre reste au-dessus du sol : le membre se replie s'il est trop long.
            float drop = Mathf.Max(hip.Y - 0.14f - tipDrop, len * 0.4f) + tipDrop;
            float phase = _time * freq + (arm.Left == arm.Front ? 0f : Mathf.Pi);
            float swing = Mathf.Sin(phase) * len * (0.05f + 0.2f * gait);
            float fold = arm.Front ? 0.16f : -0.08f;
            // L'orientation réglée au builder tourne le bras entier : le long du corps, tendu devant, levé.
            var reach = arm.Aim * new Vector3(0, -(len * 0.94f + tipDrop), len * fold + swing);
            reach.Y = Mathf.Max(reach.Y, -drop);
            SolveLeg(arm, hip + new Vector3(reach.X * arm.Mirror, reach.Y, reach.Z));
        }
    }

    Vector3 Ground(Vector3 world, float fallbackY)
    {
        if (GroundProbe != null)
        {
            var y = GroundProbe(world);
            return new Vector3(world.X, y ?? fallbackY, world.Z);
        }
        var w3d = _c.GetWorld3D();
        if (w3d != null && GroundMask != 0)
        {
            var from = new Vector3(world.X, fallbackY + 1.5f, world.Z);
            using var q = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Down * 4f, GroundMask);
            using var hit = w3d.DirectSpaceState.IntersectRay(q);
            if (hit.Count > 0) return hit["position"].AsVector3();
        }
        return new Vector3(world.X, fallbackY, world.Z);
    }

    /// <summary>IK deux os analytique. tip : cible du point de contact, espace créature.</summary>
    void SolveLeg(LegRig leg, Vector3 tip)
    {
        var rootT = PartValidator.RelativeTransform(leg.Root, _c);
        var hip = rootT * leg.Upper.Position;
        float s = leg.Scale;
        // Repère « à plat » de la patte : miroir du côté droit, puis lacet choisi au builder.
        var level = Basis.FromScale(new Vector3(leg.Mirror * s, s, s)) * new Basis(Vector3.Up, leg.Yaw);
        var levelInv = level.Inverse();
        var ankle = tip - level * leg.TipOffset;
        var d = levelInv * (ankle - hip);
        float l1 = leg.Knee.Length(), l2 = leg.Ankle.Length();
        float dist = Mathf.Clamp(d.Length(), Mathf.Abs(l1 - l2) + 1e-3f, (l1 + l2) * 0.999f);
        var dhat = d.LengthSquared() > 1e-8f ? d.Normalized() : Vector3.Down;
        var bend = new Vector3(0, 0, leg.BendSign);
        var perp = bend - dhat * bend.Dot(dhat);
        perp = perp.LengthSquared() > 1e-6f ? perp.Normalized() : Vector3.Up;
        float a1 = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
        float hgt = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a1 * a1));
        var knee = dhat * a1 + perp * hgt;
        var lowerDir = dhat * dist - knee;
        var q1 = new Basis(Arc(leg.Knee.Normalized(), knee.Normalized()));
        var q2 = new Basis(Arc(leg.Ankle.Normalized(), lowerDir.Normalized()));
        leg.Upper.Basis = (rootT.Basis.Inverse() * level * q1).Orthonormalized();
        leg.Lower.Basis = q1.Inverse() * q2;
        leg.Foot.Basis = q2.Inverse();
    }

    static Quaternion Arc(Vector3 from, Vector3 to)
    {
        float dot = from.Dot(to);
        if (dot > 0.99999f) return Quaternion.Identity;
        if (dot < -0.99999f) return new Quaternion(Vector3.Right, Mathf.Pi);
        var axis = from.Cross(to).Normalized();
        return new Quaternion(axis, Mathf.Acos(Mathf.Clamp(dot, -1f, 1f)));
    }
}
