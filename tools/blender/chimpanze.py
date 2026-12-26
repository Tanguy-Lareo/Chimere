"""Chimpanzé : massif des épaules, en appui sur les phalanges. Repère d'auteur : x gauche, y avant, z haut."""
import math
from chimlib import *

A = "chimpanze"
INCL = math.radians(37)                       # inclinaison du tronc
AXE = Vector((0, math.cos(INCL), math.sin(INCL)))      # des hanches vers les épaules
DORS = Vector((0, -math.sin(INCL), math.cos(INCL)))    # normale dorsale
FACE = 0.5                                    # peau nue et sombre (face, mains, pieds, oreilles)


def ax(t, d=0.0, x=0.0):
    """Point du tronc : t le long de l'axe, d vers le dos, x latéral."""
    return AXE * t + DORS * d + Vector((x, 0, 0))


def meche(base, tip, r=0.03, r2=None, l=0.7):
    return cone(base, tip, r, r if r2 is None else r2, n=3, col_base=l, col_tip=l - 0.3)


def corps():
    g = tube([
        R(ax(-0.37), 0.11, 0.10, 0.10, l=0.8),
        R(ax(-0.26), 0.17, 0.13, 0.13),
        R(ax(-0.06, -0.01), 0.165, 0.13, 0.155),
        R(ax(0.14), 0.20, 0.155, 0.15),
        R(ax(0.29, 0.01), 0.215, 0.16, 0.13),
        R(ax(0.37, 0.01), 0.15, 0.12, 0.10, l=0.85),
    ], n=8, cap0=0.04, cap1=0.03, belly=0.06)
    ep = ball(ax(0.27, 0.0, 0.205), (0.085, 0.12, 0.12), n=6, lat=2, l=0.85)
    ha = ball(ax(-0.26, 0.0, 0.115), (0.09, 0.12, 0.12), n=6, lat=2, l=0.85)
    g.add(ep.both(), ha.both())
    return single(A + "_corps", "Corps", g, [
        ("Anchor_cou", ax(0.35, 0.035)),
        ("Anchor_queue", ax(-0.36, 0.03)),
        ("Anchor_dos", ax(0.0, 0.125), dict(pitch=37, scale=(0.76, 0.62, 1.0))),
        ("Anchor_avant_L", ax(0.27, -0.02, 0.20)),
        ("Anchor_arriere_L", ax(-0.26, 0.0, 0.11)),
    ], noise=0.007)


def cou():
    g = tube([
        R((0, -0.05, -0.06), 0.10, 0.10, 0.10),
        R((0, 0.0, 0.0), 0.095, 0.095, 0.09),
        R((0, 0.045, 0.06), 0.08, 0.085, 0.075),
        R((0, 0.07, 0.10), 0.065, 0.07, 0.06),
    ], n=6, cap0=0.03, cap1=0.02, belly=0.0)
    return single(A + "_cou", "Cou", g, [("Anchor_tete", (0, 0.045, 0.075))], noise=0.004)


def tete():
    g = tube([
        H(0.00, 0.01, 0.05, 0.05, 0.045),
        H(0.035, 0.012, 0.075, 0.075, 0.06),
        H(0.10, 0.012, 0.09, 0.09, 0.078),
        H(0.165, 0.005, 0.086, 0.078, 0.085),
        H(0.205, 0.0, 0.076, 0.052, 0.085, l=FACE + 0.1),
        H(0.222, -0.005, 0.06, 0.04, 0.07, l=FACE),
    ], n=8, cap0=0.02, cap1=0.004, belly=0.0)
    # bourrelet sus-orbitaire continu : le trait le plus menaçant
    arc = hull([(0.092, 0.175, 0.03), (0.09, 0.185, 0.066), (0.07, 0.24, 0.036), (0.066, 0.238, 0.064),
                (0.0, 0.248, 0.04), (0.0, 0.244, 0.066), (0.0, 0.19, 0.075), (0.05, 0.19, 0.078),
                (0.0, 0.2, 0.03)], col=FACE)
    # museau prognathe (mâchoire supérieure)
    mus = tube([
        H(0.19, -0.05, 0.062, 0.035, 0.03, l=FACE),
        H(0.245, -0.052, 0.056, 0.032, 0.03, l=FACE - 0.05),
        H(0.275, -0.058, 0.04, 0.022, 0.024, l=FACE - 0.08),
    ], n=6, cap0=0.01, cap1=0.008, belly=0.0)
    # nez écrasé, narines sombres
    nez = hull([(-0.022, 0.225, 0.0), (0.022, 0.225, 0.0), (-0.026, 0.262, -0.03), (0.026, 0.262, -0.03),
                (0, 0.268, -0.012), (0, 0.24, 0.004)], col=lambda p: 0.25 if p.z < -0.02 else FACE)
    # pommettes
    pom = hull([(0.06, 0.2, -0.01), (0.088, 0.17, -0.02), (0.08, 0.20, -0.055), (0.05, 0.235, -0.03),
                (0.07, 0.215, -0.005)], col=FACE)
    g.add(arc.both(), mus, nez, pom.both())
    # canines supérieures qui dépassent à peine
    g.add(cone((0.034, 0.262, -0.07), (0.036, 0.266, -0.10), 0.008, n=3, mat=DUR, col_base=OS_SOMBRE,
               col_tip=OS).both())
    return single(A + "_tete", "Tete", g, [
        ("Anchor_bouche", (0, 0.12, -0.07)),
        ("Anchor_yeux_L", (0.036, 0.222, 0.012), dict(yaw=72)),
        ("Anchor_oreilles_L", (0.084, 0.11, 0.005)),
    ], noise=0.002)


