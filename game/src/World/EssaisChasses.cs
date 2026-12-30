using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Les chasses entre bêtes, sans que le joueur s'en mêle. « --vie --volet=curee [--trace] » : le grand prédateur affamé, lâché à chaque étape de sa
/// ronde, terrain compris, et non sur la plus belle plaine. « --cycle --volet=chasses [--minutes=60] » : ce que voit un joueur qui se promène.
/// </summary>
static class EssaisChasses
{
    static bool Dit(string s) => OS.GetCmdlineUserArgs().Contains(s);
    static float Plat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    public static async Task Curee(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var v = m.Sauvages; var j = m.Joueur; var g = m.Globe; var p = g.P; if (v.Maitre is not { } q) { controle("grand prédateur", false, "aucun sur cette planète"); return; }
        m.Survie.Insensible = true; var temps = new List<float>(); var rates = new List<string>(); int id = 98000;
        for (int e = Dit("--montagne") ? 99 : 0; e < q.Circuit.Count; e++)
        {
            var d = q.Circuit[e]; q.Ecarte = true; await images(3); var b = Planete.Base(d); g.Rejoint((d + b.X * 40f / p.Rayon).Normalized(), d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, Mathf.Pi); await images(10); q.Ecarte = false;
            var ou = g.VersScene(d * p.Rayon); ou.Y = g.HeightAt(ou.X, ou.Z); q.Place(d); foreach (var o in v.Betes.Where(o => o != q.Bete).ToList()) v.Enleve(o); var s = q.Bete ?? q.Prend(ou); s.Pos = ou; s.Vie = s.E.Vie; s.Souffle = 1; s.Vitesse = 0; q.Essaie(Seigneur.Humeur.Patrouille); s.Faim = 1;
            // Un troupeau du pays, à trente mètres.
            var pays = p.ZoneAt(d); var esp = v.Especes.Where(x => x.Regime == Regime.Herbivore && x.Pays != Zone.Mer && x.Stats.Aisance < 1f).OrderByDescending(x => x.Pays == pays).ThenBy(x => x.Id).First(); var troupe = new List<Sauvage>();
            for (int i = 0; i < 40 && troupe.Count < 3; i++) { float a = i * 2.4f; var c = s.Pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (28f + i * 0.4f); c.Y = g.HeightAt(c.X, c.Z); if (g.Emerge(c.X, c.Z) > 0.4f) troupe.Add(v.Nait(new Nid { Id = id++, Dir = g.Ici(c), E = esp, Effectif = 0 }, c)); }
            Sauvage mort = null; void Note(Sauvage o, bool moi) { if (!moi && o != s) mort ??= o; } v.Tuee += Note; int t = 0, cibles = 0, coups = 0; float vie = 0, pres = 99, fige = 0; Sauvage der = null; var etats = new Dictionary<string, int>();
            for (; t < 7200 && mort == null; t++)
            {
                if (t % 30 == 0) { q.Oublie(); float l = Plat(j.GlobalPosition, s.Pos); if (l is > 60f or < 24f) { var de = j.GlobalPosition - s.Pos; de.Y = 0; var x = s.Pos + (de.LengthSquared() < 1 ? Vector3.Back : de.Normalized()) * 40f; x.Y = g.HeightAt(x.X, x.Z); j.Place(x, 0); } }
                // Le troupeau est parti : il en vient un autre, comme sur une vraie ronde.
                if (t % 1200 == 1199 && !v.Betes.Any(o => o != s && o.Vivante && Plat(o.Pos, s.Pos) < 60f)) { float a = t; var c = s.Pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 30f; c.Y = g.HeightAt(c.X, c.Z); if (g.Emerge(c.X, c.Z) > 0.4f) v.Nait(new Nid { Id = id++, Dir = g.Ici(c), E = esp, Effectif = 0 }, c); }
                await images(1); string et = $"{q.Etat}/{s.Etat}"; etats[et] = etats.GetValueOrDefault(et) + 1; if (s.Bete != der) { der = s.Bete; if (der != null) { cibles++; vie = der.Vie; } } if (der != null) { pres = Mathf.Min(pres, Plat(der.Pos, s.Pos)); if (der.Vie < vie - 1f) coups++; vie = der.Vie; if (s.Vitesse < 0.3f && s.Etat == Etat.Traque) fige++; }
                if (Dit("--trace") && t % 60 == 0) GD.Print($"[essai]     {t / 60} s : {q.Etat}/{s.Etat} T {s.T:0.0} faim {s.Faim:0.00} souffle {s.Souffle:0.00} vite {s.Vitesse:0.0} cap→but {Mathf.RadToDeg(Mathf.AngleDifference(s.Cap, der == null ? s.Cap : Mathf.Atan2(der.Pos.X - s.Pos.X, der.Pos.Z - s.Pos.Z))):0}° dévie {s.TDevie:0.0} coup {s.TCoup:0.0} | {(der == null ? "personne" : $"{der.E.Nom} à {Plat(der.Pos, s.Pos):0.0} m (portée {v.PorteeDe(s):0.0}), dénivelé {der.Pos.Y - s.Pos.Y:0.0}, {der.Etat} {der.Vitesse:0.0} m/s, vie {der.Vie:0}")} | {v.Betes.Count(o => o.Vivante && o != s)} proies");
            }
            v.Tuee -= Note; string res = mort != null ? $"{mort.E.Nom} en {t / 60f:0} s" : $"RIEN ; {string.Join(", ", etats.OrderByDescending(x => x.Value).Take(4).Select(x => $"{x.Key} {x.Value / 60} s"))} ; figé {fige / 60:0} s"; GD.Print($"[essai]   étape {e + 1}, {Biomes.Nom(pays)}, aplomb {p.Aplomb(d):0.00} : {res} ; {cibles} cibles, {coups} coups, au plus près {pres:0.0} m");
            if (mort != null) temps.Add(t / 60f); else rates.Add($"étape {e + 1}"); foreach (var o in v.Betes.Where(o => o != s).ToList()) v.Enleve(o);
        }
        // Une bête dans les galeries, juste sous ses pattes, d'autres au dehors : il ne s'acharne pas sur la roche.
        if (v.Nids.Where(n => n.Sol != null).OrderBy(n => n.Dir.DistanceTo(q.Centre)).FirstOrDefault(n => { var d = n.Dir; return p.Altitude(d) > n.Sol + 9f; }) is { } fond)
        {
            q.Ecarte = true; await images(3); var b = Planete.Base(fond.Dir); g.Rejoint((fond.Dir + b.X * 40f / p.Rayon).Normalized(), fond.Dir); j.Place(Vector3.Zero, Mathf.Pi); await images(10); q.Ecarte = false; foreach (var o in v.Betes.Where(o => o != q.Bete).ToList()) v.Enleve(o);
            var dessous = v.Place(fond); var ou = dessous; ou.Y = g.HeightAt(ou.X, ou.Z); var chezLui = q.Centre; q.Centre = fond.Dir; /* hors de son territoire, il ne prend rien */ q.Place(fond.Dir); var s = q.Bete ?? q.Prend(ou); s.Pos = ou; s.Souffle = 1; q.Essaie(Seigneur.Humeur.Patrouille); s.Faim = 1; var esp = v.Especes.First(x => x.Regime == Regime.Herbivore && x.Pays != Zone.Mer && x.Stats.Aisance < 1f);
            var cachee = v.Nait(new Nid { Id = id++, Dir = fond.Dir, Sol = fond.Sol, E = esp, Effectif = 0 }, dessous); for (int i = 0, n = 0; i < 40 && n < 3; i++) { float a = i * 2.4f; var c = s.Pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 30f; c.Y = g.HeightAt(c.X, c.Z); if (g.Emerge(c.X, c.Z) > 0.4f) { v.Nait(new Nid { Id = id++, Dir = g.Ici(c), E = esp, Effectif = 0 }, c with { Y = 1e4f }); n++; } }
            Sauvage mort = null; void Note(Sauvage o, bool moi) { if (!moi && o != s) mort ??= o; } v.Tuee += Note; int t = 0, vain = 0; for (; t < 7200 && mort == null; t++) { if (t % 30 == 0) { q.Oublie(); float l = Plat(j.GlobalPosition, s.Pos); if (l is > 60f or < 24f) { var x = s.Pos + new Vector3(40f, 0, 0); x.Y = g.HeightAt(x.X, x.Z); j.Place(x, 0); } } await images(1); if (s.Bete == cachee) vain++;
                if (Dit("--trace") && t % 300 == 0) GD.Print($"[essai]     {t / 60} s : {q.Etat}/{s.Etat} faim {s.Faim:0.00} souffle {s.Souffle:0.00} vite {s.Vitesse:0.0} suit {(s.Bete == null ? "personne" : s.Bete.E.Nom)} ; bêtes : {string.Join(", ", v.Betes.Where(o => o != s).Select(o => $"{(o == cachee ? "cachée" : o.E.Nom)} à {Plat(o.Pos, s.Pos):0} m, dénivelé {o.Pos.Y - s.Pos.Y:0}, {o.Etat}, dessous {o.Dessous}"))}"); } v.Tuee -= Note;
            q.Centre = chezLui;
            controle("il ne chasse pas à travers la montagne", vain < 60 && mort != null && mort != cachee, $"{(mort == null ? "rien" : mort.E.Nom)} en {t / 60} s, {vain / 60f:0.0} s à suivre la bête cachée {ou.Y - dessous.Y:0} m plus bas");
        }
        temps.Sort(); controle("affamé, il tue partout sur sa ronde", rates.Count == 0, $"{temps.Count} chasses sur {q.Circuit.Count}, {(temps.Count > 0 ? $"de {temps[0]:0} à {temps[^1]:0} s, médiane {temps[temps.Count / 2]:0} s" : "")} ; {string.Join(", ", rates)}");
    }

