using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>La vie sur la planète : manger, boire, se battre, menacer, s'allier, découvrir, évoluer au nid, mourir, renaître, quitter, reprendre.</summary>
public partial class Testeur
{
    Monde M => GetTree().CurrentScene as Monde;
    static float Plat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
    Vector3 Moi => M.Joueur.GlobalPosition;
    /// <summary>Chemin fait depuis un point de la planète (la scène se recentre sans cesse sous la bête).</summary>
    float Depuis(Vector3 dir) => M.Globe.Ici(Moi).AngleTo(dir) * M.Globe.P.Rayon;
    Vector3 Ici => M.Globe.Ici(Moi);
    bool Mort => M?.Survie?.Mort == true;

    async Task Arrive()
    {
        Exige("la planète s'ouvre", await AttendVrai(() => M?.Survie != null && M.Cam != null && M.Aventure != null, 180)); await Temps(2.5f);
    }

    // ---------------------------------------------------------------- se déplacer

    /// <summary>Tourne le regard vers un point, à la souris ; rend l'écart restant (radians).</summary>
    float Oriente(Vector3 but, float vif = 0.22f, float? tangage = null)
    {
        var d = but - Moi; var c = M.Cam; float a = Mathf.AngleDifference(c.Lacet, Mathf.Atan2(-d.X, -d.Z)), h = Mathf.Clamp(tangage ?? 0.16f, -0.9f, 1f) - c.Tangage;
        if (Mathf.Abs(a) > 0.01f || Mathf.Abs(h) > 0.02f) Tourne(new Vector2(-a * vif / 0.0026f, h * vif / 0.0022f)); return Mathf.Abs(a);
    }

    /// <summary>
    /// Va vers un but qui peut bouger. Nage, plonge ou vole selon la bête. Vrai s'il est atteint ; faux si le temps manque, si
    /// la bête meurt, ou si « fini » le dit avant.
    /// </summary>
    async Task<bool> Va(Func<Vector3?> but, float arret, float max, bool vite = false, Func<bool> fini = null, bool defend = true, bool respire = true, bool doux = false)
    {
        var j = M.Joueur; var temoin = Ici; int cale = 0, rives = 0; bool ok = false; float tSaut = 0; int menaces = 0;
        for (int k = 0; k < max * Ips; k++)
        {
            if (Mort || M == null) break; if (k % 15 == 0 && !j.EnVol && (_pas.Count == 0 || Depuis(_pas[^1]) > 2f)) { _pas.Add(Ici); if (_pas.Count > 300) _pas.RemoveRange(0, 100); } if (fini?.Invoke() == true) break; if (but() is not { } p) break; float d = Plat(p, Moi), dh = p.Y - Moi.Y; bool sousEau = j.Aquatique && j.Nage;
            if (respire && j.Nage && !j.Aquatique && (M.Survie.Endurance < M.Survie.EnduranceMax * 0.6f || M.Survie.SEpuise) && !_versRive && (M.Survie.SEpuise && M.Survie.Rive is { } pres ? pres.p : Rive(p)) is { } rive)
            {
                // Comme le dit le conseil : au plus court vers la terre, et l'on se repose.
                Suit($"  à la nage, {M.Survie.Endurance:0} d'endurance, rive à {Plat(rive, Moi):0} m");
                _versRive = true; var bord = M.Globe.VersPlanete(rive); await Va(() => M.Globe.VersScene(bord), 0.8f, 20, false, () => !M.Joueur.Nage && M.Joueur.ProfondeurEau < 0.02f, false); await Temps(0.6f); _versRive = false; await Attend(() => Mort || M.Joueur.Nage || M.Survie.Endurance > M.Survie.EnduranceMax * 0.95f, 15); if (++rives > 2) break; continue;   // le but est de l'autre côté de l'eau : on renonce
            }
            if (respire && !_soin && k % 30 == 0 && !j.Nage)
            {
                // Soif ou faim : on s'en occupe en chemin, avant le rouge.
                _soin = true; if (M.Survie.Invite.Contains("boire") && M.Survie.Soif < M.Survie.SoifMax * 0.8f) { Place(Key.W, false); Place(Key.Shift, false); await Gorgee(); }   // l'eau est là : on n'attend pas d'avoir soif
                if (Assoiffee) { if (_voyage != null && !EauDuConseil) _arrets++; await Boit(); } if (!Mort && (Creuse(0.3f) || HerbeDuConseil)) { if (_voyage != null && !HerbeDuConseil) _arrets++; await Mange(60); } _soin = false; if (Mort) break;
            }
            if (respire && M.Survie.Souffle < M.Survie.SouffleMax * 0.4f && !j.Bete.Branchies && j.Plonge) { await Respire(); continue; }
            if (d < arret && (sousEau ? Mathf.Abs(dh) < Mathf.Max(1.5f, arret) : !_vol || !j.EnVol || Mathf.Abs(dh) < Mathf.Max(2.5f, arret))) { ok = true; break; }
            var vise = Evite(Contourne(p, d)); float ecart = Oriente(vise, 0.22f, sousEau ? Mathf.Atan2(-dh, Mathf.Max(d, 1f)) + 0.14f : 0.18f); Place(Key.W, ecart < 1.2f || k > 20 && d > 6);
            Place(Key.Shift, vite && (_vol && j.EnVol ? M.Survie.Endurance > 60 : Court(d)));
            // Une volante ne part pas fatiguée : elle souffle au sol avant de s'envoler, sauf si on l'attaque.
            if (_vol && respire && !j.EnVol && !j.Nage && d > 25 && M.Survie.Endurance < M.Survie.EnduranceMax * 0.6f && !M.Sauvages.Betes.Any(s => s.Joueur && s.Etat is Etat.Attaque)) { Place(Key.W, false); await Attend(() => Mort || M.Survie.Endurance > M.Survie.EnduranceMax * 0.95f, 12); if (Mort) break; }
            if (doux && !sousEau && !_vol) Place(Key.Ctrl, d < 26);
            if (sousEau) { Place(Key.Ctrl, dh < -1.2f); Place(Key.Space, dh > 1.2f); }
            else if (_vol && (d > 25 || dh > j.Portee && !j.EnVol)) { Place(Key.Ctrl, false); if (!j.EnVol) { if (_i % 12 == 0) Place(Key.Space, true); if (_i % 12 == 4) Place(Key.Space, false); } else Place(Key.Space, j.Altitude < 14 && M.Survie.Endurance > 15); }
            else if (_vol && j.EnVol) { Place(Key.Space, dh > 0.8f && M.Survie.Endurance > 15); Place(Key.Ctrl, dh < -0.6f && d < 14); }
            // Bloquée : un saut, puis un détour.
            if (k % 45 == 44) { if (Depuis(temoin) < 1.2f && !j.EnVol) { cale++; Suit($"    calée {cale} : {Obstacle(vise)}"); if (sousEau) { Place(Key.Ctrl, false); Place(Key.Space, true); await Temps(0.9f); Place(Key.Space, false); } else { Place(Key.Space, true); await Images(4); Place(Key.Space, false); } if (cale % 3 == 0) await Detour(cale / 3); } temoin = Ici; }
            if (_versRive && _i % 30 == 0) { var u = j.Avant; float S0(float x) => M.Sol.HeightAt(Moi.X + u.X * x, Moi.Z + u.Z * x); Suit($"    berge : d {d:0.0}, y {Moi.Y:0.00}, sol {S0(0):0.00} {S0(1):0.00} {S0(2):0.00} {S0(3):0.00} {S0(4):0.00}, eau {M.Sol.Eau(Moi.X, Moi.Z):0.00}, nage {j.Nage}, sol {j.IsOnFloor()}, mur {j.IsOnWall()}, v {j.VitesseSol:0.0}, vy {j.Velocity.Y:0.0}, écart {ecart:0.0}, endu {M.Survie.Endurance:0}"); }
            if (defend && M.Sauvages != null && _i % 10 == 0) await SeDefend(() => menaces++); tSaut += 1 / Ips; await Images(1);
        }
        _calee = cale; foreach (var t in new[] { Key.W, Key.Shift, Key.Space, Key.Ctrl }) Place(t, false); if (M != null && but() is { } z) Suit($"  trajet {(ok ? "fait" : "raté")} : reste {Plat(z, Moi):0.0} m ({z.Y - Moi.Y:0.0} de haut), vol {M.Joueur.EnVol}, nage {M.Joueur.Nage}, plonge {M.Joueur.Plonge}, vie {M.Survie.Vie:0}, endurance {M.Survie.Endurance:0}, calée {cale}, menaces {menaces}, « {M.Aventure.Guide.Conseil} »"); return ok;
    }
    /// <summary>Fois où le dernier trajet l'a vue rester sur place.</summary>
    int _calee;
    readonly Acces.Oeil _oeil = new();
    /// <summary>Un rocher, un tronc ou une marche en travers : on passe à côté, comme le ferait n'importe quel joueur.</summary>
    Vector3 Evite(Vector3 p) => M.Joueur.EnVol || M.Joueur.Nage || M.Joueur.Aquatique ? p : _oeil.Regarde(M, p, Seconde);

