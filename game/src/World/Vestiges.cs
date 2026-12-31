using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>Ce qu'on trouve au bord du chemin. L'ordre est celui des carnets : on n'ajoute qu'à la fin.</summary>
public enum Vestige { Ossements, Traces, Couvee, Gravure, Source, Mue, Pieu, Tertre, Couture, Enlisee, Derive }

/// <summary>
/// La route n'est jamais vide longtemps. Quand rien n'est arrivé depuis un moment, quelque chose attend plus loin, au bord du chemin :
/// un reste, une trace, une pierre gravée. Plus rarement, les bêtes fuient sans raison, ou une forme regarde passer.
/// Rien ne l'annonce ; on le voit ou on l'entend. Ce qui a été posé reste à sa place, dans le carnet de la planète. Réglages : Core/Rythme.cs, « Au bord du chemin ».
/// </summary>
public partial class Vestiges : Node
{
    public class Pose { public Vestige G; public Vector3 Dir; public float Cap; public int Graine, Phrase; public bool Vu, Dit; public Node3D N; public float R; }
    public readonly List<Pose> Poses = new();
    /// <summary>Quelque chose vient d'être vécu : « vestige », « apparition » ou « panique ».</summary>
    public event Action<string> Vecu; public int Vestiges_, Apparitions, Paniques;
    /// <summary>Secondes depuis la dernière chose vécue ; essais : aucun hasard, tout de suite.</summary>
    public float Vide { get; set; }

    Monde _m; Globe _g; Planete _p; Joueur _j; Vector3 _ici; readonly Random _r = new(); float _t, _attente, _tApparition, _tPanique; readonly Queue<Vector3> _pas = new(); Signes _signes; Pose _devant; float _mieux;
    float R(float a, float b) => a + (b - a) * (float)_r.NextDouble();
    static ShaderMaterial Mat(string n) => new() { Shader = GD.Load<Shader>($"res://shaders/{n}.gdshader") }; ShaderMaterial _solide, _fil;

    /// <summary>Quatre phrases par sorte. Jamais d'explication.</summary>
    static readonly string[][] Phrases =
    {
        new[] { "Rongés sur place. Rien n’a été emporté.", "Les côtes sont ouvertes de l’intérieur.", "Un os porte un trou rond, net.", "Les os sont froids. Le sang ne l’est pas." },
        new[] { "Les pas s’arrêtent net, au milieu de rien.", "Quelque chose a marché ici à reculons.", "Les traces sont plus profondes que les tiennes.", "Une seule bête, et elle courait." },
        new[] { "Des coquilles brisées du dehors.", "Un œuf reste entier. Il est lourd, et froid.", "Le nid est sec. Personne n’est revenu.", "Les coquilles sont grattées de l’intérieur." },
        new[] { "Une bête gravée. Elle a trop de pattes.", "Un troupeau gravé. On a rayé toutes les têtes.", "Des encoches, par dizaines. La dernière est fraîche.", "Deux bêtes, reliées d’un seul trait." },
        new[] { "Une eau noire sous la pierre. Elle a un goût de fer.", "L’eau monte, puis redescend, comme un souffle.", "Une eau si froide qu’elle brûle.", "On a bu ici avant toi, à genoux." },
        new[] { "Une peau vide, fendue le long du dos.", "Ce qui est sorti de là était plus grand.", "La mue est encore tiède.", "Il manque la peau de la tête." },
        new[] { "Un crâne sur une perche, tourné vers toi.", "Des dents sont nouées au bois.", "Le crâne a été lavé. Récemment.", "Le vent siffle dans les orbites." },
        new[] { "Des pierres empilées. Une patte dépasse.", "On a pesé lourd pour que ça ne sorte pas.", "Les pierres ont bougé depuis l’intérieur.", "Sous les pierres, les doigts sont ouverts." },
        new[] { "La roche s’est fendue. On l’a recousue.", "Le fil est tendu. Il vibre à peine.", "Des points réguliers, comme sur une peau.", "Quelqu’un répare ce monde, mal." },
        new[] { "Elle a cessé de se débattre avant la fin.", "La vase l’a gardée entière.", "Elle tendait encore le cou.", "Elle regardait dans ta direction." },
        new[] { "Un corps dérive. Rien n’y a touché.", "Elle flotte sur le dos, sans blessure.", "Même les charognards l’évitent.", "Le ventre bouge encore. Pas la bête." },
    };
    static readonly string[] Bruits = { "loin/corbeaux", "loin/branche", "loin/coque", "loin/pierre", "loin/goutte", "loin/grince", "loin/coque", "loin/pierre", "loin/grince", "loin/boue", "loin/plouf" };
    static bool Humide(Vestige v) => v is Vestige.Enlisee or Vestige.Derive;

