using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>Ce qu'une menace a obtenu autour du joueur.</summary>
public class Emoi
{
    public int Fuient, Reculent, Ripostent, Renoncent;
    /// <summary>La bête la plus proche qui a réagi, et l'alliée que l'on a rudoyée.</summary>
    public Sauvage Devant, Amie;
    public int Total => Fuient + Reculent + Ripostent + Renoncent;
}

public partial class Sauvage
{
    /// <summary>Temps (s) pendant lequel elle évite le joueur, et habitude qu'elle a prise de ses menaces.</summary>
    public float Craint, Blase; public bool Renonce;
}

/// <summary>Rapport de force : ce qu'une bête inspire quand elle menace. Tout vient de ses pièces et de leur taille.</summary>
public static class Intimidation
{
    static readonly (Parade p, string slot, float poids)[] Effrayantes =
    {
        (Parade.Collerette, Slots.Oreilles, 0.35f), (Parade.Ailes, Slots.Dos, 0.25f), (Parade.Crocs, Slots.Bouche, 0.20f), (Parade.Cornes, Slots.Oreilles, 0.20f),
        (Parade.Tuiles, Slots.Dos, 0.16f), (Parade.Vessie, Slots.Dos, 0.22f), (Parade.Tentacules, Slots.Avant, 0.16f), (Parade.Crins, Slots.Cou, 0.12f), (Parade.Sabots, Slots.Avant, 0.06f), (Parade.Pinces, Slots.PiedAvant, 0.18f),
    };

    /// <param name="vie">Part de vie restante, de 0 à 1 : une bête blessée impressionne moins.</param>
    public static float Effroi(Creature c, float vie)
    {
        var b = c.Blueprint; var parades = c.Walker.Parades; float pieces = 1f;
        foreach (var (p, slot, poids) in Effrayantes)
        {
            if ((parades & p) == 0) continue;
            // La plus grande des pièces de ce type compte : une corne ou une collerette gonflée se voit de loin.
            float t = b.Parts.Where(x => Slots.Base(x.Key) == slot).Select(x => x.Value.Scale).DefaultIfEmpty(1f).Max(); pieces += poids * Mathf.Clamp(t, 0.4f, 3f);
        }
        float tete = Mathf.Pow(Mathf.Clamp(b.ScaleOf(Slots.Tete), 0.4f, 3f), 0.4f);
        return Mathf.Pow(Mathf.Max(5f, c.Stats.Weight) / 120f, 0.55f) * tete * pieces * (0.45f + 0.55f * Mathf.Clamp(vie, 0f, 1f));
    }
}

/// <summary>Les bêtes devant une menace : les craintives détalent, les territoriales reculent ou répondent, un prédateur hésite et peut lâcher prise.</summary>
public partial class Sauvages
{
    const float Tic = 0.23f;   // rythme moyen des décisions

    /// <summary>Le joueur menace. « moi » : l'effroi qu'il inspire.</summary>
    public Emoi Intimide(float moi, float portee)
    {
        var r = new Emoi(); var pj = _j.GlobalPosition; float mieux = 99f; var touchees = new HashSet<Espece>();
        // Les alliées proches montrent les dents aussi : la meute pèse.
        foreach (var a in Betes) if (a.Allie && a.Vivante && Plat(a.Pos, pj) < 9f) moi += 0.25f * Intimidation.Effroi(a.C, a.Vie / a.E.Vie);
        foreach (var s in Betes.ToArray())
        {
            if (!s.Libre || s.Pris || HorsPortee(s) || Mathf.Abs(s.Pos.Y - pj.Y) > 9f) continue;
            if (s.Etat != Etat.Fuit && Maitre?.Defie(s, moi, portee, r) == true) continue;
            float d = Plat(s.Pos, pj), face = Mathf.Abs(Mathf.AngleDifference(_j.Cap, Mathf.Atan2(s.Pos.X - pj.X, s.Pos.Z - pj.Z)));
            if (d > (face < 1.3f ? portee : portee * 0.5f)) continue;
            // Elle détalait déjà : elle court de plus belle, et l'on voit que la menace a porté.
            if (s.Etat == Etat.Fuit) { s.T = Mathf.Max(s.T, 5f); r.Fuient++; if (d < mieux) { mieux = d; r.Devant = s; } continue; }
            float siens = s.Nid.Membres.Count(o => o != s && o.Vivante && Plat(o.Pos, s.Pos) < 10f);
            float force = moi / Intimidation.Effroi(s.C, s.Vie / s.E.Vie) * Mathf.Lerp(1.25f, 0.8f, d / portee) / (1f + 0.4f * s.Blase) / (1f + 0.12f * siens);
            if (s.TBlesse < 4f && s.E.Humeur != Humeur.Craintive) force *= 0.8f;   // blessée, elle est furieuse
            if (Repond(s, force, d, r) && d < mieux) { mieux = d; r.Devant = s; }
            s.Blase = Mathf.Min(4f, s.Blase + 1f); if (Lien(s.E) > 0) touchees.Add(s.E);
        }
        foreach (var e in touchees) Liens[e.Id] = Mathf.Max(0f, Lien(e) - 0.10f);
        // Personne à impressionner : c'est donc à l'alliée d'en face que l'on s'en prend.
        if (r.Total == 0 && Devant(4.5f, 0.9f) is { Allie: true } amie) Rudoie(amie, r);
        return r;
    }

