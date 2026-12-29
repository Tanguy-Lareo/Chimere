using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Dangers des biomes spéciaux : lave, eaux brûlantes, geysers, foudre. Chacun se voit et s'annonce ; il ne frappe que là
/// où il se montre. S'occupe aussi des lumières proches (quatre au plus). Les blessures passent par <see cref="Survie.Blesse"/>.
/// </summary>
public partial class Dangers : Node
{
    Monde _m; Globe _g; float _t; readonly Random _rng = new(11);
    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    /// <summary>Dernière atteinte subie (essais) : cause et points perdus depuis le début.</summary>
    public string Derniere { get; private set; } = ""; public float Subi { get; private set; }
    /// <summary>Essais et captures : la foudre ne tombe que sur ordre.</summary>
    public bool FoudreSurOrdre;
    /// <summary>Horloge des geysers.</summary>
    public float Temps { get => _t; set => _t = value; }

    public const float RayonFoudre = 3.6f, PreavisFoudre = 2.3f;

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe;
        for (int i = 0; i < 3; i++) { var l = new OmniLight3D { ShadowEnabled = false, LightEnergy = 0, OmniAttenuation = 1.1f, Visible = false }; _g.AddChild(l); _feux.Add(new Feu { L = l }); }
        _flash = new OmniLight3D { ShadowEnabled = false, LightEnergy = 0, OmniRange = 90f, OmniAttenuation = 0.8f, LightColor = new Color(0.72f, 0.82f, 1f), Visible = false }; _g.AddChild(_flash);
        var c = new CanvasLayer { Layer = 2 }; AddChild(c);
        _voile = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, Material = _matVoile = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/atteinte.gdshader") } }; _voile.SetAnchorsPreset(Control.LayoutPreset.FullRect); c.AddChild(_voile);
        _alerte = Hud.Texte(20, 1, new Color(1f, 0.86f, 0.70f)); _alerte.HorizontalAlignment = HorizontalAlignment.Center; _alerte.SetAnchorsPreset(Control.LayoutPreset.BottomWide); _alerte.OffsetTop = -172; _alerte.OffsetBottom = -140; _alerte.Modulate = new Color(1, 1, 1, 0); c.AddChild(_alerte);
    }

    /// <summary>À chaque image, après la marche et l'ambiance.</summary>
    public void Suit(float dt)
    {
        _t += dt;
        var p = _g.VersPlanete(_m.Joueur.GlobalPosition);
        SuitGeysers(p); SuitFoudre(dt, p); SuitCristal(dt, p); SuitFeux(dt, p); Brule(dt, p);
        _choc = Mathf.Max(0, _choc - dt * 1.6f); _tAlerte -= dt;
        float plaies = _m.Survie?.Plaies / 100f ?? 0, f = Mathf.Max(_choc, plaies * 0.75f);
        _voile.Visible = f > 0.01f; if (_voile.Visible) { _matVoile.SetShaderParameter("force", f); _matVoile.SetShaderParameter("teinte", _teinteChoc); }
        _alerte.Modulate = new Color(1, 1, 1, Mathf.Clamp(_tAlerte * 2f, 0, 1));
    }

    // ---------- Atteintes ----------

    ColorRect _voile; ShaderMaterial _matVoile; Label _alerte; float _choc, _tAlerte; Color _teinteChoc = new(0.9f, 0.25f, 0.05f);

    void Atteint(float points, float choc, Color teinte, string alerte, string cause)
    {
        if (_m.Survie?.Mort == true) return;
        _choc = Mathf.Max(_choc, choc); _teinteChoc = teinte; _alerte.Text = alerte; _tAlerte = 1.6f; Derniere = cause; Subi += points;
        _m.Survie?.Blesse(points, cause);
    }

    void Brule(float dt, Vector3 p)
    {
        var j = _m.Joueur; float alt = p.Length() - _g.P.Rayon;
        if (!_g.P.Brulant(p.Normalized(), out float niveau, out bool lave) || alt > niveau + 0.12f) return;
        if (lave) Atteint(36f * dt, 0.85f, new Color(1f, 0.30f, 0.04f), "La lave te dévore : sors de là", "Dévorée par la lave.");
        else Atteint(12f * dt, 0.45f, new Color(1f, 0.55f, 0.35f), "L’eau est bouillante", "Ébouillantée dans une source.");
    }

    // ---------- Geysers ----------

    /// <summary>Où en est un geyser : avancée de l'annonce (0 à 1), puis force du jet (0 à 1).</summary>
    public static (float avancee, float force) Etat(Geyser g, float t)
    {
        float c = Mathf.PosMod(t + g.Phase, g.Periode), debut = g.Periode - g.Duree, s = c - debut;
        if (s < 0) return (Mathf.Clamp(1 + s / Geyser.Annonce, 0, 1), 0);
        return (1, Bruit.Lisse(0, 0.35f, s) * Bruit.Lisse(g.Duree, g.Duree - 1.1f, s));
    }

    readonly HashSet<Geyser> _touches = new();
    void SuitGeysers(Vector3 p)
    {
        foreach (var q in _g.Geysers)
        {
            var (a, f) = Etat(q.G, _t); q.Avancee = a; q.Force = f;
            // Avant le jet, l'eau tremble et déborde de la bouche.
            float jet = f > 0 ? Mathf.Max(f, 0.05f) : a > 0.25f ? 0.012f + 0.07f * a * (0.5f + 0.5f * Mathf.Sin(_t * 13f)) : 0;
            q.Jet.SetShaderParameter("force", jet); q.Vapeur.SetShaderParameter("part", Mathf.Max(0.12f + 0.5f * a * (f > 0 ? 0 : 1), f)); q.Cercle.SetShaderParameter("avancee", f > 0 ? 1f : a);
            if (f < 0.25f) { _touches.Remove(q.G); continue; }
            if (p.DistanceTo(q.G.Dir * (_g.P.Rayon + q.G.Altitude)) > q.G.Danger + 6f || p.Normalized().DistanceTo(q.G.Dir) * _g.P.Rayon > q.G.Danger || !_touches.Add(q.G)) continue;
            Atteint(42f, 1f, new Color(1f, 0.62f, 0.40f), "Le geyser t’a cueillie", "Ébouillantée par un geyser.");
            _m.Joueur.Velocity += Vector3.Up * 7f;
        }
    }

    // ---------- Foudre ----------

    class Coup { public Vector3 Dir; public float Reste, Apres; public MeshInstance3D Cercle, Traits; public ShaderMaterial Marque, Trait; public Vector3 Cime; public float TTrait; }
    readonly List<Coup> _coups = new();
    class Trait { public MeshInstance3D N; public ShaderMaterial M; public float Age, Force; public Vector3 Dir; }
    readonly List<Trait> _traits = new();
    OmniLight3D _flash; float _tProche = 3f, _tLoin = 1f, _eclat; readonly List<Vector3> _cimes = new(); readonly float[] _w = new float[Biomes.Nb];
    /// <summary>Coups annoncés en cours : direction et temps restant.</summary>
    public IEnumerable<(Vector3 dir, float reste)> Annonces => _coups.Where(c => c.Reste > 0).Select(c => (c.Dir, c.Reste));
    /// <summary>Nombre de coups tombés près de la bête.</summary>
    public int Tombes { get; private set; }

    void SuitFoudre(float dt, Vector3 p)
    {
        _g.P.Poids(p.Normalized(), _w, out _); float orage = _w[(int)Zone.Foudre];
        if (!FoudreSurOrdre)
        {
            // Au loin, l'orage frappe sans cesse : on le voit avant d'y entrer.
            _tLoin -= dt;
            if (_tLoin <= 0)
            {
                _tLoin = R(0.9f, 3.4f) * (orage > 0.5f ? 1f : 1.7f);
                var c = _g.P.Contrees.Where(c => c.Zone == Zone.Foudre).OrderBy(c => c.Plan.Dir.DistanceTo(p.Normalized())).FirstOrDefault();
                if (c != null && c.Plan.Dir.DistanceTo(p.Normalized()) * _g.P.Rayon < 620f)
                    for (int e = 0; e < 12; e++)
                    {
                        float a = R(0, Mathf.Tau), l = 190f * Mathf.Sqrt(R(0, 1)); var d = c.Plan.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l); var q = d * (_g.P.Rayon + _g.P.Hauteur(d));
                        if (q.DistanceTo(p) < 75f || _g.P.RegionAt(d).Zone != Zone.Foudre) continue;
                        Eclair(q, 0.55f); break;
                    }
            }
            // Tout près : d'abord les hauteurs et les aiguilles, jamais sans annonce.
            _tProche -= dt * Bruit.Lisse(0.45f, 0.85f, orage);
            if (_tProche <= 0) { _tProche = R(3.2f, 7.5f); if (Vise(p) is { } v) Annonce(v); }
        }
        for (int i = _coups.Count - 1; i >= 0; i--) { var c = _coups[i]; if (!Avance(c, dt, p)) { c.Cercle.QueueFree(); c.Traits.QueueFree(); _coups.RemoveAt(i); } }
        float plus = 0; Vector3 sens = Vector3.Up;
        for (int i = _traits.Count - 1; i >= 0; i--)
        {
            var t = _traits[i]; t.Age += dt; if (t.Age > 0.42f) { t.N.QueueFree(); _traits.RemoveAt(i); continue; }
            // Le trait bégaie : deux ou trois décharges dans le même canal.
            float f = Scintille(t.Age); t.M.SetShaderParameter("force", f); if (f * t.Force > plus) { plus = f * t.Force; sens = t.Dir; }
        }
        _eclat = Mathf.Max(plus, _eclat - dt * 5f); if (plus > 0) _sensEclat = sens;
        _flash.Visible = _eclat > 0.02f; _flash.LightEnergy = _eclat * 5f;
        _m.Ambiance.Eclair(_eclat * Mathf.Max(Mathf.Max(orage, 0.25f), _m.Ambiance.Meteo is { Active: true } mt ? 0.75f * mt.De(World.Temps.Orage) : 0), (new Basis(Vector3.Up, 0) * (_g.VersScene(_sensEclat) - _m.Joueur.GlobalPosition)).Normalized());
    }
    Vector3 _sensEclat = Vector3.Up;

    static float Scintille(float a) => a < 0.07f ? 1f : a < 0.12f ? 0.25f : a < 0.19f ? 0.9f : a < 0.24f ? 0.15f : 0.55f * Bruit.Lisse(0.42f, 0.24f, a);

    /// <summary>Choisit où frapper : une cime proche, sinon le plus haut de quelques points, bête comprise si elle domine.</summary>
    Vector3? Vise(Vector3 p)
    {
        _cimes.Clear(); _g.Cimes(p, 58f, _cimes); _cimes.RemoveAll(c => c.DistanceTo(p) < 5f);
        if (_cimes.Count > 0 && R(0, 1) < 0.62f) { float haut = _cimes.Max(c => c.Length()); var l = _cimes.Where(c => c.Length() > haut - 9f).ToList(); return l[_rng.Next(l.Count)]; }
        var pl = new Plan(p.Normalized(), _g.P.Rayon); float r = _g.P.Rayon, mieux = p.Length() - 1.2f; Vector3? but = R(0, 1) < 0.5f ? p.Normalized() * (r + _g.P.Altitude(p)) : null;
        if (but == null) mieux = 0;
        for (int i = 0; i < 9; i++) { float a = R(0, Mathf.Tau), l = R(7, 38); var d = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l); float h = r + _g.P.Altitude(d); if (h > mieux && _g.P.RegionAt(d).Zone == Zone.Foudre) { mieux = h; but = d * h; } }
        return but;
    }

    /// <summary>Annonce un coup : cercle au sol, traits ascendants. Il tombe <see cref="PreavisFoudre"/> secondes plus tard.</summary>
    public void Annonce(Vector3 cime)
    {
        var d = cime.Normalized(); var (n, m) = _g.Cercle(d * _g.P.Rayon, d, RayonFoudre, 1f, new Color(0.62f, 0.78f, 1f)); n.Position = d * _g.P.Rayon; _g.AddChild(n);
        var mt = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/eclair.gdshader"), RenderPriority = 7 }; var t = new MeshInstance3D { MaterialOverride = mt, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = d * _g.P.Rayon }; _g.AddChild(t);
        _coups.Add(new Coup { Dir = d, Cime = cime, Reste = PreavisFoudre, Cercle = n, Marque = m, Traits = t, Trait = mt });
    }

    bool Avance(Coup c, float dt, Vector3 p)
    {
        if (c.Reste > 0)
        {
            c.Reste -= dt; float a = 1 - Mathf.Max(0, c.Reste) / PreavisFoudre; c.Marque.SetShaderParameter("avancee", a); c.TTrait -= dt;
            if (c.TTrait <= 0) { c.TTrait = 0.07f; c.Traits.Mesh = Ascendants(c, a); c.Trait.SetShaderParameter("force", 0.35f + 0.75f * a); }
            if (c.Reste > 0) return true;
            Eclair(c.Cime, 1f); Tombes++; c.Traits.Visible = false; c.Apres = 2.6f; c.Marque.SetShaderParameter("avancee", 0f);
            float e = p.Normalized().DistanceTo(c.Dir) * _g.P.Rayon;
            if (e < RayonFoudre) { Atteint(58f, 1f, new Color(0.72f, 0.84f, 1f), "La foudre t’a frappée", "Foudroyée."); _m.Joueur.Velocity += Vector3.Up * 3.5f; }
            else if (e < 9f) _choc = Mathf.Max(_choc, 0.25f);
        }
        c.Apres -= dt; c.Marque.SetShaderParameter("reste", Mathf.Max(0, c.Apres / 2.6f));
        return c.Apres > 0;
    }

    /// <summary>Petits arcs qui montent du sol vers le nuage avant le coup.</summary>
    Mesh Ascendants(Coup c, float a)
    {
        var f = new Ruban(_g.VersPlanete(_m.Cam.GlobalPosition) - c.Traits.Position); var pl = new Plan(c.Dir, _g.P.Rayon); float haut = c.Cime.Length() - _g.P.Rayon - _g.P.Altitude(c.Dir);
        for (int i = 0; i < 6; i++)
        {
            float g = R(0, Mathf.Tau), l = RayonFoudre * R(0.1f, 0.95f); var d = pl.De(new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * l); var q = d * (_g.P.Rayon + _g.P.Altitude(d)) - c.Traits.Position;
            Zigzag(f, q, q + (c.Dir + Alea() * 0.25f) * R(0.5f, 1.1f + 2.6f * a), 0.035f + 0.03f * a, 5, 0.16f);
        }
        if (haut > 2f) for (int i = 0; i < 3; i++) { var q = c.Cime - c.Traits.Position; Zigzag(f, q, q + (c.Dir + Alea() * 0.6f) * R(0.8f, 1.2f + 2.6f * a), 0.05f, 5, 0.18f); }
        return f.Maillage();
    }
    Vector3 Alea() => new(R(-1, 1), R(-1, 1), R(-1, 1));

    /// <summary>La foudre vient de tomber (point de la planète, force).</summary>
    public event Action<Vector3, float> Foudroie;

    /// <summary>Éclair du nuage au sol, à cet endroit de la planète.</summary>
    public void Eclair(Vector3 cible, float force)
    {
        Foudroie?.Invoke(cible, force);
        var haut = cible.Normalized(); var b = Planete.Base(haut); float h = R(105, 135), dist = cible.DistanceTo(_g.VersPlanete(_m.Cam.GlobalPosition)); var de = haut * h + (b.X * R(-1, 1) + b.Z * R(-1, 1)) * 34f;
        var f = new Ruban(_g.VersPlanete(_m.Cam.GlobalPosition) - cible); float ep = 0.34f + dist * 0.0075f;
        var pts = Zigzag(f, de, Vector3.Zero, ep, 60, 0.05f);
        for (int i = 0; i < 13; i++) { int k = _rng.Next(6, 56); var o = pts[k]; var bras = Zigzag(f, o, o + (-de.Normalized() * R(0.3f, 0.9f) + (b.X * R(-1, 1) + b.Z * R(-1, 1)) * 0.85f) * h * R(0.08f, 0.30f) * (1.15f - k / 60f), ep * 0.42f, 14, 0.09f, 0); if (R(0, 1) < 0.5f) Zigzag(f, bras[7], bras[7] + (Alea() - haut * 0.6f) * h * 0.10f, ep * 0.25f, 8, 0.12f, 0); }
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/eclair.gdshader"), RenderPriority = 7 }; m.SetShaderParameter("force", 1f);
        var n = new MeshInstance3D { Mesh = f.Maillage(), MaterialOverride = m, Position = cible, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _g.AddChild(n);
        _traits.Add(new Trait { N = n, M = m, Force = force * Mathf.Lerp(1f, 0.45f, Bruit.Lisse(60, 420, dist)), Dir = cible + haut * 60f });
        if (dist < 160f) _flash.Position = cible + haut * 9f;
    }

    /// <summary>Ligne brisée, par écarts de plus en plus fins autour du segment.</summary>
    Vector3[] Zigzag(Ruban f, Vector3 de, Vector3 a, float large, int n, float ecart, float fin = 0.6f)
    {
        var p = new Vector3[n + 1]; float l = de.DistanceTo(a); var dir = (a - de) / l; var b = Planete.Base(dir); Vector2 o = default, v = default;
        for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = de.Lerp(a, t) + (b.X * o.X + b.Z * o.Y) * Mathf.Min(1, Mathf.Min(t, 1 - t) * 6f); v = v * 0.55f + new Vector2(R(-1, 1), R(-1, 1)); o = (o + v * l * ecart * 0.42f) * 0.93f; }
        for (int i = 0; i < n; i++) f.Segment(p[i], p[i + 1], large * Mathf.Lerp(1, fin, i / (float)n), large * Mathf.Lerp(1, fin, (i + 1f) / n));
        return p;
    }

    /// <summary>Rubans tournés vers l'œil au moment où ils sont faits.</summary>
    class Ruban
    {
        readonly List<Vector3> _v = new(); readonly List<Vector2> _u = new(); readonly List<Color> _c = new(); readonly Vector3 _oeil;
        public Ruban(Vector3 oeil) => _oeil = oeil;
        public void Segment(Vector3 a, Vector3 b, float la, float lb)
        {
            var c = (b - a).Cross(_oeil - a); if (c.LengthSquared() < 1e-9f) return; c = c.Normalized(); var d = (b - a) * 0.06f; a -= d; b += d; la *= 2.2f; lb *= 2.2f;
            void S(Vector3 p, float u) { _v.Add(p); _u.Add(new Vector2(u, 0)); _c.Add(new Color(1, 1, 1, Mathf.Clamp(lb * 6f, 0.25f, 1f))); }
            S(a - c * la, 0); S(b - c * lb, 0); S(b + c * lb, 1); S(a - c * la, 0); S(b + c * lb, 1); S(a + c * la, 1);
        }
        public ArrayMesh Maillage()
        {
            var m = new ArrayMesh(); if (_v.Count == 0) return m; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = _v.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = _u.ToArray(); arr[(int)Mesh.ArrayType.Color] = _c.ToArray(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
    }

    // ---------- Lumières proches ----------

    class Feu { public OmniLight3D L; public Vector3 But; public Color C; public float Portee, Force; public bool Pris; }
    readonly List<Feu> _feux = new(); readonly List<(Vector3 p, Color c, float portee)> _sources = new(); float _tFeux;

    /// <summary>Trois lumières suivent les foyers les plus proches ; elles s'éteignent avant de changer de place.</summary>
    void SuitFeux(float dt, Vector3 p)
    {
        _tFeux -= dt;
        if (_tFeux <= 0)
        {
            _tFeux = 0.25f; _sources.Clear(); _g.Foyers(p, 42f, _sources); _sources.Sort((x, y) => x.p.DistanceSquaredTo(p).CompareTo(y.p.DistanceSquaredTo(p)));
            var pres = new List<(Vector3 p, Color c, float portee)>(); foreach (var s in _sources) { if (pres.Count == 3) break; if (pres.All(o => o.p.DistanceTo(s.p) > 6f)) pres.Add(s); }
            foreach (var f in _feux) { f.Pris = false; int k = pres.FindIndex(s => s.p.DistanceTo(f.But) < 5f); if (k >= 0) { f.But = pres[k].p; f.Pris = true; pres.RemoveAt(k); } }
            foreach (var f in _feux) if (!f.Pris && f.Force < 0.03f && pres.Count > 0) { f.But = pres[0].p; f.C = pres[0].c; f.Portee = pres[0].portee; f.L.Position = f.But; f.Pris = true; pres.RemoveAt(0); }
        }
        foreach (var f in _feux)
        {
            f.Force = Mathf.MoveToward(f.Force, f.Pris ? 1f : 0f, dt * 2.5f); f.L.Visible = f.Force > 0.01f; if (!f.L.Visible) continue;
            f.L.Position = f.L.Position.Lerp(f.But, 1 - Mathf.Exp(-4f * dt)); f.L.LightColor = f.C with { A = 1 }; f.L.OmniRange = f.Portee;
            f.L.LightEnergy = f.Force * (f.C.R > f.C.B ? 2.0f * (0.88f + 0.12f * Mathf.Sin(_t * 5.3f + f.But.X)) : 1.1f); f.L.LightSpecular = f.C.R > f.C.B ? 0.5f : 0.12f;
        }
    }

    /// <summary>Captures : allume tout de suite les lumières voisines.</summary>
    public void Net() { for (int i = 0; i < 3; i++) { _tFeux = 0; SuitFeux(5f, _g.VersPlanete(_m.Joueur.GlobalPosition)); } }
}
