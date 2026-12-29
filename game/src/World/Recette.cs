using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// Recette du générateur, sans affichage : « godot --headless --path game res://scenes/World.tscn -- --recette [--de=1 --a=20] ».
/// Chaque graine doit donner un monde complet, continu, jouable et reproductible. Code de sortie 1 au premier défaut.
/// </summary>
public static class Recette
{
    public static int Lance()
    {
        int de = 1, a = 12;
        foreach (var x in OS.GetCmdlineUserArgs()) { if (x.StartsWith("--de=")) de = int.Parse(x[5..]); if (x.StartsWith("--a=")) a = int.Parse(x[4..]); }
        int defauts = 0; double somme = 0;
        // « --graines=34,110 » : celles-là seulement. « --merveilles » : rien que le contrôle des merveilles. « --mer » : où passe l'eau demandée.
        var args = OS.GetCmdlineUserArgs(); var liste = args.FirstOrDefault(x => x.StartsWith("--graines="))?[10..].Split(',').Select(int.Parse).ToArray() ?? Enumerable.Range(de, a - de + 1).ToArray();
        foreach (int g in liste)
        {
            var par = g == 0 ? new ParamPlanete() : ParamPlanete.Hasard(g);
            // Réglages poussés à fond, une graine sur quatre.
            if (g % 4 == 1) par.Eau = 1; if (g % 4 == 2) { par.Eau = 0; par.Relief = 1; } if (g % 8 == 3) { par.Temperature = 0; par.Humidite = 0; } if (g % 8 == 7) { par.Temperature = 1; par.Humidite = 1; }
            var t = Stopwatch.StartNew(); ulong f0 = Sauvages.Depart(); var p = new Planete(par); ulong filAvant = (Sauvages.Depart() - f0) / 1000; double ms = t.Elapsed.TotalMilliseconds; somme += ms;
            if (OS.GetCmdlineUserArgs().Contains("--empreinte")) { GD.Print($"[empreinte] {g} : {Empreinte.De(p)} ; planète en {ms:0} ms, {filAvant} ms de fil"); continue; }
            if (OS.GetCmdlineUserArgs().Contains("--etapes"))
            {
                // Ce qu'une bête à pattes a autour d'elle : les lieux par distance au départ, et l'eau des pays secs.
                var secs = Enumerable.Range(0, 6000).Select(i => Planete.Fibonacci(i, 6000)).Where(d => p.Mer(d) < 0.02f && (Biomes.De(ZoneBrute(p, d))?.Soif ?? 1f) > 1.3f).ToList();
                string Etat(bool avec)
                {
                    var l = p.Lieux.Where(x => !x.Marin && x.Fond == null && (avec || x.Id < p.Lieux.Count - p.Etapes)).Select(x => x.Dir.AngleTo(p.Depart) * p.Rayon).OrderBy(x => x).ToList(); var eaux = Enumerable.Range(0, 9000).Select(i => Planete.Fibonacci(i, 9000)).Where(d => p.Hauteur(d) < -0.3f && p.Mer(d) < 0.02f && !p.Suintements.Any(x => x.Dir.DistanceTo(d) * p.Rayon < x.Bord)).Concat(avec ? p.Suintements.Select(x => x.Dir) : new List<Vector3>()).ToList();
                    var e = secs.Select(d => eaux.Count == 0 ? 9999f : eaux.Min(x => x.DistanceTo(d)) * p.Rayon).OrderBy(x => x).ToList(); string E(float q) => e.Count == 0 ? "-" : $"{e[(int)((e.Count - 1) * q)]:0}";
                    return $"lieux à moins de 300/500/700 m {l.Count(x => x < 300)}/{l.Count(x => x < 500)}/{l.Count(x => x < 700)} sur {l.Count}, neuvième à {(l.Count > 8 ? l[8] : 0):0} m ; eau des pays secs {E(0.5f)}/{E(0.9f)}/{E(1)} m";
                }
                GD.Print($"[étapes] {g} r={p.Rayon:0} secs {secs.Count / 60f:0} % : avant {Etat(false)} | après {Etat(true)} ({p.Suintements.Count} points d'eau) ; {ms:0} ms"); continue;
            }
            if (OS.GetCmdlineUserArgs().Contains("--nage"))
            {
                // Ce qu'une bête née dans la mer peut atteindre à la nage : les lieux, du plus proche au plus lointain.
                var eaux = new Acces.Eaux(p); long t1 = t.ElapsedMilliseconds; var de0 = eaux.Ouverte(p.Depart, 5f); t1 = t.ElapsedMilliseconds - t1; eaux.Depuis(de0); var l = p.Lieux.Where(x => x.Marin && x.Fond == null).Select(x => eaux.Jusqu(x.Dir)).OrderBy(x => x).ToList();
                GD.Print($"[nage] {g} r={p.Rayon:0} : part à {de0.AngleTo(p.Depart) * p.Rayon:0} m du départ (au plus près : {p.EauLibre(p.Depart).AngleTo(p.Depart) * p.Rayon:0} m), {t1} ms ; {l.Count} lieux, {l.Count(x => x > 1e8f)} hors d'atteinte ; mètres : {string.Join(" ", l.Where(x => x < 1e8f).Select(x => $"{x:0}"))}"); continue;
            }
            if (OS.GetCmdlineUserArgs().Contains("--parts")) { var pa = Parts(p, out float me); GD.Print($"[parts] {g} : mer {me * 100:0} % ; {string.Join(", ", Biomes.Terres.OrderBy(z => pa[(int)z]).Take(4).Select(z => $"{Biomes.Nom(z)} {pa[(int)z] * 100:0.00} ({p.Regions.Count(q => q.Zone == z)}{(p.Regions.Max(q => q.Zone == z ? q.Elan : 0) is > 0 and var el ? $" élan {el:0} m" : "")})"))}"); continue; }
            if (OS.GetCmdlineUserArgs().Contains("--eboulis"))
            {
                var l = new List<(int k, int n, double t, double f)>(); for (int k = 0; k < 6 * p.NP * p.NP && t.ElapsedMilliseconds < 60000; k += k % 40 == 39 ? 361 : 1) { var (n, tt, ff) = p.MesureEboulis(k / p.NP / p.NP, k / p.NP % p.NP, k % p.NP); l.Add((k, n, tt, ff)); }
                GD.Print($"[eboulis] {g} : {l.Count} parcelles, terrain {l.Average(x => x.t):0.00} ms, fouille {l.Average(x => x.f):0.00} ms ; retouchées {l.Count(x => x.n > 0)} ; pires {string.Join(", ", l.OrderByDescending(x => x.f).Take(8).Select(x => $"n°{x.k} {x.f:0.0} ms {x.n} sommets"))}"); continue;
            }
            if (OS.GetCmdlineUserArgs().Contains("--cuvettes")) { t.Restart(); var cu = RecetteCuvettes.Cherche(p, out int tot, out int rompu); GD.Print($"[cuvettes] {g} : {cu.Count} sur {tot} facettes, {rompu} bords décousus, en {t.ElapsedMilliseconds} ms : {string.Join(" ; ", cu.GroupBy(c => c.Ou).Select(q => $"{q.Key} ×{q.Count()}, dont {q.Count(c => c.Debout > 0)} où l'on tient (facettes {string.Join(",", q.Select(c => c.Facettes).OrderByDescending(x => x).Take(6))}, bas {q.Min(c => c.Bas):0.0} à {q.Max(c => c.Bas):0.0})"))}"); continue; }
            if (args.Contains("--mer")) { GD.Print($"[mer] {g} r={par.Rayon:0} eau={par.Eau:0.00} : {DetailMer(p)}"); continue; }
            if (args.Contains("--merveilles")) { var mm = RecetteMerveilles.Controle(p); defauts += mm.Count; GD.Print($"[recette] {g} : {(mm.Count == 0 ? "OK" : string.Join(" ; ", mm))}"); continue; }
            var mal = Controle(p); defauts += mal.Count;
            var parts = Parts(p, out float mer);
            GD.Print($"[recette] {(mal.Count == 0 ? "OK   " : "ÉCHEC")} graine {g} « {par.Nom} » r={par.Rayon:0} eau={par.Eau:0.00} chaud={par.Temperature:0.00} humide={par.Humidite:0.00} relief={par.Relief:0.00} : {ms:0} ms, {p.Regions.Count} régions, {p.Lieux.Count} lieux de {p.Lieux.Select(l => l.Genre).Distinct().Count()} genres, mer {mer * 100:0} %, plus rare {Biomes.Nom(Biomes.Terres.MinBy(z => parts[(int)z]))} {Biomes.Terres.Min(z => parts[(int)z]) * 100:0.0} %, spéciaux {string.Join("+", Biomes.Speciaux.Select(z => p.Contrees.Count(c => c.Zone == z)))}{string.Concat(mal.Select(m => "\n           - " + m))}");
        }
        GD.Print($"[recette] {liste.Length} planètes, {defauts} défaut(s), {somme / liste.Length:0} ms en moyenne");
        return defauts;
    }

    static Vector3 Dir(int i, int n) { float y = 1 - 2 * (i + 0.5f) / n, k = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); return new Vector3(Mathf.Cos(k) * h, y, Mathf.Sin(k) * h); }

    /// <summary>Part de la planète sous le trait de côte tiré, puis ce qui y est lagon, massif ou volcan ; et ce qui est vraiment sous l'eau.</summary>
    static string DetailMer(Planete p)
    {
        const int n = 6000; int large = 0, lagon = 0, terre = 0, eau = 0, eauLagon = 0; var l = new object();
        Parallel.For(0, n, i =>
        {
            var d = Dir(i, n); Span<float> w = stackalloc float[Biomes.Nb]; p.Poids(d, w, out _); int b = 0; for (int k = 1; k < w.Length; k++) if (w[k] > w[b]) b = k; bool la = b == (int)Zone.Lagon, m = p.Mer(d) > 0.5f, s = p.Hauteur(d) < 0;
            lock (l) { if (m) { large++; if (la) lagon++; if (!s) terre++; } if (s) { eau++; if (la) eauLagon++; } }
        });
        string P(int x) => $"{x * 100f / n:0.0} %"; return $"demandé {Mathf.Lerp(0.04f, 0.72f, p.Param.Eau) * 100:0.0} %, au large {P(large)} dont lagon {P(lagon)} et émergé {P(terre)} ; sous l'eau {P(eau)} dont lagon {P(eauLagon)} ; régions de lagon {p.Regions.Count(q => q.Zone == Zone.Lagon)} sur {p.Regions.Count}";
    }

    /// <summary>Part de chaque biome, et part au large. Un lagon est un biome, mais c'est aussi de l'eau : il compte des deux côtés.</summary>
    static float[] Parts(Planete p, out float mer)
    {
        const int n = 6000; var c = new int[Biomes.Nb]; int large = 0;
        Parallel.For(0, n, i => { var d = Dir(i, n); System.Threading.Interlocked.Increment(ref c[(int)ZoneBrute(p, d)]); if (p.Mer(d) > 0.5f) System.Threading.Interlocked.Increment(ref large); });
        mer = large / (float)n; return c.Select(x => x / (float)n).ToArray();
    }
    // Sans demander les parcelles : la planète entière serait calculée.
    static Zone ZoneBrute(Planete p, Vector3 d)
    {
        Span<float> w = stackalloc float[Biomes.Nb]; p.Poids(d, w, out _); int b = 0; for (int i = 1; i < w.Length; i++) if (w[i] > w[b]) b = i;
        return p.Mer(d) > 0.5f && b != (int)Zone.Lagon ? Zone.Mer : (Zone)b;
    }

    static List<string> Controle(Planete p)
    {
        var mal = new List<string>(); void V(bool ok, string m) { if (!ok) mal.Add(m); }
        var parts = Parts(p, out float mer);
        foreach (var z in Biomes.Terres) V(parts[(int)z] > 0.005f, $"{Biomes.Nom(z)} presque absent ({parts[(int)z] * 100:0.0} %)");
        // D'où que l'on soit, on ressort à pied ou à la nage ; et deux parcelles voisines ont trouvé les mêmes éboulis.
        // « --vite » : sans les cuvettes, qui demandent la planète entière et font les deux tiers du temps.
        int decousus = 0; var trous = OS.GetCmdlineUserArgs().Contains("--vite") ? new() : RecetteCuvettes.Cherche(p, out _, out decousus); V(decousus == 0, $"{decousus} bords de parcelles décousus");
        V(trous.Count == 0, $"{trous.Count} endroits sans sortie : {string.Join(", ", trous.Take(6).Select(c => $"{c.Ou} ({c.Facettes} facettes, altitude {c.Bas:0.0}, {c.Dir})"))}");
        Speciaux(p, V); RecetteFonds.Controle(p, V); EssaisCreux.Recette(p, V); PlacesSecrets.Controle(p, V); if (OS.GetCmdlineUserArgs().Contains("--plan-creux")) foreach (var m in p.Massifs) EssaisCreux.Dessine(p, m);
        float voulu = Mathf.Lerp(0.04f, 0.72f, p.Param.Eau);
        V(Mathf.Abs(mer - voulu) < 0.05f, $"mer {mer:0.00} pour {voulu:0.00} demandé");

        // Départ : à terre, dégagé, plat.
        V(p.Altitude(p.Depart) > 0.8f && p.Mer(p.Depart) < 0.2f, $"départ dans l'eau ({p.Altitude(p.Depart):0.0} m)");
        V(p.Aplomb(p.Depart) > 0.93f, $"départ en pente ({p.Aplomb(p.Depart):0.00})");
        // Reproductible.
        var q = new Planete(p.Param.Copie());
        V(q.Lieux.Count == p.Lieux.Count && q.Lieux.Zip(p.Lieux).All(x => x.First.Dir == x.Second.Dir && x.First.Nom == x.Second.Nom && x.First.Genre == x.Second.Genre), "lieux différents à graine égale");
        for (int i = 0; i < 40; i++) { var d = Dir(i * 7, 280); if (q.Altitude(d) != p.Altitude(d)) { mal.Add("relief différent à graine égale"); break; } }
        // Continu : pas de trou ni de marche entre parcelles et entre faces du cube, aucune valeur folle.
        float saut = 0, ou = 0, bas = 1e9f, haut = -1e9f;
        for (int i = 0; i < 700; i++)
        {
            var d = Dir(i, 700); if (i % 3 == 0) { d = new Vector3(d.X, Mathf.Sign(d.Y) * Mathf.Abs(d.X), d.Z).Normalized(); }   // arêtes du cube
            var b = Planete.Base(d); float h = p.Altitude(d);
            if (!float.IsFinite(h)) { mal.Add("altitude non finie"); break; }
            bas = Mathf.Min(bas, h); haut = Mathf.Max(haut, h);
            for (int k = 0; k < 2; k++)
            {
                float Ecart(float pas) => Mathf.Abs(p.Altitude((d * p.Rayon + (k == 0 ? b.X : b.Z) * pas).Normalized()) - h);
                // Au fond de la mer, dans une merveille ou sur une montagne creuse, un tombant à pic est voulu : dix fois plus près, l'écart fond s'il s'agit d'une pente, pas d'une déchirure.
                float e = Ecart(0.05f); if (e > 0.3f && (h < -1f || p.Merveilles.Pres(d, 0) || p.Massifs.Any(m => m.Plan.Dir.DistanceTo(d) * p.Rayon < m.Portee)) && Ecart(0.005f) < e * 0.3f) continue;
                if (e > saut) { saut = e; ou = h; }
            }
        }
        V(saut < 0.35f, $"marche de {saut:0.00} m en 5 cm, à {ou:0} m d'altitude"); V(bas > -95 && haut < 130, $"altitudes de {bas:0} à {haut:0} m");
        // Lieux : variés, à terre, sur un sol aplani, atteignables à pied depuis leur sentier.
        V(p.Lieux.Count >= p.Regions.Count * 0.55f, $"{p.Lieux.Count} lieux pour {p.Regions.Count} régions");
        V(p.Lieux.Select(l => l.Genre).Distinct().Count() >= Math.Min(9, p.Lieux.Count), "genres de lieux trop peu variés");
        foreach (var l in p.Lieux.Where(l => l.Merveille == null && l.Fond == null))
        {
            var b = Planete.Base(l.Dir); float pire = 0;
            for (int k = 0; k < 8; k++) pire = Mathf.Max(pire, Mathf.Abs(p.Altitude(l.Dir * p.Rayon + (b.X * Mathf.Cos(k * 0.785f) + b.Z * Mathf.Sin(k * 0.785f)) * l.Emprise * 0.85f) - l.Altitude));
            if (pire > 1.2f) mal.Add($"{l.Nom} : dénivelé de {pire:0.0} m sous l'emprise");
        }
        // Un modèle par genre : il tient dans l'emprise prévue.
        foreach (var l in p.Lieux.Where(l => l.Merveille == null && l.Fond == null).GroupBy(l => l.Genre).Select(g => g.ElementAt(p.Param.Graine % g.Count()))) if (Mysteres.Construit(l.Genre, l.Graine, p.Regions[l.Region].Zone).Emprise is var e && e > l.Emprise + 0.5f) mal.Add($"{l.Genre} : emprise {e:0.0} m pour {l.Emprise:0} m prévus");
        int mur = p.Lieux.Count(l => l.Merveille == null && !l.Cache && !Accessible(p, l)); V(mur <= p.Lieux.Count / 12, $"{mur} lieux enclavés sur {p.Lieux.Count}");
        mal.AddRange(RecetteMerveilles.Controle(p));
        return mal;
    }

    /// <summary>Biomes spéciaux : tous présents, loin du départ, volcans gravissables, sentiers sûrs.</summary>
    static void Speciaux(Planete p, Action<bool, string> V)
    {
        foreach (var z in Biomes.Speciaux) V(p.Contrees.Any(c => c.Zone == z), $"aucune région : {Biomes.Nom(z)}");
        V(!Biomes.Special(p.RegionAt(p.Depart).Zone), "départ dans un biome spécial");
        V(p.Danger(p.Depart) > 60f, $"danger à {p.Danger(p.Depart):0} m du départ");
        for (int i = 0; i < 160; i++) { float a = i * 2.4f, l = 150f * Mathf.Sqrt(i / 160f); var d = new Plan(p.Depart, p.Rayon).De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l); if (p.Danger(d) < 0) { V(false, $"danger à {l:0} m du départ"); break; } }
        foreach (var c in p.Contrees)
        {
            string nom = p.Regions[c.Region].Nom;
            if (c.Zone == Zone.Soufre) V(c.Nappes.Count >= 2 && c.Geysers.Count >= 3, $"{nom} : {c.Nappes.Count} bassins et {c.Geysers.Count} geysers");
            if (c.Zone != Zone.Feu) continue;
            V(c.Volcans.Count > 0 && c.Nappes.Any(n => n.Cratere) && c.Coulees.Count > 0, $"{nom} : {c.Volcans.Count} cônes, {c.Coulees.Count} coulées");
            var v = c.Volcans[0]; int monte = 0, sort = 0;
            for (int k = 0; k < 36; k++)
            {
                Vector2 u = new(Mathf.Cos(k * 0.1745f), Mathf.Sin(k * 0.1745f));
                bool Va(float de, float a) { float h = p.Altitude(v.Plan.De(u * de)), pas = a > de ? 2f : -2f; for (float s = de; pas > 0 ? s <= a : s >= a; s += pas) { var d = v.Plan.De(u * s); float n = p.Altitude(d); if (n - h > 2.1f || n < -0.5f || p.DistanceLave(d) < 0.8f) return false; h = n; } return true; }
                if (Va(v.R * 1.05f, v.Rc * 1.15f)) monte++; if (Va(v.Rc * 0.92f, v.Rc * 1.4f)) sort++;
            }
            V(monte >= 3, $"{nom} : volcan gravissable par {monte} côté(s) sur 36"); V(sort >= 3, $"{nom} : cratère sans issue ({sort} sur 36)");
        }
        // Un sentier ne traverse jamais ni lave, ni eau bouillante, ni geyser.
        foreach (var c in p.Contrees)
        {
            int mal = 0, vus = 0;
            for (int i = 0; i < 2600; i++) { float a = i * 2.4f, l = 210f * Mathf.Sqrt(i / 2600f); var d = c.Plan.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l); if (p.Sentier(d) > 1.6f) continue; vus++; if (p.Brulant(d, out _, out _) || c.Geysers.Any(g => g.Dir.DistanceTo(d) * p.Rayon < g.Danger)) mal++; }
            V(mal == 0, $"{p.Regions[c.Region].Nom} : sentier brûlant en {mal} points sur {vus}");
        }
    }

    /// <summary>Peut-on s'éloigner de 60 m du lieu sans pente infranchissable, dans au moins deux directions sur douze ?</summary>
    static bool Accessible(Planete p, Lieu l)
    {
        var b = Planete.Base(l.Dir); int libres = 0;
        for (int k = 0; k < 12; k++)
        {
            var v = b.X * Mathf.Cos(k * 0.5236f) + b.Z * Mathf.Sin(k * 0.5236f); float h = l.Altitude; bool ok = true;
            for (float s = l.Emprise; s < l.Emprise + 60 && ok; s += 2f) { float n = p.Altitude(l.Dir * p.Rayon + v * s); if (n - h > 2.1f) ok = false; h = n; }
            if (ok) libres++;
        }
        return libres >= 2;
    }
}
