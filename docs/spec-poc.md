# Spec POC : Chimère

Dérivée de [`pre-spec.md`](pre-spec.md), qui fait foi pour le périmètre. Ce document fixe
les décisions nécessaires pour coder : architecture, formats, gabarits, formules, critères
de recette.

## 1. Objectif

Prouver qu'assembler une chimère crédible puis la jouer est amusant. Le POC est réussi si :

1. on peut monter n'importe quelle pièce des quatre animaux sur n'importe quel corps ;
2. toute chimère valide marche de façon crédible (marche procédurale, pas d'animation à la main) ;
3. deux chimères différentes se jouent différemment sur l'île (zones accessibles, nourriture, vitesse).

**Dans le POC :** builder, une île, quatre animaux (poney, crocodile, dromadaire, chimpanzé), faim / soif / endurance.
**Ajouté à la demande :** attaquer une proie (§7.2).
**Hors POC :** combat contre des ennemis, IA ennemie, évolution, multijoueur, déblocage de pièces, son (sauf ambiance minimale éventuelle).

### Décisions sur les questions ouvertes

| Question | Décision POC | Raison |
| --- | --- | --- |
| Prédateur ? | Non. | Combat et IA ennemie sont hors périmètre. La tension vient des jauges, du relief et de l'ambiance. À rouvrir après recette. |
| Plage d'échelle | Très large, par type de pièce (tableau `SCALE` de `tools/gen_fiches.py`) : tête 40 à 300 %, pattes et corps 50 à 200 %, queue et dos 40 à 250 %, détails 30 à 350 %. | Demande du 28 décembre 2026 : gonfler ou réduire chaque pièce à la molette, jusqu'au délire, pourvu que la marche suive. |
| Modèles 3D | Générés par scripts Blender (`tools/blender/`), low poly facetté. | Pas d'accès Meshy/Tripo depuis l'agent ; les scripts sont reproductibles et respectent les gabarits. Un `.glb` externe peut remplacer n'importe quelle pièce sans toucher au code. |

## 2. Technique

- Godot **4.5.1 .NET**, C# (.NET 8), rendu Forward+.
- Projet Godot dans `game/`. Outils hors moteur dans `tools/`.
- Aucune pièce n'est connue du code : le registre scanne `game/parts/**/*.tres`.

```
game/
  project.godot, Chimere.csproj
  parts/<animal>/<id>.glb + <id>.tres      contenu (40 pièces)
  src/Core/        données : PartDef, registre, validateur, blueprint, stats
  src/Creature/    assemblage, peau, marche procédurale
  src/Builder/     scène et interface du builder
  src/World/       île, zones, ressources, jauges, joueur, HUD
  src/Dev/         scènes de test et captures automatiques
  shaders/         peau, eau, terrain
  scenes/          .tscn (builder, monde, menu)
tools/blender/     scripts de génération des .glb
docs/              spec, concept arts, captures
```

### Conventions d'espace

- Unité : le mètre. Y vers le haut.
- La créature regarde vers **+Z** (convention glTF ; dans Blender : face vers −Y, haut +Z).
- Le **côté gauche** de la créature est **+X**.
- Tous les animaux sont modélisés à la même échelle réelle approximative (poney ≈ 1,3 m au garrot,
  dromadaire ≈ 1,9 m, crocodile ≈ 0,45 m, chimpanzé ≈ 1,0 m en appui).

## 3. Pièces

### 3.1 Types et ancres

Dix types de pièces. Une pièce se pose sur une **ancre** : un nœud vide nommé `Anchor_<slot>` (ou
`Anchor_<slot>_L` pour une paire) dans le `.glb` de la pièce parente. L'ancre porte la transformation
complète (position, rotation, échelle) appliquée à la pièce fille.

| Type (`PartType`) | Slot d'ancre | Portée par | Paire | Ancres que la pièce expose |
| --- | --- | --- | --- | --- |
| `Corps` | racine | — | | `Anchor_cou`, `Anchor_queue`, `Anchor_dos`, `Anchor_avant_L`, `Anchor_arriere_L` |
| `Cou` | `cou` | corps | | `Anchor_tete` |
| `Tete` | `tete` (ou `cou` si pas de cou) | cou, corps | | `Anchor_bouche`, `Anchor_yeux_L`, `Anchor_oreilles_L` |
| `Bouche` | `bouche` | tête | | — |
| `Yeux` | `yeux` | tête, ou posé librement | oui, ou un seul au milieu | — |
| `Oreilles` (oreilles et cornes) | `oreilles` | tête, ou posé librement | idem | — |
| `Accessoire` | `accessoires` | posé librement | idem | — |
| `MembreAvant` | `avant` | corps | oui | — |
| `MembreArriere` | `arriere` | corps | oui | — |
| `Queue` | `queue` | corps | | — |
| `Dos` | `dos` | corps | | — |

**Paires symétriques.** Seul le côté gauche est modélisé et seule l'ancre `_L` existe. Le code crée le
côté droit par miroir sur le plan X = 0 de la créature. Une paire partage une seule pièce et une
seule échelle.

**Détails.** Yeux, oreilles / cornes et accessoires forment trois catégories de détails : ils se posent
n'importe où sur la créature (corps, cou, tête, mâchoire, dos, queue, membres, extrémités) et en
plusieurs exemplaires, 24 au total. Un détail est collé à la peau du maillage touché et suit ses
mouvements. Au milieu : un seul ; ailleurs : une paire en miroir ; sur un membre : un par membre. Cornes et
accessoires ne figurent pas dans la pré-spec : extension demandée par l'auteur après les premiers essais.

**Ancres acceptées.** La fiche liste les slots sur lesquels la pièce peut se poser
(`AcceptedAnchors`). Par défaut : son slot naturel. Les membres avant acceptent `avant` et
`arriere`, et inversement (un bras de chimpanzé peut servir de patte arrière). La tête accepte `tete` et `cou`.

### 3.2 Gabarits (contrat `.glb`)

Un gabarit fixe l'origine, l'orientation et les nœuds nommés d'un type de pièce. Les segments
articulés sont des **nœuds rigides hiérarchisés** (pas de skinning) : c'est cohérent avec le low poly
facetté et rend la cinématique inverse triviale.

| Type | Origine (0,0,0) | Pose de repos | Nœuds obligatoires |
| --- | --- | --- | --- |
| Corps | centre du tronc | dans sa posture (horizontal, ou incliné pour un semi-dressé) | les cinq ancres ci-dessus |
| Cou | base du cou | part vers +Z / +Y selon l'animal | `Anchor_tete` |
| Tête | arrière du crâne | museau vers +Z | `Anchor_bouche`, `Anchor_yeux_L`, `Anchor_oreilles_L` |
| Bouche | charnière de la mâchoire | mâchoire vers +Z | `Jaw` (mâchoire inférieure mobile, optionnel) |
| Yeux / Oreilles | point de fixation | côté gauche, vers l'extérieur +X | — |
| Membre | hanche / épaule | pendant vers −Y, côté gauche | `Upper` → `Lower` → `Foot` → `FootTip` (chaîne) |
| Queue | base | part vers −Z | `Seg1` → `Seg2` → `Seg3` (optionnels, pour le balancement) |
| Dos | milieu de l'échine, posé sur le dos | s'étend sur Z | — |

Règles communes :

- La racine du `.glb` n'a ni rotation ni échelle.
- Membres : `Upper`, `Lower`, `Foot` ont leur origine à l'articulation (hanche, genou, cheville) ;
  `FootTip` est le point de contact au sol. Les articulations sont dans le plan YZ de la pièce (x constant).
  Le sens de pliage du genou est déduit de la pose de repos (décalage en Z du genou).
- Quatre matériaux possibles, par nom : **`Peau`** (remplacé par le shader de peau de la créature ; la
  couleur de sommet module la teinte) ; **`Dur`** (sabots, griffes, dents, yeux : couleur de sommet
  conservée telle quelle) ; **`Robe`** (chair des modèles définitifs, à leurs couleurs d'origine, une couleur
  par facette ; soudée aux voisines comme `Peau`) ; **`Poil`** (mèches, plumes, écailles en relief : jamais
  soudées, chacune suit d'un bloc la peau à sa racine ; alpha de 0 à la racine à 1 à la pointe).
- Raccords : l'extrémité de fixation d'une pièce est un volume arrondi qui pénètre légèrement la pièce
  parente ; la peau unique sur toute la créature masque la jonction.
- Pièce vide (queue du chimpanzé) : fiche sans modèle (`Model` nul), autorisée pour `Queue` et `Dos`.

### 3.3 Fiche `.tres` (`PartDef`)

Ressource Godot de classe `PartDef` (C#, `[GlobalClass]`).

| Champ | Type | Rôle |
| --- | --- | --- |
| `Id` | string | identifiant fixe, unique, `<animal>_<type>` (ex. `crocodile_tete`). Jamais renommé : les sauvegardes en dépendent. |
| `DisplayName` | string | nom affiché |
| `Animal` | string | regroupement dans l'interface |
| `Type` | `PartType` | type de pièce |
| `Model` | PackedScene | le `.glb` importé (nul pour une pièce vide) |
| `AcceptedAnchors` | string[] | slots acceptés |
| `MinScale`, `MaxScale` | float | bornes de la molette (défaut 0,7 et 1,4) |
| `Weight` | float | poids en kg à l'échelle 1 (varie en échelle³) |
| `Stats` | Dictionary<string, float> | contributions additives aux stats (voir §4) |
| `Capabilities` | string[] | capacités accordées (`saisie`, `grimpe`, `nage`, …) |
| `Diet` | string[] | (bouches) aliments mangeables |
| `Category` | string | sorte dans son type : `jambe`, `bras`, `pied`, `main`, `oreille`, `corne` |
| `Posture` | enum | (corps) `Quadrupede` ou `SemiDresse` |

### 3.4 Validateur

`PartValidator` contrôle chaque fiche au chargement et en ligne de commande
(`godot --headless --path game -- --validate-parts`, code de sortie ≠ 0 si erreur). Une pièce refusée
n'apparaît pas dans le builder ; l'erreur est journalisée.

Contrôles : identifiant présent et unique ; type cohérent avec les ancres acceptées ; `0 < MinScale ≤ 1 ≤ MaxScale` ;
poids ≥ 0 ; clés de stats connues ; modèle présent (sauf pièce vide autorisée) ; nœuds du gabarit
présents ; racine sans rotation ni échelle ; chaîne de membre correcte et longueurs de segments > 0 ;
boîte englobante dans les limites du type (échelle commune) ; bouche avec régime non vide ; corps avec ses cinq ancres.

### 3.5 Contenu : 60 pièces

Les 4 × 10 pièces du tableau de la pré-spec. Identifiants : `<animal>_<type>` avec
`animal ∈ {poney, crocodile, dromadaire, chimpanze}` et
`type ∈ {corps, cou, tete, bouche, yeux, oreilles, avant, arriere, queue, dos}`.

**Membres et extrémités (ajout après les premiers essais).** Un membre et son extrémité sont deux
pièces distinctes : 8 fiches d'extrémités `<animal>_pied_avant` / `<animal>_pied_arriere` s'ajoutent
aux 40 pièces, sur deux slots `pied_avant` et `pied_arriere` portés par le membre. Elles sont
taillées dans le modèle du membre (nœud `Foot`), sans nouveau fichier `.glb`. Chaque fiche de
membre ou d'extrémité porte une catégorie (`Category`) : `jambe` ou `bras`, `pied` ou `main`.
Dans le jeu de base, seul le chimpanzé fournit un bras et une main.

**Cornes et accessoires.** 12 pièces sans animal, dans `game/parts/ornements/` (`tools/blender/ornements.py`) :
6 cornes (bélier, taureau, bouquetin, rhinocéros, vrillée, bois mort) et 6 accessoires (épine, plaque
osseuse, défense, aileron, touffe de crins, bubons). Elles poussent vers +Y depuis leur origine.

Direction artistique des modèles : low poly à **grandes facettes simples et douces**, comme les illustrations :
volumes coulants, facettes lisibles mais fondues entre elles, jamais taillées comme de la pierre.
Légèrement cartoon (formes franches, yeux un peu agrandis, matière suggérée et non détaillée), ni réaliste
ni enfantin ; les créatures restent sombres et intimidantes (références : images 07 et 08).
Budget en triangles, contrôlé par `verify_glb.py` : corps 500, tête 800, membre ou cou 700, queue 600, détail 400.

**Modèles définitifs** (artworks 09 à 11, dont le loup) : ils doivent soutenir la comparaison avec leur illustration,
esthétique naturaliste, pelage sculpté. Budget : corps 3 000, tête 3 400, cou 2 800, membre avant 1 800, arrière 2 000,
queue 2 000, bouche 800, yeux ou oreille 400, dos 1 500, et 17 000 pour l'animal entier. Méthode : `docs/guide-modeles.md`.

## 4. Créature

### 4.1 Sauvegarde (`CreatureBlueprint`)

JSON dans `user://creatures/<nom>.json` : une liste d'identifiants, d'ancres et d'échelles.

```json
{
  "version": 3,
  "name": "Rôdeur",
  "hue": 0.08, "saturation": 0.25, "value": 0.35,
  "skin": "ecailles",
  "parts": [
    { "anchor": "corps",   "id": "dromadaire_corps", "scale": 1.0 },
    { "anchor": "cou",     "id": "poney_cou",        "scale": 1.1 },
    { "anchor": "tete",    "id": "crocodile_tete",   "scale": 0.9 }
  ]
}
```

Réglages facultatifs, absents quand ils sont neutres :

- `"spine": [26, 24, 18, 10]` : pli de chacune des quatre vertèbres du corps, en degrés, du bassin aux épaules. Positif = redresse. Borné à ±32° par vertèbre.
- `"rot": [tangage, lacet, roulis]` sur une pièce : orientation ajoutée à celle de l'ancre, en degrés.
- `"on"` et `"at"` sur un détail : pièce porteuse et position dans son repère. Absents : emplacement prévu par la tête.
- Détails en plusieurs exemplaires : ancres numérotées, `oreilles`, `oreilles#2`, `oreilles#3`…

Les sauvegardes des versions 1 et 2 se chargent toujours.

Une pièce inconnue au chargement est ignorée avec un avertissement (la créature peut alors être invalide et renvoyée au builder).

### 4.2 Validité

Les yeux sont une pièce à part entière, facultative : une créature peut avoir une bouche sans yeux. Une créature est jouable si elle a : un corps, une tête, une bouche et au moins une paire de membres posée au sol. Chaque paire de membres a un drapeau « posé au sol » (`grounded` dans la sauvegarde, case à cocher dans le builder) : coché, le membre touche le sol et sert à marcher, avec ou sans extrémité ; décoché, il est porté comme un bras, replié pour ne pas toucher le sol, et ne compte ni pour la portance, ni pour la vitesse, ni pour le saut. Par défaut une jambe est posée, un bras est porté. Une créature peut donc être bipède. Le builder affiche ce qui manque et bloque « Explorer » tant que ce n'est pas rempli.

### 4.3 Peau

Un seul matériau (shader) pour toute la créature : teinte (parmi une palette désaturée), et motif
procédural parmi `cheval` (poil ras), `dromadaire` (laine), `chimpanze` (poil long), `crocodile`
(écailles) et `cuir` (peau nue). Les motifs restent simples et peu contrastés : larges coups de pinceau pour les pelages, grandes écailles pour le crocodile. L'alpha de la couleur de sommet distingue trois zones : 0,5 peau, 0 crins, 1 peau nue (ventre, museau, visage, mains) ; leurs tons découlent de la teinte et de la peau choisies. La couleur de sommet du modèle
assombrit ou éclaircit localement (ventre, extrémités).

Peau `naturelle` (« Robe d'origine ») : les pièces `Robe` et `Poil` gardent les couleurs de leur modèle ; la teinte ne
touche que les autres. C'est la peau par défaut des animaux définitifs. Sous toute autre peau, ces pièces ne gardent que
leur clair-obscur, teinté comme le reste : une chimère reste d'une seule robe.

### 4.4 Stats

Chaque fiche contribue de façon additive (le n-ième détail d'une même catégorie ne compte que pour 1/n) ; les contributions sont multipliées par l'échelle de la pièce.

| Stat (clé) | Effet en jeu |
| --- | --- |
| `vitesse` | vitesse de course au sol |
| `nage` | vitesse dans l'eau et coût en endurance de la nage |
| `endurance` | taille de la jauge d'endurance, récupération |
| `portee` | hauteur atteignable par la bouche (calculée aussi géométriquement, voir ci-dessous) |
| `reserve_eau` | taille de la jauge de soif |
| `saut` | hauteur de saut |
| `portance` | (membres) poids supportable, varie en échelle² |
| `resistance` | réduit la vitesse de vidage de la faim |

Dérivées :

- **Poids** = Σ `Weight` × échelle³. **Portance** = Σ `portance` des membres × échelle².
- **Surcharge** : si poids > portance, la vitesse est multipliée par `max(0,4 ; portance / poids)` et le builder l'affiche en rouge.
- **Portée réelle** = hauteur de la bouche en posture debout (mesurée sur la créature assemblée) + bonus `portee`. Avec la capacité `saisie`, + longueur des bras.
- **Longueur des pattes** : elle entre dans la vitesse (foulée) : `vitesse_finale = vitesse × (0,7 + 0,3 × longueur_pattes / 1 m)`, bornée.

Capacités : `saisie` (cueillir en hauteur, porter à la bouche), `grimpe` (pentes raides et rochers), `nage` (ne se fatigue presque pas dans l'eau), `eau_trouble` (voit sous l'eau : poissons surlignés), `sobre` (soif ralentie dans le désert).

Régimes (`Diet`) : `herbe`, `proie`, `poisson`, `plante_coriace`, `fruit`.

| Bouche | Régime |
| --- | --- |
| poney | herbe, fruit |
| crocodile | proie, poisson |
| dromadaire | herbe, plante_coriace |
| chimpanzé | fruit, proie, poisson (apport réduit) |

## 5. Marche procédurale (risque principal)

Aucune animation préfabriquée. `ProceduralWalker` pilote une créature assemblée quelconque.

1. **Mesure** : à l'assemblage, on lit dans chaque membre les longueurs `Upper`, `Lower` et la hauteur du pied.
2. **Posture** : hauteur et tangage du corps résolus pour que les épaules soient à ≈ 90 % de la longueur des membres avant et les hanches à ≈ 90 % de celle des membres arrière. Le tangage s'ajoute à celui déjà modélisé dans le corps (semi-dressé) et est borné ; l'excédent est absorbé par le pliage des pattes. Une chimère aux pattes avant de dromadaire et arrière de crocodile se tient donc dressée de l'avant.
3. **Pas** : une horloge de foulée commune donne à chaque patte son temps d'appui et son temps de lever. L'allure dépend de la vitesse rapportée à la longueur des pattes : pas à quatre temps, trot par diagonales, puis course avec suspension. L'appui est symétrique autour de la hanche et le pied reste planté ; au lever, il décrit un arc vers une cible projetée en avant, posée sur le terrain par lancer de rayon, en passant par-dessus le relief. Le bassin descend quand une patte serait trop courte ; en pente, le tronc bascule autour des hanches. Avec une seule paire posée, les pieds se placent sous le centre de masse.
4. **IK** : deux os analytique (`Upper`, `Lower`) dans le plan de la patte, pied gardé à plat sur la pente.
5. **Secondaire** : oscillation verticale et roulis du tronc, cou et tête légèrement stabilisés, queue qui balance (`Seg1..3`), mâchoire qui s'ouvre en mangeant.
6. **Nage** : au-delà d'une profondeur relative à la hauteur du corps, la créature flotte, les pattes pagayent.

Recette : le banc `scenes/Banc.tscn` fait courir les 4 animaux purs, 9 créatures d'exemple (bipèdes, dos voûté, pattes écartées, cornes et accessoires…) et des chimères tirées au sort sur neuf épreuves (dont « sur place » et « manger et attaquer ») : plat au pas, plat en course, bosses, montée et descente à 18°, marches de 15 cm, virage serré. Seuils par épreuve : pieds en appui à plus de 5 cm du sol au plus 8 % du temps, pied enfoncé de 8 cm au plus, glissement de 8 cm par mètre au plus, ventre enfoncé de 3 cm au plus, et au pas, jamais plus de 15 % du temps toutes pattes en l'air. Le banc sort en erreur au premier défaut.

## 6. Builder

Scène sombre (atelier / socle dans la brume), créature au centre, caméra orbitale (clic droit + glisser, molette hors survol d'une pièce = zoom).

- **Gauche** : onglets par animal + filtre par type ; vignettes des pièces compatibles avec l'ancre sélectionnée.
- **Centre** : les ancres libres ou occupées sont des pastilles cliquables. Clic sur une ancre → la liste se filtre ; clic sur une pièce → elle se clipse. Clic sur une pièce posée → sélection ; molette → échelle entre min et max ; `Suppr` → retire.
- **Droite** : stats en barres, mises à jour en direct, avec le delta par rapport à avant la dernière pose ; poids / portance et alerte de surcharge ; régime et capacités ; liste de ce qui manque pour être jouable.
- **Bas** : taille de la pièce sélectionnée (curseur + %), teinte, motif de peau, nom, `Sauvegarder`, `Charger`, `Explorer`.
- Boutons rapides : charger un animal pur (4 préréglages) et « chimère au hasard ».

**Réglages à la souris sur la créature :**

- **Anneaux** : trois anneaux entourent la pièce sélectionnée (rouge = incliner, vert = tourner, bleu = pencher). Pas de 5°, 1° avec Maj. `R` ou « Remettre droit » annule.
- **Colonne** : corps sélectionné, quatre vertèbres se tirent à la souris. Boutons « Voûté », « Droit », « Dressé » ; ce dernier décoche « Posé au sol » à l'avant si l'arrière est posé.
- **Détails** (yeux, oreilles / cornes, accessoires) : clic sur une vignette = en ajouter un ; glisser la vignette sur la créature = le poser sous la souris ; glisser un détail posé = le déplacer. « Dupliquer » (`Ctrl+D`) et « Retirer » (`Suppr`) n'agissent que sur l'exemplaire choisi.
- **Tester la marche** : envoie la créature en cours sur le banc d'essai (§5), avec un bilan, puis retour au builder.

Changer de corps conserve les pièces posées (les slots sont les mêmes sur tous les corps).

## 7. Monde

Une île procédurale (graine fixe par défaut, ≈ 400 m de diamètre), vue à la troisième personne.

### 7.1 Terrain et zones

Carte de hauteur par bruit + masque insulaire ; quatre zones délimitées par un bruit déformé autour du point de départ central :

| Zone | Relief et décor | Ressources | Stat éprouvée |
| --- | --- | --- | --- |
| Prairie | plat, herbes hautes brunes | herbe, petites proies qui fuient | vitesse |
| Marais | cuvettes sous le niveau de l'eau, eau noire, roseaux, arbres morts | eau douce, poissons | nage |
| Désert | dunes, pierres, ossements | plantes coriaces, aucune eau, soif accélérée | réserve d'eau, endurance |
| Bosquet | rochers hauts, arbres noueux | fruits en hauteur (2 à 4 m), certains sur des rochers | portée, saisie, grimpe |

La mer entoure l'île : eau salée (non buvable), nager au large épuise.

### 7.2 Survie

- **Faim**, **soif**, **endurance** de 0 à 100 (maximums modulés par les stats).
- Faim : baisse en continu, plus vite en courant. Soif : idem, × 2 dans le désert (× 1 avec `sobre`). Endurance : baisse au sprint, à la nage, à la grimpe ; remonte au repos, plus lentement si faim ou soif < 25 %. À la nage, une bête de terre perd 4,2 d’endurance par seconde (2 si le fond est à moins de 1,8 fois sa hauteur, 1,6 fois plus en mer) : une rivière se passe, un lac profond se contourne. Une bête essoufflée qui tombe à l'eau a droit à un court répit (`World/Survie.Nage.cs`, 20 s au plus, une fois par minute au plus : `RepitMax`, `RepitEcart`), juste de quoi gagner la rive la plus proche, à moins de 60 m, si elle y va droit ; au large, elle coule. Le conseil dit de quel côté est la rive quand l'endurance ne laisse plus de marge. Essai : `--volet=noyade`.
- Sortir de l'eau : les pattes au fond, une bête de terre qui pousse contre une berge trop raide pour marcher (plus de 47°) se hisse dessus, sur deux ou trois mètres au plus ; une falaise reste une falaise. Essai : `--volet=berges`.
- Manger (`E`) : uniquement ce que la bouche permet. Herbe et plantes : immobiles. Proies : fuient à l'approche, il faut les rattraper. Poissons : dans l'eau profonde du marais. Fruits : à hauteur ; atteignables si portée suffisante, ou en grimpant un rocher voisin.
- Attaquer (clic gauche ou `F`) : morsure, coup de cornes ou griffes selon les pièces. La proie abattue reste au sol et se mange avec `E`. Coûte un peu d'endurance.
- Menacer (`X`) : chaque pièce a son geste (collerette ouverte, tuiles et crins hérissés, ailes déployées, crocs, sabot qui martèle, tentacules dressés ; à défaut, tête basse et grondement). Les craintives fuient, les fières et les territoriales reculent ou ripostent, un prédateur en chasse hésite et peut renoncer. Le rapport de force compte le poids, la vie restante, la taille de la tête et des pièces effrayantes, telles que le joueur les a gonflées. Coûte 14 d'endurance, repos de 4,5 s ; répétée, elle impressionne de moins en moins. Menacer une alliée abîme le lien.
- Le grand prédateur (`World/Seigneur.cs`, `Seigneurs.cs`, `Signes.cs`) : une bête unique et nommée par planète, tirée de la graine (échelle du corps 2,0 à 2,5), qui patrouille à plus de 500 m de l'arrivée. On la devine avant de la voir : carcasses, troncs couchés ou rochers griffés, empreintes, cris, silence des autres bêtes, ombre si elle vole. Elle chasse toutes les espèces, mange, dort. Face au joueur, elle avertit toujours 3 s avant de charger ; un coup ôte au plus 36 % de la vie. Elle renonce si on recule, si on se cache, si on passe hors d'atteinte ou si on l'effraie. La vaincre : 120 ADN et trois pièces ; voler sa proie : 40 ADN et une pièce la première fois. Essai : `--essai --vie --volet=seigneur [--lignee --lignees=dossier]`.
- Les lieux noyés (`World/MysteresNoyes.cs`, `LieuxVivants.cs`), en plus de la Couvée et de l'Œil : une carcasse colossale habitée (rassasie, apprend une bouche ou une tête), un gouffre qui respire (aspire puis souffle ; remplit vie, souffle et endurance), des têtes enlisées qui ne se tournent que hors de vue (montrent quatre autres lieux sur la carte), un champ d'œufs dont l'embryon ouvre l'œil (deux pièces). Vues : planche 90. Essai : `--volet=fonds --creature=murene`.
- Un coup porté en vol gagne avec la vitesse, jusqu'à trois fois la force au bout d'un vrai piqué, et assomme un instant (`Survie.ForcePique`) : une bête ailée est légère, c'est sa vitesse qui tue. Essai : `--volet=vol --creature=aigle`.
- Rythme d'une partie : `Partie.tscn -- --milieu=terre --palier=4 --ages=50` joue 50 minutes de plus après la première évolution, puis donne la durée des âges et les temps morts de plus de 3 minutes. `World.tscn -- --planete=7 --essai --volet=acces` vérifie qu'un lieu s'atteint à pied de tous côtés. `--volet=chemins` cherche un chemin à pied vers chaque lieu de la terre et nomme ceux qui n'en ont pas ; `--lieu=Voûte` n'en regarde qu'un, `--marche` y conduit vraiment une bête. Le relevé compte aussi ce qui est vécu : le vide entre deux découvertes, victoires, trouvailles du bord du chemin, apparitions, fuites sans cause ou attaques subies à moins de 14 m (repas, eau et gains d'ADN seuls n'y comptent pas) ; « vécu large » y ajoute une bête à moins de 25 m qui fuit, menace ou piste le joueur. `--sixieme` continue après le dernier seuil.
- Réglages du rythme : tous dans `game/src/Core/Rythme.cs` (seuils des âges, gains d'ADN et leur multiplicateur par milieu et par âge, supplément d'un lieu loin du nid, prix d'une mort, seuils des signes d'eau et de nourriture). Pour en mesurer l'effet : `tools/ages.sh terre "3 4 5" 45` (ou `eau`, `air`) ; chaque partie commence directement à l'âge donné, avec un corps et un passé vraisemblables (`Partie.tscn -- --depuis=3 --un-age`).
- Une partie d'essai laisse toujours un journal complet (position, jauges, touches, conseil toutes les 5 s ; chaque trajet, achat et mort) : `--journal=fichier`, sinon `user://partie-essai/journaux` (vingt derniers gardés). À chaque échec, la dernière minute est recopiée dans la sortie ; `tools/partie.sh` range le journal à côté de celui du jeu (`.trace`).
- Boire (`E`) : au bord de l'eau douce.
- Autour du nid (`World/Etapes.cs`, réglages dans `Core/Rythme.cs`) : jusqu'à neuf lieux de plus à terre entre 170 et 620 m du départ, jusqu'à quatorze autres de 300 à 1 050 m pour les derniers âges, les plus grands vides d'abord, au besoin sur un îlot de marais (`LieuxSuivants`), et des cuvettes d'eau noire dans les pays qui assoiffent (feu, soufre, désert, savane), au plus tous les 230 m quand le terrain s'y prête ; entre les grandes dunes, où rien n'est plat, l'eau se cache au pied d'une pente, ouverte d'un côté. Ils sont posés en dernier : les autres lieux gardent leur rang et leur place. Une bête de mer naît dans une eau qui communique avec le large (`Acces.Eaux`), jamais dans un étang fermé. `--recette --etapes` et `--recette --nage` mesurent les distances, à pied et à la nage. `Partie.tscn -- --vers=Voûte` fait passer d'abord par le lieu le plus proche qui porte ce nom ; `--volet=pistes --pousse=x,y,z` pousse la bête dans les huit directions autour d'un point et compte les endroits où elle reste clouée ; `--pousse=reliefs` fait de même contre dix grands reliefs, et `--sonde=x,y,z` vérifie qu’en errant là elle n’entre dans la montagne que par une entrée. Relevé d’un âge : `tools/ages.sh`. Vues : `docs/captures/102-eau-des-pays-secs.jpg`.
- Changer de corps chez des alliés (`Aventure.Accueille`, interrupteur `Rythme.EvolueChezAllies`) : le nid d'une espèce alliée sert comme le sien (`N`), tant que le lien est plein et qu'il y reste quelqu'un ; les tanières du fond des montagnes, non. La nouvelle bête ouvre les yeux là où elle a changé, si son corps y respire ; morte, elle renaît toujours au nid d'origine. Loin de tout nid, `N` dit où est le sien, et celui d'alliés s'il est plus près ; la carte montre les deux. Essai : `Builder.tscn -- --essai-lignee`.
- Où aller (`World/Guide.Cap.cs`, réglages « Où aller » de `Core/Rythme.cs`) : passé les premiers pas, le conseil propose un but à la fois, avec sa distance par le chemin et son côté. D'abord le lieu le plus proche à pied (à la nage, en vol) dont cette bête peut revenir : de chaque point du chemin, on compte ce qu'il faut de gourde et de faim jusqu'à la prochaine eau et au prochain repas, ceux d'après le but compris, et les bras d'eau qu'elle nage d'une traite. S'il lui manque de quoi partir, il dit de boire ou de manger d'abord, et les traces de l'eau se montrent. Les lieux qu'une gourde pleine ne garantit pas restent proposés quand il n'y a rien d'autre, et annoncés comme loin. Entre deux lieux, une espèce à apprivoiser ou un prédateur à sa mesure, s'ils sont plus près ; en route, une rencontre à moins de 120 m de chemin (un prédateur déjà vaincu compte de nouveau s'il n'est rien arrivé depuis 75 s). La poursuite d'un prédateur demande une réserve d'eau en plus du trajet. Une chasse proposée qui n'aboutit pas en 150 s est abandonnée (`CapChasse`). Sans progrès pendant 100 s, il propose autre chose. Aux trois derniers âges, la première victoire sur une espèce rapporte un supplément (`Premiere`), et à terre toute rencontre vaut 1,3 fois son prix (`Rencontres`).
- Au bord du chemin (`World/Vestiges.cs`, formes dans `VestigesFormes.cs`, réglages « Au bord du chemin » de `Core/Rythme.cs`) : quand rien n'a été vécu depuis 65 s, une trouvaille est posée plus loin sur la route du conseil (sinon droit devant), à 62 m au moins et hors de vue ou au-delà de 92 m, à 3-6 m du chemin. Onze sortes : ossements, traces, nid abandonné, dalle gravée, source cachée sous une pierre (rend 15 % de la gourde), mue, crâne sur une perche, tertre, roche recousue, bête prise dans la vase, corps à la dérive (les deux dernières pour les marais et les lagons). Quatre phrases par sorte, +2 ADN, aucun marqueur : on la voit, ou on l'entend à moins de 34 m. Elle reste à sa place, notée dans le carnet de la planète (quatre-vingts au plus). Plus rares : une forme sans tête qui se tient à une cinquantaine de mètres puis tombe en poussière (toutes les 9 à 14 min au plus), et toutes les bêtes en vue qui fuient du même côté (7 à 11 min). Rien de tout cela en vol ni pour une bête de mer. Essai : `World.tscn -- --planete=7 --essai --volet=vestiges` ; vues : `--seul=vestige-ossements`…, `vestige-forme`.
- L'ADN gardé fortifie (`Lignee.Renfort`, réglages `Rythme.AdnFortifie`, `RenfortPar100`, `RenfortMax`) : +4 % de vie et de force par tranche de cent ADN non dépensés, +20 % au plus. Une pièce ne coûte que sa différence avec celle qu'elle remplace : dès le troisième âge, il en reste toujours. L'effet s'écrit à côté du compte d'ADN, en jeu et à l'atelier. Le conseil n'envoie au nid que si trois pièces apprises valent mieux que celles qu'elle porte.
- Mesurer la chasse : `World.tscn -- --planete=7 --creature=loup --essai --volet=gibier [--essais=12] [--craintives] [--suivi]` joue des chasses à la main d'un débutant (réussite, durée, faim dépensée) : une petite proie à la course prend 7 à 8 s et coûte 3 points de faim pour 45 rendus. `World.tscn -- --etal` dit ce qu'un atelier offre d'utile à chaque âge, et l'ADN qui reste sans emploi.
- Trouver l'eau ou la nourriture (`World/Pistes.cs`) : aucune flèche, le monde renseigne. Sous 65 % de soif, ou plus tôt si l'eau est loin (jusqu'à 97 % : `SoifVue`, `SoifSec` ; dans un pays qui assoiffe, la recherche commence dès cette part), on remarque les traces de toutes les bêtes qui vont boire, qui convergent vers l'eau douce la plus proche à pied (l'herbe y est couchée) ; au-dessus de l'eau, une colonne d'insectes et des oiseaux noirs qui tournent. À l'arrêt, assoiffée (moins de 40 %) ou affamée (moins de 35 %), la bête flaire : pendant 6 s, un filet rampe vers elle depuis l'eau (pâle), la proie ou la carcasse (rouge sombre), le fruit (ambre). Des charognards tournent sur une carcasse pour qui mange de la chair. Essai : `--volet=pistes` ; captures : `--seul=piste-traces,piste-rive,piste-loin,piste-odeur,piste-sang`. Une piste se suit toujours à pied : ni flanc où la bête glisse, ni rocher en travers. `--volet=pistes --plans` juge les chemins de cinquante endroits sans les parcourir. L'odeur de la nourriture suit elle aussi un chemin praticable. Une petite proie court partout ; mais qui ne mange que de l'herbe, des fruits, des plantes coriaces, du poisson ou de la vase traverse des pays où rien ne le nourrit (`World/Pistes.Vivres.cs`) : il sent alors son pays nourricier jusqu'à 1 500 m de marche, et le conseil l'avertit d'autant plus tôt que ce pays est loin (`FaimAlerte`, `FaimMarge`, `FaimCherche`, `PorteeVivres` dans `Core/Rythme.cs`). De même pour la soif : si l'eau que montrent les traces est loin, le conseil et le flair n'attendent pas 30 % (`SoifAlerte`, `SoifMarge`). Entre la faim et la soif, le conseil nomme celle qui presse le plus au regard du chemin à faire. `--volet=pistes --faims` mesure, pays par pays, ce que le flair montre ; `--faims --marche` y fait marcher la bête depuis l'avertissement ; `--plans --pays=Desert` ou `--plans --ici=x,y,z` jugent l'eau d'un pays ou d'un endroit, et comptent ceux qui sont perdus d'avance quand les traces apparaissent ; `--poche=x,y,z` dessine jusqu'où elle peut s'éloigner entre les rochers et les murs d'un lieu (`--monde=n` au lieu de `--planete=n` ouvre le monde d'une graine tapée dans le générateur).
- Une jauge à zéro (faim ou soif), ou l'endurance à zéro en eau profonde : écran de mort sobre qui nomme la cause, puis réapparition au départ ou retour au builder.

### 7.3 Commandes

Déplacement ZQSD / WASD (touches physiques), souris = caméra, `Maj` = sprint, `Ctrl` = à pas de loup (au sol : les bêtes s’inquiètent d’un quart plus tard), `Espace` = saut, `E` = manger / boire, clic gauche ou `F` = attaquer, `X` = menacer, `Échap` = pause (reprendre, retour au builder, quitter).

### 7.4 HUD

Trois jauges discrètes, nom de la zone à l'entrée, invite contextuelle (« E : manger », ou raison du refus : « Trop haut », « Ta bouche ne peut pas manger ça »).

### 7.5 Ambiance

Ciel lourd, brume volumétrique ou de profondeur, lumière rasante froide, couleurs désaturées, eau noire réfléchissante, arbres morts, falaises sombres au loin. Jamais mignon.

## 8. Recette du POC

| # | Critère | Vérification |
| --- | --- | --- |
| 1 | Les 40 pièces passent le validateur | `--validate-parts` renvoie 0 |
| 2 | Une pièce ajoutée (glb + tres) apparaît sans recompiler | test : copie d'une fiche avec un nouvel id |
| 3 | Toute combinaison corps × membres marche sans pied flottant | scène `WalkTest` + captures |
| 4 | Stats en direct, surcharge visible | builder |
| 5 | Sauvegarde → rechargement identique | test aller-retour JSON |
| 6 | Les 4 animaux purs ont chacun une zone où ils sont nettement meilleurs | parcours chronométré / jauges en test automatique |
| 7 | Ambiance conforme aux images 07 et 08 | captures dans `docs/captures/` |

## 9. Étapes

1. Socle : données, registre, validateur, assemblage, stats, sauvegarde.
2. Modèles des quatre animaux par scripts Blender, aux gabarits.
3. Marche procédurale (quatre appuis, puis semi-dressé).
4. Builder.
5. Île, zones, ressources, jauges, HUD.
6. Passe d'ambiance, équilibrage, recette.

## 10. Après le POC : packs de contenu (note, hors périmètre)

Le contenu a vocation à s'enrichir en continu, par **packs** de créatures :

1. **Vie courante** : les animaux réels, dont les quatre du POC forment le premier jet.
2. **Dinosaures**.
3. **Science-fiction** : créatures extraterrestres dans l'esprit des xénomorphes. À concevoir comme
   des créatures originales : le xénomorphe d'*Alien* est une création sous licence, on s'en inspire
   pour le registre (biomécanique, prédateur), on ne le reproduit pas.

Conséquences à garder en tête dès maintenant, sans rien coder de plus dans le POC :

- La règle « ajouter une pièce ne demande aucune modification du code » est ce qui rend les packs
  possibles. Le registre scanne déjà `game/parts/` récursivement : un pack peut être un simple
  sous-dossier (`parts/<pack>/<animal>/`).
- À prévoir plus tard : un champ `Pack` dans la fiche, un filtre par pack dans le builder, et le
  chargement de packs externes (`.pck` ou dossier utilisateur).
- Les gabarits devront rester valables pour des morphologies plus exotiques (bipèdes à queue
  balancier, six pattes, ailes) : nouveaux types de pièces et nouvelles ancres, donc évolution du
  gabarit et de la marche procédurale, pas seulement du contenu.
