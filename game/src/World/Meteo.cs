using System;
using System.Linq;
using Godot;

namespace Chimere.World;

public enum Temps { Clair, Brume, Pluie, Orage, Neige, Sable }

/// <summary>
/// Le temps qu'il fait. De grandes masses d'air dérivent autour de la planète : un temps occupe une contrée un moment, et l'on peut en
/// sortir en marchant. Chaque biome n'a que les siens.
/// </summary>
public class Meteo
{
    /// <summary>Temps imposé (essais, captures) : « --meteo=clair|brume|pluie|orage|neige|sable[:force] ».</summary>
    public static (Temps t, float force)? Impose;

    readonly Planete _p; readonly float[] _w = new float[Biomes.Nb];
    /// <summary>Vrai : le temps change. Faux : ciel de chaque biome, sans plus.</summary>
    public bool Active;
    /// <summary>Force de chaque temps ici, de 0 à 1.</summary>
    public readonly float[] Force = new float[6]; readonly float[] _but = new float[6];
    public float De(Temps t) => Force[(int)t];
    /// <summary>Pluie, d'orage ou non.</summary>
    public float Eau => Mathf.Max(De(Temps.Pluie), De(Temps.Orage));
    /// <summary>Ce que le temps fait de la soif : la pluie désaltère, le sable assèche.</summary>
    public float Soif => Active ? 1f - 0.55f * Eau + 0.30f * De(Temps.Sable) : 1f;
    public Temps Fort { get { int m = 0; for (int i = 1; i < 6; i++) if (Force[i] > 0.35f && Force[i] > Force[m]) m = i; return (Temps)m; } }
    float _t; public float Age;

    public Meteo(Planete p) { _p = p; }