    List<float[]> Carnet => _m.Exploration.Carnet.F.Vestiges;

    public void Prepare(Monde m)
    {
        _m = m; _g = m.Globe; _p = _g.P; _j = m.Joueur; _solide = Mat("solide"); _fil = Mat("lueur"); _fil.SetShaderParameter("force", 0.7f); _signes = new Signes(_g, 0.62f); _tApparition = 60f * R(5f, 9f); _tPanique = 60f * R(2f, 5f);
        foreach (var f in Carnet) if (f is { Length: 8 }) Poses.Add(new Pose { Dir = new Vector3(f[0], f[1], f[2]).Normalized(), Cap = f[3], G = (Vestige)(int)f[4], Graine = (int)f[5], Phrase = (int)f[6], Vu = f[7] > 0 });
        m.Exploration.Atteint += _ => { if (m.Hud.DecouverteVisible) Vide = 0; }; if (m.Sauvages is { } s) { s.Alliance += _ => Vide = 0; s.Tuee += (_, moi) => { if (moi) Vide = 0; }; }
    }

    void Garde() { var l = Carnet; l.Clear(); if (Poses.Count > 80) Poses.RemoveRange(0, Poses.Count - 80); foreach (var q in Poses) l.Add(new[] { q.Dir.X, q.Dir.Y, q.Dir.Z, q.Cap, (int)q.G, q.Graine, q.Phrase, q.Vu ? 1f : 0f }); _m.Exploration.Carnet.Enregistre(); }

    float Loin(Vector3 d) => d.DistanceTo(_ici) * _p.Rayon;
    bool AuJour => _g.Dedans(_j.GlobalPosition + Vector3.Up) < 0.2f;
    /// <summary>Une bête de mer a ses propres merveilles ; en plein vol, on ne voit pas ces choses-là.</summary>
    bool Regarde => !_j.Aquatique && !_j.EnVol && _m.Survie?.Mort != true;

    public override void _PhysicsProcess(double delta)
    {
        if (_g == null) return; float dt = (float)delta; SuitForme(dt); SuitChantier(); if (_etape >= 0) Avance(); if ((_t -= dt) > 0) return; _t = 0.25f; _ici = _g.Ici(_j.GlobalPosition); Pose prochaine = null; float mieux = 150f;
        foreach (var q in Poses) { float d = Loin(q.Dir); if (q.N != null && d > 185f) { q.N.QueueFree(); q.N = null; } else if (q.N == null && _chantier == null && d < mieux) { mieux = d; prochaine = q; } }
        if (prochaine != null) Commence(prochaine); if (!Regarde) return;
        _pas.Enqueue(_ici); while (_pas.Count > 16) _pas.Dequeue(); Vide += 0.25f; _attente -= 0.25f; _tApparition -= 0.25f; _tPanique -= 0.25f;
        if (_m.Sauvages is { } s) foreach (var b in s.Betes) if (b.Joueur && b.Vivante && b.Etat == Etat.Attaque && b.Pos.DistanceTo(_j.GlobalPosition) < 14f) Vide = 0;
        foreach (var q in Poses)
        {
            if (q.Vu || q.N == null) continue; float d = Loin(q.Dir);
            if (d < 34f && !q.Dit) { q.Dit = true; Son.Sons.Moi?.Joue(Bruits[(int)q.G], q.N.GlobalPosition + Vector3.Up, -3f, 0.8f, 14f, 2); }
            if (d < Rythme.VestigeVue + _j.Longueur * 0.4f && (d < 4f || _m.Cam.IsPositionInFrustum(q.N.GlobalPosition + Vector3.Up * 0.7f))) { Trouve(q); break; }
        }
        if (Vide > Rythme.VestigeVide && _attente <= 0 && _etape < 0) Cherche();
    }

