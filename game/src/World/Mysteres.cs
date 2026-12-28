using System;
using Godot;

namespace Chimere.World;

public enum GenreMystere { CercleDePierres, OssuaireGeant, ArbreMonde, Monolithe, Nid, Meteore, Arche, Statue, Epave, Puits, JardinDeCristal, Orgues }

public class ModeleMystere
{
    public Facettes Solide = new(), Feuilles = new(), Lueur = new();
    public float Emprise, Hauteur;
    public Vector3 Coeur;
}

/// <summary>Provisoire : remplacé par les vrais modèles.</summary>
public static class Mysteres
{
    public static ModeleMystere Construit(GenreMystere g, int graine)
    {
        var m = new ModeleMystere { Emprise = 14, Hauteur = 16 };
        m.Solide.Ajoute(Modeles.Pic(graine % 1000, 5, 16), Transform3D.Identity);
        return m;
    }
    public static string Nom(GenreMystere g, Random rng) => g.ToString();
    public static string Recit(GenreMystere g, Random rng) => "";
    public static Zone[] Biomes(GenreMystere g) => Enum.GetValues<Zone>();
}
