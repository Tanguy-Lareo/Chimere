using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Construit une créature à partir d'un blueprint (spec §3 et §4).</summary>
public static partial class CreatureAssembler
{
    static Shader _skinShader;
    static StandardMaterial3D _hardMaterial;
    // L'ordre suit les numéros de motif du shader de peau.
    static readonly string[] Patterns = { "cuir", "crocodile", "chimpanze", "cheval", "dromadaire" };
    static readonly string[] SkinOrder = { "naturelle", "cheval", "dromadaire", "chimpanze", "crocodile", "cuir" };
    public static IReadOnlyList<string> SkinNames => SkinOrder;

    public static string SkinLabel(string skin) => NormalizeSkin(skin) switch
    {
        "naturelle" => "Robe d'origine", "cuir" => "Cuir", "crocodile" => "Crocodile", "chimpanze" => "Chimpanzé", "cheval" => "Cheval",
        "dromadaire" => "Dromadaire", _ => skin,
    };

    /// <summary>Accepte les anciens noms de motif et les noms d'animaux.</summary>
    public static string NormalizeSkin(string skin) => skin switch
    {
        "ecailles" => "crocodile", "pelage" => "chimpanze", "poney" => "cheval",
        "cheval" or "dromadaire" or "chimpanze" or "crocodile" or "naturelle" => skin,
        _ => "cuir",
    };

    /// <summary>Peau d'un animal pur : tous portent maintenant leurs propres couleurs, d'après les artworks.</summary>
    public static string SkinOfAnimal(string animal) => "naturelle";

    /// <summary>Teinte naturelle d'une peau (teinte, saturation, valeur).</summary>
    public static (float h, float s, float v) SkinTint(string skin) => NormalizeSkin(skin) switch
    {
        "cheval" => (0.058f, 0.50f, 0.33f),        // bai sombre
        "dromadaire" => (0.092f, 0.40f, 0.52f),    // sable terne
        "chimpanze" => (0.05f, 0.26f, 0.22f),      // brun-noir
        "crocodile" => (0.215f, 0.36f, 0.29f),      // vert de vase
        "naturelle" => (0.075f, 0.20f, 0.42f),      // ne teinte que les pièces sans robe d'origine
        _ => (0.09f, 0.22f, 0.36f),
    };

    /// <param name="animated">false : créature figée en posture de repos (vignettes, tests).</param>
    /// <param name="fuse">false : raccords non fondus, pour un aperçu rapide pendant un réglage à la souris.</param>
    public static Creature Build(CreatureBlueprint bp, bool animated = true, bool fuse = true, string peau = null, bool differe = false, bool atelier = false)
    {
        var c = Ebauche(bp); foreach (var _ in BuildParPas(c, fuse, peau, differe, atelier)) { }
        return c.Living.ACalculer || differe && peau != null ? c : Acheve(c, animated);
    }

    /// <summary>Créature encore sans pièces, à donner à « BuildParPas ».</summary>
    public static Creature Ebauche(CreatureBlueprint bp) => new() { Name = "Creature", Blueprint = bp, Stats = CreatureStats.Compute(bp), SkinMaterial = MakeSkin(bp) };

    /// <summary>L'assemblage des pièces, en morceaux qu'on peut étaler sur plusieurs images ; chacun dit son nom.</summary>
    public static IEnumerable<string> BuildParPas(Creature c, bool fuse = true, string peau = null, bool differe = false, bool atelier = false)
    {
        var bp = c.Blueprint;
        c.BodyPivot = new Node3D { Name = "BodyPivot" };
        c.AddChild(c.BodyPivot);

        var bodyDef = bp.Def(Slots.Corps);
        if (bodyDef?.Model != null)
        {
            var body = Instantiate(bodyDef, bp.ScaleOf(Slots.Corps), c);
            body.Name = "corps";
            c.BodyPivot.AddChild(body);
            c.Parts[Slots.Corps] = body;
            OuvreMilieu(bodyDef, body);
            AffineTronc(bp, body);
            BendBody(c, bp, body);
            yield return "tronc";
            AttachChildren(c, bp, body); yield return "membres";
            Rangs(c, bp);
            MatchLimbs(c, bp);
            // Pattes trop courtes attachées plus bas : celle du milieu se règle de nouveau sur elles.
            if (ProceduralWalker.AttacheBas(c)) AccordeMilieu(c, bp, c.Legs.FirstOrDefault(l => l.Front), c.Legs.FirstOrDefault(l => l.Hind));
            ProceduralWalker.SortLeCou(c); Hisse(c, bp);
            AffineMilieu(c, bp);
            Raccorde(c, body);
            SortNageoires(c, bp, body);
            Voile(c, bp, body); yield return "accords";
        }
        c.Anchors.Insert(0, new AnchorInfo { Slot = Slots.Corps, Node = c.BodyPivot, Occupied = bodyDef != null });

        RememberRest(c);
        PlaceDetails(c, bp); yield return "détails";
        Eveille(c);
        Ailes.Plie(c, peau);
        Degage(c, bp);
        ProceduralWalker.Ecarquille(c); yield return "réglages";
        // Aperçu pendant un geste : les pièces telles quelles, sans soudure ni peau continue.
        if (!fuse) SoftNormals.Apply(c.Parts.Values.SelectMany(SeamFuser.OwnMeshes).Distinct().ToList());
        if (peau != null && !bp.Peinture.Vide) peau += "/" + bp.Peinture.Empreinte;   // même corps, autre peinture : autre peau
        c.Living = new LivingSkin(c, fuse, fuse ? peau : null, differe, atelier);
        if (!fuse) Apercu.Peins(c, c.Living.BackLength);
        yield return "squelette";
    }

    /// <summary>Fin d'un assemblage différé, une fois la peau calculée (« Living.Calcule ») : peau, marche, mesures.</summary>
    public static Creature Acheve(Creature c, bool animated = true, bool separe = true)
    {
        foreach (var _ in AcheveParPas(c, animated)) { }
        if (separe) c.Living.Separe();
        return c;
    }

    /// <summary>La même fin, en morceaux qu'on peut étaler sur plusieurs images ; chacun dit son nom. La reprise de la peau (« Separe ») n'en est pas.</summary>
    public static IEnumerable<string> AcheveParPas(Creature c, bool animated = true)
    {
        if (c.Living.ACalculer) { c.Living.Finit(); yield return "peau"; }
        c.Walker = new ProceduralWalker { Name = "Walker", Animated = animated };
        c.AddChild(c.Walker);
        foreach (var pas in c.Walker.SetupParPas(c)) yield return pas;
        yield return "marche";
        Measure(c); yield return "mesures";
    }

    /// <summary>
    /// Accorde des pattes d'espèces différentes : les longues raccourcissent un peu, les courtes grandissent
    /// d'autant, pour que l'animal tienne d'aplomb au lieu de piquer du nez ou de s'asseoir. L'écart n'est
    /// rattrapé qu'en partie : la silhouette reste celle du mélange. Le calcul part des tailles d'origine,
    /// l'échelle choisie par le joueur garde donc tout son effet. Un animal pur n'est pas touché.
    /// </summary>
    static void MatchLimbs(Creature c, CreatureBlueprint bp)
    {
        var f = c.Legs.FirstOrDefault(l => l.Front); var h = c.Legs.FirstOrDefault(l => l.Hind);
        if (c.Legs.Any(l => l.Souple)) { Assouplis(c, f, h); AccordeMilieu(c, bp, f, h); return; }
        if (f == null || h == null || bp.Def(Slots.Membres[f.Rang]).Animal == bp.Def(Slots.Membres[h.Rang]).Animal) { AccordeMilieu(c, bp, f, h); return; }
        float Hip(LegRig l) => (PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position).Y;
        float Drop(LegRig l) => Mathf.Max(0.05f, -(l.Knee + l.Ankle + l.TipOffset).Y);
        float need = Mathf.Max(0.05f, Drop(h) + Mathf.Clamp(Hip(f) - Hip(h), -0.15f, 0.15f));
        float k = Mathf.Clamp(Mathf.Pow(Drop(f) / need, 0.32f), 0.7f, 1.43f);
        foreach (var l in c.Legs) if (!l.Mediane) l.Root.Basis = l.Root.Basis.Scaled(Vector3.One * (l.Front ? 1f / k : k));
        AccordeMilieu(c, bp, f, h);
    }

    /// <summary>Des bras souples portent le tronc à la hauteur que demande l'autre paire de pattes ; seuls, ils le tiennent bas.</summary>
    static void Assouplis(Creature c, LegRig f, LegRig h)
    {
        Transform3D Rel(LegRig l) => PartValidator.RelativeTransform(l.Root, c.BodyPivot);
        var ferme = f is { Souple: false } ? f : h is { Souple: false } ? h : null;
        foreach (var l in c.Legs.Where(l => l.Souple))
        {
            float s = Mathf.Abs(Rel(l).Basis.Scale.Y), haut = 0.23f * l.Bras.Max(b => b.Pas.Sum(p => p.Length())); bool raide = l.Raide;
            if (raide) haut = l.Bras.Average(b => -b.Pas.Sum(p => p.Y));   // des pattes raides se tiennent comme elles sont modelées
            // Corps long porté par ses seuls bras : plus haut, pour garder de la marge dans les côtes.
            if (!raide && ferme == null && f != null && h != null) haut = Mathf.Max(haut, Mathf.Min(1.6f * haut, 0.62f * Mathf.Abs(Rel(f).Origin.Z - Rel(h).Origin.Z) / s));
            if (ferme != null)
            {
                var r = Rel(ferme);
                float sol = (r * ferme.Upper.Position).Y - Mathf.Max(0.05f, -(ferme.Knee + ferme.Ankle + ferme.TipOffset).Y) * Mathf.Abs(r.Basis.Scale.Y);
                float epaule = ((Rel(l) * l.Upper.Position).Y - sol) / s, plus = Mathf.Clamp(Mathf.Snapped((raide ? 0.85f : 0.23f * 2.4f) * epaule / haut, 0.05f), 1f, 2.4f);
                if (plus > 1f) { foreach (var b in l.Bras) Etire(c.Blueprint.Def(Slots.Membres[l.Rang]).Id, b, plus); haut *= plus; }
                haut = raide ? Mathf.Clamp(epaule, 0.5f * haut, 1.25f * haut) : Mathf.Clamp(epaule, 0.6f * haut, 3.1f * haut);
            }
            // Genou imaginaire bien plié : un bras a de la réserve, le corps passe marches et côtes sans décoller ses appuis.
            float vers = l.Front ? 1f : -1f, pli = 0.65f * haut * vers;
            l.Lower.Position = l.Knee = new Vector3(0, -0.5f * haut, pli); l.Foot.Position = l.Ankle = new Vector3(0, -0.5f * haut, 0.12f * vers - pli); l.BendSign = vers;
        }
    }

