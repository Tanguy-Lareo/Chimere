using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Prises de vue des montagnes creuses (« --seul=creux-dehors,creux-bouche… »).</summary>
public static class CapturesCreux
{
    public static async Task Lance(Monde m, Func<string, bool> voulue, Func<int, Task> images, Action<string> enregistre)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; if (p.Massifs.Count == 0) return; var ma = p.Massifs.OrderBy(o => o.Plan.Dir.DistanceTo(p.Depart)).First(); var en = ma.Entrees[0]; var ga = en.G;
        // La bête en un point du plan, tournée vers un autre ; cam : lacet autour d'elle (0 = de dos).
        async Task Vue(string nom, Vector2 ou, Vector2 vers, bool dedans, float cam = 0.3f, float tangage = 0.12f, float dist = 0, float marche = 0, int attente = 6, Profondeurs.Phase? eveil = null)
        {
            if (!voulue(nom)) return; m.Hud.EffaceDecouverte(); var d = ma.Plan.De(ou); g.Rejoint(d, ma.Plan.De(vers)); ma.Lit(ou, out var c); j.Place(new Vector3(0, dedans ? c.F + 0.3f : 200f, 0), Mathf.Pi, dedans);
            if (m.Sauvages != null) m.Sauvages.Actives = false; m.Survie.Insensible = true; m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = cam; m.Cam.Tangage = tangage; if (dist > 0) m.Cam.Distance = dist;
            RenderingServer.RenderLoopEnabled = false; m.Ambiance.Suit(g, j.GlobalPosition, 0, true); j.Voulu = Vector3.Forward * marche; await images(70); if (eveil is { } ev) { m.Profondeurs.Montre(ev); await images(45); m.Hud.EffaceDecouverte(); } RenderingServer.RenderLoopEnabled = true; await images(attente); enregistre(nom); j.Voulu = Vector3.Zero;
            GD.Print($"[capture] {nom} : bête à {j.GlobalPosition.Y:0.0} m, sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y):0.0}, dehors {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0}, voûte {g.Plafond(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y):0.0}, noir {m.Ambiance.Noir:0.00}, {g.Creux}");
        }
        Vector2 U(Vector2 a, Vector2 b) => (b - a).Normalized();
        // Du dehors : le plus loin possible d'une bouche, à pied sec, sans colline entre deux.
        Vector2 recul = en.P - en.U * 60f; float bon = -1e9f; foreach (var e in ma.Entrees) for (int l = 45; l < 125; l += 8) for (int x = -1; x <= 1; x++)
        { var q = e.P - e.U.Rotated(x * 0.4f) * l; float h = p.Altitude(ma.Plan.De(q)), mur = 0; if (h < 1.2f) continue; for (int i = 1; i < 6; i++) mur = Mathf.Max(mur, p.Altitude(ma.Plan.De(q.Lerp(e.P, i / 6f))) - h - 2f); float n = Mathf.Min(l, 90) - mur * 12f - Mathf.Max(0, 0.95f - p.Aplomb(ma.Plan.De(q))) * 300f; if (n > bon) { bon = n; recul = q; en = e; } }
        await Vue("creux-dehors", recul, ma.Pic(0), false, 0.35f, -0.02f, 7f); en = ma.Entrees[0];
        await Vue("creux-bouche", en.P - en.U * 17f, en.P, false, 0.25f, 0.06f);
        await Vue("creux-seuil", ga.P[2], ga.P[4], true, 0.2f, 0.08f, 0, 0.3f);
        await Vue("creux-jour", ga.P[5], ga.P[0], true, 0.15f, 0.06f, 0, 0.3f);
        int k = ga.P.Count - 3; await Vue("creux-galerie", ga.P[k - 3], ga.P[k], true, 0.2f, 0.10f, 0, 0.5f);
        var bo = ma.Galeries.First(q => q.De > 0 && q.Vers > 0); int b = bo.P.Count / 2; await Vue("creux-boyau", bo.P[b], bo.P[b + 2], true, 0.15f, 0.08f, 0, 0.5f);
        // Une très grande bête devant un boyau où elle ne tient pas (avec --creature=geant-rhinoceros).
        if (voulue("creux-etroit"))
        {
            var ga2 = ma.Galeries.Where(q => q.De > 0 && !q.Large && (q.De == 0 || q.Vers == 0 || ma.Salles[q.De].H > 8f)).OrderByDescending(q => Mathf.Max(ma.Salles[q.De].R, ma.Salles[q.Vers].R)).First(); bool rev = ma.Salles[ga2.Vers].R > ma.Salles[ga2.De].R; var l = rev ? Enumerable.Reverse(ga2.P).ToList() : ga2.P; var sa = ma.Salles[rev ? ga2.Vers : ga2.De]; var de = sa.P + (l[0] - sa.P) * 0.7f; ma.Lit(de, out var cd);
            g.Rejoint(ma.Plan.De(de), ma.Plan.De(l[1])); j.Place(new Vector3(0, cd.F + 0.3f, 0), Mathf.Pi, true); if (m.Sauvages != null) m.Sauvages.Actives = false; m.Survie.Insensible = true; m.Cam.Suit = true; m.Cam.Lacet = 0.9f; m.Cam.Tangage = 0.12f; m.Cam.Cadre(j, g); m.Cam.Lacet = 0.9f; m.Ambiance.Suit(g, j.GlobalPosition, 0, true); RenderingServer.RenderLoopEnabled = false;
            int vu = 0, ou = 0; for (int t = 0; t < 900 && vu < 45; t++) { var v = g.VersScene(ma.Plan.De(l[ou]) * p.Rayon) - j.GlobalPosition; v.Y = 0; if (v.Length() < 1.8f && ou < l.Count - 1) { ou++; continue; } j.Voulu = v.Normalized(); await images(1); if (j.Coincee) vu++; } m.Cam.Lacet = j.Cap + Mathf.Pi + 0.7f; await images(25);
            RenderingServer.RenderLoopEnabled = true; await images(5); enregistre("creux-etroit"); GD.Print($"[capture] creux-etroit : coincée {j.Coincee}, {vu} images"); j.Voulu = Vector3.Zero;
        }
        var s = ma.Salles[ga.Vers]; await Vue("creux-salle", s.P - U(s.P, ma.Grande.P) * s.R * 0.6f, ma.Grande.P, true, 0.35f, 0.14f);
        var gs = ma.Grande; var u = U(gs.P, s.P); await Vue("creux-grande", gs.P + u * gs.R * 0.85f, gs.P, true, 0.25f, 0.05f, 9f);
        if (ma.AUnAtelier) { await Vue("creux-atelier", ma.Atelier + ma.AtelierU * 10.5f, ma.Atelier, true, 0.12f, 0.02f, 6f); await Vue("creux-table", ma.Atelier + ma.AtelierU * 5.2f + ma.AtelierU.Orthogonal() * 2f, ma.Atelier + ma.AtelierU * 2f, true, 0.5f, 0.02f, 4f); }
        if (ma.LacR > 0) await Vue("creux-lac", ma.Lac + U(ma.Lac, gs.P) * (ma.LacR + 3f), ma.Lac, true, 0.35f, 0.30f, 8f);
        if (ma.Tanieres.Count > 0) { var ta = ma.Tanieres[0].p; var so = ma.Salles.OrderBy(o => o.P.DistanceTo(ta)).First(); await Vue("creux-taniere", ta + U(ta, so.P) * 5.5f, ta, true, 0.3f, 0.14f, 5f); }
        if (voulue("creux-geant")) { var ge = g.EntraillesDe(ma); if (ge == null) { g.Rejoint(ma.Plan.Dir); ge = g.EntraillesDe(ma); } var f = ge.Foyers.Where(f => f.Sorte == Sorte.Geant).OrderByDescending(f => f.Taille).First(); var q = new Vector2(f.Pied.X, f.Pied.Z); await Vue("creux-geant", q + U(q, gs.P) * f.Taille * 0.55f, q, true, 0.3f, -0.06f, 6f); }
        if (voulue("creux-chasse") && m.Sauvages != null)
        {
            var v = m.Sauvages; var nid = v.Nids.Where(n => n.Sol != null && n.E.Aveugle && p.MassifPres(n.Dir, out _) == ma).First(); var qn = ma.Plan.Vers(nid.Dir); var so = ma.Salles.OrderBy(o => o.P.DistanceTo(qn)).First(); v.Actives = true; v.Presse = true; m.Survie.Insensible = true; m.Cam.Suit = true; RenderingServer.RenderLoopEnabled = false;
            async Task Va(Vector2 q) { g.Rejoint(ma.Plan.De(q), nid.Dir); ma.Lit(q, out var cc); j.Place(new Vector3(0, cc.F + 0.3f, 0), Mathf.Pi, true); m.Cam.Cadre(j, g); await images(6); }
            // Elle naît loin des regards ; on vient ensuite, elle avec.
            await Va(ma.Salles.OrderByDescending(o => Mathf.Min(o.P.DistanceTo(qn), 70f)).First().P); for (int t = 0; t < 900 && nid.Membres.Count == 0; t++) await images(1);
            { var vu = so.P + (so.P - qn) * 0.6f; ma.Lit(vu, out var cc); var pv = g.VersScene(ma.Plan.De(vu) * (p.Rayon + cc.F + 0.3f)); j.GlobalPosition = pv; j.Velocity = Vector3.Zero; await images(8); }
            if (nid.Membres.FirstOrDefault() is { } bl) { bl.Pos = v.Place(nid); bl.Etat = Etat.Repos; bl.Faim = 1; await images(40); for (int t = 0; t < 400 && bl.Pos.DistanceTo(j.GlobalPosition) > 5.5f; t++) { j.Vacarme = 0.9f; bl.Souffle = 1; await images(1); } var d = bl.Pos - j.GlobalPosition; m.Cam.Lacet = Mathf.Atan2(-d.X, -d.Z) + 0.55f; m.Cam.Tangage = 0.10f; m.Cam.Distance = 5f; m.Hud.EffaceDecouverte(); RenderingServer.RenderLoopEnabled = true; await images(14); enregistre("creux-chasse"); GD.Print($"[capture] creux-chasse : {bl.E.Nom} {bl.Etat} à {bl.Pos.DistanceTo(j.GlobalPosition):0.0} m, {string.Join(" ", bl.E.Plan.Parts.Select(k => k.Key + "=" + k.Value.Id))}"); }
            RenderingServer.RenderLoopEnabled = true; v.Actives = false;
        }
        // La masse dans la paroi, endormie puis l'œil ouvert ; la nuit qui marche ; le chasseur sans yeux.
        var fo = ma.Salles.FirstOrDefault(o => o.Fond) ?? ma.Salles[^1];
        if (voulue("creux-chose") || voulue("creux-oeil") || voulue("creux-nuit"))
        {
            g.Rejoint(ma.Plan.De(fo.P)); j.Place(new Vector3(0, fo.F + 0.3f, 0), 0, true); await images(10); if (m.Profondeurs.Siege is { } si)
            {
                var qv = ma.Plan.Vers(m.Profondeurs.Visage.Normalized()); var qs = ma.Plan.Vers(g.Ici(si)); var dq = U(qs, fo.P); m.Profondeurs.Essai = true; await Vue("creux-chose", qs + dq * fo.R * 0.75f, qs, true, 0.3f, 0.04f, 6f);
                if (voulue("creux-oeil")) { await Vue("creux-oeil", qv + U(qv, fo.P) * 7f, qv, true, 0.45f, 0.04f, 4.5f, 0, 6, Profondeurs.Phase.Regarde); }
                if (voulue("creux-nuit")) await Vue("creux-nuit", qs + dq * fo.R * 0.6f, qs, true, 0.2f, 0.06f, 6f, 0, 6, Profondeurs.Phase.Suit); m.Profondeurs.Essai = false;
            }
        }
        await Vue("creux-cime", ma.Pic(0) + U(ma.Pic(0), ma.Pic(1)) * 9f, ma.Pic(1), false, 0.5f, 0.22f, 9f);
        if (voulue("creux-survol"))
        {
            m.Cam.Suit = false; g.Rejoint(ma.Plan.De(en.P - en.U * 60f), ma.Plan.Dir); j.Place(Vector3.Zero, 0); m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(20);
            m.Cam.GlobalPosition = new Vector3(-40, 52, 60); m.Cam.LookAt(new Vector3(0, 22, -90), Vector3.Up); await images(6); enregistre("creux-survol"); m.Cam.Suit = true;
        }
    }
}
