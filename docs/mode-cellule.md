# Mode cellule

Première phase du jeu. Artwork cible : `concept-art/17-mode-cellule.png`. Ce document décrit le mode voulu ; la
dernière section dit ce que le prototype fait déjà.

**En une phrase** : tu es minuscule, l'eau est épaisse, et ce qui passe au fond du décor est assez gros pour te
manger ; bientôt, ce sera dans ton plan, et un peu plus tard, dans ta bouche.

**Ton** : beau et hostile. Pas de cellules à grands yeux ni de bruitages comiques. Les corps sont translucides : on
voit le noyau de celle qui arrive, et ce qu'elle a déjà avalé.

## Boucle de jeu (10 à 15 minutes)

1. **Choisir une bouche**, donc un régime.
2. **Manger, fuir, grossir** pendant une à trois minutes par palier.
3. **S'enkyster** quand on veut (touche O) pour dépenser son ADN en organites.
4. **Changer d'échelle** : la jauge pleine, tout rétrécit autour de soi. Cinq paliers.
5. **Sortir** : choix du milieu, puis phase créature.

## Commandes

| Geste | Effet |
| --- | --- |
| Souris, ou ZQSD / flèches | Nager vers le curseur, ou dans la direction |
| Clic gauche ou Espace | Élan (coûte du souffle) |
| Clic droit ou E | Lâcher la toxine, si l'on a la poche |
| O | Ouvrir ou fermer l'écran des organites |
| Échap | Pause |

On mord et on avale en touchant avec la bouche. L'orientation compte donc plus que les réflexes.

## Manger, être mangé

- **Bien plus petit que soi** : avalé entier. La proie reste visible dans le corps et bombe la membrane, le temps d'être digérée.
- **De taille proche** : on mord, on tourne, on épuise. Les lambeaux nourrissent aussi les voisines.
- **Bien plus gros** : on est la proie. Une amibe engloutit, une chasseresse mord puis avale.

| Bouche | Régime | Ce que ça change |
| --- | --- | --- |
| Entonnoir cilié | Algues | La nourriture ne fuit pas, mais on ne peut rien contre une menace, sauf fuir ou piquer |
| Crochets | Chair | Il faut attraper ; dégâts doublés |
| Trompe | Les deux | Tout nourrit, aux deux tiers seulement |

## Les cinq paliers

La taille change la **physique**, pas seulement le décor : à 12 µm, l'eau est un sirop et l'on s'arrête net ; à 1 mm,
on glisse et il faut anticiper. Les géantes que l'on voyait passer au fond descendent dans le plan de jeu au palier suivant.

| Palier | Taille | Ce qui le rend différent |
| --- | --- | --- |
| La goutte | 12 à 30 µm | Eau très épaisse, peu de menaces : on apprend |
| Le voile vert | 30 à 80 µm | Algues abondantes, premières amibes, premiers parasites |
| Le courant | 80 à 210 µm | Des veines d'eau portent ou plaquent |
| La vase | 210 à 560 µm | Presque pas de lumière : on ne voit que son halo |
| L'estran | 560 µm à 1,5 mm | Pleine lumière, beaucoup d'inertie, chasseresses nombreuses |

## Organites

Les bouches, le flagelle, les cils et la tache oculaire sont connus d'emblée. Les autres se **trouvent** : en mangeant
l'espèce qui les porte ou en ouvrant une capsule. Un organite retiré rend tout son ADN : on peut essayer.

| Organite | ADN | Max | Effet | Source |
| --- | --- | --- | --- | --- |
| Entonnoir / crochets / trompe | 12 / 14 / 18 | 1 | Bouche, décide du régime | connu |
| Flagelle | 10 | 3 | Vitesse ; plein effet à l'arrière, presque rien à l'avant | connu |
| Cils | 8 | 3 | Virages vifs, arrêt net, courant qui rabat la nourriture | connu |
| Tache oculaire | 9 | 1 | Voir plus loin, menaces signalées au bord de l'écran | connu |
| Piquant | 12 | 5 | Blesse qui touche, de son côté seulement | rayonnée |
| Poche à toxine | 16 | 2 | Nuage qui ronge et fait lâcher prise | suceuse |
| Membrane épaisse | 14 | 2 | Encaisse beaucoup plus, alourdit la nage | amibe |
| Algue captive | 16 | 2 | Nourrit tant qu'il y a de la lumière | algue dorée |

**L'endroit compte.** Un flagelle planté de travers pousse mal, un piquant ne garde qu'un flanc.

## Bestiaire

| Espèce | Conduite | Comment s'en sortir, ou l'attraper |
| --- | --- | --- |
| **Fuyante** (goutte) | En petits groupes, détale dès qu'une plus grosse approche | Lui couper la route, garder son élan |
| **Brouteuse** (paramécie) | Va d'algue en algue ; mordue, elle s'éloigne | Inoffensive tant qu'on la laisse |
| **Chasseresse** (lance) | Repère, poursuit, s'essouffle, abandonne | La faire courir, puis tourner sec |
| **Amibe** | Ne voit rien : elle sent ce qui **bouge** | S'immobiliser |
| **Suceuse** (larve) | S'accroche et boit | Élans répétés ou toxine |
| **Rayonnée** (astre) | Dérive, hérissée de tous côtés | Ne pas la toucher ; y pousser une chasseresse |

Chasseresses et amibes chassent aussi les autres espèces. Une chasseresse peut être distraite par une proie plus facile.

## Mourir

