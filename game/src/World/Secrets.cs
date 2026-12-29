using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Les secrets de la planète. Rien ne les annonce : ni carte, ni étiquette. Chacun attend son heure, un silence, une hauteur, un retour.
/// Ce module ne fait que comparer des distances tant qu'il ne se passe rien ; les corps se sculptent à l'approche.
/// </summary>
public partial class Secrets : Node
{
    Monde _m; Globe _g; Planete _p; Joueur _j; PlacesSecrets _l; readonly Random _r = new(); float _ombre; bool _sombre;
    Vector3 _ici, _dir; float _t;
    float R(float a, float b) => a + (b - a) * (float)_r.NextDouble();

    public bool Porte(Secret s) => _l.Portes.Contains(s);
    public bool Vu(Secret s) => F.Secrets.Contains((int)s);
    Carnet.Fiche F => _m.Exploration.Carnet.F;
    /// <summary>Un secret vient d'être vécu.</summary>
    public event Action<Secret> Vecu;

    static readonly Dictionary<Secret, string> Phrases = new()
    {
        [Secret.Eclair] = "Plus près à chaque éclair. Puis plus rien.",
        [Secret.Dormeur] = "La colline respire quand on se tait.",
        [Secret.Fil] = "Tu as touché le fil. À l’autre bout, on a tiré.",
        [Secret.Cortege] = "Ils marchaient en file. Il restait une place.",
        [Secret.Recousue] = "Ton corps était encore debout. On l’avait recousu.",
        [Secret.Portrait] = "Quelqu’un t’a sculptée avant ta naissance.",
    };

    /// <summary>Ce que le carnet en garde, une fois vécu ; jamais combien il en reste.</summary>
    public static string Bilan(Carnet.Fiche f) => f.Secrets.Count == 0 ? "" : "\n\n" + string.Join("\n", f.Secrets.Where(i => Enum.IsDefined((Secret)i)).Select(i => Phrases[(Secret)i]));

