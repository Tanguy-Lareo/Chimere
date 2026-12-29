using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

/// <summary>
/// Un joueur imité, pour régler la difficulté et pour l'automate de partie : il ne voit que l'écran, réagit avec un
/// temps de retard, vise à peu près, et ignore ce qui est dangereux tant qu'il n'en a pas souffert. Il ne touche à rien :
/// il dit seulement où il mettrait le curseur, et c'est l'appelant qui bouge la souris.
/// </summary>
public class Humain
{
    readonly Ecosysteme _e; readonly Random _r; readonly bool _novice;
    /// <summary>Temps de réaction (s) et imprécision du curseur (en rayons de sa cellule).</summary>
    readonly float _retard, _flou;
    readonly HashSet<Espece> _craints = new(); readonly Queue<Pose> _courses = new();
    readonly Queue<(float t, Vector2 ou, bool elan, bool toxine)> _file = new();
    float _t, _tPense, _subis; Vector2 _erre = Vector2.Right; float _tErre;

    /// <summary>Où il met le curseur, dans le plan de jeu.</summary>
    public Vector2 Curseur { get; private set; }
    public bool Elan { get; private set; }
    public bool Toxine { get; private set; }

    public Humain(Ecosysteme e, Regime r, bool novice, int graine)
    {
        _e = e; _novice = novice; _r = new Random(graine); (_retard, _flou) = novice ? (0.34f, 0.35f) : (0.20f, 0.12f);
        void A(Organite o, float d) => _courses.Enqueue(new Pose(o, Mathf.DegToRad(d)));
        A(Organite.Cils, 100); A(Organite.Flagelle, 160); A(Organite.Tache, 40); A(Organite.Paroi, 0); A(Organite.Piquant, 140); A(Organite.Toxine, 0); A(Organite.Piquant, 220); A(Organite.Cils, 255); A(Organite.Chloroplaste, 0); A(Organite.Flagelle, 200); A(Organite.Paroi, 0); A(Organite.Piquant, 80); A(Organite.Piquant, 285);
        if (!novice) foreach (var s in new[] { Bestiaire.Lance, Bestiaire.Amibe, Bestiaire.Astre }) _craints.Add(s);
    }

    /// <summary>Prochain organite qu'il achèterait, s'il en a les moyens ; à retirer de la liste une fois posé.</summary>
    public Pose? Envie() { foreach (var p in _courses) if (_e.Connus.Contains(p.O) && _e.Adn >= Organites.Fiche(p.O).Cout && _e.Plan.Nombre(p.O) < Organites.Fiche(p.O).Max) return p; return null; }
    public void Achete(Pose p) { var l = _courses.ToList(); l.Remove(p); _courses.Clear(); foreach (var x in l) _courses.Enqueue(x); }

    static float Bruit(Random r) => (float)(r.NextDouble() + r.NextDouble() - 1);

    public void Vit(float dt)
    {
        _t += dt; if (!_e.Vivant) { Elan = Toxine = false; _file.Clear(); return; }
        // Une blessure apprend ce qui mord.
        if (_e.Subis > _subis + 0.5f) { _subis = _e.Subis; var j = _e.Joueur; if (_e.Betes.Where(b => !b.EstJoueur && !b.Fond).OrderBy(b => (b.Pos - j.Pos).Length() - b.R).FirstOrDefault() is { } b0) _craints.Add(b0.E); }
        _tPense -= dt; if (_tPense <= 0) { _tPense = 0.12f; var (d, el, tox) = Pense(); _file.Enqueue((_t + _retard, d, el, tox)); }
        Elan = Toxine = false; while (_file.Count > 0 && _file.Peek().t <= _t) { var (_, d, el, tox) = _file.Dequeue(); Curseur = d; Elan |= el; Toxine |= tox; }
    }