Une cellule fille reprend la lignée, avec un tiers de palier en moins. La tueuse **emporte un quart de l'ADN** : la
manger le rend. La division se passe mal : la fille hérite d'une **mutation que l'on ne choisit pas**, toujours un
gain contre une perte (membrane fine, noyau double, appétit creux, sang acide, nage tordue). Deux au plus à la fois.

## Fin de phase

À 1,5 mm, au bord du monde : **l'eau, la terre ou l'air**. La phase créature reçoit :

- le **régime** (herbivore, carnivore, omnivore) ;
- les **points d'ADN** restants, plus 20 ;
- **un trait**, tiré des organites où la lignée a le plus investi : Véloce, Agile, Clairvoyante, Hérissée, Venimeuse, Cuirassée ou Solaire.

## Aller plus loin que le genre

Déjà dans le prototype : la viscosité qui change avec la taille, les veines de courant, la lumière qui nourrit et qui
manque, l'amibe aveugle, l'ADN volé, la mutation subie.

À construire, par ordre d'intérêt :

1. **Symbiose.** Garder une algue ou une petite cellule vivante en soi au lieu de la digérer. Elle nourrit ou protège, mais meurt si on la néglige, et peut se retourner contre l'hôte.
2. **Colonie.** Se diviser sans se séparer : deux à cinq cellules liées, chacune avec son rôle. Plus forte, moins maniable ; perdre une cellule, c'est perdre sa fonction. Mène naturellement au premier corps.
3. **Eaux spéciales**, sur le modèle des biomes spéciaux : source chaude volcanique (chaleur qui accélère tout et cuit la membrane), nappe de soufre, glace, goutte de sang d'une bête immense.
4. **La trace.** Les cellules sentent un sillage chimique : on suit une proie blessée, et l'on est suivi quand on saigne.
5. **Le visiteur.** Une fois par partie peut-être, une ombre qui n'a rien d'une cellule traverse le fond.

## Prototype

Scène `game/scenes/Cellule.tscn`, code `game/src/Cellule/`, shaders `game/shaders/cellule_*`.

![Artwork en haut, capture du jeu en bas](captures/24-cellule-artwork-comparaison.jpg)

![Les cinq paliers et les écrans](captures/25-cellule-jeu.jpg)

**Fait** : tout ce qui précède, sauf « À construire ». Les cinq paliers, six espèces, dix organites, l'écran pour les
poser, la mort et la renaissance, le choix du milieu. Corps mous : la membrane s'étire dans l'élan, plie au virage,
se creuse sous un choc et se bombe autour d'une proie.

**Lancer** (depuis `game/`) :

```
godot --path . res://scenes/Cellule.tscn                          # jouer
godot --path . res://scenes/Cellule.tscn -- --pilote              # regarder jouer
godot --headless --path . res://scenes/Cellule.tscn -- --essai    # contrôles (--long : 12 parties)
godot --headless --path . res://scenes/Cellule.tscn -- --essai --mesure   # difficulté
```

Autres options : `--regime=`, `--palier=0` à `4`, `--graine=`, `--shot=dossier [--seul=nom,…]`.

**Mesuré** par des joueurs imités (`--essai --mesure`, 24 parties par case) : ils voient tard, visent flou et ne connaissent que
ce qui les a déjà blessés. « Novice » : 0,34 s de retard ; « habitué » : 0,20 s. Durée médiane, puis morts par partie :

| | Algues | Chair | Deux |
| --- | --- | --- | --- |
| Novice | 11,5 min, 2,1 | 18,2 min, 2,0 | 14,4 min, 1,8 |
| Habitué | 10,5 min, 1,0 | 12,9 min, 1,1 | non remesuré |

Une première mesure donnait 3,6 morts au régime « les deux ». C'était le hasard de 5 parties : d'une graine à l'autre, le même
joueur meurt de 0 à 7 fois. Rien n'a été changé. En dessous d'une vingtaine de graines, ne pas conclure (`--mesure=deux` pour un seul régime).

Les réglages, tous dans le même sens (plus dangereux, mais moins long) :

- **Le calme du début** passe de 30 à 14 s. Une menace de plus peut être à l'écran.
- **La chasseresse** nage plus vite (5,7 contre 4,6), mord plus fort (25 contre 22), renonce moins longtemps et préfère le joueur. Elle et l'amibe sont plus nombreuses, surtout aux deux premiers paliers.
- **Se soigner** est plus lent, et manger rend moitié moins de vie : il faut fuir, pas brouter sous les coups.
- **La rayonnée** ne tue plus en deux contacts : une piqûre est plafonnée à 30. C'était la première cause de mort, et la moins lisible.
- **Chasser nourrit davantage** et chaque palier demande moins : le régime carnivore était deux fois plus long que l'autre.

Ces joueurs imités ne remplacent pas une vraie personne : ils donnent des écarts entre deux réglages, pas le plaisir.

**La partie est gardée** (`Gardee.cs`, `user://…/cellule-en-cours.json`) à chaque changement d'échelle, à la pause et en quittant. Le titre
propose alors « Reprendre la cellule ». Le fichier disparaît quand la lignée naît ; illisible ou d'une autre version, il est ignoré.

**Reste à faire** :

- Faire jouer quelqu'un, puis reprendre la difficulté sur ce qu'il en dit.
- Mesurer la fluidité sur une vraie carte graphique : tout a été vérifié en rendu logiciel.
- Rendu : lumière du haut plus dorée, bas-fonds et rochers plus travaillés, héros un peu plus dense, comme sur l'artwork.
- Trait légué : les piquants dominent encore trop souvent (« Hérissée » dans 11 des 12 parties du pilote).
