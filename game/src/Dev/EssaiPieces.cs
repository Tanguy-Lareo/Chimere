using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere;

/// <summary>
/// Essai de l'onglet « Pièces », sans affichage : « Builder.tscn -- --essai-pieces ». Milieux, recherche, nageoires, ailes, cornes,
/// anciennes sauvegardes. Avec un affichage et « --vues=dossier » : les images correspondantes.
/// </summary>
public static class EssaiPieces
{
    static int _mal;
    static void V(string quoi, bool ok, string d = "") { if (!ok) _mal++; GD.Print($"[pieces] {(ok ? "OK   " : "ÉCHEC")} {quoi} {d}"); }
    static string Vues => DisplayServer.GetName() == "headless" ? null : OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--vues="))?[7..];
    static async Task Images(Node n, int k) { for (int i = 0; i < k; i++) await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); }

    /// <summary>Attend les vignettes visibles, puis photographie.</summary>
    static async Task Vue(Builder b, string nom, bool pastilles = true)
    {
        if (Vues == null) return; var t = b.GetNode<PartThumbnailer>("Vignettes"); int calme = 0; b.GetViewport().Disable3D = true;
        for (int i = 0; i < 4000 && calme < 6; i++) { await Images(b, 1); calme = t.EnCours ? 0 : calme + 1; }
        b.GetViewport().Disable3D = false; await Images(b, 2);
        await b.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); b.GetViewport().GetTexture().GetImage().SavePng($"{Vues}/{nom}.png");
    }

    public static async Task Atelier(Builder b)
    {
        try { if (Vues != null) DirAccess.MakeDirRecursiveAbsolute(Vues); await Images(b, 4); await Joue(b); } catch (Exception e) { V("sans erreur", false, e.ToString()); }
        GD.Print($"[pieces] {(_mal == 0 ? "tout est bon" : $"{_mal} échec(s)")}"); b.GetTree().Quit(_mal == 0 ? 0 : 1);
    }

    static async Task Joue(Builder b)
    {
        foreach (var a in PartRegistry.Animals) GD.Print($"[pieces]   {a} : {Catalogue.MilieuDe(a)}");
        V("milieux", Catalogue.MilieuDe("requin") == Milieu.Mer && Catalogue.MilieuDe("aigle") == Milieu.Air && Catalogue.MilieuDe("loup") == Milieu.Terre && Catalogue.MilieuDe("dragon") == (Milieu.Terre | Milieu.Air) && Catalogue.MilieuDe("crocodile") == (Milieu.Terre | Milieu.Mer));
        int N(string q) => PartRegistry.All.Count(d => Catalogue.Trouve(d, Catalogue.Mots(q), Ui.Capacite));
        V("recherche", N("loup") > 5 && N("Têtes de bison") == 1 && N("corn") > 5 && N("aile") >= 2 && N("griffu crocodile") >= 1 && N("zzz") == 0, $"loup {N("loup")}, corn {N("corn")}, aile {N("aile")}");

        b.LoadPure("loup"); b.SelectSlot(null); b.Stage.SetView(60, 8); await Vue(b, "1-betes");
        // Viser : ce que l'on montre du doigt, pas la boîte qui l'entoure.
        { var cam = b.Stage.Camera; string A(Node3D n, Vector3 d) => b.PickPart(cam.UnprojectPosition(n.GlobalPosition + d)); var c = b.Creature; await Images(b, 2); ulong u = Time.GetTicksUsec(); string t0 = A(c.Head, c.Head.GlobalBasis.Z * 0.1f), t1 = b.PickPart(new Vector2(3, 3)); u = Time.GetTicksUsec() - u;
          var milieu = (c.Legs[0].Foot.GlobalPosition + c.Legs[^1].Foot.GlobalPosition) / 2; V("viser une pièce", Slots.Base(t0) is Slots.Tete or Slots.Bouche or Slots.Oreilles or Slots.Yeux && t1 == null && b.PickPart(cam.UnprojectPosition(milieu)) == null, $"{t0}, vide {t1 ?? "rien"}, {u / 1000f:0.0} ms"); }
        b.Filtre("", Milieu.Mer); await Vue(b, "2-betes-mer");
        b.Filtre("corne"); await Vue(b, "3-recherche");
        V("recherche générale", b.TileRect("dragon_cornes") != null && b.TileRect("loup_tete") == null);
        b.Filtre(""); b.SelectSlot(Slots.Tete); b.PlacePart("bison_tete"); b.SelectSlot(Slots.Tete); await Vue(b, "4-tetes");
        V("tête changée", b.Blueprint.Parts[Slots.Tete].Id == "bison_tete");

        // Nageoires : à la place des pattes, sans pied, orientables.
        b.LoadPure("loup"); b.SelectSlot(Slots.Avant); b.PlacePart("requin_avant"); await Images(b, 3);
        V("nageoire sans pied", b.Creature.Fins.Count == 2 && !b.Blueprint.Parts.ContainsKey(Slots.PiedAvant) && b.Creature.Anchors.All(a => a.Slot != Slots.PiedAvant));
        V("nageoire à anneaux", b.HasRings(Slots.Avant) && b.RingFrame(Slots.Avant, out _, out _)); await Vue(b, "5-nageoires");
        b.SetRotation(Slots.Avant, new Vector3(0, 0, 40)); await Images(b, 3); await Vue(b, "6-nageoires-tournees");
        b.PlacePart("ours_avant"); V("patte rendue avec son pied", b.Blueprint.Def(Slots.PiedAvant)?.Animal == "ours" && b.Blueprint.IsGrounded(Slots.Avant));

        // Ailes
        b.LoadPure("cerf"); b.SelectSlot(Slots.Dos); b.PlacePart("aigle_dos"); b.Stage.SetView(50, 18); await Images(b, 3);
        V("ailes posées", b.Creature.Parts.ContainsKey(Slots.Dos) && b.HasRings(Slots.Dos)); await Vue(b, "7-ailes");
        b.SetRotation(Slots.Dos, new Vector3(-30, 0, 0)); await Images(b, 3); await Vue(b, "8-ailes-tournees");

        // Cornes : à leur place sur le crâne, puis réglables.
        b.LoadPure("loup"); b.ChoisitCornes(); b.Stage.SetView(60, 8); V("rien de posé", b.Selected == Slots.Oreilles + "#2" && b.Blueprint.Def(b.Selected) == null);
        b.AddDetail("dragon_cornes"); await Images(b, 3); var h = b.Blueprint.Parts["oreilles#2"];
        V("corne sur le crâne", h.Host == Slots.Tete && b.HasRings(b.Selected) && b.Blueprint.Def(Slots.Oreilles)?.Animal == "loup"); await Vue(b, "9-cornes");
        b.AddDetail("corne_belier"); await Images(b, 3); V("deuxième paire à côté", b.Blueprint.DetailKeys(Slots.Oreilles).Count() == 3); await Vue(b, "10-cornes-2");

        // Ancienne sauvegarde : sa peau unie se relit, et se retire d'un clic.
        var vieux = CreatureBlueprint.Pure("ours"); vieux.Name = "Essai pièces"; vieux.Skin = "chimpanze"; vieux.Hue = 0.05f; vieux.Saturation = 0.2f; vieux.Value = 0.26f; vieux.Save();
        V("ancienne sauvegarde lue", b.LoadFrom(CreatureBlueprint.PathFor(vieux.Name)) && b.Blueprint.Skin == "chimpanze"); b.SelectSlot(null); await Images(b, 3); await Vue(b, "11-ancienne");
        b.SetSkin("naturelle"); V("robes rendues", b.Blueprint.Skin == "naturelle"); await Vue(b, "12-rendue"); DirAccess.RemoveAbsolute(CreatureBlueprint.PathFor(vieux.Name));
        b.LoadPure("requin"); b.SelectSlot(Slots.PiedAvant); b.SelectSlot(Slots.Queue); b.Stage.SetView(60, 8); await Images(b, 3); await Vue(b, "13-requin");
        V("bête de l'eau", b.Creature.Aquatique && b.Blueprint.IsPlayable); b.SelectSlot(Slots.Avant); await Vue(b, "14-requin-membres");
        if (Vues != null)
        {
            var t = b.GetNode<PartThumbnailer>("Vignettes"); int avant = t.Relues; PartThumbnailer.Oublie(); b.SelectSlot(null); b.Filtre("", Milieu.Terre); ulong t0 = Time.GetTicksMsec(); int n = 0; b.GetViewport().Disable3D = true;
            while (n++ < 600 && t.Relues < avant + 9) await Images(b, 1); b.GetViewport().Disable3D = false; V("vignettes relues sur le disque", t.Relues >= avant + 9, $"{t.Relues - avant} en {n} images"); b.Filtre("");
        }
        GD.Print($"[pieces] pire image pour une bête en vignette : {b.GetNode<PartThumbnailer>("Vignettes").Pire:0} ms");
    }
}
