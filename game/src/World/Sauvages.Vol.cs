using Godot;
using System.Linq;

namespace Chimere.World;

public partial class Sauvage
{
    /// <summary>Hauteur visée au-dessus du sol (0 : à terre), et vitesse verticale.</summary>
    public float Haut, Monte; public bool EnVol; /// <summary>Après son coup, ou touchée en l'air, elle reste au sol ce temps-là : c'est le moment de riposter.</summary>
    public float TPose; public float TVol, Roulis, Tangage;
    /// <summary>Ses ailes la portent.</summary>
    public bool Ailee => C.Wings.Count > 0 && E.Stats.Aisance >= 1f;
    public float VitVol => Mathf.Clamp(Course * 1.55f, 9f, 17f);
}

/// <summary>
/// Vol des bêtes sauvages : rondes au-dessus du nid, fuite par les airs, piqué sur la proie, puis remontée. L'alliée ailée suit
/// le joueur dans le ciel.
/// </summary>
public partial class Sauvages
{
    /// <summary>Écart de hauteur au-delà duquel une gueule n'atteint plus rien.</summary>
    const float Atteinte = 2.4f;

    /// <summary>Le joueur est hors d'atteinte de cette bête : trop haut pour celles qui marchent, ou sous l'eau.</summary>
    bool HorsPortee(Sauvage s) => _g.Separe(s.Pos + Vector3.Up * 0.5f, _j.GlobalPosition + Vector3.Up * 0.5f) || (s.Marine ? !_j.Nage : _j.Aquatique && !_j.Echouee || _j.Plonge && _j.Fond > 1f || _j.EnVol && _j.Altitude > 3.2f && !s.Ailee);
    /// <summary>L'une n'est pas au dehors quand l'autre est au fond d'une montagne : vues de dessus, elles se toucheraient.</summary>
    public bool Joignable(Sauvage a, Sauvage b) => a.Dessous == b.Dessous || !_g.Separe(a.Pos + Vector3.Up * 0.5f, b.Pos + Vector3.Up * 0.5f);
    /// <summary>Dans une pente, la gueule atteint plus haut et plus bas : l'écart permis suit la distance et la taille.</summary>
    float Ecart(Sauvage s, float d) => s.Joueur ? Atteinte : Mathf.Max(Atteinte, Mathf.Max(0.95f * d, s.C.StandHeight));
    /// <summary>Hors d'atteinte : dans les airs, sous l'eau, ou à pied sec pour une bête marine.</summary>
    bool TropHaut(Sauvage s, Sauvage proie) => s.Marine ? !proie.Marine && _g.Emerge(proie.Pos.X, proie.Pos.Z) > -1.2f : proie.Marine || !Joignable(s, proie) || proie.EnVol && !s.Ailee && proie.Pos.Y - s.Pos.Y > Atteinte;

