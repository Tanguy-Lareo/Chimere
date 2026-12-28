using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Une aile et ses poses, déduites de son modèle et du corps qui la porte : repos (celle du modèle, à demi ouverte),
/// vol (étendue sur le côté) et pli (ramenée contre le flanc). « Main » : articulation du poignet, facultative.
/// Une pose est une rotation et un resserrement en largeur : les rémiges se glissent les unes sous les autres.
/// </summary>
public class Aile
{
    public Node3D Node, Main;
    public bool Left;
    public Vector3 Origine, Poignet;      // position de l'épaule (repère du parent), du poignet (repère de l'aile)
    public Quaternion Repos, Vol, Pli;
    public float Serre = 1f;              // largeur gardée une fois pliée
    public Vector3 Ecart;                 // l'épaule s'écarte un peu du corps quand l'aile se plie
    public float Cote => Left ? 1f : -1f;
}

public static class Ailes
{
    /// <summary>Largeur gardée par le bras et par la main d'une aile emplumée, et par une membrane.</summary>
    public const float SerreBras = 0.50f, SerreMain = 0.50f, SerreMembrane = 0.20f;
    /// <summary>Fermeture du poignet : les primaires se rangent le long des secondaires (radians).</summary>
    public const float FermeMain = 0.36f;

    /// <summary>Au repos, une aile emplumée avance un peu : la plus lointaine s'ouvre à côté de la tête au lieu de passer derrière (radians).</summary>
    public const float Avance = 0.36f;

    static readonly Dictionary<string, (Vector3[] bras, Vector3[] main)> _points = new();

    /// <summary>Points du maillage de l'aile, dans son repère (bras) et dans celui de la main.</summary>
    static (Vector3[] bras, Vector3[] main) Points(string id, Node3D aile, Node3D main)
    {
        string cle = id + aile.Name;
        if (_points.TryGetValue(cle, out var p)) return p;
        Vector3[] De(Node3D racine, Node3D sauf)
        {
            var l = new HashSet<Vector3>();
            foreach (var m in racine.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(racine as MeshInstance3D))
            {
                if (m?.Mesh == null || sauf != null && (m == sauf || sauf.IsAncestorOf(m))) continue;
                var t = m == racine ? Transform3D.Identity : PartValidator.RelativeTransform(m, racine);
                foreach (var v in m.Mesh.GetFaces()) l.Add(t * v);
            }
            return l.ToArray();
        }
        return _points[cle] = (De(aile, main), main == null ? System.Array.Empty<Vector3>() : De(main, null));
    }

    /// <summary>Rotation qui mène le couple d'axes (u, c) sur (u2, c2) ; c et c2 sont redressés.</summary>
    static Basis Vers(Vector3 u, Vector3 c, Vector3 u2, Vector3 c2)
    {
        u = u.Normalized(); u2 = u2.Normalized();
        c = (c - u * c.Dot(u)).Normalized(); c2 = (c2 - u2 * c2.Dot(u2)).Normalized();
        return new Basis(u2, c2, u2.Cross(c2)) * new Basis(u, c, u.Cross(c)).Transposed();
    }

    /// <summary>Pente du dos au bassin (rad, positive vers le bas à l'arrière) : un oiseau est dressé, un loup est à plat.</summary>
    public static float Pente(Creature c)
    {
        Node3D A(string s) => c.Anchors.FirstOrDefault(a => a.Slot == s)?.Node;
        if (A(Slots.Dos) is not { } d || A(Slots.Queue) is not { } q) return 0f;
        var v = PartValidator.RelativeTransform(d, c.BodyPivot).Origin - PartValidator.RelativeTransform(q, c.BodyPivot).Origin;
        return Mathf.Clamp(Mathf.Atan2(v.Y, Mathf.Max(0.02f, v.Z)), 0f, 1.2f);
    }

    /// <summary>Aile de plumes (matière « Plume »), et non de peau : la roussette a un poignet, elle aussi.</summary>
    static bool Emplumee(Node3D n) => SeamFuser.OwnMeshes(n).Any(m => Enumerable.Range(0, m.Mesh.GetSurfaceCount()).Any(k => SoftNormals.MatterOf(m.Mesh, k) == SoftNormals.Matter.Plume));