    /// <summary>Terre, mer ou pente raide en travers de la route : on longe la côte du même côté jusqu'à ce que le passage s'ouvre, au lieu de s'échouer ou de nager.</summary>
    Vector3 Contourne(Vector3 p, float d)
    {
        if (_vol || _versRive || d < 8 || _guidee && d < 25) { _devie = 0; return p; }   // sur un chemin choisi, un bras d'eau se passe : le longer sans fin menait à la soif
        var v = p - Moi; float cap = Mathf.Atan2(v.X, v.Z); if (_i % 10 != 0) return _devie == 0 ? p : Moi + new Vector3(Mathf.Sin(cap + _devie), 0, Mathf.Cos(cap + _devie)) * 20;
        bool eau = M.Joueur.Aquatique; bool Libre(float a)
        {
            float avant = Moi.Y;
            for (float s = 2; s <= Mathf.Min(d - 4, 40); s += 2)
            {
                float x = Moi.X + Mathf.Sin(a) * s, z = Moi.Z + Mathf.Cos(a) * s, h = M.Sol.HeightAt(x, z), fond = M.Sol.Eau(x, z) - h;
                if (eau ? fond < 1.6f : fond > 0.8f && s > 6) return false;
                // Une pente trop raide pour les pattes se voit de loin : on cherche où elle s'adoucit.
                if (!eau && s <= 20 && h - avant > 1.75f) return false; avant = h;
            }
            return true;
        }
        if (Libre(cap)) { if (_devie == 0 || Seconde - _tDevie > 5f) { _devie = 0; return p; } } else _tDevie = Seconde;
        if (_devie != 0 && Seconde - _tDevie > 0) return Moi + new Vector3(Mathf.Sin(cap + _devie), 0, Mathf.Cos(cap + _devie)) * 20;
        float cote = _devie != 0 ? Mathf.Sign(_devie) : 0; _devie = 0;
        for (int k = 1; k <= 8 && _devie == 0; k++) foreach (float c in cote != 0 ? new[] { cote } : new[] { 1f, -1f }) if (Libre(cap + c * k * 0.3f)) { _devie = c * k * 0.3f; break; }
        return _devie == 0 ? p : Moi + new Vector3(Mathf.Sin(cap + _devie), 0, Mathf.Cos(cap + _devie)) * 20;
    }
    float _devie, _tDevie; bool _guidee;
    bool _doux => !_vol && !M.Joueur.Aquatique; bool _vol, _versRive, _soin;

    /// <summary>Une tortue ou une orque remonte prendre de l'air quand la jauge le dit.</summary>
    async Task Respire()
    {
        foreach (var t in new[] { Key.Shift, Key.Ctrl }) Place(t, false); Oriente(Moi + M.Joueur.Avant * 10, 0.3f, -0.4f); Place(Key.W, true); Place(Key.Space, true);
        await Attend(() => Mort || M.Survie.Souffle > M.Survie.SouffleMax * 0.95f, 40); Place(Key.Space, false); Place(Key.W, false);
    }

    /// <summary>Un pas en arrière, puis on longe l'obstacle, d'un côté puis de l'autre, de plus en plus loin.</summary>
    async Task Detour(int fois) { var cote = fois % 2 == 0 ? Key.A : Key.D; Place(Key.W, false); Place(Key.S, true); Place(cote, true); await Temps(0.9f); Place(Key.S, false); await Temps(Mathf.Min(0.6f * fois, 4f)); Place(Key.W, true); await Temps(1.1f + Mathf.Min(0.4f * fois, 2f)); Place(cote, false); }

    /// <summary>Ce qui arrête la bête devant elle : la pente sur cinq mètres, et ce que touche un rayon à mi-corps.</summary>
    string Obstacle(Vector3 vers)
    {
        var d = (vers - Moi) with { Y = 0 }; d = d.Normalized(); var e = M.GetViewport().World3D.DirectSpaceState; var de = Moi + Vector3.Up * M.Joueur.HauteurCorps * 0.7f; string pente = string.Join(" ", Enumerable.Range(1, 5).Select(i => { var x = Moi + d * i; return $"{M.Sol.HeightAt(x.X, x.Z) - Moi.Y:0.0}"; }));
        var r = e.IntersectRay(PhysicsRayQueryParameters3D.Create(de, de + d * 4, 1, new Godot.Collections.Array<Rid> { M.Joueur.GetRid() })); string quoi = "rien"; if (r.Count > 0) { var n = r["collider"].AsGodotObject() as Node; quoi = $"{n?.GetParent()?.Name}/{n?.Name} à {r["position"].AsVector3().DistanceTo(de):0.0} m, normale {r["normal"].AsVector3().Y:0.0} vers le haut"; }
        return $"sol devant {pente} ; {quoi} ; au sol {M.Joueur.IsOnFloor()}, eau {M.Joueur.ProfondeurEau:0.0}";
    }

    /// <summary>Réflexe : une bête attaque, on la menace, puis on mord si elle insiste.</summary>
    async Task SeDefend(Action compte)
    {
        var a = M.Sauvages.Betes.Where(s => s.Vivante && s.Joueur && s.Etat is Etat.Attaque && s.Pos.DistanceTo(Moi) < 7).OrderBy(s => s.Pos.DistanceTo(Moi)).FirstOrDefault(); if (a == null) return; Repere("première attaque subie");
        if (_souple && !_fuit && M.Survie.Vie < M.Survie.VieMax * 0.45f && M.Survie.Endurance > 15) { await Fuit(); return; }
        if (Seconde - _tMenace > 6 && M.Survie.Endurance > 20) { _tMenace = Seconde; compte(); await Tape(Key.X); return; }
        if (a.Pos.DistanceTo(Moi) - a.Rayon < 2.5f) { Oriente(a.Pos, 0.6f); await Clic(); }
    }
    float _tMenace = -99; bool _fuit;

    /// <summary>Mal en point, on ne discute plus : on file à l'opposé de ce qui mord, quelques secondes, comme n'importe quel joueur.</summary>
    async Task Fuit()
    {
        _fuit = true; float v0 = M.Survie.Vie, t0 = Seconde; Sauvage Pire() => M.Sauvages.Betes.Where(s => s.Vivante && s.Joueur && s.Etat is Etat.Attaque && s.Pos.DistanceTo(Moi) < 25).OrderBy(s => s.Pos.DistanceTo(Moi)).FirstOrDefault();
        while (!Mort && Seconde - t0 < 10 && M.Survie.Endurance > 5 && Pire() is { } s) { var d = Moi - s.Pos; d.Y = 0; var but = M.Globe.VersPlanete(Moi + d.Normalized() * 14f); await Va(() => M.Globe.VersScene(but), 2f, 2.5f, true, null, false, false); }
        Suit($"  fuite de {Seconde - t0:0} s, vie {v0:0} puis {M.Survie.Vie:0}"); _fuit = false;
    }

    /// <summary>Attendre sur place, mais les yeux ouverts : si l'on est attaquée, on réagit.</summary>
    async Task Veille(float s) { float t0 = Seconde; while (!Mort && Seconde - t0 < s) { await SeDefend(() => { }); await Temps(0.3f); } }

    // ---------------------------------------------------------------- besoins

    bool Mangeable(string aliment) => M.Joueur.Bete.Stats.Diet.Contains(aliment);
    static string Regime(IEnumerable<string> d) => string.Join(", ", d);

