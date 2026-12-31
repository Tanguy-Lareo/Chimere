using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Scène du monde jouable (spec §7). Options en ligne de commande, après « -- » :
/// --shot=/dossier : captures automatiques puis sortie ; --autowalk : marche automatique ;
/// --planete ou --planete=graine : mini-planète procédurale au lieu de l'île de test ;
/// --heure=nuit, --meteo=orage, --cycle : heure et temps choisis, ou qui tournent, dans un essai ou une capture ;
/// --creature=poney : animal pur à jouer si aucune créature n'est en session ; --sans-survie : exploration seule.
/// </summary>
public partial class Monde : Node3D
{
    /// <summary>Sol du jeu : l'île de test ou la planète.</summary>
    public Terrain Sol;
    public Ile Ile => Sol as Ile;
    public Globe Globe => Sol as Globe;
    public Ambiance Ambiance;
    public Joueur Joueur;
    public CameraSuivi Cam;
    public Hud Hud;
    public Faune Faune;
    public Bancs Bancs;
    public Sauvages Sauvages;
    public Survie Survie;
    public Pistes Pistes { get; private set; }
    public Exploration Exploration;
    public Aventure Aventure;
    /// <summary>Lave, geysers, foudre : seulement sur une planète.</summary>
    public Dangers Dangers;
    public Visiteurs Visiteurs; public Profondeurs Profondeurs; public Secrets Secrets; public Vestiges Vestiges; public Nocturne Nocturne;

    string _dossierCaptures, _animal = "poney";
    bool _auto, _pret, _pause, _essai, _survie = true;
    Zone _zone = (Zone)(-1), _zoneCandidate;
    float _tZone, _tLarge;
    Vector3 _butAuto;
    int _etapeAuto;

    /// <summary>Un essai venu d'ailleurs tient la bête : le clavier ne la commande plus.</summary>
    public bool Pilotee;
    /// <summary>L'écran noir se lève : le joueur a la main.</summary>
    public bool Ouvert { get; private set; }

    /// <summary>Un essai qui lève une erreur le dit et s'arrête, au lieu de tourner à vide.</summary>
    async void Surveille(System.Threading.Tasks.Task essai)
    {
        try { await essai; } catch (System.Exception e) { GD.Print($"[essai] ÉCHEC essai interrompu : {e}"); GetTree().Quit(1); }
    }

    public override async void _Ready()
    {
        // Jamais un écran noir muet : un monde qui n'a pas pu s'ouvrir s'arrête net et rend la main à l'écran titre. Dans un essai, l'erreur reste brute.
        try { await Ouvre(); }
        catch (System.Exception x) when (!Reglages.Automate)
        {
            GD.PushError($"monde non ouvert : {x}"); Patience.Ferme(); Patience.Eteint(); if (!IsInsideTree() || Ouvert) return;
            _pret = false; ProcessMode = ProcessModeEnum.Disabled; Traversee.Secours(GetTree());
        }
    }

