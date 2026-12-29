using System.Collections.Generic;
using System.Globalization;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Filme une créature image par image pour juger l'animation. Usage :
/// Film.tscn -- --creature=poney --action=marche|course|arret|virage|mange|boit|filtre|attaque|saut|vol|plane|envol|etire|nage [--eau] --out=/dossier [--n=30] [--angle=80] [--haut=0.16] [--zoom=1]
/// « --eau » : la même action entre deux eaux. À lancer avec --fixed-fps ; une image est enregistrée toutes les « --pas » images.
/// </summary>
public partial class Film : Node3D
{
    string _nom = "poney", _action = "marche", _out = "user://film";
    int _n = 24, _pas = 2, _avant = 40, _i, _pris;
    float _angle = 78f, _haut = 0.16f, _zoom = 1f, _cap, _v;
    Creature _c;
    Camera3D _cam;
    Vector3 _vise;
    bool _eau;
    string _robe;   // « --robe=Tigre » : une peinture toute faite

    public override void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            string V(string k) => a.StartsWith("--" + k + "=") ? a[(k.Length + 3)..] : null;
            _nom = V("creature") ?? _nom; _action = V("action") ?? _action; _out = V("out") ?? _out;
            if (V("n") is { } n) _n = int.Parse(n);
            if (V("pas") is { } p) _pas = int.Parse(p);
            if (V("avant") is { } av) _avant = int.Parse(av);
            if (V("angle") is { } g) _angle = float.Parse(g, CultureInfo.InvariantCulture);
            if (V("haut") is { } h) _haut = float.Parse(h, CultureInfo.InvariantCulture);
            _robe = V("robe") ?? _robe; _eau |= a == "--eau";
            if (V("zoom") is { } z) _zoom = float.Parse(z, CultureInfo.InvariantCulture);
        }
        PartRegistry.EnsureLoaded();
        var fond = new Color(0.215f, 0.23f, 0.255f);
        AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Color, BackgroundColor = fond, AmbientLightSource = Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.5f, 0.53f, 0.6f), AmbientLightEnergy = 0.75f, TonemapMode = Environment.ToneMapper.Filmic,
                FogEnabled = true, FogLightColor = fond, FogDensity = 0.03f,
            },
        });
        AddChild(new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.4f, LightColor = new Color(1f, 0.94f, 0.87f), RotationDegrees = new Vector3(-42, 125, 0), DirectionalShadowMaxDistance = 25f });
        AddChild(new DirectionalLight3D { LightEnergy = 0.45f, LightColor = new Color(0.62f, 0.72f, 0.85f), RotationDegrees = new Vector3(-18, 20, 0) });
        // Dalles d'un demi-mètre : le moindre pied qui glisse se voit.
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int x = -16; x < 16; x++) for (int z = -16; z < 90; z++)
        {
            st.SetColor(((x + z) & 1) == 0 ? new Color(0.30f, 0.295f, 0.28f) : new Color(0.265f, 0.26f, 0.25f)); st.SetNormal(Vector3.Up);
            Vector3 P(int i, int j) => new((x + i) * 0.5f, 0, (z + j) * 0.5f);
            foreach (var v in new[] { P(0, 0), P(1, 0), P(1, 1), P(0, 0), P(1, 1), P(0, 1) }) st.AddVertex(v);
        }
        AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f } });
        var plan = Exemples.Get(_nom); if (_robe != null) plan.Peinture.Couches.AddRange(RobesPretes.Get(_robe));
        _c = CreatureAssembler.Build(plan);
        _c.Walker.GroundProbe = _ => 0f;
        AddChild(_c);
        _cam = new Camera3D { Fov = 34 };
        AddChild(_cam);
        DirAccess.MakeDirRecursiveAbsolute(_out);
        ProcessPriority = 5;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _i++;
        float vise = _action switch { "marche" or "virage" => _c.WalkSpeed, "course" => _c.RunSpeed, "vol" or "plane" => 9f, "nage" => _c.SwimSpeed * 0.8f, _ => 0f };
        _v = Mathf.MoveToward(_v, vise, dt * 7f);
        if (_action == "virage") _cap += dt * 0.9f;
        _c.Rotation = new Vector3(0, _cap, 0);
        _c.Position += new Vector3(Mathf.Sin(_cap), 0, Mathf.Cos(_cap)) * _v * dt;
        int k = _i - _avant;
        if (_action is "mange" or "boit" or "filtre" && k > 0 && k < 75) _c.Walker.Reach(_c.Walker.GrazePoint(), _action == "boit" ? MouthUse.Boire : _action == "filtre" ? MouthUse.Filtrer : MouthUse.Brouter);
        if (_action == "saut")   // bond sur place d'une seconde : pattes rentrées, ailes qui battent
        {
            float t = k * dt;
            _c.Walker.Airborne = t > 0 && t < 1f;
            _c.Position = _c.Position with { Y = _c.Walker.Airborne ? 4.9f * t * (1 - t) : 0f };
        }
        if (_action is "vol" or "plane") { _c.Walker.Airborne = _c.Walker.Flying = true; _c.Walker.Flap = _action == "vol" ? 1f : 0f; _c.Position = _c.Position with { Y = 3f }; }
        if (_action == "envol")   // elle part ailes rangées, bat une seconde et demie, puis se pose
        {
            if (_i == 1) _c.Walker.RangeAiles(); float u = Mathf.Clamp((k - 6) / 45f, 0f, 1f); bool l = u is > 0f and < 1f;
            _c.Walker.Airborne = _c.Walker.Flying = l; _c.Walker.Flap = l ? 1f : 0f; _c.Position = _c.Position with { Y = 1.6f * Mathf.Sin(Mathf.Pi * u) };
        }
        if (_eau || _action == "nage") { _c.Walker.Swimming = true; _c.Position = _c.Position with { Y = 2f }; }
        if (_action == "etire" && _i == 5) _c.Walker.Etire();
        if (_action == "menace" && k == 4) _c.Walker.Menace();
        if (_action == "attaque" && k > 0 && (k - 2) % 45 == 0) _c.Walker.Strike(null);

        var centre = _c.Position + new Vector3(0, _c.TopHeight * 0.48f, 0);
        _vise = _i < 3 ? centre : new Vector3(centre.X, Mathf.Lerp(_vise.Y, centre.Y, 0.1f), centre.Z);
        float d = Mathf.Max(_c.BodyLength * 1.75f, _c.TopHeight * 2.2f) / _zoom;
        float an = Mathf.DegToRad(_angle);
        _cam.Position = _vise + new Vector3(Mathf.Sin(an), _haut, Mathf.Cos(an)) * d;
        _cam.LookAt(_vise);
        // On ne dessine que les images gardées (et les premières) : cinq fois plus rapide. Exige --fixed-fps ; à retirer si des particules GPU arrivent.
        RenderingServer.RenderLoopEnabled = _i < 4 || k >= 0 && k % _pas == 0;
        if (k < 0 || k % _pas != 0) return;
        Prend();
    }

    async void Prend()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (_pris >= _n) return;
        GetViewport().GetTexture().GetImage().SavePng($"{_out}/{_pris++:000}.png");
        if (_pris >= _n) GetTree().Quit();
    }
}
