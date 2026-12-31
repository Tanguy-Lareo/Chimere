using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.BuilderUi;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// La partie en cours sur une planète : ce que rapporte chaque acte de vie, le nid où l'on naît et où l'on évolue,
/// les siens, les âges de la lignée. Présente seulement quand une lignée est ouverte.
/// </summary>
public partial class Aventure : Node
{
    public Lignee L { get; private set; }
    public Nid Foyer { get; private set; }
    public Guide Guide { get; private set; }
    /// <summary>Rayon autour du nid où l'on peut évoluer.</summary>
    public const float Pres = 8f;
    Monde _m; Label _ligne, _but; float _t; int _age; Nid _nidIci; readonly HashSet<int> _lieux, _regions; float _tSauve;

    /// <summary>Lieux déjà vus par cette lignée : le carnet de la planète peut en connaître d'autres.</summary>
    public HashSet<int> Lieux => _lieux;

    public Aventure() { _lieux = new(); _regions = new(); }

    public void Prepare(Monde m, Lignee l)
    {
        _m = m; L = l; _age = l.Age; var s = m.Sauvages; var g = m.Globe;
        foreach (var i in l.F.Lieux) _lieux.Add(i); foreach (var i in l.F.Regions) _regions.Add(i);
        foreach (var (k, v) in l.F.Liens) s.Liens[k] = v;
        s.MaxAllies = l.MaxAllies;
        // Le nid est à quelques pas de l'arrivée, sur un sol praticable, ou au fond de l'eau pour une bête marine.
        var b = Planete.Base(g.Arrivee); var dir = g.Arrivee; float note = 1e9f;
        for (int i = 0; i < 40; i++)
        {
            float a = i * 2.4f, r = 5f + i * 0.12f; var d = (g.Arrivee * g.P.Rayon + (b.X * Mathf.Cos(a) + b.Z * Mathf.Sin(a)) * r).Normalized();
            float n = (1 - g.P.Aplomb(d)) * 30f + (m.Joueur.Aquatique ? (g.P.Altitude(d) > -2.5f ? 50 : 0) : g.P.Altitude(d) < 0.5f ? 50 : 0) + r * 0.05f; if (n < note) { note = n; dir = d; }
        }
        Foyer = s.FondeFoyer(dir, Session.Current, 1 + Mathf.Min(l.Age, 2));
        m.Survie.Mange += Mange; s.Tuee += Tuee; s.Alliance += Alliance; m.Exploration.Atteint += Lieu; m.Exploration.Entre += Region;
        _ligne = Hud.Texte(17, 1, new Color(0.62f, 0.90f, 0.86f)); _but = Hud.Texte(15, 1, new Color(0.90f, 0.88f, 0.82f, 0.92f));
        m.Hud.Jauges.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) }); m.Hud.Jauges.AddChild(_ligne); m.Hud.Jauges.AddChild(_but);
        Guide = new Guide { Name = "Guide" }; AddChild(Guide); Guide.Prepare(m, this);
        Affiche();
    }

    // ---------- Gains ----------

    /// <summary>Don venu d'ailleurs que de la vie ordinaire.</summary>
    public void Recoit(int adn, string quoi) => Gagne(adn, quoi);
    /// <summary>Trace du Moissonneur : un peu d'ADN, et des pièces que rien ne porte sur ce monde.</summary>
    public void Contact(int adn, string quoi, int pieces, Random r) => Gagne(adn, Suite(quoi, L.Contact(pieces, r)));

    /// <summary>Prise sur le grand prédateur : de l'ADN, et ses pièces les plus rares.</summary>
    public void Trophee(int adn, string quoi, CreatureBlueprint plan, int pieces) => Gagne(adn, Suite(quoi, L.Apprend(plan, pieces)));

    Vie Vit => _m.Joueur.Aquatique ? Vie.Eau : _m.Joueur.Aisance >= 1f ? Vie.Air : Vie.Terre;

    /// <summary>Une trouvaille au bord du chemin : presque rien, et une phrase.</summary>
    public void Vestige(string phrase) => Gagne(Rythme.Vestige, phrase, 2.5f);

    void Gagne(int adn, string quoi, float tient = 0)
    {
        adn = Rythme.Gain(adn, L.Age, Vit); L.Gagne(adn); _m.Hud.Note(string.Join("   ·   ", new[] { adn > 0 ? $"+{adn} ADN" : "", quoi }.Where(x => x != "")), tient); _tSauve = Mathf.Max(_tSauve, 0.01f);
        if (L.Age > _age)
        {
            _age = L.Age; _m.Sauvages.MaxAllies = L.MaxAllies; Foyer.Effectif = 1 + Mathf.Min(L.Age, 2);
            bool fin = L.Prochain == 0; if (fin) L.F.Finie = true;
            _m.Hud.Annonce(fin ? "LA LIGNÉE S’ÉVEILLE" : $"ÂGE {Romain(_age)}", L.NomAge, fin
                ? $"Plus rien sur {_m.Globe.P.Param.Nom} n’ignore ton nom. Ce qui dort sous ce crâne commence à compter les étoiles."
                : $"Les tiens sont plus nombreux et plus robustes. {L.MaxAllies} bêtes peuvent désormais te suivre.");
        }
        Affiche();
    }

    static string Romain(int a) => new[] { "I", "II", "III", "IV", "V", "VI" }[Mathf.Clamp(a, 0, 5)];
    static string Appris(List<PartDef> l) => l.Count == 0 ? "" : "appris : " + string.Join(", ", l.Select(d => d.DisplayName.ToLowerInvariant()));

    void Mange(string aliment, Espece e)
    {
        L.F.Repas++;
        int adn = aliment switch { "fruit" => Rythme.Fruit, "plante_coriace" => Rythme.Plante, "proie" => Rythme.Proie, "poisson" => Rythme.Poisson, "carcasse" => Rythme.Carcasse, _ => 0 };
        if (adn == 0 || e == Foyer.E) return;
        // Goûter une espèce pour la première fois apprend quelque chose d'elle.
        if (e != null && !L.F.Especes.Contains(e.Id)) { L.F.Especes.Add(e.Id); Gagne(adn + Rythme.Gout, Suite($"tu goûtes {(e.Unique ? "à" : "au")} {e.Nom}", L.Apprend(e.Plan, 1))); return; }
        Gagne(adn, "");
    }

    static string Suite(string a, List<PartDef> l) => l.Count == 0 ? a : $"{a}   ·   {Appris(l)}";

    /// <summary>Alliances et victoires : le supplément de l'âge et du milieu.</summary>
    int Rencontre(int adn) => Mathf.RoundToInt(adn * Rythme.Rencontres[(int)Vit][Mathf.Clamp(L.Age, 0, 5)]);

    void Tuee(Sauvage s, bool parJoueur)
    {
        if (!parJoueur || s.E == Foyer.E || s.E.Unique) return;   // le grand prédateur a sa propre récompense
        L.F.Victoires++; bool neuve = !L.F.Abattues.Contains(s.E.Id); if (neuve) L.F.Abattues.Add(s.E.Id);
        Gagne(Rencontre(Mathf.RoundToInt(s.E.Adn * Rythme.Victoire) + (neuve && L.Age >= Rythme.PremiereDes ? Rythme.Premiere : 0)), Suite("", L.Apprend(s.E.Plan, 1)).TrimStart(' ', '·'));
    }

    void Alliance(Espece e)
    {
        if (e == Foyer.E) return; bool neuve = !L.F.Alliees.Contains(e.Id); if (neuve) L.F.Alliees.Add(e.Id);
        Gagne(Rencontre(neuve ? Rythme.Alliance : Rythme.AllianceConnue), Suite($"les {e.Nom} sont tes alliés{(neuve && _m.Sauvages.Nids.Any(n => n.E == e && Accueille(n)) ? ", leur nid t’est ouvert" : "")}", L.Apprend(e.Plan, 1)));
    }

    void Lieu(Lieu l)
    {
        if (_lieux.Contains(l.Id)) return; int loin = Rythme.Loin(Foyer.Dir.AngleTo(l.Dir) * _m.Globe.P.Rayon, Vit); _lieux.Add(l.Id); L.F.Lieux.Add(l.Id);
        // L'atelier en dit plus que les autres : trois pièces d'un coup.
        if (l.Fond != null) { var vus = Enumerable.Range(0, 3).Select(i => L.Revele(l.Graine + i * 101)).Where(x => x != null).ToList(); Gagne(Rythme.LieuProfond + loin, vus.Count == 0 ? "" : Appris(vus)); return; }
        if (LieuNoye(l, loin)) return;
        var d = L.Revele(l.Graine); Gagne(Rythme.Lieu + loin, d == null ? "" : Appris(new() { d }));
    }

    /// <summary>Les lieux noyés ne donnent pas tous la même chose : chacun donne ce qu'il est.</summary>
    bool LieuNoye(Lieu l, int loin)
    {
        var s = _m.Survie;
        switch (l.Genre)
        {
            case GenreMystere.CarcasseHabitee:   // elle nourrit, et une gueule s'y apprend
                s.Faim = s.FaimMax; Gagne(Rythme.LieuCarcasse + loin, Suite("rassasié", L.Revele(l.Graine, d => d.Type is PartType.Bouche or PartType.Tete) is { } b ? new() { b } : new())); return true;
            case GenreMystere.GouffreQuiRespire:   // il rend le souffle, et beaucoup d'ADN
                s.Souffle = s.SouffleMax; s.Endurance = s.EnduranceMax; s.Vie = s.VieMax; Gagne(Rythme.LieuGouffre + loin, "son souffle referme tes plaies"); return true;
            case GenreMystere.ChampDOeufs:   // deux corps possibles
                var p = new[] { L.Revele(l.Graine), L.Revele(l.Graine + 1) }.Where(d => d != null).ToList(); Gagne(Rythme.LieuOeufs + loin, p.Count == 0 ? "" : Appris(p)); return true;
            case GenreMystere.Enlises:   // ils ont tout vu : les lieux les plus proches paraissent sur la carte
                var x = _m.Exploration; var v = _m.Globe.P.Lieux.Where(o => o.Id != l.Id && !_lieux.Contains(o.Id) && !x.Carnet.Lieux.Contains(o.Id)).OrderBy(o => o.Dir.DistanceTo(l.Dir) * (o.Marin == _m.Joueur.Aquatique ? 1f : 1.6f)).Take(4).ToList();
                foreach (var o in v) x.Carnet.Entrevus.Add(o.Id); x.Carnet.Enregistre(); Gagne(Rythme.LieuEnlises + loin, v.Count == 0 ? "" : $"ils regardent {Ou(v[0].Dir)} ; {(v.Count > 1 ? $"{v.Count} lieux paraissent" : "un lieu paraît")} sur ta carte"); return true;
            default: return false;
        }
    }

    void Region(int i)
    {
        bool premiere = _regions.Count == 0; if (!_regions.Add(i)) return; L.F.Regions.Add(i); if (!premiere) Gagne(Rythme.Terre, "terre nouvelle");
    }

    // ---------- Nid ----------

    public float Distance => Foyer == null ? 1e9f : new Vector2(_m.Sauvages.Place(Foyer).X - _m.Joueur.GlobalPosition.X, _m.Sauvages.Place(Foyer).Z - _m.Joueur.GlobalPosition.Z).Length();

    float Loin(Nid n) { var v = _m.Sauvages.Place(n) - _m.Joueur.GlobalPosition; return new Vector2(v.X, v.Z).Length(); }

    /// <summary>Ce nid laisse-t-il la lignée changer de corps ? Le sien toujours ; celui d'une espèce alliée tant que le lien est plein et qu'il y reste quelqu'un. Les tanières du fond des montagnes, non.</summary>
    public bool Accueille(Nid n) => n == Foyer || Rythme.EvolueChezAllies && n.Sol == null && !n.E.Unique && n.Effectif > n.Morts && _m.Sauvages.Lien(n.E) >= 0.999f;

    /// <summary>Le nid d'alliés le plus proche où l'on puisse changer de corps, ou rien.</summary>
    public Nid ChezAllies { get { var h = _m.Globe.Ici(_m.Joueur.GlobalPosition); Nid mieux = null; float d = 9f; foreach (var n in _m.Sauvages.Nids) if (n != Foyer && n.Dir.DistanceTo(h) is var l && l < d && Accueille(n)) { d = l; mieux = n; } return mieux; } }

    /// <summary>Le plus proche des nids où l'on peut changer de corps, et ce qui en sépare (m, à plat).</summary>
    public Nid Proche => ChezAllies is { } a && Loin(a) < Distance ? a : Foyer;
    public float DistanceNid => Foyer == null ? 1e9f : Loin(Proche);
    public bool AuNid => DistanceNid < Pres;

    /// <summary>Touche N : au nid, le sien ou celui d'alliés, la lignée évolue ; ailleurs, l'instinct dit où il se trouve.</summary>
    public void Nid()
    {
        if (_m.Survie.Mort) return; var n = Proche;
        // Changée chez des alliés, la bête y rouvre les yeux ; morte, elle renaît chez elle.
        if (Loin(n) < Pres) { L.Retour = n == Foyer ? null : _m.Globe.Ici(_m.Joueur.GlobalPosition); Evolue(); return; }
        _m.Hud.Note($"Ton nid est {Ou(Foyer.Dir)}{(n == Foyer ? "" : $"   ·   celui des {n.E.Nom}, tes alliés, {Ou(n.Dir)}")}");
    }

    /// <summary>« sur ta gauche, à 230 m » : où se trouve ce point de la planète, vu de la caméra.</summary>
    public string Ou(Vector3 dir)
    {
        float d = dir.AngleTo(_m.Globe.Ici(_m.Joueur.GlobalPosition)) * _m.Globe.P.Rayon;
        return $"{Cote(_m.Globe.VersScene(dir * _m.Globe.P.Rayon))}, à {(d < 1000 ? $"{Mathf.Round(d / 10) * 10:0} m" : $"{d / 1000:0.0} km")}";
    }

    /// <summary>« sur ta gauche » : de quel côté de la caméra se trouve ce point de la scène. Loin sur la sphère, la direction se lit dans le plan tangent.</summary>
    public string Cote(Vector3 p)
    {
        var v = p - _m.Joueur.GlobalPosition; float a = Mathf.AngleDifference(_m.Cam.Lacet + Mathf.Pi, Mathf.Atan2(v.X, v.Z));
        return Mathf.Abs(a) < 0.5f ? "droit devant" : Mathf.Abs(a) > 2.6f ? "derrière toi" : a > 0 ? "sur ta gauche" : "sur ta droite";
    }

    void Evolue()
    {
        Garde(); GetTree().Paused = false; Input.MouseMode = Input.MouseModeEnum.Visible;
        GetTree().ChangeSceneToFile("res://scenes/Builder.tscn");
    }

    /// <summary>La créature meurt : un peu d'ADN libre se perd avec elle.</summary>
    public string Meurt() { int p = L.Meurt(Session.Current); Affiche(); return p > 0 ? $"{p} ADN perdu{(p > 1 ? "s" : "")} avec elle." : ""; }

    public void Garde()
    {
        L.F.Liens = _m.Sauvages.Liens.Where(kv => kv.Key != Foyer.E.Id).ToDictionary(kv => kv.Key, kv => kv.Value); L.Enregistre(); _tSauve = 0;
    }

    public override void _ExitTree() { if (L != null) Garde(); }

    // ---------- Affichage ----------

    void Affiche()
    {
        int reste = L.Reste(Session.Current); string age = $"Âge {Romain(L.Age)}  {L.NomAge}";
        _m.Survie.Fortifie(); string fort = L.DitRenfort(Session.Current); _ligne.Text = $"ADN  {reste} libre{(reste > 1 ? "s" : "")}{(fort == "" ? "" : $"   ·   {fort}")}"; _but.Text = L.Prochain > 0 ? $"{age}    {L.Adn} / {L.Prochain} ADN" : age;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta; _t -= dt;
        if (_tSauve > 0) { _tSauve += dt; if (_tSauve > 6f) Garde(); }
        if (_t > 0) return; _t = 0.2f; var ici = Proche; if (Loin(ici) >= Pres) ici = null;
        if (ici != _nidIci) { _nidIci = ici; _m.Hud.AideNid(ici != null ? "N  évoluer" : "N  nid"); if (ici != null && L.Reste(Session.Current) >= 10) _m.Hud.Note(ici == Foyer ? "Au nid, ta lignée peut changer de corps   (N)" : $"Les {ici.E.Nom} te laissent leur nid : ta lignée peut y changer de corps   (N)"); }
    }
}
