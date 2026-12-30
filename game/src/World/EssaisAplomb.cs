using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>Bêtes immobiles sur le vrai terrain : chaque pied porteur touche le sol, où qu'on l'ait posée et d'où qu'elle vienne (« --volet=aplomb »).</summary>
public static class EssaisAplomb
{
    const float Tolere = 0.06f;   // m, jusqu’à un mètre de patte ; au-delà, part de la patte
    static readonly string[] Chimeres =
    {
        "dromadaire+tete:crocodile+avant:poney+arriere:poney+queue:crocodile", "loup+tete:corbeau", "lion+avant:gorille", "aigle+queue:crocodile", "requin+avant:loup+arriere:loup",
        "ours+arriere:casoar", "gorille+dos:roussette", "varan+avant:toucan", "crocodile+avant:cerf+arriere:cerf", "homard+tete:loup", "poney+pied_avant:homard+pied_arriere:homard", "cerf+avant:gorille@1.6",
    };

    /// <summary>Sol sous un point, lu sans passer par la marche : relief, rochers et souches.</summary>
    static float Sol(Monde m, Vector3 p)
    {
        float h = m.Globe.HeightAt(p.X, p.Z, p.Y + 0.6f);
        using var r = Rayon.Lance(m.GetWorld3D().DirectSpaceState, p + Vector3.Up * 0.6f, new Vector3(p.X, Mathf.Min(h, p.Y) - 0.05f, p.Z));
        return r.Count > 0 ? Mathf.Max(h, r["position"].AsVector3().Y) : h;
    }

    /// <summary>Le pire écart au sol des pieds (m, rapporté à la patte), et ce qu'il faut pour le comprendre.</summary>
    static (float pire, string detail) Mesure(Monde m, Joueur j)
    {
        float pire = 0; string d = "";
        foreach (var (leg, pas, but) in j.Bete.Walker.Feet)
        {
            var t = leg.Tip.GlobalPosition; float e = t.Y - Sol(m, t), n = Mathf.Abs(e) / Mathf.Max(1f, leg.Length); if (n > Mathf.Abs(pire)) pire = Mathf.Sign(e) * n;
            d += $" {(leg.Mediane ? "m" : leg.Front ? "a" : "r")}{(leg.Left ? "g" : "d")}{(pas ? "^" : "")} {e * 100:0} (visé {(but.Y - Sol(m, but)) * 100:0})";
        }
        return (pire, d + $" cm, tronc {Mathf.RadToDeg(j.Bete.BodyPivot.Rotation.X):0}°, repos {Mathf.RadToDeg(j.Bete.Walker.PosturePitch):0}°");
    }

