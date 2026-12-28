# Sculpter un animal définitif

But : un modèle qui soutient la comparaison avec son artwork (images 09 à 11 et 18), dans le jeu, assemblé.
Esthétique naturaliste, pas l'absurde de Spore. Exemple complet : `tools/blender/loup.py`.

## 1. La boucle de jugement (obligatoire)

Un modèle n'est livré que lorsqu'il soutient la comparaison côte à côte. Le loup a demandé une douzaine de tours.

1. **Générer** : `blender -t 1 -b --python tools/blender/generate_all.py -- loup --no-render`, puis `cd game && godot --headless --import`
2. **Rendre et mettre côte à côte** : `python3 tools/planche_modele.py loup --out=/dossier`
   (jeu, même pose, même angle, même lumière que l'artwork). `--blender` saute l'export et l'import, mais rend plus lentement (1 min 30).
3. **Critiquer par écrit**, dans cet ordre, sans rien excuser :
   silhouette (la superposition dédouble les contours), tête, attaches (cou, épaule, hanche, queue), pelage, pattes, teintes.
4. **Corriger** les deux ou trois plus gros écarts, reprendre en 1. Si deux tours ne changent rien, changer de méthode.

Avant de juger, régler l'animal dans `ANIMAUX` (`tools/planche_modele.py`) :

- `corps`, `tete` : cadres dans l'artwork, en pixels. Ceux des 11 autres animaux sont posés à l'œil, à vérifier.
- `trois`, `tete_cam` : azimut, élévation, y, z, hauteur cadrée. Les artworks sont vus presque à l'horizontale (2°), de loin.
- `pose` : avance de chaque pied. `regard` : tête tournée. Sans elles, on corrige des défauts qui n'existent pas.

Pièges : un rendu Blender flatteur ne prouve rien, la soudure du jeu change les jonctions. Mesurer les teintes
sur les deux images plutôt que les estimer : sur le loup, l'œil se trompait de 20 à 30 %.

## 2. Relever l'artwork

Agrandir l'image, noter en mètres garrot, croupe, truffe, œil, commissure, jarret, bout de queue.
Tout l'animal se décrit dans **un seul repère** : x gauche, y avant, z haut, sol z = 0. Les points d'articulation
en tête de fichier servent à la fois de pivots et d'ancres ; `Animal.piece` retranche l'origine de chaque pièce.

## 3. Fabriquer une pièce (`atelier.py`)

| Étape | Outil | À savoir |
| --- | --- | --- |
| Anatomie | `Volume` : `ell`, `chain`, `plane`, `cut_ell`, `cut_chain`, `tranche` | `k` = largeur du fondu (m). Des masses larges qui se recouvrent ; trop de petites font des saucisses. |
| Facettes | `fini(vol, tris, voxel, couleur, limites)` | `tris` compte la moitié x ≥ 0 si symétrique. `doux` haut = grands plans calmes, `regul` haut = triangles réguliers. |
| Couleurs | `couleur(p, n)` ; `limites` = fonctions signées | Chaque limite devient une arête nette. Petite tache : `(fn, colle, fin)`, coûteux. |
| Creux minces | `cage(sections)` | Oreilles, paupières, membranes d'aile. |
| Relief semé | `meches(vol, Pelage(...), nuage(vol), graine, sur=ensemble())` | Voir § 4. |
| Relief posé à la main | `touffe(vol, [(racine, pointe, largeur, couleur)])` | Favoris, barbe, toupet : ce qui fait le caractère. |
| Dur | `griffe`, `lisere`, `teinter` | Griffes, dents, cornes, tour d'œil. |
| Rapporté | `pose(maille)` | Truffe : posée sur la chair sans être soudée. |

Deux pièces qui se recouvrent (croupe et cuisse, tronc et cou) doivent prendre leur couleur dans **la même fonction
de la position**, sinon la soudure donne un damier.

## 4. Pelage, plumes, écailles

`Pelage(ou, sens, long, large, couleur, leve, epais, pas, forme, droit…)`

- `droit=True` : lames tendues, étagées comme des tuiles, dont la pointe casse la silhouette. Cou, poitrail, queue, crinière.
  Sans lui, la mèche épouse la peau : poil couché, écailles.
- `sur=ensemble()` : volume de l'animal monté. Sans lui, les mèches du cou finissent enterrées sous le poitrail.
- `forme` : `meche`, `meche_courte`, `plume`, `ecaille`. Seules les deux premières ont été éprouvées, sur le loup.
- Lisibilité : racine sombre, pointe claire, deux pans de tons différents (`deux_tons`). Peu de grandes mèches (9 cm
  de large sur le loup) valent mieux que beaucoup de petites.
- `ou` renvoie une densité : zéro là où l'artwork montre des plans nus (flanc, cuisse, pattes).

Pistes, non essayées : lion, `Pelage` droit très long en trois tons ; aigle, `plume` par rangs, rémiges à la main ;
bison, deux règles (bosse, dos).

### Cuir, écailles, plaques (varan, dragon, rhinocéros, crocodile)

- `filets(m)` : le jeu trace un trait clair sur les arêtes, sombre dans les plis. Pour l'écaille ; sur du cuir lisse
  il fait « porcelaine fêlée » (le rhinocéros s'en passe).
- `mosaique` + `nervures(groupes=…)` : petites écailles peintes, cernées. `pan` : écus dessinés point par point ;
  `dragon.ecailles` les range en quinconce sur un membre, `dragon.plastron` fait les bandes du ventre, `epine` les crêtes.
- `coque` : grande plaque en surplomb, posée sur la jonction d'un membre (épaulière du rhinocéros). Un relief taillé
  dans la `Robe` à cet endroit est lissé par la soudure du jeu. `rhinoceros.ride` : pli de peau posé.
- `cuirasse` : vraies plaques rangées en anneaux autour d'un axe (crocodile). La peau dessous est sombre et en retrait,
  elle fait le joint. Alpha 0,95 partout : chaque coin de plaque suit la peau au lieu de bouger d'un bloc. Près des
  membres, exclure les plaques avec `coins` ; un volume de patte n'existe que côté x > 0, tester avec `abs(x)`.
- Bout fin (queue) : baisser l'épaisseur de fusion du dernier tronçon, sinon la peau s'ouvre et laisse des lames vides.
- Une queue modelée enroulée se déroule d'elle-même en marche. Une langue se pose sur la tête, pas sur la mâchoire.
- Ailes : nœuds `Aile_L` et `Aile_R` dans la pièce de dos ; ils battent seuls.
- Os d'un membre de longueurs voisines (cuisse ≥ 60 % de la jambe) : sinon la patte ne se replie pas et le pied s'enfonce.
- Caler les cotes : projeter les points relevés sur l'image avec la caméra de la planche fait gagner trois tours.

## 5. Contraintes du jeu

- Matières : `Robe` (chair, soudée), `Poil` (relief, jamais soudé), `Dur`. Pas de `Peau` sur un modèle définitif.
- Budgets : `BUDGET_DEFINITIF` dans `verify_glb.py`, 17 000 triangles pour l'animal entier (loup : 12 872).
- Nœuds et ancres : spec § 3.2. Membre en `Upper`, `Lower`, `Foot` ; queue en `Seg1` à `Seg3` ; mâchoire `Jaw`.
- Gueule fermée au repos : lèvre du crâne et lèvre de la mâchoire suivent la même courbe (`_levre`).
  Le jeu protège du congé du cou tout ce qui est devant la charnière.
- Les dents dépassent quand la gueule s'ouvre, pas quand elle est fermée.

### Cornes, bois, sabots, oreilles (ajouts du cerf, du bouquetin et du bison)

- Une corne est une pièce à part (type `cornes`, fiche de catégorie « corne », slot « oreilles »). On la dessine en place sur
  l'animal, puis `Animal.cornes(...)` la ramène à son origine et affiche `siege=(…)` : le recopier dans `gen_fiches.py` à chaque
  export qui le change. L'animal pur reçoit ses cornes en plus de ses oreilles.
- Relevé en volume : la corne proche et la corne lointaine donnent deux vues du même point. À azimut -50°, le décalage à l'écran
  vaut 0,77 × (vers l'avant) + 0,64 × (vers la gauche) : la différence donne l'écart latéral, la moyenne donne l'avancée.
- `boudin` (corne, bois), `sabot`, `feuille` (oreille), `oeil_amande` (`fente=True` : pupille de chèvre), forme `"lame"`
  (longues mèches à racine effilée : fraise, cape, barbe).
- Naseau : le peindre avec `coupe` sur la truffe. Creusé, il se lit comme un trou ou un croc.
- Ventre, bande du flanc : couleurs du tronc seul. Reprises par les cuisses, elles font des éclats sur les pattes.
  Pour une limite nette sur de grandes facettes, donner un `fin` (0,03 à 0,05 m).
- Garder un pli à la patte et une longueur suffisante : trop droite, le pied s'enfonce dans les bosses au banc.
  Dans la planche, une `pose` trop écartée fait s'accroupir tout le corps.
- Le haut de l'épaule (`Upper`) ne doit pas monter jusqu'à la ligne du dos : il la perce au galop.

## 6. Enregistrer l'animal

1. `tools/blender/<animal>.py` avec `pieces()` et `animal(seulement)`.
2. `ANIMALS` de `generate_all.py` ; `ANIMALS` et `DEFINITIFS` de `verify_glb.py`.
3. `gen_fiches.py` : statistiques (`P`), noms, libellé. Puis `python3 tools/gen_fiches.py`.
4. `Exemples.Noms` (C#), et `Ui.Animal` si le nom porte un accent. Ne pas toucher à la liste d'`Exemples.Hasard`.
5. Le bouton « créature entière » apparaît seul : il suffit d'un corps au registre.

## 7. Vérifier avant de livrer

```
python3 tools/blender/verify_glb.py
godot --headless --path game -- --validate-parts
godot --headless --fixed-fps 60 --path game res://scenes/Banc.tscn -- --suite     # sans --fixed-fps, les mesures sont fausses
godot --headless --fixed-fps 30 --path game res://scenes/E2E.tscn
```

Regarder aussi : `Film.tscn -- --creature=loup --action=course|attaque`, `Builder.tscn -- --vitrine=/dossier --creature=loup`,
et au moins un mélange avec un ancien animal (`poney_loup`, `loup_garou`).
