using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>Interface de l'atelier de peinture : outils et teintes à gauche, robes et couches à droite.</summary>
public partial class Builder
{
    Button _ongletPieces, _ongletPeinture;
    Control _statsBox, _peintBox, _piecesContenu; VBoxContainer _couchesBox, _listeCouches, _reglageBox;
    readonly Dictionary<string, BoutonOutil> _outils = new();
    readonly List<Action> _rafraichit = new();   // remet chaque réglage à sa valeur
    Control _blocBrosse, _blocCible, _blocMotifs, _blocBordEtc; Button _pastille1, _pastille2; Label _nomTeinte1, _nomTeinte2, _titreReglage; BoutonOutil _secondeOption;
    ChoixTeinte _choix; string _signatureCouches; readonly Dictionary<Motif, Button> _tuiles = new();

    // ------------------------------------------------------------------ petits assemblages
    static HBoxContainer Rangee(int ecart = 5) { var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", ecart); return h; }

    Button Puce(Container dans, string texte, string aide, Func<bool> etat, Action clic, int taille = 12)
    {
        var b = Ui.Bouton_(texte, taille); Serre(b, 5, 3); b.ToggleMode = true; b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; b.TooltipText = aide; b.Pressed += () => { clic(); RefreshPeinture(); }; dans.AddChild(b);
        _rafraichit.Add(() => b.SetPressedNoSignal(etat())); return b;
    }

    HSlider Reglette(Container dans, Func<string> nom, Func<float> lit, Action<float> ecrit)
    {
        var r = Rangee(8); var l = Ui.Texte("", 13, Ui.OsTerne.Lightened(0.15f)); l.CustomMinimumSize = new Vector2(78, 0); l.ClipText = true; r.AddChild(l);
        var s = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.01, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(80, 20), FocusMode = Control.FocusModeEnum.None };
        var v = Ui.Texte("", 13, Ui.Os); v.CustomMinimumSize = new Vector2(40, 0); v.HorizontalAlignment = HorizontalAlignment.Right; r.AddChild(s); r.AddChild(v); dans.AddChild(r);
        s.ValueChanged += x => { ecrit((float)x); v.Text = Pct((float)x); };
        _rafraichit.Add(() => { string n = nom(); r.Visible = n != null; l.Text = n ?? ""; s.SetValueNoSignal(lit()); v.Text = Pct(lit()); }); return s;
    }