    /// <summary>Trouve à manger comme le ferait un joueur : fruit ou plante d'abord, sinon petite proie, sinon l'herbe.</summary>
    async Task<bool> Mange(float max = 150)
    {
        float t0 = Seconde; int repas = M.Aventure.L.F.Repas, courses = 0, soifs = 0; bool loin = false;
        while (Seconde - t0 < max && !Mort)
        {
            // De l'herbe sous les pattes : on broute sur place, sans courir après un fruit.
            if (Mangeable("herbe") && M.Survie.Invite.Contains("brouter")) { float f1 = M.Survie.Faim; Relache(); Lettre(Key.E, true); await Attend(() => Mort || M.Survie.Faim > M.Survie.FaimMax * 0.92f, 14); Lettre(Key.E, false); await Images(2); if (M.Survie.Faim > f1 + 8) return true; }
            float allonge = 0.6f + M.Joueur.Longueur * 0.5f; var m = M;
            var fixe = m.Sol.Ressources.Where(r => r.Present && Mangeable(r.Aliment) && (_vol || r.Position.Y - Mathf.Max(m.Sol.HeightAt(r.Position.X, r.Position.Z), m.Sol.Eau(r.Position.X, r.Position.Z)) < m.Joueur.Portee) && !_boudes.Contains(r)).OrderBy(r => Plat(r.Position, Moi)).FirstOrDefault();
            var bete = m.Faune.Betes.Where(a => a.Absent <= 0 && Mangeable(a.Aliment) && (_vol || m.Joueur.Aquatique || a.Pos.Y - Moi.Y < m.Joueur.Portee + 0.6f) && (m.Joueur.Aquatique || m.Sol.Eau(a.Pos.X, a.Pos.Z) - m.Sol.HeightAt(a.Pos.X, a.Pos.Z) < 0.5f)).OrderBy(a => Plat(a.Pos, Moi) + (_boudees.Contains(a) ? 60 : 0) + (Coupee(a.Pos) ? 40 : 0)).FirstOrDefault(); var carcasse = Mangeable("proie") ? m.Sauvages.Betes.Where(s => !s.Vivante && s.Viande > 0).OrderBy(s => Plat(s.Pos, Moi)).FirstOrDefault() : null;
            float df = fixe == null ? 1e9f : Plat(fixe.Position, Moi), db = bete == null || courses > 3 && fixe != null ? 1e9f : Plat(bete.Pos, Moi) * (1.3f + courses * 2), dc = carcasse == null ? 1e9f : Plat(carcasse.Pos, Moi) * 0.8f;
            if (Mathf.Min(df, Mathf.Min(db, dc)) > 160 && M.Pistes?.Vivres is { } pays) { Dit($"rien à manger ici ; mon flair mène à {pays.Long:0} m"); loin = true; await Suis(pays.Pts, () => Alteree || M.Survie.Invite.Contains("brouter") || M.Pistes.Repas(Ici) != null); if (Mort) return false; if (Alteree && soifs++ < 2) { Suit("  la soif presse plus que la faim : je bois d'abord"); await Boit(); if (Mort) return false; } t0 = Seconde; if (Plat(M.Globe.VersScene(pays.But * M.Globe.P.Rayon), Moi) < 12) await Va(() => Moi + M.Joueur.Avant * 30, 1, 5, false, () => M.Survie.Invite.Contains("brouter")); continue; }
            if (Mathf.Min(df, Mathf.Min(db, dc)) > 400)
            {
                if (!Mangeable("herbe")) { Dit("rien à manger en vue, je marche"); await Va(() => Moi + M.Joueur.Avant * 30, 1, 8, true); continue; }
                if (!M.Survie.Invite.Contains("brouter") && Herbage() is { } pre) { Dit($"rien à brouter ici, l'herbe est à {pre.AngleTo(Ici) * M.Globe.P.Rayon:0} m"); if (Route(pre) is { } che) await Suis(che, () => M.Survie.Invite.Contains("brouter")); else await Va(() => M.Globe.VersScene(pre * M.Globe.P.Rayon), 3, 60, true, () => M.Survie.Invite.Contains("brouter")); if (Mort) return false; }
                if (!M.Survie.Invite.Contains("brouter")) { await Va(() => Moi + M.Joueur.Avant * 30, 1, 4, false, () => M.Survie.Invite.Contains("brouter")); if (M.Survie.Faim > M.Survie.FaimMax * 0.9f) return true; }
                float f0 = M.Survie.Faim; Lettre(Key.E, true); await Temps(4); Lettre(Key.E, false); await Images(2); if (M.Survie.Faim > f0) return true; continue;
            }
            if (dc <= df && dc <= db) { if (!await Va(() => carcasse.Viande > 0 ? carcasse.Pos : null, allonge + carcasse.Rayon * 0.7f, 40, true)) continue; Lettre(Key.E, true); await Attend(() => M.Aventure.L.F.Repas > repas || Mort, 5); if (!Mort) Suit($"  carcasse de {carcasse.E.Nom} : {carcasse.Viande} bouchée(s), « {M.Survie.Invite} », je {(M.Joueur.Retenu ? "mange" : "ne mange pas")}, vitesse {M.Joueur.VitesseSol:0.0}, repas {M.Aventure.L.F.Repas - repas}, {Plat(carcasse.Pos, Moi):0.0} m"); Lettre(Key.E, false); await Images(2); }
            else if (df <= db)
            {
                if (!await Va(() => fixe.Present ? fixe.Position : null, allonge, 60, df > 30, () => M.Survie.Invite.StartsWith("E   manger")) && !M.Survie.Invite.StartsWith("E   manger")) { _boudes.Add(fixe); continue; }
                Lettre(Key.E, true); if (!await Attend(() => M.Aventure.L.F.Repas > repas || Mort, 4)) _boudes.Add(fixe); Lettre(Key.E, false); await Images(2);
            }
            else
            {
                // Chasser : approcher, courir, mordre à portée d'élan, puis manger.
                courses++; if (_vol && !_boudees.Contains(bete) && M.Survie.Endurance > M.Survie.EnduranceMax * 0.45f) { if (!await Piqué(bete) && courses % 2 == 0) _boudees.Add(bete); } else await Va(() => bete.Absent <= 0 ? bete.Pos : null, M.Survie.Elan * 0.85f, 14, true, () => bete.Carcasse > 0); if (!_vol && bete.Carcasse <= 0 && Plat(bete.Pos, Moi) > 6) _boudees.Add(bete); if (!Mort && bete.Absent <= 0) { var q = bete.Pos; string prof = string.Join(" ", Enumerable.Range(0, 6).Select(i => { var x = Moi.Lerp(q, i / 5f); return $"{M.Sol.HeightAt(x.X, x.Z) - Moi.Y:0.0}"; })); Suit($"  proie ({bete.Aliment}, en l'air {bete.Noeud.Position.Y - M.Sol.HeightAt(q.X, q.Z):0.0}) à {Plat(q, Moi):0.0} m, {q.Y - Moi.Y:0.0} plus haut ; sol de moi à elle {prof} ; vitesses {M.Joueur.VitesseSol:0.0} et {bete.Vitesse:0.0}, peur {bete.Peur:0.0}, essoufflée {bete.Souffle:0.0}"); }
                if (bete.Absent <= 0 && bete.Carcasse <= 0) { Oriente(bete.Pos, 0.8f); Place(Key.W, true); Place(Key.Shift, M.Survie.Endurance > 25); await Clic(); await Temps(0.5f); Place(Key.W, false); Place(Key.Shift, false); await Temps(0.3f); }   // on mord dans l'élan, sans s'arrêter
                if (bete.Carcasse > 0) { await Va(() => bete.Pos, allonge, 8); Lettre(Key.E, true); await Attend(() => M.Aventure.L.F.Repas > repas || Mort, 4); Lettre(Key.E, false); await Images(2); }
            }
            if (M.Aventure.L.F.Repas > repas) { Repere("premier repas sur la planète"); if (!loin || M.Survie.Faim > M.Survie.FaimMax * 0.8f) return true; repas = M.Aventure.L.F.Repas; courses = 0; }   // venue de loin, on ne repart pas après une bouchée
        }
        return false;
    }
    /// <summary>Un ressaut sépare de la proie : elle est à quinze mètres, mais au pied ou en haut d'une marche. Personne ne court après celle-là quand il y en a une autre.</summary>
    bool Coupee(Vector3 p)
    {
        if (_vol || M.Joueur.Aquatique) return false; float d = Plat(p, Moi), h = Moi.Y; if (d > 60) return false;
        for (float s = 1.5f; s < d; s += 1.5f) { var x = Moi.Lerp(p, s / d); float n = M.Sol.HeightAt(x.X, x.Z); if (Mathf.Abs(n - h) > 1.8f) return true; h = n; } return false;
    }
    readonly HashSet<PointRessource> _boudes = new(); readonly HashSet<Animal> _boudees = new();   // une proie qu'on a manquée deux fois : on change de chasse

    /// <summary>Le pays à herbe le plus proche, comme on le voit de loin à sa couleur.</summary>
    Vector3? Herbage()
    {
        var p = M.Globe.P; var pl = new Plan(Ici, p.Rayon);
        for (float r = 12; r < 700; r += 12) for (int k = 0; k < 24; k++) { float a = Mathf.Tau * k / 24 + r; var d = pl.De(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r); if (p.Altitude(d) > 0.6f && Biomes.De(p.ZoneAt(d))?.Broute == true) return d; }
        return null;
    }

    /// <summary>Un point d'eau douce alentour, cherché en cercles comme on balaie l'horizon.</summary>
    Vector3? Eau(bool profonde = false, float max = 260)
    {
        for (float r = 3; r < max; r += r < 40 ? 3 : 9) for (int k = 0; k < 24; k++)
        {
            float a = Mathf.Tau * k / 24 + r; var p = Moi + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r; float h = M.Sol.HeightAt(p.X, p.Z), e = M.Sol.Eau(p.X, p.Z);
            if (profonde ? h < e - 3.2f : h > e - 0.5f && M.Sol.EauDouce(p.X, p.Z)) return new Vector3(p.X, e, p.Z);
        }
        return null;
    }

    /// <summary>La terre la plus proche, un peu au-dessus de l'eau. Avec un but : à peine plus loin, on préfère la rive d'en face, sinon on tournerait sans fin devant un bras de mer.</summary>
    Vector3? Rive(Vector3? but = null)
    {
        var pres = Berge(null, 1e9f); if (but is not { } b || pres is not { } q) return pres;
        float porte = Mathf.Max(4f, M.Survie.Endurance * 0.28f); return Berge(b, porte) is { } face && Plat(face, b) < Plat(q, b) - 3 ? face : q;
    }
    Vector3? Berge(Vector3? but, float porte)
    {
        for (float r = 4; r < 500; r += r < 60 ? 4 : 12) for (int k = 0; k < 24; k++) { float a = Mathf.Tau * k / 24 + r; var u = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var p = Moi + u * r; float h = M.Sol.HeightAt(p.X, p.Z); if (h > M.Sol.Eau(p.X, p.Z) + 0.7f && h < 6 && h - M.Sol.HeightAt(p.X - u.X * 1.5f, p.Z - u.Z * 1.5f) < 1.5f && r < porte && (but is not { } b || Plat(p, b) < Plat(Moi, b) - r * 0.5f)) return new Vector3(p.X, h, p.Z); }
        return null;
    }

    async Task<bool> Boit()
    {
        // Raté une première fois (la rive est raide, l'élan emporte) : on se replace, comme tout le monde.
        for (int n = 0; n < 3 && !Mort; n++) if (await Gorgee()) return true; return false;
    }

    /// <summary>Les points par où l'on est passé, un tous les deux mètres environ.</summary>
    readonly List<Vector3> _pas = new();
    /// <summary>On ressort d'un lieu par où l'on y est entré : ses murs penchent, l'automate ne les voit pas.</summary>
    async Task Ressort(Lieu l)
    {
        if (_vol || M.Joueur.Aquatique || l.Merveille != null || l.Fond != null) return; float t0 = Seconde; bool Dehors() => l.Dir.DistanceTo(Ici) * M.Globe.P.Rayon > l.Emprise + 2f; var trace = _pas.ToList();
        for (int i = trace.Count - 1; i >= 0 && !Mort && !Dehors() && Seconde - t0 < 40; i--) { var q = trace[i] * M.Globe.P.Rayon; if (Depuis(trace[i]) < 2.5f) continue; await Va(() => M.Globe.VersScene(q), 1.5f, 5, false, Dehors, false); }
        Suit($"  ressortie de « {l.Nom} » en {Seconde - t0:0} s : {(Dehors() ? "oui" : "non")}");
    }

    /// <summary>On ne reprend pas haleine à la nage : on s'y épuise. Retour à la rive d'abord.</summary>
    async Task AuSec()
    {
        if (Mort || M.Joueur.Aquatique || !M.Joueur.Nage || (M.Survie.Rive?.p ?? Rive()) is not { } r) return; _versRive = true; var bord = M.Globe.VersPlanete(r);
        await Va(() => M.Globe.VersScene(bord), 0.8f, 20, false, () => !M.Joueur.Nage && M.Joueur.ProfondeurEau < 0.02f, false); _versRive = false;
    }

    /// <summary>Il est temps de manger : à cette part de la jauge, ou plus tôt si le conseil avertit que rien ne pousse avant longtemps.</summary>
    bool Creuse(float part) => M.Survie.Faim < M.Survie.FaimMax * Mathf.Max(part, M.Pistes?.Vivres != null ? M.Pistes.FaimSeuil : 0);

    /// <summary>La faim presse plus que la soif, et le conseil le dit.</summary>
    bool Affamee => M.Pistes is { } p && M.Survie.Faim / M.Survie.FaimMax is var f && f < p.FaimSeuil && p.FaimPresse(M.Survie.Soif / M.Survie.SoifMax, f);
    /// <summary>L'inverse : en allant manger, c'est l'eau qui vient à manquer.</summary>
    bool Alteree => !M.Joueur.Aquatique && M.Pistes is { Eau: not null } p && M.Survie.Soif / M.Survie.SoifMax is var s && s < p.SoifSeuil && !p.FaimPresse(s, M.Survie.Faim / M.Survie.FaimMax);