    void Trouve(Pose q)
    {
        q.Vu = true; Vide = 0; Vestiges_++; _devant = null; Garde(); var s = _m.Survie; string phrase = Phrases[(int)q.G][q.Phrase];
        if (q.G == Vestige.Source && s != null) s.Soif = Mathf.Min(s.SoifMax, s.Soif + s.SoifMax * Rythme.VestigeGorgee);
        Son.Sons.Moi?.Joue("loin/creux", q.N.GlobalPosition + Vector3.Up, -9f, 0.9f, 12f, 2); if (_m.Aventure is { } a) a.Vestige(phrase); else _m.Hud.Note(phrase, 2.5f); Vecu?.Invoke("vestige");
    }

    // ---------- Choisir ----------

    void Cherche()
    {
        // Celle qu'on a posée devant elle est peut-être encore à venir.
        if (_devant is { Vu: false } v) { float d = Loin(v.Dir); _mieux = Mathf.Min(_mieux, d); if (d < 150f && d < _mieux + 14f && _attente > -45f) return; _devant = null; } _attente = 2f; if (!AuJour) return;
        bool calme = (_m.Visiteurs?.Ou ?? Visiteurs.Phase.Loin) == Visiteurs.Phase.Loin && _m.Secrets?.Passent != true;
        // Le vide s'éternise (la route est barrée, ou rien ne tient sur ce sol) : ce qui est rare vient un peu plus tôt.
        float tot = Vide > Rythme.VestigeVide * 1.8f ? 60f * 5f : 0;
        if (_tPanique <= tot && calme && _m.Sauvages?.Affole(_ici, R(0, 1) < 0.5f) is int n && n > 1) { _tPanique = 60f * R(7f, 11f); Vide = 0; Paniques++; _m.Hud.Note(_r.Next(2) == 0 ? "Elles fuient toutes du même côté. Pas à cause de toi." : "Un silence. Puis elles courent.", 2.5f); Son.Sons.Moi?.Joue("loin/plainte", _j.GlobalPosition + _m.Cam.Plan().avant * -45f + Vector3.Up * 4f, -2f, 0.5f, 50f, 4); Vecu?.Invoke("panique"); return; }
        if (_tApparition <= tot && calme && !_j.Nage && Dresse()) { _tApparition = 60f * R(9f, 14f); _attente = 16f; return; }
        _etape = 0;
    }

    /// <summary>Distances essayées, une par image : chacune sonde le sol en des dizaines de points.</summary>
    static readonly float[] Distances = { 62f, 74f, 86f, 98f, 110f, 122f, 134f };
    int _etape = -1; public float PireChoix, PirePose;

    /// <summary>Une distance de plus. L'endroit trouvé, ce qui s'y trouve se sculpte ensuite sur un autre fil.</summary>
    void Avance()
    {
        if (!Regarde) { _etape = -1; return; } _ici = _g.Ici(_j.GlobalPosition);
        if (Place(Distances[_etape]) is { } q) { _etape = -1; _devant = q; _mieux = 999f; Poses.Add(q); Garde(); _attente = 0; } else if (++_etape >= Distances.Length) _etape = -1;
    }

    /// <summary>Une place au bord du chemin qu'elle suit : celui du conseil (rien au-delà du but : on y sera bientôt), sinon tout droit. Assez loin, ou derrière un relief, pour qu'on ne la voie pas paraître.</summary>
    public Pose Place(Vestige? force = null) { foreach (float l in Distances) if (Place(l, force) is { } q) return q; return null; }

