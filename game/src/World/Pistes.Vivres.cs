using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Le pays nourricier. Une petite proie court presque partout, mais qui ne mange que de l'herbe, des fruits, des plantes coriaces ou de la vase traverse des pays entiers
/// où rien ne la nourrit. Sans rien à flairer alentour, elle sent de bien plus loin où cela pousse, par un chemin qu'elle peut suivre, et le conseil l'avertit
/// tant qu'il lui reste de quoi marcher jusque-là.
/// </summary>
public partial class Pistes
{
    /// <summary>Le chemin jusqu'au pays qui nourrit cette bouche, ou rien : elle a de quoi manger ici, ou n'a pas encore faim.</summary>
    public Chemin Vivres { get; private set; }
    volatile Chemin _vivres, _approche; volatile bool _approchent, _vain; Vector3 _dvain; float _tVain; volatile bool _chercheVivres, _sansVivres; Vector3 _dvivres; float _tVivres;

    /// <summary>Part de la jauge de faim sous laquelle il faut avertir : un quart d'ordinaire, davantage si le premier repas est loin.</summary>
    public float FaimSeuil
    {
        get
        {
            if (Vivres == null) return Rythme.FaimAlerte; if (_seuilDe == Vivres && _t0 - _tSeuil < 1f) return _seuil; _seuilDe = Vivres; _tSeuil = _t0;   // relu chaque seconde
            return _seuil = Mathf.Clamp(Rythme.FaimMarge + 1.25f * Cout(_g.P, Vivres, _g.Ici(_j.GlobalPosition), Allure, AllureEau), Rythme.FaimAlerte, Rythme.FaimCherche);
        }
    }

    /// <summary>Part de la gourde sous laquelle il faut avertir : trois dixièmes d'ordinaire, davantage si l'eau que montrent les traces est loin.</summary>
    public float SoifSeuil
    {
        get
        {
            if (Eau == null) return Rythme.SoifAlerte; if (_sSeuilDe == Eau && _t0 - _tsSeuil < 1f) return _sSeuil; _sSeuilDe = Eau; _tsSeuil = _t0;
            return _sSeuil = Mathf.Clamp(Rythme.SoifMarge + 1.25f * CoutSoif(_g.P, Eau, _g.Ici(_j.GlobalPosition), Allure, AllureEau, _m.Survie), Rythme.SoifAlerte, Rythme.SoifSec);
        }
    }
    /// <summary>Part de la gourde sous laquelle les traces se montrent : dès qu'elle ne suffirait plus largement au chemin. Au désert, l'eau la plus proche coûte parfois une gourde presque pleine.</summary>
    public float SoifVue => Eau == null ? Rythme.SoifTraces : Mathf.Clamp(SoifSeuil + 0.15f, Rythme.SoifTraces, Rythme.SoifSec);
    Chemin _seuilDe, _sSeuilDe; float _seuil, _tSeuil, _sSeuil, _tsSeuil;

    /// <summary>De la faim et de la soif, laquelle est la plus entamée au regard du chemin qui reste à faire pour chacune ?</summary>
    public bool FaimPresse(float soif, float faim) => faim / FaimSeuil < soif / SoifSeuil;

    /// <summary>L'allure moyenne d'un long trajet (m/s) : au pas, quelques élans compris.</summary>
    float Allure => _j.Aisance >= 1f ? Mathf.Max(3.5f, _j.Marche * 1.5f) : _j.Aquatique ? _j.VitNage : _j.Marche * 1.25f;
    /// <summary>La même, dans l'eau où l'on perd pied.</summary>
    float AllureEau => _j.Aisance >= 1f ? Allure : _j.VitNage;

    /// <summary>Part de la gourde que coûte la fin d'un chemin à cette allure.</summary>
    public static float CoutSoif(Planete p, Chemin c, Vector3 ici, float allure, float nage, Survie s) => Duree(p, c, ici, allure, nage, d => s.Sobre ? 1f : Biomes.De(p.ZoneAt(d))?.Soif ?? 1f) * 100f / Rythme.SoifVide / s.SoifMax;

    /// <summary>Part de la jauge de faim que coûte la fin d'un chemin à cette allure, selon les pays traversés.</summary>
    public static float Cout(Planete p, Chemin c, Vector3 ici, float allure, float nage) => Duree(p, c, ici, allure, nage, d => Biomes.De(p.ZoneAt(d))?.Faim ?? 1f) / Rythme.FaimVide;

    /// <summary>Durée de la fin d'un chemin (s), chaque pays comptant pour ce qu'il use, et l'eau pour ce qu'on y perd d'allure.</summary>
    static float Duree(Planete p, Chemin c, Vector3 ici, float allure, float nage, Func<Vector3, float> use)
    {
        int k = 0; float m = 9f; for (int i = 0; i < c.Pts.Count; i++) if (c.Pts[i].DistanceTo(ici) is var d && d < m) { m = d; k = i; } float F(Vector3 d) => use(d) / Mathf.Max(1f, p.Altitude(d) < -0.6f ? nage : allure); float l = m * F(ici);
        for (int i = k + 1; i < c.Pts.Count; i++) l += c.Pts[i].DistanceTo(c.Pts[i - 1]) * F(c.Pts[i]); return l * p.Rayon;
    }

