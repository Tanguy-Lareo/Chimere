using System;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Empreinte d'une planète, au bit près : « --recette --empreinte ». Deux programmes qui rendent la même créent le même monde ; sert
/// à accélérer le générateur sans rien y changer. Le relief est lu avant les éboulis des cuvettes, et ceux-ci sont comptés à part.
/// </summary>
public static class Empreinte
{
    static ulong _h; static void Mets(float x) { _h = (_h ^ BitConverter.SingleToUInt32Bits(x)) * 1099511628211UL; } static void Mets(Vector3 v) { Mets(v.X); Mets(v.Y); Mets(v.Z); }

    public static string De(Planete p)
    {
        _h = 14695981039346656037UL; foreach (var q in p.Regions) { Mets(q.Dir); Mets((int)q.Zone); } Mets(p.Depart);
        foreach (var l in p.Lieux) { Mets(l.Dir); Mets(l.Altitude); Mets(l.Emprise); Mets(l.Graine); foreach (char c in l.Nom) Mets(c); }
        foreach (var m in p.Massifs) { foreach (var g in m.Galeries) foreach (var q in g.P) { Mets(q.X); Mets(q.Y); } foreach (var s in m.Salles) { Mets(s.P.X); Mets(s.P.Y); Mets(s.R); } foreach (var e in m.Entrees) Mets(e.Dir); }
        foreach (var c in p.Contrees) { foreach (var n in c.Nappes) Mets(n.Niveau); foreach (var g in c.Geysers) Mets(g.Dir); }
        ulong plan = _h; _h = 14695981039346656037UL; var r = new Random(p.Param.Graine); Span<float> w = stackalloc float[Biomes.Nb]; int nb = 0; ulong t0 = Sauvages.Depart();
        // Autour du départ, des lieux et des merveilles, puis partout.
        var ou = p.Lieux.Select(l => l.Dir).Append(p.Depart).Concat(Enumerable.Range(0, 260).Select(_ => new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f).Normalized())).ToList();
        foreach (var d in ou)
        {
            p.Maille(d, out int f, out float x, out float y);
            for (int k = 0; k < 60; k++) { int i = Mathf.Clamp((int)x + r.Next(-40, 41), 0, p.N), j = Mathf.Clamp((int)y + r.Next(-40, 41), 0, p.N); Mets(p.Calcule(f, i, j)); nb++; }
        }
        ulong t1 = Sauvages.Depart();
        foreach (var d0 in ou) for (int k = 0; k < 20; k++)
        {
            var d = (d0 + new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f) * 0.15f).Normalized(); int reg = p.Poids(d, w, out float dist); Mets(reg); Mets(dist); foreach (float x in w) Mets(x);
            Mets(p.Mer(d)); Mets(p.Sentier(d)); Mets(p.Danger(d)); var c = p.Couleur(d * (p.Rayon + 3f + k), w, p.Mer(d), p.Sentier(d), d, 1f); Mets(c.R); Mets(c.G); Mets(c.B); Mets(c.A);
        }
        return $"plan {plan:x16} champs {_h:x16} ; {(t1 - t0) / (double)nb:0.00} µs par sommet";
    }
}
