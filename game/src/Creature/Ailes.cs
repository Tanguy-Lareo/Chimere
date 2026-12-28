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
    /// <summary>Aile de peau : la membrane du bras est tendue entre le flanc et le dernier doigt, dont voici la direction depuis le poignet.</summary>
    public bool Voile;
    public Vector3 Doigt;
    /// <summary>Pli d'une aile à deux articulations : resserrement du bras dans son axe, puis rotation et fermeture de la main.</summary>
    public Basis BrasPlie = Basis.Identity, DoigtsFermes = Basis.Identity;
    public Quaternion MainPlie = Quaternion.Identity;
    /// <summary>Aile emplumée grande ouverte : la main dans le prolongement du bras. Le modèle, lui, a le poignet plié.</summary>
    public Quaternion MainTendue = Quaternion.Identity; public bool Plumes;
    public float Cote => Left ? 1f : -1f;
}

public static class Ailes
{
    /// <summary>Longueur gardée par le bras, largeur et longueur gardées par la main d'une aile emplumée ; largeur gardée par une membrane.</summary>
    const float SerreBras = 0.34f, SerreMain = 0.42f, LongMain = 0.78f, SerreMembrane = 0.20f;
    /// <summary>Aile de peau pliée : longueur gardée par le bras, longueur et ouverture gardées par l'éventail, pente des doigts vers le bas (radians).</summary>
    const float BrasPeau = 0.46f, LongPeau = 0.62f, OuvrePeau = 0.36f, PentePeau = -0.04f;

    /// <summary>Au repos, une aile emplumée avance un peu : la plus lointaine s'ouvre à côté de la tête au lieu de passer derrière (radians).</summary>
    public const float Avance = 0.36f;

    /// <summary>Aile grande ouverte : recul du bout de la main sur l'axe du bras (radians). C'est la courbe de la faux.</summary>
    const float Faux = 0.30f;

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

    /// <summary>Aile de peau et non de plumes : la main n'a aucune surface de poil, et un doigt borde la voile du bras.</summary>
    static void Membrane(Aile a, Vector3[] main)
    {
        if (a.Main == null || main.Length == 0) return;
        foreach (var m in a.Main.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(a.Main as MeshInstance3D))
            for (int s = 0; s < (m?.Mesh?.GetSurfaceCount() ?? 0); s++) if (SoftNormals.MatterOf(m.Mesh, s) == SoftNormals.Matter.Poil) return;
        float loin = main.Max(p => p.Length());
        a.Doigt = main.Where(p => p.Length() > 0.4f * loin).MinBy(p => p.AngleTo(-a.Poignet)).Normalized(); a.Voile = true;
    }

