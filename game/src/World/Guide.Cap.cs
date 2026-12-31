using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>Ce qui l'attire : un lieu à découvrir, une espèce à apprivoiser, un prédateur à sa mesure.</summary>
public enum Envie { Lieu, Alliance, Chasse }

/// <summary>Ce que le conseil propose, le chemin qui y mène, et ce qu'il en coûte d'y aller puis d'en revenir : de chaque point du chemin, parts de la gourde et de la jauge de faim jusqu'à la prochaine eau et au prochain repas, ceux d'après le but compris.</summary>
public class Cap
{
    public Envie Genre; public Lieu L; public Nid N; public Pistes.Chemin C; public float SoifApres, FaimApres; public float[] Soif, Faim;
    /// <summary>Même repue et la gourde pleine, elle n'en reviendrait pas à coup sûr. Il reste proposé quand plus rien d'autre ne l'est.</summary>
    public bool Loin;
    /// <summary>La plus longue étape sans boire, ou sans manger.</summary>
    public float Pire => Mathf.Max(Soif.Max(), Faim.Max());
    /// <summary>Victoires au moment où ce but est proposé, si c'est une espèce déjà abattue.</summary>
    public int Encore = -1;
    public (Envie, int) Cle => (Genre, L?.Id ?? N.Id);
}

/// <summary>
/// Passé les premiers pas, le conseil dit où aller : d'abord ce que cette bête peut atteindre et dont elle peut revenir, au plus court à pied, à la nage ou en vol selon elle.
/// Tout se cherche hors du fil du jeu. Réglages : Core/Rythme.cs.
/// </summary>
public partial class Guide
{
    /// <summary>Ce que le conseil propose en ce moment, ou rien.</summary>
    public Cap Cap { get; private set; }
    /// <summary>A-t-elle de quoi y aller et en revenir, là, maintenant ?</summary>
    public bool Prete { get; private set; } = true;
    /// <summary>Ce qui lui manque pour partir.</summary>
    public bool ABoire => _aBoire; public bool AManger => _aManger; bool _aBoire, _aManger;
    /// <summary>Essais accélérés : la recherche se fait sur place, sinon le jeu prendrait dix secondes d'avance sur elle. Et ce qu'elle a duré (ms).</summary>
    public static bool Synchrone; public float Duree { get; private set; }
    volatile Cap _capTrouve; volatile bool _capCherche, _capVide; volatile Acces.Eaux _eaux; float _tNeuf, _tPropose, _ecart, _tCap, _tLoin, _tPasse, _tMieux, _tBesoin, _t1, _mieux = 1e9f; Envie _dernier = Envie.Alliance; readonly Dictionary<(Envie, int), float> _ecartes = new(); bool _finCap;

    public override void _ExitTree() => _finCap = true;

    /// <summary>Qui voyage : ce que la recherche a besoin de savoir de la bête.</summary>
    readonly record struct Voyageuse(bool Vole, bool Mer, float Allure, float Nage, float Tient, IReadOnlySet<string> Bouche, Survie S);

    void SuitCap(float dt)
    {
        _t1 += dt; _tCap -= dt; if (_capTrouve is { } t) { _capTrouve = null; if (!Fait(t)) { if (Cap?.Cle != t.Cle) _tPropose = _t1; Cap = t; _mieux = 1e9f; _tMieux = _t1; _tBesoin = 0; } }
        if (_capVide) { _capVide = false; _tCap = 20f; }
        var s = _m.Survie; if (s.Mort || _m.Globe == null) { Cap = null; return; } var ici = _m.Globe.Ici(_m.Joueur.GlobalPosition);
        if (Cap is { } c)
        {
            if (Fait(c)) { _tNeuf = _t1; if (c.Encore >= 0) _ecartes[c.Cle] = _t1 + Rythme.CapOubli; _dernier = c.Genre; Cap = null; _tCap = 1.5f; }
            else
            {
                float ecart = _ecart = Ecart(c, ici, out int k), reste = Reste(c, k) + ecart; if ((_tBesoin -= dt) <= 0) { _tBesoin = 1f; Besoins(c, ici); }
                // Une bête à portée du chemin, sur la route d'un lieu encore loin : le conseil en parle.
                if (c.Genre == Envie.Lieu && Prete && reste > Rythme.CapDetour && _t1 - _tPasse > Rythme.CapRegard && !_capCherche) { _tPasse = _t1; Lance(ici, true); }
                // Partie boire, chassée, ou sur un autre chemin : on refait le compte d'où elle est.
                _tLoin = ecart > 60f ? _tLoin + dt : 0; if (_tLoin > 4f && _tCap <= 0) { _tLoin = 0; Lance(ici); }
                // Aucun progrès depuis longtemps, sans que la soif ou la faim l'explique : ce chemin ne lui convient pas, on lui en montre un autre.
                if (reste < _mieux - 8f || !Prete) { _mieux = reste; _tMieux = _t1; } 
                // Un prédateur bouge, fuit, prend l'eau : on s'en approche sans fin. Passé un temps, le conseil le laisse courir.
                if (_t1 - _tMieux > Rythme.CapPatience || c.Genre == Envie.Chasse && _t1 - _tPropose > Rythme.CapChasse) { _ecartes[c.Cle] = _t1 + Rythme.CapOubli; Cap = null; _tCap = 0; }
            }
        }
        if (Cap == null && !_capCherche && _tCap <= 0) Lance(ici); if (_m.Pistes != null) _m.Pistes.Voulue = Cap != null && !Prete && _aBoire;
    }

