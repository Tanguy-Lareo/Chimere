using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

/// <summary>
/// Corps visible d'une cellule : paroi du fond, organes internes, appendices, membrane translucide. L'origine est le
/// centre, le nez pointe vers +x ; toute la déformation vient de l'<see cref="Organisme"/> par les uniformes.
/// </summary>
public partial class Apparence : Node3D
{
    class Interne { public MeshInstance3D N; public Vector3 Repos; public Vector3 Taille; public Vector2 Ecart, VEcart; public float Mollesse; }

    readonly List<Interne> _internes = new();
    readonly List<MeshInstance3D> _avales = new();
    MeshInstance3D _paroi, _membrane, _appendices;
    ShaderMaterial _mParoi, _mMembrane, _mAppendices;
    Forme _forme; Teintes _t; Plan _plan;
    static readonly Dictionary<Espece, ArrayMesh> _garnitures = new();
    readonly Godot.Collections.Array<Vector4> _bras = new();
    Vector2 _vitAvant;
    public float Fondu = 1f;

    /// <summary>Un maillage à fabriquer : le calcul, pur, peut se faire hors du fil du jeu ; la pose appelle le moteur.</summary>
    public record Piece(Func<Mailles.Toile> Taille, Action<Mailles.Toile> Range);

    /// <summary>Les maillages de toutes les espèces, fabriqués d'avance : aucun à-coup quand l'une d'elles apparaît.</summary>
    public static IEnumerable<Piece> Pieces()
    {
        foreach (var (f, n) in Bestiaire.Tous.Select(e => (e.Forme, e.Frequence)).Append((Forme.Fuseau, Bestiaire.Joueur.Frequence)).Distinct()) yield return new(() => Mailles.TailleCorps(f, n), t => Mailles.RangeCorps(f, n, t));
        foreach (var e in Bestiaire.Tous) yield return new(() => Garnit(e, e.Plan), t => _garnitures[e] = t.Maillage());
        for (int v = 0; v < 8; v++) for (int f = 1; f <= 3; f++) { int a = f, b = v; yield return new(() => Mailles.TailleBoule(a, b), t => Mailles.RangeBoule(a, b, t)); }
    }

    public static void Libere() => _garnitures.Clear();

    public void Construit(Espece e, Plan plan, bool partage)
    {
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
        _internes.Clear(); _avales.Clear(); _forme = e.Forme; _t = e.Teintes; _plan = plan;
        var corps = Mailles.Corps(e.Forme, e.Frequence);
        _paroi = Ajoute(corps, _mParoi = Matieres.Neuve("paroi"), -0.45f); _membrane = Ajoute(corps, _mMembrane = Matieres.Neuve("membrane"), 0.45f);
        foreach (var m in new[] { _mParoi, _mMembrane })
        {
            m.SetShaderParameter("clair", Matieres.V(_t.Clair)); m.SetShaderParameter("ombre", Matieres.V(_t.Ombre)); m.SetShaderParameter("lisere", Matieres.V(_t.Lisere));
            m.SetShaderParameter("dessous", Matieres.V(_t.Dessous)); m.SetShaderParameter("opacite", _t.Opacite);
        }
        _mMembrane.SetShaderParameter("epaisseur", (float)plan.Nombre(Organite.Paroi));
        if (!partage || !_garnitures.TryGetValue(e, out var g)) { g = Garnit(e, plan).Maillage(); if (partage) _garnitures[e] = g; }
        _mAppendices = Matieres.Neuve("appendice"); if (g.GetSurfaceCount() > 0) _appendices = Ajoute(g, _mAppendices, 0);
        Organes(e, plan);
        foreach (var m in new[] { _mParoi, _mMembrane, _mAppendices }) m.SetShaderParameter("nb_bras", e.Forme == Forme.Amibe ? Mailles.BoutsAmibe.Length : 0);
    }

