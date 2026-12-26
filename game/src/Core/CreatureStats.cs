using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>Stats d'une créature calculées à partir de ses fiches (spec §4.4).</summary>
public class CreatureStats
{
    public Dictionary<string, float> Values = new();
    public float Weight, Portance;
    public HashSet<string> Capabilities = new();
    public HashSet<string> Diet = new();
    public Posture Posture;

    public float this[string key] => Values.TryGetValue(key, out var v) ? v : 0f;

    public bool Overloaded => Weight > Portance + 0.001f;

    /// <summary>Multiplicateur de vitesse dû à la surcharge.</summary>
    public float LoadFactor => Overloaded && Weight > 0 ? Mathf.Max(0.4f, Portance / Weight) : 1f;

    public bool Has(string capability) => Capabilities.Contains(capability);

    public static CreatureStats Compute(CreatureBlueprint bp)
    {
        var s = new CreatureStats();
        foreach (var k in StatKeys.All) s.Values[k] = 0f;
        foreach (var (slot, entry) in bp.Parts)
        {
            var def = PartRegistry.Get(entry.Id);
            if (def == null) continue;
            // Sans tête, bouche, yeux et oreilles ne sont pas assemblés : ils ne comptent pas.
            if (slot is Slots.Bouche or Slots.Yeux or Slots.Oreilles && bp.Def(Slots.Tete) == null) continue;
            // Une extrémité sans membre n'est pas assemblée.
            if (Slots.IsFoot(slot) && bp.Def(Slots.LegOf(slot)) == null) continue;
            // Un membre qui ne touche pas le sol ne porte rien et ne fait pas courir.
            bool hanging = Slots.IsLeg(slot) && !entry.Grounded || Slots.IsFoot(slot) && !bp.IsGrounded(Slots.LegOf(slot));
            float sc = entry.Scale;
            int count = Slots.IsPaired(slot) ? 2 : 1;
            s.Weight += def.Weight * sc * sc * sc * count;
            foreach (var (k, v) in def.Stats)
            {
                if (hanging && (k == StatKeys.Portance || k == StatKeys.Vitesse || k == StatKeys.Saut)) continue;
                if (k == StatKeys.Portance) s.Portance += v * sc * sc * count;
                else s.Values[k] += v * sc;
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
