using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// La planète dans la scène. Elle roule sous la bête, qui reste au sommet : tout le jeu garde Y pour « haut ».
/// Terrain, décor, collisions et lieux se chargent par parcelles autour du joueur, calculés hors du fil principal.
/// </summary>
public partial class Globe : Terrain
{
    public readonly Planete P;
    public readonly Catalogue Catalogue;
    /// <summary>Rotation planète → scène ; le centre est en (0, -Rayon, 0).</summary>
    Quaternion _q = Quaternion.Identity;
    Basis _inv = Basis.Identity;
    readonly float _r;
    /// <summary>Chemin parcouru depuis l'arrivée, dans le plan : ce qui dérive avec le monde (vent, vagues, neige) s'y accroche.</summary>
    Vector2 _defile;

    // Portées (m), mesurées au sol depuis le joueur jusqu'au centre d'une parcelle.
    const float PorteeSol = 640f, PorteeFin = 175f, PorteeMoyen = 340f, PorteeDetail = 118f, PorteeCorps = 92f, PorteeLieu = 460f, PorteeAppel = 560f;

    readonly Vector4[][] _foulees = { new Vector4[10], new Vector4[14] }; readonly int[] _nbFoulees = new int[2]; readonly Vector4[] _toutesFoulees = new Vector4[24];
    /// <summary>Troncs, rochers et grands reliefs déjà semés autour de la bête (jusqu'à la portée du décor) : point de la planète et rayon.</summary>
    public List<(Vector3 p, float r)> Encombrement()
    {
        var l = new List<(Vector3, float)>(); foreach (var p in _actives) if (p.Semis != null) foreach (var (q, t) in p.Semis.Obstacles) { float e = t.Basis.X.Length(), r = Catalogue.Tous[q].RayonTronc; l.Add((t.Origin, r > 0 ? r * e * 1.15f : e * 0.55f)); } return l;
    }

    /// <summary>Grands reliefs posés près d'ici (mesas, pics, basaltes) : place sur la planète, rayon, modèle. Pour les essais.</summary>
    public List<(Vector3 o, float r, int id)> Reliefs()
    {
        var l = new List<(Vector3, float, int)>(); foreach (var p in _actives) if (p.Semis != null) foreach (var (q, t) in p.Semis.Obstacles) if (Catalogue.Tous[q].Concave) l.Add((t.Origin, Catalogue.Tous[q].RayonTronc, q)); return l;
    }

    /// <summary>Herbe couchée : par le grand prédateur (0, dix points au plus) ou par les bêtes qui vont boire (1, quatorze). Points de la scène et rayons.</summary>
    public void Foule(int qui, Vector4[] points, int n)
    {
        n = Mathf.Min(n, _foulees[qui].Length); if (n == 0 && _nbFoulees[qui] == 0) return; Array.Copy(points, _foulees[qui], n); _nbFoulees[qui] = n;
        int k = 0; for (int q = 0; q < 2; q++) for (int i = 0; i < _nbFoulees[q]; i++) _toutesFoulees[k++] = _foulees[q][i];
        foreach (var m in Herbes) { m.SetShaderParameter("foulees", _toutesFoulees); m.SetShaderParameter("nb_foulees", k); }
    }

    static float PorteeDecor => 275f * Core.Reglages.Decor;

    class Parcelle
    {
        public int F, A, B, Pas; public bool Fine; public Vector3 Dir; public float Dist = 1e9f;
        public MeshInstance3D Sol; public Node3D Grands, Petits; public StaticBody3D Corps, Obstacles;
        public Champs Ch; public Semences Semis; public bool Occupee, OmbreVivres, Percee; public Reglage RGrands, RPetits;
        public readonly List<PointRessource> Vivres = new();
    }
    class LieuPose { public Node3D N; public bool EnCours; public Facettes Dur; public ModeleMystere M; public StaticBody3D Corps; public MeshInstance3D Appel; public bool Ombre; }

    readonly Parcelle[] _toutes;
    readonly List<Parcelle> _actives = new();
    readonly LieuPose[] _lieux;
    readonly ConcurrentQueue<Action> _faits = new();
    int _enCours; float _tTri;
    readonly Material _solide, _feuillage, _lueur; readonly ShaderMaterial _cristal; readonly ShaderMaterial _brume;
    readonly QuadMesh _quadBrume;
    public int EnAttente { get; private set; }
    public int Parcelles => _actives.Count;
    bool _fini;

    static ShaderMaterial Mat(string nom) => new() { Shader = GD.Load<Shader>($"res://shaders/{nom}.gdshader") };

