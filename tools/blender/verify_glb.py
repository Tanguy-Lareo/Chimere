"""Vérifie les .glb contre les gabarits (Python pur, sans Blender) :

    python3 tools/blender/verify_glb.py

Contrôle : nœuds exigés (noms exacts, hiérarchie), aucun point dans les noms, pas de
rotation ni d'échelle sur les nœuds mesh ni sur la racine, matériaux Peau/Dur seulement,
COLOR_0 sur chaque primitive, budget de triangles. Affiche les dimensions clés.
"""
import json
import os
import struct
import sys

TYPES = ["corps", "cou", "tete", "bouche", "yeux", "oreilles", "avant", "arriere", "queue", "dos", "cornes", "plaque", "yeux2", "yeux3"]     # yeux2, yeux3 : yeux de plus
ANIMALS = ["narval", "rascasse", "phoque", "blinde", "veilleur", "corolle", "souffleur", "enlaceur", "linceul", "avaleur", "cisaille", "cimier", "orque", "tortue", "poulpe", "requin", "poney", "crocodile", "dromadaire", "chimpanze", "loup", "lion", "ours", "sanglier", "varan", "dragon", "rhinoceros", "cerf", "bouquetin", "bison", "aigle", "gorille", "raie", "hippocampe", "ornements", "coureur", "roussette", "toucan", "corbeau", "vautour", "effraie", "faucon", "serpentaire", "casoar", "pelican", "flamant", "ara", "albatros", "murene", "homard", "requin_marteau"]
DEFINITIFS = {"narval", "rascasse", "phoque", "blinde", "veilleur", "corolle", "souffleur", "enlaceur", "linceul", "avaleur", "cisaille", "cimier", "coureur", "orque", "tortue", "poulpe", "requin", "crocodile", "poney", "dromadaire", "chimpanze", "loup", "lion", "ours", "sanglier", "varan", "dragon", "rhinoceros", "cerf", "bouquetin", "bison", "aigle", "gorille", "raie", "hippocampe", "roussette", "toucan", "corbeau", "vautour", "effraie", "faucon", "serpentaire", "casoar", "pelican", "flamant", "ara", "albatros", "murene", "homard", "requin_marteau"}     # modèles d'après les artworks 09 à 11 et 18 : fourrure en relief, budgets plus larges
BUDGET = {"corps": 500, "tete": 800, "cou": 700, "avant": 700, "arriere": 700, "queue": 600, "bouche": 450, "dos": 650}
BUDGET_DEFINITIF = {"corps": 3000, "cou": 2800, "tete": 3400, "bouche": 800, "yeux": 400, "oreilles": 400, "avant": 1800, "arriere": 2000,
                    "queue": 2000, "dos": 1500, "cornes": 1000, "plaque": 200}
BUDGET_ANIMAL = 17000     # animal entier, membres et détails comptés deux fois
BUDGET_PIECE = {"phoque_tete": 3600, "linceul_dos": 4200, "linceul_cornes": 1700, "enlaceur_queue": 2600, "homard_avant": 3000, "aigle_dos": 5400, "corbeau_dos": 5600, "vautour_dos": 5800, "effraie_dos": 6200, "faucon_dos": 7300, "serpentaire_dos": 5900, "albatros_dos": 6400, "ara_dos": 5800, "flamant_dos": 5900, "pelican_dos": 5900, "roussette_dos": 2800, "avaleur_cornes": 1300, "avaleur_plaque": 1300, "cisaille_dos": 2800, "cimier_plaque": 260, "toucan_dos": 5000, "poulpe_avant": 2900, "poulpe_arriere": 2900, "murene_corps": 5000, "murene_queue": 4900, "murene_bouche": 1700, "murene_tete": 4000, "blinde_dos": 2600, "veilleur_cornes": 1300, "veilleur_plaque": 900, "corolle_dos": 1600, "corolle_bouche": 3200, "souffleur_dos": 2600, "souffleur_bouche": 1500}     # deux ailes emplumées ; un oiseau n'a pas de membres avant, son total reste sous le budget
PAIRES = ("yeux", "yeux2", "yeux3", "oreilles", "cornes", "plaque", "avant", "arriere")
FACULTATIVES = {"dos"}    # pièce qu'un modèle définitif peut ne pas avoir (le relief du dos fait partie du corps)
ABSENTES = {"enlaceur": {"oreilles"}, "linceul": {"arriere", "avant", "cou", "oreilles", "queue"}, "homard": {"cou", "oreilles"}} | {a: {"avant", "oreilles"} for a in ("aigle", "corbeau", "vautour", "effraie", "faucon", "serpentaire", "casoar", "pelican", "flamant", "ara", "albatros", "toucan")} | {"roussette": {"avant", "queue"}, "cisaille": {"avant", "oreilles"}, "cimier": {"oreilles"}, "poulpe": {"cou", "oreilles", "queue"}, "blinde": {"oreilles"}, "veilleur": {"oreilles"}, "corolle": {"oreilles"}, "souffleur": {"oreilles", "queue"}}     # l'animal n'a pas cette pièce
EMPTY_PIECES = {"chimpanze_queue", "gorille_queue"}
# Marins : nageoires sans pied, articulées dans l'axe du membre et non dans le plan YZ ; pièces que l'animal n'a pas
MARINS = {"narval": {"oreilles", "arriere"}, "rascasse": set(), "phoque": {"oreilles", "arriere"}, "requin": {"oreilles"}, "avaleur": {"oreilles"}, "requin_marteau": {"oreilles"}, "raie": {"cou", "oreilles", "arriere"}, "hippocampe": {"oreilles", "arriere"},
          "murene": {"oreilles", "arriere"}, "orque": {"oreilles", "arriere"}, "tortue": {"oreilles", "dos"}}
