using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// Ce que coûte chaque qualité, au même endroit et sans recharger : « World.tscn -- --planete=7 --creature=cerf --qualites=/dossier ».
/// Le temps est celui du processus entier : sans carte graphique, le rendu logiciel y est compté, et la charge de la machine n'y change rien.
/// </summary>
public static class CoutQualites
{
    public static string Dossier => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--qualites="))?[11..];

    public static async Task Lance(Monde m)
    {
        DirAccess.MakeDirRecursiveAbsolute(Dossier); m.Hud.NoirImmediat(false); if (m.Sauvages != null) m.Sauvages.Actives = false; if (m.Survie != null) m.Survie.Insensible = true;
        async Task Images(int n) { for (int i = 0; i < n; i++) await m.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); }
        double Temps() => System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
        double haute = 0;
        // Haute deux fois, au début et à la fin : le second passage dit si le retour rend bien la même chose.
        foreach (var (q, nom) in new[] { (Qualite.Haute, "haute"), (Qualite.Moyenne, "moyenne"), (Qualite.Basse, "basse"), (Qualite.Haute, "haute-retour") })
        {
            Reglages.Choisit(q); m.Globe?.SuitFormes(true); for (int i = 0; i < 400 && (i < 12 || m.Globe?.EnAttente > 0 || m.Sauvages is { EnChantier: > 0 }); i++) await Images(1);
            double t = Temps(); await Images(12); t = (Temps() - t) / 12; if (haute == 0) haute = t;
            double L(RenderingServer.RenderingInfo i) => RenderingServer.GetRenderingInfo(i);
            GD.Print($"[qualité] {nom,-13} {t,6:0} ms de calcul par image ({100 * t / haute:0} %), {L(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000:0} milliers de triangles, {L(RenderingServer.RenderingInfo.TotalDrawCallsInFrame):0} appels");
            m.GetViewport().GetTexture().GetImage().SavePng($"{Dossier}/{nom}.png");
        }
        m.GetTree().Quit();
    }
}
