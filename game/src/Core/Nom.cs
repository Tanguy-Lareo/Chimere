using System.Collections.Concurrent;
using Godot;

namespace Chimere;

/// <summary>
/// Noms de réglages gardés d'une image à l'autre. Un texte donné tel quel au moteur fabrique à chaque appel un objet que le ramasse-miettes
/// doit finaliser : à soixante par image, chaque petite passe arrêtait le jeu quinze à vingt millisecondes. À employer pour tout ce qui se règle à chaque image.
/// </summary>
public static class Nom
{
    static readonly ConcurrentDictionary<string, StringName> _noms = new();
    public static StringName De(string s) => _noms.GetOrAdd(s, static x => new StringName(x));

    public static void Regle(this ShaderMaterial m, string nom, Variant v) => m.SetShaderParameter(De(nom), v);
    /// <summary>Réglage commun à tous les shaders.</summary>
    public static void Partout(string nom, Variant v) => RenderingServer.GlobalShaderParameterSet(De(nom), v);
}

/// <summary>Lancer de rayon sans rien jeter : une question neuve à chaque fois laissait deux objets à finaliser, et la bête en pose vingt par image.</summary>
public static class Rayon
{
    static PhysicsRayQueryParameters3D _q;
    /// <summary>Fil du jeu seulement. Le résultat est à rendre (« using »).</summary>
    public static Godot.Collections.Dictionary Lance(PhysicsDirectSpaceState3D espace, Vector3 de, Vector3 vers, uint masque = 1)
    {
        _q ??= new PhysicsRayQueryParameters3D(); _q.From = de; _q.To = vers; _q.CollisionMask = masque; return espace.IntersectRay(_q);
    }
}
