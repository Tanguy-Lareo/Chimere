using System;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Le jour et la nuit. La planète est petite : un vrai soleil, on le dépasserait en courant. Il est donc la même heure partout, à un léger
/// décalage près selon la longitude ; le soleil se lève à l'est du lieu où l'on est. Rien d'autre qu'une lumière, un ciel et une brume qui changent : aucun maillage.
/// </summary>
public class Heures
{
    /// <summary>Un tour (s) pour une bête qui ne bouge pas : environ 20 minutes de jour, 14 de nuit, crépuscules compris.</summary>
    public const float Tour = 34f * 60f;
    /// <summary>Le soleil passe l'horizon un peu tard : le jour gagne sur la nuit.</summary>
    const float Report = 0.30f;
    /// <summary>Hauteur du soleil à midi (sinus) et sa part vers le nord : partout celles de 30° de latitude.</summary>
    const float Midi = 0.866f, Nord = 0.5f;
    /// <summary>L'allure (m/s) la plus vive qu'une bête tienne, en vol : lancée vers l'est ou l'ouest, elle presse ou retient le temps de moitié, jamais plus.</summary>
    public const float Allure = 20.4f;
    /// <summary>Phase de la première arrivée : le soleil vient de se lever.</summary>
    public const float Naissance = 0.80f;

    /// <summary>Heure et temps imposés (essais, captures) : « --heure=aube|midi|crepuscule|nuit|0 à 24 », « --cycle » pour laisser tourner.</summary>
    public static float? Imposee; public static bool Tourne;

    readonly Globe _g;
    /// <summary>Tour du soleil accompli au méridien du lieu de naissance, de 0 à 1 ; 0 à midi.</summary>
    public float Phase; public int Tours;
    /// <summary>Vrai : l'heure compte. Faux : lumière fixe des biomes, celle des essais et des captures.</summary>
    public bool Active;
    /// <summary>Hauteur du soleil ici : positive le jour, négative la nuit ; penchant du matin (1) au soir (0) ; heure du lieu, de 0 à 24.</summary>
    public float Haut { get; private set; } = 1f; public float Matin { get; private set; } = 0.5f; public float Heure { get; private set; } = 12f;
    /// <summary>Obscurité du dehors, de 0 à 1.</summary>
    public float Nuit { get; private set; }
    /// <summary>Yeux du joueur faits pour la nuit, de 0 à 1.</summary>
    public float Vue;
    /// <summary>Le plus creux de la nuit, de 0 à 1.</summary>
    public float Creux { get; private set; }
    /// <summary>D'où vient la lumière (soleil, puis lune), le vrai soleil et la lune, dans la scène.</summary>
    public Vector3 Lumiere { get; private set; } = Ambiance.DirLumiere; public Vector3 Soleil { get; private set; } = Ambiance.DirLumiere; public Vector3 Lune { get; private set; } = Vector3.Up;
    /// <summary>Part de l'astre levé : la lumière s'efface quand le soleil cède la place à la lune.</summary>
    public float Eclat { get; private set; } = 1f;
    /// <summary>D'où la lune est éclairée la nuit : presque pleine, plus ou moins mordue d'une nuit à l'autre.</summary>
    public Vector3 Phases => (-Lune + (0.75f + 0.45f * Mathf.Sin(Tours * 1.9f + 0.6f)) * Lune.Cross(Vector3.Up).Normalized()).Normalized();
    Vector2 _az, _azLune; bool _pose; readonly Vector3 _est; readonly float _ecart;

    public Heures(Globe g)
    {
        _g = g; g.Rejoints += () => _pose = false; var e = Vector3.Up.Cross(g.P.Depart); _est = e.Length() > 0.05f ? e.Normalized() : Vector3.Right; _ecart = 0.5f * g.P.Rayon / (Allure * Tour);
    }

