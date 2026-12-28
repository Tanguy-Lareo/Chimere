using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Teintes proposées par l'atelier, et robes complètes : des couches ordinaires, que l'on reprend ensuite une à une.</summary>
public static class RobesPretes
{
    /// <summary>Nuancier : terres, cendres, ocres, sangs, eaux et mousses. Rien de vif, sauf les quatre dernières, pour les lueurs.</summary>
    public static readonly Color[] Nuancier = new[]
    {
        "0e0c0b", "1d1916", "2f2822", "463c33", "655a4e", "8a7f70", "b0a591", "d3c9b5",
        "1f120b", "3a2113", "57321a", "754722", "93622f", "ad8247", "c4a06b", "d9c097",
        "280b0a", "47130f", "6a1f16", "8a3a22", "3a2430", "57404e", "786672", "9a8b90",
        "121a1c", "22302f", "33463f", "4c5c44", "6c7350", "8d8f68", "2b3a4a", "4d6170",
        "e0561a", "d9a024", "4fc4a4", "7f9bd8",
    }.Select(h => Color.FromHtml(h)).ToArray();

    static Color T(string h) => Color.FromHtml(h);
    static Couche Pot(string c, float force = 1f, Matieres sur = Matieres.Robe, Effet effet = Effet.Mat) => new() { Outil = Outil.Pot, C1 = T(c), Force = force, Sur = sur, Effet = effet };
    static Couche Mo(Motif m, string c1, string c2 = null, float taille = 0.5f, float densite = 0.5f, float etendue = 0.6f, float force = 1f, Effet effet = Effet.Mat, int graine = 0, Matieres sur = Matieres.Robe)
        => new() { Outil = Outil.Motif, Motif = m, C1 = T(c1), C2 = c2 == null ? Colors.Black : T(c2), Deux = c2 != null, Taille = taille, Densite = densite, Etendue = etendue, Force = force, Effet = effet, Graine = graine, Sur = sur };

    public static readonly (string Nom, Couche[] Couches)[] Toutes =
    {
        ("Tigre", new[] { Mo(Motif.Ventre, "74401b", "bfae90", densite: 0.45f, etendue: 0.70f), Mo(Motif.Tigre, "130d0a", taille: 0.42f, densite: 0.52f, etendue: 0.84f), Mo(Motif.Masque, "130d0a", "a8977a", taille: 0.28f, etendue: 0.34f) }),
        ("Zèbre", new[] { Pot("bdb29c"), Mo(Motif.Zebre, "15110f", taille: 0.40f, densite: 0.58f, etendue: 0.92f), Mo(Motif.Masque, "15110f", "1d1814", taille: 0.18f, etendue: 0.36f), Mo(Motif.Chaussettes, "1d1814", etendue: 0.14f) }),
        ("Panthère", new[] { Mo(Motif.Ventre, "7d5528", "bda988", densite: 0.55f, etendue: 0.72f), Mo(Motif.Rosettes, "150f0b", "57361a", taille: 0.24f, densite: 0.42f, etendue: 0.95f), Mo(Motif.Extremites, "1c140f", densite: 0.35f, etendue: 0.22f) }),
        ("Réticulée", new[] { Pot("b39a70"), Mo(Motif.Girafe, "4d2815", taille: 0.40f, densite: 0.70f, etendue: 0.92f), Mo(Motif.Extremites, "2a1a11", densite: 0.4f, etendue: 0.25f) }),
        ("Noir et braise", new[] { Pot("141110"), Mo(Motif.Ecailles, "0b0909", "2c2320", taille: 0.5f, densite: 0.6f, etendue: 1f), Mo(Motif.Craquelures, "d8480f", taille: 0.42f, densite: 0.13f, etendue: 0.95f, effet: Effet.Lueur), Pot("1c1513", 0.85f, Matieres.Corne, Effet.Luisant) }),
        ("Vipère", new[] { Mo(Motif.Ventre, "55543a", "8f8a66", densite: 0.35f, etendue: 0.72f), Mo(Motif.Ecailles, "3a3a26", "6f6c49", taille: 0.4f, densite: 0.55f, etendue: 1f), Mo(Motif.Tigre, "1b1912", taille: 0.30f, densite: 0.72f, etendue: 0.52f), Mo(Motif.Echine, "1b1912", densite: 0.42f, etendue: 1f), Mo(Motif.Masque, "1b1912", taille: 0.35f) }),
        ("Ossements", new[] { Pot("a3977f"), Mo(Motif.Marbrure, "6b5f4f", "b8ac93", taille: 0.45f, densite: 0.45f, etendue: 1f, force: 0.75f), Mo(Motif.Masque, "0e0b0a", "1f1815", taille: 0.62f, etendue: 0.20f), Mo(Motif.Craquelures, "2b221c", taille: 0.62f, densite: 0.30f, etendue: 1f), Mo(Motif.Chaussettes, "2b221c", etendue: 0.42f) }),
        ("Mantelée", new[] { Pot("3a342e"), Mo(Motif.Ventre, "161416", "8b8478", densite: 0.18f, etendue: 0.44f), Mo(Motif.Echine, "a59c8b", densite: 0.62f, etendue: 1f), Mo(Motif.Masque, "161416", "8b8478", taille: 0.5f, etendue: 0.3f), Mo(Motif.Chaussettes, "161416", etendue: 0.62f) }),
        ("Charogne", new[] { Pot("4a3a33"), Mo(Motif.Marbrure, "2a1c1a", "6d5648", taille: 0.5f, densite: 0.55f, etendue: 1f), Mo(Motif.Pie, "47130f", taille: 0.22f, densite: 0.38f, etendue: 0.9f, effet: Effet.Usure), Mo(Motif.Craquelures, "280b0a", taille: 0.4f, densite: 0.3f, etendue: 1f), Mo(Motif.Extremites, "17100f", densite: 0.5f, etendue: 0.42f) }),
    };

    public static Couche[] Get(string nom) => Toutes.FirstOrDefault(r => string.Equals(r.Nom, nom, StringComparison.OrdinalIgnoreCase)).Couches ?? Array.Empty<Couche>();
}