def bouche():
    g = tube([
        H(0.00, -0.02, 0.06, 0.02, 0.03, l=FACE + 0.15),
        H(0.04, -0.024, 0.07, 0.022, 0.04, l=FACE + 0.1),
        H(0.09, -0.026, 0.06, 0.02, 0.04, l=FACE),
        H(0.135, -0.03, 0.05, 0.02, 0.038, l=FACE - 0.05),
        H(0.158, -0.034, 0.035, 0.014, 0.026, l=FACE - 0.08),
    ], n=6, cap0=0.02, cap1=0.006, belly=0.0)
    # incisives + canines inférieures
    for x in (-0.015, -0.005, 0.005, 0.015):
        g.add(hull([(x - 0.0045, 0.135, -0.02), (x + 0.0045, 0.135, -0.02), (x - 0.0045, 0.15, -0.02),
                    (x + 0.0045, 0.15, -0.02), (x, 0.146, -0.002)], mat=DUR, col=OS))
    g.add(cone((0.03, 0.135, -0.02), (0.031, 0.138, 0.012), 0.007, n=3, mat=DUR, col_base=OS_SOMBRE, col_tip=OS).both())
    return single(A + "_bouche", "Jaw", g, noise=0.0015)


def yeux():
    g = eye(0.014, iris=srgb("#3b230e"), hood=0.9, lid_l=FACE - 0.1, out=0.1)
    return single(A + "_yeux", "Oeil", g, noise=0.0)


def oreilles():
    # grand pavillon rond, décollé
    pts = []
    for k in range(7):
        a = math.radians(-100 + 200 * k / 6)
        pts.append((0.022 + 0.01 * math.cos(a), -0.012 + 0.012 * math.cos(a), 0.012 + 0.05 * math.sin(a) * 1.0))
        pts.append((0.045 + 0.022 * math.cos(a), -0.03 - 0.01 * math.cos(a), 0.012 + 0.058 * math.sin(a)))
    pts += [(-0.015, -0.01, -0.02), (-0.015, 0.015, 0.0), (-0.015, -0.01, 0.035), (0.0, 0.02, 0.01)]
    g = hull(pts, col=lambda p: FACE - 0.12 if p.y > -0.012 and p.x > 0.01 else FACE + 0.1)
    return single(A + "_oreilles", "Oreille", g, noise=0.0)


def avant():
    """Bras long ; la main repliée s'appuie sur les phalanges."""
    knee, ankle, tip = (0, -0.05, -0.40), (0, 0.0, -0.76), (0, 0.035, -0.84)
    up = tube([
        V(0.0, 0.07, 0.06, 0.07, 0.07),
        V(0.0, 0.0, 0.082, 0.09, 0.09),
        V(-0.01, -0.12, 0.068, 0.075, 0.075),
        V(-0.03, -0.27, 0.056, 0.06, 0.065),
        V(-0.05, -0.39, 0.048, 0.048, 0.055, l=0.82),
        V(-0.05, -0.43, 0.042, 0.042, 0.045, l=0.8),
    ], n=6, cap0=0.03, cap1=0.01, belly=0)
    lo = tube([
        V(-0.055, -0.36, 0.045, 0.045, 0.055, l=0.82),
        V(-0.04, -0.46, 0.058, 0.06, 0.065),
        V(-0.02, -0.60, 0.052, 0.052, 0.06),
        V(0.0, -0.73, 0.04, 0.04, 0.042, l=0.75),
        V(0.0, -0.775, 0.034, 0.034, 0.034, l=0.6),
    ], n=6, cap0=0.01, cap1=0.01, belly=0)
    # poils du coude et de l'avant-bras
    lo.add(meche((0, -0.07, -0.43), (0, -0.14, -0.50), 0.03), meche((0, -0.065, -0.55), (0, -0.11, -0.64), 0.028))
    ft = hull([(-0.036, -0.035, -0.74), (0.036, -0.035, -0.74), (-0.04, 0.03, -0.745), (0.04, 0.03, -0.745),
               (-0.048, 0.07, -0.80), (0.048, 0.07, -0.80), (-0.046, 0.06, -0.84), (0.046, 0.06, -0.84),
               (-0.04, 0.0, -0.84), (0.04, 0.0, -0.84), (-0.035, -0.03, -0.80), (0.035, -0.03, -0.80)],
              col=lambda p: FACE - 0.1 if p.z < -0.79 else FACE + 0.05)
    # pouce
    ft.add(hull([(-0.03, 0.0, -0.76), (-0.055, 0.01, -0.775), (-0.06, 0.035, -0.815), (-0.04, 0.04, -0.82),
                 (-0.035, 0.02, -0.78), (-0.05, 0.03, -0.84)], col=FACE - 0.05))
    return limb_piece(A + "_avant", up, lo, ft, knee, ankle, tip)


