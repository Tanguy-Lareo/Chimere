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
    public double CalculMs;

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
        if (Enfonce > 0.08f) d.Add($"pied enfoncé de {Enfonce * 100:0} cm");
        if (GlisseParMetre > 8f) d.Add($"pieds qui patinent ({GlisseParMetre:0} cm/m)");
        if (VentreMin < -0.03f) d.Add($"ventre dans le sol ({-VentreMin * 100:0} cm)");
        return d;
    }
}

/// <summary>Une créature sur son couloir : avance seule sur la piste et relève la qualité de sa marche.</summary>
public partial class Coureur : Node3D
{
    public CreatureBlueprint Plan;
    public Creature Bete;
    public readonly Releve[] Releves = Piste.Epreuves.Select(e => new Releve { Course = e.Course }).ToArray();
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
        Bete = CreatureAssembler.Build(Plan);
        AssemblageMs = sw.Elapsed.TotalMilliseconds;
        Bete.Walker.GroundProbe = p => GlobalPosition.Y + Sol(ToLocal(p));
        AddChild(Bete);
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
        _elan = Mathf.MoveToward(_elan, vise, dt * 6f);
        var p = Bete.Position;
        bool virage = Epreuve == Piste.Epreuves.Length - 1;
        if (virage) _cap += dt * Mathf.Min(1.5f, _elan / 1.1f);
        p += new Vector3(Mathf.Sin(_cap), 0, Mathf.Cos(_cap)) * _elan * dt;
        // Le corps suit le relief en douceur, comme la capsule du joueur dans le monde.
        float sol = Piste.Hauteur(p.X, p.Z);
        _y = Mathf.Lerp(_y, sol, 1f - Mathf.Exp(-14f * dt));
        p.Y = _y;
        Bete.Position = p;
        Bete.Rotation = new Vector3(0, _cap, 0);
        Releves[Epreuve].Distance += _elan * dt;

        if (virage) { if (_cap >= Mathf.Tau) Fini = true; }
        else if (p.Z >= e.Fin) { Epreuve++; }
    }

    void Mesure(float dt)
    {
        var r = Releves[Epreuve];
        r.Temps += dt; r.Images++;
        if (Bete.Walker.Feet.All(f => f.stepping)) r.EnVol++;
        foreach (var (leg, pas, _) in Bete.Walker.Feet)
        {
            var bout = ToLocal(leg.Tip.GlobalPosition);
            float ecart = bout.Y - Sol(bout);
            // Un pied qui dépasse de quelques millimètres le nez d'une marche n'est pas « dans » la marche.
            float bord = Mathf.Min(Sol(bout - new Vector3(0, 0, 0.03f)), Sol(bout + new Vector3(0, 0, 0.03f)));
            r.Enfonce = Mathf.Max(r.Enfonce, Mathf.Min(-ecart, bord - bout.Y));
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
        foreach (var v in _ventre) { var p = ToLocal(piv * v); r.VentreMin = Mathf.Min(r.VentreMin, p.Y - Sol(p)); }
    }

    public List<string> Defauts()
    {
        var res = new List<string>();
        for (int i = 0; i < Releves.Length; i++) foreach (var d in Releves[i].Defauts()) res.Add($"{Piste.Epreuves[i].Nom} : {d}");
        return res;
    }

    /// <summary>Remarque de posture, indépendante de la marche.</summary>
    public string Posture() =>
        Bete.BalanceMargin < 0 ? $"déséquilibrée vers l'{(Bete.Balance > 0 ? "avant" : "arrière")} de {-Bete.BalanceMargin * 100:0} cm" : "équilibrée";
}
