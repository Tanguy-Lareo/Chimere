using Godot;

namespace Chimere.BuilderUi;

/// <summary>Charte de l'interface du builder : anthracite, os, turquoise terne. Sobre, jamais chaleureux.</summary>
public static class Ui
{
    public static readonly Color Fond = new(0.055f, 0.06f, 0.066f, 0.9f);
    public static readonly Color FondCreux = new(0.03f, 0.033f, 0.037f, 0.85f);
    public static readonly Color Bord = new(0.24f, 0.245f, 0.25f);
    public static readonly Color BordDoux = new(0.16f, 0.165f, 0.17f);
    public static readonly Color Os = new(0.80f, 0.77f, 0.70f);
    public static readonly Color OsTerne = new(0.52f, 0.51f, 0.48f);
    public static readonly Color Turquoise = new(0.34f, 0.63f, 0.60f);
    public static readonly Color TurquoiseVif = new(0.50f, 0.84f, 0.80f);
    public static readonly Color TurquoiseSombre = new(0.13f, 0.25f, 0.245f);
    public static readonly Color Rouge = new(0.68f, 0.28f, 0.24f);
    public static readonly Color RougeSombre = new(0.26f, 0.10f, 0.09f);
    public static readonly Color Vert = new(0.47f, 0.60f, 0.40f);
    public static readonly Color Bouton = new(0.11f, 0.115f, 0.125f);
    public static readonly Color BoutonSurvol = new(0.16f, 0.17f, 0.18f);

    static Font _capitales;
    /// <summary>Police espacée pour les intertitres.</summary>
    public static Font Capitales => _capitales ??= new FontVariation { BaseFont = ThemeDB.FallbackFont, SpacingGlyph = 2 };

    public static StyleBoxFlat Plat(Color fond, Color? bord = null, int rayon = 3, int marge = 8, int epaisseur = 1)
    {
        var sb = new StyleBoxFlat { BgColor = fond, AntiAliasing = true };
        sb.SetCornerRadiusAll(rayon);
        sb.SetContentMarginAll(marge);
        if (bord is { } b) { sb.BorderColor = b; sb.SetBorderWidthAll(epaisseur); }
        return sb;
    }

