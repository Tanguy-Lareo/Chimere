using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Son;

public enum Cri { Appel, Menace, Douleur, Mort, Reponse }

/// <summary>
/// La voix d'une bête, tirée de son corps : la tête choisit le timbre, le cou (sinon le tronc) la gorge, le poids la hauteur.
/// Une bête pure a la voix de son animal ; une bête mêlée, une greffe des deux (<see cref="Greffe"/>).
/// </summary>
public class Voix
{
    /// <summary>Animal → famille de voix. Un animal inconnu est rangé d'après ses pièces.</summary>
    static readonly Dictionary<string, string> Familles = new()
    {
        ["lion"] = "lion", ["ours"] = "ours", ["loup"] = "loup", ["cerf"] = "cerf", ["bison"] = "bison", ["bouquetin"] = "bouquetin", ["poney"] = "poney", ["dromadaire"] = "dromadaire", ["sanglier"] = "sanglier",
        ["rhinoceros"] = "rhinoceros", ["gorille"] = "gorille", ["chimpanze"] = "chimpanze", ["crocodile"] = "crocodile", ["varan"] = "varan", ["dragon"] = "dragon",
        ["aigle"] = "aigle", ["faucon"] = "aigle", ["corbeau"] = "corbeau", ["toucan"] = "corbeau", ["ara"] = "corbeau", ["perroquet"] = "corbeau", ["albatros"] = "aigle", ["pelican"] = "vautour", ["flamant"] = "corbeau",
        ["serpentaire"] = "vautour", ["casoar"] = "crocodile", ["vautour"] = "vautour", ["effraie"] = "effraie", ["chouette"] = "effraie", ["roussette"] = "roussette",
        ["orque"] = "orque", ["narval"] = "orque", ["phoque"] = "phoque", ["tortue"] = "phoque", ["requin"] = "abysse", ["requin_marteau"] = "abysse", ["raie"] = "abysse", ["poulpe"] = "poulpe", ["coureur"] = "coureur", ["blinde"] = "blinde", ["veilleur"] = "blinde", ["murene"] = "abysse", ["corolle"] = "poulpe", ["souffleur"] = "phoque", ["enlaceur"] = "varan", ["linceul"] = "abysse", ["avaleur"] = "orque", ["cisaille"] = "vautour", ["cimier"] = "cerf",
        ["hippocampe"] = "abysse", ["homard"] = "abysse", ["rascasse"] = "abysse",
    };

    /// <summary>Bêtes dont la voix pure est déjà une greffe : leur gorge n'est pas celle de leur tête (râle humide sous une carapace, souffle creux d'une outre).</summary>
    static readonly Dictionary<string, string> Gorges = new() { ["corolle"] = "blinde", ["souffleur"] = "crocodile", ["enlaceur"] = "effraie", ["linceul"] = "roussette", ["avaleur"] = "abysse", ["cisaille"] = "roussette", ["cimier"] = "vautour" };

    public readonly string Tete, Gorge; public readonly float Ton, Poids;
    /// <summary>Longueur de l'instrument (tête, cou, coffre) par rapport à celle du modèle, et ce que la taille de la tête ajoute à la force (dB).</summary>
    public readonly float Taille, Force;
    public bool Melee => Tete != Gorge;
    readonly Random _r; ulong _libre; int _derniere = -1;

    public Voix(CreatureBlueprint b, CreatureStats st, int graine = 0)
    {
        _r = new Random(graine == 0 ? b.Name?.Length * 31 + (int)(st.Weight * 10) ?? 1 : graine); Poids = Mathf.Max(1f, st.Weight);
        string t = Animal(b, Slots.Tete) ?? Animal(b, Slots.Bouche) ?? Animal(b, Slots.Corps) ?? "loup", c = Animal(b, Slots.Corps) ?? t, g = Animal(b, Slots.Cou) ?? c;
        Tete = Famille(t); if (Famille(g) == Tete) g = c; Gorge = Famille(g); if (Gorge == Tete && g == t && Gorges.TryGetValue(t, out var propre)) Gorge = propre;
        // Plus lourde que l'animal dont vient la gorge : plus grave ; plus légère : plus aiguë. Chaque bête a sa propre voix, à quelques centièmes près.
        float natif = Natif(Gorge == Tete || g == t ? t : g), mele = Mathf.Clamp(Mathf.Pow(natif / PoidsNu(b, st), 0.27f), 0.62f, 1.6f);
        // Les tailles réglées par le joueur comptent à part : c'est l'instrument qui s'allonge, tête d'abord. Une patte gonflée n'y change rien.
        float kt = b.ScaleOf(Slots.Tete), kc = b.ScaleOf(Slots.Corps), kg = b.Def(Slots.Cou) != null ? b.ScaleOf(Slots.Cou) : kc; Taille = Mathf.Pow(kt, 0.50f) * Mathf.Pow(kc, 0.35f) * Mathf.Pow(kg, 0.15f);
        Force = Mathf.Clamp(Mathf.LinearToDb(Mathf.Pow(kt, 0.65f)), -5f, 4f); Ton = Mathf.Clamp(mele * Mathf.Pow(Taille, -0.75f), 0.42f, 2.2f) * (0.95f + 0.10f * (float)_r.NextDouble());
    }

