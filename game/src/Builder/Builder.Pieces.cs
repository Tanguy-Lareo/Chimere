using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;
using Chimere.Creatures;

namespace Chimere.BuilderUi;

/// <summary>
/// Onglet « Pièces ». En haut, ce que l'on choisit : la bête entière ou un emplacement. Dessous, une seule grille de
/// vignettes qui prend toute la place, filtrée par une recherche, par milieu et par sorte de pièce.
/// </summary>
public partial class Builder
{
    const float VignetteL = 92f, VignetteH = 78f, Legende = 19f;
    const int MaxResultats = 60;
    const string Corne = "corne", Oreille = "oreille";

    Button _beteEntiere, _cornes; LineEdit _cherche; HBoxContainer _filtres; HFlowContainer _sortes; ScrollContainer _defile;
    readonly Dictionary<Milieu, Button> _milieux = new();
    Milieu _milieu; string _sorte, _slotVu, _listeVue;

    bool ChoixBete => L == null || Naissance;

    void BuildLeft()
    {
        var box = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 7);
        BuildOnglets(box);
        _dotFull ??= Pastille(Ui.Turquoise, true); _dotEmpty ??= Pastille(Ui.OsTerne, false); _dotMissing ??= Pastille(Ui.Rouge.Lightened(0.15f), false);

        var cases = new GridContainer { Columns = 3 }; box.AddChild(cases);
        cases.AddThemeConstantOverride("h_separation", 4); cases.AddThemeConstantOverride("v_separation", 4);
        Button Case(string nom, Action clic)
        {
            var b = Ui.Bouton_(nom, 12); Serre(b, 3, 4); b.ToggleMode = true; b.Alignment = HorizontalAlignment.Left; b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.AddThemeConstantOverride("h_separation", 2); b.Icon = _dotEmpty; b.Pressed += clic; cases.AddChild(b); return b;
        }
        _beteEntiere = Case(L == null ? "Bête entière" : "Origine", () => SelectSlot(null)); _beteEntiere.Icon = null; _beteEntiere.Alignment = HorizontalAlignment.Center;
        if (!ChoixBete) _beteEntiere.Text = "Tout";
        foreach (var slot in new[] { Slots.Corps, Slots.Cou, Slots.Tete, Slots.Bouche, Slots.Yeux, Slots.Oreilles, Corne, Slots.Accessoires, Slots.Avant, Slots.PiedAvant, Slots.Dos, Slots.Arriere, Slots.PiedArriere, Slots.Queue, Slots.Milieu, Slots.PiedMilieu })
        {
            string s = slot;
            if (s == Corne) { _cornes = Case("Cornes", ChoisitCornes); continue; }
            _slotButtons[s] = Case(ShortLabel(s), () =>
            {
                if (s == Slots.Oreilles) { bool deja = Slots.Base(Selected) == s && _sorte != Corne; SelectSlot(deja ? null : Oreilles(Oreille) ?? s); if (!deja) { _sorte = Oreille; RefreshLeft(); } }
                else if (Slots.IsDetail(s)) SelectSlot(Slots.Base(Selected) == s ? null : Blueprint.DetailKeys(s).FirstOrDefault() ?? s);
                else SelectSlot(Selected == s ? null : s);
            });
        }

        box.AddChild(new HSeparator());
        var head = Rangee(); var titles = Colonne(1);
        _slotTitle = Ui.Texte("", 16, Ui.TurquoiseVif); _slotTitle.ClipText = true;
        _slotCurrent = Ui.Texte("", 13, Ui.OsTerne); _slotCurrent.ClipText = true;
        titles.AddChild(_slotTitle); titles.AddChild(_slotCurrent); head.AddChild(titles);
        Button Action(string nom, string aide, Action clic) { var b = Ui.Bouton_(nom, 13); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; b.TooltipText = aide; b.Pressed += clic; head.AddChild(b); return b; }
        _duplicate = Action("Dupliquer", "Pose une copie à côté (Ctrl+D)", DuplicateDetail);
        _removeButton = Action("Retirer", "Retirer la pièce de cet emplacement (Suppr)", () => RemovePart(Selected));
        _hasard = Action("Au hasard", "Chimère tirée au sort", () => RandomChimera());
        box.AddChild(head);
        _groundedBox = new CheckBox { Text = "Posé au sol (marche avec)", Visible = false };
        _groundedBox.AddThemeFontSizeOverride("font_size", 13);
        _groundedBox.TooltipText = "Coché : ce membre touche le sol et sert à marcher. Décoché : il est porté, comme un bras.";
        _groundedBox.Toggled += on => SetGrounded(Selected, on);
        box.AddChild(_groundedBox);
        BuildPosePanel(box);

