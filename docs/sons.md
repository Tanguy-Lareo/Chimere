# Les sons de Chimère

Tout est synthétisé par le projet lui-même (`tools/son/`, Python, numpy et scipy). Aucun enregistrement, aucun échantillon
téléchargé : les sons sont libres comme le reste du dépôt.

## Refaire les sons

```
python3 -m venv .venv && .venv/bin/pip install -r tools/son/requirements.txt     # ffmpeg avec libvorbis est requis
.venv/bin/python tools/son/faire.py                    # tout (une dizaine de minutes, COEURS=4 pour aller plus vite)
.venv/bin/python tools/son/faire.py voix/loup pas/     # seulement ce qui commence ainsi
.venv/bin/python tools/son/faire.py --mesure           # relire et contrôler les fichiers écrits
godot --headless --path game --import
godot --headless --path game res://scenes/Son.tscn -- --out=/tmp/greffes --greffes=coureur+loup     # contrôle dans le moteur, voix mêlées en .wav
.venv/bin/python tools/son/apercu.py /tmp/greffes      # le montage d'écoute
```

Chaque son a sa graine, tirée de son nom : refaire donne le même résultat. La mesure échoue si un fichier sature, porte une
composante continue, s'arrête net, fait une marche au raccord d'une boucle, ou si deux variantes d'un même son sont trop inégales.

## Ce qu'il y a dans `game/sons/`

| Dossier | Contenu |
|---|---|
| `voix/` | 25 familles de voix × 5 cris (appel 3, menace 4, douleur 4, mort 2, réponse 3 variantes) |
| `pas/` | 5 extrémités (sabot, patte, griffe, pied, ventouse) × 6 sols (herbe, sable, neige, roche, boue, eau) × 4 |
| `corps/` | souffle, mastication (herbe, chair, fruit), boire, morsure, cornes, griffes, coup reçu, chute, élan, ailes de plume et de peau, envol, brasse, ondulation, plongée, surface, retombée, bulles, échouage, reptation, jet d'eau, étreinte |
| `ambiance/` | nappes en boucle stéréo, de durées différentes pour ne jamais se répéter ensemble ; lave et geysers en mono, posés dans le monde ; `moisson` et `faisceau` pour le visiteur |
| `loin/` | bruits isolés tirés au hasard autour de la bête, le tonnerre, le faisceau qui s'ouvre et se ferme |
| `interface/` | poser, retirer, tourner, refuser, boutons, survol, curseurs, ADN, découverte, âge |
| `musique/` | fragments assemblés par le jeu : nappe, phrase, nuit, lieu, mort, titre ; coup, tenue, raclure pour le danger |
| `cellule/` | nage, élan, bouchées, morsures, attaque subie, suceuse, toxine, mue, géantes, palier, mort, division, sortie de l'eau |

## Comment une bête trouve sa voix

