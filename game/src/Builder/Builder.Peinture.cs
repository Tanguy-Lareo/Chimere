using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// Atelier de peinture : état et actions. On peint sur la bête au repos ; seules les images de la toile changent, jamais le
/// maillage. L'interface est dans Builder.Peinture.Interface.cs.
/// </summary>
public partial class Builder
{
    public bool ModePeinture { get; private set; }
    public Outil OutilChoisi { get; private set; } = Outil.Pinceau;
    public bool Pipette { get; private set; }

    Color _c1 = RobesPretes.Nuancier[0], _c2 = RobesPretes.Nuancier[21]; bool _deux = true, _secondeActive;
    float _taille = 0.45f, _force = 1f, _forceMotif = 1f; Bord _bord; Effet _effet; bool _symetrie = true, _unePiece; Matieres _matieres = Matieres.Robe;
    Motif _motif = Motif.Tigre;
    /// <summary>Couche dont on règle les teintes et la forme ; -1 : aucune, les réglages valent pour la prochaine.</summary>
    int _couche = -1;

    Toile.Geste _geste; readonly Dictionary<string, int> _dernier = new(); int _coup; Vector3 _dernierPoint; Vector2 _derniereSouris;
    Vector2? _souris; Vector3[] _pose; bool _aRepeindre; string _apercu;

    public Couche CoucheChoisie => _couche >= 0 && _couche < Blueprint.Peinture.Couches.Count ? Blueprint.Peinture.Couches[_couche] : null;
    Toile Toile => Creature?.Living?.Toile;

    // ------------------------------------------------------------------ entrer, sortir
    public void OuvrePeinture(bool on)
    {
        if (on == ModePeinture || EnCours != Geste.Aucun) return;
        FinitSoudure(); FinTrait(); ModePeinture = on; Pipette = false; _couche = -1; _souris = null; _lastOp = null; Stage.Dessous = on;
        if (on) { Selected = null; ApplyHighlight(); Fige(); }
        else { Efface(); if (_apercu != null) { _apercu = null; Repeint(); } Curseur(null); Creature.Walker.Animated = true; ApplyHighlight(); }
        RefreshAll();
    }

    /// <summary>La bête se tient immobile, comme à l'assemblage : ce qu'on vise est ce qu'on peint.</summary>
    void Fige()
    {
        if (Creature?.Living?.Mesh == null) return;
        Creature.Walker.Animated = false; Creature.Walker.ApplyRestPose(); Creature.Living.Commit(); Creature.Living.PrepareCorne(); _pose = null;
    }

    void Repeint() { _aRepeindre = false; Creature?.Living?.Repeint(Blueprint.Peinture); }

    /// <summary>Change la peinture, avec son pas d'annulation.</summary>
    void ChangePeinture(string op, Action<List<Couche>> f, bool tout = true)
    {
        Note(op); f(Blueprint.Peinture.Couches); _aRepeindre = true; _apercu = null;
        if (tout) RefreshPeinture();
    }

    // ------------------------------------------------------------------ réglages
    public void ChoisitOutil(Outil o) { Pipette = false; if (o != OutilChoisi) _couche = -1; OutilChoisi = o; Efface(); RefreshPeinture(); }
    public void PrendPipette() { Pipette = !Pipette; Efface(); RefreshPeinture(); }

    /// <summary>Teinte active (première ou seconde) ; recolore la couche choisie, s'il y en a une.</summary>
    public void ChoisitTeinte(Color c, bool seconde)
    {
        if (seconde) { _c2 = c; _deux = true; } else _c1 = c;
        if (CoucheChoisie != null) RegleCouche("teinte" + seconde, k => { if (seconde) { k.C2 = c; k.Deux = true; } else k.C1 = c; });
        RefreshPeinture();
    }

    public void Pinceau(float taille, float force = 1f, Bord bord = Bord.Net, Effet effet = Effet.Mat, bool symetrie = true) { (_taille, _force, _bord, _effet, _symetrie) = (taille, force, bord, effet, symetrie); RefreshPeinture(); }

    void RegleCouche(string op, Action<Couche> f, bool tout = false)
    {
        if (CoucheChoisie == null) return; int i = _couche;
        ChangePeinture($"couche:{i}:{op}", l => l[i] = l[i].Avec(f), tout);
    }

    public void ChoisitCouche(int i)
    {
        _couche = i == _couche ? -1 : i; _lastOp = null;
        if (CoucheChoisie is { } c) { _c1 = c.C1; if (c.Outil == Outil.Motif) { _deux = c.Deux; if (c.Deux) _c2 = c.C2; _motif = c.Motif; } _secondeActive = false; }
        RefreshPeinture();
    }

