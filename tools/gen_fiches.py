#!/usr/bin/env python3
"""Génère les fiches .tres des pièces (game/parts/<animal>/<id>.tres).

Les fiches sont du contenu : on peut aussi les éditer à la main dans Godot. Ce script sert à
(re)produire le jeu de base et à équilibrer les stats en un seul endroit.
Usage : python3 tools/gen_fiches.py
"""
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "game", "parts")
TYPES = ["corps", "cou", "tete", "bouche", "yeux", "oreilles", "avant", "arriere", "queue", "dos"]
TYPE_LABEL = {"corps": "Corps", "cou": "Cou", "tete": "Tête", "bouche": "Bouche", "yeux": "Yeux",
              "oreilles": "Oreilles", "avant": "Membres avant", "arriere": "Membres arrière",
              "queue": "Queue", "dos": "Dos"}
ANIMAL_LABEL = {"poney": "poney", "crocodile": "crocodile", "dromadaire": "dromadaire", "chimpanze": "chimpanzé"}
ACCEPT = {"avant": ["avant", "arriere"], "arriere": ["arriere", "avant"], "tete": ["tete", "cou"]}
SCALE = {"yeux": (0.6, 1.6), "oreilles": (0.6, 1.6)}

# animal -> type -> (poids kg, stats, capacités, extra)
P = {
    "poney": {
        "corps": (130, {"endurance": 4, "vitesse": 1}, [], {}),
        "cou": (20, {"portee": 2}, [], {}),
        "tete": (15, {"endurance": 1}, [], {}),
        "bouche": (3, {}, [], {"diet": ["herbe", "fruit"]}),
        "yeux": (0.1, {}, ["vision_large"], {}),
        "oreilles": (0.2, {}, ["alerte"], {}),
        "avant": (14, {"vitesse": 3, "portance": 110}, [], {}),
        "arriere": (18, {"vitesse": 4, "saut": 2, "portance": 110}, [], {}),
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
        "avant": (8, {"nage": 2, "vitesse": 1, "portance": 130}, [], {}),
        "arriere": (10, {"nage": 3, "vitesse": 1, "portance": 130}, [], {}),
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
        "avant": (25, {"vitesse": 2, "endurance": 2, "portance": 150}, [], {}),
        "arriere": (30, {"vitesse": 3, "endurance": 3, "portance": 150}, [], {}),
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
        "avant": (4.5, {"vitesse": 1.5, "saut": 1, "portance": 50}, ["saisie"], {}),
        "arriere": (5.5, {"saut": 5, "vitesse": 2, "portance": 50}, ["grimpe"], {}),
        "queue": (0, {}, [], {"empty": True}),
        "dos": (1, {"resistance": 1}, [], {}),
    },
}


def psa(items):
    return "PackedStringArray(" + ", ".join(f'"{i}"' for i in items) + ")"


def main():
    n = 0
    for animal, parts in P.items():
        os.makedirs(os.path.join(ROOT, animal), exist_ok=True)
        for t, (weight, stats, caps, extra) in parts.items():
            pid = f"{animal}_{t}"
            glb = os.path.join(ROOT, animal, pid + ".glb")
            has_model = os.path.exists(glb) and not extra.get("empty")
            if not has_model and not extra.get("empty"):
                print(f"  (pas de modèle pour {pid}, fiche ignorée)")
                continue
            lines = []
            steps = 3 if has_model else 2
            lines.append(f'[gd_resource type="Resource" script_class="PartDef" load_steps={steps} format=3]\n')
            lines.append('[ext_resource type="Script" path="res://src/Core/PartDef.cs" id="1"]')
            if has_model:
                lines.append(f'[ext_resource type="PackedScene" path="res://parts/{animal}/{pid}.glb" id="2"]')
            lines.append("\n[resource]")
            lines.append('script = ExtResource("1")')
            lines.append(f'Id = "{pid}"')
            name = f"{TYPE_LABEL[t]} de {ANIMAL_LABEL[animal]}"
            if extra.get("empty"):
                name = "Aucune queue"
            lines.append(f'DisplayName = "{name}"')
            lines.append(f'Animal = "{animal}"')
            lines.append(f"Type = {TYPES.index(t)}")
            if has_model:
                lines.append('Model = ExtResource("2")')
            lines.append(f"AcceptedAnchors = {psa(ACCEPT.get(t, [t]))}")
            lo, hi = SCALE.get(t, (0.7, 1.4))
            lines.append(f"MinScale = {lo}")
            lines.append(f"MaxScale = {hi}")
            lines.append(f"Weight = {float(weight)}")
            lines.append("Stats = {" + ", ".join(f'"{k}": {float(v)}' for k, v in stats.items()) + "}")
            lines.append(f"Capabilities = {psa(caps)}")
            lines.append(f"Diet = {psa(extra.get('diet', []))}")
            lines.append(f"Posture = {extra.get('posture', 0)}")
            with open(os.path.join(ROOT, animal, pid + ".tres"), "w", encoding="utf-8") as f:
                f.write("\n".join(lines) + "\n")
            n += 1
    print(f"{n} fiches écrites")


if __name__ == "__main__":
    main()
