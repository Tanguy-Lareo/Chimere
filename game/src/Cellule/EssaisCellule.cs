using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Cellule;

/// <summary>
/// Contrôles sans affichage : « godot --headless --path game res://scenes/Cellule.tscn -- --essai ».
/// Règles élémentaires, effet réel des organites, puis parties complètes jouées par le pilote. Code de sortie 1 en cas d'échec.
/// </summary>
public class EssaisCellule
{
    readonly PhaseCellule _m; int _echecs; const float Dt = 1 / 30f;
    public EssaisCellule(PhaseCellule m) { _m = m; }

    void Controle(string nom, bool ok, string detail = "") { if (!ok) _echecs++; GD.Print($"[essai] {(ok ? "OK   " : "ÉCHEC")} {nom} {detail}"); }

    /// <summary>Monde vide, un joueur seul au milieu ; aucune naissance spontanée ne vient fausser la mesure.</summary>
    static Ecosysteme Bassin(Plan plan, int palier = 0, Node3D scene = null)
    {
        var e = new Ecosysteme(7, scene); e.Commence(plan, palier); foreach (var b in e.Betes.Where(b => !b.EstJoueur).ToArray()) { b.Vue?.QueueFree(); e.Betes.Remove(b); }
        foreach (var v in e.Vivres.ToArray()) { v.Vue?.QueueFree(); e.Vivres.Remove(v); } e.Joueur.Pos = Vector2.Zero; e.Joueur.Cap = 0; e.Grace = 0; e.Naissances = false; return e;
    }

    static readonly Vector2 Haut = new(0, 1);
    static Plan P(params (Organite, float)[] p) => new(p);
    static void Passe(Ecosysteme e, float secondes, Action a = null) { for (float t = 0; t < secondes; t += Dt) { a?.Invoke(); e.Avance(Dt); } }

