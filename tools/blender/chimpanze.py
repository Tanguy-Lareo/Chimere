"""Chimpanzé : dos large, épaules et bras énormes, en appui sur les phalanges.
Repère d'auteur : x gauche, y avant, z haut."""
import math
from chimlib import *
from sculpt import Sculpt, oeil

A = "chimpanze"
INCL = math.radians(37)                       # inclinaison du tronc
AXE = Vector((0, math.cos(INCL), math.sin(INCL)))      # des hanches vers les épaules
DORS = Vector((0, -math.sin(INCL), math.cos(INCL)))    # normale dorsale
TETE = 1.32                                   # grossissement de la tête et de la mâchoire


def ax(t, d=0.0, x=0.0):
    """Point du tronc : t le long de l'axe, d vers le dos, x latéral."""
    return AXE * t + DORS * d + Vector((x, 0, 0))


def corps():
    P = 37   # les ellipsoïdes suivent l'inclinaison du tronc
    s = Sculpt()
    s.ell(ax(0.14, -0.01), (0.235, 0.27, 0.195), k=0, pitch=P)            # cage thoracique
    s.ell(ax(-0.10, -0.045), (0.200, 0.24, 0.180), k=0.07, pitch=P)       # ventre
    s.ell(ax(-0.29, 0.0), (0.185, 0.14, 0.150), k=0.06, pitch=P)          # bassin
    s.ell(ax(0.27, 0.10, 0.10), (0.150, 0.15, 0.110), k=0.05, pitch=P)    # trapèzes
    s.ell(ax(0.10, 0.095, 0.11), (0.125, 0.24, 0.105), k=0.035, pitch=P)  # grands dorsaux, sillon de l'échine
    s.ell(ax(-0.17, 0.085, 0.055), (0.070, 0.17, 0.085), k=0.03, pitch=P)  # lombaires
    s.ell(ax(0.27, 0.0, 0.205), (0.112, 0.135, 0.145), k=0.03, pitch=P)   # épaule
    s.ell(ax(0.24, -0.135, 0.095), (0.115, 0.13, 0.075), k=0.025, pitch=P)  # pectoral
    s.ell(ax(-0.29, 0.015, 0.098), (0.108, 0.140, 0.148), k=0.025, pitch=P)  # fesse
    s.ell(ax(-0.38, 0.055, 0.070), (0.075, 0.075, 0.085), k=0.02, pitch=P)
    return single(A + "_corps", "Corps", s.mesh(500, 0.015, ao=0.07), [
        ("Anchor_cou", ax(0.35, 0.035)),
        ("Anchor_queue", ax(-0.36, 0.03)),
        ("Anchor_dos", ax(0.0, 0.125), dict(pitch=37, scale=(0.76, 0.62, 1.0))),
        ("Anchor_avant_L", ax(0.27, -0.02, 0.20)),
        ("Anchor_arriere_L", ax(-0.26, 0.0, 0.11)),
    ], noise=0.0)


def cou():
    s = Sculpt()
    s.chain([((0, -0.08, -0.07), 0.165), ((0, 0.0, 0.01), 0.150), ((0, 0.065, 0.095), 0.118)], k=0)
    s.chain([((0.115, -0.10, -0.045), 0.085), ((0.055, 0.01, 0.105), 0.070)], k=0.03)   # trapèzes
    return single(A + "_cou", "Cou", s.mesh(170, 0.013, ao=0.06), [("Anchor_tete", (0, 0.04, 0.085))], noise=0.0)