    Pose Place(float l, Vestige? force = null) { ulong t0 = Time.GetTicksUsec(); var q = Sonde(l, force); PireChoix = Mathf.Max(PireChoix, (Time.GetTicksUsec() - t0) / 1000f); return q; }

    Pose Sonde(float l, Vestige? force)
    {
        Vector3? Route(float l) { bool suivi = false; if (_m.Aventure?.Guide?.Devant(l, out suivi) is { } c) return c; if (suivi) return null; var de = _pas.Count > 8 ? _pas.Peek() : _ici; var v = _ici - de; return v.Length() * _p.Rayon < 5f ? null : (_ici + v.Normalized() * (l / _p.Rayon)).Normalized(); }
        if (Route(l) is not { } c || Route(l + 8f) is not { } c2) return null; var sens = c2 - c; if (sens.Length() < 1e-5f) return null; var cote = sens.Cross(c).Normalized();
        var durs = _g.Encombrement(); int vus = Poses.Count; float oeil = _p.Altitude(_ici) + _j.Sommet + 1.5f;
        for (int e = 0; e < 4; e++)
        {
            float s = (e % 2 == 0 ? 1 : -1) * R(3.4f, 6.5f); var d = (c + cote * (s / _p.Rayon)).Normalized(); float h = _p.Altitude(d), loin = Loin(d); if (h > 40f && _p.AltitudeNue(d) < h - 3f) continue; bool eau = h < -0.15f, vase = h is > -1.3f and < 0.25f && _p.ZoneAt(d) is Zone.Marais or Zone.Jungle or Zone.Lagon;
            if (_p.Danger(d) < 4f || !eau && _p.Aplomb(d) < 0.90f || h is > -0.15f and < 0.12f && !vase || _p.Merveilles?.Pres(d, 6f) == true || _p.Lieux.Any(x => x.Dir.DistanceTo(d) * _p.Rayon < x.Emprise + 9f) || _p.Suintements.Any(x => x.Dir.DistanceTo(d) * _p.Rayon < x.Bord) || Poses.Any(x => x.Dir.DistanceTo(d) * _p.Rayon < 45f) || durs.Any(x => x.p.Normalized().DistanceTo(d) * _p.Rayon < x.r + 1.6f)) continue;
            bool cache = false; for (float k = 0.25f; k < 0.95f && !cache; k += 0.1f) cache = _p.Altitude(_ici.Lerp(d, k).Normalized()) > Mathf.Lerp(oeil, h + 2.2f, k); if (!cache && loin < 92f) continue;
            float soif = Biomes.De(_p.ZoneAt(d))?.Soif ?? 1f; var genres = force is { } f ? new[] { f } : Enum.GetValues<Vestige>().Where(g => eau || vase ? g == Vestige.Derive ? h < -0.7f : g == Vestige.Enlisee ? vase && h > -1.3f : g == Vestige.Pieu && h > -1.0f : !Humide(g)).ToArray(); if (genres.Length == 0) continue;
            // Ce qu'on a le moins vu d'abord ; une source, là où l'on a soif.
            var g = genres.OrderBy(x => Poses.Count(q => q.G == x) + Poses.Skip(vus - 3).Count(q => q.G == x) * 2 + R(0, 1.4f) - (x == Vestige.Source && soif > 1.3f ? 1.5f : 0)).First(); var dites = Poses.Where(q => q.G == g).Select(q => q.Phrase).ToList(); int ph = Enumerable.Range(0, Phrases[(int)g].Length).OrderBy(i => dites.Count(x => x == i) + R(0, 0.9f)).First();
            var b = Planete.Base(d); var vers = c - d; return new Pose { G = g, Dir = d, Cap = Mathf.Atan2(vers.Dot(b.X), vers.Dot(b.Z)) + R(-0.4f, 0.4f) + (g is Vestige.Traces ? Mathf.Pi / 2 : g is Vestige.Mue or Vestige.Derive or Vestige.Enlisee ? 1.1f : 0), Graine = _r.Next(1 << 20), Phrase = ph };
        }
        return null;
    }

