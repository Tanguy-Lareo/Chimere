using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>« --volet=vestiges » : ce qui attend au bord du chemin. Et les prises de vue « --seul=vestige-ossements… », « --seul=vestige-forme ».</summary>
static class EssaisVestiges
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var x = m.Vestiges; if (m.Sauvages != null) m.Sauvages.Actives = false; m.Survie.Insensible = true; if (m.Sauvages?.Maitre is { } grand) grand.Ecarte = true; int adn = Session.Lignee?.F.Adn ?? 0;
        // Dans chaque pays, à trois endroits, elle marche droit quelques secondes. Trouve-t-on où poser quelque chose devant elle ? Assez loin pour qu'on ne le voie pas paraître ? Et le remarque-t-elle en passant ?
        var vus = new List<string>(); x.Vecu += q => vus.Add(q); float cher = 0, leve = 0; int pays = 0, places = 0, sites = 0, vue = 0; float pres = 999; var dit = new List<string>(); m.Cam.Suit = true;
        void Va(Vector3 vers) { var v = vers - j.GlobalPosition; v.Y = 0; v = v.Normalized(); j.Voulu = v; m.Cam.Lacet = Mathf.Atan2(v.X, v.Z) + Mathf.Pi; }
        foreach (var z in Biomes.Terres)
        {
            if (p.Regions.All(r => r.Zone != z)) continue; pays++; int ici = 0, la = 0; string genres = "";
            for (int e = 0; e < 3; e++)
            {
                g.Rejoint(EssaisSecrets.Zone_(p, z, e, 0.9f)); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); await images(40); sites++; Vestiges.Pose q = null; float cap = e * 2.1f;
                for (int i = 0; i < 6 && q == null; i++, cap += 1.05f) { var v = new Vector3(Mathf.Sin(cap), 0, Mathf.Cos(cap)); for (int k = 0; k < 270; k++) { Va(j.GlobalPosition + v * 9f); x.Vide = 0; await images(1); } ulong t0 = Time.GetTicksUsec(); q = x.Place(); cher = Mathf.Max(cher, (Time.GetTicksUsec() - t0) / 1000f); }
                if (q == null) continue; ici++; places++; pres = Mathf.Min(pres, q.Dir.DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon); ulong t1 = Time.GetTicksUsec(); x.Leve(q); leve = Mathf.Max(leve, (Time.GetTicksUsec() - t1) / 1000f); x.Poses.Add(q); genres += " " + q.G;
                // Le reste du chemin est affaire de jambes : la voilà quinze mètres avant, qui passe à quatre mètres sur le côté.
                var pl = new Plan(q.Dir, p.Rayon); float a = 0, mieux = 1e9f; for (int k = 0; k < 16; k++) { float b = k * Mathf.Tau / 16, h = 0; for (float r = 4; r <= 16; r += 3) h = Mathf.Max(h, Mathf.Abs(p.Altitude(pl.De(new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r)) - p.Altitude(q.Dir))); if (h < mieux) { mieux = h; a = b; } }
                var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var but = pl.De(u.Orthogonal() * 4f - u * 6f); g.Rejoint(pl.De(u * 15f + u.Orthogonal() * 2f), q.Dir); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); int avant = x.Vestiges_;
                for (int k = 0; k < 60 * 14 && x.Vestiges_ == avant; k++) { Va(g.VersScene(p.Sol(but))); await images(1); } if (x.Vestiges_ > avant) { vue++; la++; }
            }
            dit.Add($"{z} {ici}/{la}{genres}");
        }
        j.Voulu = Vector3.Zero; controle("il y a où poser quelque chose", places >= sites * 0.75f, $"{places} endroits sur {sites}, {pays} pays ; posés / vus : {string.Join(", ", dit)}"); controle("elle le remarque en passant", vue >= places * 0.85f, $"{vue} sur {places}"); controle("rien ne paraît sous les yeux", pres > 55f, $"posé à {pres:0} m au plus près");
        controle("choisir et lever ne se sentent pas", cher < 12f && leve < 12f, $"au pire {cher:0.0} ms pour choisir, {leve:0.0} ms pour lever");
        int gagne = (Session.Lignee?.F.Adn ?? 0) - adn; controle("une trouvaille apprend peu", m.Aventure == null || gagne > 0 && gagne <= x.Vestiges_ * (Rythme.Vestige + 1), $"{gagne} ADN pour {x.Vestiges_}");
        var relu = new Carnet(p.Param); controle("le carnet s'en souvient", relu.F.Vestiges.Count(f => f[7] > 0) == x.Poses.Count(q => q.Vu), $"{relu.F.Vestiges.Count} notés");
        // La forme se dresse, se montre et se défait, qu'on la laisse ou qu'on s'approche.
        g.Rejoint(EssaisSecrets.Zone_(p, Zone.Prairie, 0, 0.985f)); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); await images(30); bool dresse = false; for (int i = 0; i < 12 && !dresse; i++) { m.Cam.Lacet = i * 0.52f; await images(3); dresse = x.Dresse(); } int ap = x.Apparitions; int im = 0; for (; im < 60 * 20 && x.Visible_; im++) await images(1);
        controle("la forme passe et s'efface", dresse && !x.Visible_ && x.Apparitions == ap + 1, $"dressée {dresse}, {im / 60f:0.0} s ; {string.Join(", ", vus.GroupBy(q => q).Select(q => $"{q.Count()} {q.Key}"))}");
    }

    public static async Task Captures(Monde m, Func<string, bool> voulue, Func<int, Task> images, Action<string> enregistre)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var x = m.Vestiges; if (x == null) return; bool hud = m.Hud.Visible;
        async Task Pose(Vector3 d, Vector3? vers, float lacet, float tangage, float dist) { m.Hud.Visible = false; j.Voulu = Vector3.Zero; if (m.Sauvages != null) m.Sauvages.Actives = false; if (m.Survie != null) m.Survie.Insensible = true; g.Rejoint(d, vers); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = lacet; m.Cam.Tangage = tangage; m.Cam.Distance = dist; m.Ambiance.Suit(g, j.GlobalPosition, 0, true); await images(5); }
        Vector3? Fond(float h) { foreach (var r in p.Regions.Where(r => r.Zone is Zone.Marais or Zone.Lagon).OrderBy(r => r.Zone == Zone.Marais ? 0 : 1)) for (int i = 0; i < 900; i++) { var d = new Plan(r.Dir, p.Rayon).De(new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * 4f * Mathf.Sqrt(i)); if (Mathf.Abs(p.Altitude(d) - h) < 0.25f && p.ZoneAt(d) == r.Zone) return d; } return null; }
        foreach (var (v, z, ph) in new[] { (Vestige.Ossements, Zone.Desert, 0), (Vestige.Traces, Zone.Neige, 0), (Vestige.Couvee, Zone.Prairie, 1), (Vestige.Gravure, Zone.Savane, 0), (Vestige.Gravure, Zone.Desert, 1), (Vestige.Gravure, Zone.Prairie, 2), (Vestige.Gravure, Zone.Neige, 3), (Vestige.Source, Zone.Savane, 0), (Vestige.Mue, Zone.Bosquet, 0), (Vestige.Pieu, Zone.Prairie, 0), (Vestige.Tertre, Zone.Desert, 0), (Vestige.Couture, Zone.Savane, 0), (Vestige.Enlisee, Zone.Marais, 0), (Vestige.Derive, Zone.Marais, 0) })
        {
            string nom = "vestige-" + v.ToString().ToLowerInvariant() + (v == Vestige.Gravure && ph > 0 ? ph + 1 : ""); if (!voulue(nom)) continue; bool eau = v is Vestige.Enlisee or Vestige.Derive; Vector3 d; if (eau) { if (Fond(v == Vestige.Derive ? -1.6f : -0.5f) is not { } f) { GD.Print($"[capture] pas d'eau pour {nom}"); continue; } d = f; } else { if (p.Regions.All(r => r.Zone != z)) continue; d = EssaisSecrets.Zone_(p, z, 0, 0.985f); await Pose(d, null, 0, 0.1f, 5f); for (int i = 1; i < 200; i++) { var e = new Plan(d, p.Rayon).De(new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * 3f * Mathf.Sqrt(i)); if (p.Aplomb(e) > 0.97f && p.Altitude(e) > 0.5f && g.Encombrement().All(o => o.p.Normalized().DistanceTo(e) * p.Rayon > o.r + 8f)) { d = e; break; } } }
            var pl = new Plan(d, p.Rayon); float a = 0; for (int k = 0; k < 16; k++) { float b = k * Mathf.Tau / 16; if (Mathf.Abs(p.Altitude(pl.De(new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 5f)) - p.Altitude(d)) < 0.5f) { a = b; break; } }
            var ou = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5.5f); await Pose(ou, d, 0.45f, 0.16f, 4.5f); var bs = Planete.Base(d); var vers = ou - d; var q = new Vestiges.Pose { G = v, Dir = d, Cap = Mathf.Atan2(vers.Dot(bs.X), vers.Dot(bs.Z)) + (v is Vestige.Mue or Vestige.Derive or Vestige.Enlisee ? 1.25f : 0.25f), Graine = 7 + (int)v, Phrase = ph, Vu = true }; x.Leve(q); await images(6); m.Ambiance.Suit(g, j.GlobalPosition, 0, true);
            // De près : la caméra à hauteur d'œil, à quatre mètres, la bête hors du champ.
            enregistre(nom); var c = q.N.GlobalPosition; var u = (j.GlobalPosition - c); u.Y = 0; u = u.Normalized().Rotated(Vector3.Up, 0.3f); j.Visible = false; m.Cam.Suit = false; m.Cam.LookAtFromPosition(c + u * 4.4f + Vector3.Up * 1.7f, c + Vector3.Up * 0.7f, Vector3.Up); await images(4); enregistre(nom + "-pres"); j.Visible = true; m.Cam.Suit = true; q.N.QueueFree();
        }
        if (voulue("vestige-forme")) { foreach (var z in new[] { Zone.Prairie, Zone.Desert, Zone.Savane, Zone.Neige }) { await Pose(EssaisSecrets.Zone_(p, z, 0, 0.985f), null, 0, 0.05f, 5f); bool ok = false; for (int i = 0; i < 12 && !ok; i++) { m.Cam.Lacet = i * 0.52f; await images(2); ok = x.Dresse(); } if (!ok) continue; await images(4); enregistre("vestige-forme"); break; } }
        m.Hud.Visible = hud;
    }
}
