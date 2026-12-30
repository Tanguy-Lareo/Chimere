using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Raccords entre animaux de gabarits différents. Une pièce dessinée pour un corps ne tombe pas juste sur un autre : sa racine dépasse en
/// disque, ou sort d'un moignon plat. Ici les deux bords se rejoignent : la racine prend la section du tronc, un tronc coupé net s'affine
/// vers la pièce, une plaque de dos épouse le dos qui la porte, une petite nageoire ressort du flanc. Un animal pur n'est jamais touché.
/// </summary>
public static partial class CreatureAssembler
{
    /// <summary>Ce qui entoure une ancre, mesuré dans une tranche : demi-largeur, hauteur au-dessus, profondeur au-dessous.</summary>
    readonly record struct Bord(float Large, float Haut, float Bas)
    {
        public float Gros => 0.5f * (Large + 0.5f * (Haut + Bas));
        public static Bord operator *(Bord b, float k) => new(b.Large * k, b.Haut * k, b.Bas * k);
        /// <summary>Coupe franche des triangles autour de l'ancre : les grandes facettes comptent, même sans sommet dans la tranche.</summary>
        public static Bord De(IReadOnlyList<Vector3> tri)
        {
            float x = 0, h = 0, b = 0;
            foreach (float z in new[] { -0.05f, -0.02f, 0.02f, 0.05f })
                for (int t = 0; t + 2 < tri.Count; t += 3) for (int i = 0; i < 3; i++)
                {
                    Vector3 p = tri[t + i], q = tri[t + (i + 1) % 3]; if (p.Z < z == q.Z < z) continue;
                    var c = p.Lerp(q, (z - p.Z) / (q.Z - p.Z)); x = Mathf.Max(x, Mathf.Abs(c.X)); h = Mathf.Max(h, c.Y); b = Mathf.Max(b, -c.Y);
                }
            return new(x, h, b);
        }
    }

    static readonly Dictionary<(string, string), Bord> _bords = new();

    /// <summary>Bord d'un tronc à l'une de ses ancres (« queue », « cou »), ou racine de la pièce d'un animal à cet emplacement ; tailles d'origine.</summary>
    static Bord BordDe(string id, string ancre)
    {
        lock (_bords) if (_bords.TryGetValue((id, ancre), out var v)) return v;
        Bord r = default;
        if (PartRegistry.Get(id)?.Model?.Instantiate<Node3D>() is { } n)
        {
            var o = ancre != null && n.FindChild("Anchor_" + ancre, true, false) is Node3D a ? PartValidator.RelativeTransform(a, n).Origin : Vector3.Zero;
            var meshes = SeamFuser.OwnMeshes(n); if (ancre == null) meshes = meshes.Take(1);
            var p = meshes.SelectMany(m => { var xf = PartValidator.RelativeTransform(m, n); return Surface.Flesh(m.Mesh).Select(q => xf * q - o); }).ToList();
            r = Bord.De(p); n.Free();
        }
        lock (_bords) return _bords[(id, ancre)] = r;
    }

    /// <summary>Taille qu'aura une pièce au bout du tronc, rapportée au tronc.</summary>
    static float TailleSur(CreatureBlueprint bp, string slot) =>
        bp.ScaleOf(slot) / Mathf.Max(0.05f, bp.ScaleOf(Slots.Corps)) * (slot is Slots.Cou or Slots.Tete ? Accorde(slot, bp.Def(slot), bp.Def(Slots.Corps)) : 1f);

    /// <summary>
    /// Bord du tronc tel qu'il se présente à une pièce étrangère. Un tronc coupé net (requin, crocodile) attend une pièce aussi grosse que
    /// lui : devant une plus fine il s'affine, sinon il resterait un moignon. « Net » dit s'il est de ceux-là.
    /// </summary>
    static (Bord bord, float k, bool net) Bout(CreatureBlueprint bp, string slot)
    {
        // Sans cou, c'est la tête qui se présente au bout du tronc.
        string pose = slot == Slots.Cou && bp.Def(slot) == null ? Slots.Tete : slot;
        var corps = bp.Def(Slots.Corps); var piece = bp.Def(pose); if (corps == null || piece?.Model == null || corps.Animal == piece.Animal) return (default, 1f, false);
        var b = BordDe(corps.Id, slot); float a = BordDe(piece.Id, null).Gros * TailleSur(bp, pose), natif = BordDe($"{corps.Animal}_{pose}", null).Gros;
        if (b.Gros < 0.01f || a < 0.005f) return (default, 1f, false);
        bool net = natif > 0.78f * b.Gros; float k = net && a < 0.9f * b.Gros ? Mathf.Max(0.40f, Mathf.Snapped(Mathf.Pow(a / b.Gros, 0.75f), 0.02f)) : 1f;
        return (b * k, k, net);
    }

