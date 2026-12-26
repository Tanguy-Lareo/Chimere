"""Crocodile : bas, large, cuirassé. Repère d'auteur : x gauche, y avant, z haut."""
import math
from chimlib import *

A = "crocodile"


def ecaille(base, h, ry=0.04, rx=0.02, lean=0.02, l=0.7):
    """Écaille osseuse carénée : pyramide aplatie, arête dans l'axe du corps."""
    b = Vector(base)
    return cone(b, b + Vector((0, -lean, h)), rx, ry, n=4, col_base=l, col_tip=l - 0.25)


def corps():
    g = tube([
        H(-0.76, 0.00, 0.15, 0.11, 0.12, sq=1.3, l=0.85),
        H(-0.62, 0.00, 0.23, 0.14, 0.16, sq=1.4),
        H(-0.36, 0.00, 0.29, 0.155, 0.19, sq=1.5),
        H(-0.02, 0.00, 0.315, 0.16, 0.20, sq=1.5),
        H(0.30, 0.00, 0.30, 0.155, 0.19, sq=1.5),
        H(0.58, 0.00, 0.245, 0.14, 0.16, sq=1.4),
        H(0.75, 0.00, 0.19, 0.115, 0.13, sq=1.3, l=0.85),
    ], n=10, cap0=0.05, cap1=0.05, belly=0.22)
    ep = ball((0.235, 0.48, -0.05), (0.10, 0.14, 0.11), n=6, lat=2, l=0.85)
    ha = ball((0.245, -0.48, -0.04), (0.11, 0.16, 0.12), n=6, lat=2, l=0.85)
    g.add(ep.both(), ha.both())
    # rang d'écailles carénées sur chaque flanc
    for i in range(7):
        y = lerp(-0.60, 0.60, i / 6)
        rx = 0.30 - 0.07 * abs(y) / 0.6 - 0.02
        g.add(cone((rx, y, 0.06), (rx + 0.045, y - 0.03, 0.085), 0.02, 0.05, n=4, col_base=0.75,
                   col_tip=0.5, side=(0, 0, 1)).both())
    return single(A + "_corps", "Corps", g, [
        ("Anchor_cou", (0, 0.69, 0.0)),
        ("Anchor_queue", (0, -0.70, 0.0)),
        ("Anchor_dos", (0, 0.0, 0.145), dict(scale=(1.2, 1.3, 1.0))),
        ("Anchor_avant_L", (0.235, 0.48, -0.06)),
        ("Anchor_arriere_L", (0.245, -0.48, -0.06)),
    ], noise=0.007)


def cou():
    g = tube([
        H(-0.08, 0.0, 0.20, 0.12, 0.14, sq=1.4),
        H(0.02, 0.0, 0.205, 0.12, 0.145, sq=1.4),
        H(0.13, 0.005, 0.18, 0.105, 0.125, sq=1.4),
        H(0.23, 0.01, 0.15, 0.085, 0.10, sq=1.3),
    ], n=8, cap0=0.03, cap1=0.03, belly=0.22)
    # plaques nucales
    for x in (0.045, 0.12):
        for y in (0.03, 0.12):
            g.add(ecaille((x, y, 0.105 - 0.03 * (x > 0.1)), 0.035, ry=0.04, rx=0.022).both())
    return single(A + "_cou", "Cou", g, [("Anchor_tete", (0, 0.19, 0.012))], noise=0.005)


# profil du museau : (y, demi-largeur, cz) — partagé par la tête et la mâchoire pour les dents
SNOUT = [(0.03, 0.125), (0.12, 0.155), (0.20, 0.13), (0.30, 0.088), (0.44, 0.072), (0.54, 0.082), (0.595, 0.05)]


def snout_rx(y):
    for (y0, r0), (y1, r1) in zip(SNOUT, SNOUT[1:]):
        if y0 <= y <= y1:
            return lerp(r0, r1, (y - y0) / (y1 - y0))
    return SNOUT[-1][1]


def dent(x, y, z, h, r=0.011, down=True, outward=0.006):
    tip = (x + outward, y + 0.004, z - h if down else z + h)
    return cone((x, y, z), tip, r, r * 0.8, n=4, mat=DUR, col_base=OS_SOMBRE, col_tip=OS)