    /// <summary>
    /// Allonge un bras souple sans l'épaissir, pour qu'une épaule haute lui laisse de quoi s'étaler au sol. Les petits volumes posés
    /// sur lui (ventouses) s'espacent et grossissent un peu, sans se déformer.
    /// </summary>
    static void Etire(string id, Tentacule t, float k)
    {
        var j = new Vector3[t.Os.Length]; for (int i = 1; i < j.Length; i++) j[i] = j[i - 1] + t.Pas[i - 1];
        j = j.Select(p => p + t.Os[0].Position - t.Chair.Position).ToArray();
        for (int i = 0; i < t.N; i++) t.Os[i + 1].Position = t.Pas[i] *= k;
        t.Allonge *= k;
        var key = (id, $"bras {k:0.00}", (int)t.Chair.Name.ToString()[^1]);
        if (!_fitted.TryGetValue(key, out var mesh))
        {
            Vector3 Axe(Vector3 v)
            {
                float mieux = float.MaxValue; var r = j[0];
                for (int i = 0; i + 1 < j.Length; i++) { var d = j[i + 1] - j[i]; var p = j[i] + d * Mathf.Clamp((v - j[i]).Dot(d) / d.LengthSquared(), 0, 1); if (v.DistanceSquaredTo(p) < mieux) { mieux = v.DistanceSquaredTo(p); r = p; } }
                return (r - j[0]) * (k - 1);
            }
            // Volumes séparés du maillage, reconnus à leurs sommets communs. (« GetFaces » arrondit les sommets : on lit les tableaux.)
            var f = Enumerable.Range(0, t.Chair.Mesh.GetSurfaceCount()).SelectMany(n =>
            {
                var a = t.Chair.Mesh.SurfaceGetArrays(n); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var x = a[(int)Mesh.ArrayType.Index];
                return x.VariantType == Variant.Type.Nil ? v : x.AsInt32Array().Select(i => v[i]).ToArray();
            }).ToArray();
            var chef = new Dictionary<Vector3I, Vector3I>(); Vector3I Cle(Vector3 v) => (Vector3I)(v * 20000f).Round();
            Vector3I Chef(Vector3I a) { while (chef.TryGetValue(a, out var b) && b != a) a = chef[a] = chef.GetValueOrDefault(b, b); return a; }
            foreach (var v in f) chef[Cle(v)] = Cle(v);
            for (int i = 0; i + 2 < f.Length; i += 3) { var a = Chef(Cle(f[i])); chef[Chef(Cle(f[i + 1]))] = a; chef[Chef(Cle(f[i + 2]))] = a; }
            var bouts = new Dictionary<Vector3I, (Vector3 S, int N)>();
            foreach (var v in f) { var a = Chef(Cle(v)); var (s, n) = bouts.GetValueOrDefault(a); bouts[a] = (s + v, n + 1); }
            int gros = bouts.Values.Max(b => b.N); var pousse = bouts.Where(b => b.Value.N < gros).ToDictionary(b => b.Key, b => b.Value.S / b.Value.N); float gonfle = Mathf.Pow(k, 0.5f);
            _fitted[key] = mesh = SoftNormals.Nomme(SpineCurve.Warp(t.Chair.Mesh, v => pousse.TryGetValue(Chef(Cle(v)), out var o) ? o + Axe(o) + (v - o) * gonfle : v + Axe(v)), $"{key}");
        }
        t.Chair.Mesh = mesh;
    }

    static readonly System.Collections.Generic.Dictionary<string, float> _sections = new();

    /// <summary>Section d'une pièce d'origine (« lion_cou ») : moyenne de sa largeur et de sa hauteur ; 0 si l'animal n'en a pas.</summary>
    static readonly System.Collections.Generic.Dictionary<string, float> _profondeurs = new();

    /// <summary>Longueur d'une pièce d'origine, d'avant en arrière.</summary>
    static float Profondeur(string id)
    {
        lock (_sections) if (_profondeurs.TryGetValue(id, out float v)) return v;
        float r = 0; if (PartRegistry.Get(id)?.Model?.Instantiate<Node3D>() is { } n) { foreach (var m in SeamFuser.OwnMeshes(n)) r = Mathf.Max(r, m.GetAabb().Size.Z); n.Free(); }
        lock (_sections) return _profondeurs[id] = r;
    }

    static float Section(string id)
    {
        lock (_sections) if (_sections.TryGetValue(id, out float v)) return v;
        float r = 0; if (PartRegistry.Get(id)?.Model?.Instantiate<Node3D>() is { } n)
        {
            foreach (var m in SeamFuser.OwnMeshes(n)) { var t = m.GetAabb().Size; r = Mathf.Max(r, Mathf.Sqrt(t.X * t.Y)); }
            // Un cou en S compte pour son tube, pas pour la boîte de sa courbe.
            if (SCou.Ligne(n) is { } l && SeamFuser.OwnMeshes(n).SelectMany(m => m.Mesh.GetFaces()).Select(p => SCou.Ecart(l, p)).OrderBy(d => d).ToList() is { Count: > 0 } e) r = 2f * e[e.Count / 2];
            n.Free();
        }
        lock (_sections) _sections[id] = r; return r;
    }

    /// <summary>
    /// Accorde une pièce étrangère à celle qui la porte, en comparant avec la pièce d'origine : un cou de vautour grossit sur un
    /// lion au lieu de se noyer dans le poitrail, une tête de crocodile rapetisse sur un corbeau. L'écart n'est rattrapé qu'en
    /// partie : la silhouette reste celle du mélange, et l'échelle choisie par le joueur garde tout son effet.
    /// </summary>
    static float Accorde(string slot, PartDef piece, PartDef porteuse)
    {
        if (porteuse == null || piece.Animal == porteuse.Animal) return 1f;
        float a = Section($"{piece.Animal}_{slot}"), b = Section($"{porteuse.Animal}_{slot}");
        if (a < 0.01f || b < 0.01f) return 1f;
        // Une tête ronde vue de face paraît aussi grosse qu'une longue ; de profil elle se perd sur le corps d'un rhinocéros. On lui rend une part du volume.
        float rond = slot == Slots.Tete ? Mathf.Clamp(Mathf.Pow(Profondeur($"{porteuse.Animal}_{slot}") / b / Mathf.Max(0.8f, Profondeur($"{piece.Animal}_{slot}") / a), 0.45f), 1f, 1.35f) : 1f;
        return Mathf.Clamp(Mathf.Sqrt(b / a) * rond, 0.42f, slot == Slots.Tete ? 1.9f : 1.55f);   // une tête d’orque sur un corbeau : deux fois celle du corbeau, pas quatre
    }

    static readonly System.Collections.Generic.Dictionary<string, float> _pendants = new();

    /// <summary>
    /// Distance du dessous d'une tête à sa bouche quand celle-ci pend sous elle (poulpe) ; 0 pour une gueule tournée vers l'avant.
    /// Une telle tête est faite pour coiffer un corps : sur un cou, il faut la redresser (« Coiffe »).
    /// </summary>
    public static float Pendant(PartDef tete)
    {
        if (tete?.Model == null) return 0;
        lock (_pendants) if (_pendants.TryGetValue(tete.Id, out float v)) return v;
        var n = tete.Model.Instantiate<Node3D>(); var b = (n.FindChild("Anchor_bouche", true, false) as Node3D)?.Position ?? Vector3.Zero; n.Free();
        lock (_pendants) return _pendants[tete.Id] = b.Y < -0.12f && Mathf.Abs(b.Z) < -0.15f * b.Y ? -b.Y : 0f;   // poney (0,39) et rhinocéros (0,29) baissent le nez, ils ne pendent pas
    }

    /// <summary>
    /// Pose une tête à bouche pendante au bout d'un cou : la chair qui porte la bouche se replie vers l'avant, en trompe courte, et la
    /// tête bascule pour que son arrière passe au-dessus de la nuque au lieu de s'y noyer. Rend cette bascule.
    /// </summary>
    static Quaternion Coiffe(Creature c, Node3D tete, PartDef def)
    {
        float bas = Pendant(def); if (bas <= 0 || c.Neck == null) return Quaternion.Identity;
        var cou = PartValidator.RelativeTransform(tete.GetParent<Node3D>(), c.BodyPivot).Origin - PartValidator.RelativeTransform(c.Neck, c.BodyPivot).Origin;
        float pente = Mathf.RadToDeg(Mathf.Atan2(cou.Y, Mathf.Max(0.01f, cou.Z))), leve = Mathf.Snapped(Mathf.Clamp(34f - pente, 0f, 30f), 2f), plie = Mathf.DegToRad(58f + leve);
        // Le pli tourne autour du devant de la gorge : la chair des yeux ne bouge pas.
        var gorge = new Vector3(0, 0, 0.5f * bas);
        // Elle se tasse aussi : une gueule courte et massive, pas une trompe.
        Vector3 Replie(Vector3 p)
        {
            if (p.Y >= 0) return p;
            float t = Mathf.SmoothStep(0.05f * bas, 0.7f * bas, -p.Y), gros = 1 + 0.55f * t;
            return gorge + new Basis(Vector3.Right, -plie * t) * (new Vector3(p.X * gros, p.Y * (1 - 0.34f * t), p.Z * gros) - gorge);
        }
        int i = 0;
        foreach (var m in SeamFuser.OwnMeshes(tete).ToList())
        {
            var key = (def.Id, $"coiffe {leve:0}", i++);
            if (!_fitted.TryGetValue(key, out var mesh)) { var xf = PartValidator.RelativeTransform(m, tete); var back = xf.AffineInverse(); _fitted[key] = mesh = SpineCurve.Warp(m.Mesh, v => back * Replie(xf * v)); }
            m.Mesh = mesh;
        }
        if (tete.FindChild("Anchor_bouche", true, false) is Node3D bec) bec.Transform = new Transform3D(new Basis(Vector3.Right, -plie) * bec.Basis, Replie(bec.Position));
        // Une encolure épaisse avalerait la tête : elle s'avance d'autant au bout du cou.
        float large = Section($"{c.Blueprint.Def(Slots.Cou)?.Animal}_{Slots.Cou}") * PartValidator.RelativeTransform(c.Neck, c.BodyPivot).Basis.Scale.Y, s = tete.Scale.Y;
        var parent = PartValidator.RelativeTransform(tete.GetParent<Node3D>(), c.BodyPivot).Basis;
        tete.Position += parent.Inverse() * (new Vector3(0, 0.55f, 0.85f) * Mathf.Clamp(0.5f * large - 0.6f * bas * s, 0f, 0.5f * bas * s));
        return new Quaternion(Vector3.Right, Mathf.DegToRad(leve));
    }

    static readonly System.Collections.Generic.Dictionary<string, bool> _enS = new();

    /// <summary>Vrai pour un cou à vertèbres (flamant).</summary>
    static bool EnS(PartDef cou)
    {
        lock (_enS) if (_enS.TryGetValue(cou.Id, out bool v)) return v;
        var n = cou.Model.Instantiate<Node3D>(); bool r = SCou.Ligne(n) != null; n.Free(); lock (_enS) return _enS[cou.Id] = r;
    }

    /// <summary>De combien le bout d'un cou s'évase (plus de 1) ou s'affine vers la tête qu'il porte ; 1 pour une tête d'origine à sa taille.</summary>
    static float PriseDuCou(PartDef def, PartDef tete, float echelle)
    {
        bool propre = tete?.Animal == def?.Animal; if (def?.Model == null || tete?.Model == null || propre && echelle == 1f) return 1f;
        // Rapport entre la tête posée et celle pour laquelle ce cou a été dessiné, dans l'échelle du cou.
        float taille = Accorde(Slots.Tete, tete, def) * echelle, a = Section($"{def.Animal}_{Slots.Tete}"), b = (Pendant(tete) is > 0 and var bas ? bas : Section($"{tete.Animal}_{Slots.Tete}")) * taille;
        if (a < 0.01f || b < 0.01f) return 1f;
        bool pend = Pendant(tete) > 0; float k = b / a;
        if (!pend && !propre)
        {
            Bord collet = BordDe(def.Id, Slots.Tete), crane = BordDe(tete.Id, null);
            // Un cou ne finit jamais plus gros que l'arrière de la tête : sinon il l'avale (crâne de loup dans l'encolure du crocodile).
            if (collet.Gros > 0.01f && crane.Gros > 0.01f) k = Mathf.Min(k, 0.94f * crane.Gros * taille / collet.Gros);
            // Les largeurs tranchent : une coupe droite grossit un cou dressé, et laisserait une grosse tête posée sur un fil.
            if (collet.Large > 0.01f && crane.Large > 0.01f) { float r = crane.Large * taille / collet.Large; k = Mathf.Clamp(k, 0.85f * r, 1.2f * r); }
        }
        k = Mathf.Clamp(Mathf.Snapped(k, 0.02f), pend ? 0.48f : 0.22f, EnS(def) ? 2.6f : 3.2f);
        return Mathf.Abs(k - 1f) < 0.05f ? 1f : k;
    }

    /// <summary>Une tête bien trop petite pour son cou : la racine du cou, et le bout du tronc avec elle, se resserrent aussi. Sinon l'affinage finit en boule sous la gorge.</summary>
    static float Resserre(CreatureBlueprint bp) => bp.Def(Slots.Cou) is { } cou && Pendant(bp.Def(Slots.Tete)) <= 0 ? Resserre(PriseDuCou(cou, bp.Def(Slots.Tete), bp.ScaleOf(Slots.Tete))) : 1f;
    static float Resserre(float prise) => 1f - 0.34f * Mathf.SmoothStep(0f, 1f, (0.72f - prise) / 0.38f);

