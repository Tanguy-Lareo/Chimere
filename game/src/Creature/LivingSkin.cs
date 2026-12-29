using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Squelette et peau de la créature. Les pièces assemblées ne sont plus des blocs rigides emboîtés : leurs
/// triangles forment un seul maillage, et chaque sommet suit les os qui l'entourent. Autour d'une articulation,
/// les deux pièces voisines suivent exactement le même mélange d'os (il ne dépend que de la position), donc le
/// raccord reste fermé quand le membre plie. Le corps a quatre vertèbres, le cou trois : ils se courbent.
///
/// Les nœuds des pièces restent en place (cinématique inverse, sélection et poses du builder) ; leurs maillages
/// ne sont simplement plus dessinés. « Repos » désigne la pose d'assemblage, dans l'espace créature.
/// </summary>
public partial class LivingSkin
{
    const int Spine = 4;

    /// <summary>Mélange d'os, réutilisé d'un sommet à l'autre.</summary>
    class Mix
    {
        public readonly int[] I = new int[24];
        public readonly float[] W = new float[24];
        public int N;
        public void Clear() => N = 0;
        public void Add(int bone, float w)
        {
            if (w <= 1e-4f) return;
            for (int i = 0; i < N; i++) if (I[i] == bone) { W[i] += w; return; }
            if (N < I.Length) { I[N] = bone; W[N++] = w; }
        }
        public void Scale(float s) { for (int i = 0; i < N; i++) W[i] *= s; }
    }

    /// <summary>Ensemble de sommets qui suivent la même loi : un segment rigide, le corps ou le cou.</summary>
    class Group
    {
        public Action<Vector3, float, Mix> Base;   // (position, poids, mélange)
        public Joint Up;                            // articulation vers le parent
        public readonly List<Joint> Down = new();
        public bool Rigid;
    }

    /// <summary>Articulation : part de l'os fille selon la position au repos.</summary>
    class Joint
    {
        public Group Parent, Child;
        public Vector3 At, Axis, Fore;
        public float F0, F1;
        public float Soft;   // rayon du congé (m)
        public float Lo, Hi, R1 = float.MaxValue, R2 = float.MaxValue;
        public bool Pied;    // cheville : ce qui dépasse devant elle est au pied, même sous une jambe couchée vers l'arrière
        public SCou Cou;     // cou en S : passé sa première vertèbre, rien n'y tient plus au corps, même là où la boucle revient au-dessus du dos
        public float Share(Vector3 x, bool child)
        {
            if (child && Cou != null) return Mathf.Max(Mathf.SmoothStep(0.35f, 1f, Cou.Rang(x)), Part(x, true));
            return Part(x, child);
        }
        float Part(Vector3 x, bool child)
        {
            var d = x - At; float t = d.Dot(Axis);
            float ax = Mathf.SmoothStep(Lo, Hi, t);
            if (Pied) return child ? Mathf.Max(ax, Mathf.SmoothStep(F0, F1, d.Dot(Fore))) : ax;
            if (R1 == float.MaxValue || (ax <= 0 && F1 <= F0) || (child && t >= Hi)) return ax;
            // Tout ce qui est devant la charnière de la gueule est tenu par le crâne : les lèvres restent jointes.
            float side = 1f - Mathf.SmoothStep(R1, R2, (d - Axis * t).Length());
            return F1 > F0 ? Mathf.Max(ax * side, Mathf.SmoothStep(F0, F1, d.Dot(Fore)) * (child ? 1f : side)) : ax * side;
        }
    }

    class Bone { public Node3D Node; public Transform3D BindInv; public Transform3D Now = Transform3D.Identity; public bool Tendu; public int Tendeur = -1; }

    /// <summary>Nœud fixé sur une surface qui se déforme (détail posé, ancre) : il la suit sans se déformer.</summary>
    class Rider { public Node3D Node; public Transform3D Bind, HostBind; public Node3D Host; public (int bone, float w)[] Mix; }

    readonly Creature _c;
    readonly List<Bone> _bones = new();
    readonly Dictionary<Node3D, Group> _groups = new();       // segment → groupe
    readonly List<Rider> _riders = new();
    readonly List<(Node3D node, Transform3D bind, float s)> _bodyAnchors = new();
    readonly Transform3D[] _spine = new Transform3D[Spine], _neck;
    readonly Vector3[] _spineJoint = new Vector3[Spine - 1], _neckJoint;
    /// <summary>Os du cou : trois, ou un par vertèbre d'un cou en S (« Vert1 », « Vert2 »…).</summary>
    readonly int NeckBones = 3;
    readonly Group _body;
    readonly Node3D _bodyNode, _neckNode, _headAnchor;
    readonly Transform3D _bodyBindInv, _neckBind, _headAnchorBind;
    readonly Vector3 _hind, _front, _chest;
    Skeleton3D _skeleton;

    /// <summary>Maillage unique dessiné à l'écran ; null pendant un geste du builder (aperçu rapide).</summary>
    public MeshInstance3D Mesh { get; private set; }
    /// <summary>Mène la peau vers la forme repliée des ailes (0 ouverte, 1 repliée). Faux si cette peau n'en a pas.</summary>
    public bool Replie(float part)
    {
        if (Mesh?.Mesh is not ArrayMesh m || m.GetBlendShapeCount() == 0) return false;
        if (Mathf.Abs(Mesh.GetBlendShapeValue(0) - part) > 1e-4f) Mesh.SetBlendShapeValue(0, part); return true;
    }
    /// <summary>Pour les épreuves : garde la forme repliée de chaque surface, que le moteur sans écran ne sait pas relire.</summary>
    public static bool GardeRepliees; public readonly List<Vector3[]> Repliees = new();
    /// <summary>Clé de pièce de chaque surface du maillage, et matière d'origine (peau ou dure).</summary>
    public readonly List<(string key, bool hard)> Surfaces = new();
    /// <summary>Longueur du dos, du bassin aux épaules (m).</summary>
    public float BackLength { get; }
    public bool HasNeck => _neckNode != null;

    Transform3D Rel(Node3D n) => PartValidator.RelativeTransform(n, _c);

    // ------------------------------------------------------------------ construction

