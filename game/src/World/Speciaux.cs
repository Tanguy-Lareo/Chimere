using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Repère plan posé sur la sphère autour d'une direction ; exactement réversible.</summary>
public readonly struct Plan
{
    public readonly Vector3 Dir, X, Z; public readonly float R;
    public Plan(Vector3 dir, float rayon) { Dir = dir; R = rayon; var b = Planete.Base(dir); X = b.X; Z = b.Z; }
    public Vector2 Vers(Vector3 d) => new(d.Dot(X) * R, d.Dot(Z) * R);
    public Vector3 De(Vector2 p) { float x = p.X / R, z = p.Y / R; return (X * x + Z * z + Dir * Mathf.Sqrt(Mathf.Max(0, 1 - x * x - z * z))).Normalized(); }
}

/// <summary>Étendue plate et brûlante : lac de lave ou bassin d'eau bouillante.</summary>
public class Nappe
{
    public Plan Plan; public float Rayon, Niveau, Creux; public int Graine; public bool Lave, Cratere;
    /// <summary>Couleurs du bassin : 0 = bleu profond, 1 = émeraude.</summary>
    public float Teinte;
    /// <summary>Distance du centre à la rive dans une direction du plan.</summary>
    public float Rive(float c, float s) => Rayon * (1f + (Cratere ? 0.08f : 0.24f) * Bruit.Perlin(c * 1.5f + 9.3f, s * 1.5f, Graine) + 0.07f * Bruit.Perlin(c * 3.6f, s * 3.6f + 4.1f, Graine + 1));
    /// <summary>Distance signée à la rive (m), négative au-dessus de la nappe.</summary>
    public float Ecart(Vector2 p) { float l = p.Length(); return l < 0.05f ? -Rayon : l - Rive(p.X / l, p.Y / l); }
}

/// <summary>Coulée de lave : une ligne qui descend du cratère vers un lac.</summary>
public class Coulee
{
    public Plan Plan; public readonly List<Vector2> P = new(); public readonly List<float> S = new(), L = new();
    public Vector2 Milieu; public float Portee;

    public void Ferme()
    {
        Milieu = Vector2.Zero; foreach (var p in P) Milieu += p; Milieu /= P.Count;
        Portee = P.Max(p => p.DistanceTo(Milieu)) + 16f;
    }
    /// <summary>Distance signée au bord (m) ; niveau de la lave à cet endroit.</summary>
    public float Ecart(Vector2 q, out float niveau)
    {
        niveau = 0; float mieux = 99f;
        if (q.DistanceSquaredTo(Milieu) > Portee * Portee) return mieux;
        for (int i = 0; i + 1 < P.Count; i++)
        {
            var a = P[i]; var v = P[i + 1] - a; float t = Mathf.Clamp((q - a).Dot(v) / v.LengthSquared(), 0, 1), e = q.DistanceTo(a + v * t) - Mathf.Lerp(L[i], L[i + 1], t);
            if (e < mieux) { mieux = e; niveau = Mathf.Lerp(S[i], S[i + 1], t); }
        }
        return mieux;
    }
}

/// <summary>Cône volcanique, à même le relief. Éteint : ni lave ni panache.</summary>
public class Volcan { public Plan Plan; public float R, H, Rc, Plaine; public int Graine; public bool Actif; }

/// <summary>Geyser : calme, puis annonce, puis jaillit. <see cref="Danger"/> : rayon brûlant pendant le jet.</summary>
public class Geyser { public Vector3 Dir; public float Danger = 3.4f, Haut, Periode, Duree, Phase, Altitude; public const float Annonce = 3.4f; }

/// <summary>Fumerolle : un filet de vapeur ou de fumée au ras du sol, sans danger.</summary>
public class Fumerolle { public Vector3 Dir; public float Force, Altitude; public bool Sombre; }

/// <summary>Une région spéciale et tout ce qui s'y trouve de remarquable.</summary>
public class Contree
{
    public int Region; public Zone Zone; public Plan Plan; public float Portee;
    public readonly List<Volcan> Volcans = new(); public readonly List<Nappe> Nappes = new(); public readonly List<Coulee> Coulees = new();
    public readonly List<Geyser> Geysers = new(); public readonly List<Fumerolle> Fumerolles = new();
    /// <summary>Ce point peut-il toucher quelque chose de la contrée ?</summary>
    public bool Proche(Vector3 d) => d.DistanceSquaredTo(Plan.Dir) * Plan.R * Plan.R < Portee * Portee;
}