    public static Theme CreerTheme()
    {
        var t = new Theme { DefaultFontSize = 15 };
        t.SetColor("font_color", "Label", Os);
        t.SetStylebox("panel", "PanelContainer", Plat(Fond, Bord, 4, 14));

        var normal = Plat(Bouton, BordDoux, 3, 7); normal.ContentMarginLeft = normal.ContentMarginRight = 11;
        var survol = Plat(BoutonSurvol, Bord, 3, 7); survol.ContentMarginLeft = survol.ContentMarginRight = 11;
        var presse = Plat(TurquoiseSombre, Turquoise, 3, 7); presse.ContentMarginLeft = presse.ContentMarginRight = 11;
        var inactif = Plat(new Color(0.07f, 0.073f, 0.078f), new Color(0.11f, 0.11f, 0.115f), 3, 7);
        inactif.ContentMarginLeft = inactif.ContentMarginRight = 11;
        foreach (var cls in new[] { "Button", "OptionButton" })
        {
            t.SetStylebox("normal", cls, normal);
            t.SetStylebox("hover", cls, survol);
            t.SetStylebox("pressed", cls, presse);
            t.SetStylebox("hover_pressed", cls, presse);
            t.SetStylebox("disabled", cls, inactif);
            t.SetStylebox("focus", cls, new StyleBoxEmpty());
            t.SetColor("font_color", cls, Os);
            t.SetColor("font_hover_color", cls, Colors.White.Lerp(Os, 0.5f));
            t.SetColor("font_pressed_color", cls, TurquoiseVif);
            t.SetColor("font_hover_pressed_color", cls, TurquoiseVif);
            t.SetColor("font_focus_color", cls, Os);
            t.SetColor("font_disabled_color", cls, new Color(0.33f, 0.33f, 0.32f));
        }

        var champ = Plat(FondCreux, BordDoux, 3, 7);
        var champFocus = Plat(FondCreux, Turquoise, 3, 7);
        t.SetStylebox("normal", "LineEdit", champ);
        t.SetStylebox("focus", "LineEdit", champFocus);
        t.SetColor("font_color", "LineEdit", Os);
        t.SetColor("caret_color", "LineEdit", TurquoiseVif);
        t.SetColor("selection_color", "LineEdit", TurquoiseSombre);
        t.SetColor("font_placeholder_color", "LineEdit", OsTerne);

        var rail = Plat(FondCreux, BordDoux, 2, 0); rail.ContentMarginTop = rail.ContentMarginBottom = 3;
        var railPlein = Plat(Turquoise.Darkened(0.25f), null, 2, 0); railPlein.ContentMarginTop = railPlein.ContentMarginBottom = 3;
        t.SetStylebox("slider", "HSlider", rail);
        t.SetStylebox("grabber_area", "HSlider", railPlein);
        t.SetStylebox("grabber_area_highlight", "HSlider", railPlein);
        var poignee = Poignee(Os); var poigneeVive = Poignee(Colors.White);
        t.SetIcon("grabber", "HSlider", poignee);
        t.SetIcon("grabber_highlight", "HSlider", poigneeVive);
        t.SetIcon("grabber_disabled", "HSlider", Poignee(new Color(0.3f, 0.3f, 0.3f)));

        t.SetStylebox("panel", "PopupMenu", Plat(new Color(0.07f, 0.075f, 0.08f, 0.98f), Bord, 3, 6));
        t.SetStylebox("hover", "PopupMenu", Plat(TurquoiseSombre, null, 2, 4));
        t.SetColor("font_color", "PopupMenu", Os);
        t.SetColor("font_hover_color", "PopupMenu", TurquoiseVif);
        t.SetColor("font_disabled_color", "PopupMenu", OsTerne);
        t.SetConstant("v_separation", "PopupMenu", 8);

        t.SetStylebox("panel", "TooltipPanel", Plat(new Color(0.04f, 0.043f, 0.047f, 0.97f), Bord, 3, 9));
        t.SetColor("font_color", "TooltipLabel", Os);
        t.SetFontSize("font_size", "TooltipLabel", 14);

        var barre = Plat(new Color(0.3f, 0.3f, 0.3f, 0.5f), null, 3, 0);
        t.SetStylebox("scroll", "VScrollBar", Plat(new Color(0, 0, 0, 0.2f), null, 3, 3));
        t.SetStylebox("grabber", "VScrollBar", barre);
        t.SetStylebox("grabber_highlight", "VScrollBar", barre);
        t.SetStylebox("grabber_pressed", "VScrollBar", barre);

        t.SetConstant("separation", "HSeparator", 10);
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = BordDoux, Thickness = 1 });
        t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = BordDoux, Thickness = 1, Vertical = true });
        return t;
    }

    static ImageTexture Poignee(Color c)
    {
        const int w = 10, h = 20;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(c);
        for (int x = 0; x < w; x++) { img.SetPixel(x, 0, c.Darkened(0.5f)); img.SetPixel(x, h - 1, c.Darkened(0.5f)); }
        return ImageTexture.CreateFromImage(img);
    }

    public static Label Texte(string texte, int taille = 15, Color? couleur = null)
    {
        var l = new Label { Text = texte };
        l.AddThemeFontSizeOverride("font_size", taille);
        if (couleur is { } c) l.AddThemeColorOverride("font_color", c);
        return l;
    }

    /// <summary>Intertitre en capitales espacées, discret.</summary>
    public static Label Intertitre(string texte)
    {
        var l = Texte(texte.ToUpperInvariant(), 12, OsTerne);
        l.AddThemeFontOverride("font", Capitales);
        return l;
    }

    public static Label Titre(string texte)
    {
        var l = Texte(texte.ToUpperInvariant(), 19, Os);
        l.AddThemeFontOverride("font", Capitales);
        return l;
    }

    public static Button Bouton_(string texte, int taille = 15)
    {
        var b = new Button { Text = texte, FocusMode = Control.FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", taille);
        return b;
    }

    // ---- libellés de contenu (repli : la clé telle quelle) ----
    public static string Animal(string a) => a switch
    {
        "poney" => "Poney", "crocodile" => "Crocodile", "dromadaire" => "Dromadaire", "chimpanze" => "Chimpanzé",
        "rhinoceros" => "Rhinocéros", "pelican" => "Pélican", "murene" => "Murène",
        "requin_marteau" => "Marteau",   // le nom entier ne tient pas sous une vignette ; l'infobulle le donne
        _ => Majuscule(a.Replace('_', ' ')),
    };

    public static string Capacite(string c) => c switch
    {
        "saisie" => "Saisie", "grimpe" => "Grimpe", "nage" => "Nageur endurant", "fond" => "Marche au fond de l’eau", "vole" => "Ailes", "flotte" => "Flotte sur l’eau", "rive" => "Se hisse sur la rive", "venin" => "Épines venimeuses", "suspend" => "Flotte dans l’air", "engourdit" => "Engourdit",
        "eau_trouble" => "Voit en eau trouble", "sobre" => "Sobre", "vision_large" => "Vision large",
        "vision_precise" => "Vision précise", "alerte" => "Ouïe en alerte", "vision_nocturne" => "Voit la nuit", "anti_sable" => "Yeux anti-sable",
        _ => Majuscule(c.Replace('_', ' ')),
    };

    public static string Aliment(string d) => d switch
    {
        "herbe" => "herbe", "proie" => "proies", "poisson" => "poissons", "plante_coriace" => "plantes coriaces", "vase" => "vase (filtrée)",
        "fruit" => "fruits", _ => d.Replace('_', ' '),
    };

    public static string Majuscule(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];

    public static string Nombre(float v, string format = "0.#") =>
        v.ToString(format, System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
}
