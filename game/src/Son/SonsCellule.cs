using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Cellule;

namespace Chimere.Son;

/// <summary>
/// La phase cellule, entendue de l'intérieur : sourd, collé à l'oreille. N'écrit rien dans le jeu : lit l'écosystème à chaque image
/// et écoute ses événements. Plus la cellule grandit, plus l'oreille s'ouvre.
/// </summary>
public partial class SonsCellule : Node
{
    readonly PhaseCellule _m; readonly Random _r = new(); Ecosysteme E => _m.Eco;
    AudioStreamPlayer _fond, _rive; AudioStreamPlayer3D _masse;
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    /// <summary>Ce qu'on savait d'une bête à l'image d'avant.</summary>
    class Vu { public float Phase, Elan, Morsure; public Vector2 Pos; public float R; public Bouchee Avale; public bool Geante; public int Passe; }
    readonly Dictionary<Organisme, Vu> _vus = new(); int _passe;

    Organisme _j; bool _enkyste; int _mordues, _poses, _suceuses; float _subis, _temps, _adn, _tCoup, _tSuce, _tLoin = 8, _tGeant, _tRuee, _tNage, _immerge = 0.8f, _ecran, _tPerle, _tMange, _tGorge; Nuage _nuage;

    public SonsCellule(PhaseCellule m) { _m = m; Name = "SonsCellule"; }

    public override void _Ready()
    {
        ProcessPriority = 50;
        AudioStreamPlayer Nappe(string nom) { var n = new AudioStreamPlayer { Stream = Sons.Boucle("ambiance/" + nom), Bus = Sons.Ambiance, VolumeDb = -60 }; AddChild(n); return n; }
        _fond = Nappe("cellule"); _rive = Nappe("ressac"); _rive.Bus = Sons.Air;
        AddChild(_masse = new AudioStreamPlayer3D { Stream = Sons.Boucle("ambiance/geante"), Bus = Sons.Ambiance, VolumeDb = -60, UnitSize = 60, PanningStrength = 0.7f });
        E.PalierAtteint += _ => Corps("palier"); E.JoueurMort += _ => { Corps("mort"); _tCoup = 1; }; E.Termine += () => Corps("passage");
        E.Secoue += f => { if (_tCoup <= 0 && E.Vivant) { _tCoup = 0.12f; Corps("subit", Mathf.Lerp(-7, 1, f), Mathf.Lerp(1.12f, 0.9f, f)); } };
    }

    public override void _ExitTree()
    {
        foreach (var n in new[] { _fond, _rive }) { n.Stop(); n.Stream = null; } _masse.Stop(); _masse.Stream = null;
        if (Sons.Moi is { } s) { s.Immerge(0); if (OS.GetCmdlineUserArgs().Any(a => a is "--essai" or "--pilote")) GD.Print("[son] cellule : " + string.Join(", ", s.Compte.Where(x => x.Key.StartsWith("cellule/")).OrderByDescending(x => x.Value).Select(x => $"{x.Key[8..]} {x.Value}"))); }
    }

