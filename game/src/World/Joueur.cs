using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.World;

/// <summary>
/// Corps physique du joueur : porte la créature assemblée, la fait marcher, nager, sauter, grimper.
/// La créature affichée suit le corps avec interpolation (elle est « TopLevel »), si bien que la marche
/// procédurale voit un déplacement continu quelle que soit la fréquence d'affichage.
/// </summary>
public partial class Joueur : CharacterBody3D
{
    public Creature Bete { get; private set; }
    /// <summary>Direction voulue dans le plan (monde), longueur 0 à 1. Écrite par les commandes ou la marche automatique.</summary>
    public Vector3 Voulu;
    public bool Sprint, SautDemande, ToucheSaut;
    /// <summary>Modulé par la survie : 1 = en forme, moins = épuisé.</summary>
    public float Forme = 1f;
    public bool PeutSprinter = true;
    public bool Actif = true;
    /// <summary>Point vers lequel la bête se tourne quand elle ne marche pas (ce qu'elle mange, ce qu'elle attaque).</summary>
    public Vector3? Vise;
    /// <summary>Vrai pendant qu'elle saisit quelque chose : elle ne s'en va qu'à petits pas.</summary>
    public bool Retenu;
    /// <summary>Soulevée par une lumière venue d'en haut : vitesse de montée imposée, vers un axe.</summary>
    public float Porte; public Vector3 Attire;
    float _frappe = -1f, _elanSup;
    bool _surProie;

    /// <summary>Attaque droit devant, ou vers un point. Rend faux si un coup est déjà en cours.</summary>
    public bool Frappe(Vector3? at)
    {
        if (Bete == null || !Actif || !Bete.Walker.Strike(at)) return false;
        _frappe = 0; Vise = at; _surProie = at != null; _elanSup = _vitesse;
        return true;
    }

    public bool Nage { get; private set; }
    /// <summary>Sous la surface : elle va et vient en profondeur.</summary>
    public bool Plonge { get; private set; }
    /// <summary>Courant subi en plongée (m/s), à redonner à chaque instant par ce qui le produit.</summary>
    public Vector3 Courant;
    /// <summary>Elle vit dans l'eau ; à terre, elle échoue.</summary>
    public bool Aquatique { get; private set; }
    public bool Echouee => Aquatique && !Nage && _enAir < 0.3f;
    /// <summary>Marine portée par des bras (poulpe) ou griffée aux palmes (« rive » : phoque) : hors de l'eau elle rampe à son allure et sèche lentement, au lieu de se débattre sur place.</summary>
    public bool Rampe => Aquatique && (Bete?.Legs.Count > 0 || SurRive);
    /// <summary>Sans pattes, elle se hisse sur la rive à coups de reins ; si elle respire l’air, elle peut y rester.</summary>
    public bool SurRive => Aquatique && Bete?.Legs.Count == 0 && Bete.Stats.Has("rive");
    /// <summary>Allure la plus vive à terre (m/s), telle que le jeu la prévoit pour cette bête.</summary>
    public float CourseTerre => SurRive ? 0.9f + 1.1f * Mathf.Sqrt(Longueur) : Aquatique && !Rampe ? 0.6f : Course;
    /// <summary>Bête de fond (« fond ») posée sur le lit de la mer ou d'un lac : elle y marche de toutes ses pattes au lieu de nager. Nage et Plonge restent vrais.</summary>
    public bool AuFond { get; private set; }
    bool _deFond;
    /// <summary>Pente du regard, de −1 (vers le fond) à 1 : sous l'eau, avancer suit le regard.</summary>
    public float Pente;
    /// <summary>Profondeur du dos sous la surface (m).</summary>
    public float Fond => Mathf.Max(0, _ile.Eau(GlobalPosition.X, GlobalPosition.Z) - GlobalPosition.Y - HauteurCorps);
    /// <summary>Elle vient de crever la surface d'un bond.</summary>
    public event System.Action Bond;
    float _bond;
    /// <summary>Un corps creux et gras (« flotte ») repose sur l'eau au lieu d'y tremper jusqu'au dos : il s'y tient sans se fatiguer.</summary>
    public bool Flotte { get; private set; }
    /// <summary>Hauteur de la bête sous la ligne d'eau quand elle nage en surface (m).</summary>
    public float Flottaison { get; private set; } = 0.77f;

    /// <summary>En vol : ailes déployées. <see cref="Aisance"/> dit si elle s'élève (1 et plus) ou plane seulement (0,5 à 1).</summary>
    public bool EnVol { get; private set; }
    float _tBute; Vector3 _bute;
    public float Aisance { get; private set; }
    /// <summary>Hauteur au-dessus du sol ou de l'eau.</summary>
    public float Altitude { get; private set; }
    /// <summary>Descendre en piqué.</summary>
    public bool Pique;
    /// <summary>À pas de loup : au sol, la même touche fait avancer lentement et tapie, et les bêtes s'inquiètent plus tard.</summary>
    public bool Furtive => Pique && !Sprint && !Nage && !EnVol;
    /// <summary>Elle bat des ailes : cela l'épuise.</summary>
    public bool Bat { get; private set; }
    public event Action Envol;
    float _tVol, _roulis, _tangue, _virage; const float Plafond = 85f;
    public bool EnGrimpe { get; private set; }
    public bool EnSprint { get; private set; }
    public float VitesseSol { get; private set; }
    public float ProfondeurEau { get; private set; }
    public event Action AuLarge;

