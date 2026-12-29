using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// « --planete=7 --cycle --essai --volet=predation --creature=poney [--blocs=24] » : ce que risque une bête du premier âge, de jour et de nuit, aux mêmes endroits.
/// Elle va et vient, broute, et détale quand elle voit venir une gueule ; la nuit, elle la voit venir de moins loin.
/// </summary>
static class EssaisPredation
{
    class Compte { public float Heures; public int Approches, Morsures, Morts, Proies; public readonly List<int> ParBloc = new(); }

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var v = m.Sauvages; var s = m.Survie; if (v == null || s == null || !m.Ambiance.Heures.Active) { controle("prédation", false, "il faut « --cycle », la faune et la survie"); return; }
        int blocs = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--blocs=")) is { } o ? int.Parse(o[8..]) : 24; const int Duree = 3 * 60; var hasard = new Random(11); float R(float a, float b) => a + (b - a) * (float)hasard.NextDouble();
        s.Insensible = false; v.Actives = true; v.Repit = 0; if (v.Maitre is { } grand) grand.Ecarte = true; Meteo.Impose = (Temps.Clair, 0);
        // Des lieux de terre ferme à une quarantaine de mètres d'un nid de chasseurs, les plus proches du berceau d'abord : ailleurs, personne ne vient.
        var lieux = new List<Vector3>(); var meutes = v.Nids.Where(n => n.E.Chasse && n.E.Regime == Regime.Carnivore && n.E.Pays != Zone.Mer && n.Sol == null && !n.E.Unique).OrderBy(n => n.Dir.DistanceTo(p.Depart)).ToList();
        foreach (var n in meutes) for (int i = 0; i < 40 && lieux.Count < blocs; i++) { var b = Planete.Base(n.Dir); float a = R(0, Mathf.Tau), l = R(35, 45) / p.Rayon; var d = (n.Dir + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized(); if (p.Altitude(d) > 0.8f && !Biomes.Special(p.ZoneAt(d)) && lieux.All(q => q.AngleTo(d) * p.Rayon > 60f)) { lieux.Add(d); GD.Print($"[essai]   {lieux.Count} : {n.E.Nom} ({n.Effectif}), {Biomes.Nom(p.ZoneAt(d))}, à {d.AngleTo(p.Depart) * p.Rayon:0} m du berceau"); break; } }
        var comptes = new[] { new Compte(), new Compte() }; Compte c = null; void Tombe(Sauvage b, bool moi) { if (!moi && c != null && b.E.Regime == Regime.Herbivore) c.Proies++; } v.Tuee += Tombe;
        for (int n = 0; n < lieux.Count; n++) for (int k = 0; k < 2; k++)
        {
            // Une fois sur deux la nuit passe d'abord.
            int nuit = (n + k) % 2; Heures.Imposee = nuit == 1 ? 0f : 12f; c = comptes[nuit]; int avant = c.Approches, coups0 = c.Morsures, chasseurs = 0; float chemin = 0; hasard = new Random(100 + n);
            void Arrive() { g.Rejoint(lieux[n]); j.Place(Vector3.Zero, 0); m.Cam.Cadre(j, g); } Arrive(); await images(5);
            var but = lieux[n]; float pause = 0, vie = s.Vie, voit = nuit == 1 ? 14f : 22f; var suivent = new Dictionary<Sauvage, int>();
            for (int t = 0; t < Duree * 6; t++)
            {
                await images(10); if (s.Mort) { c.Morts += s.CauseMort.StartsWith("Abattue") ? 1 : 0; await images(60); m.Hud.Emet(); Arrive(); await images(5); vie = s.Vie; suivent.Clear(); continue; }
                c.Heures += 10 / 60f / 3600f; if (s.Vie < vie - 0.5f) c.Morsures++; vie = s.Vie; s.Faim = s.FaimMax * 0.8f; s.Soif = s.SoifMax * 0.8f;
                chasseurs = Math.Max(chasseurs, v.Betes.Count(b => b.Vivante && b.E.Chasse && b.E.Regime == Regime.Carnivore)); chemin += j.VitesseSol / 6f; var pres = v.Betes.Where(b => b.Vivante && !b.Allie && b.Joueur && b.Etat is Etat.Traque or Etat.Attaque && b.E.Chasse).ToList(); foreach (var b in pres) { if (!suivent.TryGetValue(b, out int der) || t - der > 6 * 20) c.Approches++; suivent[b] = t; }   // une approche : la même gueule n'en compte une autre qu'après vingt secondes de répit
                var ici = j.GlobalPosition; var fuit = Vector3.Zero; foreach (var b in pres) { var d = ici - b.Pos; d.Y = 0; if (d.Length() < voit) fuit += d.Normalized() / Mathf.Max(1f, d.Length()); }
                if (fuit != Vector3.Zero) { j.Sprint = true; j.Voulu = fuit.Normalized(); pause = 0; continue; }
                j.Sprint = false; pause -= 1 / 6f; var vers = g.VersScene(but * p.Rayon) - ici; vers.Y = 0;
                if (vers.Length() < 3f || t % 240 == 0) { float a = R(0, Mathf.Tau), l = R(10, 50) / p.Rayon; var b = Planete.Base(lieux[n]); but = (lieux[n] + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized(); if (p.Altitude(but) < 0.3f) but = lieux[n]; pause = R(4, 14); }
                j.Voulu = pause > 0 ? Vector3.Zero : vers.Normalized();
            }
            j.Voulu = Vector3.Zero; j.Sprint = false; c.ParBloc.Add(c.Approches - avant); GD.Print($"[essai]   lieu {n + 1}, {(nuit == 1 ? "nuit" : "jour")} : {c.Approches - avant} approches, {c.Morsures - coups0} coups, {chasseurs} chasseurs vus au plus, {chemin:0} m parcourus, {s.CauseMort}"); if (n % 3 == 2 && k == 1) GD.Print($"[essai]   {n + 1} lieux : jour {Dit(comptes[0])} ; nuit {Dit(comptes[1])}");
        }
        v.Tuee -= Tombe; v.Actives = false; s.Insensible = true; Heures.Imposee = null; Meteo.Impose = null; var (x, y) = (comptes[0], comptes[1]);
        int pire = x.ParBloc.Zip(y.ParBloc).Count(q => q.Second > q.First), mieux = x.ParBloc.Zip(y.ParBloc).Count(q => q.Second < q.First);
        controle("la nuit est plus dangereuse", y.Approches > 1.25f * x.Approches && pire > mieux && y.Morsures >= x.Morsures, $"jour {Dit(x)} ; nuit {Dit(y)} ; pire la nuit en {pire} lieux, le jour en {mieux} ; approches par lieu, jour {string.Join(" ", x.ParBloc)}, nuit {string.Join(" ", y.ParBloc)}");
        controle("la nuit reste jouable", y.Morts / y.Heures * Nuitee < 1.5f, $"{y.Morts / y.Heures * Nuitee:0.0} mort par nuit dehors, {x.Morts / x.Heures * Journee:0.0} par jour");
    }

    /// <summary>Durées (h) d'une nuit et d'un jour pour qui ne bouge pas.</summary>
    const float Nuitee = 13.2f / 60, Journee = 20.9f / 60;
    static string Dit(Compte c) => $"{c.Heures:0.00} h : {T(c.Approches, c)} approches/h, {T(c.Morsures, c)} coups/h, {T(c.Morts, c)} morts/h, {T(c.Proies, c)} proies tuées/h";
    static string T(int n, Compte c) => $"{n / c.Heures:0.0} ±{Mathf.Sqrt(Mathf.Max(1, n)) / c.Heures:0.0}";
}
