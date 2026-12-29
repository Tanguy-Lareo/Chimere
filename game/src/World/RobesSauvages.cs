using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Robes des espèces sauvages : celles de leur pays. Une bête pure et chez elle garde souvent la sienne ; les autres prennent les
/// tons du sol, le ventre plus clair, une marque à la fois. Les prédateurs sont plus sombres et parfois inquiétants ; un monde
/// étrange dévie les teintes, retourne les robes et finit par les faire luire. Rien que des couches ordinaires de l'atelier, calculées
/// avec la peau, en tâche de fond. Le tirage a son propre hasard : il ne change ni les pièces ni les noms des espèces.
/// </summary>
public static class RobesSauvages
{
    static readonly string[] Rien = { "rien" };
    /// <summary>Marques crédibles par pays : proies, puis chasseurs. Un omnivore pioche dans les deux.</summary>
    static (string[] proies, string[] chasseurs) Marques(Zone z) => z switch
    {
        Zone.Prairie => (new[] { "rien", "rien", "échine", "chaussettes", "faon", "pie" }, new[] { "rien", "échine", "taches", "tigre" }),
        Zone.Marais => (new[] { "marbrure", "rien", "chaussettes", "extrémités" }, new[] { "tigre", "marbrure", "écailles", "extrémités" }),
        Zone.Desert => (new[] { "rien", "masque", "chaussettes", "extrémités" }, new[] { "rien", "taches", "échine", "écailles" }),
        Zone.Bosquet => (new[] { "faon", "rien", "échine", "marbrure" }, new[] { "rosettes", "tigre", "rien", "taches" }),
        Zone.Jungle => (new[] { "okapi", "faon", "tigre", "marbrure" }, new[] { "tigre", "rosettes", "taches" }),
        Zone.Savane => (new[] { "zèbre", "girafe", "masque", "rien" }, new[] { "taches", "rien", "échine", "rosettes" }),
        Zone.Neige => (new[] { "rien", "extrémités", "taches", "échine" }, new[] { "rien", "rosettes", "extrémités", "masque" }),
        Zone.Lagon => (new[] { "rien", "chaussettes", "marbrure" }, new[] { "écailles", "tigre", "marbrure" }),
        Zone.Champignons => (new[] { "faon", "marbrure", "rien" }, new[] { "marbrure", "taches", "masque" }),
        Zone.Feu => (new[] { "craquelures", "marbrure", "extrémités" }, new[] { "craquelures", "écailles", "tigre" }),
        Zone.Soufre => (new[] { "marbrure", "écailles", "rien" }, new[] { "écailles", "craquelures", "tigre" }),
        Zone.Cristal => (new[] { "rien", "échine", "marbrure" }, new[] { "zèbre", "échine", "masque" }),
        Zone.Montagne => (new[] { "rien", "extrémités", "marbrure" }, new[] { "marbrure", "rien", "masque" }),
        Zone.Foudre => (new[] { "échine", "zèbre", "rien" }, new[] { "tigre", "zèbre", "craquelures" }),
        _ => (Rien, Rien),
    };

    /// <summary>Peau des bêtes d'en dessous : blême et moite, veinée, les extrémités comme gelées.</summary>
    public static List<Couche> Bleme(Random r, bool chasse)
    {
        Couche Mo(Motif m, Color a, Color? b, float taille, float densite, float etendue, float force, Effet effet = Effet.Mat) => new() { Outil = Outil.Motif, Motif = m, C1 = a, C2 = b ?? Colors.Black, Deux = b != null, Taille = taille, Densite = densite, Etendue = etendue, Force = force, Effet = effet, Graine = r.Next(1, 1000), Pieces = System.Array.Empty<string>() };
        var dos = chasse ? new Color(0.50f, 0.445f, 0.42f) : new Color(0.40f, 0.385f, 0.375f); var ventre = chasse ? new Color(0.62f, 0.55f, 0.51f) : new Color(0.52f, 0.49f, 0.46f);
        return new() { Mo(Motif.Ventre, dos, ventre, 0.5f, 0.5f, 0.7f, 0.93f, Effet.Luisant), Mo(Motif.Craquelures, new Color(0.31f, 0.17f, 0.175f), null, 0.75f, 0.05f, 0.9f, 0.5f), Mo(Motif.Extremites, new Color(0.27f, 0.17f, 0.165f), null, 0.5f, 0.5f, 0.28f, 0.75f) };
    }

    /// <param name="chezElle">L'animal vit d'ordinaire dans ce pays, et toutes ses pièces sont à lui.</param>
    public static List<Couche> Tire(ParamPlanete p, Zone z, Regime regime, int id, bool chezElle)
    {
        var r = new Random(unchecked(p.Graine * 7919 + id * 104729 + 31)); var l = new List<Couche>(); float e = Mathf.Clamp(p.Etrangete, 0, 1); bool chasse = regime == Regime.Carnivore;
        float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); bool Sort(float chance) => r.NextDouble() < chance;
        if (chezElle && Sort(0.40f * (1 - e))) return l;

