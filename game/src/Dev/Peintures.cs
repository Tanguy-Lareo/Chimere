using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Galerie de bêtes peintes, pour juger les robes : une image par créature et par robe toute prête.
/// Ou les espèces sauvages d'une planète, avec leurs robes tirées au sort : --planete=7 [--etrangete=0.8] [--pays=Neige,Feu]
/// Peintures.tscn -- --liste=cerf@Tigre,loup@Panthère,dragon+tete:chimpanze@Noir et braise --out=/dossier [--angle=55] [--cou]
/// </summary>
public partial class Peintures : Node3D
{
    /// <summary>« --planete=7 --mesure » : ce que coûte la robe d'une bête sauvage, étape par étape, avec et sans, au meilleur de cinq passes.</summary>
    static void Mesure(System.Collections.Generic.List<CreatureBlueprint> plans)
    {
        var noms = new[] { "pièces (jeu)", "tri (fond)", "union (jeu)", "soudure et robe (fond)", "peau (jeu)" }; var tot = new double[2, 5]; var pire = new double[2, 5]; int n = 0;
        foreach (var plan in plans.Where(q => !q.Peinture.Vide))
        {
            var nu = plan.Clone(); nu.Peinture.Couches.Clear(); var best = new double[2, 5]; for (int i = 0; i < 10; i++) best[i / 5, i % 5] = double.MaxValue; n++;
            for (int passe = 0; passe < 10; passe++)
            {
                int k = passe % 2, e = 0; var m = System.Diagnostics.Stopwatch.StartNew(); void Note() { best[k, e] = System.Math.Min(best[k, e], m.Elapsed.TotalMilliseconds); e++; m.Restart(); }
                var c = CreatureAssembler.Build(k == 0 ? nu : plan, differe: true); Note(); c.Living.Trie(); Note(); c.Living.Unit(); Note(); c.Living.Soude(); Note(); CreatureAssembler.Acheve(c); Note(); c.Free();
            }
            for (int k = 0; k < 2; k++) for (int e = 0; e < 5; e++) { tot[k, e] += best[k, e]; pire[k, e] = System.Math.Max(pire[k, e], best[k, e]); }
        }
        for (int e = 0; e < 5; e++) GD.Print($"[mesure] {noms[e],-24} sans robe {tot[0, e] / n,6:0.0} ms (pire {pire[0, e]:0})   avec {tot[1, e] / n,6:0.0} ms (pire {pire[1, e]:0})");
    }

    /// <summary>« --mesure-betes » : ce que coûte l'assemblage de chaque bête sur le fil du jeu, sans union, première puis seconde fois.</summary>
    static void MesureBetes()
    {
        foreach (var a in PartRegistry.Animals)
        {
            string l = ""; for (int k = 0; k < 2; k++) { var m = System.Diagnostics.Stopwatch.StartNew(); var bp = CreatureBlueprint.Pure(a); double t0 = m.Elapsed.TotalMilliseconds; var c = CreatureAssembler.Build(bp, false, differe: true); double t1 = m.Elapsed.TotalMilliseconds; c.Living.Trie(); c.Living.Soude(); double t2 = m.Elapsed.TotalMilliseconds; CreatureAssembler.Acheve(c, false); l += $"  fiche {t0:0} pièces {t1 - t0:0} (fond {t2 - t1:0}) peau {m.Elapsed.TotalMilliseconds - t2:0}"; c.Free(); }
            GD.Print($"[mesure] {a,-12}{l}");
        }
    }

    public override async void _Ready()
    {
        string V(string k, string d) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--" + k + "="))?[(k.Length + 3)..] ?? d;
        string sortie = V("out", "user://peintures"); PartRegistry.EnsureLoaded(); if (OS.GetCmdlineUserArgs().Contains("--mesure-betes")) { MesureBetes(); GetTree().Quit(); return; }
        DirAccess.MakeDirRecursiveAbsolute(sortie);
        // Le décor de l'atelier : on juge les teintes sous la lumière où elles sont choisies.
        var scene = new BuilderUi.BuilderStage(); AddChild(scene); scene.SetProcess(false); float angle = V("angle", "125").ToFloat(); scene.FreeArea = new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size);
        async System.Threading.Tasks.Task Images(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        CreatureBlueprint Peinte(string x) { var bp = Exemples.Get(x.Split('@')[0]); if (x.Contains('@')) bp.Peinture.Couches.AddRange(RobesPretes.Get(x.Split('@')[1].TrimEnd('!')).Select(k => x.EndsWith('!') ? k.Avec(z => z.Effet = Effet.Luisant) : k)); return bp; }
        var liste = V("liste", "cerf@Tigre").Split(',').Select(x => (nom: x, plan: Peinte(x))).ToList();
        if (V("planete", "") is { Length: > 0 } graine)
        {
            var p = World.ParamPlanete.Hasard(graine.ToInt()); if (V("etrangete", "") is { Length: > 0 } e) p.Etrangete = e.ToFloat(); var pays = V("pays", "").Split(',', System.StringSplitOptions.RemoveEmptyEntries);
            var especes = World.Especes.Genere(p).Where(q => pays.Length == 0 || pays.Contains(q.Pays.ToString())).ToList(); GD.Print($"planète {p.Graine}, étrangeté {p.Etrangete:0.00}");
            foreach (var q in especes) GD.Print($"{q.Id:00} {q.Pays} {q.Regime} : {string.Join(" ", q.Plan.Parts.Values.Select(i => PartRegistry.Get(i.Id).Animal).Where(a => a != "").Distinct())} | {string.Join(" + ", q.Plan.Peinture.Couches.Select(c => $"{c.Motif}{(c.Effet == Effet.Mat ? "" : "/" + c.Effet)}"))}");
            if (OS.GetCmdlineUserArgs().Contains("--mesure")) { Mesure(especes.Select(q => q.Plan).ToList()); GetTree().Quit(); return; }
            liste = especes.Select(q => ($"{q.Id:00}-{q.Pays}-{q.Regime}", q.Plan)).ToList();
        }
        foreach (var (x, bp) in liste)
        {
            ulong t0 = Time.GetTicksMsec(); var c = CreatureAssembler.Build(bp); GD.Print($"{x} : {Time.GetTicksMsec() - t0} ms"); scene.SetCreature(c, true);
            RenderingServer.RenderLoopEnabled = false; await Images(12); RenderingServer.RenderLoopEnabled = true;
            async System.Threading.Tasks.Task Prend(string suffixe)
            {
                await Images(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{sortie}/{x.Replace(':', '-').Replace('@', '_').Replace(' ', '-')}{suffixe}.png");
            }
            scene.SetView(angle, 8, 0.86f); await Prend("");
            if ((c.Head ?? c.Neck) is { } tete && OS.GetCmdlineUserArgs().Contains("--cou"))
            {
                var vise = (c.Neck ?? tete).GlobalPosition.Lerp(tete.GlobalPosition, 0.6f); float a = Mathf.DegToRad(angle - 15), d = scene.Camera.GlobalPosition.DistanceTo(vise) * 0.42f; scene.Camera.HOffset = scene.Camera.VOffset = 0;
                scene.Camera.GlobalPosition = vise + new Vector3(Mathf.Sin(a), 0.16f, Mathf.Cos(a)) * d; scene.Camera.LookAt(vise); await Prend("_cou");
            }
            scene.RemoveChild(c); c.QueueFree(); await Images(1);
        }
        GetTree().Quit();
    }
}
