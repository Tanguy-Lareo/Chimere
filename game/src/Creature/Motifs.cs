using System;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Robes de la nature, calculées à la demande : pour un point de la peau, quelle teinte du motif (0 : aucune) et à quelle distance
/// du bord le plus proche. Les motifs suivent l'anatomie (long du corps, dos et ventre, long des membres), pas les pièces : une
/// rayure passe de l'encolure de l'un à l'épaule de l'autre sans se rompre. Calcul pur.
/// </summary>
public static class Motifs
{
    public enum Zone : byte { Corps, Cou, Tete, Queue, Dos, Membre, Detail }

    /// <summary>Un point de la peau, situé sur l'anatomie.</summary>
    public struct Lieu
    {
        public Vector3 Q;        // place au repos, espace créature
        public float S;          // long de l'axe (m), ou phase le long d'un membre
        public float H;          // 0 ventre, 1 dos
        public float L;          // 0 à l'attache, 1 au bout (membres, queue, oreilles)
        public float E;          // extrémité : 0 au tronc, 1 au bout des pattes, de la queue, des oreilles, du museau
        public Zone Z;
        public float A;          // aléa de la facette
        public Vector3 N;        // sens de la facette
    }

    /// <summary>Mesures de la bête.</summary>
    public class Mesures { public float Dos, Nez, Nuque, Croupe; public Vector3[] Yeux = Array.Empty<Vector3>(); }

    /// <summary>Réglages offerts par un motif : nom de chaque curseur (nul : sans effet), et des deux teintes.</summary>
    public record Fiche(string Nom, string Teinte1, string Teinte2, bool Facultative, string Taille, string Densite, string Etendue, bool ParFacette, bool Tirage = true);

    public static Fiche De(Motif m) => m switch
    {
        Motif.Tigre => new("Rayures de tigre", "Rayures", null, false, "Écart", "Épaisseur", "Descente", false),
        Motif.Zebre => new("Rayures de zèbre", "Rayures", "Entre-deux", true, "Écart", "Épaisseur", "Descente", false),
        Motif.Rosettes => new("Rosettes", "Couronne", "Cœur", true, "Taille", "Épaisseur", "Descente", false),
        Motif.Taches => new("Taches", "Taches", null, false, "Taille", "Densité", "Descente", false),
        Motif.Pie => new("Grandes plaques", "Plaques", null, false, "Taille", "Couverture", "Descente", false),
        Motif.Girafe => new("Réticulé", "Plaques", "Joints", true, "Taille", "Remplissage", "Descente", false),
        Motif.Ecailles => new("Écailles", "Sombres", "Claires", true, "Groupes", "Contraste", "Descente", true),
        Motif.Marbrure => new("Marbrure", "Sombre", "Claire", true, "Taille", "Contraste", "Descente", true),
        Motif.Craquelures => new("Craquelures", "Fissures", null, false, "Taille", "Largeur", "Descente", false),
        Motif.Ventre => new("Dos et ventre", "Dos", "Ventre", true, null, "Fondu", "Descente", true),
        Motif.Echine => new("Raie d'échine", "Raie", "Liseré", true, null, "Largeur", "Longueur", false, false),
        Motif.Extremites => new("Extrémités", "Bouts", null, false, null, "Fondu", "Remontée", true),
        Motif.Chaussettes => new("Chaussettes", "Bas de patte", null, false, null, null, "Hauteur", false),
        Motif.Masque => new("Masque facial", "Tour des yeux", "Museau", true, "Yeux", null, "Museau", false),
        _ => new("Motif", "Teinte", null, false, null, null, null, false),
    };