    public Globe(Planete p)
    {
        Name = "Globe"; P = p; _r = p.Rayon; ProcessPriority = -100;
        _solide = Mat("solide"); _feuillage = Mat("feuillage"); _lueur = Mat("lueur"); _cristal = Mat("cristal"); Herbes.Add(_cristal);
        _brume = Mat("brume"); _brume.RenderPriority = 4; _quadBrume = new QuadMesh { Size = Vector2.One, Material = _brume };
        Catalogue = new Catalogue(p, (portee, vent) => { var m = Mat("herbe"); m.Regle("portee", portee); m.Regle("vent", vent); Herbes.Add(m); return m; }, _solide, _feuillage, _lueur, _cristal); Herbes.AddRange(Catalogue.Algues);
        _toutes = new Parcelle[6 * p.NP * p.NP];
        for (int f = 0; f < 6; f++) for (int a = 0; a < p.NP; a++) for (int b = 0; b < p.NP; b++) _toutes[p.Cle(f, a, b)] = new Parcelle { F = f, A = a, B = b, Dir = p.Centre(f, a, b), Fine = p.Merveilles.Pres(p.Centre(f, a, b), 46f), Percee = p.PercePres(p.Centre(f, a, b), 64f) };
        _lieux = p.Lieux.Select(_ => new LieuPose()).ToArray();
        Oriente(Arrivee, DirectionDepart());
        PrepareMerveilles(); PoseEau(); PoseLunes();
        Nom.Partout("rayon_planete", _r); RegleQualite(); Core.Reglages.Change += RegleQualite;
    }

    public override void _ExitTree()
    {
        _fini = true; Core.Reglages.Change -= RegleQualite;
        Nom.Partout("rayon_planete", 0f); Nom.Partout("defile", Vector2.Zero);
        Nom.Partout("lune_a", new Vector4(0, -1, 0, 2)); Nom.Partout("lune_b", new Vector4(0, -1, 0, 2));
    }

    // ---------- Passage scène ↔ planète ----------

    /// <summary>Point de la scène → coordonnées de la planète.</summary>
    public Vector3 VersPlanete(Vector3 p) => _inv * (p + Vector3.Up * _r);
    public Vector3 VersScene(Vector3 p) => _q * p - Vector3.Up * _r;
    public Vector3 Ici(Vector3 scene) => VersPlanete(scene).Normalized();
    Vector3 Dir(float x, float z) => (_inv * new Vector3(x, _r, z)).Normalized();

    /// <summary>Met une direction au sommet, une autre devant (vers -Z).</summary>
    void Oriente(Vector3 haut, Vector3 devant)
    {
        var plat = devant - haut * devant.Dot(haut);
        if (plat.LengthSquared() < 1e-6f) plat = Planete.Base(haut).Z;   // rien « devant » : n'importe quel cap convient
        var z = -plat.Normalized();
        _q = new Basis(haut.Cross(z), haut, z).Inverse().Orthonormalized().GetRotationQuaternion();
        Pose();
    }

    void Pose()
    {
        _q = _q.Normalized(); var b = new Basis(_q); _inv = b.Transposed();
        Transform = new Transform3D(b, new Vector3(0, -_r, 0));
        Nom.Partout("defile", _defile);
        MatEau?.Regle("vers_planete", _inv);
        Lunes(b);
    }

    /// <summary>Fait rouler la planète pour ramener un point au sommet. Rend le mouvement subi par toute la scène, ou rien.</summary>
    public Transform3D? Ramene(Vector3 p)
    {
        if (p.X * p.X + p.Z * p.Z < 4e-4f) return null;
        var u = (p + Vector3.Up * _r).Normalized();
        var q = new Quaternion(u, Vector3.Up); var c = new Vector3(0, -_r, 0);
        _q = q * _q; _defile += new Vector2(p.X, p.Z);
        Pose();
        var b = new Basis(q);
        return new Transform3D(b, c - b * c);
    }

    /// <summary>On vient de changer d'endroit d'un coup : ce qui vivait autour n'est plus là.</summary>
    public event Action Rejoints;

    /// <summary>Se rend d'un coup ailleurs (renaissance, essais, captures) ; charge les environs avant de rendre la main.</summary>
    public void Rejoint(Vector3 dir, Vector3? devant = null, bool tout = true)
    {
        Oriente(dir.Normalized(), devant ?? DirectionDepart(dir));
        Charge(tout); Rejoints?.Invoke();
    }

    /// <summary>Une bête marine naît au large du rivage le plus proche du départ.</summary>
    public void PartDeLEau() { _arrivee = new Acces.Eaux(P).Ouverte(Arrivee, 5f); Rejoint(_arrivee.Value); }

    /// <summary>Point d'arrivée : celui choisi sur le globe, sinon le départ conseillé.</summary>
    public Vector3 Arrivee => _arrivee ??= P.Param.Arrivee is { } a ? P.Sauf(a) : P.Depart;
    Vector3? _arrivee;

    /// <summary>Vers où regarder : le lieu mystérieux le plus proche.</summary>
    Vector3 DirectionDepart(Vector3? de = null)
    {
        var d = de ?? Arrivee;
        return P.Lieux.Count == 0 ? Planete.Base(d).Z : P.Lieux.Where(l => !l.Cache).OrderBy(l => Mathf.Abs(l.Dir.DistanceTo(d) * _r - 150f)).First().Dir;
    }

    // ---------- Terrain, dans le repère de la scène ----------

