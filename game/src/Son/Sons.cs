using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Son;

/// <summary>
/// Le gestionnaire du son (autoload « Sons ») : bus, réglages de volume, mémoire des sons, réserve de lecteurs.
/// On joue un son par son nom de famille (« pas/sabot_roche ») : il choisit lui-même une variante, jamais deux fois la même.
/// Les fichiers sortent tous de tools/son/faire.py. Sans carte son, tout tourne pareil, dans le vide.
/// </summary>
public partial class Sons : Node
{
    public static Sons Moi { get; private set; }

    public const string Musique = "Musique", Ambiance = "Ambiance", Betes = "Betes", Interface = "Interface";
    /// <summary>Tout ce qui sonne dans l'air : étouffé dès que l'oreille passe sous l'eau.</summary>
    public const string Air = "Air";
    static readonly string[] Reglables = { "Master", Musique, Ambiance, Betes, Interface };

    const int Places3D = 30, Places2D = 12;
    const string Fichier = "user://son.cfg";

    readonly List<Lecteur> _l3 = new(); readonly List<(AudioStreamPlayer n, ulong depuis)> _l2 = new();
    readonly Dictionary<string, AudioStream[]> _variantes = new(); readonly Dictionary<string, int> _derniere = new();
    readonly Random _r = new();
    AudioEffectLowPassFilter _sourdAir, _sourdBetes; float _immerge;

    class Lecteur { public AudioStreamPlayer3D N; public Node3D Suit; public Vector3 Ecart; public int Poids; public ulong Depuis; public string Nom; }

    public Musique Partition { get; private set; }
    /// <summary>Nombre de sons lancés, et de sons écartés faute de place (essais).</summary>
    public int Joues { get; private set; } public int Refuses { get; private set; }
    /// <summary>Derniers sons lancés, du plus ancien au plus récent (essais).</summary>
    public readonly Queue<string> Journal = new(); public readonly Dictionary<string, int> Compte = new();

