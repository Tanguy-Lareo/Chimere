using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.Dev;

/// <summary>
/// Preuve que le réglage de la marche ne dépend pas de son découpage : pour chaque bête, l'empreinte exacte de son état, puis de six secondes de
/// marche, course, saut, nage et attaque. Deux versions du code se comparent par « diff ». Donne aussi le temps du fil, étape par étape.
/// Etapes.tscn -- [--creatures=a,b] [--tirages=40 --graine=1] [--champs] [--temps]
/// « --maillages » : à la place, l'empreinte de la peau soudée de chaque bête et le temps de son assemblage complet.
/// </summary>
public partial class EssaiEtapes : Node3D
{
    readonly Dictionary<string, List<double>> _temps = new();

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs(); string V(string k) => args.FirstOrDefault(a => a.StartsWith("--" + k + "="))?[(k.Length + 3)..];
        PartRegistry.EnsureLoaded(); bool champs = args.Contains("--champs");
        var plans = new List<(string nom, Func<CreatureBlueprint> plan)>();
        foreach (var n in V("creatures")?.Split(',') ?? PartRegistry.All.Where(d => d.AcceptedAnchors.FirstOrDefault() == Slots.Corps).Select(d => d.Animal).Distinct().OrderBy(n => n).Concat(new[] { "melange", "centaure", "loup+tete:crocodile", "loup+avant:gorille", "varan+arriere:casoar", "cerf+pattes@2", "loup+tete@2", "ours+corps@2", "poney+pattes@0.4" })) plans.Add((n, () => Exemples.Get(n)));
        int tirages = (V("tirages") ?? "0").ToInt(), graine = (V("graine") ?? "1").ToInt();
        for (int i = 0; i < tirages; i++) { int g = graine + i; plans.Add(($"tirage{g}", () => Exemples.Extreme(g))); }
        if (args.Contains("--maillages")) { Maillages(plans); GetTree().Quit(); return; }
        foreach (var (nom, plan) in plans)
        {
            // Une première pose chauffe les caches des pièces, comme en jeu où l'espèce est déjà connue.
            CreatureAssembler.Build(plan(), fuse: false).Free();
            var c = CreatureAssembler.Build(plan(), fuse: false); var w = new ProceduralWalker(); c.AddChild(w); c.Walker.Free(); c.Walker = w; w.Animated = true; Regle(c, nom);
            var etat = new SortedDictionary<string, ulong>(); foreach (var f in typeof(ProceduralWalker).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)) { ulong h = 17; Fond(f.GetValue(w), ref h, 0); etat[f.Name] = h; }
            ulong tout = 17; foreach (var (k, h) in etat) { if (champs) GD.Print($"[champ] {nom} {k} {h:x16}"); tout = Mele(tout, h); }
            ulong pattes = 17; foreach (var l in c.Legs.Concat(c.Arms).Concat(c.Fins)) Fond(l, ref pattes, 0); ulong pose = Pose(c);
            GD.Print($"[etat] {nom} marche {tout:x16} membres {pattes:x16} pose {pose:x16} vie {Vit(c):x16}"); c.Free();
        }
        if (args.Contains("--temps")) foreach (var (k, l) in _temps.OrderByDescending(t => t.Value.Max())) { l.Sort(); GD.Print(FormattableString.Invariant($"[temps] {k,-14} pire {l[^1]:0.0} ms, 95 % sous {l[(int)(l.Count * 0.95)]:0.0}, milieu {l[l.Count / 2]:0.0}")); }
        GetTree().Quit();
    }

    static void Maillages(List<(string nom, Func<CreatureBlueprint> plan)> plans)
    {
        var temps = new List<double>();
        foreach (var (nom, plan) in plans)
        {
            // La première pose lit les fichiers ; les deux suivantes, refaites de zéro, donnent le temps (le meilleur des deux).
            CreatureAssembler.Build(plan()).Free(); double ms = double.MaxValue; ulong h = 17; int n = 0;
            for (int k = 0; k < 2; k++)
            {
                CreatureAssembler.Oublie(); ulong t = World.Sauvages.Depart(); var c = CreatureAssembler.Build(plan()); ms = Math.Min(ms, (World.Sauvages.Depart() - t) / 1000.0);
                h = 17; n = 0;
                foreach (var m in c.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().Where(m => m.Mesh != null))
                    for (int s = 0; s < m.Mesh.GetSurfaceCount(); s++)
                    {
                        var a = m.Mesh.SurfaceGetArrays(s); foreach (var v in a[(int)Mesh.ArrayType.Vertex].AsVector3Array()) { Fond(v, ref h, 0); n++; }
                        if (a[(int)Mesh.ArrayType.Color].VariantType != Variant.Type.Nil) foreach (var q in a[(int)Mesh.ArrayType.Color].AsColorArray()) Fond(q, ref h, 0);
                    }
                h = Mele(h, Pose(c)); c.Free();
            }
            temps.Add(ms); GD.Print($"[peau] {nom} {n} sommets {h:x16}"); GD.Print(FormattableString.Invariant($"[assemblage] {nom} {ms:0.0} ms"));
        }
        temps.Sort(); GD.Print(FormattableString.Invariant($"[assemblage] TOTAL {temps.Sum():0} ms, milieu {temps[temps.Count / 2]:0.0}, pire {temps[^1]:0.0}"));
    }

    /// <summary>Règle la marche par étapes si le code sait le faire, d'un bloc sinon.</summary>
    void Regle(Creature c, string nom)
    {
        var m = typeof(ProceduralWalker).GetMethod("SetupParPas"); ulong t = World.Sauvages.Depart();
        void Note(string k) { double ms = (World.Sauvages.Depart() - t) / 1000.0; if (!_temps.TryGetValue(k, out var l)) _temps[k] = l = new(); l.Add(ms); if (ms > 4 && OS.GetCmdlineUserArgs().Contains("--temps")) GD.Print(FormattableString.Invariant($"[lent] {nom} {k} {ms:0.0} ms")); t = World.Sauvages.Depart(); }
        if (m == null) { c.Walker.Setup(c); Note("Setup"); return; }
        foreach (string pas in (IEnumerable<string>)m.Invoke(c.Walker, new object[] { c })) Note(pas); Note("fin");
    }

    static ulong Mele(ulong h, ulong v) => (h ^ v) * 1099511628211UL + 0x9E3779B97F4A7C15UL;
    static void Fond(object o, ref ulong h, int prof)
    {
        if (o == null) { h = Mele(h, 1); return; }
        switch (o)
        {
            case float f: h = Mele(h, (ulong)BitConverter.SingleToInt32Bits(f)); return;
            case double d: h = Mele(h, (ulong)BitConverter.DoubleToInt64Bits(d)); return;
            case string s: foreach (char x in s) h = Mele(h, x); return;
            case Node n: Fond(n.Name.ToString(), ref h, 0); return;
            case Delegate or GodotObject: h = Mele(h, 2); return;
        }
        var t = o.GetType(); if (t.IsPrimitive) { h = Mele(h, (ulong)Convert.ToInt64(o)); return; } if (t.IsEnum) { h = Mele(h, (ulong)Convert.ToInt64(o)); return; }
        if (prof > 6) return;
        if (o is IDictionary di) { foreach (DictionaryEntry e in di) { Fond(e.Key, ref h, prof + 1); Fond(e.Value, ref h, prof + 1); } return; }
        if (o is IEnumerable en) { int k = 0; foreach (var x in en) { Fond(x, ref h, prof + 1); k++; } h = Mele(h, (ulong)k); return; }
        if (o is Creature) return;
        foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) Fond(f.GetValue(o), ref h, prof + 1);
    }

    static ulong Pose(Creature c)
    {
        ulong h = 17; var pile = new Stack<Node>(); pile.Push(c.BodyPivot);
        while (pile.Count > 0) { var n = pile.Pop(); if (n is Node3D d) { var t = d.Transform; foreach (var v in new[] { t.Basis.X, t.Basis.Y, t.Basis.Z, t.Origin }) for (int i = 0; i < 3; i++) h = Mele(h, (ulong)BitConverter.SingleToInt32Bits(v[i])); } foreach (var e in n.GetChildren()) pile.Push(e); }
        return h;
    }

    ulong Vit(Creature c)
    {
        var w = c.Walker; w.GroundProbe = p => 0.08f * Mathf.Sin(2.1f * p.X) + 0.12f * Mathf.Sin(1.3f * p.Z); c.ProcessMode = ProcessModeEnum.Disabled; AddChild(c); ulong h = 17;
        for (int i = 0; i < 360; i++)
        {
            float v = i < 60 ? 0f : i < 130 ? c.WalkSpeed : i < 200 ? c.RunSpeed : 0f; w.Airborne = i is > 230 and < 260; w.Swimming = i is > 260 and < 300; if (i == 310) w.Strike(null);
            var p = c.Position + new Vector3(0, 0, v / 60f); p.Y = w.Swimming ? 2f : w.GroundProbe(p) ?? 0; c.Position = p; w._Process(1.0 / 60); h = Mele(h, Pose(c));
        }
        RemoveChild(c); return h;
    }
}
