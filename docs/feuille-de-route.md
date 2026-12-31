# Feuille de route

Vision donnée par l'auteur le 28 décembre 2026. Ce document fixe le cap ; il ne change pas le périmètre du POC (`pre-spec.md`).

## Esprit

Un jeu gratuit et 100 % open source, sans prétention, pour les nostalgiques des jeux d'évolution. Mécaniques plus
poussées et rendu un peu plus réaliste. On doit pouvoir créer du drôle comme du très sombre : un dragon prédateur
qui dévore tout le monde est une créature légitime.

Le jeu s'inspire d'un genre. Nom, univers, modèles, interface et textes restent originaux.

## Où en est-on (30 décembre 2026)

| Chantier | État |
| --- | --- |
| Bestiaire des planches 09 à 16 et 18 | Fait : 50 animaux et aliens, toutes leurs pièces détachables et mélangeables |
| Mélanges et tailles délirantes | Fait pour l'essentiel : la plupart des bêtes tirées au hasard marchent, à plat comme en pente (§60). Têtes : 51 mélanges sur 64 jugés bons, défauts connus au journal, §61 et §63 |
| Atelier de création et de peinture | Prototype avancé |
| Générateur de planètes | Fait ; contrôlé sans défaut sur 200 planètes (graines 1 à 200) |
| Vie sauvage, chasse, alliances, seigneurs | Jouable ; les meutes chassent aussi sans le joueur (§62) |
| Vol, nage, fonds marins | Jouables |
| Cellule | Jouable de bout en bout, sauvegardée |
| Biomes spéciaux, montagnes creuses, merveilles, secrets rares | Faits |
| Sons | En place, jamais écoutés par quelqu'un |
| Jour, nuit, météo | Faits ; à voir sur une vraie carte graphique |
| Rythme de la partie | Âge III autour de 15 à 25 min selon la planète, 15 à 20 visés (§67) ; âges IV et V à terre de 10 à 21 min, rarement plus de 3 min sans rien vivre (§73) ; âge VI sans fin, 25 ADN par minute |
| Premier lancement et mémoire | Le menu répond pendant le chargement ; durée réelle à mesurer sur une vraie carte graphique (§65) |
| Essai sur un vrai ordinateur | **À faire** : tout a été contrôlé par des automates, sur Linux, sans carte graphique |
| Civilisation, packs dinosaures et science-fiction | Plus tard |

## Merveilles naturelles

Demande du 28 décembre 2026 : parmi les lieux à découvrir, inventer aussi des formations naturelles, « comme le grand canyon, des cascades ou autre ». Elles sont sculptées dans la planète elle-même (on y descend, on passe derrière), et comptent comme des lieux : nom, récit, découverte, repère sur la carte.

Premières idées : grand canyon à strates, cascade à plusieurs sauts avec sa grotte derrière le rideau d'eau, gouffre bleu, champ de geysers et bassins en terrasses, arches et ponts de pierre, forêt de pitons, caldeira et son lac, chaussée de basalte, glacier crevassé, mer de dunes, arbre pétrifié, grotte aux cristaux.

## Esthétique

**Plus naturaliste que l'absurde des créatures de Spore.** Cela vaut pour chaque pièce : proportions justes,
muscles et articulations lisibles, matières vraies, facettes discrètes, comme sur les artworks définitifs
(`concept-art/09` à `16`).

**Le mélange, lui, reste entièrement libre.** Un zèbre-gorille doit pouvoir se faire. Le builder ne refuse aucune
combinaison au nom du réalisme : c'est au jeu de souder proprement les pièces et de trouver une démarche crédible.

Règle de travail : chaque modèle est rendu dans la même pose et sous la même lumière que son artwork, mis côte à
côte, critiqué, puis repris. Il n'entre dans le jeu que lorsqu'il soutient la comparaison.

## Priorités (28 décembre 2026)

1. Intégrer le nouveau bestiaire : les animaux terrestres et le dragon.
2. Créer le générateur de monde, pour pouvoir jouer de premières parties.
3. Interactions entre animaux : intelligence, nourriture, herbivores, omnivores, carnivores. Le mode créature complet, jouable.
4. Intégrer les animaux volants et marins.
5. Le mode cellule.

Ajout du même jour : **remettre au niveau les quatre premiers animaux** (poney, crocodile, dromadaire, chimpanzé). À côté des
nouveaux modèles, ils paraissent « beaucoup plus fades ». Même méthode que les définitifs : sculpture d'après artwork, comparaison
côte à côte. Artwork reçu, qui fait foi : `docs/concept-art/18-bestiaire-premiers-animaux.png` (les planches 01 à 08 ne comptent plus
pour ces quatre animaux).

Rappel du même jour : **toutes les pièces restent détachables et mélangeables**, nouveaux animaux compris (« un cerf à tête de
bison », « le corps de dragon avec une tête de chimpanzé »), et **les jonctions doivent rester naturelles**. Contrôle : la galerie
de mélanges (`scenes/Melanges.tscn`), à regarder après chaque nouvel animal.

**Atelier de peinture** : peindre et texturer soi-même sa créature dans la partie création, au-delà d'une texture à cliquer. À
réfléchir puis à prototyper dans le builder.

L'ordre peut changer pour des raisons pratiques ; plusieurs chantiers avancent en parallèle.

## Biomes spéciaux

Aller plus loin que les neuf biomes de base : volcans actifs et coulées de lave, champs de soufre et geysers,
forêt de cristal, terres foudroyées, et d'autres surprises. De la variété et de vrais effets sur la survie,
pas de simples changements de couleur.

### Montagnes creuses

