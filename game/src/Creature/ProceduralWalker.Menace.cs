using System;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>Ce qu'une bête montre quand elle menace. Plusieurs à la fois : tout vient de ses pièces.</summary>
[Flags]
public enum Parade { Aucune = 0, Collerette = 1, Tuiles = 2, Ailes = 4, Crins = 8, Crocs = 16, Sabots = 32, Tentacules = 64, Cornes = 128, Vessie = 256, Pinces = 512 }

/// <summary>
/// La menace : un même élan (« garde ») que chaque pièce traduit à sa façon. Collerette et volets s'ouvrent, tuiles et crins se dressent, les
/// ailes se déploient, la gueule montre ses crocs, le sabot martèle le sol, les bras souples se lèvent ; à défaut, tête basse et grondement.
/// En pleine course, seuls restent les signes qui ne gênent pas la foulée.
/// </summary>
public partial class ProceduralWalker
{
    float _menace, _posture, _tSabot; Spring _garde;
    FootState _marteau; Vector3 _marteauDe; bool _tape; int _coupsSabot;
    float _porteTete = 1f;

    /// <summary>La bête menace : ce qui peut s'ouvrir ou se dresser le fait, un moment.</summary>
    public void Menace(float secondes = 2.4f) => _menace = Mathf.Max(_menace, secondes);

    /// <summary>Elle menace en ce moment.</summary>
    public bool Menacant => _menace > 0 && !Striking;
    /// <summary>Force de la pose de menace, de 0 à 1.</summary>
    public float Garde => _garde.X;

    /// <summary>Ce que ses pièces lui permettent de montrer.</summary>
    public Parade Parades
    {
        get
        {
            var p = Parade.Aucune;
            if (_c.Volets.Any(v => !v.Porte && !v.Pince && !v.Queue)) p |= Parade.Collerette;
            if (_c.Volets.Any(v => v.Pince)) p |= Parade.Pinces;
            if (_c.Blueprint.Def(Slots.Dos)?.Category == "carapace") p |= Parade.Tuiles;
            else if (_c.Living.Relief > 0.045f) p |= Parade.Crins;
            if (_c.Wings.Count > 0 || _c.Voile != null) p |= Parade.Ailes;
            if (_c.Antennes.Count > 0 || _brins.Count > 0) p |= Parade.Tentacules;
            if (Attack == AttackKind.Cornes) p |= Parade.Cornes;
            else if (Croque) p |= Parade.Crocs;
            if (Martelle) p |= Parade.Sabots;
            if (_c.Living.Vessie) p |= Parade.Vessie;
            return p;
        }
    }

    bool Croque => _c.Blueprint.Def(Slots.Bouche)?.Diet.Contains("proie") == true;
    /// <summary>Un bec s'ouvre grand, langue sifflante ; un grand singe découvre ses canines d'un bâillement.</summary>
    bool Bec => _bec ??= _c.Blueprint.Def(Slots.Bouche) is { } b && Becs.Contains(b.Animal);
    bool Singe => _singe ??= _c.Blueprint.Def(Slots.Bouche)?.Animal is "gorille" or "chimpanze";
    bool? _bec, _singe; static readonly string[] Becs = { "vautour", "aigle", "faucon", "corbeau", "effraie", "serpentaire", "casoar", "toucan" };
    /// <summary>Une bête cornue, un mangeur d'herbe ou un grand singe frappe le sol de l'avant.</summary>
    bool Martelle => _c.Legs.Count >= 4 && _c.Legs.Any(l => l.Front && !l.Souple) && (Attack == AttackKind.Cornes || !Croque || _c.Blueprint.Def(Slots.PiedAvant)?.Category == "main");

    void PrepareMenace()
    {
        _menace = _posture = _tSabot = 0; _garde = default; _marteau = null; _martele = _bec = _singe = null;
        // Un long cou amplifie tout : le même geste lui demande moins d'angle.
        var cou = _c.Neck ?? _c.Head; float bras = cou == null || _c.Head == null ? 0f : (MouthPoint() - PartValidator.RelativeTransform(cou, _c).Origin).Length();
        _porteTete = Mathf.Clamp(0.75f / Mathf.Max(0.1f, bras), 0.45f, 1f);
    }
    bool? _martele;

    void UpdateMenace(float dt, float speed)
    {
        _menace = Mathf.Max(0, _menace - dt); bool garde = _menace > 0;
        _garde.Step(garde ? 1f : 0f, garde ? 9f : 3.6f, dt); if (!garde && _garde.X < 0.002f) _garde = default;
        _posture = _garde.X * (1f - Mathf.SmoothStep(0.5f, 2.2f, speed)) * (Airborne || Striking ? 0f : 1f);
        _c.Living.Herisse(_garde.X); UpdateVessie(dt, speed);
    }

