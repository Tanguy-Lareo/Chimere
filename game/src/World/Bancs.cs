using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>
/// Bancs de poissons autour de la bête : quelques nuages dont seul le centre est calculé, le reste vit dans le shader. Ils
/// longent le fond, s'écartent, se referment. Purement décoratifs : les proies à prendre sont dans <see cref="Faune"/>.
/// </summary>
public partial class Bancs : Node3D
{
    class Banc { public MultiMeshInstance3D N; public ShaderMaterial M; public Vector3 P, V; public float Cap, Virage, T, Effroi, Horloge, Haut, Attente, Vit; public Sorte S; public bool La; }
    record Sorte(int Nombre, float Taille, Vector3 Forme, float Ronde, float Vitesse, Color Dos, Color Flanc, float Luisant, Func<Milieu, float, bool> Chez, bool Long = false);

    static readonly Sorte[] Sortes =
    {
        new(260, 0.55f, new(4.6f, 2.4f, 4.6f), 1.0f, 0.5f, new(0.13f, 0.20f, 0.24f), new(0.60f, 0.68f, 0.68f), 0, (m, h) => h is > 6f and < 40f),                                                            // pelote argentée
        new(150, 0.50f, new(6.5f, 1.0f, 3.0f), 0.25f, 1.6f, new(0.16f, 0.24f, 0.22f), new(0.56f, 0.60f, 0.50f), 0, (m, h) => h > 3.2f && m != Milieu.Fosse),                                                     // file du plateau
        new(80, 0.62f, new(4.0f, 1.3f, 4.0f), 0.6f, 0.35f, new(0.42f, 0.20f, 0.08f), new(0.66f, 0.42f, 0.16f), 0, (m, h) => m is Milieu.Recif or Milieu.Lagon && h > 2.8f),                                       // poissons du récif
        new(60, 0.70f, new(4.0f, 1.2f, 4.0f), 0.6f, 0.35f, new(0.07f, 0.14f, 0.26f), new(0.22f, 0.36f, 0.46f), 0, (m, h) => m is Milieu.Recif or Milieu.Lagon or Milieu.Varech && h > 2.8f),
        new(9, 3.4f, new(7.5f, 2.6f, 6.0f), 0.15f, 1.9f, new(0.07f, 0.085f, 0.10f), new(0.24f, 0.27f, 0.28f), 0, (m, h) => h > 14f, true),                                                                        // grandes ombres en maraude
        new(90, 0.42f, new(5.0f, 3.2f, 5.0f), 0.5f, 0.3f, new(0.05f, 0.055f, 0.07f), new(0.10f, 0.12f, 0.15f), 1, (m, h) => h > 38f),                                                                             // lanternes du grand noir
    };