NAGEOIRE = ["Upper", "Lower"]
# Bras souples : un maillage fixe par bras (Bras1, Bras2), et à côté sa chaîne de nœuds vides (Os1_0, Os1_1 ...), où le jeu passe les os
TENTACULES = {"poulpe"}
GRAPPES = {"homard"}     # pattes arrière en grappe, même format que les bras souples
PORTES = {"homard"}      # membres avant portés, coude hors du plan YZ ; seconde main « FootD » si la droite diffère
BRAS = ["Bras1", "Os1_0", "Os1_1", "Os1_2", "Os1_3"]
# Queues souples : un seul maillage (Seg1) et une file de nœuds vides emboîtés (Seg2 à SegN), le dernier à la pointe
COUDES_ECARTES = {"enlaceur"}      # coudes et genoux de gecko, de côté : le jeu plie la patte dans leur plan (LegRig.Pole)
QUEUES_SOUPLES = {"murene", "enlaceur"}
REQUIRED = {
    "corps": ["Anchor_cou", "Anchor_queue", "Anchor_dos", "Anchor_avant_L", "Anchor_arriere_L"],
    "cou": ["Anchor_tete"],
    "tete": ["Anchor_bouche", "Anchor_yeux_L", "Anchor_oreilles_L"],
    "bouche": ["Jaw"],
    "avant": ["Upper", "Lower", "Foot", "FootTip"],
    "arriere": ["Upper", "Lower", "Foot", "FootTip"],
    "queue": ["Seg1", "Seg2", "Seg3"],
}
CHAINS = {"avant": ["Upper", "Lower", "Foot", "FootTip"], "arriere": ["Upper", "Lower", "Foot", "FootTip"],
          "queue": ["Seg1", "Seg2", "Seg3"]}


def read_glb(path):
    with open(path, "rb") as f:
        data = f.read()
    magic, version, _ = struct.unpack_from("<III", data, 0)
    assert magic == 0x46546C67 and version == 2, "pas un glb v2"
    ln, typ = struct.unpack_from("<II", data, 12)
    assert typ == 0x4E4F534A
    return json.loads(data[20:20 + ln].decode("utf-8"))


def de_qui(path):
    """Animal d'un fichier : son nom peut contenir un « _ » (requin_marteau)."""
    nom = os.path.basename(path)
    return max((a for a in ANIMALS if nom.startswith(a + "_")), key=len, default=nom.split("_")[0])


