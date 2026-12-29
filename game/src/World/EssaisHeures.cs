using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>« --planete=7 --cycle --essai --volet=heures » : durées du jour et de la nuit, temps par biome, effets, mémoire de l'heure, coût.</summary>
static class EssaisHeures
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var a = m.Ambiance; var h = a.Heures; var w = a.Meteo; if (m.Survie != null) m.Survie.Insensible = true;
        controle("l'heure tourne à la demande", h.Active && w.Active, "sans « --cycle », essais et captures gardent la lumière fixe"); if (!h.Active) return;
        g.Rejoint(p.Depart); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); await images(5);

        // Durées, pour une bête qui ne bouge pas.
        float garde = h.Phase; h.Phase = Heures.Naissance(p.Depart); h.Suit(0, true); controle("première arrivée au matin", h.Haut > 0.15f && h.Matin > 0.6f, $"hauteur {h.Haut:0.00}, {h.Heure:0.0} h"); float jour = 0, nuit = 0, noire = 0, saut = 0, tourne = 0; var l0 = h.Lumiere * h.Eclat; var d0 = h.Lumiere;
        for (float t = 0; t < Heures.Tour; t += 1f) { h.Suit(1f, false); if (h.Haut > 0) jour++; else nuit++; if (h.Nuit > 0.9f) noire++; var l = h.Lumiere * h.Eclat; saut = Mathf.Max(saut, l.DistanceTo(l0)); if (h.Eclat > 0.05f) tourne = Mathf.Max(tourne, h.Lumiere.AngleTo(d0)); l0 = l; d0 = h.Lumiere; }
        controle("jour plus long que la nuit", jour / 60 is > 18 and < 24 && nuit < jour * 0.85f && nuit > 6 * 60, $"{jour / 60:0.0} min de soleil, {nuit / 60:0.0} min sans, dont {noire / 60:0.0} de nuit pleine (à {Mathf.RadToDeg(Mathf.Asin(p.Depart.Y)):0}° de l'équateur)");
        controle("la lumière ne saute pas", saut < 0.05f && tourne < Mathf.DegToRad(3.2f), $"écart par seconde {saut:0.000}, rotation {Mathf.RadToDeg(tourne):0.0}°");

        // L'autre face.
        h.Phase = Mathf.Atan2(p.Depart.Z, p.Depart.X) / Mathf.Tau; h.Suit(0, true); float ici = h.Haut; g.Rejoint(new Vector3(-p.Depart.X, p.Depart.Y, -p.Depart.Z)); a.Suit(g, Vector3.Zero, 0, true); float labas = h.Haut; float force = a.Soleil.LightEnergy; g.Rejoint(p.Depart); a.Suit(g, Vector3.Zero, 0, true);
        controle("l'autre face est dans la nuit", ici > 0.5f && labas < 0 || Heures.Commune, $"ici {ici:0.00}, là-bas {labas:0.00} ; lumière {force:0.00} contre {a.Soleil.LightEnergy:0.00}");

        // Le temps, biome par biome, sur six heures.
        var part = new Dictionary<Zone, float[]>(); var f = new float[6]; float vieux = w.Age;
        foreach (var z in Biomes.Terres) foreach (var r in p.Regions.Where(r => r.Zone == z && p.ZoneAt(r.Dir) == z).Take(4)) { if (!part.TryGetValue(z, out var s)) part[z] = s = new float[7]; for (float t = 0; t < 6 * 3600; t += 60) { w.Lieu(r.Dir, t, f); s[6]++; for (int i = 1; i < 6; i++) if (f[i] > 0.4f) s[i]++; } }
        string Noms(float[] s) => string.Join(" ", Enumerable.Range(1, 5).Where(i => s[i] > 0).Select(i => $"{(Temps)i} {100 * s[i] / s[6]:0}%")); bool Hors(Zone z, Temps t) => part.TryGetValue(z, out var s) && s[(int)t] > 0;
        var temperes = new[] { Zone.Prairie, Zone.Marais, Zone.Bosquet, Zone.Jungle, Zone.Desert, Zone.Neige }.Where(part.ContainsKey).ToList(); var charge = temperes.Select(z => part[z].Skip(1).Take(5).Sum() / part[z][6]).ToList();
        controle("temps par biome", charge.Average() is > 0.12f and < 0.55f && !Hors(Zone.Desert, Temps.Neige) && !Hors(Zone.Neige, Temps.Sable) && !Hors(Zone.Desert, Temps.Pluie) && !Hors(Zone.Cristal, Temps.Pluie), string.Join(" ; ", part.Select(q => $"{Biomes.Nom(q.Key)} : {(Noms(q.Value) is { Length: > 0 } n ? n : "clair")}")));
        w.Age = vieux;

        // Effets.
        float Soif(Temps t) { Meteo.Impose = (t, 1f); w.Suit(Vector3.Up, 0, true); return w.Soif; } float pluie = Soif(Temps.Pluie), sable = Soif(Temps.Sable), clair = Soif(Temps.Clair);
        controle("la pluie désaltère, le sable assèche", pluie < 0.6f && sable is > 1.1f and < 1.5f && clair == 1f, $"soif × {pluie:0.00}, × {sable:0.00}, × {clair:0.00}");
        if (m.Sauvages is { } v)
        {
            Meteo.Impose = (Temps.Orage, 1f); w.Suit(Vector3.Up, 0, true); await images(3); controle("l'orage couvre les pas et les odeurs", v.Bruit_ < 0.75f && v.Odeur < 0.75f && v.Vue < 1f, $"bruit {v.Bruit_:0.00}, odeur {v.Odeur:0.00}, vue {v.Vue:0.00}");
            int foudre = m.Nocturne.Eclairs, tombes = m.Dangers.Tombes; await images(60 * 50); controle("orage de passage", m.Nocturne.Eclairs > foudre && m.Dangers.Tombes == tombes, $"{m.Nocturne.Eclairs - foudre} éclairs au loin en 50 s, aucun sur la bête"); Meteo.Impose = (Temps.Clair, 0);
            // Le troupeau : dispersé le jour, serré la nuit.
            var nid = v.Nids.Where(n => n.E.Regime == Regime.Herbivore && n.E.Pays != Zone.Mer && n.Sol == null && n.Effectif >= 2).OrderBy(n => n.Dir.DistanceTo(p.Depart)).First(); var ecarts = new List<float>(); int yeux = 0, autour = 0;
            foreach (float heure in new[] { 12f, 0f })
            {
                Heures.Imposee = heure; var b = Planete.Base(nid.Dir); g.Rejoint((nid.Dir * p.Rayon + b.X * 46f).Normalized()); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); v.Presse = true; v.Actives = true; for (int i = 0; i < 600 && nid.Membres.Count < Math.Min(2, nid.Effectif - nid.Morts); i++) await images(1);
                v.Presse = false; float somme = 0; int n = 0; for (int i = 0; i < 60 * 80; i++) { await images(1); if (i < 60 * 25 || i % 30 != 0) continue; foreach (var s in nid.Membres) if (s.Vivante && s.Etat is not (Etat.Fuit or Etat.Recule)) { somme += (s.Pos - v.Place(nid)).Length(); n++; } yeux = Math.Max(yeux, m.Nocturne.Allumees); autour = Math.Max(autour, v.Betes.Count); }
                ecarts.Add(n > 0 ? somme / n : -1);
            }
            controle("la nuit resserre le troupeau", ecarts[1] >= 0 && ecarts[1] < 8f && ecarts[1] < ecarts[0], $"{nid.E.Nom} : à {ecarts[0]:0.0} m du nid le jour, {ecarts[1]:0.0} m la nuit"); controle("yeux dans le noir", yeux > 0, $"{yeux} paire(s) pour {autour} bêtes"); v.Actives = false;
        }

        // Des yeux de nuit.
        float Clarte() { a.Suit(g, Vector3.Zero, 0, true); return a.Env.TonemapExposure * a.Env.AmbientLightEnergy; } Heures.Imposee = 0f; h.Vue = 0; float sans = Clarte(); h.Vue = 1; float avec = Clarte(); Heures.Imposee = 12f; float midi = Clarte(); h.Vue = 0; float midi0 = Clarte();
        bool Nocturne_(string animal) => CreatureStats.Compute(CreatureBlueprint.Pure(animal)).Has("vision_nocturne"); controle("des yeux pour la nuit", avec > sans * 1.4f && Mathf.IsEqualApprox(midi, midi0) && Nocturne_("loup") && Nocturne_("effraie") && Nocturne_("roussette") && !Nocturne_("poney"), $"clarté {sans:0.00} → {avec:0.00} la nuit, inchangée le jour");

        // L'heure creuse attend la nuit profonde.
        if (m.Secrets is { } x && p.Secrets.Portes.Contains(Secret.Cortege)) { Heures.Imposee = 12f; x.Creuse = 0; await images(400); bool auJour = x.Passent; Heures.Imposee = 0f; x.Creuse = 0; for (int i = 0; i < 2400 && !x.Passent; i++) await images(1); controle("l'heure creuse vient au plus noir", !auJour && x.Passent, x.Passent ? $"ils passent à {x.Proche:0} m" : "personne"); }

        // Mémoire.
        Heures.Imposee = null; Meteo.Impose = null; h.Phase = 0.4321f; w.Age = 1234f; await images(3); m.Exploration.Carnet.Enregistre(); var relu = new Carnet(p.Param).F; controle("l'heure est gardée", relu.Heure is { } q0 && Mathf.Abs(q0 - 0.4321f) < 0.001f && Mathf.Abs(relu.AgeCiel - 1234f) < 1f, $"{relu.Heure:0.0000}, ciel {relu.AgeCiel:0} s");

        // Coût : tout ce qui suit l'heure, y compris le ciel et la brume.
        var c = Stopwatch.StartNew(); const int N = 3000; for (int i = 0; i < N; i++) { h.Suit(1 / 60f, false); w.Suit(g.Ici(j.GlobalPosition), 1 / 60f, false); h.Teinte(p.Climats[0]); } double ms = c.Elapsed.TotalMilliseconds / N; h.Phase = Heures.Naissance(p.Depart) + 0.42f; int reflets = a.Reflets; await images(60 * 60); reflets = a.Reflets - reflets;
        controle("coût", ms < 0.05 && m.Nocturne.Total / Math.Max(1, m.Nocturne.Images) < 0.15, $"heure et temps {ms * 1000:0} µs, yeux et le reste {1000 * m.Nocturne.Total / Math.Max(1, m.Nocturne.Images):0} µs par image ; {reflets} reflets du ciel en une minute de couchant ; aucun maillage"); h.Phase = garde;
    }
}
