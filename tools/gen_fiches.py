#!/usr/bin/env python3
"""Génère les fiches .tres des pièces (game/parts/<animal>/<id>.tres).

Les fiches sont du contenu : on peut aussi les éditer à la main dans Godot. Ce script sert à
(re)produire le jeu de base et à équilibrer les stats en un seul endroit.
Usage : python3 tools/gen_fiches.py
"""
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "game", "parts")
TYPES = ["corps", "cou", "tete", "bouche", "yeux", "oreilles", "avant", "arriere", "queue", "dos",
         "pied_avant", "pied_arriere", "accessoires"]
TYPE_LABEL = {"corps": "Corps", "cou": "Cou", "tete": "Tête", "bouche": "Bouche", "yeux": "Yeux",
              "oreilles": "Oreilles", "avant": "Membres avant", "arriere": "Membres arrière",
              "queue": "Queue", "dos": "Dos"}
ANIMAL_LABEL = {"phoque": "phoque", "rascasse": "rascasse", "narval": "narval", "avaleur": "avaleur", "cisaille": "cisaille", "cimier": "cimier", "requin_marteau": "requin-marteau", "homard": "homard", "poney": "poney", "crocodile": "crocodile", "dromadaire": "dromadaire", "chimpanze": "chimpanzé", "loup": "loup", "varan": "varan", "dragon": "dragon", "cerf": "cerf", "bouquetin": "bouquetin", "bison": "bison", "lion": "lion", "ours": "ours", "sanglier": "sanglier", "rhinoceros": "rhinocéros", "aigle": "aigle", "gorille": "gorille", "requin": "requin", "corbeau": "corbeau", "vautour": "vautour", "roussette": "roussette", "raie": "raie manta", "hippocampe": "hippocampe", "orque": "orque", "tortue": "tortue", "effraie": "effraie", "toucan": "toucan", "coureur": "coureur d’ailleurs", "blinde": "blindé", "veilleur": "veilleur", "corolle": "corolle", "souffleur": "souffleur", "poulpe": "poulpe", "faucon": "faucon", "serpentaire": "serpentaire", "murene": "murène", "casoar": "casoar", "albatros": "albatros", "ara": "ara", "flamant": "flamant", "pelican": "pélican", "enlaceur": "enlaceur", "linceul": "linceul"}
ANIMAL_DE = {"avaleur": "de l’avaleur", "cisaille": "de la cisaille", "cimier": "du cimier", "albatros": "d’albatros", "ara": "d’ara", "ours": "d’ours", "corolle": "de la corolle", "souffleur": "du souffleur", "enlaceur": "de l’enlaceur", "linceul": "du linceul", "blinde": "du blindé", "veilleur": "du veilleur", "hippocampe": "d’hippocampe"}      # élision
ACCEPT = {"avant": ["avant", "arriere"], "arriere": ["arriere", "avant"], "tete": ["tete", "cou"],
          "pied_avant": ["pied_avant", "pied_arriere"], "pied_arriere": ["pied_arriere", "pied_avant"]}
