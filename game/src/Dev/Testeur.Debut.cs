using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Cellule;
using Chimere.Core;

namespace Chimere.Dev;

/// <summary>Du titre à la première créature : l'écran titre, la cellule, le choix du monde, l'atelier.</summary>
public partial class Testeur
{
    async Task ÉcranTitre()
    {
        Exige("l'écran titre s'affiche", await Attend(() => Trouve("Nouvelle lignée") != null, 5)); await Temps(2.5f); await Regarde("titre");
        Controle("aucune partie à reprendre", Trouve("Reprendre") == null);
        await Clique(_sansCellule ? "Naître sur la terre ferme" : "Nouvelle lignée");
    }

    // ---------------------------------------------------------------- cellule

    async Task PhaseCellule()
    {
        PhaseCellule m = null; bool quittee = false; bool abrege = OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--palier="));   // mise au point : la cellule commence déjà grande
        Exige("la cellule s'ouvre", await Attend(() => (m = GetTree().CurrentScene as PhaseCellule)?.Ui is { } u && (u.Ecran || abrege), 10)); await Temps(1.5f); if (!abrege) await Regarde("cellule-bouche");
        if (!abrege) await Clique(_regime switch { "algues" => "Brouteuse", "deux" => "Opportuniste", _ => "Chasseresse" }); Exige("la partie commence", await Attend(() => !m.Ui.Ecran, 3)); await Temps(2); await Regarde("cellule-debut");
        var e = m.Eco; var h = new Humain(e, e.Plan.Regime, true, _graine); float debut = Seconde, tPalier = Seconde, tAchat = 0, avant = e.Croissance; int palier = 0, morts = 0, achats = 0; bool toxine = false, vuMenace = false; var acquis = new System.Collections.Generic.List<Pose>();
        while (!e.Fini)
        {
            if (Seconde - debut > 25 * 60) throw new Abandon($"la phase cellule ne finit pas : palier {e.Palier + 1}, {e.Morts} morts");
            if (e.Croissance > avant + 0.005f) Repere("premier repas de la cellule");
            if (e.Palier != palier) { Dit($"palier {e.Palier + 1} après {Seconde - tPalier:0} s, {e.Morts} mort(s), {achats} organite(s)"); palier = e.Palier; tPalier = Seconde; await Temps(2.5f); await Regarde($"cellule-palier-{palier + 1}"); if (palier == 1) Repere("premier changement d'échelle"); }
            // Une seule fois : partir depuis la pause, retrouver la cellule depuis le titre, et continuer.
            if (!quittee && e.Vivant && !e.EnPassage && (e.Palier >= 1 && Seconde - tPalier > 20)) { quittee = true; Bouton(MouseButton.Right, false); toxine = false; m = await QuitteLaCellule(m); if (m == null) return; e = m.Eco; h = new Humain(e, e.Plan.Regime, true, _graine); foreach (var p0 in acquis) h.Achete(p0); }
            if (!e.Vivant)
            {
                Souris(_souris); if (toxine) { Bouton(MouseButton.Right, false); toxine = false; }
                Repere("première mort de la cellule"); if (!await Attend(() => m.Ui.Ecran, 6)) throw new Abandon("mort de la cellule sans écran"); await Temps(0.6f); if (morts++ == 0) await Regarde("cellule-mort");
                await Clique("Renaître"); if (!await Attend(() => e.Vivant && !m.Ui.Ecran, 3)) throw new Abandon("la cellule fille ne naît pas"); continue;
            }
            h.Vit(1 / Ips); if (!vuMenace && m.Eco.Menaces(9).Any()) { vuMenace = true; Repere("première menace à l'écran"); await Regarde("cellule-menace"); }
            if (_i % 3 == 0) Souris(DansFenetre(m.Cam.UnprojectPosition(new Vector3(h.Curseur.X, h.Curseur.Y, 0))));
            if (h.Elan) { Bouton(MouseButton.Left, true); Bouton(MouseButton.Left, false); } if (h.Toxine != toxine) { toxine = h.Toxine; Bouton(MouseButton.Right, toxine); }
            await Images(1); tAchat += 1 / Ips;
            if (tAchat > 12 && !e.EnPassage && e.Vivant && h.Envie() is { } p && !m.Eco.Menaces(8).Any()) { tAchat = 0; if (await Greffe(m, p, achats == 0)) { achats++; Repere("premier organite"); } acquis.Add(p); h.Achete(p); }   // refusée (la place est prise) : on passe à la suivante, comme tout le monde
        }
        Bouton(MouseButton.Right, false); await Temps(1.5f); float duree = (Seconde - debut) / 60; Controle("la cellule atteint le bord du monde", m.Ui.Ecran, $"{duree:0.0} min, {e.Morts} mort(s), {achats} organite(s) greffé(s)"); Controle("au moins un organite greffé", achats > 0);
        await Regarde("cellule-fin"); await Clique(_milieu switch { "eau" => "L’eau", "air" => "L’air", _ => "La terre" }); await Attend(() => Trouve("Choisir un monde") != null, 3); await Temps(0.5f); await Regarde("cellule-epilogue"); Repere("sortie de la cellule"); await Clique("Choisir un monde");
    }

