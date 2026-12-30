using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;
using Chimere.World;

namespace Chimere;

/// <summary>
/// Essai d'une partie de bout en bout, sans affichage : « Builder.tscn -- --essai-lignee --lignees=dossier --carnets=dossier ».
/// Naître avec un budget, gagner de l'ADN, apprendre des pièces, rentrer au nid, évoluer, mourir, sauvegarder, reprendre.
/// </summary>
public static class EssaiLignee
{
    static int _phase, _mal; static ParamPlanete _p;
    static void V(string quoi, bool ok, string d = "") { if (!ok) _mal++; GD.Print($"[lignee] {(ok ? "OK   " : "ÉCHEC")} {quoi} {d}"); }
    static async Task Images(Node n, int k) { for (int i = 0; i < k; i++) await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); }

    static string Vues => DisplayServer.GetName() == "headless" ? null : OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vues="))?[7..];

    /// <summary>Avec un affichage et « --vues=dossier » : une image ; le reste de l'essai se joue sans rien dessiner.</summary>
    static async Task Vue(Node n, string nom, int avant = 8)
    {
        if (Vues == null) return; DirAccess.MakeDirRecursiveAbsolute(Vues);
        RenderingServer.RenderLoopEnabled = true; await Images(n, avant); n.GetViewport().GetTexture().GetImage().SavePng($"{Vues}/{nom}.png"); RenderingServer.RenderLoopEnabled = false;
    }

    public static async Task Atelier(Builder b)
    {
        if (Vues != null) RenderingServer.RenderLoopEnabled = false;
        var arbre = b.GetTree(); await Images(b, 5);
        if (_phase == 0)
        {
            _phase = 1; _p = ParamPlanete.Hasard(7); Lignee.Oublie(_p); Prix();
            var l = Lignee.Ouvre(_p); Session.Lignee = l; Session.Planete = _p.Copie(); Session.Current = l.Ancetre("poney"); arbre.ChangeSceneToFile("res://scenes/Builder.tscn"); return;
        }
        var L = Session.Lignee;
        if (_phase == 1)
        {
            _phase = 2;
            // Ce que la cellule lègue : ADN plafonné, trait, animal de même régime ; une seule fois.
            var t = Lignee.Ouvre(ParamPlanete.Hasard(8)); var h = new Cellule.Heritage { Adn = 90, Regime = "Chair", Trait = "Véloce" }; t.Herite(h); t.Herite(h); var anc = t.Ancetre(Lignee.AnimalDe(h));
            V("héritage de la cellule", t.Adn == Lignee.Depart + Lignee.DonMax && t.A("Véloce") && t.F.Origine == "loup" && t.Permet(anc), $"{t.Adn} ADN, {t.F.Trait}, {t.F.Origine}");
            V("ancêtre abordable", L.Permet(b.Blueprint), $"{Lignee.Valeur(b.Blueprint)} sur {L.Adn}");
            var ail = PartRegistry.All.Where(d => Core.Catalogue.DAilleurs(d.Animal) && d.Model != null).ToList(); bool cache = ail.Count > 0 && ail.All(d => !t.Connait(d) && !t.Soupconne(d)); bool jamais = Enumerable.Range(0, 60).All(i => t.Revele(i) is not { } d || !Core.Catalogue.DAilleurs(d.Animal));
            var dons = t.Contact(2, new System.Random(5)); V("pièces d’ailleurs", cache && jamais && dons.Count == 2 && dons.All(d => t.Connait(d) && t.Soupconne(d)), $"{ail.Count} cachées, puis {string.Join(", ", dons.Select(d => d.DisplayName))}");
            string avant = b.Blueprint.ToJson(); b.PlacePart(Slots.Corps, "crocodile_corps"); V("pièce inconnue refusée", b.Blueprint.ToJson() == avant);
            int r0 = L.Reste(b.Blueprint); b.RemovePart(Slots.Queue); int r1 = L.Reste(b.Blueprint); b.PlacePart(Slots.Queue, "poney_queue"); V("retirer rend l’ADN", r1 > r0 && L.Reste(b.Blueprint) == r0, $"{r0} -> {r1} -> {L.Reste(b.Blueprint)}");
            for (int i = 0; i < 30; i++) b.AddDetail("acc_plaque"); V("budget jamais dépassé", L.Reste(b.Blueprint) >= 0 && b.Blueprint.DetailCount > 3, $"{b.Blueprint.DetailCount} détails, reste {L.Reste(b.Blueprint)}");
            b.SelectSlot(Slots.Corps); b.SetScale(1.4f); V("agrandir coûte", L.Reste(b.Blueprint) >= 0, $"échelle {b.Blueprint.ScaleOf(Slots.Corps):0.00}");
            foreach (var a in PartRegistry.Animals.Where(a => Lignee.Fonde(a) && PartRegistry.Get(a + "_corps") != null).ToList()) { b.LoadPure(a); V($"naître {a}", b.Blueprint.IsPlayable && L.Permet(b.Blueprint) && b.Blueprint.Def(Slots.Corps)?.Animal == a, $"{Lignee.Valeur(b.Blueprint)} ADN, {b.Blueprint.Parts.Count} pièces"); }
            b.LoadPure("crocodile"); b.Rename("Vasard"); b.SelectSlot(Slots.Arriere); await Vue(b, "naissance", 16); b.ChoisitMonde(); await Suite(arbre); return;
        }
        if (_phase == 3)
        {
            _phase = 4; V("retour à l’atelier avec sa créature", b.Blueprint.Name == "Vasard" && L.F.Generation == 1, $"génération {L.F.Generation}, reste {L.Reste(b.Blueprint)}");
            var neuve = PartRegistry.All.FirstOrDefault(d => L.F.Apprises.Contains(d.Id)); string slot = Slots.Natural(neuve.Type); int n0 = b.Blueprint.Parts.Values.Count(e => e.Id == neuve.Id);
            if (Slots.IsDetail(slot)) b.AddDetail(neuve.Id); else b.PlacePart(slot, neuve.Id);
            V("pièce apprise posée", b.Blueprint.Parts.Values.Count(e => e.Id == neuve.Id) > n0, neuve.DisplayName); b.SelectSlot(Slots.Corps); await Vue(b, "evolution", 16); b.ChoisitMonde(); await Suite(arbre);
        }
    }

    static void Prix()
    {
        foreach (var g in PartRegistry.All.Where(d => d.Model != null).GroupBy(d => d.Animal)) GD.Print($"[prix] {g.Key,-12} {g.Sum(Lignee.Prix),4}  {string.Join("  ", g.OrderByDescending(Lignee.Prix).Take(6).Select(d => $"{d.Id.Replace(g.Key + "_", "")} {Lignee.Prix(d)}"))}");
    }

    /// <summary>L'ADN gardé fortifie, jusqu'à un plafond ; et même la bête la mieux bâtie du dernier âge reste mortelle face au grand prédateur et aux chasseurs du pays.</summary>
    static void Force(Monde m, Lignee L)
    {
        var s = m.Survie; var b = Session.Current; int adn = L.F.Adn; void Vie(int libre) { L.F.Adn = Lignee.Valeur(b) + libre; s.Fortifie(); } Vie(0); float r0 = L.Renfort(b), r100 = 0, r9 = 0; Vie(100); r100 = L.Renfort(b); Vie(9000); r9 = L.Renfort(b);
        Rythme.AdnFortifie = false; float coupe = L.Renfort(b); Rythme.AdnFortifie = true; L.F.Adn = adn; s.Fortifie(); V("l'ADN gardé fortifie, sans excès", r0 == 0 && Mathf.IsEqualApprox(r100, Rythme.RenfortPar100) && Mathf.IsEqualApprox(r9, Rythme.RenfortMax) && coupe == 0, $"0 libre : {r0:0.00}, 100 : {r100:0.00}, 9000 : {r9:0.00}, réglage coupé : {coupe:0.00} ; à l'écran « {L.DitRenfort(b)} »");
        var (fort, _, _, _) = Dev.Etal.Achete(L, b); bool ok = true;
        foreach (var (nom, c) in new[] { ("la sienne", b), ("la même au mieux de l'atelier", fort) })
        {
            var st = CreatureStats.Compute(c); foreach (float k in new[] { L.Vigueur, L.Vigueur + L.Renfort(c) })
            {
                float vie = Combat.Vie(st) * k, degats = Combat.Degats(c, st) * k; var q = m.Sauvages.Maitre; var chasseurs = m.Sauvages.Especes.Where(e => e.Chasse && !e.Unique && e.Regime == Regime.Carnivore).OrderByDescending(e => e.Vie * e.Degats).ToList(); var pire = chasseurs.First();
                int tue = Mathf.CeilToInt(q.E.Vie / degats), meurt = Mathf.CeilToInt(1f / 0.315f), t1 = Mathf.CeilToInt(pire.Vie / degats), m1 = Mathf.CeilToInt(vie / pire.Degats); GD.Print($"[lignee]       {nom}, vigueur {k:0.00} : vie {vie:0}, dégâts {degats:0} ; {q.E.Nom} ({q.E.Vie:0} de vie) tombe en {tue} coups et tue en {meurt} ; {pire.Nom} ({pire.Vie:0} de vie, {pire.Degats:0} de dégâts, en meute de {pire.Max}) tombe en {t1} et tue en {m1}");
                if (k > L.Vigueur) ok &= tue > meurt * 2 && m1 < 40;
            }
        }
        V("nul n'est invincible au dernier âge", ok, "");
    }

    static Vector3 _chez;   // où elle a changé de corps

    static async Task Suite(SceneTree arbre)
    {
        Monde m = null; for (int i = 0; i < 900; i++) { await arbre.ToSignal(arbre, SceneTree.SignalName.ProcessFrame); m = arbre.CurrentScene as Monde; if (m?.Aventure != null) break; }
        if (m?.Aventure == null) { V("entrée dans le monde", false); arbre.Quit(1); return; }
        await Images(m, 30); var a = m.Aventure; var L = a.L; var j = m.Joueur; var s = m.Survie; s.Insensible = true; m.Sauvages.Presse = true; m.Exploration.Carnet.Lieux.Clear();
        if (_phase == 2)
        {
            _phase = 3; int im = 0; var mt = System.Diagnostics.Stopwatch.StartNew(); for (; im < 240 && a.Foyer.Membres.Count == 0; im++) await Images(m, 1);
            V("nid et famille", a.Distance < 14f && a.Foyer.Membres.Count > 0, $"à {a.Distance:0.0} m, {a.Foyer.Membres.Count} des siens après {im + 30} images et {mt.Elapsed.TotalSeconds:0.0} s de machine ; {m.Sauvages.Attente(a.Foyer)}");
            await Images(m, 60); await Vue(m, "nid", 5); int d0 = L.Adn; m.Survie.Appelle(); await Images(m, 5); V("les siens suivent", m.Sauvages.Betes.Any(b => b.Allie && b.E == a.Foyer.E) && L.Adn == d0, $"ADN {d0} -> {L.Adn}, siens {string.Join(", ", a.Foyer.Membres.Select(q => $"{q.Etat} à {q.Pos.DistanceTo(j.GlobalPosition):0} m"))}, « {m.Hud.DerniereNote} »");
            // Un lieu, une victoire, une alliance.
            var l = m.Globe.P.Lieux.First(); m.Globe.Rejoint(l.Dir); j.Place(m.Globe.Coeur(l), 0); await Images(m, 40); V("lieu payé", L.Adn >= d0 + 20 && L.F.Apprises.Count >= 1, $"{d0} -> {L.Adn}, {string.Join(" ", L.F.Apprises)}"); d0 = L.Adn;
            var nid = m.Sauvages.Nids.First(n => n != a.Foyer && n.E.Plan.Parts.Values.Any(e => !L.Connait(PartRegistry.Get(e.Id)))); m.Globe.Rejoint(nid.Dir); j.Place(Vector3.Zero, 0); var b0 = m.Sauvages.Nait(nid, new Vector3(3, 0, 0)); int su = L.F.Apprises.Count;
            m.Sauvages.Blesse(b0, 9999, null); await Images(m, 3); await Vue(m, "victoire", 4); V("victoire payée et instructive", L.Adn > d0 && L.F.Apprises.Count > su, $"+{L.Adn - d0} ADN, « {m.Hud.DerniereNote} »"); d0 = L.Adn;
            var ami = m.Sauvages.Nids.First(n => n != a.Foyer && n.E != nid.E); m.Globe.Rejoint(ami.Dir); j.Place(Vector3.Zero, 0); var b1 = m.Sauvages.Nait(ami, new Vector3(4, 0, 0)); m.Sauvages.Liens[ami.E.Id] = 0.95f;
            // La bête reste près de nous, calme : on juge la récompense, pas la patience.
            for (int i = 0; i < 400 && L.F.Alliees.Count == 0; i++) { if (b1.Etat != Etat.Repos) { b1.Etat = Etat.Repos; b1.T = 3; } if (b1.Pos.DistanceTo(j.GlobalPosition) > 3f) b1.Pos = j.GlobalPosition + new Vector3(2, 0, 0); m.Survie.Appelle(); await Images(m, 1); }
            V("alliance payée", L.F.Alliees.Count == 1 && L.Adn >= d0 + 25, $"+{L.Adn - d0} ADN"); int age = L.Age; L.Gagne(400); await Images(m, 2);
            // Loin du nid, N indique le chemin ; mourir coûte.
            m.Globe.Rejoint((l.Dir + Planete.Base(l.Dir).X * (l.Emprise + 30f) / m.Globe.P.Rayon).Normalized()); j.Place(Vector3.Zero, 0); await Images(m, 20); a.Nid(); V("le nid se retrouve", m.Hud.DerniereNote.StartsWith("Ton nid est"), m.Hud.DerniereNote);
            // La règle : une part de l'ADN non dépensé, plafonnée (Core/Rythme.cs). On se place assez loin du dernier seuil pour que ce prix tienne en entier.
            int Prix(int reste) => Mathf.Min(Mathf.FloorToInt(reste * Rythme.MortPart), Rythme.MortMax);
            while (L.Adn - Lignee.Seuils[L.Age] < Prix(L.Reste(Session.Current)) + 10) L.Gagne(5); int ageMort = L.Age;
            int r = L.Reste(Session.Current); s.Insensible = false; s.Blesse(99999, (Sauvage)null); await Images(m, 3); V("mourir coûte", s.Mort && L.Reste(Session.Current) is var rr && rr >= r - Prix(r) && rr <= r - Prix(r) + Rythme.Gain(Rythme.Terre, L.Age) && L.Age == ageMort, $"{r} -> {L.Reste(Session.Current)}, prix = {Prix(r)}");
            // L'autre moitié de la règle : à peine passé un âge, la mort ne le reprend pas.
            { int garde = L.F.Adn, morts = L.F.Morts; L.F.Adn = Lignee.Seuils[ageMort] + 3; int perte = L.Meurt(Session.Current); V("mourir ne reprend pas un âge", L.Reste(Session.Current) + perte >= 20 && perte == 3 && L.Age == ageMort, $"perte {perte}, âge {L.Age}, reste {L.Reste(Session.Current)}"); L.F.Adn = garde; L.F.Morts = morts; } m.Hud.Emet(); await Images(m, 10); s.Insensible = true;
            V("renaître au nid", !s.Mort && a.Distance < 14f, $"à {a.Distance:0.0} m"); 
            // Chez des alliés aussi, la lignée change de corps : tant que le lien est plein, qu'il y reste quelqu'un, et que l'interrupteur le permet.
            m.Globe.Rejoint(ami.Dir); j.Place(new Vector3(2, 0, 0), 0); await Images(m, 20); bool plein = a.AuNid && a.Proche.E == ami.E && a.Distance > Aventure.Pres; string dit = m.Hud.DerniereNote; var liens = m.Sauvages.Liens;
            Rythme.EvolueChezAllies = false; bool coupe = a.AuNid; Rythme.EvolueChezAllies = true; liens[ami.E.Id] = 0.8f; bool tiede = a.AuNid; liens[ami.E.Id] = 1f; int morts0 = a.Proche.Morts; var hote = a.Proche; hote.Morts = hote.Effectif; bool vide = a.AuNid && a.Proche == hote; hote.Morts = morts0;
            V("le nid d'alliés accueille", plein && !coupe && !tiede && !vide && dit.Contains("leur nid"), $"{ami.E.Nom}, à {a.DistanceNid:0.0} m ; réglage coupé {coupe}, lien entamé {tiede}, nid vide {vide} ; « {dit} »");
            await Vue(m, "nid-allie", 5); int adn = L.Adn; _chez = m.Globe.Ici(j.GlobalPosition); a.Nid();
            var retrouvee = Lignee.Toutes().FirstOrDefault(); V("partie retrouvée au titre", retrouvee?.Planete.Cle == _p.Cle && retrouvee.Creature?.Name == "Vasard", retrouvee?.Planete.Nom);
            var relu = Lignee.Ouvre(_p); V("partie sauvegardée", relu.Adn == adn && relu.F.Alliees.Count == 1 && relu.F.Lieux.Count >= 1 && relu.F.Liens.Count >= 1, $"{relu.Adn} ADN, âge {relu.NomAge}"); return;
        }
        V("elle rouvre les yeux chez ses alliés", m.Globe.Ici(j.GlobalPosition).DistanceTo(_chez) * m.Globe.P.Rayon < 12f && a.AuNid && a.Distance > Aventure.Pres && L.Retour == null, $"à {m.Globe.Ici(j.GlobalPosition).DistanceTo(_chez) * m.Globe.P.Rayon:0.0} m de là, « {m.Hud.DerniereNote} »");
        V("nouvelle génération", L.F.Generation == 2 && L.Age >= 2 && m.Sauvages.MaxAllies == L.MaxAllies, $"génération {L.F.Generation}, {L.NomAge}, vigueur {L.Vigueur:0.00}, vie {s.VieMax:0}");
        L.Gagne(2000); j.Place(m.Sauvages.Place(a.Foyer), 0); m.Sauvages.Blesse(m.Sauvages.Nait(m.Sauvages.Nids.First(n => n != a.Foyer), new Vector3(3, 0, 0)), 9999, null); await Images(m, 3); await Images(m, 60); await Vue(m, "eveil", 4); V("fin de phase", L.F.Finie && L.Prochain == 0, L.NomAge);
        Force(m, L);
        m.Globe.Rejoint(_chez); j.Place(Vector3.Zero, 0); await Images(m, 5); s.Insensible = false; s.Blesse(99999, (Sauvage)null); await Images(m, 3); m.Hud.Emet(); await Images(m, 10); V("morte chez ses alliés, elle renaît chez elle", !s.Mort && a.Distance < 14f, $"à {a.Distance:0.0} m du nid d'origine");
        GD.Print($"[lignee] terminé, {_mal} échec(s)"); arbre.Quit(_mal == 0 ? 0 : 1);
    }
}