    /// <summary>Un bruit de notre propre corps : sans lieu, partout.</summary>
    static void Corps(string nom, float db = 0, float ton = 1) => Sons.Moi?.Plat("cellule/" + nom, db, ton, Sons.Betes, 0.05f);
    /// <summary>Un bruit venu d'une autre, à sa place dans l'eau. Les grandes sont plus graves.</summary>
    void Autre(string nom, Vector2 p, float r, float db, int poids) => Sons.Moi?.Joue("cellule/" + nom, new Vector3(p.X, p.Y, 0), db - 0.55f * Ecart(p), Grave(r / Rj), 60f, poids);
    float Rj => E.Joueur?.R ?? 1; float Ecart(Vector2 p) => (p - (E.Joueur?.Pos ?? E.CentrePassage)).Length();
    static float Grave(float r) => Mathf.Clamp(Mathf.Pow(Mathf.Max(r, 0.05f), -0.30f), 0.6f, 1.6f);

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, 0.1f); if (Sons.Moi == null || E == null || dt <= 0) return;
        bool organites = _m.Ui.EnChoix, marche = E.Temps != _temps; Nappes(dt, organites);
        if (organites != _enkyste) { _enkyste = organites; if (organites) { Corps("enkyste"); _poses = E.Plan.Poses.Count; } else Corps("perd", -5, 0.85f); }
        if (organites) { int n = E.Plan.Poses.Count; if (n > _poses) Corps("mue"); else if (n < _poses) Corps("perd"); _poses = n; }
        // Partie recommencée : on reprend tout en route, sans rien annoncer.
        if (E.Temps < _temps) { _vus.Clear(); _j = null; _subis = 0; _nuage = null; }
        if (!marche) return; _temps = E.Temps;
        _tCoup -= dt; _tSuce -= dt; _tLoin -= dt; _tGeant -= dt; _tRuee -= dt; _tNage -= dt; _tPerle -= dt; _tMange -= dt; _tGorge -= dt;
        Joueur(); Voisines();
        if (_tLoin <= 0) { _tLoin = R(12, 38) * Mathf.Lerp(1, 0.6f, E.P.Obscurite); var c = E.Joueur?.Pos ?? E.CentrePassage; Sons.Moi.Joue("cellule/ailleurs", new Vector3(c.X + R(-30, 30), c.Y + R(-14, 14), -12), R(-6, 0), R(0.8f, 1.15f), 60f, 1); }
    }

    void Joueur()
    {
        var j = E.Joueur; if (!E.Vivant) { _j = null; return; }
        if (j != _j) { if (E.Morts > 0 && E.Temps > 1) Corps("division"); _j = j; _mordues = E.Mordues; _adn = E.Adn; _suceuses = 0; _vus.Remove(j); }
        bool neuve = !_vus.TryGetValue(j, out var v); v ??= _vus[j] = new Vu(); if (neuve) Retient(j, v);
        if (j.Elan > v.Elan + 0.1f) Corps("elan", -1, Grave(j.R));
        // Un battement de flagelle par tour de phase, à peine audible tant qu'on ne force pas.
        if (Tour(j.Phase, v.Phase) && j.Effort > 0.12f && _tNage <= 0) { _tNage = 0.16f; Corps("nage", Mathf.Lerp(-10, 0, Mathf.Min(1, j.Effort)), Grave(j.R) * Mathf.Lerp(0.88f, 1.1f, Mathf.Min(1, j.Effort))); }
        bool perle = E.Adn >= _adn + 1 && _tPerle <= 0;
        if (Derniere(j) is { } b && b != v.Avale) { if (perle && b.Rayon < 0.2f) { Corps("perle"); _tPerle = 0.15f; } else if (_tGorge <= 0) { _tGorge = 0.3f; Corps("avale", Mathf.Lerp(-9, 0, Mathf.Clamp(b.Rayon / 0.42f, 0, 1)), Mathf.Lerp(1.4f, 0.82f, Mathf.Clamp(b.Rayon / 0.42f, 0, 1))); } }
        else if (j.Morsure > v.Morsure + 0.3f) Corps(E.Mordues > _mordues ? "mord" : "broute", E.Mordues > _mordues ? 0 : -3);
        else if (E.Mordues > _mordues) Corps("pique", -2);
        _mordues = E.Mordues; _adn = E.Adn;
        var nuage = E.Nuages.LastOrDefault(); if (nuage != null && nuage != _nuage) Corps("decharge"); _nuage = nuage;
        int k = E.Betes.Count(o => o.Hote == j); if (k > _suceuses) Corps("accroche"); _suceuses = k; if (k > 0 && _tSuce <= 0) { _tSuce = R(0.75f, 1.05f) / Mathf.Sqrt(k); Corps("succion", -1); }
        Retient(j, v);
    }

    void Voisines()
    {
        _passe++; var j = E.Joueur; if (j != null) { if (_vus.TryGetValue(j, out var vj)) vj.Passe = _passe; }
        foreach (var o in E.Betes)
        {
            if (o.EstJoueur) continue; bool neuve = !_vus.TryGetValue(o, out var v); if (neuve) { v = _vus[o] = new Vu(); Retient(o, v); } v.Passe = _passe;
            float d = Ecart(o.Pos) - o.R; if (E.EnPassage || d > 26) { Retient(o, v); v.Geante = d < 34 && v.Geante; continue; }
            bool grande = o.R > Rj * 1.3f && !o.Fond;
            if (!o.Fond && E.Vivant)
            {
                // Une chasseuse qui se jette sur nous s'entend avant d'arriver.
                if (o.Elan > v.Elan + 0.1f && o.E.Conduite == Conduite.Chasse && o.Cible == j && _tRuee <= 0) { _tRuee = 0.9f; Autre("ruee", o.Pos, o.R, 0, 4); }
                if (Derniere(o) is { } b && b != v.Avale) { if (d < 14 && _tMange <= 0) { _tMange = R(1.5f, 4); Autre("avale", o.Pos, o.R, -9, 1); } }
                else if (o.Morsure > v.Morsure + 0.3f && d < 14 && _tCoup <= 0 && _tMange <= 0) { _tMange = R(0.6f, 2); Autre(o.Plan.Regime == Regime.Algues ? "broute" : "mord", o.Pos, o.R, -8, 1); }
                if (grande && d < 15 && Tour(o.Phase, v.Phase)) Autre("nage", o.Pos, o.R, -5, 0);
            }
            // Une géante entre dans l'eau qu'on sent : une seule poussée, puis sa masse (voir Nappes).
            if (!v.Geante && o.R > Rj * 1.7f && d < (o.Fond ? 9 : 13)) { v.Geante = true; if (_tGeant <= 0) { _tGeant = R(9, 16); Autre("geant", o.Pos, o.R, o.Fond ? -7 : 0, 3); } } else if (d > 24) v.Geante = false;
            Retient(o, v);
        }
        // Celles qui ne sont plus là : mortes sous les coups, elles éclatent ; avalées ou parties trop loin, rien.
        foreach (var (o, v) in _vus.ToArray()) if (v.Passe != _passe) { _vus.Remove(o); if (!o.EstJoueur && o.Mort && o.Vie <= 0 && Ecart(v.Pos) < 18) Autre("creve", v.Pos, v.R, -2, 3); }
    }

    static Bouchee Derniere(Organisme o) => o.Avales.Count > 0 ? o.Avales[^1] : null;
    static bool Tour(float ici, float avant) => Mathf.FloorToInt(ici / Mathf.Tau) != Mathf.FloorToInt(avant / Mathf.Tau);
    static void Retient(Organisme o, Vu v) { v.Phase = o.Phase; v.Elan = Mathf.Max(0, o.Elan); v.Morsure = o.Morsure; v.Pos = o.Pos; v.R = o.R; v.Avale = Derniere(o) ?? v.Avale; }

    /// <summary>Le liquide, la masse des géantes, et au dernier palier la rive qui s'entend au travers.</summary>
    void Nappes(float dt, bool organites)
    {
        _ecran = Mathf.MoveToward(_ecran, _m.Ui.Ecran && !organites ? 1 : organites ? 0.6f : 0, dt * 1.5f);
        float ouvert = Mathf.Clamp((E.Palier + Mathf.Min(1, E.Croissance)) / 5f, 0, 1), vise = Mathf.Lerp(0.72f, 0.18f, ouvert) + 0.25f * (organites ? 1 : 0); if (!E.Vivant) vise = 1;
        _immerge = Mathf.MoveToward(_immerge, vise, dt * 0.5f); Sons.Moi.Immerge(_immerge);
        float masse = 0; Organisme grosse = null;
        if (E.Vivant && !E.Fini) foreach (var o in E.Betes) if (!o.EstJoueur && o.R > Rj * 1.25f) { float d = Mathf.Max(0, Ecart(o.Pos) - o.R - Rj), f = Mathf.Clamp(1 - d / 13f, 0, 1) * Mathf.Clamp((o.R / Rj - 1f) / 1.6f, 0.25f, 1) * (o.Fond ? 0.35f : 1); if (f > masse) { masse = f; grosse = o; } }
        if (grosse != null) _masse.GlobalPosition = new Vector3(grosse.Pos.X, grosse.Pos.Y, 0);
        if (grosse != null) _masse.PitchScale = Mathf.MoveToward(_masse.PitchScale, Mathf.Clamp(Grave(grosse.R / Rj), 0.65f, 1), dt * 0.5f);
        Dose(_fond, Mathf.Lerp(0.66f, 0.5f, ouvert) * (1 - 0.6f * _ecran), dt); Dose(_masse, masse * masse * (1 - _ecran), dt);
        Dose(_rive, E.Palier == 4 ? Mathf.Lerp(0.12f, 0.75f, E.Croissance) * (1 - 0.6f * _ecran) : 0, dt);
    }

    readonly Dictionary<Node, float> _forces = new();
    void Dose(Node n, float but, float dt)
    {
        float f = Mathf.MoveToward(_forces.GetValueOrDefault(n), but, dt / 1.8f); _forces[n] = f; float db = Mathf.LinearToDb(Mathf.Max(1e-3f, f));
        if (n is AudioStreamPlayer a) { a.VolumeDb = db; if (f > 0.005f && !a.Playing) a.Play(R(0, 20)); else if (f <= 0.005f && a.Playing) a.Stop(); }
        else if (n is AudioStreamPlayer3D b) { b.VolumeDb = db; if (f > 0.005f && !b.Playing) b.Play(R(0, 10)); else if (f <= 0.005f && b.Playing) b.Stop(); }
    }
}
