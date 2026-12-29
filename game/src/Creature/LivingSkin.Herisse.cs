using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Ce qui se dresse sur la peau : crinière, échine, plumes du cou, tuiles d'une carapace. Chaque mèche porte, dans UV2.x, de combien
/// (m) chacun de ses points s'écarte du corps une fois hérissé : rien à la racine, tout à la pointe. Le shader de peau fait le reste.
/// </summary>
public partial class LivingSkin
{
    /// <summary>Hauteur que prennent les plus grandes mèches une fois dressées (m) ; proche de 0 : la bête n'a rien à hérisser.</summary>
    public float Relief { get; private set; }
    float _herisse;

    /// <summary>Hérisse le pelage, de 0 (couché) à 1.</summary>
    public void Herisse(float k)
    {
        if (Relief <= 0f || Mathf.Abs(k - _herisse) < 0.004f && (k > 0f || _herisse == 0f)) return;
        _herisse = k; _c.SkinMaterial.SetShaderParameter("herisse", k);
        _c.SkinMaterial.SetShaderParameter("echine", Mathf.Min(_hind.Y, _front.Y));
    }

    /// <summary>Note le soulèvement de chaque mèche. Calcul pur : tourne hors du fil du jeu.</summary>
    void Prepare(Part p)
    {
        string slot = p.Key.EndsWith("_R") ? p.Key[..^2] : p.Key;
        if (p.Kind == SoftNormals.Matter.Plume ? slot is not (Slots.Corps or Slots.Cou or Slots.Tete) : p.Kind != SoftNormals.Matter.Poil) return;
        if (Slots.IsLeg(slot) || p.P2 != null) return;   // une aile ne se hérisse pas : elle s'ouvre
        p.U2 = new Vector2[p.P.Length];
        var grandes = new System.Collections.Generic.List<(Aabb boite, float aire, float z0, float z1, float h)>();
        foreach (var (b, boite) in Pieces(p.P).Select(b => (b, boite: Boite(p.P, b))).OrderByDescending(x => x.boite.Size.LengthSquared()))
        {
            float a0 = float.MaxValue, a1 = float.MinValue, z0 = boite.Position.Z, z1 = boite.End.Z, aire = boite.Size.LengthSquared();
            foreach (int t in b) for (int j = 3 * t; j < 3 * t + 3; j++) { a0 = Mathf.Min(a0, p.C[j].A); a1 = Mathf.Max(a1, p.C[j].A); }
            // Une mèche dit elle-même où est sa pointe ; une tuile, d'une seule valeur, tient par l'avant.
            bool tuile = a1 - a0 < 0.2f; float h;
            // Liseré ou nervure posés sur une tuile : ils se lèvent avec elle.
            if (tuile && grandes.FirstOrDefault(g => aire < 0.6f * g.aire && g.boite.Encloses(boite)) is { h: > 0f } sous) (z0, z1, h) = (sous.z0, sous.z1, sous.h);
            else
            {
                Vector3 racine = default, pointe = default; int nr = 0, np = 0;
                foreach (int t in b) for (int j = 3 * t; j < 3 * t + 3; j++) { float f = Loin(j); if (f < 0.25f) { racine += p.P[j]; nr++; } else if (f > 0.75f) { pointe += p.P[j]; np++; } }
                if (nr == 0 || np == 0) continue;
                h = Mathf.Min(0.24f, (tuile ? 0.42f : 0.62f) * (pointe / np - racine / nr).Length());
                if (tuile) grandes.Add((boite.Grow(0.015f), aire, z0, z1, h));
            }
            foreach (int t in b) for (int j = 3 * t; j < 3 * t + 3; j++) p.U2[j] = new Vector2(h * Mathf.Clamp(Loin(j), 0f, 1.1f), 0);

            float Loin(int j) => tuile ? (z1 - p.P[j].Z) / Mathf.Max(0.01f, z1 - z0) : (p.C[j].A - a0) / (a1 - a0);
        }
    }

    static Aabb Boite(Vector3[] p, int[] tri)
    {
        var a = new Aabb(p[3 * tri[0]], Vector3.Zero);
        foreach (int t in tri) for (int j = 0; j < 3; j++) a = a.Expand(p[3 * t + j]);
        return a;
    }

    /// <summary>Le quart des mèches les plus hautes donne la mesure : une touffe isolée ne fait pas une crinière.</summary>
    void MesureRelief(System.Collections.Generic.IEnumerable<Part> parts)
    {
        var h = parts.Where(p => p.Kind >= SoftNormals.Matter.Poil && p.U2 != null).SelectMany(p => p.U2.Select(u => u.X)).Where(x => x > 0.01f).OrderByDescending(x => x).ToArray();
        Relief = h.Length < 60 ? 0f : h[h.Length / 4];
    }
}