    async Task<bool> Gorgee()
    {
        if (M.Joueur.Aquatique) return true; if ((Eau() ?? (M.Pistes?.Eau is { } loin ? M.Globe.VersScene(loin.But * M.Globe.P.Rayon) : null)) is not { } p0) { Dit("pas d'eau douce à 260 m"); return false; }
        if (!_vol && M.Pistes?.Eau is { } piste && M.Pistes.Traces > 0.5f)
        {
            // L'eau est loin et le ventre se vide plus vite que la gourde : on mange d'abord, comme le dit le conseil.
            for (int n = 0; n < 4; n++) { await Suis((M.Pistes.Eau ?? piste).Pts, () => M.Survie.Invite.Contains("boire") || Affamee); if (Mort) return false; if (!Affamee || M.Survie.Invite.Contains("boire")) break; Suit($"  la faim presse ({M.Survie.Faim:0}) plus que la soif ({M.Survie.Soif:0}) : je mange d'abord"); if (!await Mange(60)) break; }
            if (Mort) return false; p0 = Eau(false, 60) ?? M.Globe.VersScene(piste.But * M.Globe.P.Rayon);   // la scène a bougé sous elle : le point d'eau se relit
        }
        var dir = M.Globe.VersPlanete(p0); if (!M.Survie.Invite.Contains("boire")) await Va(() => M.Globe.VersScene(dir), 0.5f, 90, true, () => !M.Joueur.EnVol && M.Survie.Invite.Contains("boire")); await Temps(0.6f);
        float s0 = M.Survie.Soif; Lettre(Key.E, true); await Attend(() => M.Survie.Soif > M.Survie.SoifMax * 0.95f || Mort || !M.Survie.Invite.Contains("boire") && M.Survie.Soif > s0 + 3, 9); Lettre(Key.E, false); bool bu = M.Survie.Soif > s0; await AuSec(); return bu;
    }

    /// <summary>Suit les traces des bêtes qui vont boire, comme un joueur : le regard une dizaine de mètres devant.</summary>
    async Task Suis(List<Vector3> pts, Func<bool> fini)
    {
        // Partie de l'intérieur d'un lieu vers ailleurs : on en ressort d'abord par où l'on y est entré.
        if (M.Globe.P.Lieux.FirstOrDefault(l => !l.Marin && l.Fond == null && l.Merveille == null && l.Dir.DistanceTo(Ici) * M.Globe.P.Rayon < l.Emprise && l.Dir.DistanceTo(pts[^1]) * M.Globe.P.Rayon > l.Emprise) is { } dedans) await Ressort(dedans);
        var g = M.Globe; int k = 0, refaits = 0; float t0 = Seconde, long0 = Longueur(pts);
        while (!Mort && !fini() && k < pts.Count - 1 && Seconde - t0 < long0 / 1.5f + 30)
        {
            int m = k; float mieux = 9f; for (int i = k; i < pts.Count; i++) if (pts[i].DistanceTo(Ici) is var d && d < mieux) { mieux = d; m = i; } k = m;
            if (mieux * g.P.Rayon > 45 && refaits < 5 && Route(pts[^1]) is { } neuf) { refaits++; k = 0; if (_voyage == pts) _voyage = neuf; pts = neuf; Suit($"  écartée de {mieux * g.P.Rayon:0} m, autre chemin : {Longueur(neuf):0} m"); }   // boire, manger ou fuir l'a menée ailleurs
            while (k < pts.Count - 1 && pts[k].DistanceTo(Ici) * g.P.Rayon < 9f) k++; if (_voyage == pts) _iVoyage = k;
            // De l'eau en travers : on y entre reposée et sans courir, sinon l'endurance manque avant l'autre rive.
            bool gue = !_vol && !M.Joueur.Aquatique && !M.Joueur.Nage && pts.Skip(k).TakeWhile(q => q.DistanceTo(Ici) * g.P.Rayon < 32f).Any(q => g.P.Altitude(q) < -0.4f);
            if (gue && M.Survie.Endurance < M.Survie.EnduranceMax * 0.85f) { await Attend(() => Mort || M.Joueur.VitesseSol < 0.3f || M.Joueur.Nage, 1); await Attend(() => Mort || M.Joueur.Nage || M.Survie.Endurance > M.Survie.EnduranceMax * 0.95f || fini(), 12); }
            var but = pts[k] * g.P.Rayon; bool avant = _guidee; _guidee = _souple; bool la = await Va(() => g.VersScene(but), 3f, 12, !gue, fini); _guidee = avant; if (!la && !fini())
            {
                // Arrêtée : un grand relief barre le passage, que la carte ne montrait pas de si loin. Vu de près, on en fait le tour.
                if (_souple && !Mort && _calee > 2 && refaits < 5 && Route(pts[^1]) is { } tour) { refaits++; k = 0; if (_voyage == pts) _voyage = tour; pts = tour; Suit($"  barrée, autre chemin : {Longueur(tour):0} m"); } else k = Mathf.Min(k + 3, pts.Count - 1);
            }
        }
        Suit($"  chemin de {long0:0} m suivi en {Seconde - t0:0} s, {(fini() ? "but atteint" : k >= pts.Count - 1 ? "jusqu'au bout" : "abandonné")}");
    }

    float Longueur(List<Vector3> pts) { float l = 0; for (int i = 1; i < pts.Count; i++) l += pts[i].DistanceTo(pts[i - 1]) * M.Globe.P.Rayon; return l; }

    Acces.Eaux _eaux; Planete _eauxDe;
    /// <summary>Distances à la nage depuis ici.</summary>
    Acces.Eaux Nage() { if (_eauxDe != M.Globe.P) { _eauxDe = M.Globe.P; _eaux = new Acces.Eaux(_eauxDe); } return _eaux.Depuis(Ici); }

    /// <summary>Un chemin qu'un joueur verrait sur sa carte : au sec pour une bête à pattes (un bras d'eau peu profond ou étroit se passe), dans l'eau pour une bête de mer. Rien au-delà de mille cinq cents mètres.</summary>
    List<Vector3> Route(Vector3 but)
    {
        var p = M.Globe.P; bool mer = M.Joueur.Aquatique; if (mer && _souple) return Nage().Chemin(but); if (!mer && _souple && new Plan(Ici, p.Rayon).Vers(but).Length() < 1000 && (Acces.Chemin(p, Ici, but, contourne: true, durs: M.Globe.Encombrement().Where(o => o.r > 2.5f).ToList()) ?? Acces.Chemin(p, Ici, but, contourne: true) ?? Acces.Chemin(p, Ici, but)) is { Count: > 1 } sur) return sur; const float pas = 12f; var pl = new Plan(Ici, p.Rayon); var fin = pl.Vers(but); if (fin.Length() > 1000) return null;
        var alt = new Dictionary<(int, int), float>(); var cout = new Dictionary<(int, int), float>(); var vient = new Dictionary<(int, int), (int, int)>(); var pris = new HashSet<(int, int)>(); var q = new PriorityQueue<(int, int), float>();
        Vector2 V((int x, int y) c) => new Vector2(c.x, c.y) * pas; float A((int, int) c) { if (!alt.TryGetValue(c, out float h)) alt[c] = h = p.Altitude(pl.De(V(c))); return h; }
        cout[(0, 0)] = 0; q.Enqueue((0, 0), 0);
        while (q.TryDequeue(out var c, out _))
        {
            if (!pris.Add(c)) continue; if (V(c).DistanceTo(fin) < pas) { var l = new List<Vector3> { but }; for (var k = c; k != (0, 0); k = vient[k]) l.Add(pl.De(V(k))); l.Reverse(); return l; } if (pris.Count > 16000) return null; float h = A(c), dc = cout[c];
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                if (a == 0 && b == 0) continue; var n = (c.Item1 + a, c.Item2 + b); if (pris.Contains(n)) continue; float L = pas * (a != 0 && b != 0 ? 1.414f : 1f), hn = A(n), f = 1f; bool arrivee = V(n).DistanceTo(fin) < 40;
                if (mer) { if (hn > -2.2f && V(n).Length() > 30 && !arrivee) continue; if (hn > -4f) f = 2f; } else { float raide = Mathf.Abs(hn - h) / L; if (!arrivee && (raide > 0.95f || Mathf.Abs(p.Altitude(pl.De((V(c) + V(n)) / 2)) - h) > L * 0.55f) || p.Danger(pl.De(V(n))) < 2f) continue; f = (1f + 2.5f * raide * raide + (raide > 0.6f ? 4f : 0f)) * (hn < -1.1f ? 9f : hn < -0.35f ? 4f : 1f); }
                float e = dc + L * f; if (e < cout.GetValueOrDefault(n, 1e9f) && e < 2500) { cout[n] = e; vient[n] = c; q.Enqueue(n, e + V(n).DistanceTo(fin)); }
            }
        }
        return null;
    }

    // ---------------------------------------------------------------- rencontres

    /// <summary>Marche jusqu'à voir des bêtes, vers les nids les plus proches.</summary>
    async Task<Sauvage> Cherche(Func<Sauvage, bool> f, float max)
    {
        float t0 = Seconde; var vus = new HashSet<Nid>();
        while (Seconde - t0 < max && !Mort)
        {
            if (!_soin && !M.Joueur.Aquatique && Assoiffee) { _soin = true; await Boit(); _soin = false; if (Mort) break; }
            if (Creuse(0.25f) && !_soin) { _soin = true; await Mange(60); _soin = false; if (Mort) break; }
            var s = M.Sauvages.Betes.Where(x => x.Libre && x.Nid != M.Aventure.Foyer && f(x)).OrderBy(x => Plat(x.Pos, Moi)).FirstOrDefault(); if (s != null) return s;
            var n = M.Sauvages.Nids.Where(x => x != M.Aventure.Foyer && !vus.Contains(x) && f(new Sauvage { E = x.E }) && Atteignable(x.Dir)).OrderBy(x => M.Globe.Ici(Moi).AngleTo(x.Dir)).FirstOrDefault(); if (n == null) return null; vus.Add(n);
            await Va(() => M.Sauvages.Place(n), 12, Mathf.Min(60, max), true, () => M.Sauvages.Betes.Any(x => x.Libre && x.Nid != M.Aventure.Foyer && f(x))); if (M.Survie.Endurance < 30) await Temps(4);
        }
        return null;
    }

