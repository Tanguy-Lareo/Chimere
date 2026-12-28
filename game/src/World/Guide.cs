using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Les premiers pas : une seule chose à faire à la fois, écrite sous les jauges, tant que la lignée ne l'a jamais faite.
/// Rien ne l'impose. Tout se lit dans la partie gardée : reprendre, mourir ou évoluer ne fait rien répéter.
/// </summary>
public partial class Guide : Node
{
    Monde _m; Aventure _a; Label _l; float _t, _soif; string _dit = "";
    /// <summary>Conseil affiché, ou vide.</summary>
    public string Conseil => _dit;

    public void Prepare(Monde m, Aventure a)
    {
        _m = m; _a = a; _soif = m.Survie.Soif; _l = Hud.Texte(16, 1, new Color(0.98f, 0.86f, 0.62f)); _l.AutowrapMode = TextServer.AutowrapMode.WordSmart; _l.CustomMinimumSize = new Vector2(330, 0);
        m.Hud.Jauges.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) }); m.Hud.Jauges.AddChild(_l);
    }

    string Suite()
    {
        var f = _a.L.F; var d = _m.Joueur.Bete?.Stats.Diet; bool M(string x) => d?.Contains(x) == true;
        if (f.Repas == 0) return M("fruit") ? "Trouve un fruit et mange-le   (E)" : M("proie") ? "Attrape une petite proie : clic pour la tuer, E pour la dévorer" : M("poisson") ? "Attrape un poisson : clic pour le tuer, E pour le dévorer" : M("plante_coriace") ? "Trouve une plante coriace et mange-la   (E)" : "";
        if (!f.Bu && !_m.Joueur.Aquatique) return "Bois à une eau douce   (E). La mer ne désaltère pas";
        if (f.Lieux.Count == 0) return "Suis un trait de lumière : quelque chose t’attend à son pied";
        if (f.Victoires + f.Alliees.Count == 0) return "Une bête approche : appelle-la   (C)   ou abats-la. Les deux t’apprennent son corps";
        if (f.Generation < 2) return _a.Distance < Aventure.Pres ? "Tu es au nid : change de corps   (N)" : "Assez d’ADN pour changer : rentre au nid   (N dit où il est)";
        return "";
    }

    public override void _Process(double delta)
    {
        if (_m.Survie is not { } s) return; if (!_a.L.F.Bu && s.Soif > _soif + 0.02f && s.Invite.Contains("boire")) _a.L.F.Bu = true; _soif = s.Soif;
        _t -= (float)delta; if (_t > 0) return; _t = 0.25f; string t = s.Mort ? _dit : Suite();
        if (t != _dit) { _dit = t; _l.Text = t; }
    }
}
