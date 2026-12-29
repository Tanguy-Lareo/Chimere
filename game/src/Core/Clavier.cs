using Godot;

namespace Chimere.Core;

/// <summary>
/// Clavier français ou autre. Les déplacements suivent la place des touches (ZQSD en AZERTY, WASD en QWERTY : les mêmes sous
/// les doigts) ; les commandes à initiale (M pour la carte, N pour le nid) suivent la lettre gravée, où qu'elle soit.
/// </summary>
public static class Clavier
{
    static bool? _azerty;
    /// <summary>L'automate de partie joue l'un ou l'autre clavier, quel que soit celui de la machine.</summary>
    public static void Impose(bool azerty) => _azerty = azerty;

    /// <summary>La touche à la place du W américain porte un Z. Sans réponse du système : on suppose un clavier français.</summary>
    public static bool Azerty
    {
        get
        {
            if (_azerty is { } a) return a; if (DisplayServer.GetName() == "headless") return true;
            var k = DisplayServer.KeyboardGetKeycodeFromPhysical(Key.W); return k is Key.Z or Key.None;
        }
    }

    /// <summary>« ZQSD » ou « WASD », pour les lignes d'aide.</summary>
    public static string Deplacement => Azerty ? "ZQSD" : "WASD";

    static readonly (Key place, Key lettre)[] Francais = { (Key.Q, Key.A), (Key.A, Key.Q), (Key.W, Key.Z), (Key.Z, Key.W), (Key.Semicolon, Key.M), (Key.M, Key.Comma) };
    /// <summary>Lettre gravée à une place du clavier.</summary>
    public static Key LettreA(Key place) { if (Azerty) foreach (var (p, l) in Francais) if (p == place) return l; return place; }
    /// <summary>Place d'une lettre sur le clavier.</summary>
    public static Key PlaceDe(Key lettre) { if (Azerty) foreach (var (p, l) in Francais) if (l == lettre) return p; return lettre; }

    /// <summary>Vrai si l'appui porte cette lettre. Un événement sans lettre (essais) est jugé à sa place.</summary>
    public static bool Est(this InputEventKey k, Key lettre) => k.Keycode != Key.None ? k.Keycode == lettre : k.PhysicalKeycode == lettre;
}