def check(path, typ, report, budgets=BUDGET):
    errs = []
    g = read_glb(path)
    souple = typ in ("avant", "arriere") and de_qui(path) in TENTACULES or typ == "arriere" and de_qui(path) in GRAPPES
    file_ = typ == "queue" and de_qui(path) in QUEUES_SOUPLES
    nodes = g.get("nodes", [])
    names = [n.get("name", "") for n in nodes]
    parent = {}
    for i, n in enumerate(nodes):
        for c in n.get("children", []):
            parent[c] = i
    roots = g["scenes"][g.get("scene", 0)]["nodes"]
    for i, n in enumerate(nodes):
        nm = n.get("name", "")
        if "." in nm:
            errs.append("point dans le nom « %s »" % nm)
        if names.count(nm) > 1:
            errs.append("nom en double « %s »" % nm)
        if "matrix" in n:
            errs.append("matrice sur « %s »" % nm)
        if "mesh" in n and ("rotation" in n or "scale" in n):
            errs.append("rotation/échelle sur le mesh « %s »" % nm)
        if "mesh" not in n and not nm.startswith("Anchor_") and nm != "FootTip" and not nm.startswith(("Ferme", "Ouvert", "Couche", "Gouffre")) and not ((souple or typ == "cornes") and nm.startswith("Os")) and not (file_ and nm.startswith("Seg")) and not (typ == "cou" and nm.startswith("Vert")) and not nm.startswith({"queue": "Spire", "cornes": "Pend", "dos": "Nerf", "corps": "Sinue"}.get(typ, "!")):
            errs.append("nœud vide inattendu « %s »" % nm)
        if nm == "FootTip" and ("rotation" in n or "scale" in n):
            errs.append("rotation/échelle sur FootTip")
    nageoire = typ in ("avant", "arriere") and de_qui(path) in MARINS
    if nageoire and ("Foot" in names or "FootTip" in names):
        errs.append("une nageoire n'a pas de pied")
    for req in BRAS if souple else NAGEOIRE if nageoire else REQUIRED.get(typ, []):
        if req not in names:
            errs.append("nœud manquant « %s »" % req)
        elif req.startswith("Anchor_") and names.index(req) not in roots:
            errs.append("ancre « %s » pas au premier niveau" % req)
    if (souple or typ == "cornes") and not errs:
        for k in range(1, 9):
            n = 0
            while "Os%d_%d" % (k, n + 1) in names:
                n += 1
                if parent.get(names.index("Os%d_%d" % (k, n))) != names.index("Os%d_%d" % (k, n - 1)):
                    errs.append("chaîne rompue avant « Os%d_%d »" % (k, n))
            if ("Bras%d" % k in names) != (n >= 4):
                errs.append("Bras%d : maillage ou chaîne manquants" % k)
    for k in range(1, 9):     # volets mobiles : leurs deux directions, fermée et ouverte
        if "Volet%d" % k in names and any(n not in names or parent.get(names.index(n)) != names.index("Volet%d" % k) for n in ("Ferme%d" % k, "Ouvert%d" % k)):
            errs.append("Volet%d : « Ferme%d » ou « Ouvert%d » manquant" % (k, k, k))
    if typ in CHAINS and not souple and not errs:
        ch = NAGEOIRE if nageoire else ["Seg%d" % k for k in range(1, 1 + sum(n.startswith("Seg") for n in names))] if file_ else CHAINS[typ]
        if file_ and len(ch) < 6:
            errs.append("queue souple : au moins cinq tronçons et la pointe")
        if names.index(ch[0]) not in roots:
            errs.append("%s n'est pas racine" % ch[0])
        if "translation" in nodes[names.index(ch[0])]:
            errs.append("%s n'est pas à l'origine" % ch[0])
        for a, b in zip(ch, ch[1:]):
            if parent.get(names.index(b)) != names.index(a):
                errs.append("« %s » n'est pas enfant de « %s »" % (b, a))
        if typ != "queue" and not nageoire and de_qui(path) not in COUDES_ECARTES:
            xs = [nodes[names.index(k)].get("translation", [0, 0, 0])[0] for k in ch[1:]]
            if any(abs(x) > 1e-5 for x in xs) and not (typ == "avant" and de_qui(path) in PORTES):
                errs.append("articulations hors du plan YZ")
    if typ == "bouche" and "Jaw" in names and "translation" in nodes[names.index("Jaw")]:
        errs.append("Jaw n'est pas à l'origine")
    mats = [m.get("name") for m in g.get("materials", [])]
    for m in mats:
        if m not in ("Peau", "Dur", "Robe", "Poil", "Plume"):
            errs.append("matériau inattendu « %s »" % m)
    if not mats:
        errs.append("aucun matériau")
    if set(mats) <= {"Poil", "Plume"} and typ not in ("dos", "accessoires"):
        errs.append("des mèches sans chair dessous")
    if g.get("skins") or g.get("animations"):
        errs.append("skin ou animation présents")
    tris = 0
    lo = [1e9] * 3
    hi = [-1e9] * 3

    def world(i):
        t = [0.0, 0.0, 0.0]
        while i is not None:
            tr = nodes[i].get("translation", [0, 0, 0])
            t = [t[k] + tr[k] for k in range(3)]
            i = parent.get(i)
        return t

    for i, n in enumerate(nodes):
        if "mesh" not in n:
            continue
        off = world(i)
        for prim in g["meshes"][n["mesh"]]["primitives"]:
            att = prim["attributes"]
            if "COLOR_0" not in att:
                errs.append("COLOR_0 absent (%s)" % n.get("name"))
            if "material" not in prim:
                errs.append("primitive sans matériau (%s)" % n.get("name"))
            if prim.get("mode", 4) != 4:
                errs.append("primitive non triangulée")
            acc = g["accessors"][prim["indices"]] if "indices" in prim else g["accessors"][att["POSITION"]]
            tris += acc["count"] // 3
            pa = g["accessors"][att["POSITION"]]
            for k in range(3):
                lo[k] = min(lo[k], pa["min"][k] + off[k])
                hi[k] = max(hi[k], pa["max"][k] + off[k])
    budget = BUDGET_PIECE.get(os.path.basename(path)[:-4], budgets.get(typ, 400))
    if tris < 12 or tris > budget:
        errs.append("budget de triangles dépassé (%d > %d)" % (tris, budget))
    info = {"tris": tris, "bbox": (lo, hi), "nodes": {}}
    for i, n in enumerate(nodes):
        info["nodes"][n.get("name")] = dict(pos=world(i), rot=n.get("rotation"), scale=n.get("scale"))
    report[os.path.basename(path)[:-4]] = info
    return errs


