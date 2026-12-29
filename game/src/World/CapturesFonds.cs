using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Prises de vue sous la mer (« --seul=mer-varech,mer-recif… »).</summary>
public static class CapturesFonds
{
    /// <summary>Un endroit de ce milieu, au plus près d'un point, assez entouré du même milieu.</summary>
    public static Vector3? Endroit(Planete p, Vector3 pres, Func<PartsMarines, float, float, bool> f, float loin = 0f)
    {
        const int n = 60000; Vector3? mieux = null; float note = 9f; Span<float> w = stackalloc float[Biomes.Nb];
        bool Va(Vector3 d, Span<float> w) { float mer = p.Mer(d); p.Poids(d, w, out _); float lagon = w[(int)Zone.Lagon]; if (mer < 0.3f && lagon < 0.6f) return false; float h = p.Hauteur(d); return h < -2f && f(p.Parts(d, h, mer, lagon), h, lagon); }
        for (int i = 0; i < n; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / n, a = i * 2.39996f, r = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); float e = d.DistanceTo(pres); if (e >= note || !Va(d, w)) continue;
            var pl = new Plan(d, p.Rayon); int k = 0; for (int j = 0; j < 6; j++) if (Va(pl.De(new Vector2(Mathf.Cos(j * 1.047f), Mathf.Sin(j * 1.047f)) * 13f), w)) k++; if (k < 5) continue;
            note = e; mieux = d;
        }
        return mieux;
    }

    public static async Task Lance(Monde m, Func<string, bool> voulue, Func<int, Task> images, Action<string> enregistre)
    {
        var g = m.Globe; var p = g.P; var dep = p.Depart;
        // Haut : distance au fond (m) ; cam : lacet de la caméra autour de la bête (0 = de dos).
        async Task Vue(string nom, Vector3? ou, Vector3? vers, float haut, float cam, float tangage, float dist = 0, int attente = 6, Action avant = null)
        {
            if (!voulue(nom)) return; if (ou is not { } d) { GD.Print($"[capture] {nom} : aucun endroit"); return; }
            var j = m.Joueur; m.Hud.EffaceDecouverte(); g.Rejoint(d, vers); j.Place(Vector3.Zero, Mathf.Pi); RenderingServer.RenderLoopEnabled = false; m.Survie.Insensible = true; m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = cam; m.Cam.Tangage = tangage; if (dist > 0) m.Cam.Distance = dist;
            m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(8); j.Pique = true; for (int i = 0; i < 300 && !j.Plonge; i++) await images(1); await images(12); j.Pique = false;
            float but = Mathf.Min(-0.8f - j.HauteurCorps, g.HeightAt(0, 0) + (j.Bete?.Stats.Has("fond") == true ? 0.05f : haut)); j.GlobalPosition = j.GlobalPosition with { Y = but }; j.Voulu = Vector3.Forward * 0.4f; avant?.Invoke(); await images(50);
            RenderingServer.RenderLoopEnabled = true; await images(attente); enregistre(nom); j.Voulu = Vector3.Zero;
            GD.Print($"[capture] {nom} : {-p.Altitude(d):0} m de fond, caméra à {-m.Cam.GlobalPosition.Y:0} m, {Planete.NomMilieu(p.MilieuAt(d, out var q))} {q}");
        }
        await Vue("mer-varech", Endroit(p, dep, (q, h, _) => q.Varech > 0.8f && h < -13f && h > -21f), null, 5f, 0.35f, -0.12f, 6f);
        await Vue("mer-varech-bas", Endroit(p, dep, (q, h, _) => q.Varech > 0.8f && h < -15f), null, 1.2f, 2.4f, 0.02f);
        await Vue("mer-recif", Endroit(p, dep, (q, h, l) => q.Recif > 0.8f && l < 0.1f && h < -7f && h > -13f), null, 2.6f, 0.4f, 0.22f, 7f);
        await Vue("mer-sauvage", Endroit(p, dep, (q, h, l) => q.Recif > 0.8f && l < 0.1f && h < -7f && h > -13f), null, 1.2f, 0.4f, 0.12f, 5f, 40, () =>
        {
            // Deux homards sauvages sur le fond, devant la bête.
            var v = m.Sauvages; var ici = g.Ici(m.Joueur.GlobalPosition); var e = v.FondeFoyer(ici, Core.CreatureBlueprint.Pure("homard"), 0).E; v.Liens.Remove(e.Id);
            for (int i = 0; i < 2; i++) v.Nait(new Nid { Id = 99990 + i, Dir = ici, E = e, Effectif = 0 }, m.Joueur.GlobalPosition + new Vector3(-1.2f + 1.6f * i, 0, -2.2f - 1.2f * i));
        });
        // La bête du joueur sortie de l'eau, en plein effort sur la grève.
        if (voulue("mer-rive"))
        {
            var j = m.Joueur; Vector3 d = dep, eau = p.EauLibre(dep, 3f); for (int i = 0; i < 4000; i++) { var q = dep.Slerp(eau, i / 4000f).Normalized(); if (p.Altitude(q) < 0.9f) { d = q; break; } }
            m.Hud.EffaceDecouverte(); g.Rejoint(d, eau); j.Place(Vector3.Zero, 0.6f); m.Survie.Insensible = true; m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = 1.5f; m.Cam.Tangage = 0.10f; m.Cam.Distance = 4.5f; m.Ambiance.Suit(g, Vector3.Zero, 0, true);
            j.Voulu = Vector3.Back.Rotated(Vector3.Up, 0.6f); await images(45); enregistre("mer-rive"); GD.Print($"[capture] mer-rive : échouée {j.Echouee}, {j.VitesseSol:0.0} m/s"); j.Voulu = Vector3.Zero;
        }
        await Vue("mer-lagon", Endroit(p, dep, (q, h, l) => q.Recif > 0.8f && l > 0.9f && h < -4f), null, 2f, 0.4f, 0.10f, 7f);
        await Vue("mer-herbier", Endroit(p, dep, (q, h, _) => q.Herbier > 0.85f && h < -4.5f && h > -11f), null, 1.6f, 0.5f, 0.12f, 7f);
        await Vue("mer-talus", Endroit(p, dep, (q, h, _) => q.Roche > 0.6f && h < -14f && h > -32f), null, 8f, 0.6f, 0.05f, 8f);
        await Vue("mer-plaine", Endroit(p, dep, (q, h, _) => h < -34f && h > -42f && q.Ossuaire < 0.05f), null, 4f, 0.5f, 0.05f, 8f);
        if (p.Ossuaires.OrderBy(o => o.Plan.Dir.DistanceTo(dep)).FirstOrDefault() is { } os) { await Vue("mer-ossuaire", os.Plan.De(new Vector2(15, 21)), os.Plan.Dir, 5f, 0.25f, 0.08f, 9f); await Vue("mer-nef", os.Plan.De(new Vector2(1, 9)), os.Plan.De(new Vector2(0, -20)), 2f, 0.1f, 0.0f, 6f); }
        if (p.Fosses.OrderBy(o => o.Plan.Dir.DistanceTo(dep)).FirstOrDefault() is { } fo) { var s = fo.Sources[1].dir; var ps = new Plan(s, p.Rayon); await Vue("mer-sources", ps.De(fo.Axe * 13f), s, 4f, 0.3f, 0.10f, 8f); await Vue("mer-fosse", fo.Plan.De(new Vector2(-fo.Axe.Y, fo.Axe.X) * fo.Largeur * 1.3f), fo.Plan.Dir, 5f, 0.3f, 0.22f, 8f); }
        await Vue("mer-abysse", Endroit(p, dep, (q, h, _) => q.Abysse > 0.85f && h < -46f && q.Sources < 0.05f), null, 2f, 0.4f, 0.08f, 7f);
        var bancs = Endroit(p, dep, (q, h, _) => h < -14f && h > -22f && q.Varech < 0.2f && q.Recif < 0.3f);
        await Vue("mer-banc", bancs, null, 8f, 0.2f, -0.05f, 8f, 6, () => m.Bancs.Montre(m.Joueur.GlobalPosition + new Vector3(-1f, 2f, -10f), 0));
        await Vue("mer-ombres", Endroit(p, dep, (q, h, _) => h < -30f && h > -36f && q.Ossuaire < 0.05f), null, 9f, 0.2f, -0.12f, 8f, 6, () => m.Bancs.Montre(m.Joueur.GlobalPosition + new Vector3(2f, 5f, -14f), 4));
        foreach (var l in p.Lieux.Where(l => l.Marin).GroupBy(l => l.Genre).Select(q => q.First()))
        {
            var pl = new Plan(l.Dir, p.Rayon); bool oeil = l.Genre == GenreMystere.OeilDeLAbime;
            if (l.Genre <= GenreMystere.OeilDeLAbime) await Vue(oeil ? "mer-oeil" : "mer-couvee", pl.De(oeil ? new Vector2(3, 9) : new Vector2(6, 21)), l.Dir, oeil ? 9f : 5f, 0.2f, oeil ? 0.62f : -0.08f, oeil ? 7f : 8f);
            // Les autres, de loin puis de près.
            if (l.Genre > GenreMystere.OeilDeLAbime)
            {
                string nom = l.Genre switch { GenreMystere.CarcasseHabitee => "carcasse", GenreMystere.GouffreQuiRespire => "gouffre", GenreMystere.Enlises => "enlises", _ => "oeufs" }; var b = Planete.Base(l.Dir) * new Basis(Vector3.Up, l.Graine % 628 * 0.01f); var ce = l.Dir * p.Rayon;
                Vector3 A(float x, float z) => (ce + b * new Vector3(x, 0, z)).Normalized(); float s0 = l.Genre == GenreMystere.CarcasseHabitee ? Mathf.Sign(g.CoeurLocal(l).X) : 1;
                await Vue($"mer-{nom}-loin", A(19 * s0, 15), l.Dir, l.Genre == GenreMystere.GouffreQuiRespire ? 11f : 6.5f, 0.12f, l.Genre == GenreMystere.GouffreQuiRespire ? 0.22f : 0.05f, 7f, 60);
                await Vue($"mer-{nom}", l.Genre == GenreMystere.CarcasseHabitee ? A(8.5f * s0, 2.5f) : l.Genre == GenreMystere.GouffreQuiRespire ? A(7.5f, 1.5f) : A(9.5f, 1f), l.Dir, l.Genre == GenreMystere.GouffreQuiRespire ? 9.5f : 1.6f, 0.55f, l.Genre == GenreMystere.GouffreQuiRespire ? 0.62f : 0.08f, 4.2f, 60);
            }
        }
        await Vue("mer-surface", Endroit(p, dep, (q, h, _) => q.Recif > 0.5f && h < -9f), null, 30f, 0.5f, -0.75f, 7f);
    }
}
