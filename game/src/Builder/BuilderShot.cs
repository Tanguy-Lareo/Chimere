using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.BuilderUi;

/// <summary>
/// Scénario de capture automatique : godot ... res://scenes/Builder.tscn -- --shot=/dossier/absolu
/// Pilote le builder par ses méthodes publiques, enregistre un PNG par étape, vérifie
/// l'aller-retour sauvegarde → chargement, puis quitte.
/// </summary>
public partial class BuilderShot : Node
{
    public Builder Builder;
    public string OutDir = "user://shots";
    int _index;

    public override void _Ready() => _ = Run();

    async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    async Task Wait(double seconds)
    {
        ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        int frames = 0;
        while (Time.GetTicksMsec() < end || frames < 4) { await Frames(1); frames++; }
    }

    async Task Shot(string name, double settle = 1.2)
    {
        await Wait(settle);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string path = $"{OutDir}/{++_index:00}-{name}.png";
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print("capture ", path);
    }

    static string First(string animal, string type) =>
        PartRegistry.Get($"{animal}_{type}")?.Id ?? PartRegistry.All.FirstOrDefault(d => Slots.Natural(d.Type) == type)?.Id;

    void Souris(Vector2 pos, MouseButton button, bool pressed)
    {
        var xf = GetViewport().GetFinalTransform();
        Input.ParseInputEvent(new InputEventMouseButton { Position = xf * pos, GlobalPosition = xf * pos, ButtonIndex = button, Pressed = pressed });
    }

    /// <summary>Vérifie le chemin d'entrée réel : clic sur une pastille, molette sur la pièce, molette ailleurs, glisser droit.</summary>
    async Task TestSouris()
    {
        var b = Builder;
        var overlay = b.GetNode<AnchorOverlay>("Interface/Racine/Pastilles");
        await Frames(3);
        var dot = overlay.Dots.FirstOrDefault(d => d.Slot == Slots.Queue);
        if (dot.Slot == null) dot = overlay.Dots.First();
        Souris(dot.Pos, MouseButton.Left, true); Souris(dot.Pos, MouseButton.Left, false);
        await Frames(3);
        GD.Print($"souris : clic pastille « {dot.Slot} » → sélection = {b.Selected}");
        var rects = b.PartScreenRects(b.Selected);
        if (rects.Count > 0)
        {
            float before = b.Blueprint.ScaleOf(b.Selected);
            Souris(rects[0].GetCenter(), MouseButton.WheelUp, true);
            await Frames(3);
            GD.Print($"souris : molette sur la pièce → échelle {before:0.00} → {b.Blueprint.ScaleOf(b.Selected):0.00}");
            b.SetScale(before);
        }
        float scale0 = b.Blueprint.ScaleOf(b.Selected);
        var camBefore = b.Stage.Camera.Position;
        var vide = new Vector2(b.Stage.FreeArea.Position.X + 30, 60);
        Souris(vide, MouseButton.WheelUp, true);
        await Frames(8);
        GD.Print($"souris : molette dans le vide → échelle inchangée = {Mathf.IsEqualApprox(scale0, b.Blueprint.ScaleOf(b.Selected))}, caméra rapprochée = {b.Stage.Camera.Position.Length() < camBefore.Length() - 0.01f}");
        Souris(vide, MouseButton.WheelDown, true);
        camBefore = b.Stage.Camera.Position;
        Souris(vide, MouseButton.Right, true);
        await Frames(2);
        var xf = GetViewport().GetFinalTransform();
        Input.ParseInputEvent(new InputEventMouseMotion { Position = xf * (vide + new Vector2(80, 0)), Relative = new Vector2(80, 0), ButtonMask = MouseButtonMask.Right });
        await Frames(8);
        Souris(vide + new Vector2(80, 0), MouseButton.Right, false);
        GD.Print($"souris : glisser droit → caméra tournée = {b.Stage.Camera.Position.DistanceTo(camBefore) > 0.05f}");
        b.Stage.SetView(142, 13);
        Souris(vide, MouseButton.Left, true); Souris(vide, MouseButton.Left, false);
        await Frames(3);
        GD.Print($"souris : clic dans le vide → sélection = {b.Selected ?? "aucune"}");
    }

