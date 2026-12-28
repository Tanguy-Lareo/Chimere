using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Scène de test et de capture (spec §5, recette). Usage :
/// godot --path game res://scenes/Dev.tscn -- --mode=lineup|walk|mix --out=/chemin
/// Modèle seul, sous l'angle, l'échelle et la lumière des artworks 09 à 11 (mêmes vues que atelier_rendu.py) :
/// ... -- --mode=modele --liste=loup --vues=trois,profil,face,dos,tete,teteface --out=/chemin [--marche=1.5] [--cadre=1.2]
/// </summary>
public partial class DevShot : Node3D
{
    string _mode = "lineup", _out = "user://shots";
    int _focus = -1;
    string[] _liste = System.Array.Empty<string>();   // planche : noms d'exemples, une vue chacun
    string _only;   // portrait : rangs à montrer, ex. 0,3
    float _speedMul = 1.4f;
    bool _turn, _noBlend;
    string[] _vues = { "trois", "profil", "tete" };
    float[] _pose, _cam3, _camT;  // mode modele : avance des pieds ; caméras « trois » et « tete » (azimut, élévation, y avant, z haut, hauteur cadrée)
    float _vol = float.NaN, _volTangage = -12f, _volRoulis;   // mode modele : en vol pour les vues « trois » et « tete », battement figé à cette phase ; degrés
    bool _plie;      // mode modele : ailes repliées, comme à terre
    float _marche, _regard, _cadre = 1f, _gueule;   // mode modele : vitesse (m/s) et cadrage plus large (> 1)
    float _flotte;   // mode modele, marins : en pleine eau (ni sol, ni queue relevée), vues de contrôle élargies d'autant
    float[] _nageoires;   // mode modele : rotation des pièces « avant », en degrés
    readonly List<Creature> _creatures = new();
    readonly List<float> _speeds = new();
    Camera3D _cam;
    double _t;
    int _shot;
    float[] _times = { 0.5f };
    bool _move;

