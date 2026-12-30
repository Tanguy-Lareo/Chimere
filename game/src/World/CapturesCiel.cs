using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Le même endroit à toutes les heures et par tous les temps (« --shot=… --seul=ciel-prairie-aube,ciel-marais-orage… »).</summary>
public static class CapturesCiel
{
    static readonly (string nom, float heure, string temps, float force)[] Moments =
    {
        ("aube", 5.15f, null, 0), ("midi", 12f, null, 0), ("crepuscule", 18.75f, null, 0), ("nuit", 23.5f, null, 0), ("orage", 23.5f, "orage", 1f), ("brume", 8.2f, "brume", 1f),
        ("pluie", 14f, "pluie", 1f), ("neige", 14f, "neige", 1f), ("sable", 14f, "sable", 1f), ("lune", 21f, null, 0), ("regard", 23.5f, null, 0),
    };

    public static async Task Lance(Monde m, Func<string, bool> voulue, Func<int, Task> images, Action<string> enregistre)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var h = m.Ambiance.Heures; if (h == null) return; var mt = m.Ambiance.Meteo; var ta = Meteo.Impose; bool active = h.Active, change = mt.Active; var avant = Heures.Imposee;
        foreach (var z in Biomes.Terres)
        {
            string pays = z.ToString().ToLowerInvariant(); if (!Moments.Any(q => voulue($"ciel-{pays}-{q.nom}")) || p.Regions.All(r => r.Zone != z)) continue;
            m.Hud.Visible = false; if (m.Sauvages != null) m.Sauvages.Actives = false; if (m.Survie != null) m.Survie.Insensible = true;
            g.Rejoint(EssaisSecrets.Zone_(p, z, z is Zone.Desert or Zone.Neige ? 1 : 0, 0.97f)); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0.6f); m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = -0.55f; m.Cam.Tangage = 0.05f; m.Cam.Distance = 6f;
            foreach (var q in Moments)
            {
                if (!voulue($"ciel-{pays}-{q.nom}")) continue;
                h.Active = true; Heures.Imposee = q.heure; mt.Active = true; h.Vue = q.nom == "regard" ? 1 : 0; m.Cam.Tangage = q.nom == "lune" ? -0.12f : 0.05f; Meteo.Impose = (q.temps != null ? Enum.Parse<Temps>(q.temps, true) : Temps.Clair, q.force); m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(8); enregistre($"ciel-{pays}-{q.nom}");
            }
        }
        // Les bêtes de la nuit : une meute devant, un troupeau plus loin ; on ne voit d'abord que leurs yeux.
        if (voulue("nuit-yeux") && m.Sauvages != null)
        {
            var c = EssaisSecrets.Zone_(p, Zone.Prairie, 0, 0.97f); m.Hud.Visible = false; if (m.Survie != null) m.Survie.Insensible = true; g.Rejoint(c); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = 0.25f; m.Cam.Tangage = 0.02f; m.Cam.Distance = 4.5f;
            h.Active = mt.Active = true; Heures.Imposee = 23.5f; Meteo.Impose = (Temps.Clair, 0); m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(8);
            var av = m.Cam.Plan().avant; var dr = new Vector3(-av.Z, 0, av.X); m.Sauvages.Actives = false; foreach (var b in m.Sauvages.Betes.ToList()) if (b.Pos.Length() < 60) b.C.Visible = false;
            foreach (var (regime, l, e) in new[] { (Regime.Carnivore, 8f, -4.2f), (Regime.Carnivore, 11f, 3.5f), (Regime.Carnivore, 16f, -1.5f), (Regime.Herbivore, 38f, -8f), (Regime.Herbivore, 41f, -3f), (Regime.Herbivore, 40f, 4f) })
            {
                var nid = m.Sauvages.Nids.Where(n => n.E.Regime == regime && n.E.Pays != Zone.Mer && n.Sol == null && !n.E.Aveugle).OrderByDescending(n => n.E.Poids - n.Dir.DistanceTo(c) * 20f).First(); var o = av * l + dr * e; var s = m.Sauvages.Nait(nid, o);
                s.Cap = Mathf.Atan2(-o.X, -o.Z); s.C.Transform = new Transform3D(new Basis(Vector3.Up, s.Cap), s.Pos); GD.Print($"[ciel] {nid.E.Nom} {s.Pos} yeux {string.Join(',', s.C.Parts.Keys.Where(k => k.StartsWith("yeux")))} visible {s.C.Visible}");
            }
            await images(14); GD.Print($"[ciel] caméra {m.Cam.GlobalPosition} vers {-m.Cam.GlobalBasis.Z}, avant {av}, allumées {m.Nocturne.Allumees}, bêtes {m.Sauvages.Betes.Count}"); enregistre("nuit-yeux");
        }
        // Le grand prédateur, de nuit : une masse qui se découpe, et ses yeux.
        if (voulue("nuit-seigneur") && m.Sauvages?.Maitre is { } grand)
        {
            var c = EssaisSecrets.Zone_(p, Zone.Prairie, 0, 0.97f); m.Hud.Visible = false; if (m.Survie != null) m.Survie.Insensible = true; g.Rejoint(c); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = 0.25f; m.Cam.Tangage = 0.04f; m.Cam.Distance = 7f;
            h.Active = mt.Active = true; Heures.Imposee = 23.5f; Meteo.Impose = (Temps.Clair, 0); h.Vue = 0; m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(8); m.Sauvages.Actives = false; foreach (var b in m.Sauvages.Betes.ToList()) b.C.Visible = false;
            var o = m.Cam.Plan().avant.Rotated(Vector3.Up, -0.24f) * 15f; var s = grand.Prend(o); s.Cap = Mathf.Atan2(-o.X, -o.Z) + 0.35f; s.C.Transform = new Transform3D(new Basis(Vector3.Up, s.Cap), s.Pos); await images(90); enregistre("nuit-seigneur");
        }
        h.Active = active; Heures.Imposee = avant; mt.Active = change; Meteo.Impose = ta; m.Hud.Visible = true;
    }
}
