using System;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>Bouton carré portant un dessin au trait et, dessous, son nom.</summary>
public partial class BoutonOutil : Button
{
    public string Dessin = "", Nom = "";
    public override void _Draw()
    {
        var c = Disabled ? new Color(0.30f, 0.30f, 0.29f) : ButtonPressed ? Ui.TurquoiseVif : IsHovered() ? Colors.White.Lerp(Ui.Os, 0.5f) : Ui.Os;
        float u = Nom == "" ? Mathf.Min(Size.X, Size.Y) / 24f : 1.15f; var o = Nom == "" ? (Size - new Vector2(24, 24) * u) / 2 : new Vector2((Size.X - 24 * u) / 2, 4);
        Vector2 P(float x, float y) => o + new Vector2(x, y) * u;
        void L(float e, params float[] v) { var p = new Vector2[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = P(v[2 * i], v[2 * i + 1]); DrawPolyline(p, c, e * u, true); }
        void F(params float[] v) { var p = new Vector2[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = P(v[2 * i], v[2 * i + 1]); DrawColoredPolygon(p, c); }
        switch (Dessin)
        {
            case "pinceau": L(2.2f, 20, 3, 11.5f, 11.5f); F(9.5f, 10.5f, 13, 14, 9, 18.5f, 3, 21, 5.5f, 15); break;
            case "pot": L(1.7f, 5, 9, 6.5f, 21, 16, 21, 17.5f, 9, 5, 9); L(1.4f, 5, 9, 8, 4, 14.5f, 4, 17.5f, 9); F(17.5f, 11, 20.8f, 16, 20, 19, 17.6f, 19, 16.8f, 16); F(6, 12.5f, 16.7f, 12.5f, 16, 20.5f, 7, 20.5f); break;
            case "motif": F(3, 4, 7, 3, 9, 12, 5.5f, 21, 6, 12); F(10.5f, 3, 14, 4, 15, 13, 12, 20, 12.4f, 12); F(17.5f, 4, 20.5f, 3, 21, 10, 18.5f, 17, 18.6f, 10); break;
            case "gomme": L(1.7f, 9, 20, 3.5f, 14.5f, 13.5f, 4.5f, 20.5f, 11.5f, 12, 20, 9, 20); F(8.6f, 9.4f, 13.5f, 4.5f, 20.5f, 11.5f, 15.6f, 16.4f); L(1.4f, 12, 20.4f, 21, 20.4f); break;
            case "pipette": F(14.5f, 5.5f, 17.5f, 2.8f, 21.2f, 6.5f, 18.5f, 9.5f); L(1.8f, 12.5f, 7.5f, 16.5f, 11.5f); L(1.6f, 13.2f, 9.2f, 4.8f, 17.4f, 3.6f, 20.4f, 6.6f, 19.2f, 14.8f, 10.9f); break;
            case "annuler": L(2f, 9.5f, 5, 4.5f, 10, 9.5f, 15); L(2f, 4.8f, 10, 14.5f, 10, 18.4f, 12, 19.5f, 15.5f, 18, 19); break;
            case "retablir": L(2f, 14.5f, 5, 19.5f, 10, 14.5f, 15); L(2f, 19.2f, 10, 9.5f, 10, 5.6f, 12, 4.5f, 15.5f, 6, 19); break;
            case "oeil": L(1.8f, 2.5f, 12, 6.5f, 7.8f, 12, 6.2f, 17.5f, 7.8f, 21.5f, 12, 17.5f, 16.2f, 12, 17.8f, 6.5f, 16.2f, 2.5f, 12); DrawCircle(P(12, 12), 3.1f * u, c); break;
            case "ferme": L(1.8f, 2.5f, 11, 6.5f, 15, 12, 16.6f, 17.5f, 15, 21.5f, 11); L(1.5f, 6, 15, 4.5f, 18); L(1.5f, 12, 17, 12, 20.4f); L(1.5f, 18, 15, 19.5f, 18); break;
            case "haut": L(2.2f, 6, 15, 12, 9, 18, 15); break;
            case "bas": L(2.2f, 6, 9, 12, 15, 18, 9); break;
            case "croix": L(2.2f, 6.5f, 6.5f, 17.5f, 17.5f); L(2.2f, 17.5f, 6.5f, 6.5f, 17.5f); break;
        }
        if (Nom == "") return; var police = GetThemeDefaultFont(); var t = police.GetStringSize(Nom, HorizontalAlignment.Left, -1, 11);
        DrawString(police, new Vector2((Size.X - t.X) / 2, Size.Y - 6), Nom, HorizontalAlignment.Left, -1, 11, ButtonPressed ? Ui.TurquoiseVif : Ui.OsTerne.Lightened(0.15f));
    }
}

/// <summary>Choix libre d'une teinte : carré saturation et clarté, réglette des teintes.</summary>
public partial class ChoixTeinte : Control
{
    float _h, _s, _v; int _prise = -1; const float Regle = 14f, Ecart = 8f;
    public event Action<Color> Change;
    public Color Teinte { get => Color.FromHsv(_h, _s, _v); set { value.ToHsv(out float h, out float s, out float v); if (s > 0.01f && v > 0.01f) _h = h; (_s, _v) = (s, v); QueueRedraw(); } }

    public ChoixTeinte() { CustomMinimumSize = new Vector2(100, 104); MouseDefaultCursorShape = CursorShape.Cross; }
    Rect2 Carre => new(0, 0, Size.X, Size.Y - Regle - Ecart);
    Rect2 Reglette => new(0, Size.Y - Regle, Size.X, Regle);

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) { _prise = !b.Pressed ? -1 : b.Position.Y < Carre.End.Y + Ecart / 2 ? 0 : 1; if (b.Pressed) Suit(b.Position); AcceptEvent(); }
        else if (e is InputEventMouseMotion m && _prise >= 0) { Suit(m.Position); AcceptEvent(); }
    }

