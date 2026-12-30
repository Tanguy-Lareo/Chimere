using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.BuilderUi;

namespace Chimere.World;

/// <summary>Découvertes sur une planète : lieux trouvés, régions traversées, carnet gardé d'une partie à l'autre, carte.</summary>
public partial class Exploration : Node
{
    public Carnet Carnet { get; private set; }
    public Carte Carte { get; private set; }
    public event Action<Lieu> Trouve;
    /// <summary>À chaque passage, déjà connu ou non.</summary>
    public event Action<Lieu> Atteint; public event Action<int> Entre;
    Monde _m; Globe _g; float _t; int _region = -1, _candidate = -1; float _tRegion;

    public int RegionCourante => _region;

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; Carnet = new Carnet(_g.P.Param); Carnet.F.TotalLieux = _g.P.Lieux.Count;
        // Un carnet d'une autre version peut nommer des lieux qui n'existent plus.
        Carnet.Lieux.RemoveWhere(i => i < 0 || i >= _g.P.Lieux.Count); Carnet.Regions.RemoveWhere(i => i < 0 || i >= _g.P.Regions.Count);
        _g.Decouverts = Carnet.Lieux;
        Carte = new Carte { Name = "Carte" }; AddChild(Carte); Carte.Prepare(m, this);
        Compteur();
    }

    void Compteur() => _m.Hud.Compteur($"{Carnet.Lieux.Count} / {_g.P.Lieux.Count} lieux");

    /// <summary>À chaque image, après la marche.</summary>
    public void Suit(float dt)
    {
        _t -= dt; _tRegion += dt; if (_t > 0) return; _t = 0.15f; SuitMilieu(0.15f);
        var p = _m.Joueur.GlobalPosition;
        var r = _g.P.Regions.IndexOf(_g.P.RegionAt(_g.Ici(p)));
        if (r != _candidate) { _candidate = r; _tRegion = 0; }
        if (_candidate != _region && (_tRegion > 0.8f || _region < 0))
        {
            _region = _candidate; bool neuve = Carnet.Regions.Add(_region); var q = _g.P.Regions[_region];
            if (!SousLaMer) _m.Hud.AnnonceZone(Biomes.Nom(q.Zone), $"Région de {q.Nom}");
            if (neuve) Carnet.Enregistre();
            Entre?.Invoke(_region);
        }
        if (_g.Touche(p, 6f, _m.Aventure?.Lieux) is { } l) { Decouvre(l); Atteint?.Invoke(l); }
    }

    void Decouvre(Lieu l)
    {
        if (!Carnet.Lieux.Add(l.Id)) return;
        Carnet.Enregistre(); Compteur();
        _m.Hud.Decouverte(l.Nom, l.Recit, $"{Carnet.Lieux.Count} sur {_g.P.Lieux.Count}");
        Trouve?.Invoke(l);
    }
}

/// <summary>Carte : la planète telle qu'on la connaît, qui tourne sous la souris. Les régions jamais vues restent grises.</summary>
public partial class Carte : CanvasLayer
{
    Monde _m; Exploration _x; ApercuGlobe _globe; Camera3D _cam; SubViewport _vue; Calque _calque; Label _titre, _bilan, _survol; DirectionalLight3D _lampe;
    float _lacet, _tangage, _dist = 3.6f; bool _glisse; int _connues = -1; Vector2 _souris;
    public bool Ouverte => Visible;
    public ApercuGlobe Globe => _globe;

    public void Prepare(Monde m, Exploration x) { _m = m; _x = x; }

