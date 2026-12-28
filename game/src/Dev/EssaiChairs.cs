using System;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>Épreuve des chairs molles : elles balancent à la marche, traînent à l'arrêt, puis se calment ; jamais déboîtées, à toute taille.</summary>
public static class EssaiChairs
{
    static readonly string[] Betes = { "casoar", "casoar+cou@0.4", "casoar+cou@2.5", "loup+cou:casoar", "vautour+cou:casoar", "pelican", "pelican+tete@2.5", "loup+tete:pelican+bouche:pelican" };

    public static void Passe(Node parent, Action<string, bool> verdict)
    {
        foreach (var nom in Betes)
        {
            var c = CreatureAssembler.Build(Exemples.Get(nom)); var w = c.Walker; w.GroundProbe = _ => 0f;
            c.ProcessMode = Node.ProcessModeEnum.Disabled; parent.AddChild(c);
            const float dt = 1f / 60f; float vit = 0, marche = 0, arret = 0, calme = 0, pire = 0, long_ = 0; var avant = c.Living.Bouts().ToArray();
            for (int i = 0; i < 600; i++)
            {
                vit = Mathf.MoveToward(vit, i is > 60 and < 300 ? 1.6f : 0f, 4f * dt); c.Position += new Vector3(0, 0, vit * dt);
                w._Process(dt);
                foreach (var (ecart, tire) in c.Living.Bouts())
                {
                    pire = Mathf.Max(pire, ecart); long_ = Mathf.Max(long_, Mathf.Abs(tire - 1f));
                    if (i is > 150 and < 300) marche = Mathf.Max(marche, ecart); else if (i is >= 300 and < 360) arret = Mathf.Max(arret, ecart); else if (i > 540) calme = Mathf.Max(calme, ecart);
                }
            }
            verdict($"{nom} : {avant.Length} chairs, balance de {Mathf.RadToDeg(marche):0}° en marche, {Mathf.RadToDeg(arret):0}° à l'arrêt, {Mathf.RadToDeg(calme):0}° au calme, étirée de {long_ * 100:0} %",
                avant.Length > 0 && marche > 0.03f && arret > 0.05f && calme < 0.30f && pire < 1.3f && long_ < (c.Poche ? 0.46f : 0.05f));   // une poche tire sur sa couture, un barbillon ne s'allonge pas
            c.QueueFree();
        }
    }
}