        // Recherche et milieux
        _filtres = Rangee(4); box.AddChild(_filtres);
        _cherche = new LineEdit { PlaceholderText = "Chercher…", ClearButtonEnabled = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = "Un animal, une pièce, une capacité : « loup », « corne », « nage »… (Ctrl+F)" };
        _cherche.AddThemeFontSizeOverride("font_size", 13); _cherche.TextChanged += _ => RefreshPieces(); _cherche.TextSubmitted += _ => _cherche.ReleaseFocus(); _filtres.AddChild(_cherche);
        foreach (var (m, nom) in new[] { (Milieu.Terre, "Terre"), (Milieu.Air, "Air"), (Milieu.Mer, "Mer") })
        {
            var b = Ui.Bouton_(nom, 12); Serre(b, 7, 4); b.ToggleMode = true; b.TooltipText = $"Seulement les bêtes de ce milieu : {nom.ToLowerInvariant()}"; _filtres.AddChild(b); _milieux[m] = b;
            b.Pressed += () => { _milieu = _milieu == m ? Milieu.Aucun : m; RefreshPieces(); };
        }
        _sortes = new HFlowContainer(); _sortes.AddThemeConstantOverride("h_separation", 4); _sortes.AddThemeConstantOverride("v_separation", 4); box.AddChild(_sortes);

