"""Chimpanzé : dos large, épaules et bras énormes, en appui sur les phalanges.
Repère d'auteur : x gauche, y avant, z haut."""
import math
from chimlib import *

A = "chimpanze"
INCL = math.radians(37)                       # inclinaison du tronc
AXE = Vector((0, math.cos(INCL), math.sin(INCL)))      # des hanches vers les épaules
DORS = Vector((0, -math.sin(INCL), math.cos(INCL)))    # normale dorsale
FACE = 0.6                                    # peau nue (face, mains, pieds, oreilles)
TETE = 1.32                                   # grossissement de la tête et de la mâchoire


def ax(t, d=0.0, x=0.0):
    """Point du tronc : t le long de l'axe, d vers le dos, x latéral."""
    return AXE * t + DORS * d + Vector((x, 0, 0))


def corps():
    g = tube([
        R(ax(-0.39), 0.13, 0.12, 0.12, l=0.86),
        R(ax(-0.27), 0.205, 0.165, 0.165),
        R(ax(-0.06, -0.01), 0.205, 0.165, 0.20),
        R(ax(0.14), 0.245, 0.195, 0.20),
        R(ax(0.29, 0.01), 0.26, 0.205, 0.18),
        R(ax(0.39, 0.01), 0.18, 0.15, 0.13, l=0.88),
    ], n=8, cap0=0.05, cap1=0.04, belly=0.06)
    ep = ball(ax(0.27, 0.0, 0.215), (0.13, 0.17, 0.17), n=6, lat=2, l=0.9)
    ha = ball(ax(-0.26, 0.0, 0.125), (0.125, 0.16, 0.17), n=6, lat=2, l=0.9)
    g.add(ep.both(), ha.both())
    return single(A + "_corps", "Corps", g, [
        ("Anchor_cou", ax(0.35, 0.035)),
        ("Anchor_queue", ax(-0.36, 0.03)),
        ("Anchor_dos", ax(0.0, 0.125), dict(pitch=37, scale=(0.76, 0.62, 1.0))),
        ("Anchor_avant_L", ax(0.27, -0.02, 0.20)),
        ("Anchor_arriere_L", ax(-0.26, 0.0, 0.11)),
    ], noise=0.01)


def cou():
    g = tube([
        R((0, -0.08, -0.09), 0.16, 0.15, 0.15),
        R((0, -0.01, -0.01), 0.15, 0.14, 0.135),
        R((0, 0.045, 0.06), 0.13, 0.125, 0.11),
        R((0, 0.075, 0.11), 0.105, 0.105, 0.09),
    ], n=6, cap0=0.04, cap1=0.03, belly=0.0)
    return single(A + "_cou", "Cou", g, [("Anchor_tete", (0, 0.04, 0.085))], noise=0.006)


def tete():
    g = tube([
        H(0.00, 0.015, 0.055, 0.055, 0.05),
        H(0.035, 0.02, 0.08, 0.082, 0.07),
        H(0.10, 0.022, 0.094, 0.106, 0.085),
        H(0.16, 0.015, 0.092, 0.10, 0.09),
        H(0.20, 0.005, 0.082, 0.07, 0.088, l=FACE + 0.15),
        H(0.214, 0.0, 0.066, 0.045, 0.075, l=FACE),
    ], n=8, cap0=0.025, cap1=0.004, belly=0.0)
    # bourrelet sus-orbitaire continu : le trait le plus menaçant
    arc = hull([(0.096, 0.165, 0.03), (0.094, 0.175, 0.07), (0.075, 0.228, 0.038), (0.07, 0.226, 0.07),
                (0.0, 0.236, 0.042), (0.0, 0.232, 0.07), (0.0, 0.18, 0.1), (0.055, 0.18, 0.096),
                (0.0, 0.2, 0.03)], col=FACE + 0.05)
    # museau prognathe, large (mâchoire supérieure)
    mus = tube([
        H(0.165, -0.045, 0.072, 0.04, 0.04, l=FACE),
        H(0.235, -0.048, 0.068, 0.04, 0.036, l=FACE),
        H(0.268, -0.055, 0.05, 0.028, 0.028, l=FACE - 0.05),
    ], n=6, cap0=0.01, cap1=0.01, belly=0.0)
    # nez écrasé
    nez = hull([(-0.024, 0.212, 0.008), (0.024, 0.212, 0.008), (-0.03, 0.258, -0.026), (0.03, 0.258, -0.026),
                (0, 0.266, -0.008), (0, 0.235, 0.01)], col=lambda p: 0.4 if p.z < -0.02 else FACE)
    # pommettes
    pom = hull([(0.06, 0.195, -0.005), (0.094, 0.165, -0.02), (0.086, 0.195, -0.06), (0.055, 0.23, -0.03),
                (0.074, 0.212, 0.0)], col=FACE + 0.05)
    g.add(arc.both(), mus, nez, pom.both())
    # canines supérieures qui dépassent à peine
    g.add(cone((0.04, 0.25, -0.075), (0.042, 0.256, -0.108), 0.009, n=3, mat=DUR, col_base=OS_SOMBRE,
               col_tip=OS).both())
    return single(A + "_tete", "Tete", g, [
        ("Anchor_bouche", (0, 0.11, -0.075)),
        ("Anchor_yeux_L", (0.04, 0.214, 0.016), dict(yaw=72)),
        ("Anchor_oreilles_L", (0.09, 0.11, 0.012)),
    ], noise=0.002).scaled(TETE)


