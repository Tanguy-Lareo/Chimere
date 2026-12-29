using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>« --volet=acces » : on marche droit vers un lieu, de douze côtés, sans contourner ; bloquée, la bête saute. « --lieu=nom » : un seul, sinon un de chaque genre.</summary>
public static class EssaisAcces
{
    // Un cratère ou un puits peut n'être ouvert que d'un côté : il en faut deux sur cinq, sans quoi le lieu semble fermé.
    const float Depart = 38f;

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        string nom = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--lieu="))?[7..]; var g = m.Globe; var j = m.Joueur;
        var lieux = g.P.Lieux.Where(l => !l.Marin && l.Merveille == null && l.Fond == null); lieux = nom != null ? lieux.Where(l => l.Nom.Contains(nom)) : lieux.GroupBy(l => l.Genre).Select(k => k.First());
        foreach (var l in lieux.ToList())
        {
            int vus = 0, cotes = 0; var rates = new List<string>();
            for (int k = 0; k < 12; k++)
            {
                m.Exploration.Carnet.Lieux.Remove(l.Id); m.Aventure?.Lieux.Remove(l.Id); g.Rejoint(l.Dir); j.Voulu = Vector3.Zero; float a = Mathf.Tau * k / 12;
                j.Place(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Depart, 0); await images(k == 0 ? 90 : 20);
                var c = g.Coeur(l); if (m.Sol.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z) < m.Sol.Eau(j.GlobalPosition.X, j.GlobalPosition.Z) - 0.8f) continue;   // départ dans l'eau : ce n'est pas un chemin
                cotes++; bool ok = false; float mieux = 99, nage = 0, avant = 99;
                for (int i = 0; i < 900 && !ok; i++)
                {
                    if (m.Survie != null) m.Survie.Endurance = m.Survie.EnduranceMax;
                    c = g.Coeur(l); var d = c - j.GlobalPosition; d.Y = 0; mieux = Mathf.Min(mieux, d.Length()); if (j.Nage) nage += 1 / 60f; j.Voulu = d.Normalized();
                    if (i % 45 == 0) { j.ToucheSaut = !j.Nage && avant - d.Length() < 1f; avant = d.Length(); } else if (i % 45 == 6) j.ToucheSaut = false;
                    await images(1);
                    ok = g.Touche(j.GlobalPosition, 6f, new HashSet<int>(g.P.Lieux.Where(x => x.Id != l.Id).Select(x => x.Id))) == l;
                }
                if (ok) vus++; else rates.Add($"{k * 30}° arrêtée à {mieux:0.0} m, cœur {c.Y - j.GlobalPosition.Y:0.0} m plus haut{(nage > 1 ? $", {nage:0} s à la nage" : "")}");
            }
            j.Voulu = Vector3.Zero; j.ToucheSaut = false; controle($"accès « {l.Nom} »", cotes == 0 || vus >= cotes * 0.4f, $"{l.Genre}, {vus} côtés sur {cotes} ; {string.Join(" | ", rates.Take(5))}");
        }
    }

    /// <summary>« --volet=berges » : posée dans l'eau au pied d'une berge raide, la bête de terre pousse droit devant, sans sauter. Elle doit en sortir.</summary>
    public static async Task Berges(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var j = m.Joueur; var sol = m.Sol; int vues = 0, sorties = 0; var rates = new List<string>();
        foreach (var l in g.P.Lieux.Where(l => !l.Marin && l.Merveille == null && l.Fond == null).ToList())
        {
            if (vues >= 16) break; g.Rejoint(l.Dir); j.Voulu = Vector3.Zero; j.Place(new Vector3(0, 0, 0), 0); await images(60); int ici = 0;
            for (float x = -90; x <= 90 && ici < 2; x += 3) for (float z = -90; z <= 90 && ici < 2; z += 3)
            {
                float h = sol.HeightAt(x, z), eau = sol.Eau(x, z); if (eau - h is < 0.6f or > 1.8f) continue;
                for (int k = 0; k < 8 && ici < 2; k++)
                {
                    var d = new Vector3(Mathf.Sin(Mathf.Tau * k / 8), 0, Mathf.Cos(Mathf.Tau * k / 8)); float H(float s) => sol.HeightAt(x + d.X * s, z + d.Z * s);
                    float haut = H(3) - eau, raide = Mathf.Max(H(1) - h, Mathf.Max(H(2) - H(1), H(3) - H(2))); if (raide < 1.2f || haut is < 0.4f or > 1.6f || H(5) < eau + 0.3f) continue;
                    ici++; vues++; j.Voulu = Vector3.Zero; j.Place(new Vector3(x, 0, z), Mathf.Atan2(d.X, d.Z)); await images(20); bool ok = false; int sec = 0;
                    var de = j.GlobalPosition; float niveau = sol.Eau(de.X, de.Z);   // la planète s'est recentrée sur la bête : le niveau se relève ici, pas avant
                    for (int i = 0; i < 480 && !ok; i++) { if (m.Survie != null) m.Survie.Endurance = m.Survie.EnduranceMax; j.Voulu = d; await images(1); sec = !j.Nage && j.ProfondeurEau <= 0 && j.GlobalPosition.Y > niveau + haut - 0.3f ? sec + 1 : 0; ok = sec >= 45; }   // en haut de la berge, et elle y reste
                    if (ok) sorties++; else rates.Add($"{l.Nom} ({x:0}, {z:0}) berge à {haut:0.0} m sur l'eau, marche {raide:0.0}, encore {j.ProfondeurEau:0.0} m d'eau, {(j.GlobalPosition - de).Length():0.0} m plus loin, {j.GlobalPosition.Y - niveau:0.0} m sur l'eau"); break;
                }
            }
        }
        j.Voulu = Vector3.Zero; controle("sortir de l'eau par une berge raide", vues > 0 && sorties >= vues * 0.9f, $"{sorties} sur {vues} ; {string.Join(" | ", rates.Take(8))}");
    }
}
