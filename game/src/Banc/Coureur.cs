using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Banc;

/// <summary>Mesures d'une épreuve.</summary>
public class Releve
{
    public float Temps, Distance, Glisse, EcartMax, EcartSomme, Enfonce, VentreMin = float.MaxValue;
    public int Appuis, Decolles, Pas, Images, EnVol;
    public bool Course;
    public float Patte = 0.6f;
    public double CalculMs;
    public int Epreuve;
    /// <summary>Plus grand pli de genou en une image (degrés) : une patte qui claque se voit.</summary>
    public float Genou;
    /// <summary>Quelle patte, et à quel instant de l'épreuve, pour retrouver le défaut à l'image.</summary>
    public string OuGenou = "", OuPied = "";
    /// <summary>Accélérations de la tête (m/s²), pour repérer les secousses.</summary>
    public readonly List<float> Secousses = new();
    /// <summary>Débattement de la tête et du poitrail à l'arrêt (m) : ni statue, ni pantin.</summary>
    public float Vie;
    /// <summary>Gestes : la bouche touche le sol, l'attaque porte devant, la tête ne s'enfonce pas.</summary>
    public bool Mange, Touche;
    public float Allonge, TeteMin = float.MaxValue;

    public float Secousse => Secousses.Count < 20 ? 0 : Secousses.OrderBy(x => x).ElementAt((int)(Secousses.Count * 0.98f));

    /// <summary>Glissement des pieds posés, en centimètres par mètre parcouru.</summary>
    public float GlisseParMetre => Distance > 0.5f ? Glisse * 100f / Distance : 0;
    /// <summary>Part des appuis où le pied est à plus de 5 cm du sol.</summary>
    public float TauxDecolle => Appuis > 0 ? 100f * Decolles / Appuis : 0;
    /// <summary>Part du temps où aucune patte ne porte (normal en course, pas au pas).</summary>
    public float TauxVol => Images > 0 ? 100f * EnVol / Images : 0;
    public float Cadence => Temps > 0 ? Pas / Temps : 0;
    public float Vitesse => Temps > 0 ? Distance / Temps : 0;

    public List<string> Defauts()
    {
        var d = new List<string>();
        if (TauxDecolle > 8f) d.Add($"pieds décollés du sol {TauxDecolle:0} % du temps");
        if (!Course && TauxVol > 15f) d.Add($"sautille au lieu de marcher ({TauxVol:0} % du temps en l'air)");
        if (Enfonce > 0.08f) d.Add($"pied enfoncé de {Enfonce * 100:0} cm ({OuPied})");
        if (GlisseParMetre > 8f) d.Add($"pieds qui patinent ({GlisseParMetre:0} cm/m)");
        if (Genou > (Course ? 52f : 45f) * Mathf.Clamp(Mathf.Sqrt(0.6f / Patte), 1f, 1.5f)) d.Add($"patte qui claque ({Genou:0}° en une image, {OuGenou})");
        if (Secousse > (Course ? 75f : 45f)) d.Add($"tête secouée ({Secousse:0} m/s²)");
        if (Epreuve == Piste.Place)
        {
            if (Pas > 1) d.Add($"piétine à l'arrêt ({Pas} pas)");
            if (Vie < 0.002f) d.Add("figée comme une statue");
            if (Vie > 0.17f) d.Add($"gigote à l'arrêt ({Vie * 100:0} cm)");
        }
        if (Epreuve == Piste.Gestes)
        {
            if (!Mange) d.Add("n'atteint pas le sol pour brouter");
            if (!Touche || Allonge < 0.06f) d.Add($"attaque sans allonge ({Allonge * 100:0} cm)");
            if (TeteMin < -0.05f) d.Add($"tête dans le sol ({-TeteMin * 100:0} cm)");
        }
        if (VentreMin < -0.03f) d.Add($"ventre dans le sol ({-VentreMin * 100:0} cm)");
        return d;
    }
}

/// <summary>Une créature sur son couloir : avance seule sur la piste et relève la qualité de sa marche.</summary>
public partial class Coureur : Node3D
{
    public CreatureBlueprint Plan;
    /// <summary>Sans souder la peau : la marche est la même, et le jugement bien plus rapide.</summary>
    public bool Cru;
    public Creature Bete;
    public readonly Releve[] Releves = Piste.Epreuves.Select((e, i) => new Releve { Course = e.Course, Epreuve = i }).ToArray();
    public int Epreuve { get; private set; }
    public bool Fini { get; private set; }
    public double AssemblageMs { get; private set; }