    void Regles()
    {
        var e = Bassin(P((Organite.Filtre, 0))); e.Ajoute(GenreVivre.Algue, 0.3f, new Vector2(2.6f, 0)); float r0 = e.Joueur.R; Passe(e, 4, () => e.Consigne = Vector2.Right * 0.4f);
        Controle("manger fait grossir", e.Croissance > 0 && e.Joueur.R > r0 && e.Vivres.Count == 0 && e.Adn > 0, $"croissance {e.Croissance:0.000}, rayon {r0:0.000} → {e.Joueur.R:0.000}, ADN {e.Adn:0.0}");

        e = Bassin(P((Organite.Machoire, 0))); e.Ajoute(GenreVivre.Algue, 0.3f, new Vector2(2.6f, 0)); Passe(e, 3, () => e.Consigne = Vector2.Right * 0.3f); Controle("des crochets ne mangent pas d’algue", e.Croissance == 0);
        e = Bassin(P((Organite.Machoire, 0))); e.Ajoute(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 0.45f, new Vector2(2.4f, 0)).E = Inerte(Bestiaire.Goutte); Passe(e, 3, () => e.Consigne = Vector2.Right * 0.6f); Controle("une proie plus petite est avalée", e.Avalees == 1 && e.Croissance > 0, $"croissance {e.Croissance:0.000}");
        e = Bassin(P((Organite.Filtre, 0))); e.Ajoute(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 0.45f, new Vector2(2.4f, 0)).E = Inerte(Bestiaire.Goutte); Passe(e, 3, () => e.Consigne = Vector2.Right * 0.6f); Controle("un entonnoir n’avale pas de chair", e.Avalees == 0);
        e = Bassin(P((Organite.Filtre, 0))); e.Ajoute(GenreVivre.Algue, 1.1f, new Vector2(3f, 0)); Passe(e, 8, () => e.Consigne = Vector2.Right * 0.4f); Controle("une grosse algue se broute par bouchées", e.Croissance > 0.02f, $"croissance {e.Croissance:0.000}");

        string cause = null; e = Bassin(P((Organite.Filtre, 0))); e.Adn = 40; e.JoueurMort += c => cause = c; e.Ajoute(Bestiaire.Lance, Bestiaire.Lance.Plan, 2.0f, new Vector2(7, 0)); int s = 0; while (cause == null && s++ < 30 * 40) { e.Consigne = Vector2.Zero; e.Avance(Dt); }
        Controle("une plus grosse mange le joueur", cause != null, $"« {cause} » en {s * Dt:0.0} s"); var tueur = e.Tueur;
        Controle("la tueuse emporte de l’ADN", tueur != null && tueur.AdnVole == 10 && Mathf.IsEqualApprox(e.Adn, 30), $"{tueur?.AdnVole} pris, reste {e.Adn}");
        e.Renait(); Controle("renaissance", e.Vivant && e.Joueur.Vie > 0 && e.Plan.Mutations.Count == 1, $"mutation « {e.DerniereMutation?.Nom} »");

        e = Bassin(P((Organite.Filtre, 0))); e.Joueur.Vit = Vector2.Zero; var am = e.Ajoute(Bestiaire.Amibe, Bestiaire.Amibe.Plan, 2f, new Vector2(7f, 0)); Passe(e, 3, () => { e.Consigne = Vector2.Zero; e.Joueur.Vit = Vector2.Zero; }); bool ignoree = am.Cible == null; am.Pos = new Vector2(7, 0); Passe(e, 0.6f, () => e.Consigne = Haut); Controle("l’amibe sent ce qui bouge, ignore l’immobile", ignoree && am.Cible == e.Joueur);
        e = Bassin(P((Organite.Filtre, 0), (Organite.Flagelle, 180))); var su = e.Ajoute(Bestiaire.Larve, Bestiaire.Larve.Plan, 0.3f, new Vector2(4, 0)); Passe(e, 4, () => e.Consigne = Vector2.Zero); bool pris = su.Hote == e.Joueur; float v0 = e.Joueur.Vie; Passe(e, 2.5f, () => { e.Consigne = Haut; e.VeutElan = true; }); e.VeutElan = false; Controle("la suceuse s’accroche, l’élan la décroche", pris && v0 < e.Joueur.VieMax && su.Hote == null, $"accrochée {pris}, membrane {v0:0} / {e.Joueur.VieMax:0}, secousse {su.Secousse:0.0}, souffle {e.Joueur.Souffle:0}");
    }

    static Espece Inerte(Espece s) => new() { Nom = s.Nom, Article = s.Article, Conduite = Conduite.Broute, Forme = s.Forme, Plan = s.Plan, Teintes = s.Teintes, Vitesse = 0, Vie = s.Vie, RMin = s.RMin, RMax = s.RMax, Densite = s.Densite, Frequence = s.Frequence };

    static float VitesseMesuree(Plan p, int palier = 0) { var e = Bassin(p, palier); Passe(e, 4, () => { e.Consigne = Vector2.Right; e.VeutElan = false; e.Joueur.Pos = new Vector2(e.Joueur.Pos.X, 3); }); return (e.Joueur.Vit - Eau.Courant(e.Joueur.Pos, e.Temps, e.P.Courant) * 0.8f).Length(); }
    static float Virage(Plan p) { var e = Bassin(p); float t = 0; while (t < 5) { e.Consigne = Haut; e.Avance(Dt); t += Dt; if (Mathf.Abs(Mathf.AngleDifference(e.Joueur.Cap, Mathf.Pi / 2)) < 0.15f) break; } return t; }
    static float DegatsPris(Plan p) { var e = Bassin(p); float vie = e.Joueur.VieMax; e.Ajoute(Bestiaire.Lance, Bestiaire.Lance.Plan, 1.2f, new Vector2(5, 0)); int morts = 0; e.JoueurMort += _ => morts++; Passe(e, 5, () => e.Consigne = Vector2.Zero); return morts > 0 ? 1 : 1 - e.Joueur.Vie / e.Joueur.VieMax; }

