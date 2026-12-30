using System.Linq;
using Godot;

namespace Chimere.World;

public partial class Sauvage
{
    /// <summary>La bête d'un troupeau vers laquelle elle marche, sans la voir encore ; et pour combien de temps.</summary>
    public Sauvage Piste; public float TPiste;
}

/// <summary>Le monde chasse sans le joueur : de temps en temps une meute affamée quitte sa tanière pour le troupeau voisin.</summary>
public partial class Sauvages
{
    /// <summary>Jusqu'où une meute va chercher un troupeau (m) ; répit de la tanière entre deux grandes chasses (s).</summary>
    const float Flair = 130f; const float RepitMin = 240f, RepitMax = 480f;

    /// <summary>Une gueule seule s'en prend à moins de deux fois sa carrure ; à plusieurs, à bien plus gros.</summary>
    bool ASaTaille(Sauvage s, Sauvage o) => o.E.Vie < s.E.Vie * (0.9f + 0.9f * Mathf.Max(1, s.Nid.Membres.Count(m => m.Vivante && Plat(m.Pos, s.Pos) < 35f)));

    /// <summary>En marche vers un troupeau, ou prête à s'y mettre : en chemin, les petites proies ne la détournent plus.</summary>
    void Quete(Sauvage s)
    {
        if (s.Piste is { } o)
        {
            if (o.Vivante && !o.EnVol && Betes.Contains(o) && (s.TPiste -= Tic) > 0 && Joignable(s, o)) { s.But = o.Pos; Passe(s, Etat.Rentre, 2f); return; }
            s.Piste = null; s.Faim = Mathf.Min(s.Faim, 0.25f); return;
        }
        if (s.E.Regime != Regime.Carnivore || !s.E.Chasse || s.E.Unique || s.Marine || s.Dessous || s.EnVol || s.Allie || s.Faim < 0.3f || s.Souffle < 0.9f || s.Nid.TChasse > 0) return;
        var nid = Place(s.Nid); float mieux = Flair; Sauvage p = null;
        foreach (var q in Betes) if (q.Vivante && !q.Allie && q.E != s.E && q.E.Regime == Regime.Herbivore && !q.Marine && !q.Ailee && ASaTaille(s, q) && Plat(q.Pos, s.Pos) is var d && d < mieux && Plat(q.Pos, nid) < Flair && Joignable(s, q)) { mieux = d; p = q; }
        if (p == null) { s.Nid.TChasse = 8f; return; }   // personne : on reverra dans un moment
        s.Nid.TChasse = R(RepitMin, RepitMax);
        foreach (var m in s.Nid.Membres) if (m.Vivante && !m.Allie && !m.Dessous && (m == s || Plat(m.Pos, s.Pos) < 35f && m.Etat is not (Etat.Traque or Etat.Attaque or Etat.Fuit))) Vise(m, p);
    }

    /// <summary>La chasse au troupeau est lancée : la meute converge, et la tanière s'en tiendra là un moment.</summary>
    void Lance(Sauvage s)
    {
        s.Piste = null; s.Nid.TChasse = Mathf.Max(s.Nid.TChasse, R(RepitMin, RepitMax) * 0.6f); if (s.Bete == null) return;
        foreach (var m in s.Nid.Membres) if (m != s && m.Vivante && !m.Allie && m.E.Chasse && m.Dessous == s.Dessous && Plat(m.Pos, s.Pos) < 30f && m.Etat is Etat.Repos or Etat.Erre or Etat.Rentre && m.Souffle > 0.5f) { m.Bete = s.Bete; m.Joueur = false; m.Proie = null; m.Piste = null; Passe(m, Etat.Traque, s.T); }
    }

    // ---------- Les meutes de passage ----------

    float _tMeute = 90f; Nid _meute; Sauvage _visee; int _reste; Vector3 _dou;   // direction sur la planète : la scène, elle, roule sous le joueur
    /// <summary>Aucune meute de passage (essais).</summary>
    internal bool SansMeute;
    /// <summary>Meutes parties en chasse depuis le début (essais).</summary>
    public int Meutes { get; private set; }

