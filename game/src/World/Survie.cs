using System;
using System.Collections.Generic;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Faim, soif, endurance, manger, boire, mort et réapparition (spec §7.2). Module facultatif : sans lui
/// (« --sans-survie »), le monde reste explorable.
/// </summary>
public partial class Survie : Node
{
    public float Faim, Soif, Endurance;
    public float FaimMax = 100f, SoifMax = 100f, EnduranceMax = 100f;
    /// <summary>Touche d'action maintenue.</summary>
    public bool Agit;
    public bool Mort { get; private set; }
    public string Invite { get; private set; } = "";
    public string CauseMort { get; private set; } = "";

    Monde _m;
    Joueur _j;
    HashSet<string> _regime = new();
    float _resistance, _nage, _endu, _machoire, _tCible;
    bool _sobre, _capNage, _essouffle, _agitAvant;
    readonly List<(PointRessource r, float retour)> _repousse = new();

    enum Genre { Rien, Refus, Eau, Herbe, Fixe, Bete }
    Genre _genre;
    PointRessource _fixe;
    Animal _bete;

    readonly (string nom, Color col, ColorRect barre)[] _jauges = new (string, Color, ColorRect)[3];
    const float LargeurJauge = 190f;

    public void Prepare(Monde m)
    {
        _m = m; _j = m.Joueur;
        var s = _j.Bete?.Stats;
        if (s != null)
        {
            _regime = s.Diet; _resistance = s[StatKeys.Resistance]; _nage = s[StatKeys.Nage]; _endu = s[StatKeys.Endurance];
            _sobre = s.Has("sobre"); _capNage = s.Has("nage");
            SoifMax = 70f + s[StatKeys.ReserveEau] * 14f;
            EnduranceMax = 55f + _endu * 9f;
        }
        else _regime.Add("herbe");
        Remplit();
        _jauges[0] = ("Faim", new Color(0.58f, 0.33f, 0.20f), null);
        _jauges[1] = ("Soif", new Color(0.36f, 0.48f, 0.55f), null);
        _jauges[2] = ("Endurance", new Color(0.55f, 0.53f, 0.36f), null);
        for (int i = 0; i < 3; i++) _jauges[i].barre = Jauge(_jauges[i].nom, _jauges[i].col);
        m.Hud.Reapparaitre += Renait;
    }

    ColorRect Jauge(string nom, Color col)
    {
        var l = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeConstantOverride("separation", 12);
        var t = Hud.Texte(15, 1, new Color(0.74f, 0.72f, 0.67f));
        t.Text = nom; t.CustomMinimumSize = new Vector2(104, 0);
        l.AddChild(t);
        var fond = new ColorRect { Color = new Color(0.02f, 0.024f, 0.028f, 0.66f), CustomMinimumSize = new Vector2(LargeurJauge + 4, 9), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        var b = new ColorRect { Color = col, Position = new Vector2(2, 2), Size = new Vector2(LargeurJauge, 5), MouseFilter = Control.MouseFilterEnum.Ignore };
        fond.AddChild(b);
        l.AddChild(fond);
        _m.Hud.Jauges.AddChild(l);
        return b;
    }

    void Remplit() { Faim = FaimMax * 0.85f; Soif = SoifMax * 0.85f; Endurance = EnduranceMax; _essouffle = false; }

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
        Mort = true; CauseMort = cause;
        _j.Actif = false; _m.Hud.Invite("");
        _m.Hud.MontreMort(cause);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        for (int i = _repousse.Count - 1; i >= 0; i--)
        {
            var (r, t) = _repousse[i];
            if (t - dt <= 0) { r.Noeud.Visible = true; _repousse.RemoveAt(i); }
            else _repousse[i] = (r, t - dt);
        }
        if (Mort) return;

        var p = _j.GlobalPosition;
        var zone = _m.Ile.ZoneAt(p.X, p.Z);
        bool effort = _j.EnSprint && _j.VitesseSol > 1f;
        Faim -= dt * 100f / 480f * (effort ? 1.9f : 1f) / (1f + 0.07f * _resistance);
        Soif -= dt * 100f / 380f * (effort ? 1.7f : 1f) * (zone == Zone.Desert && !_sobre ? 2f : 1f);

        // Endurance.
        bool faible = Faim < FaimMax * 0.25f || Soif < SoifMax * 0.25f;
        float gain = (_j.VitesseSol < 0.3f ? 15f : 8f) * (1f + 0.05f * _endu) * (faible ? 0.4f : 1f);
        if (_j.EnGrimpe) gain = -9f;
        else if (_j.Nage) gain = (_capNage ? -0.5f : -6f / (1f + 0.22f * _nage)) * (effort ? 2f : 1f) * (zone == Zone.Mer ? 1.6f : 1f);
        else if (effort) gain = -8.5f;
        Endurance = Mathf.Clamp(Endurance + gain * dt, 0, EnduranceMax);
        if (Endurance <= 0.01f) _essouffle = true;
        else if (Endurance > EnduranceMax * 0.22f) _essouffle = false;
        _j.PeutSprinter = !_essouffle;
        _j.Forme = _essouffle && !_j.Nage ? 0.75f : 1f;

        if (Faim <= 0) { Meurt("Morte de faim."); return; }
        if (Soif <= 0) { Meurt(zone == Zone.Desert ? "Morte de soif dans le désert." : "Morte de soif."); return; }
        if (Endurance <= 0 && _j.Nage) { Meurt(zone == Zone.Mer ? "Engloutie par la mer." : "Noyée, à bout de forces."); return; }

        _tCible -= dt;
        if (_tCible <= 0) { _tCible = 0.1f; Cherche(p, zone); }
        Action(dt);
    }