    /// <summary>
    /// Effile ou évase un cou vers la tête qu'il porte, étrangère ou changée de taille : sa base garde la mesure du corps, son bout prend peu à
    /// peu la largeur du crâne posé. Sans cela, un bec de toucan disparaît dans l'encolure d'un gorille et une gueule géante flotte sur un
    /// cou de cerf. Un animal d'origine à sa taille n'est pas touché.
    /// </summary>
    static void Effile(Node3D cou, PartDef def, PartDef tete, float echelle)
    {
        if (cou.FindChild("Anchor_tete", true, false) is not Node3D bout) return;
        float k = PriseDuCou(def, tete, echelle); if (k == 1f) return;
        bool pend = Pendant(tete) > 0; var ligne = SCou.Ligne(cou); float taille = Accorde(Slots.Tete, tete, def) * echelle;
        var fin = PartValidator.RelativeTransform(bout, cou).Origin; float l2 = fin.LengthSquared(); if (l2 < 1e-5f) return;
        // Grosse tête : la racine s'élargit un peu aussi, l'encolure monte en cône au lieu de s'ouvrir en trompette. Petite tête : l'affinage
        // part de plus bas, et un cou trapu s'étire pour que la pente reste douce.
        float racine = k > 1f ? Mathf.Min(1.45f, 1f + 0.22f * (k - 1f)) : pend ? 1f : Resserre(k), debut = k > 1f ? 0.15f - 0.35f * Mathf.Min(1f, k - 1f) : 0.15f - 0.35f * Mathf.Clamp((0.7f - k) / 0.3f, 0f, 1f);
        float trapu = Mathf.Clamp(1.6f * BordDe(def.Id, null).Large / Mathf.Sqrt(l2) - 0.6f, 0f, 1f), tire = pend || ligne != null ? 1f : 1f + trapu * Mathf.Clamp(0.9f * (0.7f - k), 0f, 0.35f);
        // Seule la chair suit une grosse tête : les mèches s'écartent avec elle sans grandir autant, sinon une crinière devient une bosse.
        float pied = 1.3f * BordDe(def.Id, null).Large, col = 1.3f * BordDe(def.Id, Slots.Tete).Large;
        float Ecarte(float r, float e, float t) { float chair = Mathf.Lerp(pied, col, Mathf.Clamp(t, 0f, 1f)); return e <= 1f || r <= chair || chair < 0.01f ? e : (chair * e + (r - chair) * Mathf.Pow(e, 0.25f)) / r; }
        // Vers une grosse tête, rien ne dépasse beaucoup du crâne posé : ni toupet derrière la nuque, ni goitre sous la mâchoire.
        var crane = BordDe(tete.Id, null) * taille; var haut = fin.Cross(Vector3.Right).Normalized(); if (haut.Y < 0) haut = -haut;
        float cote = crane.Large, sur = Mathf.Max(crane.Haut, 0.6f * cote), sous = Mathf.Max(crane.Bas, Mathf.Max(0.28f * cote, 0.42f * crane.Haut));
        Vector3 Pousse(Vector3 o, float e, float t)
        {
            float r = o.Length(); if (r < 1e-5f) return o; float long_ = r * Ecarte(r, e, t); if (e <= 1f || cote < 0.01f || pend) return o * (long_ / r);
            float x = o.X / r / cote, y = o.Dot(haut) / r, y2 = y / (y > 0 ? sur : sous), borne = 1.08f / Mathf.Max(1e-3f, Mathf.Sqrt(x * x + y2 * y2));
            // Côté gorge, l'enveloppe se resserre plus tôt : le poitrail clair d'un cerf ferait un bavoir sous une mâchoire plate.
            float tot = y > 0 ? 0f : -0.35f, prise = Mathf.SmoothStep(0.2f + tot, 0.8f + tot, t); if (long_ > borne) long_ = Mathf.Lerp(long_, borne + 0.12f * (long_ - borne), prise);
            // Le bout évasé d'un cou oblique se présente droit à l'arrière du crâne, au lieu de dépasser derrière la nuque et devant la gorge.
            long_ /= 1f + Mathf.Min(1f, k - 1f) * Mathf.Clamp(3f * (t - 1f), 0f, 1.5f);   // au-delà de l’attache, la gorge se referme dans le crâne
            var v = o * (Mathf.Max(long_, t > 1f ? 0f : Mathf.Lerp(r, Mathf.Min(r, 0.85f * borne), Mathf.Min(1f, k - 1f) * prise)) / r); float h = v.Dot(haut);
            return v + (haut.Lerp(Vector3.Up, Mathf.Min(1f, k - 1f) * Mathf.SmoothStep(0.1f, 0.8f, t)).Normalized() - haut) * h;
        }
        int i = 0;
        foreach (var m in SeamFuser.OwnMeshes(cou).ToList())
        {
            var key = (def.Id, $"bout {k:0.00}{pend}{(k > 1f ? tete.Id + taille.ToString("0.00") : "")}", i++);
            if (!_fitted.TryGetValue(key, out var mesh))
            {
                var xf = PartValidator.RelativeTransform(m, cou); var back = xf.AffineInverse();
                _fitted[key] = mesh = SoftNormals.Nomme(SpineCurve.Warp(m.Mesh, v =>
                {
                    var p = xf * v; float t = p.Dot(fin) / l2; var axe = fin * t;
                    if (ligne != null) { float q = SCou.Rang(ligne, p); axe = SCou.Point(ligne, q); return back * (axe + (p - axe) * Mathf.Lerp(1f, k, Mathf.SmoothStep(k > 1f ? 0f : 0.35f, 1f, q / (ligne.Length - 1f)))); }
                    // Ce qui dépasse l'ancre était fait pour se perdre dans une grosse tête : une petite s'y noierait.
                    var pose = t > 1f ? fin * (tire + (t - 1f) * (k < 1f ? k * k * 0.5f : 1f / (k * k))) : t > 0f ? axe * tire : axe;
                    return back * (pose + Pousse(p - axe, Mathf.Lerp(racine, k, pend ? Mathf.SmoothStep(-0.2f, 1f, t) : Mathf.SmoothStep(debut, 0.95f, t)), t));
                }), $"{key}");
            }
            m.Mesh = mesh;
        }
        if (tire > 1f) bout.Position += PartValidator.RelativeTransform(bout.GetParent<Node3D>(), cou).Basis.Inverse() * (fin * (tire - 1f));
    }

    static readonly System.Collections.Generic.Dictionary<string, (float recul, float chute)> _nuques = new();

    /// <summary>Ce qu'une tête a derrière son attache, et de combien sa gueule tombe sous l'horizon (radians).</summary>
    static (float recul, float chute) Nuque(PartDef tete)
    {
        lock (_nuques) if (_nuques.TryGetValue(tete.Id, out var v)) return v;
        var n = tete.Model.Instantiate<Node3D>(); var p = SeamFuser.OwnMeshes(n).Take(1).SelectMany(m => m.Mesh.GetFaces()).ToList(); n.Free();
        // Le bout du museau, pas l'ancre de la bouche : celle d'un requin s'ouvre sous une tête bien droite.
        float recul = p.Count == 0 ? 0f : p.Max(v => -v.Z), nez = p.Count == 0 ? 0f : p.Max(v => v.Z); var museau = p.Where(v => v.Z > 0.85f * nez).ToList(); float y = museau.Count == 0 ? 0f : museau.Average(v => v.Y);
        lock (_nuques) return _nuques[tete.Id] = (Mathf.Max(0f, recul), Mathf.Atan2(-y, Mathf.Max(0.02f, nez)));
    }
    static float Recul(PartDef tete) => Nuque(tete).recul;

    /// <summary>Tête d'un animal à encolure (poney), posée sans cou au bout d'un tronc : elle pendrait devant les pattes. Elle se redresse.</summary>
    static Quaternion Redresse(PartDef tete, PartDef corps) =>
        tete.Animal == corps?.Animal || Pendant(tete) > 0 ? Quaternion.Identity : new Quaternion(Vector3.Right, -Mathf.Clamp(Nuque(tete).chute - 0.25f, 0f, 0.8f));

    /// <summary>
    /// Une tête agrandie grandit depuis son attache : un crâne qui n'a presque rien sous elle (corbeau, crocodile) finirait perché sur la
    /// nuque. Il redescend de ce qu'il a gagné, pour que le cou entre au milieu de son arrière.
    /// </summary>
    static void Enchasse(Creature c, Node3D tete, PartDef def)
    {
        float s = tete.Scale.Y; var crane = BordDe(def.Id, null); if (c.Neck == null || s <= 1.001f || Pendant(def) > 0) return;
        var parent = PartValidator.RelativeTransform(tete.GetParent<Node3D>(), c.BodyPivot); float ech = PartValidator.RelativeTransform(c.Neck, c.BodyPivot).Basis.Scale.Y;
        // Direction du bout du cou : sous un cou dressé, le crâne avance aussi, pour être pris par l'arrière et non par le dessous.
        var cou = PartValidator.RelativeTransform(c.Neck, c.BodyPivot); var ligne = SCou.Ligne(c.Neck); var dir = (parent.Origin - cou * (ligne != null ? ligne[^2] : Vector3.Zero)).Normalized();
        float dresse = ligne != null ? 1f : Mathf.SmoothStep(0.75f, 0.97f, dir.Y), monte = Mathf.Max(0f, 0.5f * (crane.Haut - crane.Bas)) * (s - 1f), plein = Mathf.Min(1f, 1.5f * (s - 1f)), avance = dresse * 0.7f * Recul(def) * s * plein;
        tete.Position += parent.Basis.Inverse() * ((Vector3.Down * Mathf.Lerp(monte, 0.42f * (crane.Haut - crane.Bas) * s * plein + 0.25f * crane.Haut * (s - 1f), dresse) + Vector3.Back * avance) * ech);
    }

    /// <summary>
    /// Tête démesurée sur des pattes courtes : son menton traînerait par terre. Elle remonte sur son attache, d'un tiers de sa hauteur au plus :
    /// le cou la prend alors par le bas de l'arrière du crâne, ce que sa taille cache. Sa taille, voulue par le joueur, ne change pas.
    /// </summary>
    static void Hisse(Creature c, CreatureBlueprint bp)
    {
        if (c.Head == null || bp.ScaleOf(Slots.Tete) < 1.3f * Mathf.Min(1f, bp.ScaleOf(Slots.Corps)) || bp.Def(Slots.Tete) is not { } def || Pendant(def) > 0) return;
        // Sans pattes, c'est le ventre qui touche terre.
        float sol = c.Legs.Select(l => (PartValidator.RelativeTransform(l.Root, c.BodyPivot) * (l.Upper.Position + l.Knee + l.Ankle + l.TipOffset)).Y)
            .DefaultIfEmpty(c.Legs.Count > 0 ? 0f : SeamFuser.OwnMeshes(c.Parts[Slots.Corps]).SelectMany(m => { var t = PartValidator.RelativeTransform(m, c.BodyPivot); return Surface.Flesh(m.Mesh).Select(v => (t * v).Y); }).DefaultIfEmpty(float.MinValue).Min()).Min(), bas = float.MaxValue, haut = float.MinValue;
        foreach (var piece in new[] { c.Head, c.Parts.GetValueOrDefault(Slots.Bouche) }) if (piece != null) foreach (var m in SeamFuser.OwnMeshes(piece))
        {
            var t = PartValidator.RelativeTransform(m, c.BodyPivot);
            foreach (var v in m.Mesh.GetFaces()) { float y = (t * v).Y; bas = Mathf.Min(bas, y); haut = Mathf.Max(haut, y); }
        }
        // Le bout du cou reste dans la chair du crâne, sous la crinière ou non : sinon la tête flotterait devant le corps dès que l'encolure plie.
        var attache = PartValidator.RelativeTransform(c.Head.GetParent<Node3D>(), c.BodyPivot); float os = float.MaxValue, sommet = float.MinValue;
        foreach (var m in SeamFuser.OwnMeshes(c.Head).Take(1)) { var t = PartValidator.RelativeTransform(m, c.BodyPivot); foreach (var v in Surface.Flesh(m.Mesh)) { float y = (t * v).Y; os = Mathf.Min(os, y); sommet = Mathf.Max(sommet, y); } }
        float monte = Mathf.Min(sol + 0.18f * (haut - bas) - bas, Mathf.Min(0.33f * (haut - bas), attache.Origin.Y - Mathf.Lerp(os, sommet, 0.3f))); if (haut <= bas || !(monte > 0.005f)) return;
        c.Head.Position += attache.Basis.Inverse() * (Vector3.Up * monte);
    }

