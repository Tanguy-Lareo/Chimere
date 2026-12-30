using Godot;

namespace Chimere.World;

/// <summary>La nuit et le temps dans la tête des bêtes : qui chasse, qui se serre près du nid, qui voit et entend moins loin.</summary>
public partial class Sauvages
{
    /// <summary>Obscurité du dehors ; part de la vue qui reste ; part du bruit et de l'odeur qui porte.</summary>
    public float Nuit { get; private set; } public float Vue { get; private set; } = 1f; public float Bruit_ { get; private set; } = 1f; public float Odeur { get; private set; } = 1f;

    void SuitHeure()
    {
        var a = _m.Ambiance; Nuit = a?.Heures is { Active: true } h ? h.Nuit : 0; Vue = Bruit_ = Odeur = 1f; if (a?.Meteo is not { Active: true } w) return;
        Vue = 1f - 0.40f * Mathf.Max(w.De(Temps.Brume), Mathf.Max(w.De(Temps.Sable), 0.5f * Mathf.Max(w.Eau, w.De(Temps.Neige)))); Bruit_ = 1f - 0.40f * Mathf.Max(w.Eau, Mathf.Max(0.7f * w.De(Temps.Sable), 0.8f * w.De(Temps.Neige))); Odeur = 1f - 0.50f * Mathf.Max(w.Eau, 0.5f * w.De(Temps.Sable));
    }

    /// <summary>Un carnivore du dehors, la nuit : la faim le prend plus tôt, il cherche plus loin et rôde plus large.</summary>
    float Rode(Sauvage s) => s.E.Chasse && !s.Dessous && !s.Marine ? Nuit : 0;

    /// <summary>La nuit, une gueule qui rôde sent la bête du joueur de loin : une fois sur deux, ses pas la rapprochent, de biais, sans la charger encore.</summary>
    void Flaire(Sauvage s, float dj, ref Vector3 q)
    {
        if (Treve || s.Craint > 0 || Lien(s.E) >= 0.45f || dj > 70f * Odeur || dj < 12f || s.E.Regime != Regime.Carnivore || R(0, 1) < 0.5f) return;
        var d = _j.GlobalPosition - s.Pos; d.Y = 0; q = s.Pos + d.Normalized().Rotated(Vector3.Up, R(-0.6f, 0.6f)) * Mathf.Min(R(9f, 18f), dj - 8f);
    }

    /// <summary>La nuit, un troupeau se serre autour du nid. Rend vrai si la bête sait quoi faire.</summary>
    bool Serre(Sauvage s, Vector3 nid)
    {
        if (Nuit < 0.5f || s.E.Regime != Regime.Herbivore || s.Marine || s.Dessous || s.EnVol) return false;
        int rang = s.Nid.Membres.IndexOf(s); float a = rang * 2.4f + s.Nid.Id, l = 1.6f + s.Rayon * 1.5f + 0.9f * rang; var q = nid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * l;
        if (Plat(q, s.Pos) > 3.2f && Passe(s, q)) { s.But = q; Passe(s, Etat.Rentre, 16f); }
        else if (R(0, 1) < 0.22f && _g.Emerge(s.Pos.X, s.Pos.Z) > 0.1f) Passe(s, Etat.Mange, R(3, 6)); else Passe(s, Etat.Repos, R(5, 12));
        return true;
    }
}
