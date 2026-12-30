using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>
/// Le grand prédateur : une seule bête par planète, immense, qui chasse toutes les autres. Loin du joueur il n'existe que comme un
/// point qui suit son circuit ; à moins de cent cinquante mètres il prend corps. On le devine d'abord (carcasses, arbres couchés,
/// silence, cri, ombre), et il avertit toujours avant de charger.
/// </summary>
public partial class Seigneur : Node
{
    [Flags] public enum Fait { Rien = 0, Pressenti = 1, Vu = 2, Vole = 4, Vaincu = 8 }
    public enum Humeur { Patrouille, Chasse, Repas, Sommeil, Avertit, Traque, Lache }

    public Espece E { get; private set; } public string Nom => E?.Nom; public string Titre { get; private set; } = "";
    /// <summary>Ce que l'on a appris ou obtenu de lui.</summary>
    public Fait Acquis { get; private set; }
    /// <summary>La bête en chair, quand il est assez près ; nulle : un simple point sur la planète.</summary>
    public Sauvage Bete { get; private set; } public Humeur Etat { get; private set; }
    /// <summary>Où il est, direction sur la planète ; et le cœur de son territoire.</summary>
    public Vector3 Dir { get; private set; } public Vector3 Centre { get; internal set; } public IReadOnlyList<Vector3> Circuit => _circuit;
    /// <summary>Ce que son approche ôte aux bruits du vivant, de 0 à 1.</summary>
    public float Silence { get; private set; }
    /// <summary>Tenu à l'écart (essais qui portent sur autre chose).</summary>
    public bool Ecarte;
    /// <summary>Essais : avertissements donnés, abandons, cris lointains, et raison du dernier abandon.</summary>
    public int Avertis { get; private set; } public int Abandons { get; private set; } public int Cris { get; private set; } public string Raison { get; private set; } = "";
    public Signes Signes { get; private set; }