        // Tons : le sol et le pelage du pays, ternis. Un monde étrange les fait dériver.
        var b = Biomes.Tous[(int)z]; var fond = b.Sol1.Lerp(b.Tache, R(0.1f, 0.6f)); if (b.Pelage.A > 0) fond = fond.Lerp(b.Pelage, R(0.2f, 0.5f));
        fond.ToHsv(out float h, out float s, out float v);
        if (h is > 0.14f and < 0.46f) { h = Mathf.Lerp(0.115f, h, 0.22f); s *= 0.75f; }   // aucun pelage n'est vert : l'herbe se rend en brun terne
        h += R(-0.015f, 0.015f); if (Sort(e * 0.85f)) h += (Sort(0.6f) ? -1 : 1) * R(0.04f, 0.08f + 0.36f * e);
        s = Mathf.Min(s * (z == Zone.Neige ? 0.45f : 0.8f), 0.42f); v = Mathf.Clamp(v, 0.20f, 0.66f) * (chasse ? 0.80f : 1f);
        // Loin des terres et des fauves, une teinte claire ou franche ferait jouet : ecchymose, ardoise, bile, jamais mauve ni turquoise.
        h = Mathf.PosMod(h, 1f); float loin = Mathf.Clamp(Mathf.Max(0, Mathf.Abs(Mathf.AngleDifference(h * Mathf.Tau, 0.07f * Mathf.Tau)) / Mathf.Tau - 0.08f) / 0.12f, 0, 1); if (h is > 0.72f or < 0.035f) loin = 1;
        v = Mathf.Lerp(v, z == Zone.Neige ? v * 0.85f : Mathf.Min(v * 0.62f, 0.34f), loin); s = z == Zone.Neige ? s * (1 - 0.6f * loin) : Mathf.Lerp(s, Mathf.Clamp(s, 0.10f, 0.24f), loin);
        Color Ton(float clarte, float sature = 1f, float derive = 0f) => Color.FromHsv(Mathf.PosMod(h + derive, 1f), Mathf.Clamp(s * sature, 0, 0.55f), Mathf.Clamp(clarte, 0.045f, Mathf.Lerp(0.80f, z == Zone.Neige ? 0.7f : 0.46f, loin)));
        Color dos = Ton(v * R(0.70f, 0.90f), 1.1f), ventre = Ton(v * 1.15f + 0.12f, 0.65f), sombre = Ton(v * R(0.16f, 0.30f), 1.1f), clair = Ton(v * 1.25f + 0.18f, 0.6f);
        if (Sort(0.45f * e * e)) (dos, ventre) = (ventre, Ton(v * 0.4f));   // à l'envers : dos pâle, ventre sombre

        Couche Mo(Motif m, Color c1, Color? c2, float taille, float densite, float etendue, float force, Effet effet = Effet.Mat, params string[] pieces)
        {
            var c = new Couche { Outil = Outil.Motif, Motif = m, C1 = c1, C2 = c2 ?? Colors.Black, Deux = c2 != null, Taille = taille, Densite = densite, Etendue = etendue, Force = force, Effet = effet, Graine = r.Next(1, 1000), Pieces = pieces }; l.Add(c); return c;
        }

        // Fond : la robe d'origine transparaît dessous. Plus couvrant hors de chez soi ou sur un mélange d'espèces.
        float f = (chezElle ? R(0.30f, 0.50f) : R(0.55f, 0.78f)) + 0.15f * e + (z == Zone.Neige ? 0.15f : 0f);
        Mo(Motif.Ventre, dos, ventre, 0.5f, R(0.35f, 0.65f), R(0.55f, 0.78f), Mathf.Min(f, 0.9f));