    async Task<PhaseCellule> QuitteLaCellule(PhaseCellule m)
    {
        var e = m.Eco; await Tape(Key.Escape); if (!await Attend(() => m.Ui.Ecran, 2)) throw new Abandon("Échap ne met pas la cellule en pause"); int palier = e.Palier, corps = e.Plan.Poses.Count; float croissance = e.Croissance, adn = e.Adn; await Temps(0.4f); await Regarde("cellule-pause"); await Clique("Écran titre");
        Exige("le titre propose de reprendre la cellule", await Attend(() => Trouve("Reprendre la cellule") != null, 10)); await Temps(2); await Regarde("titre-cellule"); if (_quitteCellule) return null;
        return await RetrouveLaCellule(palier, corps, croissance, adn);
    }

    async Task<PhaseCellule> RetrouveLaCellule(int palier, int corps, float croissance, float adn)
    {
        PhaseCellule m = null; await Clique("Reprendre la cellule"); Exige("la cellule reprend sans rien redemander", await Attend(() => (m = GetTree().CurrentScene as PhaseCellule)?.Eco is { Vivant: true } && m.Ui is { Ecran: false }, 10)); await Temps(0.5f); var e = m.Eco;
        Controle("la cellule reprise est la même", e.Palier == palier && e.Plan.Poses.Count == corps && Mathf.Abs(e.Croissance - croissance) < 0.06f && Mathf.Abs(e.Adn - adn) < 3, $"palier {palier + 1}, {corps} organites, {croissance * 100:0} %, {adn:0} ADN ; relu {e.Palier + 1}, {e.Plan.Poses.Count}, {e.Croissance * 100:0} %, {e.Adn:0}"); await Regarde("cellule-reprise"); return m;
    }

    Vector2 DansFenetre(Vector2 p) { var v = GetViewport().GetVisibleRect().Size; return new Vector2(Mathf.Clamp(p.X, 4, v.X - 4), Mathf.Clamp(p.Y, 4, v.Y - 4)); }

    /// <summary>S'enkyster, prendre un organite dans la liste, cliquer la membrane, repartir.</summary>
    async Task<bool> Greffe(PhaseCellule m, Pose p, bool image)
    {
        var e = m.Eco; int avant = e.Plan.Poses.Count; float adn = e.Adn; var f = Organites.Fiche(p.O); await Tape(Key.O); if (!await Attend(() => m.Ui.EnChoix, 2)) { if (e.Vivant && !e.EnPassage && !m.Ui.Ecran) Controle("O ouvre les organites", false); return false; }   // morte ou en plein changement d'échelle à cet instant : ce n'est pas un défaut
        await Temps(1.2f); if (image) await Regarde("cellule-organites"); await Clique(m.Ui.Bouton(p.O), f.Nom);
        if (!f.Interne) { await Vers(m.Ui.Vise(p.Angle)); if (image) await Regarde("cellule-greffe", false); await Clic(); }
        bool ok = e.Plan.Poses.Count == avant + 1; if (!ok && image) Controle($"greffer « {f.Nom} »", false, $"{adn:0} ADN, prix {f.Cout}");
        await Clique("Rompre le kyste"); if (m.Ui.EnChoix) Controle("quitter l'écran des organites", false); return ok;
    }

    // ---------------------------------------------------------------- monde et première créature