    // ------------------------------------------------------------------ pots, motifs, robes
    Couche Nouvelle(string[] pieces, Matieres sur)
    {
        var c = new Couche { Outil = OutilChoisi, C1 = _c1, C2 = _c2, Force = _forceMotif, Effet = _effet, Miroir = _symetrie, Pieces = pieces, Sur = sur };
        if (OutilChoisi != Outil.Motif) return c;
        var f = Motifs.De(_motif); c.Motif = _motif; c.Deux = f.Teinte2 != null && _deux; (c.Taille, c.Densite, c.Etendue) = Usuel(_motif); return c;
    }

    /// <summary>Réglages de départ d'un motif : ceux qui tombent juste sur la plupart des bêtes.</summary>
    static (float, float, float) Usuel(Motif m) => m switch
    {
        Motif.Tigre => (0.42f, 0.52f, 0.84f), Motif.Zebre => (0.40f, 0.58f, 0.92f), Motif.Rosettes => (0.30f, 0.42f, 0.95f), Motif.Taches => (0.35f, 0.5f, 0.9f), Motif.Pie => (0.45f, 0.45f, 1f), Motif.Girafe => (0.40f, 0.70f, 0.92f),
        Motif.Craquelures => (0.55f, 0.30f, 1f), Motif.Ecailles => (0.45f, 0.55f, 1f), Motif.Marbrure => (0.45f, 0.5f, 1f), Motif.Ventre => (0.5f, 0.4f, 0.70f), Motif.Echine => (0.5f, 0.35f, 1f), Motif.Extremites => (0.5f, 0.4f, 0.30f), Motif.Chaussettes => (0.5f, 0.5f, 0.45f), Motif.Masque => (0.32f, 0.5f, 0.30f), _ => (0.5f, 0.5f, 0.8f),
    };

    bool Place()
    {
        if (Blueprint.Peinture.Couches.Count < Peinture.MaxCouches && Blueprint.Peinture.Touches < Peinture.MaxTouches) return true;
        Toast("La peau ne prend plus la peinture : supprime d’anciennes couches.", true); return false;
    }

    /// <summary>Clique un motif : posé aussitôt sur toute la bête, ou prêt à poser sur la pièce visée.</summary>
    public void ChoisitMotif(Motif m)
    {
        OutilChoisi = Outil.Motif; Pipette = false; _motif = m; _couche = -1;
        if (!_unePiece) Pose(null, _matieres); else RefreshPeinture();
    }

    void Pose(string slot, Matieres sur)
    {
        if (!Place()) return; Efface(); var c = Nouvelle(slot == null ? Array.Empty<string>() : new[] { slot }, sur);
        ChangePeinture(null, l => l.Add(c), false);
        _couche = c.Outil == Outil.Motif ? Blueprint.Peinture.Couches.Count - 1 : -1; RefreshPeinture();
    }

    int _tirage;
    /// <summary>Applique une robe complète. Elle remplace les pots et les motifs ; les coups de pinceau restent par-dessus.</summary>
    public void Enrobe(string nom)
    {
        int g = _tirage++; var robe = RobesPretes.Get(nom); if (robe.Length == 0) return; _couche = -1;
        ChangePeinture(null, l => { l.RemoveAll(c => c.Outil is Outil.Pot or Outil.Motif); l.InsertRange(0, robe.Select(c => c.Avec(k => k.Graine = c.Graine + g))); });
    }

    /// <summary>Remet une robe gardée, telle qu'elle était, coups de pinceau compris. Elle remplace toute la peinture.</summary>
    public void EnrobeDe(string nom)
    {
        var robe = MesRobes.Toutes().FirstOrDefault(r => r.Nom == nom).Couches; if (robe == null) return; var l = MesRobes.Pour(robe, Blueprint).ToList(); _couche = -1;
        if (l.Count == 0) { Toast("Cette robe ne peint que des pièces que cette bête n'a pas.", true); return; }
        ChangePeinture(null, c => { c.Clear(); c.AddRange(l); });
    }

    /// <summary>Garde la peinture actuelle parmi les robes du joueur.</summary>
    public string GardeRobe(string nom)
    {
        if (Blueprint.Peinture.Vide) return null; string n = MesRobes.Garde(nom, Blueprint.Peinture); _mesRobesVues = null; RefreshPeinture();
        Toast(n != null ? $"Robe « {n} » gardée : elle habillera n'importe quelle bête." : "Échec : la robe n'a pas pu être écrite.", n == null); return n;
    }

    public void JetteRobe(string nom) { MesRobes.Jette(nom); _mesRobesVues = null; RefreshPeinture(); }