        var (proies, chasseurs) = Marques(z); var choix = regime switch { Regime.Herbivore => proies, Regime.Carnivore => chasseurs, _ => proies.Concat(chasseurs).ToArray() };
        float k = chasse ? R(0.65f, 0.92f) : R(0.50f, 0.80f); var lisse = Sort(0.3f * e) ? Effet.Luisant : Effet.Mat;
        void Marque(string nom)
        {
            switch (nom)
            {
                case "échine": Mo(Motif.Echine, Sort(0.25f + 0.4f * e) ? clair : sombre, null, 0.5f, R(0.18f, 0.5f), R(0.75f, 1f), k, lisse); break;
                case "chaussettes": Mo(Motif.Chaussettes, Sort(0.5f) ? clair : sombre, null, 0.5f, 0.5f, R(0.16f, 0.42f), k); break;
                case "extrémités": Mo(Motif.Extremites, sombre, null, 0.5f, R(0.3f, 0.6f), R(0.20f, 0.36f), k); break;
                case "masque": Mo(Motif.Masque, sombre, clair, R(0.2f, 0.42f), 0.5f, R(0.28f, 0.42f), k); break;
                case "faon": Mo(Motif.Taches, clair, null, R(0.04f, 0.16f), R(0.22f, 0.36f), R(0.45f, 0.65f), k); break;
                case "taches": Mo(Motif.Taches, sombre, null, R(0.10f, 0.34f), R(0.28f, 0.45f), R(0.7f, 0.95f), k); break;
                case "rosettes": Mo(Motif.Rosettes, sombre, Ton(v * 0.55f, 1.3f), R(0.2f, 0.5f), R(0.35f, 0.5f), R(0.75f, 0.95f), k); break;
                case "tigre": Mo(Motif.Tigre, sombre, null, R(0.3f, 0.6f), R(0.32f, 0.58f), R(0.55f, 0.85f), k, lisse); break;
                case "zèbre": Mo(Motif.Zebre, sombre, null, R(0.25f, 0.55f), R(0.35f, 0.55f), R(0.6f, 0.92f), k); break;
                case "okapi": Mo(Motif.Zebre, clair, null, R(0.2f, 0.4f), 0.45f, 1f, k, Effet.Mat, Slots.Arriere, Slots.Avant); break;
                case "girafe": Mo(Motif.Girafe, Ton(v * 0.5f, 1.3f), null, R(0.25f, 0.5f), R(0.55f, 0.75f), R(0.7f, 0.95f), k); break;
                case "marbrure": Mo(Motif.Marbrure, sombre, clair, R(0.3f, 0.6f), R(0.3f, 0.5f), R(0.7f, 1f), k * 0.7f, lisse); break;
                case "écailles": Mo(Motif.Ecailles, sombre, clair, R(0.25f, 0.6f), R(0.4f, 0.65f), 1f, k * 0.8f, lisse); break;
                case "pie": Mo(Motif.Pie, clair, null, R(0.3f, 0.7f), R(0.25f, 0.45f), R(0.8f, 1f), k); break;
                case "craquelures": Mo(Motif.Craquelures, z == Zone.Feu ? Ton(0.06f) : sombre, null, R(0.35f, 0.65f), R(0.10f, 0.2f), 1f, k); break;
            }
        }
        var marque = choix[r.Next(choix.Length)]; Marque(marque);
        if (Sort(0.12f + 0.45f * e) && choix[r.Next(choix.Length)] is var autre && autre != marque) Marque(autre);

        // Ce qui met mal à l'aise : un crâne peint, des membres de suie, des plaies, une gueule brune de sang séché.
        if (Sort(regime switch { Regime.Carnivore => 0.34f + 0.4f * e, Regime.Omnivore => 0.12f + 0.4f * e, _ => 0.2f * e }))
            switch (r.Next(e > 0.45f ? 5 : 4))
            {
                case 0: Mo(Motif.Masque, new Color(0.05f, 0.045f, 0.04f), Color.FromHsv(0.11f, 0.16f, R(0.55f, 0.70f)), R(0.45f, 0.62f), 0.5f, R(0.4f, 0.55f), 0.92f); break;
                case 1: Mo(Motif.Extremites, new Color(0.05f, 0.045f, 0.042f), null, 0.5f, R(0.5f, 0.75f), R(0.42f, 0.55f), 0.94f); break;
                case 2: Mo(Motif.Craquelures, Color.FromHsv(0.01f, 0.45f, 0.20f), null, R(0.6f, 0.9f), R(0.04f, 0.09f), R(0.7f, 1f), 0.8f, Effet.Cicatrice); break;
                case 3: Mo(Motif.Extremites, Color.FromHsv(0.01f, 0.68f, 0.17f), null, 0.5f, 0.45f, R(0.28f, 0.42f), 0.88f, Effet.Luisant, Slots.Tete, Slots.Bouche, Slots.PiedAvant); break;
                case 4: Mo(Motif.Pie, Color.FromHsv(0.01f, 0.55f, 0.22f), null, R(0.12f, 0.3f), R(0.18f, 0.3f), 0.95f, 0.85f, Effet.Usure); break;
            }

        // Lueurs : rares, petites, et seulement quand le monde s'y prête.
        if (Sort(Mathf.Max(0, e - 0.4f) * (chasse ? 0.75f : 0.4f) + (Biomes.Special(z) ? 0.07f : 0f)))
        {
            var feu = z switch { Zone.Feu => "c2461a", Zone.Soufre => "c49324", Zone.Cristal or Zone.Foudre => "7f93d0", Zone.Neige => "86b3c4", _ => new[] { "3f9a80", "8f9440", "9c4a22", "7d93a6" }[r.Next(4)] }; var lueur = Color.FromHtml(feu);
            if (z == Zone.Feu || Sort(0.3f)) Mo(Motif.Craquelures, lueur, null, R(0.4f, 0.7f), R(0.05f, 0.11f), 0.9f, 0.9f, Effet.Lueur);
            else if (Sort(0.5f)) Mo(Motif.Taches, lueur, null, R(0.0f, 0.12f), R(0.06f, 0.14f), R(0.25f, 0.45f), 0.85f, Effet.Lueur);
            else Mo(Motif.Echine, lueur, null, 0.5f, R(0.02f, 0.12f), R(0.6f, 0.95f), 0.9f, Effet.Lueur);
        }
        return l;
    }
}