    /// <summary>
    /// Les tanières sont loin des troupeaux, et seules les bêtes proches du joueur vivent : sans cela, les deux ne se rencontreraient jamais sous ses yeux.
    /// De temps en temps, la tanière la plus proche d'un troupeau en vue envoie donc sa meute ; elle arrive de chez elle, à pas de loup, de derrière le troupeau.
    /// Appelé deux fois par seconde.
    /// </summary>
    void EnvoieMeute(bool profond)
    {
        if (_m.Ambiance?.Heures is not { Active: true } h || !Actives || SansMeute) return;   // essais et captures : seulement à la demande
        if (_meute != null)
        {
            if (_visee is not { Vivante: true } || !Betes.Contains(_visee) || _reste <= 0) { _meute = null; return; }
            if (!EnReserve(_meute.E)) { if (_travail?.q.E != _meute.E && !_enCours.Any(q => q.E == _meute.E)) Prepare(_meute.E); return; }
            var ou = _g.VersScene(_dou * _g.P.Rayon) + new Vector3(R(-5f, 5f), 0, R(-5f, 5f)); ou.Y = _g.HeightAt(ou.X, ou.Z); _reste--;
            // Les plus lointaines s'effacent pour lui faire place.
            if (Betes.Count >= MaxBetes && Betes.Where(b => !b.Allie && b.Vivante && !b.E.Unique && b.Nid != _meute && b.Nid != _visee.Nid && Plat(b.Pos, _j.GlobalPosition) > 70f).OrderByDescending(b => Plat(b.Pos, _j.GlobalPosition)).FirstOrDefault() is { } loin) Retire(loin);
            if (_g.Emerge(ou.X, ou.Z) < 0.2f) return; var s = Nait(_meute, ou); s.Faim = 0.7f; Vise(s, _visee); return;
        }
        if ((_tMeute -= h.Nuit > 0.5f ? 0.75f : 0.5f) > 0) return; _tMeute = 6f;   // rien de possible ici : on reverra bientôt
        if (profond || Age < Repit || _m.Survie?.Mort == true) return; var pj = _j.GlobalPosition;
        foreach (var o in Betes.Where(o => o.Vivante && !o.Allie && !o.Ailee && !o.Marine && !o.Dessous && o.E.Regime == Regime.Herbivore && Plat(o.Pos, pj) is > 20f and < 75f).OrderBy(o => Plat(o.Pos, pj)))
        {
            var ici = _g.Ici(o.Pos); var n = Nids.Where(n => n.E.Regime == Regime.Carnivore && n.E.Chasse && !n.E.Unique && n.E.Pays != Zone.Mer && n.Sol == null && n.TChasse <= 0 && n.Effectif > n.Morts && Lien(n.E) < 1f && o.E.Vie < n.E.Vie * (0.9f + 0.9f * Mathf.Min(3, n.Effectif - n.Morts)) && n.Dir.DistanceTo(ici) * _g.P.Rayon < 340f).OrderBy(n => n.Dir.DistanceTo(ici)).FirstOrDefault();
            if (n == null) continue;
            if (n.Membres.Any(m => m.Vivante)) { bool part = false; foreach (var m in n.Membres) if (m.Vivante && !m.Allie && !m.Dessous && m.Etat is not (Etat.Traque or Etat.Attaque or Etat.Fuit) && Plat(m.Pos, o.Pos) < 160f) { Vise(m, o); part = true; } if (!part) continue; Partie(n); return; }
            if (!EnReserve(n.E)) { if (_travail?.q.E != n.E && !_enCours.Any(q => q.E == n.E)) Prepare(n.E); _tMeute = 1f; return; }
            // Elle vient du côté de sa tanière, à défaut de l'autre côté du troupeau, jamais d'où le joueur la verrait naître.
            var de = Place(n) - o.Pos; de.Y = 0; de = de.LengthSquared() > 1f ? de.Normalized() : Vector3.Back; var fond = o.Pos - pj; fond.Y = 0; fond = fond.Normalized();
            foreach (var sens in new[] { de, (de + fond).Normalized(), fond, fond.Rotated(Vector3.Up, 0.7f), fond.Rotated(Vector3.Up, -0.7f) })
                foreach (float l in new[] { 85f, 65f })
                {
                    var q = o.Pos + sens * l; q.Y = _g.HeightAt(q.X, q.Z); float dj = Plat(q, pj); if (dj < 62f || dj > 160f || _g.Emerge(q.X, q.Z) < 0.4f || SousTerre(q)) continue;
                    // Pas de bras de mer sur le chemin.
                    bool sec = true; for (int k = 1; k < 8 && sec; k++) { var e = q.Lerp(o.Pos, k / 8f); sec = _g.Emerge(e.X, e.Z) > -0.5f; } if (!sec) continue;
                    _dou = _g.Ici(q); _meute = n; _visee = o; _reste = Mathf.Min(3, n.Effectif - n.Morts); Partie(n); return;
                }
        }
    }

    void Partie(Nid n) { Meutes++; n.TChasse = R(RepitMin, RepitMax); _tMeute = R(260f, 460f); }
    void Vise(Sauvage s, Sauvage o) { s.Piste = o; s.TPiste = 90f; s.Faim = Mathf.Max(s.Faim, 0.5f); s.Bete = null; s.Proie = null; s.Joueur = false; }
}
