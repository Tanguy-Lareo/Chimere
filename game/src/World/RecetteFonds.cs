using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Contrôle des fonds marins, appelé par la recette du générateur.</summary>
public static class RecetteFonds
{
    public static void Controle(Planete p, Action<bool, string> V)
    {
        const int n = 9000; var alt = new float[n]; var mil = new Milieu[n];
        Parallel.For(0, n, i =>
        {
            float y = 1 - 2 * (i + 0.5f) / n, a = i * 2.39996f, r = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); float mer = p.Mer(d);
            alt[i] = 99f; if (mer < 0.15f) return;
            // Hauteur directe : demander l'altitude maillée calculerait toute la planète.
            float h = p.Hauteur(d); if (h > -1f) return; alt[i] = h; Span<float> w = stackalloc float[Biomes.Nb]; p.Poids(d, w, out _); var q = p.Parts(d, h, mer, w[(int)Zone.Lagon]);
            mil[i] = q.Ossuaire > 0.4f ? Milieu.Ossuaire : q.Varech > 0.4f ? Milieu.Varech : q.Recif > 0.4f ? Milieu.Recif : q.Herbier > 0.4f ? Milieu.Herbier : h < -44f ? Milieu.Abysse : h < -30f ? Milieu.Plaine : h < -16f ? Milieu.Talus : Milieu.Plateau;
        });
        var mer = alt.Where(h => h < 90f).OrderBy(h => h).ToArray(); if (mer.Length == 0) { V(false, "aucune mer"); return; }
        float Q(float f) => mer[(int)((mer.Length - 1) * f)]; float vaste = mer.Length / (float)n; string Part(Milieu m) => $"{m} {100f * mil.Count(x => x == m) / mer.Length:0} %";
        GD.Print($"[fonds] {p.Param.Nom} : {vaste * 100:0} % de mer, fond {mer[0]:0} m, décile {Q(0.1f):0}, médiane {Q(0.5f):0}, haut {Q(0.9f):0} ; {string.Join(", ", new[] { Milieu.Plateau, Milieu.Herbier, Milieu.Recif, Milieu.Varech, Milieu.Talus, Milieu.Plaine, Milieu.Abysse, Milieu.Ossuaire }.Select(Part))} ; {p.Fosses.Count} fosse(s), {p.Ossuaires.Count} ossuaire(s), {p.NidsMarins.Count} nids {string.Join(" ", p.NidsMarins.GroupBy(x => x.Habitant).Select(g => $"{g.Count()} {g.Key}"))}");
        if (vaste < 0.2f) return;   // planète presque sèche : ses mers restent de grands lacs
        V(Q(0.25f) < -30f, $"mer peu profonde ({Q(0.25f):0} m au quart le plus creux)"); V(p.Fosses.Count > 0 && mer[0] < -52f, $"pas de fosse noire ({mer[0]:0} m)"); V(p.Ossuaires.Count > 0, "aucun ossuaire marin");
        V(mil.Count(x => x is Milieu.Varech or Milieu.Recif or Milieu.Herbier) > mer.Length * 0.06f, "fonds côtiers sans vie"); V(p.NidsMarins.Count >= 8, $"{p.NidsMarins.Count} nids marins");
        foreach (var f in p.Fosses) { float h = p.Hauteur(f.Plan.Dir), b = p.Hauteur(f.Plan.De(new Vector2(-f.Axe.Y, f.Axe.X) * f.Largeur * 2.2f)); V(h < -55f && b > h + 8f, $"fosse de {f.Nom} : {h:0} m au creux, {b:0} m au bord"); }
        foreach (var x in p.NidsMarins) if (p.Hauteur(x.Dir) > -2f) { V(false, "nid marin hors de l'eau"); break; }
    }
}
