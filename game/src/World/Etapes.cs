using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>De l'eau douce, là où il n'y en avait pas : une cuvette noire dans la cendre, le soufre ou le sable.</summary>
public readonly record struct Suintement(Vector3 Dir, float Eau, float Bord);

/// <summary>
/// Ce qui rend une planète praticable à pied sans la rendre douce : des points d'eau dans les pays qui assoiffent, et quelques lieux
/// de plus autour du premier nid. Tout est posé en dernier : ce qui existait déjà garde son rang et sa place. Réglages : Core/Rythme.cs.
/// </summary>
public partial class Planete
{
    public readonly List<Suintement> Suintements = new();
    const float FondSuintement = -1.0f;
    /// <summary>Rang du premier lieu ajouté autour du nid : eux seuls le suivent dans la liste.</summary>
    public int PremiereEtape { get; private set; }

    /// <summary>Des lieux de plus entre le nid et le large : sans eux, les deux tiers des lieux demandés sont à plus de six cents mètres.</summary>
    void PlaceEtapes()
    {
        PremiereEtape = Lieux.Count; Couronne(new Random(_g * 13 + 907), Rythme.LieuxProches, Rythme.ProcheDe, Rythme.ProcheA, Rythme.ProcheEcart);
    }

    /// <summary>Et quelques-uns au-delà, pour les derniers âges, quand tout ce qui entoure le nid est vu. Après les points d'eau : ni eux ni aucun lieu n'y perdent leur place.</summary>
    void PlaceEtapesLointaines() => Couronne(new Random(_g * 17 + 409), Rythme.LieuxSuivants, Rythme.SuivantDe, Rythme.SuivantA, Rythme.SuivantEcarts);

    /// <summary>Tant de lieux à terre entre deux distances du nid, là où le terrain s'y prête. Plusieurs écarts : les plus grands vides d'abord.</summary>
    void Couronne(Random r, int combien, float de, float a1, params float[] ecarts)
    {
        var compte = new int[Enum.GetValues<GenreMystere>().Length]; foreach (var l in Lieux) if (l.Merveille == null && !l.Marin) compte[(int)l.Genre]++;
        // Où le vide est grand, on est moins difficile sur le terrain : le lieu aplanit sa pente, et dans un marais il fait son îlot. Pas dans un lagon : ni eau douce ni herbe, on n'y attire personne de plus.
        var b = Base(Depart); int pose = 0; bool vides = ecarts.Length > 1; float pire = vides ? 7f : 4f;
        foreach (float ecart in ecarts) for (int e = 0; e < 700 && pose < combien; e++)
        {
            float a = (float)r.NextDouble() * Mathf.Tau, loin = Mathf.Lerp(de, a1, Mathf.Sqrt((float)r.NextDouble()));
            var d = (Depart * Mathf.Cos(loin / Rayon) + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * Mathf.Sin(loin / Rayon)).Normalized(); int ir = Regions.IndexOf(RegionAt(d)); var z = Regions[ir].Zone;
            float h = Brute(d); if (vides && z == Zone.Lagon) continue; if (vides && z == Zone.Marais && h is > -0.8f and < 0.9f) h = 0.9f; if (h < 0.9f || h > 24f || Mer(d) > 0.02f || Merveilles.Pres(d, 45f) || Massifs.Any(m => m.Plan.Dir.DistanceTo(d) * Rayon < m.A * 1.12f + 62f)) continue;
            Span<float> w = stackalloc float[Biomes.Nb]; Poids(d, w, out _); if (w[(int)z] < (vides ? 0.6f : 0.8f)) continue;
            var genres = Enum.GetValues<GenreMystere>().Where(g => Mysteres.Biomes(g).Contains(z) || Mysteres.Biomes(g).Contains(Parent(z))).OrderBy(g => compte[(int)g] + r.NextDouble() * 0.9).ToArray(); if (genres.Length == 0) continue;
            float emprise = Emprises[(int)genres[0]]; if (Danger(d) < emprise * 1.9f + 2f || Lieux.Any(o => o.Dir.DistanceTo(d) * Rayon < Mathf.Max(ecart, (o.Emprise + emprise) * 1.9f + 1f)) || Suintements.Any(s => s.Dir.DistanceTo(d) * Rayon < emprise * 1.9f + s.Bord + 4f)) continue;
            float pente = 0; for (int c = 0; c < 6; c++) pente = Mathf.Max(pente, Mathf.Abs(Brute((d + (b.X * Mathf.Cos(c * 1.047f) + b.Z * Mathf.Sin(c * 1.047f)) * 12f / Rayon).Normalized()) - h)); if (pente > pire) continue;
            compte[(int)genres[0]]++; pose++; int graine = r.Next(); var rn = new Random(graine); string nom = Mysteres.Nom(genres[0], rn); for (int t = 0; t < 30 && Lieux.Any(l => l.Nom == nom); t++) nom = Mysteres.Nom(genres[0], rn);
            Lieux.Add(new Lieu { Id = Lieux.Count, Graine = graine, Genre = genres[0], Dir = d, Altitude = h, Emprise = emprise, Region = ir, Nom = nom, Recit = Mysteres.Recit(genres[0], rn) });
        }
    }