    /// <summary>
    /// Accorde la racine d'une queue souple à la croupe qui la porte, voile dorsale comprise : sur le premier tiers, sa section passe de celle
    /// du corps à la sienne. Sans cela, une queue de murène gonflée fait une collerette, et rapetissée elle sort d'un moignon.
    /// </summary>
    static void Raccorde(Creature c, Node3D corps)
    {
        if (!c.QueueSouple || c.TailSegments[0] is not MeshInstance3D chair) return;
        var ici = PartValidator.RelativeTransform(chair, c.BodyPivot); float ech = Mathf.Abs(ici.Basis.Scale.Y); var vers = ici.AffineInverse();
        // Demi-hauteur sous l'axe et demi-largeur : la voile dorsale ne compte pas.
        float Gros(System.Collections.Generic.IEnumerable<Vector3> points, float demi)
        {
            var p = points.Where(v => Mathf.Abs(v.Z) < demi).ToList();
            return p.Count == 0 ? 0 : 0.5f * (p.Max(v => Mathf.Abs(v.X)) + p.Max(v => -v.Y));
        }
        float a = Gros(Surface.Flesh(chair.Mesh), 0.07f), b = Gros(SeamFuser.OwnMeshes(corps).SelectMany(m => { var x = vers * PartValidator.RelativeTransform(m, c.BodyPivot); return Surface.Flesh(m.Mesh).Select(v => x * v); }), 0.09f / ech);
        if (a < 0.01f || b < 0.01f) return;
        float k = Mathf.Clamp(Mathf.Snapped(b / a, 0.02f), 0.35f, 1.9f), loin = 0.33f * c.TailSegments.Skip(1).Sum(o => o.Position.Length());
        if (Mathf.Abs(k - 1f) < 0.12f) return;
        var key = (c.Blueprint.Def(Slots.Queue).Id, $"racine {k:0.00}", 0);
        if (!_fitted.TryGetValue(key, out var mesh))
            _fitted[key] = mesh = (ArrayMesh)SoftNormals.Nomme(SpineCurve.Warp(chair.Mesh, v => { float e = Mathf.Lerp(k, 1f, Mathf.SmoothStep(0f, loin, -v.Z)); return new Vector3(v.X * e, v.Y * e, v.Z); }), $"{SoftNormals.Cle(chair.Mesh)}|{key}");
        chair.Mesh = mesh;
    }

    static readonly System.Collections.Generic.Dictionary<string, bool> _longs = new();

    /// <summary>Vrai pour un animal dont la queue est une file d'os (murène) : sa voile dorsale court d'un bout à l'autre, sur plusieurs pièces.</summary>
    static bool Long(string animal)
    {
        lock (_longs) if (_longs.TryGetValue(animal, out bool v)) return v;
        bool r = false; if (PartRegistry.Get($"{animal}_{Slots.Queue}")?.Model?.Instantiate<Node3D>() is { } n) { r = n.FindChild("Seg6", true, false) != null; n.Free(); }
        lock (_longs) return _longs[animal] = r;
    }

    /// <summary>Voile dorsale interrompue par une pièce étrangère : elle s'abaisse en pointe avant le raccord au lieu d'être coupée net.</summary>
    static void Voile(Creature c, CreatureBlueprint bp, Node3D corps)
    {
        string A(string slot) => bp.Def(slot)?.Animal; string tronc = A(Slots.Corps), queue = A(Slots.Queue);
        // Même animal d'un bout à l'autre, mais queue tournée : la crête s'efface à mesure que l'angle la casse.
        float plie = queue != tronc ? 1f : Mathf.SmoothStep(8f, 25f, bp.RotOf(Slots.Queue).AngleTo(Quaternion.Identity) * 180f / Mathf.Pi);
        if (Long(tronc)) foreach (var m in SeamFuser.OwnMeshes(corps)) { if (A(Slots.Cou) != tronc) Pointe(m, 0.25f, 0); if (plie > 0) Pointe(m, 0, 0.5f, plie); }
        if (c.QueueSouple && plie > 0 && c.TailSegments[0] is MeshInstance3D t) Pointe(t, 0.28f, 0, plie);
        if (c.Neck != null && A(Slots.Cou) is { } cou && cou != tronc && Long(cou)) foreach (var m in SeamFuser.OwnMeshes(c.Neck)) Pointe(m, 0, 0.9f);
    }

    /// <summary>Abaisse la voile d'un maillage vers ses bouts, sur la part donnée de sa longueur ; « force » dose l'effet. La voile se reconnaît à son alpha de pièce posée (0,1).</summary>
    static void Pointe(MeshInstance3D m, float avant, float arriere, float force = 1f)
    {
        // Pendant un geste du builder, la même crête revient à chaque image : elle est gardée, à un dixième de force près.
        force = Mathf.Snapped(force, 0.1f); if (force <= 0) return;
        string nom = SoftNormals.Cle(m.Mesh); var cle = (nom, $"voile {avant:0.00} {arriere:0.00} {force:0.0}", 0);
        if (nom != "" && _fitted.TryGetValue(cle, out var deja)) { m.Mesh = deja; return; }
        var voile = new HashSet<Vector3>();
        for (int s = 0; s < m.Mesh.GetSurfaceCount(); s++)
        {
            var a = m.Mesh.SurfaceGetArrays(s); if (SoftNormals.MatterOf(m.Mesh, s) != SoftNormals.Matter.Robe || a[(int)Mesh.ArrayType.Color].VariantType == Variant.Type.Nil) continue;
            var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var col = a[(int)Mesh.ArrayType.Color].AsColorArray();
            for (int i = 0; i < v.Length; i++) if (Mathf.Abs(col[i].A - 0.1f) < 0.03f) voile.Add(v[i]);
        }
        if (voile.Count == 0) return;
        // Pied de la voile, tranche par tranche : c'est vers lui qu'elle descend.
        float z0 = voile.Min(v => v.Z), z1 = voile.Max(v => v.Z), L = Mathf.Max(0.01f, z1 - z0); const int N = 10;
        var pied = new float[N + 1]; System.Array.Fill(pied, float.MaxValue);
        foreach (var v in voile) { int k = Mathf.RoundToInt((v.Z - z0) / L * N); pied[k] = Mathf.Min(pied[k], v.Y); }
        for (int k = 1; k <= N; k++) if (pied[k] == float.MaxValue) pied[k] = pied[k - 1];
        for (int k = N - 1; k >= 0; k--) if (pied[k] == float.MaxValue) pied[k] = pied[k + 1];
        m.Mesh = SpineCurve.Warp(m.Mesh, v =>
        {
            if (!voile.Contains(v)) return v;
            float u = (v.Z - z0) / L * N, e = 1f; int k = Mathf.Min((int)u, N - 1); float y = Mathf.Lerp(pied[k], pied[k + 1], u - k);
            if (avant > 0) e *= Mathf.SmoothStep(0, 1, Mathf.Min(1, (z1 - v.Z) / (avant * L)));
            if (arriere > 0) e *= Mathf.SmoothStep(0, 1, Mathf.Min(1, (v.Z - z0) / (arriere * L)));
            e = Mathf.Lerp(1f, e, force);
            return new Vector3(v.X * Mathf.Lerp(0.6f, 1f, e), y + (v.Y - y) * e, v.Z);
        });
        if (nom != "") _fitted[cle] = (ArrayMesh)SoftNormals.Nomme(m.Mesh, $"{nom}|{cle.Item2}");
    }

    static readonly System.Collections.Generic.Dictionary<string, float> _troncs = new();

    /// <summary>
    /// Accorde des ailes étrangères au corps qui les porte : celles d'une chouette grandissent sur un ours au lieu de lui pendre au
    /// dos comme un ornement. L'écart de longueur n'est rattrapé qu'en partie, et jamais à la baisse. Rien que l'image : la voilure,
    /// donc l'aptitude au vol, reste celle de la fiche.
    /// </summary>
    static float MatchWings(PartDef dos, PartDef corps)
    {
        if (corps == null || dos.Animal == corps.Animal) return 1f;
        // Longueur du tronc, dressé ou couché.
        float Tronc(string animal)
        {
            lock (_troncs) if (_troncs.TryGetValue(animal, out float v)) return v;
            float r = 0; if (PartRegistry.Get(animal + "_corps")?.Model?.Instantiate<Node3D>() is { } n)
            {
                foreach (var m in SeamFuser.OwnMeshes(n)) { var t = m.GetAabb().Size; r = Mathf.Max(r, new Vector2(t.Y, t.Z).Length()); }
                n.Free();
            }
            lock (_troncs) _troncs[animal] = r; return r;
        }
        float a = Tronc(dos.Animal), b = Tronc(corps.Animal);
        return a < 0.01f || b < 0.01f ? 1f : Mathf.Clamp(Mathf.Pow(b / a, 0.75f), 1f, 2.4f);
    }

    /// <summary>Plie le corps le long de sa colonne : maillage et ancres.</summary>
    static void BendBody(Creature c, CreatureBlueprint bp, Node3D body)
    {
        Vector3 Anchor(string name) => (body.FindChild(name, true, false) as Node3D)?.Position ?? Vector3.Zero;
        var meshes = SeamFuser.OwnMeshes(body).ToList();
        float height = meshes.Count > 0 ? meshes.Max(m => m.GetAabb().Size.Y) : 0.5f;
        c.Spine = new SpineCurve(Anchor("Anchor_arriere_L"), Anchor("Anchor_avant_L"), height, bp.Spine);
        if (c.Spine.Straight) return;
        foreach (var m in meshes)
        {
            var xf = PartValidator.RelativeTransform(m, body);
            m.Mesh = c.Spine.Deform(m.Mesh, xf, xf.AffineInverse());
        }
        foreach (var a in OwnAnchors(body))
        {
            a.SetMeta("rest", a.Transform);
            a.Transform = c.Spine.Deform(a.Transform);
        }
    }

    static readonly Dictionary<string, (float arriere, float avant)> _assises = new();

    /// <summary>
    /// Crête, bosse ou nageoire agrandie : elle garde toute sa hauteur, mais son pied s'arrête aux bouts du tronc au lieu de déborder
    /// dans le vide. Jamais plus courte qu'à sa taille d'origine, ou aux trois cinquièmes sur une autre bête. Ailes, tuiles, voile et vessie ont leurs propres règles.
    /// </summary>
    static void AssoitDos(Node3D anchor, Node3D inst, PartDef def, PartDef corps)
    {
        float s = PartValidator.RelativeTransform(inst, anchor).Basis.Scale.Z;
        if (corps == null || s <= 1.001f && def.Animal == corps.Animal || def.Category is "carapace" or "voile" or "vessie" || inst.FindChild("Aile_L", true, false) != null) return;
        if (Bouts(def.Id, false) is not { } pied || Bouts(corps.Id, true) is not { } tronc) return;
        float k = 1f;
        if (pied.avant > 0.01f && tronc.avant > 0f) k = Mathf.Min(k, 0.88f * tronc.avant / (s * pied.avant));
        if (pied.arriere < -0.01f && tronc.arriere < 0f) k = Mathf.Min(k, 0.88f * tronc.arriere / (s * pied.arriere));
        inst.Scale *= new Vector3(1, 1, Mathf.Max(k, def.Animal == corps.Animal ? 1f / s : Mathf.Min(1f, 0.6f / s)));
    }

