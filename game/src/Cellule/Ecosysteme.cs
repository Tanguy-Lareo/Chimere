using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Cellule;

public enum GenreVivre { Algue, Doree, Chair, Perle, Capsule }

/// <summary>Ce qui se mange sans se défendre : algues, lambeaux, perles d'ADN, capsules d'organite.</summary>
public class Vivre
{
    public GenreVivre Genre; public Vector2 Pos, Vit; public float R, Age, Graine; public int Adn; public Organite? Organite; public MeshInstance3D Vue;
    public float Valeur => Genre switch { GenreVivre.Algue => 1.4f + 9f * R * R, GenreVivre.Doree => 4f + 9f * R * R, GenreVivre.Chair => 3f + 18f * R * R, _ => 0.6f };
    public Material Matiere => Genre switch { GenreVivre.Algue => Matieres.Algue, GenreVivre.Doree => Matieres.AlgueDoree, GenreVivre.Chair => Matieres.Chair, GenreVivre.Perle => Matieres.Perle, _ => Matieres.Capsule };
}

public class Nuage { public Vector2 Pos; public float R, Age; public MeshInstance3D Vue; }

/// <summary>
/// La simulation du mode cellule, indépendante de l'affichage : populations, faim, morsures, croissance, changements
/// d'échelle. Les unités suivent le palier : le joueur y mesure de 1 à 1,9, puis tout est réduit d'autant.
/// </summary>
public class Ecosysteme
{
    public const float RMaxJoueur = 1.9f, DureePassage = 3.2f, LimiteX = 34f;
    /// <summary>Points de croissance demandés à chaque palier.</summary>
    public static readonly float[] Besoin = { 110, 190, 240, 230, 280 };

    public readonly List<Organisme> Betes = new(); public readonly List<Vivre> Vivres = new(); public readonly List<Nuage> Nuages = new();
    public Organisme Joueur; public Plan Plan = new((Organite.Filtre, 0), (Organite.Flagelle, 180));
    public int Palier, Morts, Avalees, Mordues; public float Subis, Croissance, Temps, Passage = -1, Adn = 0; public Vector2 CentrePassage;
    public readonly HashSet<Organite> Connus = new(Organites.ConnusAuDepart);
    public readonly Random Rng; public Node3D Scene;
    public Vector2 Consigne; public bool VeutElan, VeutToxine;
    public float Grace = 14;
    /// <summary>Faux : personne n'apparaît (essais).</summary>
    public bool Naissances = true;
    /// <summary>Vie rendue par point de nourriture : manger soigne, mais ne remplace pas la fuite.</summary>
    const float Soin = 0.5f;
    float _tPeuple, _tBlesse = 99, _tToxine; float _kPrecedent = 1;

    public event Action<string, Vector2, Color> Dit; public event Action<int> PalierAtteint; public event Action<string> JoueurMort; public event Action Termine; public event Action<Organite> Appris;
    public event Action<float> Secoue;

    public Palier P => Paliers.Tous[Palier];
    public bool EnPassage => Passage >= 0; public bool Vivant => Joueur is { Mort: false };
    public float Lumiere(float y) => Mathf.Clamp((y - Eau.Sol) / (Eau.Surface - Eau.Sol), 0, 1) * (1f - P.Obscurite) * Mathf.Min(1, P.ForceLueur);

    static readonly Color Vert = new(0.72f, 0.86f, 0.55f), Rose = new(0.95f, 0.74f, 0.62f), Os = new(0.95f, 0.90f, 0.78f), Rouge = new(0.90f, 0.42f, 0.34f), Bleu = new(0.62f, 0.92f, 0.88f);

    public Ecosysteme(int graine, Node3D scene) { Rng = new Random(graine); Scene = scene; }

    float R(float a, float b) => a + (b - a) * (float)Rng.NextDouble();

    // ---------- Naissances ----------

    public void Commence(Plan plan, int palier = 0, float croissance = 0)
    {
        Vide(); _fini = false; Morts = Avalees = Mordues = 0; Subis = Adn = 0; Plan = plan; Palier = palier; Croissance = croissance; Temps = 0; Passage = -1; Grace = palier == 0 ? 14 : 5;
        Incarne(new Vector2(0, 4)); for (int i = 0; i < 60; i++) Peuple(true);
    }

    void Incarne(Vector2 pos) { Joueur = Ajoute(Bestiaire.Joueur, Plan, Mathf.Lerp(1, RMaxJoueur, Croissance), pos); Joueur.Cap = 0.3f; }

    public void Vide() { foreach (var o in Betes.ToArray()) Retire(o); foreach (var v in Vivres.ToArray()) Retire(v); foreach (var n in Nuages) n.Vue?.QueueFree(); Nuages.Clear(); }

    public Organisme Ajoute(Espece e, Plan plan, float r, Vector2 pos, float z = 0)
    {
        var o = new Organisme(e, plan, r, pos, Rng) { Z = z }; Betes.Add(o);
        if (Scene != null) { o.Vue = new Apparence(); Scene.AddChild(o.Vue); o.Vue.Construit(e, plan, !o.EstJoueur); o.Vue.Montre(o, 0); }
        return o;
    }

