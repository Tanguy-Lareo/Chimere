using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Garde-fou des bêtes d'origine : place, taille et orientation de chaque pièce au repos, comparées à une référence enregistrée.
/// Une correction pour une bête ne doit pas en tordre une autre sans que l'on s'en aperçoive.
/// Après un modèle refait exprès : E2E.tscn -- --silhouettes (réécrit la référence), et regarder le différentiel git.
/// </summary>
public static class Silhouettes
{
    const string Fichier = "res://parts/silhouettes.json";

    /// <summary>Par pièce : centre, taille (cm) et direction de l'avant de la pièce (centièmes).</summary>
    public static Dictionary<string, int[]> Mesure(string animal)
    {
        var c = CreatureAssembler.Build(CreatureBlueprint.Pure(animal), animated: false);
        var res = new Dictionary<string, int[]>();
        foreach (var (key, piece) in c.Parts.OrderBy(p => p.Key, System.StringComparer.Ordinal))
        {
            if (key.EndsWith("_R")) continue;
            Aabb? box = null;
            foreach (var m in SeamFuser.OwnMeshes(piece)) { var b = PartValidator.RelativeTransform(m, c) * m.GetAabb(); box = box == null ? b : box.Value.Merge(b); }
            if (box is not { } bb) continue;
            var o = bb.GetCenter(); var t = bb.Size; var f = PartValidator.RelativeTransform(piece, c).Basis.Z.Normalized();
            res[key] = new[] { o.X, o.Y, o.Z, t.X, t.Y, t.Z, f.X, f.Y, f.Z }.Select(v => Mathf.RoundToInt(v * 100)).ToArray();
        }
        c.Free();
        return res;
    }

    static List<string> Animaux() => PartRegistry.Animals.OrderBy(a => a, System.StringComparer.Ordinal).ToList();

    public static void Enregistre()
    {
        var lignes = Animaux().Select(a => $"\"{a}\": {{" + string.Join(", ", Mesure(a).Select(p => $"\"{p.Key}\": [{string.Join(",", p.Value)}]")) + "}");
        using var f = FileAccess.Open(Fichier, FileAccess.ModeFlags.Write); f.StoreString("{\n" + string.Join(",\n", lignes) + "\n}\n");
    }

    /// <summary>Ce qui a bougé depuis la référence, en clair ; vide si tout est en place.</summary>
    public static List<string> Ecarts()
    {
        var res = new List<string>();
        var refs = Json.ParseString(FileAccess.GetFileAsString(Fichier)).AsGodotDictionary();
        foreach (var a in Animaux())
        {
            if (!refs.ContainsKey(a)) { res.Add($"{a} : pas de silhouette de référence (--silhouettes)"); continue; }
            var attendu = refs[a].AsGodotDictionary(); var vu = Mesure(a);
            foreach (var k in attendu.Keys.Select(k => k.AsString())) if (!vu.ContainsKey(k)) res.Add($"{a} : {k} a disparu");
            foreach (var (k, v) in vu)
            {
                if (!attendu.ContainsKey(k)) { res.Add($"{a} : {k} en trop"); continue; }
                var r = attendu[k].AsInt32Array(); int grand = Mathf.Max(r[3], Mathf.Max(r[4], r[5]));
                int seuil = Mathf.Max(3, grand / 20);
                int place = Enumerable.Range(0, 6).Max(i => Mathf.Abs(v[i] - r[i])), sens = Enumerable.Range(6, 3).Max(i => Mathf.Abs(v[i] - r[i]));
                if (place > seuil || sens > 8) res.Add($"{a} : {k} a bougé ({place} cm, orientation {sens} %)");
            }
        }
        return res;
    }
}
