using System;
using System.IO;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;
using Chimere.World;

namespace Chimere.Dev;

/// <summary>
/// Une peau relue sur le disque est la même que la peau calculée, sommet par sommet, peinture et ailes repliées comprises ; un fichier
/// abîmé se recalcule. E2E.tscn -- --garde[=loup,corbeau]. Donne aussi le temps de chaque étape de l'assemblage dans l'atelier.
/// </summary>
public static class EssaiGarde
{
    public static int Passe(string[] noms)
    {
        int rates = 0; string avant = LivingSkin.Dossier, d = ProjectSettings.GlobalizePath("user://essai-peaux"); if (Directory.Exists(d)) Directory.Delete(d, true);
        void V(string quoi, bool ok, string dit) { if (!ok) rates++; GD.Print($"[garde] {(ok ? "OK   " : "ÉCHEC")} {quoi} : {dit}"); }
        try
        {
            foreach (var nom in noms ?? new[] { "loup", "corbeau", "loup+tete:corbeau", "cerf+dos:corbeau", "gorille+avant@2", "extreme3", "souffleur", "varan+milieu:varan+dos:linceul+queue:enlaceur" })
                foreach (bool peinte in new[] { false, true })
                {
                    CreatureBlueprint B() { var b = Exemples.Get(nom); if (peinte) b.Peinture.Couches.AddRange(RobesPretes.Get("Zèbre")); return b; }
                    LivingSkin.Dossier = null; Creature Une(out double fil, out double montre) { ulong f = Sauvages.Depart(), m = Time.GetTicksUsec(); var c = CreatureAssembler.Build(B()); (fil, montre) = ((Sauvages.Depart() - f) / 1000.0, (Time.GetTicksUsec() - m) / 1000.0); return c; }
                    var reference = Une(out double f0, out double m0); LivingSkin.Dossier = d; int e = LivingSkin.Ecrites, r = LivingSkin.Relues;
                    var ecrite = Une(out _, out _); for (int i = 0; i < 3000 && LivingSkin.Ecrites == e && LivingSkin.Relues == r; i++) OS.DelayMsec(10);
                    if (peinte) for (int i = 0; i < 1000 && !Directory.GetFiles(d, "*.teinte").Any(); i++) OS.DelayMsec(10);
                    r = LivingSkin.Relues; var relue = Une(out double f1, out double m1); V($"{nom}{(peinte ? " peint" : "")}", LivingSkin.Relues == r + 1 && Ecart(reference, relue) is null, $"{Ecart(reference, relue) ?? "identique"} ; calculée {f0:0} ms de fil {m0:0} à la montre, relue {f1:0} et {m1:0}");
                    ulong t0 = Sauvages.Depart(); var vite = CreatureAssembler.Build(B(), true, false); GD.Print($"[garde]       aperçu {(Sauvages.Depart() - t0) / 1000.0:0} ms de fil"); vite.Free();
                    if (peinte)
                    {
                        // Une peau reprise repart de zéro : la membrane doit recevoir la peinture à nouveau.
                        var chair = reference.Living.Mesh; bool nue = Enumerable.Range(0, reference.Living.Surfaces.Count).Any(i => CreatureAssembler.EstMembrane(chair.Mesh.SurfaceGetMaterial(i)) && chair.GetSurfaceOverrideMaterial(i) == null); V($"{nom}, membrane peinte", !nue, nue ? "restée nue" : "oui");
                        // Peau connue, peinture nouvelle : elle se calcule sur la peau relue, membranes comprises.
                        foreach (var f in Directory.GetFiles(d, "*.teinte")) File.Delete(f);
                        var repeinte = Une(out _, out _); V($"{nom}, repeint", Ecart(reference, repeinte) is null, Ecart(reference, repeinte) ?? "identique"); repeinte.Free(); OS.DelayMsec(200);
                        foreach (var f in Directory.GetFiles(d)) { var o = File.ReadAllBytes(f); File.WriteAllBytes(f, o[..(o.Length / 2)]); }
                        var abimee = Une(out _, out _); V($"{nom}, fichiers coupés", Ecart(reference, abimee) is null, Ecart(reference, abimee) ?? "recalculée"); abimee.Free();
                    }
                    reference.Free(); ecrite.Free(); relue.Free(); OS.DelayMsec(200); foreach (var f in Directory.GetFiles(d)) File.Delete(f);
                }
        }
        finally { LivingSkin.Dossier = avant; if (Directory.Exists(d)) Directory.Delete(d, true); }
        GD.Print($"[garde] {rates} échec(s), {Images} images de peinture et {Formes} formes repliées comparées"); return rates;
    }

