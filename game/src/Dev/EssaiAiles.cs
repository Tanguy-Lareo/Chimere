using System;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>Épreuve des ailes repliées : bouclier contre le flanc et hors du sol, quel que soit le porteur ; plus rien du bouclier en vol.</summary>
public static class EssaiAiles
{
    static readonly string[] Oiseaux = { "toucan", "pelican", "ara", "albatros", "flamant", "aigle", "corbeau", "vautour", "effraie", "faucon", "serpentaire", "dragon", "roussette", "cisaille" };
    static readonly string[] Greffes = { "loup+dos:aigle", "loup+dos:aigle+dos@0.4", "loup+dos:aigle+dos@2.5", "ours+dos:vautour", "ours+dos:vautour+dos@2.5", "gorille+dos:corbeau", "gorille+dos:pelican", "gorille+dos:corbeau+dos@2.5", "gorille+dos:pelican+dos@2.5", "gorille+dos:aigle+dos=16_14_10_6", "loup+dos:vautour+dos=0_6_28_26", "crocodile+dos:faucon", "loup+dos:dragon", "loup+dos:dragon+dos@2.5", "gorille+dos:roussette", "gorille+dos:roussette+dos@2.5" };

    public static void Passe(Node parent, Action<string, bool> verdict)
    {
        LivingSkin.GardeRepliees = true;
        foreach (var nom in Oiseaux.Concat(Greffes))
        {
            var c = CreatureAssembler.Build(Exemples.Get(nom)); var w = c.Walker; w.GroundProbe = _ => 0f;
            c.ProcessMode = Node.ProcessModeEnum.Disabled; parent.AddChild(c); w.RangeAiles();
            const float dt = 1f / 60f; for (int i = 0; i < 60; i++) w._Process(dt);
            bool forme = c.Living.Mesh.Mesh is ArrayMesh m && m.GetBlendShapeCount() == 1; float plie = forme ? c.Living.Mesh.GetBlendShapeValue(0) : 0;
            var (large, bas) = forme ? Mesure(c) : (9f, -9f);
            w.Airborne = w.Flying = true; w.Flap = 1f; c.Position = new Vector3(0, 5, 0); for (int i = 0; i < 90; i++) w._Process(dt);
            float vol = forme ? c.Living.Mesh.GetBlendShapeValue(0) : 1; float corps = Demi(c);
            // Une aile de 250 % garde des plumes plus épaisses, mais elle se ferme contre le porteur comme les autres.
            verdict($"{nom} : aile repliée à {plie * 100:0} %, {large * 100:0} cm du milieu pour un corps de {corps * 100:0} cm, pointe à {bas * 100:0} cm du sol ; en vol {vol * 100:0} %",
                plie > 0.98f && vol < 0.02f && bas > -0.03f && large < corps + (nom.EndsWith("2.5") ? 0.26f : 0.13f));
            c.QueueFree();
        }
        LivingSkin.GardeRepliees = false;
    }

    /// <summary>Demi-largeur du tronc et des cuisses au repos : une aile couchée passe par-dessus.</summary>
    static float Demi(Creature c) => SeamFuser.OwnMeshes(c.Parts[Slots.Corps]).Concat(c.Legs.Where(l => !l.Front).Select(l => l.Upper as MeshInstance3D).Where(m => m?.Mesh != null)).Max(m => { var b = PartValidator.RelativeTransform(m, c.BodyPivot) * m.GetAabb(); return Mathf.Max(b.End.X, -b.Position.X); });

    /// <summary>Plus grand écart au plan du milieu, et point le plus bas, des pièces de dos repliées.</summary>
    static (float large, float bas) Mesure(Creature c)
    {
        var mesh = (ArrayMesh)c.Living.Mesh.Mesh; var pose = c.Living.Pose(); float large = 0, bas = float.MaxValue;
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            if (c.Living.Surfaces[s].key != Slots.Dos) continue;
            var a = mesh.SurfaceGetArrays(s); var p = c.Living.Repliees[s];
            var os = a[(int)Mesh.ArrayType.Bones].AsInt32Array(); var w = a[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            for (int i = 0; i < p.Length; i++)
            {
                var q = Vector3.Zero; for (int k = 0; k < 4; k++) if (w[4 * i + k] > 0) q += w[4 * i + k] * (pose[os[4 * i + k]] * p[i]);
                large = Mathf.Max(large, Mathf.Abs(q.X)); bas = Mathf.Min(bas, q.Y);
            }
        }
        return (large, bas);
    }
}