    /// <summary>Court par élans, comme tout le monde : jusqu'au quart de l'endurance, puis au pas le temps de souffler. Tout près du but ou menacée, elle n'attend pas d'avoir soufflé.</summary>
    bool Court(float d)
    {
        float e = M.Survie.Endurance / M.Survie.EnduranceMax; if (e < 0.26f) _souffle = true; else if (e > (_soin || d < 15 ? 0.4f : 0.75f)) _souffle = false; return !_souffle && e > 0.25f;
    }
    bool _souffle;
    /// <summary>La route du lieu en cours, où l'on en est, et ce qu'il faudra encore pour aller boire une fois arrivé : tant qu'il reste de quoi finir, faire demi-tour serait le plus long.</summary>
    List<Vector3> _voyage; int _iVoyage; float _eauBut;
    /// <summary>Fois où la soif a interrompu le trajet en cours. À la deuxième, un joueur comprend que sa gourde n'y suffit pas : il renonce à ce lieu.</summary>
    int _arrets;
    /// <summary>Soif que coûte un chemin, au pas et par élans, selon les pays traversés.</summary>
    float Besoin(List<Vector3> pts, int de = 0)
    {
        var p = M.Globe.P; float b = 0, sec = 100f / Rythme.SoifVide * (1 + Rythme.SoifEffort) / 2 / 4.2f; bool sobre = M.Joueur.Bete.Stats.Has("sobre"); for (int i = Mathf.Max(1, de); i < pts.Count; i++) b += pts[i].DistanceTo(pts[i - 1]) * p.Rayon * sec * (_vol || p.Altitude(pts[i]) > -0.6f ? 1f : Mathf.Max(1f, 4.2f / M.Joueur.VitNage)) * (sobre ? 1f : Biomes.De(p.ZoneAt(pts[i]))?.Soif ?? 1f); return b;
    }
    /// <summary>Ce qui reste de la route en cours (m) : à cinquante mètres du but, on ne revient pas boire cent mètres en arrière.</summary>
    float Reste { get { float l = 0; if (_voyage != null) for (int i = _iVoyage + 1; i < _voyage.Count; i++) l += _voyage[i].DistanceTo(_voyage[i - 1]) * M.Globe.P.Rayon; return l; } }
    /// <summary>En route, le conseil dit de boire avant la suite, et l'eau est là : on s'y arrête.</summary>
    bool EauDuConseil => _voyage != null && !M.Joueur.Aquatique && M.Aventure?.Guide is { Cap: not null, Prete: false, ABoire: true } && M.Pistes?.Eau is { Long: < 80f } && M.Survie.Soif < M.Survie.SoifMax * 0.85f;
    float _tDemunie = -1; bool _revient;
    /// <summary>En route, le conseil dit depuis cinq secondes que la suite use trop : un joueur qui l'écoute s'arrête là, va boire ou manger, et repart.</summary>
    bool Demunie()
    {
        if (_voyage == null || M?.Aventure?.Guide is not { Cap.Loin: false, Prete: false } || Reste < 100f || _vol) { _tDemunie = -1; return false; }
        if (_tDemunie < 0) _tDemunie = Seconde; return Seconde - _tDemunie > 5;
    }
    /// <summary>De même s'il dit de manger, et que l'herbe est sous ses pattes.</summary>
    bool HerbeDuConseil => _voyage != null && !M.Joueur.Aquatique && M.Aventure?.Guide is { Cap: not null, Prete: false, AManger: true } && M.Pistes?.Pousse(Ici) == true && M.Survie.Faim < M.Survie.FaimMax * 0.8f;
    /// <summary>Il est temps d'aller boire : plus tôt quand les traces viennent de loin.</summary>
    bool Assoiffee => EauDuConseil || !M.Joueur.Aquatique && !(_voyage != null && !(Alteree && M.Pistes.Eau.Long < Mathf.Min(150f, Reste)) && M.Survie.Soif > M.Survie.SoifMax * 0.12f && (M.Aventure.Guide is { Cap: not null, Prete: true } || M.Survie.Soif > Besoin(_voyage, _iVoyage) + _eauBut)) && M.Survie.Soif < M.Survie.SoifMax * (M.Pistes?.Eau is { } e && M.Pistes.Traces > 0.5f ? Mathf.Max(M.Pistes.SoifSeuil, Mathf.Clamp(0.36f + e.Long / 1300f, 0.4f, 0.63f)) : 0.4f) && (M.Pistes?.Eau != null || Eau() != null);

    /// <summary>Le chemin à vol d'oiseau reste-t-il dans l'élément de la bête ?</summary>
    bool Atteignable(Vector3 dir)
    {
        int mouille = 0; var de = M.Globe.Ici(Moi); float pas = de.AngleTo(dir) * M.Globe.P.Rayon / 24f; bool eau = M.Joueur.Aquatique; for (int i = 1; i <= 24; i++) { var d = de.Slerp(dir, i / 24f).Normalized(); float h = M.Globe.P.Altitude(d); if (_vol) { if (h < -1.2f && ++mouille * pas > 160f) return false; } else if (eau ? h > -1.5f : h < -1.2f || M.Globe.P.Danger(d) < 1f) return false; } return true;
    }

    /// <summary>Par le chemin du conseil, jusqu'à voir les bêtes qu'il a dites.</summary>
    async Task Vers(Cap c)
    {
        _revient = false;
        bool Vues() => M.Sauvages.Betes.Any(x => x.Libre && x.E == c.N.E && Plat(x.Pos, Moi) < 28); if (_vol || Vues()) return; _voyage = c.C.Pts; _iVoyage = 0; _arrets = 0; _eauBut = c.SoifApres * M.Survie.SoifMax; await Suis(c.C.Pts, () => Vues() || _arrets > 1 || Demunie()); _revient = Demunie(); _voyage = null;
    }

    async Task Combat() => await Combat(null);
    async Task Combat(Cap cap)
    {
        bool Conseille() => cap == null || M.Aventure.Guide.Cap?.Cle == cap.Cle; int v0 = M.Aventure.L.F.Victoires; float t0 = Seconde; int piques = 0; bool vu = false, gagne = false, rentree = false; HashSet<Espece> ecartes = new(), manquees = new(); string bilan = "";
        // D'abord ce qui marche, ensuite ce qui vole ; une bête qui s'échappe trop longtemps, on en cherche une autre.
        for (int n = 0; n < (cap != null ? 2 : 4) && !gagne && !Mort && (n == 0 || Conseille()); n++)
        {
            // Le conseil dit de rentrer changer de corps : on ne court pas les bêtes à l'autre bout du pays, on se bat en chemin.
            if (!_souple && !rentree && M.Aventure.Guide.Conseil.Contains("rentre au nid") && M.Aventure.DistanceNid > 300) { rentree = true; Dit($"le nid est à {M.Aventure.DistanceNid:0} m et le conseil m'y envoie : je rentre avant de me battre"); await RentreAuNid(); if (Mort) return; }
            // On ne part pas en chasse la gorge sèche ni le ventre creux : la soif interrompait la poursuite, et la bête était perdue.
            bool sur = cap != null && M.Aventure.Guide.Prete; if (!sur && !M.Joueur.Aquatique && M.Survie.Soif < M.Survie.SoifMax * 0.65f && (M.Pistes?.Eau != null || Eau() != null)) { await Boit(); if (Mort) return; }
            if (!sur && M.Survie.Faim < M.Survie.FaimMax * 0.5f) { await Mange(60); if (Mort) return; }
            var m = M; if (cap != null && n == 0) { await Vers(cap); if (Mort || _revient) return; } bool Prenable(Sauvage x) => (cap == null || x.E == cap.N.E) && !ecartes.Contains(x.E) && m.Sauvages.Lien(x.E) < 0.9f && x.E.Vie < m.Survie.VieMax * 1.4f && x.E.Degats < m.Survie.Degats * 1.8f;
            // À forces égales, on s'abstient : la bête doit tomber en moins de coups qu'il ne lui en faut pour nous abattre.
            var s = await Cherche(x => x.E.Stats.Aisance < 1f && Prenable(x) && x.E.Vie * x.E.Degats < m.Survie.Vie * m.Survie.Degats * 0.8f, 90); if (Mort) return; s ??= await Cherche(x => x.E.Stats.Aisance < 1f && Prenable(x), 90); if (s == null && !Mort) s = await Cherche(Prenable, 120); if (Mort) return; if (s == null) { if (n == 0) Controle("trouver une bête à combattre", false); break; }
            float vie = s.Vie, t1 = Seconde; Dit($"combat contre un {s.E.Nom} ({s.E.Humeur}, vie {s.E.Vie:0}, dégâts {s.E.Degats:0}) avec {M.Survie.Vie:0} de vie et {M.Survie.Degats:0} de dégâts");
            float pres = 0, vuA = Seconde;
            while (s.Vivante && !Mort && (Conseille() || s.Vie < vie) && Seconde - t1 < (s.Vie >= vie ? 100 : 200) && pres < (s.Vie >= vie ? _vol ? 50 : 40 : 90))   // ce qu'on n'a pas touché en quarante secondes passées près d'elle ne se laissera pas prendre ; l'approche ne compte pas
            {
                if (_vol || Plat(s.Pos, Moi) < 30) pres += Seconde - vuA; vuA = Seconde;
                bool engagee = Plat(s.Pos, Moi) < 30; if (M.Survie.Faim < M.Survie.FaimMax * (engagee ? 0.15f : 0.35f) && s.Etat != Etat.Attaque) { await Mange(60); if (Mort) break; }
                // Une ailée qui tourne au-dessus finit par plonger : on l'attend de pied ferme.
                if (s.EnVol && !M.Joueur.EnVol && Plat(s.Pos, Moi) < 25) { Relache(); await Attend(() => Mort || !s.Vivante || s.Pos.DistanceTo(Moi) - s.Rayon < M.Survie.Elan, 6); }
                else if (_vol && !s.EnVol && M.Survie.Endurance > M.Survie.EnduranceMax * 0.45f) { if (await Piqué(s)) piques++; if (!vu && s.Vie < vie) { vu = true; Repere("premier coup porté"); } continue; }
                else { _soin = engagee && !Alteree && M.Survie.Soif > M.Survie.SoifMax * 0.15f; await Va(() => GodotObject.IsInstanceValid(s.C) && s.Vivante ? s.Pos : null, M.Survie.Elan * 0.8f + s.Rayon, 20, true, null, false); _soin = false; }   // à trente mètres d'elle, on ne tourne pas les talons pour boire
                bool suit = !_vol && !M.Joueur.Nage && s.Etat == Etat.Fuit;
                if (!s.Vivante || Mort) break; if (M.Joueur.Nage && !M.Joueur.Aquatique) { await Images(5); continue; }
                if (suit) { Place(Key.W, true); Place(Key.Shift, M.Survie.Endurance > 15); }   // elle fuit : on mord dans la course, sans s'arrêter
                Oriente(s.Pos, 0.7f); await Images(2); await Clic(); await Temps(0.45f); Place(Key.W, false); Place(Key.Shift, false); if (!vu && s.Vie < vie) { vu = true; Repere("premier coup porté"); await Regarde("combat"); } await Temps(0.4f); if (!M.Sauvages.Betes.Contains(s)) break;
            }
            bilan = $"vie de la bête {vie:0} puis {s.Vie:0}{(_vol ? $", {piques} coup(s) en piqué" : "")}"; gagne = M.Aventure.L.F.Victoires > v0; if (!manquees.Add(s.E)) ecartes.Add(s.E);   // manquée deux fois, on en cherche une d'une autre espèce
        }
        if (Mort && !gagne) return; Controle("un coup porte", vu, bilan); Controle("gagner un combat", gagne, $"{Seconde - t0:0} s, il me reste {M.Survie.Vie:0} de vie"); if (gagne) { Repere("première victoire"); await Regarde("victoire"); if (Mangeable("proie") && !Mort) await Mange(30); }   // la carcasse est là : on se nourrit
    }

