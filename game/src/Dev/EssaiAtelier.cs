using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;
using Chimere.Creatures;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// Temps entre un geste et la créature mise à jour : Builder.tscn -- --essai-atelier[=loup,extreme3] [--soudure-directe]. Relève l'arrêt
/// du jeu au changement, la plus longue image ensuite, et le moment où la peau est soudée. Les peaux gardées ne servent pas ici.
/// </summary>
public static class EssaiAtelier
{
    public static async Task Joue(Builder b)
    {
        string gardees = LivingSkin.Dossier; LivingSkin.Dossier = null; int mal = 0;
        async Task Image() => await b.ToSignal(b.GetTree(), SceneTree.SignalName.ProcessFrame);
        void V(string quoi, bool ok) { if (!ok) mal++; GD.Print($"[atelier] {(ok ? "OK   " : "ÉCHEC")} {quoi}"); }
        async Task<string> Attend(ulong m0)
        {
            var l = new List<double>(); ulong f = Sauvages.Depart(); while (b.EnSoudure) { await Image(); ulong t = Sauvages.Depart(); l.Add((t - f) / 1000.0); f = t; }
            string dit = $"soudée {(Time.GetTicksUsec() - m0) / 1000.0:0} ms à la montre après le geste, pires images ensuite {string.Join(", ", l.OrderByDescending(x => x).Take(3).Select(x => $"{x:0}"))} ms de fil"; return dit;
        }
        try
        {
            var arg = OS.GetCmdlineUserArgs().First(a => a.StartsWith("--essai-atelier"));
            foreach (var nom in arg.Contains('=') ? arg[16..].Split(',') : new[] { "loup", "loup", "cerf+tete:bison+pattes:loup", "gorille+avant@2", "extreme3", "extreme8" })
            {
                b.SetBlueprint(Exemples.Get(nom)); await Attend(0); await Image(); b.SelectSlot(Slots.Tete); await Image();
                ulong f0 = Sauvages.Depart(), m0 = Time.GetTicksUsec(); b.NudgeScale(1); double fil = (Sauvages.Depart() - f0) / 1000.0, montre = (Time.GetTicksUsec() - m0) / 1000.0;
                GD.Print($"[atelier] {nom} : un cran, arrêt {fil:0} ms de fil {montre:0} à la montre ; {await Attend(m0)}"); V($"{nom} soudée", b.Creature.Living.Mesh != null && b.Creature.Living.Welded);
                f0 = Sauvages.Depart(); m0 = Time.GetTicksUsec(); for (int i = 0; i < 8; i++) { b.NudgeScale(-1); await Image(); } fil = (Sauvages.Depart() - f0) / 1000.0; montre = (Time.GetTicksUsec() - m0) / 1000.0;
                GD.Print($"[atelier] {nom} : huit crans, {fil:0} ms de fil {montre:0} à la montre ; {await Attend(m0)}");
            }
            // La peau soudée à côté est celle qu'une soudure d'un trait aurait donnée, à la peinture près.
            foreach (var nom in new[] { "cerf+tete:bison+pattes:loup", "gorille+avant@2" })
            {
                var bp = Exemples.Get(nom); bp.Peinture.Couches.AddRange(RobesPretes.Get("Zèbre")); b.SetBlueprint(bp); await Attend(0); var d = CreatureAssembler.Build(bp.Clone());
                V($"{nom} : même peau que d'un trait", EssaiGarde.Ecart(d, b.Creature) is null && d.Living.Toile.Empreinte == b.Creature.Living.Toile.Empreinte); d.Free();
            }
            // Défaire, peindre et changer d'avis pendant que la peau se soude.
            b.SetBlueprint(Exemples.Get("loup")); await Attend(0); b.SelectSlot(Slots.Tete); b.NudgeScale(2); for (int i = 0; i < 12; i++) await Image(); float grande = b.Blueprint.ScaleOf(Slots.Tete);
            b.Annule(); for (int i = 0; i < 6; i++) await Image(); b.Retablit(); await Attend(0); V("défaire et refaire pendant la soudure", Mathf.IsEqualApprox(b.Blueprint.ScaleOf(Slots.Tete), grande) && b.Creature.Blueprint == b.Blueprint && b.Creature.Living.Mesh != null);
            b.NudgeScale(1); for (int i = 0; i < 12; i++) await Image(); b.OuvrePeinture(true); V("peindre pendant la soudure : la vraie peau", !b.EnSoudure && b.Creature.Living.Toile != null); b.OuvrePeinture(false); b.SelectSlot(Slots.Tete);
            b.NudgeScale(1); for (int i = 0; i < 14; i++) await Image(); b.SetTint(0.6f, 0.2f, 0.3f); await Attend(0); V("teinte changée pendant la soudure", b.Creature.Blueprint == b.Blueprint && Mathf.IsEqualApprox(b.Creature.Blueprint.Hue, 0.6f));
        }
        catch (Exception e) { V("sans erreur : " + e, false); }
        LivingSkin.Dossier = gardees; GD.Print($"[atelier] terminé, {mal} échec(s)"); b.GetTree().Quit(mal == 0 ? 0 : 1);
    }
}