    bool Repond(Sauvage s, float force, float d, Emoi r)
    {
        bool chasse = s.Joueur && s.Etat is Etat.Traque or Etat.Attaque or Etat.Menace;
        switch (s.E.Humeur)
        {
            case Humeur.Craintive:
                if (force < 0.22f) { Cede(s, false, 2f); r.Reculent++; } else { Panique(s, null, true); r.Fuient++; }
                return true;
            case Humeur.Fiere or Humeur.Territoriale:
                float tient = s.E.Humeur == Humeur.Fiere ? 0.8f : 1f;
                if (force > 1.6f * tient) { Panique(s, null, true); s.Craint = 20f; r.Fuient++; }
                else if (force > 0.75f * tient) { Cede(s, false, R(2f, 3f)); r.Reculent++; }
                else if (d < 9f || chasse) { s.Joueur = true; s.Bete = null; if (force < 0.4f && d < 6f || s.Etat == Etat.Attaque) Passe(s, Etat.Attaque, 9f); else Passe(s, Etat.Menace, 1.6f); r.Ripostent++; }
                else return false;
                return true;
            default:
                if (!chasse) { if (force < 0.6f) return false; Cede(s, force > 1.1f, R(1.4f, 2.2f)); r.Reculent++; return true; }
                // En chasse, elle s'arrête net. Lâcher ou revenir : affaire de force, de faim, et un peu de hasard.
                if (force < 0.45f) { Passe(s, Etat.Attaque, 9f); r.Ripostent++; return true; }
                bool lache = R(0, 1) < Mathf.SmoothStep(0.65f, 1.7f, force * (1.1f - 0.3f * s.Faim)); Cede(s, lache, lache ? R(1.4f, 2.2f) : R(1.6f, 2.6f)); if (lache) r.Renoncent++; else r.Reculent++;
                return true;
        }
    }

    static void Cede(Sauvage s, bool renonce, float t) { s.Joueur = true; s.Bete = null; s.Proie = null; s.Renonce = renonce; s.Craint = renonce ? 28f : s.E.Regime == Regime.Carnivore ? 0f : 9f; Passe(s, Etat.Recule, t); }

    void Rudoie(Sauvage amie, Emoi r)
    {
        var e = amie.E; float l = Liens[e.Id] = Mathf.Max(-0.2f, Mathf.Min(1f, Lien(e)) - 0.25f); r.Amie = amie;
        if (l < 0.45f) foreach (var o in Betes.Where(o => o.Allie && o.E == e).ToList()) { o.Allie = false; o.Joueur = true; o.Bete = null; o.Craint = 30f; Passe(o, Etat.Fuit, 5f); }
        else { amie.Joueur = true; amie.Bete = null; amie.Renonce = false; Passe(amie, Etat.Recule, 1.8f); }
    }

    /// <summary>Suite d'une menace, avant toute autre décision. Vrai : la bête n'a rien d'autre à décider.</summary>
    bool Intimidee(Sauvage s, float dj, bool joueur)
    {
        s.Craint = Mathf.Max(0, s.Craint - Tic); s.Blase = Mathf.Max(0, s.Blase - Tic / 35f);
        if (s.Etat == Etat.Recule)
        {
            if (s.Allie) { if (s.T <= 0) Oublie(s); return true; }
            // Acculée de trop près, elle n'a plus que ses dents.
            if (joueur && dj < 1.6f + s.Rayon + _j.Longueur * 0.5f && s.E.Humeur != Humeur.Craintive && s.T < 1.2f) { s.Craint = 0; s.Joueur = true; Passe(s, Etat.Attaque, 5f); return true; }
            if (s.T > 0) return true;
            if (s.Renonce) { s.Faim = Mathf.Max(0, s.Faim - 0.35f); Oublie(s); s.But = Place(s.Nid); Passe(s, Etat.Rentre, 14f); }
            else if (s.E.Regime == Regime.Carnivore && joueur && dj < 26f && s.Faim > 0.4f) { s.Joueur = true; Passe(s, Etat.Traque, 14f); }
            else Oublie(s);
            return true;
        }
        // Encore sous le coup : elle garde ses distances.
        if (s.Craint > 0 && joueur && !s.Allie && dj < 6f && s.Etat is not (Etat.Fuit or Etat.Attaque or Etat.Traque) && s.E.Humeur != Humeur.Craintive) { s.Joueur = true; Passe(s, Etat.Recule, 1.3f); return true; }
        return false;
    }