    /// <summary>Phase du soleil en un lieu. Le décalage vaut écart × sin(longitude) × cos(latitude) : sans couture à l'antiméridien ni aux pôles, plus tard à l'est.</summary>
    public float PhaseA(Vector3 dir) => Phase + _ecart * dir.Dot(_est);

    /// <summary>Le soleil (décalage 0) ou la lune, dans le repère du lieu : est, haut, nord.</summary>
    static Vector3 Astre(float phase) => new(-Mathf.Sin(phase * Mathf.Tau), Midi * Mathf.Cos(phase * Mathf.Tau), Nord * Mathf.Cos(phase * Mathf.Tau));
    float Lunaison => 0.555f + 0.05f * Mathf.Sin(Tours * 1.9f);

    /// <summary>D'où vient le jour, ou la lune, en un lieu regardé d'en haut (est, nord, vers l'œil), et la part de nuit : la carte.</summary>
    public (Vector3 vers, float nuit) Carte(Vector3 dir)
    {
        float f = Imposee is { } i ? (i - 12f) / 24f : PhaseA(dir); var s = Astre(f); float haut = s.Y + Report; if (haut <= -0.07f) s = Astre(f + Lunaison);
        return (new Vector3(s.X, s.Z, Mathf.Max(0.35f, s.Y + Report)).Normalized(), Bruit.Lisse(0.02f, -0.24f, haut));
    }

    /// <summary>L'heure et le temps, en quelques mots (carte).</summary>
    public static string Dit(Ambiance a)
    {
        if (a.Heures is not { Active: true } h) return "";
        string q = h.Haut < -0.10f ? h.Creux > 0.5f ? "Nuit profonde" : "Nuit" : h.Haut < 0.22f ? h.Matin > 0.5f ? "Aube" : "Crépuscule" : h.Heure < 10.5f ? "Matin" : h.Heure > 14.5f ? "Après-midi" : "Plein jour";
        string t = a.Meteo?.Active != true ? "" : a.Meteo.Fort switch { Temps.Brume => ", brume", Temps.Pluie => ", pluie", Temps.Orage => ", orage", Temps.Neige => ", neige", Temps.Sable => ", vent de sable", _ => "" };
        return "\n" + q + t;
    }