    (Pose q, Task<(VestigesFormes.Corps c, Transform3D t)> t)? _chantier;

    void Commence(Pose q) { if (q.G is Vestige.Ossements or Vestige.Traces) Leve(q); else _chantier = (q, Task.Run(() => Sculpte(q))); }

    void SuitChantier()
    {
        if (_chantier is not { } c || !c.t.IsCompleted) return; _chantier = null;
        if (c.t.IsCompletedSuccessfully) { if (c.q.N == null && Poses.Contains(c.q)) Dresse(c.q, c.t.Result); } else { GD.PushError($"[vestige] {c.q.G} : {c.t.Exception?.InnerException}"); Poses.Remove(c.q); }
    }

    /// <summary>Tout de suite, d'une traite (essais et prises de vue) ; les os et les traces sont assez légers pour l'être toujours.</summary>
    public void Leve(Pose q)
    {
        ulong t0 = Time.GetTicksUsec();
        if (q.G is Vestige.Ossements or Vestige.Traces) { var s = new Signes.Site { G = q.G == Vestige.Ossements ? Signes.Genre.Carcasse : Signes.Genre.Empreintes, Dir = q.Dir, Cap = q.Cap, Graine = q.Graine }; _signes.Leve(s); q.N = s.N; q.R = 1.2f; PirePose = Mathf.Max(PirePose, (Time.GetTicksUsec() - t0) / 1000f); return; }
        Dresse(q, Sculpte(q));
    }

    /// <summary>Que du calcul : se fait hors du fil du jeu.</summary>
    (VestigesFormes.Corps, Transform3D) Sculpte(Pose q)
    {
        float a = _p.Altitude(q.Dir), y0 = Humide(q.G) ? Mathf.Max(a, 0f) : a; var t = new Transform3D(Planete.Base(q.Dir) * new Basis(Vector3.Up, q.Cap), q.Dir * (_p.Rayon + y0)); var inv = t.AffineInverse();
        float Sol(float x, float z) { var d = (t * new Vector3(x, 0, z)).Normalized(); return (inv * (d * (_p.Rayon + _p.Altitude(d)))).Y; }
        var zone = _p.ZoneAt(q.Dir); var c = VestigesFormes.Batit(q.G, q.Graine, q.Phrase, Sol, Biomes.Tous[(int)(zone == Zone.Mer ? Zone.Lagon : zone)].Roche); return (c, t);
    }

