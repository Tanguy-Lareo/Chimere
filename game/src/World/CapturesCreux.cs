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
        async Task Vue(string nom, Vector2 ou, Vector2 vers, bool dedans, float cam = 0.3f, float tangage = 0.12f, float dist = 0, float marche = 0, int attente = 6)
        {
            if (!voulue(nom)) return; m.Hud.EffaceDecouverte(); var d = ma.Plan.De(ou); g.Rejoint(d, ma.Plan.De(vers)); ma.Lit(ou, out var c); j.Place(new Vector3(0, dedans ? c.F + 0.3f : 200f, 0), Mathf.Pi, dedans);
            if (m.Sauvages != null) m.Sauvages.Actives = false; m.Survie.Insensible = true; m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = cam; m.Cam.Tangage = tangage; if (dist > 0) m.Cam.Distance = dist;
            RenderingServer.RenderLoopEnabled = false; m.Ambiance.Suit(g, j.GlobalPosition, 0, true); j.Voulu = Vector3.Forward * marche; await images(70); RenderingServer.RenderLoopEnabled = true; await images(attente); enregistre(nom); j.Voulu = Vector3.Zero;
            GD.Print($"[capture] {nom} : bête à {j.GlobalPosition.Y:0.0} m, sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y):0.0}, dehors {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0}, voûte {g.Plafond(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y):0.0}, noir {m.Ambiance.Noir:0.00}, {g.Creux}");
        }
        Vector2 U(Vector2 a, Vector2 b) => (b - a).Normalized();
        Vector2 recul = en.P - en.U * 95f; foreach (var e in ma.Entrees) for (int l = 110; l > 50; l -= 10) if (p.Altitude(ma.Plan.De(e.P - e.U * l)) > 1.5f) { recul = e.P - e.U * l; l = 0; en = e; }
        await Vue("creux-dehors", recul, en.P, false, 0.5f, -0.10f, 6f); en = ma.Entrees[0];
        await Vue("creux-bouche", en.P - en.U * 17f, en.P, false, 0.25f, 0.06f);
        await Vue("creux-seuil", ga.P[2], ga.P[4], true, 0.2f, 0.08f, 0, 0.3f);
        await Vue("creux-jour", ga.P[5], ga.P[0], true, 0.15f, 0.06f, 0, 0.3f);
        int k = ga.P.Count - 3; await Vue("creux-galerie", ga.P[k - 3], ga.P[k], true, 0.2f, 0.10f, 0, 0.5f);
        var bo = ma.Galeries.First(q => q.De > 0 && q.Vers > 0); int b = bo.P.Count / 2; await Vue("creux-boyau", bo.P[b], bo.P[b + 2], true, 0.15f, 0.08f, 0, 0.5f);
        var s = ma.Salles[ga.Vers]; await Vue("creux-salle", s.P - U(s.P, ma.Grande.P) * s.R * 0.6f, ma.Grande.P, true, 0.35f, 0.14f);
        var gs = ma.Grande; var u = U(gs.P, s.P); await Vue("creux-grande", gs.P + u * gs.R * 0.85f, gs.P, true, 0.25f, 0.05f, 9f);
        await Vue("creux-cime", ma.Place(0.4f, 0.12f), ma.Place(0.4f, 1.2f), false, 0.3f, 0.12f, 9f);
        if (voulue("creux-survol"))
        {
            m.Cam.Suit = false; g.Rejoint(ma.Plan.De(en.P - en.U * 60f), ma.Plan.Dir); j.Place(Vector3.Zero, 0); m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(20);
            m.Cam.GlobalPosition = new Vector3(-40, 52, 60); m.Cam.LookAt(new Vector3(0, 22, -90), Vector3.Up); await images(6); enregistre("creux-survol"); m.Cam.Suit = true;
        }
    }
}
