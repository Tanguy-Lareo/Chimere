using Godot;
using Chimere.Core;

namespace Chimere.World;

/// <summary>
/// Tomber à l'eau à bout de souffle. Au pied d'une chute, une bête qui a couru jusque-là coulait à cinq mètres du bord sans avoir rien pu faire.
/// Le froid la réveille : quelques secondes sans s'épuiser, juste de quoi gagner la rive la plus proche si elle y va droit, et pas deux fois de suite.
/// Une bonne nageuse qui y tombe vidée coulait aussi vite que les autres : elle y a droit comme elles. Qui part au large, ou tourne en rond, coule comme avant.
/// </summary>
public partial class Survie
{
    float _repit, _tRepit = 99f, _tRive; bool _nageait; (Vector3 p, float d)? _rive;
    /// <summary>Secondes de répit qui restent dans l'eau.</summary>
    public float Repit => _repit;
    /// <summary>S'épuise-t-elle à nager ?</summary>
    bool Peine => _j.Nage && !_j.Aquatique && !(_j.Flotte && !_j.Plonge);
    /// <summary>Ce que perd par seconde une bête qui nage sans se presser (endurance).</summary>
    float Fatigue(bool mer) => (_capNage ? 0.5f : 4.2f / (1f + 0.22f * _nage)) * (mer ? 1.6f : 1f);

    /// <summary>Ce qu'elle nage d'une traite, reposée (m).</summary>
    public float TientANage => _j.Aquatique || _capNage || _j.Flotte ? 400f : EnduranceMax / Fatigue(false) * _j.VitNage;

    void SuitNage(Vector3 p, bool mer, float dt)
    {
        _tRepit += dt; _tRive -= dt; bool nage = Peine; if (nage && !_nageait) { _rive = null; _tRive = 0; }
        if (nage && !_nageait && _tRepit > Rythme.RepitEcart && Endurance < EnduranceMax * 0.6f && RiveProche(p) is { } r)
        {
            // Le temps de se retourner, puis d'y aller ; nager vite use un peu plus que le chemin gagné.
            float faut = 1.35f * ((r.d + 1.5f) / Mathf.Max(1f, _j.VitNage) + 1.5f), tient = Endurance / Fatigue(mer);
            if (faut > tient) { _repit = Mathf.Min(faut - tient, Rythme.RepitMax); _tRepit = 0; Endurance = Mathf.Max(Endurance, 0.5f); }
        }
        _nageait = nage; if (nage) _repit = Mathf.Max(0, _repit - dt);
    }

    /// <summary>La rive la plus proche où l'on a pied et par où l'on peut sortir : ni paroi, ni surplomb. Relue deux fois par seconde.</summary>
    public (Vector3 p, float d)? Rive { get { if (_tRive <= 0 || _rive is { } r && new Vector2(r.p.X - _j.GlobalPosition.X, r.p.Z - _j.GlobalPosition.Z).Length() > r.d + 4f) { _tRive = 0.5f; _rive = RiveProche(_j.GlobalPosition); } return _rive; } }

    public (Vector3 p, float d)? RiveProche(Vector3 p)
    {
        float pied = _j.HauteurCorps * 0.45f; for (float r = 1f; r < Rythme.RiveVue; r += r < 14f ? 1f : 2f) for (int k = 0, n = r < 10f ? 24 : r < 20f ? 36 : 48; k < n; k++)
        {
            float a = Mathf.Tau * k / n, x = p.X + Mathf.Sin(a) * r, z = p.Z + Mathf.Cos(a) * r, eau = _m.Sol.Eau(x, z), h = _m.Sol.HeightAt(x, z); if (h < eau - pied || h > eau + 0.9f) continue;
            float x2 = p.X + Mathf.Sin(a) * (r + 1.5f), z2 = p.Z + Mathf.Cos(a) * (r + 1.5f), h2 = _m.Sol.HeightAt(x2, z2); if (h2 > h + 1.6f || h2 < _m.Sol.Eau(x2, z2) - pied) continue; return (new Vector3(x, Mathf.Max(h, eau), z), r);
        }
        return null;
    }

    /// <summary>Il est temps de regagner la rive : l'endurance suffit encore, mais plus pour longtemps au regard du chemin.</summary>
    public bool SEpuise => Peine && Endurance < EnduranceMax * Mathf.Clamp(Rive is { } r ? 1.6f * (r.d + 3f) / Mathf.Max(1f, _j.VitNage) * Fatigue(_m.Sol.ZoneAt(_j.GlobalPosition.X, _j.GlobalPosition.Z) == Zone.Mer) / EnduranceMax : 0.9f, _capNage ? 0.12f : 0.45f, 0.9f);

    /// <summary>Essais : une minute a passé, un nouveau répit est possible.</summary>
    public void NeufRepit() { _tRepit = 99f; _repit = 0; _nageait = false; _rive = null; }
    /// <summary>Essais : relève une bête morte là où elle est.</summary>
    public void Ranime() { Mort = false; CauseMort = ""; Remplit(); _j.Actif = true; _m.Hud.CacheMort(); }
}