    /// <param name="draw">false : squelette seul, les pièces restent dessinées telles quelles.</param>
    /// <param name="peau">Clé de peau partagée entre créatures identiques (bêtes d'une même espèce) ; nulle : peau propre.</param>
    /// <param name="differe">Laisse la soudure à faire : Trie, Unit, Soude puis Finit. Finit se fait sur le fil du jeu ; Unit aussi, ou ailleurs s'il répond (« SkinWelder.Sert »).</param>
    public LivingSkin(Creature c, bool draw, string peau = null, bool differe = false, bool atelier = false)
    {
        _c = c;
        for (int i = 0; i < Spine; i++) _spine[i] = Transform3D.Identity;
        var vert = SCou.Vertebres(c.Neck); if (vert.Count > 0) NeckBones = vert.Count + 1;
        _neck = new Transform3D[NeckBones]; _neckJoint = new Vector3[NeckBones - 1];
        for (int i = 0; i < NeckBones; i++) _neck[i] = Transform3D.Identity;
        if (!c.Parts.TryGetValue(Slots.Corps, out var body)) return;

        // Corps : quatre os le long de la colonne.
        _bodyNode = body; _bodyBindInv = Rel(body).AffineInverse();
        var bodyT = Rel(body);
        Vector3 On(float t) => bodyT * c.Spine.PointAt(t);
        _hind = On(0); _front = On(1); _chest = On(0.7f);
        BackLength = (_front - _hind).Length();
        for (int i = 0; i < Spine - 1; i++) _spineJoint[i] = On((i + 0.5f) / (Spine - 1));
        int b0 = _bones.Count;
        for (int i = 0; i < Spine; i++) _bones.Add(new Bone());
        _body = new Group { Base = (x, w, m) => Along(c.Spine.Fraction(_bodyBindInv * x) * (Spine - 1), Spine, b0, w, m) };
        _groups[body] = _body;
        foreach (var a in c.Anchors)
            foreach (var n in new[] { a.Node, a.MirrorNode })
                if (n != null && IsUnder(n, body)) _bodyAnchors.Add((n, Rel(n), c.Spine.Fraction(_bodyBindInv * Rel(n).Origin)));

        // Cou : trois os, de la base à la tête.
        if (c.Neck != null && c.Neck.FindChild("Anchor_tete", true, false) is Node3D ha)
        {
            _neckNode = c.Neck; _neckBind = Rel(c.Neck); _headAnchor = ha; _headAnchorBind = Rel(ha);
            Vector3 from = _neckBind.Origin, to = _headAnchorBind.Origin, dir = (to - from).Normalized();
            float len = Mathf.Max((to - from).Length(), 0.02f);
            for (int i = 0; i < NeckBones - 1; i++) _neckJoint[i] = vert.Count > 0 ? Rel(vert[i]).Origin : from.Lerp(to, (i + 1f) / NeckBones);
            if (vert.Count > 0) { Sinueux = new SCou(_neckBind, _neckJoint, to); dir = (_neckJoint[0] - from).Normalized(); len = 0.6f * (_neckJoint[0] - from).Length(); }
            int n0 = _bones.Count;
            for (int i = 0; i < NeckBones; i++) _bones.Add(new Bone());
            var neck = new Group { Base = Sinueux is { } s ? (x, w, m) => Along(s.Rang(x) - 0.5f, NeckBones, n0, w, m) : (x, w, m) => Along(Mathf.Clamp((x - from).Dot(dir) / len, 0, 1) * NeckBones - 0.5f, NeckBones, n0, w, m) };
            _groups[c.Neck] = neck;
            float r = Radius(c.Neck, from, dir, -0.05f, 0.35f * len);
            Link(_body, neck, from, dir, 0.55f * r, -0.35f * r, 0.75f * r, r * 1.05f, r * 1.7f); neck.Up.Cou = Sinueux;
        }
        if (c.Head != null)
        {
            var head = Segment(c.Head);
            var at = Rel(c.Head).Origin;
            var up = _neckNode != null ? _groups[c.Neck] : _body;
            var dir = _neckNode != null ? (at - (Sinueux != null ? _neckJoint[^1] : _neckBind.Origin)).Normalized() : (Rel(c.Head).Basis.Z).Normalized();
            float r = Radius(c.Head, at, dir, -0.1f, 0.12f);
            Link(up, head, at, dir, 0.45f * r, -0.55f * r, 0.35f * r, r * 1.1f, r * 1.8f);
            if (c.Jaw != null)
            {
                var j = head.Up; j.Fore = Rel(c.Head).Basis.Z.Normalized();
                j.F1 = (Rel(c.Jaw).Origin - at).Dot(j.Fore) + 0.1f * r; j.F0 = j.F1 - 0.6f * r;
            }
            foreach (var v in c.Volets) if (v.Porte) Segment(v.Node);
            if (c.Parts.TryGetValue(Slots.Bouche, out var mouth)) _groups[mouth] = head;
            if (c.Jaw != null) Segment(c.Jaw);
        }
        if (c.Parts.TryGetValue(Slots.Dos, out var back)) _groups[back] = _body;
        if (c.Wings.Count > 0) for (int i = 0; i < Spine; i++) _bones[b0 + i].Tendu = true;   // en vol, le tronc s'allonge en biais (Elan)
        foreach (var w in c.Wings)   // les ailes battent : un os chacune, et un second au poignet s'il est modelé
        {
            var bras = Segment(w.Node); _bones[^1].Tendu = true;
            if (w.Main == null) continue;
            var main = Segment(w.Main); _bones[^1].Tendu = true;
            if (!w.Voile) continue;
            // Membrane : tendue du flanc à la main, elle s'étire au lieu de se fendre au poignet et à l'épaule.
            var seul = bras.Base; var repos = Rel(w.Node).AffineInverse();
            bras.Base = (x, p, m) =>
            {
                var (flanc, bout) = Ailes.Tension(w, repos * x);
                if (flanc > 0) _body.Base(x, p * flanc, m);
                if (bout > 0) main.Base(x, p * bout, m);
                if (flanc + bout < 1f) seul(x, p * (1f - flanc - bout), m);
            };
        }
        // Une cuisse ou une queue gonflée n'emporte pas le ventre jusqu'aux autres membres : son emprise s'arrête à mi-chemin de leur racine.
        var racines = c.Legs.Concat(c.Arms).Concat(c.Fins).Where(l => !l.Souple).Select(l => Rel(l.Upper).Origin).Concat(c.QueueSouple ? new Vector3[0] : c.TailSegments.Take(1).Select(t => Rel(t).Origin)).ToArray();
        float Emprise(float rayon, Vector3 at, string slot)
        {
            float gonfle = c.Blueprint.ScaleOf(slot) / Mathf.Max(0.1f, c.Blueprint.ScaleOf(Slots.Corps)); if (gonfle <= 1f) return rayon;
            float libre = racines.Select(o => o.DistanceTo(at)).Where(d => d > 0.01f).DefaultIfEmpty(9f).Min();
            return Mathf.Min(rayon, Mathf.Max(rayon / gonfle, 0.38f * libre));
        }
        bool libre = ProceduralWalker.Depareillee(c);
        foreach (var leg in c.Legs.Concat(c.Arms).Concat(c.Fins))
        {
            if (leg.Souple) { foreach (var b in leg.Bras) Enfile(b.Chair, b.Os, raide: leg.Raide); continue; }
            Group u = Segment(leg.Upper), l = Segment(leg.Lower), f = Segment(leg.Foot);
            Vector3 hip = Rel(leg.Upper).Origin, knee = Rel(leg.Lower).Origin, ankle = Rel(leg.Foot).Origin;
            Vector3 d1 = (knee - hip).Normalized(), d2 = (ankle - knee).Normalized();
            float l1 = (knee - hip).Length();
            float r = Radius(leg.Upper, hip, d1, -0.1f * l1, 0.5f * l1);
            // Cuisse courte et large (varan) : elle glisse sous le flanc au lieu d'emporter la peau du ventre.
            float rs = Emprise(Mathf.Min(r, 0.65f * l1), hip, leg.Front ? Slots.Avant : Slots.Arriere);
            // Nageoire : large et mince, son congé suit l'épaisseur ; mesuré sur la largeur, il mangerait toute la lame.
            bool nageoire = c.Fins.Contains(leg);
            Link(_body, u, hip, d1, nageoire ? 0.5f * Epaisseur(leg.Upper, hip, d1, -0.1f * l1, 0.5f * l1) : 0.6f * r, -0.15f * l1, 0.5f * l1, rs * 1.02f, rs * 1.45f);
            float rk = Radius(leg.Lower, knee, d2, -0.02f, 0.08f), ra = Mathf.Min(rk, Radius(leg.Lower, ankle, d2, -0.08f, 0.02f));
            Link(u, l, knee, (d1 + d2).Normalized(), nageoire ? 0.5f * Epaisseur(leg.Lower, knee, d2, -0.02f, 0.12f) : 0.75f * rk, -0.95f * rk, 0.95f * rk);
            Link(l, f, ankle, d2, 0.7f * ra, -0.8f * ra, 0.8f * ra);
            // Un tibia couché vers l'arrière au-dessus de longs orteils ne les retient pas non plus.
            // Une patte démesurée se replie bien plus qu'au repos : ses orteils suivent le pied, pas le tibia.
            if (!nageoire && (libre || Orteils(leg.Foot, ankle, d2, ra))) { f.Up.Pied = true; f.Up.Fore = Rel(leg.Foot).Basis.Z.Normalized(); f.Up.F0 = -0.3f * ra; f.Up.F1 = 0.5f * ra; }
        }
        Group prev = _body; Vector3 at0 = Vector3.Zero;
        if (c.QueueSouple) Enfile(c.TailSegments[0], c.TailSegments.ToArray(), c.Blueprint.Def(Slots.Queue)?.Animal == c.Blueprint.Def(Slots.Corps)?.Animal);
        else for (int i = 0; i < c.TailSegments.Count; i++)
        {
            var seg = c.TailSegments[i];
            var g = Segment(seg);
            var at = Rel(seg).Origin;
            var dir = i + 1 < c.TailSegments.Count ? (Rel(c.TailSegments[i + 1]).Origin - at).Normalized() : i > 0 ? (at - at0).Normalized() : Vector3.Forward;
            float r = Radius(seg, at, dir, -0.05f, 0.12f);
            if (i == 0) { float e = Emprise(r, at, Slots.Queue); Link(prev, g, at, dir, 0.6f * r, -0.4f * r, 0.9f * r, e * 1.05f, e * 1.7f); }
            else Link(prev, g, at, dir, 0.7f * r, -1.1f * r, 1.1f * r);
            prev = g; at0 = at;
        }

        // Le reste (yeux, oreilles, cornes, accessoires) : un os par pièce, porté par la surface.
        foreach (var (key, piece) in c.Parts)
        {
            if (!Slots.IsDetail(key.EndsWith("_R") ? key[..^2] : key)) continue;
            Segment(piece);
            if (piece.GetParent() is not Node3D mount || mount.GetParent() is not Node3D host || GroupOf(host) is not { } g) continue;
            var bind = Rel(mount);
            var mix = new Mix();
            Weigh(g, bind.Origin, mix);
            if (g.Rigid && mix.N == 1) continue;
            _riders.Add(new Rider { Node = mount, Bind = bind, Host = host, HostBind = Rel(host), Mix = Enumerable.Range(0, mix.N).Select(i => (mix.I[i], mix.W[i])).ToArray() });
        }
        Pendent();
        foreach (var v in c.Volets) Segment(v.Node);
        foreach (var a in c.Antennes) Enfile(a.Chair, a.Os, libre: true);
        if (c.Voile != null) Tisse(c.Voile);
        if (!draw) { Assouplit(); return; }
        Reperes = new Gabarit(c, BackLength);
        if (peau != null && _peaux.TryGetValue(peau, out var deja)) { Partage(deja); return; }
        _cle = peau; _sauvage = differe && !atelier;   // à l'atelier, la peinture garde sa finesse même si la peau se soude à côté
        if ((!differe || peau != null || atelier) && !GardeRepliees && Trouve()) _aLire = true; else Lis();
        if (differe) return;
        Trie(); Unit(); Soude(); Finit();
    }
    string _cle; bool _sauvage;
    /// <summary>Vrai tant que la peau n'a pas été soudée (assemblage différé).</summary>
    public bool ACalculer => _lus != null || _aLire;
    /// <summary>Une peau gardée attend d'être relue.</summary>
    public bool ARelire => _aLire;

