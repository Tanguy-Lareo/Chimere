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
        var fond = new Color(0.30f, 0.305f, 0.30f);
        AddChild(new WorldEnvironment { Environment = new Environment { BackgroundMode = Environment.BGMode.Color, BackgroundColor = fond, AmbientLightSource = Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.57f, 0.62f), AmbientLightEnergy = 0.8f, TonemapMode = Environment.ToneMapper.Filmic, GlowEnabled = true, GlowIntensity = 0.5f } });
        AddChild(new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.5f, LightColor = new Color(1f, 0.95f, 0.88f), RotationDegrees = new Vector3(-42, 60, 0), DirectionalShadowMaxDistance = 20f });
        AddChild(new DirectionalLight3D { LightEnergy = 0.4f, LightColor = new Color(0.65f, 0.74f, 0.86f), RotationDegrees = new Vector3(-15, -60, 0) });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(60, 60) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = fond * 0.8f, Roughness = 1f } });
        var cam = new Camera3D { Fov = 30 }; AddChild(cam); float angle = V("angle", "55").ToFloat();
        async System.Threading.Tasks.Task Images(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        foreach (var x in V("liste", "cerf@Tigre").Split(','))
        {
            var (qui, robe) = (x.Split('@')[0], x.Contains('@') ? x.Split('@')[1] : ""); var bp = Exemples.Get(qui); bp.Peinture.Couches.AddRange(RobesPretes.Get(robe));
            ulong t0 = Time.GetTicksMsec(); var c = CreatureAssembler.Build(bp); GD.Print($"{x} : {Time.GetTicksMsec() - t0} ms"); c.Walker.GroundProbe = _ => 0f; AddChild(c);
            RenderingServer.RenderLoopEnabled = false; await Images(12); RenderingServer.RenderLoopEnabled = true;
            float d = Mathf.Max(c.BodyLength * 1.45f, c.TopHeight * 1.9f) * 1.12f;
            async System.Threading.Tasks.Task Prend(string suffixe, Vector3 vise, float dist, float a)
            {
                a = Mathf.DegToRad(a); cam.Position = vise + new Vector3(Mathf.Sin(a), 0.16f, Mathf.Cos(a)) * dist; cam.LookAt(vise);
                await Images(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{sortie}/{x.Replace(':', '-').Replace('@', '_').Replace(' ', '-')}{suffixe}.png");
            }
            await Prend("", new Vector3(0, c.TopHeight * 0.47f, 0), d, angle);
            var tete = c.Head ?? c.Neck; if (tete != null && OS.GetCmdlineUserArgs().Contains("--cou")) await Prend("_cou", (c.Neck ?? tete).GlobalPosition.Lerp(tete.GlobalPosition, 0.6f), d * 0.42f, angle + 15);
            c.QueueFree(); await Images(1);
        }
        GetTree().Quit();
    }
}
