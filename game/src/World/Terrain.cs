using System;
using System.Collections.Generic;
using Godot;

namespace Chimere.World;

/// <summary>
/// Sol sur lequel se déroule le jeu, vu dans le repère de la scène : Y vers le haut, X et Z dans le plan du sol.
/// Deux mondes : l'île de test (<see cref="Ile"/>, fixe) et la planète (<see cref="Globe"/>, qui roule sous la bête).
/// </summary>
public abstract partial class Terrain : Node3D
{
    public abstract float HeightAt(float x, float z);
    /// <summary>Sol de l'étage où se trouve y : dehors, ou dans une galerie. Sans galerie, le même que ci-dessus.</summary>
    public virtual float HeightAt(float x, float z, float y) => HeightAt(x, z);
    /// <summary>Voûte au-dessus d'un point (selon Y) ; très haut à ciel ouvert.</summary>
    public virtual float Plafond(float x, float z, float y) => 1e6f;
    /// <summary>Enfoncé dans une montagne : 0 au grand jour, 1 dans le noir.</summary>
    public virtual float Dedans(Vector3 p) => 0f;
    /// <summary>La galerie où se trouve un point, s'il y en a une.</summary>
    public virtual bool Boyau(Vector3 p, out Passage b) { b = default; return false; }
    /// <summary>La roche sépare-t-elle ces deux points, l'un dedans, l'autre dehors ?</summary>
    public virtual bool Separe(Vector3 a, Vector3 b) => false;
    public abstract Zone ZoneAt(float x, float z);
    /// <summary>Poids des biomes (somme = 1).</summary>
    public abstract void Poids(float x, float z, Span<float> w);
    /// <summary>Submersion par la mer : 0 à terre, 1 au large.</summary>
    public abstract float Mer(float x, float z);
    public abstract bool Salee(float x, float z);
    public abstract Vector3 PointDepart { get; }
    public virtual float CapDepart => Mathf.Pi * 0.92f;
    /// <summary>Altitude de la surface de l'eau à la verticale d'un point.</summary>
    public virtual float Eau(float x, float z) => 0f;
    /// <summary>Densité de brume en un point, à partir de celle du climat.</summary>
    public virtual float Brume(float x, float z, float densite) => densite;
    /// <summary>Couleur de l'eau en un point, turbidité (÷ 3) en alpha.</summary>
    public virtual Color TeinteEau(float x, float z) => new(0.10f, 0.22f, 0.24f, 0.15f);
    public virtual Climat ClimatDe(int zone) => Biomes.Tous[zone].Climat;

    public Vector3 NormalAt(float x, float z, float e = 0.9f) =>
        new Vector3(HeightAt(x - e, z) - HeightAt(x + e, z), 2 * e, HeightAt(x, z - e) - HeightAt(x, z + e)).Normalized();
    /// <summary>Hauteur du sol au-dessus de l'eau.</summary>
    public float Emerge(float x, float z) => HeightAt(x, z) - Eau(x, z);
    /// <summary>Eau douce, buvable.</summary>
    public bool EauDouce(float x, float z) => Emerge(x, z) < -0.05f && !Salee(x, z);

    /// <summary>Lave, bassin brûlant ou bouche de geyser : aucune bête n'y va.</summary>
    public virtual bool Mortel(float x, float z) => false;

    /// <summary>Aliments fixes à portée de jeu.</summary>
    public readonly List<PointRessource> Ressources = new();
    /// <summary>Matières des herbes, qui s'écartent devant la bête.</summary>
    public readonly List<ShaderMaterial> Herbes = new();
    public ShaderMaterial MatEau;
}

/// <summary>Une galerie en un point : distance à la paroi, demi-largeur, hauteur sous voûte, profondeur depuis le jour ; direction qui s'éloigne de la paroi.</summary>
public struct Passage { public float Paroi, Large, Haut, Profond; public Vector3 Dedans; }

/// <summary>Un objet comestible posé par le décor (fruit, plante coriace).</summary>
public class PointRessource
{
    public string Aliment;
    public Node3D Noeud;
    /// <summary>Hauteur de la prise au-dessus de l'origine de l'objet.</summary>
    public float Leve;
    public Vector3 Position => Noeud.GlobalPosition + Vector3.Up * Leve;
    public bool Present => GodotObject.IsInstanceValid(Noeud) && Noeud.IsInsideTree() && Noeud.Visible;
}
