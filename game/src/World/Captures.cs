using System;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Captures automatiques (« --shot=dossier ») : un point de vue par zone, vue d'ensemble, marche, nage.</summary>
public class Captures
{
    readonly Monde _m;
    readonly string _dossier;
    readonly string _seul;
    readonly int _images = 30;

    public Captures(Monde m, string dossier)
    {
        _m = m; _dossier = dossier;
        foreach (var a in OS.GetCmdlineUserArgs()) { if (a.StartsWith("--images=")) _images = int.Parse(a[9..]); if (a.StartsWith("--seul=")) _seul = a[7..]; }
    }

    /// <summary>Laisse vivre la scène n images ; seules les trois dernières sont dessinées (demande --fixed-fps).</summary>
    async Task Images(int n)
    {
        for (int i = 0; i < n; i++)
        {
            RenderingServer.RenderLoopEnabled = i >= n - 4;
            await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    void Enregistre(string nom)
    {
        _m.GetViewport().GetTexture().GetImage().SavePng($"{_dossier}/{nom}.png");
        GD.Print($"[capture] {nom} joueur={_m.Joueur.GlobalPosition} nage={_m.Joueur.Nage} vitesse={_m.Joueur.VitesseSol:0.0} ips={Engine.GetFramesPerSecond()} prim={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} dessins={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
    }

    bool Voulue(string nom) => _seul == null || Array.IndexOf(_seul.Split(','), nom) >= 0;

    /// <summary>Joueur immobile, caméra de jeu.</summary>
    async Task Pose(string nom, float x, float z, float cap, float lacet, float tangage, float dist = 0)
    {
        if (!Voulue(nom)) return;
        _m.Joueur.Voulu = Vector3.Zero;
        _m.Joueur.Place(new Vector3(x, 0, z), cap);
        _m.Cam.Cadre(_m.Joueur, _m.Ile);
        _m.Cam.Suit = true; _m.Cam.Lacet = lacet; _m.Cam.Tangage = tangage;
        if (dist > 0) _m.Cam.Distance = dist;
        _m.Ambiance.Suit(_m.Ile, _m.Joueur.GlobalPosition, 0, true);
        await Images(_images);
        Enregistre(nom);
    }

    async Task Marche(string nom, float x, float z, Vector3 dir, bool sprint, float lacet, float tangage, int images)
    {
        if (!Voulue(nom)) return;
        _m.Joueur.Place(new Vector3(x, 0, z), Mathf.Atan2(dir.X, dir.Z));
        _m.Cam.Cadre(_m.Joueur, _m.Ile);
        _m.Cam.Suit = true; _m.Cam.Lacet = lacet; _m.Cam.Tangage = tangage;
        _m.Joueur.Sprint = sprint; _m.Joueur.Voulu = dir.Normalized();
        _m.Ambiance.Suit(_m.Ile, _m.Joueur.GlobalPosition, 0, true);
        await Images(images);
        Enregistre(nom);
        _m.Joueur.Voulu = Vector3.Zero;
    }

    async Task Libre(string nom, Vector3 pos, Vector3 cible, float fov = 58)
    {
        if (!Voulue(nom)) return;
        _m.Cam.Suit = false; _m.Cam.Fov = fov;
        _m.Cam.LookAtFromPosition(pos, cible, Vector3.Up);
        await Images(6);
        Enregistre(nom);
    }

    public async Task Lance()
    {
        DirAccess.MakeDirRecursiveAbsolute(_dossier);
        _m.Hud.NoirImmediat(false);
        await Images(4);
        var i = _m.Ile;
        await Pose("depart", 4, 12, 2.4f, 0.1f, 0.10f);
        await Marche("marche", 0, 30, new Vector3(0.6f, 0, -1), true, -0.9f, 0.10f, 60);
        await Pose("marais", -44, -10, -1.9f, 0.9f, 0.10f);
        await Marche("nage", -80, 8, new Vector3(-1, 0, -0.1f), false, 0.9f, 0.20f, 110);
        await Pose("desert", 74, 26, 1.9f, -0.9f, 0.12f);
        await Pose("bosquet", 2, -66, 2.8f, 0.2f, 0.06f);
        await Pose("jungle", -128, 104, 2.3f, -0.9f, 0.05f, 7f);
        await Pose("savane", 128, 108, 0.8f, -2.4f + Mathf.Pi, 0.06f, 7f);
        await Pose("neige", 108, -126, 2.3f, -0.75f, 0.08f, 7f);
        await Pose("lagon", 14, 196, 0.2f, 2.9f, 0.14f, 7f);
        await Pose("spores", -122, -112, -2.4f, 0.8f, 0.05f, 7f);
        await Pose("portrait", -2, 16, 2.0f, 0.25f, 0.02f, 4.6f);
        await Pose("cote", -20, -20, 2.8f, 0.45f, 0.05f, 9f);
        if (Voulue("pause")) { _m.Hud.MontrePause(true); await Images(3); Enregistre("pause"); _m.Hud.MontrePause(false); }
        if (Voulue("mort")) { _m.Hud.MontreMort("Noyée, à bout de forces."); await Images(3); Enregistre("mort"); _m.Hud.CacheMort(); }
        _m.Hud.Visible = Voulue("hud");
        // Vues aériennes : brume allégée, sinon on ne voit rien (jamais le cas en jeu).
        _m.Ambiance.Suit(_m.Ile, new Vector3(Ile.Depart.X, 0, Ile.Depart.Y), 0, true); _m.Ambiance.BrumeLibre = true; _m.Ambiance.Env.FogDensity = 0.0005f;
        await Libre("ensemble", new Vector3(60, 190, 430), new Vector3(0, 0, 20), 60);
        await Libre("dessus", new Vector3(0, 640, 40), new Vector3(0, 0, 0), 60);
        _m.GetTree().Quit();
    }
}