    void Organes()
    {
        var nu = P((Organite.Filtre, 0)); float a = VitesseMesuree(nu), b = VitesseMesuree(P((Organite.Filtre, 0), (Organite.Flagelle, 180))), c = VitesseMesuree(P((Organite.Filtre, 0), (Organite.Flagelle, 20)));
        Controle("le flagelle accélère, surtout à l’arrière", b > a * 1.3f && c < b * 0.8f, $"nu {a:0.00}, arrière {b:0.00}, avant {c:0.00}");
        float v1 = Virage(nu), v2 = Virage(P((Organite.Filtre, 0), (Organite.Cils, 90), (Organite.Cils, 270))); Controle("les cils font tourner plus vite", v2 < v1 * 0.8f, $"{v1:0.00} s → {v2:0.00} s");
        float d1 = DegatsPris(nu), d2 = DegatsPris(P((Organite.Filtre, 0), (Organite.Paroi, 0), (Organite.Paroi, 0))); Controle("la membrane épaisse encaisse", d2 < d1 * 0.85f, $"part de vie perdue {d1:0.00} → {d2:0.00}");
        var e = Bassin(P((Organite.Filtre, 0), (Organite.Piquant, 0))); var l = e.Ajoute(Bestiaire.Lance, Bestiaire.Lance.Plan, 1.2f, new Vector2(5, 0)); Passe(e, 4, () => { e.Consigne = Vector2.Right * 0.06f; }); Controle("le piquant blesse l’attaquante de son côté", l.Vie < l.VieMax || l.Mort, $"{l.Vie:0} / {l.VieMax:0}");
        float M(Plan p) { var w = Bassin(p); w.Ajoute(Bestiaire.Pantoufle, Bestiaire.Pantoufle.Plan, 1f, new Vector2(3.4f, 0)).E = Inerte(Bestiaire.Pantoufle); var cible = w.Betes[^1]; Passe(w, 1.6f, () => w.Consigne = Vector2.Right * 0.7f); return cible.VieMax - Mathf.Max(0, cible.Vie); } float m1 = M(P((Organite.Machoire, 0))), m2 = M(P((Organite.Trompe, 0))); Controle("les crochets mordent plus fort que la trompe", m1 > m2 * 1.4f && m2 > 0, $"{m2:0} → {m1:0}");
        e = Bassin(P((Organite.Filtre, 0), (Organite.Toxine, 0))); var g = e.Ajoute(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 0.6f, new Vector2(-2, 0)); g.E = Inerte(Bestiaire.Goutte); e.Joueur.Souffle = 100; e.VeutToxine = true; Passe(e, 3, () => e.Consigne = Vector2.Zero); Controle("la toxine ronge", g.Mort || g.Vie < g.VieMax, $"{g.Vie:0} / {g.VieMax:0}");
        e = Bassin(P((Organite.Filtre, 0), (Organite.Chloroplaste, 0))); e.Joueur.Pos = new Vector2(0, 18); Passe(e, 10, () => e.Consigne = Vector2.Zero); float haut = e.Croissance; e = Bassin(P((Organite.Filtre, 0), (Organite.Chloroplaste, 0))); e.Joueur.Pos = new Vector2(0, -13); Passe(e, 10, () => e.Consigne = Vector2.Zero); Controle("l’algue captive nourrit à la lumière", haut > e.Croissance * 1.5f && haut > 0, $"près de la surface {haut:0.0000}, au fond {e.Croissance:0.0000}");
        float I(int palier) { var w = Bassin(P((Organite.Filtre, 0)), palier); w.Joueur.Vit = Vector2.Zero; Passe(w, 3, () => w.Consigne = Vector2.Right); w.Joueur.Vit = new Vector2(5, 0); Passe(w, 0.5f, () => w.Consigne = Vector2.Zero); return w.Joueur.Vit.X; } float i0 = I(0), i4 = I(4); Controle("l’eau épaisse arrête, la grande taille glisse", i4 > i0 + 1f, $"vitesse restante {i0:0.00} puis {i4:0.00}");
    }

