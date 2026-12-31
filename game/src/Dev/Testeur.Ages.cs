using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// La suite de la partie, pour en mesurer le rythme : « --ages=60 » prolonge le jeu après la première évolution, jusqu'au
/// dernier âge ou au bout de ce temps (minutes de jeu). Le relevé donne la durée de chaque âge et les temps morts : plus de trois
/// minutes sans un lieu, une terre, une bête, une pièce, une alliance, un âge ni un événement annoncé.
/// À part, ce que VIT la joueuse ou le joueur (« vécu ») : toute découverte, une victoire, une trouvaille au bord du chemin, une apparition, une fuite sans cause,
/// une bête qui l'attaque à moins de 14 m. Repas, eau et gains d'ADN seuls n'y comptent pas. « vécu large » y ajoute une bête qui le fuit, le menace ou le piste à moins de 25 m.
/// « --sixieme » continue après le dernier seuil, jusqu'au bout du temps donné.
/// « --depuis=4 » commence au seuil de cet âge, avec le passé d'une lignée qui y serait arrivée en jouant : les lieux proches du
/// nid déjà vus, les voisins déjà alliés, des pièces apprises et un corps où l'ADN est dépensé. « --un-age » s'arrête au changement d'âge.
/// </summary>
public partial class Testeur
{
    const float TempsMort = 180;
    int _depuis; bool _unAge, _sixieme; int _adnVu, _gagne, _perdu; readonly Dictionary<string, int> _causes = new(); float _ages, _tNeuf = -1; int _ageVu; string _fait = "", _bandeau = "", _neufAvant = "arrivée"; readonly List<string> _duree = new(), _creux = new(); readonly Dictionary<string, int> _neufs = new(); readonly int[] _compte = new int[6]; float _tAge, _pireCreux;

    /// <summary>Appelé à chaque pas de jeu : note ce qui est nouveau, et depuis quand rien ne l'était.</summary>
    void Releve()
    {
        if (_tNeuf < 0 || _i % 15 != 0 || M?.Aventure?.L is not { } l) return;
        if (M.Vestiges is { } ve && ve != _vestiges) { _vestiges = ve; ve.Vecu += q => { Suit($"  {q} : « {M?.Hud.DerniereNote} »"); Vit(q); }; }
        if (_vestiges != null && _vestiges.Poses.Count != _poses) { if (_vestiges.Poses.Count > _poses && _vestiges.Poses[^1] is { Vu: false } q) Suit($"  posé au bord du chemin : {q.G}, à {q.Dir.DistanceTo(M.Globe.Ici(M.Joueur.GlobalPosition)) * M.Globe.P.Rayon:0} m"); _poses = _vestiges.Poses.Count; }
        if (M.Sauvages is { } sa && M.Survie?.Mort != true) foreach (var b in sa.Betes) if (b.Joueur && b.Vivante && b.Pos.DistanceTo(M.Joueur.GlobalPosition) is var db && db < 25f) { if (b.Etat == Etat.Attaque && db < 14f) Vit("danger"); else if (b.Etat is Etat.Fuit or Etat.Menace or Etat.Traque) Vit("réaction", true); }
        var f = l.F; int[] c = { f.Lieux.Count, f.Regions.Count, f.Especes.Count, f.Apprises.Count, f.Alliees.Count, l.Age }; string[] nom = { "lieu", "terre", "bête goûtée", "pièce apprise", "alliance", "âge" };
        int adn = l.Adn - _adnVu; if (adn > 0) _gagne += adn; else _perdu -= adn; _adnVu = l.Adn;
        for (int i = 0; i < 6; i++) if (c[i] != _compte[i]) { if (c[i] > _compte[i]) Neuf(nom[i]); _compte[i] = c[i]; }
        if (f.Victoires != _victoires) { _victoires = f.Victoires; Plein(); Vit("victoire"); }
        if (M.Hud.Bandeau != _bandeau) { _bandeau = M.Hud.Bandeau; Neuf("événement"); }
        if (l.Age != _ageVu) { _duree.Add($"âge {_ageVu + 1} : {(Seconde - _tAge) / 60:0.0} min"); Dit($"ÂGE {l.Age + 1}, « {l.NomAge} », {l.Adn} ADN"); _ageVu = l.Age; _tAge = Seconde; }
    }

    /// <summary>Le vide compté autrement : une victoire, même sur une espèce connue, le rompt aussi.</summary>
    void Plein() { float d = Seconde - _tPlein; if (_tPlein > 0) { if (d > TempsMort) _vides++; _pireVide = Mathf.Max(_pireVide, d); } _tPlein = Seconde; }
    float _tPlein, _pireVide; int _vides, _victoires;

