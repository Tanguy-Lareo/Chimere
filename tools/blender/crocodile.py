"""Crocodile : bas, large, cuirassé. Repère d'auteur : x gauche, y avant, z haut."""
import math
from chimlib import *
from sculpt import Sculpt, oeil

A = "crocodile"
TETE = 1.22   # grossissement de la tête et de la mâchoire


def corps():
    s = Sculpt()
    s.ell((0, 0.02, -0.085), (0.358, 0.72, 0.168), k=0)                     # ventre bas et large
    s.ell((0, 0.02, 0.0), (0.32, 0.78, 0.175), k=0.08)
    s.chain([((0, 0.66, 0.0), 0.115), ((0, 0.4, 0.01), 0.135), ((0, -0.4, 0.01), 0.135), ((0, -0.68, 0.0), 0.115)],
            k=0.08, sx=1.7)                                               # échine plate
    s.ell((0.230, 0.47, -0.02), (0.120, 0.20, 0.155), k=0.035)            # épaule
    s.ell((0.240, -0.48, -0.015), (0.125, 0.23, 0.165), k=0.035)           # hanche
    s.chain([((0.07, 0.62, 0.115), 0.030), ((0.075, 0.0, 0.150), 0.032), ((0.07, -0.62, 0.115), 0.030)], k=0.03)  # carènes
    return single(A + "_corps", "Corps", s.mesh(460, 0.022, ao=0.09, zone=lambda p: NUE if p.z < -0.105 else PEAU), [
        ("Anchor_cou", (0, 0.69, 0.0)),
        ("Anchor_queue", (0, -0.70, 0.0)),
        ("Anchor_dos", (0, 0.0, 0.145), dict(scale=(1.2, 1.3, 1.0))),
        ("Anchor_avant_L", (0.235, 0.48, -0.06)),
        ("Anchor_arriere_L", (0.245, -0.48, -0.06)),
    ], noise=0.0)


def cou():
    s = Sculpt()
    s.ell((0, -0.05, -0.015), (0.212, 0.20, 0.146), k=0)
    s.chain([((0, 0.0, 0.0), 0.130), ((0, 0.22, 0.008), 0.105)], k=0.06, sx=1.62)
    s.ell((0.135, 0.10, -0.03), (0.085, 0.13, 0.095), k=0.03)             # muscles de la mâchoire
    s.ell((0, 0.10, -0.075), (0.14, 0.16, 0.075), k=0.04)                 # gorge
    for x, y in ((0.06, 0.02), (0.06, 0.13), (0.15, 0.03)):               # plaques nucales
        z = 0.128 - 0.045 * (x > 0.1) - 0.12 * max(0, y - 0.05)
        s.chain([((x, y + 0.045, z), 0.018), ((x, y - 0.04, z + 0.022), 0.020)], k=0.02, sx=1.7)
    return single(A + "_cou", "Cou", s.mesh(260, 0.014, ao=0.06, zone=lambda p: NUE if p.z < -0.080 + 0.22 * max(0.0, p.y) else PEAU), [("Anchor_tete", (0, 0.19, 0.012))], noise=0.0)


# profil du museau vu de dessus : (y, demi-largeur) — partagé par la tête et la mâchoire
SNOUT = [(0.02, 0.140), (0.10, 0.165), (0.19, 0.138), (0.29, 0.092), (0.38, 0.080), (0.44, 0.072), (0.53, 0.088), (0.60, 0.060)]


def snout_rx(y):
    for (y0, r0), (y1, r1) in zip(SNOUT, SNOUT[1:]):
        if y0 <= y <= y1:
            return lerp(r0, r1, (y - y0) / (y1 - y0))
    return SNOUT[-1][1]


def levre(y):
    """Ligne de gueule ondulée (hauteur dans le repère de la tête)."""
    pts = [(0.0, 0.004), (0.10, -0.004), (0.19, -0.030), (0.27, -0.022), (0.35, -0.036), (0.44, -0.022), (0.53, -0.036), (0.62, -0.026)]
    for (y0, a), (y1, b) in zip(pts, pts[1:]):
        if y0 <= y <= y1:
            return lerp(a, b, (y - y0) / (y1 - y0))
    return pts[-1][1]


def dent(x, y, z, h, r=0.012, down=True, outward=0.006):
    tip = (x + outward, y + 0.004, z - h if down else z + h)
    return cone((x, y, z), tip, r, r * 0.9, n=4, mat=DUR, col_base=OS_SOMBRE, col_tip=OS)


