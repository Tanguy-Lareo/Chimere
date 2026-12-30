using System;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

/// <summary>
/// Première phase du jeu : une cellule qui mange, fuit et grossit (docs/mode-cellule.md). Options après « -- » :
/// --shot=dossier [--seul=…] : captures ; --essai : contrôles sans affichage ; --pilote : partie jouée toute seule ;
/// --regime=algues|chair|deux et --palier=0..4 : commence directement ; --graine=n.
/// </summary>
public partial class PhaseCellule : Node3D, World.ISeDevoile
{
    public Eau Eau; public Camera3D Cam; public Ecosysteme Eco; public InterfaceCellule Ui;
    /// <summary>Caméra et simulation tenues par les captures.</summary>
    public bool Fige;
    public Pilote Pilote;
    /// <summary>La cellule attend son joueur.</summary>
    public bool Prete => !_entre && Eco?.Joueur != null && !Ui.Noire;
    Vector3 _cam; float _dist = 26, _secousse, _t, _gel; bool _pause = true, _organites, _clavier, _elanDemande; Vector2 _souris; float _capAvant;
    int _palierDecor;

    public static Plan PlanDe(Regime r) => new((r switch { Regime.Chair => Organite.Machoire, Regime.Deux => Organite.Trompe, _ => Organite.Filtre }, 0), (Organite.Flagelle, 180));

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs(); string shot = null, regime = null; int graine = (int)(Time.GetTicksUsec() % 100000), palier = 0; bool essai = false, pilote = false;
        foreach (var a in args)
        {
            if (a.StartsWith("--shot=")) shot = a[7..]; if (a == "--essai") essai = true; if (a == "--pilote") pilote = true;
            if (a.StartsWith("--regime=")) regime = a[9..]; if (a.StartsWith("--palier=")) palier = Mathf.Clamp(int.Parse(a[9..]), 0, 4); if (a.StartsWith("--graine=")) graine = int.Parse(a[9..]);
        }
        if (essai || shot != null) Heritage.Chemin = "user://cellule-essai.json"; if (essai) { _ = new EssaisCellule(this).Lance(); Fige = true; return; }
        if (World.Traversee.Ouvert) { Entree = Entre(graine); return; }
        Construit(graine);
        if (shot != null) { _ = new CapturesCellule(this, shot).Lance(); return; }
        var r = regime switch { "chair" => Regime.Chair, "deux" => Regime.Deux, _ => Regime.Algues };
        if (Gardee.AReprendre is { } g) { Gardee.AReprendre = null; Retrouve(g); return; }
        if (regime != null || pilote || palier > 0) { Lance(r, palier); if (pilote) Pilote = new Pilote(Eco, r); }
        else { Eco.Commence(PlanDe(Regime.Algues)); Ui.Debut(x => Lance(x)); }
    }

    public void Construit(int graine)
    {
        ulong t0 = Time.GetTicksMsec(); foreach (var p in Apparence.Pieces()) p.Range(p.Taille()); GD.Print($"[cellule] maillages {Time.GetTicksMsec() - t0} ms"); Monte(graine);
    }

    /// <summary>L'eau, la vie et l'interface ; les maillages sont prêts.</summary>
    void Monte(int graine)
    {
        Matieres.Prepare(); Input.MouseMode = Input.MouseModeEnum.Visible;
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.02f, 0.08f, 0.09f), TonemapMode = Godot.Environment.ToneMapper.Linear,
                GlowEnabled = true, GlowIntensity = 0.45f, GlowBloom = 0.03f, GlowHdrThreshold = 0.75f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            },
        });
        Cam = new Camera3D { Fov = 40, Near = 0.3f, Far = 220 }; AddChild(Cam); Cam.MakeCurrent();
        Eau = new Eau { Name = "Eau" }; AddChild(Eau); Eau.Pose(0);
        Eco = new Ecosysteme(graine, this); Ui = new InterfaceCellule { Name = "Interface" }; AddChild(Ui); Ui.Prepare(this); AddChild(new Son.SonsCellule(this));
        Eco.Dit += (t, p, c) => Ui.Mot(t, p, c); Eco.Secoue += f => _secousse = Mathf.Max(_secousse, f);
        Eco.PalierAtteint += p => { Eau.Passe(p, Eco.Joueur.Pos); Ui.Annonce(Paliers.Tous[p].Nom, Paliers.Tous[p].Sous); Garde(); };
        Eco.JoueurMort += cause => { _gel = 1.1f; _cause = cause; };
        Eco.Termine += () => { if (Pilote != null && Fige) return; _pause = true; Garde(); var h = Heritage.De(Eco); Ui.Fin(h, m => Conclut(h, m)); };
    }
    string _cause;

    public void Lance(Regime r, int palier = 0)
    {
        Eau.Pose(palier); Eco.Connus.Clear(); foreach (var o in Organites.ConnusAuDepart) Eco.Connus.Add(o); Eco.Commence(PlanDe(r), palier); if (palier > 0) Eco.Adn = 30 * palier;
        Ui.Ferme(); _pause = false; _gel = 0; _organites = false; _cam = new Vector3(Eco.Joueur.Pos.X, Eco.Joueur.Pos.Y, 0); Ui.Annonce(Eco.P.Nom, Eco.P.Sous);
    }

    /// <summary>Reprend la cellule gardée, là où sa lignée en était.</summary>
    void Retrouve(Gardee g)
    {
        Eau.Pose(g.Palier); g.Rend(Eco); Ui.Ferme(); _pause = false; _cam = new Vector3(Eco.Joueur.Pos.X, Eco.Joueur.Pos.Y, 0); Ui.Annonce(Eco.P.Nom, "Elle n’avait pas fini de grandir.");
    }

    /// <summary>Met la lignée à l'abri. Jamais pendant les essais ni quand le jeu se joue seul.</summary>
    void Garde() { if (!Fige && Pilote == null && Eco.Joueur != null && Eco.Temps > 0) Gardee.De(Eco).Enregistre(); }

    void Conclut(Heritage h, string milieu)
    {
        h.Milieu = milieu; h.Enregistre();
        Ui.Epilogue(milieu, h, () => { Core.Session.Heritage = h; Core.Session.Planete = null; Core.Session.Lignee = null; World.Traversee.Va(GetTree(), "Generateur"); }, Recommence, VersTitre);
    }

    void VersTitre() { Garde(); GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"); }
    void Recommence() { Eau.Pose(0); Eco.Commence(PlanDe(Regime.Algues)); _pause = true; Ui.Debut(x => Lance(x)); }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Eco == null || Fige || _entre) return;
        if (e is InputEventMouseMotion m) { if (m.Relative.Length() > 1.5f) _clavier = false; _souris = m.Position; }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && !_pause) _elanDemande = true;
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        if (Core.Clavier.Est(k, Key.O) && Eco.Vivant && !Eco.EnPassage && (_organites || !_pause)) Bascule();
        else if (k.PhysicalKeycode == Key.Space && !_pause) _elanDemande = true;
        else if (k.PhysicalKeycode == Key.Escape) { if (_organites) Bascule(); else if (!_pause && Eco.Vivant) { _pause = true; Garde(); Ui.Pause(Reprend, Recommence, VersTitre); } else if (_pause && Eco.Vivant && Eco.Temps > 0 && !Eco.Fini) Reprend(); }
    }

    void Reprend() { Ui.Ferme(); _pause = false; }

    /// <summary>Ouvre ou ferme l'écran d'organites : la cellule s'enkyste, le monde retient son souffle.</summary>
    public void Bascule()
    {
        if (!_organites) { _organites = _pause = true; _capAvant = Eco.Joueur.Cap; Eco.Joueur.Cap = 0; Ui.OuvreOrganites(Bascule); }
        else { _organites = false; _pause = false; Eco.Joueur.Cap = _capAvant; Eco.Joueur.VitCap = 0; Ui.Ferme(); Garde(); }
        foreach (var o in Eco.Betes) if (o.Vue != null && !o.EstJoueur) o.Vue.Visible = !_organites; foreach (var v in Eco.Vivres) if (v.Vue != null) v.Vue.Visible = !_organites;
    }

    /// <summary>La cellule nage vers le curseur, d'autant plus fort qu'il est loin.</summary>
    public static Vector2 Vers(Organisme j, Vector2 curseur)
    {
        var v = curseur - j.Pos; float l = v.Length(), r = j.R; return l < r * 0.8f ? Vector2.Zero : v / l * Mathf.Clamp((l - r * 0.8f) / (r * 3.5f), 0.15f, 1);
    }

    void Commandes()
    {
        float x = 0, y = 0;
        if (Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right)) x++; if (Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left)) x--;
        if (Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up)) y++; if (Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down)) y--;
        if (x != 0 || y != 0) _clavier = true;
        if (_clavier) Eco.Consigne = new Vector2(x, y).LimitLength(1);
        else
        {
            var o = Cam.ProjectRayOrigin(_souris); var d = Cam.ProjectRayNormal(_souris); var p = o + d * (-o.Z / Mathf.Min(d.Z, -0.01f)); Eco.Consigne = Eco.Joueur == null ? Vector2.Zero : Vers(Eco.Joueur, new Vector2(p.X, p.Y));
        }
        Eco.VeutElan = _elanDemande; _elanDemande = false; Eco.VeutToxine = Input.IsMouseButtonPressed(MouseButton.Right) || Input.IsPhysicalKeyPressed(Key.E);
    }

    public override void _Process(double delta)
    {
        if (Eco == null) return; float dt = Mathf.Min((float)delta, 1 / 20f); _t += dt;
        if (Fige || _entre) return; Tic(dt); Cadre(dt);
    }

    public void Tic(float dt)
    {
        if (_gel > 0) { _gel -= dt; Eco.Consigne = Vector2.Zero; Eco.Avance(dt * 0.35f); if (_gel <= 0) { if (Pilote != null) { Eco.Renait(); } else { _pause = true; Ui.Mort(_cause, Eco.AdnPerdu, Eco.Tueur != null, Renait, VersTitre); } } }
        else if (!_pause)
        {
            if (Pilote != null) { Pilote.Decide(dt); if (_t % 4 < dt) Pilote.Achete(); } else Commandes();
            Eco.Avance(dt);
        }
        if (Eco.EnPassage) { Eau.Fondu(Eco.Passage, 1f / Ecosysteme.RMaxJoueur); _palierDecor = Eco.Palier; } else if (Eau.Mel < 1) Eau.Fondu(1, 1f / Ecosysteme.RMaxJoueur);
        if (_organites && Eco.Joueur != null) { var j = Eco.Joueur; j.Voulue = Vector2.Zero; j.Vit = Vector2.Zero; var p = j.Pos; j.Bouge(dt, 8, Vector2.Zero, 0); j.Pos = p; j.Cap = 0; j.Effort = 0.35f; j.Phase += dt * 2; }
        Eco.Presente(_pause && !_organites ? 0 : dt);
    }

    void Renait() { Eco.Renait(); Reprend(); Garde(); if (Eco.DerniereMutation is { } m) Ui.Annonce(m.Nom, $"La division s’est mal passée. {m.Effet}."); }

    /// <summary>Caméra de côté, à peine plongeante, qui devance la nage et recule avec la taille.</summary>
    public void Cadre(float dt, bool net = false)
    {
        var j = Eco.Joueur; var c = j != null ? j.Pos : Eco.CentrePassage; float vue = j?.T.Vue ?? 1;
        float but = _organites ? (j?.R ?? 1) * 11.5f : 23.5f * vue * Mathf.Lerp(1f, 1.22f, Mathf.Clamp((j?.R ?? 1) - 1, 0, 1)); float k = net ? 1 : 1f - Mathf.Exp(-3.2f * dt);
        _dist = Mathf.Lerp(_dist, but, k); var devant = _organites || j == null ? Vector2.Zero : j.Vit * 0.32f; _cam = _cam.Lerp(new Vector3(c.X + devant.X, c.Y + devant.Y, 0), net ? 1 : 1f - Mathf.Exp(-4.5f * dt));
        _secousse = Mathf.Max(0, _secousse - dt * 2.2f); var s = new Vector2(Mathf.Sin(_t * 47), Mathf.Cos(_t * 39)) * _secousse * _secousse * 0.5f;
        float pl = Mathf.DegToRad(5); Cam.Position = new Vector3(_cam.X + s.X, Mathf.Clamp(_cam.Y, Eau.Sol + 4, Eau.Surface - 3) * (_organites ? 0 : 1) + (_organites ? _cam.Y : 0) + _dist * Mathf.Sin(pl) + s.Y, _dist * Mathf.Cos(pl)); Cam.Rotation = new Vector3(-pl, 0, 0);
        Eau.ObscuriteMax = _organites ? 0.4f : 1; float halo = _organites ? 12 : (j != null && j.T.Voit ? 15f : 9.5f) + (j?.R ?? 1) * 1.5f; Eau.Suit(Cam, c, _dist, halo, dt, _t);
    }

    public override void _ExitTree() { if (Eco != null) Garde(); Apparence.Libere(); Mailles.Libere(); Matieres.Libere(); }
}
