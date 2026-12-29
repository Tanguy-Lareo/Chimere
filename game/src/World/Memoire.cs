using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>
/// Ce qu'une planète a déjà calculé et qui ne dépend que d'elle et du programme : on le relit à la visite suivante au lieu de le refaire.
/// Rien d'indispensable : un fichier absent, abîmé ou d'une autre version se recalcule. Ce que le joueur a fait est dans son carnet.
/// </summary>
public static class Memoire
{
    static readonly string _dossier = LivingSkin.Dossier == null ? null : ProjectSettings.GlobalizePath("user://memoire");
    const int Gardees = 200;

    static string Chemin(ParamPlanete p, string quoi) => Path.Combine(_dossier, $"{quoi}.{LivingSkin.Hache(FormattableString.Invariant($"{LivingSkin.Version}|{p.Graine}|{p.Rayon:R}|{p.Eau:R}|{p.Temperature:R}|{p.Humidite:R}|{p.Relief:R}|{p.Etrangete:R}"))}.json");

    /// <summary>Ce qui a été gardé sous ce nom pour cette planète, ou le résultat du calcul, gardé à son tour.</summary>
    public static T Garde<T>(ParamPlanete p, string quoi, Func<T> calcul) where T : class
    {
        if (_dossier == null) return calcul(); string f = Chemin(p, quoi);
        try { if (File.Exists(f) && JsonSerializer.Deserialize<T>(File.ReadAllText(f)) is { } lu) { File.SetLastWriteTimeUtc(f, DateTime.UtcNow); return lu; } }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        var t = calcul(); if (t == null) return null;
        try
        {
            Directory.CreateDirectory(_dossier); string tmp = $"{f}.{Guid.NewGuid():N}.tmp"; File.WriteAllText(tmp, JsonSerializer.Serialize(t)); File.Move(tmp, f, true);
            foreach (var v in new DirectoryInfo(_dossier).GetFiles().OrderByDescending(x => x.LastWriteTimeUtc).Skip(Gardees)) v.Delete();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return t;
    }
}
