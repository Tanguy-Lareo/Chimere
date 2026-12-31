using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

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
        Controle("posé au départ", _m.Joueur.Aquatique ? _m.Joueur.ProfondeurEau > 1f : Mathf.Abs(h0) < 0.35f && j.ProfondeurEau < 0.1f, $"écart {h0:0.00} m");

        bool vie = OS.GetCmdlineUserArgs().Contains("--vie");
        if (OS.GetCmdlineUserArgs().Contains("--merveilles")) { if (_m.Sauvages != null) _m.Sauvages.Actives = false; await new EssaisMerveilles(_m, Controle, Images).Lance(); }
        else if (vie) await Vie(); else { if (_m.Sauvages != null) _m.Sauvages.Actives = false; 
            // Un volet à la fois pour qui est pressé : --volet=sols|dangers|balade|vol|faune.
            string volet = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--volet="))?[8..]; bool V(string n) => volet == null || volet.Split(',').Contains(n);
            if (V("sols")) { await Sols(); await Aretes(); }
            if (V("dangers")) await Dangers();
            if (V("balade")) await Balade(duree);
            if (V("vol")) await Vol();
            if (V("nage")) await Nage();
            if (volet == "acces") await EssaisAcces.Lance(_m, Controle, Images);
            if (volet == "aplomb") await EssaisAplomb.Lance(_m, Controle, Images);
            if (volet == "berges") await EssaisAcces.Berges(_m, Controle, Images);
            if (volet == "noyade") await EssaisNage.Lance(_m, Controle, Images);
            if (volet == "pistes") await EssaisPistes.Lance(_m, Controle, Images);
            if (volet == "vestiges") await EssaisVestiges.Lance(_m, Controle, Images);
            if (volet == "chemins") await Acces.Lance(_m, Controle, Images);
            if (volet == "bilan") await Bilan.Lance(_m, Controle, Images);
            if (V("fonds")) await EssaisFonds.Lance(_m, Controle, Images);
            if (V("creux")) await EssaisCreux.Lance(_m, Controle, Images);
            if (volet != null && V("galeries")) await EssaisCreuxVie.Lance(_m, Controle, Images);
            if (volet != null && V("secrets")) await EssaisSecrets.Lance(_m, Controle, Images);
            if (volet != null && V("heures")) await EssaisHeures.Lance(_m, Controle, Images);
            if (volet == "gibier") await EssaisGibier.Lance(_m, Controle, Images);
            if (volet == "predation") await EssaisPredation.Lance(_m, Controle, Images);
            if (volet == "arrivees") await EssaisPredation.Arrivees(_m, Controle, Images);
            if (V("faune")) { await Faune(); await Carte(); }
        }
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
                // Sur la paroi d'une merveille, l'altitude annoncée n'est qu'approchée : c'est la recette des merveilles qui la contrôle.
                if (h - p.Altitude(g.Ici(new Vector3(x, h, z))) > 0.05f) continue;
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
        // La rive la plus plate d'une nappe : à pied sec, puis dedans. Au fond d'un cratère, aucune n'est vraiment plane.
        async Task Bord(string nom, Nappe n, string cause)
        {
            Vector3 sec = default; float plate = 0.77f; for (int i = 0; i < 72; i++) { float a = i * 0.0873f; Vector2 u = new(Mathf.Cos(a), Mathf.Sin(a)); var d = n.Plan.De(u * (n.Rive(u.X, u.Y) + 2.2f)); if (p.Danger(d) > 1.7f && p.Aplomb(p.Sol(d)) is var q && q > plate) { plate = q; sec = d; } }
            if (sec == default) { Controle(nom, false, "aucune rive praticable (40°)"); return; }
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
        await Subit(plat, 5); var ici = g.Ici(j.GlobalPosition); float s0 = x.Subi; x.Annonce(ici * (p.Rayon + p.Altitude(ici))); await Images(120); float avant = x.Subi - s0; await Images(30); float touche = x.Subi - s0;
        s0 = x.Subi; var cote = new Plan(ici, p.Rayon).De(new Vector2(World.Dangers.RayonFoudre + 0.8f, 0)); x.Annonce(cote * (p.Rayon + p.Altitude(cote))); await Images(160); float rate = x.Subi - s0;
        // Fuir au pas doit suffire, où que l'on parte ; un tronc peut barrer un côté, pas deux.
        int pris = 0; string pas = "";
        for (int t = 0; t < 4; t++)
        {
            await Subit(ici, 3); x.Annonce(ici * (p.Rayon + p.Altitude(ici))); s0 = x.Subi; j.Voulu = Vector3.Forward.Rotated(Vector3.Up, t * Mathf.Pi / 2);
            await Images(136); float loinDe = g.Ici(j.GlobalPosition).DistanceTo(ici) * p.Rayon; await Images(26); j.Voulu = Vector3.Zero; if (x.Subi > s0) pris++; pas += $" {loinDe:0.0}";
        }
        Controle("foudre", avant == 0 && touche > 20 && rate == 0 && pris <= 1, $"pendant l'annonce {avant:0}, au coup {touche:0}, à côté {rate:0}, fuite au pas : prise {pris} fois sur 4 (rayon {World.Dangers.RayonFoudre:0.0} m, parcouru{pas} m)");
        // Orage libre au milieu de chaque biome ordinaire : aucun mal.
        x.FoudreSurOrdre = false; float ailleurs = 0; foreach (var z in Biomes.Terres.Where(z => !Biomes.Special(z))) { var q = p.Regions.FirstOrDefault(r => r.Zone == z); if (q != null) ailleurs += await Subit(q.Dir, 90); }
        int t0 = x.Tombes; Controle("ailleurs, rien", ailleurs == 0, $"{ailleurs:0.0} en neuf biomes");
        // Une plaie s'ouvre, puis se referme.
        if (_m.Survie != null)
        {
            x.FoudreSurOrdre = true; _m.Survie.Insensible = false; g.Rejoint(feu.Nappes[0].Plan.Dir); j.Place(Vector3.Zero, 0); await Images(40); float haut = _m.Survie.Plaies; bool vit = !_m.Survie.Mort; g.Rejoint(p.Depart); j.Place(Vector3.Zero, 0); await Images(480);
            Controle("plaies", haut > 8 && vit && _m.Survie.Plaies < haut, $"{haut:0} puis {_m.Survie.Plaies:0}"); _m.Survie.Insensible = true; x.FoudreSurOrdre = false;
        }
    }

    /// <summary>Course de lieu en lieu, en contournant les obstacles comme un joueur.</summary>
    async Task Balade(float duree)
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; var x = _m.Exploration;
        g.Rejoint(p.Depart); j.Place(Vector3.Zero, Mathf.Pi); x.Carnet.Lieux.Clear(); await Images(5);
        float chemin = 0, t = 0, tBloc = 0, pireBloc = 0, sousSol = 0, tDevie = 0, signe = 1, cote = 0, pireImage = 0; int vides = 0, trouves = 0, abandons = 0, parcMax = 0, butes = 0; Lieu gene = null; var ancre = Vector3.Up * 9f; var ignore = new HashSet<int>(); Lieu but = null; float tBut = 0;
        x.Trouve += _ => trouves++; long mem0 = GC.GetTotalMemory(true); var d0 = g.Ici(j.GlobalPosition); j.Sprint = true; int noeuds0 = (int)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        var montre = System.Diagnostics.Stopwatch.StartNew();
        while (t < duree)
        {
            if (but == null || x.Carnet.Lieux.Contains(but.Id) || tBut > 45)
            {
                if (but != null && !x.Carnet.Lieux.Contains(but.Id)) { ignore.Add(but.Id); abandons++; }
                var ici = g.Ici(j.GlobalPosition); var quitte = but; but = p.Lieux.Where(l => !l.Cache && !x.Carnet.Lieux.Contains(l.Id) && !ignore.Contains(l.Id)).OrderBy(l => l.Dir.DistanceTo(ici)).FirstOrDefault(); tBut = 0;
                if (but == null) break;
                // Le lieu qu'on vient de voir n'est pas une porte : on repart en le contournant, par le plus court.
                if (quitte != null) { gene = quitte; var c = g.Coeur(gene) - j.GlobalPosition; var w = g.Coeur(but) - j.GlobalPosition; signe = new Vector3(c.Z, 0, -c.X).Dot(w) >= 0 ? 1 : -1; tDevie = 0; }
            }
            var v = g.Coeur(but) - j.GlobalPosition; v.Y = 0; v = v.Normalized();
            // Le lieu où l'on a buté : on en fait le tour, toujours du même côté, jusqu'à l'avoir derrière soi.
            if (gene != null)
            {
                var c = g.Coeur(gene) - j.GlobalPosition; c.Y = 0; float dc = c.Length();
                if (gene == but || dc > 24f || c.Dot(v) < 0) gene = null;
                else if (tDevie <= 0) { var tour = c.Normalized().Rotated(Vector3.Up, signe * Mathf.Pi / 2); v = (tour - c.Normalized() * Mathf.Clamp((17f - dc) / 6f, -0.6f, 1f)).Normalized(); }
            }
            if (tDevie > 0) v = v.Rotated(Vector3.Up, signe * Mathf.Min(1.25f + 0.22f * (butes - 1), 2.3f));
            else
            {
                // Comme un joueur : on contourne les eaux profondes et la lave, du même côté tant qu'elles durent.
                bool Passe(Vector3 u) { for (float l = 3; l <= 12; l += 3) { float ax = j.GlobalPosition.X + u.X * l, az = j.GlobalPosition.Z + u.Z * l; if (g.HeightAt(ax, az) < -0.5f || g.Mortel(ax, az)) return false; } return true; }
                if (Passe(v)) cote = 0; else for (int k = 1; k <= 14; k++) { float s = cote != 0 ? cote : k % 2 == 0 ? 1 : -1, a = (cote != 0 ? k : (k + 1) / 2) * 0.22f; var u = v.Rotated(Vector3.Up, s * a); if (Passe(u)) { v = u; cote = s; break; } }
            }
            j.Voulu = v; double m0 = montre.Elapsed.TotalMilliseconds; await Images(10); pireImage = Mathf.Max(pireImage, (float)(montre.Elapsed.TotalMilliseconds - m0) / 10);
            float dt = 10f / 60f; t += dt; tBut += dt; tDevie -= dt;
            var d = g.Ici(j.GlobalPosition); float pas = d.DistanceTo(d0) * p.Rayon; d0 = d; chemin += pas;
            if (pas < 0.25f) { tBloc += dt; pireBloc = Mathf.Max(pireBloc, tBloc); if (tBloc > 2f && tBloc - dt <= 2f) GD.Print($"[essai]       bloqué en {g.ZoneAt(j.GlobalPosition.X, j.GlobalPosition.Z)}, près de {p.Lieux.Where(l => !l.Marin).Select(l => ($"{l.Genre} {l.Nom}", l.Dir.DistanceTo(d) * p.Rayon)).MinBy(l => l.Item2)}, but {but.Genre} à {g.Coeur(but).DistanceTo(j.GlobalPosition):0} m, vitesse {j.VitesseSol:0.0}, sol {j.GlobalPosition.Y - g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):+0.0}, 2 m devant {g.HeightAt(j.GlobalPosition.X + v.X * 2, j.GlobalPosition.Z + v.Z * 2) - j.GlobalPosition.Y:+0.0} m, détourné {cote:0}, contact {(j.GetSlideCollisionCount() > 0 ? (j.GetSlideCollision(j.GetSlideCollisionCount() - 1).GetCollider() as Node)?.Name : "rien")}, heure {t:0.0}");
                // Comme un joueur devant un mur : chaque fois qu'on y revient buter, on le longe plus loin.
                if (tDevie <= 0) { butes = d.DistanceTo(ancre) * p.Rayon < 14f ? butes + 1 : 1; if (butes == 1) { ancre = d; signe = -signe; } else if (butes % 4 == 0) signe = -signe;
                    gene = p.Lieux.Where(l => l != but && !l.Marin && l.Dir.DistanceTo(d) * p.Rayon < 16f).OrderBy(l => l.Dir.DistanceTo(d)).FirstOrDefault(); tDevie = 1.1f * butes; j.SautDemande = true; } } else tBloc = 0;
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

    /// <summary>S'envoler, monter, planer, piquer, se poser ; et rester à terre quand on n'a pas d'ailes.</summary>
    async Task Vol()
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; g.Rejoint(p.Depart); j.Place(Vector3.Zero, Mathf.Pi); await Images(10);
        async Task Saute() { j.SautDemande = true; await Images(14); j.SautDemande = true; await Images(3); }
        if (j.Aisance < 0.5f) { await Saute(); Controle("sans ailes, pas de vol", !j.EnVol, $"aisance {j.Aisance:0.00}"); await Images(90); return; }
        await Saute(); bool parti = j.EnVol; j.ToucheSaut = true; j.Voulu = Vector3.Forward; await Images(300); float haut = j.Altitude, v = j.VitesseSol;
        Controle("envol", parti && (j.Aisance >= 1f ? haut > 12f : haut < 6f), $"aisance {j.Aisance:0.00}, {haut:0.0} m après 5 s, {v:0.0} m/s");
        j.ToucheSaut = false; float y0 = j.GlobalPosition.Y; var d0 = g.Ici(j.GlobalPosition); await Images(180); float chute = y0 - j.GlobalPosition.Y, loin = g.Ici(j.GlobalPosition).DistanceTo(d0) * p.Rayon;
        Controle("plané", j.EnVol && chute is > 0.3f and < 9f && loin > chute * 4f, $"{loin:0} m parcourus pour {chute:0.0} m perdus");
        y0 = j.GlobalPosition.Y; j.Voulu = Vector3.Forward.Rotated(Vector3.Up, 2f); float cap0 = j.Cap; await Images(60); float vire = Mathf.Abs(Mathf.AngleDifference(cap0, j.Cap));
        Controle("virage", vire > 0.5f, $"{Mathf.RadToDeg(vire):0}° en une seconde"); j.Voulu = Vector3.Forward;
        j.ToucheSaut = true; await Images(240); j.ToucheSaut = false; y0 = j.GlobalPosition.Y; j.Pique = true; await Images(75); j.Pique = false; float pique = y0 - j.GlobalPosition.Y;
        Controle("piqué", pique > 4f, $"{pique:0.0} m en 1,25 s, {j.VitesseSol:0.0} m/s");
        if (j.Aisance >= 1f && _m.Survie is { } su && _m.Sauvages is { } sv && sv.Nids.Where(q => q.Membres.All(b => !b.Marine) && _m.Globe.P.Altitude(q.Dir) > 1f && q != _m.Aventure?.Foyer && !q.E.Unique && q.E.Stats.Aisance < 1f).OrderBy(q => q.Dir.DistanceTo(g.Ici(j.GlobalPosition))).FirstOrDefault() is { } nid)
        {
            // Un vrai piqué : dix mètres plus haut, droit sur la bête ; le même coup posé à terre sert de mesure.
            g.Rejoint(nid.Dir); j.Place(Vector3.Zero, Mathf.Pi); await Images(120); var c = sv.Betes.Where(b => b.Libre && b.Vivante && b.Nid == nid).OrderBy(b => b.Pos.DistanceTo(j.GlobalPosition)).FirstOrDefault(); float coup = 0, vif = 0; bool sonnee = false;
            for (int e = 0; e < 4 && c != null && coup <= 0; e++)
            {
                c.E.Vie = 400; foreach (var b in nid.Membres) b.Vie = 400; await Saute(); j.ToucheSaut = true; for (int i = 0; i < 900 && j.Altitude < 11f; i++) { j.Voulu = (c.Pos - j.GlobalPosition with { Y = 0 }).Normalized() * (new Vector2(c.Pos.X - j.GlobalPosition.X, c.Pos.Z - j.GlobalPosition.Z).Length() > 15 ? 1 : -1); await Images(1); }
                j.ToucheSaut = false; bool porte = false; float Reste() => nid.Membres.Min(b => b.Vie); float vie = Reste();
                for (int i = 0; i < 700 && Reste() >= vie - 1 && (j.EnVol || i < 60); i++)
                {
                    var d = c.Pos - j.GlobalPosition; float plat = new Vector2(d.X, d.Z).Length(); j.Voulu = (d with { Y = 0 }).Normalized(); float t = -d.Y / Mathf.Max(6f, -j.Velocity.Y); j.Pique = plat < j.VitesseSol * t + 5f; vif = Mathf.Max(vif, j.Velocity.Length()); if (!porte && d.Length() - c.Rayon < su.Elan + 0.18f * j.Velocity.Length()) { porte = su.Attaque(); } await Images(1);
                }
                j.Pique = false; await Images(30); coup = vie - Reste(); sonnee = nid.Membres.Any(b => b.TAssomme > 0); await Images(60);
            }
            Controle("coup en piqué", c != null && coup > su.Degats * 1.5f && sonnee, $"{coup:0} de dégâts contre {su.Degats:0} à terre, à {vif:0.0} m/s"); j.ToucheSaut = false;
            // La victime se mange sur place, même si l'on s'est posé dessus.
            if (c != null && j.Bete.Stats.Diet.Contains("proie"))
            {
                sv.Blesse(c, 1e4f, null); await Images(120); j.Voulu = Vector3.Zero; j.GlobalPosition = c.Pos with { Y = g.HeightAt(c.Pos.X, c.Pos.Z) } + new Vector3(9f, 0.4f, 0); await Images(40); int viande = c.Viande; su.Agit = true; await Images(20);   // touche déjà tenue en arrivant
                j.GlobalPosition = c.Pos with { Y = g.HeightAt(c.Pos.X, c.Pos.Z) } + new Vector3(0.12f, 0.05f, 0); await Images(300); string invite = su.Invite; su.Agit = false;
                Controle("carcasse sous les pattes", c.Viande < viande, $"« {invite} », {viande} puis {c.Viande} bouchée(s)");
            }
        }
        // Lâcher les commandes : elle descend et se pose seule, sans choc ni passage sous le sol.
        j.Voulu = Vector3.Zero; int n = 0; float pire = 0; while (j.EnVol && n < 3000) { await Images(5); n += 5; if (j.Altitude < 1.5f) pire = Mathf.Min(pire, j.Velocity.Y); }
        await Images(40); float ecart = j.GlobalPosition.Y - g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z);
        Controle("atterrissage", !j.EnVol && pire > -2.6f && ecart > -0.4f && (j.IsOnFloor() || j.Nage), $"posée en {n / 60f:0} s, à {-pire:0.0} m/s, {(j.Nage ? "à l'eau" : $"{ecart:0.0} m du sol")}");
    }

    /// <summary>Plonger, tenir une profondeur, manquer d'air, remonter ; et pour une bête marine, bondir et échouer.</summary>
    async Task Nage()
    {
        var g = _m.Globe; var p = g.P; var j = _m.Joueur; var s = _m.Survie; var large = p.EauLibre(p.Depart, 7f); bool eau = j.Aquatique, ouies = j.Bete?.Branchies == true, marcheur = eau && j.Rampe && j.Bete.Stats.Has("fond");
        Controle("eau libre", p.Altitude(large) < -7f, $"{-p.Altitude(large):0.0} m de fond, à {large.DistanceTo(p.Depart) * p.Rayon:0} m du départ");
        g.Rejoint(large); j.Place(Vector3.Zero, 0); j.ToucheSaut = marcheur; await Images(90); j.ToucheSaut = false;   // une bête de fond coule dès qu'on cesse de la retenir
        Controle("flotte", j.Nage && !j.Plonge && Mathf.Abs(j.GlobalPosition.Y + j.Flottaison) < 0.25f, $"{j.GlobalPosition.Y:0.00} m, corps à {j.HauteurCorps:0.00} m, posée {j.IsOnFloor()} {(j.GetSlideCollisionCount() > 0 ? j.GetSlideCollision(0).GetCollider() : null)}");
        if (j.Bete?.Stats.Diet.Contains("vase") == true && !eau)   // il faut des pattes pour filtrer debout
        {
            g.Rejoint(p.HautFond(p.Depart)); j.Place(Vector3.Zero, 0); s.Insensible = true; await Images(60); float fond = j.ProfondeurEau; bool debout = !j.Nage; s.Insensible = false; s.Faim = 40; s.Soif = s.SoifMax; float f0 = s.Bouchees;
            s.Agit = true; await Images(360); s.Agit = false; Controle("filtre la vase", debout && s.Faim > 46f && s.Bouchees - f0 > 2.5f, $"debout dans {fond:0.00} m d'eau, faim 40 → {s.Faim:0}, « {s.Invite} »"); s.Insensible = true;
            g.Rejoint(large); j.Place(Vector3.Zero, 0); await Images(90);
        }
        if (j.Flotte)
        {
            s.Endurance = 0.3f * s.EnduranceMax; s.Insensible = false; await Images(240); Controle("repos sur l'eau", s.Endurance > 0.45f * s.EnduranceMax, $"endurance {100 * s.Endurance / s.EnduranceMax:0} % après 4 s");
        }
        if (j.Flotte && j.Bete.Stats.Diet.Contains("poisson"))
        {
            s.Insensible = false; var x = _m.Faune.Betes.Where(b => b.Aliment == "poisson" && b.Absent <= 0 && b.Carcasse <= 0).OrderBy(b => b.Pos.DistanceTo(j.GlobalPosition)).First(); int coups = 0; s.Faim = 30;
            for (; coups < 25 && x.Carcasse <= 0; coups++) { x.Pos = j.GlobalPosition + j.Avant * (j.Longueur * 0.5f + 0.5f); x.Prof = 0.3f; x.Pos.Y = -0.2f; await Images(4); s.Attaque(); await Images(40); }
            bool pris = x.Carcasse > 0; await Images(30); s.Agit = true; for (int i = 0; i < 400 && s.Faim < 36f; i++) await Images(1); s.Agit = false;
            Controle("pêche en surface", pris && s.Faim > 34f && j.Nage && !j.Plonge, $"prise en {coups} coup(s), faim {s.Faim:0}, « {s.Invite} »"); s.Insensible = true; s.Vie = s.VieMax;
        }
        j.Pique = true; await Images(200); j.Pique = false; float bas = j.Fond;
        Controle("plongée", j.Plonge && bas > 2.5f, $"{bas:0.0} m sous la surface, fond à {j.ProfondeurEau:0.0} m, souffle {s.Souffle:0}/{s.SouffleMax:0} s");
        await Images(60);   // l'élan de la plongée s'éteint
        float y0 = j.GlobalPosition.Y; j.Voulu = Vector3.Forward; j.Pente = 0; await Images(120);
        if (marcheur)
        {
            int n = 0; while (!j.AuFond && n < 1800) { await Images(5); n += 5; } await Images(120); float sol = g.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z);
            Controle("marche au fond", j.AuFond && !j.Bete.Walker.Swimming && Mathf.Abs(j.PositionAffichee.Y - sol) < 0.35f && j.VitesseSol > 0.8f, $"à {j.Fond:0.0} m sous la surface après {n / 60f:0} s, {j.VitesseSol:0.0} m/s, {j.PositionAffichee.Y - sol:0.00} m du fond");
            j.ToucheSaut = true; await Images(60); j.ToucheSaut = false; Controle("quitte le fond", j.Plonge && !j.AuFond && j.Bete.Walker.Swimming, $"{j.GlobalPosition.Y - sol:0.0} m au-dessus");
        }
        else Controle("entre deux eaux", j.Plonge && Mathf.Abs(j.GlobalPosition.Y - y0) < (eau ? 0.7f : 1.8f) && j.VitesseSol > 0.8f, $"{j.GlobalPosition.Y - y0:0.0} m d'écart, {j.VitesseSol:0.0} m/s");
        s.Insensible = false; s.Souffle = 0.5f; s.Vie = s.VieMax; await Images(120);
        Controle("souffle", ouies ? s.Vie >= s.VieMax * 0.99f && s.Souffle > 0.5f : s.Vie < s.VieMax * 0.95f, $"vie {100 * s.Vie / s.VieMax:0} %, souffle {s.Souffle:0.0} s"); s.Vie = s.VieMax; s.Insensible = true;
        if (eau)
        {
            bool bond = false; void Oui() => bond = true; j.Bond += Oui; float haut = -9; j.Sprint = true; j.ToucheSaut = true;
            for (int i = 0; i < 80 && !bond; i++) await Images(4);
            for (int i = 0; i < 30; i++) { await Images(2); haut = Mathf.Max(haut, j.GlobalPosition.Y); }
            j.Bond -= Oui; j.Sprint = j.ToucheSaut = false; await Images(60);
            Controle("bond", j.VitNage > 2.2f ? bond && haut > 0.4f && j.Nage : !bond && j.Nage, j.VitNage <= 2.2f ? $"trop lente pour bondir ({j.VitNage:0.0} m/s)" : $"{haut:0.0} m au-dessus de l'eau, de retour à l'eau : {j.Nage}");
        }
        else
        {
            j.ToucheSaut = true; int n = 0; while (j.Plonge && n < 1500) { await Images(5); n += 5; } j.ToucheSaut = false; await Images(60);
            Controle("remontée", j.Nage && !j.Plonge && s.Souffle > 0, $"en surface en {n / 60f:0.0} s, souffle {s.Souffle:0.0} s");
        }
        j.Voulu = Vector3.Zero; g.Rejoint(p.Depart); j.Place(Vector3.Zero, 0); await Images(60);
        j.Voulu = Vector3.Forward; s.Souffle = s.SouffleMax; await Images(120); j.Voulu = Vector3.Zero;
        Controle(eau ? "échouée" : "à pied", j.Echouee == eau && (eau ? (j.Rampe ? j.VitesseSol > 0.4f : j.VitesseSol < 1f) && (s.Souffle < s.SouffleMax || j.SurRive && !ouies) : j.VitesseSol > 1f), $"{j.VitesseSol:0.0} m/s, souffle {s.Souffle:0}/{s.SouffleMax:0}");
    }

    /// <summary>« --vie » : la vie sauvage. Régimes, naissance, fuite, chasse, défense, combat, charogne, alliance, coût.</summary>
    async Task Vie()
    {
        var g = _m.Globe; var v = _m.Sauvages; var j = _m.Joueur; var s = _m.Survie; s.Insensible = true; v.Presse = true;
        foreach (var e in v.Especes) GD.Print($"[espece] {Biomes.Nom(e.Pays),-20} {e.Nom,-24} {Combat.Dit(e.Regime),-10} {e.Humeur,-12} vie {e.Vie:0} coup {e.Degats:0} poids {e.Poids:0} groupe {e.Min}-{e.Max} : {string.Join(" ", e.Plan.Parts.Values.Select(x => x.Id.Split('_')[0]).Distinct())}");
        int nh = v.Nids.Count(n => n.E.Regime == Regime.Herbivore), nc = v.Nids.Count(n => n.E.Regime == Regime.Carnivore && n.E.Pays != Zone.Mer);
        Controle("chaîne alimentaire", nh > nc * 1.5f && nc > 5 && v.Especes.Select(e => e.Regime).Distinct().Count() == 3, $"{v.Nids.Count} nids : {nh} d'herbivores, {v.Nids.Count - nh - nc} d'omnivores, {nc} de carnivores");
        bool trace = OS.GetCmdlineUserArgs().Contains("--trace");
        async Task<Nid> Chez(Func<Espece, bool> f, float recul)
        {
            foreach (var n in v.Nids.Where(n => f(n.E) && g.P.Aplomb(n.Dir) > 0.93f && n.Morts == 0).OrderBy(n => n.Dir.DistanceTo(g.P.Depart)).Take(8))
            {
                var b = Planete.Base(n.Dir); var ou = (n.Dir + b.Z * recul / g.P.Rayon).Normalized(); if (g.P.Altitude(ou) < 0.6f || g.P.Aplomb(ou) < 0.9f) continue;
                j.Voulu = Vector3.Zero; g.Rejoint(ou, n.Dir); j.Place(Vector3.Zero, Mathf.Pi); await Images(150); if (n.Membres.Count > 0) return n;
            }
            return null;
        }
        // « --volet=chasse » ou « --volet=alliance » : une moitié de l'essai seulement, pour les lancer côte à côte.
        string volet = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--volet="))?[8..]; Sauvage loup = null;
        if (volet == "ciel") { await Ciel(); return; }
        if (volet == "mer") { await Large(); return; }
        if (volet == "visiteur") { await Visite(); return; }
        if (volet == "robes") { await Robes(); return; }
        if (_m.Sauvages.Maitre is { } grand) grand.Ecarte = volet is not ("seigneur" or "curee" or "chasses");   // les autres essais se passent sans lui
        if (volet == "chasses") { await EssaisChasses.Alentour(_m, Controle, Images); return; }
        if (volet == "curee") { await EssaisChasses.Curee(_m, Controle, Images); return; }
        if (volet == "seigneur") { await EssaisSeigneur.Lance(_m, Controle, Images, Chez); return; }
        if (volet == "menace") { await EssaisMenace.Lance(_m, Controle, Images, Chez); return; }
        if (volet != "alliance") loup = await Chasses();
        if (volet != "chasse") await Alliances();
        return;

        // Le visiteur : il vient, prend une bête, laisse un cercle ; dans la lumière, il soulève puis relâche le joueur.
        async Task Visite()
        {
            var nid = await Chez(e => e.Regime == Regime.Herbivore && e.Pays != Zone.Mer, 45f); var w = _m.Visiteurs; var proie = nid.Membres[0]; int n0 = nid.Membres.Count; j.Place(proie.Pos + new Vector3(0, 0, 24f), Mathf.Pi); await Images(5);
            bool vient = w.Vient(proie); float haut = 0; int fuient = 0, t = 0; for (; t < 2000 && w.Ou != Visiteurs.Phase.Loin; t++) { await Images(1); if (w.Proie != null) haut = Mathf.Max(haut, proie.Pos.Y - g.HeightAt(proie.Pos.X, proie.Pos.Z)); fuient = Math.Max(fuient, v.Betes.Count(b => b.Etat == Etat.Fuit)); }
            Controle("enlèvement", vient && w.Prises == 1 && haut > 12f && nid.Morts >= 1 && !v.Betes.Contains(proie), $"{proie.E.Nom} montée à {haut:0} m, {fuient} bêtes en fuite, {t / 60f:0.0} s");
            var c = g.VersScene(w.Cercle * (g.P.Rayon + g.P.Altitude(w.Cercle))); _m.Hud.Note(""); j.Place(c, 0); await Images(20); Controle("cercle dans l'herbe", _m.Hud.DerniereNote != "", $"{_m.Hud.DerniereNote} ; à {j.GlobalPosition.DistanceTo(g.VersScene(w.Cercle * (g.P.Rayon + g.P.Altitude(w.Cercle)))):0.0} m, {w.Ou}, cueilli {w.Cueilli}, trace {w.ATrace}");
            proie = v.Betes.FirstOrDefault(b => b.Vivante && !b.Marine && !b.EnVol && !b.Allie); if (proie == null) { nid = await Chez(e => e.Regime == Regime.Herbivore && e != nid.E, 45f); proie = nid.Membres[0]; }
            w.Vient(proie); haut = 0; for (t = 0; t < 2400 && w.Ou != Visiteurs.Phase.Loin; t++) { if (w.Ou == Visiteurs.Phase.Leve && !w.Gouta && j.Porte <= 0) j.Place(new Vector3(proie.Pos.X + 1f, 0, proie.Pos.Z), 0); await Images(1); if (j.Porte > 0) haut = Mathf.Max(haut, j.Altitude); }
            await Images(200); Controle("le joueur dans la lumière", w.Gouta && haut > 6f && j.IsOnFloor() && v.Betes.Contains(proie) && !proie.Pris, $"soulevé à {haut:0.0} m, {_m.Hud.DerniereNote}");
        }

        // Bêtes marines : croisière entre fond et surface, chasse au poisson, attaque d'un baigneur, jamais à sec.
        async Task Large()
        {
            var nid = v.Nids.Where(n => n.E.Pays == Zone.Mer && n.Id < 100000).OrderBy(n => n.Dir.DistanceTo(g.P.Depart)).FirstOrDefault(); if (nid == null) { Controle("nid en mer", false, "aucun"); return; }
            var b0 = Planete.Base(nid.Dir); g.Rejoint(g.P.EauLibre((nid.Dir + b0.Z * 45f / g.P.Rayon).Normalized(), 3f), nid.Dir); j.Place(Vector3.Zero, 0); await Images(200); if (nid.Membres.Count == 0) { Controle("naissance en mer", false, $"{nid.E.Nom}"); return; }
            var a = nid.Membres[0]; float basse = 99, haute = 99, sec = 0, loin = 0, vmax = 0, arret = 0; float Sol() => g.HeightAt(a.Pos.X, a.Pos.Z); float Eau() => g.Eau(a.Pos.X, a.Pos.Z);
            for (int i = 0; i < 1500; i++) { a.Faim = 0; await Images(1); basse = Mathf.Min(basse, a.Pos.Y - Sol()); haute = Mathf.Min(haute, Eau() - a.Pos.Y); if (Eau() - Sol() < 1f) sec++; loin = Mathf.Max(loin, a.Pos.DistanceTo(v.Place(nid))); vmax = Mathf.Max(vmax, a.Vitesse); if (a.Vitesse < 0.15f) arret++; }
            Controle("croisière", (basse > 0.1f || a.DeFond) && haute > 0.1f && sec == 0 && loin < 75f && arret < 200, $"{a.E.Nom} : au plus près {basse:0.0} m du fond et {haute:0.0} m de la surface, {loin:0} m du nid, {vmax:0.0} m/s, {arret / 60f:0.0} s à l'arrêt");
            Controle("nage animée", (a.C.Walker.Swimming || a.DeFond) && !a.C.Walker.Airborne && Mathf.Abs(a.Tangage) < 1f, $"tangage {a.Tangage:0.00}");
            // Un homard sauvage arpente le fond, pattes posées, sans jamais flotter au-dessus.
            var large = g.Ici(a.Pos); var arpente = v.FondeFoyer(large, Core.CreatureBlueprint.Pure("homard"), 0).E; v.Liens.Remove(arpente.Id); var h = v.Nait(new Nid { Id = 99998, Dir = large, E = arpente, Effectif = 0 }, a.Pos + new Vector3(6f, 0, 0)); float flotte = 0, fait = 0; int nage = 0; var ici = h.Pos;
            for (int i = 0; i < 900; i++) { h.Faim = 0; await Images(1); flotte = Mathf.Max(flotte, Mathf.Abs(h.Pos.Y - g.HeightAt(h.Pos.X, h.Pos.Z))); if (h.C.Walker.Swimming) nage++; fait += h.Pos.DistanceTo(ici); ici = h.Pos; }
            Controle("bête de fond", flotte < 0.12f && nage == 0 && fait > 1f, $"au plus loin à {flotte:0.00} m du fond, {fait:0} m parcourus, {nage} images à la nage, par {Eau() - Sol():0} m d'eau");
            // Un baigneur à portée.
            var but = a.Pos; j.Place(new Vector3(but.X, 0, but.Z) + new Vector3(0, 0, 14f), Mathf.Pi); await Images(30); float vie = s.Vie; s.Insensible = false; a.Faim = 1; a.Souffle = 1; a.Joueur = true; a.Bete = null; a.Etat = Etat.Traque; a.T = 40; bool mordu = false; int t = 0;
            for (; t < 1500 && !mordu; t++) { if (a.Etat is not (Etat.Traque or Etat.Attaque)) { a.Joueur = true; a.Etat = Etat.Traque; a.T = 40; } a.Souffle = 1; await Images(1); mordu = s.Vie < vie - 3f; if (trace && t % 30 == 0) GD.Print($"[essai]   {a.Etat} à {a.Pos.DistanceTo(j.GlobalPosition):0.0} m, prof {Eau() - a.Pos.Y:0.0}, {a.Vitesse:0.0} m/s"); }
            s.Insensible = true; Controle("attaque d'un baigneur", mordu == j.Nage, $"nage {j.Nage}, mordu {mordu} en {t / 60f:0.0} s, vie {vie:0} → {s.Vie:0}");
        }

        // « --volet=robes --vues=dossier » : une image de chaque espèce dans son pays, pour juger du camouflage.
        async Task Robes()
        {
            string ou = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vues="))?[7..] ?? "user://robes"; DirAccess.MakeDirRecursiveAbsolute(ou); int n = 0;
            foreach (var e in v.Especes.OrderBy(e => (int)e.Regime == 1 ? 1 : 0).ThenBy(e => e.Id * 7 % 11).Take(12))
            {
                RenderingServer.RenderLoopEnabled = false; v.Actives = true; var nid = await Chez(x => x == e, 11f); if (nid == null) continue; await Images(30); v.Actives = false;
                var b = nid.Membres.OrderBy(m => m.Pos.DistanceTo(j.GlobalPosition)).First(); var cam = new Camera3D { Fov = 42 }; _m.AddChild(cam); float l = Mathf.Max(b.C.BodyLength, b.C.TopHeight), a = b.Cap + 1.05f; var au = b.Pos + new Vector3(0, b.C.TopHeight * 0.45f, 0);
                var oeil = au + new Vector3(Mathf.Sin(a), 0.18f, Mathf.Cos(a)) * (l * 1.5f + 2.2f); oeil.Y = Mathf.Max(oeil.Y, g.HeightAt(oeil.X, oeil.Z) + 0.9f); cam.LookAtFromPosition(oeil, au); cam.MakeCurrent(); j.Visible = false;
                await Images(4); RenderingServer.RenderLoopEnabled = true; for (int i = 0; i < 4; i++) await _m.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                _m.GetViewport().GetTexture().GetImage().SavePng($"{ou}/{n++:00}-{e.Pays}-{e.Regime}.png"); cam.ClearCurrent(); cam.QueueFree(); j.Visible = true;
            }
            RenderingServer.RenderLoopEnabled = true; Controle("robes photographiées", n > 6, $"{n} espèces, étrangeté {g.P.Param.Etrangete:0.00}");
        }

        // Bêtes ailées : ronde, fuite par les airs, piqué sur une proie, retour au sol.
        async Task Ciel()
        {
            var nid = await Chez(e => e.Plan.Parts.TryGetValue(Slots.Dos, out var x) && PartRegistry.Get(x.Id).Voilure > 0 && e.Stats.Aisance >= 1f, 45f); if (nid == null) { Controle("nid d'une espèce ailée", false, "aucun"); return; }
            var a = nid.Membres[0]; float Alt() => a.Pos.Y - Mathf.Max(g.HeightAt(a.Pos.X, a.Pos.Z), g.Eau(a.Pos.X, a.Pos.Z));
            a.Faim = 0; a.Pense = 0; a.Etat = Etat.Plane; a.T = 14; float haut = 0, loin = 0, v0 = 0; for (int i = 0; i < 780; i++) { a.Faim = 0; await Images(1); haut = Mathf.Max(haut, Alt()); v0 = Mathf.Max(v0, a.Vitesse); loin = Mathf.Max(loin, a.Pos.DistanceTo(v.Place(nid))); }
            Controle("ronde", haut > 12f && haut < 40f && loin < 60f, $"{a.E.Nom}, aisance {a.E.Stats.Aisance:0.00} : {haut:0.0} m de haut, {loin:0} m du nid, {v0:0.0} m/s");
            a.Etat = Etat.Repos; a.T = 30; int t = 0; for (; t < 1200 && a.EnVol; t++) { a.Faim = 0; a.T = 30; await Images(1); } Controle("se pose", !a.EnVol && Mathf.Abs(Alt()) < 0.4f && !a.C.Walker.Flying, $"en {t / 60f:0.0} s, écart au sol {Alt():0.00} m");
            j.Place(a.Pos + new Vector3(0, 0, 8f), Mathf.Pi); j.Sprint = true; haut = 0; for (int i = 0; i < 200; i++) { var d = a.Pos - j.GlobalPosition; d.Y = 0; j.Voulu = d.Normalized(); await Images(1); haut = Mathf.Max(haut, Alt()); if (trace && i % 40 == 0) GD.Print($"[essai]   {a.Etat} {Alt():0.0} m"); }
            j.Voulu = Vector3.Zero; Controle("devant le joueur", a.E.Humeur is Humeur.Predatrice or Humeur.Territoriale or Humeur.Fiere || haut > 3f, $"{a.E.Humeur}, {a.Etat}, monte à {haut:0.0} m");
            // Affamée, elle fond sur une petite proie.
            j.Place(a.Pos + new Vector3(0, 0, 70f), 0); j.Actif = false; a.Vie = a.E.Vie; a.Etat = Etat.Plane; a.Joueur = false; a.Bete = null; a.T = 30; for (int i = 0; i < 400; i++) { a.Faim = 0; await Images(1); }
            var proie = _m.Faune.Betes.Where(q => q.Aliment == "proie" && q.Absent <= 0 && q.Carcasse <= 0).OrderBy(q => q.Pos.DistanceTo(a.Pos)).FirstOrDefault(); if (proie == null) { Controle("piqué", false, "pas de proie"); return; }
            a.Faim = 1; a.Souffle = 1; a.Proie = proie; a.Etat = Etat.Traque; a.T = 40; float chute = 0; for (t = 0; t < 2400 && proie.Carcasse <= 0 && proie.Absent <= 0; t++) { if (a.Etat is not (Etat.Traque or Etat.Attaque)) { a.Proie = proie; a.Etat = Etat.Traque; a.T = 40; } a.Souffle = 1; await Images(1); chute = Mathf.Min(chute, a.Monte); if (trace && t % 30 == 0) GD.Print($"[essai]   {a.Etat} haut {Alt():0.0} à {a.Pos.DistanceTo(proie.Pos):0.0} m, {a.Vitesse:0.0} m/s, à plat {new Vector2(a.Pos.X - proie.Pos.X, a.Pos.Z - proie.Pos.Z).Length():0.0} m, proie {proie.Pos.Y - a.Pos.Y:0.0} m plus haut (sol {_m.Globe.HeightAt(proie.Pos.X, proie.Pos.Z):0.0}, elle {proie.Pos.Y:0.0}), genre {proie.GetType().Name}, eau {_m.Globe.Emerge(proie.Pos.X, proie.Pos.Z):0.00}, visée {a.Haut:0.0}, dévie {a.TDevie:0.0}"); }
            Controle("piqué sur une proie", proie.Carcasse > 0 || proie.Absent > 0, $"en {t / 60f:0.0} s, chute à {-chute:0.0} m/s"); j.Actif = true;
        }

        async Task<Sauvage> Chasses()
        {
            // Naissance et tenue au sol.
            var montre = System.Diagnostics.Stopwatch.StartNew(); var nid = await Chez(e => e.Humeur == Humeur.Craintive && e.Pays != Zone.Mer && e.Stats.Aisance < 1f, 45f) ?? await Chez(e => e.Regime == Regime.Herbivore, 45f);
            await Images(200); float sol = v.Betes.Where(b => !b.EnVol && !b.Marine).Select(Decolle).DefaultIfEmpty(0).Max(); var haute = v.Betes.Where(b => !b.EnVol && !b.Marine).OrderByDescending(Decolle).FirstOrDefault(); float Decolle(Sauvage b) => Mathf.Abs(b.Pos.Y - g.HeightAt(b.Pos.X, b.Pos.Z, b.Pos.Y + 1f));
            Controle("naissance", nid != null && nid.Membres.Count >= 2 && sol < 0.3f, $"{v.Betes.Count} bêtes, nid de {nid?.E.Nom} ({nid?.Membres.Count}), écart au sol {sol:0.00} m ({haute?.E.Nom}, {haute?.Etat}, à {haute?.Pos.Length():0} m, y {haute?.Pos.Y:0.0})");
            double t0 = Sauvages.Depart() / 1000.0; await Images(240); double cout = (Sauvages.Depart() / 1000.0 - t0) / 240; int nb = v.Betes.Count; v.Actives = false; foreach (var b in v.Betes) b.C.Walker.Animated = false; t0 = Sauvages.Depart() / 1000.0; await Images(240); double nu = (Sauvages.Depart() / 1000.0 - t0) / 240; v.Actives = true; foreach (var b in v.Betes) b.C.Walker.Animated = true;
            Controle("coût des bêtes", (cout - nu) < 9, $"{cout - nu:0.0} ms par image pour {nb} bêtes");
            Controle("naissances sans à-coup", v.PireNaissance < 20, $"au pire {v.PireNaissance:0.0} ms sur le fil du jeu ({v.PireEtape}), {v.Naissances} naissances");
            // Au repos en travers du chemin, elle se pousse quand le joueur insiste.
            var couchee = nid.Membres[0]; j.Place(couchee.Pos + new Vector3(0, 0, couchee.Rayon + j.RayonCorps + 0.1f), Mathf.Pi); var la = g.Ici(couchee.Pos);
            for (int i = 0; i < 150; i++) { couchee.Etat = Etat.Repos; couchee.T = 5; couchee.Pense = 5; var d = couchee.Pos - j.GlobalPosition; d.Y = 0; j.Voulu = d.Normalized() * 0.7f; await Images(1); }
            j.Voulu = Vector3.Zero; float cede = g.Ici(couchee.Pos).DistanceTo(la) * g.P.Rayon; Controle("cède le passage", cede > 0.8f, $"{couchee.E.Nom} poussée {2.5f:0.0} s, {cede:0.0} m plus loin"); couchee.Pense = 0; couchee.T = 0;
            // Fuite devant une charge.
            var proie = nid.Membres[0]; j.Place(proie.Pos + new Vector3(0, 0, 9f), Mathf.Pi); j.Sprint = true; float d0 = 9f, dmax = 0; bool fuit = false;
            for (int i = 0; i < 240; i++) { var d = proie.Pos - j.GlobalPosition; d.Y = 0; j.Voulu = d.Normalized(); await Images(1); fuit |= proie.Etat == Etat.Fuit; dmax = Mathf.Max(dmax, proie.Vitesse); }
            j.Voulu = Vector3.Zero; Controle("fuite", proie.E.Humeur == Humeur.Fiere || fuit && dmax > proie.Course * 0.6f, $"{proie.E.Nom} ({proie.E.Humeur}) {dmax:0.0} m/s sur {proie.Course:0.0}, partie de {d0:0} m, finit à {proie.Pos.DistanceTo(j.GlobalPosition):0} m");
            // Un prédateur affamé abat une bête du troupeau et la mange.
            var fauve = v.Especes.FirstOrDefault(e => e.Regime == Regime.Carnivore && e.Pays == nid.E.Pays) ?? v.Especes.First(e => e.Regime == Regime.Carnivore && e.Pays != Zone.Mer); j.Place(proie.Pos + new Vector3(0, 0, 40f), Mathf.Pi); j.Actif = false; await Images(5);
            var cible = nid.Membres.Where(b => b.Vivante).OrderBy(b => b.Vie).First(); var repaire = new Nid { Id = 99999, Dir = nid.Dir, E = fauve, Effectif = 0 }; float saturee = _m.Survie.Insensible ? 1 : 0;
            loup = v.Nait(repaire, cible.Pos + new Vector3(12f, 0, 0)); loup.Faim = 1; cible.Vie = Mathf.Min(cible.Vie, fauve.Degats * 1.6f); int etats = 0; float tMort = -1; int viande = cible.Viande; bool mange = false;
            for (int i = 0; i < 1500 && !mange; i++) { await Images(1); if (loup.Proie != null && cible.Vivante) { loup.Proie = null; loup.Bete = cible; } if (trace && i % 60 == 0) GD.Print($"[essai]   t={i / 60} loup {loup.Etat} v={loup.Vitesse:0.0} souffle={loup.Souffle:0.00} faim={loup.Faim:0.0} cible={(loup.Joueur ? "joueur" : loup.Bete?.E.Nom ?? loup.Proie?.Aliment)} à {(loup.Bete != null ? loup.Pos.DistanceTo(loup.Bete.Pos) : loup.Proie != null ? loup.Pos.DistanceTo(loup.Proie.Pos) : 0):0.0} (portée {loup.C.Walker.StrikeReach:0.0}) état cible {loup.Bete?.Etat} v={loup.Bete?.Vitesse:0.0} dévie={loup.TDevie:0.0}"); if (i % 60 == 0 && loup.Faim < 0.9f && tMort < 0) loup.Faim = 1; if (loup.Etat == Etat.Traque) etats |= 1; if (loup.Etat == Etat.Attaque) etats |= 2; var mort = v.Betes.FirstOrDefault(b => !b.Vivante); if (mort != null && tMort < 0) { tMort = i / 60f; viande = mort.Viande; } if (mort != null && mort.Viande < viande) mange = true; }
            Controle("chasse entre bêtes", tMort >= 0 && mange, $"{fauve.Nom} contre {cible.E.Nom} : états {etats}, mort à {tMort:0.0} s, mangée {mange}");
            j.Actif = true;
            // Le joueur attaqué par un prédateur.
            s.Insensible = false; var v0 = s.Vie; loup.Vie = fauve.Vie; loup.Faim = 1; loup.Souffle = 1; loup.Bete = null; loup.Joueur = true; loup.Etat = Etat.Attaque; loup.T = 15; loup.Pos = j.GlobalPosition + new Vector3(6, 0, 0); loup.Pos.Y = g.HeightAt(loup.Pos.X, loup.Pos.Z); float bas = v0;
            for (int i = 0; i < 600 && bas >= v0; i++) { await Images(1); bas = Mathf.Min(bas, s.Vie); if (loup.Etat != Etat.Attaque) { loup.Joueur = true; loup.Etat = Etat.Attaque; loup.T = 15; loup.Souffle = 1; } }
            Controle("attaque du joueur", bas < v0 - 3, $"vie {v0:0} -> {bas:0} sur {s.VieMax:0}"); s.Insensible = true;
            if (j.Bete != null && j.Aisance >= 1f)
            {
                // Une volante posée qui court en rond se fait prendre. En l'air, elle file à dix mètres par seconde : une bête sans ailes ne la touche plus, et c'est voulu.
                foreach (var (h, touchee) in new[] { (0f, true), (10f, false) })
                {
                    s.Vie = s.VieMax; float haut = 0, vols = 0, pres = 99; int n = 0; async Task Envole() { j.SautDemande = true; await Images(14); j.SautDemande = true; await Images(3); } for (int i = 0; i < 500 && j.Altitude < h; i++) { if (!j.EnVol) await Envole(); j.ToucheSaut = true; j.Voulu = j.Avant * 0.6f; await Images(1); }
                    for (int i = 0; i < 400 && h == 0 && j.EnVol; i++) { j.Voulu = Vector3.Zero; j.ToucheSaut = false; j.Pique = j.Altitude > 3f; await Images(1); } j.Pique = false;   // le coup d'avant a pu la faire s'envoler : on la veut posée
                    loup.Pos = j.GlobalPosition - j.Avant * 7; loup.Pos.Y = g.HeightAt(loup.Pos.X, loup.Pos.Z); s.Insensible = false; bas = s.Vie; v0 = s.Vie;
                    for (int i = 0; i < 1200 && bas >= v0; i++)
                    {
                        s.Endurance = s.EnduranceMax; if (h > 0 && !j.EnVol) await Envole(); j.ToucheSaut = h > 0 && j.Altitude < h; j.Voulu = j.Avant.Rotated(Vector3.Up, 0.5f) * 0.5f; loup.Bete = null; loup.Joueur = true; if (loup.Etat != Etat.Attaque) loup.Etat = Etat.Attaque; loup.T = 15; loup.Souffle = 1; loup.Vie = fauve.Vie;
                        await Images(1); bas = Mathf.Min(bas, s.Vie); if (j.EnVol) { vols++; haut += j.Altitude; } n++; var e = loup.Pos - j.GlobalPosition; pres = Mathf.Min(pres, new Vector2(e.X, e.Z).Length());
                    }
                    s.Insensible = true; Controle(h > 0 ? "à l'abri en vol" : "attaque du joueur qui court en rond", (bas < v0 - 3) == touchee || !touchee && fauve.Stats.Aisance >= 1f, $"vie {v0:0} -> {bas:0} en {n / 60f:0.0} s, en l'air {vols / Mathf.Max(1, n) * 100:0} % du temps à {haut / Mathf.Max(1, vols):0.0} m, bête à {pres:0.0} m au plus près ({fauve.Nom}, course {loup.Course:0.0}, portée {v.PorteeDe(loup):0.0}, moi {j.VitesseSol:0.0}, long {j.Longueur:0.0}, large {j.Largeur:0.0})");
                }
                j.ToucheSaut = false; j.Voulu = Vector3.Zero; for (int i = 0; i < 600 && j.EnVol; i++) await Images(1); loup.Pos = j.GlobalPosition + j.Avant * 3; loup.Pos.Y = g.HeightAt(loup.Pos.X, loup.Pos.Z); s.Vie = s.VieMax;
            }
            // Le joueur riposte jusqu'à la mort de la bête, puis mange s'il le peut.
            int coups = 0; s.Vie = s.VieMax; for (int i = 0; i < 40 && loup.Vivante; i++) { if (loup.Ailee) { for (int k = 0; k < 600 && loup.Vivante && v.Devant(s.Elan) != loup; k++) { var o = loup.Pos - j.GlobalPosition; o.Y = 0; j.Voulu = loup.EnVol ? o.Normalized() * 0.05f : o.Normalized(); if (loup.Etat != Etat.Attaque) { loup.Joueur = true; loup.Etat = Etat.Attaque; loup.T = 15; } await Images(1); } }   // on attend qu'elle redescende
                else if (loup.Pos.DistanceTo(j.GlobalPosition) > 4f) { loup.Pos = j.GlobalPosition + j.Avant * 2.4f; } var d = loup.Pos - j.GlobalPosition; j.Voulu = new Vector3(d.X, 0, d.Z).Normalized() * 0.3f; await Images(loup.Ailee ? 1 : 12); if (s.Attaque()) coups++; await Images(48); }
            j.Voulu = Vector3.Zero; Controle("combat", !loup.Vivante && coups <= 30, $"{fauve.Nom} (vie {fauve.Vie:0}) abattu en {coups} coups de {s.Degats:0}");
            await Images(60);
            if (j.Bete.Stats.Diet.Contains("proie") && !loup.Vivante)
            {
                s.Insensible = false; s.Faim = 30; int m0 = loup.Viande; j.Place(loup.Pos + new Vector3(0, 0, loup.Rayon + j.Longueur * 0.45f), Mathf.Pi); await Images(20); s.Agit = true; await Images(260); s.Agit = false;
                Controle("carcasse", loup.Viande < m0 && s.Faim > 35, $"{m0} -> {loup.Viande} bouchées, faim {s.Faim:0}, invite « {s.Invite} »"); s.Insensible = true;
            }
            return loup;
        }

        async Task Alliances()
        {
            // Alliance : des appels patients, sans brusquer.
            var ami = await Chez(e => e.Humeur != Humeur.Predatrice, 11f); int appels = 0;
            if (ami != null) for (; appels < 40 && v.Lien(ami.E) < 1f; appels++) { var b = ami.Membres.Where(b => b.Vivante).OrderBy(b => b.Pos.DistanceTo(j.GlobalPosition)).FirstOrDefault(); if (b == null) break; if (b.Pos.DistanceTo(j.GlobalPosition) > 11f) { var q = b.Pos + new Vector3(0, 0, 9f); j.Place(q, Mathf.Pi); } s.Appelle(); await Images(96); }
            await Images(60); int allies = v.Betes.Count(b => b.Allie); Controle("alliance", ami != null && v.Lien(ami.E) >= 1f && allies >= 1, $"{ami?.E.Nom} ({ami?.E.Humeur}) après {appels} appels, {allies} alliée(s)");
            if (allies > 0)
            {
                var a = v.Betes.First(b => b.Allie); j.Sprint = false; for (int i = 0; i < 420; i++) { j.Voulu = Vector3.Forward; await Images(1); } j.Voulu = Vector3.Zero; await Images(200);
                Controle("alliée qui suit", a.Pos.DistanceTo(j.GlobalPosition) < 22f, $"à {a.Pos.DistanceTo(j.GlobalPosition):0} m");
            }
            // Une bête forte tue le joueur : écran de mort, puis renaissance.
            s.Insensible = false; s.Blesse(9999, loup ?? v.Betes.FirstOrDefault()); await Images(5); bool mortJ = s.Mort; string cause = s.CauseMort; _m.Hud.Emet(); await Images(30);
            Controle("mort et renaissance", mortJ && !s.Mort && s.Vie > s.VieMax * 0.9f, cause); s.Insensible = true;
        }
    }

    async Task Faune()
    {
        if (_m.Faune == null) return;
        await Images(60);
        var pres = _m.Faune.Betes.Where(b => b.Absent <= 0 && b.Pos.DistanceTo(_m.Joueur.GlobalPosition) < 130f).ToList(); float pire = 0;
        foreach (var b in pres.Where(b => b.Aliment == "proie" && b.Carcasse <= 0)) pire = Mathf.Max(pire, Mathf.Abs(b.Pos.Y - _m.Sol.HeightAt(b.Pos.X, b.Pos.Z, b.Pos.Y + 0.5f)));
        Controle("faune autour du joueur", pres.Count >= 3 && pire < 0.8f, $"{pres.Count} bêtes à moins de 130 m, écart au sol {pire:0.00} m");
        // Une minute de panique : aucune proie ne saute sur un rocher où la chasse ne peut pas la suivre.
        var proies = pres.Where(b => b.Aliment == "proie" && b.Carcasse <= 0).ToList(); var y = proies.Select(b => _m.Sol.HeightAt(b.Pos.X, b.Pos.Z)).ToArray(); float bond = 0, loin = 0; var d0 = proies.Select(b => b.Pos).ToArray();
        for (int i = 0; i < 1800; i++) { foreach (var b in proies) { b.Peur = 2; b.Souffle = 1; } await Images(1); if (i % 6 == 5) for (int k = 0; k < proies.Count; k++) { float h = _m.Sol.HeightAt(proies[k].Pos.X, proies[k].Pos.Z); if (proies[k].Pos.DistanceTo(_m.Joueur.GlobalPosition) < 120f) bond = Mathf.Max(bond, h - y[k]); y[k] = h; } }
        for (int k = 0; k < proies.Count; k++) loin = Mathf.Max(loin, proies[k].Pos.DistanceTo(d0[k])); Controle("les proies contournent les rochers", proies.Count == 0 || bond < 1.7f && loin > 5f, $"{proies.Count} proies, plus haute marche en un dixième de seconde {bond:0.00} m, partie à {loin:0} m");
    }

    async Task Carte()
    {
        var c = _m.Exploration.Carte; _m.OuvreCarte(true); int i = 0;
        for (; i < 600 && c.Globe.P == null; i++) { await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); OS.DelayMsec(10); }
        bool ok = c.Ouverte && c.Globe.P != null && _m.GetTree().Paused; _m.OuvreCarte(false);
        Controle("carte", ok && !c.Ouverte && !_m.GetTree().Paused);
    }
}