    /// <summary>Affinage du tronc vers une pièce plus fine que lui, dans le repère du corps avant qu'il ne plie ; null s'il n'y a rien à faire.</summary>
    static System.Func<Vector3, Vector3> Affinage(CreatureBlueprint bp, Node3D body, string slot, out string cle)
    {
        var (b, bout, net) = Bout(bp, slot); float k = net ? bout : 1f, brut = b.Gros / bout;
        // Tête bien trop petite : le tronc se resserre avec la racine du cou, même entre pièces d’un même animal.
        if (slot == Slots.Cou && Mathf.Snapped(Resserre(bp), 0.02f) is < 0.95f and var serre) { k = Mathf.Min(k, serre); brut = BordDe(bp.Def(Slots.Corps).Id, slot).Gros; }
        cle = $"{slot} {k:0.00}"; if (k > 0.95f || body.FindChild("Anchor_" + slot, true, false) is not Node3D ancre) return null;
        Transform3D Repos(Node3D a) => a.HasMeta("rest") ? a.GetMeta("rest").AsTransform3D() : a.Transform;
        var o = Repos(ancre).Origin; float sens = slot == Slots.Queue ? -1f : 1f, gros = brut, loin = 2.2f * gros;
        // Jamais plus loin que les pattes, sauf si elles touchent le bout (nageoires pelviennes) : elles suivent alors le mouvement.
        if (body.FindChild(slot == Slots.Queue ? "Anchor_arriere_L" : "Anchor_avant_L", true, false) is Node3D patte && sens * (o.Z - Repos(patte).Origin.Z) is var d && d > 0.5f * gros) loin = Mathf.Min(loin, d);
        // Sans cou pour adoucir la pente, une petite tête sortirait d’un mur : l’affinage court plus loin, les pattes suivent.
        if (slot == Slots.Cou && bp.Def(slot) == null) loin = Mathf.Max(loin, 1.8f * gros * Mathf.Clamp((0.9f - k) / 0.4f, 0f, 1f));
        return v => { float t = Mathf.SmoothStep(0f, 1f, 1f + sens * (v.Z - o.Z) / loin), e = Mathf.Lerp(1f, k, t); return new Vector3(o.X + (v.X - o.X) * e, o.Y + (v.Y - o.Y) * e, v.Z); };
    }

    static void Affine(Node3D piece, Transform3D pose, System.Func<Vector3, Vector3> vers, string nom)
    {
        int i = 0;
        foreach (var m in SeamFuser.OwnMeshes(piece).ToList())
        {
            var cle = (SoftNormals.Cle(m.Mesh), $"affine {nom}", i++);
            if (cle.Item1 == "" || !_fitted.TryGetValue(cle, out var mesh))
            {
                var xf = pose * PartValidator.RelativeTransform(m, piece); var retour = xf.AffineInverse();
                mesh = SoftNormals.Nomme(SpineCurve.Warp(m.Mesh, v => retour * vers(xf * v)), $"{cle}"); if (cle.Item1 != "") _fitted[cle] = mesh;
            }
            m.Mesh = mesh;
        }
    }

    /// <summary>Affine un tronc coupé net vers la queue ou le cou plus fin qu'il porte, ancres comprises. Avant que le corps ne se plie.</summary>
    static void AffineTronc(CreatureBlueprint bp, Node3D body)
    {
        foreach (string slot in new[] { Slots.Queue, Slots.Cou })
        {
            if (Affinage(bp, body, slot, out string cle) is not { } vers) continue;
            Affine(body, Transform3D.Identity, vers, cle);
            foreach (var a in OwnAnchors(body)) if (a.Name != "Anchor_" + slot) a.Position = vers(a.Position);
        }
    }

