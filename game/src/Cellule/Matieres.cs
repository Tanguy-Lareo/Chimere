using System.Collections.Generic;
using Godot;

namespace Chimere.Cellule;

/// <summary>Shaders du mode, et la petite texture d'ambiance que tous lisent (voir cellule_commun.gdshaderinc).</summary>
public static class Matieres
{
    static readonly Dictionary<string, Shader> _shaders = new();
    static readonly Dictionary<(Color, Color, Color, float), ShaderMaterial> _facettes = new();
    static Image _image; public static ImageTexture Ambiance { get; private set; }

    public static void Prepare()
    {
        if (Ambiance != null) return;
        _image = Image.CreateEmpty(16, 1, false, Image.Format.Rgbaf); Ambiance = ImageTexture.CreateFromImage(_image);
    }

    /// <summary>Rend les ressources partagées avant la fermeture du moteur.</summary>
    public static void Libere() { _shaders.Clear(); _facettes.Clear(); _image?.Dispose(); Ambiance?.Dispose(); _image = null; Ambiance = null; }

    public static void Regle(int i, Vector4 v) => _image.SetPixel(i, 0, new Color(v.X, v.Y, v.Z, v.W));
    public static void Regle(int i, Color c, float a = 0) { var l = c.SrgbToLinear(); _image.SetPixel(i, 0, new Color(l.R, l.G, l.B, a)); }
    public static void Envoie() => Ambiance.Update(_image);

    public static ShaderMaterial Neuve(string nom)
    {
        Prepare();
        if (!_shaders.TryGetValue(nom, out var s)) _shaders[nom] = s = GD.Load<Shader>($"res://shaders/cellule_{nom}.gdshader");
        var m = new ShaderMaterial { Shader = s }; m.SetShaderParameter("ambiance", Ambiance); return m;
    }

    public static Vector3 V(Color c) => new(c.R, c.G, c.B);

    /// <summary>Matière pleine à facettes, partagée entre tous les objets de même teinte.</summary>
    public static ShaderMaterial Facette(Color clair, Color moyen, Color ombre, float lueur = 0)
    {
        if (_facettes.TryGetValue((clair, moyen, ombre, lueur), out var m)) return m;
        m = Neuve("facette"); m.SetShaderParameter("clair", V(clair)); m.SetShaderParameter("moyen", V(moyen)); m.SetShaderParameter("ombre", V(ombre)); m.SetShaderParameter("lueur", lueur);
        return _facettes[(clair, moyen, ombre, lueur)] = m;
    }

    /// <summary>Dégradé dérivé d'une seule teinte : reflet chaud en haut, ombre brune en bas.</summary>
    public static ShaderMaterial Facette(Color c, float lueur = 0) =>
        Facette(Borne(c * 1.20f + new Color(0.06f, 0.05f, 0.02f)), Borne(c * 0.82f), Borne(new Color(c.R * 0.36f, c.G * 0.42f, c.B * 0.48f)), lueur);
    static Color Borne(Color c) => new(Mathf.Min(c.R, 1), Mathf.Min(c.G, 1), Mathf.Min(c.B, 1));

    public static ShaderMaterial Algue => Facette(new Color(0.63f, 0.68f, 0.29f), new Color(0.35f, 0.42f, 0.15f), new Color(0.13f, 0.21f, 0.09f));
    public static ShaderMaterial AlgueDoree => Facette(new Color(0.96f, 0.84f, 0.38f), new Color(0.66f, 0.54f, 0.18f), new Color(0.33f, 0.26f, 0.09f), 0.10f);
    public static ShaderMaterial Chair => Facette(new Color(0.92f, 0.70f, 0.56f), new Color(0.72f, 0.42f, 0.34f), new Color(0.36f, 0.17f, 0.16f));
    public static ShaderMaterial Perle => Facette(new Color(0.94f, 0.81f, 0.62f), new Color(0.72f, 0.58f, 0.42f), new Color(0.40f, 0.31f, 0.22f));
    public static ShaderMaterial Capsule => Facette(new Color(0.80f, 1.0f, 0.96f), new Color(0.40f, 0.76f, 0.72f), new Color(0.16f, 0.36f, 0.38f), 0.28f);
}
