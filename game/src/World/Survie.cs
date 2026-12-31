using System;
using System.Collections.Generic;
using Godot;
using Chimere.Creatures;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Faim, soif, endurance, manger, boire, mort et réapparition (spec §7.2). Module facultatif : sans lui
/// (« --sans-survie »), le monde reste explorable.
/// </summary>
public partial class Survie : Node
{
    public float Vie, VieMax = 100f, Degats = 15f;
    public float Faim, Soif, Endurance;
    /// <summary>Le fond affleure presque : une bête de terre y touche du bout des pattes et se fatigue bien moins. Une rivière se passe, un lac profond se contourne.</summary>
    bool Guee => _j.ProfondeurEau < _j.HauteurCorps * 1.8f;
    /// <summary>Souffle (s) : sous l'eau pour qui respire l'air, à l'air libre pour qui a des branchies et pas de pattes.</summary>
    public float Souffle, SouffleMax = 20f;
    bool Etouffe => _j.Nage ? _j.Plonge && !(_j.Bete?.Branchies ?? false) : _j.Echouee && !(_j.SurRive && !_j.Bete.Branchies);
    public float FaimMax = 100f, SoifMax = 100f, EnduranceMax = 100f;
    /// <summary>Touche d'action maintenue.</summary>
    public bool Agit;
    /// <summary>Essais automatiques : ni faim, ni soif, ni fatigue.</summary>
    public bool Insensible;
    public bool Mort { get; private set; }
    public string Invite { get; private set; } = "";
    public string CauseMort { get; private set; } = "";
    /// <summary>Part de vie perdue, de 0 à 100 : l'écran s'en ressent.</summary>
    public float Plaies => VieMax > 0 ? 100f * Mathf.Clamp(1f - Vie / VieMax, 0, 1) : 0;

    /// <summary>Une atteinte du monde (lave, geyser, foudre), en centièmes de la vie : elle brûle et coupe le souffle.</summary>
    public void Blesse(float points, string cause)
    {
        if (Mort || Insensible) return;
        Vie -= points / 100f * VieMax; _tBlesse = 0; Endurance = Mathf.Max(0.02f, Endurance - points * 0.5f); Repose();
        if (Vie <= 0) { Vie = 0; Meurt(cause); }
    }

    Monde _m;
    Joueur _j;
    HashSet<string> _regime = new();
    /// <summary>Ce que cette bouche peut manger.</summary>
    public IReadOnlySet<string> Mangeables => _regime;
    float _resistance, _nage, _endu, _tCible;
    /// <summary>Le pays ne l'assoiffe pas plus qu'un autre.</summary>
    public bool Sobre => _sobre;
    bool _sobre, _capNage, _essouffle, _agitAvant, _aPris;
    readonly List<(PointRessource r, float retour)> _repousse = new();

    enum Genre { Rien, Refus, Eau, Herbe, Vase, Fixe, Bete, Carcasse }
    Genre _genre;
    PointRessource _fixe;
    Animal _bete;
    // Ce que la bouche est en train de saisir, et depuis quand.
    PointRessource _priseFixe; Animal _priseBete; float _tPrise;
    Animal _gibier;   // bête visée par l'attaque en cours
    Sauvage _ennemi, _carcasse, _priseCarcasse; float _tBlesse = 99f, _tAppel;
    Animal _tenue;    // proie que la gueule tient
    Animal _clouee; float _tClouee;   // tuée du pied : la gueule descend la ramasser

    readonly (string nom, Color col, ColorRect barre)[] _jauges = new (string, Color, ColorRect)[5];
    const float LargeurJauge = 190f;