def tete():
    s = Sculpt()
    s.ell((0, 0.062, 0.044), (0.097, 0.110, 0.098), k=0)                  # crâne
    s.ell((0, 0.020, -0.010), (0.080, 0.070, 0.080), k=0.04)              # nuque
    s.ell((0.054, 0.100, -0.035), (0.040, 0.070, 0.062), k=0.025)         # masséter
    s.ell((0, 0.150, -0.002), (0.074, 0.060, 0.074), k=0.02)              # plan de la face
    s.chain([((0.0, 0.196, 0.047), 0.0170), ((0.042, 0.198, 0.050), 0.0200), ((0.080, 0.164, 0.038), 0.0140)], k=0.020)  # arcade
    s.ell((0.052, 0.172, -0.024), (0.028, 0.036, 0.028), k=0.016)         # pommette
    s.ell((0, 0.205, -0.052), (0.066, 0.068, 0.046), k=0.022)             # museau
    s.ell((0, 0.252, -0.066), (0.053, 0.027, 0.028), k=0.014)             # longue lèvre supérieure
    s.chain([((0, 0.200, 0.018), 0.011), ((0, 0.232, -0.012), 0.015)], k=0.014)          # arête du nez
    s.ell((0.015, 0.242, -0.018), (0.015, 0.015, 0.012), k=0.008)         # ailes du nez
    s.cut_ell((0.041, 0.226, 0.012), (0.026, 0.034, 0.0190), k=0.012)     # orbite
    s.cut_ell((0.014, 0.258, -0.021), (0.0080, 0.011, 0.0070), k=0.004)   # narines
    s.plane((0, 0.2, -0.086), (0, -0.05, -1), k=0.008)

    def visage(p):
        """Masque de peau nue : cœur ouvert au-dessus des arcades."""
        return NUE if p.y > 0.135 and p.z < 0.062 and abs(p.x) < 0.083 else PEAU
    g = s.mesh(620, 0.0054, ao=0.028, zone=visage)
    # poils des joues : lames qui encadrent le visage
    for y, z, h in ((0.112, -0.012, 0.080), (0.100, -0.045, 0.085)):
        g.add(meche([(0.066, y + 0.012, z + 0.02), (0.094, y, z), (0.100, y - 0.022, z - h * 0.55), (0.088, y - 0.045, z - h)],
                    0.030, 0.014, (0, 1, 0.2), mat=PEAU, l=0.85).both())
    # canines supérieures
    g.add(cone((0.036, 0.250, -0.078), (0.039, 0.256, -0.108), 0.0090, n=4, mat=DUR, col_base=OS_SOMBRE,
               col_tip=OS).both())
    return single(A + "_tete", "Tete", g, [
        ("Anchor_bouche", (0, 0.11, -0.075)),
        ("Anchor_yeux_L", (0.040, 0.186, 0.012), dict(yaw=68)),
        ("Anchor_oreilles_L", (0.093, 0.070, 0.026)),
    ], noise=0.0).scaled(TETE)


def bouche():
    # relatif à la charnière (0, 0.11, -0.075) de la tête
    s = Sculpt()
    s.ell((0, 0.030, -0.020), (0.068, 0.070, 0.050), k=0)
    s.ell((0.046, 0.008, -0.004), (0.036, 0.052, 0.050), k=0.02)
    s.ell((0, 0.105, -0.026), (0.060, 0.062, 0.036), k=0.03)              # menton fuyant, lourd
    s.ell((0, 0.146, -0.016), (0.046, 0.024, 0.021), k=0.012)             # lèvre inférieure
    s.cut_ell((0, 0.045, -0.085), (0.035, 0.07, 0.030), k=0.02)
    s.plane((0, 0.1, 0.0), (0, -0.03, 1), k=0.008)
    s.ell((0.040, 0.004, 0.006), (0.034, 0.050, 0.046), k=0.03)           # branche montante noyée dans la joue
    g = s.mesh(220, 0.006, ao=0.028, zone=lambda p: NUE if p.y > 0.035 else PEAU)
    # incisives + canines inférieures
    for x in (-0.018, -0.006, 0.006, 0.018):
        g.add(hull([(x - 0.0055, 0.140, -0.020), (x + 0.0055, 0.140, -0.020), (x - 0.0055, 0.156, -0.020),
                    (x + 0.0055, 0.156, -0.020), (x - 0.005, 0.154, 0.002), (x + 0.005, 0.154, 0.002), (x, 0.146, 0.002)],
                   mat=DUR, col=OS))
    g.add(cone((0.032, 0.146, -0.014), (0.034, 0.152, 0.022), 0.008, n=4, mat=DUR, col_base=OS_SOMBRE, col_tip=OS).both())
    return single(A + "_bouche", "Jaw", g, noise=0.0).scaled(TETE)


