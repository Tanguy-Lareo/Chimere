using System;
using System.Collections.Generic;
using Godot;
using Chimere.Core;
using Chimere.Creatures;
using Chimere.World;

namespace Chimere.Son;

/// <summary>
/// Les bruits d'un corps : pas, réception, ailes, nage, bouche, souffle, et sa voix. Lit la marche procédurale et rien d'autre ;
/// ne décide pas quand la bête crie (<see cref="SonsMonde"/> s'en charge).
/// </summary>
public class Bruiteur
{
    static readonly HashSet<string> Sabots = new() { "poney", "cerf", "bison", "bouquetin", "sanglier", "cimier" }, Pattes = new() { "loup", "lion" },
        Pieds = new() { "gorille", "chimpanze", "ours", "rhinoceros", "dromadaire", "tortue", "phoque" }, Peaux = new() { "dragon", "roussette", "cisaille" };

    public readonly Creature C; public readonly Voix Voix; public readonly float Poids;
    /// <summary>Retenue générale (dB) : les bruits du joueur, toujours tout près, restent discrets.</summary>
    public float Gain;
    /// <summary>Hors service : bête morte ou rangée.</summary>
    /// <summary>La bête retient sa bouche : elle ne broute ni ne boit plus à portée d'oreille.</summary>
    public bool Fige;
    public bool Muet { get => _muet; set { _muet = value; if (value) _neuf = true; } }
    bool _muet, _neuf = true;   // neuf : on prend la bête en route, sans saluer d'un plongeon celle qui nageait déjà
    readonly Terrain _sol; readonly ProceduralWalker _w; readonly string _avant, _arriere; readonly bool _peau, _souple; readonly float _ton, _force; readonly Random _r;
    float _tNage, _tRampe, _tBouche, _tSouffle, _chuteMax, _enAir, _yAvant; int _coupAile; bool _nageait, _volait, _airAvant; string _regime;

    public Bruiteur(Creature c, Terrain sol, int graine)
    {
        C = c; _sol = sol; _w = c.Walker; Poids = Mathf.Max(1, c.Stats.Weight); _r = new Random(graine); Voix = new Voix(c.Blueprint, c.Stats, graine); Voix.Prepare();
        _avant = Semelle(Slots.PiedAvant, Slots.Avant); _arriere = Semelle(Slots.PiedArriere, Slots.Arriere); _peau = c.Blueprint.Def(Slots.Dos)?.Animal is { } a && Peaux.Contains(a);
        _souple = _avant == "ventouse" || _arriere == "ventouse"; _ton = Mathf.Clamp(Mathf.Pow(110f / Poids, 0.13f), 0.72f, 1.45f); _force = Mathf.Clamp(Mathf.Log(Poids / 110f) * 3.2f, -9f, 5f);
        _regime = c.Stats.Diet.Contains("herbe") || !c.Stats.Diet.Contains("proie") ? "herbe" : "chair";
        _w.PiedPose += Pas; _w.Claque += Claque; _yAvant = c.GlobalPosition.Y;
    }

    public void Detache() { if (GodotObject.IsInstanceValid(_w)) { _w.PiedPose -= Pas; _w.Claque -= Claque; } }

    string Semelle(string pied, string patte)
    {
        if (C.Blueprint.Def(patte)?.Category == "tentacule") return "ventouse";
        string a = C.Blueprint.Def(pied)?.Animal; if (string.IsNullOrEmpty(a)) a = C.Blueprint.Def(patte)?.Animal ?? "";
        return Sabots.Contains(a) ? "sabot" : Pattes.Contains(a) ? "patte" : Pieds.Contains(a) ? "pied" : "griffe";
    }

