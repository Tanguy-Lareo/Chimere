using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Cellule;

/// <summary>Captures automatiques (« --shot=dossier », « --seul=artwork,jeu ») ; la première reprend le cadrage de l'artwork 17.</summary>
public partial class CapturesCellule
{
    readonly PhaseCellule _m; readonly string _dossier, _seul;

    public CapturesCellule(PhaseCellule m, string dossier)
    {
        _m = m; _dossier = dossier; foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--seul=")) _seul = a[7..];
    }

    bool Voulue(string n) => _seul == null || _seul.Split(',').Contains(n);

    async Task Images(int n)
    {
        for (int i = 0; i < n; i++) { RenderingServer.RenderLoopEnabled = i >= n - 3; await _m.ToSignal(_m.GetTree(), SceneTree.SignalName.ProcessFrame); }
    }

    void Enregistre(string nom)
    {
        _m.GetViewport().GetTexture().GetImage().SavePng($"{_dossier}/{nom}.png");
        GD.Print($"[capture] {nom} triangles={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} dessins={RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}");
    }

    /// <summary>Même composition que docs/concept-art/17-mode-cellule.png.</summary>
    async Task Artwork()
    {
        _m.Fige = true; _m.Ui.Jeu(false); _m.Ui.SansNoir(); _m.Eco.Vide(); _m.Eau.Pose(0); _m.Eau.Suit(_m.Cam, Vector2.Zero, 30, 99, 0, 3); var cam = _m.Cam; cam.Position = new Vector3(0, 2.0f, 30); cam.RotationDegrees = new Vector3(-3.5f, 0, 0);
        var racine = new Node3D(); _m.AddChild(racine); var rng = new Random(4); float h = 2 * 30 * Mathf.Tan(Mathf.DegToRad(cam.Fov / 2)), w = h * 1672f / 941f;
        // Point de l'artwork (pixels) à une profondeur donnée.
        Vector3 P(float x, float y, float z = 0)
        {
            float prof = 30 - z, e = prof / 30f; return cam.Transform * new Vector3((x / 1672f - 0.5f) * w * e, (0.5f - y / 941f) * h * e, -prof);
        }
        float U(float px, float z = 0) => px / 941f * h * (30 - z) / 30f;
        var vivants = new System.Collections.Generic.List<Organisme>();
        Organisme Cellule(Espece e, Plan plan, float x, float y, float rayonPx, float cap, float z = 0, float effort = 0.7f)
        {
            var p = P(x, y, z); var o = new Organisme(e, plan, U(rayonPx, z), new Vector2(p.X, p.Y), rng) { Z = p.Z, Cap = Mathf.DegToRad(cap), Effort = effort };
            o.Vue = new Apparence(); racine.AddChild(o.Vue); o.Vue.Construit(e, plan, false); vivants.Add(o); return o;
        }
        var hero = Cellule(Bestiaire.Joueur, new Plan((Organite.Cils, 0), (Organite.Cils, 105), (Organite.Cils, 255), (Organite.Flagelle, 180)), 800, 487, 178, 204); hero.Phase = 4.2f;
        var amibe = Cellule(Bestiaire.Amibe, new Plan(), 255, 235, 88, 0); amibe.Cap = 0.05f;
        Cellule(Bestiaire.Pantoufle, new Plan((Organite.Filtre, 0)), 1388, 140, 72, 195, -0.5f); Cellule(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 1375, 492, 47, 213).Phase = 1.6f;
        Cellule(Bestiaire.Pantoufle, new Plan(), 1000, 78, 34, 195, -13); Cellule(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 868, 200, 34, 205, -22); Cellule(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 925, 715, 30, 215, -22);
        Cellule(Bestiaire.Pantoufle, new Plan(), 455, 415, 30, 125, -26); Cellule(Bestiaire.Goutte, Bestiaire.Goutte.Plan, 1150, 565, 30, 230, -30);
        void Boule(float x, float y, float r, Material mat, int f, int v, float z = 0) => racine.AddChild(new MeshInstance3D { Mesh = Mailles.Boule(f, v), MaterialOverride = mat, Position = P(x, y, z), Scale = Vector3.One * U(r, z), Rotation = new Vector3(v, x, y) });
        Boule(658, 134, 79, Matieres.Algue, 3, 1); Boule(287, 516, 54, Matieres.Algue, 3, 2); Boule(1157, 141, 32, Matieres.Algue, 2, 3, -3);
        foreach (var (x, y, r, z) in new[] { (310, 35, 10, -2), (564, 66, 11, 0), (349, 103, 11, -2), (462, 176, 10, -3), (555, 273, 11, -3), (338, 384, 10, -2), (87, 409, 12, -4), (402, 615, 18, 0), (470, 712, 20, 0), (612, 754, 13, 0), (657, 796, 22, 0), (252, 727, 12, -3), (574, 870, 10, -4), (1564, 234, 12, 0), (1229, 490, 9, -5), (789, 163, 9, -5), (1081, 261, 9, -6), (754, 246, 9, -7), (1038, 208, 8, -12), (1167, 231, 8, -9), (1016, 736, 9, -12), (1328, 400, 10, -13), (1380, 633, 9, -12), (1448, 637, 9, -10), (379, 515, 9, -12), (349, 671, 11, -12), (1046, 662, 9, -9), (415, 151, 7, -14) })
            Boule(x, y, r, Matieres.Perle, 2, x % 4, z);
        // Décor posé à la main.
        _m.Eau.Visible = true; foreach (var c in _m.Eau.GetChildren()) if (c is MultiMeshInstance3D g) g.Visible = false; _m.Eau.SansDecor = true;
        var t = new Mailles.Toile(); var roche = new Color(0.57f, 0.47f, 0.36f); var vert = new Color(0.24f, 0.35f, 0.17f); var clair = new Color(0.68f, 0.72f, 0.38f); var loin = new Color(0.45f, 0.52f, 0.44f);
        void Roc(float x, float y, float lx, float ly, float z, int g, Color? c = null) { var p = P(x, y, z); Mailles.Rocher(t, p, new Vector3(U(lx, z), U(ly, z), U(lx * 0.7f, z)), g, c ?? roche); }
        Mailles.Vase(t, -60, 120, 13, -58, (x, z) => P(836, 905, 0).Y + 1.2f - Mathf.Max(0, -z) * 0.035f + World.Bruit.Fbm(x * 0.07f, z * 0.08f, 3, 5) * 2.0f, new Color(0.33f, 0.41f, 0.40f), 3);
        Roc(140, 960, 230, 215, 2, 11); Roc(430, 915, 88, 68, 1, 12); Roc(520, 955, 130, 50, 1, 15); Roc(1105, 935, 78, 52, 1, 13); Roc(1420, 950, 270, 170, 1, 14); Roc(1610, 880, 190, 260, -1, 21); Roc(1500, 1000, 200, 140, 2.5f, 31); Roc(20, 1000, 120, 160, 3, 32); Roc(1680, 720, 190, 190, -5, 17);
        Roc(130, 760, 200, 170, -14, 18, loin); Roc(300, 800, 130, 80, -14, 19, loin); Roc(1060, 850, 60, 45, -8, 20, loin); Roc(1230, 850, 60, 40, -8, 22, loin); Roc(868, 885, 38, 26, -4, 23, loin); Roc(1580, 620, 160, 120, -20, 24, loin); Roc(440, 800, 70, 50, -20, 25, loin); Roc(1380, 790, 110, 80, -5, 26);
        // Éboulis lointains, noyés dans la brume, comme sur l'artwork.
        Roc(210, 690, 150, 110, -24, 41, loin); Roc(390, 760, 90, 60, -18, 42, loin); Roc(30, 640, 140, 150, -24, 43, loin); Roc(1010, 815, 60, 34, -14, 44, loin); Roc(1290, 770, 130, 80, -16, 45, loin); Roc(1450, 690, 150, 110, -22, 46, loin); Roc(700, 835, 50, 24, -10, 47, loin); Roc(560, 850, 60, 26, -10, 48, loin); Roc(960, 890, 34, 22, -3, 49); Roc(350, 880, 46, 34, 0, 50);
        float Haut(float px, float z) => U(px, z);
        Mailles.Algue(t, P(60, 800, 0.5f), Haut(390, 0.5f), 5, vert, clair, 6, 1.15f); Mailles.Algue(t, P(1278, 885, 0), Haut(320, 0), 8, vert, clair, 6); Mailles.Algue(t, P(1125, 830, -12), Haut(240, -12), 9, vert, clair, 6);
        Mailles.Algue(t, P(795, 870, -16), Haut(120, -16), 10, vert, clair, 5); Mailles.Algue(t, P(480, 780, -24), Haut(330, -24), 12, vert, clair, 6); Mailles.Algue(t, P(1650, 560, -9), Haut(300, -9), 13, vert, clair, 7);
        Mailles.Varech(t, P(0, 560, 3), Haut(760, 3), 6, vert, clair, U(38)); Mailles.Varech(t, P(1650, 300, -4), Haut(330, -4), 7, vert * 1.1f, clair, U(26));
        racine.AddChild(new MeshInstance3D { Mesh = t.Maillage(), MaterialOverride = Matieres.Neuve("decor"), ExtraCullMargin = 9 });
        for (int i = 0; i < 40; i++) { foreach (var o in vivants) { float ph = o.Phase, cap = o.Cap, r = o.R; var pos = o.Pos; o.Bouge(1 / 30f, 3, default, 0); o.Pos = pos; o.Cap = cap; o.Effort = 0.7f; o.Phase = ph; } }
        foreach (var o in vivants) { o.Roulis = 0.05f; o.Vue.Montre(o, 1 / 30f); }
        _m.Eau.Suit(cam, Vector2.Zero, 30, 99, 0, 3); await Images(4); Enregistre("artwork"); racine.QueueFree(); _m.Eau.SansDecor = false; foreach (var c in _m.Eau.GetChildren()) if (c is MultiMeshInstance3D g) g.Visible = true; _m.Fige = false;
    }

    public async Task Lance()
    {
        DirAccess.MakeDirRecursiveAbsolute(_dossier); await Images(3);
        if (Voulue("artwork")) await Artwork(); await Parcours();
        _m.GetTree().Quit();
    }
}
