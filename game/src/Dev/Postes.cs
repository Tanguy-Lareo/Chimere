using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Dev;

/// <summary>Où part la mémoire d'une scène : maillages et textures par branche de la scène, pièces, sons, et ce que le système attribue au processus.</summary>
public static class Postes
{
    static double Mo(double octets) => octets / 1048576.0;

    static long Poids(Mesh m)
    {
        long t = 0; if (m == null) return 0; int n = RenderingServer.MeshGetSurfaceCount(m.GetRid());
        for (int i = 0; i < n; i++)
        {
            var s = RenderingServer.MeshGetSurface(m.GetRid(), i);
            foreach (var cle in new[] { "vertex_data", "attribute_data", "skin_data", "index_data", "blend_shape_data" }) if (s.TryGetValue(cle, out var v)) t += v.AsByteArray().Length;
            if (s.TryGetValue("lods", out var l)) foreach (var x in l.AsGodotArray()) if (x.AsGodotDictionary().TryGetValue("index_data", out var y)) t += y.AsByteArray().Length;
        }
        return t;
    }

    public static void Dit(SceneTree arbre)
    {
        var vus = new HashSet<ulong>(); var tas = new Dictionary<string, (int n, long o)>(); void Ajoute(string cle, long o) { var (n, t) = tas.GetValueOrDefault(cle); tas[cle] = (n + 1, t + o); }
        void Matiere(string ou, Material m)
        {
            if (m == null || !vus.Add(m.GetInstanceId())) return; IEnumerable<Texture2D> T()
            {
                if (m is ShaderMaterial { Shader: { } sh } s) foreach (var u in sh.GetShaderUniformList()) { if (s.GetShaderParameter(u.AsGodotDictionary()["name"].AsString()).Obj is Texture2D t) yield return t; }
            }
            foreach (var t in T()) if (vus.Add(t.GetInstanceId()) && t is ImageTexture) Ajoute("texture " + ou, 4L * t.GetWidth() * t.GetHeight()); if (m.NextPass != null) Matiere(ou, m.NextPass);
        }
        void Maille(string ou, Mesh m) { if (m == null || !vus.Add(m.GetInstanceId())) return; Ajoute("maillage " + ou, Poids(m)); for (int i = 0; i < m.GetSurfaceCount(); i++) Matiere(ou, m.SurfaceGetMaterial(i)); }
        void Noeud(Node n, string ou, int prof)
        {
            if (prof <= 3) ou += "/" + (n.Name.ToString().StartsWith('@') || n.Name.ToString().Any(char.IsDigit) ? n.GetType().Name : n.Name.ToString());
            if (n is MeshInstance3D m) { Maille(ou, m.Mesh); Matiere(ou, m.MaterialOverride); for (int i = 0; i < m.GetSurfaceOverrideMaterialCount(); i++) Matiere(ou, m.GetSurfaceOverrideMaterial(i)); }
            if (n is MultiMeshInstance3D { Multimesh: { } mm } && vus.Add(mm.GetInstanceId())) { Ajoute("semis " + ou, mm.Buffer.Length * 4L); Maille(ou, mm.Mesh); }
            if (n is CollisionShape3D { Shape: ConcavePolygonShape3D cp } && vus.Add(cp.GetInstanceId())) Ajoute("collision " + ou, cp.GetFaces().Length * 12L);
            foreach (var e in n.GetChildren(true)) Noeud(e, ou, prof + 1);
        }
        Noeud(arbre.CurrentScene, "", 0);
        foreach (var d in PartRegistry.All) if (d.Model != null) { var st = d.Model.GetState(); for (int i = 0; i < st.GetNodeCount(); i++) for (int j = 0; j < st.GetNodePropertyCount(i); j++) if (st.GetNodePropertyValue(i, j).Obj is Mesh m) Maille("(pièces du catalogue)", m); }
        foreach (var (k, (n, o)) in tas.OrderByDescending(x => x.Value.o).Take(24)) GD.Print($"[postes] {Mo(o),7:0.0} Mo  {n,5} × {k}");
        Tableaux(arbre); if (File.Exists("/proc/self/smaps")) Systeme();
        var g = GC.GetGCMemoryInfo(); GD.Print($"[postes] tas C# : {string.Join(", ", g.GenerationInfo.ToArray().Select((x, i) => $"{(i < 3 ? "gén. " + i : i == 3 ? "gros objets" : "épinglés")} {Mo(x.SizeAfterBytes):0} (trous {Mo(x.FragmentationAfterBytes):0})"))} Mo ; réservé {Mo(g.TotalCommittedBytes):0}");
    }

