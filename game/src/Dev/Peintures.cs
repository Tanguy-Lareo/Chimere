using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Galerie de bêtes peintes, pour juger les robes : une image par créature et par robe toute prête.
/// Peintures.tscn -- --liste=cerf@Tigre,loup@Panthère,dragon+tete:chimpanze@Noir et braise --out=/dossier [--angle=55] [--cou]
/// </summary>
public partial class Peintures : Node3D
{
    public override async void _Ready()
    {
        string V(string k, string d) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--" + k + "="))?[(k.Length + 3)..] ?? d;
        string sortie = V("out", "user://peintures"); PartRegistry.EnsureLoaded(); DirAccess.MakeDirRecursiveAbsolute(sortie);
        // Le décor de l'atelier : on juge les teintes sous la lumière où elles sont choisies.
        var scene = new BuilderUi.BuilderStage(); AddChild(scene); scene.SetProcess(false); float angle = V("angle", "125").ToFloat(); scene.FreeArea = new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size);
        async System.Threading.Tasks.Task Images(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        foreach (var x in V("liste", "cerf@Tigre").Split(','))
        {
            var (qui, robe) = (x.Split('@')[0], x.Contains('@') ? x.Split('@')[1] : ""); var bp = Exemples.Get(qui); bp.Peinture.Couches.AddRange(RobesPretes.Get(robe));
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
