using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;
using Chimere.World;

namespace Chimere.Son;

/// <summary>
/// L'oreille posée sur le monde : suit le joueur et les bêtes sauvages, et donne une voix à ce qui leur arrive. N'écrit rien dans
/// le jeu : il lit les états et écoute les événements.
/// </summary>
public partial class SonsMonde : Node
{
    readonly Monde _m; readonly Random _r = new(); Bruiteur _moi; Joueur _j; SonsLieux _lieux;
    float _vie, _tPlainte, _tMenace, _tEcume; bool _mort, _frappait, _plongeait, _nageait, _echouait;
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    class Ecoute { public Bruiteur B; public Etat Etat; public float Vie, TCri, TBouche; public int Viande; public bool Vivante = true, Frappait, Vue; }
    readonly Dictionary<Sauvage, Ecoute> _betes = new(); readonly Dictionary<Creature, Bruiteur> _corps = new();
    // Cris à venir : réponses, qui n'arrivent jamais tout de suite.
    readonly List<(float t, Sauvage s, Cri c, float db)> _attente = new();

    // Coût de l'oreille : temps passé ici, par image.
    long _tics, _images;
    public SonsMonde(Monde m) { _m = m; Name = "SonsMonde"; }

    public override void _Ready()
    {
        _j = _m.Joueur; Sons.Moi?.Partition.Monde(true); ProcessPriority = 50; ProcessMode = ProcessModeEnum.Always; AddChild(_lieux = new SonsLieux(_m));
        if (_j.Bete != null)
        {
            _moi = new Bruiteur(_j.Bete, _m.Sol, 7) { Gain = -4f };
            _j.Bete.Walker.StrikeLands += Portee;
            _j.Bond += () => Sons.Moi?.Joue("corps/surface", _j.GlobalPosition, 2f, 1f, 8f, 4);
        }
        if (_m.Survie is { } s)
        {
            _vie = s.Vie;
            s.Mange += (quoi, e) => _moi?.Mache(quoi is "fruit" or "plante_coriace" ? "fruit" : quoi == "herbe" ? "herbe" : "chair");
            s.Appel += Appelle; s.SeDresse += () => { _moi?.Crie(Cri.Menace); _tMenace = 4f; };
        }
        if (_m.Exploration is { } x) x.Trouve += _ => { Sons.Moi?.Plat("interface/decouverte"); _tAdn = 1.6f; Sons.Moi?.Partition.Lieu(); };
        if (_m.Sauvages is { } sv) sv.Alliance += e => { foreach (var b in sv.Betes.Where(b => b.E == e && b.Vivante).Take(3)) _attente.Add((R(1.2f, 2.6f), b, Cri.Appel, -2f)); };
    }

    public override void _ExitTree()
    {
        // Bilan d'essai : ce qui a sonné, pour repérer un son muet ou une mitraille.
        if (Sons.Moi is { } s && OS.GetCmdlineUserArgs().Contains("--essai")) GD.Print($"[son] {s.Joues} joués, {s.Refuses} écartés, en {_duree:0} s de jeu ; " + string.Join(", ", s.Compte.OrderByDescending(x => x.Value).Take(40).Select(x => $"{x.Key} {x.Value}")) + $" ; {_tics * 1e6 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, _images):0} µs par image" + " ; musique : " + string.Join(", ", s.Partition.Evenements.Select(x => $"{x.G} {x.De:0}-{x.A:0} s")) + " ; nappes : " + string.Join(", ", _lieux.Entendues));
        _moi?.Detache(); foreach (var b in _corps.Values) b.Detache(); Sons.Moi?.Silence(); Sons.Moi?.Partition.Monde(false);
    }

    /// <summary>L'appel du joueur, puis la réponse des bêtes touchées : une alliée répond franchement, une inconnue à mi-voix.</summary>
    void Appelle(Espece e)
    {
        _moi?.Crie(Cri.Appel, -3f); if (e == null || _m.Sauvages == null) return; float t = R(0.9f, 1.5f);
        foreach (var b in _m.Sauvages.Betes.Where(b => b.Vivante && (b.E == e || b.Allie)).OrderBy(b => b.Pos.DistanceSquaredTo(_j.GlobalPosition)).Take(3)) { _attente.Add((t, b, Cri.Reponse, b.Allie ? 0f : Mathf.Lerp(-8f, -1f, Mathf.Clamp(_m.Sauvages.Lien(e), 0, 1)))); t += R(0.35f, 0.9f); }
    }

