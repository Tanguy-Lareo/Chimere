using System.Collections.Generic;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// L'entrée dans un monde se construit d'un trait, sous l'écran noir : dix à trente secondes la première fois. Sans rien faire, la fenêtre ne répond plus au
/// système, qui propose de fermer le jeu. De temps à autre, entre deux étapes, celle-ci répond donc, et un trait avance sous le nom du monde.
/// Le trait se dessine directement auprès du moteur de rendu : aucune image de jeu ne passe pendant la construction. Rien de tout cela pour un essai ou une capture.
/// </summary>
public static class Patience
{
    /// <summary>Délai entre deux signes de vie (ms).</summary>
    const ulong Pas = 250;
    /// <summary>Où en est l'entrée quand cette étape s'achève, d'après une première visite mesurée.</summary>
    static readonly Dictionary<string, float> _etapes = new()
    {
        ["planète : calcul"] = 0.03f, ["globe : catalogue et modèles"] = 0.08f, ["globe : parcelles, calcul"] = 0.22f, ["globe : parcelles, pose"] = 0.26f, ["globe : lieux"] = 0.33f, ["bête du joueur"] = 0.38f,
        ["peaux : pièces"] = 0.72f, ["seigneur : jugement"] = 0.86f, ["peaux : unions"] = 0.89f, ["peaux : les six voisines"] = 0.96f, ["ramasse-miettes"] = 1f,
    };

    static Control _sous; static Rid _trait; static ulong _dernier, _muet; static string _etape = "", _coupable = ""; static float _part, _but; static bool _sans3D; static SubViewport _lucarne;

    /// <summary>Début d'une construction. « sous » : ce qui couvre l'écran ; le trait se pose dessus, au milieu.</summary>
    public static void Ouvre(Control sous)
    {
        if (Reglages.Automate || sous == null) return;
        Ferme(); Eteint(); _sous = sous; sous.GetTree().Root.GuiDisableInput = true;   // le système livre les touches à chaque signe de vie : rien ne doit réagir dans un monde à moitié bâti
        _trait = RenderingServer.CanvasItemCreate(); RenderingServer.CanvasItemSetParent(_trait, sous.GetCanvasItem()); RenderingServer.CanvasItemSetDrawIndex(_trait, 100); (_part, _but, _dernier) = (0, 0.05f, 0); _muet = 0;
        // Le monde à moitié bâti ne se dessine pas : seul l'écran noir.
        var v = sous.GetViewport(); _sans3D = v.Disable3D; v.Disable3D = true;
        // Une vue minuscule sur un monde vide : dès qu'une vue se dessine, où que ce soit, le moteur envoie les matières nouvelles se préparer sur d'autres fils.
        // Elles le font donc pendant que la construction continue, au lieu d'attendre toutes la première image.
        _lucarne = new SubViewport { OwnWorld3D = true, Size = new Vector2I(8, 8), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Reglages.Lissage }; var c = new Camera3D { Near = 0.05f, Far = 0.06f }; _lucarne.AddChild(c); sous.AddChild(_lucarne); c.MakeCurrent(); Souffle();
    }

    /// <summary>L'écran noir se lève, ou s'en va avec sa scène.</summary>
    public static void Eteint() { if (Engine.GetMainLoop() is SceneTree a && !Traversee.Ouvert) a.Root.GuiDisableInput = false; if (_trait.IsValid) RenderingServer.FreeRid(_trait); _trait = default; }

    /// <summary>La construction est finie. Le trait reste : les premières images, encore longues, passent sous le noir.</summary>
    public static void Ferme()
    {
        if (_sous == null) return; Gels.Marque($"monde construit ; plus long silence {_muet} ms, après « {_coupable} »"); if (GodotObject.IsInstanceValid(_sous) && _sous.IsInsideTree()) _sous.GetViewport().Disable3D = _sans3D; _sous = null; if (GodotObject.IsInstanceValid(_lucarne)) _lucarne.QueueFree(); _lucarne = null;
    }

    /// <summary>
    /// Certains programmes ne se préparent qu'au moment de dessiner, et l'image les attend : la vue s'ouvre donc par paliers, sous le noir, une petite attente à la fois.
    /// </summary>
    public static async System.Threading.Tasks.Task Devoile(Camera3D cam)
    {
        if (Reglages.Automate) return; var arbre = cam.GetTree(); float loin = cam.Far;
        try
        {
            foreach (float f in _paliers) { if (f >= loin) break; Pannes.Passe("monde-devoile"); cam.Far = f; await arbre.ToSignal(arbre, SceneTree.SignalName.ProcessFrame); if (!GodotObject.IsInstanceValid(cam) || !cam.IsInsideTree()) return; }
        }
        catch (System.Exception x) { GD.PushError($"dévoilement du monde interrompu : {x}"); }   // le monde est là : il s'ouvre quand même
        finally { if (GodotObject.IsInstanceValid(cam)) cam.Far = loin; }
    }
    static readonly float[] _paliers = { 0.5f, 2f, 5f, 12f, 30f, 80f, 250f, 700f };

    /// <summary>Une étape s'achève.</summary>
    public static void Etape(string nom) { if (_sous == null) return; if (_etapes.TryGetValue(nom, out float p) && p > _part) (_part, _but) = (p, Mathf.Min(1f, p + 0.16f)); _etape = nom; Souffle(); }

    /// <summary>Essai du parcours : joue des touches au moment où le système en livrerait.</summary>
    public static System.Action PendantLeNoir;

    /// <summary>À appeler depuis les longues attentes, sur le fil du jeu, autant qu'on veut.</summary>
    public static void Souffle()
    {
        if (_sous == null || OS.GetThreadCallerId() != OS.GetMainThreadId()) return; ulong t = Time.GetTicksMsec(); if (t - _dernier < Pas) return;
        ulong attendu = _dernier == 0 ? 0 : t - _dernier; _part += (_but - _part) * Mathf.Min(0.5f, attendu * 0.00012f);   // entre deux étapes, il avance encore un peu
        var place = _sous.GetGlobalRect().Size; const float l = 150; var p = new Vector2(Mathf.Round((place.X - l) * 0.5f), Mathf.Round(place.Y * 0.5f + 34));
        RenderingServer.CanvasItemClear(_trait); RenderingServer.CanvasItemAddRect(_trait, new Rect2(p, new Vector2(l * _part, 1)), new Color(0.70f, 0.70f, 0.66f, 0.55f));
        PendantLeNoir?.Invoke(); DisplayServer.ProcessEvents(); RenderingServer.ForceDraw(); ulong fin = Time.GetTicksMsec(); if (_dernier > 0 && fin - _dernier > _muet) (_muet, _coupable) = (fin - _dernier, _etape); _dernier = fin;
    }
}