def check_all(parts_dir, animals=ANIMALS, verbose=True):
    ok = True
    report = {}
    count = 0
    for a in animals:
        if a == "ornements":
            for name in sorted(f[:-4] for f in os.listdir(os.path.join(parts_dir, a)) if f.endswith(".glb")):
                count += 1
                errs = check(os.path.join(parts_dir, a, name + ".glb"), "oreilles" if name.startswith("corne") else "accessoires", report)
                if errs:
                    ok = False
                    print("[ERREUR] %s : %s" % (name, " ; ".join(errs)))
            continue
        total = 0
        for t in TYPES:
            pid = "%s_%s" % (a, t)
            path = os.path.join(parts_dir, a, pid + ".glb")
            if pid in EMPTY_PIECES:
                if os.path.exists(path):
                    print("[ERREUR] %s ne doit pas exister" % pid)
                    ok = False
                continue
            if t in MARINS.get(a, ()):
                if os.path.exists(path):
                    print("[ERREUR] %s ne doit pas exister" % pid)
                    ok = False
                continue
            if not os.path.exists(path) and (a in DEFINITIFS and t in FACULTATIVES or t in ("cornes", "plaque", "yeux2", "yeux3") or t in ABSENTES.get(a, ())):
                continue
            if not os.path.exists(path):
                print("[ERREUR] %s : fichier manquant" % pid)
                ok = False
                continue
            count += 1
            errs = check(path, t, report, BUDGET_DEFINITIF if a in DEFINITIFS else BUDGET)
            total += report[pid]["tris"] * (2 if t in PAIRES else 1)
            if errs:
                ok = False
                print("[ERREUR] %s : %s" % (pid, " ; ".join(errs)))
        if a in DEFINITIFS:
            print("%s entier : %d triangles (budget %d)" % (a, total, BUDGET_ANIMAL))
            if total > BUDGET_ANIMAL:
                ok = False
                print("[ERREUR] %s dépasse le budget de l'animal entier" % a)
    if verbose:
        f3 = lambda v: "(%.3f, %.3f, %.3f)" % tuple(v)
        for pid, info in report.items():
            lo, hi = info["bbox"]
            print("%-22s %3d tris  bbox %s .. %s" % (pid, info["tris"], f3(lo), f3(hi)))
            for nm, nd in info["nodes"].items():
                if nm.startswith("Anchor_") or nm in ("Lower", "Foot", "FootTip", "Seg2", "Seg3"):
                    extra = ""
                    if nd["rot"]:
                        extra += " rot(xyzw)=(%.3f, %.3f, %.3f, %.3f)" % tuple(nd["rot"])
                    if nd["scale"]:
                        extra += " scale=" + f3(nd["scale"])
                    print("      %-18s %s%s" % (nm, f3(nd["pos"]), extra))
    print("%d fichiers vérifiés : %s (coordonnées glTF : x gauche, y haut, z avant)" % (count, "OK" if ok else "ERREURS"))
    return ok


if __name__ == "__main__":
    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    sys.exit(0 if check_all(os.path.join(root, "game", "parts")) else 1)