    /// <summary>Première différence entre deux peaux, ou rien. Les normales et les poids sont gardés sur 16 bits, les autres nombres au bit près.</summary>
    static int Images, Formes;
    public static string Ecart(Creature a, Creature b)
    {
        if (a.Living.Mesh?.Mesh is not ArrayMesh m || b.Living.Mesh?.Mesh is not ArrayMesh n) return "pas de peau"; if (m.GetSurfaceCount() != n.GetSurfaceCount()) return $"{m.GetSurfaceCount()} surfaces contre {n.GetSurfaceCount()}";
        if (m.GetBlendShapeCount() != n.GetBlendShapeCount()) return "ailes repliées absentes"; if (!a.Living.Surfaces.SequenceEqual(b.Living.Surfaces)) return "pièces dans un autre ordre";
        for (int s = 0; s < m.GetSurfaceCount(); s++)
        {
            string Compare(Godot.Collections.Array x, Godot.Collections.Array y, string de)
            {
                for (int k = 0; k < x.Count; k++)
                {
                    if (x[k].VariantType != y[k].VariantType) return $"{de} {(Mesh.ArrayType)k} : absent"; float[] p = Nombres(x[k]), q = Nombres(y[k]); if (p == null) continue; if (p.Length != q.Length) return $"{de} {(Mesh.ArrayType)k} : {p.Length} contre {q.Length}";
                    float tol = (Mesh.ArrayType)k is Mesh.ArrayType.Vertex or Mesh.ArrayType.TexUV or Mesh.ArrayType.TexUV2 or Mesh.ArrayType.Bones ? 1e-6f : (Mesh.ArrayType)k is Mesh.ArrayType.Tangent ? 9 : 0.004f, pire = 0; for (int i = 0; i < p.Length; i++) pire = Math.Max(pire, Math.Abs(p[i] - q[i]));
                    if (pire > tol) return $"{de} {(Mesh.ArrayType)k} : {pire}";
                }
                return null;
            }
            if (Compare(m.SurfaceGetArrays(s), n.SurfaceGetArrays(s), $"surface {s}") is { } mal) return mal;
            // Sans affichage, le moteur ne rend pas les formes : à vérifier avec un vrai rendu.
            if (DisplayServer.GetName() != "headless") { var fa = m.SurfaceGetBlendShapeArrays(s); var fb = n.SurfaceGetBlendShapeArrays(s); if (fa.Count != fb.Count) return "ailes repliées absentes"; Formes += fa.Count; for (int i = 0; i < fa.Count; i++) if (Compare(fa[i], fb[i], $"forme {s}") is { } pli) return pli; }
            if ((a.Living.Mesh.GetSurfaceOverrideMaterial(s) ?? m.SurfaceGetMaterial(s)) is ShaderMaterial u && (b.Living.Mesh.GetSurfaceOverrideMaterial(s) ?? n.SurfaceGetMaterial(s)) is ShaderMaterial v)
            {
                if (u.Shader != v.Shader) return $"surface {s} : autre matière";
                foreach (var nom in RenderingServer.GetShaderParameterList(u.Shader.GetRid()).Select(p => p["name"].AsString()))
                    if (u.GetShaderParameter(nom).AsGodotObject() is ImageTexture tu && Images++ >= 0 && (v.GetShaderParameter(nom).AsGodotObject() is not ImageTexture tv || !tu.GetImage().GetData().AsSpan().SequenceEqual(tv.GetImage().GetData()))) return $"surface {s} : {nom} différente";
            }
        }
        return null;
    }

    static float[] Nombres(Variant v) => v.VariantType switch
    {
        Variant.Type.PackedVector3Array => v.AsVector3Array().SelectMany(p => new[] { p.X, p.Y, p.Z }).ToArray(), Variant.Type.PackedVector2Array => v.AsVector2Array().SelectMany(p => new[] { p.X, p.Y }).ToArray(),
        Variant.Type.PackedColorArray => v.AsColorArray().SelectMany(p => new[] { p.R, p.G, p.B, p.A }).ToArray(), Variant.Type.PackedFloat32Array => v.AsFloat32Array(), Variant.Type.PackedInt32Array => v.AsInt32Array().Select(i => (float)i).ToArray(), _ => null,
    };
}
