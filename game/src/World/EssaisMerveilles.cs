using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Contrôles des merveilles sans moteur physique : raccords, trous, sorties, coût. Appelés par la recette des planètes.</summary>
public static class RecetteMerveilles
{
    public static List<string> Controle(Planete p)
    {
        var mal = new List<string>(); var l = p.Merveilles.Toutes; var dit = new List<string>();
        // Une planète presque toute en mer en porte moins.
        if (l.Count < (p.Param.Eau > 0.9f ? 1 : 3)) mal.Add($"{l.Count} merveille(s) seulement");
        if (p.Lieux.Count(x => x.Merveille != null) != l.Count) mal.Add("merveilles absentes des lieux");
        foreach (var m in l)
        {
            ulong t = Sauvages.Depart(); var mo = m.Construit(); double ms = (Sauvages.Depart() - t) / 1000.0; if (ms > 900) { t = Sauvages.Depart(); m.Construit(); ms = Math.Min(ms, (Sauvages.Depart() - t) / 1000.0); }   // une passe du ramasse-miettes tombée là ne compte pas
            string qui = $"{m.Genre} « {m.Lieu.Nom} »";
            if (m.Dir.DistanceTo(p.Depart) * p.Rayon < m.Rayon + 60) mal.Add($"{qui} : trop près du départ"); if (mo.Durs.Any(f => f.V.Any(v => !v.IsFinite()))) mal.Add($"{qui} : sommet non fini");
            foreach (var o in p.Lieux) if (o.Merveille == null && o.Dir.DistanceTo(m.Dir) * p.Rayon < m.Rayon + o.Emprise) mal.Add($"{qui} : empiète sur {o.Nom}");
            // Une paroi à l'envers serait invisible : les facettes des bancs regardent le vide.
            foreach (var f in mo.Durs.Take(1)) { double bon = 0, faux = 0; for (int i = 0; i < f.V.Count; i += 3) { var q = f.V[i] + f.N[i] * 0.8f; float a = (f.V[i + 1] - f.V[i]).Cross(f.V[i + 2] - f.V[i]).Length(); if (Mathf.Abs(f.N[i].Y) > 0.4f) continue; var l0 = m.Local(m.Pose * f.V[i]); var l1 = m.Local(m.Pose * q); if (p.Marche(m.Direction(l1)) > p.Marche(m.Direction(l0)) + 0.05f) faux += a; else bon += a; } if (faux > bon * 0.5) mal.Add($"{qui} : parois à l'envers ({faux:0} m² contre {bon:0})"); }
            // La roche dressée ne doit pas être mangée par le terrain ; ses bords doivent y plonger.
            int perce = mo.Visibles.Count(v => p.Altitude(m.Direction(new Vector2(v.X, v.Z))) > v.Y + 0.3f), nu = mo.Enfouis.Count(v => p.Altitude(m.Direction(new Vector2(v.X, v.Z))) < v.Y + 0.05f);
            if (perce > mo.Visibles.Count * 0.008f) mal.Add($"{qui} : terrain qui perce la roche en {perce} points sur {mo.Visibles.Count}"); if (nu > mo.Enfouis.Count * 0.02f) mal.Add($"{qui} : bord de paroi à nu en {nu} points sur {mo.Enfouis.Count}");
            if (perce > 0 && OS.GetCmdlineUserArgs().Contains("--trace")) foreach (var v in mo.Visibles) { float h = p.Altitude(m.Direction(new Vector2(v.X, v.Z))); if (h > v.Y + 0.3f) GD.Print($"[merveilles]   {m.Genre} percé en ({v.X:0},{v.Z:0}) roche {v.Y:0.0} terrain {h:0.0} dist {new Vector2(v.X, v.Z).Length():0.0} exact {m.Relief(new Vector2(v.X, v.Z), m.Naturel(new Vector2(v.X, v.Z))):0.0} +2m {string.Join(" ", Enumerable.Range(0, 8).Select(k => { var q = new Vector2(v.X, v.Z) + new Vector2(Mathf.Cos(k * 0.785f), Mathf.Sin(k * 0.785f)) * 2.5f; return m.Relief(q, m.Naturel(q)).ToString("0"); }))}"); }
            var (pris, total) = Pieges(m); if (pris > 0) mal.Add($"{qui} : {pris} endroits sans sortie sur {total}");
            if (nu > 0 && OS.GetCmdlineUserArgs().Contains("--trace")) foreach (var v in mo.Enfouis) { float h = p.Altitude(m.Direction(new Vector2(v.X, v.Z))); if (h < v.Y + 0.05f) GD.Print($"[merveilles]   {m.Genre} nu en ({v.X:0},{v.Z:0}) roche {v.Y:0.0} terrain {h:0.0}"); }
            foreach (var (nom, pts) in m.Parcours) if (Chemin(m, pts[0]) == null && Chemin(m, pts[^1]) == null) mal.Add($"{qui} : on ne peut pas aller à pied au départ de « {nom} »");
            int foret = Arbres(p, m); if (foret > 0) mal.Add($"{qui} : {foret} points semés sur la roche");
            if (mo.Triangles > 55000 || ms > 900) mal.Add($"{qui} : trop lourd ({mo.Triangles} triangles, {ms:0} ms)");
            dit.Add($"{m.Genre} ({Biomes.Nom(m.Zone)}) {ms:0} ms {mo.Triangles / 1000f:0.0}k tri perce {perce} nu {nu}");
        }
        GD.Print($"[merveilles] {string.Join(" ; ", dit)}");
        return mal;
    }