def tete():
    g = tube([
        H(0.00, 0.005, 0.09, 0.05, 0.04, sq=1.3),
        H(0.03, 0.005, 0.125, 0.06, 0.04, sq=1.5),
        H(0.12, 0.005, 0.155, 0.065, 0.04, sq=1.6),
        H(0.20, 0.003, 0.13, 0.062, 0.036, sq=1.4),
        H(0.30, -0.004, 0.088, 0.036, 0.03, sq=1.3, l=0.85),
        H(0.44, -0.008, 0.072, 0.028, 0.027, sq=1.3, l=0.8),
        H(0.54, -0.008, 0.082, 0.034, 0.028, sq=1.2, l=0.75),
        H(0.595, -0.010, 0.05, 0.022, 0.02, l=0.7),
    ], n=8, cap0=0.03, cap1=0.012, belly=0.15)
    # table crânienne : plaque anguleuse derrière les yeux
    table = hull([(0.0, 0.0, 0.05), (0.10, 0.0, 0.075), (0.125, 0.07, 0.082), (0.11, 0.15, 0.075),
                  (0.0, 0.17, 0.07), (0.0, 0.02, 0.085), (0.07, 0.01, 0.09), (0.09, 0.12, 0.09),
                  (0.0, 0.14, 0.078)], col=0.8)
    # bourrelet orbitaire (porte l'œil) et arête qui file vers le museau
    orb = hull([(0.04, 0.15, 0.06), (0.105, 0.155, 0.06), (0.115, 0.22, 0.05), (0.05, 0.27, 0.035),
                (0.06, 0.19, 0.105), (0.09, 0.185, 0.10), (0.085, 0.235, 0.085), (0.05, 0.24, 0.075)], col=0.75)
    arete = hull([(0.03, 0.26, 0.03), (0.06, 0.26, 0.035), (0.045, 0.44, 0.02), (0.02, 0.44, 0.02),
                  (0.04, 0.3, 0.052)], col=0.8)
    # bosse des narines au bout du museau
    nar = hull([(-0.035, 0.52, 0.02), (0.035, 0.52, 0.02), (-0.03, 0.585, 0.012), (0.03, 0.585, 0.012),
                (-0.02, 0.545, 0.045), (0.02, 0.545, 0.045), (0, 0.575, 0.035)],
               col=lambda p: 0.4 if p.z > 0.04 else 0.7)
    g.add(table.both(), orb.both(), arete.both(), nar)
    # dents du haut : visibles gueule fermée, plus longues à l'avant et au milieu
    for y, h in ((0.14, 0.022), (0.19, 0.028), (0.235, 0.034), (0.275, 0.03), (0.315, 0.026), (0.355, 0.034),
                 (0.40, 0.042), (0.445, 0.032), (0.485, 0.03), (0.525, 0.04), (0.565, 0.034)):
        x = snout_rx(y) - 0.004
        g.add(dent(x, y, -0.018, h).both())
    g.add(dent(0.02, 0.598, -0.02, 0.03, outward=0.0).both())
    return single(A + "_tete", "Tete", g, [
        ("Anchor_bouche", (0, 0.04, -0.025)),
        ("Anchor_yeux_L", (0.088, 0.20, 0.082), dict(roll=40, yaw=12)),
        ("Anchor_oreilles_L", (0.118, 0.09, 0.07)),
    ], noise=0.002)


def bouche():
    # relatif à la charnière (0, 0.04, -0.025) de la tête
    g = tube([
        H(-0.02, -0.03, 0.10, 0.02, 0.04, sq=1.3),
        H(0.03, -0.032, 0.14, 0.022, 0.05, sq=1.4),
        H(0.09, -0.032, 0.152, 0.022, 0.052, sq=1.4),
        H(0.16, -0.03, 0.128, 0.02, 0.045, sq=1.3),
        H(0.26, -0.024, 0.086, 0.015, 0.034, sq=1.3, l=0.85),
        H(0.40, -0.024, 0.07, 0.014, 0.028, sq=1.3, l=0.8),
        H(0.50, -0.024, 0.078, 0.014, 0.028, sq=1.2, l=0.75),
        H(0.55, -0.024, 0.048, 0.012, 0.02, l=0.7),
    ], n=8, cap0=0.03, cap1=0.012, belly=0.3)
    # dents du bas : dressées, à l'extérieur de la lèvre supérieure, décalées par rapport à celles du haut
    for y, h in ((0.125, 0.022), (0.17, 0.026), (0.215, 0.03), (0.255, 0.026), (0.295, 0.028), (0.34, 0.04),
                 (0.38, 0.03), (0.425, 0.028), (0.465, 0.036), (0.505, 0.03)):
        x = snout_rx(y + 0.04) + 0.002
        g.add(dent(x, y, -0.018, h, down=False, outward=0.003).both())
    g.add(dent(0.022, 0.555, -0.02, 0.032, down=False, outward=0.0).both())
    return single(A + "_bouche", "Jaw", g, noise=0.002)


