# Pré-spec POC : créatures chimères

26 déc. 2026 · @Tanguy Lareo

## Objectif et périmètre

Le POC doit prouver qu’assembler une chimère crédible, puis la jouer, est amusant.

- **Dans le POC :** un builder, un seul monde jouable, quatre animaux (poney, crocodile, dromadaire, chimpanzé).
- **Hors POC :** combat, IA ennemie, évolution, multijoueur, déblocage de pièces.
- **Technique :** Godot 4 (.NET) en C#, rendu 3D low poly (voir les concept arts), avec raccords entre pièces à valider.

## Ton et ambiance

Le jeu n’est pas mignon : la nature y est hostile, inquiétante et parfois cruelle.

- **Visuel :** low poly sombre, brume, ciels lourds, marais noirs, arbres morts, couleurs désaturées.
- **Créatures :** des bêtes crédibles et intimidantes, sans grands yeux ni traits enfantins.
- **Concept arts :** les images inquiétantes fixent la direction. Les images colorées servent surtout aux formes, aux pièces et à l’interface.

## Builder

Le joueur part d’un corps et clipse des pièces sur ses points d’ancrage.

1. Choisir un corps.
2. Cliquer une ancre, puis une pièce compatible.
3. Redimensionner à la molette, entre un minimum et un maximum.
4. Voir les stats changer en direct.
5. Sauvegarder et lancer la créature dans le monde.

**Règles**

- Les pattes, bras, yeux et oreilles se posent par paires symétriques.
- Le corps définit la posture : quatre appuis, ou semi-dressé pour le chimpanzé.
- Une créature doit avoir une tête, une bouche et au moins une paire de pattes arrière et avant.
- Si le poids dépasse ce que les pattes portent, la créature est ralentie.
- Une teinte et une texture de peau s’appliquent à toute la créature.

## Pièces des quatre animaux

Chaque animal est découpé en entier, et chaque pièce se monte sur n’importe quel corps.

| Pièce | Poney | Crocodile | Dromadaire | Chimpanzé |
| --- | --- | --- | --- | --- |
| Corps | endurant | lourd, résistant | économe en eau | agile |
| Cou | moyen | court | long (portée) | très court |
| Tête | allongée | plate, yeux hauts | haute | grand crâne |
| Bouche | herbivore | mâchoire à proies | plantes coriaces | omnivore |
| Yeux | vision large | vue à fleur d’eau | protégés du sable | vision précise |
| Oreilles | mobiles | discrètes | petites, poilues | grandes |
| Membres avant | pattes à sabots | pattes palmées | longues pattes | bras avec mains (saisir) |
| Membres arrière | sprint | nage | longue distance | grimpe, saut |
| Queue | crins | propulsion dans l’eau | courte | aucune (pièce vide) |
| Dos | crinière | écailles osseuses | bosse (réserve) | fourrure dorsale |

## Monde jouable

Une seule petite île procédurale, vue à la troisième personne, où les stats comptent vraiment.

| Zone | Ce qu’on y trouve | Stat mise à l’épreuve |
| --- | --- | --- |
| Prairie | herbe, petites proies | vitesse |
| Marais | eau, poissons | nage |
| Désert | plantes coriaces, pas d’eau | réserve d’eau, endurance |
| Bosquet | fruits en hauteur, rochers | portée, saisie, grimpe |

Le joueur gère la faim, la soif et l’endurance. La bouche détermine ce qu’il peut manger. Si une jauge tombe à zéro, il réapparaît au départ et peut retourner au builder.

## Technique et contenu

Ajouter une pièce ou un animal ne demande aucune modification du code.

- **Une pièce :** un modèle `.glb` (exporté de Blender) et une fiche `.tres`.
- **La fiche :** identifiant fixe, type, ancres acceptées, taille min et max, poids, stats, capacités.
- **Gabarits :** même échelle, même orientation et mêmes noms d’os par type de pièce.
- **Validateur :** refuse une pièce dont le gabarit ou la fiche est incorrect.
- **Sauvegarde :** la créature est une liste d’identifiants, d’ancres et d’échelles.
- **Animation :** marche procédurale par cinématique inverse, adaptée à la taille des pattes.
- **Assets :** cubes et cylindres d’abord, puis modèles générés (Meshy ou Tripo) et retouchés.

## Critères de réussite et étapes

Le POC est réussi si des chimères mélangées marchent de façon crédible et se jouent différemment.

1. Ancres, pièces en formes simples, molette et stats.
2. Marche procédurale à quatre appuis, puis posture du chimpanzé. C’est le principal risque.
3. Île avec ses quatre zones et les jauges.
4. Vrais modèles 3D des quatre animaux.

**Questions ouvertes**

- Faut-il un prédateur dans le POC pour créer de la tension ?
- Jusqu’à quelle taille les pièces restent-elles crédibles (point de départ : 70 à 140 %) ?
