"""Poney : cheval trapu, massif, ombrageux. Repère d'auteur : x gauche, y avant, z haut."""
import math
from chimlib import *
from sculpt import Sculpt, oeil

A = "poney"
TETE = 1.22   # grossissement de la tête et de la mâchoire


def corps():
    s = Sculpt()
    s.ell((0, 0.02, -0.05), (0.30, 0.50, 0.275), k=0)                   # cage et ventre
    s.ell((0, 0.10, -0.15), (0.24, 0.34, 0.20), k=0.08)                 # ventre bas
    s.chain([((0, 0.50, 0.10), 0.165), ((0, 0.26, 0.105), 0.165), ((0, -0.02, 0.08), 0.16),
             ((0, -0.30, 0.11), 0.17)], k=0.10)                         # échine, garrot
    s.ell((0.10, 0.50, -0.08), (0.145, 0.15, 0.21), k=0.05)             # pectoral, sillon médian
    s.ell((0.180, 0.36, 0.02), (0.108, 0.15, 0.25), k=0.035, pitch=18)  # épaule
    s.ell((0.215, 0.22, -0.13), (0.095, 0.13, 0.15), k=0.035)           # triceps
    s.ell((0.135, -0.38, 0.09), (0.165, 0.23, 0.175), k=0.05, pitch=-12)  # croupe
    s.ell((0.175, -0.36, -0.06), (0.115, 0.19, 0.22), k=0.035)           # cuisse
    s.ell((0.105, -0.55, 0.0), (0.10, 0.09, 0.17), k=0.04)              # fesse
    return single(A + "_corps", "Corps", s.mesh(470, 0.018, ao=0.09), [
        ("Anchor_cou", (0, 0.50, 0.12)),
        ("Anchor_queue", (0, -0.55, 0.13)),
        ("Anchor_dos", (0, -0.02, 0.235), dict(scale=(1.16, 0.90, 1.0))),
        ("Anchor_avant_L", (0.17, 0.40, -0.05)),
        ("Anchor_arriere_L", (0.175, -0.38, -0.05)),
    ], noise=0.0)


def cou():
    s = Sculpt()
    s.chain([((0, -0.10, -0.08), 0.20), ((0, 0.04, 0.05), 0.19), ((0, 0.15, 0.21), 0.155),
             ((0, 0.235, 0.34), 0.135), ((0, 0.29, 0.42), 0.12)], k=0, sx=0.82)
    s.chain([((0, -0.16, 0.12), 0.10), ((0, 0.04, 0.27), 0.095), ((0, 0.19, 0.44), 0.075)], k=0.06, sx=0.7)  # chignon
    s.chain([((0.070, 0.0, -0.08), 0.080), ((0.080, 0.13, 0.10), 0.06), ((0.07, 0.27, 0.30), 0.055)], k=0.03)  # sterno
    s.ell((0.09, -0.08, 0.02), (0.085, 0.14, 0.15), k=0.04)
    g = s.mesh(210, 0.014, ao=0.07)
    # crinière : lames qui se chevauchent, surtout à gauche de l'encolure
    n = 8
    for i in range(n):
        t = i / (n - 1)
        y, z = lerp(-0.19, 0.155, t), lerp(0.165, 0.520, t)
        e = (1.0, 0.86, 1.10, 0.92)[i % 4] * lerp(0.85, 1.05, t)
        ax = (0, 0.62, 0.78)
        g.add(meche([(-0.022, y - 0.01, z), (0.062, y + 0.005, z + 0.008), (0.118, y + 0.030, z - 0.110 * e), (0.128, y + 0.050, z - 0.250 * e)],
                    0.056, 0.026, ax))
        g.add(meche([(0.022, y + 0.012, z + 0.004), (-0.058, y + 0.02, z + 0.004), (-0.108, y + 0.030, z - 0.085 * e), (-0.112, y + 0.045, z - 0.165 * e)],
                    0.052, 0.024, ax))
    return single(A + "_cou", "Cou", g, [("Anchor_tete", (0, 0.275, 0.405), dict(pitch=-38))], noise=0.0)