def yeux():
    g = oeil(0.0195, iris=srgb("#6a3c14"), out=0.12, colere=10, hood=0.9, mat=NUE)
    return single(A + "_yeux", "Oeil", g, noise=0.0)


def oreilles():
    """Grand pavillon rond et décollé, creusé, comme sur l'image 07."""
    s = Sculpt(sym=False)
    s.ell((0.036, -0.016, 0.014), (0.018, 0.053, 0.068), k=0, yaw=-38, roll=-6)
    s.ell((-0.002, 0.004, 0.004), (0.034, 0.022, 0.034), k=0.012)
    s.cut_ell((0.057, -0.003, 0.018), (0.015, 0.036, 0.049), k=0.007, yaw=-38, roll=-6)
    s.cut_ell((0.042, 0.010, 0.000), (0.013, 0.016, 0.018), k=0.006, yaw=-38)
    g = s.mesh(150, 0.0048, doux=0, ao=0.025, mat=NUE)
    return single(A + "_oreilles", "Oreille", g, noise=0.0)


def main_poing(z_sol):
    """Main en appui sur les phalanges : dos de la main, quatre doigts repliés, pouce rentré."""
    s = Sculpt(sym=False)
    s.chain([((0, 0.0, -0.735), 0.058), ((0, 0.030, -0.772), 0.054)], k=0, sx=1.12)
    for i in range(4):
        x = 0.054 - i * 0.036
        d = (0.0, 0.010, 0.006, -0.006)[3 - i]
        s.chain([((x * 0.8, 0.030, -0.765), 0.028), ((x, 0.082 + d, -0.777), 0.0235), ((x, 0.106 + d, z_sol + 0.020), 0.0205),
                 ((x * 0.95, 0.045 + d, z_sol + 0.016), 0.018)], k=0.009)
    s.chain([((-0.050, 0.0, -0.755), 0.026), ((-0.080, 0.032, -0.788), 0.021), ((-0.070, 0.070, -0.815), 0.016)], k=0.012)
    s.plane((0, 0, z_sol), (0, 0, -1), k=0.004)
    return s.mesh(230, 0.0068, doux=0.6, ao=0.022, mat=NUE)


def avant():
    """Bras énorme : deltoïde, biceps, triceps, avant-bras en massue ; appui sur les phalanges."""
    knee, ankle, tip = (0, -0.05, -0.40), (0, 0.0, -0.76), (0, 0.035, -0.84)
    s = Sculpt(sym=False)
    s.ell((0.025, 0.0, -0.005), (0.128, 0.145, 0.165), k=0)                # deltoïde
    s.chain([((0.015, 0.0, -0.08), 0.110), ((0, -0.046, -0.385), 0.078)], k=0.05)
    s.ell((0.004, 0.040, -0.215), (0.074, 0.070, 0.125), k=0.022, pitch=-8)  # biceps
    s.ell((0.012, -0.090, -0.215), (0.082, 0.072, 0.150), k=0.022, pitch=6)  # triceps
    up = s.mesh(140, 0.0135, ao=0.06)
    s = Sculpt(sym=False)
    s.ell((0, -0.052, -0.400), (0.082, 0.084, 0.085), k=0)                 # coude
    s.ell((0.020, -0.022, -0.490), (0.090, 0.090, 0.140), k=0.03, pitch=-6)  # brachio-radial
    s.ell((-0.020, -0.062, -0.510), (0.075, 0.074, 0.140), k=0.022, pitch=8)
    s.chain([((0, -0.035, -0.54), 0.085), ((0, 0.0, -0.735), 0.058)], k=0.05)
    lo = s.mesh(130, 0.0125, ao=0.05)
    return limb_piece(A + "_avant", up, lo, main_poing(-0.84), knee, ankle, tip, noise=0.0)


