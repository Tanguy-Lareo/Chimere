#!/usr/bin/env python3
"""Planche de jugement d'un modèle : artwork et créature DU JEU côte à côte, même pose, même angle, même lumière.

    python3 tools/planche_modele.py loup --out=/dossier            # rend dans Godot puis compose /dossier/planche_loup.png
    python3 tools/planche_modele.py loup --out=/dossier --sans-rendu     # recompose seulement
    python3 tools/planche_modele.py loup --out=/dossier --blender        # vues Blender (atelier_rendu.py) : plus rapide, sans soudure ni marche

Rangée 1 : artwork | jeu, corps entier. Rangée 2 : artwork | jeu, tête. Rangée 3 : superpositions à 50 % (les
contours dédoublés montrent les écarts de silhouette), profil, face, dos. Écrit aussi la teinte moyenne des deux.
"""
import os
import subprocess
import sys
import warnings

from PIL import Image, ImageDraw

warnings.simplefilter("ignore")

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = {9: "09-definitif-aigle-gorille-varan-bouquetin.png", 10: "10-definitif-cerf-ours-rhinoceros-sanglier.png",
       11: "11-definitif-dragon-lion-loup-bison.png", 12: "12-definitif-volants.png", 13: "13-definitif-marins.png", 14: "14-marins-2.png", 15: "15-aliens.png", 16: "16-oiseaux-2.png", 18: "18-bestiaire-premiers-animaux.png"}
HG, HD, BG, BD = (3, 3, 833, 467), (839, 3, 1669, 467), (3, 473, 833, 938), (839, 473, 1669, 938)