    public void Prepare(Monde m)
    {
        _m = m; _j = m.Joueur;
        var s = _j.Bete?.Stats;
        if (s != null)
        {
            _regime = s.Diet; _resistance = s[StatKeys.Resistance]; _nage = s[StatKeys.Nage]; _endu = s[StatKeys.Endurance];
            _sobre = s.Has("sobre"); _capNage = s.Has("nage");
            SouffleMax = _j.Aquatique ? s.Has("fond") ? 150f : 75f : 14f + 4f * _nage + (_capNage ? 10f : 0f);
            SoifMax = 70f + s[StatKeys.ReserveEau] * 14f;
            EnduranceMax = 55f + _endu * 9f;
            _vieNue = Combat.Vie(s) * (Trait("Cuirassée") ? 1.15f : 1f); _degatsNus = Combat.Degats(_j.Bete.Blueprint, s) * (Trait("Venimeuse") ? 1.15f : 1f); Fortifie();
        }
        else _regime.Add("herbe");
        Remplit();
        _jauges[0] = ("Faim", new Color(0.82f, 0.42f, 0.24f), null);
        _jauges[1] = ("Soif", new Color(0.36f, 0.64f, 0.80f), null);
        _jauges[2] = ("Endurance", new Color(0.66f, 0.72f, 0.34f), null);
        _jauges[3] = ("Vie", new Color(0.80f, 0.26f, 0.22f), null);
        _jauges[4] = (_j.Aquatique && _j.Bete.Branchies ? "À sec" : "Souffle", new Color(0.62f, 0.82f, 0.86f), null);
        foreach (int i in _m.Sauvages != null ? new[] { 3, 0, 1, 2 } : new[] { 0, 1, 2 }) _jauges[i].barre = Jauge(_jauges[i].nom, _jauges[i].col);
        _jauges[4].barre = Jauge(_jauges[4].nom, _jauges[4].col); _ligneSouffle = _jauges[4].barre.GetParent().GetParent<Control>(); _ligneSouffle.Visible = false;
        m.Hud.Reapparaitre += Renait;
        if (_j.Bete != null) _j.Bete.Walker.StrikeLands += Porte;
    }

    float _vieNue, _degatsNus;
    /// <summary>L'âge de la lignée et l'ADN que la bête garde en elle font sa vie et sa force. À rappeler quand l'un ou l'autre change ; les plaies gardent leur part.</summary>
    public void Fortifie()
    {
        if (_vieNue <= 0) return; float f = _m.Globe != null && Session.Lignee is { } l ? l.Vigueur + l.Renfort(Session.Current) : 1f, part = VieMax > 0 ? Vie / VieMax : 1f; VieMax = _vieNue * f; Degats = _degatsNus * f; Vie = part * VieMax;
    }