def tete():
    s = Sculpt()
    s.ell((0, 0.08, 0.018), (0.150, 0.120, 0.080), k=0)                   # arrière-crâne
    s.box((0, 0.095, 0.062), (0.115, 0.095, 0.030), rnd=0.018, k=0.03, pitch=-3)  # table crânienne
    s.ell((0.105, 0.075, 0.0), (0.062, 0.110, 0.062), k=0.025)            # muscle masticateur
    s.chain([((0, 0.18, 0.018), 0.058), ((0, 0.29, 0.008), 0.050), ((0, 0.42, 0.0), 0.041), ((0, 0.535, 0.0), 0.045)],
            k=0.05, sx=1.85)                                              # museau large et plat
    for y, dx, r in ((0.355, 0.0, 0.026), (0.535, 0.0, 0.030)):           # renflements festonnés
        s.ell((snout_rx(y) - 0.026, y, -0.010), (0.028, 0.050, r), k=0.02)
    s.chain([((0.072, 0.17, 0.072), 0.027), ((0.076, 0.215, 0.066), 0.024), ((0.050, 0.30, 0.036), 0.014),
             ((0.034, 0.41, 0.026), 0.009)], k=0.018)                     # bourrelet orbitaire + arête
    s.ell((0.024, 0.548, 0.034), (0.026, 0.034, 0.024), k=0.018)          # narines saillantes
    s.cut_ell((0.112, 0.205, 0.068), (0.022, 0.026, 0.017), k=0.010, roll=25)  # orbite
    s.cut_ell((0.028, 0.560, 0.062), (0.010, 0.016, 0.014), k=0.006)
    s.cut_ell((0, 0.27, 0.082), (0.040, 0.13, 0.020), k=0.03)             # creux entre les arêtes
    s.cut_ell((0.150, 0.150, 0.045), (0.030, 0.050, 0.014), k=0.015)      # creux temporal
    s.plane((0, 0.3, -0.030), (0, 0, -1), k=0.008)
    g = s.mesh(560, 0.0064, ao=0.03)
    # feston de la lèvre supérieure : la ligne de gueule ondule
    g = g.mapped(lambda p: (p.x, p.y, p.z + (levre(p.y) + 0.030) * max(0.0, min(1.0, (0.035 - p.z) / 0.06))))
    # dents irrégulières : longues au renflement et au bout, courtes entre
    for y, h in ((0.215, 0.028), (0.262, 0.024), (0.315, 0.036), (0.358, 0.054), (0.402, 0.030),
                 (0.470, 0.030), (0.512, 0.046), (0.556, 0.052)):
        g.add(dent(snout_rx(y) - 0.012, y, levre(y) + 0.008, h, r=0.0085 + h * 0.10).both())
    g.add(dent(0.026, 0.562, -0.022, 0.034, r=0.011, outward=0.0).both())
    return single(A + "_tete", "Tete", g, [
        ("Anchor_bouche", (0, 0.04, -0.025)),
        ("Anchor_yeux_L", (0.092, 0.204, 0.070), dict(roll=22, yaw=14)),
        ("Anchor_oreilles_L", (0.118, 0.085, 0.078)),
    ], noise=0.0).scaled(TETE)


def bouche():
    # relatif à la charnière (0, 0.04, -0.025) de la tête
    s = Sculpt()
    s.ell((0.0, 0.03, -0.020), (0.135, 0.095, 0.055), k=0)
    s.ell((0.105, 0.04, -0.020), (0.052, 0.10, 0.050), k=0.025)
    s.chain([((0, 0.10, -0.026), 0.050), ((0, 0.25, -0.024), 0.040), ((0, 0.38, -0.022), 0.034), ((0, 0.49, -0.022), 0.036)],
            k=0.04, sx=2.15)
    s.cut_ell((0, 0.20, -0.085), (0.07, 0.17, 0.035), k=0.03)             # entre les branches
    s.plane((0, 0.2, 0.006), (0, 0, 1), k=0.008)
    g = s.mesh(280, 0.0075, ao=0.03, mat=NUE)
    g = g.mapped(lambda p: (p.x, p.y, p.z + (levre(p.y + 0.04) + 0.030) * max(0.0, min(1.0, (p.z + 0.05) / 0.05))))
    for y, h in ((0.250, 0.030), (0.300, 0.030), (0.350, 0.026), (0.398, 0.036), (0.440, 0.034), (0.490, 0.036)):
        x = snout_rx(y + 0.04) - 0.001
        g.add(dent(x, y, levre(y + 0.04) + 0.018, h, r=0.0085 + h * 0.09, down=False, outward=0.004).both())
    return single(A + "_bouche", "Jaw", g, noise=0.0).scaled(TETE)


def yeux():
    g = oeil(0.025, iris=srgb("#7d6414"), fente=0.28, out=0.42, colere=12, hood=1.15)
    return single(A + "_yeux", "Oeil", g, noise=0.0)


