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

    /// <summary>Hauteur de roche au-dessus d'un point (m) ; nulle à l'air libre.</summary>
    static float Roche(Joueur j, Vector3 o) { var r = j.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(o + Vector3.Up * 80f, o - Vector3.Up * 5f, 1)); return r.Count > 0 ? ((Vector3)r["position"]).Y - o.Y : 0; }
    static float Plat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var v = m.Sauvages; var s = m.Survie; if (v == null || s == null || !m.Ambiance.Heures.Active) { controle("prédation", false, "il faut « --cycle », la faune et la survie"); return; }
        int blocs = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--blocs=")) is { } o ? int.Parse(o[8..]) : 24; const int Duree = 3 * 60; var hasard = new Random(11); float R(float a, float b) => a + (b - a) * (float)hasard.NextDouble();
        s.Insensible = false; v.Actives = true; v.Repit = 0; if (v.Maitre is { } grand) grand.Ecarte = true; Meteo.Impose = (Temps.Clair, 0);
        // Des lieux de terre ferme à une quarantaine de mètres d'un nid de chasseurs, les plus proches du berceau d'abord : ailleurs, personne ne vient.
        var lieux = new List<Vector3>(); var meutes = v.Nids.Where(n => n.E.Chasse && n.E.Regime == Regime.Carnivore && n.E.Pays != Zone.Mer && n.Sol == null && !n.E.Unique).OrderBy(n => n.Dir.DistanceTo(p.Depart)).ToList();
        foreach (var n in meutes) for (int i = 0; i < 40 && lieux.Count < blocs; i++) { var b = Planete.Base(n.Dir); float a = R(0, Mathf.Tau), l = R(35, 45) / p.Rayon; var d = (n.Dir + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized(); if (p.Altitude(d) > 0.8f && !Biomes.Special(p.ZoneAt(d)) && lieux.All(q => q.AngleTo(d) * p.Rayon > 60f)) { lieux.Add(d); GD.Print($"[essai]   {lieux.Count} : {n.E.Nom} ({n.Effectif}), {Biomes.Nom(p.ZoneAt(d))}, à {d.AngleTo(p.Depart) * p.Rayon:0} m du berceau"); break; } }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--lieu=")) is { } l0) { await Coince(lieux[int.Parse(l0[7..]) - 1]); return; }
        var comptes = new[] { new Compte(), new Compte() }; Compte c = null; void Tombe(Sauvage b, bool moi) { if (!moi && c != null && b.E.Regime == Regime.Herbivore) c.Proies++; } v.Tuee += Tombe;
        for (int n = 0; n < lieux.Count; n++) for (int k = 0; k < 2; k++)
        {
            // Une fois sur deux la nuit passe d'abord.
            int nuit = (n + k) % 2; Heures.Imposee = nuit == 1 ? 0f : 12f; c = comptes[nuit]; int avant = c.Approches, coups0 = c.Morsures, chasseurs = 0; float chemin = 0; hasard = new Random(100 + n);
            // Jamais dans le talus d'une mésa : une bête posée dans la roche n'en sort pas, et fausse la mesure.
            async Task Arrive() { var o = Planete.Base(lieux[n]); for (int e = 0; e < 10; e++) { g.Rejoint((lieux[n] + (o.X * Mathf.Cos(e * 2.4f) + o.Z * Mathf.Sin(e * 2.4f)) * (6f * e / p.Rayon)).Normalized()); j.Place(Vector3.Zero, 0); m.Cam.Cadre(j, g); await images(5); if (Roche(j, j.GlobalPosition) < 0.8f) return; } }
            await Arrive();
            var but = lieux[n]; float pause = 0, vie = s.Vie, voit = nuit == 1 ? 14f : 22f; var suivent = new Dictionary<Sauvage, int>();
            for (int t = 0; t < Duree * 6; t++)
            {
                await images(10); if (s.Mort) { c.Morts += s.CauseMort.StartsWith("Abattue") ? 1 : 0; await images(60); m.Hud.Emet(); await Arrive(); vie = s.Vie; suivent.Clear(); continue; }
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
        void Triangles(Vector3 o)
        {
            GD.Print($"[essai]     peut monter : {!j.TestMove(j.GlobalTransform, Vector3.Up * 0.3f)}, peut avancer : {!j.TestMove(j.GlobalTransform, Vector3.Back * 0.3f)}");
            foreach (var cs in g.FindChildren("*", "CollisionShape3D", true, false).OfType<CollisionShape3D>())
            {
                if (cs.Shape is not ConcavePolygonShape3D cp) { if (cs.GlobalPosition.DistanceTo(o) < 4f) GD.Print($"[essai]     forme {cs.Shape?.GetType().Name} {cs.GetParent().GetPath()} à {cs.GlobalPosition.DistanceTo(o):0.00} m"); continue; }
                var d = cp.Data; var x = cs.GlobalTransform;
                if (!cs.GetParent().IsInGroup("sol") && d.Length > 0)
                {
                    var tout = new Aabb(x * d[0], Vector3.Zero); foreach (var q in d) tout = tout.Expand(x * q);
                    if (tout.Grow(1f).HasPoint(o))
                    {
                        GD.Print($"[essai]     corps {cs.GetParent().GetPath()} : {d.Length / 3} triangles, de {tout.Position - o:0.0} à {tout.End - o:0.0}, {cs.GetParent().GetChildCount()} formes, envers {cp.BackfaceCollision}");
                        foreach (var (nom, ids) in new[] { ("mésa", g.Catalogue.Mesas), ("petite mésa", g.Catalogue.MesasPetites), ("pic", g.Catalogue.Pics), ("basalte", g.Catalogue.Basaltes), ("basalte noir", g.Catalogue.BasaltesNoirs) }) foreach (int id in ids)
                            if (g.Catalogue.Tous[id].Bois.V.Count == d.Length) GD.Print($"[essai]       c'est une {nom} de {g.Catalogue.Tous[id].RayonTronc:0} m de rayon, axe à {Plat(cs.GlobalPosition, o):0.0} m");
                    }
                }
                for (int i = 0; i + 2 < d.Length; i += 3)
                {
                    Vector3 a = x * d[i], b = x * d[i + 1], c = x * d[i + 2]; var bo = new Aabb(a, Vector3.Zero).Expand(b).Expand(c).Grow(0.6f); if (!bo.HasPoint(o)) continue;
                    var nn = (b - a).Cross(c - a); float grand = Mathf.Max(a.DistanceTo(b), Mathf.Max(b.DistanceTo(c), c.DistanceTo(a)));
                    GD.Print($"[essai]     triangle {i / 3} de {cs.GetParent().GetPath()} ({string.Join(",", cs.GetParent().GetGroups())}) : aire {nn.Length() / 2:0.00000}, côté {grand:0.00}, hauteur {nn.Length() / Mathf.Max(grand, 1e-6f):0.0000}, normale {nn.Normalized():0.00}, {a - o:0.00} {b - o:0.00} {c - o:0.00}");
                }
            }
        }

        // « --lieu=20 » : pourquoi la bête n'avance-t-elle pas ici ? Huit directions, et ce qu'elle touche.
        async Task Coince(Vector3 d)
        {
            var b = Planete.Base(d); v.Actives = false; s.Insensible = true; float lon = Mathf.RadToDeg(Mathf.Atan2(d.Z, d.X)), lat = Mathf.RadToDeg(Mathf.Asin(d.Y));
            GD.Print($"[essai]   direction ({d.X:0.0000}, {d.Y:0.0000}, {d.Z:0.0000}), longitude {lon:0.0}°, latitude {lat:0.0}° ; {Biomes.Nom(p.ZoneAt(d))}, altitude {p.Altitude(d):0.0} m, aplomb {p.Aplomb(d):0.00}, danger {p.Danger(d):0.0} ; massif {(g.Dedans(g.VersScene(d * (p.Rayon + p.Altitude(d))) + Vector3.Up * 0.5f)):0.00}");
            foreach (var li in p.Lieux.OrderBy(x => x.Dir.DistanceTo(d)).Take(3)) GD.Print($"[essai]   lieu proche : {li.Genre} à {li.Dir.AngleTo(d) * p.Rayon:0.0} m, emprise {li.Emprise:0.0}");
            for (int k = 0; k < 8; k++)
            {
                g.Rejoint(d); j.Place(Vector3.Zero, 0); await images(20); var de = g.Ici(j.GlobalPosition); var y0 = j.GlobalPosition.Y; var dir = Vector3.Forward.Rotated(Vector3.Up, k * Mathf.Pi / 4); j.Sprint = true; var touche = new Dictionary<string, int>();
                for (int i = 0; i < 180; i++) { j.Voulu = dir; await images(1); if (k is 1 or 4 && i % 15 == 14) GD.Print($"[essai]     t{i} : à {g.Ici(j.GlobalPosition).AngleTo(de) * p.Rayon:0.00} m, y {j.GlobalPosition.Y:0.00} (sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y):0.00}), vitesse {j.VitesseSol:0.0}, course {j.Course:0.0}, veloc {j.Velocity}, retenue {j.Retenu}, coincée {j.Coincee}, mur {j.IsOnWall()}, sol {j.IsOnFloor()}, eau {j.ProfondeurEau:0.0}, forme {j.PeutSprinter}, contacts {string.Join(" ", Enumerable.Range(0, j.GetSlideCollisionCount()).Select(q => j.GetSlideCollision(q)).Select(h => $"{h.GetNormal():0.00}@{h.GetPosition() - j.GlobalPosition:0.00}"))}"); for (int c = 0; c < j.GetSlideCollisionCount(); c++) { var h = j.GetSlideCollision(c); string nom = $"{(h.GetCollider() as Node)?.GetPath()} ny {h.GetNormal().Y:0.0}"; touche[nom] = touche.GetValueOrDefault(nom) + 1; } }
                if (k is 1 or 4) Triangles(j.GlobalPosition);
                GD.Print($"[essai]   {k * 45}° : {g.Ici(j.GlobalPosition).AngleTo(de) * p.Rayon:0.0} m en 3 s, départ à {y0:0.0}, sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0}, au sol {j.IsOnFloor()}, nage {j.Nage} ; touche {string.Join(" | ", touche.OrderByDescending(x => x.Value).Take(4).Select(x => $"{x.Key} ×{x.Value}"))}");
            }
            // Et en venant à pied du dehors ? Droit sur elle depuis 32 m, puis on repart d'où l'on vient. Les départs pris dans la roche ne comptent pas.
            int pris = 0, venus = 0; var u = b.X; var w = b.Z; g.Rejoint(d); j.Place(Vector3.Zero, 0); await images(20); GD.Print($"[essai]   au point même, {Roche(j, j.GlobalPosition):0.0} m de roche au-dessus des pattes");
            for (int k = 0; k < 32; k++)
            {
                float an = k * Mathf.Tau / 32; var de = (d + (u * Mathf.Cos(an) + w * Mathf.Sin(an)) * (32f / p.Rayon)).Normalized(); g.Rejoint(de, d); j.Place(Vector3.Zero, 0); await images(20);
                if (Roche(j, j.GlobalPosition) > 0.8f) { GD.Print($"[essai]     de {an:0.0} rad : départ sous {Roche(j, j.GlobalPosition):0.0} m de roche, écarté"); continue; }
                venus++; j.Sprint = true; for (int i = 0; i < 480; i++) { var c = g.VersScene(d * p.Rayon) - j.GlobalPosition; c.Y = 0; j.Voulu = c.Normalized(); await images(1); }
                float approche = Plat(g.VersScene(d * p.Rayon), j.GlobalPosition), dessus = Roche(j, j.GlobalPosition), haut = j.GlobalPosition.Y - g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z); bool libre = !j.TestMove(j.GlobalTransform, Vector3.Up * 0.3f); var recul = g.Ici(j.GlobalPosition);
                for (int i = 0; i < 240; i++) { var c = g.VersScene(de * p.Rayon) - j.GlobalPosition; c.Y = 0; j.Voulu = c.Normalized(); await images(1); }
                float fait = g.Ici(j.GlobalPosition).AngleTo(recul) * p.Rayon; if (fait < 4f) pris++; GD.Print($"[essai]     de {an:0.0} rad : arrivée à {approche:0.0} m du point, {haut:0.0} m au-dessus du sol, {dessus:0.0} m de roche au-dessus, libre {libre}, puis {fait:0.0} m en repartant 4 s");
            }
            controle("on ne s'y coince pas en marchant", pris == 0, $"{pris} sur {venus}");
            j.Voulu = Vector3.Zero; j.Sprint = false;
        }
    }

    /// <summary>« --volet=arrivees » : le point choisi sur le globe, ou le départ conseillé, tombe-t-il dans le talus d'un grand relief ? Une bête posée dans la roche n'en sort pas.</summary>
    public static async Task Arrivees(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var cat = m.Globe.Catalogue; m.Sauvages.Actives = false; await images(1);
        List<(Vector3 o, float r)> Reliefs(Planete p, int f, int a, int b) => Semeur.SemeGrands(p, cat, f, a, b, null).s.Obstacles.Where(o => cat.Tous[o.Item1] is { Concave: true, RayonTronc: >= 4 }).Select(o => (o.Item2.Origin, cat.Tous[o.Item1].RayonTronc)).ToList();
        static bool Dedans(Vector3 a, List<(Vector3 o, float r)> l) => l.Any(x => x.o.DistanceTo(a) < x.r * 2.1f);
        // Point choisi exprès sur le talus d'un relief : la même parcelle, semée de nouveau, doit s'en écarter.
        var p = m.Globe.P; var garde = p.Param.Arrivee; int essais = 0, pris = 0; var rng = new Random(5);
        for (int e = 0; e < 1500 && essais < 40; e++)
        {
            int f = rng.Next(6), a = rng.Next(p.NP), b = rng.Next(p.NP); p.Param.Arrivee = null; var avant = Reliefs(p, f, a, b); if (avant.Count == 0) continue;
            var (o, r) = avant[0]; var ba = Planete.Base(o.Normalized()); p.Param.Arrivee = (o + ba.X * r * 1.2f).Normalized(); var ici = p.Sol(p.Sauf(p.Param.Arrivee.Value));
            if (p.Hauteur(p.Param.Arrivee.Value) < 0.3f) continue;   // au fond de l'eau : on n'y arrive pas
            essais++; var reste = Reliefs(p, f, a, b); if (Dedans(ici, reste)) { pris++; GD.Print($"[essai]     encore pris : relief de {r:0} m, {Biomes.Nom(p.ZoneAt(o.Normalized()))}, altitude {p.Hauteur(o.Normalized()):0.0} m ; restent {string.Join(", ", reste.Select(x => $"{x.r:0} m à {x.o.DistanceTo(ici):0}"))}"); } if (e % 20 == 0) await images(1);
        }
        p.Param.Arrivee = garde; controle("le point choisi reste à l'air libre", pris == 0 && essais > 10, $"{pris} dans la roche sur {essais} points choisis sur un talus");
        int mal = 0; string ou = "";
        for (int g = 1; g <= 30; g++)
        {
            var q = new Planete(ParamPlanete.Hasard(g)); var d = q.Sol(q.Depart); var pres = new List<(Vector3, float)>(); var vues = new HashSet<(int, int, int)>(); var ba = Planete.Base(q.Depart);
            for (int f = 0; f < 6; f++) for (int a = 0; a < q.NP; a++) for (int b = 0; b < q.NP; b++) if (q.Centre(f, a, b).DistanceTo(q.Depart) * q.Rayon < 110f) pres.AddRange(Reliefs(q, f, a, b));
            if (Dedans(d, pres)) { mal++; ou += $" {g}"; } await images(1);
        }
        controle("le départ conseillé reste à l'air libre", mal == 0, $"{mal} dans la roche sur 30 planètes{ou}");
    }

    /// <summary>Durées (h) d'une nuit et d'un jour pour qui ne bouge pas.</summary>
    const float Nuitee = 13.2f / 60, Journee = 20.9f / 60;
    static string Dit(Compte c) => $"{c.Heures:0.00} h : {T(c.Approches, c)} approches/h, {T(c.Morsures, c)} coups/h, {T(c.Morts, c)} morts/h, {T(c.Proies, c)} proies tuées/h";
    static string T(int n, Compte c) => $"{n / c.Heures:0.0} ±{Mathf.Sqrt(Mathf.Max(1, n)) / c.Heures:0.0}";
}