    /// <summary>Le coup du joueur arrive : sur une petite proie, on l'entend ; les bêtes sauvages, elles, crient d'elles-mêmes.</summary>
    void Portee()
    {
        var g = _j.Bete.Walker.Mouth; if (_m.Faune == null) return;
        foreach (var a in _m.Faune.Betes) if (a.Absent <= 0 && a.Carcasse > 73f && new Vector2(a.Pos.X - g.X, a.Pos.Z - g.Z).Length() < 1.6f) { Sons.Moi?.Joue("corps/morsure", a.Pos, -2f, 1.25f, 6f, 4); return; }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta; if (Sons.Moi == null || dt <= 0) return; _duree += dt; long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        Sons.Moi.Immerge(Mathf.MoveToward(_eau, _m.Cam.SousEau ? 1f : 0f, dt * 6f)); _eau = Mathf.MoveToward(_eau, _m.Cam.SousEau ? 1f : 0f, dt * 6f);
        _lieux.Suit(dt); if (GetTree().Paused) return;
        Lignee(dt); if ((_tHumeur -= dt) <= 0) { _tHumeur = 0.25f; Humeur(Sons.Moi.Partition); }
        Joueur(dt); Betes(dt);
        for (int i = _attente.Count - 1; i >= 0; i--)
        {
            var (t, s, c, db) = _attente[i]; if (t > dt) { _attente[i] = (t - dt, s, c, db); continue; }
            _attente.RemoveAt(i); if (_betes.TryGetValue(s, out var e) && s.Vivante) e.B.Crie(c, db);
        }
        _tics += System.Diagnostics.Stopwatch.GetTimestamp() - t0; _images++;
    }
    float _eau, _duree;

    float _tHumeur;
    /// <summary>Ce que la musique doit savoir : qui en veut à la bête, et s'il fait sombre. Le jour qui l'emporte est celui de la lumière réelle.</summary>
    void Humeur(Musique q)
    {
        float d = 0; if (_m.Sauvages is { } sv) foreach (var s in sv.Betes)
        {
            if (!s.Joueur || !s.Vivante || s.Etat is not (Etat.Menace or Etat.Traque or Etat.Attaque)) continue;
            float f = (s.Etat switch { Etat.Attaque => 0.85f, Etat.Traque => 0.62f, _ => 0.42f }) * Mathf.Clamp(1.35f - s.Pos.DistanceTo(_j.GlobalPosition) / 45f, 0, 1) * Mathf.Clamp(Mathf.Pow(s.E.Poids / Mathf.Max(1, _j.Bete?.Stats.Weight ?? 100), 0.25f), 0.6f, 1.2f); d = Mathf.Max(d, f) + 0.12f * Mathf.Min(d, f);
        }
        if (d > 0.3f && _m.Survie is { } v) d += 0.3f * (1 - v.Vie / v.VieMax); if (_mort) d = 0;
        q.Danger = Mathf.Clamp(d, 0, 1); q.Interdite = _lieux.Tait; q.Obscurite = Mathf.Clamp((2.1f - _m.Ambiance.Soleil.LightEnergy) / 1.3f + 0.25f * _m.Ambiance.Lourdeur, 0, 1);
    }

    int _adn = -1, _age; float _tAdn;
    /// <summary>L'ADN gagné et l'âge franchi, lus sur la lignée. Un gain qui suit une découverte attend qu'elle ait fini de parler.</summary>
    void Lignee(float dt)
    {
        if (_m.Aventure?.L is not { } l) return; if (_adn < 0) { _adn = l.Adn; _age = l.Age; } _tAdn -= dt;
        if (l.Age > _age) { _age = l.Age; _adn = l.Adn; _tAdn = 4f; Sons.Moi.Plat("interface/age"); }
        else if (l.Adn < _adn) _adn = l.Adn;
        else if (l.Adn > _adn && _tAdn <= 0) { Sons.Moi.Plat("interface/adn", Mathf.Clamp((l.Adn - _adn) * 0.4f - 3f, -3f, 2f)); _adn = l.Adn; _tAdn = 0.5f; }
    }

