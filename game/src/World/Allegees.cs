using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>
/// Formes allégées d'un maillage, tenues en même temps que lui : chaque tube, masse ou feuille s'écrit aussi en moins de
/// facettes. Le maillage de près n'en est pas changé d'un sommet, ni le tirage au sort.
/// </summary>
public partial class Facettes
{
    /// <summary>À moyenne distance, puis au loin. Nulles tant que rien n'a pu être simplifié.</summary>
    public Facettes Moyen, Loin;
    /// <summary>Vrai pendant la construction du catalogue : on tient les formes allégées.</summary>
    [ThreadStatic] public static bool Allege;
    /// <summary>Ramure cachée sous un houppier : au loin, ses rameaux ne sont pas dessinés.</summary>
    public bool Couvert;
    bool _seul;
    /// <summary>Compte les brins : au loin, on n'en garde qu'une partie.</summary>
    public int _tour;

    /// <summary>Exécute une écriture qui ne concerne que le maillage de près ; vrai s'il faut écrire les formes allégées à part.</summary>
    public bool Seul(Action pres)
    {
        if (!Allege) { pres(); return false; }
        if (Moyen == null) { Moyen = Copie(); Loin = Copie(); }
        bool avant = _seul; _seul = true; pres(); _seul = avant; return !avant;
    }

    Facettes Copie() { var f = new Facettes(); f.V.AddRange(V); f.N.AddRange(N); f.C.AddRange(C); return f; }

    /// <summary>Repeint tous les sommets, à toutes les distances.</summary>
    public Facettes Repeint(Func<Color, Color> k)
    {
        foreach (var f in new[] { this, Moyen, Loin }) if (f != null) for (int i = 0; i < f.C.Count; i++) f.C[i] = k(f.C[i]);
        return this;
    }

    /// <summary>Tube réduit : « cotes » pans, un point sur « pas », bout fermé en pointe s'il est mince.</summary>
    static void Fut(Facettes f, IList<Vector3> pts, IList<float> rayons, int cotes, int pas, float phase, Color col, bool pointe)
    {
        int n = pts.Count; var ids = new List<int>(); for (int i = 0; i < n - 1; i += pas) ids.Add(i); ids.Add(n - 1);
        var dir0 = (pts[1] - pts[0]).Normalized(); var u = Mathf.Abs(dir0.Y) < 0.9f ? dir0.Cross(Vector3.Up).Normalized() : dir0.Cross(Vector3.Right).Normalized(); Vector3[] prev = null;
        for (int j = 0; j < ids.Count; j++)
        {
            int i = ids[j]; var d = (pts[j == ids.Count - 1 ? i : ids[j + 1]] - pts[j == 0 ? i : ids[j - 1]]).Normalized(); u = (u - d * u.Dot(d)).Normalized(); var v = d.Cross(u); bool fin = j == ids.Count - 1, bout = rayons[i] < 1e-3f || (fin && pointe);
            var a = (pts[i] + (j > 0 ? pts[ids[j - 1]] : pts[i])) * 0.5f; var ring = new Vector3[cotes];
            for (int k = 0; k < cotes; k++) { float t = phase + k * Mathf.Tau / cotes; ring[k] = pts[i] + (u * Mathf.Cos(t) + v * Mathf.Sin(t)) * rayons[i]; }
            if (prev != null) for (int k = 0; k < cotes; k++)
            {
                int k1 = (k + 1) % cotes; float n1 = 1f + ((k * 5 + j * 3) % 7 - 3) * 0.035f;
                if (bout) { f.TriDehors(prev[k], prev[k1], pts[i], a, Nuance(col, n1)); continue; }
                f.TriDehors(prev[k], prev[k1], ring[k], a, Nuance(col, n1)); f.TriDehors(prev[k1], ring[k1], ring[k], a, Nuance(col, n1 * 0.97f));
                if (fin) f.TriDehors(ring[k], ring[k1], pts[i] + d * rayons[i] * 0.2f, pts[ids[j - 1]], col);
            }
            prev = ring;
        }
    }

