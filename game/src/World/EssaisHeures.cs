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
        float garde = h.Phase; h.Phase = Heures.Naissance; h.Suit(0, true); controle("première arrivée au matin", h.Haut > 0.15f && h.Matin > 0.6f, $"hauteur {h.Haut:0.00}, {h.Heure:0.0} h"); float jour = 0, nuit = 0, noire = 0, saut = 0, tourne = 0; var l0 = h.Lumiere * h.Eclat; var d0 = h.Lumiere;
        for (float t = 0; t < Heures.Tour; t += 1f) { h.Suit(1f, false); if (h.Haut > 0) jour++; else nuit++; if (h.Nuit > 0.9f) noire++; var l = h.Lumiere * h.Eclat; saut = Mathf.Max(saut, l.DistanceTo(l0)); if (h.Eclat > 0.05f) tourne = Mathf.Max(tourne, h.Lumiere.AngleTo(d0)); l0 = l; d0 = h.Lumiere; }
        controle("jour plus long que la nuit", jour / 60 is > 18 and < 24 && nuit < jour * 0.85f && nuit > 6 * 60, $"{jour / 60:0.0} min de soleil, {nuit / 60:0.0} min sans, dont {noire / 60:0.0} de nuit pleine");
        controle("la lumière ne saute pas", saut < 0.05f && tourne < Mathf.DegToRad(3.2f), $"écart par seconde {saut:0.000}, rotation {Mathf.RadToDeg(tourne):0.0}°");

        await Partout(m, controle, images);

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
            // Le troupeau : dispersé le jour, serré la nuit. Au calme : une meute de passage l'éparpillerait.
            v.SansMeute = true;
            var nid = v.Nids.Where(n => n.E.Regime == Regime.Herbivore && n.E.Pays != Zone.Mer && n.Sol == null && n.Effectif >= 2).OrderBy(n => n.Dir.DistanceTo(p.Depart)).First(); var ecarts = new List<float>(); int yeux = 0, autour = 0;
            foreach (float heure in new[] { 12f, 0f })
            {
                Heures.Imposee = heure; var b = Planete.Base(nid.Dir); g.Rejoint((nid.Dir * p.Rayon + b.X * 46f).Normalized()); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); v.Presse = true; v.Actives = true; for (int i = 0; i < 600 && nid.Membres.Count < Math.Min(2, nid.Effectif - nid.Morts); i++) await images(1);
                v.Presse = false; float somme = 0; int n = 0; for (int i = 0; i < 60 * 80; i++) { await images(1); if (i < 60 * 25 || i % 30 != 0) continue; foreach (var s in nid.Membres) if (s.Vivante && s.Etat is not (Etat.Fuit or Etat.Recule)) { somme += (s.Pos - v.Place(nid)).Length(); n++; } yeux = Math.Max(yeux, m.Nocturne.Allumees); autour = Math.Max(autour, v.Betes.Count); }
                ecarts.Add(n > 0 ? somme / n : -1); GD.Print($"[essai]     troupeau à {heure:0} h : {nid.Membres.Count} bêtes, {string.Join(", ", nid.Membres.Select(s => $"{s.Etat} à {(s.Pos - v.Place(nid)).Length():0.0} m"))} ; meutes parties {v.Meutes}");
            }
            controle("la nuit resserre le troupeau", ecarts[1] >= 0 && ecarts[1] < 8f && ecarts[1] < ecarts[0], $"{nid.E.Nom} : à {ecarts[0]:0.0} m du nid le jour, {ecarts[1]:0.0} m la nuit"); v.SansMeute = false; controle("yeux dans le noir", yeux > 0, $"{yeux} paire(s) pour {autour} bêtes"); v.Actives = false;
        }

        // Des yeux de nuit.
        float Clarte() { a.Suit(g, Vector3.Zero, 0, true); return a.Env.TonemapExposure * a.Env.AmbientLightEnergy; } Heures.Imposee = 0f; h.Vue = 0; float sans = Clarte(); h.Vue = 1; float avec = Clarte(); Heures.Imposee = 12f; float midi = Clarte(); h.Vue = 0; float midi0 = Clarte();
        bool Nocturne_(string animal) => CreatureStats.Compute(CreatureBlueprint.Pure(animal)).Has("vision_nocturne"); controle("des yeux pour la nuit", avec > sans * 1.4f && Mathf.IsEqualApprox(midi, midi0) && Nocturne_("loup") && Nocturne_("effraie") && Nocturne_("roussette") && !Nocturne_("poney"), $"clarté {sans:0.00} → {avec:0.00} la nuit, inchangée le jour");

        // L'heure creuse attend la nuit profonde.
        if (m.Secrets is { } x && p.Secrets.Portes.Contains(Secret.Cortege)) { Heures.Imposee = 12f; for (int i = 0; i < 60 * 120 && x.Passent; i++) await images(1); x.Creuse = 0; await images(400); bool auJour = x.Passent; Heures.Imposee = 0f; x.Creuse = 0; for (int i = 0; i < 2400 && !x.Passent; i++) await images(1); controle("l'heure creuse vient au plus noir", !auJour && x.Passent, x.Passent ? $"ils passent à {x.Proche:0} m" : "personne"); }

        // Mémoire.
        Heures.Imposee = null; Meteo.Impose = null; h.Phase = 0.4321f; w.Age = 1234f; await images(3); m.Exploration.Carnet.Enregistre(); var relu = new Carnet(p.Param).F; controle("l'heure est gardée", relu.Heure is { } q0 && Mathf.Abs(q0 - 0.4321f) < 0.001f && Mathf.Abs(relu.AgeCiel - 1234f) < 1f, $"{relu.Heure:0.0000}, ciel {relu.AgeCiel:0} s");

        // Coût : tout ce qui suit l'heure, y compris le ciel et la brume.
        var c = Stopwatch.StartNew(); const int N = 3000; for (int i = 0; i < N; i++) { h.Suit(1 / 60f, false); w.Suit(g.Ici(j.GlobalPosition), 1 / 60f, false); h.Teinte(p.Climats[0]); } double ms = c.Elapsed.TotalMilliseconds / N; h.Phase = Heures.Naissance + 0.42f; int reflets = a.Reflets; await images(60 * 60); reflets = a.Reflets - reflets;
        controle("coût", ms < 0.05 && m.Nocturne.Total / Math.Max(1, m.Nocturne.Images) < 0.15, $"heure et temps {ms * 1000:0} µs, yeux et le reste {1000 * m.Nocturne.Total / Math.Max(1, m.Nocturne.Images):0} µs par image ; {reflets} reflets du ciel en une minute de couchant ; aucun maillage"); h.Phase = garde;
    }

    static async Task Partout(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var h = m.Ambiance.Heures;
        // La même heure partout, à un léger décalage près : ni couture à l'antiméridien, ni aux pôles, et on ne dépasse pas le soleil.
        {
            float pas = 1f / p.Rayon, pente = 0, bas = 9, haut = -9;
            for (float lat = -1.57f; lat < 1.57f; lat += 0.05f) for (float lon = -Mathf.Pi; lon < Mathf.Pi; lon += 0.02f) { var d = D(lon, lat); var b = Planete.Base(d); float q = h.PhaseA(d); bas = Mathf.Min(bas, q); haut = Mathf.Max(haut, q); foreach (var v in new[] { b.X, b.Z }) pente = Mathf.Max(pente, Mathf.Abs(h.PhaseA((d + v * pas).Normalized()) - q)); }
            float couture = Mathf.Abs(h.PhaseA(D(Mathf.Pi - 1e-4f, 0.4f)) - h.PhaseA(D(-Mathf.Pi + 1e-4f, 0.4f))); float part = pente * Heures.Allure * Heures.Tour;
            controle("la même heure partout", (haut - bas) * 24 < 1.2f && couture < 1e-4f && part < 0.51f, $"{(haut - bas) * 24 * 60:0} minutes d'horloge d'un bord à l'autre, {couture * 24 * 60:0.00} à l'antiméridien ; à {Heures.Allure:0} m/s, le temps change d'au plus {100 * part:0} %");
        }
        // Une bête qui court vers l'est, puis vers l'ouest : l'heure, les ombres et la carte la suivent sans se contredire.
        // Elle part d'où la voie est la plus dégagée, et contourne ce qui l'arrête.
        Vector3 Mieux(int sens)
        {
            float mieux = -1; var ou = p.Depart; for (float lat = -0.9f; lat <= 0.9f; lat += 0.1f) for (float lon = -3.1f; lon < 3.1f; lon += 0.25f)
            {
                float sec = 0, y0 = 0; for (float l = 0; l < 1500; l += 20) { float ou_ = lon - sens * l / (p.Rayon * Mathf.Cos(lat)), y = p.Altitude(D(ou_, lat)); if (y < 0.4f || l > 0 && Mathf.Abs(y - y0) > 9f) { if (l < 40) { sec = -1; break; } } else sec++; y0 = y; }
                if (sec > mieux) { mieux = sec; ou = D(lon, lat); }
            }
            return ou;
        }
        static Vector3 D(float lon, float lat) => new(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
        foreach (int sens in new[] { 1, -1 })
        {
            h.Phase = 0.86f; g.Rejoint(Mieux(sens)); j.Place(Vector3.Zero, 0); await images(5); Vector3 Vers(Vector3 v) => g.VersScene(v) - g.VersScene(Vector3.Zero); (Vector3 est, Vector3 nord) Axes() { var d = g.Ici(j.GlobalPosition); var e = Vector3.Up.Cross(d).Normalized(); return (Vers(e), Vers(d.Cross(e))); }
            float lent = 9, vif = -9, chemin = 0, ecart = 0, tour = 0, heure0 = h.Heure; int recule = 0; var avant = g.Ici(j.GlobalPosition); float f0 = h.PhaseA(avant), h0 = h.Heure, az0 = 9; const int S = 240; j.Sprint = true; int cote = 1, devie = 0, insiste = 0, dernier = -99;
            for (int t = 0; t < S; t++)
            {
                for (int i = 0; i < 60; i++) { j.Voulu = (Axes().est.Normalized() * sens).Rotated(Vector3.Up, devie > 0 ? cote * Mathf.Min(2.2f, 0.9f + 0.35f * insiste) : 0); if (m.Survie != null) m.Survie.Endurance = m.Survie.EnduranceMax; await images(1); }
                var ici = g.Ici(j.GlobalPosition); float f = h.PhaseA(ici) + (h.Phase < 0.5f ? 1 : 0); chemin += ici.AngleTo(avant) * p.Rayon; if (--devie <= 0 && ici.AngleTo(avant) * p.Rayon < 2f) { if (t - dernier > 25) insiste = 0; dernier = t; insiste++; devie = 3 + 2 * insiste; if (insiste % 5 == 0) cote = -cote; }   // bloquée encore au même endroit : elle garde son côté et s'écarte davantage
                if (OS.GetCmdlineUserArgs().Contains("--trace") && ici.AngleTo(avant) * p.Rayon < 2f) GD.Print($"[essai]     {t} s : {ici.AngleTo(avant) * p.Rayon:0.0} m, chemin {chemin:0}, {Biomes.Nom(p.ZoneAt(ici))}, pente {p.Aplomb(ici):0.00}, y {j.GlobalPosition.Y:0.0} sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0}, nage {j.Nage}, coincée {j.Coincee}, mur {j.IsOnWall()}, libre {!j.TestMove(j.GlobalTransform, Vector3.Up * 0.3f)}, vise {j.Vise != null}, touche {string.Join(" | ", Enumerable.Range(0, j.GetSlideCollisionCount()).Select(j.GetSlideCollision).Select(x => $"{(x.GetCollider() as Node)?.Name} {string.Join(",", (x.GetCollider() as Node)?.GetGroups() ?? new())} {x.GetNormal():0.0}").Distinct())}"); float r = (f - f0) * Heures.Tour; lent = Mathf.Min(lent, r); vif = Mathf.Max(vif, r); f0 = f; avant = ici;
                if (Mathf.PosMod(h.Heure - h0 + 12, 24) - 12 <= 0) recule++; h0 = h.Heure;
                // Dans le repère du terrain : azimut du soleil de la scène contre celui de la carte.
                var (e, n) = Axes(); float az = Mathf.Atan2(h.Soleil.Dot(n), h.Soleil.Dot(e)); var c = h.Carte(ici).vers; if (h.Haut > 0) ecart = Mathf.Max(ecart, Mathf.Abs(Mathf.AngleDifference(az, Mathf.Atan2(c.Y, c.X)))); if (az0 < 9) tour = Mathf.Max(tour, Mathf.Abs(Mathf.AngleDifference(az, az0))); az0 = az;
            }
            j.Sprint = false; j.Voulu = Vector3.Zero; float passe = Mathf.PosMod(h.Heure - heure0, 24) / 24 * Heures.Tour;
            controle(sens > 0 ? "course vers l'est" : "course vers l'ouest", lent > 0.5f && vif < 1.5f && recule == 0 && chemin > S * 3f && ecart < Mathf.DegToRad(6) && tour < Mathf.DegToRad(3.2f), $"{chemin:0} m en {S / 60} min ; le temps va de {lent:0.00} à {vif:0.00} fois son pas, l'heure affichée avance de {passe:0} s pour {S} s ; soleil et carte à {Mathf.RadToDeg(ecart):0.0}° près, ombres {Mathf.RadToDeg(tour):0.0}° par seconde au plus");
        }
        h.Phase = 0; g.Rejoint(p.Depart); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); await images(5);
    }
}
