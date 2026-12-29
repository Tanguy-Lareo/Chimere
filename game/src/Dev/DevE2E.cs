using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Dev;

/// <summary>
/// Essai de bout en bout : builder → pose de pièces → Explorer → monde → retour au builder.
/// godot --path game res://scenes/E2E.tscn -- --out=/chemin
/// </summary>
public partial class DevE2E : Node
{
    public override void _Ready()
    {
        var runner = new Runner();
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--out=")) runner.Out = a[6..];
        GetTree().Root.CallDeferred(Node.MethodName.AddChild, runner);
    }

    partial class Runner : Node
    {
        public string Out = "user://e2e";
        int _fails;

        public override async void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            DirAccess.MakeDirRecursiveAbsolute(Out);
            if (OS.GetCmdlineUserArgs().Contains("--silhouettes")) { Silhouettes.Enregistre(); GetTree().Quit(); return; }
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--peaux")) is { } peaux) { Peaux.Publie(peaux.Contains('=') ? peaux[8..].Split(',') : null); GetTree().Quit(); return; }
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--demesure=")) is { } dem) { int gr = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--graine=")) is { } q ? q[9..].ToInt() : 1; GetTree().Quit(EssaiDemesure.Passe(this, dem[11..].ToInt(), gr) == 0 ? 0 : 1); return; }
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--garde")) is { } garde) { GetTree().Quit(EssaiGarde.Passe(garde.Contains('=') ? garde[8..].Split(',') : null) == 0 ? 0 : 1); return; }
            if (OS.GetCmdlineUserArgs().Contains("--ailes")) { EssaiAiles.Passe(this, Check); GetTree().Quit(); return; }
            GetTree().ChangeSceneToFile("res://scenes/Builder.tscn");
            await Frames(30);
            var builder = GetTree().CurrentScene as BuilderUi.Builder;
            Check("le builder est la scène courante", builder != null);
            if (builder == null) { Finish(); return; }
            builder.LoadPure("dromadaire");
            await Frames(3);
            builder.SelectSlot(Slots.Tete); builder.PlacePart("crocodile_tete");
            builder.SelectSlot(Slots.Bouche); builder.PlacePart("crocodile_bouche");
            builder.SelectSlot(Slots.Arriere); builder.PlacePart("poney_arriere");
            builder.SelectSlot(Slots.Queue); builder.PlacePart("crocodile_queue");
            await Frames(20);
            Shot("1-builder");
            string before = builder.Blueprint.ToJson();
            builder.Explore();
            await Frames(40);
            var monde = GetTree().CurrentScene;
            Check("le monde est la scène courante", monde is World.Monde);
            Check("la créature du monde est celle du builder", Session.Current != null && Session.Current.ToJson() == before);
            await Frames(60);
            Shot("2-monde");
            monde?.GetType().GetMethod("VersBuilder", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(monde, null);
            await Frames(30);
            builder = GetTree().CurrentScene as BuilderUi.Builder;
            Check("retour au builder", builder != null);
            Check("le builder a rechargé la créature", builder != null && builder.Blueprint.ToJson() == before);
            Shot("3-retour");
            if (builder != null) MilieuAuBuilder(builder);
            var ecarts = Silhouettes.Ecarts(); foreach (var e in ecarts) GD.Print("[e2e]   " + e);
            Check("les bêtes d'origine gardent leur silhouette", ecarts.Count == 0);
            var nappes = Peaux.Alertes(); foreach (var n in nappes) GD.Print("[e2e]   " + n);
            Check("aucune peau tendue entre deux pièces étrangères", nappes.Count == 0);
            PiecesSeparees();
            PaireDuMilieu();
            EssaiPatte.Passe(this, Check);
            EssaiChairs.Passe(this, Check);
            EssaiAiles.Passe(this, Check);
            Finish();
        }

        /// <summary>Chaque pièce facultative se retire seule : elle disparaît, et rien d'autre que ce qu'elle portait.</summary>
        void PiecesSeparees()
        {
            foreach (var animal in PartRegistry.Animals)
            {
                var all = Presentes(CreatureBlueprint.Pure(animal));
                foreach (var slot in Slots.All)
                {
                    if (slot == Slots.Corps || !all.Contains(slot)) continue;
                    var bp = CreatureBlueprint.Pure(animal);
                    bp.Parts.Remove(slot);
                    var attendu = new HashSet<string>(all);
                    attendu.Remove(slot);
                    if (Slots.IsLeg(slot)) attendu.Remove(Slots.FootOf(slot));
                    // Sans tête, bouche et oreilles n'ont plus d'attache ; sans cou, la tête passe sur le corps.
                    var reste = Presentes(bp);
                    if (slot == Slots.Tete) { attendu.RemoveWhere(k => k == Slots.Bouche || Slots.IsDetail(k)); reste.RemoveWhere(k => k == Slots.Bouche || Slots.IsDetail(k)); }
                    Check($"{animal} : « {slot} » est une pièce à part", reste.SetEquals(attendu));
                }
            }
        }

        /// <summary>L'emplacement du milieu se remplit comme les autres : le membre vient avec son pied, se porte, et repart avec lui.</summary>
        void MilieuAuBuilder(BuilderUi.Builder b)
        {
            b.LoadPure("loup"); b.SelectSlot(Slots.Milieu); b.PlacePart("ours_arriere");
            Check("milieu : une patte posée vient avec son pied", b.Blueprint.Def(Slots.PiedMilieu)?.Id == "ours_pied_arriere" && b.Blueprint.IsGrounded(Slots.Milieu));
            b.SetGrounded(Slots.PiedMilieu, false);
            Check("milieu : la case « Posé au sol » le concerne", !b.Blueprint.IsGrounded(Slots.Milieu));
            b.RemovePart(Slots.Milieu);
            Check("milieu : retirer la patte retire son pied", !b.Blueprint.Parts.ContainsKey(Slots.PiedMilieu));
            b.PlacePart(Slots.Milieu, "ours_arriere"); b.StandUp();
            Check("dresser le corps : il ne reste au sol que les pattes arrière", Slots.Membres.Where(b.Blueprint.IsGrounded).SequenceEqual(new[] { Slots.Arriere }));
            b.SelectSlot(Slots.Milieu); b.LoadPure("aigle");
            Check("milieu : un aigle chargé referme sa liste", b.Selected == null);
        }

        /// <summary>Paire du milieu : quels corps l'ouvrent, quel rôle elle prend, et ce qu'en gardent les sauvegardes.</summary>
        void PaireDuMilieu()
        {
            foreach (var animal in PartRegistry.Animals)
            {
                var pur = CreatureBlueprint.Pure(animal); bool quatre = pur.IsGrounded(Slots.Arriere) && pur.Def(Slots.Arriere) is not { Tentacule: true } && pur.Def(Slots.Avant) is { Category: "jambe" or "bras" };
                pur.Parts.Remove(Slots.Milieu); pur.Parts.Remove(Slots.PiedMilieu);   // le blindé naît avec les siennes
                var bp = CreatureBlueprint.Pure(animal); bp.Parts[Slots.Milieu] = new PartEntry { Id = "loup_arriere" }; bp.Parts[Slots.PiedMilieu] = new PartEntry { Id = "loup_pied_arriere" };
                var la = Presentes(bp); bool pese = CreatureStats.Compute(bp).Weight > CreatureStats.Compute(pur).Weight;
                Check($"{animal} : le milieu est {(quatre ? "ouvert" : "fermé")}", la.Contains(Slots.Milieu) == quatre && la.Contains(Slots.PiedMilieu) == quatre && pese == quatre);
            }
            (int sol, int portes, int medianes, bool avant) Roles(System.Action<CreatureBlueprint> regle)
            {
                var bp = Exemples.Get("loup+milieu:ours"); regle(bp); var c = Creatures.CreatureAssembler.Build(bp, animated: false, fuse: false);
                var r = (c.Legs.Count, c.Arms.Count, c.Legs.Count(l => l.Mediane), c.Legs.Any(l => l.Rang == 1 && l.Front)); c.Free(); return r;
            }
            Check("trois paires au sol : celle du milieu suit", Roles(_ => { }) == (6, 0, 2, false));
            Check("milieu porté : il reste un quadrupède", Roles(b => b.Parts[Slots.Milieu].Grounded = false) == (4, 2, 0, false));
            Check("bras devant : le milieu mène la marche", Roles(b => b.Parts[Slots.Avant].Grounded = false) == (4, 2, 0, true));
            Check("sans pattes arrière : le milieu les remplace", Roles(b => b.Parts.Remove(Slots.Arriere)) == (4, 0, 0, false));
            Check("milieu seul : un bipède", Roles(b => { b.Parts.Remove(Slots.Arriere); b.Parts.Remove(Slots.Avant); }) == (2, 0, 0, false));
            var six = Exemples.Get("loup+milieu:ours"); var relu = CreatureBlueprint.FromJson(six.ToJson());
            Check("la paire du milieu survit à la sauvegarde", relu.ToJson() == six.ToJson() && relu.IsGrounded(Slots.Milieu));
            var ne = Creatures.CreatureAssembler.Build(CreatureBlueprint.Pure("blinde"), animated: false, fuse: false); Check("le blindé naît avec six pattes", ne.Legs.Count == 6 && ne.Legs.Count(l => l.Mediane) == 2); ne.Free();
            bool Eclot(string nom, int volets, int antennes)
            {
                var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom), fuse: false); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker;
                bool compte = c.Volets.Count == volets && c.Antennes.Count == antennes; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                Passe(20); bool clos = w.Ouverture < 0.05f; w.Menace(); Passe(40); bool ouvert = w.Ouverture > 0.9f; Passe(300); bool reclos = w.Ouverture < 0.05f; w.Strike(null); Passe(20); bool frappe = w.Ouverture > 0.9f;
                c.Free(); return compte && clos && ouvert && reclos && frappe;
            }
            Check("la collerette du veilleur s'ouvre à la menace et au coup, puis se replie", Eclot("veilleur", 14, 6) && Eclot("loup+oreilles:veilleur", 12, 6));
            bool Fleur(string nom)
            {
                var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom), fuse: false); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                Passe(20); bool clos = w.Fleurit && w.Eclosion < 0.1f; w.Menace(); Passe(70); bool ouvert = w.Eclosion > 0.8f; Passe(300); bool reclos = w.Eclosion < 0.1f; w.Strike(null); float haut = 0; for (int i = 0; i < 30; i++) { Passe(1); haut = Mathf.Max(haut, w.Eclosion); }
                c.Free(); return clos && ouvert && reclos && haut > 0.6f;
            }
            Check("la gueule en pétales s'ouvre à la menace et au coup, puis se referme", Fleur("corolle") && Fleur("loup+bouche:corolle"));
            var larve = Creatures.CreatureAssembler.Build(CreatureBlueprint.Pure("corolle"), animated: false, fuse: false); Check("la corolle naît avec six pattes", larve.Legs.Count == 6 && larve.Legs.Count(l => l.Mediane) == 2); larve.Free();
            bool Outre(string nom)
            {
                var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom)); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                Passe(20); float bas = 9, haut = -9; for (int i = 0; i < 300; i++) { Passe(1); bas = Mathf.Min(bas, w.Gonflement); haut = Mathf.Max(haut, w.Gonflement); } bool respire = haut - bas > 0.05f && haut < 0.15f;
                w.Menace(); Passe(60); bool enfle = w.Gonflement > 0.25f; Passe(300); w.Strike(null); float vide = 0; for (int i = 0; i < 40; i++) { Passe(1); vide = Mathf.Min(vide, w.Gonflement); } bool ok = respire && enfle && vide < -0.08f && c.Living.Vessie;
                c.Free(); return ok;
            }
            Check("la vessie respire, s'enfle à la menace et se vide au coup", Outre("souffleur") && Outre("loup+dos@2:souffleur"));
            // Pointe de la queue au-dessus du dos à la menace, sous lui au calme.
            bool Love(string nom)
            {
                var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom)); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                float Haut() => c.TailSegments.Max(s => s.GlobalPosition.Y); float Bas() => c.TailSegments.Min(s => s.GlobalPosition.Y);
                Passe(90); float calme = Haut(), sol = Bas(); w.Menace(); Passe(70); bool ok = Haut() > calme + 0.15f && w.Dard > 0.8f; Passe(400); ok &= w.Dard < 0.05f && sol > -0.02f;
                c.Free(); return ok;
            }
            Check("la queue de l'enlaceur se love au calme et se dresse à la menace", Love("enlaceur") && Love("loup+queue:enlaceur"));
            // La voile porte ce qui n'a pas de pattes ; sur les autres, elle tombe en suaire, puis s'ouvre.
            bool Voile(string nom, bool porte)
            {
                var plan = Exemples.Get(nom); var c = Creatures.CreatureAssembler.Build(plan); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                bool ok = c.Voile?.Nerfs.Length == 10 && c.Suspendue == porte && plan.Suspendue == porte && plan.IsPlayable && !c.Aquatique; float Bout() => c.Voile.Nerfs.Average(n => n.Os[3].GlobalPosition.Y);
                Passe(30); float bas = Bout(), y0 = 9, y1 = -9; for (int i = 0; i < 260; i++) { Passe(1); y0 = Mathf.Min(y0, c.BodyPivot.Position.Y); y1 = Mathf.Max(y1, c.BodyPivot.Position.Y); }
                ok &= porte ? y1 - y0 > 0.04f && y0 > 0.4f : w.Etale < 0.05f; w.Menace(); Passe(60); ok &= Bout() > bas + (porte ? 0.05f : 0.3f) && w.Etale > 0.9f; Passe(500); ok &= porte || w.Etale < 0.05f;
                if (!ok) GD.Print($"   {nom} : tronc {y0:0.00} à {y1:0.00}, bouts {bas:0.00} puis {Bout():0.00}, étalée {w.Etale:0.00}"); c.Free(); return ok;
            }
            Check("la voile fait flotter ce qui n'a pas de pattes", Voile("linceul", true) && Voile("murene+dos:linceul", true));
            Check("la voile tombe en suaire et s'ouvre à la menace", Voile("loup+dos:linceul", false) && Voile("ours+dos@2:linceul", false));
            // Lames de nageoire et de queue : presque closes au calme, ouvertes à la menace ; seules celles de la tête font une collerette.
            bool Lames(string nom, bool collerette)
            {
                var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom)); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                var lames = c.Volets.Where(v => v.Couche > 0).ToArray(); float Part() => lames.Max(v => (v.Node.Basis * v.Repos.Inverse()).GetRotationQuaternion().GetAngle() / v.Angle);
                Passe(60); bool ok = lames.Length >= 2 && Part() < 0.3f; w.Menace(); Passe(40); ok &= Part() > 0.8f && w.Parades.HasFlag(Creatures.Parade.Collerette) == collerette; Passe(300); ok &= Part() < 0.3f;
                c.Free(); return ok;
            }
            Check("les lames de l'avaleur et de la cisaille s'ouvrent à la menace", Lames("avaleur", true) && Lames("cisaille", false) && Lames("loup+queue:cisaille", false));
            float Bee(string nom) { var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom), animated: false, fuse: false); c.SetJaw(1); float a = Mathf.RadToDeg(c.Jaw.Rotation.X); c.Free(); return a; }
            Check("la gueule de l'avaleur est un gouffre, où qu'on la pose", Bee("loup+tete:avaleur") > 45f && Bee("loup") < 30f);
            string Menace(string nom, Creatures.Parade voulue, bool relief)
            {
                var c = Creatures.CreatureAssembler.Build(Exemples.Get(nom)); c.Walker.GroundProbe = _ => 0f; AddChild(c); var w = c.Walker; void Passe(int n) { for (int i = 0; i < n; i++) w._Process(1 / 60.0); }
                Passe(20); bool calme = w.Garde == 0f; w.Menace(1f); Passe(40); float haut = w.Garde; Passe(300); bool ok = calme && haut > 0.9f && w.Garde == 0f && (w.Parades & voulue) == voulue && (c.Living.Relief > 0.045f) == relief;
                string dit = $"{nom} : {w.Parades}, garde {haut:0.00} puis {w.Garde:0.00}, relief {c.Living.Relief:0.00}"; c.Free(); return ok ? null : dit;
            }
            var rates = new[] { Menace("lion", Creatures.Parade.Crins | Creatures.Parade.Crocs, true), Menace("blinde", Creatures.Parade.Tuiles, true), Menace("poulpe", Creatures.Parade.Tentacules, false), Menace("vautour", Creatures.Parade.Ailes, true), Menace("cerf", Creatures.Parade.Cornes, true) }.Where(x => x != null).ToList();
            foreach (var x in rates) GD.Print("   " + x);
            Check("chaque bête menace avec ses pièces, puis se calme", rates.Count == 0);
            Check("milieu trop court : il pend au lieu de courir dans le vide", Roles(b => b.Parts[Slots.Milieu].Scale = 0.5f) == (4, 2, 0, false));
            Check("une bête sans milieu s'écrit comme avant", !CreatureBlueprint.Pure("loup").ToJson().Contains("milieu"));
        }

        static HashSet<string> Presentes(CreatureBlueprint bp)
        {
            var c = Creatures.CreatureAssembler.Build(bp, animated: false, fuse: false);
            var set = new HashSet<string>(c.Parts.Where(p => p.Value != null && Creatures.SeamFuser.OwnMeshes(p.Value).Any()).Select(p => p.Key.TrimSuffix("_L").TrimSuffix("_R")));
            c.Free();
            return set;
        }

        async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        void Check(string what, bool ok) { GD.Print($"[e2e] {(ok ? "OK   " : "ÉCHEC")} {what}"); if (!ok) _fails++; }
        void Shot(string name) { if (DisplayServer.GetName() != "headless") GetViewport().GetTexture().GetImage().SavePng($"{Out}/{name}.png"); }
        void Finish() { GD.Print($"[e2e] terminé, {_fails} échec(s)"); GetTree().Quit(_fails == 0 ? 0 : 1); }
    }
}
