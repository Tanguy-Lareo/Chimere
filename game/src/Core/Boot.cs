using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Autoload : commandes en ligne (validateur) et chargement du registre.</summary>
public partial class Boot : Node
{
    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("--validate-parts"))
        {
            PartRegistry.Reload();
            GD.Print($"{PartRegistry.All.Count} pièces valides, {PartRegistry.Errors.Count} erreur(s)");
            foreach (var e in PartRegistry.Errors) GD.PrintErr("  " + e);
            GetTree().Quit(PartRegistry.Errors.Count == 0 ? 0 : 1);
            return;
        }
        if (Gels.Actif) AddChild(new Gels { Name = "Gels" });
        Reglages.Charge(GetTree()); ProcessMode = ProcessModeEnum.Always;
        // Le titre lit les pièces lui-même, après avoir montré une image ; les autres scènes les lisent à leur premier besoin.
        if (Reglages.Automate && !args.Contains("--depart")) PartRegistry.EnsureLoaded();
        if (!args.Contains("--sans-menage")) AddChild(new Menage { Name = "Menage" });
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } k && (k.Keycode == Key.F11 || k.Keycode == Key.Enter && k.AltPressed)) { Reglages.BasculePleinEcran(); GetViewport().SetInputAsHandled(); }
    }
}
