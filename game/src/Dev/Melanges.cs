using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Galerie de mélanges, pour juger les jonctions : une image par créature, vue d'ensemble et gros plan de l'encolure.
/// Melanges.tscn -- --liste=cerf+tete:bison,dragon+tete:chimpanze --out=/dossier
/// « --pres=tete » (cou, avant, arriere, queue, dos) : une seule image par bête, serrée sur ce raccord ; une bête dite « nom!angle » se voit sous cet angle.
/// « --gestes » : au lieu de l'encolure, la même bête à l'arrêt, au pas, en course, en attaque et au repas (extreme12, loup+avant@2…).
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
        // Le temps passe à la main, sans rendu : seule l'image du geste est dessinée.
        async System.Threading.Tasks.Task Gestes(Creature c, string nom)
        {
            var w = c.Walker; w.SetProcess(false); float z = 0;
            void Passe(float t, float v = 0, System.Action chaque = null) { for (; t > 0; t -= 1 / 60f) { z += v / 60f; c.Position = new Vector3(0, 0, z); chaque?.Invoke(); w._Process(1 / 60.0); } }
            async System.Threading.Tasks.Task Prend(string suffixe, float angle)
            {
                float d = Mathf.Max(Mathf.Max(c.BodyLength * 1.45f, 0.8f * c.BodyWidth), c.TopHeight * 1.9f) * 1.36f, a = Mathf.DegToRad(angle); var vise = c.Position + new Vector3(0, c.TopHeight * 0.45f, 0.08f * c.BodyLength);
                cam.Position = vise + new Vector3(Mathf.Sin(a), 0.14f, Mathf.Cos(a)) * d; cam.LookAt(vise);
                await Images(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{sortie}/{nom.Replace(':', '-')}_{suffixe}.png");
            }
            GD.Print($"{nom} : {Exemples.Decrit(c.Blueprint)} | {w.Bilan()} | haut {c.TopHeight:0.00} long {c.BodyLength:0.00} large {c.BodyWidth:0.00}");
            Passe(2.5f); await Prend("1arret", 50);
            Passe(2f, c.WalkSpeed); await Prend("2pas", 80);
            Passe(2.2f, c.RunSpeed); await Prend("3course", 80);
            Passe(1.8f); w.Strike(null); Passe(0.36f); await Prend("4attaque", 65);
            Passe(1.2f); Passe(2.2f, 0, () => w.Reach(w.GrazePoint(), MouthUse.Brouter)); await Prend("5repas", 65);
        }
        // Le raccord d'une pièce, et de quoi le juger de part et d'autre.
        async System.Threading.Tasks.Task Raccord(Creature c, string slot, string nom, float? voulu)
        {
            if (!c.Parts.TryGetValue(slot, out var piece)) { GD.Print($"[pres] {nom} : pas de {slot}"); return; }
            Aabb Boite(Node3D n) => SeamFuser.OwnMeshes(n).Select(m => PartValidator.RelativeTransform(m, c) * m.GetAabb()).Aggregate((x, y) => x.Merge(y));
            var at = PartValidator.RelativeTransform(piece, c).Origin; var b = Boite(piece); float corps = c.Parts.TryGetValue(Slots.Corps, out var tronc) ? Boite(tronc).Size.Length() : 1f;
            float vue = Mathf.Clamp(b.Size.Length() * 0.95f, 0.35f * corps, 1.3f * corps); var vise = at.Lerp(b.GetCenter(), 0.35f); if (slot is Slots.Avant or Slots.Arriere) vise.X = at.X;
            float a = Mathf.DegToRad(voulu ?? slot switch { Slots.Avant => 60, Slots.Arriere => 115, Slots.Queue => 125, _ => 65 }), haut = slot == Slots.Dos ? 0.45f : 0.2f;
            cam.Position = c.Position + vise + new Vector3(Mathf.Sin(a), haut, Mathf.Cos(a)).Normalized() * (0.5f * vue / Mathf.Tan(Mathf.DegToRad(15f)) + 0.3f * vue); cam.LookAt(c.Position + vise);
            await Images(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{sortie}/{nom.Replace(':', '-')}.png");
        }
        string pres = V("pres", null);
        foreach (var dit in V("liste", "cerf+tete:bison,dragon+tete:chimpanze").Split(','))
        {
            string nom = dit.Split('!')[0]; float? angle = dit.Contains('!') ? dit.Split('!')[1].ToFloat() : null;
            var c = CreatureAssembler.Build(Exemples.Get(nom)); c.Walker.GroundProbe = _ => 0f; AddChild(c);
            if (OS.GetCmdlineUserArgs().Contains("--gestes")) { await Gestes(c, nom); c.QueueFree(); await Images(1); continue; }
            RenderingServer.RenderLoopEnabled = false; await Images(12); RenderingServer.RenderLoopEnabled = true;
            if (pres != null) { await Raccord(c, pres, dit, angle); c.QueueFree(); await Images(1); continue; }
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
