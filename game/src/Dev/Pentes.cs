using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Bêtes sur un plan incliné : à l'arrêt, au pas, en course, en montée, en descente, de travers et de biais. Mesure la semelle entière, pas la seule pointe.
/// Pentes.tscn -- [--creatures=loup,varan] [--angle=20] [--vues=dossier [--allure=arret|pas|course] [--images=8]]. Avec « --vues », dessine une image par sens, ou une suite, toutes les quatre images (demande --fixed-fps).
/// </summary>
public partial class Pentes : Node3D
{
    static readonly (string nom, float cap)[] Sens = { ("montée", 0f), ("descente", Mathf.Pi), ("travers", Mathf.Pi / 2), ("biais", Mathf.Pi / 4) };
    static readonly string[] Allures = { "arrêt", "pas", "course" };
    static readonly string[] Temoins = { "loup", "poney", "ours", "varan", "crocodile", "gorille", "lion", "bouquetin", "aigle", "casoar", "coureur", "flamant", "homard", "souffleur", "cerf+avant:gorille", "varan+arriere:casoar", "loup+tete:crocodile" };
    const float Dt = 1f / 60f;
    static bool Trace => OS.GetCmdlineUserArgs().Contains("--trace"); float _angle = 20f; int _images = 1; string _vues, _allure = "arret";

