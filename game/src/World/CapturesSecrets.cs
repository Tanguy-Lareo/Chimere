using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.World;

/// <summary>Prises de vue des secrets et de la forêt de cristal (« --secrets --shot=… --seul=sec-eclair,verre-calme… »).</summary>
public static class CapturesSecrets
{
    public static async Task Lance(Monde m, Func<string, bool> voulue, Func<int, Task> images, Action<string> enregistre)
    {
        var g = m.Globe; var p = g.P; var j = m.Joueur; var x = m.Secrets; var l = p.Secrets; if (x == null) return; bool hud = m.Hud.Visible;
        void Muet(bool oui) => RenderingServer.RenderLoopEnabled = !oui;
        // « images » rend toujours ses dernières images : pour laisser passer le temps, on attend sans lui.
        async Task Saute(int n) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < n; i++) await m.ToSignal(m.GetTree(), SceneTree.SignalName.ProcessFrame); }
        // La bête en « d », tournée vers « vers » ; la caméra derrière elle, décalée de « lacet ».
        async Task Pose(Vector3 d, Vector3? vers, float lacet, float tangage, float dist, float cap = Mathf.Pi)
        {
            m.Hud.Visible = false; j.Voulu = Vector3.Zero; j.Sprint = false; if (m.Sauvages != null) m.Sauvages.Actives = false; if (m.Survie != null) m.Survie.Insensible = true; g.Rejoint(d, vers); j.Place(Vector3.Zero, cap); m.Cam.Cadre(j, g); m.Cam.Suit = true; m.Cam.Lacet = lacet; m.Cam.Tangage = tangage; m.Cam.Distance = dist; m.Ambiance.Suit(g, Vector3.Zero, 0, true); await images(3);
        }
        // Le temps passe sans rendre : une image logicielle coûte des secondes. L'ambiance, elle, doit suivre.
        async Task Passe(int n, Func<bool> fin = null) { Muet(true); for (int i = 0; i < n && fin?.Invoke() != true; i++) { await Saute(1); m.Ambiance.Suit(g, Vector3.Zero, 1f / 20); } Muet(false); }
        async Task Prend(string nom) { m.Ambiance.Suit(g, j.GlobalPosition, 0, true); await images(4); enregistre(nom); }

        if (voulue("sec-portrait") || voulue("sec-morte") || voulue("sec-morte-tete") || voulue("sec-morte-hisse")) { await Pose(EssaisSecrets.Zone_(p, Zone.Neige, 0, 0.99f), null, 0, 0.1f, 5f); await Passe(90); }
        if (voulue("sec-eclair") || voulue("sec-eclair-pres"))
        {
            m.Dangers.FoudreSurOrdre = true; await Pose(EssaisSecrets.Zone_(p, Zone.Foudre), null, 0f, 0.0f, 6f); int palier = 0;
            for (int i = 0; i < 12 && palier < 4; i++)
            {
                m.Dangers.Eclair(p.Sol(new Plan(g.Ici(j.GlobalPosition), p.Rayon).De(new Vector2(46, -150))), 1f); Muet(true); for (int k = 0; k < 6 && x.Palier == palier; k++) await Saute(1); Muet(false); bool neuf = x.Palier > palier; palier = x.Palier;
                if (neuf && palier == 2 && voulue("sec-eclair")) { await images(2); GD.Print($"[capture] visible {x.Visible_} à {x.Montree:0} m"); enregistre("sec-eclair"); } if (neuf && palier == 4 && voulue("sec-eclair-pres")) { await images(2); GD.Print($"[capture] visible {x.Visible_} à {x.Montree:0} m"); enregistre("sec-eclair-pres"); }
                await Passe(50);
            }
            m.Dangers.FoudreSurOrdre = false;
        }
        if ((voulue("sec-dormeur") || voulue("sec-dormeur-eveil")) && l.Dormeur is { } o)
        {
            if (voulue("sec-dormeur")) { await Pose(l.Vers(o, l.CapDormeur + 1.2f, 24f), o, 0.25f, 0.10f, 8f, 2.2f); await Prend("sec-dormeur"); }
            await Pose(l.Vers(o, l.CapDormeur + 1.35f, 11f), o, 0.5f, 0.30f, 9f); await Passe(1500, () => x.Souffle > 0.98f && x.Gonfle > 0.9f); GD.Print($"[capture] souffle {x.Souffle:0.00}, gonflé {x.Gonfle:0.00}"); if (voulue("sec-dormeur-eveil")) await Prend("sec-dormeur-eveil");
        }
        if ((voulue("sec-fil") || voulue("sec-couture")) && l.Fil is { } f)
        {
            await Pose(l.Vers(f, 0.7f, 5.5f), f, 0.35f, -0.16f, 6.5f); await Passe(20); if (voulue("sec-fil")) await Prend("sec-fil");
            if (voulue("sec-couture")) { await Pose(f, null, 0, 0.1f, 5f); await Passe(500, () => x.Cousue && m.Ambiance.Ombre < 0.05f); float cote = (1 + (p.Param.Graine & 0xffff)) % 2 == 0 ? 1 : -1; await Pose(EssaisSecrets.Zone_(p, Zone.Prairie), null, Mathf.Pi - cote * 1.35f + Mathf.Pi, 0.30f, 2.6f); await Prend("sec-couture"); }
        }
        if (voulue("sec-cortege") || voulue("sec-cortege-pres"))
        {
            for (int e = 0; e < 12 && !x.Passent; e++) { await Pose(EssaisSecrets.Zone_(p, new[] { Zone.Neige, Zone.Desert, Zone.Prairie, Zone.Savane }[e % 4], e / 4, 0.985f), null, 0, 0.02f, 7f); x.Creuse = 0.01f; await Saute(34); Muet(false); }
            await Passe(330); void Vise() { if (x.CentreFile is { } c) { var v = g.VersScene(c) - j.GlobalPosition; m.Cam.Lacet = Mathf.Atan2(v.X, v.Z) + Mathf.Pi; } } Vise(); GD.Print($"[capture] cortège à {x.Proche:0} m"); await images(8); if (voulue("sec-cortege")) await Prend("sec-cortege");
            if (voulue("sec-cortege-pres")) { Muet(true); for (int i = 0; i < 900 && x.Passent && x.Proche > 24f; i++) { var v = g.VersScene(x.CentreFile.Value) - j.GlobalPosition; v.Y = 0; j.Voulu = v.Normalized(); j.Sprint = true; await Saute(1); m.Ambiance.Suit(g, j.GlobalPosition, 1f / 20); } j.Voulu = Vector3.Zero; j.Sprint = false; Vise(); m.Cam.Lacet += 0.25f; m.Cam.Tangage = 0.05f; Muet(false); await images(6); GD.Print($"[capture] cortège à {x.Proche:0} m"); await Prend("sec-cortege-pres"); }
            x.Creuse = 9999;
        }
        if (voulue("sec-morte") || voulue("sec-morte-tete") || voulue("sec-morte-hisse") || voulue("sec-morte-face"))
        {
            await Pose(EssaisSecrets.Zone_(p, Zone.Desert, 0, 0.985f), null, 0, 0.1f, 6f); await Passe(40); m.Survie.Insensible = false; m.Survie.Blesse(99999f, ""); await images(4); m.Hud.Emet(); m.Hud.Visible = false; x.Delai = 0.2f; await images(4); var lieu = x.LieuMort ?? p.Depart; await Pose(l.Vers(lieu, 2.2f, 160f), null, 0, 0.1f, 6f); await Passe(20);
            await Pose(l.Vers(lieu, 2.2f, 80f), lieu, 0, 0.1f, 6f); await Passe(12); if (voulue("sec-morte")) { await Pose(l.Vers(lieu, 2.2f, 27.5f), lieu, 0.14f, 0.02f, 4f); await Passe(4); GD.Print($"[capture] debout {x.Debout}"); await Prend("sec-morte"); }
            await Pose(l.Vers(lieu, 2.2f, 11.2f), lieu, 0.40f, 0.04f, 3.0f); await Passe(90); if (voulue("sec-morte-tete")) await Prend("sec-morte-tete");
            if (voulue("sec-morte-face") && x.Corps is { } mo) { var v = j.GlobalPosition - mo.GlobalPosition; v.Y = 0; v = v.Normalized(); m.Cam.Suit = false; j.Visible = false; m.Cam.GlobalPosition = mo.GlobalPosition + v.Rotated(Vector3.Up, 0.75f) * (j.Longueur * 0.9f + 1.9f) + Vector3.Up * j.Sommet * 0.95f; m.Cam.LookAt(mo.GlobalPosition + Vector3.Up * j.Sommet * 0.62f); await Prend("sec-morte-face"); j.Visible = true; m.Cam.Suit = true; }
            Muet(true); j.Voulu = Vector3.Forward; for (int i = 0; i < 200 && x.Hisse < 0; i++) await Saute(1); j.Voulu = Vector3.Zero; for (int i = 0; i < 200 && x.Hisse < 1.75f && x.Hisse >= 0; i++) { await Saute(1); m.Ambiance.Suit(g, Vector3.Zero, 1f / 20); } m.Cam.Tangage = -0.12f; Muet(false); if (voulue("sec-morte-hisse")) await Prend("sec-morte-hisse");
        }
        if (voulue("sec-portrait") && l.Portrait is { } q) { await Passe(200, () => m.Ambiance.Ombre < 0.02f); await Pose(l.Vers(q, l.CapPortrait + 0.65f, 7.5f), q, 0.55f, -0.04f, 5f); await Passe(10); GD.Print($"[capture] statue {x.Statue}"); await Prend("sec-portrait"); }

        // La forêt : au calme, puis quand elle chante, puis quand elle rompt.
        if (voulue("verre-calme") || voulue("verre-chant") || voulue("verre-rompt") || voulue("verre-eclats"))
        {
            // Un point d'où un grand cristal se dresse à huit ou douze mètres, l'autre derrière lui.
            var ce = EssaisSecrets.Zone_(p, Zone.Cristal); await Pose(ce, null, 0, 0.05f, 7f); var fo = new List<(Vector3 p, Color c, float portee)>(); g.Foyers(g.VersPlanete(j.GlobalPosition), 60f, fo); var pierre = fo.Where(z => z.c.B >= z.c.R).OrderByDescending(z => z.p.Length() - p.Rayon - p.Altitude(z.p.Normalized())).First().p.Normalized();
            Vector3 Autour(float a, float r) => new Plan(pierre, p.Rayon).De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); float mieux = 1e9f, an = 0; for (int i = 0; i < 24; i++) { float a = i * Mathf.Tau / 24, h = Mathf.Abs(p.Altitude(Autour(a, 11f)) - p.Altitude(pierre)) + (1 - p.Aplomb(Autour(a, 11f))) * 10; foreach (var z in fo) if (z.p.Normalized().DistanceTo(Autour(a, 13f)) * p.Rayon < 7f) h += 9; if (h < mieux) { mieux = h; an = a; } }
            m.Dangers.FoudreSurOrdre = true; async Task Verre(string nom, float r, float derriere, float chant, float lacet, float tangage, float dist, int n) { if (!voulue(nom)) return; await Pose(Autour(an, r), pierre, lacet, tangage, dist); m.Dangers.Force(chant, Autour(an + Mathf.Pi, derriere)); m.Dangers.Net(); await images(n); enregistre(nom); }
            await Verre("verre-calme", 20f, 9f, 0.05f, 0.10f, 0.03f, 6f, 5); await Verre("verre-chant", 8.5f, 2.6f, 0.86f, 0.22f, 0.0f, 5f, 5);
            if (voulue("verre-rompt") || voulue("verre-eclats"))
            {
                await Pose(Autour(an, 7.5f), pierre, 0.32f, 0.12f, 7f); m.Dangers.Force(1f, Autour(an + Mathf.Pi, 2.6f)); m.Dangers.Net(); Muet(true); for (int i = 0; i < 60 && !m.Dangers.VaRompre; i++) { m.Dangers.Force(1f, Autour(an + Mathf.Pi, 2.6f)); await Saute(1); } GD.Print($"[capture] va rompre {m.Dangers.VaRompre}"); await Saute(34); Muet(false); if (voulue("verre-rompt")) { await images(5); enregistre("verre-rompt"); }
                int r = m.Dangers.Rompus; Muet(true); for (int i = 0; i < 90 && m.Dangers.Rompus == r; i++) await Saute(1); Muet(false); for (int i = 0; i < 11; i++) await m.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); if (voulue("verre-eclats")) enregistre("verre-eclats");
            }
        }
        m.Hud.Visible = hud;
    }
}
