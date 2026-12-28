# L'atelier de peinture

Onglet « Peinture » du builder (touche Tab). Planche : `captures/45-atelier-peinture.jpg`.

## Ce qu'on peut faire

- **Partir d'une robe toute prête** (neuf : Tigre, Zèbre, Panthère, Réticulée, Noir et braise, Vipère, Ossements, Mantelée, Charogne). Un clic habille n'importe quelle bête, mélange compris. Recliquer donne un autre tirage. Les coups de pinceau déjà posés restent par-dessus.
- **Garder sa robe** (« Garder celle-ci ») et la remettre sur une autre bête, coups de pinceau compris. Elle remplace alors toute la peinture ; ce qui vise une pièce que la bête n'a pas est laissé de côté.
- **Poser un motif** parmi quatorze : rayures de tigre ou de zèbre, rosettes, taches, plaques, réticulé, écailles, marbrure, craquelures, dos et ventre, raie d'échine, extrémités, chaussettes, masque facial. Sur toute la bête ou sur une seule pièce, sur la chair, le poil ou la corne. Chaque motif se règle ensuite (écart, épaisseur, descente, force, autre tirage, une ou deux teintes).
- **Verser un pot** sur la bête ou sur une pièce : la cible se montre déjà peinte au survol.
- **Peindre à main levée** : taille, force, bord net, par facettes ou fondu ; un côté ou les deux. Le cercle du pinceau épouse la peau. La vue tourne pendant qu'on peint et passe sous le ventre.
- **Donner un effet** : luisant, lueur, usé, cicatrice (au pinceau).
- **Gommer** : la robe d'origine reparaît, y compris le mélange de robes aux raccords. **Prélever** une teinte : Alt + clic.
- Force, bord, côtés, matières et effets sont repliés sous « Plus de réglages », qui dit lesquels ne sont plus ceux de départ.
- **Annuler et rétablir** (Ctrl+Z, Ctrl+Y), geste par geste, pour la peinture comme pour les pièces.
- **Gérer les couches** : cacher, déplacer, supprimer, recolorer.

En partie, peindre ne coûte pas d'ADN.

## Comment c'est fait

**Des données, pas une image.** La créature porte une pile de couches (`Core/Peinture.cs`), écrite dans sa sauvegarde sous la clé `peinture` : 1 à 3 Ko pour une robe et quelques traits. Une créature sans peinture s'écrit comme avant ; les anciennes sauvegardes se lisent telles quelles.

- *Un coup de pinceau* est une suite de points attachés à la pièce touchée, dans son repère de repos. Il la suit si on la tourne, l'agrandit ou la déplace. Un trait à cheval sur deux pièces est attaché aux deux. Si la pièce est remplacée, le trait est ramené aux proportions de la nouvelle ; si l'ancienne revient, il revient exact. Une pièce retirée laisse sa peinture en attente ; un détail (œil, corne, accessoire) emporte la sienne.
- *Un motif* n'est qu'un nom et des réglages. Il est recalculé sur l'anatomie de la bête entière (`Gabarit.cs`, `Motifs.cs`) : long du corps de la queue au museau, dos et ventre, long des membres, yeux. Une rayure passe donc de l'encolure de l'un à l'épaule de l'autre sans rupture.

**Le rendu** (`Toile.cs`, `peinture.gdshaderinc`). Chaque facette reçoit un semis de points ; deux petites images rangent leur teinte, leur couverture et leur distance au bord. Le shader retrouve le bord entre les points et le coupe en ligne droite : la peinture a des arêtes franches, comme une facette de plus. Le lissage de ce bord se mesure en travers de la frontière : il reste net sur les longues facettes des membranes. La peau luisante est humide plutôt que vernie : le reflet se casse d'une facette à l'autre et la teinte s'assombrit. Le maillage n'est jamais retouché, seules ces images changent. La peinture vient après le mélange des robes (`Robes.cs`).

**Les robes gardées** (`Core/MesRobes.cs`) sont les mêmes couches, une robe par fichier dans `user://robes`. Garder ne remplace jamais une robe du même nom.

**Dans le jeu.** Tout passe par `CreatureAssembler.Build` : monde, titre, piste d'essai et bêtes sauvages affichent la peinture sans rien changer chez eux. L'empreinte de la peinture entre dans la clé des peaux partagées.

**Indifférent aux modèles.** Rien ne dépend d'une pièce ni d'un animal précis. L'aigle, le lion, le gorille, l'ours, le rhinocéros et le sanglier, arrivés après coup, se sont peints sans une ligne de plus.

**Les bêtes sauvages** (`World/RobesSauvages.cs`). Chaque espèce tire sa robe avec la planète, toujours la même pour une graine : tons du sol et du pelage du pays, ventre plus clair, une marque à la fois choisie dans la table du biome. Une bête pure et chez elle garde souvent sa robe d'origine. Les prédateurs sont plus sombres et portent parfois un crâne, des membres de suie, des plaies ou une gueule brunie. Quand l'étrangeté monte, les teintes dérivent (toujours sombres et ternes), les robes se cumulent ou s'inversent, et quelques-unes luisent. Ce sont des couches ordinaires, calculées en tâche de fond avec la peau, sur un semis trois fois plus léger que celui du joueur.

## Vérifier

- `godot --headless --path . res://scenes/Builder.tscn -- --essai-peinture` : 30 contrôles (peindre, annuler, changer et agrandir une pièce, sauver, recharger, comparer). Avec un affichage et `--vues=dossier`, une dizaine d'images de l'atelier et du monde.
- `res://scenes/Peintures.tscn -- "--liste=cerf@Tigre,dragon+tete:chimpanze@Vipère" --out=dossier` : galerie de bêtes peintes.
- `res://scenes/Peintures.tscn -- --planete=7 --etrangete=0.8 --out=dossier` : les espèces sauvages d'une planète ; avec `--mesure`, le coût de leurs robes étape par étape.
- `res://scenes/World.tscn -- --planete=7 --essai --vie --volet=robes --vues=dossier` : les mêmes dans leur pays.

## Limites

- Les mèches du pelage ne sont pas symétriques : un trait reflété diffère un peu dans la fourrure.
- Pendant qu'on tourne une pièce, la peinture est simplifiée à une teinte par facette et les cornes peintes reprennent leur couleur ; tout revient au relâchement.
- Sur une pièce très différente de l'ancienne, un trait à main levée tombe au bon endroit mais change de forme et d'étendue.
- 400 couches et 24 000 points au plus par créature.
- Chaque bête peinte garde environ 1,5 Mo d'images ; les bêtes identiques les partagent.
- La fluidité n'a été mesurée que sans carte graphique : 6 à 27 ms de calcul par image pour un long trait sur le dragon, machine chargée.

## Suites possibles

1. Camouflage : comparer la robe au biome et réduire la distance de repérage.
2. Tampons à main levée (une rosette, une main, une balafre).
3. Donner une image à chaque robe, à la place de ses trois teintes.
