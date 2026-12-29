using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.World;

namespace Chimere.Son;

/// <summary>
/// La voix des lieux. Des nappes en boucle se superposent selon le biome, l'altitude, le rivage et l'eau ; par-dessus, de loin en
/// loin, un bruit isolé venu de quelque part. La foudre, les geysers et la lave sonnent là où ils sont.
/// </summary>
public partial class SonsLieux : Node
{
    readonly Monde _m; readonly Random _r = new(); readonly float[] _w = new float[Biomes.Nb];
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    class Nappe { public string Nom, Bus = Sons.Air; public AudioStreamPlayer N; public float Force, But, Ton = 1; }
    readonly Dictionary<string, Nappe> _nappes = new();
    // Chaque biome : ses nappes et leur force ; ses bruits isolés ; attente moyenne entre deux (s).
    static readonly Dictionary<Zone, ((string, float)[] nappes, string[] isoles, float attente)> Pays = new()
    {
        [Zone.Prairie] = (new[] { ("vent_plaine", 0.75f), ("vent_herbes", 0.85f) }, new[] { "plainte", "corbeaux", "hulotte", "branche" }, 26),
        [Zone.Marais] = (new[] { ("marais", 1f), ("insectes_nuit", 0.55f), ("vent_plaine", 0.3f) }, new[] { "butor", "grenouilles", "plouf", "grince", "corbeaux" }, 15),
        [Zone.Desert] = (new[] { ("vent_sable", 1f), ("vent_plaine", 0.35f) }, new[] { "dune", "pierre", "whoop" }, 34),
        [Zone.Bosquet] = (new[] { ("vent_feuilles", 1f), ("vent_herbes", 0.2f) }, new[] { "branche", "grince", "hulotte", "oiseau", "corbeaux" }, 18),
        [Zone.Jungle] = (new[] { ("vent_feuilles", 0.55f), ("insectes_nuit", 1f), ("marais", 0.25f) }, new[] { "hurleurs", "oiseau", "branche", "grince", "goutte" }, 14),
        [Zone.Savane] = (new[] { ("vent_herbes", 0.7f), ("insectes_secs", 1f), ("vent_plaine", 0.45f) }, new[] { "whoop", "plainte", "corbeaux", "pierre" }, 24),
        [Zone.Neige] = (new[] { ("vent_glace", 1f) }, new[] { "glace", "avalanche", "plainte" }, 28),
        [Zone.Lagon] = (new[] { ("ressac", 0.7f), ("vent_plaine", 0.4f) }, new[] { "plouf", "oiseau", "pierre" }, 26),
        [Zone.Champignons] = (new[] { ("champignons", 1f) }, new[] { "goutte", "creux", "grince" }, 14),
        [Zone.Mer] = (new[] { ("ressac", 0.8f), ("vent_plaine", 0.6f) }, new[] { "plouf" }, 45),
        [Zone.Feu] = (new[] { ("feu", 1f), ("vent_sable", 0.25f) }, new[] { "explosion", "pierre", "boue" }, 17),
        [Zone.Soufre] = (new[] { ("soufre", 1f), ("vent_plaine", 0.25f) }, new[] { "boue", "pierre", "creux" }, 15),
        [Zone.Cristal] = (new[] { ("cristal", 1f) }, new[] { "cristal", "cristal", "glace" }, 13),
        [Zone.Foudre] = (new[] { ("pluie", 1f), ("vent_plaine", 0.7f) }, new[] { "branche", "grince", "pierre" }, 20),
        [Zone.Montagne] = (new[] { ("vent_glace", 0.7f), ("vent_plaine", 0.7f) }, new[] { "pierre", "avalanche", "corbeaux", "plainte" }, 24),
    };
    static readonly string[] Noyes = { "baleine", "coque", "baleine", "coque", "goutte" };

    // Au fond des montagnes creuses : des gouttes surtout, la roche qui travaille, et ce qui se plaint au loin.
    static readonly string[] Creuses = { "goutte", "goutte", "goutte", "creux", "pierre", "goutte", "grince", "plainte" };
    float _noir, _salle;

