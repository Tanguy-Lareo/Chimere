using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Son;

/// <summary>
/// La musique, c'est-à-dire surtout son absence. Des fragments (« musique/… ») assemblés à la volée, séparés par de longs silences.
/// Règles : jamais deux événements musicaux rapprochés (<see cref="Ecart"/> secondes de vide au moins, sauf la mort, qui coupe tout) ;
/// un fragment entendu ne revient pas avant longtemps ; le danger n'est pas un morceau mais des coups semés un à un.
/// Le monde ne fait que renseigner <see cref="Danger"/>, <see cref="Obscurite"/> et <see cref="Interdite"/>.
/// </summary>
public partial class Musique : Node
{
    public enum Genre { Exploration, Nuit, Danger, Lieu, Mort, Titre }
    /// <summary>Vide minimal entre la fin d'un événement et le début du suivant (s).</summary>
    public const float Ecart = 45f;
    const float Oubli = 420f;   // un fragment ne revient pas avant ce délai (s) s'il y en a un autre

    /// <summary>0 : rien ne menace ; 1 : quelque chose est sur elle.</summary>
    public float Danger;
    /// <summary>0 : plein jour ; 1 : on n'y voit plus.</summary>
    public float Obscurite;
    /// <summary>Un visiteur passe : pas une note.</summary>
    public bool Interdite;
    /// <summary>Vrai dès qu'un monde est là ; faux dans les menus.</summary>
    public bool EnMonde;

    readonly Random _r; readonly bool _muette; double _t; float _prochaine = 60, _fin = -999, _tendu; bool _titre;
    readonly Dictionary<string, double> _entendus = new(); readonly List<(double t, string n, float db)> _aVenir = new(); readonly List<(AudioStreamPlayer n, float db)> _voix = new();
    public class Evenement { public Genre G; public double De, A; }
    /// <summary>Ce qui a été joué : événements et fragments, avec leurs instants (essais).</summary>
    public readonly List<Evenement> Evenements = new(); public readonly List<(string n, double t)> Fragments = new();

