using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Chimere.Core;

/// <summary>
/// Où le jeu se fige-t-il ? Variable d'environnement « CHIMERE_GELS=20 » : relève chaque image longue pendant vingt secondes, puis sort. Une variable et non
/// une option : une option ferait croire à un essai automatique, et le jeu ne se lancerait plus comme chez un joueur. Avec « CHIMERE_GELS=0 », le relevé ne sort jamais seul.
/// Deux nombres par image : ce qu'a calculé le fil du jeu, et la durée à la montre, qui compte aussi l'attente du rendu et des autres programmes.
/// </summary>
public partial class Gels : Node
{
    static readonly string[] _voulu = OS.GetEnvironment("CHIMERE_GELS").Split(':'); static readonly string _demande = _voulu[0];
    public static readonly bool Actif = _demande != "";
    static readonly List<string> _faits = new(); static readonly List<(double fil, double montre)> _images = new();
    ulong _fil, _montre, _fin; int _n;

    /// <summary>Ce qui vient d'être fait : nommé dans le relevé de l'image en cours.</summary>
    public static void Marque(string quoi) { if (Actif) { _faits.Add(quoi); GD.Print($"[départ] {Time.GetTicksMsec(),7} ms  {quoi}   ({Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1048576:0} Mo de textures, {Performance.GetMonitor(Performance.Monitor.RenderBufferMemUsed) / 1048576:0} de tampons)"); } }

    /// <summary>Programmes de la carte graphique préparés jusqu'ici : interface, formes, surfaces, puis ceux préparés au moment de dessiner, qui font attendre.</summary>
    static readonly Performance.Monitor[] _programmes = { Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface, Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization };
    static string Programmes() => string.Join("/", _programmes.Select(m => (int)Performance.GetMonitor(m)));
    string _avant = "";

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; ProcessPriority = -1000; (_fil, _montre) = (World.Sauvages.Depart(), Time.GetTicksUsec());
        _fin = double.TryParse(_demande, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s > 0 ? Time.GetTicksMsec() + (ulong)(s * 1000) : ulong.MaxValue; Marque("premier nœud du jeu");
    }

    public override void _Process(double delta)
    {
        ulong f = World.Sauvages.Depart(), m = Time.GetTicksUsec(); double fil = (f - _fil) / 1000.0, montre = (m - _montre) / 1000.0; (_fil, _montre) = (f, m); _images.Add((fil, montre));
        string pr = Programmes(); if (pr != _avant) _faits.Add($"programmes {_avant = pr}");
        if (montre > 50 || fil > 20) GD.Print($"[gel] {m / 1000,7} ms  image {_n} : {montre,6:0} ms à la montre, {fil,6:0} ms de fil{(_faits.Count > 0 ? " ; " + string.Join(", ", _faits) : "")}");
        _faits.Clear(); _n++; Part(); if (m / 1000 < _fin) return;
        Bilan("jusqu'ici"); GetTree().Quit();
    }

    ulong _pret; int _etape = -1, _scene; readonly string[] _route = _voulu.Length > 1 ? _voulu[1].Split('+') : Array.Empty<string>();
    /// <summary>« 60:World:0 » : une fois le titre prêt, part vers une planète comme si le joueur la choisissait ; « 60:World:2 » : deux secondes après le lancement, titre en plein travail.
    /// « 90:Cellule+Generateur+Builder:0 » : plusieurs scènes à la suite, trois secondes dans chacune une fois qu'elle est prête.</summary>
    void Part()
    {
        if (_route.Length == 0) return; ulong t = Time.GetTicksMsec(); var s = GetTree().CurrentScene; _scene++;
        if (_etape < 0) { double delai = _voulu.Length > 2 ? double.Parse(_voulu[2], CultureInfo.InvariantCulture) : 0; if (delai > 0 ? t < delai * 1000 : s is not World.Titre { Pret: true }) return; Bilan("titre"); }
        else
        {
            if (_pret == 0) { if (s?.SceneFilePath == $"res://scenes/{_route[_etape]}.tscn" && Prete(s)) { _pret = t; Marque(s is World.Monde ? "premier pas possible" : $"{_route[_etape]} : prête"); Bilan($"entrée dans {_route[_etape]}"); } return; }
            if (_etape == _route.Length - 1 || t - _pret < 3000) return; Bilan($"séjour dans {_route[_etape]}");
        }
        var vers = _route[++_etape]; (_pret, _scene) = (0, 0); Marque($"départ vers {vers}"); if (vers == "World") { Session.Planete = World.ParamPlanete.Hasard(7); Session.Current = CreatureBlueprint.Pure("loup"); }
        if (vers == "Cellule") Cellule.Gardee.AReprendre = Cellule.Gardee.Lit();
        if (vers == "Generateur") { Session.Heritage = new Cellule.Heritage { Milieu = "terre", Regime = "Chair", Adn = 60, Trait = "Véloce" }; Session.Planete = null; Session.Lignee = null; }
        if (s is World.Generateur g && vers == "Builder") g.Vit(); else if (vers is "Cellule" or "Generateur" or "Builder") World.Traversee.Va(GetTree(), vers); else GetTree().ChangeSceneToFile($"res://scenes/{vers}.tscn");
    }
    bool Prete(Node s) => !World.Traversee.Ouvert && s switch { World.Monde m => m.Ouvert, Cellule.PhaseCellule c => c.Prete, World.Generateur g => g.Pret, _ => _scene > 6 };

    /// <summary>Résume les images depuis le dernier bilan.</summary>
    public static void Bilan(string quoi)
    {
        if (!Actif || _images.Count == 0) return; string Pires(Func<(double fil, double montre), double> q) => string.Join(", ", _images.Select(q).OrderByDescending(x => x).Take(6).Select(x => $"{x:0}"));
        GD.Print($"[gel] {quoi} : {_images.Count} images ; pires à la montre {Pires(x => x.montre)} ms, pires de fil {Pires(x => x.fil)} ms ; {_images.Count(x => x.fil > 33)} images au-dessus de 33 ms de fil, {_images.Count(x => x.fil > 100)} au-dessus de 100"); _images.Clear();
    }
}