    /// <summary>La crête ou les plaques du dos suivent le tronc qui s'affine : sinon elles pendent en auvent au-dessus de la croupe.</summary>
    static void SuitTronc(CreatureBlueprint bp, Node3D body, Node3D anchor, Node3D inst, PartDef def)
    {
        if (def.Category is "voile" or "vessie" || inst.FindChild("Aile_L", true, false) != null) return;
        var ancre = anchor.HasMeta("rest") ? anchor.GetMeta("rest").AsTransform3D() : anchor.Transform; var vers = new List<(System.Func<Vector3, Vector3> f, string cle)>();
        foreach (string slot in new[] { Slots.Queue, Slots.Cou }) if (Affinage(bp, body, slot, out string cle) is { } f) vers.Add((f, cle));
        if (vers.Count == 0) return;
        // L'ancre du dos a déjà suivi : la pièce part de son ancienne place, que rend le mouvement inverse au bord du dos.
        var pose = ancre * PartValidator.RelativeTransform(inst, anchor); var retourAncre = ancre.Origin;
        foreach (var (f, cle) in vers) Affine(inst, pose, v => f(v) - (f(retourAncre) - retourAncre), $"{cle} {bp.Def(Slots.Corps).Animal} {inst.Scale.X:0.00} {inst.Scale.Z:0.00}");
    }

    /// <summary>
    /// Accorde la racine d'une queue à segments, ou d'un cou, au bord du tronc : ce qui dépasse rentre dans le rang, ce qui flotte dans un
    /// moignon s'évase. L'effet s'éteint sur le premier tiers de la pièce.
    /// </summary>
    static void AccordeRacine(CreatureBlueprint bp, string slot, Node3D piece, IReadOnlyList<Vector3> axe, float part)
    {
        var (b, _, net) = Bout(bp, slot); if (b.Gros < 0.01f) return;
        var a = BordDe(bp.Def(slot).Id, null) * TailleSur(bp, slot); var d0 = (axe[1] - axe[0]).Normalized(); if (Mathf.Abs(d0.Z) < 0.6f) return;   // cou dressé : sa racine ne regarde pas le bout du tronc
        float F(float tronc, float racine)
        {
            if (racine < 0.005f) return 1f;
            float f = tronc / racine; f = f < 1f ? Mathf.Max(0.30f, 1.06f * f) : net ? Mathf.Min(2.0f, f) : 1f; return Mathf.Abs(f - 1f) < 0.08f ? 1f : Mathf.Snapped(Mathf.Min(f, net ? 2f : 1f), 0.04f);
        }
        float fx = F(b.Large, a.Large), fh = F(b.Haut, a.Haut), fb = F(b.Bas, a.Bas); if (fx == 1f && fh == 1f && fb == 1f) return;
        float total = 0; for (int i = 0; i + 1 < axe.Count; i++) total += axe[i].DistanceTo(axe[i + 1]); float loin = part * total * (1f + 1.3f * (1f - Mathf.Min(1f, Mathf.Min(fx, 0.5f * (fh + fb)))));   // plus elle rétrécit, plus elle s'étale
        Vector3 Vers(Vector3 p)
        {
            float mieux = float.MaxValue, s = 0, long_ = 0; var q = axe[0]; var dir = d0;
            for (int i = 0; i + 1 < axe.Count; i++)
            {
                var d = axe[i + 1] - axe[i]; float l = d.Length(); if (l < 1e-5f) continue;
                float f = Mathf.Clamp((p - axe[i]).Dot(d) / (l * l), i == 0 ? -1f : 0f, 1f); var c = axe[i] + d * f; float e2 = p.DistanceSquaredTo(c); if (e2 < mieux) { mieux = e2; q = c; s = long_ + f * l; dir = d / l; } long_ += l;
            }
            float t = 1f - Mathf.SmoothStep(0f, loin, s); if (t <= 0f) return p;
            var droite = Vector3.Right; var haut = dir.Cross(droite); if (haut.Y < 0) haut = -haut; haut = haut.Normalized();
            var o = p - q; float x = o.X, y = o.Dot(haut), z = o.Dot(dir);
            return q + dir * z + droite * x * Mathf.Lerp(1f, fx, t) + haut * y * Mathf.Lerp(1f, y > 0 ? fh : fb, t);
        }
        int n = 0;
        foreach (var m in SeamFuser.OwnMeshes(piece).ToList())
        {
            var cle = (SoftNormals.Cle(m.Mesh), $"racine {fx:0.00} {fh:0.00} {fb:0.00} {part:0.00}", n++);
            if (cle.Item1 == "" || !_fitted.TryGetValue(cle, out var mesh))
            {
                var xf = PartValidator.RelativeTransform(m, piece); var retour = xf.AffineInverse();
                mesh = SoftNormals.Nomme(SpineCurve.Warp(m.Mesh, v => retour * Vers(xf * v)), $"{cle}"); if (cle.Item1 != "") _fitted[cle] = mesh;
            }
            m.Mesh = mesh;
        }
    }

