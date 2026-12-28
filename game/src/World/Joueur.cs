using System;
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
    public bool EnGrimpe { get; private set; }
    public bool EnSprint { get; private set; }
    public float VitesseSol { get; private set; }
    public float ProfondeurEau { get; private set; }
    public event Action AuLarge;

    // Mesures de la créature, avec secours si elle est vide.
    public float HauteurCorps = 0.9f, Longueur = 1.8f, Largeur = 0.7f, Course = 5f, Marche = 2.3f, VitNage = 1.5f, Saut = 0.8f, Portee = 1.2f, Sommet = 1.4f;
    bool _grimpe;
    float _rayon, _cap, _capAffiche, _tourMax, _vitesse, _enAir, _grimpeTemps, _surPlace, _tTemoin, _degage; Vector3 _temoin, _fuite; int _cote = 1;
    Vector3 _posAvant, _posApres;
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
            float vif = Trait("Véloce") ? 1.1f : 1f; Course = Bete.RunSpeed * vif; Marche = Bete.WalkSpeed * vif; VitNage = Bete.SwimSpeed; Saut = Bete.JumpHeight; Portee = Bete.Reach; Sommet = Bete.TopHeight;
            _grimpe = Bete.Stats.Has("grimpe");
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

        _rayon = Mathf.Clamp(Mathf.Max(Largeur * 0.5f, Longueur * 0.17f), 0.28f, 0.85f);
        float haut = Mathf.Max(_rayon * 2f + 0.02f, HauteurCorps + _rayon * 0.6f);
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = _rayon, Height = haut }, Position = new Vector3(0, haut * 0.5f, 0) });
        FloorMaxAngle = Mathf.DegToRad(_grimpe ? 64f : 47f);
        FloorSnapLength = 0.45f; FloorStopOnSlope = true; FloorConstantSpeed = false; MaxSlides = 5;
        // Les grosses bêtes tournent lentement.
        float masse = Bete?.Stats.Weight ?? 150f;
        _tourMax = Mathf.Clamp(6.2f - Longueur * 0.75f - masse * 0.0035f, 1.7f, 5.5f);
    }

    public void Place(Vector3 p, float cap)
    {
        p.Y = Mathf.Max(_ile.HeightAt(p.X, p.Z), -HauteurCorps * 0.85f) + 0.05f;
        GlobalPosition = p; _posAvant = _posApres = _temoin = p; _surPlace = _degage = 0;
        _cap = _capAffiche = cap; Velocity = Vector3.Zero; _vitesse = 0;
        _visuel.GlobalTransform = new Transform3D(new Basis(Vector3.Up, cap), p);
    }

    /// <summary>Sol sous un point : rochers compris (lancer de rayon), sinon carte de hauteur.</summary>
    float SolSous(Vector3 p)
    {
        float h = _ile.HeightAt(p.X, p.Z);
        var espace = GetWorld3D()?.DirectSpaceState;
        if (espace == null) return h;
        float y0 = _posApres.Y + Mathf.Max(0.55f, HauteurCorps * 0.6f);
        if (h > y0) return Mathf.Min(h, y0);   // talus plus haut que l'épaule
        using var q = PhysicsRayQueryParameters3D.Create(new Vector3(p.X, y0, p.Z), new Vector3(p.X, h - 0.05f, p.Z), 1);
        using var r = espace.IntersectRay(q);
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
        if (_ile == null) return;
        float dt = (float)delta;
        _posAvant = _posApres;
        var pos = GlobalPosition;
        var vel = Velocity;
        float sol = _ile.HeightAt(pos.X, pos.Z);
        ProfondeurEau = Mathf.Max(0, _ile.Eau(pos.X, pos.Z) - sol);
        float seuil = HauteurCorps * (Nage ? 0.52f : 0.62f);
        bool dansEau = ProfondeurEau > seuil && pos.Y < -HauteurCorps * 0.4f;
        if (dansEau != Nage) Nage = dansEau;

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
            float max = _tourMax * (Trait("Agile") ? 1.3f : 1f) * (Nage ? 0.65f : 1f) * (1.25f - 0.45f * Mathf.Clamp(_vitesse / Mathf.Max(Course, 1f), 0, 1));
            _cap = Mathf.Wrap(_cap + Mathf.Clamp(ecart * 9f * dt, -max * dt, max * dt), -Mathf.Pi, Mathf.Pi);
            aligne = Mathf.Max(0.12f, Mathf.Cos(Mathf.AngleDifference(_cap, but)));
        }
        var avant = new Vector3(Mathf.Sin(_cap), 0, Mathf.Cos(_cap));

        float cible;
        if (Nage) cible = VitNage * (EnSprint ? 1.35f : 1f);
        else
        {
            cible = EnSprint ? Course : Marche * 1.25f;
            // Patauger ralentit ; monter aussi, sauf pour les grimpeurs.
            cible *= 1f - 0.45f * Mathf.Clamp(ProfondeurEau / Mathf.Max(HauteurCorps, 0.1f), 0, 1);
            if (IsOnFloor())
            {
                float montee = -GetFloorNormal().Dot(avant);
                if (montee > 0.12f) cible *= Mathf.Lerp(1f, _grimpe ? 0.75f : 0.38f, Bruit.Lisse(0.12f, 0.68f, montee));
            }
        }
        cible *= force * aligne * Forme * (Retenu ? 0.12f : 1f);
        // Assaut. Sur une proie : l'élan est calé pour que la gueule l'atteigne à l'instant du coup, puis la bête
        // plante ses pattes et reste dessus. Dans le vide : elle se ramasse, puis se jette en avant.
        if (_frappe >= 0 && _surProie)
        {
            float reste = ProceduralWalker.Impact - _frappe;
            if (reste > 0 && Vise is { } v)
            {
                // Pendant l'armé, on vise d'après la longueur du cou tendu ; ensuite, d'après la gueule réelle.
                float manque = new Vector2(v.X - pos.X, v.Z - pos.Z).Length() - Bete.Walker.StrikeReach;
                if (_frappe > ProceduralWalker.Windup + 0.03f && Bete.Walker.Attack == AttackKind.Morsure) manque = (v - Bete.Walker.Mouth).Dot(avant);
                float max = Mathf.Max(_elanSup, Nage ? VitNage * 1.8f : Mathf.Clamp(Course * 1.35f, 5f, 8.5f));
                float veut = Mathf.Clamp(manque / Mathf.Max(reste, dt), 0f, max) * Mathf.Max(aligne, 0.3f);
                _vitesse = Mathf.MoveToward(_vitesse, veut, 75f * dt);
                cible = _vitesse;
            }
            else { _vitesse = Mathf.MoveToward(_vitesse, 0, 38f * dt); cible = _vitesse; }
        }
        else if (_frappe is >= 0f and < 0.18f) cible *= 0.5f;
        else if (_frappe is >= 0.18f and < 0.36f) { cible = Mathf.Max(cible, Nage ? VitNage * 1.6f : Mathf.Clamp(Course * 0.75f, 2.6f, 5f)); _vitesse = Mathf.Max(_vitesse, cible * 0.8f); }
        _vitesse = Mathf.MoveToward(_vitesse, cible, (cible > _vitesse ? 7.5f : 12f) * (Nage ? 0.45f : 1f) * dt);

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
        if (Nage)
        {
            float flotte = -HauteurCorps * 0.86f;
            vel.Y = Mathf.Lerp(vel.Y, (Mathf.Max(flotte, sol) - pos.Y) * 5f, 1f - Mathf.Exp(-6f * dt));
            // Sortir sur une berge un peu haute.
            if (IsOnWall() && force > 0.1f) vel.Y = Mathf.Max(vel.Y, 1.6f);
            _enAir = 0;
        }
        else
        {
            if (IsOnFloor()) { _enAir = 0; if (vel.Y < 0) vel.Y = 0; }
            else { _enAir += dt; vel.Y -= Gravite * dt; }
            if (SautDemande && _enAir < 0.14f && Actif) { vel.Y = Mathf.Sqrt(2f * Gravite * Saut); _enAir = 1f; }
            // Grimpe : une bête qui saisit s'élève le long des parois qu'elle pousse.
            if (_grimpe && PeutSprinter && force > 0.3f && IsOnWall() && GetWallNormal().Dot(avant) < -0.35f)
            {
                EnGrimpe = true; vel.Y = Mathf.Max(vel.Y, 1.9f); _enAir = 0; _grimpeTemps = 0.25f;
                vel.X = avant.X * 1.2f; vel.Z = avant.Z * 1.2f;
            }
        }
        // Calée contre un obstacle : on juge le chemin vraiment fait, car une bête coincée tremble sans avancer.
        _tTemoin += dt;
        if (_tTemoin > 0.35f) { float fait = new Vector2(pos.X - _temoin.X, pos.Z - _temoin.Z).Length(); _surPlace = force > 0.5f && !Nage && !EnGrimpe && !Retenu && _frappe < 0 && fait < 0.5f ? _surPlace + (fait < 0.13f ? _tTemoin : 0) : 0; _temoin = pos; _tTemoin = 0; }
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

        Velocity = vel;
        MoveAndSlide();
        // Vitesse réelle (bloqué contre un obstacle : l'élan retombe).
        var vr = GetRealVelocity(); VitesseSol = new Vector2(vr.X, vr.Z).Length();
        if (VitesseSol < _vitesse) _vitesse = Mathf.Lerp(_vitesse, VitesseSol, 1f - Mathf.Exp(-10f * dt));
        // Garde-fou : jamais sous le terrain.
        var p = GlobalPosition;
        float bas = _ile.HeightAt(p.X, p.Z);
        if (p.Y < bas - 0.35f) { p.Y = bas; GlobalPosition = p; Velocity = new Vector3(Velocity.X, 0, Velocity.Z); }
        _posApres = p;
        // La capsule ronde repose à côté du centre sur les pentes : on recale la créature sur le sol réel.
        if (!Nage && IsOnFloor())
        {
            float s = SolSous(p);
            if (Mathf.Abs(s - p.Y) < 0.7f) _posApres.Y = Mathf.Lerp(_posAvant.Y, s, 1f - Mathf.Exp(-16f * dt));
        }
    }

    public override void _Process(double delta)
    {
        if (_ile == null) return;
        float f = (float)Engine.GetPhysicsInterpolationFraction();
        _capAffiche = Mathf.LerpAngle(_capAffiche, _cap, 1f - Mathf.Exp(-22f * (float)delta));
        _visuel.GlobalTransform = new Transform3D(new Basis(Vector3.Up, _capAffiche), _posAvant.Lerp(_posApres, f));
        if (Bete != null)
        {
            Bete.Walker.Swimming = Nage;
            Bete.Walker.Airborne = !Nage && _enAir > 0.16f && _grimpeTemps < 0;
        }
    }
}
