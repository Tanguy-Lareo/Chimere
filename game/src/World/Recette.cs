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
        for (int g = de; g <= a; g++)
        {
            var par = g == 0 ? new ParamPlanete() : ParamPlanete.Hasard(g);
            // Réglages poussés à fond, une graine sur quatre.
            if (g % 4 == 1) par.Eau = 1; if (g % 4 == 2) { par.Eau = 0; par.Relief = 1; } if (g % 8 == 3) { par.Temperature = 0; par.Humidite = 0; } if (g % 8 == 7) { par.Temperature = 1; par.Humidite = 1; }
            var t = Stopwatch.StartNew(); var p = new Planete(par); double ms = t.Elapsed.TotalMilliseconds; somme += ms;
            var mal = Controle(p); defauts += mal.Count;
            var parts = Parts(p, out float mer);
            GD.Print($"[recette] {(mal.Count == 0 ? "OK   " : "ÉCHEC")} graine {g} « {par.Nom} » r={par.Rayon:0} eau={par.Eau:0.00} chaud={par.Temperature:0.00} humide={par.Humidite:0.00} relief={par.Relief:0.00} : {ms:0} ms, {p.Regions.Count} régions, {p.Lieux.Count} lieux de {p.Lieux.Select(l => l.Genre).Distinct().Count()} genres, mer {mer * 100:0} %, plus rare {Biomes.Nom((Zone)Array.IndexOf(parts, parts.Min()))} {parts.Min() * 100:0.0} %{string.Concat(mal.Select(m => "\n           - " + m))}");
        }
        GD.Print($"[recette] {a - de + 1} planètes, {defauts} défaut(s), {somme / (a - de + 1):0} ms en moyenne");
        return defauts;
    }

    static Vector3 Dir(int i, int n) { float y = 1 - 2 * (i + 0.5f) / n, k = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); return new Vector3(Mathf.Cos(k) * h, y, Mathf.Sin(k) * h); }

    static float[] Parts(Planete p, out float mer)
    {
        const int n = 6000; var c = new int[Biomes.Nb + 1];
        Parallel.For(0, n, i => System.Threading.Interlocked.Increment(ref c[(int)ZoneBrute(p, Dir(i, n))]));
        mer = c[^1] / (float)n; return c.Take(Biomes.Nb).Select(x => x / (float)n).ToArray();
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
        for (int i = 0; i < Biomes.Nb; i++) V(parts[i] > 0.004f, $"{Biomes.Nom((Zone)i)} presque absent ({parts[i] * 100:0.0} %)");
        float voulu = Mathf.Lerp(0.04f, 0.72f, p.Param.Eau);
        V(Mathf.Abs(mer - voulu) < 0.2f, $"mer {mer:0.00} pour {voulu:0.00} demandé");

        // Départ : à terre, dégagé, plat.
        V(p.Altitude(p.Depart) > 0.8f && p.Mer(p.Depart) < 0.2f, $"départ dans l'eau ({p.Altitude(p.Depart):0.0} m)");
        V(p.Aplomb(p.Depart) > 0.93f, $"départ en pente ({p.Aplomb(p.Depart):0.00})");
        // Reproductible.
        var q = new Planete(p.Param.Copie());
        V(q.Lieux.Count == p.Lieux.Count && q.Lieux.Zip(p.Lieux).All(x => x.First.Dir == x.Second.Dir && x.First.Nom == x.Second.Nom && x.First.Genre == x.Second.Genre), "lieux différents à graine égale");
        for (int i = 0; i < 40; i++) { var d = Dir(i * 7, 280); if (q.Altitude(d) != p.Altitude(d)) { mal.Add("relief différent à graine égale"); break; } }
        // Continu : pas de trou ni de marche entre parcelles et entre faces du cube, aucune valeur folle.
        float saut = 0, bas = 1e9f, haut = -1e9f;
        for (int i = 0; i < 700; i++)
        {
            var d = Dir(i, 700); if (i % 3 == 0) { d = new Vector3(d.X, Mathf.Sign(d.Y) * Mathf.Abs(d.X), d.Z).Normalized(); }   // arêtes du cube
            var b = Planete.Base(d); float h = p.Altitude(d);
            if (!float.IsFinite(h)) { mal.Add("altitude non finie"); break; }
            bas = Mathf.Min(bas, h); haut = Mathf.Max(haut, h);
            for (int k = 0; k < 2; k++) saut = Mathf.Max(saut, Mathf.Abs(p.Altitude((d * p.Rayon + (k == 0 ? b.X : b.Z) * 0.05f).Normalized()) - h));
        }
        V(saut < 0.35f, $"marche de {saut:0.00} m en 5 cm"); V(bas > -30 && haut < 130, $"altitudes de {bas:0} à {haut:0} m");
        // Lieux : variés, à terre, sur un sol aplani, atteignables à pied depuis leur sentier.
        V(p.Lieux.Count >= p.Regions.Count * 0.55f, $"{p.Lieux.Count} lieux pour {p.Regions.Count} régions");
        V(p.Lieux.Select(l => l.Genre).Distinct().Count() >= Math.Min(9, p.Lieux.Count), "genres de lieux trop peu variés");
        foreach (var l in p.Lieux.Where(l => l.Merveille == null))
        {
            var b = Planete.Base(l.Dir); float pire = 0;
            for (int k = 0; k < 8; k++) pire = Mathf.Max(pire, Mathf.Abs(p.Altitude(l.Dir * p.Rayon + (b.X * Mathf.Cos(k * 0.785f) + b.Z * Mathf.Sin(k * 0.785f)) * l.Emprise * 0.85f) - l.Altitude));
            if (pire > 1.2f) mal.Add($"{l.Nom} : dénivelé de {pire:0.0} m sous l'emprise");
        }
        // Un modèle par genre : il tient dans l'emprise prévue.
        foreach (var l in p.Lieux.Where(l => l.Merveille == null).GroupBy(l => l.Genre).Select(g => g.ElementAt(p.Param.Graine % g.Count()))) if (Mysteres.Construit(l.Genre, l.Graine, p.Regions[l.Region].Zone).Emprise is var e && e > l.Emprise + 0.5f) mal.Add($"{l.Genre} : emprise {e:0.0} m pour {l.Emprise:0} m prévus");
        int mur = p.Lieux.Count(l => l.Merveille == null && !Accessible(p, l)); V(mur <= p.Lieux.Count / 12, $"{mur} lieux enclavés sur {p.Lieux.Count}");
        mal.AddRange(RecetteMerveilles.Controle(p));
        return mal;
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
