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
/// </summary>
public partial class Testeur
{
    const float TempsMort = 180;
    float _ages, _tNeuf = -1; int _ageVu; string _fait = "", _bandeau = "", _neufAvant = "arrivée"; readonly List<string> _duree = new(), _creux = new(); readonly Dictionary<string, int> _neufs = new(); readonly int[] _compte = new int[6]; float _tAge, _pireCreux;

    /// <summary>Appelé à chaque pas de jeu : note ce qui est nouveau, et depuis quand rien ne l'était.</summary>
    void Releve()
    {
        if (_tNeuf < 0 || _i % 15 != 0 || M?.Aventure?.L is not { } l) return;
        var f = l.F; int[] c = { f.Lieux.Count, f.Regions.Count, f.Especes.Count, f.Apprises.Count, f.Alliees.Count, l.Age }; string[] nom = { "lieu", "terre", "bête goûtée", "pièce apprise", "alliance", "âge" };
        for (int i = 0; i < 6; i++) if (c[i] != _compte[i]) { if (c[i] > _compte[i]) Neuf(nom[i]); _compte[i] = c[i]; }
        if (M.Hud.Bandeau != _bandeau) { _bandeau = M.Hud.Bandeau; Neuf("événement"); }
        if (l.Age != _ageVu) { _duree.Add($"âge {_ageVu + 1} : {(Seconde - _tAge) / 60:0.0} min"); Dit($"ÂGE {l.Age + 1}, « {l.NomAge} », {l.Adn} ADN"); _ageVu = l.Age; _tAge = Seconde; }
    }

    void Neuf(string quoi)
    {
        float d = Seconde - _tNeuf; if (d > TempsMort) { _creux.Add($"{(int)(_tNeuf / 60)}:{(int)_tNeuf % 60:00} à {Horloge}, {d / 60:0.0} min (âge {_ageVu + 1}, occupé à : {_fait}), entre « {_neufAvant} » et « {quoi} »"); Dit("TEMPS MORT " + _creux[^1]); }
        _pireCreux = Mathf.Max(_pireCreux, d); _tNeuf = Seconde; _neufAvant = quoi; _neufs[quoi] = _neufs.GetValueOrDefault(quoi) + 1;
    }

    async Task Prospère()
    {
        var F = M.Aventure.L.F; _compte[0] = F.Lieux.Count; _compte[1] = F.Regions.Count; _compte[2] = F.Especes.Count; _compte[3] = F.Apprises.Count; _compte[4] = F.Alliees.Count; _compte[5] = _ageVu = M.Aventure.L.Age; _bandeau = M.Hud.Bandeau; _tAge = _tNeuf = Seconde; _souple = true;
        float fin = Seconde + _ages * 60; float sansEau = 0; int tour = 0, evolue = _ageVu, morts = F.Morts; var parts = new Dictionary<string, float>(); Dit($"— la suite : {M.Aventure.L.Adn} ADN, âge {_ageVu + 1} —");
        async Task Fait(string quoi, Func<Task> f) { float t = Seconde; int adn = M.Aventure.L.Adn; _fait = quoi; await f(); parts[quoi] = parts.GetValueOrDefault(quoi) + Seconde - t; if (_trace && M != null) Dit($"  {quoi} : {Seconde - t:0} s, {M.Aventure.L.Adn - adn:+0;-0;0} ADN"); }
        while (Seconde < fin && M.Aventure.L.Age < Lignee.Seuils.Length - 1)
        {
            if (Mort) { Dit($"morte : {M.Survie.CauseMort}"); await Renaît("mort en chemin"); if (!Mort && M.Aventure.Distance < 20 && M.Aventure.L.Reste(Core.Session.Current) >= 40) { evolue = M.Aventure.L.Age; await Fait("évoluer", Évolue); } continue; }   // au nid, l'ADN qui dort se dépense : la mort n'en prend que ce qui reste
            var s = M.Survie; await Images(1);
            if (!M.Joueur.Aquatique && s.Soif < s.SoifMax * 0.45f && Seconde > sansEau) await Fait("boire", async () => { if (!await Boit()) sansEau = Seconde + 45; });
            else if (s.Faim < s.FaimMax * 0.5f) await Fait("manger", async () => await Mange(120));
            else if (M.Aventure.L.Age > evolue && M.Aventure.Distance < 700) { evolue = M.Aventure.L.Age; await Fait("évoluer", Évolue); }
            else switch (tour++ % 5) { case 0: case 2: case 4: await Fait("chercher un lieu", Découverte); break; case 1: await Fait("s'allier", Alliance); break; default: await Fait("combattre", Combat); break; }
        }
        Neuf("fin du relevé"); _tNeuf = -1; var l = M.Aventure.L; _duree.Add($"âge {_ageVu + 1} : {(Seconde - _tAge) / 60:0.0} min{(l.Age < Lignee.Seuils.Length - 1 ? " et plus" : "")}");
        GD.Print($"[rythme] {_milieu} : âge {l.Age + 1}, {l.Adn} ADN à {Horloge}, {l.F.Morts - morts} mort(s) depuis la première évolution"); GD.Print("[rythme] durées : " + string.Join(", ", _duree)); GD.Print("[rythme] nouveautés : " + string.Join(", ", _neufs.Select(k => $"{k.Value} {k.Key}")));
        GD.Print("[rythme] temps passé : " + string.Join(", ", parts.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value / 60:0.0} min"))); GD.Print($"[rythme] {_creux.Count} temps mort(s) de plus de 3 min, le pire {_pireCreux / 60:0.0} min"); foreach (var c in _creux) GD.Print("[rythme]   " + c); _souple = false;
    }
    bool _souple;
}