    public override Vector3 PointDepart => Vector3.Zero;
    public override float CapDepart => Mathf.Pi;

    public override float HeightAt(float x, float z)
    {
        // Le sol à la verticale (selon Y) du point : quelques pas suffisent, la verticale locale est presque la même.
        float y = 0;
        for (int i = 0; i < 6; i++)
        {
            var p = new Vector3(x, y + _r, z); float l = p.Length(), e = l - _r - P.Marche(_inv * (p / l));
            y -= e * l / p.Y;
            if (Mathf.Abs(e) < 5e-4f) break;
        }
        return y;
    }
    public override float Eau(float x, float z) => Mathf.Sqrt(Mathf.Max(0, _r * _r - x * x - z * z)) - _r;
    public override Color TeinteEau(float x, float z) { var d = Dir(x, z); Span<float> w = stackalloc float[Biomes.Nb]; P.Poids(d, w, out _); return P.Merveilles.Eau(d, P.Eau(w, Bruit.Lisse(0.05f, 0.9f, P.Mer(d)))); }
    public override Zone ZoneAt(float x, float z) => P.ZoneAt(Dir(x, z));
    public override void Poids(float x, float z, Span<float> w) => P.Poids(Dir(x, z), w, out _);
    public override float Mer(float x, float z) => P.Mer(Dir(x, z));
    public override bool Mortel(float x, float z) { var d = Dir(x, z); return P.Danger(d) < 1f; }
    public override bool Salee(float x, float z) => P.Salee(Dir(x, z));
    public override float Brume(float x, float z, float densite) => P.Merveilles.Brume(Dir(x, z), densite);
    public override Climat ClimatDe(int zone) => P.Climats[zone];
    public Region RegionAt(float x, float z) => P.RegionAt(Dir(x, z));

    // ---------- Eau, lunes ----------

    void PoseEau()
    {
        const int n = 128;
        Vector3 Face(int f, float u, float v) => f switch { 0 => new(1, -v, -u), 1 => new(-1, -v, u), 2 => new(u, 1, v), 3 => new(u, -1, -v), 4 => new(u, -v, 1), _ => new(-u, -v, -1) };
        var teintes = new Godot.Collections.Array<Image>(); var mers = new Godot.Collections.Array<Image>();
        var oct = new byte[6][]; var oce = new byte[6][];
        for (int f = 0; f < 6; f++) { oct[f] = new byte[n * n * 4]; oce[f] = new byte[n * n]; }
        Parallel.For(0, 6 * n, k =>
        {
            Span<float> w = stackalloc float[Biomes.Nb]; int f = k / n, j = k % n;
            for (int i = 0; i < n; i++)
            {
                var d = Face(f, (i + 0.5f) / n * 2 - 1, (j + 0.5f) / n * 2 - 1).Normalized();
                P.Poids(d, w, out _); float mer = Bruit.Lisse(0.05f, 0.9f, P.Mer(d)); var c = P.Merveilles.Eau(d, P.Eau(w, mer)); int o = j * n + i;
                oct[f][o * 4] = (byte)(c.R * 255); oct[f][o * 4 + 1] = (byte)(c.G * 255); oct[f][o * 4 + 2] = (byte)(c.B * 255); oct[f][o * 4 + 3] = (byte)(c.A * 255);
                oce[f][o] = (byte)(mer * (1 - w[(int)Zone.Lagon]) * 255);
            }
        });
        for (int f = 0; f < 6; f++) { teintes.Add(Image.CreateFromData(n, n, false, Image.Format.Rgba8, oct[f])); mers.Add(Image.CreateFromData(n, n, false, Image.Format.R8, oce[f])); }
        var ct = new Cubemap(); ct.CreateFromImages(teintes); var cm = new Cubemap(); cm.CreateFromImages(mers);
        MatEau = Mat("eau"); MatEau.Regle("carte_globe", ct); MatEau.Regle("mer_globe", cm); MatEau.Regle("globe", true); MatEau.Regle("vers_planete", _inv);

        // Calotte centrée sur la bête, plus fine de près.
        var v = new List<Vector3> { Vector3.Zero }; var id = new List<int>(); const int tours = 96; int rangs = 0;
        for (float r = 1.5f; r < 760f; r += Mathf.Clamp(r * 0.09f, 1.5f, 24f), rangs++)
            for (int i = 0; i < tours; i++) { float a = i * Mathf.Tau / tours; v.Add(new Vector3(Mathf.Cos(a) * r, Eau(r, 0), Mathf.Sin(a) * r)); }
        for (int i = 0; i < tours; i++) { id.Add(0); id.Add(1 + i); id.Add(1 + (i + 1) % tours); }
        for (int r = 0; r < rangs - 1; r++) for (int i = 0; i < tours; i++)
        {
            int a = 1 + r * tours + i, b = 1 + r * tours + (i + 1) % tours, c = a + tours, d = b + tours;
            id.Add(a); id.Add(c); id.Add(b); id.Add(b); id.Add(c); id.Add(d);
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Index] = id.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        _eau = new MeshInstance3D { Name = "Eau", Mesh = m, MaterialOverride = MatEau, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true };
        AddChild(_eau);
    }
    MeshInstance3D _eau;

