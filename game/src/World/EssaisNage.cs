using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// « --volet=noyade » : jetée à l'eau à bout de souffle, dans le bassin de chaque merveille, dans les lacs et près des côtes, la bête va droit à la rive la plus proche. Elle doit en sortir.
/// Au large, ou une seconde fois dans la minute, elle doit se noyer.
/// </summary>
public static class EssaisNage
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie; var sol = m.Sol; if (s == null) return; s.Insensible = false; var rates = new List<string>(); var genes = new List<string>(); int n = 0, sauves = 0, dits = 0; var parLieu = new Dictionary<string, (int n, int ok)>(); float loin = 0;
        // Rend faux si elle se noie, ou si elle n'est pas sortie en quarante secondes.
        async Task<(bool ok, string quoi)> Tombe(Vector3 x, float endurance, bool vite)
        {
            s.NeufRepit(); s.Faim = s.FaimMax; s.Soif = s.SoifMax; s.Vie = s.VieMax; j.Voulu = Vector3.Zero; s.Endurance = endurance; j.Place(new Vector3(x.X, 0, x.Z), 1.3f); await images(1); s.Endurance = endurance; s.NeufRepit(); bool nage = false, dit = false; Vector3? vers = null; float d0 = 0, repit = 0;
            for (int i = 0; i < 40 * 60; i++)
            {
                await images(1); if (s.Mort) { string mort = $"{(s.CauseMort.Contains("Noyée") || s.CauseMort.Contains("Engloutie") ? "noyée" : s.CauseMort)} après {i / 60f:0.0} s, rive à {d0:0} m puis {(s.Rive?.d ?? 99):0} m, répit {repit:0.0} s"; s.Ranime(); return (false, mort); }
                if (j.Nage && !nage) { nage = true; d0 = s.Rive?.d ?? 99; } repit = Mathf.Max(repit, s.Repit); dit |= m.Aventure?.Guide?.Conseil.Contains("regagne la rive") == true; if (!j.Nage && i > 20 && j.IsOnFloor()) { if (dit) dits++; loin = Mathf.Max(loin, d0); return (true, $"{i / 60f:0.0} s pour {d0:0} m"); }
                // Droit à la rive, et deux mètres plus loin : à un mètre d'elle, viser son bord la ferait tourner en rond.
                if (i % 60 == 0 && s.Rive is { } r) { var v = r.p - j.GlobalPosition; v.Y = 0; vers = g.VersPlanete(r.p + v.Normalized() * 2f); } if (vers is { } w) { var v = g.VersScene(w) - j.GlobalPosition; v.Y = 0; if (v.Length() > 0.6f) j.Voulu = v.Normalized(); j.Sprint = vite && s.Endurance > 1; }
            }
            if (j.IsOnFloor() || j.ProfondeurEau < 0.3f) { genes.Add(EssaisPistes.Contre(m)); return (true, "a pied"); }
            return (false, $"pas sortie en 40 s, contre {EssaisPistes.Contre(m)}, rive à {d0:0} m puis {(s.Rive?.d ?? 99):0} m, {j.ProfondeurEau:0.0} m d'eau");
        }
        async Task Autour(string nom, Vector3 dir, float rayon, float pas, int max, Random r)
        {
            if (s.Mort) s.Ranime(); s.Insensible = true; g.Rejoint(dir); j.Place(Vector3.Zero, 0); await images(30); s.Insensible = false; var l = new List<Vector3>(); for (float x = -rayon; x <= rayon; x += pas) for (float z = -rayon; z <= rayon; z += pas) { if (sol.Eau(x, z) - sol.HeightAt(x, z) > j.HauteurCorps * 0.8f && s.RiveProche(new Vector3(x, 0, z)) is { d: < 26f }) l.Add(g.VersPlanete(new Vector3(x, sol.Eau(x, z), z))); }
            foreach (var q in l.OrderBy(_ => r.Next()).Take(max).ToList())
            {
                s.Endurance = s.EnduranceMax; g.Rejoint(q.Normalized()); j.Place(Vector3.Zero, 0); await images(2); n++; var (ok, quoi) = await Tombe(Vector3.Zero, r.Next(1, 14), n % 2 == 0); j.Sprint = false; if (ok) sauves++; else rates.Add($"{nom} ({q.Normalized().X:0.0000},{q.Normalized().Y:0.0000},{q.Normalized().Z:0.0000}) : {quoi}"); var c = parLieu.GetValueOrDefault(nom); parLieu[nom] = (c.n + 1, c.ok + (ok ? 1 : 0));
            }
        }
        var hasard = new Random(5); foreach (var l in p.Lieux.Where(l => l.Merveille?.Genre is GenreMerveille.Cascade or GenreMerveille.Gouffre)) await Autour($"{l.Merveille.Genre} « {l.Nom} »", l.Dir, 34f, 4f, 14, hasard);
        int bords = 0; for (int i = 0; i < 4000 && bords < 14; i++)
        {
            float y = 2f * (float)hasard.NextDouble() - 1f, a = (float)hasard.NextDouble() * Mathf.Tau, c = Mathf.Sqrt(1 - y * y); var d = new Vector3(c * Mathf.Cos(a), y, c * Mathf.Sin(a)); if (p.Altitude(d) is > 1.5f or < -4f) continue; bords++; await Autour(p.EauDouce(d) ? "lacs et rivières" : "côtes", d, 30f, 5f, 3, hasard);
        }
        controle("tombée à l'eau à bout de souffle, elle gagne la rive", n > 20 && sauves == n, $"{sauves} sur {n}, jusqu'à {loin:0} m ; {string.Join(", ", parLieu.Select(k => $"{k.Key} {k.Value.ok}/{k.Value.n}"))} {(genes.Count > 0 ? $" ; {genes.Count} ont pied mais butent : {string.Join(", ", genes)}" : "")} ; {string.Join(" | ", rates.Take(8))}");
        if (m.Aventure != null) controle("le conseil lui dit de quel côté est la rive", dits >= sauves * 0.9f, $"{dits} fois sur {sauves}");
        // Au large, rien ne la sauve ; ni deux chutes de suite.
        Vector3? large = null; for (int i = 0; i < 20000 && large == null; i++) { float y = 2f * (float)hasard.NextDouble() - 1f, a = (float)hasard.NextDouble() * Mathf.Tau, c = Mathf.Sqrt(1 - y * y); var d = new Vector3(c * Mathf.Cos(a), y, c * Mathf.Sin(a)); if (p.Altitude(d) > -6f) continue; var pl = new Plan(d, p.Rayon); bool libre = true; for (int k = 0; k < 16 && libre; k++) for (float r = 10; r < 90 && libre; r += 10) { float t = Mathf.Tau * k / 16; libre = p.Altitude(pl.De(new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r)) < -3f; } if (libre) large = d; }
        if (large is { } au) { g.Rejoint(au); j.Place(Vector3.Zero, 0); await images(5); var (ok, quoi) = await Tombe(Vector3.Zero, 10, false); controle("au large, à bout de souffle, elle coule", !ok && quoi.StartsWith("noyée"), quoi); }
        var pres = p.Lieux.FirstOrDefault(l => l.Merveille?.Genre is GenreMerveille.Cascade or GenreMerveille.Gouffre); if (pres != null)
        {
            // Même bassin, deux chutes en moins d'une minute : le premier répit seul.
            g.Rejoint(pres.Dir); j.Place(Vector3.Zero, 0); await images(30); Vector3? bon = null; for (float x = -30; x <= 30 && bon == null; x += 2) for (float z = -30; z <= 30 && bon == null; z += 2) if (sol.Eau(x, z) - sol.HeightAt(x, z) > j.HauteurCorps && s.RiveProche(new Vector3(x, 0, z)) is { d: > 8f and < 14f }) bon = new Vector3(x, 0, z);
            if (bon is { } b) { var dir = g.VersPlanete(b).Normalized(); g.Rejoint(dir); j.Place(Vector3.Zero, 0); await images(2); var un = await Tombe(Vector3.Zero, 4, false); float reste = s.Repit; g.Rejoint(dir); j.Voulu = Vector3.Zero; s.Endurance = 4; j.Place(Vector3.Zero, 0); bool noye = false; float deux = 0; for (int i = 0; i < 1200 && !noye; i++) { await images(1); noye = s.Mort; if (i > 2) deux = Mathf.Max(deux, s.Repit); if (s.Rive is { } r) { var v = r.p - j.GlobalPosition; v.Y = 0; j.Voulu = v.Normalized(); } if (!j.Nage && i > 60) break; } controle("pas deux répits de suite", un.ok && deux <= reste, $"première chute : {un.quoi} ; il en restait {reste:0.0} s ; seconde, sans nouveau répit : {(noye ? "noyée" : "sortie par ses propres forces")}"); if (s.Mort) s.Ranime(); }
        }
        j.Voulu = Vector3.Zero; s.Insensible = true;
    }
}
