using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Une petite bête vivante : rongeur de la prairie ou poisson du marais.</summary>
public class Animal
{
    public string Aliment;
    public Node3D Noeud;
    public Vector3 Pos;
    public float Cap, Vitesse, Peur, Souffle = 1f, Phase, Minuterie, Absent, Ech = 1f;
    /// <summary>Temps restant avant que la carcasse disparaisse ; 0 tant que la bête vit.</summary>
    public float Carcasse;
    /// <summary>Temps pendant lequel la bête, surprise par l'assaut, reste figée.</summary>
    public float Fige;
    public Vector3 Choc;
    public float Balance;
    /// <summary>0 à 1 : la proie rejoint la mâchoire en un éclair, sans saut d'image.</summary>
    public float Prise;
    /// <summary>Biome où cette proie vit et reparaît.</summary>
    public Zone Pays;
    /// <summary>Poisson : profondeur où il nage (m sous la surface). En eau peu profonde, il reste à fleur.</summary>
    public float Prof = 0.17f;
    /// <summary>Prise dans la gueule du joueur : elle suit la mâchoire.</summary>
    public bool Tenue;
    /// <summary>Dans une galerie, et non au dehors.</summary>
    public bool Dessous;
}

/// <summary>Proies et poissons : errance, fuite à l'approche, essoufflement. Elles se laissent tuer d'un coup ; aucune ne riposte.</summary>
public partial class Faune : Node3D
{
    public readonly List<Animal> Betes = new();
    Monde _m;
    Terrain _ile;
    bool _nomade;   // planète : la faune se renouvelle autour du joueur
    readonly Dictionary<Zone, Mesh> _pelages = new(); Mesh _blafard;
    readonly Random _rng = new(5);

    float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