    void FutsAlleges(IList<Vector3> pts, IList<float> rayons, int cotes, float phase, Color col)
    {
        int n = pts.Count; bool court = n <= 4, mince = cotes <= 5;
        Fut(Moyen, pts, rayons, cotes <= 5 ? 3 : cotes == 6 ? 4 : 5, cotes == 3 && court ? n - 1 : court && mince ? Math.Max(1, n - 1) : court ? 1 : 2, phase, col, false);
        if (Couvert && cotes <= 4) return;
        Fut(Loin, pts, rayons, cotes >= 7 ? 4 : 3, court ? (mince ? n - 1 : 2) : 3, phase, col, mince);
    }
}

/// <summary>Formes d'un modèle selon la distance.</summary>
public partial class Modele
{
    /// <summary>En deçà de D0 (m), le modèle est entier ; au-delà de D1, réduit à sa silhouette.</summary>
    public float D0 = 1e9f, D1 = 1e9f;
    /// <summary>Semé par petites cases dont tous les brins changent de forme ensemble (herbes).</summary>
    public bool Tapis;
    Material _bois, _feuilles, _lueur;
    readonly List<Mesh>[] _formes = new List<Mesh>[5];

    /// <summary>Fixe les distances d'après la taille du modèle. À appeler une fois les couleurs posées.</summary>
    public void Prepare(Material bois, Material feuilles, Material lueur)
    {
        _bois = bois; _feuilles = feuilles; _lueur = lueur; float h = 0; bool reduit = false; int n = 0;
        foreach (var f in new[] { Bois, Feuilles, Lueur }) if (f != null) { reduit |= f.Moyen != null; n += f.Triangles; foreach (var v in f.V) h = Mathf.Max(h, v.Length()); }
        if (!reduit || n < 18) return;
        if (Tapis) { D0 = 22f; D1 = 33f; if (Portee > 100f) { D0 = 34f; D1 = 64f; } return; }
        D0 = Mathf.Clamp(11f + 3f * h, Matiere == null ? 21f : 13f, 33f); D1 = D0 * 2f;
    }

    static Facettes Forme(Facettes f, int k) => f == null ? null : k == 0 ? f : k == 1 ? f.Moyen ?? f : f.Loin ?? f;

    /// <summary>Vrai si ses changements de forme se fondent : matières opaques du décor, hors des tapis d'herbe.</summary>
    public bool Fondable => _fondable ??= D0 < 1e8f && !Tapis && Mailles.TrueForAll(m => Fondu(m) != null) && Formes(1).TrueForAll(m => Fondu(m) != null) && Formes(2).TrueForAll(m => Fondu(m) != null);
    bool? _fondable;
    static readonly Dictionary<Material, Material> Fondus = new();
    /// <summary>Oublie les matières du monde quitté.</summary>
    public static void Oublie() => Fondus.Clear();

    /// <summary>La même matière, qui s'efface point par point autour d'une distance donnée ; nulle pour une matière qui ne s'y prête pas.</summary>
    public Material Fondu(Mesh maille)
    {
        if (maille.GetSurfaceCount() != 1 || maille.SurfaceGetMaterial(0) is not ShaderMaterial m || !m.Shader.Code.Contains("#ifdef FONDU")) return null;
        if (Fondus.TryGetValue(m, out var f)) return f; if (Fondus.Count > 24) Fondus.Clear();
        var c = (ShaderMaterial)m.Duplicate(); c.Shader = new Shader { Code = m.Shader.Code.Replace("shader_type spatial;", "shader_type spatial;\n#define FONDU") }; return Fondus[m] = c;
    }