def yeux():
    r = 0.019
    g = eye(r, iris=srgb("#6b5a1c"), hood=1.3, lid_l=0.6, out=0.55)
    return single(A + "_yeux", "Oeil", g, noise=0.0)


def oreilles():
    # clapet auriculaire : simple repli anguleux derrière l'œil
    g = hull([(-0.02, -0.03, -0.015), (0.0, 0.035, -0.015), (-0.03, 0.03, -0.01), (0.022, -0.02, 0.0),
              (0.028, 0.02, 0.008), (0.005, 0.0, 0.03), (0.02, -0.03, 0.02), (-0.02, 0.0, 0.022)],
             col=lambda p: 0.55 if p.x > 0.015 else 0.8)
    return single(A + "_oreilles", "Oreille", g, noise=0.0)


def griffe(base, tip, r=0.014):
    return cone(base, tip, r, r, n=4, mat=DUR, col_base=GRIFFE, col_tip=GRIFFE_POINTE)


def patte(z0, n_doigts, spread, length, palme, y0=0.0):
    """Pied étalé : paume + doigts griffus en éventail ; palme = voile entre les doigts."""
    g = Geo()
    zs = z0 - 0.05
    g.add(hull([(-0.04, y0 - 0.045, z0 + 0.02), (0.04, y0 - 0.045, z0 + 0.02), (-0.05, y0 + 0.03, z0 + 0.005),
                (0.05, y0 + 0.03, z0 + 0.005), (-0.045, y0 - 0.05, zs), (0.045, y0 - 0.05, zs),
                (-0.06, y0 + 0.05, zs), (0.06, y0 + 0.05, zs), (0, y0 + 0.0, z0 + 0.04)], col=0.6))
    tips = []
    for i in range(n_doigts):
        a = math.radians(lerp(-spread, spread, i / (n_doigts - 1)))
        dx, dy = math.sin(a), math.cos(a)
        b = Vector((dx * 0.04, y0 + 0.03 + dy * 0.01, zs + 0.018))
        e = Vector((dx * length, y0 + 0.03 + dy * length, zs + 0.012))
        g.add(tube([R(b, 0.018, 0.016, 0.018, l=0.55), R(e, 0.014, 0.012, 0.012, l=0.5)], n=4, cap0=0.01, cap1=0.005,
                   belly=0, hint=(0, 0, 1)))
        g.add(griffe(e + Vector((0, 0, 0.004)), e + Vector((dx * 0.045, dy * 0.045, -0.014))))
        tips.append(e)
    if palme:
        pts = [(0, y0 + 0.02, zs + 0.012), (0, y0 + 0.02, zs + 0.002)]
        for e in tips:
            pts.append((e.x * 0.85, y0 + 0.03 + (e.y - y0 - 0.03) * 0.85, zs + 0.012))
            pts.append((e.x * 0.85, y0 + 0.03 + (e.y - y0 - 0.03) * 0.85, zs + 0.002))
        g.add(hull(pts, col=0.45))
    return g


def avant():
    knee, ankle, tip = (0, -0.05, -0.17), (0, 0.01, -0.30), (0, 0.04, -0.35)
    up = tube([
        V(0.01, 0.07, 0.06, 0.08, 0.08),
        V(0.0, 0.0, 0.085, 0.10, 0.10),
        V(-0.03, -0.10, 0.07, 0.075, 0.075),
        V(-0.05, -0.17, 0.058, 0.06, 0.062, l=0.8),
        V(-0.05, -0.20, 0.05, 0.05, 0.05, l=0.75),
    ], n=6, cap0=0.03, cap1=0.01, belly=0)
    lo = tube([
        V(-0.055, -0.15, 0.055, 0.058, 0.06, l=0.78),
        V(-0.03, -0.22, 0.055, 0.06, 0.05, l=0.72),
        V(0.005, -0.29, 0.044, 0.045, 0.042, l=0.65),
        V(0.01, -0.32, 0.04, 0.04, 0.04, l=0.6),
    ], n=6, cap0=0.01, cap1=0.01, belly=0)
    ft = patte(-0.30, 4, 48, 0.085, False, y0=0.01)
    return limb_piece(A + "_avant", up, lo, ft, knee, ankle, tip, noise=0.003)


