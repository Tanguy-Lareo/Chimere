"""Point d'entrée : régénère les 51 .glb des pièces puis les planches de contrôle.

    blender -t 1 -b --python tools/blender/generate_all.py
    blender -t 1 -b --python tools/blender/generate_all.py -- poney            (un seul animal)
    blender -t 1 -b --python tools/blender/generate_all.py -- --no-render      (sans les planches)

Déterministe avec « -t 1 » (un seul fil) : la décimation de Blender varie très légèrement
d'une exécution à l'autre en multifil. Aucune autre source d'aléa que le hachage des coordonnées.
"""
import importlib
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
ROOT = os.path.dirname(os.path.dirname(HERE))
PARTS = os.path.join(ROOT, "game", "parts")

import chimlib  # noqa: E402

ANIMALS = ["poney", "crocodile", "dromadaire", "chimpanze", "loup", "lion", "ours", "sanglier", "varan", "dragon", "rhinoceros", "cerf", "bouquetin", "bison", "requin", "aigle", "coureur", "blinde", "veilleur", "corolle", "souffleur", "enlaceur", "linceul", "avaleur", "cisaille", "cimier", "ornements", "gorille", "raie", "hippocampe", "roussette", "toucan", "corbeau", "vautour", "effraie", "faucon", "serpentaire", "casoar", "pelican", "flamant", "ara", "albatros", "orque", "tortue", "poulpe", "murene", "homard", "requin_marteau", "phoque", "rascasse", "narval"]   # ornements : cornes et accessoires


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    render = "--no-render" not in argv
    wanted = [a for a in argv if not a.startswith("--")] or ANIMALS
    for animal in wanted:
        mod = importlib.import_module(animal)
        for piece in mod.pieces():
            path = os.path.join(PARTS, animal, piece.pid + ".glb")
            tris = chimlib.export(piece, path)
            print("[piece] %-22s %4d triangles" % (piece.pid, tris))
    import verify_glb
    ok = verify_glb.check_all(PARTS, wanted)
    if not ok:
        print("ÉCHEC de la vérification des gabarits")
        sys.exit(1)
    if render:
        import render_sheets
        render_sheets.render_all([a for a in wanted if a in render_sheets.TINTS])   # modèles définitifs : atelier_rendu.py


main()
