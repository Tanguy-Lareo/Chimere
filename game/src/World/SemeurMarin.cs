using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>Modèles des fonds marins.</summary>
public partial class Catalogue
{
    public int[] Varechs, AlguesBrunes, AlguesRouges, Laminaires, HerbeMarine, HerbeMarineLoin, CorauxGrands, Tables, Massifs, Gorgones, Eponges, ArchesMarines, Aiguilles, RochesMarines, Fumeurs, Vers, Lanternes, Plumes, OsGrands, Leviathans, CorauxDoigts;
    /// <summary>Matières qui ondulent : elles s'écartent devant la bête, comme les herbes.</summary>
    public readonly List<ShaderMaterial> Algues = new();
    public const float HautVarech = 16f;

    void Marins(Planete p)
    {
        ShaderMaterial Ondule(float portee, float houle, float jour = 0.55f) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/algue.gdshader") }; m.SetShaderParameter("portee", portee); m.SetShaderParameter("houle", houle); m.SetShaderParameter("contre_jour", jour); Algues.Add(m); return m; }
        var haute = Ondule(125f, 1f, 0.8f); var basse = Ondule(62f, 0.9f); var pre = Ondule(44f, 1.1f); var preLoin = Ondule(80f, 1f); var raide = Ondule(70f, 0.45f);
        Facettes Teinte(Facettes f) { for (int i = 0; i < f.C.Count; i++) f.C[i] = p.Flore(f.C[i]) with { A = f.C[i].A }; return f; }
        Color[] brun = { new(0.44f, 0.36f, 0.11f), new(0.38f, 0.34f, 0.12f), new(0.50f, 0.38f, 0.12f), new(0.34f, 0.33f, 0.13f) };
        Varechs = Ajoute(5, i => Brin(Teinte(Modeles.Varech(1200 + i, HautVarech, brun[i % 4])), haute, 125f));
        Laminaires = Ajoute(3, i => Brin(Teinte(Modeles.AlgueBasse(1220 + i, new Color(0.36f, 0.30f, 0.11f), 2.1f, 0.34f)), basse, 62f));
        AlguesBrunes = Ajoute(3, i => Brin(Teinte(Modeles.AlgueBasse(1230 + i, new Color(0.30f, 0.33f, 0.13f), 0.9f, 0.16f)), basse, 62f));
        AlguesRouges = Ajoute(3, i => Brin(Modeles.AlgueBasse(1240 + i, new Color(0.40f, 0.12f, 0.13f), 0.65f, 0.13f), basse, 62f));
        HerbeMarine = Ajoute(3, i => Brin(Modeles.HerbeMarine(1250 + i, 11, 0.95f, 0.36f, 0.040f), pre, 44f));
        HerbeMarineLoin = Ajoute(1, i => Brin(Modeles.HerbeMarine(1260, 7, 1.0f, 0.8f, 0.13f), preLoin, 80f));

        Color[] cor = { new(0.62f, 0.34f, 0.27f), new(0.66f, 0.48f, 0.28f), new(0.48f, 0.30f, 0.44f), new(0.62f, 0.58f, 0.47f), new(0.36f, 0.37f, 0.44f), new(0.40f, 0.41f, 0.29f) };
        CorauxGrands = Ajoute(5, i => Dur(Modeles.Corail(1300 + i, cor[i]), 95f));
        CorauxDoigts = Ajoute(8, i => Dur(Modeles.CorailDoigts(1306 + i, cor[i % 6]), 70f, false));
        Tables = Ajoute(6, i => Dur(Modeles.CorailTable(1310 + i, cor[(i * 5 + 1) % 6]), 110f));
        Massifs = Ajoute(5, i => new Modele { Bois = Modeles.Rocher(1320 + i, new Vector3(1.7f, 1.15f, 1.5f), 24, cor[(i + 3) % 6]).Forme, RayonTronc = 0.62f, HauteurTronc = 0.35f, Portee = 110f });
        Color[] eve = { new(0.46f, 0.14f, 0.20f), new(0.40f, 0.20f, 0.42f), new(0.62f, 0.34f, 0.14f), new(0.55f, 0.50f, 0.36f) };
        Gorgones = Ajoute(4, i => Brin(Modeles.Gorgone(1330 + i, eve[i]), raide, 70f));
        Eponges = Ajoute(4, i => Dur(Modeles.Eponge(1340 + i, eve[(i + 2) % 4]), 85f));

        var gris = new Color(0.46f, 0.455f, 0.46f);
        RochesMarines = Ajoute(6, i => { var r = Modeles.Rocher(1350 + i * 7, new Vector3(1, 0.62f + 0.12f * (i % 3), 0.72f + 0.09f * (i % 4)), 16 + i % 6, gris); return new Modele { Bois = r.Forme, Convexe = r.Points, Portee = 120f }; });
        ArchesMarines = Ajoute(5, i => new Modele { Bois = Modeles.ArcheMarine(1360 + i, 11f + i * 3.4f, 7f + i * 2.2f, gris), Concave = true, RayonTronc = 6.5f + i * 1.9f, Cime = 0, Portee = 160f });
        Aiguilles = Ajoute(5, i => new Modele { Bois = Modeles.AiguilleMarine(1370 + i, 2.2f + i * 0.75f, 7f + i * 3.6f, gris), Concave = true, RayonTronc = 2.4f + i * 0.8f, Portee = 160f });

        Fumeurs = Ajoute(5, i => { var m = De(Modeles.Fumeur(1380 + i, 2.4f + i * 0.9f), 120f); m.Foyer = new Color(1.5f, 0.46f, 0.14f); return m; });
        Vers = Ajoute(3, i => Brin(Modeles.VersTubes(1390 + i), raide, 70f));
        Color[] froid = { new(0.20f, 0.85f, 0.95f), new(0.30f, 0.55f, 1.0f), new(0.35f, 0.95f, 0.70f) };
        Lanternes = Ajoute(5, i => { var m = De(Modeles.Lanterne(1400 + i, froid[i % 3]), 100f); m.Foyer = (froid[i % 3] * 0.75f) with { A = 1 }; return m; });
        Plumes = Ajoute(3, i => De(Modeles.PlumeDeMer(1410 + i, froid[(i + 1) % 3]), 80f));
        OsGrands = Ajoute(4, i => i < 2 ? Dur(Modeles.Carcasse(1420 + i, 1.7f + i * 0.7f), 120f) : Dur(Modeles.Crane(1420 + i), 110f));
        Leviathans = Ajoute(2, i => new Modele { Bois = Modeles.Leviathan(1430 + i, 1.05f + 0.15f * i), Concave = true, RayonTronc = 15f, Portee = 190f });
    }
}