    /// <summary>Bouts avant et arrière d'un tronc, ou du pied d'une pièce de dos (son tiers bas), comptés depuis l'ancre du dos.</summary>
    static (float arriere, float avant)? Bouts(string id, bool tronc)
    {
        lock (_assises)
        {
            if (_assises.TryGetValue(id, out var r)) return r;
            if (PartRegistry.Get(id)?.Model?.Instantiate<Node3D>() is not { } n) return null;
            float o = tronc && n.FindChild("Anchor_" + Slots.Dos, true, false) is Node3D x ? PartValidator.RelativeTransform(x, n).Origin.Z : 0f;
            var p = SeamFuser.OwnMeshes(n).SelectMany(m => { var xf = PartValidator.RelativeTransform(m, n); return m.Mesh.GetFaces().Select(v => xf * v); }).ToArray(); n.Free();
            if (p.Length == 0) return null;
            if (!tronc) { float bas = p.Min(v => v.Y), haut = p.Max(v => v.Y); p = p.Where(v => v.Y < Mathf.Lerp(bas, haut, 0.33f)).ToArray(); }
            return _assises[id] = (p.Min(v => v.Z) - o, p.Max(v => v.Z) - o);
        }
    }

    /// <summary>La pièce de dos (bosse, crête, crinière) suit la courbure du corps qui la porte.</summary>
    static void BendBack(Creature c, Node3D anchor, Node3D inst)
    {
        if (c.Spine == null || c.Spine.Straight || !anchor.HasMeta("rest")) return;
        var rest = anchor.GetMeta("rest").AsTransform3D();
        foreach (var m in SeamFuser.OwnMeshes(inst).ToList())
        {
            var xf = PartValidator.RelativeTransform(m, anchor);
            m.Mesh = c.Spine.Deform(m.Mesh, rest * xf, (anchor.Transform * xf).AffineInverse());
        }
    }

    static readonly Dictionary<string, (float len, float width, float slope)> _jaws = new();
    static readonly Dictionary<(string, string, int), Mesh> _fitted = new();
    /// <summary>Oublie les mâchoires ajustées, propres aux mélanges de la scène quittée.</summary>
    public static void Oublie() => _fitted.Clear();

    /// <summary>Longueur, largeur et pente d'une mâchoire, de la charnière au menton.</summary>
    static (float len, float width, float slope) JawShape(PartDef def)
    {
        if (_jaws.TryGetValue(def.Id, out var j)) return j;
        var inst = def.Model.Instantiate<Node3D>();
        var pts = SeamFuser.OwnMeshes(inst).SelectMany(m => { var xf = PartValidator.RelativeTransform(m, inst); return m.Mesh.GetFaces().Select(v => xf * v); }).ToList();
        inst.Free();
        float len = pts.Max(v => v.Z);
        return _jaws[def.Id] = (len, pts.Max(v => v.X) - pts.Min(v => v.X), pts.Where(v => v.Z > len * 0.85f).Average(v => v.Y) / len);
    }

    /// <summary>
    /// Une mâchoire venue d'un autre animal s'ajuste au museau qui la reçoit : même portée et même largeur, à peu
    /// près, que la mâchoire d'origine de cette tête. Elle garde ses dents, son caractère et l'échelle du joueur.
    /// </summary>
    static void FitJaw(Node3D inst, PartDef def, PartDef head)
    {
        if (head == null || head.Animal == def.Animal) return;
        if (inst.FindChild("Volet1", true, false) != null) { CoiffeMuseau(inst, def, head); return; }
        if (PartRegistry.All.FirstOrDefault(d => d.Type == PartType.Bouche && d.Animal == head.Animal && d.Model != null) is not { } own) return;
        var a = JawShape(def); var b = JawShape(own);
        float z = Mathf.Pow(b.len / a.len, 0.92f), x = Mathf.Pow(b.width / a.width, 0.8f), rise = b.slope - a.slope / z;
        int i = 0;
        foreach (var m in SeamFuser.OwnMeshes(inst).ToList())
        {
            var key = (def.Id, head.Animal, i++);
            if (!_fitted.TryGetValue(key, out var mesh))
            {
                var xf = PartValidator.RelativeTransform(m, inst); var back = xf.AffineInverse();
                _fitted[key] = mesh = SpineCurve.Warp(m.Mesh, v => { var p = xf * v; float pz = p.Z * z; return back * new Vector3(p.X * x, p.Y + Mathf.Max(0f, pz) * rise, pz); });
            }
            m.Mesh = mesh;
        }
    }

    static readonly Dictionary<string, (Vector3[], Vector3, Vector3)?> _natifs = new();

    /// <summary>Corps d'origine d'un dos d'anneaux, dans l'espace de cette pièce : sa chair, la racine de sa queue et de son cou. Sur le fil du jeu.</summary>
    internal static (Vector3[] chair, Vector3 queue, Vector3 cou)? CorpsNatif(string animal)
    {
        if (_natifs.TryGetValue(animal, out var r)) return r;
        if (PartRegistry.Get($"{animal}_{Slots.Corps}")?.Model?.Instantiate<Node3D>() is not { } n) return _natifs[animal] = null;
        Vector3 A(string s) => n.FindChild("Anchor_" + s, true, false) is Node3D x ? PartValidator.RelativeTransform(x, n).Origin : Vector3.Zero; var o = A(Slots.Dos);
        var t = SeamFuser.OwnMeshes(n).SelectMany(m => { var xf = PartValidator.RelativeTransform(m, n); return Surface.Flesh(m.Mesh).Select(v => xf * v - o); }).ToArray();
        r = (t, A(Slots.Queue) - o, A(Slots.Cou) - o); n.Free(); return _natifs[animal] = r;
    }

    static readonly Dictionary<string, (float z, float y, float r, float l)> _museaux = new();

    /// <summary>
    /// Une gueule en pétales sur une autre tête : le bouton enferme tout le museau, des yeux au nez. Ouvert, il montre ce museau au milieu
    /// de ses crochets. Cercle des charnières et longueur se mesurent sur la tête ; l'échelle du joueur s'y ajoute.
    /// </summary>
    static void CoiffeMuseau(Node3D inst, PartDef def, PartDef head)
    {
        if (!_museaux.TryGetValue(head.Id, out var m))
        {
            var n = head.Model.Instantiate<Node3D>(); Vector3 A(string a) => n.FindChild(a, true, false) is Node3D x ? PartValidator.RelativeTransform(x, n).Origin : Vector3.Zero;
            var gond = A("Anchor_bouche"); var oeil = A("Anchor_yeux_L");
            var v = SeamFuser.OwnMeshes(n).SelectMany(x => { var xf = PartValidator.RelativeTransform(x, n); return Surface.Flesh(x.Mesh).Select(p => xf * p); }).ToList(); n.Free();
            float bout = v.Max(p => p.Z), z = Mathf.Min(Mathf.Max(gond.Z, oeil.Z + 0.04f), bout - 0.04f);
            var nez = v.Where(p => p.Z >= z).ToList(); float haut = nez.Max(p => p.Y), bas = nez.Min(p => p.Y), large = nez.Max(p => p.X);
            bas -= 0.22f * (haut - bas);   // la place de la mandibule absente
            float r = Mathf.Max(large, 0.5f * (haut - bas)) * 1.12f;
            _museaux[head.Id] = m = (z - gond.Z, 0.5f * (haut + bas) - gond.Y, r, Mathf.Clamp(1.10f * (bout - z) + 0.12f * r, 0.75f * r, 3.2f * r));
        }
        var (r0, l0) = Bouton(def); var k = new Vector3(m.r / r0, m.r / r0, m.l / l0);
        int i = 0;
        foreach (var chair in SeamFuser.OwnMeshes(inst).ToList())
        {
            var key = (def.Id, head.Animal, i++);
            if (!_fitted.TryGetValue(key, out var mesh)) _fitted[key] = mesh = SpineCurve.Warp(chair.Mesh, v => v * k);
            chair.Mesh = mesh;
        }
        foreach (var o in inst.FindChildren("*", "Node3D", true, false).Cast<Node3D>()) o.Position *= k;
        foreach (var o in inst.GetChildren().OfType<Node3D>()) o.Position += new Vector3(0, m.y, m.z);
    }

    /// <summary>Rayon et longueur du bouton d'origine, mesurés sur ses pétales.</summary>
    static (float r, float l) Bouton(PartDef def)
    {
        var (l, w, _) = JawShape(def); return (0.46f * w, l);
    }

    /// <summary>Repère de pose d'un œil : X sort de la surface, Y monte.</summary>
    static Basis EyeMount(Vector3 n)
    {
        var up = Mathf.Abs(n.Y) > 0.93f ? Vector3.Back : Vector3.Up;
        var y = (up - n * n.Dot(up)).Normalized();
        return new Basis(n, y, n.Cross(y));
    }

    /// <summary>Repère de pose d'une oreille, d'une corne ou d'un accessoire : Y (sens de pousse) sort de la surface.</summary>
    static Basis GrowMount(Vector3 n) => n.Y < -0.999f ? new Basis(Vector3.Back, Mathf.Pi) : new Basis(new Quaternion(Vector3.Up, n));

    static readonly Dictionary<string, Basis> _straighten = new();

    /// <summary>
    /// Les oreilles sont modelées pour l'ancre de leur tête : dressées, ou à plat sur le côté. Posées ailleurs, on
    /// redresse leur sens de pousse vers Y. Cornes et accessoires poussent déjà vers Y.
    /// </summary>
    static Basis Straighten(PartDef def)
    {
        if (def.Type != PartType.Oreilles || def.Category == "corne") return Basis.Identity;
        if (_straighten.TryGetValue(def.Id, out var b)) return b;
        var inst = def.Model.Instantiate<Node3D>();
        var sum = Vector3.Zero;
        foreach (var t in Surface.Triangles(inst)) sum += (t.A + t.B + t.C) * (t.B - t.A).Cross(t.C - t.A).Length();
        inst.Free();
        var g = sum.LengthSquared() > 1e-12f ? sum.Normalized() : Vector3.Up;
        return _straighten[def.Id] = g.Y < -0.999f ? Basis.Identity : new Basis(new Quaternion(g, Vector3.Up));
    }

    /// <summary>
    /// Détails posés librement (yeux, oreilles, cornes, accessoires), autant qu'on veut, sur n'importe quelle
    /// autre pièce. Posés après la fusion des raccords, sur la surface finale, et accrochés au segment touché :
    /// ils suivent la mâchoire, la queue ou la patte qui bouge. En paire ; sur l'axe du corps, un seul au milieu.
    /// </summary>
    static void PlaceDetails(Creature c, CreatureBlueprint bp)
    {
        var skins = new Dictionary<string, List<Surface.Tri>>();
        foreach (var slot in Slots.Details)
            foreach (var key in bp.DetailKeys(slot))
            {
                var def = bp.Def(key);
                if (def?.Model == null || bp.HostOf(key) is not { } hostSlot || !c.Parts.TryGetValue(hostSlot, out var host)) continue;
                if (!skins.TryGetValue(hostSlot, out var skin)) skins[hostSlot] = skin = Surface.Triangles(host);
                if (skin.Count == 0) continue;
                var entry = bp.Parts[key];
                var (at, n, mesh) = Surface.Closest(skin, hostSlot == Slots.Corps ? c.Spine.Deform(entry.Pos) : entry.Pos);
                bool limb = Slots.IsLeg(hostSlot) || Slots.IsFoot(hostSlot), single = bp.IsSingle(key);
                if (single) { at.X = 0; n = new Vector3(0, n.Y, n.Z).Normalized(); }
                var basis = slot == Slots.Yeux ? EyeMount(n) : GrowMount(n) * Straighten(def);
                // Des barbillons pendent de la lèvre comme chez leur porteur, plus courts sur un museau étroit ; jamais dressés avec la pente du museau.
                if (def.Levre && hostSlot == Slots.Tete && !single && bp.Def(Slots.Tete).Animal != def.Animal) basis = (GrowMount(NormaleNative(def)) * Straighten(def)).Scaled(Vector3.One * Mathf.Clamp(at.X / def.Siege.X, 0.5f, 1.5f));
                var pose = new Transform3D(basis, at);
                var info = new AnchorInfo { Slot = key, Occupied = true, Node = Mount(host, mesh, pose, key) };
                Place(c, def, entry.Scale, info.Node, key);
                if (!single)
                {
                    // Sur un membre, l'autre exemplaire va sur le membre d'en face ; ailleurs, en miroir sur la même pièce.
                    var flip = new Transform3D(Basis.FromScale(new Vector3(-1, 1, 1)), Vector3.Zero);
                    if (!limb) info.MirrorNode = Mount(host, mesh, flip * pose, key + "_R");
                    else if (c.Parts.TryGetValue(hostSlot + "_R", out var other))
                    {
                        int i = SeamFuser.OwnMeshes(host).ToList().IndexOf(mesh);
                        var twin = SeamFuser.OwnMeshes(other).ElementAtOrDefault(i);
                        if (twin != null) info.MirrorNode = Mount(other, twin, pose, key + "_R");
                    }
                    if (info.MirrorNode != null) Place(c, def, entry.Scale, info.MirrorNode, key + "_R");
                }
                c.Anchors.Add(info);
            }
    }