    bool Fait(Cap c) => c.Genre switch { Envie.Lieu => _a.Lieux.Contains(c.L.Id), Envie.Alliance => _a.L.F.Alliees.Contains(c.N.E.Id) || c.N.Effectif <= c.N.Morts, _ => (c.Encore >= 0 ? _a.L.F.Victoires > c.Encore : _a.L.F.Abattues.Contains(c.N.E.Id)) || c.N.Effectif <= c.N.Morts };

    float Ecart(Cap c, Vector3 ici, out int k) { float m = 9f; k = 0; for (int i = 0; i < c.C.Pts.Count; i++) if (c.C.Pts[i].DistanceTo(ici) is var d && d < m) { m = d; k = i; } return m * _m.Globe.P.Rayon; }
    /// <summary>Le point du chemin conseillé, « l » mètres devant elle ; rien si elle ne le suit pas, ou s'il finit avant.</summary>
    public Vector3? Devant(float l, out bool suivi) { suivi = false; if (Cap is not { } c) return null; float e = Ecart(c, _m.Globe.Ici(_m.Joueur.GlobalPosition), out int k); if (e > 30f) return null; suivi = true; float R = _m.Globe.P.Rayon; for (int i = k + 1; i < c.C.Pts.Count; i++) { float d = c.C.Pts[i].DistanceTo(c.C.Pts[i - 1]) * R; if (d >= l) return c.C.Pts[i - 1].Lerp(c.C.Pts[i], l / d).Normalized(); l -= d; } return null; }

    float Reste(Cap c, int k) { float l = 0; for (int i = k + 1; i < c.C.Pts.Count; i++) l += c.C.Pts[i].DistanceTo(c.C.Pts[i - 1]); return l * _m.Globe.P.Rayon; }

    /// <summary>Ce qui reste à faire tient-il dans ce qui lui reste ? Un tiers de plus que le compte exact : on ne marche jamais aussi droit.</summary>
    void Besoins(Cap c, Vector3 ici)
    {
        var s = _m.Survie; if (_m.Joueur.Aquatique) { Prete = true; _aBoire = _aManger = false; return; } var v = Qui(); float ecart = Ecart(c, ici, out int k); var z = Biomes.De(_m.Globe.P.ZoneAt(ici)); float t = ecart / Mathf.Max(1f, v.Allure);
        float large = Prete ? 1.2f : 1.3f, soif = large * (Devant(c.Soif) + t * (s.Sobre ? 1f : z?.Soif ?? 1f) * 100f / Rythme.SoifVide / s.SoifMax) + 0.05f, faim = large * (Devant(c.Faim) + t * (z?.Faim ?? 1f) / Rythme.FaimVide) + 0.05f, marge = Prete ? -0.02f : 0.08f;   // une fois dit, on ne change pas d'avis pour un rien
        // Là où l'on boit et broute encore, on regarde déjà l'étape d'après : prévenue passé le dernier brin d'herbe, elle devrait revenir.
        float Devant(float[] l) { float m = l[k], fait = 0; for (int i = k + 1; i < l.Length && (fait += c.C.Pts[i].DistanceTo(c.C.Pts[i - 1]) * _m.Globe.P.Rayon) < 50f; i++) m = Mathf.Max(m, l[i]); return m; }
        _aBoire = s.Soif / s.SoifMax < Mathf.Min(soif + marge, 0.9f); _aManger = s.Faim / s.FaimMax < Mathf.Min(faim + marge, 0.85f); Prete = !_aBoire && !_aManger;
    }

    /// <summary>En route vers ce que le conseil propose, avec de quoi finir et revenir : « l'eau est loin » ne serait qu'un contrordre.</summary>
    bool EnRoute => Cap is { Loin: false } && Prete && _ecart < 30f;