    void Suit(Vector2 p)
    {
        if (_prise == 1) _h = Mathf.Clamp(p.X / Size.X, 0, 0.999f); else { _s = Mathf.Clamp(p.X / Size.X, 0, 1); _v = 1 - Mathf.Clamp(p.Y / Carre.Size.Y, 0, 1); }
        QueueRedraw(); Change?.Invoke(Teinte);
    }

    void Degrade(Rect2 r, Color a, Color b, bool vertical) => DrawPolygon(new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) }, vertical ? new[] { a, a, b, b } : new[] { a, b, b, a });

    public override void _Draw()
    {
        var c = Carre; Degrade(c, Colors.White, Color.FromHsv(_h, 1, 1), false); Degrade(c, new Color(0, 0, 0, 0), Colors.Black, true); DrawRect(c, Ui.BordDoux, false, 1);
        var g = Reglette; for (int i = 0; i < 12; i++) Degrade(new Rect2(g.Position + new Vector2(g.Size.X * i / 12f, 0), new Vector2(g.Size.X / 12f + 0.5f, g.Size.Y)), Color.FromHsv(i / 12f, 0.75f, 0.75f), Color.FromHsv((i + 1) / 12f % 1f, 0.75f, 0.75f), false);
        DrawRect(g, Ui.BordDoux, false, 1);
        var p = new Vector2(_s * c.Size.X, (1 - _v) * c.Size.Y); DrawArc(p, 6, 0, Mathf.Tau, 24, new Color(0, 0, 0, 0.8f), 3.5f, true); DrawArc(p, 6, 0, Mathf.Tau, 24, Ui.Os, 1.6f, true);
        float x = _h * g.Size.X; DrawRect(new Rect2(x - 2.5f, g.Position.Y - 2, 5, g.Size.Y + 4), new Color(0, 0, 0, 0.8f)); DrawRect(new Rect2(x - 1.5f, g.Position.Y - 1, 3, g.Size.Y + 2), Ui.Os);
    }
}

/// <summary>Petits échantillons de motifs pour les vignettes, tirés du même calcul que la peau.</summary>
public static class Echantillon
{
    public static ImageTexture De(Motif m, int l, int h)
    {
        var img = Image.CreateEmpty(l, h, false, Image.Format.Rgb8); var f = Motifs.De(m); Color nu = Color.FromHtml("8d7654"), c1 = Color.FromHtml("1b130e"), c2 = Color.FromHtml("d0bd98");
        if (m is Motif.Rosettes) c2 = Color.FromHtml("5b3a1d"); if (m is Motif.Zebre) nu = c2; if (m is Motif.Girafe) (nu, c1) = (c2, Color.FromHtml("4d2a16")); if (m == Motif.Ventre) c1 = Color.FromHtml("4a2c18");
        var k = new Couche { Outil = Outil.Motif, Motif = m, Deux = f.Teinte2 != null && m is not (Motif.Zebre or Motif.Girafe), Taille = 0.32f, Densite = m == Motif.Extremites ? 0.3f : 0.5f, Etendue = m switch { Motif.Extremites or Motif.Chaussettes => 0.5f, Motif.Ventre => 0.55f, Motif.Masque => 0.35f, _ => 1f }, Miroir = false };
        if (m is Motif.Ecailles) k.Taille = 0.2f; if (m == Motif.Masque) k.Taille = 0.85f; if (m == Motif.Echine) k.Densite = 0.6f;
        var mes = new Motifs.Mesures { Dos = 1f, Nez = 0.95f, Nuque = 0f, Croupe = 0, Yeux = new[] { new Vector3(0.1f, 0.30f, 0.36f) } }; float ratio = (float)h / l;
        const float maille = 0.105f;
        for (int y = 0; y < h; y++) for (int x = 0; x < l; x++)
        {
            // Facettes : deux triangles par case, décalées d'une rangée sur l'autre.
            float u = (x + 0.5f) / l, v = (1f - (y + 0.5f) / h) * ratio; int j = Mathf.FloorToInt(v / maille); float uu = u / maille + 0.5f * (j & 1) + 0.18f * Mathf.Sin(j * 2.1f); int i = Mathf.FloorToInt(uu); bool haut = uu - i + (v / maille - j) > 1f;
            float a = Motifs.Bruit(new Vector3(i * 7.31f + (haut ? 3.7f : 0), j * 5.17f, 1.3f), 3); var q = f.ParFacette ? new Vector3(0.1f, (j + (haut ? 0.67f : 0.33f)) * maille, (i + (haut ? 0.67f : 0.33f)) * maille) : new Vector3(0.1f, v, u);
            var p = new Motifs.Lieu { Q = q, S = q.Z, H = Mathf.Clamp(q.Y / ratio, 0, 1), L = 1f - Mathf.Clamp(q.Y / ratio, 0, 1), E = 1f - Mathf.Clamp(q.Y / ratio, 0, 1), A = a, Z = m == Motif.Masque ? Motifs.Zone.Tete : m is Motif.Chaussettes ? Motifs.Zone.Membre : Motifs.Zone.Corps };
            if (m == Motif.Echine) { p.Q = new Vector3(v - ratio * 0.5f, 0, u); p.H = 1; }   // vue de dessus
            var (n, _, w) = Motifs.Champ(p, k, mes); var c = n == 0 ? nu : nu.Lerp(n == 1 ? c1 : c2, w); img.SetPixel(x, y, c * (0.86f + 0.28f * a));
        }
        return ImageTexture.CreateFromImage(img);
    }
}