    /// <summary>Ce qu'une volante peut prendre pour cible : une bête sauvage ou une petite proie.</summary>
    record Cible(Func<Vector3> Pos, Func<float> Cap, Func<float> Vitesse, float Rayon, Func<bool> Vive, Func<bool> Touchee, Func<string> Dit);
    Task<bool> Piqué(Sauvage s) { float vie = s.Vie; return Piqué(new Cible(() => s.Pos, () => s.Cap, () => s.Vitesse, s.Rayon, () => s.Vivante && GodotObject.IsInstanceValid(s.C), () => s.Vie < vie, () => $"{vie:0} puis {s.Vie:0}, elle est en {s.Etat}")); }
    Task<bool> Piqué(Animal a) => Piqué(new Cible(() => a.Pos, () => a.Cap, () => a.Vitesse, 0.2f, () => a.Absent <= 0 && a.Carcasse <= 0, () => a.Carcasse > 0, () => $"proie {(a.Carcasse > 0 ? "tuée" : "manquée")}"));

    /// <summary>Une volante frappe d'en haut : prendre de la hauteur en s'écartant, revenir, tomber dessus, frapper au passage.</summary>
    async Task<bool> Piqué(Cible s)
    {
        var j = M.Joueur; bool V() => !Mort && M != null && s.Vive();
        for (int k = 0; k < 14 * Ips && V() && (j.Altitude < 10 || Plat(s.Pos(), Moi) < 9); k++)
        {
            // Assez loin pour prendre son élan, assez près pour ne pas la perdre.
            float d = Plat(s.Pos(), Moi); Oriente(d < 16 ? Moi * 2 - s.Pos() : s.Pos(), 0.2f, 0.2f); Place(Key.W, true); if (!j.EnVol) { if (_i % 12 == 0) Place(Key.Space, true); if (_i % 12 == 4) Place(Key.Space, false); } else Place(Key.Space, j.Altitude < 11); await Images(1);
        }
        Place(Key.Space, false); bool frappe = false;
        for (int k = 0; k < 9 * Ips && V() && j.EnVol && !(frappe && s.Touchee()); k++)
        {
            // On vise où elle sera, pas où elle est.
            float t = Mathf.Clamp(Plat(s.Pos(), Moi) / Mathf.Max(4f, j.VitesseSol), 0, 1.6f); var la = s.Pos() + new Vector3(Mathf.Sin(s.Cap()), 0, Mathf.Cos(s.Cap())) * s.Vitesse() * t; var d = la - Moi; float plat = Plat(la, Moi); Oriente(la, 0.35f, 0.35f); Place(Key.Ctrl, plat < j.VitesseSol * (-d.Y / Mathf.Max(7f, -j.Velocity.Y)) + 5f && d.Y < -0.5f);
            if (!M.Joueur.Bete.Walker.Striking && s.Pos().DistanceTo(Moi) - s.Rayon < M.Survie.Elan + 0.16f * j.Velocity.Length()) { frappe = true; Bouton(MouseButton.Left, true); await Images(2); Bouton(MouseButton.Left, false); } await Images(1); if (frappe && !j.EnVol) break;
        }
        foreach (var t in new[] { Key.W, Key.Space, Key.Ctrl }) Place(t, false); await Temps(0.35f); bool ok = s.Touchee(); if (M != null) Suit($"  piqué {(ok ? "porté" : frappe ? "manqué" : "sans coup")} : {s.Dit()}, force {M.Survie.ForcePique:0.0} ; reste {s.Pos().DistanceTo(Moi):0.0} m, elle à {s.Vitesse():0.0} m/s, moi {M.Joueur.VitesseSol:0.0}, vol {M.Joueur.EnVol}, endurance {M.Survie.Endurance:0}"); return ok;
    }

    async Task Menace()
    {
        Emoi r = null; bool ok = false; int passes = 0;
        for (int essai = 0; essai < 3 && !ok && !Mort; essai++)
        {
            // Qui nage ou marche ne rattrape pas ce qui plane, et une nageuse ne monte pas sur la rive.
            bool mer = M.Joueur.Aquatique; var s = await Cherche(x => _vol || (mer ? x.C != null ? x.Marine : x.E.Pays == Zone.Mer : x.E.Stats.Aisance < 1f), 100) ?? (Mort ? null : await Cherche(x => true, 50)); if (s == null) { if (!Mort) Controle("trouver une bête à menacer", false); return; }
            // On souffle d'abord, on approche ensuite : l'inverse laissait à la bête vingt secondes pour s'éloigner. Et l'on ne crie pas de loin.
            await AuSec(); await Attend(() => Mort || M.Survie.Endurance > 45 && Seconde - _tMenace > 5, 20); await Va(() => s.Vivante ? s.Pos : null, 8 + s.Rayon, 40, false, null, false, true, true);
            if (Plat(s.Pos, Moi) > 10 + s.Rayon && passes++ < 4) { essai--; continue; } Oriente(s.Pos, 1); _tMenace = Seconde; var avant = M.Survie.DernierEffet;
            Suit($"  X sur {s.E.Nom} ({s.E.Humeur}) à {Plat(s.Pos, Moi):0.0} m, état {s.Etat}, moi {M.Joueur.VitesseSol:0.0} m/s, furtive {M.Joueur.Furtive}");
            await Tape(Key.X); await Temps(0.9f); r = M.Survie.DernierEffet; ok = r != null && r != avant && r.Total > 0;
        }
        if (Mort) return; Controle("menacer (X) fait réagir", ok, r == null ? "aucun effet" : $"{r.Fuient} fuient, {r.Reculent} reculent, {r.Ripostent} ripostent, {r.Renoncent} renoncent ; « {M.Hud.DerniereNote} »"); await Regarde("menace");
    }

    async Task Alliance() => await Alliance(null);
    async Task Alliance(Cap cap)
    {
        var m = M; int a0 = M.Aventure.L.F.Alliees.Count; float t0 = Seconde; if (cap != null) { await Vers(cap); if (Mort || _revient) return; } var s = await Cherche(x => cap != null ? x.E == cap.N.E : x.E.Humeur != Humeur.Predatrice && m.Sauvages.Lien(x.E) > -0.3f && (!_souple || !m.Aventure.L.F.Alliees.Contains(x.E.Id) && (_vol || m.Joueur.Aquatique || x.E.Stats.Aisance < 1f)), 150);   // qui marche n'appelle pas ce qui plane
         if (s == null) { if (!Mort) Controle("trouver une bête à apprivoiser", false); return; }
        var e = s.E; int cris = 0; Dit($"j'appelle les {e.Nom} ({e.Humeur}, {e.Regime})");
        while (Seconde - t0 < (_souple ? 150 : 240) && !Mort && M.Aventure.L.F.Alliees.Count == a0)
        {
            if (M.Survie.Souffle < M.Survie.SouffleMax * 0.4f && M.Joueur.Plonge) await Respire(); await SeDefend(() => { });
            var p = M.Sauvages.Betes.Where(x => x.Libre && x.E == e).OrderBy(x => Plat(x.Pos, Moi)).FirstOrDefault() ?? await Cherche(x => x.E == e, 60); if (p == null) break;
            if ((M.Joueur.Nage ? p.Pos.DistanceTo(Moi) : Plat(p.Pos, Moi)) > 12) await Va(() => p.Vivante ? p.Pos : null, 8.5f, 30, false, () => Mort || _doux && Plat(p.Pos, Moi) < 11.5f, false, true, true); await Tape(Key.C); if (cris++ == 1) await Regarde("appel"); await Temps(1.7f);
        }
        bool ok = M.Aventure.L.F.Alliees.Count > a0; if (Mort && !ok) return; Controle("s'allier en appelant (C)", ok, $"{cris} cris, {Seconde - t0:0} s, lien {M.Sauvages.Lien(e):0.00}"); if (ok) { Repere("première alliance"); await Regarde("alliance"); }
    }