    Voyageuse Qui() { var j = _m.Joueur; bool vole = j.Aisance >= 1f; float allure = vole ? Mathf.Max(3.5f, j.Marche * 1.5f) : j.Aquatique ? j.VitNage : j.Marche * 1.25f; return new(vole, j.Aquatique, allure, vole ? allure : j.VitNage, _m.Survie.TientANage, _m.Survie.Mangeables, _m.Survie); }

    /// <summary>« Quelque chose t’attend à 240 m, sur ta gauche ».</summary>
    string Attire()
    {
        if (Cap is not { } c) return ""; var g = _m.Globe; var ici = g.Ici(_m.Joueur.GlobalPosition); float ecart = Ecart(c, ici, out int k), reste = Reste(c, k) + ecart, fait = 0; int i = k; while (i < c.C.Pts.Count - 1 && fait < 30f) { i++; fait += c.C.Pts[i].DistanceTo(c.C.Pts[i - 1]) * g.P.Rayon; }
        // Le côté est celui du chemin, trente mètres devant : à vol d'oiseau, on finirait au pied d'une paroi.
        string la = _a.Cote(g.VersScene(c.C.Pts[i] * g.P.Rayon)), loin = $"{Mathf.Max(10, Mathf.Round(reste / 10) * 10):0} m";
        if (c.Loin) return $"Tout le reste est loin : {loin}, {la}. Bois et mange avant de partir";
        if (!Prete) return $"Quelque chose t’attend à {loin}, mais la route {(_aBoire && _aManger ? "use : bois et mange" : _aBoire ? "assoiffe : bois" : "affame : mange")} d’abord";
        return c.Genre switch
        {
            Envie.Alliance => $"Des {c.N.E.Nom} vivent à {loin}, {la} : approche sans courir et appelle   (C)",
            Envie.Chasse => $"Des {c.N.E.Nom} chassent à {loin}, {la} : tu es de taille à les abattre   (clic)",
            _ => reste < 25f ? "C’est ici. Approche" : $"Quelque chose t’attend à {loin}, {la}",
        };
    }

    // ---------- Choisir, hors du fil du jeu ----------

    void Lance(Vector3 ici, bool passage = false)
    {
        if (_capCherche) return; _capCherche = true; if (!passage) _tCap = 6f; var g = _m.Globe; var p = g.P; var v = Qui(); var s = _m.Survie; var f = _a.L.F; foreach (var k in _ecartes.Where(x => x.Value < _t1).Select(x => x.Key).ToList()) _ecartes.Remove(k);
        // La route est longue et rien de neuf depuis un moment : un prédateur déjà vaincu une fois fait encore une rencontre.
        bool encore = passage && _t1 - _tNeuf > Rythme.CapVide; int victoires = f.Victoires; var abattues = f.Abattues.ToHashSet(); var vus = _a.Lieux.ToHashSet(); var hors = _ecartes.Keys.ToHashSet(); var lieux = passage ? new() : p.Lieux.Where(l => l.Fond == null && l.Marin == v.Mer && !vus.Contains(l.Id) && !hors.Contains((Envie.Lieu, l.Id))).ToList();
        var nids = f.Generation < 2 || _m.Sauvages == null ? new() : _m.Sauvages.Nids.Where(n => n != _a.Foyer && n.Sol == null && n.Effectif > n.Morts && !n.E.Unique && !n.E.Grotte && (p.Altitude(n.Dir) < 0) == v.Mer && (v.Vole || n.E.Stats.Aisance < 1f)).Select(n => (n, e: Pour(n.E))).Where(x => x.e is { } e && !hors.Contains((e, x.n.Id))).Select(x => (x.n, x.e.Value)).ToList();
        float penche = _dernier == Envie.Lieu ? Rythme.CapRencontre : Rythme.CapExplore; var durs = g.Encombrement().Where(o => o.r > 2.5f).ToList();
        var t0 = Time.GetTicksUsec(); var tache = Task.Run(() =>
        {
            Cap c = null; try { c = Choisit(p, ici, v, lieux, nids, vus, penche, durs, passage); if (c is { Genre: Envie.Chasse } && abattues.Contains(c.N.E.Id)) c.Encore = victoires; } catch (Exception e) { GD.PushError("cap : " + e); }
            if (!_finCap) { if (c != null) _capTrouve = c; else if (!passage) _capVide = true; } Duree = (Time.GetTicksUsec() - t0) / 1000f; _capCherche = false;
        });
        if (Synchrone) tache.Wait();
        // À apprivoiser, à abattre, ou ni l'un ni l'autre.
        Envie? Pour(Espece e) => e.Humeur != Humeur.Predatrice ? f.Alliees.Contains(e.Id) || _m.Sauvages.Lien(e) <= -0.3f ? null : Envie.Alliance : !encore && f.Abattues.Contains(e.Id) || _m.Sauvages.Lien(e) > 0.5f || e.Vie * e.Degats > s.VieMax * s.Degats * 0.8f ? null : Envie.Chasse;
    }