    /// <summary>Hauteur de vol voulue selon ce que fait la bête ; règle aussi sa route quand elle plane.</summary>
    void Envole(Sauvage s, ref Vector3 voulu, ref float allure, float dt)
    {
        if (!s.Ailee || s.Dessous && !s.EnVol) { s.Haut = 0; return; }
        // Le grand prédateur charge au sol, sauf contre une proie qui vole.
        if (s.E.Unique && s.Etat is Etat.Traque or Etat.Attaque && !(s.Joueur && _j.EnVol)) { if (!s.EnVol) { s.Haut = 0; return; } s.TPose = 1f; }
        float sol = Mathf.Max(_g.HeightAt(s.Pos.X, s.Pos.Z, s.Pos.Y + 0.5f), _g.Eau(s.Pos.X, s.Pos.Z)), v = s.VitVol, h = 0;
        switch (s.Etat)
        {
            case Etat.Plane:
                // Une ronde large autour du nid, qui monte et descend lentement.
                var c = Place(s.Nid) - s.Pos; c.Y = 0; float r = 17f + (s.Nid.Id * 7 + Betes.IndexOf(s) * 5) % 12, d = Mathf.Max(0.1f, c.Length()); var vers = c / d;
                voulu = new Vector3(vers.Z, 0, -vers.X) * s.Sens + vers * Mathf.Clamp((d - r) / 9f, -1f, 2.5f); allure = v * 0.6f; h = 15f + r * 0.35f + 3.5f * Mathf.Sin(s.Age * 0.17f + r);
                break;
            case Etat.Fuit: h = 11f; allure = v; break;
            case Etat.Rentre: if (Plat(s.But, s.Pos) is var l && l > 12f) { h = Mathf.Min(9f, l * 0.5f); allure = v * 0.6f; } break;
            case Etat.Traque or Etat.Attaque:
                if (Cible(s) is not { } p) break;
                float loin = Plat(p, s.Pos), dessus = Mathf.Max(0, p.Y - sol);
                // Elle approche de haut, pique, frappe, puis reprend de l'altitude avant d'y revenir.
                if (s.TPose > 0) { h = 0; if (s.EnVol) { voulu = Vector3.Zero; allure = 0; } else allure = Mathf.Min(allure, s.Marche); }
                // Le temps du coup, elle accompagne sa cible : remonter déjà ferait mordre dans le vide.
                else if (s.EnVol && s.C.Walker.Striking) { h = Mathf.Max(dessus, 0.35f); allure = Mathf.Min(v, (s.Joueur ? _j.VitesseSol : s.Bete?.Vitesse ?? s.Proie?.Vitesse ?? 0) + Mathf.Max(0, loin - Portee(s) * 0.7f) * 4f); }
                else if (s.TCoup > 0.5f && (s.EnVol || s.Joueur)) { h = dessus + 5.5f; voulu = new Vector3(Mathf.Sin(s.Cap + 0.5f * s.Sens), 0, Mathf.Cos(s.Cap + 0.5f * s.Sens)); allure = v * 0.7f; }
                else if (loin > 13f || !s.EnVol && (dessus > 2f || loin > 5f)) { h = dessus + 9f; allure = v * 0.8f; }
                else { h = s.EnVol ? Mathf.Max(dessus, 0.35f) : dessus; if (s.EnVol) allure = Mathf.Max(allure, loin > 3f ? v : Mathf.Min(v, 2.5f + (s.Joueur ? _j.VitesseSol : s.Bete?.Vitesse ?? s.Proie?.Vitesse ?? 0))); }
                break;
            case Etat.Suit:
                float dj = Plat(_j.GlobalPosition, s.Pos);
                if (_j.EnVol) { h = Mathf.Max(3f, _j.Altitude + 1.2f); allure = Mathf.Clamp((dj - 4f - _j.Longueur) * 1.4f, 3f, v * 1.15f); }
                else if (dj > 22f) { h = 6f; allure = v; }
                break;
        }
        // On ne se pose pas sur l'eau : elle rejoint la rive.
        if (h < 1f && s.EnVol && _g.Emerge(s.Pos.X, s.Pos.Z) < -s.C.StandHeight * 0.4f) 
        {
            // Mais une rivière n'arrête pas un piqué : elle la passe en rasant l'eau si sa proie est au sec.
            if (s.Etat is Etat.Traque or Etat.Attaque && s.TPose <= 0 && Cible(s) is { } sec && _g.Emerge(sec.X, sec.Z) > -0.1f) h = Mathf.Max(h, 1.1f);
            else { h = 4f; voulu = Place(s.Nid) - s.Pos; allure = v * 0.6f; }
        }
        s.Haut = h;
    }

