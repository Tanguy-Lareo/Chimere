using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Une patte assemblée, mesurée pour la cinématique inverse.</summary>
public class LegRig
{
    public Node3D Root, Upper, Lower, Foot, Tip;
    public bool Front, Left;
    /// <summary>Paire portée par le corps : 0 avant, 1 milieu, 2 arrière. « Front » dit son rôle dans la marche, pas sa place.</summary>
    public int Rang;
    /// <summary>Patte du milieu entre deux autres paires au sol : elle suit le tronc sans régler son assiette.</summary>
    public bool Mediane;
    /// <summary>Paire de derrière dans la marche.</summary>
    public bool Hind => !Front && !Mediane;
    /// <summary>Petit bras porté replié, tel qu'il est modelé, au lieu de pendre.</summary>
    public bool Replie;
    public Vector3 Knee, Ankle, TipOffset;   // décalages de repos (unités du modèle)
    public float Scale = 1f;                 // échelle monde de la pièce
    public float Mirror = 1f;                // -1 pour le côté droit
    public float BendSign;                   // +1 : genou vers l'avant, -1 : vers l'arrière
    /// <summary>Genou modelé de côté (gecko) : direction où il pointe, en travers de la droite hanche-cheville. Nul : il plie droit devant ou derrière.</summary>
    public Vector3 Pole;
    /// <summary>Orientation choisie par le joueur : écarte ou avance le membre, tourne le pied.</summary>
    public Quaternion Aim = Quaternion.Identity;
    public float Yaw;
    /// <summary>Ouverture vers l'extérieur d'une patte démesurée (radians), ajoutée au choix du joueur.</summary>
    internal float Ouvre;
    internal bool Ecartee;
    /// <summary>De combien le pied du milieu doit s'écarter pour ne pas toucher celui d'en face (m).</summary>
    internal float Voie;
    internal float Lacet => Yaw + Ouvre;
    /// <summary>Hanche → point de contact au repos, orientation comprise (unités du modèle).</summary>
    public Vector3 RestReach => Aim * (Knee + Ankle) + new Basis(Vector3.Up, Yaw) * TipOffset;
    /// <summary>Hauteur de repos hanche → sol, en mètres.</summary>
    public float RestDrop;
    /// <summary>Balancement d'un membre porté, avec son inertie.</summary>
    internal ProceduralWalker.Spring Swing;
    /// <summary>Ouverture du genou à l'image précédente (radians) ; 0 = inconnue.</summary>
    internal float Opening;
    /// <summary>Pli du genou à l'image précédente.</summary>
    internal Quaternion? Pli;
    /// <summary>Étirement d'une patte trop courte pour son corps (1 = aucun).</summary>
    internal float Etire = 1f;
    /// <summary>Hauteur hanche → sol, patte presque tendue à la verticale (unités du modèle).</summary>
    public float Droite => 0.95f * (Knee.Length() + Ankle.Length()) - TipOffset.Y;
    public float Length => (Knee.Length() + Ankle.Length()) * Scale;
    /// <summary>Bras souples de ce membre (tentacules). Genou et pied ne sont alors que des repères : ils portent le corps, les bras font le reste.</summary>
    public readonly List<Tentacule> Bras = new();
    public bool Souple => Bras.Count > 0;
    /// <summary>Les « bras » sont des pattes raides : voir ProceduralWalker.Grappe.</summary>
    public bool Raide;
    /// <summary>Son pied est une pince couchée au sol : trop longue pour se dérouler comme une patte.</summary>
    public bool Pince;
    /// <summary>Jusqu'où ce membre peut saisir (m).</summary>
    public float Allonge => Souple ? Bras.Max(b => b.Longueur) : Length;
}