    Cap Choisit(Planete p, Vector3 ici, Voyageuse v, List<Lieu> lieux, List<(Nid n, Envie e)> nids, HashSet<int> vus, float penche, List<(Vector3 p, float r)> durs, bool passage)
    {
        var eaux = v.Mer ? (_eaux ??= new Acces.Eaux(p)).Depuis(ici) : null; Cap mieux = null, loin = null; float R = p.Rayon; Func<Vector2, bool> gene = v.Mer || v.Vole ? null : Gene(p, ici, vus, durs);
        lieux = lieux.Where(l => l.Dir.DistanceTo(ici) * R < Rythme.CapPortee * 1.4f).OrderBy(l => eaux?.Jusqu(l.Dir) ?? l.Dir.DistanceTo(ici)).ToList(); IEnumerable<(Lieu l, Pistes.Chemin c)> routes;
        if (eaux != null) routes = lieux.Take(6).Select(l => (l, Fil(p, eaux.Chemin(l.Dir)))); else if (v.Vole) routes = lieux.Take(6).Select(l => (l, Droit(p, ici, l.Dir)));
        else { var buts = lieux.SelectMany(l => Acces.Buts(l).Select(b => (l, b))).ToList(); routes = buts.Count == 0 ? Enumerable.Empty<(Lieu, Pistes.Chemin)>() : Acces.Premiers(p, ici, buts.Select(b => b.b).ToList(), 8f, 8, 5f, 60000, gene, i => buts[i].l.Id).Select(r => (buts[r.but].l, Fil(p, r.pts))); }
        // Le premier dont elle revient ; à défaut, celui dont la plus longue étape est la plus courte. Ce qu'aucune gourde ne tient, on n'y envoie personne.
        // L'eau ralentit : c'est le temps du trajet qui compte, pas sa longueur.
        float Temps(Pistes.Chemin c) { float t = 0; for (int i = 1; i < c.Pts.Count; i++) t += c.Pts[i].DistanceTo(c.Pts[i - 1]) * R / Mathf.Max(1f, !v.Vole && p.Altitude(c.Pts[i]) < -0.25f ? Mathf.Min(v.Nage, v.Allure) : v.Allure); return t; }
        foreach (var (l, c) in routes.Where(r => r.Item2 != null).OrderBy(r => Temps(r.Item2))) { var cap = Compte(p, v, new Cap { Genre = Envie.Lieu, L = l, C = c }); if (!cap.Loin) { mieux = cap; break; } if (cap.Pire < Rythme.CapPerdu && (loin == null || cap.Pire < loin.Pire)) loin = cap; }
        // Une bête toute proche, plutôt qu'un lieu lointain ; après un lieu, elle passe plus volontiers devant.
        float max = passage ? Rythme.CapDetour : Mathf.Min(mieux == null ? 1e9f : mieux.C.Long * (mieux.C.Long > Rythme.CapLongue ? Mathf.Max(penche, 0.8f) : penche), Mathf.Max(Rythme.CapRencontreLoin, mieux?.C.Long * 0.6f ?? 0)); var pres = nids.Where(n => n.n.Dir.DistanceTo(ici) * R < max).OrderBy(n => n.n.Dir.DistanceTo(ici)).Take(8).ToList();
        if (pres.Count > 0)
        {
            IEnumerable<((Nid n, Envie e) n, Pistes.Chemin c)> vers = eaux != null ? pres.Take(3).Select(n => (n, Fil(p, eaux.Chemin(n.n.Dir)))) : v.Vole ? pres.Take(3).Select(n => (n, Droit(p, ici, n.n.Dir))) : Acces.Premiers(p, ici, pres.Select(n => n.n.Dir).ToList(), 14f, 3, 6f, 9000, gene).Select(r => (pres[r.but], Fil(p, r.pts)));
            foreach (var (n, c) in vers) if (c != null && c.Long < max && Compte(p, v, new Cap { Genre = n.e, N = n.n, C = c }) is { Loin: false } cap) return cap;
        }
        return mieux ?? loin;
    }

