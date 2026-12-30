namespace Chimere.World;

public partial class ModeleMystere
{
    /// <summary>
    /// Le lieu est posé : ses maillages et sa collision vivent dans le moteur, et s'il faut le reposer plus tard il se recalcule. Ne garder que ses repères ;
    /// les triangles d'une centaine de lieux déjà vus pèseraient plus que le reste de la planète.
    /// </summary>
    public ModeleMystere Allege() { Solide = new(); Feuilles = new(); Lueur = new(); Semes = null; Figures = null; return this; }
}
