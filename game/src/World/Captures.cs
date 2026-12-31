using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>Captures automatiques (« --shot=dossier ») : un point de vue par zone, vue d'ensemble, marche, nage.</summary>
public class Captures
{
    readonly Monde _m;
    readonly string _dossier;
    readonly string _seul;
    readonly int _images = 30;

    public Captures(Monde m, string dossier)
    {
        _m = m; _dossier = dossier;
        foreach (var a in OS.GetCmdlineUserArgs()) { if (a.StartsWith("--images=")) _images = int.Parse(a[9..]); if (a.StartsWith("--seul=")) _seul = a[7..]; }
    }

    /// <summary>Laisse vivre la scène n images ; seules les trois dernières sont dessinées (demande --fixed-fps).</summary>
    async Task Images(int n)
    {
        for (int i = 0; i < n; i++)
        {
            RenderingServer.RenderLoopEnabled = i >= n - 4;
            await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    void Enregistre(string nom)
    {
        _m.GetViewport().GetTexture().GetImage().SavePng($"{_dossier}/{nom}.png");
        GD.Print($"[capture] {nom} joueur={_m.Joueur.GlobalPosition} nage={_m.Joueur.Nage} vitesse={_m.Joueur.VitesseSol:0.0} ips={Engine.GetFramesPerSecond()} prim={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} (ombre {_m.GetViewport().GetRenderInfo(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.PrimitivesInFrame)}) dessins={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calcul={(_m.Globe != null ? Bilan.Compte(_m) : default)}");
    }

    bool Voulue(string nom) => _seul == null || Array.IndexOf(_seul.Split(','), nom) >= 0;

    /// <summary>Joueur immobile, caméra de jeu.</summary>
    async Task Pose(string nom, float x, float z, float cap, float lacet, float tangage, float dist = 0)
    {
        if (!Voulue(nom)) return;
        _m.Joueur.Voulu = Vector3.Zero;
        _m.Joueur.Place(new Vector3(x, 0, z), cap);
        _m.Cam.Cadre(_m.Joueur, _m.Sol);
        _m.Cam.Suit = true; _m.Cam.Lacet = lacet; _m.Cam.Tangage = tangage;
        if (dist > 0) _m.Cam.Distance = dist;
        _m.Ambiance.Suit(_m.Sol, _m.Joueur.GlobalPosition, 0, true);
        await Images(_images);
        Enregistre(nom);
    }

    async Task Marche(string nom, float x, float z, Vector3 dir, bool sprint, float lacet, float tangage, int images)
    {
        if (!Voulue(nom)) return;
        _m.Joueur.Place(new Vector3(x, 0, z), Mathf.Atan2(dir.X, dir.Z));
        _m.Cam.Cadre(_m.Joueur, _m.Sol);
        _m.Cam.Suit = true; _m.Cam.Lacet = lacet; _m.Cam.Tangage = tangage;
        _m.Joueur.Sprint = sprint; _m.Joueur.Voulu = dir.Normalized();
        _m.Ambiance.Suit(_m.Sol, _m.Joueur.GlobalPosition, 0, true);
        await Images(images);
        Enregistre(nom);
        _m.Joueur.Voulu = Vector3.Zero;
    }

    async Task Libre(string nom, Vector3 pos, Vector3 cible, float fov = 58)
    {
        if (!Voulue(nom)) return;
        _m.Cam.Suit = false; _m.Cam.Fov = fov;
        _m.Cam.LookAtFromPosition(pos, cible, Vector3.Up);
        await Images(6);
        Enregistre(nom);
    }

    public async Task Lance()
    {
        DirAccess.MakeDirRecursiveAbsolute(_dossier);
        _m.Hud.NoirImmediat(false);
        await Images(4);
        if (_m.Globe != null) { await Planete(); _m.GetTree().Quit(); return; }
        await Pose("depart", 4, 12, 2.4f, 0.1f, 0.10f);
        await Marche("marche", 0, 30, new Vector3(0.6f, 0, -1), true, -0.9f, 0.10f, 60);
        await Pose("marais", -44, -10, -1.9f, 0.9f, 0.10f);
        await Marche("nage", -80, 8, new Vector3(-1, 0, -0.1f), false, 0.9f, 0.20f, 110);
        await Pose("desert", 74, 26, 1.9f, -0.9f, 0.12f);
        await Pose("bosquet", 2, -66, 2.8f, 0.2f, 0.06f);
        await Pose("jungle", -128, 104, 2.3f, -0.9f, 0.05f, 7f);
        await Pose("savane", 128, 108, 0.8f, -2.4f + Mathf.Pi, 0.06f, 7f);
        await Pose("neige", 108, -126, 2.3f, -0.75f, 0.08f, 7f);
        await Pose("lagon", 14, 196, 0.2f, 2.9f, 0.14f, 7f);
        await Pose("spores", -122, -112, -2.4f, 0.8f, 0.05f, 7f);
        await Pose("portrait", -2, 16, 2.0f, 0.25f, 0.02f, 4.6f);
        await Pose("cote", -20, -20, 2.8f, 0.45f, 0.05f, 9f);
        if (Voulue("pause")) { _m.Hud.MontrePause(true); await Images(3); Enregistre("pause"); _m.Hud.MontrePause(false); }
        if (Voulue("mort")) { _m.Hud.MontreMort("Noyée, à bout de forces."); await Images(3); Enregistre("mort"); _m.Hud.CacheMort(); }
        _m.Hud.Visible = Voulue("hud");
        // Vues aériennes : brume allégée, sinon on ne voit rien (jamais le cas en jeu).
        _m.Ambiance.Suit(_m.Sol, new Vector3(Ile.Depart.X, 0, Ile.Depart.Y), 0, true); _m.Ambiance.BrumeLibre = true; _m.Ambiance.Env.FogDensity = 0.0005f;
        await Libre("ensemble", new Vector3(60, 190, 430), new Vector3(0, 0, 20), 60);
        await Libre("dessus", new Vector3(0, 640, 40), new Vector3(0, 0, 0), 60);
        _m.GetTree().Quit();
    }

    /// <summary>Un bon endroit pour montrer un biome : au cœur d'une région, sur un sol dégagé.</summary>
    static Vector3 Endroit(Planete p, Zone z, int rang = 0)
    {
        var q = p.Regions.Where(r => r.Zone == z).OrderBy(r => r.Mer).ThenBy(r => r.Dir.DistanceTo(p.Depart)).ElementAt(rang);
        var b = World.Planete.Base(q.Dir); var mieux = q.Dir; float note = 1e9f; bool eau = z is Zone.Lagon;
        for (int i = 0; i < 260; i++)
        {
            float a = i * 2.4f, l = 9f * Mathf.Sqrt(i) / p.Rayon; var d = (q.Dir + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
            if (p.ZoneAt(d) != z) continue;
            float h = p.Altitude(d), n = eau ? Mathf.Abs(h + 0.9f) : (h < 0.6f ? 5 : 0) + (1 - p.Aplomb(d)) * 20 + Mathf.Max(0, h - 14) * 0.2f + p.Sentier(d) * 0.05f;
            if (n + l * 4 < note) { note = n + l * 4; mieux = d; }
        }
        return mieux;
    }

    /// <summary>Pose la bête au centre, pattes comprises.</summary>
    void Pose(float cap) { float avant = _m.Joueur.GlobalPosition.Y; _m.Joueur.Place(Vector3.Zero, cap); _m.Joueur.Bete?.Walker.Rebase(new Transform3D(Basis.Identity, Vector3.Up * (_m.Joueur.GlobalPosition.Y - avant))); }

    async Task Sur(string nom, Vector3 dir, float lacet, float tangage, float dist = 7f, float cap = 2.4f, Vector3? vers = null, int images = 0)
    {
        if (!Voulue(nom)) return;
        var g = _m.Globe; _m.Joueur.Voulu = Vector3.Zero;
        g.Rejoint(dir, vers); Pose(cap);
        _m.Cam.Cadre(_m.Joueur, g); _m.Cam.Suit = true; _m.Cam.Lacet = lacet; _m.Cam.Tangage = tangage; _m.Cam.Distance = dist;
        _m.Ambiance.Suit(g, Vector3.Zero, 0, true);
        await Images(images > 0 ? images : _images);
        Enregistre(nom);
    }

    /// <summary>Biomes spéciaux : de près, de loin, et leurs dangers à l'œuvre.</summary>
    async Task Speciaux()
    {
        var g = _m.Globe; var p = g.P; var x = _m.Dangers; if (x == null) return; x.FoudreSurOrdre = true; float dt = 1f / 30; bool hud = _m.Hud.Visible; _m.Hud.Visible = false;
        Vector3 Sec(Plan pl, Vector2 u, float de) { for (float l = de; l < de + 60; l += 1.5f) { var d = pl.De(u * l); if (p.Danger(d) > 2.2f && p.Altitude(d) > 0.8f && p.Aplomb(d) > 0.86f) return d; } return pl.De(u * de); }
        // Le premier point sans arbre ni rocher entre l'œil et la bête, ni juste devant.
        async Task<Vector3> Degage(Vector3 d, Vector3 vers, float lacet)
        {
            var pl = new Plan(d, p.Rayon);
            for (int i = 0; i < 24; i++)
            {
                var q = pl.De(new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * 2.6f * Mathf.Sqrt(i)); if (p.Danger(q) < 1.8f || p.Altitude(q) < 0.8f || p.Aplomb(q) < 0.8f) continue;
                g.Rejoint(q, vers); Pose(0); await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.PhysicsFrame); await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.PhysicsFrame); var e = _m.GetWorld3D().DirectSpaceState; float h = g.HeightAt(0, 0); bool libre = true;
                foreach (float a in new[] { lacet, -lacet }) foreach (float c in new[] { -1.4f, 0f, 1.4f }) foreach (float l in new[] { 9f, -13f }) { var o = new Vector3(c, h + 1.6f, 0).Rotated(Vector3.Up, a); libre &= e.IntersectRay(PhysicsRayQueryParameters3D.Create(o, o + new Vector3(0, l > 0 ? 1.4f : 1.8f, l).Rotated(Vector3.Up, a), 1)).Count == 0; }
                if (libre) return q;
            }
            return d;
        }
        async Task Net(string nom, Vector3 d, float lacet, float tangage, float dist, Vector3 vers, int n = 0, float cap = 2.6f)
        {
            if (!Voulue(nom)) return;
            d = await Degage(d, vers, lacet); g.Rejoint(d, vers); Pose(cap); x.Net(); await Sur(nom, d, lacet, tangage, dist, cap, vers, n);
        }
        var feu = p.Contrees.Where(c => c.Zone == Zone.Feu).OrderByDescending(c => c.Coulees.Count).First(); var v = feu.Volcans[0];
        var lac = feu.Nappes.Where(n => !n.Cratere).OrderBy(n => n.Plan.Dir.DistanceTo(v.Plan.Dir)).First(); var vl = v.Plan.Vers(lac.Plan.Dir); var ul = vl.Normalized();
        await Net("feu", Sec(v.Plan, ul, vl.Length() + lac.Rayon + 4), 0.12f, 0.03f, 7f, v.Plan.Dir);
        await Net("feu-coulee", Sec(v.Plan, ul.Rotated(0.16f), v.R * 0.62f), 0.5f, 0.16f, 7f, v.Plan.Dir);
        // De loin : une hauteur à terre, sans lieu bâti tout près.
        Vector3 Loin(Plan pl, float dist) { Vector3 mieux = pl.De(new Vector2(0, dist)); float note = -1e9f; for (int i = 0; i < 90; i++) { float a = i * 2.4f; var d = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (dist + i % 5 * 9f)); float h = p.Altitude(d), n = Mathf.Min(h, 9f) - (p.Aplomb(d) < 0.88f ? 30 : 0) - (p.Lieux.Any(l => l.Dir.DistanceTo(d) * p.Rayon < l.Emprise + 22f) ? 50 : 0) - (p.Regions.Any(r => r.Zone is Zone.Jungle or Zone.Bosquet && p.RegionAt(d) == r) ? 40 : 0); if (h < 1f) continue; if (n > note) { note = n; mieux = d; } } return mieux; }
        await Net("feu-loin", Loin(v.Plan, 185f), 0.22f, 0.0f, 7f, v.Plan.Dir);
        await Net("feu-cratere", v.Plan.De(ul.Rotated(1.6f) * v.Rc * 1.06f), 0.1f, 0.22f, 7f, v.Plan.Dir);
        await Net("feu-pays", Endroit(p, Zone.Feu), 0.4f, 0.06f, 7f, feu.Plan.De(new Vector2(0, 60)));
        var so = p.Contrees.Where(c => c.Zone == Zone.Soufre).OrderByDescending(c => c.Geysers.Count).First(); var ba = so.Nappes[0]; var gy = so.Geysers.OrderBy(q => q.Dir.DistanceTo(ba.Plan.Dir)).First(); var ug = ba.Plan.Vers(gy.Dir).Normalized();
        float Avant(float s) => gy.Periode - gy.Duree - s - gy.Phase;
        x.Temps = Avant(-1.8f + 26 * dt); await Net("soufre", Sec(ba.Plan, -ug, ba.Rayon + 3), 0.10f, 0.16f, 7f, gy.Dir, 26);
        x.Temps = Avant(0.6f + 14 * dt); await Net("soufre-annonce", new Plan(gy.Dir, p.Rayon).De(new Vector2(0, 8.5f)), 0.4f, 0.12f, 7f, gy.Dir, 14);
        x.Temps = Avant(-2f + 26 * dt); await Net("soufre-loin", Loin(new Plan(gy.Dir, p.Rayon), 80f), 0.22f, 0.02f, 7f, gy.Dir, 26);
        await Net("soufre-bassin", Sec(ba.Plan, ug.Rotated(1.4f), ba.Rayon + 2), 0f, 0.42f, 9f, ba.Plan.Dir);
        var cr = p.Contrees.First(c => c.Zone == Zone.Cristal); var ce = Endroit(p, Zone.Cristal);
        await Net("cristal", ce, 0.5f, 0.06f, 7f, cr.Plan.De(new Vector2(0, 60))); await Net("cristal-2", ce, 2.6f, 0.02f, 6f, cr.Plan.De(new Vector2(0, 60)));
        await Net("cristal-loin", Loin(cr.Plan, 150f), 0.22f, 0.02f, 7f, cr.Plan.Dir);
        var fo = p.Contrees.First(c => c.Zone == Zone.Foudre); var fe = await Degage(Endroit(p, Zone.Foudre), fo.Plan.De(new Vector2(0, 60)), 0.12f); var pf = new Plan(fe, p.Rayon); var but = pf.De(new Vector2(0, -26));
        async Task Coup(string nom, float s, int n, float lacet) { if (!Voulue(nom)) return; g.Rejoint(fe, but); Pose(2.6f); await Images(2); var cimes = new System.Collections.Generic.List<Vector3>(); g.Cimes(fe * (p.Rayon + p.Altitude(fe)), 60, cimes); var c = cimes.Where(c => (c.Normalized() - fe).Dot((but - fe).Normalized()) * p.Rayon > 12).OrderByDescending(c => (c.Normalized() - fe).Normalized().Dot((but - fe).Normalized()) * 20 + c.Length() - p.Rayon - p.Altitude(c)).DefaultIfEmpty(but * (p.Rayon + p.Altitude(but))).First(); g.Rejoint(fe, c.Normalized()); x.Annonce(c); await Sur(nom, fe, lacet, 0.02f, 7f, 2.6f, c.Normalized(), n); await Images(100); }
        await Coup("foudre", 0, Mathf.CeilToInt((World.Dangers.PreavisFoudre + 0.02f) / dt) + 2, 0.12f); await Coup("foudre-annonce", 0, (int)(World.Dangers.PreavisFoudre * 0.75f / dt), 0.12f);
        await Net("foudre-calme", fe, 0.9f, 0.05f, 7f, but);
        // Éboulis des cuvettes : les trois plus gros, vus du fond, puis du dessus.
        if (Voulue("eboulis"))
        {
            var l = new System.Collections.Concurrent.ConcurrentBag<(float h, Vector3 d)>(); int np = p.NP;
            System.Threading.Tasks.Parallel.For(0, 6 * np * np, k => { int f = k / np / np, a = k / np % np, b = k % np; var q = p.Parcelle(f, a, b); for (int i = 0; i <= World.Planete.C; i += 2) for (int j = 0; j <= World.Planete.C; j += 2) { var v = q[i * (World.Planete.C + 1) + j]; float h = v.Length() - p.Calcule(f, a * World.Planete.C + i, b * World.Planete.C + j).Length(); if (h > 0.6f && p.Marche(v.Normalized()) > 0.6f) l.Add((h, v.Normalized())); } });
            var pris = new System.Collections.Generic.List<Vector3>(); foreach (var (h, d) in l.OrderByDescending(x => x.h)) { if (pris.Any(o => o.DistanceTo(d) * p.Rayon < 60f)) continue; pris.Add(d); if (pris.Count == 3) break; }
            GD.Print($"[capture] {l.Count} sommets relevés de plus de 60 cm ; les plus gros : {string.Join(" ; ", pris.Select(d => $"{l.Where(x => x.d == d).Max(x => x.h):0.0} m en {Biomes.Nom(p.ZoneAt(d))}"))}");
            for (int i = 0; i < pris.Count; i++) { var pl = new Plan(pris[i], p.Rayon); var bas = Vector2.Zero; float m = 1e9f; for (int k = 0; k < 120; k++) { var u = new Vector2(Mathf.Cos(k * 2.4f), Mathf.Sin(k * 2.4f)) * Mathf.Sqrt(k) * 1.1f; float h = p.Altitude(pl.De(u)); if (h < m) { m = h; bas = u; } } await Sur($"eboulis{i}", pl.De(bas), 0.35f, 0.25f, 9f, 2.6f, pris[i], 12); await Sur($"eboulis{i}h", pl.De(-bas * 0.3f), 2.6f, 0.75f, 16f, 2.6f, pris[i], 6); 
                // De loin, depuis les airs : à 230 m à la longue-vue (sol à mi-distance), puis à 400 m avec l'œil du jeu (sol lointain).
                foreach (var (suffixe, loin, champ) in new[] { ("l", 230f, 9f), ("m", 400f, 60f) }) if (Voulue($"eboulis{i}{suffixe}"))
                {
                    _m.Globe.Rejoint(pl.De(new Vector2(loin, 0)), pris[i]); Pose(2.6f); await Images(6); var vise = _m.Globe.VersScene(pris[i] * (p.Rayon + p.Altitude(pris[i]))); var o = new Vector3(0, _m.Globe.HeightAt(0, 0) + 75f, 0);
                    var cam = new Camera3D { Fov = champ, Far = 2000f }; _m.AddChild(cam); cam.LookAtFromPosition(o, vise, Vector3.Up); cam.MakeCurrent(); await Images(3); Enregistre($"eboulis{i}{suffixe}"); _m.Cam.MakeCurrent(); cam.QueueFree();
                } }
        }
        if (Voulue("foudre-loin")) { var d = await Degage(Loin(fo.Plan, 190f), fo.Plan.Dir, 0.22f); await Sur("foudre-loin", d, 0.22f, 0.0f, 7f, 2.6f, fo.Plan.Dir, 6); x.Eclair(fo.Plan.Dir * (p.Rayon + p.Altitude(fo.Plan.Dir)), 1f); await Images(4); Enregistre("foudre-loin"); }
        if (Voulue("atteinte")) { _m.Hud.Visible = true; await Sur("atteinte", lac.Plan.De(-ul * (lac.Rayon * 0.75f)), 0.12f, 0.1f, 7f, 2.6f, v.Plan.Dir, 14); _m.Hud.Visible = false; }
        _m.Hud.Visible = hud;
    }