    void Joueur(float dt)
    {
        if (_moi == null) return; var sv = _m.Survie; var w = _j.Bete.Walker; _tPlainte -= dt; _tMenace -= dt;
        bool mort = sv?.Mort == true; _moi.Muet = mort;
        if (sv != null)
        {
            // Un vrai coup fait crier ; la faim et la soif rongent en silence.
            float perdu = _vie - sv.Vie; _vie = sv.Vie;
            if (mort && !_mort) { _moi.Crie(Cri.Mort); _moi.Tombe(); Sons.Moi.Partition.Mort(); }
            else if (!mort && perdu > sv.VieMax * 0.004f)
            {
                _brule += perdu; bool coup = perdu > sv.VieMax * 0.03f;
                if (coup || _brule > sv.VieMax * 0.08f) { _brule = 0; if (coup && _agresseur(out var kind)) _moi.Touchee(kind); else if (coup) Sons.Moi.Joue("corps/recu", _j.GlobalPosition + Vector3.Up * _j.HauteurCorps, 0, 1, 6, 4); if (_tPlainte <= 0) { _moi.Crie(Cri.Douleur, -3f); _tPlainte = R(0.7f, 1.3f); } }
            }
            _mort = mort;
        }
        if (mort) return;
        if (w.Striking && !_frappait) { _moi.SElance(); if (_tMenace <= 0 && _r.NextDouble() < 0.4) { _moi.Crie(Cri.Menace, -6f); _tMenace = R(4, 8); } }
        _frappait = w.Striking;
        float effort = sv == null ? 0 : Mathf.Clamp(1.15f - 1.5f * sv.Endurance / sv.EnduranceMax, 0, 1);
        _moi.Suit(dt, effort, _j.Plonge && _j.Fond > 0.3f);
        // La surface, dans les deux sens.
        if (_j.Nage && _nageait && _j.Plonge != _plongeait) Sons.Moi.Joue(_j.Plonge ? "corps/plonge" : "corps/surface", _j.GlobalPosition, _j.Plonge ? -4f : -5f, 1f, 7f, 3);
        _plongeait = _j.Plonge; _nageait = _j.Nage;
        if (_j.Echouee && _j.VitesseSol > 0.2f && (_tEcume -= dt) <= 0) { _tEcume = R(0.6f, 1f); Sons.Moi.Joue("corps/glisse", _j.GlobalPosition, -2f, 1f, 4f, 1); }
        if (_j.Echouee && !_echouait && !_j.SurRive) _moi.Crie(Cri.Douleur, -5f); _echouait = _j.Echouee;
    }
    float _brule;

    /// <summary>La bête qui vient de porter un coup au joueur, s'il y en a une.</summary>
    bool _agresseur(out AttackKind k)
    {
        k = AttackKind.Morsure; if (_m.Sauvages == null) return false;
        foreach (var s in _m.Sauvages.Betes) if (s.Joueur && s.C.Walker.Striking) { k = s.C.Walker.Attack; return true; }
        return false;
    }

    void Betes(float dt)
    {
        if (_m.Sauvages is not { } sv) return;
        foreach (var e in _betes.Values) e.Vue = false;
        foreach (var s in sv.Betes)
        {
            if (!_betes.TryGetValue(s, out var e))
            {
                // Un corps resservi garde son bruiteur : même espèce, même voix.
                if (!_corps.TryGetValue(s.C, out var b)) _corps[s.C] = b = new Bruiteur(s.C, _m.Sol, _corps.Count * 13 + s.E.Id * 101 + 5);
                b.Muet = false; _betes[s] = e = new Ecoute { B = b, Etat = s.Etat, Vie = s.Vie, Viande = s.Viande, Vivante = s.Vivante, TCri = R(8, 40) };
            }
            e.Vue = true; Bete(s, e, dt);
        }
        if (_betes.Values.Any(e => !e.Vue)) foreach (var s in _betes.Where(p => !p.Value.Vue).Select(p => p.Key).ToList()) { _betes[s].B.Muet = true; _betes.Remove(s); }
        if (_corps.Count > 24) foreach (var c in _corps.Keys.Where(c => !IsInstanceValid(c)).ToList()) { _corps.Remove(c); }
    }