    // Mesures de la créature, avec secours si elle est vide.
    public float HauteurCorps = 0.9f, Longueur = 1.8f, Largeur = 0.7f, Course = 5f, Marche = 2.3f, VitNage = 1.5f, Saut = 0.8f, Portee = 1.2f, Sommet = 1.4f;
    bool _grimpe;
    /// <summary>Rayon du corps solide (m).</summary>
    public float RayonCorps => _rayon;
    float _rayon, _cap, _capAffiche, _tourMax, _vitesse, _enAir, _grimpeTemps, _mouillee, _surPlace, _tTemoin, _degage; Vector3 _temoin, _fuite; int _cote = 1;
    Vector3 _posAvant, _posApres;
    float _monte;
    Terrain _ile;
    Node3D _visuel;
    const float Gravite = 17f;

    public Vector3 PositionAffichee => _visuel?.GlobalPosition ?? GlobalPosition;
    public float Cap => _cap;
    public Vector3 Avant => new(Mathf.Sin(_cap), 0, Mathf.Cos(_cap));

    /// <summary>Trait légué par la cellule : il ne joue que pendant une partie.</summary>
    bool Trait(string nom) => _ile is Globe && Session.Lignee?.A(nom) == true;

    public void Prepare(CreatureBlueprint bp, Terrain ile)
    {
        Name = "Joueur";
        _ile = ile;
        CollisionLayer = 2; CollisionMask = 1 | 4;
        if (bp != null && bp.IsPlayable) Bete = CreatureAssembler.Build(bp);
        if (Bete != null)
        {
            HauteurCorps = Mathf.Max(Bete.StandHeight, 0.2f); Longueur = Mathf.Max(Bete.BodyLength, 0.6f); Largeur = Mathf.Max(Bete.BodyWidth, 0.25f);
            float vif = Trait("Véloce") ? 1.1f : 1f; Course = Bete.RunSpeed * vif; Marche = Bete.WalkSpeed * vif; VitNage = Bete.Aquatique ? Bete.SwimSpeed : Mathf.Max(1.2f, Bete.SwimSpeed);   // la plus mauvaise nageuse passe une rivière
            Saut = Bete.JumpHeight; Portee = Bete.Reach; Sommet = Bete.TopHeight;
            Aquatique = Bete.Aquatique; _deFond = Bete.Stats.Has("fond") && Bete.Legs.Count > 0; _grimpe = Bete.Stats.Has("grimpe"); Aisance = Bete.Wings.Count > 0 ? Bete.Stats.Aisance : 0f;
            Flotte = Bete.Stats.Has("flotte") && !Aquatique; Flottaison = HauteurCorps * 0.86f;
            if (Flotte && Bete.Parts.TryGetValue(Slots.Corps, out var tronc))
            {
                var b = SeamFuser.OwnMeshes(tronc).Select(m => PartValidator.RelativeTransform(m, Bete) * m.GetAabb()).Aggregate((x, y) => x.Merge(y));
                Flottaison = Mathf.Clamp(b.Position.Y + 0.44f * b.Size.Y, 0.1f, Flottaison);
            }
            Bete.Walker.GroundProbe = p => SolSous(p);
            _visuel = Bete;
        }
        else
        {
            // Secours : aucune pièce valide dans le registre.
            _visuel = new Node3D();
            _visuel.AddChild(new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.7f, RadialSegments = 8, Rings = 2 },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.18f, 0.15f), Roughness = 1f },
                RotationDegrees = new Vector3(90, 0, 0), Position = new Vector3(0, 0.75f, 0),
            });
        }
        _visuel.TopLevel = true;
        AddChild(_visuel);

        _rayon = Mathf.Clamp(Mathf.Max(Largeur * 0.5f, Longueur * 0.17f), 0.28f, Mathf.Clamp(0.5f * HauteurCorps, 0.85f, 1.4f));
        float haut = Mathf.Max(_rayon * 2f + 0.02f, HauteurCorps + _rayon * 0.6f);
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = _rayon, Height = haut }, Position = new Vector3(0, haut * 0.5f, 0) });
        FloorMaxAngle = Mathf.DegToRad(_grimpe ? 64f : 47f);
        FloorSnapLength = 0.45f; FloorStopOnSlope = true; FloorConstantSpeed = false; MaxSlides = 5;
        // Les grosses bêtes tournent lentement.
        float masse = Bete?.Stats.Weight ?? 150f;
        _tourMax = Mathf.Clamp(6.2f - Longueur * 0.75f - masse * 0.0035f, 1.7f, 5.5f);
    }

    /// <param name="dedans">Vrai : sur l'étage de p.Y, qui peut être celui d'une galerie ; faux : toujours dehors.</param>
    public void Place(Vector3 p, float cap, bool dedans = false)
    {
        p.Y = Mathf.Max(dedans ? _ile.HeightAt(p.X, p.Z, p.Y) : _ile.HeightAt(p.X, p.Z), -Flottaison) + 0.05f;
        GlobalPosition = p; _dehors = p.Y >= _ile.HeightAt(p.X, p.Z) - 0.35f; _posAvant = _posApres = _temoin = p; _surPlace = _degage = _clouee = 0; _issue = null; _libres.Clear(); _miettes.Clear(); _tPietine = 0;
        EnVol = Plonge = AuFond = false; _monte = _bond = 0; _roulis = _tangue = 0; _cap = _capAffiche = cap; Velocity = Vector3.Zero; _vitesse = 0;
        _visuel.GlobalTransform = new Transform3D(new Basis(Vector3.Up, cap), p); Bete?.Walker.Arrive();
    }

    // ---------- Clouée ----------
    // Entre un versant et le bord d'un rocher, le corps se prend dans deux surfaces à la fois et le moteur physique ne sait plus l'en sortir :
    // ni marche, ni saut, ni recul. Une bête qui pousse sans bouger du tout s'arrache alors vers le dernier endroit où elle allait librement.
    // De même si elle tourne en rond dans un piège d'un mètre, entre des cristaux, après avoir cherché l'issue de plusieurs côtés : elle revient sur ses pas.

    bool _dehors;
    readonly List<Vector3> _libres = new(); float _clouee; Vector3? _issue; float _tIssue;
    /// <summary>Fois où elle a dû s'arracher (essais).</summary>
    public int Arrachees { get; private set; }

    /// <summary>Un point tous les trois mètres de son chemin ; là où elle piétine, depuis quand, et de quels côtés elle a poussé (huit directions).</summary>
    readonly List<Vector3> _miettes = new(); Vector3 _pietine; float _tPietine; int _cotes;

    void Temoigne(Vector3 pos, float force)
    {
        if (_ile is not Globe g) return; float fait = pos.DistanceTo(_temoin); var ici = g.VersPlanete(pos);
        if (_miettes.Count == 0 || _miettes[^1].DistanceTo(ici) > 3f) { _miettes.Add(ici); if (_miettes.Count > 8) _miettes.RemoveAt(0); }
        if (_pietine.DistanceTo(ici.Normalized()) * g.P.Rayon > 1.3f || EnVol || EnGrimpe || Retenu || Coincee || _frappe >= 0 || Porte > 0) { _pietine = ici.Normalized(); _tPietine = 0; _cotes = 0; }
        else if (force > 0.5f) { _tPietine += _tTemoin; _cotes |= 1 << Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(Voulu.X, Voulu.Z) / (Mathf.Pi / 4)), 8); }
        if (_tPietine > 5f && System.Numerics.BitOperations.PopCount((uint)_cotes) >= 3) { _tPietine = 0; _cotes = 0; _issue = Issue(g, pos, _miettes, 2f); _tIssue = 0; if (_issue != null) { Arrachees++; return; } }
        if (fait > 0.5f && (IsOnFloor() || Nage)) { _libres.Add(ici); if (_libres.Count > 8) _libres.RemoveAt(0); }
        _clouee = force > 0.5f && fait < 0.03f && (!Nage || !Plonge && IsOnFloor()) && !EnVol && !EnGrimpe && !Retenu && !Coincee && _frappe < 0 && Porte <= 0 ? _clouee + _tTemoin : 0;
        if (_clouee > 1.5f) { _clouee = 0; _issue = Issue(g, pos, _libres, 0.8f); _tIssue = 0; if (_issue != null) Arrachees++; }
    }

    /// <summary>Un endroit proche où le corps tient sans rien toucher : sur ses pas si possible, sinon le plus près.</summary>
    Vector3? Issue(Globe g, Vector3 pos, List<Vector3> pas, float loin)
    {
        var essai = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = _rayon * 0.9f, Height = Mathf.Max(_rayon * 1.8f + 0.02f, HauteurCorps + _rayon * 0.4f) }, CollisionMask = CollisionMask, Exclude = new Godot.Collections.Array<Rid> { GetRid() } }; var espace = GetWorld3D().DirectSpaceState;
        bool Tient(Vector3 q) { essai.Transform = new Transform3D(Basis.Identity, q + Vector3.Up * (0.25f + 0.5f * ((CapsuleShape3D)essai.Shape).Height)); return espace.IntersectShape(essai, 1).Count == 0; }
        for (int i = pas.Count - 1; i >= 0; i--) { var q = g.VersScene(pas[i]); if (q.DistanceTo(pos) is var d && d > loin && d < 14f && Tient(q) && !g.Separe(pos, q)) return pas[i]; }
        // Pas de souvenir : au large d'abord, là où il y a de la place autour du corps, sinon là où il tient tout juste.
        var c = (CapsuleShape3D)essai.Shape; float r0 = c.Radius, h0 = c.Height; foreach (float ample in new[] { 1.8f, 1f }) { c.Height = h0 * Mathf.Max(1f, ample * 1.1f); c.Radius = r0 * ample; for (float l = loin; l < 12f; l += 0.6f) for (int k = 0; k < 12; k++) { var q = pos + new Vector3(Mathf.Sin(k * 0.5236f), 0, Mathf.Cos(k * 0.5236f)) * l; q.Y = Mathf.Max(g.HeightAt(q.X, q.Z, pos.Y + 1f), Nage ? pos.Y : -99f) + 0.05f; if (Mathf.Abs(q.Y - pos.Y) < l + 1f && Tient(q) && !g.Separe(pos, q)) return g.VersPlanete(q); } }
        return null;
    }

    /// <summary>Elle s'extrait, en un instant mais sans saut d'image. Rend vrai tant que cela dure.</summary>
    bool Arrache(float dt)
    {
        if (_issue is not { } but || _ile is not Globe g) return false; var la = g.VersScene(but); _tIssue += dt; var va = GlobalPosition.MoveToward(la, 5f * dt); if (_dehors) va.Y = Mathf.Max(va.Y, _ile.HeightAt(va.X, va.Z)); GlobalPosition = va; Velocity = Vector3.Zero; _vitesse = VitesseSol = 0; _surPlace = _degage = 0; _enAir = 0; _posApres = _temoin = GlobalPosition;
        if (new Vector2(va.X - la.X, va.Z - la.Z).Length() < 0.02f && Mathf.Abs(va.Y - la.Y) < 0.6f || _tIssue > 4f) _issue = null; return true;
    }

    /// <summary>Sol sous un point : rochers compris (lancer de rayon), sinon carte de hauteur.</summary>
    float SolSous(Vector3 p)
    {
        float h = _ile.HeightAt(p.X, p.Z, _posApres.Y);
        var espace = GetWorld3D()?.DirectSpaceState;
        if (espace == null) return h;
        float y0 = _posApres.Y + Mathf.Max(0.55f, HauteurCorps * 0.6f);
        if (h > y0) return Mathf.Min(h, y0);   // talus plus haut que l'épaule
        using var r = Rayon.Lance(espace, new Vector3(p.X, y0, p.Z), new Vector3(p.X, h - 0.05f, p.Z));
        return r.Count > 0 ? Mathf.Max(h, r["position"].AsVector3().Y) : h;
    }

    /// <summary>La planète a roulé sous la bête : tout ce qui est mémorisé dans la scène suit le même mouvement.</summary>
    public void Rebase(Transform3D t)
    {
        GlobalPosition = t * GlobalPosition; _temoin = t * _temoin; Velocity = t.Basis * Velocity;
        _posAvant = t * _posAvant; _posApres = t * _posApres;
        if (Vise is { } v) Vise = t * v;
        _visuel.GlobalPosition = t * _visuel.GlobalPosition;
        Bete?.Walker.Rebase(t);
    }

    public override void _PhysicsProcess(double delta)
    {
        using var _poste = Chrono.Poste("joueur, pas");
        if (_ile == null) return;
        float dt = (float)delta;
        _posAvant = _posApres;
        var pos = GlobalPosition;
        var vel = Velocity;
        float sol = _ile.HeightAt(pos.X, pos.Z, pos.Y);
        ProfondeurEau = Mathf.Max(0, _ile.Eau(pos.X, pos.Z) - sol);
        float seuil = Flotte ? Flottaison * (Nage ? 1f : 1.15f) : HauteurCorps * (Nage ? 0.52f : 0.62f);
        bool dansEau = ProfondeurEau > seuil && pos.Y < -Flottaison * 0.465f;
        _bond -= dt; if (_bond > 0) dansEau = false;
        if (dansEau != Nage) { Nage = dansEau; if (!Nage) Plonge = false; else if (Aquatique && vel.Y < -2f) Plonge = true; }
        if (Nage && !Plonge && Actif && Pique && ProfondeurEau > HauteurCorps * 1.2f + 0.5f) Plonge = true;
        // Une bête de fond coule d'elle-même ; Espace la fait remonter. Le pied posé, elle marche.
        if (Nage && !Plonge && _deFond && Aquatique && !ToucheSaut) Plonge = true;
        AuFond = _deFond && Nage && Plonge && !ToucheSaut && Porte <= 0 && (IsOnFloor() || pos.Y - sol < (AuFond ? 0.6f : 0.12f));
        Altitude = pos.Y - Mathf.Max(sol, _ile.Eau(pos.X, pos.Z));
        // Une seconde poussée en l'air ouvre les ailes ; garder la touche enfoncée en retombant aussi. Une bonne voilière décolle de l'eau.
        if (!EnVol && Actif && Aisance >= 0.5f && (Nage ? SautDemande && Aisance >= 1f : !IsOnFloor() && (SautDemande && _enAir > 0.14f || ToucheSaut && Velocity.Y < -1f && Altitude > 1f)))
        { EnVol = true; Nage = false; _tVol = 0; SautDemande = false; vel.Y = Mathf.Max(vel.Y, 4.5f * Mathf.Min(1.2f, Aisance)); Envol?.Invoke(); }
        if (EnVol) { _tVol += dt; if (Nage && _tVol > 0.5f || IsOnFloor() && _tVol > 0.4f) { EnVol = false; _enAir = 0; } else Nage = false; }
        FloorSnapLength = EnVol || Porte > 0 ? 0f : 0.45f;

        var voulu = Actif ? Voulu : Vector3.Zero;
        voulu.Y = 0;
        float force = Mathf.Min(voulu.Length(), 1f);
        EnSprint = Sprint && force > 0.1f && PeutSprinter && !EnGrimpe;

        // Rotation progressive, un peu plus vive à l'arrêt.
        float aligne = 1f;
        if (_frappe >= 0) { _frappe += dt; if (_frappe > 0.7f) { _frappe = -1f; Vise = null; } }
        var cote = Vise is { } vu ? new Vector3(vu.X - pos.X, 0, vu.Z - pos.Z) : Vector3.Zero;
        bool tourne = Actif && cote.Length() > 0.25f && (force <= 0.05f || _frappe >= 0);
        if (force > 0.05f || tourne)
        {
            float but = tourne ? Mathf.Atan2(cote.X, cote.Z) : Mathf.Atan2(voulu.X, voulu.Z);
            float ecart = Mathf.AngleDifference(_cap, but);
            float max = _tourMax * (Trait("Agile") ? 1.3f : 1f) * (Nage ? 0.65f : EnVol ? 0.62f : 1f) * (1.25f - 0.45f * Mathf.Clamp(_vitesse / Mathf.Max(Course, 1f), 0, 1));
            float tour = Mathf.Clamp(ecart * (EnVol ? 3f : 9f) * dt, -max * dt, max * dt); _virage = tour / Mathf.Max(dt, 1e-4f);
            _cap = Mathf.Wrap(_cap + tour, -Mathf.Pi, Mathf.Pi);
            aligne = Mathf.Max(0.12f, Mathf.Cos(Mathf.AngleDifference(_cap, but)));
        }
        var avant = new Vector3(Mathf.Sin(_cap), 0, Mathf.Cos(_cap));

        if (force <= 0.05f && !tourne) _virage = 0;
        float cible, vMax = Mathf.Clamp(Course * 1.55f, Flotte ? 7f : 9f, 17f);   // un corps creux et gras vole lentement
        if (EnVol)
        {
            // Jamais à l'arrêt : sans élan, plus de portance. Le piqué accélère.
            Bat = PeutSprinter && Actif && (ToucheSaut || EnSprint) && !Pique;
            cible = vMax * (Pique ? 1.35f : EnSprint ? 1.2f : force > 0.05f ? 0.85f : Altitude < 4f ? 0.22f : 0.5f);
            force = 1f; aligne = Mathf.Max(0.75f, aligne);
        }
        else if (AuFond) cible = 0.9f * (EnSprint ? Course : Marche * 1.25f);
        // Une bête de mer est chez elle : elle croise et file mieux qu'une bête de terre tombée à l'eau.
        else if (Nage) cible = VitNage * (EnSprint ? Aquatique ? 1.7f : 1.35f : Aquatique ? 1.2f : 1f) * (Plonge ? 1.1f * Mathf.Cos(0.7f * _monte) : 1f);
        else if (Echouee) cible = !Rampe || EnSprint ? CourseTerre : 0.8f * CourseTerre;
        else
        {
            cible = EnSprint ? Course : Marche * (Furtive ? 0.6f : 1.25f);
            // Patauger ralentit ; monter aussi, sauf pour les grimpeurs.
            cible *= 1f - 0.45f * Mathf.Clamp(ProfondeurEau / Mathf.Max(HauteurCorps, 0.1f), 0, 1);
            if (IsOnFloor() && Bete?.Suspendue != true)   // sous une voile, on glisse au-dessus de la pente
            {
                float montee = -GetFloorNormal().Dot(avant);
                if (montee > 0.12f) cible *= Mathf.Lerp(1f, _grimpe ? 0.75f : 0.38f, Bruit.Lisse(0.12f, 0.68f, montee));
            }
        }
        if (!EnVol) Bat = false;
        cible *= force * aligne * (EnVol ? 1f : Forme) * (Retenu ? 0.12f : 1f);
        // Assaut. Sur une proie : l'élan est calé pour que la gueule l'atteigne à l'instant du coup, puis la bête
        // plante ses pattes et reste dessus. Dans le vide : elle se ramasse, puis se jette en avant.
        if (_frappe >= 0 && _surProie)
        {
            bool pied = Bete.Walker.Attack == AttackKind.Patte;   // elle s'arrête sur sa patte d'appui, puis frappe
            float reste = ProceduralWalker.Impact - (pied ? 0.09f : 0f) - _frappe;
            if (reste > 0 && Vise is { } v)
            {
                // Pendant l'armé, on vise d'après la longueur du cou tendu ; ensuite, d'après la gueule réelle.
                float manque = new Vector2(v.X - pos.X, v.Z - pos.Z).Length() - Bete.Walker.StrikeReach;
                if (_frappe > ProceduralWalker.Windup + 0.03f && Bete.Walker.Attack == AttackKind.Morsure) manque = (v - Bete.Walker.Mouth).Dot(avant);
                float max = Mathf.Max(_elanSup, Nage ? VitNage * 1.8f : Mathf.Clamp(Course * 1.35f, 5f, 8.5f) * (pied ? 1.35f : 1f));
                // Sur une patte, elle ne finit pas sa course sur la proie : le freinage (48 m/s²) est compté dans l'élan.
                float allure = pied ? 48f * (Mathf.Sqrt(reste * reste + Mathf.Max(0f, manque) / 24f) - reste) : manque / Mathf.Max(reste, dt);
                float veut = Mathf.Clamp(allure, 0f, max) * Mathf.Max(aligne, 0.3f);
                _vitesse = Mathf.MoveToward(_vitesse, veut, 75f * dt);
                cible = _vitesse;
            }
            else { _vitesse = Mathf.MoveToward(_vitesse, 0, 38f * dt); cible = _vitesse; }
        }
        else if (_frappe is >= 0f and < 0.18f) cible *= 0.5f;
        else if (_frappe is >= 0.18f and < 0.36f) { cible = Mathf.Max(cible, Nage ? VitNage * 1.6f : Mathf.Clamp(Course * 0.75f, 2.6f, 5f)); _vitesse = Mathf.Max(_vitesse, cible * 0.8f); }
        _vitesse = Mathf.MoveToward(_vitesse, cible, (cible > _vitesse ? 7.5f : 12f) * (Nage ? AuFond ? 0.7f : 0.45f : EnVol ? 0.8f : 1f) * dt);

        vel.X = avant.X * _vitesse; vel.Z = avant.Z * _vitesse;
        // Courant au large.
        float r = new Vector2(pos.X, pos.Z).Length();
        if (r > 355f && _ile is Ile)
        {
            var retour = -new Vector3(pos.X, 0, pos.Z) / r * (r - 355f) * 0.25f;
            vel += new Vector3(retour.X, 0, retour.Z);
            AuLarge?.Invoke();
        }

        EnGrimpe = false;
        if (EnVol)
        {
            _enAir = 1f; float a = Mathf.Clamp(Aisance, 0.5f, 1.5f), elan = Mathf.Clamp(_vitesse / vMax, 0, 1.2f);
            // Plus haut, l'air porte moins.
            float air = 1f - Bruit.Lisse(Plafond - 25f, Plafond, pos.Y);
            // Le piqué tombe selon la vitesse de la bête ; le redressement suit, pour se rattraper toujours en 8 m environ.
            float chute = Mathf.Clamp(1.35f * vMax, 11f, 20f), redresse = vel.Y < 0 ? 11f * Mathf.Max(1f, chute * chute / 169f) : 11f;
            float vy = Pique ? -chute : ToucheSaut && Bat ? (Aisance >= 1f ? 4.4f * a * air : -0.5f) : EnSprint && Bat && Aisance >= 1f ? 0f : -Mathf.Lerp(4.2f, 1.15f, Mathf.Min(elan, 1f)) / a;
            // Près du sol, elle cabre et se pose en douceur.
            if (!Pique && vy < 0 && Altitude < 3f) vy = Mathf.Max(vy, -1.7f);
            vel.Y = Mathf.MoveToward(vel.Y, vy, (Pique ? 24f : redresse) * dt);
            if (IsOnWall() && !_souterrain) vel.Y = Mathf.Max(vel.Y, 2.4f);
        }
        else if (Nage)
        {
            float flotte = -Flottaison;
            if (AuFond) { _monte = 0; vel.Y = IsOnFloor() ? 0f : Mathf.MoveToward(vel.Y, -2.5f, 9f * dt); }
            else if (Plonge)
            {
                // Le regard donne la pente ; Espace remonte, Ctrl descend. Une bête de terre remonte d'elle-même, lentement.
                float veut = !Actif ? 0 : Pique ? -1f : ToucheSaut ? 1f : _deFond && Aquatique ? Mathf.Min(0f, 0.6f * Pente * force - 0.8f) : Pente * force; _monte = Mathf.MoveToward(_monte, veut, 3f * dt);
                float vy = _monte * Mathf.Max(1.6f, 0.75f * VitNage * (EnSprint ? 1.35f : 1f)) + (Aquatique || veut < -0.1f ? 0f : 0.35f);
                if (Fond < 0.5f && vy > 0 && !(EnSprint && ToucheSaut)) vy = Mathf.Min(vy, 0.8f);
                vel += new Vector3(Courant.X, 0, Courant.Z); vel.Y = Mathf.Lerp(vel.Y, vy + Courant.Y, 1f - Mathf.Exp(-3.5f * dt)); Courant = Vector3.Zero;
                // Bond : lancée à pleine vitesse vers le haut, elle crève la surface.
                if (pos.Y >= flotte)
                {
                    if (EnSprint && ToucheSaut && VitNage > 2.2f && vel.Y > 1.4f) { vel.Y = Mathf.Min(9f, 3f + 1.1f * VitNage); _bond = 0.35f; _enAir = 1f; Nage = Plonge = false; Bond?.Invoke(); }
                    else if (vel.Y >= 0) { Plonge = false; vel.Y = 0; }
                }
            }
            else { _monte = 0; vel.Y = Mathf.Lerp(vel.Y, (Mathf.Max(flotte, sol) - pos.Y) * 5f, 1f - Mathf.Exp(-6f * dt)); }
            // Sortir sur une berge un peu haute.
            if (IsOnWall() && force > 0.1f) vel.Y = Mathf.Max(vel.Y, 1.6f);
            // Le ventre sur un pli du fond, dans un pied d'eau, la nage est trop molle pour l'en arracher : elle pousse des pattes.
            else if (!Plonge && force > 0.3f && IsOnFloor() && VitesseSol < 0.3f) { vel.Y = Mathf.Max(vel.Y, 1.2f); _vitesse = Mathf.Max(_vitesse, 0.8f); vel.X = avant.X * _vitesse; vel.Z = avant.Z * _vitesse; }
            if (Nage) _enAir = 0;
        }
        else
        {
            if (IsOnFloor()) { _enAir = 0; if (vel.Y < 0) vel.Y = 0; }
            else { _enAir += dt; vel.Y -= Gravite * dt; if (Bete?.Voile != null && (ToucheSaut || Bete.Suspendue)) vel.Y = Mathf.Max(vel.Y, -2.4f); }
            if (SautDemande && _enAir < 0.14f && Actif) { vel.Y = Mathf.Sqrt(2f * Gravite * (Aquatique ? 0.3f : Saut)); if (Aquatique) _vitesse = 2.2f; _enAir = 1f; }
            // Au sortir de l'eau, les pattes au fond, elle se hisse sur une berge trop raide pour marcher : l'élan dure le temps de deux ou trois mètres, pas d'une falaise.
            _mouillee = ProfondeurEau > 0.12f ? 1.3f : _mouillee - dt;
            if (_mouillee > 0 && !Aquatique && Actif && force > 0.3f && IsOnWall() && GetWallNormal() is { Y: > 0.15f } n0 && n0.Dot(avant) < -0.3f)
            {
                vel.Y = Mathf.Max(vel.Y, 2.1f); vel.X = avant.X * 1.5f; vel.Z = avant.Z * 1.5f; _enAir = 0; _surPlace = _degage = 0; _grimpeTemps = 0.25f;
            }
            // Grimpe : une bête qui saisit s'élève le long des parois qu'elle pousse.
            if (_grimpe && PeutSprinter && force > 0.3f && IsOnWall() && GetWallNormal().Dot(avant) < -0.35f)
            {
                EnGrimpe = true; vel.Y = Mathf.Max(vel.Y, 1.9f); _enAir = 0; _grimpeTemps = 0.25f;
                vel.X = avant.X * 1.2f; vel.Z = avant.Z * 1.2f;
            }
        }
        if (Porte > 0) { _enAir = 1f; vel.Y = Porte; var vers = Attire - pos; vel.X = vers.X * 1.5f; vel.Z = vers.Z * 1.5f; }
        // Calée contre un obstacle : on juge le chemin vraiment fait, car une bête coincée tremble sans avancer.
        _tTemoin += dt;
        if (_tTemoin > 0.35f) { Temoigne(pos, force); float fait = new Vector2(pos.X - _temoin.X, pos.Z - _temoin.Z).Length(); _surPlace = force > 0.5f && !Nage && !EnVol && !EnGrimpe && !Retenu && _frappe < 0 && fait < 0.5f ? _surPlace + (fait < 0.13f ? _tTemoin : 0) : 0; _temoin = pos; _tTemoin = 0; }
        if (Coincee) _surPlace = _degage = 0;   // arrêtée exprès devant un boyau : elle ne cherche pas à se dégager
        if (_surPlace > 0.3f && _degage <= 0 && aligne > 0.5f && (IsOnFloor() || IsOnWall()))
        {
            // D'abord un coup de reins pour franchir, puis un pas de côté le long de la paroi, tantôt à gauche, tantôt à droite.
            var fuite = avant;
            if (_surPlace > 1.2f) { var n = IsOnWall() ? GetWallNormal() : -avant; n.Y = 0; n = n.LengthSquared() > 1e-4f ? n.Normalized() : -avant; fuite = (n.Cross(Vector3.Up) * _cote + n * 0.45f).Normalized(); if (_surPlace > 2.6f) { _cote = -_cote; _surPlace = 1.2f; } }
            _vitesse = Mathf.Max(_vitesse, 1.6f); vel = fuite * _vitesse; vel.Y = 3.0f; _degage = 0.4f; _fuite = fuite;
        }
        else if (_degage > 0) { _degage -= dt; vel.X = _fuite.X * 1.6f; vel.Z = _fuite.Z * 1.6f; }
        SautDemande = false;
        _grimpeTemps -= dt;

        if (Arrache(dt)) { SautDemande = false; return; }
        Velocity = _ile.Boyau(pos, out var boyau) ? Serre(vel, boyau, dt) : vel; if (boyau.Haut <= 0) Coincee = _souterrain = false;
        MoveAndSlide();
        // Vitesse réelle (bloqué contre un obstacle : l'élan retombe).
        var vr = GetRealVelocity(); VitesseSol = new Vector2(vr.X, vr.Z).Length();
        if (VitesseSol < _vitesse) _vitesse = Mathf.Lerp(_vitesse, VitesseSol, 1f - Mathf.Exp(-10f * dt));
        // Posée de travers sur une branche ou une arête, trop raide pour s'y tenir : elle ne vole plus. Elle replie les ailes et se dégage à pattes.
        if (!EnVol) _tBute = 0; else if ((_tBute += dt) > 0.9f) { if (GlobalPosition.DistanceTo(_bute) < 0.6f && _tVol > 0.9f && IsOnWall()) { EnVol = false; _enAir = 0.2f; _surPlace = 1.3f; } _tBute = 0; _bute = GlobalPosition; }
        // Garde-fou : jamais sous le terrain.
        var p = GlobalPosition;
        float bas = _ile.HeightAt(p.X, p.Z, p.Y), toit = _ile.HeightAt(p.X, p.Z);
        // On n'entre dans une montagne que par ses portes : coincée contre un grand relief, une bête pouvait être poussée à travers la peau du
        // terrain ; au-dessus d'une galerie, ce garde-fou la croyait alors chez elle, et elle y restait murée.
        if (p.Y >= toit - 0.35f) _dehors = true; else if (_dehors && bas < toit - 0.35f) { if (_ile.Boyau(p, out var porte) && porte.Profond < 12f) _dehors = false; else bas = toit; }
        if (p.Y < bas - 0.35f) { p.Y = bas; GlobalPosition = p; Velocity = new Vector3(Velocity.X, 0, Velocity.Z); }
        _posApres = p;
        // La capsule ronde repose à côté du centre sur les pentes : on recale la créature sur le sol réel.
        if ((!Nage || AuFond) && IsOnFloor())
        {
            float s = SolSous(p);
            if (Mathf.Abs(s - p.Y) < 0.7f) _posApres.Y = Mathf.Lerp(_posAvant.Y, s, 1f - Mathf.Exp(-16f * dt));
        }
    }

    public override void _Process(double delta)
    {
        using var _poste = Chrono.Poste("joueur, image");
        if (_ile == null) return;
        float f = (float)Engine.GetPhysicsInterpolationFraction();
        _capAffiche = Mathf.LerpAngle(_capAffiche, _cap, 1f - Mathf.Exp(-22f * (float)delta));
        // En vol, elle pique du nez, se cabre, et s'incline dans les virages, autour du milieu du corps.
        float suit = 1f - Mathf.Exp(-4.5f * (float)delta);
        bool eau = Plonge && !AuFond || Aquatique && !Nage && _enAir > 0.3f;
        _tangue = Mathf.Lerp(_tangue, eau ? Mathf.Clamp(Mathf.Atan2(-Velocity.Y, Mathf.Max(1.2f, _vitesse)), -1.15f, 1.15f) * 0.85f : EnVol ? Mathf.Clamp(-Velocity.Y / Mathf.Max(6f, _vitesse), -0.5f, 0.9f) * 0.8f - (Altitude < 3f && Velocity.Y < 0 ? 0.25f : 0f) : 0f, suit);
        _roulis = Mathf.Lerp(_roulis, Echouee && !Rampe ? 0.10f * Mathf.Sin(Time.GetTicksMsec() * 0.006f) * Mathf.Clamp(VitesseSol * 2f, 0.15f, 1f) : eau ? Mathf.Clamp(-_virage * _vitesse * 0.06f, -0.5f, 0.5f) : EnVol ? Mathf.Clamp(-_virage * _vitesse * 0.075f, -0.85f, 0.85f) : 0f, suit);
        var cap = new Basis(Vector3.Up, _capAffiche); var pose = cap * new Basis(Vector3.Right, _tangue) * new Basis(Vector3.Back, _roulis); var milieu = Vector3.Up * HauteurCorps;
        _visuel.GlobalTransform = new Transform3D(pose, _posAvant.Lerp(_posApres, f) + cap * milieu - pose * milieu);
        if (Bete != null)
        {
            Bete.Walker.Swimming = Nage && !AuFond; Bete.Walker.Gouverne = Plonge ? _monte : 0f; Bete.Walker.Flying = EnVol; Bete.Walker.Flap = !EnVol ? 0f : ToucheSaut && Bat ? 1f : Bat ? 0.75f : Altitude < 3f && !Pique ? 0.7f : 0f;
            if (Coincee && _frappe < 0) Bete.Walker.Reach(_visuel.GlobalPosition + _visuel.GlobalTransform.Basis.Z * (Longueur * 0.5f + 0.55f) + Vector3.Up * 0.25f, MouthUse.Flairer);
            Bete.Walker.Airborne = !Nage && _enAir > 0.16f && _grimpeTemps < 0;
        }
    }
}
