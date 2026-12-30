using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>Scène qui se prépare elle-même sous le noir. « Entree » se termine quand elle est prête, ou porte l'erreur qui l'en a empêchée ; nulle si rien n'a commencé.</summary>
public interface ISeDevoile { Task Entree { get; } }
/// <summary>Scène montée d'un trait dans son _Ready : faux si une erreur l'a coupé avant la fin.</summary>
public interface ISeMonte { bool Montee { get; } }

/// <summary>
/// D'une scène à l'autre, sous un noir qui parle : un mot, un trait qui avance. Le noir se montre avant que rien de long ne commence, puis les objets de la
/// nouvelle scène entrent matière par matière : la carte graphique prépare un programme pour chacune, et l'image attend. Plusieurs petites attentes, et non une longue.
/// Une erreur en route ne laisse jamais le noir en place : la scène s'ouvre quand même si seul le dévoilement a échoué, sinon le joueur retrouve l'écran titre.
/// Essais et captures changent de scène sans détour, sauf l'essai du parcours (Dev.Parcours).
/// </summary>
public partial class Traversee : CanvasLayer
{
    static readonly Color Nuit = new(0.010f, 0.016f, 0.018f), Pale = new(0.78f, 0.77f, 0.71f); const float Longueur = 150;
    static Traversee _moi; ColorRect _noir, _trait; bool _leve; float _voile = 1;
    /// <summary>Un passage est ouvert, et la scène qui arrive peut prendre son temps.</summary>
    public static bool Ouvert => _moi is { _leve: false };

    static string Mot(string scene) => scene switch { "Cellule" => "L’eau se trouble…", "Generateur" => "Un monde se devine…", _ => "Un corps se cherche…" };

    public static void Va(SceneTree arbre, string scene)
    {
        string chemin = $"res://scenes/{scene}.tscn"; if (Reglages.Automate) { arbre.ChangeSceneToFile(chemin); return; }
        if (Ouvert) return; _moi?.QueueFree(); _moi = new Traversee { Layer = 90, ProcessMode = ProcessModeEnum.Always }; arbre.Root.AddChild(_moi); _moi.Prepare(Mot(scene)); arbre.Root.GuiDisableInput = true;   // rien ne se joue derrière le noir
        arbre.Root.Disable3D = true;   // la scène quittée ne se dessine plus derrière le noir
        if (arbre.CurrentScene is { } s) foreach (var v in s.FindChildren("*", "SubViewport", true, false).Cast<SubViewport>()) v.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        _ = _moi.Mene(arbre, chemin);
    }

    void Prepare(string mot)
    {
        _noir = new ColorRect { Color = Nuit, MouseFilter = Control.MouseFilterEnum.Stop }; _noir.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(_noir);
        var l = Hud.Texte(22, 2, Pale); l.Text = mot; l.HorizontalAlignment = HorizontalAlignment.Center; l.SetAnchorsPreset(Control.LayoutPreset.HcenterWide); l.OffsetTop = -14; l.OffsetBottom = 18; _noir.AddChild(l);
        _trait = new ColorRect { Color = Pale with { A = 0.55f }, AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f, OffsetLeft = -Longueur / 2, OffsetRight = -Longueur / 2, OffsetTop = 34, OffsetBottom = 35, MouseFilter = Control.MouseFilterEnum.Ignore }; _noir.AddChild(_trait);
    }

    async Task Mene(SceneTree arbre, string chemin)
    {
        bool debout = false;
        try
        {
            await Images(2); Pannes.Passe("traversee"); var e = arbre.ChangeSceneToFile(chemin); if (e != Error.Ok) throw new InvalidOperationException($"{chemin} : {e}");
            arbre.Root.Disable3D = true; await Images(1); var s = arbre.CurrentScene ?? throw new InvalidOperationException($"{chemin} : scène absente");
            if (s is ISeDevoile d) await (d.Entree ?? throw new InvalidOperationException($"{chemin} : l'entrée n'a pas commencé"));
            else { if (s is ISeMonte { Montee: false }) throw new InvalidOperationException($"{chemin} : scène à moitié montée"); debout = true; Avance(0.3f); await Devoile(s); }
        }
        catch (Exception x) { GD.PushError($"passage vers {chemin} interrompu : {x}"); if (!debout) Secours(arbre); }
        finally { arbre.Root.Disable3D = false; Leve(); }
    }

    /// <summary>Une scène n'a pas pu se préparer : retour à l'écran titre, avec un mot au bas de l'écran.</summary>
    public static void Secours(SceneTree arbre)
    {
        arbre.Paused = false; Input.MouseMode = Input.MouseModeEnum.Visible; arbre.Root.Disable3D = false; arbre.Root.GuiDisableInput = false; arbre.ChangeSceneToFile("res://scenes/Titre.tscn");
        _prevenir = true;
    }
    static bool _prevenir;
    /// <summary>L'écran titre dit au joueur qu'un passage a échoué, au bas de l'écran, quelques secondes. Le mot s'en va avec lui.</summary>
    public static void Previens(Control ui)
    {
        if (!_prevenir) return; _prevenir = false; var l = Hud.Texte(18, 1, Pale); l.Text = "Le passage s’est refermé. Tu peux réessayer."; l.HorizontalAlignment = HorizontalAlignment.Center;
        l.SetAnchorsPreset(Control.LayoutPreset.BottomWide); l.OffsetTop = -74; l.OffsetBottom = -44; ui.AddChild(l); var t = l.CreateTween(); t.TweenInterval(6); t.TweenProperty(l, "modulate:a", 0f, 1.5f); t.TweenCallback(Callable.From(l.QueueFree));
    }