    /// <summary>Semer à la verticale d'une paroi est interdit : un arbre y pendrait dans le vide.</summary>
    static int Arbres(Planete p, Merveille m)
    {
        int n = 0; for (int i = 0; i < 900; i++) { var l = new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * m.Rayon * Mathf.Sqrt(i / 900f); var d = m.Direction(l); if (!p.Merveilles.Libre(d * p.Rayon, 1f)) continue; float h = p.Altitude(d); if (Mathf.Abs(p.Marche(d) - h) > 0.8f) n++; }
        return n;
    }

    /// <summary>Chemin à pied du pourtour jusqu'à un point : pentes de moins de 33 degrés, au sec, à distance des parois. Nul s'il n'y en a pas.</summary>
    public static Vector2[] Chemin(Merveille m, Vector2 but, Vector2? depuis = null, List<(Vector2 c, float r)> barres = null)
    {
        const float pas = 3f; int n = Mathf.CeilToInt(m.Rayon * 2 / pas) + 1; var p = m.P; var h = new float[n * n]; Vector2 L(int k) => new(k / n * pas - m.Rayon, k % n * pas - m.Rayon);
        Parallel.For(0, n, i => { for (int j = 0; j < n; j++) { var l = L(i * n + j); if (l.Length() > m.Rayon || barres != null && barres.Any(o => o.c.DistanceTo(l) < o.r)) { h[i * n + j] = float.NaN; continue; } var d = m.Direction(l); float t = p.Altitude(d), y = p.Marche(d); h[i * n + j] = y < -0.35f || y - t > 0.7f && l.DistanceTo(but) > 14 ? float.NaN : y; } });
        int dep = Mathf.RoundToInt((but.X + m.Rayon) / pas) * n + Mathf.RoundToInt((but.Y + m.Rayon) / pas); if (float.IsNaN(h[dep])) return null;
        var cout = new float[n * n]; Array.Fill(cout, 1e9f); var de = new int[n * n]; var file = new PriorityQueue<int, float>(); cout[dep] = 0; de[dep] = -1; file.Enqueue(dep, 0); int fin = -1;
        while (file.TryDequeue(out int k, out float c))
        {
            if (c > cout[k]) continue; if (depuis is { } q0 ? L(k).DistanceTo(q0) < 4.5f : L(k).Length() > m.Rayon - 7f) { fin = k; break; }
            int i = k / n, j = k % n; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                int x = i + a, y = j + b; if (a == 0 && b == 0 || x < 0 || y < 0 || x >= n || y >= n) continue; int q = x * n + y; if (float.IsNaN(h[q])) continue; float l = pas * Mathf.Sqrt(a * a + b * b), pente = Mathf.Abs(h[q] - h[k]) / l; if (pente > 0.65f) continue;
                float cc = c + l * (1 + 3 * pente * pente + (p.Merveilles.Libre(m.Direction(L(q)), 0) ? 0.35f : 0)); if (cc < cout[q]) { cout[q] = cc; de[q] = k; file.Enqueue(q, cc); }
            }
        }
        if (fin < 0) return null; var r = new List<Vector2>(); for (int k = fin; k >= 0; k = de[k]) r.Add(L(k)); r.Add(but); for (int i = r.Count - 3; i > 0; i--) if (i % 3 != 0) r.RemoveAt(i); return r.ToArray();
    }

    /// <summary>D'où que l'on soit, on peut ressortir : monter au plus à 42 degrés, descendre comme on veut (on tombe sans se blesser).</summary>
    static (int pris, int total) Pieges(Merveille m, float pas = 2f)
    {
        int n = Mathf.CeilToInt(m.Rayon * 2 / pas) + 1; var h = new float[n * n]; var p = m.P;
        Vector2 L(int i, int j) => new(i * pas - m.Rayon, j * pas - m.Rayon);
        Parallel.For(0, n, i => { for (int j = 0; j < n; j++) h[i * n + j] = L(i, j).Length() > m.Rayon + 4 ? float.NaN : Mathf.Max(p.Marche(m.Direction(L(i, j))), -0.9f); });
        var vu = new bool[n * n]; var file = new Queue<int>();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!float.IsNaN(h[i * n + j]) && L(i, j).Length() > m.Rayon - 3) { vu[i * n + j] = true; file.Enqueue(i * n + j); }
        while (file.Count > 0)
        {
            int k = file.Dequeue(), i = k / n, j = k % n;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                int x = i + a, y = j + b; if (x < 0 || y < 0 || x >= n || y >= n) continue; int q = x * n + y; if (vu[q] || float.IsNaN(h[q])) continue;
                if (h[k] - h[q] < 0.9f * pas * Mathf.Sqrt(a * a + b * b)) { vu[q] = true; file.Enqueue(q); }
            }
        }
        int pris = 0, tot = 0; for (int k = 0; k < h.Length; k++) if (!float.IsNaN(h[k])) { tot++; if (!vu[k]) { pris++; if (OS.GetCmdlineUserArgs().Contains("--trace")) GD.Print($"[merveilles]   {m.Genre} sans sortie en {L(k / n, k % n)} altitude {h[k]:0.0}, voisins {h[k - 1]:0.0} {h[k + 1]:0.0} {h[k - n]:0.0} {h[k + n]:0.0}"); } }
        // Deux mètres sautent par-dessus une corniche d'une facette : un piège se confirme au mètre, à la même pente.
        return pris > 0 && pas > 1f ? Pieges(m, 1f) : (pris, tot);
    }
}