    const int Nombre = 6; readonly List<Banc> _b = new(); Monde _m; Globe _g; readonly Random _r = new(41); float _tCherche; int _suivant;
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);
    public int Presents { get { int n = 0; foreach (var b in _b) if (b.La) n++; return n; } }

    public void Peuple(Monde m) { _m = m; _g = m.Globe; Name = "Bancs"; if (_g != null) _g.Rejoints += () => { foreach (var b in _b) { b.La = false; b.N.Visible = false; b.Attente = 0; } _tCherche = 0; _presse = Nombre; }; _presse = Nombre; }
    int _presse;

    static Mesh _petit, _grand;
    static Mesh Poisson(bool long_)
    {
        ref Mesh m = ref long_ ? ref _grand : ref _petit; if (m != null) return m; var f = new Facettes(); var c = Colors.White; float h = long_ ? 0.085f : 0.12f, w = long_ ? 0.055f : 0.05f;
        Vector3 nez = new(0, 0, 0.42f), dos = new(0, h, 0.10f), ventre = new(0, -h, 0.08f), g = new(-w, 0, 0.10f), d = new(w, 0, 0.10f), q = new(0, 0, -0.34f), o = new(0, 0, 0.05f);
        foreach (var (a, b) in new[] { (dos, g), (g, ventre), (ventre, d), (d, dos) }) { f.TriDehors(nez, a, b, o, c); f.TriDehors(q, a, b, o, c); }
        f.Tri(q + new Vector3(0, 0, 0.05f), new Vector3(0, h * 1.35f, -0.52f), new Vector3(0, 0, -0.43f), c); f.Tri(q + new Vector3(0, 0, 0.05f), new Vector3(0, 0, -0.43f), new Vector3(0, -h * 1.25f, -0.52f), c); f.Tri(new Vector3(0, h * 0.9f, 0.12f), new Vector3(0, h * 1.75f, -0.06f), new Vector3(0, h * 0.55f, -0.10f), c);
        return m = f.Maillage();
    }

    Banc Cree(Sorte s)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/banc.gdshader") }; m.SetShaderParameter("forme", s.Forme); m.SetShaderParameter("ronde", s.Ronde); m.SetShaderParameter("taille", s.Taille); m.SetShaderParameter("dos", s.Dos); m.SetShaderParameter("flanc", s.Flanc); m.SetShaderParameter("luisant", s.Luisant);
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = Poisson(s.Long), InstanceCount = s.Nombre };
        for (int i = 0; i < s.Nombre; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color(R(0, 1), R(0, 1), R(0, 1), R(0, 1))); }
        float l = s.Forme.Length() * 2.2f + 4f; var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-l, -l, -l, 2 * l, 2 * l, 2 * l), Visible = false }; AddChild(n);
        return new Banc { N = n, M = m, S = s };
    }

    /// <summary>Cherche en mer, autour de la bête, un endroit qui convienne à l'une des sortes.</summary>
    void Installe(bool pres)
    {
        var j = _m.Joueur.GlobalPosition; float a = R(0, Mathf.Tau), l = pres ? R(9f, 46f) : R(42f, 78f); var p = new Vector3(j.X + Mathf.Cos(a) * l, 0, j.Z + Mathf.Sin(a) * l); float fond = -_g.Emerge(p.X, p.Z); if (fond < 3.2f || _g.Mer(p.X, p.Z) < 0.2f && !_g.Salee(p.X, p.Z)) return;
        var mi = _g.P.MilieuAt(_g.Ici(p), out _); int k = _r.Next(Sortes.Length); for (int i = 0; i < Sortes.Length; i++, k = (k + 1) % Sortes.Length) if (Sortes[k].Chez(mi, fond)) break; var s = Sortes[k]; if (!s.Chez(mi, fond)) return;
        Banc b = null; int memes = 0; foreach (var x in _b) { if (x.S == s) { if (x.La) memes++; else b = x; } } if (memes >= 2) return; if (b == null) { b = Cree(s); _b.Add(b); }
        // À portée de vue de la bête : autour de sa profondeur, sans toucher ni fond ni surface.
        float marge = s.Forme.Y * 1.3f + 0.6f, plonge = _m.Joueur.Plonge ? _m.Joueur.Fond : 5f; float y = -Mathf.Clamp(plonge + R(-5f, 5f), Mathf.Min(marge, fond * 0.5f), Mathf.Max(fond - marge, fond * 0.5f));
        b.P = _g.VersPlanete(p with { Y = _g.Eau(p.X, p.Z) + y }); b.Haut = y; b.Cap = R(0, Mathf.Tau); b.Vit = s.Vitesse; b.Effroi = 0; b.La = true; b.N.Visible = true; b.T = R(2, 7); b.Horloge = R(0, 90);
    }

    /// <summary>Captures : pose un banc de cette sorte à cet endroit de la scène.</summary>
    public void Montre(Vector3 p, int sorte)
    {
        var b = Cree(Sortes[sorte]); _b.Add(b); b.P = _g.VersPlanete(p); b.Haut = p.Y - _g.Eau(p.X, p.Z); b.Cap = 1.2f; b.Vit = b.S.Vitesse; b.La = true; b.N.Visible = true; b.T = 9f; b.Horloge = 20f;
    }

    public void Suit(float dt)
    {
        if (_g == null || _m.Joueur is not { } j) return;
        int la = Presents; _tCherche -= dt;
        // Rien à chercher loin de l'eau : la bête est à terre, au sec.
        bool pres = j.ProfondeurEau > 0.5f || _g.Mer(j.GlobalPosition.X, j.GlobalPosition.Z) > 0.01f; float g = Mathf.Max(j.Longueur * 0.5f, 0.6f); var q = j.PositionAffichee + Vector3.Up * j.HauteurCorps * 0.6f;
        if (_tCherche <= 0 && la < Nombre && pres) { _tCherche = 0.35f; for (int i = 0; i < (_presse > 0 ? 24 : 1) && Presents < Nombre; i++) Installe(_presse > 0); _presse = 0; }
        foreach (var b in _b)
        {
            if (!b.La) continue; var p = _g.VersScene(b.P); var e = p - q; float l = e.Length(); if (l > 105f) { b.La = false; b.N.Visible = false; continue; }
            // Peur : la bête est dans le nuage ou fonce dessus.
            float alerte = b.S.Forme.X + 3.5f + j.VitesseSol * 0.9f, but = j.Nage ? Bruit.Lisse(alerte, alerte * 0.45f, l) : 0; b.Effroi = Mathf.Lerp(b.Effroi, but, 1 - Mathf.Exp(-(but > b.Effroi ? 5f : 0.6f) * dt));
            b.T -= dt; if (b.T <= 0) { b.T = R(3, 9); b.Virage = R(-0.35f, 0.35f); }
            b.Cap += b.Virage * dt; if (b.Effroi > 0.12f) b.Cap = Mathf.LerpAngle(b.Cap, Mathf.Atan2(e.X, e.Z), 1 - Mathf.Exp(-2.2f * b.Effroi * dt));
            b.Vit = Mathf.Lerp(b.Vit, b.S.Vitesse + 4.2f * b.Effroi, 1 - Mathf.Exp(-3f * dt)); var v = new Vector3(Mathf.Sin(b.Cap), 0, Mathf.Cos(b.Cap)) * b.Vit;
            // Le fond devant : on remonte ou l'on tourne.
            var d = p + v.Normalized() * (b.S.Forme.X + 3f); float fond = _g.Emerge(d.X, d.Z), marge = b.S.Forme.Y * 1.1f + 0.5f; if (fond > -3f) { b.Cap += 2.4f * dt; v *= 0.3f; }
            float ici = _g.Emerge(p.X, p.Z), bas = Mathf.Max(ici, fond) + marge, y = Mathf.Clamp(b.Haut, Mathf.Min(bas, -marge * 0.8f), -marge * 0.8f), eau = _g.Eau(p.X, p.Z), vy = Mathf.Clamp(y - (p.Y - eau), -1.2f, 1.6f); v.Y = vy;
            p += v * dt; b.V = v; b.P = _g.VersPlanete(p); b.Horloge += dt * (1f + 2.2f * b.Effroi); b.N.GlobalPosition = p;
            b.M.SetShaderParameter("course", v); b.M.SetShaderParameter("effroi", b.Effroi); b.M.SetShaderParameter("horloge", b.Horloge); b.M.SetShaderParameter("joueur", q); b.M.SetShaderParameter("rayon", g);
        }
    }
}
