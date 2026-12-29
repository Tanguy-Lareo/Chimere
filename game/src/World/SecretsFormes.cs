using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>Les corps des secrets, sculptés à la demande. Le fil turquoise est celui de l'atelier : même couleur, même main.</summary>
static class SecretsFormes
{
    public static readonly Color Fil = new(0.30f, 0.74f, 0.68f);
    static Color Lueur(Color c, float f) => c with { A = 1f - f };
    public static ShaderMaterial Mat(string nom) => new() { Shader = GD.Load<Shader>($"res://shaders/{nom}.gdshader") };
    static Random Rng(int g) => new(unchecked(g * 48271 + 11));
    static float R(Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

    // ---------- Le tertre qui dort ----------

    /// <summary>Un dos de vingt-six mètres couché sous la terre. Axe selon Z, le sol à zéro ; « sol » donne la hauteur du terrain en (x, z).</summary>
    public static (Facettes terre, Facettes fil) Dormeur(Color c1, Color c2, Func<float, float, float> sol, int graine)
    {
        var f = new Facettes(); var g = new Facettes(); var r = Rng(graine); const int n = 30, k = 13; float demi = PlacesSecrets.Demi; var v = new Vector3[n + 1, k + 1];
        // Croupe, creux des reins, épaules, puis une nuque qui replonge : on lit une colline avant de lire un dos.
        float Haut(float t) => Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Pi * Mathf.Clamp(t, 0, 1))), 0.62f) * (2.3f + 0.75f * Mathf.Exp(-Mathf.Pow((t - 0.30f) / 0.13f, 2)) + 1.15f * Mathf.Exp(-Mathf.Pow((t - 0.68f) / 0.12f, 2)));
        float Large(float t) => Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Pi * Mathf.Clamp(t, 0, 1))), 0.55f) * (3.9f + 1.0f * Mathf.Exp(-Mathf.Pow((t - 0.30f) / 0.15f, 2)) + 1.3f * Mathf.Exp(-Mathf.Pow((t - 0.68f) / 0.13f, 2)));
        float Courbe(float t) => 1.5f * Mathf.Sin((t - 0.15f) * 3.4f);
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, z = Mathf.Lerp(-demi, demi, t), h = Haut(t), l = Large(t), cx = Courbe(t);
            for (int j = 0; j <= k; j++)
            {
                float u = j / (float)k * 2 - 1, a = Mathf.Abs(u), x = cx + u * (l + 0.6f), prof = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(a, 2.1f)), 0.72f);
                // Les côtes, à peine ; les vertèbres, une bosse sur deux rangs.
                float cote = 0.13f * Mathf.Sin(t * 66f + a * 3.2f) * Mathf.SmoothStep(0.10f, 0.45f, a) * Mathf.SmoothStep(0.98f, 0.55f, a) * Mathf.SmoothStep(0.36f, 0.46f, t) * Mathf.SmoothStep(0.82f, 0.70f, t);
                float vert = j is 6 or 7 ? (i % 2 == 0 ? 0.34f : -0.06f) * Mathf.SmoothStep(0.04f, 0.2f, t) * Mathf.SmoothStep(0.97f, 0.8f, t) : 0;
                float bruit = 0.10f * (R(r, -1, 1)) * prof; float y = sol(x, z) - 0.35f * (1 - prof) - (i == 0 || i == n ? 0.4f : 0) + h * prof + cote * h * 0.5f + vert + bruit; v[i, j] = new Vector3(x + R(r, -0.1f, 0.1f), y, z + R(r, -0.12f, 0.12f));
            }
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < k; j++)
        {
            float t = (i + 0.5f) / n, a = Mathf.Abs((j + 0.5f) / k * 2 - 1); Color C() => Facettes.Nuance(c1.Lerp(c2, Mathf.Clamp(0.25f + 0.5f * (float)r.NextDouble() + (a < 0.2f ? 0.25f : 0), 0, 1)), (a < 0.2f && i % 2 == 0 ? 1.10f : 1f) * Mathf.Lerp(0.98f, 0.80f, Mathf.SmoothStep(0.55f, 1f, a))) with { A = 1 };
            var dedans = new Vector3(Courbe(t), -30f, Mathf.Lerp(-demi, demi, t));
            if ((i + j) % 2 == 0) { f.TriDehors(v[i, j], v[i + 1, j], v[i + 1, j + 1], dedans, C()); f.TriDehors(v[i, j], v[i + 1, j + 1], v[i, j + 1], dedans, C()); }
            else { f.TriDehors(v[i, j], v[i + 1, j], v[i, j + 1], dedans, C()); f.TriDehors(v[i + 1, j], v[i + 1, j + 1], v[i, j + 1], dedans, C()); }
        }
        // La couture : on ne la voit que lorsqu'il respire.
        for (int i = 5; i < n - 4; i++)
        {
            var a = v[i, 6]; var b = v[i, 7]; var m = (a + b) * 0.5f + Vector3.Up * 0.05f; float w = R(r, 0.62f, 0.95f), biais = R(r, -0.22f, 0.22f);
            g.Tube(new[] { m + new Vector3(-w, -0.42f * w, -biais), m + Vector3.Up * 0.05f, m + new Vector3(w, -0.42f * w, biais) }, new[] { 0.035f, 0.050f, 0.035f }, 4, Lueur(Fil, 0.9f), r, 0.1f, 0.05f);
            var s = (v[i + 1, 6] + v[i + 1, 7]) * 0.5f + Vector3.Up * 0.05f; g.Tube(new[] { m, s }, new[] { 0.026f, 0.026f }, 3, Lueur(Fil, 0.6f), r, 0.1f, 0.05f);
        }
        return (f, g);
    }

    // ---------- Le cortège ----------

    public const float PasCortege = 6.8f;

    /// <summary>
    /// Bête sans tête, haute de près de trois mètres, qui avance selon +Z ; de son moignon, un fil va jusqu'à la croupe de la précédente.
    /// UV.x : de 0 (hanche) à 1 (sol), part de la patte ; de -1 à 0, le fil arrière ; sous -2, le fil avant de la première. UV.y : temps de la patte.
    /// </summary>
    public static Facettes Marcheur(int graine)
    {
        var f = new Facettes(); var r = Rng(graine); var noir = new Color(0.115f, 0.112f, 0.125f); var os = new Color(0.30f, 0.29f, 0.28f);
        void Marque(int de, Func<Vector3, Vector2> uv) { for (int i = de; i < f.V.Count; i++) f.U.Add(uv(f.V[i])); }
        int o = f.V.Count;
        // Tronc creusé : garrot haut, ventre remonté, croupe basse.
        f.Tube(new[] { new Vector3(0, 2.02f, -1.35f), new(0, 2.20f, -1.05f), new(0, 2.28f, -0.45f), new(0, 2.36f, 0.25f), new(0, 2.52f, 0.80f), new(0, 2.66f, 1.15f), new(0, 2.60f, 1.42f) }, new[] { 0.10f, 0.33f, 0.27f, 0.38f, 0.42f, 0.27f, 0.17f }, 7, noir, r, 0.10f, 0.22f);
        for (int i = 0; i < 6; i++) { float z = 0.05f + i * 0.17f; foreach (int s in new[] { -1, 1 }) f.Tube(new[] { new Vector3(s * 0.10f, 2.72f - 0.01f * i, z), new(s * 0.42f, 2.46f, z - 0.04f), new(s * 0.30f, 2.06f, z - 0.02f) }, new[] { 0.03f, 0.045f, 0.012f }, 3, Facettes.Nuance(os, 0.55f), r, 0.1f, 0.15f); }
        for (int i = 0; i < 9; i++) { float t = i / 8f, z = Mathf.Lerp(-1.1f, 1.25f, t), y = 2.46f + 0.42f * t; f.Tube(new[] { new Vector3(0, y - 0.06f, z), new(0, y + 0.14f, z - 0.07f) }, new[] { 0.06f, 0.0005f }, 4, Facettes.Nuance(os, 0.7f), r, 0.1f, 0.15f); }
        // Le cou finit net : il manque la tête, pas le geste de la porter.
        f.Tube(new[] { new Vector3(0, 2.60f, 1.30f), new(0, 2.78f, 1.72f), new(0, 2.84f, 2.10f), new(0, 2.83f, 2.13f) }, new[] { 0.23f, 0.17f, 0.155f, 0.09f }, 7, Facettes.Nuance(noir, 1.15f), r, 0.08f, 0.2f);
        for (int i = 0; i < 9; i++) { float a = i * Mathf.Tau / 9; var u = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var c = new Vector3(0, 2.83f, 2.02f); f.Tube(new[] { c + u * 0.175f + Vector3.Back * 0.09f, c + u * 0.19f + Vector3.Forward * 0.10f }, new[] { 0.016f, 0.016f }, 3, Lueur(Fil, 0.9f), r, 0.1f, 0.05f); }
        // Queue rase, pendante.
        f.Tube(new[] { new Vector3(0, 2.05f, -1.32f), new(0, 1.72f, -1.52f), new(0.03f, 1.25f, -1.50f) }, new[] { 0.07f, 0.045f, 0.0005f }, 4, noir, r, 0.1f, 0.2f);
        Marque(o, _ => new Vector2(0, 0));
        // Quatre pattes d'échassier ; les deux temps du pas en diagonale.
        foreach (var (x, z, h, av, t) in new[] { (0.24f, 1.02f, 2.36f, true, 0f), (-0.24f, 1.02f, 2.36f, true, 0.5f), (0.22f, -1.02f, 2.12f, false, 0.58f), (-0.22f, -1.02f, 2.12f, false, 0.08f) })
        {
            int q = f.V.Count; float p = av ? -0.12f : 0.20f;
            f.Tube(new[] { new Vector3(x, h, z), new(x * 1.35f, h * 0.60f, z + (av ? 0.10f : 0.26f)), new(x * 1.25f, h * 0.30f, z + p * (av ? -0.1f : -1.0f)), new(x * 1.2f, 0.10f, z + 0.03f), new(x * 1.2f, 0.0f, z + 0.16f) }, new[] { 0.17f, 0.095f, 0.060f, 0.055f, 0.03f }, 5, noir, r, 0.12f, 0.22f);
            Marque(q, v => new Vector2(Mathf.Clamp(1f - v.Y / h, 0.001f, 1f), t));
        }
        // Le fil, de la croupe au cou de la suivante, qui finit en boucle.
        Vector3 Corde(float u) => new(0, Mathf.Lerp(2.30f, 2.83f, u) - 0.75f * 4 * u * (1 - u) * 0.5f, Mathf.Lerp(-1.25f, 2.0f - PasCortege, u));
        o = f.V.Count; var pts = Enumerable.Range(0, 9).Select(i => Corde(i / 8f)).ToArray(); f.Tube(pts, pts.Select(_ => 0.018f).ToArray(), 3, Lueur(Fil, 0.85f), r, 0.1f, 0.05f);
        var bout = Corde(1); var anneau = Enumerable.Range(0, 11).Select(i => bout + new Vector3(Mathf.Sin(i * Mathf.Tau / 10) * 0.20f, Mathf.Cos(i * Mathf.Tau / 10) * 0.20f, 0)).ToArray(); f.Tube(anneau, anneau.Select(_ => 0.020f).ToArray(), 3, Lueur(Fil, 0.9f), r, 0.1f, 0.05f);
        Marque(o, v => new Vector2(-Mathf.Clamp((-1.25f - v.Z) / (PasCortege - 3.25f), 0.002f, 1f), 0));
        // Celui de la première part devant elle, et monte.
        o = f.V.Count; pts = Enumerable.Range(0, 13).Select(i => { float u = i / 12f; return new Vector3(0, 2.83f + 46f * Mathf.Pow(u, 1.8f), 2.1f + 30f * u); }).ToArray(); f.Tube(pts, pts.Select((_, i) => 0.018f + 0.004f * i).ToArray(), 3, Lueur(Fil, 0.8f), r, 0.1f, 0.05f);
        Marque(o, v => new Vector2(-2f - Mathf.Clamp((v.Y - 2.8f) / 46f, 0, 1), 0));
        return f;
    }

    // ---------- Ce que l'éclair montre ----------

    /// <summary>Vingt mètres d'échasses, un corps trop petit, un cou qui pend. « leve » : de 0 (il broute) à 1 (il a entendu).</summary>
    public static Facettes Echassier(float leve, int graine)
    {
        var f = new Facettes(); var r = Rng(graine); var noir = new Color(0.030f, 0.032f, 0.042f); float y = 16.5f;
        f.Tube(new[] { new Vector3(0, y - 0.8f, -3.0f), new(0, y + 0.4f, -2.2f), new(0, y + 1.0f, -0.6f), new(0, y + 1.5f, 1.0f), new(0, y + 1.1f, 2.4f), new(0, y + 0.4f, 3.1f) }, new[] { 0.12f, 1.0f, 1.25f, 1.45f, 0.95f, 0.5f }, 7, noir, r, 0.14f, 0.2f);
        // Cinq pattes : l'œil compte, et n'est pas sûr.
        foreach (var (x, z, px, pz, g) in new[] { (0.8f, 1.6f, 3.4f, 4.2f, 1.6f), (-0.8f, 1.5f, -3.9f, 2.0f, 1.2f), (0.8f, -1.4f, 4.4f, -2.8f, -1.8f), (-0.8f, -1.5f, -2.6f, -5.0f, -2.4f), (-0.1f, 0.2f, -0.9f, 0.9f, 0.8f) })
            f.Tube(new[] { new Vector3(x, y + 0.6f, z), new((x + px) * 0.62f, y * 0.86f + 2.6f, z + g), new(px * 0.98f, y * 0.52f, pz + g * 0.55f), new(px * 0.92f, y * 0.24f, pz - g * 0.10f), new(px, -1.2f, pz) }, new[] { 0.55f, 0.36f, 0.25f, 0.20f, 0.14f }, 5, noir, r, 0.10f, 0.2f);
        Vector3 L(Vector3 a, Vector3 b) => a.Lerp(b, leve);
        var cou = new[] { new Vector3(0, y + 0.9f, 2.6f), L(new(0, y + 1.6f, 4.6f), new(0, y + 3.2f, 3.9f)), L(new(0.2f, y - 0.6f, 6.4f), new(0.1f, y + 6.0f, 4.4f)), L(new(0.3f, y - 5.0f, 6.9f), new(0.1f, y + 8.4f, 5.6f)), L(new(0.1f, y - 9.0f, 6.6f), new(0, y + 9.2f, 7.4f)), L(new(0, y - 11.2f, 6.9f), new(0, y + 8.9f, 8.9f)) };
        f.Tube(cou, new[] { 0.62f, 0.46f, 0.38f, 0.34f, 0.44f, 0.10f }, 6, noir, r, 0.10f, 0.2f);
        // Pas de tête : des lambeaux, là où elle devrait être.
        for (int i = 0; i < 7; i++) { float a = i * 0.9f; var o = cou[4].Lerp(cou[5], i / 7f); f.Tube(new[] { o, o + new Vector3(Mathf.Cos(a) * 0.5f, -1.1f, Mathf.Sin(a) * 0.4f), o + new Vector3(Mathf.Cos(a) * 0.4f, -R(r, 2.0f, 3.6f), Mathf.Sin(a) * 0.5f) }, new[] { 0.12f, 0.08f, 0.0005f }, 3, noir, r, 0.1f, 0.2f); }
        for (int i = 0; i < f.V.Count; i++) f.U.Add(Vector2.Zero);
        return f;
    }

    // ---------- Le socle ----------

    /// <summary>Bloc ancien, à demi enfoncé, aux degrés usés ; le dessus est à « haut ».</summary>
    public static Facettes Socle(float rayon, float haut, int graine, bool traces)
    {
        var f = new Facettes(); var r = Rng(graine); var pierre = new Color(0.40f, 0.39f, 0.375f); const int k = 7; float tour = R(r, 0, 1);
        Vector3[] Anneau(float ra, float y) => Enumerable.Range(0, k).Select(i => { float a = tour + i * Mathf.Tau / k; return new Vector3(Mathf.Cos(a) * ra * R(r, 0.96f, 1.04f), y + R(r, -0.03f, 0.03f), Mathf.Sin(a) * ra * R(r, 0.96f, 1.04f)); }).ToArray();
        var l = new[] { Anneau(rayon * 1.42f, -1.6f), Anneau(rayon * 1.38f, haut * 0.32f), Anneau(rayon * 1.17f, haut * 0.36f), Anneau(rayon * 1.10f, haut * 0.92f), Anneau(rayon * 1.0f, haut) };
        for (int j = 0; j + 1 < l.Length; j++) for (int i = 0; i < k; i++)
        {
            int m = (i + 1) % k; var dedans = new Vector3(0, haut * 0.5f - (j == 1 ? 3f : 0), 0); Color C() => Facettes.Nuance(pierre, R(r, 0.82f, 1.14f) * (j is 1 or 3 ? 1.15f : 0.92f)) with { A = 1 };
            f.TriDehors(l[j][i], l[j][m], l[j + 1][i], dedans, C()); f.TriDehors(l[j][m], l[j + 1][m], l[j + 1][i], dedans, C());
        }
        var c0 = new Vector3(0, haut - 0.03f, 0); for (int i = 0; i < k; i++) f.TriDehors(l[^1][i], l[^1][(i + 1) % k], c0, Vector3.Zero, Facettes.Nuance(pierre, R(r, 0.95f, 1.15f)) with { A = 1 });
        // Un coin tombé, dans l'herbe.
        for (int q = 0; q < 3; q++) { var o = new Vector3(R(r, -1, 1), 0, R(r, -1, 1)).Normalized() * rayon * R(r, 1.7f, 2.1f); var pts = Enumerable.Range(0, 9).Select(_ => o + new Vector3(R(r, -0.4f, 0.4f), R(r, -0.4f, 0.32f), R(r, -0.4f, 0.4f))).ToArray(); f.Enveloppe(pts, (_, _) => Facettes.Nuance(pierre, R(r, 0.8f, 1.1f)) with { A = 1 }); }
        // Rien dessus : seulement les creux de quatre pattes, polis, comme si l'on avait posé longtemps.
        if (traces) foreach (var (x, z) in new[] { (0.24f, 0.42f), (-0.26f, 0.36f), (0.25f, -0.38f), (-0.24f, -0.46f) })
            for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6, b = (i + 1) * Mathf.Tau / 6; var o = new Vector3(x * rayon, haut + 0.035f, z * rayon); float t = rayon * 0.11f; f.Tri(o, o + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * t, o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * t, new Color(0.09f, 0.09f, 0.095f)); }
        return f;
    }

    // ---------- Une bête, copiée ----------

    /// <summary>Comment une bête se tient, relevé un jour qu'elle ne bougeait pas : la pose de montage, pattes de travers, ne ressemble à rien de vivant.</summary>
    public class Aplomb
    {
        public readonly Transform3D[] Os; public readonly Vector3 Nuque;
        public Aplomb(Creature c) { var o = c.Living.Mesh.GetParent<Skeleton3D>(); Os = Enumerable.Range(0, o.GetBoneCount()).Select(i => o.GetBonePose(i)).ToArray(); Nuque = c.Head != null ? c.GlobalTransform.AffineInverse() * c.Head.GlobalPosition : new Vector3(0, c.StandHeight, c.BodyLength * 0.4f); }
    }

    /// <summary>Copie de la peau d'une bête, debout, immobile. Rien n'est assemblé : maillage et matières sont partagés.</summary>
    public class Copie
    {
        public readonly Node3D N = new(); public readonly Skeleton3D Os = new(); public readonly MeshInstance3D Peau; readonly Dictionary<int, Transform3D> _tete = new(); readonly Vector3 _nuque;
        /// <summary>Incline et tourne la tête (rad), au repos à zéro.</summary>
        public void Tete(float tourne, float baisse) { var q = new Basis(Vector3.Up, tourne) * new Basis(Vector3.Right, baisse); var t = new Transform3D(q, _nuque - q * _nuque); foreach (var (i, p) in _tete) Os.SetBonePose(i, t * p); }

        public Copie(Creature c, Aplomb a)
        {
            var v = c.Living.Mesh; var o = v.GetParent<Skeleton3D>(); int n = c.Living.Pose().Length; _nuque = a.Nuque;
            for (int i = 0; i < o.GetBoneCount(); i++) Os.AddBone(o.GetBoneName(i)); for (int i = 0; i < o.GetBoneCount(); i++) { if (o.GetBoneParent(i) is var p && p >= 0) Os.SetBoneParent(i, p); Os.SetBonePose(i, a.Os[i]); }
            Peau = new MeshInstance3D { Mesh = v.Mesh, Skin = v.Skin, ExtraCullMargin = 2f }; for (int i = 0; i < v.Mesh.GetSurfaceCount(); i++) Peau.SetSurfaceOverrideMaterial(i, v.GetSurfaceOverrideMaterial(i));
            N.AddChild(Os); Os.AddChild(Peau); Peau.Skeleton = new NodePath("..");
            for (int i = 0; i < n; i++)
            {
                var s = c.Living.PieceDe(i); if (s.EndsWith("_R")) s = s[..^2]; var h = c.Blueprint.HostOf(s);
                if ((Slots.Base(s) is Slots.Tete or Slots.Bouche || Slots.IsDetail(s) && (h == Slots.Tete || h == null && c.Blueprint.OnAnchor(s))) && Os.GetBoneParent(i) < 0) _tete[i] = a.Os[i];
            }
        }
    }

    // ---------- La couture ----------

    /// <summary>
    /// Des points de fil posés sur la peau d'une bête, à même ses os : ils bougent avec elle sans rien coûter. « corps » : une seule balafre
    /// sur le flanc ; sinon toute la bête est recousue, du col à la croupe.
    /// </summary>
    /// La peau se relit sur le fil du jeu, le calcul se fait à côté ; « Pose » rend vrai quand elle est en place.
    public class Couture
    {
        readonly System.Threading.Tasks.Task<(Facettes f, int[] os, float[] poids, int nb)?> _calcul; readonly Skeleton3D _os; readonly Skin _skin; readonly float _force; public MeshInstance3D N { get; private set; }
        public Couture(Creature c, Skeleton3D os, Skin skin, int graine, bool entiere) { _os = os; _skin = skin; _force = entiere ? 0.45f : 0.22f; var l = Lit(c); var g = c.Living.Reperes; _calcul = System.Threading.Tasks.Task.Run(() => Coud(l, g, graine, entiere)); }
        public bool Pose()
        {
            if (N != null) return true; if (!_calcul.IsCompleted || !GodotObject.IsInstanceValid(_os)) return false; if (_calcul.IsFaulted || _calcul.Result is not { } q) return false;
            var (f, ob, ow, nb) = q; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = f.V.ToArray(); arr[(int)Mesh.ArrayType.Normal] = f.N.ToArray(); arr[(int)Mesh.ArrayType.Color] = f.C.ToArray(); arr[(int)Mesh.ArrayType.Bones] = ob; arr[(int)Mesh.ArrayType.Weights] = ow;
            var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, nb == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0); var mat = Mat("lueur"); mat.SetShaderParameter("force", _force);
            N = new MeshInstance3D { Name = "Couture", Mesh = mesh, Skin = _skin, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 1.5f }; _os.AddChild(N); N.Skeleton = new NodePath(".."); return true;
        }
    }

    static List<(Vector3[] p, int[] os, float[] poids)> Lit(Creature c)
    {
        var v = c.Living.Mesh; var l = new List<(Vector3[], int[], float[])>(); for (int s = 0; s < c.Living.Surfaces.Count; s++) if (!c.Living.Surfaces[s].hard) { var a = v.Mesh.SurfaceGetArrays(s); l.Add((a[(int)Mesh.ArrayType.Vertex].AsVector3Array(), a[(int)Mesh.ArrayType.Bones].AsInt32Array(), a[(int)Mesh.ArrayType.Weights].AsFloat32Array())); } return l;
    }

    static (Facettes f, int[] os, float[] poids, int nb)? Coud(List<(Vector3[] p, int[] os, float[] poids)> peau, Gabarit g, int graine, bool entiere)
    {
        var r = Rng(graine); var pts = new List<Vector3>(); var ob = new List<int[]>(); var ow = new List<float[]>(); int nb = 0;
        foreach (var (p, b, w) in peau)
        {
            if (p.Length == 0) continue; nb = b.Length / p.Length; for (int i = 0; i < p.Length; i++) { pts.Add(p[i]); ob.Add(b[(i * nb)..(i * nb + nb)]); ow.Add(w[(i * nb)..(i * nb + nb)]); }
        }
        if (pts.Count < 9) return null;
        Vector3 Axe(float s) { int i = 0; while (i < g.S.Length - 2 && g.S[i + 1] < s) i++; float t = Mathf.Clamp((s - g.S[i]) / Mathf.Max(1e-4f, g.S[i + 1] - g.S[i]), 0, 1); return g.Axe[i].Lerp(g.Axe[i + 1], t); }
        float dos = g.Dos; var vs = pts; float debut = g.S[0], fin = g.S[^1];
        // Sort de la peau dans cette direction : le dernier triangle franchi, sans aller chercher une aile ou une corne.
        (Vector3 p, Vector3 n, int v)? Sort(Vector3 o, Vector3 d, float max)
        {
            (Vector3, Vector3, int)? mieux = null; float loin = 0;
            for (int i = 0; i + 2 < vs.Count; i += 3)
            {
                Vector3 a = vs[i], e1 = vs[i + 1] - a, e2 = vs[i + 2] - a, h = d.Cross(e2); float det = e1.Dot(h); if (Mathf.Abs(det) < 1e-10f) continue; var s = o - a; float u = s.Dot(h) / det; if (u < 0 || u > 1) continue; var q = s.Cross(e1); float w = d.Dot(q) / det; if (w < 0 || u + w > 1) continue;
                float t = e2.Dot(q) / det; if (t <= loin || t > max) continue; loin = t; var nn = e1.Cross(e2).Normalized(); mieux = (o + d * t, nn.Dot(d) < 0 ? -nn : nn, i + (u + w < 0.5f ? 0 : u > w ? 1 : 2));
            }
            return mieux;
        }
        var f = new Facettes(); var pv = new List<int>(); float e = Mathf.Clamp(dos * 0.0085f, 0.004f, 0.018f);
        void Brin(Vector3 a, Vector3 b, Vector3 n, int os1, float gros, float l) { int de = f.V.Count; f.Tube(new[] { a, (a + b) * 0.5f + n * gros * 1.3f, b }, new[] { gros, gros * 1.25f, gros }, 4, Lueur(Facettes.Nuance(Fil, 0.72f), l), r, 0.12f, 0.05f); while (pv.Count < f.V.Count) pv.Add(os1); }
        void Ligne(List<(Vector3 p, Vector3 n, int v)> l)
        {
            for (int i = 0; i + 1 < l.Count; i++)
            {
                var (p, n, k) = l[i]; var d = l[i + 1].p - p; float lg = d.Length(); if (lg < 1e-4f || lg > dos * 0.3f) continue; d /= lg; var w = n.Cross(d).Normalized(); Brin(p + n * e * 0.5f, l[i + 1].p + l[i + 1].n * e * 0.5f, n, k, e * 0.75f, 0.35f);
                float t = dos * 0.058f * R(r, 0.75f, 1.2f), biais = R(r, -0.30f, 0.30f); var m = p + d * lg * 0.5f; Brin(m - (w + d * biais) * t - n * e, m + (w + d * biais) * t - n * e, n, k, e, 0.8f);
            }
        }
        void Balafre(float s0, float s1, float a0, float a1, int n)
        {
            var l = new List<(Vector3, Vector3, int)>(); for (int i = 0; i <= n; i++) { float t = i / (float)n, a = Mathf.Lerp(a0, a1, t) + 0.10f * Mathf.Sin(i * 1.7f); if (Sort(Axe(Mathf.Lerp(s0, s1, t) * dos), new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0), dos * 0.8f) is { } q) l.Add(q); } Ligne(l);
        }
        void Collier(float s, int n) { var o = Axe(s); var d = (Axe(s + dos * 0.08f) - Axe(s - dos * 0.08f)).Normalized(); var u = Vector3.Right; var w = d.Cross(u).Normalized(); var l = new List<(Vector3, Vector3, int)>(); for (int i = 0; i <= n; i++) { float a = i * Mathf.Tau / n; if (Sort(o, u * Mathf.Cos(a) + w * Mathf.Sin(a), dos * 0.55f) is { } q) l.Add(q); } Ligne(l); }
        float cote = graine % 2 == 0 ? 1 : -1;
        Balafre(-0.06f, 1.10f, cote * 0.62f, cote * 1.20f, 12);
        if (entiere) { Balafre(0.80f, 0.20f, -cote * 0.9f, -cote * 1.5f, 10); Collier(dos * 0.52f, 18); if (fin > dos * 1.15f) Collier(Mathf.Lerp(dos, fin, 0.45f), 14); if (debut < -dos * 0.2f) Collier(debut * 0.22f, 10); }
        if (f.V.Count == 0) return null;
        return (f, pv.SelectMany(i => ob[i]).ToArray(), pv.SelectMany(i => ow[i]).ToArray(), nb);
    }
}