/// <summary>Sème les fonds marins, par les mêmes voies que le décor de terre.</summary>
public partial class Semeur
{
    PartsMarines[] _mer; bool _marine, _marineVue; float _creux, _haut;

    /// <summary>Vrai si une partie de la parcelle est sous la mer ; calcule alors les milieux à chaque sommet.</summary>
    bool Marine()
    {
        if (_marineVue) return _marine; _marineVue = true; const int L = (int)Zone.Lagon;
        for (int k = 0; k < _ch.Alt.Length && !_marine; k++) _marine = _ch.Alt[k] < -1.5f && (_ch.Mer[k] > 0.15f || _ch.Poids(k)[L] > 0.3f);
        if (!_marine) return false;
        _mer = new PartsMarines[_ch.Alt.Length]; _creux = 0; _haut = -99;
        for (int k = 0; k < _mer.Length; k++) { _mer[k] = _p.Parts(_ch.P[k].Normalized(), _ch.Alt[k], _ch.Mer[k], _ch.Poids(k)[L], _ch.Aplomb[k]); _creux = Mathf.Min(_creux, _ch.Alt[k]); _haut = Mathf.Max(_haut, _ch.Alt[k]); }
        return true;
    }

    /// <summary>Pose des modèles au fond, là où le poids le veut.</summary>
    void Fond(int[] m, float nombre, float emin, float emax, float place, Func<int, float> poids, float grappe = 0, float taille = 11f, Color[] teintes = null, Func<int, float> etire = null, float suitPente = 0f, float enfonce = 0.03f)
    {
        int n = (int)(nombre * 1.4f + A(0, 1));
        for (int i = 0; i < n; i++)
        {
            var d = Point(out int k); float tir = A(0, 1), e = Mathf.Lerp(emin, emax, Mathf.Pow(A(0, 1), 1.6f)), tour = A(0, Mathf.Tau), p = poids(k); int q = Un(m), c = _r.Next(1000);
            if (p <= 0.02f || _ch.Alt[k] > -1.2f) continue;
            if (grappe > 0) p *= Bruit.Lisse(0.5f - grappe * 0.4f, 0.5f + grappe * 0.35f, Bruit.Perlin(d * _p.Rayon / taille, 500 + m[0]) * 0.5f + 0.5f);
            if (tir > p) continue;
            var o = Sol(d); if (!Libre(o, place)) continue; float y = etire?.Invoke(k) ?? 1f; if (y <= 0) continue;
            var haut = suitPente > 0 ? d.Lerp(_p.Normale(o, 1.2f), suitPente).Normalized() : d; var mo = _c.Tous[q]; var t = new Transform3D(Tourne(haut, tour) * Basis.FromScale(new Vector3(e, e * y, e)), o - d * enfonce * e);
            var col = teintes?[c % teintes.Length] ?? Colors.White; if (mo.Matiere != null) col.A = 1;
            _s.Ajoute(q, t, col); if (place > 0.3f) _s.Occupe.Add((o, place));
            if (mo.Foyer.A > 0) _s.Foyers.Add((o + d * (1.4f + mo.HauteurTronc * e), mo.Foyer));
            if (mo.RayonTronc > 0) _s.Obstacles.Add((q, t));
        }
    }