def oreilles():
    """Clapet auriculaire : court repli anguleux couché derrière l'œil."""
    s = Sculpt(sym=False)
    s.chain([((-0.005, 0.030, -0.006), 0.014), ((0.004, -0.010, 0.000), 0.018), ((0.008, -0.058, 0.004), 0.006)], k=0, sx=1.3)
    s.cut_ell((0.030, -0.002, -0.004), (0.014, 0.030, 0.008), k=0.006)
    return single(A + "_oreilles", "Oreille", s.mesh(40, 0.0045, doux=0, l=0.8, ao=0.02), noise=0.0)


def griffe(base, tip, r=0.014):
    return cone(base, tip, r, r, n=4, mat=DUR, col_base=GRIFFE, col_tip=GRIFFE_POINTE)


def patte(c, z_sol, n_doigts, spread, length, palme, devie):
    """Pied large et plat : paume épaisse, doigts en éventail griffus, palmure entre les doigts.
    c : centre de la paume ; devie : orientation générale vers l'extérieur (degrés)."""
    cx, cy = c
    s = Sculpt(sym=False)
    s.ell((cx, cy + 0.010, z_sol + 0.030), (0.074, 0.080, 0.046), k=0)
    griffes = Geo()
    ends = []
    for i in range(n_doigts):
        a = math.radians(devie + lerp(-spread, spread, i / (n_doigts - 1)))
        dx, dy = math.sin(a), math.cos(a)
        ln = length * (1.0 - 0.14 * abs(i - (n_doigts - 1) / 2.0))
        b = (cx + dx * 0.030, cy + dy * 0.030, z_sol + 0.042)
        m = (cx + dx * (0.05 + ln * 0.5), cy + dy * (0.05 + ln * 0.5), z_sol + 0.036)
        e = Vector((cx + dx * (0.05 + ln), cy + dy * (0.05 + ln), z_sol + 0.018))
        s.chain([(b, 0.030), (m, 0.024), (e, 0.018)], k=0.016)
        griffes.add(griffe(e + Vector((dx * 0.004, dy * 0.004, 0.006)), e + Vector((dx * 0.062, dy * 0.062, -0.016)), r=0.0165))
        ends.append(e)
    if palme:
        for e0, e1 in zip(ends, ends[1:]):
            mid = (e0 + e1) / 2
            k = 0.80
            s.ell((lerp(cx, mid.x, k * 0.62), lerp(cy, mid.y, k * 0.62), z_sol + 0.014),
                  (0.052, 0.062, 0.012), k=0.014)
    s.plane((0, 0, z_sol), (0, 0, -1), k=0.004)
    return s.mesh(150, 0.0085, doux=0.6, l=0.75, ao=0.03).add(griffes)


def avant():
    """Bras trapu qui part vers l'extérieur (les articulations restent à x = 0)."""
    knee, ankle, tip = (0, -0.05, -0.17), (0, 0.01, -0.30), (0, 0.04, -0.35)
    s = Sculpt(sym=False)
    s.ell((0.010, 0.01, 0.0), (0.135, 0.165, 0.125), k=0)
    s.chain([((0.03, 0.0, -0.01), 0.115), ((0.125, -0.050, -0.135), 0.082)], k=0.04)
    s.ell((0.105, 0.035, -0.045), (0.075, 0.075, 0.085), k=0.025, roll=-35)
    up = s.mesh(140, 0.013, ao=0.05)
    s = Sculpt(sym=False)
    s.ell((0.128, -0.055, -0.155), (0.082, 0.088, 0.072), k=0)            # coude
    s.chain([((0.130, -0.050, -0.165), 0.076), ((0.145, 0.0, -0.265), 0.065), ((0.148, 0.012, -0.305), 0.060)], k=0.03)
    lo = s.mesh(100, 0.012, l=0.86, ao=0.04)
    ft = patte((0.150, 0.015), -0.35, 4, 50, 0.100, False, 16)
    return limb_piece(A + "_avant", up, lo, ft, knee, ankle, tip, noise=0.0)


def arriere():
    knee, ankle, tip = (0, 0.06, -0.17), (0, -0.02, -0.30), (0, 0.02, -0.35)
    s = Sculpt(sym=False)
    s.ell((0.005, -0.01, 0.0), (0.145, 0.195, 0.135), k=0)
    s.chain([((0.03, 0.0, -0.01), 0.130), ((0.130, 0.060, -0.130), 0.090)], k=0.04)
    s.ell((0.100, -0.060, -0.060), (0.080, 0.095, 0.085), k=0.025, roll=-35)
    up = s.mesh(140, 0.013, ao=0.05)
    s = Sculpt(sym=False)
    s.ell((0.135, 0.062, -0.150), (0.088, 0.092, 0.075), k=0)             # genou
    s.chain([((0.137, 0.050, -0.165), 0.080), ((0.150, -0.010, -0.265), 0.068), ((0.152, -0.022, -0.305), 0.062)], k=0.03)
    s.ell((0.142, -0.020, -0.215), (0.060, 0.062, 0.065), k=0.02)
    lo = s.mesh(110, 0.012, l=0.86, ao=0.04)
    ft = patte((0.155, -0.015), -0.35, 4, 40, 0.140, True, 20)
    return limb_piece(A + "_arriere", up, lo, ft, knee, ankle, tip, noise=0.0)


