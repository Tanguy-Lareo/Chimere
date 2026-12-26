# Journal d'avancement

Quelques jalons, avec captures dans `docs/captures/`.

## 1. Socle, premiers modèles, marche procédurale

- Spec du POC (`docs/spec-poc.md`), projet Godot 4.5.1 .NET dans `game/`.
- Socle : fiches `.tres`, registre qui scanne `game/parts/`, validateur, assemblage sur ancres avec
  paires en miroir, stats, sauvegarde JSON.
- 39 modèles `.glb` générés par scripts Blender (`tools/blender/`), premier jet.
- Marche procédurale par IK : posture résolue d'après la longueur des pattes, pas par diagonales.
  Des chimères tirées au hasard marchent sur terrain bosselé sans animation préfabriquée.

À corriger : silhouettes trop grêles et hérissées par rapport aux images de référence 07 et 08.

## 2. Builder et modèles repris

- Builder intégré : pastilles d'ancre, vignettes 3D des pièces, stats en direct, surcharge, teintes,
  motifs de peau, sauvegarde et chargement.
- Modèles repris en deux passes pour se rapprocher des images 07 et 08 : masses musculaires fondues
  puis facettées (`tools/blender/sculpt.py`), têtes refaites, mains et pieds dessinés.

![](captures/03-builder.png)
![](captures/02-animaux-sculptes.png)

## 3. Île jouable et parcours complet

- Île procédurale à quatre zones (prairie rousse, marais noir, désert, bosquet noueux), décor généré
  par code (arbres morts, rochers, roseaux, ossements, orgues basaltiques), ciel lourd, brume, eau noire.
- Joueur : marche, sprint, saut, nage, grimpe ; caméra à la troisième personne ; pause.
- Survie (faim, soif, endurance), nourriture selon la bouche, fruits selon la portée, mort et renaissance.
- Essais automatiques : `--essai` dans le monde (5 créatures, 0 échec) et `scenes/E2E.tscn`
  (builder → Explorer → monde → retour au builder, 0 échec).
- Non vérifié : la fluidité sur un vrai GPU et le confort souris/caméra (pas de GPU ni de joueur
  humain côté agent).

![](captures/04-monde-prairie.png)
![](captures/05-monde-marais.png)
![](captures/06-monde-bosquet.png)
![](captures/07-monde-desert.png)

## 4. Raccords entre pièces masqués

Les pièces sont des volumes rigides qui s'interpénètrent : la jonction se voyait comme une arête
franche. Le shader de peau reçoit maintenant la position des articulations (épaules, hanches, cou,
tête, queue, genoux, chevilles) et, autour de chacune, fond la normale d'éclairage et la teinte des
deux pièces vers une même valeur. Les deux côtés du raccord sont ombrés comme une seule masse ; les
facettes restent ailleurs. Réglages : `joint_blend` dans `shaders/peau.gdshader`, rayons dans
`CreatureAssembler.AddJoint`.

Avant / après :

![](captures/08-raccords-avant-apres.png)

Limite : c'est l'ombrage qui est fondu, pas la géométrie ; en silhouette, un ressaut entre deux
pièces d'épaisseurs très différentes reste visible.