def arriere():
    """Jambe courte et arquée, pied préhensile au gros orteil écarté."""
    knee, ankle, tip = (0, 0.07, -0.26), (0, -0.01, -0.50), (0, 0.04, -0.55)
    up = tube([
        V(-0.01, 0.08, 0.065, 0.08, 0.09),
        V(0.0, 0.0, 0.09, 0.10, 0.11),
        V(0.03, -0.12, 0.078, 0.085, 0.09),
        V(0.065, -0.25, 0.056, 0.058, 0.06, l=0.82),
        V(0.07, -0.29, 0.048, 0.048, 0.05, l=0.8),
    ], n=6, cap0=0.03, cap1=0.01, belly=0)
    lo = tube([
        V(0.075, -0.23, 0.052, 0.05, 0.055, l=0.82),
        V(0.05, -0.32, 0.055, 0.05, 0.065),
        V(0.01, -0.43, 0.044, 0.044, 0.048, l=0.8),
        V(-0.01, -0.51, 0.036, 0.036, 0.038, l=0.65),
    ], n=6, cap0=0.01, cap1=0.01, belly=0)
    ft = hull([(-0.03, -0.06, -0.55), (0.03, -0.06, -0.55), (-0.03, -0.05, -0.495), (0.03, -0.05, -0.495),
               (-0.04, 0.03, -0.48), (0.04, 0.03, -0.48), (-0.035, 0.15, -0.55), (0.055, 0.14, -0.55),
               (-0.03, 0.145, -0.528), (0.05, 0.135, -0.528), (-0.045, 0.04, -0.55), (0.05, 0.04, -0.55)],
              col=lambda p: FACE - 0.1 if p.y > 0.1 or p.z < -0.54 else FACE + 0.05)
    # gros orteil opposable, vers l'intérieur
    ft.add(hull([(-0.03, 0.0, -0.515), (-0.03, 0.045, -0.515), (-0.095, 0.075, -0.535), (-0.085, 0.10, -0.535),
                 (-0.035, 0.0, -0.55), (-0.035, 0.05, -0.55), (-0.095, 0.08, -0.55), (-0.085, 0.10, -0.55)],
                col=FACE - 0.08))
    return limb_piece(A + "_arriere", up, lo, ft, knee, ankle, tip)


def dos():
    """Fourrure dorsale hérissée (gabarit : y de -0.5 à 0.5, demi-largeur 0.25)."""
    def arch(x):
        return -0.05 * (x / 0.25) ** 2
    g = Geo()
    pts = []
    for y in (-0.5, -0.2, 0.15, 0.5):
        k = 0.7 if abs(y) > 0.45 else 1.0
        for x in (-0.23, -0.1, 0.0, 0.1, 0.23):
            pts.append((x * k, y, arch(x) + 0.025))
            pts.append((x * k, y, arch(x) - 0.04))
    g.add(hull(pts, col=0.75))
    i = 0
    for row, y in enumerate((0.44, 0.33, 0.22, 0.11, 0.0, -0.11, -0.22, -0.33, -0.43)):
        xs = (0.0, 0.11, 0.2) if row % 2 == 0 else (0.055, 0.16)
        for x in xs:
            i += 1
            h = 0.09 + 0.05 * ((i * 5) % 4) / 3 - 0.03 * (x / 0.2)
            lean = 0.07 + 0.03 * ((i * 3) % 3)
            m = meche((x, y, arch(x)), (x * 1.25, y - lean, arch(x) + h), 0.04, 0.05, l=0.72)
            g.add(m if x == 0.0 else m.both())
    return single(A + "_dos", "Dos", g, noise=0.004)


def pieces():
    # pas de queue : pièce vide (fiche sans modèle)
    return [corps(), cou(), tete(), bouche(), yeux(), oreilles(), avant(), arriere(), dos()]