    ColorRect Jauge(string nom, Color col)
    {
        var l = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeConstantOverride("separation", 12);
        var t = Hud.Texte(15, 1, new Color(0.95f, 0.93f, 0.88f));
        t.Text = nom; t.CustomMinimumSize = new Vector2(104, 0);
        l.AddChild(t);
        var fond = new ColorRect { Color = new Color(0.02f, 0.024f, 0.028f, 0.66f), CustomMinimumSize = new Vector2(LargeurJauge + 4, 9), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        var b = new ColorRect { Color = col, Position = new Vector2(2, 2), Size = new Vector2(LargeurJauge, 5), MouseFilter = Control.MouseFilterEnum.Ignore };
        fond.AddChild(b);
        l.AddChild(fond);
        _m.Hud.Jauges.AddChild(l);
        return b;
    }

    Control _ligneSouffle;
    void Remplit() { Souffle = SouffleMax; Faim = FaimMax * 0.85f; Soif = SoifMax * 0.85f; Endurance = EnduranceMax; Vie = VieMax; _tBlesse = 99f; _essouffle = false; }

    void Renait()
    {
        Mort = false; CauseMort = "";
        Remplit();
        _m.AuDepart();
        _j.Actif = true;
        _m.Hud.CacheMort();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    void Meurt(string cause)
    {
        Mort = true; CauseMort = cause; Lache(); Repose();
        _j.Actif = false; _m.Hud.Invite("");
        _m.Hud.MontreMort(_m.Aventure == null ? cause : $"{cause} {_m.Aventure.Meurt()}".TrimEnd());
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("survie");
        float dt = (float)delta;
        for (int i = _repousse.Count - 1; i >= 0; i--)
        {
            var (r, t) = _repousse[i];
            if (!GodotObject.IsInstanceValid(r.Noeud)) _repousse.RemoveAt(i);
            else if (t - dt <= 0) { r.Noeud.Visible = true; _repousse.RemoveAt(i); }
            else _repousse[i] = (r, t - dt);
        }
        if (Mort) return;
        if (Insensible) { Faim = FaimMax; Soif = SoifMax; Endurance = EnduranceMax; Vie = VieMax; }
        // Les plaies se referment, plus vite le ventre plein et loin des coups.
        _tBlesse += dt; _tAppel -= dt; SuitMenace(dt); if (_tBlesse > 5f && Faim > FaimMax * 0.2f) Vie = Mathf.Min(VieMax, Vie + VieMax * (Faim > FaimMax * 0.6f ? 0.022f : 0.011f) * dt);

        var p = _j.GlobalPosition;
        var zone = _m.Sol.ZoneAt(p.X, p.Z);
        var pays = Biomes.De(zone);
        bool effort = _j.EnSprint && _j.VitesseSol > 1f;
        Faim -= dt * 100f / Rythme.FaimVide * (effort ? Rythme.FaimEffort : 1f) * (pays?.Faim ?? 1f) * (Trait("Solaire") ? 0.8f : 1f) / (1f + 0.07f * _resistance);
        Soif -= dt * 100f / Rythme.SoifVide * (effort ? Rythme.SoifEffort : 1f) * (_sobre ? 1f : pays?.Soif ?? 1f) * (_m.Ambiance?.Meteo?.Soif ?? 1f);

        if (_j.Aquatique && _j.Nage) Soif = SoifMax;
        // Souffle : à bout, la vie s'en va vite.
        Souffle = Mathf.Clamp(Souffle + (Etouffe ? -dt * (_j.Echouee && !_j.Rampe ? 2f : 1f) : dt * SouffleMax * 0.35f), 0, SouffleMax);
        if (Souffle <= 0 && !Insensible) { Vie -= VieMax * 0.09f * dt; _tBlesse = 0; if (Vie <= 0) { Meurt(_j.Echouee ? "Échouée, séchée au soleil." : "Noyée."); return; } }

        // Endurance.
        SuitNage(p, zone == Zone.Mer, dt);
        bool faible = Faim < FaimMax * 0.25f || Soif < SoifMax * 0.25f;
        float gain = (_j.VitesseSol < 0.3f ? 15f : 8f) * (1f + 0.05f * _endu) * (faible ? 0.4f : 1f) * (pays?.Repos ?? 1f);
        if (_j.EnGrimpe) gain = -9f;
        else if (_j.EnVol) gain = _j.Bat ? -7.5f / Mathf.Clamp(_j.Aisance, 0.6f, 1.6f) / (1f + 0.04f * _endu) : 3f;
        else if (_j.Nage && _j.Flotte && !_j.Plonge) gain = effort ? -3f : _j.VitesseSol < 0.3f ? 8f : 3f;   // portée par l'eau, elle s'y repose
        else if (_j.Nage) gain = (_j.Aquatique ? effort ? -3f : 7f : _capNage ? -0.5f : (Guee ? -2f : -4.2f) / (1f + 0.22f * _nage)) * (effort ? 2f : 1f) * (zone == Zone.Mer ? 1.6f : 1f);
        else if (effort) gain = -8.5f;
        if (_repit > 0 && Peine) gain = Mathf.Max(gain, 0);
        Endurance = Mathf.Clamp(Endurance + gain * dt, 0, EnduranceMax);
        if (Endurance <= 0.01f) _essouffle = true;
        else if (Endurance > EnduranceMax * 0.22f) _essouffle = false;
        _j.PeutSprinter = !_essouffle;
        _j.Forme = _essouffle && !_j.Nage ? 0.75f : 1f;

        if (Faim <= 0) { Meurt(zone == Zone.Neige ? "Morte de faim et de froid." : "Morte de faim."); return; }
        if (Soif <= 0) { Meurt(zone == Zone.Desert ? "Morte de soif dans le désert." : "Morte de soif."); return; }
        if (Endurance <= 0 && _j.Nage && !_j.Aquatique && !_j.IsOnFloor()) {   // on ne se noie pas là où l'on a pied
            Meurt(zone == Zone.Mer ? "Engloutie par la mer." : "Noyée, à bout de forces."); return; }

        _tCible -= dt;
        if (_tCible <= 0) { _tCible = 0.1f; Cherche(p, zone); }
        Action(dt);
    }

    /// <summary>Trait légué par la cellule : il ne joue que pendant une partie.</summary>
    public bool Trait(string nom) => _m.Globe != null && Session.Lignee?.A(nom) == true;

    /// <summary>Un coup reçu.</summary>
    public void Blesse(float degats, Sauvage par)
    {
        if (Mort) return;
        Vie -= degats; _tBlesse = 0; _m.Hud.Coup(Mathf.Clamp(degats / VieMax * 3.5f, 0.35f, 1f)); _m.Cam.Secoue(Mathf.Clamp(degats / 30f, 0.25f, 1f)); Repose();
        if (Insensible) { Vie = Mathf.Max(1, Vie); return; }
        if (Vie <= 0) { Vie = 0; Meurt(par == null ? "Morte de ses blessures." : $"Abattue par {par.E.Avec("un")}."); }
    }

    /// <summary>Le joueur vient d'appeler ; l'espèce touchée, ou rien.</summary>
    public event Action<Espece> Appel;

    /// <summary>Cri d'appel : gagne peu à peu la confiance des bêtes calmes alentour.</summary>
    public void Appelle()
    {
        if (Mort || _tAppel > 0 || _m.Sauvages == null || _j.Bete == null || _j.Bete.Walker.Striking) return;
        _tAppel = 1.5f; _j.Vacarme = 1f; _j.Bete.Walker.Chew(0.8f);
        var e = _m.Sauvages.Appelle(Trait("Clairvoyante") ? 20f : 13f, _j.VitesseSol < 0.4f ? 0.17f : 0.09f); Appel?.Invoke(e); if (e == null) return;
        float l = _m.Sauvages.Lien(e); if (l < 1f) _m.Hud.Note(l < 0.4f ? $"Le {e.Nom} t’écoute." : l < 0.75f ? $"Le {e.Nom} te répond." : $"Le {e.Nom} s’approche de toi.");
    }

    // ---------- Cible ----------

    static string Nom(string aliment) => aliment switch
    {
        "fruit" => "le fruit", "plante_coriace" => "la plante coriace", "proie" => "la proie", "poisson" => "le poisson", _ => "l’herbe",
    };

    void Cherche(Vector3 p, Zone zone)
    {
        _genre = Genre.Rien; _fixe = null; _bete = null; _carcasse = null;
        if (_tenue is { Tenue: true })
        {
            _genre = Genre.Bete; _bete = _tenue; Invite = $"E   manger {Nom(_tenue.Aliment)}";
            _m.Hud.Invite(Invite);
            return;
        }
        string refus = null; Animal chasse = null;
        float allonge = 0.8f + _j.Longueur * 0.55f, mieux = 99f;
        foreach (var r in _m.Sol.Ressources)
        {
            if (!r.Present) continue;
            float d = new Vector2(r.Position.X - p.X, r.Position.Z - p.Z).Length();
            if (d > allonge + (r.Aliment == "fruit" ? 0.5f : 0f) || d >= mieux) continue;
            if (!_regime.Contains(r.Aliment)) { refus ??= "Ta bouche ne peut pas manger ça"; continue; }
            if (r.Position.Y - p.Y > _j.Portee + 0.3f) { refus = $"Trop haut  ({r.Position.Y - p.Y:0.0} m, portée {_j.Portee:0.0} m)"; continue; }
            mieux = d; _genre = Genre.Fixe; _fixe = r;
        }
        if (_m.Faune != null)
            foreach (var a in _m.Faune.Betes)
            {
                if (a.Absent > 0) continue;
                float d = Ecart(a, p);
                if (a.Carcasse <= 0)
                {
                    // Vivante : il faut d'abord l'abattre.
                    if (d < Elan && _regime.Contains(a.Aliment)) chasse ??= a;
                    continue;
                }
                if (d > allonge + 0.35f || d >= mieux) continue;
                if (!_regime.Contains(a.Aliment)) { refus ??= "Ta bouche ne peut pas manger ça"; continue; }
                mieux = d; _genre = Genre.Bete; _bete = a;
            }
        if (_m.Sauvages != null)
            foreach (var s in _m.Sauvages.Betes)
            {
                if (s.Vivante || s.Viande <= 0) continue; float d = new Vector2(s.Pos.X - p.X, s.Pos.Z - p.Z).Length() - s.Rayon; if (d > allonge + 0.5f || d >= mieux) continue;
                if (!_regime.Contains("proie")) { refus ??= "Ta bouche ne peut pas manger ça"; continue; }
                mieux = d; _genre = Genre.Carcasse; _carcasse = s; _fixe = null; _bete = null;
            }
        // Eau : sous la bête ou juste devant elle.
        bool boire = false, sale = false;
        var av = new Vector3(Mathf.Sin(_j.Cap), 0, Mathf.Cos(_j.Cap)) * (_j.Longueur * 0.55f + 0.3f);
        foreach (var q in new[] { p, p + av })
            if (_m.Sol.HeightAt(q.X, q.Z, p.Y + 0.4f) < _m.Sol.Eau(q.X, q.Z) - 0.05f) { if (_m.Sol.EauDouce(q.X, q.Z)) boire = true; else sale = true; }
        bool herbe = Biomes.De(zone)?.Broute == true && _m.Sol.HeightAt(p.X, p.Z) > 0.2f && !_j.Nage && _m.Sol.Dedans(p + Vector3.Up * 0.3f) < 0.3f || HerbeMarine;

        if (_genre is Genre.Fixe or Genre.Bete) Invite = $"E   manger {Nom(_fixe?.Aliment ?? _bete.Aliment)}";
        else if (_genre == Genre.Carcasse) Invite = $"E   manger la carcasse  ({_carcasse.Viande} bouchée{(_carcasse.Viande > 1 ? "s" : "")})";
        else if (chasse != null) Invite = $"Clic   attaquer {Nom(chasse.Aliment)}";
        else if (boire && Soif < SoifMax * 0.97f) { _genre = Genre.Eau; Invite = "E   boire"; }
        else if (refus != null) { _genre = Genre.Refus; Invite = refus; }
        else if (Tamise(p + av)) { _genre = Genre.Vase; Invite = "E   filtrer la vase"; }
        else if (herbe && _regime.Contains("herbe") && Faim < FaimMax * 0.9f) { _genre = Genre.Herbe; Invite = _j.Nage ? "E   brouter l’herbe marine" : "E   brouter"; }
        else if (sale && !boire && Soif < SoifMax * 0.6f) { _genre = Genre.Refus; Invite = "Eau salée"; }
        else Invite = "";
        _m.Hud.Invite(Invite);
    }

    void Action(float dt)
    {
        bool front = Agit && !_agitAvant;
        _agitAvant = Agit; if (!Agit) _aPris = false;
        bool veut = Agit && !_aPris;   // touche tenue en arrivant : elle prend dès que c'est à portée, une chose par appui
        var w = _j.Bete?.Walker;
        if (w is { Striking: true })
        {
            Lache();
            if (_ennemi is { Vivante: true }) { var v = Flanc(_ennemi); w.Aim(v + Vector3.Up * _ennemi.C.StandHeight * 0.6f); _j.Vise = v; }
            if (_gibier is { Carcasse: <= 0, Absent: <= 0 }) { w.Aim(_gibier.Pos + new Vector3(0, 0.12f, 0)); _j.Vise = _gibier.Pos; }
            return;
        }
        if (_clouee != null && !front && Ramasse(dt, w)) return;
        _clouee = null;
        if (veut && _priseFixe == null && _priseBete == null && _priseCarcasse == null)
        {
            if (_genre == Genre.Carcasse && _carcasse.Viande > 0) { Repose(); _priseCarcasse = _carcasse; _tPrise = 0; }
            if (_genre == Genre.Fixe && _fixe.Present) { _priseFixe = _fixe; _tPrise = 0; }
            // La proie tenue est d'abord posée, puis mangée.
            else if (_genre == Genre.Bete && _bete.Carcasse > 0) { Repose(); _priseBete = _bete; _tPrise = 0; }
            _aPris = _priseFixe != null || _priseBete != null || _priseCarcasse != null;
        }
        if (_priseCarcasse != null) { Depece(dt, w); return; }
        if (_priseFixe != null || _priseBete != null) { Saisit(dt, w); return; }

        // Boire et brouter : tant que la touche est tenue, une fois la bouche en bas.
        if (!Agit || _j.VitesseSol > 0.6f || _genre == Genre.Fixe || _genre == Genre.Bete || _genre == Genre.Carcasse) return;
        bool boit = _genre == Genre.Eau, vase = _genre == Genre.Vase, broute = _genre == Genre.Herbe;
        w?.Reach(w.GrazePoint(boit || vase ? _m.Sol.Eau(_j.GlobalPosition.X, _j.GlobalPosition.Z) - (vase ? 0.03f : 0f) : null), boit ? MouthUse.Boire : vase ? MouthUse.Filtrer : broute ? MouthUse.Brouter : MouthUse.Flairer);
        _tBroute = _j.Plonge && broute ? _tBroute + dt : 0;
        if (w is { MouthThere: false } && _tBroute < 0.8f) return;
        if (_tBroute > 0) w?.Chew(0.4f);
        if (boit) Soif = Mathf.Min(SoifMax, Soif + 24f * dt);
        if (vase) { Bouchees += dt; Faim = Mathf.Min(FaimMax, Faim + 5f * dt); Soif = Mathf.Min(SoifMax, Soif + 2f * dt); }
        if (broute) Faim = Mathf.Min(FaimMax, Faim + 6f * dt);
    }

    /// <summary>Après un coup de patte, la gueule prend la proie sous le pied. Faux : elle y renonce (le joueur repart, ou c'est trop loin).</summary>
    bool Ramasse(float dt, ProceduralWalker w)
    {
        _tClouee -= dt; var a = _clouee;
        if (w == null || a.Carcasse <= 0 || a.Tenue || _j.VitesseSol > 1f || new Vector2(a.Pos.X - _j.GlobalPosition.X, a.Pos.Z - _j.GlobalPosition.Z).Length() > 0.8f + _j.Longueur) return false;
        w.Reach(a.Pos, MouthUse.Saisir);
        if (!w.MouthThere && _tClouee > 0 && w.Mouth.DistanceTo(a.Pos) > 0.16f) return true;
        if (w.Mouth.DistanceTo(a.Pos) > 1f) return false;
        _m.Faune.Prend(a); _tenue = a; w.Holding = true; _tCible = 0;
        return false;
    }

    /// <summary>La bête se tourne vers sa nourriture, y porte la bouche, la prend et la mâche.</summary>
    void Saisit(float dt, ProceduralWalker w)
    {
        _tPrise += dt;
        bool perdue = _priseFixe != null ? !_priseFixe.Present : _priseBete.Carcasse <= 0;
        if (perdue) { Lache(); return; }
        var at = _priseFixe?.Position ?? _priseBete.Pos;
        if (_j.Nage && _priseFixe != null || new Vector2(at.X - _j.GlobalPosition.X, at.Z - _j.GlobalPosition.Z).Length() > 1.8f + _j.Longueur) { Lache(); return; }
        _j.Vise = at; _j.Retenu = true;
        w?.Reach(at, MouthUse.Saisir);
        if (w is { MouthThere: false } && _tPrise < 1.3f) return;
        string aliment = _priseFixe?.Aliment ?? _priseBete.Aliment;
        if (_priseFixe != null)
        {
            _priseFixe.Noeud.Visible = false;
            _repousse.Add((_priseFixe, aliment == "fruit" ? 150f : 200f));
        }
        else _m.Faune.Mange(_priseBete);
        Nourrit(aliment);
        w?.Chew(1.5f);
        Lache(); _tCible = 0;
    }

    /// <summary>Point du corps d'une bête le plus proche du joueur.</summary>
    Vector3 Flanc(Sauvage s) { var d = _j.GlobalPosition - s.Pos; d.Y = 0; return s.Pos + d.Normalized() * Mathf.Min(s.Rayon * 0.7f, d.Length() * 0.5f); }

    /// <summary>Une bouchée de carcasse par appui ; touche tenue : la bête continue.</summary>
    void Depece(float dt, ProceduralWalker w)
    {
        _tPrise += dt; var c = _priseCarcasse; var at = Flanc(c) + Vector3.Up * 0.15f;
        if (c.Viande <= 0 || new Vector2(at.X - _j.GlobalPosition.X, at.Z - _j.GlobalPosition.Z).Length() > 1.8f + _j.Longueur) { Lache(); return; }
        _j.Vise = at; _j.Retenu = true; w?.Reach(at, MouthUse.Saisir);
        if (w is { MouthThere: false } && _tPrise < 1.3f) return;
        c.Viande--; if (c.Viande <= 0) c.Age = 0; Faim = Mathf.Min(FaimMax, Faim + 18f * (_regime.Contains("fruit") ? 0.7f : 1f)); Vie = Mathf.Min(VieMax, Vie + VieMax * 0.06f); w?.Chew(1.1f);
        Mange?.Invoke("carcasse", c.E); _m.Sauvages?.Maitre?.Vole(c); _tPrise = -0.7f; _tCible = 0;
        if (!Agit || c.Viande <= 0) Lache();
    }

    /// <summary>Un repas vient d'être pris (aliment, espèce dépecée ou rien).</summary>
    public event Action<string, Espece> Mange;

    /// <summary>Laisse tomber la proie tenue.</summary>
    void Repose()
    {
        if (_tenue != null) _m.Faune.Lache(_tenue);
        _tenue = null;
        if (_j.Bete != null) _j.Bete.Walker.Holding = false;
    }

    void Lache() { _priseFixe = null; _priseBete = null; _priseCarcasse = null; _j.Retenu = false; if (_j.Bete?.Walker.Striking != true) _j.Vise = null; }

    // ---------- Attaque ----------

    /// <summary>Distance à laquelle un assaut peut atteindre une bête, élan compris.</summary>
    public float Elan => Mathf.Clamp(_j.Course * 0.32f, 1.35f, 1.9f) + _j.Longueur * 0.55f;

    float _vifVol; bool _piqueDit;
    /// <summary>Ce qu'un coup porté en plein vol gagne : rien en planant, jusqu'à trois fois la force au bout d'un vrai piqué. Une bête ailée est légère : c'est sa vitesse qui tue.</summary>
    public float ForcePique => 1f + 2f * Bruit.Lisse(5.5f, 13f, _vifVol);
    void NoteVol() { if (_j.EnVol) _vifVol = Mathf.Max(_vifVol, new Vector2(_j.VitesseSol, _j.Velocity.Y).Length()); }

    /// <summary>Frappe la bête la plus proche devant soi, ou le vide.</summary>
    public bool Attaque()
    {
        if (Mort || _essouffle || _j.Bete == null || _j.Bete.Walker.Striking) return false;
        Lache(); Repose(); _gibier = null; _ennemi = null;
        float mieux = 99f;
        var p = _j.GlobalPosition;
        // En vol, le coup part de plus loin et de plus haut : la vitesse fait le reste du chemin avant l'impact.
        float allonge = _j.EnVol ? 0.30f * _j.VitesseSol : 0, dessous = _j.EnVol ? 2.4f + _j.HauteurCorps + 0.40f * Mathf.Max(0, -_j.Velocity.Y) : 0;
        if (_m.Faune != null)
            foreach (var a in _m.Faune.Betes)
            {
                if (a.Absent > 0 || a.Carcasse > 0) continue;
                var d = new Vector2(a.Pos.X - p.X, a.Pos.Z - p.Z);
                float ecart = Mathf.Abs(Mathf.AngleDifference(_j.Cap, Mathf.Atan2(d.X, d.Y)));
                if (Mathf.Max(d.Length(), Ecart(a, p)) > Elan + 0.2f + allonge || (ecart > 1.3f && d.Length() > 1.2f)) continue;
                float note = d.Length() + ecart * 0.8f;
                if (note < mieux) { mieux = note; _gibier = a; }
            }
        if (_m.Sauvages?.Devant(Elan + 0.3f + allonge, 1.3f, dessous) is { Allie: false } s && s.Pos.DistanceTo(p) - s.Rayon < mieux) { _ennemi = s; _gibier = null; }
        if (!_j.Frappe(_ennemi != null ? Flanc(_ennemi) : _gibier?.Pos)) return false; _vifVol = 0; NoteVol();
        if (_gibier != null) _gibier.Fige = 0.42f;   // sursaut : la proie se tasse avant de détaler
        Endurance = Mathf.Max(0.02f, Endurance - 6f);
        return true;
    }

    /// <summary>Instant de l'impact : la bête visée est abattue si la gueule, les cornes ou les griffes l'atteignent.</summary>
    void Porte()
    {
        if (_ennemi is { Vivante: true } e)
        {
            var q = Flanc(e); var g = _j.Bete.Walker.Mouth; _ennemi = null; NoteVol(); float force = ForcePique, large = 0.35f * (force - 1f);
            if (new Vector2(q.X - g.X, q.Z - g.Z).Length() < 0.95f + large || new Vector2(q.X - _j.GlobalPosition.X, q.Z - _j.GlobalPosition.Z).Length() < 0.5f + large + _j.Longueur * 0.5f) { _m.Sauvages.Blesse(e, Degats * force, null); _m.Cam.Secoue(0.22f * Mathf.Sqrt(force)); if (force > 1.5f) { _m.Sauvages.Assomme(e, 0.5f + 0.6f * force); if (!_piqueDit) { _piqueDit = true; _m.Hud.Note("Fauchée en plein piqué"); } } }
            _tCible = 0; return;
        }
        var a = _gibier; _gibier = null;
        if (a == null || a.Absent > 0 || a.Carcasse > 0) return;
        var p = _j.GlobalPosition; var m = _j.Bete.Walker.Mouth;
        float corps = new Vector2(a.Pos.X - p.X, a.Pos.Z - p.Z).Length(), gueule = new Vector2(a.Pos.X - m.X, a.Pos.Z - m.Z).Length();
        if (gueule > 0.8f && corps > 0.55f + _j.Longueur * 0.5f) return;
        if (_j.Plonge && Mathf.Abs(a.Pos.Y - m.Y) > 1.1f + _j.Longueur * 0.25f) return;
        var sens = a.Pos - p; sens.Y = 0;
        _m.Faune.Tue(a, sens.LengthSquared() > 0.01f ? sens.Normalized() : new Vector3(Mathf.Sin(_j.Cap), 0, Mathf.Cos(_j.Cap)));
        // Une mâchoire garde ce qu'elle a mordu ; cornes et griffes projettent.
        if (_j.Bete.Walker.Attack == AttackKind.Morsure && _regime.Contains(a.Aliment)) { _m.Faune.Prend(a); _tenue = a; _j.Bete.Walker.Holding = true; }
        else if (_j.Bete.Walker.Attack == AttackKind.Patte)
        {
            if (_j.Bete.Walker.Ecrase) a.Choc = Vector3.Down * 0.4f;   // clouée au sol, elle ne vole pas
            if (_regime.Contains(a.Aliment))
            {
                _clouee = a; _tClouee = 1.4f;
                // Une ruade projette droit devant (le corps lancé est déjà presque sur la proie), là où le bec touchera le sol une fois la bête arrêtée.
                if (!_j.Bete.Walker.Ecrase)
                {
                    var bec = _j.Bete.Walker.GrazePoint(null) - p; var av = _j.Avant with { Y = 0 }; float haut = a.Choc.Y;
                    float vol = (haut + Mathf.Sqrt(haut * haut + 22f * Mathf.Max(0f, a.Pos.Y - p.Y - bec.Y))) / 11f;
                    float loin = bec.Dot(av) + 0.15f + 0.05f * _j.VitesseSol - (a.Pos - p).Dot(av);
                    a.Choc = av * Mathf.Clamp(loin / vol, 0f, 5.5f) + Vector3.Up * haut;
                }
            }
        }
        _tCible = 0;
    }

    void Nourrit(string aliment)
    {
        // Une bouche d'omnivore tire moins des chairs qu'une vraie mâchoire (spec §4.4).
        float chair = _regime.Contains("fruit") ? 0.6f : 1f;
        (float f, float s) = aliment switch
        {
            "fruit" => (16f, 6f), "plante_coriace" => (24f, 9f), "proie" => (45f * chair, 4f), "poisson" => (32f * chair, 2f), _ => (5f, 0f),
        };
        Mange?.Invoke(aliment, null);
        Faim = Mathf.Min(FaimMax, Faim + f); Soif = Mathf.Min(SoifMax, Soif + s);
    }

    public override void _Process(double delta)
    {
        float[] v = { Faim / FaimMax, Soif / SoifMax, Endurance / EnduranceMax, Vie / VieMax, Souffle / SouffleMax };
        if (_ligneSouffle != null) _ligneSouffle.Visible = v[4] < 0.995f;
        for (int i = 0; i < 5; i++)
        {
            var (_, col, b) = _jauges[i]; if (b == null) continue;
            b.Size = new Vector2(LargeurJauge * Mathf.Clamp(v[i], 0, 1), 5);
            // Sous 25 %, la jauge palpite.
            float alerte = v[i] < 0.25f ? 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() * 0.006f) : 0f;
            b.Color = col.Lerp(new Color(0.78f, 0.20f, 0.13f), alerte * 0.85f);
        }
    }
}
