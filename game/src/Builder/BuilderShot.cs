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
    /// <summary>Essai des réglages à la souris (anneaux, vertèbres, yeux) au lieu du parcours complet.</summary>
    public bool Gestes;
    int _index, _echecs;

    public override void _Ready() => _ = Gestes ? RunGestes() : Run();

    void Verifie(string quoi, bool ok, string detail = "")
    {
        GD.Print($"[gestes] {(ok ? "OK   " : "ÉCHEC")} {quoi}{(detail != "" ? " : " + detail : "")}");
        if (!ok) _echecs++;
    }

    /// <summary>Glisser au bouton gauche, par vrais événements d'entrée. Capture facultative avant de relâcher.</summary>
    async Task Glisse(Vector2 a, Vector2 b, string shot = null)
    {
        var xf = GetViewport().GetFinalTransform();
        void Bouge(Vector2 p, Vector2 rel) => Input.ParseInputEvent(new InputEventMouseMotion
        { Position = xf * p, GlobalPosition = xf * p, Relative = rel, ButtonMask = MouseButtonMask.Left });
        Souris(a, MouseButton.Left, true);
        await Frames(2);
        for (int i = 1; i <= 8; i++) { Bouge(a.Lerp(b, i / 8f), (b - a) / 8f); await Frames(2); }
        if (shot != null) await Shot(shot, 0.2);
        Souris(b, MouseButton.Left, false);
        await Frames(3);
    }

    async Task RunGestes()
    {
        var b = Builder;
        DirAccess.MakeDirRecursiveAbsolute(OutDir);
        var overlay = b.GetNode<AnchorOverlay>("Interface/Racine/Pastilles");
        b.LoadPure("poney");
        b.Stage.SetView(100, 10);
        await Wait(0.5);

        // Anneaux : bouche inclinée vers le bas. On saisit l'anneau de tangage à son point le plus à gauche.
        b.SelectSlot(Slots.Bouche);
        await Frames(5);
        b.RingFrame(Slots.Bouche, out var f, out var r);
        var cam = b.Stage.Camera;
        Vector2 P(int axis, float a) => cam.UnprojectPosition(Builder.RingPoint(f, r, axis, a));
        float grab = Enumerable.Range(0, 72).Select(i => i * Mathf.Tau / 72f).Where(a => overlay.RingAt(P(0, a)).axis == 0 && overlay.Dots.All(d => d.Pos.DistanceTo(P(0, a)) > 16)).First();
        await Glisse(P(0, grab), P(0, grab + 0.7f), "anneau-bouche");
        var rot = b.Blueprint.Parts[Slots.Bouche].Rot;
        Verifie("anneau de tangage de la bouche", Mathf.Abs(rot.X - 40) <= 6 && Mathf.Abs(rot.Y) < 0.5f && Mathf.Abs(rot.Z) < 0.5f, $"{rot} attendu ≈ (40, 0, 0)");

        // Les trois axes, sur une pièce de paire vue des deux côtés.
        foreach (float yaw in new[] { 100f, -100f, 20f })
            for (int axis = 0; axis < 3; axis++)
            {
                b.Blueprint.Parts[Slots.Oreilles].Rot = Vector3.Zero;
                b.SetScale(1f); b.SelectSlot(Slots.Oreilles); b.Stage.SetView(yaw, 25);
                await Frames(4);
                b.RingFrame(Slots.Oreilles, out f, out r);
                int ax = axis;
                // Point franc : loin des deux autres anneaux, et là où l'anneau défile bien à l'écran.
                float Net(float a)
                {
                    float d = 14f;
                    for (int o = 0; o < 3; o++) for (int i = 0; o != ax && i < 72; i++) d = Mathf.Min(d, P(o, i * Mathf.Tau / 72f).DistanceTo(P(ax, a)));
                    return d + 0.3f * P(ax, a).DistanceTo(P(ax, a + 0.35f));
                }
                var libres = Enumerable.Range(0, 72).Select(i => i * Mathf.Tau / 72f)
                    .Where(a => (Builder.RingPoint(f, r, ax, a) - f.Origin).Dot(cam.GlobalPosition - f.Origin) > 0)   // moitié avant
                    .Where(a => overlay.RingAt(P(ax, a)).axis == ax && overlay.Dots.All(d => d.Pos.DistanceTo(P(ax, a)) > 9)).OrderByDescending(Net).ToList();
                if (libres.Count == 0) { Verifie($"anneau {axis} des oreilles, vue {yaw}°", false, "aucun point saisissable"); continue; }
                await Glisse(P(axis, libres[0]), P(axis, libres[0] + 0.35f));
                rot = b.Blueprint.Parts[Slots.Oreilles].Rot;
                Verifie($"anneau {axis} des oreilles, vue {yaw}°", Mathf.Abs(rot[axis] - 20) <= 6 && rot.Length() - Mathf.Abs(rot[axis]) < 1f, $"{rot}");
            }

        // Vertèbres : on tire la deuxième poignée vers le haut, de profil.
        b.LoadPure("crocodile"); b.SelectSlot(Slots.Corps); b.Stage.SetView(100, 8);
        await Wait(0.4);
        var h = overlay.SpineHandle(1).Value;
        await Glisse(h, h + new Vector2(0, -28), "vertebre");
        Verifie("vertèbre tirée vers le haut", b.Blueprint.Spine[1] > 5, $"{b.Blueprint.Spine[1]}°");
        b.StandUp();
        b.Stage.SetView(115, 6);
        await Shot("dresse", 0.8);
        Verifie("corps dressé jouable et bipède", b.Blueprint.IsPlayable && !b.Blueprint.IsGrounded(Slots.Avant));

        // Yeux : de la tête vers le corps, puis au milieu du front.
        b.LoadPure("dromadaire"); b.SelectSlot(Slots.Yeux); b.PlacePart("crocodile_yeux"); b.SetScale(2.2f);
        b.Stage.SetView(100, 8);
        await Wait(0.4);
        var oeil = overlay.Dots.First(d => d.Slot == Slots.Yeux).Pos;
        var flanc = b.PartScreenRects(Slots.Corps)[0].GetCenter();
        await Glisse(oeil, flanc, "oeil-glisse");
        Verifie("œil glissé sur le corps", b.Blueprint.EyeHost() == Slots.Corps, b.Blueprint.Parts[Slots.Yeux].Host + " " + b.Blueprint.Parts[Slots.Yeux].Pos);
        var pose = new[] { Slots.Yeux, Slots.Yeux + "_R" }.Min(k => cam.UnprojectPosition(b.Creature.Parts[k].GlobalPosition).DistanceTo(flanc));
        Verifie("l'œil est sous la souris", pose < 14, $"{pose:0.0} px");
        b.RemovePart(Slots.Tete);
        Verifie("yeux gardés sans tête", b.Creature.Parts.ContainsKey(Slots.Yeux));
        b.LoadPure("dromadaire"); b.RemovePart(Slots.Yeux); b.SelectSlot(null);
        Verifie("bouche sans yeux", b.Creature.Parts.ContainsKey(Slots.Bouche) && !b.Creature.Parts.ContainsKey(Slots.Yeux) && b.Blueprint.IsPlayable);

        // Sauvegarde : tout doit revenir à l'identique.
        foreach (var nom in Exemples.Noms)
        {
            var bp = Exemples.Get(nom);
            string json = bp.ToJson();
            string retour = CreatureBlueprint.FromJson(json).ToJson();
            if (retour != json) Verifie($"aller-retour JSON de {nom}", false, string.Join(" | ", json.Split('\n').Zip(retour.Split('\n')).Where(p => p.First != p.Second).Take(3)));
        }
        GD.Print("[gestes] aller-retour JSON fait");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 10; i++) Creatures.CreatureAssembler.Build(Exemples.Get("poney_dresse"), true, false).Free();
        float rapide = sw.ElapsedMilliseconds / 10f; sw.Restart();
        for (int i = 0; i < 10; i++) Creatures.CreatureAssembler.Build(Exemples.Get("poney_dresse")).Free();
        GD.Print($"[gestes] reconstruction : {rapide:0} ms pendant un geste, {sw.ElapsedMilliseconds / 10f:0} ms au relâchement");
        GD.Print($"[gestes] terminé, {_echecs} échec(s)");
        GetTree().Quit(_echecs == 0 ? 0 : 1);
    }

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