/// <summary>
/// Essai à pied, sans affichage : « … World.tscn -- --planete=7 --essai --merveilles --creature=poney ». La bête refait les promenades
/// de chaque merveille (rampes, passages, ponts) puis y arrive de la campagne ; aucun blocage n'est toléré.
/// </summary>
public class EssaisMerveilles
{
    readonly Monde _m; readonly Action<string, bool, string> _dit; readonly Func<int, Task> _images;
    public EssaisMerveilles(Monde m, Action<string, bool, string> dit, Func<int, Task> images) { _m = m; _dit = dit; _images = images; }

    public async Task Lance()
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; string seul = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--seul="))?[7..]; bool trace = OS.GetCmdlineUserArgs().Contains("--trace");
        // Une merveille par genre ; « --toutes » pour les refaire toutes.
        foreach (var m in OS.GetCmdlineUserArgs().Contains("--toutes") ? p.Merveilles.Toutes : p.Merveilles.Toutes.GroupBy(x => x.Genre).Select(x => x.First()).ToList())
        {
            if (seul != null && !m.Genre.ToString().Equals(seul, StringComparison.OrdinalIgnoreCase)) continue;
            _m.Exploration.Carnet.Lieux.Remove(m.Lieu.Id); _m.Aventure?.Lieux.Remove(m.Lieu.Id);
            // Arrivée depuis la campagne, par le chemin le plus court en pente douce.
            var va = RecetteMerveilles.Chemin(m, m.Parcours[0].pts[0]); bool arrive = false; float mieux = 0; if (va != null) (arrive, mieux, _) = await Va(m, va, trace, 6f, true);
            _dit($"rejoint {m.Genre}", arrive, va == null ? "aucun chemin" : arrive ? $"{Longueur(va):0} m" : $"reste {mieux:0} m, arrêtée à {m.Local(g.Ici(j.GlobalPosition))}");
            foreach (var (nom, pas) in m.Parcours)
            {
                var pts = pas.Length > 1 ? pas : RecetteMerveilles.Chemin(m, pas[0]); if (pts == null) { _dit($"{m.Genre} : {nom}", false, "aucun chemin"); continue; }
                var (ok, reste, bloc) = await Va(m, pts, trace, cherche: pas.Length == 1); _dit($"{m.Genre} : {nom}", ok, ok ? $"{Longueur(pts):0} m, plus long arrêt {bloc:0.0} s" : $"arrêtée à {m.Local(g.Ici(j.GlobalPosition))}, altitude {j.GlobalPosition.Y:0.0}, reste {reste:0} m");
            }
            _dit($"{m.Genre} découverte", _m.Exploration.Carnet.Lieux.Contains(m.Lieu.Id), m.Lieu.Nom);
        }
        j.Voulu = Vector3.Zero; GD.Print($"[essai] pose des merveilles : au plus {g.PireMerveille:0.0} ms d'un seul tenant sur le fil du jeu");
    }

    static float Longueur(Vector2[] p) { float s = 0; for (int i = 1; i < p.Length; i++) s += p[i].DistanceTo(p[i - 1]); return s; }

    async Task<(bool ok, float reste, float bloc)> Va(Merveille m, Vector2[] pts, bool trace, float tolerance = 2.6f, bool cherche = false)
    {
        var g = _m.Globe; var j = _m.Joueur; j.Voulu = Vector3.Zero; j.Sprint = false; g.Rejoint(m.Direction(pts[0]), m.Direction(pts[1])); j.Place(Vector3.Zero, Mathf.Pi); await _images(6);
        // L'arrivée part d'un point tiré au hasard dans la campagne : ni dans un tronc, ni à l'intérieur d'une mesa.
        if (tolerance > 5) for (int k = 0; k < 160; k++)
        {
            float a = k * 2.4f, l = 2.2f * Mathf.Sqrt(k); var ici = new Vector3(Mathf.Cos(a) * l, 0, Mathf.Sin(a) * l); ici.Y = g.HeightAt(ici.X, ici.Z);
            var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 1.1f }, Transform = new Transform3D(Basis.Identity, ici + Vector3.Up * 1.7f), Exclude = new() { j.GetRid() } };
            if (j.GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count > 0) continue;
            var ciel = PhysicsRayQueryParameters3D.Create(ici + Vector3.Up * 90, ici + Vector3.Up * 1.5f); ciel.HitBackFaces = true; ciel.Exclude = new() { j.GetRid() };
            if (j.GetWorld3D().DirectSpaceState.IntersectRay(ciel).Count > 0) continue;
            j.Place(ici, Mathf.Pi); if (k > 0) await _images(6); break;
        }
        float bloc = 0, pire = 0, signe = 1, devie = 0; var barres = new List<(Vector2 c, float r)>(); // les obstacles rencontrés en chemin, arbres, rochers et mesas, que la carte du relief ne connaît pas
        for (int i = 1; i < pts.Length; i++)
        {
            int essais = 0; float proche = 1e9f, stagne = 0, t = 0, limite = 9 + pts[i].DistanceTo(pts[i - 1]) / 0.6f, avant = 1e9f; // Au galop dans les lignes droites, au pas dans les virages.
            Vector2 pas = pts[i] - pts[i - 1], suite = i + 1 < pts.Length ? pts[i + 1] - pts[i] : Vector2.Zero; j.Sprint = tolerance > 5 || pas.Length() > 4.5f && suite.Length() > 0.1f && Mathf.Abs(pas.AngleTo(suite)) < 0.45f;
            while (true)
            {
                var v = g.VersScene(m.Monde(new Vector3(pts[i].X, j.GlobalPosition.Y, pts[i].Y))) - j.GlobalPosition; v.Y = 0; float r = v.Length(); if (r < (i == pts.Length - 1 ? tolerance : Mathf.Max(tolerance, 2.6f))) break;
                // Barrée par un arbre, un rocher ou une mesa : comme un joueur, elle cherche un autre passage.
                if (r < proche - 0.4f) { proche = r; stagne = 0; } else stagne += 0.1f;
                if (cherche && (essais > 2 || stagne > 6f) && barres.Count < 14)
                {
                    var ici = m.Local(g.Ici(j.GlobalPosition)); var l = new Vector2(ici.X, ici.Y); barres.Add((l + (pts[i] - l).Normalized() * (3.5f + barres.Count), 3f + 1.2f * barres.Count));
                    if (RecetteMerveilles.Chemin(m, pts[^1], l, barres) is { } autre) { pts = autre; i = 1; essais = 0; devie = 0; proche = 1e9f; stagne = 0; t = 0; limite = 9 + pts[1].DistanceTo(l) / 0.6f; continue; }
                }
                if (t > limite) { j.Voulu = Vector3.Zero; return (false, r, pire); }
                v = v.Normalized(); if (devie > 0) v = v.Rotated(Vector3.Up, signe * Mathf.Min(1.1f + 0.35f * (essais / 2), 2.6f));
                j.Voulu = v; await _images(6); t += 0.1f; devie -= 0.1f; if (j.VitesseSol < 0.35f) { bloc += 0.1f; if (bloc > 0.9f && devie <= 0) { j.Sprint = false; signe = -signe; devie = 0.9f + 0.25f * essais++; j.SautDemande = true; } } else bloc = 0; pire = Mathf.Max(pire, bloc);
                if (trace && (int)(t * 10) % 20 == 0) GD.Print($"[essai]   {m.Genre} étape {i} reste {r:0.0} (avant {avant:0.0}) y={j.GlobalPosition.Y:0.0} sol={g.HeightAt(0, 0):0.0} v={j.VitesseSol:0.0} {m.Local(g.Ici(j.GlobalPosition))}"); avant = r;
                if (trace && bloc > 0.3f) for (int k = 0; k < j.GetSlideCollisionCount(); k++) { var c = j.GetSlideCollision(k); GD.Print($"[essai]     contre {((Node)c.GetCollider()).Name} {(c.GetColliderShape() as CollisionShape3D)?.Shape?.GetType().Name} n={c.GetNormal():0.00}"); }
            }
        }
        j.Voulu = Vector3.Zero; return (true, 0, pire);
    }
}

