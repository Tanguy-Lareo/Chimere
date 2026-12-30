using System;
using Godot;

namespace Chimere.Core;

/// <summary>
/// Pannes provoquées exprès, pour prouver qu'une erreur ne laisse jamais le joueur devant un écran muet : « CHIMERE_PANNE=cellule » ou l'essai du parcours.
/// Chacune ne sert qu'une fois. Sans demande, rien ne se passe.
/// </summary>
public static class Pannes
{
    public const string Mot = "panne provoquée";
    public static string Voulue = OS.GetEnvironment("CHIMERE_PANNE");
    public static void Passe(string lieu) { if (Voulue != lieu) return; Voulue = ""; throw new InvalidOperationException($"{Mot} : {lieu}"); }
}
