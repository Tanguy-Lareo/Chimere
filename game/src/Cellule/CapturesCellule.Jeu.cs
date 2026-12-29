using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Cellule;

public partial class CapturesCellule
{
    /// <summary>Laisse le pilote jouer « s » secondes sans dessiner, puis rend l'image.</summary>
    async Task Joue(string nom, Regime r, int palier, float s, Action avant = null, bool hud = true)
    {
        if (!Voulue(nom)) return;
        _m.Fige = true; _m.Lance(r, palier); if (palier > 0) { _m.Eco.Connus.UnionWith(Organites.Tous.Select(f => f.O)); _m.Eco.Adn = 45 * palier; }
        _m.Pilote = new Pilote(_m.Eco, r); _m.Pilote.Achete(); avant?.Invoke(); _m.Cadre(1, true); _m.Ui.Jeu(hud); _m.Ui.SansNoir();
        for (float t = 0; t < s; t += 1 / 30f) { _m.Tic(1 / 30f); _m.Cadre(1 / 30f); if (!_m.Eco.Vivant && t > s - 3) s = t + 3; }
        _m.Ui.EffaceMots(); await Rend(nom);
    }

    async Task Rend(string nom, int n = 4) { for (int i = 0; i < n; i++) { RenderingServer.RenderLoopEnabled = i >= n - 3; _m.Tic(1 / 30f); _m.Cadre(1 / 30f); await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); } Enregistre(nom); }

    async Task Parcours()
    {
        if (Voulue("debut")) { _m.Eau.Pose(0); _m.Eco.Commence(PhaseCellule.PlanDe(Regime.Deux)); _m.Fige = true; _m.Ui.SansNoir(); for (int i = 0; i < 60; i++) _m.Eco.Avance(1 / 30f); _m.Ui.Debut(_ => { }); _m.Cadre(1, true); await Rend("debut"); }
        await Joue("jeu1", Regime.Algues, 0, 14); await Joue("jeu2", Regime.Chair, 1, 22); await Joue("jeu3", Regime.Deux, 2, 20); await Joue("jeu4", Regime.Deux, 3, 24); await Joue("jeu5", Regime.Chair, 4, 24);
        if (Voulue("passage")) { await Joue("passage", Regime.Algues, 0, 10, null); _m.Eco.Croissance = 1; for (int k = 0; k < 4; k++) { for (int i = 0; i < 22; i++) { _m.Tic(1 / 30f); _m.Cadre(1 / 30f); } await Rend("passage-" + k); } }
        if (Voulue("organites")) { await Joue("organites", Regime.Deux, 2, 6, null); _m.Bascule(); for (int i = 0; i < 40; i++) { _m.Tic(1 / 30f); _m.Cadre(1 / 30f); } await Rend("organites"); _m.Bascule(); }
        if (Voulue("mort")) { await Joue("mort", Regime.Algues, 1, 5, null); _m.Ui.Mort("Avalée par une chasseresse.", 7, true, () => { }, () => { }); await Rend("mort"); }
        if (Voulue("fin")) { await Joue("fin", Regime.Deux, 4, 5, null); _m.Ui.Fin(Heritage.De(_m.Eco), _ => { }); await Rend("fin"); }
        if (Voulue("lambeaux")) await Joue("lambeaux", Regime.Chair, 0, 5, null);
        if (Voulue("mouvement")) await Mouvement();
        if (Voulue("bestiaire")) await Galerie();
    }

    /// <summary>Pellicule : élan, virage, bouchée, coup reçu, capture par une amibe ; de près, pour juger le corps mou.</summary>
    async Task Mouvement()
    {
        _m.Fige = true; _m.Lance(Regime.Chair); _m.Ui.Jeu(false); _m.Ui.SansNoir(); var e = _m.Eco; e.Naissances = false; var j = e.Joueur; foreach (var b in e.Betes.Where(b => b != j).ToArray()) { b.Pos = new Vector2(900, 0); } foreach (var v in e.Vivres) v.Pos = new Vector2(900, 0);
        e.Grace = 0; e.Avance(0.01f); j.Pos = Vector2.Zero; int n = 0;
        async Task Suite(string nom, int images, int saut, Func<Vector2> consigne)
        {
            for (int i = 0; i < images; i++) { for (int k = 0; k < saut; k++) { e.Consigne = consigne(); e.Avance(1 / 30f); e.Presente(1 / 30f); e.VeutElan = false; } _m.Cam.Fov = 17; _m.Cadre(1 / 30f, true); for (int k = 0; k < 2; k++) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); Enregistre($"mouv-{n++:00}-{nom}"); }
        }
        await Suite("nage", 2, 12, () => Vector2.Right); e.VeutElan = true; await Suite("elan", 4, 3, () => Vector2.Right); await Suite("virage", 4, 4, () => new Vector2(-0.4f, 1));
        var g = e.Ajoute(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 0.55f, j.Pos + j.Nez * 3.4f); g.Cap = j.Cap; g.T.Vitesse = 0.3f; await Suite("bouchee", 8, 3, () => j.Nez * 0.7f);
        var l = e.Ajoute(Bestiaire.Lance, Bestiaire.Lance.Plan, 1.5f, j.Pos + new Vector2(3.6f, 0.3f)); l.Cap = Mathf.Pi; await Suite("coup", 7, 4, () => Vector2.Zero); foreach (var b in e.Betes.Where(b => b != j).ToArray()) b.Pos = new Vector2(j.Pos.X + 300, 0); e.Avance(0.3f);
        if (e.Vivant) { j.Vie = j.VieMax; e.Ajoute(Bestiaire.Amibe, Bestiaire.Amibe.Plan, 1.6f, j.Pos + new Vector2(4.6f, 1)); await Suite("amibe", 5, 8, () => new Vector2(-1, 0) * 0.8f); }
        _m.Cam.Fov = 40;
    }

    /// <summary>Les six espèces et le joueur, côte à côte, en pleine nage.</summary>
    async Task Galerie()
    {
        _m.Fige = true; _m.Lance(Regime.Chair, 0); _m.Ui.Jeu(false); _m.Ui.SansNoir(); var e = _m.Eco; e.Naissances = false; e.Vide(); e.Joueur = null; int i = 0;
        var perso = new Plan((Organite.Machoire, 0), (Organite.Flagelle, 180), (Organite.Cils, 95), (Organite.Cils, 265), (Organite.Tache, 40), (Organite.Piquant, 140), (Organite.Piquant, 220), (Organite.Paroi, 0), (Organite.Toxine, 0), (Organite.Chloroplaste, 0));
        foreach (var (esp, plan) in Bestiaire.Tous.Select(x => (x, x.Plan)).Append((Bestiaire.Joueur, perso)).Append((Bestiaire.Joueur, PhaseCellule.PlanDe(Regime.Deux))))
        {
            var o = e.Ajoute(esp, plan, esp.Forme == Forme.Larve ? 1.0f : 1.22f, new Vector2(-10.6f + i % 4 * 7.5f, i < 4 ? 7.6f : 0f)); o.Cap = 0.15f; for (int k = 0; k < 50; k++) { var p = o.Pos; o.Voulue = Vector2.Right.Rotated(0.15f) * 0.8f; o.Bouge(1 / 30f, 3, Vector2.Zero, o.T.Vitesse); o.Pos = p; } i++;
        }
        e.CentrePassage = new Vector2(0, 3.5f); _m.Cadre(1, true); e.Presente(1 / 30f); for (int k = 0; k < 4; k++) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); Enregistre("bestiaire");
    }
}