Demande du 28 décembre 2026 : « un biome de montagne avec des cavernes et galeries pleines de champignons luminescents ». Hauts sommets battus par le vent dehors ; dedans, un réseau de galeries et de grandes salles où l'on entre à pied : champignons lumineux, lacs noirs, stalactites, colonnes, bêtes pâles. La lumière vient des champignons seuls. Plusieurs entrées, au moins une salle spectaculaire par massif, un lieu à découvrir au fond, et toujours un chemin pour ressortir. À lancer dès que les biomes volcaniques sont fusionnés, puisqu'ils touchent aux mêmes fichiers.

## Phases

| Phase | Contenu | État |
| --- | --- | --- |
| 1. Cellule | Petits organismes mous dans l'eau, commandes très simples : manger, fuir, grossir. Artwork : `concept-art/17`. Conception : `mode-cellule.md`. | Jouable de bout en bout, sauvegardée, reliée à la phase créature |
| 2. Créature | Choix du milieu (eau, air, terre), création de la bête, repas, points d'ADN, achat de pièces. | Jouable sur terre, dans l'eau et dans l'air : lignée, ADN, nid, vie sauvage, faune et lieux marins. Rythme des âges à régler |
| 3. Civilisation | Seulement quand la phase créature est entièrement jouable et sans bogue. | Plus tard |

### Passage de l'eau à la créature

À la fin de la phase cellule, le joueur choisit où évoluer : **dans l'eau, dans l'air ou sur terre**. Il peut changer
de milieu plus tard.

### Milieux et pièces

Chaque pièce déclare les milieux où elle fonctionne. Une pièce hors de son milieu reste posable mais ne sert à rien, ou
gêne : une patte de cheval ne propulse pas sous l'eau.

| Milieu | Déplacement | Exemples de pièces |
| --- | --- | --- |
| Terre | marche, course, saut, grimpe | pattes, sabots, mains |
| Eau | nage en trois dimensions, plongée, apnée ou branchies | nageoires, queue de poisson, tentacules |
| Air | vol battu, plané, posé | ailes de plumes, ailes de peau |

### Points d'ADN

Se nourrir rapporte des points d'ADN, qui achètent des pièces. À trancher : le barème par aliment, le prix des pièces,
et ce que l'on perd en mourant. Un premier réglage est en jeu (cellule : la mort coûte un quart de l'ADN) ; il reste à valider
en jouant.

## Exploration

Au centre du jeu. Une planète ronde générée par le jeu, neuf biomes, des lieux mystérieux à découvrir, et des secrets
rares : un vaisseau inconnu qui passe et enlève une bête (le Moissonneur), et six secrets, quatre par monde (journal, §52).

## Bestiaire

| Lot | Animaux | Images |
| --- | --- | --- |
| Base | poney, crocodile, dromadaire, chimpanzé | `concept-art/01` à `08` |
| Terrestre (définitif) | aigle, gorille, varan, bouquetin, cerf, ours, rhinocéros, sanglier, dragon, lion, loup, bison | `concept-art/09` à `11` |
| Aviaire (définitif) | corbeau, effraie, faucon pèlerin, vautour, toucan, chauve-souris (roussette) | `concept-art/12` |
| Marin (définitif) | requin blanc, orque, tortue marine, raie manta, poulpe, hippocampe | `concept-art/13` |
| Marin 2 | phoque, narval, requin-marteau, murène, homard, rascasse volante | `concept-art/14` |
| Aliens | dix créatures inventées, voir la liste ci-dessous | `concept-art/15` |
| Aviaire 2 | pélican, flamant rose, serpentaire (messager sagittaire), casoar, ara rouge, albatros | `concept-art/16` |
| Packs suivants | dinosaures, puis science-fiction | voir `spec-poc.md` §10 |

**Pack science-fiction.** Prédateurs et aliens : carapaces, mâchoires multiples, griffes, dards, silhouettes
inquiétantes. Designs originaux, dans l'esprit du genre ; aucun personnage ni créature sous licence.

**Fait :** les dix aliens de la planche 15. Les pièces du coureur à plusieurs yeux se gagnent au contact du Moissonneur.

**Aliens de la planche 15.** De gauche à droite, en haut : échassier à long bec et bois plats ; blindé à écailles
et six pattes ; planeur à ailes de peau et double queue ; coureur bipède à plusieurs yeux ; poisson à fanons et
collerette. En bas : trapu à bouclier frontal et tiges sensorielles ; marcheur à six pattes et sac translucide
sur le dos ; grimpeur à ventouses et queue enroulée ; ver annelé à gueule en étoile, six à huit pattes ; méduse
volante à voile et longs filaments. Ils appellent des corps à **six pattes ou plus**, des yeux multiples, des
matières **translucides** et une créature **sans pattes ni tête distincte**.

### Ce que les nouveaux lots demandaient

Section de conception, gardée pour mémoire : ces lots sont faits.

**Aviaire.** Ailes articulées (bras, avant-bras, main) qui se plient au repos et battent en vol ; rémiges et couvertures
en couches ; ailes de peau tendues entre les doigts (roussette, dragon). Pattes fines à serres, queue en éventail.
Le corps doit pouvoir se tenir sur deux pattes au sol et s'allonger en vol.

**Marin.** Nage par ondulation du corps (requin à l'horizontale, orque et raie à la verticale), nageoires, caudale,
carapace. Deux cas à part : le poulpe, sans squelette, à huit bras souples ; l'hippocampe, dressé, à queue enroulée.

**Types de pièces à créer.** `Aile`, `Nageoire`, `Caudale`, `Carapace`, `Tentacule`. Chacune déclare ses milieux.

**Ordre proposé.** Les 12 animaux terrestres, puis les volants (aile de plumes et aile de peau servent aussi à
l'aigle et au dragon), puis les marins.