    /// <summary>Le vécu : strict (0) et large (1). Un même danger qui dure compte une fois par demi-minute.</summary>
    void Vit(string quoi, bool large = false)
    {
        for (int k = large ? 1 : 0; k < 2; k++)
        {
            float d = Seconde - _tVit[k]; if (d > TempsMort) { _videsVit[k]++; if (k == 0) { _creuxVit.Add($"{(int)(_tVit[0] / 60)}:{(int)_tVit[0] % 60:00} à {Horloge}, {d / 60:0.0} min (âge {_ageVu + 1}, occupé à : {_fait}), entre « {_vitAvant} » et « {quoi} »"); Dit("VIDE VÉCU " + _creuxVit[^1]); } }
            _pireVit[k] = Mathf.Max(_pireVit[k], d); _tVit[k] = Seconde;
        }
        if (!large) _vitAvant = quoi; if (Seconde - _vuA.GetValueOrDefault(quoi, -99) > 30) { _vecus[quoi] = _vecus.GetValueOrDefault(quoi) + 1; } _vuA[quoi] = Seconde;
    }
    readonly float[] _tVit = new float[2], _pireVit = new float[2]; readonly int[] _videsVit = new int[2]; readonly List<string> _creuxVit = new(); string _vitAvant = "arrivée"; readonly Dictionary<string, int> _vecus = new(); readonly Dictionary<string, float> _vuA = new(); Vestiges _vestiges; int _poses;

    void Neuf(string quoi)
    {
        Plein(); if (quoi != "fin du relevé") Vit("découverte"); else { Vit(quoi, true); if (Seconde - _tVit[0] > TempsMort) Vit(quoi); }
        float d = Seconde - _tNeuf; if (d > TempsMort) { _creux.Add($"{(int)(_tNeuf / 60)}:{(int)_tNeuf % 60:00} à {Horloge}, {d / 60:0.0} min (âge {_ageVu + 1}, occupé à : {_fait}), entre « {_neufAvant} » et « {quoi} »"); Dit("TEMPS MORT " + _creux[^1]); }
        _pireCreux = Mathf.Max(_pireCreux, d); _tNeuf = Seconde; _neufAvant = quoi; _neufs[quoi] = _neufs.GetValueOrDefault(quoi) + 1;
    }

