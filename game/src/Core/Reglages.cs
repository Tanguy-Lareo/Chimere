using System;
using System.Linq;
using Godot;

namespace Chimere.Core;

public enum Qualite { Basse, Moyenne, Haute }

/// <summary>
/// Les réglages du joueur, gardés dans user://reglages.cfg (les volumes ont leur propre fichier, voir Son.Sons).
/// Tant que le joueur n'a pas choisi de qualité, elle suit la carte graphique. Un essai automatique ou une capture (options en
/// ligne de commande, pas d'affichage) ne lit ni n'écrit rien et tourne en qualité haute : son résultat ne dépend pas de la machine.
/// </summary>
public static class Reglages
{
    static string Fichier => Parcours ? "user://parcours-essai/reglages.cfg" : "user://reglages.cfg";
    /// <summary>L'essai du parcours joue comme un joueur : même chemin, mêmes attentes, mais ses propres fichiers (Dev.Parcours).</summary>
    public static readonly bool Parcours = Array.Exists(OS.GetCmdlineArgs(), a => a.EndsWith("/Parcours.tscn"));

    /// <summary>Un réglage graphique a changé : ce qui est déjà affiché se met à jour.</summary>
    public static event Action Change;

    public static Qualite Qualite { get; private set; } = Qualite.Haute;
    /// <summary>La qualité vient de la carte graphique, pas du joueur.</summary>
    public static bool Auto { get; private set; } = true;
    public static bool PleinEcran { get; private set; }
    /// <summary>1 : la vitesse d'origine de la caméra.</summary>
    public static float Sensibilite = 1f;
    public static bool InverseY;
    /// <summary>Rappel des touches au bas de l'écran.</summary>
    public static bool Rappel = true;
    public static bool Automate { get; private set; }

    // ---------- Ce que vaut une qualité ----------

    static T Selon<T>(T basse, T moyenne, T haute) => Qualite switch { Qualite.Basse => basse, Qualite.Moyenne => moyenne, _ => haute };

    /// <summary>Part de la définition de l'écran réellement calculée en 3D ; l'interface reste nette.</summary>
    public static float Rendu => Selon(0.62f, 0.85f, 1f);
    public static Viewport.Msaa Lissage => Selon(Viewport.Msaa.Disabled, Viewport.Msaa.Msaa2X, Viewport.Msaa.Msaa4X);
    /// <summary>Jusqu'où le soleil porte des ombres (m).</summary>
    public static float Ombres => Selon(42f, 70f, 100f);
    /// <summary>Portée du décor (arbres, roches) et de ses formes détaillées, par rapport à la qualité haute.</summary>
    public static float Decor => Selon(0.72f, 0.88f, 1f);
    public static float Detail => Selon(0.75f, 1f, 1f);
    /// <summary>Portée et densité de l'herbe.</summary>
    public static float Herbe => Selon(0.6f, 0.82f, 1f);
    public static float Densite => Selon(0.45f, 0.75f, 1f);
    public static bool Occlusion => Qualite != Qualite.Basse;

    // ---------- Vie des réglages ----------

    public static string Carte => RenderingServer.GetVideoAdapterName();

    /// <summary>Choix prudent : mieux vaut un premier contact fluide, quitte à monter ensuite.</summary>
    public static Qualite Conseillee()
    {
        string n = Carte.ToUpperInvariant();
        switch (RenderingServer.GetVideoAdapterType())
        {
            case RenderingDevice.DeviceType.DiscreteGpu:
                // Ces familles tiennent la qualité haute ; pour les cartes plus anciennes ou inconnues, on ne parie pas.
                return new[] { "RTX", "RX 5600", "RX 5700", "RX 6", "RX 7", "RX 90", "ARC" }.Any(n.Contains) ? Qualite.Haute : Qualite.Moyenne;
            case RenderingDevice.DeviceType.IntegratedGpu: return n.Contains("APPLE M") ? Qualite.Moyenne : Qualite.Basse;
            default: return Qualite.Basse;   // rendu logiciel, machine virtuelle, inconnue
        }
    }

