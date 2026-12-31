using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

public enum Etat { Repos, Erre, Mange, Rentre, Fuit, Menace, Traque, Attaque, Suit, Mort, Plane, Recule }

/// <summary>Un nid : une espèce y vit, y revient et le défend. Posé sur la planète, toujours au même endroit.</summary>
public class Nid
{
    /// <summary>Altitude du sol, pour une tanière au fond d'une montagne ; nul au dehors.</summary>
    public float? Sol;
    public int Id, Effectif, Morts; public Vector3 Dir; public Espece E; public Node3D Noeud;
    public float Repeuple, TChasse; public bool Leve; public readonly List<Sauvage> Membres = new();
}

/// <summary>Une bête sauvage : même corps et même marche que la créature du joueur, conduite par ses besoins.</summary>
public partial class Sauvage
{
    public Espece E; public Nid Nid; public Creature C; public AnimatableBody3D Corps;
    public Vector3 Pos, But; public float Cap, Vitesse, Vie, Faim, Souffle = 1f, Rayon;
    public Etat Etat; public float T, Age, TAssomme, TCoup, TDevie, Devie, TRayon, TBloque, TBlesse = 99f, Pense, Engourdi; public Vector3 Recul;
    /// <summary>Temps depuis le dernier coup du joueur : une bête qu'il a entamée reste sa victoire, même si une alliée l'achève.</summary>
    public float TJoueur = 99f;
    /// <summary>Ce qu'elle fuit sans le voir : un point de la planète.</summary>
    public Vector3? Effroi;
    /// <summary>Ce qu'elle chasse ou fuit : une autre bête, une petite proie, ou le joueur.</summary>
    public Sauvage Bete; public Animal Proie; public bool Joueur;
    public int Viande; public float Couche; public int Sens = 1;
    public bool Allie, Vivante = true;
    /// <summary>Prise dans la lumière du visiteur : elle ne s'appartient plus.</summary>
    public bool Pris;
    /// <summary>Touchée par des filaments, elle s'engourdit : ses gestes et sa course ralentissent un moment.</summary>
    public float Vif => Engourdi > 0 ? 0.38f : 1f;
    public bool Libre => Vivante && !Allie;
    public float Course => Marine ? C.SwimSpeed * 1.35f : C.RunSpeed; public float Marche => Marine && !DeFond ? C.SwimSpeed * 0.5f : C.WalkSpeed;
}

/// <summary>
/// Vie sauvage de la planète : nids, troupeaux, chasse, fuite, défense du territoire, charognes, alliances.
/// Les bêtes naissent à portée du joueur et s'effacent au loin ; les nids, les morts et les liens restent.
/// </summary>
public partial class Sauvages : Node3D
{
    public readonly List<Espece> Especes = new();
    public readonly List<Nid> Nids = new();
    public readonly List<Sauvage> Betes = new();
    /// <summary>Lien du joueur avec chaque espèce, de -1 (ennemie) à 1 (alliée).</summary>
    public readonly Dictionary<int, float> Liens = new();
    public event Action<Sauvage, bool> Tuee;   // (bête, par le joueur)
    public event Action<Espece> Alliance;
    public bool Actives = true;

    const float Naissance = 125f, Oubli = 185f, PorteeNid = 210f; const int MaxBetes = 11; public int MaxAllies = 3;
    Monde _m; Globe _g; Joueur _j; readonly Random _r = new(77); Regime _regimeJoueur; float _tNids, _tNaissance;
    readonly Dictionary<int, Stack<(Creature c, AnimatableBody3D k)>> _reserve = new();
    Material _matNid;
    float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

    static float Plat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    public void Peuple(Monde m)
    {
        _m = m; _g = m.Globe; _j = m.Joueur; Especes.AddRange(World.Especes.Genere(_g.P.Param));
        _regimeJoueur = _j.Bete != null ? Combat.Regime(_j.Bete.Stats) : Regime.Herbivore;
        _matNid = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/solide.gdshader") };
        PoseNids(); PoseTanieres(); _g.Rejoints += Quitte; Chrono.Marque("espèces, nids");
        // Les peaux des voisines mûrissent sur les autres fils pendant que celui du jeu juge le grand prédateur.
        Avance(Nids.OrderBy(n => n.Dir.DistanceTo(_g.Arrivee)).Select(n => n.E).Distinct()); Pannes.Passe("monde"); Maitre = Seigneur.Cree(this, m); Chrono.Marque("seigneur : signes");
        if (Maitre?.E is { } grand) Avance(new[] { grand }); Recueille(); Voisinage();
    }

    /// <summary>Le joueur est ailleurs d'un coup (renaissance) : les bêtes de là-bas y restent, les alliées le retrouvent.</summary>
    Vector3 Pres(Sauvage b)
    {
        // Sous la montagne, derrière la bête, sur le sol de la galerie et non sur celui du dehors.
        float y = _j.GlobalPosition.Y + 0.5f; var o = _j.GlobalPosition; for (int i = 0; i < 24; i++) { var p = o + new Vector3(R(-3f, 3f), 0, R(-5f, 5f)); p.Y = _g.HeightAt(p.X, p.Z, y); if (Mathf.Abs(p.Y - o.Y) < 2f && (!_g.Boyau(p + Vector3.Up * 0.5f, out var q) || q.Paroi > b.Rayon)) return p; }
        return o with { Y = _g.HeightAt(o.X, o.Z, y) };
    }

    void Retrouve(Sauvage b) { b.Pos = Pres(b); b.TEtape = 0; b.Dessous = SousTerre(b.Pos); var saut = new Transform3D(Basis.Identity, b.Pos - b.C.GlobalPosition); b.C.GlobalPosition = b.Pos; b.C.Walker.Rebase(saut); }

    void Quitte()
    {
        foreach (var b in Betes.ToList())
            if (b.Allie && b.Vivante) { b.Etat = Etat.Suit; b.Bete = null; Retrouve(b); }
            else Retire(b);
        _cibleJoueur = null; _tNids = 0; _tNaissance = 0; Age = 0;
    }

