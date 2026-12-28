using Godot;

namespace Chimere.World;

/// <summary>Sous la mer, le bandeau nomme le milieu traversé au lieu du pays.</summary>
public partial class Exploration
{
    Milieu _milieu, _milieuCandidat; float _tMilieu; string _nomMilieu = "";
    /// <summary>Milieu du fond sous la bête quand elle nage en mer ; aucun à terre.</summary>
    public Milieu MilieuSous { get; private set; }
    /// <summary>La bête a quitté la surface : c'est le milieu qui compte.</summary>
    public bool SousLaMer => _milieu != Milieu.Aucun;

    void SuitMilieu(float dt)
    {
        var j = _m.Joueur; string nom = ""; MilieuSous = j.Nage && j.ProfondeurEau > 1.2f ? _g.P.MilieuAt(_g.Ici(j.GlobalPosition), out nom) : Milieu.Aucun;
        // Annoncé une fois sous l'eau, et tant qu'on n'a pas franchement refait surface.
        var m = j.Plonge && (j.Fond > 1f || _milieu != Milieu.Aucun) ? MilieuSous : Milieu.Aucun;
        if (m != _milieuCandidat) { _milieuCandidat = m; _tMilieu = 0; }
        _tMilieu += dt; if (_milieuCandidat == _milieu && nom == _nomMilieu || _tMilieu < (_milieu == Milieu.Aucun ? 0.4f : 1.3f)) return;
        _milieu = _milieuCandidat; _nomMilieu = nom; if (_milieu == Milieu.Aucun) return;
        _m.Hud.AnnonceZone(Planete.NomMilieu(_milieu), nom != "" ? nom : $"{Mathf.RoundToInt(j.ProfondeurEau)} mètres de fond");
    }
}