    Vector4 _luneA, _luneB;
    void PoseLunes()
    {
        // Une ou deux lunes, fixes au-dessus de la planète : elles se lèvent et se couchent quand on voyage.
        var r = new Random(P.Param.Graine * 13 + 5);
        Vector3 D() => new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1).Normalized();
        var a = (P.Depart + Planete.Base(P.Depart).X * 1.4f + D() * 0.5f).Normalized(); var b = D();
        _luneA = new Vector4(a.X, a.Y, a.Z, Mathf.Lerp(0.05f, 0.105f, (float)r.NextDouble())); _luneB = new Vector4(b.X, b.Y, b.Z, r.NextDouble() < 0.6 ? Mathf.Lerp(0.02f, 0.045f, (float)r.NextDouble()) : 0f);
        Lunes(new Basis(_q));
    }
    void Lunes(Basis b)
    {
        if (_luneA == default) return;
        Vector4 T(Vector4 l) { var d = b * new Vector3(l.X, l.Y, l.Z); return new Vector4(d.X, d.Y, d.Z, l.W > 0 ? Mathf.Cos(l.W) : 2f); }
        Nom.Partout("lune_a", T(_luneA)); Nom.Partout("lune_b", T(_luneB));
    }

    // ---------- Chargement ----------

    /// <summary>Appelé à chaque image : trie, lance des calculs, pose ce qui est prêt sans dépasser quelques millisecondes.</summary>
    public void Suit(float dt)
    {
        ulong t0 = Time.GetTicksUsec();
        while (Time.GetTicksUsec() - t0 < 3000 && _faits.TryDequeue(out var fait)) { using var _ = Chrono.Poste("poses"); fait(); }
        _tTri -= dt;
        if (_tTri <= 0) { _tTri = 0.2f; using var _ = Chrono.Poste("tri des parcelles"); Trie(); }
        if (_enCours < 3) { using var _ = Chrono.Poste("lancement"); Lance(); }
        using (Chrono.Poste("suivi du décor")) { SuitCreux(false); SuitFormes(false); SuitLieux(); SuitContrees(false); SuitSources(); }
    }

    static GeometryInstance3D.ShadowCastingSetting Ombre(bool oui) => oui ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;

    void Trie()
    {
        var haut = _inv * Vector3.Up; float marge = PorteeSol * 1.12f / _r, cos = Mathf.Cos(Mathf.Min(marge, 3.1f));
        foreach (var p in _toutes)
        {
            float c = p.Dir.Dot(haut);
            if (c < cos) { if (p.Dist < 1e8f) { p.Dist = 1e9f; if (!p.Occupee) Oublie(p); } continue; }
            if (p.Dist > 1e8f && !_actives.Contains(p)) _actives.Add(p);
            p.Dist = Mathf.Acos(Mathf.Clamp(c, -1, 1)) * _r;
        }
        _actives.Sort((x, y) => x.Dist.CompareTo(y.Dist));
        for (int i = _actives.Count - 1; i >= 0; i--)
        {
            var p = _actives[i];
            if (p.Occupee) continue;
            if (p.Dist > 1e8f) { Oublie(p); _actives.RemoveAt(i); continue; }
            // Le relief ne porte d'ombre que là où le soleil en calcule.
            if (p.Sol != null) { var om = Ombre(p.Pas == 1 && p.Dist < 146f); if (p.Sol.CastShadow != om) p.Sol.CastShadow = om; }
            // Un fruit ne porte d'ombre que de près.
            if (p.Vivres.Count > 0 && p.OmbreVivres != p.Dist < 62f) { p.OmbreVivres = p.Dist < 62f; foreach (var v in p.Vivres) if (IsInstanceValid(v.Noeud) && v.Noeud is GeometryInstance3D o) o.CastShadow = Ombre(p.OmbreVivres); }
            if (p.Dist > PorteeDecor * 1.15f && p.Grands != null) { p.Grands.QueueFree(); p.Grands = null; p.RGrands = null; p.Semis = null; p.Ch = null; }
            if (p.Dist > PorteeDetail * 1.25f && p.Petits != null) RetirePetits(p);
            if (p.Dist > PorteeCorps * 1.5f) { p.Corps?.QueueFree(); p.Corps = null; p.Obstacles?.QueueFree(); p.Obstacles = null; }
        }
    }

    void RetirePetits(Parcelle p)
    {
        foreach (var v in p.Vivres) Ressources.Remove(v);
        p.Vivres.Clear(); p.Petits?.QueueFree(); p.Petits = null; p.RPetits = null;
    }

    void Oublie(Parcelle p)
    {
        RetirePetits(p);
        p.Sol?.QueueFree(); p.Grands?.QueueFree(); p.Corps?.QueueFree(); p.Obstacles?.QueueFree();
        p.Sol = null; p.Grands = null; p.RGrands = null; p.Corps = null; p.Obstacles = null; p.Pas = 0; p.Semis = null; p.Ch = null;
    }

    static int PasVoulu(Parcelle p) => p.Fine || p.Percee && p.Dist < PorteeBouche || p.Dist < PorteeFin || (p.Pas == 1 && p.Dist < PorteeFin * 1.12f) ? 1 : p.Dist < PorteeMoyen || (p.Pas is 1 or 2 && p.Dist < PorteeMoyen * 1.08f) ? 2 : 4;

    /// <summary>Vrai si « Travail » a quelque chose à rendre. Se demande pour mille six cents parcelles à chaque image : ici, rien n'est alloué.</summary>
    static bool AFaire(Parcelle p) => p.Dist < PorteeCorps && (p.Corps == null || p.Obstacles == null && p.Semis != null) || p.Dist < PorteeSol && p.Pas != PasVoulu(p) || p.Dist < PorteeDecor && p.Grands == null || p.Dist < PorteeDetail && p.Petits == null && p.Semis != null;

    /// <summary>Prochain travail à faire pour une parcelle : calcul (hors du fil principal) puis pose. Rien si elle est complète.</summary>
    (Action calcul, Action pose)? Travail(Parcelle p)
    {
        if (p.Dist < PorteeCorps && p.Corps == null) { Facettes f = null; return (() => f = Sol(p, 1, ref p.Ch), () => PoseCorps(p, f)); }
        if (p.Dist < PorteeSol && p.Pas != PasVoulu(p)) { int pas = PasVoulu(p); Facettes f = null; Champs ch = p.Ch; return (() => f = Sol(p, pas, ref ch), () => { if (pas == 1) p.Ch = ch; PoseSol(p, f, pas); }); }
        if (p.Dist < PorteeDecor && p.Grands == null) { (Semences s, Champs c) r = default; return (() => r = Semeur.SemeGrands(P, Catalogue, p.F, p.A, p.B, p.Ch), () => { p.Semis = r.s; p.Ch = r.c; PoseGrands(p); }); }
        if (p.Dist < PorteeCorps && p.Obstacles == null && p.Semis != null) { List<(Shape3D, Transform3D)> o = null; return (() => { }, () => { PoseObstacles(p); _ = o; }); }
        if (p.Dist < PorteeDetail && p.Petits == null && p.Semis != null) { Semences s = null; return (() => s = Semeur.SemePetits(P, Catalogue, p.F, p.A, p.B, p.Ch, p.Semis), () => PosePetits(p, s)); }
        return null;
    }

    void Lance()
    {
        int reste = 0;
        foreach (var p in _actives)
        {
            if (p.Occupee) { reste++; continue; }
            if (!AFaire(p)) continue;
            reste++;
            if (_enCours < 3) Confie(p);
        }
        EnAttente = reste;
    }

    void Confie(Parcelle p)
    {
        var t = Travail(p).Value; p.Occupee = true; _enCours++;
        Task.Run(() =>
        {
            try { t.calcul(); _faits.Enqueue(() => { p.Occupee = false; _enCours--; if (!_fini) t.pose(); }); }
            catch (Exception e) { _faits.Enqueue(() => { p.Occupee = false; _enCours--; GD.PushError($"parcelle {p.F}/{p.A}/{p.B} : {e}"); }); }
        });
    }

    /// <summary>Charge tout de suite les environs ; « tout » : jusqu'à l'horizon, sinon le strict nécessaire pour marcher.</summary>
    public void Charge(bool tout)
    {
        while (_enCours > 0) { if (_faits.TryDequeue(out var f)) f(); else System.Threading.Thread.Sleep(1); }
        Trie();
        for (int tour = 0; tour < 8; tour++)
        {
            var l = _actives.Where(p => tout || p.Dist < PorteeCorps).Select(p => (p, t: Travail(p))).Where(x => x.t != null).ToArray();
            if (l.Length == 0) break;
            Chrono.Marque("globe : parcelles, tri"); Parallel.ForEach(l, x => x.t.Value.calcul()); Chrono.Marque("globe : parcelles, calcul");
            foreach (var x in l) x.t.Value.pose(); Chrono.Marque("globe : parcelles, pose");
        }
        var pres = Enumerable.Range(0, _lieux.Length).Where(i => P.Lieux[i].Merveille == null && P.Lieux[i].Fond == null && P.Lieux[i].Dir.Dot(_inv * Vector3.Up) > Mathf.Cos(PorteeLieu / _r) && _lieux[i].N == null).ToList();
        Parallel.ForEach(pres, i => _lieux[i].M = Modele(P.Lieux[i])); foreach (int i in pres) PoseLieu(i);
        Chrono.Marque("globe : lieux"); SuitCreux(true); Chrono.Marque("globe : galeries"); SuitMerveilles(true); Chrono.Marque("globe : merveilles"); SuitFormes(true); SuitLieux(); SuitContrees(true); SuitSources(); Chrono.Marque("globe : contrées, sources");
    }

    // ---------- Pose ----------

    /// <summary>Facettes du sol d'une parcelle, avec une jupe qui masque les raccords entre niveaux de détail.</summary>
    Facettes Sol(Parcelle q, int pas, ref Champs ch)
    {
        var f = new Facettes(); int n = Planete.C / pas, l = n + 1;
        Vector3[] p; float[] w, mer, sen;
        if (pas == 1) { ch ??= new Champs(P, q.F, q.A, q.B); p = ch.P; w = ch.W; mer = ch.Mer; sen = ch.Sentier; }
        else
        {
            // Le sol à mi-distance porte ses éboulis, comme de près. Au-delà, on ne les montre que s'ils sont déjà calculés : à trois cents mètres, ils ne se voient plus.
            var fin = pas == 2 ? P.Parcelle(q.F, q.A, q.B) : P.ParcelleSue(q.F, q.A, q.B);
            p = new Vector3[l * l]; w = new float[l * l * Biomes.Nb]; mer = new float[l * l]; sen = new float[l * l];
            for (int i = 0; i < l; i++) for (int j = 0; j < l; j++)
            {
                int k = i * l + j; p[k] = fin != null ? fin[(i * (Planete.C + 1) + j) * pas] : P.Calcule(q.F, q.A * Planete.C + i * pas, q.B * Planete.C + j * pas); var d = p[k].Normalized();
                P.Poids(d, w.AsSpan(k * Biomes.Nb, Biomes.Nb), out _); mer[k] = P.Mer(d); sen[k] = pas == 2 ? P.Sentier(d) : 99f;
            }
        }
        // Lueurs : seulement là où un biome spécial est présent.
        bool speciale = false; for (int k = 0; k < l * l && !speciale; k++) foreach (var z in Biomes.Speciaux) speciale |= w[k * Biomes.Nb + (int)z] > 0.03f;
        var lu = speciale ? new Vector2[l * l] : null; if (speciale) for (int k = 0; k < l * l; k++) lu[k] = P.Lueur(p[k].Normalized(), w.AsSpan(k * Biomes.Nb, Biomes.Nb));
        Vector2 U(int k) => lu[k];
        // Près d'une montagne creuse, le sol s'ouvre devant ses entrées.
        var perce = pas == 1 && q.Percee ? P.Massifs.MinBy(m => m.Entrees.Min(e => e.Dir.DistanceSquaredTo(q.Dir))) : null;
        // Chaque sommet sert à six facettes : ce qui ne dépend que de lui se calcule une fois.
        var fonds = new Planete.FondDeSol[l * l]; for (int k = 0; k < fonds.Length; k++) fonds[k] = P.Fond(p[k], w.AsSpan(k * Biomes.Nb, Biomes.Nb), mer[k], sen[k]);
        void Tri(int a, int b, int c, float nu)
        {
            Vector3 A = p[a], B = p[b], C = p[c]; var nr = (C - A).Cross(B - A).Normalized(); if (nr.Dot(A) < 0) { (b, c) = (c, b); (B, C) = (C, B); nr = -nr; }
            Color K(int k) => P.Couleur(fonds[k], p[k], w.AsSpan(k * Biomes.Nb, Biomes.Nb), mer[k], nr, nu);
            if (perce != null && Planete.Retire(perce, A, B, C)) return;
            int avant = f.V.Count; f.Tri(A, B, C, K(a), K(b), K(c));
            if (speciale && f.V.Count > avant) { while (f.U.Count < avant) f.U.Add(Vector2.Zero); f.U.Add(U(a)); f.U.Add(U(b)); f.U.Add(U(c)); }
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            int a = i * l + j, b = a + l, c = a + 1, d = b + 1, gi = q.A * Planete.C + i * pas, gj = q.B * Planete.C + j * pas;
            float n1 = 0.93f + 0.14f * Bruit.Alea(gi * 2 + q.F * 9973, gj, 5), n2 = 0.93f + 0.14f * Bruit.Alea(gi * 2 + 1 + q.F * 9973, gj, 5);
            if (Bruit.Alea(gi + q.F * 5000, gj, 3) < 0.5f) { Tri(a, b, c, n1); Tri(b, d, c, n2); } else { Tri(a, b, d, n1); Tri(a, d, c, n2); }
        }
        f.Plein = f.V.Count; float jupe = 1.5f + 1.6f * pas;
        void Bord(int a, int b)
        {
            if (perce?.EntreePres(perce.Plan.Vers(((p[a] + p[b]) * 0.5f).Normalized()), 1.5f) != null) return;
            Vector3 A = p[a], B = p[b], A2 = A * (1 - jupe / _r), B2 = B * (1 - jupe / _r), m = (p[0] + p[^1]) * 0.5f, nr = A.Normalized();
            var ca = P.Couleur(fonds[a], A, w.AsSpan(a * Biomes.Nb, Biomes.Nb), mer[a], nr, 0.95f); var cb = P.Couleur(fonds[b], B, w.AsSpan(b * Biomes.Nb, Biomes.Nb), mer[b], nr, 0.95f);
            int i0 = f.V.Count; f.TriDehors(A, B, A2, m, ca, cb, ca); f.TriDehors(B, B2, A2, m, cb, cb, ca); if (speciale) while (f.U.Count < f.V.Count) f.U.Add(Vector2.Zero);
            for (int i = i0; i < f.N.Count; i++) f.N[i] = nr;   // éclairée comme le sol : la jupe ne se voit pas
        }
        for (int i = 0; i < n; i++) { Bord(i, i + 1); Bord(n * l + i, n * l + i + 1); Bord(i * l, (i + 1) * l); Bord(i * l + n, (i + 1) * l + n); }
        return f;
    }

    void PoseSol(Parcelle p, Facettes f, int pas)
    {
        using var _ = Chrono.Poste("pose sol");
        p.Sol?.QueueFree();
        p.Sol = new MeshInstance3D { Mesh = f.Maillage(_solide), CastShadow = pas == 1 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
        p.Pas = pas; AddChild(p.Sol);
    }

    void PoseCorps(Parcelle p, Facettes f)
    {
        using var _ = Chrono.Poste("pose corps");
        p.Corps = new StaticBody3D { Name = "Sol", CollisionLayer = 1, CollisionMask = 0 }; p.Corps.AddToGroup("sol");
        p.Corps.SetMeta("sol", true);
        p.Corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f.V.Take(f.Plein).ToArray() } });
        AddChild(p.Corps);
        if (p.Pas != 1) PoseSol(p, f, 1);
    }

    void PoseGrands(Parcelle p)
    {
        using var _ = Chrono.Poste("pose grands");
        var s = p.Semis; p.Grands = new Node3D { Name = "Grands" };
        p.RGrands = PoseLots(p.Grands, s);
        if (s.Lianes != null) p.Grands.AddChild(new MeshInstance3D { Mesh = s.Lianes.Maillage(_solide), VisibilityRangeEnd = 95f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        foreach (var (o, large, haut) in s.Brumes)
        {
            var m = new MeshInstance3D { Mesh = _quadBrume, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-1, -1, -1, 2, 2, 2) };
            p.Grands.AddChild(m);
            m.Transform = new Transform3D(Planete.Base(o.Normalized()) * Basis.FromScale(new Vector3(large, haut, large)), o - s.Centre);
            m.SetInstanceShaderParameter("graine_nappe", (o.X * 0.37f + o.Z * 0.21f) % 57f);
        }
        AddChild(p.Grands);
    }

    void PoseObstacles(Parcelle p)
    {
        using var _ = Chrono.Poste("pose obstacles");
        p.Obstacles = new StaticBody3D { Name = "Obstacles", CollisionLayer = 1, CollisionMask = 0 };
        foreach (var (id, t) in p.Semis.Obstacles)
        {
            var m = Catalogue.Tous[id]; Shape3D forme; var ech = t.Basis.Scale; var pose = new Transform3D(t.Basis.Orthonormalized(), t.Origin);
            if (m.Convexe != null) forme = new ConvexPolygonShape3D { Points = m.Convexe.Select(v => v * ech).ToArray() };
            else if (m.Concave) forme = new ConcavePolygonShape3D { Data = m.Bois.V.ToArray() };
            else
            {
                float h = m.HauteurTronc * ech.X, r = m.RayonTronc * ech.X * 1.05f;
                forme = new CapsuleShape3D { Radius = r, Height = Mathf.Max(h + 1.5f, r * 2.1f) }; pose.Origin += pose.Basis.Y * h * 0.5f;
            }
            p.Obstacles.AddChild(new CollisionShape3D { Shape = forme, Transform = pose });
        }
        AddChild(p.Obstacles);
    }

    void PosePetits(Parcelle p, Semences s)
    {
        using var _ = Chrono.Poste("pose petits");
        p.Petits = new Node3D { Name = "Petits" }; p.OmbreVivres = p.Dist < 62f;
        p.RPetits = PoseLots(p.Petits, s);
        foreach (var (aliment, t, id) in p.Semis.Vivres.Concat(s.Vivres))
        {
            var n = new MeshInstance3D { Mesh = id < 0 ? Catalogue.Fruit : Catalogue.Tous[id].Mailles[0], VisibilityRangeEnd = id < 0 ? 90f : 110f, Transform = new Transform3D(t.Basis, t.Origin - s.Centre), CastShadow = Ombre(p.OmbreVivres) };
            p.Petits.AddChild(n);
            var v = new PointRessource { Aliment = aliment, Noeud = n, Leve = id < 0 ? 0f : 0.3f };
            p.Vivres.Add(v); Ressources.Add(v);
        }
        AddChild(p.Petits);
    }

    // ---------- Lieux ----------

    /// <summary>Lieux déjà découverts : ils n'appellent plus.</summary>
    public HashSet<int> Decouverts = new();

    ModeleMystere Modele(Lieu l) => Mysteres.Construit(l.Genre, l.Graine, P.Regions[l.Region].Zone);

    void PoseLieu(int i)
    {
        using var _ = Chrono.Poste("pose lieu");
        var l = P.Lieux[i]; var q = _lieux[i]; var m = q.M;
        q.N = new Node3D { Name = "Lieu" + i, Transform = new Transform3D(Planete.Base(l.Dir) * new Basis(Vector3.Up, l.Graine % 628 * 0.01f), l.Dir * (_r + l.Altitude)) };
        foreach (var (f, mat) in new[] { (m.Solide, _solide), (m.Feuilles, _feuillage), (m.Lueur, _lueur) })
            if (f.V.Count > 0) q.N.AddChild(new MeshInstance3D { Mesh = f.Maillage(mat) });
        // Un trait de lumière pâle, visible de loin tant que le lieu n'est pas découvert.
        var b = new CylinderMesh { TopRadius = 1.6f, BottomRadius = 0.7f, Height = 95f, RadialSegments = 12, Rings = 1, CapTop = false, CapBottom = false, Material = _appel ??= Mat("appel") };
        q.Appel = new MeshInstance3D { Mesh = b, Position = m.Coeur + Vector3.Up * 45f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        q.N.AddChild(q.Appel);
        q.Corps = new StaticBody3D { Name = "Lieu", CollisionLayer = 1, CollisionMask = 0 };
        if (m.Solide.V.Count > 0) q.Corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = m.Solide.V.ToArray(), BackfaceCollision = true } });
        q.N.AddChild(q.Corps);
        if (l.Marin) PoseLieuMarin(l, q);
        // Ce qui n'en portait pas n'en portera jamais.
        foreach (var e in q.N.GetChildren()) if (e is MeshInstance3D g && g.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off) g.SetMeta("sans_ombre", true);
        q.Ombre = true; AddChild(q.N); m.Allege();
    }
    ShaderMaterial _appel;

    public Vector3 CoeurLocal(Lieu l) => (_lieux[l.Id].M ??= Modele(l).Allege()).Coeur;
    /// <summary>Position du cœur d'un lieu, dans la scène.</summary>
    public Vector3 Coeur(Lieu l)
    {
        if (l.Merveille != null) return CoeurMerveille(l.Merveille);
        if (l.Fond != null) return VersScene(l.Dir * (_r + l.Altitude));
        var t = new Transform3D(Planete.Base(l.Dir) * new Basis(Vector3.Up, l.Graine % 628 * 0.01f), l.Dir * (_r + l.Altitude));
        return VersScene(t * (_lieux[l.Id].M?.Coeur ?? Vector3.Zero));
    }

    void SuitLieux()
    {
        SuitMerveilles(); var haut = _inv * Vector3.Up; float cos = Mathf.Cos(PorteeLieu / _r), cosLoin = Mathf.Cos(PorteeLieu * 1.2f / _r);
        for (int i = 0; i < _lieux.Length; i++)
        {
            if (P.Lieux[i].Merveille != null || P.Lieux[i].Fond != null) continue;
            var q = _lieux[i]; float c = P.Lieux[i].Dir.Dot(haut);
            if (q.N != null)
            {
                // Un monument lointain ne porte pas d'ombre : le soleil n'en calcule pas si loin.
                bool om = c > Mathf.Cos((125f + P.Lieux[i].Emprise) / _r); if (om != q.Ombre) { q.Ombre = om; foreach (var e in q.N.GetChildren()) if (e is MeshInstance3D g && g != q.Appel) g.CastShadow = Ombre(om && !g.HasMeta("sans_ombre")); }
                q.Appel.Visible = !Decouverts.Contains(i); if (c < cosLoin) { q.N.QueueFree(); q.N = null; q.Corps = null; q.Appel = null; }
                continue;
            }
            if (q.EnCours || c < cos) continue;
            q.EnCours = true; DemandeLieu(q, i);
        }
    }
    void DemandeLieu(LieuPose q, int k) => Task.Run(() => { var m = Modele(P.Lieux[k]); _faits.Enqueue(() => { q.EnCours = false; q.M = m; if (!_fini && q.N == null) PoseLieu(k); }); });

    /// <summary>Lieu non découvert dont on touche le cœur, s'il y en a un.</summary>
    /// <summary>À terre, la hauteur compte peu : une volante posée au sommet d'un arbre-monde l'a bel et bien trouvé.</summary>
    float Ecart(Lieu l, Vector3 scene) { var d = Coeur(l) - scene; if (!l.Marin && l.Fond == null) d.Y *= 0.35f; return d.Length(); }
    public Lieu Touche(Vector3 scene, float rayon, HashSet<int> connus = null)
    {
        if (ToucheMerveille(scene, rayon, connus ?? Decouverts) is { } m) return m;
        foreach (var l in P.Lieux)
            if (!(connus ?? Decouverts).Contains(l.Id) && (_lieux[l.Id].M != null || l.Fond != null) && l.Dir.Dot(_inv * Vector3.Up) > Mathf.Cos(90f / _r) && Ecart(l, scene) < rayon + Mathf.Min(l.Emprise * 0.6f, 11f)) return l;
        return null;
    }
}