# Les extrémités (pieds, mains) sont taillées dans le modèle du membre : nœud « Foot ».
MODEL_OF = {"pied_avant": "avant", "pied_arriere": "arriere"}
# Catégorie et nom affiché des membres et extrémités : (catégorie, nom).
NAMES = {
    ("poney", "avant"): ("jambe", "Jambe avant de poney"), ("poney", "arriere"): ("jambe", "Jambe arrière de poney"),
    ("poney", "pied_avant"): ("pied", "Sabot avant de poney"), ("poney", "pied_arriere"): ("pied", "Sabot arrière de poney"),
    ("crocodile", "avant"): ("jambe", "Patte avant de crocodile"), ("crocodile", "arriere"): ("jambe", "Patte arrière de crocodile"),
    ("crocodile", "pied_avant"): ("pied", "Pied griffu avant de crocodile"), ("crocodile", "pied_arriere"): ("pied", "Pied palmé arrière de crocodile"),
    ("dromadaire", "avant"): ("jambe", "Jambe avant de dromadaire"), ("dromadaire", "arriere"): ("jambe", "Jambe arrière de dromadaire"),
    ("dromadaire", "pied_avant"): ("pied", "Pied large avant de dromadaire"), ("dromadaire", "pied_arriere"): ("pied", "Pied large arrière de dromadaire"),
    ("loup", "avant"): ("jambe", "Patte avant de loup"), ("loup", "arriere"): ("jambe", "Patte arrière de loup"),
    ("loup", "pied_avant"): ("pied", "Patte griffue avant de loup"), ("loup", "pied_arriere"): ("pied", "Patte griffue arrière de loup"),
    ("varan", "avant"): ("jambe", "Patte avant de varan"), ("varan", "arriere"): ("jambe", "Patte arrière de varan"),
    ("varan", "pied_avant"): ("pied", "Pied à longues griffes avant de varan"), ("varan", "pied_arriere"): ("pied", "Pied à longues griffes arrière de varan"),
    ("dragon", "avant"): ("jambe", "Patte avant de dragon"), ("dragon", "arriere"): ("jambe", "Patte arrière de dragon"), ("dragon", "cornes"): ("corne", "Corne de dragon"),
    ("dragon", "pied_avant"): ("pied", "Serre avant de dragon"), ("dragon", "pied_arriere"): ("pied", "Serre arrière de dragon"), ("dragon", "dos"): ("", "Ailes de dragon"),
    ("rhinoceros", "avant"): ("jambe", "Pilier avant de rhinocéros"), ("rhinoceros", "arriere"): ("jambe", "Pilier arrière de rhinocéros"), ("rhinoceros", "cornes"): ("corne", "Cornes de rhinocéros"),
    ("rhinoceros", "pied_avant"): ("pied", "Pied à trois ongles avant de rhinocéros"), ("rhinoceros", "pied_arriere"): ("pied", "Pied à trois ongles arrière de rhinocéros"),
    ("cerf", "avant"): ("jambe", "Jambe avant de cerf"), ("cerf", "arriere"): ("jambe", "Jambe arrière de cerf"), ("cerf", "cornes"): ("corne", "Bois de cerf"),
    ("cerf", "pied_avant"): ("pied", "Sabot fendu avant de cerf"), ("cerf", "pied_arriere"): ("pied", "Sabot fendu arrière de cerf"),
    ("bouquetin", "avant"): ("jambe", "Jambe avant de bouquetin"), ("bouquetin", "arriere"): ("jambe", "Jambe arrière de bouquetin"), ("bouquetin", "cornes"): ("corne", "Grande corne de bouquetin"),
    ("bouquetin", "pied_avant"): ("pied", "Sabot grimpeur avant de bouquetin"), ("bouquetin", "pied_arriere"): ("pied", "Sabot grimpeur arrière de bouquetin"),
    ("bison", "avant"): ("jambe", "Jambe avant de bison"), ("bison", "arriere"): ("jambe", "Jambe arrière de bison"), ("bison", "cornes"): ("corne", "Corne de bison"),
    ("bison", "pied_avant"): ("pied", "Sabot lourd avant de bison"), ("bison", "pied_arriere"): ("pied", "Sabot lourd arrière de bison"),
    ("lion", "avant"): ("jambe", "Patte avant de lion"), ("lion", "arriere"): ("jambe", "Patte arrière de lion"),
    ("lion", "pied_avant"): ("pied", "Patte de velours avant de lion"), ("lion", "pied_arriere"): ("pied", "Patte de velours arrière de lion"),
    ("ours", "avant"): ("jambe", "Patte avant d’ours"), ("ours", "arriere"): ("jambe", "Patte arrière d’ours"),
    ("ours", "pied_avant"): ("pied", "Longues griffes avant d’ours"), ("ours", "pied_arriere"): ("pied", "Pied griffu arrière d’ours"),
    ("sanglier", "avant"): ("jambe", "Patte avant de sanglier"), ("sanglier", "arriere"): ("jambe", "Patte arrière de sanglier"),
    ("sanglier", "pied_avant"): ("pied", "Onglons avant de sanglier"), ("sanglier", "pied_arriere"): ("pied", "Onglons arrière de sanglier"),
    ("aigle", "arriere"): ("jambe", "Patte emplumée d'aigle"), ("aigle", "pied_arriere"): ("pied", "Serre d'aigle"), ("aigle", "dos"): ("", "Ailes d'aigle"),
    ("aigle", "corps"): ("", "Corps d'aigle"), ("aigle", "cou"): ("", "Cou d'aigle"), ("aigle", "tete"): ("", "Tête d'aigle"), ("aigle", "bouche"): ("", "Bec d'aigle"),
    ("aigle", "yeux"): ("", "Yeux d'aigle"), ("aigle", "queue"): ("", "Queue d'aigle"),
    ("toucan", "arriere"): ("jambe", "Patte de toucan"), ("toucan", "pied_arriere"): ("pied", "Pied grimpeur de toucan"), ("toucan", "dos"): ("", "Ailes de toucan"), ("toucan", "bouche"): ("", "Bec de toucan"),
    ("roussette", "arriere"): ("jambe", "Patte de roussette"), ("roussette", "pied_arriere"): ("pied", "Pied crochu de roussette"),
    ("roussette", "cou"): ("", "Collerette de roussette"), ("roussette", "dos"): ("", "Ailes de roussette"),
    ("gorille", "avant"): ("bras", "Bras de gorille"), ("gorille", "arriere"): ("jambe", "Jambe de gorille"),
    ("gorille", "pied_avant"): ("main", "Poing de gorille"), ("gorille", "pied_arriere"): ("pied", "Pied de gorille"),
    ("raie", "avant"): ("nageoire", "Aile de raie manta"), ("raie", "queue"): ("", "Fouet de raie manta"),
    ("hippocampe", "avant"): ("nageoire", "Nageoire pectorale d’hippocampe"), ("hippocampe", "dos"): ("", "Dorsale d’hippocampe"), ("hippocampe", "queue"): ("", "Queue préhensile d’hippocampe"),
    ("chimpanze", "avant"): ("bras", "Bras de chimpanzé"), ("chimpanze", "arriere"): ("jambe", "Jambe de chimpanzé"),
    ("chimpanze", "pied_avant"): ("main", "Main de chimpanzé"), ("chimpanze", "pied_arriere"): ("pied", "Pied de chimpanzé"),
    ("homard", "avant"): ("bras", "Bras cuirassé de homard"), ("homard", "pied_avant"): ("main", "Pince de homard"), ("homard", "arriere"): ("pattes", "Huit pattes de homard"),
    ("homard", "corps"): ("", "Cuirasse de homard"), ("homard", "tete"): ("", "Rostre de homard"), ("homard", "bouche"): ("", "Mandibules de homard"), ("homard", "queue"): ("", "Abdomen et éventail de homard"), ("homard", "cornes"): ("corne", "Antennes de homard"),
    ("murene", "avant"): ("nageoire", "Nageoire pectorale de murène"), ("murene", "queue"): ("", "Queue ondulante de murène"), ("murene", "corps"): ("", "Tronc de murène"),
    ("poulpe", "avant"): ("tentacule", "Bras avant de poulpe"), ("poulpe", "arriere"): ("tentacule", "Bras arrière de poulpe"), ("poulpe", "tete"): ("", "Tête et manteau de poulpe"), ("poulpe", "bouche"): ("", "Bec de poulpe"), ("poulpe", "corps"): ("", "Ombrelle de poulpe"),
    ("blinde", "avant"): ("jambe", "Patte fouisseuse du blindé"), ("blinde", "arriere"): ("jambe", "Patte arrière du blindé"), ("blinde", "pied_avant"): ("pied", "Griffes avant du blindé"), ("blinde", "pied_arriere"): ("pied", "Griffes arrière du blindé"),
    ("blinde", "corps"): ("", "Corps du blindé"), ("blinde", "cou"): ("", "Cou du blindé"), ("blinde", "tete"): ("", "Tête du blindé"), ("blinde", "bouche"): ("", "Mâchoire du blindé"), ("blinde", "queue"): ("", "Queue à tuiles du blindé"),
    ("blinde", "yeux"): ("", "Œil de braise du blindé"), ("blinde", "dos"): ("carapace", "Carapace de tuiles"), ("blinde", "cornes"): ("corne", "Casque du blindé"), ("blinde", "plaque"): ("corne", "Tuile du blindé"),
    ("souffleur", "avant"): ("jambe", "Patte grêle du souffleur"), ("souffleur", "arriere"): ("jambe", "Patte arrière du souffleur"), ("souffleur", "pied_avant"): ("pied", "Doigts à ventouses"), ("souffleur", "pied_arriere"): ("pied", "Pied à ventouses"),
    ("enlaceur", "avant"): ("jambe", "Bras grimpeur de l’enlaceur"), ("enlaceur", "arriere"): ("jambe", "Cuisse coudée de l’enlaceur"), ("enlaceur", "pied_avant"): ("pied", "Main à cinq disques"), ("enlaceur", "pied_arriere"): ("pied", "Pied à cinq disques"),
    ("enlaceur", "corps"): ("", "Corps d’enlaceur"), ("enlaceur", "cou"): ("", "Nuque de l’enlaceur"), ("enlaceur", "tete"): ("", "Tête effilée de l’enlaceur"), ("enlaceur", "bouche"): ("", "Mâchoire à aiguilles"),
    ("enlaceur", "yeux"): ("", "Œil d’encre de l’enlaceur"), ("enlaceur", "dos"): ("carapace", "Lames d’échine"), ("enlaceur", "cornes"): ("corne", "Antennes couchées"), ("enlaceur", "queue"): ("", "Queue qui enlace"),
    ("cimier", "avant"): ("jambe", "Longue patte du cimier"), ("cimier", "arriere"): ("jambe", "Cuisse du cimier"), ("cimier", "pied_avant"): ("pied", "Onglons avant du cimier"), ("cimier", "pied_arriere"): ("pied", "Onglons arrière du cimier"),
    ("cimier", "corps"): ("", "Corps du cimier"), ("cimier", "cou"): ("", "Long cou du cimier"), ("cimier", "tete"): ("", "Tête du cimier"), ("cimier", "bouche"): ("", "Bec entrouvert"), ("cimier", "yeux"): ("", "Œil muet du cimier"),
    ("cimier", "cornes"): ("corne", "Grande crête du cimier"), ("cimier", "plaque"): ("corne", "Lame de front du cimier"), ("cimier", "dos"): ("carapace", "Ailerons d’échine"), ("cimier", "queue"): ("", "Queue en croc"),
    ("cisaille", "arriere"): ("jambe", "Patte de la cisaille"), ("cisaille", "pied_arriere"): ("pied", "Serre de la cisaille"), ("cisaille", "corps"): ("", "Torse de la cisaille"), ("cisaille", "cou"): ("", "Cou en S de la cisaille"),
    ("cisaille", "tete"): ("", "Tête en stylet"), ("cisaille", "bouche"): ("", "Bec de la cisaille"), ("cisaille", "yeux"): ("", "Œil noir de la cisaille"), ("cisaille", "cornes"): ("corne", "Crête couchée"),
    ("cisaille", "queue"): ("", "Queue en ciseaux"), ("cisaille", "dos"): ("", "Ailes de la cisaille"),
    ("avaleur", "avant"): ("nageoire", "Rame en feuille de l’avaleur"), ("avaleur", "arriere"): ("nageoire", "Rame arrière de l’avaleur"), ("avaleur", "corps"): ("", "Corps de l’avaleur"), ("avaleur", "cou"): ("", "Nuque de l’avaleur"),
    ("avaleur", "tete"): ("", "Tête à fanons"), ("avaleur", "bouche"): ("", "Mâchoire en gouffre"), ("avaleur", "yeux"): ("", "Œil des profondeurs"), ("avaleur", "dos"): ("", "Aileron en feuille"), ("avaleur", "queue"): ("", "Queue en feuilles"),
    ("avaleur", "cornes"): ("corne", "Éventail de nuque"), ("avaleur", "plaque"): ("corne", "Éventail de gorge"),
    ("linceul", "corps"): ("", "Moyeu du linceul"), ("linceul", "tete"): ("", "Bourgeon du linceul"), ("linceul", "bouche"): ("", "Ventouse à crochets"), ("linceul", "yeux"): ("", "Ocelles du linceul"),
    ("linceul", "dos"): ("voile", "Voile du linceul"), ("linceul", "cornes"): ("corne", "Filaments du linceul"),
    ("souffleur", "corps"): ("", "Corps de souffleur"), ("souffleur", "cou"): ("", "Nuque du souffleur"), ("souffleur", "tete"): ("", "Tête plate du souffleur"), ("souffleur", "bouche"): ("", "Gueule fendue du souffleur"),
    ("souffleur", "yeux"): ("", "Œil noir du souffleur"), ("souffleur", "dos"): ("vessie", "Vessie nervurée"), ("souffleur", "cornes"): ("corne", "Barbillons du souffleur"),
    ("corolle", "avant"): ("jambe", "Patte-pieu de la corolle"), ("corolle", "arriere"): ("jambe", "Patte arrière de la corolle"), ("corolle", "pied_avant"): ("pied", "Pointe avant de la corolle"), ("corolle", "pied_arriere"): ("pied", "Pointe arrière de la corolle"),
    ("corolle", "corps"): ("", "Corps de larve"), ("corolle", "cou"): ("", "Cou annelé de la corolle"), ("corolle", "tete"): ("", "Tête creuse de la corolle"), ("corolle", "bouche"): ("", "Gueule en pétales"), ("corolle", "queue"): ("", "Queue annelée de la corolle"),
    ("corolle", "yeux"): ("", "Ocelles de la corolle"), ("corolle", "dos"): ("carapace", "Anneaux cuirassés"),
    ("veilleur", "avant"): ("jambe", "Pilier avant du veilleur"), ("veilleur", "arriere"): ("jambe", "Pilier arrière du veilleur"), ("veilleur", "pied_avant"): ("pied", "Ongles avant du veilleur"), ("veilleur", "pied_arriere"): ("pied", "Ongles arrière du veilleur"),
    ("veilleur", "corps"): ("", "Corps du veilleur"), ("veilleur", "cou"): ("", "Cou du veilleur"), ("veilleur", "tete"): ("", "Tête masquée du veilleur"), ("veilleur", "bouche"): ("", "Mâchoire du veilleur"), ("veilleur", "queue"): ("", "Queue du veilleur"),
    ("veilleur", "yeux"): ("", "Œil du veilleur"), ("veilleur", "dos"): ("carapace", "Plaques du veilleur"), ("veilleur", "cornes"): ("corne", "Guetteurs du veilleur"), ("veilleur", "plaque"): ("corne", "Collerette du veilleur"),
    ("coureur", "avant"): ("bras", "Bras atrophié du coureur"), ("coureur", "arriere"): ("jambe", "Échasse du coureur"), ("coureur", "pied_avant"): ("main", "Crochet du coureur"), ("coureur", "pied_arriere"): ("pied", "Serre du coureur"),
    ("coureur", "corps"): ("", "Corps du coureur"), ("coureur", "cou"): ("", "Cou du coureur"), ("coureur", "tete"): ("", "Tête du coureur"), ("coureur", "bouche"): ("", "Mâchoire du coureur"), ("coureur", "queue"): ("", "Queue du coureur"),
    ("coureur", "yeux"): ("", "Grand œil du coureur"), ("coureur", "yeux2"): ("", "Œil médian du coureur"), ("coureur", "yeux3"): ("", "Œil de museau du coureur"), ("coureur", "oreilles"): ("oreille", "Lame de nuque du coureur"), ("coureur", "cornes"): ("corne", "Lame de front du coureur"),
    ("requin", "avant"): ("nageoire", "Nageoire pectorale de requin"), ("requin", "arriere"): ("nageoire", "Nageoire pelvienne de requin"),
    ("requin_marteau", "avant"): ("nageoire", "Nageoire pectorale de requin-marteau"), ("requin_marteau", "arriere"): ("nageoire", "Nageoire pelvienne de requin-marteau"),
    ("requin_marteau", "tete"): ("", "Marteau de requin"), ("requin_marteau", "dos"): ("", "Faux dorsale de requin-marteau"),
    ("narval", "avant"): ("nageoire", "Rame de narval"), ("narval", "cornes"): ("corne", "Dent torsadée de narval"),
    ("rascasse", "avant"): ("nageoire", "Éventail à rayons de rascasse"), ("rascasse", "arriere"): ("nageoire", "Petit éventail de rascasse"), ("rascasse", "dos"): ("", "Épines venimeuses de rascasse"), ("rascasse", "oreilles"): ("", "Tentacules de rascasse"),
    ("phoque", "avant"): ("nageoire", "Palme griffue de phoque"), ("phoque", "queue"): ("", "Croupe palmée de phoque"),
    ("orque", "avant"): ("nageoire", "Nageoire pectorale d’orque"),
    ("tortue", "avant"): ("nageoire", "Battoir avant de tortue"), ("tortue", "arriere"): ("nageoire", "Battoir arrière de tortue"),
    ("corbeau", "arriere"): ("jambe", "Patte de corbeau"), ("corbeau", "pied_arriere"): ("pied", "Griffes de corbeau"), ("corbeau", "dos"): ("", "Ailes de corbeau"), ("corbeau", "bouche"): ("", "Bec de corbeau"),
    ("vautour", "arriere"): ("jambe", "Patte à culotte de vautour"), ("vautour", "pied_arriere"): ("pied", "Serre de vautour"), ("vautour", "dos"): ("", "Ailes de vautour"), ("vautour", "bouche"): ("", "Bec de vautour"),
    ("faucon", "arriere"): ("jambe", "Patte de faucon"), ("faucon", "pied_arriere"): ("pied", "Serre de faucon"), ("faucon", "dos"): ("", "Ailes en faux de faucon"), ("faucon", "bouche"): ("", "Bec de faucon"),
    ("serpentaire", "arriere"): ("jambe", "Échasse de serpentaire"), ("serpentaire", "pied_arriere"): ("pied", "Serre de serpentaire"), ("serpentaire", "dos"): ("", "Ailes de serpentaire"), ("serpentaire", "bouche"): ("", "Bec de serpentaire"),
    ("casoar", "arriere"): ("jambe", "Colonne de casoar"), ("casoar", "pied_arriere"): ("pied", "Pied à dague de casoar"), ("casoar", "dos"): ("", "Manteau de casoar"), ("casoar", "bouche"): ("", "Bec de casoar"), ("casoar", "tete"): ("", "Tête casquée de casoar"),
    ("albatros", "arriere"): ("jambe", "Patte d’albatros"), ("albatros", "pied_arriere"): ("pied", "Pied palmé d’albatros"), ("albatros", "dos"): ("", "Ailes immenses d’albatros"), ("albatros", "bouche"): ("", "Bec à narines d’albatros"),
    ("ara", "arriere"): ("jambe", "Patte d’ara"), ("ara", "pied_arriere"): ("pied", "Serre grimpeuse d’ara"), ("ara", "dos"): ("", "Ailes d’ara"), ("ara", "bouche"): ("", "Bec broyeur d’ara"), ("ara", "queue"): ("", "Longue queue d’ara"),
    ("flamant", "arriere"): ("jambe", "Échasse de flamant"), ("flamant", "pied_arriere"): ("pied", "Pied palmé de flamant"), ("flamant", "dos"): ("", "Ailes de flamant"), ("flamant", "bouche"): ("", "Bec filtreur de flamant"), ("flamant", "cou"): ("", "Cou en S de flamant"),
    ("pelican", "arriere"): ("jambe", "Patte de pélican"), ("pelican", "pied_arriere"): ("pied", "Pied palmé de pélican"), ("pelican", "dos"): ("", "Ailes de pélican"), ("pelican", "bouche"): ("", "Bec à poche de pélican"),
    ("effraie", "arriere"): ("jambe", "Patte d’effraie"), ("effraie", "pied_arriere"): ("pied", "Serre d’effraie"), ("effraie", "dos"): ("", "Ailes d’effraie"), ("effraie", "bouche"): ("", "Bec d’effraie"),
    ("requin", "avant"): ("nageoire", "Nageoire pectorale de requin"), ("requin", "arriere"): ("nageoire", "Nageoire pelvienne de requin"),
}
TYPE_OF = {"cornes": "oreilles", "plaque": "oreilles", "yeux2": "yeux", "yeux3": "yeux"}     # cornes et bois d'un animal : pièce du slot « oreilles », catégorie « corne »
# Bornes de la molette, volontairement larges : le joueur gonfle ou réduit chaque pièce comme il l'entend.
SCALE = {"corps": (0.5, 2.0), "cou": (0.4, 2.5), "tete": (0.4, 3.0), "bouche": (0.5, 2.0), "avant": (0.5, 2.0), "arriere": (0.5, 2.0),
         "queue": (0.4, 2.5), "dos": (0.4, 2.5), "cornes": (0.3, 3.0), "plaque": (0.3, 3.0), "yeux": (0.4, 3.5), "yeux2": (0.4, 3.5), "yeux3": (0.4, 3.5),
         "oreilles": (0.4, 3.0), "accessoires": (0.3, 3.0)}

