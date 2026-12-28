using Action = System.Action<Godot.Texture2D>;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.BuilderUi;

/// <summary>
/// Vignettes 3D des pièces : chaque pièce est rendue une fois dans un SubViewport isolé,
/// puis gardée en ImageTexture (le cache survit aux changements de scène).
/// </summary>
public partial class PartThumbnailer : Node
{
    public const int Size = 144;
    static readonly Dictionary<string, ImageTexture> Cache = new();

    readonly Queue<(PartDef def, Action done)> _queue = new();
    SubViewport _vp;
    Camera3D _cam;
    Node3D _holder;
    ShaderMaterial _skin;
    StandardMaterial3D _hard;
    (PartDef def, Action done)? _current;
    int _wait;

    public override void _Ready()
    {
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

    /// <summary>Demande la vignette d'une pièce ; « done » est appelé tout de suite si elle est en cache.</summary>
    public void Request(PartDef def, Action done)
    {
        if (def.Model == null) return;
        if (Cache.TryGetValue(def.Id, out var tex)) { done(tex); return; }
        _queue.Enqueue((def, done));
    }

    public bool Busy => _current != null || _queue.Count > 0;

    public override void _Process(double delta)
    {
        if (_current is { } cur)
        {
            if (--_wait > 0) return;
            var img = _vp.GetTexture().GetImage();
            var tex = ImageTexture.CreateFromImage(img);
            Cache[cur.def.Id] = tex;
            cur.done(tex);
            _current = null;
            foreach (var n in _holder.GetChildren()) n.QueueFree();
        }
        while (_queue.Count > 0)
        {
            var next = _queue.Dequeue();
            if (Cache.TryGetValue(next.def.Id, out var cached)) { next.done(cached); continue; }
            Stage(next.def);
            _current = next;
            _wait = 3;
            _vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            break;
        }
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
        var centre = bb.GetCenter();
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
        _cam.Size = ext * 2f * 1.14f;
    }
}
