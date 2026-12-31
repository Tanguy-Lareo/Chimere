using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Les premiers pas : une seule chose à faire à la fois, écrite sous les jauges, tant que la lignée ne l'a jamais faite.
/// Ensuite, où aller (Guide.Cap.cs). Rien ne l'impose. Tout se lit dans la partie gardée : reprendre, mourir ou évoluer ne fait rien répéter.
/// </summary>
public partial class Guide : Node
{
    Monde _m; Aventure _a; Label _l; float _t, _soif; string _dit = "";
    /// <summary>Conseil affiché, ou vide.</summary>
    int _formes, _neuves; float _tNeuves;
    public string Conseil => _dit;

    public void Prepare(Monde m, Aventure a)
    {
        _m = m; _a = a; _soif = m.Survie.Soif; _formes = a.L.F.Apprises.Count;   // ce qu'elle a laissé de côté à l'atelier ne se rappelle pas sans cesse
        _l = Hud.Texte(19, 1, new Color(0.98f, 0.86f, 0.62f)); _l.AutowrapMode = TextServer.AutowrapMode.WordSmart; _l.CustomMinimumSize = new Vector2(380, 0);
        m.Hud.Jauges.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) }); m.Hud.Jauges.AddChild(_l);
    }

    /// <summary>Ce qui tue dans l'instant passe avant tout le reste, à tout âge.</summary>
    string Urgence()
    {
        var s = _m.Survie; var j = _m.Joueur;
        if (s.Souffle < s.SouffleMax * 0.45f) return j.Echouee ? "Tu sèches : retourne à l’eau" : j.Plonge ? "Tu étouffes : remonte respirer   (Espace)" : "";
        if (s.SEpuise) return s.Rive is { } rive ? $"Tu t’épuises : regagne la rive, {_a.Cote(rive.p)}" : "Tu t’épuises : regagne la rive, vite";
        // Des deux manques, le plus pressant : à l'agonie de faim, ce n'est pas l'eau qu'il faut chercher.
        float soif = s.Soif / s.SoifMax, faim = s.Faim / s.FaimMax, seuil = _m.Pistes?.FaimSeuil ?? Rythme.FaimAlerte; bool aSoif = soif < (_m.Pistes?.SoifSeuil ?? Rythme.SoifAlerte), aFaim = faim < seuil;
        if (EnRoute) { aSoif &= soif < Rythme.SoifAlerte * 0.8f; aFaim &= faim < Rythme.FaimAlerte * 0.8f; }   // le chemin et le retour sont déjà comptés
        if (aFaim && (!aSoif || (_m.Pistes?.FaimPresse(soif, faim) ?? faim < soif)))
        {
            if (s.Mangeables.Contains("herbe") && s.Invite.Contains("brouter")) return (faim < 0.12f ? "Tu meurs de faim : " : "Tu as faim : ") + "broute   (E)";
            return faim < 0.12f ? "Tu meurs de faim : arrête-toi et flaire" : _m.Pistes?.Vivres != null ? "Rien ne te nourrit par ici : arrête-toi et flaire" : "Tu as faim : arrête-toi et flaire";
        }
        if (aSoif) return (soif < 0.12f ? "Tu meurs de soif : " : soif < Rythme.SoifAlerte ? "Tu as soif : " : "L’eau est loin : ") + (_m.Pistes is { Eau: not null } ? "suis les traces, ou arrête-toi et flaire" : "cherche une eau douce");
        return "";
    }

    string Suite()
    {
        var f = _a.L.F; var d = _m.Joueur.Bete?.Stats.Diet; bool M(string x) => d?.Contains(x) == true;
        if (f.Repas == 0 && _m.Survie.Invite.Contains("Trop haut")) return _m.Joueur.Aisance >= 1f ? "Trop haut : envole-toi jusqu’à lui   (Espace, deux fois)" : "Trop haut pour toi : cherche-en un plus bas, ou tombé à terre";
        if (f.Repas == 0) return M("fruit") ? "Trouve un fruit et mange-le   (E)" : M("proie") ? "Attrape une petite proie : clic pour la tuer, E pour la dévorer" : M("poisson") ? "Attrape un poisson : clic pour le tuer, E pour le dévorer" : M("plante_coriace") ? "Trouve une plante coriace et mange-la   (E)" : "";
        if (!f.Bu && !_m.Joueur.Aquatique) return "Bois à une eau douce   (E). La mer ne désaltère pas";
        // Sous l'eau, les traits de lumière de la terre ne mènent nulle part : on dit où chercher.
        if (f.Lieux.Count == 0 && _m.Joueur.Aquatique) { var g = _m.Globe; var h = g.Ici(_m.Joueur.GlobalPosition); var l = g.P.Lieux.Where(x => x.Marin && !g.Decouverts.Contains(x.Id)).OrderBy(x => x.Dir.DistanceTo(h)).FirstOrDefault(); if (l != null) return $"Quelque chose bat au fond de l’eau, {_a.Ou(l.Dir)}"; }
        if (f.Lieux.Count == 0) return Cap is { Genre: Envie.Lieu, Loin: false } ? Attire() : "Suis un trait de lumière : quelque chose t’attend à son pied";
        if (f.Victoires == 0 && _m.Joueur.Aisance >= 1f && _m.Joueur.EnVol && _m.Sauvages.Betes.Any(b => b.Libre && !b.EnVol && !b.Marine && b.Pos.DistanceTo(_m.Joueur.GlobalPosition) < 30f)) return "Fonds sur elle   (Ctrl)   et frappe en tombant : la vitesse fait la force du coup";
        if (f.Victoires + f.Alliees.Count == 0) return _m.Joueur.Aquatique || _m.Joueur.Aisance >= 1f ? "Approche une bête : appelle-la   (C)   ou abats-la. Les deux t’apprennent son corps" : "Approche une bête à pas de loup   (Ctrl) : appelle-la   (C)   ou abats-la. Les deux t’apprennent son corps";
        if (f.Generation < 2) return _a.AuNid ? "Tu es au nid : change de corps   (N)" : "Assez d’ADN pour changer : rentre au nid   (N dit où il est)";
        // L'ADN gardé fortifie : rien ne presse, sauf quand il y a de quoi changer vraiment.
        int neuves = _a.L.Formes(Session.Current, _formes); if (neuves != _neuves) { _neuves = neuves; _tNeuves = _t1; }
        if (_a.DistanceNid < 400 && neuves >= Rythme.FormesNeuves && (_a.AuNid || _t1 - _tNeuves < 60f || Cap == null)) return _a.AuNid ? "Tu connais des formes plus fortes : change de corps   (N)" : $"Tu connais des formes plus fortes : va les prendre {(_a.Proche == _a.Foyer ? "au nid" : "chez tes alliés")}   (N)";
        return Attire();
    }

    public override void _Process(double delta)
    {
        if (_m.Survie is not { } s) return; if (!_a.L.F.Bu && s.Soif > _soif + 0.02f && s.Invite.Contains("boire")) _a.L.F.Bu = true; _soif = s.Soif;
        _t -= (float)delta; if (_t > 0) return; _t = 0.25f; if (_a.L.F.Repas > 0) SuitCap(0.25f); string u = s.Mort ? "" : Urgence(), t = s.Mort ? _dit : u != "" ? u : Suite(); _l.AddThemeColorOverride("font_color", u != "" ? new Color(1f, 0.55f, 0.42f) : new Color(0.98f, 0.86f, 0.62f));
        if (t != _dit) { _dit = t; _l.Text = t; }
    }
}