    public override async void _Ready()
    {
        var noms = Temoins;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--creatures=")) noms = a[12..] == "toutes" ? PartRegistry.All.Where(d => d.AcceptedAnchors.FirstOrDefault() == Slots.Corps).Select(d => d.Animal).Distinct().OrderBy(n => n).ToArray() : a[12..].Split(',');
            if (a.StartsWith("--angle=")) _angle = float.Parse(a[8..], CultureInfo.InvariantCulture);
            if (a.StartsWith("--images=")) _images = int.Parse(a[9..]); if (a.StartsWith("--vues=")) _vues = a[7..]; if (a.StartsWith("--allure=")) _allure = a[9..];
        }
        PartRegistry.EnsureLoaded(); if (_vues != null) { await Dessine(noms); GetTree().Quit(); return; }
        GD.Print($"[pentes] {_angle:0}° | allure sens | semelle : jour max, enfoncement (cm) | pied décollé % | glisse cm/m | genou °/image | tronc : tangage, roulis °");
        var tout = new Dictionary<string, List<float[]>>();
        foreach (var nom in noms)
        {
            var bp = Exemples.Get(nom); var essai = CreatureAssembler.Build(bp, fuse: false); bool marche = essai.Walker.Feet.Any() && !essai.Aquatique; essai.Free(); if (!marche) continue;
            for (int al = Trace ? 2 : 0; al < 3; al++) foreach (var (sens, cap) in Trace ? Sens[..1] : Sens)
            {
                var m = Mesure(bp, cap, al); string cle = $"{Allures[al]} {sens}"; if (!tout.TryGetValue(cle, out var l)) tout[cle] = l = new(); l.Add(m);
                GD.Print(FormattableString.Invariant($"[pentes] {nom} | {cle} | {m[0]:0.0} {m[1]:0.0} | {m[2]:0} | {m[3]:0.0} | {m[4]:0} | {m[5]:0} {m[6]:0}"));
            }
        }
        foreach (var (k, l) in tout) GD.Print(FormattableString.Invariant($"[pentes] MOYENNE | {k} | {l.Average(x => x[0]):0.0} {l.Average(x => x[1]):0.0} | {l.Average(x => x[2]):0.0} | {l.Average(x => x[3]):0.0} | {l.Average(x => x[4]):0} | {l.Average(x => Mathf.Abs(x[5])):0} {l.Average(x => Mathf.Abs(x[6])):0}"));
        GetTree().Quit();
    }

    float Sol(Vector3 p) => Mathf.Tan(Mathf.DegToRad(_angle)) * p.Z;

    /// <summary>Points de la semelle, dans le repère du pied : ce qui touche le sol quand la bête est debout à plat.</summary>
    static Vector3[] Semelle(Creature c, LegRig l)
    {
        var pts = new List<(Vector3 pied, float y)>(); var f = PartValidator.RelativeTransform(l.Foot, c); var inv = f.AffineInverse();
        foreach (var m in l.Foot.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()) { if (m.Mesh == null) continue; var t = PartValidator.RelativeTransform(m, c); foreach (var v in m.Mesh.GetFaces().Distinct()) { var p = t * v; pts.Add((inv * p, p.Y)); } }
        if (pts.Count == 0) return new[] { inv * (PartValidator.RelativeTransform(l.Tip, c).Origin) };
        float bas = pts.Min(p => p.y); return pts.Where(p => p.y < bas + 0.012f).Select(p => p.pied).ToArray();
    }

    Creature Pose(CreatureBlueprint bp, float cap, bool soude)
    {
        var c = CreatureAssembler.Build(bp, fuse: soude); c.Walker.GroundProbe = p => Sol(p); c.ProcessMode = ProcessModeEnum.Disabled; AddChild(c); c.Rotation = new Vector3(0, cap, 0); return c;
    }

    void Avance(Creature c, float cap, float v) { var p = c.Position + new Vector3(Mathf.Sin(cap), 0, Mathf.Cos(cap)) * v * Dt; p.Y = Sol(p); c.Position = p; c.Walker._Process(Dt); }

    static float Vise(Creature c, int allure) => allure == 0 ? 0f : allure == 1 ? c.WalkSpeed : c.RunSpeed;

    float[] Mesure(CreatureBlueprint bp, float cap, int allure)
    {
        var c = Pose(bp, cap, false); var semelles = c.Legs.ToDictionary(l => l, l => Semelle(c, l)); c.Walker.ApplyRestPose(); float v = 0;
        var avant = new Dictionary<LegRig, (bool pas, Vector3 p)>(); var genou = new Dictionary<LegRig, Quaternion>(); float jour = 0, sous = 0, glisse = 0, pire = 0, tang = 0, roul = 0, loin = 0; int appuis = 0, hauts = 0, n = 0; var jours = new List<float>();
        for (int i = 0; i < 330; i++)
        {
            v = Mathf.MoveToward(v, Vise(c, allure), 6f * Dt); Avance(c, cap, v); if (Trace && i is > 200 and < 232) GD.Print(FormattableString.Invariant($"[t] {i} {c.Walker.Tronc()} y {c.BodyPivot.Position.Y:0.000} tang {Mathf.RadToDeg(c.BodyPivot.Rotation.X):0} ") + string.Concat(c.Walker.Feet.Select(f => { var q = c.ToLocal(f.target); var w = c.ToLocal(f.leg.Tip.GlobalPosition); return FormattableString.Invariant($"| {(f.leg.Front ? "a" : "r")}{(f.leg.Left ? "g" : "d")}{(f.stepping ? "^" : "_")} but {q.Z:0.00} sol+{f.target.Y - Sol(f.target):0.00} bout+{f.leg.Tip.GlobalPosition.Y - Sol(f.leg.Tip.GlobalPosition):0.00} "); }))); if (i < 150) { foreach (var l in c.Legs) genou[l] = l.Lower.Quaternion; continue; }
            loin += v * Dt; n++; var r = c.BodyPivot.Rotation; tang += Mathf.RadToDeg(r.X); roul += Mathf.RadToDeg(r.Z);
            foreach (var (l, pas, _) in c.Walker.Feet)
            {
                var q = l.Lower.Basis.Orthonormalized().GetRotationQuaternion(); pire = Mathf.Max(pire, Mathf.RadToDeg(q.AngleTo(genou[l].Normalized()))); genou[l] = q;
                var t = l.Tip.GlobalPosition; bool connu = avant.TryGetValue(l, out var av); avant[l] = (pas, t); if (pas || !connu || av.pas) continue;
                appuis++; if (t.Y - Sol(t) > 0.05f) hauts++; glisse += new Vector2(t.X - av.p.X, t.Z - av.p.Z).Length() / c.Legs.Count;
                // Écart perpendiculaire à la pente. Le talon se lève en fin d'appui : le jour se juge sur la moitié la plus à plat des appuis.
                float cos = Mathf.Cos(Mathf.DegToRad(_angle)); var e = semelles[l].Select(p => l.Foot.GlobalTransform * p).Select(p => (p.Y - Sol(p)) * cos).ToArray(); jours.Add(e.Max()); sous = Mathf.Max(sous, -e.Min());
            }
        }
        c.QueueFree(); jours.Sort(); if (jours.Count > 0) jour = jours[jours.Count / 2];
        return new[] { 100 * jour, 100 * sous, 100f * hauts / Mathf.Max(1, appuis), loin > 0.5f ? 100 * glisse / loin : 100 * glisse, pire, tang / n, roul / n };
    }

    async System.Threading.Tasks.Task Dessine(string[] noms)
    {
        DirAccess.MakeDirRecursiveAbsolute(_vues); var fond = new Color(0.215f, 0.23f, 0.255f);
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = fond, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.5f, 0.53f, 0.6f), AmbientLightEnergy = 0.75f, TonemapMode = Godot.Environment.ToneMapper.Filmic } });
        AddChild(new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.4f, LightColor = new Color(1f, 0.94f, 0.87f), RotationDegrees = new Vector3(-48, -35, 0), DirectionalShadowMaxDistance = 25f });
        AddChild(new DirectionalLight3D { LightEnergy = 0.45f, LightColor = new Color(0.62f, 0.72f, 0.85f), RotationDegrees = new Vector3(-18, 120, 0) });
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int x = -40; x < 40; x++) for (int z = -40; z < 40; z++)
        {
            st.SetColor(((x + z) & 1) == 0 ? new Color(0.33f, 0.32f, 0.30f) : new Color(0.27f, 0.265f, 0.255f)); st.SetNormal(new Vector3(0, 1, -Mathf.Tan(Mathf.DegToRad(_angle))).Normalized());
            Vector3 P(int i, int j) { var p = new Vector3((x + i) * 0.5f, 0, (z + j) * 0.5f); p.Y = Sol(p); return p; }
            foreach (var v in new[] { P(0, 0), P(1, 0), P(1, 1), P(0, 0), P(1, 1), P(0, 1) }) st.AddVertex(v);
        }
        AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 1f } });
        var cam = new Camera3D { Fov = 30 }; AddChild(cam); cam.MakeCurrent(); int al = _allure switch { "pas" => 1, "course" => 2, _ => 0 };
        foreach (var nom in noms) foreach (var (sens, cap) in Sens)
        {
            // Les images inutiles ne sont pas dessinées (demande --fixed-fps ; à revoir si des particules GPU arrivent).
            RenderingServer.RenderLoopEnabled = false; var c = Pose(Exemples.Get(nom), cap, true); float v = 0; for (int i = 0; i < 170; i++) { v = Mathf.MoveToward(v, Vise(c, al), 6f * Dt); Avance(c, cap, v); if (c.Position.Length() > 12f) { var saut = new Transform3D(Basis.Identity, -c.Position); c.Position = Vector3.Zero; c.Walker.Rebase(saut); } }
            for (int k = 0; k < _images; k++)
            {
            if (k > 0) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < 4; i++) Avance(c, cap, v); }
            // De profil par rapport à la pente en montée et en descente ; de face quand elle se tient en travers.
            float d = Mathf.Max(c.BodyLength * 2.0f, c.TopHeight * 2.4f); var vise = c.Position + Vector3.Up * c.TopHeight * 0.42f; var cote = new Vector3(sens == "biais" ? 0.8f : 1f, 0.12f, sens == "biais" ? 0.6f : 0f).Normalized();
            cam.Position = vise + cote * d; cam.LookAt(vise); RenderingServer.RenderLoopEnabled = true; for (int i = 0; i < 4; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{_vues}/{nom.Replace(':', '_')}-{sens.Replace('é', 'e')}{(_images > 1 ? $"-{k}" : "")}.png");
            }
            c.Free();
        }
    }
}