    void Echelle()
    {
        var e = new Ecosysteme(11, null); e.Commence(PhaseCellule.PlanDe(Regime.Algues)); Passe(e, 8, () => e.Consigne = Vector2.Zero); var geante = e.Betes.First(b => b.Fond); float r = geante.R; e.Croissance = 1; e.Avance(Dt); bool passe = e.EnPassage; Passe(e, Ecosysteme.DureePassage + 0.3f, () => e.Consigne = Vector2.Zero);
        Controle("palier : l’échelle change et la géante du fond arrive", passe && e.Palier == 1 && !e.EnPassage && Mathf.Abs(e.Joueur.R - 1) < 0.1f && (geante.Mort || Mathf.Abs(geante.Z) < 0.01f && geante.R < r * 0.6f), $"géante {r:0.0} → {geante.R:0.0}, plan {geante.Z:0.0}");
    }

    async Task Partie(Regime regime, int graine)
    {
        ulong t0 = Time.GetTicksMsec(); var e = new Ecosysteme(graine, null); e.Commence(PhaseCellule.PlanDe(regime)); var p = new Pilote(e, regime); var durees = new List<string>(); float debut = 0; bool fini = false, sain = true; int achats = 0; e.PalierAtteint += _ => { durees.Add($"{e.Temps - debut:0}"); debut = e.Temps; }; e.Termine += () => fini = true; var causes = new List<string>(); e.JoueurMort += c => causes.Add($"p{e.Palier + 1} {c}");
        int pas = 0; while (!fini && e.Temps < 3600)
        {
            if (!e.Vivant) { Passe(e, 1); e.Renait(); } p.Decide(Dt); e.Avance(Dt); if (++pas % 60 == 0) achats += p.Achete();
            if (pas % 15 == 0) sain &= e.Betes.All(b => b.Fini) && e.Vivres.All(v => float.IsFinite(v.Pos.X) && float.IsFinite(v.Pos.Y) && float.IsFinite(v.R)) && float.IsFinite(e.Croissance) && float.IsFinite(e.Adn) && e.Betes.Count < 60 && e.Vivres.Count < 220;
            if (pas % 6000 == 0) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        durees.Add($"{e.Temps - debut:0}"); var h = Heritage.De(e);
        Controle($"partie complète, régime {regime}, graine {graine}", fini && sain, $"{e.Temps / 60:0.0} min (paliers {string.Join(" / ", durees)} s), {e.Morts} mort(s), {e.Avalees} avalées, {e.Subis:0} dégâts subis, {achats} achats, ADN légué {h.Adn}, trait {h.Trait} ; calcul {Time.GetTicksMsec() - t0} ms");
        if (causes.Count > 0) GD.Print("[essai]        morts : " + string.Join(", ", causes.GroupBy(c => c).Select(g => $"{g.Key} ×{g.Count()}")));
    }

    /// <summary>
    /// Mesure de la difficulté (« --mesure ») : des joueurs imités, novices puis habitués, jouent chacun une partie entière.
    /// Une ligne par niveau et par régime ; le détail par palier dit où l'on meurt.
    /// </summary>
    /// <summary>D'une graine à l'autre, une même bouche va de 0 à 7 morts : sous une vingtaine de graines, la moyenne ne dit rien.</summary>
    async Task Mesure()
    {
        int n = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--graines=")) is { } g ? int.Parse(g[10..]) : 24; string seul = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--mesure="))?[9..];
        foreach (bool novice in new[] { true, false }) foreach (var regime in new[] { Regime.Algues, Regime.Chair, Regime.Deux }.Where(r => seul == null || r.ToString().ToLowerInvariant() == seul))
        {
            var durees = new List<float>(); var morts = new List<int>(); var parPalier = new float[5]; var mortsPalier = new int[5]; var causes = new List<string>(); float alerte = 0, total = 0; int abandons = 0, proies = 0; var premiere = new List<float>();
            for (int k = 1; k <= n; k++)
            {
                var e = new Ecosysteme(100 + k, null); e.Commence(PhaseCellule.PlanDe(regime)); var h = new Humain(e, regime, novice, k); bool fini = false; e.Termine += () => fini = true; float mort1 = -1;
                e.JoueurMort += c => { causes.Add(c); mortsPalier[e.Palier]++; if (mort1 < 0) mort1 = e.Temps; }; int pas = 0;
                while (!fini && e.Temps < 2400)
                {
                    if (!e.Vivant) { Passe(e, 1); e.Renait(); } h.Vit(Dt); e.Consigne = e.Vivant ? PhaseCellule.Vers(e.Joueur, h.Curseur) : Vector2.Zero; e.VeutElan = h.Elan; e.VeutToxine = h.Toxine; e.Avance(Dt); parPalier[e.Palier] += Dt; total += Dt; if (e.Vivant && e.Joueur.Vie < e.Joueur.VieMax * 0.4f) alerte += Dt;
                    if (++pas % 300 == 0 && h.Envie() is { } p) { e.Adn -= Organites.Fiche(p.O).Cout; e.Plan.Poses.Add(p); h.Achete(p); e.Refait(); }
                    if (pas % 3000 == 0) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                if (!fini) abandons++; durees.Add(e.Temps / 60); morts.Add(e.Morts); proies += e.Avalees; if (mort1 >= 0) premiere.Add(mort1);
            }
            GD.Print($"[mesure] {(novice ? "novice " : "habitué")} {regime,-6} : {durees.Average():0.0} min ({durees.Min():0.0} à {durees.Max():0.0}), {morts.Average():0.0} morts ({string.Join(" ", morts)}), {proies / (float)n:0} proies avalées, en danger {100 * alerte / total:0} %, première mort {(premiere.Count > 0 ? premiere.Average() : 0):0} s, paliers {string.Join(" / ", parPalier.Select(x => $"{x / n:0}"))} s, morts par palier {string.Join(" / ", mortsPalier)}, abandons {abandons} ; {string.Join(", ", causes.GroupBy(c => c).Select(g => $"{g.Key} ×{g.Count()}"))}");
        }
    }

