using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.BuilderUi;

/// <summary>L'atelier pendant une partie : la créature se paie en ADN et ne porte que des pièces connues de la lignée.</summary>
public partial class Builder
{
    Lignee L => Session.Lignee;
    PanelContainer _bandeau; Label _adn, _age, _fort;
    /// <summary>Première créature de la lignée : l'animal d'origine peut encore changer.</summary>
    bool Naissance => L != null && L.F.Generation == 0;

    void BuildLignee()
    {
        if (L == null) return;
        _bandeau = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; _bandeau.AddThemeStyleboxOverride("panel", Ui.Plat(Ui.Fond, Ui.Bord, 4, 10));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 0); _bandeau.AddChild(v); _ui.AddChild(_bandeau);
        _adn = Ui.Texte("", 22, Ui.TurquoiseVif); _adn.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(_adn);
        _age = Ui.Texte("", 13, Ui.OsTerne); _age.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(_age);
        _fort = Ui.Texte("", 13, Ui.Turquoise); _fort.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(_fort);
        _exploreButton.Text = Naissance ? "NAÎTRE" : "RENAÎTRE"; _ileButton.Text = "Renoncer";
        _ileButton.TooltipText = Naissance ? "Revenir au choix du monde" : "Revenir au nid sans changer de corps";
        _loadButton.Visible = false; _nameEdit.PlaceholderText = "Nom de ta lignée";
    }

    void PlaceLignee(float x, float w)
    {
        if (_bandeau == null) return;
        _bandeau.ResetSize(); _bandeau.Position = new Vector2(x + (w - _bandeau.Size.X) * 0.5f, Marge);
    }

    void RefreshLignee()
    {
        if (L == null || _adn == null) return;
        int r = L.Reste(Blueprint); _adn.Text = $"{r} ADN"; _adn.AddThemeColorOverride("font_color", r < 0 ? Ui.Rouge.Lightened(0.2f) : Ui.TurquoiseVif);
        _age.Text = Naissance ? $"à dépenser sur {L.Adn}   ·   choisis d’où tu viens" : $"à dépenser sur {L.Adn}   ·   {L.NomAge}   ·   génération {L.F.Generation}";
        string fort = L.DitRenfort(Blueprint); _fort.Text = $"Ce que tu gardes te fortifie : {fort}"; _fort.Visible = fort != "";
        _exploreButton.TooltipText = Naissance ? $"Naître sur {L.Planete.Nom}" : $"Renaître au nid, sur {L.Planete.Nom}";
        UpdateLayout();
    }

    /// <summary>Un changement est refusé s'il coûte trop cher ou s'il pose une pièce encore inconnue ; alléger reste toujours permis.</summary>
    bool Accepte(CreatureBlueprint avant)
    {
        if (L == null || L.Permet(Blueprint)) return true;
        var inconnue = Blueprint.Parts.Values.Select(e => PartRegistry.Get(e.Id)).FirstOrDefault(d => !L.Connait(d) && avant.Parts.Values.All(o => o.Id != d.Id));
        if (inconnue != null) { Toast($"{inconnue.DisplayName} : ta lignée ne connaît pas encore cette pièce.", true); return false; }
        int cout = Lignee.Valeur(Blueprint) - Lignee.Valeur(avant); if (cout <= 0) return true;
        Toast($"Il manque {-L.Reste(Blueprint)} ADN pour cela.", true); return false;
    }

    /// <summary>Prix et accès d'une pièce, posés sur sa vignette.</summary>
    void Etiquette(Tile b, PartDef def, bool current)
    {
        if (L == null || def.Model == null) return;
        bool connue = L.Connait(def); int prix = Lignee.Prix(def), rendu = !Slots.IsDetail(Selected) && Blueprint.Parts.TryGetValue(Selected ?? "", out var e) ? Lignee.Prix(e) : 0;
        bool cher = !current && prix - rendu > L.Reste(Blueprint);
        var t = Ui.Texte(connue ? prix.ToString() : "?", connue ? 13 : 26, !connue ? Ui.OsTerne : cher ? Ui.Rouge.Lightened(0.25f) : Ui.TurquoiseVif); t.MouseFilter = Control.MouseFilterEnum.Ignore;
        t.SetAnchorsPreset(Control.LayoutPreset.FullRect); t.HorizontalAlignment = connue ? HorizontalAlignment.Right : HorizontalAlignment.Center; t.VerticalAlignment = connue ? VerticalAlignment.Top : VerticalAlignment.Center; t.OffsetRight = connue ? -5 : 0; t.OffsetBottom = connue ? -1 : 0;
        t.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f)); t.AddThemeConstantOverride("outline_size", 4); b.AddChild(t);
        if (b.Picture != null) b.Picture.Modulate = !connue ? new Color(0.10f, 0.11f, 0.13f, 0.9f) : cher ? new Color(1, 1, 1, 0.45f) : Colors.White;
        b.TooltipText = connue ? $"{def.DisplayName}, {prix} ADN\n" + string.Join("\n", b.TooltipText.Split('\n').Skip(1)) : "Pièce inconnue\nElle s’apprend d’une bête qui la porte (vaincue, dévorée ou alliée) ou dans un lieu à découvrir.";
    }

    /// <summary>La lignée prend ce corps et retourne sur sa planète.</summary>
    public bool Renait()
    {
        if (L == null) return false;
        if (string.IsNullOrWhiteSpace(Blueprint.Name)) Blueprint.Name = "Chimère";
        bool nait = Naissance; if (!L.Evolue(Blueprint)) { Toast(Blueprint.IsPlayable ? "Cette créature dépasse ce que ta lignée peut donner." : "Créature incomplète.", true); return false; }
        if (nait && Session.Heritage != null) Cellule.Gardee.Efface(); if (nait) Session.Heritage = null;   // légué une fois pour toutes
        return Part();
    }

    /// <summary>Retour sans rien changer : au nid, ou au choix du monde si rien n'est encore né.</summary>
    public void Renonce()
    {
        if (Naissance) { Session.Planete = L.Planete.Copie(); Session.Lignee = null; Session.Current = null; GetTree().ChangeSceneToFile("res://scenes/Generateur.tscn"); }
        else Part();
    }

    bool Part()
    {
        Session.Current = L.Creature; Session.Planete = L.Planete.Copie();
        GetTree().ChangeSceneToFile("res://scenes/World.tscn"); return true;
    }
}
