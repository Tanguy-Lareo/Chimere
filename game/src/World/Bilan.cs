using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// Poids de l'image, sans affichage : « --essai --volet=bilan [--detail] ». Compte ce que la caméra enverrait à la carte
/// graphique, milieu par milieu : triangles, ombres portées, appels de dessin, et qui en est la cause.
/// </summary>
public static class Bilan
{
    /// <summary>Plafond visé, ombres comprises, dans l'eau comme à terre.</summary>
    public const int Plafond = 1_200_000;

    public record struct Poids(long Image, long Ombre, int Appels) { public long Total => Image + Ombre; }

    static Dictionary<Rid, string> _noms;
    static void Nomme(Catalogue c)
    {
        _noms = new(); foreach (var f in typeof(Catalogue).GetFields()) if (f.GetValue(c) is int[] ids) { foreach (int i in ids) for (int k = 0; k < 5; k++) foreach (var m in c.Tous[i].Formes(k)) _noms[m.GetRid()] = f.Name; var t = ids.Select(i => (b: (c.Tous[i].Bois?.V.Count ?? 0) / 3, f: (c.Tous[i].Feuilles?.V.Count ?? 0) / 3, l: (c.Tous[i].Lueur?.V.Count ?? 0) / 3)).ToArray(); GD.Print($"[bilan]   {f.Name,-16} bois {t.Average(x => x.b):0} feuilles {t.Average(x => x.f):0} lueur {t.Average(x => x.l):0}, moyen {ids.Average(i => Poi(c.Tous[i], 1)):0}, loin {ids.Average(i => Poi(c.Tous[i], 2)):0} (de {c.Tous[ids[0]].D0:0} à {c.Tous[ids[0]].D1:0} m), portée {c.Tous[ids[0]].Portee:0}, ombre {c.Tous[ids[0]].Ombre}"); }
    }

    static float Poi(Modele m, int k) { float n = 0; foreach (var f in new[] { m.Bois, m.Feuilles, m.Lueur }) if (f != null) n += (k == 1 ? f.Moyen ?? f : f.Loin ?? f).Triangles; return n; }

    static readonly float[] Coupes = { 0.3f, 10f, 20f, 50f, 100f };

    public static Poids Compte(Monde m, Dictionary<string, long> par = null)
    {
        var cam = m.Cam;  var o = cam.GlobalPosition; var av = -cam.GlobalBasis.Z; var soleil = m.Ambiance.Soleil.GlobalBasis.Z; long im = 0, om = 0; int ap = 0;
        // Sphères qui enferment chaque tranche de l'ombre du soleil.
        float tv = Mathf.Tan(Mathf.DegToRad(cam.Fov) * 0.5f), th = tv * 16f / 9f, k2 = tv * tv + th * th; var tr = new (Vector3 c, float r)[4]; var plans = Cone(cam.GlobalTransform, tv, th);
        for (int i = 0; i < 4; i++) { float a = Coupes[i], b = Coupes[i + 1], z = Mathf.Min(b, (a + b) * 0.5f * (1 + k2)); tr[i] = (o + av * z, Mathf.Sqrt((b - z) * (b - z) + b * b * k2)); }
        void Visite(Node n)
        {
            if (n is Node3D { Visible: false }) return;
            if (n is GeometryInstance3D g)
            {
                long t = 0; string nom = n.Name; Mesh me = (g as MeshInstance3D)?.Mesh; int nb = 1;
                if (g is MultiMeshInstance3D { Multimesh: { } mm }) { me = mm.Mesh; nb = mm.VisibleInstanceCount < 0 ? mm.InstanceCount : mm.VisibleInstanceCount; }
                if (me is ArrayMesh am) for (int s = 0; s < am.GetSurfaceCount(); s++) { int ix = am.SurfaceGetArrayIndexLen(s); t += (ix > 0 ? ix : am.SurfaceGetArrayLen(s)) / 3; } else if (me != null) t = me is QuadMesh ? 2 : 200;
                t *= nb;
                if (t > 0)
                {
                    var bo = g.CustomAabb.Size != Vector3.Zero ? g.CustomAabb : g.GetAabb(); bo = g.GlobalTransform * bo; var c = bo.GetCenter(); float d = c.DistanceTo(o), r = bo.Size.Length() * 0.5f;
                    if ((g.VisibilityRangeEnd <= 0 || d <= g.VisibilityRangeEnd) && d >= g.VisibilityRangeBegin)
                    {
                        if (_noms != null && me != null && _noms.TryGetValue(me.GetRid(), out var q)) nom = q; else if (nom.StartsWith('@')) nom = nom.Split('@')[1];
                        if (nom.Length > 0 && char.IsDigit(nom[^1])) nom = nom.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                        bool vu = g.CastShadow != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; foreach (var p in plans) if (vu && Hors(p, bo)) vu = false;
                        if (vu) { im += t; ap++; if (par != null) par[nom] = par.GetValueOrDefault(nom) + t; }
                        if (g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) foreach (var (ce, ra) in tr) { var v = c - ce; float l = v.Dot(soleil); if (l < -ra - r) continue; if ((v - soleil * l).Length() > ra + r) continue; om += t; ap++; if (par != null) par["ombre " + nom] = par.GetValueOrDefault("ombre " + nom) + t; }
                    }
                }
            }
            foreach (var e in n.GetChildren()) if (e is not Joueur) Visite(e);
        }
        Visite(m); return new Poids(im, om, ap);
    }