    static readonly Dictionary<string, Vector3> _normales = new();
    /// <summary>Direction de la peau sous une pièce de tête, sur la tête de son propre animal.</summary>
    static Vector3 NormaleNative(PartDef def)
    {
        if (_normales.TryGetValue(def.Id, out var n)) return n;
        var tete = PartRegistry.All.FirstOrDefault(d => d.Animal == def.Animal && Slots.Natural(d.Type) == Slots.Tete && d.Model != null); if (tete == null) return Vector3.Up;
        var t = tete.Model.Instantiate<Node3D>(); n = Surface.Closest(Surface.Triangles(t), def.Siege).Item2; t.Free();
        return _normales[def.Id] = n;
    }

    static Node3D Mount(Node3D host, MeshInstance3D mesh, Transform3D pose, string name)
    {
        var node = new Node3D { Name = "Pose_" + name, Transform = PartValidator.RelativeTransform(mesh, host).AffineInverse() * pose };
        mesh.AddChild(node);
        return node;
    }

    /// <summary>Retient la place de chaque maillage au repos, avant que la marche ne plie les membres.</summary>
    static void RememberRest(Creature c)
    {
        foreach (var (_, piece) in c.Parts)
            foreach (var m in SeamFuser.OwnMeshes(piece)) m.SetMeta("repos", PartValidator.RelativeTransform(m, piece));
    }

    static readonly Dictionary<string, Vector3> _front = new();
    /// <summary>Où planter une corne sur une tête : en dedans et un peu en avant de ses oreilles, qu'elle garde.</summary>
    public static Vector3 SiegeCorne(PartDef tete)
    {
        if (_front.TryGetValue(tete.Id, out var v)) return v;
        var n = tete.Model.Instantiate<Node3D>(); var o = OwnAnchors(n).FirstOrDefault(a => a.Name == "Anchor_oreilles_L");
        v = o != null ? PartValidator.RelativeTransform(o, n).Origin : new Vector3(0.08f, 0.12f, 0.05f); n.Free();
        return _front[tete.Id] = new Vector3(v.X * 0.68f, v.Y + 0.04f, v.Z + 0.05f);
    }

    /// <summary>Où poser une pièce de tête d'un animal sur la tête d'un autre : des barbillons gardent la lèvre, le reste garde sa place d'origine.</summary>
    public static Vector3 SiegeSur(PartDef piece, PartDef tete)
    {
        if (!piece.Levre || tete?.Model == null || tete.Animal == piece.Animal) return piece.Siege;
        string cle = "levre " + tete.Id; if (_front.TryGetValue(cle, out var v)) return v;
        var n = tete.Model.Instantiate<Node3D>(); var gueule = OwnAnchors(n).FirstOrDefault(a => a.Name == "Anchor_" + Slots.Bouche); var o = gueule != null ? PartValidator.RelativeTransform(gueule, n).Origin : Vector3.Zero;
        var tri = SeamFuser.OwnMeshes(n).SelectMany(m => { var xf = PartValidator.RelativeTransform(m, n); return Surface.Flesh(m.Mesh).Select(p => xf * p); }).ToArray(); n.Free();
        if (tri.Length == 0) return piece.Siege;
        // Aux deux tiers du museau, juste au-dessus du bord de la babine.
        float nez = tri.Max(p => p.Z), z = Mathf.Lerp(o.Z, nez, 0.74f), l = tri.Where(p => Mathf.Abs(p.Z - z) < 0.25f * (nez - o.Z)).Select(p => p.X).DefaultIfEmpty(0.04f).Max();
        float bas = 5f - Vise(tri, new Vector3(0.55f * l, 5f, z), Vector3.Down), y = (bas is > -4f and < 4.9f ? bas : o.Y) + 0.016f, x = Vise(tri, new Vector3(0, y, z), Vector3.Right);
        return _front[cle] = new Vector3(x > 0.01f ? x : l, y, z);
    }

    static void AttachChildren(Creature c, CreatureBlueprint bp, Node3D parent)
    {
        // Les ancres directes de cette pièce (pas celles de pièces filles déjà posées).
        foreach (var anchor in OwnAnchors(parent))
        {
            string name = anchor.Name;
            string slot = name.Substring("Anchor_".Length);
            bool paired = slot.EndsWith("_L");
            if (paired) slot = slot[..^2];
            if (Slots.IsDetail(slot) && bp.HostOf(slot) != null) continue;   // posé librement, plus loin
            var info = new AnchorInfo { Slot = slot, Node = anchor };
            c.Anchors.Add(info);

            Node3D mirror = null;
            if (paired)
            {
                // Côté droit : miroir de l'ancre sur le plan X = 0 de la pièce parente.
                mirror = new Node3D { Name = $"Anchor_{slot}_R" };
                anchor.GetParent().AddChild(mirror);
                mirror.Transform = new Transform3D(Basis.FromScale(new Vector3(-1, 1, 1)), Vector3.Zero) * anchor.Transform;
                info.MirrorNode = mirror;
            }

            var def = bp.Def(slot);
            // Tête sans cou : elle se pose directement sur l'ancre du cou.
            if (slot == Slots.Cou && def == null && bp.Def(Slots.Tete) is { } headDef && headDef.Accepts(Slots.Cou))
            {
                info.Slot = Slots.Cou;
                var head = Place(c, headDef, bp.ScaleOf(Slots.Tete), anchor, Slots.Tete);
                head.Scale *= Accorde(Slots.Tete, headDef, bp.Def(Slots.Corps));
                c.Head = head;
                c.HeadBase = Level(c, 1f) * bp.RotOf(Slots.Tete) * Redresse(headDef, bp.Def(Slots.Corps));
                ApplyRotation(head, c.HeadBase);
                AddJoint(c, head, Slots.Tete);
                AttachChildren(c, bp, head);
                // L'ancre du cou reste proposée (libre) ; la tête est signalée occupée via son propre slot.
                c.Anchors.Add(new AnchorInfo { Slot = Slots.Tete, Node = anchor, Occupied = true });
                continue;
            }
            if (def == null || !def.Accepts(slot)) continue;
            info.Occupied = true;
            if (def.Model == null) continue;   // pièce vide

            float scale = bp.ScaleOf(slot);
            var inst = Place(c, def, scale, anchor, slot);
            if (slot == Slots.Dos)
            {
                if (def.Category == "vessie") { float k = MatchWings(def, bp.Def(Slots.Corps)); inst.Scale *= k; AssoitVessie(inst, def, bp.Def(Slots.Corps), scale * k); }
                if (def.Category == "voile") inst.Scale *= Mathf.Min(1.7f, MatchWings(PartRegistry.Get("loup_corps"), bp.Def(Slots.Corps)));
                AssoitDos(anchor, inst, def, bp.Def(Slots.Corps));
                EpouseDos(anchor, inst, def, bp.Def(Slots.Corps));
                SuitTronc(bp, anchor.GetParent<Node3D>(), anchor, inst, def);
                if (def.Category is not ("carapace" or "voile")) BendBack(c, anchor, inst);   // ses tuiles se replantent une à une (Carapace)
                Ailes.Declare(c, def, inst);
                if (c.Wings.Count > 0) inst.Scale *= MatchWings(def, bp.Def(Slots.Corps));
            }
            // Colonne redressée : le cou en rattrape une part, la tête le reste, pour que le regard porte devant.
            if (slot == Slots.Cou)
            {
                inst.Scale *= Accorde(slot, def, bp.Def(Slots.Corps));
                Effile(inst, def, bp.Def(Slots.Tete), bp.ScaleOf(Slots.Tete));
                if (SCou.Ligne(inst) == null && inst.FindChild("Anchor_tete", true, false) is Node3D nuque) AccordeRacine(bp, Slots.Cou, inst, new[] { Vector3.Zero, PartValidator.RelativeTransform(nuque, inst).Origin }, 0.8f);
            }
            if (slot == Slots.Tete) { inst.Scale *= Accorde(slot, def, bp.Def(Slots.Cou)); Enchasse(c, inst, def); }
            if (slot == Slots.Cou) { c.Neck = inst; c.NeckBase = Level(c, 0.45f) * bp.RotOf(slot); ApplyRotation(inst, c.NeckBase); }
            if (slot == Slots.Tete) { c.Head = inst; c.HeadBase = Level(c, 0.55f) * bp.RotOf(slot) * Coiffe(c, inst, def); ApplyRotation(inst, c.HeadBase); }
            if (slot == Slots.Queue) c.TailBase = bp.RotOf(slot);
            if (slot == Slots.Bouche)
            {
                c.Jaw = inst.FindChild("Jaw", true, false) as Node3D ?? inst;
                FitJaw(inst, def, bp.Def(Slots.Tete));
                if (c.Neck != null && bp.Def(Slots.Tete)?.Animal == def.Animal && Pendant(bp.Def(Slots.Tete)) > 0) inst.Scale *= 1.75f;   // caché sous le corps d'origine, ce bec est ici la gueule de la bête
            }
            if (slot == Slots.Queue)
            {
                Node3D seg = inst.FindChild("Seg1", true, false) as Node3D;
                int i = 1;
                while (seg != null) { c.TailSegments.Add(seg); i++; seg = seg.FindChild($"Seg{i}", false, false) as Node3D; }
                if (!c.QueueSouple && c.TailSegments.Count > 0)
                {
                    var axe = c.TailSegments.Select(t => PartValidator.RelativeTransform(t, inst).Origin).ToList(); axe.Add(axe[^1] + (axe.Count > 1 ? axe[^1] - axe[^2] : new Vector3(0, 0, -0.15f)));
                    AccordeRacine(bp, Slots.Queue, inst, axe, 0.38f);
                }
            }
            Node3D instR = mirror != null ? Place(c, def, scale, mirror, slot + "_R") : null;
            // Les extrémités (pieds, mains) se greffent avant de déclarer les raccords.
            if (Slots.IsLeg(slot)) AttachFeet(c, bp, slot, inst, instR);
            AddJoint(c, inst, slot);
            if (instR != null) AddJoint(c, instR, slot);
            AttachChildren(c, bp, inst);
        }
    }