    /// <summary>Tête, mâchoire et avant-train. Appelé hors coup et hors repas.</summary>
    void GesteMenace(ref float neck, ref float head, ref float bow, ref float lunge, ref float jaw, ref float yaw)
    {
        // Les crocs se montrent même en courant.
        if (_garde.X > 0.01f && (Croque || Bec || Singe)) jaw = Mathf.Max(jaw, _garde.X * ((Bec ? 1.10f : Singe ? 0.98f : 0.62f) + 0.07f * Mathf.Sin(_time * (Bec ? 15f : 23f))));
        if (_posture < 0.01f) return;
        float k = _porteTete, n, h, b = 0f, l = 0f, y; bool bipede = _feet.Count <= 2;
        if (Attack == AttackKind.Cornes)
        {
            // Front bas, cornes en avant, de petits coups de tête.
            float coup = Mathf.Max(0f, Mathf.Sin(_time * 5.5f)); n = 0.50f - 0.14f * coup; h = 0.55f - 0.20f * coup; b = 0.35f; y = 0.13f * Mathf.Sin(_time * 2.1f);
            n = Mathf.Lerp(n, 0.04f - 0.08f * coup, _estoc); h = Mathf.Lerp(h, 0.08f, _estoc); b *= 1f - 0.7f * _estoc;   // la lance reste pointée sur l'intrus
        }
        else if (_c.Volets.Any(v => !v.Porte && !v.Pince && !v.Queue)) { n = -0.06f; h = -0.06f; b = 0.08f; y = 0.05f * Mathf.Sin(_time * 17f) + 0.08f * Mathf.Sin(_time * 1.5f); }   // la couronne se montre de face : tête haute
        else if (Fleurit) { n = -0.34f; h = -0.16f + 0.05f * Mathf.Sin(_time * 1.9f); b = -0.22f; l = 0.05f; y = 0.20f * Mathf.Sin(_time * 1.1f); }   // elle se dresse et promène sa fleur ouverte
        else if (_c.Living.Vessie) { n = 0.16f; h = -0.12f + 0.04f * Mathf.Sin(_time * 2.3f); b = bipede ? 0.12f : 0.34f; y = 0.09f * Mathf.Sin(_time * 1.3f); }   // elle baisse l'avant-train et montre l'outre qui s'enfle
        else if (_c.Wings.Count > 0 || Echassier > 0f)
        {
            // Dressée, elle avance le bec et siffle.
            n = 0.12f + 0.08f * Mathf.Sin(_time * 4.5f); h = 0.10f; b = -0.10f; l = 0.06f; y = 0.10f * Mathf.Sin(_time * 3.1f); jaw = Mathf.Max(jaw, 0.55f * _posture);
        }
        else if (Croque) { n = 0.26f; h = -0.18f; b = bipede ? 0.15f : 0.42f; l = 0.10f; y = 0.07f * Mathf.Sin(_time * 19f) + 0.10f * Mathf.Sin(_time * 1.7f); }
        else { n = 0.34f; h = Singe ? -0.26f : 0.02f; b = 0.22f; y = 0.12f * Mathf.Sin(_time * 2.6f); jaw = Mathf.Max(jaw, _posture * (0.14f + 0.06f * Mathf.Sin(_time * 21f))); }
        neck = Mathf.Lerp(neck, n * k, _posture); head = Mathf.Lerp(head, h, _posture); bow = Mathf.Lerp(bow, b, _posture); lunge = Mathf.Lerp(lunge, l, _posture); yaw = Mathf.Lerp(yaw, y * k, _posture);
    }

    /// <summary>La queue se dresse, plus à chaque segment. Une queue de plumes garde sa place.</summary>
    float QueueMenace(int i) => _eventail || Airborne || Swimming ? 0f : _garde.X * (i == 0 ? 0.32f : 0.20f);

    // ------------------------------------------------------------------ sabot

    const float Arme = 0.34f, Choc = 0.44f, Racle = 0.86f;

    /// <summary>Le pied avant monte, s'abat, puis racle la terre vers l'arrière. Vrai tant qu'il échappe à la foulée.</summary>
    bool Martele(FootState f, Transform3D xf)
    {
        if (_marteau == null)
        {
            if (_posture < 0.55f || _menace < 0.5f || !f.Leg.Front || f.Leg.Souple || f.Leg.Left != (_coupsSabot % 2 == 0) || Velocity.Length() > 0.25f || _feet.Any(o => o.Stepping)) return false;
            if (!(_martele ??= Martelle)) return false;
            _marteau = f; _tSabot = 0; _tape = false; _coupsSabot++; _marteauDe = xf.AffineInverse() * f.Pos;
        }
        if (f != _marteau) return false;
        _tSabot += _dt; float t = _tSabot, l = f.Leg.RestDrop;
        if (t >= Racle || Striking || Airborne || Velocity.Length() > 0.9f) { _marteau = null; Lift(f, 0.22f); return true; }
        var h = f.HomeLocal; var haut = new Vector3(h.X, 0.34f * l, h.Z + 0.20f * l); var bas = new Vector3(h.X, 0, h.Z + 0.14f * l); var fin = new Vector3(h.X, 0, h.Z - 0.20f * l);
        Vector3 p;
        if (t < Arme) { float s = Mathf.SmoothStep(0f, 0.8f * Arme, t); p = _marteauDe.Lerp(haut, s); }
        else if (t < Choc) { float s = (t - Arme) / (Choc - Arme); p = haut.Lerp(bas, s * s); }
        else p = bas.Lerp(fin, Mathf.SmoothStep(Choc + 0.06f, Racle, t));
        var sol = Ground(xf * p, xf.Origin.Y); bool leve = t < Choc;
        f.Pos = xf * p; f.Pos.Y = leve ? Mathf.Max(sol.Y, sol.Y + p.Y) : sol.Y; f.To = Ground(xf * h, xf.Origin.Y); f.Under = sol.Y; f.T = leve ? 0.5f : 1f; f.Stepping = leve; f.IdleTimer = 0;
        if (!leve && !_tape) { _tape = true; PiedPose?.Invoke(f.Pos, true, 6f); }
        return true;
    }
}