    public Vivre Ajoute(GenreVivre g, float r, Vector2 pos, int adn = 0, Organite? org = null)
    {
        var v = new Vivre { Genre = g, R = r, Pos = pos, Adn = adn, Organite = org, Graine = R(0, 100) }; Vivres.Add(v);
        if (Scene != null) { v.Vue = new MeshInstance3D { Mesh = Mailles.Boule(g is GenreVivre.Algue or GenreVivre.Doree ? 3 : 2, Rng.Next(4)), MaterialOverride = v.Matiere, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Scene.AddChild(v.Vue); }
        return v;
    }

    void Retire(Organisme o) { o.Mort = true; Betes.Remove(o); o.Vue?.QueueFree(); o.Vue = null; foreach (var b in Betes) { if (b.Hote == o) b.Hote = null; if (b.Cible == o) b.Cible = null; } }
    void Retire(Vivre v) { Vivres.Remove(v); v.Vue?.QueueFree(); v.Vue = null; }

    /// <summary>Applique un nouveau plan au corps du joueur (écran d'organites).</summary>
    public void Refait()
    {
        if (Joueur == null) return; float part = Joueur.Vie / Joueur.VieMax; Joueur.Plan = Plan; Joueur.T = Plan.Calcule(); Joueur.VieMax = Joueur.T.Vie; Joueur.Vie = part * Joueur.VieMax;
        Joueur.Vue?.Construit(Joueur.E, Plan, false);
    }

    Vector2 Bord(bool partout)
    {
        var c = Joueur?.Pos ?? Vector2.Zero; float x = partout ? R(7, 40) : R(25, 42);
        return new Vector2(c.X + (Rng.Next(2) == 0 ? -x : x), Mathf.Clamp(c.Y + R(-24, 24), Eau.Sol + 2.5f, Eau.Surface - 2.5f));
    }

    static readonly int[] Lambeaux = { 12, 8, 6, 5, 4 };
    static bool Menace(Espece e) => e.Conduite is Conduite.Chasse or Conduite.Guette;

    void Peuple(bool debut)
    {
        // Algues : surtout là où il y a de la lumière.
        int algues = Vivres.Count(v => v.Genre is GenreVivre.Algue or GenreVivre.Doree);
        if (algues < (int)(26 * P.Algues))
        {
            var p = Bord(debut); if (Lumiere(p.Y) + 0.25f > R(0, 1) || P.Obscurite > 0.5f)
            {
                float u = R(0, 1); bool doree = R(0, 1) < 0.045f; int n = u < 0.35f ? 4 : 1;
                for (int i = 0; i < n; i++) Ajoute(doree ? GenreVivre.Doree : GenreVivre.Algue, n > 1 ? R(0.18f, 0.34f) : Mathf.Lerp(0.30f, 1.15f, u * u), p + new Vector2(R(-1, 1), R(-1, 1)) * (n > 1 ? 1.4f : 0));
            }
        }
        // Une chasseresse n'a pas d'algues pour patienter entre deux prises : des lambeaux dérivent, restes d'autres repas. Beaucoup au début, puis elle se débrouille.
        if (Plan.Regime == Regime.Chair && Vivres.Count(v => v.Genre == GenreVivre.Chair) < Lambeaux[Palier])
        {
            var p = Bord(debut); int n = R(0, 1) < 0.4f ? 3 : 1; for (int i = 0; i < n; i++) Ajoute(GenreVivre.Chair, n > 1 ? R(0.20f, 0.34f) : R(0.32f, 0.62f), p + new Vector2(R(-1, 1), R(-1, 1)) * (n > 1 ? 1.3f : 0));
        }
        if (Vivres.Count(v => v.Genre == GenreVivre.Perle) < 5) Ajoute(GenreVivre.Perle, 0.16f, Bord(debut), 1);
        if (!debut && Vivres.All(v => v.Genre != GenreVivre.Capsule) && R(0, 1) < 0.012f)
        {
            var manque = Organites.Tous.Where(f => !Connus.Contains(f.O) && f.O != Organite.Chloroplaste).ToArray();
            if (manque.Length > 0) Ajoute(GenreVivre.Capsule, 0.30f, Bord(false), 2, manque[Rng.Next(manque.Length)].O);
        }
        int vifs = Betes.Count(b => !b.Fond && !b.EstJoueur);
        if (vifs < 15)
        {
            float total = Bestiaire.Tous.Sum(e => e.Densite[Palier]), x = R(0, total); var esp = Bestiaire.Tous[0];
            foreach (var e in Bestiaire.Tous) { x -= e.Densite[Palier]; esp = e; if (x <= 0) break; }
            float u = R(0, 1), r = Mathf.Lerp(esp.RMin, esp.RMax, u * u * 0.6f + u * 0.4f); bool menace = Menace(esp) || esp.Conduite == Conduite.Parasite;
            if (menace && (Grace > 0 || Betes.Count(b => !b.Fond && Menace(b.E) && b.R > 0.7f * (Joueur?.R ?? 1)) >= 3 + Palier / 2)) return;
            var p = Bord(debut); if (menace && debut && Mathf.Abs(p.X - (Joueur?.Pos.X ?? 0)) < 18) return;
            int n = esp.Conduite == Conduite.Fuit ? 2 + Rng.Next(3) : esp.Conduite == Conduite.Parasite ? 1 + Rng.Next(2) : 1;
            for (int i = 0; i < n; i++) Ajoute(esp, esp.Plan, r * R(0.85f, 1.1f), Tient(p + new Vector2(R(-1, 1), R(-1, 1)) * 2.2f * (n - 1), r));
        }
        // Géantes de l'arrière-plan : ce sont les voisines du palier suivant.
        if (Palier < 4 && !EnPassage && Betes.Count(b => b.Fond) < 4)
        {
            var choix = new[] { Bestiaire.Pantoufle, Bestiaire.Lance, Bestiaire.Amibe, Bestiaire.Astre, Bestiaire.Pantoufle }; var e = choix[Rng.Next(choix.Length)];
            var p = Bord(debut); p.X = (Joueur?.Pos.X ?? 0) + (p.X - (Joueur?.Pos.X ?? 0)) * (debut ? 0.9f : 1.5f); Ajoute(e, e.Plan, R(2.6f, 4.6f), p, R(-26, -15));
        }
    }

    static Vector2 Tient(Vector2 p, float r) => new(p.X, Mathf.Clamp(p.Y, Eau.Sol + r * 1.3f, Eau.Surface - r * 1.3f));

    // ---------- Pas de temps ----------

    public void Avance(float dt)
    {
        Temps += dt; Grace -= dt; _tBlesse += dt; _tToxine -= dt;
        if (EnPassage) AvancePassage(dt);
        _tPeuple -= dt; if (_tPeuple <= 0) { _tPeuple = 0.25f; if (Naissances) Peuple(false); Nettoie(); }

        if (Vivant) ConduitJoueur(dt);
        for (int i = 0; i < Betes.Count; i++) if (!Betes[i].EstJoueur) Pense(Betes[i], dt);
        for (int i = 0; i < Betes.Count; i++)
        {
            var o = Betes[i];
            if (o.Hote != null) { Accroche(o, dt); continue; }
            float allure = o.T.Vitesse; if (o.Elan > 0) { o.Elan -= dt; allure *= 1.95f; }
            if (o.EstJoueur) { int s = Betes.Count(b => b.Hote == o); allure *= Mathf.Pow(0.92f, s); }
            o.Bouge(dt, P.Viscosite * (o.Elan > 0 ? 1.25f : 1f), o.Fond ? Vector2.Zero : Eau.Courant(o.Pos, Temps, P.Courant) * 0.8f, allure); Bornes(o);
        }
        Contacts(dt); Repas(dt); Toxines(dt);
        for (int i = Betes.Count - 1; i >= 0 && i < Betes.Count; i--) if (Betes[i].Vie <= 0 && !Betes[i].Mort) Meurt(Betes[i], null, "Vidée jusqu’à la membrane.");
    }

    void Bornes(Organisme o)
    {
        float bas = Eau.Sol + o.R * 0.95f, haut = Eau.Surface - o.R * 0.95f;
        if (o.Pos.Y < bas) { if (o.Vit.Y < -0.6f) o.Heurte(-Mathf.Pi / 2, Mathf.Min(5, -o.Vit.Y * 0.7f), 0.7f); o.Pos.Y = bas; o.Vit.Y = Mathf.Max(o.Vit.Y, -o.Vit.Y * 0.25f); }
        if (o.Pos.Y > haut) { if (o.Vit.Y > 0.6f) o.Heurte(Mathf.Pi / 2, Mathf.Min(5, o.Vit.Y * 0.7f), 0.7f); o.Pos.Y = haut; o.Vit.Y = Mathf.Min(o.Vit.Y, -o.Vit.Y * 0.25f); }
    }

    void ConduitJoueur(float dt)
    {
        var j = Joueur; j.Voulue = Consigne;
        if (VeutElan && j.Elan <= 0 && j.Repit <= 0 && j.Souffle >= 24)
        {
            j.Souffle -= 24; j.Elan = 0.45f; j.Repit = 0.62f; j.VEtire += 3.2f; var d = Consigne.LengthSquared() > 0.01f ? Consigne.Normalized() : j.Nez; j.Vit += d * j.T.Vitesse * 0.55f;
            foreach (var b in Betes) if (b.Hote == j) b.Secousse += 0.5f;
        }
        j.Souffle = Mathf.Min(j.T.Souffle, j.Souffle + 13f * dt);
        if (VeutToxine && j.T.Toxines > 0 && _tToxine <= 0 && j.Souffle >= 35)
        {
            j.Souffle -= 35; _tToxine = 1.2f; j.Heurte(j.Cap + Mathf.Pi, 3f, 0.6f); var n = new Nuage { Pos = j.Pos - j.Nez * j.R * 1.4f, R = j.R * (1.9f + 0.8f * j.T.Toxines) }; Nuages.Add(n);
            if (Scene != null) { n.Vue = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 2 }, MaterialOverride = Matieres.Neuve("nuage") }; Scene.AddChild(n.Vue); }
        }
        if (_tBlesse > 5) j.Vie = Mathf.Min(j.VieMax, j.Vie + j.VieMax * 0.010f * dt);
        if (j.T.Photosynthese > 0) Grandit(0.20f * j.T.Photosynthese * Lumiere(j.Pos.Y) * dt, 0);
        j.R = Mathf.Lerp(j.R, Mathf.Lerp(1, RMaxJoueur, Mathf.Min(1, Croissance)), EnPassage ? 0 : 1f - Mathf.Exp(-2.5f * dt));
        if (Croissance >= 1 && !EnPassage) { if (Palier < 4) Passe(); else if (Temps > 0) { Croissance = 1; if (!_fini) { _fini = true; Termine?.Invoke(); } } }
    }
    bool _fini; public bool Fini => _fini;

    public void Grandit(float valeur, float adn)
    {
        Croissance = Mathf.Clamp(Croissance + valeur / Besoin[Palier], 0, 1.0001f); Adn += adn;
    }

    // ---------- Changement d'échelle ----------

    void Passe()
    {
        Palier++; Passage = 0; _kPrecedent = 1; CentrePassage = Joueur.Pos; Croissance = 0; Grace = 6; Adn += 6; Joueur.Vie = Joueur.VieMax; PalierAtteint?.Invoke(Palier);
    }

    void AvancePassage(float dt)
    {
        Passage = Mathf.Min(1, Passage + dt / DureePassage); float vise = Mathf.Lerp(1f, 1f / RMaxJoueur, World.Bruit.Lisse(0, 1, Passage)), k = vise / _kPrecedent; _kPrecedent = vise;
        if (Joueur != null) CentrePassage = Joueur.Pos;
        foreach (var o in Betes)
        {
            o.Echelle(CentrePassage, k); if (o.EstJoueur || !o.Fond && o.Humeur != 99) continue;
            // La géante du fond rejoint le plan de jeu, en s'écartant du joueur.
            o.Humeur = 99; o.Z = Mathf.Lerp(o.Z, 0, Mathf.Min(1, dt * 2.6f)); var d = o.Pos - CentrePassage; float l = Mathf.Max(d.Length(), 0.1f); if (l < 14) o.Pos += d / l * dt * 9f; o.Pos = Tient(o.Pos, o.R);
        }
        foreach (var v in Vivres) { v.Pos = CentrePassage + (v.Pos - CentrePassage) * k; v.R *= k; }
        if (Passage >= 1)
        {
            Passage = -1; _kPrecedent = 1; if (Joueur != null) Joueur.R = 1;
            foreach (var o in Betes) { if (o.Humeur == 99) o.Humeur = 0; if (!o.EstJoueur) { o.Z = 0; o.VieMax = o.T.Vie = o.E.Vie * Mathf.Pow(o.R, 0.8f); o.Vie = Mathf.Min(o.Vie, o.VieMax); } }
        }
    }

    void Nettoie()
    {
        var c = Joueur?.Pos ?? CentrePassage;
        foreach (var o in Betes.Where(o => !o.EstJoueur && (Mathf.Abs(o.Pos.X - c.X) > (o.Fond ? 90 : 56) || !EnPassage && o.R < 0.17f)).ToArray()) Retire(o);
        foreach (var v in Vivres.Where(v => Mathf.Abs(v.Pos.X - c.X) > 56 || v.R < (v.Genre is GenreVivre.Algue or GenreVivre.Doree ? 0.10f : 0.05f) || v.Genre is GenreVivre.Chair && v.Age > 40).ToArray()) Retire(v);
    }

    // ---------- Conduites ----------

    static float Bruite(Organisme o, float k) => Mathf.Sin(o.Age * 0.41f * k + o.Graine) + 0.6f * Mathf.Sin(o.Age * 0.97f * k + o.Graine * 2.3f);

    Vector2 Erre(Organisme o, float force)
    {
        float a = o.Graine + Bruite(o, 0.6f) * 1.6f; var d = Vector2.Right.Rotated(a); if (o.Pos.Y < Eau.Sol + 5) d.Y += 0.9f; if (o.Pos.Y > Eau.Surface - 4) d.Y -= 0.9f; return d.Normalized() * force;
    }

    void Pense(Organisme o, float dt)
    {
        o.Souffle = Mathf.Min(100, o.Souffle + 14 * dt);
        if (o.Hote != null) return; if (o.Fond || EnPassage) { o.Voulue = Erre(o, 0.35f); return; }
        foreach (var n in Nuages) if ((n.Pos - o.Pos).Length() < n.R + o.R) { o.Voulue = (o.Pos - n.Pos).Normalized(); o.Fuite = 1.4f; o.Cible = null; return; }
        switch (o.E.Conduite)
        {
            case Conduite.Broute:
                if (o.Fuite > 0 && o.Cible != null) { o.Voulue = (o.Pos - o.Cible.Pos).Normalized(); break; }
                var a = Proche(o, 10); o.Voulue = a != null ? Vers(o, a.Pos, 0.75f) : Erre(o, 0.5f); break;
            case Conduite.Fuit:
                Organisme peur = null; float dm = 6.5f;
                foreach (var b in Betes) if (b != o && !b.Fond && b.E != o.E && b.R > o.R * 1.25f && b.E.Conduite != Conduite.Derive) { float d = (b.Pos - o.Pos).Length() - b.R; if (d < dm) { dm = d; peur = b; } }
                if (peur != null)
                {
                    // Fuite par à-coups, en zigzag.
                    var f = (o.Pos - peur.Pos).Normalized().Rotated(0.7f * Mathf.Sin(o.Age * 3.1f + o.Graine)); if (o.Pos.Y < Eau.Sol + 3) f.Y += 0.8f; if (o.Pos.Y > Eau.Surface - 3) f.Y -= 0.8f;
                    o.Voulue = f.Normalized() * 0.8f; if (dm < 3.2f && o.Repit <= 0 && o.Souffle > 30) { o.Elan = 0.35f; o.Repit = R(0.9f, 1.5f); o.Souffle -= 30; o.Vit += f * 2.5f; }
                }
                else
                {
                    var soeur = Betes.Where(b => b != o && b.E == o.E && (b.Pos - o.Pos).Length() < 8).OrderBy(b => (b.Pos - o.Pos).LengthSquared()).FirstOrDefault(); var al = Proche(o, 6);
                    o.Voulue = al != null ? Vers(o, al.Pos, 0.6f) : Erre(o, 0.45f) + (soeur != null ? (soeur.Pos - o.Pos) * 0.05f : Vector2.Zero);
                }
                break;
            case Conduite.Chasse: Chasse(o, dt); break;
            case Conduite.Guette: Guette(o, dt); break;
            case Conduite.Parasite:
                if (o.Repit <= 0) { o.Cible = null; float m = 13; foreach (var b in Betes) if (b != o && !b.Fond && b.R > o.R * 2f && b.E.Conduite is not (Conduite.Parasite or Conduite.Derive) && Betes.Count(x => x.Hote == b) < 2) { float d = (b.Pos - o.Pos).Length() * (b.EstJoueur ? 0.8f : 1f); if (d < m) { m = d; o.Cible = b; } } }
                if (o.Cible != null && o.Repit <= 0)
                {
                    var d = o.Cible.Pos - o.Pos; o.Voulue = d.Normalized();
                    if (d.Length() < o.Cible.RayonMonde((-d).Angle()) + o.R * 1.2f) { o.Hote = o.Cible; o.AngleHote = (-d).Angle() - o.Cible.Cap; o.Secousse = 0; o.Cible.Heurte((-d).Angle(), 2.5f, 0.35f); if (o.Hote.EstJoueur) Dit?.Invoke("Une suceuse s’accroche. Élance-toi pour la décrocher.", o.Pos, Rouge); }
                }
                else o.Voulue = Erre(o, 0.5f); break;
            default: o.Voulue = Erre(o, 0.5f); break;
        }
    }

    static Vector2 Vers(Organisme o, Vector2 p, float force) { var d = p - o.Bouche; return d.LengthSquared() < 1e-4f ? Vector2.Zero : d.Normalized() * force; }

    Vivre Proche(Organisme o, float portee)
    {
        Vivre v = null; float m = portee; foreach (var x in Vivres) if (x.Genre is GenreVivre.Algue or GenreVivre.Doree) { float d = (x.Pos - o.Pos).Length() - x.R; if (d < m) { m = d; v = x; } } return v;
    }

    public static bool Peut(Organisme m, Organisme p) => p.E != m.E && !p.Fond && p.Hote == null && p.E.Conduite != Conduite.Derive;

    void Chasse(Organisme o, float dt)
    {
        if (o.Vie < o.VieMax * 0.3f) { var pire = o.Cible ?? Joueur; o.Voulue = pire != null ? (o.Pos - pire.Pos).Normalized() : Erre(o, 0.8f); return; }
        if (o.Cible == null || o.Cible.Mort || (o.Cible.Pos - o.Pos).Length() > 17) o.Cible = null;
        if (o.Cible == null && o.Humeur <= 0)
        {
            float m = float.MaxValue; foreach (var b in Betes) if (b != o && Peut(o, b) && b.R < o.R * 1.05f && b.R > o.R * 0.16f && !(b.EstJoueur && Grace > 0)) { float d = (b.Pos - o.Pos).Length(); if (d < 14 && d * (b.EstJoueur ? 0.7f : 1) < m) { m = d; o.Cible = b; } }
        }
        o.Humeur -= dt;
        if (o.Cible == null) { o.Voulue = Erre(o, 0.5f); return; }
        // Approche lente, puis ruée courte ; à bout de souffle, elle abandonne quelques secondes.
        var c = o.Cible; float l = (c.Pos - o.Pos).Length() - c.R - o.R; var vise = c.Pos + c.Vit * Mathf.Clamp(l * 0.10f, 0, 0.6f);
        o.Voulue = Vers(o, vise, l > 6 ? 0.55f : 0.9f);
        if (l < 5.5f && o.Elan <= 0 && o.Repit <= 0 && o.Souffle > 45) { o.Elan = 0.9f; o.Repit = 1.3f; o.Souffle -= 38; o.Morsure = 0; }
        if (o.Souffle < 25) { o.Humeur = 3.2f; o.Cible = null; }
    }

    void Guette(Organisme o, float dt)
    {
        // Elle ne voit pas : elle sent ce qui remue l'eau.
        Organisme p = null; float m = o.R * 3.4f + 3f;
        foreach (var b in Betes)
        {
            if (b == o || !Peut(o, b) || b.R > o.R * 0.95f || b.EstJoueur && Grace > 0) continue;
            float bouge = b.Vit.Length(), d = (b.Pos - o.Pos).Length(); if (bouge < 1.3f && d > o.R * 1.5f) continue; d -= Mathf.Min(bouge, 6) * 0.4f; if (d < m) { m = d; p = b; }
        }
        o.Cible = p; int n = Mailles.BoutsAmibe.Length;
        for (int i = 0; i < n; i++) o.ButBras[i] = Vector2.Zero;
        if (p == null) { o.Voulue = Erre(o, 0.5f); return; }
        var v = p.Pos - o.Pos; o.Voulue = v.Normalized(); var loc = (v / o.R).Rotated(-o.Cap); float lo = loc.Length();
        for (int i = 0; i < n; i++)
        {
            var b = new Vector2(Mailles.BoutsAmibe[i].X, Mailles.BoutsAmibe[i].Y); float acc = b.Normalized().Dot(loc / lo); if (acc < 0.25f) continue;
            o.ButBras[i] = (loc * Mathf.Min(1, 2.9f / lo) - b).LimitLength(1.35f) * World.Bruit.Lisse(0.25f, 0.8f, acc);
        }
        // Prise : la proie à portée de pseudopode est freinée et ramenée.
        if (lo < 2.7f + p.R / o.R) { p.Vit *= Mathf.Exp(-(p.Elan > 0 ? 0.9f : 3.0f) * dt); p.Pos -= v.Normalized() * (p.Elan > 0 ? 0.5f : 1.9f) * dt; }
    }

    void Accroche(Organisme o, float dt)
    {
        var h = o.Hote; o.Bouge(dt, 6, Vector2.Zero, 0);
        if (h.Mort || o.Secousse >= 1) { o.Hote = null; o.Repit = 5; o.Vit = (o.Pos - h.Pos).Normalized() * 9; o.Blesse(4, o.Cap); return; }
        if (Mathf.Abs(h.VitCap) > 4) o.Secousse += dt * 0.6f; o.Secousse = Mathf.Max(0, o.Secousse - dt * 0.10f);
        float a = h.Cap + o.AngleHote; var d = Vector2.Right.Rotated(a); o.Pos = h.Pos + d * (h.RayonMonde(a) + o.R * 0.75f); o.Cap = Mathf.PosMod(a + Mathf.Pi, Mathf.Tau); o.Vit = h.Vit; o.Z = h.Z;
        if (h.EstJoueur) { h.Vie -= 0.9f * dt; _tBlesse = Mathf.Min(_tBlesse, 3); Croissance = Mathf.Max(0, Croissance - 0.45f / Besoin[Palier] * dt); } else h.Vie -= 1.2f * dt;
        h.Heurte(a, 0.25f * Mathf.Sin(o.Age * 7), 0.3f);
    }

    // ---------- Contacts ----------

    readonly Dictionary<(Organisme, Organisme), float> _piqures = new();

    void Contacts(float dt)
    {
        if (EnPassage) return;
        foreach (var k in _piqures.Keys.ToArray()) { _piqures[k] -= dt; if (_piqures[k] <= 0 || k.Item1.Mort || k.Item2.Mort) _piqures.Remove(k); }
        for (int i = 0; i < Betes.Count; i++) for (int j = i + 1; j < Betes.Count; j++)
        {
            var a = Betes[i]; var b = Betes[j]; if (a.Fond || b.Fond || a.Hote != null || b.Hote != null || a.Mort || b.Mort) continue;
            var d = b.Pos - a.Pos; float l = d.Length(), max = (a.R + b.R) * 2.2f; if (l > max || l < 1e-4f) continue;
            float an = d.Angle(), ra = a.RayonMonde(an), rb = b.RayonMonde(an + Mathf.Pi), pen = ra + rb - l;
            float epa = a.Plan.Epine(an - a.Cap), epb = b.Plan.Epine(an + Mathf.Pi - b.Cap);
            if (pen > -0.75f * a.R && epa > 0 || pen > -0.75f * b.R && epb > 0)
            {
                if (epa > 0 && pen > -0.75f * a.R && !_piqures.ContainsKey((a, b))) Pique(a, b, epa, an);
                if (epb > 0 && pen > -0.75f * b.R && !_piqures.ContainsKey((b, a))) Pique(b, a, epb, an + Mathf.Pi);
                if (a.Mort || b.Mort) continue;
            }
            Pointe(a, b, dt); Pointe(b, a, dt);
            if (pen <= 0) { if (pen > -0.12f * (a.R + b.R)) { Mord(a, b, an); if (!a.Mort && !b.Mort) Mord(b, a, an + Mathf.Pi); } continue; }
            var n = d / l; float ma = a.R * a.R, mb = b.R * b.R, v = (a.Vit - b.Vit).Dot(n);
            a.Pos -= n * pen * mb / (ma + mb) * 0.6f; b.Pos += n * pen * ma / (ma + mb) * 0.6f;
            if (v > 0) { a.Vit -= n * v * mb / (ma + mb) * 1.2f; b.Vit += n * v * ma / (ma + mb) * 1.2f; }
            float choc = Mathf.Clamp(v * 0.55f + pen * 2f, 0, 5); if (choc > 0.2f) { a.Heurte(an, choc * mb / (ma + mb), 0.45f); b.Heurte(an + Mathf.Pi, choc * ma / (ma + mb), 0.45f); }
            Mord(a, b, an); if (!a.Mort && !b.Mort) Mord(b, a, an + Mathf.Pi);
        }
    }

    /// <summary>Le nez d'un corps effilé ne traverse pas la membrane de l'autre : il la creuse et s'arrête.</summary>
    static void Pointe(Organisme a, Organisme b, float dt)
    {
        var p = a.Pos + a.Nez * a.R * Mailles.RayonVers(a.E.Forme, 0) * a.Etire; var d = p - b.Pos; float l = d.Length(); if (l < 0.01f) return; float an = d.Angle(), creux = b.RayonMonde(an) - l; if (creux <= 0) return;
        var n = d / l; float ma = a.R * a.R, mb = b.R * b.R, v = (b.Vit - a.Vit).Dot(n); a.Pos += n * creux * 0.5f * mb / (ma + mb); b.Pos -= n * creux * 0.5f * ma / (ma + mb);
        if (v > 0) { a.Vit += n * v * mb / (ma + mb); b.Vit -= n * v * ma / (ma + mb); } b.Heurte(an, Mathf.Min(40f * creux / b.R, 14f) * dt, 0.35f);
    }

    void Pique(Organisme a, Organisme b, float degats, float angle)
    {
        if (a.E == b.E || b.E.Conduite == Conduite.Derive && a.E.Conduite == Conduite.Derive) return;
        _piqures[(a, b)] = 0.8f; var n = Vector2.Right.Rotated(angle); b.Vit += n * 5f; a.Vit -= n * 1.5f; Coup(a, b, degats, angle, "Empalée.");
    }

    void Coup(Organisme a, Organisme b, float degats, float angle, string cause)
    {
        if (b.EstJoueur) { if (EnPassage) return; _tBlesse = 0; Subis += degats; Secoue?.Invoke(Mathf.Clamp(degats / 30f, 0.2f, 1f)); }
        b.Blesse(degats, angle + Mathf.Pi); b.Fuite = 3; if (b.E.Conduite is Conduite.Broute or Conduite.Fuit) b.Cible = a; if (a.EstJoueur) Mordues++;
        if (b.Vie <= 0) Meurt(b, a, cause);
    }

    /// <summary>a mord ou avale b, qui se trouve dans la direction « angle » (monde).</summary>
    void Mord(Organisme a, Organisme b, float angle)
    {
        if (a.Plan.Regime == Regime.Algues || a.E.Conduite is not (Conduite.Joueur or Conduite.Chasse or Conduite.Guette) || a.E == b.E) return;
        bool amibe = a.E.Conduite == Conduite.Guette; if (!amibe && Mathf.Abs(Mathf.AngleDifference(a.Cap + a.Plan.AngleBouche, angle)) > 0.95f) return;
        if (b.EstJoueur && Grace > 0) return;
        bool petite = b.R < a.R * (amibe ? 0.74f : 0.64f) && b.E.Conduite != Conduite.Derive;
        // Le joueur en pleine forme n'est jamais avalé d'un coup : on le mord d'abord.
        if (petite && b.EstJoueur && b.Vie > b.VieMax * 0.5f && b.R > a.R * 0.42f) petite = false;
        if (petite)
        {
            if (b.Plan.Epine(angle + Mathf.Pi - b.Cap) > 0 && b.EstJoueur) return;
            a.Gobe(b.R, Matieres.Facette(b.E.Teintes.Noyau)); a.Repit = Mathf.Max(a.Repit, 0.3f); if (a.E.Conduite == Conduite.Chasse) { a.Cible = null; a.Humeur = 7; }
            if (a.EstJoueur) { Avalees++; Gagne(b, 4f + 32f * b.R * b.R / (a.R * a.R), b.R > 0.8f ? 2 : b.R > 0.42f ? 1 : 0); }
            if (b.EstJoueur) MortDuJoueur(a, $"Avalée par {a.E.Article}."); else Retire(b);
            return;
        }
        if (a.TMorsure > 0) return;
        a.TMorsure = amibe ? 1.0f : 0.75f; a.Morsure = 1; a.Heurte(angle, 1.8f, 0.4f); var n = Vector2.Right.Rotated(angle); b.Vit += n * 2.6f;
        Coup(a, b, a.T.Degats * Mathf.Clamp(Mathf.Sqrt(a.R / b.R), 0.6f, 1.5f), angle, $"Dévorée par {a.E.Article}.");
    }

    void Gagne(Organisme b, float valeur, int adn)
    {
        float r = Joueur.T.Rendement; Grandit(valeur * r, adn); Joueur.Vie = Mathf.Min(Joueur.VieMax, Joueur.Vie + valeur * Soin); if (adn > 0) Dit?.Invoke($"+{adn} ADN", Joueur.Bouche, Bleu); Apprend(b.E.Livre, b.E.Nom); Rend(b);
    }

    void Rend(Organisme b) { if (b.AdnVole <= 0) return; Adn += b.AdnVole; Dit?.Invoke($"Tu reprends ton noyau : +{b.AdnVole} ADN", b.Pos, Os); b.AdnVole = 0; }

    void Apprend(Organite? o, string source)
    {
        if (o is not { } x || !Connus.Add(x)) return; Dit?.Invoke($"Organite appris : {Organites.Fiche(x).Nom}", Joueur?.Pos ?? Vector2.Zero, Os); Appris?.Invoke(x);
    }

    void Meurt(Organisme b, Organisme tueur, string cause)
    {
        if (b.Mort) return; if (b.EstJoueur) { MortDuJoueur(tueur, cause); return; }
        int n = 3 + Mathf.RoundToInt(b.R * 2.2f);
        for (int i = 0; i < n; i++) { float an = i * Mathf.Tau / n + R(0, 0.6f), r = b.R * R(0.20f, 0.34f); var v = Ajoute(GenreVivre.Chair, r, b.Pos + Vector2.Right.Rotated(an) * b.R * 0.5f); v.Vit = Vector2.Right.Rotated(an) * R(1.5f, 4f) + b.Vit * 0.3f; }
        for (int i = 0; i < 1 + (b.R > 1 ? 2 : 0); i++) { var p = Ajoute(GenreVivre.Perle, 0.17f, b.Pos, 2); p.Vit = Vector2.Right.Rotated(R(0, Mathf.Tau)) * 2f; }
        if (tueur is { EstJoueur: true }) { Apprend(b.E.Livre, b.E.Nom); Rend(b); }
        Retire(b);
    }

    void MortDuJoueur(Organisme tueur, string cause)
    {
        var j = Joueur; if (j.Mort || _fini) return; Morts++; int perdu = Mathf.FloorToInt(Adn * 0.25f); Adn -= perdu; if (tueur != null) tueur.AdnVole += perdu; Retire(j); AdnPerdu = perdu; Tueur = tueur;
        for (int i = 0; i < 5; i++) { float an = i * Mathf.Tau / 5; var v = Ajoute(GenreVivre.Chair, j.R * 0.28f, j.Pos + Vector2.Right.Rotated(an) * 0.6f); v.Vit = Vector2.Right.Rotated(an) * 2.4f; }
        CentrePassage = j.Pos; JoueurMort?.Invoke(cause);
    }
    public int AdnPerdu; public Organisme Tueur; public Mutation DerniereMutation;

    /// <summary>La lignée continue par une cellule fille : plus petite, et le plus souvent changée.</summary>
    public void Renait()
    {
        Croissance = Mathf.Max(0, Croissance - 0.35f); var libres = Plan.Defauts.Where(m => !Plan.Mutations.Contains(m)).ToArray();
        DerniereMutation = null; if (libres.Length > 0) { DerniereMutation = libres[Rng.Next(libres.Length)]; Plan.Mutations.Add(DerniereMutation); if (Plan.Mutations.Count > 2) Plan.Mutations.RemoveAt(0); }
        // Le recoin le plus tranquille des environs.
        var mieux = CentrePassage; float note = -1;
        for (int i = 0; i < 24; i++) { var p = Tient(CentrePassage + new Vector2(R(-28, 28), R(-16, 16)), 2); float d = 99; foreach (var b in Betes) if (Menace(b.E) && !b.Fond) d = Mathf.Min(d, (b.Pos - p).Length()); if (d > note) { note = d; mieux = p; } }
        _tBlesse = 99; Grace = 5; Incarne(mieux);
    }

    // ---------- Repas et toxine ----------

    void Repas(float dt)
    {
        for (int i = Vivres.Count - 1; i >= 0; i--)
        {
            var v = Vivres[i]; v.Age += dt; var c = Eau.Courant(v.Pos, Temps, P.Courant) + new Vector2(Mathf.Sin(Temps * 0.5f + v.Graine), Mathf.Cos(Temps * 0.37f + v.Graine * 1.7f)) * 0.16f;
            v.Vit += (c - v.Vit) * Mathf.Min(1, 2.2f * dt); 
            foreach (var o in Betes)
            {
                if (o.Fond || o.Mort || !Mange(o, v)) continue;
                var d = o.Bouche - v.Pos; float l = d.Length(), portee = o.R * (0.9f + (o.EstJoueur ? o.T.Aspiration : 0.4f)) + v.R;
                if (l > portee + 2 * o.R) continue;
                if (l < portee && v.R < o.R) v.Vit += d / Mathf.Max(l, 0.05f) * (o.EstJoueur ? 16f : 9f) * (1f - l / portee) * dt * (0.6f + o.T.Aspiration);
                bool touche = l < o.R * 0.42f + v.R * 0.85f;
                if (touche && v.R < o.R * 0.60f) { o.Gobe(v.R, v.Matiere); if (o.EstJoueur) Digere(v, 1f); else o.Vie = Mathf.Min(o.VieMax, o.Vie + 6); Retire(v); goto suite; }
                if (touche && o.TMorsure <= 0)
                {
                    // Trop grosse pour être avalée : on la broute, elle fond à vue d'œil.
                    float r0 = v.R, r1 = Mathf.Max(v.R * 0.80f, 0.12f), avant = v.Valeur; v.R = r1; float part = avant - v.Valeur; v.R = r1; o.TMorsure = o.EstJoueur ? 0.38f : 0.9f; o.Morsure = 1; o.Heurte(o.Cap + o.Plan.AngleBouche, 1.6f, 0.4f);
                    if (o.EstJoueur) { Grandit(part * o.T.Rendement, part * 0.06f); o.Vie = Mathf.Min(o.VieMax, o.Vie + part * Soin); }
                }
                // Le corps repousse ce qu'il ne peut avaler.
                var e = v.Pos - o.Pos; float le = e.Length(), rr = o.RayonMonde(e.Angle()) + v.R; if (le < rr && le > 0.01f && v.R >= o.R * 0.60f) { var n = e / le; float m = v.R * v.R / (v.R * v.R + o.R * o.R); v.Pos += n * (rr - le) * (1 - m) * 0.5f; o.Pos -= n * (rr - le) * m * 0.5f; o.Heurte(e.Angle(), Mathf.Clamp(o.Vit.Dot(n) * 0.4f, 0, 3), 0.5f); }
            }
            v.Pos += v.Vit * dt; v.Pos = Tient(v.Pos, v.R); suite: ;
        }
    }

    public static bool Mange(Organisme o, Vivre v)
    {
        if (o.EstJoueur) return v.Genre is GenreVivre.Perle or GenreVivre.Capsule || (v.Genre == GenreVivre.Chair ? o.T.Regime != Regime.Algues : o.T.Regime != Regime.Chair);
        return o.E.Conduite switch { Conduite.Broute or Conduite.Fuit => v.Genre is GenreVivre.Algue or GenreVivre.Doree, Conduite.Chasse or Conduite.Guette => v.Genre == GenreVivre.Chair, _ => false };
    }

    void Digere(Vivre v, float part)
    {
        bool pur = v.Genre is GenreVivre.Perle or GenreVivre.Capsule; float val = v.Valeur * part * (pur ? 1 : Joueur.T.Rendement); float adn = v.Adn + (pur ? 0 : val * 0.075f);
        Grandit(val, adn); Joueur.Vie = Mathf.Min(Joueur.VieMax, Joueur.Vie + val * Soin);
        if (v.Adn > 0) Dit?.Invoke($"+{v.Adn} ADN", v.Pos, Bleu);
        if (v.Organite is { } o) Apprend(o, "capsule"); if (v.Genre == GenreVivre.Doree) { Apprend(Organite.Chloroplaste, "algue"); }
    }

    void Toxines(float dt)
    {
        for (int i = Nuages.Count - 1; i >= 0; i--)
        {
            var n = Nuages[i]; n.Age += dt; n.Pos += Eau.Courant(n.Pos, Temps, P.Courant) * dt * 0.6f; if (n.Age > 5) { n.Vue?.QueueFree(); Nuages.RemoveAt(i); continue; }
            foreach (var b in Betes.ToArray()) if (!b.EstJoueur && !b.Fond && (b.Pos - n.Pos).Length() < n.R) { b.Vie -= 14f * dt * (1f - n.Age / 5f); b.Choc = Mathf.Max(b.Choc, 0.25f); if (b.Hote != null) b.Secousse += dt; if (b.Vie <= 0) Meurt(b, Joueur, ""); }
        }
    }

    /// <summary>Menaces dangereuses pour le joueur, la plus proche d'abord.</summary>
    public IEnumerable<Organisme> Menaces(float portee)
    {
        if (!Vivant) yield break; foreach (var b in Betes) if (!b.Fond && Menace(b.E) && b.R > Joueur.R * 0.75f && (b.Pos - Joueur.Pos).Length() < portee) yield return b;
    }

    /// <summary>Recopie l'état vers les nœuds visibles.</summary>
    public void Presente(float dt)
    {
        foreach (var o in Betes) o.Vue?.Montre(o, dt);
        foreach (var v in Vivres) if (v.Vue != null) { v.Vue.Position = new Vector3(v.Pos.X, v.Pos.Y, Mathf.Sin(v.Graine) * 0.4f); v.Vue.Scale = Vector3.One * v.R * Mathf.Min(1, 0.2f + v.Age * 3); v.Vue.Rotation = new Vector3(v.Graine, Temps * 0.12f + v.Graine, Temps * 0.17f); }
        foreach (var n in Nuages) if (n.Vue != null) { n.Vue.Position = new Vector3(n.Pos.X, n.Pos.Y, 0.8f); n.Vue.Scale = Vector3.One * n.R * (0.4f + 0.6f * Mathf.Min(1, n.Age * 2.5f)); ((ShaderMaterial)n.Vue.MaterialOverride).SetShaderParameter("age", n.Age / 5f); }
    }
}