    void Garde(Secret s) { if (!F.Secrets.Contains((int)s)) { F.Secrets.Add((int)s); _m.Exploration.Carnet.Enregistre(); } Vecu?.Invoke(s); }

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; _p = _g.P; _j = m.Joueur; _l = _p.Secrets; ProcessPhysicsPriority = 10; _creuse = 60f * R(6f, 14f);
        if (_m.Dangers != null) _m.Dangers.Foudroie += Foudre;
        if (F.Couture != 0) Coud(F.Couture);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_g == null) return; long debut = System.Diagnostics.Stopwatch.GetTimestamp(); float dt = (float)delta; _t += dt; _ici = _g.VersPlanete(_j.GlobalPosition); _dir = _ici.Normalized(); _ombre = 0; if (_couture?.N == null) _couture?.Pose(); if (_coutures?.Pose() == true) _coutures = null;
        if (_aplomb == null) { _tPose = _j.VitesseSol < 0.05f && !_j.Nage && !_j.EnVol && _m.Survie?.Mort != true && _p.Aplomb(_dir) > 0.985f ? _tPose + dt : 0; } if (_aplomb == null && _tPose > 1.2f && _j.Bete?.Living?.Mesh != null) _aplomb = new SecretsFormes.Aplomb(_j.Bete);
        SuitEclair(); if (Porte(Secret.Dormeur)) SuitDormeur(dt); if (Porte(Secret.Fil)) SuitFil(dt); if (Porte(Secret.Portrait)) SuitPortrait(); SuitCortege(dt); SuitMort(dt);
        // Le ciel ne nous appartient que si le visiteur n'y est pas.
        if (_m.Visiteurs == null || _m.Visiteurs.Ou == Visiteurs.Phase.Loin) { if (_ombre > 0) _sombre = true; if (_sombre) { _m.Ambiance.Ombre = Mathf.MoveToward(_m.Ambiance.Ombre, _ombre, dt / 2.6f); if (_ombre <= 0 && _m.Ambiance.Ombre <= 0) _sombre = false; } }
        else _sombre = false;
        double ms = System.Diagnostics.Stopwatch.GetElapsedTime(debut).TotalMilliseconds; Images++; Total += ms; Pire = Math.Max(Pire, ms);
    }
    /// <summary>Coût du module (essais) : images, total et pire image, en millisecondes.</summary>
    public int Images; public double Total, Pire;

    public override void _ExitTree() { if (_m?.Dangers != null) _m.Dangers.Foudroie -= Foudre; }

    SecretsFormes.Aplomb _aplomb; float _tPose; SecretsFormes.Aplomb Debout_ => _aplomb ??= new SecretsFormes.Aplomb(_j.Bete);
    float Loin(Vector3 d) => d.DistanceTo(_dir) * _p.Rayon;
    Transform3D Au(Vector3 d, float cap, float monte = 0) => new(Planete.Base(d) * new Basis(Vector3.Up, cap), d * (_p.Rayon + _p.Altitude(d) + monte));
    static void Son_(string nom, Vector3 ou, float db, float ton, float portee, int poids = 2) => Son.Sons.Moi?.Joue(nom, ou, db, ton, portee, poids);
    bool AuJour => _g.Dedans(_j.GlobalPosition + Vector3.Up) < 0.2f;
    float CapVers(Vector3 de, Vector3 vers) { var b = Planete.Base(de); var v = vers - de; return Mathf.Atan2(v.Dot(b.X), v.Dot(b.Z)); }
    static MeshInstance3D Maille(Facettes f, Material mat, bool ombre = true) => new() { Mesh = f.Maillage(mat), CastShadow = ombre ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };

    // ---------- L'éclair : quelque chose de haut, plus près à chaque fois ----------

    static readonly float[] Paliers = { 150f, 95f, 58f, 34f }; int _coups, _palier; MeshInstance3D _haute, _dresse; float _tHaute; bool _arme;
    /// <summary>Où en est l'approche, et la distance montrée au dernier éclair.</summary>
    public int Palier => _palier; public float Montree { get; private set; } public bool Visible_ => _haute?.Visible == true || _dresse?.Visible == true;

    void Foudre(Vector3 ou, float force)
    {
        if (force < 0.9f || !Porte(Secret.Eclair) || Vu(Secret.Eclair) || !AuJour) return; if (++_coups < 4) return; _arme = true;
    }

    void SuitEclair()
    {
        if (_haute != null) { bool f = _m.Dangers.Flash > 0.14f && _tHaute > _t; _haute.Visible = f && _palier < Paliers.Length; _dresse.Visible = f && _palier >= Paliers.Length; if (_palier >= Paliers.Length && _t > _tHaute + 1.5f) { Garde(Secret.Eclair); _haute.QueueFree(); _dresse.QueueFree(); _haute = _dresse = null; _arme = false; return; } }
        if (_coups > 0 && _p.RegionAt(_dir).Zone != Zone.Foudre) { _coups = 0; if (_palier < Paliers.Length) _palier = 0; }
        if (!_arme || _m.Dangers.Flash < 0.5f || _t < _tHaute + 1f || _palier >= Paliers.Length) return; _arme = false;
        // Toujours à la limite du regard, sur un sol qu'on voit d'ici.
        var (av, dr) = _m.Cam.Plan(); float l = Paliers[_palier]; Vector3? but = null;
        foreach (float a in new[] { 0.28f, -0.32f, 0.1f, -0.12f, 0.5f, -0.55f }) { var q = _j.GlobalPosition + (av * Mathf.Cos(a * (_palier % 2 == 0 ? 1 : -1)) + dr * Mathf.Sin(a * (_palier % 2 == 0 ? 1 : -1))) * l; var d = _g.Ici(q); float h = _p.Altitude(d), m = _p.Altitude(_dir.Lerp(d, 0.5f).Normalized()); if (h < -4f || m > Mathf.Max(h, _p.Altitude(_dir)) + 7f) continue; but = d; break; }
        if (but is not { } o) { _arme = true; return; }
        if (_haute == null) { var mat = SecretsFormes.Mat("apparition"); _haute = Maille(SecretsFormes.Echassier(0, 3), mat, false); _dresse = Maille(SecretsFormes.Echassier(1, 3), mat, false); foreach (var n in new[] { _haute, _dresse }) { n.Visible = false; _g.AddChild(n); } }
        _palier++; Montree = l; _tHaute = _t + 0.6f; _haute.Transform = _dresse.Transform = Au(o, CapVers(o, _dir) + (_palier < Paliers.Length ? 0.9f : 0f)); bool der = _palier == Paliers.Length; _haute.Visible = !der; _dresse.Visible = der;
        if (der) Son_("loin/plainte", _g.VersScene(o * (_p.Rayon + 22f)), 2f, 0.42f, 60f, 4);
    }

    // ---------- Le dormeur : il ne respire que si tout se tait ----------

    Node3D _dormeur, _dos; ShaderMaterial _points; float _calme, _souffle, _phase, _sursaut, _rendort; int _respire;
    /// <summary>Force du souffle, de 0 (tertre) à 1 ; et secondes de silence tenues.</summary>
    public float Souffle => _souffle; public float Calme => _calme; public float Gonfle { get; private set; }

    void SuitDormeur(float dt)
    {
        var o = _l.Dormeur!.Value; float d = Loin(o);
        if (_dormeur == null) { if (d < 210f) LeveDormeur(o); return; }
        if (d > 260f) { _dormeur.QueueFree(); _dormeur = null; return; }
        if (d > 60f) return; _rendort -= dt;
        // Distance à l'échine, pas au milieu : il est long.
        float axe = 99f; for (float s = -10f; s <= 10f; s += 5f) axe = Mathf.Min(axe, Loin(_l.Vers(o, _l.CapDormeur, s)));
        bool tait = axe < 14f && _j.VitesseSol < 0.25f && _j.Tapage < 0.12f && !_j.EnVol && _rendort <= 0; _calme = tait ? Mathf.Min(_calme + dt, 14f) : Mathf.Max(0, _calme - dt * 9f);
        if (axe < 20f && _j.Vacarme > 0.85f && _rendort <= 0) { if (_souffle > 0.05f || axe < 12f) { _sursaut = 1f; _m.Cam.Secoue(1.3f); Son_("loin/pierre", _dormeur.GlobalPosition, 4f, 0.5f, 24f, 3); } _rendort = 60f; _calme = 0; _respire = 0; }
        float avant = _souffle; bool dort = tait && _calme > 11f; _souffle = Mathf.MoveToward(_souffle, dort ? 1f : 0f, dt / (dort ? 4.5f : 0.7f)); _sursaut = Mathf.MoveToward(_sursaut, 0, dt / 0.5f);
        if (_souffle <= 0 && _sursaut <= 0) { if (avant > 0) { _dos.Scale = Vector3.One; _points.SetShaderParameter("force", 0f); _phase = 0; } return; }
        float p0 = _phase; _phase += dt / 7.5f;
        if ((int)p0 != (int)_phase || p0 == 0 && _phase > 0) Son_("corps/respire", _dormeur.GlobalPosition + _dormeur.GlobalBasis.Y * 2f, 5f, 0.30f, 20f, 3);
        if ((int)(p0 + 0.45f) != (int)(_phase + 0.45f)) { Son_("corps/respire", _dormeur.GlobalPosition + _dormeur.GlobalBasis.Y * 2f, 2f, 0.24f, 20f, 3); if (_souffle > 0.9f && ++_respire == 2) Garde(Secret.Dormeur); }
        float x = Mathf.PosMod(_phase, 1f), g = _souffle * (x < 0.42f ? Mathf.SmoothStep(0, 0.42f, x) : 1 - Mathf.SmoothStep(0.45f, 0.95f, x)) + _sursaut * 1.6f;
        Gonfle = g; _dos.Scale = new Vector3(1f + 0.022f * g, 1f + 0.085f * g, 1f); _points.SetShaderParameter("force", _souffle * (0.35f + 1.5f * g));
    }

    void LeveDormeur(Vector3 o)
    {
        Span<float> w = stackalloc float[Biomes.Nb]; _p.Poids(o, w, out _); Color c1 = _p.Couleur(_p.Sol(o), w, 0, 99f, o, 0.90f), c2 = _p.Couleur(_p.Sol(_l.Vers(o, _l.CapDormeur + 1.57f, 9f)), w, 0, 99f, o, 1.06f); var au = Au(o, _l.CapDormeur); float a0 = _p.Altitude(o); var inv = au.AffineInverse();
        float Sol(float x, float z) { var q = (au * new Vector3(x, 0, z)).Normalized(); return (inv * (q * (_p.Rayon + _p.Altitude(q)))).Y; }
        var (terre, fil) = SecretsFormes.Dormeur(c1, c2, Sol, _p.Param.Graine);
        _dormeur = new Node3D { Name = "Dormeur", Transform = au }; _dos = new Node3D(); _dormeur.AddChild(_dos); _dos.AddChild(Maille(terre, SecretsFormes.Mat("solide")));
        _points = SecretsFormes.Mat("lueur"); _points.SetShaderParameter("force", 0f); _dos.AddChild(Maille(fil, _points, false));
        var corps = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = terre.V.ToArray(), BackfaceCollision = true } }); _dormeur.AddChild(corps); _g.AddChild(_dormeur); _calme = _souffle = _phase = 0; _respire = 0;
    }

    // ---------- Le fil : au plus haut, quelqu'un tient l'autre bout ----------

    MeshInstance3D _fil; ShaderMaterial _matFil; float _tFil = -1; public bool Cousue => _couture != null; SecretsFormes.Couture _couture, _coutures; public MeshInstance3D Points => _couture?.N;

    void SuitFil(float dt)
    {
        var o = _l.Fil!.Value;
        if (_tFil >= 0)
        {
            _tFil += dt; if (_tFil < 5f) _ombre = 1f; _matFil?.SetShaderParameter("tire", Mathf.Clamp(_tFil / 0.6f, 0, 1));
            if (_fil != null && _tFil > 1.4f) { float u = _tFil - 1.4f; _fil.Position = o * (_p.Rayon + _p.Altitude(o) - 0.6f + 26f * u * u); if (u > 3f) { _fil.QueueFree(); _fil = null; } }
            if (!Cousue && _tFil > 2.2f) { F.Couture = 1 + (_p.Param.Graine & 0xffff); Coud(F.Couture); _m.Cam.Secoue(0.7f); Son_("corps/etreinte", _j.GlobalPosition + Vector3.Up, 2f, 0.55f, 8f, 3); Garde(Secret.Fil); _m.Hud.Note("Quelque chose a tiré"); _m.Aventure?.Contact(10, "Le fil t’a recousue", 1, _r); }
            if (_tFil > 8f) _tFil = -1; return;
        }
        if (Vu(Secret.Fil)) return; float d = Loin(o);
        if (_fil == null)
        {
            if (d > 60f) return; var f = new Facettes(); var rr = new Random(1); f.Tube(Enumerable.Range(0, 17).Select(i => new Vector3(0, i * i * 0.9f, 0)).ToArray(), Enumerable.Repeat(0.016f, 17).ToArray(), 4, SecretsFormes.Fil, rr, 0f, 0f);
            _matFil = SecretsFormes.Mat("fil"); _fil = Maille(f, _matFil, false); _fil.Transform = Au(o, 0, -0.6f); _fil.ExtraCullMargin = 4f; _g.AddChild(_fil); return;
        }
        if (d > 80f) { _fil.QueueFree(); _fil = null; return; }
        if (d > 1.1f + _j.Longueur * 0.45f || _ici.Length() - _p.Rayon - _p.Altitude(o) > 60f || _m.Survie?.Mort == true) return;
        _tFil = 0; Son_("loin/faisceau_ouvre", _j.GlobalPosition + Vector3.Up * 6f, 0f, 0.6f, 30f, 4);
    }

    /// <summary>La balafre recousue, portée par la peau ; elle reste à la lignée sur cette planète.</summary>
    void Coud(int graine) { if (_couture == null && _j.Bete?.Living?.Mesh is { } v) _couture = new SecretsFormes.Couture(_j.Bete, v.GetParent<Skeleton3D>(), v.Skin, graine, false); }

    // ---------- Le portrait ----------

    Node3D _socle; public bool Statue { get; private set; } public Node3D Socle => _socle;

    /// <summary>De combien de bêtes ce corps est fait.</summary>
    public static int Melange(CreatureBlueprint b) => b.Parts.Values.Select(e => PartRegistry.Get(e.Id)?.Animal).Where(a => !string.IsNullOrEmpty(a)).Distinct().Count();

    void SuitPortrait()
    {
        var o = _l.Portrait!.Value; float d = Loin(o);
        if (_socle == null) { if (d < 230f && _j.Bete?.Living?.Mesh != null) LevePortrait(o); return; }
        if (d > 280f) { _socle.QueueFree(); _socle = null; return; }
        if (d < 9f && Statue && !Vu(Secret.Portrait)) { Garde(Secret.Portrait); Son_("loin/creux", _socle.GlobalPosition + Vector3.Up * 2f, -2f, 0.6f, 16f); }
    }

    void LevePortrait(Vector3 o)
    {
        var c = _j.Bete; float e = Mathf.Clamp(4.8f / Mathf.Max(0.5f, Mathf.Max(c.BodyLength * 0.75f, _j.Sommet)), 0.9f, 3.0f), r = Mathf.Clamp(c.BodyLength * e * 0.42f, 1.0f, 3.2f); Statue = Melange(c.Blueprint) >= 3 && c.Legs.Count > 0; if (!Statue) r = 1.7f;
        _socle = new Node3D { Name = "Socle", Transform = Au(o, _l.CapPortrait) }; var f = SecretsFormes.Socle(r, 1.15f, _p.Param.Graine, !Statue); _socle.AddChild(Maille(f, SecretsFormes.Mat("solide")));
        if (Statue) { var k = new SecretsFormes.Copie(c, Debout_); var pierre = SecretsFormes.Mat("pierre"); pierre.SetShaderParameter("taille", e); k.Peau.MaterialOverride = pierre; k.N.Scale = Vector3.One * e; k.N.Position = new Vector3(0, 1.12f, 0); _socle.AddChild(k.N); }
        var corps = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f.V.ToArray(), BackfaceCollision = true } }); _socle.AddChild(corps); _g.AddChild(_socle);
    }

    // ---------- Le cortège : une heure creuse, et ceux qui la suivent ----------

    const int File = 7; const float Pas = SecretsFormes.PasCortege, Allure = 1.45f; float _ech = 1f, _creuse, _tFile, _s, _vit, _part, _pas; MultiMeshInstance3D _file; ShaderMaterial _matFile; Vector3 _axe; Vector2 _de, _sens; bool _fond, _montre;
    /// <summary>Secondes avant la prochaine heure creuse ; vrai quand ils passent ; distance du plus proche.</summary>
    public float Creuse { get => _creuse; set => _creuse = value; } public bool Passent => _file?.Visible == true; public float Proche { get; private set; } = 999f; public float VitesseFile => _vit; public float PartFile => _part; public Vector3? CentreFile { get; private set; }

    void SuitCortege(float dt)
    {
        if (!Passent)
        {
            if (!Porte(Secret.Cortege) || (_creuse -= dt) > 0) return;
            // Quand les heures tournent, l'heure creuse est celle de la nuit la plus profonde ; là où il ne fait jamais nuit, elle finit par passer quand même.
            if (_m.Ambiance.Heures is { Active: true } h && h.Creux < 0.6f && _creuse > -Heures.Tour * 1.5f) return;
            // Ni sous une montagne, ni à la nage en surface : l'heure attend qu'on soit quelque part d'où l'on voit.
            if (!AuJour || _m.Survie?.Mort == true || _m.Visiteurs != null && _m.Visiteurs.Ou != Visiteurs.Phase.Loin) { _creuse = 12f; _rang = 0; } else if (Part() == false) _creuse = 12f; return;
        }
        _tFile += dt; if (_tFile > 78f || _part < 1f) _part = Mathf.MoveToward(_part, 0, dt / 2.2f); else if (!_fond) _ombre = 0.86f;
        // Ils s'arrêtent ensemble quand on les regarde de trop près. Puis il n'y a plus que de la poussière.
        _vit = Mathf.MoveToward(_vit, Proche < (_fond ? 13f : 34f) ? 0 : Allure, dt * 0.8f); _s += _vit * dt; _pas += _vit * dt / (2.5f * _ech); if (Proche < (_fond ? 7f : 17f)) _part = Mathf.Min(_part, 0.98f);
        Pose(); _matFile.SetShaderParameter("phase", _pas); _matFile.SetShaderParameter("marche", _vit / Allure); _matFile.SetShaderParameter("part", _part);
        if (Proche < (_fond ? 40f : 90f) && _tFile > 9f && !_montre) { _montre = true; Garde(Secret.Cortege); }
        if (_part <= 0 || Proche > 320f) { _file.Visible = false; Proche = 999f; _creuse = 60f * R(22f, 34f); }
    }

    int _rang; float _mieux; Vector3 _dep; Vector2 _vue;

    /// <summary>
    /// Cherche une ligne de crête ou de plaine à bonne distance, devant la bête d'abord : une piste par image, pour ne rien coûter.
    /// Rend vrai quand ils partent, faux s'il n'y a rien de convenable ici, nul tant que la recherche dure.
    /// </summary>
    bool? Part()
    {
        if (_rang == 0)
        {
            _fond = _j.Nage && _j.Fond > 20f; if (_j.Nage && !_fond) return false; _dep = _dir; _mieux = 1e9f;
            var av = _m.Cam.Plan().avant; _vue = new Plan(_dep, _p.Rayon).Vers((_dep + (_g.VersPlanete(_j.GlobalPosition + av) - _ici) / _p.Rayon).Normalized()).Normalized();
        }
        if (_rang < 26) { Piste(_rang++); return null; }
        _rang = 0; if (_mieux > 4.5f) return false;
        if (_file == null)
        {
            _matFile = SecretsFormes.Mat("apparition"); var f = SecretsFormes.Marcheur(9); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = f.Maillage(), InstanceCount = File };
            for (int i = 0; i < File; i++) mm.SetInstanceCustomData(i, new Color(i == File - 1 ? 1 : 0, i == 0 ? 1 : 0, i * 0.37f % 1f, 0)); _file = new MultiMeshInstance3D { Name = "Cortege", Multimesh = mm, MaterialOverride = _matFile, ExtraCullMargin = 6f, CustomAabb = new Aabb(new Vector3(-90, -40, -90), new Vector3(180, 100, 180)) }; _g.AddChild(_file);
        }
        _axe = _dep; _file.Position = _axe * _p.Rayon; _tFile = 0; _ech = _fond ? 1.1f : 1.65f; _s = _fond ? -16f : -12f; _vit = Allure; _part = 1f; _montre = false; _file.Visible = true; Proche = 200f; Pose(); _matFile.SetShaderParameter("part", 1f); Son_("loin/creux", _j.GlobalPosition + Vector3.Up * 3f, 0f, 0.5f, 40f, 3); return true;
    }

    void Piste(int i)
    {
        var pl = new Plan(_dep, _p.Rayon); float a = (i % 2 == 0 ? 1 : -1) * (i / 2) * 0.24f, l = _fond ? 24f + 3f * (i % 3) : 56f + 10f * (i % 3), de = _fond ? -40f : -60f, fin = _fond ? 40f : 100f; var u = _vue.Rotated(a); var t = u.Orthogonal() * (i % 4 < 2 ? 1 : -1);
        float saut = 0, h0 = 0;
        for (float s = de; s <= fin; s += 10f) { var d = pl.De(u * l + t * s); float h = _p.Hauteur(d); if (_fond ? h > -11f : h < 0.4f || _p.Lieux.Any(x => x.Dir.DistanceTo(d) * _p.Rayon < x.Emprise + 3f)) return; if (s > de) saut = Mathf.Max(saut, Mathf.Abs(h - h0)); h0 = h; if (saut > 6f) return; }
        // Rien ne doit les cacher : ni butte entre eux et nous, ni creux.
        float cache = 0; if (!_fond) { float moi = _p.Hauteur(_dep) + 2.2f; foreach (float s in new[] { -22f, 6f, 30f }) { float la = _p.Hauteur(pl.De(u * l + t * s)) + 1.0f; for (float k = 0.12f; k < 0.95f; k += 0.16f) cache = Mathf.Max(cache, _p.Hauteur(pl.De((u * l + t * s) * k)) - Mathf.Lerp(moi, la, k)); } }
        float n = Mathf.Abs(a) * 1.3f + cache * 6f + saut * 0.25f; if (n < _mieux) { _mieux = n; _de = u * l; _sens = t; }
    }

    void Pose()
    {
        var pl = new Plan(_axe, _p.Rayon); var o = _file.Position; Proche = 999f;
        for (int i = 0; i < File; i++)
        {
            float s = _s + (File / 2 - i) * Pas * _ech; var d = pl.De(_de + _sens * s); var v = pl.De(_de + _sens * (s + 1f)); var q = d * (_p.Rayon + _p.Altitude(d) - 0.05f); var x = v * (_p.Rayon + _p.Altitude(v) - 0.05f) - q; var z = (x - d * x.Dot(d) * 0.6f).Normalized(); var dr = d.Cross(z).Normalized();
            _file.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(dr, z.Cross(dr), z).Scaled(Vector3.One * _ech), q - o)); if (q.DistanceTo(_ici) is var l && l < Proche) { Proche = l; CentreFile = q; }
        }
    }

    // ---------- La morte : là où l'on est tombée ----------

    /// <summary>Survit au passage par l'atelier : une mort par planète, la dernière.</summary>
    class Tombe { public Vector3 Dir; public float Cap; public int Adn; public ulong Quand; public bool Quittee; }
    static readonly Dictionary<string, Tombe> Tombes = new(); int _adn; bool _morte; SecretsFormes.Copie _corps; float _regard, _tHisse = -1; MeshInstance3D _lien; ShaderMaterial _matLien, _terne; float _capCorps;
    /// <summary>Vrai quand l'ancien corps est debout ; et depuis combien de temps il monte.</summary>
    public bool Debout => _corps != null; public Node3D Corps => _corps?.N; public float Hisse => _tHisse; public float Regard => _regard; public Vector3? LieuMort => Tombes.TryGetValue(_p.Param.Cle, out var t) ? t.Dir : null;
    /// <summary>Essais : secondes à passer loin d'elle avant qu'on la recouse.</summary>
    public float Delai = 90f;

    void SuitMort(float dt)
    {
        if (!Porte(Secret.Recousue)) return; int adn = Session.Lignee?.F.Adn ?? 0; bool morte = _m.Survie?.Mort == true;
        if (morte && !_morte && !Vu(Secret.Recousue) && AuJour && _p.Altitude(_dir) > 0.5f && _p.Aplomb(_dir) > 0.82f && _p.Danger(_dir) > 3f && _p.Lieux.All(l => Loin(l.Dir) > l.Emprise + 2f)) Tombes[_p.Param.Cle] = new Tombe { Dir = _dir, Cap = _j.Cap, Adn = Mathf.Max(0, _adn - adn), Quand = Time.GetTicksMsec() };
        _morte = morte; _adn = adn; if (morte || !Tombes.TryGetValue(_p.Param.Cle, out var t)) return;
        float d = Loin(t.Dir); if (d > 125f) t.Quittee = true;
        if (_corps == null) { if (t.Quittee && d < 115f && Time.GetTicksMsec() - t.Quand > Delai * 1000f && _j.Bete?.Living?.Mesh != null) Dresse(t); return; }
        if (_tHisse < 0)
        {
            if (d > 150f) { Couche(); return; }
            // Elle entend venir. Elle tourne la tête bien plus loin qu'une tête ne tourne.
            float vers = Mathf.Wrap(CapVers(t.Dir, _dir) - _capCorps, -Mathf.Pi, Mathf.Pi); _regard = Mathf.MoveToward(_regard, d < 26f ? 1 : 0, dt / 2.4f); float k = Mathf.SmoothStep(0, 1, _regard); _corps.Tete(Mathf.Clamp(vers, -2.7f, 2.7f) * k, Mathf.Lerp(0.75f, 0.05f, k));
            if (d < 9f + _j.Longueur * 0.4f) { _tHisse = 0; Son_("loin/faisceau_ouvre", _j.GlobalPosition + Vector3.Up * 5f, -1f, 0.55f, 30f, 4); }
            return;
        }
        _tHisse += dt; _ombre = 0.7f; float u = Mathf.Max(0, _tHisse - 0.7f); _matLien.SetShaderParameter("tire", Mathf.Clamp(_tHisse, 0, 1)); _corps.N.Transform = Au(t.Dir, _capCorps + 0.25f * u * u * 0.2f, 0.22f * Mathf.Sin(Mathf.Min(1, _tHisse) * Mathf.Pi) * 0.4f + 2.2f * u * u * u); _corps.Tete(0, Mathf.Lerp(0.05f, 1.0f, Mathf.Clamp(u * 2f, 0, 1)));
        if (_tHisse > 4.2f) { Garde(Secret.Recousue); if (t.Adn > 0) _m.Aventure?.Recoit(t.Adn, "Ce que tu avais perdu ici"); else _m.Hud.Note("Il n’y a plus rien ici"); Tombes.Remove(_p.Param.Cle); Couche(); }
    }

    void Dresse(Tombe t)
    {
        _corps = new SecretsFormes.Copie(_j.Bete, Debout_); _capCorps = CapVers(t.Dir, _dir) + Mathf.Pi; _corps.N.Transform = Au(t.Dir, _capCorps); _terne = SecretsFormes.Mat("exsangue"); _corps.Peau.MaterialOverlay = _terne; _g.AddChild(_corps.N); _corps.Tete(0, 0.75f); _regard = 0; _tHisse = -1;
        _coutures = new SecretsFormes.Couture(_j.Bete, _corps.Os, _corps.Peau.Skin, _p.Param.Graine, true);
        var f = new Facettes(); f.Tube(Enumerable.Range(0, 14).Select(i => new Vector3(0, i * i * 0.9f, 0)).ToArray(), Enumerable.Repeat(0.014f, 14).ToArray(), 4, SecretsFormes.Fil, new Random(2), 0f, 0f); _matLien = SecretsFormes.Mat("fil"); _matLien.SetShaderParameter("portee", 26f); _lien = Maille(f, _matLien, false); _lien.Position = new Vector3(0, _j.HauteurCorps, 0); _lien.ExtraCullMargin = 4f; _corps.N.AddChild(_lien);
    }

    void Couche() { _corps?.N.QueueFree(); _corps = null; _tHisse = -1; _regard = 0; }



}