    static VBoxContainer Colonne(int ecart = 6) { var v = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", ecart); return v; }

    static void Peins(Button b, Color c, bool actif, int rayon = 3)
    {
        b.AddThemeStyleboxOverride("normal", Ui.Plat(c, actif ? Ui.TurquoiseVif : new Color(0, 0, 0, 0.6f), rayon, 0, actif ? 2 : 1)); b.AddThemeStyleboxOverride("hover", Ui.Plat(c, actif ? Ui.TurquoiseVif : Ui.Os, rayon, 0, actif ? 2 : 1)); b.AddThemeStyleboxOverride("pressed", Ui.Plat(c, Ui.TurquoiseVif, rayon, 0, 2));
    }

    // ------------------------------------------------------------------ gauche
    /// <summary>En-tête du panneau de gauche : pièces ou peinture, annuler, rétablir. « pieces » : contenu du premier onglet.</summary>
    void BuildOnglets(VBoxContainer pieces)
    {
        var tout = Colonne(9); _left.AddChild(tout); var tete = Rangee(4); tout.AddChild(tete);
        Button Onglet(string nom, string aide, bool peinture)
        {
            var b = Ui.Bouton_(nom.ToUpperInvariant(), 14); b.AddThemeFontOverride("font", Ui.Capitales); b.ToggleMode = true; b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; b.TooltipText = aide; b.Pressed += () => { OuvrePeinture(peinture); RefreshAll(); }; tete.AddChild(b); return b;
        }
        _ongletPieces = Onglet("Pièces", "Assembler la créature (Tab)", false); _ongletPeinture = Onglet("Peinture", "Peindre sa peau (Tab)", true);
        BoutonOutil Pas(string dessin, string aide, Action a) { var b = new BoutonOutil { Dessin = dessin, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(32, 32), TooltipText = aide }; Serre(b, 4); b.Pressed += a; tete.AddChild(b); return b; }
        _annule = Pas("annuler", "Annuler (Ctrl+Z)", Annule); _retablit = Pas("retablir", "Rétablir (Ctrl+Y)", Retablit);
        _piecesContenu = pieces; tout.AddChild(pieces); BuildPeinture(tout); RefreshHistoire();
    }

    /// <summary>Réglages fins dépliés.</summary>
    public static bool FinOuvert;

    /// <summary>Réglages repliés qui ne sont plus ceux de départ : on les voit sans ouvrir.</summary>
    string Ecarts()
    {
        var l = new List<string>(); bool brosse = OutilChoisi is Outil.Pinceau or Outil.Gomme;
        if (_effet != Effet.Mat && OutilChoisi != Outil.Gomme) l.Add(_effet == Effet.Usure ? "usé" : _effet.ToString().ToLowerInvariant());
        if (brosse) { if (_force < 0.995f) l.Add($"force {Pct(_force)}"); if (_bord != Bord.Net) l.Add(_bord == Bord.Fondu ? "fondu" : "par facettes"); if (!_symetrie) l.Add("un seul côté"); }
        else if (_matieres != Matieres.Robe) l.Add(string.Join(" et ", new[] { (Matieres.Chair, "chair"), (Matieres.Poil, "poil"), (Matieres.Corne, "corne") }.Where(m => (_matieres & m.Item1) != 0).Select(m => m.Item2)));
        return l.Count == 0 ? "" : " : " + string.Join(", ", l);
    }

    void BuildPeinture(Container dans)
    {
        var box = Colonne(8); box.SizeFlagsVertical = Control.SizeFlags.ExpandFill; box.Visible = false; dans.AddChild(box); _peintBox = box;
        var outils = Rangee(5); box.AddChild(outils);
        void Outille(string cle, string nom, string aide, Action a)
        {
            var b = new BoutonOutil { Dessin = cle, Nom = nom, ToggleMode = true, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(52, 52), TooltipText = aide, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            Serre(b, 2); b.Pressed += a; outils.AddChild(b); _outils[cle] = b;
        }
        Outille("pinceau", "Pinceau", "Peindre à main levée (B)", () => ChoisitOutil(Outil.Pinceau)); Outille("pot", "Pot", "Verser une teinte sur la bête ou sur une pièce (P)", () => ChoisitOutil(Outil.Pot));
        Outille("motif", "Motif", "Rayures, rosettes, ventre clair… (M)", () => ChoisitOutil(Outil.Motif)); Outille("gomme", "Gomme", "Rendre la robe d'origine (G)", () => ChoisitOutil(Outil.Gomme)); Outille("pipette", "Pipette", "Prélever une teinte sur la bête (I, ou Alt + clic)", PrendPipette);

        // Pinceau et gomme
        var brosse = Colonne(6); _blocBrosse = brosse; box.AddChild(brosse);
        Reglette(brosse, () => "Taille", () => _taille, v => _taille = Mathf.Max(v, 0.02f));
        // Le reste se replie : un pinceau, une taille, une teinte suffisent pour commencer.
        var fin = Colonne(6); var finBrosse = Colonne(6); var finCible = Colonne(6); fin.AddChild(finBrosse); fin.AddChild(finCible);
        Reglette(finBrosse, () => "Force", () => _force, v => _force = v);
        var bords = Rangee(); finBrosse.AddChild(bords);
        Puce(bords, "Bord net", "Coupé droit à travers les facettes", () => _bord == Bord.Net, () => _bord = Bord.Net); Puce(bords, "Par facettes", "Colore des facettes entières", () => _bord == Bord.Facettes, () => _bord = Bord.Facettes); Puce(bords, "Fondu", "Se dissipe de facette en facette", () => _bord == Bord.Fondu, () => _bord = Bord.Fondu);

        // Pot et motif
        var cible = Colonne(6); _blocCible = cible; box.AddChild(cible); var qui = Rangee(); cible.AddChild(qui);
        Puce(qui, "Toute la bête", "D'un bout à l'autre, sans rupture aux raccords", () => !_unePiece, () => _unePiece = false); Puce(qui, "Une pièce", "Vise une pièce sur la bête, puis clique", () => _unePiece, () => _unePiece = true);
        var ou = Rangee(); finCible.AddChild(ou);
        void Mat(string nom, Matieres m, string aide) => Puce(ou, nom, aide, () => (_matieres & m) != 0, () => { if ((_matieres ^ m) != 0) _matieres ^= m; });
        Mat("Chair", Matieres.Chair, "Peau, pelage court, écailles du corps"); Mat("Poil", Matieres.Poil, "Mèches, crinières, plumes"); Mat("Corne", Matieres.Corne, "Cornes, griffes, sabots, dents");

        var plis = Ui.Bouton_("", 12); Serre(plis, 7, 4); plis.Alignment = HorizontalAlignment.Left; plis.ClipText = true; plis.TooltipText = "Force, bord, côtés, matières et effets"; plis.Pressed += () => { FinOuvert = !FinOuvert; RefreshPeinture(); };
        box.AddChild(plis); box.AddChild(fin); var effets = Rangee(3); fin.AddChild(effets);
        _rafraichit.Add(() => { fin.Visible = FinOuvert; finBrosse.Visible = OutilChoisi is Outil.Pinceau or Outil.Gomme; finCible.Visible = !finBrosse.Visible; plis.Text = (FinOuvert ? "▾  " : "▸  ") + "Plus de réglages" + (FinOuvert ? "" : Ecarts()); });
        foreach (var (e, nom, aide) in new[] { (Effet.Mat, "Mat", "Pigment ordinaire"), (Effet.Luisant, "Luisant", "Gras, humide : accroche la lumière"), (Effet.Lueur, "Lueur", "Braise ou phosphorescence"), (Effet.Usure, "Usé", "Pigment écaillé, la robe reparaît"), (Effet.Cicatrice, "Cicatrice", "Trait pâle bordé de sombre, au pinceau") })
        { var b = Puce(effets, nom, aide, () => _effet == e, () => _effet = e, 11); if (e == Effet.Cicatrice) _rafraichit.Add(() => b.Visible = OutilChoisi == Outil.Pinceau); }
        _blocBordEtc = effets;
        var cotes = Rangee(); finBrosse.AddChild(cotes); Puce(cotes, "Les deux côtés", "Le trait se reflète de l'autre côté de la bête", () => _symetrie, () => _symetrie = true); Puce(cotes, "Un seul côté", "Marque asymétrique", () => !_symetrie, () => _symetrie = false);

        // Motifs
        var bloc = Colonne(5); _blocMotifs = bloc; box.AddChild(bloc); bloc.AddChild(Ui.Intertitre("Motifs")); var grille = new GridContainer { Columns = 5 }; grille.AddThemeConstantOverride("h_separation", 5); grille.AddThemeConstantOverride("v_separation", 5); bloc.AddChild(grille);
        foreach (var m in Enum.GetValues<Motif>().Where(m => m != Motif.Aucun))
        {
            var b = new Button { CustomMinimumSize = new Vector2(55, 48), FocusMode = Control.FocusModeEnum.None, TooltipText = Motifs.De(m).Nom, ToggleMode = true, ClipContents = true };
            b.AddThemeStyleboxOverride("normal", Ui.Plat(Ui.FondCreux, Ui.BordDoux, 3, 2)); b.AddThemeStyleboxOverride("hover", Ui.Plat(Ui.FondCreux, Ui.Os, 3, 2)); b.AddThemeStyleboxOverride("pressed", Ui.Plat(Ui.FondCreux, Ui.TurquoiseVif, 3, 2, 2)); b.AddThemeStyleboxOverride("hover_pressed", Ui.Plat(Ui.FondCreux, Ui.TurquoiseVif, 3, 2, 2));
            var t = new TextureRect { Texture = Echantillon.De(m, 98, 84), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = Control.MouseFilterEnum.Ignore };
            t.SetAnchorsPreset(Control.LayoutPreset.FullRect); t.OffsetLeft = t.OffsetTop = 3; t.OffsetRight = t.OffsetBottom = -3; b.AddChild(t);
            b.Pressed += () => ChoisitMotif(m); grille.AddChild(b); _tuiles[m] = b;
        }

        // Teintes
        box.AddChild(new HSeparator()); var teintes = Rangee(8); box.AddChild(teintes);
        (Button, Label) Grande(bool seconde)
        {
            var v = Colonne(3); var l = Ui.Texte("", 12, Ui.OsTerne.Lightened(0.15f)); l.ClipText = true; var b = new Button { CustomMinimumSize = new Vector2(0, 28), FocusMode = Control.FocusModeEnum.None, TooltipText = "Teinte à changer" }; b.Pressed += () => { _secondeActive = seconde; RefreshPeinture(); };
            v.AddChild(l); v.AddChild(b); teintes.AddChild(v); return (b, l);
        }
        (_pastille1, _nomTeinte1) = Grande(false); (_pastille2, _nomTeinte2) = Grande(true);
        _secondeOption = new BoutonOutil { TooltipText = "Seconde teinte facultative : l'employer, ou laisser voir la robe", ToggleMode = true, FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkEnd, CustomMinimumSize = new Vector2(30, 28) }; Serre(_secondeOption, 2, 2); teintes.AddChild(_secondeOption);
        _secondeOption.Toggled += on => { _deux = on; if (!on) _secondeActive = false; RegleCouche("deux", c => { c.Deux = on; c.C2 = _c2; }); RefreshPeinture(); };
        var nuances = new GridContainer { Columns = 8 }; nuances.AddThemeConstantOverride("h_separation", 4); nuances.AddThemeConstantOverride("v_separation", 4); box.AddChild(nuances);
        foreach (var c in RobesPretes.Nuancier) { var b = new Button { CustomMinimumSize = new Vector2(33, 22), FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; Peins(b, c, false); b.Pressed += () => ChoisitTeinte(c, _secondeActive); nuances.AddChild(b); }
        _choix = new ChoixTeinte { SizeFlagsVertical = Control.SizeFlags.ExpandFill }; _choix.Change += c => ChoisitTeinte(c, _secondeActive); box.AddChild(_choix);
    }

    // ------------------------------------------------------------------ droite
    void BuildCouches()
    {
        var box = Colonne(7); _couchesBox = box; box.Visible = false; _right.AddChild(box);
        box.AddChild(Ui.Titre("Robe")); box.AddChild(Ui.Intertitre("Robes toutes prêtes"));
        var grille = new GridContainer { Columns = 3 }; grille.AddThemeConstantOverride("h_separation", 5); grille.AddThemeConstantOverride("v_separation", 5); box.AddChild(grille);
        foreach (var (nom, couches) in RobesPretes.Toutes)
        {
            var b = Echantillonnee(nom, couches); b.TooltipText = "Remplace pots et motifs, garde tes coups de pinceau. Recliquer : un autre tirage."; b.Pressed += () => Enrobe(nom); grille.AddChild(b);
        }
        // Celles du joueur : gardées d'une bête à l'autre.
        var tm = Rangee(); box.AddChild(tm); var titreMes = Ui.Intertitre("Mes robes"); titreMes.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; tm.AddChild(titreMes);
        var garder = Ui.Bouton_("Garder celle-ci", 12); Serre(garder, 8, 3); garder.TooltipText = "Garde cette peinture pour en habiller d'autres bêtes"; tm.AddChild(garder);
        _saisieRobe = new LineEdit { Visible = false, MaxLength = MesRobes.NomMax, PlaceholderText = "Nom de la robe, puis Entrée" }; _saisieRobe.AddThemeFontSizeOverride("font_size", 13); box.AddChild(_saisieRobe);
        garder.Pressed += () => { if (_saisieRobe.Visible) { ValideRobe(); return; } _saisieRobe.Visible = true; _saisieRobe.Text = Blueprint.Name.Length > MesRobes.NomMax ? Blueprint.Name[..MesRobes.NomMax] : Blueprint.Name; _saisieRobe.GrabFocus(); _saisieRobe.SelectAll(); RefreshPeinture(); };
        _saisieRobe.TextSubmitted += _ => ValideRobe();
        _rafraichit.Add(() => { garder.Disabled = Blueprint.Peinture.Vide; if (garder.Disabled) _saisieRobe.Visible = false; garder.Text = _saisieRobe.Visible ? "Garder" : "Garder celle-ci"; MontreMesRobes(); });
        _defileMes = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; box.AddChild(_defileMes); _mesRobes = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; _mesRobes.AddThemeConstantOverride("h_separation", 5); _mesRobes.AddThemeConstantOverride("v_separation", 5); _defileMes.AddChild(_mesRobes);
        box.AddChild(new HSeparator());

        var reglage = Colonne(4); _reglageBox = reglage; box.AddChild(reglage);
        var tr = Rangee(); reglage.AddChild(tr); _titreReglage = Ui.Texte("", 16, Ui.TurquoiseVif); _titreReglage.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; _titreReglage.ClipText = true; tr.AddChild(_titreReglage);
        var tirage = Ui.Bouton_("Autre tirage", 12); Serre(tirage, 8, 3); tirage.TooltipText = "Même motif, autre dessin"; tirage.Pressed += () => RegleCouche(null, c => c.Graine++); tr.AddChild(tirage); _rafraichit.Add(() => tirage.Visible = CoucheChoisie is { Outil: Outil.Motif } c && Motifs.De(c.Motif).Tirage);
        Motifs.Fiche F() => CoucheChoisie is { Outil: Outil.Motif } c ? Motifs.De(c.Motif) : null;
        Reglette(reglage, () => F()?.Taille, () => CoucheChoisie?.Taille ?? 0, v => RegleCouche("taille", c => c.Taille = v)); Reglette(reglage, () => F()?.Densite, () => CoucheChoisie?.Densite ?? 0, v => RegleCouche("densite", c => c.Densite = v));
        Reglette(reglage, () => F()?.Etendue, () => CoucheChoisie?.Etendue ?? 0, v => RegleCouche("etendue", c => c.Etendue = v)); Reglette(reglage, () => "Force", () => CoucheChoisie?.Force ?? 1, v => RegleCouche("force", c => c.Force = v));

        var tl = Rangee(); box.AddChild(tl); var titre = Ui.Intertitre("Couches"); titre.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; tl.AddChild(titre);
        var defile = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; box.AddChild(defile); _listeCouches = Colonne(4); defile.AddChild(_listeCouches);
        var vide = Ui.Bouton_("Tout effacer", 13); vide.TooltipText = "Rend la robe d'origine"; vide.Pressed += EffaceTout; box.AddChild(vide); _rafraichit.Add(() => vide.Disabled = Blueprint.Peinture.Vide);
    }

    /// <summary>Bouton d'une robe, souligné de trois de ses teintes.</summary>
    Button Echantillonnee(string nom, Couche[] couches)
    {
        var b = Ui.Bouton_(nom, 12); Serre(b, 4, 4); b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; b.CustomMinimumSize = new Vector2(0, 40); b.Alignment = HorizontalAlignment.Center; b.ClipText = true; b.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        // Trois teintes de la robe, en liseré.
        var t = couches.SelectMany(c => c.Deux ? new[] { c.C1, c.C2 } : new[] { c.C1 }).Distinct().Take(3).ToArray();
        for (int i = 0; i < t.Length; i++) { var r = new ColorRect { Color = t[i], MouseFilter = Control.MouseFilterEnum.Ignore, AnchorLeft = i / (float)t.Length, AnchorRight = (i + 1f) / t.Length, AnchorTop = 1, AnchorBottom = 1, OffsetTop = -7, OffsetBottom = -2, OffsetLeft = i == 0 ? 3 : 0, OffsetRight = i == t.Length - 1 ? -3 : 0 }; b.AddChild(r); }
        return b;
    }

    LineEdit _saisieRobe; GridContainer _mesRobes; ScrollContainer _defileMes; string _mesRobesVues, _jeter;

    void ValideRobe() { string nom = _saisieRobe.Text; _saisieRobe.Visible = false; _saisieRobe.ReleaseFocus(); GardeRobe(nom); }

    /// <summary>Range les robes gardées ; la croix demande un second clic, car rien ne ramène une robe jetée.</summary>
    void MontreMesRobes()
    {
        if (_mesRobesVues == (_jeter ?? "")) return; _mesRobesVues = _jeter ?? "";
        foreach (var n in _mesRobes.GetChildren()) { _mesRobes.RemoveChild(n); n.QueueFree(); }
        var l = MesRobes.Toutes(); _defileMes.Visible = l.Count > 0; _defileMes.CustomMinimumSize = new Vector2(0, 45 * Mathf.Min(2, (l.Count + 2) / 3) - 5);
        foreach (var (nom, couches) in l)
        {
            bool sur = _jeter == nom; var b = Echantillonnee(sur ? "Jeter ?" : nom, couches); b.TooltipText = sur ? "Cliquer encore pour jeter cette robe" : $"{nom}\nRemplace toute la peinture (Ctrl+Z pour revenir)"; b.Pressed += () => { if (sur) { _jeter = null; JetteRobe(nom); } else { _jeter = null; EnrobeDe(nom); } };
            if (sur) b.AddThemeColorOverride("font_color", Ui.Rouge.Lightened(0.3f));
            var x = new BoutonOutil { Dessin = "croix", FocusMode = Control.FocusModeEnum.None, TooltipText = sur ? "Garder" : "Jeter cette robe", AnchorLeft = 1, AnchorRight = 1, OffsetLeft = -17, OffsetRight = -1, OffsetTop = 1, OffsetBottom = 17, Flat = true };
            x.Pressed += () => { _jeter = sur ? null : nom; MontreMesRobes(); }; b.AddChild(x); _mesRobes.AddChild(b);
        }
    }

    /// <summary>La première pièce peinte, et combien d'autres : deux noms ne tenaient pas dans la ligne.</summary>
    static string Ou(System.Collections.Generic.List<string> l) => l.Count == 0 ? "" : Slots.Label(l[0]).ToLowerInvariant() + (l.Count > 1 ? $" + {l.Count - 1}" : "");

    string NomCouche(Couche c, int n)
    {
        string nom = c.Outil switch { Outil.Pot => "Pot", Outil.Gomme => "Gomme", Outil.Pinceau => c.Effet == Effet.Cicatrice ? "Cicatrice" : "Pinceau", _ => Motifs.De(c.Motif).Nom };
        if (n > 1) nom += $" × {n}";
        string ou = c.Outil is Outil.Pinceau or Outil.Gomme ? Ou(c.Traits.Select(t => t.Piece).Distinct().ToList()) : c.Pieces.Length > 0 ? string.Join(", ", c.Pieces.Select(p => Slots.Label(p).ToLowerInvariant())) : (c.Sur & Matieres.Robe) == 0 ? "corne" : "";
        return ou == "" ? nom : $"{nom} : {ou}";
    }

    void RefreshCouches()
    {
        var l = Blueprint.Peinture.Couches; string sig = _couche + "|" + string.Join("|", l.Select(c => $"{c.Outil}{c.Motif}{c.C1.ToHtml()}{c.C2.ToHtml()}{c.Deux}{c.Visible}{c.Traits.Count}{string.Join(",", c.Pieces)}")); if (sig == _signatureCouches) return; _signatureCouches = sig;
        foreach (var n in _listeCouches.GetChildren()) { _listeCouches.RemoveChild(n); n.QueueFree(); }
        if (l.Count == 0) { _listeCouches.AddChild(Wrapped("Rien n'est encore peint. Choisis une robe ci-dessus, ou un outil à gauche.", Ui.OsTerne, 13)); return; }
        // Les coups de pinceau qui se suivent, de même teinte, tiennent sur une ligne.
        var g = new List<(int i, int n)>(); bool Brosse(Couche c) => c.Outil is Outil.Pinceau or Outil.Gomme;
        for (int i = 0; i < l.Count; i++) if (g.Count > 0 && Brosse(l[i]) && l[i].Outil == l[i - 1].Outil && (l[i].Outil == Outil.Gomme || l[i].C1 == l[i - 1].C1) && l[i].Effet == l[i - 1].Effet && l[i].Visible == l[i - 1].Visible) g[^1] = (g[^1].i, g[^1].n + 1); else g.Add((i, 1));
        for (int k = g.Count - 1; k >= 0; k--)
        {
            var (i, n) = g[k]; var c = l[i]; var r = Rangee(3); int rang = k;
            BoutonOutil Petit(string dessin, string aide, Action a, bool actif = true) { var b = new BoutonOutil { Dessin = dessin, TooltipText = aide, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(24, 28), Disabled = !actif }; Serre(b, 1, 1); b.Pressed += a; r.AddChild(b); return b; }
            Petit(c.Visible ? "oeil" : "ferme", c.Visible ? "Cacher" : "Montrer", () => Montre(i, n));
            var nom = Ui.Bouton_(NomCouche(c, n), 12); Serre(nom, 7, 4); nom.Alignment = HorizontalAlignment.Left; nom.ClipText = true; nom.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; nom.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; nom.CustomMinimumSize = new Vector2(60, 28); nom.ToggleMode = true; nom.SetPressedNoSignal(i == _couche); nom.TooltipText = NomCouche(c, n) + (n == 1 && c.Outil != Outil.Gomme ? "\nCliquer pour régler ses teintes et sa forme" : "");
            if (!c.Visible) nom.Modulate = new Color(1, 1, 1, 0.45f); nom.Pressed += () => { if (n == 1 && c.Outil != Outil.Gomme) ChoisitCouche(i); else nom.SetPressedNoSignal(false); };
            if (c.Outil != Outil.Gomme) { var t = c.Deux ? new[] { c.C1, c.C2 } : new[] { c.C1 }; foreach (var q in t) { var e = new Panel { CustomMinimumSize = new Vector2(12, 20), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore }; e.AddThemeStyleboxOverride("panel", Ui.Plat(q, new Color(0, 0, 0, 0.6f), 2, 0)); r.AddChild(e); } }
            r.AddChild(nom);
            Petit("haut", "Passer au-dessus", () => { var h = g[rang + 1]; Deplace(i, n, h.i, h.n); }, k < g.Count - 1); Petit("bas", "Passer dessous", () => { var b = g[rang - 1]; Deplace(i, n, b.i, b.n); }, k > 0); Petit("croix", "Supprimer", () => Retire(i, n)); _listeCouches.AddChild(r);
        }
    }

    // ------------------------------------------------------------------ mise à jour
    void RefreshPeinture()
    {
        if (_peintBox == null || _couchesBox == null || Blueprint == null) return;
        _ongletPieces.SetPressedNoSignal(!ModePeinture); _ongletPeinture.SetPressedNoSignal(ModePeinture); _piecesContenu.Visible = !ModePeinture; _peintBox.Visible = ModePeinture; _statsBox.Visible = !ModePeinture; _couchesBox.Visible = ModePeinture;
        if (!ModePeinture) return;
        foreach (var (k, b) in _outils) { b.SetPressedNoSignal(k == (Pipette ? "pipette" : OutilChoisi.ToString().ToLowerInvariant())); b.QueueRedraw(); }
        bool brosse = OutilChoisi is Outil.Pinceau or Outil.Gomme, motif = OutilChoisi == Outil.Motif; _blocBrosse.Visible = brosse; _blocCible.Visible = !brosse; _blocMotifs.Visible = motif; _blocBordEtc.Visible = OutilChoisi != Outil.Gomme;
        if (_effet == Effet.Cicatrice && OutilChoisi != Outil.Pinceau) _effet = Effet.Mat;
        var choisie = CoucheChoisie; var f = (choisie?.Outil ?? OutilChoisi) == Outil.Motif ? Motifs.De(choisie?.Motif ?? _motif) : null; foreach (var (m, b) in _tuiles) b.SetPressedNoSignal(motif && m == (choisie?.Motif ?? _motif) && (choisie != null || _unePiece));
        bool seconde = f?.Teinte2 != null, active = seconde && (_deux || !f.Facultative); if (!seconde) _secondeActive = false; _nomTeinte1.Text = f?.Teinte1 ?? "Teinte"; _nomTeinte2.Text = f?.Teinte2 ?? "";
        _pastille2.GetParent<Control>().Visible = seconde; _pastille2.Modulate = active ? Colors.White : new Color(1, 1, 1, 0.25f); _secondeOption.Visible = seconde && f.Facultative; _secondeOption.SetPressedNoSignal(_deux); _secondeOption.Dessin = _deux ? "oeil" : "ferme"; _secondeOption.QueueRedraw();
        Peins(_pastille1, _c1, !_secondeActive); Peins(_pastille2, _c2, _secondeActive); _choix.Teinte = _secondeActive ? _c2 : _c1;
        _reglageBox.Visible = choisie != null; if (choisie != null) _titreReglage.Text = NomCouche(choisie, 1);
        foreach (var r in _rafraichit) r(); RefreshCouches();
    }
}
