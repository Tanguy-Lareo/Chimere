using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.Cellule;

/// <summary>Une chose avalée, visible dans le corps tant qu'elle n'est pas digérée.</summary>
public class Bouchee { public Vector2 Place; public float Rayon, Age; public Material Matiere; }

/// <summary>
/// Une cellule vivante, sans rendu : nage, corps mou (24 secteurs reliés par des ressorts), santé, bouche.
/// Coordonnées : plan de jeu (x, y) ; Z n'est non nul que pour les géantes de l'arrière-plan.
/// </summary>
public class Organisme
{
    public const int Secteurs = 24;

    public Espece E; public Plan Plan; public Traits T;
    public Vector2 Pos, Vit; public float Z, Cap, VitCap, R = 1;
    public float Vie = 100, VieMax = 100;
    public Apparence Vue;

    // Corps mou.
    public readonly float[] Anneau = new float[Secteurs]; readonly float[] _v = new float[Secteurs];
    public float Etire = 1, VEtire, Courbe, Traine, Phase, Effort, Morsure, Choc, Roulis;
    public readonly Vector4[] Bras = new Vector4[5]; public readonly Vector2[] ButBras = new Vector2[5];
    public readonly List<Bouchee> Avales = new();

    // Conduite.
    public Vector2 Voulue;                       // direction × intensité (0 à 1)
    public float Elan, Repit, Fuite, TMorsure, Humeur, Souffle = 100;
    public Organisme Cible, Hote; public float AngleHote, Secousse;
    /// <summary>ADN pris au joueur : le tuer le rend.</summary>
    public int AdnVole;
    public bool Mort; public float Age, Graine;
    public bool EstJoueur => E.Conduite == Conduite.Joueur;
    public bool Fond => Z < -1.5f;

    public Vector2 Nez => Vector2.Right.Rotated(Cap);
    public Vector2 Bouche => Pos + Vector2.Right.Rotated(Cap + Plan.AngleBouche) * R * (Mailles.RayonVers(E.Forme, Plan.AngleBouche) * 0.92f);

    public Organisme(Espece e, Plan plan, float r, Vector2 pos, Random rng)
    {
        E = e; Plan = plan; R = r; Pos = pos; T = plan.Calcule(); Graine = (float)rng.NextDouble() * 100; Cap = (float)rng.NextDouble() * Mathf.Tau; Phase = Graine;
        if (!EstJoueur) { T.Vitesse = e.Vitesse; T.Degats = e.Degats; T.Vie = e.Vie * Mathf.Pow(r, 0.8f); T.Maniement = 3f; }
        Vie = VieMax = T.Vie;
    }

    /// <summary>Rayon du contour déformé dans une direction du monde.</summary>
    public float RayonMonde(float angleMonde)
    {
        float a = angleMonde - Cap; return R * Mailles.RayonVers(E.Forme, a) * (1f + Ecart(a));
    }

    public float Ecart(float a)
    {
        float u = Mathf.PosMod(a / Mathf.Tau, 1f) * Secteurs; int i = (int)u; float f = u - i; return Mathf.Lerp(Anneau[i % Secteurs], Anneau[(i + 1) % Secteurs], f);
    }

    /// <summary>Coup sur la membrane : une vitesse d'enfoncement (positive = vers l'intérieur) répartie autour d'une direction du monde.</summary>
    public void Heurte(float angleMonde, float force, float largeur = 0.5f)
    {
        float a = angleMonde - Cap;
        for (int i = 0; i < Secteurs; i++) { float d = Mathf.AngleDifference(a, i * Mathf.Tau / Secteurs) / largeur; _v[i] -= force * 1.35f * Mathf.Exp(-d * d); }
    }

    public void Blesse(float d, float angleMonde) { Vie -= d; Choc = Mathf.Min(1, Choc + 0.35f + d / Mathf.Max(VieMax, 1) * 2f); Heurte(angleMonde, Mathf.Min(7, 2.5f + d * 0.12f), 0.45f); }

    /// <summary>Nage et corps mou. « visc » : 1/s, inverse du temps de réaction de l'eau.</summary>
    public void Bouge(float dt, float visc, Vector2 courant, float allure)
    {
        Age += dt;
        var but = Voulue.LimitLength(1f) * allure; var vRel = Vit - courant;
        Vit += (but - vRel) * Mathf.Min(1f, visc * dt);
        Pos += Vit * dt;
        // Virage : amorti critique vers la direction voulue.
        if (Voulue.LengthSquared() > 0.0025f)
        {
            float e = Mathf.AngleDifference(Cap, Voulue.Angle()), k = T.Maniement;
            VitCap += (e * k * k * 1.4f - VitCap * k * 2.1f) * dt;
        }
        else VitCap *= Mathf.Exp(-3f * dt);
        VitCap = Mathf.Clamp(VitCap, -9f, 9f); Cap = Mathf.PosMod(Cap + VitCap * dt, Mathf.Tau);

        float allant = Mathf.Clamp((Vit - courant).Length() / Mathf.Max(T.Vitesse, 0.1f), 0, 2);
        Effort = Mathf.Lerp(Effort, Mathf.Clamp(Voulue.Length() * 0.7f + allant * 0.3f, 0, 1.2f), 1f - Mathf.Exp(-6f * dt));
        Phase += dt * Mathf.Lerp(2.6f, 13f, Mathf.Clamp(Effort, 0, 1)) * Mathf.Lerp(1.15f, 0.85f, Mathf.Clamp(R - 1f, 0, 1));
        Mou(dt, allant);
        Morsure = Mathf.Max(0, Morsure - dt * 3.2f); Choc = Mathf.Max(0, Choc - dt * 2.2f); TMorsure -= dt; Repit -= dt; Fuite -= dt;
        for (int i = Avales.Count - 1; i >= 0; i--) { Avales[i].Age += dt * 0.34f; Avales[i].Place = Avales[i].Place.Lerp(new Vector2(-0.25f, 0), dt * 0.7f); if (Avales[i].Age >= 1) Avales.RemoveAt(i); }
    }

