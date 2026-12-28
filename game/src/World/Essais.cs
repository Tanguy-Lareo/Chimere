using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>
/// Vérification automatique du monde sans affichage : « godot --headless --path game --fixed-fps 60
/// res://scenes/World.tscn -- --essai --creature=poney ». Code de sortie 1 si un contrôle échoue.
/// </summary>
public class Essais
{
    readonly Monde _m;
    int _echecs;

    public Essais(Monde m) { _m = m; }

    void Controle(string nom, bool ok, string detail = "")
    {
        if (!ok) _echecs++;
        GD.Print($"[essai] {(ok ? "OK   " : "ÉCHEC")} {nom} {detail}");
    }

    async Task Images(int n) { for (int i = 0; i < n; i++) await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.PhysicsFrame); }

    /// <summary>« --attaque » : charges lancées sur une proie en fuite ; mesure l'écart gueule-proie à l'impact, puis le dépassement.</summary>
    async Task Charges()
    {
        var j = _m.Joueur; var s = _m.Survie; var ile = _m.Ile;
        int touche = 0, tenues = 0, n = 0; float pireEcart = 0, pireSuite = 0;
        foreach (float elan in new[] { 0f, 0.5f, 1f })
            foreach (float recul in new[] { 0.9f, 1.4f, s.Elan - j.Longueur * 0.5f })
                for (int k = 0; k < 2; k++)
                {
                    var g = _m.Faune.Betes.First(b => b.Aliment == "proie" && b.Pays == Zone.Prairie && b.Absent <= 0 && b.Carcasse <= 0);
                    s.Endurance = s.EnduranceMax; s.Faim = 60; s.Soif = 60;
                    var dep = new Vector3(4 + k * 3, 0, 26);
                    g.Pos = dep + new Vector3(0, ile.HeightAt(dep.X, dep.Z), 6f); g.Cap = 0; g.Vitesse = 3f * elan; g.Peur = 2f; g.Souffle = 0;
                    j.Place(dep, 0); j.Voulu = Vector3.Back; j.Sprint = true;
                    // Prend son élan, la proie tenue à distance voulue au moment du clic.
                    for (int q = 0; q < 90 && j.VitesseSol < j.Course * elan * 0.95f; q++) await Images(1);
                    if (elan == 0) j.Voulu = Vector3.Zero;
                    var p = j.GlobalPosition; g.Pos = p + new Vector3(0.15f, 0, recul + j.Longueur * 0.5f); g.Pos.Y = ile.HeightAt(g.Pos.X, g.Pos.Z); g.Cap = 0;
                    s.Attaque();
                    bool pied = j.Bete.Walker.Attack == Creatures.AttackKind.Patte;   // on mesure le pied, puis on attend que la gueule ramasse
                    float ecart = 99, suite = 0; Vector3 coup = default;
                    for (int q = 0; q < (pied ? 130 : 60); q++)
                    {
                        await Images(1);
                        var m = pied ? j.Bete.Legs.Select(l => l.Tip.GlobalPosition).MinBy(b => b.DistanceTo(g.Pos)) : j.Bete.Walker.Mouth; if (pied && q > 20) j.Voulu = Vector3.Zero;
                        if (g.Carcasse <= 0) ecart = Mathf.Min(ecart, new Vector2(m.X - g.Pos.X, m.Z - g.Pos.Z).Length());
                        else { if (coup == default) coup = j.GlobalPosition; if (j.Bete.Walker.Striking) suite = Mathf.Max(suite, j.GlobalPosition.DistanceTo(coup)); }
                    }
                    n++; if (g.Carcasse > 0) touche++; if (g.Tenue) tenues++;
                    pireEcart = Mathf.Max(pireEcart, ecart); pireSuite = Mathf.Max(pireSuite, suite);
                    GD.Print($"[charge] élan {elan:0.0} recul {recul:0.0} : touchée={g.Carcasse > 0} tenue={g.Tenue} écart {(pied ? "pied" : "gueule")} {ecart:0.00} m, avance après le coup {suite:0.00} m");
                    // La proie posée puis mangée.
                    j.Voulu = Vector3.Zero; j.Sprint = false; await Images(20);
                    if (g.Tenue && k == 0) { float f = s.Faim; s.Agit = true; await Images(130); s.Agit = false; if (s.Faim < f + 5) { _echecs++; GD.Print($"[charge] ÉCHEC repas : faim {f:0} -> {s.Faim:0} « {s.Invite} »"); } }
                    if (g.Carcasse > 0) _m.Faune.Mange(g);
                    await Images(10);
                }
        Controle("charges", touche >= n - 1 && pireSuite < 0.8f, $"{_m.Joueur.Bete.Walker.Attack} touchées {touche}/{n}, tenues {tenues}, pire écart {pireEcart:0.00} m, pire avance {pireSuite:0.00} m");
    }

    public async Task Lance()
    {
        if (OS.GetCmdlineUserArgs().Contains("--attaque"))
        {
            await Images(5); await Charges();
            _m.GetTree().CallDeferred(SceneTree.MethodName.Quit, _echecs == 0 ? 0 : 1);
            return;
        }
        var j = _m.Joueur; var ile = _m.Ile; var s = _m.Survie;
        // 1. Collision et carte de hauteur identiques.
        var espace = _m.GetWorld3D().DirectSpaceState;
        await Images(3);
        var rng = new RandomNumberGenerator { Seed = 3 };
        float pire = 0; int n = 0, manques = 0;
        for (int i = 0; i < 400; i++)
        {
            float x = rng.RandfRange(-150, 150), z = rng.RandfRange(-150, 150), h = ile.HeightAt(x, z);
            using var q = PhysicsRayQueryParameters3D.Create(new Vector3(x, h + 0.5f, z), new Vector3(x, h - 3, z), 1);
            using var r = espace.IntersectRay(q);
            if (r.Count > 0 && (r["collider"].AsGodotObject() as Node)?.Name != "Sol") continue;   // rocher, tronc
            if (r.Count == 0) { manques++; GD.Print($"[essai]   rayon sans impact en ({x:0.00}, {z:0.00}) h={h:0.00}"); continue; }
            float e = Mathf.Abs(r["position"].AsVector3().Y - h);
            if (e < 0.45f) { pire = Mathf.Max(pire, e); n++; }   // au-delà : rocher
        }
        Controle("hauteur = collision", pire < 0.02f && n > 300 && manques < 4, $"écart max {pire:0.000} m sur {n} points");
        Controle("biomes", Biomes.Tous.Take(Biomes.NbBase).All(b => b.Zone == Zone.Prairie || ile.ZoneAt(b.Centre.X, b.Centre.Y) == b.Zone) && ile.ZoneAt(0, 40) == Zone.Prairie && ile.ZoneAt(0, 345) == Zone.Mer, $"{Biomes.NbBase} biomes et la mer");

        // 2. Course sur le plat, à fond.
        j.Place(new Vector3(4, 0, 12), 0); j.Voulu = Vector3.Back; j.Sprint = true;
        float vmax = 0; for (int i = 0; i < 150; i++) { await Images(1); vmax = Mathf.Max(vmax, j.VitesseSol); }
        Controle("vitesse de course", vmax > j.CourseTerre * 0.85f, $"{vmax:0.0} / {j.CourseTerre:0.0} m/s");

        // 3. Saut.
        j.Voulu = Vector3.Zero; j.Place(new Vector3(4, 0, 12), 0); await Images(20);
        float y0 = j.GlobalPosition.Y, ym = y0; j.SautDemande = true;
        for (int i = 0; i < 60; i++) { await Images(1); ym = Mathf.Max(ym, j.GlobalPosition.Y); }
        Controle("saut", Mathf.Abs(ym - y0 - j.Saut) < 0.3f, $"{ym - y0:0.00} m (attendu {j.Saut:0.00})");

        // 4. Grand tour : jamais sous le terrain, pieds au sol, pas de blocage durable.
        if (s != null) s.ProcessMode = Node.ProcessModeEnum.Disabled;
        var tour = new List<Vector3> { new(-30, 0, 0), new(-92, 0, 6), new(-60, 0, -40), new(-10, 0, -78), new(28, 0, -62), new(95, 0, -10), new(100, 0, 40), new(160, 0, 160), new(60, 0, 175), new(10, 0, 215), new(-120, 0, 130), new(-60, 0, 60), new(4, 0, 12), new(-30, 0, -60), new(-140, 0, -130), new(-20, 0, -130), new(130, 0, -140), new(60, 0, -40), new(4, 0, 12) };
        // Une bête lente (poulpe à terre) mettrait une demi-heure à faire ce kilomètre : trois étapes, de l'herbe au marais et retour, lui suffisent.
        if (j.CourseTerre < 2f) { j.Voulu = Vector3.Zero; j.Place(new Vector3(4, 0, 12), 0); await Images(20); tour = new() { new(-28, 0, 2), new(-66, 0, 4), new(-20, 0, -8) }; }
        float sous = 0, ecartPied = 0; int nage = 0, mesures = 0, piedsHauts = 0; bool bloque = false;
        foreach (var but in tour)
        {
            int t = 0, cale = 0; float detour = 0;
            // Une bête lente a droit à son temps : n'est bloquée que celle qui n'arrive jamais.
            int max = (int)(60 * (45 + (but - j.GlobalPosition).Length() / Mathf.Max(0.5f, j.Marche * 0.55f)));
            for (; t < max; t++)
            {
                var d = but - j.GlobalPosition; d.Y = 0;
                if (d.Length() < 3f) break;
                // Pilote simple : s'il cale, il contourne quelques instants.
                cale = j.VitesseSol < 0.25f ? cale + 1 : 0;
                if (detour > 0) detour -= 1; else if (cale > 75) { detour = 70; cale = 0; }
                j.Voulu = detour > 0 ? d.Normalized().Rotated(Vector3.Up, t / 400 % 2 == 0 ? 1.4f : -1.4f) : d.Normalized();
                j.Sprint = false;
                if (t is > 3000 and < 3300 && t % 6 == 0 && OS.GetCmdlineUserArgs().Contains("--trace")) { var cs = Enumerable.Range(0, j.GetSlideCollisionCount()).Select(i => j.GetSlideCollision(i)).Select(c => $"{(c.GetCollider() as Node)?.Name}{c.GetNormal():0.00}"); GD.Print($"[trace] {t} pos {j.GlobalPosition:0.00} v {j.Velocity:0.0} sol {j.VitesseSol:0.0} cap {j.Cap:0.0} voulu {Mathf.Atan2(j.Voulu.X, j.Voulu.Z):0.0} dét {detour} cale {cale} sol={j.IsOnFloor()} mur={j.IsOnWall()} {string.Join(' ', cs)}"); }
                await Images(1);
                var p = j.GlobalPosition;
                sous = Mathf.Max(sous, ile.HeightAt(p.X, p.Z) - p.Y);
                if (j.Nage) nage++;
                else if (j.Bete != null && t % 10 == 0)
                    foreach (var l in j.Bete.Legs)
                    {
                        var q = l.Tip.GlobalPosition; mesures++;
                        float e = ile.HeightAt(q.X, q.Z) - q.Y; ecartPied = Mathf.Max(ecartPied, e);
                        if (e > 0.12f) piedsHauts++;
                    }
            }
            if (t >= max) { bloque = true; GD.Print($"[essai]   bloqué vers {but} à {j.GlobalPosition} pente={ile.NormalAt(j.GlobalPosition.X, j.GlobalPosition.Z)} sol={ile.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.00} cap={j.Cap:0.0} mur={j.IsOnWall()} au sol={j.IsOnFloor()} contact={(j.GetSlideCollisionCount() > 0 ? j.GetSlideCollision(0).GetNormal().ToString() + (j.GetSlideCollision(0).GetCollider() as Node)?.Name : "-")}"); j.Place(but, 0); }
        }
        j.Voulu = Vector3.Zero;
        Controle("tour de l'île sans blocage", !bloque);
        Controle("jamais sous le terrain", sous < 0.4f, $"{sous:0.00} m");
        Controle("a nagé dans le marais", nage > 30, $"{nage / 60f:0} s");
        Controle("pieds hors du sol", mesures == 0 || piedsHauts < mesures * 0.05f, $"{piedsHauts}/{mesures} pieds enfoncés de plus de 12 cm (max {ecartPied:0.00} m)");

        if (s != null)
        {
            // 5. Survie : boire, régime, mort, renaissance.
            s.ProcessMode = Node.ProcessModeEnum.Inherit;
            await Trouve(-0.35f);
            s.Soif = 20; s.Agit = false; await Images(15); string inv = s.Invite; s.Agit = true; await Images(150); s.Agit = false;
            Controle("boire", s.Soif > 35, $"« {inv} » soif {s.Soif:0}");
            foreach (var aliment in new[] { "fruit", "plante_coriace", "proie", "poisson" })
            {
                bool permis = j.Bete?.Stats.Diet.Contains(aliment) ?? false;
                if (aliment is "fruit" or "plante_coriace")
                {
                    var r = _m.Sol.Ressources.Where(q => q.Aliment == aliment && ile.HeightAt(q.Position.X, q.Position.Z) > 0.3f).OrderBy(q => q.Position.Y - ile.HeightAt(q.Position.X, q.Position.Z)).First();
                    float ha = r.Position.Y - ile.HeightAt(r.Position.X, r.Position.Z);
                    j.Place(r.Position, 0); s.Faim = 40; await Images(15); inv = s.Invite;
                    s.Agit = true; await Images(110); s.Agit = false;
                    bool mange = !r.Present, portee = ha <= j.Portee + 0.3f;
                    Controle(aliment, mange == (permis && portee), $"permis={permis} hauteur={ha:0.0} portée={j.Portee:0.0} mangé={mange} « {inv} »");
                }
                else
                {
                    // Abattre d'abord : la bête visée est vive, on s'y reprend plusieurs fois comme un joueur.
                    Animal a = null; int coups = 0;
                    for (; coups < 8 && a == null; coups++)
                    {
                        var g = _m.Faune.Betes.First(b => b.Aliment == aliment && b.Absent <= 0 && b.Carcasse <= 0);
                        s.Endurance = s.EnduranceMax; s.Faim = 40; s.Soif = 60;
                        var dos = new Vector3(Mathf.Sin(g.Cap), 0, Mathf.Cos(g.Cap));
                        j.Place(g.Pos - dos * (0.6f + j.Longueur * 0.5f), g.Cap);
                        await Images(2); s.Attaque(); await Images(50);
                        if (g.Carcasse > 0) a = g;
                    }
                    Controle("attaquer " + aliment, a != null, $"abattue en {coups} coup(s), {j.Bete?.Walker.Attack}");
                    if (a == null) continue;
                    j.Place(a.Pos - new Vector3(0, 0, 0.3f + j.Longueur * 0.4f), 0); s.Faim = 40; s.Endurance = s.EnduranceMax; await Images(15); inv = s.Invite;
                    s.Agit = true; await Images(110); s.Agit = false;
                    Controle(aliment, s.Faim > 45 == permis, $"permis={permis} faim={s.Faim:0} « {inv} »");
                }
            }
            j.Place(new Vector3(4, 0, 12), 0); await Images(5);   // au sec : une bête marine boit par la peau tant qu'elle nage
            s.Soif = 0.01f; await Images(10);
            Controle("mort de soif", s.Mort, s.CauseMort);
            _m.Hud.Emet();
            await Images(5);
            Controle("renaissance", !s.Mort && j.GlobalPosition.DistanceTo(new Vector3(4, j.GlobalPosition.Y, 12)) < 1f);
        }
        GD.Print($"[essai] terminé, {_echecs} échec(s)");
        _m.GetTree().CallDeferred(SceneTree.MethodName.Quit, _echecs == 0 ? 0 : 1);
    }

    /// <summary>Place le joueur sur un haut-fond d'eau douce.</summary>
    async Task Trouve(float h)
    {
        for (int k = 0; k < 4000; k++)
        {
            float x = -98 + (k % 80) - 40, z = 4 + k / 80 - 25;
            if (Mathf.Abs(_m.Ile.HeightAt(x, z) - h) < 0.05f) { _m.Joueur.Place(new Vector3(x, 0, z), 0); break; }
        }
        await Images(5);
    }
}