    /// <summary>Ce qui se contourne : les lieux déjà vus, les rochers d'ici, les murs des merveilles.</summary>
    public static Func<Vector2, bool> Gene(Planete p, Vector3 ici, HashSet<int> vus, List<(Vector3 p, float r)> durs)
    {
        float R = p.Rayon; var pl = new Plan(ici, R); var bati = p.Lieux.Where(x => x.Merveille == null && x.Fond == null && !x.Marin && vus.Contains(x.Id) && x.Dir.DistanceTo(ici) * R > x.Emprise).Select(x => (d: x.Dir, r: x.Emprise * 0.97f / R)).Concat(durs.Select(o => (d: o.p.Normalized(), r: (o.r + 1f) / R)).Where(o => o.d.DistanceTo(ici) > o.r)).Where(o => o.d.DistanceTo(ici) * R < 900f).ToList(); var murs = p.Merveilles?.Toutes.Where(m => !m.Barre(m.Local(ici))).ToList() ?? new();
        // Rangés par cases de vingt mètres : un point ne se compare qu'à ses voisins.
        const float C = 20f; var cases = new Dictionary<(int, int), List<(Vector3 d, float r)>>(); foreach (var o in bati) { var v = pl.Vers(o.d); int n = Mathf.CeilToInt(o.r * R * 1.25f / C), x = Mathf.FloorToInt(v.X / C), y = Mathf.FloorToInt(v.Y / C); for (int a = -n; a <= n; a++) for (int b = -n; b <= n; b++) { if (!cases.TryGetValue((x + a, y + b), out var l)) cases[(x + a, y + b)] = l = new(); l.Add(o); } }
        return q => { var d = pl.De(q); if (cases.TryGetValue((Mathf.FloorToInt(q.X / C), Mathf.FloorToInt(q.Y / C)), out var pres)) foreach (var (o, r) in pres) if (o.DistanceTo(d) < r) return true; foreach (var m in murs) if (m.Dir.DistanceTo(d) * R < m.Rayon && m.Barre(m.Local(d))) return true; return false; };
    }

    static Pistes.Chemin Fil(Planete p, List<Vector3> pts) { if (pts is not { Count: > 1 }) return null; var c = new Pistes.Chemin { Pts = pts, But = pts[^1] }; for (int i = 1; i < pts.Count; i++) c.Long += pts[i].DistanceTo(pts[i - 1]) * p.Rayon; return c; }
    static Pistes.Chemin Droit(Planete p, Vector3 a, Vector3 b) { int n = Mathf.Max(2, Mathf.CeilToInt(a.DistanceTo(b) * p.Rayon / 12f)); return Fil(p, Enumerable.Range(0, n + 1).Select(i => a.Slerp(b, i / (float)n).Normalized()).ToList()); }

    /// <summary>Ce qu'il en coûte d'y aller et d'en revenir. Trop d'eau à nager d'une traite, ou une étape que même la gourde pleine ne passe qu'à grand-peine : le but est loin.</summary>
    static Cap Compte(Planete p, Voyageuse v, Cap c)
    {
        if (v.Mer) { c.Soif = c.Faim = new float[c.C.Pts.Count]; return c; } var but = c.C.But; float bras = 0, pire = 0; for (int i = 1; i < c.C.Pts.Count; i++) { bras = p.Altitude(c.C.Pts[i]) < -1f ? bras + c.C.Pts[i].DistanceTo(c.C.Pts[i - 1]) * p.Rayon : 0; pire = Mathf.Max(pire, bras); }
        c.SoifApres = Pistes.Trouve(p, but, v.Vole, 3) is { } eau ? Pistes.CoutSoif(p, eau, but, v.Allure, v.Nage, v.S) : 1f;
        c.FaimApres = v.Bouche.Contains("proie") || Pistes.Nourrie(p, but, v.Bouche) ? 0f : Pistes.Nourricier(p, but, v.Bouche.ToHashSet(), v.Vole, false, null) is { } mets ? Pistes.Cout(p, mets, but, v.Allure, v.Nage) : 1f;
        (c.Soif, c.Faim) = Pistes.Etapes(p, c.C, v.Allure, v.Nage, v.S, v.Bouche, c.SoifApres, c.FaimApres); if (c.Genre == Envie.Chasse) for (int i = 0; i < c.Soif.Length; i++) { c.Soif[i] += (v.S.Sobre ? 1f : Biomes.De(p.ZoneAt(but))?.Soif ?? 1f) * Rythme.CapPoursuite * 100f / Rythme.SoifVide / v.S.SoifMax; }   // elle ne se laissera pas prendre sur place
        c.Loin = c.Pire > Rythme.CapLoin || pire > (v.Vole ? 160f : v.Tient * 0.7f); return c;
    }
}