    async System.Threading.Tasks.Task Ouvre()
    {
        ProcessPriority = -90;   // avant la bête, la caméra et la faune
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--shot=")) _dossierCaptures = a[7..];
            if (a == "--autowalk") _auto = true;
            if (a.StartsWith("--creature=")) _animal = a[11..];
            if (a == "--etal") { Dev.Etal.Lance(); GetTree().Quit(); return; }
            if (a == "--recette") { GetTree().Quit(Recette.Lance() == 0 ? 0 : 1); return; }
            if (a == "--planete") Session.Planete ??= new ParamPlanete();
            if (a.StartsWith("--planete=")) Session.Planete = int.Parse(a[10..]) is var g && g == new ParamPlanete().Graine ? new ParamPlanete() : ParamPlanete.Hasard(g);
            if (a.StartsWith("--monde=")) Session.Planete = new ParamPlanete { Graine = int.Parse(a[8..]) };   // comme une graine tapée dans le générateur, qui garde les autres réglages
            if (a == "--sans-survie") _survie = false;
            if (a == "--essai") _essai = true;
            if (a == "--secrets") PlacesSecrets.Tous = true;
            if (a.StartsWith("--heure=")) Heures.Imposee = Heures.Lit(a[8..]);
            if (a.StartsWith("--meteo=")) Meteo.Impose = Meteo.Lit(a[8..]);
            if (a == "--cycle") Heures.Tourne = true;
            if (a == "--lignee" && Session.Planete != null) { Session.Lignee ??= Lignee.Ouvre(Session.Planete); Session.Current ??= Session.Lignee.Creature ?? CreatureBlueprint.Pure("loup"); Session.Lignee.F.Creature = Session.Current.ToJson(); }   // essais avec récompenses, après --planete
        }
        Hud = new Hud();
        AddChild(Hud);
        // Laisse s'afficher un écran noir avant la génération (≈ 1 à 3 s).
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInsideTree()) return;
        Chrono.Debut(); Patience.Ouvre(Hud.Noir);
        try { Construit(); } finally { Patience.Ferme(); }
        // Tout ce que la génération a laissé se ramasse ici, sous le noir ; en jeu, les grandes passes travaillent sur leur propre fil.
        // La passe tasse aussi : la génération laisse des centaines de mégaoctets de trous, que rien d'autre ne rendrait au système.
        Menage.Tasse(); System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; Chrono.Marque("ramasse-miettes"); Chrono.Publie();
        // Les premières images de jeu, plus longues, passent encore sous l'écran noir.
        await Patience.Devoile(Cam); if (!IsInsideTree()) return;
        _pret = true;
        for (int i = 0; i < 3; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) return; }
        Pannes.Passe("monde-fin"); Patience.Eteint(); Hud.LeveNoir(); Ouvert = true;
        if (_dossierCaptures != null) { _ = new Captures(this, _dossierCaptures).Lance(); return; }
        if (Chrono.Actif) { _ = Chrono.Marche(this); return; }
        if (Dev.CoutQualites.Dossier != null) { Surveille(Dev.CoutQualites.Lance(this)); return; }
        if (_essai) { Surveille(Globe != null ? new EssaisPlanete(this).Lance() : new Essais(this).Lance()); return; }
        if (!_auto) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    void Construit()
    {
        ulong t0 = Time.GetTicksMsec();
        Ambiance = new Ambiance { Name = "Ambiance" };
        AddChild(Ambiance);
        if (Session.Planete != null) ConstruitPlanete(); else ConstruitIle();
        ulong t1 = Time.GetTicksMsec(); Chrono.Marque("décor : reste");

        Joueur = new Joueur();
        AddChild(Joueur);
        var bp = Session.Current ?? (_animal == "melange" ? Melange() : _animal.StartsWith("geant-") ? Geant(_animal[6..]) : Exemples.Get(_animal));
        Joueur.Prepare(bp, Sol);
        if (Joueur.Aquatique) Globe?.PartDeLEau();
        // La lignée vient de changer de corps chez des alliés : elle y rouvre les yeux, si ce corps y respire.
        if (Globe != null && Session.Lignee is { } lignee) { if (lignee.Retour is { } chez && Globe.P.Altitude(chez) < 0 == Joueur.Aquatique) Globe.Rejoint(chez); lignee.Retour = null; }
        Joueur.Place(Sol.PointDepart, Sol.CapDepart);
        Joueur.AuLarge += () => { if (_tLarge <= 0) Hud.AnnonceZone("Le courant te ramène"); _tLarge = 6f; };
        Cam = new CameraSuivi { Name = "Camera" };
        AddChild(Cam);
        Cam.Cadre(Joueur, Sol);
        Cam.MakeCurrent();
        Ambiance.Suit(Sol, Joueur.GlobalPosition, 0, true); Chrono.Marque("bête du joueur");

        if (_survie)
        {
            Faune = new Faune { Name = "Faune" };
            AddChild(Faune);
            Faune.Peuple(this); Chrono.Marque("petite faune");
            if (Globe != null) { Sauvages = new Sauvages { Name = "Sauvages" }; AddChild(Sauvages); Sauvages.Peuple(this); Chrono.Marque("espèces : reste"); }
            Survie = new Survie { Name = "Survie" };
            AddChild(Survie);
            Survie.Prepare(this);
            if (Globe != null) { Pistes = new Pistes { Name = "Pistes" }; AddChild(Pistes); Pistes.Prepare(this); }
        }

        if (Globe != null) { Bancs = new Bancs(); AddChild(Bancs); Bancs.Peuple(this); }
        Chrono.Marque("bancs, survie");
        if (Globe != null) { Dangers = new Dangers { Name = "Dangers" }; AddChild(Dangers); Dangers.Prepare(this); }
        if (Sauvages != null) { Visiteurs = new Visiteurs { Name = "Visiteurs" }; AddChild(Visiteurs); Visiteurs.Prepare(this); }
        if (Globe != null && Globe.P.Massifs.Count > 0) { Profondeurs = new Profondeurs { Name = "Profondeurs" }; AddChild(Profondeurs); Profondeurs.Prepare(this); }
        if (Globe != null) { Exploration = new Exploration { Name = "Exploration" }; AddChild(Exploration); Exploration.Prepare(this); }
        if (Globe != null) { Secrets = new Secrets { Name = "Secrets" }; AddChild(Secrets); Secrets.Prepare(this); }
        if (Globe != null) { Vestiges = new Vestiges { Name = "Vestiges" }; AddChild(Vestiges); Vestiges.Prepare(this); }
        if (Globe != null) { Nocturne = new Nocturne { Name = "Nocturne" }; AddChild(Nocturne); Nocturne.Prepare(this); Ambiance.Suit(Sol, Joueur.GlobalPosition, 0, true); }
        Hud.Monde(Globe?.P.Param.Nom);
        if (Joueur.Aisance >= 0.5f) Hud.AideVol(Joueur.Aisance >= 1f); else if (Joueur.Aquatique) Hud.AideNage();
        if (Globe != null && _survie && Session.Lignee != null) { Aventure = new Aventure { Name = "Aventure" }; AddChild(Aventure); Aventure.Prepare(this, Session.Lignee); }
        AddChild(new Son.SonsMonde(this));
        Hud.Reprendre += () => Pause(false);
        Hud.AutreMonde += () => { GetTree().Paused = false; GetTree().ChangeSceneToFile("res://scenes/Generateur.tscn"); };
        Hud.Titre += () => { GetTree().Paused = false; GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"); };
        Hud.Quitter += () => GetTree().Quit();
        Hud.RetourBuilder += () => { Session.Lignee = null; VersBuilder(); };
        if (Aventure != null) Hud.EnPartie();
        Chrono.Marque("visiteurs, carte, sons");
        GD.Print($"[monde] {(Globe == null ? "île" : "planète " + Globe.P.Param.Nom)} {t1 - t0} ms, créature et faune {Time.GetTicksMsec() - t1} ms, {Sol.Ressources.Count} ressources fixes");
    }

    void ConstruitIle()
    {
        var solide = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/solide.gdshader") };
        var ile = new Ile(); Sol = ile;
        AddChild(ile);
        ile.Genere(solide);
        var decor = new Decor();
        AddChild(decor);
        decor.Pose(ile, solide);
        Ambiance.PoseBrume(ile);
        ile.MatEau = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/eau.gdshader") };
        ile.MatEau.Regle("carte", ile.CarteEau());
        ile.MatEau.Regle("demi", Ile.Demi);
        AddChild(new MeshInstance3D
        {
            Name = "Eau", Mesh = new PlaneMesh { Size = new Vector2(3200, 3200), SubdivideWidth = 24, SubdivideDepth = 24 },
            MaterialOverride = ile.MatEau, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, Ile.NiveauEau, 0),
        });
    }

    void ConstruitPlanete()
    {
        Chrono.Marque("ambiance"); var p = new Planete(Session.Planete); Chrono.Marque("planète : calcul"); var g = new Globe(p); Sol = g; Chrono.Marque("globe : catalogue et modèles");
        AddChild(g);
        // Essais, captures et mesures gardent la lumière fixe de chaque biome, sauf demande contraire.
        bool vivant = Heures.Tourne || _dossierCaptures == null && !_essai && !_auto && !Chrono.Actif && Dev.CoutQualites.Dossier == null;
        g.Charge(true); Chrono.Marque("globe : parcelles"); Ambiance.Heures = new Heures(g) { Phase = Heures.Naissance, Active = vivant || Heures.Imposee != null }; Ambiance.Meteo = new Meteo(p) { Active = vivant || Meteo.Impose != null };
    }

    /// <summary>La planète roule pour garder la bête au sommet ; tout ce qui vit dans la scène suit le même mouvement.</summary>
    void Roule(float dt)
    {
        if (Globe == null) return;
        if (Globe.Ramene(Joueur.GlobalPosition) is { } t) { Joueur.Rebase(t); Cam.Rebase(t); Faune?.Rebase(t); Sauvages?.Rebase(t); Son.Sons.Moi?.Rebase(t); }
        Globe.Suit(dt);
    }

    /// <summary>Chimère de l'image 07 (essais et captures) : corps de dromadaire, tête et queue de crocodile, pattes de poney.</summary>
    static CreatureBlueprint Melange()
    {
        var bp = CreatureBlueprint.Pure("dromadaire");
        foreach (var (slot, animal) in new[] { ("cou", "poney"), ("tete", "crocodile"), ("bouche", "crocodile"), ("yeux", "crocodile"), ("oreilles", "chimpanze"), ("avant", "poney"), ("arriere", "poney"), ("queue", "crocodile") })
            if (PartRegistry.Get($"{animal}_{slot}") != null) bp.Parts[slot] = new PartEntry { Id = $"{animal}_{slot}", Scale = 1f };
        return bp;
    }

    /// <summary>Bête aux pièces gonflées comme le permet l'atelier (essais des galeries).</summary>
    static CreatureBlueprint Geant(string animal) { var bp = CreatureBlueprint.Pure(animal); foreach (var e in bp.Parts.Values) e.Scale = PartRegistry.Get(e.Id)?.MaxScale ?? e.Scale; return bp; }

    void VersBuilder()
    {
        GetTree().Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        const string scene = "res://scenes/Builder.tscn";
        if (ResourceLoader.Exists(scene)) GetTree().ChangeSceneToFile(scene);
        else GD.PushWarning("Scène du builder absente.");
    }

    /// <summary>Retour au point de départ, face au bosquet et à la trouée.</summary>
    public void AuDepart()
    {
        Globe?.Rejoint(Globe.Arrivee);
        Joueur.Place(Sol.PointDepart, Sol.CapDepart);
        Cam.Cadre(Joueur, Sol);
        Ambiance.Suit(Sol, Joueur.GlobalPosition, 0, true);
    }

    /// <summary>La souris mène le regard : ni menu, ni carte, ni mort. Sans affichage, rien ne peut la capturer : on juge à l'état du jeu.</summary>
    public bool Prise => Input.MouseMode == Input.MouseModeEnum.Captured || DisplayServer.GetName() == "headless" && !GetTree().Paused && Survie?.Mort != true;

    void Attaque() { if (Survie != null) Survie.Attaque(); else Joueur.Frappe(null); }

    void Menace() { Joueur.Vacarme = 1f; if (Survie != null) Survie.Menace(); else Joueur.Bete?.Walker.Menace(); }

    void Pause(bool oui)
    {
        _pause = oui;
        GetTree().Paused = oui;
        Hud.MontrePause(oui); if (oui) Menage.Repos();
        Input.MouseMode = oui ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    /// <summary>La carte arrête le temps, comme la pause.</summary>
    public void OuvreCarte(bool oui)
    {
        GetTree().Paused = oui; Hud.Visible = !oui; Exploration.Carte.Montre(oui); if (oui) Menage.Repos();
        if (_dossierCaptures == null && !_essai) Input.MouseMode = oui ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    public override void _Input(InputEvent e)
    {
        if (!_pret || _dossierCaptures != null || _essai) return;
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (Exploration != null && !_pause && Survie?.Mort != true && (k.Est(Key.M) || k.PhysicalKeycode == Key.Escape && Exploration.Carte.Ouverte)) { OuvreCarte(!Exploration.Carte.Ouverte); GetViewport().SetInputAsHandled(); return; }
            if (k.PhysicalKeycode == Key.Escape && !_pause && Survie?.Mort != true) { Pause(true); GetViewport().SetInputAsHandled(); }
            else if (k.PhysicalKeycode == Key.Space) Joueur.SautDemande = true;
            else if (k.Est(Key.F) && !_pause) Attaque();
            else if (k.Est(Key.C) && !_pause) Survie?.Appelle();
            else if (k.Est(Key.X) && !_pause) Menace();
            else if (k.Est(Key.N) && !_pause) Aventure?.Nid();
            return;
        }
        if (!Prise) return;
        if (e is InputEventMouseMotion m) Cam.Souris(m.ScreenRelative);
        if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex == MouseButton.Left) Attaque();
            if (b.ButtonIndex == MouseButton.WheelUp) Cam.Molette(-1);
            if (b.ButtonIndex == MouseButton.WheelDown) Cam.Molette(1);
        }
    }

    public override void _Notification(int quoi)
    {
        // Perte de focus : on libère la souris via la pause.
        if (quoi == NotificationApplicationFocusOut && _pret && !_pause && Exploration?.Carte.Ouverte != true && !_auto && !_essai && Survie?.Mort != true && _dossierCaptures == null) Pause(true);
    }

    public override void _Process(double delta)
    {
        using var _poste = Chrono.Poste("monde");
        if (!_pret) return;
        float dt = (float)delta;
        Ramasse(); Roule(dt);
        if (_dossierCaptures == null && !_essai && !Pilotee)
        {
            if (_auto) MarcheAuto();
            else
            {
                float x = 0, y = 0;
                if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)) y += 1;
                if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down)) y -= 1;
                if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)) x += 1;
                if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)) x -= 1;
                var (av, dr) = Cam.Plan();
                var v = av * y + dr * x;
                Joueur.Voulu = v.LengthSquared() > 1 ? v.Normalized() : v;
                Joueur.Sprint = Input.IsPhysicalKeyPressed(Key.Shift); Joueur.ToucheSaut = Input.IsPhysicalKeyPressed(Key.Space); Joueur.Pique = Input.IsPhysicalKeyPressed(Key.Ctrl);
                float pente = Mathf.Sin(0.14f - Cam.Tangage); Joueur.Pente = y > 0 ? Mathf.Clamp((Mathf.Abs(pente) - 0.06f) * Mathf.Sign(pente) * 1.4f, -1, 1) * (Mathf.Abs(pente) > 0.06f ? 1 : 0) : 0;
                if (Survie != null) Survie.Agit = Input.IsPhysicalKeyPressed(Key.E);
            }
        }
        SuiviDecor(); Hud.Etiquettes(Sauvages, Cam, Joueur);
        if (_dossierCaptures == null) Ambiance.Suit(Sol, Joueur.GlobalPosition, dt);
        Ambiance.Immerge(Sol, Cam, dt); Ambiance.Enfonce(Sol, Cam.GlobalPosition, dt);
        if (Joueur.Bete?.Walker is { } souffle) Ambiance.Souffle(Sol, souffle.Mouth, Joueur.Plonge && Joueur.Fond > 0.3f && Joueur.Bete.Branchies != true, Survie == null ? 1f : Survie.Souffle / Mathf.Max(1f, Survie.SouffleMax), dt);
        Nocturne?.Suit(dt); Dangers?.Suit(dt); Bancs?.Suit(dt);
        Hud.Vignette(0.16f + 0.42f * Bruit.Lisse(0.6f, 1f, Ambiance.Lourdeur));
        _tLarge -= dt;

        if (Exploration != null) { Exploration.Suit(dt); return; }
        // Zone courante, avec un délai pour ne pas clignoter sur les frontières.
        var pj = Joueur.GlobalPosition;
        var z = Sol.ZoneAt(pj.X, pj.Z);
        if (z != _zoneCandidate) { _zoneCandidate = z; _tZone = 0; }
        _tZone += dt;
        if (_zoneCandidate != _zone && (_tZone > 0.8f || (int)_zone < 0)) { _zone = _zoneCandidate; Hud.AnnonceZone(Biomes.Nom(_zone)); }
    }

    int _passes; long _alloue;

    /// <summary>
    /// Le ramasse-miettes attend, pour passer, d'avoir rempli le cache du processeur : 130 Mo d'un coup et 140 ms d'arrêt sur une machine de
    /// calcul. Une petite passe tous les 16 Mo coûte dix fois moins ; sur un ordinateur courant il passe déjà de lui-même à ce rythme.
    /// </summary>
    void Ramasse()
    {
        int n = System.GC.CollectionCount(0); long a = System.GC.GetTotalAllocatedBytes();
        if (n == _passes && a - _alloue > 16 << 20) { System.GC.Collect(0); n = System.GC.CollectionCount(0); }
        if (n != _passes) (_passes, _alloue) = (n, a);
    }

    /// <summary>L'herbe s'écarte et l'eau se ride autour de la créature.</summary>
    public void SuiviDecor()
    {
        var p = Joueur.PositionAffichee;
        float r = Mathf.Clamp(Joueur.Longueur * 0.42f, 0.5f, 1.5f);
        foreach (var m in Sol.Herbes) { m.Regle("joueur", p); m.Regle("rayon", r); }
        float f = Joueur.ProfondeurEau > 0.03f ? Mathf.Clamp(0.15f + Joueur.VitesseSol * 0.25f, 0, 1) : 0f;
        Sol.MatEau.Regle("sillage", new Vector4(p.X, p.Z, r, f));
    }

    static readonly Vector3[] Parcours =
    {
        new(-30, 0, 0), new(-92, 0, 6), new(-60, 0, -40), new(-10, 0, -80), new(30, 0, -60), new(95, 0, -10), new(100, 0, 40), new(20, 0, 60), new(4, 0, 12),
    };

    /// <summary>Marche automatique sur la planète : d'un lieu à l'autre.</summary>
    void MarcheVersLieux()
    {
        var l = Globe.P.Lieux.Where(l => !l.Cache && !Globe.Decouverts.Contains(l.Id)).OrderBy(l => Globe.Coeur(l).DistanceTo(Joueur.GlobalPosition)).FirstOrDefault();
        if (l == null) return;
        var d = Globe.Coeur(l) - Joueur.GlobalPosition; d.Y = 0;
        Joueur.Voulu = d.Normalized(); Joueur.Sprint = true;
        Cam.Lacet = Mathf.LerpAngle(Cam.Lacet, Mathf.Atan2(-d.X, -d.Z), 0.02f);
    }

    void MarcheAuto()
    {
        if (Globe != null) { MarcheVersLieux(); return; }
        _butAuto = Parcours[_etapeAuto % Parcours.Length];
        var d = _butAuto - Joueur.GlobalPosition; d.Y = 0;
        if (d.Length() < 4f) _etapeAuto++;
        Joueur.Voulu = d.Normalized();
        Joueur.Sprint = _etapeAuto % 2 == 1;
        var v = Joueur.Voulu;
        Cam.Lacet = Mathf.LerpAngle(Cam.Lacet, Mathf.Atan2(-v.X, -v.Z) + 0.7f, 0.01f);
    }
}