    /// <summary>Déclare le raccord d'une pièce avec son parent (et ses genoux) pour le fondu du shader.</summary>
    static void AddJoint(Creature c, Node3D inst, string slot)
    {
        if (slot is Slots.Bouche or Slots.Yeux or Slots.Oreilles) return;
        // Pièce parente : le premier ancêtre qui est une pièce.
        Node3D parentPiece = null;
        for (Node n = inst.GetParent(); n != null && parentPiece == null; n = n.GetParent())
            if (n.HasMeta("part_id")) parentPiece = n as Node3D;
        float ws = Mathf.Abs(PartValidator.RelativeTransform(inst, c).Basis.Scale.Y);
        // La bosse se pose sur le dos par une ligne nette : la fondre crée un surplomb.
        if (slot == Slots.Dos) return;
        float Thickness(Node3D n)
        {
            var m = n as MeshInstance3D ?? n.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().FirstOrDefault();
            if (m?.Mesh == null) return 0.2f;
            var b = m.GetAabb();
            return Slots.IsLeg(slot) ? Mathf.Max(b.Size.X, b.Size.Z * 0.8f) : Mathf.Max(b.Size.X, b.Size.Y * 0.8f);
        }
        float t = Thickness(inst); if (slot == Slots.Tete && c.Neck != null && Pendant(c.Blueprint.Def(slot)) is > 0 and var bas) t = bas;
        c.Joints.Add((inst, t * JointScale(slot)));
        if (parentPiece != null) c.SeamPairs.Add((inst, parentPiece, Mathf.Clamp(0.5f * t * ws, 0.04f, 0.26f)));
        if (Slots.IsLeg(slot) && c.Blueprint.Def(slot)?.Tentacule != true)
        {
            var lower = inst.FindChild("Lower", true, false) as Node3D;
            var foot = lower?.FindChild("Foot", false, false) as Node3D;
            var upper = inst.FindChild("Upper", true, false) as Node3D;
            if (lower != null) c.Joints.Add((lower, Thickness(lower) * 0.8f));
            var footPiece = foot?.GetChildren().OfType<Node3D>().FirstOrDefault(n => n.HasMeta("part_id"));
            if (footPiece != null) c.Joints.Add((foot, Thickness(footPiece) * 0.7f));
            if (upper != null && lower != null) c.SeamPairs.Add((upper, lower, Mathf.Clamp(0.48f * Thickness(lower) * ws, 0.03f, 0.13f)));
            if (lower != null && footPiece != null) c.SeamPairs.Add((footPiece, lower, Mathf.Clamp(0.36f * Thickness(lower) * ws, 0.02f, 0.10f)));
        }
        if (slot == Slots.Queue)
        {
            Node3D prev = inst.FindChild("Seg1", true, false) as Node3D;
            foreach (var seg in new[] { "Seg2", "Seg3" })
                if (inst.FindChild(seg, true, false) is Node3D sn)
                {
                    c.Joints.Add((sn, Thickness(sn) * 0.9f));
                    if (prev != null) c.SeamPairs.Add((prev, sn, Mathf.Clamp(0.4f * Thickness(sn) * ws, 0.02f, 0.12f)));
                    prev = sn;
                }
        }
    }

    static float JointScale(string slot) => slot switch
    {
        Slots.Cou => 0.95f, Slots.Tete => 0.8f, Slots.Queue => 1.0f, _ => 0.95f,
    };

    static IEnumerable<Node3D> OwnAnchors(Node3D part) =>
        part.FindChildren("Anchor_*", "Node3D", true, false).Cast<Node3D>()
            .Where(a => !((string)a.Name).EndsWith("_R")).ToList();

    static Node3D Place(Creature c, PartDef def, float scale, Node3D anchor, string key)
    {
        var inst = Instantiate(def, scale, c);
        inst.Name = key;
        anchor.AddChild(inst);
        c.Parts[key] = inst;
        // Les membres gardent leur racine droite : leur orientation passe par la cinématique inverse.
        string slot = key.EndsWith("_R") ? key[..^2] : key;
        if (slot == Slots.Bouche)
        {
            // La mâchoire s'incline librement vers le bas ; vers le haut elle bute contre le museau.
            var r = c.Blueprint.Parts[key].Rot;
            ApplyRotation(inst, new PartEntry { Rot = new Vector3(Mathf.Max(r.X, -3f), r.Y, r.Z) }.Quat);
        }
        else if (!Slots.IsLeg(slot)) ApplyRotation(inst, c.Blueprint.RotOf(slot));
        return inst;
    }

    static Quaternion Level(Creature c, float share) => new(Vector3.Right, (c.Spine?.Total ?? 0f) * share);

    /// <summary>Remplace la rotation d'un nœud en gardant son échelle.</summary>
    public static void ApplyRotation(Node3D n, Quaternion q) => n.Basis = new Basis(q) * Basis.FromScale(n.Basis.Scale);

    static Node3D Instantiate(PartDef def, float scale, Creature c)
    {
        var inst = def.Model.Instantiate<Node3D>();
        inst.Scale = Vector3.One * scale;
        inst.SetMeta("part_id", def.Id);
        ApplyMaterials(inst, c);
        return inst;
    }