    void Plane(Sauvage s, Vector3 voulu, float allure, float dt)
    {
        s.TVol += dt; voulu.Y = 0; float v = s.VitVol;
        float sol = Mathf.Max(_g.HeightAt(s.Pos.X, s.Pos.Z, s.Pos.Y + 0.5f), _g.Eau(s.Pos.X, s.Pos.Z)), alt = s.Pos.Y - sol; bool pique = s.Etat is Etat.Traque or Etat.Attaque && s.Haut < 2f && alt > 2f;
        // Sans but, elle descend en spirale ; près du sol, elle ralentit et se pose.
        float cap = s.Cap; if (allure > 0.05f && voulu.LengthSquared() > 1e-4f) cap = Mathf.Atan2(voulu.X, voulu.Z); else { cap += 0.55f * s.Sens; allure = Mathf.Clamp(alt * 0.9f, 0.4f, v * 0.45f); }
        // Un arbre, une paroi : elle passe par-dessus.
        s.TRayon -= dt; s.TDevie -= dt; var avant = new Vector3(Mathf.Sin(s.Cap), 0, Mathf.Cos(s.Cap));
        if (s.TRayon <= 0)
        {
            s.TRayon = 0.2f; var o = s.Pos + Vector3.Up * s.C.StandHeight; using var hit = Rayon.Lance(GetWorld3D().DirectSpaceState, o, o + avant * (1.5f + s.Vitesse * 0.9f));
            if (hit.Count > 0 && hit["normal"].AsVector3().Y < 0.7f && s.Haut > 0.5f) s.TDevie = 0.9f;
        }
        float devant = Mathf.Max(sol, Mathf.Max(_g.HeightAt(s.Pos.X + avant.X * s.Vitesse, s.Pos.Z + avant.Z * s.Vitesse, s.Pos.Y + 0.5f), 0f + _g.Eau(s.Pos.X, s.Pos.Z)));
        float but = (s.Haut > 1f ? devant : sol) + s.Haut + (s.TDevie > 0 ? 6f : 0f), e = but - s.Pos.Y;
        float vy = Mathf.Clamp(e * 1.3f, pique ? -13f : -4.2f, 4.6f * Mathf.Min(1.3f, s.E.Stats.Aisance)); if (alt < 2.5f && vy < 0 && !pique) vy = Mathf.Max(vy, -1.7f);
        s.Monte = Mathf.MoveToward(s.Monte, vy, (pique ? 22f : 10f) * dt);
        float tour = Mathf.Clamp(2.6f - s.C.BodyLength * 0.25f, 1.1f, 2.4f) * (s.Vitesse < 4f ? 1.6f : 1f), a = Mathf.AngleDifference(s.Cap, cap), vire = Mathf.Clamp(a * 2.6f, -tour, tour); s.Cap += vire * dt;
        s.Vitesse = Mathf.MoveToward(s.Vitesse, allure * Mathf.Max(0.55f, Mathf.Cos(a)), 7f * dt);
        s.Pos += new Vector3(Mathf.Sin(s.Cap), 0, Mathf.Cos(s.Cap)) * s.Vitesse * dt + Vector3.Up * s.Monte * dt + s.Recul * dt; s.Recul *= Mathf.Exp(-6f * dt);
        sol = Mathf.Max(_g.HeightAt(s.Pos.X, s.Pos.Z, s.Pos.Y + 0.5f), _g.Eau(s.Pos.X, s.Pos.Z)); if (s.Pos.Y < sol) { s.Pos.Y = sol; s.Monte = Mathf.Max(0, s.Monte); }
        if (s.Haut < 1f && s.Pos.Y - sol < 0.08f && s.TVol > 0.6f) { s.EnVol = false; s.Monte = 0; }
        float k = 1f - Mathf.Exp(-4.5f * dt); s.Tangage = Mathf.Lerp(s.Tangage, Mathf.Clamp(-s.Monte / Mathf.Max(6f, s.Vitesse), -0.5f, 0.9f) * 0.8f, k); s.Roulis = Mathf.Lerp(s.Roulis, Mathf.Clamp(-vire * s.Vitesse * 0.075f, -0.85f, 0.85f), k);
        var w = s.C.Walker; w.Animated = true; w.Every = Plat(s.Pos, _j.GlobalPosition) < 60f ? 1 : 2; w.Airborne = w.Flying = s.EnVol;
        // Elle bat pour monter ou se poser, plane le reste du temps, avec quelques coups d'aile de loin en loin.
        w.Flap = !s.EnVol || pique ? 0f : s.Monte > 0.8f ? 1f : alt < 3f ? 0.7f : s.Vitesse > v * 0.8f ? 0.75f : Mathf.PosMod(s.Age * 0.21f + s.Rayon * 9f, 1f) < 0.22f ? 0.7f : 0f;
        Oriente(s);
    }

    /// <summary>Tangage et roulis autour du milieu du corps.</summary>
    internal void Oriente(Sauvage s)
    {
        var cap = new Basis(Vector3.Up, s.Cap); var pose = cap * new Basis(Vector3.Right, s.Tangage) * new Basis(Vector3.Back, s.Roulis); var milieu = Vector3.Up * s.C.StandHeight;
        s.C.GlobalTransform = new Transform3D(pose, s.Pos + cap * milieu - pose * milieu); s.Corps.GlobalTransform = new Transform3D(cap, s.Pos);
    }

    /// <summary>Quitte le sol, ou y revient, selon la hauteur voulue. Rend vrai tant que l'air la porte.</summary>
    static bool SEnvole(Sauvage s)
    {
        if (!s.EnVol && s.Haut > 1.5f) { s.EnVol = true; s.TVol = 0; s.Monte = Mathf.Max(s.Monte, 3.5f); }
        if (s.EnVol) return true;
        if (s.C.Walker.Flying) { s.C.Walker.Flying = s.C.Walker.Airborne = false; s.C.Walker.Flap = 0; }
        return false;
    }
}