    /// <summary>La même chose avec les nœuds visibles créés : aucune erreur de script ni de matière.</summary>
    async Task Scene()
    {
        _m.Construit(5); _m.Lance(Regime.Deux); _m.Pilote = new Pilote(_m.Eco, Regime.Deux); _m.Fige = true;
        for (int i = 0; i < 240; i++) { if (i == 60) _m.Eco.Croissance = 1; if (i == 200) { _m.Eco.Adn = 60; _m.Bascule(); } _m.Tic(Dt); _m.Cadre(Dt); if (i % 4 == 0) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); }
        bool ouvert = _m.Ui.EnChoix, pose = _m.Ui.Pose(Organite.Cils, 1.6f), trop = _m.Ui.Pose(Organite.Cils, 1.62f); float adn = _m.Eco.Adn; int k = _m.Eco.Plan.Poses.FindIndex(p => p.O == Organite.Cils && Mathf.IsEqualApprox(p.Angle, 1.6f)); _m.Ui.Retire(k); _m.Bascule();
        Controle("scène complète et écran d’organites", ouvert && pose && !trop && Mathf.IsEqualApprox(_m.Eco.Adn, adn + 8) && _m.Eco.Palier == 1 && !_m.Ui.Ecran, $"tranche de décor la plus lente {_m.Eau.Lent:0.0} ms");
        var h = Heritage.De(_m.Eco); h.Milieu = "eau"; h.Enregistre(); Controle("héritage relu", Heritage.Lit() is { Milieu: "eau" } x && x.Adn == h.Adn && x.Trait == h.Trait);
    }

    // ---------- Gestes : de vrais événements de souris et de clavier ----------

    async Task Attends(int n) { for (int i = 0; i < n; i++) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Bouge(Vector2 p) { _m.GetViewport().PushInput(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = new Vector2(20, 0) }, true); await Attends(1); }
    async Task Clic(Vector2 p, MouseButton b = MouseButton.Left)
    {
        await Bouge(p); foreach (bool bas in new[] { true, false }) { _m.GetViewport().PushInput(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = bas }, true); await Attends(1); }
    }
    async Task Touche(Key k) { _m.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = k, Pressed = true }, true); await Attends(2); }
    static Vector2 Milieu(Control c) => c.GetGlobalRect().GetCenter();

    async Task Gestes()
    {
        _m.Pilote = null; _m.Fige = false; var e = _m.Eco; var ui = _m.Ui; ui.Debut(r => _m.Lance(r)); await Attends(3); var carte = ui.PremierBouton(); await Clic(Milieu(carte)); await Attends(2); Controle("un clic sur une carte lance la partie", !ui.Ecran && e.Temps > 0 && e.Plan.Regime == Regime.Algues);
        e.Naissances = false; foreach (var b in e.Betes.Where(b => !b.EstJoueur)) b.Pos = new Vector2(500, 0); var t = _m.GetViewport().GetVisibleRect().Size; float x0 = e.Joueur.Pos.X; await Bouge(new Vector2(t.X * 0.95f, t.Y * 0.5f)); await Attends(80); Controle("la cellule nage vers le curseur", e.Joueur.Pos.X > x0 + 2 && e.Consigne.X > 0.8f, $"avance {e.Joueur.Pos.X - x0:0.0}, consigne {e.Consigne}");
        float s0 = e.Joueur.Souffle; await Clic(new Vector2(t.X * 0.95f, t.Y * 0.5f)); Controle("le clic donne l’élan", e.Joueur.Souffle < s0 - 15);
        e.Adn = 50; await Touche(Key.O); await Attends(60); bool ouvert = ui.EnChoix; await Clic(Milieu(ui.Bouton(Organite.Cils))); await Clic(ui.Vise(1.5f)); var cils = e.Plan.Poses.LastOrDefault(); bool pose = cils.O == Organite.Cils && Mathf.Abs(cils.Angle - 1.5f) < 0.05f && Mathf.IsEqualApprox(e.Adn, 42);
        Controle("O, clic sur l’organite, clic sur la membrane : posé et payé", ouvert && pose, $"{cils.O} à {cils.Angle:0.00} rad, reste {e.Adn:0}");
        // Glisser puis retirer au clic droit.
        await Clic(Milieu(ui.Bouton(Organite.Cils))); var a = ui.Vise(1.5f); var b2 = ui.Vise(2.3f); await Bouge(a); _m.GetViewport().PushInput(new InputEventMouseButton { Position = a, GlobalPosition = a, ButtonIndex = MouseButton.Left, Pressed = true }, true); await Bouge(b2); _m.GetViewport().PushInput(new InputEventMouseButton { Position = b2, GlobalPosition = b2, ButtonIndex = MouseButton.Left, Pressed = false }, true); await Attends(1);
        float ang = e.Plan.Poses.LastOrDefault(p => p.O == Organite.Cils).Angle; await Clic(ui.Vise(ang), MouseButton.Right); Controle("glisser déplace, clic droit retire et rembourse", Mathf.Abs(ang - 2.3f) < 0.06f && e.Plan.Nombre(Organite.Cils) == 0 && Mathf.IsEqualApprox(e.Adn, 50), $"angle {ang:0.00}");
        await Touche(Key.O); bool reprise = !ui.Ecran; await Touche(Key.Escape); bool pause = ui.Ecran; await Touche(Key.Escape); Controle("O referme, Échap met en pause puis reprend", reprise && pause && !ui.Ecran);
        // Des gains en rafale se cumulent ; des textes différents au même endroit s'écartent.
        ui.EffaceMots(); var ou = e.Joueur.Pos; for (int i = 0; i < 4; i++) { ui.Mot("+3 ADN", ou, Colors.White); await Attends(4); }
        ui.Mot("Organite appris : Piquant", ou, Colors.White); ui.Mot("Tu reprends ton noyau : +5 ADN", ou, Colors.White); await Attends(3); int couverts = 0; string[] textes = null;
        for (int i = 0; i < 40; i++) { await Attends(1); var f = ui.Flottants(); textes ??= f.Textes; couverts = Mathf.Max(couverts, f.Couverts); }
        Controle("les textes flottants ne se couvrent pas", couverts == 0 && textes.Contains("+12 ADN"), $"{string.Join(" | ", textes)}, {couverts} recouvrement(s)"); ui.EffaceMots();
        // Quitter depuis la pause et revenir : la même lignée, au même endroit de sa croissance.
        e.Palier = 2; e.Croissance = 0.4f; e.Morts = 2; e.Connus.Add(Organite.Piquant); await Touche(Key.Escape); var lu = Gardee.Lit(); string corps = string.Join(",", e.Plan.Poses); await Touche(Key.Escape); var neuf = new Ecosysteme(1, null); lu?.Rend(neuf);
        Controle("la pause garde la cellule", lu != null && neuf.Palier == 2 && Mathf.Abs(neuf.Croissance - 0.4f) < 0.05f && neuf.Morts == 2 && Mathf.Abs(neuf.Adn - e.Adn) < 1.5f && neuf.Connus.SetEquals(e.Connus) && string.Join(",", neuf.Plan.Poses) == corps && neuf.Vivant, lu?.Dit ?? "rien de gardé");
        e.Joueur.Vie = -5; for (int i = 0; i < 1500 && !ui.Ecran; i++) await Attends(1); bool mort = ui.Ecran && !e.Vivant; await Attends(60); await Clic(Milieu(ui.PremierBouton())); await Attends(2); Controle("mort puis renaissance par le bouton", mort && e.Vivant && !ui.Ecran);
        // Un coup mortel à l'instant même où la lignée s'accomplit : l'écran de mort ne doit pas remplacer celui de la fin.
        e.Termine += () => e.Joueur.Vie = -5;
        e.Palier = 4; e.Croissance = 1.1f; for (int i = 0; i < 90 && !ui.Ecran; i++) await Attends(1);
        // Un élan lancé à cet instant tombe sur l'écran de fin : il ne doit pas choisir le milieu.
        var premier = ui.PremierBouton(); await Clic(Milieu(premier)); await Attends(3); Controle("un élan ne choisit pas le milieu", GodotObject.IsInstanceValid(premier) && ui.PremierBouton() == premier); await Attends(90); bool fin = ui.Ecran && e.Fini && e.Vivant; await Clic(Milieu(ui.PremierBouton())); await Attends(2); Controle("fin de phase et choix du milieu", fin && Heritage.Lit()?.Milieu == "eau");
    }

    public async Task Lance()
    {
        await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--mesure"))) { await Mesure(); _m.GetTree().Quit(); return; }
        try
        {
            Regles(); Organes(); Echelle(); await Scene(); await Gestes(); _m.Fige = true; int n = OS.GetCmdlineUserArgs().Contains("--long") ? 4 : 1;
            for (int g = 1; g <= n; g++) foreach (var r in new[] { Regime.Algues, Regime.Chair, Regime.Deux }) await Partie(r, g);
        }
        catch (Exception x) { _echecs++; GD.PrintErr("[essai] ÉCHEC exception " + x); }
        GD.Print($"[essai] {_echecs} échec(s)"); _m.GetTree().Quit(_echecs == 0 ? 0 : 1);
    }
}