    /// <param name="muette">Déroule tout sans rien jouer (essais).</param>
    public Musique(int graine = 0, bool muette = false) { _r = graine == 0 ? new Random() : new Random(graine); _muette = muette; Name = "Musique"; }
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; for (int i = 0; i < 9; i++) { var n = new AudioStreamPlayer { Bus = Sons.Musique }; AddChild(n); _voix.Add((n, 0)); } }
    public override void _Process(double delta)
    {
        bool titre = GetTree().CurrentScene is World.Titre; if (titre != _titre) { _titre = titre; if (titre) { _prochaine = (float)Mathf.Max(_t + 3, _fin + Ecart); } else { Efface(2.5f); _prochaine = (float)_t + R(45, 90); } }
        // En pause, le temps de la musique s'arrête avec le reste ; ce qui sonne finit de sonner.
        if (!GetTree().Paused) Avance((float)delta);
    }

    /// <summary>On entre dans un monde, ou on en sort.</summary>
    public void Monde(bool oui) { EnMonde = oui; Danger = Obscurite = 0; Interdite = false; if (oui) _prochaine = (float)_t + R(50, 100); else Efface(2f); }

    // ---------- Ce qui décide ----------

    bool Joue => _t < _fin; bool Loisible => _t - _fin >= Ecart;

    public void Avance(float dt)
    {
        _t += dt;
        for (int i = _aVenir.Count - 1; i >= 0; i--) if (_aVenir[i].t <= _t) { var (_, n, db) = _aVenir[i]; _aVenir.RemoveAt(i); Lance(n, db); }
        for (int i = 0; i < _voix.Count; i++) if (_voix[i].db < 0) { var (n, v) = _voix[i]; n.VolumeDb += v * dt; if (n.VolumeDb < -50) { n.Stop(); _voix[i] = (n, 0); } }
        if (_titre) { if (_t >= _prochaine) { Pose(Genre.Titre, 27, (0, "titre", 0)); _prochaine = (float)_t + 27 + R(50, 95); } return; }
        if (!EnMonde) return;
        if (Interdite) { if (Joue) Efface(2.5f); _chasse = false; _prochaine = Mathf.Max(_prochaine, (float)_t + R(80, 130)); return; }
        Chasse(dt); if (_chasse || Joue || !Loisible || _t < _prochaine) return;
        if (Danger > 0.2f) { _prochaine = (float)_t + 20; return; }
        // Une seule pièce, puis plusieurs minutes de rien.
        bool nuit = _r.NextDouble() < Mathf.SmoothStep(0.35f, 0.9f, Obscurite); int f = _r.Next(3);
        if (nuit) Pose(Genre.Nuit, f == 0 ? 20 : 36, f == 0 ? new[] { (0f, "nuit", 0f) } : new[] { (0f, "nuit", 0f), (R(13, 17), "nappe", -3f) });
        else if (f == 0) Pose(Genre.Exploration, 15, (0, "phrase", 0));
        else if (f == 1) Pose(Genre.Exploration, 31, (0, "nappe", 0), (R(8, 13), "phrase", -1));
        else Pose(Genre.Exploration, 44, (0, "phrase", 0), (R(9, 12), "nappe", -1), (R(25, 28), "phrase", -3));
        _prochaine = _fin + R(130, 290);
    }

    /// <summary>Un lieu vient d'être découvert. Il n'a sa musique que si le silence a déjà duré.</summary>
    public void Lieu() { if (EnMonde && !Interdite && !_chasse && !Joue && Loisible && Danger < 0.3f) { Pose(Genre.Lieu, 13, (0.9f, "lieu", 0)); _prochaine = _fin + R(120, 220); } }

    /// <summary>La mort coupe tout ce qui jouait.</summary>
    public void Mort() { if (!EnMonde || Interdite) return; Efface(0.8f); _chasse = false; Danger = 0; Pose(Genre.Mort, 16, (1.1f, "mort", 0)); _prochaine = _fin + R(90, 160); }

    // ---------- La chasse ----------

    bool _chasse; double _coup, _tenue, _raclure, _calme; int _motif;
    void Chasse(float dt)
    {
        _tendu = Mathf.MoveToward(_tendu, Danger, dt * (Danger > _tendu ? 0.5f : 0.10f));
        if (!_chasse)
        {
            // Il faut que la menace dure un peu, et que la dernière musique soit loin.
            if (_tendu < 0.38f || Danger < 0.35f || !Joue && !Loisible) return;
            // Une pièce jouait : elle cède la place, c'est le même événement qui s'assombrit.
            if (Joue) Efface(3f);
            _chasse = true; _coup = _t + 0.2; _tenue = _t + R(1.5f, 3); _raclure = _t + R(5, 9); _calme = 0; Evenements.Add(new() { G = Genre.Danger, De = _t });
        }
        Evenements[^1].A = _fin = (float)_t + 0.1f; _calme = Danger < 0.25f ? _calme + dt : 0;
        if (_tendu < 0.2f || _calme > 7) { _chasse = false; Evenements[^1].A = _fin = (float)_t + 2.5f; _prochaine = _fin + R(140, 260); return; }
        if (_calme > 1.5) return;
        if (_t >= _coup) { Lance("coup", Mathf.Lerp(-9, 0, _tendu) + R(-3, 0)); _coup = _t + Rythme(); }
        if (_tendu > 0.5f && _t >= _tenue) { Lance("tenue", Mathf.Lerp(-7, 0, _tendu)); _tenue = _t + R(4.5f, 8.5f); }
        if (_tendu > 0.75f && _t >= _raclure) { Lance("raclure", R(-4, 0)); _raclure = _t + R(5.5f, 12); }
    }

    /// <summary>Battement de cœur qui trébuche : deux coups rapprochés, un vide, parfois trois. Jamais la même mesure.</summary>
    double Rythme()
    {
        float pas = Mathf.Lerp(0.95f, 0.46f, _tendu) * R(0.93f, 1.08f); _motif--;
        if (_motif > 0) return pas * 0.52f; _motif = _r.Next(4) switch { 0 => 1, 1 or 2 => 2, _ => 3 };
        return pas * (_r.NextDouble() < 0.18 ? 3.1 : _r.NextDouble() < 0.4 ? 1.5 : 1.0) + pas;
    }

    // ---------- Jouer ----------

    void Pose(Genre g, float duree, params (float t, string n, float db)[] sons) { foreach (var (t, n, db) in sons) _aVenir.Add((_t + t, n, db)); _fin = (float)_t + duree; Evenements.Add(new() { G = g, De = _t, A = _fin }); }

    /// <summary>Tout s'efface en tant de secondes.</summary>
    void Efface(float duree) { _aVenir.Clear(); for (int i = 0; i < _voix.Count; i++) if (_voix[i].n.Playing) _voix[i] = (_voix[i].n, -50f / duree); if (Joue) Evenements[^1].A = _fin = (float)_t; }

    void Lance(string nom, float db)
    {
        var l = Sons.Moi?.Variantes("musique/" + nom); if (l == null || l.Length == 0) return;
        // Le moins récemment entendu, avec un peu de hasard parmi ceux qu'on a eu le temps d'oublier.
        double Vu(int i) => _entendus.TryGetValue($"{nom}{i}", out var t) ? t : -1e9; var ordre = Enumerable.Range(0, l.Length).OrderBy(Vu).ToList(); bool court = nom is "coup" or "tenue" or "raclure";
        var bons = court ? ordre.Take(Math.Max(1, l.Length - 2)).ToList() : ordre.Where(i => _t - Vu(i) > Oubli).Take(Math.Max(1, l.Length / 2)).ToList(); int k = bons.Count > 0 ? bons[_r.Next(bons.Count)] : ordre[0];
        _entendus[$"{nom}{k}"] = _t; Fragments.Add(($"{nom}_{k + 1}", _t)); if (_muette || _voix.Count == 0) return;
        int v = _voix.FindIndex(x => !x.n.Playing); if (v < 0) return;
        // À peine transposé : assez pour que deux passages ne soient pas la même bande, trop peu pour sortir du mode.
        var j = _voix[v].n; j.Stream = l[k]; j.VolumeDb = db; j.PitchScale = court ? R(0.97f, 1.03f) : 1f; j.Play(); _voix[v] = (j, 0);
    }
}
