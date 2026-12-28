using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Garde-fou de la peau : deux pièces qui se traversaient au moment de la soudure partagent une peau, qui se tend en nappe dès que l'une
/// bouge (pattes étirées vers une queue inclinée). On compare chaque triangle entre la pose de soudure et la pose donnée.
/// E2E.tscn -- --peaux : le tableau de toute la famille ; --peaux=loup+queue@1.6^-35,… : ces bêtes-là.
/// </summary>
public static class Peaux
{
    /// <summary>Peau tendue d'une bête : surface étirée (part de la peau, pour mille), et entre quelles pièces.</summary>
    public static (float part, string entre) Mesure(Creature c)
    {
        if (c.Living?.Mesh?.Mesh is not { } mesh) return (0, "");
        var pose = c.Living.Pose(); float tendue = 0, tout = 0; var qui = new Dictionary<string, float>(); float grand = 0.05f * Mathf.Max(c.BodyLength, c.TopHeight);
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            if (c.Living.Surfaces[s].hard) continue;
            var a = mesh.SurfaceGetArrays(s); var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var os = a[(int)Mesh.ArrayType.Bones].AsInt32Array(); var w = a[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            var q = new Vector3[p.Length];
            for (int i = 0; i < p.Length; i++) for (int k = 0; k < 4; k++) if (w[4 * i + k] > 0) q[i] += w[4 * i + k] * (pose[os[4 * i + k]] * p[i]);
            int Chef(int i) { int m = 0; for (int k = 1; k < 4; k++) if (w[4 * i + k] > w[4 * i + m]) m = k; return os[4 * i + m]; }
            var face = a[(int)Mesh.ArrayType.Custom1].AsFloat32Array(); string cle = Membre(c.Living.Surfaces[s].key);
            for (int t = 0; t + 2 < p.Length; t += 3)
            {
                float aire = 0.5f * (q[t + 1] - q[t]).Cross(q[t + 2] - q[t]).Length(); tout += aire;
                // Mèche d'un membre plantée sur un autre : elle s'en va avec lui.
                if (face[4 * t + 3] >= (float)SoftNormals.Matter.Poil && cle != "" && Membre(c.Living.PieceDe(Chef(t))) is { Length: > 0 } sur && sur != cle)
                { tendue += aire; string m = $"mèche {cle} sur {sur}"; qui[m] = qui.GetValueOrDefault(m) + aire; continue; }
                float pire = 0; int x = t, y = t;
                for (int j = 0; j < 3; j++) { int i0 = t + j, i1 = t + (j + 1) % 3; float l = q[i0].DistanceTo(q[i1]), r = l / Mathf.Max(0.004f, p[i0].DistanceTo(p[i1])); if (l > grand && r > pire) (pire, x, y) = (r, i0, i1); }
                if (pire < 2.2f) continue;
                tendue += aire; var noms = new[] { c.Living.PieceDe(Chef(x)), c.Living.PieceDe(Chef(y)) }.OrderBy(n => n).Distinct(); string nom = string.Join("/", noms); qui[nom] = qui.GetValueOrDefault(nom) + aire;
            }
        }
        return (1000f * tendue / Mathf.Max(1e-4f, tout), string.Join(", ", qui.OrderByDescending(v => v.Value).Take(3).Select(v => v.Key)));
    }

    /// <summary>Membre auquel appartient une pièce (le pied compte avec sa patte) ; vide pour le tronc, la tête et le reste.</summary>
    static string Membre(string cle)
    {
        bool droite = cle.EndsWith("_R"); string k = droite ? cle[..^2] : cle; if (k is Slots.PiedAvant or Slots.PiedMilieu or Slots.PiedArriere) k = Slots.LegOf(k);
        return k == Slots.Queue || Slots.IsLeg(k) ? k + (droite ? "_R" : "") : "";
    }

    /// <summary>Tailles et angles poussés, pièce par pièce, sur des bêtes de gabarits différents.</summary>
    public static IEnumerable<string> Famille()
    {
        var gestes = new[] { "queue@1.6", "queue@2.5", "queue@1.6^-35", "queue@2.5^-60", "queue^40", "queue@1.6^0_70", "cou^-35", "cou^40", "cou^0_45", "cou@1.8^-30", "tete@3", "tete@2.5^-30", "tete@2.5^30", "tete@2^0_50",
            "avant@2", "avant@1.6^30", "avant@1.6^-40", "avant^0_0_-35", "arriere@2", "arriere@1.6^35", "arriere@1.6^-40", "corps@0.5", "corps@2", "pattes@0.5", "dos=28_28_-20_-20", "dos=-20_-20_28_28" };
        foreach (var a in PartRegistry.Animals) yield return a;
        foreach (var a in new[] { "loup", "ours", "gorille", "crocodile", "dromadaire", "lion", "corbeau", "tortue" }) foreach (var g in gestes) yield return $"{a}+{g}";
        foreach (var a in new[] { "poney_dresse", "crocodile_dresse" }) yield return a;
        foreach (var g in new[] { "avant^-60", "avant^40", "avant^0_0_30", "avant@1.8", "avant@1.8^-50" }) yield return $"gorille+dos=0_6_28_26+{g}";
    }

    /// <summary>
    /// Témoins de l'E2E : ce que chacun peut avoir de peau étirée (‰). Une cuisse doublée étire un peu le ventre qui la porte, sans que
    /// rien ne se voie ; avant la soudure en couches, ces mêmes bêtes dépassaient 25 à 213 ‰ et des nappes les traversaient.
    /// </summary>
    static readonly (string nom, float max)[] Temoins =
    {
        ("loup+queue@1.6^-35", 6), ("loup+queue@2.5^-60", 11), ("dromadaire+avant@2", 6), ("dromadaire+arriere@2", 20), ("loup+arriere@2", 35),
        ("ours+arriere@2", 18), ("gorille+dos=0_6_28_26+avant^0_0_30", 10), ("gorille+dos=0_6_28_26+avant^40", 6),
    };

    public static List<string> Alertes()
    {
        var l = new List<string>();
        foreach (var (nom, max) in PartRegistry.Animals.Select(a => (a, 0.5f)).Concat(Temoins))
        {
            var c = CreatureAssembler.Build(Exemples.Get(nom), animated: false); var (part, entre) = Mesure(c); c.Free();
            if (part > max) l.Add($"{nom} : {part:0.0} ‰ de peau tendue ({entre}), {max:0.0} au plus");
        }
        return l;
    }

    public static void Publie(IEnumerable<string> noms)
    {
        int n = 0, mal = 0;
        foreach (var nom in noms ?? Famille())
        {
            var c = CreatureAssembler.Build(Exemples.Get(nom), animated: false); var (part, entre) = Mesure(c); c.Free(); n++;
            if (part > 0.5f) { mal++; GD.Print($"[peaux] {part,6:0.0} ‰ {nom} : {entre}"); }
        }
        GD.Print($"[peaux] terminé, {mal} peau(x) tendue(s) sur {n}");
    }
}
