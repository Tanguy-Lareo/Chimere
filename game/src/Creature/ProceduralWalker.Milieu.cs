using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Marche à six pattes : la vague au pas, le trépied dès que l'allure monte.</summary>
public partial class ProceduralWalker
{
    float _entraxe;   // plus petit écart avant-arrière entre deux paires voisines (m)

    /// <summary>
    /// Décalage d'une patte dans le cycle, à six. Au pas, une vague remonte chaque flanc de l'arrière vers l'avant, un flanc une
    /// demi-foulée après l'autre : une seule patte ou presque quitte le sol. Au trot et au-delà, deux trépieds alternent : avant et
    /// arrière d'un côté avec le milieu de l'autre. Le passage se fait sans à-coup : chaque patte glisse vers sa place.
    /// </summary>
    static float Vague(LegRig leg, float trot)
    {
        float rang = leg.Hind ? 0f : leg.Mediane ? 1f : 2f;
        return rang * Mathf.Lerp(1f / 3f, 0.5f, trot) + (leg.Left ? 0f : 0.5f);
    }

    /// <summary>Les pieds du milieu se posent en dehors des autres : les pattes voisines se croisent sans se prendre l'une dans l'autre.</summary>
    void EcarteMilieu()
    {
        float large = _feet.Where(f => !f.Leg.Mediane).Max(f => Mathf.Abs(f.HomeLocal.X));
        foreach (var f in _feet.Where(f => f.Leg.Mediane))
        {
            var l = f.Leg; var hanche = PartValidator.RelativeTransform(l.Root, _c) * l.Upper.Position;
            // Pas plus loin que la patte ne peut aller en gardant du pli.
            float bas = hanche.Y + l.TipOffset.Y * l.Scale, loin = Mathf.Sqrt(Mathf.Max(0f, Mathf.Pow(0.94f * l.Length, 2) - bas * bas)), x = Mathf.Abs(hanche.X);
            f.HomeLocal.X = l.Mirror * Mathf.Min(Mathf.Max(Mathf.Max(Mathf.Abs(f.HomeLocal.X), Mathf.Min(large, x + 0.45f * l.RestDrop)) + 0.09f * l.RestDrop, Mathf.Abs(f.HomeLocal.X) + l.Voie), x + loin);
        }
        var z = _feet.GroupBy(f => f.Leg.Rang).Select(g => g.Average(f => f.HomeLocal.Z)).OrderBy(v => v).ToArray();
        _entraxe = z.Zip(z.Skip(1), (a, b) => b - a).Min();
    }
}