    void Bete(Sauvage s, Ecoute e, float dt)
    {
        var b = e.B; e.TCri -= dt; e.TBouche -= dt;
        if (!s.Vivante) { if (e.Vivante) { e.Vivante = false; Frappee(s, b); b.Crie(Cri.Mort); b.Tombe(); b.Muet = true; } return; }
        float perdu = e.Vie - s.Vie; e.Vie = s.Vie;
        if (perdu > 0.5f) { Frappee(s, b); b.Crie(Cri.Douleur); e.TCri = R(1.5f, 3f); }
        if (s.Etat != e.Etat)
        {
            var avant = e.Etat; e.Etat = s.Etat; bool guerre = avant is Etat.Traque or Etat.Attaque or Etat.Menace;
            if (s.Etat == Etat.Menace) { b.Crie(Cri.Menace); e.TCri = R(1.6f, 2.8f); }
            else if (s.Etat is Etat.Traque or Etat.Attaque && !guerre && (s.Joueur || s.Bete != null)) { if (s.Etat == Etat.Attaque || _r.NextDouble() < 0.45) b.Crie(Cri.Menace); e.TCri = R(3, 6); }
            // Le sursaut d'un troupeau : une ou deux voix, pas toutes.
            else if (s.Etat is Etat.Fuit or Etat.Recule && perdu <= 0.5f && !_lieux.Tait && _r.NextDouble() < 0.35) b.Crie(Cri.Reponse, 3f);
        }
        // Quand le visiteur passe, plus une gorge ne s'ouvre, sauf pour se battre.
        if (_lieux.Tait && s.Etat is not (Etat.Menace or Etat.Attaque)) e.TCri = Mathf.Max(e.TCri, R(6, 30));
        if (s.C.Walker.Dort) e.TCri = Mathf.Max(e.TCri, 4f);
        if (e.TCri <= 0)
            switch (s.Etat)
            {
                case Etat.Menace: b.Crie(Cri.Menace); e.TCri = R(1.8f, 3.2f); break;
                case Etat.Attaque: b.Crie(Cri.Menace, -2f); e.TCri = R(3f, 6f); break;
                case Etat.Suit: b.Crie(Cri.Reponse, -5f); e.TCri = R(25, 60); break;
                // Au calme : de loin en loin. Un prédateur appelle rarement, et c'est lui qu'on retient.
                case Etat.Repos or Etat.Erre or Etat.Mange or Etat.Plane: b.Crie(_r.NextDouble() < (s.E.Regime == Regime.Carnivore ? 0.5 : 0.3) ? Cri.Appel : Cri.Reponse, -3f); e.TCri = R(35, 110); break;
                default: e.TCri = R(5, 10); break;
            }
        bool frappe = s.C.Walker.Striking; if (frappe && !e.Frappait) b.SElance(); e.Frappait = frappe;
        if (s.Etat == Etat.Mange && s.Bete is { Vivante: false } m) { if (m.Viande < e.Viande && e.TBouche <= 0) { b.Mache("chair"); e.TBouche = 1f; } e.Viande = m.Viande; } else e.Viande = 99;
        b.Fige = _lieux.Tait; b.Suit(dt, Mathf.Clamp(1.1f - 1.7f * s.Souffle, 0, 1), s.Marine);
    }

    /// <summary>Le bruit du coup dépend de qui frappe : gueule, cornes ou griffes de la bête la plus proche en train d'attaquer.</summary>
    void Frappee(Sauvage s, Bruiteur b)
    {
        var w = _j.Bete?.Walker; float mieux = w is { Striking: true } ? _j.GlobalPosition.DistanceTo(s.Pos) : 99f; var k = w?.Attack ?? AttackKind.Morsure;
        foreach (var o in _m.Sauvages.Betes) if (o != s && o.Vivante && o.C.Walker.Striking && o.Pos.DistanceTo(s.Pos) is var d && d < mieux) { mieux = d; k = o.C.Walker.Attack; }
        b.Touchee(k);
    }
}
