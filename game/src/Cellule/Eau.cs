using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Cellule;

/// <summary>
/// Le milieu visible : fond d'eau, rais, vase, rochers, algues sur plusieurs plans, particules portées par le courant.
/// Le décor est fabriqué par tranches de 32 unités autour de la caméra et refait à chaque changement d'échelle.
/// </summary>
public partial class Eau : Node3D
{
    public const float Sol = -15f, Surface = 21f, Tranche = 32f;
    const int NbGrains = 300;

    public float Alti01(float y) => Mathf.Clamp((y - Sol) / (Surface - Sol), 0, 1);

    class Decor { public Node3D N; public ShaderMaterial Mat; public readonly Dictionary<int, MeshInstance3D> T = new(); public readonly Dictionary<int, Task<Mailles.Toile>> Chantiers = new(); public int Palier; public float Fondu = 1, Echelle = 1; public Vector2 Centre; }

    Decor _actuel, _ancien; MultiMesh _grains; readonly Vector3[] _pg = new Vector3[NbGrains]; readonly float[] _tg = new float[NbGrains];
    Palier _de, _vers; float _mel = 1; readonly Random _rng = new(9);
    public float Mel => _mel;
    /// <summary>Pose de tranche la plus longue, en millisecondes (essais).</summary>
    public float Lent;
    /// <summary>Masque de nuit atténué (écran d'organites, captures).</summary>
    public float ObscuriteMax = 1f;
    /// <summary>Cache vase, rochers et algues (planche comparée à l'artwork).</summary>
    public bool SansDecor { set { foreach (var d in new[] { _actuel, _ancien }) if (d != null) d.N.Visible = !value; } }