    public void EffaceTout() { if (Blueprint.Peinture.Vide) return; _couche = -1; ChangePeinture(null, l => l.Clear()); }

    void Retire(int i, int n) { _couche = -1; ChangePeinture(null, l => l.RemoveRange(i, n)); }
    void Montre(int i, int n) { bool v = !Blueprint.Peinture.Couches[i].Visible; ChangePeinture(null, l => { for (int k = i; k < i + n; k++) l[k] = l[k].Avec(c => c.Visible = v); }); }
    /// <summary>Échange un groupe de couches avec son voisin du dessus ou du dessous.</summary>
    void Deplace(int i, int n, int vers, int nVers) { _couche = -1; ChangePeinture(null, l => { var g = l.GetRange(i, n); l.RemoveRange(i, n); l.InsertRange(vers > i ? i + nVers : vers, g); }); }

    // ------------------------------------------------------------------ à la souris
    public void PeintSurvol(Vector2? souris) => _souris = souris;

    (int f, Vector3 repos)? Vise(Vector2 m)
    {
        if (Toile is not { } t) return null; _pose ??= t.Pose(Creature.Living.Pose());
        var cam = Stage.Camera; var inv = Creature.GlobalTransform.AffineInverse();
        return t.Rayon(_pose, inv * cam.ProjectRayOrigin(m), (inv.Basis * cam.ProjectRayNormal(m)).Normalized()) is { } r ? (r.facette, r.repos) : null;
    }

    float RayonPinceau => (Creature?.Living?.Reperes?.Dos ?? 1f) * Mathf.Lerp(0.012f, 0.30f, Mathf.Pow(_taille, 1.7f));

    public void ChangeTaille(int pas) { _taille = Mathf.Clamp(_taille + pas * 0.04f, 0.02f, 1f); RefreshPeinture(); }

    bool _attend;
    /// <summary>Clic sur la bête : prélève, pose un pot ou un motif, ou commence un trait.</summary>
    public void PeintDebut(Vector2 m, bool prelever = false)
    {
        _attend = false; if (Toile is not { } t) return; if (Vise(m) is not { } v) { _attend = !prelever && !Pipette && OutilChoisi is Outil.Pinceau or Outil.Gomme; return; }   // le trait commencera en entrant sur la bête
        var mat = t.F[v.f].Mat;
        if (Pipette || prelever)
        {
            var (c, a) = t.Teinte(v.f); if (a < 0.35f) c = Naturelle(t.F[v.f]);
            Pipette = false; ChoisitTeinte(c, _secondeActive); return;
        }
        _couche = -1;
        if (OutilChoisi is Outil.Pot or Outil.Motif)
        {
            bool corne = mat == Matieres.Corne; if (_unePiece) Pose(t.SlotDe(v.f), corne ? Matieres.Corne : _matieres); else if (OutilChoisi == Outil.Pot) Pose(null, _matieres);
            return;
        }
        if (!Place()) return;
        var k = new Couche { Outil = OutilChoisi, C1 = _c1, Force = _force, Bord = _bord, Effet = OutilChoisi == Outil.Gomme ? Effet.Mat : _effet, Miroir = _symetrie, Sur = mat == Matieres.Corne ? Matieres.Corne : Matieres.Robe };
        _geste = new Toile.Geste(t, k); _dernier.Clear(); _coup = 0; _derniereSouris = m; Touche(v.f, v.repos); _aRepeindre = true;
    }

    /// <summary>Le trait suit la souris, sans trou même si elle va vite.</summary>
    public void PeintVers(Vector2 m)
    {
        if (_attend) PeintDebut(m);
        if (_geste == null || m.DistanceTo(_derniereSouris) < 1.5f) return;
        float pas = Mathf.Max(2f, RayonPinceau * PixelsPerMetre(Creature.GlobalTransform * _dernierPoint) * 0.3f); int n = Mathf.Clamp(Mathf.CeilToInt(m.DistanceTo(_derniereSouris) / pas), 1, 32);
        for (int i = 1; i <= n; i++) if (Vise(_derniereSouris.Lerp(m, (float)i / n)) is { } v) Touche(v.f, v.repos); else _coup += 2;
        _derniereSouris = m; _aRepeindre = true;
    }

