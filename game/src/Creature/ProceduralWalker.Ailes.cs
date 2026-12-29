using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Ailes : pliées contre le flanc quand la bête marche ou broute, ouvertes par gestes (étirement, menace), étendues en vol.
/// En vol, l'abattée se fait aile tendue et la remontée poignet plié ; les pointes suivent avec retard.
/// </summary>
public partial class ProceduralWalker
{
    float _wingAir, _wingBeat, _wingFly, _wingPush;
    /// <summary>Phase du battement et part d'effort des ailes, pour caler leur bruit.</summary>
    public float Battement => _wingBeat; public float Poussee => _wingPush;
    float _wingPli, _etire = -1f, _etireDans = 6f, _dive;
    bool _aBouge, _eventail; float _queuePente;
    /// <summary>0 : pattes courtes d'oiseau, serrées sous le ventre en vol ; 1 : échasses, qui traînent tendues derrière lui.</summary>
    static float Echasse(LegRig l, float corps) => Mathf.SmoothStep(0.42f, 0.56f, l.RestDrop / Mathf.Max(0.05f, corps));
    /// <summary>Battement arrêté à cette phase (planches de jugement) ; NaN : il bat.</summary>
    public float PhaseFigee = float.NaN;

    void PrepareAiles()
    {
        _wingPli = 0; _aBouge = false;
        // Un oiseau est dressé à terre ; en vol, son dos se couche à l'horizontale.
        _dive = _c.Wings.Count > 0 ? Mathf.Clamp((Ailes.Pente(_c) - 0.30f) * 1.0f, 0f, 0.75f) : 0f;
        // Queue de plumes : large et plate, elle s'ouvre en éventail.
        _eventail = false;
        if (_c.Wings.Count > 0 && _c.TailSegments.Count > 1 && _c.TailSegments[1] is MeshInstance3D { Mesh: not null } m)
        {
            var b = m.GetAabb().Size;
            // Celle d'un oiseau aussi, même longue et étroite (serpentaire).
            _eventail = b.X > 0.65f * new Vector2(b.Y, b.Z).Length() || _c.Parts.TryGetValue(Slots.Queue, out var q) && Ailes.Oiseau(PartRegistry.Get(q.GetMeta("part_id", "").AsString())?.Animal ?? "");
            var d = PartValidator.RelativeTransform(m, _c.BodyPivot) * m.GetAabb().GetCenter() - PartValidator.RelativeTransform(_c.TailSegments[0], _c.BodyPivot).Origin;
            _queuePente = Mathf.Atan2(-d.Y, Mathf.Max(0.01f, -d.Z));
        }
    }

    /// <summary>Déploie les ailes un instant : étirement ou intimidation.</summary>
    public void Etire() { if (_etire < 0f) { _aBouge = true; _etire = 0f; } }

    /// <summary>Replie les ailes d'emblée, sans attendre que la bête bouge.</summary>
    public void RangeAiles() { _aBouge = true; _wingPli = 1f; }

    /// <summary>Tangage de vol ajouté au tronc (rad).</summary>
    float Couche => _dive * _wingFly;

    /// <summary>Queue en vol (rad, positif vers le haut) : un éventail s'étale à plat dans le prolongement du dos ; toute autre queue se relève.</summary>
    float QueueEnVol(int i) => !_eventail ? 0.15f * _wingFly : i > 0 ? 0f : Mathf.Clamp(_queuePente - _pitch - _lifePitch - 0.08f, -0.7f, 0.7f) * _wingFly;

