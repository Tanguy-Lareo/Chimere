using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// « --planete=7 --creature=loup --essai --volet=gibier [--essais=12] [--craintives] [--suivi] » : ce que coûte une chasse à une mâchoire du premier âge.
/// Le chasseur joue comme quelqu'un qui débute : il vise à peu près juste, corrige sa course quatre fois par seconde, frappe quand la proie
/// semble à portée. Trois façons d'attraper une petite proie (en courant, à pas de loup, en bondissant), deux de prendre une bête craintive.
/// </summary>
static class EssaisGibier
{
    enum Facon { Course, Loup, Bond }
    static float Plat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie; if (m.Faune == null || m.Sauvages == null) { controle("gibier", false, "il faut la faune"); return; }
        int essais = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--essais=")) is { } o ? int.Parse(o[9..]) : 12; if (m.Sauvages.Maitre is { } grand) grand.Ecarte = true; s.Insensible = false; m.Sauvages.Actives = true; int repas = 0; s.Mange += (_, _) => repas++; var r = new Random(3); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
        GD.Print($"[gibier] {p.Param.Nom} : course {j.Course:0.0} m/s, vie {s.VieMax:0}, dégâts {s.Degats:0}, endurance {s.EnduranceMax:0}, élan {s.Elan:0.0} m, mange {string.Join(", ", s.Mangeables)}");
        // Autour du berceau, sur un sol praticable : là où un débutant chasse.
        var lieux = new List<Vector3>(); var pl = new Plan(p.Depart, p.Rayon); for (int i = 0; i < 900 && lieux.Count < essais; i++) { var d = pl.De(new Vector2(R(30, 380), 0).Rotated(R(0, 6.28f))); if (p.Altitude(d) > 1f && p.Aplomb(d) > 0.9f && p.Danger(d) > 8f && !Biomes.Special(p.ZoneAt(d)) && !p.Lieux.Any(l => l.Dir.DistanceTo(d) * p.Rayon < l.Emprise + 10f)) lieux.Add(d); }

        async Task Arrive(Vector3 d) { g.Rejoint(d); j.Voulu = Vector3.Zero; j.Sprint = j.Pique = false; j.Place(Vector3.Zero, R(0, 6.28f)); await images(90); s.Endurance = s.EnduranceMax; s.Soif = s.SoifMax; s.Faim = s.FaimMax * 0.6f; }
        async Task Image() { s.Vie = s.VieMax; await images(1); }   // seule la chasse compte ici : ce qui mord le chasseur ne l'arrête pas
        // Un pas de jeu vers un point, avec l'imprécision d'une main : le cap ne se corrige que quatre fois par seconde.
        Vector3 cap = Vector3.Forward; void Dirige(Vector3 but, int i) { if (i % 15 != 0) return; var v = but - j.GlobalPosition; v.Y = 0; if (v.LengthSquared() > 0.01f) cap = v.Normalized().Rotated(Vector3.Up, R(-0.14f, 0.14f)); }
        // On court tant qu'on a du souffle ; à bout, on marche le temps d'en reprendre un tiers.
        bool las = false; bool Court() { if (s.Endurance < 4) las = true; if (s.Endurance > s.EnduranceMax * 0.35f) las = false; return !las; }
        void Repos() { j.Voulu = Vector3.Zero; j.Sprint = j.Pique = false; s.Agit = false; }

        if (!OS.GetCmdlineUserArgs().Contains("--craintives")) foreach (Facon f in Enum.GetValues<Facon>())
        {
            var t = new List<float>(); float cout = 0; int mange = 0, coups = 0, vides = 0; var rates = new List<string>();
            foreach (var d in lieux)
            {
                await Arrive(d); Animal a = null; int i = 0, dernier = -99, n0 = coups; bool pris = false; las = false;
                for (; i < 60 * 75; i++)
                {
                    if (i % 60 == 0 || a == null || a.Absent > 0) a = m.Faune.Betes.Where(b => b.Aliment == "proie" && b.Absent <= 0 && b.Carcasse <= 0 && !b.Dessous).OrderBy(b => Plat(b.Pos, j.GlobalPosition) - (b == a ? 6f : 0f)).FirstOrDefault();
                    if (a == null) { j.Voulu = cap; j.Sprint = false; await Image(); continue; }
                    float dist = Plat(a.Pos, j.GlobalPosition); Dirige(a.Pos, i); j.Voulu = cap;
                    bool rampe = f == Facon.Loup && a.Peur <= 0 && dist > 5.6f; j.Pique = rampe && dist < 22f; j.Sprint = !j.Pique && (f == Facon.Loup && dist > 22f ? dist > 30f && Court() : Court());
                    if (f == Facon.Bond && dist < 5f && dist > 2f && i % 40 == 0) j.SautDemande = true;
                    if (dist < s.Elan * 0.95f && i - dernier > 36) { dernier = i; coups++; s.Attaque(); }
                    await Image(); if (a.Carcasse > 0) { pris = true; break; }
                }
                Repos(); if (coups == n0) vides++; if (!pris) { rates.Add($"{(a == null ? "aucune proie" : $"{Plat(a.Pos, j.GlobalPosition):0} m")} en {p.ZoneAt(d)}"); continue; }
                t.Add(i / 60f); int f0 = repas; float avant = s.Faim; cout += s.FaimMax * 0.6f - avant; for (int k = 0; k < 60 * 8 && repas == f0; k++) { if (Plat(a.Pos, j.GlobalPosition) > 1.2f + j.Longueur * 0.5f) { Dirige(a.Pos, k); j.Voulu = cap; } else { j.Voulu = Vector3.Zero; s.Agit = true; } await Image(); } if (repas > f0) mange++; Repos();
            }
            t.Sort(); GD.Print($"[gibier] petite proie, {f} : {t.Count}/{lieux.Count} prises, {mange} mangées, {(t.Count > 0 ? $"{t[t.Count / 2]:0} s en médiane, {t[^1]:0} s au pire" : "-")}, {coups / (float)Mathf.Max(1, t.Count):0.0} coup(s) par prise, {cout / Mathf.Max(1, t.Count):0.0} point(s) de faim dépensés pour 45 rendus ; manquées : {string.Join(" ; ", rates)}");
        }

