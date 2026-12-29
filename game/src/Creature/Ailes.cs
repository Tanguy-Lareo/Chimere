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
    /// <summary>
    /// Aile qui porte sa forme repliée, sculptée dans le modèle : chaque sommet a une seconde place, en bouclier contre le flanc.
    /// Bouclier : axes de cette forme (vers l'arrière, vers le haut, vers l'extérieur) dans le repère du bras.
    /// Galbe : surface du second degré qui épouse le corps porteur, en part de l'échelle de la pièce.
    /// </summary>
    public bool Sculptee; public Basis Bouclier = Basis.Identity; public float[] Galbe;
    /// <summary>Le bouclier vu du tronc : de ses coordonnées vers l'espace du pivot du corps, échelle comprise.</summary>
    public Transform3D Flanc = Transform3D.Identity;
    /// <summary>Points les plus bas du bouclier, dans le repère du bras : la marche les tient hors du sol.</summary>
    public Vector3[] Bas;
    /// <summary>Taille gardée par une aile agrandie une fois repliée : ses rangs se recouvrent davantage, sinon elle avalerait la bête.</summary>
    public float Ferme = 1f;
    /// <summary>Corps du porteur vu du bouclier, adouci : là où il percerait encore (dos large et plat du crocodile), il repousse l'aile.</summary>
    public System.Func<float, float, float> Bosse;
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

    static readonly Dictionary<string, Vector4[]> _places = new();

    /// <summary>Places repliées d'une aile (arrière, haut, dehors, dehors sans l'épaisseur des plumes), depuis l'épaule ; vide si le modèle n'en porte pas.</summary>
    static Vector4[] Places(string id, Node3D aile)
    {
        string cle = id + aile.Name; if (_places.TryGetValue(cle, out var p)) return p;
        var l = new HashSet<Vector4>();
        foreach (var m in aile.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Append(aile as MeshInstance3D))
            for (int s = 0; s < (m?.Mesh?.GetSurfaceCount() ?? 0); s++) { if (Places(m.Mesh.SurfaceGetArrays(s)) is not { } q) return _places[cle] = System.Array.Empty<Vector4>(); l.UnionWith(q); }
        return _places[cle] = l.ToArray();
    }

    /// <summary>Seconde place de chaque sommet d'une surface, rangée par le modèle dans ses deux jeux d'UV ; nulle s'il n'en a pas.</summary>
    static Vector4[] Places(Godot.Collections.Array a)
    {
        if (a[(int)Mesh.ArrayType.TexUV].VariantType == Variant.Type.Nil || a[(int)Mesh.ArrayType.TexUV2].VariantType == Variant.Type.Nil) return null;
        var u = a[(int)Mesh.ArrayType.TexUV].AsVector2Array(); var v = a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        return u.Length == 0 || v.Length == 0 ? null : u.Zip(v, (x, y) => new Vector4(x.X, x.Y, y.X, y.Y)).ToArray();
    }

    /// <summary>Forme repliée d'une surface d'aile, dans le repère de son nœud (bras ou main) ; nulle si l'aile n'en a pas.</summary>
    public static Vector3[] Repliee(Creature c, Node3D maillage, Godot.Collections.Array surface)
    {
        foreach (var a in c.Wings)
        {
            if (!a.Sculptee || maillage != a.Node && !a.Node.IsAncestorOf(maillage)) continue;
            if (Places(surface) is not { } q) return null;
            bool main = a.Main != null && (maillage == a.Main || a.Main.IsAncestorOf(maillage)); var h = new Basis(a.MainPlie.Inverse());
            return q.Select(k => { var x = a.Bouclier * Epouse(a, k); return main ? h * (x - a.Poignet) : x; }).ToArray();
        }
        // Les épines d'échine du dragon, elles, restent dressées entre ses ailes.
        return c.Wings.Count == 2 && c.Wings.All(a => a.Sculptee && a.Main != null) ? surface[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : Scapulaires(c, maillage, surface[(int)Mesh.ArrayType.Vertex].AsVector3Array(), surface[(int)Mesh.ArrayType.Index].AsInt32Array()) : null;
    }

    /// <summary>
    /// Mouvement de chaque os d'aile, du repos à l'aile repliée, dans l'espace où « place » donne les nœuds. La voile d'une aile de peau est
    /// partagée entre le corps, le bras et la main : la peau en déduit la place à écrire pour que ces os la mènent ensemble au point voulu.
    /// </summary>
    public static Dictionary<Node3D, Transform3D> Mouvements(Creature c, System.Func<Node3D, Transform3D> place)
    {
        var res = new Dictionary<Node3D, Transform3D>();
        foreach (var a in c.Wings)
        {
            if (!a.Sculptee || !a.Voile) continue;
            var bras = place((Node3D)a.Node.GetParent()) * new Transform3D(new Basis(a.Pli), a.Origine + a.Ecart);
            res[a.Node] = bras * place(a.Node).AffineInverse(); res[a.Main] = bras * new Transform3D(new Basis(a.MainPlie), a.Poignet) * place(a.Main).AffineInverse();
        }
        return res;
    }

    /// <summary>Hauteur du sol sous la bête au repos, vue du pivot du corps ; très bas si elle n'a pas de pattes.</summary>
    static float Sol(Creature c) => c.Legs.Count == 0 ? -99f : c.Legs.Min(l => (PartValidator.RelativeTransform(l.Foot, c.BodyPivot) * l.TipOffset).Y);

    /// <summary>
    /// Plumes d'épaule, plantées dans le dos : sous une aile repliée elles s'effacent contre le corps. Sur leur oiseau elles y sont
    /// déjà ; sur un autre dos, ou agrandies, elles traverseraient le bouclier.
    /// </summary>
    static Vector3[] Scapulaires(Creature c, Node3D maillage, Vector3[] v, int[] index)
    {
        var t = PartValidator.RelativeTransform(maillage, c.BodyPivot); var retour = t.AffineInverse(); string id = c.Blueprint.Parts[Slots.Dos].Id;
        var ailes = c.Wings.OrderBy(a => a.Left ? 0 : 1).Select(a => (vers: a.Flanc.AffineInverse(), a, lieux: Places(id, a.Node).Select(k => Epouse(a, k)).ToArray())).ToArray();
        float large = ailes[0].lieux.Max(k => k.X) * 0.07f, sol = Sol(c); var hote = Chez(c) ? null : new Flanc(c); var res = (Vector3[])v.Clone();
        // Une plume s'efface d'un bloc : tirée par un seul coin, elle se dresserait en écharde.
        foreach (var plume in LivingSkin.Pieces(index.Select(i => v[i]).ToArray()))
        {
            var coins = plume.SelectMany(f => new[] { index[3 * f], index[3 * f + 1], index[3 * f + 2] }).Distinct().ToArray();
            var (vers, a, lieux) = ailes[coins.Sum(i => (t * v[i]).X) >= 0 ? 0 : 1]; float trop = 0;
            foreach (int i in coins)
            {
                var q = vers * (t * v[i]); float dessous = float.MaxValue;
                foreach (var k in lieux) if (Mathf.Abs(k.X - q.X) < large && Mathf.Abs(k.Y - q.Y) < large && k.Z < dessous) dessous = k.Z;
                trop = Mathf.Max(trop, q.Z - dessous);
            }
            // Sans passer de l'autre côté de l'échine, ni ressortir sous le ventre.
            trop = Mathf.Min(trop, coins.Average(i => Mathf.Abs((t * v[i]).X)) / a.Flanc.Basis.Z.Length() + 0.02f); trop = Mathf.Max(0f, trop);
            // Une plume de l'échine descend se cacher sous l'aile ; celle qui pend déjà sur le flanc n'a pas à descendre davantage.
            float descend = coins.Average(i => (vers * (t * v[i])).Y) > 0f ? Mathf.Min(1.6f * large, 1.5f * trop) : 0f;
            var place = coins.Select(i => a.Flanc * (vers * (t * v[i]) - new Vector3(0, descend, trop))).ToArray();
            float monte = Mathf.Max(0f, sol + 0.02f - place.Min(p => p.Y));   // manteau de 250 % : il pendrait dans le sol
            if (hote != null && place.MaxBy(p => p.Y) is var cime && hote.Dos(cime.Z) is < 1e3f and var dos)
            {
                // Sur un autre corps, elle ne dépasse ni de l'échine ni du ventre : elle se tasse vers sa racine.
                float ventre = hote.Ventre(cime.Z) + 0.05f, baisse = Mathf.Max(0f, cime.Y - dos + 0.01f), bas = place.Min(p => p.Y), tasse = Mathf.Clamp((cime.Y - baisse - ventre) / Mathf.Max(0.01f, cime.Y - bas), 0.12f, 1f);
                place = place.Select(p => cime + (p - cime) * tasse - new Vector3(0, baisse, 0)).ToArray(); monte = 0f;
            }
            for (int k = 0; k < coins.Length; k++) res[coins[k]] = retour * (place[k] + new Vector3(0, monte, 0));
        }
        return res;
    }

    /// <summary>Place d'un sommet replié une fois l'aile plaquée sur le corps qui la porte.</summary>
    static Vector3 Epouse(Aile a, Vector4 k) { k = Reduit(a.Ferme, k); return new(k.X, k.Y, a.Galbe == null ? k.Z : k.Z - k.W + Mathf.Max(Relief * k.W + Courbe(a.Galbe, k.X, k.Y), a.Bosse(k.X, k.Y))); }
    /// <summary>Place dans une aile fermée davantage : plus courte, et ses plumes plus minces encore, pour que rien ne bâille entre les rangs.</summary>
    static Vector4 Reduit(float f, Vector4 k) => f == 1f ? k : new(k.X * f, k.Y * f, k.W * f + (k.Z - k.W) * f * f, k.W * f);
    static float Courbe(float[] g, float x, float y) => g[0] + g[1] * x + g[2] * y + g[3] * x * x + g[4] * y * y + g[5] * x * y;

    /// <summary>Part du bombé d'origine gardée par le bouclier une fois plaqué ; poids du modèle face au corps ; poids d'un point où le corps dépasserait ; poids d'un point plus haut que le dos, qui se rabat vers l'échine ; poids du modèle là où il n'y a pas de corps.</summary>
    const float Relief = 0.80f, PoidsModele = 0.06f, PoidsDehors = 5f, PoidsDos = 0.15f, PoidsVide = 0.45f;

    /// <summary>
    /// Plaque le bouclier sur le flanc : la surface du second degré la plus proche du corps, plutôt dehors que dedans. Elle ne suit ni
    /// les muscles ni le poil, si bien que l'aile garde ses grands plans lisses, sur un oiseau comme sur un ours.
    /// </summary>
    static void Plaque(Aile a, Vector4[] places, Flanc flanc, Vector3 epaule, float ech, Vector3 arriere, Vector3 haut)
    {
        a.Galbe = null; float s = a.Cote; var pts = new List<(float x, float y, float e, float w)>();
        for (int i = 0; i < places.Length; i += 2)
        {
            var k = Reduit(a.Ferme, places[i]); var p = epaule + ech * (arriere * k.X + haut * k.Y); float l = flanc.Largeur(p.Y, p.Z);
            pts.Add((k.X, k.Y, k.W, l > 0f ? PoidsModele : PoidsVide)); if (l > 0f) pts.Add((k.X, k.Y, (l - epaule.X * s) / ech, 1f)); else if (p.Y > flanc.Dos(p.Z)) pts.Add((k.X, k.Y, -epaule.X * s / ech, PoidsDos));
        }
        float[] g = null;
        for (int tour = 0; tour < 6; tour++)
        {
            var m = new double[6, 7];
            foreach (var (x, y, e, w0) in pts)
            {
                double w = w0; if (g != null && w0 >= 1f && e > Courbe(g, x, y)) w *= PoidsDehors;
                double[] b = { 1, x, y, x * x, y * y, x * y };
                for (int i = 0; i < 6; i++) { for (int j = 0; j < 6; j++) m[i, j] += w * b[i] * b[j]; m[i, 6] += w * b[i] * e; }
            }
            for (int i = 0; i < 6; i++) m[i, i] += 1e-6;
            for (int i = 0; i < 6; i++)
            {
                int q = i; for (int j = i + 1; j < 6; j++) if (System.Math.Abs(m[j, i]) > System.Math.Abs(m[q, i])) q = j;
                for (int j = 0; j < 7; j++) (m[i, j], m[q, j]) = (m[q, j], m[i, j]);
                for (int r = 0; r < 6; r++) { if (r == i) continue; double f = m[r, i] / m[i, i]; for (int j = i; j < 7; j++) m[r, j] -= f * m[i, j]; }
            }
            g = Enumerable.Range(0, 6).Select(i => (float)(m[i, 6] / m[i, i])).ToArray();
        }
        a.Galbe = g; a.Bosse = (x, y) => { var p = epaule + ech * (arriere * x + haut * y); float l = flanc.Lisse(p.Y, p.Z); return l > 0f ? (l + 0.004f - epaule.X * s) / ech : float.MinValue; };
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
            for (int i = 0; i < su.Length; i++) { var (a, q) = (c.Wings[i], su[i]); (a.Pli, a.Ecart, a.Serre, a.BrasPlie, a.MainPlie, a.DoigtsFermes) = (q.Pli, q.Ecart, q.Serre, q.BrasPlie, q.MainPlie, q.DoigtsFermes); (a.Sculptee, a.Bouclier, a.Galbe, a.Flanc, a.Bas, a.Ferme, a.Bosse) = (q.Sculptee, q.Bouclier, q.Galbe, q.Flanc, q.Bas, q.Ferme, q.Bosse); }
            return;
        }
        Range(c);
        if (espece != null) _plis[espece] = c.Wings.ToArray();
    }

    /// <summary>Ailes déjà rangées, par espèce : chercher où une aile se loge le long du flanc est long, et deux sœurs la rangent pareil.</summary>
    static readonly Dictionary<string, Aile[]> _plis = new();
    /// <summary>Oublie les plis partagés (changement de monde).</summary>
    public static void Vide() => _plis.Clear();

    /// <summary>Pente des ailes sculptées, redressée autant qu'il faut pour que de très grandes ailes ne traînent pas par terre.</summary>
    static float HorsSol(Creature c, float tau)
    {
        var a = c.Wings[0]; if (c.Legs.Count == 0 || Places(c.Blueprint.Parts[Slots.Dos].Id, a.Node) is not { Length: > 0 } places) return tau;
        float sol = Sol(c);
        var parent = PartValidator.RelativeTransform((Node3D)a.Node.GetParent(), c.BodyPivot); float ech = parent.Basis.Scale.X, y = (parent * a.Origine).Y;
        float libre = (y - sol) * (Chez(c) ? 0.93f : 0.80f); ech *= Fermeture(c);
        for (float t = tau; t > tau - 0.7f; t -= 0.05f) if (places.Max(k => ech * (k.X * Mathf.Sin(t) - k.Y * Mathf.Cos(t))) < libre) return t;
        return tau - 0.7f;
    }

    /// <summary>Ailes portées par leur propre animal, à leur taille.</summary>
    static bool Chez(Creature c) => Fermeture(c) == 1f && c.Blueprint.Def(Slots.Dos)?.Animal == c.Blueprint.Def(Slots.Corps)?.Animal;

    /// <summary>
    /// Où l'épaule se range sur un corps étranger, une fois l'aile repliée : contre le flanc si l'aile agrandie la plante au large, plus bas si le
    /// bouclier dépasserait de l'échine, plus en arrière s'il avancerait devant la tête.
    /// </summary>
    static Vector3 Glisse(Creature c, Aile a, Vector4[] places, Flanc flanc, Vector3 epaule, float ech, Vector3 arriere, Vector3 haut)
    {
        if (Chez(c)) return epaule;
        float s = a.Cote, f = a.Ferme, r = Mathf.Max(1f, c.Blueprint.ScaleOf(Slots.Dos) / Mathf.Max(0.1f, c.Blueprint.ScaleOf(Slots.Corps)));
        if (f < 1f)
        {
            epaule.X = s * Mathf.Min(epaule.X * s, Mathf.Max(flanc.Autour(epaule.Y, epaule.Z), 0.5f * epaule.X * s));
            epaule.Z -= places.Max(k => (arriere * k.X + haut * k.Y).Z) * ech * (f - 1f / r);
        }
        float haute = 0f, loin = places.Max(k => k.X);
        foreach (var k in places) if (k.X > 0.05f * loin && k.X < 0.6f * loin) { var p = epaule + ech * f * (arriere * k.X + haut * k.Y); if (flanc.Dos(p.Z) is < 1e3f and var dos) haute = Mathf.Max(haute, p.Y - dos - 0.03f); }
        epaule.Y -= Mathf.Min(haute, 0.22f * Mathf.Max(0f, epaule.Y - Sol(c)));
        return epaule;
    }

    /// <summary>Part de sa taille gardée par une aile agrandie, une fois repliée.</summary>
    static float Fermeture(Creature c) => Mathf.Pow(Mathf.Max(1f, c.Blueprint.ScaleOf(Slots.Dos) / Mathf.Max(0.1f, c.Blueprint.ScaleOf(Slots.Corps))), -0.4f);

    static void Range(Creature c)
    {
        var flanc = new Flanc(c);
        float tau = Mathf.Max(0f, Pente(c) * 0.88f - 0.06f);
        // Sur un dos plat, des plumes rangées à l'horizontale se dresseraient en éventail au-dessus de la croupe : elles plongent un peu.
        if (Emplumee(c.Wings[0].Node)) tau = Mathf.Max(tau, 0.30f);
        // Aile de peau à soufflets : couchée dans la pente du flanc, elle aussi.
        else if (Places(c.Blueprint.Parts[Slots.Dos].Id, c.Wings[0].Node).Length > 0) tau = Mathf.Max(tau, 0.22f);
        tau = HorsSol(c, tau);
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
                if (Places(c.Blueprint.Parts[Slots.Dos].Id, a.Node).Length == 0) bas = Vector3.Up;
            }
            if (Places(c.Blueprint.Parts[Slots.Dos].Id, a.Node) is { Length: > 0 } places)
            {
                a.Ferme = Fermeture(c); var plantee = parent.Origin + parent.Basis * a.Origine; var epaule = Glisse(c, a, places, flanc, plantee, ech, arriere, -bas);
                a.Sculptee = true; a.Ecart = droit.Transposed() * (epaule - plantee) / ech; a.Pli = (droit.Transposed() * pli0).Orthonormalized().GetRotationQuaternion();
                a.Bouclier = pli0.Transposed() * new Basis(arriere, -bas, new Vector3(s, 0, 0));
                a.Flanc = new Transform3D(new Basis(arriere * ech, -bas * ech, new Vector3(s * ech, 0, 0)), epaule);
                Plaque(a, places, flanc, epaule, ech, arriere, -bas);
                a.Bas = new[] { 0f, 0.35f, 0.8f, 3f }.Select(x => a.Bouclier * Epouse(a, places.MaxBy(k => x * k.X - k.Y))).ToArray(); continue;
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
        /// <summary>Hauteur du dos à cette longueur ; infinie devant et derrière le corps.</summary>
        public float Dos(float z)
        {
            if (_dos.Count == 0) foreach (var (y, k) in _l.Keys) if (!_dos.TryGetValue(k, out int h) || y > h) _dos[k] = y;
            return _dos.TryGetValue(Mathf.FloorToInt(z / Pas), out int m) ? (m + 1) * Pas : float.MaxValue;
        }
        readonly Dictionary<int, int> _dos = new(), _ventre = new();
        /// <summary>Bas du corps à cette longueur.</summary>
        public float Ventre(float z)
        {
            if (_ventre.Count == 0) foreach (var (y, k) in _l.Keys) if (!_ventre.TryGetValue(k, out int h) || y < h) _ventre[k] = y;
            return _ventre.TryGetValue(Mathf.FloorToInt(z / Pas), out int m) ? m * Pas : float.MinValue;
        }
        readonly Dictionary<(int, int), float> _lisse = new();
        /// <summary>Demi-largeur adoucie : le plus large des cases voisines, puis leur moyenne, sans marche d'une case à l'autre. Nulle hors du corps.</summary>
        public float Lisse(float y, float z)
        {
            float Large(int i, int j) { float l = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (_l.TryGetValue((i + a, j + b), out var w)) l = Mathf.Max(l, w); return l; }
            float Case(int i, int j)
            {
                if (_lisse.TryGetValue((i, j), out var v)) return v;
                if (!_l.ContainsKey((i, j))) return _lisse[(i, j)] = 0f;
                float t = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) t += Large(i + a, j + b); return _lisse[(i, j)] = t / 9f;
            }
            float u = y / Pas - 0.5f, w = z / Pas - 0.5f; int m = Mathf.FloorToInt(u), n = Mathf.FloorToInt(w); u -= m; w -= n;
            return Mathf.Lerp(Mathf.Lerp(Case(m, n), Case(m, n + 1), w), Mathf.Lerp(Case(m + 1, n), Case(m + 1, n + 1), w), u);
        }
        /// <summary>Demi-largeur du corps à cette longueur, au plus large de la bande de hauteur voisine.</summary>
        public float Autour(float y, float z)
        {
            float l = 0; for (float dy = -0.21f; dy <= 0.08f; dy += Pas) for (int dz = -1; dz <= 1; dz++) l = Mathf.Max(l, Largeur(y + dy, z + dz * Pas)); return l;
        }
        public float Largeur(float y, float z) => _l.TryGetValue((Mathf.FloorToInt(y / Pas), Mathf.FloorToInt(z / Pas)), out var w) ? w : float.MinValue;
    }
}