    // ---------- Cible ----------

    static string Nom(string aliment) => aliment switch
    {
        "fruit" => "le fruit", "plante_coriace" => "la plante coriace", "proie" => "la proie", "poisson" => "le poisson", _ => "l’herbe",
    };

    void Cherche(Vector3 p, Zone zone)
    {
        _genre = Genre.Rien; _fixe = null; _bete = null;
        string refus = null;
        float allonge = 0.8f + _j.Longueur * 0.55f, mieux = 99f;
        foreach (var r in _m.Decor.Ressources)
        {
            if (!r.Noeud.Visible) continue;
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
                float d = new Vector2(a.Pos.X - p.X, a.Pos.Z - p.Z).Length();
                if (d > allonge + 0.35f || d >= mieux) continue;
                if (!_regime.Contains(a.Aliment)) { refus ??= "Ta bouche ne peut pas manger ça"; continue; }
                mieux = d; _genre = Genre.Bete; _bete = a;
            }
        // Eau : sous la bête ou juste devant elle.
        bool boire = false, sale = false;
        var av = new Vector3(Mathf.Sin(_j.Cap), 0, Mathf.Cos(_j.Cap)) * (_j.Longueur * 0.55f + 0.3f);
        foreach (var q in new[] { p, p + av })
            if (_m.Ile.HeightAt(q.X, q.Z) < -0.05f) { if (_m.Ile.EauDouce(q.X, q.Z)) boire = true; else sale = true; }
        bool herbe = zone is Zone.Prairie or Zone.Marais && _m.Ile.HeightAt(p.X, p.Z) > 0.2f && !_j.Nage;

        if (_genre is Genre.Fixe or Genre.Bete) Invite = $"E   manger {Nom(_fixe?.Aliment ?? _bete.Aliment)}";
        else if (boire && Soif < SoifMax * 0.97f) { _genre = Genre.Eau; Invite = "E   boire"; }
        else if (refus != null) { _genre = Genre.Refus; Invite = refus; }
        else if (herbe && _regime.Contains("herbe") && Faim < FaimMax * 0.9f) { _genre = Genre.Herbe; Invite = "E   brouter"; }
        else if (sale && !boire && Soif < SoifMax * 0.6f) { _genre = Genre.Refus; Invite = "Eau salée"; }
        else Invite = "";
        _m.Hud.Invite(Invite);
    }

    void Action(float dt)
    {
        bool front = Agit && !_agitAvant;
        _agitAvant = Agit;
        bool mache = false;
        if (Agit)
            switch (_genre)
            {
                case Genre.Eau:
                    Soif = Mathf.Min(SoifMax, Soif + 24f * dt); mache = true; break;
                case Genre.Herbe when _j.VitesseSol < 0.6f:
                    Faim = Mathf.Min(FaimMax, Faim + 6f * dt); mache = true; break;
                case Genre.Fixe when front && _fixe.Noeud.Visible:
                    _fixe.Noeud.Visible = false;
                    _repousse.Add((_fixe, _fixe.Aliment == "fruit" ? 150f : 200f));
                    Nourrit(_fixe.Aliment); _tCible = 0; break;
                case Genre.Bete when front && _bete.Absent <= 0:
                    _m.Faune.Mange(_bete);
                    Nourrit(_bete.Aliment); _tCible = 0; break;
            }
        _machoire -= dt;
        if (mache) _machoire = 0.25f;
        _j.Bete?.SetJaw(_machoire > 0 ? 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() * 0.013f) : 0f);
    }

    void Nourrit(string aliment)
    {
        // Une bouche d'omnivore tire moins des chairs qu'une vraie mâchoire (spec §4.4).
        float chair = _regime.Contains("fruit") ? 0.6f : 1f;
        (float f, float s) = aliment switch
        {
            "fruit" => (16f, 6f), "plante_coriace" => (24f, 9f), "proie" => (45f * chair, 4f), "poisson" => (32f * chair, 2f), _ => (5f, 0f),
        };
        Faim = Mathf.Min(FaimMax, Faim + f); Soif = Mathf.Min(SoifMax, Soif + s);
        _machoire = 1.1f;
    }

    public override void _Process(double delta)
    {
        float[] v = { Faim / FaimMax, Soif / SoifMax, Endurance / EnduranceMax };
        for (int i = 0; i < 3; i++)
        {
            var (_, col, b) = _jauges[i];
            b.Size = new Vector2(LargeurJauge * Mathf.Clamp(v[i], 0, 1), 5);
            // Sous 25 %, la jauge palpite.
            float alerte = v[i] < 0.25f ? 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() * 0.006f) : 0f;
            b.Color = col.Lerp(new Color(0.78f, 0.20f, 0.13f), alerte * 0.85f);
        }
    }
}
