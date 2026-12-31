using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Une grosse queue de reptile est faite pour traîner derrière un corps bas. Greffée sur une bête haute sur pattes, elle resterait tendue à
/// l'horizontale comme une bûche : son poids la fait retomber vers le sol, surtout à la base, et la pointe suit.
/// </summary>
public partial class ProceduralWalker
{
    float _queuePend;   // part de la chute répartie sur les os (rad)

    void LaissePendre(Node3D queue)
    {
        _queuePend = 0f; var os = _c.TailSegments; var b = _c.Blueprint;
        if (os.Count < 3 || _c.Aquatique || _c.Legs.Count == 0 || b.Def(Slots.Queue)?.Animal == b.Def(Slots.Corps)?.Animal) return;
        if (os[0] is not MeshInstance3D { Mesh: { } base_ }) return;
        // Mesurée comme modelée, sans l'orientation choisie par le joueur : celle-ci s'ajoute ensuite, et la queue ne saute pas au premier coup d'anneau.
        var voulue = queue.Basis; CreatureAssembler.ApplyRotation(queue, new Quaternion(Vector3.Right, -PosturePitch * 0.8f));
        var t = PartValidator.RelativeTransform(os[0].GetParent<Node3D>(), _c); queue.Basis = voulue; float ech = Mathf.Abs(t.Basis.Scale.Y); var racine = t * os[0].Position;
        var pointe = Vector3.Zero; if (os[^1] is MeshInstance3D { Mesh: { } m }) { var v = m.GetFaces(); if (v.Length > 0) pointe = v.MinBy(p => p.Z); }
        float longueur = ech * (os.Skip(1).Sum(o => o.Position.Length()) + pointe.Length()), gros = ech * base_.GetAabb().Size.Y;
        // Modelée enroulée, elle se déroule en marche : on la mesure droite, là où elle descend le plus.
        static Vector3 Droit(Vector3 p) => new(0f, p.Y, -new Vector2(p.X, p.Z).Length());
        // Même enchaînement que la marche, os modelés compris : hauteur du point le plus bas, et pente de la corde.
        (float bas, float pente) Bout(float a)
        {
            var o = t * new Transform3D(new Basis(Vector3.Right, -0.45f * a), Vector3.Zero); float bas = racine.Y; var fin = racine;
            for (int i = 0; i < os.Count; i++) { o *= new Transform3D(new Basis(Vector3.Right, -0.55f * a * Poids(i)), i == 0 ? os[0].Position : Droit(os[i].Position)); fin = o * Droit(i + 1 < os.Count ? os[i + 1].Position : pointe); bas = Mathf.Min(bas, fin.Y); }
            var d = fin - racine; return (bas, Mathf.Atan2(-d.Y, new Vector2(d.X, d.Z).Length()));
        }
        // Une queue fine ou courte se tient comme elle veut ; celle qui descend déjà aussi.
        if (longueur < 0.75f * racine.Y || gros < 0.09f * longueur || Bout(0f) is var (bas0, pente0) && (bas0 < 0.55f * racine.Y || pente0 > 0.5f)) return;
        float pend = 0f; while (pend < 1.15f && Bout(pend + 0.05f) is var (bas, pente) && bas > 0.2f * racine.Y && pente < 0.85f) pend += 0.05f;
        // Tournée sur le côté ou retournée, ses os ne plieraient plus vers le bas : la courbe s'efface avec l'aplomb.
        queue.RotateX(-0.45f * pend); _queuePend = 0.55f * pend * Mathf.Clamp(new Basis(_c.TailBase).Y.Y, 0f, 1f);
    }

    /// <summary>Le premier os plie le plus, le dernier presque pas : une courbe, pas un angle.</summary>
    float Poids(int i) { int n = _c.TailSegments.Count; return 2f * (n - i) / (n * (n + 1f)); }

    float QueueLourde(int i) => _queuePend == 0f || Swimming ? 0f : -_queuePend * Poids(i) * (1f - 0.35f * _gallop);
}
