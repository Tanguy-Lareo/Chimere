using System;
using System.Linq;
using Godot;

namespace Chimere.World;

public partial class Sauvage
{
    /// <summary>Prochaine étape dans les galeries (repère de la planète), et le temps avant d'y repenser.</summary>
    public Vector3? Etape; public float TEtape;
    /// <summary>Dernier bruit entendu : d'où il venait (repère de la planète), et depuis quand.</summary>
    public Vector3 Entendu; public float TEntendu = 99f;
    /// <summary>Chemin réel jusqu'au joueur, par les galeries (m).</summary>
    public float Trajet, TPerdue;
    /// <summary>Sous la montagne, à la dernière réflexion.</summary>
    public bool Dessous;
}

/// <summary>
/// Les bêtes sous la montagne : elles suivent les galeries au lieu de viser à travers la roche. L'aveugle ne voit rien et
/// entend tout ; immobile, on n'existe plus pour elle.
/// </summary>
public partial class Sauvages
{
    /// <summary>Nids du dessous : quelques tanières par montagne, ajoutées après tous les autres nids.</summary>
    void PoseTanieres()
    {
        var chasse = Especes.FirstOrDefault(e => e.Grotte && e.Aveugle); var proie = Especes.FirstOrDefault(e => e.Grotte && !e.Aveugle); if (chasse == null || proie == null) return;
        foreach (var m in _g.P.Massifs) foreach (var (q, ch) in m.Tanieres) { var e = ch ? chasse : proie; Nids.Add(new Nid { Id = Nids.Count, Dir = m.Plan.De(q), E = e, Effectif = ch ? 1 : 3, Sol = m.Lit(q, out var c) ? c.F : 0 }); }
    }

    /// <summary>Un nid d'en bas ne s'éveille que si l'on entre ; ceux du dehors attendent que l'on ressorte.</summary>
    bool MemeEtage(Nid n)
    {
        float noir = _g.Dedans(_j.GlobalPosition + Vector3.Up * 0.5f); if (n.Sol == null) return noir < 0.95f; if (noir > 0.02f) return true;
        var ici = _g.Ici(_j.GlobalPosition); return _g.P.PercePres(ici, 30f);
    }

    /// <summary>Tanière proche mais derrière un tournant : on peut y naître sans être vu.</summary>
    bool Cachee(Nid n) => n.Sol != null && _g.Antre_(_j.GlobalPosition + Vector3.Up * 0.5f, out var q, out var e) is { } m && m == _g.P.MassifPres(n.Dir, out var p) && !e.EnVue(q, p) && e.Etape(q, p, out float l) is var _ && l > 18f;

    bool SousTerre(Vector3 p) => _g.P.Massifs.Count > 0 && _g.Dedans(p + Vector3.Up * 0.5f) > 0.05f;

    /// <summary>Distance qu'il faudrait marcher ; infinie si la roche sépare sans passage commode.</summary>
    float Marche(Sauvage s, Vector3 but) { if (!s.Dessous && !SousTerre(but)) return Plat(s.Pos, but); _g.Detour(s.Pos, but, out float l); return l; }

    /// <summary>Remplace la ligne droite par le prochain bout de galerie.</summary>
    Vector3 ParLesGaleries(Sauvage s, Vector3 voulu, float dt)
    {
        s.TEtape -= dt; if (voulu.LengthSquared() < 1.2f) return voulu;
        if (s.TEtape <= 0) { s.TEtape = 0.35f; s.Etape = _g.Detour(s.Pos, s.Pos + voulu, out _) is { } p ? _g.VersPlanete(p) : null; }
        if (s.Etape is not { } e) return voulu; var v = _g.VersScene(e) - s.Pos; v.Y = 0; if (v.Length() < 1f) { s.TEtape = 0; return voulu.Normalized().Lerp(v, 0.5f); } return v;
    }

    /// <summary>L'ouïe de l'aveugle. Le bruit porte par les galeries ; s'arrêter, c'est disparaître.</summary>
    void Ecoute(Sauvage s, ref float dj, ref bool joueur)
    {
        s.TEntendu += Tic; if (!joueur) return; float porte = 2.5f + 34f * _j.Tapage;
        if (s.Trajet < porte) { s.TEntendu = 0; s.Entendu = _g.VersPlanete(_j.GlobalPosition); }
        else if (Plat(s.Pos, _j.GlobalPosition) < 1.2f + s.Rayon) s.TEntendu = 0;   // elle vous est rentrée dedans
        joueur = s.TEntendu < 5f; dj = s.Trajet;
    }

    /// <summary>Où l'aveugle croit que se tient le joueur.</summary>
    Vector3? Ouie(Sauvage s) => s.TEntendu > 5f ? null : s.TEntendu < 0.35f ? _j.GlobalPosition : _g.VersScene(s.Entendu);
}