/// <summary>
/// Biomes spéciaux d'une planète : terres de feu, champs de soufre, forêt de cristal, terres foudroyées. Rares, toujours
/// présents, plus nombreux sur un monde étrange, jamais au départ. Volcans, coulées, bassins et geysers sont des formes
/// exactes : le relief, l'affichage et les dangers lisent la même définition.
/// </summary>
public partial class Planete
{
    public readonly List<Contree> Contrees = new();

    static Vector2 IdealSpecial(Zone z) => z switch { Zone.Feu => new(0.80f, 0.20f), Zone.Soufre => new(0.62f, 0.45f), Zone.Cristal => new(0.25f, 0.35f), _ => new(0.45f, 0.72f) };

    /// <summary>Attribue les régions spéciales, une fois chaque biome de base servi.</summary>
    void ChoisitSpeciales(int[] compte)
    {
        var r = new Random(_g ^ 0x7E57); int k = Regions.Count, reste = (int)((k - Biomes.NbBase) * 0.62f); float pas = 3.5f / Mathf.Sqrt(k);
        var veut = Biomes.Speciaux.Select(_ => 1 + (int)(Param.Etrangete * k / 24f + (float)r.NextDouble())).ToArray();
        // Submersion moyenne alentour : ces pays demandent de la place à terre.
        float Large(Region q) { var pl = new Plan(q.Dir, Rayon); float s = 0; for (int i = 0; i < 16; i++) { float a = i * 2.4f; s += Mer(pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (30 + 10 * i))); } return s / 16; }
        var large = Regions.Select(Large).ToArray();
        for (int tour = 0; tour < 6; tour++) for (int i = 0; i < veut.Length; i++)
        {
            if (tour >= veut[i] || reste <= 0) continue;
            var z = Biomes.Speciaux[i]; var id = IdealSpecial(z); int mieux = -1; float note = 1e9f;
            for (int j = 0; j < k; j++)
            {
                var q = Regions[j]; if ((int)q.Zone >= 0) continue;
                float n = large[j] * 4f + 0.55f * new Vector2(q.Chaud - id.X, (q.Humide - id.Y) * 0.8f).Length() + 0.12f * (float)r.NextDouble();
                foreach (var o in Regions)
                {
                    float d = o == q ? 9f : o.Dir.DistanceTo(q.Dir) / pas;
                    if (d > 1.5f) continue;
                    if (o.Zone == z) n += 0.35f;                                                          // la même merveille, mais ailleurs
                    if ((z, o.Zone) is (Zone.Soufre, Zone.Feu)) n -= 0.22f;                                 // le soufre naît près des volcans
                    if ((z, o.Zone) is (Zone.Cristal, Zone.Feu) or (Zone.Foudre, Zone.Cristal)) n += 0.15f;
                }
                if (n < note) { note = n; mieux = j; }
            }
            if (mieux < 0) return;
            Regions[mieux].Zone = z; compte[(int)z]++; reste--;
        }
    }

    // ---------- Volcans, coulées, bassins, geysers ----------

    float PartDe(Vector3 d, Zone z) { Span<float> w = stackalloc float[Biomes.Nb]; Poids(d, w, out _); return w[(int)z]; }

    void PlaceSpeciaux()
    {
        for (int i = 0; i < Regions.Count; i++)
        {
            var q = Regions[i]; if (!Biomes.Special(q.Zone)) continue;
            var c = new Contree { Region = i, Zone = q.Zone, Plan = new Plan(q.Dir, Rayon), Portee = 300f }; Contrees.Add(c);
            var r = new Random(_g * 193 + i * 7919);
            if (q.Zone == Zone.Feu) PlaceFeu(c, r);
            if (q.Zone == Zone.Soufre) PlaceSoufre(c, r);
        }
    }

    static float Entre(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static Vector2 Polaire(float a, float l) => new(Mathf.Cos(a) * l, Mathf.Sin(a) * l);

    /// <summary>Tout le tour d'un disque est-il au cœur du biome et hors de l'eau ? Rend la plus petite part.</summary>
    float Coeur(Plan pl, Vector2 p, float rayon, Zone z)
    {
        float m = 1;
        for (int i = 0; i < 8; i++) { var d = pl.De(p + Polaire(i * 0.7854f, rayon)); m = Mathf.Min(m, PartDe(d, z) - 3f * Mer(d)); if (m < 0.2f) break; }
        return m;
    }

    void PlaceFeu(Contree c, Random r)
    {
        // Le grand cône, à l'écart des sentiers qui se croisent au centre de la région.
        float H = Mathf.Lerp(40, 56, Param.Relief) + Entre(r, 0, 7), R = H * 2.2f, rc = R * 0.185f; Vector2 mieux = default; float note = -1e9f;
        for (int i = 0; i < 40; i++)
        {
            var p = Polaire(i * 2.4f + Entre(r, 0, 0.3f), Entre(r, 78, 122)); float n = Mathf.Min(Coeur(c.Plan, p, R * 0.85f, Zone.Feu), 0.9f) * 60f;
            for (int k = 0; k < 9; k++) n += Mathf.Min(Sentier(c.Plan.De(p + Polaire(k * 0.785f, k == 0 ? 0 : R * 0.42f))), 26f) * (k == 0 ? 1.5f : 0.5f);
            if (Traverse(c.Plan, p, rc)) n -= 400f;   // un chemin dans le lac du cratère ne se rattrape pas
            if (n > note) { note = n; mieux = p; }
        }
        var v = new Volcan { Plan = new Plan(c.Plan.De(mieux), Rayon), R = R, H = H, Rc = rc, Plaine = 4.8f, Graine = r.Next(1000), Actif = true };
        c.Volcans.Add(v);
        // Cônes éteints au pied.
        for (int k = 0, e = 0; k < 2 && e < 30; e++)
        {
            float h = Entre(r, 8, 14), rr = h * 2.5f; var p = Polaire(Entre(r, 0, 6.28f), Entre(r, 20, 175));
            if (p.DistanceTo(mieux) < R * 0.95f + rr || Coeur(c.Plan, p, rr, Zone.Feu) < 0.7f || Sentier(c.Plan.De(p)) < rr * 0.8f || c.Volcans.Any(o => o.Plan.Vers(c.Plan.De(p)).Length() < o.R + rr)) continue;
            c.Volcans.Add(new Volcan { Plan = new Plan(c.Plan.De(p), Rayon), R = rr, H = h, Rc = rr * 0.24f, Plaine = 4.8f, Graine = r.Next(1000) }); k++;
        }
        var lac = new Nappe { Plan = v.Plan, Rayon = rc * 0.74f, Niveau = v.Plaine + H - 6.2f, Creux = 0.6f, Graine = r.Next(1000), Lave = true, Cratere = true };
        // Lacs au pied du cône, chacun nourri par une coulée ; puis quelques mares isolées.
        var az = new List<float>();
        // Pays trop étroit pour un grand lac : un petit, plus près du bord, pour que le cône coule toujours quelque part.
        for (int k = 0; k < 3 || k < 7 && c.Coulees.Count == 0; k++)
        {
            bool serre = k >= 3; float tient = serre ? 0.62f - 0.08f * (k - 3) : 0.75f;
            Vector2 lieu = default; float rl = serre ? Entre(r, 7, 10) : Entre(r, 11, 19), nl = -1e9f, az0 = 0;
            for (int i = 0; i < 36; i++)
            {
                float a = i * 0.1745f + Entre(r, 0, 0.1f); if (az.Any(o => Mathf.Abs(Mathf.AngleDifference(o, a)) < 0.95f)) continue;
                var p = Polaire(a, R + rl * 0.7f + Entre(r, 2, 26)); var d = v.Plan.De(p);
                float coeur = Coeur(v.Plan, p, rl * 1.4f, Zone.Feu), sen = Sentier(d); if (coeur < tient || sen < rl * 1.35f + 6f) continue;
                float n = coeur * 20 + Mathf.Min(sen, 30) * 0.3f; for (int j = 1; j < 6; j++) n += Mathf.Min(Sentier(v.Plan.De(p * j / 6f)), 14) * 0.5f;
                if (n > nl) { nl = n; lieu = p; az0 = a; }
            }
            if (nl < -1e8f) continue;
            az.Add(az0);
            var l = new Nappe { Plan = new Plan(v.Plan.De(lieu), Rayon), Rayon = rl, Creux = 0.6f, Graine = r.Next(1000), Lave = true };
            l.Niveau = Rivage(l, 0.45f); if (l.Niveau < 0.9f || Mord(l)) continue;
            c.Nappes.Add(l); c.Coulees.Add(Trace(v, lac, l, lieu, r));
        }
        for (int k = 0, e = 0; k < 4 && e < 60; e++)
        {
            float rl = Entre(r, 5.5f, 11f); var p = Polaire(Entre(r, 0, 6.28f), Entre(r, 24, 185)); var d = c.Plan.De(p);
            if (Sentier(d) < rl * 1.35f + 6f || Coeur(c.Plan, p, rl * 1.5f, Zone.Feu) < 0.75f || ProcheLave(c, d) < rl + 16f || c.Volcans.Any(o => o.Plan.Vers(d).Length() < o.R * 1.05f + rl)) continue;
            var l = new Nappe { Plan = new Plan(d, Rayon), Rayon = rl, Creux = 0.6f, Graine = r.Next(1000), Lave = true }; l.Niveau = Rivage(l, 0.45f);
            if (l.Niveau < 0.9f || Mord(l)) continue;
            c.Nappes.Add(l); k++;
        }
        c.Nappes.Add(lac);
        // Fumerolles sur les cônes éteints, au bord des lacs et sur les flancs.
        foreach (var o in c.Volcans.Skip(1)) Fume(c, o.Plan.Dir, 1.2f);
        for (int k = 0, e = 0; k < 9 && e < 60; e++)
        {
            var d = k < 4 ? v.Plan.De(Polaire(Entre(r, 0, 6.28f), Entre(r, R * 0.35f, R * 0.95f))) : c.Plan.De(Polaire(Entre(r, 0, 6.28f), Entre(r, 15, 185)));
            if (PartDe(d, Zone.Feu) < 0.7f || ProcheLave(c, d) < 3f || Sentier(d) < 4f) continue;
            Fume(c, d, Entre(r, 0.5f, 1f)); k++;
        }
        void Fume(Contree c, Vector3 d, float f) => c.Fumerolles.Add(new Fumerolle { Dir = d, Force = f, Sombre = true });
    }

    /// <summary>La rive touche-t-elle un sentier ? Au centre d'un grand lac, « Sentier » répond « loin » alors que le chemin serpente jusqu'au bord.</summary>
    bool Mord(Nappe n)
    {
        for (int i = 0; i < 48; i++) { float a = i * 0.1309f, c = Mathf.Cos(a), s = Mathf.Sin(a); if (Sentier(n.Plan.De(new Vector2(c, s) * (n.Rive(c, s) + 1f))) < 2.2f) return true; }
        return false;
    }

    /// <summary>Un sentier passe-t-il dans ce disque ?</summary>
    bool Traverse(Plan pl, Vector2 p, float rayon)
    {
        for (int i = 0; i < 90; i++) if (Sentier(pl.De(p + Polaire(i * 2.4f, rayon * Mathf.Sqrt(i / 90f)))) < 2.6f) return true;
        return false;
    }

    /// <summary>Niveau d'une nappe : juste sous le point le plus bas de sa rive.</summary>
    float Rivage(Nappe n, float marge)
    {
        float h = 99f;
        for (int i = 0; i < 14; i++) { float a = i * 0.4488f, c = Mathf.Cos(a), s = Mathf.Sin(a); h = Mathf.Min(h, SocleSeul(n.Plan.De(new Vector2(c, s) * (n.Rive(c, s) + 2.5f)))); }
        return h - marge;
    }

    /// <summary>Lave du cratère au lac : la pente du terrain, sans jamais remonter.</summary>
    Coulee Trace(Volcan v, Nappe haut, Nappe bas, Vector2 lieu, Random r)
    {
        var co = new Coulee { Plan = v.Plan }; float l = lieu.Length(), niveau = haut.Niveau, ph = Entre(r, 0, 6.28f), am = Entre(r, 6, 10), tours = Entre(r, 1.1f, 1.7f); var u = lieu / l; var n = new Vector2(-u.Y, u.X);
        float de = haut.Rayon * 0.72f, a = l - bas.Rayon * 0.5f; int nb = Mathf.CeilToInt((a - de) / 3f);
        for (int i = 0; i <= nb; i++)
        {
            float t = i / (float)nb, s = Mathf.Lerp(de, a, t), env = Bruit.Lisse(0.12f, 0.35f, t) * Bruit.Lisse(1f, 0.75f, t);
            var p = u * s + n * (am * Mathf.Sin(t * Mathf.Tau * tours + ph) + 2.2f * Mathf.Sin(t * 31f + ph)) * env;
            if (s > v.Rc * 0.98f) niveau = Mathf.Max(bas.Niveau + 0.04f, Mathf.Min(niveau, SocleSeul(v.Plan.De(p)) - 0.45f));
            co.P.Add(p); co.S.Add(niveau); co.L.Add(Mathf.Lerp(3.0f, 4.7f, t) * (1f + 0.18f * Mathf.Sin(t * 17f + ph)));
        }
        co.Ferme();
        return co;
    }

    void PlaceSoufre(Contree c, Random r)
    {
        for (int k = 0, e = 0; k < 7 && e < 90; e++)
        {
            float rl = k == 0 ? Entre(r, 12, 15) : Entre(r, 4.5f, 10.5f); var p = Polaire(Entre(r, 0, 6.28f), k == 0 ? Entre(r, 30, 80) : Entre(r, 22, 180)); var d = c.Plan.De(p);
            if (Sentier(d) < rl * 1.3f + 4f || Coeur(c.Plan, p, rl * 1.4f, Zone.Soufre) < 0.75f || c.Nappes.Any(o => o.Plan.Vers(d).Length() < o.Rayon * 1.3f + rl * 1.3f + 9f)) continue;
            var l = new Nappe { Plan = new Plan(d, Rayon), Rayon = rl, Creux = 0.55f, Graine = r.Next(1000), Teinte = Entre(r, 0, 1) }; l.Niveau = Rivage(l, 0.10f);
            if (l.Niveau < 0.7f || Mord(l)) continue;
            c.Nappes.Add(l); k++;
        }
        for (int k = 0, e = 0; k < 9 && e < 120; e++)
        {
            var p = Polaire(Entre(r, 0, 6.28f), k < 3 ? Entre(r, 14, 70) : Entre(r, 20, 180)); var d = c.Plan.De(p);
            if (Sentier(d) < 8f || Coeur(c.Plan, p, 8, Zone.Soufre) < 0.75f || c.Geysers.Any(o => o.Dir.DistanceTo(d) * Rayon < 24f) || c.Nappes.Any(o => o.Ecart(o.Plan.Vers(d)) < 9f) || SocleSeul(d) < 0.9f) continue;
            float per = Entre(r, 15, 27); c.Geysers.Add(new Geyser { Dir = d, Haut = Entre(r, 12, 21), Periode = per, Duree = Entre(r, 3.6f, 5.2f), Phase = Entre(r, 0, per) }); k++;
        }
        foreach (var g in c.Geysers) g.Altitude = SocleSeul(g.Dir) + 1.35f;
        for (int k = 0, e = 0; k < 8 && e < 60; e++)
        {
            var d = c.Plan.De(Polaire(Entre(r, 0, 6.28f), Entre(r, 10, 180)));
            if (PartDe(d, Zone.Soufre) < 0.7f || Danger(d) < 4f || Sentier(d) < 3f) continue;
            c.Fumerolles.Add(new Fumerolle { Dir = d, Force = Entre(r, 0.6f, 1.1f) }); k++;
        }
    }

    // ---------- Relief ----------

    /// <summary>Sol propre à chaque biome spécial, hors cônes et nappes.</summary>
    float SolSpecial(ReadOnlySpan<float> w, Vector3 p, int g)
    {
        float h = 0, x; const float Min = 0.002f;
        if ((x = w[(int)Zone.Feu]) > Min)
        {
            // Champ de lave figée : bourrelets cordés.
            float cordes = 1f - Mathf.Abs(Bruit.Perlin(p / 9f, g + 133));
            h += x * (4.8f + 1.9f * Bruit.Fbm(p / 46f, 3, g + 131) + 0.55f * cordes * cordes);
        }
        if ((x = w[(int)Zone.Soufre]) > Min)
        {
            // Terrasses de concrétions, basses et lisses.
            float b = 4.7f + 3.0f * Bruit.Fbm(p / 55f, 3, g + 141), k = Mathf.Floor(b / 0.95f), f = b / 0.95f - k;
            h += x * Mathf.Lerp(b, (k + Bruit.Lisse(0.42f, 0.95f, f)) * 0.95f, 0.8f);
        }
        if ((x = w[(int)Zone.Cristal]) > Min) h += x * (4.2f + 2.6f * Bruit.Fbm(p / 52f, 2, g + 151) + Dalles(p / 8.6f, g + 153));
        // Pied de montagne : éboulis et dos de roche.
        if ((x = w[(int)Zone.Montagne]) > Min) { float dos = 1f - Mathf.Abs(Bruit.Perlin(p / 21f, g + 183)); h += x * (5.2f + 2.6f * Bruit.Fbm(p / 47f, 3, g + 181) + 3.4f * dos * dos * dos); }
        if ((x = w[(int)Zone.Foudre]) > Min)
        {
            // Plaine rase, d'où montent des buttes : c'est là que tombe la foudre.
            float mare = Bruit.Lisse(-0.36f, -0.56f, Bruit.Perlin(p / 37f, g + 163));
            h += x * Mathf.Lerp(3.3f + 1.7f * Bruit.Fbm(p / 50f, 3, g + 161) + 7.5f * Bruit.Lisse(0.22f, 0.70f, Bruit.Perlin(p / 43f, g + 165)), -1.0f, mare);
        }
        return h;
    }

    /// <summary>Plaques de roche basculées, comme un miroir brisé.</summary>
    static float Dalles(Vector3 p, int g)
    {
        int ix = Mathf.FloorToInt(p.X), iy = Mathf.FloorToInt(p.Y), iz = Mathf.FloorToInt(p.Z); float mieux = 1e9f; Vector3 c = default; int kx = 0, ky = 0, kz = 0;
        for (int i = ix - 1; i <= ix + 1; i++) for (int j = iy - 1; j <= iy + 1; j++) for (int k = iz - 1; k <= iz + 1; k++)
        {
            var q = new Vector3(i + Bruit.Alea(i, j, k, g), j + Bruit.Alea(i, j, k, g + 1), k + Bruit.Alea(i, j, k, g + 2)); float d = q.DistanceSquaredTo(p);
            if (d < mieux) { mieux = d; c = q; kx = i; ky = j; kz = k; }
        }
        var pente = new Vector3(Bruit.Alea(kx, ky, kz, g + 3) - 0.5f, Bruit.Alea(kx, ky, kz, g + 4) - 0.5f, Bruit.Alea(kx, ky, kz, g + 5) - 0.5f);
        return 1.1f * Bruit.Alea(kx, ky, kz, g + 6) + 2.6f * pente.Dot(p - c);
    }

    /// <summary>Hauteur d'un cône au-dessus de sa plaine ; « abri » : 1 sous le cône, où plaine et mer s'effacent.</summary>
    static float Cone(Volcan v, Vector3 d, out float abri)
    {
        abri = 0; if (d.Dot(v.Plan.Dir) < 0.9f) return 0;
        var p = v.Plan.Vers(d); float e = p.Length(); if (e > v.R * 1.2f) return 0;
        float c = e < 0.01f ? 1 : p.X / e, s = e < 0.01f ? 0 : p.Y / e; int g = v.Graine;
        float r = v.R * (1f + 0.10f * Bruit.Perlin(c * 1.3f, s * 1.3f, g) + 0.05f * Bruit.Perlin(c * 3.1f, s * 3.1f, g + 1)), u = Mathf.Clamp((r - e) / (r - v.Rc), 0, 1);
        abri = Bruit.Lisse(1.04f, 0.72f, e / r); if (e >= r) return 0;
        // Flanc creusé de ravines ; lèvre dentelée ; cuvette en pente douce, dont on peut ressortir.
        float ravine = 1f - Mathf.Abs(Bruit.Perlin(c * 5.5f, s * 5.5f, g + 2)), h = v.H * Mathf.Pow(u, 1.36f);
        h -= v.H * 0.055f * ravine * ravine * Bruit.Lisse(0.02f, 0.35f, u) * Bruit.Lisse(1f, 0.78f, u);
        h += v.H * 0.045f * Bruit.Perlin(c * 2.3f, s * 2.3f, g + 3) * Bruit.Lisse(0.6f, 1f, u);
        float fond = v.Actif ? v.H - 5.4f : v.H * 0.72f;
        return Mathf.Lerp(Mathf.Max(h, 0), fond, Bruit.Lisse(v.Rc * 1.28f, v.Rc * 0.62f, e));
    }

    /// <summary>Rives relevées puis lits creusés, pour la lave et les bassins ; buttes des geysers.</summary>
    float Creuse(Vector3 d, float h)
    {
        foreach (var c in Contrees)
        {
            if (!c.Proche(d)) continue;
            foreach (var g in c.Geysers) { float e = d.DistanceTo(g.Dir) * Rayon; if (e < 8.5f) h += 1.35f * Bruit.Lisse(8.5f, 1.2f, e); }
            if (c.Nappes.Count == 0) continue;
            float sentier = c.Coulees.Count > 0 ? Sentier(d) : 99f; float bas = h;
            foreach (var n in c.Nappes) { float q = n.Ecart(n.Plan.Vers(d)); if (q < 9f) h = Mathf.Max(h, Mathf.Lerp(h, n.Niveau + (n.Lave ? 0.6f : 0.2f), Bruit.Lisse(9f, 3.4f, q))); }
            foreach (var l in c.Coulees) { float q = l.Ecart(l.Plan.Vers(d), out float s); if (q < 8f) h = Mathf.Max(h, Mathf.Lerp(h, s + 0.6f + 0.6f * Bruit.Lisse(7.8f, 4.8f, sentier), Bruit.Lisse(8f, 3.2f, q))); }
            float haut = h;
            foreach (var n in c.Nappes) { float q = n.Ecart(n.Plan.Vers(d)); if (q < 2.4f) h = Mathf.Min(h, Mathf.Lerp(haut, n.Niveau - n.Creux, Bruit.Lisse(2.4f, -1.2f, q))); }
            // Là où un sentier traverse, la croûte refroidie fait un pont, plus large que le chemin d'une facette de chaque côté.
            foreach (var l in c.Coulees) { float q = l.Ecart(l.Plan.Vers(d), out float s); if (q < 2.4f) h = Mathf.Min(h, Mathf.Lerp(haut, s - 0.6f, Bruit.Lisse(2.4f, -1.0f, q) * Bruit.Lisse(4.8f, 7.8f, sentier))); }
        }
        return h;
    }

    // ---------- Requêtes ----------

    static float ProcheLave(Contree c, Vector3 d)
    {
        float m = 99f;
        foreach (var n in c.Nappes) if (n.Lave) m = Mathf.Min(m, n.Ecart(n.Plan.Vers(d)));
        foreach (var l in c.Coulees) m = Mathf.Min(m, l.Ecart(l.Plan.Vers(d), out _));
        return m;
    }

    /// <summary>Distance (m) à la lave la plus proche, 99 s'il n'y en a pas ici.</summary>
    public float DistanceLave(Vector3 d) { float m = 99f; foreach (var c in Contrees) if (c.Zone == Zone.Feu && c.Proche(d)) m = Mathf.Min(m, ProcheLave(c, d)); return m; }

    /// <summary>Distance (m) au danger fixe le plus proche : lave, bassin brûlant, bouche de geyser. Négative dedans.</summary>
    public float Danger(Vector3 d)
    {
        float m = 99f;
        foreach (var c in Contrees)
        {
            if (!c.Proche(d)) continue;
            m = Mathf.Min(m, ProcheLave(c, d));
            foreach (var n in c.Nappes) m = Mathf.Min(m, n.Ecart(n.Plan.Vers(d)));
            foreach (var g in c.Geysers) m = Mathf.Min(m, d.DistanceTo(g.Dir) * Rayon - g.Danger);
        }
        return m;
    }

    /// <summary>Une contrée à dangers fixes s'étend-elle à moins de « marge » mètres ?</summary>
    public bool Danger(Vector3 d, float marge) { foreach (var c in Contrees) if (c.Nappes.Count + c.Geysers.Count > 0 && d.DistanceTo(c.Plan.Dir) * Rayon < c.Portee + marge) return true; return false; }

    /// <summary>Nappe brûlante à la verticale d'un point : sa surface, et si c'est de la lave. Faux sur la terre ferme.</summary>
    public bool Brulant(Vector3 d, out float niveau, out bool lave)
    {
        niveau = -99f; lave = false;
        foreach (var c in Contrees)
        {
            if (!c.Proche(d)) continue;
            foreach (var n in c.Nappes) if (n.Ecart(n.Plan.Vers(d)) < 0.6f && n.Niveau > niveau) { niveau = n.Niveau; lave = n.Lave; }
            foreach (var l in c.Coulees) if (l.Ecart(l.Plan.Vers(d), out float s) < 0.6f && s > niveau) { niveau = s; lave = true; }
        }
        return niveau > -90f && Altitude(d) < niveau - 0.04f;
    }

    /// <summary>Le point le plus proche où se poser sans danger.</summary>
    public Vector3 Sauf(Vector3 d)
    {
        if (Danger(d) > 6f) return d;
        var pl = new Plan(d, Rayon);
        for (int i = 1; i < 400; i++) { var q = pl.De(Polaire(i * 2.4f, 2.2f * Mathf.Sqrt(i) * 1.6f)); if (Danger(q) > 6f && Hauteur(q) > 0.6f) return q; }
        return d;
    }

    // ---------- Couleurs ----------

    static readonly Color Suie = new(0.052f, 0.046f, 0.046f), Oxyde = new(0.27f, 0.125f, 0.085f), Rouille = new(0.42f, 0.20f, 0.09f), Ocre = new(0.66f, 0.39f, 0.15f), Jaune = new(0.74f, 0.65f, 0.31f), Sinter = new(0.84f, 0.82f, 0.74f);

    /// <summary>Teintes dues aux volcans, à la lave et aux eaux chaudes.</summary>
    Color CouleurSpeciale(Color col, Vector3 d, float n1)
    {
        foreach (var c in Contrees)
        {
            if (!c.Proche(d)) continue;
            foreach (var v in c.Volcans)
            {
                float e = v.Plan.Vers(d).Length(); if (e > v.R) continue;
                float u = 1 - e / v.R; col = col.Lerp(Oxyde.Lerp(Biomes.De(Zone.Feu).Sol1, 1 - n1), Bruit.Lisse(0.38f, 0.80f, u) * 0.75f);
            }
            if (c.Zone == Zone.Feu) col = col.Lerp(Suie, Bruit.Lisse(8f, 1.5f, ProcheLave(c, d)) * 0.9f);
            foreach (var n in c.Nappes)
            {
                if (n.Lave) continue;
                float q = n.Ecart(n.Plan.Vers(d)) * 7f / Mathf.Max(n.Rayon, 5f); if (q > 11f) continue;
                q += (n1 - 0.5f) * 1.6f;
                var b = Rouille.Lerp(Ocre, Bruit.Lisse(0.2f, 1.9f, q)).Lerp(Jaune, Bruit.Lisse(2.2f, 4f, q)).Lerp(Sinter, Bruit.Lisse(4.2f, 6.5f, q));
                col = col.Lerp(b, Bruit.Lisse(10.5f, 6.5f, q));
            }
            foreach (var g in c.Geysers)
            {
                float e = d.DistanceTo(g.Dir) * Rayon; if (e > 9f) continue;
                // Le cercle rouillé marque la limite de l'eau qui retombe.
                var b = Sinter.Lerp(Rouille, Bruit.Lisse(1.4f, g.Danger, e)).Lerp(Jaune, Bruit.Lisse(g.Danger + 0.6f, g.Danger + 3f, e));
                col = col.Lerp(b, Bruit.Lisse(9f, 6f, e));
            }
        }
        return col;
    }

    /// <summary>Lueurs portées par le sol : x = rougeoiement de la lave voisine, y = veines du cristal.</summary>
    public Vector2 Lueur(Vector3 d, ReadOnlySpan<float> w)
    {
        float x = 0, y = Bruit.Lisse(0.55f, 0.95f, w[(int)Zone.Cristal]);
        if (w[(int)Zone.Feu] > 0.05f) { float q = Mathf.Max(0, DistanceLave(d)); if (q < 16f) x = Mathf.Exp(-q / 3.4f); }
        return new Vector2(x, y);
    }
}