# corps, tete : cadres dans l'artwork (px). pose : avance des pieds avG, avD, arG, arD (m), à lire sur l'image.
# flotte : marin en pleine eau, vues de contrôle élargies d'autant. nageoires : rotation (degrés) des pièces « avant ».
# vol : en plein vol, (phase, tangage, roulis) : battement figé à cette phase (radians ; 1,6 = ailes hautes, 2,6 = début de l'abattée). Seulement pour « trois » et « tete ».
# gueule : mâchoire ouverte (degrés).
# regard : tête tournée (degrés, + = vers la gauche de l'animal).
# trois, tete_cam : azimut (0 = de face, -90 = côté droit), élévation, y avant et z haut du point visé, hauteur cadrée (m).
# Sans caméra réglée, la vue est cadrée d'après la hauteur de la créature : à régler avant de juger la silhouette.
ANIMAUX = {
    "loup": dict(art=11, corps=(100, 473, 780, 930), tete=(490, 473, 670, 690), pose=(0.02, -0.01, 0.13, -0.12),
                 trois=(-52, 1.8, 0.095, 0.482, 1.15), tete_cam=None, regard=-8),
    "aigle": dict(art=9, corps=HG, tete=(430, 3, 630, 200), trois=(-50, 3, -0.03, 0.385, 0.98), tete_cam=(-50, 3, 0.205, 0.665, 0.43)),
    "gorille": dict(art=9, corps=(979, 3, 1519, 453), tete=(1300, 3, 1470, 170), pose=(0.10, -0.06, 0.13, -0.17), regard=-22,
                    trois=(-57, 3, 0.0, 0.645, 1.406), tete_cam=(-57, 3, 0.565, 1.070, 0.522)),
    "varan": dict(art=9, corps=BG, tete=(640, 570, 830, 710), pose=(0.20, 0.05, 0.05, -0.03),
                  trois=(-56, 9, 0.0, 0.342, 1.107), tete_cam=(-60, 9, 0.770, 0.540, 0.335)),
    "bouquetin": dict(art=9, corps=(1045, 475, 1485, 935), tete=(1310, 495, 1470, 685), pose=(0.03, 0.02, 0.12, -0.12), trois=(-50, 3, 0.105, 0.605, 1.548),
                      tete_cam=(-50, 3, 0.67, 0.968, 0.64), regard=-2),
    "cerf": dict(art=10, corps=(200, 3, 640, 463), tete=(440, 60, 620, 270), pose=(0.05, -0.01, 0.14, -0.18), trois=(-50, 3, 0.118, 0.924, 2.04), tete_cam=(-50, 3, 0.754, 1.213, 0.93), regard=-12),
    "ours": dict(art=10, corps=(960, 10, 1560, 460), tete=(1330, 40, 1540, 240), pose=(0.10, -0.10, 0.10, -0.10),
                 trois=(-50, 2, 0.14, 0.606, 1.436), tete_cam=(-50, 2, 0.87, 0.91, 0.638), regard=-9),
    "rhinoceros": dict(art=10, corps=BG, tete=(520, 500, 770, 800), pose=(-0.045, 0.015, 0.03, -0.05),
                       trois=(-60, 3.5, 0.17, 0.405, 1.094), tete_cam=(-60, 3.5, 0.757, 0.547, 0.706)),
    "sanglier": dict(art=10, corps=(1000, 480, 1560, 915), tete=(1270, 500, 1540, 790), pose=(0.10, -0.06, 0.12, -0.10),
                 trois=(-50, 2, 0.12, 0.482, 1.10), tete_cam=(-50, 2, 0.565, 0.613, 0.732), regard=-14),
    "dragon": dict(art=11, corps=HG, tete=(560, 3, 780, 163), pose=(0.22, 0.0, 0.11, 0.0),
                   trois=(-54, 3, -0.18, 0.515, 1.42), tete_cam=(-54, 3, 0.69, 0.975, 0.45)),
    "lion": dict(art=11, corps=(930, 3, 1555, 450), tete=(1230, 3, 1520, 320), pose=(0.06, -0.06, 0.17, -0.17),
                 trois=(-55, 2, -0.10, 0.645, 1.541), tete_cam=(-55, 2, 0.46, 0.87, 1.093), regard=-9),
    "crocodile": dict(art=18, corps=BD, tete=(1375, 560, 1669, 760), pose=(0.15, -0.15, 0.17, -0.16),
                      trois=(-56, 7, -0.285, 0.29, 1.348), tete_cam=(-56, 7, 0.525, 0.464, 0.58)),
    "bison": dict(art=11, corps=(990, 475, 1560, 916), tete=(1370, 500, 1550, 770), pose=(0.06, -0.06, 0.13, -0.15), trois=(-50, 3, 0.30, 0.756, 1.69), tete_cam=(-50, 3, 1.145, 0.985, 1.03), regard=-10),
    "chimpanze": dict(art=18, corps=(180, 3, 660, 453), tete=(440, 3, 620, 163), pose=(0.19, 0.02, 0.06, -0.15), regard=-18,
                      trois=(-48, 3, 0.077, 0.517, 1.156), tete_cam=(-48, 3, 0.457, 0.868, 0.411)),
    "poney": dict(art=18, corps=(130, 473, 700, 915), tete=(400, 473, 690, 690), pose=(-0.02, -0.02, 0.10, -0.08), trois=(-50, 1, 0.090, 0.714, 1.567), tete_cam=(-50, 1, 0.690, 1.110, 0.77), regard=-5),
    "dromadaire": dict(art=18, corps=(839, 3, 1669, 467), tete=(1369, 3, 1539, 153), pose=(0.20, -0.10, 0.24, -0.14), trois=(-65, 1, 0.395, 0.978, 2.32), tete_cam=(-65, 1, 1.500, 1.763, 0.75), regard=8),
    "blinde": dict(art=15, corps=(360, 130, 707, 360), tete=(585, 215, 707, 350), pose=(0, 0, 0.20, -0.30), trois=(-62, 11, 0.04, 0.31, 1.06), tete_cam=(-62, 11, 0.57, 0.36, 0.622)),
    "veilleur": dict(art=15, corps=(3, 478, 354, 818), tete=(120, 490, 354, 700), pose=(0, 0, 0.10, -0.10), trois=(-50, 10, -0.02, 0.62, 1.66), tete_cam=(-50, 10, 0.60, 0.80, 0.95)),
    "souffleur": dict(art=15, corps=(357, 465, 709, 825), tete=(395, 545, 500, 640), pose=(0, 0, 0.12, 0.10), trois=(48, 14, 0.0, 0.62, 1.50), tete_cam=(48, 10, 0.66, 0.80, 0.62)),
    "enlaceur": dict(art=15, corps=(712, 444, 1063, 885), tete=(870, 450, 1035, 520), pose=(0.04, -0.04, 0.06, -0.06), trois=(-58, 30, -0.55, 0.40, 2.75), tete_cam=(-68, 12, 0.60, 0.66, 0.42)),
    "cimier": dict(art=15, corps=(3, 30, 354, 420), tete=(185, 45, 350, 155), pose=(0.10, -0.06, 0.06, -0.05), trois=(-52, 6, 0.10, 0.92, 2.20), tete_cam=(-52, 6, 0.72, 1.56, 0.80)),
    "cisaille": dict(art=15, corps=(712, 30, 1063, 400), tete=(930, 120, 1050, 170), trois=(-50, 8, 0.0, 0.55, 1.75), tete_cam=(-60, 4, 0.36, 0.96, 0.50)),
    "avaleur": dict(art=15, corps=(1418, 30, 1770, 310), tete=(1435, 120, 1580, 240), trois=(52, 6, -0.05, 0.66, 2.05), tete_cam=(52, 6, 0.72, 0.66, 0.90), flotte=1.9),
    "linceul": dict(art=15, corps=(1418, 444, 1770, 885), tete=(1540, 530, 1650, 610), trois=(24, -14, 0.0, 0.76, 1.72), tete_cam=(30, -24, 0.02, 0.96, 0.50)),
    "corolle": dict(art=15, corps=(1066, 535, 1418, 810), tete=(1080, 610, 1230, 725), trois=(42, 20, 0.05, 0.42, 1.28), tete_cam=(42, 20, 0.72, 0.47, 0.55)),
    "coureur": dict(art=15, corps=(1068, 30, 1416, 410), tete=(1270, 42, 1410, 162), pose=(0, 0, 0.26, -0.36), trois=(-65, 6, 0.05, 0.67, 1.69), tete_cam=(-65, 6, 0.56, 1.19, 0.53)),
    "requin": dict(art=13, corps=(3, 3, 555, 467), tete=(400, 130, 555, 310), trois=(-55, 2, 0.055, 0.327, 1.60), tete_cam=(-55, 2, 0.80, 0.38, 0.612), flotte=1.9),
    "orque": dict(art=13, corps=(560, 3, 1114, 467), tete=(900, 150, 1114, 330), trois=(-55, 2, -0.075, 0.32, 1.72), tete_cam=(-55, 2, 0.60, 0.31, 0.667), flotte=1.75),
    "tortue": dict(art=13, corps=(1119, 3, 1669, 467), tete=(1490, 100, 1669, 230), trois=(-55, 2, 0.115, 0.185, 1.32), tete_cam=(-55, 2, 0.735, 0.365, 0.361), flotte=1.5),
    "poulpe": dict(art=13, corps=(560, 473, 1115, 937), tete=(700, 495, 930, 685), trois=(-48, 12, -0.060, 0.600, 1.50), tete_cam=(-48, 12, -0.10, 0.955, 0.60), flotte=2.3),
    "corbeau": dict(art=12, corps=(3, 3, 556, 467), tete=(370, 20, 550, 180), trois=(-50, 3, -0.055, 0.262, 0.80), tete_cam=(-50, 3, 0.215, 0.503, 0.276)),
    "faucon": dict(art=12, corps=(1116, 3, 1669, 467), tete=(1440, 195, 1580, 315), vol=(2.75, -2, -16), trois=(-46, -8, -0.01, 0.40, 0.90), tete_cam=(-46, -6, 0.315, 0.322, 0.23)),
    "casoar": dict(art=16, corps=(3, 473, 556, 938), tete=(320, 473, 440, 640), trois=(-74, 2, 0.075, 0.765, 1.64), tete_cam=(-74, 2, 0.495, 1.240, 0.56), pose=(0, 0, 0.20, -0.10)),
    "albatros": dict(art=16, corps=(1117, 473, 1669, 938), tete=(1407, 530, 1532, 610), trois=(-50, 2, -0.030, 0.400, 1.098), tete_cam=(-50, 2, 0.245, 0.722, 0.189)),
    "ara": dict(art=16, corps=(559, 473, 1113, 938), tete=(852, 551, 944, 625), vol=(2.35, -36, 12), regard=12, trois=(-46, -2, -0.26, 0.20, 1.385), tete_cam=(-46, -2, 0.035, 0.560, 0.22)),
    "flamant": dict(art=16, corps=(559, 3, 1113, 467), tete=(860, 5, 990, 125), trois=(-72, 2, 0.000, 0.584, 1.423), tete_cam=(-72, 2, 0.288, 1.106, 0.368), pose=(0, 0, 0.02, -0.16), plie=1),
    "pelican": dict(art=16, corps=(3, 3, 556, 467), tete=(240, 5, 500, 200), trois=(-66, 2, 0.055, 0.475, 1.168), tete_cam=(-66, 2, 0.315, 0.811, 0.491), plie=1),
    "serpentaire": dict(art=16, corps=(1117, 3, 1669, 467), tete=(1420, 5, 1580, 105), trois=(-72, 2, -0.085, 0.665, 1.40), tete_cam=(-72, 2, 0.225, 1.185, 0.300), pose=(0, 0, 0.12, -0.15), plie=1),
    "effraie": dict(art=12, corps=(562, 3, 1111, 467), tete=(840, 20, 1010, 170), trois=(-50, 3, -0.022, 0.278, 0.761), tete_cam=(-50, 3, 0.115, 0.503, 0.246), regard=-12),
    "vautour": dict(art=12, corps=(3, 473, 556, 938), tete=(300, 480, 490, 650), trois=(-50, 3, -0.066, 0.360, 1.012), tete_cam=(-50, 3, 0.185, 0.663, 0.37)),
    "requin": dict(art=13, corps=(3, 3, 555, 467), tete=(400, 130, 555, 310), trois=(-55, 2, 0.055, 0.327, 1.60), tete_cam=(-55, 2, 0.80, 0.38, 0.612), flotte=1.9),
    "roussette": dict(art=12, corps=(1116, 473, 1669, 938), tete=(1401, 577, 1536, 715), trois=(-55, 3, -0.036, 0.424, 1.064), tete_cam=(-55, 3, 0.176, 0.56, 0.312)),
    "hippocampe": dict(art=13, corps=(1270, 473, 1600, 937), tete=(1420, 480, 1590, 680), trois=(-68, 2, 0.083, 0.212, 1.299), tete_cam=(-68, 2, 0.253, 0.560, 0.560), flotte=1.3),
    "raie": dict(art=13, corps=(3, 473, 555, 937), tete=(330, 630, 540, 810), trois=(-50, 0, -0.155, 0.222, 1.198), tete_cam=(-50, 0, 0.385, 0.140, 0.465),
                 flotte=1.6, nageoires=(0, 0, 11.5)),
    "phoque": dict(art=14, corps=(3, 3, 555, 467), tete=(20, 55, 235, 235), trois=(50, 2, 0.10, 0.30, 1.46), tete_cam=(50, 2, 0.715, 0.615, 0.566), flotte=1.8),
    "narval": dict(art=14, corps=(560, 3, 1112, 467), tete=(860, 90, 980, 210), trois=(-50, 2, 0.42, 0.06, 2.55), tete_cam=(-50, 2, 0.96, 0.29, 0.62), flotte=1.8),
    "rascasse": dict(art=14, corps=(1117, 473, 1669, 937), tete=(1160, 625, 1360, 795), trois=(62, 1, 0.0, 0.23, 1.234), tete_cam=(62, 1, 0.38, 0.195, 0.452), flotte=1.6),
    "murene": dict(art=14, corps=(3, 473, 555, 937), tete=(15, 700, 310, 870), trois=(62, 25, 0.22, 0.29, 1.00), tete_cam=(60, 22, 0.50, 0.235, 0.38), flotte=3.8, gueule=24),
    "requin_marteau": dict(art=14, corps=(1117, 3, 1669, 467), tete=(1420, 175, 1665, 310), trois=(-50, 2, 0.120, 0.300, 2.00), tete_cam=(-50, 2, 0.98, 0.42, 0.78), flotte=1.9),
    "homard": dict(art=14, corps=(560, 473, 1113, 937), tete=(560, 560, 960, 895), trois=(42, 24, 0.12, 0.26, 1.42), tete_cam=(42, 24, 0.40, 0.28, 0.75)),
    "toucan": dict(art=12, corps=(560, 473, 1112, 938), tete=(767, 480, 1087, 680), trois=(-62, 3, 0.034, 0.269, 0.80), tete_cam=(-62, 3, 0.206, 0.486, 0.345), plie=1),
}
VUES = ["trois", "tete", "profil", "face", "dos"]


