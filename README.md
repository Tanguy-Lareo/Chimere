# Chimère

Jeu de créatures hybrides low poly : on assemble des pièces d'animaux, puis on joue sa chimère.
Ton : sombre et hostile, pas mignon.

- [Pré-spec du POC](docs/pre-spec.md)
- [Spec du POC](docs/spec-poc.md)
- [Feuille de route](docs/feuille-de-route.md)
- [Mode cellule](docs/mode-cellule.md)
- [Guide des modèles 3D](docs/guide-modeles.md)
- [Les sons](docs/sons.md)
- [Journal d'avancement](docs/journal.md)
- [Contribuer](CONTRIBUTING.md)
- Concept arts : `docs/concept-art/`

Les concept arts donnent l'intention visuelle. En cas d'écart, la pré-spec fait foi
(certaines images montrent des animaux ou des pièces hors POC).

| Image | Sujet |
| --- | --- |
| ![](docs/concept-art/01-planche-pieces.png) | Découpage des pièces et ancres |
| ![](docs/concept-art/02-gameplay-monde.png) | Vue en jeu |
| ![](docs/concept-art/03-builder.png) | Builder |
| ![](docs/concept-art/04-ile.png) | Île |
| ![](docs/concept-art/05-chimeres.png) | Exemples de chimères |
| ![](docs/concept-art/06-ambiance.png) | Ambiance |
| ![](docs/concept-art/07-ambiance-sombre-plaine.png) | Direction artistique : plaine sombre |
| ![](docs/concept-art/08-ambiance-sombre-marais.png) | Direction artistique : marais |

## Jouer

Rien à installer : ouvrir l'archive `Chimere-windows.zip` (ou `linux`, `macos`), puis lancer `Chimere.exe`. Windows prévient que le jeu n'est pas
signé : « Informations complémentaires », « Exécuter quand même ». Si c'est lent : Réglages, qualité basse. Tout le reste est dans `LISEZ-MOI.txt`.

Ces archives ne sont pas dans le dépôt. Les fabriquer, avec les outils ci-dessous : `python3 tools/exporter.py` (résultat dans `dist/`).

## Développer

Il faut **Godot 4.5.1 .NET** (la version « .NET », pas la standard) et le **SDK .NET 8**.

1. Ouvrir `game/project.godot` dans Godot ; laisser l'import se terminer.
2. Compiler (bouton marteau, ou `dotnet build` dans `game/`).
3. Lancer (F5) : on arrive sur l'écran titre.

| Choix | Ce qu'il lance |
| --- | --- |
| Reprendre | la dernière lignée, là où on l'a laissée |
| Nouvelle lignée | la phase cellule, puis le choix d'un monde et la naissance de la créature |
| Naître sur la terre ferme | le choix d'un monde tout de suite, sans la cellule |
| Atelier libre | l'atelier sans limite d'ADN, avec l'île de test |

Pendant une partie : C appelle les bêtes, N montre le nid (ou fait évoluer la créature quand on y est).

Commandes dans le monde : ZQSD / WASD, souris = caméra, Maj = sprint, Espace = saut (deux fois : vol, si la bête a des ailes ; Ctrl pour piquer), dans l’eau Ctrl = plonger et Espace = remonter, E = manger / boire, clic gauche ou F = attaquer, X = menacer, Échap = pause.

## Contenu et outils

- Pièces : `game/parts/<animal>/<id>.glb` + `<id>.tres`. Ajouter une pièce ne demande aucun code.
- Régénérer les modèles : `blender -t 1 -b --python tools/blender/generate_all.py -- --no-render` (le Python de Blender doit avoir numpy : `apt install python3-numpy`)
- Régénérer les fiches (stats) : `python3 tools/gen_fiches.py`
- Valider les pièces : `godot --headless --path game -- --validate-parts`
- Banc de marche : `godot --headless --fixed-fps 60 --path game res://scenes/Banc.tscn -- --suite` (dans le jeu : bouton « Tester la marche » du builder)
- Partie jouée et filmée automatiquement (vrais événements clavier et souris) : `godot --fixed-fps 30 --resolution 1280x720 --path game res://scenes/Partie.tscn -- --out=/dossier` (une image JPG par image de vidéo ; en `--headless` sans `--out`, simple répétition en quelques secondes)
- Scène de test de la marche : `godot --path game res://scenes/Dev.tscn -- --mode=walk` (modes `lineup`, `walk`, `mix`, `legs`)