    static async Task Images(int n) { for (int i = 0; i < n; i++) { var a = (SceneTree)Engine.GetMainLoop(); await a.ToSignal(a, SceneTree.SignalName.ProcessFrame); } }

    /// <summary>Où en est l'attente, de 0 à 1. Le trait ne recule jamais.</summary>
    public static void Avance(float part) { if (Ouvert) _moi._trait.OffsetRight = Mathf.Max(_moi._trait.OffsetRight, Longueur * (Mathf.Clamp(part, 0, 1) - 0.5f)); }

    /// <summary>
    /// Fait entrer les objets de la scène, une matière par image. La visibilité des nœuds ne change pas, seulement celle des objets dessinés : la scène peut
    /// cacher ou montrer les siens pendant ce temps. Faux si la scène a été quittée entre-temps.
    /// </summary>
    public static async Task<bool> Devoile(Node scene, float de = 0.35f)
    {
        var vue = scene.GetViewport(); var objets = new List<GeometryInstance3D>();
        void Cherche(Node n) { foreach (var c in n.GetChildren()) { if (c is Viewport) continue; if (c is GeometryInstance3D g && g.IsVisibleInTree()) objets.Add(g); Cherche(c); } }
        Cherche(scene); foreach (var g in objets) RenderingServer.InstanceSetVisible(g.GetInstance(), false); Caches = objets.Count; vue.Disable3D = false;
        var lots = objets.GroupBy(Matiere).Select(l => l.ToList()).ToList(); int fait = 0;
        try
        {
            await Images(1);
            foreach (var lot in lots) await Entre(lot);
        }
        finally
        {
            // Quoi qu'il arrive, plus rien ne reste caché.
            foreach (var g in objets) if (GodotObject.IsInstanceValid(g) && g.IsInsideTree()) { RenderingServer.InstanceSetVisible(g.GetInstance(), g.IsVisibleInTree()); Ombre(g, true); }
            Caches = 0;
        }
        return GodotObject.IsInstanceValid(scene) && scene.IsInsideTree();

        async Task Entre(List<GeometryInstance3D> lot)
        {
            foreach (var g in lot) if (GodotObject.IsInstanceValid(g) && g.IsInsideTree()) RenderingServer.InstanceSetVisible(g.GetInstance(), g.IsVisibleInTree()); Caches -= lot.Count;
            // Une peau, de loin la plus longue à préparer, entre en deux fois : sans son ombre, puis avec.
            var peaux = lot.Where(g => g is MeshInstance3D { Skin: not null } && g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off).ToList();
            if (peaux.Count > 0) { foreach (var g in peaux) Ombre(g, false); await Images(1); foreach (var g in peaux) if (GodotObject.IsInstanceValid(g)) Ombre(g, true); }
            Avance(de + (1 - de) * ++fait / lots.Count); if (Gels.Actif) Gels.Marque($"dévoile {lot.Count} × {lot[0].GetType().Name} {lot[0].Name}{(peaux.Count > 0 ? ", peau" : "")}"); Pannes.Passe("devoile"); await Images(1);
        }
    }
    /// <summary>Objets encore cachés par un dévoilement en cours (essais).</summary>
    public static int Caches { get; private set; }

    static void Ombre(GeometryInstance3D g, bool oui) => RenderingServer.InstanceGeometrySetCastShadowsSetting(g.GetInstance(), oui ? (RenderingServer.ShadowCastingSetting)(int)g.CastShadow : RenderingServer.ShadowCastingSetting.Off);

    /// <summary>Ce qui distingue un programme d'un autre, à peu près : le programme de la matière, ou ses réglages, et la peau.</summary>
    static (ulong, bool) Matiere(GeometryInstance3D g)
    {
        var m = g.MaterialOverride ?? (g switch { MeshInstance3D n when n.Mesh != null && n.Mesh.GetSurfaceCount() > 0 => n.GetActiveMaterial(0), MultiMeshInstance3D { Multimesh.Mesh: { } n } when n.GetSurfaceCount() > 0 => n.SurfaceGetMaterial(0), _ => null });
        return (m is ShaderMaterial { Shader: { } s } ? s.GetInstanceId() : m?.GetInstanceId() ?? 0, g is MeshInstance3D { Skin: not null });
    }

    /// <summary>La scène est prête : le noir s'efface et rend la main.</summary>
    public static void Leve() { if (!Ouvert) return; Avance(1); _moi._leve = true; _moi.GetTree().Root.GuiDisableInput = false; _moi._noir.MouseFilter = Control.MouseFilterEnum.Ignore; foreach (var c in _moi._noir.GetChildren().OfType<Control>()) c.Visible = false; }

    public override void _Process(double delta)
    {
        if (!_leve) return; _voile -= Mathf.Min((float)delta, 0.05f) * 2.5f; _noir.Modulate = new Color(1, 1, 1, Mathf.Max(0, _voile)); if (_voile <= 0) QueueFree();
    }

    public override void _ExitTree() { if (_moi == this) _moi = null; }
}
