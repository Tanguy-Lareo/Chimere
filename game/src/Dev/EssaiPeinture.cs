using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere;

/// <summary>
/// Essai de l'atelier de peinture, sans affichage : « Builder.tscn -- --essai-peinture ». Peindre, annuler, changer une pièce,
/// l'agrandir, sauvegarder, recharger, comparer. Avec un affichage et « --vues=dossier » : quelques images de l'atelier.
/// </summary>
public static class EssaiPeinture
{
    static int _mal;
    static void V(string quoi, bool ok, string d = "") { if (!ok) _mal++; GD.Print($"[peinture] {(ok ? "OK   " : "ÉCHEC")} {quoi} {d}"); }
    static async Task Images(Node n, int k) { for (int i = 0; i < k; i++) await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); }
    static string Vues => DisplayServer.GetName() == "headless" ? null : OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vues="))?[7..];

    static async Task Vue(Builder b, string nom, int avant = 3)
    {
        if (Vues == null) return; RenderingServer.RenderLoopEnabled = true; await Images(b, avant); await b.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        b.GetViewport().GetTexture().GetImage().SavePng($"{Vues}/{nom}.png"); RenderingServer.RenderLoopEnabled = false;
    }

    static Toile T(Builder b) => b.Creature.Living.Toile;
    static bool Rouge(Color c) => c.R > 0.4f && c.G < 0.25f;

    /// <summary>Point de l'écran où l'on voit une pièce : au plus près de l'œil sur l'axe de son milieu.</summary>
    static Vector2 Ecran(Builder b, string slot, float avant = 0, float haut = 0)
    {
        var pose = T(b).Pose(b.Creature.Living.Pose()); var l = Enumerable.Range(0, T(b).F.Length).Where(i => T(b).SlotDe(i) == slot && pose[3 * i].X > 0).Select(i => pose[3 * i]).ToList(); Vector3 lo = l.Aggregate((x, y) => x.Min(y)), hi = l.Aggregate((x, y) => x.Max(y)), m = (lo + hi) / 2, d = (hi - lo) / 2;
        return b.Stage.Camera.UnprojectPosition(b.Creature.GlobalTransform * (m + new Vector3(0, d.Y * haut, d.Z * avant)));
    }

    static async Task Trait(Builder b, params Vector2[] p) { b.Trace(p); await Images(b, 2); }

    public static async Task Atelier(Builder b)
    {
        try { await Joue(b); } catch (Exception e) { V("sans erreur", false, e.ToString()); }
        GD.Print($"[peinture] {(_mal == 0 ? "tout est bon" : $"{_mal} échec(s)")}"); var arbre = b.GetTree();
        if (Vues != null) try { await DansLeMonde(b, arbre); } catch (Exception e) { V("vue du monde", false, e.ToString()); }
        foreach (var (n, _) in MesRobes.Toutes()) MesRobes.Jette(n); arbre.Quit(_mal == 0 ? 0 : 1);
    }

    /// <summary>La bête peinte, sur l'île d'essai : la peinture entre dans le monde sans rien y changer.</summary>
    static async Task DansLeMonde(Builder b, SceneTree arbre)
    {
        b.SetBlueprint(Exemples.Get("cerf+tete:bison+pattes:loup")); b.Blueprint.Peinture.Couches.AddRange(RobesPretes.Get("Tigre")); RenderingServer.RenderLoopEnabled = false; b.Explore();
        World.Monde m = null; for (int i = 0; i < 1500 && m?.Joueur == null; i++) { await arbre.ToSignal(arbre, SceneTree.SignalName.ProcessFrame); m = arbre.CurrentScene as World.Monde; }
        for (int i = 0; i < 40; i++) await arbre.ToSignal(arbre, SceneTree.SignalName.ProcessFrame);
        m.Cam.Lacet = m.Joueur.Rotation.Y + 1.1f; m.Cam.Tangage = 0.12f; for (int i = 0; i < 20; i++) await arbre.ToSignal(arbre, SceneTree.SignalName.ProcessFrame);
        RenderingServer.RenderLoopEnabled = true; for (int i = 0; i < 3; i++) await arbre.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); arbre.Root.GetTexture().GetImage().SavePng($"{Vues}/9-monde.png");
        V("peinte dans le monde", !m.Joueur.Bete.Blueprint.Peinture.Vide && m.Joueur.Bete.SkinMaterial.GetShaderParameter("peint").AsBool());
    }

    static async Task Joue(Builder b)
    {
        if (Vues != null) { DirAccess.MakeDirRecursiveAbsolute(Vues); RenderingServer.RenderLoopEnabled = false; }
        MesRobes.Dossier = "user://essai-robes"; foreach (var (n, _) in MesRobes.Toutes()) MesRobes.Jette(n);
        var rouge = Color.FromHtml("8a1f16"); await Images(b, 4);
        // Ce que voit un joueur qui ouvre le builder, puis qui touche la tête.
        if (Vues != null) { RenderingServer.RenderLoopEnabled = true; await Vue(b, "00-ouverture", 60); RenderingServer.RenderLoopEnabled = true; b.GetViewport().PushInput(new InputEventMouseMotion { Position = new Vector2(500, 330), GlobalPosition = new Vector2(500, 330) }); await Vue(b, "00-survol", 3); b.SelectSlot(Slots.Tete); await Vue(b, "01-tete", 60); b.SelectSlot(null); }

        // Une créature d'avant la peinture se lit nue et se réécrit à l'identique.
        b.LoadPure("loup"); string nu = b.Blueprint.ToJson(); V("ancienne sauvegarde", !nu.Contains("peinture") && CreatureBlueprint.FromJson(nu).Peinture.Vide && CreatureBlueprint.FromJson(nu).ToJson() == nu);

        // Peindre à main levée : le maillage ne bouge pas, l'autre côté suit.
        b.OuvrePeinture(true); b.Stage.SetView(90, 8); await Images(b, 3); var maille = b.Creature.Living.Mesh.Mesh; ulong vierge = T(b).Empreinte;
        b.ChoisitOutil(Outil.Pinceau); b.ChoisitTeinte(rouge, false); b.Pinceau(0.5f); ulong t0 = Time.GetTicksUsec();
        await Trait(b, Ecran(b, Slots.Corps, -0.5f), Ecran(b, Slots.Corps, 0f, 0.2f), Ecran(b, Slots.Corps, 0.5f)); float a = T(b).Couverture(Slots.Corps, Rouge); ulong peint = T(b).Empreinte;
        V("trait posé", a > 0.02f && a < 0.8f && peint != vierge, $"{a:P0} du corps, {(Time.GetTicksUsec() - t0) / 1000} ms"); V("maillage intact", ReferenceEquals(maille, b.Creature.Living.Mesh.Mesh) || maille == b.Creature.Living.Mesh.Mesh);
        // Les mèches du loup ne sont pas symétriques : on tolère l'écart.
        float g = T(b).Couverture(null, null, 1), d = T(b).Couverture(null, null, -1); V("les deux côtés à la fois", g > 0.01f && d > 0.6f * g && g > 0.6f * d, $"{g:P1} à gauche, {d:P1} à droite");
        b.Annule(); await Images(b, 2); V("annuler", T(b).Empreinte == vierge && b.Blueprint.Peinture.Vide); b.Retablit(); await Images(b, 2); V("rétablir", T(b).Empreinte == peint && b.Blueprint.Peinture.Couches.Count == 1);

        // Sans symétrie, un seul côté.
        b.Annule(); b.Pinceau(0.5f, symetrie: false); await Trait(b, Ecran(b, Slots.Corps, -0.4f), Ecran(b, Slots.Corps, 0.4f)); (g, d) = (T(b).Couverture(null, null, 1), T(b).Couverture(null, null, -1));
        V("un seul côté", Mathf.Max(g, d) > 0.01f && Mathf.Min(g, d) < 0.002f, $"{g:P1} et {d:P1}"); b.Annule(); b.Pinceau(0.5f); await Images(b, 1);

        // Motif sur toute la bête, puis gomme.
        b.ChoisitTeinte(Color.FromHtml("150f0b"), false); b.ChoisitMotif(Motif.Rosettes); await Images(b, 2); float r0 = T(b).Couverture(Slots.Corps); V("motif sur toute la bête", r0 > 0.08f && r0 < 0.7f && T(b).Couverture(Slots.Avant) > 0.02f, $"{r0:P0} du corps");
        b.ChoisitOutil(Outil.Gomme); b.Pinceau(0.8f); await Trait(b, Ecran(b, Slots.Corps, -0.9f), Ecran(b, Slots.Corps, 0.9f)); float r1 = T(b).Couverture(Slots.Corps); V("gomme", r1 < 0.75f * r0, $"{r0:P0} -> {r1:P0}"); b.Annule(); b.Annule(); await Images(b, 2); V("retour à la peau nue", T(b).Empreinte == vierge);

        // Un trait sur la tête survit au changement de tête, revient exact, et suit l'échelle.
        b.ChoisitOutil(Outil.Pinceau); b.ChoisitTeinte(rouge, false); b.Pinceau(0.38f); await Trait(b, Ecran(b, Slots.Tete, -0.2f), Ecran(b, Slots.Tete, 0.3f)); float t1 = T(b).Couverture(Slots.Tete, Rouge); ulong tete = T(b).Empreinte; string avant = b.Blueprint.ToJson(), idTete = b.Blueprint.Parts[Slots.Tete].Id;
        b.PlacePart(Slots.Tete, "bison_tete"); await Images(b, 2); float t2 = T(b).Couverture(Slots.Tete, Rouge); V("la peinture passe à la nouvelle tête", t1 > 0.03f && t2 > 0.3f * t1 && t2 < 3f * t1, $"{t1:P0} -> {t2:P0}");
        b.PlacePart(Slots.Tete, idTete); await Images(b, 2); V("et revient exacte", T(b).Empreinte == tete);
        b.SelectSlot(Slots.Tete); b.SetScale(1.2f); await Images(b, 2); float t3 = T(b).Couverture(Slots.Tete, Rouge); V("elle grandit avec sa pièce", Mathf.Abs(t3 - t1) < 0.35f * t1, $"{t1:P1} -> {t3:P1}"); b.SelectSlot(null);
        b.Annule(); b.Annule(); b.Annule(); await Images(b, 2); V("tout annulé, même les pièces", b.Blueprint.ToJson() == avant && T(b).Empreinte == tete);
        b.RemovePart(Slots.Tete); await Images(b, 2); V("pièce retirée, peinture en attente", b.Blueprint.Peinture.Couches.Count == 1 && T(b).Couverture(Slots.Tete) == 0); b.PlacePart(Slots.Tete, idTete); await Images(b, 2); V("elle l’attendait", T(b).Couverture(Slots.Tete, Rouge) > 0.7f * t1);

        // Détails : la copie est peinte comme l'original, le retrait emporte la peinture.
        string corne = b.AddDetail("acc_plaque"); b.ChoisitOutil(Outil.Pot); await Images(b, 1); b.Blueprint.Peinture.Couches.Add(new Couche { Outil = Outil.Pot, C1 = rouge, Pieces = new[] { corne }, Sur = Matieres.Robe | Matieres.Corne }); b.SelectSlot(corne); b.DuplicateDetail(); string copie = b.Selected;
        V("copie peinte", copie != corne && b.Blueprint.Peinture.Couches[^1].Pieces.Contains(copie), $"{corne}, {copie}"); b.RemovePart(copie); b.RemovePart(corne); V("détail retiré, peinture oubliée", !b.Blueprint.Peinture.Couches.Any(c => c.Pieces.Contains(corne))); b.SelectSlot(null);

        // Mélange peint : sauver, recharger, comparer données et images.
        foreach (var (qui, robe) in new[] { ("cerf+tete:bison+pattes:loup", "Tigre"), ("dragon+tete:chimpanze", "Noir et braise") })
        {
            b.SetBlueprint(Exemples.Get(qui)); b.Rename("Essai peinture"); b.Enrobe(robe); await Images(b, 2); b.ChoisitOutil(Outil.Pinceau); b.ChoisitTeinte(rouge, false); b.Pinceau(0.4f, 0.8f, Bord.Fondu, Effet.Luisant); await Trait(b, Ecran(b, Slots.Corps, -0.4f), Ecran(b, Slots.Corps, 0.6f));
            string j = b.Blueprint.ToJson(); ulong e = T(b).Empreinte; b.SaveCurrent(); b.LoadPure("poney"); bool lu = b.LoadFrom(CreatureBlueprint.PathFor("Essai peinture")); await Images(b, 2);
            V($"sauver et recharger {qui}", lu && b.Blueprint.ToJson() == j && T(b).Empreinte == e, $"{j.Length / 1024} Ko, {b.Blueprint.Peinture.Couches.Count} couches, données {(b.Blueprint.ToJson() == j ? "égales" : "différentes")}, images {(T(b).Empreinte == e ? "égales" : "différentes")}"); V("cornes et yeux épargnés par le pinceau", T(b).F.Where((f, i) => f.Pupille && T(b).Teinte(i).couverture > 0).Count() == 0);
        }

        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(CreatureBlueprint.PathFor("Essai peinture")));   // rien ne traîne parmi les vraies créatures

        // Dans le monde : même corps et même peinture partagent leur peau, une autre peinture non.
        var bp = Exemples.Get("cerf"); bp.Peinture.Couches.AddRange(RobesPretes.Get("Zèbre")); var autre = bp.Clone(); autre.Peinture.Couches.RemoveAt(1); LivingSkin.VidePeaux();
        Creature c1 = CreatureAssembler.Build(bp, peau: "essai"), c2 = CreatureAssembler.Build(bp.Clone(), peau: "essai"), c3 = CreatureAssembler.Build(autre, peau: "essai"); Variant X(Creature c) => c.SkinMaterial.GetShaderParameter("peinture");
        V("peau partagée, peinture comprise", c1.Living.Mesh.Mesh == c2.Living.Mesh.Mesh && X(c1).AsGodotObject() == X(c2).AsGodotObject() && X(c1).AsGodotObject() != null && X(c3).AsGodotObject() != X(c1).AsGodotObject()); foreach (var c in new[] { c1, c2, c3 }) c.Free(); LivingSkin.VidePeaux();

        // Une robe gardée habille une autre bête, coups de pinceau compris ; ce qui vise une pièce absente n'encombre pas la pile.
        b.SetBlueprint(Exemples.Get("cerf+tete:bison")); b.Enrobe("Tigre"); await Images(b, 2); b.ChoisitOutil(Outil.Pinceau); b.ChoisitTeinte(rouge, false); b.Pinceau(0.5f); await Trait(b, Ecran(b, Slots.Corps, -0.3f), Ecran(b, Slots.Corps, 0.3f));
        b.Blueprint.Peinture.Couches.Add(new Couche { Outil = Outil.Pot, C1 = rouge, Pieces = new[] { "accessoires#7" } }); string robe1 = Json.Stringify(b.Blueprint.Peinture.Ecrit()); string nom = b.GardeRobe("Essai"), nom2 = b.GardeRobe("Essai");
        b.LoadPure("loup"); b.EnrobeDe(nom); await Images(b, 2); int nc = b.Blueprint.Peinture.Couches.Count; float cr = T(b).Couverture(Slots.Corps, Rouge);
        V("robe gardée, posée sur une autre bête", nom == "Essai" && nom2 == "Essai 2" && MesRobes.Toutes().Count == 2 && nc == 4 && cr > 0.02f && T(b).Couverture(Slots.Corps) > 0.5f, $"{nc} couches, trait rouge {cr:P0} du corps");
        V("relue à l'identique", Json.Stringify(new Peinture().Avec(MesRobes.Toutes()[0].Couches).Ecrit()) == robe1); b.Annule(); await Images(b, 1); V("robe annulée", b.Blueprint.Peinture.Vide); b.JetteRobe(nom2); V("robe jetée", MesRobes.Toutes().Count == 1);

        // En partie, peindre ne coûte rien.
        int prix = Lignee.Valeur(b.Blueprint); b.Enrobe("Panthère"); V("la peinture est gratuite en ADN", Lignee.Valeur(b.Blueprint) == prix); V("elle suit la lignée", CreatureBlueprint.FromJson(b.Blueprint.ToJson()).Peinture.Empreinte == b.Blueprint.Peinture.Empreinte && !b.Blueprint.Peinture.Vide);

        // Fluidité : un long trait, image par image.
        b.SetBlueprint(Exemples.Get("dragon")); await Images(b, 2); b.ChoisitOutil(Outil.Pinceau); b.Pinceau(0.45f); Vector2 p0 = Ecran(b, Slots.Corps, -0.8f), p1 = Ecran(b, Slots.Cou, 0.4f); b.PeintDebut(p0); ulong pire = 0, total = 0;
        for (int i = 1; i <= 40; i++) { ulong u = Time.GetTicksUsec(); b.PeintSurvol(p0.Lerp(p1, i / 40f)); b.SuitPinceau(); u = Time.GetTicksUsec() - u; total += u; pire = Math.Max(pire, u); } b.PeintFin(); await Images(b, 1); V("trait fluide", total / 40 < 60000, $"{total / 40000f:0.0} ms par image en moyenne, {pire / 1000f:0.0} au pire, {T(b).Points} points, {T(b).F.Length} facettes");
        if (Vues != null) await Atelier2(b);
    }

    /// <summary>Images de l'atelier, pour juger l'interface.</summary>
    static async Task Atelier2(Builder b)
    {
        b.SetBlueprint(Exemples.Get("cerf+tete:bison")); b.Stage.SetView(120, 10); await Images(b, 4); b.ChoisitOutil(Outil.Pinceau); b.PeintSurvol(Ecran(b, Slots.Corps, 0.2f)); await Vue(b, "1-pinceau", 8);
        b.PeintSurvol(null); b.Enrobe("Vipère"); b.GardeRobe("Marais"); b.Enrobe("Noir et braise"); b.GardeRobe("Cendre"); b.Enrobe("Tigre"); b.GardeRobe("Vieux tigre du nord"); b.ChoisitCouche(1); await Vue(b, "2-motif", 4); b.ChoisitOutil(Outil.Motif); b.ChoisitMotif(Motif.Echine); await Vue(b, "3-motifs", 4); Builder.FinOuvert = true;
        b.SetBlueprint(Exemples.Get("loup")); b.Stage.SetView(125, 8); b.ChoisitOutil(Outil.Pinceau); await Images(b, 3); b.Pinceau(0.55f, 0.9f, Bord.Fondu); b.ChoisitTeinte(Color.FromHtml("1d1916"), false); await Trait(b, Ecran(b, Slots.Corps, -0.9f, 0.7f), Ecran(b, Slots.Corps, 0, 0.6f), Ecran(b, Slots.Corps, 0.8f, 0.6f));
        b.Pinceau(0.30f, 1f, Bord.Net, Effet.Cicatrice); b.ChoisitTeinte(Color.FromHtml("9a6a58"), false); await Trait(b, Ecran(b, Slots.Corps, 0.1f, 0.3f), Ecran(b, Slots.Corps, 0.5f, -0.3f)); b.Pinceau(0.34f, 1f, Bord.Facettes, Effet.Luisant); b.ChoisitTeinte(Color.FromHtml("47130f"), false); await Trait(b, Ecran(b, Slots.Tete, 0.3f, -0.1f), Ecran(b, Slots.Tete, 0.8f, -0.2f)); await Vue(b, "4-main-levee", 4);
        b.Stage.SetView(100, -30); await Vue(b, "5-dessous", 4); b.OuvrePeinture(false); b.SelectSlot(Slots.Corps); b.Stage.SetView(125, 10); await Vue(b, "6-pieces", 10);
        b.SetBlueprint(Exemples.Get("cerf+tete:bison")); b.Enrobe("Tigre"); b.SelectSlot(Slots.Tete); await Images(b, 4); var o = b.GetViewport().GetVisibleRect().GetCenter(); b.BeginRing(1, 0, o); b.Drag(o + new Vector2(60, 25), false); await Vue(b, "7-geste", 4); b.EndDrag(); await Vue(b, "8-apres", 4);
    }
}