    public override void _Ready()
    {
        Layer = 8; Visible = false; ProcessMode = ProcessModeEnum.Always;
        var fond = new ColorRect { Color = new Color(0.012f, 0.015f, 0.02f, 0.94f) }; fond.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(fond);
        var cadre = new SubViewportContainer { Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore }; cadre.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(cadre);
        _vue = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled }; cadre.AddChild(_vue);
        var s = _lampe = new DirectionalLight3D { LightColor = new Color(1f, 0.94f, 0.84f), LightEnergy = 1.7f }; _vue.AddChild(s); s.LookAtFromPosition(new Vector3(0.45f, 0.5f, 0.9f), Vector3.Zero);
        _vue.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.5f, 0.56f, 0.66f), AmbientLightEnergy = 0.7f, TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 2.2f } });
        _globe = new ApercuGlobe(); _vue.AddChild(_globe); _globe.AirVisible = false;
        _cam = new Camera3D { Fov = 36, Near = 0.02f, Far = 40 }; _vue.AddChild(_cam); _cam.MakeCurrent();
        _calque = new Calque { C = this, MouseFilter = Control.MouseFilterEnum.Ignore }; _calque.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(_calque);
        _titre = Hud.Texte(38, 10, new Color(0.96f, 0.94f, 0.88f)); _titre.Position = new Vector2(48, 36); AddChild(_titre);
        _bilan = Hud.Texte(18, 1, new Color(0.72f, 0.71f, 0.67f)); _bilan.Position = new Vector2(50, 92); AddChild(_bilan);
        _survol = Hud.Texte(21, 1, new Color(0.96f, 0.94f, 0.88f)); _survol.HorizontalAlignment = HorizontalAlignment.Center; _survol.SetAnchorsPreset(Control.LayoutPreset.BottomWide); _survol.OffsetTop = -84; _survol.OffsetBottom = -54; AddChild(_survol);
        var aide = Hud.Texte(15, 1, new Color(0.86f, 0.85f, 0.80f)); aide.Text = "○  lieu entrevu     ●  lieu découvert     Glisser  tourner     Molette  approcher     M ou Échap  fermer"; aide.HorizontalAlignment = HorizontalAlignment.Center; aide.SetAnchorsPreset(Control.LayoutPreset.BottomWide); aide.OffsetTop = -44; aide.OffsetBottom = -18; AddChild(aide);
    }

    public void Montre(bool oui)
    {
        Visible = oui; _vue.RenderTargetUpdateMode = oui ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; _glisse = false; _survol.Text = "";
        if (!oui) return;
        var p = _m.Globe.P; var c = _x.Carnet; _titre.Text = p.Param.Nom.ToUpperInvariant();
        _bilan.Text = $"{c.Regions.Count} {(c.Regions.Count > 1 ? "régions vues" : "région vue")} sur {p.Regions.Count}\n{c.Lieux.Count} {(c.Lieux.Count > 1 ? "lieux découverts" : "lieu découvert")} sur {p.Lieux.Count}{Heures.Dit(_m.Ambiance)}{Seigneur.Bilan(c.F)}{Secrets.Bilan(c.F)}";
        var d = _m.Globe.Ici(_m.Joueur.GlobalPosition); _lacet = Mathf.Atan2(d.X, d.Z); _tangage = Mathf.Clamp(Mathf.Asin(d.Y) - 0.15f, -1.3f, 1.3f);
        if (_connues != c.Regions.Count) { _connues = c.Regions.Count; _globe.Connues = c.Regions.ToHashSet(); _ = _globe.Montre(p.Param.Copie(), 72); }
        Cadre();
    }

    void Cadre()
    {
        _globe.Tourne.Basis = new Basis(Vector3.Right, _tangage) * new Basis(Vector3.Up, -_lacet);
        _cam.Position = new Vector3(0, 0, _dist);
        // La carte est éclairée à l'heure du lieu qu'on y regarde.
        if (_m.Ambiance.Heures is { Active: true } h)
        {
            var (vers, nuit) = h.Carte(_globe.Tourne.Basis.Inverse() * Vector3.Back); _lampe.LookAtFromPosition(vers * 3f, Vector3.Zero);
            _lampe.LightEnergy = Mathf.Lerp(1.7f, 0.85f, nuit); _lampe.LightColor = new Color(1f, 0.94f, 0.84f).Lerp(new Color(0.60f, 0.74f, 1f), nuit);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e is InputEventKey { Pressed: true, Echo: false } k && (Core.Clavier.Est(k, Key.M) || k.PhysicalKeycode == Key.Escape)) { GetViewport().SetInputAsHandled(); _m.OuvreCarte(false); return; }
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Left) _glisse = b.Pressed;
            if (b.Pressed && b.ButtonIndex == MouseButton.WheelUp) _dist = Mathf.Max(1.8f, _dist * 0.93f);
            if (b.Pressed && b.ButtonIndex == MouseButton.WheelDown) _dist = Mathf.Min(5f, _dist * 1.075f);
        }
        if (e is InputEventMouseMotion m)
        {
            _souris = m.Position;
            if (_glisse) { float vif = 0.0042f * (_dist - 0.9f) / 2.4f; _lacet -= m.Relative.X * vif; _tangage = Mathf.Clamp(_tangage + m.Relative.Y * vif, -1.35f, 1.35f); }
        }
    }

    public override void _Process(double delta)
    {
        using var _poste = Chrono.Poste("exploration");
        if (!Visible) return;
        Cadre(); _survol.Text = Nomme(_souris); _calque.QueueRedraw();
    }

    string Nomme(Vector2 e)
    {
        var p = _m.Globe.P; if (_globe.P == null) return "";
        Lieu pres = null; float dm = 16f;
        foreach (var l in p.Lieux) if (Connu(l) && Ecran(l.Dir) is { } q && q.DistanceTo(e) < dm) { dm = q.DistanceTo(e); pres = l; }
        if (pres != null) return _x.Carnet.Lieux.Contains(pres.Id) ? pres.Nom : "Quelque chose, là-bas";
        if (_globe.Vise(_cam, e) is not { } d) return "";
        var r = p.RegionAt(d); return _x.Carnet.Regions.Contains(p.Regions.IndexOf(r)) ? $"{Biomes.Nom(r.Zone)} de {r.Nom}" : "Terres inconnues";
    }

    /// <summary>Un lieu se montre s'il est découvert, ou si sa région a été traversée.</summary>
    bool Connu(Lieu l) => _x.Carnet.Lieux.Contains(l.Id) || _x.Carnet.Entrevus.Contains(l.Id) || _x.Carnet.Regions.Contains(l.Region);

    Vector2? Ecran(Vector3 dir)
    {
        if (_globe.P == null) return null;
        var m = _globe.Tourne.Transform * _globe.Point(dir);
        if ((_globe.Tourne.Basis * dir).Dot((_cam.Position - m).Normalized()) < 0.06f) return null;
        return _cam.UnprojectPosition(m);
    }

    partial class Calque : Control
    {
        public Carte C;
        public override void _Draw()
        {
            if (C._globe.P == null) { DrawString(Ui.Capitales, Size / 2 + new Vector2(-200, 0), "LA CARTE SE DESSINE…", HorizontalAlignment.Center, 400, 14, Ui.OsTerne); return; }
            foreach (var l in C._m.Globe.P.Lieux)
            {
                if (!C.Connu(l) || C.Ecran(l.Dir) is not { } e) continue;
                bool vu = C._x.Carnet.Lieux.Contains(l.Id); var c = vu ? Ui.TurquoiseVif : Ui.Os;
                DrawCircle(e, 7f, new Color(0, 0, 0, 0.6f)); if (vu) DrawCircle(e, 4f, c); else DrawArc(e, 4.5f, 0, Mathf.Tau, 20, c, 1.5f, true);
            }
            if (C._m.Aventure?.Foyer is { } nid && C.Ecran(nid.Dir) is { } en)
            {
                var or1 = new Color(0.95f, 0.72f, 0.38f); DrawCircle(en, 9f, new Color(0, 0, 0, 0.65f)); DrawArc(en, 6f, 0, Mathf.Tau, 24, or1, 2f, true); DrawCircle(en, 2.4f, or1);
                DrawString(Ui.Capitales, en + new Vector2(-60, -14), "NID", HorizontalAlignment.Center, 120, 12, or1);
            }
            // Le nid d'alliés le plus proche, celui que dit la touche N.
            if (C._m.Aventure?.ChezAllies is { } chez && C.Ecran(chez.Dir) is { } ea)
            {
                var vert = Ui.TurquoiseVif; DrawCircle(ea, 8f, new Color(0, 0, 0, 0.65f)); DrawArc(ea, 5f, 0, Mathf.Tau, 24, vert, 2f, true); DrawCircle(ea, 2f, vert); DrawString(Ui.Capitales, ea + new Vector2(-60, -13), "ALLIÉS", HorizontalAlignment.Center, 120, 12, vert);
            }
            var d = C._m.Globe.Ici(C._m.Joueur.GlobalPosition);
            if (C.Ecran(d) is { } j)
            {
                // Flèche du joueur : son cap, projeté sur le globe.
                var av = C._m.Globe.Ici(C._m.Joueur.GlobalPosition + C._m.Joueur.Avant * 12f); var q = C.Ecran(av) ?? j + Vector2.Up; var v = (q - j).Normalized(); if (v == Vector2.Zero) v = Vector2.Up; var n = v.Orthogonal(); var or = new Color(0.98f, 0.72f, 0.30f);
                DrawColoredPolygon(new[] { j + v * 17, j - v * 10 + n * 11, j - v * 5, j - v * 10 - n * 11 }, new Color(0, 0, 0, 0.7f));
                DrawColoredPolygon(new[] { j + v * 13, j - v * 7 + n * 7.5f, j - v * 3, j - v * 7 - n * 7.5f }, or);
            }
        }
    }
}