/// <summary>Un bras souple : son maillage, et la chaîne de nœuds (du pied à la pointe) que la marche courbe.</summary>
public class Tentacule
{
    public LegRig Membre;
    public MeshInstance3D Chair;
    public Node3D[] Os;
    /// <summary>D'une articulation à la suivante, au repos (unités du modèle), et rayon du bras à chacune.</summary>
    public Vector3[] Pas; public float[] Rayon;
    /// <summary>De combien le bras a été allongé pour ce corps (1 : tel quel).</summary>
    public float Allonge = 1f;
    /// <summary>Filament : il tombe et traîne, au lieu de tenir sa pose (nœud vide « Pend » dans la pièce).</summary>
    public bool Pend;
    public int N => Pas.Length;
    public float Longueur => Pas.Sum(p => p.Length()) * Membre.Scale;
}

/// <summary>Voile en étoile : une toile d'un seul maillage, tendue sur des nervures à trois os. Voir ProceduralWalker.Voile.</summary>
public class Voile
{
    public Node3D Piece; public MeshInstance3D Toile; public Nerf[] Nerfs;
    /// <summary>Taille de la pièce dans la créature.</summary>
    public float Echelle = 1f;
    public class Nerf
    {
        /// <summary>Trois os, puis la pointe. « Vers » : direction à plat, « Axe » : ce qui l'abaisse en tournant (repère de la pièce).</summary>
        public Node3D[] Os; public Vector3 Racine, Vers, Axe;
        /// <summary>Longueur (m, créature) et pente au repos de chaque os ; flexion du suaire.</summary>
        public readonly float[] L = new float[3], Pente = new float[3], Suaire = new float[3];
        /// <summary>Sur le dos d'une autre bête, une nervure qui passerait sur la tête est réduite d'autant.</summary>
        public float Taille = 1f;
        internal readonly ProceduralWalker.Spring[] S = new ProceduralWalker.Spring[3];
    }
}

/// <summary>Un pan mobile, qui tourne de « Ferme » (repos) vers « Ouvert ».</summary>
public class Volet
{
    public Node3D Node; public Basis Repos; public Vector3 Axe; public float Angle;
    /// <summary>Porte de la gueule : elle s'écarte aussi dès que la mâchoire s'ouvre.</summary>
    public bool Porte;
    /// <summary>Lame de nageoire ou de queue (vide « Couche ») : elle bat lentement au repos et se plaque quand la bête file. Part de l'angle, en arrière du repos.</summary>
    public float Couche;
    /// <summary>Doigt mobile d'une pince : il claque. Paire et côté de la patte qui le porte.</summary>
    public bool Pince, Left; public int Rang;
    /// <summary>Pétale d'une gueule en fleur (ProceduralWalker.Petales.cs).</summary>
    public bool Petale;
    /// <summary>Lame de queue : elle s'ouvre à la menace sans faire de la bête une bête à collerette.</summary>
    public bool Queue;
}

/// <summary>Un emplacement d'ancre de la créature assemblée (pour le builder).</summary>
public class AnchorInfo
{
    public string Slot;
    public Node3D Node;        // nœud d'ancre (côté gauche pour une paire)
    public Node3D MirrorNode;  // côté droit, ou null
    public bool Occupied;
}

/// <summary>Créature assemblée. Origine au sol, sous le centre du corps ; regarde +Z.</summary>
public partial class Creature : Node3D
{
    public CreatureBlueprint Blueprint { get; internal set; }
    public CreatureStats Stats { get; internal set; }

    /// <summary>Pivot du tronc, déplacé par la marche procédurale.</summary>
    public Node3D BodyPivot { get; internal set; }