/// <summary>Captures : « --seul=merveille-canyon-fond » ; « --seul=merveille-canyon » pour toutes les vues d'une merveille.</summary>
public static class CapturesMerveilles
{
    /// <summary>De la campagne, à hauteur de bête : là d'où la vue est la plus dégagée.</summary>
    static (string, Vector3, Vector3, float) Loin(Merveille m)
    {
        float mieux = -1e9f; Vector3 oeil = default; float r = m.Rayon + 24;
        for (int i = 0; i < 24; i++)
        {
            var l = new Vector2(Mathf.Cos(i * 0.2618f), Mathf.Sin(i * 0.2618f)); float h = m.P.Marche(m.Direction(l * r)); if (h < 0.3f) continue; float gene = 0; for (float t = 0.72f; t < 1; t += 0.05f) gene = Mathf.Max(gene, m.P.Marche(m.Direction(l * r * t)) - h);
            float note = Mathf.Min(h, 9) - gene - 3 * Mathf.Abs(Mathf.AngleDifference(l.Angle(), m.Parcours[0].pts[0].Angle())); if (note > mieux) { mieux = note; oeil = new Vector3(l.X * r, h + 4.5f, l.Y * r); }
        }
        return ("loin", oeil, new Vector3(0, 14, 0), 62);
    }