    string _vers;   // « --vers=Voûte » : le plus proche des lieux dont le nom contient ce mot passe avant tous les autres
    readonly HashSet<int> _introuvables = new();   // un lieu qu'on n'a pas su rejoindre : on en cherche un autre
    async Task Découverte() => await Découverte(null);
    async Task Découverte(Cap cap)
    {
        var a = M.Aventure; int n0 = a.Lieux.Count; bool eau = M.Joueur.Aquatique; var g = M.Globe;
        var l = cap?.L ?? g.P.Lieux.Where(x => !a.Lieux.Contains(x.Id) && !_introuvables.Contains(x.Id) && x.Marin == eau && x.Fond == null && Atteignable(x.Dir) && g.Ici(Moi).AngleTo(x.Dir) * g.P.Rayon < 700).OrderBy(x => g.Ici(Moi).AngleTo(x.Dir)).FirstOrDefault() ?? g.P.Lieux.Where(x => !a.Lieux.Contains(x.Id) && !_introuvables.Contains(x.Id) && x.Marin == eau && x.Fond == null).OrderBy(x => g.Ici(Moi).AngleTo(x.Dir)).FirstOrDefault();
        // Dans la longue partie, elle choisit comme on lit une carte : le plus proche où un chemin mène, et ce chemin-là.
        List<Vector3> route = null; float moindre = 1e9f; var nage = eau && _souple ? Nage() : null; if (cap != null) { route = _vol ? null : cap.C.Pts; _eauBut = cap.SoifApres * M.Survie.SoifMax; } else if (!_vol) foreach (var x in g.P.Lieux.Where(x => !a.Lieux.Contains(x.Id) && !_introuvables.Contains(x.Id) && x.Marin == eau && x.Fond == null).OrderBy(x => nage?.Jusqu(x.Dir) ?? g.Ici(Moi).AngleTo(x.Dir)).Take(7)) if (Route(Acces.Buts(x)[0]) is { } c)
            {
                // Trop loin pour une gourde pleine, l'eau d'après et les imprévus compris : on en cherche un autre ; à défaut, celui qui assoiffe le moins.
                float apres = eau || Pistes.Trouve(g.P, x.Dir, false, 3) is not { } w ? 0 : Besoin(w.Pts); float faut = eau ? 0 : Besoin(c) + apres; bool tient = eau || faut < M.Survie.SoifMax * 0.78f; if (!tient && faut >= moindre) continue; moindre = faut; route = c; l = x; _eauBut = apres; if (tient) break;
            }
        if (_vers != null && g.P.Lieux.Where(x => !a.Lieux.Contains(x.Id) && !_introuvables.Contains(x.Id) && x.Nom.Contains(_vers, StringComparison.OrdinalIgnoreCase)).OrderBy(x => g.Ici(Moi).AngleTo(x.Dir)).FirstOrDefault() is { } voulu) { l = voulu; if (!_vol) { route = Route(Acces.Buts(l)[0]); _eauBut = eau || Pistes.Trouve(g.P, l.Dir, false, 3) is not { } w ? 0 : Besoin(w.Pts); } }
        if (l == null) { Controle("un lieu à découvrir", false); return; }
        if (eau && _souple && route == null) { Dit("plus aucun lieu à la nage"); await Temps(2); return; }
        float dist = g.Ici(Moi).AngleTo(l.Dir) * g.P.Rayon, t0 = Seconde;
        if (n0 > 0 && dist > 300 && !_souple) { Controle("découvrir un lieu", true, $"« {g.P.Lieux[a.Lieux.First()].Nom} » trouvé en chemin ; le suivant est à {dist:0} m"); return; }
        Dit($"vers « {l.Nom} », à {dist:0} m ({g.P.Lieux.Count(x => x.Marin == eau)} lieux {(eau ? "en mer" : "à terre")}) ; conseil : « {a.Guide.Conseil} »{(!_vol ? route != null ? $" ; route de {Longueur(route):0} m" : " ; pas de route" : "")}"); if (route != null)
        {
            if (!eau && cap == null && M.Survie.Soif < Mathf.Min(M.Survie.SoifMax * 0.85f, Besoin(route) + _eauBut)) { Suit($"  il me faut {Besoin(route) + _eauBut:0} de soif pour y aller, j'en ai {M.Survie.Soif:0} : je bois d'abord"); _soin = true; await Boit(); _soin = false; if (Mort) return; if (Route(cap?.C.But ?? Acces.Buts(l)[0]) is { } r2) route = r2; }
            _voyage = route; _iVoyage = 0; _arrets = 0; bool parti = false; bool detourne() => parti |= cap != null && (a.Guide.Cap is { } x && x.Cle != cap.Cle || Demunie()); await Suis(route, () => a.Lieux.Count > n0 || _arrets > 1 || detourne()); _voyage = null; if (!Mort && a.Lieux.Count == n0 && detourne()) { Dit($"en chemin : « {a.Guide.Conseil} »"); return; }
            if (_arrets > 1 && a.Lieux.Count == n0 && !Mort) { _introuvables.Add(l.Id); Dit($"« {l.Nom} » est trop loin pour ma gourde : j'y renonce après {Seconde - t0:0} s"); return; }
        }
        float patience = _souple ? Seconde - t0 + 150 : 300;   // en longue partie, deux minutes et demie sur place, pas davantage
        while (Seconde - t0 < patience && !Mort && a.Lieux.Count == n0) { bool la = await Va(() => g.Coeur(l), 1.5f, 60, true, () => a.Lieux.Count > n0); if (la && a.Lieux.Count == n0) await Detour(_i % 2);   // dessus ou dessous, mais rien : on en fait le tour
            if (a.Lieux.Count == n0 && M.Survie.Endurance < 40) await Temps(3); }
        bool ok = a.Lieux.Count > n0; if (Mort && !ok) return; if (!ok) _introuvables.Add(l.Id); Controle("découvrir un lieu", ok, $"{l.Nom}, {dist:0} m en {Seconde - t0:0} s{(ok ? "" : $" ; {g.P.Param.Nom}, lieu {l.Id}, région {l.Region}, reste {Plat(g.Coeur(l), Moi):0} m et {g.Coeur(l).Y - Moi.Y:0} m de haut, nage {M.Joueur.Nage}, obstacle : {Obstacle(g.Coeur(l))}")}"); if (ok) { Repere("premier lieu découvert"); await Temps(1.2f); if (!_vol) await AuSec(); await Regarde("decouverte"); await Veille(8); if (_souple && !Mort) await Ressort(l); }
    }

    // ---------------------------------------------------------------- la partie

    async Task VitSurPlanète()
    {
        await Arrive(); Repere("arrivée sur la planète"); await Regarde("arrivee"); _vol = M.Joueur.Aisance >= 1f; var j = M.Joueur; Dit($"{(j.Aquatique ? "marine" : _vol ? "volante" : "terrestre")}, mange {Regime(j.Bete.Stats.Diet)}, vie {M.Survie.VieMax:0}, dégâts {M.Survie.Degats:0}, {(j.Aquatique ? $"nage {j.VitNage:0.0}" : $"course {j.Course:0.0}")} m/s, {M.Aventure.L.Adn} ADN");
        var p0 = Ici; Place(Key.W, true); await Temps(1.5f); Place(Key.W, false); Controle($"{Clavier.Deplacement[0]} fait avancer", Depuis(p0) > 2f, $"{Depuis(p0):0.0} m");
        float l0 = M.Cam.Lacet, z0 = M.Cam.Distance; Tourne(new Vector2(200, 0)); await Images(3); Controle("la souris tourne la caméra", Mathf.Abs(Mathf.AngleDifference(l0, M.Cam.Lacet)) > 0.2f); await Molette(-3); Controle("la molette éloigne la caméra", M.Cam.Distance > z0); await Molette(3);
        await Tape(Key.M); Controle("M ouvre la carte", M.Exploration.Carte.Ouverte); await AttendVrai(() => M.Exploration.Carte.Globe.P != null, 30); await Temps(1); await Regarde("carte"); if (M.Exploration.Carte.Ouverte) await Tape(Key.M); Controle("M ferme la carte", !M.Exploration.Carte.Ouverte && !GetTree().Paused);
        await Vie(async () => { int adn = M.Aventure.L.Adn; bool ok = await Mange(); if (!Mort) { Controle("manger", ok, $"+{M.Aventure.L.Adn - adn} ADN, faim {M.Survie.Faim:0}/{M.Survie.FaimMax:0}"); await Regarde("manger"); } });
        await Vie(async () => { bool ok = await Boit(); if (!Mort) Controle("boire", ok, $"soif {M.Survie.Soif:0}/{M.Survie.SoifMax:0}"); });
        await Vie(Menace); await Vie(Alliance); await Vie(Combat); await Vie(Découverte);
        Dit($"{M.Aventure.L.Adn} ADN, âge « {M.Aventure.L.NomAge} », {M.Aventure.L.Reste(Session.Current)} libres ; pièces apprises : {M.Aventure.L.F.Apprises.Count}"); await Évolue();
    }

    /// <summary>Tente une épreuve ; une mort en chemin n'est pas un défaut : on renaît et l'on recommence, trois vies au plus.</summary>
    async Task Vie(Func<Task> epreuve)
    {
        for (int v = 0; v < 3; v++) { await epreuve(); if (!Mort) return; Repere("première mort sur la planète"); Dit($"morte : {M.Survie.CauseMort}"); await Renaît("mort en chemin"); }
        Controle("survivre à une épreuve en trois vies", false);
    }

    async Task RentreAuNid()
    {
        // Le sien ou celui d'alliés : le plus proche que dit la touche N.
        if (!_vol && M.Aventure.DistanceNid > 40 && Route(M.Aventure.Proche.Dir) is { } c) await Suis(c, () => M.Aventure.AuNid);
        for (int k = 0; k < 6 && !M.Aventure.AuNid && !Mort; k++) { var n = M.Aventure.Proche; await Va(() => M.Sauvages.Place(n), Aventure.Pres * 0.6f, 120, true, () => M.Aventure.AuNid && !_vol); }
        if (Mort) { Repere("première mort sur la planète"); Dit($"morte sur le chemin du nid, à {M.Aventure.DistanceNid:0} m : {M.Survie.CauseMort}"); return; }
        Controle("retrouver le nid", M.Aventure.AuNid, $"{M.Aventure.DistanceNid:0} m{(M.Aventure.Proche != M.Aventure.Foyer ? $", chez les {M.Aventure.Proche.E.Nom}" : "")}");
    }