    /// <summary>« --vues=dossier », avec affichage : ce que l'on vient de mesurer.</summary>
    static async Task Photo(Monde m, string nom, Func<int, Task> images)
    {
        if (DisplayServer.GetName() == "headless" || OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vues="))?[7..] is not { } ou) return;
        RenderingServer.RenderLoopEnabled = true; await images(5); DirAccess.MakeDirRecursiveAbsolute(ou); m.GetViewport().GetTexture().GetImage().SavePng($"{ou}/{nom}.png"); RenderingServer.RenderLoopEnabled = false;
    }

    public static async Task Lance(Monde m, Action<string, bool, string> controle, Func<int, Task> images)
    {
        var g = m.Globe; var p = g.P; string seul = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--seul="))?[7..]; bool V(string n) => seul == null || seul.Split(',').Contains(n);
        RenderingServer.RenderLoopEnabled = false;   // seules les images gardées sont dessinées (demande --fixed-fps)
        var terres = Biomes.Terres.Where(z => p.Regions.Any(r => r.Zone == z)).ToArray();
        // 1. La bête du joueur change d'endroit d'un coup, comme à la renaissance : elle se retrouve d'aplomb, vite et pour de bon.
        if (V("sauts")) foreach (var z in terres)
        {
            var j = m.Joueur; j.Voulu = Vector3.Zero; g.Rejoint(EssaisSecrets.Zone_(p, z, 0, 0.97f)); j.Place(Vector3.Zero, 0.6f); m.Hud.Visible = false; m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = -0.55f; m.Cam.Tangage = 0.05f; m.Cam.Distance = 6f; m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(16); var tot = Mesure(m, j); bool chasse = new Vector2(j.GlobalPosition.X, j.GlobalPosition.Z).Length() > 0.04f;   // posée contre un arbre, elle en est écartée et se replace à pas comptés
            await images(120); var (e, d) = Mesure(m, j); await Photo(m, z.ToString().ToLowerInvariant(), images);
            controle($"d’aplomb après un saut, {z}", Mathf.Abs(e) < Tolere && (chasse || Mathf.Abs(tot.pire) < Tolere), $"après 16 images {tot.pire * 100:0} %{(chasse ? " (écartée d’un obstacle)" : "")}, après 2 s {e * 100:0} % de la patte :{d}{(Mathf.Abs(tot.pire) < Tolere || chasse ? "" : $" ; d'abord{tot.detail}, écartée de {new Vector2(j.GlobalPosition.X, j.GlobalPosition.Z).Length():0.00} m")}");
        }
        // 2. Tous les corps (ou « --betes=loup,ours »), posés un à un sur le même terrain.
        if (!V("corps")) return; string betes = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--betes="))?[8..];
        var noms = PartRegistry.All.Where(d => d.AcceptedAnchors.FirstOrDefault() == Slots.Corps).Select(d => d.Animal).Distinct().OrderBy(n => n).Concat(Chimeres).Where(n => betes == null || betes.Split(',').Contains(n)).ToList(); int bons = 0, vus = 0; m.Joueur.ProcessMode = Node.ProcessModeEnum.Disabled; m.Joueur.CollisionLayer = 0;
        var lieux = terres.Select(z => (z, d: EssaisSecrets.Zone_(p, z, 0, 0.93f))).ToArray();
        foreach (var nom in noms)
        {
            var bp = Exemples.Get(nom); if (bp == null || !bp.IsPlayable) { controle($"{nom}", false, "pas jouable"); continue; }
            var j = new Joueur(); m.AddChild(j); j.Prepare(bp, m.Sol); if (j.Bete == null || j.Aquatique || !j.Bete.Walker.Feet.Any()) { j.QueueFree(); continue; }
            var rates = new List<string>();
            for (int i = 0; i < (betes != null ? lieux.Length : 4); i++)
            {
                var (z, dir) = lieux[betes != null ? i : (vus * 3 + i * 2 + i / 2) % lieux.Length]; g.Rejoint(dir); j.Place(new Vector3(1.7f * i, 0, -1.3f * i), 0.6f + 1.9f * i); await images(130); if (j.Nage) continue;
                // Une seconde et demie de plus : elle ne doit plus bouger un pied. Celle qui piétine sans fin ne sait pas où se poser.
                int pas = 0; var leve = j.Bete.Walker.Feet.Select(f => f.stepping).ToArray(); for (int k = 0; k < 90; k++) { await images(1); int n = 0; foreach (var f in j.Bete.Walker.Feet) { if (f.stepping && !leve[n]) pas++; leve[n++] = f.stepping; } }
                var (e, d) = Mesure(m, j); if (Mathf.Abs(e) >= Tolere || pas > 1) rates.Add($"{z} {e * 100:0} %, {pas} pas sur place :{d}");
            }
            vus++; if (rates.Count == 0) bons++; controle($"d’aplomb, {nom}", rates.Count == 0, string.Join(" ; ", rates)); j.QueueFree(); await images(1);
        }
        GD.Print($"[essai]       {bons} corps d’aplomb sur {vus}"); m.Joueur.ProcessMode = Node.ProcessModeEnum.Inherit; m.Joueur.CollisionLayer = 2;
    }
}
