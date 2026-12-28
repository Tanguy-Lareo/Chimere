using Godot;

namespace Chimere.World;

/// <summary>Se nourrir sous l'eau : la profondeur compte autant que la distance, et l'herbe marine se broute.</summary>
public partial class Survie
{
    float _tBroute;

    /// <summary>Distance d'une proie, en tenant compte de la profondeur quand la bête a plongé.</summary>
    float Ecart(Animal a, Vector3 p)
    {
        float plan = new Vector2(a.Pos.X - p.X, a.Pos.Z - p.Z).Length(); if (!_j.Plonge) return a.Prof > 1.2f && a.Aliment == "poisson" && a.Carcasse <= 0 ? plan + a.Prof : plan;
        float bas = p.Y - 0.3f, haut = p.Y + _j.HauteurCorps + 0.3f, dy = Mathf.Max(0, Mathf.Max(bas - a.Pos.Y, a.Pos.Y - haut)); return new Vector2(plan, dy * 1.6f).Length();
    }

    /// <summary>La bête frôle un herbier ou une forêt de varech : il y a de quoi brouter.</summary>
    public bool HerbeMarine => _j.Plonge && _m.Exploration?.MilieuSous is { } m && (m == Milieu.Herbier && _j.ProfondeurEau - _j.Fond < 1.8f + _j.HauteurCorps || m == Milieu.Varech);
}
