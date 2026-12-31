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

Le fondu d'ombrage seul restait trop discret. Deuxième étape : la géométrie elle-même est fondue
(`src/Creature/SeamFuser.cs`). À l'assemblage, autour de chaque jonction (pièce/parent, genou,
cheville, segments de queue), les facettes proches sont subdivisées et leurs sommets poussés vers
l'extérieur comme dans une union lissée : la pièce fille s'évase dans sa parente, le creux devient
un congé. Coût mesuré : environ 100 ms par créature, une seule fois à l'assemblage. La capture
ci-dessus montre l'avant (à gauche) et l'après (à droite).

Limites : la bosse reste posée sur le dos par une ligne nette (la fondre créait un surplomb) ; il
reste des arêtes aux genoux et aux jarrets ; le calcul est fait en pose de repos, donc un membre
très plié en mouvement peut laisser voir le bord de son évasement.

## 5. Peaux par animal

Le builder propose une peau par animal, à choisir librement quelle que soit la chimère : Cheval
(robe rase, léger lustre), Dromadaire (laine courte en touffes mates), Chimpanzé (poil long et
sombre), Crocodile (écailles en plaques), plus Cuir (peau nue). Choisir une peau applique sa teinte
naturelle ; la palette permet ensuite de la changer. Un animal pur chargé depuis « Créature
entière » porte sa propre peau. Ce sont des motifs procéduraux simples du shader de peau, sans
image de texture. Les anciennes sauvegardes (`ecailles`, `pelage`, `uni`, `taches`) sont relues.

![](captures/09-peaux-par-animal.png)

## 6. Bras, jambes, mains, pieds et pelage

- Le pied n'est plus soudé au membre : deux nouveaux emplacements « Extrémités avant / arrière »
  reçoivent sabots, pieds ou mains. Un membre peut rester sans extrémité.
- Catégories : jambe ou bras pour les membres, pied ou main pour les extrémités (dans le jeu de
  base, le bras et la main viennent du chimpanzé).
- Case « Posé au sol » par paire de membres : cochée, le membre marche ; décochée, il est porté,
  replié au-dessus du sol, et balance avec l'allure. Il faut au moins une paire posée pour
  explorer : les bipèdes sont possibles.
- Les anciennes sauvegardes sont relues : chaque membre y retrouve son extrémité d'origine.
- Pelage : brins couchés avec relief sur les peaux Cheval, Chimpanzé et Dromadaire.
- Vérifié : validateur (48 pièces, 0 erreur), `--essai` (poney, mélange, chimpanzé : 0 échec),
  E2E (0 échec). Non vérifié : un bipède dans le monde (les essais automatiques ne couvrent que
  des quadrupèdes) et le pelage sur un vrai GPU.

![](captures/10-bras-mains-bipedes.png)
![](captures/11-pelage.png)

## 7. Colonne vertébrale, anneaux, yeux libres et banc de marche

- **Colonne** : quatre vertèbres dans le corps, à tirer à la souris (corps sélectionné), ou boutons
  « Voûté », « Droit », « Dressé ». Le maillage se plie, et tout ce qui est accroché suit.
- **Anneaux** : chaque pièce posée s'oriente avec trois anneaux (incliner, tourner, pencher).
- **Yeux** : à glisser sur la tête, le cou ou le corps ; œil unique au milieu ; taille jusqu'à 300 %.
  Une bouche sans yeux est valide.
- **Banc de marche** : bouton « Tester la marche » dans le builder, ou en ligne de commande
  (`Banc.tscn -- --suite`, quelques secondes pour 23 créatures).
- **Marche refaite** : au premier passage, le banc relevait 43 défauts sur les 11 créatures
  d'exemple (surtout des pieds décollés en montée et en course). La marche est maintenant réglée par
  une horloge de foulée ; le banc n'en relève plus. La mesure d'enfoncement a été précisée au
  passage : dépasser de quelques millimètres le nez d'une marche ne compte plus.
- Corrigé aussi : le bouton « Explorer » coupé dans la barre du bas, et un plantage intermittent à la
  fermeture du monde (requêtes de rayon jamais libérées).
- Vérifié : validateur, essais dans le monde pour 8 créatures dont 3 bipèdes, E2E, et les gestes du
  builder rejoués avec de vrais événements souris (`Builder.tscn -- --gestes=/dossier`) : 0 échec.

Limites : sur 40 chimères tirées au sort (`--hasard=40`), 4 gardent un défaut (ventre bas qui
frotte de 3 à 10 cm sur les bosses, un pied dans une marche, une montée à 9 % d'appuis décollés).
La colonne ne bouge pas pendant la marche. Rien n'a été vu sur un vrai GPU.

![](captures/12-colonne-anneaux-marche.png)

## 8. Têtes et corps plus lisses, plus finis

Retour : sur les illustrations, les têtes et les corps paraissent plus finis et plus lisses.

- **Facettes** : la décimation laissait des éclats longs et des arêtes hachées. Les formes sont maintenant
  remaillées (`tools/blender/remesh.py`) en triangles réguliers, plus fins là où la forme est serrée.
  Environ 1,7 fois plus de triangles, et des muscles fondus sans marche.
- **Têtes** : poney et chimpanzé resculptés ; toupet du poney sur la tête, joues poilues du chimpanzé.
- **Yeux** : globe lisse, iris, pupille (fendue pour le crocodile), éclat, paupières en amande.
- **Tons** : ventre du crocodile, museau et bas de jambes du poney, visage, mains et oreilles du
  chimpanzé ont une seconde teinte ; les crins sont sombres. Tout découle de la peau et de la teinte
  choisies dans le builder.
- **Pelage** : toujours là, mais bien plus fin ; il ne casse plus la forme.
- **Raccords** : les deux pièces montent presque autant l'une vers l'autre, la lèvre a presque disparu.
- **Pièces à part** : l'essai de bout en bout retire chaque pièce une par une sur les 4 animaux et
  vérifie que rien d'autre ne part avec (sauf ce qu'elle porte : pied d'une jambe, bouche d'une tête).
  Font partie d'une autre pièce : dents (tête et bouche), crinière d'encolure (cou), toupet (tête).

Vérifié : validateur, banc de marche (23 créatures, 0 défaut), essais dans le monde (8 créatures), E2E,
gestes du builder : 0 échec. Assemblage d'une créature : 120 à 240 ms (100 ms avant). Rien n'a été vu
sur un vrai GPU.

![](captures/13-modeles-lisses-avant-apres.png)

## 9. Facettes simples, cornes et accessoires, assemblage plus rapide

Retours : les illustrations ont des polygones plus simples et un côté un peu cartoon ; oreilles et cornes
dans une même catégorie, posables comme les yeux et en plusieurs exemplaires ; accessoires ; et
pourquoi l'assemblage était-il devenu plus lent ?

- **Style** : la section 8 allait dans le mauvais sens (plus de triangles). Les modèles en ont maintenant
  environ 2,3 fois moins : grandes facettes, muscles francs, yeux un peu plus grands. Le pelage
  devient de larges coups de pinceau, les écailles sont grandes et discrètes.
- **Détails** : trois catégories, yeux, oreilles / cornes, accessoires. Ils se posent partout, pattes, queue
  et mâchoire comprises, jusqu'à 24 par créature. Clic pour ajouter, glisser pour placer, dupliquer, retirer.
- **Nouvelles pièces** : 6 cornes et 6 accessoires.
- **Assemblage** : le ralentissement venait des modèles de la section 8, deux fois plus lourds, car le temps
  va surtout à fondre les raccords triangle par triangle. Modèles allégés et calcul qui n'examine
  plus que les triangles voisins : 132 ms en moyenne avant, 42 ms maintenant (`Dev.tscn -- --mode=chrono`).
- **Marche** : un corps bas (crocodile) se soulève par-dessus les marches au lieu d'y frotter le ventre.
- **Interface** : panneau de gauche resserré, la liste de pièces a deux fois plus de place.

Vérifié : validateur (60 pièces), banc de marche (25 créatures, 0 défaut), essais dans le monde (8 créatures),
E2E, gestes du builder : 0 échec. Rien n'a été vu sur un vrai GPU.

![](captures/14-facettes-simples-cornes.png)

## 10. Low poly adouci

Retour : le low poly plaît, mais les créatures sont trop anguleuses.

- **Lumière** : elle glisse d'une facette à l'autre au lieu de casser net (`SoftNormals.cs`, réglages `Skin` et
  `Hard` : 0 = taillé net, 1 = lisse). Les vrais plis (oreille, paupière, lèvre) restent francs.
- **Volumes** : petits creux et bosses effacés avant le maillage (`DOUX` dans `sculpt.py`) ; pointes et doigts
  gardés. Pattes du poney et du dromadaire moins noueuses.
- **Couleurs** : moins d'écart entre facettes voisines ; les limites entre deux teintes (museau, visage, ventre)
  sont nettes au lieu d'être en dents de scie.
- **Assemblage** : calcul réparti sur les cœurs du processeur, 39 ms en moyenne malgré l'adoucissement.
- **Marche** : l'avant d'un corps bas en porte-à-faux ne touche plus les marches.

Vérifié : validateur, banc (25 créatures, 0 défaut), essais dans le monde, E2E, gestes : 0 échec. Rien n'a
été vu sur un vrai GPU.

![](captures/15-low-poly-adouci.png)

## 11. Peau continue, animations de vie, manger et attaquer

Demande : encore plus lisse, des créatures naturelles à la marche, à la course et sur place, des commandes pour
manger et attaquer, et des mélanges de corps qui tiennent.

- **Peau** : les pièces sont soudées en une seule surface (`SkinWelder.cs`, `LivingSkin.cs`). Plus de raccord visible.
- **Marche et course** : foulée liée à la longueur des pattes, genou à vitesse limitée, tronc et tête avec inertie.
- **Sur place** : respiration, regards, transfert d'appui, oreilles, queue.
- **Manger, attaquer** : `E`, et clic gauche ou `F`. Morsure, cornes ou griffes selon les pièces.
- **Mélanges** : pattes d'espèces différentes accordées en longueur, mâchoire ajustée à la tête, pied posé cheville
  contre cheville (un sabot sur une patte de crocodile était planté 16 cm à côté).
- **Bogue corrigé** : une tête sans bouche faisait planter l'assemblage.
- **Banc** : deux épreuves de plus, mesures de genou, de secousse et de vie. Tolérance du genou plus large en course
  et pour les pattes courtes, qui battent plus vite. `--depuis=13` teste d'autres tirages.

Résultat : 49 créatures, 441 épreuves, 20 défauts, 41 créatures sans aucun défaut. Les réglages ont été faits sur
les 25 premières (1 défaut) ; les 24 autres, tirées ensuite, en gardent 19.
Restent : `hasard 30` debout (patine), `hasard 36` et `18` (ventre bas), `hasard 17`, `20`, `25`, `33` et le poney
dressé (un défaut chacun). Assemblage : environ 200 ms au relâchement d'une pièce, 11 ms pendant le geste.
Validateur, 9 créatures dans le monde, E2E, gestes : 0 échec. Rien n'a été vu sur un vrai GPU.

![](captures/16-corps-melanges.png)
![](captures/17-animations.gif)

## 12. Une partie filmée

