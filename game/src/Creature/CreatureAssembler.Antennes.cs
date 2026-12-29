using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Pièces qui bougent d'elles-mêmes : bras souples d'un détail posé et volets articulés, où qu'ils soient greffés.</summary>
public static partial class CreatureAssembler
{
    /// <summary>Voile du linceul : une toile « Voile » et ses nervures, « Nerf1_0 » à « Nerf1_3 »…</summary>
    static void Hisse(Creature c, Node3D piece)
    {
        if (piece.FindChild("Voile", true, false) is not MeshInstance3D toile) return;
        var l = new System.Collections.Generic.List<Voile.Nerf>(); float e = Mathf.Abs(PartValidator.RelativeTransform(piece, c).Basis.Scale.Y);
        for (int k = 1; piece.FindChild($"Nerf{k}_0", true, false) is Node3D; k++)
        {
            var os = Enumerable.Range(0, 4).Select(i => piece.FindChild($"Nerf{k}_{i}", true, false) as Node3D).ToArray(); if (os.Any(o => o == null)) break;
            var n = new Voile.Nerf { Os = os, Racine = os[0].Position }; n.Vers = (os[1].Position with { Y = 0 }).Normalized(); n.Axe = n.Vers.Cross(Vector3.Down).Normalized();
            for (int i = 0; i < 3; i++) { var d = os[i + 1].Position; n.L[i] = d.Length() * e; n.Pente[i] = Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length()); }
            l.Add(n);
        }
        if (l.Count > 2) c.Voile = new Voile { Piece = piece, Toile = toile, Nerfs = l.ToArray(), Echelle = e };
    }

    /// <summary>Jusqu'où une lame se couche : l'angle vers son vide « Couche », en part de son ouverture ; posé sur la pointe au repos, 0,9.</summary>
    static float Pli(Node3D couche, Vector3 repos, Vector3 axe, float ouverture)
    {
        if (couche == null) return 0f;
        float angle = -repos.SignedAngleTo(couche.Position.Normalized(), axe);
        return angle < 0.02f ? 0.9f : Mathf.Min(1f, angle / ouverture);
    }

    static void Eveille(Creature c)
    {
        if (c.Parts.TryGetValue(Slots.Dos, out var dos)) Hisse(c, dos);
        foreach (var (key, piece) in c.Parts)
        {
            string slot = key.EndsWith("_R") ? key[..^2] : key;
            foreach (var m in SeamFuser.OwnMeshes(piece))
            {
                string nom = m.Name; if (!nom.StartsWith("Volet")) continue;
                if (m.GetNodeOrNull<Node3D>("Ferme" + nom[5..]) is not { } de || m.GetNodeOrNull<Node3D>("Ouvert" + nom[5..]) is not { } vers) continue;
                Vector3 a = de.Position.Normalized(), b = vers.Position.Normalized(), axe = a.Cross(b); if (axe.LengthSquared() < 1e-6f) continue;
                c.Volets.Add(new Volet { Node = m, Repos = m.Basis, Axe = axe.Normalized(), Angle = a.AngleTo(b), Porte = slot is Slots.Tete or Slots.Bouche, Petale = slot == Slots.Bouche, Queue = slot == Slots.Queue, Pince = Slots.IsFoot(slot), Left = slot == key, Rang = slot switch { Slots.PiedAvant => 0, Slots.PiedMilieu => 1, _ => 2 }, Couche = Pli(m.GetNodeOrNull<Node3D>("Couche" + nom[5..]), a, axe.Normalized(), a.AngleTo(b)) });
            }
            if (!Slots.IsDetail(slot) || piece.FindChild("Bras1", true, false) == null) continue;
            var port = new LegRig { Root = piece, Left = slot == key, Front = true, Scale = Mathf.Abs(PartValidator.RelativeTransform(piece, c).Basis.Scale.Y) };
            Enfile(port); bool pend = piece.FindChild("Pend", true, false) != null; foreach (var b in port.Bras) b.Pend = pend; c.Antennes.AddRange(port.Bras);
        }
    }
}