def tete():
    s = Sculpt()
    s.ell((0, 0.055, 0.004), (0.086, 0.105, 0.104), k=0)                 # nuque
    s.ell((0, 0.145, 0.022), (0.088, 0.125, 0.090), k=0.04)              # front
    s.chain([((0, 0.15, 0.040), 0.064), ((0, 0.28, 0.014), 0.055), ((0, 0.395, -0.012), 0.046)], k=0.03)  # chanfrein
    s.chain([((0, 0.13, -0.035), 0.058), ((0, 0.27, -0.034), 0.047), ((0, 0.39, -0.036), 0.043)], k=0.02, sx=1.12)  # mâchoire supérieure
    s.ell((0, 0.428, -0.030), (0.062, 0.056, 0.053), k=0.025)            # bout du nez
    s.ell((0.056, 0.100, -0.030), (0.048, 0.095, 0.070), k=0.02)         # haut de la ganache
    s.chain([((0.088, 0.140, 0.004), 0.016), ((0.071, 0.225, -0.014), 0.014), ((0.050, 0.31, -0.020), 0.009)], k=0.014)  # crête zygomatique
    s.chain([((0.052, 0.110, 0.080), 0.018), ((0.084, 0.150, 0.068), 0.019), ((0.078, 0.215, 0.046), 0.013)], k=0.016)  # arcade
    s.ell((0.041, 0.436, -0.014), (0.026, 0.036, 0.028), k=0.012)        # aile du naseau
    s.cut_ell((0.108, 0.176, 0.030), (0.022, 0.034, 0.024), k=0.014)     # orbite
    s.cut_ell((0.060, 0.458, -0.012), (0.022, 0.019, 0.013), k=0.007, pitch=38)  # naseau
    s.cut_chain([((0.085, 0.245, 0.024), 0.018), ((0.066, 0.36, 0.010), 0.011)], k=0.02)  # creux du chanfrein
    s.plane((0, 0.3, -0.066), (0, -0.06, -1), k=0.010)
    g = s.mesh(560, 0.0062, ao=0.03, zone=lambda p: NUE if p.y > 0.375 - 0.35 * max(0.0, p.z) else PEAU)
    # toupet : mèches qui tombent sur le front
    for x, l, w in ((0.030, 0.20, 0.030), (-0.028, 0.17, 0.030), (0.002, 0.245, 0.032)):
        g.add(meche([(x * 0.4, 0.000, 0.096), (x * 0.8, 0.065, 0.142), (x * 1.2, 0.065 + l * 0.55, 0.134 - l * 0.10),
                     (x * 1.5, 0.050 + l, 0.128 - l * 0.24)], w, 0.018, (1, 0, 0)))
    return single(A + "_tete", "Tete", g, [
        ("Anchor_bouche", (0, 0.07, -0.05)),
        ("Anchor_yeux_L", (0.086, 0.172, 0.030), dict(yaw=16, roll=4)),
        ("Anchor_oreilles_L", (0.056, 0.045, 0.092)),
    ], noise=0.0).scaled(TETE)


def bouche():
    # relatif à la charnière (0, 0.07, -0.05) de la tête
    s = Sculpt()
    s.ell((0, 0.030, -0.030), (0.070, 0.095, 0.095), k=0)                # ganaches rondes
    s.ell((0.058, 0.035, -0.035), (0.034, 0.080, 0.080), k=0.012)
    s.chain([((0, 0.09, -0.045), 0.050), ((0, 0.20, -0.034), 0.036), ((0, 0.31, -0.032), 0.030)], k=0.03, sx=1.35)
    s.ell((0, 0.340, -0.034), (0.046, 0.044, 0.030), k=0.02)             # menton
    s.cut_ell((0, 0.20, -0.11), (0.035, 0.12, 0.05), k=0.02)
    s.plane((0, 0.2, 0.0), (0, -0.05, 1), k=0.01)
    s.ell((0.040, 0.012, 0.0), (0.042, 0.070, 0.070), k=0.03)            # branche montante, noyée dans la joue
    g = s.mesh(230, 0.0066, ao=0.03, zone=lambda p: NUE if p.y > 0.27 else PEAU)
    # incisives : barre d'os jauni, visible bouche ouverte
    for i in range(-2, 3):
        x = i * 0.013
        g.add(hull([(x - 0.006, 0.343, -0.03), (x + 0.006, 0.343, -0.03), (x - 0.006, 0.373, -0.035),
                    (x + 0.006, 0.373, -0.035), (x - 0.005, 0.366, -0.006), (x + 0.005, 0.366, -0.006),
                    (x, 0.352, -0.008)], mat=DUR, col=lambda p: OS if p.z > -0.02 else OS_SOMBRE))
    return single(A + "_bouche", "Jaw", g, noise=0.0).scaled(TETE)