    public override void _EnterTree()
    {
        Moi = this; ProcessMode = ProcessModeEnum.Always;
        foreach (var b in new[] { Musique, Ambiance, Betes, Interface }) Bus(b, "Master");
        Bus(Air, Ambiance);
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(Air), _sourdAir = new AudioEffectLowPassFilter { CutoffHz = 20000, Resonance = 0.4f });
        AudioServer.AddBusEffect(AudioServer.GetBusIndex(Betes), _sourdBetes = new AudioEffectLowPassFilter { CutoffHz = 20000, Resonance = 0.4f });
        // Sous la montagne, tout résonne ; ailleurs, l'effet est débranché et ne coûte rien.
        foreach (var b in new[] { Air, Betes }) { int i = AudioServer.GetBusIndex(b); AudioServer.AddBusEffect(i, _echos[b == Air ? 0 : 1] = new AudioEffectReverb { Dry = 1, Wet = 0, Hipass = 0.12f, PredelayMsec = 60, PredelayFeedback = 0.35f }); AudioServer.SetBusEffectEnabled(i, 1, false); }
        // Filet de sécurité : dix bêtes qui crient ensemble ne saturent pas.
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.8f, Release = 0.12f });
        var c = new ConfigFile(); c.Load(Fichier);
        foreach (var b in Reglables) Applique(b, (float)c.GetValue("volumes", b, Defaut(b)));
    }

    static void Bus(string nom, string vers)
    {
        if (AudioServer.GetBusIndex(nom) >= 0) return;
        int i = AudioServer.BusCount; AudioServer.AddBus(i); AudioServer.SetBusName(i, nom); AudioServer.SetBusSend(i, vers);
    }

    public override void _Ready()
    {
        for (int i = 0; i < Places3D; i++)
        {
            var n = new AudioStreamPlayer3D { ProcessMode = ProcessModeEnum.Pausable, Bus = Betes, AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, PanningStrength = 0.8f, MaxDb = 3f };
            AddChild(n); _l3.Add(new Lecteur { N = n });
        }
        AddChild(new SonsInterface()); AddChild(Partition = new Musique());
        for (int i = 0; i < Places2D; i++) { var n = new AudioStreamPlayer(); AddChild(n); _l2.Add((n, 0)); }
    }

    // ---------- Volumes ----------

    static float Defaut(string bus) => bus switch { "Master" => 0.9f, Musique => 0.8f, _ => 1f };
    readonly Dictionary<string, float> _volumes = new();
    /// <summary>Volume d'un bus, de 0 à 1.</summary>
    public float Volume(string bus) => _volumes.TryGetValue(bus, out var v) ? v : 1f;
    void Applique(string bus, float v)
    {
        v = Mathf.Clamp(v, 0, 1); _volumes[bus] = v; int i = AudioServer.GetBusIndex(bus);
        AudioServer.SetBusVolumeDb(i, v <= 0.001f ? -80f : Mathf.LinearToDb(v * v)); AudioServer.SetBusMute(i, v <= 0.001f);
    }
    public void Regle(string bus, float v) => Applique(bus, v);
    public void Garde() { var c = new ConfigFile(); foreach (var b in Reglables) c.SetValue("volumes", b, Volume(b)); c.Save(Fichier); }

    /// <summary>0 : à l'air libre ; 1 : l'oreille est sous l'eau. Le monde d'en haut devient sourd.</summary>
    public void Immerge(float k)
    {
        if (Mathf.Abs(k - _immerge) < 0.005f && k is not (0f or 1f)) return;
        _immerge = k; _sourdAir.CutoffHz = 20000f * Mathf.Pow(320f / 20000f, k); _sourdBetes.CutoffHz = 20000f * Mathf.Pow(1300f / 20000f, k);
    }

    readonly AudioEffectReverb[] _echos = new AudioEffectReverb[2]; float _echo, _salle;
    /// <summary>L'écho des galeries : k, sa force (0 : dehors) ; salle, de 0 (boyau) à 1 (grande salle).</summary>
    public void Resonne(float k, float salle)
    {
        if (Mathf.Abs(k - _echo) < 0.02f && Mathf.Abs(salle - _salle) < 0.03f && (k > 0 || _echo == 0)) return; bool avant = _echo > 0; _echo = k; _salle = salle;
        for (int i = 0; i < 2; i++) { var e = _echos[i]; e.Wet = k * Mathf.Lerp(0.16f, 0.42f, salle); e.RoomSize = Mathf.Lerp(0.35f, 0.95f, salle); e.Damping = Mathf.Lerp(0.65f, 0.38f, salle); e.PredelayMsec = Mathf.Lerp(18f, 110f, salle); if (avant != k > 0) AudioServer.SetBusEffectEnabled(AudioServer.GetBusIndex(i == 0 ? Air : Betes), 1, k > 0); }
    }

    // ---------- Sons en mémoire ----------

    /// <summary>Un fichier de game/sons, ou rien s'il n'existe pas.</summary>
    public static AudioStream Charge(string nom)
    {
        string c = $"res://sons/{nom}.ogg";
        return ResourceLoader.Exists(c) ? GD.Load<AudioStream>(c) : null;
    }

    /// <summary>Même son, qui boucle. Copie : le même fichier peut servir ailleurs une seule fois.</summary>
    public static AudioStream Boucle(string nom) { var s = Charge(nom) as AudioStreamOggVorbis; if (s != null) s.Loop = true; return s; }

    /// <summary>Toutes les variantes d'un nom : « nom_1 », « nom_2 »… ou « nom » seul.</summary>
    public AudioStream[] Variantes(string nom)
    {
        if (_variantes.TryGetValue(nom, out var v)) return v;
        var l = new List<AudioStream>();
        for (int i = 1; Charge($"{nom}_{i}") is { } s; i++) l.Add(s);
        if (l.Count == 0 && Charge(nom) is { } seul) l.Add(seul);
        if (l.Count == 0) GD.PushWarning($"son absent : {nom}");
        return _variantes[nom] = l.ToArray();
    }

    AudioStream Tire(string nom)
    {
        var v = Variantes(nom); if (v.Length == 0) return null;
        int avant = _derniere.TryGetValue(nom, out var d) ? d : -1, i = _r.Next(v.Length); if (i == avant) i = (i + 1 + _r.Next(Math.Max(1, v.Length - 1))) % v.Length;
        _derniere[nom] = i; return v[i];
    }

    // ---------- Jouer ----------

    /// <summary>Un son dans l'espace. « portee » : distance (m) où il a son plein niveau. « poids » : qui cède la place quand tout est pris (0 : un pas, 5 : un cri).</summary>
    public void Joue(string nom, Vector3 ou, float db = 0, float ton = 1, float portee = 6, int poids = 1, Node3D suit = null, float hasard = 0.05f) => Lance(Tire(nom), nom, ou, db, ton * Varie(hasard), portee, poids, suit);

    float Varie(float h) => 1f + ((float)_r.NextDouble() * 2f - 1f) * h;

    public void Lance(AudioStream son, string nom, Vector3 ou, float db, float ton, float portee, int poids, Node3D suit)
    {
        if (son == null) return;
        // Trop loin pour être entendu : on n'y dépense rien.
        if (GetViewport()?.GetCamera3D() is { } cam && cam.GlobalPosition.DistanceTo(ou) is var d && db - 20f * Mathf.Log(Mathf.Max(1f, d / portee)) / 2.3026f < -42f) return;
        Lecteur l = null, faible = null;
        foreach (var x in _l3)
        {
            if (!x.N.Playing) { l = x; break; }
            if (faible == null || x.Poids < faible.Poids || x.Poids == faible.Poids && x.Depuis < faible.Depuis) faible = x;
        }
        if (l == null) { if (faible.Poids > poids || faible.Poids == poids && poids == 0) { Refuses++; return; } l = faible; l.N.Stop(); }
        l.Suit = suit; l.Ecart = suit != null ? ou - suit.GlobalPosition : Vector3.Zero; l.Poids = poids; l.Depuis = Time.GetTicksMsec(); l.Nom = nom;
        l.N.Stream = son; l.N.GlobalPosition = ou; l.N.VolumeDb = db; l.N.PitchScale = Mathf.Clamp(ton, 0.35f, 2.8f); l.N.UnitSize = portee;
        // Les aigus se perdent en route, plus vite pour les petits bruits.
        l.N.AttenuationFilterCutoffHz = 7000f; l.N.AttenuationFilterDb = -14f; l.N.Play(); Note(nom);
    }

    /// <summary>Un son sans lieu : interface, ou bruit du corps du joueur.</summary>
    public void Plat(string nom, float db = 0, float ton = 1, string bus = Interface, float hasard = 0.03f)
    {
        var son = Tire(nom); if (son == null) return; int k = 0;
        for (int i = 0; i < _l2.Count; i++) { if (!_l2[i].n.Playing) { k = i; break; } if (_l2[i].depuis < _l2[k].depuis) k = i; }
        var n = _l2[k].n; n.Stop(); n.Stream = son; n.Bus = bus; n.VolumeDb = db; n.PitchScale = ton * Varie(hasard); n.Play(); _l2[k] = (n, Time.GetTicksMsec()); Note(nom);
    }

    void Note(string nom) { Joues++; Compte[nom] = Compte.GetValueOrDefault(nom) + 1; Journal.Enqueue(nom); if (Journal.Count > 400) Journal.Dequeue(); }

    /// <summary>Sons du monde en train de jouer.</summary>
    public int Actifs { get { int k = 0; foreach (var l in _l3) if (l.N.Playing) k++; return k; } }

    /// <summary>Tait les sons du monde (changement de scène).</summary>
    public void Silence() { foreach (var l in _l3) { l.N.Stop(); l.Suit = null; } Immerge(0); Resonne(0, 0); }

    /// <summary>La planète a roulé : les sons posés suivent.</summary>
    public void Rebase(Transform3D t) { foreach (var l in _l3) if (l.N.Playing) { l.N.GlobalPosition = t * l.N.GlobalPosition; l.Ecart = t.Basis * l.Ecart; } }

    public override void _Process(double delta)
    {
        // Godot 4.5.1 : le mixage lit sans verrou le volume des sons 3D, que le jeu remplace puis libère deux images plus tard. Si les images
        // défilent plus vite que le mixage (essais sans affichage), il lit de la mémoire rendue : signal 11 dans « thread_find_bus_index ».
        // Prendre le verrou du mixage une fois par image attend la fin du mixage en cours : aucun ne chevauche deux images.
        AudioServer.Lock(); AudioServer.Unlock();
        foreach (var l in _l3)
        {
            if (l.Suit == null) continue;
            if (!l.N.Playing || !IsInstanceValid(l.Suit) || !l.Suit.IsInsideTree()) { l.Suit = null; continue; }
            l.N.GlobalPosition = l.Suit.GlobalPosition + l.Ecart;
        }
    }

    public override void _ExitTree()
    {
        if (DisplayServer.GetName() == "headless" && Joues + Partition.Fragments.Count > 0) GD.Print("[son] interface : " + string.Join(", ", Compte.Where(x => x.Key.StartsWith("interface/")).Select(x => $"{x.Key[10..]} {x.Value}")) + " ; musique : " + string.Join(", ", Partition.Fragments.Select(x => $"{x.n} à {x.t:0} s").Take(40)));
       
        foreach (var l in _l3) { l.N.Stop(); l.N.Stream = null; } foreach (var (n, _) in _l2) { n.Stop(); n.Stream = null; }
        _variantes.Clear(); Greffe.Vide(); Moi = null;
        // Tout lecteur encore ouvert, où qu'il soit : sinon il ne s'arrête qu'à sa destruction, trop tard pour que le mélange le rende.
        foreach (var n in GetTree().Root.FindChildren("*", "AudioStreamPlayer", true, false)) { ((AudioStreamPlayer)n).Stop(); ((AudioStreamPlayer)n).Stream = null; }
        foreach (var n in GetTree().Root.FindChildren("*", "AudioStreamPlayer3D", true, false)) { ((AudioStreamPlayer3D)n).Stop(); ((AudioStreamPlayer3D)n).Stream = null; }
        // Le moteur ne lâche un son arrêté qu'aux mélanges suivants, sur son propre fil : on en attend huit, une seconde au plus.
        double avant = AudioServer.GetTimeSinceLastMix(); ulong t0 = Time.GetTicksMsec();
        for (int k = 0; k < 8 && Time.GetTicksMsec() - t0 < 1000;) { OS.DelayMsec(2); double ici = AudioServer.GetTimeSinceLastMix(); if (ici < avant) k++; avant = ici; }
        // Les sons décodés vivent côté C# : on les rend avant que le moteur ne compte ce qui reste.
        GC.Collect(); GC.WaitForPendingFinalizers();
    }
}