    /// <summary>Ce que le pied foule.</summary>
    public string Sol(Vector3 p)
    {
        float h = _sol.Emerge(p.X, p.Z); if (h < -0.04f && !Dessous) return "eau";
        if (_sol.NormalAt(p.X, p.Z).Y < 0.80f) return "roche";
        var z = _sol.ZoneAt(p.X, p.Z);
        if (h < 0.9f && z is not (Zone.Marais or Zone.Neige) && _sol.Salee(p.X, p.Z)) return "sable";
        return z switch { Zone.Neige => "neige", Zone.Desert or Zone.Lagon or Zone.Mer => "sable", Zone.Marais => "boue", Zone.Feu or Zone.Soufre or Zone.Cristal or Zone.Foudre or Zone.Montagne => "roche", _ => "herbe" };
    }

    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);
    static float Loin(Vector3 p) => Sons.Moi?.GetViewport()?.GetCamera3D() is { } c ? c.GlobalPosition.DistanceTo(p) : 0;

    /// <summary>Le corps entier est sous l'eau : le pied racle le fond, sans éclabousser.</summary>
    bool Dessous => C.GlobalPosition.Y + C.StandHeight < _sol.Eau(C.GlobalPosition.X, C.GlobalPosition.Z);

    /// <summary>Une pince se referme : un choc sec de corne, et le raclement des deux doigts. Plus la pince est lourde, plus c'est grave.</summary>
    void Claque(Vector3 p, float force)
    {
        if (Muet || Sons.Moi is not { } s || Loin(p) > 40f) return; float db = Gain + 0.5f * _force - 5f + Mathf.LinearToDb(Mathf.Clamp(force, 0.2f, 1.2f)) - (Dessous ? 5f : 0f), ton = _ton * (Dessous ? 1.15f : 1.5f);
        s.Joue("corps/cornes", p, db, ton, 6f, 2, null, 0.1f); s.Joue("pas/griffe_roche", p, db + 2f, 0.85f * ton, 5f, 1, null, 0.1f);
    }

    /// <param name="elan">Vitesse du pied pendant le pas (m/s).</param>
    void Pas(Vector3 p, bool avant, float elan)
    {
        if (Muet || Sons.Moi is not { } s || _w.Swimming) return; float l = Loin(p); if (l > 20f + Poids * 0.05f && l > 28f) return;
        string sol = Sol(p), sem = avant ? _avant : _arriere;
        // Un pas posé en marchant s'entend à peine ; au galop, il frappe.
        float vif = Mathf.Clamp(Mathf.Sqrt(elan / 5f), 0.28f, 1.35f), db = Gain + _force + Mathf.LinearToDb(vif); bool sous = Dessous; if (sous) db -= 7f;
        s.Joue($"pas/{sem}_{sol}", p, db, _ton * (0.97f + 0.05f * vif) * (sous ? 0.8f : 1f), 4.5f, 0, null, 0.07f);
        if (Poids > 170f && sol != "eau" && sem != "ventouse") s.Joue("corps/lourd", p, Gain + Mathf.Clamp(Mathf.Log(Poids / 170f) * 5f - 13f, -13f, 0f) + Mathf.LinearToDb(vif), Mathf.Clamp(Mathf.Pow(320f / Poids, 0.12f), 0.75f, 1.2f), 7f, 0, null, 0.06f);
    }

    /// <summary>À chaque image. « effort » : 0 au calme, 1 hors d'haleine. « sousEau » : corps entier dessous.</summary>
    public void Suit(float dt, float effort, bool sousEau)
    {
        if (Muet || Sons.Moi is not { } s || !_w.Animated) return; var p = C.GlobalPosition; float l = Loin(p); float vy = (p.Y - _yAvant) / Mathf.Max(dt, 1e-4f); _yAvant = p.Y;
        if (l > 60f || _neuf) { _neuf = false; _enAir = _chuteMax = 0; _nageait = _w.Swimming; _volait = _w.Flying; _airAvant = _w.Airborne; return; }
        var dos = p + Vector3.Up * C.StandHeight; float v = _w.Velocity.Length();

        // Réception : d'autant plus sourde que la bête est lourde et tombe de haut.
        if (_w.Airborne) { _enAir += dt; _chuteMax = Mathf.Min(_chuteMax, vy); }
        else if (_airAvant)
        {
            if (!_w.Swimming && _enAir > 0.12f && Mathf.Abs(vy) < 60f)
            {
                float k = Mathf.Clamp(-_chuteMax / 9f, 0.15f, 1.3f); string sol = Sol(p);
                s.Joue("corps/lourd", p, Gain + _force * 0.8f - 7f + Mathf.LinearToDb(k), _ton, 7f, 2); s.Joue($"pas/{_arriere}_{sol}", p, Gain + _force + 2f, _ton * 0.92f, 5f, 1); s.Joue($"pas/{_avant}_{sol}", p, Gain + _force, _ton, 5f, 1);
            }
            _enAir = 0; _chuteMax = 0;
        }
        _airAvant = _w.Airborne;

        // Ailes : un son par abattée, calé sur le geste.
        if (C.Wings.Count > 0)
        {
            string a = _peau ? "peau" : "plume"; float grave = Mathf.Clamp(Mathf.Pow(60f / Poids, 0.16f), 0.68f, 1.5f), g = Gain + Mathf.Clamp(Mathf.Log(Poids / 60f) * 2.4f, -7f, 5f);
            if (_w.Flying && !_volait) s.Joue("corps/envol_" + a, dos, g, grave, 6f, 3, C);
            int k = Mathf.FloorToInt((_w.Battement - 1.2f) / Mathf.Tau); if (k != _coupAile) { _coupAile = k; if (_w.Flying && _volait && _w.Poussee > 0.22f) s.Joue("corps/aile_" + a, dos, g + Mathf.LinearToDb(Mathf.Clamp(_w.Poussee, 0.3f, 1f)), grave, 6f, 2, C); }
            _volait = _w.Flying;
        }

        // Nage : une brassée de temps en temps, plus pressée quand elle force.
        if (_w.Swimming)
        {
            if (!_nageait && p.Y + 1.5f * C.StandHeight > _sol.Eau(p.X, p.Z) - 0.8f) { float k = Mathf.Clamp(-vy / 8f, 0f, 1f); s.Joue(k > 0.45f ? "corps/retombe" : "corps/plonge", p, Gain + _force - 8f + 9f * k, _ton, 7f, 3, null, 0.08f); _tNage = 0.5f; }
            _tNage -= dt * (0.45f + v * 0.35f);
            if (_tNage <= 0 && v > 0.35f) { _tNage = 0.95f * (0.85f + 0.3f * (float)_r.NextDouble()) * Mathf.Clamp(C.BodyLength * 0.55f, 0.8f, 1.8f); s.Joue(_souple ? "corps/jet" : sousEau ? "corps/ondule" : "corps/brasse", dos, Gain + _force - 3f + Mathf.Clamp(v, 0, 5), _ton, 5f, 1, C, 0.1f); if (sousEau && _r.NextDouble() < 0.25) s.Joue("corps/bulles", _w.Mouth, Gain - 4f, 1f, 4f, 0, C, 0.2f); }
        }
        _nageait = _w.Swimming;

        // Bras souples : ce qui traîne derrière le pas.
        if (_souple && !_w.Swimming && !_w.Airborne && v > 0.2f && (_tRampe -= dt) <= 0) { _tRampe = R(0.7f, 1.15f); s.Joue("corps/rampe", p, Gain - 3f + Mathf.Clamp(v, 0, 3), _ton, 4f, 0, C, 0.08f); }

        // Brouter et boire : tant que la bouche y est.
        if (Fige) _tBouche = 1.5f; _tBouche -= dt;
        if (_w.Bouche is MouthUse.Brouter or MouthUse.Boire or MouthUse.Filtrer && _tBouche <= 0) { bool boit = _w.Bouche != MouthUse.Brouter; _tBouche = (boit ? 0.75f : 1.15f) * (0.85f + 0.35f * (float)_r.NextDouble()); s.Joue(boit ? "corps/boit" : "corps/mache_herbe", _w.Mouth, Gain - 2f, _ton, 3.2f, 1, C, 0.08f); }

        // Souffle court.
        _tSouffle -= dt;
        if (effort > 0.35f && !sousEau && _tSouffle <= 0 && l < 25f) { _tSouffle = Mathf.Lerp(1.9f, 1.05f, effort) * Mathf.Clamp(Mathf.Pow(Poids / 110f, 0.12f), 0.75f, 1.3f); s.Joue("corps/respire", _w.Mouth, Gain - 9f + 9f * effort, _ton * Mathf.Lerp(0.92f, 1.12f, effort), 3.5f, 1, C, 0.04f); }
    }

    /// <summary>Une bouchée : herbe, chair ou fruit.</summary>
    public void Mache(string quoi) { _tBouche = 1f; Sons.Moi?.Joue("corps/mache_" + (quoi ?? _regime), _w.Mouth, Gain, _ton, 4f, 2, C); }

    public void Crie(Cri c, float db = 0) { if (c == Cri.Menace) _w.Menace(); if (!Muet || c == Cri.Mort) Voix.Crie(c, _w.Mouth, C, db); }

    /// <summary>Elle se jette : l'air, et parfois la voix.</summary>
    public void SElance() { if (_souple) Sons.Moi?.Joue("corps/etreinte", _w.Mouth, Gain - 4f, _ton, 5f, 2, C); Sons.Moi?.Joue("corps/elan", _w.Mouth, Gain + _force * 0.5f, _ton, 4.5f, 1, C); }

    /// <summary>Un coup la touche.</summary>
    public void Touchee(AttackKind par, float force = 0)
    {
        var p = C.GlobalPosition + Vector3.Up * C.StandHeight * 0.8f; if (Sons.Moi is not { } s) return;
        s.Joue(par switch { AttackKind.Cornes or AttackKind.Patte => "corps/cornes", AttackKind.Griffes => "corps/griffes", _ => "corps/morsure" }, p, force, Mathf.Lerp(1f, _ton, 0.5f), 7f, 4, C); s.Joue("corps/recu", p, force + _force * 0.5f - 3f, _ton, 6f, 3, C);
    }

    public void Tombe() => Sons.Moi?.Joue("corps/chute", C.GlobalPosition, _force, _ton, 8f, 4);
}