# animal -> type -> (poids kg, stats, capacités, extra)
P = {
    "poney": {
        "corps": (130, {"endurance": 4, "vitesse": 1}, [], {}),
        "cou": (20, {"portee": 2}, [], {}),
        "tete": (15, {"endurance": 1}, [], {}),
        "bouche": (3, {}, [], {"diet": ["herbe", "fruit"]}),
        "yeux": (0.1, {}, ["vision_large"], {}),
        "oreilles": (0.2, {}, ["alerte"], {}),
        "avant": (12.5, {"vitesse": 2, "portance": 110}, [], {}),
        "arriere": (16.5, {"vitesse": 3, "saut": 2, "portance": 110}, [], {}),
        "pied_avant": (1.5, {"vitesse": 1}, [], {}),
        "pied_arriere": (1.5, {"vitesse": 1}, [], {}),
        "queue": (3, {"endurance": 1}, [], {}),
        "dos": (4, {"endurance": 1}, [], {}),
    },
    "crocodile": {
        "corps": (170, {"resistance": 5, "nage": 2, "endurance": 1}, [], {}),
        "cou": (15, {"nage": 1}, [], {}),
        "tete": (30, {"nage": 1, "resistance": 1}, [], {}),
        "bouche": (10, {"resistance": 1}, [], {"diet": ["proie", "poisson"]}),
        "yeux": (0.1, {}, ["eau_trouble"], {}),
        "oreilles": (0.1, {}, [], {}),
        "avant": (7, {"nage": 1, "vitesse": 1, "portance": 130}, [], {}),
        "arriere": (9, {"nage": 2, "vitesse": 1, "portance": 130}, [], {}),
        "pied_avant": (1, {"nage": 1}, [], {}),
        "pied_arriere": (1, {"nage": 1}, [], {}),
        "queue": (45, {"nage": 4}, ["nage"], {}),
        "dos": (20, {"resistance": 3}, [], {}),
    },
    "dromadaire": {
        "corps": (260, {"reserve_eau": 4, "endurance": 3}, ["sobre"], {}),
        "cou": (40, {"portee": 5}, [], {}),
        "tete": (18, {"reserve_eau": 1}, [], {}),
        "bouche": (4, {}, [], {"diet": ["herbe", "plante_coriace"]}),
        "yeux": (0.1, {}, ["anti_sable"], {}),
        "oreilles": (0.1, {}, [], {}),
        "avant": (22, {"vitesse": 2, "endurance": 1, "portance": 150}, [], {}),
        "arriere": (27, {"vitesse": 3, "endurance": 2, "portance": 150}, [], {}),
        "pied_avant": (3, {"endurance": 1}, [], {}),
        "pied_arriere": (3, {"endurance": 1}, [], {}),
        "queue": (2, {}, [], {}),
        "dos": (40, {"reserve_eau": 5}, [], {}),
    },
    "chimpanze": {
        "corps": (28, {"saut": 2, "vitesse": 1, "endurance": 2}, [], {"posture": 1}),
        "cou": (2, {"portee": 0.5}, [], {}),
        "tete": (6, {}, [], {}),
        "bouche": (1, {}, [], {"diet": ["fruit", "proie", "poisson"]}),
        "yeux": (0.1, {}, ["vision_precise"], {}),
        "oreilles": (0.1, {}, ["alerte"], {}),
        "avant": (4, {"vitesse": 1.5, "saut": 1, "portance": 50}, [], {}),
        "arriere": (5, {"saut": 5, "vitesse": 2, "portance": 50}, [], {}),
        "pied_avant": (0.5, {}, ["saisie"], {}),
        "pied_arriere": (0.5, {}, ["grimpe"], {}),
        "queue": (0, {}, [], {"empty": True}),
        "dos": (1, {"resistance": 1}, [], {}),
    },
}

