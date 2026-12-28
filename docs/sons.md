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
godot --headless --path game res://scenes/Son.tscn -- --out=/tmp/greffes     # contrôle dans le moteur, voix mêlées en .wav
.venv/bin/python tools/son/apercu.py /tmp/greffes      # le montage d'écoute
```

Chaque son a sa graine, tirée de son nom : refaire donne le même résultat. La mesure échoue si un fichier sature, porte une
composante continue, s'arrête net, fait une marche au raccord d'une boucle, ou si deux variantes d'un même son sont trop inégales.

## Ce qu'il y a dans `game/sons/`

| Dossier | Contenu |
|---|---|
| `voix/` | 23 familles de voix × 5 cris (appel 3, menace 4, douleur 4, mort 2, réponse 3 variantes) |
| `pas/` | 4 extrémités (sabot, patte, griffe, pied) × 6 sols (herbe, sable, neige, roche, boue, eau) × 4 |
| `corps/` | souffle, mastication (herbe, chair, fruit), boire, morsure, cornes, griffes, coup reçu, chute, élan, ailes de plume et de peau, envol, brasse, ondulation, plongée, surface, retombée, bulles, échouage |
| `ambiance/` | nappes en boucle stéréo, de durées différentes pour ne jamais se répéter ensemble ; lave et geysers en mono, posés dans le monde |
| `loin/` | bruits isolés tirés au hasard autour de la bête, et le tonnerre |

## Comment une bête trouve sa voix

- **La tête** choisit le timbre et la façon de crier.
- **Le cou** (ou le corps, si le cou vient du même animal que la tête) donne la gorge : hauteur, grain, rugosité.
- **Le poids** transpose : une bête deux fois plus lourde que l'animal dont vient sa gorge est plus grave, et porte plus loin.
- Quand tête et gorge viennent de deux animaux, le jeu calcule une **greffe** (`Greffe.cs`) : trame par trame, le son de la gorge
  reçoit la forme spectrale du cri de la tête. Il en sort une seule voix, pas deux bêtes superposées. Le calcul se fait en tâche
  de fond quand la bête paraît ; s'il n'est pas fini au premier cri, la voix de la tête sert en attendant.
- **Ajouter un animal** : une ligne dans la table `Familles` de `game/src/Son/Voix.cs`. Sans elle, il est rangé d'après ses
  pièces (nageoire, ailes, posture, régime). Pour ses pas, voir les listes en tête de `Bruiteur.cs`.

## Dans le code

| Fichier | Rôle |
|---|---|
| `Son/Sons.cs` | autoload : bus, volumes (gardés dans `user://son.cfg`), réserve de 30 lecteurs 3D ; un cri passe devant un pas |
| `Son/Voix.cs`, `Son/Greffe.cs` | la voix d'une bête |
| `Son/Bruiteur.cs` | les bruits d'un corps : pas, réception, ailes, nage, bouche, souffle |
| `Son/SonsMonde.cs` | écoute le joueur et les bêtes sauvages, décide quand elles crient |
| `Son/SonsLieux.cs` | nappes par biome, altitude, rivage, sous l'eau, vol ; foudre, geysers, lave |
| `Son/ReglagesSon.cs` | les curseurs de volume de la pause |

Pour jouer un son d'ailleurs : `Sons.Moi?.Joue("corps/chute", position)` dans le monde, `Sons.Moi?.Plat("interface/…")` sans lieu.

## Montage d'écoute

`docs/sons-apercu.ogg`, au casque de préférence.

| Instant | On entend |
|---|---|
| 0:00.0 | voix pures, cri d'appel : loup, lion, cerf, poney |
| 0:12.3 | menaces : ours, crocodile, vautour, orque |
| 0:17.5 | voix mêlée, tête de crocodile, corps de dromadaire : appel, puis menace |
| 0:20.4 | voix mêlée, tête d'aigle, corps de lion : appel, puis menace |
| 0:23.7 | voix mêlée, tête de cerf, corps de loup : appel, puis menace |
| 0:26.8 | voix mêlée, tête d'orque, corps de corbeau : appel, puis menace |
| 0:29.4 | même appel de bison : léger, normal, énorme |
| 0:37.8 | pas : sabot sur roche, patte sur neige, pied dans la boue, griffe dans l'eau |
| 0:43.4 | combat : élan, morsure, coup reçu, douleur, mort, chute |
| 0:47.6 | bosquet, une branche casse |
| 0:53.1 | marais, le butor |
| 0:58.6 | neige, la glace travaille |
| 1:03.6 | caverne de champignons |
| 1:08.6 | cristal |
| 1:13.6 | terres foudroyées : la foudre tombe tout près |
| 1:20.1 | rivage, puis sous l'eau avec une plainte lointaine |

## À valider à l'oreille

Ces sons ont été réglés sans les entendre : spectrogrammes regardés un à un, comparés à ce qu'on sait des vrais cris, et mesures.
Cela garantit l'absence de défauts techniques, pas l'émotion. À écouter en priorité :

1. les **voix mêlées** : une seule bête, ou un effet électronique ?
2. le hurlement du loup, le hennissement et le brame : ce sont les cris que l'oreille connaît, donc les plus difficiles ;
3. l'équilibre entre pas, voix et ambiance pendant une vraie partie (les niveaux relatifs sont dans `Bruiteur.cs` et `SonsLieux.cs`) ;
4. la fréquence des cris et des bruits isolés : le silence doit dominer.
