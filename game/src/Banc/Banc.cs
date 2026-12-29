using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;

namespace Chimere.Banc;

/// <summary>
/// Banc d'essai de marche. Depuis le builder (« Tester la marche »), la créature en cours parcourt la
/// piste sous les yeux du joueur, avec un bilan. En ligne de commande :
/// godot --headless --fixed-fps 60 --path game res://scenes/Banc.tscn -- --suite [--out=/dossier]
/// fait courir toutes les créatures d'exemple côte à côte, écrit le bilan et sort en erreur s'il y a un défaut.
/// S'y ajoutent des chimères tirées au sort, toujours les mêmes (--hasard=12, --depuis=1).
/// Options : --creature=nom (une seule ; avec --suite, sans affichage), --shot=/dossier (une capture par épreuve).
/// </summary>
public partial class Banc : Node3D
{
    readonly List<Coureur> _coureurs = new();
    Camera3D _cam;
    Label _titre, _mesures;
    ProgressBar _barre;
    PanelContainer _bilan;
    CanvasLayer _calque;
    bool _suite, _termine;
    string _out, _shot;
    int _derniere = -1, _hasard = 12, _depuis = 1, _extremes;
    double _pause;
    float _angle = Mathf.DegToRad(68f);
    Vector3 _vise;
    readonly List<double> _images = new();
    ulong _avant;