def yeux():
    g = oeil(0.0265, iris=srgb("#5a3a18"), out=0.22, colere=14)
    return single(A + "_yeux", "Oeil", g, noise=0.0)


def oreilles():
    """Cornet pointu, ouvert vers l'avant, légèrement couché."""
    s = Sculpt(sym=False)
    s.chain([((0.008, 0.0, -0.03), 0.030), ((0.016, -0.004, 0.05), 0.034), ((0.026, -0.016, 0.115), 0.019),
             ((0.026, -0.022, 0.160), 0.003)], k=0)
    s.cut_chain([((0.018, 0.036, 0.015), 0.012), ((0.022, 0.028, 0.065), 0.024), ((0.027, 0.006, 0.125), 0.010)], k=0.008)
    return single(A + "_oreilles", "Oreille", s.mesh(56, 0.0055, doux=0, l=0.8, ao=0.03), noise=0.0)


def sabot(y, z_top, z_bot):
    """Sabot : tronc de cône sombre, pince inclinée vers l'avant, bourrelet de couronne."""
    return tube([
        V(y - 0.012, z_top + 0.012, 0.062, 0.062, 0.060, col=CORNE_CLAIRE),
        V(y + 0.004, z_top - 0.012, 0.074, 0.078, 0.066, col=CORNE_CLAIRE),
        V(y + 0.018, z_bot, 0.090, 0.110, 0.078, col=CORNE),
    ], n=8, mat=DUR, cap0=0.0, cap1=0.0, phase=math.pi / 8)


def balzane(p):
    """Bas de jambe d'une autre teinte, comme sur la planche 01."""
    return NUE if p.z < -0.615 else PEAU


def pied_poney(y):
    """Paturon + fanon (toupet de poils en arrière du boulet) + sabot. y : axe de la cheville."""
    s = Sculpt(sym=False)
    s.chain([((0, y, -0.735), 0.051), ((0, y + 0.008, -0.775), 0.058)], k=0)
    s.chain([((0, y - 0.026, -0.725), 0.034), ((0, y - 0.058, -0.79), 0.024), ((0, y - 0.076, -0.835), 0.006)], k=0.03, sx=1.5)
    return s.mesh(80, 0.010, l=0.8, ao=0.03, mat=NUE).add(sabot(y + 0.004, -0.785, -0.85))


def avant():
    knee, ankle, tip = (0, -0.05, -0.40), (0, 0.0, -0.75), (0, 0.02, -0.85)
    s = Sculpt(sym=False)
    s.ell((0.0, 0.01, 0.045), (0.128, 0.165, 0.250), k=0, pitch=16)         # épaule
    s.ell((0.045, -0.085, -0.075), (0.090, 0.120, 0.145), k=0.03)          # triceps
    s.chain([((0.0, 0.0, -0.10), 0.115), ((0, -0.025, -0.24), 0.088), ((0, -0.048, -0.385), 0.062)], k=0.05)
    s.ell((0.028, 0.038, -0.195), (0.062, 0.062, 0.125), k=0.025, pitch=-10)  # extenseurs
    s.ell((-0.01, -0.095, -0.215), (0.060, 0.048, 0.110), k=0.025, pitch=12)
    up = s.mesh(150, 0.014, ao=0.06)
    s = Sculpt(sym=False)
    s.ell((0, -0.042, -0.405), (0.063, 0.066, 0.090), k=0)                 # genou
    s.ell((0, -0.098, -0.392), (0.036, 0.028, 0.040), k=0.03)
    s.chain([((0, -0.045, -0.45), 0.058), ((0, -0.024, -0.60), 0.049), ((0, -0.004, -0.71), 0.049)], k=0.05, sx=0.97)  # canon
    s.chain([((0, -0.085, -0.46), 0.024), ((0, -0.055, -0.69), 0.024)], k=0.02)  # tendons
    s.ell((0, -0.004, -0.732), (0.054, 0.055, 0.055), k=0.04)             # boulet
    lo = s.mesh(130, 0.011, l=0.86, ao=0.04, zone=balzane)
    return limb_piece(A + "_avant", up, lo, pied_poney(0.0), knee, ankle, tip, noise=0.0)