    /// <summary>De chaque point d'un chemin, la part de gourde et de faim qu'il faut pour tenir jusqu'à la prochaine eau et au prochain repas de la route, ou de l'après. Une longue marche au bord d'une rivière n'assoiffe personne.</summary>
    public static (float[] soif, float[] faim) Etapes(Planete p, Chemin c, float allure, float nage, Survie s, IReadOnlySet<string> bouche, float soifApres, float faimApres)
    {
        int n = c.Pts.Count; var so = new float[n]; var fa = new float[n]; so[n - 1] = soifApres; fa[n - 1] = faimApres; bool proie = bouche.Contains("proie"), boit = false, mange = proie; float vu = 1e9f;
        for (int i = n - 2; i >= 0; i--)
        {
            var d = c.Pts[i + 1]; float l = c.Pts[i].DistanceTo(d) * p.Rayon, t = l / Mathf.Max(1f, p.Altitude(d) < -0.6f ? nage : allure); var b = Biomes.De(p.ZoneAt(d));
            // Tous les vingt mètres, un regard alentour : une eau douce à portée, ou de quoi manger.
            vu += l; if (vu > 20f && i < n - 2) { vu = 0; boit = Boisson(p, d); mange = proie || Nourrie(p, d, bouche); } else boit = mange = false;
            so[i] = (boit ? 0 : so[i + 1]) + t * (s.Sobre ? 1f : b?.Soif ?? 1f) * 100f / Rythme.SoifVide / s.SoifMax; fa[i] = (mange ? 0 : fa[i + 1]) + t * (b?.Faim ?? 1f) / Rythme.FaimVide;
        }
        return (so, fa);
    }

    /// <summary>De l'eau douce à moins de vingt mètres d'ici, sans paroi à descendre ?</summary>
    public static bool Boisson(Planete p, Vector3 d)
    {
        float h = p.Altitude(d); if (h < -0.1f) return p.EauDouce(d); if (h > 9f) return false; var b = Planete.Base(d);
        foreach (float r in new[] { 9f, 18f }) for (int k = 0; k < 8; k++) { float a = k * Mathf.Tau / 8; var q = (d * p.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * r).Normalized(); if (p.Altitude(q) < -0.1f && h < r * 0.6f && p.EauDouce(q)) return true; }
        return false;
    }

    /// <summary>Rien de ce qu'elle sentait ici ne se rejoint : elle n'y revient pas avant une demi-minute ou quarante mètres.</summary>
    bool Vain(Vector3 ici) => _vain && _t0 - _tVain < 30f && ici.DistanceTo(_dvain) * _g.P.Rayon < 40f;
    float _t0;

    /// <summary>Le plus court chemin à pied vers ce qui se mange alentour, hors du fil du jeu.</summary>
    void Approche(Vector3 ici)
    {
        if (_approchent) return; _approchent = true; _approche = null; var p = _g.P; var mets = Mets().Take(10).Select(m => (d: _g.Ici(m.x), m.quoi)).ToList(); _dvain = ici; _tVain = _t0;
        Task.Run(() =>
        {
            Chemin c = null; try { c = Mene(p, ici, mets); } catch (Exception e) { GD.PushError("approche : " + e); } if (!_fini) { _vain = c == null; _approche = c; } _approchent = false;
        });
    }

    /// <summary>Le chemin vers le plus proche à pied de ces mets, ou rien si aucun ne se rejoint.</summary>
    public static Chemin Mene(Planete p, Vector3 ici, List<(Vector3 d, Flair quoi)> mets)
    {
        float touche = 3.5f / p.Rayon; var l = Acces.Jusqu(p, ici, (d, _) => { foreach (var m in mets) if (m.d.DistanceTo(d) < touche) return true; return false; }, 3f, 9000); if (l == null) return null;
        var m = mets.OrderBy(x => x.d.DistanceTo(l[^1])).First(); l.Add(m.d); var c = new Chemin { Pts = l, But = m.d, Quoi = m.quoi }; for (int i = 1; i < l.Count; i++) c.Long += l[i].DistanceTo(l[i - 1]) * p.Rayon; return c;
    }

    /// <summary>Ce que son flair lui montrerait ici, pour les essais.</summary>
    public Chemin Montre(Vector3 ici) => Mene(_g.P, ici, Mets().Take(10).Select(m => (_g.Ici(m.x), m.quoi)).ToList());