- **La tête** choisit le timbre et la façon de crier.
- **Le cou** (ou le corps, si le cou vient du même animal que la tête) donne la gorge : hauteur, grain, rugosité.
- **La taille réglée** (molette de l'atelier, 0,4 à 3) transpose et change la force, la tête d'abord : tête ×3, un tiers plus grave
  et 4 dB plus forte ; tout ×3, une octave plus grave ; pattes gonflées, aucun effet.
- **Le poids** (à tailles de modèle) transpose : une bête deux fois plus lourde que l'animal dont vient sa gorge est plus grave, et porte plus loin.
- Quand tête et gorge viennent de deux animaux, le jeu calcule une **greffe** (`Greffe.cs`) : trame par trame, le son de la gorge
  reçoit la forme spectrale du cri de la tête. Il en sort une seule voix, pas deux bêtes superposées. Le calcul se fait en tâche
  de fond quand la bête paraît ; s'il n'est pas fini au premier cri, la voix de la tête sert en attendant.
- **Ajouter un animal** : une ligne dans la table `Familles` de `game/src/Son/Voix.cs`. Sans elle, il est rangé d'après ses
  pièces (nageoire, ailes, posture, régime). Pour ses pas, voir les listes en tête de `Bruiteur.cs`.

## Le Moissonneur

Son arrivée ne s'entend pas : c'est le reste qui s'arrête. Insectes, bruits isolés, cris et mâchoires se taisent dès que l'ombre
vient, le vent suit. Reste un infragrave entre 27 et 90 Hz, à peine perceptible (de petits haut-parleurs ne le rendront pas). Le faisceau
s'ouvre et se ferme dans un bruit d'os et de pierre. Après lui, le vent revient en une quinzaine de secondes, le vivant en une cinquantaine.
Réglages : `SonsLieux.Visite` et `Reste`.

## La musique

Aucun morceau : des fragments accordés sur un même mode grave, superposés au hasard. Les règles, vérifiées sur douze heures simulées
par `Son.tscn` :

- au moins 45 s de vide entre deux événements ; seule la mort coupe la parole, et une chasse peut assombrir ce qui jouait déjà ;
- en exploration, de deux à cinq minutes de silence entre deux pièces ;
- un fragment long ne revient pas avant sept minutes ;
- le danger est semé coup par coup, plus serré quand la menace grandit, et ne reprend jamais la même mesure ;
- rien quand le Moissonneur est là.

Le jeu n'a pas de cycle du jour : la musique de « nuit » suit l'obscurité réelle (force du soleil, ciel lourd), donc surtout les
champignons, le marais et les terres foudroyées. Tout se règle en tête de `Musique.cs` ; l'intensité du danger vient de `SonsMonde.Humeur`.

## La cellule

Tout est entendu de l'intérieur du corps : presque rien au-dessus de 3 kHz, une nappe liquide, des membranes qui se tendent et cèdent.
L'oreille s'ouvre un peu à chaque palier ; au dernier, on devine le ressac. Une géante se signale par une poussée grave, puis par le
battement de ses cils tant qu'elle est proche. Pas de musique. Réglages : `SonsCellule.cs`, qui lit le jeu sans rien y écrire.

## Coût

`Son.tscn -- --cout` mesure le mixage à vitesse normale. Relevé sur une machine chargée : 2 % d'un cœur dans une scène ordinaire
(5 nappes, 5 sons), 4 % dans une scène chargée, 7 % quand tout joue à la fois.

## Dans le code

| Fichier | Rôle |
|---|---|
| `Son/Sons.cs` | autoload : bus, volumes (gardés dans `user://son.cfg`), réserve de 30 lecteurs 3D ; un cri passe devant un pas |
| `Son/Voix.cs`, `Son/Greffe.cs` | la voix d'une bête |
| `Son/Bruiteur.cs` | les bruits d'un corps : pas, réception, ailes, nage, bouche, souffle |
| `Son/SonsMonde.cs` | écoute le joueur et les bêtes sauvages, décide quand elles crient |
| `Son/SonsLieux.cs` | nappes par biome, altitude, rivage, sous l'eau, vol ; foudre, geysers, lave |
| `Son/SonsInterface.cs` | tout bouton et tout curseur sonne de lui-même (méta « muet » pour l'en empêcher) ; pièces de l'atelier |
| `Son/SonsCellule.cs` | la phase cellule |
| `Son/Musique.cs` | décide quand jouer, et surtout quand se taire |
| `Son/ReglagesSon.cs` | les curseurs de volume de la pause |

Pour jouer un son d'ailleurs : `Sons.Moi?.Joue("corps/chute", position)` dans le monde, `Sons.Moi?.Plat("interface/…")` sans lieu.

## Montage d'écoute

`docs/sons-apercu.ogg`, au casque de préférence.

| Instant | On entend |
|---|---|
| 0:00.0 | le coureur : appel, menace, mort |
| 0:07.7 | voix mêlée, tête de coureur, corps de loup : appel |
| 0:10.4 | le poulpe : appel, puis ses bras sur la roche et dans la boue, reptation, jet d'eau, étreinte |
| 0:17.0 | le Moissonneur : la plaine vit, se tait ; infragrave ; le faisceau s'ouvre, tient, se ferme ; le vent revient |
| 0:34.0 | atelier : poser un os, une peau, tourner, retirer, refuser ; bouton |
| 0:37.6 | ADN gagné, puis changement d'âge |
| 0:44.6 | musique, exploration : une phrase, une nappe dessous |
| 0:57.6 | musique, le danger monte, puis la mort |

`docs/sons-cellule.ogg` (`apercu.py cellule`), une minute de vie de cellule :

| Instant | On entend |
|---|---|
| 0:00.0 | la goutte : nage, algues broutées, avalées, un grain d'ADN |
| 0:08.5 | élan, morsure, une proie éclate |
| 0:14.0 | une suceuse s'accroche et boit |
| 0:19.5 | une géante approche, se jette ; attaque subie ; décharge de toxine |
| 0:32.0 | s'enfermer, faire pousser un organite |
| 0:37.5 | changement de palier |
| 0:44.5 | mort, puis division |
| 0:54.5 | sortir de l'eau : phase suivante |

## À valider à l'oreille

Ces sons ont été réglés sans les entendre : spectrogrammes regardés un à un, comparés à ce qu'on sait des vrais cris, et mesures.
Cela garantit l'absence de défauts techniques, pas l'émotion. À écouter en priorité :

1. les **voix mêlées** : une seule bête, ou un effet électronique ?
2. le hurlement du loup, le hennissement et le brame : ce sont les cris que l'oreille connaît, donc les plus difficiles ;
3. l'équilibre entre pas, voix et ambiance pendant une vraie partie (les niveaux relatifs sont dans `Bruiteur.cs` et `SonsLieux.cs`) ;
4. la fréquence des cris et des bruits isolés : le silence doit dominer ;
5. le **coureur** : inquiétant, ou ridicule ?
6. la **musique** : corde, os soufflé et métal tiennent-ils comme matières, ou sonnent-ils comme un synthétiseur ?
7. les boutons : assez discrets après cent clics ?
8. la **cellule** : reste-t-elle lisible sur de petits haut-parleurs ? L'essentiel est grave.