    class Poursuite { public string Qui, Quoi; public (object, object) Cle; public bool Grand, Petite; public float De, Duree, Pres = 99, Loin; public string Fin = "en cours"; public int Vu; }

    /// <summary>Un joueur se promène, sans chasser ni être mordu : combien de chasses entre bêtes commencent à moins de soixante mètres de lui, et comment finissent-elles ?</summary>
    public static async Task Alentour(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var v = m.Sauvages; var j = m.Joueur; var g = m.Globe; var p = g.P; float minutes = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--minutes=")) is { } o0 ? float.Parse(o0[10..]) : 60; const float Bloc = 5f; int blocs = Mathf.CeilToInt(minutes / Bloc);
        var hasard = new Random(23); float R(float a, float b) => a + (b - a) * (float)hasard.NextDouble(); m.Survie.Insensible = true; v.Actives = true; if (v.Maitre is { } q) q.Ecarte = false; if (m.Ambiance.Heures.Active) { Heures.Imposee = null; Meteo.Impose = null; }
        // Des départs au hasard des terres, comme une exploration : ni choisis pour leurs nids, ni pour leur calme.
        var axes = Planete.Base(p.Depart); var lieux = new List<Vector3>(); for (int i = 0; i < 6000 && lieux.Count < blocs; i++) { float a = R(0, Mathf.Tau), l = R(60, 750) / p.Rayon; var d = (p.Depart + (axes.X * Mathf.Cos(a) + axes.Z * Mathf.Sin(a)) * l).Normalized(); if (p.Altitude(d) > 0.8f && !Biomes.Special(p.ZoneAt(d)) && lieux.All(x => x.AngleTo(d) * p.Rayon > 60f)) lieux.Add(d); }
        {
            var ch = v.Nids.Where(n => n.E.Chasse && n.E.Regime == Regime.Carnivore && n.E.Pays != Zone.Mer && n.Sol == null && !n.E.Unique).ToList(); var tr = v.Nids.Where(n => n.E.Regime == Regime.Herbivore && n.E.Pays != Zone.Mer && n.Sol == null).ToList(); float Voisin(Nid c, bool mangeable) => tr.Where(h => !mangeable || h.E.Vie < c.E.Vie * 1.8f && h.E.Stats.Aisance < 1f).Select(h => h.Dir.AngleTo(c.Dir) * p.Rayon).DefaultIfEmpty(999).Min();
            string Part(bool m, float l) => $"{ch.Count(c => Voisin(c, m) < l) * 100 / ch.Count} %"; GD.Print($"[essai]   {ch.Count} tanières au dehors, {tr.Count} troupeaux ; un troupeau à moins de 40/60/80/100 m : {Part(false, 40)}/{Part(false, 60)}/{Part(false, 80)}/{Part(false, 100)}, à 130 m : {Part(false, 130)}");
        }
        var cours = new Dictionary<Sauvage, Poursuite>(); var faites = new List<Poursuite>(); var tuees = new List<(Sauvage qui, Sauvage par)>(); void Tombe(Sauvage b, bool moi) { if (!moi) tuees.Add((b, null)); } v.Tuee += Tombe; double heures = 0; int nids = 0, nidsVides = 0, betes = 0, herb = 0, carn = 0, mesures = 0;
        var pistes = new Dictionary<Sauvage, (Sauvage o, int t)>();
        for (int n = 0; n < lieux.Count; n++)
        {
            pistes.Clear(); g.Rejoint(lieux[n]); j.Place(Vector3.Zero, 0); m.Cam.Cadre(j, g); await images(5); foreach (var c in cours.Values) { c.Fin = "perdue de vue"; faites.Add(c); } cours.Clear(); var but = lieux[n]; float pause = 0; int avant = faites.Count; var vus = new HashSet<Nid>();
            for (int t = 0; t < Bloc * 60 * 6; t++)
            {
                await images(10); heures += 10 / 60.0 / 3600; var ici = j.GlobalPosition;
                foreach (var s in v.Betes.Where(s => s.Vivante && !s.Marine && !s.Allie && s.Etat is Etat.Traque or Etat.Attaque && !s.Joueur && s.E.Chasse && (s.Bete is { Vivante: true } || s.Proie != null)))
                {
                    object cible = s.Bete != null ? s.Bete : s.Proie; if (cours.TryGetValue(s, out var c)) continue; if (Plat(s.Pos, ici) > 60f) continue;
                    var pc = s.Bete?.Pos ?? s.Proie.Pos; cours[s] = new Poursuite { Cle = (s.Nid, (object)s.Bete ?? s.Proie), Qui = s.E.Nom, Quoi = s.Bete?.E.Nom ?? "petite proie", Petite = s.Bete == null, Grand = s.E.Unique, De = Plat(s.Pos, pc), Loin = Plat(s.Pos, ici) }; c = cours[s]; cibles[s] = (s.Bete, s.Proie);
                }
                foreach (var (s, c) in cours.ToArray())
                {
                    var (b, a) = cibles[s]; c.Duree += 1 / 6f; bool morte = b != null ? !b.Vivante : a.Absent > 0 || a.Carcasse > 0; if (b != null || a != null) c.Pres = Mathf.Min(c.Pres, Plat(s.Pos, b?.Pos ?? a.Pos)); if (Plat(s.Pos, ici) < 45f) c.Vu++;
                    string fin = morte ? "tuée" : !v.Betes.Contains(s) || !s.Vivante ? "chasseur parti" : s.Etat is Etat.Traque or Etat.Attaque && (b != null ? s.Bete == b : s.Proie == a) ? null : s.Joueur ? "change pour le joueur" : s.Etat == Etat.Fuit ? "prend peur" : s.Etat is Etat.Traque or Etat.Attaque ? "change de proie" : s.Souffle < 0.32f ? "à bout de souffle" : "abandonne";
                    if (fin != null) { c.Fin = fin; faites.Add(c); cours.Remove(s); if (Dit("--trace")) GD.Print($"[essai]     {(m.Ambiance.Heures.Nuit > 0.5f ? "nuit" : "jour")}, {c.Qui} après {c.Quoi} : partie de {c.De:0} m, {c.Duree:0} s, au plus près {c.Pres:0.0} m, {fin}"); }
                }
                foreach (var nid in v.Nids) if (nid.Noeud != null && nid.E.Regime == Regime.Herbivore && nid.E.Pays != Zone.Mer) vus.Add(nid); if (t % 60 == 0) { mesures++; betes += v.Betes.Count(b => b.Vivante && !b.Marine); herb += v.Betes.Count(b => b.Vivante && !b.Marine && b.E.Regime == Regime.Herbivore); carn += v.Betes.Count(b => b.Vivante && !b.Marine && b.E.Chasse); }
                if (Dit("--trace") && t % 180 == 90) GD.Print($"[essai]     {t / 6} s : {string.Join(" | ", v.Betes.Where(b => b.Vivante && !b.Marine).Select(b => $"{b.E.Nom} {(b.E.Regime == Regime.Carnivore ? "C" : b.E.Regime == Regime.Herbivore ? "H" : "O")}{(b.E.Chasse ? "+" : "")} {b.Etat} à {Plat(b.Pos, ici):0} m{(b.E.Chasse ? $" faim {b.Faim:0.00} souffle {b.Souffle:0.0} répit {b.Nid.TChasse:0} piste {b.Piste?.E.Nom} proche {v.Betes.Where(h => h.E.Regime == Regime.Herbivore && h.Vivante && !h.Marine).Select(h => Plat(h.Pos, b.Pos)).DefaultIfEmpty(999).Min():0}" : "")} vie {b.E.Vie:0}"))}");
                if (Dit("--trace")) foreach (var s in v.Betes)
                {
                    if (s.Piste is { } o && !pistes.ContainsKey(s)) { pistes[s] = (o, t); GD.Print($"[essai]     {t / 6} s : {s.E.Nom} ({s.Nid.Membres.Count}) part vers {o.E.Nom}, à {Plat(s.Pos, o.Pos):0} m, joueur à {Plat(s.Pos, ici):0} m"); }
                    else if (s.Piste == null && pistes.Remove(s, out var w)) GD.Print($"[essai]     {t / 6} s : {s.E.Nom} n'est plus en marche après {(t - w.t) / 6} s, {s.Etat}{(s.Joueur ? " sur le joueur" : "")}, troupeau à {Plat(s.Pos, w.o.Pos):0} m ({w.o.Etat}{(v.Betes.Contains(w.o) ? "" : ", effacée")}), joueur à {Plat(s.Pos, ici):0} m, souffle {s.Souffle:0.0}");
                }
                pause -= 1 / 6f; var vers = g.VersScene(but * p.Rayon) - ici; vers.Y = 0; if (vers.Length() < 3f || t % 300 == 299) { var bx = Planete.Base(lieux[n]); float a = R(0, Mathf.Tau), l = R(15, 90) / p.Rayon; but = (lieux[n] + (bx.X * Mathf.Cos(a) + bx.Z * Mathf.Sin(a)) * l).Normalized(); if (p.Altitude(but) < 0.3f) but = lieux[n]; pause = R(2, 12); }
                j.Voulu = pause > 0 ? Vector3.Zero : vers.Normalized();
            }
            nids += vus.Count; nidsVides += vus.Count(x => x.Morts >= x.Effectif); GD.Print($"[essai]   lieu {n + 1}, {Biomes.Nom(p.ZoneAt(lieux[n]))} : {faites.Count - avant} chasses, dont {faites.Skip(avant).Count(f => f.Fin == "tuée")} réussies ({faites.Skip(avant).Count(f => !f.Petite)} après une bête, {faites.Skip(avant).Count(f => !f.Petite && f.Fin == "tuée")} réussies)");
        }
        j.Voulu = Vector3.Zero; v.Tuee -= Tombe; var poursuivants = faites.Count(f => !f.Petite); var gros = Chasses(faites.Where(f => !f.Petite)); var petites = Chasses(faites.Where(f => f.Petite)); float H = (float)heures;
        // Une meute sur une bête, c'est une chasse, non une par gueule ; réussie si l'une d'elles la tue.
        static List<Poursuite> Chasses(IEnumerable<Poursuite> l) => l.GroupBy(f => f.Cle).Select(q => q.FirstOrDefault(f => f.Fin == "tuée") ?? q.Last()).ToList();
        string Bilan(List<Poursuite> l) => $"{l.Count / H:0.0} chasses/h, {l.Count(f => f.Fin == "tuée") / H:0.0} réussies/h [{string.Join(", ", l.GroupBy(f => f.Fin).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}"))}]";
        GD.Print($"[essai]   alentour : {betes / (float)mesures:0.0} bêtes en moyenne, {herb / (float)mesures:0.0} herbivores, {carn / (float)mesures:0.0} chasseurs ; {v.Meutes / H:0.0} meutes parties/h ; {tuees.Count / H:0.0} bêtes mortes/h ; le grand prédateur : {gros.Count(f => f.Grand)} chasses");
        controle("on voit chasser entre bêtes", gros.Count / H is > 2f and < 40f && gros.Count(f => f.Fin == "tuée") is var ok && ok / H is > 0.9f and < 12f, $"en {H:0.0} h, après une bête : {Bilan(gros)}, {poursuivants / H:0.0} poursuivants/h ; après une petite proie : {Bilan(petites)}");
        controle("les troupeaux tiennent", nidsVides <= nids * 0.1f, $"{nidsVides} nids d'herbivores vidés sur {nids} approchés");
    }
    static readonly Dictionary<Sauvage, (Sauvage, Animal)> cibles = new();
}