    void Touche(int f, Vector3 repos)
    {
        var t = Toile; var c = _geste.C; float r = RayonPinceau; var sous = t.RepereDe(f); bool droite = sous.Paire ? sous.Droite : repos.X < 0; if (_coup > 0 && repos.DistanceTo(_dernierPoint) > 4f * r) _coup++;
        foreach (var s in t.Sous(repos, r, c.Sur))
        {
            if (c.Miroir && s.Paire && s.Droite != droite) continue;   // son reflet la couvre déjà
            int cote = c.Miroir || !s.Paire ? 0 : s.Droite ? -1 : 1; string cle = s.Slot + cote;
            var l = c.Traits.FirstOrDefault(x => x.Piece == s.Slot && x.Cote == cote); if (l == null) c.Traits.Add(l = new Trait { Piece = s.Slot, Sur = s.Id, Cote = cote, R = r / s.Echelle });
            l.P.Add(new Touche(s.Local(repos), s.Sens(t.F[f].Face), !_dernier.TryGetValue(cle, out int d) || d != _coup - 1)); _dernier[cle] = _coup;
            _geste.Ajoute(l, l.P.Count - 1);
        }
        _dernierPoint = repos; _coup++;
    }

    public void PeintFin() { _attend = false; FinTrait(); }

    void FinTrait()
    {
        if (_geste == null) return; var c = _geste.C; _geste = null; if (c.Traits.Count == 0) return;
        ChangePeinture(null, l => l.Add(c));
    }

    /// <summary>Un trait complet, d'un point de l'écran à l'autre (essais et prises de vue).</summary>
    public void Trace(params Vector2[] points) { PeintDebut(points[0]); foreach (var p in points.Skip(1)) PeintVers(p); PeintFin(); }

    Color Naturelle(in Toile.Facette f)
    {
        var c = f.Nature; if (f.Mat != Matieres.Corne && Creature.SkinMaterial.GetShaderParameter("naturel").AsSingle() < 0.5f) c = Blueprint.Tint.SrgbToLinear() * Mathf.Clamp(Mathf.Sqrt(c.Luminance / 0.28f), 0.35f, 1.5f);
        c = (c / 0.72f).LinearToSrgb();   // PIGMENT, dans peinture.gdshaderinc : prélever puis poser redonne la même teinte
        return new Color(Mathf.Clamp(c.R, 0, 1), Mathf.Clamp(c.G, 0, 1), Mathf.Clamp(c.B, 0, 1));
    }

    // ------------------------------------------------------------------ à chaque image
    void Efface() { if (_apercu != null) { _apercu = null; _aRepeindre = true; } }

    void Curseur((Vector3 p, float r)? c)
    {
        if (Creature?.Living == null) return;
        foreach (var m in Creature.Living.Peintes)
        {
            m.SetShaderParameter("curseur", c is { } k ? new Vector4(k.p.X, k.p.Y, k.p.Z, k.r) : Vector4.Zero); m.SetShaderParameter("curseur_double", _symetrie && c?.r > 0);
            m.SetShaderParameter("curseur_teinte", new Color(Pipette || OutilChoisi == Outil.Gomme ? Ui.Os : _c1, Pipette || _geste != null ? 0f : OutilChoisi == Outil.Gomme ? 0.10f : 0.45f));
        }
    }

    public void SuitPinceau()
    {
        if (!ModePeinture || Creature?.Living?.Mesh == null) return;
        if (_attend && _souris is { } e) PeintVers(e);
        if (_geste != null)
        {
            if (_souris is { } m) PeintVers(m);
            if (_aRepeindre) { _aRepeindre = false; Creature.Living.Repeint(_geste); }
            Curseur((_dernierPoint, RayonPinceau)); return;
        }
        var v = _souris is { } s ? Vise(s) : null; bool brosse = OutilChoisi is Outil.Pinceau or Outil.Gomme;
        Curseur(v is { } w && (brosse || Pipette) ? (w.repos, Pipette ? RayonPinceau * 0f + 0.012f : RayonPinceau) : null);
        // Pot et motif : la pièce visée se montre déjà peinte.
        string voulu = null; Matieres sur = _matieres;
        if (v is { } q && !brosse && !Pipette && (_unePiece || OutilChoisi == Outil.Pot))
        {
            if (Toile.F[q.f].Mat == Matieres.Corne && _unePiece) sur = Matieres.Corne;
            voulu = $"{(_unePiece ? Toile.SlotDe(q.f) : "")}|{sur}|{OutilChoisi}|{_motif}|{_c1}|{_c2}|{_effet}|{_forceMotif}";
        }
        if (voulu != _apercu) { _apercu = voulu; _aRepeindre = true; }
        if (!_aRepeindre) return; _aRepeindre = false;
        Creature.Living.Repeint(Blueprint.Peinture, voulu == null ? null : Nouvelle(voulu[0] == '|' ? Array.Empty<string>() : new[] { voulu[..voulu.IndexOf('|')] }, sur));
    }
}
