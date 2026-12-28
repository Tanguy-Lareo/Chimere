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
            await Plonge(l.Dir, 9f); for (int i = 0; i < 300 && !m.Exploration.Carnet.Lieux.Contains(l.Id); i++) await images(1);
            controle("lieu noyé", m.Exploration.Carnet.Lieux.Contains(l.Id), $"« {l.Nom} », {-l.Altitude:0} m de fond, à {l.Dir.DistanceTo(p.Depart) * p.Rayon:0} m du départ");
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
