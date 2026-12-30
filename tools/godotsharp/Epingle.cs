// Corrige un défaut de Godot 4.5.1 dans la bibliothèque GodotSharp.dll livrée avec le jeu.
//
// Quand un Variant, un tableau ou un dictionnaire de Godot est rendu par le ramasse-miettes de .NET, GodotSharp passe au moteur l'adresse
// brute d'un champ de l'objet. Or le ramasse-miettes peut déplacer cet objet à ce moment précis : le moteur lit alors n'importe quoi et le
// jeu s'arrête net (signal 11, « Caller thread can't call this function in this node (/root) »). C'est très rare, mais une partie y passe.
//
// Le remède : chaque adresse confiée au moteur est épinglée le temps de l'appel. Le comportement ne change pas.
//
//     dotnet run --project tools/godotsharp -- chemin/GodotSharp.dll      (fait tout seul à l'export, voir game/Chimere.csproj)
//
// À retirer le jour où Godot épinglera lui-même ces adresses.
using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

const string Marque = "ChimereAdressesEpinglees";
if (args.Length != 1 || !File.Exists(args[0])) { Console.Error.WriteLine("usage : godotsharp chemin/GodotSharp.dll"); return 1; }
using var lecture = new MemoryStream(File.ReadAllBytes(args[0]));
using var m = ModuleDefinition.ReadModule(lecture);
if (m.Types.Any(t => t.Name == Marque)) { Console.WriteLine("GodotSharp : adresses déjà épinglées"); return 0; }

int appels = 0, acces = 0;
foreach (var f in m.GetType("Godot.NativeInterop.NativeFuncs").Methods.Where(f => f.HasBody))
{
    if (!f.Body.Instructions.Any(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference r && r.DeclaringType.Name == "CustomUnsafe" && r.Name.EndsWith("AsPointer"))) continue;
    var il = f.Body.GetILProcessor(); var debut = f.Body.Instructions[0]; bool touche = false;
    foreach (var p in f.Parameters)
    {
        var t = p.ParameterType; while (t is IModifierType x) t = x.ElementType;   // « in » ajoute un modificateur
        if (p.IsOut || t is not ByReferenceType) continue;
        var v = new VariableDefinition(new PinnedType(t)); f.Body.Variables.Add(v);
        il.InsertBefore(debut, il.Create(OpCodes.Ldarg, p)); il.InsertBefore(debut, il.Create(OpCodes.Stloc, v)); touche = true;
    }
    if (touche) { f.Body.InitLocals = true; appels++; }
}
// L'accès lui-même passait par une adresse brute : il rend maintenant la référence, que le ramasse-miettes sait suivre.
foreach (var f in m.Types.Where(t => t.Namespace == "Godot.NativeInterop").SelectMany(t => t.NestedTypes).SelectMany(t => t.Methods).Where(f => f.Name == "get_DangerousSelfRef"))
{
    var rend = f.ReturnType as ByReferenceType; if (rend == null) continue;
    f.Body.Instructions.Clear(); f.Body.Variables.Clear(); var il = f.Body.GetILProcessor(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ret); acces++;
}
// Mieux vaut un export qui échoue qu'un jeu livré sans le remède, ou une autre version de Godot corrigée de travers.
if (appels < 100 || acces < 5) { Console.Error.WriteLine($"GodotSharp : forme inattendue ({appels} appels, {acces} accès) ; relire tools/godotsharp"); return 2; }
m.Types.Add(new TypeDefinition("", Marque, TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, m.TypeSystem.Object));
m.Write(args[0]); Console.WriteLine($"GodotSharp : {appels} appels et {acces} accès épinglés"); return 0;