    public override void _Ready()
    {
        AddChild(new MeshInstance3D { Name = "Fond", Mesh = new QuadMesh { Size = new Vector2(2, 2) }, MaterialOverride = Priorite(Matieres.Neuve("eau"), -100), ExtraCullMargin = 16000, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _grains = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Mailles.Boule(1, 3), InstanceCount = NbGrains };
        AddChild(new MultiMeshInstance3D { Multimesh = _grains, MaterialOverride = Matieres.Neuve("grain"), ExtraCullMargin = 16000, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        for (int i = 0; i < NbGrains; i++) { _pg[i] = new Vector3(R(-40, 40), R(-25, 25), R(-38, 5)); _tg[i] = R(0, 1) is var u ? Mathf.Lerp(0.035f, 0.17f, u * u * u) : 0; }
    }

    static ShaderMaterial Priorite(ShaderMaterial m, int p) { m.RenderPriority = p; return m; }
    float R(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

    /// <summary>Le même décor, déjà en place, reste : il serait refait à l'identique.</summary>
    public void Pose(int palier) { if (_actuel != null && _actuel.Palier == palier && _ancien == null && _mel >= 1 && _actuel.Echelle == 1) return; _de = _vers = Paliers.Tous[palier]; _mel = 1; Jette(ref _actuel); Jette(ref _ancien); _actuel = Neuf(palier); }

    /// <summary>Amorce le fondu vers une nouvelle échelle autour d'un point.</summary>
    public void Passe(int palier, Vector2 centre)
    {
        _de = _vers; _vers = Paliers.Tous[palier]; _mel = 0; Jette(ref _ancien); _ancien = _actuel; if (_ancien != null) _ancien.Centre = centre; _actuel = Neuf(palier); _actuel.Fondu = 0; _actuel.Centre = centre;
    }

    Decor Neuf(int palier) { var d = new Decor { N = new Node3D(), Mat = Matieres.Neuve("decor"), Palier = palier }; AddChild(d.N); return d; }
    void Jette(ref Decor d) { d?.N.QueueFree(); d = null; }

    /// <summary>Avancement du changement d'échelle, 0 à 1 ; « k » : rapport entre l'ancienne et la nouvelle taille.</summary>
    public void Fondu(float t, float k)
    {
        _mel = t; if (_ancien != null) { _ancien.Fondu = 1f - World.Bruit.Lisse(0.25f, 0.95f, t); _ancien.Echelle = Mathf.Lerp(1f, k, World.Bruit.Lisse(0, 1, t)); }
        _actuel.Fondu = World.Bruit.Lisse(0.15f, 1f, t); _actuel.Echelle = Mathf.Lerp(1f / k, 1f, World.Bruit.Lisse(0, 1, t));
        if (t >= 1) { Jette(ref _ancien); _actuel.Echelle = 1; }
    }

    /// <summary>Courant local : champ sans divergence, lent, plus fort à certaines échelles.</summary>
    public static Vector2 Courant(Vector2 p, float t, float force)
    {
        if (force <= 0) return Vector2.Zero;
        const float e = 0.4f; float F(float x, float y) => World.Bruit.Perlin(x * 0.055f + t * 0.035f, y * 0.085f, 41) * 8f;
        return new Vector2((F(p.X, p.Y + e) - F(p.X, p.Y - e)) / (2 * e), -(F(p.X + e, p.Y) - F(p.X - e, p.Y)) / (2 * e)) * force + new Vector2(force * 0.35f, 0);
    }

    public void Suit(Camera3D cam, Vector2 joueur, float distance, float vue, float dt, float t)
    {
        Color M(Color a, Color b) => a.Lerp(b, _mel); float F(float a, float b) => Mathf.Lerp(a, b, _mel);
        Matieres.Regle(0, M(_de.Haut, _vers.Haut)); Matieres.Regle(1, M(_de.Milieu, _vers.Milieu)); Matieres.Regle(2, M(_de.Bas, _vers.Bas));
        Matieres.Regle(3, M(_de.Lueur, _vers.Lueur), F(_de.ForceLueur, _vers.ForceLueur)); Matieres.Regle(4, M(_de.Fond, _vers.Fond));
        Matieres.Regle(5, new Vector4(joueur.X, joueur.Y, 0, vue)); Matieres.Regle(6, new Vector4(0.042f, distance, Mathf.Min(ObscuriteMax, F(_de.Obscurite, _vers.Obscurite)), Alti01(cam.Position.Y))); Matieres.Envoie();

        foreach (var d in new[] { _actuel, _ancien })
        {
            if (d == null) continue;
            d.N.Scale = Vector3.One * d.Echelle; d.N.Position = new Vector3(d.Centre.X * (1 - d.Echelle), d.Centre.Y * (1 - d.Echelle), 0); d.Mat.SetShaderParameter("fondu", d.Fondu);
            // Les premières tranches tout de suite ; ensuite, taillées sur un autre fil pour ne jamais faire d'à-coup.
            int c = Mathf.RoundToInt(cam.Position.X / Tranche); bool vide = d.T.Count == 0;
            for (int i = c - Autour; i <= c + Autour; i++) { if (d.T.ContainsKey(i) || d.Chantiers.ContainsKey(i)) continue; int n = i, p = d.Palier; if (vide) Place(d, i, Taille(p, i)); else d.Chantiers[i] = Task.Run(() => Taille(p, n)); }
            foreach (int i in new List<int>(d.Chantiers.Keys)) if (d.Chantiers[i].IsCompleted) { Place(d, i, d.Chantiers[i].Result); d.Chantiers.Remove(i); break; }
            foreach (int i in new List<int>(d.T.Keys)) if (Mathf.Abs(i - c) > 3) { d.T[i].QueueFree(); d.T.Remove(i); }
        }
        // Particules : une boîte qui suit la caméra, chaque grain dérive avec l'eau.
        float force = F(_de.Courant, _vers.Courant) + 0.25f; var o = cam.Position;
        for (int i = 0; i < NbGrains; i++)
        {
            var p = _pg[i]; var v = Courant(new Vector2(p.X, p.Y), t, force) * 0.8f; p.X += v.X * dt; p.Y += (v.Y + Mathf.Sin(t * 0.7f + i) * 0.10f - 0.05f) * dt;
            p.X = o.X + Mathf.PosMod(p.X - o.X + 40, 80) - 40; p.Y = o.Y + Mathf.PosMod(p.Y - o.Y + 25, 50) - 25; _pg[i] = p;
            _grains.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(new Vector3(i, t * 0.3f + i * 2, i * 3)).Scaled(Vector3.One * _tg[i]), p));
        }
    }

    // ---------- Fabrication du décor ----------

    static float HauteurVase(float x, float z) => Sol - 1.2f + World.Bruit.Fbm(x * 0.045f, z * 0.06f, 3, 5) * 3.4f * World.Bruit.Lisse(9, -3, z) + Mathf.Max(0, -z - 14) * 0.10f - Mathf.Max(0, z + 1) * 0.62f;

    /// <summary>Tranches visibles au départ, autour du centre : taillées d'avance hors du fil du jeu, posées une par une.</summary>
    public const int Autour = 2;
    public void Pose(int i, Mailles.Toile t) { if (!_actuel.T.ContainsKey(i)) Place(_actuel, i, t); }

    void Place(Decor d, int i, Mailles.Toile t)
    {
        ulong debut = Time.GetTicksUsec(); var n = new MeshInstance3D { Mesh = t.Maillage(), MaterialOverride = d.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 3 }; d.N.AddChild(n); d.T[i] = n;
        Lent = Mathf.Max(Lent, (Time.GetTicksUsec() - debut) / 1000f);
    }

    /// <summary>Taille une tranche du paysage ; calcul pur, sans appel au moteur.</summary>
    public static Mailles.Toile Taille(int palier, int i)
    {
        var t = new Mailles.Toile(); var rng = new Random(i * 7919 + palier * 104729 + 3); float x0 = (i - 0.5f) * Tranche;
        float A(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        var p = Paliers.Tous[palier]; var vase = p.Fond * 0.92f; var roche = new Color(0.66f, 0.49f, 0.33f).Lerp(p.Fond, 0.25f); var vert = new Color(0.27f, 0.37f, 0.16f); var clair = new Color(0.62f, 0.68f, 0.34f);
        if (palier == 3) { vert = new Color(0.20f, 0.17f, 0.12f); clair = new Color(0.36f, 0.30f, 0.18f); roche = new Color(0.34f, 0.29f, 0.26f); }
        if (palier == 2) { vert = new Color(0.20f, 0.36f, 0.30f); clair = new Color(0.52f, 0.70f, 0.52f); }
        if (palier == 4) { vert = new Color(0.38f, 0.36f, 0.14f); clair = new Color(0.76f, 0.66f, 0.32f); }
        Mailles.Vase(t, x0, Tranche, 19, -58, HauteurVase, vase, 17);
        // Rochers : gros et près de l'objectif en bas de l'écran, moyens derrière le plan de jeu, massifs au loin.
        int nr = 3 + rng.Next(3); for (int k = 0; k < nr; k++) { float z = A(-13, -3), x = x0 + A(0, Tranche), r = A(1.0f, 3.2f); Mailles.Rocher(t, new(x, HauteurVase(x, z) + r * 0.15f, z), new(r * A(1f, 1.6f), r * A(0.8f, 1.3f), r), rng.Next(), roche); }
        for (int k = 0; k < 3; k++) { float z = A(-46, -20), x = x0 + A(0, Tranche), r = A(4f, 9f); Mailles.Rocher(t, new(x, HauteurVase(x, z) - 1, z), new(r * A(1f, 1.5f), r * A(0.7f, 1.4f), r), rng.Next(), roche); }
        if (rng.NextDouble() < 0.6) { float z = A(3.5f, 6f), x = x0 + A(4, Tranche - 4), r = A(2.0f, 3.4f); Mailles.Rocher(t, new(x, Sol - 2.6f, z), new(r * 1.5f, r, r), rng.Next(), roche * 0.92f); }
        // Algues dressées, par touffes ; varechs qui montent très haut.
        int na = (int)(p.Algues * 4) + rng.Next(3);
        for (int k = 0; k < na; k++) { float z = A(-20, -2.5f), x = x0 + A(0, Tranche); Mailles.Algue(t, new(x, HauteurVase(x, z) - 0.3f, z), A(4.5f, 10f), rng.Next(), vert, clair, 5 + rng.Next(4)); }
        for (int k = 0; k < 2; k++) { float z = A(-34, -12), x = x0 + A(0, Tranche); Mailles.Varech(t, new(x, HauteurVase(x, z) - 0.5f, z), A(22, 40), rng.Next(), vert, clair, A(0.7f, 1.3f)); }
        // Le palier du courant : piliers de grains cimentés ; celui de la vase : ossements siliceux (coques vides à claire-voie).
        if (palier == 2 || palier == 4) { float z = A(-26, -10), x = x0 + A(6, Tranche - 6), y = HauteurVase(x, z); for (int k = 0; k < 6; k++) { float r = 4.2f - k * 0.5f; Mailles.Rocher(t, new(x + A(-1.4f, 1.4f), y + k * 4.1f, z + A(-1, 1)), new(r, 3.2f, r), rng.Next(), roche); } }
        if (palier == 3 || palier == 1 && rng.NextDouble() < 0.4) Coque(t, new(x0 + A(4, Tranche - 4), 0, A(-16, -5)), A(3f, 6f), rng);
        return t;
    }

    /// <summary>Squelette de verre d'une cellule morte : arceaux échoués dans la vase.</summary>
    static void Coque(Mailles.Toile t, Vector3 p, float r, Random rng)
    {
        p.Y = HauteurVase(p.X, p.Z) + r * 0.25f; var c = new Color(0.72f, 0.70f, 0.60f); float inc = (float)rng.NextDouble() * 0.8f - 0.4f;
        for (int k = 0; k < 7; k++)
        {
            float x = (k - 3) / 3.6f, rr = r * Mathf.Sqrt(1 - x * x); var av = Vector3.Zero;
            for (int j = 0; j <= 12; j++)
            {
                float a = Mathf.Pi * (0.02f + 0.96f * j / 12f); var q = p + new Vector3(x * r * 1.3f, Mathf.Sin(a) * rr, Mathf.Cos(a) * rr).Rotated(Vector3.Back, inc);
                if (j > 0 && !(k % 3 == 1 && j is 6 or 7)) Mailles.Barre(t, av, q, r * 0.045f, c); av = q;
            }
        }
        var e = new Vector3(r * 1.25f, 0, 0).Rotated(Vector3.Back, inc); Mailles.Barre(t, p - e + Vector3.Up * r * 0.1f, p + e + Vector3.Up * r * 0.1f, r * 0.05f, c);
    }
}