        foreach (Facon f in new[] { Facon.Course, Facon.Loup })
        {
            var t = new List<float>(); int touche = 0; var rates = new List<string>(); var nids = m.Sauvages.Nids.Where(n => n != m.Aventure?.Foyer && n.E.Humeur == Humeur.Craintive && n.E.Stats.Aisance < 1f && !n.E.Unique && n.Sol == null && p.Altitude(n.Dir) > 0.5f).OrderBy(n => n.Dir.DistanceTo(p.Depart)).Take(essais).ToList();
            foreach (var n in nids)
            {
                bool suivi = nids.IndexOf(n) < 2 && OS.GetCmdlineUserArgs().Contains("--suivi");
                var pn = new Plan(n.Dir, p.Rayon); float A(float a, float l) => p.Altitude(pn.De(new Vector2(l, 0).Rotated(a)));   // du côté d'où l'on vient à pied sec, sans marche
                float cote = Enumerable.Range(0, 16).Select(x => x * Mathf.Tau / 16).OrderBy(x => Enumerable.Range(0, 17).Sum(l => (A(x, l * 2f) < 0.3f ? 50f : 0f) + Mathf.Max(0, Mathf.Abs(A(x, l * 2f + 2f) - A(x, l * 2f)) - 1f) * 10f)).First(); await Arrive(pn.De(new Vector2(34, 0).Rotated(cote))); for (int k = 0; k < 300 && !m.Sauvages.Betes.Any(x => x.Nid == n && x.Vivante); k++) await Image();
                Sauvage a = null; int i = 0, dernier = -99; bool pris = false, mord = false, lance = false; las = false; float vie0 = 0;
                for (; i < 60 * 90; i++)
                {
                    if (a == null || !m.Sauvages.Betes.Contains(a)) { a = m.Sauvages.Betes.Where(x => x.Nid == n && x.Vivante).OrderBy(x => Plat(x.Pos, j.GlobalPosition)).FirstOrDefault(); if (a == null) break; vie0 = a.Vie; }
                    float dist = Plat(a.Pos, j.GlobalPosition) - a.Rayon; Dirige(a.Pos, i); j.Voulu = cap; bool rampe = f == Facon.Loup && a.Etat != Etat.Fuit && !lance && dist > 9f; lance |= dist <= 9f || a.Etat == Etat.Fuit; j.Pique = rampe && dist < 26f;   // vue ou assez près : elle s'élance et ne lâche plus
                    j.Sprint = !rampe && Court();
                    if (dist < s.Elan * 0.9f && i - dernier > 36) { dernier = i; s.Attaque(); }
                    if (suivi && i % 60 == 0) GD.Print($"[gibier]   {i / 60} s : {a.Etat} à {dist:0.0} m, elle {a.Vitesse:0.0} m/s souffle {a.Souffle:0.0}, moi {j.VitesseSol:0.0} m/s endurance {s.Endurance:0}{(j.IsOnWall() ? " contre un mur" : "")}, {p.ZoneAt(g.Ici(j.GlobalPosition))}");
                    await Image(); if (a.Vie < vie0) mord = true; if (!a.Vivante) { pris = true; break; }
                }
                Repos(); if (mord) touche++; if (pris) t.Add(i / 60f); else rates.Add(a == null ? $"{n.E.Nom} : personne" : $"{n.E.Nom} (course {a.Course:0.0}, vie {a.Vie:0}/{a.E.Vie:0}) à {Plat(a.Pos, j.GlobalPosition):0} m");
            }
            t.Sort(); GD.Print($"[gibier] bête craintive, {f} : {t.Count}/{nids.Count} abattues, {touche} touchées, {(t.Count > 0 ? $"{t[t.Count / 2]:0} s en médiane, {t[^1]:0} s au pire" : "-")} ; manquées : {string.Join(" ; ", rates)}");
        }
    }
}