def arriere():
    knee, ankle, tip = (0, 0.06, -0.17), (0, -0.02, -0.30), (0, 0.02, -0.35)
    up = tube([
        V(-0.01, 0.08, 0.07, 0.09, 0.10),
        V(0.0, 0.0, 0.10, 0.12, 0.13),
        V(0.035, -0.10, 0.085, 0.095, 0.10),
        V(0.06, -0.17, 0.066, 0.07, 0.07, l=0.8),
        V(0.06, -0.20, 0.055, 0.055, 0.055, l=0.75),
    ], n=6, cap0=0.03, cap1=0.01, belly=0)
    lo = tube([
        V(0.065, -0.15, 0.062, 0.062, 0.066, l=0.78),
        V(0.03, -0.22, 0.06, 0.055, 0.07, l=0.72),
        V(-0.015, -0.29, 0.048, 0.048, 0.048, l=0.65),
        V(-0.02, -0.32, 0.042, 0.042, 0.042, l=0.6),
    ], n=6, cap0=0.01, cap1=0.01, belly=0)
    ft = patte(-0.30, 4, 42, 0.12, True, y0=-0.02)
    return limb_piece(A + "_arriere", up, lo, ft, knee, ankle, tip, noise=0.003)


def queue():
    j2, j3 = (0, -0.45, -0.05), (0, -0.92, -0.13)
    s1 = tube([
        H(0.08, 0.0, 0.17, 0.12, 0.13, sq=1.3),
        H(-0.05, 0.0, 0.17, 0.125, 0.13, sq=1.3),
        H(-0.25, -0.02, 0.135, 0.115, 0.115, sq=1.2),
        H(-0.47, -0.05, 0.105, 0.105, 0.10),
    ], n=8, cap0=0.04, cap1=0.01, belly=0.2)
    s2 = tube([
        H(-0.43, -0.045, 0.108, 0.108, 0.10),
        H(-0.62, -0.075, 0.085, 0.10, 0.09),
        H(-0.80, -0.11, 0.06, 0.09, 0.08, l=0.85),
        H(-0.94, -0.135, 0.045, 0.08, 0.07, l=0.8),
    ], n=6, cap0=0.01, cap1=0.01, belly=0.2)
    s3 = tube([
        H(-0.90, -0.127, 0.048, 0.082, 0.072, l=0.8),
        H(-1.08, -0.16, 0.032, 0.065, 0.055, l=0.75),
        H(-1.25, -0.195, 0.02, 0.045, 0.04, l=0.7),
        H(-1.40, -0.225, 0.008, 0.02, 0.018, l=0.6),
    ], n=6, cap0=0.01, cap1=0.02, belly=0.2)
    # double crête qui fusionne en une seule lame
    for y in (0.0, -0.11, -0.22, -0.33):
        t = -y / 0.45
        g = ecaille((lerp(0.085, 0.05, t), y, lerp(0.10, 0.075, t) + y * 0.11), 0.055, ry=0.05, rx=0.018, lean=0.03)
        s1.add(g.both())
    for i, y in enumerate((-0.47, -0.58, -0.69, -0.80, -0.90)):
        x = max(0.0, 0.035 - 0.012 * i)
        z = lerp(0.055, -0.065, i / 4)
        g = ecaille((x, y, z), 0.065, ry=0.05, rx=0.014, lean=0.035)
        s2.add(g.both() if x > 0.004 else g)
    for i, y in enumerate((-0.99, -1.08, -1.17, -1.26, -1.34)):
        z = lerp(-0.075, -0.19, i / 4)
        s3.add(ecaille((0, y, z), lerp(0.065, 0.03, i / 4), ry=0.045, rx=0.011, lean=0.035))
    return tail_piece(A + "_queue", s1, s2, s3, j2, j3, noise=0.004)


def dos():
    """Cuirasse : rangées d'écailles osseuses (gabarit : y de -0.5 à 0.5, demi-largeur 0.25)."""
    def arch(x):
        return -0.035 * (x / 0.25) ** 2
    g = Geo()
    pts = []
    for y in (-0.5, -0.25, 0.0, 0.25, 0.5):
        k = 1.0 if abs(y) < 0.45 else 0.8
        for x in (-0.24, -0.12, 0.0, 0.12, 0.24):
            pts.append((x * k, y, arch(x) + 0.012))
            pts.append((x * k, y, arch(x) - 0.04))
    g.add(hull(pts, col=0.78))
    rows = (0.042, 0.125, 0.205)
    for j, x in enumerate(rows):
        for i in range(9):
            y = lerp(0.44, -0.44, i / 8) + (0.02 if j == 1 else 0.0)
            h = (0.05, 0.04, 0.03)[j] * (1.0 + 0.25 * ((i * 7 + j * 3) % 3 - 1) * 0.5)
            g.add(ecaille((x, y, arch(x) + 0.004), h, ry=0.048, rx=0.03, lean=0.025, l=0.72).both())
    return single(A + "_dos", "Dos", g, noise=0.003)


def pieces():
    return [corps(), cou(), tete(), bouche(), yeux(), oreilles(), avant(), arriere(), queue(), dos()]