    void Affame(Vector3 ici, float faim, bool vit, float dt)
    {
        _t0 += dt; if (_vivres is { } c) { _vivres = null; Vivres = c; }
        if (_chercheVivres || (_tVivres -= dt) > 0) return; _tVivres = 1f; var s = _m.Survie;
        // Une petite proie se trouve partout ; une bête repue, ou qui a sous le nez de quoi manger, ne cherche pas plus loin.
        if (!vit || faim >= Rythme.FaimCherche || s.Mangeables.Contains("proie") || Pousse(ici) || !Vain(ici) && Repas(ici) != null) { Vivres = null; _sansVivres = false; return; }
        if (Vivres != null ? Ecart(Vivres, ici) <= Rythme.PisteLoin : _sansVivres && ici.DistanceTo(_dvivres) * _g.P.Rayon < 60f) return;
        _chercheVivres = true; _dvivres = ici; var p = _g.P; bool vole = _j.Aisance >= 1f, mer = _j.Aquatique; var bouche = s.Mangeables.ToHashSet(); var durs = mer ? null : Durs(_g, ici);
        Task.Run(() =>
        {
            Chemin t = null; try { t = Nourricier(p, ici, bouche, vole, mer, durs); } catch (Exception e) { GD.PushError("vivres : " + e); }
            if (!_fini) { _sansVivres = t == null; if (t != null) { t.Quoi = Sent(p, t.But, bouche, mer); _vivres = t; } } _chercheVivres = false;
        });
    }

    /// <summary>La bête a-t-elle sous les pattes de quoi brouter ?</summary>
    public bool Pousse(Vector3 ici) => _j.Aquatique ? _m.Survie.HerbeMarine && _m.Survie.Mangeables.Contains("herbe") : _m.Survie.Mangeables.Contains("herbe") && Nourrit(_g.P, ici, _g.P.Altitude(ici), "herbe", false);

    /// <summary>Y a-t-il de quoi nourrir cette bouche en ce point : de quoi brouter, ou un pays à fruits ?</summary>
    public static bool Nourrie(Planete p, Vector3 d, IReadOnlySet<string> bouche) { float h = p.Altitude(d); foreach (var a in bouche) if (a is "herbe" or "fruit" or "plante_coriace" && Nourrit(p, d, h, a, false)) return true; return false; }

    /// <summary>Cet aliment pousse-t-il, ou nage-t-il, en ce point de la planète ?</summary>
    static bool Nourrit(Planete p, Vector3 d, float h, string aliment, bool mer)
    {
        if (mer) return aliment switch { "herbe" => h < -1.5f && p.MilieuAt(d, out _) is Milieu.Herbier or Milieu.Varech, "poisson" => h < -2f, _ => false };
        if (aliment == "vase") return h < -0.15f && h > -1f; if (aliment == "poisson") return h < -0.9f; if (h < 0.3f) return false; var z = p.ZoneAt(d);
        return aliment switch { "herbe" => Biomes.De(z)?.Broute == true, "fruit" => z is Zone.Prairie or Zone.Bosquet or Zone.Jungle, "plante_coriace" => z is Zone.Desert or Zone.Savane, _ => false };
    }

    static Flair Sent(Planete p, Vector3 d, HashSet<string> bouche, bool mer)
    {
        float h = p.Altitude(d); foreach (var (a, f) in new[] { ("herbe", Flair.Herbe), ("fruit", Flair.Fruit), ("plante_coriace", Flair.Fruit), ("poisson", Flair.Poisson), ("vase", Flair.Vase) }) if (bouche.Contains(a) && Nourrit(p, d, h, a, mer)) return f; return Flair.Fruit;
    }

    /// <summary>Le pays le plus proche qui nourrit cette bouche, et le chemin qui y mène. À la marche d'abord ; à la nage si aucun gué n'y conduit.</summary>
    public static Chemin Nourricier(Planete p, Vector3 ici, HashSet<string> bouche, bool vole, bool mer, List<(Vector3 p, float r)> durs)
    {
        var pl = new Plan(ici, p.Rayon); var gene = new Gene(pl, durs); float senti = Rythme.PorteeOdeurFaim / p.Rayon;
        // Les fruits et les plantes coriaces sont semés un par un : ceux d'ici, elle les sentirait déjà. Il faut aller voir plus loin, même sans changer de pays.
        bool But(Vector3 d, float h) { foreach (var a in bouche) if ((a is not ("fruit" or "plante_coriace") || d.DistanceTo(ici) > senti) && Nourrit(p, d, h, a, mer)) return true; return false; }
        List<List<Vector2>> M(float pas, float portee, bool devale = false) => Marche(p, pl, gene, Vector2.Zero, pas, portee, vole, true, devale, But, mer);
        var l = M(7f, 300f) ?? M(12f, 760f) ?? M(20f, Rythme.PorteeVivres) ?? (vole || mer ? null : M(12f, 760f, true)); List<Vector3> pts;
        if (l != null) pts = (vole || mer ? l[0] : Courbe(l[0], p, pl, gene, false)).Select(pl.De).ToList(); else if (vole || mer || (pts = Acces.Jusqu(p, ici, But, 6f, 40000, gene.En) ?? Acces.Jusqu(p, ici, But, 6f, 40000)) == null) return null;
        if (pts.Count < 2) return null; var c = new Chemin { Pts = pts, But = pts[^1] }; for (int i = 1; i < pts.Count; i++) c.Long += pts[i].DistanceTo(pts[i - 1]) * p.Rayon; return c;
    }
}
