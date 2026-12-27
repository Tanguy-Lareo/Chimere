using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// Joue une partie complète et la filme : assemblage dans le builder, exploration, chasse, repas, eau.
/// Tout passe par de vrais événements clavier et souris, comme pour un joueur. À lancer avec --fixed-fps 30 :
/// res://scenes/Partie.tscn -- [--out=/dossier] [--de=0 --a=99999] [--echelle=0.7]
/// Sans « --out », la partie est jouée sans rien dessiner (répétition). Hors de l'intervalle filmé, non plus.
/// </summary>
public partial class Partie : Node
{
    public override void _Ready() => GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Pilote());

    partial class Pilote : Node
    {
        string _out;
        int _de, _a = int.MaxValue, _tous = 1, _i;
        Vector2 _souris = new(1000, 520), _elanCam;
        Calque _calque;

        public override async void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            foreach (var a in OS.GetCmdlineUserArgs())
            {
                if (a.StartsWith("--out=")) _out = a[6..];
                if (a.StartsWith("--de=")) _de = int.Parse(a[5..]);
                if (a.StartsWith("--a=")) _a = int.Parse(a[4..]);
                if (a.StartsWith("--tous=")) _tous = int.Parse(a[7..]);
                if (a.StartsWith("--echelle=")) GetViewport().Scaling3DScale = float.Parse(a[10..], System.Globalization.CultureInfo.InvariantCulture);
            }
            if (_out != null) DirAccess.MakeDirRecursiveAbsolute(_out);
            // Rien n'est dessiné hors de l'intervalle filmé ; demande --fixed-fps.
            RenderingServer.RenderLoopEnabled = Filme(0);
            RenderingServer.FramePostDraw += () => { if (Filme(_i)) GetViewport().GetTexture().GetImage().SaveJpg($"{_out}/{_i:00000}.jpg", 0.95f); };
            var couche = new CanvasLayer { Layer = 90 };
            AddChild(couche);
            _calque = new Calque { MouseFilter = Control.MouseFilterEnum.Ignore };
            _calque.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            couche.AddChild(_calque);
            GetTree().ChangeSceneToFile("res://scenes/Builder.tscn");
            await Images(3);
            await Assemble();
            await Joue();
            Note("fin");
            GetTree().Quit();
        }

        bool Filme(int i) => _out != null && i >= _de && i <= _a && i % _tous == 0;
        void Note(string quoi) => GD.Print($"[partie] {Time.GetTicksMsec() / 1000f:0.0}s-mur dessin={RenderingServer.RenderLoopEnabled} {_i} ({_i / 30f:0.0} s) {quoi}");

        async Task Images(int n)
        {
            for (int k = 0; k < n; k++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                _i++;
                RenderingServer.RenderLoopEnabled = Filme(_i);
            }
        }
        Task Temps(float s) => Images(Mathf.RoundToInt(s * 30f));

        /// <summary>Répétition sans affichage : la souris ne peut pas y être capturée, on la remplace.</summary>
        static bool Muet => DisplayServer.GetName() == "headless";

        // ---------------------------------------------------------------- mains
        void Touche(Key k, bool bas)
        {
            if (_calque.Tenues.Contains(k) == bas) return;
            if (bas) _calque.Tenues.Add(k); else _calque.Tenues.Remove(k);
            _calque.QueueRedraw();
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = bas });
        }
        void Seules(params Key[] ks)
        {
            foreach (var k in _calque.Tenues.ToList()) if (!ks.Contains(k)) Touche(k, false);
            foreach (var k in ks) Touche(k, true);
        }
        void Bouton(MouseButton b, bool bas)
        {
            var p = GetViewport().GetFinalTransform() * _souris;
            _calque.Clic = bas; _calque.QueueRedraw();
            Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = bas, ButtonMask = bas ? (b == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right) : 0 });
        }
        async Task Clic() { Bouton(MouseButton.Left, true); await Images(3); Bouton(MouseButton.Left, false); await Images(1); }

        /// <summary>Mène le curseur vers un point, départ et arrivée en douceur.</summary>
        async Task Vers(Vector2 but, float s, MouseButtonMask tenu = 0)
        {
            var de = _souris; int n = Mathf.Max(2, Mathf.RoundToInt(s * 30));
            var xf = GetViewport().GetFinalTransform();
            for (int k = 1; k <= n; k++)
            {
                float t = k / (float)n; t = t * t * t * (t * (6 * t - 15) + 10);
                var p = de.Lerp(but, t) + (but - de).Orthogonal() * 0.06f * Mathf.Sin(t * Mathf.Pi);
                var rel = p - _souris; _souris = p; _calque.Curseur = p; _calque.QueueRedraw();
                Input.ParseInputEvent(new InputEventMouseMotion { Position = xf * p, GlobalPosition = xf * p, Relative = rel, ScreenRelative = rel, ButtonMask = tenu });
                await Images(1);
            }
        }

        // ---------------------------------------------------------------- builder
        BuilderUi.Builder B => (BuilderUi.Builder)GetTree().CurrentScene;

        async Task Choisit(string slot, string piece)
        {
            var pastilles = B.GetNode<BuilderUi.AnchorOverlay>("Interface/Racine/Pastilles");
            var dot = pastilles.Dots.FirstOrDefault(d => d.Slot == slot);
            if (dot.Slot != null) { await Vers(dot.Pos, 0.65f); await Images(3); await Clic(); }
            if (Slots.Base(B.Selected ?? "") != slot) { Note($"pastille {slot} sans effet ({B.Selected})"); B.SelectSlot(slot); }
            await Images(4);
            B.ShowTile(piece);
            await Images(3);
            if (B.TileRect(piece) is not { } r) { Note($"vignette {piece} absente"); return; }
            await Vers(r.GetCenter() + new Vector2(6, 8), 0.7f);
            await Images(4); await Clic();
            Note($"{slot} = {piece} : {B.Blueprint.Parts.Values.Any(p => p.Id == piece)}");
            await Temps(0.55f);
        }

        Control Trouve(System.Func<Button, bool> f) => B.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.IsVisibleInTree() && f(b));

        async Task Assemble()
        {
            _calque.Curseur = _souris;
            await Temps(1.2f);
            await Choisit(Slots.Tete, "crocodile_tete");
            await Choisit(Slots.Bouche, "crocodile_bouche");
            await Choisit(Slots.Queue, "crocodile_queue");
            await Choisit(Slots.Dos, "crocodile_dos");
            await Choisit(Slots.Oreilles, "corne_belier");
            foreach (var b in new[] { Trouve(x => x.Text == "Crocodile" && x.GlobalPosition.Y > 700), Trouve(x => x.TooltipText == "Suie") })
                if (b != null) { await Vers(b.GetGlobalRect().GetCenter(), 0.6f); await Clic(); await Temps(0.35f); } else Note("teinte ou peau absente");
            await Temps(0.4f);
            // Un tour de la bête, au clic droit.
            await Vers(B.Stage.FreeArea.GetCenter() + new Vector2(-190, 190), 0.6f);
            Bouton(MouseButton.Right, true); await Images(2);
            await Vers(_souris + new Vector2(400, -20), 1.9f, MouseButtonMask.Right);
            Bouton(MouseButton.Right, false);
            await Temps(0.3f);
            var go = Trouve(b => b.Text == "EXPLORER");
            await Vers(go.GetGlobalRect().GetCenter(), 0.8f);
            await Images(5);
            Note("explorer");
            await Clic();
            _calque.Curseur = null; _calque.EnJeu = true; _calque.QueueRedraw();
        }

        // ---------------------------------------------------------------- monde
        Monde M => (Monde)GetTree().CurrentScene;
        Vector3 Ici => M.Joueur.GlobalPosition;
        static float Plat(Vector3 d) => new Vector2(d.X, d.Z).Length();

        /// <summary>Une image de souris vers un angle de caméra, avec l'inertie d'une main.</summary>
        void Regarde(float lacet, float tangage, float vif = 1f)
        {
            const float dt = 1f / 30f;
            var veut = new Vector2(-Mathf.AngleDifference(M.Cam.Lacet, lacet) / 0.0026f, (tangage - M.Cam.Tangage) / 0.0022f) * 3.2f * vif;
            _elanCam = _elanCam.Lerp(veut.LimitLength(1100f * vif), 1f - Mathf.Exp(-9f * dt));
            var rel = _elanCam * dt;
            Input.ParseInputEvent(new InputEventMouseMotion { Relative = rel, ScreenRelative = rel, Position = new Vector2(640, 360), GlobalPosition = new Vector2(640, 360) });
            if (Muet) M.Cam.Souris(rel);
        }

        /// <summary>Marche ou court vers un point. biais : -2 / 2 = de profil (Q, D), -1 / 1 = de trois quarts (Z+Q, Z+D), 0 = droit devant.</summary>
        void Avance(Vector3 but, bool court, int biais, float tangage = 0.12f, float vif = 1f)
        {
            var d = but - Ici;
            float cap = Mathf.Atan2(d.X, d.Z);
            Regarde(cap - Mathf.Pi + biais * Mathf.Pi / 4f, tangage, vif);
            var ks = new List<Key>();
            if (Mathf.Abs(biais) < 2) ks.Add(Key.W);
            if (biais > 0) ks.Add(Key.D); if (biais < 0) ks.Add(Key.A);
            if (court) ks.Add(Key.Shift);
            Seules(ks.ToArray());
        }

        int _cale;
        async Task Saute() { Touche(Key.Space, true); await Images(4); Touche(Key.Space, false); }

        async Task<bool> Va(Vector3 but, bool court, int biais, float arret, float max, float tangage = 0.12f)
        {
            for (int k = 0; k < max * 30; k++)
            {
                if (Plat(but - Ici) < arret) return true;
                Avance(but, court, biais, tangage);
                await Images(1);
                _cale = M.Joueur.VitesseSol < 0.4f && k > 20 ? _cale + 1 : 0;
                if (_cale > 14) { _cale = 0; Note($"calé en {Ici}"); await Saute(); }
            }
            return false;
        }

        async Task Tourne(float s, float vitesse, float tangage)
        {
            float l = M.Cam.Lacet;
            for (int k = 0; k < s * 30; k++) { l += vitesse / 30f; Regarde(l, tangage); await Images(1); }
        }

        async Task Joue()
        {
            for (int k = 0; k < 90 && (GetTree().CurrentScene is not Monde { Survie: not null } m || !m.IsNodeReady() || m.Cam == null); k++) await Images(1);
            await Images(2);
            Note($"monde : {Session.Current?.Name}, départ {Ici}, course {M.Joueur.Course:0.0} m/s, focus={GetWindow().HasFocus()} souris={Input.MouseMode}");
            M.Survie.Faim = M.Survie.FaimMax * 0.55f; M.Survie.Soif = M.Survie.SoifMax * 0.5f;

            // 1. Elle attend, on tourne autour.
            await Temps(0.8f);
            for (int k = 0; k < 3; k++) { Bouton(MouseButton.WheelUp, true); _calque.Clic = false; if (Muet) M.Cam.Molette(-1); await Images(4); }
            await Tourne(3.2f, 0.75f, 0.08f);
            // 2. Au pas, puis au galop, vers la proie la plus proche ; un saut en route.
            var marais = new Vector3(Ile.CentreMarais.X, 0, Ile.CentreMarais.Y);
            var cible = M.Faune.Betes.Where(a => a.Aliment == "proie" && a.Absent <= 0).OrderBy(a => Mathf.Abs(Plat(a.Pos - Ici) - 45f) + 0.35f * Plat(a.Pos - marais)).First();
            Note($"proie à {Plat(cible.Pos - Ici):0} m");
            for (int k = 0; k < 110; k++) { Avance(cible.Pos, false, 1); await Images(1); }
            Note("galop");
            for (int k = 0; k < 150 && Plat(cible.Pos - Ici) > 13f; k++) { Avance(cible.Pos, true, 2); if (k == 40) Touche(Key.Space, true); if (k == 44) Touche(Key.Space, false); await Images(1); }
            // 3. Chasse.
            Note($"chasse, proie à {Plat(cible.Pos - Ici):0} m");
            int coups = 0;
            for (int k = 0; k < 30 * 25 && cible.Carcasse <= 0; k++)
            {
                float dist = Plat(cible.Pos - Ici);
                Avance(cible.Pos + new Vector3(Mathf.Sin(cible.Cap), 0, Mathf.Cos(cible.Cap)) * cible.Vitesse * 0.2f, M.Survie.Endurance > 8f, 2, 0.12f, 1.6f);
                float ecart = Mathf.Abs(Mathf.AngleDifference(M.Joueur.Cap, Mathf.Atan2(cible.Pos.X - Ici.X, cible.Pos.Z - Ici.Z)));
                if (dist < 1.5f + M.Joueur.Longueur * 0.5f && ecart < 0.5f && !M.Joueur.Bete.Walker.Striking) { coups++; Note($"attaque à {dist:0.0} m"); Bouton(MouseButton.Left, true); if (Muet) Touche(Key.F, true); await Images(3); Bouton(MouseButton.Left, false); if (Muet) Touche(Key.F, false); }
                await Images(1);
            }
            Note($"proie abattue={cible.Carcasse > 0} en {coups} coup(s)");
            Seules(); await Temps(0.6f);
            // 4. Repas, vu de côté.
            await Va(cible.Pos, false, 2, 0.55f + M.Joueur.Longueur * 0.45f, 4f, 0.14f);
            Seules();
            float cote = M.Joueur.Cap - Mathf.Pi + 1.35f;
            for (int k = 0; k < 30; k++) { Regarde(cote, 0.10f, 1.3f); await Images(1); }
            Note($"invite « {M.Survie.Invite} » faim {M.Survie.Faim:0}");
            Touche(Key.E, true); for (int k = 0; k < 15; k++) { Regarde(cote, 0.10f); await Images(1); }
            Touche(Key.E, false); for (int k = 0; k < 85; k++) { Regarde(cote, 0.10f); await Images(1); }
            Note($"faim {M.Survie.Faim:0}");
            // 5. Vers l'eau noire du marais.
            var eau = Rive();
            Note($"rive {eau} à {Plat(eau - Ici):0} m");
            await Va(eau, true, -1, 9f, 40f);
            Note("rive en vue");
            await Va(eau, false, 0, M.Joueur.Longueur * 0.35f, 10f);
            Seules();
            cote = M.Joueur.Cap - Mathf.Pi - 1.15f;
            for (int k = 0; k < 24; k++) { Regarde(cote, 0.10f, 1.3f); await Images(1); }
            Note($"invite « {M.Survie.Invite} » soif {M.Survie.Soif:0}");
            Touche(Key.E, true); for (int k = 0; k < 120; k++) { Regarde(cote, 0.10f); await Images(1); }
            Touche(Key.E, false); await Temps(0.7f);
            Note($"soif {M.Survie.Soif:0}");
            // 6. À la nage vers le large du marais.
                        var large = Rive(-1.3f, -0.85f);
            Note($"fond à {Plat(large - Ici):0} m");
            for (int k = 0, nage = 0; k < 330 && nage < 130; k++) { Avance(large, !M.Joueur.Nage, 1, 0.24f, 0.7f); if (M.Joueur.Nage) nage++; await Images(1); }
            Note($"nage={M.Joueur.Nage}");
        }

        /// <summary>Point d'eau douce peu profonde le plus proche.</summary>
        Vector3 Rive(float bas = -0.3f, float haut = -0.12f)
        {
            var p = Ici; var mieux = Vector3.Zero; float d0 = 1e9f;
            for (float x = -150; x < 60; x += 1.5f) for (float z = -80; z < 80; z += 1.5f)
            {
                float h = M.Ile.HeightAt(x, z), d = Plat(new Vector3(x, 0, z) - p);
                if (h < haut && h > bas && d < d0 && M.Ile.EauDouce(x, z)) { d0 = d; mieux = new Vector3(x, 0, z); }
            }
            return mieux;
        }
    }

    /// <summary>Par-dessus l'image : le curseur dans le builder, les touches enfoncées dans le monde.</summary>
    partial class Calque : Control
    {
        public readonly HashSet<Key> Tenues = new();
        public Vector2? Curseur;
        public bool Clic, EnJeu;

        public override void _Draw()
        {
            if (Curseur is { } c)
            {
                if (Clic) DrawArc(c, 17, 0, Mathf.Tau, 28, new Color(0.5f, 0.84f, 0.8f, 0.9f), 2.5f, true);
                var f = new Vector2[] { new(0, 0), new(0, 23), new(5.5f, 18), new(9.5f, 27), new(13.5f, 25), new(9.5f, 16.5f), new(17, 16) };
                var p = f.Select(v => c + v * 1.15f).ToArray();
                DrawColoredPolygon(p, new Color(0.92f, 0.9f, 0.85f));
                DrawPolyline(p.Append(p[0]).ToArray(), new Color(0.02f, 0.02f, 0.03f), 2f, true);
            }
            if (!EnJeu) return;
            var o = new Vector2(36, Size.Y - 176);
            Cap(o + new Vector2(150, 0), 44, "Z", Tenues.Contains(Key.W));
            Cap(o + new Vector2(102, 48), 44, "Q", Tenues.Contains(Key.A));
            Cap(o + new Vector2(150, 48), 44, "S", Tenues.Contains(Key.S));
            Cap(o + new Vector2(198, 48), 44, "D", Tenues.Contains(Key.D));
            Cap(o + new Vector2(0, 48), 94, "Maj", Tenues.Contains(Key.Shift));
            Cap(o + new Vector2(246, 48), 104, "Espace", Tenues.Contains(Key.Space));
            Cap(o + new Vector2(198, 0), 44, "E", Tenues.Contains(Key.E));
            Cap(o + new Vector2(246, 0), 104, "Clic", Clic);
        }

        void Cap(Vector2 p, float l, string t, bool bas)
        {
            var r = new Rect2(p, new Vector2(l, 44));
            DrawRect(r, bas ? new Color(0.34f, 0.63f, 0.60f, 0.85f) : new Color(0.03f, 0.033f, 0.037f, 0.5f));
            DrawRect(r, bas ? new Color(0.5f, 0.84f, 0.8f) : new Color(0.5f, 0.49f, 0.46f, 0.5f), false, 1.5f);
            DrawString(ThemeDB.FallbackFont, p + new Vector2(0, 28), t, HorizontalAlignment.Center, l, 17, bas ? new Color(0.03f, 0.04f, 0.04f) : new Color(0.8f, 0.77f, 0.7f, 0.75f));
        }
    }
}
