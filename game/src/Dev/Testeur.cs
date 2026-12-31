using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// Le testeur : il joue une partie entière comme quelqu'un qui découvre, de l'écran titre à la reprise d'une partie quittée,
/// par le clavier et la souris seulement. Il lit l'état du jeu pour savoir où aller, jamais pour agir. À chaque écran, il
/// contrôle aussi que les textes tiennent dans la fenêtre et ne se recouvrent pas.
///
///   godot --headless --path game --fixed-fps 30 res://scenes/Partie.tscn -- [--milieu=terre|eau|air] [--bouche=algues|chair|deux]
///         [--clavier=azerty|qwerty] [--out=dossier] [--vues=nom,nom] [--reprise] [--sans-cellule] [--quitte-cellule] [--ages=60] [--depuis=4] [--un-age] [--graine=7] [--vers=Voûte]
///
/// « --out » demande un affichage (xvfb) et garde une image par étape, ou seulement celles que « --vues » nomme. « --reprise » relance le jeu et reprend la partie quittée ; « --ages » et « --depuis » : voir Testeur.Ages.cs ; « --quitte-cellule » s'arrête en pleine cellule, et avec « --reprise » la retrouve.
/// Tout ce qui se passe est écrit dans un journal, qu'on l'ait demandé ou non (« --journal=fichier », sinon user://partie-essai/journaux, les vingt derniers) :
/// chaque trajet, chaque coup, et l'état de la bête toutes les cinq secondes. Au premier échec, la sortie en recopie la dernière minute. « --trace » le montre aussi à l'écran.
/// Code de sortie 0 si tout a marché. Les parties vont dans user://partie-essai, jamais dans celles du joueur.
/// </summary>
public partial class Testeur : Node
{
    const float Ips = 30f;
    bool _trace; HashSet<string> _vues; string _out, _milieu = "terre", _regime = "chair"; bool _reprise, _sansCellule, _quitteCellule; int _i, _echecs, _image; int _graine = 7;
    Vector2 _souris = new(800, 450); readonly HashSet<Key> _tenues = new(); string _etape = "";
    readonly List<string> _temps = new(); readonly HashSet<string> _vus = new();

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; Guide.Synchrone = true; bool azerty = true;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a == "--trace") _trace = true; if (a.StartsWith("--vers=")) _vers = a[7..]; if (a.StartsWith("--out=")) _out = a[6..]; if (a.StartsWith("--milieu=")) _milieu = a[9..]; if (a.StartsWith("--bouche=")) _regime = a[9..]; if (a.StartsWith("--graine=")) _graine = int.Parse(a[9..]);
            if (a.StartsWith("--vues=")) _vues = a[7..].Split(',').ToHashSet(); if (a == "--clavier=qwerty") azerty = false; if (a == "--reprise") _reprise = true; if (a == "--sans-cellule") _sansCellule = true; if (a.StartsWith("--ages=")) _ages = float.Parse(a[7..], System.Globalization.CultureInfo.InvariantCulture); if (a == "--quitte-cellule") _quitteCellule = true; if (a == "--un-age") _unAge = true; if (a == "--sixieme") _sixieme = true; if (a.StartsWith("--depuis=")) _depuis = int.Parse(a[9..]);
        }
        Clavier.Impose(azerty); var dossier = ProjectSettings.GlobalizePath($"user://partie-essai/{_milieu}");
        if (!_reprise && Directory.Exists(dossier)) Directory.Delete(dossier, true); Directory.CreateDirectory(dossier);
        Session.DossierEssai = dossier; Cellule.Heritage.Chemin = $"user://partie-essai/{_milieu}/cellule.json";
        if (_out != null) { DirAccess.MakeDirRecursiveAbsolute(_out); GetViewport().Msaa3D = Viewport.Msaa.Disabled; GetViewport().Scaling3DScale = 0.7f; }
        OuvreJournal(); Dessine(false);   // demande --fixed-fps
        GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"); await Images(3);
        try { if (_reprise) await Reprend(); else await JoueTout(); }
        catch (Abandon x) { Controle(x.Message, false, "la partie s'arrête là"); }
        catch (Exception x) { _echecs++; GD.PrintErr("[partie] ÉCHEC exception " + x); Note("ÉCHEC exception " + x); Recopie("exception"); }
        Relache(); foreach (var t in _temps) GD.Print("[partie] " + t); if (_echecs > 0) GD.Print($"[partie] journal complet : {_cheminJournal}");
        GD.Print($"[partie] {_milieu}{(_reprise ? ", reprise" : "")} : {_echecs} échec(s) en {_i / Ips / 60:0.0} min de jeu");
        if (_echecs == 0 && _fin != null) { await _fin(); await Temps(3); GD.Print("[partie] ÉCHEC le bouton « Quitter » ne ferme pas le jeu"); GetTree().Quit(1); return; }
        GetTree().Quit(_echecs == 0 ? 0 : 1);
    }

    class Abandon : Exception { public Abandon(string m) : base(m) { } }
    Func<Task> _fin;   // dernier geste, joué quand tout est réussi : quitter par le menu

    async Task JoueTout()
    {
        await ÉcranTitre();
        if (!_sansCellule) await PhaseCellule(); if (_quitteCellule) { await Temps(1); _fin = () => Clique("Quitter"); return; }   // le jeu se ferme ; « --reprise --quitte-cellule » le relance
        await ChoisitMonde(); await PremièreCréature(); if (_depuis > 1) { await Arrive(); await Vieillit(_depuis); } else await VitSurPlanète(); if (_ages > 0) { await Prospère(); _fin = async () => { await Tape(Key.Escape); await Temps(0.5f); await Clique("Quitter le jeu"); }; return; } await MeurtEtRenaît(); await QuitteEtReprend();
    }

    // ---------------------------------------------------------------- verdict et temps

    float Seconde => _i / Ips;
    void Controle(string nom, bool ok, string detail = "") { if (_souple) { string dit = $"({nom} : {(ok ? "oui" : "non")}{(detail == "" ? "" : ", " + detail)})"; if (ok) Suit(dit); else Dit(dit); return; } if (!ok) _echecs++; string l = $"{(ok ? "OK   " : "ÉCHEC")} {Horloge} {nom}{(detail == "" ? "" : " : " + detail)}"; Note(l); GD.Print("[partie] " + l); if (!ok) Recopie(nom); }
    void Exige(string nom, bool ok, string detail = "") { if (!ok) throw new Abandon(nom + (detail == "" ? "" : " : " + detail)); Controle(nom, true, detail); }
    void Dit(string t) { Note($"      {Horloge} {t}"); GD.Print($"[partie]       {Horloge} {t}"); }
    /// <summary>Un détail : toujours au journal, à l'écran seulement avec « --trace ».</summary>
    void Suit(string t) { Note($"      {Horloge} {t}"); if (_trace) GD.Print($"[partie]       {Horloge} {t}"); }

    // ---------------------------------------------------------------- journal

    const long JournalMax = 24_000_000; StreamWriter _journal; string _cheminJournal; long _ecrit; int _recopies; readonly Queue<(int i, string t)> _derniers = new();
    void OuvreJournal()
    {
        _cheminJournal = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--journal=")) is { } j ? Path.GetFullPath(j[10..]) : Path.Combine(ProjectSettings.GlobalizePath("user://partie-essai/journaux"), $"{DateTime.Now:yyyyMMdd-HHmmss}-{_milieu}{(_reprise ? "-reprise" : "")}-{System.Environment.ProcessId}.log");
        var d = Path.GetDirectoryName(_cheminJournal); Directory.CreateDirectory(d); if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--journal="))) foreach (var v in Directory.GetFiles(d, "*.log").OrderByDescending(f => f, StringComparer.Ordinal).Skip(19)) File.Delete(v);
        _journal = new StreamWriter(_cheminJournal, false) { AutoFlush = true }; Note("options : " + string.Join(" ", OS.GetCmdlineUserArgs()));
    }
    void Note(string t)
    {
        _derniers.Enqueue((_i, t)); while (_derniers.Count > 400 || _derniers.Count > 0 && _i - _derniers.Peek().i > 60 * Ips) _derniers.Dequeue();
        if (_journal == null || _ecrit > JournalMax) return; _ecrit += t.Length; _journal.WriteLine(_ecrit > JournalMax ? "(journal plein, la suite manque)" : t);
    }
    /// <summary>La dernière minute, recopiée à la suite d'un échec : la cause est presque toujours dedans.</summary>
    void Recopie(string quoi) { if (_trace || _recopies++ >= 4) return; GD.Print($"[partie]   ┌ la minute avant « {quoi} »"); foreach (var (_, t) in _derniers.TakeLast(60)) GD.Print("[partie]   │ " + t); GD.Print("[partie]   └"); }

    /// <summary>L'état de la bête, toutes les cinq secondes.</summary>
    void Etat5()
    {
        if (_i % (5 * (int)Ips) != 0 || M is not { Survie: { } s, Joueur: { Bete: not null } j } m || GetTree().Paused) return; var d = m.Globe.Ici(j.GlobalPosition);
        string bete(Sauvage x) => $"{x.E.Nom} à {x.Pos.DistanceTo(j.GlobalPosition):0} m {x.Etat}{(x.Joueur ? " contre moi" : "")} {x.Vie:0}";
        Note($"      {Horloge} · ({d.X:0.0000} {d.Y:0.0000} {d.Z:0.0000}) {m.Sol.ZoneAt(j.GlobalPosition.X, j.GlobalPosition.Z)}, {(j.EnVol ? $"vole à {j.Altitude:0} m" : j.Plonge ? "plonge" : j.Nage ? "nage" : j.IsOnFloor() ? "au sol" : "en l'air")}, {j.VitesseSol:0.0} m/s | vie {s.Vie:0}/{s.VieMax:0} faim {s.Faim:0} soif {s.Soif:0} souffle {s.Souffle:0} endu {s.Endurance:0} | ADN {m.Aventure?.L.Adn} | touches {string.Join("+", _tenues)} | « {s.Invite} » « {m.Aventure?.Guide.Conseil} » | {string.Join(" ; ", m.Sauvages.Betes.Where(x => x.Vivante).OrderBy(x => x.Pos.DistanceTo(j.GlobalPosition)).Take(3).Select(bete))}");
    }
    void Repere(string quoi) { if (_vus.Add(quoi)) _temps.Add($"{Horloge}  {quoi}"); }
    string Horloge => $"{(int)(Seconde / 60)}:{(int)Seconde % 60:00}";

    async Task Images(int n) { for (int k = 0; k < n; k++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); _i++; Releve(); Etat5(); } }
    Task Temps(float s) => Images(Mathf.Max(1, Mathf.RoundToInt(s * Ips)));
    async Task<bool> Attend(Func<bool> f, float s) { for (int k = 0; k < s * Ips; k++) { if (f()) return true; await Images(1); } return f(); }
    /// <summary>Attend un travail de fond, qui prend du temps réel et non du temps de jeu.</summary>
    async Task<bool> AttendVrai(Func<bool> f, float s) { ulong t = Time.GetTicksMsec(); while (!f() && Time.GetTicksMsec() - t < s * 1000) { await Images(1); OS.DelayMsec(8); } return f(); }

    /// <summary>Une image de l'étape, et le contrôle des textes à l'écran.</summary>
    async Task Regarde(string nom, bool textes = true)
    {
        _etape = nom; if (textes) Textes(nom);
        if (_out == null || _vues != null && !_vues.Contains(nom)) return;
        Dessine(true); for (int k = 0; k < 2; k++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SaveJpg($"{_out}/{_image++:00}-{nom}.jpg", 0.92f); Dessine(false);
    }

    /// <summary>L'écran n'est pas dessiné entre deux images gardées ; les petites vues (vignettes de l'atelier) le restent. Couper la boucle de rendu ne suffirait pas : dès qu'un maillage est en attente, Godot dessine quand même tout.</summary>
    void Dessine(bool oui) { RenderingServer.RenderLoopEnabled = _out != null; if (_out != null) RenderingServer.ViewportSetActive(GetViewport().GetViewportRid(), oui); }

    // ---------------------------------------------------------------- mains

    /// <summary>Touche désignée par sa place (ZQSD, Espace, Échap…).</summary>
    void Place(Key physique, bool bas) => Envoie(physique, Clavier.LettreA(physique), bas);
    /// <summary>Touche désignée par la lettre que l'aide montre.</summary>
    void Lettre(Key lettre, bool bas) => Envoie(Clavier.PlaceDe(lettre), lettre, bas);
    void Envoie(Key physique, Key lettre, bool bas)
    {
        if (_tenues.Contains(physique) == bas) return; if (bas) _tenues.Add(physique); else _tenues.Remove(physique);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = physique, Keycode = lettre, KeyLabel = lettre, Pressed = bas });
    }
    async Task Tape(Key lettre, int n = 3) { Lettre(lettre, true); await Images(n); Lettre(lettre, false); await Images(2); }
    void Relache() { foreach (var k in _tenues.ToList()) Place(k, false); }

    async Task Ecrit(string t)
    {
        foreach (char c in t)
        {
            var k = OS.FindKeycodeFromString(char.ToUpperInvariant(c).ToString());
            foreach (bool bas in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = Clavier.PlaceDe(k), Unicode = bas ? c : 0, Pressed = bas }); await Images(2);
        }
    }

    Transform2D Ecran => GetViewport().GetFinalTransform();
    void Bouton(MouseButton b, bool bas, bool maj = false)
    {
        var p = Ecran * _souris; MouseButtonMask m = b switch { MouseButton.Left => MouseButtonMask.Left, MouseButton.Right => MouseButtonMask.Right, _ => 0 };
        Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = bas, ButtonMask = bas ? m : 0, ShiftPressed = maj, Factor = 1 });
    }
    async Task Clic(MouseButton b = MouseButton.Left) { Bouton(b, true); await Images(3); Bouton(b, false); await Images(2); }
    async Task Molette(int crans) { var b = crans > 0 ? MouseButton.WheelUp : MouseButton.WheelDown; for (int k = 0; k < Mathf.Abs(crans); k++) { Bouton(b, true); await Images(1); Bouton(b, false); await Images(2); } }

    void Souris(Vector2 p, MouseButtonMask tenu = 0)
    {
        var rel = p - _souris; _souris = p; var e = Ecran; Input.ParseInputEvent(new InputEventMouseMotion { Position = e * p, GlobalPosition = e * p, Relative = e.BasisXform(rel), ScreenRelative = e.BasisXform(rel), ButtonMask = tenu });
    }
    /// <summary>Souris prise par le jeu : seul le mouvement compte.</summary>
    void Tourne(Vector2 rel) { var p = Ecran * _souris; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = rel, ScreenRelative = rel }); }
    async Task Vers(Vector2 but, float s = 0.25f, MouseButtonMask tenu = 0)
    {
        var de = _souris; int n = Mathf.Max(2, Mathf.RoundToInt(s * Ips)); for (int k = 1; k <= n; k++) { Souris(de.Lerp(but, Mathf.SmoothStep(0, 1, k / (float)n)), tenu); await Images(1); }
    }

    // ---------------------------------------------------------------- yeux

    static string Dessus(Button b) => string.Join(" ", new[] { b.Text, (b as BuilderUi.BoutonOutil)?.Nom }.Concat(b.FindChildren("*", "Label", true, false).OfType<Label>().Select(l => l.Text)).Where(t => !string.IsNullOrWhiteSpace(t)));
    static IEnumerable<T> Tous<T>(Node n) where T : Node { foreach (var c in n.GetChildren()) { if (c is T t) yield return t; foreach (var d in Tous<T>(c)) yield return d; } }

    Button Trouve(string texte) => Tous<Button>(GetTree().Root).Where(b => !b.IsQueuedForDeletion() && b.IsVisibleInTree() && Dessus(b).Contains(texte, StringComparison.OrdinalIgnoreCase))
        .OrderBy(b => Dessus(b).Length).FirstOrDefault();

    /// <summary>Lit l'écran, trouve le bouton, y mène la souris, vérifie que rien ne le couvre, clique.</summary>
    async Task Clique(string texte, float attente = 6f)
    {
        await Attend(() => Trouve(texte) is { Disabled: false }, attente); var b = Trouve(texte); if (b == null) throw new Abandon($"bouton « {texte} » introuvable à l'écran « {_etape} »");
        if (b.Disabled) throw new Abandon($"bouton « {texte} » éteint à l'écran « {_etape} »"); await Clique(b, texte);
    }
    async Task Clique(Control c, string nom)
    {
        await Vers(c.GetGlobalRect().GetCenter()); await Images(2); var h = GetViewport().GuiGetHoveredControl();
        if (h != c && (h == null || !c.IsAncestorOf(h))) Controle($"« {nom} » se laisse cliquer", false, $"sous la souris : {h?.GetPath().ToString() ?? "rien"}");
        await Clic();
    }

    static float Visible(CanvasItem c) { float a = 1; for (Node n = c; n is CanvasItem i; n = n.GetParent()) { if (!i.Visible) return 0; a *= i.Modulate.A; if (n == c) a *= i.SelfModulate.A; } return a; }

    /// <summary>Textes coupés, sortis de la fenêtre, ou l'un sur l'autre.</summary>
    void Textes(string ecran)
    {
        var vue = GetViewport().GetVisibleRect(); var racine = GetTree().Root; var l = new List<(Control c, string t, Rect2 r)>(); Node dessus = null;
        // Un grand voile sombre cache ce qui est dessous : on ne juge que ce qu'il porte.
        foreach (var v in Tous<ColorRect>(racine)) if (v.IsVisibleInTree() && v.Material == null && v.Color.A * Visible(v) > 0.4f && v.GetGlobalRect().Grow(2).Encloses(vue) && Tous<Label>(v).Any()) dessus = v;
        foreach (var c in Tous<Control>(dessus ?? racine))
        {
            if (!c.IsVisibleInTree() || Visible(c) < 0.15f) continue; string t = (c as Label)?.Text ?? (c as Button)?.Text ?? (c is LineEdit e ? e.Text == "" ? e.PlaceholderText : e.Text : null); if (string.IsNullOrWhiteSpace(t)) continue;
            var r = c is Label x ? Encre(x) : c.GetGlobalRect(); var coupe = c.GetParent(); while (coupe != null && coupe is not ScrollContainer) coupe = coupe.GetParent();
            if (coupe is ScrollContainer s && !s.GetGlobalRect().Intersects(r)) continue;
            if (!vue.Grow(1).Encloses(r) && coupe == null) Dépasse(ecran, $"« {Court(t)} » sort de la fenêtre ({r.Position.X:0};{r.Position.Y:0} à {r.End.X:0};{r.End.Y:0}, fenêtre {vue.Size.X:0}×{vue.Size.Y:0})");
            if (Coupé(c)) Dépasse(ecran, $"« {Court(t)} » est coupé");
            if (c is Label && c.GetParent() is not Button) l.Add((c, t, r));
        }
        for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++)
            if (l[i].r.Grow(-2).Intersects(l[j].r.Grow(-2)) && !l[i].c.IsAncestorOf(l[j].c) && !l[j].c.IsAncestorOf(l[i].c)) Dépasse(ecran, $"« {Court(l[i].t)} » et « {Court(l[j].t)} » se recouvrent");
    }
    readonly HashSet<string> _dits = new();
    void Dépasse(string ecran, string quoi) { if (_dits.Add(quoi)) Controle($"textes de l'écran « {ecran} »", false, quoi); }
    static string Court(string t) => (t = t.Replace("\n", " / ")).Length > 60 ? t[..57] + "…" : t;
    static bool Coupé(Control c) => c switch
    {
        Label l => l.AutowrapMode == TextServer.AutowrapMode.Off && l.GetThemeFont("font").GetMultilineStringSize(l.Text, fontSize: l.GetThemeFontSize("font_size")).X > l.Size.X + 1,
        LineEdit e => e.GetThemeFont("font").GetStringSize(e.Text == "" ? e.PlaceholderText : e.Text, fontSize: e.GetThemeFontSize("font_size")).X > e.Size.X - 14,
        Button b => b.ClipText && b.GetThemeFont("font").GetStringSize(b.Text, fontSize: b.GetThemeFontSize("font_size")).X > b.Size.X - 2, _ => false,
    };
    /// <summary>Place réellement occupée par les lettres d'une étiquette.</summary>
    static Rect2 Encre(Label l)
    {
        var f = l.GetThemeFont("font"); int c = l.GetThemeFontSize("font_size"); var g = l.GetGlobalRect(); var t = f.GetMultilineStringSize(l.Text, HorizontalAlignment.Left, l.AutowrapMode == TextServer.AutowrapMode.Off ? -1 : g.Size.X, c);
        float x = l.HorizontalAlignment switch { HorizontalAlignment.Center => (g.Size.X - t.X) / 2, HorizontalAlignment.Right => g.Size.X - t.X, _ => 0 }, y = l.VerticalAlignment switch { VerticalAlignment.Center => (g.Size.Y - t.Y) / 2, VerticalAlignment.Bottom => g.Size.Y - t.Y, _ => 0 };
        return new Rect2(g.Position + new Vector2(x, y), t);
    }
}