    /// <summary>Poids qu'aurait la bête si chaque pièce gardait la taille de son modèle.</summary>
    static float PoidsNu(CreatureBlueprint b, CreatureStats st)
    {
        if (b.Parts.Values.All(e => Mathf.IsEqualApprox(e.Scale, 1f))) return Mathf.Max(1f, st.Weight);
        var nu = b.Clone(); foreach (var e in nu.Parts.Values) e.Scale = 1f; return Mathf.Max(1f, CreatureStats.Compute(nu).Weight);
    }

    static string Animal(CreatureBlueprint b, string slot) => b.Def(slot)?.Animal is { Length: > 0 } a ? a : null;

    static readonly Dictionary<string, float> _natifs = new();
    static float Natif(string animal)
    {
        if (_natifs.TryGetValue(animal, out var p)) return p;
        try { p = CreatureStats.Compute(CreatureBlueprint.Pure(animal)).Weight; } catch (Exception) { p = 0; }
        return _natifs[animal] = p > 1 ? p : 120f;
    }

    public static string Famille(string animal)
    {
        if (Familles.TryGetValue(animal, out var f)) return f;
        var d = PartRegistry.All.Where(p => p.Animal == animal).ToList(); var bouche = d.FirstOrDefault(p => p.Type == PartType.Bouche);
        bool chair = bouche?.Diet.Contains("proie") == true;
        f = d.Any(p => p.Nageoire) ? "abysse" : d.Any(p => p.Voilure > 0) ? "corbeau" : d.Any(p => p.Type == PartType.Corps && p.Posture == Posture.SemiDresse) ? "gorille" : chair ? "loup" : "cerf";
        return Familles[animal] = f;
    }

    static string Mot(Cri c) => c switch { Cri.Appel => "appel", Cri.Menace => "menace", Cri.Douleur => "douleur", Cri.Mort => "mort", _ => "reponse" };

    /// <summary>Met les greffes en chantier dès que la bête paraît : elles seront prêtes au premier cri.</summary>
    public void Prepare() { if (Melee) foreach (var c in Enum.GetValues<Cri>()) for (int i = 0; i < Prises(c); i++) Greffee(c, i); }
    static int Prises(Cri c) => c is Cri.Menace or Cri.Douleur ? 3 : c == Cri.Mort ? 1 : 2;

    AudioStream Greffee(Cri c, int i)
    {
        var a = Sons.Moi.Variantes($"voix/{Tete}_{Mot(c)}"); var b = Sons.Moi.Variantes($"voix/{Gorge}_{Mot(c)}"); if (a.Length == 0 || b.Length == 0) return null;
        return Greffe.Cherche(Tete, Gorge, Mot(c), i, a[i % a.Length], b[i % b.Length]);
    }

    /// <summary>Crie. Rend faux si la bête a déjà la gueule occupée (une douleur ou la mort coupent tout).</summary>
    public bool Crie(Cri c, Vector3 ou, Node3D suit, float db = 0)
    {
        if (Sons.Moi is not { } s) return false; ulong ici = Time.GetTicksMsec(); if (ici < _libre && c is not (Cri.Mort or Cri.Douleur)) return false;
        AudioStream son = null; int n;
        if (Melee) { n = Prises(c); int i = Tire(n); son = Greffee(c, i); }
        if (son == null) { var v = s.Variantes($"voix/{Tete}_{Mot(c)}"); if (v.Length == 0) return false; son = v[Tire(v.Length)]; }
        float ton = Ton * (0.97f + 0.06f * (float)_r.NextDouble()); _libre = ici + (ulong)(son.GetLength() / ton * 850);
        // Une grande voix porte plus loin.
        float portee = Mathf.Clamp(5f + 1.9f * Mathf.Pow(Poids, 0.33f), 6f, 22f) * Mathf.DbToLinear(Force * 0.5f) * (c is Cri.Appel or Cri.Mort ? 1.4f : c == Cri.Reponse ? 0.8f : 1f);
        s.Lance(son, $"voix/{Tete}{(Melee ? "+" + Gorge : "")}_{Mot(c)}", ou, db + Force + Mathf.Clamp(Mathf.Log(Poids / 120f) * 1.3f, -5f, 3f), ton, portee, c == Cri.Mort ? 6 : c == Cri.Reponse ? 4 : 5, suit);
        return true;
    }
    int Tire(int n) { int i = _r.Next(n); if (i == _derniere && n > 1) i = (i + 1) % n; return _derniere = i; }
}