    async Task Évolue()
    {
        await Tape(Key.N); await Temps(0.3f); if (M != null) { Controle("N loin du nid dit où il est", M.Aventure.AuNid || M.Hud.DerniereNote.Contains("nid"), M.Hud.DerniereNote); await RentreAuNid(); if (Mort) { await Renaît("en rentrant"); }
            // Une volante passe au-dessus du nid et file : on se pose, on revient à pied s'il le faut.
            for (int k = 0; k < 4 && _vol && !Mort; k++) { await Attend(() => Mort || !M.Joueur.EnVol && M.Joueur.VitesseSol < 0.5f, 8); if (M.Aventure.DistanceNid < Aventure.Pres * 0.8f) break; await RentreAuNid(); } if (Mort) await Renaît("en rentrant");
            await Temps(1); await Regarde("nid"); await Tape(Key.N); }
        Exige("N au nid ouvre l'atelier", await Attend(() => Atelier?.Creature != null, 20)); await AttendVrai(() => false, 1); await Temps(1); var b = Atelier; var l = Session.Lignee; await Regarde("atelier-nid");
        // Acheter : la pièce connue la plus chère que l'on puisse payer, sur la queue, puis la gonfler.
        await Choisit(Slots.Queue); int reste = l.Reste(b.Blueprint); var actuelle = b.Blueprint.Def(Slots.Queue);
        var piece = PartRegistry.All.Where(d => d.Accepts(Slots.Queue) && d.Model != null && l.Connait(d) && d != actuelle && Lignee.Prix(d) - Lignee.Prix(actuelle) + 6 <= reste && (!_vol || Porte(b.Blueprint, d))).OrderByDescending(Lignee.Prix).ThenBy(d => d.Id, StringComparer.Ordinal).FirstOrDefault(); if (piece == null) { Controle("une pièce à acheter", false, $"{reste} ADN libres"); }
        else
        {
            if (await Vignette(piece.Id) is { } r) { await Vers(r); await Images(3); await Clic(); await Images(6); } Controle("acheter une pièce", b.Blueprint.Def(Slots.Queue) == piece, $"{piece.DisplayName}, {reste} puis {l.Reste(b.Blueprint)} ADN libres"); Repere("première pièce achetée");
            float t0 = b.Blueprint.ScaleOf(Slots.Queue); var gros = b.Blueprint.Clone(); gros.Parts[Slots.Queue].Scale = t0 + 0.2f;
            if (_vol && CreatureStats.Compute(gros).Aisance < 1.05f) Dit("plus grosse, cette queue me clouerait au sol : je la laisse");
            else { await MoletteSur(Slots.Queue, 2); Controle("la molette grossit la pièce", b.Blueprint.ScaleOf(Slots.Queue) > t0 || l.Reste(b.Blueprint) < 3, $"{t0:0.00} puis {b.Blueprint.ScaleOf(Slots.Queue):0.00}"); } await Regarde("achat");
        }
        if (_souple) await Etoffe();
        // Repeindre : l'onglet, le pot, une teinte proposée, un clic sur la bête.
        await Clique("PEINTURE"); await Temps(0.8f); Controle("l'onglet Peinture s'ouvre", b.ModePeinture); int c0 = b.Blueprint.Peinture.Couches.Count; await Clique("Pinceau"); var corps = b.PartScreenRects(Slots.Corps);
        if (corps.Count > 0) { var c = corps[0].GetCenter(); await Vers(c + new Vector2(-40, 0)); Bouton(MouseButton.Left, true); await Vers(c + new Vector2(40, 6), 0.6f, MouseButtonMask.Left); Bouton(MouseButton.Left, false); await Temps(0.6f); } Controle("un trait de pinceau se pose", b.Blueprint.Peinture.Couches.Count > c0, $"{b.Blueprint.Peinture.Couches.Count} couche(s)"); await Regarde("peinture");
        int gen = l.F.Generation; await Clique("RENAÎTRE"); await Arrive(); Controle("une nouvelle génération naît", M.Aventure.L.F.Generation == gen + 1 && Session.Current.Peinture.Couches.Count > c0, $"génération {M.Aventure.L.F.Generation}"); await Regarde("renaissance"); Repere("première évolution");
        if (_vol && M.Joueur.Aisance < 1f) { var st = M.Joueur.Bete.Stats; Dit($"ATTENTION : elle ne vole plus : aisance {M.Joueur.Aisance:0.00}, voilure {st.Voilure:0.0} pour {st.Weight:0.0} de poids, {M.Joueur.Bete.Wings.Count} aile(s) ; {string.Join(", ", Session.Current.Parts.Select(x => $"{x.Key} {x.Value.Id} {x.Value.Scale:0.00}"))}"); }
        _vol = M.Joueur.Aisance >= 1f;
    }

    /// <summary>Avec cette queue, un peu gonflée, la volante s'élève-t-elle encore ? L'atelier le dit au joueur, l'automate doit le lire aussi.</summary>
    static bool Porte(CreatureBlueprint b, PartDef d) { var c = b.Clone(); c.Parts[Slots.Queue].Id = d.Id; c.Parts[Slots.Queue].Scale = Mathf.Clamp(1.2f, d.MinScale, d.MaxScale); return CreatureStats.Compute(c).Aisance >= 1.03f; }

    /// <summary>Place d'une vignette, après avoir fait défiler la liste à la molette.</summary>
    async Task<Vector2?> Vignette(string id)
    {
        var b = Atelier; var liste = Tous<ScrollContainer>(b).First(s => s.IsVisibleInTree() && Tous<Button>(s).Any()); var vue = liste.GetGlobalRect(); await Vers(vue.GetCenter());
        for (int k = 0; k < 160; k++) { if (b.TileRect(id) is not { } r) { Controle("la vignette est dans la liste", false, id); return null; } if (vue.HasPoint(r.GetCenter()) && r.Position.Y > vue.Position.Y - 4) return r.GetCenter() + new Vector2(0, 6); await Molette(r.GetCenter().Y > vue.GetCenter().Y ? -1 : 1); }
        Controle("défiler jusqu'à la vignette", false, id); return null;
    }

    async Task MeurtEtRenaît()
    {
        // La mort la plus sûre : une bête de terre s'épuise au large, une bête marine sèche ; sinon, la soif.
        float t0 = Seconde; int morts = M.Aventure.L.F.Morts;
        if (!M.Joueur.Aquatique && Eau(true, 400) is { } p) { var d = M.Globe.VersPlanete(p); await Va(() => M.Globe.VersScene(d), 2, 120, true, null, false, false); Place(Key.W, true); Place(Key.Shift, true); await Attend(() => Mort, 60); }
        if (M.Joueur.Aquatique && Rive() is { } q) { var d = M.Globe.VersPlanete(q); await Va(() => M.Globe.VersScene(d), 1.5f, 240, true, null, false); Dit($"à terre : échouée {M.Joueur.Echouee}, souffle {M.Survie.Souffle:0}/{M.Survie.SouffleMax:0}, « {M.Aventure.Guide.Conseil} »"); Relache(); await Attend(() => Mort, 200); }
        if (!Mort) { Relache(); await Attend(() => Mort, 900); } Relache(); Exige("la bête finit par mourir", Mort, $"{M.Survie.CauseMort} après {Seconde - t0:0} s"); Repere("mort voulue"); await Renaît("mort", morts);
    }

    async Task Renaît(string nom, int morts = -1)
    {
        Relache(); await Temps(1); await Regarde("mort"); await Clique("Renaître"); Exige("renaître au nid", await Attend(() => !Mort, 5) && M.Aventure.Distance < 40, $"nid à {M.Aventure.Distance:0} m, {M.Aventure.L.F.Morts} mort(s)"); await Temps(2);
        Controle("la souris est rendue au jeu", M.Prise); await Regarde("nouvelle-vie");
    }

    async Task QuitteEtReprend()
    {
        int adn = M.Aventure.L.Adn, gen = M.Aventure.L.F.Generation, lieux = M.Aventure.Lieux.Count; await Tape(Key.Escape); Controle("Échap met en pause", GetTree().Paused); await Temps(0.5f); await Regarde("pause");
        await Clique("Reprendre"); Controle("reprendre", !GetTree().Paused); await Temps(0.5f); await Tape(Key.Escape); await Clique("Écran titre");
        Exige("l'écran titre propose de reprendre", await Attend(() => Trouve("Reprendre Morwen") != null, 10)); await Temps(2); await Regarde("titre-reprise"); await Clique("Reprendre Morwen"); await Arrive();
        Controle("la partie reprise est la même", M.Aventure.L.Adn == adn && M.Aventure.L.F.Generation == gen && M.Aventure.Lieux.Count == lieux, $"{adn} ADN, génération {gen}, {lieux} lieu(x) ; relu {M.Aventure.L.Adn}, {M.Aventure.L.F.Generation}, {M.Aventure.Lieux.Count}");
        _fin = async () => { await Tape(Key.Escape); await Temps(0.5f); await Clique("Quitter le jeu"); };
    }

    /// <summary>Jeu relancé : la partie quittée doit être là.</summary>
    async Task Reprend()
    {
        if (_quitteCellule)
        {
            var g = Cellule.Gardee.Lit(); Exige("la cellule est gardée sur le disque", g != null, g?.Dit ?? ""); Exige("le jeu relancé propose de reprendre la cellule", await Attend(() => Trouve("Reprendre la cellule") != null, 10)); await Temps(2);
            await RetrouveLaCellule(g.Palier, g.Organites.Count, g.Croissance, g.Adn); return;
        }
        Exige("le jeu relancé propose de reprendre", await Attend(() => Trouve("Reprendre Morwen") != null, 10)); await Temps(2); await Clique("Reprendre Morwen"); await Arrive();
        Controle("la lignée est intacte", M.Aventure.L.F.Generation >= 2 && M.Joueur.Bete != null && Session.Current.Name == "Morwen" && Session.Current.Peinture.Couches.Count > 0, $"génération {M.Aventure.L.F.Generation}, {M.Aventure.L.Adn} ADN, {M.Aventure.L.F.Morts} mort(s)"); await Regarde("reprise");
        // « --quitte-planete[=secondes] » : le jeu se ferme depuis la pause, planète ouverte, au lieu de repasser par le titre.
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--quitte-planete")) is { } q) { if (q.Contains('=')) await Temps(q.Split('=')[1].ToFloat()); _fin = async () => { await Tape(Key.Escape); await Temps(0.5f); await Clique("Quitter le jeu"); }; return; }
        _fin = async () => { await Tape(Key.Escape); await Temps(0.5f); await Clique("Écran titre"); await Attend(() => Trouve("Quitter") != null, 8); await Temps(2); await Clique("Quitter"); };
    }
}
