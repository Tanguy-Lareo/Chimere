using System;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>Épreuve du coup de patte, image par image et sans affichage, sur sol plat puis bosselé.</summary>
public static class EssaiPatte
{
    static readonly string[] Frappeurs =
    {
        "serpentaire", "serpentaire+pattes@0.4", "serpentaire+pattes@2", "serpentaire+corps@2", "loup+pattes:serpentaire", "lion+pattes:serpentaire", "crocodile+pattes:serpentaire", "aigle+pattes:serpentaire",
        "casoar", "casoar+pattes@0.4", "casoar+pattes@2", "loup+pattes:casoar",   // elles ruent
    };
    /// <summary>Un autre appui, des bras ou des cornes : la bête garde son arme.</summary>
    static readonly string[] Autres = { "aigle", "faucon", "corbeau", "loup", "coureur", "centaure", "loup+arriere:serpentaire", "serpentaire+avant:loup", "loup+milieu:serpentaire", "loup+milieu:serpentaire+arriere:serpentaire" };

    public static void Passe(Node parent, Action<string, bool> verdict)
    {
        foreach (var nom in Autres)
        {
            var c = CreatureAssembler.Build(Exemples.Get(nom), animated: false, fuse: false);
            verdict($"{nom} n'attaque pas du pied", c.Walker.Attack != AttackKind.Patte); c.Free();
        }
        foreach (var nom in Frappeurs) foreach (bool bosses in new[] { false, true }) Coup(parent, nom, bosses, verdict);
    }

    static void Coup(Node parent, string nom, bool bosses, Action<string, bool> verdict)
    {
        float Sol(Vector3 p) => bosses ? 0.09f * Mathf.Sin(3.1f * p.X + 0.6f) + 0.10f * Mathf.Sin(2.7f * p.Z) : 0f;
        var c = CreatureAssembler.Build(Exemples.Get(nom)); var w = c.Walker; w.GroundProbe = p => Sol(p);
        c.ProcessMode = Node.ProcessModeEnum.Disabled; parent.AddChild(c); c.Position = new Vector3(0.7f, Sol(new Vector3(0.7f, 0, 0)), 0);
        const float dt = 1f / 60f;
        void Images(int n) { for (int i = 0; i < n; i++) w._Process(dt); }
        Images(120);
        bool porte = false; w.StrikeLands += () => porte = true;
        float jambe = c.Legs.Average(l => l.RestDrop), glisse = 0, sous = 0, leve = 99, ecart = 0, retour = 0, bascule = 0, rue = 0; bool ruade = nom.StartsWith("casoar") || nom.EndsWith("casoar"); var tour = new LegRig[2];
        if (w.Attack != AttackKind.Patte) { verdict($"{nom} attaque du pied", false); c.QueueFree(); return; }
        for (int k = 0; k < 2; k++)
        {
            var repos = c.Legs.ToDictionary(l => l, l => l.Tip.GlobalPosition); float haut = 0; LegRig f = null;
            w.Strike(null);
            for (int i = 1; i <= 80; i++)
            {
                w._Process(dt); float t = i * dt;
                foreach (var l in c.Legs) { var b = l.Tip.GlobalPosition; sous = Mathf.Max(sous, Sol(b) - b.Y); if (t < ProceduralWalker.Windup && b.Y - repos[l].Y > haut) { haut = b.Y - repos[l].Y; f = l; } }
                if (f == null || t < 0.1f) continue;
                var appui = c.Legs.First(l => l != f);
                if (t < 0.5f) glisse = Mathf.Max(glisse, appui.Tip.GlobalPosition.DistanceTo(repos[appui]));
                // Sur une patte, le bassin vient au-dessus d'elle.
                if (t is > 0.17f and < 0.30f) { float d = Mathf.Abs(repos[appui].X - repos[f].X) * 0.5f, x = (c.BodyPivot.GlobalPosition.X - c.GlobalPosition.X) / (appui.Tip.GlobalPosition.X - c.GlobalPosition.X); if (d > 0.01f) bascule = Mathf.Max(bascule, x); }
                if (t is > ProceduralWalker.Impact + 0.06f and < 0.49f) { if (ruade) rue = Mathf.Max(rue, (f.Tip.GlobalPosition.Y - Sol(f.Tip.GlobalPosition)) / jambe); else ecart = Mathf.Max(ecart, Mathf.Abs(f.Tip.GlobalPosition.Y - Sol(f.Tip.GlobalPosition))); }
            }
            tour[k] = f; leve = Mathf.Min(leve, haut / jambe);
            foreach (var l in c.Legs) retour = Mathf.Max(retour, l.Tip.GlobalPosition.DistanceTo(repos[l]));
        }
        bool bon = porte && tour[0] != tour[1] && tour[0] != null && leve > 0.2f && glisse < 0.05f * Mathf.Max(1f, jambe) && sous < 0.03f && ecart < 0.05f && retour < 0.16f * jambe + 0.03f && bascule > 0.4f && (!ruade || rue is > 0.5f and < 1.3f);
        verdict($"{nom}, sol {(bosses ? "bosselé" : "plat")} : pied levé à {leve:0.00} patte, appui {glisse * 100:0.0} cm, sous le sol {sous * 100:0.0} cm, {(ruade ? $"ruade à {rue:0.00} patte" : $"frappe à {ecart * 100:0.0} cm du sol")}, retour {retour * 100:0.0} cm, report {bascule:0.00}{(tour[0] == tour[1] ? ", même patte" : "")}{(porte ? "" : ", ne porte pas")}", bon);
        c.QueueFree();
    }
}