    public static float? Lit(string s) => s switch { "aube" => 5.15f, "matin" => 8.5f, "midi" => 12f, "crepuscule" or "soir" => 18.75f, "nuit" => 23.5f, _ => float.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out var h) ? Mathf.PosMod(h, 24f) : null };

    /// <summary>Avance le temps et relève ce qu'il fait ici. « net » : sans transition.</summary>
    public void Suit(float dt, bool net)
    {
        Vector3 s, monte, l;
        if (Imposee is { } h)
        {
            // Heure imposée : le soleil court d'un bord à l'autre de la scène, où que soit la bête.
            float a = (h - 12f) / 12f * Mathf.Pi; var ouest = new Vector3(Ambiance.DirLumiere.X, 0, Ambiance.DirLumiere.Z).Normalized(); var est = ouest.Rotated(Vector3.Up, 2.1f);
            var plat = est.Lerp(ouest, 0.5f + 0.5f * Mathf.Sin(a)).Normalized(); float haut = Mathf.Cos(a);
            s = plat * Mathf.Sqrt(Mathf.Max(0, 1 - haut * haut)) + Vector3.Up * haut; monte = Vector3.Up * -Mathf.Sin(a); l = ouest.Rotated(Vector3.Up, 0.25f) * Mathf.Sqrt(Mathf.Max(0, 1 - haut * haut)) * 0.9f + ouest * 0.3f - Vector3.Up * haut; l = l.Normalized(); net = true;
        }
        else
        {
            Phase += dt / Tour; if (Phase >= 1f) { Phase -= 1f; Tours++; }
            // L'est et le nord du terrain : les ombres ne tournent ni avec la caméra ni avec la course. Au pôle il n'y en a pas, l'azimut y attend.
            var ici = _g.Ici(Vector3.Zero); var o = _g.VersScene(Vector3.Zero); Vector3 S(Vector3 d) => (_g.VersScene(d * 1000f) - o) / 1000f;
            var est = Vector3.Up.Cross(ici); est = est.Length() > 0.004f ? est.Normalized() : Vector3.Zero; Vector3 x = S(est), z = S(ici.Cross(est)); Vector3 En(Vector3 a) => x * a.X + Vector3.Up * a.Y + z * a.Z;
            float f = PhaseA(ici); s = En(Astre(f)); monte = En(Astre(f + 0.25f)); l = En(Astre(f + Lunaison));
        }
        Haut = s.Y + Report; Matin = Mathf.Clamp(0.5f + 2.5f * monte.Y, 0, 1); Heure = Mathf.PosMod(12f + Mathf.Atan2(-monte.Y, s.Y) * 12f / Mathf.Pi, 24f);
        Nuit = Bruit.Lisse(0.02f, -0.24f, Haut); Creux = Bruit.Lisse(-0.30f, -0.52f, Haut);
        // Une lumière du zénith écrase les facettes : le soleil et la lune restent bas, et leur azimut ne saute jamais.
        _az = Tend(_az, new Vector2(s.X, s.Z), dt, net); _azLune = Tend(_azLune, new Vector2(l.X, l.Z), dt, net); _pose = true;
        Soleil = Leve(_az, Haut * 0.52f); Lune = Leve(_azLune, (l.Y + 0.35f) * 0.50f);
        bool jour = Haut > -0.07f; Eclat = jour ? Bruit.Lisse(-0.06f, 0.10f, Haut) : Bruit.Lisse(-0.08f, -0.24f, Haut); Lumiere = jour ? Leve(_az, Mathf.Max(0.13f, Haut * 0.52f)) : Leve(_azLune, Mathf.Max(0.30f, Lune.Y));
    }

    static Vector3 Leve(Vector2 az, float y) { y = Mathf.Clamp(y, -0.95f, 0.72f); var h = az * Mathf.Sqrt(1 - y * y); return new Vector3(h.X, y, h.Y); }

    Vector2 Tend(Vector2 a, Vector2 but, float dt, bool net)
    {
        float l = but.Length(); if (l < 1e-3f) return a == default ? new Vector2(0.625f, -0.781f) : a; but /= l; if (net || !_pose || a == default) return but;
        return a.Rotated(Mathf.Clamp(a.AngleTo(but), -0.045f * dt, 0.045f * dt)).Normalized();
    }

    // ---------- Le climat à cette heure ----------

    static Color C(float r, float g, float b) => new(r, g, b);

    /// <summary>Climat d'un biome à cette heure. Un biome qui a déjà sa nuit (étoiles, aurore) n'en change presque pas.</summary>
    public Climat Teinte(in Climat jour)
    {
        float propre = 1f - 0.9f * Mathf.Clamp(jour.Aurore / 0.6f, 0, 1); var c = jour;
        float rasant = Bruit.Lisse(0.52f, 0.06f, Haut) * propre, midi = Bruit.Lisse(0.6f, 1.15f, Haut) * propre;
        if (midi > 0) { c.Soleil = c.Soleil.Lerp(C(1f, 0.97f, 0.92f), 0.5f * midi); c.CielHaut = c.CielHaut.Lerp(C(0.30f, 0.46f, 0.66f), 0.25f * midi); c.ForceSoleil *= 1 - 0.10f * midi; }
        if (rasant > 0) c = Climat.Fondu(c, Bas(c, Matin), rasant);
        float n = Nuit * propre; if (n > 0) c = Climat.Fondu(c, Nocturne(jour), n);
        // Des yeux de nuit : plus de lumière et moins de brume, au prix des couleurs.
        float vue = Vue * n; if (vue > 0) { c.Exposition *= 1 + 0.75f * vue; c.ForceAmbiante *= 1 + 0.35f * vue; c.Densite *= 1 - 0.60f * vue; c.Saturation *= 1 - 0.30f * vue; c.Ambiante = c.Ambiante.Lerp(C(0.52f, 0.66f, 0.66f), 0.4f * vue); }
        float e = Mathf.Lerp(1f, Eclat, propre); c.ForceSoleil *= e; c.Astre = new Color(c.Astre.R * e, c.Astre.G * e, c.Astre.B * e);
        return c;
    }

    /// <summary>Soleil au ras du sol : cendre rose le matin, rouge sourd le soir.</summary>
    static Climat Bas(in Climat j, float m)
    {
        var c = j; Color V(Color a, Color soir, Color matin, float t) => a.Lerp(soir.Lerp(matin, m), t);
        c.CielHaut = V(c.CielHaut, C(0.17f, 0.17f, 0.22f), C(0.28f, 0.33f, 0.41f), 0.85f); c.CielBas = V(c.CielBas, C(0.58f, 0.31f, 0.21f), C(0.70f, 0.59f, 0.55f), 0.85f);
        c.NuageClair = V(c.NuageClair, C(0.62f, 0.36f, 0.28f), C(0.74f, 0.63f, 0.60f), 0.85f); c.NuageSombre = V(c.NuageSombre, C(0.19f, 0.165f, 0.20f), C(0.36f, 0.36f, 0.43f), 0.80f);
        c.Astre = V(c.Astre, C(1f, 0.46f, 0.18f), C(1f, 0.78f, 0.58f), 0.85f); c.Brume = V(c.Brume, C(0.31f, 0.22f, 0.205f), C(0.50f, 0.49f, 0.51f), 0.80f);
        c.Soleil = V(c.Soleil, C(1f, 0.52f, 0.28f), C(1f, 0.78f, 0.60f), 0.80f); c.Ambiante = V(c.Ambiante, C(0.44f, 0.41f, 0.56f), C(0.54f, 0.58f, 0.68f), 0.70f);
        c.ForceSoleil *= 0.95f; c.ForceAmbiante *= Mathf.Lerp(0.78f, 0.86f, m); c.Densite = c.Densite * Mathf.Lerp(1.35f, 2.2f, m) + 0.0015f; c.Saturation *= Mathf.Lerp(0.80f, 0.82f, m);
        return c;
    }

    /// <summary>La nuit : ardoise froide, une lune pâle derrière les nuages. Chaque biome y garde un peu de sa teinte.</summary>
    static Climat Nocturne(in Climat j)
    {
        var c = j; Color V(Color a, Color n, float garde) { float l = a.Luminance; var t = l > 0.01f ? a * (n.Luminance / l) : n; t.A = 1; return n.Lerp(t, garde); }
        c.CielHaut = V(j.CielHaut, C(0.040f, 0.055f, 0.090f), 0.30f); c.CielBas = V(j.CielBas, C(0.135f, 0.175f, 0.225f), 0.28f);
        c.NuageClair = V(j.NuageClair, C(0.23f, 0.27f, 0.33f), 0.25f); c.NuageSombre = V(j.NuageSombre, C(0.060f, 0.074f, 0.100f), 0.25f);
        c.Astre = C(0.46f, 0.54f, 0.64f); c.Brume = V(j.Brume, C(0.105f, 0.138f, 0.175f), 0.35f);
        c.Soleil = C(0.64f, 0.76f, 0.96f); c.Ambiante = V(j.Ambiante, C(0.42f, 0.53f, 0.72f), 0.30f);
        c.ForceSoleil = 0.85f; c.ForceAmbiante = 0.62f + 0.12f * j.ForceAmbiante; c.Densite = j.Densite * 1.4f + 0.0085f; c.Saturation = j.Saturation * 0.62f; c.Exposition = Mathf.Max(1.18f, j.Exposition * 1.02f);
        return c;
    }
}