    async Task ChoisitMonde()
    {
        Exige("le générateur de mondes s'ouvre", await Attend(() => GetTree().CurrentScene is World.Generateur && Trouve("VIVRE ICI") != null, 10));
        bool Pret() => Tous<Label>(GetTree().CurrentScene).Any(l => l.Text.Contains("lieux à découvrir")); Exige("la planète se dessine", await AttendVrai(Pret, 60)); await Temps(1); await Regarde("monde");
        // Une graine écrite au clavier, pour que la partie soit la même à chaque fois.
        var g = Tous<LineEdit>(GetTree().CurrentScene).First(); await Vers(g.GetGlobalRect().GetCenter()); await Clic(); await Clic(); await Images(2);
        Lettre(Key.Ctrl, true); Input.ParseInputEvent(new InputEventKey { Keycode = Key.A, PhysicalKeycode = Clavier.PlaceDe(Key.A), CtrlPressed = true, Pressed = true }); await Images(1); Input.ParseInputEvent(new InputEventKey { Keycode = Key.A, PhysicalKeycode = Clavier.PlaceDe(Key.A), CtrlPressed = true }); Lettre(Key.Ctrl, false);
        await Ecrit(_graine.ToString()); await Tape(Key.Enter); await Temps(1); await AttendVrai(Pret, 60); Controle("la graine tapée change de monde", g.Text == _graine.ToString(), g.Text);
        await Clique("VIVRE ICI");
    }

    BuilderUi.Builder Atelier => GetTree().CurrentScene as BuilderUi.Builder;

    async Task PremièreCréature()
    {
        Exige("l'atelier s'ouvre", await Attend(() => Atelier?.Creature != null, 20)); await AttendVrai(() => false, 1); await Temps(1); await Regarde("atelier-naissance");
        var b = Atelier; Dit($"origine proposée : {Session.Lignee?.F.Origine}, {Session.Lignee?.Reste(b.Blueprint)} ADN libres sur {Session.Lignee?.Adn}"); Controle("la créature proposée peut naître", b.Blueprint.IsPlayable && Session.Lignee?.Permet(b.Blueprint) == true);
        // Un changement avant de naître : la tête se choisit sur la bête et se règle à la molette.
        await Choisit(Slots.Tete); float t0 = b.Blueprint.ScaleOf(Slots.Tete); await MoletteSur(Slots.Tete, -2); Controle("la molette rapetisse la tête", b.Blueprint.ScaleOf(Slots.Tete) < t0 - 0.01f, $"{t0:0.00} puis {b.Blueprint.ScaleOf(Slots.Tete):0.00}"); await Regarde("atelier-molette");
        var nom = Tous<LineEdit>(b).First(l => l.PlaceholderText == "Nom de ta lignée"); await Vers(nom.GetGlobalRect().GetCenter()); await Clic(); await Images(2); await Ecrit("Morwen"); await Tape(Key.Enter); Controle("le nom se tape au clavier", b.Blueprint.Name == "Morwen", b.Blueprint.Name);
        // La piste d'essai, aller et retour : la lignée doit revenir telle quelle.
        await Clique("Tester la marche"); Controle("la piste d'essai s'ouvre", await Attend(() => GetTree().CurrentScene?.Name.ToString().Contains("Banc") == true || GetTree().CurrentScene is Banc.Banc, 10)); await Temps(4); await Regarde("piste"); await Tape(Key.Escape);
        Exige("Échap ramène à l'atelier", await Attend(() => Atelier?.Creature != null, 20)); await Temps(1); b = Atelier; Controle("la lignée revient intacte de la piste", Session.Lignee != null && b.Blueprint.Name == "Morwen" && Trouve("NAÎTRE") != null, b.Blueprint.Name);
        await Clique("NAÎTRE");
    }

    /// <summary>Choisit un emplacement en cliquant sa pastille sur la bête, ou à défaut son bouton.</summary>
    async Task Choisit(string slot)
    {
        var b = Atelier; if (Slots.Base(b.Selected ?? "") == slot) return; var d = b.GetNode<BuilderUi.AnchorOverlay>("Interface/Racine/Pastilles").Dots.FirstOrDefault(x => x.Slot == slot);
        if (d.Slot != null) { await Vers(d.Pos); await Images(2); await Clic(); } if (Slots.Base(b.Selected ?? "") != slot) await Clique(slot switch { Slots.Tete => "Tête", Slots.Queue => "Queue", Slots.Bouche => "Bouche", Slots.Corps => "Corps", _ => slot });
        Controle($"choisir « {slot} »", Slots.Base(b.Selected ?? "") == slot, b.Selected ?? "rien"); await Temps(0.5f);
    }

    async Task MoletteSur(string slot, int crans)
    {
        var b = Atelier; var r = b.PartScreenRects(slot); if (r.Count == 0) { Controle($"voir « {slot} » dans l'atelier", false); return; }
        await Vers(r[0].GetCenter()); await Images(3); await Molette(crans); await Images(4);
    }
}
