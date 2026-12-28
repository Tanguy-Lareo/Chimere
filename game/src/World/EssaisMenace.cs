using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>« --vie --volet=menace » : la touche X, ses effets sur chaque tempérament, son prix, et le lien d'une alliée.</summary>
static class EssaisMenace
{
    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images, Func<Func<Espece, bool>, float, Task<Nid>> chez)
    {
        var v = m.Sauvages; var j = m.Joueur; var s = m.Survie; var w = j.Bete.Walker; var g = m.Globe;
        async Task Repos() { j.Voulu = Vector3.Zero; j.Sprint = false; s.Endurance = s.EnduranceMax; await images(300); }
        void Pose(Sauvage b, float d) { b.Pos = j.GlobalPosition + j.Avant * d; b.Pos.Y = g.HeightAt(b.Pos.X, b.Pos.Z); b.Cap = j.Cap + Mathf.Pi; b.EnVol = false; b.Vie = b.E.Vie; b.Blase = b.Craint = 0; b.TBlesse = 99; b.Bete = null; b.Proie = null; b.Souffle = 1; }
        void Taille(float t) { foreach (var e in j.Bete.Blueprint.Parts) if (e.Key == Slots.Tete) e.Value.Scale = t; }

        // Prix et recharge.
        var troupeau = await chez(e => e.Humeur == Humeur.Craintive && e.Pays != Zone.Mer, 30f); s.Insensible = false; s.Endurance = s.EnduranceMax; float e0 = s.Endurance;
        bool un = s.Menace(); float cout = e0 - s.Endurance; bool deux = s.Menace(); float ouvert = 0; for (int i = 0; i < 40; i++) { await images(1); ouvert = Mathf.Max(ouvert, w.Garde); }
        await images(300); s.Endurance = s.EnduranceMax; bool trois = s.Menace(); await images(300); s.Endurance = 5; bool vide = s.Menace(); s.Insensible = true;
        controle("menacer : prix et recharge", un && !deux && trois && !vide && cout > 10 && ouvert > 0.9f && w.Garde < 0.1f, $"coût {cout:0} sur {s.EnduranceMax:0}, garde {ouvert:0.00}, montre {w.Parades}, effroi {s.Effroi:0.00}");
        if (troupeau != null && troupeau.Membres.FirstOrDefault(b => b.Vivante) is { } proie)
        {
            await Repos(); Pose(proie, 9f); proie.Etat = Etat.Mange; proie.T = 20; proie.Pense = 1f; await images(2); bool lancee = s.Menace(), fuit = false; for (int i = 0; i < 90; i++) { await images(1); fuit |= proie.Etat == Etat.Fuit; }
            controle("la craintive détale", fuit && s.DernierEffet.Fuient > 0, $"{proie.E.Nom}, {proie.Etat}, à {proie.Pos.DistanceTo(j.GlobalPosition):0} m ; menace lancée {lancee}, {s.DernierEffet} ; « {m.Hud.DerniereNote} »");
        }
        // Une territoriale : une grosse tête la fait reculer, une bête diminuée la fait riposter.
        var nid = await chez(e => e.Humeur is Humeur.Territoriale or Humeur.Fiere && e.Pays != Zone.Mer, 30f); var dur = nid?.Membres.FirstOrDefault(b => b.Vivante);
        if (dur != null)
        {
            async Task<(Emoi r, bool recule, bool riposte)> Essaie(float tete, float vie)
            {
                await Repos(); Taille(tete); s.Vie = s.VieMax * vie; foreach (var o in nid.Membres) if (o != dur) { o.Pos = dur.Pos + new Vector3(60, 0, 0); o.Etat = Etat.Repos; o.T = 9; }
                Pose(dur, 5.5f); dur.Joueur = true; dur.Etat = Etat.Menace; dur.T = 2.4f; s.Insensible = false; s.Menace(); bool re = false, ri = false; float d0 = dur.Pos.DistanceTo(j.GlobalPosition);
                for (int i = 0; i < 100; i++) { await images(1); if (i == 24) s.Insensible = true; re |= dur.Etat is Etat.Recule or Etat.Fuit; ri |= dur.Etat == Etat.Attaque || i > 25 && dur.Etat == Etat.Menace; }
                return (s.DernierEffet, re && dur.Pos.DistanceTo(j.GlobalPosition) > d0 + 0.4f, ri);
            }
            float sien = Intimidation.Effroi(dur.C, 1f); var fort = await Essaie(3f, 1f); float grand = s.Effroi; Taille(1f); float moyen = s.Effroi; Taille(0.4f); s.Vie = 1; float petit = s.Effroi;
            controle("la taille compte", grand > moyen * 1.3f && moyen > petit * 1.3f, $"tête à 300 % : {grand:0.00}, 100 % : {moyen:0.00}, 40 % et mourante : {petit:0.00}");
            var faible = await Essaie(0.4f, 0.02f); s.Vie = s.VieMax; Taille(1f);
            controle("la territoriale jauge", (grand > sien ? fort.recule : fort.recule || fort.riposte) && (petit < 0.5f * sien ? faible.riposte : true), $"{dur.E.Nom} (effroi {sien:0.00}) : face à {grand:0.00} recule {fort.recule}, face à {petit:0.00} riposte {faible.riposte}");
        }
        // Un prédateur en chasse : il s'arrête ; plusieurs essais pour voir le doute et l'abandon.
        var fauve = v.Especes.Where(e => e.Regime == Regime.Carnivore && e.Pays != Zone.Mer && e.Stats.Aisance < 1f).OrderBy(e => Mathf.Abs(Mathf.Log(e.Poids / j.Bete.Stats.Weight))).FirstOrDefault() ?? v.Especes.First(e => e.Regime == Regime.Carnivore);
        var repaire = new Nid { Id = 99999, Dir = g.Ici(j.GlobalPosition), E = fauve, Effectif = 0 }; var loup = v.Nait(repaire, j.GlobalPosition + j.Avant * 12f); int arrets = 0, lache = 0, revient = 0, brave = 0; Taille(1.6f);
        for (int k = 0; k < 6; k++)
        {
            await Repos(); Pose(loup, 9f); loup.Faim = 1; loup.Joueur = true; loup.Etat = Etat.Traque; loup.T = 16; await images(2); s.Menace(); bool arret = false; int i = 0;
            for (; i < 260; i++) { await images(1); if (loup.Etat == Etat.Recule) arret = true; if (arret && loup.Etat != Etat.Recule) break; }
            if (arret) arrets++; else if (s.DernierEffet.Ripostent > 0) brave++; if (loup.Etat == Etat.Rentre) lache++; else if (loup.Etat is Etat.Traque or Etat.Attaque) revient++;
        }
        controle("le prédateur hésite", arrets + brave >= 5 && (arrets == 0 || s.Effroi < 0.6f * Intimidation.Effroi(loup.C, 1) || s.Effroi < 1.4f * Intimidation.Effroi(loup.C, 1) || lache >= 1), $"{fauve.Nom} ({fauve.Poids:0} kg, effroi {Intimidation.Effroi(loup.C, 1):0.00}) contre {s.Effroi:0.00} : arrêté {arrets}/6, renonce {lache}, revient {revient}, brave {brave}");
        float bl = loup.Blase; Taille(1f); controle("l'habitude vient", bl > 0f, $"{bl:0.0}"); v.Enleve(loup);
        // Une alliée rudoyée.
        var ami = await chez(e => e.Humeur != Humeur.Predatrice && e.Pays != Zone.Mer, 11f); if (ami?.Membres.FirstOrDefault(b => b.Vivante) is not { } a) { controle("menacer une alliée", false, "aucune bête"); return; }
        foreach (var o in v.Betes.Where(o => o != a && o.Vivante)) { o.Pos = j.GlobalPosition + new Vector3(70, 0, 0); }
        v.Liens[a.E.Id] = 1f; a.Allie = true; int fois = 0; float l1 = 1;
        for (; fois < 5 && a.Allie; fois++) { await Repos(); foreach (var o in v.Betes.Where(o => o != a && o.Vivante)) o.Pos = j.GlobalPosition + new Vector3(70, 0, 0); Pose(a, 3f); a.Etat = Etat.Suit; await images(2); s.Menace(); await images(40); if (fois == 0) l1 = v.Lien(a.E); }
        controle("menacer une alliée", l1 < 0.9f && !a.Allie && v.Lien(a.E) < 0.5f, $"{a.E.Nom} : lien {l1:0.00} après une menace, {v.Lien(a.E):0.00} après {fois}, « {m.Hud.DerniereNote} »");
    }
}