    /// <summary>Un pays qui assoiffe a toujours de l'eau quelque part, mais loin et bas : jamais plus d'EcartEau mètres sans une mare, si le terrain s'y prête.</summary>
    void PlaceSuintements()
    {
        int n = Mathf.RoundToInt(4 * Mathf.Pi * Rayon * Rayon / 600f); var secs = new List<(Vector3 d, float h)>(); var eaux = new List<Vector3>(); float ecart = Rythme.EcartEau / Rayon; Span<float> w = stackalloc float[Biomes.Nb];
        for (int i = 0; i < n; i++)
        {
            var d = Fibonacci(i, n); if (Mer(d) > 0.02f) continue; Poids(d, w, out _); float soif = 0; for (int k = 0; k < Biomes.Nb; k++) soif += w[k] * Biomes.Tous[k].Soif; bool sec = soif > 1.3f; float h = Hauteur(d);
            if (h < -0.3f && w[(int)Zone.Lagon] < 0.5f) eaux.Add(d); else if (sec && h is > 0.4f and < 7f) secs.Add((d, h));
        }
        // Les plus bas d'abord : l'eau descend. Entre les grandes dunes, rien n'est assez plat pour cela : là où il n'y a toujours rien à la ronde, elle se cache au pied d'une dune, ouverte d'un seul côté.
        var bas = secs.OrderBy(x => Mathf.Round(x.h)).ToList();
        foreach (var (d, h) in bas) Pose(d, h, ecart, false); foreach (var (d, h) in bas) Pose(d, h, ecart * 1.25f, true);
        void Pose(Vector3 d, float h, float loin, bool dunes)
        {
            if (eaux.Any(o => o.DistanceTo(d) < loin)) return; float eau = 5.5f, bord = eau + (h - FondSuintement) * 3.4f + 2f;
            if (d.DistanceTo(Depart) * Rayon < bord + 30f || Danger(d) < bord + 8f || Merveilles.Pres(d, bord + 6f) || Lieux.Any(l => l.Dir.DistanceTo(d) * Rayon < l.Emprise * 1.9f + bord + 4f) || Massifs.Any(m => m.Plan.Dir.DistanceTo(d) * Rayon < m.Portee + bord)) return;
            // Ni rivage, ni falaise au bord : la cuvette descend en pente douce, on en ressort de tous côtés, ou d'un bon tiers du tour entre les dunes.
            var b = Base(d); int suite = 0, mieux = 0; for (int k = 0; k < (dunes ? 24 : 12); k++) { float a = k * Mathf.Tau / 12; var q = (d * Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * bord * (k % 2 == 0 ? 1f : 0.55f)).Normalized(); float hq = Hauteur(q); if (Mer(q) >= 0.01f || hq <= 0.3f || hq >= h + (dunes ? 6.5f : 2.5f)) return; suite = hq < h + 2.5f ? suite + 1 : 0; mieux = Mathf.Max(mieux, suite); }
            if (mieux < 5) return; Suintements.Add(new(d, eau, bord)); eaux.Add(d);
        }
    }

    float Suinte(in Suintement s, Vector3 d, float h) { float e = d.DistanceTo(s.Dir) * Rayon; return e >= s.Bord ? h : Mathf.Lerp(FondSuintement, h, Bruit.Lisse(s.Eau * 0.6f, s.Bord, e)); }
}