# Loup : coureur d'endurance et chasseur, léger, sans défense ; ni nageur ni sobre.
P["loup"] = {
    "corps": (24, {"endurance": 3, "vitesse": 2}, [], {}),
    "cou": (4, {"portee": 1, "resistance": 0.5}, [], {}),
    "tete": (4.5, {"endurance": 1}, [], {}),
    "bouche": (1, {}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["vision_precise", "vision_nocturne"], {}),
    "oreilles": (0.1, {}, ["alerte"], {}),
    "avant": (2.4, {"vitesse": 2.5, "endurance": 1, "portance": 32}, [], {}),
    "arriere": (3.2, {"vitesse": 3, "saut": 3, "portance": 32}, [], {}),
    "pied_avant": (0.4, {"vitesse": 1}, [], {}),
    "pied_arriere": (0.4, {"vitesse": 1}, [], {}),
    "queue": (1, {"endurance": 0.5}, [], {}),
}

# Varan : chasseur lourd et cuirassé, bas sur pattes ; grimpe à la griffe et nage à la queue, mais ne court pas longtemps.
P["varan"] = {
    "corps": (42, {"resistance": 3.5, "endurance": 1, "nage": 1}, [], {}),
    "cou": (8, {"resistance": 1}, [], {}),
    "tete": (5, {"resistance": 0.5}, [], {}),
    "bouche": (1.5, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "oreilles": (0.1, {}, [], {}),
    "avant": (4.5, {"vitesse": 1.5, "resistance": 0.5, "portance": 60}, [], {}),
    "arriere": (5.5, {"vitesse": 2, "nage": 0.5, "saut": 0.5, "portance": 60}, [], {}),
    "pied_avant": (0.8, {}, ["grimpe"], {}),
    "pied_arriere": (0.8, {"vitesse": 0.5}, [], {}),
    "queue": (9, {"nage": 2.5, "resistance": 1}, ["nage"], {}),
}

# Dragon : la bête la plus forte et la plus chère. Cuirasse, crocs, bond porté par les ailes ; il boit et mange sa part.
P["dragon"] = {
    "corps": (120, {"resistance": 5, "endurance": 2.5}, [], {}),
    "cou": (16, {"portee": 2.5, "resistance": 1.5}, [], {}),
    "tete": (11, {"resistance": 1.5}, [], {}),
    "bouche": (4, {"resistance": 1.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "oreilles": (0.2, {}, ["alerte"], {}),
    "cornes": (1.5, {"resistance": 1.5}, [], {"siege": (0.0467, 0.0783, 0.0572)}),
    "avant": (11, {"vitesse": 2.5, "resistance": 1, "portance": 110}, [], {}),
    "arriere": (14, {"vitesse": 3, "saut": 2, "portance": 110}, [], {}),
    "pied_avant": (1.5, {"resistance": 0.5}, ["grimpe"], {}),
    "pied_arriere": (1.5, {"vitesse": 1}, [], {}),
    "queue": (16, {"resistance": 1.5, "nage": 1}, [], {}),
    "dos": (14, {"saut": 4, "endurance": 1}, ["vole"], {"voilure": 330}),
}

# Rhinocéros : un bélier vivant. Peau en plaques, charge courte et lourde, vue basse ; ne saute ni ne nage.
P["rhinoceros"] = {
    "corps": (190, {"resistance": 6, "endurance": 2}, [], {}),
    "cou": (26, {"resistance": 2.5}, [], {}),
    "tete": (22, {"resistance": 2.5}, [], {}),
    "bouche": (3, {}, [], {"diet": ["herbe", "plante_coriace"]}),
    "yeux": (0.1, {}, [], {}),
    "oreilles": (0.3, {}, ["alerte"], {}),
    "cornes": (4, {"resistance": 3}, [], {"siege": (0.0047, -0.1103, 0.2881)}),
    "avant": (18, {"vitesse": 2, "resistance": 1, "portance": 170}, [], {}),
    "arriere": (20, {"vitesse": 2.5, "resistance": 1, "portance": 170}, [], {}),
    "pied_avant": (3, {"resistance": 0.5}, [], {}),
    "pied_arriere": (3, {"vitesse": 0.5}, [], {}),
    "queue": (1, {}, [], {}),
}

# Cerf : grand coureur des bois, bond puissant, cou haut ; peu armé hors de ses bois, et craintif.
P["cerf"] = {
    "corps": (95, {"endurance": 3, "vitesse": 2.5}, [], {}),
    "cou": (13, {"portee": 2.5}, [], {}),
    "tete": (8, {"endurance": 0.5}, [], {}),
    "bouche": (2, {}, [], {"diet": ["herbe", "fruit"]}),
    "yeux": (0.1, {}, ["vision_large"], {}),
    "oreilles": (0.1, {}, ["alerte"], {}),
    "cornes": (4, {"resistance": 1.5}, [], {"siege": (0.0582, 0.1042, 0.0486)}),
    "avant": (8, {"vitesse": 2.5, "saut": 1, "portance": 80}, [], {}),
    "arriere": (11, {"vitesse": 3, "saut": 4, "portance": 80}, [], {}),
    "pied_avant": (0.8, {"vitesse": 1}, [], {}),
    "pied_arriere": (0.8, {"vitesse": 1}, [], {}),
    "queue": (0.5, {}, [], {}),
}

# Bouquetin : grimpeur trapu, bond de rocher en rocher, tête cuirassée ; ni sprinteur ni nageur.
P["bouquetin"] = {
    "corps": (52, {"endurance": 3, "resistance": 1.5}, [], {}),
    "cou": (7, {"portee": 1}, [], {}),
    "tete": (5, {"resistance": 1}, [], {}),
    "bouche": (1.2, {}, [], {"diet": ["herbe", "plante_coriace"]}),
    "yeux": (0.1, {}, ["vision_large"], {}),
    "oreilles": (0.1, {}, [], {}),
    "cornes": (5, {"resistance": 2.5}, [], {"siege": (0.0698, 0.0919, 0.0588)}),
    "avant": (4.5, {"vitesse": 1.5, "saut": 2, "portance": 55}, [], {}),
    "arriere": (6, {"vitesse": 2, "saut": 5, "portance": 55}, [], {}),
    "pied_avant": (0.6, {"saut": 1}, [], {}),
    "pied_arriere": (0.6, {"saut": 1}, ["grimpe"], {}),
    "queue": (0.3, {}, [], {}),
}

# Bison : masse et front de bélier, endurant, ne saute presque pas ; oreilles et yeux quelconques.
P["bison"] = {
    "corps": (330, {"endurance": 4, "resistance": 4.5}, [], {}),
    "cou": (40, {"resistance": 1.5}, [], {}),
    "tete": (24, {"resistance": 3}, [], {}),
    "bouche": (4, {}, [], {"diet": ["herbe"]}),
    "yeux": (0.1, {}, [], {}),
    "oreilles": (0.3, {}, [], {}),
    "cornes": (4, {"resistance": 1.5}, [], {"siege": (0.1571, 0.0865, 0.1252)}),
    "avant": (22, {"vitesse": 1.5, "portance": 190}, [], {}),
    "arriere": (24, {"vitesse": 2, "saut": 1, "portance": 190}, [], {}),
    "pied_avant": (3, {"vitesse": 0.5}, [], {}),
    "pied_arriere": (3, {"vitesse": 0.5}, [], {}),
    "queue": (1.5, {}, [], {}),
}

# Lion : tueur puissant et bondissant, vite essoufflé ; il se nourrit de proies seules.
P["lion"] = {
    "corps": (95, {"resistance": 3, "vitesse": 1.5}, [], {}),
    "cou": (16, {"resistance": 2}, [], {}),
    "tete": (14, {"resistance": 1}, [], {}),
    "bouche": (4, {"resistance": 1}, [], {"diet": ["proie"]}),
    "yeux": (0.1, {}, ["vision_precise", "vision_nocturne"], {}),
    "oreilles": (0.1, {}, [], {}),
    "avant": (9, {"vitesse": 2, "resistance": 1, "portance": 85}, [], {}),
    "arriere": (12, {"vitesse": 3, "saut": 4, "portance": 85}, [], {}),
    "pied_avant": (1.2, {"resistance": 0.5}, [], {}),
    "pied_arriere": (1.2, {"vitesse": 1}, [], {}),
    "queue": (2, {"saut": 0.5}, [], {}),
}

# Ours : masse et force, mange de tout, pêche et grimpe ; lourd et peu rapide.
P["ours"] = {
    "corps": (140, {"resistance": 5, "endurance": 1.5}, [], {}),
    "cou": (28, {"resistance": 1.5}, [], {}),
    "tete": (22, {"resistance": 1.5}, [], {}),
    "bouche": (5, {}, [], {"diet": ["proie", "poisson", "fruit"]}),
    "yeux": (0.1, {}, [], {}),
    "oreilles": (0.2, {}, ["alerte"], {}),
    "avant": (18, {"vitesse": 1.5, "resistance": 1, "nage": 0.5, "portance": 130}, ["grimpe"], {}),
    "arriere": (22, {"vitesse": 2, "nage": 0.5, "portance": 130}, [], {}),
    "pied_avant": (3, {"resistance": 1}, [], {}),
    "pied_arriere": (3, {"resistance": 0.5}, [], {}),
    "queue": (0.5, {}, [], {}),
}

# Sanglier : bélier trapu, fonce et encaisse, fouille le sol ; mange presque tout.
P["sanglier"] = {
    "corps": (62, {"resistance": 4, "endurance": 2, "vitesse": 0.5}, [], {}),
    "cou": (12, {"resistance": 2}, [], {}),
    "tete": (14, {"resistance": 2.5}, [], {}),
    "bouche": (3, {"resistance": 1}, [], {"diet": ["fruit", "plante_coriace", "proie"]}),
    "yeux": (0.1, {}, [], {}),
    "oreilles": (0.2, {}, ["alerte"], {}),
    "avant": (4, {"vitesse": 2, "endurance": 0.5, "portance": 55}, [], {}),
    "arriere": (6, {"vitesse": 2.5, "saut": 1, "portance": 55}, [], {}),
    "pied_avant": (0.5, {"vitesse": 0.5}, [], {}),
    "pied_arriere": (0.5, {"vitesse": 0.5}, [], {}),
    "queue": (0.4, {}, [], {}),
}

# Aigle : bipède léger, vif et bondissant ; tout son prix est dans l'œil, la serre et l'aile. Aucune défense, ni oreilles ni membres avant.
P["aigle"] = {
    "corps": (9, {"endurance": 2, "vitesse": 1}, [], {}),
    "cou": (1.5, {"portee": 0.5}, [], {}),
    "tete": (1.5, {}, [], {}),
    "bouche": (0.4, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "arriere": (1.6, {"vitesse": 2.5, "saut": 4, "portance": 26}, [], {}),
    "pied_arriere": (0.4, {"vitesse": 0.5}, ["saisie", "grimpe"], {}),
    "queue": (0.6, {"vitesse": 1}, [], {}),
    "dos": (3.5, {"saut": 4, "vitesse": 2, "endurance": 1}, ["vole"], {"voilure": 130}),
}

# Corbeau : le plus léger des volants, vif et rusé, mange de tout. Ses ailes n'enlèvent qu'un petit corps.
P["corbeau"] = {
    "corps": (2.6, {"endurance": 2.5, "vitesse": 1}, [], {}),
    "cou": (0.5, {"portee": 0.5}, [], {}),
    "tete": (0.6, {"endurance": 1}, [], {}),
    "bouche": (0.2, {"portee": 0.5}, [], {"diet": ["proie", "fruit", "poisson"]}),
    "yeux": (0.05, {}, ["vision_large"], {}),
    "arriere": (0.5, {"vitesse": 2.5, "saut": 4, "portance": 9}, [], {}),
    "pied_arriere": (0.15, {"vitesse": 0.5}, ["saisie"], {}),
    "queue": (0.2, {"vitesse": 1}, [], {}),
    "dos": (1.1, {"saut": 3, "vitesse": 2.5, "endurance": 2}, ["vole"], {"voilure": 60}),
}

# Vautour : lent, increvable, plane des heures vers la charogne. Large voilure, faible à terre.
P["vautour"] = {
    "corps": (12, {"endurance": 4.5, "resistance": 0.5}, [], {}),
    "cou": (2, {"portee": 2}, [], {}),
    "tete": (1.8, {"endurance": 1}, [], {}),
    "bouche": (0.6, {"resistance": 1.5}, [], {"diet": ["proie"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "arriere": (2, {"vitesse": 1, "saut": 2, "portance": 34}, [], {}),
    "pied_arriere": (0.5, {"resistance": 0.5}, [], {}),
    "queue": (0.8, {"endurance": 1}, [], {}),
    "dos": (5, {"endurance": 5, "saut": 2}, ["vole"], {"voilure": 190}),
}

# Effraie : chasse à l'ouïe, dans le noir et sans bruit. Fragile, vive, mais vite épuisée.
P["effraie"] = {
    "corps": (2.0, {"endurance": 1.5, "vitesse": 1}, [], {}),
    "cou": (0.4, {"portee": 0.5}, [], {}),
    "tete": (0.7, {}, ["alerte"], {}),
    "bouche": (0.1, {"resistance": 0.5}, [], {"diet": ["proie"]}),
    "yeux": (0.05, {}, ["vision_precise", "vision_nocturne"], {}),
    "arriere": (0.4, {"vitesse": 2, "saut": 4, "portance": 8}, [], {}),
    "pied_arriere": (0.15, {"vitesse": 0.5}, ["saisie"], {}),
    "queue": (0.15, {"vitesse": 0.5}, [], {}),
    "dos": (0.9, {"saut": 4, "vitesse": 3}, ["vole"], {"voilure": 50}),
}

# Faucon pèlerin : la bête la plus rapide du ciel. Tout pour la vitesse, rien pour le souffle ni pour encaisser.
P["faucon"] = {
    "corps": (1.6, {"vitesse": 3, "endurance": 1}, [], {}),
    "cou": (0.3, {"vitesse": 0.5}, [], {}),
    "tete": (0.4, {"vitesse": 0.5}, [], {}),
    "bouche": (0.1, {"resistance": 0.5}, [], {"diet": ["proie"]}),
    "yeux": (0.05, {}, ["vision_precise"], {}),
    "arriere": (0.35, {"vitesse": 1.5, "saut": 3, "portance": 7}, [], {}),
    "pied_arriere": (0.15, {"resistance": 0.5}, ["saisie"], {}),
    "queue": (0.15, {"vitesse": 2}, [], {}),
    "dos": (0.8, {"vitesse": 2, "saut": 3}, ["vole"], {"voilure": 42}),
}

# Serpentaire : le rapace qui marche. Il arpente la savane tout le jour et tue du pied ; il vole, mais lourdement.
P["serpentaire"] = {
    "corps": (4.2, {"endurance": 3, "vitesse": 1}, [], {}),
    "cou": (0.8, {"portee": 2}, [], {}),
    "tete": (0.6, {}, ["alerte"], {}),
    "bouche": (0.2, {"resistance": 0.5}, [], {"diet": ["proie"]}),
    "yeux": (0.05, {}, ["vision_precise"], {}),
    "arriere": (0.8, {"vitesse": 3, "saut": 4, "endurance": 1, "portance": 16}, [], {}),
    "pied_arriere": (0.3, {"vitesse": 1, "resistance": 1}, [], {}),
    "queue": (0.3, {"endurance": 1}, [], {}),
    "dos": (1.8, {"saut": 2, "endurance": 1}, ["vole"], {"voilure": 85}),
}

# Albatros : lourd et gauche à terre, il traverse les océans sans un battement. Il dort sur l'eau et y pêche.
P["albatros"] = {
    "corps": (6.0, {"endurance": 4.5, "nage": 0.5}, ["flotte"], {}),
    "cou": (0.7, {"portee": 1}, [], {}),
    "tete": (0.9, {"portee": 0.5}, [], {}),
    "bouche": (0.4, {"portee": 1.5, "resistance": 1}, [], {"diet": ["poisson", "proie"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "arriere": (1.0, {"vitesse": 0.5, "saut": 2, "portance": 18}, [], {}),
    "pied_arriere": (0.4, {"nage": 2}, [], {}),
    "queue": (0.3, {"vitesse": 0.5}, [], {}),
    "dos": (3.8, {"endurance": 7, "vitesse": 2.5}, ["vole"], {"voilure": 180}),
}

# Ara : un étau dans la gueule, des pattes de grimpeur, une queue qui le tient en l'air. Il casse les coques que les autres laissent.
P["ara"] = {
    "corps": (1.9, {"endurance": 2.5, "vitesse": 0.5}, [], {}),
    "cou": (0.4, {"portee": 0.5}, [], {}),
    "tete": (0.5, {"endurance": 0.5, "resistance": 0.5}, [], {}),
    "bouche": (0.2, {"portee": 0.5, "resistance": 2}, [], {"diet": ["fruit", "plante_coriace"]}),
    "yeux": (0.05, {}, ["vision_large"], {}),
    "arriere": (0.35, {"vitesse": 1.5, "saut": 3, "portance": 10}, [], {}),
    "pied_arriere": (0.15, {}, ["saisie", "grimpe"], {}),
    "queue": (0.2, {"vitesse": 2, "saut": 1.5}, [], {}),
    "dos": (1.0, {"saut": 3, "vitesse": 2, "endurance": 2}, ["vole"], {"voilure": 56}),
}

# Flamant : haut perché, frugal, infatigable. Il marche dans l'eau et tamise la vase ; il vole tendu, cou et pattes à l'horizontale.
P["flamant"] = {
    "corps": (2.2, {"endurance": 4}, ["flotte"], {}),
    "cou": (0.5, {"portee": 3}, [], {}),
    "tete": (0.25, {"portee": 0.5}, [], {}),
    "bouche": (0.1, {"endurance": 1}, [], {"diet": ["vase"]}),
    "yeux": (0.05, {}, ["vision_large"], {}),
    "arriere": (0.5, {"vitesse": 2, "saut": 3, "endurance": 1, "portance": 10}, [], {}),
    "pied_arriere": (0.15, {"nage": 2}, [], {}),
    "queue": (0.1, {"endurance": 0.5}, [], {}),
    "dos": (1.1, {"saut": 2.5, "endurance": 3.5, "vitesse": 1}, ["vole"], {"voilure": 62}),
}

# Pélican : lourd et creux. Il plane longtemps, lentement, se pose sur l'eau, y flotte et pêche ; à terre, il se dandine.
P["pelican"] = {
    "corps": (8.5, {"endurance": 3, "nage": 1}, ["flotte"], {}),
    "cou": (1.0, {"portee": 1.5}, [], {}),
    "tete": (1.2, {"portee": 1}, [], {}),
    "bouche": (0.6, {"portee": 1.5}, [], {"diet": ["poisson"]}),
    "yeux": (0.1, {}, ["vision_precise", "eau_trouble"], {}),
    "arriere": (1.2, {"vitesse": 0.5, "nage": 1, "saut": 2, "portance": 24}, [], {}),
    "pied_arriere": (0.4, {"nage": 2}, [], {}),
    "queue": (0.4, {"endurance": 1}, [], {}),
    "dos": (4.2, {"endurance": 5, "saut": 2.5}, ["vole"], {"voilure": 175}),
}

# Casoar : il ne vole pas, il charge. Court, bondit, encaisse, et ouvre un ventre d'un coup de pied. Mange les fruits tombés, et la chair.
P["casoar"] = {
    "corps": (32, {"endurance": 3, "vitesse": 1, "resistance": 2}, [], {}),
    "cou": (3.0, {"portee": 1.5}, [], {}),
    "tete": (2.2, {"resistance": 2.5}, [], {}),
    "bouche": (0.4, {"resistance": 0.5}, [], {"diet": ["fruit", "proie"]}),
    "yeux": (0.08, {}, ["vision_large"], {}),
    "arriere": (7.0, {"vitesse": 4, "saut": 3.5, "endurance": 1, "portance": 60}, [], {}),
    "pied_arriere": (1.2, {"vitesse": 1, "resistance": 2.5}, [], {}),
    "queue": (1.2, {"endurance": 1}, [], {}),
    "dos": (1.8, {"endurance": 1, "resistance": 1}, [], {}),
}

# Toucan : un bec démesuré au bout d'un petit corps. Cueille loin, grimpe bien, vole court et mange les fruits comme les œufs.
P["toucan"] = {
    "corps": (3.0, {"endurance": 2, "vitesse": 0.5}, [], {}),
    "cou": (0.5, {"portee": 0.5}, [], {}),
    "tete": (0.9, {"portee": 1.5, "endurance": 0.5}, [], {}),
    "bouche": (0.3, {"portee": 1.5, "resistance": 0.5}, [], {"diet": ["fruit", "proie"]}),
    "yeux": (0.05, {}, ["vision_large"], {}),
    "arriere": (0.5, {"vitesse": 1.5, "saut": 3.5, "portance": 10}, [], {}),
    "pied_arriere": (0.15, {}, ["saisie", "grimpe"], {}),
    "queue": (0.2, {"saut": 1}, [], {}),
    "dos": (0.9, {"saut": 3.5, "vitesse": 1.5, "endurance": 1}, ["vole"], {"voilure": 50}),
}

# Roussette géante : bipède voûté, fragile, portée par une grande voilure ; elle voit et entend tout, croque fruits et bêtes. Ni membres avant ni queue.
P["roussette"] = {
    "corps": (10, {"endurance": 2.5, "vitesse": 0.5}, [], {}),
    "cou": (1.5, {"portee": 0.5}, [], {}),
    "tete": (1.8, {"endurance": 1}, [], {}),
    "bouche": (0.4, {"resistance": 0.5}, [], {"diet": ["fruit", "proie"]}),
    "yeux": (0.1, {}, ["vision_precise", "vision_nocturne"], {}),
    "oreilles": (0.1, {}, ["alerte"], {}),
    "arriere": (1.4, {"vitesse": 1.5, "saut": 3, "portance": 26}, [], {}),
    "pied_arriere": (0.4, {}, ["saisie", "grimpe"], {}),
    "dos": (4.2, {"saut": 4, "vitesse": 2, "endurance": 1.5}, ["vole"], {"voilure": 165}),
}

# Gorille : masse et poigne, encaisse tout ; saute mal et s'essouffle vite.
P["gorille"] = {
    "corps": (95, {"resistance": 4.5, "endurance": 2}, [], {"posture": 1}),
    "cou": (12, {"resistance": 1.5}, [], {}),
    "tete": (12, {"resistance": 2}, [], {}),
    "bouche": (2.5, {"resistance": 0.5}, [], {"diet": ["fruit", "herbe", "plante_coriace"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "oreilles": (0.1, {}, ["alerte"], {}),
    "avant": (14, {"vitesse": 1.5, "resistance": 2.5, "portance": 130}, [], {}),
    "arriere": (10, {"vitesse": 2, "saut": 1.5, "portance": 90}, [], {}),
    "pied_avant": (1.5, {"resistance": 1}, ["saisie"], {}),
    "pied_arriere": (1.2, {}, [], {}),
    "queue": (0, {}, [], {"empty": True}),
}

# Blindé d'ailleurs (artwork 15) : six pattes, tout en armure ; lent, porteur, presque impossible à entamer.
P["blinde"] = {
    "corps": (120, {"endurance": 4, "resistance": 2.5}, [], {}),
    "cou": (10, {"resistance": 1}, [], {}),
    "tete": (12, {"resistance": 1.5}, [], {}),
    "bouche": (3, {"resistance": 0.5}, [], {"diet": ["proie", "charogne"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "cornes": (6, {"resistance": 1.5}, [], {"siege": (0.0, 0.0856, 0.0730)}),
    "plaque": (1.5, {"resistance": 0.5}, [], {"siege": (0.1528, -0.0408, -0.0059)}),
    "avant": (12, {"vitesse": 1.5, "resistance": 1, "portance": 170}, [], {"milieu": True}),
    "arriere": (13, {"vitesse": 1.5, "saut": 1, "resistance": 1, "portance": 170}, [], {}),
    "pied_avant": (1.5, {"resistance": 1}, ["fouille"], {"milieu": True}),
    "pied_arriere": (1.5, {"resistance": 0.5}, [], {}),
    "queue": (14, {"resistance": 1.5, "endurance": 0.5}, [], {}),
    "dos": (55, {"resistance": 5}, [], {}),
}

# Veilleur d'ailleurs (artwork 15) : un mur patient. Il guette de ses six pédoncules, masque clos ; la collerette s'ouvre avec la gueule.
P["veilleur"] = {
    "corps": (190, {"endurance": 4, "resistance": 4}, [], {}),
    "cou": (18, {"resistance": 1.5}, [], {}),
    "tete": (24, {"resistance": 2.5}, [], {}),
    "bouche": (4, {"resistance": 0.5}, [], {"diet": ["proie", "charogne"]}),
    "yeux": (0.1, {}, [], {}),
    "cornes": (2, {"vitesse": 0.5}, ["vision_precise"], {"siege": (0.1030, 0.1344, 0.0899)}),
    "plaque": (5, {"resistance": 1.5}, [], {"siege": (0.1521, 0.0505, 0.0399)}),
    "avant": (22, {"vitesse": 1, "resistance": 1.5, "portance": 300}, [], {}),
    "arriere": (24, {"vitesse": 1, "saut": 0.5, "resistance": 1.5, "portance": 300}, [], {}),
    "pied_avant": (3, {"resistance": 1}, ["fouille"], {}),
    "pied_arriere": (3, {"resistance": 0.5}, [], {}),
    "queue": (16, {"resistance": 1.5, "endurance": 0.5}, [], {}),
    "dos": (48, {"resistance": 4.5}, [], {}),
}

# Corolle d'ailleurs (artwork 15) : larve cuirassée, lente, qui s'ouvre en fleur sur ce qui passe. Presque aveugle.
P["corolle"] = {
    "corps": (95, {"endurance": 4.5, "resistance": 2}, [], {}),
    "cou": (12, {"resistance": 1.5}, [], {}),
    "tete": (9, {"resistance": 1}, [], {}),
    "bouche": (6, {"resistance": 1}, [], {"diet": ["proie", "charogne"]}),
    "yeux": (0.1, {}, ["alerte"], {}),
    "avant": (7, {"vitesse": 1.5, "resistance": 1, "portance": 130}, [], {"milieu": True}),
    "arriere": (8, {"vitesse": 1.5, "saut": 0.5, "resistance": 1, "portance": 130}, [], {}),
    "pied_avant": (0.8, {"resistance": 0.5}, ["fouille"], {"milieu": True}),
    "pied_arriere": (0.8, {"resistance": 0.5}, [], {}),
    "queue": (16, {"resistance": 1.5, "endurance": 0.5}, [], {}),
    "dos": (38, {"resistance": 4.5}, [], {}),
}

# Souffleur d'ailleurs (artwork 15) : six pattes à ventouses, une outre de gaz sur le dos qui l'allège et l'étouffe d'air. Grimpeur, peu résistant.
P["souffleur"] = {
    "corps": (52, {"endurance": 4, "resistance": 1}, [], {}),
    "cou": (6, {"resistance": 0.5}, [], {}),
    "tete": (6, {"resistance": 0.5}, [], {}),
    "bouche": (1.8, {"resistance": 0.5}, [], {"diet": ["proie", "charogne"]}),
    "yeux": (0.1, {}, ["vision_nocturne"], {}),
    "cornes": (0.4, {}, ["alerte"], {"siege": (0.0957, 0.0600, 0.2441), "levre": True}),
    "avant": (3.2, {"vitesse": 1.5, "saut": 1, "portance": 90}, [], {"milieu": True}),
    "arriere": (3.6, {"vitesse": 1.5, "saut": 2, "portance": 90}, [], {}),
    "pied_avant": (0.6, {"resistance": 0.5}, ["grimpe"], {"milieu": True}),
    "pied_arriere": (0.6, {"saut": 0.5}, [], {}),
    "dos": (7, {"endurance": 3.5, "saut": 1}, [], {}),
}

# Enlaceur d'ailleurs (artwork 15) : grimpeur à doigts collants, léger et agile ; sa queue saisit et étouffe.
P["enlaceur"] = {
    "corps": (30, {"endurance": 3, "vitesse": 1, "resistance": 1}, [], {}),
    "cou": (2.5, {"portee": 1}, [], {}),
    "tete": (2.2, {"resistance": 0.5}, [], {}),
    "bouche": (0.7, {"resistance": 0.5}, [], {"diet": ["proie"]}),
    "yeux": (0.1, {}, ["vision_nocturne"], {}),
    "cornes": (0.3, {}, ["alerte"], {"siege": (0.0463, 0.0803, 0.0428)}),
    "avant": (1.6, {"vitesse": 2, "saut": 1.5, "portance": 60}, [], {}),
    "arriere": (2.2, {"vitesse": 2, "saut": 3, "portance": 60}, [], {}),
    "pied_avant": (0.3, {"resistance": 0.5}, ["grimpe", "saisie"], {}),
    "pied_arriere": (0.4, {"saut": 0.5}, ["grimpe"], {}),
    "queue": (9, {"resistance": 1, "endurance": 1}, ["saisie"], {}),
    "dos": (1.5, {"resistance": 1}, [], {}),
}

# Linceul d'ailleurs (artwork 15) : presque sans poids, il flotte sous sa voile ; ses filaments engourdissent ce qu'ils touchent. Fragile.
P["cimier"] = {
    "corps": (85, {"endurance": 3, "vitesse": 2}, [], {}),
    "cou": (13, {"portee": 4}, [], {}),
    "tete": (6, {"portee": 1}, [], {}),
    "bouche": (1.6, {"resistance": 1, "portee": 0.5}, [], {"diet": ["herbe", "fruit"]}),
    "yeux": (0.1, {}, ["vision_large"], {}),
    "cornes": (1.5, {"resistance": 1}, [], {"siege": (0.0, 0.1014, 0.0014)}),
    "plaque": (0.8, {"resistance": 1}, [], {"siege": (0.0, 0.1014, 0.2557)}),
    "avant": (9, {"vitesse": 2.5, "saut": 1, "portance": 85}, [], {}),
    "arriere": (12, {"vitesse": 3, "saut": 3.5, "portance": 85}, [], {}),
    "pied_avant": (0.8, {"vitesse": 1}, [], {}),
    "pied_arriere": (0.8, {"vitesse": 1}, [], {}),
    "queue": (5, {"resistance": 0.5, "vitesse": 0.5}, [], {}),
    "dos": (3, {"resistance": 1.5}, [], {}),
}
P["cisaille"] = {
    "corps": (12, {"endurance": 2, "vitesse": 0.5}, [], {}),
    "cou": (2, {"portee": 2}, [], {}),
    "tete": (2, {"portee": 1}, [], {}),
    "bouche": (0.6, {"resistance": 1, "portee": 1}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["vision_precise"], {}),
    "cornes": (0.3, {"vitesse": 0.5}, [], {"siege": (0.0, 0.0479, -0.0287)}),
    "arriere": (1.6, {"vitesse": 1.5, "saut": 3, "portance": 30}, [], {}),
    "pied_arriere": (0.4, {}, ["saisie"], {}),
    "queue": (1.5, {"vitesse": 0.5, "resistance": 0.5}, [], {}),
    "dos": (4.6, {"saut": 4, "vitesse": 2, "endurance": 1}, ["vole"], {"voilure": 180}),
}
P["avaleur"] = {
    "corps": (80, {"nage": 1.5, "endurance": 3.5, "resistance": 1.5}, ["branchies"], {}),
    "cou": (16, {"nage": 0.5, "endurance": 1}, [], {}),
    "tete": (18, {"nage": 0.5, "endurance": 1}, [], {}),
    "bouche": (5, {"portee": 1, "endurance": 1}, [], {"diet": ["poisson", "vase"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "cornes": (1.2, {"resistance": 0.5, "endurance": 0.5}, [], {"siege": (0.0761, 0.2306, 0.0197)}),
    "plaque": (1.2, {"resistance": 0.5, "endurance": 0.5}, [], {"siege": (0.0731, -0.2233, 0.0180)}),
    "avant": (5, {"nage": 1.5, "portance": 0}, [], {}),
    "arriere": (2, {"nage": 1, "portance": 0}, [], {}),
    "queue": (14, {"nage": 4, "vitesse": 0.5}, ["nage"], {}),
    "dos": (3, {"nage": 0.5}, [], {}),
}
P["linceul"] = {
    "corps": (4, {"endurance": 3, "nage": 2, "vitesse": 2.5}, ["branchies"], {}),
    "tete": (1.4, {"resistance": 0.5}, [], {}),
    "bouche": (0.2, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.05, {}, ["vision_large"], {}),
    "cornes": (0.5, {"portee": 1.5}, ["engourdit"], {"siege": (0.0639, 0.0093, -0.0011), "levre": True}),
    "dos": (2.2, {"endurance": 2, "saut": 1.5, "nage": 1, "portance": 80}, ["suspend"], {}),
}

# Coureur d'ailleurs (artwork 15) : bipède de course qui voit partout à la fois. Fragile ; ses bras ne portent rien (portance 0).
P["coureur"] = {
    "corps": (44, {"endurance": 3.5, "vitesse": 2, "resistance": 1}, [], {}),
    "cou": (6, {"portee": 2}, [], {}),
    "tete": (5, {"resistance": 0.5}, [], {}),
    "bouche": (1.5, {"resistance": 0.5}, [], {"diet": ["proie"]}),
    "yeux": (0.1, {}, ["vision_large"], {}),
    "yeux2": (0.1, {}, ["vision_precise"], {"siege": (0.0585, 0.0356, 0.1898)}),
    "yeux3": (0.1, {}, ["eau_trouble"], {"siege": (0.0486, 0.0085, 0.2757)}),
    "oreilles": (0.2, {}, ["alerte"], {}),
    "cornes": (0.4, {"resistance": 0.5}, [], {"siege": (0.0000, 0.1086, 0.0798)}),
    "avant": (1.5, {"portance": 0}, [], {}),
    "arriere": (9, {"vitesse": 4.5, "saut": 4.5, "portance": 60}, [], {}),
    "pied_avant": (0.3, {"resistance": 0.5}, [], {}),
    "pied_arriere": (1.2, {"vitesse": 1.5}, [], {}),
    "queue": (4, {"vitesse": 0.5, "endurance": 0.5}, [], {}),
}

# Marins (artwork 13) : aucun pied, des nageoires qui ne portent rien à terre. Pas d'oreilles.
# Requin blanc : le plus vif, il respire dans l'eau ; tout est dans la queue et la mâchoire.
P["requin"] = {
    "corps": (90, {"nage": 1.5, "resistance": 2.5, "endurance": 2}, ["branchies"], {}),
    "cou": (18, {"nage": 0.5, "resistance": 1}, [], {}),
    "tete": (20, {"nage": 0.5, "resistance": 1}, [], {}),
    "bouche": (6, {"resistance": 1}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "avant": (5, {"nage": 1, "portance": 0}, [], {}),
    "arriere": (1, {"nage": 1, "portance": 0}, [], {}),
    "queue": (16, {"nage": 4, "vitesse": 1}, ["nage"], {}),
    "dos": (4, {"nage": 0.5, "resistance": 0.5}, [], {}),
}

# Requin-marteau : plus long et plus souple que le blanc, moins puissant ; ses yeux au bout des ailes voient presque tout autour de lui.
P["requin_marteau"] = {
    "corps": (74, {"nage": 2, "resistance": 2, "endurance": 2.5}, ["branchies"], {}),
    "cou": (15, {"nage": 0.5, "resistance": 1}, [], {}),
    "tete": (22, {"nage": 0.5, "resistance": 1.5, "portee": 0.5}, ["vision_large"], {}),
    "bouche": (4, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.2, {}, ["eau_trouble"], {}),
    "avant": (4, {"nage": 1, "portance": 0}, [], {}),
    "arriere": (1, {"nage": 0.5, "portance": 0}, [], {}),
    "queue": (14, {"nage": 4, "vitesse": 1}, ["nage"], {}),
    "dos": (6, {"nage": 1, "resistance": 0.5}, [], {}),
}

# Raie manta : grande nageuse paisible, elle filtre l'eau. Rapide sous la surface, sans défense, échouée à terre.
P["raie"] = {
    "corps": (62, {"nage": 2, "endurance": 6, "resistance": 2.5}, ["branchies", "nage"], {}),
    "tete": (12, {"endurance": 3, "resistance": 1}, [], {}),
    "bouche": (2, {"endurance": 2}, [], {"diet": ["poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble", "vision_large"], {}),
    "avant": (14, {"nage": 5, "endurance": 4, "portance": 0}, [], {}),
    "queue": (2, {"nage": 1}, [], {}),
}

# Hippocampe : lent, cuirassé d'anneaux ; il s'accroche par la queue et aspire de petites proies.
P["hippocampe"] = {
    "corps": (16, {"resistance": 4, "endurance": 2, "nage": 0.5}, ["branchies", "nage"], {}),
    "cou": (4, {"resistance": 1.5, "portee": 1}, [], {}),
    "tete": (4, {"resistance": 1.5, "endurance": 1}, [], {}),
    "bouche": (0.4, {"portee": 1}, [], {"diet": ["poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble", "vision_large"], {}),
    "avant": (0.4, {"nage": 1.5, "portance": 0}, [], {}),
    "queue": (6, {"resistance": 1, "endurance": 1}, ["saisie"], {}),
    "dos": (0.6, {"nage": 2.5}, [], {}),
}

# Poulpe : tout en bras. Il respire dans l'eau, rampe à terre, saisit, et rompt le combat plutôt qu'il n'encaisse.
P["poulpe"] = {
    "corps": (6, {"nage": 2, "endurance": 2}, ["branchies", "nage"], {}),
    "tete": (14, {"nage": 1.5, "endurance": 1}, [], {}),
    "bouche": (0.4, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["vision_precise", "eau_trouble"], {}),
    "avant": (5, {"nage": 1.5, "portee": 2.5, "portance": 60}, ["saisie"], {}),
    "arriere": (5, {"nage": 2, "saut": 1, "portance": 60}, ["grimpe"], {}),
}

# Murène : embusquée, tout en longueur. Elle nage de tout le corps, mord et ne lâche pas ; à terre elle rampe.
P["murene"] = {
    "corps": (20, {"resistance": 3, "endurance": 3, "nage": 1}, ["branchies"], {}),
    "cou": (6, {"resistance": 1}, [], {}),
    "tete": (6, {"resistance": 2, "portee": 1.5}, [], {}),
    "bouche": (1.5, {"resistance": 1, "portee": 1}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "avant": (0.3, {"nage": 0.5, "portance": 0}, [], {}),
    "queue": (18, {"nage": 4.5, "vitesse": 1, "endurance": 2}, ["nage"], {}),
}

# Homard : cuirassé et lent, il marche au fond comme sur la rive. Ses pinces saisissent et broient ; il ne rompt guère.
P["homard"] = {
    "corps": (26, {"resistance": 5, "endurance": 3}, ["branchies"], {}),
    "tete": (12, {"resistance": 3}, [], {}),
    "bouche": (0.6, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "cornes": (0.3, {"portee": 0.5}, ["vision_large"], {"siege": (0.0605, -0.0119, 0.3231)}),
    "avant": (5, {"resistance": 1.5, "portee": 1, "portance": 0}, [], {}),
    "pied_avant": (4, {"resistance": 1, "portee": 1.5}, ["saisie"], {}),
    "arriere": (7, {"vitesse": 0.5, "portance": 70}, ["fond", "grimpe"], {}),
    "queue": (12, {"resistance": 2, "nage": 2, "saut": 0.5}, ["nage"], {}),
}

# Orque : moins vive que le requin, plus lourde et plus dure ; elle respire à la surface. Pas de membres arrière.
P["orque"] = {
    "corps": (150, {"nage": 1, "resistance": 4.5, "endurance": 3}, [], {}),
    "cou": (30, {"nage": 0.5, "resistance": 1.5}, [], {}),
    "tete": (35, {"nage": 0.5, "resistance": 2}, [], {}),
    "bouche": (12, {"resistance": 1}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "avant": (9, {"nage": 1, "resistance": 0.5, "portance": 0}, [], {}),
    "queue": (28, {"nage": 3, "vitesse": 1, "resistance": 1}, ["nage"], {}),
    "dos": (6, {"nage": 0.5, "resistance": 1}, [], {}),
}

# Phoque : souple et gras, il plonge longtemps et se hisse sur la rive à grands coups de reins (« rive »). Il respire à la surface.
P["phoque"] = {
    "corps": (95, {"nage": 1.5, "resistance": 3.5, "endurance": 3}, [], {}),
    "cou": (16, {"nage": 0.5, "portee": 0.5, "resistance": 1}, [], {}),
    "tete": (9, {"nage": 0.5, "resistance": 1.5}, ["alerte"], {}),
    "bouche": (2, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "avant": (4, {"nage": 1, "resistance": 0.5, "portance": 0}, ["rive"], {}),
    "queue": (14, {"nage": 3, "vitesse": 0.5, "resistance": 0.5}, ["nage"], {}),
}

# Rascasse volante : petite, lente, sûre d'elle. Elle ne fuit pas : ses épines dorsales sont venimeuses (« venin »).
P["rascasse"] = {
    "corps": (15, {"nage": 0.5, "resistance": 3.5, "endurance": 2}, ["branchies"], {}),
    "cou": (4, {"resistance": 1.5}, [], {}),
    "tete": (5, {"resistance": 2}, ["alerte"], {}),
    "bouche": (1, {"resistance": 0.5}, [], {"diet": ["proie", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "oreilles": (0.1, {"portee": 0.5}, [], {}),
    "avant": (1.5, {"nage": 0.5, "resistance": 1.5, "portance": 0}, [], {}),
    "arriere": (0.5, {"nage": 0.5, "portance": 0}, [], {}),
    "queue": (3, {"nage": 1.5, "resistance": 0.5}, ["nage"], {}),
    "dos": (1.5, {"resistance": 2.5}, ["venin"], {}),
}

# Narval : gros souffleur des eaux froides, sans dorsale. Sa dent est une lance : elle allonge le coup.
P["narval"] = {
    "corps": (120, {"nage": 1, "resistance": 4, "endurance": 3.5}, [], {}),
    "cou": (28, {"nage": 0.5, "resistance": 1}, [], {}),
    "tete": (24, {"nage": 0.5, "resistance": 1.5}, ["alerte"], {}),
    "bouche": (4, {"resistance": 0.5}, [], {"diet": ["poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "avant": (6, {"nage": 0.5, "resistance": 0.5, "portance": 0}, [], {}),
    "queue": (26, {"nage": 3, "vitesse": 0.5, "resistance": 0.5}, ["nage"], {}),
    "cornes": (4, {"portee": 1.5, "resistance": 1}, [], {"siege": (0.0, 0.0429, 0.4016)}),
}

# Tortue marine : lente, cuirassée, endurante ; elle broute, happe un poisson, et remonte respirer.
P["tortue"] = {
    "corps": (95, {"nage": 0.5, "resistance": 8, "endurance": 4, "reserve_eau": 1}, [], {}),
    "cou": (6, {"portee": 1, "resistance": 1}, [], {}),
    "tete": (7, {"resistance": 2.5}, [], {}),
    "bouche": (2, {"resistance": 1}, [], {"diet": ["herbe", "poisson"]}),
    "yeux": (0.1, {}, ["eau_trouble"], {}),
    "avant": (6, {"nage": 1.5, "resistance": 0.5, "portance": 0}, ["nage"], {}),
    "arriere": (3, {"nage": 1, "resistance": 0.5, "portance": 0}, [], {}),
    "queue": (0.6, {"resistance": 0.5}, [], {}),
}

# Cornes et accessoires, sans animal : id -> (type, nom, poids, stats, catégorie). Stats dégressives si on les répète.
ORNEMENTS = {
    "corne_belier": ("oreilles", "Corne de bélier", 2.2, {"resistance": 1.5}, "corne"),
    "corne_taureau": ("oreilles", "Corne de taureau", 1.6, {"resistance": 1}, "corne"),
    "corne_bouc": ("oreilles", "Corne de bouquetin", 1.5, {"resistance": 1}, "corne"),
    "corne_rhino": ("oreilles", "Corne de rhinocéros", 2.0, {"resistance": 1.5}, "corne"),
    "corne_spirale": ("oreilles", "Corne vrillée", 1.0, {"resistance": 0.5}, "corne"),
    "corne_bois": ("oreilles", "Bois mort", 1.2, {"resistance": 0.5}, "corne"),
    "acc_epine": ("accessoires", "Épine", 0.4, {"resistance": 0.5}, ""),
    "acc_plaque": ("accessoires", "Plaque osseuse", 1.2, {"resistance": 1}, ""),
    "acc_defense": ("accessoires", "Défense", 0.8, {"resistance": 0.5}, ""),
    "acc_voile": ("accessoires", "Aileron", 0.4, {"nage": 0.5}, ""),
    "acc_crins": ("accessoires", "Touffe de crins", 0.1, {}, ""),
    "acc_bubons": ("accessoires", "Bubons", 0.3, {"resistance": 0.5}, ""),
}


def psa(items):
    return "PackedStringArray(" + ", ".join(f'"{i}"' for i in items) + ")"


def fiche(path, pid, name, animal, t, glb, scale, weight, stats, caps=(), diet=(), posture=0, category="", siege=None, voilure=0, milieu=False, levre=False):
    """Écrit une fiche .tres ; glb : chemin res:// du modèle, ou None."""
    lines = [f'[gd_resource type="Resource" script_class="PartDef" load_steps={3 if glb else 2} format=3]\n',
             '[ext_resource type="Script" path="res://src/Core/PartDef.cs" id="1"]']
    if glb:
        lines.append(f'[ext_resource type="PackedScene" path="{glb}" id="2"]')
    lines += ["\n[resource]", 'script = ExtResource("1")', f'Id = "{pid}"', f'DisplayName = "{name}"',
              f'Animal = "{animal}"', f"Type = {TYPES.index(t)}"]
    if glb:
        lines.append('Model = ExtResource("2")')
    lines += [f"AcceptedAnchors = {psa(ACCEPT.get(t, [t]))}", f"MinScale = {scale[0]}", f"MaxScale = {scale[1]}",
              f"Weight = {float(weight)}", "Stats = {" + ", ".join(f'"{k}": {float(v)}' for k, v in stats.items()) + "}",
              f"Capabilities = {psa(caps)}", f"Diet = {psa(diet)}", f"Posture = {posture}"]
    if category:
        lines.append(f'Category = "{category}"')
    if siege:
        lines.append("Siege = Vector3(%s)" % ", ".join(str(v) for v in siege))
    if voilure:
        lines.append(f"Voilure = {float(voilure)}")     # kg soulevés en vol
    if milieu:
        lines.append("AuMilieu = true")     # animal à six pattes
    if levre:
        lines.append("Levre = true")     # barbillons : sur une autre tête, ils cherchent la lèvre
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


def main():
    n = 0
    for animal, parts in P.items():
        os.makedirs(os.path.join(ROOT, animal), exist_ok=True)
        for t, (weight, stats, caps, extra) in parts.items():
            pid = f"{animal}_{t}"
            model = f"{animal}_{MODEL_OF.get(t, t)}"
            empty = extra.get("empty")
            has_model = os.path.exists(os.path.join(ROOT, animal, model + ".glb")) and not empty
            if not has_model and not empty:
                print(f"  (pas de modèle pour {pid}, fiche ignorée)")
                continue
            de = ANIMAL_DE.get(animal, "de " + ANIMAL_LABEL[animal])
            category, name = NAMES.get((animal, t), ("oreille" if t == "oreilles" else "", f"{TYPE_LABEL.get(t, t)} {de}"))
            fiche(os.path.join(ROOT, animal, pid + ".tres"), pid, "Aucune queue" if empty else name, animal, TYPE_OF.get(t, t),
                  f"res://parts/{animal}/{model}.glb" if has_model else None, SCALE.get(t, (0.7, 1.4)), weight, stats, caps,
                  extra.get("diet", []), extra.get("posture", 0), category, extra.get("siege"), extra.get("voilure", 0), extra.get("milieu", False), extra.get("levre", False))
            n += 1
    for pid, (t, name, weight, stats, category) in ORNEMENTS.items():
        fiche(os.path.join(ROOT, "ornements", pid + ".tres"), pid, name, "", t, f"res://parts/ornements/{pid}.glb", SCALE[t], weight, stats,
              category=category)
        n += 1
    print(f"{n} fiches écrites")


if __name__ == "__main__":
    main()
