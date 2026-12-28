using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

/// <summary>Joueur automatique : cherche à manger, évite plus gros que lui, achète des organites. Sert aux essais et aux captures.</summary>
public class Pilote
{
    readonly Ecosysteme _e; readonly Queue<Pose> _courses = new(); Vector2 _erre; float _tErre;
    public Pilote(Ecosysteme e, Regime r)
    {
        _e = e; void A(Organite o, float d) => _courses.Enqueue(new Pose(o, Mathf.DegToRad(d)));
        A(Organite.Cils, 105); if (r != Regime.Algues) A(Organite.Flagelle, 160); A(Organite.Tache, 40); A(Organite.Piquant, 150); A(Organite.Cils, 255); A(Organite.Paroi, 0); A(Organite.Piquant, 215); A(Organite.Toxine, 0); A(Organite.Flagelle, 200); A(Organite.Paroi, 0); A(Organite.Chloroplaste, 0); A(Organite.Piquant, 90); A(Organite.Piquant, 270);
    }

    /// <summary>Achète ce qui est connu et payable ; rend le nombre d'achats.</summary>
    public int Achete()
    {
        int n = 0, tours = _courses.Count;
        while (tours-- > 0) { var p = _courses.Dequeue(); if (_e.Connus.Contains(p.O) && _e.Adn >= Organites.Fiche(p.O).Cout) { _e.Adn -= Organites.Fiche(p.O).Cout; _e.Plan.Poses.Add(p); n++; } else _courses.Enqueue(p); }
        if (n > 0) _e.Refait(); return n;
    }

    public void Decide(float dt)
    {
        var j = _e.Joueur; _e.VeutElan = _e.VeutToxine = false; if (!_e.Vivant) return;
        var fuite = Vector2.Zero; float danger = 0;
        foreach (var b in _e.Betes)
        {
            if (b == j || b.Fond || b.Hote != null) continue; var d = j.Pos - b.Pos; float l = d.Length() - b.R - j.R;
            if (b.E.Conduite == Conduite.Derive && l < 2.2f) fuite += d.Normalized() * 1.2f;
            if (b.E.Conduite is Conduite.Chasse or Conduite.Guette && b.R > j.R * 0.63f) { float w = Mathf.Clamp(1f - l / (b.E.Conduite == Conduite.Chasse ? 8f : 5f), 0, 1); if (w > 0) { fuite += d.Normalized() * w * 2.4f; danger = Mathf.Max(danger, w); } }
        }
        Vector2? but = null; float mieux = 0;
        foreach (var v in _e.Vivres) if (Ecosysteme.Mange(j, v)) { float l = (v.Pos - j.Pos).Length(), s = (v.Valeur + v.Adn * 2) / (l + 2.5f); if (s > mieux) { mieux = s; but = v.Pos; } }
        if (j.T.Regime != Regime.Algues) foreach (var b in _e.Betes) if (b != j && !b.Fond && b.Hote == null && b.E.Conduite != Conduite.Derive && b.R < j.R * 0.62f) { float l = (b.Pos - j.Pos).Length(), s = 9f / (l + 3f) * (b.E.Conduite == Conduite.Fuit ? 0.6f : 1f); if (s > mieux) { mieux = s; but = b.Pos + b.Vit * 0.25f; } }
        _tErre -= dt; if (_tErre <= 0) { _tErre = 5; _erre = new Vector2((float)_e.Rng.NextDouble() * 2 - 1, (float)_e.Rng.NextDouble() - 0.4f); }
        var vers = but is { } q ? (q - j.Bouche).Normalized() : _erre.Normalized(); var c = vers * (1f - danger * 0.75f) + fuite;
        if (j.Pos.Y < Eau.Sol + 3 && c.Y < 0 && danger > 0) c.Y = 0.6f; if (j.Pos.Y > Eau.Surface - 3 && c.Y > 0 && danger > 0) c.Y = -0.6f;
        _e.Consigne = c.LimitLength(1); bool prise = _e.Betes.Any(b => b.Hote == j);
        _e.VeutElan = danger > 0.45f || prise || but is { } t && j.T.Regime != Regime.Algues && (t - j.Pos).Length() is > 2.5f and < 5f && j.Souffle > 70; _e.VeutToxine = danger > 0.6f || prise;
    }
}
