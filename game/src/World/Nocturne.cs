using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>Ce que l'heure et le temps font au monde vivant : yeux dans le noir, éclairs au loin, regard des bêtes de nuit, mémoire de l'heure.</summary>
public partial class Nocturne : Node3D
{
    const int Paires = 26; const float Voit = 95f;
    Monde _m; Globe _g; Heures _h; Meteo _w; MultiMesh _mm; MultiMeshInstance3D _n; ShaderMaterial _mat; readonly Random _r = new(41); float _tFoudre = 6f, _tGarde = 90f, _tNote; readonly HashSet<string> _dits = new();
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);
    /// <summary>Paires d'yeux allumées ; éclairs d'orage tombés au loin ; coût du module en millisecondes (essais).</summary>
    public int Allumees { get; private set; } public int Eclairs { get; private set; } public int Images; public double Total;

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; _h = m.Ambiance.Heures; _w = m.Ambiance.Meteo;
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/yeux_nuit.gdshader"), RenderPriority = 6 };
        _mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = Vector2.One, Material = _mat }, InstanceCount = Paires * 2, VisibleInstanceCount = 0 };
        AddChild(_n = new MultiMeshInstance3D { Multimesh = _mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-400, -400, -400, 800, 800, 800), Visible = false });
        if (m.Exploration?.Carnet.F is { } f && f.Heure is { } h) { _h.Phase = Mathf.PosMod(h, 1f); _w.Age = f.AgeCiel; }
    }

    public override void _ExitTree() { if (_h?.Active == true && Heures.Imposee == null && _m.Exploration != null) { Note_(); _m.Exploration.Carnet.Enregistre(); } }
    void Note_() { var f = _m.Exploration.Carnet.F; f.Heure = _h.Phase; f.AgeCiel = _w.Age; }

    public void Suit(float dt)
    {
        if (_h == null) return; long debut = System.Diagnostics.Stopwatch.GetTimestamp();
        // Des yeux faits pour la nuit : le monde y reste lisible plus loin.
        _h.Vue = Mathf.MoveToward(_h.Vue, _m.Joueur.Bete?.Stats.Has("vision_nocturne") == true ? 1 : 0, dt <= 0 ? 1 : dt / 1.5f);
        if (_h.Active) { Yeux(); Dit(dt); if (Heures.Imposee == null && _m.Exploration != null) { Note_(); if ((_tGarde -= dt) <= 0) { _tGarde = 180f; _m.Exploration.Carnet.Enregistre(); } } }
        else if (_n.Visible) _n.Visible = false;
        if (_w.Active) Orage(dt);
        Total += System.Diagnostics.Stopwatch.GetElapsedTime(debut).TotalMilliseconds; Images++;
    }

    // ---------- Yeux ----------

    static readonly Color Fauve = new(1f, 0.38f, 0.05f), Rouge = new(1f, 0.07f, 0.02f), Proie = new(0.26f, 0.66f, 0.34f), Menu = new(0.42f, 0.46f, 0.30f);

    void Yeux()
    {
        float nuit = _h.Nuit * (1 - _m.Ambiance.Noir); if (nuit < 0.05f) { _n.Visible = false; Allumees = 0; return; }
        int k = 0; var cam = _m.Cam.GlobalPosition; float porte = Voit * (1 - 0.55f * Mathf.Max(_w.De(Temps.Brume), _w.De(Temps.Sable))) * (1 + 0.35f * _h.Vue); Allumees = 0;
        void Pose(Vector3 p, float taille, float graine, float face, Color c) { _mm.SetInstanceTransform(k, new Transform3D(Basis.Identity, p)); _mm.SetInstanceColor(k, c); _mm.SetInstanceCustomData(k++, new Color(taille, graine, face, porte)); }
        if (_m.Sauvages != null) foreach (var s in _m.Sauvages.Betes)
        {
            if (k >= Paires * 2 - 1) break; if (!s.Vivante || s.Allie || s.Dessous || s.Marine || s.E.Aveugle || s.C.Walker.Dort || !s.C.Visible) continue; if (s.Pos.DistanceTo(cam) > porte) continue;
            var c = s.E.Regime == Regime.Carnivore ? s.Joueur && s.Etat is Etat.Traque or Etat.Attaque or Etat.Menace ? Rouge : Fauve : s.E.Regime == Regime.Omnivore ? Fauve.Lerp(Proie, 0.5f) : Proie;
            float graine = s.Nid.Id * 0.37f + s.Sens * 0.11f + s.Rayon + s.C.GetInstanceId() % 97 * 0.0103f; graine -= Mathf.Floor(graine); bool vu = false;
            foreach (var cle in Cles) if (k < Paires * 2 && s.C.Parts.TryGetValue(cle, out var o))
            {
                // Un œil ne brille que tourné vers nous.
                var p = o.GlobalPosition; float face = Bruit.Lisse(-0.35f, 0.25f, s.C.GlobalBasis.Z.Normalized().Dot((cam - p).Normalized())); if (face < 0.02f) continue;
                Pose(p, Mathf.Clamp(0.020f + 0.012f * s.C.BodyLength, 0.028f, 0.075f), graine, face, c); vu = true;
            }
            if (vu) Allumees++;
        }
        // Le menu gibier, au ras de l'herbe : c'est aussi un repas qu'on repère.
        if (_m.Faune != null) foreach (var a in _m.Faune.Betes)
        {
            if (k >= Paires * 2 - 1) break; if (a.Aliment != "proie" || a.Absent > 0 || a.Carcasse > 0 || a.Tenue || a.Dessous || a.Noeud == null || a.Pos.DistanceTo(cam) > porte * 0.42f) continue;
            var av = new Vector3(Mathf.Sin(a.Cap), 0, Mathf.Cos(a.Cap)); var p = a.Pos + av * 0.16f * a.Ech + Vector3.Up * 0.17f * a.Ech; float face = Bruit.Lisse(-0.2f, 0.5f, av.Dot((cam - p).Normalized())); if (face < 0.02f) continue; float g = a.Phase * 0.31f; g -= Mathf.Floor(g);
            var co = new Vector3(av.Z, 0, -av.X) * 0.035f; Pose(p + co, 0.014f, g, face * 0.6f, Menu); Pose(p - co, 0.014f, g, face * 0.6f, Menu); Allumees++;
        }
        _mm.VisibleInstanceCount = k; _n.Visible = k > 0; _mat.SetShaderParameter("part", nuit);
    }
    static readonly string[] Cles = { Slots.Yeux, Slots.Yeux + "_R" };

    // ---------- Orage ----------

    /// <summary>Un orage de passage se voit et s'entend, mais ne vise personne : seule la région de foudre frappe.</summary>
    void Orage(float dt)
    {
        float f = _w.De(Temps.Orage); if (f < 0.4f || _m.Dangers == null || _m.Dangers.FoudreSurOrdre || (_tFoudre -= dt) > 0) return; _tFoudre = R(5f, 17f) / f;
        var ici = _g.VersPlanete(_m.Joueur.GlobalPosition).Normalized(); var b = Planete.Base(ici);
        for (int i = 0; i < 6; i++)
        {
            float a = R(0, Mathf.Tau), l = R(170f, 430f); var d = (ici * _g.P.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized(); if (_g.P.RegionAt(d).Zone == Zone.Cristal) continue;
            _m.Dangers.Eclair(d * (_g.P.Rayon + Mathf.Max(0, _g.P.Hauteur(d))), 0.8f); Eclairs++; return;
        }
    }

    // ---------- Un mot, la première fois ----------

    void Dit(float dt)
    {
        if ((_tNote -= dt) > 0 || _m.Ambiance.Noir > 0.3f || _m.Joueur.Plonge) return; _tNote = 1f;
        bool Une(string cle, string texte) { if (!_dits.Add(cle)) return false; _m.Hud.Note(texte); _tNote = 14f; return true; }
        if (_h.Nuit > 0.75f && Une("nuit", _h.Vue > 0.5f ? "La nuit est tombée. Tes yeux sont faits pour elle." : "La nuit est tombée. On chasse, dehors.")) return;
        string t = _w.Fort switch
        {
            Temps.Brume => "La brume te cache. Elle cache aussi le reste.", Temps.Pluie => "La pluie couvre tes pas et lave les odeurs.", Temps.Orage => "L’orage couvre tout : tes pas, et les leurs.",
            Temps.Neige => "La neige étouffe les pas.", Temps.Sable => "Le sable vole : on voit mal, et la soif vient vite.", _ => null,
        };
        if (t != null) Une(_w.Fort.ToString(), t);
    }
}