    static Color Pierre(float alt) => new Color(0.86f, 0.80f, 0.70f).Lerp(new Color(0.44f, 0.46f, 0.52f), Bruit.Lisse(-10f, -40f, alt));

    /// <summary>Grand relief isolé, s'il tient sous la surface.</summary>
    void ReliefMarin(float chance, int[] m, float marge, Func<int, bool> ici, float enfonce)
    {
        if (A(0, 1) > chance) return;
        for (int e = 0; e < 7; e++)
        {
            var d = Point(out int k); int q = Un(m); var mo = _c.Tous[q]; float r = mo.RayonTronc, h = 0; foreach (var v in mo.Bois.V) h = Mathf.Max(h, v.Y);
            if (!ici(k) || _ch.Alt[k] + h - enfonce > -marge || !Libre(Sol(d), r)) continue;
            // Une arche pose ses deux pieds à la même hauteur ; sur une pente, elle se met en travers.
            float tour = A(0, Mathf.Tau), pire = 99f; var pl = new Plan(d, _p.Rayon); var b0 = Planete.Base(d); float bas = 0;
            for (int j = 0; j < 8; j++)
            {
                float a = tour + j * 0.3927f; var x = (b0 * new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a))) * r * 0.9f; float h1 = _p.Altitude(d * _p.Rayon + x), h2 = _p.Altitude(d * _p.Rayon - x), ec = Mathf.Abs(h1 - h2); if (ec < pire) { pire = ec; tour = a; bas = Mathf.Min(h1, h2); }
            }
            if (pire > 3.5f) continue;
            var o = d * (_p.Rayon + Mathf.Min(bas + 1.2f, _p.Altitude(d) + 1f) - enfonce); var t = new Transform3D(Tourne(d, tour), o);
            _s.Ajoute(q, t, Pierre(_ch.Alt[k])); _s.Obstacles.Add((q, t)); _s.Occupe.Add((o, r * 0.55f)); return;
        }
    }

    void GrandsMarins()
    {
        if (!Marine()) return;
        float X(int k) => _ch.Alt[k];
        // Un léviathan par ossuaire, au centre exact.
        foreach (var o in _p.Ossuaires)
        {
            if (o.Plan.Dir.Dot(_s.Centre.Normalized()) < 0.99f) continue; _p.Maille(o.Plan.Dir, out int f, out float i, out float j); if (f != _f || (int)i / Planete.C != _a || (int)j / Planete.C != _b) continue;
            var d = o.Plan.Dir; int q = _c.Leviathans[o.Graine % _c.Leviathans.Length]; var p = Sol(d) - d * 0.5f; var t = new Transform3D(Tourne(_p.Normale(p, 6f), o.Graine), p); _s.Ajoute(q, t, Colors.White); _s.Obstacles.Add((q, t)); _s.Occupe.Add((p, 11f));
        }
        // Cheminées noires autour de chaque source.
        foreach (var fo in _p.Fosses) foreach (var (dir, force) in fo.Sources)
        {
            _p.Maille(dir, out int f, out float i, out float j); if (f != _f || (int)i / Planete.C != _a || (int)j / Planete.C != _b) continue; var pl = new Plan(dir, _p.Rayon);
            for (int n = 0; n < 6; n++) { float a = n * 2.4f, l = n == 0 ? 0 : 2.6f + n * 1.7f; var d = pl.De(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l); int q = _c.Fumeurs[n == 0 ? 3 + _r.Next(2) : _r.Next(3)]; Plante(q, d, force * A(0.8f, 1.2f), A(0, 6.28f), false); }
        }
        ReliefMarin(0.42f, _c.ArchesMarines, 2.5f, k => X(k) < -11f && _mer[k].Ossuaire < 0.1f && _mer[k].Sources < 0.1f, 1f);
        ReliefMarin(0.40f, _c.Aiguilles, 2.5f, k => X(k) < -9f && _mer[k].Ossuaire < 0.1f && _mer[k].Sources < 0.1f, 1f); ReliefMarin(0.30f, _c.Aiguilles, 2.5f, k => X(k) < -12f && _mer[k].Roche > 0.3f, 1f);
        // Blocs : au pied des pentes, sur la roche, entre les varechs.
        int blocs = (int)A(18, 30);
        for (int i = 0; i < blocs; i++)
        {
            var d = Point(out int k); float h = X(k), t = Mathf.Lerp(0.8f, 6.0f, Mathf.Pow(A(0, 1), 2.6f)); if (A(0, 1) > 0.14f + 0.5f * _mer[k].Roche + 0.45f * _mer[k].Varech + 0.35f * _mer[k].Recif || h > -2.6f || h + t > -1.2f) continue;
            var o = Assise(d, t * 0.34f); if (!Libre(o, t * 0.45f)) continue; int q = Un(_c.RochesMarines); var n = _p.Normale(o, 1.5f).Lerp(d, 0.4f).Normalized();
            var tr = new Transform3D(Tourne(n, A(0, Mathf.Tau)) * Basis.FromScale(new Vector3(t, t * A(0.8f, 1.4f), t)), o + d * t * 0.06f); _s.Ajoute(q, tr, Pierre(h)); if (t > 1.1f) _s.Obstacles.Add((q, tr)); _s.Occupe.Add((o, t * 0.42f));
        }
        // Forêt de varech : chaque tige s'étire jusqu'à la surface, ou presque ; des allées restent ouvertes.
        Fond(_c.Varechs, 150, 0.85f, 1.35f, 0.8f, k => _mer[k].Varech * 1.15f, 0.55f, 17f, null, k => { float h = Mathf.Min(-X(k) - A(-0.8f, 2.4f), 25f); return h < 3.5f ? 0 : h / Catalogue.HautVarech / 1.05f; });
        Fond(_c.Tables, 120, 0.6f, 2.6f, 0.9f, k => _mer[k].Recif * 1.3f * Bruit.Lisse(-1.8f, -3.0f, X(k)), 0.4f, 14f, null, null, 0.25f);
        Fond(_c.Massifs, 110, 0.4f, 2.4f, 0.8f, k => _mer[k].Recif * 1.4f * Bruit.Lisse(-1.6f, -3.2f, X(k)), 0.25f, 12f, null, null, 0.4f);
        Fond(_c.CorauxGrands, 75, 1.1f, 3.2f, 0.8f, k => _mer[k].Recif * 1.3f * Bruit.Lisse(-1.8f, -3.4f, X(k)), 0.5f, 10f, null, null, 0.3f);
        Fond(_c.OsGrands, 16, 0.8f, 2.6f, 2.2f, k => _mer[k].Ossuaire * 0.9f + 0.012f, 0, 11f, new Color[] { new(0.85f, 0.88f, 0.86f), new(0.7f, 0.74f, 0.72f) }, null, 0.5f, 0.12f);
        // Lueurs rares : par petites colonies, dans le noir seulement.
        Fond(_c.Lanternes, 15, 0.7f, 1.7f, 1.2f, k => _mer[k].Abysse * (1f - 0.6f * _mer[k].Sources) * 0.8f, 0.7f, 30f);
        Fond(_c.Plumes, 16, 0.6f, 1.6f, 0.7f, k => _mer[k].Abysse * 0.7f + 0.25f * Bruit.Lisse(-26f, -34f, X(k)) * (1f - _mer[k].Ossuaire), 0.6f, 19f);
    }

    void PetitsMarins()
    {
        if (!Marine()) return;
        float X(int k) => _ch.Alt[k];
        Fond(_c.Laminaires, 110, 0.5f, 1.3f, 0.2f, k => _mer[k].Varech * 0.9f + 0.10f * _mer[k].Roche * Bruit.Lisse(-30f, -18f, X(k)), 0.4f, 9f);
        Fond(_c.AlguesBrunes, 190, 0.5f, 1.4f, 0.15f, k => (_mer[k].Varech * 0.7f + _mer[k].Roche * 0.4f + 0.10f) * Bruit.Lisse(-32f, -18f, X(k)), 0.5f, 8f);
        Fond(_c.AlguesRouges, 220, 0.5f, 1.5f, 0.15f, k => (_mer[k].Varech * 0.55f + _mer[k].Recif * 0.45f + 0.07f) * Bruit.Lisse(-34f, -22f, X(k)), 0.6f, 6f);
        Fond(_c.Gorgones, 130, 0.9f, 2.6f, 0.3f, k => _mer[k].Recif * 0.7f + 0.35f * _mer[k].Roche * Bruit.Lisse(-7f, -11f, X(k)) * Bruit.Lisse(-42f, -34f, X(k)), 0.5f, 10f);
        Fond(_c.Eponges, 90, 0.7f, 1.9f, 0.4f, k => _mer[k].Recif * 0.6f + 0.25f * _mer[k].Roche * Bruit.Lisse(-7f, -12f, X(k)), 0.5f, 9f, null, null, 0.4f);
        Fond(_c.CorauxDoigts, 520, 0.6f, 2.1f, 0.15f, k => _mer[k].Recif * 1.3f, 0.35f, 8f, null, null, 0.4f);
        Fond(_c.Vers, 46, 0.7f, 1.6f, 0.4f, k => _mer[k].Sources * 0.9f, 0.4f, 6f);
        Fond(_c.Cailloux, 120, 0.12f, 0.55f, 0.1f, k => 0.25f + 0.5f * _mer[k].Roche + 0.3f * _mer[k].Sources, 0.6f, 9f, new[] { Pierre(-12f), Pierre(-34f) });
        var h1 = _p.Flore(new Color(0.30f, 0.42f, 0.15f)); var h2 = _p.Flore(new Color(0.42f, 0.46f, 0.18f)); var h3 = _p.Flore(new Color(0.24f, 0.33f, 0.17f));
        for (int q = 0; q < 4; q++) { Prairie(q, 2300, false, Un(_c.HerbeMarine)); Prairie(q, 420, true, _c.HerbeMarineLoin[0]); }

        void Prairie(int quart, int essais, bool loin, int modele)
        {
            for (int i = 0; i < essais; i++)
            {
                var d = Point(out int k, quart); float tir = A(0, 1), s = A(0.7f, 1.45f), tour = A(0, Mathf.Tau), v = A(0.8f, 1.15f), p = _mer[k].Herbier; if (p < 0.05f || X(k) > -1.5f) continue;
                var x = d * _p.Rayon; float amas = Bruit.Perlin(x / 6f, 611) * 0.5f + 0.5f; if (tir > p * Bruit.Lisse(0.15f, 0.55f, amas)) continue;
                var o = Sol(d); if (!Libre(o, 0.1f)) continue; var c = h3.Lerp(h1, amas).Lerp(h2, Bruit.Lisse(0.5f, 0.8f, Bruit.Perlin(x / 19f, 613) * 0.5f + 0.5f)) * v; c.A = 1;
                _s.Ajoute(modele, new Transform3D(Tourne(d, tour) * Basis.FromScale(new Vector3(s, s * A(0.8f, 1.5f), s)), o), c, quart);
            }
        }
    }
}