    async Task Run()
    {
        var b = Builder;
        DirAccess.MakeDirRecursiveAbsolute(OutDir);
        var thumbs = b.GetNode<PartThumbnailer>("Vignettes");

        // 1. État initial : animal pur, rien de sélectionné.
        await Shot("depart", 1.5);

        if (PartRegistry.All.Count == 0)
        {
            GD.Print("registre vide : scénario écourté");
            GetTree().Quit();
            return;
        }

        await TestSouris();

        // 2. Sélection de la tête, pose d'une tête de crocodile.
        b.SelectSlot(Slots.Tete);
        await Wait(0.3);
        while (thumbs.Busy) await Frames(1);
        await Shot("selection-tete");
        b.PlacePart(First("crocodile", "tete"));
        b.SelectSlot(Slots.Bouche);
        b.PlacePart(First("crocodile", "bouche"));
        b.SelectSlot(Slots.Tete);
        b.SetScale(1.2f);
        while (thumbs.Busy) await Frames(1);
        await Shot("tete-crocodile");

        // 3. Membres : une patte arrière posée à l'avant, à 130 %.
        b.SelectSlot(Slots.Avant);
        b.PlacePart(First("chimpanze", "arriere"));
        b.NudgeScale(3); b.NudgeScale(3);
        b.Stage.SetView(215, 14);
        while (thumbs.Busy) await Frames(1);
        await Shot("membres-avant");

        // 4. Surcharge : gros corps, petites pattes.
        b.Stage.SetView(142, 13);
        b.LoadPure("dromadaire");
        b.SelectSlot(Slots.Arriere);
        b.PlacePart(First("chimpanze", "arriere"));
        b.SetScale(0.7f);
        b.SelectSlot(Slots.Avant);
        b.PlacePart(First("chimpanze", "avant"));
        b.SetScale(0.7f);
        b.SelectSlot(Slots.Corps);
        b.SetScale(1.4f);
        b.SetTint(4);
        while (thumbs.Busy) await Frames(1);
        await Shot("surcharge");
        GD.Print($"surcharge={b.Creature.Stats.Overloaded} facteur={b.Creature.Stats.LoadFactor:0.00}");

        // 5. Chimères au hasard, peaux et teintes.
        b.SelectSlot(null);
        b.RandomChimera(11);
        b.SetSkin("ecailles"); b.SetTint(2);
        await Shot("hasard-1");
        b.RandomChimera(29);
        b.SetSkin("taches"); b.SetTint(5);
        b.Stage.SetView(40, 18);
        await Shot("hasard-2");

        // 6. Aller-retour sauvegarde → chargement.
        b.Rename("Essai capture");
        string before = b.Blueprint.ToJson();
        bool saved = b.SaveCurrent();
        b.LoadPure("crocodile");
        bool loaded = b.LoadFrom(CreatureBlueprint.PathFor("Essai capture"));
        string after = b.Blueprint.ToJson();
        GD.Print($"aller-retour sauvegarde : sauvé={saved} chargé={loaded} identique={before == after}");
        if (before != after) GD.PrintErr("ALLER-RETOUR DIFFÉRENT\n" + before + "\n---\n" + after);
        b.Stage.SetView(142, 13);
        b.OpenLoadMenu();
        await Shot("charger", 0.8);
        b.CloseLoadMenu();

        // 7. Créatures incomplètes : sans tête, puis sans pattes, puis corps seul.
        b.LoadPure("poney");
        b.RemovePart(Slots.Tete);
        b.SelectSlot(Slots.Tete);
        await Shot("sans-tete");
        b.PlacePart(First("chimpanze", "tete"));
        b.RemovePart(Slots.Cou);       // tête posée directement sur l'ancre du cou
        b.RemovePart(Slots.Avant);
        b.RemovePart(Slots.Arriere);
        b.SelectSlot(Slots.Arriere);
        await Shot("sans-pattes");
        foreach (var s in Slots.All) b.RemovePart(s);
        b.SelectSlot(Slots.Corps);
        // Changer de corps conserve les autres pièces.
        b.LoadPure("crocodile");
        b.SelectSlot(Slots.Corps);
        b.PlacePart(First("dromadaire", "corps"));
        GD.Print("pièces après changement de corps : " + string.Join(", ", b.Blueprint.Parts.Select(kv => kv.Value.Id)));
        await Shot("changement-corps");

        GetTree().Quit();
    }
}