    /// <summary>Sous la roche, le vent s'éteint, tout résonne ; et quand la chose retient son souffle, plus rien.</summary>
    float Profond(float dt, Vector3 p)
    {
        if (_m.Globe is not { } g || g.P.Massifs.Count == 0) return 0; float k = g.Dedans(p + Vector3.Up * 0.5f), taille = k > 0.02f && g.Boyau(p + Vector3.Up * 0.5f, out var b) ? Bruit.Lisse(3f, 18f, b.Large) : 0;
        _noir = Mathf.MoveToward(_noir, k, dt * 0.8f); _salle = Mathf.MoveToward(_salle, taille, dt * 0.5f); Sons.Moi?.Resonne(_noir < 0.03f ? 0 : _noir, _salle); if (_noir < 0.03f) return 0;
        float tait = 1 - (_m.Profondeurs?.Silence ?? 0); foreach (var n in _nappes.Values) if (n.Nom is not ("vol" or "sous_eau")) n.But *= (1 - _noir) * (1 - _noir);
        var fond = Nap("champignons"); fond.But = Mathf.Max(fond.But, 0.42f * _noir * tait); var air = Nap("altitude"); air.But = Mathf.Max(air.But, 0.10f * _noir * tait * (1 - 0.6f * _salle)); return _noir;
    }

    float _tIsole = 12, _tRive, _rive, _tFoyer; string _dernier; readonly List<(float t, Vector3 p, string n, float db)> _tonnerres = new(); readonly List<(Vector3 p, Color c, float portee)> _foyers = new();
    AudioStreamPlayer3D _lave; readonly Dictionary<Geyser, (AudioStreamPlayer3D gronde, AudioStreamPlayer3D jet)> _geysers = new();

    /// <summary>Tous les noms employés ici (essais).</summary>
    public static IEnumerable<string> Nappes => Pays.Values.SelectMany(p => p.nappes.Select(n => n.Item1)).Concat(new[] { "altitude", "vol", "sous_eau", "lave", "geyser_gronde", "geyser_jet", "moisson", "faisceau" }).Distinct();
    public static IEnumerable<string> Isoles => Pays.Values.SelectMany(p => p.isoles).Concat(Noyes).Concat(Creuses).Concat(new[] { "tonnerre_pres", "tonnerre_loin", "faisceau_ouvre", "faisceau_ferme" }).Distinct();
    /// <summary>Nappes entendues depuis le début (essais).</summary>
    public IEnumerable<string> Entendues => _nappes.Keys.Concat(_lieux);
    readonly HashSet<string> _lieux = new();