    async Task Planete()
    {
        var g = _m.Globe; var p = g.P;
        await Sur("depart", p.Depart, 0.1f, 0.10f, 5.5f);
        foreach (var (nom, z, lacet) in new[] { ("prairie", Zone.Prairie, 0.4f), ("marais", Zone.Marais, 0.9f), ("desert", Zone.Desert, -0.9f), ("bosquet", Zone.Bosquet, 0.2f), ("jungle", Zone.Jungle, -0.6f), ("savane", Zone.Savane, 0.7f), ("neige", Zone.Neige, -0.75f), ("lagon", Zone.Lagon, 0.5f), ("spores", Zone.Champignons, 0.8f) })
            await Sur(nom, Endroit(p, z), lacet, 0.08f);
        await Speciaux();
        // Un lieu de chaque genre, vu de loin puis de près.
        foreach (var l in p.Lieux.Where(l => !l.Cache && l.Merveille == null).GroupBy(l => l.Genre).Select(x => x.First()))
        {
            var b = World.Planete.Base(l.Dir);
            foreach (var (suf, recul) in new[] { ("", 2.6f), ("-loin", 7f) })
            {
                var d = (l.Dir + b.Z * (l.Emprise * recul + 4f) / p.Rayon).Normalized();
                await Sur("lieu-" + l.Genre.ToString().ToLowerInvariant() + suf, d, 0f, 0.05f, 7f, Mathf.Pi, l.Dir);
            }
        }
        await CapturesMerveilles.Lance(_m, Voulue, Images, Enregistre);
        if (Voulue("decouverte"))
        {
            var l = p.Lieux.OrderBy(l => l.Dir.DistanceTo(p.Depart)).First(); var b = World.Planete.Base(l.Dir);
            await Sur("decouverte", (l.Dir + b.Z * (l.Emprise * 0.9f + 3f) / p.Rayon).Normalized(), 0f, 0.05f, 7f, Mathf.Pi, l.Dir, 40);
        }
        foreach (var (nom, reg, recul) in new[] { ("troupeau", Regime.Herbivore, 11f), ("meute", Regime.Omnivore, 8f), ("fauve", Regime.Carnivore, 7f) })
        {
            if (!Voulue(nom) || _m.Sauvages is not { } v) continue;
            var n = v.Nids.Where(n => n.E.Regime == reg && p.Aplomb(n.Dir) > 0.96f && n.E.Pays is not (Zone.Marais or Zone.Lagon)).OrderBy(n => n.Dir.DistanceTo(p.Depart)).ElementAt(OS.GetCmdlineUserArgs().Contains("--autre") ? 2 : 0);
            var b = World.Planete.Base(n.Dir); g.Rejoint((n.Dir + b.Z * recul / p.Rayon).Normalized(), n.Dir); _m.Joueur.Place(Vector3.Zero, Mathf.Pi); RenderingServer.RenderLoopEnabled = false;
            _m.Cam.Cadre(_m.Joueur, g); _m.Cam.Lacet = 0.55f; _m.Cam.Tangage = 0.16f; _m.Ambiance.Suit(g, Vector3.Zero, 0, true); v.Actives = true;
            v.Presse = true; await Images(110); int rang = 0; foreach (var q in n.Membres) { q.Pos = new Vector3(-3.4f + rang * 2.3f, 0, -5.5f - (rang % 2) * 2.6f); q.Cap = 1.2f + rang * 1.1f; q.Etat = rang % 2 == 0 ? Etat.Mange : Etat.Repos; q.T = 20; q.Pense = 20; rang++; }
            await Images(50); if (reg == Regime.Carnivore) { var f = n.Membres[0]; f.Pos = new Vector3(-0.6f, 0, -4.2f); f.Joueur = true; f.Etat = Etat.Menace; f.T = 9; await Images(26); }
            RenderingServer.RenderLoopEnabled = true; await Images(8); Enregistre(nom);
        }
        if (Voulue("visiteur") && _m.Sauvages is { } sv)
        {
            var n = sv.Nids.Where(n => n.E.Regime == Regime.Herbivore && p.Aplomb(n.Dir) > 0.96f && n.E.Pays is Zone.Prairie or Zone.Savane).OrderBy(n => n.Dir.DistanceTo(p.Depart)).First(); var b = World.Planete.Base(n.Dir);
            g.Rejoint((n.Dir + b.Z * 24f / p.Rayon).Normalized(), n.Dir); _m.Joueur.Place(Vector3.Zero, Mathf.Pi); RenderingServer.RenderLoopEnabled = false; sv.Presse = true; for (int i = 0; i < 160 && n.Membres.Count < 3; i++) await Images(1); GD.Print($"[capture] {Time.GetTicksMsec() / 1000} s, visiteur : {n.E.Nom}, {n.Membres.Count} bêtes, vient {_m.Visiteurs.Vient(n.Membres[0])}");
            // La visite est jouée d'un trait : une image logicielle coûte des secondes.
            for (int i = 0; i < 900 && _m.Visiteurs.Ou != Visiteurs.Phase.Leve; i++) _m.Visiteurs._PhysicsProcess(1 / 30.0); for (int i = 0; i < 118; i++) _m.Visiteurs._PhysicsProcess(1 / 30.0);
            GD.Print($"[capture] {Time.GetTicksMsec() / 1000} s, {_m.Visiteurs.Ou}"); await Images(8);
            var o = n.Membres[0].Pos - _m.Joueur.GlobalPosition; _m.Cam.Cadre(_m.Joueur, g); _m.Cam.Lacet = Mathf.Atan2(o.X, o.Z) + Mathf.Pi + 0.12f; _m.Cam.Tangage = -0.36f; _m.Ambiance.Suit(g, Vector3.Zero, 0, true); await Images(3); RenderingServer.RenderLoopEnabled = true; await Images(6); Enregistre("visiteur");
        }
        if (Voulue("filtre"))   // debout dans l'eau peu profonde, bec retourné
        {
            g.Rejoint(p.HautFond(p.Depart)); var j = _m.Joueur; j.Place(Vector3.Zero, 0.6f); RenderingServer.RenderLoopEnabled = false; _m.Survie.Insensible = true; _m.Survie.Faim = 30; _m.Survie.Soif = _m.Survie.SoifMax;
            _m.Cam.Cadre(j, g); _m.Cam.Lacet = 0.6f + 1.45f; _m.Cam.Tangage = 0.10f; _m.Ambiance.Suit(g, Vector3.Zero, 0, true); await Images(60);
            _m.Survie.Agit = true; await Images(240); RenderingServer.RenderLoopEnabled = true; await Images(6); Enregistre("filtre"); _m.Survie.Agit = false;
        }
        if (Voulue("flotte"))   // en surface : nage lente, vue de côté, puis au repos
        {
            g.Rejoint(p.EauLibre(p.Depart, 6f)); var j = _m.Joueur; j.Place(Vector3.Zero, 0.6f); RenderingServer.RenderLoopEnabled = false; _m.Survie.Insensible = true;
            _m.Cam.Cadre(j, g); _m.Cam.Lacet = 0.6f + 1.45f; _m.Cam.Tangage = 0.12f; _m.Ambiance.Suit(g, Vector3.Zero, 0, true); await Images(60);
            j.Voulu = new Vector3(Mathf.Sin(0.6f), 0, Mathf.Cos(0.6f)); await Images(40); RenderingServer.RenderLoopEnabled = true; await Images(6); Enregistre("flotte-nage"); j.Voulu = Vector3.Zero; await Images(40); Enregistre("flotte-repos");
        }
        // Sous la surface : entre deux eaux, puis au ras du fond.
        foreach (var (nom, zone, bas) in new[] { ("fonds", Zone.Mer, 0.35f), ("fonds-bas", Zone.Mer, 0.8f), ("fonds-lagon", Zone.Lagon, 0.6f) })
        {
            if (!Voulue(nom)) continue;
            var d = p.EauLibre(zone == Zone.Lagon ? Endroit(p, zone) : p.Depart, zone == Zone.Lagon ? 3f : 8f); g.Rejoint(d); var j = _m.Joueur; j.Place(Vector3.Zero, 0.6f); RenderingServer.RenderLoopEnabled = false;
            _m.Cam.Cadre(j, g); _m.Cam.Suit = true; _m.Cam.Lacet = 0.6f + 2.2f; _m.Cam.Tangage = 0.02f; _m.Ambiance.Suit(g, Vector3.Zero, 0, true); _m.Survie.Insensible = true;
            await Images(10); j.Pique = true; for (int i = 0; i < 200 && j.Fond < (j.ProfondeurEau - j.HauteurCorps * 1.5f) * bas; i++) await Images(1); j.Pique = false;
            j.Voulu = new Vector3(Mathf.Sin(0.6f), 0, Mathf.Cos(0.6f)); await Images(40); RenderingServer.RenderLoopEnabled = true; await Images(6); Enregistre(nom); j.Voulu = Vector3.Zero;
        }
        await CapturesFonds.Lance(_m, Voulue, Images, Enregistre);
        await EssaisPistes.Captures(_m, Voulue, Images, Enregistre);
        await CapturesCreux.Lance(_m, Voulue, Images, Enregistre);
        await CapturesCiel.Lance(_m, Voulue, Images, Enregistre); await CapturesSecrets.Lance(_m, Voulue, Images, Enregistre); await EssaisVestiges.Captures(_m, Voulue, Images, Enregistre);
        if (Voulue("carte"))
        {
            for (int i = 0; i < p.Regions.Count; i += 2) _m.Exploration.Carnet.Regions.Add(i); for (int i = 0; i < p.Lieux.Count; i += 5) _m.Exploration.Carnet.Lieux.Add(i);
            _m.OuvreCarte(true); while (_m.Exploration.Carte.Globe.P == null) await Images(1); await Images(4); Enregistre("carte"); _m.OuvreCarte(false);
        }
        // En pleine course, la même image juste avant et juste après chaque changement de forme du décor : ce qui diffère est ce que l'œil verrait sauter.
        foreach (var (nom, zone) in new[] { ("course-bosquet", Zone.Bosquet), ("course-prairie", Zone.Prairie), ("course-neige", Zone.Neige) })
        {
            if (!Voulue(nom)) continue; var j = _m.Joueur; if (_m.Sauvages != null) _m.Sauvages.Actives = false; g.Rejoint(Endroit(p, zone)); j.Place(Vector3.Zero, Mathf.Pi); _m.Cam.Cadre(j, g); _m.Cam.Suit = true; _m.Cam.Lacet = 0f; _m.Cam.Tangage = 0.1f; _m.Ambiance.Suit(g, Vector3.Zero, 0, true); _m.Survie.Insensible = true;
            RenderingServer.RenderLoopEnabled = false; j.Voulu = Vector3.Forward; j.Sprint = true; await Images(70);
            for (int i = 0; i < 12; i++)
            {
                g.FormesFigees = true; await Images(4); _m.GetTree().Paused = true; Engine.TimeScale = 0; RenderingServer.RenderLoopEnabled = true; await Images(3); Enregistre($"{nom}-{i:00}-a");
                g.FormesFigees = false; g.SuitFormes(true); await Images(3); Enregistre($"{nom}-{i:00}-b"); RenderingServer.RenderLoopEnabled = false; Engine.TimeScale = 1; _m.GetTree().Paused = false;
            }
            RenderingServer.RenderLoopEnabled = true; j.Voulu = Vector3.Zero; j.Sprint = false;
        }
        if (Voulue("marche"))
        {
            g.Rejoint(Endroit(p, Zone.Prairie)); _m.Joueur.Place(Vector3.Zero, Mathf.Pi); _m.Cam.Cadre(_m.Joueur, g); _m.Cam.Suit = true; _m.Cam.Lacet = -0.8f; _m.Cam.Tangage = 0.1f;
            _m.Joueur.Voulu = Vector3.Forward; _m.Joueur.Sprint = true; await Images(75); Enregistre("marche"); _m.Joueur.Voulu = Vector3.Zero;
        }
        _m.Hud.Visible = false; _m.Ambiance.BrumeLibre = true;
        if (Voulue("haut") || Voulue("orbite"))
        {
            g.Rejoint(p.Depart); _m.Ambiance.Suit(g, Vector3.Zero, 0, true); _m.Ambiance.Env.FogDensity = 0.0006f;
            await Libre("haut", new Vector3(0, 130, 230), new Vector3(0, -10, -40), 62);
            await Libre("orbite", new Vector3(0, 520, 700), new Vector3(0, -350, 0), 62);
        }
    }
}