    void Dresse(Pose q, (VestigesFormes.Corps c, Transform3D t) fait)
    {
        ulong t0 = Time.GetTicksUsec(); var c = fait.c; q.N = new Node3D { Name = "Vestige" + q.G, Transform = fait.t }; q.R = c.Rayon;
        foreach (var (f, mat, ombre) in new[] { (c.Dur, _solide, true), (c.Mou, _solide, true), (c.Fil, _fil, false) }) if (f.V.Count > 0) q.N.AddChild(new MeshInstance3D { Mesh = f.Maillage(mat), VisibilityRangeEnd = 190f, CastShadow = ombre ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
        if (c.Dur.V.Count > 0) { var corps = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; corps.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = c.Dur.V.ToArray(), BackfaceCollision = true } }); q.N.AddChild(corps); }
        _g.AddChild(q.N); PirePose = Mathf.Max(PirePose, (Time.GetTicksUsec() - t0) / 1000f);
    }

    // ---------- La forme qui regarde passer ----------

    MultiMeshInstance3D _forme; ShaderMaterial _matForme; float _tForme, _vue, _part; Vector3 _lieu; bool _sue;
    public bool Visible_ => _forme?.Visible == true; public Vector3 LieuForme => _lieu;

    /// <summary>Une bête sans tête, debout, tournée vers elle, au bout du regard ; sur un sol qu'on voit d'ici.</summary>
    public bool Dresse()
    {
        var troncs = _g.Encombrement().Where(o => (_g.VersScene(o.p) - _j.GlobalPosition).Length() < 75f).ToList(); var (av, dr) = _m.Cam.Plan(); float oeil = _p.Altitude(_ici) + _j.Sommet + 1.5f;
        foreach (float a in new[] { 0.30f, -0.34f, 0.18f, -0.16f, 0.48f, -0.5f }) foreach (float l in new[] { 58f, 48f, 68f })
        {
            var d = _g.Ici(_j.GlobalPosition + (av * Mathf.Cos(a) + dr * Mathf.Sin(a)) * l); float h = _p.Altitude(d); if (h < 0.2f || _p.Aplomb(d) < 0.88f || _p.Danger(d) < 2f || _p.Lieux.Any(x => Loin2(x.Dir, d) < x.Emprise + 3f)) continue;
            bool cache = false; for (float k = 0.1f; k < 0.97f && !cache; k += 0.08f) cache = _p.Altitude(_ici.Lerp(d, k).Normalized()) > Mathf.Lerp(oeil, h + 1.2f, k); if (cache) continue;
            // Ni tronc ni feuillage entre elle et le regard.
            var fin = new Vector2(0, l); if (troncs.Any(o => { var v = g3(o.p); return Geometry2D.GetClosestPointToSegment(v, Vector2.Zero, fin).DistanceTo(v) < o.r + 2.6f; })) continue; Vector2 g3(Vector3 q) { var v = _g.VersScene(q) - _m.Cam.GlobalPosition; var u = av * Mathf.Cos(a) + dr * Mathf.Sin(a); return new Vector2(v.Dot(new Vector3(u.Z, 0, -u.X)), v.Dot(u)); }
            if (_forme == null)
            {
                _matForme = SecretsFormes.Mat("apparition"); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = SecretsFormes.Marcheur(9).Maillage(), InstanceCount = 1 }; mm.SetInstanceTransform(0, Transform3D.Identity); mm.SetInstanceCustomData(0, new Color(1, 0, 0.3f, 0)); _matForme.SetShaderParameter("marche", 0f);
                _forme = new MultiMeshInstance3D { Name = "Forme", Multimesh = mm, MaterialOverride = _matForme, CustomAabb = new Aabb(new Vector3(-8, -3, -8), new Vector3(16, 10, 16)) }; _g.AddChild(_forme);
            }
            var b = Planete.Base(d); var v = _ici - d; _forme.Transform = new Transform3D((b * new Basis(Vector3.Up, Mathf.Atan2(v.Dot(b.X), v.Dot(b.Z)))).Scaled(Vector3.One * 1.35f), d * (_p.Rayon + h - 0.05f)); _lieu = d; _tForme = _vue = 0; _part = 1; _sue = false; _forme.Visible = true; _matForme.SetShaderParameter("part", 1f); Son.Sons.Moi?.Joue("loin/creux", _forme.GlobalPosition + Vector3.Up * 3f, 0f, 0.5f, 40f, 3); return true;
        }
        return false;
    }
    float Loin2(Vector3 a, Vector3 b) => a.DistanceTo(b) * _p.Rayon;

    void SuitForme(float dt)
    {
        if (!Visible_) return; _tForme += dt; float d = _forme.GlobalPosition.DistanceTo(_j.GlobalPosition); if (_m.Cam.IsPositionInFrustum(_forme.GlobalPosition + _forme.GlobalBasis.Y.Normalized() * 2f)) _vue += dt;
        // Vue assez longtemps pour être sûre, jamais assez pour comprendre. De près, il n'y a plus que de la poussière.
        if (_vue > 4.5f || d < 24f || _tForme > 15f || _part < 1f) { _part = Mathf.MoveToward(_part, 0, dt / 1.8f); _matForme.SetShaderParameter("part", _part); }
        if (_vue > 1.5f && !_sue) { _sue = true; Vide = 0; Apparitions++; Vecu?.Invoke("apparition"); }
        if (_part <= 0) { _forme.Visible = false; if (_sue) _m.Hud.Note(_r.Next(2) == 0 ? "Quelque chose te regardait passer." : "Ça n’avait pas de tête. Ça te regardait.", 2.5f); }
    }
}