def arriere():
    knee, ankle, tip = (0, 0.07, -0.40), (0, -0.03, -0.75), (0, -0.01, -0.85)
    s = Sculpt(sym=False)
    s.ell((0.0, -0.03, 0.02), (0.140, 0.205, 0.215), k=0)                  # cuisse
    s.ell((0.025, 0.075, -0.13), (0.105, 0.115, 0.205), k=0.035, pitch=6)  # quadriceps
    s.ell((0.015, -0.12, -0.13), (0.095, 0.110, 0.200), k=0.03, pitch=16)  # ischio-jambiers
    s.chain([((0, 0.02, -0.20), 0.105), ((0, 0.065, -0.39), 0.072)], k=0.04)
    up = s.mesh(150, 0.014, ao=0.06)
    s = Sculpt(sym=False)
    s.ell((0, 0.066, -0.40), (0.074, 0.078, 0.085), k=0)                   # grasset
    s.chain([((0, 0.050, -0.42), 0.074), ((0, 0.0, -0.53), 0.056)], k=0.05)
    s.ell((0, -0.015, -0.445), (0.055, 0.060, 0.085), k=0.03, pitch=25)    # mollet
    s.chain([((0, -0.060, -0.500), 0.028), ((0, -0.030, -0.585), 0.045)], k=0.025)  # pointe du jarret
    s.ell((0, 0.0, -0.545), (0.057, 0.058, 0.055), k=0.02)
    s.chain([((0, -0.012, -0.57), 0.053), ((0, -0.030, -0.71), 0.050)], k=0.035)
    s.ell((0, -0.034, -0.732), (0.054, 0.055, 0.055), k=0.04)
    lo = s.mesh(150, 0.011, l=0.86, ao=0.04, zone=balzane)
    return limb_piece(A + "_arriere", up, lo, pied_poney(-0.03), knee, ankle, tip, noise=0.0)


def queue():
    """Masse de crins pleine : grosses mèches fondues, continues d'un segment à l'autre."""
    j2, j3 = (0, -0.13, -0.06), (0, -0.21, -0.38)
    # mèches : (décalage x, décalage y, échelle de longueur)
    M = [(0.0, -0.030, 1.0), (0.058, 0.0, 0.93), (0.030, 0.042, 0.86)]

    def brins(a, b, tris, bout=False):
        s = Sculpt()
        prof = [(0.0, -0.10, -0.03, 0.050), (0.6, -0.165, -0.12, 0.060), (1.0, -0.205, -0.27, 0.066),
                (1.0, -0.225, -0.42, 0.064), (0.9, -0.225, -0.57, 0.052), (0.6, -0.205, -0.70, 0.032), (0.25, -0.18, -0.79, 0.006)]
        for i, (dx, dy, e) in enumerate(M):
            pts = [((dx * w, y + dy * w, z * e), r) for w, y, z, r in prof[a:b]]
            s.chain(pts, k=0.018 if i else 0)
        return s, tris
    s = Sculpt()
    s.chain([((0, 0.07, 0.0), 0.095), ((0, -0.05, 0.005), 0.082), ((0, -0.125, -0.045), 0.076)], k=0)
    s.chain([((0.03, -0.09, 0.0), 0.05), ((0.045, -0.165, -0.10), 0.052)], k=0.02)
    s1 = s.mesh(100, 0.012, l=0.9, ao=0.04, mat=CRINS)
    s, t = brins(0, 4, 170)
    s2 = s.mesh(t, 0.012, l=0.9, ao=0.04, mat=CRINS)
    s, t = brins(3, 7, 150)
    s3 = s.mesh(t, 0.011, l=0.85, ao=0.04, mat=CRINS)
    return tail_piece(A + "_queue", s1, s2, s3, j2, j3, noise=0.0)


def dos():
    """Crinière dorsale : lames couchées vers l'arrière (gabarit : y de -0.5 à 0.5, demi-largeur 0.25)."""
    g = Geo()
    n = 8
    for i in range(n):
        y = lerp(0.47, -0.34, i / (n - 1))
        h = (0.050, 0.062, 0.054, 0.066)[i % 4]
        g.add(meche([(0, y + 0.02, -0.035), (0, y - 0.02, h * 0.75), (0, y - 0.10, h), (0, y - 0.235, h * 0.35)], 0.050, 0.030, (1, 0, 0)))
        g.add(meche([(0.012, y, -0.02), (0.052, y - 0.03, 0.028), (0.088, y - 0.10, 0.006), (0.098, y - 0.185, -0.035)],
                    0.048, 0.022, (0.55, 0.75, -0.3)).both())
    return single(A + "_dos", "Dos", g, noise=0.0)


def pieces():
    return [corps(), cou(), tete(), bouche(), yeux(), oreilles(), avant(), arriere(), queue(), dos()]