    /// <summary>Déclare les ailes d'une pièce de dos.</summary>
    public static void Declare(Creature c, PartDef def, Node3D inst)
    {
        foreach (var cote in new[] { "Aile_L", "Aile_R" })
        {
            if (inst.FindChild(cote, true, false) is not Node3D n) continue;
            var a = new Aile { Node = n, Left = cote == "Aile_L", Origine = n.Position, Repos = n.Basis.GetRotationQuaternion() };
            a.Main = n.FindChild(a.Left ? "Main_L" : "Main_R", false, false) as Node3D;
            var (bras, main) = Points(def.Id, n, a.Main);
            float s = a.Cote;
            a.Vol = a.Repos;
            if (Emplumee(n)) a.Repos = new Quaternion(Vector3.Up, -s * Avance) * a.Repos;
            if (bras.Length > 0)
            {
                var m = bras.Aggregate(Vector3.Zero, (x, p) => x + p) / bras.Length;
                if (a.Main != null)
                {
                    a.Poignet = a.Main.Position;
                    a.Vol = Vers(a.Poignet, m, new Vector3(s, 0.06f, 0.10f), new Vector3(0, -0.05f, -1f)).GetRotationQuaternion();
                }
                else a.Vol = Vers(bras.MaxBy(p => p.LengthSquared()), m, new Vector3(s, 0.10f, -0.22f), new Vector3(0, -0.06f, -1f)).GetRotationQuaternion();
            }
            c.Wings.Add(a);
        }
    }

    /// <summary>
    /// Cherche le pli de chaque aile : couchée le long du flanc, dans la pente du dos, juste assez écartée pour ne pas
    /// entrer dans le corps qui la porte, quel qu'il soit.
    /// </summary>
    public static void Plie(Creature c)
    {
        if (c.Wings.Count == 0) return;
        var flanc = new Flanc(c);
        float tau = Mathf.Max(0f, Pente(c) * 0.88f - 0.06f);
        // Sur un dos plat, des plumes rangées à l'horizontale se dresseraient en éventail au-dessus de la croupe : elles plongent un peu.
        if (Emplumee(c.Wings[0].Node)) tau = Mathf.Max(tau, 0.30f);
        var arriere = new Vector3(0, -Mathf.Sin(tau), -Mathf.Cos(tau));
        var bas = new Vector3(0, -Mathf.Cos(tau), Mathf.Sin(tau));
        foreach (var a in c.Wings)
        {
            var parent = PartValidator.RelativeTransform((Node3D)a.Node.GetParent(), c.BodyPivot);
            var droit = parent.Basis.Orthonormalized();
            float ech = parent.Basis.Scale.X, s = a.Cote;
            var (bras, main) = Points(c.Blueprint.Parts[Slots.Dos].Id, a.Node, a.Main);
            if (bras.Length == 0) { a.Pli = a.Repos; continue; }
            Basis pli0;
            if (a.Main != null)
            {
                a.Serre = SerreBras;
                var m = bras.Aggregate(Vector3.Zero, (x, p) => x + p) / bras.Length;
                pli0 = Vers(a.Poignet, m, bas, arriere);
            }
            else
            {
                // Membrane d'un seul tenant : elle s'aplatit contre le flanc, la pointe dans la pente du dos.
                a.Serre = SerreMembrane;
                pli0 = new Basis(Vector3.Right, -tau + 0.02f);
                bas = Vector3.Up;
            }
            // Échantillon de l'aile, hors de l'attache qui est faite pour plonger dans le dos.
            var pts = new List<Vector3>();
            float loin = bras.Max(p => p.Length());
            for (int i = 0; i < bras.Length; i += 3) if (bras[i].Length() > 0.22f * loin) pts.Add(bras[i] * new Vector3(a.Serre, 1, 1));
            var h = MainPliee(a);
            for (int i = 0; i < main.Length; i += 3) pts.Add(a.Poignet * new Vector3(a.Serre, 1, 1) + h * main[i]);
            float mieux = float.MaxValue; Basis choix = pli0; float ecart = 0;
            for (int ir = 0; ir <= 9; ir++) for (int il = 0; il <= 6; il++) for (int id = 0; id <= 3; id++)
            {
                float roulis = ir * 0.09f, lacet = il * 0.07f, d = id * 0.02f * ech;
                float cout = 0.10f * roulis + 0.16f * lacet + 0.9f * d / Mathf.Max(0.1f, ech);
                if (cout >= mieux) continue;
                var b = Penche(pli0, bas, arriere, a.Main != null ? roulis : -roulis, lacet, s);
                var o = parent.Origin + parent.Basis * a.Origine + new Vector3(s * d, 0, 0);
                float entre = 0;
                foreach (var p in pts)
                {
                    var q = o + b * p * ech;
                    entre += Mathf.Max(0f, flanc.Largeur(q.Y, q.Z) + 0.006f - q.X * s);
                }
                cout += 14f * entre / pts.Count / Mathf.Max(0.1f, ech);
                if (cout < mieux) { mieux = cout; choix = b; ecart = d; }
            }
            a.Pli = (droit.Transposed() * choix).Orthonormalized().GetRotationQuaternion();
            a.Ecart = droit.Transposed() * new Vector3(s * ecart / ech, 0, 0);
        }
    }