    async Task Prospère()
    {
        var F = M.Aventure.L.F; _compte[0] = F.Lieux.Count; _compte[1] = F.Regions.Count; _compte[2] = F.Especes.Count; _compte[3] = F.Apprises.Count; _compte[4] = F.Alliees.Count; _compte[5] = _ageVu = M.Aventure.L.Age; _victoires = F.Victoires; _tPlein = _tVit[0] = _tVit[1] = Seconde; _bandeau = M.Hud.Bandeau; _tAge = _tNeuf = Seconde; _souple = true; _adnVu = M.Aventure.L.Adn; int ageDebut = _ageVu; float debut = Seconde;
        float fin = Seconde + _ages * 60; float sansEau = 0; int tour = 0, evolue = _ageVu, morts = F.Morts, renonce = F.Apprises.Count + 6; var parts = new Dictionary<string, float>(); Dit($"— la suite : {M.Aventure.L.Adn} ADN, âge {_ageVu + 1} —");
        async Task Fait(string quoi, Func<Task> f) { float t = Seconde; int adn = M.Aventure.L.Adn; _fait = quoi; await f(); parts[quoi] = parts.GetValueOrDefault(quoi) + Seconde - t; if (M != null) Suit($"  {quoi} : {Seconde - t:0} s, {M.Aventure.L.Adn - adn:+0;-0;0} ADN"); }
        while (Seconde < fin && (_sixieme || M.Aventure.L.Age < Lignee.Seuils.Length - 1) && !(_unAge && M.Aventure.L.Age > ageDebut))
        {
            if (Mort) { Dit($"morte : {M.Survie.CauseMort}"); string de = M.Survie.CauseMort.Contains(" de ") ? M.Survie.CauseMort.TrimEnd('.') : "abattue ou autre"; _causes[de] = _causes.GetValueOrDefault(de) + 1; await Renaît("mort en chemin"); if (!Mort && M.Aventure.Distance < 20 && M.Aventure.L.Reste(Core.Session.Current) >= 40) { evolue = M.Aventure.L.Age; await Fait("évoluer", Évolue); } continue; }   // au nid, l'ADN qui dort se dépense : la mort n'en prend que ce qui reste
            var s = M.Survie; await Images(1);
            if (Assoiffee && !Pourvue && Seconde > sansEau) await Fait("boire", async () => { if (!await Boit()) sansEau = Seconde + 45; });
            else if (s.Faim < s.FaimMax * 0.5f && !Pourvue) await Fait("manger", async () => await Mange(120));
            else if ((M.Aventure.L.Age > evolue || M.Aventure.L.F.Apprises.Count >= renonce) && M.Aventure.DistanceNid < 400 && (M.Aventure.DistanceNid < 150 || Meilleure(M.Aventure.L, Session.Current, _vol) != null)) { evolue = M.Aventure.L.Age; int libre = M.Aventure.L.Reste(Session.Current); await Fait("évoluer", Évolue); if (M != null) renonce = M.Aventure.L.F.Apprises.Count + 6; Suit($"  au nid : {libre} ADN libres, puis {M?.Aventure.L.Reste(Session.Current)}"); }   // de nouvelles formes apprises : on rentre les prendre, pas seulement au changement d'âge
            else if (await Conseillee(Fait)) { }
            else switch (tour++ % 5) { case 0: case 2: case 4: await Fait("chercher un lieu", Découverte); break; case 1: await Fait("s'allier", Alliance); break; default: await Fait("combattre", Combat); break; }
        }
        Neuf("fin du relevé"); _tNeuf = -1; var l = M.Aventure.L; _duree.Add($"âge {_ageVu + 1} : {(Seconde - _tAge) / 60:0.0} min{(l.Age < Lignee.Seuils.Length - 1 ? " et plus" : "")}");
        GD.Print($"[rythme] {_milieu} : âge {l.Age + 1}, {l.Adn} ADN à {Horloge}, {l.F.Morts - morts} mort(s) depuis la première évolution"); GD.Print("[rythme] durées : " + string.Join(", ", _duree)); GD.Print("[rythme] nouveautés : " + string.Join(", ", _neufs.Select(k => $"{k.Value} {k.Key}")));
        GD.Print($"[rythme] ADN : +{_gagne} gagnés ({_gagne / Mathf.Max(1, (Seconde - debut) / 60):0.0} par minute), -{_perdu} perdus en {l.F.Morts - morts} mort(s){(_causes.Count > 0 ? " : " + string.Join(", ", _causes.Select(k => $"{k.Value} {k.Key}")) : "")}");
        GD.Print("[rythme] temps passé : " + string.Join(", ", parts.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value / 60:0.0} min"))); GD.Print($"[rythme] {_creux.Count} temps mort(s) de plus de 3 min, le pire {_pireCreux / 60:0.0} min ; en comptant les victoires : {_vides}, le pire {_pireVide / 60:0.0} min"); foreach (var c in _creux) GD.Print("[rythme]   " + c);
        GD.Print($"[rythme] vécu : {_videsVit[0]} vide(s) de plus de 3 min, le pire {_pireVit[0] / 60:0.0} min ; vécu large : {_videsVit[1]}, le pire {_pireVit[1] / 60:0.0} min ; {string.Join(", ", _vecus.OrderByDescending(k => k.Value).Select(k => $"{k.Value} {k.Key}"))} ; {M.Vestiges?.Poses.Count} posé(s), {M.Vestiges?.Poses.Count(q => q.Vu)} trouvé(s)"); foreach (var c in _creuxVit) GD.Print("[rythme]   vécu : " + c);
        GD.Print($"[rythme] lieux connus {l.F.Lieux.Count} sur {M.Globe.P.Lieux.Count}, terres {l.F.Regions.Count} sur {M.Globe.P.Regions.Count}, alliances {l.F.Alliees.Count}, pièces {l.F.Apprises.Count}"); _souple = false;
    }
    bool _souple;

    /// <summary>Le conseil l'envoie quelque part et ne lui dit ni de boire ni de manger d'abord : elle y va, comme un joueur qui s'y fie.</summary>
    bool Pourvue => M.Aventure?.Guide is { Cap.Loin: false, Prete: true } && M.Survie.Soif > M.Survie.SoifMax * 0.3f && M.Survie.Faim > M.Survie.FaimMax * 0.3f && !Alteree && !Affamee;
    int _caps; (Envie, int) _capAvant;
    /// <summary>Un joueur qui suit le conseil : il va où il l'envoie, boit et mange avant de partir s'il le dit. Faux : le conseil ne propose rien, ou rien qui marche.</summary>
    async Task<bool> Conseillee(Func<string, Func<Task>, Task> fait)
    {
        var guide = M.Aventure.Guide; await Attend(() => Mort || guide.Cap != null, 3); if (Mort) return true; if (guide.Cap is not { } c) return false;
        if (c.Cle != _capAvant) { _capAvant = c.Cle; _caps = 0; Dit($"conseil ({guide.Duree:0} ms) : « {guide.Conseil} » ; {c.Genre} {c.L?.Nom ?? c.N.E.Nom}, {c.C.Long:0} m, gourde {c.Soif[0]:P0}, au pire {c.Soif.Max():P0}, puis {c.SoifApres:P0}, faim {c.Faim.Max():P0}{(c.Loin ? ", LOIN" : "")}"); } else if (_caps++ > 2) return false;
        if (!guide.Prete || c.Loin) { if (guide.ABoire || c.Loin) await fait("boire", async () => await Boit()); if (!Mort && M.Survie.Faim < M.Survie.FaimMax * 0.85f && (guide.AManger || c.Loin)) await fait("manger", async () => await Mange(90)); if (Mort) return true; await Images(45); if (guide.Cap?.Cle != c.Cle) return true; c = guide.Cap; if (guide.Prete) _caps = 0; }
        switch (c.Genre) { case Envie.Lieu: await fait("chercher un lieu", () => Découverte(c)); break; case Envie.Alliance: await fait("s'allier", () => Alliance(c)); break; default: await fait("combattre", () => Combat(c)); break; }
        return true;
    }

    /// <summary>Le passé d'une lignée qui aurait atteint cet âge : quatre lieux, une alliance et deux espèces goûtées par âge vécu, l'ADN dépensé.</summary>
    async Task Vieillit(int age)
    {
        var l = M.Aventure.L; var f = l.F; var g = M.Globe; int n = Mathf.Clamp(age, 2, Lignee.Seuils.Length) - 1; bool mer = M.Joueur.Aquatique, vol = M.Joueur.Aisance >= 1f; string animal = f.Origine; int avant = f.Adn;
        f.Adn = Lignee.Seuils[n]; f.Generation = n + 1; f.Bu = true; f.Repas = 12 * n; f.Victoires = n;
        foreach (var x in g.P.Lieux.Where(x => x.Marin == mer && x.Fond == null).OrderBy(x => mer ? Nage().Jusqu(x.Dir) : x.Dir.DistanceTo(g.Arrivee) * g.P.Rayon).Take(4 * n)) { M.Aventure.Lieux.Add(x.Id); f.Lieux.Add(x.Id); M.Exploration.Carnet.Lieux.Add(x.Id); l.Revele(x.Graine); }
        var voisins = M.Sauvages.Nids.Where(x => x != M.Aventure.Foyer && (x.E.Stats.Aisance >= 1f || g.P.Altitude(x.Dir) < 0 == mer)).OrderBy(x => x.Dir.DistanceTo(g.Arrivee)).Select(x => x.E).DistinctBy(e => e.Id).ToList();
        foreach (var e in voisins.Where(e => e.Humeur != Humeur.Predatrice).Take(n)) { f.Alliees.Add(e.Id); M.Sauvages.Liens[e.Id] = 1f; l.Apprend(e.Plan, 1); } foreach (var e in voisins.Take(2 * n)) { f.Especes.Add(e.Id); l.Apprend(e.Plan, 1); }
        // Le corps : l'animal d'origine complet, puis les meilleures pièces connues tant qu'il reste de l'ADN.
        var b = CreatureBlueprint.Pure(animal); if (!l.Permet(b)) b = Session.Current.Clone(); var achats = new List<string>(); while (Meilleure(l, b, vol, l.Adn / 6) is { } a) { b = a.b; achats.Add(a.quoi); if (achats.Count > 12) break; }
        b.Name = Session.Current.Name; b.Peinture = Session.Current.Peinture; Exige("la lignée vieillie est jouable", b.IsPlayable && l.Permet(b)); f.Creature = b.ToJson(); Session.Current = b; l.Enregistre(); Dit($"— lignée vieillie : âge {l.Age + 1}, {avant} puis {l.Adn} ADN dont {l.Reste(b)} libres, {f.Lieux.Count} lieux vus, {f.Alliees.Count} alliées, {f.Apprises.Count} pièces apprises ; corps : {animal}{(achats.Count > 0 ? ", " + string.Join(", ", achats) : "")} —");
        GetTree().ChangeSceneToFile("res://scenes/World.tscn"); await Images(3); await Arrive(); _vol = M.Joueur.Aisance >= 1f; if (M.Joueur.Aquatique != mer || _vol != vol) Dit("ATTENTION : le corps vieilli n'a plus le même milieu");
        Dit($"{(M.Joueur.Aquatique ? "marine" : _vol ? "volante" : "terrestre")}, mange {Regime(M.Joueur.Bete.Stats.Diet)}, vie {M.Survie.VieMax:0}, dégâts {M.Survie.Degats:0}, soif {M.Survie.SoifMax:0}, endurance {M.Survie.EnduranceMax:0}, course {M.Joueur.Course:0.0} m/s");
    }

    /// <summary>L'atelier garde à la nouvelle pièce la carrure de l'ancienne : un peu plus grosse que prévu, laisse-t-elle encore voler ?</summary>
    static bool Leve(CreatureBlueprint b, string slot) { var c = b.Clone(); c.Parts[slot].Scale *= 1.2f; return CreatureStats.Compute(c).Aisance >= 1.03f; }

    static readonly string[] Achetables = { Slots.Corps, Slots.Tete, Slots.Bouche, Slots.Cou, Slots.Avant, Slots.Arriere, Slots.PiedAvant, Slots.PiedArriere, Slots.Queue, Slots.Dos };
    /// <summary>La pièce connue qui rend la bête la plus forte sans lui ôter ni régime, ni vol, ni eau ; on garde « reserve » d'ADN. Les membres gardent leur genre : une patte reste une patte.</summary>
    static (CreatureBlueprint b, string slot, PartDef d, string quoi)? Meilleure(Lignee l, CreatureBlueprint b, bool vol, int reserve = 0)
    {
        float Force(CreatureStats s, CreatureBlueprint p) => World.Combat.Vie(s) * World.Combat.Degats(p, s) * (1 + 0.06f * s[StatKeys.Vitesse]) * (1 + 0.03f * s[StatKeys.Endurance]) * (1 + 0.02f * s[StatKeys.ReserveEau]) * s.LoadFactor;
        var s0 = CreatureStats.Compute(b); float f0 = Force(s0, b), mieux = 1.02f; int reste = l.Reste(b); (CreatureBlueprint, string, PartDef, string)? r = null;
        foreach (var slot in Achetables)
        {
            if (b.Def(slot) is not { } d0) continue; bool pale = d0.Capabilities.Any(c => c is "vol" or "nage" or "fond" or "branchies");
            foreach (var d in PartRegistry.All.Where(d => d.Accepts(slot) && d.Model != null && d != d0 && d.Type == d0.Type && l.Connait(d)))
            {
                if ((Slots.IsLeg(slot) || Slots.IsFoot(slot) || pale) && d.Category != d0.Category) continue; if (d0.Capabilities.Except(d.Capabilities).Any() && (pale || slot != Slots.Queue)) continue;
                var c = b.Clone(); c.Parts[slot].Id = d.Id; c.Parts[slot].Scale = Mathf.Clamp(c.Parts[slot].Scale, d.MinScale, d.MaxScale); if (!c.IsPlayable || !l.Permet(c) || l.Reste(c) < reserve) continue;
                var s = CreatureStats.Compute(c); if (vol != s.Aisance >= 1f || vol && !Leve(c, slot) || !s.Diet.IsSupersetOf(s0.Diet)) continue; float f = Force(s, c) / f0; if (f <= mieux) continue; mieux = f; r = (c, slot, d, $"{d.DisplayName} ({reste - l.Reste(c)} ADN, ×{f:0.00})");
            }
        }
        return r;
    }

    /// <summary>À l'atelier, en suivant sa lignée : jusqu'à quatre pièces de plus, choisies et cliquées une à une.</summary>
    async Task Etoffe()
    {
        var b = Atelier; var l = Session.Lignee; var rates = new HashSet<string>();
        for (int n = 0; n < 4 && Meilleure(l, b.Blueprint, _vol) is { } a && !rates.Contains(a.slot + a.d.Id); n++)
        {
            await Choisit(a.slot); if (Slots.Base(b.Selected ?? "") == a.slot && await Vignette(a.d.Id) is { } r) { await Vers(r); await Images(3); await Clic(); await Images(6); }
            if (b.Blueprint.Def(a.slot) != a.d) rates.Add(a.slot + a.d.Id); else Suit($"  étoffe : {a.quoi}, reste {l.Reste(b.Blueprint)}");
        }
    }
}
