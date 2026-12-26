# Journal d'avancement

Quelques jalons, avec captures dans `docs/captures/`.

## 1. Socle, premiers modèles, marche procédurale

- Spec du POC (`docs/spec-poc.md`), projet Godot 4.5.1 .NET dans `game/`.
- Socle : fiches `.tres`, registre qui scanne `game/parts/`, validateur, assemblage sur ancres avec
  paires en miroir, stats, sauvegarde JSON.
- 39 modèles `.glb` générés par scripts Blender (`tools/blender/`), premier jet.
- Marche procédurale par IK : posture résolue d'après la longueur des pattes, pas par diagonales.
  Des chimères tirées au hasard marchent sur terrain bosselé sans animation préfabriquée.

![](captures/01-premieres-chimeres-en-marche.png)

À corriger : silhouettes trop grêles et hérissées par rapport aux images de référence 07 et 08.

## 2. Builder et modèles repris

- Builder intégré : pastilles d'ancre, vignettes 3D des pièces, stats en direct, surcharge, teintes,
  motifs de peau, sauvegarde et chargement.
- Modèles repris en deux passes pour se rapprocher des images 07 et 08 : masses musculaires fondues
  puis facettées (`tools/blender/sculpt.py`), têtes refaites, mains et pieds dessinés.

![](captures/builder-pose-piece.png)
![](captures/02-animaux-sculptes.png)