        _defile = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _piecesBox = Colonne(8); _defile.AddChild(_piecesBox); box.AddChild(_defile); _thumbs.Fenetre = _defile;
    }
    Button _hasard;

    // ------------------------------------------------------------------ cornes : une sorte de l'emplacement « oreilles »
    /// <summary>Première corne, ou première oreille, posée sur la créature.</summary>
    string Oreilles(string sorte) => Blueprint.DetailKeys(Slots.Oreilles).FirstOrDefault(k => (Blueprint.Def(k)?.Category == Corne) == (sorte == Corne));

    public void ChoisitCornes()
    {
        if (Slots.Base(Selected) == Slots.Oreilles && _sorte == Corne) { SelectSlot(null); return; }
        SelectSlot(Oreilles(Corne) ?? Blueprint.FreeKey(Slots.Oreilles)); _sorte = Corne; RefreshLeft();
    }

    /// <summary>L'emplacement choisi a changé : les sortes de l'ancien ne valent plus rien pour le nouveau.</summary>
    void SuitSorte()
    {
        if (Selected == _slotVu) return;
        if (Slots.Base(Selected) != Slots.Base(_slotVu)) _sorte = null;
        _slotVu = Selected;
        if (Slots.Base(Selected) == Slots.Oreilles && (_sorte == null || Blueprint.Def(Selected) != null)) _sorte = Blueprint.Def(Selected)?.Category == Corne ? Corne : Oreille;
    }

    string NomSlot(string slot) => Slots.Base(slot) == Slots.Oreilles ? _sorte == Corne ? "Cornes" : "Oreilles" : slot == Slots.Dos ? "Dos et ailes" : Slots.IsLeg(slot) || Slots.IsFoot(slot) ? ShortLabel(slot) : Slots.Label(slot);

    // ------------------------------------------------------------------ rafraîchir
    void RefreshLeft()
    {
        SuitSorte();
        foreach (var (slot, b) in _slotButtons)
        {
            if (slot == Slots.Oreilles) { Compte(b, "Oreilles", Blueprint.DetailKeys(slot).Count(k => Blueprint.Def(k)?.Category != Corne), Slots.Base(Selected) == slot && _sorte != Corne); continue; }
            if (Slots.IsDetail(slot)) { Compte(b, ShortLabel(slot), Blueprint.DetailKeys(slot).Count(), Slots.Base(Selected) == slot); continue; }
            var def = Blueprint.Def(slot); bool required = Array.IndexOf(Slots.Required, slot) >= 0, sansPied = SansExtremite(slot);
            b.Icon = def != null && !sansPied ? _dotFull : required ? _dotMissing : _dotEmpty; b.Disabled = sansPied;
            b.SetPressedNoSignal(slot == Selected);
            if (slot is Slots.Milieu or Slots.PiedMilieu) b.Visible = PartRegistry.OuvreMilieu(Blueprint.Def(Slots.Corps));   // ni oiseaux, ni nageurs
            b.TooltipText = sansPied ? "Une nageoire n'a ni pied ni main" : Slots.Label(slot) + " : " + (def != null ? $"{def.DisplayName} ({Pct(Blueprint.ScaleOf(slot))})" : required ? "manquant (obligatoire)" : "libre");
        }
        Compte(_cornes, "Cornes", Blueprint.DetailKeys(Slots.Oreilles).Count(k => Blueprint.Def(k)?.Category == Corne), Slots.Base(Selected) == Slots.Oreilles && _sorte == Corne);
        _beteEntiere.SetPressedNoSignal(Selected == null);
        _hasard.Visible = Selected == null && L == null;

        if (Selected == null)
        {
            _slotTitle.Text = ChoixBete ? L == null ? "Bête entière" : "Origine de la lignée" : "Toutes les pièces";
            _slotCurrent.Text = ChoixBete ? L == null ? "Repartir d'un animal" : "Choisis d'où tu viens" : "Cherche, ou clique une partie";
            _removeButton.Visible = _groundedBox.Visible = false;
        }
        else
        {
            var def = Blueprint.Def(Selected);
            _slotTitle.Text = NomSlot(Selected);
            _slotCurrent.Text = def != null ? def.DisplayName : Slots.IsDetail(Selected) ? "Rien de posé" : "Libre";
            _removeButton.Visible = Selected != Slots.Corps && def != null; _removeButton.Disabled = !CanRemove(Selected);
            string legSlot = Slots.IsFoot(Selected) ? Slots.LegOf(Selected) : Selected;
            bool limb = Slots.IsLeg(legSlot) && Blueprint.Def(legSlot) is { Nageoire: false };
            _groundedBox.Visible = limb;
            if (limb) _groundedBox.SetPressedNoSignal(Blueprint.Parts[legSlot].Grounded);
        }
        _slotCurrent.TooltipText = _slotCurrent.Text;
        RefreshPose();
        RefreshPieces();
    }

    static void Compte(Button b, string nom, int n, bool choisi)
    {
        b.Text = n > 1 ? $"{nom} {n}" : nom; b.Icon = n > 0 ? _dotFull : _dotEmpty; b.SetPressedNoSignal(choisi);
        b.TooltipText = n == 0 ? "Aucun posé" : $"{n} posé{(n > 1 ? "s" : "")} : clique-les sur la créature pour les déplacer";
    }

    bool SansExtremite(string slot) => Slots.IsFoot(slot) && Blueprint.Def(Slots.LegOf(slot)) is { Nageoire: true };

    /// <summary>L'animal dont viennent toutes les pièces, s'il n'y en a qu'un.</summary>
    string AnimalPur() => Blueprint.Parts.Values.Select(e => PartRegistry.Get(e.Id)?.Animal).Distinct().ToList() is { Count: 1 } a ? a[0] : null;

    void RefreshPieces()
    {
        string cherche = _cherche.Text.Trim();
        string sig = $"{Selected}|{(Selected != null && Blueprint.Parts.TryGetValue(Selected, out var e) ? e.Id : AnimalPur())}|{_sorte}|{_milieu}|{cherche}|{PartRegistry.All.Count}|{(L != null ? L.Reste(Blueprint) + L.F.Origine : "")}";
        if (sig == _piecesSignature) return;
        _piecesSignature = sig;
        foreach (var (m, b) in _milieux) b.SetPressedNoSignal(m == _milieu);
        foreach (var child in _piecesBox.GetChildren()) { _piecesBox.RemoveChild(child); child.QueueFree(); }
        var mots = Catalogue.Mots(cherche);
        if (Selected == null && ChoixBete) (_slotTitle.Text, _slotCurrent.Text) = mots.Length > 0 ? ("Recherche", "Bêtes et pièces de toutes sortes") : L == null ? ("Bête entière", "Repartir d'un animal") : ("Origine de la lignée", "Choisis d'où tu viens");
        if (PartRegistry.All.Count == 0) { _piecesBox.AddChild(Wrapped("Aucune pièce valide dans res://parts. Vérifie les fiches (.tres) et les modèles (.glb).", Ui.Rouge.Lightened(0.2f))); return; }
        if (Selected == null) Betes(mots); else Pieces(mots);

        // Une autre liste s'ouvre sur la pièce portée ; la même garde sa place.
        string liste = $"{Slots.Base(Selected)}|{_sorte}|{_milieu}|{cherche}"; if (liste == _listeVue) return;
        _listeVue = liste; _defile.ScrollVertical = 0; Callable.From(MontreActuelle).CallDeferred();
    }

    void MontreActuelle() { if (IsInstanceValid(_defile) && Selected != null && Blueprint.Parts.TryGetValue(Selected, out var e) && FindTile(e.Id) is { } t) _defile.EnsureControlVisible(t); }

    /// <summary>Bêtes entières ; avec une recherche, toutes les pièces trouvées, rangées par emplacement.</summary>
    void Betes(string[] mots)
    {
        _sortes.Visible = false; int n = 0;
        if (ChoixBete)
        {
            string pur = AnimalPur();
            var betes = PartRegistry.Animals.Where(a => (L == null || Lignee.Fonde(a)) && Catalogue.Vit(a, _milieu) && Catalogue.Trouve(Catalogue.Mots(Ui.Animal(a)), mots)).OrderBy(a => Ui.Animal(a), StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("fr-FR"), true)).ToList();
            if (betes.Count > 0 && mots.Length > 0) _piecesBox.AddChild(Ui.Intertitre("Bêtes entières"));
            if (betes.Count > 0) { var g = Grille(); foreach (var a in betes) g.AddChild(VignetteBete(a, a == pur)); n += betes.Count; }
            if (mots.Length == 0) { if (n == 0) Rien(); return; }
        }
        else if (mots.Length == 0) { _piecesBox.AddChild(Wrapped("Clique une partie de la créature, choisis un emplacement ci-dessus ou cherche une pièce par son nom.", Ui.OsTerne)); return; }

        int reste = MaxResultats; bool coupe = false;
        foreach (var g in PartRegistry.All.Where(d => L?.Soupconne(d) != false && Catalogue.Vit(d.Animal, _milieu) && Catalogue.Trouve(d, mots, Ui.Capacite)).GroupBy(d => d.Category == Corne ? "Cornes" : Slots.Natural(d.Type) == Slots.Oreilles ? "Oreilles" : Slots.Label(Slots.Natural(d.Type))))
        {
            if (reste <= 0) { coupe = true; break; }
            var l = Tri(g).ToList(); coupe |= l.Count > reste; _piecesBox.AddChild(Ui.Intertitre(g.Key)); var grille = Grille();
            foreach (var d in l.Take(reste)) { grille.AddChild(MakeTile(d, Blueprint.Parts.Values.Any(p => p.Id == d.Id))); n++; }
            reste -= l.Count;
        }
        if (coupe) _piecesBox.AddChild(Wrapped("Il y en a d'autres : précise ta recherche.", Ui.OsTerne, 13));
        if (n == 0) Rien();
    }

    /// <summary>Pièces d'un emplacement : celles qui en sont d'abord, puis celles qui s'y prêtent.</summary>
    void Pieces(string[] mots)
    {
        string slot = Slots.Base(Selected), actuelle = Blueprint.Parts.TryGetValue(Selected, out var cur) ? cur.Id : null;
        var ici = PartRegistry.ForSlot(slot).Where(d => L?.Soupconne(d) != false).ToList();
        var sortes = ici.Select(Catalogue.Sorte).Where(s => s != "").Distinct().OrderBy(s => s switch { "jambe" or "pied" or "aile" => 0, "bras" or "main" => 1, _ => 2 }).ToList();
        foreach (var c in _sortes.GetChildren()) { _sortes.RemoveChild(c); c.QueueFree(); }
        _sortes.Visible = slot != Slots.Oreilles && sortes.Count > 1;
        if (_sortes.Visible) foreach (var s in sortes)
        {
            var b = Ui.Bouton_(Catalogue.Pluriel(s), 12); Serre(b, 7, 3); b.ToggleMode = true; b.SetPressedNoSignal(_sorte == s); b.Pressed += () => { _sorte = _sorte == s ? null : s; RefreshPieces(); }; _sortes.AddChild(b);
        }
        var liste = ici.Where(d => (_sorte == null || Catalogue.Sorte(d) == _sorte) && Catalogue.Vit(d.Animal, _milieu) && Catalogue.Trouve(d, mots, Ui.Capacite)).ToList();
        if (liste.Count == 0) { Rien(); return; }
        var groupes = liste.GroupBy(d => Slots.Natural(d.Type)).OrderBy(g => g.Key == slot ? 0 : 1).ToList();
        foreach (var g in groupes)
        {
            if (groupes.Count > 1) _piecesBox.AddChild(Ui.Intertitre(g.Key != slot && slot == Slots.Cou ? "Têtes, sans cou" : NomSlot(g.Key)));
            var grille = Grille(); foreach (var d in Tri(g)) grille.AddChild(MakeTile(d, d.Id == actuelle));
        }
    }

    static IEnumerable<PartDef> Tri(IEnumerable<PartDef> l) => l.OrderBy(d => d.Animal == "" ? 1 : 0).ThenBy(d => d.Animal == "" ? d.DisplayName : Ui.Animal(d.Animal)).ThenBy(d => d.Type);

    void Rien()
    {
        _piecesBox.AddChild(Wrapped(_cherche.Text.Trim() == "" ? "Rien de tel dans ce milieu." : $"Rien ici pour « {_cherche.Text.Trim()} ».", Ui.OsTerne));
        var b = Ui.Bouton_(Selected != null && _cherche.Text.Trim() != "" ? "Chercher partout" : "Tout montrer", 13); b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; _piecesBox.AddChild(b);
        b.Pressed += () => { bool partout = Selected != null && _cherche.Text.Trim() != ""; _milieu = Milieu.Aucun; if (partout) SelectSlot(null); else { _cherche.Text = ""; _sorte = Slots.Base(Selected) == Slots.Oreilles ? _sorte : null; RefreshPieces(); } };
    }

    /// <summary>Filtre la liste : recherche et milieu (essais, raccourci clavier).</summary>
    public void Filtre(string texte, Milieu milieu = Milieu.Aucun) { _cherche.Text = texte ?? ""; _milieu = milieu; RefreshPieces(); }

    // ------------------------------------------------------------------ vignettes
    GridContainer Grille()
    {
        var g = new GridContainer { Columns = 3 }; g.AddThemeConstantOverride("h_separation", 5); g.AddThemeConstantOverride("v_separation", 5); _piecesBox.AddChild(g); return g;
    }

    /// <summary>Place à l'écran de la vignette d'une pièce, si elle est dans la liste ouverte.</summary>
    public Rect2? TileRect(string id) => FindTile(id)?.GetGlobalRect();

    /// <summary>Fait défiler la liste jusqu'à la vignette d'une pièce, en levant au besoin les filtres qui la cachent.</summary>
    public void ShowTile(string id)
    {
        if (FindTile(id) == null && PartRegistry.Get(id) is { } d) { _cherche.Text = ""; _milieu = Milieu.Aucun; _sorte = Slots.Base(Selected) == Slots.Oreilles ? d.Category : null; RefreshLeft(); }
        if (FindTile(id) is { } t) Callable.From(() => { if (IsInstanceValid(t)) _defile.EnsureControlVisible(t); }).CallDeferred();
    }

    Tile FindTile(string id) => _piecesBox.FindChildren("*", "Button", true, false).OfType<Tile>().FirstOrDefault(t => t.Id == id);

    /// <summary>Vignette : un clic ajoute ou clipse la pièce, un glisser la pose sous la souris. Une bête entière ne se glisse pas.</summary>
    partial class Tile : Button
    {
        public string Id, Nom;
        public bool Bete;
        public TextureRect Picture;

        public override Variant _GetDragData(Vector2 at)
        {
            if (Bete) return default;
            // L'image n'est pas encore prête : la pièce se glisse quand même, son nom sous la souris.
            if (Picture?.Texture == null)
            {
                var nom = Ui.Texte(Nom, 14, Ui.Os); nom.Position = new Vector2(14, 14); var seul = new Control(); seul.AddChild(nom); SetDragPreview(seul); return Id;
            }
            var ghost = new TextureRect
            {
                Texture = Picture.Texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = new Vector2(72, 72), Position = new Vector2(12, 12), Modulate = new Color(1, 1, 1, 0.75f), MouseFilter = MouseFilterEnum.Ignore,
            };
            var holder = new Control(); holder.AddChild(ghost);
            SetDragPreview(holder);
            return Id;
        }
    }

    static StyleBoxFlat _tileNormal, _tileHover, _tileCurrent;

    Tile Vignette(string id, string nom, string aide, bool actuelle, Action clic)
    {
        _tileNormal ??= Ui.Plat(new Color(0.035f, 0.038f, 0.042f, 0.9f), Ui.BordDoux, 3, 3);
        _tileHover ??= Ui.Plat(new Color(0.07f, 0.08f, 0.085f, 0.95f), Ui.OsTerne, 3, 3);
        _tileCurrent ??= Ui.Plat(new Color(0.06f, 0.11f, 0.11f, 0.95f), Ui.TurquoiseVif, 3, 3, 2);
        var b = new Tile { Id = id, Nom = nom, CustomMinimumSize = new Vector2(VignetteL, VignetteH + Legende), FocusMode = Control.FocusModeEnum.None, TooltipText = aide, ClipContents = true };
        b.AddThemeStyleboxOverride("normal", actuelle ? _tileCurrent : _tileNormal);
        b.AddThemeStyleboxOverride("hover", actuelle ? _tileCurrent : _tileHover);
        b.AddThemeStyleboxOverride("pressed", _tileCurrent);
        b.Pressed += clic;
        var tex = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
        tex.SetAnchorsPreset(Control.LayoutPreset.FullRect); tex.OffsetLeft = tex.OffsetTop = 3; tex.OffsetRight = -3; tex.OffsetBottom = -Legende; b.AddChild(tex); b.Picture = tex;
        var l = Ui.Texte(nom, 12, actuelle ? Ui.TurquoiseVif : Ui.Os.Darkened(0.12f)); l.HorizontalAlignment = HorizontalAlignment.Center; l.MouseFilter = Control.MouseFilterEnum.Ignore; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        l.SetAnchorsPreset(Control.LayoutPreset.BottomWide); l.OffsetTop = -Legende - 1; l.OffsetBottom = -2; l.OffsetLeft = 3; l.OffsetRight = -3; b.AddChild(l);
        return b;
    }

    Control MakeTile(PartDef def, bool actuelle)
    {
        string id = def.Id, nom = def.Animal != "" ? Ui.Animal(def.Animal) : Ui.Majuscule(def.DisplayName.Replace("Corne de ", "").Replace("Corne ", ""));
        var b = Vignette(id, nom, PartTooltip(def), actuelle, () => Clipse(id));
        if (def.Model != null) _thumbs.Request(def, b.Picture, t => { if (IsInstanceValid(b)) b.Picture.Texture = t; });
        else { var rien = Ui.Texte("Aucune", 13, Ui.OsTerne); rien.MouseFilter = Control.MouseFilterEnum.Ignore; rien.HorizontalAlignment = HorizontalAlignment.Center; rien.VerticalAlignment = VerticalAlignment.Center; rien.SetAnchorsPreset(Control.LayoutPreset.FullRect); rien.OffsetBottom = -Legende; b.AddChild(rien); }
        Etiquette(b, def, actuelle);
        return b;
    }

    Control VignetteBete(string animal, bool actuelle)
    {
        var m = Catalogue.MilieuDe(animal); string ou = string.Join(", ", new[] { (Milieu.Terre, "terre"), (Milieu.Air, "air"), (Milieu.Mer, "mer") }.Where(x => (m & x.Item1) != 0).Select(x => x.Item2));
        var b = Vignette("bete:" + animal, Ui.Animal(animal), $"{Ui.Animal(animal)}\nMilieu : {ou}\nClique pour en repartir (Ctrl+Z pour revenir)", actuelle, () => LoadPure(animal)); b.Bete = true;
        _thumbs.Request(animal, b.Picture, t => { if (IsInstanceValid(b)) b.Picture.Texture = t; });
        return b;
    }

    /// <summary>Clic sur une vignette. Depuis une recherche générale, la pièce va à son emplacement naturel et la liste reste ouverte.</summary>
    void Clipse(string id)
    {
        var def = PartRegistry.Get(id); if (def == null) return;
        if (Slots.IsDetail(Slots.Natural(def.Type))) { AddDetail(id); return; }
        PlacePart(Selected != null && def.Accepts(Selected) ? Selected : Slots.Natural(def.Type), id);
    }
}