    /// <summary>Maillages d'une forme : 0 de près, 1 à moyenne distance, 2 au loin (bois et feuilles réunis), 3 et 4 : ce qui porte l'ombre, d'un seul tenant.</summary>
    public List<Mesh> Formes(int k)
    {
        if (k == 0 || D0 > 1e8f && k < 3) return Mailles;
        if (_formes[k] is { } l) return l; _formes[k] = l = new();
        void M(Material mat, params Facettes[] fs)
        {
            var t = new Facettes(); foreach (var f in fs) if (f != null) { t.V.AddRange(f.V); t.N.AddRange(f.N); t.C.AddRange(f.C); }
            if (t.V.Count > 0) l.Add(t.Maillage(mat));
        }
        int q = k >= 3 ? k - 2 : k; Facettes b = Forme(Bois, q), v = Forme(Feuilles, q), e = Forme(Lueur, q); bool vert = v is { V.Count: > 0 };
        if (k == 1) { M(_bois, b); M(_feuilles, v); M(_lueur, e); }
        else if (k == 2) { M(vert ? _feuilles : _bois, b, v); M(_lueur, e); }
        else M(vert ? _feuilles : _bois, b, v, Eclat == null ? e : null);   // le cristal, transparent, n'a jamais porté d'ombre
        return l;
    }
}

/// <summary>
/// Tous les exemplaires d'un modèle dans une parcelle. Chacun prend sa forme selon sa propre distance à la caméra ; les tampons
/// ne sont refaits que lorsqu'un exemplaire change de forme.
/// </summary>
public class Essaim
{
    static float PorteeOmbre => Core.Reglages.Ombres + 4f;
    /// <summary>Distances de changement de forme, selon la qualité choisie.</summary>
    float D0 => _m.D0 < 1e8f ? _m.D0 * Core.Reglages.Detail : _m.D0;
    float D1 => _m.D1 < 1e8f ? _m.D1 * Core.Reglages.Detail : _m.D1;
    readonly Modele _m; readonly float[] _t; readonly Vector3[] _p; readonly byte[] _forme, _ombre; readonly Node3D _parent; readonly MultiMeshInstance3D[][] _n = new MultiMeshInstance3D[9][];
    readonly float _marge; readonly bool _petit, _fond; bool _pose;

    public Essaim(Modele m, float[] tampon, Node3D parent)
    {
        _m = m; _t = tampon; _parent = parent; int n = tampon.Length / 16;
        _petit = m.Portee < 130f; _marge = m.Tapis ? 7f : 0f; _fond = m.Fondable;
        if (m.Tapis) { var c = Vector3.Zero; for (int i = 0; i < n; i++) c += O(i); _p = new[] { c / n }; } else { _p = new Vector3[n]; for (int i = 0; i < n; i++) _p[i] = O(i); }
        _forme = new byte[_p.Length]; _ombre = new byte[_p.Length];
    }
    Vector3 O(int i) => new(_t[i * 16 + 3], _t[i * 16 + 7], _t[i * 16 + 11]);

    /// <summary>La qualité a changé : tout se choisit de nouveau.</summary>
    public void Oublie() => _pose = false;