    MeshInstance3D Ajoute(Mesh m, Material mat, float tri)
    {
        var n = new MeshInstance3D { Mesh = m, MaterialOverride = mat, SortingOffset = tri, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-7, -5, -2.5f), new Vector3(12, 10, 5)) };
        AddChild(n); return n;
    }

    void Interne_(Vector3 pos, Vector3 taille, Material mat, float mollesse, int freq = 2, int variante = 0)
    {
        var n = new MeshInstance3D { Mesh = Mailles.Boule(freq, variante), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = pos, Scale = taille, Rotation = new Vector3(0.3f + variante, 0.9f * variante, 0.5f) };
        AddChild(n); _internes.Add(new Interne { N = n, Repos = pos, Taille = taille, Mollesse = mollesse });
    }

    void Organes(Espece e, Plan plan)
    {
        var noyau = Matieres.Facette(_t.Noyau); var vac = Matieres.Facette(_t.Vacuole);
        switch (e.Forme)
        {
            case Forme.Fuseau:
                Interne_(new(-0.02f, 0.03f, 0.05f), Vector3.One * 0.62f, noyau, 1f);
                Interne_(new(0.74f, -0.16f, 0.12f), Vector3.One * 0.34f, vac, 1.6f, 2, 1); Interne_(new(-0.82f, 0.15f, 0.12f), Vector3.One * 0.20f, vac, 2f, 2, 2); break;
            case Forme.Goutte: Interne_(new(0.10f, 0.02f, 0), Vector3.One * 0.40f, noyau, 1.2f); break;
            case Forme.Pantoufle: Interne_(new(-0.10f, 0.10f, 0.30f), new Vector3(0.66f, 0.30f, 0.30f), noyau, 0.8f); break;
            case Forme.Lance:
                Interne_(new(-0.55f, 0f, 0), new Vector3(0.50f, 0.36f, 0.36f), noyau, 1f); Interne_(new(0.18f, -0.05f, 0.1f), Vector3.One * 0.20f, vac, 1.8f, 2, 1); Interne_(new(-1.22f, 0.02f, 0.05f), Vector3.One * 0.13f, vac, 1.8f, 2, 2); break;
            case Forme.Amibe: Interne_(new(0.0f, 0.05f, 0.05f), Vector3.One * 0.58f, noyau, 1.3f); break;
            case Forme.Larve: Interne_(new(-0.1f, 0, 0), new Vector3(0.6f, 0.36f, 0.36f), noyau, 0.8f, 1); break;
            default: Interne_(Vector3.Zero, Vector3.One * 0.46f, noyau, 1f); Interne_(new(0.45f, 0.38f, 0.1f), Vector3.One * 0.16f, vac, 2f, 1, 1); Interne_(new(-0.30f, -0.52f, 0.1f), Vector3.One * 0.13f, vac, 2f, 1, 2); break;
        }
        foreach (var p in plan.Poses)
        {
            float r = Mailles.RayonVers(e.Forme, p.Angle); var d = new Vector3(Mathf.Cos(p.Angle), Mathf.Sin(p.Angle), 0);
            if (p.O == Organite.Tache)
            {
                Interne_(d * r * 0.80f + Vector3.Back * 0.16f, Vector3.One * 0.13f, Matieres.Facette(new Color(0.70f, 0.24f, 0.13f)), 0.3f, 2, 3);
                Interne_(d * r * 0.85f + Vector3.Back * 0.25f, Vector3.One * 0.06f, Matieres.Facette(new Color(0.09f, 0.05f, 0.05f)), 0.3f, 1, 4);
            }
            if (p.O == Organite.Machoire && e.Forme != Forme.Amibe) Interne_(d * r * 0.82f, new Vector3(0.24f, 0.20f, 0.22f), Matieres.Facette(new Color(0.30f, 0.09f, 0.09f)), 0.2f, 2, 5);
        }
        var rng = new Random(5); int i = 0;
        foreach (var p in plan.Poses.Where(p => Organites.Fiche(p.O).Interne))
        {
            if (p.O == Organite.Toxine) Interne_(new(-0.55f - 0.3f * (i % 2), -0.36f + 0.60f * (i % 2), 0.34f), Vector3.One * 0.22f, Matieres.Facette(new Color(0.52f, 0.26f, 0.62f)), 1.8f, 2, 6);
            if (p.O == Organite.Chloroplaste)
                for (int k = 0; k < 6; k++) { float a = k * 1.05f + i; Interne_(new(0.12f + 0.80f * Mathf.Cos(a), 0.66f * Mathf.Sin(a), 0.28f + 0.1f * (k % 2)), new Vector3(0.13f, 0.09f, 0.09f), Matieres.Algue, 2f, 1, k % 3); }
            i++;
        }
    }

    /// <summary>Cils, flagelles, piquants, bouche : un seul maillage. Calcul pur, sans appel au moteur.</summary>
    static Mailles.Toile Garnit(Espece e, Plan plan)
    {
        var t = new Mailles.Toile(); var f = e.Forme; var c = e.Teintes.Cil; var sombre = c * 0.86f; var rng = new Random(31);
        float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        void Cil(float a, float lg, float ep, float courbure) => Mailles.Corne(t, f, a, R(-0.10f, 0.22f), lg, ep, courbure, Mailles.Genre.Cil, a * 3.2f, c, sombre, 5, 6, 0.05f, 0, 0, 0.72f);
        if (f == Forme.Pantoufle) for (int i = 0; i < 40; i++) { float a = (i + R(-0.3f, 0.3f)) * Mathf.Tau / 40; Cil(a, R(0.24f, 0.32f), 0.034f, (Mathf.Sin(a) >= 0 ? 1.5f : -1.5f) * R(0.7f, 1.2f)); }
        if (f == Forme.Larve) for (int i = -1; i <= 1; i += 2) for (int k = 0; k < 3; k++) Mailles.Corne(t, f, i * (1.15f + k * 0.6f), 0, 0.55f, 0.07f, i * 1.3f, Mailles.Genre.Crochet, 0, c, new Color(0.35f, 0.12f, 0.12f), 4, 4, 0.05f, 0, i * 0.4f);
        foreach (var p in plan.Poses)
        {
            float a = p.Angle;
            switch (p.O)
            {
                case Organite.Cils:
                    // Une touffe couvre 110° : trois touffes ceinturent le corps.
                    for (int i = 0; i < 9; i++) { float b = a + Mathf.DegToRad(-52f + 13f * i + R(-4f, 4f)); if (Mathf.Abs(Mathf.AngleDifference(b, Mathf.Pi)) < 0.14f) continue; Cil(b, R(0.27f, 0.40f), 0.040f, (Mathf.Sin(b) >= 0 ? 1f : -1f) * R(1.0f, 1.7f)); }
                    break;
                case Organite.Flagelle: Mailles.Flagelle(t, f, a, f == Forme.Goutte ? 2.7f : 3.4f, f == Forme.Goutte ? 0.075f : 0.115f, a, e.Teintes.Flagelle, e.Teintes.Flagelle * 1.16f, Mailles.Genre.Flagelle, f == Forme.Goutte ? 14 : 22); break;
                case Organite.Piquant:
                    float l = f == Forme.Astre ? R(0.75f, 1.25f) : 0.80f; Mailles.Corne(t, f, a, f == Forme.Astre ? R(-0.5f, 0.6f) : 0, l, f == Forme.Astre ? 0.050f : 0.12f, 0, Mailles.Genre.Rigide, 0, c, f == Forme.Astre ? new Color(0.62f, 0.50f, 0.36f) : new Color(0.52f, 0.24f, 0.18f), 5, 4, 0.10f, 0, 0, 0.9f); break;
                case Organite.Filtre when f != Forme.Goutte:
                    for (int i = 0; i < 9; i++) { float b = a + (i - 4) * 0.115f; Mailles.Corne(t, f, b, R(-0.2f, 0.25f), f == Forme.Pantoufle ? 0.24f : 0.34f, 0.042f, (i - 4) * -0.18f, Mailles.Genre.Cil, i * 0.8f, new Color(0.72f, 0.80f, 0.52f), new Color(0.86f, 0.88f, 0.66f), 4, 5, 0.05f, (i - 4) * 0.10f, 0, 0.7f); }
                    break;
                case Organite.Machoire when f != Forme.Amibe:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Mailles.Corne(t, f, a + s * 0.36f, 0, 0.78f, 0.115f, -s * 1.45f, Mailles.Genre.Crochet, 0, c, new Color(0.34f, 0.12f, 0.10f), 5, 7, 0.10f, s * 0.15f, s, 0.8f);
                        Mailles.Corne(t, f, a + s * 0.20f, 0.18f, 0.36f, 0.06f, -s * 0.9f, Mailles.Genre.Crochet, 0, c, new Color(0.40f, 0.16f, 0.12f), 4, 4, 0.06f, 0, s * 0.7f, 0.8f);
                    }
                    break;
                case Organite.Trompe: Mailles.Flagelle(t, f, a, f == Forme.Larve ? 0.9f : 0.95f, 0.13f, 0, new Color(0.80f, 0.60f, 0.52f), new Color(0.62f, 0.34f, 0.30f), Mailles.Genre.Trompe, 6); break;
            }
        }
        return t;
    }

    /// <summary>Recopie l'état de l'organisme ; « t » en secondes de jeu.</summary>
    public void Montre(Organisme o, float dt)
    {
        Position = new Vector3(o.Pos.X, o.Pos.Y, o.Z); Rotation = new Vector3(0, 0, o.Cap); Scale = Vector3.One * Mathf.Max(o.R, 0.001f);
        _bras.Clear(); for (int i = 0; i < 5; i++) _bras.Add(o.Bras[i]);
        foreach (var m in new[] { _mParoi, _mMembrane, _mAppendices })
        {
            m.SetShaderParameter("anneau", o.Anneau); m.SetShaderParameter("etire", o.Etire); m.SetShaderParameter("courbe", o.Courbe); m.SetShaderParameter("roulis", o.Roulis);
            if (_forme == Forme.Amibe) m.SetShaderParameter("bras", _bras);
        }
        _mMembrane.SetShaderParameter("choc", o.Choc); _mMembrane.SetShaderParameter("fondu", Fondu); _mParoi.SetShaderParameter("fondu", Fondu);
        _mAppendices.SetShaderParameter("phase", o.Phase); _mAppendices.SetShaderParameter("ampleur", o.Effort); _mAppendices.SetShaderParameter("morsure", o.Morsure); _mAppendices.SetShaderParameter("traine", o.Traine);

        // Les organes flottent : ils prennent du retard sur le corps.
        var acc = dt > 0 ? ((o.Vit - _vitAvant) / dt).LimitLength(60) / o.R : Vector2.Zero; _vitAvant = o.Vit; acc = acc.Rotated(-o.Cap);
        foreach (var i in _internes)
        {
            float d = Mathf.Min(dt, 1 / 30f);
            i.VEcart += (-i.Ecart * 70f - i.VEcart * 7f - acc * 0.32f * i.Mollesse) * d; i.Ecart = (i.Ecart + i.VEcart * d).LimitLength(0.16f);
            float a = Mathf.Atan2(i.Repos.Y, i.Repos.X), pres = new Vector2(i.Repos.X, i.Repos.Y).Length();
            float e = 1f + o.Ecart(a) * 0.7f * Mathf.Min(pres * 1.4f, 1f);
            i.N.Position = new Vector3(i.Repos.X * e * o.Etire + i.Ecart.X, i.Repos.Y * e / Mathf.Sqrt(o.Etire) + i.Ecart.Y + Courbure(o, i.Repos.X), i.Repos.Z);
        }
        // Proies avalées : on les voit fondre.
        for (int k = 0; k < Mathf.Max(o.Avales.Count, _avales.Count); k++)
        {
            if (k >= _avales.Count) { var n = new MeshInstance3D { Mesh = Mailles.Boule(2, 7), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); _avales.Add(n); }
            bool la = k < o.Avales.Count; _avales[k].Visible = la; if (!la) continue;
            var v = o.Avales[k]; _avales[k].MaterialOverride = v.Matiere; _avales[k].Position = new Vector3(v.Place.X, v.Place.Y, 0.30f); _avales[k].Scale = Vector3.One * Mathf.Max(0.01f, v.Rayon * Mathf.Sqrt(Mathf.Max(0, 1f - v.Age)));
        }
    }

    static float Courbure(Organisme o, float x) { float ar = Mathf.Max(0.4f - x, 0); return o.Courbe * ar * ar * 0.45f; }
}
