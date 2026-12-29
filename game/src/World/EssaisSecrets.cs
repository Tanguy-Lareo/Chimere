using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// « --planete=7 --secrets --essai --volet=secrets » : chaque secret déclenché par son vrai geste, et rien d'autre ; puis la forêt de cristal.
/// On n'appelle jamais la récompense : on court, on se tait, on monte, on meurt, on revient.
/// </summary>
static class EssaisSecrets
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var x = m.Secrets; var l = p.Secrets; var vus = new HashSet<Secret>(); x.Vecu += s => vus.Add(s); if (m.Sauvages != null) m.Sauvages.Actives = false;
        var t0 = Stopwatch.StartNew(); _ = new PlacesSecrets(p); controle("places des secrets", PlacesSecrets.Tous && l.Portes.Count >= 5, $"{l} ; {t0.ElapsedMilliseconds} ms");
        m.Exploration.Carnet.F.Secrets.Clear(); m.Exploration.Carnet.F.Couture = 0; if (m.Survie != null) m.Survie.Insensible = true;
        async Task Va(Vector3 d, Vector3? vers = null) { j.Voulu = Vector3.Zero; j.Sprint = false; g.Rejoint(d, vers); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); await images(6); }
        float D(Vector3 d) => g.Ici(j.GlobalPosition).DistanceTo(d) * p.Rayon;
        // Marche vers un point de la planète jusqu'à « assez » mètres ; rend la distance restante.
        async Task<float> Marche(Vector3 but, float assez, bool court = false, int max = 3000)
        {
            float mieux = 1e9f; int bloque = 0; for (int i = 0; i < max && D(but) > assez; i++) { var v = g.VersScene(p.Sol(but)) - j.GlobalPosition; v.Y = 0; v = v.Normalized(); float d = D(but); if (d < mieux - 0.05f) { mieux = d; bloque = 0; } else bloque++; if (bloque > 50) { v = v.Rotated(Vector3.Up, bloque % 200 < 100 ? 1.3f : -1.3f); if (bloque % 40 == 0) j.SautDemande = true; if (bloque > 600) break; } j.Voulu = v; j.Sprint = court; await images(1); }
            j.Voulu = Vector3.Zero; j.Sprint = false; return D(but);
        }
        string volet = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--part="))?[7..]; bool V(string n) => volet == null || volet.Split(',').Contains(n);

        void Cout(string quoi) { controle($"coût : {quoi}", x.Total / Math.Max(1, x.Images) < 0.25, $"{x.Total / Math.Max(1, x.Images):0.000} ms par image, pire {x.Pire:0.0} ms"); x.Images = 0; x.Total = x.Pire = 0; }
        await images(40); x.Images = 0; x.Total = x.Pire = 0; await images(120); Cout("rien en vue");
        // 1. L'éclair. Trois coups pour rien, puis quatre apparitions, de plus en plus près, visibles le temps du flash seulement.
        if (V("eclair") && m.Dangers != null)
        {
            var fo = p.Contrees.Where(c => c.Zone == Zone.Foudre).OrderBy(c => c.Plan.Dir.DistanceTo(p.Depart)).First(); m.Dangers.FoudreSurOrdre = true; await Va(Zone_(p, Zone.Foudre)); var dist = new List<float>(); int avant = 0; bool noir = false;
            for (int i = 0; i < 14 && !vus.Contains(Secret.Eclair); i++)
            {
                int n = x.Palier; m.Dangers.Eclair(p.Sol(new Plan(g.Ici(j.GlobalPosition), p.Rayon).De(new Vector2(20, 14))), 1f); bool la = false; for (int k = 0; k < 30; k++) { await images(1); la |= x.Visible_; } if (x.Palier > n) { dist.Add(x.Montree); if (!la) noir = true; } else if (n == 0) avant++;
                for (int k = 0; k < 40; k++) { await images(1); if (x.Visible_) noir = true; }
            }
            m.Dangers.FoudreSurOrdre = false;
            controle("secret de l’éclair", vus.Contains(Secret.Eclair) && avant == 3 && dist.Count == 4 && dist.Zip(dist.Skip(1)).All(q => q.Second < q.First) && !noir, $"{avant} éclairs muets, puis {string.Join(", ", dist.Select(q => $"{q:0} m"))}{(noir ? " ; vue hors du flash" : "")}");
        }

        Cout("éclair");
        // 2. Le dormeur. Bouger suffit à l'éteindre ; seul le silence l'éveille.
        if (V("dormeur") && l.Dormeur is { } o)
        {
            await Va(l.Vers(o, l.CapDormeur + Mathf.Pi / 2, 30f), o); await images(30); float reste = await Marche(l.Vers(o, l.CapDormeur + Mathf.Pi / 2, 11f), 1.2f); int i = 0; float rien = 0; for (; i < 200; i++) { j.Voulu = new Vector3(Mathf.Sin(i * 0.05f), 0, Mathf.Cos(i * 0.05f)); await images(1); rien = Mathf.Max(rien, x.Souffle); }
            j.Voulu = Vector3.Zero; i = 0; for (; i < 1100 && x.Souffle < 0.05f; i++) await images(1); float eveil = i / 60f; for (i = 0; i < 1800 && !vus.Contains(Secret.Dormeur); i++) await images(1); float tenu = x.Souffle;
            j.Voulu = Vector3.Forward; await images(70); j.Voulu = Vector3.Zero; float apres = x.Souffle;
            controle("secret du dormeur", vus.Contains(Secret.Dormeur) && rien <= 0 && eveil > 9f && tenu > 0.9f && apres <= 0, $"à {reste:0.0} m près ; en marchant : souffle {rien:0.00} ; silence tenu {eveil:0.0} s puis il respire ({tenu:0.0}), et se fige au premier pas ({apres:0.0})");
        }

        Cout("dormeur");
        // 3. Le fil : gravir la cime, le toucher.
        if (V("fil") && l.Fil is { } f)
        {
            Vector3 pied = f; float bas = 1e9f; for (int k = 0; k < 16; k++) { var d = l.Vers(f, k * Mathf.Tau / 16, 30f); bool ok = true; float h = p.Altitude(d); for (float s = 28f; s >= 0; s -= 2f) { float n = p.Altitude(l.Vers(f, k * Mathf.Tau / 16, s)); if (n - h > 1.7f) ok = false; h = n; } float a = p.Altitude(d); if (ok && a > 0.5f && a < bas) { bas = a; pied = d; } }
            await Va(pied, f); bool avant = x.Cousue; var t = Stopwatch.StartNew(); float reste = await Marche(f, 1.5f, false, 2600); await images(420);
            controle("secret du fil", vus.Contains(Secret.Fil) && !avant && x.Points != null && m.Exploration.Carnet.F.Couture != 0, $"monté de {bas:0} à {p.Altitude(f):0} m, arrivé à {reste:0.0} m ; {((x.Points?.Mesh as ArrayMesh)?.SurfaceGetArrayLen(0) ?? 0) / 3} triangles de couture");
            await images(200); controle("le jour revient", m.Ambiance.Ombre < 0.02f, $"ombre {m.Ambiance.Ombre:0.00}");
        }

        Cout("fil");
        // 4. Le cortège : l'heure creuse, à terre puis au fond de la mer. S'approcher l'arrête, puis le défait.
        if (V("cortege"))
        {
            await Va(p.Depart); bool passe = false; for (int e = 0; e < 8 && !passe; e++) { x.Creuse = 0.2f; await images(60); passe = x.Passent; if (!passe) await Va(Zone_(p, new[] { Zone.Prairie, Zone.Savane, Zone.Desert, Zone.Neige }[e % 4], e / 4)); }
            float d0 = x.Proche, v0 = x.VitesseFile, arret = -1, fin = -1; await images(60 * 11); bool note = vus.Contains(Secret.Cortege);
            for (int i = 0; i < 60 * 45 && x.Passent; i++) { if (x.Proche < 37f && x.VitesseFile <= 0 && arret < 0) arret = x.Proche; if (x.PartFile < 1f && fin < 0) fin = x.Proche; j.Voulu = Vers(x, j, g); j.Sprint = true; await images(1); }
            j.Voulu = Vector3.Zero; j.Sprint = false; controle("secret du cortège", passe && note && !x.Passent && arret > 0 && x.Creuse > 1000f, $"à {d0:0} m, {v0:0.0} m/s ; s’arrête à {arret:0} m, se défait à {fin:0} m ; prochaine heure dans {x.Creuse / 60f:0} min");
        }
        if (V("cortege") && j.Bete != null && CapturesFonds.Endroit(p, p.Depart, (q, h, _) => h < -27f && h > -48f) is { } fond)
        {
            j.Voulu = Vector3.Zero; g.Rejoint(fond); j.Place(Vector3.Zero, Mathf.Pi); m.Cam.Cadre(j, g); await images(20); j.Pique = true; for (int i = 0; i < 1500 && j.Fond < 22f; i++) await images(1); bool la = false; for (int e = 0; e < 5 && !la; e++) { x.Creuse = 0.05f; await images(45); la = x.Passent; }
            controle("cortège au fond de la mer", la || j.Fond < 20f, la ? $"à {j.Fond:0} m de fond, à {x.Proche:0} m" : $"bête à {j.Fond:0} m de fond : aucun passage convenable"); j.Pique = false; m.Survie.Souffle = m.Survie.SouffleMax;
        }

        Cout("cortège");
        // 5. Mourir, partir, revenir.
        if (V("morte") && m.Survie != null)
        {
            var ou = Zone_(p, Zone.Prairie); await Va(ou); await images(30); m.Survie.Insensible = false; int adn = Session.Lignee?.F.Adn ?? 0; m.Survie.Blesse(99999f, "Essai."); await images(20); bool notee = x.LieuMort != null; m.Hud.Emet(); await images(20); m.Survie.Insensible = true;
            var lieu = x.LieuMort ?? ou; x.Delai = 3f; await Va(l.Vers(lieu, 0.4f, 40f)); await images(260); bool tot = x.Debout; await Va(l.Vers(lieu, 0.4f, 160f)); await images(30);
            // Le délai se compte à l'horloge de la machine, et l'essai court plus vite qu'elle.
            for (ulong fin = Time.GetTicksMsec() + 3500; Time.GetTicksMsec() < fin;) await images(1);
            await Va(l.Vers(lieu, 0.4f, 70f), lieu); await images(20); bool debout = x.Debout; float dos = x.Regard;
            await Marche(lieu, 22f); await images(170); float regard = x.Regard; await Marche(lieu, 6f); await images(400);
            controle("secret de la recousue", vus.Contains(Secret.Recousue) && notee && !tot && debout && dos <= 0 && regard >= 1f && !x.Debout, $"mort notée : {notee} ; revenue trop tôt : {tot} ; debout au retour : {debout} ; tête tournée à 22 m : {regard:0.0} ; hissée, place vide : {!x.Debout}");
        }

        Cout("recousue");
        // 6. Le portrait : il change avec le corps qu'on porte.
        if (V("portrait") && l.Portrait is { } q0)
        {
            await Va(l.Vers(q0, 0.8f, 40f), q0); await images(20); bool chimere = Secrets.Melange(j.Bete.Blueprint) >= 3; bool socle = x.Socle != null, statue = x.Statue; float reste = await Marche(q0, 7f); await images(20);
            controle("secret du portrait", socle && statue == chimere && vus.Contains(Secret.Portrait) == chimere, $"corps fait de {Secrets.Melange(j.Bete.Blueprint)} animaux : {(statue ? "statue" : "socle vide")} ; vu à {reste:0} m : {vus.Contains(Secret.Portrait)}");
        }
        Cout("portrait");
        controle("carnet des secrets", vus.All(s => x.Vu(s)) && Secrets.Bilan(m.Exploration.Carnet.F).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length == vus.Count, $"« {string.Join(" / ", Secrets.Bilan(m.Exploration.Carnet.F).Trim().Split('\n'))} »");
        if (V("cristal") && m.Dangers != null) await Cristal(m, controle, images, Va);
        j.Voulu = Vector3.Zero; j.Sprint = false; if (m.Survie != null) { m.Survie.Insensible = true; m.Survie.Vie = m.Survie.VieMax; }
    }

    static Vector3 Vers(Secrets x, Joueur j, Globe g) { var v = x.CentreFile is { } c ? g.VersScene(c) - j.GlobalPosition : Vector3.Forward; v.Y = 0; return v.Normalized(); }

    /// <summary>Au cœur d'une région de ce biome, sur un sol plat.</summary>
    public static Vector3 Zone_(Planete p, Zone z, int rang = 0, float plat = 0.94f)
    {
        var l = p.Regions.Where(r => r.Zone == z).OrderBy(r => r.Mer).ThenBy(r => r.Dir.DistanceTo(p.Depart)).ToList(); var q = l[rang % l.Count]; var pl = new Plan(q.Dir, p.Rayon);
        for (int i = 0; i < 400; i++) { var d = pl.De(new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * 5f * Mathf.Sqrt(i)); if (p.ZoneAt(d) == z && p.Altitude(d) > 1f && p.Aplomb(d) > plat && p.Lieux.All(o => o.Dir.DistanceTo(d) * p.Rayon > o.Emprise + 12f)) return d; }
        return q.Dir;
    }

    /// <summary>Marcher ne réveille pas la forêt ; courir la fait rompre, et l'autre approche. Se taire l'éloigne.</summary>
    static async Task Cristal(Monde m, Action<string, bool, string> controle, Func<int, Task> images, Func<Vector3, Vector3?, Task> va)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var x = m.Dangers; await va(Zone_(p, Zone.Cristal), null); await images(60); float h = p.Rayon;
        async Task<float> Tourne(float sec, bool court, Func<bool> fin = null) { int i = 0; for (; i < sec * 60 && fin?.Invoke() != true; i++) { float a = i * (court ? 0.012f : 0.02f); j.Voulu = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); j.Sprint = court; if (m.Survie != null) m.Survie.Endurance = m.Survie.EnduranceMax; await images(1); } j.Voulu = Vector3.Zero; j.Sprint = false; return i / 60f; }
        await Tourne(14, false); float marche = x.Chant; float loin = 0; int n = 0; for (int i = 0; i < 1500 && n < 200; i++) { await images(1); if (x.Hote > 0.9f) { loin += x.HoteA; n++; } } loin = n > 0 ? loin / n : 99; 
        controle("au calme, il se tient loin", n > 0 && loin > 18f && marche < 0.1f, $"à {loin:0} m ; chant après 14 s de marche : {marche:0.00}");
        if (m.Survie != null) { m.Survie.Insensible = false; m.Survie.Vie = m.Survie.VieMax; }
        float pres = 99; int r0 = x.Rompus; float subi = x.Subi; float t = await Tourne(40, true, () => { if (x.Hote > 0.5f) pres = Mathf.Min(pres, x.HoteA); return x.VaRompre; }); bool annonce = x.VaRompre; var pied = x.Menace;
        // Rester au pied du cristal : c'est là que ça blesse.
        j.Voulu = Vector3.Zero; if (annonce) j.Place(g.VersScene(p.Sol(new Plan(pied, p.Rayon).De(new Vector2(3.6f, 0)))), 0); int k = 0; for (; k < 200 && x.Rompus == r0; k++) await images(1); await images(10);
        controle("le bruit fait rompre le verre", annonce && x.Rompus == r0 + 1 && x.Subi > subi && t is > 4f and < 30f, $"après {t:0.0} s de course, annoncé {k / 60f:0.0} s ; blessure {x.Subi - subi:0} ; il s’est approché à {pres:0} m");
        // Seconde fois : quitter le cercle suffit.
        await images(330); t = await Tourne(40, true, () => x.VaRompre); subi = x.Subi; pied = x.Menace; annonce = x.VaRompre; if (annonce) for (k = 0; k < 200 && x.VaRompre; k++) { var v = j.GlobalPosition - g.VersScene(p.Sol(pied)); v.Y = 0; j.Voulu = v.LengthSquared() < 0.1f ? Vector3.Forward : v.Normalized(); j.Sprint = true; await images(1); }
        j.Voulu = Vector3.Zero; j.Sprint = false; await images(6); controle("on lui échappe en sortant du cercle", annonce && x.Subi <= subi, $"blessure {x.Subi - subi:0}, à {g.Ici(j.GlobalPosition).DistanceTo(pied) * h:0} m du pied");
        for (k = 0; k < 900 && x.Chant > 0; k++) await images(1); controle("la forêt se tait avec la bête", x.Chant <= 0, $"en {k / 60f:0.0} s"); if (m.Survie != null) { m.Survie.Insensible = true; m.Survie.Vie = m.Survie.VieMax; }
    }
}
