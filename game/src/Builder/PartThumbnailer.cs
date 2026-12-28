using Action = System.Action<Godot.Texture2D>;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.BuilderUi;

/// <summary>
/// Vignettes 3D des pièces : chaque pièce est rendue une fois dans un SubViewport isolé,
/// puis gardée en ImageTexture (le cache survit aux changements de scène) et sur le disque (il survit au jeu).
/// </summary>
public partial class PartThumbnailer : Node
{
    public const int Size = 256;
    static readonly Dictionary<string, ImageTexture> Cache = new();

    /// <summary>Une vignette demandée : une pièce, ou un animal entier si « Def » est nul.</summary>
    record Cas(string Id, PartDef Def, string Animal, Control Ou, Action Done) { public bool PasSurDisque; }
    readonly List<Cas> _queue = new();
    SubViewport _vp;
    Camera3D _cam;
    Node3D _holder;
    ShaderMaterial _skin;
    StandardMaterial3D _hard;
    Cas _current;
    int _wait;

    public override void _Ready()
    {
        if (DisplayServer.GetName() == "headless") SetProcess(false);   // sans affichage, aucune image à prendre
        _vp = new SubViewport
        {
            Size = new Vector2I(Size, Size), OwnWorld3D = true, TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa3D = Viewport.Msaa.Msaa4X,
        };
        AddChild(_vp);
        var env = new Environment
        {
            BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0),
            AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.45f, 0.5f, 0.58f),
            AmbientLightEnergy = 0.4f, TonemapMode = Environment.ToneMapper.Filmic,
        };
        _cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Environment = env, Near = 0.05f, Far = 50f };
        _vp.AddChild(_cam);
        var light = new DirectionalLight3D { LightColor = new Color(0.9f, 0.93f, 1f), LightEnergy = 1.15f };
        _vp.AddChild(light);
        light.RotationDegrees = new Vector3(-35, 140, 0);
        _holder = new Node3D();
        _vp.AddChild(_holder);

        _skin = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/peau.gdshader") };
        Creatures.CreatureAssembler.ApplyTint(_skin, new Color(0.42f, 0.40f, 0.36f), "naturelle");
        _hard = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = false, Roughness = 0.55f };
    }

    /// <summary>Liste défilante : ce qu'elle montre passe d'abord.</summary>
    public ScrollContainer Fenetre;

    /// <summary>Demande la vignette d'une pièce pour « ou » ; « done » est appelé tout de suite si elle est en cache.</summary>
    public void Request(PartDef def, Control ou, Action done) { if (def.Model != null) Demande(new Cas(def.Id, def, null, ou, done)); }

    /// <summary>Demande la vignette d'un animal entier.</summary>
    public void Request(string animal, Control ou, Action done) => Demande(new Cas("bete:" + animal, null, animal, ou, done));

    void Demande(Cas c) { if (Cache.TryGetValue(c.Id, out var tex)) c.Done(tex); else _queue.Add(c); }

    public bool Busy => IsProcessing() && (_current != null || _chantier != null || _queue.Count > 0);

    /// <summary>Vrai tant qu'une vignette visible se prépare.</summary>
    public bool EnCours => IsProcessing() && (_current != null || _chantier != null || _queue.Any(c => c.Def != null));
    /// <summary>Plus long arrêt du fil du jeu pour assembler une bête (ms).</summary>
    public float Pire { get; private set; }
    /// <summary>Vignettes relues sur le disque, et oubli de celles en mémoire (essais).</summary>
    public int Relues { get; private set; }
    public static void Oublie() => Cache.Clear();
    void Mesure(ulong t0) => Pire = Mathf.Max(Pire, (Time.GetTicksUsec() - t0) / 1000f);

    /// <summary>La prochaine vignette : une visible, sinon une pièce. Une bête entière, plus longue à assembler, attend d'être vue.</summary>
    Cas Suivante(System.Func<Cas, bool> voulu)
    {
        _queue.RemoveAll(c => !IsInstanceValid(c.Ou) || c.Ou.IsQueuedForDeletion());
        var file = _queue.Where(voulu).ToList(); if (file.Count == 0) return null;
        var cadre = Fenetre?.GetGlobalRect().Grow(40);
        bool Vue(Cas c) => c.Ou.IsVisibleInTree() && (cadre == null || cadre.Value.Intersects(c.Ou.GetGlobalRect()));
        var v = file.FirstOrDefault(Vue) ?? file.FirstOrDefault(c => c.Def != null);
        if (v != null) _queue.Remove(v);
        return v;
    }

    public override void _Process(double delta)
    {
        if (_current is { } cur)
        {
            if (--_wait > 0) return;
            var img = _vp.GetTexture().GetImage();
            // Le vide autour de la pièce est rogné : elle remplit sa vignette, même longue et basse.
            if (img != null && img.GetUsedRect() is { Size: { X: > 4, Y: > 4 } } plein)
            {
                img = img.GetRegion(plein.Grow(3).Intersection(new Rect2I(Vector2I.Zero, img.GetSize()))); Range(cur, img); img.GenerateMipmaps();
                var tex = Cache[cur.Id] = ImageTexture.CreateFromImage(img); if (IsInstanceValid(cur.Ou)) cur.Done(tex);
            }
            _current = null;
            foreach (var n in _holder.GetChildren()) n.QueueFree();
        }
        if (_chantier != null) { Avance(); return; }
        // Le disque d'abord, quelques millisecondes par image ; ce qui n'y est pas se dessine ensuite, un par un.
        ulong debut = Time.GetTicksUsec();
        while (Time.GetTicksUsec() - debut < 4000 && Suivante(c => !c.PasSurDisque) is { } lu)
        {
            if (!Cache.TryGetValue(lu.Id, out var image) && (image = Relit(lu)) != null) { Cache[lu.Id] = image; Relues++; }
            if (image != null) lu.Done(image); else { lu.PasSurDisque = true; _queue.Add(lu); }
        }
        while (Suivante(c => c.PasSurDisque) is { } next)
        {
            if (Cache.TryGetValue(next.Id, out var cached)) { next.Done(cached); continue; }
            if (next.Def == null)
            {
                ulong t0 = Time.GetTicksUsec(); _bete = next; _chantier = Creatures.CreatureAssembler.Build(CreatureBlueprint.Pure(next.Animal), false, differe: true); var peau = _chantier.Living;
                // Sans l'union des volumes, qui fige le jeu : à cette taille, aucun raccord ne se voit.
                _tache = Task.Run(() => { peau.Trie(); peau.Soude(); }); Mesure(t0); return;
            }
            Stage(next.Def); Photo(next);
            break;
        }
    }

    void Photo(Cas c) { _current = c; _wait = 3; _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; }

    // Une bête s'assemble comme dans le monde : les longs calculs à côté, le moteur sur le fil du jeu.
    Creatures.Creature _chantier; Cas _bete; Task _tache;

    void Avance()
    {
        if (!_tache.IsCompleted) return;
        if (_tache.IsFaulted) { GD.PushError($"vignette de {_bete.Animal} : {_tache.Exception?.InnerException}"); _chantier.QueueFree(); _chantier = null; return; }
        ulong t0 = Time.GetTicksUsec();
        var c = Creatures.CreatureAssembler.Acheve(_chantier, false); _chantier = null;
        foreach (var n in _holder.GetChildren()) { _holder.RemoveChild(n); n.QueueFree(); }
        _holder.AddChild(c); Aabb? box = null;
        foreach (var m in c.Meshes()) if (m.Mesh != null) { var b = PartValidator.RelativeTransform(m, c) * m.GetAabb(); box = box == null ? b : box.Value.Merge(b); }
        Cadre(box ?? new Aabb(-Vector3.One, Vector3.One * 2), new Vector3(1f, 0.20f, 0.62f), 1.02f); Photo(_bete); Mesure(t0);
    }

    public override void _ExitTree() { try { _tache?.Wait(); } catch (System.AggregateException) { } if (_chantier != null) { _chantier.QueueFree(); _chantier = null; } }

    // ------------------------------------------------------------------ cache sur le disque
    /// <summary>Dossier des vignettes gardées d'une partie à l'autre ; nul : aucune.</summary>
    public static string Dossier = ProjectSettings.GlobalizePath("user://vignettes");
    static readonly Dictionary<string, string> _modeles = new();
    static string _version;

    /// <summary>
    /// Empreinte d'une image : les modèles et les fiches qu'elle montre, le programme et le shader qui les dessinent. Dès que l'un
    /// change, le nom du fichier change aussi et l'image se refait.
    /// </summary>
    static string Empreinte(Cas c)
    {
        _version ??= typeof(PartThumbnailer).Assembly.ManifestModule.ModuleVersionId + GD.Load<Shader>("res://shaders/peau.gdshader").Code.Md5Text() + Size;
        string Modele(PartDef d)
        {
            if (d?.Model == null) return "";
            if (_modeles.TryGetValue(d.Id, out var m)) return m;
            // Le modèle importé, présent dans le projet comme dans le jeu exporté.
            var conf = new ConfigFile(); string source = d.Model.ResourcePath, importe = conf.Load(source + ".import") == Error.Ok ? conf.GetValue("remap", "path", source).AsString() : source;
            return _modeles[d.Id] = FileAccess.GetMd5(importe);
        }
        string t = c.Def != null ? $"{Modele(c.Def)}|{c.Def.Type}|{c.Def.Category}" : CreatureBlueprint.Pure(c.Animal) is { } bp ? bp.ToJson() + string.Join("|", bp.Parts.Values.Select(e => Modele(PartRegistry.Get(e.Id)))) : "";
        return (_version + t).Md5Text()[..16];
    }

    static string Nom(Cas c) => c.Id.Replace(':', '-');

    static ImageTexture Relit(Cas c)
    {
        if (Dossier == null) return null;
        string f = System.IO.Path.Combine(Dossier, $"{Nom(c)}.{Empreinte(c)}.png"); var img = new Image();
        try { if (!System.IO.File.Exists(f) || img.LoadPngFromBuffer(System.IO.File.ReadAllBytes(f)) != Error.Ok) return null; } catch (System.IO.IOException) { return null; }
        img.GenerateMipmaps(); return ImageTexture.CreateFromImage(img);
    }

    /// <summary>Écrit l'image à côté du jeu et retire celles d'avant ; un disque plein ou protégé n'empêche rien.</summary>
    static void Range(Cas c, Image img)
    {
        if (Dossier == null) return; string nom = Nom(c), f = System.IO.Path.Combine(Dossier, $"{nom}.{Empreinte(c)}.png"), dossier = Dossier; var octets = img.SavePngToBuffer();
        Task.Run(() =>
        {
            try
            {
                System.IO.Directory.CreateDirectory(dossier); foreach (var v in System.IO.Directory.GetFiles(dossier, nom + ".*.png")) if (v != f) System.IO.File.Delete(v);
                string t = f + ".tmp"; System.IO.File.WriteAllBytes(t, octets); System.IO.File.Move(t, f, true);
            }
            catch (System.Exception x) when (x is System.IO.IOException or System.UnauthorizedAccessException) { }
        });
    }

    void Stage(PartDef def)
    {
        foreach (var n in _holder.GetChildren()) { _holder.RemoveChild(n); n.QueueFree(); }
        var inst = Chimere.Creatures.CreatureAssembler.PreviewInstance(def);
        _holder.AddChild(inst);
        Chimere.Creatures.SoftNormals.Apply(inst.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToList());
        Aabb? box = null;
        foreach (var m in inst.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            if (m.Mesh == null) continue;
            for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++)
            {
                string name = m.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "";
                m.SetSurfaceOverrideMaterial(i, name.StartsWith("Dur") ? _hard : _skin);
            }
            var b = PartValidator.RelativeTransform(m, inst) * m.GetAabb();
            box = box == null ? b : box.Value.Merge(b);
        }
        var bb = box ?? new Aabb(-Vector3.One * 0.2f, Vector3.One * 0.4f);
        // Vue de trois quarts avant gauche ; plus latérale pour les pièces qui s'étirent en Z.
        bool lateral = def.Type is PartType.MembreAvant or PartType.MembreArriere or PartType.PiedAvant or PartType.PiedArriere or PartType.Queue or PartType.Dos or PartType.Corps;
        var dir = (def.Type is PartType.Yeux or PartType.Oreilles ? new Vector3(1f, 0.10f, 0.40f) : lateral ? new Vector3(1f, 0.28f, 0.45f) : new Vector3(0.8f, 0.3f, 0.75f)).Normalized();
        Cadre(bb, dir, 1.14f);
    }

    /// <summary>Cadre une boîte au plus juste, vue de cette direction.</summary>
    void Cadre(Aabb bb, Vector3 dir, float marge)
    {
        var centre = bb.GetCenter(); dir = dir.Normalized();
        _cam.Position = centre + dir * 20f;
        _cam.LookAt(centre, Vector3.Up);
        // Taille orthographique : étendue de la boîte projetée sur le plan de la caméra.
        var right = _cam.GlobalBasis.X; var up = _cam.GlobalBasis.Y;
        float ext = 0.02f;
        for (int i = 0; i < 8; i++)
        {
            var p = bb.GetEndpoint(i) - centre;
            ext = Mathf.Max(ext, Mathf.Max(Mathf.Abs(p.Dot(right)), Mathf.Abs(p.Dot(up))));
        }
        _cam.Size = ext * 2f * marge;
    }
}