def rendre(nom, a, dos, blender):
    if blender:
        subprocess.run(["blender", "-t", "2", "-b", "--python", os.path.join(RACINE, "tools/blender/atelier_rendu.py"), "--",
                        nom, ",".join(VUES), "--out=" + dos], check=True, stdout=subprocess.DEVNULL)
        return
    cmd = ["xvfb-run", "-a", "-s", "-screen 0 1280x720x24", "timeout", "115", "godot", "--rendering-driver", "vulkan", "--resolution", "1280x720",
           "--fixed-fps", "30", "--path", os.path.join(RACINE, "game"), "res://scenes/Dev.tscn", "--", "--mode=modele", "--liste=" + nom,
           "--vues=" + ",".join(VUES), "--out=" + dos]
    for cle, opt in (("pose", "pose"), ("trois", "trois"), ("tete_cam", "tete")):
        if a.get(cle):
            cmd.append("--%s=%s" % (opt, ",".join(str(x) for x in a[cle])))
    if a.get("flotte"):
        cmd.append("--flotte=%s" % a["flotte"])
    if a.get("vol") is not None:
        cmd.append("--vol=%s" % ",".join(str(x) for x in a["vol"]))
    if a.get("plie"):
        cmd.append("--plie")
    if a.get("gueule"):
        cmd.append("--gueule=%s" % a["gueule"])
    if a.get("regard"):
        cmd.append("--regard=%s" % a["regard"])
    if a.get("nageoires"):
        cmd.append("--nageoires=%s" % ",".join(str(x) for x in a["nageoires"]))
    subprocess.run(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def au_format(im, w, h):
    """Rogne au centre pour avoir les proportions de l'artwork, sans changer l'échelle verticale."""
    l = im.height * w / h
    if l > im.width:
        fond = Image.new("RGB", (int(l), im.height), (92, 89, 87))
        fond.paste(im, ((int(l) - im.width) // 2, 0))
        im = fond
    x = (im.width - l) / 2
    return im.crop((int(x), 0, int(x + l), im.height)).resize((w, h), Image.LANCZOS)


def main():
    nom = sys.argv[1]
    opts = dict(o.lstrip("-").split("=", 1) if "=" in o else (o.lstrip("-"), "1") for o in sys.argv[2:])
    dos = os.path.abspath(opts.get("out", "."))
    os.makedirs(dos, exist_ok=True)
    a = ANIMAUX[nom]
    if "sans-rendu" not in opts:
        for v in VUES:
            f = os.path.join(dos, "%s_%s.png" % (nom, v))
            if os.path.exists(f):
                os.remove(f)           # un rendu raté ne doit pas passer pour un rendu neuf
        rendre(nom, a, dos, "blender" in opts)
    jeu = {v: Image.open(os.path.join(dos, "%s_%s.png" % (nom, v))).convert("RGB") for v in VUES}
    art = Image.open(os.path.join(RACINE, "docs/concept-art", ART[a["art"]])).convert("RGB")
    L = 1000
    rangs, mel = [], []
    for v, cadre, larg in (("trois", a["corps"], L), ("tete", a["tete"], 700)):
        r = art.crop(cadre)
        w, h = larg, int(larg * r.height / r.width)
        g, d = r.resize((w, h), Image.LANCZOS), au_format(jeu[v], w, h)
        rangs.append((g, d))
        mel.append(Image.blend(g, d, 0.5))
    H3 = 420
    bas = [m.resize((int(m.width * H3 / m.height), H3)) for m in mel]
    bas += [au_format(jeu[v], c, 100).resize((int(H3 * c / 100), H3)) for v, c in (("profil", 145), ("face", 80), ("dos", 100))]
    W = max(max(g.width + d.width for g, d in rangs), sum(b.width for b in bas))
    out = Image.new("RGB", (W, sum(g.height for g, _ in rangs) + H3), (40, 39, 38))
    y = 0
    for g, d in rangs:
        x = (W - 2 * g.width) // 2
        out.paste(g, (x, y)); out.paste(d, (x + g.width, y))
        y += g.height
    x = (W - sum(b.width for b in bas)) // 2
    for b in bas:
        out.paste(b, (x, y)); x += b.width
    f = os.path.join(dos, "planche_%s.png" % nom)
    ImageDraw.Draw(out).text((8, 8), "artwork | jeu", fill=(230, 225, 215))
    out.save(f)
    print(f)
    # teinte : mêmes endroits de l'image, de part et d'autre (grille ; seules les cases où les deux montrent l'animal comptent)
    g, d = rangs[0][0].resize((40, 27), Image.BOX), rangs[0][1].resize((40, 27), Image.BOX)
    fond = lambda c: max(c) - min(c) < 12
    paires = [(p, q) for p, q in zip(g.getdata(), d.getdata()) if not fond(p) and not fond(q)]
    if paires:
        moy = lambda k: [sum(x[k][i] for x in paires) / len(paires) for i in range(3)]
        print("teinte moyenne artwork %s | jeu %s" % tuple("(%.0f, %.0f, %.0f)" % tuple(moy(k)) for k in (0, 1)))


if __name__ == "__main__":
    main()