def bouche():
    g = tube([
        H(0.00, -0.02, 0.068, 0.025, 0.035, l=FACE + 0.15),
        H(0.05, -0.026, 0.082, 0.026, 0.055, l=FACE + 0.1),
        H(0.10, -0.03, 0.074, 0.024, 0.052, l=FACE),
        H(0.14, -0.034, 0.062, 0.022, 0.046, l=FACE),
        H(0.165, -0.037, 0.042, 0.016, 0.032, l=FACE - 0.05),
    ], n=6, cap0=0.02, cap1=0.006, belly=0.0)
    # incisives + canines inférieures
    for x in (-0.016, -0.0055, 0.0055, 0.016):
        g.add(hull([(x - 0.005, 0.14, -0.024), (x + 0.005, 0.14, -0.024), (x - 0.005, 0.157, -0.024),
                    (x + 0.005, 0.157, -0.024), (x, 0.152, -0.004)], mat=DUR, col=OS))
    g.add(cone((0.034, 0.138, -0.022), (0.035, 0.141, 0.012), 0.008, n=3, mat=DUR, col_base=OS_SOMBRE, col_tip=OS).both())
    return single(A + "_bouche", "Jaw", g, noise=0.0015).scaled(TETE)


def yeux():
    g = eye(0.016, iris=srgb("#3b230e"), hood=0.9, lid_l=FACE - 0.1, out=0.1)
    return single(A + "_yeux", "Oeil", g, noise=0.0)


def oreilles():
    # grand pavillon rond, décollé
    pts = []
    for k in range(7):
        a = math.radians(-100 + 200 * k / 6)
        pts.append((0.02 + 0.008 * math.cos(a), -0.008 + 0.006 * math.cos(a), 0.01 + 0.042 * math.sin(a)))
        pts.append((0.036 + 0.016 * math.cos(a), -0.022 - 0.004 * math.cos(a), 0.01 + 0.05 * math.sin(a)))
    pts += [(-0.03, -0.012, -0.02), (-0.03, 0.012, 0.0), (-0.03, -0.012, 0.03), (0.0, 0.012, 0.01)]
    g = hull(pts, col=lambda p: FACE - 0.1 if p.y > -0.014 and p.x > 0.012 else FACE + 0.1)
    return single(A + "_oreilles", "Oreille", g, noise=0.0)