    public static async Task Lance(Monde m, Func<string, bool> voulue, Func<int, Task> images, Action<string> enregistre)
    {
        var g = m.Globe; var p = g.P; m.Hud.Visible = true;
        foreach (var me in p.Merveilles.Toutes.GroupBy(x => x.Genre).Select(x => x.First()))
            foreach (var (nom, oeil, cible, fov) in me.Vues.Any(v => v.nom == "loin") ? me.Vues : me.Vues.Append(Loin(me)))
            {
                string n = $"merveille-{me.Genre.ToString().ToLowerInvariant()}"; if (!voulue(n) && !voulue($"{n}-{nom}")) continue; bool ciel = nom == "ciel";
                m.Hud.Visible = false; Vector2 o = new(oeil.X, oeil.Z), c = new(cible.X, cible.Z), v = (c - o).Normalized(), pied = ciel ? c : o - v * 30;
                // La bête donne l'échelle : devant l'objectif, un peu de côté, si le sol s'y prête.
                if (!ciel) { float y0 = oeil.Y - 4; foreach (var (av, co) in new[] { (10f, 2.4f), (9f, -2.2f), (13f, 0f), (16f, 4f), (20f, -4f), (26f, 0f), (-14f, 0f) }) { var q = o + v * av + v.Orthogonal() * co; float h = p.Marche(me.Direction(q)); if (Mathf.Abs(h - y0) < 2.8f && h > -0.3f) { pied = q; break; } } }
                m.Joueur.Voulu = Vector3.Zero; g.Rejoint(me.Direction(pied), me.Direction(ciel ? o : pied + v * 5)); m.Joueur.Place(Vector3.Zero, Mathf.Pi - 0.5f); m.Cam.Suit = false; m.Cam.Fov = fov;
                m.Ambiance.Suit(g, Vector3.Zero, 0, true); m.Ambiance.BrumeLibre = ciel; if (ciel) m.Ambiance.Env.FogDensity = 0.0007f;
                Vector3 S(Vector3 q) => g.VersScene(me.Monde(q)); var haut = me.Pose.Basis.Y; var oe = S(oeil); var ci = S(cible); m.Cam.LookAtFromPosition(oe, ci, (oe + Vector3.Up * p.Rayon).Normalized());
                RenderingServer.RenderLoopEnabled = false; await images(80); RenderingServer.RenderLoopEnabled = true; await images(4); m.Cam.LookAtFromPosition(oe, ci, (oe + Vector3.Up * p.Rayon).Normalized()); await images(4); enregistre($"{n}-{nom}");
            }
        m.Ambiance.BrumeLibre = false;
    }
}