    void UpdateWings(float dt, float speed)
    {
        if (_c.Wings.Count == 0) return;
        float run = Mathf.Clamp(speed / 5f, 0, 1);
        _wingAir = Mathf.Lerp(_wingAir, Airborne ? 1f : 0f, 1 - Mathf.Exp(-7f * dt));
        _wingFly = Mathf.Lerp(_wingFly, Flying ? 1f : 0f, 1 - Mathf.Exp(-(Flying ? 9f : 5f) * dt));
        _wingPush = Mathf.Lerp(_wingPush, Flying ? Flap : 0f, 1 - Mathf.Exp(-5f * dt));
        // Une grande bête bat lentement ; en plané, un simple frisson. Le coup d'aile d'un rapace est lourd.
        float bat = 7.6f / Mathf.Sqrt(Mathf.Max(0.55f, _c.BodyLength));
        _wingBeat += dt * Mathf.Lerp(Mathf.Lerp(1.1f + 3f * run, 12f, _wingAir), Mathf.Lerp(1.4f, bat, _wingPush), _wingFly);
        if (!float.IsNaN(PhaseFigee)) _wingBeat = PhaseFigee;

        // Tant qu'elle n'a pas bougé (vitrine, atelier), la bête garde la pose du modèle.
        bool mange = _reachHold > 0;
        if (speed > 0.25f || mange || Swimming || Airborne || Striking) _aBouge = true;
        bool calme = !Airborne && !Swimming && !mange && !Striking && speed < 0.2f && _aBouge;
        if (_etire >= 0f) { _etire += dt / 3.4f; if (_etire >= 1f || !calme) { _etire = -1f; _etireDans = _rng.RandfRange(9f, 26f); } }
        else if (calme && (_etireDans -= dt) <= 0f) _etire = 0f;
        float geste = _etire < 0f ? 0f : Mathf.SmoothStep(0f, 0.25f, _etire) * (1f - Mathf.SmoothStep(0.72f, 1f, _etire));
        if (_garde.X > 0.02f && !Airborne && !Swimming && !Striking) { _aBouge = true; geste = Mathf.Max(geste, _garde.X); }
        float voulu = !_aBouge || Airborne ? 0f : Striking ? Mathf.Lerp(0.25f, 1f, _ailesDevant) : 1f - geste;
        _wingPli = Mathf.Lerp(_wingPli, voulu, 1 - Mathf.Exp(-(Airborne ? 11f : Striking ? 9f : voulu > _wingPli ? 5f : 4f) * dt));
        float pli = Mathf.SmoothStep(0f, 1f, _wingPli);

        // Repos : l'aile respire. Saut sans vol : elle bat à demi ouverte.
        float lift = Mathf.Sin(_wingBeat) * Mathf.Lerp(0.030f + 0.025f * run, 0.42f, _wingAir) - 0.10f * _wingAir + 0.30f * geste + _garde.X * (0.16f + 0.10f * Mathf.Sin(_time * 9f)) * (1f - _wingAir);
        // L'abattée est plus lente et plus ample que la remontée. « descend » : 1 pendant l'abattée.
        float ph = _wingBeat, b = Mathf.Sin(ph - 0.30f * Mathf.Cos(ph)), db = Mathf.Cos(ph - 0.30f * Mathf.Cos(ph));
        float descend = Mathf.SmoothStep(-0.35f, 0.45f, -db), force = _wingPush;
        float leve = 0.07f + b * Mathf.Lerp(0.025f, 0.70f, force) + 0.14f * force;
        float vrille = Mathf.Lerp(0f, -0.20f * db, force);                      // l'aile mord l'air en descendant
        float ouvre = Mathf.Lerp(0.40f, Mathf.Lerp(-0.22f, 0.62f, descend), force);   // poignet : tendu à l'abattée, plié à la remontée
        // Aile de plumes : tendue dès le haut du battement et jusqu'en bas ; le poignet ne se plie qu'en pleine remontée.
        float tendue = Mathf.Lerp(0.88f, Mathf.Lerp(0.30f, 1f, Mathf.SmoothStep(-0.95f, -0.15f, -db)), force);
        float flechit = Mathf.Lerp(0.09f + 0.02f * Mathf.Sin(_time * 2.3f), Mathf.Lerp(-0.42f, 0.34f, descend), force);
        float recule = Mathf.Lerp(0f, 0.22f * (1f - descend), force);           // à la remontée, le bras se rapproche du corps
        float serre = Mathf.Lerp(1f, Mathf.Lerp(0.80f, 1f, descend), force);
        var tronc = new Basis(Vector3.Right, -(_pitch + _lifePitch) * 0.9f);    // l'aile reste à plat même si le tronc est cabré
        // Forme repliée du modèle : la peau y va d'elle-même ; les os ne font plus que tourner. Les plumes se
        // rassemblent un peu avant que l'aile ne se couche, sinon leurs pointes balaieraient le sol. L'aperçu de l'atelier, sans peau, garde le pli resserré.
        bool sculptee = _c.Wings[0].Sculptee && _c.Living.Replie(1f - Mathf.Pow(1f - pli * (1f - _wingFly), 1.7f));
        foreach (var a in _c.Wings)
        {
            float s = a.Cote;
            var pose = new Quaternion(Vector3.Back, s * lift) * a.Repos;
            var ouverte = (tronc * new Basis(Vector3.Back, s * leve) * new Basis(Vector3.Up, s * recule) * new Basis(Vector3.Right, vrille)).GetRotationQuaternion() * a.Vol;
            var pliee = new Quaternion(Vector3.Back, s * 0.35f * Mathf.Sin(_wingBeat) * 0.05f) * a.Pli;
            var q = pose.Slerp(pliee, pli).Slerp(ouverte, _wingFly);
            float range = pli * (1f - _wingFly);
            // Entre ouverte et repliée, l'aile passerait la pointe au sol : elle s'écarte un peu du corps en route.
            if (sculptee) q = new Quaternion(Vector3.Back, s * 2.1f * range * (1f - range)) * q;
            var large = sculptee ? Basis.Identity : Ailes.Mele(Basis.Identity, Ailes.BrasPlie(a), range);
            // Au repos, les rémiges restent en partie rentrées sous les couvertures : en vol, l'aile de plumes déploie toute son ampleur.
            float ample = a.Main != null && !a.Voile ? 1f + 0.16f * _wingFly : 1f;
            a.Node.Transform = new Transform3D(new Basis(q) * large * Basis.FromScale(Vector3.One * ample), a.Origine + a.Ecart * pli * (1 - _wingFly));
            if (sculptee && range > 0.5f && !Airborne)
            {
                // Bouclier immense, ou bête cabrée : la pointe se relève juste assez pour ne pas entrer dans le sol.
                var t = PartValidator.RelativeTransform(a.Node, _c); float leveP = 0f;
                foreach (var p in a.Bas) { var x = t * p; float loin = t.Origin.Z - x.Z; if (x.Y < 0.02f && loin > 0.05f) leveP = Mathf.Max(leveP, Mathf.Min(0.7f, (0.02f - x.Y) / loin)); }
                if (leveP > 0f) a.Node.Basis = new Basis(Vector3.Right, leveP * Mathf.SmoothStep(0.5f, 1f, range)) * a.Node.Basis;
            }
            if (a.Main == null) continue;
            // Main : dans le repère du bras, dont on défait le resserrement pour ne pas la cisailler.
            float ferme = Mathf.Lerp(0.25f * geste, a.Plumes ? 0f : ouvre, _wingFly);
            float bout = Mathf.Lerp(0.10f * Mathf.Sin(_wingBeat - 1f) * _wingAir, a.Plumes ? 0.45f * flechit : flechit, _wingFly);
            float largeMain = Mathf.Lerp(1f, serre, _wingFly);
            // Flexion autour de l'axe des plumes : positive, la pointe monte (l'air la pousse).
            var h = new Basis(Vector3.Up, s * bout) * new Basis(Vector3.Back, s * ferme) * new Basis(Quaternion.Identity.Slerp(a.MainTendue, tendue * _wingFly)) * Basis.FromScale(new Vector3(largeMain, 1, 1));
            h = new Basis(Quaternion.Identity.Slerp(a.MainPlie, range)) * (sculptee ? Basis.Identity : Ailes.Mele(Basis.Identity, a.DoigtsFermes, range)) * h;
            a.Main.Basis = large.Inverse() * h;
        }
        if (!_eventail) return;
        // Queue : serrée à terre, ouverte en vol, davantage quand la bête freine ou tourne.
        float ev = Mathf.Lerp(Mathf.Lerp(1f, 0.72f, pli), 1.55f + 0.25f * (1f - _wingPush), _wingFly);
        var seg = _c.TailSegments[1];
        seg.Basis = seg.Basis.Orthonormalized() * Basis.FromScale(new Vector3(ev, 1, 1));
    }
}
