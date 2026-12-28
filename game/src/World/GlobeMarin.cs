using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>Fonds marins dans la scène : la fumée noire des sources chaudes, posée à l'approche et reprise au départ.</summary>
public partial class Globe
{
    const float PorteeSources = 170f;
    readonly Dictionary<(int, int), Node3D> _sources = new();

    void SuitSources()
    {
        var haut = _inv * Vector3.Up; Transform3D Pied(Vector3 d, float alt) => new(Planete.Base(d), d * (_r + alt));
        for (int i = 0; i < P.Fosses.Count; i++) for (int k = 0; k < P.Fosses[i].Sources.Count; k++)
        {
            var (dir, force) = P.Fosses[i].Sources[k]; bool pres = dir.Dot(haut) > Mathf.Cos(PorteeSources / _r); bool la = _sources.TryGetValue((i, k), out var n);
            if (la && !pres) { n.QueueFree(); _sources.Remove((i, k)); }
            if (la || !pres) continue;
            // Encre qui bouillonne au sortir de la bouche, puis traîne en nappe grise ; une lueur de forge à la base.
            float a = P.Altitude(dir); n = new Node3D { Name = $"Source{i}_{k}" }; var t = Pied(dir, a + 3.6f * force);
            n.AddChild(Panache(t, 40, 22f * force, 3.4f * force, 0.10f, 0.28f, 13f, 0.9f, new Color(0.012f, 0.012f, 0.014f), new Color(0.15f, 0.155f, 0.16f), new Color(1f, 0.30f, 0.06f, 0.38f), PorteeSources, 0.25f, 0.45f));
            for (int q = 0; q < 2; q++) { float g = q * 2.6f + i; var pl = new Plan(dir, _r); var d = pl.De(new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * 4.4f); n.AddChild(Panache(Pied(d, P.Altitude(d) + 1.6f), 14, 9f * force, 1.5f * force, 0.12f, 0.35f, 8f, 0.7f, new Color(0.02f, 0.02f, 0.023f), new Color(0.17f, 0.175f, 0.18f), new Color(1f, 0.30f, 0.06f, 0.3f), 90f)); }
            // Après le voile de l'eau (rang 7), sinon il les recouvre.
            foreach (var q in n.GetChildren()) ((MultiMeshInstance3D)q).MaterialOverride.RenderPriority = 8;
            AddChild(n); _sources[(i, k)] = n;
        }
    }
}