    public static void Charge(SceneTree arbre)
    {
        _arbre = arbre; var args = OS.GetCmdlineUserArgs(); Automate = !Parcours && (args.Length > 0 || DisplayServer.GetName() == "headless");
        if (Automate)
        {
            // « --qualite=basse » : mesurer ou photographier une qualité.
            var q = args.FirstOrDefault(a => a.StartsWith("--qualite=")); if (q != null && Enum.TryParse<Qualite>(q[10..], true, out var v)) { Qualite = v; Auto = false; Applique(); }
            return;
        }
        var c = new ConfigFile(); c.Load(Fichier);
        Auto = (bool)c.GetValue("image", "auto", true); Qualite = Auto ? Conseillee() : (Qualite)Mathf.Clamp((int)c.GetValue("image", "qualite", 1), 0, 2);
        PleinEcran = (bool)c.GetValue("image", "plein_ecran", false);
        Sensibilite = Mathf.Clamp((float)c.GetValue("camera", "sensibilite", 1f), 0.2f, 3f); InverseY = (bool)c.GetValue("camera", "inverse_y", false); Rappel = (bool)c.GetValue("aide", "rappel", true);
        GD.Print($"[réglages] {Carte} : qualité {Qualite}{(Auto ? ", choisie d'après la carte" : "")}"); Applique();
        if (PleinEcran) Fenetre(); else Loge();
    }
    static SceneTree _arbre;

    public static void Garde()
    {
        if (Automate) return; var c = new ConfigFile();
        c.SetValue("image", "auto", Auto); c.SetValue("image", "qualite", (int)Qualite); c.SetValue("image", "plein_ecran", PleinEcran);
        c.SetValue("camera", "sensibilite", Sensibilite); c.SetValue("camera", "inverse_y", InverseY); c.SetValue("aide", "rappel", Rappel); c.Save(Fichier);
    }

    public static void Choisit(Qualite q) { Auto = false; Qualite = q; Applique(); Change?.Invoke(); Garde(); }
    public static void ChoisitAuto() { Auto = true; Qualite = Conseillee(); Applique(); Change?.Invoke(); Garde(); }
    public static void BasculePleinEcran() { PleinEcran = !PleinEcran; Fenetre(); Garde(); }

    static void Fenetre() => DisplayServer.WindowSetMode(PleinEcran ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);

    /// <summary>Sur un petit écran, la fenêtre d'origine déborderait : elle s'agrandit au plus juste.</summary>
    static void Loge()
    {
        var place = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()).Size; var f = DisplayServer.WindowGetSizeWithDecorations();
        if (place.X > 0 && (f.X > place.X || f.Y > place.Y)) DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
    }

    /// <summary>Ce qui vaut pour toutes les scènes. Le monde règle lui-même son soleil et son décor.</summary>
    static void Applique()
    {
        var r = _arbre.Root; r.Msaa3D = Lissage; r.ScreenSpaceAA = Selon(Viewport.ScreenSpaceAAEnum.Fxaa, Viewport.ScreenSpaceAAEnum.Disabled, Viewport.ScreenSpaceAAEnum.Disabled);
        r.Scaling3DMode = Selon(Viewport.Scaling3DModeEnum.Fsr, Viewport.Scaling3DModeEnum.Bilinear, Viewport.Scaling3DModeEnum.Bilinear); r.FsrSharpness = 0.9f; r.Scaling3DScale = Rendu;
        RenderingServer.DirectionalShadowAtlasSetSize(Selon(2048, 4096, 4096), true);
    }

    /// <summary>Règle un soleil : portée et nombre de tranches d'ombre, douceur des bords.</summary>
    public static void Regle(DirectionalLight3D soleil)
    {
        soleil.DirectionalShadowMode = Selon(DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalLight3D.ShadowMode.Parallel4Splits); soleil.DirectionalShadowMaxDistance = Ombres;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Selon(RenderingServer.ShadowQuality.SoftVeryLow, RenderingServer.ShadowQuality.SoftLow, RenderingServer.ShadowQuality.SoftMedium));
    }
}