`scenes/Partie.tscn` joue une partie complète par de vrais événements clavier et souris : assemblage d'une chimère
dans le builder, marche, galop, saut, nage, chasse, repas, eau du marais. Aucun déplacement triché ; seules la faim et
la soif de départ sont abaissées pour que le repas se voie. Vidéo calculée image par image, sans GPU : elle montre le
rendu et les animations, pas la fluidité réelle.

![](captures/18-partie.mp4)

## 13. Attaque corrigée, neuf biomes

Demande : corriger la morsure qui dépassait la proie, plus de biomes, un décor moins sombre.

- **Attaque** : l'élan est calé pour que la gueule atteigne la proie à l'instant du coup, puis la bête plante ses
  pattes. Une mâchoire garde la proie en gueule ; `E` la pose et la mange. Cornes et griffes projettent.
  Banc `--essai --attaque` : au pire 0,5 m d'avance après le coup, contre plusieurs mètres avant.
- **Biomes** : prairie, marais, désert, bosquet, plus jungle, savane, cimes enneigées, lagon et vallée des spores
  (`Biomes.cs`). Chacun a son sol, sa flore, son eau, ses proies, son ciel, sa lumière et sa brume. Seul le marais
  reste sombre.
- **Reste** : dans le grand tour automatique de l'île, le poney et le crocodile n'atteignent pas tous les points
  (contreforts d'un arbre géant, montée des cimes). Repris avec le passage à la planète ronde.

![](captures/19-neuf-biomes.jpg)

## 14. Le loup, premier modèle définitif

Demande : des modèles au plus près des artworks 09 à 11, esthétique naturaliste, jugés côte à côte avec l'image.

- **Atelier** (`tools/blender/atelier.py`) : volumes fondus, facettes franches, couleurs coupées net, mèches en couches.
- **Loup** (`loup.py`) : 12 872 triangles, 9 modèles, 11 fiches. Matières `Robe` et `Poil`, peau « Robe d'origine ».
- **Jugement** : `tools/planche_modele.py` met l'artwork et le jeu côte à côte, même pose, même angle, même lumière.
- **Au passage** : le congé du cou remontait dans la gueule et décollait les lèvres ; corrigé pour toutes les têtes.
- **Banc** : 28 créatures, 3 défauts. `poney_dresse` l'avait déjà avant ; `loup_garou` (pied enfoncé sur les bosses) et
  `poney_loup` (pattes courtes, pieds décollés 17 % du temps à l'attaque) sont deux nouveaux mélanges. Le loup : 0 défaut.
- **Reste** : flancs en triangles plus réguliers que les plans peints, crâne moins ciselé, mèches du cou moins ordonnées.
  Les boutons de teinte n'ont pas d'effet sur la robe d'origine. Rien n'a été vu sur un vrai GPU.

![](captures/22-loup-artwork-jeu.jpg)
![](captures/23-loup-attaque-builder.jpg)

## 15. La planète, la vie sauvage, la lignée

Demande : un générateur de mondes complet, de premières parties, des interactions entre animaux.

- **Générateur** : mini planète ronde, régions nommées, lieux à découvrir, recette automatique (graines 1 à 4 : 0 défaut).
- **Vie sauvage** : des centaines de nids par planète, des espèces mélangées selon le pays. Les bêtes broutent, chassent, fuient, se
  défendent, mangent les carcasses, et deviennent des alliées si on les appelle avec patience.
- **Lignée** : l'ADN se gagne en vivant (repas, victoires, alliances, lieux, régions). La créature « vaut » la somme de ses
  pièces ; en retirer une rend tout. Les pièces rares s'apprennent d'abord. On évolue au nid. Six âges.
- **Corrigé** : l'assemblage d'une bête figeait le jeu environ 200 ms à chaque naissance. La peau est maintenant partagée
  par espèce, et les espèces voisines sont préparées pendant le chargement. L'accroc d'environ 70 ms
  qui restait à la rencontre d'une espèce lointaine a été corrigé ensuite (voir § 34).
- **Reste** : coût et fluidité à mesurer sur un vrai GPU.

![](captures/20-lieux-mysteres.jpg)

## 16. Le mode cellule et l'écran titre

Demande : conceptualiser le mode cellule d'après l'artwork 17.

- **Cellule** : cinq paliers, six espèces, dix organites, mort et mutation, choix du milieu. 12 parties complètes au pilote
  automatique, de 6,8 à 10,2 minutes. Personne n'y a encore joué à la main.
- **Héritage** : la cellule lègue jusqu'à 60 points d'ADN, un trait qui agit dans la phase créature (Véloce, Agile, Cuirassée…) et
  un premier animal selon son régime. L'eau et l'air se choisissent mais mènent encore à la terre ferme.
- **Écran titre** : la dernière créature de la lignée devant sa planète ; reprendre, nouvelle lignée, terre ferme, atelier libre.
- **Reste** : difficulté sans doute trop douce, trait « Hérissée » trop fréquent, pas de son.

![](captures/24-cellule-artwork-comparaison.jpg)
![](captures/25-cellule-jeu.jpg)
![](captures/26-ecran-titre.jpg)

## 17. Biomes spéciaux

Demande : des biomes spéciaux, « avec des volcans, du feu », et aller plus loin que Spore.

- **Terres de feu** : volcan à cratère, coulées et lacs de lave, colonne de cendres visible de loin, arbres calcinés.
- **Champs de soufre** : sources brûlantes colorées, geysers qui grondent et tracent un cercle avant de jaillir.
- **Forêt de cristal** : gerbes et arbres translucides qui s'éveillent à l'approche, dalles réfléchissantes, aurore.
- **Terres foudroyées** : orage permanent, arbres fendus, fulgurites ; la foudre annonce son point de chute.
- Au moins une région de chaque par planète, jamais au départ, plus fréquentes sur un monde étrange (`Speciaux.cs`).
- Dangers dans `Dangers.cs` : ils ouvrent des plaies qui se referment seules. L'île de test n'en a pas.
- **Reste** : fluidité non mesurée sur une vraie carte graphique ; aucun son.

![](captures/27-biomes-speciaux.jpg)

## 18. Bestiaire complet, vol, nage, mélanges

- **Bestiaire des artworks 09 à 11 terminé** : loup, varan, bouquetin, aigle, cerf, ours, rhinocéros, sanglier, dragon, lion,
  gorille, bison. Chimpanzé, poney, dromadaire et crocodile refaits d'après l'artwork 18.
- **Mélanges** : toutes les pièces se détachent et se greffent. Entre deux animaux, les couleurs se fondent mèche par mèche
  autour du raccord (`Robes.cs`). La galerie `scenes/Melanges.tscn` sert de contrôle après chaque nouvel animal.
- **Vol** : une aile porte un certain poids (`Voilure`). Assez légère, la bête s'envole ; trop lourde, elle plane.
- **Nage** : Ctrl plonge, Espace remonte, avancer suit le regard. Le souffle est compté, sauf avec des branchies. Une bête à
  nageoires et sans pattes vit dans l'eau, bondit hors des vagues et échoue à terre (`ProceduralWalker.Nage.cs`).
- **Bêtes sauvages ailées** : rondes au-dessus du nid, piqué sur la proie, fuite par les airs ; une alliée ailée suit le joueur
  dans le ciel (`Sauvages.Vol.cs`). Des cornes s'ajoutent aux oreilles de certaines espèces au lieu de les remplacer.
- **Marche à deux pattes** : le banc complet passe à zéro défaut.
- **Corrigé** : une bête sauvage qui naissait laissait son corps solide au centre du monde, là où se tient le joueur.
- **Reste** : monde sous-marin à peupler, animaux marins et oiseaux en cours.

![](captures/28-melanges.jpg)
![](captures/40-gorille.jpg)
![](captures/44-aigle.jpg)

## 19. Ailes vivantes, peinture, large, visiteur

- **Ailes** : elles se replient en marche, s'étirent, et battent depuis le poignet.
- **Atelier de peinture** : pinceau, pot, motifs et robes toutes faites, posés sur la peau de la créature et gardés avec elle.
- **Le large** : des bêtes marines sauvages croisent entre le fond et la surface, chassent le poisson et montent sur un baigneur
  (`Sauvages.Mer.cs`). Leurs nids sont au fond. Une lignée peut naître dans l'eau ou dans l'air.
- **Le Moissonneur** : rare, muet, il descend au-dessus d'un troupeau, prend une bête et repart. Il reste un cercle dans l'herbe
  et un résidu à ramasser. Entrer dans sa lumière a ses conséquences (`Visiteurs.cs`).
- **Essais** : `--essai --vie --volet=mer` et `--volet=visiteur`.

![](captures/46-requin.jpg)
![](captures/58-moissonneur.jpg)

## 20. Oiseaux, marins, onglet Pièces, robes sauvages

- **Oiseaux** : corbeau, vautour, effraie, toucan et roussette rejoignent l'aigle. Les ailes de plumes se rangent en glissant les
  unes sous les autres ; les ailes de peau se referment comme un éventail (`Ailes.cs`).
- **Marins** : requin, orque, tortue, raie, hippocampe.
- **Cous et têtes accordés** : une pièce étrangère prend en partie la mesure de l'animal qui la porte, en comparant sa section à
  celle de la pièce d'origine (`CreatureAssembler.Accorde`). Le reste de l'écart est gardé, et le réglage du joueur aussi.
  Le bout du cou s'effile ou s'évase ensuite vers la tête qu'il porte (`Effile`).
- **Onglet Pièces** : une seule grille de vignettes, une recherche, des filtres Terre, Air et Mer. Un nouvel animal se range seul.
- **Robes sauvages** : chaque espèce tire une robe dans les tons de son pays, plus sombre chez les prédateurs
  (`RobesSauvages.cs`).

![](captures/55-toucan.jpg)
![](captures/61-onglet-pieces.jpg)
![](captures/62-robes-sauvages.jpg)

## 21. Le premier alien

- **Le Coureur** (planche 15) : bipède, trois paires d'yeux, manteau de plaques, petits bras repliés. Quatorze pièces détachables.
- **Pas de ce monde** : aucune espèce sauvage n'en descend et une lignée ne peut pas en naître. En partie, l'atelier ne montre
  ses pièces qu'une fois apprises du Moissonneur : deux par cercle visité, quatre pour qui entre dans sa lumière
  (`Lignee.Contact`). Dans l'atelier libre, tout est ouvert.
- **Ensuite** : une paire de pattes au milieu du corps, pour toutes les bêtes, puis l'alien blindé à six pattes.

![](captures/60-coureur.jpg)

## 22. Les premiers sons, le poulpe

- **Sons** : 665 fichiers, tous fabriqués par le projet (`tools/son/`). Voix de 23 familles, pas selon le sol et le pied, bruits
  de corps, ambiances par biome, tonnerre, lave et geysers. Une chimère a une seule voix, greffée à partir de deux animaux. Cinq
  volumes dans la pause. Détails dans `sons.md` ; montage d'écoute dans `sons-apercu.ogg`. **Réglés sans être entendus** : à
  valider à l'oreille.
- **Poulpe** : huit bras souples de onze tronçons, qui se greffent par paires sur n'importe quel corps. Il nage par à-coups,
  rampe, frappe en couronne (`ProceduralWalker.Tentacules.cs`).

![](captures/57-poulpe.jpg)
![](captures/57-poulpe-gestes.jpg)

## 23. Le monde sous-marin

- **Relief** : plateau côtier, talus à marches et canyons, plaine à 35-45 m, crêtes, fosses noires jusqu'à -84 m. Rien ne bouge
  à terre ni sur le rivage (`Fonds.cs`, contrôlé par `--recette`).
- **Milieux**, selon la profondeur et la chaleur de l'eau : prairie noyée, récif et jardins du lagon, forêt de varech, cimetière
  des géants, grand noir, cheminées noires (`FloreMarine.cs`, `SemeurMarin.cs`). Le bandeau les nomme.
- **Lumière** : caustiques, rais, neige marine, bulles, souffle qui s'échappe de la gueule ; le noir gagne avec la profondeur
  (`SousMarin.cs`, `immersion.gdshader`). L'eau avait perdu son shader (erreur de compilation) : corrigé.
- **Vie** : bancs qui s'ouvrent devant la bête (`Bancs.cs`, décor), poissons et calmars à prendre à toute profondeur, herbe marine
  à brouter.
- **Secrets** : la couvée cousue, sur la plaine ; l'œil au fond d'une fosse, qui s'ouvre quand on descend et suit la bête.
- **Contrôle** : `--essai --volet=fonds` (coût des parcelles, bandeau, herbe, proie, lieux). Vues : `--seul=mer-…`.
- **Reste** : fluidité non mesurée sur une vraie carte graphique.

![](captures/56-fonds-marins.jpg)

### Alléger l'image

- Chaque modèle du décor est construit en trois formes d'un coup : entière de près, réduite à moyenne distance, silhouette au
  loin (`Allegees.cs`). Chaque arbre change de forme selon sa propre distance ; les herbes, par cases de quinze mètres. Les ombres
  ont leur maillage à elles, d'un seul tenant. Le maillage de près n'a pas changé d'un sommet.
- Triangles par image, planète 7, avant puis après : bosquet 5,83 M, 1,09 M ; prairie 4,52 M, 0,90 M ; récif 2,82 M, 0,68 M ;
  jungle 2,37 M, 0,51 M ; lagon 1,55 M, 0,59 M ; varech 1,17 M, 0,37 M.
- **Contrôle** : `--essai --volet=bilan [--detail]` compte, sans affichage, ce que verrait la caméra dans dix-neuf milieux, ombres
  comprises. Plafond : 1,2 M. Le compte est volontairement pessimiste, jusqu'à 40 % au-dessus du réel.
- Les arches sous-marines étaient invisibles (un sommet mal calculé) : corrigé.

![](captures/76-allegement.jpg)

## 24. Le faucon, des greffes plus justes

- **Faucon pèlerin** : le plus rapide en piqué. Réussi posé, encore en retrait de l'artwork en vol.
- **Ailes étrangères** : elles grandissent avec le corps qui les porte (`MatchWings`), sans changer l'aptitude au vol.
- **Petites têtes sur grosses encolures** : le bout du cou s'amincit et recule jusqu'à son ancre ; elles ne s'y noient plus.

![](captures/59-faucon.jpg)

## 25. Tailles délirantes

- **Molette** : la pièce choisie va de très petite à énorme (tête 40 à 300 %, pattes et corps 50 à 200 %). Un cran vaut 7 % de la taille actuelle.
- **La marche suit** : une patte trop longue redresse la bête, puis s'ouvre, genou haut ; une patte trop courte s'étire un peu dans les bosses et soulève le ventre ; la foulée se cale sur les membres les plus courts ; une tête énorme bouge plus lentement.
- **Poids** : une pièce gonflée pèse un peu moins que son volume, sinon une grosse tête écraserait toute bête.
- **Contrôle** : `Banc.tscn -- --creatures=loup+avant@2,ours+pattes@0.5` juge une liste et se ferme.
- **Limite** : à l'extrême, un genou peut encore claquer une image dans une bosse ou un virage.

![](captures/66-tailles.jpg)

## 26. Builder, musique, nageoires

- **Premier écran** : la bête de trois quarts face, la pièce sous la souris nommée, une aide qui ne dit que l'utile, les réglages rares repliés.
- **Robes** : « Garder celle-ci » enregistre une peinture et la repose sur une autre bête.
- **Nageoires et pattes mêlées** : la bête se hisse sur ses nageoires. Elle court deux fois moins vite et saute deux fois moins haut.
- **Tentacules greffés** : ils s'allongent selon la hauteur de l'épaule, sans s'épaissir. La tête de poulpe tient sur un cou étranger.
- **Sons** : voix du coureur et du poulpe, silence du vivant au passage du Moissonneur, interface d'os et de pierre, musique rare en fragments ([écouter](sons-apercu.ogg)).

![](captures/67-bete-affalee.jpg)
![](captures/68-builder-premier-ecran.jpg)

## 27. Six pattes, et un garde-fou

- **Paire du milieu** : tout corps à pattes accepte une troisième paire, pattes ou bras. Au pas elles avancent en vague, à la course en trépied. Si l'avant ne touche plus le sol, on obtient un centaure.
- **Bug corrigé** : la pose de la tête de poulpe tordait aussi celles du poney et du rhinocéros, prises pour des bouches pendantes. Aucun essai ne regardait les têtes.
- **Garde-fou** : `parts/silhouettes.json` garde place, taille et sens de chaque pièce des animaux d'origine ; l'E2E échoue si l'une bouge. Après un modèle refait exprès : `E2E.tscn -- --silhouettes`.
- **Cellule** : elle a ses sons, sourds et liquides, sans musique ([écouter](sons-cellule.ogg)). La voix des bêtes suit la taille de la tête et du corps.
- **Banc** : `--suite --part=2/3` coupe la suite en morceaux à lancer côte à côte.
- **Pieds larges** : deux pieds qui se touchaient étaient soudés par la peau. La paire s’écarte maintenant avant la soudure, au milieu comme à l’avant et à l’arrière.

![](captures/74-centaure.jpg)
![](captures/72-six-pattes-melange.jpg)

## 28. Murène

- **Modèle** d'après la planche 14. Elle rampe : la queue repasse où la tête est passée ; au repos elle se love, à l'attaque elle se détend d'un coup.
- **Queue souple** : elle se greffe partout, prend la section de la croupe et traîne au sol. Prête pour un futur serpent.
- **Extrêmes** : tête de 0,4 à 3, queue de 0,4 à 2,5 regardées en images. Le crocodile à tête ×3 penche un peu mais marche.

![](captures/63-murene.jpg)

## 29. Serpentaire, aile du faucon

- **Serpentaire** d'après la planche 16 : grands pas, tête calme ; en vol ses longues pattes traînent sous la queue.
- **Ailes à plumes** : le poignet se déplie en vol, l'aile est tendue et ne plie qu'à la remontée. Vaut pour tous les oiseaux.
- **Faucon** : ses ailes donnent moins de vitesse à terre (4 → 2). Il reste le plus rapide en piqué.

![](captures/64-serpentaire.jpg)
![](captures/75-serpentaire-melanges.jpg)

## 30. Décor allégé, rapaces à combattre

- **Images trois à cinq fois plus légères** : chaque modèle a une forme proche, moyenne et lointaine. La pire vue reste sous 1,2 million de triangles (`--essai --volet=bilan`).
- **Rapaces sauvages** : après son coup, un oiseau reprend pied un instant, et tombe s'il est touché en l'air. Avant, il remontait aussitôt et restait intouchable. Il s'envole aussi pour rattraper une proie lointaine.
- **Mesas** : plus jamais sur une pente, où elles laissaient un creux sans issue.

![](captures/76-allegement.jpg)

## 31. Merveilles naturelles

Demande : parmi les lieux à voir, « inventer des formations naturelles comme le grand canyon, des cascades ou autre ».

- **Sept merveilles**, sculptées dans le relief de la planète puis habillées de maillages (`Merveilles.cs`, `MerveillesFormes.cs`) :
  - **Grand canyon** : une gorge de 300 à 400 m, parois à strates et vires, rivière au fond, deux rampes, un pont naturel.
  - **Grande cascade** : trois sauts dans un cirque, bassin, et une galerie à sec derrière le rideau.
  - **Champ de geysers** : tertre de vasques en gradins, sources colorées, jets qui partent à leur heure.
  - **Caldeira** : couronne de basalte, lac, îlot qui fume ; une rampe et une brèche.
  - **Forêt de pitons** : une vingtaine de colonnes dans la brume, dont une se gravit et mène à un pont.
  - **Gouffre bleu** : un puits de 34 m, rampe en colimaçon, ruisseau qui s'y jette, racines pendantes.
  - **Arches** : grande arche, arche double, deux buttes reliées par un pont.
- Ce sont des lieux comme les autres : nom, récit, découverte, carte. De 2 ou 3 sur une petite planète à 12 sur une grande.
- Loin du départ, des autres lieux, de la lave et des bassins ; ni arbre ni nid sur les parois ou au-dessus du vide.
- `--recette` contrôle les raccords, le coût, et qu'on peut ressortir de partout. `--essai --merveilles` refait chaque
  promenade à pied. Captures : `--seul=merveille-canyon-fond` ; `--eruption` force les jets.
- **Reste** : fluidité non mesurée sur une vraie carte graphique ; aucun son ; ni basalte en orgues ni glacier.

![](captures/21-merveilles.jpg)

## 32. Casoar, alien blindé

- **Alien blindé** d'après la planche 15 : six pattes, trois rangs de tuiles. Sa carapace se greffe tuile par tuile sur n'importe quel corps.
- **Casoar** d'après la planche 16. Il ne vole pas.
- **Coup de patte** : les échassiers frappent du pied. Le serpentaire l'abat, le casoar rue vers l'avant. Le geste vient avec les pattes, greffées comprises.
- **Poulpe à terre** : il rampe à 1 m/s et sèche deux fois moins vite qu'un poisson ; il peut rejoindre l'eau.

![](captures/73-blinde.jpg)
![](captures/65-casoar.jpg)
![](captures/79-blinde-casoar-melanges.jpg)

## 33. Le veilleur

- **Deuxième alien quadrupède** de la planche 15. Au repos, un masque d'os clos et six pédoncules qui guettent. À l'attaque, la collerette s'ouvre en couronne de lames rouges et le masque s'écarte sur la gueule.
- **Volets** : une pièce peut contenir des parties qui s'ouvrent (`Volet`, `Ferme`, `Ouvert`), réutilisables pour d'autres bêtes.
- **Blindé** : pattes plus épaisses, et une voix à lui, avec ses tuiles qui claquent.

![](captures/77-veilleur.jpg)

## 34. Menacer, pélican, naissances

- **Touche X, menacer** : chaque bête menace avec ses pièces (collerette, tuiles, crinière, ailes, cornes, tentacules). Les autres
  fuient, reculent ou ripostent selon le rapport de force, où comptent les tailles choisies à la molette.
- **Pélican** (planche 16) : il flotte et pêche en surface, et cette capacité suit son corps dans un mélange. Son aile repliée a été refaite ensuite (§ 35).
- **Peaux en couches** : deux pièces qui se traversent ne tendent plus une nappe de peau entre elles.
- **Naissances** : toutes les espèces sont préparées au chargement. Au pire 27 ms sur le fil du jeu, contre 64 et 260 avant. Une espèce
  rare demande encore une reprise d'environ 90 ms, faite quand le joueur est à l'arrêt.
- **Chasse** : un prédateur n'évite plus l'arbre situé derrière sa proie, et un rapace accompagne sa cible jusqu'à la morsure.

![](captures/78-menaces.jpg)
![](captures/78-pelican.jpg)

- **Mer transparente au ras de l'eau** : la nappe d'eau fait le tour du globe, et le dessous de la mer des antipodes se dessinait
  par-dessus la surface proche partout où aucun fond ne le cachait. Il est maintenant écarté tant que la caméra est hors de l'eau.

![](captures/78-pelican-eau.jpg)

Recette de vingt planètes : les sentiers brûlants venaient de lieux mystérieux qui aplanissaient une coulée de lave en laissant la lave
suspendue ; la marge dépend maintenant de la taille du lieu. Les « marches » sous la mer étaient de vrais tombants, continus. Reste la
planète 13, où la vallée des spores ne couvre que 0,4 % du globe. Pose d'une merveille : 35 ms au pire sur le fil du jeu.


## 35. Ailes repliées

Chaque aile d'oiseau a une seconde pose, sculptée dans Blender et rangée dans le modèle : posée, elle devient un bouclier de plumes plaqué
sur le corps porteur, au lieu d'un éventail resserré par les os. À 250 % elle reste très large et montre quelques jours. Le dragon et la
roussette ont suivi : doigts couchés vers la croupe, membrane en plis contre le flanc ; les ailes géantes se referment davantage.

![](captures/80-ailes-repliees.jpg)
![](captures/83-ailes-membrane.jpg)

## 36. Montagnes creuses, première partie

Demande : « un biome de montagne avec des cavernes et galeries pleines de champignons luminescents ».

- **Massifs** : un à trois par planète, trois sommets enneigés de 40 à 70 m, trois ou quatre bouches au pied (`Creux.cs`).
- **Réseau** tiré de la graine : cinq à huit salles, une grande salle de 45 m à piliers, 450 à 700 m de galeries, toujours deux issues par salle. On y entre à pied, sans chargement.
- **Sol à deux étages** : `HeightAt(x, z, y)` rend le sol de l'étage où se trouve `y`. Hors des galeries, le résultat est exactement celui d'avant ; `--volet=creux` le vérifie sur 65 000 mesures.
- **Grandes bêtes** : elles passent par les bouches principales et la grande salle. Devant un boyau trop étroit, elles s'arrêtent et baissent la tête. La mesure tient compte des pièces gonflées.
- **Vol** : la voûte borne la montée ; une grande voilière se pose dans les boyaux.
- **Noir** : le jour s'éteint sur 15 m. La lumière des champignons est cuite dans la roche ; quatre vraies lampes au plus suivent la bête, pour elle seule.
- **Décor** : les changements de forme à 13–66 m se fondent point par point (`fondu.gdshaderinc`). Avant, un arbre changeait d'un coup de silhouette.
- Essais : `--essai --volet=creux --creature=geant-rhinoceros` (pièces au maximum), `--recette --plan-creux` (plan des réseaux). Captures : `--seul=creux-bouche,creux-grande`.
- Deuxième partie : §45.

![](captures/84-montagnes-creuses.jpg)

## 37. Le grand prédateur

Demande : des créatures « ultra dark, type dragon, ultra prédatrice, qui bouffe tout le monde ».

- **Une bête unique et nommée par planète**, tirée de six charpentes, deux fois plus grande que les autres. On trouve d'abord ses traces :
  carcasses, troncs brisés, empreintes, silence des autres bêtes.
- **Juste** : elle avertit environ 3 s avant de charger, un coup ôte au plus 36 % de la vie, et elle renonce si on recule, se cache ou l'effraie.
- **Récompense** : 120 ADN et jusqu'à trois pièces ; 40 ADN et une pièce pour la première bouchée volée.
- **Corrigé au passage** : sur une très grande bête, la numérotation des facettes de la peau dépassait la précision d'un nombre à virgule.

![](captures/81-grand-predateur.jpg)

## 38. Les proportions délirantes

Question posée : « si je mets des bras extrêmement grands, qu'est-ce qui se passe sur les animations ? » Au départ, 58 % des bêtes
tirées au hasard, pièces de 40 à 250 % et parfois mélangées, avaient une démarche jugée bonne par le banc. **On est à 98,8 % (158 sur 160), sans défaut grave.**

- Les règles visent les membres gonflés, dépareillés ou manquants, jamais un animal précis (`ProceduralWalker.Extremes.cs`).
- Pied géant posé à plat, patte repliée qui glisse vers l'extérieur, tronc et cou retenus, cuisses énormes écartées avant la soudure.
- **Reste** : corrigé depuis pour le gorille aux bras doublés, voir § 48 ; sa bouche n'atteint pas le sol quand il mange.

![](captures/69-extremes.jpg)

## 39. Flamant, ara, albatros

- **Flamant** : un os par vertèbre du cou, en S au repos, tendu en vol, déplié pour filtrer la vase debout dans l'eau peu profonde.
- **Ara** : grande queue en rubans, trois couleurs d'aile lisibles même repliée.
- **Albatros** : aile immense repliée en trois segments ; il flotte, dort et pêche en mer.
- Les oiseaux à pattes agrandies, défectueux avant les règles du §38, marchent tous correctement : onze cas sur onze au banc.

![](captures/85-flamant-ara-albatros.jpg)

## 40. Corolle et souffleur

Deux bêtes de la planche d'aliens, apportées par le Moissonneur comme les précédentes.

- **Corolle** : larve cuirassée à six pattes. Au repos, un bourgeon fermé ; en menace ou à l'attaque, il éclôt sur deux couronnes de crocs.
  Sa gueule enferme le museau de toute autre bête, et certains grands prédateurs la portent.
- **Souffleur** : une vessie translucide sur le dos, où l'on devine une ponte noire. Elle respire, enfle à la menace et se vide au coup.
- **Reste** : robe du souffleur plus tachetée que sur l'artwork, quelques mèches de l'ours à travers le premier anneau.

![](captures/86-corolle-souffleur.jpg)

## 41. Chargement et fluidité

Mesuré sans affichage, sur une machine très chargée ; rien n'est encore mesuré sur une vraie carte graphique.

- **Revenir sur une planète** : 11 à 12 s au lieu de 30 à 35. Les peaux finies sont gardées dans `user://peaux` (600 Mo au plus), les calculs du
  grand prédateur dans `user://memoire`. La première visite reste longue (22 à 32 s).
- **À-coups en marchant** : pire image 25 ms au lieu de 110 à 163 sur une planète déjà visitée. Le ramasse-miettes attendait trop.
- **Atelier** : un cran de molette fige 12 à 23 ms au lieu de 180 à 375. L'aperçu s'affiche aussitôt, la peau soudée le remplace.
- Outils : `World.tscn -- --chrono`, `Builder.tscn -- --essai-atelier`, `E2E.tscn -- --garde`, `--sans-peaux`, `--soudure-directe`.

## 42. La partie entière

- **`tools/partie.sh`** joue trois parties complètes au clavier et à la souris (terre, eau, air), de l'écran titre à la reprise d'une sauvegarde.
- Corrigé grâce à lui : fin de cellule volée par une mort au même instant, noyade dans 1 m d'eau à trois mètres du bord, mer presque
  vide de lieux (13 au lieu de 3), carnivore incapable d'approcher (`Ctrl` : pas de loup), aide à l'écran selon AZERTY ou QWERTY.
- **Durées relevées** : cellule 11 à 16 min, première alliance 1 à 2 min 30 après l'arrivée, première évolution 5 à 10 min.
- **Limite** : l'automate lit les positions dans le jeu ; il ne dit pas si un inconnu trouve son chemin.
- **Corrigé aussi** : après une renaissance, les petites proies restaient sur l'ancien terrain, parfois sous l'eau ; un rapace faisait
  demi-tour dès qu'une rivière le séparait de sa proie.

![](captures/82-partie.jpg)

## 43. Homard, requin-marteau, enlaceur, linceul

- **Homard** : pinces inégales qui claquent à l'attaque et à la menace, huit pattes raides ; il marche au fond de l'eau et tient 150 s sur la rive.
  Ses pinces se montent sur toute bête, en membres avant ou au bout d'une patte.
- **Requin-marteau** : un œil au bout de chaque aile de la tête, grande faux dorsale détachable.
- **Linceul** : voile à nervures et filaments qui engourdissent. Sur une autre bête, la voile tombe en suaire à la marche et s'ouvre à la menace.
- **Enlaceur** : doigts à ventouses, antennes, queue qui s'enroule. **À étoffer** : ses membres sont plus grêles que sur l'artwork.

![](captures/87-homard-requin-marteau.jpg)
![](captures/88-enlaceur-linceul.jpg)

## 44. Prêt à jouer

- **Exécutables** : `python3 tools/exporter.py windows linux macos` fabrique trois archives (88 à 157 Mo) qui se lancent sans Godot ni .NET.
  Le paquet Linux a été joué ; **Windows et macOS jamais lancés**, faute de machine.
- **Réglages** (titre, pause, atelier, F11 pour le plein écran) : qualité, caméra, volumes, liste des touches, gardés d'une partie à l'autre.
  Au premier lancement, la qualité suit la carte graphique.
- **Premier lancement** : messages pendant les attentes, but de la cellule annoncé, retour possible partout.
- **Reste** : icône propre au jeu, jeu non signé, démarrage noir pendant la préparation des shaders.

![](captures/89-reglages.jpg)

## 45. Montagnes creuses, deuxième partie

- **Champignons** : sept espèces au lieu d'un parapluie. Géants à lamelles modélisées et pied gonflé, vieux géant pourri effondré, cloches
  pendantes, étagères sur les parois et les piliers, langues dressées, tapis de fils, couvées. Bave, chairs fendues, os pris dans le mycélium ;
  la lueur est forte au cœur et s'éteint au bord (`CreuxChampignons.cs`).
- **Lueurs vivantes** : elles pâlissent quand la bête court ou crie, et se rallument derrière elle si elle va calmement (`creux_vie.gdshaderinc`).
- **Tanières** : un chasseur **sans yeux**, pâle, qui vient au bruit par les galeries. On le perd en se taisant et en s'écartant à pas de loup (`Ctrl`) ; rester planté là où il a entendu ne suffit pas ; des bêtes blêmes à manger ;
  des rongeurs pâles. Carcasses et os rongés autour des nids. Des paires d'yeux au loin, qui s'éteignent si l'on approche.
- **Les bêtes suivent les galeries** (`CreuxChemins.cs`) au lieu de viser à travers la roche. Une alliée séparée d'un étage est rappelée en 5 s.
- **Au bout de la grande salle**, l'atelier du Moissonneur : une bête à moitié recousue au fil turquoise, pendue au-dessus de sa table.
- **Lac noir** : on y nage, et sa grève en pente égale permet d'en ressortir.
- **La chose** : un flanc pris dans la paroi de la salle du fond. Le vacarme la réveille : elle retient son souffle, ouvre un œil, puis éteint les
  lueurs et prend qui s'agite. Le silence la rendort (`Profondeurs.cs`).
- **Écho** dans les galeries, gouttes et craquements isolés ; tout se tait quand la chose retient son souffle.
- **Très grandes bêtes** : galeries principales élargies, allée sans pilier dans la grande salle, corps tenu à distance des parois.
  Un dragon aux pièces maximales (12,6 m de large) traverse sans toucher la roche.
- Corrigé au passage : le terrain restait parfois fermé en travers d'une bouche quand deux massifs se touchaient (`Globe.cs`).
- Le pilote de la balade contourne le lieu qu'il quitte : il ne s'enferme plus dans le fer à cheval des Orgues.
- Essai : `--essai --volet=galeries`. Captures : `creux-atelier`, `-table`, `-lac`, `-taniere`, `-chasse`, `-chose`, `-oeil`, `-nuit`.

![](captures/93-galeries-vivantes.jpg)

## 46. Les derniers aliens de la planche 15

- **Avaleur** : collerettes ouvertes à la menace, plaquées à la nage ; gueule à fanons qui s'ouvre à 50°, même sur un loup.
- **Cisaille** : planeur à membranes, deux lames de queue qui s'ouvrent en ciseaux.
- **Cimier** : herbivore à crête. Pattes affinées et cou allongé ensuite (§ 48).
- **Enlaceur** repris : posture de gecko, membres charnus. Éclairci, queue allongée ensuite (§ 48).
- **Griffes** : les longs orteils ne suivent plus le tibia, les griffes ne s'étirent plus à la marche.
- Noms provisoires. Voix réglées, jamais écoutées.

![](captures/92-avaleur-cisaille-cimier.jpg)

## 47. Phoque, rascasse volante, narval : bestiaire des planches complet

- **Phoque** : se hisse à coups de reins hors de l'eau. **Rascasse** : éventails libres, épines qui engourdissent qui les mord.
  **Narval** : dent montable sur tous les fronts, il frappe d'estoc.
- Les 50 animaux et aliens des planches 09 à 16 et 18 sont modélisés.
- **Bipèdes** : posture dressée et pente du sol s'additionnaient sans limite ; le total est borné. Deux bêtes extrêmes ne basculent plus.
- **Pièces de dos agrandies** : leur pied s'arrête aux bouts du tronc.
- **Banc** : le vol n'est plus compté tant que la bête freine en sortie de course.
- **Reste** : taches du phoque trop régulières, narval droit et non cambré.

![](captures/91-phoque-rascasse-narval.jpg)

## 48. Retouches et défauts d'animation

- **Tête** (`ProceduralWalker.Museau.cs`) : dégagée des épaules en attaque, bec orienté vers la cible, souffle réduit sur les longs cous.
- **Dragon à ailes de 250 %** : frappe ailes pliées ; les griffes passent encore un instant devant le museau à la menace.
- **Linceul** : filaments en éventail, voile arrêtée à la nuque.
- **Reste** : l'ara mange le bec un peu tourné vers l'arrière ; tête secouée en pente sur un cou de flamant à 225 %.

![](captures/94-retouches-aliens-animations.jpg)

## 49. Démarrage, mémoire, fermeture

- **Icône** du jeu (`tools/icone.py`) : gueule de crocodile, corne de bouquetin, oreille de singe, à contre-jour.
- **Démarrage** : titre et « Préparation… » avant les shaders ; le menu arrive vite, mais peut rester figé pendant que le décor se prépare.
- **Mémoire** (`Core/Menage.cs`) : la scène quittée est rendue avant de construire la suivante. Cinq mondes de suite : palier vers 2,3 Go
  au lieu d'une montée jusqu'à 3 Go (rendu logiciel). Banc : `Memoire.tscn -- --mondes=5`.
- **Fermeture** : le jeu a planté une fois en se fermant, après la sauvegarde : le ramasse-miettes rendait un objet pendant que le moteur
  se démontait. On attend maintenant les travaux de fond, puis on arrête le ramasse-miettes. Le plantage n'a pas pu être reproduit
  à volonté (36 fermetures sans échec avant correction) : à surveiller.

## 50. Cuvettes, petites régions, première visite

- **Cuvettes** (`Eboulis.cs`) : toute cuvette au sec reçoit un éboulis praticable, ou un éperon si elle est trop grande. La règle vaut
  pour toutes les planètes ; l'encoche du canyon de la planète 10 n'est pas une exception. La recette compte les endroits sans sortie.
- **Régions trop petites** : tout pays couvre au moins 0,6 % de la planète, il s'agrandit sinon. À graine égale, cela change les planètes
  4, 9 et 13 (et les suivantes dans le même cas).
- **Relief** : trois fois plus rapide, au bit près. Génération : 277 ms en moyenne sur les planètes 1 à 20.
- **Première visite** : peaux unies sur les autres fils pendant l'écran noir, sondages sans parcelles, relief compilé d'emblée.
  Environ un tiers de calcul en moins sur le fil du jeu.
- **Mycélium jaune** : filaments noirs au lieu de paille.
- **Contrôles** : `--recette --cuvettes`, `--parts`, `--empreinte` ; capture `eboulis`.
- **Reste** : le jugement du seigneur coûte encore 1,1 à 1,5 s, une fois par planète. L'éboulis lointain est réglé (54).

## 51. Lieux noyés, cellule gardée, élans qui choisissaient à la place du joueur

- **Quatre lieux marins** : la Carcasse, le Gouffre, les Enlisés, le Champ d'œufs. La planète d'essai passe de 13 à 39 lieux en mer.
- **Cellule gardée** à chaque changement d'échelle, à la pause et en partant ; reprise depuis le titre.
- **Bassins** : une bête de terre se hisse sur les berges raides (16 sorties sur 17, contre 2 sur 16).
- **Combat aérien** : 77 à 121 s au lieu de 458.
- **Écrans sourds un instant** : on s'élance d'un clic, on saute d'un coup d'espace ; lancé à l'instant où l'écran de fin de la cellule
  paraissait, l'élan choisissait le milieu, sans retour. Même chose pour l'écran de mort. Leurs boutons attendent désormais 0,4 à 0,9 s.
- **Reste** : l'âge III est trop long, les âges suivants ne sont pas mesurés.

![](captures/90-lieux-noyes.jpg)

## 52. Secrets rares, forêt de cristal qui écoute

Attention : cette section et sa planche dévoilent les secrets.

- **Six secrets**, quatre par monde, tirés à graine égale. Ni carte ni aide : une phrase au carnet, après coup.
  L'éclair (météo), le dormeur (silence), le fil (altitude), le cortège (heure, profondeur), la recousue (retour sur ses pas),
  le portrait (forme de la créature).
- **Forêt de cristal** : courir fait chanter le verre ; un grand cristal rompt après un préavis de 1,7 s. Marcher ne déclenche rien.
  Une présence vit dans le verre.
- **Essai** : `--volet=secrets` ; `--secrets` force les six dans un même monde.
- **Lieux marins** : l'emprise prévue est celle des modèles, rien ne se chevauche.
- **Reste** : le cortège se confond avec les arbres de loin ; rareté et rythme à juger en jouant.

![](captures/95-secrets-foret-de-cristal.jpg)

## 53. Raccords entre pièces d'animaux différents, marche des bêtes délirantes

- **Raccords** (`CreatureAssembler.Raccords.cs`) : une queue épaisse s'affine jusqu'à la croupe, un crâne garde sa robe, une tête et un cou
  de gabarits éloignés se rejoignent, les capuchons n'avalent plus la tête, les plaques épousent le dos.
- **Marche** : un pied finit de monter la marche avant de se poser ; une patte sans place pour se plier se tasse d'un quart au plus,
  au lieu d'enfoncer le pied. Tirage 2301-2320 : 20 bonnes sur 20, contre 15.
- **Découverte** : l'inclinaison du pied sur les pentes n'a jamais fonctionné. Laissée à zéro ; à reprendre avec l'inclinaison du tronc.
- **Reste** : petites nageoires chétives sur un gros corps ; têtes d'orque, de requin et de crocodile qui surplombent un cou fin ;
  ventre dans les marches pour un gros corps sur pattes de corbeau.

![](captures/96-raccords-avant-apres.jpg)

## 54. Marche sans à-coups, recette juste sur toute graine

- **Naissances** : l'union des peaux se fait sur les autres fils, la bête se monte par morceaux. 9 à 13 ms au pire sur le fil du jeu, contre
  23 à 30. Peaux identiques au bit près. Attendre une peau depuis le fil du jeu passe toujours par `Sauvages.Moteur()`, sinon tout se bloque.
- **Images longues** : c'était surtout le ramasse-miettes. `Nom.Regle`, `Nom.Partout` et `Rayon.Lance` remplacent les noms et les requêtes
  recréés à chaque image. `--chrono` dit quel poste prend chaque image de plus de 15 ms.
- **Éboulis** : dessinés jusqu'à 340 m. À 400 m, les trois plus gros d'une planète ne changent qu'une poignée de pixels.
- **Recette** : rien ne se sème là où la roche couvre le sol ; une petite planète de mer cherche ses merveilles partout avant de renoncer ;
  un piège se confirme au mètre ; un lagon compte comme de l'eau, et la mer doit tomber à 5 points près, contre 20.
- **Recette de 1 à 200** : la lave et les bassins ne mordent plus les sentiers ; un pays de feu étroit reçoit un petit lac, tout volcan coule ;
  une chaîne de montagnes s'efface sous une cascade ; un monde de mer a toujours une merveille.
- **Outils** : `--recette --graines=34,110`, `--vite`, `--merveilles`, `--mer` ; captures `eboulis0l` et `eboulis0m`.
- **Reste** : une passe complète du ramasse-miettes peut encore coûter une image de 30 à 50 ms sur une machine très chargée.
- **Pente du départ** : ce contrôle-là ne contrôlait rien, voir §56.
- **Écarté à la fusion** : `HighMemoryPercent=99` dans le projet. Gain en jeu non prouvé, et une petite machine y perdrait sa marge de mémoire.

## 55. Cellule carnivore moins lente

- **Constat** : 40 parties par profil de joueur imité. Une débutante carnivore mettait 17,9 min en moyenne, jusqu'à 24,6, contre 11,7 pour
  une brouteuse ; 217 s au premier palier contre 60. Une partie entière de l'automate a dépassé 25 min.
- **Cause** : elle ne mangeait que ses prises, quand la brouteuse a toujours des algues autour d'elle.
- **Remède** : des lambeaux de chair à la dérive, douze au premier palier, quatre au dernier (`Ecosysteme.Lambeaux`), pour ce seul régime.
- **Après** : 13,9 min (9,0 à 20,3) pour une débutante, 10,2 pour une habituée. Elle chasse toujours : 44 proies par partie, contre 52.
- `--mesure` donne aussi les proies avalées ; capture `lambeaux`.

## 56. La pente mesurée pour de vrai

- **Défaut** : `Planete.Normale` et `Aplomb` attendaient un point du sol. Appelées avec une direction de longueur 1, elles tâtaient le terrain à
  l'autre bout de la planète et répondaient « plat » partout. La recette, les secrets, l'atterrissage et des essais s'y fiaient.
- **Correction** : une direction est ramenée au rayon ; un point du sol donne exactement le même résultat qu'avant.
- **Ce que cela a révélé** : un seul départ en pente de 1 à 200, graine 156, creusé par une carcasse marine posée à 42 m. Un lieu marin garde
  maintenant ses distances avec le départ ; graines 156 et 173 changées.
- **Arrivée choisie sur le globe** : le refus « Trop escarpé pour arriver là » n'avait jamais servi pour une pente. Le jeu cherche d'abord un replat à 30 m au plus ;
  sur trois mondes essayés, l'arrivée glisse de 3 à 6 m et seuls les sommets de plus de 30 m sont encore refusés.
- **Recette de 1 à 200, cuvettes comprises** : 0 défaut.

## 57. Le jour, la nuit, le temps qu'il fait

- **Cycle** : 34 min par tour, une vingtaine de jour. La première arrivée se fait au lever du soleil ; l'heure est gardée avec la partie.
  Même heure partout, à 35 min d'horloge près selon la longitude : sur une si petite planète, on dépasserait un vrai soleil en courant.
- **Temps** : brume, pluie, orage, neige, sable, par masses d'air qui dérivent ; on en sort en marchant. Chaque biome n'a que les siens.
  La pluie désaltère, le sable assèche ; vue, bruit et odeurs portent moins loin.
- **Bêtes** : la nuit, les troupeaux se serrent autour du nid, les carnivores rôdent plus large et se rapprochent du joueur. Des yeux luisent dans
  le noir. Un regard fait pour la nuit (loup, effraie…) y voit mieux.
- **Danger mesuré**, planète 7, à 40 m d'un nid de chasseurs, sans riposter : 24 approches par heure la nuit contre 6 le jour pour un poney ;
  environ 0,7 mort par nuit entière passée là. Peu de morts en tout : chiffre approximatif.
- **Outils** : `--heure=aube|midi|crepuscule|nuit|0 à 24`, `--meteo=…`, `--cycle` ; `--cycle --volet=heures`, `--volet=predation`.
- **Reste** : le grand prédateur affamé de la planète 7 ne tue souvent rien en 120 s ; aucune chasse entre bêtes n'a abouti d'elle-même pendant ces
  mesures ; la chimère cabrée au marais sur la planche est corrigée depuis (§58). Fluidité sur une vraie carte graphique non mesurée.

![](captures/97-jour-nuit-meteo.jpg)

## 58. Des pieds qui retrouvent le sol

- **Défaut** : une bête déplacée d'un coup (retour au point de départ, captures) gardait ses pieds à la hauteur de l'ancien sol, à près d'un
  mètre parfois. À l'arrêt, seul l'écart à plat était surveillé : elle restait cabrée pour toujours. Présent avant les raccords du §53.
- **Correction** : `Walker.Arrive()` remet pieds et tronc sur le nouveau sol ; au repos, chaque pied relit le sol à tour de rôle et refait un
  pas s'il le faut (`ProceduralWalker.Appuis.cs`). Des bêtes restées un pied en l'air sur une souche en profitent.
- **Essai** : `--essai --volet=aplomb`, 14 lieux et 47 corps dont 12 chimères, tolérance de 6 cm.
- **Reste** : 3 à 5 cm d'écart sur une pente de 28°.

## 59. Naissances sans à-coup, suite

- **Constat** : régler la marche d'une bête neuve prenait 10 à 25 ms d'un bloc sur une machine chargée. Le plus long : le voile des bêtes ailées, 16 ms.
- **Correction** : `ProceduralWalker.SetupParPas` rend la main entre les étapes, étalées sur plusieurs images. Pire étape : 7 à 8 ms.
- **Preuve** : la scène `Etapes.tscn` compare au bit près la marche obtenue, réglages et 6 s de vie : identique sur 99 bêtes.
- **Mesuré à la fusion** : 5,5 à 8,8 ms au pire sur neuf passes, dossier de jeu vierge compris. Une dixième a montré 23 ms à l'étape
  « contacts », planète 12 ; pas reproduit en cinq reprises, cause inconnue.

## 60. Des pattes qui épousent la pente

- **Constat** : tous les pieds restaient à plat en côte, et le ventre prenait une montée pour une marche à franchir. Loup et varan couraient
  au-dessus du sol : à 20°, 42 % des appuis décollaient en course montée.
- **Pied** : il s'incline avec le sol, de long et de travers, et sa place se décale d'autant (`Incline`, `ProceduralWalker.Appuis.cs`). Le nez
  d'une marche n'est pas pris pour une pente.
- **Tronc** : foulée plus courte en côte ; bêtes hautes plus droites en dévers, bêtes basses couchées avec la pente ; bipèdes penchés vers l'amont en
  montée, retenus en descente.
- **Mesures à 20°**, tous les terrestres, avant → après, prises juste avant un dernier réglage qui ne joue qu'au-delà de 31° de dévers :
  écart semelle-sol à l'arrêt 3,5 à 4,8 → 1,0 à 1,1 cm ; course montée 9,7 → 3,1 cm, appuis décollés 41,6 → 3,1 %. Le glissement monte un peu au
  pas en descente et de travers (0,5 → 1,2 cm/m ; seuil : 8).
- **Outil** : `Pentes.tscn` mesure et photographie les bêtes en pente.
- **Reste** : faucon, 36 % d'appuis décollés en course montée ; ara, lion, cimier, chimpanzé et casoar, 8 à 10 % ; à 35°, un tiers des appuis
  décollent encore ; crocodile, 7 cm d'écart au lieu le plus raide ; extrême 3321, tête secouée un peu plus qu'avant.

![](captures/98-pentes-avant-apres.jpg)

## 61. Des têtes bien portées

- **Constat** : une tête d'origine agrandie laissait le cou tel quel ; une tête étrangère, trop grosse ou trop petite, semblait posée dessus.
- **Cou** : il prend peu à peu la largeur du crâne (`Effile`). Grosse tête : la racine s'élargit aussi, les mèches grandissent moins que la chair.
  Petite tête : l'affinage part de plus bas, un cou trapu s'étire un peu. Un crâne à base plate redescend en grandissant (`Enchasse`).
- **Preuve** : la peau soudée des 50 animaux d'origine à 100 % est identique avant et après (`Etapes.tscn -- --maillages`). Pas de hausse mesurable
  du temps d'assemblage.
- **Faucon** : en course montée, 36 % → 0 % d'appuis décollés.
- **Reste** : ours à tête de corbeau, le poitrail fait une boule sous l'attache ; flamant à tête de corbeau ×2,5, le crâne reste posé ; loup à tête
  d'ours ×2,5, toupet derrière la tête ; homard à tête de poney, la tête pend sous la carapace. Extrême 3641 : sa tête bouge trop à l'arrêt
  (18,4 cm pour un seuil de 17 ; 13,3 avant), à cause de l'allongement du cou.

![](captures/99-tetes-bien-portees.jpg)
- **À la fusion** : la « course vers l'ouest » de l'essai des heures a échoué (514 m pour 720). Les cous n'y sont pour rien : la même version sans eux se
  coince aussi, selon le hasard du parcours. L'automate de l'essai contournait trop court une falaise en cuvette ; il élargit maintenant son détour tant
  qu'il bute. Seuils inchangés, quatre bêtes passent dans les deux sens.

## 62. Le monde chasse sans le joueur

- **Grand prédateur** : affamé sur la planète 7, il ne tuait souvent rien. Sa proie était dans une galerie, 16 à 33 m sous ses pattes ; vue de dessus
  elle semblait à 2 m. `Sauvages.Joignable` écarte ce qui est de l'autre côté de la roche, et il préfère une autre bête à celle qui vient de lui échapper.
  Trois tués sur trois sur les planètes 7, 5 et 12.
- **Meutes** : 1 % des tanières ont un troupeau à moins de 60 m, donc rien ne se passait sous les yeux du joueur. Toutes les 4 à 8 min environ, la
  tanière la plus proche d'un troupeau en vue envoie sa meute (`Sauvages.Chasse.cs`). Mesuré : 7, 10 et 4 chasses par heure (planètes 7, 5, 12), dont 6, 4
  et 1 réussies ; aucun nid d'herbivores vidé en une heure.
- **Joueur** : de jour, une meute partie pour un troupeau ne l'attaque qu'à moins de 9 m. Approches par heure : 3,3 le jour, 30 la nuit (12 lieux).
- **Arrivées** : un point choisi sur le globe ou un nid où l'on renaît pouvait tomber dans le talus d'une mésa, sans issue : 40 cas sur 40 posés exprès,
  0 après (`Semeur.cs`).
- **Essais** : `--vie --volet=curee`, `--vie --cycle --volet=chasses`, `--cycle --volet=arrivees`. Le volet `dangers` exigeait une rive à moins de 26° au
  lac de lave du cratère ; il prend maintenant la plus plate, 40° au plus. Il manquait au contrôle complet, comme `sols` et `faune` : ajoutés.
- **Reste** : les meutes ne partent jamais après les herbivores ailés ; 6 chasses réussies sur 7 sur la planète 7, un peu facile.

## 63. Jonctions de tête, suite

- **Petite tête** : le bout du tronc se resserre avec la racine du cou (`Resserre`) ; plus de boule sous la gorge de l'ours à tête de corbeau.
- **Tête géante** : le cou entre par l'arrière du crâne, et ses mèches restent dans l'enveloppe du crâne : ni toupet ni goitre.
- **Sans cou** : une tête d'animal à encolure se redresse (`Redresse`) et sa nuque reste dans le tronc (homard à tête de poney).
- **À l'arrêt** : une bête démesurée se redresse d'un trait et lève moins la tête. Extrême 3641 : 18,4 → 5,5 cm, seuil inchangé.
- **Revue** : 64 mélanges au hasard, jugés à l'œil sous un angle : 51 bons, 10 moyens, 3 mauvais dont 2 corrigés ensuite. Reste le poulpe ×2,6 sur linceul.
  Moyens restants : têtes marines géantes sur petits oiseaux, corolle ou poulpe sur rhinocéros, mentons au ras du sol.
- **Originaux** : les 50 peaux à 100 % sont identiques ; temps d'assemblage stable.

![](captures/100-jonctions-de-tete.jpg)

## 64. Un plantage du moteur, corrigé à l'export

- **Vu** : une partie de cellule arrêtée net (signal 11) au contrôle complet. La cause est dans Godot 4.5.1, pas dans le jeu : GodotSharp confie au
  moteur l'adresse brute d'un objet que le ramasse-miettes de .NET peut déplacer au même instant.
- **Reproduit** dans un projet vide, passages du ramasse-miettes forcés : 4 plantages sur 7 essais de 150 s, avec le même message. Avec le remède :
  0 sur 10. En jeu, une seule fois à notre connaissance.
- **Remède** : `tools/godotsharp` épingle ces adresses dans la bibliothèque livrée. `Chimere.csproj` le lance à chaque export ; si la bibliothèque n'a pas
  la forme attendue (autre version de Godot), l'export échoue au lieu de partir sans lui. Vérifié sur de vrais exports Linux et Windows ; macOS non essayé.
  Quatre parties entières jouées avec la bibliothèque corrigée : 0 échec.
- **Reste** : le jeu lancé depuis l'éditeur garde la bibliothèque d'origine. À signaler au projet Godot.
- **Hasard des essais** : `chasses` a compté une fois 0 réussie sur 9 (planète 5), puis 4 sur 11 à la relance ; `creux`, un loup arrêté une fois par
  une bête dans un boyau, puis deux passages sans défaut. Seuils inchangés.

## 65. Premier lancement et mémoire

Jeu exporté, dossier vierge, rendu par le processeur (pas de carte graphique ici), un seul essai de chaque.

| | avant | après |
|---|---|---|
| Menu affiché | 2,7 s | 2,2 s |
| Plus long arrêt du fil du jeu | 701 ms | 110 ms |
| Plus longue image figée au titre | 17,1 s | 7,9 s |
| Décor du titre complet | 26,9 s | **46,3 s** |
| « Nouvelle partie » jusqu'au premier pas | 32,3 s | **40,7 s** |
| Mémoire sur une planète | 3 016 à 3 078 Mo | 2 520 Mo |

- **Titre** : le menu passe avant la lecture des pièces ; la bête se calcule hors du fil (`Montage.cs`) ; les objets du décor entrent un par un.
- **Entrée dans un monde** : la fenêtre répond pendant la construction et un trait avance (`Patience.cs`).
- **Plus long ici** : le décor demande une centaine d'images de plus, chacune dessinée par le processeur. Une carte graphique devrait les passer en deux
  secondes environ : **à vérifier sur un vrai PC**. Sans gain là-bas, retirer `_lucarne` et `Devoile`. Mesure : `CHIMERE_GELS=130:World:0`.
- **Mémoire** : les lieux posés gardaient leurs triangles en C#. Sans affichage, environ 1 Go ; sur un vrai PC, estimation 1 Go plus 0,45 Go sur la carte.
  Cinq planètes de suite : +0,5 Mo par monde.
- **Une heure de balade** (nouvel essai, `--balade=60`) : +24 Mo si l'on ouvre la carte toutes les 20 min, car le jeu tasse alors sa mémoire ; +100 Mo sans
  aucune pause, au-dessus des 60 tolérés. C'est de la réserve .NET, pas des données retenues. L'essai suit le premier scénario.
- **Reste** : l'entrée dans la cellule fige environ 5 s ici.
- **Contrôle complet** : bon, extrêmes 40/40, sauf la partie sur terre : perdue en trois vies au combat (coup d'une bête du même groupe, puis la soif).
  Rejouée deux fois : une sans échec, une bloquée devant « La Voûte vivante ». Ce blocage est antérieur ; l'automate le contourne mal, correction en cours.

## 66. Le parcours d'un joueur, du menu au monde

- **Entrée dans la cellule** : maillages et décor calculés hors du fil du jeu. Ici, sans carte graphique, la plus longue image passe de 3,8 s à 1,0 s ;
  l'attente totale, de 7,0 à 9,8 s (images en plus, à vérifier sur un vrai PC).
- **Passages** (`Traversee.cs`) : cellule, choix du monde et atelier arrivent sous un noir avec un mot et un trait. Touches et clics y sont coupés.
- **Jamais d'écran noir bloqué** : une erreur en route ouvre quand même la scène si seul le dévoilement a échoué, sinon ramène au titre avec un mot.
  Preuve : 11 pannes provoquées par de vrais clics ; protection retirée, l'essai échoue bien.
- **Essai `Parcours.tscn`** : joue comme un joueur, vrais événements souris et clavier sur un dossier vierge : titre, cellule, reprise, choix du monde, atelier,
  monde, pause, reprise. 103 contrôles sans écran, 112 avec, 89 avec `-- --pannes`. La fin de la cellule est posée, non jouée. Les autres essais
  sautaient ces écrans.
- **Sans écran**, une erreur du rendu factice de Godot tombe au hasard (« unimplemented base type », 1 fois sur 7) : il range ses maillages sans verrou.
  Le vrai rendu a ce verrou ; en cas de doute, c'est l'essai avec écran qui fait foi.
- **Reste** : l'atelier prend un tiers de seconde d'un trait pour assembler la bête ; une image de 4 s ici quand le globe apparaît.

![](captures/101-parcours-joueur.jpg)

## 67. Rythme du troisième âge, eau des pays secs, pièges du terrain

- **Durée de l'âge III**, jouée par l'automate, une partie par case (le hasard fait varier une même graine de 5 à 10 min) :

| Graine | Terre | Eau | Air |
|---|---|---|---|
| 3, aride | 23,5 puis 13,2 min | 12,3 (version d'avant) | 20,0 |
| 7 | 29,7 puis 24,2 | 22,7 | 13,5 (version d'avant) |
| 11 | 16,4 | 14,7 (version d'avant) | 14,1 |
| 23 | 19,6 | non mesuré | non mesuré |

- **Visé : 15 à 20 min. Atteint en partie** : la graine 7 reste trop longue, à cause des retours au nid (600 m). Aucune mort dans ces six parties à terre.
- **Réglages** : tous dans `Core/Rythme.cs` (gains selon le milieu, seuils, soif, mort). La mort coûte 25 ADN au plus ; une victoire compte double ;
  un lieu loin du nid rapporte davantage.
- **Distances** : neuvième lieu à 550 m du départ au lieu de 800 ; eau des pays secs à 270 m au lieu de 480, neuf fois sur dix.
- **Indices** (`Pistes.cs`) : assoiffée, la bête remarque les traces de celles qui vont boire, une nuée au-dessus de l'eau ; arrêtée, elle flaire.
- **Pièges corrigés** : bête poussée à travers le terrain et murée dans une galerie ; bête clouée entre un versant et un rocher, entre des cristaux ou dans
  60 cm d'eau (elle s'arrache) ; nid vide à la toute première partie ; naissance marine dans un étang fermé.
- **Essais** : `--volet=pistes`, `--sonde`, `--pousse=reliefs`, `Partie --vers=Voûte` (Voûte vivante atteinte en 31 s), voir `spec-poc.md` 7.2.
- **Reste** : graine 7 trop longue ; 200 à 330 ADN non dépensés par l'automate ; âges IV et suivants non mesurés. Une partie « chair » a duré 36 min :
  un quart d'heure à courir après des proies.

![](captures/102-eau-des-pays-secs.jpg)

**Contrôle complet de cette fusion** : parcours, recettes, 66 mélanges, 40 extrêmes et quatre parties sans échec. Trois essais en échec, reproduits à chaque relance :

- **Boyaux** : le nouveau pied souterrain des grands reliefs perçait la voûte d'une galerie et la barrait. Plus de grand relief au-dessus d'une galerie peu profonde
  (`Semeur.SurGalerie`). Traversée réussie, 10 sur 10.
- **Aplomb après un saut** : bête apparue contre un obstacle, écartée de 6 cm, un pas pour se replacer. L'essai ne l'admettait qu'à partir de 10 cm ; il l'admet dès 4.
- **Traces vers l'eau, planète 3** : 11 trajets sur 13. **Non corrigé à ce stade** : une pente que la bête ne monte pas, et des traces jamais apparues.

En plus : une bête paisible au repos se pousse quand le joueur insiste (elle pouvait murer un boyau). Essai « cède le passage », planètes 5, 7 et 12.

## 68. Pistes de l'eau praticables, nid allié, ADN qui fortifie

- **Pistes vers l'eau** (`Pistes.cs`) : la recherche ignorait le dévers des versants, l'adoucissement coupait les virages à travers les rochers, et une ancienne piste
  à moins de 90 m empêchait d'en chercher une autre. Sur les graines 3, 7 et 11, 47 chemins sur 150 étaient impraticables ou frôlaient un obstacle ; plus aucun
  (`--volet=pistes --plans`, graines 7 et 11 mesurées avant la dernière retouche). Suivis en vrai : 13 sur 13 (graine 3, 11 avant) et 14 sur 14 (graine 7).
  Prix : des chemins plus longs, 73 s de marche en moyenne contre 48 sur la graine 3.
- **Nid allié** : `N` change de corps chez une espèce alliée (lien plein, nid habité). La bête y rouvre les yeux ; morte, elle renaît au nid d'origine.
  Interrupteur `Rythme.EvolueChezAllies`. Graine 7 : 19,9 à 26,6 min contre 24,2 et 29,7, un gain qui reste dans le bruit.
- **ADN non dépensé** : dès l'âge III, la moitié ne trouvait pas d'emploi (`World.tscn -- --etal`), car une pièce ne coûte que la différence avec l'ancienne. Gardé, il
  fortifie : +4 % de vie et de force par cent, 20 % au plus (`Rythme.AdnFortifie`). Le conseil ne parle plus que de formes vraiment plus fortes.
- **Chasse** (`--volet=gibier`) : un loup de départ prend 11 ou 12 petites proies sur 12, en 7 à 21 s. La partie « chair » de 36 min venait de l'automate ; 17 à 24 min.
- **À juger en jouant** : à l'âge VI, un corps acheté au mieux encaisse 25 morsures du pire chasseur ordinaire (calculé, pas joué). Le seigneur tue toujours en 4 coups.

**Contrôle complet du §68** : aucun échec (parcours, 27 essais du monde, 66 mélanges, 40 extrêmes, quatre parties, 24 fermetures). La partie terre a duré 43,7 min
contre 21,8 au contrôle précédent : l'automate cherche son combat loin du nid, dans un pays pauvre en proies, et meurt deux fois de faim. À éclaircir.

## 69. Appuis en pente, mélanges moyens, phoque et narval

- **Appuis** : la hauteur du tronc se lisait aussi sur les pieds levés, qui visent plus haut en côte. Course montée à 35°, appuis décollés en moyenne :
  42,8 % puis 0,5 ; de biais, 18,9 puis 0,2. Cas à plus de 5 % : 70 puis 0 à 35°, 6 puis 0 à 20°. Crocodile et varan ne dressent plus la gueule au ciel.
- **Mélanges** : une tête étrangère peut se réduire jusqu'à 0,42 (0,75 avant), une tête ronde reprend un peu de volume, une nageoire étrangère fait près de la
  moitié du tronc. Seule la taille d'origine change ; la molette s'y multiplie.
- **Pièces** : taches du phoque inégales, échine du narval à peine cambrée, ara qui mange la pointe du bec au sol.
- **Reste** : mentons au ras du sol de quelques têtes agrandies plus de deux fois ; nageoires de narval invisibles sur le gorille ; extrême 2713 à 64 % d'appuis décollés
  à 35° ; effraie à tête de rascasse qui sautille en montée ; faucon en travers à 35°, 5 %.

![](captures/103-appuis-et-melanges.jpg)

Contrôle complet du §69 : parcours, monde, 66 mélanges, garde et fermetures bons ; créatures extrêmes 39 sur 40 ; partie à terre 27,6 min. Deux échecs :

- **Chasse de la planète 12** : vrai défaut, rare et ancien. Un prédateur bas sur pattes restait figé au bord d'une bande d'eau étroite : la rive d'en face,
  vue 90 cm plus loin, était bonne, mais chaque pas vers elle était refusé. Il franchit maintenant ces gués (`Sauvages.Passe`, `gue`), et renonce au bout de
  trois secondes devant une eau sans passage. Quinze chasses sur quinze réussies, sans arrêt.
- **Partie dans l'eau** : deux erreurs du rendu factice du moteur (`--headless`), déjà connues ; la partie elle-même n'a aucun échec.

## 70. Le flair ne ment plus, âges IV et V mesurés

La partie à terre de 43,7 min (§68) avait deux morts de faim. Elles venaient de l'automate, qui partait boire à 300 m sans manger malgré le conseil. Mais la
recherche a montré que le jeu trahissait d'autres bouches que la sienne :

- **Pays sans nourriture** : un cerf en plein désert, dans la neige ou sur un lagon flairait dans le vide (34 endroits sur 70, planète 7). Il sent maintenant de loin
  le pays qui le nourrit, par un chemin praticable (`Pistes.Vivres.cs`) : 0 sur 112, cerf et ara, planètes 3 et 7.
- **Odeur en ligne droite** : elle butait sur une paroi dans 10 à 15 endroits sur 112. À pattes, elle suit un chemin que la bête peut prendre.
- **Avertissements** : « tu as soif » venait à 30 % quelle que soit la distance. Le seuil dépend désormais du chemin qui reste, et le conseil nomme le manque le plus pressant.
- **Îles** : la piste de l'eau passe par les bras d'eau les plus courts quand rien d'autre n'y mène.

Partie à terre : 16,8 à 51,9 min sur douze exécutions identiques avant les corrections de l'automate, 18,4 à 22,8 sur huit après.

| Milieu, planète | Parties | Âge IV | Âge V |
| --- | --- | --- | --- |
| Terre 7 | 6 | 16 à 22 min | 12 à 20 min |
| Terre 3 | 4 | 12 à 17 min | 16 à 38 min |
| Eau 7 | 2 | 10 min | 15 min |
| Air 3 | 2 | 14 à 15 min | 15 à 17 min |

Restent : noyades au pied de « La Grande Chute » (5 parties sur 6, planète 7) ; eau trop loin à 5 endroits du désert sur 50 ; lieux de neige presque hors de portée d'un herbivore
à 400 m et plus ; âge V long, l'ADN s'y gagnant surtout en marchant ; quelques chemins d'eau qui frôlent un obstacle.

**Contrôle complet du §70** : essais du monde, 66 mélanges, 40 extrêmes, quatre parties (terre 20,9 min, eau 36,8, air 21,9), garde et 24 fermetures bons. Un parcours sur quatre
a manqué « Choisir un monde » au premier essai : le robot mesurait le bouton avant sa mise en page et cliquait à côté. Il attend maintenant que le bouton soit en place ; sept
parcours de suite sans échec.

## 71. Noyades, eau du désert, où aller aux âges IV et V

- **Noyade** (`Survie.Nage.cs`) : une bête essoufflée qui tombe à l'eau a un répit de 20 s au plus, une fois par minute, calculé sur la rive la plus proche (60 m au plus).
  Poney, planète 7 : 24 chutes sur 67 survivaient, 66 sur 66 maintenant ; « La Grande Chute », 3 sur 14 puis 14 sur 14. Au large, elle coule toujours (`--volet=noyade`).
- **Désert** : les traces de l'eau se montrent d'autant plus tôt que l'eau est loin, et des points d'eau se cachent au pied des grandes dunes.
  Endroits perdus d'avance : 5 puis 0 sur 50 (planète 7), 1 puis 0 (planète 3).
- **Où aller** (`Guide.Cap.cs`) : passé les premiers pas, le conseil propose un but à la fois, d'abord un lieu dont la bête peut revenir (eau, faim et nage comptées),
  sinon une rencontre toute proche. Les lieux lointains restent, annoncés comme tels.
- **Quatorze lieux de plus** entre 300 et 1 050 m du nid, en fin de liste : les parties gardées retrouvent les leurs.
- **ADN à terre** : multiplicateur général en baisse (âge IV 1,2 puis 0,8 ; V et VI 1,4 puis 1,1), rencontres × 1,3, prime à la première victoire sur une espèce.

| Milieu, planète | Parties | Âge IV | Âge V |
| --- | --- | --- | --- |
| Terre 7 | 3 | 11 à 12 min | 12 à 20 min |
| Terre 3 | 4 | 15 à 17 min | 11 à 19 min |
| Mondes tapés, terre | 2 | 16 à 18 min | 10 à 13 min |
| Air 3 | 1 | 13 min | 15 min |
| Eau 7 | 1 | 10 min | 15 min |

L'automate suit maintenant le conseil, ce qu'il ne faisait pas : une part du gain sur le §70 vient de lui. Aucune mort dans ces onze parties. Une chasse proposée sans fin a laissé
8,9 min de vide ; elle est abandonnée au bout de 150 s, réglage qu'une seule partie à terre a joué.

Restent : à terre, sept parties sur neuf ont encore un vide de plus de 3 min (3,3 à 5,1 min, trajets de 600 à 800 m) ; une anse aux bords raides (planète 7) ; un chemin d'eau
sur cinquante bute au départ de la planète 3, aucun avant.

![](captures/104-lieux-des-derniers-ages.jpg)

**Contrôle complet du §71** : parcours, 28 essais du monde (dont les noyades), 66 mélanges, garde et 24 fermetures bons ; parties sans échec (terre 24,9 min, eau 33,0, air 24,5).
La partie en vol porte trois erreurs du rendu factice du moteur (`--headless`), déjà connues. Créatures extrêmes : 39 sur 40, un défaut léger (4503).

## 72. Queues lourdes, mentons, nage des cétacés

- **Queues de reptile** (`ProceduralWalker.Queue.cs`) : greffée sur une bête haute, une grosse queue retombe en courbe au lieu de rester tendue comme une bûche.
  L'orientation choisie dans l'atelier s'ajoute à cette chute : la queue suit l'anneau sans sauter. En montée et en descente à 30°, sa pointe ne traverse pas le sol.
- **Mentons** : une tête démesurée remonte sur son attache, à taille égale, tant que le bout du cou reste dans le crâne. Du jour dessous sur les douze têtes regardées.
- **Nage** (`ProceduralWalker.Croisiere.cs`) : narval, orque et phoque s'étirent dans l'axe de leur route, et la queue bat autour de lui.
- **Pattes inégales** : la courte ne lève plus le pied à la hauteur des longues. Au pas, un bipède garde toujours un pied au sol en côte.

| Cas | Avant | Après |
| --- | --- | --- |
| Extrême 4503, virage serré : plus grand saut d'un os en une image | 45° | 35° |
| Extrême 2713 à 35°, pieds décollés : course montée, course en biais, arrêt en biais, pas en biais | 64, 48, 50, 40 % | 24, 28, 0, 6 % |
| Effraie à tête de rascasse, montée à 18°, temps en l'air | 20 % | 5 % |
| Faucon, course en travers à 35°, pieds décollés | 5 % | 0 % |

- **Couleurs au cou** : la collerette prend la teinte de l'encolure, et les facettes isolées de l'autre couleur s'estompent.

Restent : l'extrême 2713 enfonce encore ses pieds avant de 9 à 14 cm à 35° ; l'extrême 2708 a le ventre 7 cm dans le sol sur des marches. Dans l'art 05, la bête entière partage une
robe ; ici chaque pièce garde la sienne, ce que l'atelier de peinture permet d'unifier.

![](captures/105-queues-mentons-nage.jpg)

**Contrôle complet du §72** : tout bon, 40 extrêmes sur 40 (graines 4601 à 4640). La partie à terre porte des erreurs du rendu factice (`--headless`), dont une au libellé nouveau
(« wrong RID ») ; rejouée sans écran puis avec le vrai rendu, elle n'en montre aucune en jeu. Avec le vrai rendu, en revanche, le jeu ne s'est pas fermé après « Quitter » : voir §74.

## 73. Au bord du chemin, et l'âge VI mesuré

- **Trouvailles** (`World/Vestiges.cs`) : après 65 s sans rien vivre, quelque chose attend plus loin au bord de la route. Onze sortes : ossements, traces, nid abandonné, dalle gravée,
  source cachée, mue, crâne sur une perche, tertre, roche recousue, bête enlisée, corps à la dérive. Quatre phrases chacune, 2 ADN, aucun marqueur. Elles restent en place.
- **Plus rare** : une forme sans tête regarde passer, puis tombe en poussière ; ou toutes les bêtes en vue fuient du même côté.
- **Chemins** : les routes du conseil évitent les corniches et les sorties d'eau raides ; l'endroit enclavé de la planète 3 a son chemin vers l'eau, cinq mètres plus bas.
- **Vide vécu** : temps entre deux découvertes, victoires, trouvailles, apparitions ou attaques subies. Repas, eau et ADN seuls ne comptent pas.

| Partie | Âge IV (min) | Âge V (min) | Pire vide vécu (min) |
| --- | --- | --- | --- |
| Terre 3 | 11,2 et 15,1 | 13,3 et 11,4 | 2,5 |
| Terre 7 | 11,1 et 12,2 | 10,7 et 11,3 | 2,3 |
| Monde tapé 7, terre | 21,0 | 13,0 | 3,7 |
| Eau 7 | 9,4 | 13,9 | 2,7 |
| Air 3 | 11,6 | 14,1 | 2,3 |

**Âge VI** : il ne finit pas ; « La lignée s'éveille » s'affiche dès son début. En 40 min : 25 ADN par minute, aucune mort, un quart des lieux connus (deux parties vieillies d'office).

Restent : l'âge V à terre dure 11,9 min en moyenne, sous les 12 visées ; « Les Mille Aiguilles » (planète 7), où l'essai de marche reste coincé à 17 m du cœur.
La fuite commune des bêtes n'a pas été vue en image.

![](captures/106-au-bord-du-chemin.jpg)

## 74. Une fenêtre qui ne se fermait plus

Une partie jouée avec le vrai rendu ne s'est jamais fermée après « Quitter ». Rejouée trois fois en entier, elle bloque deux fois : tous les fils dorment, le principal attend les
ouvriers du moteur.

- **Cause** : elle est dans Godot 4.5.1 (`WorkerThreadPool`). À la fermeture, chaque ouvrier est réveillé une seule fois et ne se déclare libre que si les files sont vides. S'il reste
  une tâche secondaire en attente, comme un nuanceur en cours de compilation, il se rendort et plus rien ne le réveille. Un projet vide de dix lignes suffit à le montrer, à chaque fois.
- **Quand** : surtout en quittant juste après l'ouverture d'une planète.
- **Remède** (`Core/Menage.cs`, `Ecoule`) : avant de rendre la main, le jeu pose une dernière tâche dans cette file et attend qu'elle passe ; plus rien n'est alors en attente.
- **Essai** : `--file=12` pose douze tâches lentes à la fermeture. Sans le remède, le jeu reste bloqué ; avec lui, il se ferme en 2,5 s, et en 0,1 s d'ordinaire.
- **Rejouées** avec le vrai rendu, les trois parties entières se ferment ; la file gardait chaque fois 0,2 à 0,7 s de travail.

**Contrôle complet des §73 et §74** : tout bon, 40 extrêmes sur 40 (graines 4641 à 4680), quatre parties sans échec, sauf un essai : choisir où poser une trouvaille pouvait prendre
24,6 ms d'un coup, dix sur une machine au repos. Le choix essaie désormais une distance par image, et l'objet se sculpte sur un autre fil : moins de 5 ms.
Deux parties sur l'âge IV confirment la pose en jeu : neuf trouvailles posées, cinq vues, jamais plus de 2,5 min sans rien vivre.

**Paquets** (`tools/exporter.py`) : celui de Linux passe le parcours des écrans et la fermeture provoquée. Il écrit dans son journal une erreur que l'éditeur ne montre pas, trois fois
sur le parcours (« nonexistent connection », `focus_entered`) : le moteur défait un lien déjà défait en changeant d'écran, sans effet sur le jeu. Windows et macOS n'ont jamais été lancés.