    /// <summary>Le bas de l'aile s'écarte (roulis), puis son arrière (lacet).</summary>
    static Basis Penche(Basis b, Vector3 bas, Vector3 arriere, float roulis, float lacet, float s)
    {
        // Tourner autour de l'axe « arrière » pour que « bas » aille vers l'extérieur, et réciproquement.
        Basis Autour(Vector3 axe, Vector3 mobile, float ang)
        {
            float sens = Mathf.Sign(axe.Cross(mobile).X * s);
            return new Basis(axe.Normalized(), sens * ang);
        }
        return Autour(bas, arriere, lacet) * Autour(arriere, bas, Mathf.Abs(roulis)) * b;
    }

    /// <summary>Main repliée, dans le repère du bras avant resserrement.</summary>
    public static Basis MainPliee(Aile a) => new Basis(Vector3.Back, -a.Cote * FermeMain) * Basis.FromScale(new Vector3(SerreMain, 1, 1));

    /// <summary>Demi-largeur du corps, des cuisses et de l'attache des pattes, par case de hauteur et de longueur.</summary>
    class Flanc
    {
        const float Pas = 0.035f;
        readonly Dictionary<(int, int), float> _l = new();
        public Flanc(Creature c)
        {
            foreach (var slot in new[] { Slots.Corps, Slots.Arriere, Slots.Queue })
            {
                if (!c.Parts.TryGetValue(slot, out var piece)) continue;
                var noeud = slot == Slots.Arriere ? piece.FindChild("Upper", true, false) as Node3D ?? piece : piece;
                IEnumerable<MeshInstance3D> maillages = slot == Slots.Corps ? SeamFuser.OwnMeshes(piece) : noeud is MeshInstance3D seul ? new[] { seul } : noeud.GetChildren().OfType<MeshInstance3D>().Where(m => !((string)m.Name).StartsWith("Lower"));
                foreach (var m in maillages)
                {
                    if (m.Mesh == null) continue;
                    var t = PartValidator.RelativeTransform(m, c.BodyPivot);
                    var f = m.Mesh.GetFaces();
                    for (int i = 0; i + 2 < f.Length; i += 3)
                    {
                        Vector3 p = t * f[i], u = t * f[i + 1] - p, v = t * f[i + 2] - p;
                        int n = Mathf.Clamp((int)(Mathf.Max(u.Length(), Mathf.Max(v.Length(), (u - v).Length())) / Pas) + 1, 1, 12);
                        for (int j = 0; j <= n; j++) for (int k = 0; k <= n - j; k++)
                        {
                            var q = p + u * j / n + v * k / n;
                            var cle = (Mathf.FloorToInt(q.Y / Pas), Mathf.FloorToInt(q.Z / Pas));
                            float x = Mathf.Abs(q.X);
                            if (!_l.TryGetValue(cle, out var w) || x > w) _l[cle] = x;
                        }
                    }
                }
            }
        }
        public float Largeur(float y, float z) => _l.TryGetValue((Mathf.FloorToInt(y / Pas), Mathf.FloorToInt(z / Pas)), out var w) ? w : float.MinValue;
    }
}