    (Vector2, bool, bool) Pense()
    {
        var j = _e.Joueur; bool Vu(Vector2 p, float r) { var d = p - j.Pos; return Mathf.Abs(d.X) < 15.5f * j.T.Vue + r && Mathf.Abs(d.Y) < 8.7f * j.T.Vue + r; }
        // Dans l'obscurité, il ne voit que son halo.
        float halo = _e.P.Obscurite > 0.5f ? (j.T.Voit ? 15f : 9.5f) * 0.8f : 99f;
        var fuite = Vector2.Zero; float danger = 0; bool prise = _e.Betes.Any(b => b.Hote == j);
        foreach (var b in _e.Betes)
        {
            if (b == j || b.Fond || b.Hote != null || !Vu(b.Pos, b.R)) continue; var d = j.Pos - b.Pos; float l = d.Length() - b.R - j.R; if (l > halo) continue;
            // Même un novice s'écarte de ce qui est bien plus gros que lui.
            bool gros = b.R > j.R * 1.5f && b.E.Conduite != Conduite.Broute; if (!_craints.Contains(b.E) && !gros) continue;
            if (b.E.Conduite == Conduite.Derive) { if (l < 2.4f) fuite += d.Normalized() * (2.6f - Mathf.Max(0, l)) * 0.8f; continue; }
            if (b.E.Conduite is not (Conduite.Chasse or Conduite.Guette) || b.R < j.R * 0.64f && j.T.Regime != Regime.Algues) continue;
            float w = Mathf.Clamp(1f - l / 7f, 0, 1); if (w > 0) { fuite += d.Normalized() * w * 2.2f; danger = Mathf.Max(danger, w); }
        }
        // Une rayonnée connue sur le chemin : il va manger ailleurs.
        bool Barre(Vector2 q) => _e.Betes.Any(b => b.E.Conduite == Conduite.Derive && !b.Fond && _craints.Contains(b.E) && Vu(b.Pos, 0) && Geometry2D.GetClosestPointToSegment(b.Pos, j.Pos, q).DistanceTo(b.Pos) < b.R * 1.25f + j.R);
        Vector2? but = null; float mieux = 0;
        foreach (var v in _e.Vivres) if (Ecosysteme.Mange(j, v) && Vu(v.Pos, 0)) { float l = (v.Pos - j.Pos).Length(); if (l > halo || Barre(v.Pos)) continue; float s = (0.6f + v.R + v.Adn * 0.8f) / (l + 2f); if (s > mieux) { mieux = s; but = v.Pos; } }
        bool proie = false;
        if (j.T.Regime != Regime.Algues) foreach (var b in _e.Betes) if (b != j && !b.Fond && b.Hote == null && b.E.Conduite != Conduite.Derive && b.R < j.R * (_novice ? 0.8f : 0.62f) && Vu(b.Pos, 0)) { float l = (b.Pos - j.Pos).Length(); if (l > halo || Barre(b.Pos)) continue; float s = 1.6f / (l + 2f); if (s > mieux) { mieux = s; but = b.Pos + b.Vit * 0.15f; proie = true; } }
        _tErre -= 0.12f; if (_tErre <= 0) { _tErre = 4; _erre = Vector2.Right.Rotated((float)_r.NextDouble() * Mathf.Tau); }
        // Rien à craindre : le curseur se pose sur ce qu'il veut manger. Sinon il file devant.
        Vector2 ou; if (danger < 0.05f && fuite == Vector2.Zero) ou = but ?? j.Pos + _erre * j.R * 4;
        else
        {
            var vers = but is { } q ? (q - j.Bouche).Normalized() : _erre; var c = vers * (1f - danger * 0.8f) + fuite;
            if (j.Pos.Y < Eau.Sol + 3 && c.Y < 0 && danger > 0) c.Y = 0.6f; if (j.Pos.Y > Eau.Surface - 3 && c.Y > 0 && danger > 0) c.Y = -0.6f; ou = j.Pos + c.LimitLength(1) * j.R * 5;
        }
        ou += new Vector2(Bruit(_r), Bruit(_r)) * _flou * j.R;
        float dl = but is { } t ? (t - j.Pos).Length() : 99;
        return (ou, danger > 0.5f || prise || proie && dl is > 2f and < 5f && j.Souffle > (_novice ? 30 : 60), j.T.Toxines > 0 && (danger > 0.7f || prise));
    }
}
