using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Pièces qui bougent d'elles-mêmes : bras souples d'un détail posé et volets articulés, où qu'ils soient greffés.</summary>
public static partial class CreatureAssembler
{
    static void Eveille(Creature c)
    {
        foreach (var (key, piece) in c.Parts)
        {
            string slot = key.EndsWith("_R") ? key[..^2] : key;
            foreach (var m in SeamFuser.OwnMeshes(piece))
            {
                string nom = m.Name; if (!nom.StartsWith("Volet")) continue;
                if (m.GetNodeOrNull<Node3D>("Ferme" + nom[5..]) is not { } de || m.GetNodeOrNull<Node3D>("Ouvert" + nom[5..]) is not { } vers) continue;
                Vector3 a = de.Position.Normalized(), b = vers.Position.Normalized(), axe = a.Cross(b); if (axe.LengthSquared() < 1e-6f) continue;
                c.Volets.Add(new Volet { Node = m, Repos = m.Basis, Axe = axe.Normalized(), Angle = a.AngleTo(b), Porte = slot is Slots.Tete or Slots.Bouche, Petale = slot == Slots.Bouche, Pince = Slots.IsFoot(slot), Left = slot == key, Rang = slot switch { Slots.PiedAvant => 0, Slots.PiedMilieu => 1, _ => 2 } });
            }
            if (!Slots.IsDetail(slot) || piece.FindChild("Bras1", true, false) == null) continue;
            var port = new LegRig { Root = piece, Left = slot == key, Front = true, Scale = Mathf.Abs(PartValidator.RelativeTransform(piece, c).Basis.Scale.Y) };
            Enfile(port); c.Antennes.AddRange(port.Bras);
        }
    }
}
