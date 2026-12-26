using Godot;

namespace Chimere.Banc;

/// <summary>Piste d'essai de marche : une bande droite découpée en épreuves, puis un rond-point, puis l'arrêt et les gestes.</summary>
public static class Piste
{
    public record Epreuve(string Nom, float Debut, float Fin, bool Course);

    public static readonly Epreuve[] Epreuves =
    {
        new("Plat, au pas", 0, 9, false), new("Plat, en course", 9, 27, true), new("Bosses", 27, 38, false),
        new("Montée à 18°", 38, 48, false), new("Descente à 18°", 48, 58, false),
        new("Marches de 15 cm", 58, 66, false), new("Virage serré", 66, 74, false),
        new("Sur place", 74, 74, false), new("Manger et attaquer", 74, 74, false),
    };
    public const int Virage = 6, Place = 7, Gestes = 8;
    public const float DebutVirage = 70f, Longueur = 74f;

    const float Pente = 0.325f;   // tan 18°

    /// <summary>Hauteur du sol ; « x » est l'écart à l'axe du couloir.</summary>
    public static float Hauteur(float x, float z)
    {
        if (z < 27) return 0;
        if (z < 38)
        {
            float bord = Mathf.SmoothStep(27, 28.5f, z) * (1 - Mathf.SmoothStep(36.5f, 38, z));
            return bord * (0.13f * Mathf.Sin(z * 1.9f) * Mathf.Cos(x * 1.6f) + 0.07f * Mathf.Sin(z * 3.7f + x * 2.3f));
        }
        if (z < 48) return (z - 38) * Pente * Mathf.SmoothStep(38, 38.8f, z);
        if (z < 58) return Mathf.Max(0, (58 - z) * Pente);
        if (z < 66) return Mathf.Clamp(Mathf.Floor((z - 58.8f) / 1.1f) + 1, 0, 6) * 0.15f;
        return 6 * 0.15f;
    }

    public static MeshInstance3D Sol(float largeur, Color teinte)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetSmoothGroup(uint.MaxValue);   // facettes nettes
        void Quad(float x0, float x1, float z0, float z1)
        {
            // Contremarches verticales : chaque extrémité lit la hauteur de son propre côté.
            const float e = 0.0005f;
            Vector3 P(float x, float z, float dz) => new(x, Hauteur(x, z + dz), z);
            Vector3 a = P(x0, z0, e), b = P(x1, z0, e), c = P(x0, z1, -e), d = P(x1, z1, -e);
            st.AddVertex(a); st.AddVertex(b); st.AddVertex(c); st.AddVertex(b); st.AddVertex(d); st.AddVertex(c);
            Vector3 c2 = P(x0, z1, e), d2 = P(x1, z1, e);
            if (c2.Y - c.Y < 0.02f) return;
            st.AddVertex(c); st.AddVertex(d); st.AddVertex(c2); st.AddVertex(d); st.AddVertex(d2); st.AddVertex(c2);
        }
        float h = largeur * 0.5f;
        for (float z = -8; z < 90; z += z is >= 27 and < 38 ? 0.25f : z is >= 57 and < 67 ? 0.1f : 1f)
        {
            float dz = z is >= 27 and < 38 ? 0.25f : z is >= 57 and < 67 ? 0.1f : 1f;
            int nx = z is >= 27 and < 38 ? 16 : 2;
            for (int i = 0; i < nx; i++) Quad(-h + largeur * i / nx, -h + largeur * (i + 1) / nx, z, z + dz);
        }
        st.GenerateNormals();
        return new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = new StandardMaterial3D { AlbedoColor = teinte, Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled } };
    }
}
