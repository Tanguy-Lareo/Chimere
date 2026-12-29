using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>La vie sous la montagne (« --volet=galeries ») : bêtes des tanières, chasse à l'ouïe, alliés, petite faune, atelier, lac, la chose.</summary>
public static class EssaisCreuxVie
{
    public static async Task Lance(Monde mo, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; var p = g.P; var j = mo.Joueur; var v = mo.Sauvages; if (p.Massifs.Count == 0 || v == null) { controle("vie des galeries", false, "pas de massif ou pas de bêtes"); return; }
        var m = p.Massifs.OrderBy(o => o.Plan.Dir.DistanceTo(p.Depart)).First(); v.Actives = true; v.Presse = true; mo.Survie.Insensible = true;
        Vector3 Sc(Vector2 q) { var s = g.VersScene(m.Plan.De(q) * (p.Rayon + 1f)); s.Y = 0; return s; } Vector2 Q(Vector3 s) => m.Plan.Vers(g.Ici(s));
        async Task Va(Vector2 q, Vector2 vers) { m.Lit(q, out var c); g.Rejoint(m.Plan.De(q), m.Plan.De(vers)); j.Place(new Vector3(0, c.F + 0.3f, 0), Mathf.Pi, true); mo.Cam.Cadre(j, g); await images(20); }
        // Reste-t-elle dans le vide d'une galerie, les pieds au bon étage ?
        bool Bien(Vector3 pos, float marge) => g.Dedans(pos + Vector3.Up * 0.5f) > 0 && g.Boyau(pos + Vector3.Up * 0.5f, out var b) && b.Paroi > marge && Mathf.Abs(pos.Y - g.HeightAt(pos.X, pos.Z, pos.Y + 0.5f)) < 0.6f;

        // 1. Le graphe : on va de n'importe où à n'importe où, sans jamais couper par la roche.
        await Va(m.Grande.P, m.Salles[1].P); var e = g.EntraillesDe(m); var r = new Random(3); int trajets = 0, finis = 0; string mal = "";
        for (int i = 0; i < 40; i++)
        {
            var a = e.Reperes[r.Next(e.Reperes.Count)]; var b = e.Reperes[r.Next(e.Reperes.Count)]; trajets++; var de = a; bool ok = true; int n = 0; e.Etape(a, b, out float dit); float fait = 0;
            for (; n < 90 && a.DistanceTo(b) > 0.1f; n++) { var s = e.Etape(a, b, out _); if (!e.EnVue(a, s)) ok = false; fait += a.DistanceTo(s); a = s; } if (ok && n < 90 && fait < dit * 1.15f + 2f) finis++; else mal += $" {de}→{b} ({n} étapes, {fait:0}/{dit:0} m, en vue {ok})";
        }
        controle("trajets par les galeries", finis == trajets, $"{finis} sur {trajets}, {e.Reperes.Count} repères{mal}");

        // 2. Les tanières s'éveillent quand on entre ; tout ce qui y naît est sur le sol du dessous, et y reste.
        var nids = v.Nids.Where(n => n.Sol != null && p.MassifPres(n.Dir, out _) == m).ToList(); var chasse = nids.FirstOrDefault(n => n.E.Aveugle); var proies = nids.FirstOrDefault(n => !n.E.Aveugle);
        controle("tanières", chasse != null && proies != null, $"{nids.Count} : {string.Join(", ", nids.Select(n => $"{n.E.Nom} ({n.E.Regime}, {n.Effectif})"))}"); if (chasse == null || proies == null) return;
        var nc = Q(v.Place(chasse)); int pas = 0, dedans = 0, perdues = 0; float bouge = 0; string ou = "";
        // À l'autre bout du réseau, pour laisser naître sans être vu.
        var loin = m.Salles.Where(o => !o.Fond).OrderByDescending(o => Mathf.Min(o.P.DistanceTo(nc), 60f) - (o.Majeure ? 5 : 0)).First(); await Va(loin.P, m.Grande.P);
        for (int i = 0; i < 1500 && !(nids.Any(n => n.E.Aveugle && n.Membres.Count > 0) && nids.Any(n => !n.E.Aveugle && n.Membres.Count > 0)); i++) await images(1);
        // Deux tanières de chasseurs : n'importe laquelle, celle qui s'est éveillée.
        chasse = nids.FirstOrDefault(n => n.E.Aveugle && n.Membres.Count > 0) ?? chasse;
        var bas = v.Betes.Where(b => b.Nid.Sol != null).ToList(); var dep = bas.Select(b => Q(b.Pos)).ToList(); int dehors = v.Betes.Count(b => b.Nid.Sol == null && !b.Allie && b.Pos.DistanceTo(j.GlobalPosition) < 60f && b.Dessous);
        for (int i = 0; i < 1800; i++) { await images(1); if (i % 10 != 0) continue; foreach (var b in bas.Where(b => b.Vivante && v.Betes.Contains(b))) { pas++; if (Bien(b.Pos, 0.1f)) dedans++; else if (g.Dedans(b.Pos + Vector3.Up * 0.5f) <= 0) perdues++; else if (ou.Length < 200) ou += $" {b.E.Nom} {b.Etat} en {Q(b.Pos)}, à {b.Pos.Y - g.HeightAt(b.Pos.X, b.Pos.Z, b.Pos.Y + 0.5f):0.0} m du sol"; } }
        for (int i = 0; i < bas.Count; i++) bouge = Mathf.Max(bouge, Q(bas[i].Pos).DistanceTo(dep[i]));
        controle("bêtes au bon étage", bas.Count >= 2 && dedans >= pas * 0.98f && perdues == 0, $"{bas.Count} bêtes nées, {dedans} relevés sur {pas} dans la galerie, {perdues} dehors, jusqu'à {bouge:0} m de marche{ou}");

        // 3. Le chasseur sans yeux : il vient au bruit, par les tournants, et perd qui se tait.
        var h = chasse.Membres.FirstOrDefault(b => b.Vivante); if (h == null) { controle("chasseur aveugle", false, "pas né"); return; }
        controle("sans yeux", h.E.Aveugle && !h.E.Plan.Parts.ContainsKey(Chimere.Core.Slots.Yeux), $"{h.E.Nom}, {h.E.Vie:0} de vie, {h.E.Degats:0} de dégâts");
        // Quelque part hors de vue de la bête, à une vingtaine de mètres de marche.
        foreach (var o in v.Betes.Where(b => b != h && b.Nid.Sol != null).ToList()) v.Enleve(o); // qu'elle n'ait que le joueur
        var ch = Q(v.Place(h.Nid)); if (!e.Praticable(ch)) ch = e.Reperes.OrderBy(q => q.DistanceTo(ch)).First();
        var coin = e.Reperes.Where(q => m.Lit(q, out var c) && c.S > 14f && c.F > 0.5f).Select(q => { e.Etape(ch, q, out float l); return (q, l, vu: e.EnVue(q, ch)); }).Where(x => x.l is > 15f and < 26f).OrderBy(x => x.vu ? 1 : 0).ThenBy(x => x.l).Select(x => x.q).FirstOrDefault();
        await Pres(coin); float dep0 = Reste(); int muet = 0; for (int i = 0; i < 420; i++) { h.Faim = 1; h.Souffle = 1; await images(1); if (h.Etat is Etat.Traque or Etat.Attaque && h.Joueur) muet++; }
        controle("silence : elle ignore", muet == 0, $"immobile à {dep0:0} m de marche, {muet} image(s) de traque");
        await Pres(coin); dep0 = Reste(); int entend = -1, arrive = -1, roche = 0; mo.Survie.Insensible = false; float vie = mo.Survie.Vie; float mieux = dep0;
        for (int i = 0; i < 2400 && arrive < 0; i++) { h.Faim = 1; h.Souffle = 1; j.Vacarme = 0.9f; mo.Survie.Vie = mo.Survie.VieMax; await images(1); if (entend < 0 && h.Joueur && h.Etat is Etat.Traque or Etat.Attaque) entend = i; if (!Bien(h.Pos, 0f)) roche++; float d = Reste(); mieux = Mathf.Min(mieux, d); if (d < 3.5f) arrive = i; }
        mo.Survie.Insensible = true; controle("elle vient au bruit", entend >= 0 && arrive >= 0 && roche < 20, $"entend après {entend / 60f:0.0} s, arrive en {arrive / 60f:0.0} s par {dep0:0} m de galerie (au plus près {mieux:0.0} m), {roche} image(s) dans la roche, état {h.Etat}");
        // Puis on se tait, un peu plus loin.
        await Pres(coin); mo.Survie.Insensible = false; bool traquait = false; float avant = 99; for (int i = 0; i < 1500; i++) { h.Faim = 1; h.Souffle = 1; j.Vacarme = 0.9f; mo.Survie.Vie = mo.Survie.VieMax; await images(1); traquait = h.Joueur && h.Etat is Etat.Traque or Etat.Attaque; avant = Reste(); if (traquait && i > 60 && avant < 14f) break; }
        // Au milieu de la chasse, le silence, et l'on s'écarte à pas de loup : elle fouille là où elle a entendu, puis renonce.
        j.Vacarme = 0; int perd = -1; var bruit = Q(j.GlobalPosition); var bh = Q(h.Pos); mo.Survie.Vie = mo.Survie.VieMax; float vieS = mo.Survie.Vie, fort = 0; h.Souffle = 1;
        var abri = e.Reperes.Where(q => m.Lit(q, out var c) && c.S > 10f && c.F > 0.5f).Select(q => { e.Etape(bruit, q, out float l); e.Etape(bh, q, out float lh); return (q, l, lh); }).Where(x => x.l is > 7f and < 18f && x.lh > x.l + 3f).OrderBy(x => x.l).Select(x => (Vector2?)x.q).FirstOrDefault();
        for (int i = 0; i < 1200 && perd < 0; i++)
        {
            h.Souffle = 1; j.Pique = true;
            if (abri is { } ab && Q(j.GlobalPosition).DistanceTo(ab) > 1f) { var v3 = Sc(e.Etape(Q(j.GlobalPosition), ab, out _)) - j.GlobalPosition; v3.Y = 0; j.Voulu = v3.Normalized(); } else j.Voulu = Vector3.Zero;
            await images(1); fort = Mathf.Max(fort, j.Tapage); if (!(h.Joueur && h.Etat is Etat.Traque or Etat.Attaque)) perd = i;
        }
        j.Pique = false; j.Voulu = Vector3.Zero; mo.Survie.Insensible = true; float recul = Q(j.GlobalPosition).DistanceTo(bruit);
        controle("se taire et s'écarter la perd", abri != null && traquait && perd >= 0 && !mo.Survie.Mort, $"traquait {traquait} à {avant:0} m ; à pas de loup, bruit {fort:0.00} au plus, écartée de {recul:0.0} m ; perdue après {perd / 60f:0.0} s, {vieS - mo.Survie.Vie:0} de vie perdue (état {h.Etat})");

        float Reste() { e.Etape(Q(h.Pos), Q(j.GlobalPosition), out float l); return l; }
        // Le joueur change de place, la bête non : elle est du même massif et doit survivre au voyage.
        async Task Pres(Vector2 q)
        {
            m.Lit(ch, out var cn); m.Lit(q, out var c); h.Etat = Etat.Repos; h.Joueur = false; h.Bete = null; h.Proie = null; h.TEntendu = 99; h.T = 3; var s = Sc(q); j.Voulu = Vector3.Zero; j.GlobalPosition = new Vector3(s.X, c.F + 0.3f, s.Z); j.Velocity = Vector3.Zero; j.Vacarme = 0;
            await images(8); var b = Sc(ch); h.Pos = new Vector3(b.X, g.HeightAt(b.X, b.Z, cn.F + 0.5f), b.Z); h.TEtape = 0; h.TEntendu = 99; h.Etat = Etat.Repos; h.Joueur = false; await images(4);
        }

        // 4. Un allié : rappelé sous la montagne, il arrive sur le bon sol et suit par les galeries.
        var nid = v.Nids.Where(n => n.Sol == null && n.Id < 100000 && n.E.Pays != Zone.Mer && n.E.Stats.Aisance < 1f).OrderBy(n => n.Dir.DistanceTo(m.Plan.Dir)).First(); g.Rejoint((nid.Dir + Planete.Base(nid.Dir).Z * (45f / p.Rayon)).Normalized(), nid.Dir); j.Place(Vector3.Zero, Mathf.Pi); for (int i = 0; i < 900 && nid.Membres.Count == 0; i++) await images(1);
        if (nid.Membres.Count == 0) controle("allié sous terre", false, $"{nid.E.Nom} jamais né");
        else
        {
            var al = nid.Membres[0]; al.Allie = true; v.Liens[al.E.Id] = 1f; al.Etat = Etat.Suit; var ga = m.Entrees[0].G; await Va(ga.P[^2], m.Grande.P); await images(420); bool la = v.Betes.Contains(al) && Bien(al.Pos, 0f) && al.Pos.DistanceTo(j.GlobalPosition) < 9f; float dy = al.Pos.Y - j.GlobalPosition.Y;
            // Le joueur traverse la grande salle et s'enfonce dans une autre galerie.
            var but = m.Entrees[1].G.P[^3]; float ecart = 0, reste = 0; int hors = 0, t = 0; for (; t < 5400; t++) { var s = e.Etape(Q(j.GlobalPosition), but, out float l); if (l < 2.5f) { reste = 0; break; } reste = l; j.Sprint = t > 300; var d = Sc(s) - j.GlobalPosition; d.Y = 0; j.Voulu = d.Normalized(); await images(1); if (al.Vivante) { ecart = Mathf.Max(ecart, al.Pos.DistanceTo(j.GlobalPosition)); if (!Bien(al.Pos, -0.1f)) hors++; } } j.Sprint = false; string buté = EssaisCreux.Choc(j) + $" en {Q(j.GlobalPosition)}, étape {e.Etape(Q(j.GlobalPosition), but, out _)}, marge {e.Libre(Q(j.GlobalPosition)):0.0}"; j.Voulu = Vector3.Zero; await images(400);
            float fin = al.Pos.DistanceTo(j.GlobalPosition); controle("allié sous terre", la && fin < 14f && hors < 30 && Mathf.Abs(dy) < 1.5f && al.Allie, $"{al.E.Nom} : rappelé à {dy:0.0} m de dénivelé, à {fin:0.0} m au bout de {t / 60f:0} s (chemin restant {reste:0} m ; au pire {ecart:0} m), {hors} image(s) hors de la galerie{(reste > 3f ? " ; joueur : " + buté : "")}"); al.Allie = false;
        }

        // 5. Petite faune : pâle, sur le sol de la galerie ; dehors, elle retrouve le sien.
        await Va(m.Grande.P, m.Salles[1].P); await images(900); var f = mo.Faune.Betes.Where(a => a.Absent <= 0 && a.Aliment == "proie").ToList(); int bons = f.Count(a => a.Dessous && Bien(a.Pos, -0.2f)); int traverse = f.Count(a => !a.Dessous && a.Pos.DistanceTo(j.GlobalPosition) < 28f);
        controle("petite faune du dessous", bons >= 2 && bons >= f.Count(a => a.Dessous) - 1 && traverse == 0, $"{bons} dans les galeries sur {f.Count(a => a.Dessous)}, {traverse} posée(s) dehors tout près, {f.Count} en tout");
        // Des yeux, au loin.
        int yeux = 0; for (int i = 0; i < 1500; i++) { await images(1); yeux = Math.Max(yeux, mo.Profondeurs.Yeux); } int pres = mo.Profondeurs.Yeux; controle("des yeux au loin", yeux > 0, $"jusqu'à {yeux} paire(s), {pres} à la fin");
        g.Rejoint(p.Depart); j.Place(Vector3.Zero, 0); await images(700); f = mo.Faune.Betes.Where(a => a.Absent <= 0 && a.Aliment == "proie").ToList(); controle("faune revenue dehors", f.Count > 0 && f.All(a => !a.Dessous), $"{f.Count} proies, {f.Count(a => a.Dessous)} encore dessous");

        // 6. L'atelier se découvre en y marchant ; le lac porte la bête.
        var lieu = p.Lieux.FirstOrDefault(l => l.Fond == m); if (lieu == null) controle("l'atelier", false, "aucun lieu"); else { mo.Exploration.Carnet.Lieux.Remove(lieu.Id); var ap = m.Entrees[0].G.P; await Va(ap[^6], ap[^1]); bool deja = mo.Exploration.Carnet.Lieux.Contains(lieu.Id); int t = 0; for (; t < 2700 && !mo.Exploration.Carnet.Lieux.Contains(lieu.Id); t++) { var d = Sc(e.Etape(Q(j.GlobalPosition), m.Atelier + m.AtelierU * 4f, out _)) - j.GlobalPosition; d.Y = 0; j.Voulu = d.Length() > 1f ? d.Normalized() : Vector3.Zero; await images(1); } string bute = EssaisCreux.Choc(j) + $" en {Q(j.GlobalPosition)}, étape {e.Etape(Q(j.GlobalPosition), m.Atelier + m.AtelierU * 4f, out _)}"; j.Voulu = Vector3.Zero; controle("l'atelier", !deja && mo.Exploration.Carnet.Lieux.Contains(lieu.Id), $"« {lieu.Nom} » découvert {mo.Exploration.Carnet.Lieux.Contains(lieu.Id)} en {t / 60f:0.0} s, à {Q(j.GlobalPosition).DistanceTo(m.Atelier):0.0} m ; connu d'avance {deja} ; {bute}"); }
        if (m.LacR > 0)
        {
            var bord = (m.Grande.P - m.Lac).Normalized(); await Va(m.Lac + bord * (m.LacR + 3f), m.Lac); bool nage = false; int t = 0; for (; t < 900 && !nage; t++) { var d = Sc(m.Lac) - j.GlobalPosition; d.Y = 0; j.Voulu = d.Normalized(); await images(1); nage = j.Nage; }
            for (int i = 0; i < 1500; i++) { var d = Sc(m.Lac + bord * (m.LacR + 5f)) - j.GlobalPosition; d.Y = 0; if (d.Length() < 1.5f) break; j.Voulu = d.Normalized(); await images(1); } string bl = EssaisCreux.Choc(j); j.Voulu = Vector3.Zero; await images(30); controle("le lac noir", nage && !j.Nage && g.Dedans(j.GlobalPosition + Vector3.Up) > 0.9f, $"nage au bout de {t / 60f:0.0} s, arrêtée à {Q(j.GlobalPosition).DistanceTo(m.Lac):0.0} m du milieu d'un lac de {m.LacR:0.0} m, à {j.GlobalPosition.Y:0.0} m ; {bl}");
        }

        await Chose();

        // 7. La chose : le vacarme l'éveille par paliers, la nuit gagne, elle frappe qui s'agite et se rendort au silence.
        async Task Chose()
        {
            v.Actives = false; var w = mo.Profondeurs; w.Essai = true; var fo = m.Salles.FirstOrDefault(s => s.Fond) ?? m.Salles[^1]; await Va(m.Grande.P, fo.P); await images(30); if (w.Siege is not { } si) { controle("la chose", false, "pas de place dans la paroi"); return; }
            float d0 = Q(si).DistanceTo(fo.P); for (int i = 0; i < 1800; i++) await images(1); bool dort = w.Ou == Profondeurs.Phase.Dort && w.Eveil < 0.01f;
            await Va(fo.P, m.Grande.P); int t = 0; var vus = new System.Collections.Generic.HashSet<Profondeurs.Phase>(); for (; t < 3000 && w.Ou != Profondeurs.Phase.Suit; t++) { j.Vacarme = 1f; await images(1); vus.Add(w.Ou); }
            controle("la chose s'éveille", dort && w.Ou == Profondeurs.Phase.Suit && vus.Count >= 4 && t > 180, $"à {d0:0.0} m du cœur de la salle ; au calme {(dort ? "dort" : "bouge")}, au vacarme {string.Join(" → ", vus)} en {t / 60f:0.0} s");
            // On se tait : elle passe.
            await Va(m.Grande.P, fo.P); int k = 0; for (; k < 1500 && w.Ou == Profondeurs.Phase.Suit; k++) await images(1); int prises = w.Prises; controle("le silence la rendort", w.Ou == Profondeurs.Phase.Dort && prises == 0, $"en {k / 60f:0.0} s, {prises} prise(s)");
            // On s'agite : elle prend.
            await images(60 * 40); await Va(fo.P, m.Grande.P); mo.Survie.Vie = mo.Survie.VieMax; for (t = 0; t < 3000 && w.Ou != Profondeurs.Phase.Suit; t++) { j.Vacarme = 1f; await images(1); } await Va(m.Grande.P, fo.P); mo.Survie.Insensible = false; float vie = mo.Survie.Vie, nuit = 0; for (k = 0; k < 2400 && w.Prises == prises; k++) { j.Vacarme = 0.9f; await images(1); nuit = Mathf.Max(nuit, w.Nuit); } bool mort = mo.Survie.Mort; float reste = mo.Survie.Vie; mo.Survie.Insensible = true;
            controle("elle prend qui s'agite", w.Prises > prises && reste < vie && !mort, $"en {k / 60f:0.0} s, vie {vie:0} → {reste:0}, nuit jusqu'à {nuit:0} m"); w.Essai = false; mo.Survie.Vie = mo.Survie.VieMax;
        }
    }
}
