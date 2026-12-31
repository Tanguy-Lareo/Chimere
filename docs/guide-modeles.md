# Sculpter un animal définitif

But : un modèle qui soutient la comparaison avec son artwork (images 09 à 11 et 18), dans le jeu, assemblé.
Esthétique naturaliste, pas l'absurde de Spore. Exemple complet : `tools/blender/loup.py`.

## 1. La boucle de jugement (obligatoire)

Un modèle n'est livré que lorsqu'il soutient la comparaison côte à côte. Le loup a demandé une douzaine de tours.

1. **Générer** : `blender -t 1 -b --python tools/blender/generate_all.py -- loup --no-render`, puis `cd game && godot --headless --import`
2. **Rendre et mettre côte à côte** : `python3 tools/planche_modele.py loup --out=/dossier`
   (jeu, même pose, même angle, même lumière que l'artwork). `--blender` saute l'export et l'import, mais rend plus lentement (1 min 30).
3. **Critiquer par écrit**, dans cet ordre, sans rien excuser :
   silhouette (la superposition dédouble les contours), tête, attaches (cou, épaule, hanche, queue), pelage, pattes, teintes.
4. **Corriger** les deux ou trois plus gros écarts, reprendre en 1. Si deux tours ne changent rien, changer de méthode.

Avant de juger, régler l'animal dans `ANIMAUX` (`tools/planche_modele.py`) :

- `corps`, `tete` : cadres dans l'artwork, en pixels. Ceux des 11 autres animaux sont posés à l'œil, à vérifier.
- `trois`, `tete_cam` : azimut, élévation, y, z, hauteur cadrée. Les artworks sont vus presque à l'horizontale (2°), de loin.
- `pose` : avance de chaque pied. `regard` : tête tournée. Sans elles, on corrige des défauts qui n'existent pas.

Pièges : un rendu Blender flatteur ne prouve rien, la soudure du jeu change les jonctions. Mesurer les teintes
sur les deux images plutôt que les estimer : sur le loup, l'œil se trompait de 20 à 30 %.

## 2. Relever l'artwork

Agrandir l'image, noter en mètres garrot, croupe, truffe, œil, commissure, jarret, bout de queue.
Tout l'animal se décrit dans **un seul repère** : x gauche, y avant, z haut, sol z = 0. Les points d'articulation
en tête de fichier servent à la fois de pivots et d'ancres ; `Animal.piece` retranche l'origine de chaque pièce.

## 3. Fabriquer une pièce (`atelier.py`)

| Étape | Outil | À savoir |
| --- | --- | --- |
| Anatomie | `Volume` : `ell`, `chain`, `plane`, `cut_ell`, `cut_chain`, `tranche` | `k` = largeur du fondu (m). Des masses larges qui se recouvrent ; trop de petites font des saucisses. |
| Facettes | `fini(vol, tris, voxel, couleur, limites)` | `tris` compte la moitié x ≥ 0 si symétrique. `doux` haut = grands plans calmes, `regul` haut = triangles réguliers. |
| Grands plans | `taille(vol, plans, voxel, robe, zone)` | Polygones plats irréguliers, un ton par plan : le rendu des artworks. `zone(p, n)` renvoie un nom ; chaque zone devient une arête nette. Lion, ours, sanglier. |
| Couleurs | `couleur(p, n)` ; `limites` = fonctions signées | Chaque limite devient une arête nette. Petite tache : `(fn, colle, fin)`, coûteux. |
| Creux minces | `cage(sections)` | Oreilles, paupières, membranes d'aile. |
| Relief semé | `meches(vol, Pelage(...), nuage(vol), graine, sur=ensemble())` | Voir § 4. |
| Relief posé à la main | `touffe(vol, [(racine, pointe, largeur, couleur)])` | Favoris, barbe, toupet : ce qui fait le caractère. |
| Dur | `griffe`, `lisere`, `teinter` | Griffes, dents, cornes, tour d'œil. `lisere` se vrille quand la ligne se redresse à la verticale : pour une défense, `cage` à sections calées (sanglier). |
| Œil | `oeil(R, dehors, dedans, iris…)` | Paupières et iris facettés, contour dessiné à la main. |
| Rapporté | `pose(maille)` | Truffe : posée sur la chair sans être soudée. |

Deux pièces qui se recouvrent (croupe et cuisse, tronc et cou) doivent prendre leur couleur dans **la même fonction
de la position**, sinon la soudure donne un damier.

## 4. Pelage, plumes, écailles

`Pelage(ou, sens, long, large, couleur, leve, epais, pas, forme, droit…)`

- `droit=True` : lames tendues, étagées comme des tuiles, dont la pointe casse la silhouette. Cou, poitrail, queue, crinière.
  Sans lui, la mèche épouse la peau : poil couché, écailles.
- `sur=ensemble()` : volume de l'animal monté. Sans lui, les mèches du cou finissent enterrées sous le poitrail.
- `forme` : `meche`, `meche_courte`, `lame` (large feuille : crinière, crête, jarre), `plume`, `ecaille`. Les deux dernières n'ont pas été éprouvées.
- Lisibilité : racine sombre, pointe claire, deux pans de tons différents (`deux_tons`). Peu de grandes mèches (9 cm
  de large sur le loup) valent mieux que beaucoup de petites.
- `ou` renvoie une densité : zéro là où l'artwork montre des plans nus (flanc, cuisse, pattes).

Piste, non essayée : aigle, `plume` par rangs, rémiges à la main.

### Cuir, écailles, plaques (varan, dragon, rhinocéros, crocodile)

- `filets(m)` : le jeu trace un trait clair sur les arêtes, sombre dans les plis. Pour l'écaille ; sur du cuir lisse
  il fait « porcelaine fêlée » (le rhinocéros s'en passe).
- `mosaique` + `nervures(groupes=…)` : petites écailles peintes, cernées. `pan` : écus dessinés point par point ;
  `dragon.ecailles` les range en quinconce sur un membre, `dragon.plastron` fait les bandes du ventre, `epine` les crêtes.
- `coque` : grande plaque en surplomb, posée sur la jonction d'un membre (épaulière du rhinocéros). Un relief taillé
  dans la `Robe` à cet endroit est lissé par la soudure du jeu. `rhinoceros.ride` : pli de peau posé.
- `cuirasse` : vraies plaques rangées en anneaux autour d'un axe (crocodile). La peau dessous est sombre et en retrait,
  elle fait le joint. Alpha 0,95 partout : chaque coin de plaque suit la peau au lieu de bouger d'un bloc. Près des
  membres, exclure les plaques avec `coins` ; un volume de patte n'existe que côté x > 0, tester avec `abs(x)`.
- Créature toute en longs pans (coureur, planche 15) : `coureur.fut` (os à pans), `coureur.dalle` (plaque dessinée pan par pan sur les
  points relevés de l'artwork, `vu`), `souligne` (trait clair pour `Dur` et `Poil`). Une « cage » en `Robe` garde de grands triangles que
  le congé de soudure déforme : `fend` les recoupe à plat (5 à 10 cm). Plus fin, les pans fondent en galets. Sur une cuisse,
  la plaque se met en `Dur` : elle suit l'os d'un bloc ; en `Poil`, chaque coin suit la peau et elle s'étire en lanières.
- Yeux de plus : pièces `yeux2`, `yeux3`, avec `siege` comme les cornes. Petit bras qui ne porte rien : catégorie « bras » et portance 0.
- Bout fin (queue) : baisser l'épaisseur de fusion du dernier tronçon, sinon la peau s'ouvre et laisse des lames vides.
- Une queue modelée enroulée se déroule d'elle-même en marche. Une langue se pose sur la tête, pas sur la mâchoire.
- Une grosse queue de reptile greffée sur une bête haute retombe d'elle-même vers le sol (`LaissePendre`). La modeler droite ou enroulée, jamais déjà tombante.
- Un marin à caudale plate peut être modelé dressé ou cambré : en pleine eau, tronc, cou et queue reviennent dans l'axe (`MesureAxe`).
- Une tête agrandie remonte sur son attache tant que le bout du cou reste dans son crâne (`Hisse`) : garder un arrière de crâne plein, pas seulement une crinière.
- Ailes : nœuds `Aile_L` et `Aile_R` dans la pièce de dos ; ils battent seuls.
- Os d'un membre de longueurs voisines (cuisse ≥ 60 % de la jambe) : sinon la patte ne se replie pas et le pied s'enfonce.
- Croupe et poitrail remontent au-delà des pattes : ce qui dépasse en porte-à-faux racle les bosses dans les mélanges.
- Cheville basse (5 à 6 cm sur une patte de 35) et en retrait du genou : sinon l'animal d'à côté, dressé dessus, patine.
- Caler les cotes : projeter les points relevés sur l'image avec la caméra de la planche fait gagner trois tours.

Singes (chimpanzé, gorille) :

- Regard : la paupière haute coupe le tiers supérieur de l'iris, orbite presque noire. Un iris vu en entier donne l'air ahuri.
- Narines et rides : `lisere` posé sur la peau par `vol.poser`, en partant de points tout près d'elle. De loin, ils convergent.
- Doigts : une chaîne par doigt, `k` presque nul, un sillon creusé par `cut_chain` et peint en sombre, `doux=0`.
- La lèvre (`_levre`) s'arrête à la commissure puis plonge : la joue cache l'arrière de la mâchoire, sans fente jusqu'à l'oreille.
- Pelage fait de grands plans : `filets(fini(...))` avec peu de facettes, et quelques `touffe` là où l'artwork casse la silhouette.


## 5. Contraintes du jeu

- Matières : `Robe` (chair, soudée), `Poil` (relief, jamais soudé), `Dur`. Pas de `Peau` sur un modèle définitif.
- Budgets : `BUDGET_DEFINITIF` dans `verify_glb.py`, 17 000 triangles pour l'animal entier (loup : 12 872).
- Nœuds et ancres : spec § 3.2. Membre en `Upper`, `Lower`, `Foot` ; queue en `Seg1` à `Seg3` ; mâchoire `Jaw`.
- Gueule fermée au repos : lèvre du crâne et lèvre de la mâchoire suivent la même courbe (`_levre`).
  Le jeu protège du congé du cou tout ce qui est devant la charnière.
- La mâchoire doit être plus étroite que la babine sur toute sa longueur, sinon son dessus noir se voit de côté comme un trou.
  Derrière la commissure, la joue descend plus bas que la fente (`_babine`).
- Une chair soudée (`Robe`) doit être une surface fermée stricte : une arête partagée par plus de deux faces, ou un trou, et
  toute la pièce disparaît à la soudure du jeu. `taille` s'en assure ; une maille faite à la main, non.
- Une crête ou une bosse propre à l'animal va dans le corps : une pièce `dos` n'est pas montée sur l'animal pur.
- Les dents dépassent quand la gueule s'ouvre, pas quand elle est fermée.

### Paire du milieu (six pattes)

- Rien à modeler ni à écrire : toute patte ou pied qui va à l'avant ou à l'arrière se clipse aussi au milieu (`milieu`, `pied_milieu`).
  L'emplacement s'ouvre sur les corps dont l'animal a des membres avant et des jambes arrière ; ni oiseaux, ni nageurs.
- L'ancre se calcule à mi-chemin, sous la peau du flanc. Un corps dessiné pour six pattes peut poser la sienne : `Anchor_milieu_L`.
- La patte prend la longueur que demandent les deux autres paires, et sa cuisse s'affine si elle empiète sur ses voisines. Il faut quand
  même de la place : sur un tronc court et de grosses cuisses (crocodile), les trois se touchent.
- Essai : `--creature=loup+milieu:ours` (banc, film, mélanges), ou un septième champ à `mix-…`.
- Animal né à six pattes (`blinde.py`) : le corps pose son `Anchor_milieu_L`, et la fiche de la patte et du pied portent `milieu` (`AuMilieu`) dans `gen_fiches.py`.
- Trop courte pour toucher le sol (moins de 85 % de ses voisines), la paire du milieu pend sous le ventre comme de petits bras (`Pend`).

### Carapace de tuiles (blindé)

- Pièce `dos` de catégorie « carapace » : chaque tuile est un volume fermé d'un seul bloc, en `Poil`, alpha 0,5, racine à l'avant, pointe vers l'arrière ;
  l'échine pointe vers le haut du modèle. Sur un autre corps, `Carapace.cs` replante chaque tuile sur la peau et la met à sa mesure : rien à prévoir dans le modèle.
- Le corps, dessous, est complet et peint : la carapace s'enlève.
- `blinde.PROFIL` décrit cou, tronc et queue d'un seul trait ; `peau(y, u)` en donne un point, `tuile` y pose une tuile.

### Anneaux et gueule en pétales (corolle)

- Dos d'anneaux : même recette que la carapace, mais le maillage s'appelle « Anneaux ». Des cerceaux déplacés d'un bloc se disloqueraient :
  sur un autre corps, `Carapace.Drape` garde à chaque point sa place le long de l'échine, son angle et sa hauteur au-dessus de la peau. Chaque lame passe sous la suivante d'au moins un tiers : elles coulissent à la marche.
- Gueule en pétales : pièce `bouche` avec `Volet1..n`, `Ferme1`/`Ouvert1` et un nœud `Jaw` (le gosier, qui avance quand la fleur s'ouvre). Fermée, elle doit être un bouton plein :
  sur une autre tête, il grossit pour enfermer tout le museau. Gestes : `ProceduralWalker.Petales.cs`.

### Vessie (souffleur)

- Pièce `dos` de catégorie « vessie » : un « Socle » de chair, soudé au dos, et un maillage `Vessie1` en `Dur`. Le jeu donne à celui-ci une matière translucide (`vessie.gdshader`) :
  l'alpha des couleurs dit l'épaisseur, 1 pour ce qui est opaque (nervures, ponte). Dans le maillage, l'opaque vient d'abord, la membrane en dernier.
- Une seule paroi, volume fermé : le moteur dessine le fond, puis le devant. Nervures couchées sur les facettes, pas sur la forme lisse, sinon elles flottent.
- Sur un autre dos, `AssoitVessie` resserre le col et lui fait épouser l'échine. Souffle, enflure et décharge : `ProceduralWalker.Vessie.cs`.

### Voile, filaments, bête suspendue (linceul)

- Pièce `dos` de catégorie « voile » : un seul maillage `Voile`, modelé ouvert, et par nervure une file de nœuds vides `Nerf1_0` à `Nerf1_3` (trois os et la pointe), droite vue de dessus.
  Le jeu y met la matière translucide de la vessie : alpha 1 pour une nervure pleine, moins de 0,97 pour la membrane.
- Une bête sans patte au sol qui la porte flotte (`Creature.Suspendue`) : le tronc monte à chaque contraction. Sur les autres, `ProceduralWalker.Voile.cs` calcule un suaire :
  chaque nervure descend autant que le permet la silhouette de la bête, vue de dessus. Aucun angle à écrire, quel que soit le corps ou la taille.
- Filaments : des antennes (`Bras1`, `Os1_0`…) avec, à côté, un nœud vide `Pend` : ils tombent, traînent au sol et s'écartent en filet à la menace. Deux sections de maille par os au moins.
- `"levre": True` dans la fiche : posée sur une autre tête, la pièce va à la babine (barbillons, filaments) au lieu du front.
- Nés d'un museau étroit, les filaments s'ouvrent en éventail, dans l'ordre où ils sont plantés. Une nervure de voile qui atteindrait la tête est réduite pour s'arrêter à la nuque.

### Volets et antennes (veilleur)

- Volet mobile : un maillage `Volet1`, `Volet2`… posé sur sa charnière, et sous lui deux nœuds vides, `Ferme1` et `Ouvert1`. Le jeu le tourne de la première
  direction vers la seconde : aucun angle à écrire. Sur une tête ou une bouche, c'est une porte : elle s'écarte aussi pour manger. Ailleurs, elle s'ouvre à la menace et au coup.
- Antenne : un bras souple comme celui du poulpe (`Bras1` et sa chaîne `Os1_0`…), sur une pièce posée (`cornes`). Elle garde sa pose modelée et ondule.
- Une pièce à plusieurs nœuds posée sur une tête passe par `veilleur.en_place`, qui affiche aussi son `siege`.
- Ouvert, un volet montre la même face que fermé. Ce qui doit surprendre se cache dessous : des lames de chair, qui paraissent entre les volets.

### Lames couchées, gueule en gouffre, coudes écartés (avaleur, cisaille, enlaceur, cimier)

- Vide `Couche1` près de `Volet1` : la lame est une nageoire ou une queue. Elle bat lentement au repos, se plaque à la vitesse, s'ouvre à la menace et au coup. Posé sur la pointe au repos, il vaut « presque fermée ».
  Sur une queue, ces lames ne comptent pas comme une collerette (`Volet.Queue`) : la bête garde sa propre menace.
- Vide `Gouffre` dans la mâchoire : la gueule s'ouvre à 50° au lieu de 28°. Modeler le gosier et l'attache des bajoues en conséquence.
- `COUDES_ECARTES` : coudes et genoux hors du plan de la patte (posture de gecko). Partout ailleurs, hanche, genou et cheville gardent le même x.
- Pièce de tête à plusieurs nœuds (éventail, crête) : `avaleur.en_place` la pose comme le jeu et affiche le siège à recopier dans `gen_fiches.py`. À x = 0, garder la pièce unique et le siège loin des plaques d'arcade,
  qui faussent la normale : une crête couchée se retrouverait dressée.
- Hautes pattes sans air grêle (cimier) : la masse va dans l'épaule et la cuisse, deux fois plus larges que le genou ; le bas s'affine seul. Tibia couché vers l'arrière et longs orteils : `LivingSkin.Orteils` les laisse au pied.

### Se hérisser (menace)

- Rien à modeler : toute mèche de `POIL` et toute tuile se dresse toute seule quand la bête menace (`LivingSkin.Herisse.cs`). La mèche pivote de sa racine (alpha 0) à sa pointe (alpha 1), la tuile tient par l'avant.
- Les gestes viennent des pièces portées (`ProceduralWalker.Menace.cs`) : collerette, tuiles, ailes, crins, crocs, cornes, sabots, tentacules. Une pièce nouvelle n'a rien à déclarer.
- Voir : `Film.tscn -- --creature=lion --action=menace`. Effet en jeu : `World.tscn -- --planete=7 --essai --vie --volet=menace`.

### Marins (requin, orque, tortue)

- `fuseau` : tête, cou et corps taillés dans les mêmes courbes (dessus, dessous, largeur) ; ils se raccordent sans marche.
  `voile` : nageoire en aile, bord d'attaque épais ; `rentre` l'amincit au coude, sinon la soudure y laisse un cran.
- Une tête de marin est plus large que tout cou de terre : `col_de_nuque` resserre la nuque et la gorge derrière elle. Contrôler `loup+tete:requin`.
- Caudale à plus de 12 cm de la dernière articulation, sinon la soudure la pince. Le jeu lit le sens du battement dans sa forme.
- Taches franches : `tache`, plaque de couleur posée. Peinte sur la peau, leur bord est mangé près des jonctions ; peindre aussi la peau dessous.
- Carapace : `tortue.ecu` et `tortue.marginal`, un écu par contour, liseré clair compris. Facettes d'un même écu à sommets partagés :
  l'export oriente les faces pièce par pièce, un triangle isolé peut partir à l'envers et disparaître en jeu.
- Nageoire : nœuds `Upper` et `Lower`, pas de `Foot`, catégorie « nageoire ». Planche : clé `flotte`, pour photographier la bête au-dessus du sol.

### Cornes, bois, sabots, oreilles (ajouts du cerf, du bouquetin et du bison)

- Une corne est une pièce à part (type `cornes`, fiche de catégorie « corne », slot « oreilles »). On la dessine en place sur
  l'animal, puis `Animal.cornes(...)` la ramène à son origine et affiche `siege=(…)` : le recopier dans `gen_fiches.py` à chaque
  export qui le change. L'animal pur reçoit ses cornes en plus de ses oreilles.
- Relevé en volume : la corne proche et la corne lointaine donnent deux vues du même point. À azimut -50°, le décalage à l'écran
  vaut 0,77 × (vers l'avant) + 0,64 × (vers la gauche) : la différence donne l'écart latéral, la moyenne donne l'avancée.
- `boudin` (corne, bois), `sabot`, `feuille` (oreille), `oeil_amande` (`fente=True` : pupille de chèvre), forme `"lame"`
  (longues mèches à racine effilée : fraise, cape, barbe).
- Naseau : le peindre avec `coupe` sur la truffe. Creusé, il se lit comme un trou ou un croc.
- Ventre, bande du flanc : couleurs du tronc seul. Reprises par les cuisses, elles font des éclats sur les pattes.
  Pour une limite nette sur de grandes facettes, donner un `fin` (0,03 à 0,05 m).
- Garder un pli à la patte et une longueur suffisante : trop droite, le pied s'enfonce dans les bosses au banc.
  Dans la planche, une `pose` trop écartée fait s'accroupir tout le corps.
- Le haut de l'épaule (`Upper`) ne doit pas monter jusqu'à la ligne du dos : il la perce au galop.
- Plumage : grandes mèches en rangs serrés, racine assombrie (0,45 à 0,65) et ton tiré au hasard plume par plume (`_teinte` de `aigle.py`).
  Sans ces deux écarts, les plumes se fondent en une seule masse.
- Ailes : pièce `dos`, nœuds `Aile_L` et `Aile_R` à l'épaule, et poignet facultatif `Main_L` / `Main_R`, enfant de l'aile.
  Modeler à demi ouvert, comme sur l'artwork : le vol et le pli contre le flanc sont déduits du modèle et du corps porteur (`Ailes.cs`).
  Il faut des articulations bien placées, un bras à peu près selon x, et trois ou quatre plumes de jonction portées par le bras
  sous la main (`aigle.py`) : elles comblent l'écart quand le poignet s'ouvre. Pointes des rémiges à 0,12 m du sol au moins.
- Une pièce `dos` ne dépasse pas 2 m d'envergure au repos : au-delà le jeu l'écarte au chargement avec un simple avertissement, et la bête apparaît sans ailes.
- Aile de peau (roussette), ouverte : main sans aucune surface `Poil`, un doigt au bord de la voile du bras. `Ailes.Tension` tend alors cette voile entre le flanc, le bras et la main : pas de pan de jonction,
  et le bord intérieur se modèle de l'épaule à la cuisse. La pente entre `Anchor_dos` et `Anchor_queue` règle le pli et l'assiette en vol.
- Fourrure pleine (collerette de la roussette) : une boule de la couleur du poil, puis des `fuseau` fins à six triangles semés serré. De grandes lames sur un cou sombre se lisent comme des feuilles mortes.
- Aile de plumes repliée : elle se dessine. `Bouclier` (`oiseau.py`) donne à chaque sommet une seconde place, en bouclier contre le flanc ; `aile(..., pli=Bouclier(L))` et `nappe(..., pli=…)` la remplissent,
  deux jeux d'UV du glb la portent, et le jeu passe d'une forme à l'autre (`LivingSkin.Replie`). Réglages : `L` longueur, `hauteur`, `biais` (pente des rangs), `rangs` (début et fin de chaque rang),
  `sec` et `pri` (portée des rémiges). Le jeu plaque ce bouclier sur le corps porteur (`Ailes.Plaque`) : ne pas compenser dans le modèle. Trop long, il cache la queue ; comparer à l'artwork 12 ou 16.
  Un sommet déplacé hors de ces fonctions doit garder son `pli`, sinon il reste ouvert. Épreuve : `EssaiAiles.cs`, seule avec `E2E.tscn -- --ailes`. Décollage et atterrissage : `Film.tscn --action=envol`.
- Aile de peau repliée (dragon, roussette) : `membrane.Voilure`. Chaque doigt, os ou bord a son trajet replié en (u, a, q) ; `toile` plisse la membrane entre deux lignes, `tube` couche un os, `rigide` porte une griffe.
  Finir par `endroit(g)` : il signale tout morceau retourné, dont les facettes deviendraient grises. Doigts vers le dos ou vers le ventre selon la bête : le poignet du dragon est en haut de l'épaule, celui de la roussette contre la poitrine.
- Aile repliée sur un corps étranger, rien à prévoir dans le modèle (`Ailes.cs`) : agrandie, elle se ferme davantage (`Fermeture`) ; son épaule glisse contre le flanc (`Glisse`) ; un corps large la repousse (`Bosse`).
- Aile de plumes sans `pli`, et aperçu du builder pendant un geste : `Ailes.PliePlumes` couche les plumes dans la pente du dos et raccourcit le bras. Cet étirement en biais passe par un os « tendeur » (`LivingSkin`) :
  un os de Godot ne garde que rotation et échelle. `plie=1` dans `planche_modele.py` photographie l'oiseau ailes fermées.
- Bec ou corne à taches nettes (toucan) : `coque`, une grille dont les arêtes suivent les limites de couleur. Découper un volume par `limites` coûtait sept fois plus de triangles, avec des bords déchirés.
- Cou en S (flamant) : poser dans la pièce « cou » des ancres vides `Vert1`, `Vert2`… le long de la courbe, de la base à la tête. Le jeu en fait un os par vertèbre (`SCou.cs`) : courbe au repos,
  tendu en vol, déplié d'autant qu'il faut pour toucher le sol ou l'eau. Le maillage suit la ligne : un tube régulier, des plans courts dans les virages.
- Bec dessiné de profil : `lame(stations, couleur, section=BEC_HAUT|BEC_BAS)`, une station par tranche (bord du dessus, bord du dessous, demi-largeur). Crochu, coudé ou droit, la couleur suit les arêtes. Pied palmé : `palmes`.
- Bec crochu (ara, flamant) : sa courbure est mesurée sur la bête montée (`ProceduralWalker.Museau.cs`). Il frappe et mange devant lui, jamais replié sur le poitrail.
- Pas de trait sombre le long d'un bec ailleurs qu'à la commissure : de loin, il passe pour un bec entrouvert.
- Aile à trois segments (albatros) : une sous-classe de `Bouclier` fait passer la plaque de l'humérus par-dessus l'avant-bras. Une pièce de plus de 2 m est refusée : ramener l'animal entier par `ECHELLE`.
- Régime « vase » : la bête filtre debout dans moins de 1,10 m d'eau, douce ou salée (`Survie.Tamise`).
- Aile lisse, à grands plans (toucan, pélican) : `nappe` pose sur le dos de l'aile une seule feuille facettée. Repliées, des couvertures séparées font des rayures ; la nappe reste unie.
- Chair molle : un maillage de plus dans la pièce, son origine à la racine. `Mou…` pend et balance (barbillons du casoar) ; `Poche…` reste cousue par le haut et ballotte
  (bec du pélican, origine au milieu de la couture). Rien à déclarer, elle suit sa pièce sur toute créature (`LivingSkin.Mou.cs`, `EssaiChairs`).
- Capacité « flotte » sur un corps : la bête repose sur l'eau, s'y délasse, y pêche sans plonger, et vole plus lentement. `--shot=dossier --seul=flotte` la photographie.
- Juger une aile : `Film.tscn` avec `--action=marche`, `mange`, `vol`, `plane`, `etire`, et sur un quadrupède (`loup+dos:aigle`).
- Nouvel oiseau : partir de `oiseau.py` (`aile`, `eventail`, `pied`, `plumage`, `oeil_rond`), comme `corbeau.py` et `vautour.py`. Racines des plumes enfouies dans l'os : sinon
  elles dépassent en dents de scie, aile pliée. Queue en toit (`tombe`) et inclinée d'environ 30° : de profil, un éventail plat blanchit et se relève en vol.
- Matière « Plume » (`oiseau.plume`) : comme le poil, sans le liseré clair qui blanchissait les plumes vues par la tranche. Sur un cou, elle désigne la
  collerette : `Collerette.cs` la remonte et l'élargit sur un corps étranger. Au repos, l'aile emplumée avance de `Ailes.Avance` ; ne pas compenser dans le modèle.
- En vol, `Ailes.Tend` met la main dans l'axe du bras : un poignet modelé plié s'ouvre donc largement. `charniere=(nombre, angle)` cache sous les
  secondaires des plumes de la main qui ferment la fente ; 3 à 5 suffisent, de trop elles font une bosse en haut de l'aile pliée. `barre` peut être une fonction du rang.
- Échasses (serpentaire) : jambe / corps > 0,5, elles traînent tendues sous la queue en vol. Talon peu en retrait de la hanche (8 cm pour 0,73 m), sinon le corps avance sur ses pieds.
- Patte qui tue (serpentaire, casoar) : l'inscrire dans `Frappeuses` (`ProceduralWalker.Patte.cs`) ; vrai = elle rue vers l'avant, faux = elle s'abat. Le geste vient avec la patte,
  sur n'importe quel corps à deux pattes sans bras. Épreuve : `EssaiPatte.cs`, dans l'E2E.
- Plumage noir (casoar) : trois ardoises tirées au sort lame par lame (`_hasard`), jamais un noir pur ; à juger au marais et sous les champignons (`World.tscn -- --shot=dossier`).
  Près d'une jonction, raccourcir les lames : le raccord les entraîne, et elles se dressent quand la bête penche le cou.
- Rémiges barrées : `barre=(devant, dos)` dans les couleurs de `aile` et dans `eventail`. Détail plus fin que les facettes (larme de l'effraie) : un `boudin`
  aplati posé 3 mm au-dessus de la peau ; une `limite` de couleur étroite se coupe en îlots.
- Barres d'un plumage (ventre du faucon) : `barres` dans `faucon.py`, tirets de quatre triangles à bouts pointus, posés 3 mm au-dessus d'une peau lisse, en rangs décalés. Semées comme des mèches, elles deviennent des taches de léopard.
- Oiseau dessiné en vol : le modeler posé, et mettre `vol=(phase, tangage, roulis)` dans `planche_modele.py` ; les vues « trois » et « tete » sont prises en vol, battement figé.
- En vol, chaque point d'une plume de corps, de cou ou de tête suit la peau qu'il couvre (`LivingSkin`, `_plumage`), le tronc s'allonge (`Elan`) et la queue s'étale à plat (`QueueEnVol`) : rien à prévoir dans le modèle.
- Mèches au sommet d'une bosse : les plaquer (`leve` proche de 0) et les raccourcir, sinon elles semblent flotter. Pas de racine de patte cachée sous le tronc : la patte qui recule la découvre.
- Ailes étrangères : le jeu les agrandit selon la longueur du tronc porteur (`CreatureAssembler.MatchWings`) ; ne pas grossir le modèle pour cela.
- Animal sans une pièce (oiseau sans membres avant) : l'indiquer dans `ABSENTES` de `verify_glb.py`.

### Marins (raie, hippocampe)

- Nageoire : pièce `avant` ou `arriere`, nœuds `Upper` puis `Lower` sans `Foot`, catégorie « nageoire » dans `NAMES`. Lame d'au moins 1 cm d'épaisseur
  près du bord : plus mince, la soudure la déchire. Au coude, chaque tronçon s'amincit de 25 % dans son voisin : deux surfaces confondues font des échardes.
- Queue en fouet : racine en `Robe`, reste en `Dur`, trop mince pour être soudé. Le jeu ne prend pour une caudale qu'une lame d'un seul tenant,
  dix fois plus large qu'épaisse (`PrepareNage`) ; sans elle, ce sont les nageoires avant qui rament.
- Planche : `flotte` (ni sol ni queue relevée) et `nageoires=(x, y, z)`, rotation des ailes pour reprendre la pose de l'artwork.
- Essais : `World.tscn -- --planete=7 --essai --volet=nage --creature=raie`, et `Film.tscn -- --creature=raie --action=nage`. La suite du banc saute les marins.
- Cuirasse d'anneaux (`hippocampe.py`) : `cuirasse_` marque les plaques (alpha 0,8). Entre deux pièces cuirassées le congé tombe à 1,2 cm, sinon la
  soudure fond les anneaux ; avec toute autre pièce il reste normal. L'anneau de recouvrement fait 96 % de son voisin, pas moins : l'encolure se pincerait.
  Nervures : `toit`, deux pans posés sur l'arête, quatre triangles.
- Dans l'eau, la queue d'un marin garde la forme modelée ; elle ne se relève qu'échouée.

### Corps qui ondule (murène, futur serpent)

- Queue souple : pièce `queue` avec un seul maillage `Seg1` et une file de nœuds vides emboîtés, `Seg2`, `Seg3`… jusqu'à la pointe (`Seg6` au moins), modelée droite.
  Le jeu y passe les os, sans soudure ni marche ; l'animal s'ajoute à `QUEUES_SOUPLES` dans `verify_glb.py`. `ProceduralWalker.Ondule.cs` fait le reste :
  trace de la tête, onde (fixe dans le monde à terre, fuyante dans l'eau), corps lové au repos, détente à l'attaque. Rien n'y est propre à la murène :
  un serpent n'a qu'à ne pas avoir de `avant`. Sur une bête à pattes, la queue descend au sol et suit.
- Un nœud vide `Spire` dans une telle queue : elle se love en crosse au calme, se dresse au-dessus de l'échine à la menace et fouette (`ProceduralWalker.Spire.cs`). La modeler droite, une bague de couleur par os.
- Racine de queue et bout de cou s'accordent seuls à la pièce voisine, même gonflée (`Raccorde`, `Effile`).
- Tailles d'origine d'un mélange : une tête étrangère se rapproche de celle qu'elle remplace (`Accorde`, de 0,42 à 1,9 ; une tête ronde compte par son volume), et une
  nageoire étrangère fait près de la moitié du tronc (`SortNageoires`). La taille choisie par le joueur s'y multiplie, elle n'est jamais corrigée.
- Tronc, cou et queue : mêmes courbes `haut`, `bas`, `large`, en `cuirasse_` (alpha 0,8 ou 0,7), pour que rien ne marque leur limite.
- `murene.mouchetures` : taches rognées au bord des facettes, à 1,2 mm de la peau ; plus haut, elles flottent près des soudures.
- Planche : clé `gueule` (degrés) pour ouvrir la mâchoire comme sur l'artwork. `flotte` prend le corps lové.
- Voile dorsale (alpha 0,1) : modelée continue sur le corps, le cou et la queue. Au contact d'une pièce étrangère, ou si la queue est tournée de plus de 8°, `CreatureAssembler.Voile` l'abaisse en pointe avant le raccord : ne pas la tailler dans le modèle.
- Mouchetures d'une tête : elle se gonfle jusqu'à ×3. Traits fins (`fines=True`), fondus dans la robe à 30-60 %, un quart seulement de vifs ; sinon ils deviennent des éclats.
- Geste du builder (peau non soudée) : une chair sur file d'os (queue souple, bras de poulpe) reçoit son petit squelette dans `LivingSkin.Souple.cs`. Un maillage déformé à l'assemblage doit être nommé (`SoftNormals.Nomme`), sinon il est recalculé à chaque image du geste.

### Bras souples (poulpe)

- Un faisceau de bras est une pièce `avant` ou `arriere`, catégorie « tentacule » dans `NAMES`, animal ajouté à `TENTACULES` dans `verify_glb.py`. Aucun pied à
  greffer. Il se pose sur n'importe quel corps : `loup+avant:poulpe`.
- Un bras = un maillage fermé `Bras1`, `Bras2`… et, à côté de lui (pas dessous), sa chaîne de nœuds vides `Os1_0`, `Os1_1`… du bord du corps à la pointe (au moins 5).
  Tronçons plus courts vers la pointe, qui s'enroule. Le maillage commence dans le corps, avant `Os1_0`. Le modeler dans la pose de l'artwork : le jeu le déplie.
- Ventouses en `pose()` : elles suivent la peau du bras sans être soudées.
- L'assembleur ajoute des pattes imaginaires (`Charpente`) qui portent le corps dans la marche commune ; `LivingSkin.Enfile` passe les os ;
  `ProceduralWalker.Tentacules.cs` fait le mouvement. Le banc juge les pattes imaginaires, pas les bras : regarder les films.
- Sous une épaule haute, l'assembleur allonge les bras (`Etire`, jusqu'à 2,4 fois) pour que près de la moitié s'étale au sol. Modeler chaque ventouse en
  volume séparé du bras : elle s'espace sans s'étirer.
- Tête dont la bouche pend dessous (`Pendant`) : sur un cou étranger, `Coiffe` replie la bouche vers l'avant et relève l'arrière du crâne.
- Une bête posée sur ses seuls bras et qui a des branchies est « aquatique ». Sans branchies, elle marche à terre.
- Planche : `flotte` montre la pose modelée ; sans lui, les bras sont étalés au sol.

### Pattes raides et pinces (homard)

- Grappe de pattes articulées : même format que les bras souples, catégorie « pattes », animal ajouté à `GRAPPES`. La chaîne a un genou à `Os_2` ; entre deux
  nœuds le tronçon reste droit. `ProceduralWalker.Grappe.cs` pose chaque pointe au sol. Elle se greffe à la place des pattes arrière de n'importe quelle bête.
- Pince : le doigt mobile est un `Volet` sous `Foot` (repères `Ferme`, `Ouvert`). `ProceduralWalker.Pinces.cs` l'arme, le referme au coup, le fait claquer en menace.
  Montée seule sur une patte (`loup+pied_avant:homard`), elle se couche à plat et sert de pied.
- Mains différentes à gauche et à droite : ajouter un nœud `FootD` à côté de `Foot`, animal dans `PORTES`. Il est modelé à gauche comme le reste.
- Capacité « fond » : une bête aquatique coule, marche sur le lit de la mer et remonte à Espace.
- Volume mince et très creusé dont des morceaux partent à l'envers à l'export : `geo.dehors = True`.

### Tête en travers (requin-marteau)

- L'aile du marteau est un `fuseau` dont on échange les axes, fondu dans le crâne par `ajoute`. L'ancre des yeux est au bout de l'aile : tout œil s'y pose.

### Phoque, rascasse, narval

- Taches : semées sans symétrie, en éventails de facettes posés à fleur de peau (`_taches`), bien moins chers qu'une peau découpée. Un bord de manteau ou une rayure, au contraire, se découpe dans la peau avec `atelier.coupe(m, fn, colle)` : sans cela il part en marches d'escalier.
- Grande nageoire à rayons (`rascasse.py`, `lame`, `nappe`, `molle`) : des rayons libres, chacun sa lame, et la toile en panneaux clos et disjoints. D'un seul tenant, la toile devient le plus grand morceau de la pièce, le jeu la prend pour la chair et la soude au corps.
- Toujours partager les sommets : l'export retourne les faces morceau par morceau, et des triangles isolés tirent leur sens au sort (dent trouée du narval). La couleur se donne par face, `g.fc[index]`.
- Alpha 0,8 sur le corps, le cou, la tête et la queue : congé étroit entre pièces d'une même bête, les rayures passent la jonction.
- L'œil se place avec `crane().poser` puis 3 mm le long de la normale ; à la main il finit enfoui.
- « rive » (palmes du phoque) : hors de l'eau la bête se hisse à coups de reins au lieu de s'échouer. « venin » (épines de la rascasse) : qui mord le porteur est engourdi cinq secondes.
- Une corne qui pointe déjà droit devant frappe d'estoc (`ProceduralWalker.Lance`), tête droite ; plantée debout, elle donne le coup de bas en haut des autres cornes.
- Une pièce de dos agrandie garde sa hauteur, mais son pied s'arrête aux bouts du tronc (`AssoitDos`) : le pied est le tiers bas de la pièce, ne rien y mettre qui dépasse.
- Essayer une corne sur une autre tête sans ôter les oreilles : `loup+cornes@2:narval`.

### Tête à grandes mèches (dromadaire)

- Relief dessiné point par point (narine ourlée, paupières, cils, sillon) : `dromadaire.bandes`, posé sur la maille elle-même par `_sur` (lancer de rayon).
  Une limite peinte sur les facettes donne une fente dentelée. Toujours fermer le volume : l'export recalcule les normales, une nappe
  ouverte perd une facette sur deux en jeu (l'aperçu Blender ne le montre pas).
- Détacher la mâchoire du cou : `dromadaire.ganache`, coque en matière `Poil` en surplomb, chant noir, peau du cou presque noire dessous. Taillée
  dans la `Robe`, l'arête fond dans le congé de soudure. L'arrêter avant la commissure, sinon elle fait un moignon gueule ouverte.
- Grandes mèches : `dromadaire.pointe`, deux pans d'un seul ton et un cerne noir ; chaque rang est surélevé d'un centimètre et demi sur le précédent.

### Pattes et crins (poney)

Membres : le pli du genou est borné en vitesse. Un haut de patte trop court face au bas (25 cm pour 49) laisse le pied racler les bosses ; une
patte presque tendue au repos décolle quand la bête se penche pour manger. Vise deux segments de longueurs proches (rapport de 1 à 2 au plus)
et 7 à 14 % de réserve entre la patte tendue et la patte au repos, mais garde le pivot au ras de la chair :
le congé de soudure se mesure depuis lui, et un genou posé trop en avant écrase le jarret (à regarder en image, le banc ne le voit pas).
Callosité, corne, ongle : en `Dur` quand ils tombent près d'une jointure, sinon la soudure déchiquette leur contour peint.
Crins : `crin` + `drape` posent une mèche large sur un volume ; décolle-la de 1 à 2 cm de plus au garrot, où la soudure gonfle la peau.

## 6. Enregistrer l'animal

1. `tools/blender/<animal>.py` avec `pieces()` et `animal(seulement)`.
2. `ANIMALS` de `generate_all.py` ; `ANIMALS` et `DEFINITIFS` de `verify_glb.py`.
3. `gen_fiches.py` : statistiques (`P`), noms, libellé. Puis `python3 tools/gen_fiches.py`.
4. `Exemples.Noms` (C#), et `Ui.Animal` si le nom porte un accent. Ne pas toucher à la liste d'`Exemples.Hasard`.
5. Le bouton « créature entière » apparaît seul : il suffit d'un corps au registre.

## 7. Vérifier avant de livrer

```
python3 tools/blender/verify_glb.py
godot --headless --path game -- --validate-parts
godot --headless --fixed-fps 60 --path game res://scenes/Banc.tscn -- --suite     # sans --fixed-fps, les mesures sont fausses
godot --headless --fixed-fps 30 --path game res://scenes/E2E.tscn
```

Regarder aussi : `Film.tscn -- --creature=loup --action=course|attaque`, `Builder.tscn -- --vitrine=/dossier --creature=loup`,
et au moins un mélange avec un ancien animal (`poney_loup`, `loup_garou`).

Deux contrôles tournent aussi sans affichage :

```
godot --headless --path game res://scenes/Builder.tscn -- --gestes=/dossier                                # anneaux, vertèbres, glisser-déposer
godot --headless --fixed-fps 60 --path game res://scenes/E2E.tscn -- --peaux                               # 246 bêtes, environ 2 min
godot --headless --fixed-fps 60 --path game res://scenes/E2E.tscn -- "--peaux=lynx,lynx+queue@1.6^-35"     # celles-là seulement
```

`--peaux` compare chaque triangle entre la pose de soudure et la pose debout, et donne la part de peau étirée (‰) et entre quelles pièces ;
il compte aussi les mèches plantées sur un autre membre. Un animal d'origine doit rester à zéro (l'E2E le vérifie). Dans un nom de mélange,
`@1.6` est la taille et `^-35` ou `^0_70_0` l'angle (tangage, lacet, roulis) : `loup+queue@1.6^-35`. Ce contrôle ne voit pas un trou :
regarder aussi le mélange en marche avec `Film.tscn`.

Les raccords se corrigent à l'assemblage (`CreatureAssembler.Raccords.cs`), jamais dans la pièce : une racine de queue ou de cou prend la section
du tronc ; un tronc coupé net s'affine vers une pièce plus fine ; une pièce de dos garde sa hauteur au-dessus de la peau, pas au-dessus de son
dos d'origine. Tout se mesure sur la chair, autour des ancres. Dessine donc la racine de la queue et du cou à la section du tronc (un rapport de
plus de 0,78 fait passer le tronc pour « coupé net »), et pose l'ancre du dos sur la peau. Pour juger un raccord de près :

```
godot --path game res://scenes/Melanges.tscn -- --pres=queue "--liste=loup+queue:crocodile,requin+queue:loup!90" --out=/dossier   # tete, cou, avant, arriere, dos
```
- Bête immobile sur le vrai terrain : `World.tscn -- --planete=7 --essai --volet=aplomb [--seul=sauts|corps] [--betes=loup,ours] [--vues=dossier]`. Qui déplace une bête d'un coup prévient sa marche (`Walker.Arrive()`), sinon ses pieds gardent la hauteur de l'ancien sol.
- Bêtes en pente : `Pentes.tscn -- [--creatures=loup,varan|toutes] [--angle=20]` mesure la semelle entière à l'arrêt, au pas et en course, en montée, en descente, de travers et de biais ; `--vues=dossier --allure=arret|pas|course` les photographie (avec `--fixed-fps 60`).
  En côte, la hauteur d'un pied se lit à l'aplomb de sa place (`SousSaPlace`) : un pied levé vise loin devant, donc plus haut, et soulèverait le tronc.
- Têtes agrandies ou réduites : `CreatureAssembler.Effile` donne au bout du cou la largeur du crâne posé, `Enchasse` redescend un crâne à base plate. Les
  deux lisent la largeur du modèle à l'ancre `tete` et à la racine de la tête : garder ces deux coupes franches et sans mèche. À 100 %, l'animal d'origine n'est pas touché ;
  `Etapes.tscn -- --maillages` le prouve (empreinte de chaque peau soudée, à comparer avant et après) et donne le temps d'assemblage.
  Sous une tête bien trop petite, le bout du tronc se resserre avec le cou (`Resserre`) ; vers une grosse, mèches et gorge restent dans l'enveloppe du crâne (`Pousse`).
  Sur un corps sans cou, la tête se redresse si son museau tombe (`Redresse`, lu au bout du museau).
- Réglage de la marche (`ProceduralWalker.SetupParPas`) : en étapes de quelques millisecondes, chacune suivie d'un `yield return`. Après toute retouche censée ne rien changer, comparer par `diff` les sorties de `Etapes.tscn -- --tirages=40 --graine=1 --champs` avant et après ; `--temps` donne la durée des étapes.
