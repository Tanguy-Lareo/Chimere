using Godot;

namespace Chimere.World;

public partial class Sauvage
{
    /// <summary>Elle vit dans l'eau et n'en sort pas.</summary>
    public bool Marine => C.Aquatique;
    /// <summary>Elle marche sur le fond (homard) et ne nage que pour atteindre une proie au-dessus d'elle.</summary>
    public bool DeFond => C.Aquatique && C.Legs.Count > 0 && C.Stats.Has("fond");
}

/// <summary>
/// Bêtes marines sauvages : elles croisent sans jamais s'arrêter, à toutes les profondeurs, chassent le poisson et tout ce qui
/// entre dans l'eau. Celle qui chasse à la surface monte du fond.
/// </summary>
public partial class Sauvages
{
    /// <summary>Assez d'eau sous elle pour nager.</summary>
    bool PasseMer(Sauvage s, Vector3 p) => -_g.Emerge(p.X, p.Z) > Mathf.Max(1.5f, s.C.StandHeight + 0.9f);

    void Croise(Sauvage s, Vector3 voulu, float allure, float dt)
    {
        voulu.Y = 0; float sol = _g.HeightAt(s.Pos.X, s.Pos.Z), eau = _g.Eau(s.Pos.X, s.Pos.Z), bas = s.DeFond ? sol : sol + 0.25f, haut = Mathf.Max(bas, eau - s.C.StandHeight * 1.25f);
        // Hauteur voulue entre le fond et la surface.
        float y = Mathf.Lerp(bas, haut, 0.45f + 0.38f * Mathf.Sin(s.Age * 0.06f + s.Rayon * 11f + s.Nid.Id));
        switch (s.Etat)
        {
            case Etat.Fuit: y = Mathf.Lerp(bas, haut, 0.25f); break;
            case Etat.Suit: y = _j.GlobalPosition.Y; break;
            case Etat.Mange when s.Bete != null: y = s.Bete.Pos.Y + 0.1f; break;
            case Etat.Traque or Etat.Attaque: if (Cible(s) is { } c) y = Mathf.Lerp(c.Y, Mathf.Lerp(bas, c.Y, 0.35f), Mathf.Clamp((Plat(c, s.Pos) - 5f) / 9f, 0, 1)); break;
        }
        y = Mathf.Clamp(y, bas, haut);
        if (s.DeFond && !(s.Etat is Etat.Traque or Etat.Attaque or Etat.Suit && y > sol + 1.2f)) y = bas;
        else if (s.DeFond && s.Etat != Etat.Suit) y = Mathf.Min(y, sol + 3f);   // elle bondit du fond, elle ne chasse pas en pleine eau
        bool marche = s.DeFond && y <= bas && s.Pos.Y - sol < 0.6f;   // le pied sur le fond : elle suit le relief au lieu de flotter au-dessus
        // Un squale à l'arrêt coule : sans but, elle tourne lentement.
        float cap = s.Cap; if (allure > 0.05f && voulu.LengthSquared() > 1e-4f) cap = Mathf.Atan2(voulu.X, voulu.Z); else if (!marche && s.Etat is Etat.Repos or Etat.Erre or Etat.Rentre or Etat.Mange) { cap += 0.5f * s.Sens; allure = s.Marche * 0.55f; }
        bool trouve = false;
        for (int k = 0; k < 13; k++)
        {
            float a = cap + (k + 1) / 2 * (k % 2 == 0 ? 0.45f : -0.45f) * s.Sens; if (!PasseMer(s, s.Pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (1.6f + s.C.BodyLength * 0.5f + s.Vitesse * 0.5f))) continue;
            cap = a; trouve = true; break;
        }
        if (!trouve) { allure *= 0.3f; if (s.Etat is Etat.Erre) s.T = 0; }
        float tour = Mathf.Clamp(3.1f - s.C.BodyLength * 0.3f, 1.2f, 3f), e = Mathf.AngleDifference(s.Cap, cap), vire = Mathf.Clamp(e * 3f, -tour, tour); s.Cap += vire * dt;
        s.Vitesse = Mathf.MoveToward(s.Vitesse, allure * s.Vif * Mathf.Max(0.35f, Mathf.Cos(e)), 4.5f * dt);
        float pousse = Mathf.Clamp((y - s.Pos.Y) * 1.4f, -1f, 1f) * Mathf.Max(0.7f, s.Vitesse * 0.6f); s.Monte = Mathf.MoveToward(s.Monte, pousse, 5f * dt);
        var n = s.Pos + new Vector3(Mathf.Sin(s.Cap), 0, Mathf.Cos(s.Cap)) * s.Vitesse * dt + s.Recul * dt; s.Recul *= Mathf.Exp(-4f * dt);
        foreach (var o in Betes) { if (o == s || !o.Vivante) continue; var d = n - o.Pos; float l = d.Length(), min = s.Rayon + o.Rayon + 0.3f; if (l < min && l > 0.01f && o != s.Bete) n += d / l * Mathf.Min(min - l, 1.5f * dt); }
        if (PasseMer(s, n) || !PasseMer(s, s.Pos)) { s.Pos.X = n.X; s.Pos.Z = n.Z; } else s.Vitesse *= 0.7f;
        s.Pos.Y = Mathf.Clamp(s.Pos.Y + s.Monte * dt, bas, haut);
        if (marche) { sol = _g.HeightAt(s.Pos.X, s.Pos.Z); s.Pos.Y = s.Pos.Y > sol ? Mathf.MoveToward(s.Pos.Y, sol, 2.5f * dt) : sol; s.Monte = 0; vire = 0; }
        float g = 1f - Mathf.Exp(-4f * dt); s.Tangage = Mathf.Lerp(s.Tangage, Mathf.Clamp(Mathf.Atan2(-s.Monte, Mathf.Max(1.2f, s.Vitesse)), -0.9f, 0.9f) * 0.85f, g); s.Roulis = Mathf.Lerp(s.Roulis, Mathf.Clamp(-vire * s.Vitesse * 0.06f, -0.5f, 0.5f), g);
        var w = s.C.Walker; float vu = Plat(s.Pos, _j.GlobalPosition); w.Swimming = !marche; w.Gouverne = Mathf.Clamp(s.Monte, -1f, 1f); w.Animated = vu < 70f; w.Every = vu < 30f || w.Striking ? 1 : 2;
        Oriente(s);
    }
}
