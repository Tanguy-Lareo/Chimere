using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Dev;

/// <summary>
/// Essai de bout en bout : builder → pose de pièces → Explorer → monde → retour au builder.
/// godot --path game res://scenes/E2E.tscn -- --out=/chemin
/// </summary>
public partial class DevE2E : Node
{
    public override void _Ready()
    {
        var runner = new Runner();
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--out=")) runner.Out = a[6..];
        GetTree().Root.CallDeferred(Node.MethodName.AddChild, runner);
    }

    partial class Runner : Node
    {
        public string Out = "user://e2e";
        int _fails;

        public override async void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            DirAccess.MakeDirRecursiveAbsolute(Out);
            GetTree().ChangeSceneToFile("res://scenes/Builder.tscn");
            await Frames(30);
            var builder = GetTree().CurrentScene as BuilderUi.Builder;
            Check("le builder est la scène courante", builder != null);
            if (builder == null) { Finish(); return; }
            builder.LoadPure("dromadaire");
            await Frames(3);
            builder.SelectSlot(Slots.Tete); builder.PlacePart("crocodile_tete");
            builder.SelectSlot(Slots.Bouche); builder.PlacePart("crocodile_bouche");
            builder.SelectSlot(Slots.Arriere); builder.PlacePart("poney_arriere");
            builder.SelectSlot(Slots.Queue); builder.PlacePart("crocodile_queue");
            await Frames(20);
            Shot("1-builder");
            string before = builder.Blueprint.ToJson();
            builder.Explore();
            await Frames(40);
            var monde = GetTree().CurrentScene;
            Check("le monde est la scène courante", monde is World.Monde);
            Check("la créature du monde est celle du builder", Session.Current != null && Session.Current.ToJson() == before);
            await Frames(60);
            Shot("2-monde");
            monde?.GetType().GetMethod("VersBuilder", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(monde, null);
            await Frames(30);
            builder = GetTree().CurrentScene as BuilderUi.Builder;
            Check("retour au builder", builder != null);
            Check("le builder a rechargé la créature", builder != null && builder.Blueprint.ToJson() == before);
            Shot("3-retour");
            PiecesSeparees();
            Finish();
        }

        /// <summary>Chaque pièce facultative se retire seule : elle disparaît, et rien d'autre que ce qu'elle portait.</summary>
        void PiecesSeparees()
        {
            foreach (var animal in PartRegistry.Animals)
            {
                var all = Presentes(CreatureBlueprint.Pure(animal));
                foreach (var slot in Slots.All)
                {
                    if (slot == Slots.Corps || !all.Contains(slot)) continue;
                    var bp = CreatureBlueprint.Pure(animal);
                    bp.Parts.Remove(slot);
                    var attendu = new HashSet<string>(all);
                    attendu.Remove(slot);
                    if (Slots.IsLeg(slot)) attendu.Remove(Slots.FootOf(slot));
                    // Sans tête, bouche et oreilles n'ont plus d'attache ; sans cou, la tête passe sur le corps.
                    var reste = Presentes(bp);
                    if (slot == Slots.Tete) { attendu.ExceptWith(new[] { Slots.Bouche, Slots.Yeux, Slots.Oreilles }); reste.ExceptWith(new[] { Slots.Bouche, Slots.Yeux, Slots.Oreilles }); }
                    Check($"{animal} : « {slot} » est une pièce à part", reste.SetEquals(attendu));
                }
            }
        }

        static HashSet<string> Presentes(CreatureBlueprint bp)
        {
            var c = Creatures.CreatureAssembler.Build(bp, animated: false, fuse: false);
            var set = new HashSet<string>(c.Parts.Where(p => p.Value != null && Creatures.SeamFuser.OwnMeshes(p.Value).Any()).Select(p => p.Key.TrimSuffix("_L").TrimSuffix("_R")));
            c.Free();
            return set;
        }

        async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        void Check(string what, bool ok) { GD.Print($"[e2e] {(ok ? "OK   " : "ÉCHEC")} {what}"); if (!ok) _fails++; }
        void Shot(string name) { if (DisplayServer.GetName() != "headless") GetViewport().GetTexture().GetImage().SavePng($"{Out}/{name}.png"); }
        void Finish() { GD.Print($"[e2e] terminé, {_fails} échec(s)"); GetTree().Quit(_fails == 0 ? 0 : 1); }
    }
}
