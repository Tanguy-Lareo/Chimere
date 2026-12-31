using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>« --volet=pistes » : posée assoiffée à des endroits quelconques, la bête suit les seules traces et doit boire. Et les prises de vue « --seul=piste-… ».</summary>
public static class EssaisPistes
{
    /// <summary>Des endroits à terre, au hasard, à moins de « loin » mètres de l'arrivée.</summary>
    static IEnumerable<Vector3> Endroits(Planete p, Vector3 pres, float loin, int graine, int n)
    {
        var r = new Random(graine); var pl = new Plan(pres, p.Rayon); int k = 0;
        for (int i = 0; i < 4000 && k < n; i++) { float a = (float)r.NextDouble() * Mathf.Tau, l = loin * Mathf.Sqrt((float)r.NextDouble()); var d = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l); if (p.Altitude(d) < 0.6f || p.Aplomb(d) < 0.9f || p.Danger(d) < 4f) continue; k++; yield return d; }
    }

    /// <summary>« --volet=pistes --la=x,y,z » : d'un point de la planète, jusqu'où une bête à pattes peut-elle aller, à la marche et à la nage, selon la pente qu'elle passe ?</summary>
    static string Issue(Planete p, Vector3 de)
    {
        var pl = new Plan(de, p.Rayon); var dit = new List<string>(); const float pas = 2f; var alt = new Dictionary<(int, int), float>(); float A((int, int) c) { if (!alt.TryGetValue(c, out float h)) alt[c] = h = p.Altitude(pl.De(new Vector2(c.Item1, c.Item2) * pas)); return h; }
        foreach (float max in new[] { 0.5f, 0.7f, 0.9f, 1.05f })
        {
            var vu = new HashSet<(int, int)> { (0, 0) }; var q = new Queue<(int, int)>(); q.Enqueue((0, 0)); float loin = 0;
            while (q.TryDequeue(out var c) && loin < 260) { float h = Mathf.Max(A(c), 0); loin = Mathf.Max(loin, new Vector2(c.Item1, c.Item2).Length() * pas); foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var n = (c.Item1 + a, c.Item2 + b); if (!vu.Contains(n) && Mathf.Max(A(n), 0) - h < pas * max) { vu.Add(n); q.Enqueue(n); } } }
            dit.Add($"pente {max:0.00} : {loin:0} m, {vu.Count * pas * pas:0} m²");
        }
        return $"altitude {p.Altitude(de):0.0}, {p.ZoneAt(de)} ; {string.Join(" ; ", dit)} ; lieux à moins de 300 m : {string.Join(", ", p.Lieux.Where(l => l.Dir.DistanceTo(de) * p.Rayon < 300).Select(l => $"{l.Nom} ({l.Genre}{l.Merveille?.Genre}) {l.Dir.DistanceTo(de) * p.Rayon:0} m"))}";
    }

    /// <summary>Ce que la bête touche, et ce qu'elle a devant elle à quatre hauteurs.</summary>
    public static string Contre(Monde m)
    {
        var j = m.Joueur; var s = new List<string>(); for (int i = 0; i < j.GetSlideCollisionCount(); i++) { var c = j.GetSlideCollision(i); s.Add($"{(c.GetCollider() as Node)?.GetPath().ToString().Split("World/")[^1]} {((c.GetColliderShape() as CollisionShape3D)?.Shape)?.GetType().Name} normale {c.GetNormal().Y:0.0}"); }
        foreach (var a in new[] { 0.4f, 1.2f, 2.5f, 5f }) { var o = j.GlobalPosition + Vector3.Up * a; var q = m.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(o, o + j.Avant * 9f, uint.MaxValue, new Godot.Collections.Array<Rid> { j.GetRid() })); s.Add(q.Count == 0 ? $"libre à {a}" : $"à {a} m de haut : {((Node)q["collider"]).Name} à {o.DistanceTo((Vector3)q["position"]):0.0} m, normale {((Vector3)q["normal"]).Y:0.0}"); }
        return string.Join(", ", s);
    }

    /// <summary>« --pousse=x,y,z » : la bête posée là, et tous les trois mètres alentour, marche deux secondes dans huit directions. Dit où elle reste sur place, et contre quoi.</summary>
    static async Task Pousse(Monde m, Vector3 la, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; m.Survie.Insensible = true; if (m.Sauvages.Maitre is { } grand) grand.Ecarte = true; var pl = new Plan(la, p.Rayon); int pris = 0, vus = 0;
        for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++)
        {
            var d = pl.De(new Vector2(x, z) * 3f); string faits = ""; float mieux = 0; string contre = "";
            for (int k = 0; k < 8; k++)
            {
                g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(6); var ici = g.Ici(j.GlobalPosition); j.Voulu = Vector3.Forward.Rotated(Vector3.Up, k * Mathf.Pi / 4); await images(150); j.Voulu = -j.Voulu; await images(150); j.Voulu = j.Voulu.Rotated(Vector3.Up, 1.6f); await images(200); float f = g.Ici(j.GlobalPosition).DistanceTo(ici) * p.Rayon; faits += $" {f:0.0}"; mieux = Mathf.Max(mieux, f); if (f < 0.4f && contre == "") contre = $"nage {j.Nage}, y {j.GlobalPosition.Y - p.Altitude(g.Ici(j.GlobalPosition)):0.00} au-dessus du sol, au sol {j.IsOnFloor()}, mur {j.IsOnWall()}, vitesse {j.Velocity} ; {Contre(m)}";
            }
            j.Voulu = Vector3.Zero; vus++; if (contre != "") { pris++; GD.Print($"[pousse] {x * 3},{z * 3} alt {p.Altitude(d):0.00} :{faits} ; {contre}"); }
        }
        GD.Print($"[pousse] {vus} points, {pris} où elle reste sur place dans une direction au moins ; {j.Arrachees} fois elle a dû s'arracher ; corps {j.HauteurCorps:0.00} m de haut, {j.Longueur:0.00} de long");
    }

    /// <summary>« --poche=x,y,z » : jusqu'où la bête posée là peut-elle s'éloigner entre les rochers, sans sauter ? Un plan de soixante mètres : « . » atteint, « # » roche, « ~ » eau profonde, « ^ » trop raide, « o » libre mais hors d'atteinte.</summary>
    static async Task Poche(Monde m, Vector3 la, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; m.Survie.Insensible = true; m.Sauvages.Actives = false; g.Rejoint(la); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(120);
        const int N = 40; var e = m.GetWorld3D().DirectSpaceState; float r = Mathf.Max(0.35f, j.Largeur * 0.5f); var o = j.GlobalPosition; var boule = new SphereShape3D { Radius = r }; var vu = new Dictionary<(int, int), char>(); var q = new Queue<(int, int)>(); q.Enqueue((0, 0)); vu[(0, 0)] = '.'; bool sort = false;
        float H((int x, int z) c) => m.Sol.HeightAt(o.X + c.x, o.Z + c.z); bool Roche((int x, int z) c) { foreach (float a in new[] { r + 0.6f, r + 1.3f }) foreach (var h in e.IntersectShape(new PhysicsShapeQueryParameters3D { Shape = boule, CollisionMask = 1, Transform = new Transform3D(Basis.Identity, new Vector3(o.X + c.x, H(c) + a, o.Z + c.z)), Exclude = new Godot.Collections.Array<Rid> { j.GetRid() } }, 6)) if (((Node)h["collider"]).HasMeta("sol") == false) return true; return false; }
        while (q.TryDequeue(out var c)) foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var n = (c.Item1 + a, c.Item2 + b); if (vu.TryGetValue(n, out char deja) && deja != '^') continue; if (Mathf.Abs(n.Item1) > N || Mathf.Abs(n.Item2) > N) { sort = true; continue; }
            if (Roche(n)) { vu[n] = '#'; continue; } if (H(n) - H(c) > 1.05f) { vu[n] = '^'; continue; } vu[n] = H(n) < m.Sol.Eau(o.X + n.Item1, o.Z + n.Item2) - 1f ? '~' : '.'; q.Enqueue(n);
        }
        GD.Print($"[poche] {(sort ? "elle sort" : "ENFERMÉE")}, {vu.Count(x => x.Value is '.' or '~')} m² atteints, corps de {r * 2:0.0} m ; reliefs : {string.Join(", ", g.Reliefs().Where(x => x.o.DistanceTo(la * p.Rayon) < 70f).Select(x => $"n° {x.id} rayon {x.r:0} à {x.o.DistanceTo(la * p.Rayon):0} m"))} ; obstacles à moins de 25 m : {g.Encombrement().Count(x => x.p.DistanceTo(la * p.Rayon) < 25f)} ; {string.Join(", ", p.Lieux.Where(l => l.Dir.DistanceTo(la) * p.Rayon < 200).Select(l => $"{l.Nom} à {l.Dir.DistanceTo(la) * p.Rayon:0} m"))}");
        for (int z = -N; z <= N; z++) GD.Print("[poche] " + string.Concat(Enumerable.Range(-N, 2 * N + 1).Select(x => x == 0 && z == 0 ? '@' : vu.TryGetValue((x, z), out char c) ? c : Roche((x, z)) ? '#' : 'o')));
    }

    /// <summary>« --sonde=x,y,z » : la bête posée là erre une minute et demie en sautant. Dit chaque fois qu'elle passe de l'air libre sous la roche, à quel endroit et à combien d'une entrée : on n'entre dans une montagne que par ses portes.</summary>
    static async Task Sonde(Monde m, Vector3 d, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var j = m.Joueur; m.Survie.Insensible = true; m.Sauvages.Actives = false; if (m.Sauvages.Maitre is { } grand) grand.Ecarte = true; g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(5);
        bool Sous() { var q = j.GlobalPosition; return g.HeightAt(q.X, q.Z) > q.Y + 2.5f; } float Porte() => g.P.Massifs.SelectMany(x => x.Entrees).Select(e => e.Dir.DistanceTo(g.Ici(j.GlobalPosition)) * g.P.Rayon).DefaultIfEmpty(999).Min();
        var r = new Random(5); bool sous = Sous(); int perces = 0, arr = 0; float cap = 0; GD.Print($"[sonde] départ {(sous ? "sous la roche" : "dehors")}, entrée la plus proche à {Porte():0} m");
        for (int i = 0; i < 60 * 90; i++)
        {
            if (i % 180 == 0) cap = (float)r.NextDouble() * 6.28f; j.Voulu = Vector3.Forward.Rotated(Vector3.Up, cap); if (i % 60 == 30) j.SautDemande = true; var avant = j.GlobalPosition; await images(1);
            if (j.Arrachees != arr) { arr = j.Arrachees; GD.Print($"[sonde] {i / 60f:0.0} s : arrachée n° {arr}, en {g.Ici(j.GlobalPosition)}, sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z) - j.GlobalPosition.Y:0.0} m au-dessus"); }
            if (Sous() != sous) { sous = !sous; float porte = Porte(); if (sous && porte > 14f) perces++; GD.Print($"[sonde] {i / 60f:0.0} s : {(sous ? "passe sous la roche" : "ressort")}, entrée à {porte:0} m, y {avant.Y:0.0} puis {j.GlobalPosition.Y:0.0}, en {g.Ici(j.GlobalPosition)}"); }
        }
        j.Voulu = Vector3.Zero; controle("elle n'entre dans la montagne que par une entrée", perces == 0, $"{perces} passage(s) à travers la roche, {arr} arrachée(s)");
    }

    /// <summary>« --pousse=reliefs » : la bête fonce sur chaque grand relief du voisinage, de douze côtés, en sautant, puis tente de repartir dans les huit directions. Rien ne doit la retenir.</summary>
    static async Task Reliefs(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; m.Survie.Insensible = true; m.Sauvages.Actives = false; if (m.Sauvages.Maitre is { } grand) grand.Ecarte = true; int essais = 0; var pris = new List<string>(); var vus = new HashSet<Vector3>();
        foreach (var d0 in Endroits(p, p.Depart, 1500f, 60, 14))
        {
            if (vus.Count >= 10) break; g.Rejoint(d0); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(20);
            foreach (var (o, r, id) in g.Reliefs().Where(x => vus.All(v => v.DistanceTo(x.o) > 5f)).OrderBy(x => x.o.DistanceTo(d0 * p.Rayon)).Take(2).ToList())
            {
                if (vus.Count >= 10) break; vus.Add(o); var centre = o.Normalized(); var pl = new Plan(centre, p.Rayon);
                for (int k = 0; k < 12; k++)
                {
                    var cap = Vector2.Right.Rotated(k * Mathf.Tau / 12); var de = pl.De(cap * (r * 2.3f + 5f)); if (p.Altitude(de) < 0.5f || p.Aplomb(de) < 0.8f || p.Danger(de) < 4f) continue;
                    g.Rejoint(de); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(10); essais++; Vector3 Vers(Vector3 u) { var v = g.VersScene(u * p.Rayon) - j.GlobalPosition; v.Y = 0; return v.Normalized(); }
                    for (int i = 0; i < 60 * 9; i++) { m.Survie.Endurance = m.Survie.EnduranceMax; j.Sprint = true; j.ToucheSaut = i % 70 < 8; if (i % 70 == 0) j.SautDemande = true; j.Voulu = Vers(centre).Rotated(Vector3.Up, 0.5f * Mathf.Sin(i * 0.011f)); await images(1); }
                    j.Sprint = false; j.ToucheSaut = false; float mieux = 0; var ici = g.Ici(j.GlobalPosition); for (int q = 0; q < 8 && mieux < 1.5f; q++) for (int i = 0; i < 160 && mieux < 1.5f; i++) { if (i % 50 == 25) j.SautDemande = true; j.Voulu = Vector3.Forward.Rotated(Vector3.Up, q * Mathf.Pi / 4); await images(1); mieux = Mathf.Max(mieux, g.Ici(j.GlobalPosition).DistanceTo(ici) * p.Rayon); }
                    if (mieux < 1.5f) pris.Add($"relief {id} (rayon {r:0}) côté {k} : {mieux:0.0} m, en {ici}");
                }
            }
        }
        j.Voulu = Vector3.Zero; controle("aucun grand relief ne retient la bête", pris.Count == 0 && essais > 0, $"{vus.Count} reliefs, {essais} assauts, {pris.Count} où elle reste prise, {j.Arrachees} où elle s'est arrachée ; {string.Join(" | ", pris.Take(6))}");
    }

    static async Task<bool> Attend(Func<bool> f, int n, Func<int, Task> images) { for (int i = 0; i < n && !f(); i++) { await images(1); if (i % 10 == 9) OS.DelayMsec(5); } return f(); }

    /// <summary>« --plans » : les chemins de l'eau de cinquante endroits, jugés sur le relief sans les parcourir. Une piste que la bête ne peut pas suivre trahirait le joueur.</summary>
    static async Task Plans(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; m.Pistes.Active = false; int n = 0, sans = 0, perdus = 0, mauvais = 0; int tard = 0, secs = 0; float pire = 0, somme = 0, loin = 0, cher = 0; var dit = new List<string>();
        // « --pays=Lagon » : cinquante endroits de ce pays, partout sur la planète.
        string seul = OS.GetCmdlineUserArgs().FirstOrDefault(o => o.StartsWith("--pays="))?[7..];
        // « --ici=x,y,z/x,y,z » : ces endroits-là, et le détail de chacun.
        var ici = OS.GetCmdlineUserArgs().FirstOrDefault(o => o.StartsWith("--ici="))?[6..].Split('/').Select(t => t.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Select(v => new Vector3(v[0], v[1], v[2]).Normalized()).ToList();
        foreach (var d in ici != null ? ici : seul == null ? Endroits(p, p.Depart, 1500f, 5, 50) : Endroits(p, p.Depart, Mathf.Pi * p.Rayon, 5, 4000).Where(d => p.ZoneAt(d).ToString() == seul).Take(50))
        {
            g.Rejoint(d); m.Joueur.Place(Vector3.Zero, 0); await images(3); var durs = Pistes.Durs(g, d); var t0 = Time.GetTicksUsec(); var c = Pistes.Trouve(p, d, false, 3, durs); float ms = (Time.GetTicksUsec() - t0) / 1000f; pire = Mathf.Max(pire, ms); somme += ms; n++;
            if (c == null) { if (Pistes.Trouve(p, d, false, 3) is { } libre) { perdus++; float R = p.Rayon; string Pres(Vector3 q) => string.Join(", ", durs.Select(o => (d: o.p.Normalized().DistanceTo(q) * R, o.r)).Where(o => o.d < o.r + 6f).OrderBy(o => o.d).Take(8).Select(o => $"rayon {o.r:0.0} à {o.d:0.0} m")); dit.Add($"n° {n} : eau à {libre.Long:0} m, introuvable parmi les obstacles ; au départ : {Pres(d)} ; à l'eau ({p.Altitude(libre.But):0.0} m) : {Pres(libre.But)} ; suintement à {p.Suintements.Select(q => q.Dir.DistanceTo(libre.But) * R).DefaultIfEmpty(9999).Min():0} m ; sur le chemin sans eux : {Pistes.Juge(p, libre, durs)}, à travers {string.Join(", ", libre.Pts.SelectMany(q => durs.Where(o => o.p.Normalized().DistanceTo(q) * R < o.r + 0.9f)).Distinct().Select(o => $"rayon {o.r:0.0} à {o.p.Normalized().DistanceTo(d) * R:0} m"))}, pentes {string.Join(" ", libre.Pts.Select(q => p.Altitude(q).ToString("0.0")))}"); } else sans++; continue; }
            loin = Mathf.Max(loin, c.Long); float part = Pistes.CoutSoif(p, c, d, m.Joueur.Marche * 1.25f, m.Joueur.VitNage, m.Survie); if (ici != null) dit.Add($"n° {n}, {p.ZoneAt(d)} à {p.Altitude(d):0} m de haut : eau à {c.Long:0} m, {part:P0} de la gourde, en {ms:0} ms ; à vol d'oiseau : {Droit(d)} ; suintement le plus proche à {p.Suintements.Select(q => q.Dir.DistanceTo(d) * p.Rayon).DefaultIfEmpty(9999).Min():0} m ; {(p.Merveilles?.Toutes.OrderBy(q => q.Dir.DistanceTo(d)).FirstOrDefault() is { } me ? $"{me.Genre} à {me.Dir.DistanceTo(d) * p.Rayon:0} m (portée {me.Rayon:0})" : "")} ; massif à {p.Massifs.Select(q => q.Plan.Dir.DistanceTo(d) * p.Rayon).DefaultIfEmpty(9999).Min():0} m"); if (part > Rythme.SoifAlerte) tard++; if (part > Mathf.Clamp(Rythme.SoifMarge + 1.25f * part + 0.15f, Rythme.SoifTraces, Rythme.SoifSec)) { secs++; dit.Add($"n° {n} ({d.X:0.0000},{d.Y:0.0000},{d.Z:0.0000}), {p.ZoneAt(d)} : eau à {c.Long:0} m, {part:P0} de la gourde"); } cher = Mathf.Max(cher, part); var (a, b, e, ou) = Pistes.Juge(p, c, durs); if (a + b + e > 0) { mauvais++; dit.Add($"n° {n}, {c.Long:0} m : {a} montée(s), {b} dévers, {e} obstacle(s), {ou}"); }
        }
        string Droit(Vector3 d) { var pl = new Plan(d, p.Rayon); for (float r = 4; r < 900; r += 6) for (int k = 0; k < 48; k++) { float a = Mathf.Tau * k / 48; var q = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); if (p.Altitude(q) < -0.1f && p.EauDouce(q)) return $"{r:0} m"; } return "rien"; }
        controle("les chemins de l'eau se suivent", mauvais == 0 && perdus == 0, $"{n} endroits, {sans} sans eau, {perdus} que les obstacles cachent, {mauvais} chemin(s) impraticable(s), {loin:0} m au plus ; recherche {somme / Mathf.Max(1, n):0} ms en moyenne, {pire:0} au pire"); GD.Print($"[plans] au pas, {cher:P0} de la gourde au plus ; {tard} endroit(s) où un avertissement à {Rythme.SoifAlerte:P0} viendrait trop tard, {secs} perdu(s) d'avance quand les traces apparaissent"); foreach (var x in dit) GD.Print("[plans]   " + x);
    }

    /// <summary>« --faims --marche » : dans les pays où rien ne la nourrit, la bête attend l'avertissement du conseil, puis suit au pas ce que son flair lui montre. Elle doit manger avant de mourir.</summary>
    static async Task Disette(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie; var pi = m.Pistes; var r = new Random(23); int n = 0, nourries = 0; float moins = 100f; var dit = new List<string>();
        string seul = OS.GetCmdlineUserArgs().FirstOrDefault(o => o.StartsWith("--pays="))?[7..];
        foreach (var z in Biomes.Terres)
        {
            int k = 0;
            for (int i = 0; i < 6000 && k < 3; i++)
            {
                float y = 2f * (float)r.NextDouble() - 1f, a = (float)r.NextDouble() * Mathf.Tau, c = Mathf.Sqrt(1 - y * y); var d = new Vector3(c * Mathf.Cos(a), y, c * Mathf.Sin(a)); if (p.ZoneAt(d) != z || p.Altitude(d) < 0.6f || p.Aplomb(d) < 0.8f || p.Danger(d) < 4f || p.Massifs.Any(q => q.Plan.Dir.DistanceTo(d) * p.Rayon < q.A)) continue;
                k++; s.Insensible = false; s.Faim = s.FaimMax; s.Soif = s.SoifMax; g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(60); if (pi.Pousse(g.Ici(j.GlobalPosition)) || pi.Repas(g.Ici(j.GlobalPosition)) != null) continue;
                if (seul != null && z.ToString() != seul) continue;
                n++; s.Faim = s.FaimMax * (Rythme.FaimCherche - 0.01f); await Attend(() => pi.Vivres != null, 400, images); if (pi.Vivres is not { } v) { dit.Add($"{z} : aucun pays nourricier"); continue; }
                s.Faim = Mathf.Min(s.Faim, s.FaimMax * (pi.FaimSeuil - 0.005f)); float de = s.Faim, t = 0, biais = 0; await images(20); string conseil = m.Aventure?.Guide?.Conseil ?? ""; bool sent = await Attend(() => pi.Odeur != Pistes.Flair.Rien, 400, images); var l = v.Pts; int q0 = 0, cale = 0; bool mange = false;
                for (; t < 400 && s.Faim > 0.5f && !mange; t += 1 / 60f)
                {
                    s.Soif = s.SoifMax; s.Vie = s.VieMax; if (pi.Vivres != null && pi.Vivres != v) { v = pi.Vivres; l = v.Pts; q0 = 0; } var ici = g.Ici(j.GlobalPosition); while (q0 < l.Count - 1 && l[q0].DistanceTo(ici) * p.Rayon < 5f) q0++;
                    var u = g.VersScene(l[q0] * p.Rayon) - j.GlobalPosition; u.Y = 0; if (u.Length() < 5f) u = j.Avant; biais -= 1 / 60f; if (biais < -1f && j.VitesseSol < 0.4f && t > 2) { cale++; biais = 1.3f + 0.6f * (cale % 5); }
                    j.ToucheSaut = biais > 0 && Mathf.PosMod(t, 0.8f) < 0.15f; j.Voulu = u.Normalized().Rotated(Vector3.Up, biais > 0 ? (cale % 2 == 0 ? 1.1f : -1.1f) : 0); await images(1); mange = pi.Pousse(g.Ici(j.GlobalPosition)) && s.Invite.StartsWith("E ") || s.Invite.StartsWith("E   manger") || s.Invite.StartsWith("E   filtrer") || pi.Vivres == null && pi.Repas(g.Ici(j.GlobalPosition)) != null;
                }
                j.Voulu = Vector3.Zero; j.ToucheSaut = false; if (mange && sent) { nourries++; moins = Mathf.Min(moins, s.Faim); } GD.Print($"[disette] {z} : pays à {v.Long:0} m, avertie à {de:0} de faim (« {conseil} »), flairé {sent}, {(mange ? "nourrie" : s.Faim <= 0.5f ? "MORTE" : "PERDUE")} en {t:0} s, reste {s.Faim:0}, calée {cale}"); if (!mange) GD.Print($"[disette]   arrêtée au point {q0} sur {l.Count}, à {l[q0].DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0.0} m de lui, altitude {p.Altitude(g.Ici(j.GlobalPosition)):0.0} puis {string.Join(" ", Enumerable.Range(q0, 6).Where(q => q < l.Count).Select(q => p.Altitude(l[q]).ToString("0.0")))}, corps à {j.GlobalPosition.Y - m.Sol.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0} du sol, juge {Pistes.Juge(p, v, Pistes.Durs(g, d))}, {Contre(m)}");
            }
        }
        s.Insensible = true; controle("qui suit son flair mange avant de mourir", n > 0 && nourries == n, $"{string.Join("+", s.Mangeables)} : {nourries} sur {n}, {moins:0} de faim au moins à l'arrivée {string.Join(" ; ", dit)}");
    }

    /// <summary>« --faims » : posée affamée en cinq endroits de chaque pays, ce que son flair lui montre se rejoint-il, et avant de mourir ? Comparé à ce qui est le plus près à vol d'oiseau.</summary>
    static async Task Faims(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie; var r = new Random(11); int n = 0, rien = 0, perdus = 0, detours = 0; float loin = 0, coute = 0, pire = 0; string regime = string.Join("+", s.Mangeables); GD.Print($"[faims] régime {regime}");
        foreach (var z in Biomes.Terres)
        {
            int k = 0, muets = 0, durs = 0; var longs = new List<float>(); var dit = new List<string>();
            for (int i = 0; i < 6000 && k < 8; i++)
            {
                float y = 2f * (float)r.NextDouble() - 1f, a = (float)r.NextDouble() * Mathf.Tau, c = Mathf.Sqrt(1 - y * y); var d = new Vector3(c * Mathf.Cos(a), y, c * Mathf.Sin(a)); if (p.ZoneAt(d) != z || p.Altitude(d) < 0.6f || p.Aplomb(d) < 0.8f || p.Danger(d) < 4f || g.P.Massifs.Any(q => q.Plan.Dir.DistanceTo(d) * p.Rayon < q.A)) continue;
                k++; n++; s.Insensible = true; g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await images(90); var ici = g.Ici(j.GlobalPosition);
                if (m.Pistes.Pousse(ici)) { longs.Add(0); continue; }
                // Comme dans le jeu : ce qui se sent mais ne se rejoint pas à pied ne compte pas ; une volante y va tout droit.
                var pres = m.Pistes.Repas(ici); var t1 = Time.GetTicksUsec(); var che = pres != null && j.Aisance < 1f ? m.Pistes.Montre(ici) : null; pire = Mathf.Max(pire, (Time.GetTicksUsec() - t1) / 1000f); if (che == null && j.Aisance < 1f) pres = null;
                if (pres is not { } f)
                {
                    // Rien alentour : le pays nourricier, et la faim qu'il coûte d'y marcher.
                    var t0 = Time.GetTicksUsec(); var pays = Pistes.Nourricier(p, ici, s.Mangeables.ToHashSet(), j.Aisance >= 1f, false, Pistes.Durs(g, ici)); pire = Mathf.Max(pire, (Time.GetTicksUsec() - t0) / 1000f); if (pays == null) { muets++; continue; }
                    float faut = 100f * Pistes.Cout(p, pays, ici, j.Aisance >= 1f ? Mathf.Max(3.5f, j.Marche * 1.5f) : j.Marche * 1.25f, j.Aisance >= 1f ? Mathf.Max(3.5f, j.Marche * 1.5f) : j.VitNage); coute = Mathf.Max(coute, faut); loin = Mathf.Max(loin, pays.Long); dit.Add($"pays à {pays.Long:0} m, {faut:0} de faim"); if (faut > 100f * Rythme.FaimCherche) { durs++; dit[^1] += " : TROP LOIN"; } continue;
                }
                float vol = f.d.DistanceTo(ici) * p.Rayon; if (!Droit(ici, f.d)) detours++; longs.Add(che?.Long ?? vol); loin = Mathf.Max(loin, longs[^1]);
            }
            rien += muets; perdus += durs; GD.Print($"[faims] {z} : {k} endroits, {muets} sans odeur, {durs} hors d'atteinte, chemins {string.Join(" ", longs.Select(x => x.ToString("0")))} m {string.Join(" ; ", dit)}");
        }
        controle("ce que la faim fait flairer se rejoint", rien == 0 && perdus == 0, $"{regime} : {n} endroits, {rien} sans odeur, {perdus} hors d'atteinte, {detours} où la ligne droite buterait, {loin:0} m et {coute:0} de faim au plus ; recherche {pire:0} ms au pire");
        // L'odeur vient en ligne droite : une paroi ou une eau profonde en travers égarerait.
        bool Droit(Vector3 a, Vector3 b) { float L = a.DistanceTo(b) * p.Rayon, avant = p.Altitude(a); for (float x = 1.5f; x < L - 1f; x += 1.5f) { float h = p.Altitude(a.Slerp(b, x / L)); if (h - avant > 1.6f || h < -1.2f) return false; avant = h; } return true; }
    }

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        if (OS.GetCmdlineUserArgs().Contains("--pousse=reliefs")) { await Reliefs(m, controle, images); return; }
        foreach (var o in OS.GetCmdlineUserArgs()) if (o.StartsWith("--sonde=")) { var c = o[8..].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); await Sonde(m, new Vector3(c[0], c[1], c[2]).Normalized(), controle, images); return; }
        foreach (var o in OS.GetCmdlineUserArgs()) if (o.StartsWith("--pousse=")) { var c = o[9..].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); await Pousse(m, new Vector3(c[0], c[1], c[2]).Normalized(), images); return; }
        foreach (var o in OS.GetCmdlineUserArgs()) if (o.StartsWith("--poche=")) { var c = o[8..].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); await Poche(m, new Vector3(c[0], c[1], c[2]).Normalized(), images); return; }
        foreach (var o in OS.GetCmdlineUserArgs()) if (o.StartsWith("--la=")) { var c = o[5..].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); GD.Print("[issue] " + Issue(m.Globe.P, new Vector3(c[0], c[1], c[2]).Normalized())); return; }
        if (OS.GetCmdlineUserArgs().Contains("--faims") && OS.GetCmdlineUserArgs().Contains("--marche")) { await Disette(m, controle, images); return; }
        if (OS.GetCmdlineUserArgs().Contains("--faims")) { await Faims(m, controle, images); return; }
        if (OS.GetCmdlineUserArgs().Contains("--plans")) { await Plans(m, controle, images); return; }
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie; var pi = m.Pistes; int n = 0, bu = 0, sans = 0; var rates = new List<string>(); var longs = new List<float>(); var temps = new List<float>(); float pire = 0;
        foreach (var d in Endroits(p, p.Depart, 1500f, 5, 14))
        {
            pi.Active = false; g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); s.Insensible = false; s.Faim = s.FaimMax; s.Soif = s.SoifMax; await images(30); pi.Active = true; s.Soif = s.SoifMax * 0.5f; var avant = pi.Eau;
            var t0 = Time.GetTicksUsec(); var c = Pistes.Trouve(p, g.Ici(j.GlobalPosition), false, 3); float ms = (Time.GetTicksUsec() - t0) / 1000f; pire = Mathf.Max(pire, ms); if (c == null) { sans++; continue; }
            n++; if (!await Attend(() => pi.Eau != null && pi.Eau != avant && pi.Traces > 0.9f, 900, images)) { rates.Add($"traces jamais levées, {c.Long:0} m, {pi.Etat(g.Ici(j.GlobalPosition))}"); continue; }
            // Elle suit la piste, à l'allure ordinaire, le nez au sol : le point du chemin six mètres plus loin.
            var l = pi.Eau.Pts; longs.Add(pi.Eau.Long); int k = 0, cale = 0; bool ok = false; float t = 0, biais = 0; float max = pi.Eau.Long / Mathf.Max(1f, j.Marche) * 2.2f + 30;
            for (; t < max && !ok; t += 1 / 60f)
            {
                s.Soif = Mathf.Max(s.Soif, s.SoifMax * 0.3f); s.Faim = s.FaimMax; s.Vie = s.VieMax; s.Endurance = s.EnduranceMax; var ici = g.Ici(j.GlobalPosition); while (k < l.Count - 1 && l[k].DistanceTo(ici) * p.Rayon < 5f) k++;
                var v = g.VersScene(l[k] * p.Rayon) - j.GlobalPosition; v.Y = 0; biais -= 1 / 60f;
                // Un tronc ou un rocher en travers de la piste : elle le contourne, d'un côté puis de l'autre.
                if (biais < -1f && j.VitesseSol < 0.4f && t > 2) { cale++; biais = 1.3f + 0.6f * (cale % 5); } j.ToucheSaut = biais > 0 && Mathf.PosMod(t, 0.8f) < 0.15f; j.Voulu = v.Normalized().Rotated(Vector3.Up, biais > 0 ? (cale % 2 == 0 ? 1.1f : -1.1f) : 0); await images(1); ok = s.Invite.Contains("boire");
            }
            j.Voulu = Vector3.Zero; if (ok) { bu++; temps.Add(t); } else rates.Add($"arrêtée à {l[^1].DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0} m de l'eau sur {pi.Eau.Long:0}, point {k}/{l.Count}, calée {cale} fois, altitude {p.Altitude(g.Ici(j.GlobalPosition)):0.0}, devant {p.Altitude(l[k]):0.0}, contre {Contre(m)}");
        }
        controle("les traces mènent à l'eau", n > 0 && bu >= n * 0.9f, $"{bu} sur {n}, {sans} endroit(s) sans eau à {Core.Rythme.PorteeEau:0} m ; chemins de {(longs.Count > 0 ? longs.Min() : 0):0} à {(longs.Count > 0 ? longs.Max() : 0):0} m, {(temps.Count > 0 ? temps.Average() : 0):0} s en moyenne ; recherche {pire:0} ms au pire, hors du fil du jeu ; {string.Join(" | ", rates.Take(5))}");

        // Flairer : seulement assoiffée, seulement à l'arrêt, quelques secondes.
        if (pi.Eau != null)
        {
            g.Rejoint(pi.Eau.Pts[Mathf.Max(0, pi.Eau.Pts.Count / 3)]); j.Place(Vector3.Zero, 0); s.Soif = s.SoifMax * 0.9f; s.Faim = s.FaimMax; await images(200); bool calme = pi.Odeur == Pistes.Flair.Rien; s.Soif = s.SoifMax * 0.3f; bool sent = await Attend(() => pi.Odeur == Pistes.Flair.Eau, 900, images); var c0 = pi.Source;
            int dure = 0; while (pi.Odeur != Pistes.Flair.Rien && dure < 900) { await images(1); dure++; s.Soif = s.SoifMax * 0.3f; }
            controle("à l'arrêt, elle flaire l'eau", calme && sent && dure is > 300 and < 420, $"rien quand elle n'a pas soif : {calme} ; flairée : {sent}, {dure / 60f:0.0} s, vers {c0.DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0} m");
            s.Soif = s.SoifMax; s.Faim = s.FaimMax * 0.25f; await images(30); await Attend(() => pi.Odeur != Pistes.Flair.Rien, 900, images); var r = pi.Repas(g.Ici(j.GlobalPosition)); controle("affamée, elle flaire à manger", pi.Odeur is Pistes.Flair.Sang or Pistes.Flair.Fruit || r == null, $"{pi.Odeur}, {(r is { } q ? $"{q.quoi} à {q.d.DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0} m" : "rien à manger alentour")}, bouche : {string.Join(", ", s.Mangeables)}");
            s.Soif = s.SoifMax; await images(400); controle("désaltérée, les traces s'effacent", pi.Traces < 0.05f, $"{pi.Traces:0.00}");
        }
        s.Insensible = true;
    }

    public static async Task Captures(Monde m, Func<string, bool> voulue, Func<int, Task> dessine, Action<string> enregistre)
    {
        var noms = new[] { "piste-traces", "piste-rive", "piste-loin", "piste-odeur", "piste-sang", "piste-fruit", "piste-herbe", "suintement-feu", "suintement-soufre", "suintement-desert", "suintement-dunes", "etape-ilot", "etape-1", "etape-2", "etape-3" }; if (!noms.Any(voulue) || m.Survie == null) return;
        async Task images(int n) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < n; i++) await m.ToSignal(m.GetTree(), SceneTree.SignalName.ProcessFrame); }   // rien n'est dessiné tant qu'on attend
        var g = m.Globe; var p = g.P; var j = m.Joueur; var s = m.Survie; var pi = m.Pistes; Vector3 choisi = p.Depart; float mieux = 1e9f;
        foreach (var d in Endroits(p, p.Depart, 900f, 11, 30)) if (Pistes.Trouve(p, d, false, 3) is { } c && Mathf.Abs(c.Long - 190f) - 12f * c.Autres.Count is var e && e < mieux) { mieux = e; choisi = d; }
        s.Insensible = false; g.Rejoint(choisi); j.Place(Vector3.Zero, 0); s.Soif = s.SoifMax * 0.5f; RenderingServer.RenderLoopEnabled = false; if (!await Attend(() => pi.Eau != null && pi.Traces >= 1f, 1500, images)) { GD.Print("[capture] pistes : pas d'eau"); return; }
        var l = pi.Eau.Pts; GD.Print($"[capture] pistes : {pi.Eau.Long:0} m jusqu'à l'eau, {pi.Eau.Autres.Count} autres pistes, {pi.Eau.Pas.Length} empreintes, {p.ZoneAt(pi.Eau.But)}");
        GD.Print($"[capture] pistes : départ {choisi}"); Vector3 Sur(float reste) { float f = 0; for (int i = l.Count - 1; i > 0; i--) { f += l[i].DistanceTo(l[i - 1]) * p.Rayon; if (f >= reste) return l[i - 1]; } return l[0]; }
        async Task Vue(string nom, Vector3 ou, Vector3 vers, float dist, float tangage, float cote, Func<Task> avant = null)
        {
            if (!voulue(nom)) return; m.Hud.EffaceDecouverte(); g.Rejoint(ou, vers); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = cote; m.Cam.Tangage = tangage; m.Cam.Distance = dist; m.Ambiance.Suit(g, Vector3.Zero, 0, true); s.Vie = s.VieMax;
            RenderingServer.RenderLoopEnabled = false; s.Soif = s.SoifMax * 0.5f; s.Faim = s.FaimMax; await images(150); if (avant != null) await avant(); await dessine(5); enregistre(nom); GD.Print($"[capture] {nom} : traces {pi.Traces:0.0}, odeur {pi.Odeur}, but à {pi.Eau.But.DistanceTo(g.Ici(j.GlobalPosition)) * p.Rayon:0} m");
        }
        async Task Sent(float soif, float faim) { await Attend(() => pi.Odeur == Pistes.Flair.Rien, 900, images); s.Soif = s.SoifMax * soif; s.Faim = s.FaimMax * faim; bool la = await Attend(() => pi.Odeur != Pistes.Flair.Rien, 900, images); GD.Print($"[capture] flair : {la}, {pi.Odeur}, invite « {s.Invite} », repas {pi.Repas(g.Ici(j.GlobalPosition))?.quoi}, faim {s.Faim:0}, vitesse {j.VitesseSol:0.00}"); await images(150); }
        await Vue("piste-traces", Sur(90), Sur(60), 5f, 0.30f, 0.12f); await Vue("piste-rive", Sur(17), pi.Eau.But, 6f, 0.30f, -0.3f); await Vue("piste-loin", Sur(110), pi.Eau.But, 6f, -0.06f, 0.25f);
        await Vue("piste-odeur", Sur(70), Sur(45), 5.5f, 0.24f, 0.2f, () => Sent(0.3f, 1f));
        foreach (var (nom, r) in new[] { ("piste-sang", "proie"), ("piste-fruit", "fruit") }) if (voulue(nom) && s.Mangeables.Contains(r)) { var d = pi.Repas(g.Ici(j.GlobalPosition)) is { } q ? q.d : Sur(45); await Vue(nom, Sur(70), d, 5.5f, 0.24f, 0.2f, () => Sent(1f, 0.25f)); }
        // Au désert ou dans la neige, l'odeur de l'herbe lointaine, pour qui ne mange que cela.
        if (voulue("piste-herbe") && !s.Mangeables.Contains("proie"))
        {
            var r = new Random(4); for (int i = 0; i < 4000; i++)
            {
                float y = 2f * (float)r.NextDouble() - 1f, a = (float)r.NextDouble() * Mathf.Tau, c = Mathf.Sqrt(1 - y * y); var d = new Vector3(c * Mathf.Cos(a), y, c * Mathf.Sin(a)); if (p.ZoneAt(d) != Zone.Desert || p.Altitude(d) < 1f || p.Aplomb(d) < 0.95f || Pistes.Nourricier(p, d, s.Mangeables.ToHashSet(), false, false, null) is not { Long: > 90f } h) continue;
                await Vue("piste-herbe", d, h.Pts[Mathf.Min(h.Pts.Count - 1, 8)], 5.5f, 0.24f, 0.2f, () => Sent(1f, 0.3f)); GD.Print($"[capture] piste-herbe : {pi.Vivres?.Long:0} m, {m.Aventure?.Guide?.Conseil}"); break;
            }
        }
        // L'eau des pays secs, vue de sa berge.
        foreach (var (nom, z) in new[] { ("suintement-feu", Zone.Feu), ("suintement-soufre", Zone.Soufre), ("suintement-desert", Zone.Desert) })
        {
            if (!voulue(nom)) continue; var q = p.Suintements.Where(x => p.RegionAt(x.Dir).Zone == z).OrderBy(x => x.Dir.DistanceTo(p.Depart)).FirstOrDefault(); if (q.Bord <= 0) { GD.Print($"[capture] {nom} : aucun sur cette planète"); continue; }
            var pl = new Plan(q.Dir, p.Rayon); await Vue(nom, pl.De(new Vector2(q.Eau + 7f, 0)), q.Dir, 7f, 0.26f, 0.35f);
        }
        // Entre les dunes : posée en dernier, là où rien n'était assez plat. On la regarde du côté ouvert.
        if (voulue("suintement-dunes") && p.Suintements.Where(x => p.RegionAt(x.Dir).Zone == Zone.Desert).LastOrDefault() is { Bord: > 0 } du)
        {
            var pl = new Plan(du.Dir, p.Rayon); var o = Enumerable.Range(0, 24).Select(k => pl.De(Vector2.Right.Rotated(k * Mathf.Tau / 24) * (du.Bord + 4f))).MinBy(p.Altitude); await Vue("suintement-dunes", o, du.Dir, 9f, 0.3f, 0.2f);
        }
        // Les lieux des derniers âges : celui qui a fait son îlot, et trois autres.
        var loin = p.Lieux.Skip(p.Lieux.Count - Rythme.LieuxSuivants).ToList(); int rang = 0;
        foreach (var x in loin.Where(x => p.RegionAt(x.Dir).Zone == Zone.Marais).OrderBy(x => x.Altitude).Take(1).Select(x => ("etape-ilot", x)).Concat(loin.Where(x => p.RegionAt(x.Dir).Zone != Zone.Marais).Take(3).Select(x => ($"etape-{++rang}", x))).ToList())
        {
            var pl = new Plan(x.Item2.Dir, p.Rayon); GD.Print($"[capture] {x.Item1} : {x.Item2.Nom}, {x.Item2.Genre}, {p.RegionAt(x.Item2.Dir).Zone}, altitude {x.Item2.Altitude:0.0}"); var o = Enumerable.Range(0, 24).Select(k => pl.De(Vector2.Right.Rotated(k * Mathf.Tau / 24) * (x.Item2.Emprise * 1.5f + 6f))).Where(q => p.Altitude(q) > 0.3f).DefaultIfEmpty(x.Item2.Dir).First(); await Vue(x.Item1, o, x.Item2.Dir, 11f, 0.22f, 0.25f);
        }
        s.Insensible = true;
    }
}
