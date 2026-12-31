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
    /// <summary>Une image sur N : allège les bêtes lointaines, dont les pas se lisent moins.</summary>
    public int Every = 1;
    int _skipped; double _skippedTime;
    /// <summary>Vrai quand la créature flotte : les pattes pagayent.</summary>
    public bool Swimming;
    /// <summary>Vrai en l'air (saut, chute) : les pattes se replient.</summary>
    public bool Airborne;
    /// <summary>Vrai en vol : ailes déployées, pattes repliées vers l'arrière.</summary>
    public bool Flying;
    /// <summary>Force du battement, de 0 (elle plane) à 1 (elle monte).</summary>
    public float Flap;
    /// <summary>Hauteur du sol (monde) sous un point ; null = lancer de rayon sur le masque GroundMask.</summary>
    public Func<Vector3, float?> GroundProbe;
    public uint GroundMask = 1;

    /// <summary>Tangage ajouté au corps pour égaliser pattes avant et arrière (radians).</summary>
    public float PosturePitch { get; private set; }
    public float RestHeight { get; private set; }
    public Vector3 Velocity { get; private set; }

    /// <summary>Tête tournée d'office (rad, vers la gauche), pour un portrait.</summary>
    public float Regard;

    /// <summary>Pose de portrait : avance de chaque pied sur sa place de repos (m), dans l'ordre avant gauche, avant droit, arrière gauche, arrière droit, puis milieu.</summary>
    public void Poser(float[] avance)
    {
        foreach (var f in _feet)
        {
            int i = (f.Leg.Front ? 0 : f.Leg.Mediane ? 4 : 2) + (f.Leg.Left ? 0 : 1);
            if (i < avance.Length) { f.HomeLocal.Z += avance[i]; f.Place = f.HomeLocal; }
        }
    }

    /// <summary>Un pied se pose (point, membre avant ?, allure en m/s) : pour le bruit des pas.</summary>
    public event System.Action<Vector3, bool, float> PiedPose;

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
        public float Ahead, Toe;       // avance du pied sur sa place (pattes), longueur d'orteil
        public Vector2 Pente; public bool Lue;   // pente du sol sous l'appui (dY/dX, dY/dZ du monde), relevée une fois par pas
        public Spring Roll, Tilt, Travers;       // déroulé du pied, puis inclinaison selon le sol, de long et de travers
        public Basis Assise = Basis.Identity; public Vector3 Place;   // pied incliné, dans le repère à plat de la patte ; place de repos sur cette pente (créature)
        public float Under;            // hauteur du sol sous le pied levé (monde)
        public float Serre;            // doigts refermés en l'air (échassiers), de 0 à 1
        public float Sol = float.NaN;  // sol relu sous le pied au repos (monde)
        public float Stretch;          // ce qui manque à la patte tendue pour atteindre son appui (m)
    }

    Creature _c;
    readonly List<FootState> _feet = new();
    Vector3 _lastPos;
    bool _started;
    float _time, _bodyY, _pitch, _roll, _bob, _swimPhase, _gaitEnergy, _bodyZ, _crouch, _crouchHold, _phase, _slant;
    bool _demesure;  // tailles poussées par le joueur
    float _calme = 1f;   // une tête énorme bouge moins à l'arrêt
    bool _inegal;    // une patte bien plus courte que la moyenne
    Vector3 _hips;   // milieu des hanches, repère du tronc
    bool _six;       // trois paires au sol

    /// <summary>État des pieds, pour le banc d'essai : patte, pas en cours, point d'appui voulu (monde).</summary>
    public IEnumerable<(LegRig leg, bool stepping, Vector3 target)> Feet => _feet.Select(f => (f.Leg, f.Stepping, f.Pos));

    public void Setup(Creature c) { foreach (var _ in SetupParPas(c)) { } }

    /// <summary>Le même réglage, en étapes courtes à étaler sur plusieurs images ; chacune dit son nom. L'ordre compte, et la bête ne doit pas vivre entre deux.</summary>
    public IEnumerable<string> SetupParPas(Creature c)
    {
        _c = c;
        _feet.Clear();
        // Le joueur a gonflé ou réduit les membres bien plus que le corps : posture et pattes ont droit à plus de souplesse.
        _demesure = c.Basse || Poussees(c.Blueprint);
        _calme = 1f / Mathf.Pow(Mathf.Max(1f, c.Blueprint.ScaleOf(Slots.Tete) * 0.9f), 0.8f);
        PrepareExtremes(); yield return "marche, extrêmes";
        foreach (var pas in SolvePosture()) yield return pas;
        PrepareNage(); yield return "marche, nage";
        PrepareAiles(); yield return "marche, ailes";
        PrepareMenace(); yield return "marche, menace";
        _hips = Vector3.Zero; _crouch = _crouchHold = 0; _crouchS = default;
        foreach (var leg in c.Legs) _hips += PartValidator.RelativeTransform(leg.Root, c.BodyPivot) * leg.Upper.Position / c.Legs.Count;
        _six = c.Legs.Any(l => l.Mediane);
        foreach (var leg in c.Legs)
        {
            var rootT = PartValidator.RelativeTransform(leg.Root, c);
            var hip = rootT * leg.Upper.Position;
            var off = leg.RestReach * leg.Scale;
            _feet.Add(new FootState
            {
                Leg = leg,
                HomeLocal = new Vector3(hip.X + off.X * leg.Mirror, 0, hip.Z + off.Z),
                Group = (_six ? !leg.Mediane : leg.Front) == leg.Left ? 0 : 1,   // à six : trépied
            });
        }
        if (_six) EcarteMilieu();
        yield return "marche, pieds";
        // Une seule paire d'appui : les pieds se placent sous le centre de masse, autant que la longueur des
        // pattes le permet (les genoux plient un peu), et la créature est centrée sur eux pour pivoter autour.
        _bodyZ = 0f; _slant = 0f;
        if (!_affale && _feet.Count > 0 && (_feet.All(f => f.Leg.Front) || _feet.All(f => !f.Leg.Front)))
        {
            float drop = _feet.Min(f => Mathf.Min(f.Leg.RestDrop, f.Leg.Length * 0.985f)), feet = _feet.Average(f => f.HomeLocal.Z);
            float shift = Mathf.Clamp(CreatureAssembler.CentreOfMass(c) - feet, -0.5f * drop, 0.5f * drop);
            foreach (var f in _feet) f.HomeLocal.Z += shift;
            _slant = Mathf.Abs(shift) / drop;   // pattes déjà obliques : les enjambées raccourcissent
            RestHeight -= drop - Mathf.Sqrt(drop * drop - shift * shift);
            _libre |= _slant > 0.3f;   // une tête énorme a déjà mis les pattes à l’oblique : elles ont droit aux règles des bêtes délirantes
            _bodyY = RestHeight;
            _bodyZ = -(feet + shift);
            foreach (var f in _feet) f.HomeLocal.Z += _bodyZ;
            c.BodyPivot.Position = new Vector3(0, RestHeight, _bodyZ);
        }
        yield return "marche, aplomb";
        // Patte repliée (trop longue pour ce corps) : le pied vient sous le genou, sinon le canon part à l'oblique.
        foreach (var f in _feet)
        {
            float dist = RestHip(f.Leg), full = f.Leg.RestDrop;
            if (dist > full * 0.97f || Ecarte(f, dist, full)) continue;
            f.HomeLocal.Z += f.Leg.BendSign * 0.5f * Mathf.Min(0.3f * full, 0.5f * Mathf.Sqrt(full * full - dist * dist));
        }
        foreach (var f in _feet) f.Place = f.HomeLocal;
        foreach (var f in _feet) f.RestGap = Mathf.Max(0f, -Stretch(f.Leg, f.HomeLocal));
        yield return "marche, appuis";
        foreach (var pas in SetupLife()) yield return pas;
        BorneFlexion(); yield return "marche, flexion";
        PorteHaut(); yield return "marche, tête haute";
        foreach (var pas in BorneCou()) yield return pas;
        PrepareTentacules(); yield return "marche, tentacules";
        PrepareAntennes(); PreparePetales(); yield return "marche, antennes";
        PreparePatins(); yield return "marche, patins";
        PrepareFile(); yield return "marche, file";
        foreach (var pas in PrepareVoile()) yield return pas;
        PrepareRive(); yield return "marche, rive";
        foreach (var pas in PrepareMuseau()) yield return pas;
        PrepareGreffe();
        if (_soudee) _flexionMax = Mathf.Min(_flexionMax, 0.32f);   // ses pinces portent la nourriture à la bouche : elle ne bascule pas dessus
    }

    /// <summary>
    /// Patte démesurée pour ce corps : au lieu de s'écraser sous lui, elle s'ouvre comme celle d'une araignée ou d'un criquet,
    /// genou haut, pied loin devant et de côté. Faux si la patte n'est pas assez longue pour cela.
    /// </summary>
    bool Ecarte(FootState f, float dist, float full)
    {
        var leg = f.Leg;
        // Une patte que le joueur a gonflée plus que le reste s'ouvre plus tôt ; les bêtes d'origine gardent leur aplomb.
        var bp = _c.Blueprint; float moi = bp.ScaleOf(Slots.Membres[leg.Rang]), autre = Mathf.Min(bp.ScaleOf(Slots.Corps), leg.Mediane ? Mathf.Min(bp.ScaleOf(Slots.Avant), bp.ScaleOf(Slots.Arriere)) : bp.ScaleOf(leg.Front ? Slots.Arriere : Slots.Avant));
        float gonfle = Mathf.SmoothStep(1.15f, 1.5f, moi / autre);
        float w = Mathf.SmoothStep(Mathf.Lerp(0.72f, 0.97f, gonfle), Mathf.Lerp(0.45f, 0.75f, gonfle), dist / full);
        if (w < 0.02f || leg.Souple) return false;
        if (leg.Front) leg.BendSign = 1f;   // le coude passe devant : replié vers l'arrière, il toucherait le sol
        float corde = full * (leg.Front ? 0.87f : 0.82f), loin = Mathf.Sqrt(Mathf.Max(0f, corde * corde - dist * dist)) * w;
        leg.Ecartee = true;
        leg.Ouvre = leg.BendSign > 0 ? (leg.Front ? 1.05f : 0.7f) * w : 0f;
        float cote = leg.BendSign > 0 ? leg.Ouvre : 0.45f * w;
        f.HomeLocal += new Vector3(Mathf.Sin(cote) * leg.Mirror, 0, Mathf.Cos(cote) * leg.BendSign) * loin;
        return true;
    }

    float RestHip(LegRig l) => (PartValidator.RelativeTransform(l.Root, _c) * l.Upper.Position).Y;

    /// <summary>Hauteur et tangage du tronc pour que chaque paire de pattes touche le sol (spec §5.2).</summary>
    IEnumerable<string> SolvePosture()
    {
        var c = _c;
        c.BodyPivot.Transform = Transform3D.Identity;
        foreach (var leg in c.Legs.Concat(c.Arms).Concat(c.Fins))
        {
            var rt = PartValidator.RelativeTransform(leg.Root, c.BodyPivot);
            leg.Scale = Mathf.Abs(rt.Basis.Scale.Y);
            leg.RestDrop = Descente(leg);
        }
        Vector3 Hip(LegRig l) => PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position;
        var front = c.Legs.Where(l => l.Front).ToList();
        var hind = c.Legs.Where(l => l.Hind).ToList();
        float pitch = 0f, height; _affale = false;
        if (front.Count > 0 && hind.Count > 0)
        {
            var s = Hip(front[0]); var h = Hip(hind[0]);
            float df = front[0].RestDrop, dh = hind[0].RestDrop;
            pitch = Tangage(s, h, df, dh, _libre);
            float hf = df - (s.Y * Mathf.Cos(pitch) - s.Z * Mathf.Sin(pitch));
            float hh = dh - (h.Y * Mathf.Cos(pitch) - h.Z * Mathf.Sin(pitch));
            height = Mathf.Min(hf, hh);   // les pattes trop longues plient
            // Milieu rapetissé par le joueur : le tronc s'abaisse un peu pour qu'il touche encore.
            foreach (var l in c.Legs) if (l.Mediane) { var m = Hip(l); height = Mathf.Min(height, Mathf.Max(0.88f * height, Mathf.Max(l.RestDrop, l.Droite * l.Scale) - (m.Y * Mathf.Cos(pitch) - m.Z * Mathf.Sin(pitch)))); }
        }
        else if (Affale(out pitch, out height)) { }   // nageoires en appui à l'autre bout
        else if (c.Legs.Count > 0)
        {
            var l = c.Legs[0];
            height = l.RestDrop - Hip(l).Y;
        }
        else height = c.Suspendue ? Suspend() : 0f;   // sans pattes : le ventre repose au sol, sauf sous une voile

        yield return "marche, posture";
        // Le ventre ne doit pas traverser le sol.
        if (c.Parts.TryGetValue(Slots.Corps, out var body))
        {
            bool rampe = c.Legs.Count == 0 && c.QueueSouple && !c.Suspendue;   // un petit corps redescend aussi jusqu'au sol
            float low = rampe ? float.MaxValue : 0f;
            _belly.Clear();
            var under = new Dictionary<int, Vector3>();
            var rot = new Transform3D(new Basis(Vector3.Right, pitch), Vector3.Zero);
            foreach (var m in body.FindChildren("*", "MeshInstance3D", false, false).Cast<MeshInstance3D>())
            {
                // Vrais sommets : la boîte d'un corps incliné descend bien plus bas que le ventre.
                var t = rot * PartValidator.RelativeTransform(m, c.BodyPivot);
                for (int k = 0; k < m.Mesh.GetSurfaceCount(); k++)
                {
                    var pts = m.Mesh.SurfaceGetArrays(k)[(int)Mesh.ArrayType.Vertex].AsVector3Array(); yield return "marche, sommets"; int fait = 0;
                    foreach (var v in pts)
                    {
                        var p = t * v;
                        low = Mathf.Min(low, p.Y);
                        int bin = Mathf.RoundToInt(p.Z * 7f);
                        if (!under.TryGetValue(bin, out var q) || p.Y < q.Y) under[bin] = p;
                        if (++fait % 3000 == 0) yield return "marche, ventre";
                    }
                }
                yield return "marche, ventre";
            }
            // Sans pattes, la tête repose au sol comme le tronc : plus grosse que lui, c'est elle qui le soulève.
            if (rampe)
            {
                foreach (var cle in new[] { Slots.Cou, Slots.Tete, Slots.Bouche })
                    if (c.Parts.TryGetValue(cle, out var piece)) foreach (var m in SeamFuser.OwnMeshes(piece)) { var t = rot * PartValidator.RelativeTransform(m, c.BodyPivot); low = Mathf.Min(low, Surface.Flesh(m.Mesh).Select(v => (t * v).Y).DefaultIfEmpty(0).Min()); }
                height = 0.013f - low;
            }
            else height = Mathf.Max(height, (_demesure ? 0.09f : 0.02f) - low);
            // Corps bas sur pattes : on surveillera ces points sous le ventre pendant la marche.
            if (_libre) { yield return "marche, hauteur"; foreach (var pas in VentreLarge(body, rot)) yield return pas; }
            else if (height + low < 0.45f) foreach (var p in under.Values) _belly.Add(rot.Inverse() * p);
        }
        PosturePitch = pitch;
        RestHeight = height;
        _bodyY = height; _pitch = pitch; _roll = 0;
        c.BodyPivot.Transform = new Transform3D(new Basis(Vector3.Right, pitch), new Vector3(0, height, 0));
        ApplyHeadLevel(pitch); yield return "marche, hauteur";
        LiftTail(); yield return "marche, queue";
    }

    /// <summary>Relève la queue si elle traverserait le sol (longue queue sur corps bas ou dressé).</summary>
    void LiftTail()
    {
        if (!_c.Parts.TryGetValue(Slots.Queue, out var tail)) return;
        if (_c.QueueSouple) { _queueSol = _c.TailBase; CreatureAssembler.ApplyRotation(tail, _c.TailBase); return; }   // elle se pose seule (Ondule)
        // Tronc incliné : la queue pend et rattrape l'essentiel de la pente au lieu de pointer dans l'axe.
        CreatureAssembler.ApplyRotation(tail, new Quaternion(Vector3.Right, -PosturePitch * 0.8f) * _c.TailBase);
        LaissePendre(tail);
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
            _tailLow = low < 0.10f;
            float deficit = 0.025f - low;   // une queue peut reposer au sol (varan), pas le traverser
            if (low == float.MaxValue || deficit <= 0.005f) break;
            tail.RotateX(Mathf.Min(Mathf.Atan2(deficit, reach) * 1.15f, 0.5f));
        }
        // Marin : la queue garde sa forme dans l'eau ; elle ne se relève qu'échouée (SolveFins).
        _queueSol = tail.Quaternion;
        if (_c.Aquatique) CreatureAssembler.ApplyRotation(tail, _c.TailBase);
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
        _dt = 0;
        foreach (var f in _feet) SolveLeg(f.Leg, f.HomeLocal);
        SolveArms(0f, 0f);
        PoseTentacules(); PosePatins(); PoseAntennes(); PoseFileRepos(); PoseVoile();
        _c.Living.Commit();
    }

    /// <summary>Le monde a bougé d'un bloc autour de la créature : appuis et vitesses mémorisés suivent, sans déclencher de pas.</summary>
    public void Rebase(Transform3D t)
    {
        foreach (var f in _feet) { float y = f.Pos.Y; f.Pos = t * f.Pos; f.Sol += f.Pos.Y - y; f.From = t * f.From; f.To = t * f.To; f.LastHome = t * f.LastHome; f.HomeVel = t.Basis * f.HomeVel; }
        _lastPos = t * _lastPos; _lastOy = _lastPos.Y; Velocity = t.Basis * Velocity;
        _reachAt = t * _reachAt;
        _capVu += Mathf.Atan2(t.Basis.Z.X, t.Basis.Z.Z); if (_file.Length > 0) System.Array.Fill(_fileSol, float.NaN);
        if (_strikeAt is { } s) _strikeAt = t * s;
        foreach (var p in _patins) { p.Appui = t * p.Appui; p.De = t * p.De; p.Vers = t * p.Vers; p.Avant = t * p.Avant; p.Allure = t.Basis * p.Allure; }
        foreach (var b in _guets) for (int i = 0; i < b.D.Length; i++) { b.D[i] = t.Basis * b.D[i]; b.V[i] = t.Basis * b.V[i]; }
        foreach (var b in _brins) { b.Appui = t * b.Appui; b.De = t * b.De; b.A = t * b.A; b.Avant = t * b.Avant; b.Allure = t.Basis * b.Allure; for (int i = 0; i < b.D.Length; i++) { b.D[i] = t.Basis * b.D[i]; b.V[i] = t.Basis * b.V[i]; } }
    }

    public override void _Process(double delta)
    {
        if (_c == null || !Animated || !_c.IsInsideTree()) return;
        if (Every > 1) { _skippedTime += delta; if (++_skipped < Every) return; delta = _skippedTime; }
        _skipped = 0; _skippedTime = 0;
        float dt = (float)delta;
        if (dt <= 0) return;
        _time += dt; _dt = Mathf.Min(dt, 0.05f);
        var xf = _c.GlobalTransform; if (_arrive) Atterrit(xf);
        if (!_started)
        {
            _started = true; _lastPos = xf.Origin;
            foreach (var f in _feet) { f.Pos = Ground(xf * f.Place, xf.Origin.Y); f.Stepping = false; }
        }
        var rawVel = (xf.Origin - _lastPos) / dt;
        _lastPos = xf.Origin;
        if (rawVel.Length() > 60f) { _dt = 0; rawVel = Vector3.Zero; foreach (var f in _feet) f.Pos = Ground(xf * f.Place, xf.Origin.Y); }
        Velocity = Velocity.Lerp(rawVel, 1f - Mathf.Exp(-12f * dt));
        var velH = new Vector3(Velocity.X, 0, Velocity.Z);
        float speed = velH.Length();

        if (Swimming || Airborne) UpdateFloating(xf, dt, speed);
        else UpdateSteps(xf, dt);

        UpdateMenace(dt, speed);
        UpdateLife(xf, dt, speed);
        UpdateGestures(xf, dt);
        UpdateBody(xf, dt, speed);
        FinishHead(dt);
        var inv = xf.AffineInverse();
        foreach (var f in _feet) { float roule = FootPitch(f, dt); Incline(f, xf, dt); SolveLeg(f.Leg, inv * f.Pos, roule, f.Toe, f.Assise); }
        Doigts(dt);
        SolveArms(speed, dt);
        UpdateSecondary(dt, speed);
        UpdateTentacules(xf, dt, speed); UpdatePatins(xf, dt); UpdatePinces(dt);
        UpdateAntennes(xf, dt); UpdatePetales(dt); UpdateVoile(dt, speed);
        _c.Living.Dt = dt; _c.Living.Commit();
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
        float leg = Mathf.Max(0.12f, _feet.Average(f => Mathf.Min(f.Leg.RestDrop, f.Leg.Length * 1.05f)));   // un pied épais n'allonge pas la foulée
        // Membres très inégaux : la foulée est celle que les plus courts savent tenir.
        float courte = _feet.Min(f => Mathf.Min(f.Leg.RestDrop, f.Leg.Length * 1.05f));
        _inegal = courte * 1.3f < leg; if (_inegal) leg = Mathf.Max(0.12f, courte * 1.3f);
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
        // Au-delà du trot, un quadrupède haut sur pattes passe au galop ; un corps long et bas reste au trot.
        bool four = !_six && _feet.Any(f => f.Leg.Front) && _feet.Any(f => !f.Leg.Front);
        _gallop = Mathf.MoveToward(_gallop, four && moving ? Mathf.SmoothStep(1.55f, 2.0f, gait) * (1f - Mathf.SmoothStep(1.6f, 2.1f, _elong)) : 0f, dt * 2.5f);
        _gaitEnergyFast = Mathf.MoveToward(_gaitEnergyFast, moving ? 1f : 0f, dt * 6f);
        float duty = _six ? Mathf.Lerp(Mathf.Lerp(0.72f, 0.60f, trot), 0.40f, run) : Mathf.Lerp(Mathf.Lerp(0.66f, 0.54f, trot), 0.32f, run);   // part du cycle au sol
        float half = leg * Mathf.Min(0.52f, 0.20f + 0.20f * gait) * (1f - _slant);             // demi-longueur d'appui
        // En côte, la foulée raccourcit et les pieds s'engagent plus haut : derrière, le sol se dérobe et la patte manquerait de longueur.
        // En forte descente c'est devant qu'il se dérobe : à quatre pattes, les pieds se posent plus près de l'aplomb.
        _cote.Step(moving ? Mathf.Clamp(Velocity.Y / Mathf.Max(0.5f, new Vector2(Velocity.X, Velocity.Z).Length()), -0.9f, 0.9f) : 0f, 6f, dt);
        bool deux = _feet.Count <= 2; float pente = Mathf.Clamp(_cote.X, -0.6f, 0.6f), cote = Mathf.Max(pente, (deux ? -1.1f : -0.4f) * pente);   // sur deux pattes, elle descend à petits pas
        half *= 1f - (deux ? 1f : 0.75f) * cote;
        var engage = new Vector3(Velocity.X, 0, Velocity.Z).LimitLength(1f) * ((deux ? 0.40f * Mathf.Max(0f, pente) : (_inegal && _libre ? 0.75f : 0.30f) * Mathf.Max(0f, pente) + 0.60f * Mathf.Min(0f, pente + 0.30f)) * leg);
        if (_six) half = Mathf.Clamp(0.62f * _entraxe, Mathf.Lerp(0.65f, 0.85f, run) * half, half);     // les pattes d'un même flanc ne se marchent pas dessus
        float period = Mathf.Clamp(2f * half / (Mathf.Max(pace, 0.12f) * duty), 0.16f, 1.6f);
        // Course d'un petit bipède en côte : la cadence plafonne, et le pied resterait planté plus loin que la patte n'atteint. Il se relève plus tôt, mais seulement à la course : au pas, un pied reste toujours au sol.
        float penche = Mathf.Max(_cote.X, 1.5f * Mathf.Abs(_roll) - 0.06f);   // en travers, le pied d'aval manque de longueur de la même façon
        if (deux && moving && penche > 0.02f) duty = Mathf.Lerp(duty, Mathf.Clamp(2f * half / (pace * period), Mathf.Min(duty, Mathf.Max(0.034f / period, 0.47f * (1f - run))), duty), Mathf.SmoothStep(0.02f, 0.2f, penche));
        float swing = 1f - duty, stance = duty * period;
        if (moving) _phase = Mathf.PosMod(_phase + dt / period, 1f);

        foreach (var f in _feet)
        {
            var home = xf * f.Place;
            if (PoserPatte(f, xf) || Martele(f, xf)) continue;
            if (f.Stepping)
            {
                f.T += dt / f.Duration;
                float left = Mathf.Max(0f, 1f - f.T) * f.Duration;
                var reach = f.HomeVel * (stance * 0.5f);
                f.To = Ground(home + f.HomeVel * left + (moving ? reach.LimitLength(half * 1.1f) + engage : Vector3.Zero), xf.Origin.Y);
                float t = Mathf.Clamp(f.T, 0, 1);
                float e = t * t * (3 - 2 * t);
                var p = f.From.Lerp(f.To, e);
                // Le pied monte vite puis redescend en s'allongeant ; plus haut quand l'allure s'anime.
                p.Y += Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(t, 0.85f) * Mathf.Pi)), 1.4f) * Mathf.Clamp((0.09f + 0.08f * trot + 0.04f * run + LeverHaut(run)) * (_inegal ? Mathf.Min(leg, Mathf.Min(f.Leg.RestDrop, f.Leg.Length)) : leg) * (_elong > 1.6f ? 0.8f : 1f), 0.03f, 0.3f);   // une patte courte ne lève pas le pied à hauteur des longues : son genou claquerait
                f.Under = Ground(p, xf.Origin.Y).Y;
                if (_six) f.Under = Mathf.Max(f.Under, Ground(p + f.HomeVel * 0.03f, xf.Origin.Y).Y);   // levers plus brefs : le pied voit venir la marche
                p.Y = Mathf.Max(p.Y, f.Under);   // passe par-dessus une marche ou une bosse
                if (!_six) p = Contremarche(f, p, dt, xf.Origin.Y);
                f.Pos = p;
                if (f.T >= 1f)
                {
                    f.Stepping = false; f.Pos = f.To; if (!f.Leg.Raide) PiedPose?.Invoke(f.To, f.Leg.Front, Velocity.Length());
                }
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
                if ((ph < 0.6f || late) && !(_libre && AttendLAutre(f, run))) Lift(f, swing * period * (ph < 0.6f ? 1f - ph : 0.8f));
            }
            else
            {
                // À l'arrêt, les pieds mal placés reviennent un par un ; ceux que le sol ne porte plus, ou qu'il a recouverts, aussi.
                f.IdleTimer = dist > 0.04f + 0.06f * leg || Decolle(f, xf, dt) ? f.IdleTimer + dt : 0f;
                if (f.IdleTimer > 0.2f && (_six ? _feet.Count(o => o.Stepping) < 2 : !_feet.Any(o => o.Stepping))) Lift(f, 0.24f);
            }
        }
    }

    static void Lift(FootState f, float duration)
    {
        f.Stepping = true; f.T = 0; f.Lue = false; f.Sol = float.NaN; f.From = f.Pos; f.Under = f.Pos.Y; f.IdleTimer = 0;
        f.Duration = Mathf.Max(0.07f, duration);
    }

    /// <summary>Décalage d'une patte dans le cycle : du pas à quatre temps (0) au trot diagonal (1).</summary>
    float Offset(LegRig leg, float trot)
    {
        if (_six) return Vague(leg, trot);
        bool biped = _feet.Count <= 2;
        // Galop : les deux postérieurs poussent presque ensemble, puis les deux antérieurs reçoivent.
        if (biped || !leg.Front) return leg.Left ? 0f : 0.5f - (biped ? 0f : 0.37f * _gallop);
        return Mathf.Lerp(leg.Left ? 0.25f : 0.75f, leg.Left ? 0.5f : 1f, trot) - (leg.Left ? 0.06f : 0.44f) * _gallop;
    }

    void UpdateFloating(Transform3D xf, float dt, float speed)
    {
        _swimPhase += dt * (Swimming ? Cadence(speed) : 0f);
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
                // Replié en l'air. Un oiseau range ses serres sous le ventre, à la naissance de la queue : plus loin, elles la perceraient.
                float haut = _eventail ? -0.46f : 0.36f, loin = _eventail ? 0.10f : 0.35f;
                local.Y = RestHeight - len * (Flying ? f.Leg.Front ? 0.62f : 0.48f - haut * _dive : 0.8f);
                local.Z += (f.Leg.Mediane && !Flying ? 0f : f.Leg.Front ? Flying ? -0.1f : 0.2f : Flying ? -0.72f - loin * _dive : -0.2f) * len;
                // Des échasses ne se replient pas : le genou crèverait le dos. Elles traînent, tendues, sous la queue.
                if (_eventail && Flying && !f.Leg.Front && !f.Leg.Mediane) local = local.Lerp(new Vector3(local.X, RestHeight - 0.62f * len, f.HomeLocal.Z - 1.45f * len), Echasse(f.Leg, _c.BodyLength));
            }
            var target = xf * local;
            // Un oiseau tient ses serres à leur place : retardées dans le monde, elles traîneraient à l'horizontale, dans la queue.
            f.Pos = f.Pos.Lerp(target, Mathf.Max(1f - Mathf.Exp(-14f * dt), _eventail ? _wingFly * _wingFly : 0f));
            f.Stepping = false;
        }
    }

    Spring _crouchS, _climbV, _rise, _pitchS, _rollS;
    float _lastOy, _bodyV, _dt;
    bool _afoot;
    readonly List<Vector3> _belly = new();   // points bas du corps (repère du pivot), si le ventre est près du sol

    void UpdateBody(Transform3D xf, float dt, float speed)
    {
        float targetY = RestHeight, pitch = PosturePitch, roll = 0f, ras = 0f;
        bool leaned = false;
        // Geste : l'avant-train plonge, le tronc avance sur ses appuis.
        bool pair = !_affale && _feet.Count > 0 && (_feet.All(f => f.Leg.Front) || _feet.All(f => !f.Leg.Front));
        float bowed = Bowing * (pair ? 0.55f : 0.26f), couchee = Affaissement(dt), dip = Bowing * (_soudee ? 1.55f : 0.20f) * _legLen + couchee;
        if (!Swimming && !Airborne && _feet.Count > 0)
        {
            float oy = xf.Origin.Y; LitLaMontee();
            float Avg(Func<FootState, bool> sel)
            {
                float s = 0; int n = 0;
                foreach (var f in _feet) if (sel(f)) { s += SousSaPlace(f, xf) - oy; n++; }
                return n > 0 ? s / n : float.NaN;
            }
            float all = Avg(_ => true);
            float fr = Avg(f => f.Leg.Front), hd = Avg(f => f.Leg.Hind);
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
                float zh = _feet.Where(f => f.Leg.Hind).Average(f => f.HomeLocal.Z);
                if (Mathf.Abs(zf - zh) > 0.05f) pitch -= Mathf.Clamp(Mathf.Atan((fr - hd) / (zf - zh)), -0.75f, 0.75f);
            }
            if (!float.IsNaN(lf) && !float.IsNaN(rt))
            {
                float w = Mathf.Max(0.2f, _feet.Max(f => f.HomeLocal.X) - _feet.Min(f => f.HomeLocal.X));
                // Deux pattes : en côte, le pied de devant est plus haut que l'autre sans que le sol penche de côté.
                // Le dévers se lit donc sous les places de repos, à la même hauteur de pente.
                float side = _feet.Count > 2 ? lf - rt
                    : _feet.Sum(f => (f.Leg.Left ? 1f : -1f) * Ground(xf * f.HomeLocal, oy).Y);
                roll = Mathf.Clamp(Mathf.Atan(side / w), -0.75f, 0.75f) * Devers;
            }
            if (_feet.Count <= 2) pitch += PenteBipede(xf);
            // La pente du sol ne se lit qu'une fois : portée aussi par ses nageoires, elle la lit entre elles et ses pattes. Au bout du compte,
            // posture et pente réunies ne dressent jamais le tronc au-delà de 52°, sauf si sa posture de repos l'est déjà davantage.
            pitch += _affale ? PenteAffalee(xf, all) : Grappe ? PentePatins(xf) : PenteVentre(xf, pair);
            float dresse = Mathf.Max(0.90f, Mathf.Abs(PosturePitch)); pitch = Mathf.Clamp(pitch, -dresse, dresse);
            if (_libre) pitch = Mathf.Clamp(pitch, _pitch - 0.2f, _pitch + 0.2f);
            _pitchS.X = _pitch; _pitch = _pitchS.Step(pitch, (_feet.Count > 2 ? 10f : 8f) * Bascule(), dt); leaned = true;
            // Ventre au ras du sol : il se soulève par-dessus marches et bosses au lieu de les traverser.
            if (_libre && _belly.Count > 0) { ras = VentreDevant(xf, targetY, bowed, dip, speed); targetY += ras; }
            else if (_belly.Count > 0)
            {
                var lean = new Basis(Vector3.Right, _pitch + _lifePitch + bowed);
                // Même bascule autour des hanches que plus bas : elle monte ou descend tout le tronc.
                var tilt = new Basis(Vector3.Right, PosturePitch) * _hips - lean * _hips + new Vector3(0, -dip, _bodyZ);
                float marge = 0.04f, avance = _affale ? 0.05f * speed : 0.18f * speed;
                float monte = _affale ? 0f : Mathf.Clamp(_cote.X, 0f, Mathf.Max(0f, Velocity.Y / Mathf.Max(0.3f, speed))) * avance;   // une côte déjà prise n'est pas une marche : sans quoi elle court en l'air
                foreach (var b in _belly)
                {
                    var p = lean * b + tilt;
                    // Un peu en avant : le corps commence à monter avant d'être sur la marche.
                    ras = Mathf.Max(ras, Ground(xf * new Vector3(0, 0, p.Z + avance), oy).Y - oy - monte + marge - (targetY + p.Y));
                    ras = Mathf.Max(ras, Ground(xf * new Vector3(0, 0, p.Z), oy).Y - oy + marge - (targetY + p.Y));
                }
                ras = Mathf.Min(ras, 0.35f);
                targetY += ras;
            }
            // Rebond de la foulée et respiration.
            _gaitEnergy = Mathf.Lerp(_gaitEnergy, Mathf.Clamp(speed / 3f, 0, 1), 1f - Mathf.Exp(-6f * dt));
            float lift = 0;
            foreach (var f in _feet) if (f.Stepping) lift += Mathf.Sin(Mathf.Clamp(f.T, 0, 1) * Mathf.Pi);
            _bob = Mathf.Lerp(_bob, lift / _feet.Count * 0.09f * _c.LegLength * (0.4f + _gaitEnergy), 1f - Mathf.Exp(-18f * dt));
            targetY += _bob - 0.012f * _gaitEnergy;
        }
        else if (_c.Suspendue && !Airborne && !Swimming) TroncSuspendu(xf, dt, speed, ref targetY, ref pitch, ref roll);
        else if (_serpent && !Swimming && !Airborne) TroncAuSol(xf, ref targetY, ref pitch);
        else if (Flying)
        {
            // Le tronc monte quand les ailes descendent.
            targetY -= Mathf.Sin(_wingBeat - 0.6f) * 0.05f * _c.LegLength * _wingPush;
            pitch = PosturePitch * 0.3f + Couche;
        }
        else if (Swimming)
        {
            targetY += Mathf.Sin(_time * 1.6f) * 0.03f;
            pitch = PosturePitch * 0.4f + _axeTronc * _croise - (_plate ? 0.05f + 0.05f * _ardeur : 0f) * _caudale * Mathf.Sin(_swimPhase * 0.9f + 0.6f);
            roll = Mathf.Sin(_time * 1.1f) * 0.03f;
        }
        // Hauteur du tronc : inertie dans le monde, pas dans le repère de la créature, qui suit le sol par à-coups.
        float climb = xf.Origin.Y - _lastOy;
        _lastOy = xf.Origin.Y;
        if (Swimming || Airborne || !_afoot || Mathf.Abs(climb) > 0.5f) climb = 0f;
        _afoot = !Swimming && !Airborne;
        _climbV.Step(climb / dt, 10f, dt);
        _rise.X = _bodyY - climb - (targetY - _climbV.X * dt);
        _rise.V = _bodyV - _climbV.X;
        _rise.Step(0f, _libre ? Reprise(_rise.X) : ras > 0f && _rise.X < 0f ? (_feet.Count > 2 ? 45f : 34f) : _feet.Count > 2 ? 12f : 9f, dt);
        _bodyY = targetY + _rise.X; _bodyV = _climbV.X + _rise.V;
        if (!leaned) { _pitchS.X = _pitch; _pitch = _pitchS.Step(pitch, 10f, dt); }
        if (_libre) roll = Mathf.Clamp(roll, _roll - 0.2f, _roll + 0.2f);   // comme le tangage : un pied qui change de marche ne jette pas la tête de côté
        _rollS.X = _roll; _roll = _rollS.Step(roll, 10f * Bascule(), dt);
        var basis = new Basis(Vector3.Up, _lifeYaw) * new Basis(Vector3.Back, _roll + _lifeRoll) * new Basis(Vector3.Right, _pitch + _lifePitch + bowed);
        // Le tronc bascule autour de ses hanches : elles restent au-dessus des pieds en pente.
        var pos = new Vector3(_lifeX, _bodyY + _lifeY - dip, _bodyZ + _lunge.X) + new Basis(Vector3.Right, PosturePitch) * _hips - basis * _hips;
        _c.BodyPivot.Transform = new Transform3D(basis, pos - new Vector3(0, _crouch, 0));
        // Le bassin descend quand une patte en appui serait trop courte.
        float need = float.MinValue, low = 0f, fold = float.MaxValue, tire = float.MinValue;
        var inv = xf.AffineInverse();
        foreach (var f in _feet)
        {
            f.Stretch = 0f;
            if (Swimming || Airborne) continue;
            if (_feet.Count <= 2 || _inegal || _libre || f.Leg.Mediane || _elong > 1.6f) fold = Mathf.Min(fold, _crouch - Squash(f, inv * new Vector3(f.Pos.X, f.Stepping ? f.Under : f.Pos.Y, f.Pos.Z)));
            if (f.Stepping && (_libre || _greffe)) fold = Mathf.Min(fold, _crouch - Serre(f, xf, inv));
            if (f.Stepping) continue;
            f.Stretch = Stretch(f.Leg, inv * f.Pos, f.Assise, f.Roll.X, f.Toe);
            need = Mathf.Max(need, f.Leg.Mediane ? Mathf.Min(f.Stretch + _crouch, 0.2f * _c.LegLength) : f.Stretch + _crouch);   // le milieu suit, il ne tire pas le tronc à terre
            if (_libre && !f.Leg.Mediane) tire = Mathf.Max(tire, f.Stretch + _crouch - 0.45f * f.Leg.Length);   // de combien elle peut encore s'étirer
            // Et il remonte quand une patte serait écrasée (pied déjà sur la marche du dessus).
            float gap = f.RestGap + 0.4f * Mathf.Max(0f, f.Leg.Length - f.RestGap) + couchee;   // couchée, elle plie les pattes à fond
            low = Mathf.Max(low, -f.Stretch - gap - _crouch);
        }
        need = need > 0f ? Mathf.Min(need, (_belly.Count == 0 ? 0.32f : 0.26f) * _c.LegLength) : -Mathf.Min(low, 0.3f * _c.LegLength);
        // La flexion tient d'une foulée à l'autre au lieu de céder à chaque pose : le tronc file droit.
        _crouchHold = need >= _crouchHold ? need : Mathf.Lerp(_crouchHold, need, 1f - Mathf.Exp((_libre && Velocity.Length() < 0.05f ? -4f : -1.6f) * dt));   // arrêtée, une bête démesurée se redresse d’un trait
        if (low > 0f) _crouchHold = Mathf.Min(_crouchHold, Mathf.Max(need, 0f));
        need = low > 0f ? need : _crouchHold;
        // Ni plus bas que la patte la plus repliée : au-delà, c'est le pied qui passerait sous le sol.
        need = Mathf.Min(need, Mathf.Max(fold, Mathf.Max(-0.3f * _c.LegLength, Mathf.Min(tire, 0f))));   // se hisser pour une patte trop pliée, mais sans arracher du sol la plus courte
        if (ras > 0f) need = Mathf.Min(need, 0f);   // jamais de flexion qui enfonce le ventre
        if (_libre && _belly.Count > 0) need = Mathf.Min(need, Mathf.Max(0f, _jeu));
        float before = _crouch;
        if (Swimming || Airborne) { need = 0f; _crouchHold = 0f; }
        if (_libre) need = Mathf.Clamp(need, _crouch - 0.12f, _crouch + 0.12f);   // pas d'à-coup : un grand bassin se baisse ou se hisse en plusieurs images
        _crouch = _crouchS.Step(need, need < 0f ? 17f : 15f, dt);
        _c.BodyPivot.Position = pos - new Vector3(0, _crouch, 0);
        foreach (var f in _feet) if (f.Stretch > 0) f.Stretch -= _crouch - before;
    }

    /// <summary>De combien la hanche est trop haute pour que la patte touche « tip » (négatif : elle a du jeu).</summary>
    float Stretch(LegRig leg, Vector3 tip, Basis? assise = null, float roll = 0f, float toe = 0f)
    {
        var hip = PartValidator.RelativeTransform(leg.Root, _c) * leg.Upper.Position;
        float s = leg.Scale, max = leg.Length * 0.985f;
        var ankle = tip + Basis.FromScale(new Vector3(leg.Mirror * s, s, s)) * new Basis(Vector3.Up, leg.Lacet) * AnkleOf(leg, assise ?? Basis.Identity, roll, toe, out _);
        float flat = new Vector2(hip.X - ankle.X, hip.Z - ankle.Z).LengthSquared();
        return hip.Y - ankle.Y - Mathf.Sqrt(Mathf.Max(0f, max * max - flat));
    }

    /// <summary>Plus courte distance hanche-cheville (m, repère de la patte) : le genou ne se ferme pas davantage.</summary>
    static float Folded(LegRig leg)
    {
        float l1 = leg.Knee.Length(), l2 = leg.Ankle.Length();
        return Mathf.Abs(l1 - l2) + 0.22f * (l1 + l2);
    }

    /// <summary>De combien la hanche est trop basse pour que la patte repliée tienne au-dessus de « tip » (négatif : elle a de la marge).</summary>
    float Squash(FootState f, Vector3 tip)
    {
        var leg = f.Leg;
        var hip = PartValidator.RelativeTransform(leg.Root, _c) * leg.Upper.Position;
        float s = leg.Scale, min = Folded(leg) * s;
        var ankle = tip + Basis.FromScale(new Vector3(leg.Mirror * s, s, s)) * new Basis(Vector3.Up, leg.Lacet) * AnkleOf(leg, f.Assise, f.Roll.X, f.Toe, out _);
        float flat = new Vector2(hip.X - ankle.X, hip.Z - ankle.Z).LengthSquared();
        // Une marge : le bassin met quelques images à remonter.
        return ankle.Y + Mathf.Sqrt(Mathf.Max(0f, min * min - flat)) - hip.Y + 0.05f * leg.Length;
    }

    /// <summary>Membres portés : ils pendent sans toucher le sol et balancent avec l'allure.</summary>
    void SolveArms(float speed, float dt)
    {
        float gait = Mathf.Clamp(speed / 2.5f, 0f, 1f);
        foreach (var g in _bras2) PosePince(g, speed, dt);
        foreach (var arm in _c.Arms)
        {
            if (Direct(arm)) continue;
            var hip = PartValidator.RelativeTransform(arm.Root, _c) * arm.Upper.Position;
            float len = arm.Length;
            float tipDrop = -arm.TipOffset.Y * arm.Scale;
            // Le bout du membre reste au-dessus du sol : le membre se replie s'il est trop long.
            float drop = Mathf.Max(hip.Y - 0.14f - tipDrop, len * 0.4f) + tipDrop;
            // Le bras va à l'opposé de la patte du même côté ; à l'arrêt il se balance à peine.
            float leg = 0; int n = 0;
            foreach (var f in _feet) if (f.Leg.Left == arm.Left) { leg += f.Ahead; n++; }
            float swing = -(n > 0 ? leg / n : 0f) * 0.75f * gait + 0.02f * Mathf.Sin(_time * 1.1f + (arm.Left ? 0f : 1.3f));
            float ride = arm.Swing.Step(swing, 12f, dt) * len;
            float fold = arm.Front ? 0.16f : -0.08f;
            // L'orientation réglée au builder tourne le bras entier : le long du corps, tendu devant, levé.
            var reach = arm.Aim * new Vector3(0, -(len * (0.94f - 0.06f * gait) + tipDrop), len * fold + ride);
            if (arm.Replie) reach = arm.RestReach * arm.Scale + new Vector3(0, 0, ride * 0.5f);
            if (_clawW > 0 && arm.Front && !arm.Replie && arm.Left == (_strikeArm % 2 == 0))
            {
                // Coup de griffes : la main arme en arrière et en haut, puis fauche devant.
                float s = Mathf.SmoothStep(Windup - 0.02f, Impact, _strikeT);
                var back = new Vector3(0.42f, 0.38f, 0.18f) * len;
                var over = new Vector3(0.10f, 0.42f, 0.78f) * len;
                var front = new Vector3(-0.30f, -0.38f, 0.80f) * len;
                reach = reach.Lerp(back.Lerp(over, s).Lerp(over.Lerp(front, s), s), _clawW);
            }
            reach.Y = Mathf.Max(reach.Y, -drop);
            SolveLeg(arm, hip + new Vector3(reach.X * arm.Mirror, reach.Y, reach.Z));
        }
    }
    float _clawW;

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

    /// <summary>
    /// Cheville par rapport au point de contact (repère à plat de la patte). Le pied épouse d'abord la pente autour
    /// de son point de contact, puis se déroule autour du bout de l'orteil (talon levé) ou du talon (pointe levée).
    /// </summary>
    static Vector3 AnkleOf(LegRig leg, Basis ground, float roll, float toe, out Basis foot)
    {
        foot = ground * new Basis(Vector3.Right, roll);
        var front = new Vector3(0, 0, roll > 0 ? toe : -0.5f * toe);
        return ground * front - foot * (leg.TipOffset + front);
    }

    /// <summary>IK deux os analytique. tip : cible du point de contact, espace créature.</summary>
    /// <param name="roll">tangage du pied (positif : talon levé), autour du bout de l'orteil « toe ».</param>
    void SolveLeg(LegRig leg, Vector3 tip, float roll = 0f, float toe = 0f, Basis? assise = null)
    {
        var rootT = PartValidator.RelativeTransform(leg.Root, _c);
        var hip = rootT * leg.Upper.Position;
        float s = leg.Scale;
        // Repère « à plat » de la patte : miroir du côté droit, puis lacet choisi au builder.
        var level = Basis.FromScale(new Vector3(leg.Mirror * s, s, s)) * new Basis(Vector3.Up, leg.Lacet);
        var levelInv = level.Inverse();
        var ankle = tip + level * AnkleOf(leg, assise ?? Basis.Identity, roll, toe, out var rolled);
        var d = levelInv * (ankle - hip);
        float l1 = leg.Knee.Length(), l2 = leg.Ankle.Length();
        if (_libre || _greffe) Allonge(leg, d.Length(), ref l1, ref l2);
        if (_libre) d = Replie(leg, d);
        // Butée souple : une patte qui s'ouvre à fond ralentit avant d'être droite, sinon le genou claque au départ.
        float full = l1 + l2, near = full * 0.955f, ease = full * 0.040f, dist = d.Length();
        if (dist > near) dist = near + ease * (1f - Mathf.Exp((near - dist) / ease));
        dist = Mathf.Max(dist, Folded(leg) * leg.Etire);
        // Un muscle a une vitesse limite : sur une marche haute, la patte se replie en quelques images, pas en une.
        float open = Mathf.Acos(Mathf.Clamp((l1 * l1 + l2 * l2 - dist * dist) / (2f * l1 * l2), -1f, 1f));
        if (_dt > 0 && leg.Opening > 0)
        {
            open = Mathf.MoveToward(leg.Opening, open, 40f * _dt * Mathf.Clamp(Mathf.Sqrt(0.6f / Mathf.Max(0.05f, leg.Length)), 1f, 1.12f));
            dist = Mathf.Sqrt(Mathf.Max(1e-6f, l1 * l1 + l2 * l2 - 2f * l1 * l2 * Mathf.Cos(open)));
        }
        leg.Opening = _dt > 0 ? open : 0f;
        if (_libre || _greffe) Tasse(leg, d.Length(), ref dist, ref l1, ref l2);
        var dhat = d.LengthSquared() > 1e-8f ? d.Normalized() : Vector3.Down;
        // Le genou plie dans le plan de la patte, toujours du même côté, même quand le pied remonte sous le ventre.
        var perp = leg.Pole != Vector3.Zero ? leg.Pole - dhat * dhat.Dot(leg.Pole) : -leg.BendSign * Vector3.Right.Cross(dhat);   // coudes de gecko : dans leur plan
        perp = perp.LengthSquared() > 1e-6f ? perp.Normalized() : Vector3.Up;
        float a1 = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
        float hgt = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a1 * a1));
        var knee = dhat * a1 + perp * hgt;
        var lowerDir = dhat * dist - knee;
        // Patte écartée : le genou monte au-dessus de la hanche. On tourne d'abord dans le plan de la patte, sans quoi l'arc le plus court
        // change de côté d'une image à l'autre quand le membre se retrouve à l'opposé de sa pose d'origine.
        var haut = leg.Knee.Normalized(); var plan = Basis.Identity;
        if ((leg.Ecartee || _libre) && leg.Pole == Vector3.Zero) { plan = new Basis(Vector3.Right, Mathf.Atan2(knee.Z, knee.Y) - Mathf.Atan2(haut.Z, haut.Y)); haut = plan * haut; }
        var q1 = new Basis(Arc(haut, knee.Normalized())) * plan;
        var tibia = leg.Ankle.Normalized(); var plan2 = Basis.Identity;
        if (_libre && leg.Pole == Vector3.Zero) { plan2 = new Basis(Vector3.Right, Mathf.Atan2(lowerDir.Z, lowerDir.Y) - Mathf.Atan2(tibia.Z, tibia.Y)); tibia = plan2 * tibia; }
        var q2 = new Basis(Arc(tibia, lowerDir.Normalized())) * plan2;
        var pli = q1.Inverse() * q2; if (_libre) pli = new Basis(Retient(leg, pli));
        leg.Upper.Basis = (rootT.Basis.Inverse() * level * q1).Orthonormalized();
        leg.Lower.Basis = pli;
        leg.Foot.Basis = (q1 * pli).Inverse() * rolled;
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