    void Mou(float dt, float allant)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f)); float h = dt / n;
        Span<float> a = stackalloc float[Secteurs]; const float raideur = 62f, amorti = 4.0f, tension = 46f;
        // Une proie avalée bombe la membrane tant qu'elle n'est pas digérée.
        Span<float> repos = stackalloc float[Secteurs]; repos.Clear();
        foreach (var v in Avales) { float ang = v.Place.Angle(), f = 0.62f * v.Rayon * (1f - v.Age) * Mathf.Min(1, v.Place.Length() * 1.4f); for (int i = 0; i < Secteurs; i++) { float d = Mathf.AngleDifference(ang, i * Mathf.Tau / Secteurs) / 0.55f; repos[i] += f * Mathf.Exp(-d * d); } }
        for (int s = 0; s < n; s++)
        {
            float moy = 0; for (int i = 0; i < Secteurs; i++) moy += Anneau[i]; moy /= Secteurs;
            for (int i = 0; i < Secteurs; i++)
            {
                float vois = Anneau[(i + 1) % Secteurs] + Anneau[(i + Secteurs - 1) % Secteurs] - 2 * Anneau[i];
                a[i] = -raideur * (Anneau[i] - repos[i]) - amorti * _v[i] + tension * vois - 34f * moy;   // le volume se conserve
            }
            for (int i = 0; i < Secteurs; i++) { _v[i] = Mathf.Clamp(_v[i] + a[i] * h, -12, 12); Anneau[i] = Mathf.Clamp(Anneau[i] + _v[i] * h, -0.42f, 0.42f); }
            // Allongement dans l'élan, écrasement au freinage.
            float vise = 1f + Mathf.Clamp((allant - 0.55f) * 0.20f, -0.07f, 0.28f) + 0.03f * Mathf.Sin(Phase);
            VEtire += ((vise - Etire) * 85f - VEtire * 9f) * h; Etire = Mathf.Clamp(Etire + VEtire * h, 0.72f, 1.40f);
        }
        // Onde lente : la membrane n'est jamais immobile.
        for (int i = 0; i < Secteurs; i++) _v[i] += Mathf.Sin(Age * 2.1f + i * 0.79f + Graine) * 0.9f * dt + Mathf.Sin(Age * 3.3f - i * 1.31f) * 0.6f * dt;
        float k = 1f - Mathf.Exp(-5f * dt); Courbe = Mathf.Lerp(Courbe, Mathf.Clamp(-VitCap * 0.24f, -0.8f, 0.8f), k); Traine = Mathf.Lerp(Traine, Mathf.Clamp(-VitCap * 0.20f, -0.9f, 0.9f), k * 0.7f);
        Roulis = 0.30f * Mathf.Sin(Age * 0.55f + Graine) + 0.10f * Mathf.Sin(Age * 1.3f);
        if (E.Forme == Forme.Amibe)
            for (int b = 0; b < Mailles.BoutsAmibe.Length; b++)
            {
                var lent = new Vector2(Mathf.Sin(Age * 0.62f + b * 1.9f + Graine), Mathf.Cos(Age * 0.47f + b * 2.6f + Graine)) * 0.34f;
                var c = new Vector2(Bras[b].X, Bras[b].Y).Lerp(ButBras[b] + lent, 1f - Mathf.Exp(-2.6f * dt)); Bras[b] = new Vector4(c.X, c.Y, 0.25f * Mathf.Sin(Age * 0.8f + b), 0);
            }
    }

    /// <summary>Avale une chose entière : elle entre par la bouche et se dissout au fil des secondes.</summary>
    public void Gobe(float rayon, Material m)
    {
        float a = Plan.AngleBouche; var d = Vector2.Right.Rotated(a);
        Avales.Add(new Bouchee { Place = d * Mailles.RayonVers(E.Forme, a) * 0.55f, Rayon = Mathf.Min(0.42f, rayon / R * 0.85f), Matiere = m }); if (Avales.Count > 5) Avales.RemoveAt(0);
        Heurte(Cap + a, -Mathf.Clamp(rayon / R * 7f, 1.2f, 4.5f), 0.55f); Morsure = 1;
    }

    /// <summary>Changement d'échelle : tout rétrécit autour d'un point.</summary>
    public void Echelle(Vector2 centre, float k) { Pos = centre + (Pos - centre) * k; Vit *= k; R *= k; Z *= k; }

    public bool Fini => float.IsFinite(Pos.X) && float.IsFinite(Pos.Y) && float.IsFinite(Vit.X) && float.IsFinite(Vit.Y) && float.IsFinite(Cap) && float.IsFinite(R) && float.IsFinite(Vie) && float.IsFinite(Anneau[0]) && float.IsFinite(Etire);
}
