using System;
using Godot;

namespace Chimere.World;

/// <summary>Proies du large et des profondeurs : les mêmes poissons qu'au bord, qui descendent, plus quelques espèces à eux.</summary>
public partial class Faune
{
    Mesh _dore, _pale, _calmar, _brun;

    void PeupleLarge(Material solide)
    {
        _dore = Poisson(new Color(0.62f, 0.40f, 0.16f)).Maillage(solide); _pale = Poisson(new Color(0.46f, 0.52f, 0.52f)).Maillage(solide); _brun = Poisson(new Color(0.30f, 0.26f, 0.15f)).Maillage(solide); _calmar = Calmar(new Color(0.42f, 0.16f, 0.17f)).Maillage(solide);
        for (int i = 0; i < 10; i++) Ajoute("poisson", _pale, R(1.2f, 2.3f), null, Zone.Mer);
    }

    /// <summary>Choisit une profondeur : autour de la bête si elle a plongé, sans toucher ni le fond ni la surface.</summary>
    void Etage(Animal a, float x, float z)
    {
        float fond = -_ile.Emerge(x, z); a.Prof = 0.17f; if (fond < 2.6f || _m.Joueur == null) return;
        float plonge = _m.Joueur.Plonge ? _m.Joueur.Fond : 2f; a.Prof = Mathf.Clamp(plonge + R(-4f, 5f), 0.8f, Mathf.Min(fond - 0.7f, 70f)); if (_dore == null) return;
        var m = _m.Exploration?.MilieuSous ?? Milieu.Aucun; ((MeshInstance3D)a.Noeud).Mesh = a.Prof > 24f && a.Ech > 1.2f ? _calmar : m is Milieu.Recif or Milieu.Lagon ? _dore : m == Milieu.Varech ? _brun : _pale;
    }

    /// <summary>Altitude d'un poisson de pleine eau : il suit le relief et plonge ou monte pour fuir.</summary>
    float Nage(Animal a, Vector2 loin, float dt, out float tangage)
    {
        float x = a.Pos.X, z = a.Pos.Z, eau = _ile.Eau(x, z), fond = eau - _ile.HeightAt(x, z), avant = a.Prof;
        if (a.Peur > 0 && _m.Joueur.Plonge) { float dy = a.Pos.Y - (_m.Joueur.GlobalPosition.Y + _m.Joueur.HauteurCorps * 0.6f); a.Prof -= (dy >= 0 ? 1f : -1f) * 1.1f * a.Souffle * dt; }
        else a.Prof += Mathf.Sin(a.Phase * 0.21f) * 0.12f * dt;
        a.Prof = Mathf.Clamp(a.Prof, 0.6f, Mathf.Max(0.6f, fond - 0.45f * a.Ech)); a.Prof = Mathf.MoveToward(avant, a.Prof, 1.8f * dt);
        tangage = Mathf.Clamp((a.Prof - avant) / Mathf.Max(dt * Mathf.Max(a.Vitesse, 0.6f), 1e-4f), -0.6f, 0.6f); return eau - a.Prof;
    }

    /// <summary>Calmar : un manteau en fuseau, deux nageoires, des bras qui traînent. Il nage à reculons, comme il se doit.</summary>
    static Facettes Calmar(Color c)
    {
        var rng = new Random(9); var f = new Facettes(); f.Tube(new[] { new Vector3(0, 0, 0.46f), new Vector3(0, 0, 0.30f), new Vector3(0, 0, 0.02f), new Vector3(0, 0, -0.14f) }, new[] { 0f, 0.055f, 0.085f, 0.06f }, 6, c, rng, 0.08f);
        for (int s = -1; s <= 1; s += 2) { Vector3 a = new(s * 0.03f, 0, 0.42f), b = new(s * 0.18f, 0, 0.30f), d = new(s * 0.05f, 0, 0.18f); f.Tri(a, b, d, Facettes.Nuance(c, 1.15f)); f.Tri(a, d, b, Facettes.Nuance(c, 0.8f)); f.Enveloppe(new[] { new Vector3(s * 0.05f, 0.03f, -0.13f), new Vector3(s * 0.085f, 0, -0.13f), new Vector3(s * 0.05f, -0.03f, -0.13f), new Vector3(s * 0.05f, 0, -0.09f), new Vector3(s * 0.05f, 0, -0.17f) }, (_, _) => new Color(0.75f, 0.72f, 0.55f)); }
        for (int i = 0; i < 8; i++) { float a = i * 0.785f, l = i % 4 == 0 ? 0.62f : 0.36f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); f.Tube(new[] { d * 0.03f - Vector3.Back * 0.15f, d * 0.07f - Vector3.Back * (0.15f + l * 0.5f), d * 0.03f - Vector3.Back * (0.15f + l) }, new[] { 0.016f, 0.010f, 0f }, 3, Facettes.Nuance(c, 0.85f), rng); }
        return f;
    }
}