    /// <summary>À reculons, sans quitter le joueur des yeux. Une bête qui nage ou qui vole se détourne.</summary>
    void Recule(Sauvage s, ref Vector3 voulu, ref float allure, ref Vector3? regarde)
    {
        var loin = s.Pos - _j.GlobalPosition; loin.Y = 0; float d = loin.Length(); loin = d > 0.01f ? loin / d : Vector3.Back; regarde = _j.GlobalPosition;
        if (s.Marine || s.EnVol) { voulu = loin; allure = s.Marche * 1.2f; return; }
        if (d < 13f) s.Recul = loin * Mathf.Min(1.5f, s.Marche * 0.9f) * Mathf.Clamp(s.T * 2f, 0f, 1f);
    }
}

/// <summary>La touche « menacer » du joueur.</summary>
public partial class Survie
{
    const float CoutMenace = 14f, ReposMenace = 4.5f, Reaction = 0.35f;
    float _tMenace, _menaceDans = -1f, _tVise;

    /// <summary>La menace a porté : ce qu'elle a obtenu.</summary>
    public event Action<Emoi> Menacee;
    /// <summary>Le joueur se dresse (le son suit).</summary>
    public event Action SeDresse;
    /// <summary>Dernier résultat (essais).</summary>
    public Emoi DernierEffet { get; private set; }

    /// <summary>L'effroi que la chimère inspire en ce moment.</summary>
    public float Effroi => _j.Bete == null ? 0f : Intimidation.Effroi(_j.Bete, Vie / Mathf.Max(1f, VieMax));

    public bool Menace()
    {
        if (Mort || _tMenace > 0 || _j.Bete == null || _j.Bete.Walker.Striking) return false;
        if (_essouffle || Endurance < CoutMenace + 2f) { _m.Hud.Note("Trop à bout de souffle pour menacer."); return false; }
        Lache(); Repose(); _tMenace = ReposMenace; _menaceDans = Reaction; Endurance -= CoutMenace;
        _j.Bete.Walker.Menace(2.2f); SeDresse?.Invoke();
        // À l'arrêt, elle fait face à qui l'inquiète.
        if (_j.VitesseSol < 0.6f && _m.Sauvages?.Betes.Where(s => s.Libre && s.Pos.DistanceTo(_j.GlobalPosition) < 12f).OrderBy(s => (s.Joueur ? 0f : 8f) + s.Pos.DistanceTo(_j.GlobalPosition)).FirstOrDefault() is { } face) { _j.Vise = face.Pos; _tVise = 0.8f; }
        return true;
    }

    void SuitMenace(float dt)
    {
        _tMenace -= dt; if (_tVise > 0 && (_tVise -= dt) <= 0 && _j.Bete?.Walker.Striking != true && !_j.Retenu) _j.Vise = null;
        if (_menaceDans < 0 || (_menaceDans -= dt) > 0) return;
        _menaceDans = -1f; float moi = Effroi, portee = Mathf.Clamp(11f + 3.5f * moi, 11f, 20f);
        if (_m.Faune != null) foreach (var a in _m.Faune.Betes) if (a.Absent <= 0 && a.Carcasse <= 0 && a.Pos.DistanceTo(_j.GlobalPosition) < portee * 0.8f) a.Peur = 3.5f;
        if (_m.Sauvages == null) return;
        var r = DernierEffet = _m.Sauvages.Intimide(moi, portee); Menacee?.Invoke(r);
        if (r.Total == 0 && r.Amie == null && _m.Sauvages.Betes.Any(s => s.Libre && s.Pos.DistanceTo(_j.GlobalPosition) < 30f)) { _m.Hud.Note("Trop loin : aucune bête ne bronche."); return; }
        string nom = r.Devant?.E.Avec("Le");
        if (r.Amie != null) _m.Hud.Note(r.Amie.Allie ? $"Le {r.Amie.E.Nom} s’écarte de toi, blessé." : $"Le {r.Amie.E.Nom} ne te suit plus.");
        else if (nom != null) _m.Hud.Note(r.Devant.Etat switch { Etat.Fuit => $"{nom} détale.", Etat.Recule when r.Devant.Renonce => $"{nom} renonce.", Etat.Recule => r.Devant.E.Regime == Regime.Carnivore ? $"{nom} hésite." : $"{nom} recule.", _ => $"{nom} ne cède pas." });
    }
}
