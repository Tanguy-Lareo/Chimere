using System.Collections.Generic;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>Annuler et rétablir, pour les pièces comme pour la peinture : une photo de la créature avant chaque changement.</summary>
public partial class Builder
{
    const int MaxPas = 80;
    readonly List<CreatureBlueprint> _passe = new(), _futur = new();
    Button _annule, _retablit;
    bool _nomSaisi;

    public int PasAnnulables => _passe.Count;

    void Note()
    {
        _passe.Add(Blueprint.Clone()); if (_passe.Count > MaxPas) _passe.RemoveAt(0);
        _futur.Clear(); RefreshHistoire();
    }

    /// <summary>Note un changement qui ne passe pas par <see cref="Change"/> ; un réglage continu (« op ») ne compte qu'une fois.</summary>
    void Note(string op) { if (op == null || op != _lastOp) Note(); _lastOp = op; }

    void OublieDernier() { if (_passe.Count > 0) _passe.RemoveAt(_passe.Count - 1); RefreshHistoire(); }

    public void Annule() => Revient(_passe, _futur);
    public void Retablit() => Revient(_futur, _passe);

    void Revient(List<CreatureBlueprint> de, List<CreatureBlueprint> vers)
    {
        if (de.Count == 0 || EnCours != Geste.Aucun || _geste != null) return;
        var bp = de[^1]; de.RemoveAt(de.Count - 1); vers.Add(Blueprint.Clone()); if (_nomSaisi) bp.Name = Blueprint.Name;
        bool memeCorps = Corps(bp) == Corps(Blueprint); if (!memeCorps) SnapshotPrevious();
        Son.SonsInterface.Change(Son.SonsInterface.Pieces(Blueprint), bp);
        Blueprint = bp; _lastOp = null; _couche = -1;
        if (Selected != null && !bp.Parts.ContainsKey(Selected)) Selected = Slots.Base(Selected);
        if (memeCorps) { FinitSoudure(); Creature.Blueprint = bp; ApplySkin(); Repeint(); } else Rebuild(false);
        RefreshAll(); RefreshHistoire();
    }

    /// <summary>Ce qui oblige à reconstruire la créature : tout sauf son nom, sa teinte et sa peinture.</summary>
    static string Corps(CreatureBlueprint bp)
    {
        var c = bp.Clone(); c.Name = ""; c.Peinture.Couches.Clear(); (c.Hue, c.Saturation, c.Value, c.Skin) = (0, 0, 0, "");
        return c.ToJson();
    }

    void RefreshHistoire() { if (_annule == null) return; _annule.Disabled = _passe.Count == 0; _retablit.Disabled = _futur.Count == 0; }
}