    /// <summary>Choisit les formes pour une caméra donnée, dans le repère de la parcelle. Vrai si quelque chose a changé.</summary>
    public bool Suit(Vector3 cam)
    {
        bool forme = !_pose, ombre = !_pose; float fin = _petit ? _m.Portee * (_m.Souple ? Core.Reglages.Herbe : 1f) + _marge : 1e9f, d0 = D0, d1 = D1, om = PorteeOmbre;
        for (int i = 0; i < _p.Length; i++)
        {
            float d = _p[i].DistanceTo(cam); int f = _forme[i], o = _ombre[i];
            // Un peu de retard dans les deux sens : rien ne clignote quand la bête piétine.
            float J(int de, int seuil) => _pose && de < seuil ? 1.2f : _pose ? -1.2f : 0f;
            // Autour de chaque changement, les deux formes sont dessinées et se croisent en fondu (4 : entière et moyenne, 5 : moyenne et silhouette).
            bool Croise(float seuil, int code) => _fond && seuil < 1e8f && Mathf.Abs(d - seuil) < (f == code ? 4.4f : 3.4f);
            int nf = d > fin + J(f == 3 ? 3 : 0, 3) ? 3 : Croise(d1, 5) ? 5 : Croise(d0, 4) ? 4 : d > d1 + (_fond ? 0 : J(f, 2)) ? 2 : d > d0 + (_fond ? 0 : J(f, 1)) ? 1 : 0;
            int no = !_m.Ombre || d > om + J(o, 2) ? 2 : d0 < 1e8f && d > d0 + J(o, 1) ? 1 : 0;
            if (nf != f) { _forme[i] = (byte)nf; forme = true; } if (no != o) { _ombre[i] = (byte)no; ombre = true; }
        }
        _pose = true;
        if (forme) { for (int k = 0; k < 3; k++) Verse(k, _forme, k, false); if (_fond) for (int k = 5; k < 9; k++) Verse(k, _forme, k < 7 ? 4 : 5, false); }
        if (ombre && _m.Ombre) for (int k = 0; k < 2; k++) Verse(3 + k, _ombre, k, true);
        return forme || ombre;
    }

    void Verse(int k, byte[] choix, int voulu, bool ombre)
    {
        int n = 0; if (_m.Tapis) n = choix[0] == voulu ? Mathf.CeilToInt(_t.Length / 16 * Core.Reglages.Densite) : 0; else foreach (var c in choix) if (c == voulu) n++;
        if (n == 0) { if (_n[k] != null) foreach (var x in _n[k]) x.Visible = false; return; }
        var t = _t;
        if (_m.Tapis && n * 16 < _t.Length) t = _t[..(n * 16)];   // tirés au hasard : les premiers couvrent toute la case
        else if (n * 16 < _t.Length) { t = new float[n * 16]; int o = 0; for (int i = 0; i < choix.Length; i++) if (choix[i] == voulu) { Array.Copy(_t, i * 16, t, o, 16); o += 16; } }
        // Cases 5 à 8 : la forme qui s'efface puis celle qui paraît, pour chacun des deux changements.
        var formes = _m.Formes(k < 5 ? k : k == 5 ? 0 : k == 8 ? 2 : 1);
        if (_n[k] == null)
        {
            _n[k] = new MultiMeshInstance3D[formes.Count];
            for (int j = 0; j < formes.Count; j++)
            {
                _n[k][j] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = formes[j] }, VisibilityRangeEnd = ombre || _petit ? 0f : _m.Portee + 32f, CastShadow = ombre ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off };
                if (k >= 5) _n[k][j].MaterialOverride = _m.Fondu(formes[j]);
                _parent.AddChild(_n[k][j]);
            }
        }
        if (k >= 5) foreach (var x in _n[k]) x.SetInstanceShaderParameter("fondu", new Vector2(k < 7 ? D0 : D1, k % 2 == 1 ? 1f : -1f));
        for (int j = 0; j < formes.Count; j++) { var x = _n[k][j]; x.Multimesh.InstanceCount = n; x.Multimesh.Buffer = t; x.CustomAabb = Boite(t, formes[j].GetAabb()); x.Visible = true; }
    }

    /// <summary>Boîte d'un essaim, d'après l'origine et l'échelle de chaque exemplaire.</summary>
    static Aabb Boite(float[] t, Aabb maille)
    {
        Vector3 a = Vector3.One * 1e9f, b = -a; float e = 0;
        for (int i = 0; i < t.Length; i += 16) { var o = new Vector3(t[i + 3], t[i + 7], t[i + 11]); a = a.Min(o); b = b.Max(o); e = Mathf.Max(e, t[i + 1] * t[i + 1] + t[i + 5] * t[i + 5] + t[i + 9] * t[i + 9]); e = Mathf.Max(e, t[i] * t[i] + t[i + 4] * t[i + 4] + t[i + 8] * t[i + 8]); }
        float r = Mathf.Sqrt(e) * Mathf.Max(maille.Position.Length(), maille.End.Length()); return new Aabb(a - Vector3.One * r, b - a + Vector3.One * 2 * r);
    }
}