    /// <summary>Trois endroits par biome, en plein cœur, à terre.</summary>
    static List<Vector3> Coeurs(Planete p, Zone z)
    {
        const int n = 24000; Span<float> w = stackalloc float[Biomes.Nb]; var l = new List<Vector3>();
        for (int i = 0; i < n && l.Count < 3; i++)
        {
            int h = (int)(i * 9973L % n); float y = 1 - 2 * (h + 0.5f) / n, a = h * 2.39996f, r = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); p.Poids(d, w, out _);
            if (w[(int)z] > 0.97f && p.Hauteur(d) is > 1.2f and < 20f && p.Danger(d) > 9f) l.Add(d);
        }
        return l;
    }

    /// <summary>Cône de vue en 16/9, quelle que soit la fenêtre ; normales vers l'extérieur.</summary>
    static Plane[] Cone(Transform3D t, float tv, float th)
    {
        Vector3 x = t.Basis.X, y = t.Basis.Y, z = t.Basis.Z, o = t.Origin; Plane P(Vector3 n) { n = n.Normalized(); return new Plane(n, n.Dot(o)); }
        return new[] { P(z), P(x + z * th), P(-x + z * th), P(y + z * tv), P(-y + z * tv) };
    }

    static bool Hors(Plane p, Aabb b) { var c = b.GetCenter(); var h = b.Size * 0.5f; return p.DistanceTo(c) > Mathf.Abs(p.Normal.X) * h.X + Mathf.Abs(p.Normal.Y) * h.Y + Mathf.Abs(p.Normal.Z) * h.Z; }

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; Nomme(g.Catalogue); bool detail = OS.GetCmdlineUserArgs().Contains("--detail"); m.Sauvages?.SetProcess(false); if (m.Survie != null) m.Survie.Insensible = true;
        var lieux = new List<(string nom, Vector3 d, bool eau)>();
        foreach (var z in Biomes.Terres)
        {
            foreach (var d in Coeurs(p, z)) lieux.Add((Biomes.Nom(z), d, false));
        }
        void Mer(string nom, Func<PartsMarines, float, float, bool> f) { foreach (var o in new[] { p.Depart, new Vector3(0.6f, 0, 0.8f), new Vector3(-0.8f, 0.6f, 0) }) if (CapturesFonds.Endroit(p, o, f) is { } d && !lieux.Any(l => l.d.DistanceTo(d) * p.Rayon < 5f)) lieux.Add((nom, d, true)); }
        Mer("Récif", (q, h, l) => q.Recif > 0.8f && l < 0.1f && h < -7f && h > -13f); Mer("Lagon", (q, h, l) => q.Recif > 0.8f && l > 0.9f && h < -4f); Mer("Herbier", (q, h, _) => q.Herbier > 0.85f && h < -4.5f && h > -11f);
        Mer("Varech", (q, h, _) => q.Varech > 0.8f && h < -13f && h > -21f); Mer("Talus", (q, h, _) => q.Roche > 0.6f && h < -14f && h > -32f); Mer("Plaine", (q, h, _) => h < -34f && h > -42f && q.Ossuaire < 0.05f); Mer("Abysse", (q, h, _) => q.Abysse > 0.85f && h < -46f);

        // Dans la montagne creuse : au seuil, dans une galerie, dans la grande salle.
        var creux = new Dictionary<Vector3, float>(); foreach (var ma in p.Massifs.Take(2)) { var ga = ma.Entrees[0].G; foreach (var (nom, q) in new[] { ("Montagne, seuil", ga.P[3]), ("Montagne, galerie", ga.P[^3]), ("Montagne, salle", ma.Grande.P + new Vector2(ma.Grande.R * 0.6f, 0)), ("Montagne, salle", ma.Grande.P - new Vector2(0, ma.Grande.R * 0.6f)) }) { var d = ma.Plan.De(q); ma.Lit(q, out var c); lieux.Add((nom, d, false)); creux[d] = c.F + 0.3f; } }

        var tout = new List<(string nom, Poids p)>(); var cause = new Dictionary<string, Dictionary<string, long>>();
        foreach (var (nom, d, eau) in lieux)
        {
            g.Rejoint(d); g.Charge(true); j.Voulu = Vector3.Zero; bool dedans = creux.TryGetValue(d, out float fond); j.Place(new Vector3(0, dedans ? fond : 0, 0), 0, dedans); await images(2);
            if (eau) j.GlobalPosition = j.GlobalPosition with { Y = Mathf.Min(-0.8f - j.HauteurCorps, g.HeightAt(0, 0) + 2.5f) };
            var par = cause.TryGetValue(nom, out var x) ? x : cause[nom] = new();
            for (int c = 0; c < 4; c++)
            {
                float a = c * Mathf.Pi / 2; var av = new Vector3(Mathf.Sin(a), -0.18f, Mathf.Cos(a)).Normalized(); m.Cam.GlobalTransform = new Transform3D(Basis.LookingAt(av, Vector3.Up), j.GlobalPosition + Vector3.Up * (j.HauteurCorps + 0.6f) - av * 5f);
                if (dedans) await images(1); g.SuitFormes(true); tout.Add((nom, Compte(m, par)));
            }
        }
        long pire = 0; string ou = "";
        foreach (var q in tout.GroupBy(t => t.nom))
        {
            long mo = (long)q.Average(t => t.p.Total), mx = q.Max(t => t.p.Total); if (mx > pire) { pire = mx; ou = q.Key; }
            GD.Print($"[bilan] {q.Key,-24} {mo / 1000,5} k en moyenne ({q.Average(t => t.p.Image) / 1000:0} k vus, {q.Average(t => t.p.Ombre) / 1000:0} k d'ombre), pire {mx / 1000,5} k, {q.Average(t => t.p.Appels),5:0} dessins");
            if (detail) GD.Print("[bilan]     " + string.Join(", ", cause[q.Key].OrderByDescending(c => c.Value).Take(9).Select(c => $"{c.Key} {c.Value / 1000 / q.Count()} k")));
        }
        // En courant : les formes changent sans à-coup.
        g.Rejoint(lieux[0].d); j.Place(Vector3.Zero, 0); m.Cam.Suit = true; await images(30); g.PicFormes = g.SommeFormes = 0; float fait = 0; var avant = g.Ici(Vector3.Zero); const int pas = 900;
        for (int i = 0; i < pas; i++) { j.Voulu = Vector3.Forward; j.Sprint = true; await images(1); } j.Voulu = Vector3.Zero; j.Sprint = false; fait = avant.DistanceTo(g.Ici(Vector3.Zero)) * p.Rayon;
        controle("formes en courant", fait > 20f && g.SommeFormes / pas < 1.5f, $"{fait:0} m parcourus, {g.SommeFormes / pas:0.00} ms par image en moyenne, {g.PicFormes:0.0} ms au pire");
        controle("poids de l'image", pire <= Plafond, $"pire vue {pire / 1000} k triangles ({ou}), plafond {Plafond / 1000} k");
    }
}
