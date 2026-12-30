using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>« --vie --volet=seigneur » : le grand prédateur, du premier signe à la récompense. « --vues=dossier » : des images en plus.</summary>
static class EssaisSeigneur
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images, Func<Func<Espece, bool>, float, Task<Nid>> chez)
    {
        var v = m.Sauvages; var j = m.Joueur; var s = m.Survie; var g = m.Globe; var p = g.P; string vues = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vues="))?[7..];
        if (v.Maitre is not { } q) { controle("grand prédateur", false, "aucun sur cette planète"); return; }
        void Arrete() { j.Voulu = Vector3.Zero; j.Sprint = false; } async Task Va(Vector3 d, Vector3? vers = null) { Arrete(); g.Rejoint(d, vers); j.Place(Vector3.Zero, Mathf.Pi); await images(6); }
        Vector3 A(Vector3 de, float l, float a = 0) { var b = Planete.Base(de); float t = l / p.Rayon; return (de * Mathf.Cos(t) + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * Mathf.Sin(t)).Normalized(); }
        Vector3 Plaine(Vector3 pres) { for (int i = 0; i < 400; i++) { var d = A(pres, 6f * Mathf.Sqrt(i) * 2f, i * 2.4f); bool bon = true; for (int k = 0; k < 24 && bon; k++) { var e = A(d, k < 8 ? 10f : k < 16 ? 22f : 34f, k * Mathf.Tau / 8); bon = p.Altitude(e) is > 0.8f and < 26f && p.Aplomb(e) > 0.86f && p.Danger(e) > 3f; } if (bon && !p.Lieux.Any(x => x.Dir.DistanceTo(d) * p.Rayon < x.Emprise + 34f)) return d; } return pres; }
        float D(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
        async Task Pose(float d, float face = 0) { s.Vie = s.VieMax; s.Endurance = s.EnduranceMax; Arrete(); if (q.Bete is { } vieux) { vieux.EnVol = false; } var ou = j.GlobalPosition + j.Avant * d; ou.Y = g.HeightAt(ou.X, ou.Z); var b = q.Bete ?? q.Prend(ou); b.Pos = ou; b.Cap = j.Cap + Mathf.Pi + face; b.Vie = b.E.Vie; b.TBlesse = 99; b.Souffle = 1; b.Blase = 0; b.TCoup = 0; b.EnVol = false; b.Vitesse = 0; await images(2); }
        void Ecarte(Func<Sauvage, bool> sauf = null) { foreach (var o in v.Betes.Where(o => o != q.Bete && sauf?.Invoke(o) != true).ToList()) v.Enleve(o); }
        async Task<int> Attend(Func<bool> f, int max) { int i = 0; for (; i < max && !f(); i++) await images(1); return i; }
        // Le joueur se poste à « l » mètres de lui, tourné vers lui, sans quitter ce coin de la planète.
        async Task Pres(float l) { Arrete(); var de = j.GlobalPosition - q.Bete.Pos; de.Y = 0; de = de.LengthSquared() < 1 ? Vector3.Back : de.Normalized(); var ou = q.Bete.Pos + de * l; ou.Y = g.HeightAt(ou.X, ou.Z); j.Place(ou, Mathf.Atan2(-de.X, -de.Z)); await images(3); }
        s.Insensible = true; q.Ecarte = true; if (vues != null) RenderingServer.RenderLoopEnabled = false;

        if (OS.GetCmdlineUserArgs().Contains("--portraits")) { await Portraits(); return; }
        // Le corps : grand, sombre, d'aplomb.
        var d0 = Seigneurs.Juge(m, q.E.Plan); controle("corps du grand prédateur", d0.Count == 0, $"{q.E.Nom}, {q.Titre} : {q.E.Poids:0} kg, {q.E.Vie:0} de vie, {q.E.Degats:0} de dégâts ; {string.Join(" ; ", d0)}");
        var bis = Seigneurs.Tire(p.Param.Graine, 0, q.E.Pays, p.Param.Etrangete); controle("tirage constant", bis.ToJson() == Seigneurs.Tire(p.Param.Graine, 0, q.E.Pays, p.Param.Etrangete).ToJson(), $"{q.Circuit.Count} étapes, {q.Signes.Sites.Count} signes, territoire à {q.Centre.AngleTo(g.Arrivee) * p.Rayon:0} m");

        // Les signes, avant lui.
        var genres = new HashSet<Signes.Genre>(); string notes = "";
        foreach (var t in q.Signes.Sites.GroupBy(x => x.G).Select(x => x.First())) { m.Hud.Note(""); await Va(A(t.Dir, 4f), t.Dir); await Attend(() => t.N != null, 200); await images(20); if (t.N != null) genres.Add(t.G); notes += $" « {m.Hud.DerniereNote} »"; if (vues != null) await Photo(m, $"{vues}/{p.Param.Graine}-{t.G}.png", g.VersScene(t.Dir * (p.Rayon + p.Altitude(t.Dir))) + Vector3.Up * 0.6f, 8f, 0.8f, 0.42f); }
        controle("signes", genres.Count == 3 && (q.Acquis & Seigneur.Fait.Pressenti) != 0, $"{genres.Count} sortes, {q.Signes.Leves} levés{notes}");

        // La rencontre : il prend corps au loin, l'air se tait, les bêtes se sauvent.
        q.Ecarte = false; var plaine = Plaine(q.Circuit[0]); await Va(A(plaine, 118f)); q.Place(plaine); int na = await Attend(() => q.Bete != null, 400); float dn = q.Bete == null ? 0 : q.Distance;
        controle("il prend corps au loin", q.Bete != null && dn > 60f, $"à {dn:0} m après {na / 60f:0.0} s, pire arrêt {v.PireNaissance:0.0} ms ({v.PireEtape})");
        await Va(plaine); if (q.Bete != null) await Pose(60); else await Pose(60); q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0; q.AuCri(); int cris = q.Cris; await images(420); float silence = q.Silence; controle("silence et cri", silence > 0.4f || q.Distance > 75f, $"silence {silence:0.00} à {q.Distance:0} m, cris {q.Cris - cris}");

        // Avertissement, charge, plafond des coups.
        await Va(plaine); await Pose(15); for (int essai = 0; essai < 12 && !q.Degage; essai++) { j.Place(j.GlobalPosition, j.Cap + 0.52f); await images(3); await Pose(15); } Ecarte(); /* une bosse peut cacher la bête : on tourne */ q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0.9f; s.Insensible = false; await images(20); string regard = q.Regard(); int averti = await Attend(() => q.Etat == Seigneur.Humeur.Avertit, 420); if (averti == 420 && q.Bete.Ailee) { q.Remarque(); averti = 0; await Attend(() => !q.Bete.EnVol, 900); }   // passé au-dessus d'une bête immobile sans la voir
        if (vues != null) { await images(50); await Photo(m, $"{vues}/{p.Param.Graine}-menace.png", q.Bete.Pos + Vector3.Up * q.Bete.C.TopHeight * 0.5f, Mathf.Max(q.Bete.C.BodyLength, q.Bete.C.TopHeight) * 1.5f + 2f, q.Bete.Cap + 0.75f, 0.16f); }
        float vie = s.Vie; int charge = await Attend(() => q.Etat == Seigneur.Humeur.Traque, 600); int coup = await Attend(() => s.Vie < vie - 0.5f, 900); float perdu = (vie - s.Vie) / s.VieMax; s.Insensible = true;
        controle("il avertit, puis charge", averti < 420 && charge > 100 && coup < 900 && perdu <= 0.405f, $"vu en {averti / 60f:0.0} s, charge {charge / 60f:0.0} s plus tard, touche après {coup / 60f:0.0} s ; un coup ôte {perdu * 100:0} % de la vie, à {D(q.Bete.Pos, j.GlobalPosition):0.0} m" + (averti < 420 ? "" : $" ; au départ {regard} ; à la fin {q.Regard()}"));
        // Reculer pendant l'avertissement suffit.
        await Va(plaine); await Pose(14); q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0.9f; await Attend(() => q.Etat == Seigneur.Humeur.Avertit, 420); q.Bete.Pos += j.Avant * 30f; int ab = q.Abandons; await Attend(() => q.Abandons > ab, 400); controle("reculer suffit", q.Abandons > ab, q.Raison);
        // Se cacher : le joueur passe hors de sa vue.
        async Task Traque(float d) { await Pose(d); q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0.9f; await Attend(() => q.Etat == Seigneur.Humeur.Avertit, 420); await Attend(() => q.Etat == Seigneur.Humeur.Traque, 400); }
        await Va(plaine); await Traque(14); await Pose(20); var mur = new StaticBody3D { CollisionLayer = 1 }; mur.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60, 24, 0.6f) } }); m.AddChild(mur); var entre = (q.Bete.Pos + j.GlobalPosition) / 2; mur.LookAtFromPosition(entre, new Vector3(j.GlobalPosition.X, entre.Y, j.GlobalPosition.Z)); ab = q.Abandons; int tc = await Attend(() => q.Abandons > ab, 900); mur.QueueFree(); controle("se cacher", q.Abandons > ab, $"« {q.Raison} » après {tc / 60f:0.0} s");
        // L'intimider : une petite bête l'irrite, une chose énorme le renvoie.
        await Va(plaine); await Pose(14); float force = q.Force(s.Effroi); var irrite = new Emoi(); q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0; q.Defie(q.Bete, s.Effroi, 14f, irrite); q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Blase = 0; var renvoie = new Emoi(); q.Defie(q.Bete, s.Effroi / Mathf.Max(0.01f, force) * 1.1f, 14f, renvoie); ab = q.Abandons; await Attend(() => q.Abandons > ab, 300);
        controle("le menacer", renvoie.Renoncent == 1 && q.Raison == "la menace" && (force > 0.6f || irrite.Renoncent == 0), $"cette chimère pèse {force:0.00} de son effroi : riposte {irrite.Ripostent}, recule {irrite.Reculent} ; à force égale : « {q.Raison} »");

        // La chasse : toutes fuient, il tue, mange, puis dort.
        await Va(plaine); await Pose(55, 1.2f); foreach (var o in v.Betes.Where(o => o != q.Bete).ToList()) v.Enleve(o); var proies = v.Especes.Where(e => e.Pays != Zone.Mer && e.Stats.Aisance < 1f).OrderByDescending(e => e.Humeur == Humeur.Territoriale).ThenByDescending(e => e.Humeur == Humeur.Predatrice).Take(3).ToList(); var troupe = new List<Sauvage>();
        foreach (var e in proies) { var ou = q.Bete.Pos + new Vector3((troupe.Count - 1) * 8f, 0, 0) + (q.Bete.Pos - j.GlobalPosition).Normalized() * -13f; ou.Y = g.HeightAt(ou.X, ou.Z); /* au dehors, pas dans la galerie d'en dessous */ troupe.Add(v.Nait(new Nid { Id = 99980 + troupe.Count, Dir = g.Ici(ou), E = e, Effectif = 0 }, ou)); }
        q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0; var fuit = new HashSet<Sauvage>(); for (int i = 0; i < 90; i++) { await images(1); foreach (var o in troupe) if (o.Etat == Etat.Fuit) fuit.Add(o); }
        controle("chacune le fuit", fuit.Count == troupe.Count, string.Join(", ", troupe.Select(o => $"{o.E.Nom} ({o.E.Humeur}) {(fuit.Contains(o) ? "fuit" : "reste, " + o.Etat)}")));
        Sauvage mort = null; void Note(Sauvage o, bool moi) { if (!moi && o != q.Bete) mort ??= o; } v.Tuee += Note; q.Bete.Faim = 1; int chasse = 0; for (; chasse < 7200 && mort == null; chasse++) { if (chasse % 30 == 0) { q.Oublie(); if (q.Distance is > 60f or < 14f) await Pres(38f); } if (chasse % 900 == 899 && !v.Betes.Any(o => o != q.Bete && o.Vivante && D(o.Pos, q.Bete.Pos) < 60f)) { var ou = q.Bete.Pos + new Vector3(16, 0, 10); ou.Y = g.HeightAt(ou.X, ou.Z); v.Nait(new Nid { Id = 99985, Dir = g.Ici(ou), E = proies[0], Effectif = 0 }, ou); } await images(1); if (chasse % 240 == 0 && OS.GetCmdlineUserArgs().Contains("--trace")) GD.Print($"[essai]   {chasse / 60} s : {q.Etat}, {q.Bete.Etat}, faim {q.Bete.Faim:0.00}, souffle {q.Bete.Souffle:0.00}, vite {q.Bete.Vitesse:0.0}, proie {q.Bete.Bete?.E.Nom} à {(q.Bete.Bete == null ? 0 : D(q.Bete.Bete.Pos, q.Bete.Pos)):0.0} m ({q.Bete.Bete?.Etat} {q.Bete.Bete?.Vitesse:0.0} m/s, vie {q.Bete.Bete?.Vie:0}), portée {v.PorteeDe(q.Bete):0.0}, de côté {(q.Bete.Bete is { } z ? Mathf.RadToDeg(Mathf.AngleDifference(q.Bete.Cap, Mathf.Atan2(z.Pos.X - q.Bete.Pos.X, z.Pos.Z - q.Bete.Pos.Z))) : 0):0}°, dénivelé {(q.Bete.Bete?.Pos.Y ?? 0) - q.Bete.Pos.Y:0.0}, dévie {q.Bete.TDevie:0.0}, coup {q.Bete.TCoup:0.0}, frappe {q.Bete.C.Walker.Striking}, joueur à {q.Distance:0} m"); } v.Tuee -= Note;
        controle("il chasse et tue", mort != null, mort == null ? $"rien en {chasse / 60} s ; {q.Etat}, {q.Bete.Etat}, faim {q.Bete.Faim:0.00}" : $"{mort.E.Nom} en {chasse / 60f:0} s"); if (mort == null) return;
        // Voler sa part pendant qu'il mange.
        int repas = await Attend(() => q.Etat == Seigneur.Humeur.Repas && mort.Viande < 14 && q.Bete.C.Walker.MouthThere, 900); if (vues != null) await Photo(m, $"{vues}/{p.Param.Graine}-repas.png", (q.Bete.Pos + mort.Pos) / 2 + Vector3.Up * 0.8f, q.Bete.C.BodyLength * 1.4f + 2f, q.Bete.Cap + 1.2f, 0.22f);
        q.Vole(mort); controle("voler une bouchée", (q.Acquis & Seigneur.Fait.Vole) != 0, $"« {m.Hud.DerniereNote} », {q.Etat} ({repas / 60f:0.0} s d'attente)");
        q.Essaie(Seigneur.Humeur.Repas); int dodo = await Attend(() => q.Etat == Seigneur.Humeur.Sommeil, 1200); await Pres(14f); q.Essaie(Seigneur.Humeur.Sommeil, 90); await images(300); var w = q.Bete.C.Walker; float museau = w.Mouth.Y - g.HeightAt(w.Mouth.X, w.Mouth.Z);
        if (vues != null) await Photo(m, $"{vues}/{p.Param.Graine}-sommeil.png", q.Bete.Pos + Vector3.Up * 0.8f, q.Bete.C.BodyLength * 1.3f + 2f, q.Bete.Cap + 0.8f, 0.20f);
        controle("il mange, puis dort", dodo < 1200 && w.Assoupie > 0.9f && q.Etat == Seigneur.Humeur.Sommeil, $"assoupi {w.Assoupie:0.00}, museau à {museau * 100:0} cm du sol");
        // Passer près d'un dormeur : doucement il dort, au galop il s'éveille.
        q.Essaie(Seigneur.Humeur.Sommeil, 90); await images(300); bool dort = q.Etat == Seigneur.Humeur.Sommeil; await Pres(9f); q.Essaie(Seigneur.Humeur.Sommeil, 90); j.Sprint = true; int reveil = 0; float tour = 1, vite = 0;   // un arbre barre parfois le cercle : elle repart dans l'autre sens
         for (; reveil < 600 && q.Etat == Seigneur.Humeur.Sommeil; reveil++) { var t = q.Bete.Pos - j.GlobalPosition; t.Y = 0; if (reveil % 40 == 39 && j.VitesseSol < 1.5f) tour = -tour; j.Voulu = t.Length() > 7f ? t.Normalized().Rotated(Vector3.Up, reveil > 40 && j.VitesseSol < 1.5f ? tour * 1.1f : 0) : new Vector3(t.Z, 0, -t.X).Normalized() * tour; vite = Mathf.Max(vite, j.VitesseSol); await images(1); } Arrete();
        controle("le sommeil du fauve", dort && reveil < 600, $"dort près d'une bête immobile {dort}, le galop l'éveille en {reveil / 60f:0.0} s, au plus {vite:0.0} m/s");
        // Le vaincre.
        await Pres(5f); q.Essaie(Seigneur.Humeur.Sommeil, 90); q.Bete.Vie = q.E.Vie; await images(60); int adn = Session.Lignee?.F.Adn ?? 0; v.Blesse(q.Bete, s.Degats, null); float surprise = q.E.Vie - q.Bete.Vie; int coups = 1; var grand = q.Bete; while (grand.Vivante && coups < 80) { v.Blesse(grand, s.Degats, null); coups++; await images(20); }
        await images(40); controle("le vaincre", !grand.Vivante && (q.Acquis & Seigneur.Fait.Vaincu) != 0 && surprise > s.Degats * 2.5f, $"premier coup {surprise:0} (dormeur), {coups} coups ; ADN +{(Session.Lignee?.F.Adn ?? 0) - adn} ; carnet : « {Seigneur.Bilan(m.Exploration.Carnet.F).Trim().Replace("\n", " / ")} »");
        if (Session.Lignee is { } li) { await images(420); var gardee = Lignee.Ouvre(p.Param); controle("récompense gardée", li.F.Adn - adn >= 120 && gardee.F.Adn == li.F.Adn && ((Seigneur.Fait)gardee.F.Seigneur & Seigneur.Fait.Vaincu) != 0, $"ADN {adn} -> {li.F.Adn}, relu {gardee.F.Adn} ; pièces apprises : {string.Join(", ", li.F.Apprises)}"); }
        await images(300); controle("il ne revient pas", q.Bete == null || !q.Bete.Vivante, "une seule bête par planète");

        // « --portraits » : les signes et le fauve seulement, pour l'œil.
        async Task Portraits()
        {
            string n = $"{vues}/{p.Param.Graine}"; foreach (var t in q.Signes.Sites.GroupBy(x => x.G).Select(x => x.First())) { await Va(A(t.Dir, 4f), t.Dir); await Attend(() => t.N != null, 200); await images(20); await Photo(m, $"{n}-{t.G}.png", g.VersScene(t.Dir * (p.Rayon + p.Altitude(t.Dir))) + Vector3.Up * 0.7f, t.G == Signes.Genre.Troncs ? 13f : 7.5f, 0.8f, 0.42f); }
            await Va(Plaine(q.Circuit[0])); q.Ecarte = false; await Pose(22); Ecarte(); float gr = Mathf.Max(q.Bete.C.BodyLength, q.Bete.C.TopHeight); q.Bete.Faim = 0; Vector3 Au(float k) => q.Bete.Pos + Vector3.Up * q.Bete.C.TopHeight * k;
            q.Oublie(); q.Essaie(Seigneur.Humeur.Patrouille); q.Oublie(); await images(150); q.Oublie(); await Photo(m, $"{n}-ronde.png", Au(0.5f), gr * 1.35f + 1.5f, q.Bete.Cap + 0.9f, 0.12f);
            await Pose(13); q.Essaie(Seigneur.Humeur.Patrouille); q.Bete.Faim = 0.9f; await Attend(() => q.Etat == Seigneur.Humeur.Avertit, 420); await images(60); await Photo(m, $"{n}-menace.png", Au(0.55f), gr * 1.2f + 1.5f, q.Bete.Cap + 0.6f, 0.05f);
            await Pose(16); q.Essaie(Seigneur.Humeur.Sommeil, 90); await images(420); await Photo(m, $"{n}-sommeil.png", Au(0.2f), gr * 1.2f + 1.5f, q.Bete.Cap + 0.8f, 0.24f); var w = q.Bete.C.Walker; GD.Print($"[essai] museau à {(w.Mouth.Y - g.HeightAt(w.Mouth.X, w.Mouth.Z)) * 100:0} cm du sol, {q.E.Nom}, long de {q.Bete.C.BodyLength:0.0} m, haut de {q.Bete.C.TopHeight:0.0} m");
        }
    }

    /// <summary>Une vue d'un point, à « l » mètres, sous l'angle « a ».</summary>
    static async Task Photo(Monde m, string ou, Vector3 au, float l, float a, float haut)
    {
        if (OS.GetCmdlineUserArgs().Contains("--trace") && m.Sauvages.Maitre?.Bete is { } sb) foreach (var pt in sb.C.Legs) { var bas = 1e9f; var ou_ = Vector3.Zero; foreach (var mi in pt.Foot.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()) for (int q = 0; q < 8; q++) { var c = mi.GlobalTransform * mi.GetAabb().GetEndpoint(q); if (c.Y < bas) { bas = c.Y; ou_ = c; } } GD.Print($"[essai] pied {ou.GetFile()} cheville à {pt.Foot.GlobalPosition.Y - m.Globe.HeightAt(pt.Foot.GlobalPosition.X, pt.Foot.GlobalPosition.Z):0.00} m du sol, bas {bas - m.Globe.HeightAt(ou_.X, ou_.Z):0.00}, vol {sb.EnVol}, pied avant {pt.Foot.GlobalBasis.Z.Normalized()}"); }
        DirAccess.MakeDirRecursiveAbsolute(ou.GetBaseDir()); var g = m.Globe; var cam = new Camera3D { Fov = 45 }; m.AddChild(cam); var espace = m.GetWorld3D().DirectSpaceState; float gene = 1e9f; var oeil = au;
        // L'angle demandé, ou le plus proche d'où ni arbre ni butte ne coupe la vue.
        for (int k = 0; k < 24; k++)
        {
            float b = a + (k + 1) / 2 * (k % 2 == 0 ? 0.24f : -0.24f), note = 0.04f * k; var e = au + new Vector3(Mathf.Sin(b), haut, Mathf.Cos(b)) * l; e.Y = Mathf.Max(e.Y, g.HeightAt(e.X, e.Z) + 0.9f);
            for (int i = 0; i < 6; i++) { var c = e.Lerp(au, i * 0.13f); if (g.HeightAt(c.X, c.Z) > c.Y - 0.35f) note += 3f; using var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 3.6f - 0.45f * i }, Transform = new Transform3D(Basis.Identity, c + Vector3.Up * 2.7f), CollisionMask = 1 }; note += espace.IntersectShape(q, 8).Count(x => x["collider"].AsGodotObject() is Node { Name: var nom } && !nom.ToString().StartsWith("Sol")) * (i == 0 ? 4 : 2); }
            if (note < gene) { gene = note; oeil = e; }
        }
        cam.LookAtFromPosition(oeil, au); cam.MakeCurrent(); m.Joueur.Visible = false; m.Hud.Visible = false;
        RenderingServer.RenderLoopEnabled = true; for (int i = 0; i < 4; i++) await m.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        m.GetViewport().GetTexture().GetImage().SavePng(ou); RenderingServer.RenderLoopEnabled = false; cam.ClearCurrent(); cam.QueueFree(); m.Cam.MakeCurrent(); m.Joueur.Visible = true; m.Hud.Visible = true;
    }
}
