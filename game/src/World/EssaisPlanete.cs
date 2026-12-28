using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// Essai d'une planète, sans affichage : « … World.tscn -- --planete=7 --essai --creature=melange [--duree=90] ».
/// Court de lieu en lieu, passe les arêtes et les coins du cube, vérifie sol, chargement, faune, découvertes, carte.
/// </summary>
public class EssaisPlanete
{
    readonly Monde _m; int _echecs;
    public EssaisPlanete(Monde m) { _m = m; }

    void Controle(string nom, bool ok, string detail = "") { if (!ok) _echecs++; GD.Print($"[essai] {(ok ? "OK   " : "ÉCHEC")} {nom} {detail}"); }
    async Task Images(int n) { for (int i = 0; i < n; i++) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.PhysicsFrame); }

    public async Task Lance()
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; float duree = 75;
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--duree=")) duree = a[8..].ToFloat();
        if (_m.Survie != null) _m.Survie.Insensible = true;
        await Images(20);
        float h0 = j.GlobalPosition.Y - g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z);
        Controle("posé au départ", Mathf.Abs(h0) < 0.35f && j.ProfondeurEau < 0.1f, $"écart {h0:0.00} m");

        await Sols(); await Aretes();
        await Dangers(); await Balade(duree);
        await Faune(); await Carte();
        GD.Print($"[essai] planète {p.Param.Nom} terminée, {_echecs} échec(s)");
        _m.GetTree().Quit(_echecs == 0 ? 0 : 1);
    }

    /// <summary>Partout, la collision et l'altitude annoncée coïncident.</summary>
    async Task Sols()
    {
        var g = _m.Globe; var p = g.P; float pire = 0; int trous = 0, n = 0; string ou = "";
        var dirs = new List<Vector3>(); for (int i = 0; i < 14; i++) { float y = 1 - 2 * (i + 0.5f) / 14, k = i * 2.4f, h = Mathf.Sqrt(1 - y * y); dirs.Add(new Vector3(Mathf.Cos(k) * h, y, Mathf.Sin(k) * h)); }
        dirs.Add(new Vector3(1, 1, 1).Normalized()); dirs.Add(new Vector3(-1, 1, -1).Normalized()); dirs.Add(new Vector3(1, 1, 0).Normalized());
        foreach (var d in dirs)
        {
            g.Rejoint(d); _m.Joueur.Place(Vector3.Zero, 0); await Images(2);
            var e = _m.GetWorld3D().DirectSpaceState;
            for (int i = 0; i < 24; i++)
            {
                float a = i * 2.4f, l = 4 + 9 * Mathf.Sqrt(i), x = Mathf.Cos(a) * l, z = Mathf.Sin(a) * l, h = g.HeightAt(x, z);
                var r = PhysicsRayQueryParameters3D.Create(new Vector3(x, h + 0.6f, z), new Vector3(x, h - 3f, z), 1); var t = e.IntersectRay(r); n++;
                if (t.Count == 0) { trous++; continue; }
                // Un rocher ou un lieu posé là n'est pas une erreur du sol.
                var c = (Node)t["collider"].AsGodotObject(); if (!c.IsInGroup("sol")) continue;
                float q = Mathf.Abs(t["position"].AsVector3().Y - h); if (q > pire) { pire = q; ou = c.Name; }
            }
        }
        Controle("sol et collision", trous <= n / 50 && pire < 0.25f, $"pire écart {pire:0.000} m ({ou}), {trous} trou(s) sur {n}");
    }

    /// <summary>Traverse en courant une arête et un coin du cube.</summary>
    async Task Aretes()
    {
        var g = _m.Globe; var j = _m.Joueur; float saut = 0; int bloque = 0;
        foreach (var d in new[] { new Vector3(1, 1, 0.3f), new Vector3(1, 1, 1), new Vector3(-0.2f, -1, 1) })
        {
            var u = d.Normalized(); var b = Planete.Base(u); g.Rejoint((u - b.Z * 18f / g.P.Rayon).Normalized(), u); j.Place(Vector3.Zero, Mathf.Pi); await Images(3);
            float y = j.GlobalPosition.Y; float fait = 0; j.Voulu = Vector3.Forward; j.Sprint = true; var v = g.Ici(j.GlobalPosition);
            for (int i = 0; i < 260; i++)
            {
                await Images(1); float n = j.GlobalPosition.Y; saut = Mathf.Max(saut, Mathf.Abs(n - y)); y = n;
                var w = g.Ici(j.GlobalPosition); fait += w.DistanceTo(v) * g.P.Rayon; v = w;
            }
            if (fait < (j.Nage ? 3f : 8f)) { bloque++; GD.Print($"[essai]       {d} : {fait:0.0} m, {g.ZoneAt(0, -3)}, altitude {g.P.Altitude(v):0.0}, pente {g.P.Aplomb(v):0.00}, 3 m devant {g.HeightAt(j.Avant.X * 3, j.Avant.Z * 3):0.0}, vitesse {j.VitesseSol:0.0}, mode {j.Nage}/{j.EnGrimpe}"); } j.Voulu = Vector3.Zero; await Images(10);
        }
        Controle("arêtes et coins du cube", saut < 0.5f && bloque <= 1, $"plus grand saut vertical {saut:0.00} m, {bloque} passage(s) bloqué(s)");
    }

    /// <summary>Les dangers blessent où il faut, jamais ailleurs ni sans prévenir.</summary>
    async Task Dangers()
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; var x = _m.Dangers; if (x == null) { Controle("dangers", false, "absents"); return; }
        x.FoudreSurOrdre = true;
        async Task<float> Subit(Vector3 d, int n) { g.Rejoint(d); j.Voulu = Vector3.Zero; j.Place(Vector3.Zero, 0); await Images(3); float s = x.Subi; await Images(n); return x.Subi - s; }
        // Le bord franchissable le plus proche d'une nappe : à pied sec, puis dedans.
        async Task Bord(string nom, Nappe n, string cause)
        {
            Vector3 sec = default; for (int i = 0; i < 72 && sec == default; i++) { float a = i * 0.0873f; Vector2 u = new(Mathf.Cos(a), Mathf.Sin(a)); var d = n.Plan.De(u * (n.Rive(u.X, u.Y) + 2.2f)); if (p.Aplomb(d) > 0.9f && p.Danger(d) > 1.7f) sec = d; }
            if (sec == default) { Controle(nom, false, "aucune rive plane"); return; }
            float hors = await Subit(sec, 50), dans = await Subit(n.Plan.Dir, 30); Controle(nom, hors == 0 && dans > 3f && x.Derniere.Contains(cause), $"au bord {hors:0.0}, dedans {dans:0.0} en une demi-seconde");
        }
        var feu = p.Contrees.First(c => c.Zone == Zone.Feu); var soufre = p.Contrees.First(c => c.Zone == Zone.Soufre);
        await Bord("lave", feu.Nappes.First(n => !n.Cratere), "lave"); await Bord("lac du cratère", feu.Nappes.First(n => n.Cratere), "lave"); await Bord("bassin", soufre.Nappes[0], "source");
        // Geyser : on peut le traverser au repos ; l'annonce dure ; il frappe dans son cercle, pas au-delà.
        var gy = soufre.Geysers[0]; var pl = new Plan(gy.Dir, p.Rayon); var pres = pl.De(new Vector2(gy.Danger * 0.7f, 0)); var loin = pl.De(new Vector2(gy.Danger + 1.2f, 0));
        float Avant(float s) => gy.Periode - gy.Duree - s - gy.Phase;
        x.Temps = Avant(8); float calme = await Subit(pres, 60);
        x.Temps = Avant(Geyser.Annonce - 0.2f); float annonce = await Subit(pres, 150); bool vu = g.Geysers.Any(q => q.G == gy && q.Avancee > 0.5f);
        float coup = 0; { float s = x.Subi; await Images(90); coup = x.Subi - s; }
        x.Temps = Avant(0.5f); float dehors = await Subit(loin, 200);
        Controle("geyser", calme == 0 && annonce == 0 && vu && coup > 20 && dehors == 0, $"au repos {calme:0}, pendant l'annonce {annonce:0}, au jet {coup:0}, hors du cercle {dehors:0}");
        // Foudre : le temps de sortir du cercle, et rien au-delà.
        var orage = p.Contrees.First(c => c.Zone == Zone.Foudre); Vector3 plat = orage.Plan.Dir; for (int i = 0; i < 200; i++) { float a = i * 2.4f; var d = orage.Plan.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4f * Mathf.Sqrt(i)); if (p.Altitude(d) > 1.5f && p.Aplomb(d) > 0.97f) { plat = d; break; } }
        await Subit(plat, 5); var ici = g.Ici(j.GlobalPosition); float s0 = x.Subi; x.Annonce(ici * (p.Rayon + p.Altitude(ici))); await Images(100); float avant = x.Subi - s0; await Images(30); float touche = x.Subi - s0;
        s0 = x.Subi; var cote = new Plan(ici, p.Rayon).De(new Vector2(World.Dangers.RayonFoudre + 0.8f, 0)); x.Annonce(cote * (p.Rayon + p.Altitude(cote))); await Images(140); float rate = x.Subi - s0;
        x.Annonce(ici * (p.Rayon + p.Altitude(ici))); s0 = x.Subi; j.Voulu = Vector3.Forward; await Images(140); j.Voulu = Vector3.Zero; float fuite = x.Subi - s0;
        Controle("foudre", avant == 0 && touche > 20 && rate == 0 && fuite == 0, $"pendant l'annonce {avant:0}, au coup {touche:0}, à côté {rate:0}, en fuyant au pas {fuite:0}");
        // Orage libre au milieu de chaque biome ordinaire : aucun mal.
        x.FoudreSurOrdre = false; float ailleurs = 0; foreach (var z in Biomes.Terres.Where(z => !Biomes.Special(z))) { var q = p.Regions.FirstOrDefault(r => r.Zone == z); if (q != null) ailleurs += await Subit(q.Dir, 90); }
        int t0 = x.Tombes; Controle("ailleurs, rien", ailleurs == 0, $"{ailleurs:0.0} en neuf biomes");
        // Une plaie s'ouvre, puis se referme.
        if (_m.Survie != null)
        {
            x.FoudreSurOrdre = true; _m.Survie.Insensible = false; g.Rejoint(feu.Nappes[0].Plan.Dir); j.Place(Vector3.Zero, 0); await Images(40); float haut = _m.Survie.Plaies; bool vit = !_m.Survie.Mort; g.Rejoint(p.Depart); j.Place(Vector3.Zero, 0); await Images(60);
            Controle("plaies", haut > 8 && vit && _m.Survie.Plaies < haut, $"{haut:0} puis {_m.Survie.Plaies:0}"); _m.Survie.Insensible = true; x.FoudreSurOrdre = false;
        }
    }

    /// <summary>Course de lieu en lieu, en contournant les obstacles comme un joueur.</summary>
    async Task Balade(float duree)
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; var x = _m.Exploration;
        g.Rejoint(p.Depart); j.Place(Vector3.Zero, Mathf.Pi); x.Carnet.Lieux.Clear(); await Images(5);
        float chemin = 0, t = 0, tBloc = 0, pireBloc = 0, sousSol = 0, tDevie = 0, signe = 1, cote = 0, pireImage = 0; int vides = 0, trouves = 0, abandons = 0, parcMax = 0; var ignore = new HashSet<int>(); Lieu but = null; float tBut = 0;
        x.Trouve += _ => trouves++; long mem0 = GC.GetTotalMemory(true); var d0 = g.Ici(j.GlobalPosition); j.Sprint = true; int noeuds0 = (int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        var montre = System.Diagnostics.Stopwatch.StartNew();
        while (t < duree)
        {
            if (but == null || x.Carnet.Lieux.Contains(but.Id) || tBut > 45)
            {
                if (but != null && !x.Carnet.Lieux.Contains(but.Id)) { ignore.Add(but.Id); abandons++; }
                var ici = g.Ici(j.GlobalPosition); but = p.Lieux.Where(l => !x.Carnet.Lieux.Contains(l.Id) && !ignore.Contains(l.Id)).OrderBy(l => l.Dir.DistanceTo(ici)).FirstOrDefault(); tBut = 0;
                if (but == null) break;
            }
            var v = g.Coeur(but) - j.GlobalPosition; v.Y = 0; v = v.Normalized();
            if (tDevie > 0) v = v.Rotated(Vector3.Up, signe * 1.25f);
            else
            {
                // Comme un joueur : on contourne les eaux profondes et la lave, du même côté tant qu'elles durent.
                bool Passe(Vector3 u) { for (float l = 3; l <= 12; l += 3) { float ax = j.GlobalPosition.X + u.X * l, az = j.GlobalPosition.Z + u.Z * l; if (g.HeightAt(ax, az) < -0.5f || g.Mortel(ax, az)) return false; } return true; }
                if (Passe(v)) cote = 0; else for (int k = 1; k <= 14; k++) { float s = cote != 0 ? cote : k % 2 == 0 ? 1 : -1, a = (cote != 0 ? k : (k + 1) / 2) * 0.22f; var u = v.Rotated(Vector3.Up, s * a); if (Passe(u)) { v = u; cote = s; break; } }
            }
            j.Voulu = v; double m0 = montre.Elapsed.TotalMilliseconds; await Images(10); pireImage = Mathf.Max(pireImage, (float)(montre.Elapsed.TotalMilliseconds - m0) / 10);
            float dt = 10f / 60f; t += dt; tBut += dt; tDevie -= dt;
            var d = g.Ici(j.GlobalPosition); float pas = d.DistanceTo(d0) * p.Rayon; d0 = d; chemin += pas;
            if (pas < 0.25f) { tBloc += dt; pireBloc = Mathf.Max(pireBloc, tBloc); if (tDevie <= 0) { signe = -signe; tDevie = 1.1f; j.SautDemande = true; } } else tBloc = 0;
            sousSol = Mathf.Max(sousSol, g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z) - j.GlobalPosition.Y);
            if (g.EnAttente > 12) vides++; parcMax = Math.Max(parcMax, g.Parcelles);
        }
        j.Voulu = Vector3.Zero; j.Sprint = false;
        long mem = GC.GetTotalMemory(true) - mem0; int noeuds = (int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount) - noeuds0;
        Controle("balade", chemin > t * j.Course * 0.55f && sousSol < 0.6f, $"{chemin:0} m en {t:0} s, sous le sol {sousSol:0.00} m, plus long blocage {pireBloc:0.0} s");
        Controle("découvertes", trouves >= 1 && abandons <= Math.Max(1, trouves), $"{trouves} lieu(x) trouvé(s), {abandons} abandon(s)");
        Controle("chargement", vides < 6 && mem < 400_000_000 && noeuds < 6000, $"{parcMax} parcelles au plus, retards {vides}, mémoire {mem / 1e6:+0;-0} Mo, nœuds {noeuds:+0;-0}, pire image {pireImage:0} ms");
        // Relu depuis le disque, le carnet a gardé les trouvailles.
        Controle("carnet gardé", new Carnet(p.Param).Lieux.SetEquals(x.Carnet.Lieux), $"{x.Carnet.Lieux.Count} lieu(x), {x.Carnet.Regions.Count} région(s)");
    }

    async Task Faune()
    {
        if (_m.Faune == null) return;
        await Images(60);
        var pres = _m.Faune.Betes.Where(b => b.Absent <= 0 && b.Pos.DistanceTo(_m.Joueur.GlobalPosition) < 130f).ToList(); float pire = 0;
        foreach (var b in pres.Where(b => b.Aliment == "proie" && b.Carcasse <= 0)) pire = Mathf.Max(pire, Mathf.Abs(b.Pos.Y - _m.Sol.HeightAt(b.Pos.X, b.Pos.Z)));
        Controle("faune autour du joueur", pres.Count >= 3 && pire < 0.8f, $"{pres.Count} bêtes à moins de 130 m, écart au sol {pire:0.00} m");
    }

    async Task Carte()
    {
        var c = _m.Exploration.Carte; _m.OuvreCarte(true); int i = 0;
        for (; i < 600 && c.Globe.P == null; i++) { await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); OS.DelayMsec(10); }
        bool ok = c.Ouverte && c.Globe.P != null && _m.GetTree().Paused; _m.OuvreCarte(false);
        Controle("carte", ok && !c.Ouverte && !_m.GetTree().Paused);
    }
}