    // ------------------------------------------------------------------ dos

    /// <summary>Dessus d'un tronc autour de l'ancre de son dos : hauteur en chaque point, demi-largeur, épaisseur.</summary>
    class Dessus
    {
        const int Nx = 9, Nz = 24; public float X, Z0, Z1, Epais; public Basis Pose = Basis.Identity; readonly float[,] _h = new float[Nx, Nz];
        public Dessus(Vector3[] chair)
        {
            X = chair.Max(p => Mathf.Abs(p.X)); Z0 = chair.Min(p => p.Z); Z1 = chair.Max(p => p.Z); Epais = chair.Max(p => p.Y) - chair.Min(p => p.Y);
            for (int j = 0; j < Nz; j++) for (int i = 0; i < Nx; i++) _h[i, j] = float.MinValue;
            for (int t = 0; t + 2 < chair.Length; t += 3)
            {
                Vector3 a = chair[t], b = chair[t + 1], c = chair[t + 2]; float det = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z); if (Mathf.Abs(det) < 1e-9f) continue;
                for (int j = 0; j < Nz; j++) for (int i = 0; i < Nx; i++)
                {
                    float x = 0.8f * X * i / (Nx - 1), z = Mathf.Lerp(Z0, Z1, (j + 0.5f) / Nz), u = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / det, v = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / det;
                    if (u >= -0.01f && v >= -0.01f && u + v <= 1.01f) _h[i, j] = Mathf.Max(_h[i, j], u * a.Y + v * b.Y + (1 - u - v) * c.Y);
                }
            }
            // Hors du tronc (bouts plus étroits), la hauteur du point le plus proche vers l'axe, puis vers le milieu.
            for (int j = 0; j < Nz; j++) for (int i = 1; i < Nx; i++) if (_h[i, j] == float.MinValue) _h[i, j] = _h[i - 1, j];
            for (int j = Nz / 2; j < Nz; j++) for (int i = 0; i < Nx; i++) if (_h[i, j] == float.MinValue) _h[i, j] = _h[i, j - 1];
            for (int j = Nz / 2 - 1; j >= 0; j--) for (int i = 0; i < Nx; i++) if (_h[i, j] == float.MinValue) _h[i, j] = _h[i, j + 1];
        }
        public float H(float x, float z)
        {
            float u = Mathf.Clamp(Mathf.Abs(x) / Mathf.Max(1e-4f, 0.8f * X), 0, 1) * (Nx - 1), v = Mathf.Clamp((z - Z0) / Mathf.Max(1e-4f, Z1 - Z0) * Nz - 0.5f, 0, Nz - 1);
            int i = Mathf.Min((int)u, Nx - 2), j = Mathf.Min((int)v, Nz - 2); return Mathf.Lerp(Mathf.Lerp(_h[i, j], _h[i + 1, j], u - i), Mathf.Lerp(_h[i, j + 1], _h[i + 1, j + 1], u - i), v - j);
        }
    }

    static readonly Dictionary<string, Dessus> _dessus = new();
    static Dessus DessusDe(string animal)
    {
        lock (_dessus) if (_dessus.TryGetValue(animal, out var d)) return d;
        Dessus r = null;
        if (PartRegistry.Get($"{animal}_{Slots.Corps}")?.Model?.Instantiate<Node3D>() is { } n)
        {
            // Dans le repère de l'ancre : le dos d'un hippocampe est debout.
            var vers = n.FindChild("Anchor_" + Slots.Dos, true, false) is Node3D a ? PartValidator.RelativeTransform(a, n).AffineInverse() : Transform3D.Identity;
            var chair = SeamFuser.OwnMeshes(n).SelectMany(m => { var xf = vers * PartValidator.RelativeTransform(m, n); return Surface.Flesh(m.Mesh).Select(v => xf * v); }).ToArray(); n.Free();
            if (chair.Length > 0)
            {
                // Tronc debout (hippocampe) : son dos se lit couché, et la pièce pivotera pour courir le long de l'échine.
                float haut = chair.Max(v => v.Y) - chair.Min(v => v.Y), long_ = chair.Max(v => v.Z) - chair.Min(v => v.Z);
                var pose = haut > 1.4f * long_ ? new Basis(Vector3.Right, -0.5f * Mathf.Pi) : Basis.Identity; var couche = pose.Inverse();
                r = new Dessus(chair.Select(v => couche * v).ToArray()) { Pose = pose };
            }
        }
        lock (_dessus) return _dessus[animal] = r;
    }

    /// <summary>
    /// Une pièce de dos venue d'ailleurs épouse le dos qui la porte : chaque point garde sa hauteur au-dessus de la peau, pas au-dessus du dos
    /// d'origine. Son pied ne déborde pas des flancs et ne ressort pas sous le ventre, quelle que soit sa taille.
    /// </summary>
    static void EpouseDos(Node3D anchor, Node3D inst, PartDef def, PartDef corps)
    {
        if (corps == null || def.Category is "carapace" or "voile" or "vessie" || inst.FindChild("Aile_L", true, false) != null) return;
        var s = PartValidator.RelativeTransform(inst, anchor).Basis.Scale; bool natif = def.Animal == corps.Animal; if (natif && s.Y <= 1.001f) return;
        if (DessusDe(corps.Animal) is not { } ici || DessusDe(def.Animal) is not { } la) return;
        var couche = la.Pose.Inverse();   // tout se lit dos couché, puis se pose comme le tronc se tient
        var p = SeamFuser.OwnMeshes(inst).SelectMany(m => { var xf = new Transform3D(couche, Vector3.Zero) * PartValidator.RelativeTransform(m, inst); return m.Mesh.GetFaces().Select(v => xf * v); }).ToList(); if (p.Count == 0) return;
        float large = p.Max(v => Mathf.Abs(v.X)) * s.X, bas = -p.Min(v => v.Y - (natif ? 0 : la.H(v.X, v.Z))) * s.Y;
        float kx = Mathf.Clamp(0.88f * ici.X / Mathf.Max(0.01f, large), 0.35f, 1f), kb = bas > 0.02f ? Mathf.Clamp(0.45f * ici.Epais / bas, 0.2f, 1f) : 1f; int i = 0;
        foreach (var m in SeamFuser.OwnMeshes(inst).ToList())
        {
            var cle = (SoftNormals.Cle(m.Mesh), $"dos {corps.Animal} {s.X:0.00} {s.Y:0.00} {s.Z:0.00}", i++);
            if (cle.Item1 == "" || !_fitted.TryGetValue(cle, out var mesh))
            {
                var xf = PartValidator.RelativeTransform(m, inst); var retour = xf.AffineInverse();
                mesh = SoftNormals.Nomme(SpineCurve.Warp(m.Mesh, v =>
                {
                    var q = couche * (xf * v); float h = q.Y - la.H(q.X, q.Z); if (h < 0) h *= kb;   // hauteur au-dessus de sa peau d'origine
                    return retour * new Vector3(q.X * kx, h + Mathf.Clamp(ici.H(q.X * kx * s.X, q.Z * s.Z), -0.45f * ici.Epais, 0.3f * ici.Epais) / s.Y, q.Z);
                }), $"{cle}"); if (cle.Item1 != "") _fitted[cle] = mesh;
            }
            m.Mesh = mesh;
        }
        if (ici.Pose != Basis.Identity) inst.Basis = ici.Pose * inst.Basis;
    }

    // ------------------------------------------------------------------ nageoires

    /// <summary>Longueur d'une nageoire, de son attache à son point le plus loin.</summary>
    static float Envergure(LegRig l, Node3D pivot)
    {
        var o = PartValidator.RelativeTransform(l.Root, pivot) * l.Upper.Position;
        return new[] { l.Upper, l.Lower, l.Foot }.Distinct().SelectMany(SeamFuser.OwnMeshes).Distinct().SelectMany(m => { var xf = PartValidator.RelativeTransform(m, pivot); return m.Mesh.GetFaces().Select(v => (xf * v).DistanceTo(o)); }).DefaultIfEmpty(1f).Max();
    }

    /// <summary>Une petite nageoire sur un gros corps se noierait dans le flanc : elle grandit un peu, et sa racine rejoint la surface.</summary>
    static void SortNageoires(Creature c, CreatureBlueprint bp, Node3D body)
    {
        Vector3[] chair = null;
        foreach (var l in c.Fins)
        {
            string slot = Slots.Membres[l.Rang]; var def = bp.Def(slot); if (l.Souple || def == null || def.Animal == bp.Def(Slots.Corps)?.Animal) continue;
            chair ??= SeamFuser.OwnMeshes(body).SelectMany(m => { var xf = PartValidator.RelativeTransform(m, c.BodyPivot); return m.Mesh.GetFaces().Select(v => xf * v); }).ToArray();   // poil et plumes compris
            float k = Mathf.Min(1.8f, MatchWings(def, bp.Def(Slots.Corps)));
            // Une palme de phoque sous un bison reste une palme qui porte : sa lame fait près de la moitié du tronc. La taille voulue par le joueur s'y ajoute.
            float voulu = Mathf.Max(0.05f, bp.ScaleOf(slot) / Mathf.Max(0.05f, bp.ScaleOf(Slots.Corps)));
            k = Mathf.Max(k, Mathf.Min(2.6f, 0.46f * (chair.Max(v => v.Z) - chair.Min(v => v.Z)) * voulu / Mathf.Max(0.05f, Envergure(l, c.BodyPivot)))); if (k > 1.02f) l.Root.Basis = l.Root.Basis.Scaled(Vector3.One * k);
            // De combien ses points s'enfoncent sous le flanc : une nageoire couchée vers l'arrière y disparaît tout entière.
            float cote = (PartValidator.RelativeTransform(l.Root, c.BodyPivot) * l.Upper.Position).X < 0 ? -1f : 1f;
            float Flanc(Vector3 o)
            {
            float flanc = 0f;
            for (int t = 0; t + 2 < chair.Length; t += 3)
            {
                Vector3 a = chair[t], b = chair[t + 1], d = chair[t + 2]; if (a.X * cote < 0) continue;
                float det = (b.Z - d.Z) * (a.Y - d.Y) + (d.Y - b.Y) * (a.Z - d.Z); if (Mathf.Abs(det) < 1e-9f) continue;
                float u = ((b.Z - d.Z) * (o.Y - d.Y) + (d.Y - b.Y) * (o.Z - d.Z)) / det, v = ((d.Z - a.Z) * (o.Y - d.Y) + (a.Y - d.Y) * (o.Z - d.Z)) / det;
                if (u >= 0 && v >= 0 && u + v <= 1) flanc = Mathf.Max(flanc, Mathf.Abs(u * a.X + v * b.X + (1 - u - v) * d.X));
            }
            return flanc;
            }
            var lame = new[] { l.Upper, l.Lower, l.Foot }.Distinct().SelectMany(SeamFuser.OwnMeshes).Distinct().SelectMany(m => { var xf = PartValidator.RelativeTransform(m, c.BodyPivot); return m.Mesh.GetFaces().Select(v => xf * v); }).ToList(); if (lame.Count == 0) continue;
            var fond = Enumerable.Range(0, 40).Select(i => lame[i * (lame.Count - 1) / 39]).Select(p => Flanc(p) - p.X * cote).OrderBy(d => d).ToList(); float dedans = fond[28]; if (dedans <= 0) continue;   // plus des deux tiers doivent rester dehors
            l.Root.Position += PartValidator.RelativeTransform(l.Root.GetParent<Node3D>(), c.BodyPivot).Basis.Inverse() * new Vector3(cote * Mathf.Min(dedans, 0.12f), 0, 0);
        }
    }
}