    /// <summary>Temps d'assemblage de chaque créature type, avec et sans fusion des raccords.</summary>
    void Chrono()
    {
        const int n = 8;
        float total = 0;
        foreach (var nom in Exemples.Noms.Append("image07"))
        {
            var bp = Exemples.Get(nom);
            float Mesure(bool fuse)
            {
                CreatureAssembler.Build(bp, true, fuse).Free();   // la première fois lit les maillages
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < n; i++) CreatureAssembler.Build(bp, true, fuse).Free();
                return (float)sw.Elapsed.TotalMilliseconds / n;
            }
            float f = Mesure(true), g = Mesure(false);
            total += f;
            GD.Print($"[chrono] {nom,-18} {f,6:0.0} ms   geste {g,5:0.0} ms");
        }
        GD.Print($"[chrono] moyenne {total / (Exemples.Noms.Length + 1):0.0} ms");
        GetTree().Quit();
    }

    static float Bumps(float x, float z) => 0.16f * Mathf.Sin(x * 0.9f + 0.5f) * Mathf.Sin(z * 0.7f) + 0.07f * Mathf.Sin(z * 2.1f + x);

    public override void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--mode=")) _mode = a[7..];
            if (a.StartsWith("--out=")) _out = a[6..];
            if (a.StartsWith("--speed=")) _speedMul = a[8..].ToFloat();
            if (a == "--turn") _turn = true;
            if (a == "--noblend") { _noBlend = true; SeamFuser.Enabled = false; }
            if (a.StartsWith("--seul=")) _only = a[7..];
            if (a.StartsWith("--liste=")) _liste = a[8..].Split(',');
            if (a.StartsWith("--focus=")) _focus = int.Parse(a[8..]);
            if (a.StartsWith("--vues=")) _vues = a[7..].Split(',');
            if (a.StartsWith("--pose=")) _pose = a[7..].Split(',').Select(x => x.ToFloat()).ToArray();
            if (a.StartsWith("--trois=")) _cam3 = a[8..].Split(',').Select(x => x.ToFloat()).ToArray();
            if (a.StartsWith("--nageoires=")) _nageoires = a[12..].Split(',').Select(x => x.ToFloat()).ToArray();
            if (a.StartsWith("--tete=")) _camT = a[7..].Split(',').Select(x => x.ToFloat()).ToArray();
            if (a.StartsWith("--flotte=")) _flotte = a[9..].ToFloat();
            if (a.StartsWith("--vol=")) { var v = a[6..].Split(',').Select(x => x.ToFloat()).ToArray(); _vol = v[0]; if (v.Length > 2) (_volTangage, _volRoulis) = (v[1], v[2]); }
            if (a == "--plie") _plie = true;
            if (a.StartsWith("--gueule=")) _gueule = a[9..].ToFloat();   // degrés
            if (a.StartsWith("--regard=")) _regard = a[9..].ToFloat();   // degrés, + = vers la gauche de l'animal
            if (a.StartsWith("--marche=")) _marche = a[9..].ToFloat();
            if (a.StartsWith("--cadre=")) _cadre = a[8..].ToFloat();
        }
        if (_mode == "chrono") { Chrono(); return; }
        var env = new Environment
        {
            BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color(0.17f, 0.18f, 0.2f),
            AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.5f, 0.53f, 0.6f),
            AmbientLightEnergy = 0.7f, TonemapMode = Environment.ToneMapper.Filmic,
            FogEnabled = true, FogLightColor = new Color(0.17f, 0.18f, 0.2f), FogDensity = 0.012f,
        };
        AddChild(new WorldEnvironment { Environment = env });
        var sun = new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.3f, LightColor = new Color(1f, 0.93f, 0.85f) };
        AddChild(sun);
        if (_mode == "portrait") AddChild(new DirectionalLight3D { LightEnergy = 0.5f, LightColor = new Color(0.62f, 0.72f, 0.85f), RotationDegrees = new Vector3(-20, 20, 0) });
        sun.RotationDegrees = new Vector3(-38, 140, 0);

        if (_mode == "modele")
        {
            // Lumière des artworks : fond gris chaud, clé chaude haute côté museau, ciel doux.
            env.FogEnabled = false; env.TonemapMode = Environment.ToneMapper.Linear;
            env.BackgroundColor = new Color(0.36f, 0.35f, 0.34f); env.AmbientLightColor = new Color(0.84f, 0.83f, 0.84f); env.AmbientLightEnergy = 0.45f;
            env.SsaoEnabled = true; env.SsaoRadius = 0.12f; env.SsaoIntensity = 2.2f;
            sun.DirectionalShadowMaxDistance = 11f; sun.LightEnergy = 1.2f; sun.LightColor = new Color(1f, 0.94f, 0.86f); sun.ShadowNormalBias = 3f; sun.RotationDegrees = new Vector3(-50, -28, 0);
        }

        var bps = new List<CreatureBlueprint>();
        var animals = PartRegistry.Animals.ToList();
        if (_mode is "lineup" or "walk")
            foreach (var a in animals) bps.Add(CreatureBlueprint.Pure(a));
        if (_mode is "mix" or "walk")
        {
            var rng = new RandomNumberGenerator { Seed = 7 };
            for (int i = 0; i < 6; i++) bps.Add(CreatureBlueprint.Random(rng));
        }
        if (_mode is "bras" or "brasfixe")   // membres portés, mains, jambes sans pied
        {
            // Poney bipède : bras de chimpanzé portés, avec mains.
            var a = CreatureBlueprint.Pure("poney");
            a.Parts["avant"] = new PartEntry { Id = "chimpanze_avant", Grounded = false };
            a.Parts["pied_avant"] = new PartEntry { Id = "chimpanze_pied_avant" };
            bps.Add(a);
            // Dromadaire : jambes avant portées, sans pied.
            var b = CreatureBlueprint.Pure("dromadaire");
            b.Parts["avant"].Grounded = false; b.Parts.Remove("pied_avant");
            bps.Add(b);
            // Chimpanzé : sabots de poney derrière, mains devant.
            var c = CreatureBlueprint.Pure("chimpanze");
            c.Parts["pied_arriere"] = new PartEntry { Id = "poney_pied_arriere" };
            bps.Add(c);
            // Crocodile dressé sur ses pattes arrière, mains de chimpanzé au bout des pattes avant portées.
            var d = CreatureBlueprint.Pure("crocodile");
            d.Parts["arriere"] = new PartEntry { Id = "dromadaire_arriere" };
            d.Parts["pied_arriere"] = new PartEntry { Id = "dromadaire_pied_arriere" };
            d.Parts["avant"].Grounded = false;
            d.Parts["pied_avant"] = new PartEntry { Id = "chimpanze_pied_avant" };
            bps.Add(d);
        }
        if (_mode is "poses" or "posesmarche") foreach (var n in Exemples.Noms.Skip(4)) bps.Add(Exemples.Get(n));
        if (_mode == "portrait") { foreach (var a in animals) bps.Add(CreatureBlueprint.Pure(a)); foreach (var x in new[] { "image07", "cornu", "herisse" }) bps.Add(Exemples.Get(x));
            if (_only != null) bps = _only.Split(',').Select(i => bps[int.Parse(i)]).ToList(); }
        if (_mode is "planche" or "modele") foreach (var x in _liste) bps.Add(Exemples.Get(x));
        if (_mode == "legs")   // tous les corps × toutes les pattes
            foreach (var body in animals) foreach (var legs in animals)
            {
                var bp = CreatureBlueprint.Pure(body);
                if (PartRegistry.Get(legs + "_avant") != null) bp.Parts["avant"] = new PartEntry { Id = legs + "_avant" };
                if (PartRegistry.Get(legs + "_arriere") != null) bp.Parts["arriere"] = new PartEntry { Id = legs + "_arriere" };
                bps.Add(bp);
            }

        _move = _mode is not ("lineup" or "brasfixe" or "poses" or "portrait" or "planche" or "modele");
        bool bumpy = _move;
        int perRow = _mode == "legs" ? 4 : bps.Count;
        float spacing = _mode is "portrait" or "planche" or "modele" ? 9f : 2.6f;
        for (int i = 0; i < bps.Count; i++)
        {
            if (_nageoires != null && bps[i].Parts.TryGetValue(Slots.Avant, out var nag)) nag.Rot = new Vector3(_nageoires[0], _nageoires[1], _nageoires[2]);
            var c = CreatureAssembler.Build(bps[i]);
            AddChild(c);
            if (_noBlend) c.SkinMaterial.SetShaderParameter("joint_blend", 0f);
            int row = i / perRow, col = i % perRow;
            c.Position = new Vector3((col - (perRow - 1) / 2f) * -spacing, 0, row * -5f);
            if (_pose != null) c.Walker.Poser(_pose);
            if (_plie) c.Walker.RangeAiles();
            c.Walker.Regard = Mathf.DegToRad(_regard);
            if (bumpy) c.Walker.GroundProbe = p => Bumps(p.X, p.Z);
            // En pleine eau : ailes posées et nage, sinon figée dans sa forme modelée (un marin garde alors la queue de l'artwork).
            if (_flotte > 0) { if (_nageoires != null) c.Walker.Swimming = true; else { c.Walker.Animated = false; if (c.Tentacules.Any() || c.QueueSouple) { c.Walker.Swimming = true; c.Walker.ApplyRestPose(); } } }
            if (_gueule > 0) { c.SetJaw(_gueule / 28f); c.Living.Commit(); }
            _creatures.Add(c);
            _speeds.Add(_move ? c.WalkSpeed * _speedMul : _marche);
            GD.Print($"[{i}] {bps[i].Name} corps={bps[i].Def("corps")?.Id} h={c.StandHeight:0.00} équilibre={c.Balance:0.00}/{c.BalanceMargin:0.00} tangage={Mathf.RadToDeg(c.Walker.PosturePitch):0}° pattes={c.LegLength:0.00} bouche={c.MouthHeight:0.00} course={c.RunSpeed:0.0} poids={c.Stats.Weight:0}/{c.Stats.Portance:0}");
        }
        if (_flotte > 0) env.BackgroundColor = new Color(0.30f, 0.33f, 0.36f); else BuildGround(bumpy);

        _cam = new Camera3D { Fov = 40 };
        AddChild(_cam);
        float width = perRow * spacing;
        int rows = (bps.Count + perRow - 1) / perRow;
        var center = new Vector3(0, 0.8f, -(rows - 1) * 2.5f);
        float dist = Mathf.Max(width * 0.62f, rows * 3.2f) + 2f;
        _cam.Position = center + new Vector3(dist * 0.62f, dist * 0.22f + 0.5f, dist * 0.9f);
        _cam.LookAt(center);
        if (_mode == "portrait") _times = Enumerable.Range(0, bps.Count * 2).Select(i => 0.4f + i * 0.2f).ToArray();
        if (_mode == "planche") _times = Enumerable.Range(0, bps.Count).Select(i => 0.4f + i * 0.15f).ToArray();
        if (_mode == "modele") _times = Enumerable.Range(0, bps.Count * _vues.Length).Select(i => (_marche > 0 || !float.IsNaN(_vol) ? 1.3f : 0.4f) + i * (_marche > 0 ? 0.13f : float.IsNaN(_vol) ? 0.1f : 0.7f)).ToArray();
        if (_move) _times = new[] { 0.6f, 1.4f, 2.2f, 3.0f };
        DirAccess.MakeDirRecursiveAbsolute(_out);
    }

    void BuildGround(bool bumpy)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const int n = 120; const float size = 60f;
        Vector3 P(int i, int j)
        {
            float x = (i / (float)n - 0.5f) * size, z = (j / (float)n - 0.5f) * size;
            return new Vector3(x, bumpy ? Bumps(x, z) : 0f, z);
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            st.AddVertex(P(i, j)); st.AddVertex(P(i + 1, j)); st.AddVertex(P(i, j + 1));
            st.AddVertex(P(i + 1, j)); st.AddVertex(P(i + 1, j + 1)); st.AddVertex(P(i, j + 1));
        }
        st.GenerateNormals();
        var mat = new StandardMaterial3D { AlbedoColor = _mode == "modele" ? new Color(0.17f, 0.16f, 0.155f) : new Color(0.33f, 0.32f, 0.3f), Roughness = 1f };
        AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat });
    }

    public override void _Process(double delta)
    {
        _t += delta;
        // En vol, la pose met du temps à s'établir : on ne dessine que les abords des images gardées. Exige --fixed-fps ; à retirer si des particules GPU arrivent.
        if (!float.IsNaN(_vol)) RenderingServer.RenderLoopEnabled = _t < 0.1 || _shot >= _times.Length || _t > _times[_shot] - 0.1;
        for (int i = 0; i < _creatures.Count; i++)
        {
            var c = _creatures[i];
            if (_speeds[i] <= 0) continue;
            if (_turn) c.RotateY(0.9f * (float)delta);
            var p = c.Position + c.Basis.Z * _speeds[i] * (float)delta;
            p.Y = _move ? Bumps(p.X, p.Z) : 0f;
            c.Position = p;
        }
        if (_mode == "modele" && _shot / _vues.Length < _creatures.Count) Frame(_creatures[_shot / _vues.Length], _vues[_shot % _vues.Length]);
        else if (_mode == "portrait" && _shot / 2 < _creatures.Count)
        {
            // Deux vues par créature : en pied, puis la tête de trois quarts.
            var f = _creatures[_shot / 2];
            bool head = _shot % 2 == 1;
            var h = f.Head ?? f.BodyPivot;
            var at = head ? h.GlobalTransform * new Vector3(0, 0, 0.24f) : f.Position + new Vector3(0, f.TopHeight * 0.5f, 0);
            float d = head ? 1.35f : Mathf.Max(2.0f, f.BodyLength * 1.25f + f.TopHeight * 0.9f) * 0.82f;
            _cam.Position = at + new Vector3(0.84f, 0.17f, 0.52f).Normalized() * d;
            _cam.LookAt(at);
        }
        else if (_mode == "planche" && _shot < _creatures.Count)
        {
            var f = _creatures[_shot];
            var at = f.Position + new Vector3(0, f.TopHeight * 0.5f, 0);
            _cam.Position = at + new Vector3(0.88f, 0.17f, 0.44f).Normalized() * Mathf.Max(2f, f.BodyLength * 1.25f + f.TopHeight * 0.9f) * 0.95f;
            _cam.LookAt(at);
        }
        else if (_focus >= 0 && _focus < _creatures.Count)
        {
            var f = _creatures[_focus];
            float d = Mathf.Max(2.2f, f.BodyLength * 1.5f + f.TopHeight);
            var look = f.Position + new Vector3(0, f.TopHeight * 0.5f, 0);
            _cam.Position = look + new Vector3(d * 0.92f, d * 0.12f, d * 0.4f);
            _cam.LookAt(look);
        }
        else if (_move && _creatures.Count > 0)
        {
            float z = _creatures.Average(c => c.Position.Z);
            _cam.Position = new Vector3(_cam.Position.X, _cam.Position.Y, z + (_cam.Position.Z - _lastZ));
            _lastZ = z;
        }
        if (_shot < _times.Length && _t >= _times[_shot])
        {
            var img = GetViewport().GetTexture().GetImage();
            string path = _mode == "modele" ? $"{_out}/{_liste[_shot / _vues.Length]}_{_vues[_shot % _vues.Length]}.png" : _focus >= 0 ? $"{_out}/{_mode}-f{_focus}-{_shot}.png" : $"{_out}/{_mode}-{_shot}.png";
            img.SavePng(path);
            GD.Print("capture ", path);
            _shot++;
            if (_shot >= _times.Length) GetTree().Quit();
        }
    }
    float _lastZ;

    /// <summary>Met la bête en plein vol, battement figé, ou la repose à terre ailes pliées.</summary>
    void EnVol(Creature c, bool vol)
    {
        c.Walker.Airborne = c.Walker.Flying = vol; c.Walker.Flap = 1f; c.Walker.PhaseFigee = _vol;
        c.Position = c.Position with { Y = vol ? 6f : 0f };
        c.RotationDegrees = vol ? new Vector3(_volTangage, 0, _volRoulis) : Vector3.Zero;   // les artworks montrent l'oiseau qui monte
        if (vol) c.Position += c.Basis.Z with { Y = 0 } * 9f * (float)GetProcessDeltaTime();   // sans vitesse, elle ferait du sur-place, dressée
        else c.Walker.RangeAiles();
    }

    /// <summary>Cadre une vue de contrôle : azimut (0 = de face, -90 = côté droit), élévation, centre, hauteur cadrée.</summary>
    void Frame(Creature c, string vue)
    {
        if (!float.IsNaN(_vol)) EnVol(c, vue is "trois" or "tete");
        float k = _nageoires != null ? 1f : c.TopHeight / 1.05f;   // le loup sert d'étalon ; une bête plate serait vue de trop près
        var head = c.Head != null ? c.ToLocal(c.Head.GlobalPosition) : new Vector3(0, c.TopHeight, 0.4f);
        var (az, el, at, h) = vue switch
        {
            "profil" => (-90f, 2f, new Vector3(0, 0.50f, -0.03f) * k, 1.20f * k),
            "face" => (0f, 4f, new Vector3(0, 0.52f, 0) * k, 1.15f * k),
            "dos" => (-215f, 12f, new Vector3(0, 0.52f, 0) * k, 1.28f * k),
            "tete" => (-52f, 6f, head + new Vector3(0, -0.075f, 0.065f) * k, 0.5625f * k),
            "teteprofil" => (-90f, 0f, head + new Vector3(0, -0.045f, 0.075f) * k, 0.48f * k),
            "teteface" => (0f, 0f, head + new Vector3(0, -0.045f, 0.075f) * k, 0.48f * k),
            "pattes" => (-52f, 6f, new Vector3(0, 0.15f, 0.33f) * k, 0.57f * k),
            _ => (-52f, 6f, new Vector3(0, 0.482f, 0.095f) * k, 1.15f * k),
        };
        // Réglages propres à un artwork, en mètres dans le repère de la créature.
        var fixe = vue == "trois" ? _cam3 : vue == "tete" ? _camT : null;
        if (fixe is { Length: 5 }) (az, el, at, h) = (fixe[0], fixe[1], new Vector3(0, fixe[3], fixe[2]), fixe[4]);
        float recul = vue is "trois" or "tete" ? 7f : 4.2f;   // artworks : longue focale
        float a = Mathf.DegToRad(az), e = Mathf.DegToRad(el);
        if (_flotte > 0 && vue is ("profil" or "face" or "dos")) h *= _flotte;
        var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        var target = c.Position + at;
        _cam.Fov = Mathf.RadToDeg(2f * Mathf.Atan(h * _cadre / 2f / (recul * k)));
        _cam.Position = target + d * recul * k;
        _cam.LookAt(target);
    }
}