def plaque(base, h, ry, rx, lean=0.03, l=0.8):
    """Plaque de crête : lame triangulaire large couchée vers l'arrière, pas une épine."""
    b = Vector(base)
    return hull([b + Vector((rx, ry, 0)), b + Vector((-rx, ry, 0)), b + Vector((rx, -ry, 0)), b + Vector((-rx, -ry, 0)),
                 b + Vector((rx * 0.25, -ry * 0.15 - lean, h)), b + Vector((-rx * 0.25, -ry * 0.75 - lean, h * 0.92))],
                col=lambda p: l if p.z < b.z + h * 0.5 else l - 0.1)


def queue():
    """Queue puissante, comprimée latéralement : crête double sur la base, puis simple et haute."""
    j2, j3 = (0, -0.45, -0.05), (0, -0.92, -0.13)
    axe = [(0.10, 0.0, 0.165, 1.35), (-0.10, 0.0, 0.158, 1.25), (-0.30, -0.025, 0.142, 1.02), (-0.47, -0.05, 0.128, 0.86),
           (-0.65, -0.080, 0.112, 0.74), (-0.82, -0.112, 0.096, 0.66), (-0.95, -0.135, 0.083, 0.60), (-1.10, -0.163, 0.066, 0.55),
           (-1.26, -0.196, 0.044, 0.52), (-1.42, -0.23, 0.012, 0.6)]

    def troncon(i0, i1, tris):
        s = Sculpt()
        for (y0, z0, r0, k0), (y1, z1, r1, k1) in zip(axe[i0:i1], axe[i0 + 1:i1]):
            s.chain([((0, y0, z0), r0), ((0, y1, z1), r1)], k=0.03, sx=(k0 + k1) / 2)
        return s.mesh(tris, 0.014, ao=0.06, zone=lambda p: NUE if p.z < fond(p.y) else PEAU)

    def haut(y):
        for (y0, z0, r0, _), (y1, z1, r1, _) in zip(axe, axe[1:]):
            if y1 <= y <= y0:
                t = (y - y0) / (y1 - y0)
                return lerp(z0 + r0, z1 + r1, t)
    def fond(y):
        """Limite du ventre clair sous la queue."""
        for (y0, z0, r0, _), (y1, z1, r1, _) in zip(axe, axe[1:]):
            if y1 <= y <= y0:
                t = (y - y0) / (y1 - y0)
                return lerp(z0 - 0.55 * r0, z1 - 0.55 * r1, t)
        return -9.0
    s1 = troncon(0, 4, 120)
    s2 = troncon(3, 7, 90)
    s3 = troncon(6, 10, 64)
    for i, y in enumerate((0.0, -0.13, -0.26, -0.385)):                   # double crête qui converge
        x = lerp(0.105, 0.045, i / 3)
        s1.add(plaque((x, y, haut(y) - 0.030 + 0.012 * i / 3), 0.055, 0.068, 0.026).both())
    for i, y in enumerate((-0.50, -0.62, -0.74, -0.86)):
        s2.add(plaque((0, y, haut(y) - 0.018), 0.078 - 0.004 * i, 0.068, 0.026))
    for i, y in enumerate((-0.97, -1.08, -1.19, -1.29)):
        s3.add(plaque((0, y, haut(y) - 0.014), 0.066 - 0.009 * i, 0.060, 0.020))
    return tail_piece(A + "_queue", s1, s2, s3, j2, j3, noise=0.0)


def dos():
    """Cuirasse : dalle bombée + rangées de plaques carénées larges (gabarit : y -0.5..0.5, demi-largeur 0.25)."""
    s = Sculpt()
    s.ell((0, 0, -0.075), (0.235, 0.56, 0.095), k=0)
    g = s.mesh(110, 0.016, l=0.86, ao=0.05)
    for j, x in enumerate((0.052, 0.150)):
        for i in range(5):
            y = 0.36 - i * 0.18 - (0.05 if j else 0.0)
            z = -0.075 + 0.095 * math.sqrt(max(0.05, 1 - (x / 0.235) ** 2 - (y / 0.56) ** 2)) + 0.004
            g.add(plaque((x, y, z), 0.092 if j == 0 else 0.066, 0.088, 0.034, lean=0.025, l=0.85).both())
    return single(A + "_dos", "Dos", g, noise=0.0)


def pieces():
    return [corps(), cou(), tete(), bouche(), yeux(), oreilles(), avant(), arriere(), queue(), dos()]
