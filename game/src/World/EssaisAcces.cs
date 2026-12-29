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
}
