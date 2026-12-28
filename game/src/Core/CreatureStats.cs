using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Stats d'une créature calculées à partir de ses fiches (spec §4.4).</summary>
public class CreatureStats
{
    public Dictionary<string, float> Values = new();
    public float Weight, Portance, Voilure;
    /// <summary>Aisance en vol : 1 et plus, la bête s'envole ; de 0,5 à 1, trop lourde, elle plane seulement.</summary>
    public float Aisance => Weight > 0 ? Voilure / Weight : 0f;
    public HashSet<string> Capabilities = new();
    public HashSet<string> Diet = new();
    public Posture Posture;

    public float this[string key] => Values.TryGetValue(key, out var v) ? v : 0f;

    public bool Overloaded => Weight > Portance + 0.001f;

    /// <summary>Multiplicateur de vitesse dû à la surcharge.</summary>
    public float LoadFactor => Overloaded && Weight > 0 ? Mathf.Max(0.4f, Portance / Weight) : 1f;

    public bool Has(string capability) => Capabilities.Contains(capability);

    /// <summary>
    /// Poids d'une pièce selon sa taille. Rapetissée, elle suit son volume ; gonflée, elle s'allège un peu : une tête énorme pèse,
    /// mais n'écrase pas la bête qui la porte.
    /// </summary>
    public static float Masse(float echelle) => Mathf.Pow(echelle, echelle > 1f ? 2.2f : 3f);

    public static CreatureStats Compute(CreatureBlueprint bp)
    {
        var s = new CreatureStats();
        foreach (var k in StatKeys.All) s.Values[k] = 0f;
        var rank = new Dictionary<string, int>();
        foreach (var slot in bp.Keys())
        {
            var entry = bp.Parts[slot];
            var def = PartRegistry.Get(entry.Id);
            if (def == null) continue;
            // Une pièce sans support (bouche sans tête, main sans bras) n'est pas assemblée.
            if (!bp.IsMounted(slot)) continue;
            // Un membre qui ne touche pas le sol ne porte rien et ne fait pas courir.
            bool hanging = Slots.IsLeg(slot) && !entry.Grounded || Slots.IsFoot(slot) && !bp.IsGrounded(Slots.LegOf(slot));
            float sc = entry.Scale;
            int count = Slots.IsPaired(slot) && !bp.IsSingle(slot) ? 2 : 1;
            // Répéter un même genre de détail rapporte de moins en moins : la dixième corne ne protège guère plus.
            float share = 1f;
            if (Slots.IsDetail(slot)) { rank.TryGetValue(Slots.Base(slot), out int n); rank[Slots.Base(slot)] = ++n; share = 1f / n; }
            s.Weight += def.Weight * Masse(sc) * count;
            s.Voilure += def.Voilure * sc * sc;
            foreach (var (k, v) in def.Stats)
            {
                if (hanging && (k == StatKeys.Portance || k == StatKeys.Vitesse || k == StatKeys.Saut)) continue;
                if (k == StatKeys.Portance) s.Portance += v * sc * sc * count;
                // La paire du milieu porte autant que les autres, mais ne pousse guère : elle ajoute peu à la course et au saut.
                else s.Values[k] += v * sc * share * (slot is Slots.Milieu or Slots.PiedMilieu && k is (StatKeys.Vitesse or StatKeys.Saut) ? 0.4f : 1f);
            }
            foreach (var c in def.Capabilities) s.Capabilities.Add(c);
            if (def.Type == PartType.Bouche) foreach (var d in def.Diet) s.Diet.Add(d);
            if (def.Type == PartType.Corps) s.Posture = def.Posture;
        }
        s.Values[StatKeys.Portance] = s.Portance;
        foreach (var k in s.Values.Keys.ToList()) s.Values[k] = Mathf.Max(0f, s.Values[k]);
        return s;
    }
}
