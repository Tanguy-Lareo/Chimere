using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Essais du monde sous-marin : « --volet=fonds ». Coût des parcelles, bandeau, herbe marine, proie, lieux, bancs.</summary>
public static class EssaisFonds
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie;
        try { Cout(g, controle); } catch (Exception e) { controle("coût des fonds", false, e.ToString()); }
        async Task Plonge(Vector3 d, float haut) { g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, Mathf.Pi); await images(20); j.Pique = true; for (int i = 0; i < 200 && !j.Plonge; i++) await images(1); await images(6); j.Pique = false; j.GlobalPosition = j.GlobalPosition with { Y = Mathf.Min(-0.9f - j.HauteurCorps, g.HeightAt(0, 0) + haut) }; await images(100); }

        // Le bandeau connaît le milieu, sous l'eau seulement.
        var pre = CapturesFonds.Endroit(p, p.Depart, (q, h, _) => q.Herbier > 0.85f && h < -5f && h > -11f);
        if (pre is { } d)
        {
            await Plonge(d, 0.7f); controle("milieu nommé", m.Exploration.SousLaMer && m.Exploration.MilieuSous == Milieu.Herbier, $"{Planete.NomMilieu(m.Exploration.MilieuSous)}, fond à {j.ProfondeurEau:0.0} m");
            if (s != null && j.Bete?.Stats.Diet.Contains("herbe") == true) { s.Insensible = false; s.Souffle = s.SouffleMax; s.Faim = 30; await images(10); string invite = s.Invite; s.Agit = true; await images(150); s.Agit = false; controle("herbe marine", s.Faim > 34f, $"« {invite} », faim 30 -> {s.Faim:0}"); s.Insensible = true; s.Vie = s.VieMax; }
        }
        // Une proie de pleine eau, prise à la gueule.
        if (s != null && m.Faune != null && j.Bete?.Stats.Diet.Contains("poisson") == true)
        {
            await Plonge(CapturesFonds.Endroit(p, p.Depart, (q, h, _) => h < -13f && h > -20f && q.Varech < 0.3f) ?? p.Depart, 6f); await images(60);
            var x = m.Faune.Betes.Where(b => b.Aliment == "poisson" && b.Absent <= 0 && b.Carcasse <= 0).OrderBy(b => b.Pos.DistanceTo(j.GlobalPosition)).FirstOrDefault();
            if (x == null) controle("proie sous l'eau", false, "aucun poisson"); else
            {
                float prof = x.Prof; int coups = 0; s.Faim = 30;
                for (; coups < 25 && x.Carcasse <= 0; coups++) { x.Pos = j.GlobalPosition + j.Avant * (j.Longueur * 0.5f + 0.4f) + Vector3.Up * j.HauteurCorps * 0.5f; x.Prof = -x.Pos.Y; await images(4); s.Attaque(); await images(40); }
                bool pris = x.Carcasse > 0; float y = x.Pos.Y; s.Insensible = false; s.Souffle = s.SouffleMax; s.Agit = true; for (int i = 0; i < 260 && s.Faim < 36f; i++) await images(1); s.Agit = false;
                controle("proie sous l'eau", pris && s.Faim > 34f && y < -2f, $"nageait à {prof:0.0} m, prise en {coups} coup(s) à {-y:0.0} m, faim {s.Faim:0}, « {s.Invite} »"); s.Insensible = true; s.Vie = s.VieMax;
            }
        }
        foreach (var l in p.Lieux.Where(l => l.Marin).GroupBy(l => l.Genre).Select(q => q.First()))
        {
            float faim = 0; if (s != null) { s.Insensible = false; s.Faim = s.FaimMax * 0.3f; s.Souffle = s.SouffleMax * 0.7f; faim = s.Faim; }
            await Plonge(l.Dir, 9f); for (int i = 0; i < 300 && !m.Exploration.Carnet.Lieux.Contains(l.Id); i++) await images(1);
            controle("lieu noyé", m.Exploration.Carnet.Lieux.Contains(l.Id), $"« {l.Nom} », {-l.Altitude:0} m de fond, à {l.Dir.DistanceTo(p.Depart) * p.Rayon:0} m du départ{(s != null && l.Genre == GenreMystere.CarcasseHabitee ? $", faim {faim:0} puis {s.Faim:0}" : "")}, « {m.Hud.DerniereNote} »");
            if (s != null) { s.Insensible = true; s.Vie = s.VieMax; s.Souffle = s.SouffleMax; }
            // Les enlisés se tournent, mais jamais sous les yeux ; le gouffre tire, puis repousse.
            if (l.Genre == GenreMystere.Enlises)
            {
                var t = m.Globe.FindChildren("*", "", true, false).OfType<Guetteur>().ToList(); j.GlobalPosition += new Vector3(9, 0, 5); await images(30); var a = t.Select(x => x.Rotation.Y).ToArray(); await images(240); int vus = 0, bouge = 0; var cam = m.GetViewport().GetCamera3D();
                for (int i = 0; i < t.Count; i++) { bool vu = cam.IsPositionInFrustum(t[i].GlobalPosition + Vector3.Up * 3); if (vu) vus++; if (Mathf.Abs(Mathf.AngleDifference(a[i], t[i].Rotation.Y)) > 0.02f) { bouge++; if (vu) bouge += 100; } }
                m.Cam.Lacet += Mathf.Pi; await images(240); int apres = t.Where((x, i) => Mathf.Abs(Mathf.AngleDifference(a[i], x.Rotation.Y)) > 0.05f).Count();
                controle("les enlisés se tournent hors de vue", t.Count >= 4 && bouge < 100 && apres > 0, $"{t.Count} statues, {vus} en vue et immobiles, {apres} ont tourné une fois dans le dos");
            }
            if (l.Genre == GenreMystere.GouffreQuiRespire && m.Globe.FindChildren("*", "", true, false).OfType<Respiration>().FirstOrDefault() is { } gorge)
            {
                float mn = 0, mx = 0, tire = 0, pousse = 0, bas = 99; j.Voulu = Vector3.Zero;
                for (int i = 0; i < 1200; i++)
                {
                    if (!j.Plonge) { j.Pique = true; await images(10); j.Pique = false; }
                    Vector3 Gueule() => gorge.GlobalTransform * new Vector3(0, Mysteres.BoucheGouffre, 0); float d0 = Gueule().DistanceTo(j.GlobalPosition), f = gorge.Force; await images(1); float pas = Gueule().DistanceTo(j.GlobalPosition) - d0;
                    bas = Mathf.Min(bas, j.GlobalPosition.Y - Gueule().Y); mn = Mathf.Min(mn, f); mx = Mathf.Max(mx, f); if (f > 0.1f) tire -= pas; else if (f < -0.1f) pousse += pas;
                }
                controle("le gouffre respire", mx > 0.15f && mn < -0.5f && pousse > 0.5f, $"il aspire à {mx:0.0} m/s et souffle à {-mn:0.0} m/s ; la bête s'approche de {tire:0.0} m, puis s'éloigne de {pousse:0.0} m ; au plus bas {bas:0.0} m de la gueule, à la fin {j.GlobalPosition.DistanceTo(m.Globe.Coeur(l)):0.0} m du cœur");
            }
        }
        controle("bancs", m.Bancs.Presents >= 2, $"{m.Bancs.Presents} autour de la bête"); g.Rejoint(p.Depart); j.Place(Vector3.Zero, 0); await images(110); controle("bandeau à terre", !m.Exploration.SousLaMer, "");
    }

    /// <summary>Triangles et temps de semis, milieu par milieu, comparés à la terre.</summary>
    static void Cout(Globe g, Action<string, bool, string> controle)
    {
        var p = g.P; var par = new Dictionary<string, List<(long pres, long loin, float ms)>>(); var tris = g.Catalogue.Tous.Select(m => (long)((m.Bois?.V.Count ?? 0) + (m.Feuilles?.V.Count ?? 0) + (m.Lueur?.V.Count ?? 0)) / 3).ToArray();
        for (int i = 0; i < 260; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / 260, h = Mathf.Sqrt(1 - y * y), an = i * 2.39996f; var d = new Vector3(Mathf.Cos(an) * h, y, Mathf.Sin(an) * h); p.Maille(d, out int f, out float u, out float v); int a = (int)u / Planete.C, b = (int)v / Planete.C; var c = p.Centre(f, a, b); string nom = p.Altitude(c) > 0 ? "terre" : p.MilieuAt(c, out _).ToString(); if (par.TryGetValue(nom, out var l) && l.Count >= 8) continue;
            var t = Stopwatch.StartNew(); var (gr, ch) = Semeur.SemeGrands(p, g.Catalogue, f, a, b, null); var pe = Semeur.SemePetits(p, g.Catalogue, f, a, b, ch, gr); float ms = (float)t.Elapsed.TotalMilliseconds;
            long T(Semences x) => x.Lots.Sum(q => tris[q.Key.modele] * (q.Value.Count / 16)); if (l == null) par[nom] = l = new(); l.Add((T(pe), T(gr), ms));
        }
        foreach (var (n, l) in par.OrderBy(q => q.Key)) GD.Print($"[coût] {n,-10} {l.Count,2} parcelles : grands {l.Average(q => q.loin) / 1000:0} k, petits {l.Average(q => q.pres) / 1000:0} k (pire {l.Max(q => q.loin + q.pres) / 1000} k) triangles, {l.Average(q => q.ms):0} ms (pire {l.Max(q => q.ms):0})");
        var te = par["terre"]; float Pire(IEnumerable<List<(long pres, long loin, float ms)>> x) => x.Max(l => (float)l.Average(q => q.loin + q.pres)); var me = par.Where(q => q.Key != "terre").Select(q => q.Value).ToList();
        controle("coût des fonds", Pire(me) < 2f * Pire(new[] { te }), $"milieu le plus chargé {Pire(me) / 1000:0} k triangles, terre {Pire(new[] { te }) / 1000:0} k");
    }
}
