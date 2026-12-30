using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Contrôle des montagnes creuses : le réseau d'abord (recette), puis la traversée à pied (« --volet=creux »).</summary>
public static class EssaisCreux
{
    /// <summary>Chaque massif : trois entrées au moins, cinq à neuf salles, deux issues partout, tout relié, assez de roche au-dessus.</summary>
    public static void Recette(Planete p, Action<bool, string> V)
    {
        V(p.Massifs.Count is >= 1 and <= 3, $"{p.Massifs.Count} montagne(s) creuse(s)");
        foreach (var m in p.Massifs)
        {
            string nom = p.Regions[m.Region].Nom; float haut = 0; for (int i = 0; i < 1600; i++) { float a = i * 2.4f; haut = Mathf.Max(haut, p.Altitude(m.Plan.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.2f * Mathf.Sqrt(i)))); }
            V(haut is > 38f and < 76f, $"{nom} : sommet à {haut:0} m"); V(m.Plan.Dir.DistanceTo(p.Depart) * p.Rayon > m.A + 40f, $"{nom} : trop près du départ");
            V(m.Entrees.Count >= 3 && m.Salles.Count is >= 5 and <= 9, $"{nom} : {m.Entrees.Count} entrées, {m.Salles.Count} salles"); if (m.Entrees.Count == 0) continue;
            for (int k = 0; k < m.Salles.Count; k++) { int n = m.Galeries.Count(g => g.De == k || g.Vers == k); V(n >= 2, $"{nom} : salle {k}, {n} issue(s)"); }
            var e = new Entrailles(p, m); var vus = new HashSet<(int, int)>(); var file = new Queue<(int, int)>(); const float c = 1.5f; (int, int) Case(Vector2 q) => (Mathf.RoundToInt(q.X / c), Mathf.RoundToInt(q.Y / c));
            file.Enqueue(Case(m.Entrees[0].G.P[2])); vus.Add(file.Peek());
            while (file.Count > 0) { var (x, y) = file.Dequeue(); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var q = (x + dx, y + dy); if (e.Libre(new Vector2(q.Item1, q.Item2) * c) > 0.7f && vus.Add(q)) file.Enqueue(q); } }
            bool Vu(Vector2 q) { var (x, y) = Case(q); for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) if (vus.Contains((x + i, y + j))) return true; return false; }
            V(m.Salles.All(s => Vu(s.P)) && m.Entrees.All(o => Vu(o.G.P[2])), $"{nom} : réseau coupé");
            int jour = m.Entrees.Count(o => e.EnVue(m.Grande.P, o.G.P[1])); if (jour > 0 || m.LacR <= 0 || !m.AUnAtelier) GD.Print($"[creux] {nom} : {jour} bouche(s) en vue de la grande salle, lac {m.LacR:0.0} m, atelier {m.AUnAtelier}, {m.Tanieres.Count} tanières"); V(m.AUnAtelier, $"{nom} : pas d'atelier"); V(m.Tanieres.Count >= 2, $"{nom} : {m.Tanieres.Count} tanière(s)");
            int mince = 0; foreach (var g in m.Galeries) for (int i = 0; i < g.P.Count; i++) if (g.S[i] > 28f && m.Lit(g.P[i], out var cp) && p.Altitude(m.Plan.De(g.P[i])) < cp.Voute + 1.5f) mince++; V(mince == 0, $"{nom} : roche trop mince en {mince} points");
            foreach (var o in m.Entrees) V(p.Altitude(o.Dir) is > 2f and < 12f && p.Altitude(m.Plan.De(o.P - o.U * 9f)) > 1f, $"{nom} : entrée à {p.Altitude(o.Dir):0.0} m, devant {p.Altitude(m.Plan.De(o.P - o.U * 9f)):0.0} m");
        }
    }

    /// <summary>Entre par une porte, traverse la montagne à pied et ressort par une autre ; vérifie sols, voûtes, caméra, gabarit et vol.</summary>
    public static async Task Lance(Monde mo, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; var p = g.P; var j = mo.Joueur; if (mo.Sauvages != null) { mo.Sauvages.Actives = false; foreach (var s in mo.Sauvages.Betes) s.Corps.CollisionLayer = 0; /* figées, elles barreraient les boyaux */ } int n0 = p.Massifs.Count; if (n0 == 0) { controle("montagne creuse", false, "aucune"); return; }
        var m = p.Massifs.OrderBy(o => o.Plan.Dir.DistanceTo(p.Depart)).First(); GD.Print($"[essai]       {p.Regions[m.Region].Nom} : {m.Salles.Count} salles, {m.Entrees.Count} entrées ; bête : {2 * j.GabaritLarge:0.0} m de large, {j.GabaritHaut:0.0} m de haut (corps {j.HauteurCorps:0.0}, sommet {j.Sommet:0.0})");
        DehorsInchange(p, g, controle);
        await Surfaces(mo, m, controle, images); await Seuils(mo, m, controle, images);
        bool Tient(Galerie q) => q.L.Min() * Joueur.Jeu > j.GabaritLarge && q.H.Min() * 0.94f > j.GabaritHaut; bool petite = m.Galeries.All(Tient);
        // Une petite bête passe partout : elle prend les boyaux. Une grande va de porte principale en porte principale, par la grande salle.
        var portes = petite ? m.Entrees.OrderBy(e => e.Principale).ToList() : m.Entrees.Where(e => e.Principale).ToList(); var chemin = Chemin(m, portes[0], portes[^1], petite ? null : q => q.Large);
        await Traverse(mo, m, chemin, petite ? "traversée par les boyaux" : "traversée par la grande salle", controle, images);
        if (petite) await Traverse(mo, m, Chemin(m, m.Entrees[0], m.Entrees[1], q => q.Large), "traversée par la grande salle", controle, images);
        await Etroit(mo, m, controle, images);
        if (j.Aisance >= 1f) await Vole(mo, m, controle, images);
        // Une bête restée dehors, sur la montagne, n'atteint pas celle qui passe dessous.
        g.Rejoint(m.Plan.De(m.Grande.P)); float dehors = g.HeightAt(0, 0); controle("la roche sépare", g.Separe(new Vector3(0, dehors + 0.5f, 0), new Vector3(0, m.Grande.F + 0.5f, 0)) && !g.Separe(new Vector3(0, 2f, 0), new Vector3(3, 2.5f, 0)), $"dehors {dehors:0} m, dedans {m.Grande.F:0.0} m");
    }

    /// <summary>Partout ailleurs que dans une galerie ou devant sa bouche, le sol à deux étages rend exactement l'ancien.</summary>
    static void DehorsInchange(Planete p, Globe g, Action<string, bool, string> controle)
    {
        int n = 0, ecarts = 0, bouches = 0; const int N = 5000; var r = new Random(5);
        var dirs = Enumerable.Range(0, N).Select(i => { float y = 1 - 2 * (i + 0.5f) / N, a = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); return new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h); }).ToList();
        foreach (var m in p.Massifs) for (int i = 0; i < 4000; i++) dirs.Add(m.Plan.De(new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * m.A * 1.15f * Mathf.Sqrt(i / 4000f)));
        foreach (var d in dirs)
        {
            float h = p.Marche(d); var m = p.MassifPres(d, out var q); if (m != null && m.EntreePres(q, 0f) != null) { bouches++; continue; }
            foreach (float y in new[] { -0.34f, 0f, 0.4f, 3f, 30f }) { n++; if (p.Altitude(d, h + y) != h || p.Voute(d, h + y) < 1e5f) ecarts++; }
        }
        // Et vu de la scène, là où marche le joueur.
        foreach (var d in dirs.Where((_, i) => i % 160 == 0)) { if (p.PercePres(d, 60f)) continue; g.Rejoint(d, null, false); for (int i = 0; i < 12; i++) { float x = Mathf.Cos(i * 2.4f) * i * 1.5f, z = Mathf.Sin(i * 2.4f) * i * 1.5f, h = g.HeightAt(x, z); n++; if (g.HeightAt(x, z, h) != h || g.Dedans(new Vector3(x, h, z)) != 0 || g.Boyau(new Vector3(x, h, z), out _)) ecarts++; } }
        controle("hors des galeries, rien ne change", ecarts == 0, $"{ecarts} écart(s) sur {n} mesures, {bouches} points devant une bouche laissés de côté");
    }

    /// <summary>Sol annoncé et sol solide coïncident ; la voûte est là où on la dit ; aucun trou.</summary>
    static async Task Surfaces(Monde mo, Massif m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; int n = 0, trous = 0, percees = 0, faux = 0; float pire = 0, pireV = 0; string ou = "";
        var pts = m.Galeries.SelectMany(q => Enumerable.Range(0, q.P.Count / 5).Select(i => q.P[i * 5 + 2])).Concat(m.Salles.Select(s => s.P + new Vector2(s.R * 0.5f, 0))).ToList();
        foreach (var c in pts)
        {
            g.Rejoint(m.Plan.De(c)); await images(2); var e = mo.GetWorld3D().DirectSpaceState; m.Lit(c, out var cp);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f, l = 0.9f * Mathf.Sqrt(i), x = Mathf.Cos(a) * l, z = Mathf.Sin(a) * l, h = g.HeightAt(x, z, cp.F + 1f); if (!g.Boyau(new Vector3(x, h + 1f, z), out var b) || b.Paroi < 0.9f) continue; n++;
                using var q1 = PhysicsRayQueryParameters3D.Create(new Vector3(x, h + 1.3f, z), new Vector3(x, h - 2f, z), 1); var t = e.IntersectRay(q1); if (t.Count == 0) { trous++; continue; }
                float q = Mathf.Abs(t["position"].AsVector3().Y - h); if (q > 0.3f) faux++; if (q > pire && q < 0.9f) { pire = q; ou = $"profondeur {b.Profond:0}"; }
                using var q2 = PhysicsRayQueryParameters3D.Create(new Vector3(x, h + 1.6f, z), new Vector3(x, h + 60f, z), 1); var v = e.IntersectRay(q2); float dit = g.Plafond(x, z, h + 1f); if (v.Count == 0) { if (b.Profond > 12f) percees++; continue; }
                if (dit < 1e5f) pireV = Mathf.Max(pireV, dit - v["position"].AsVector3().Y);
            }
        }
        controle("sols et voûtes", trous == 0 && percees == 0 && faux <= n / 60, $"{n} points, {faux} à plus de 0,30 m (roche tombée comprise), {trous} trou(s) au sol, {percees} à la voûte, pire écart au sol {pire:0.00} m ({ou}), voûte annoncée trop haut de {pireV:0.0} m au plus");
    }

    /// <summary>De la prairie au premier noir, le passage est d'un seul tenant : ni marche, ni obstacle en travers.</summary>
    static async Task Seuils(Monde mo, Massif m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; float marche = 0; int barres = 0; string ou = ""; var u3 = new PhysicsShapeQueryParameters3D { CollisionMask = 1, Shape = new SphereShape3D { Radius = 0.8f }, Exclude = new Godot.Collections.Array<Rid> { mo.Joueur.GetRid() } };
        foreach (var o in m.Entrees)
        {
            ou += $" [bouche {o.P}, {o.Principale}]"; g.Rejoint(m.Plan.De(o.P)); mo.Joueur.Place(Vector3.Zero, 0); await images(3); var e = mo.GetWorld3D().DirectSpaceState; float avant = float.NaN;
            for (float s = -17f; s < 8f; s += 0.2f)
            {
                var p = VersScene(g, m, o.P + o.U * s); float h = g.HeightAt(p.X, p.Z, o.Alt + 1f); using var q = PhysicsRayQueryParameters3D.Create(new Vector3(p.X, h + 2.5f, p.Z), new Vector3(p.X, h - 2f, p.Z), 1); q.Exclude = u3.Exclude; var t = e.IntersectRay(q); if (t.Count == 0) { avant = float.NaN; barres++; ou += $" trou à {s:0.0} m"; continue; }
                float y = t["position"].AsVector3().Y; if (!float.IsNaN(avant) && Mathf.Abs(y - avant) > marche) { marche = Mathf.Abs(y - avant); ou += $" {marche:0.00} m à {s:0.0} m ({(t["collider"].AsGodotObject() as Node)?.GetGroups().FirstOrDefault()}, annoncé {h - y:0.00})"; } avant = y;
                u3.Transform = new Transform3D(Basis.Identity, new Vector3(p.X, h + 1.35f, p.Z)); if (e.IntersectShape(u3, 1) is { Count: > 0 } c) { barres++; ou += $" obstacle à {s:0.0} m : {(c[0]["collider"].AsGodotObject() as Node)?.GetGroups().FirstOrDefault()}/{(c[0]["collider"].AsGodotObject() as Node)?.Name}"; }
            }
        }
        controle("seuils", marche < 0.28f && barres == 0, $"{m.Entrees.Count} bouches, plus forte marche {marche:0.00} m en 20 cm, {barres} point(s) barrés{(barres > 0 || marche >= 0.28f ? " :" + ou[..Mathf.Min(ou.Length, 600)] : "")}");
    }

    /// <summary>Suite de points d'une entrée à l'autre, par les galeries permises.</summary>
    static List<Vector2> Chemin(Massif m, Entree a, Entree b, Func<Galerie, bool> permis)
    {
        var vient = new Dictionary<int, (int, Galerie)> { [a.G.Vers] = (-1, null) }; var file = new Queue<int>(); file.Enqueue(a.G.Vers);
        while (file.Count > 0) { int s = file.Dequeue(); foreach (var g in m.Galeries) { if (g.De < 0 || permis?.Invoke(g) == false || permis == null && g.Large) continue; int o = g.De == s ? g.Vers : g.Vers == s ? g.De : -1; if (o >= 0 && vient.TryAdd(o, (s, g))) file.Enqueue(o); } }
        if (!vient.ContainsKey(b.G.Vers)) return permis == null ? Chemin(m, a, b, _ => true) : null;
        var suite = new List<List<Vector2>>(); for (int s = b.G.Vers; vient[s].Item2 is { } g; s = vient[s].Item1) { var l = g.P.ToList(); if (g.De == s) l.Reverse(); suite.Add(l); } suite.Reverse();
        var r = new List<Vector2> { a.P - a.U * 14f, a.P - a.U * 5f }; r.AddRange(a.G.P); foreach (var l in suite) r.AddRange(l); r.AddRange(Enumerable.Reverse(b.G.P)); r.Add(b.P - b.U * 6f); r.Add(b.P - b.U * 15f); return r;
    }

    /// <summary>D'un bord à l'autre d'une salle en gardant ses flancs loin des piliers, comme le ferait un joueur ; nul : ça ne passe pas.</summary>
    static List<Vector2> Contourne(Massif m, Vector2 a, Vector2 b, float marge)
    {
        const float pas = 1.5f; var vient = new Dictionary<(int, int), (int, int)>(); var file = new Queue<(int, int)>(); (int, int) o = (0, 0); vient[o] = o; file.Enqueue(o); var u = (b - a).Normalized(); var v = u.Orthogonal(); Vector2 P((int x, int y) c) => a + (u * c.x + v * c.y) * pas; int but = Mathf.RoundToInt(a.DistanceTo(b) / pas);
        while (file.Count > 0) { var c = file.Dequeue(); if (c == (but, 0)) break; foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 0) }) { var n = (c.Item1 + dx, c.Item2 + dy); var q = P(n); float bord = Mathf.Min(q.DistanceTo(a), q.DistanceTo(b)); if (vient.ContainsKey(n) || !m.Lit(q, out var k) || k.W < Mathf.Min(marge, 2f + bord)) continue; vient[n] = c; file.Enqueue(n); } }
        if (!vient.ContainsKey((but, 0))) return null; var l = new List<Vector2>(); for (var c = (but, 0); c != o; c = vient[c]) l.Add(P(c)); l.Reverse(); return l;
    }

    /// <summary>Ce que touche la bête, et de quel côté.</summary>
    internal static string Choc(Joueur j) { var l = new List<string>(); for (int i = 0; i < j.GetSlideCollisionCount(); i++) { var c = j.GetSlideCollision(i); l.Add($"{(c.GetCollider() as Node)?.GetGroups().FirstOrDefault()}/{(c.GetCollider() as Node)?.Name} à {c.GetPosition() - j.GlobalPosition:0.0} normale {c.GetNormal():0.0}"); } var bp = "";  if (j.Boyau(out var b)) bp = $", paroi à {b.Paroi:0.0} m vers {-b.Dedans:0.0}, demi-largeur {b.Large:0.0} pour {j.GabaritLarge:0.0}, hauteur {b.Haut:0.0} pour {j.GabaritHaut:0.0}, profondeur {b.Profond:0}, voulu {j.Voulu:0.0}"; return $"vitesse {j.VitesseSol:0.0}{bp}, touche : {string.Join(", ", l)}"; }

    static Vector3 VersScene(Globe g, Massif m, Vector2 q) { var v = g.VersScene(m.Plan.De(q) * (g.P.Rayon + 1f)); v.Y = 0; return v; }

    static async Task Traverse(Monde mo, Massif m, List<Vector2> chemin, string nom, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; var p = g.P; var j = mo.Joueur; if (chemin == null) { controle(nom, false, "aucun chemin"); return; }
        if (j.GabaritLarge > 2f) for (int i = chemin.Count - 1; i > 0; i--) if (chemin[i].DistanceTo(chemin[i - 1]) > 12f && m.Lit(chemin[i], out var cc) && cc.S > 40f)
        { if (Contourne(m, chemin[i - 1], chemin[i], j.GabaritLarge + 0.3f) is not { } tour) { controle(nom, false, $"une bête de {2 * j.GabaritLarge:0.0} m ne trouve pas de passage dans la salle, vers {chemin[i]}"); return; } chemin.InsertRange(i, tour.Where((_, n) => n % 2 == 1)); }
        g.Rejoint(m.Plan.De(chemin[0]), m.Plan.De(chemin[1])); j.Place(Vector3.Zero, Mathf.Pi); mo.Cam.Suit = true; mo.Cam.Cadre(j, g); await images(10);
        float long_ = 0; for (int i = 1; i < chemin.Count; i++) long_ += chemin[i].DistanceTo(chemin[i - 1]); int temps = 0, bloque = 0, camera = 0, vues = 0, corps = 0; float frole = 9f; float saut = 0, sous = 0, noir = 0, y0 = j.GlobalPosition.Y; string ou = ""; int k = 1; var avant = g.Ici(j.GlobalPosition);
        while (k < chemin.Count && temps < long_ / 1.2f * 60 + 1200)
        {
            var v = VersScene(g, m, chemin[k]) - j.GlobalPosition; v.Y = 0; if (v.Length() < 1.7f + 0.25f * j.VitesseSol + 0.5f * Mathf.Max(0, j.GabaritLarge - 1f)) { k++; bloque = 0; continue; }
            j.Voulu = v.Normalized(); j.Sprint = temps / 240 % 2 == 1; mo.Cam.Lacet = j.Cap + Mathf.Pi; await images(1); temps++; bloque++;
            var pos = j.GlobalPosition; if (Mathf.Abs(pos.Y - y0) > saut) { saut = Mathf.Abs(pos.Y - y0); m.Lit(m.Plan.Vers(g.Ici(pos)), out var cs); ou = $"point {k}, profondeur {cs.S:0}"; } y0 = pos.Y; float sol = g.HeightAt(pos.X, pos.Z, pos.Y); sous = Mathf.Max(sous, sol - pos.Y); noir = Mathf.Max(noir, g.Dedans(pos + Vector3.Up));
            // La caméra reste dans le vide de la galerie, le corps aussi.
            var cam = mo.Cam.GlobalPosition; if (g.Dedans(pos + Vector3.Up) > 0.9f) { vues++; if (!g.Boyau(cam, out var bc) || bc.Paroi < -0.25f || cam.Y < g.HeightAt(cam.X, cam.Z, cam.Y) || cam.Y > g.Plafond(cam.X, cam.Z, cam.Y) + 0.9f) camera++; if (g.Boyau(pos + Vector3.Up, out var bp)) { frole = Mathf.Min(frole, bp.Paroi); if (bp.Paroi < 0f) corps++; } }
            if (bloque > 900) break;
        }
        string choc = k < chemin.Count ? Choc(j) : ""; j.Voulu = Vector3.Zero; var fin = m.Plan.Vers(g.Ici(j.GlobalPosition)); bool dehors = g.Dedans(j.GlobalPosition + Vector3.Up) < 0.01f && k >= chemin.Count;
        controle(nom, dehors && saut < 0.75f && sous < 0.4f && noir > 0.99f && corps == 0, $"{long_:0} m en {temps / 60f:0} s, étape {k} sur {chemin.Count}{(dehors ? ", ressortie" : $", arrêtée en {fin} à {fin.DistanceTo(chemin[Mathf.Min(k, chemin.Count - 1)]):0.0} m du but (nage {j.Nage}, sol {g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.0} m), {(j.Coincee ? "trop étroit" : choc)}")}, plus grand saut vertical {saut:0.00} m ({ou}), {corps} image(s) dans la paroi (au plus près {frole:0.00} m)");
        controle("caméra dans la galerie", vues > 0 && camera <= vues / 100, $"{camera} image(s) dans la roche sur {vues}");
    }

    /// <summary>Face à un boyau : la petite bête passe ; la grande s'arrête, baisse la tête, puis repart sans rester prise.</summary>
    static async Task Etroit(Monde mo, Massif m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; var j = mo.Joueur; int passes = 0, arrets = 0, prises = 0, n = 0; bool grande = false; string mal = "";
        foreach (var b in m.Galeries.Where(q => q.De > 0 && !q.Large))
        {
            foreach (bool retour in new[] { false, true })
            {
                var l = retour ? Enumerable.Reverse(b.P).ToList() : b.P; var salle = m.Salles[retour ? b.Vers : b.De]; if (salle.H < j.GabaritHaut * 1.1f || salle.R < j.GabaritLarge * 2f + 2f) continue;
                n++; bool tient = b.L.Min() * Joueur.Jeu > j.GabaritLarge && b.H.Min() * 0.94f > j.GabaritHaut; grande |= !tient; var de = salle.P + (l[0] - salle.P) * (salle.Majeure ? 0.7f : 0.3f); m.Lit(de, out var c);
                g.Rejoint(m.Plan.De(de), m.Plan.De(l[3])); j.Place(new Vector3(0, c.F + 0.3f, 0), Mathf.Pi, true); await images(5); int k = 0, vu = 0, fige = 0;
                for (int t = 0; t < 4000 && fige < 480 && k < l.Count - 1; t++) { var v = VersScene(g, m, l[k]) - j.GlobalPosition; v.Y = 0; if (v.Length() < 1.8f) { k++; fige = 0; continue; } fige++; j.Voulu = v.Normalized(); await images(1); if (j.Coincee) vu++; if (vu > 90) break; }
                if (tient) { if (k >= l.Count - 1) passes++; else mal += $" bloquée en {k}/{l.Count} en {m.Plan.Vers(g.Ici(j.GlobalPosition))} vers {l[k]} ({b.De}-{b.Vers}, {b.L.Min():0.0} × {b.H.Min():0.0}, coincée {j.Coincee}, {Choc(j)})"; } else if (vu > 0) arrets++; else mal += $" jamais arrêtée ({k}/{l.Count}, {b.L.Min():0.0} × {b.H.Min():0.0})";
                // Demi-tour : en quatre secondes, elle doit s'être franchement éloignée.
                if (vu == 0) continue; var ici = g.Ici(j.GlobalPosition); float loin = 0; var dos = salle.P - (l[0] - salle.P).Normalized() * salle.R * 0.35f; for (int t = 0; t < 420 && loin < 5f; t++) { var v = VersScene(g, m, dos) - j.GlobalPosition; v.Y = 0; j.Voulu = v.Normalized(); await images(1); loin = g.Ici(j.GlobalPosition).DistanceTo(ici) * g.P.Rayon; if (v.Length() < 1.2f) break; }
                if (loin < 1.5f) { prises++; mal += $" prise ({loin:0.0} m, {b.De}-{b.Vers}, salle de {salle.R:0.0} m, {Choc(j)})"; }
            }
        }
        // Les petites bouches, abordées du dehors.
        foreach (var o in m.Entrees)
        {
            var b = o.G; bool tient = b.L.Min() * Joueur.Jeu > j.GabaritLarge && b.H.Min() * 0.94f > j.GabaritHaut; if (tient) continue; n++; grande = true; g.Rejoint(m.Plan.De(o.P - o.U * 13f), o.Dir); j.Place(Vector3.Zero, Mathf.Pi); await images(5); int vu = 0;
            for (int t = 0; t < 1500 && vu <= 90; t++) { var v = VersScene(g, m, o.P + o.U * 10f) - j.GlobalPosition; v.Y = 0; if (v.Length() < 2f) break; j.Voulu = v.Normalized(); await images(1); if (j.Coincee) vu++; }
            if (vu > 90) arrets++; else { mal += $" petite bouche non gardée ({b.L.Min():0.0} × {b.H.Min():0.0}), en {(m.Plan.Vers(g.Ici(j.GlobalPosition)) - o.P).Dot(o.U):0.0} m"; continue; }
            var ici = g.Ici(j.GlobalPosition); float loin = 0; for (int t = 0; t < 420 && loin < 5f; t++) { var v = VersScene(g, m, o.P - o.U * 15f) - j.GlobalPosition; v.Y = 0; j.Voulu = v.Normalized(); await images(1); loin = g.Ici(j.GlobalPosition).DistanceTo(ici) * g.P.Rayon; }
            if (loin < 3f) { prises++; mal += $" prise à la bouche ({loin:0.0} m)"; }
        }
        j.Voulu = Vector3.Zero; controle(grande ? "boyaux trop étroits" : "boyaux", n > 0 && passes + arrets == n && prises == 0, $"{n} abords : {passes} passage(s), {arrets} arrêt(s) tête basse, {prises} fois prise{mal}");
    }

    /// <summary>En vol sous la grande voûte : elle borne la montée ; on se repose dedans, sans jamais percer la roche.</summary>
    static async Task Vole(Monde mo, Massif m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = mo.Globe; var j = mo.Joueur; var s = m.Grande; m.Lit(s.P, out var c); g.Rejoint(m.Plan.De(s.P)); j.Place(new Vector3(0, c.F + 0.3f, 0), Mathf.Pi, true); await images(10);
        j.SautDemande = true; await images(14); j.SautDemande = true; await images(3); bool parti = j.EnVol; float haut = 0; int perces = 0; string fin = ""; j.ToucheSaut = true;
        for (int t = 0; t < 900; t++)
        {
            // Des ronds autour de la salle.
            var q = m.Plan.Vers(g.Ici(j.GlobalPosition)) - s.P; float a = Mathf.Atan2(q.Y, q.X) + 0.7f; var v = VersScene(g, m, s.P + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s.R * 0.55f) - j.GlobalPosition; v.Y = 0; j.Voulu = v.Normalized(); j.ToucheSaut = t < 600; await images(1);
            var pos = j.GlobalPosition; haut = Mathf.Max(haut, pos.Y - g.HeightAt(pos.X, pos.Z, pos.Y)); if (g.Dedans(pos) < 0.9f || pos.Y + j.HauteurCorps > g.Plafond(pos.X, pos.Z, pos.Y) + 1.2f) perces++;
        }
        j.ToucheSaut = false; j.Voulu = Vector3.Zero; bool vise = true; for (int t = 0; t < 1500 && (j.EnVol || !j.IsOnFloor()); t++) { if (vise && !j.EnVol) { vise = false; var h = j.GlobalPosition; fin = $"vol fini à {h.Y - g.HeightAt(h.X, h.Z, h.Y):0.0} m du sol, {Choc(j)}"; } await images(1); } await images(30); float perchoir = j.GlobalPosition.Y - g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y);
        // Posée sur une corniche, elle doit pouvoir en redescendre d'elle-même.
        for (int t = 0; t < 900 && j.GlobalPosition.Y - g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z, j.GlobalPosition.Y) > 0.8f; t++) { j.Voulu = VersScene(g, m, s.P) - j.GlobalPosition; j.Voulu = new Vector3(j.Voulu.X, 0, j.Voulu.Z).Normalized(); await images(1); }
        j.Voulu = Vector3.Zero; if (perchoir > 0.8f) fin += $"perchée sur une corniche à {perchoir:0.0} m, redescendue ;"; for (int t = 0; t < 600 && (j.EnVol || !j.IsOnFloor()); t++) await images(1); await images(20); var f = j.GlobalPosition; float ecart = f.Y - g.HeightAt(f.X, f.Z, f.Y);
        bool place = c.H * 0.97f > j.Sommet * 1.7f + 1.2f; controle(place ? "vol sous la voûte" : "trop grande pour voler ici : se pose", parti && (haut > 2.5f || !place) && perces == 0 && !j.EnVol && Mathf.Abs(ecart) < 0.8f && g.Dedans(f + Vector3.Up) > 0.9f, $"montée à {haut:0.0} m sous {c.H:0} m de voûte, {perces} image(s) dans la roche, posée à {ecart:0.00} m du sol, en vol {j.EnVol}, dedans {g.Dedans(f + Vector3.Up):0.00} ; {fin} {Choc(j)} paroi {(g.Boyau(f, out var bf) ? bf.Paroi : -9):0.0}, voûte à {g.Plafond(f.X, f.Z, f.Y) - f.Y:0.0} m");
    }

    /// <summary>Plan du réseau, en caractères (mise au point).</summary>
    public static void Dessine(Planete p, Massif m)
    {
        var e = new Entrailles(p, m); GD.Print($"[creux] {p.Regions[m.Region].Nom} : {m.Salles.Count} salles, {m.Entrees.Count} entrées, {m.Galeries.Sum(g => g.S[0] < 1 ? g.S[^1] : g.P[0].DistanceTo(g.P[^1])):0} m de galeries, {e.Foyers.Count} foyers, {e.Troncons.Count} tronçons");
        for (float y = -m.A * 1.15f; y < m.A * 1.15f; y += 5f)
        {
            string s = ""; for (float x = -m.A * 1.15f; x < m.A * 1.15f; x += 2.5f) { var q = new Vector2(x, y); float h = p.Hauteur(m.Plan.De(q)); s += m.EntreePres(q, 0) != null ? 'E' : e.Foyers.Any(f => Mathf.Abs(f.P.X - x) < 1.3f && Mathf.Abs(f.P.Z - y) < 2.6f) ? '*' : e.Libre(q) > 0 ? ' ' : h < 9 ? '.' : h < 25 ? ':' : h < 45 ? '+' : '#'; }
            GD.Print("[creux] " + s);
        }
    }
}
