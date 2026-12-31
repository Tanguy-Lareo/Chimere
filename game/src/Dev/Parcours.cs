using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Cellule;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// Le chemin réel d'un joueur, noirs compris. Les autres essais tournent en « automate » : ils sautent le menu montré avant les pièces, les passages
/// d'une scène à l'autre et l'attente du monde. Celui-ci tourne comme chez un joueur, sur un dossier vierge à lui (user://parcours-essai), et n'agit que
/// par des événements de souris et de clavier ; il lit l'état du jeu pour juger, jamais pour agir. Pendant chaque noir, il clique et tape au hasard.
///
///   godot --headless --path game res://scenes/Parcours.tscn [-- --pannes] [--out=dossier]
///   xvfb-run -a -s "-screen 0 1280x720x24" godot --path game --resolution 1280x720 --audio-driver Dummy --rendering-method forward_plus --rendering-driver vulkan res://scenes/Parcours.tscn -- --out=dossier
///
/// Sans --fixed-fps : le temps est le vrai. « --pannes » provoque une erreur dans chaque passage et vérifie que le joueur garde un écran où agir.
/// « --out » (avec affichage) garde une image de chaque arrivée. Code de sortie 0 si tout a marché.
/// </summary>
public partial class Parcours : Node
{
    public override void _Ready() => GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Joueuse { Name = "Joueuse", ProcessMode = ProcessModeEnum.Always });

    /// <summary>Tout ce que le moteur et le jeu signalent comme erreur, de n'importe quel fil.</summary>
    partial class Oreille : Logger
    {
        readonly List<string> _erreurs = new();
        public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
        {
            if (errorType != (int)ErrorType.Warning) Note(string.IsNullOrEmpty(rationale) ? $"{code} ({file}:{line})" : rationale);
        }
        public void Note(string e) { lock (_erreurs) _erreurs.Add(e); }
        public List<string> Prend() { lock (_erreurs) { var l = _erreurs.ToList(); _erreurs.Clear(); return l; } }
    }

    class Abandon : Exception { public Abandon(string m) : base(m) { } }

    partial class Joueuse : Node
    {
        readonly Oreille _oreille = new(); string _out, _dossier; int _controles, _echecs, _image, _gestes; Vector2 _souris = new(640, 360); readonly Random _r = new(5); float _tempsLeve;
        static bool Muet => DisplayServer.GetName() == "headless";
        ulong _debut, _etape;

        public override async void _Ready()
        {
            _debut = _etape = Time.GetTicksMsec(); bool pannes = false; foreach (var a in OS.GetCmdlineUserArgs()) { if (a == "--pannes") pannes = true; if (a.StartsWith("--out=")) _out = a[6..]; }
            Creatures.SkinWelder.ParLeJeu = Muet; OS.AddLogger(_oreille); TaskScheduler.UnobservedTaskException += Oubliee;
            _dossier = ProjectSettings.GlobalizePath("user://parcours-essai"); if (Directory.Exists(_dossier)) Directory.Delete(_dossier, true); Directory.CreateDirectory(_dossier);
            Session.DossierEssai = _dossier; Heritage.Chemin = "user://parcours-essai/cellule.json"; if (_out != null) Directory.CreateDirectory(_out);
            try
            {
                Controle("le jeu tourne comme chez un joueur", !Reglages.Automate); GetTree().ChangeSceneToFile("res://scenes/Titre.tscn"); await Images(1);
                if (pannes) await JouePannes(); else await Joue();
            }
            catch (Abandon x) { Controle(x.Message, false, "le parcours s'arrête là"); await Photo("arret"); }
            catch (Exception x) { Controle("l'essai lui-même", false, x.ToString()); }
            // Une tâche lancée sans être attendue ne dit son erreur qu'au passage du ramasse-miettes.
            await Images(2); GC.Collect(); GC.WaitForPendingFinalizers(); await Images(2); Erreurs("fin", null); TaskScheduler.UnobservedTaskException -= Oubliee; OS.RemoveLogger(_oreille);
            GD.Print($"[parcours] terminé : {_controles} contrôles, {_echecs} échec(s), {_gestes} gestes pendant les noirs, {(Time.GetTicksMsec() - _debut) / 1000f:0} s"); GetTree().Quit(_echecs == 0 ? 0 : 1);
        }

        void Oubliee(object _, UnobservedTaskExceptionEventArgs e) => _oreille.Note("erreur avalée par une tâche : " + e.Exception.InnerException);

        // ---------------------------------------------------------------- le parcours

        Node Scene => GetTree().CurrentScene; PhaseCellule C => Scene as PhaseCellule; Monde M => Scene as Monde; BuilderUi.Builder B => Scene as BuilderUi.Builder;

        async Task Joue()
        {
            await Attend("le menu s'affiche", () => Trouve("Nouvelle lignée") != null, 90); Controle("rien à reprendre sur un dossier vierge", Trouve("Reprendre") == null);
            await Attend("le décor du titre se montre", () => Scene is Titre { Pret: true }, 300); await Arrive<Titre>("titre");

            await Passe("Nouvelle lignée", () => C?.Prete == true, "cellule"); Controle("la cellule attend le choix, rien n'a joué sous le noir", C.Ui.Ecran && C.Eco.Temps == 0, $"{C.Eco.Temps:0.0} s"); await Arrive<PhaseCellule>("cellule-choix");
            await Clique("Chasseresse"); await Attend("le choix lance la partie", () => !C.Ui.Ecran, 10); var j = C.Eco.Joueur; var de = j.Pos;
            for (ulong t = Time.GetTicksMsec(); Time.GetTicksMsec() - t < 60000 && (C.Eco.Temps < 4 || j.Pos.DistanceTo(de) < 2);) { await Vers(new Vector2(900, 300 + 60 * Mathf.Sin(C.Eco.Temps * 2))); if (_r.Next(30) == 0) await Tape(Key.Space); }
            Controle("la cellule nage vers la souris", C.Eco.Vivant && j.Pos.DistanceTo(de) >= 2, $"{j.Pos.DistanceTo(de):0.0} de chemin en {C.Eco.Temps:0.0} s"); await Arrive<PhaseCellule>("cellule-jeu");

            await Tape(Key.Escape); await Attend("Échap ouvre la pause", () => C.Ui.Ecran, 10); await Photo("cellule-pause"); await Clique("Écran titre");
            // Sans attendre le décor : on reprend dès que le menu le propose, titre en plein travail.
            await Attend("le titre propose de reprendre la cellule", () => Trouve("Reprendre la cellule") != null, 90); var g = Gardee.Lit();
            await Passe("Reprendre la cellule", () => C?.Prete == true, "cellule reprise"); Controle("la cellule reprise est la même, le temps n'a pas passé sous le noir", !C.Ui.Ecran && C.Eco.Palier == g.Palier && _tempsLeve - g.Temps < 0.3f && C.Eco.Plan.Poses.Count == g.Organites.Count, $"{g.Temps:0.0} s gardées, {_tempsLeve:0.0} s à la levée du noir"); await Arrive<PhaseCellule>("cellule-reprise");

            GD.Print("[parcours]       POSÉ PAR L'ESSAI, et non joué : la cellule est mise au bord du monde (palier 5, croissance pleine)"); C.Eco.Palier = 4; C.Eco.Croissance = 1;
            await Attend("le bord du monde s'ouvre", () => Trouve("La terre") != null, 60); await Clique("La terre"); await Attend("l'épilogue propose un monde", () => Trouve("Choisir un monde") != null, 20); await Photo("cellule-epilogue");
            await Passe("Choisir un monde", () => Scene is Generateur { Pret: true }, "choix du monde"); await Arrive<Generateur>("choix-du-monde");
            await Naît();
            await Marche(); await Photo("monde-marche");
            await Tape(Key.Escape); await Attend("Échap met en pause", () => GetTree().Paused, 10); await Photo("monde-pause"); string nom = Session.Current.Name; int gen = Session.Lignee.F.Generation; await Clique("Écran titre");
            await Attend("le titre propose de reprendre la partie", () => Trouve($"Reprendre {nom}") != null, 90); Controle("la cellule a fait son temps", Trouve("Reprendre la cellule") == null); await Attend("le décor du titre se montre à nouveau", () => Scene is Titre { Pret: true }, 300); await Arrive<Titre>("titre-reprise");
            await Entre($"Reprendre {nom}"); Controle("la partie reprise est la même", Session.Current.Name == nom && Session.Lignee?.F.Generation == gen, $"{nom}, génération {gen}"); await Arrive<Monde>("monde-repris"); await Marche();
        }

        /// <summary>Du choix du monde à la planète, par l'atelier.</summary>
        async Task Naît()
        {
            await Passe("VIVRE ICI", () => B?.Creature != null, "atelier"); Controle("la bête proposée est intacte et peut naître", B.Blueprint.IsPlayable && B.Blueprint.ToJson() == Session.Current.ToJson() && Session.Lignee?.Permet(B.Blueprint) == true); await Arrive<BuilderUi.Builder>("atelier");
            await Entre("NAÎTRE"); await Arrive<Monde>("monde");
        }

        /// <summary>Un bouton qui mène à une planète : elle se construit d'un trait, les gestes y tombent entre deux étapes, comme ceux que livre le système.</summary>
        async Task Entre(string bouton)
        {
            int avant = _gestes; Patience.PendantLeNoir = Geste; await Clique(bouton);
            await Attend("la planète s'ouvre", () => M?.Ouvert == true || M == null && Scene is not null and not Titre and not BuilderUi.Builder, 400, () => { if (M is { Ouvert: false } && GetTree().Root.GuiDisableInput) Geste(); }); Patience.PendantLeNoir = null;
            Controle("des gestes sont tombés pendant le noir du monde", _gestes > avant + 5, $"{_gestes - avant}");
            Controle("rien n'a réagi sous le noir", !GetTree().Paused && M.Exploration?.Carte.Ouverte != true && !M.Joueur.SautDemande && Fait(M.Globe.Arrivee) < 1.5f && !Reglages.PleinEcran, $"à {Fait(M.Globe.Arrivee):0.0} m du départ");
        }

        float Fait(Vector3 de) => M.Globe.Ici(M.Joueur.GlobalPosition).AngleTo(de) * M.Globe.P.Rayon;

        async Task Marche()
        {
            var de = M.Globe.Ici(M.Joueur.GlobalPosition); ulong t = Time.GetTicksMsec(), calee = t; float loin = 0; Touche(Key.W, true);
            while (Time.GetTicksMsec() - t < 120000 && Fait(de) < 5 && M is { Survie.Mort: false })
            {
                await Images(1); if (Fait(de) > loin + 0.3f) { loin = Fait(de); calee = Time.GetTicksMsec(); }
                if (Time.GetTicksMsec() - calee > 6000) { calee = Time.GetTicksMsec(); Tourne(new Vector2(500, 0)); }   // un arbre : on regarde ailleurs
            }
            Touche(Key.W, false); Controle("la bête avance au clavier", M != null && Fait(de) >= 5, $"{Fait(de):0.0} m en {(Time.GetTicksMsec() - t) / 1000f:0.0} s");
        }

        // ---------------------------------------------------------------- les pannes

        async Task JouePannes()
        {
            async Task Menu(string bouton) { await Attend($"le menu propose « {bouton} »", () => Scene is Titre && Trouve(bouton) != null, 120); }
            async Task Rompu(string panne, Func<Task> geste, Func<bool> arrive, string ou)
            {
                Pannes.Voulue = panne; GD.Print($"[parcours]       panne « {panne} »"); await geste(); await Attend($"panne « {panne} » : {ou}", () => Pannes.Voulue == "" && arrive() && !Traversee.Ouvert, 300);
                await Attend("le noir s'en va", () => !Couvert() || Scene is Titre, 20); Controle("la vue et les commandes sont rendues", (Scene is Titre || !GetTree().Root.Disable3D) && !GetTree().Root.GuiDisableInput && !GetTree().Paused && Traversee.Caches == 0); Erreurs(panne, panne); await Photo("panne-" + panne);
            }
            Func<bool> titre = () => Scene is Titre && Trouve("Nouvelle lignée") != null;
            await Rompu("titre", () => Task.CompletedTask, () => titre() && Tous<Label>(Scene).All(l => l.Text != "Préparation…" || !l.IsVisibleInTree()), "le menu reste, sans attente sans fin");
            await Rompu("traversee", () => Clique("Nouvelle lignée"), titre, "retour au titre"); Controle("le joueur est prévenu", Tous<Label>(GetTree().Root).Any(l => l.Text.StartsWith("Le passage s’est refermé")));
            await Rompu("cellule-calcul", () => Clique("Nouvelle lignée"), titre, "retour au titre");
            await Rompu("cellule", () => Clique("Nouvelle lignée"), titre, "retour au titre");
            await Passe("Nouvelle lignée", () => C?.Prete == true, "cellule après trois pannes"); await Clique("Chasseresse"); await Attend("la cellule vit", () => C.Eco.Temps > 1, 60); await Tape(Key.Escape); await Attend("pause", () => C.Ui.Ecran, 10); await Clique("Écran titre");
            await Menu("Reprendre la cellule"); string garde = File.ReadAllText(Path.Combine(_dossier, "cellule-en-cours.json")); await Rompu("cellule", () => Clique("Reprendre la cellule"), titre, "retour au titre"); Controle("la cellule gardée n'a pas été abîmée", File.ReadAllText(Path.Combine(_dossier, "cellule-en-cours.json")) == garde && Trouve("Reprendre la cellule") != null);
            await Rompu("devoile", () => Clique("Naître sur la terre ferme"), () => Scene is Generateur { Pret: true }, "le choix du monde s'ouvre quand même");
            await Rompu("atelier", () => Clique("VIVRE ICI"), titre, "retour au titre");
            await Passe("Naître sur la terre ferme", () => Scene is Generateur { Pret: true }, "choix du monde"); await Passe("VIVRE ICI", () => B?.Creature != null, "atelier");
            await Rompu("monde", () => Clique("NAÎTRE"), titre, "retour au titre");
            await Rompu("monde-fin", () => Clique("Reprendre Chimère"), titre, "retour au titre");
            await Attend("la lignée née est gardée", () => Trouve("Reprendre Chimère") != null, 60); await Rompu("monde-devoile", () => Clique("Reprendre Chimère"), () => M?.Ouvert == true, "la planète s'ouvre quand même"); await Marche();
            await Tape(Key.Escape); await Attend("Échap met en pause", () => GetTree().Paused, 10); await Rompu("titre-devoile", () => Clique("Écran titre"), () => Scene is Titre { Pret: true }, "le décor se montre d'un coup");
        }

        // ---------------------------------------------------------------- verdict

        string Horloge => $"{(Time.GetTicksMsec() - _debut) / 1000f,6:0.0} s";
        void Controle(string nom, bool ok, string detail = "") { _controles++; if (!ok) _echecs++; GD.Print($"[parcours] {(ok ? "OK   " : "ÉCHEC")} {Horloge}  {nom}{(detail == "" ? "" : " : " + detail)}"); }

        /// <summary>Aucune erreur depuis la dernière fois, sauf celle provoquée, qui doit au contraire s'être dite.</summary>
        void Erreurs(string ou, string panne)
        {
            var l = _oreille.Prend(); var autres = l.Where(e => panne == null || !e.Contains($"{Pannes.Mot} : {panne}") && !(panne == "atelier" && e.Contains("scène à moitié montée"))).ToList();   // un _Ready coupé : le moteur dit l'erreur, le passage dit la suite
            if (panne != null) Controle("l'erreur est écrite", l.Count > autres.Count);
            Controle($"aucune {(panne == null ? "" : "autre ")}erreur ({ou})", autres.Count == 0, string.Join(" | ", autres.Distinct().Take(6).Select(e => e.Length > 600 ? e[..600] : e)));
        }

        /// <summary>Un fond uni et opaque couvre tout l'écran.</summary>
        bool Couvert() { var vue = GetViewport().GetVisibleRect(); return Tous<ColorRect>(GetTree().Root).Any(c => c.IsVisibleInTree() && c.Material == null && c.Color.A * Voile(c) > 0.9f && c.GetGlobalRect().Grow(2).Encloses(vue)); }
        static float Voile(CanvasItem c) { float a = c.SelfModulate.A; for (Node n = c; n is CanvasItem i; n = n.GetParent()) a *= i.Modulate.A; return a; }

        async Task Arrive<T>(string nom)
        {
            await Attend($"{nom} : le noir est levé", () => !Traversee.Ouvert && !Couvert(), 40); var r = GetTree().Root;
            Controle($"{nom} : la bonne scène", Scene is T, Scene?.GetType().Name); Controle($"{nom} : la 3D et les commandes sont rendues, rien ne reste caché", !r.Disable3D && !r.GuiDisableInput && Traversee.Caches == 0 && r.GetCamera3D() != null);
            ulong im = Engine.GetProcessFrames(); await Attend($"{nom} : le noir a disparu", () => !Tous<Traversee>(r).Any(), 20); await Attend($"{nom} : plus aucun mot d'attente", () => !Tous<Label>(r).Any(l => (l.Text is "Préparation…" or "L’eau se trouble…" or "Un monde se devine…" or "Un corps se cherche…") && l.IsVisibleInTree() && Voile(l) > 0.05f), 120); GD.Print($"[parcours]       {nom} : {Engine.GetProcessFrames() - im} images pour s'éclaircir"); await Photo(nom, true); Erreurs(nom, null); GD.Print($"[parcours]       {nom} : {(Time.GetTicksMsec() - _etape) / 1000f:0.0} s depuis l'arrivée d'avant"); _etape = Time.GetTicksMsec();
        }

        async Task Photo(string nom, bool juge = false)
        {
            if (Muet) return; for (int i = 0; i < 6; i++) await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var im = GetViewport().GetTexture().GetImage(); if (_out != null) im.SavePng($"{_out}/{_image++:00}-{nom}.png");
            if (!juge) return; im.Resize(32, 18, Image.Interpolation.Lanczos); float min = 1, max = 0; for (int x = 0; x < 32; x++) for (int y = 0; y < 18; y++) { float l = im.GetPixel(x, y).Luminance; (min, max) = (Mathf.Min(min, l), Mathf.Max(max, l)); }
            Controle($"{nom} : l'écran montre quelque chose", max - min > 0.12f, $"luminance de {min:0.00} à {max:0.00}");
        }

        // ---------------------------------------------------------------- temps

        async Task Images(int n) { for (int i = 0; i < n; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (Muet) OS.DelayMsec(4); } }
        async Task Attend(string quoi, Func<bool> f, float s, Action pendant = null)
        {
            ulong t = Time.GetTicksMsec(); while (!f()) { if (Time.GetTicksMsec() - t > s * 1000) throw new Abandon($"{quoi} : toujours pas après {s:0} s, scène {Scene?.GetType().Name ?? "absente"}"); await Images(1); pendant?.Invoke(); }
            Controle(quoi, true, $"{(Time.GetTicksMsec() - t) / 1000f:0.0} s");
        }

        /// <summary>Clique un bouton qui ouvre un passage, et harcèle le noir jusqu'à ce qu'il se lève.</summary>
        async Task Passe(string bouton, Func<bool> pret, string vers)
        {
            int avant = _gestes; bool leve = false; _tempsLeve = 0; var quitte = Scene; await Clique(bouton); await Attend($"{vers} : le noir tombe dès le clic", () => Traversee.Ouvert, 5); Geste();
            await Attend($"{vers} : prête", () => !Traversee.Ouvert && pret(), 300, () => { if (Traversee.Ouvert) { Geste(); leve = false; } else if (!leve) { leve = true; _tempsLeve = C?.Eco.Temps ?? 0; } });
            Controle($"{vers} : le noir a été harcelé, sans effet", _gestes > avant + 5 && Scene != quitte && !Reglages.PleinEcran && !GetTree().Paused, $"{_gestes - avant} gestes");
        }

        // ---------------------------------------------------------------- mains

        /// <summary>Un geste au hasard : touche, clic ou mouvement, livré tout de suite.</summary>
        void Geste()
        {
            var touches = new[] { Key.Escape, Key.Enter, Key.Space, Key.O, Key.M, Key.E, Key.F, Key.W, Key.F11, Key.Tab, Key.Down, Key.N, Key.C }; _gestes++; var vue = GetViewport().GetVisibleRect().Size;
            if (_gestes % 2 == 0) { var k = touches[_gestes / 2 % touches.Length]; Touche(k, true); Touche(k, false); }
            else { Souris(new Vector2(_r.Next((int)vue.X), _r.Next((int)vue.Y))); var b = _r.Next(4) == 0 ? MouseButton.Right : MouseButton.Left; Bouton(b, true); Bouton(b, false); }
            Input.FlushBufferedEvents();
        }

        static void Touche(Key k, bool bas) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, KeyLabel = k, Pressed = bas });
        async Task Tape(Key k) { Touche(k, true); await Images(2); Touche(k, false); await Images(1); }
        Transform2D Ecran => GetViewport().GetFinalTransform();
        void Bouton(MouseButton b, bool bas) { var p = Ecran * _souris; Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = bas, ButtonMask = !bas ? 0 : b == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right, Factor = 1 }); }
        void Souris(Vector2 p) { var rel = p - _souris; _souris = p; Input.ParseInputEvent(new InputEventMouseMotion { Position = Ecran * p, GlobalPosition = Ecran * p, Relative = Ecran.BasisXform(rel), ScreenRelative = Ecran.BasisXform(rel) }); }
        void Tourne(Vector2 rel) => Input.ParseInputEvent(new InputEventMouseMotion { Position = Ecran * _souris, GlobalPosition = Ecran * _souris, Relative = rel, ScreenRelative = rel });
        async Task Vers(Vector2 but) { var de = _souris; for (int k = 1; k <= 3; k++) { Souris(de.Lerp(but, k / 3f)); await Images(1); } }

        static IEnumerable<T> Tous<T>(Node n) where T : Node { foreach (var c in n.GetChildren()) { if (c is T t) yield return t; foreach (var d in Tous<T>(c)) yield return d; } }
        static string Dessus(Button b) => string.Join(" ", new[] { b.Text }.Concat(Tous<Label>(b).Select(l => l.Text)).Where(t => !string.IsNullOrWhiteSpace(t)));
        Button Trouve(string texte) => Tous<Button>(GetTree().Root).Where(b => !b.IsQueuedForDeletion() && b.IsVisibleInTree() && Dessus(b).Contains(texte, StringComparison.OrdinalIgnoreCase)).OrderBy(b => Dessus(b).Length).FirstOrDefault();

        /// <summary>Trouve le bouton à l'écran, mène la souris en son centre, vérifie que rien ne le couvre, clique.</summary>
        async Task Clique(string texte)
        {
            for (ulong t = Time.GetTicksMsec(); Time.GetTicksMsec() - t < 10000 && Trouve(texte) is not { Disabled: false };) await Images(1); var b = Trouve(texte) ?? throw new Abandon($"bouton « {texte} » introuvable"); if (b.Disabled) throw new Abandon($"bouton « {texte} » éteint");
            // Apparu à cette image, il n'est pas encore à sa place : on attend qu'il ne bouge plus.
            var place = b.GetGlobalRect(); for (int i = 0, calme = 0; i < 60 && calme < 3; i++) { await Images(1); if (!IsInstanceValid(b)) throw new Abandon($"bouton « {texte} » disparu"); var r = b.GetGlobalRect(); calme = r == place ? calme + 1 : 0; place = r; }
            await Vers(place.GetCenter()); await Images(1); var h = GetViewport().GuiGetHoveredControl(); Controle($"« {texte} » est sous la souris", h != null && (h == b || b.IsAncestorOf(h)), h == b ? "" : h?.GetPath().ToString() ?? "rien");
            Bouton(MouseButton.Left, true); await Images(2); Bouton(MouseButton.Left, false); await Images(1);
        }
    }
}