    /// <summary>Slot → instance de pièce (côté gauche pour une paire ; « slot_R » pour le côté droit).</summary>
    public readonly Dictionary<string, Node3D> Parts = new();
    /// <summary>Membres posés au sol : ils marchent.</summary>
    public readonly List<LegRig> Legs = new();
    /// <summary>Membres portés en l'air (case « Posé au sol » décochée) : ils pendent et balancent.</summary>
    public readonly List<LegRig> Arms = new();
    /// <summary>Nageoires : elles rament ou gouvernent dans l'eau, et se replient à terre.</summary>
    public readonly List<LegRig> Fins = new();
    public readonly List<AnchorInfo> Anchors = new();
    public readonly List<Node3D> TailSegments = new();
    /// <summary>Longue queue d'un seul maillage, porté par une file de nœuds vides (murène, serpent) : voir ProceduralWalker.Ondule.</summary>
    public bool QueueSouple => TailSegments.Count > 5 && TailSegments[1] is not MeshInstance3D;
    /// <summary>Ailes d'une pièce de dos (nœuds « Aile_L » et « Aile_R »), et leurs poses.</summary>
    public readonly List<Aile> Wings = new();
    public Node3D Jaw, Neck, Head;
    /// <summary>Orientation de repos du cou et de la tête : colonne compensée, puis réglage du joueur.</summary>
    public Quaternion NeckBase = Quaternion.Identity, HeadBase = Quaternion.Identity, TailBase = Quaternion.Identity;
    public SpineCurve Spine { get; internal set; }
    /// <summary>Déport du centre de masse par rapport au milieu des appuis, vers l'avant (m).</summary>
    public float Balance { get; internal set; }
    /// <summary>Marge avant bascule (m) : positive tant que le centre de masse reste au-dessus des appuis.</summary>
    public float BalanceMargin { get; internal set; }
    /// <summary>Articulations dont le shader de peau fond l'éclairage (nœud, rayon en unités du nœud).</summary>
    public readonly List<(Node3D node, float radius)> Joints = new();
    /// <summary>Paires de pièces (ou de segments) dont la jonction est comblée par SeamFuser.</summary>
    public readonly List<(Node3D a, Node3D b, float k)> SeamPairs = new();
    Vector4[] _jointData = System.Array.Empty<Vector4>();

    /// <summary>Envoie au shader la position monde des articulations. À appeler après l'IK.</summary>
    public void UpdateJoints()
    {
        if (SkinMaterial == null || !IsInsideTree()) return;
        // Pièces soudées : la lumière est déjà continue, il n'y a plus de raccord à maquiller.
        if (Living?.Welded == true) return;
        if (_jointData.Length != 32) _jointData = new Vector4[32];
        int n = System.Math.Min(Joints.Count, 32);
        for (int i = 0; i < n; i++)
        {
            var g = Joints[i].node.GlobalTransform;
            float r = Joints[i].radius * 0.6f * Mathf.Abs(g.Basis.Scale.Y);
            _jointData[i] = new Vector4(g.Origin.X, g.Origin.Y, g.Origin.Z, r);
        }
        SkinMaterial.SetShaderParameter("joints", _jointData);
        SkinMaterial.SetShaderParameter("joint_count", n);
    }

    public override void _Ready() => UpdateJoints();
    /// <summary>Pattes trop courtes pour ce corps : elles s'attachent plus bas que l'ancre.</summary>
    internal bool Basse;
    /// <summary>Squelette et peau continue ; les pièces de Parts n'en sont plus que les repères.</summary>
    public LivingSkin Living { get; internal set; }
    public ShaderMaterial SkinMaterial { get; internal set; }
    public ProceduralWalker Walker { get; internal set; }

    // Mesures (m) en posture debout, renseignées par l'assembleur.
    public float StandHeight { get; internal set; }     // hauteur du centre du tronc
    public float TopHeight { get; internal set; }       // point le plus haut
    public float MouthHeight { get; internal set; }     // hauteur de la bouche
    public float BodyLength { get; internal set; }      // encombrement avant-arrière
    public float BodyWidth { get; internal set; }
    public float LegLength { get; internal set; }       // moyenne des pattes
    public float ArmLength { get; internal set; }       // longueur des membres avant

    /// <summary>Portée réelle de la bouche (spec §4.4).</summary>
    public float Reach => MouthHeight + Stats[StatKeys.Portee] * 0.05f + (Stats.Has("saisie") ? ArmLength * 0.8f : 0f);

    /// <summary>Vitesse de course au sol en m/s.</summary>
    public float RunSpeed
    {
        get
        {
            float v = 2.2f + Stats[StatKeys.Vitesse] * 0.75f;
            v *= Mathf.Clamp(0.7f + 0.3f * LegLength / 1.0f, 0.7f, 1.25f);
            // Des bras rampent : ils tirent, ils ne courent pas.
            if (Legs.Count > 0) v *= 1f - 0.4f * Legs.Count(l => l.Souple && !l.Raide) / Legs.Count;
            return v * Stats.LoadFactor * (Affalee ? 0.5f : 1f);
        }
    }