    float _y, _cap, _elan;
    readonly Dictionary<LegRig, (bool pas, Vector3 bout)> _avant = new();
    readonly List<Vector3> _ventre = new();

    public static float Sol(Vector3 local) => Piste.Hauteur(local.X, local.Z);

    public override void _Ready()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Bete = CreatureAssembler.Build(Plan, fuse: !Cru);
        AssemblageMs = sw.Elapsed.TotalMilliseconds;
        Bete.Walker.GroundProbe = p => GlobalPosition.Y + Sol(ToLocal(p));
        AddChild(Bete);
        foreach (var r in Releves) r.Patte = Mathf.Max(0.1f, Bete.Legs.Count > 0 ? Bete.Legs.Average(l => l.Length) : 0.6f);
        // Dessous du corps, en quelques points : ce qui ne doit jamais toucher le sol.
        if (Bete.Parts.TryGetValue(Slots.Corps, out var corps))
            foreach (var m in SeamFuser.OwnMeshes(corps))
            {
                var pts = m.Mesh.GetFaces().Select(v => PartValidator.RelativeTransform(m, Bete.BodyPivot) * v).ToList();
                foreach (var g in pts.GroupBy(v => Mathf.RoundToInt(v.Z * 6f))) _ventre.Add(g.MinBy(v => v.Y));
            }
        // La mesure passe après la marche procédurale de la même image.
        ProcessPriority = 10;
    }

    public float Avancement => Mathf.Clamp(Bete.Position.Z / Piste.Longueur, 0, 1);

    public override void _Process(double delta)
    {
        if (Fini) return;
        float dt = Mathf.Min((float)delta, 0.05f);
        Mesure(dt);

        var e = Piste.Epreuves[Epreuve];
        float vise = e.Course ? Bete.RunSpeed : Bete.WalkSpeed;
        var p = Bete.Position;
        if (Epreuve >= Piste.Place) { Immobile(dt); return; }
        _elan = Mathf.MoveToward(_elan, vise, dt * 6f);
        bool virage = Epreuve == Piste.Virage;
        if (virage) _cap += dt * Mathf.Min(1.5f, _elan / 1.1f);
        p += new Vector3(Mathf.Sin(_cap), 0, Mathf.Cos(_cap)) * _elan * dt;
        // Le corps suit le relief en douceur, comme la capsule du joueur dans le monde.
        float sol = Piste.Hauteur(p.X, p.Z);
        _y = Mathf.Lerp(_y, sol, 1f - Mathf.Exp(-14f * dt));
        p.Y = _y;
        Bete.Position = p;
        Bete.Rotation = new Vector3(0, _cap, 0);
        Releves[Epreuve].Distance += _elan * dt;

        if (virage) { if (_cap >= Mathf.Tau) { Epreuve = Piste.Place; _tFixe = 0; } }
        else if (p.Z >= e.Fin) { Epreuve++; }
    }

    float _tFixe, _mur;
    Aabb? _debat;
    Vector3 _tete, _vTete; int _nTete;
    readonly Dictionary<LegRig, Quaternion> _genou = new();

    /// <summary>Arrêt : elle ralentit, se pose, attend ; puis elle broute et attaque.</summary>
    void Immobile(float dt)
    {
        _elan = Mathf.MoveToward(_elan, 0, dt * 6f);
        Bete.Position += new Vector3(Mathf.Sin(_cap), 0, Mathf.Cos(_cap)) * _elan * dt;
        float avant = _tFixe;
        _tFixe += dt;
        var r = Releves[Epreuve]; var w = Bete.Walker;
        if (Epreuve == Piste.Place)
        {
            if (_tFixe < 1.6f) { r.Pas = 0; return; }   // le temps de poser les pieds
            var p = Bete.ToLocal(w.Mouth);
            _debat = _debat is { } b ? b.Expand(p) : new Aabb(p, Vector3.Zero);
            // Un regard fait tourner la tête : seuls comptent les mouvements de haut en bas et d'avant en arrière.
            r.Vie = new Vector2(_debat.Value.Size.Y, _debat.Value.Size.Z).Length();
            if (_tFixe > 6.5f) { Epreuve++; _tFixe = 0; w.StrikeLands += () => Releves[Piste.Gestes].Touche = true; }
            return;
        }
        if (_tFixe < 2.6f) w.Reach(w.GrazePoint(), MouthUse.Brouter);
        r.Mange |= w.MouthThere;
        float museau = Bete.ToLocal(w.Mouth).Z;
        r.TeteMin = Mathf.Min(r.TeteMin, Bete.ToLocal(w.Mouth).Y);
        if (avant < 3.8f && _tFixe >= 3.8f) { _mur = museau; w.Strike(null); }
        if (_tFixe > 3.8f)
        {
            float bout = museau;
            if (w.Attack == AttackKind.Griffes) foreach (var a in Bete.Arms) bout = Mathf.Max(bout, Bete.ToLocal(a.Tip.GlobalPosition).Z);
            if (w.Attack == AttackKind.Patte) foreach (var l in Bete.Legs) bout = Mathf.Max(bout, _mur + Bete.ToLocal(l.Tip.GlobalPosition).Z - w.Feet.Min(f => Bete.ToLocal(f.target).Z));   // du pied d'appui à celui qui frappe
            r.Allonge = Mathf.Max(r.Allonge, bout - _mur);
        }
        if (_tFixe > 5f) Fini = true;
    }

    static string Ou(LegRig l, Releve r) => $"{(l.Front ? "avant" : "arrière")} {(l.Left ? "gauche" : "droit")} à {r.Temps:0.0} s";

    /// <summary>Fluidité : plis de genou et à-coups de la tête, image par image.</summary>
    void Fluidite(Releve r, float dt)
    {
        foreach (var leg in Bete.Legs)
        {
            var q = leg.Lower.Basis.Orthonormalized().GetRotationQuaternion();
            if (_genou.TryGetValue(leg, out var o) && r.Temps > 0.3f && Mathf.RadToDeg(q.AngleTo(o)) * dt * 60f is var pli && pli > r.Genou) { r.Genou = pli; r.OuGenou = Ou(leg, r); }
            _genou[leg] = q;
        }
        if (Bete.Head == null) return;
        var p = Bete.Head.GlobalPosition;
        var v = (p - _tete) / dt;
        if (++_nTete > 2) { if (r.Temps > 0.3f && Epreuve != Piste.Gestes) r.Secousses.Add((v - _vTete).Length() / dt); }
        _tete = p; _vTete = v;
    }

    void Mesure(float dt)
    {
        var r = Releves[Epreuve];
        Fluidite(r, dt);
        r.Temps += dt; r.Images++; Raconte(r);
        // Au sortir de l'épreuve de course, elle court encore le temps de freiner : seules comptent les images où elle marche vraiment.
        if ((r.Course || _elan < 1.2f * Bete.WalkSpeed) && Bete.Walker.Feet.Any() && Bete.Walker.Feet.All(f => f.stepping)) r.EnVol++;
        foreach (var (leg, pas, _) in Bete.Walker.Feet)
        {
            var bout = ToLocal(leg.Tip.GlobalPosition);
            float ecart = bout.Y - Sol(bout);
            // Un pied qui dépasse de quelques millimètres le nez d'une marche n'est pas « dans » la marche.
            float bord = Mathf.Min(Sol(bout - new Vector3(0, 0, 0.03f)), Sol(bout + new Vector3(0, 0, 0.03f)));
            float creux = Mathf.Min(-ecart, bord - bout.Y); if (creux > r.Enfonce) { r.Enfonce = creux; r.OuPied = Ou(leg, r) + (pas ? ", levé" : ""); }
            bool connu = _avant.TryGetValue(leg, out var av);
            if (pas && connu && !av.pas) r.Pas++;
            if (!pas && connu && !av.pas)
            {
                r.Appuis++;
                r.EcartSomme += Mathf.Abs(ecart); r.EcartMax = Mathf.Max(r.EcartMax, ecart);
                if (ecart > 0.05f) r.Decolles++;
                r.Glisse += new Vector2(bout.X - av.bout.X, bout.Z - av.bout.Z).Length() / Mathf.Max(1, Bete.Legs.Count);
            }
            _avant[leg] = (pas, bout);
        }
        var piv = Bete.BodyPivot.GlobalTransform;
        float bas = float.MaxValue;
        foreach (var v in _ventre) { var p = ToLocal(piv * v); bas = Mathf.Min(bas, p.Y - Sol(p)); }
        r.VentreMin = Mathf.Min(r.VentreMin, bas); MesureGraves(piv, bas);
    }

    public List<string> Defauts()
    {
        var res = new List<string>();
        for (int i = 0; i < Releves.Length; i++) foreach (var d in Releves[i].Defauts()) res.Add($"{Piste.Epreuves[i].Nom} : {d}");
        return res;
    }

    float _penche, _terre, _tord; bool _invalide;

    /// <summary>Ce qu'on ne veut jamais voir, quelle que soit la bête : valeur invalide, renversée, sous terre, genou dans le sol.</summary>
    public List<string> Graves()
    {
        var l = new List<string>();
        if (_invalide) l.Add("position invalide");
        if (_penche > 65f) l.Add($"renversée ({_penche:0}°)");
        if (_terre > 0.15f) l.Add($"sous terre ({_terre * 100:0} cm)");
        if (_tord > 0.12f) l.Add($"genou dans le sol ({_tord * 100:0} cm)");
        return l;
    }

    /// <summary>« --trace=5 » : une ligne par image et par patte pendant l'épreuve n° 5, pour comprendre un défaut.</summary>
    public static int Trace = -1;
    void Raconte(Releve r)
    {
        if (Epreuve != Trace) return; var piv = Bete.BodyPivot; var t = Bete.Head == null ? Vector3.Zero : ToLocal(Bete.Head.GlobalPosition);
        GD.Print(System.FormattableString.Invariant($"T {Plan.Name} {r.Temps:0.000} corps {ToLocal(piv.GlobalPosition).Y:0.000} {Mathf.RadToDeg(piv.Rotation.X):0.0}° tête {t.X:0.000} {t.Y:0.000} {t.Z - Bete.Position.Z:0.000} ") + Bete.Walker.Tronc()
            + string.Concat(Bete.Walker.Feet.Select(f =>
            {
                var b = ToLocal(f.leg.Tip.GlobalPosition); var v = ToLocal(f.target); var h = ToLocal(f.leg.Upper.GlobalPosition); var k = ToLocal(f.leg.Lower.GlobalPosition);
                return System.FormattableString.Invariant($" | {(f.leg.Front ? "a" : "r")}{(f.leg.Left ? "g" : "d")}{(f.stepping ? "^" : "_")} manque {b.X - v.X:0.00} {b.Y - v.Y:0.00} {b.Z - v.Z:0.00} place {v.X - h.X:0.00} {v.Y - h.Y:0.00} {v.Z - h.Z:0.00} genou {k.X - h.X:0.00} {k.Y - h.Y:0.00} {k.Z - h.Z:0.00} ouvre {Mathf.RadToDeg(f.leg.Opening):0} x{f.leg.Etire:0.00}");
            })));
    }

    void MesureGraves(Transform3D piv, float ventre)
    {
        if (!piv.IsFinite()) _invalide = true;
        foreach (var l in Bete.Legs.Concat(Bete.Arms).Concat(Bete.Fins)) if (!l.Tip.GlobalTransform.IsFinite() || !l.Lower.GlobalTransform.IsFinite()) _invalide = true;
        if (Bete.Head != null && !Bete.Head.GlobalTransform.IsFinite()) _invalide = true;
        _penche = Mathf.Max(_penche, Mathf.RadToDeg(piv.Basis.Y.Normalized().AngleTo(Vector3.Up)));
        _terre = Mathf.Max(_terre, -ventre);
        foreach (var l in Bete.Legs) if (!l.Souple) { var k = ToLocal(l.Lower.GlobalPosition); _tord = Mathf.Max(_tord, Sol(k) - k.Y); }
    }

    /// <summary>Remarque de posture, indépendante de la marche.</summary>
    public string Posture() =>
        Bete.BalanceMargin < 0 ? $"déséquilibrée vers l'{(Bete.Balance > 0 ? "avant" : "arrière")} de {-Bete.BalanceMargin * 100:0} cm" : "équilibrée";
}
