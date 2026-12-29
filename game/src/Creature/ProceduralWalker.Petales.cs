using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// La gueule en pétales. Au repos, un bouton serré où un pétale, parfois, tressaille. À la menace, il se fend, frémit, puis s'ouvre d'un
/// pétale à l'autre, en spirale. À la morsure, tout s'écarte d'un coup et se referme sur la proie. Le gosier avance avec l'ouverture.
/// Rien ici ne suppose une larve : la pièce de bouche apporte ses pétales sur n'importe quelle tête.
/// </summary>
public partial class ProceduralWalker
{
    Volet[] _petales = System.Array.Empty<Volet>(); Spring[] _ouvrePetale; int[] _tourPetale;
    float _tFleur, _tSonde; int _sonde;

    /// <summary>Vrai si la gueule est une fleur de pétales.</summary>
    public bool Fleurit => _petales.Length > 0;
    /// <summary>Ouverture moyenne des pétales, de 0 (bouton) à 1.</summary>
    public float Eclosion => _petales.Length == 0 ? 0f : _ouvrePetale.Average(o => o.X);

    void PreparePetales()
    {
        _anneaux = _c.Parts.TryGetValue(Chimere.Core.Slots.Dos, out var dos) && dos.FindChild("Anneaux", true, false) != null;
        _petales = _c.Volets.Where(v => v.Petale).ToArray(); _ouvrePetale = new Spring[_petales.Length]; _tFleur = 0; _tSonde = _petales.Length == 0 ? 2f : 2f + _rng.Randf() * 3f;   // sans pétales, rien n'est tiré : les gestes des autres bêtes ne bougent pas
        _sonde = -1;
        // Ordre d'éclosion : deux bras de spirale, pour que l'ouverture ne tourne pas comme une horloge.
        _tourPetale = Enumerable.Range(0, _petales.Length).Select(i => i * 3 % Mathf.Max(1, _petales.Length)).ToArray();
    }

    void UpdatePetales(float dt)
    {
        int n = _petales.Length; if (n == 0) return;
        bool mord = Striking && Attack == AttackKind.Morsure, garde = _menace > 0 || Striking && !mord, mange = _reachHold > 0 && !Striking;
        _tFleur = garde ? _tFleur + dt : 0f;
        // Un pétale se soulève et goûte l'air.
        _tSonde -= dt; if (_tSonde <= 0) { _tSonde = _sonde < 0 ? 0.55f : _rng.RandfRange(1.6f, 5f); _sonde = _sonde < 0 && !Dort ? (int)(_rng.Randi() % (uint)n) : -1; }
        float souffle = 0.018f * (1f + Mathf.Sin(_breath));
        for (int i = 0; i < n; i++)
        {
            float but = souffle + (i == _sonde ? 0.17f : 0f), om = 9f;
            if (mord)
            {
                // Grande ouverte pendant l'élan, elle claque au contact et serre.
                bool ouvre = _strikeT < Impact - 0.05f; but = ouvre ? 1.12f : 0.10f + 0.05f * Mathf.Sin(_strikeT * 38f + i * 2.4f); om = ouvre ? 34f : 46f;
            }
            else if (garde)
            {
                float t = _tFleur - 0.30f - 0.055f * _tourPetale[i];
                if (t < 0) { but = 0.10f + 0.05f * Mathf.Sin(_time * 41f + i * 2.4f); om = 20f; }       // il se fend et frémit
                else { but = Mathf.Lerp(1.13f, 0.94f, Mathf.SmoothStep(0.15f, 0.5f, t)) + 0.030f * Mathf.Sin(_time * 29f + i * 2.4f) + 0.07f * Mathf.Sin(_time * 2.3f - i * 0.9f); om = 15f; }
            }
            else if (Holding) { but = 0.20f + 0.06f * Mathf.Sin(_time * 9f + i * 0.9f); om = 24f; }
            else if (mange) { but = Mathf.Max(0.72f + 0.10f * Mathf.Sin(_time * 7f - i * 0.9f), but); om = 16f; }
            else if (_chew > 0) { but = 0.20f + 0.20f * Mathf.Max(0f, Mathf.Sin(_time * 10f - i * 0.9f)); om = 22f; }      // elle malaxe, une onde court sur les pétales
            else but = Mathf.Max(but, 0.55f * _jaw.X);
            _ouvrePetale[i].Step(but, om, dt);
            var v = _petales[i]; v.Node.Basis = new Basis(v.Axe, v.Angle * Mathf.Clamp(_ouvrePetale[i].X, 0f, 1.15f)) * v.Repos;
        }
        float e = Eclosion; _c.AvanceGosier(Mathf.SmoothStep(0.25f, 1f, e) * (1f + 0.12f * Mathf.Sin(_time * 5.1f)));
    }

    // ------------------------------------------------------------------ anneaux
    bool _anneaux; float _reptation;

    /// <summary>Un dos d'anneaux rampe en marchant : une onde court de la queue à la tête, et chaque anneau glisse sous le précédent.</summary>
    void Coulisse(float dt, float speed)
    {
        if (!_anneaux) return;
        float l = _c.Living.BackLength, allure = Mathf.Clamp(speed / (2.2f * l + 0.01f), 0f, 1f);
        _reptation += dt * (0.9f + Mathf.Min(9f, 5.5f * speed / Mathf.Max(0.2f, l)));
        _c.Living.Onde = _reptation; _c.Living.Reptation = l * (0.012f + 0.050f * allure + 0.020f * _garde.X) * (Airborne ? 0.4f : 1f);
    }

    void PosePetales() { foreach (var v in _petales) v.Node.Basis = v.Repos; if (_petales.Length > 0) { System.Array.Clear(_ouvrePetale); _c.AvanceGosier(0); } }
}