    public static (Temps, float)? Lit(string s) { var q = s.Split(':'); return Enum.TryParse<Temps>(q[0], true, out var t) ? (t, q.Length > 1 && float.TryParse(q[1], System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : 1f) : null; }

    /// <summary>Part de chaque temps qu'un biome accepte.</summary>
    static float Admet(Temps t, Zone z) => (t, z) switch
    {
        (Temps.Brume, Zone.Marais) => 1f, (Temps.Brume, Zone.Bosquet) => 0.95f, (Temps.Brume, Zone.Prairie) => 0.75f, (Temps.Brume, Zone.Jungle) => 0.9f, (Temps.Brume, Zone.Champignons) => 0.7f, (Temps.Brume, Zone.Montagne) => 0.8f, (Temps.Brume, Zone.Lagon) => 0.6f, (Temps.Brume, Zone.Mer) => 0.7f, (Temps.Brume, Zone.Neige) => 0.6f,
        (Temps.Pluie, Zone.Prairie) => 0.9f, (Temps.Pluie, Zone.Marais) => 1f, (Temps.Pluie, Zone.Bosquet) => 1f, (Temps.Pluie, Zone.Jungle) => 1f, (Temps.Pluie, Zone.Champignons) => 0.8f, (Temps.Pluie, Zone.Lagon) => 0.7f, (Temps.Pluie, Zone.Mer) => 0.8f, (Temps.Pluie, Zone.Savane) => 0.45f, (Temps.Pluie, Zone.Montagne) => 0.6f,
        (Temps.Orage, Zone.Prairie) => 1f, (Temps.Orage, Zone.Savane) => 1f, (Temps.Orage, Zone.Jungle) => 0.9f, (Temps.Orage, Zone.Bosquet) => 0.8f, (Temps.Orage, Zone.Marais) => 0.8f, (Temps.Orage, Zone.Mer) => 1f, (Temps.Orage, Zone.Lagon) => 0.8f,
        (Temps.Neige, Zone.Neige) => 1f, (Temps.Neige, Zone.Montagne) => 0.7f, (Temps.Sable, Zone.Desert) => 1f, (Temps.Sable, Zone.Savane) => 0.55f, _ => 0f,
    };

    /// <summary>Le temps en ce point de la planète, à cet âge du monde (s).</summary>
    public void Lieu(Vector3 dir, float age, float[] force)
    {
        Array.Clear(force); _p.Poids(dir, _w, out _); int z = 0; for (int i = 1; i < Biomes.Nb; i++) if (_w[i] > _w[z]) z = i; if (_p.Mer(dir) > 0.6f) z = (int)Zone.Mer;
        // Deux bruits qui dérivent : l'un dit s'il se passe quelque chose, l'autre quoi. Le vent d'ouest les emporte.
        var d = dir.Rotated(Vector3.Up, age / 5200f * Mathf.Tau); float ech = _p.Rayon / 420f; int g = _p.Param.Graine;
        float lourd = Bruit.Perlin(d * ech + new Vector3(0, age / 900f, 0), g * 7 + 3), genre = 0.5f + 0.75f * Bruit.Perlin(d * ech * 0.55f + new Vector3(age / 1500f, 5f, 0), g * 7 + 4);
        float f = Bruit.Lisse(0.10f, 0.34f, lourd); if (f <= 0) return;
        float somme = 0; Span<float> a = stackalloc float[6]; for (int i = 1; i < 6; i++) somme += a[i] = Admet((Temps)i, (Zone)z); if (somme <= 0) return;
        float q = Mathf.Clamp(genre, 0, 0.999f) * somme; for (int i = 1; i < 6; i++) { if (q < a[i]) { force[i] = f * Mathf.Min(1, a[i] + 0.2f); return; } q -= a[i]; }
    }

    public void Suit(Vector3 dir, float dt, bool net)
    {
        Age += dt; if (Impose is { } o) { Array.Clear(_but); if (o.t != Temps.Clair) _but[(int)o.t] = o.force; net = true; }
        else if ((_t -= dt) <= 0 || net) { _t = 0.5f; Lieu(dir, Age, _but); }
        // Un temps s'installe en une vingtaine de secondes.
        for (int i = 1; i < 6; i++) Force[i] = net ? _but[i] : Mathf.MoveToward(Force[i], _but[i], dt / 20f);
    }

    static Color C(float r, float g, float b) => new(r, g, b);

    /// <summary>Ce que le temps fait du climat, à n'importe quelle heure.</summary>
    public Climat Teinte(Climat c, float nuit = 0)
    {
        for (int i = 1; i < 6; i++) if (Force[i] > 0.002f) c = Climat.Fondu(c, Sous((Temps)i, c), Force[i]);
        // La nuit, un orage n'éteint pas le sol sous les pattes.
        float k = nuit * Mathf.Max(Eau, De(Temps.Neige)), o = nuit * De(Temps.Orage); c.ForceAmbiante *= 1f + 0.45f * k + 0.45f * o; c.ForceSoleil *= 1f + 0.5f * k + 0.9f * o;
        return c;
    }

    static Climat Sous(Temps t, Climat c)
    {
        // Gris de même clarté : le temps éteint les couleurs, pas l'heure.
        static Color Gris(Color a, Color ton, float t, float clarte) { float l = a.Luminance * clarte / Mathf.Max(0.05f, ton.Luminance); return a.Lerp(new Color(ton.R * l, ton.G * l, ton.B * l), t); }
        var froid = C(0.60f, 0.68f, 0.74f); var ocre = C(0.86f, 0.62f, 0.38f);
        switch (t)
        {
            case Temps.Brume:
                var b = Gris(c.Brume, froid, 0.7f, 0.94f); c.Brume = b; c.CielBas = Gris(c.CielBas, froid, 0.6f, 0.92f).Lerp(b, 0.75f); c.CielHaut = c.CielHaut.Lerp(b, 0.62f); c.NuageClair = c.NuageClair.Lerp(b, 0.6f); c.NuageSombre = c.NuageSombre.Lerp(b, 0.55f);
                c.Couvert = Mathf.Max(c.Couvert, 0.8f); c.ForceSoleil *= 0.42f; c.ForceAmbiante *= 1.08f; c.Densite = Mathf.Max(0.030f, c.Densite * 3.2f); c.Saturation *= 0.80f; c.Astre = c.Astre.Lerp(b, 0.4f); break;
            case Temps.Pluie or Temps.Orage:
                float k = t == Temps.Orage ? 1f : 0.7f; c.CielHaut = Gris(c.CielHaut, froid, 0.8f, 0.62f - 0.14f * k); c.CielBas = Gris(c.CielBas, froid, 0.8f, 0.66f - 0.18f * k); c.NuageClair = Gris(c.NuageClair, froid, 0.85f, 0.60f - 0.22f * k); c.NuageSombre = Gris(c.NuageSombre, froid, 0.85f, 0.58f - 0.22f * k); c.Brume = Gris(c.Brume, froid, 0.75f, 0.78f - 0.12f * k);
                c.Couvert = Mathf.Max(c.Couvert, 0.90f + 0.08f * k); c.ForceSoleil *= 0.52f - 0.18f * k; c.ForceAmbiante *= 1.05f; c.Ambiante = Gris(c.Ambiante, froid, 0.5f, 1f); c.Densite = c.Densite * 1.7f + 0.0035f; c.Saturation *= 0.80f; c.Aurore *= 0.2f; break;
            case Temps.Neige:
                c.Brume = Gris(c.Brume, froid, 0.4f, 0.96f); c.CielBas = c.CielBas.Lerp(c.Brume, 0.7f); c.CielHaut = c.CielHaut.Lerp(c.Brume, 0.5f); c.Couvert = Mathf.Max(c.Couvert, 0.92f); c.ForceSoleil *= 0.45f; c.Densite = Mathf.Max(0.020f, c.Densite * 2.6f); c.Saturation *= 0.82f; break;
            case Temps.Sable:
                c.Brume = Gris(c.Brume, ocre, 0.8f, 0.86f); c.CielBas = Gris(c.CielBas, ocre, 0.8f, 0.86f).Lerp(c.Brume, 0.6f); c.CielHaut = Gris(c.CielHaut, ocre, 0.75f, 0.8f).Lerp(c.Brume, 0.45f); c.NuageClair = Gris(c.NuageClair, ocre, 0.8f, 0.8f); c.NuageSombre = Gris(c.NuageSombre, ocre, 0.8f, 0.8f);
                c.Couvert = Mathf.Max(c.Couvert, 0.85f); c.ForceSoleil *= 0.5f; c.Soleil = c.Soleil.Lerp(ocre, 0.5f); c.Ambiante = c.Ambiante.Lerp(ocre, 0.35f); c.Densite = Mathf.Max(0.034f, c.Densite * 4f); c.Saturation *= 0.86f; break;
        }
        return c;
    }
}