    /// <summary>Peau déjà soudée d'une créature identique : la souder prend l'essentiel du temps d'assemblage.</summary>
    record Peau(Mesh Maillage, Skin Os, (string key, bool hard)[] Surfaces, bool Soudee, Material Chair, ImageTexture Teinte, ImageTexture Enduit, bool Corne, float Relief);
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Peau> _peaux = new();
    /// <summary>Oublie les peaux partagées (changement de monde).</summary>
    public static void VidePeaux() { _peaux.Clear(); Ailes.Vide(); }

    void Partage(Peau q)
    {
        foreach (var piece in _c.Parts.Values) foreach (var m in SeamFuser.OwnMeshes(piece)) if (GroupOf(m) != null) m.Layers = 0;
        Surfaces.AddRange(q.Surfaces); Welded = q.Soudee; Montre(q.Maillage, q.Os);
        // Chaque bête garde sa propre matière : elle seule se mouille ou rougit.
        for (int i = 0; i < Surfaces.Count; i++) if (q.Maillage.SurfaceGetMaterial(i) == q.Chair) Mesh.SetSurfaceOverrideMaterial(i, _c.SkinMaterial);
        (_teinte, _enduit) = (q.Teinte, q.Enduit); Relief = q.Relief; Enduit(q.Corne);
    }

    // ------------------------------------------------------------------ peinture

    /// <summary>Repères de peinture, relevés sur la pose d'assemblage.</summary>
    public Gabarit Reperes { get; }
    Toile _toile; ImageTexture _teinte, _enduit;
    /// <summary>Vrai dans l'atelier : la toile est gardée après l'assemblage, prête à être repeinte.</summary>
    public static bool GardeToile;