    // ------------------------------------------------------------------ bruit
    static uint H(int x, int y, int z, int g) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + g * 974634777); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; h *= 2654435761; return h ^ (h >> 15); }
    static float F(uint h) => (h & 0xffffff) / 16777216f;
    public static float Alea(int a, int g) => F(H(a, 17, 91, g));

    public static float Bruit(Vector3 p, int g = 0)
    {
        int x = Mathf.FloorToInt(p.X), y = Mathf.FloorToInt(p.Y), z = Mathf.FloorToInt(p.Z);
        float u = p.X - x, v = p.Y - y, w = p.Z - z; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float C(int i, int j, int k) => F(H(x + i, y + j, z + k, g));
        return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(C(0, 0, 0), C(1, 0, 0), u), Mathf.Lerp(C(0, 1, 0), C(1, 1, 0), u), v), Mathf.Lerp(Mathf.Lerp(C(0, 0, 1), C(1, 0, 1), u), Mathf.Lerp(C(0, 1, 1), C(1, 1, 1), u), v), w);
    }

    /// <summary>Cellules : distances aux deux germes les plus proches (unité : la cellule) et numéro de la première, sens de la cloison qui les sépare.</summary>
    static (float d1, float d2, uint id, Vector3 vers) Cellules(Vector3 p, int g)
    {
        int x = Mathf.FloorToInt(p.X), y = Mathf.FloorToInt(p.Y), z = Mathf.FloorToInt(p.Z); float d1 = 9, d2 = 9; uint id = 0; Vector3 a = default, b = default;
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++)
        {
            uint h = H(x + i, y + j, z + k, g);
            var o = new Vector3(x + i + 0.5f + ((h & 1023) / 1023f - 0.5f) * 0.8f, y + j + 0.5f + ((h >> 10 & 1023) / 1023f - 0.5f) * 0.8f, z + k + 0.5f + ((h >> 20 & 1023) / 1023f - 0.5f) * 0.8f);
            float d = o.DistanceSquaredTo(p); if (d < d1) { d2 = d1; b = a; d1 = d; a = o; id = h * 2654435761; } else if (d < d2) { d2 = d; b = o; }
        }
        return (Mathf.Sqrt(d1), Mathf.Sqrt(d2), id ^ id >> 15, (b - a).Normalized());
    }

    static float Pas(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // ------------------------------------------------------------------ motifs

    /// <summary>Teinte du motif au point p (0 aucune, 1 ou 2), distance au bord en mètres, et force locale.</summary>
    public static (byte n, float bord, float force) Champ(in Lieu p, Couche c, Mesures m)
    {
        float dos = m.Dos, bas = 1f - c.Etendue; int g = c.Graine * 7919;
        var q = c.Miroir ? new Vector3(Mathf.Abs(p.Q.X), p.Q.Y, p.Q.Z) : p.Q;
        switch (c.Motif)
        {
            case Motif.Tigre:
            {
                float pas = dos * Mathf.Lerp(0.085f, 0.27f, c.Taille);
                float u = p.S / pas + 1.1f * (Bruit(q / (pas * 2.6f), g + 1) - 0.5f) + 0.5f * (Bruit(q / (pas * 0.85f), g + 2) - 0.5f);
                int k = Mathf.FloorToInt(u); float x = u - k, tri = 1f - Mathf.Abs(2 * x - 1), h1 = Alea(k, g + 3), h2 = Alea(k, g + 4);
                float fin = bas * 1.05f - 0.06f + (h1 - 0.5f) * 0.34f * (c.Etendue < 0.98f ? 1f : 0f), t = Mathf.Clamp((p.H - fin) / 0.42f, 0, 1);
                float w = Mathf.Lerp(0.20f, 0.74f, c.Densite) * (0.18f + 0.82f * Mathf.Sqrt(t)) * (0.75f + 0.5f * h2);
                if (t <= 0) return (0, pas * 0.4f, 1);
                float f = (tri - (1 - w)) * pas * 0.5f;
                // Une rayure sur trois se dédouble en boucle au milieu du flanc.
                if (h2 > 0.62f && f > 0) { float creux = (tri - (1 - w * 0.40f)) * pas * 0.5f - 0.02f * dos * (1 - Pas(0.30f, 0.45f, p.H) * (1 - Pas(0.70f, 0.82f, p.H))) * 4f; if (creux > 0) return (0, creux, 1); f = Mathf.Min(f, -creux); }
                return f > 0 ? ((byte)1, f, 1) : ((byte)0, -f, 1);
            }
            case Motif.Zebre:
            {
                float pas = dos * Mathf.Lerp(0.08f, 0.26f, c.Taille);
                float u = p.S / pas + 0.9f * (Bruit(q / (pas * 3.2f), g + 1) - 0.5f) + 0.22f * (Bruit(q / (pas * 0.9f), g + 2) - 0.5f);
                float tri = 1f - Mathf.Abs(2 * (u - Mathf.Floor(u)) - 1), w = Mathf.Lerp(0.26f, 0.72f, c.Densite) * (c.Etendue > 0.98f ? 1f : Pas(bas - 0.22f, bas + 0.12f, p.H));
                float f = (tri - (1 - w)) * pas * 0.5f;
                return f > 0 ? ((byte)1, f, 1) : (c.Deux ? (byte)2 : (byte)0, -f, 1);
            }
            case Motif.Rosettes or Motif.Taches:
            {
                bool ros = c.Motif == Motif.Rosettes;
                float pas = dos * (ros ? Mathf.Lerp(0.13f, 0.34f, c.Taille) : Mathf.Lerp(0.06f, 0.26f, c.Taille));
                // Vers la tête et le bas des pattes, les rosettes se ferment en taches pleines et plus serrées.
                float plein = ros ? Mathf.Max(Pas(0.30f, 0.62f, p.Z == Zone.Membre ? p.L : 0f), p.Z is Zone.Tete or Zone.Detail ? 1f : 0f) : 1f;
                var v = q / pas; v += 0.22f * new Vector3(Bruit(v * 2.1f, g + 5) - 0.5f, Bruit(v * 2.1f, g + 6) - 0.5f, Bruit(v * 2.1f, g + 7) - 0.5f);
                var (d1, d2, id, _) = Cellules(v, g + 8); float a = F(id), k = c.Etendue > 0.98f ? 1f : Pas(bas - 0.25f, bas + 0.10f, p.H + (a - 0.5f) * 0.2f);
                float r = (ros ? 0.47f : Mathf.Lerp(0.20f, 0.46f, c.Densite) * (0.55f + 0.75f * a)) * Mathf.Lerp(1f, ros ? 0.62f : 1f, plein) * k;
                float libre = (d2 - d1) * 0.5f - 0.05f;   // deux taches voisines ne se touchent jamais
                float dehors = Mathf.Min(r - d1, libre); if (k <= 0.02f || dehors <= 0) return (0, Mathf.Max(-dehors, 0.01f) * pas, 1);
                if (!ros || plein > 0.6f) return (1, dehors * pas, 1);
                float creux = r * (1f - Mathf.Lerp(0.26f, 0.62f, c.Densite)) - d1;
                if (creux > 0) return (c.Deux ? (byte)2 : (byte)0, creux * pas, 1);
                // La couronne est rompue en deux à quatre éclats.
                float brise = (Bruit(v * 3.3f, g + 9) - 0.36f) * 0.45f; if (brise <= 0) return (c.Deux ? (byte)2 : (byte)0, -brise * pas, 1);
                return (1, Mathf.Min(Mathf.Min(dehors, -creux), brise) * pas, 1);
            }
            case Motif.Pie or Motif.Marbrure:
            {
                bool pie = c.Motif == Motif.Pie; float pas = dos * (pie ? Mathf.Lerp(0.22f, 0.85f, c.Taille) : Mathf.Lerp(0.07f, 0.40f, c.Taille));
                float n = Bruit(q / pas, g + 11) * 0.68f + Bruit(q / (pas * 0.42f), g + 12) * 0.32f;
                if (!pie)
                {
                    n += (p.A - 0.5f) * 0.16f; float k = 0.10f * (1 - c.Densite) + 0.015f; bool dedans = c.Etendue > 0.98f || p.H > bas + (p.A - 0.5f) * 0.2f;
                    return !dedans ? ((byte)0, 1, 1) : n > 0.5f + k ? ((byte)1, 1, 1) : n < 0.5f - k && c.Deux ? ((byte)2, 1, 1) : ((byte)0, 1, 1);
                }
                float f = (n - Mathf.Lerp(0.68f, 0.34f, c.Densite) - (c.Etendue > 0.98f ? 0 : 0.5f * (1 - Pas(bas - 0.2f, bas + 0.1f, p.H)))) * pas * 1.1f;
                return f > 0 ? ((byte)1, f, 1) : ((byte)0, -f, 1);
            }
            case Motif.Girafe or Motif.Craquelures:
            {
                bool gir = c.Motif == Motif.Girafe; float pas = dos * Mathf.Lerp(0.13f, 0.42f, c.Taille);
                var v = q / pas; if (!gir) v += 0.35f * new Vector3(Bruit(v * 2.7f, g + 5) - 0.5f, Bruit(v * 2.7f, g + 6) - 0.5f, Bruit(v * 2.7f, g + 7) - 0.5f);
                var (d1, d2, _, vers) = Cellules(v, g + 13); float bordure = (d2 - d1) * 0.5f, k = c.Etendue > 0.98f ? 1f : Pas(bas - 0.25f, bas + 0.10f, p.H);
                if (gir)
                {
                    float joint = Mathf.Lerp(0.17f, 0.035f, c.Densite) * (0.8f + 0.4f * Bruit(v * 2.4f, g + 14)) + 0.22f * Pas(0.55f, 0.95f, p.Z == Zone.Membre ? p.L : 0) + 0.4f * (1 - k), f = (bordure - joint) * pas;
                    return f > 0 ? ((byte)1, f, 1) : (c.Deux ? (byte)2 : (byte)0, -f, 1);
                }
                float l = Mathf.Lerp(0.012f, 0.085f, c.Densite) * Pas(0.30f, 0.55f, Bruit(v * 0.9f, g + 15)) * (0.6f + 0.9f * Bruit(v * 4f, g + 16)) * k * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(vers.Dot(p.N), 2)))   /* une cloison couchée sous la peau n'y fait pas une flaque */, fi = (l - bordure) * pas;
                return fi > 0 ? ((byte)1, fi, 1) : ((byte)0, -fi, 1);
            }
            case Motif.Ecailles:
            {
                float n = Bruit(q / (dos * Mathf.Lerp(0.05f, 0.35f, c.Taille)), g + 17), v = p.A * 0.62f + n * 0.38f, k = c.Densite;
                if (c.Etendue < 0.98f && p.H < bas + (p.A - 0.5f) * 0.25f) return (0, 1, 1);
                return v < 0.30f + 0.16f * k ? ((byte)1, 1, 0.45f + 0.55f * k) : v > 0.80f - 0.16f * k && c.Deux ? ((byte)2, 1, 0.45f + 0.55f * k) : ((byte)0, 1, 1);
            }
            case Motif.Ventre:
            {
                float mou = 0.05f + 0.45f * c.Densite, v = p.H + (Bruit(q / (dos * 0.22f), g + 18) - 0.5f) * 0.24f + (p.A - 0.5f) * mou * 0.8f - bas;
                if (v > 0) return (1, 1, 0.55f + 0.45f * Pas(0, mou, v));
                return c.Deux ? ((byte)2, 1, 0.55f + 0.45f * Pas(0, mou, -v)) : ((byte)0, 1, 1);
            }
            case Motif.Echine:
            {
                if (p.Z is Zone.Membre or Zone.Detail || p.Z == Zone.Dos && p.H < 0.9f || p.H < 0.55f) return (0, dos * 0.1f, 1);
                float l = dos * Mathf.Lerp(0.022f, 0.20f, c.Densite) * (0.72f + 0.56f * Bruit(q / (dos * 0.055f), g + 19)), fin = (m.Croupe - 0.5f * dos) + (m.Nez - m.Croupe + 0.5f * dos) * c.Etendue;
                l = Mathf.Min(l, Mathf.Max(0, (fin - p.S) * 0.35f)); float x = Mathf.Abs(p.Q.X), f = l - x;
                if (f > 0) return (1, f, 1);
                if (!c.Deux || l <= 0) return (0, Mathf.Max(-f, 0.002f), 1);
                float g2 = l * 1.45f - x; return g2 > 0 ? ((byte)2, Mathf.Min(-f, g2), 1) : ((byte)0, -g2, 1);
            }
            case Motif.Extremites:
            {
                float mou = 0.05f + 0.5f * c.Densite, v = p.E - (1f - c.Etendue * 0.9f) + (Bruit(q / (dos * 0.16f), g + 20) - 0.5f) * 0.16f + (p.A - 0.5f) * mou * 0.6f;
                return v > 0 ? ((byte)1, 1, 0.35f + 0.65f * Pas(0, mou * 0.8f, v)) : ((byte)0, 1, 1);
            }
            case Motif.Chaussettes:
            {
                if (p.Z != Zone.Membre) return (0, dos * 0.1f, 1);
                float f = (p.L - (1f - 0.86f * c.Etendue) + (Bruit(q / (dos * 0.07f), g + 21) - 0.5f) * 0.13f) * dos;
                return f > 0 ? ((byte)1, f, 1) : ((byte)0, -f, 1);
            }
            case Motif.Masque:
            {
                if (p.Z != Zone.Tete) return (0, dos * 0.1f, 1);
                float tete = Mathf.Max(m.Nez - m.Nuque, 0.05f), oeil = -9f, r = tete * Mathf.Lerp(0.07f, 0.30f, c.Taille);
                foreach (var y in m.Yeux)
                {
                    // Une larme qui descend vers la joue et file vers l'oreille.
                    var d = p.Q - y; d.Y += 0.35f * r; d.Z *= 0.62f; if (d.Y < 0) d.Y *= 0.62f; oeil = Mathf.Max(oeil, r * (0.82f + 0.36f * Bruit(q / (tete * 0.09f), g + 22)) - d.Length());
                }
                float nez = p.S - (m.Nez - tete * 0.75f * c.Etendue) + (Bruit(q / (tete * 0.13f), g + 23) - 0.5f) * tete * 0.13f;
                if (oeil > 0) return (1, oeil, 1);
                if (nez > 0 && c.Deux) return (2, Mathf.Min(nez, -oeil), 1);
                return (0, c.Deux ? Mathf.Min(-oeil, -nez) : -oeil, 1);
            }
        }
        return (0, 1, 1);
    }
}