    /// <summary>Qui retient les gros tableaux de C# ? Suit les champs depuis les variables statiques du jeu et les nœuds de la scène ; chaque tableau compte pour le premier qui y mène.</summary>
    static void Tableaux(SceneTree arbre)
    {
        const System.Reflection.BindingFlags tous = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        var vus = new HashSet<object>(ReferenceEqualityComparer.Instance); var file = new Queue<(object o, string ou)>(); var tas = new Dictionary<string, (int n, long o)>(); var champs = new Dictionary<Type, System.Reflection.FieldInfo[]>();
        bool Plat(Type t) => t.IsPrimitive || t.IsEnum || t.IsPointer || t.IsValueType && !t.IsGenericType && t.Namespace == "Godot";
        void Met(object o, string ou) { if (o == null || o is string or Type or System.Reflection.MemberInfo || Plat(o.GetType())) return; if (o.GetType().IsValueType || vus.Add(o)) file.Enqueue((o, ou)); }
        foreach (var t in typeof(Postes).Assembly.GetTypes()) if (!t.ContainsGenericParameters) foreach (var f in t.GetFields(tous)) if (f.IsStatic && !f.IsLiteral && !Plat(f.FieldType)) try { Met(f.GetValue(null), $"{t.Name}.{f.Name}"); } catch (Exception) { }
        void Noeuds(Node n) { Met(n, n.GetType().Name); foreach (var e in n.GetChildren(true)) Noeuds(e); } Noeuds(arbre.Root);
        while (file.Count > 0)
        {
            var (o, ou) = file.Dequeue(); var t = o.GetType();
            if (o is Array a)
            {
                var e = t.GetElementType(); if (Plat(e)) { long octets = (long)a.Length * System.Runtime.InteropServices.Marshal.SizeOf(e.IsEnum ? Enum.GetUnderlyingType(e) : e == typeof(bool) || e == typeof(char) ? typeof(byte) : e); var (n, v) = tas.GetValueOrDefault(ou); tas[ou] = (n + 1, v + octets); }
                else foreach (var x in a) Met(x, ou);
                continue;
            }
            if (o is Delegate d) { foreach (var x in d.GetInvocationList()) Met(x.Target, ou + ">"); continue; }
            for (var b = t; b != null && b != typeof(object); b = b.BaseType)
            {
                if (!champs.TryGetValue(b, out var l)) champs[b] = l = b.Namespace == "Godot" ? System.Array.Empty<System.Reflection.FieldInfo>() : b.GetFields(tous).Where(f => !f.IsStatic && !Plat(f.FieldType) && f.FieldType != typeof(string)).ToArray();
                foreach (var f in l) try { Met(f.GetValue(o), b.Assembly == typeof(Postes).Assembly ? $"{ou}.{f.Name}" : ou); } catch (Exception) { }
            }
        }
        foreach (var (k, (n, v)) in tas.OrderByDescending(x => x.Value.o).Take(20)) GD.Print($"[postes] tableaux {Mo(v),6:0.0} Mo  {n,6} × {(k.Length > 150 ? k[..150] : k)}");
    }

    static void Systeme()
    {
        var par = new Dictionary<string, double>(); string nom = "";
        foreach (var l in File.ReadLines("/proc/self/smaps"))
        {
            var p = l.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length == 0) continue;
            if (!p[0].EndsWith(':')) { nom = p.Length > 5 ? (p[1].Contains('x') ? "code " : "") + Path.GetFileName(p[5].TrimEnd('/')) : p[1].Contains('x') ? "anonyme exécutable" : "anonyme"; if (nom.Contains("doublemapper")) nom = "code compilé par .NET"; continue; }
            if (p[0] == "Rss:") par[nom] = par.GetValueOrDefault(nom) + double.Parse(p[1]) / 1024;
        }
        GD.Print("[postes] système : " + string.Join(", ", par.OrderByDescending(x => x.Value).Take(14).Select(x => $"{x.Key} {x.Value:0}")) + " Mo");
    }
}