    public const float Territoire = 330f, Presence = 150f; const float Tic = 0.23f, Preavis = 3.2f;
    Monde _m; Globe _g; Joueur _j; Sauvages _v; Nid _repaire; readonly List<Vector3> _circuit = new(); int _etape; readonly Random _r = new(); Son.Voix _voix;
    float _t, _tCri = 25f, _tNaissance, _perdu, _eau, _haut, _bruit, _fige, _progres, _procheD, _averti = -99f, _frappe = -999f, _temps, _ombre, _ignore; Vector3 _vu, _temoin; bool _enrage, _gemi;
    readonly HashSet<Sauvage> _restes = new(), _voles = new();
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);
    int _tirage;
    bool Mort => (Acquis & Fait.Vaincu) != 0;

    // ---------- Tirage ----------

    /// <summary>Tire le grand prédateur de cette planète ; nul si elle n'a pas de terre où le loger, ou si la lignée l'a déjà abattu.</summary>
    public static Seigneur Cree(Sauvages v, Monde m)
    {
        if (OS.GetCmdlineUserArgs().Contains("--sans-seigneur")) return null;   // comparaisons
        var s = new Seigneur { Name = "Seigneur", _m = m, _g = m.Globe, _j = m.Joueur, _v = v }; var p = m.Globe.P.Param; var carnet = new Carnet(p).F;
        s.Acquis = (Fait)(Session.Lignee?.F.Seigneur ?? carnet.FaitSeigneur);
        if (!s.PoseTerritoire()) { s.Free(); return null; }
        Chrono.Marque("seigneur : territoire");
        v.AddChild(s); var pays = m.Globe.P.ZoneAt(s.Centre); ulong t0 = Sauvages.Depart(); bool connu = carnet.TirageSeigneur / 100 == Seigneurs.Version;
        var (plan, essai, defauts) = connu ? (Seigneurs.Tire(p.Graine, carnet.TirageSeigneur % 100, pays, p.Etrangete), carnet.TirageSeigneur % 100, new List<string>()) : Seigneurs.Retrouve(s, p, pays, p.Etrangete);
        Chrono.Marque("seigneur : jugement"); s._tirage = Seigneurs.Version * 100 + essai; var (nom, titre) = Seigneurs.Nomme(p.Graine, pays); plan.Name = nom; var st = Seigneurs.Chiffres(plan);
        s.Titre = titre;
        s.E = new Espece
        {
            Id = 90000, Unique = true, Nom = nom, Plan = plan, Stats = st, Regime = Regime.Carnivore, Humeur = World.Humeur.Predatrice, Pays = pays, Min = 1, Max = 1,
            Vie = 300f + 90f * plan.ScaleOf(Slots.Corps), Degats = Mathf.Max(85f, 2f * Combat.Degats(plan, st)),
        };
        s._repaire = new Nid { Id = 99990, Dir = s.Dir, E = s.E, Effectif = 0 };
        s.Signes = new Signes(m.Globe, s._circuit, s.Centre, p.Graine, st.Weight); s.Dir = s._circuit[0]; v.Tuee += s.Tuee;
        GD.Print($"[seigneur] {nom}, {titre} : tirage {essai}, {st.Weight:0} kg, {s.E.Vie:0} de vie, territoire à {s.Centre.AngleTo(m.Globe.Arrivee) * p.Rayon:0} m, {(connu ? "repris du carnet" : "jugé")} en {(Sauvages.Depart() - t0) / 1000} ms de calcul{(defauts.Count > 0 ? " ; " + string.Join(" ; ", defauts) : "")}");
        return s;
    }

    /// <summary>Un grand morceau de terre ferme, ni trop près de l'arrivée ni à l'autre bout du monde, et une ronde de douze étapes.</summary>
    bool PoseTerritoire()
    {
        var t = Memoire.Garde(_g.P.Param, "territoire", () => { ChercheTerritoire(); return new[] { Centre }.Concat(_circuit).Select(v => new[] { v.X, v.Y, v.Z }).ToArray(); });
        var l = t.Select(v => new Vector3(v[0], v[1], v[2])).ToList(); Centre = l[0]; _circuit.Clear(); _circuit.AddRange(l.Skip(1)); return _circuit.Count >= 4;
    }

    void ChercheTerritoire()
    {
        var p = _g.P; var r = new Random(p.Param.Graine * 47 + 3); var a0 = _g.Arrivee; var b = Planete.Base(a0); float mieux = -1;
        Vector3 Loin(Vector3 de, float angle, float l) { var q = Planete.Base(de); float t = l / p.Rayon; return (de * Mathf.Cos(t) + (q.X * Mathf.Cos(angle) + q.Z * Mathf.Sin(angle)) * Mathf.Sin(t)).Normalized(); }
        bool Sec(Vector3 d) => p.AltitudeNue(d) is > 0.8f and < 30f && p.Danger(d) >= 1f;
        var candidats = Enumerable.Range(0, 40).Select(_ => Loin(a0, (float)r.NextDouble() * Mathf.Tau, 520f + 380f * (float)r.NextDouble())).ToArray(); var secs = new int[candidats.Length];
        System.Threading.Tasks.Parallel.For(0, candidats.Length, i => { for (int k = 0; k < 32; k++) if (Sec(Loin(candidats[i], k * 2.4f, 40f + 7f * k))) secs[i]++; });
        for (int i = 0; i < candidats.Length; i++) { float note = secs[i] / 32f - 0.0002f * candidats[i].AngleTo(a0) * p.Rayon; if (note > mieux) { mieux = note; Centre = candidats[i]; } }
        for (int k = 0; k < 12; k++)
            for (int i = 0; i < 12; i++)
            {
                var d = Loin(Centre, (k + 0.6f * (float)r.NextDouble()) * Mathf.Tau / 12, 110f + 160f * (float)r.NextDouble());
                if (Sec(d) && !p.Lieux.Any(q => q.Dir.DistanceTo(d) * p.Rayon < q.Emprise + 10f)) { _circuit.Add(d); break; }
            }
    }

    // ---------- Horloge ----------

    float Arc(Vector3 a, Vector3 b) => a.AngleTo(b) * _g.P.Rayon;
    static float Plat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
    Vector3 Scene(Vector3 d) => _g.VersScene(d * (_g.P.Rayon + _g.P.Altitude(d)));
    /// <summary>Distance au joueur, en mètres sur le sol.</summary>
    public float Distance => Arc(Dir, _g.Ici(_j.GlobalPosition));

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("seigneur");
        if (E == null) return; float dt = (float)delta; _temps += dt; _ignore = Mathf.Max(0, _ignore - dt); if (_tirage > 0 && _m.Exploration?.Carnet is { } carnet) { carnet.F.TirageSeigneur = _tirage; _tirage = 0; } var ici = _g.Ici(_j.GlobalPosition);
        Signes.Suit(ici, dt); Signes.Foule(ici); Detache(dt); if (Signes.Croise(ici) is { } trace && !Mort) Devine(trace);
        if (Mort || Ecarte || !_v.Actives) { Silence = Mathf.MoveToward(Silence, 0, dt / 6f); Assombrit(0, dt); if (Ecarte && Bete != null) Rentre(); return; }
        if (Bete != null && (!Bete.Vivante || !_v.Betes.Contains(Bete))) { Bete.C.Walker.Dort = false; Bete = null; Etat = Humeur.Patrouille; _t = 60; }
        if (Bete == null) Erre(dt); else { Dir = _g.Ici(Bete.Pos); _repaire.Dir = Dir; }
        float d = Distance; if (Bete == null) Paraitre(d, dt);
        // Tout se tait autour de lui tant qu'il marche ; quand il charge, le silence n'a plus de sens.
        float tait = Etat is Humeur.Sommeil ? 0.35f : Etat is Humeur.Traque or Humeur.Avertit ? 0f : 1f - Mathf.SmoothStep(48f, 82f, d); Silence = Mathf.MoveToward(Silence, tait, dt / (tait > Silence ? 5f : 9f));
        Assombrit(Bete is { EnVol: true } && Plat(Bete.Pos, _j.GlobalPosition) < 15f ? 0.6f : 0f, dt);
        Appelle(d, dt); if (Bete != null) Montre(d);
    }

    /// <summary>Son ombre passe sur le joueur. Le visiteur, lui, garde la main sur la lumière.</summary>
    void Assombrit(float but, float dt)
    {
        if (_m.Visiteurs is { Ou: not Visiteurs.Phase.Loin } || _m.Ambiance == null) { _ombre = 0; return; } if (_ombre <= 0 && but <= 0) return;
        _ombre = Mathf.MoveToward(_ombre, but, dt / 0.8f); _m.Ambiance.Ombre = _ombre;
    }

    /// <summary>Un point sur la planète : il marche, mange hors de vue, dort, repart.</summary>
    void Erre(float dt)
    {
        _t -= dt; if (Etat is not (Humeur.Patrouille or Humeur.Sommeil)) { Etat = Humeur.Patrouille; _t = R(60, 120); }
        if (Etat == Humeur.Sommeil) { if (_t <= 0) { Etat = Humeur.Patrouille; _t = R(140, 260); } return; }
        var but = _circuit[_etape]; float a = Dir.AngleTo(but), pas = 2.6f * dt / _g.P.Rayon; if (a <= pas * 2) { _etape = (_etape + 1) % _circuit.Count; if (_t <= 0) { Etat = Humeur.Sommeil; _t = R(60, 110); } } else Dir = Dir.Slerp(but, pas / a).Normalized();
    }

    void Paraitre(float d, float dt)
    {
        if ((_tNaissance -= dt) > 0 || d > Presence || _m.Survie?.Mort == true) return; _tNaissance = 0.5f;
        // Il n'apparaît pas sous les yeux du joueur : trop près, on le recule sur son circuit.
        if (d < 55f) { var ici = _g.Ici(_j.GlobalPosition); int loin = Enumerable.Range(0, _circuit.Count).Where(i => Arc(_circuit[i], ici) is > 70f and < Presence).DefaultIfEmpty(-1).First(); if (loin < 0) return; Dir = _circuit[loin]; _etape = (loin + 1) % _circuit.Count; }
        if (_g.P.Altitude(Dir) < 0.3f) return; Prend(Scene(Dir));
    }

    /// <summary>Lui donne corps à cet endroit de la scène.</summary>
    public Sauvage Prend(Vector3 ou)
    {
        if (Mort || Bete != null) return Bete; _repaire.Dir = Dir = _g.Ici(ou); var s = Bete = _v.Nait(_repaire, ou);
        s.Rayon = Mathf.Clamp(s.C.BodyLength * 0.30f, 0.8f, 2.4f); s.Viande = 14; s.Faim = R(0.35f, 0.8f); s.Souffle = 1; s.T = 1; _fige = 0; _temoin = s.Pos; _enrage = false;
        if (Etat == Humeur.Sommeil) Couche(s, R(40, 80)); else Etat = Humeur.Patrouille; return s;
    }

    float _contour = 0.10f;
    /// <summary>Sous un ciel de nuit, le contre-jour souligne à peine son échine : on devine une masse, pas seulement deux yeux.</summary>
    void Detache(float dt)
    {
        if (Bete == null) { _contour = 0.10f; return; }
        float but = Mathf.Lerp(1.5f, 0.10f, Mathf.SmoothStep(1.2f, 1.6f, _m.Ambiance.Soleil.LightEnergy)); if (Mathf.Abs(but - _contour) < 0.004f) return;
        _contour = Mathf.MoveToward(_contour, but, dt * 0.8f); foreach (var m in Bete.C.Living?.Peintes ?? Array.Empty<ShaderMaterial>()) m.Regle("lisere", _contour);
    }

    void Rentre() { var s = Bete; Bete = null; s.C.Walker.Dort = false; _v.Enleve(s); Etat = Humeur.Patrouille; _t = 60; }

    // ---------- Présence ----------

    void Appelle(float d, float dt)
    {
        if (Etat is Humeur.Sommeil or Humeur.Repas or Humeur.Avertit or Humeur.Traque || (_tCri -= dt) > 0) return; _tCri = R(55, 120); if (d is > 620f or < 45f || Son.Sons.Moi == null) return;
        // Le son vient de sa direction ; au-delà de quatre-vingts mètres il ne fait que s'affaiblir.
        var de = Bete?.Pos ?? Scene(Dir); var vers = de - _j.GlobalPosition; vers.Y = 0; if (vers.LengthSquared() < 1) return; var ou = _j.GlobalPosition + vers.Normalized() * Mathf.Min(d, 80f) + Vector3.Up * 6f;
        _voix ??= new Son.Voix(E.Plan, E.Stats, E.Id); if (_voix.Crie(Son.Cri.Appel, ou, null, Mathf.Lerp(6f, -7f, Mathf.Clamp(d / 620f, 0, 1)))) Cris++;
        if (!_gemi && Etat != Humeur.Sommeil) { _gemi = true; Devine("Un cri, très loin. Tout se tait."); }
    }

    /// <summary>Un signe de plus : on finit par savoir qu'il y a quelqu'un.</summary>
    void Devine(string note) { _m.Hud.Note(note); Marque(Fait.Pressenti); }

    void Montre(float d)
    {
        if ((Acquis & Fait.Vu) != 0 || d > 42f || Etat == Humeur.Traque || !Visible(Bete)) return;
        var v = Bete.Pos - _j.GlobalPosition; if (Mathf.Abs(Mathf.AngleDifference(_m.Cam.Lacet + Mathf.Pi, Mathf.Atan2(v.X, v.Z))) > 0.7f) return;
        Marque(Fait.Vu); _m.Hud.Annonce("GRAND PRÉDATEUR", E.Nom, $"Les bêtes l’appellent {Titre}.");
    }

    void Marque(Fait f)
    {
        if ((Acquis & f) == f) return; Acquis |= f; if (Session.Lignee != null) Session.Lignee.F.Seigneur = (int)Acquis;
        if (_m.Exploration?.Carnet is { } c) { c.F.FaitSeigneur |= (int)f; if (f != Fait.Pressenti) c.F.Seigneur = $"{E.Nom}, {Titre}"; c.Enregistre(); }
    }

    /// <summary>Ligne du carnet, sous les lieux et les régions.</summary>
    public static string Bilan(Carnet.Fiche f)
    {
        var a = (Fait)f.FaitSeigneur; if (a == Fait.Rien) return ""; if (string.IsNullOrEmpty(f.Seigneur)) return "\n\nQuelque chose de grand chasse ici.";
        return $"\n\n{f.Seigneur}\n{((a & Fait.Vaincu) != 0 ? "abattu" : (a & Fait.Vole) != 0 ? "tu lui as volé une part" : "aperçu")}";
    }

    // ---------- Peur ----------

    /// <summary>Ce que décide une bête quand il est là. Vrai : elle n'a rien d'autre à décider.</summary>
    public bool Pense(Sauvage s, float dj, bool joueur)
    {
        if (Bete == null) return false; if (s == Bete) { Decide(s, dj, joueur); return true; }
        if (s.Marine || s.Pris) return false; if (!_v.Joignable(s, Bete)) return false; float d = Plat(s.Pos, Bete.Pos), peur = Etat switch { Humeur.Sommeil => 12f, Humeur.Repas => 20f, Humeur.Chasse => Bete.Vitesse > Bete.Marche * 1.4f ? 24f : 9.5f, _ => 29f };
        // Une alliée tient un peu mieux, tant que le joueur se bat.
        if (s.Allie) { if (d > peur * 0.45f || Bete.Joueur) return false; peur *= 0.45f; }
        if (s.Etat == World.Etat.Fuit && s.Bete == Bete && s.T > 0.4f) return true;
        if (d > peur) return false;
        s.Bete = Bete; s.Joueur = false; s.Proie = null; Va(s, World.Etat.Fuit, R(3f, 5f)); return true;
    }

    static void Va(Sauvage s, Etat e, float t) { s.Etat = e; s.T = t; }

    // ---------- Lui ----------

    void Decide(Sauvage s, float dj, bool joueur)
    {
        s.Craint = 0; bool pres = joueur && _m.Survie != null; _t -= Tic;
        if (s.Etat == World.Etat.Recule) { if (s.T > 0) return; if (s.Renonce) { Lache("la menace", s); return; } Charge(s); return; }
        if (s.Etat == World.Etat.Fuit) Va(s, World.Etat.Repos, 0);   // il ne fuit personne
        // Coup reçu : il sait d'où il vient.
        if (s.TBlesse < 0.5f && _frappe > _temps - 1f && Etat is not (Humeur.Traque or Humeur.Avertit)) { Reveille(s); _enrage = true; if (pres) { Avertit(s, 1.5f); return; } }
        switch (Etat)
        {
            case Humeur.Sommeil: Dort(s, dj, pres); return;
            case Humeur.Avertit:
                if (!pres) { Lache("hors d'atteinte", s); return; }
                // Venu du ciel : il se pose d'abord devant le joueur, puis se dresse.
                if (s.EnVol) { if ((_perdu += Tic) > 14f) { Lache("tu le distances", s); return; } _t = Mathf.Max(_t, 2.6f); var de = s.Pos - _j.GlobalPosition; de.Y = 0; s.But = _j.GlobalPosition + (de.LengthSquared() > 1 ? de.Normalized() : Vector3.Back) * 13f; s.Joueur = false; Va(s, World.Etat.Rentre, 3f); return; }
                if (_t > 0) { if (s.Etat != World.Etat.Menace) { s.Joueur = true; Va(s, World.Etat.Menace, _t + 1f); } return; }
                if (dj < 40f && (_enrage || dj < 24f || Voit(s, dj, true))) Charge(s); else Lache("tu as reculé", s);
                return;
            case Humeur.Traque: Poursuit(s, dj, pres); return;
        }
        if (pres && _ignore <= 0 && Voit(s, dj, false)) { bool affame = s.Faim > 0.3f && Etat != Humeur.Repas; if (dj < 13f || affame && dj < 34f) { Avertit(s, Preavis); return; } }
        if (s.Etat is World.Etat.Traque or World.Etat.Attaque)
        {
            // Sur les talons de sa proie, il ne lâche pas pour une seconde ; mais ce qui s'est glissé sous la roche est perdu pour lui.
            if (s.Bete is { Vivante: true } y && s.T <= 0 && s.Souffle > 0.25f && Plat(y.Pos, s.Pos) < 14f) s.T = 3f;
            if (s.Bete is { Vivante: true } && s.T > 0 && s.Souffle > 0.06f && Plat(s.Bete.Pos, s.Pos) < 70f && _v.Joignable(s, s.Bete)) { Etat = Humeur.Chasse; if (s.Souffle < 0.95f) s.Souffle += Tic * 0.055f; return; }   // plus de fond qu'aucune autre
            if (s.Bete is { Vivante: true }) _manquee = s.Bete; s.Souffle = Mathf.Min(s.Souffle, 0.4f); s.Faim = Mathf.Max(0, s.Faim - 0.05f); Flane(s); return;
        }
        if (s.Etat == World.Etat.Mange)
        {
            Etat = Humeur.Repas; if (s.Bete is { Vivante: false, Viande: > 0 } && s.T > 0) return;
            s.Faim = Mathf.Min(s.Faim, 0.2f);
        }
        if (Etat == Humeur.Repas) { Couche(s, R(50, 90)); return; }
        // Toute chair lui est bonne.
        if (s.Faim > 0.5f && s.Souffle > 0.85f && Proie(s) is { } b) { s.Bete = b; s.Joueur = false; Etat = Humeur.Chasse; Va(s, b.Vivante ? World.Etat.Traque : World.Etat.Mange, 16f + Plat(b.Pos, s.Pos) / Mathf.Max(1f, s.Marche)); return; }   // le temps de ramper jusqu'à elle
        if (Etat == Humeur.Chasse) Etat = Humeur.Patrouille;
        // Sa ronde ; coincé, il passe à l'étape suivante.
        _fige += Tic; if (Plat(s.Pos, _temoin) > 3f) { _temoin = s.Pos; _fige = 0; }
        if (Arc(Dir, _circuit[_etape]) < 7f || _fige > 7f) { _etape = (_etape + 1) % _circuit.Count; if (_fige <= 7f && R(0, 1) < 0.5f) { Va(s, World.Etat.Repos, R(3, 6)); _fige = 0; return; } _fige = 0; }
        if (s.Etat != World.Etat.Repos || s.T <= 0) Flane(s);
    }

    void Flane(Sauvage s) { s.Bete = null; s.Joueur = false; s.Proie = null; if (Etat != Humeur.Lache || _ignore <= 0) Etat = Humeur.Patrouille; s.But = Scene(_circuit[_etape]); Va(s, World.Etat.Rentre, 5f); }

    /// <summary>Celle qui vient de lui échapper : à distance égale, il en préfère une autre.</summary>
    Sauvage _manquee;
    Sauvage Proie(Sauvage s) => _v.Betes.Where(o => o != s && _v.Joignable(s, o) && Mathf.Abs(o.Pos.Y - s.Pos.Y) < 6f + 0.7f * Plat(o.Pos, s.Pos) && !o.Marine && !o.Pris && !o.Allie && (o.Vivante ? !o.EnVol : o.Viande > 0) && Plat(o.Pos, s.Pos) < 62f && Arc(_g.Ici(o.Pos), Centre) < Territoire).OrderBy(o => Plat(o.Pos, s.Pos) * (o.Vivante ? o == _manquee ? 1.8f : 1f : 0.7f)).FirstOrDefault();

    void Couche(Sauvage s, float t) { s.Bete = null; s.Joueur = false; Etat = Humeur.Sommeil; _t = t; _bruit = 0; Va(s, World.Etat.Repos, t); s.C.Walker.Dort = true; s.Vitesse = 0; }
    void Reveille(Sauvage s) { s.C.Walker.Dort = false; if (Etat == Humeur.Sommeil) Etat = Humeur.Patrouille; }

    /// <summary>Il dort : on peut passer au large, ou tout près en marchant doucement. Le bruit s'accumule.</summary>
    void Dort(Sauvage s, float dj, bool pres)
    {
        if (s.Etat != World.Etat.Repos) Va(s, World.Etat.Repos, 5f); s.C.Walker.Dort = true; s.Vie = Mathf.Min(E.Vie, s.Vie + E.Vie * 0.002f); float v = _j.VitesseSol;
        float gene = !pres || _m.Survie.Insensible && Ecarte ? 0 : v > 4.2f ? 1f - dj / 16f : v > 1.6f ? 0.6f * (1f - dj / 8f) : 0.12f * (1f - dj / 4f); _bruit = Mathf.Max(0, _bruit + (gene > 0 ? gene : -0.12f) * Tic * 1.4f);
        if (_bruit > 1f) { Reveille(s); if (pres && dj < 20f) Avertit(s, Preavis + 0.8f); return; }
        if (_t <= 0) { Reveille(s); _t = 200; Flane(s); }
    }

    /// <summary>Le voit-il ? Devant lui de loin, tout autour de près ; une bête lente se remarque moins ; rochers et troncs cachent.</summary>
    bool Voit(Sauvage s, float dj, bool alerte)
    {
        float v = _j.VitesseSol, loin = alerte ? 46f : v > 4f ? 40f : v > 1f ? 28f : 17f; if (dj > loin) return false; if (dj < 5f) return true;
        var d = _j.GlobalPosition - s.Pos; if (!alerte && dj > 9f && Mathf.Abs(Mathf.AngleDifference(s.Cap, Mathf.Atan2(d.X, d.Z))) > 1.75f) return false; return Visible(s);
    }

    /// <summary>Pour les essais : la vue est dégagée entre lui et le joueur.</summary>
    internal bool Degage => Bete is { } s && Visible(s);
    /// <summary>Pour les essais : son humeur, et ce qui s'interpose entre lui et le joueur.</summary>
    internal string Regard()
    {
        if (Bete is not { } s) return "absent"; var o = s.Pos + Vector3.Up * Mathf.Max(1.2f, s.C.TopHeight * 0.85f); var a = _j.GlobalPosition + Vector3.Up * Mathf.Max(0.4f, _j.HauteurCorps); using var q = PhysicsRayQueryParameters3D.Create(o, a, 1); q.Exclude = new() { _j.GetRid() };
        using var hit = s.C.GetWorld3D().DirectSpaceState.IntersectRay(q); string gene = hit.Count == 0 ? "rien" : $"{((Node)hit["collider"].AsGodotObject()).GetPath()} à {hit["position"].AsVector3().DistanceTo(o):0.0} m";
        return $"{Etat}/{s.Etat}, à {Distance:0.0} m (hauteur {s.Pos.Y - _j.GlobalPosition.Y:0.0}), ignore {_ignore:0}, faim {s.Faim:0.0}, tourné de {Mathf.RadToDeg(Mathf.Abs(Mathf.AngleDifference(s.Cap, Mathf.Atan2(a.X - o.X, a.Z - o.Z)))):0}°, entre eux : {gene}, nage {_j.Nage}, raison « {Raison} »";
    }

    /// <summary>Rien de solide entre ses yeux et le dos du joueur.</summary>
    bool Visible(Sauvage s)
    {
        var o = s.Pos + Vector3.Up * Mathf.Max(1.2f, s.C.TopHeight * 0.85f); var a = _j.GlobalPosition + Vector3.Up * Mathf.Max(0.4f, _j.HauteurCorps); using var q = PhysicsRayQueryParameters3D.Create(o, a, 1); q.Exclude = new() { _j.GetRid() };
        using var hit = s.C.GetWorld3D().DirectSpaceState.IntersectRay(q); return hit.Count == 0 || hit["position"].AsVector3().DistanceTo(a) < 0.8f;
    }

    /// <summary>Il se dresse, face au joueur, et le fait savoir : jamais de coup sans cela.</summary>
    void Avertit(Sauvage s, float duree)
    {
        Reveille(s); Etat = Humeur.Avertit; _t = duree; s.Bete = null; s.Proie = null; s.Joueur = true; Va(s, World.Etat.Menace, duree + 1f); s.TCoup = 0; Avertis++; _averti = _temps; _perdu = 0;
        _m.Hud.Note(_enrage ? $"{E.Nom} se retourne sur toi." : $"{E.Nom} t’a vue. Recule, ou cache-toi."); _m.Cam.Secoue(0.25f);
    }

    void Charge(Sauvage s) { Etat = Humeur.Traque; s.Joueur = true; s.Bete = null; s.Souffle = Mathf.Max(s.Souffle, 0.9f); s.TCoup = Mathf.Max(s.TCoup, 0.4f); Va(s, World.Etat.Traque, 40f); _t = 40f; _perdu = _eau = _haut = _progres = 0; _procheD = 99f; _averti = _temps; _vu = _g.Ici(_j.GlobalPosition); }

    void Poursuit(Sauvage s, float dj, bool pres)
    {
        if (_m.Survie?.Mort == true) { Lache("repu", s); s.Faim = 0.1f; return; }
        if (!pres || _j.Nage) { _eau += Tic; if (_eau > 1.6f) { Lache("l'eau", s); return; } } else _eau = 0;
        if (Voit(s, dj, true)) { _perdu = 0; _vu = _g.Ici(_j.GlobalPosition); } else if ((_perdu += Tic) > 4.5f) { Lache("tu t'es cachée", s); return; }
        // Perché au-dessus de lui, ou hors de portée d'un passage qu'il ne prend pas : il tourne un moment, puis s'en va.
        if (_j.GlobalPosition.Y - s.Pos.Y > 2.6f && dj < 16f && !(s.Ailee && _j.EnVol)) { if ((_haut += Tic) > 4f) { Lache("la hauteur", s); return; } } else _haut = Mathf.Max(0, _haut - Tic);
        if (dj < _procheD - 1f || dj < 5f) { _procheD = dj; _progres = 0; } else if ((_progres += Tic) > 9f) { Lache("tu le distances", s); return; }
        if (s.Souffle < 0.06f || _t <= 0) { Lache("le souffle", s); return; } if (Arc(Dir, Centre) > Territoire) { Lache("la fin de ses terres", s); return; }
        s.Joueur = true; s.Bete = null; if (s.Etat is not (World.Etat.Traque or World.Etat.Attaque)) Va(s, World.Etat.Traque, 30f);
    }

    void Lache(string raison, Sauvage s)
    {
        Raison = raison; Abandons++; _enrage = false; _ignore = raison == "la menace" ? 60f : 28f; Etat = Humeur.Lache; s.Joueur = false; s.Bete = null; s.Renonce = false; s.Souffle = Mathf.Min(s.Souffle, 0.5f); s.Faim = Mathf.Max(0.1f, s.Faim - 0.1f);
        // Il repart du côté opposé.
        var ici = _g.Ici(_j.GlobalPosition); _etape = Enumerable.Range(0, _circuit.Count).OrderByDescending(i => Mathf.Min(140f, Arc(_circuit[i], ici)) - 0.5f * Arc(_circuit[i], Dir)).First(); _fige = 0; _temoin = s.Pos; s.But = Scene(_circuit[_etape]); Va(s, World.Etat.Rentre, 20f);
        if (_m.Survie?.Mort != true) _m.Hud.Note(raison switch { "l'eau" => $"{E.Nom} s’arrête au bord de l’eau.", "tu t'es cachée" => $"{E.Nom} a perdu ta trace.", "la menace" => $"{E.Nom} hésite, puis se détourne.", _ => $"{E.Nom} abandonne." });
    }

    // ---------- Coups ----------

    /// <summary>Dégâts qu'il porte au joueur : un tiers d'une vie environ, trois ou quatre coups pour tuer, et rien sans avertissement. Nul : ce n'est pas lui.</summary>
    public float? Retient(Sauvage s)
    {
        if (s != Bete) return null; if (_averti < _temps - 60f) return 0f; s.TCoup += 0.9f; return R(0.27f, 0.36f) * (_m.Survie?.VieMax ?? 100f);
    }

    /// <summary>Il est frappé : sur un dormeur, le coup vaut trois fois plus.</summary>
    public float Touche(Sauvage s, bool joueur)
    {
        if (s != Bete) return 1f; if (joueur) _frappe = _temps; bool surpris = Etat == Humeur.Sommeil; if (surpris && joueur) _m.Hud.Note($"Tu frappes {E.Nom} dans son sommeil."); return surpris ? 3f : 1f;
    }

    /// <summary>Le joueur menace : une petite bête l'irrite, une grande le fait douter, une chose vraiment effrayante le renvoie. Vrai si c'est lui.</summary>
    public bool Defie(Sauvage s, float moi, float portee, Emoi r)
    {
        if (s != Bete) return false; float d = Plat(s.Pos, _j.GlobalPosition); if (!s.Vivante || Etat == Humeur.Sommeil && d > 8f || d > portee * 1.3f) return true;
        float force = Force(moi) / (1f + 0.3f * s.Blase) * Mathf.Lerp(1.1f, 0.85f, Mathf.Clamp(d / portee, 0, 1)) * (0.6f + 0.4f * s.Vie / E.Vie > 0.75f ? 1f : 1.3f); s.Blase = Mathf.Min(4f, s.Blase + 1f); r.Devant = s; Reveille(s);
        if (force > 0.75f) { s.Joueur = true; s.Bete = null; s.Renonce = true; Va(s, World.Etat.Recule, 2f); r.Renoncent++; }
        else if (force > 0.42f && Etat is Humeur.Traque or Humeur.Avertit) { s.Joueur = true; s.Renonce = false; Va(s, World.Etat.Recule, R(2f, 3f)); r.Reculent++; }
        else { r.Ripostent++; if (Etat is not (Humeur.Traque or Humeur.Avertit)) Avertit(s, Preavis * 0.7f); }
        return true;
    }

    /// <summary>L'effroi du joueur rapporté au sien, à sa vraie masse.</summary>
    public float Force(float moi) => Bete == null ? 0 : moi / (Intimidation.Effroi(Bete.C, Bete.Vie / E.Vie) * Mathf.Pow(Mathf.Max(1f, E.Poids / Mathf.Max(1f, Bete.C.Stats.Weight)), 0.55f));

    // ---------- Récompense ----------

    void Tuee(Sauvage s, bool parJoueur)
    {
        if (s == Bete)
        {
            if (parJoueur || _frappe > _temps - 90f)
            {
                Marque(Fait.Vu | Fait.Vaincu); _m.Aventure?.Trophee(E.Adn, $"{E.Nom} est tombé", E.Plan, 3); if (_m.Aventure == null) _m.Hud.Note($"{E.Nom} est tombé");
                _m.Hud.Annonce("GRAND PRÉDATEUR ABATTU", E.Nom, $"{char.ToUpper(Titre[0])}{Titre[1..]} ne chassera plus. Les bêtes ne le savent pas encore.");
            }
            s.C.Walker.Dort = false; Signes.Eteint(); return;
        }
        if (!parJoueur && Bete is { Vivante: true } && Bete.Bete == s) { _restes.RemoveWhere(o => !_v.Betes.Contains(o)); _restes.Add(s); s.Viande = Mathf.Max(s.Viande, 6); Etat = Humeur.Repas; Bete.T = 40f; }
    }

    /// <summary>Le joueur arrache une bouchée d'une carcasse : la sienne, c'est un exploit.</summary>
    public void Vole(Sauvage carcasse)
    {
        if (Bete is not { Vivante: true } || !_restes.Contains(carcasse) || !_voles.Add(carcasse)) return;
        bool neuf = (Acquis & Fait.Vole) == 0; Marque(Fait.Vole); _m.Aventure?.Trophee(neuf ? 40 : 15, $"volé à {E.Nom}", E.Plan, neuf ? 1 : 0); if (_m.Aventure == null) _m.Hud.Note($"Tu as volé {E.Nom}");
        float d = Plat(Bete.Pos, _j.GlobalPosition); if (Etat is not (Humeur.Sommeil or Humeur.Traque or Humeur.Avertit) && d < 30f && Visible(Bete)) { _ignore = 0; Avertit(Bete, Preavis); }
    }

    /// <summary>Essais : force l'humeur.</summary>
    internal void Essaie(Humeur h, float t = 60f) { if (Bete is not { } s) return; _ignore = 0; Reveille(s); if (h == Humeur.Sommeil) Couche(s, t); else { Etat = h; _t = t; s.Bete = null; s.Joueur = false; Va(s, World.Etat.Repos, 0); } }
    /// <summary>Essais : il remarque le joueur, où qu'il soit.</summary>
    internal void Remarque() { if (Bete is { } s && Etat != Humeur.Avertit) { _ignore = 0; Avertit(s, Preavis); } }
    internal void Oublie() => _ignore = 5f;
    internal void AuCri() => _tCri = 0;
    /// <summary>Essais et captures : il passe à cet endroit de sa ronde.</summary>
    internal void Place(Vector3 d) { if (Bete == null) Dir = d; }

    public override void _ExitTree() { if (_v != null) _v.Tuee -= Tuee; }
}

public partial class Sauvages { /// <summary>Le grand prédateur de la planète ; nul si elle n'en a pas.</summary>
    public Seigneur Maitre { get; private set; } }