    /// <summary>Nids répartis sur toute la planète, à terre, loin les uns des autres et de l'arrivée.</summary>
    void PoseNids()
    {
        var p = _g.P; var r = new Random(p.Param.Graine * 29 + 11); int n = Mathf.RoundToInt(4 * Mathf.Pi * p.Rayon * p.Rayon / (105f * 105f)); Span<float> w = stackalloc float[Biomes.Nb];
        for (int i = 0; i < n; i++)
        {
            float y = 1 - 2 * (i + 0.5f) / n, k = i * 2.39996f, h = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(k) * h, y, Mathf.Sin(k) * h);
            var b = Planete.Base(d); float a = (float)r.NextDouble() * Mathf.Tau, l = (float)r.NextDouble() * 34f; double tir = r.NextDouble(); int graine = r.Next();
            d = (d * p.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * l).Normalized();
            float alt = p.Hauteur(d);
            // Au large, les bêtes marines.
            if (alt < -3.5f && !p.Merveilles.Pres(d, 5f) && d.DistanceTo(_g.Arrivee) * p.Rayon > 45f && Especes.Where(e => e.Pays == Zone.Mer).ToList() is { Count: > 0 } mer)
            { var m = mer[graine % mer.Count]; if (tir < (m.Regime == Regime.Carnivore ? 0.28 : 0.6)) Nids.Add(new Nid { Id = Nids.Count, Dir = d, E = m, Effectif = m.Min + graine / 7 % (m.Max - m.Min + 1) }); continue; }
            if (alt < 1f || alt > 26f || d.DistanceTo(_g.Arrivee) * p.Rayon < 55f) continue;
            if (p.Lieux.Any(q => q.Fond == null && (q.Merveille != null ? !Merveilles.Nid(q.Merveille, d) : q.Dir.DistanceTo(d) * p.Rayon < q.Emprise + 12f))) continue;
            p.Poids(d, w, out _); int z = 0; for (int j = 1; j < w.Length; j++) if (w[j] > w[z]) z = j;
            var ici = Especes.Where(e => (int)e.Pays == z && !e.Grotte).ToList(); if (ici.Count == 0) continue;
            // Une chaîne alimentaire tient avec bien plus de mangés que de mangeurs.
            var reg = tir < 0.55 ? Regime.Herbivore : tir < 0.77 ? Regime.Omnivore : Regime.Carnivore;
            var esp = ici.FirstOrDefault(e => e.Regime == reg) ?? ici[0];
            Nids.Add(new Nid { Id = Nids.Count, Dir = d, E = esp, Effectif = esp.Min + graine % (esp.Max - esp.Min + 1) });
        }
    }

    /// <summary>Le nid du joueur : les siens y vivent, amis d'emblée.</summary>
    const int IdFoyer = 100000;
    public Nid FondeFoyer(Vector3 dir, CreatureBlueprint plan, int effectif)
    {
        var st = CreatureStats.Compute(plan); var p = _g.P;
        var e = new Espece { Id = IdFoyer, Nom = string.IsNullOrWhiteSpace(plan.Name) ? "tien" : plan.Name, Plan = plan.Clone(), Stats = st, Regime = Combat.Regime(st), Humeur = Humeur.Fiere, Pays = p.RegionAt(dir).Zone, Min = 1, Max = 3, Vie = Combat.Vie(st), Degats = Combat.Degats(plan, st) };
        var n = new Nid { Id = IdFoyer, Dir = dir, E = e, Effectif = effectif }; Liens[e.Id] = 1f; Nids.RemoveAll(o => o.Dir.DistanceTo(dir) * p.Rayon < 45f); Nids.Insert(0, n);
        // Les siens d'abord, sous l'écran noir. Leur peau, calculée après celles de vingt autres espèces, arrivait trop tard à la première partie : rien ne naît sous les yeux du joueur, et son nid restait vide.
        if (!EnReserve(e)) Mene(new Chantier { E = e, Reprises = 2 }); Chrono.Marque("peaux : les siens"); return n;
    }

    public Vector3 Place(Nid n) { var v = _g.VersScene(n.Dir * (_g.P.Rayon + (n.Sol ?? 0) + 0.02f)); v.Y = n.Sol is { } ? _g.HeightAt(v.X, v.Z, v.Y + 0.5f) : _g.HeightAt(v.X, v.Z); return v; }

    // ---------- Naissance et oubli ----------

    void SuitNids(float dt)
    {
        if (_aLancer) { _aLancer = false; foreach (var q in _enCours) Demarre(q.T); }
        Recolte(); _tNids -= dt; _tNaissance -= dt; var haut = _g.Ici(_j.GlobalPosition);
        if (_tNids <= 0)
        {
            _tNids = 0.5f;
            foreach (var n in Nids)
            {
                float d = n.Dir.DistanceTo(haut) * _g.P.Rayon;
                if (n.Noeud == null && d < PorteeNid) LeveNid(n); else if (n.Noeud != null && d > PorteeNid * 1.15f) { n.Noeud.QueueFree(); n.Noeud = null; }
                n.TChasse = Mathf.Max(0, n.TChasse - 0.5f); if (n.Morts > 0) { n.Repeuple -= 0.5f; if (n.Repeuple <= 0) { n.Morts--; n.Repeuple = 150f; } }
            }
            bool profond = _g.P.Massifs.Count > 0 && _g.Dedans(_j.GlobalPosition + Vector3.Up * 0.5f) > 0.97f; EnvoieMeute(profond);
            for (int i = Betes.Count - 1; i >= 0; i--)
            {
                var b = Betes[i]; float d = Plat(b.Pos, _j.GlobalPosition);
                // Au fond d'une galerie, celles du dehors s'effacent : la place revient à ce qui vit ici.
                if (profond && b.Nid.Sol == null && !b.Allie && !b.Dessous && b.Etat is not (Etat.Traque or Etat.Attaque)) { Retire(b); continue; }
                if (d > Oubli && !b.Allie || !b.Vivante && (b.Viande <= 0 && b.Age > 6f || b.Age > 110f && d > 14f)) Retire(b);
            }
        }
        // Une naissance à la fois : assembler une bête prend un instant.
        if (_tNaissance > 0 || Betes.Count >= MaxBetes) return;
        var nid = Nids.Where(n => n.Noeud != null && n.Membres.Count < n.Effectif - n.Morts).Select(n => (n, d: n.Dir.DistanceTo(haut) * _g.P.Rayon)).Where(x => x.d < Naissance && MemeEtage(x.n) && (x.d > 38f || Age < 2f || Cachee(x.n))).OrderBy(x => x.d).Select(x => x.n).FirstOrDefault();
        if (nid == null) { _tNaissance = 0.4f; return; }
        // Assembler une bête prend plusieurs images : cela se fait à côté, elle naît quand elle est prête.
        if (!EnReserve(nid.E)) { if (_travail?.q.E != nid.E && !_enCours.Any(q => q.E == nid.E)) Prepare(nid.E); _tNaissance = 0.05f; return; }
        Nait(nid, null); _tNaissance = 0.25f;
    }
    float Age;
    /// <summary>Pourquoi un nid n'a encore personne (essais).</summary>
    public string Attente(Nid n) => $"nid {(n.Noeud != null ? "posé" : "absent")}, {n.Membres.Count}/{n.Effectif}, prête {EnReserve(n.E)}, en travail {(_travail?.q.E == n.E ? "oui" : _travail == null ? "rien" : _travail.Value.q.E.Nom)}, {_enCours.Count} en calcul, {Betes.Count}/{MaxBetes} bêtes, arrivée depuis {Age:0.0} s, cachée {Cachee(n)}, à {n.Dir.DistanceTo(_g.Ici(_j.GlobalPosition)) * _g.P.Rayon:0.0} m";

    /// <summary>
    /// Bête qu'on assemble. Ce qui parle à la scène se fait sur le fil du jeu, par morceaux, quelques millisecondes par image ; les calculs, de
    /// loin les plus longs, et l'union des volumes partent sur d'autres fils, une seule fois par espèce.
    /// </summary>
    class Chantier
    {
        public Espece E; public Creature C; public System.Threading.Tasks.Task T = System.Threading.Tasks.Task.CompletedTask;
        /// <summary>0 : pièces à poser ; 1 : première peau en calcul ; 2 : peau refaite, si deux pièces se la disputaient.</summary>
        public int Etape; public int Reprises = 1;
    }
    /// <summary>Bêtes dont la peau se calcule sur un autre fil.</summary>
    readonly List<Chantier> _enCours = new(); public int EnChantier => _enCours.Count + (_travail == null ? 0 : 1);
    /// <summary>Celle que le fil du jeu est en train de monter, morceau par morceau.</summary>
    (Chantier q, IEnumerator<string> pas)? _travail;
    /// <summary>Temps du fil du jeu laissé à ces morceaux dans une image (µs) ; le dernier commencé se finit.</summary>
    const ulong Part = 2500;

    public float PireNaissance { get; private set; } public int Naissances { get; private set; }

    /// <summary>Essais en temps accéléré : on attend chaque bête au lieu de jouer sans elle.</summary>
    public bool Presse;

    bool EnReserve(Espece e) => _reserve.TryGetValue(e.Id, out var t) && t.Count > 0;

    /// <summary>Met une bête en chantier. Si une sœur a déjà la même peau, il ne reste qu'à la mettre debout.</summary>
    void Prepare(Espece e)
    {
        var q = new Chantier { E = e, Reprises = 2 }; if (Presse) { Mene(q); return; }
        _enCours.Insert(0, q); if (_travail == null) Recolte();
    }

    /// <summary>La suite des morceaux d'une bête, jusqu'au prochain calcul à attendre ou jusqu'à ce qu'elle soit rangée.</summary>
    IEnumerable<string> Monte(Chantier q)
    {
        if (q.Etape == 0)
        {
            q.C = CreatureAssembler.Ebauche(q.E.Plan); yield return "matière";
            foreach (var p in CreatureAssembler.BuildParPas(q.C, peau: Peau(q.E), differe: true)) yield return p;
            q.Etape = 1; if (q.C.Living.ACalculer) { q.T = Lance(() => Peausse(q.C, true)); _enCours.Insert(0, q); yield break; }
        }
        var peau = q.C.Living;
        // Fichier abîmé : la peau se relit sur les pièces, et se calcule.
        if (peau.ARelire) { peau.Unit(); if (!peau.ARelire) { q.T = Lance(peau.Soude); _enCours.Insert(0, q); yield break; } }
        if (q.Etape == 1) foreach (var p in CreatureAssembler.AcheveParPas(q.C)) yield return p;
        else { peau.Finit(); yield return "peau"; peau.Commit(); }
        if (q.Reprises-- > 0)
        {
            bool defait = peau.Defait(); yield return "contacts";
            if (defait) { q.Etape = 2; q.T = Lance(() => { peau.Trie(); peau.Unit(); peau.Soude(); }); _enCours.Add(q); yield break; }
        }
        else { peau.Garde(); yield return "garde"; }
        Range(q); yield return "corps";
    }

    /// <summary>Tri des volumes, union et soudure, ou relecture du disque. Hors du fil du jeu.</summary>
    static void Peausse(Creature c, bool soude) { c.Living.Trie(); if (c.Living.ARelire) return; c.Living.Unit(); if (soude) c.Living.Soude(); }

    /// <summary>
    /// Pendant le chargement, assemble une bête de chaque espèce de la planète. Poser les pièces revient au fil du jeu ; les trier, unir
    /// leurs volumes et souder leur peau, aux autres fils.
    /// </summary>
    const int Voisines = 6;
    void Avance(IEnumerable<Espece> especes)
    {
        foreach (var e in especes)
        {
            var q = new Chantier { E = e, Etape = 1, C = CreatureAssembler.Build(e.Plan, peau: Peau(e), differe: true) }; bool voisine = _pieces.Count < Voisines; Moteur();
            if (q.C.Living.ACalculer) q.T = Lance(() => Peausse(q.C, voisine)); _pieces.Add((q, voisine));
        }
        Chrono.Marque("peaux : pièces");
    }
    /// <summary>Un cœur reste toujours au fil du jeu : ces calculs attendent souvent le moteur, et sans limite il en naîtrait des dizaines à la fois.</summary>
    static readonly System.Threading.Tasks.TaskScheduler _atelier = new System.Threading.Tasks.ConcurrentExclusiveSchedulerPair(System.Threading.Tasks.TaskScheduler.Default, Math.Max(1, System.Environment.ProcessorCount - 1)).ConcurrentScheduler;
    static System.Threading.Tasks.Task Lance(Action a) => System.Threading.Tasks.Task.Factory.StartNew(a, default, System.Threading.Tasks.TaskCreationOptions.None, _atelier);
    readonly List<(Chantier q, bool voisine)> _pieces = new();

    /// <summary>Le moteur graphique répond aux questions des autres fils. À appeler souvent, tant que des unions se font sous l'écran noir.</summary>
    public static void Moteur() { SkinWelder.Sert(true); Patience.Souffle(); }

    /// <summary>Attend un calcul en répondant aux autres fils : l'attendre simplement bloquerait le jeu, une union attend elle-même ce fil-ci.</summary>
    static void Attend(System.Threading.Tasks.Task t) { Demarre(t); while (!t.IsCompleted) { Moteur(); System.Threading.Thread.Yield(); } }

    /// <summary>Attend les unions, puis met les bêtes en attente de leur dernière étape.</summary>
    void Recueille()
    {
        foreach (var (q, voisine) in _pieces)
        {
            Attend(q.T); if (!q.T.IsFaulted && !voisine && q.C.Living.ACalculer && !q.C.Living.ARelire) q.T = new System.Threading.Tasks.Task(q.C.Living.Soude);
            _enCours.Add(q);
        }
        _pieces.Clear(); Chrono.Marque("peaux : unions");
    }

    /// <summary>Les voisines, prêtes au premier pas. Les lointaines ne partent qu'une fois le monde ouvert, et finissent pendant la promenade.</summary>
    void Voisinage()
    {
        for (int i = 0; i < Voisines && _enCours.Count > 0; i++) { var q = _enCours[0]; _enCours.RemoveAt(0); Mene(q); } Chrono.Marque("peaux : les six voisines");
        _aLancer = true; PireNaissance = 0; PireEtape = "";
    }
    bool _aLancer;
    static void Demarre(System.Threading.Tasks.Task t) { if (t.Status == System.Threading.Tasks.TaskStatus.Created) t.Start(_atelier); }

    /// <summary>Mène une bête, sans souffler, jusqu'à la réserve.</summary>
    void Mene(Chantier q)
    {
        while (true)
        {
            Attend(q.T); if (Rate(q)) return;
            foreach (var _ in Monte(q)) { }
            if (!_enCours.Remove(q)) return;
        }
    }

    bool Rate(Chantier q)
    {
        if (q.T.Exception is not { } x) return false;
        GD.PushError($"bête non assemblée ({q.E.Nom}) : {x.InnerException}"); q.C?.QueueFree(); return true;
    }

    /// <summary>Finit sur-le-champ tout ce qui est commencé pour cette espèce.</summary>
    void Finis(Espece e)
    {
        if (_travail is { } w && w.q.E == e) { _travail = null; while (w.pas.MoveNext()) { } }
        while (_enCours.Find(q => q.E == e) is { } q) { _enCours.Remove(q); Mene(q); }
    }

    static string Peau(Espece e) => $"{e.Id}/{e.Nom}";
    /// <summary>Plus long arrêt du fil du jeu pour une naissance (ms), et l'étape en cause.</summary>
    public string PireEtape { get; private set; } = "";
    double _arrets;
    void Mesure(ulong t0, string etape)
    {
        float ms = (Depart() - t0) / 1000f; double arrets = GC.GetTotalPauseDuration().TotalMilliseconds; if (ms > PireNaissance) { PireNaissance = ms; PireEtape = etape; }
        if (ms > 4 && OS.GetCmdlineUserArgs().Contains("--trace")) GD.Print($"[naissance] {etape} {ms:0} ms, ramasse-miettes {arrets - _arrets:0} ms depuis la mesure d'avant"); _arrets = arrets;
    }

    /// <summary>Horloge des essais, en µs : le temps de calcul du seul fil du jeu quand le système le donne, pour ne pas compter celui des autres programmes.</summary>
    internal static ulong Depart()
    {
        if (OperatingSystem.IsLinux()) try { if (clock_gettime(3, out var t) == 0) return (ulong)(t.s * 1000000 + t.ns / 1000); } catch (Exception) { }
        return Time.GetTicksUsec();
    }
    struct Instant { public long s, ns; }
    [System.Runtime.InteropServices.DllImport("libc")] static extern int clock_gettime(int horloge, out Instant t);

    void Range(Chantier q)
    {
        if (!_reserve.TryGetValue(q.E.Id, out var tas)) _reserve[q.E.Id] = tas = new();
        tas.Push((q.C, Habille(q.C)));
    }

    /// <summary>À chaque image : pose quelques morceaux de la bête en cours, ou en prend une dont le calcul est fini.</summary>
    void Recolte()
    {
        if (EnChantier == 0) return; SkinWelder.Sert(false);
        if (_travail == null)
        {
            if (_enCours.Find(q => q.T.IsCompleted) is not { } pret) return;
            _enCours.Remove(pret); if (Rate(pret)) return; _travail = (pret, Monte(pret).GetEnumerator());
        }
        ulong t0 = Depart(), avant = t0; string pire = ""; ulong duree = 0; var pas = _travail.Value.pas;
        do
        {
            if (!pas.MoveNext()) { _travail = null; break; }
            ulong t = Depart(); if (t - avant >= duree) (duree, pire) = (t - avant, pas.Current); avant = t;
        } while (avant - t0 < Part && pire != "peau");   // la suite, régler la marche, prend une image à elle seule
        Mesure(t0, pire);
    }

    public override void _ExitTree()
    {
        _enCours.AddRange(_pieces.Select(p => p.q)); _pieces.Clear();   // monde quitté en pleine construction, par une erreur : leurs calculs se finissent aussi
        foreach (var q in _enCours) { if (q.T.Status != System.Threading.Tasks.TaskStatus.Created) Attend(q.T); q.C?.QueueFree(); }
        _enCours.Clear(); _travail?.q.C?.QueueFree(); _travail = null; SkinWelder.Ferme();
        foreach (var t in _reserve.Values) foreach (var (c, _) in t) if (c.GetParent() == null) c.QueueFree(); LivingSkin.VidePeaux();
    }

    AnimatableBody3D Habille(Creature c)
    {
        c.Walker.GroundProbe = p => _g.HeightAt(p.X, p.Z, c.GlobalPosition.Y + 0.6f); c.TopLevel = true;
        var k = new AnimatableBody3D { CollisionLayer = 4, CollisionMask = 0, SyncToPhysics = false, TopLevel = true }; float ry = Mathf.Clamp(Mathf.Max(c.BodyWidth * 0.5f, c.BodyLength * 0.16f), 0.2f, 0.8f), h = Mathf.Max(ry * 2.05f, c.StandHeight + ry * 0.5f);
        k.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = ry, Height = h }, Position = new Vector3(0, h * 0.5f, 0) }); c.AddChild(k);
        return k;
    }

    public Sauvage Nait(Nid n, Vector3? ou)
    {
        var e = n.E; Creature c; AnimatableBody3D k; ulong t0 = Depart(); Naissances++;
        if (!EnReserve(e)) Finis(e);
        if (_reserve.TryGetValue(e.Id, out var tas) && tas.Count > 0) (c, k) = tas.Pop();
        else
        {
            c = CreatureAssembler.Build(e.Plan, peau: Peau(e)); k = Habille(c);
        }
        var s = new Sauvage { E = e, Nid = n, C = c, Corps = k, Vie = e.Vie, Faim = R(0.1f, 0.75f), Cap = R(0, Mathf.Tau), Rayon = Mathf.Clamp(c.BodyLength * 0.32f, 0.3f, 1.2f), Viande = Mathf.Clamp(Mathf.RoundToInt(e.Poids / 55f), 2, 6), T = R(0.5f, 3f) };
        var centre = Place(n); s.Pos = ou ?? centre; s.Dessous = n.Sol != null;
        if (ou == null) for (int i = 0; i < 20; i++) { float a = R(0, Mathf.Tau), l = R(2.5f, 11f); var q = centre + new Vector3(Mathf.Cos(a) * l, 0, Mathf.Sin(a) * l); if (Passe(s, q)) { s.Pos = q; break; } }
        s.Pos.Y = _g.HeightAt(s.Pos.X, s.Pos.Z, ou is { Y: > 1f } o ? o.Y + 0.5f : n.Sol != null ? centre.Y + 0.5f : 1e4f); s.But = s.Pos; c.Walker.Flying = c.Walker.Airborne = false; c.Walker.Flap = 0; c.Walker.Swimming = s.Marine && !s.DeFond;
        if (s.Marine && !s.DeFond) s.Pos.Y = Mathf.Lerp(s.Pos.Y, _g.Eau(s.Pos.X, s.Pos.Z), 0.4f);
        c.Transform = new Transform3D(new Basis(Vector3.Up, s.Cap), s.Pos); c.Visible = true; c.ProcessMode = ProcessModeEnum.Inherit; c.Walker.Animated = true; k.CollisionLayer = 4;
        if (c.GetParent() == null) AddChild(c);
        c.Transform = new Transform3D(new Basis(Vector3.Up, s.Cap), s.Pos);
        k.GlobalTransform = c.Transform;   // sans quoi son corps solide attendrait au centre du monde, là où se tient le joueur
        _coups[c.Walker] = s; if (_branches.Add(c.Walker)) { var w = c.Walker; w.StrikeLands += () => { if (_coups.TryGetValue(w, out var q)) Porte(q); }; }
        n.Membres.Add(s); Betes.Add(s); if (ou == null) Mesure(t0, "arrivée");
        return s;
    }
    readonly Dictionary<ProceduralWalker, Sauvage> _coups = new(); readonly HashSet<ProceduralWalker> _branches = new();

    /// <summary>Emportée hors du monde : son nid la perd.</summary>
    public void Enleve(Sauvage s) { s.Nid.Morts++; s.Nid.Repeuple = 150f; Retire(s); }

    /// <summary>Tout ce qui vit autour de cette bête s'enfuit d'elle, alliées exceptées.</summary>
    public void Effraie(Sauvage de, float rayon)
    {
        foreach (var o in Betes) if (o != de && o.Vivante && !o.Allie && !o.Marine && Plat(o.Pos, de.Pos) < rayon) { o.Bete = de; o.Joueur = false; o.Proie = null; Passe(o, Etat.Fuit, R(6f, 9f)); }
    }

    /// <summary>Toutes les bêtes tranquilles en vue s'enfuient du même côté, d'une chose qu'on ne voit pas : elle vient de la droite ou de la gauche de la bête. Rend leur nombre ; aucune ne bouge s'il y en a moins de deux.</summary>
    public int Affole(Vector3 ici, bool droite)
    {
        var l = Betes.Where(o => o.Vivante && !o.Allie && !o.Marine && !o.EnVol && !o.Dessous && !o.E.Unique && o.Etat is Etat.Repos or Etat.Erre or Etat.Mange or Etat.Rentre && Plat(o.Pos, _j.GlobalPosition) is > 12f and < 85f && _m.Cam.IsPositionInFrustum(o.Pos + Vector3.Up)).ToList(); if (l.Count < 2) return 0;
        var m = l.Aggregate(Vector3.Zero, (v, o) => v + o.Pos) / l.Count; var d = _g.Ici(m + _m.Cam.Plan().droite * (droite ? 60f : -60f)); foreach (var o in l) { o.Bete = null; o.Proie = null; o.Joueur = false; o.Effroi = d; Passe(o, Etat.Fuit, R(6f, 9f)); } return l.Count;
    }

    void Retire(Sauvage s)
    {
        Betes.Remove(s); s.Nid.Membres.Remove(s); _coups.Remove(s.C.Walker);
        foreach (var b in Betes) if (b.Bete == s) { b.Bete = null; if (b.Etat is Etat.Traque or Etat.Attaque or Etat.Fuit) Passe(b, Etat.Repos, 1f); }
        s.C.Scale = Vector3.One; s.C.Walker.Airborne = false; s.C.Visible = false; s.C.ProcessMode = ProcessModeEnum.Disabled; s.Corps.CollisionLayer = 0;
        if (!_reserve.TryGetValue(s.E.Id, out var tas)) _reserve[s.E.Id] = tas = new();
        // Une bête morte garde la pose de sa chute : on ne la réemploie pas.
        if (s.Vivante && tas.Count < 4 && _reserve.Values.Sum(x => x.Count) < 14) tas.Push((s.C, s.Corps)); else { _branches.Remove(s.C.Walker); s.C.QueueFree(); }
    }

    void LeveNid(Nid n)
    {
        // Une tanière est maillée avec la galerie : il ne reste ici qu'un repère.
        if (n.Sol is { } fond) { n.Noeud = new Node3D { Name = "Taniere" + n.Id, Transform = new Transform3D(Planete.Base(n.Dir), n.Dir * (_g.P.Rayon + fond)) }; _g.AddChild(n.Noeud); return; }
        var f = new Facettes(); var r = new Random(n.Id * 7 + 3); var c = Biomes.Tous[(int)(n.E.Pays == Zone.Mer ? Zone.Lagon : n.E.Pays)]; float rayon = Mathf.Clamp(1.1f + n.E.Poids * 0.003f, 1.2f, 2.6f);
        var bois = c.Roche.Lerp(new Color(0.24f, 0.19f, 0.15f), 0.65f); var os = new Color(0.72f, 0.68f, 0.58f);
        for (int i = 0; i < 26; i++)
        {
            float a = i * Mathf.Tau / 26 + (float)r.NextDouble() * 0.2f, q = rayon * (0.88f + 0.26f * (float)r.NextDouble()), t = 0.45f + 0.35f * (float)r.NextDouble(), y = 0.05f + 0.10f * (i % 3);
            Vector3 P(float da, float dq, float dy) => new(Mathf.Cos(a + da) * (q + dq), y + dy, Mathf.Sin(a + da) * (q + dq));
            bool o = n.E.Chasse && r.NextDouble() < 0.3; f.Tube(new[] { P(-t / rayon, 0.06f, 0), P(0, 0.12f, 0.11f), P(t / rayon, -0.02f, 0.02f) }, new[] { 0.035f, o ? 0.045f : 0.055f, 0.02f }, 5, Facettes.Nuance(o ? os : bois, 0.8f + 0.4f * (float)r.NextDouble()), r);
        }
        var p = _g.P; float alt = p.Altitude(n.Dir); n.Noeud = new Node3D { Name = "Nid" + n.Id, Transform = new Transform3D(Planete.Base(n.Dir), n.Dir * (p.Rayon + alt)) };
        n.Noeud.AddChild(new MeshInstance3D { Mesh = f.Maillage(_matNid), VisibilityRangeEnd = 120f }); _g.AddChild(n.Noeud);
    }

    public void Rebase(Transform3D t)
    {
        foreach (var s in Betes) { s.Pos = t * s.Pos; s.But = t * s.But; s.C.GlobalPosition = t * s.C.GlobalPosition; s.C.Walker.Rebase(t); }
    }

    // ---------- Terrain ----------

    /// <param name="gue">Part de sa hauteur que l'eau peut atteindre : 0,55 pour s'engager, davantage pour franchir une bande étroite.</param>
    bool Passe(Sauvage s, Vector3 p, float gue = 0.55f)
    {
        if (s.Marine) return PasseMer(s, p);
        float sol = _g.HeightAt(p.X, p.Z, s.Pos.Y + 0.5f), h = sol - _g.Eau(p.X, p.Z); if (h < -s.C.StandHeight * gue) return false;
        // Dans une galerie : ni dans la paroi, ni sous une voûte trop basse, ni du haut d'un porche.
        if (_g.Boyau(new Vector3(p.X, s.Pos.Y + 0.5f, p.Z), out var b) && (b.Paroi < Mathf.Min(s.Rayon, b.Large * 0.7f) && b.Profond > 3f || b.Haut < s.C.StandHeight * 1.25f || s.Pos.Y - sol > 2.5f || s.Dessous && _g.Pied(new Vector3(p.X, s.Pos.Y + 0.5f, p.Z), Mathf.Min(s.Rayon, 0.45f)) && !_g.Pied(s.Pos + Vector3.Up * 0.5f, 0.1f))) return false;
        return sol - s.Pos.Y < 1.15f * Mathf.Max(0.6f, Plat(p, s.Pos)) + 0.1f;
    }

    // ---------- Décisions ----------

    static void Passe(Sauvage s, Etat e, float t) { s.Etat = e; s.T = t; }

    public float Lien(Espece e) => Liens.TryGetValue(e.Id, out var v) ? v : _regimeJoueur == Regime.Carnivore && e.Regime == Regime.Herbivore ? -0.25f : 0f;

    /// <summary>Le joueur inquiète-t-il cette bête, et de combien de mètres ?</summary>
    float Inquietude(Sauvage s)
    {
        if (s.Allie || Lien(s.E) >= 1f || _m.Survie?.Mort == true) return 0;
        float v = _j.VitesseSol, d = 3f + v * 1.7f;
        if (_regimeJoueur == Regime.Herbivore) d *= 0.6f; if (Lien(s.E) < -0.2f) d += 6f; if (_j.Furtive) d *= 0.75f;
        return d * (s.Dessous ? 1f : Bruit_ * (1f - 0.15f * Nuit)) * (1f - 0.6f * Mathf.Clamp(Lien(s.E), 0, 1));
    }

    void Reflechit(Sauvage s)
    {
        var pj = _j.GlobalPosition; float dj = Plat(s.Pos, pj); bool joueur = _m.Survie?.Mort != true && !s.Allie && !HorsPortee(s); var e = s.E;
        s.Dessous = SousTerre(s.Pos); if (s.Dessous && joueur) dj = s.Trajet = Marche(s, pj); if (e.Aveugle) Ecoute(s, ref dj, ref joueur);
        if (Maitre?.Pense(s, dj, joueur) == true) return;
        if (Intimidee(s, dj, joueur)) return;
        // Déjà engagée : on suit ou on lâche.
        if (s.Etat is Etat.Traque or Etat.Attaque)
        {
            // L'aveugle lâche un rongeur pour un vacarme, et ne se lasse pas de ce qu'elle entend encore.
            if (e.Aveugle && joueur && s.TEntendu < 0.35f)
            {
                if (s.Joueur) s.T = Mathf.Max(s.T, 5f);
                else if (_j.Tapage > 0.5f && dj < 26f && !Treve && s.Craint <= 0 && Lien(e) < 0.45f) { s.Joueur = true; s.Bete = null; s.Proie = null; Passe(s, Etat.Traque, 16f); }
            }
            var c = Cible(s); if (c == null) { Oublie(s); return; }
            float d = Plat(c.Value, s.Pos), chezSoi = Plat(s.Pos, Place(s.Nid));
            if (s.Souffle < 0.06f || d > (s.Bete != null ? 80f : 55f) || chezSoi > (s.Bete != null ? 420f : 90f) && !s.Allie || s.T <= 0) { s.Souffle = Mathf.Min(s.Souffle, 0.3f); s.Faim = Mathf.Max(0, s.Bete != null ? Mathf.Min(s.Faim - 0.12f, 0.3f) : s.Faim - 0.12f); Oublie(s); Passe(s, Etat.Rentre, 14f); }
            return;
        }
        if (s.Etat == Etat.Menace)
        {
            if (dj > 14f || !joueur) { Oublie(s); return; }
            if (s.T <= 0) { if (dj < 9f) { s.Joueur = true; Passe(s, Etat.Attaque, 9f); } else Oublie(s); }
            return;
        }
        // Un danger ? Un prédateur qui rôde, ou le joueur.
        if (e.Humeur is Humeur.Craintive or Humeur.Fiere || s.Vie < e.Vie * 0.3f)
        {
            Sauvage loup = null; float dl = 99f;
            foreach (var o in Betes) if (o.Vivante && o.E != e && o.E.Regime == Regime.Carnivore && o.Etat is Etat.Traque or Etat.Attaque && o.Joueur == false && Plat(o.Pos, s.Pos) is var d && d < (o.Vitesse > o.Marche * 1.4f ? 13f : 4.5f) && d < dl) { loup = o; dl = d; }
            if (loup != null && !s.Allie) { Panique(s, loup, false); return; }
            if (joueur && dj < Inquietude(s) && _j.GlobalPosition.Y > s.Pos.Y - 7f && !(e.Humeur == Humeur.Fiere && s.Vie > e.Vie * 0.5f && Lien(e) > -0.5f)) { Panique(s, null, true); return; }
        }
        if (s.Etat == Etat.Fuit) { if (s.T <= 0) Oublie(s); return; }
        if (s.Allie) { Accompagne(s, dj); return; }
        // Une bête fière ou territoriale ne laisse pas approcher ses petits.
        if (joueur && s.Craint <= 0 && Lien(e) < 0.45f && e.Humeur is Humeur.Territoriale or Humeur.Fiere && dj < (e.Humeur == Humeur.Territoriale ? 7.5f : 4f) * (1f - Mathf.Clamp(Lien(e), 0, 1)) && s.Vie > e.Vie * 0.35f)
        { s.Joueur = true; Passe(s, Etat.Menace, e.Humeur == Humeur.Territoriale ? 2.4f : 3.4f); return; }
        // La faim : charogne d'abord, puis petite proie, troupeau, ou le joueur.
        Quete(s);
        float rode = Rode(s), vue = s.Dessous ? 1f : Vue; if (e.Chasse && s.Faim > 0.4f - 0.16f * rode && s.Souffle > 0.5f)
        {
            if (Betes.Where(o => !o.Vivante && o.Viande > 0 && Plat(o.Pos, s.Pos) < 32f * (s.Dessous ? 1f : Odeur) && s.Dessous == o.Dessous).OrderBy(o => Plat(o.Pos, s.Pos)).FirstOrDefault() is { } mort) { s.Bete = mort; Passe(s, Etat.Mange, 20f); return; }
            float mieux = (s.EnVol ? 52f : 34f) * vue * (1f + 0.25f * rode); Sauvage b = null; Animal a = null; bool moi = false;
            if (_m.Faune != null && s.Piste == null) foreach (var q in _m.Faune.Betes) if (q.Aliment == (s.Marine ? "poisson" : "proie") && q.Absent <= 0 && q.Carcasse <= 0 && q.Dessous == s.Dessous && Plat(q.Pos, s.Pos) < mieux && Marche(s, q.Pos) is var d && d < mieux) { mieux = d; a = q; }
            if (e.Regime == Regime.Carnivore)
            {
                foreach (var o in Betes) if (o.Vivante && o.E != e && o.E.Regime == Regime.Herbivore && ASaTaille(s, o) && !TropHaut(s, o) && Mathf.Lerp(0.12f, 0.75f, o.Vie / o.E.Vie) is var k && Plat(o.Pos, s.Pos) * k < mieux && s.Dessous == o.Dessous && Marche(s, o.Pos) * k is var d && d < mieux) { mieux = d; b = o; a = null; }   // la blessée d'abord
                // Une meute partie pour un troupeau ne se rabat pas sur le joueur en plein jour, sauf s'il lui passe sous le nez ; la nuit, si.
                bool ailleurs = s.Piste != null || rode < 0.5f && s.Nid.TChasse > 10f;
                if (joueur && !Treve && s.Craint <= 0 && Lien(e) < 0.45f && (!ailleurs || dj < 9f) && dj * (Lien(e) < -0.2f ? 0.7f : 1f) * (e.Aveugle ? 1f - 0.65f * Mathf.Min(1, _j.Tapage) : 1f) < Mathf.Min(mieux, 26f * vue * (1f + 0.4f * rode))) { moi = true; b = null; a = null; }
            }
            if (moi || b != null || a != null) { s.Joueur = moi; s.Bete = b; s.Proie = a; Passe(s, Etat.Traque, 16f + (b != null ? Plat(b.Pos, s.Pos) / Mathf.Max(1f, s.Marche) : 0)); if (b != null) Lance(s); return; }   // le temps de ramper jusqu'au troupeau
        }
        if (s.Piste != null || s.T > 0) return;
        // Vie ordinaire.
        var nid = Place(s.Nid); float loin = Plat(nid, s.Pos);
        if (Serre(s, nid)) return;
        if (loin > 42f + 16f * rode) { s.But = nid; Passe(s, Etat.Rentre, 25f); }
        else if (s.Ailee && s.Etat != Etat.Plane && R(0, 1) < 0.55f) { s.Sens = R(0, 1) < 0.5f ? 1 : -1; Passe(s, Etat.Plane, R(22, 55)); }
        else if (s.Etat == Etat.Plane) { s.But = nid; Passe(s, Etat.Rentre, 12f); }
        else if (e.Regime != Regime.Carnivore && R(0, 1) < 0.55f && _g.Emerge(s.Pos.X, s.Pos.Z) > 0.1f) Passe(s, Etat.Mange, R(4, 10));
        else if (R(0, 1) < 0.6f)
        {
            float a = R(0, Mathf.Tau), l = R(4, 17) * (1f + 0.6f * rode); var q = s.Pos + new Vector3(Mathf.Cos(a) * l, 0, Mathf.Sin(a) * l);
            if (loin > 24f + 14f * rode) q = q.Lerp(nid, 0.6f);
            if (joueur && rode > 0.5f) Flaire(s, dj, ref q);
            s.But = Passe(s, q) ? q : nid; Passe(s, Etat.Erre, l / 1.2f + 3f);
        }
        else Passe(s, Etat.Repos, R(2, 6));
    }

    void Oublie(Sauvage s) { s.Bete = null; s.Proie = null; s.Joueur = false; Passe(s, Etat.Repos, R(0.8f, 2.5f)); }

    /// <summary>Une bête s'enfuit, et son groupe avec elle.</summary>
    void Panique(Sauvage s, Sauvage cause, bool joueur)
    {
        foreach (var o in s.Nid.Membres)
            if (o.Vivante && !o.Allie && Plat(o.Pos, s.Pos) < 18f && (o == s || o.Etat != Etat.Fuit)) { o.Bete = cause; o.Joueur = joueur; o.Proie = null; Passe(o, Etat.Fuit, R(3f, 4.5f)); }
    }

    void Accompagne(Sauvage s, float dj)
    {
        // L'alliée se bat aux côtés du joueur.
        var ennemi = Betes.Where(o => o.Vivante && !o.Allie && o.Joueur && o.Etat is Etat.Attaque or Etat.Traque && Plat(o.Pos, _j.GlobalPosition) < 16f).OrderBy(o => Plat(o.Pos, s.Pos)).FirstOrDefault() ?? (_cibleJoueur is { Vivante: true, Allie: false } c && Plat(c.Pos, s.Pos) < 20f ? c : null);
        if (ennemi != null && s.Vie > s.E.Vie * 0.3f) { s.Bete = ennemi; Passe(s, Etat.Attaque, 12f); return; }
        // La montagne entre elle et le joueur : elle prend par les galeries ; si elle n'y arrive pas, elle le retrouve plus loin.
        bool lui = SousTerre(_j.GlobalPosition); if (lui || s.Dessous) { s.Trajet = Marche(s, _j.GlobalPosition); s.TPerdue = lui != s.Dessous && !_j.EnVol && Mathf.Abs(s.Pos.Y - _j.GlobalPosition.Y) > 5f || s.Trajet > 48f ? s.TPerdue + Tic : 0; if (s.TPerdue > 5f) { s.TPerdue = 0; Retrouve(s); } } else s.Trajet = s.TPerdue = 0;
        s.Etat = Etat.Suit;
    }
    Sauvage _cibleJoueur;
    /// <summary>Le temps de regarder autour de soi après une naissance : aucune affamée ne se met en chasse du joueur, sauf s'il a frappé le premier. Les bêtes territoriales menacent toujours.</summary>
    public float Repit = 35f;
    bool Treve => Age < Repit && _cibleJoueur == null;

    Vector3? Cible(Sauvage s)
    {
        if (s.Joueur) return _m.Survie?.Mort == true || HorsPortee(s) ? null : s.E.Aveugle ? Ouie(s) : _j.GlobalPosition;
        if (s.Bete != null) return s.Bete.Vivante && !TropHaut(s, s.Bete) ? s.Bete.Pos : null;
        if (s.Proie != null) return s.Proie.Absent <= 0 && s.Proie.Carcasse <= 0 ? s.Proie.Pos : null;
        return null;
    }

    // ---------- Corps ----------

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("sauvages, pas");
        if (_g == null) return;
        float dt = (float)delta; Age += dt;
        SuitNids(dt); SuitHeure(); if (!Actives) return;
        foreach (var s in Betes.ToArray())
        {
            s.Age += dt; s.TAssomme -= dt; s.TBlesse += dt; s.TJoueur += dt; s.T -= dt; s.TCoup -= dt * s.Vif; s.Engourdi -= dt; s.TPose -= dt; s.Pense -= dt;
            if (!s.Vivante) { Git(s, dt); continue; }
            if (s.Pris) continue;
            s.Faim = Mathf.Min(1f, s.Faim + dt / 150f); if (s.TBlesse > 12f) s.Vie = Mathf.Min(s.E.Vie, s.Vie + s.E.Vie * 0.012f * dt);
            if (s.Pense <= 0) { s.Pense = 0.2f + R(0, 0.06f); Reflechit(s); }
            Agit(s, dt);
        }
    }

    void Agit(Sauvage s, float dt)
    {
        var w = s.C.Walker; var voulu = Vector3.Zero; float allure = 0; Vector3? regarde = null;
        switch (s.Etat)
        {
            case Etat.Erre or Etat.Rentre:
                voulu = s.But - s.Pos; allure = s.Marche * (s.Piste != null ? 1.3f : s.Etat == Etat.Rentre ? 1.15f : 0.8f); voulu.Y = 0; if (voulu.Length() < 1.6f) { allure = 0; s.T = Mathf.Min(s.T, 0); }
                break;
            case Etat.Fuit:
                var de = s.Joueur ? _j.GlobalPosition : s.Bete?.Pos ?? (s.Effroi is { } peur ? _g.VersScene(peur * _g.P.Rayon) : s.Pos); voulu = s.Pos - de; voulu.Y = 0;
                // On fuit loin du danger, mais plutôt vers les siens.
                if (s.Dessous && !s.EnVol && (_g.Abri(s.Pos, de) - s.Pos) with { Y = 0 } is var ab && ab.LengthSquared() > 1f) voulu = ab.Normalized() * 4f;
                voulu = voulu.Normalized() + (s.Dessous ? Vector3.Zero : (Place(s.Nid) - s.Pos).Normalized()) * 0.25f + new Vector3(Mathf.Sin(s.Age * 1.3f + s.Rayon * 9), 0, Mathf.Cos(s.Age * 1.1f)) * 0.3f; allure = s.Course * Mathf.Lerp(0.55f, 0.96f, s.Souffle) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp(s.Vie / s.E.Vie * 1.25f, 0, 1));   // blessée, elle boite
                break;
            case Etat.Menace:
                regarde = _j.GlobalPosition; if (s.T > 0.5f && s.TCoup <= 0) { w.Menace(1.4f); s.TCoup = 1.1f; }
                break;
            case Etat.Recule: Recule(s, ref voulu, ref allure, ref regarde); break;
            case Etat.Traque or Etat.Attaque:
                if (Cible(s) is not { } c) { Oublie(s); break; }
                voulu = c - s.Pos; voulu.Y = 0; float d = voulu.Length(), portee = Portee(s); regarde = c;
                // À l'affût d'abord, au galop ensuite.
                bool fuyarde = s.Bete is { Etat: Etat.Fuit } || s.Proie is { Peur: > 0 }, affut = s.Etat == Etat.Traque && d > (s.Joueur ? 11f : 7f) && !fuyarde;
                allure = affut ? s.Marche * (s.E.Unique && !s.Joueur && d > 27f ? 1.9f : 1f) : s.Course * Mathf.Lerp(0.6f, s.Joueur ? 1f : 1.12f, s.Souffle);
                // La détente : quelques secondes au-dessus de sa vitesse de course, pour les bêtes qui chassent.
                if (!affut && s.E.Regime == Regime.Carnivore && s.Souffle > (s.E.Unique ? 0.35f : 0.6f)) allure = Mathf.Max(allure, Mathf.Clamp(s.Course * 1.45f, s.E.Unique && !s.Joueur ? 7.6f : 4.5f, s.Joueur ? Mathf.Max(4.5f, _j.Course * 1.08f) : 8.5f));
                // Elle arrive à l'allure de sa cible : lancée trop vite, elle la dépasserait et devrait faire demi-tour.
                float reste = Mathf.Max(0, d - portee * 0.75f);
                allure = Mathf.Min(allure, Mathf.Min(reste * 5f, Mathf.Sqrt(14f * reste)) + (s.Joueur ? _j.VitesseSol : s.Bete?.Vitesse ?? s.Proie?.Vitesse ?? 0) * 0.95f);
                if (d < portee + (s.Joueur ? 0.45f : 0.25f) && s.TCoup <= 0 && (s.EnVol || Mathf.Abs(Mathf.AngleDifference(s.Cap, Mathf.Atan2(voulu.X, voulu.Z))) < 0.6f) && Mathf.Abs(c.Y - s.Pos.Y) < Ecart(s, d) && w.Strike(c + Vector3.Up * 0.3f)) { s.TCoup = R(1.5f, 2.3f); if (s.Ailee && s.Joueur) { s.TPose = 1.5f; s.TCoup += 1.7f; } s.Etat = Etat.Attaque; }
                if (w.Striking) { w.Aim(c + Vector3.Up * 0.3f); }
                break;
            case Etat.Suit:
                voulu = _j.GlobalPosition - s.Pos; voulu.Y = 0; float dj = Mathf.Max(voulu.Length(), s.Trajet), place = 3.2f + _j.Longueur + s.Rayon + (Betes.IndexOf(s) % 3) * 1.2f; regarde = _j.GlobalPosition;
                allure = dj > place + 0.4f ? Mathf.Clamp((dj - place) * 1.6f, 0.6f, s.Course) : 0; if (dj > 70f) Rejoint(s);
                break;
            case Etat.Mange:
                if (s.Bete != null) MangeCarcasse(s, ref voulu, ref allure, ref regarde, dt);
                else { w.Reach(w.GrazePoint(), s.E.Stats.Diet.Contains("vase") ? MouthUse.Filtrer : MouthUse.Brouter); s.Faim = Mathf.Max(0, s.Faim - dt * 0.05f); if (s.T <= 0) w.Chew(1.2f); }
                break;
        }
        if (s.TAssomme > 0 && !s.Marine) { voulu = Vector3.Zero; allure = 0; }
        bool effort = allure > s.Marche * 1.3f; s.Souffle = Mathf.Clamp(s.Souffle + (effort ? -dt / (s.EnVol ? 26f : 11f) : dt / 14f)   /* en vol, elle plane entre deux passages */, 0, 1);
        if (s.Marine) { Croise(s, voulu, allure, dt); return; }
        Envole(s, ref voulu, ref allure, dt);
        if (SEnvole(s)) Plane(s, voulu, allure, dt); else Deplace(s, voulu, allure, regarde, dt);
    }

    /// <summary>Distance de corps à corps où le coup porte. Le joueur a sa propre épaisseur, comme les bêtes : sans elle, un grand corps tenait la gueule trop loin.</summary>
    public float PorteeDe(Sauvage s) => Portee(s);
    float Portee(Sauvage s) => s.C.Walker.StrikeReach + 0.15f + (s.Bete != null ? s.Bete.Rayon * 0.8f : s.Joueur ? Mathf.Max(0.35f, Mathf.Clamp(_j.Longueur * 0.32f, 0.3f, 1.2f) * 0.8f) : 0.1f);

    void MangeCarcasse(Sauvage s, ref Vector3 voulu, ref float allure, ref Vector3? regarde, float dt)
    {
        var m = s.Bete; if (m.Viande <= 0) { Oublie(s); return; }
        voulu = m.Pos - s.Pos; voulu.Y = 0; float d = voulu.Length(); regarde = m.Pos;
        if (d > s.C.Walker.StrikeReach + m.Rayon * 0.9f) { allure = s.Marche * 1.2f; return; }
        s.C.Walker.Reach(m.Pos + Vector3.Up * 0.15f, MouthUse.Saisir);
        if ((s.C.Walker.MouthThere || s.Marine) && s.TCoup <= 0) { s.TCoup = 2.6f; m.Viande--; s.Faim = Mathf.Max(0, s.Faim - 0.35f); s.Vie = Mathf.Min(s.E.Vie, s.Vie + s.E.Vie * 0.1f); s.C.Walker.Chew(1.6f); if (s.Faim < 0.1f) Oublie(s); }
    }

    /// <summary>Alliée distancée : elle rattrape le joueur hors de sa vue.</summary>
    void Rejoint(Sauvage s)
    {
        for (int i = 0; i < 12; i++) { float a = _j.Cap + Mathf.Pi + R(-0.7f, 0.7f), l = R(16, 26); var q = _j.GlobalPosition + new Vector3(Mathf.Sin(a) * l, 0, Mathf.Cos(a) * l); q.Y = _g.HeightAt(q.X, q.Z, _j.GlobalPosition.Y + 0.5f); if (s.Marine ? PasseMer(s, q) : q.Y - _g.Eau(q.X, q.Z) > 0.1f && !_g.Separe(q + Vector3.Up * 0.5f, _j.GlobalPosition + Vector3.Up * 0.5f) && !(_g.Boyau(q + Vector3.Up * 0.5f, out var bo) && bo.Paroi < s.Rayon)) { s.Pos = q; return; } }
    }

    void Deplace(Sauvage s, Vector3 voulu, float allure, Vector3? regarde, float dt)
    {
        voulu.Y = 0; if (s.Dessous || s.Etat == Etat.Suit && SousTerre(_j.GlobalPosition)) voulu = ParLesGaleries(s, voulu, dt); bool va = allure > 0.05f && voulu.LengthSquared() > 1e-4f;
        // Chacun garde sa place : on s'écarte des voisins.
        var ecart = Vector3.Zero;
        foreach (var o in Betes) { if (o == s || !o.Vivante && o != s.Bete) continue; var d = s.Pos - o.Pos; d.Y = 0; float l = d.Length(), min = s.Rayon + o.Rayon + 0.35f; if (l < min && l > 0.01f && !(o == s.Bete && s.Etat is (Etat.Attaque or Etat.Traque))) ecart += d / l * (min - l); }
        // Et l'on cède le passage au joueur qui insiste : couchée en travers d'une galerie étroite, une bête paisible le murait.
        if (!va && s.Etat is Etat.Repos or Etat.Erre && !s.EnVol && !s.Marine && !s.C.Walker.Striking && _j.Voulu.LengthSquared() > 0.25f)
        {
            var d = s.Pos - _j.GlobalPosition; float haut = Mathf.Abs(d.Y); d.Y = 0; float l = d.Length();
            if (haut < 1.5f && l > 0.01f && l < s.Rayon + _j.RayonCorps + 0.45f && d.Dot(_j.Voulu) > 0.5f * l * _j.Voulu.Length()) { voulu = d / l + _j.Voulu.Normalized() * 0.5f; allure = Mathf.Max(0.9f, s.Marche); va = true; }
        }
        float cap = s.Cap; bool trouve = false;
        if (va)
        {
            var dir = (voulu.Normalized() + ecart * 0.8f).Normalized(); cap = Mathf.Atan2(dir.X, dir.Z);
            s.TRayon -= dt; s.TDevie -= dt;
            if (s.TRayon <= 0)
            {
                s.TRayon = 0.18f; float l = s.Rayon + 0.9f + s.Vitesse * 0.45f; if (s.Etat is Etat.Traque or Etat.Attaque) l = Mathf.Min(l, Mathf.Max(0.3f, voulu.Length()));   // un arbre derrière la proie ne détourne pas d'elle
                var o = s.Pos + Vector3.Up * Mathf.Max(0.45f, s.C.StandHeight * 0.7f); var f = new Vector3(Mathf.Sin(cap), 0, Mathf.Cos(cap));
                using var hit = Rayon.Lance(GetWorld3D().DirectSpaceState, o, o + f * l);
                if (hit.Count > 0 && hit["normal"].AsVector3() is var nn && nn.Y < 0.6f)
                {
                    // Contourne du côté où la paroi s'ouvre.
                    if (s.TDevie <= 0) s.Sens = new Vector3(nn.X, 0, nn.Z).Cross(f).Y > 0 ? -1 : 1; s.TDevie = 0.55f;
                }
            }
            if (s.TDevie > 0) cap += s.Sens * 1.15f;
            // Eau profonde, falaise : la meilleure direction voisine.
            void Cherche(int voies, float loin)
            {
                for (int k = 0; k < voies && !trouve; k++)
                {
                    float c = cap + (k + 1) / 2 * (k % 2 == 0 ? 0.42f : -0.42f) * s.Sens; if (!Passe(s, s.Pos + new Vector3(Mathf.Sin(c), 0, Mathf.Cos(c)) * loin)) continue;
                    cap = c; trouve = true;
                }
            }
            Cherche(9, 0.9f + s.Vitesse * 0.25f);
            // Ralentie au milieu d'un gué, elle ne voit plus la rive : elle regarde plus loin, et tout autour.
            if (!trouve && !Passe(s, s.Pos)) { Cherche(15, 1.8f); Cherche(15, 3.2f); }
            if (!trouve) { allure = 0; if (s.Etat is Etat.Erre or Etat.Rentre) s.T = 0; }
        }
        else if (regarde is { } r) cap = Mathf.Atan2(r.X - s.Pos.X, r.Z - s.Pos.Z);
        if (s.C.Walker.Striking && regarde is { } v) cap = Mathf.Atan2(v.X - s.Pos.X, v.Z - s.Pos.Z);
        float tour = Mathf.Clamp(5.6f - s.C.BodyLength * 0.75f - s.E.Poids * 0.003f, 1.6f, 5f), a = Mathf.AngleDifference(s.Cap, cap); s.Cap += Mathf.Clamp(a * 7f * dt, -tour * dt, tour * dt);
        float cible = va ? allure * Mathf.Max(0.15f, Mathf.Cos(a)) : 0; float eau = _g.Eau(s.Pos.X, s.Pos.Z) - _g.HeightAt(s.Pos.X, s.Pos.Z, s.Pos.Y + 0.5f); if (eau > 0) cible *= 1f - 0.5f * Mathf.Clamp(eau / s.C.StandHeight, 0, 1);
        s.Vitesse = Mathf.MoveToward(s.Vitesse, cible * s.Vif, (cible > s.Vitesse ? 6.5f : 10f) * dt);
        var pas = new Vector3(Mathf.Sin(s.Cap), 0, Mathf.Cos(s.Cap)) * s.Vitesse * dt + s.Recul * dt; s.Recul *= Mathf.Exp(-6f * dt);
        if (!va && ecart.LengthSquared() > 0.01f) pas += ecart * Mathf.Min(1f, 1.2f * dt);
        // Le joueur ne se laisse pas traverser.
        var pj = s.Pos + pas - _j.GlobalPosition; pj.Y = 0; float dj = pj.Length(), mini = s.Rayon + _j.Largeur * 0.5f + 0.1f; if (dj < mini && dj > 0.01f && !_j.Nage) pas += pj / dj * Mathf.Min(mini - dj, 2.5f * dt);
        var n = s.Pos + pas; if (Passe(s, n) || trouve && Passe(s, n, 1.1f)) s.Pos = n; else s.Vitesse *= 0.6f;   // la rive d'en face est bonne : elle franchit la bande d'eau qui l'en sépare
        // Sa cible est de l'autre côté d'une eau sans gué : elle finit par renoncer.
        if (s.Etat is Etat.Traque or Etat.Attaque && !s.Joueur && !s.E.Unique && va && s.Vitesse < 0.4f && !s.C.Walker.Striking && voulu.Length() > Portee(s) + 1f) { if ((s.TBloque += dt) > 3f) { s.TBloque = 0; s.Faim = Mathf.Min(s.Faim, 0.3f); Oublie(s); Passe(s, Etat.Rentre, 14f); } } else s.TBloque = 0;
        float y = Mathf.Max(_g.HeightAt(s.Pos.X, s.Pos.Z, s.Pos.Y + 0.5f), _g.Eau(s.Pos.X, s.Pos.Z) - s.C.StandHeight * 0.8f); s.Pos.Y = Mathf.Lerp(s.Pos.Y, y, 1f - Mathf.Exp(-14f * dt)); if (s.Pos.Y < y - 0.3f) s.Pos.Y = y - 0.3f;
        // Très loin : la bête glisse sans remuer, le brouillard la couvre.
        float vu = Plat(s.Pos, _j.GlobalPosition); s.C.Walker.Animated = vu < 95f; s.C.Walker.Every = vu < 24f || s.C.Walker.Striking ? 1 : vu < 48f ? 2 : 3;
        s.C.GlobalTransform = new Transform3D(new Basis(Vector3.Up, s.Cap), s.Pos); s.Corps.GlobalTransform = s.C.GlobalTransform;
    }

    /// <summary>Morte : elle s'affaisse sur le flanc et reste là, à la merci des charognards.</summary>
    void Git(Sauvage s, float dt)
    {
        s.Couche = Mathf.Min(1f, s.Couche + dt / 0.65f); float k = s.Couche * s.Couche * (3 - 2 * s.Couche);
        s.Vitesse = Mathf.MoveToward(s.Vitesse, 0, 9f * dt); var n = s.Pos + new Vector3(Mathf.Sin(s.Cap), 0, Mathf.Cos(s.Cap)) * s.Vitesse * dt + s.Recul * dt; s.Recul *= Mathf.Exp(-5f * dt);
        if (s.Dessous ? Passe(s, n) : s.Marine || _g.Emerge(n.X, n.Z) > -0.6f) s.Pos = n;
        // Vidée de sa chair, elle s'enfonce dans le sol.
        float fond = s.Viande <= 0 || s.Age > 100f ? Mathf.Clamp((s.Viande <= 0 ? s.Age - 2.5f : s.Age - 100f) * 0.25f, 0, 1.2f) : 0; if (s.Viande <= 0 && s.Age > 6f) s.Age = Mathf.Max(s.Age, 6.01f);
        var h = s.Dessous ? Vector3.Up : _g.NormalAt(s.Pos.X, s.Pos.Z); float sol = _g.HeightAt(s.Pos.X, s.Pos.Z, s.Pos.Y + 0.5f);
        // Tuée en plein ciel, elle tombe.
        if (s.EnVol) { s.Monte -= 18f * dt; s.Pos.Y += s.Monte * dt; if (s.Pos.Y <= sol) s.EnVol = false; }
        // Morte dans l'eau, elle descend lentement vers le fond.
        else if (s.Marine) s.Pos.Y = Mathf.Max(sol, s.Pos.Y - 0.7f * dt);
        if (!s.EnVol && !s.Marine) s.Pos.Y = sol;
        var b = new Basis(new Quaternion(Vector3.Up, Vector3.Up.Slerp(h, k))) * new Basis(Vector3.Up, s.Cap) * new Basis(Vector3.Back, s.Sens * k * 1.42f);
        s.C.GlobalTransform = new Transform3D(b, s.Pos + Vector3.Up * (k * s.C.BodyWidth * 0.36f - fond) ); s.Corps.CollisionLayer = 0;
    }

    // ---------- Coups ----------

    /// <summary>Le coup d'une bête porte : la cible est touchée si elle est encore à portée.</summary>
    void Porte(Sauvage s)
    {
        if (!s.Vivante) return;
        if (s.Joueur) { if (!HorsPortee(s) && Mathf.Abs(_j.GlobalPosition.Y - s.Pos.Y) < Atteinte && Plat(s.Pos, _j.GlobalPosition) < Portee(s) + 0.7f) { _m.Survie?.Blesse(Maitre?.Retient(s) ?? s.E.Degats * R(0.85f, 1.15f), s); if (_m.Survie?.Trait("Hérissée") == true) Blesse(s, s.E.Vie * 0.08f, null); if (s.Vivante && _j.Bete?.Stats.Has("venin") == true) { s.Engourdi = 5f; Blesse(s, s.E.Vie * 0.06f, null); } } }
        else if (s.Bete is { Vivante: true } b) { if (Plat(s.Pos, b.Pos) < Portee(s) + 0.8f && Mathf.Abs(b.Pos.Y - s.Pos.Y) < Ecart(s, Plat(s.Pos, b.Pos)) + 0.4f) Blesse(b, s.E.Degats * R(0.9f, 1.2f) * (s.E.Chasse && b.Etat == Etat.Fuit && !b.Allie ? 1.6f : 1f), s); }   // la fuyarde est prise par l'arrière
        else if (s.Proie is { Carcasse: <= 0, Absent: <= 0 } a && Plat(s.Pos, a.Pos) < Portee(s) + 0.9f)
        { var c = a.Pos - s.Pos; c.Y = 0; _m.Faune.Tue(a, c.Normalized()); _m.Faune.Mange(a); s.Faim = Mathf.Max(0, s.Faim - 0.45f); s.C.Walker.Chew(2.2f); Oublie(s); Passe(s, Etat.Repos, 3.5f); }
    }

    /// <param name="par">Bête qui frappe ; nulle : le joueur.</param>
    public void Blesse(Sauvage s, float degats, Sauvage par)
    {
        if (!s.Vivante) return;
        if (par == null || par.Allie) degats *= Maitre?.Touche(s, par == null) ?? 1f;
        s.Vie -= degats; s.TBlesse = 0; if (s.EnVol) s.TPose = 1.4f; var de = par?.Pos ?? _j.GlobalPosition; var sens = s.Pos - de; sens.Y = 0; sens = sens.LengthSquared() > 1e-4f ? sens.Normalized() : Vector3.Back; s.Recul = sens * Mathf.Clamp(260f / Mathf.Max(60f, s.E.Poids), 0.6f, 2.6f);
        if (par == null) { if (_j.Bete?.Stats.Has("engourdit") == true) s.Engourdi = 4f; _cibleJoueur = s; s.TJoueur = 0; Liens[s.E.Id] = Mathf.Max(-1f, Lien(s.E) - (s.Allie ? 1f : 0.35f)); s.Allie = false; }
        if (s.Vie <= 0) { Meurt(s, par); return; }
        // Touchée : les craintives détalent, les autres rendent les coups, et le groupe s'en mêle.
        bool lache = s.E.Humeur == Humeur.Craintive || s.Vie < s.E.Vie * 0.25f;
        if (lache) { Panique(s, par, par == null); return; }
        foreach (var o in s.Nid.Membres.Where(o => o.Vivante && !o.Allie && (o == s || Plat(o.Pos, s.Pos) < 14f && o.Etat is not (Etat.Attaque or Etat.Fuit))).Take(3)) { o.Joueur = par == null; o.Bete = par; o.Proie = null; Passe(o, Etat.Attaque, 12f); }
    }

    /// <summary>Jetée à terre par un piqué : elle ne fuit ni ne frappe avant de s'être relevée.</summary>
    public void Assomme(Sauvage s, float duree) { if (!s.Vivante || s.E.Unique) return; s.TAssomme = duree; s.TCoup = Mathf.Max(s.TCoup, duree + 0.3f); s.Vitesse = 0; }

    void Meurt(Sauvage s, Sauvage par)
    {
        s.Vie = 0; s.Vivante = false; s.Etat = Etat.Mort; s.Age = 0; s.Sens = R(0, 1) < 0.5f ? 1 : -1; s.C.Walker.Animated = false; s.Nid.Morts++; s.Nid.Repeuple = 150f;
        if (_cibleJoueur == s) _cibleJoueur = null;
        foreach (var o in Betes) if (o.Bete == s && o.Vivante) { if (o.E.Chasse && !o.Allie) { o.Joueur = false; Passe(o, Etat.Mange, 25f); } else Oublie(o); }
        Tuee?.Invoke(s, par == null || s.TJoueur < 20f);
    }

    // ---------- Liens ----------

    /// <summary>Cri d'appel du joueur : les bêtes calmes à portée répondent et s'habituent à lui. Rend l'espèce touchée.</summary>
    public Espece Appelle(float portee, float force)
    {
        Espece touchee = null; bool pleine = Betes.Count(b => b.Allie && b.Vivante) >= MaxAllies;
        // Meute au complet : l'appel va d'abord à ceux qui ne sont pas encore des amis.
        foreach (var s in Betes.Where(s => s.Libre && Plat(s.Pos, _j.GlobalPosition) < portee).OrderBy(s => pleine && Lien(s.E) >= 1f).ThenBy(s => Plat(s.Pos, _j.GlobalPosition)))
        {
            // Un ami lâche la piste qu'il suivait ; un inconnu en chasse n'écoute pas.
            if (s.Etat is Etat.Attaque or Etat.Fuit || s.Etat == Etat.Traque && Lien(s.E) < 1f) continue;
            if (touchee != null && s.E != touchee) continue;
            s.Joueur = true; if (s.Etat != Etat.Menace || s.T > 0.8f) Passe(s, Etat.Repos, 3f); s.But = _j.GlobalPosition; s.C.Walker.Chew(0.9f); touchee ??= s.E;
        }
        if (touchee == null) return null;
        // Un prédateur se laisse moins facilement apprivoiser ; un mangeur d'herbe se méfie d'une gueule à crocs.
        float k = touchee.Regime == Regime.Carnivore ? 0.55f : _regimeJoueur == Regime.Carnivore && touchee.Regime == Regime.Herbivore ? 0.6f : 1f; float avant = Lien(touchee); Liens[touchee.Id] = Mathf.Min(1f, avant + force * k);
        if (avant < 1f && Liens[touchee.Id] >= 1f) Alliance?.Invoke(touchee);
        if (Liens[touchee.Id] >= 1f)
        {
            int n = Betes.Count(b => b.Allie && b.Vivante);
            foreach (var s in Betes.Where(s => s.Libre && s.E == touchee).OrderBy(s => Plat(s.Pos, _j.GlobalPosition)).Take(Mathf.Clamp(MaxAllies - n, 0, 1))) { s.Allie = true; s.Joueur = false; s.Bete = null; s.Etat = Etat.Suit; }
        }
        return touchee;
    }

    /// <summary>Bête vivante la plus proche devant le joueur : celle que l'on vise, que l'on nomme.</summary>
    public Sauvage Devant(float portee, float angle = 1.3f, float dessous = 0)
    {
        Sauvage m = null; float mieux = 99f;
        foreach (var s in Betes)
        {
            if (!s.Vivante) continue; var d = s.Pos - _j.GlobalPosition; if (Mathf.Abs(d.Y) > Atteinte + _j.HauteurCorps && !(d.Y < 0 && -d.Y < dessous)) continue; float l = new Vector2(d.X, d.Z).Length() - s.Rayon, e = Mathf.Abs(Mathf.AngleDifference(_j.Cap, Mathf.Atan2(d.X, d.Z)));
            if (l > portee || e > angle && l > 0.8f) continue; float q = l + e * 0.8f; if (q < mieux) { mieux = q; m = s; }
        }
        return m;
    }
}
