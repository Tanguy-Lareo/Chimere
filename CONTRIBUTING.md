# Contribuer à Chimère

Chimère vise l'open source gratuit. **La licence n'est pas encore choisie** : d'ici là, ouvrez une discussion avant un gros travail.

## L'esprit du jeu

- Sombre, inquiétant, nature hostile. Pas mignon.
- Naturaliste dans les membres, totalement libre dans les mélanges : un zèbre-gorille doit pouvoir exister, et marcher.
- [`docs/pre-spec.md`](docs/pre-spec.md) fait foi pour le périmètre du POC, les images de `docs/concept-art/` pour le style.
- Designs originaux seulement : aucun nom, modèle ou son repris d'une œuvre existante.

## Par où commencer

| Envie | Où regarder |
| --- | --- |
| Sculpter un animal | [`docs/guide-modeles.md`](docs/guide-modeles.md), exemple complet dans `tools/blender/loup.py`. Aucun code de jeu à écrire. |
| Fabriquer un son | [`docs/sons.md`](docs/sons.md), `tools/son/` |
| Assemblage, peau, marche, vol, nage | `game/src/Creature/` |
| Planètes, faune, dangers, lieux | `game/src/World/` |
| Atelier de création, peinture | `game/src/Builder/` |
| Phase cellule | `game/src/Cellule/`, [`docs/mode-cellule.md`](docs/mode-cellule.md) |
| Savoir ce qui a déjà été essayé | [`docs/journal.md`](docs/journal.md), y compris les défauts connus |

## Règles à connaître avant de coder

- **Tout se mélange.** Une capacité appartient à une pièce, jamais à un animal : une aile vole sur un lion, un corps de pélican
  flotte sous une tête de loup. Un `if (espece == …)` est presque toujours une erreur.
- **Tout se redimensionne**, y compris jusqu'à l'absurde. Testez vos pièces petites, énormes, et sur le corps de quelqu'un d'autre.
- **Un seul fil parle au moteur.** Appeler Godot depuis une tâche de fond bloque ou fait planter le jeu ; les calculs, eux, peuvent y aller.
- La créature regarde vers +Z. Une planète est une vraie sphère : « en haut » dépend de l'endroit où l'on est.
- La nappe d'eau n'écrit pas la profondeur : un effet transparent placé sous l'eau demande `RenderPriority` ≥ 8.
- Pas de `return` dans `fragment()`.

## Vérifier avant de proposer

Depuis `game/`, après `dotnet build` et `godot --headless --import` :

| Commande | Ce qu'elle vérifie |
| --- | --- |
| `godot --headless --path . -- --validate-parts` | les fiches de toutes les pièces |
| `python3 ../tools/blender/verify_glb.py` | les modèles exportés |
| `godot --headless --fixed-fps 60 res://scenes/Banc.tscn -- --suite` | la démarche de chaque animal et de nombreux mélanges |
| `godot --headless --fixed-fps 30 res://scenes/E2E.tscn` | une partie jouée au clavier et à la souris |
| `godot --headless --fixed-fps 60 res://scenes/World.tscn -- --planete=7 --essai --creature=loup` | une planète : sols, dangers, vol, nage, lieux |
| la même avec `--essai --vie` | la vie sauvage : chasse, alliances, menaces |

Chacune finit par un nombre de défauts ou d'échecs : il doit être à zéro. Un défaut que vous ne savez pas corriger se signale,
il ne se cache pas.

Les chiffres ne suffisent pas : **regardez le résultat**. Pour un animal, joignez la comparaison avec son artwork
(`tools/planche_modele.py`) et quelques mélanges vus de près aux jonctions.
