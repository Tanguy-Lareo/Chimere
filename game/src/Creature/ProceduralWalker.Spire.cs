using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Queue qui s'enroule : une file d'os (voir Ondule) dont le modèle porte un nœud vide « Spire ». Au calme elle se love en crosse derrière la
/// bête et se resserre au rythme du souffle ; en marche la crosse s'ouvre et seule la pointe reste crochue ; à la menace elle se dresse par-dessus
/// l'échine, pointe en hameçon ; au coup elle se détend vers l'avant. Rien ici ne suppose un enlaceur : toute bête qui la porte en hérite.
/// </summary>
public partial class ProceduralWalker
{
    bool _spire; Spring _crosse, _dard, _detente;

    /// <summary>À quel point la queue se dresse pour menacer, de 0 à 1.</summary>
    public float Dard => _dard.X;

    void PrepareSpire()
    {
        _spire = _file.Length > 0 && _file[0].GetParent().FindChild("Spire", true, false) != null;
        _crosse = new Spring { X = 1 }; _dard = _detente = default;
    }

    void AvanceSpire(float dt)
    {
        if (!_spire) return;
        bool garde = _menace > 0 || Striking, frappe = Striking && _strikeT > Windup && _strikeT < Impact + 0.14f;
        _crosse.Step(Swimming || Airborne ? 0.12f : 1f, 3f, dt); _dard.Step(garde && !Swimming ? 1f : 0f, garde ? 7f : 2.6f, dt); _detente.Step(frappe && !Swimming ? 1f : 0f, frappe ? 26f : 6f, dt);
    }

    /// <summary>Pli d'un os par rapport au précédent : « libre » est celui de l'onde, u la place le long de la queue (0 à 1).</summary>
    Quaternion PlieSpire(int i, int n, Quaternion libre)
    {
        if (!_spire) return libre;
        float u = (i + 0.5f) / n, k = 16f / n, t = _time, va = _allant;
        // Calme : elle tombe un peu, court, puis se referme de plus en plus serré.
        float serre = Mathf.SmoothStep(0.12f, 0.62f, u), calme = k * (i == 0 ? -0.22f : u < 0.12f ? -0.12f : 1.00f * Mathf.Pow(Mathf.Max(0.02f, (u - 0.13f) / 0.87f), 0.85f) * (1f + 0.07f * Mathf.Sin(t * 0.55f - 3f * u)));
        float garde = _serpent ? Mathf.SmoothStep(0.25f, 0.6f, u) : 1f, pese = _crosse.X * Mathf.Lerp(garde, 0.92f * garde, va);
        // En marche : portée au-dessus du sol, à peine fléchie, la pointe en crochet.
        calme = Mathf.Lerp(calme, k * (u < 0.2f ? -0.08f : 0.055f + 0.60f * Mathf.SmoothStep(0.55f, 0.95f, u)), va);
        var q = libre.Slerp(new Quaternion(Vector3.Up, 0.05f * serre) * new Quaternion(Vector3.Right, calme), Mathf.Clamp(pese, 0, 1));
        if (_dard.X > 0.01f)
        {
            // Menace : montée droite, retombée au-dessus de la nuque, hameçon qui s'ouvre et se ferme.
            float monte = 0.52f * (1f - Mathf.SmoothStep(0.12f, 0.42f, u)) + 0.06f, hame = 0.62f * Mathf.SmoothStep(0.62f, 0.95f, u) * (0.75f + 0.35f * Mathf.Sin(t * 5.2f)), frisson = 0.05f * u * Mathf.Sin(t * 21f - 5f * u);
            q = q.Slerp(new Quaternion(Vector3.Up, 0.10f * Mathf.Sin(t * 1.7f - 3.5f * u) + frisson) * new Quaternion(Vector3.Right, k * (monte + hame)), Mathf.Clamp(_dard.X * (_serpent ? garde : 1f), 0, 1));
        }
        if (_detente.X > 0.01f) q = q.Slerp(new Quaternion(Vector3.Right, k * (u < 0.55f ? 0.42f * (1f - 0.7f * u) : 0.04f)), Mathf.Clamp(_detente.X, 0, 1));
        return q.Normalized();
    }
}
