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

    public async Task Lance()
    {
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
            if (r.Count == 0) { manques++; GD.Print($"[essai]   rayon sans impact en ({x:0.00}, {z:0.00}) h={h:0.00}"); continue; }
            float e = Mathf.Abs(r["position"].AsVector3().Y - h);
            if (e < 0.45f) { pire = Mathf.Max(pire, e); n++; }   // au-delà : rocher
        }
        Controle("hauteur = collision", pire < 0.02f && n > 300 && manques < 4, $"écart max {pire:0.000} m sur {n} points");
        Controle("quatre zones", new[] { ile.ZoneAt(0, 40), ile.ZoneAt(-98, 4), ile.ZoneAt(104, 2), ile.ZoneAt(-4, -112), ile.ZoneAt(0, 300) }.Distinct().Count() == 5);

        // 2. Course sur le plat, à fond.
        j.Place(new Vector3(4, 0, 12), 0); j.Voulu = Vector3.Back; j.Sprint = true;
        float vmax = 0; for (int i = 0; i < 150; i++) { await Images(1); vmax = Mathf.Max(vmax, j.VitesseSol); }
        Controle("vitesse de course", vmax > j.Course * 0.85f, $"{vmax:0.0} / {j.Course:0.0} m/s");

        // 3. Saut.
        j.Voulu = Vector3.Zero; j.Place(new Vector3(4, 0, 12), 0); await Images(20);
        float y0 = j.GlobalPosition.Y, ym = y0; j.SautDemande = true;
        for (int i = 0; i < 60; i++) { await Images(1); ym = Mathf.Max(ym, j.GlobalPosition.Y); }
        Controle("saut", Mathf.Abs(ym - y0 - j.Saut) < 0.3f, $"{ym - y0:0.00} m (attendu {j.Saut:0.00})");

        // 4. Grand tour : jamais sous le terrain, pieds au sol, pas de blocage durable.
        if (s != null) s.ProcessMode = Node.ProcessModeEnum.Disabled;
        var tour = new List<Vector3> { new(-30, 0, 0), new(-92, 0, 6), new(-60, 0, -40), new(-10, 0, -78), new(28, 0, -62), new(95, 0, -10), new(100, 0, 40), new(20, 0, 60), new(4, 0, 12) };
        float sous = 0, ecartPied = 0; int nage = 0, mesures = 0, piedsHauts = 0; bool bloque = false;
        foreach (var but in tour)
        {
            int t = 0, cale = 0; float detour = 0;
            for (; t < 60 * 110; t++)
            {
                var d = but - j.GlobalPosition; d.Y = 0;
                if (d.Length() < 3f) break;
                // Pilote simple : s'il cale, il contourne quelques instants.
                cale = j.VitesseSol < 0.25f ? cale + 1 : 0;
                if (detour > 0) detour -= 1; else if (cale > 75) { detour = 70; cale = 0; }
                j.Voulu = detour > 0 ? d.Normalized().Rotated(Vector3.Up, t / 400 % 2 == 0 ? 1.4f : -1.4f) : d.Normalized();
                j.Sprint = false;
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
            if (t >= 60 * 110) { bloque = true; GD.Print($"[essai]   bloqué vers {but} à {j.GlobalPosition} pente={ile.NormalAt(j.GlobalPosition.X, j.GlobalPosition.Z)} sol={ile.HeightAt(j.GlobalPosition.X, j.GlobalPosition.Z):0.00} cap={j.Cap:0.0} mur={j.IsOnWall()} au sol={j.IsOnFloor()} contact={(j.GetSlideCollisionCount() > 0 ? j.GetSlideCollision(0).GetNormal().ToString() + (j.GetSlideCollision(0).GetCollider() as Node)?.Name : "-")}"); j.Place(but, 0); }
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
                    var r = _m.Decor.Ressources.Where(q => q.Aliment == aliment && ile.HeightAt(q.Position.X, q.Position.Z) > 0.3f).OrderBy(q => q.Position.Y - ile.HeightAt(q.Position.X, q.Position.Z)).First();
                    float ha = r.Position.Y - ile.HeightAt(r.Position.X, r.Position.Z);
                    j.Place(r.Position, 0); s.Faim = 40; await Images(15); inv = s.Invite;
                    s.Agit = true; await Images(110); s.Agit = false;
                    bool mange = !r.Noeud.Visible, portee = ha <= j.Portee + 0.3f;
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