    public override void _Ready()
    {
        PartRegistry.EnsureLoaded();
        string nom = null; string[] noms = null;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a == "--suite") _suite = true;
            if (a.StartsWith("--creature=")) nom = a[11..];
            if (a.StartsWith("--creatures=")) { _suite = true; noms = a[12..].Split(','); }   // plusieurs à la fois, puis on ferme
            if (a.StartsWith("--extremes=")) { _suite = true; _extremes = int.Parse(a[11..]); }   // bêtes délirantes tirées au sort
            if (a.StartsWith("--hasard=")) _hasard = int.Parse(a[9..]);
            if (a.StartsWith("--depuis=")) _depuis = int.Parse(a[9..]);
            if (a.StartsWith("--trace=")) Coureur.Trace = int.Parse(a[8..]);
            if (a.StartsWith("--out=")) _out = a[6..];
            if (a.StartsWith("--shot=")) _shot = a[7..];
        }
        var plans = _extremes > 0 ? Enumerable.Range(_depuis, _extremes).Select(Exemples.Extreme).ToList() : noms != null ? noms.Select(Exemples.Get).ToList() : _suite && nom == null ? Exemples.Noms.Select(Exemples.Get).Concat(Enumerable.Range(_depuis, _hasard).Select(Exemples.Hasard)).ToList()
            : new List<CreatureBlueprint> { nom != null ? Exemples.Get(nom) : Session.Current ?? Exemples.Get("poney") };
        // « --part=2/3 » : la suite coupée en morceaux, à lancer côte à côte.
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--part=")) is { } part) { int k = part[7..].Split('/')[0].ToInt(), n0 = part[7..].Split('/')[1].ToInt(); plans = plans.Where((_, i) => i % n0 == k - 1).ToList(); }
        // Une bête marine (des nageoires, aucune patte) ne marche pas : la suite la laisse à l'essai de nage du monde, et le dit.
        if (_suite && nom == null && plans.RemoveAll(b => b.Nageuse && !Slots.Membres.Any(b.IsGrounded)) is > 0 and var n) GD.Print($"[banc] {n} bête(s) marine(s) non jugée(s) à la marche");
        Decor();
        for (int i = 0; i < plans.Count; i++)
        {
            var c = new Coureur { Plan = plans[i], Position = new Vector3(i * 14f, 0, 0) };
            c.AddChild(Piste.Sol(9f, new Color(0.30f, 0.29f, 0.28f)));
            AddChild(c);
            _coureurs.Add(c);
        }
        if (!_suite) Interface();
    }

    void Decor()
    {
        var brume = new Color(0.205f, 0.22f, 0.245f);
        AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Color, BackgroundColor = brume,
                AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.42f, 0.46f, 0.54f), AmbientLightEnergy = 0.7f,
                TonemapMode = Environment.ToneMapper.Filmic, FogEnabled = true, FogLightColor = brume, FogDensity = 0.03f,
            },
        });
        AddChild(new DirectionalLight3D { ShadowEnabled = true, LightEnergy = 1.5f, LightColor = new Color(0.85f, 0.89f, 0.97f), RotationDegrees = new Vector3(-36, 62, 0), DirectionalShadowMaxDistance = 30f });
        _cam = new Camera3D { Fov = 42 };
        AddChild(_cam);
    }

    void Interface()
    {
        _calque = new CanvasLayer();
        AddChild(_calque);
        var racine = new Control { Theme = Ui.CreerTheme(), MouseFilter = Control.MouseFilterEnum.Ignore };
        racine.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _calque.AddChild(racine);
        var p = new PanelContainer { Position = new Vector2(16, 16), CustomMinimumSize = new Vector2(340, 0) };
        racine.AddChild(p);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        p.AddChild(v);
        v.AddChild(Ui.Titre("Essai de marche"));
        _titre = Ui.Texte("", 16, Ui.TurquoiseVif);
        v.AddChild(_titre);
        _barre = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 6), MaxValue = 1, Step = 0.001 };
        _barre.AddThemeStyleboxOverride("background", Ui.Plat(Ui.FondCreux, Ui.BordDoux, 2, 0));
        _barre.AddThemeStyleboxOverride("fill", Ui.Plat(Ui.Turquoise, null, 2, 0));
        v.AddChild(_barre);
        _mesures = Ui.Texte("", 14, Ui.Os);
        v.AddChild(_mesures);
        v.AddChild(Ui.Texte("Échap : retour à l’atelier", 13, Ui.OsTerne));

        _bilan = new PanelContainer { Visible = false };
        racine.AddChild(_bilan);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_suite) return;
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) Retour();
        if (e is InputEventMouseMotion { ButtonMask: not 0 } m) _angle -= m.Relative.X * 0.006f;
    }

    void Retour() => GetTree().ChangeSceneToFile("res://scenes/Builder.tscn");

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        if (_avant != 0) _images.Add((now - _avant) / 1000.0);
        _avant = now;
        if (_suite)
        {
            if (!_termine && _coureurs.All(c => c.Fini)) { _termine = true; Publie(); }
            return;
        }
        var co = _coureurs[0];
        Camera(co, (float)delta);
        if (_termine) return;
        var r = co.Releves[co.Epreuve];
        _titre.Text = Piste.Epreuves[co.Epreuve].Nom;
        _barre.Value = co.Avancement;
        _mesures.Text = $"Vitesse   {N(r.Vitesse, "0.0")} m/s\nCadence   {N(r.Cadence, "0.0")} pas/s\nPieds décollés   {N(r.TauxDecolle, "0")} %\nGlissement   {N(r.GlisseParMetre, "0.0")} cm/m\nImages   {N((float)Engine.GetFramesPerSecond(), "0")} par seconde";
        if (_shot != null && co.Epreuve != _derniere && r.Temps > 1.1f)
        {
            _derniere = co.Epreuve;
            DirAccess.MakeDirRecursiveAbsolute(_shot);
            GetViewport().GetTexture().GetImage().SavePng($"{_shot}/{co.Plan.Name}-{co.Epreuve}.png");
        }
        if (co.Fini) { _termine = true; MontreBilan(co); }
    }

    void Camera(Coureur co, float dt)
    {
        var b = co.Bete;
        var centre = b.GlobalPosition + new Vector3(0, b.TopHeight * 0.5f, 0);
        _vise = _vise == Vector3.Zero ? centre : _vise.Lerp(centre, 1f - Mathf.Exp(-6f * dt));
        float d = 2.4f + Mathf.Max(b.BodyLength, b.TopHeight) * 1.5f;
        _cam.Position = _vise + new Vector3(Mathf.Sin(_angle), 0.24f, Mathf.Cos(_angle)) * d;
        _cam.LookAt(_vise);
    }

    static string N(float v, string f) => v.ToString(f, CultureInfo.GetCultureInfo("fr-FR"));

    void MontreBilan(Coureur co)
    {
        GD.Print(Tableau());
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        _bilan.AddChild(v);
        var defauts = co.Defauts();
        v.AddChild(Ui.Titre(defauts.Count == 0 ? "Marche propre" : "Marche à revoir"));
        v.AddChild(Ui.Texte($"{co.Plan.Name}, {co.Posture()}", 15, co.Bete.BalanceMargin < 0 ? Ui.Rouge.Lightened(0.25f) : Ui.OsTerne));
        var g = new GridContainer { Columns = 6 };
        g.AddThemeConstantOverride("h_separation", 22); g.AddThemeConstantOverride("v_separation", 6);
        foreach (var t in new[] { "Épreuve", "Vitesse", "Cadence", "Décollé", "Glisse", "" }) g.AddChild(Ui.Intertitre(t));
        for (int i = 0; i < co.Releves.Length; i++)
        {
            var r = co.Releves[i]; bool ok = r.Defauts().Count == 0;
            g.AddChild(Ui.Texte(Piste.Epreuves[i].Nom, 14));
            g.AddChild(Ui.Texte($"{N(r.Vitesse, "0.0")} m/s", 14)); g.AddChild(Ui.Texte($"{N(r.Cadence, "0.0")} /s", 14));
            g.AddChild(Ui.Texte($"{N(r.TauxDecolle, "0")} %", 14)); g.AddChild(Ui.Texte($"{N(r.GlisseParMetre, "0.0")} cm/m", 14));
            g.AddChild(Ui.Texte(ok ? "bon" : "défaut", 14, ok ? Ui.Vert : Ui.Rouge.Lightened(0.25f)));
        }
        v.AddChild(g);
        foreach (var d in defauts.Take(5)) v.AddChild(Ui.Texte(d, 13, Ui.Rouge.Lightened(0.25f)));
        var (moy, pire) = Images();
        v.AddChild(Ui.Texte($"Affichage : {N((float)(1000 / moy), "0")} images par seconde en moyenne, {N((float)(1000 / pire), "0")} dans les 1 % les plus lentes", 13, Ui.OsTerne));
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 8);
        var encore = Ui.Bouton_("Recommencer"); encore.Pressed += () => GetTree().ReloadCurrentScene();
        var retour = Ui.Bouton_("Retour à l’atelier"); retour.Pressed += Retour;
        h.AddChild(encore); h.AddChild(retour);
        v.AddChild(h);
        _bilan.Visible = true;
        _bilan.ResetSize();
        var vp = GetViewport().GetVisibleRect().Size;
        _bilan.Position = new Vector2(vp.X - _bilan.GetCombinedMinimumSize().X - 16, 16);
        if (_shot != null) FinCapture(co);
    }

    async void FinCapture(Coureur co)
    {
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetViewport().GetTexture().GetImage().SavePng($"{_shot}/{co.Plan.Name}-bilan.png");
        GetTree().Quit(co.Defauts().Count == 0 ? 0 : 1);
    }

    (double moyenne, double pire) Images()
    {
        var t = _images.Skip(10).OrderBy(x => x).ToList();
        if (t.Count == 0) return (16.7, 16.7);
        return (t.Average(), t.Skip((int)(t.Count * 0.99)).DefaultIfEmpty(t[^1]).Average());
    }

    string Tableau()
    {
        var sb = new StringBuilder();
        sb.AppendLine("| Créature | Appuis | Course | Posture | Pire décollement | Pire glissement | En l'air au pas | Pied le plus enfoncé | Garde du ventre | Genou (max par image) | Secousses de la tête | Vie à l'arrêt | Allonge d'attaque | Assemblage | Verdict |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var c in _coureurs)
        {
            var d = c.Defauts();
            sb.AppendLine($"| {c.Plan.Name} | {c.Bete.Legs.Count} pattes | {N(c.Releves[1].Vitesse, "0.0")} m/s | {c.Posture()} | {N(c.Releves.Max(r => r.TauxDecolle), "0.0")} % | {N(c.Releves.Max(r => r.GlisseParMetre), "0.0")} cm/m | {N(c.Releves.Where(r => !r.Course).Max(r => r.TauxVol), "0")} % | {N(c.Releves.Max(r => r.Enfonce) * 100, "0.0")} cm | {N(c.Releves.Min(r => r.VentreMin) * 100, "0")} cm | {N(c.Releves.Max(r => r.Genou), "0")}° | {N(c.Releves.Max(r => r.Secousse), "0")} m/s² | {N(c.Releves[Piste.Place].Vie * 1000, "0")} mm | {N(c.Releves[Piste.Gestes].Allonge * 100, "0")} cm | {N((float)c.AssemblageMs, "0")} ms | {(d.Count == 0 ? "bon" : $"{d.Count} défaut(s)")} |");
        }
        foreach (var c in _coureurs) foreach (var d in c.Graves()) sb.AppendLine($"- GRAVE {c.Plan.Name}, {d}");
        foreach (var c in _coureurs) foreach (var d in c.Defauts()) sb.AppendLine($"- {c.Plan.Name}, {d}");
        return sb.ToString();
    }

    void Publie()
    {
        string t = Tableau() + "\n" + string.Concat(_coureurs.Where(c => c.Plan.Name.StartsWith("extreme")).Select(c => $"* {c.Plan.Name} : {Exemples.Decrit(c.Plan)} | {c.Bete.Walker.Bilan()}\n"));
        var (moy, _) = Images();
        t += $"\nCalcul : {N((float)moy, "0.00")} ms par image pour {_coureurs.Count} créatures ensemble (sans affichage).\n";
        GD.Print(t);
        if (_out != null)
        {
            DirAccess.MakeDirRecursiveAbsolute(_out);
            using var f = FileAccess.Open(_out + "/banc-marche.md", FileAccess.ModeFlags.Write);
            f.StoreString("# Banc de marche\n\n" + t);
        }
        int bons = _coureurs.Count(c => c.Defauts().Count == 0);
        GD.Print($"[banc] {bons} bonnes sur {_coureurs.Count} ({N(100f * bons / _coureurs.Count, "0")} %), {_coureurs.Count(c => c.Graves().Count > 0)} grave(s)");
        int n = _coureurs.Sum(c => c.Defauts().Count);
        GD.Print($"[banc] terminé, {n} défaut(s)");
        GetTree().Quit(n == 0 ? 0 : 1);
    }
}
