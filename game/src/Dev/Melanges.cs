using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Galerie de mélanges, pour juger les jonctions : une image par créature, vue d'ensemble et gros plan de l'encolure.
/// Melanges.tscn -- --liste=cerf+tete:bison,dragon+tete:chimpanze --out=/dossier
/// </summary>
public partial class Melanges : Node3D
{
    public override async void _Ready()
    {
        string V(string k, string d) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--" + k + "="))?[(k.Length + 3)..] ?? d;
        string sortie = V("out", "user://melanges"); PartRegistry.EnsureLoaded(); DirAccess.MakeDirRecursiveAbsolute(sortie);
        var fond = new Color(0.36f, 0.36f, 0.355f);
        AddChild(new WorldEnvironment { Environment = new Environment { BackgroundMode = Environment.BGMode.Color, BackgroundColor = fond, AmbientLightSource = Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.57f, 0.62f), AmbientLightEnergy = 0.8f, TonemapMode = Environment.ToneMapper.Filmic } });
        AddChild(new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.5f, LightColor = new Color(1f, 0.95f, 0.88f), RotationDegrees = new Vector3(-42, 60, 0), DirectionalShadowMaxDistance = 20f });
        AddChild(new DirectionalLight3D { LightEnergy = 0.4f, LightColor = new Color(0.65f, 0.74f, 0.86f), RotationDegrees = new Vector3(-15, -60, 0) });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(60, 60) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = fond * 0.8f, Roughness = 1f } });
        var cam = new Camera3D { Fov = 30 }; AddChild(cam);
        async System.Threading.Tasks.Task Images(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        foreach (var nom in V("liste", "cerf+tete:bison,dragon+tete:chimpanze").Split(','))
        {
            var c = CreatureAssembler.Build(Exemples.Get(nom)); c.Walker.GroundProbe = _ => 0f; AddChild(c);
            RenderingServer.RenderLoopEnabled = false; await Images(12); RenderingServer.RenderLoopEnabled = true;
            float d = Mathf.Max(c.BodyLength * 1.45f, c.TopHeight * 1.9f) * 1.25f; var but = new Vector3(0, c.TopHeight * 0.47f, 0);
            async System.Threading.Tasks.Task Prend(string suffixe, Vector3 vise, float dist, float angle)
            {
                float a = Mathf.DegToRad(angle); cam.Position = vise + new Vector3(Mathf.Sin(a), 0.16f, Mathf.Cos(a)) * dist; cam.LookAt(vise);
                await Images(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{sortie}/{nom.Replace(':', '-')}{suffixe}.png");
            }
            await Prend("", but, d, 55);
            var tete = c.Head ?? c.Neck; if (tete != null) await Prend("_cou", (c.Neck ?? tete).GlobalPosition.Lerp(tete.GlobalPosition, 0.6f), d * 0.42f, 70);
            c.QueueFree(); await Images(1);
        }
        GetTree().Quit();
    }
}