    /// <summary>
    /// Part du flanc et part de la main dans un point de la voile du bras. La peau s'ouvre en deux éventails : autour de
    /// l'épaule, du bras jusqu'au flanc ; autour du poignet, de l'avant-bras jusqu'au dernier doigt. Rien ne s'y déchire.
    /// </summary>
    /// <param name="x">Point dans le repère de l'aile au repos.</param>
    public static (float flanc, float main) Tension(Aile a, Vector3 x)
    {
        var d = x - a.Poignet; float ouvert = a.Doigt.AngleTo(-a.Poignet);
        float flanc = x.LengthSquared() < 1e-8f ? 1f : Mathf.SmoothStep(0.90f, 1.72f, x.AngleTo(a.Poignet));
        float main = d.LengthSquared() < 1e-8f ? 0f : Mathf.Clamp(Mathf.InverseLerp(0.38f * ouvert, 0.97f * ouvert, d.AngleTo(-a.Poignet)), 0f, 1f);
        return (flanc, (1f - flanc) * main);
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

    static readonly Dictionary<string, bool> _oiseaux = new();

    /// <summary>Animal dont les ailes d'origine sont emplumées. À appeler sur le fil du jeu.</summary>
    public static bool Oiseau(string animal)
    {
        if (_oiseaux.TryGetValue(animal, out bool v)) return v;
        if (PartRegistry.Get(animal + "_dos")?.Model?.Instantiate<Node3D>() is { } n) { v = n.FindChildren("Aile_?", "Node3D", true, false).OfType<Node3D>().Any(Emplumee); n.Free(); }
        return _oiseaux[animal] = v;
    }

    /// <summary>Resserre l'espace le long d'une direction.</summary>
    static Basis Serre(Vector3 axe, float k)
    {
        axe = axe.Normalized(); Vector3 C(Vector3 e) => e - axe * ((1f - k) * axe.Dot(e));
        return new Basis(C(Vector3.Right), C(Vector3.Up), C(Vector3.Back));
    }

    public static Basis Mele(Basis a, Basis b, float t) => new(a.X.Lerp(b.X, t), a.Y.Lerp(b.Y, t), a.Z.Lerp(b.Z, t));

    /// <summary>Pli d'une aile de peau : le bras pend le long du flanc, les doigts se referment et se couchent vers l'arrière.</summary>
    static Basis PliePeau(Aile a, Vector3[] main, Vector3 bas, Vector3 arriere)
    {
        a.BrasPlie = Serre(a.Poignet, BrasPeau);
        var pli = Vers(a.Poignet, a.Doigt, bas, arriere);
        var c = (main.Aggregate(Vector3.Zero, (x, p) => x + p) / main.Length).Normalized();
        var but = pli.Transposed() * (arriere * Mathf.Cos(PentePeau) + bas * Mathf.Sin(PentePeau));
        var plan = c.Cross(a.Poignet);
        a.MainPlie = Vers(c, plan, but, but.Cross(pli.Transposed() * bas)).GetRotationQuaternion();
        a.DoigtsFermes = Serre(plan.Cross(c), OuvrePeau) * Serre(c, LongPeau);
        return pli;
    }

    /// <summary>
    /// Pli d'une aile emplumée : ses plumes se couchent dans la pente du dos, face au ciel tournée vers l'extérieur. Le bras se
    /// raccourcit sans déformer les plumes, qui glissent les unes sous les autres ; les primaires se rangent le long des secondaires.
    /// </summary>
    static Basis PliePlumes(Aile a, Vector3[] bras, Vector3[] main, Vector3 arriere)
    {
        var u = a.Poignet.Normalized();
        float Loin(Vector3 p) => (p - u * p.Dot(u)).Length();
        float max = bras.Max(Loin);
        var bouts = bras.Where(p => Loin(p) > 0.72f * max).ToArray();
        var f = (bouts.Aggregate(Vector3.Zero, (x, p) => x + p) / bouts.Length - 0.5f * a.Poignet).Normalized();
        var n = (u.Cross(f) * a.Cote).Normalized();
        var axes = new Basis(u, f, n);
        a.BrasPlie = axes * Basis.FromScale(new Vector3(SerreBras, 1, 1)) * axes.Inverse();
        if (main.Length > 0)
        {
            var c = (main.Aggregate(Vector3.Zero, (x, p) => x + p) / main.Length).Normalized();
            a.MainPlie = Vers(c, n, f, n).GetRotationQuaternion();
            a.DoigtsFermes = Serre(n.Cross(c), SerreMain) * Serre(c, LongMain);
        }
        return Vers(f, n, arriere, new Vector3(a.Cote, 0, 0));
    }

    /// <summary>Main d'une aile emplumée grande ouverte : sa plume la plus avancée prolonge le bras, à peine reculée, et les autres restent dans le plan de l'aile.</summary>
    static void Tend(Aile a, Vector3[] bras, Vector3[] main)
    {
        var u = a.Poignet.Normalized();
        var f = bras.Aggregate(Vector3.Zero, (x, p) => x + p); f = (f - u * f.Dot(u)).Normalized();
        float loin = main.Max(p => p.Length());
        var bord = main.Where(p => p.Length() > 0.62f * loin).MaxBy(p => p.Normalized().Dot(u) - p.Normalized().Dot(f));
        var c = main.Aggregate(Vector3.Zero, (x, p) => x + p);
        a.MainTendue = Vers(bord, c, u * Mathf.Cos(Faux) + f * Mathf.Sin(Faux), f).GetRotationQuaternion(); a.Plumes = true;
    }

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
                    a.Poignet = a.Main.Position; Membrane(a, main); if (!a.Voile && main.Length > 0 && Emplumee(n)) Tend(a, bras, main);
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
    public static void Plie(Creature c, string espece = null)
    {
        if (c.Wings.Count == 0) return;
        if (espece != null && _plis.TryGetValue(espece, out var su) && su.Length == c.Wings.Count)
        {
            for (int i = 0; i < su.Length; i++) { var (a, q) = (c.Wings[i], su[i]); (a.Pli, a.Ecart, a.Serre, a.BrasPlie, a.MainPlie, a.DoigtsFermes) = (q.Pli, q.Ecart, q.Serre, q.BrasPlie, q.MainPlie, q.DoigtsFermes); }
            return;
        }
        Range(c);
        if (espece != null) _plis[espece] = c.Wings.ToArray();
    }

    /// <summary>Ailes déjà rangées, par espèce : chercher où une aile se loge le long du flanc est long, et deux sœurs la rangent pareil.</summary>
    static readonly Dictionary<string, Aile[]> _plis = new();
    /// <summary>Oublie les plis partagés (changement de monde).</summary>
    public static void Vide() => _plis.Clear();

    static void Range(Creature c)
    {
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
            if (a.Voile) pli0 = PliePeau(a, main, bas, arriere);
            else if (a.Main != null) pli0 = PliePlumes(a, bras, main, arriere);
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
            for (int i = 0; i < bras.Length; i += 3) if (bras[i].Length() > 0.22f * loin && (!a.Voile || Libre(a, bras[i]))) pts.Add(BrasPlie(a) * bras[i]);
            var h = MainPliee(a);
            for (int i = 0; i < main.Length; i += 3) pts.Add(BrasPlie(a) * a.Poignet + h * main[i]);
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

    static bool Libre(Aile a, Vector3 x) { var (flanc, main) = Tension(a, x); return flanc < 0.2f && main < 0.3f; }

    /// <summary>Resserrement du bras une fois l'aile pliée.</summary>
    public static Basis BrasPlie(Aile a) => a.Main != null ? a.BrasPlie : Basis.FromScale(new Vector3(a.Serre, 1, 1));

    /// <summary>Main repliée, dans le repère du bras avant resserrement.</summary>
    public static Basis MainPliee(Aile a) => new Basis(a.MainPlie) * a.DoigtsFermes;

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