    /// <summary>La peau vue par le peintre ; relue sur le maillage si l'assemblage ne l'a pas gardée.</summary>
    public Toile Toile
    {
        get
        {
            if (_toile != null || Mesh == null) return _toile;
            var l = new List<Toile.Etoffe>();
            for (int i = 0; i < Surfaces.Count; i++)
            {
                var a = Mesh.Mesh.SurfaceGetArrays(i);
                l.Add(new Toile.Etoffe(Surfaces[i].key, Surfaces[i].hard && !CreatureAssembler.EstMembrane(Mesh.Mesh.SurfaceGetMaterial(i)), a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(), a[(int)Godot.Mesh.ArrayType.Color].AsColorArray(), a[(int)Godot.Mesh.ArrayType.Custom0].AsFloat32Array(),
                    a[(int)Godot.Mesh.ArrayType.Custom1].AsFloat32Array(), a[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array(), a[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array()));
            }
            Reperes.Prepare(_c.Blueprint.Peinture); _toile = new Toile(Reperes, l); _toile.Peint(_c.Blueprint.Peinture); return _toile;
        }
    }

    /// <summary>Refait la peinture sans toucher au maillage. « apercu » : couche pas encore posée.</summary>
    public void Repeint(Peinture p, Couche apercu = null)
    {
        if (Toile is not { } t) return;
        Reperes.Prepare(p); t.Peint(p, apercu); Montre(t, t.CorneTouchee(p) || apercu != null && (apercu.Sur & Matieres.Corne) != 0);
    }

    /// <summary>Montre le coup de pinceau en cours.</summary>
    public void Repeint(Toile.Geste g) { _toile.Peint(g); Montre(_toile, (g.C.Sur & Matieres.Corne) != 0 || _corne != null); }

    void Montre(Toile t, bool corne) { t.Images(ref _teinte, ref _enduit); Enduit(corne); }

    ShaderMaterial _corne;
    /// <summary>Matières qui portent la peinture : la chair, et la corne si elle est peinte.</summary>
    public IEnumerable<ShaderMaterial> Peintes => new[] { _c.SkinMaterial, _corne, _outre, _outre?.NextPass as ShaderMaterial }.Where(m => m != null);
    ShaderMaterial _outre;   // membrane de la vessie, propre à cette bête dès qu'elle est peinte

    /// <summary>Corne prête à recevoir la peinture et le trait du pinceau, même encore nue.</summary>
    public void PrepareCorne() => Enduit(true);

    void Enduit(bool corne)
    {
        if (corne && _corne == null && Mesh != null)
        {
            _corne = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/dur.gdshader") };
            for (int i = 0; i < Surfaces.Count; i++) if (Surfaces[i].hard && Mesh.Mesh.SurfaceGetMaterial(i) != CreatureAssembler.Membrane) Mesh.SetSurfaceOverrideMaterial(i, _corne);   // une membrane reste translucide
        }
        if ((Vessie || _c.Voile != null) && _outre == null && Mesh != null && (corne || _teinte != null))
        {
            _outre = (ShaderMaterial)CreatureAssembler.Membrane.Duplicate(); _outre.NextPass = (ShaderMaterial)CreatureAssembler.Membrane.NextPass.Duplicate();
            for (int i = 0; i < Surfaces.Count; i++) if (CreatureAssembler.EstMembrane(Mesh.Mesh.SurfaceGetMaterial(i))) Mesh.SetSurfaceOverrideMaterial(i, _outre);
        }
        foreach (var m in Peintes) Colle(m);
    }

    /// <summary>Donne à une matière la peinture de cette créature.</summary>
    public void Colle(ShaderMaterial m) { if (m == null || _teinte == null) return; m.SetShaderParameter("peinture", _teinte); m.SetShaderParameter("enduit", _enduit); m.SetShaderParameter("peint", true); }

    /// <summary>Os de la peau par rapport au repos, tels qu'ils sont posés à cet instant.</summary>
    public Transform3D[] Pose() => _bones.Select(b => b.Now).ToArray();
    /// <summary>Pièce qui porte un os de la peau, pour les contrôles.</summary>
    public string PieceDe(int os)
    {
        for (Node n = _bones[os].Node; n != null && n != _c; n = n.GetParent()) if (n.HasMeta("part_id")) return _c.Parts.FirstOrDefault(p => p.Value == n).Key ?? "?";
        return os < Spine ? Slots.Corps : Slots.Cou;
    }

    static bool IsUnder(Node n, Node piece)
    {
        for (var p = n.GetParent(); p != null; p = p.GetParent()) if (p.HasMeta("part_id")) return p == piece;
        return false;
    }

    Group Segment(Node3D node)
    {
        if (_groups.TryGetValue(node, out var g)) return g;
        int b = _bones.Count;
        _bones.Add(new Bone { Node = node, BindInv = Rel(node).AffineInverse() });
        return _groups[node] = new Group { Base = (_, w, m) => m.Add(b, w), Rigid = true };
    }

    /// <summary>Bras souple : une file d'os sous un seul maillage. Chaque sommet suit les deux os les plus proches le long du bras, enroulements compris.</summary>
    void Enfile(Node3D chair, Node3D[] os, bool memeBete = false, bool libre = false, bool raide = false)
    {
        int n = os.Length - 1, b0 = _bones.Count; const int Fin = 5;
        var j = os.Select(o => Rel(o).Origin).ToArray();
        for (int i = 0; i < n; i++) _bones.Add(new Bone { Node = os[i], BindInv = Rel(os[i]).AffineInverse() });
        var axe = new Vector3[n * Fin + 1];
        for (int i = 0; i < axe.Length; i++)
        {
            int k = Mathf.Min(i / Fin, n - 1);
            axe[i] = j[k].CubicInterpolate(j[k + 1], k > 0 ? j[k - 1] : 2 * j[0] - j[1], k + 2 <= n ? j[k + 2] : 2 * j[n] - j[n - 1], (float)(i - k * Fin) / Fin);
        }
        float Ou(Vector3 x)
        {
            float mieux = float.MaxValue, u = 0;
            for (int i = 0; i + 1 < axe.Length; i++)
            {
                var d = axe[i + 1] - axe[i]; float f = Mathf.Clamp((x - axe[i]).Dot(d) / Mathf.Max(1e-9f, d.LengthSquared()), 0, 1), e = x.DistanceSquaredTo(axe[i] + d * f);
                if (e < mieux) { mieux = e; u = (i + f) / Fin; }
            }
            return u;
        }
        // Carapace : la peau ne se fond qu'au ras des articulations.
        static float Net(float u) { float k = Mathf.Floor(u); return k + Mathf.Clamp((u - k - 0.5f) / 0.30f + 0.5f, 0f, 1f); }
        var g = new Group { Base = raide ? (x, w, m) => Along(Net(Ou(x) - 0.5f), n, b0, w, m) : (x, w, m) => Along(Ou(x) - 0.5f, n, b0, w, m) };
        _groups[chair] = g; foreach (var o in os) _groups[o] = g;
        _files.Add((chair, g, b0, n));
        if (libre) return;   // planté sur une pièce posée : rien à fondre
        var dir = (j[1] - j[0]).Normalized(); float r = Radius(chair, j[0], dir, -0.05f, 0.08f);
        if (memeBete) Link(_body, g, j[0], dir, 0.5f * r, -r, r);   // même corps qui continue : la section entière tourne, voile dorsale comprise
        else Link(_body, g, j[0], dir, 0.6f * r, -0.4f * r, 0.9f * r, r * 1.05f, r * 1.7f);
    }

    static void Link(Group parent, Group child, Vector3 at, Vector3 axis, float soft, float lo, float hi, float r1 = float.MaxValue, float r2 = float.MaxValue)
    {
        var j = new Joint { Soft = soft, Parent = parent, Child = child, At = at, Axis = axis, Lo = lo, Hi = Mathf.Max(hi, lo + 0.01f), R1 = r1, R2 = r2 };
        child.Up = j; parent.Down.Add(j);
    }

    /// <summary>Groupe d'un maillage : le premier segment déclaré en remontant.</summary>
    Group GroupOf(Node n)
    {
        for (; n != null && n != _c; n = n.GetParent()) if (n is Node3D n3 && _groups.TryGetValue(n3, out var g)) return g;
        return null;
    }

    /// <summary>Répartit un poids entre deux os voisins d'une chaîne ; u = position en nombre d'os.</summary>
    static void Along(float u, int n, int first, float w, Mix m)
    {
        u = Mathf.Clamp(u, 0, n - 1);
        int i = Mathf.Min((int)u, n - 2);
        float t = u - i;
        m.Add(first + i, w * (1 - t)); m.Add(first + i + 1, w * t);
    }

    [ThreadStatic] static Mix _tmp;

    static void Weigh(Group g, Vector3 x, Mix m)
    {
        m.Clear();
        float up = 1f;
        if (g.Up != null) { up = g.Up.Share(x, true); if (up < 1f) g.Up.Parent.Base(x, 1f - up, m); }
        if (up > 0) g.Base(x, up, m);
        foreach (var j in g.Down)
        {
            float s = j.Share(x, false);
            if (s <= 0) continue;
            m.Scale(1f - s); j.Child.Base(x, s, m);
        }
    }

    /// <summary>Rayon d'une pièce autour d'un axe, dans une tranche.</summary>
    float Radius(Node3D piece, Vector3 at, Vector3 dir, float lo, float hi)
    {
        var r = new List<float>();
        foreach (var m in SeamFuser.OwnMeshes(piece))
        {
            var xf = Rel(m);
            foreach (var v in Surface.Flesh(m.Mesh))
            {
                var d = xf * v - at; float t = d.Dot(dir);
                if (t >= lo && t <= hi) r.Add((d - dir * t).Length());
            }
            if (r.Count > 0 && piece is not MeshInstance3D) break;
        }
        if (r.Count == 0) return 0.08f;
        r.Sort();
        return Mathf.Max(r[(int)(r.Count * 0.9f)], 0.02f);
    }

    /// <summary>Vrai si les orteils, loin devant la cheville, passeraient au tibia : ils s'étireraient à chaque pas.</summary>
    bool Orteils(Node3D pied, Vector3 at, Vector3 axe, float rayon)
    {
        var avant = Rel(pied).Basis.Z.Normalized();
        return pied.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Any(m => { var xf = Rel(m); return m.Mesh.GetFaces().Any(v => { var d = xf * v - at; return d.Dot(avant) > 2f * rayon && d.Dot(axe) < 0.3f * rayon; }); });
    }

    /// <summary>Demi-épaisseur d'une lame : le plus petit rayon, toutes directions confondues, dans une tranche autour d'un axe.</summary>
    float Epaisseur(Node3D piece, Vector3 at, Vector3 dir, float lo, float hi)
    {
        var a = dir.Cross(Mathf.Abs(dir.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(); var b = dir.Cross(a);
        var pts = SeamFuser.OwnMeshes(piece).SelectMany(m => { var xf = Rel(m); return Surface.Flesh(m.Mesh).Select(v => xf * v - at); }).Where(d => d.Dot(dir) >= lo && d.Dot(dir) <= hi).ToList();
        if (pts.Count == 0) return 0.03f;
        return Mathf.Max(0.02f, Enumerable.Range(0, 18).Min(i => { var n = a * Mathf.Cos(i * Mathf.Pi / 18) + b * Mathf.Sin(i * Mathf.Pi / 18); return (pts.Max(d => d.Dot(n)) - pts.Min(d => d.Dot(n))) / 2; }));
    }

    class Part
    {
        public string Key; public SoftNormals.Matter Kind; public Material Mat; public Group G;
        public bool Hard => Kind == SoftNormals.Matter.Hard;
        public Vector2[] U, U2;                      // filets clairs des arêtes (Filets), ou null
        public Vector3[] P, N; public Color[] C;     // coins des triangles, espace créature
        public Vector3[] P2, N2;                     // les mêmes, aile repliée ; nuls ailleurs
        public int Aile = -1;                        // os d'une aile de peau : sa place repliée se déduit des os qui la partagent (Partage)
        public float[] Mix;                          // poids des os par sommet soudé, ou null
        public int[] Vert;
        public int[] OB; public float[] OW, OP, OF;
    }

    /// <summary>Triangles d'un maillage, en espace créature, dans l'enroulement de Godot même en miroir.</summary>
    static (Vector3[] p, Color[] c, Vector3[] p2) Soup(Godot.Collections.Array a, Transform3D xf, Vector3[] v2 = null)
    {
        var v = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
        var col = a[(int)Godot.Mesh.ArrayType.Color].VariantType == Variant.Type.Nil ? null : a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
        var idx = a[(int)Godot.Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Godot.Mesh.ArrayType.Index].AsInt32Array();
        int n = (idx?.Length ?? v.Length) / 3 * 3;
        var p = new Vector3[n]; var c = new Color[n]; var p2 = v2 == null ? null : new Vector3[n];
        bool flip = xf.Basis.Determinant() < 0;
        for (int t = 0; t < n; t++)
        {
            int j = t % 3, i = idx?[t] ?? t, o = t - j + (flip ? (3 - j) % 3 : j);
            p[o] = xf * v[i]; c[o] = col?[i] ?? Colors.White; if (p2 != null) p2[o] = xf * v2[i];
        }
        return (p, c, p2);
    }

    /// <summary>Sépare un volume en morceaux d'un seul tenant (une crinière est faite de mèches posées).</summary>
    internal static List<int[]> Pieces(Vector3[] p)
    {
        var id = new Dictionary<Vector3I, int>(); var up = new List<int>();
        int Find(int x) { while (up[x] != x) x = up[x] = up[up[x]]; return x; }
        int Id(Vector3 v)
        {
            var k = new Vector3I(Mathf.RoundToInt(v.X * 20000), Mathf.RoundToInt(v.Y * 20000), Mathf.RoundToInt(v.Z * 20000));
            if (!id.TryGetValue(k, out int i)) { id[k] = i = up.Count; up.Add(i); }
            return i;
        }
        var first = new int[p.Length / 3];
        for (int t = 0; t < first.Length; t++)
        {
            int a = Id(p[3 * t]), b = Id(p[3 * t + 1]), c = Id(p[3 * t + 2]);
            up[Find(a)] = Find(b); up[Find(b)] = Find(c); first[t] = a;
        }
        return Enumerable.Range(0, first.Length).GroupBy(t => Find(first[t])).Select(g => g.ToArray()).ToList();
    }

    /// <summary>Surface d'une pièce, lue chez le moteur avant le calcul.</summary>
    record Lue(string Key, Group G, Material Mat, SoftNormals.Matter Kind, bool Posee, Vector3[] P, Color[] C, Vector3[] P2, int Aile);
    /// <summary>Surface calculée, prête à être confiée au moteur.</summary>
    record Tissu((string key, bool hard) Cle, Material Mat, Vector3[] P, Vector3[] N, Color[] C, Vector2[] U, Vector2[] U2, int[] OB, float[] OW, float[] OP, float[] OF, Vector3[] P2, Vector3[] N2);
    List<Lue> _lus; List<Tissu> _tissus; readonly Dictionary<string, string> _animaux = new(); readonly HashSet<string> _plumage = new();
    Vector3 _hinge, _fore; bool _gueule; readonly List<(Vector3 at, float r)> _orbites = new(); (Vector3 bas, Vector3 haut)? _col; Carapace _carapace;

    /// <summary>Premier temps, sur le fil du jeu : lit les maillages et les repères des pièces.</summary>
    void Lis()
    {
        _lus = new(); _animaux.Clear(); _plumage.Clear();
        foreach (var (key, piece) in _c.Parts)
        {
            string animal = _animaux[key] = PartRegistry.Get(piece.GetMeta("part_id", "").AsString())?.Animal ?? "";
            if (key is Slots.Corps or Slots.Cou or Slots.Tete && Ailes.Oiseau(animal)) _plumage.Add(key);
        }
        _replis = null;
        if (Ailes.Mouvements(_c, Rel) is { Count: > 0 } replis)
        {
            _replis = Enumerable.Repeat(Transform3D.Identity, _bones.Count).ToArray();
            for (int i = 0; i < _bones.Count; i++) if (_bones[i].Node is { } noeud && replis.TryGetValue(noeud, out var t)) _replis[i] = t;
        }
        foreach (var (key, piece) in _c.Parts)
            foreach (var m in SeamFuser.OwnMeshes(piece).ToList())
            {
                if (GroupOf(m) is not { } g) continue;
                int aile = _replis == null || key != Slots.Dos ? -1 : _bones.FindIndex(b => b.Node == m && _c.Wings.Any(w => w.Node == m || w.Main == m));
                var xf = Rel(m);
                bool posee = Slots.IsDetail(key.EndsWith("_R") ? key[..^2] : key) || key == Slots.Bouche;
                for (int s = 0; s < m.Mesh.GetSurfaceCount(); s++)
                {
                    var mat = m.GetSurfaceOverrideMaterial(s);
                    var kind = mat != _c.SkinMaterial ? SoftNormals.Matter.Hard : SoftNormals.MatterOf(m.Mesh, s);
                    var a = m.Mesh.SurfaceGetArrays(s); var (p, c, p2) = Soup(a, xf, key == Slots.Dos && _c.Wings.Count > 0 ? Ailes.Repliee(_c, m, a) : null);
                    if (p.Length > 0) _lus.Add(new Lue(key, g, mat, kind, posee, p, c, p2, aile));
                }
                m.Layers = 0;   // reste là pour la sélection et les mesures, mais n'est plus dessiné
            }
        if (!_c.Blueprint.Peinture.Vide) Reperes.Prepare(_c.Blueprint.Peinture);
        _gueule = _c.Jaw != null && _c.Head != null;
        _col = _c.Neck != null && _c.Head != null ? (Rel(_c.Neck).Origin, Rel(_c.Head).Origin) : null;
        _carapace = null;
        if (_c.Parts.TryGetValue(Slots.Dos, out var tuiles) && _c.Blueprint.Def(Slots.Dos)?.Category == "carapace"
            && _c.Anchors.FirstOrDefault(a => a.Slot == Slots.Queue)?.Node is { } q && _c.Anchors.FirstOrDefault(a => a.Slot == Slots.Cou)?.Node is { } n)
        {
            float taille = _c.Blueprint.ScaleOf(Slots.Dos);
            _carapace = new Carapace { Anneaux = tuiles.FindChild("Anneaux", true, false) != null ? CreatureAssembler.CorpsNatif(_c.Blueprint.Def(Slots.Dos).Animal) : null, Taille = taille, VersModele = Rel(tuiles).AffineInverse(), Queue = Rel(q).Origin, Cou = Rel(n).Origin,
                Chez = _animaux.GetValueOrDefault(Slots.Dos) == _animaux.GetValueOrDefault(Slots.Corps) && (_c.Spine == null || _c.Spine.Straight) };
        }
        // Tête coiffée sur un cou étranger : le congé, large, raserait la tourelle de ses yeux.
        if (_c.Neck != null && CreatureAssembler.Pendant(_c.Blueprint.Def(Slots.Tete)) > 0)
            foreach (var y in new[] { Slots.Yeux, Slots.Yeux + "_R" }) if (_c.Parts.TryGetValue(y, out var o) && _c.Head.IsAncestorOf(o)) _orbites.Add((Rel(o).Origin, 0.095f * Mathf.Abs(Rel(_c.Head).Basis.Scale.Y)));
        if (_gueule) { _hinge = Rel(_c.Jaw).Origin; _fore = Rel(_c.Head).Basis.Z.Normalized(); }
    }

    List<SkinWelder.Shell> _volumes; List<(string key, Group g)> _maitres; List<Part> _parts, _meches; List<List<(Vector3[] p, int shell, int tri)>> _unions;

    /// <summary>Deuxième temps : sépare les volumes de chair de ce qui est posé dessus. Calcul pur, possible sur un autre fil.</summary>
    public void Trie()
    {
        if (_aLire) { Relit(); return; }
        var shells = _volumes = new(); var owners = _maitres = new(); var parts = _parts = new(); var tufts = _meches = new();
        foreach (var (key, g, mat, kind, posee, p, c, p2, aile) in _lus)
        {
            var rest = new Part { Key = key, G = g, Mat = mat, Kind = kind, P = p, C = c, P2 = p2, Aile = p2 == null ? -1 : aile };
            if (kind >= SoftNormals.Matter.Poil) { (rest.P, rest.C) = ((Vector3[])p.Clone(), (Color[])c.Clone()); tufts.Add(rest); continue; }   // copie : une seconde soudure repart du modèle
            if (kind != SoftNormals.Matter.Hard && !posee)
            {
                // Les volumes de chair sont soudés ; mèches et écailles restent posées dessus.
                var bits = Pieces(p);
                float Area(int[] b) => b.Sum(t => (p[3 * t + 1] - p[3 * t]).Cross(p[3 * t + 2] - p[3 * t]).Length());
                float most = bits.Max(Area);
                var loose = new List<int>();
                foreach (var b in bits)
                {
                    float area = Area(b);
                    bool flesh = key == Slots.Dos ? bits.Count == 1 : area == most || (key is Slots.Cou or Slots.Tete && area > 0.03f * most && b.Average(t => c[3 * t].A) > 0.25f);
                    if (!flesh) { loose.AddRange(b); continue; }
                    var sp = b.SelectMany(t => new[] { p[3 * t], p[3 * t + 1], p[3 * t + 2] }).ToArray();
                    float e = 0; for (int i = 0; i < sp.Length; i += 3) e += sp[i].DistanceTo(sp[i + 1]);
                    shells.Add(new SkinWelder.Shell { P = sp, C = b.SelectMany(t => new[] { c[3 * t], c[3 * t + 1], c[3 * t + 2] }).ToArray(), Tag = owners.Count, Edge = e / (sp.Length / 3), Flat = kind == SoftNormals.Matter.Robe });
                    owners.Add((key, g));
                }
                if (loose.Count == 0) continue;
                rest.P = loose.SelectMany(t => new[] { p[3 * t], p[3 * t + 1], p[3 * t + 2] }).ToArray();
                rest.C = loose.SelectMany(t => new[] { c[3 * t], c[3 * t + 1], c[3 * t + 2] }).ToArray();
                if (p2 != null) rest.P2 = loose.SelectMany(t => new[] { p2[3 * t], p2[3 * t + 1], p2[3 * t + 2] }).ToArray();
            }
            parts.Add(rest);
        }
        Etage();
        Vector3[] Corps() => shells.Where(s => owners[s.Tag].key == Slots.Corps).SelectMany(s => s.P).ToArray();
        if (_carapace != null) foreach (var t in tufts) if (t.Key == Slots.Dos) _carapace.Pose(t.P, Corps(), shells.Where(s => owners[s.Tag].key is { } k && Slots.IsLeg(k.EndsWith("_R") ? k[..^2] : k)).SelectMany(s => s.P).Concat(_carapace.Anneaux != null ? Array.Empty<Vector3>() : tufts.Where(x => x.Key == Slots.Corps).SelectMany(x => x.P)).ToArray());
        if (_carapace?.Anneaux != null) foreach (var t in tufts) if (t.Key is Slots.Corps or Slots.Cou) _carapace.Couche(t.P);
        // Collerette sur un corps qui n'est pas le sien : elle remonte et s'élargit pour ne pas y disparaître.
        if (_col is not { } col || _animaux.GetValueOrDefault(Slots.Corps) == _animaux.GetValueOrDefault(Slots.Cou)) return;
        var corps = Corps();
        foreach (var t in tufts) if (t.Key == Slots.Cou && t.Kind == SoftNormals.Matter.Plume) Collerette.Pose(t.P, corps, col.bas, col.haut);
    }

    /// <summary>Troisième temps : union exacte des volumes, faite par le moteur. Hors du fil du jeu, celui-ci doit répondre (« SkinWelder.Sert »).</summary>
    public void Unit() { while (!UnitUne()) { } }

    /// <summary>Une couche de l'union, et une seule : en jeu, chacune a son image. Vrai quand toutes sont faites.</summary>
    public bool UnitUne()
    {
        if (_aLire) { if (_tissus != null) return true; _aLire = false; Lis(); Trie(); }   // fichier abîmé : la peau se calcule
        _unions ??= new(); if (_unions.Count < _couches.Count) _unions.Add(SkinWelder.Union(_couches[_unions.Count].volumes));
        return _unions.Count >= _couches.Count;
    }

    /// <summary>Quatrième temps, le plus long : arrondit les jonctions, plante le poil, répartit les os. Calcul pur, possible sur un autre fil.</summary>
    public void Soude()
    {
        if (_aLire) return;
        var shells = _volumes; var owners = _maitres; var parts = _parts; var tufts = _meches;
        var cuirasses = shells.Where(s => s.Flat && s.C.Count(c => Filets.Cuirasse(c.A)) > 0.1f * s.C.Length).Select(s => s.Tag).ToHashSet();
        var couches = _couches.Zip(_unions ?? _couches.Select(_ => (List<(Vector3[] p, int shell, int tri)>)null), (couche, union) => SkinWelder.Weld(couche.volumes, union, (a, b) =>
        {
            float r = Fillet(owners[a].g, owners[b].g);
            if (cuirasses.Contains(a) && cuirasses.Contains(b)) return 0.012f;   // plaque contre plaque : l'arête reste vive
            // Cheville : congé court, sinon il avale les doigts.
            return IsFoot(owners[a].key) || IsFoot(owners[b].key) ? Mathf.Min(r, 0.035f) : r;
        }, !_gueule ? null : (a, p) =>
        {
            // Le congé du cou ne remonte pas dans la gueule : il décollerait les lèvres.
            return owners[a].key == Slots.Tete && ((p - _hinge).Dot(_fore) > -0.01f || _orbites.Any(o => p.DistanceTo(o.at) < o.r));
        })).ToList();
        var weld = Reunit(couches);
        Welded = weld != null;
        if (weld != null) Contacts(weld, owners);
        if (weld != null)
        {
            var mix = WeldWeights(weld, owners);
            // Normales sur toute la peau d'un coup : aucune cassure de lumière à la jonction de deux pièces.
            var all = weld.T.SelectMany(t => new[] { weld.P[t.a], weld.P[t.b], weld.P[t.c] }).ToArray();
            var nrm = SoftNormals.Of(all, SoftNormals.Skin, weld.T.Select(t => weld.Src[t.src].flat ? SoftNormals.Robe : SoftNormals.Skin).ToArray());
            var (fu, fu2) = Filets.De(weld);
            foreach (var g in Enumerable.Range(0, weld.T.Count).GroupBy(t => (key: owners[weld.Tag(weld.T[t].src)].key, weld.Src[weld.T[t].src].flat)))
            {
                var tri = g.ToArray();
                var vert = tri.SelectMany(t => new[] { weld.T[t].a, weld.T[t].b, weld.T[t].c }).ToArray();
                parts.Add(new Part
                {
                    Key = g.Key.key, Kind = g.Key.flat ? SoftNormals.Matter.Robe : SoftNormals.Matter.Peau, Mat = _c.SkinMaterial, P = vert.Select(v => weld.P[v]).ToArray(),
                    C = g.Key.flat ? tri.SelectMany(t => Enumerable.Repeat(weld.Src[weld.T[t].src].color, 3)).ToArray() : vert.Select(v => weld.C[v]).ToArray(),
                    N = tri.SelectMany(t => new[] { nrm[3 * t], nrm[3 * t + 1], nrm[3 * t + 2] }).ToArray(), Mix = mix, Vert = vert,
                    U = tri.SelectMany(t => new[] { fu[3 * t], fu[3 * t + 1], fu[3 * t + 2] }).ToArray(), U2 = tri.SelectMany(t => new[] { fu2[3 * t], fu2[3 * t + 1], fu2[3 * t + 2] }).ToArray(),
                });
            }
            Plant(tufts, weld, mix, owners);
        }
        else
        {
            for (int i = 0; i < shells.Count; i++) parts.Add(new Part { Key = owners[i].key, G = owners[i].g, Kind = shells[i].Flat ? SoftNormals.Matter.Robe : SoftNormals.Matter.Peau, Mat = _c.SkinMaterial, P = shells[i].P, C = shells[i].C });
            Plant(tufts, null, null, owners);
        }
        Parallel.ForEach(tufts, Prepare); MesureRelief(tufts);
        parts.AddRange(tufts);
        if (weld != null) Robes.Mele(parts.Where(p => p.Kind is SoftNormals.Matter.Robe or SoftNormals.Matter.Poil).Select(p => new Robes.Pan(p.Key, _animaux.GetValueOrDefault(p.Key), p.Kind == SoftNormals.Matter.Poil, p.P, p.C, p.Vert)).ToList());
        Parallel.ForEach(parts, Compute);
        _tissus = parts.GroupBy(p => (p.Key, p.Hard)).Select(g => new Tissu(g.Key, g.First().Mat, g.SelectMany(p => p.P).ToArray(), g.SelectMany(p => p.N).ToArray(),
            g.SelectMany(p => p.C).ToArray(), g.SelectMany(p => p.U ?? new Vector2[p.P.Length]).ToArray(), g.SelectMany(p => p.U2 ?? new Vector2[p.P.Length]).ToArray(), g.SelectMany(p => p.OB).ToArray(), g.SelectMany(p => p.OW).ToArray(), g.SelectMany(p => p.OP).ToArray(), g.SelectMany(p => p.OF).ToArray(),
            g.Any(p => p.P2 != null) ? g.SelectMany(p => p.P2 ?? p.P).ToArray() : null, g.Any(p => p.P2 != null) ? g.SelectMany(p => p.N2 ?? p.N).ToArray() : null)).ToList();
        Toiles(); Moule();
    }

    /// <summary>Range les facettes dans la toile et, si la bête est peinte, calcule sa peinture : après le mélange des robes, qu'elle recouvre.</summary>
    void Toiles()
    {
        var l = Etoffes(); Toile.Numerote(l, _sauvage); Enduis(l);
    }

    /// <summary>Une membrane est rangée avec les matières dures, mais se peint comme la chair.</summary>
    List<Toile.Etoffe> Etoffes() => _tissus.Select(t => new Toile.Etoffe(t.Cle.key, t.Cle.hard && !CreatureAssembler.EstMembrane(t.Mat), t.P, t.C, t.OP, t.OF, t.OB, t.OW)).ToList();

    void Enduis(List<Toile.Etoffe> l = null)
    {
        var p = _c.Blueprint.Peinture; if (p.Vide) return;
        _toile = new Toile(Reperes, l ?? Etoffes()); _toile.Peint(p);
    }

    ArrayMesh _maille;
    /// <summary>Maillage de la peau finie, encore sans matières. Rien n'y attend le fil du jeu : le moteur prend les données et les pose à son heure.</summary>
    void Moule()
    {
        var tissus = _tissus; _maille = null; if (tissus == null || tissus.Count == 0) return;
        var mesh = new ArrayMesh(); bool plis = tissus.Any(t => t.P2 != null);
        if (plis) { mesh.BlendShapeMode = Godot.Mesh.BlendShapeMode.Normalized; mesh.AddBlendShape("Repliee"); }
        foreach (var t in tissus)
        {
            var arr = new Godot.Collections.Array();
            arr.Resize((int)Godot.Mesh.ArrayType.Max);
            arr[(int)Godot.Mesh.ArrayType.Vertex] = t.P;
            arr[(int)Godot.Mesh.ArrayType.Normal] = t.N;
            arr[(int)Godot.Mesh.ArrayType.Color] = t.C;
            arr[(int)Godot.Mesh.ArrayType.TexUV] = t.U;
            arr[(int)Godot.Mesh.ArrayType.TexUV2] = t.U2;
            arr[(int)Godot.Mesh.ArrayType.Bones] = t.OB;
            arr[(int)Godot.Mesh.ArrayType.Weights] = t.OW;
            arr[(int)Godot.Mesh.ArrayType.Custom0] = t.OP;
            arr[(int)Godot.Mesh.ArrayType.Custom1] = t.OF;
            Godot.Collections.Array<Godot.Collections.Array> formes = null;
            if (plis)
            {
                // Une forme vaut pour tout le maillage : ailleurs que sur les ailes, elle ne change rien.
                var f = new Godot.Collections.Array(); f.Resize((int)Godot.Mesh.ArrayType.Max); (f[(int)Godot.Mesh.ArrayType.Vertex], f[(int)Godot.Mesh.ArrayType.Normal]) = (t.P2 ?? t.P, t.N2 ?? t.N);
                formes = new() { f };
            }
            mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr, formes, null, SoftNormals.RestFormat);
        }
        _maille = mesh;
    }

    /// <summary>Dernier temps, sur le fil du jeu : confie la peau au moteur et l'attache au squelette.</summary>
    public void Finit()
    {
        if (_aLire)
        {
            _aLire = false; var mats = _matieres.Any(k => k >= 0) ? Dures() : null;
            _tissus = _tissus.Select((t, i) => t with { Mat = _matieres[i] < 0 ? _c.SkinMaterial : mats[_matieres[i]] }).ToList();
        }
        else _aGarder = _unions == null ? null : _tissus;   // sans union (vignettes), ce n'est pas la vraie peau
        var tissus = _tissus; _relus = _lus; _lus = null; _tissus = null; _volumes = null; _maitres = null; _parts = _meches = null; _unions = null; _couches = null;
        if (tissus == null || tissus.Count == 0) return;
        var mesh = _maille; _maille = null;
        foreach (var t in tissus) { mesh.SurfaceSetMaterial(Surfaces.Count, t.Mat); Surfaces.Add(t.Cle); if (GardeRepliees) Repliees.Add(t.P2 ?? t.P); }
        Montre(mesh, null);
        bool corne = false;
        if (_peinte is { } relue) { (_teinte, _enduit) = Toile.Images(relue); _peinte = null; Enduit(corne = _c.Blueprint.Peinture.Couches.Any(k => (k.Sur & Matieres.Corne) != 0)); }
        else if (_toile != null) { Montre(_toile, corne = _toile.CorneTouchee(_c.Blueprint.Peinture)); if (!GardeToile) { if (_fichierTeinte != null) _teinteAGarder = _toile.Octets(); _toile = null; } }
        if (_cle != null) _peaux[_cle] = new Peau(Mesh.Mesh, Mesh.Skin, Surfaces.ToArray(), Welded, _c.SkinMaterial, _teinte, _enduit, corne, Relief);
    }

    void Montre(Mesh mesh, Skin os)
    {
        _skeleton = new Skeleton3D { Name = "Squelette" };
        var skin = os ?? new Skin();
        for (int i = 0; i < _bones.Count; i++)
        {
            _skeleton.AddBone($"os{i}_{_bones[i].Node?.Name ?? (i < Spine ? "dos" : "cou")}");
            if (os == null) skin.AddBind(i, Transform3D.Identity);
        }
        // Un os ne sait que tourner et changer d'échelle : une aile qui s'étire en biais passe par un os parent, son tendeur.
        for (int i = 0; i < _bones.Count; i++)
        {
            if (!_bones[i].Tendu) continue;
            _bones[i].Tendeur = _skeleton.AddBone($"tendeur{i}");
            _skeleton.SetBoneParent(i, _bones[i].Tendeur);
        }
        _c.AddChild(_skeleton);
        Mesh = new MeshInstance3D { Name = "Peau", Mesh = mesh, Skin = skin, ExtraCullMargin = 1.5f };
        _skeleton.AddChild(Mesh);
        Mesh.Skeleton = new NodePath("..");
    }

    /// <summary>
    /// Plante les mèches, plumes et écailles : chacune, d'un seul bloc, suit la peau à l'endroit de sa racine. Elle ne se
    /// tord donc pas quand le membre plie : elle glisse sur sa voisine. L'alpha du modèle va de 0 (racine) à 1 (pointe).
    /// Une plaque de cuirasse (alpha 0,95 partout) pave la peau : chacun de ses coins suit la peau, elle s'étire avec elle.
    /// </summary>
    void Plant(List<Part> tufts, SkinWelder.Result weld, float[] mix, List<(string key, Group g)> owners)
    {
        int nb = _bones.Count; float gonflee = Mathf.Clamp((_c.Blueprint.ScaleOf(Slots.Queue) / Mathf.Max(0.1f, _c.Blueprint.ScaleOf(Slots.Corps)) - 1.1f) / 0.5f, 0, 1);
        var skin = weld == null ? null : Enumerable.Range(0, weld.P.Count).GroupBy(v => owners[weld.Own[v]].key).ToDictionary(g => g.Key, g => g.ToArray());
        var tronc = skin == null ? null : new[] { Slots.Corps, Slots.Cou, Slots.Tete }.Where(skin.ContainsKey).SelectMany(k => skin[k]).ToArray();
        // Os le plus lourd de chaque point : il dit quel membre mène la peau à cet endroit.
        var chef = weld == null ? null : Enumerable.Range(0, weld.P.Count).Select(v => { int m = 0; for (int k = 1; k < nb; k++) if (mix[v * nb + k] > mix[v * nb + m]) m = k; return _bones[m].Node is { } n ? GroupOf(n) : null; }).ToArray();
        Parallel.ForEach(tufts, part =>
        {
            var bits = Pieces(part.P);
            // Une mèche de patte ou de queue ne se plante pas sur la peau que mène un autre membre : elle s'en irait avec lui.
            bool membre = part.Key.StartsWith(Slots.Queue) || Slots.IsLeg(part.Key.EndsWith("_R") ? part.Key[..^2] : part.Key);
            bool Libre(int v) => !membre || chef[v] is not { } g || Porte(g, part.G) || Porte(part.G, g);
            // Plumage d'un oiseau : chaque point d'une plume suit la peau qu'elle couvre, donc rien ne se hérisse quand le tronc se couche en vol.
            bool couche = part.Kind == SoftNormals.Matter.Poil && _plumage.Contains(part.Key) && skin != null;
            var souples = bits.Select(b => couche || b.All(t => part.C[3 * t].A > 0.9f && part.C[3 * t + 1].A > 0.9f && part.C[3 * t + 2].A > 0.9f)).ToArray();
            int rang = bits.Count;
            part.Mix = new float[(bits.Count + bits.Where((_, b) => souples[b]).Sum(b => 3 * b.Length)) * nb]; part.Vert = new int[part.P.Length];
            var m = _tmp ??= new Mix();
            for (int b = 0; b < bits.Count; b++)
            {
                if (souples[b])
                {
                    var vus = new Dictionary<Vector3, int>(); int[] pres = couche ? tronc : skin != null && skin.TryGetValue(part.Key, out var peau) ? peau : null; if (membre) pres = pres?.Where(Libre).ToArray();
                    foreach (int t in bits[b]) for (int j = 0; j < 3; j++)
                    {
                        var p = part.P[3 * t + j];
                        if (!vus.TryGetValue(p, out int r)) { vus[p] = r = rang++; Epouse(p, pres, weld, mix, part, r, nb, m); }
                        part.Vert[3 * t + j] = r;
                    }
                    continue;
                }
                var root = Vector3.Zero; float w = 0;
                foreach (int t in bits[b]) for (int j = 0; j < 3; j++)
                {
                    int o = 3 * t + j;
                    part.Vert[o] = b;
                    float k = Mathf.Max(0.001f, 0.12f - part.C[o].A);
                    root += part.P[o] * k; w += k;
                }
                root /= w;
                int near = -1; float best = 0.05f * 0.05f;
                if (skin != null && skin.TryGetValue(part.Key, out var vs))
                    foreach (int v in vs) if (Libre(v)) { float d = weld.P[v].DistanceSquaredTo(root); if (d < best) { best = d; near = v; } }
                // Racine noyée dans la pièce voisine (haut de cuisse sous la croupe) : la soudure a mangé sa peau. Elle suit alors
                // la peau qui l'a recouverte ; sinon elle partirait avec la patte seule et flotterait derrière la bête en vol.
                if (near < 0 && weld != null)
                {
                    best = 0.14f * 0.14f;
                    for (int v = 0; v < weld.P.Count; v++) if (Libre(v)) { float d = weld.P[v].DistanceSquaredTo(root); if (d < best) { best = d; near = v; } }
                }
                if (near >= 0) Array.Copy(mix, near * nb, part.Mix, b * nb, nb);
                else { Weigh(part.G, root, m); for (int k = 0; k < m.N; k++) part.Mix[b * nb + m.I[k]] = m.W[k]; }
                // Queue gonflée : sa première mèche, longue comme la croupe, naît sur le tronc. Elle suit la queue au lieu de pendre derrière.
                if (gonflee <= 0 || part.Key != Slots.Queue) continue;
                m.Clear(); part.G.Base(root, gonflee, m); for (int k = 0; k < nb; k++) part.Mix[b * nb + k] *= 1f - gonflee; for (int k = 0; k < m.N; k++) part.Mix[b * nb + m.I[k]] += m.W[k];
            }
        });
    }

    /// <summary>Poids des os d'un point posé sur la peau : moyenne des quatre sommets de peau les plus proches.</summary>
    void Epouse(Vector3 p, int[] peau, SkinWelder.Result weld, float[] mix, Part part, int rang, int nb, Mix m)
    {
        if (peau == null || peau.Length < 4) { Weigh(part.G, p, m); for (int k = 0; k < m.N; k++) part.Mix[rang * nb + m.I[k]] = m.W[k]; return; }
        Span<int> v = stackalloc int[4]; Span<float> d = stackalloc float[4]; d.Fill(float.MaxValue);
        foreach (int i in peau)
        {
            float e = weld.P[i].DistanceSquaredTo(p); if (e >= d[3]) continue;
            int k = 3; for (; k > 0 && d[k - 1] > e; k--) { d[k] = d[k - 1]; v[k] = v[k - 1]; }
            d[k] = e; v[k] = i;
        }
        float s = 0; for (int k = 0; k < 4; k++) s += 1f / (d[k] + 1e-5f);
        for (int k = 0; k < 4; k++) { float w = 1f / (d[k] + 1e-5f) / s; for (int o = 0; o < nb; o++) part.Mix[rang * nb + o] += w * mix[v[k] * nb + o]; }
    }

    /// <summary>Vrai si toutes les pièces ont pu être soudées en une seule surface.</summary>
    public bool Welded { get; private set; }

    static bool IsFoot(string key) => Slots.IsFoot(key.EndsWith("_R") ? key[..^2] : key);

    /// <summary>Rayon du congé entre deux pièces : la moitié de l'épaisseur de la plus fine.</summary>
    float Fillet(Group a, Group b)
    {
        var j = a.Up != null && a.Up.Parent == b ? a.Up : b.Up != null && b.Up.Parent == a ? b.Up : null;
        return j == null ? (a == b ? 0.03f : 0.025f) : j.Soft;
    }

    /// <summary>Poids des os par sommet soudé, lissés le long de la surface près des jonctions.</summary>
    float[] WeldWeights(SkinWelder.Result r, List<(string key, Group g)> owners)
    {
        int nb = _bones.Count, nv = r.P.Count;
        var w = new float[nv * nb];
        Parallel.For(0, nv, i =>
        {
            var mix = _tmp ??= new Mix();
            Weigh(owners[r.Own[i]].g, r.P[i], mix);
            for (int k = 0; k < mix.N; k++) w[i * nb + mix.I[k]] = mix.W[k];
        });
        for (int it = 0; it < 4; it++)
        {
            var src = (float[])w.Clone();
            Parallel.For(0, nv, i =>
            {
                var near = r.Neighbours.Of(i);
                if (near.Length == 0) return;
                float s = r.D[i] < 1.4f ? 0.6f : 0.3f;
                for (int b = 0; b < nb; b++)
                {
                    float m = 0; foreach (int o in near) m += src[o * nb + b];
                    w[i * nb + b] = Mathf.Lerp(src[i * nb + b], m / near.Length, s);
                }
            });
        }
        return w;
    }

    void Compute(Part p)
    {
        int n = p.P.Length, nb = _bones.Count;
        p.N ??= SoftNormals.Of(p.P, SoftNormals.SoftOf(p.Kind));
        if (p.P2 != null) p.N2 = SoftNormals.Of(p.P2, SoftNormals.SoftOf(p.Kind));
        p.OB = new int[n * 4]; p.OW = new float[n * 4]; p.OP = new float[n * 4]; p.OF = new float[n * 4];
        var mix = _tmp ??= new Mix();
        var w = new float[nb];
        for (int o = 0; o < n; o++)
        {
            int t = o / 3 * 3;
            var face = (p.P[t + 2] - p.P[t]).Cross(p.P[t + 1] - p.P[t]).Normalized();
            p.OP[4 * o] = p.P[o].X; p.OP[4 * o + 1] = p.P[o].Y; p.OP[4 * o + 2] = p.P[o].Z;
            p.OF[4 * o] = face.X; p.OF[4 * o + 1] = face.Y; p.OF[4 * o + 2] = face.Z; p.OF[4 * o + 3] = Mathf.Max(1f, (float)p.Kind);
            Array.Clear(w);
            if (p.Mix != null) Array.Copy(p.Mix, p.Vert[o] * nb, w, 0, nb);
            else { Weigh(p.G, p.P[o], mix); for (int k = 0; k < mix.N; k++) w[mix.I[k]] = mix.W[k]; }
            // Quatre os au plus par sommet, les plus lourds.
            float sum = 0;
            for (int k = 0; k < 4; k++)
            {
                int best = 0;
                for (int q = 1; q < nb; q++) if (w[q] > w[best]) best = q;
                if (w[best] <= 0) break;
                p.OB[4 * o + k] = best; p.OW[4 * o + k] = w[best]; sum += w[best]; w[best] = 0;
            }
            for (int k = 0; k < 4; k++) p.OW[4 * o + k] /= sum;
        }
        if (p.Aile >= 0) Partage(p);
    }

    Transform3D[] _replis;   // mouvement de chaque os, aile repliée ; nul sans aile de peau

    /// <summary>
    /// Voile partagée entre le corps, le bras et la main : la forme repliée est donnée comme si un seul os la portait. On écrit la place, et la
    /// normale, que ses os mèneront ensemble au même point.
    /// </summary>
    void Partage(Part p)
    {
        var seul = _replis[p.Aile];
        for (int o = 0; o < p.P.Length; o++)
        {
            if (p.OW[4 * o] > 0.999f && p.OB[4 * o] == p.Aile) continue;
            Vector3 x = Vector3.Zero, y = Vector3.Zero, z = Vector3.Zero, d = Vector3.Zero;
            for (int k = 0; k < 4; k++) { float w = p.OW[4 * o + k]; if (w <= 0) continue; var t = _replis[p.OB[4 * o + k]]; x += w * t.Basis.X; y += w * t.Basis.Y; z += w * t.Basis.Z; d += w * t.Origin; }
            var m = new Basis(x, y, z); if (Mathf.Abs(m.Determinant()) < 0.02f) continue;   // os presque opposés : aucune place n'y mène
            m = m.Inverse(); p.P2[o] = m * (seul * p.P2[o] - d); p.N2[o] = (m * (seul.Basis * p.N2[o])).Normalized();
        }
    }

    // ------------------------------------------------------------------ pose

    static Transform3D About(Vector3 at, Basis r) => new(r, at - r * at);

    /// <summary>Élan du vol (0 à 1) : le tronc d'un oiseau s'allonge dans son axe et s'affine.</summary>
    public float Elan;

    /// <summary>Onde de reptation : phase (radians) et course (m). Le tronc se tasse et s'étire de proche en proche, les anneaux qu'il porte coulissent.</summary>
    public float Onde, Reptation;

    /// <summary>
    /// Courbe le dos : angles (tangage, lacet, roulis) entre le bassin et les épaules, répartis de part et d'autre
    /// du milieu du corps. « breath » gonfle la cage thoracique (0 = vide, 1 = pleine). Déplace les ancres.
    /// </summary>
    public void BendSpine(Vector3 bend, float breath)
    {
        if (_bodyNode == null) return;
        // Os 1 et 2 autour du milieu ; bassin et épaules au bout de la chaîne.
        var step = Basis.FromEuler(bend / (Spine - 1), EulerOrder.Yxz);
        var half = Basis.FromEuler(bend / (2 * (Spine - 1)), EulerOrder.Yxz);
        _spine[1] = About(_spineJoint[1], half.Inverse());
        _spine[2] = About(_spineJoint[1], half);
        _spine[0] = _spine[1] * About(_spineJoint[0], step.Inverse());
        _spine[3] = _spine[2] * About(_spineJoint[2], step);
        if (Reptation > 0.0005f)
        {
            var file = (_front - _hind).Normalized() * Reptation;
            for (int i = 0; i < Spine; i++) _spine[i] = new Transform3D(Basis.Identity, file * Mathf.Sin(Onde + 1.45f * i)) * _spine[i];
        }
        var etire = Transform3D.Identity;
        if (Elan > 0.01f)
        {
            var a = (_front - _hind).Normalized(); float q = 1f - 0.11f * Elan, k = 1f + 0.13f * Elan - q;
            etire = About(_spineJoint[1], new Basis(Vector3.Right * q + a * (k * a.X), Vector3.Up * q + a * (k * a.Y), Vector3.Back * q + a * (k * a.Z)));
        }
        foreach (var (node, bind, s) in _bodyAnchors)
        {
            float u = Mathf.Clamp(s, 0, 1) * (Spine - 1); int i = Mathf.Min((int)u, Spine - 2);
            var t = _spine[i].InterpolateWith(_spine[i + 1], u - i);
            node.Transform = _bodyBindInv * new Transform3D(t.Basis * bind.Basis, t * (etire * bind.Origin));   // les pièces portées suivent sans s'étirer
        }
        float b = 0.034f * breath;
        var puff = Transform3D.Identity.Translated(-_chest).Scaled(new Vector3(1 + b, 1 + b * 0.55f, 1)).Translated(_chest);
        _spine[2] *= puff;
        _spine[1] *= Transform3D.Identity.InterpolateWith(puff, 0.6f);
        if (Elan > 0.01f) for (int i = 0; i < Spine; i++) _spine[i] *= etire;
    }

    /// <summary>Cou en S, qui se déplie ; nul pour un cou ordinaire.</summary>
    public SCou Sinueux { get; }

    /// <summary>Courbe le cou en plus de la rotation de sa base : angles entre la base et la tête.</summary>
    public void BendNeck(Vector3 bend)
    {
        if (_neckNode == null || Mesh == null) return;
        var step = Basis.FromEuler(bend / (NeckBones - 1), EulerOrder.Yxz);
        if (Sinueux != null) Sinueux.Pose(_neck, step); else for (int i = 1; i < NeckBones; i++) _neck[i] = _neck[i - 1] * About(_neckJoint[i - 1], step);
        _headAnchor.Transform = PartValidator.RelativeTransform((Node3D)_headAnchor.GetParent(), _neckNode).AffineInverse()
            * _neckBind.AffineInverse() * _neck[NeckBones - 1] * _headAnchorBind;
    }

    /// <summary>Applique la pose des pièces au squelette. À appeler après la cinématique inverse.</summary>
    public void Commit()
    {
        if (_bodyNode == null) return;
        var body = Rel(_bodyNode) * _bodyBindInv;
        for (int i = 0; i < Spine; i++) _bones[i].Now = body * _spine[i];
        int first = Spine;
        if (_neckNode != null)
        {
            var neck = Rel(_neckNode) * _neckBind.AffineInverse();
            for (int i = 0; i < NeckBones; i++) _bones[first + i].Now = neck * _neck[i];
            first += NeckBones;
        }
        // Les segments d'abord, puis les détails, qui suivent la peau de leur hôte.
        for (int i = first; i < _bones.Count; i++) _bones[i].Now = Rel(_bones[i].Node) * _bones[i].BindInv;
        if (Mesh == null) { PoseSouples(); return; }
        foreach (var r in _riders)
        {
            Vector3 x = Vector3.Zero, y = Vector3.Zero, z = Vector3.Zero, p = Vector3.Zero;
            foreach (var (b, w) in r.Mix)
            {
                var t = _bones[b].Now;
                x += t.Basis.X * w; y += t.Basis.Y * w; z += t.Basis.Z * w; p += t.Origin * w;
            }
            var blend = new Basis(x, y, z);
            var at = blend * r.Bind.Origin + p;
            var rot = blend.Orthonormalized();
            r.Node.Transform = Rel(r.Host).AffineInverse() * new Transform3D(rot * r.Bind.Basis, at);
        }
        if (_riders.Count > 0)
            for (int i = first; i < _bones.Count; i++) _bones[i].Now = Rel(_bones[i].Node) * _bones[i].BindInv;
        Ballotte();
        for (int i = 0; i < _bones.Count; i++)
        {
            var b = _bones[i];
            if (b.Tendeur < 0) { _skeleton.SetBonePose(i, b.Now); continue; }
            var axes = Etirement(b.Now.Basis);
            _skeleton.SetBonePose(b.Tendeur, new Transform3D(b.Now.Basis * axes, b.Now.Origin));
            _skeleton.SetBonePose(i, new Transform3D(axes.Transposed(), Vector3.Zero));
        }
    }

    /// <summary>Axes d'étirement d'une transformation (vecteurs propres de MᵀM, par rotations de Jacobi) : M · axes n'a plus de cisaillement.</summary>
    static Basis Etirement(Basis m)
    {
        var v = Basis.Identity;
        for (int tour = 0; tour < 5; tour++)
            for (int p = 0; p < 2; p++) for (int q = p + 1; q < 3; q++)
            {
                var a = m * v;
                float pq = a[p].Dot(a[q]), pp = a[p].LengthSquared(), qq = a[q].LengthSquared();
                if (Mathf.Abs(pq) < 1e-7f * (pp + qq)) continue;
                float ang = 0.5f * Mathf.Atan2(2f * pq, pp - qq), c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                var vp = v[p]; var vq = v[q];
                v[p] = vp * c + vq * s; v[q] = vq * c - vp * s;
            }
        return v;
    }

    /// <summary>Place actuelle, dans l'espace créature, d'un point de la peau du corps donné au repos.</summary>
    public Vector3 OnBody(Vector3 bind)
    {
        if (_bodyNode == null) return bind;
        float u = Mathf.Clamp(_c.Spine.Fraction(_bodyBindInv * bind), 0, 1) * (Spine - 1); int i = Mathf.Min((int)u, Spine - 2);
        var body = Rel(_bodyNode) * _bodyBindInv;
        return body * ((_spine[i] * bind).Lerp(_spine[i + 1] * bind, u - i));
    }
}