def pied_singe(z_sol):
    """Pied préhensile : talon, voûte, quatre orteils longs, gros orteil écarté vers l'intérieur."""
    s = Sculpt(sym=False)
    s.chain([((0, -0.012, -0.480), 0.058), ((0, -0.040, z_sol + 0.042), 0.052)], k=0)   # talon
    s.chain([((0.0, 0.0, -0.498), 0.052), ((0.012, 0.095, z_sol + 0.034), 0.042)], k=0.03, sx=1.45)
    for i in range(4):
        x = 0.066 - i * 0.030
        ln = (0.185, 0.200, 0.210, 0.205)[i]
        s.chain([((x * 0.8, 0.095, z_sol + 0.034), 0.026), ((x, ln - 0.045, z_sol + 0.034), 0.0195), ((x + 0.004, ln, z_sol + 0.014), 0.015)], k=0.008)
    s.chain([((-0.030, 0.030, z_sol + 0.036), 0.034), ((-0.080, 0.085, z_sol + 0.030), 0.025), ((-0.098, 0.130, z_sol + 0.017), 0.019)], k=0.014)
    s.plane((0, 0, z_sol), (0, 0, -1), k=0.004)
    return s.mesh(240, 0.0072, doux=0.6, ao=0.025, mat=NUE)


def arriere():
    """Jambe courte et épaisse, genou fléchi, mollet haut."""
    knee, ankle, tip = (0, 0.07, -0.26), (0, -0.01, -0.50), (0, 0.04, -0.55)
    s = Sculpt(sym=False)
    s.ell((0.010, -0.015, 0.0), (0.120, 0.145, 0.150), k=0)
    s.chain([((0.005, 0.015, -0.06), 0.122), ((0, 0.062, -0.245), 0.082)], k=0.05)
    s.ell((0.020, 0.065, -0.115), (0.090, 0.085, 0.130), k=0.025, pitch=12)
    s.ell((0.008, -0.070, -0.110), (0.085, 0.080, 0.125), k=0.025, pitch=30)
    up = s.mesh(130, 0.0135, ao=0.06)
    s = Sculpt(sym=False)
    s.ell((0, 0.068, -0.265), (0.080, 0.080, 0.080), k=0)
    s.chain([((0, 0.055, -0.285), 0.078), ((0, 0.0, -0.485), 0.056)], k=0.03)
    s.ell((0.008, -0.010, -0.345), (0.070, 0.068, 0.100), k=0.025, pitch=16)
    lo = s.mesh(110, 0.012, ao=0.05)
    return limb_piece(A + "_arriere", up, lo, pied_singe(-0.55), knee, ankle, tip, noise=0.0)


def dos():
    """Fourrure dorsale : cape lisse hérissée de lames couchées, haute aux épaules (gabarit : y -0.5..0.5, demi-largeur 0.25)."""
    s = Sculpt()
    s.ell((0, 0.06, -0.05), (0.225, 0.50, 0.150), k=0)
    s.ell((0.07, 0.26, 0.0), (0.150, 0.20, 0.120), k=0.06)
    g = s.mesh(130, 0.0155, l=0.85, ao=0.06)
    for j, y in enumerate((0.40, 0.24, 0.08, -0.08, -0.24)):
        for x in ((0.0, 0.115) if j % 2 == 0 else (0.060, 0.165)):
            c = s.surface((x * 0.6, y, -0.04), (x * 1.2, 0, 1)) if x else s.surface((0, y, -0.04), (0, 0, 1))
            h = 0.018
            q = meche([c + Vector((0, 0.05, -0.030)), c + Vector((x * 0.10, -0.03, h * 0.6)), c + Vector((x * 0.25, -0.12, h * 0.6 - 0.008 * j)),
                       c + Vector((x * 0.30, -0.225, -0.010 - 0.014 * j))], 0.062, 0.026, (1, 0, -x * 2.2), mat=PEAU, l=0.9)
            g.add(q.both() if x else q)
    return single(A + "_dos", "Dos", g, noise=0.0)


def pieces():
    # pas de queue : pièce vide (fiche sans modèle)
    return [corps(), cou(), tete(), bouche(), yeux(), oreilles(), avant(), arriere(), dos()]