    public void Peuple(Monde m)
    {
        _m = m; _ile = m.Sol; _nomade = _ile is Globe; if (_ile is Globe g) g.Rejoints += Retrouve;
        var solide = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/solide.gdshader") };
        solide.SetShaderParameter("humidite", 0f);
        var poisson = Poisson(new Color(0.24f, 0.26f, 0.25f)).Maillage(solide);
        // Vue sous l'eau (capacité « eau_trouble ») : silhouette pâle à travers la surface noire.
        bool voit = m.Joueur.Bete?.Stats.Has("eau_trouble") ?? false;
        var lueur = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.42f, 0.56f, 0.55f, 0.42f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true, RenderPriority = 6,
        };
        _blafard = Rongeur(new Color(0.52f, 0.47f, 0.45f)).Maillage(solide);
        // Des proies dans chaque biome de terre ferme, au pelage du pays ; des poissons au marais et au lagon.
        foreach (var b in Biomes.Tous)
        {
            if (b.Pelage.A < 0.5f || (!_nomade && Biomes.Special(b.Zone))) continue;
            var rongeur = Rongeur(b.Pelage).Maillage(solide); _pelages[b.Zone] = rongeur;
            for (int i = 0; i < (_nomade ? 3 : b.Zone == Zone.Prairie ? 20 : 7); i++) Ajoute("proie", rongeur, R(0.85f, 1.25f), null, b.Zone);
        }
        for (int i = 0; i < (_nomade ? 9 : 16); i++) Ajoute("poisson", poisson, R(0.8f, 1.35f), voit ? lueur : null, Zone.Marais);
        var vif = Poisson(new Color(0.80f, 0.52f, 0.26f)).Maillage(solide);
        for (int i = 0; i < (_nomade ? 9 : 16); i++) Ajoute("poisson", vif, R(0.8f, 1.35f), voit ? lueur : null, Zone.Lagon);
        if (_nomade) PeupleLarge(solide);
    }

    void Ajoute(string aliment, Mesh mesh, float ech, Material lueur, Zone pays)
    {
        var n = new MeshInstance3D { Mesh = mesh, VisibilityRangeEnd = 90f };
        AddChild(n);
        if (lueur != null) n.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = lueur, VisibilityRangeEnd = 45f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var a = new Animal { Aliment = aliment, Noeud = n, Ech = ech, Phase = R(0, 6), Pays = pays };
        Renait(a);
        Betes.Add(a);
    }

    bool Habitable(Animal a, float x, float z)
    {
        if (a.Dessous) return _ile.Boyau(new Vector3(x, a.Pos.Y + 0.4f, z), out var b) && b.Paroi > 0.4f && _ile.HeightAt(x, z, a.Pos.Y + 0.4f) > _ile.Eau(x, z) + 0.1f;
        float h = _ile.Emerge(x, z);
        if (a.Aliment == "poisson") return h < -0.75f && (_nomade ? h < -a.Prof - 0.3f || h > -7f : _ile.Mer(x, z) < 0.12f);
        return h > 0.35f && !_ile.Mortel(x, z) && _ile.Mer(x, z) < 0.05f && _ile.NormalAt(x, z).Y > 0.8f;
    }

    void Renait(Animal a)
    {
        var j = _m.Joueur.GlobalPosition;
        if (_nomade) { Installe(a, j); return; }
        for (int i = 0; i < 400; i++)
        {
            var b = Biomes.De(a.Pays); float e = a.Pays == Zone.Prairie ? 90 : 62;
            float x = b.Centre.X + R(-e, e), z = b.Centre.Y + R(-e, e) + (a.Pays == Zone.Prairie ? 45 : 0);
            if (!Habitable(a, x, z) || (a.Aliment == "proie" && _ile.ZoneAt(x, z) != a.Pays)) continue;
            if (new Vector2(x - j.X, z - j.Z).Length() < 18f) continue;
            a.Pos = new Vector3(x, 0, z);
            break;
        }
        a.Cap = R(0, Mathf.Tau); a.Souffle = 1; a.Peur = 0; a.Vitesse = 0; a.Absent = 0; a.Carcasse = 0; a.Fige = 0; a.Tenue = false;
        a.Noeud.Visible = true;
    }

    /// <summary>Planète : la bête s'installe quelque part autour du joueur, au pelage du pays ; sinon elle attend.</summary>
    void Installe(Animal a, Vector3 j)
    {
        a.Souffle = 1; a.Peur = 0; a.Vitesse = 0; a.Carcasse = 0; a.Fige = 0; a.Tenue = false; a.Cap = R(0, Mathf.Tau); a.Dessous = false;
        // Sous la montagne, ses proies y descendent aussi, pâles ; les autres attendent dehors.
        if (_ile is Globe g && g.Dedans(j + Vector3.Up * 0.5f) > 0.6f)
        {
            if (a.Aliment == "proie" && Betes.Count(o => o.Dessous && o.Absent <= 0) < 7 && g.CoinDeGalerie(j, 14f, 75f, _rng, false) is { } p) { a.Dessous = true; a.Pos = p; a.Absent = 0; a.Noeud.Visible = true; ((MeshInstance3D)a.Noeud).Mesh = _blafard; return; }
            a.Absent = R(3f, 6f); a.Noeud.Visible = false; return;
        }
        for (int i = 0; i < 24; i++)
        {
            float c = R(0, Mathf.Tau), d = R(32, 105), x = j.X + Mathf.Cos(c) * d, z = j.Z + Mathf.Sin(c) * d;
            if (a.Aliment == "poisson") Etage(a, x, z);
            if (!Habitable(a, x, z)) continue;
            var zone = _ile.ZoneAt(x, z);
            if (a.Aliment == "proie") { if (!_pelages.TryGetValue(zone, out var m)) continue; ((MeshInstance3D)a.Noeud).Mesh = m; }
            a.Pays = zone; a.Pos = new Vector3(x, _ile.HeightAt(x, z), z); a.Absent = 0; a.Noeud.Visible = true;
            return;
        }
        a.Absent = R(1.5f, 4f); a.Noeud.Visible = false;
    }

    /// <summary>Le joueur est ailleurs d'un coup (renaissance, enlèvement) : le sol a changé, chacune se réinstalle autour de lui.</summary>
    void Retrouve() { foreach (var a in Betes) Installe(a, Vector3.Zero); }

    /// <summary>La planète a roulé : les bêtes suivent.</summary>
    public void Rebase(Transform3D t) { foreach (var a in Betes) { a.Pos = t * a.Pos; a.Choc = t.Basis * a.Choc; a.Noeud.Position = t * a.Noeud.Position; } }

    /// <summary>L'animal est mangé ; un autre reparaîtra plus loin.</summary>
    public void Mange(Animal a) { a.Absent = R(50, 90); a.Carcasse = 0; a.Tenue = false; a.Noeud.Visible = false; }

    /// <summary>Le coup porte : la bête tombe et reste là un moment. Les autres détalent.</summary>
    public void Tue(Animal a, Vector3 choc)
    {
        a.Carcasse = 75f; a.Vitesse = 0; a.Choc = new Vector3(choc.X, 0, choc.Z) * 2.2f + Vector3.Up * (a.Aliment != "poisson" ? 2.1f : a.Prof > 1f ? 0f : 0.4f);
        foreach (var o in Betes) if (o != a && o.Pos.DistanceTo(a.Pos) < 16f) o.Peur = 3.5f;
    }

    /// <summary>La gueule se referme dessus : la proie y reste, en travers.</summary>
    public void Prend(Animal a) { a.Tenue = true; a.Choc = Vector3.Zero; a.Prise = 0; }

    /// <summary>Lâchée : elle tombe sous la gueule.</summary>
    public void Lache(Animal a) { if (!a.Tenue) return; a.Tenue = false; a.Carcasse = 74f; a.Choc = Vector3.Down * 0.4f; }

    /// <summary>Après la pose de la créature : la proie tenue suit la mâchoire, molle, à l'image près.</summary>
    public override void _Process(double delta)
    {
        using var _poste = Chrono.Poste("petite faune");
        foreach (var a in Betes)
        {
            if (!a.Tenue || _m.Joueur.Bete?.Walker is not { } w) continue;
            a.Balance = Mathf.Lerp(a.Balance, Mathf.Clamp(Mathf.AngleDifference(a.Cap, _m.Joueur.Cap + Mathf.Pi / 2) * 2f, -0.6f, 0.6f), 1f - Mathf.Exp(-8f * (float)delta));
            a.Cap = _m.Joueur.Cap + Mathf.Pi / 2;
            var b = new Basis(Vector3.Up, a.Cap) * new Basis(Vector3.Back, 1.35f + a.Balance) * new Basis(Vector3.Right, 0.18f);
            // Saisie par le dos.
            a.Prise = Mathf.Min(1f, a.Prise + (float)delta / 0.09f);
            a.Pos = a.Pos.Lerp(w.Mouth, a.Prise);
            a.Noeud.Transform = new Transform3D(b, a.Pos - b * new Vector3(0, 0.24f, -0.02f) * a.Ech).ScaledLocal(Vector3.One * a.Ech);
        }
    }

    /// <summary>Bête abattue : elle bascule sur le flanc, retombe et ne bouge plus.</summary>
    void Git(Animal a, float dt)
    {
        if (a.Tenue) return;
        a.Carcasse -= dt;
        if (a.Carcasse <= 0) { Mange(a); return; }
        bool poisson = a.Aliment == "poisson";
        float sol = poisson ? _ile.Eau(a.Pos.X, a.Pos.Z) - 0.05f * a.Ech : _ile.HeightAt(a.Pos.X, a.Pos.Z, a.Pos.Y + 0.4f) + 0.075f * a.Ech, age = 75f - a.Carcasse;
        if (a.Choc != Vector3.Zero)
        {
            var p = a.Pos + a.Choc * dt; a.Choc.Y -= 11f * dt;
            if (!Habitable(a, p.X, p.Z)) { p.X = a.Pos.X; p.Z = a.Pos.Z; }
            if (poisson && a.Prof > 1f) { p.Y = a.Pos.Y; a.Choc = (a.Choc * Mathf.Exp(-3f * dt)) with { Y = 0 }; if (a.Choc.LengthSquared() < 0.01f) a.Choc = Vector3.Zero; }
            else if (a.Choc.Y < 0 && p.Y <= sol) { p.Y = sol; a.Choc = Vector3.Zero; }
            a.Pos = p;
        }
        else if (poisson && a.Prof > 1f) a.Pos.Y = Mathf.MoveToward(a.Pos.Y, sol, 0.22f * dt);   // en eau profonde, elle remonte lentement
        else a.Pos.Y = Mathf.Lerp(a.Pos.Y, sol, 1f - Mathf.Exp(-8f * dt));
        float couche = Mathf.SmoothStep(0f, 0.32f, age) * (poisson ? 2.8f : 1.5f);
        a.Noeud.Transform = new Transform3D(new Basis(Vector3.Up, a.Cap) * new Basis(Vector3.Back, couche), a.Pos).ScaledLocal(Vector3.One * a.Ech);
    }

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("petite faune, pas");
        float dt = (float)delta;
        var j = _m.Joueur.GlobalPosition;
        foreach (var a in Betes)
        {
            if (a.Absent > 0) { a.Absent -= dt; if (a.Absent <= 0) Renait(a); continue; }
            if (a.Carcasse > 0) { Git(a, dt); continue; }
            bool poisson = a.Aliment == "poisson";
            var d = new Vector2(a.Pos.X - j.X, a.Pos.Z - j.Z);
            float dist = d.Length(); if (poisson && _m.Joueur.Plonge) dist = new Vector2(dist, a.Pos.Y - j.Y - _m.Joueur.HauteurCorps * 0.6f).Length();
            // La lueur traverse le décor : on ne l'allume que lorsque la bête a les pattes dans l'eau.
            if (a.Noeud.GetChildCount() > 0) ((Node3D)a.Noeud.GetChild(0)).Visible = dist < 32f && _m.Joueur.ProfondeurEau > 0.1f;
            if (_nomade && (dist > 150f || a.Dessous && !_ile.Boyau(a.Pos + Vector3.Up * 0.4f, out _) || dist > 28f && a.Aliment == "proie" && ((Globe)_ile).Separe(a.Pos + Vector3.Up * 0.4f, j + Vector3.Up * 0.5f))) { Installe(a, j); continue; }
            if (dist > 130f) continue;
            // Une approche lente se remarque de plus près qu'une charge.
            if (a.Dessous && dist < 40f && ((Globe)_ile).Separe(a.Pos + Vector3.Up * 0.4f, j + Vector3.Up * 0.5f)) dist = 40f;
            float alerte = (poisson ? 3.2f : 5f) + _m.Joueur.VitesseSol * (poisson ? 0.8f : 1.25f);
            if (dist < alerte) a.Peur = poisson ? 1.4f : 2.6f;
            a.Peur -= dt; a.Minuterie -= dt;
            float vmax;
            if (a.Peur > 0)
            {
                float fuite = Mathf.Atan2(d.X, d.Y) + Mathf.Sin(a.Phase * 1.7f) * 0.55f;
                a.Cap = Mathf.LerpAngle(a.Cap, fuite, 1f - Mathf.Exp(-6f * dt));
                a.Souffle = Mathf.Max(0, a.Souffle - dt / (poisson ? 3.5f : 6f));
                // À bout de souffle, la proie devient rattrapable même par une bête moyenne.
                vmax = poisson ? Mathf.Lerp(1.3f, 3.4f, a.Souffle) : Mathf.Lerp(2.9f, 6.6f, a.Souffle);
            }
            else
            {
                a.Souffle = Mathf.Min(1, a.Souffle + dt / 10f);
                if (a.Minuterie <= 0) { a.Minuterie = R(1.5f, 5f); a.Cap += R(-1.4f, 1.4f); a.Vitesse = 0; }
                vmax = poisson ? 0.55f : (Mathf.Sin(a.Phase * 0.37f) > 0.25f ? 0.9f : 0f);
            }
            a.Fige -= dt;
            if (a.Fige > 0) { vmax = 0; a.Vitesse *= Mathf.Exp(-9f * dt); }
            a.Vitesse = Mathf.MoveToward(a.Vitesse, vmax, (poisson ? 7f : 16f) * dt);
            float pied = poisson ? 0 : _ile.HeightAt(a.Pos.X, a.Pos.Z);
            for (int k = 0; k < 7; k++)
            {
                float c = a.Cap + (k + 1) / 2 * (k % 2 == 0 ? 0.5f : -0.5f);
                float ax = a.Pos.X + Mathf.Sin(c) * 1.1f, az = a.Pos.Z + Mathf.Cos(c) * 1.1f;
                if (!Habitable(a, ax, az)) continue;
                // Elle contourne les rochers : à grimper d'un bond sur un bloc de trois mètres, elle affamait tout ce qui chasse à pied.
                if (!poisson && _ile.HeightAt(ax, az) - pied > 0.9f) continue;
                a.Cap = c;
                a.Pos += new Vector3(Mathf.Sin(c), 0, Mathf.Cos(c)) * a.Vitesse * dt;
                break;
            }
            a.Phase += dt * (1f + a.Vitesse * (poisson ? 3f : 1.6f));

            float y, tang = 0, lacet = 0;
            if (poisson && a.Prof < 0.5f && dist > 20f && _m.Joueur.Plonge && _m.Joueur.Fond > 2f) Etage(a, a.Pos.X, a.Pos.Z);   // hors de vue, les bancs descendent avec la bête
            if (poisson && a.Prof > 0.5f) { y = Nage(a, d, dt, out tang); lacet = Mathf.Sin(a.Phase * 2f) * 0.22f; }
            else if (poisson) { y = _ile.Eau(a.Pos.X, a.Pos.Z) - 0.17f * a.Ech + Mathf.Sin(a.Phase * 0.5f) * 0.04f; lacet = Mathf.Sin(a.Phase * 2f) * 0.22f; }
            else
            {
                float bond = a.Vitesse > 0.2f ? Mathf.Abs(Mathf.Sin(a.Phase * 1.5f)) : 0;
                y = (a.Dessous ? _ile.HeightAt(a.Pos.X, a.Pos.Z, a.Pos.Y + 0.4f) : _ile.HeightAt(a.Pos.X, a.Pos.Z)) + bond * (0.05f + a.Vitesse * 0.035f);
                tang = a.Vitesse > 0.2f ? -Mathf.Cos(a.Phase * 1.5f * 2f) * 0.18f : 0;
            }
            a.Pos.Y = y;
            a.Noeud.Transform = new Transform3D(new Basis(Vector3.Up, a.Cap + lacet) * new Basis(Vector3.Right, tang), a.Pos).ScaledLocal(Vector3.One * a.Ech);
        }
    }

    // ---------- Maillages (tête vers +Z) ----------

    static void Bloc(Facettes f, Random rng, Color c, params Vector3[] demi)
    {
        var p = new List<Vector3>();
        foreach (var q in demi) { p.Add(q); if (Mathf.Abs(q.X) > 0.001f) p.Add(new Vector3(-q.X, q.Y, q.Z)); }
        f.Enveloppe(p, (_, n) => Facettes.Nuance(c, (0.85f + 0.3f * (float)rng.NextDouble()) * (0.85f + 0.25f * n.Y)));
    }

    /// <summary>Rongeur maigre au dos voûté, longues oreilles rabattues.</summary>
    static Facettes Rongeur(Color poil)
    {
        var rng = new Random(2);
        var f = new Facettes();
        Bloc(f, rng, poil, new(0.075f, 0.12f, -0.20f), new(0.095f, 0.20f, -0.13f), new(0.05f, 0.33f, -0.09f), new(0.08f, 0.14f, 0.06f), new(0.045f, 0.27f, 0.07f), new(0.05f, 0.18f, 0.17f), new(0f, 0.36f, -0.06f), new(0f, 0.24f, -0.25f));
        Bloc(f, rng, Facettes.Nuance(poil, 1.1f), new(0.045f, 0.21f, 0.13f), new(0.052f, 0.29f, 0.17f), new(0.045f, 0.24f, 0.24f), new(0.015f, 0.21f, 0.33f), new(0.02f, 0.25f, 0.32f), new(0.02f, 0.33f, 0.19f));
        Bloc(f, rng, new Color(0.03f, 0.028f, 0.025f), new(0.049f, 0.262f, 0.245f), new(0.049f, 0.282f, 0.23f), new(0.03f, 0.27f, 0.27f), new(0.04f, 0.285f, 0.255f));
        for (int c = -1; c <= 1; c += 2)
        {
            f.Tube(new[] { new Vector3(c * 0.03f, 0.31f, 0.17f), new Vector3(c * 0.05f, 0.39f, 0.10f), new Vector3(c * 0.06f, 0.42f, 0.0f) }, new[] { 0.014f, 0.022f, 0f }, 4, Facettes.Nuance(poil, 0.8f), rng);
            f.Tube(new[] { new Vector3(c * 0.07f, 0.17f, -0.13f), new Vector3(c * 0.09f, 0.09f, -0.05f), new Vector3(c * 0.085f, 0.035f, -0.16f), new Vector3(c * 0.085f, 0.0f, -0.03f) }, new[] { 0.055f, 0.034f, 0.017f, 0f }, 4, Facettes.Nuance(poil, 0.85f), rng);
            f.Tube(new[] { new Vector3(c * 0.045f, 0.16f, 0.11f), new Vector3(c * 0.05f, 0.08f, 0.13f), new Vector3(c * 0.05f, 0f, 0.15f) }, new[] { 0.026f, 0.014f, 0.006f }, 4, Facettes.Nuance(poil, 0.85f), rng);
        }
        f.Tube(new[] { new Vector3(0, 0.22f, -0.23f), new Vector3(0.02f, 0.17f, -0.36f), new Vector3(-0.02f, 0.13f, -0.50f) }, new[] { 0.018f, 0.011f, 0f }, 3, Facettes.Nuance(poil, 0.7f), rng);
        return f;
    }

    /// <summary>Poisson sombre et trapu ; la dorsale fend la surface.</summary>
    static Facettes Poisson(Color c)
    {
        var rng = new Random(4);
        var f = new Facettes();
        Bloc(f, rng, c, new(0f, 0.13f, 0.02f), new(0.07f, 0.03f, 0.08f), new(0.06f, -0.06f, 0.05f), new(0f, -0.13f, 0.02f), new(0.03f, 0.02f, 0.30f), new(0f, -0.04f, 0.33f), new(0.015f, 0.02f, -0.30f), new(0.04f, 0.07f, -0.10f), new(0f, -0.07f, -0.18f));
        void Nageoire(Vector3 a, Vector3 b, Vector3 d) { f.Tri(a, b, d, Facettes.Nuance(c, 0.8f)); f.Tri(a, d, b, Facettes.Nuance(c, 0.7f)); }
        Nageoire(new(0, 0.10f, 0.10f), new(0, 0.29f, -0.07f), new(0, 0.08f, -0.14f));
        Nageoire(new(0, 0.01f, -0.27f), new(0, 0.19f, -0.47f), new(0, 0.0f, -0.38f));
        Nageoire(new(0, 0.01f, -0.27f), new(0, 0.0f, -0.38f), new(0, -0.17f, -0.46f));
        for (int s = -1; s <= 1; s += 2) Nageoire(new(s * 0.05f, -0.04f, 0.14f), new(s * 0.20f, -0.10f, 0.02f), new(s * 0.05f, -0.06f, 0.03f));
        return f;
    }
}