    public SonsLieux(Monde m) { _m = m; Name = "SonsLieux"; }

    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; if (_m.Dangers != null) _m.Dangers.Foudroie += Tonne; }

    Nappe Nap(string nom)
    {
        if (_nappes.TryGetValue(nom, out var n)) return n;
        n = new Nappe { Nom = nom, Bus = nom == "sous_eau" ? Sons.Ambiance : Sons.Air, N = new AudioStreamPlayer { Stream = Sons.Boucle("ambiance/" + nom), VolumeDb = -80 } }; n.N.Bus = n.Bus; AddChild(n.N); return _nappes[nom] = n;
    }

    public void Suit(float dt)
    {
        var j = _m.Joueur; var p = j.GlobalPosition; _m.Sol.Poids(p.X, p.Z, _w); bool dessous = _m.Cam.SousEau;
        foreach (var n in _nappes.Values) n.But = 0;
        float mer = Mathf.Clamp(_m.Sol.Mer(p.X, p.Z), 0, 1);
        for (int z = 0; z < Biomes.Nb; z++)
        {
            if (z == (int)Zone.Mer || _w[z] < 0.03f || !Pays.TryGetValue((Zone)z, out var q)) continue;
            foreach (var (nom, f) in q.nappes) Nap(nom).But += f * _w[z] * (1 - 0.6f * mer);
        }
        if (mer > 0.05f) foreach (var (nom, f) in Pays[Zone.Mer].nappes) { var n = Nap(nom); n.But = Mathf.Max(n.But, f * mer); }
        Temps_(p);
        // Le rivage s'entend avant de se voir.
        if ((_tRive -= dt) <= 0) { _tRive = 0.6f; _rive = Rive(p); }
        if (_rive > 0) { var n = Nap("ressac"); n.But = Mathf.Max(n.But, 0.9f * _rive); }
        // L'altitude remplace peu à peu tout ce qui vient du sol.
        float haut = Mathf.Max(j.EnVol ? j.Altitude : 0, p.Y - 12f), k = Bruit.Lisse(10f, 48f, haut);
        if (k > 0) { foreach (var n in _nappes.Values) if (n.Nom is not ("vent_glace" or "pluie")) n.But *= 1 - 0.85f * k; Nap("altitude").But = k; }
        var vol = Nap("vol"); float v = j.Velocity.Length();
        if (j.EnVol) { vol.But = Mathf.Clamp(0.15f + (v - 4f) / 13f, 0.1f, 1.15f) * (j.Pique ? 1.35f : 1f); vol.Ton = Mathf.Lerp(vol.Ton, Mathf.Clamp(0.72f + v * 0.030f, 0.7f, 1.45f), 1 - Mathf.Exp(-3f * dt)); vol.N.PitchScale = vol.Ton; }
        Profond(dt, p);
        // Dessous, il ne reste du monde d'en haut qu'une rumeur.
        if (dessous) { foreach (var n in _nappes.Values) n.But *= 0.35f; Nap("sous_eau").But = 1f; }
        bool pause = GetTree().Paused; if (!pause) Visite(dt);
        foreach (var n in _nappes.Values)
        {
            float but = n.But * (pause ? 0.35f : 1f), vite = n.Nom is "vol" or "sous_eau" || dessous ? 2.2f : 0.28f; n.Force = Mathf.MoveToward(n.Force, but, dt * vite * Mathf.Max(0.35f, Mathf.Abs(but - n.Force) * 2f));
            if (n.Force > 0.004f && !n.N.Playing && n.N.Stream != null) n.N.Play(R(0, 0.9f) * (float)n.N.Stream.GetLength()); else if (n.Force <= 0.002f && n.N.Playing) n.N.Stop();
            // Loi de puissance : deux nappes à moitié ne creusent pas le niveau.
            if (n.N.Playing) n.N.VolumeDb = Mathf.LinearToDb(Mathf.Max(1e-4f, Mathf.Pow(n.Force * Reste(n.Nom), 0.75f)));
        }
        if (pause) return;
        Isole(dt, p, mer, dessous); Tonnerres(dt); if (_m.Globe is { } g) Foyers(dt, g, p);
    }

    /// <summary>Pluie, sable, neige ; et, la nuit, les insectes partout où il y a de l'herbe.</summary>
    void Temps_(Vector3 p)
    {
        var a = _m.Ambiance; void Monte(string nom, float f) { if (f < 0.02f) return; var n = Nap(nom); n.But = Mathf.Max(n.But, f); }
        if (a.Meteo is { Active: true } w)
        {
            float etouffe = 1 - 0.45f * Mathf.Max(w.De(Temps.Brume), w.De(Temps.Neige)); foreach (var n in _nappes.Values) if (n.Nom.StartsWith("vent") || n.Nom.StartsWith("insectes")) n.But *= etouffe * (n.Nom.StartsWith("insectes") ? 1 - 0.9f * w.Eau : 1);
            Monte("pluie", Mathf.Max(0.70f * w.De(Temps.Pluie), 1.05f * w.De(Temps.Orage))); Monte("vent_plaine", 0.75f * w.De(Temps.Orage)); Monte("vent_sable", 1.25f * w.De(Temps.Sable)); Monte("vent_glace", 0.8f * w.De(Temps.Neige));
        }
        if (a.Obscur > 0.05f) Monte("insectes_nuit", 0.55f * a.Obscur * (1 - (a.Meteo is { Active: true } q ? q.Eau : 0)) * (_w[(int)Zone.Prairie] + _w[(int)Zone.Savane] + _w[(int)Zone.Bosquet]));
    }

    /// <summary>Part de mer autour de la bête, à trente mètres à la ronde.</summary>
    float Rive(Vector3 p)
    {
        float s = 0; for (int i = 0; i < 16; i++) { float a = i * Mathf.Tau / 8, l = i < 8 ? 10f : 26f; var q = new Vector2(p.X + Mathf.Cos(a) * l, p.Z + Mathf.Sin(a) * l); if (_m.Sol.Emerge(q.X, q.Y) < -0.2f && _m.Sol.Salee(q.X, q.Y)) s += i < 8 ? 1f : 0.6f; }
        return Mathf.Clamp(s / 5f, 0, 1);
    }

    // ---------- Le Moissonneur ----------

    // Ce qu'il laisse d'air et de vie ; temps depuis son départ.
    float _air = 1, _vie = 1, _depuis = 999, _infra; bool _ouvert; AudioStreamPlayer _sourd; AudioStreamPlayer3D _pilier;
    /// <summary>Il est là, ou vient de partir : rien ne crie, rien ne joue.</summary>
    public bool Tait => _vie < 0.5f; public float Air => _air; public float Vie => _vie;

    /// <summary>Son arrivée ne s'entend pas : c'est le reste qui s'arrête. Après lui, le vent revient d'abord, puis, bien plus tard, le vivant.</summary>
    void Visite(float dt)
    {
        if (_m.Visiteurs is not { } w) return; bool la = w.Ou != Visiteurs.Phase.Loin; float ombre = _m.Ambiance.Ombre;
        _depuis = la && w.Ou != Visiteurs.Phase.Repart ? 0 : _depuis + dt;
        _vie = la || _depuis < 16f ? Mathf.Min(_vie, Mathf.MoveToward(_vie, 1 - Mathf.Min(1, ombre * 1.6f), dt / 1.2f)) : Mathf.MoveToward(_vie, 1, dt / 34f);
        _vie = Mathf.Min(_vie, 1 - (_m.Sauvages?.Maitre?.Silence ?? 0));   // le grand prédateur rôde : tout se tait
        _air = 1 - ombre < _air ? Mathf.MoveToward(_air, 1 - ombre, dt / 2.5f) : Mathf.MoveToward(_air, 1 - ombre, dt / 15f);
        // Presque rien, sous l'ouïe, quand tout le reste s'est tu. Il s'arrête d'un coup avec elle.
        _infra = Mathf.MoveToward(_infra, la && w.Ou != Visiteurs.Phase.Repart ? ombre * ombre : 0, dt / (w.Ou == Visiteurs.Phase.Repart ? 1.6f : 5f));
        if (_infra > 0.01f) { if (_sourd == null) AddChild(_sourd = new AudioStreamPlayer { Stream = Sons.Boucle("ambiance/moisson"), Bus = Sons.Ambiance, ProcessMode = ProcessModeEnum.Pausable }); _sourd.VolumeDb = Mathf.LinearToDb(_infra); if (!_sourd.Playing) { _lieux.Add("moisson"); _sourd.Play(R(0, 30)); } }
        else if (_sourd?.Playing == true) _sourd.Stop();
        bool ouvre = w.Ouvert > 0.02f && w.Ou == Visiteurs.Phase.Leve;
        if (ouvre != _ouvert) { _ouvert = ouvre; Sons.Moi?.Joue(ouvre ? "loin/faisceau_ouvre" : "loin/faisceau_ferme", w.Pied + Vector3.Up * 16f, 0f, 1f, 34f, 6, null, 0.02f); }
        if (w.Ouvert > 0.01f || _pilier?.Playing == true) { _pilier ??= Lieu("faisceau", 9f); _pilier.GlobalPosition = w.Pied + Vector3.Up * 1.5f; Dose(_pilier, w.Ouvert, 0f); }
    }

    /// <summary>Part d'une nappe qui reste quand il est là : les insectes se taisent tout à fait, l'eau et la terre continuent de loin.</summary>
    float Reste(string nom) => nom.StartsWith("insectes") ? _vie * _vie : nom.StartsWith("vent") || nom == "altitude" ? Mathf.Max(0.015f, _air) : nom is "vol" or "sous_eau" ? 1 : Mathf.Lerp(0.18f, 1f, _air);

    void Isole(float dt, Vector3 p, float mer, bool dessous)
    {
        if (_vie < 0.8f && _tIsole < 4f) _tIsole = 4f + R(0, 6);
        if ((_tIsole -= dt) > 0) return; int z = 0; for (int i = 1; i < Biomes.Nb; i++) if (_w[i] > _w[z]) z = i; var q = Pays[mer > 0.6f ? Zone.Mer : (Zone)z]; bool creux = _noir > 0.6f && !dessous; if (creux && _m.Profondeurs?.Silence > 0.3f) { _tIsole = 2f; return; } var l = dessous ? Noyes : creux ? Creuses : q.isoles;
        // Le silence entre deux bruits compte plus que les bruits : attente très inégale.
        _tIsole = (dessous ? 22f : creux ? 7f : q.attente) * (0.35f + (float)-Math.Log(1 - 0.93 * _r.NextDouble()) * 0.75f);
        string nom = l[_r.Next(l.Length)]; if (nom == _dernier) nom = l[_r.Next(l.Length)]; if (!dessous && !creux && _m.Ambiance.Obscur > 0.6f && nom is "oiseau" or "corbeaux") nom = _r.Next(3) == 0 ? "plainte" : "hulotte"; _dernier = nom;
        float a = R(0, Mathf.Tau), d = nom is "goutte" or "boue" or "cristal" ? R(6, 18) : R(24, creux ? 40 : 60); var ou = p + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); ou.Y = _m.Sol.HeightAt(ou.X, ou.Z, p.Y + 0.5f) + (nom is "corbeaux" or "oiseau" or "hulotte" or "grince" or "branche" ? 5f : 1f);
        Sons.Moi?.Joue("loin/" + nom, ou, R(-5f, 1f), 1f, nom is "goutte" or "boue" or "cristal" ? 9f : 40f, 3, null, 0.08f);
    }

    // ---------- Foudre, geysers, lave ----------

    /// <summary>L'éclair se voit d'abord. Le son court à 340 m par seconde ; de près, il est déjà là.</summary>
    void Tonne(Vector3 planete, float force)
    {
        if (_m.Globe == null) return; var p = _m.Globe.VersScene(planete); float d = p.DistanceTo(_m.Cam.GlobalPosition); bool pres = d < 95f; if (!pres && (_tonnerres.Count > 2 || _r.NextDouble() < 0.35)) return;
        _tonnerres.Add((d / 340f, p, pres ? "tonnerre_pres" : "tonnerre_loin", pres ? Mathf.Lerp(3f, -4f, d / 95f) : Mathf.Lerp(0f, -9f, Mathf.Clamp(d / 500f, 0, 1))));
    }

    void Tonnerres(float dt)
    {
        for (int i = _tonnerres.Count - 1; i >= 0; i--)
        {
            var (t, p, n, db) = _tonnerres[i]; if (t > dt) { _tonnerres[i] = (t - dt, p, n, db); continue; }
            _tonnerres.RemoveAt(i); var o = _m.Cam.GlobalPosition; var s = p - o; Sons.Moi?.Joue("loin/" + n, o + s.LimitLength(60f), db, 1f, 70f, 6, null, 0.1f);
        }
    }

    AudioStreamPlayer3D Lieu(string nom, float portee) { var n = new AudioStreamPlayer3D { Stream = Sons.Boucle("ambiance/" + nom), Bus = Sons.Air, UnitSize = portee, VolumeDb = -80, AttenuationFilterCutoffHz = 6000, ProcessMode = ProcessModeEnum.Pausable }; AddChild(n); return n; }

    void Dose(AudioStreamPlayer3D n, float force, float db)
    {
        if (force < 0.01f) { if (n.Playing) n.Stop(); return; }
        n.VolumeDb = db + Mathf.LinearToDb(force); if (!n.Playing) _lieux.Add(n.Stream?.ResourcePath.GetFile() ?? ""); if (!n.Playing) n.Play((float)GD.RandRange(0.0, 5.0));
    }

    float _fLave; Vector3 _pLave;
    void Foyers(float dt, Globe g, Vector3 p)
    {
        // Lave : le foyer chaud le plus proche.
        if ((_tFoyer -= dt) <= 0)
        {
            _tFoyer = 0.4f; _foyers.Clear(); if (_w[(int)Zone.Feu] > 0.02f) g.Foyers(g.VersPlanete(p), 45f, _foyers); float mieux = 1e9f; _chaud = false;
            foreach (var (q, c, _) in _foyers) if (c.R > c.B * 1.5f && g.VersScene(q) is var s && s.DistanceSquaredTo(p) < mieux) { mieux = s.DistanceSquaredTo(p); _pLave = q; _chaud = true; }
        }
        _fLave = Mathf.MoveToward(_fLave, _chaud ? 1 : 0, dt * 0.8f);
        if (_fLave > 0 || _lave != null) { _lave ??= Lieu("lave", 8f); var but = g.VersScene(_pLave); _lave.GlobalPosition = _lave.Playing && _lave.GlobalPosition.DistanceTo(but) < 40f ? _lave.GlobalPosition.Lerp(but, 1 - Mathf.Exp(-2.5f * dt)) : but; Dose(_lave, _fLave, 1f); }
        // Geysers : ils grondent en s'emplissant, puis rugissent.
        foreach (var q in g.Geysers)
        {
            var ou = g.VersScene(q.G.Dir * (g.P.Rayon + q.G.Altitude)); bool pres = ou.DistanceTo(p) < 75f; if (!_geysers.TryGetValue(q.G, out var n)) { if (!pres || q.Avancee < 0.05f && q.Force <= 0) continue; _geysers[q.G] = n = (Lieu("geyser_gronde", 7f), Lieu("geyser_jet", 11f)); }
            n.gronde.GlobalPosition = ou; n.jet.GlobalPosition = ou + Vector3.Up * 2f; Dose(n.gronde, pres && q.Force < 0.3f ? q.Avancee * q.Avancee : 0, 0f); Dose(n.jet, pres ? q.Force : 0, 2f);
        }
        if (_geysers.Count > 12) foreach (var (k, n) in _geysers.Where(x => !x.Value.jet.Playing && !x.Value.gronde.Playing).ToList()) { n.jet.QueueFree(); n.gronde.QueueFree(); _geysers.Remove(k); }
    }
    bool _chaud;
}