public partial class Globe
{
    /// <summary>Essaims d'une parcelle, et l'endroit d'où ils ont été réglés pour la dernière fois.</summary>
    class Reglage { public readonly List<Essaim> L = new(); public Vector3 Centre, Vu = Vector3.One * 1e9f; }

    /// <summary>Règle les formes du décor sur la caméra ; « tout » : sans compter le temps (arrivée, captures, essais).</summary>
    public void SuitFormes(bool tout) { if (FormesFigees) return; ulong t = Time.GetTicksUsec(); RegleFormes(tout, t); if (!tout) { float ms = (Time.GetTicksUsec() - t) / 1000f; PicFormes = Mathf.Max(PicFormes, ms); SommeFormes += ms; } }
    /// <summary>Temps passé à changer les formes, en millisecondes : pire image, et total (essais).</summary>
    public float PicFormes, SommeFormes;
    /// <summary>Retient les changements de forme (captures : la même image avant et après).</summary>
    public bool FormesFigees;

    readonly List<(ShaderMaterial m, float portee, float approche)> _brins = new();
    /// <summary>Portée de l'herbe et des algues selon la qualité ; relevée une fois, réappliquée à chaque changement.</summary>
    void RegleQualite()
    {
        if (_brins.Count == 0) foreach (var m in Herbes) if (m.GetShaderParameter("portee") is { VariantType: Variant.Type.Float } p) _brins.Add((m, (float)p, m.GetShaderParameter("approche") is { VariantType: Variant.Type.Float } a ? (float)a : 0f));
        foreach (var (m, p, a) in _brins) { m.SetShaderParameter("portee", p * Core.Reglages.Herbe); if (a > 0) m.SetShaderParameter("approche", a * Core.Reglages.Herbe); }
        foreach (var p in _actives) foreach (var r in new[] { p.RGrands, p.RPetits }) if (r != null) { r.Vu = Vector3.One * 1e9f; foreach (var e in r.L) e.Oublie(); }
    }

    void RegleFormes(bool tout, ulong t0)
    {
        var cam = GetViewport()?.GetCamera3D(); var o = VersPlanete(cam != null && cam.IsInsideTree() ? cam.GlobalPosition : Vector3.Zero);
        foreach (var p in _actives)
        {
            if (p.Dist > PorteeDecor * 1.2f) break;
            foreach (var r in new[] { p.RGrands, p.RPetits })
            {
                if (r == null) continue; float bouge = r.Vu.DistanceTo(o), loin = r.Centre.DistanceTo(o);
                // Une parcelle lointaine peut attendre : rien n'y change avant que la caméra n'ait vraiment bougé.
                if (bouge < (tout ? 0.01f : loin > 170f ? 20f : 1.5f)) continue;
                r.Vu = o; foreach (var e in r.L) e.Suit(o - r.Centre);
                if (!tout && Time.GetTicksUsec() - t0 > 1500) return;
            }
        }
    }

    Reglage PoseLots(Node3D n, Semences s)
    {
        n.Position = s.Centre; var r = new Reglage { Centre = s.Centre };
        foreach (var ((id, _), l) in s.Lots) r.L.Add(new Essaim(Catalogue.Tous[id], l.ToArray(), n));
        var cam = GetViewport()?.GetCamera3D(); r.Vu = VersPlanete(cam != null && cam.IsInsideTree() ? cam.GlobalPosition : Vector3.Zero); foreach (var e in r.L) e.Suit(r.Vu - r.Centre);
        return r;
    }
}