    static void ApplyMaterials(Node3D root, Creature c)
    {
        var all = root.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList();
        if (root is MeshInstance3D self) all.Add(self);
        foreach (var m in all)
        {
            if (m.Mesh == null) continue;
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                var src = m.Mesh.SurfaceGetMaterial(i);
                string n = src?.ResourceName ?? "";
                m.SetSurfaceOverrideMaterial(i, m.Name.ToString() is var nom && (nom.StartsWith("Vessie") || nom == "Voile") ? Membrane : n.StartsWith("Dur") ? HardMaterial() : c.SkinMaterial);
            }
        }
    }

    /// <summary>Retire le pied modelé avec le membre : l'extrémité est une pièce à part.</summary>
    static void StripFoot(Node3D foot)
    {
        if (foot is MeshInstance3D mi) mi.Mesh = null;
        foreach (var ch in foot.GetChildren().OfType<MeshInstance3D>().ToList()) { foot.RemoveChild(ch); ch.Free(); }
        if (foot.GetParent()?.GetNodeOrNull("FootD") is { } autre) { autre.GetParent().RemoveChild(autre); autre.Free(); }
    }

    /// <summary>Extrémité (pied ou main) taillée dans le modèle de membre de sa fiche : le nœud « Foot » ; à droite « FootD », si la bête n'a pas deux mains pareilles.</summary>
    static Node3D FootVisual(PartDef def, out Vector3 tip, bool droite = false)
    {
        tip = Vector3.Zero;
        var holder = new Node3D();
        var src = def.Model.Instantiate<Node3D>();
        if (src.FindChild("Foot", true, false) is Node3D foot)
        {
            if (foot.FindChild("FootTip", false, false) is Node3D t) tip = t.Position;
            if (droite && src.FindChild("FootD", true, false) is Node3D autre) foot = autre;
            if (foot is MeshInstance3D mi && mi.Mesh != null) holder.AddChild(new MeshInstance3D { Name = "Pied", Mesh = mi.Mesh });
            foreach (var ch in foot.GetChildren().OfType<MeshInstance3D>().ToList()) { foot.RemoveChild(ch); holder.AddChild(ch); }
        }
        src.Free();
        return holder;
    }

    /// <summary>Modèle d'une pièce seule, pour les vignettes : membre sans pied, ou pied seul.</summary>
    public static Node3D PreviewInstance(PartDef def)
    {
        if (def.Type is PartType.PiedAvant or PartType.PiedArriere) return FootVisual(def, out _);
        var inst = def.Model.Instantiate<Node3D>();
        if (def.Type is PartType.MembreAvant or PartType.MembreArriere && inst.FindChild("Foot", true, false) is Node3D)
            StripFoot((Node3D)inst.FindChild("Foot", true, false));
        return inst;
    }

    static readonly Dictionary<string, Vector3> _ankles = new();

    /// <summary>Centre de la cheville dessinée, vu depuis le nœud « Foot » du membre (ou du membre dont vient le pied).</summary>
    static Vector3 Ankle(PartDef def)
    {
        if (def?.Model == null) return Vector3.Zero;
        if (_ankles.TryGetValue(def.Id, out var known)) return known;
        var src = def.Model.Instantiate<Node3D>();
        var center = Vector3.Zero;
        if (src.FindChild("Lower", true, false) is MeshInstance3D { Mesh: not null } lower && src.FindChild("Foot", true, false) is Node3D foot)
        {
            var xf = PartValidator.RelativeTransform(foot, lower).AffineInverse();
            var pts = lower.Mesh.GetFaces().Select(v => xf * v).ToList();
            float low = pts.Min(p => p.Y), high = pts.Max(p => p.Y);
            var ring = pts.Where(p => p.Y < low + 0.2f * (high - low)).ToList();
            center = new Vector3((ring.Min(p => p.X) + ring.Max(p => p.X)) / 2f, 0, (ring.Min(p => p.Z) + ring.Max(p => p.Z)) / 2f);
        }
        src.Free();
        return _ankles[def.Id] = center;
    }

    /// <summary>Greffe les extrémités d'une paire de membres et déclare ceux-ci posés au sol ou portés.</summary>
    static void AttachFeet(Creature c, CreatureBlueprint bp, string legSlot, Node3D legL, Node3D legR)
    {
        string slot = Slots.FootOf(legSlot);
        var def = bp.Def(slot);
        bool souple = bp.Def(legSlot).Tentacule, nageoire = bp.Def(legSlot).Nageoire, has = !souple && !nageoire && def != null && def.Accepts(slot) && def.Model != null;   // ni nageoire ni bras souple n'a de pied
        bool grounded = bp.IsGrounded(legSlot) && !Pend(bp, legSlot);
        float scale = bp.ScaleOf(slot);
        var info = new AnchorInfo { Slot = slot, Occupied = has };
        foreach (var (leg, left) in new[] { (legL, true), (legR, false) })
        {
            if (leg == null) continue;
            if (bp.Def(legSlot).Nageoire) Prolonge(leg);
            if (souple) Charpente(leg);
            var foot = leg.FindChild("Foot", true, false) as Node3D;
            var tip = foot?.FindChild("FootTip", false, false) as Node3D;
            if (tip == null) continue;
            StripFoot(foot); bool pince = false;
            if (souple) { AddLeg(c, leg, legSlot == Slots.Avant, left, grounded, bp.Parts[legSlot].Rot); var faisceau = (grounded ? c.Legs : c.Arms)[^1]; Enfile(faisceau); faisceau.Raide = bp.Def(legSlot).Raide; continue; }
            if (left) info.Node = foot; else info.MirrorNode = foot;
            tip.Position = Vector3.Zero;
            if (has)
            {
                var piece = FootVisual(def, out var tipOffset, !left);
                piece.Name = left ? slot : slot + "_R";
                var turn = bp.RotOf(slot);
                // Une pince qui sert de pied se couche à plat, doigts devant, et porte sur sa paume : dressée, elle ferait une échasse.
                bool couche = pince = grounded && piece.FindChild("Volet*", true, false) != null; float pique = couche ? 0.9f * Mathf.Atan2(-tipOffset.Y, tipOffset.Z) : 0f;
                piece.Basis = new Basis(turn) * (couche ? new Basis(Vector3.Up, 0.15f - Mathf.Atan2(tipOffset.X, tipOffset.Z)) * new Basis(Vector3.Right, -pique) : Basis.Identity) * Basis.FromScale(Vector3.One * scale);
                piece.SetMeta("part_id", def.Id);
                ApplyMaterials(piece, c);
                // Cheville contre cheville : la patte écartée d'un crocodile ne finit pas sur l'axe de son articulation.
                var ankle = Ankle(bp.Def(legSlot)) - piece.Basis * Ankle(def);
                piece.Position = ankle;
                foot.AddChild(piece);
                c.Parts[piece.Name] = piece;
                tip.Position = turn * tipOffset * scale + new Vector3(0, ankle.Y, ankle.Z);
                if (couche) tip.Position = new Vector3(0, Lowest(piece), ankle.Z + 0.25f * tipOffset.Z * scale);
                // Pied tourné : le contact passe à son point le plus bas.
                if (bp.Parts[slot].Rot != Vector3.Zero)
                    tip.Position = new Vector3(tip.Position.X, Lowest(piece), tip.Position.Z);
            }
            AddLeg(c, leg, legSlot == Slots.Avant, left, grounded, bp.Parts[legSlot].Rot);
            if (pince && c.Legs.Count > 0 && c.Legs[^1].Root == leg) c.Legs[^1].Pince = true;
            if (!grounded && bp.Def(legSlot).Atrophie && c.Arms.Count > 0 && c.Arms[^1].Root == leg) c.Arms[^1].Replie = true;
            if (bp.Def(legSlot).Nageoire && c.Arms.Count > 0 && c.Arms[^1].Root == leg) { c.Fins.Add(c.Arms[^1]); c.Arms.RemoveAt(c.Arms.Count - 1); }
        }
        if (info.Node != null && !nageoire) c.Anchors.Add(info);
    }

    /// <summary>Une nageoire n'a pas de pied : on lui donne un bout, là où finit sa dernière partie.</summary>
    static void Prolonge(Node3D root)
    {
        if (root.FindChild("Foot", true, false) != null || root.FindChild("Lower", true, false) is not Node3D bas) return;
        var bout = new Vector3(0, -0.1f, 0); float loin = 0;
        if (bas is MeshInstance3D { Mesh: not null } m) foreach (var v in m.Mesh.GetFaces()) if (v.Length() > loin) { loin = v.Length(); bout = v; }
        var pied = new Node3D { Name = "Foot", Position = bout }; bas.AddChild(pied); pied.AddChild(new Node3D { Name = "FootTip" });
    }

    /// <summary>Un faisceau de bras n'a ni genou ni pied : on lui en donne d'imaginaires, qui portent le corps dans la marche commune.</summary>
    static void Charpente(Node3D root)
    {
        if (root.FindChild("Upper", true, false) != null) return;
        Vector3 pied = Vector3.Zero, bout = Vector3.Zero; int n = 0;
        for (; root.FindChild($"Os{n + 1}_0", true, false) is Node3D os; n++) { pied += os.Position; bout += (root.FindChild($"Os{n + 1}_4", true, false) as Node3D)?.Position ?? Vector3.Down; }
        if (n == 0) return;
        // L'appui part du côté où vont les bras.
        float vers = Mathf.Sign(bout.Z == 0 ? 1 : bout.Z);
        var haut = new Node3D { Name = "Upper", Position = pied / n }; var bas = new Node3D { Name = "Lower", Position = new Vector3(0, -0.2f, 0) };
        var foot = new Node3D { Name = "Foot", Position = new Vector3(0, -0.2f, 0.12f * vers) };
        root.AddChild(haut); haut.AddChild(bas); bas.AddChild(foot); foot.AddChild(new Node3D { Name = "FootTip" });
    }

    static readonly Dictionary<string, float[]> _rayons = new();

    /// <summary>Relève les chaînes d'os des bras d'un faisceau.</summary>
    static void Enfile(LegRig l)
    {
        for (int k = 1; l.Root.FindChild($"Bras{k}", true, false) is MeshInstance3D chair; k++)
        {
            var os = new List<Node3D>();
            while (l.Root.FindChild($"Os{k}_{os.Count}", true, false) is Node3D o) os.Add(o);
            if (os.Count < 5) continue;
            var t = new Tentacule { Membre = l, Chair = chair, Os = os.ToArray(), Pas = os.Skip(1).Select(o => o.Position).ToArray(), Rayon = new float[os.Count] };
            // Rayon à chaque articulation : écart des sommets voisins à l'axe du bras. Relu sur le modèle une seule fois, un geste le demande à chaque image.
            string cle = $"{l.Root.GetMeta("part_id")}/{k}"; if (_rayons.TryGetValue(cle, out var deja)) { t.Rayon = (float[])deja.Clone(); l.Bras.Add(t); continue; }
            var ou = os.Select(o => PartValidator.RelativeTransform(o, l.Root).Origin - chair.Position).ToArray(); var d = os.Select(_ => new List<float>()).ToArray();
            foreach (var v in Surface.Flesh(chair.Mesh)) { int m = 0; for (int i = 1; i < ou.Length; i++) if (v.DistanceSquaredTo(ou[i]) < v.DistanceSquaredTo(ou[m])) m = i; var axe = (ou[Mathf.Min(m + 1, ou.Length - 1)] - ou[Mathf.Max(m - 1, 0)]).Normalized(); d[m].Add((v - ou[m]).Cross(axe).Length()); }
            for (int i = 0; i < d.Length; i++) { d[i].Sort(); t.Rayon[i] = d[i].Count > 0 ? d[i][d[i].Count / 2] : i > 0 ? t.Rayon[i - 1] : 0.05f; }
            _rayons[cle] = (float[])t.Rayon.Clone();
            l.Bras.Add(t);
        }
    }

    static void AddLeg(Creature c, Node3D root, bool front, bool left, bool grounded, Vector3 rot)
    {
        var upper = root.FindChild("Upper", true, false) as Node3D;
        var lower = upper?.FindChild("Lower", false, false) as Node3D;
        var foot = lower?.FindChild("Foot", false, false) as Node3D;
        var tip = foot?.FindChild("FootTip", false, false) as Node3D;
        if (tip == null) return;
        var leg = new LegRig
        {
            Root = root, Upper = upper, Lower = lower, Foot = foot, Tip = tip, Front = front, Left = left,
            Knee = lower.Position, Ankle = foot.Position, TipOffset = tip.Position, Mirror = left ? 1f : -1f,
        };
        // Sens de pliage : décalage du genou par rapport à la droite hanche → cheville, sinon défaut du type.
        var hipToAnkle = leg.Knee + leg.Ankle;
        float t = Mathf.Abs(hipToAnkle.Y) > 1e-4f ? leg.Knee.Y / hipToAnkle.Y : 0.5f;
        float kneeOff = leg.Knee.Z - hipToAnkle.Z * t;
        leg.BendSign = Mathf.Abs(kneeOff) > 0.01f ? Mathf.Sign(kneeOff) : (front ? -1f : 1f);
        var large = leg.Knee - hipToAnkle * (leg.Knee.Dot(hipToAnkle) / hipToAnkle.LengthSquared());
        if (Mathf.Abs(large.X) > 0.06f) leg.Pole = large.Normalized();
        // Un membre d'appui ne peut pas viser le ciel : son écart est borné. Un bras porté est libre.
        if (grounded) rot = new Vector3(Mathf.Clamp(rot.X, -50, 50), Mathf.Clamp(rot.Y, -60, 60), Mathf.Clamp(rot.Z, -45, 45));
        leg.Aim = Basis.FromEuler(rot * (Mathf.Pi / 180f)).GetRotationQuaternion();
        leg.Yaw = Mathf.DegToRad(rot.Y);
        (grounded ? c.Legs : c.Arms).Add(leg);
    }

    /// <summary>Hauteur du point le plus bas d'une pièce, dans le repère de son parent.</summary>
    static float Lowest(Node3D piece)
    {
        float low = float.MaxValue;
        foreach (var m in SeamFuser.OwnMeshes(piece))
        {
            var xf = piece.Transform * PartValidator.RelativeTransform(m, piece);
            foreach (var v in m.Mesh.GetFaces()) low = Mathf.Min(low, (xf * v).Y);
        }
        return low == float.MaxValue ? 0f : low;
    }

    static ShaderMaterial MakeSkin(CreatureBlueprint bp)
    {
        _skinShader ??= GD.Load<Shader>("res://shaders/peau.gdshader");
        var mat = new ShaderMaterial { Shader = _skinShader };
        ApplySkin(mat, bp);
        return mat;
    }

    public static void ApplySkin(ShaderMaterial mat, CreatureBlueprint bp)
    {
        ApplyTint(mat, bp.Tint, bp.Skin);
    }

    /// <summary>Peau, zones nues (ventre, museau, visage, mains) et crins : trois tons tirés d'une seule teinte.</summary>
    public static void ApplyTint(ShaderMaterial mat, Color tint, string skin)
    {
        skin = NormalizeSkin(skin);
        var (nue, part) = skin switch
        {
            "crocodile" => (new Color(0.50f, 0.45f, 0.30f), 0.55f),
            "chimpanze" => (new Color(0.36f, 0.28f, 0.235f), 0.78f),
            "cheval" => (new Color(0.50f, 0.45f, 0.38f), 0.62f),
            "dromadaire" => (new Color(0.56f, 0.48f, 0.37f), 0.40f),
            _ => (new Color(0.40f, 0.31f, 0.24f), 0.30f),
        };
        mat.SetShaderParameter("naturel", skin == "naturelle" ? 1f : 0f);
        mat.SetShaderParameter("tint", tint);
        mat.SetShaderParameter("tint_nue", tint.Lerp(nue, part));
        mat.SetShaderParameter("tint_crins", tint.Darkened(skin == "chimpanze" ? 0.2f : skin == "cheval" ? 0.55f : 0.42f));
        mat.SetShaderParameter("pattern", System.Math.Max(0, System.Array.IndexOf(Patterns, skin)));
    }

    static ShaderMaterial _membrane;
    /// <summary>Peau translucide d'une vessie, la même pour toutes : la paroi du fond, puis celle de devant.</summary>
    internal static ShaderMaterial Membrane => _membrane ??= new ShaderMaterial
    {
        Shader = GD.Load<Shader>("res://shaders/vessie_fond.gdshader"), NextPass = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/vessie.gdshader"), RenderPriority = 1 },
    };

    /// <summary>Lecture seule : possible hors du fil du jeu.</summary>
    internal static Material MembraneFaite => _membrane;
    internal static bool EstMembrane(Material m) => m != null && m == _membrane;

    static StandardMaterial3D HardMaterial() => _hardMaterial ??= new StandardMaterial3D
    {
        VertexColorUseAsAlbedo = true, VertexColorIsSrgb = false, Roughness = 0.55f, MetallicSpecular = 0.4f,
    };

    /// <summary>Mesures géométriques en posture debout.</summary>
    static void Measure(Creature c)
    {
        c.Walker.ApplyRestPose();
        var inv = Transform3D.Identity;   // la créature n'est pas encore dans l'arbre : on cumule à la main
        Aabb? box = null;
        foreach (var m in c.Meshes())
        {
            if (m.Mesh == null) continue;
            var b = PartValidator.RelativeTransform(m, c) * m.GetAabb();
            box = box == null ? b : box.Value.Merge(b);
        }
        if (box is { } bb)
        {
            c.TopHeight = bb.End.Y;
            c.BodyLength = bb.Size.Z;
            c.BodyWidth = bb.Size.X;
        }
        c.StandHeight = c.BodyPivot.Position.Y;
        Node3D mouthRef = c.Jaw ?? c.Head;
        c.MouthHeight = mouthRef != null ? PartValidator.RelativeTransform(mouthRef, c).Origin.Y : c.StandHeight;
        c.LegLength = c.Legs.Count > 0 ? c.Legs.Average(l => l.RestDrop) : 0.5f;
        var arms = c.Legs.Concat(c.Arms).Where(l => l.Rang == 0).ToList();
        c.ArmLength = arms.Count > 0 ? arms.Average(l => l.Allonge) : 0f;
        MeasureBalance(c);
    }

    /// <summary>Position avant-arrière du centre de masse : poids des fiches au centre de chaque pièce.</summary>
    public static float CentreOfMass(Creature c)
    {
        float mass = 0, sum = 0;
        foreach (var (key, node) in c.Parts)
        {
            string slot = key.EndsWith("_R") ? key[..^2] : key;
            var def = c.Blueprint.Def(slot);
            if (def == null) continue;
            Aabb? box = null;
            foreach (var m in SeamFuser.OwnMeshes(node))
            {
                var b = PartValidator.RelativeTransform(m, c) * m.GetAabb();
                box = box == null ? b : box.Value.Merge(b);
            }
            if (box is not { } bb) continue;
            float w = def.Weight * CreatureStats.Masse(c.Blueprint.ScaleOf(slot));
            mass += w; sum += w * bb.GetCenter().Z;
        }
        return mass > 0 ? sum / mass : 0f;
    }

    /// <summary>Centre de masse comparé à la zone d'appui, pieds en position de repos.</summary>
    static void MeasureBalance(Creature c)
    {
        if (c.Legs.Count == 0) return;
        float min = float.MaxValue, max = float.MinValue, com = CentreOfMass(c);
        foreach (var l in c.Legs)
        {
            float z = PartValidator.RelativeTransform(l.Tip, c).Origin.Z, half = 0.09f * l.Scale;
            min = Mathf.Min(min, z - half); max = Mathf.Max(max, z + half);
        }
        if (c.Walker != null) foreach (var a in c.Walker.AppuisNageoires) { min = Mathf.Min(min, a.Z); max = Mathf.Max(max, a.Z); }
        c.Balance = com - (min + max) * 0.5f;
        // Une longue queue souple traîne au sol et porte son propre poids : elle sert d'appui.
        if (c.QueueSouple) min = Mathf.Min(min, PartValidator.RelativeTransform(c.TailSegments[^1], c).Origin.Z);
        c.BalanceMargin = Mathf.Min(com - min, max - com); if (c.Affalee) c.BalanceMargin = Mathf.Max(c.BalanceMargin, 0f);   // au pire, la poitrine repose au sol
    }
}