def avant():
    """Bras énorme ; la main repliée s'appuie sur les phalanges."""
    knee, ankle, tip = (0, -0.05, -0.40), (0, 0.0, -0.76), (0, 0.035, -0.84)
    up = tube([
        V(0.0, 0.11, 0.085, 0.11, 0.11),
        V(0.0, 0.0, 0.13, 0.145, 0.145),
        V(-0.01, -0.13, 0.115, 0.125, 0.13),
        V(-0.03, -0.27, 0.095, 0.10, 0.11),
        V(-0.05, -0.38, 0.078, 0.078, 0.09, l=0.88),
        V(-0.05, -0.435, 0.068, 0.068, 0.074, l=0.86),
    ], n=6, cap0=0.04, cap1=0.01, belly=0)
    lo = tube([
        V(-0.055, -0.35, 0.074, 0.074, 0.088, l=0.88),
        V(-0.04, -0.47, 0.095, 0.095, 0.105),
        V(-0.02, -0.60, 0.085, 0.085, 0.092),
        V(0.0, -0.72, 0.064, 0.064, 0.066, l=0.86),
        V(0.0, -0.775, 0.054, 0.054, 0.054, l=0.8),
    ], n=6, cap0=0.01, cap1=0.01, belly=0)
    ft = hull([(-0.052, -0.045, -0.73), (0.052, -0.045, -0.73), (-0.058, 0.04, -0.735), (0.058, 0.04, -0.735),
               (-0.068, 0.09, -0.79), (0.068, 0.09, -0.79), (-0.066, 0.08, -0.84), (0.066, 0.08, -0.84),
               (-0.058, -0.01, -0.84), (0.058, -0.01, -0.84), (-0.05, -0.045, -0.80), (0.05, -0.045, -0.80)],
              col=lambda p: FACE - 0.05 if p.z < -0.79 else FACE + 0.1)
    # pouce
    ft.add(hull([(-0.045, 0.0, -0.75), (-0.078, 0.01, -0.77), (-0.085, 0.045, -0.815), (-0.055, 0.05, -0.82),
                 (-0.05, 0.02, -0.775), (-0.075, 0.04, -0.84)], col=FACE))
    return limb_piece(A + "_avant", up, lo, ft, knee, ankle, tip, noise=0.006)


def arriere():
    """Jambe courte et épaisse, pied préhensile au gros orteil écarté."""
    knee, ankle, tip = (0, 0.07, -0.26), (0, -0.01, -0.50), (0, 0.04, -0.55)
    up = tube([
        V(-0.01, 0.11, 0.085, 0.11, 0.12),
        V(0.0, 0.0, 0.125, 0.145, 0.155),
        V(0.03, -0.12, 0.11, 0.12, 0.125),
        V(0.065, -0.24, 0.08, 0.082, 0.085, l=0.88),
        V(0.07, -0.295, 0.068, 0.068, 0.07, l=0.86),
    ], n=6, cap0=0.04, cap1=0.01, belly=0)
    lo = tube([
        V(0.075, -0.22, 0.074, 0.072, 0.078, l=0.88),
        V(0.05, -0.32, 0.08, 0.074, 0.09),
        V(0.01, -0.43, 0.064, 0.064, 0.068, l=0.86),
        V(-0.01, -0.51, 0.052, 0.052, 0.054, l=0.8),
    ], n=6, cap0=0.01, cap1=0.01, belly=0)
    ft = hull([(-0.045, -0.08, -0.55), (0.045, -0.08, -0.55), (-0.045, -0.065, -0.48), (0.045, -0.065, -0.48),
               (-0.055, 0.04, -0.465), (0.055, 0.04, -0.465), (-0.05, 0.19, -0.55), (0.075, 0.175, -0.55),
               (-0.045, 0.18, -0.522), (0.068, 0.165, -0.522), (-0.06, 0.04, -0.55), (0.07, 0.04, -0.55)],
              col=lambda p: FACE - 0.05 if p.y > 0.12 or p.z < -0.54 else FACE + 0.1)
    # gros orteil opposable, vers l'intérieur
    ft.add(hull([(-0.04, -0.01, -0.505), (-0.04, 0.05, -0.505), (-0.125, 0.08, -0.528), (-0.11, 0.125, -0.528),
                 (-0.045, -0.01, -0.55), (-0.045, 0.06, -0.55), (-0.125, 0.085, -0.55), (-0.11, 0.125, -0.55)],
                col=FACE))
    return limb_piece(A + "_arriere", up, lo, ft, knee, ankle, tip, noise=0.006)


def dos():
    """Fourrure dorsale : cape épaisse facettée, plus haute aux épaules (gabarit : y -0.5..0.5, demi-largeur 0.25)."""
    g = tube([
        H(0.50, -0.04, 0.11, 0.07, 0.08, l=0.8),
        H(0.40, -0.03, 0.18, 0.13, 0.10, l=0.78),
        H(0.22, -0.03, 0.21, 0.125, 0.10, l=0.8),
        H(0.0, -0.03, 0.205, 0.095, 0.10, l=0.82),
        H(-0.25, -0.03, 0.18, 0.075, 0.10, l=0.84),
        H(-0.50, -0.04, 0.10, 0.04, 0.08, l=0.86),
    ], n=8, cap0=0.03, cap1=0.03, belly=0)
    return single(A + "_dos", "Dos", g, noise=0.016)


def pieces():
    # pas de queue : pièce vide (fiche sans modèle)
    return [corps(), cou(), tete(), bouche(), yeux(), oreilles(), avant(), arriere(), dos()]