    /// <summary>Allure de marche, bornée par la longueur des pattes : au-delà il faudrait trotter.</summary>
    public float WalkSpeed => Mathf.Min(RunSpeed * 0.45f, 0.3f + 0.72f * Mathf.Sqrt(9.8f * LegLength));
    /// <summary>L'eau porte : le poids freine peu.</summary>
    public float SwimSpeed => (0.8f + Stats[StatKeys.Nage] * 0.45f) * Mathf.Max(0.8f, Stats.LoadFactor);
    /// <summary>Sans appui au sol, ou portée par ses seuls tentacules et respirant dans l'eau : à terre elle échoue, ou se traîne.</summary>
    public bool Aquatique => Legs.Count == 0 && Fins.Count > 0 && Voile == null || Legs.Count > 0 && Branchies && Legs.All(l => l.Souple);
    /// <summary>Tous les bras souples, posés ou portés.</summary>
    public IEnumerable<Tentacule> Tentacules => Legs.Concat(Arms).SelectMany(l => l.Bras);
    /// <summary>Bras souples d'une pièce posée (pédoncules, antennes) : ils guettent, ils ne portent rien. Voir ProceduralWalker.Antennes.</summary>
    public readonly List<Tentacule> Antennes = new();
    /// <summary>Voile en étoile portée sur le dos, ou rien.</summary>
    public Voile Voile { get; internal set; }
    /// <summary>Aucune patte au sol, mais une voile : elle flotte dans l'air, au ras du sol.</summary>
    public bool Suspendue => Voile != null && Legs.Count == 0;
    /// <summary>Pans mobiles d'une pièce (nœuds « Volet1 »...) : collerette, portes d'une gueule.</summary>
    public readonly List<Volet> Volets = new();
    public bool Branchies => Stats.Has("branchies");
    /// <summary>Portée par des nageoires à un bout du corps : elle se hisse au lieu de marcher.</summary>
    public bool Affalee => Walker?.Affalee == true;
    public float JumpHeight => (0.35f + Stats[StatKeys.Saut] * 0.18f) * (Affalee ? 0.5f : 1f);

    /// <summary>Maillages des pièces, sans la peau continue qui les réunit.</summary>
    public IEnumerable<MeshInstance3D> Meshes() =>
        FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(m => m != Living?.Mesh);

    bool? _poche;
    /// <summary>Une poche pend sous la mandibule : elle buterait contre le cou. La mandibule s'ouvre moins et la tête se relève d'autant.</summary>
    /// <summary>Gueule démesurée (vide « Gouffre » de la mâchoire) : elle bâille presque à angle droit.</summary>
    public bool Gouffre => _gouffre ??= Jaw?.FindChild("Gouffre*", true, false) != null;
    bool? _gouffre;
    public bool Poche => _poche ??= Jaw?.FindChild("Poche*", true, false) != null;

    /// <summary>La gueule est une fleur de pétales : pas de mâchoire à baisser.</summary>
    public bool Fleur => Volets.Count > 0 && Volets.Any(v => v.Petale);
    Vector3? _gosier;
    /// <summary>Pousse le gosier hors de la fleur, de 0 (au fond) à 1.</summary>
    public void AvanceGosier(float k) { if (Jaw != null) Jaw.Position = (_gosier ??= Jaw.Position) + Vector3.Back * 0.42f * Mathf.Abs(Volets.First(v => v.Petale).Node.Position.Y - _gosier.Value.Y) * k; }   // à la mesure de la fleur : le premier pétale est tout en bas

    /// <summary>Ouverture de la mâchoire, 0 à 1.</summary>
    public void SetJaw(float open)
    {
        if (Fleur) return;   // un gosier ne bascule pas : il avance (AvanceGosier)
        if (Jaw != null) Jaw.Rotation = new Vector3(Mathf.DegToRad(Poche ? 15f : Gouffre ? 50f : 28f) * Mathf.Clamp(open, 0, 1.2f), 0, 0);
    }
}
