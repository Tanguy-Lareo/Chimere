using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Paire de pattes du milieu, facultative : son ancre, son rôle dans la marche, sa longueur.</summary>
public static partial class CreatureAssembler
{
    static readonly Dictionary<string, Vector3> _flancs = new();

    /// <summary>
    /// Ouvre l'emplacement du milieu sur un corps à pattes : à mi-chemin des deux autres paires, sous la peau du flanc comme elles.
    /// Un modèle peut poser lui-même son ancre « Anchor_milieu_L » ; sinon elle se calcule. À appeler avant de plier le corps.
    /// </summary>
    static void OuvreMilieu(PartDef corps, Node3D body)
    {
        if (!PartRegistry.OuvreMilieu(corps) || body.FindChild("Anchor_milieu_L", true, false) != null) return;
        bool su; Vector3 ou;
        lock (_flancs) su = _flancs.TryGetValue(corps.Id, out ou);
        if (!su) { ou = Flanc(body); lock (_flancs) _flancs[corps.Id] = ou; }
        body.AddChild(new Node3D { Name = "Anchor_milieu_L", Position = ou });
    }

    static Vector3 Flanc(Node3D body)
    {
        Vector3 Ancre(string nom) => body.FindChild(nom, true, false) is Node3D a ? PartValidator.RelativeTransform(a, body).Origin : Vector3.Zero;
        Vector3 av = Ancre("Anchor_avant_L"), ar = Ancre("Anchor_arriere_L"), m = av.Lerp(ar, 0.52f);   // l'épaule déborde plus que la cuisse
        var chair = SeamFuser.OwnMeshes(body).SelectMany(n => { var xf = PartValidator.RelativeTransform(n, body); return Surface.Flesh(n.Mesh).Select(v => xf * v); }).ToArray();
        // Largeur de la peau à une hauteur et une abscisse données ; 0 : rien à cet endroit.
        float Large(float y, float z)
        {
            float x = 0;
            for (int i = 0; i + 2 < chair.Length; i += 3)
            {
                Vector3 a = chair[i], b = chair[i + 1], c = chair[i + 2];
                float d = (b.Z - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (b.Y - a.Y);
                if (Mathf.Abs(d) < 1e-9f) continue;
                float u = ((z - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (y - a.Y)) / d, v = ((b.Z - a.Z) * (y - a.Y) - (z - a.Z) * (b.Y - a.Y)) / d;
                if (u >= 0 && v >= 0 && u + v <= 1) x = Mathf.Max(x, a.X + u * (b.X - a.X) + v * (c.X - a.X));
            }
            return x;
        }
        // Ventre et dos au droit de la nouvelle paire : la hanche reste dans la chair, même sous une taille creusée.
        float bas = float.MaxValue, haut = float.MinValue, h0 = chair.Min(v => v.Y), h1 = chair.Max(v => v.Y);
        for (int i = 0; i <= 60; i++) { float y = Mathf.Lerp(h0, h1, i / 60f); if (Large(y, m.Z) > 0) { bas = Mathf.Min(bas, y); haut = Mathf.Max(haut, y); } }
        if (haut <= bas) return m;
        m.Y = Mathf.Clamp(m.Y, Mathf.Lerp(bas, haut, 0.28f), Mathf.Lerp(bas, haut, 0.7f));
        // Aussi enfoncée sous la peau que les deux autres hanches.
        float Creux(Vector3 a) => Large(a.Y, a.Z) is > 0.01f and var l ? Mathf.Clamp(a.X / l, 0.45f, 0.95f) : 0.7f;
        m.X = Large(m.Y, m.Z) * 0.5f * (Creux(av) + Creux(ar));
        return m;
    }

    /// <summary>
    /// Rang et rôle de chaque membre. Avec trois paires au sol, celle du milieu suit les deux autres ; avec deux, elle tient lieu
    /// de celle qui manque : un corps dont les membres avant sont des bras marche sur le milieu et l'arrière.
    /// </summary>
    static void Rangs(Creature c, CreatureBlueprint bp)
    {
        c.Parts.TryGetValue(Slots.Milieu, out var g); c.Parts.TryGetValue(Slots.Milieu + "_R", out var d);
        foreach (var l in c.Legs.Concat(c.Arms).Concat(c.Fins)) l.Rang = g != null && (l.Root == g || l.Root == d) ? 1 : l.Front ? 0 : 2;
        if (g == null) return;
        bool avant = c.Legs.Any(l => l.Rang == 0), arriere = c.Legs.Any(l => l.Rang == 2);
        foreach (var l in c.Legs.Where(l => l.Rang == 1)) { l.Mediane = avant && arriere; l.Front = arriere && !avant; }
        // Une patte avant toute droite garde le pli d'une patte avant.
        if (bp.Def(Slots.Milieu).Type == PartType.MembreAvant)
            foreach (var l in c.Legs.Concat(c.Arms).Where(l => l.Rang == 1))
            {
                var bout = l.Knee + l.Ankle;
                if (Mathf.Abs(bout.Y) > 1e-4f && Mathf.Abs(l.Knee.Z - bout.Z * l.Knee.Y / bout.Y) <= 0.01f) l.BendSign = -1f;
            }
    }

    /// <summary>
    /// La paire du milieu se met à la longueur que demandent les deux autres, sans rien changer à l'assiette du tronc.
    /// L'échelle choisie par le joueur s'ajoute par-dessus et garde son effet.
    /// </summary>
    static void AccordeMilieu(Creature c, CreatureBlueprint bp, LegRig f, LegRig h)
    {
        if (f == null || h == null) return;
        (Vector3 hanche, float chute) Pose(LegRig l)
        {
            var t = PartValidator.RelativeTransform(l.Root, c.BodyPivot);
            return (t * l.Upper.Position, Mathf.Max(0.05f, -l.RestReach.Y) * Mathf.Abs(t.Basis.Scale.Y));
        }
        var (pf, df) = Pose(f); var (ph, dh) = Pose(h);
        float place = 0.5f * Mathf.Abs(pf.Z - ph.Z);
        foreach (var l in c.Legs.Where(l => l.Mediane && !l.Souple))
        {
            var (p, d) = Pose(l);
            float t = Mathf.Abs(pf.Z - ph.Z) < 0.02f ? 0.5f : Mathf.Clamp((p.Z - ph.Z) / (pf.Z - ph.Z), 0, 1);
            float faut = Mathf.Max(0.05f, p.Y - Mathf.Lerp(ph.Y - dh, pf.Y - df, t));
            // Un peu plus longue que juste : elle reste souple sur les bosses. Une patte écartée et bien trop courte (crocodile sous un
            // dromadaire) se redresse d'abord, puis seulement grandit davantage.
            float k = 1.03f * faut / d, droite = l.Droite * d / Mathf.Max(0.05f, -l.RestReach.Y);
            if (k > 1.5f) k = Mathf.Clamp(faut / droite, 1.5f, 2.6f);
            else if (l.Upper is MeshInstance3D { Mesh: not null } cuisse && cuisse.GetAabb().Size.Z * Mathf.Abs(l.Root.Basis.Scale.Y) * k > 0.8f * place)
                k = Mathf.Min(k, Mathf.Max(0.8f * k, 1.12f * faut / droite));   // cuisses serrées l'une contre l'autre : celle du milieu s'affine, en se redressant
            l.Root.Basis = l.Root.Basis.Scaled(Vector3.One * Mathf.Max(k, 0.45f) * TailleMilieu(bp));
        }
    }

    /// <summary>
    /// Taille de la paire du milieu par rapport aux deux autres, sur lesquelles elle se règle : trois paires réduites de moitié restent
    /// d'accord entre elles, et une paire laissée à 1 suit ses voisines.
    /// </summary>
    static float TailleMilieu(CreatureBlueprint bp)
    {
        float s = bp.ScaleOf(Slots.Milieu), r = s / Mathf.Sqrt(bp.ScaleOf(Slots.Avant) * bp.ScaleOf(Slots.Arriere));
        return Mathf.Abs(Mathf.Log(r)) < Mathf.Abs(Mathf.Log(s)) ? r : s;
    }

    /// <summary>Trop courte pour toucher le sol entre deux paires qui portent, elle pend sous le ventre comme de petits bras au lieu de courir dans le vide.</summary>
    static bool Pend(CreatureBlueprint bp, string slot) => slot == Slots.Milieu && TailleMilieu(bp) < 0.85f && bp.IsGrounded(Slots.Avant) && bp.IsGrounded(Slots.Arriere);

    /// <summary>
    /// Amincit d'avant en arrière la cuisse du milieu quand elle empiète sur ses voisines : posées l'une dans l'autre, elles se
    /// souderaient en une seule nappe de peau qui se tend à chaque pas. Le genou garde sa taille, le squelette ne change pas.
    /// </summary>
    static void AffineMilieu(Creature c, CreatureBlueprint bp)
    {
        var tous = c.Legs.Concat(c.Arms).Concat(c.Fins).ToList();
        foreach (var l in tous.Where(l => l.Rang == 1 && !l.Souple))
        {
            var (de, a) = Epaisseur(c, l);
            float hanche = (PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position).Z, libre0 = float.MinValue, libre1 = float.MaxValue;
            foreach (var v in tous.Where(v => v.Rang != 1 && v.Left == l.Left && !v.Replie && !v.Souple))
                if (v.Rang == 2) libre0 = Epaisseur(c, v).a; else libre1 = Epaisseur(c, v).de;
            float Part(float place, float prend) => prend < 0.02f ? 1f : Mathf.Snapped(Mathf.Clamp((place - 0.03f) / prend, 0.45f, 1f), 0.05f);
            float arriere = Part(hanche - libre0, hanche - de), avant = Part(libre1 - hanche, a - hanche);
            if (arriere > 0.97f && avant > 0.97f) continue;
            float genou = l.Knee.Y; int i = 0;
            foreach (var m in Cuisse(l).ToList())
            {
                var cle = (bp.Def(Slots.Milieu).Id, $"cuisse {arriere:0.00} {avant:0.00}", i++);
                if (!_fitted.TryGetValue(cle, out var mesh))
                {
                    var xf = PartValidator.RelativeTransform(m, l.Upper); var retour = xf.AffineInverse();
                    _fitted[cle] = mesh = SpineCurve.Warp(m.Mesh, v =>
                    {
                        var p = xf * v; float axe = l.Knee.Z * Mathf.Clamp(p.Y / genou, 0f, 1f), z = p.Z - axe;
                        return retour * new Vector3(p.X, p.Y, axe + z * Mathf.Lerp(z < 0 ? arriere : avant, 1f, Mathf.SmoothStep(0.65f, 1f, p.Y / genou)));
                    });
                }
                m.Mesh = mesh;
            }
        }
    }

    static IEnumerable<MeshInstance3D> Cuisse(LegRig l) => SeamFuser.OwnMeshes(l.Root).Where(m => m == l.Upper || l.Upper.IsAncestorOf(m) && m != l.Lower && !l.Lower.IsAncestorOf(m));

    /// <summary>Étendue d'avant en arrière d'une cuisse, au repos, dans le repère du tronc.</summary>
    static (float de, float a) Epaisseur(Creature c, LegRig l)
    {
        float de = float.MaxValue, a = float.MinValue;
        foreach (var m in Cuisse(l)) { var b = PartValidator.RelativeTransform(m, c.BodyPivot) * m.GetAabb(); de = Mathf.Min(de, b.Position.Z); a = Mathf.Max(a, b.End.Z); }
        return de < a ? (de, a) : (0, 0);
    }

    /// <summary>
    /// Pieds trop larges pour la voie (gorille sous un lion) : à la pose d'assemblage ils se toucheraient, la peau les souderait l'un à
    /// l'autre et une nappe se tendrait sous le ventre à chaque pas. La paire s'ouvre donc avant la soudure. Au milieu, la marche
    /// reprend l'écart (« Voie ») : les pieds se posent aussi loin l'un de l'autre.
    /// </summary>
    static void Degage(Creature c, CreatureBlueprint bp)
    {
        foreach (var l in c.Legs.Concat(c.Arms).Where(l => !l.Souple && (l.Rang == 1 || c.Legs.Contains(l) && bp.Def(Slots.Membres[l.Rang])?.Animal != bp.Def(Slots.Corps)?.Animal)))
        {
            var bout = l.Lower.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(m => m.Mesh != null).ToList();
            if (l.Lower is MeshInstance3D { Mesh: not null } mollet) bout.Add(mollet);
            var haut = PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position; var pose = l.Upper.Basis; float angle = 0f;
            var faces = bout.Select(m => (m, m.Mesh.GetFaces())).ToList();
            for (int tour = 0; tour < 5; tour++)
            {
                float manque = 0f;
                foreach (var (m, f) in faces)
                {
                    var xf = PartValidator.RelativeTransform(m, c.BodyPivot);
                    foreach (var v in f) { var p = xf * v; float jambe = haut.Y - p.Y; if (jambe > 0.05f) manque = Mathf.Max(manque, (0.02f + 0.02f * jambe - p.X * l.Mirror) / jambe); }
                }
                // Devant et derrière, seule une paire étrangère au corps, dont les pieds se touchent vraiment, s'ouvre.
                if (manque < (tour == 0 && l.Rang != 1 ? 0.02f / 0.6f : 0.004f)) break;
                angle = Mathf.Min(0.5f, angle + manque); l.Upper.Basis = new Basis(Vector3.Back, angle) * pose;
            }
            if (l.Rang == 1) l.Voie = Mathf.Tan(angle) * Mathf.Max(0f, -l.RestReach.Y) * Mathf.Abs(PartValidator.RelativeTransform(l.Root, c.BodyPivot).Basis.Scale.Y);
        }
    }
}
