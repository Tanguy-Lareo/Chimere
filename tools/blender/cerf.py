"""Cerf : modèle définitif, d'après l'artwork 10 (en haut à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : garrot 1,20 m, creux du dos 1,10, croupe 1,12, ventre 0,62, œil (0,81 ; 1,39),
truffe (1,07 ; 1,31), bois : 1 m d'envergure, 0,55 m de haut, jetés vers l'arrière.
"""
import math

import numpy as np

from atelier import *

A = "cerf"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#1b1614")
ROUX = srgb("#90593f")        # dos, flanc
FEU = srgb("#a96b48")         # arêtes éclairées, croupe
BRUN = srgb("#7c4f38")        # cuisse, bas du flanc
SOMBRE = srgb("#523829")      # ventre, encolure, bas des pattes
CENDRE = srgb("#44332b")      # canons
MIEL = srgb("#d9a470")        # culotte, queue
CREME = srgb("#cfaf92")       # fraise
CREME2 = srgb("#e0b48e")      # tour de l'œil, museau
FAUVE = srgb("#aa7f62")       # joue, chanfrein
TRUFFE = srgb("#4a4346")
CORNE = srgb("#2c2725")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.115, -0.40, 0.920), (0.115, -0.315, 0.655), (0.115, -0.585, 0.135)
EPAULE, COUDE, POIGNET = (0.120, 0.33, 0.910), (0.120, 0.305, 0.640), (0.120, 0.330, 0.130)
COU, TETE, QUEUE, CORPS = (0, 0.36, 1.00), (0, 0.735, 1.375), (0, -0.60, 1.02), (0, 0, 0.90)
MACHOIRE = (0, 0.815, 1.295)
Q2, Q3 = (0, -0.655, 0.94), (0, -0.675, 0.87)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(13 * p.y + 9 * p.z + a) * math.cos(11 * p.z - 9 * x + 2.1 * a) + math.sin(23 * p.y - 19 * p.z + 3.3 * a + 12 * x))


ventre = courbe([(-0.65, 0.62), (-0.35, 0.66), (-0.2, 0.72), (0.0, 0.70), (0.2, 0.70), (0.4, 0.76), (0.6, 0.88)])


def robe(p, n=None):
    """Roux sur le dos et le flanc, brun vers le bas, sombre sous le ventre et au bas de l'encolure, culotte miel."""
    z, y = p.z, p.y
    c = mix(mix(ROUX, BRUN, 0.45 + 0.45 * _al(p, 2)), FEU, 0.55 * pas(0.98, 1.10, z))
    v = float(ventre(y))
    c = mix(c, BRUN, pas(v + 0.22, v + 0.06, z))
    c = mix(c, SOMBRE, 0.9 * pas(v + 0.07, v - 0.05, z) * pas(-0.30, -0.18, y))
    c = mix(c, SOMBRE, 0.75 * pas(0.40, 0.56, y) * pas(1.10, 0.90, z))
    if y < -0.50:
        c = mix(c, MIEL, pas(-0.515, -0.560, y - 0.10 * (abs(p.x) - 0.06)) * pas(0.78, 0.86, z))
    return c


def plans(p, n):
    """Robe d'un grand plan : la peinture accentue ce que fait la lumière, comme sur l'artwork."""
    c = robe(p)
    return mix(mix(c, SOMBRE, 0.25 * pas(0.10, -0.75, n.z)), FEU, 0.30 * pas(0.35, 0.95, n.z))


def jambe(p, n=None):
    """Bas des pattes : brun, puis cendre aux canons."""
    return mix(mix(robe(p), BRUN, 0.55), CENDRE, pas(0.62, 0.34, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.12, 0.895), (0.168, 0.36, 0.265), k=0, pitch=3)                                            # cage
    v.chain([((0, 0.05, 0.815), 0.185), ((0, -0.17, 0.865), 0.155), ((0, -0.36, 0.93), 0.150)], k=0.08, sx=0.90)   # ventre levretté
    v.chain([((0, 0.40, 1.085), 0.075), ((0, 0.27, 1.125), 0.070), ((0, 0.10, 1.065), 0.062), ((0, -0.12, 1.040), 0.062), ((0, -0.36, 1.050), 0.070),
             ((0, -0.55, 0.985), 0.062)], k=0.09)                                                          # garrot, dos, croupe
    v.ell((0, 0.45, 0.900), (0.120, 0.150, 0.185), k=0.06)                                                # poitrail
    v.ell((0.095, 0.335, 0.935), (0.072, 0.120, 0.235), k=0.022, pitch=-22)                                 # épaule
    v.ell((0.090, -0.40, 0.930), (0.095, 0.195, 0.180), k=0.03, pitch=14)                                  # croupe
    v.ell((0.100, -0.245, 1.010), (0.045, 0.060, 0.045), k=0.05)                                          # pointe de hanche
    v.cut_ell((0.205, -0.170, 0.950), (0.055, 0.075, 0.110), k=0.05)                                      # creux du flanc
    return v


def corps():
    return fini(tronc(), 230, 0.0115, plans, doux=1.0, regul=0.05, nuance=0.20)


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.30, 0.985), 0.160), ((0, 0.47, 1.055), 0.145), ((0, 0.61, 1.195), 0.108), ((0, 0.730, 1.385), 0.080)], k=0, sx=0.88)
    v.chain([((0, 0.50, 0.915), 0.110), ((0, 0.655, 1.050), 0.112), ((0, 0.735, 1.200), 0.085), ((0, 0.790, 1.290), 0.052)], k=0.05, sx=0.92)   # fraise
    v.chain([((0, 0.26, 1.140), 0.055), ((0, 0.47, 1.215), 0.050), ((0, 0.62, 1.340), 0.050), ((0, 0.71, 1.430), 0.045)], k=0.05)            # nuque
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.02)
    return _tout


def fraise(p):
    """1 dans la fraise crème (gorge et devant du cou), 0 sur les côtés bruns."""
    axe = float(courbe([(0.80, 0.50), (0.95, 0.575), (1.10, 0.630), (1.25, 0.705), (1.36, 0.755)])(p.z))
    return pas(-0.02, 0.05, p.y - axe + 0.10 * (0.06 - abs(p.x)))


def cou():
    v = encolure()

    def fond(p, n):
        return mix(mix(robe(p), SOMBRE, 0.65), CREME, 0.8 * fraise(p) * pas(0.86, 0.96, p.z))
    m = fini(v, 300, 0.0105, fond, doux=0.8, regul=0.1)
    pts = nuage(v, 0.013)
    # côtés : longues mèches brunes couchées vers l'arrière et le bas
    flanc = Pelage(ou=lambda p, n: 0.0 if fraise(p) > 0.4 or p.z > 1.37 or p.y < 0.40 else 1.0,
                   sens=lambda p: (0, -0.55 + 0.75 * pas(0.42, 0.62, p.y), -1.0), long=lambda p: 0.19 + 0.05 * pas(1.25, 1.05, p.z), large=0.125,
                   couleur=lambda p: mix(mix(mix(BRUN, SOMBRE, 0.65 + 0.35 * _al(p, 5)), ROUX, 0.40 * pas(1.12, 1.32, p.z)), robe(p), 0.8 * pas(0.54, 0.42, p.y)), leve=0.05, epais=0.08, pas=(0.40, 0.72), droit=True, courbure=0.05, desordre=0.08, forme="lame",
                   enfonce=0.005, nuance=0.13)
    m.add(meches(v, flanc, pts, 3, ensemble()))
    col = Pelage(ou=lambda p, n: 1.0 if fraise(p) > 0.4 and 0.93 < p.z < 1.27 else 0.0, sens=lambda p: (0.12 * (1 if p.x > 0 else -1), 0.10 - 0.45 * pas(1.05, 0.90, p.z), -1),
                 long=lambda p: 0.18 + 0.04 * pas(1.20, 1.0, p.z), large=0.112, couleur=lambda p: mix(mix(CREME, FAUVE, 0.30 + 0.3 * _al(p, 8)), BRUN, 0.55 * pas(0.98, 0.86, p.z)),
                 leve=0.09, epais=0.12, pas=(0.36, 0.64), droit=True, courbure=0.05, desordre=0.09, forme="lame", enfonce=0.004, nuance=0.10)
    m.add(meches(v, col, pts, 4, ensemble()))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0640, 0.818, 1.3880)
OREILLE = (0.062, 0.735, 1.412)
SIEGE = (0.050, 0.765, 1.470)

_levre = courbe([(0.80, 1.20), (0.880, 1.215), (0.905, 1.272), (0.940, 1.2835), (0.965, 1.2760), (1.00, 1.2725), (1.09, 1.2750)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.770, 1.400), (0.066, 0.080, 0.070), k=0)                                                  # crâne
    v.chain([((0.016, 0.785, 1.436), 0.036), ((0.012, 0.870, 1.392), 0.034)], k=0.04, sx=1.1)             # front
    v.chain([((0, 0.86, 1.358), 0.052), ((0, 0.950, 1.328), 0.040), ((0, 1.035, 1.309), 0.034)], k=0.03, sx=0.95)   # chanfrein
    v.ell((0.030, 0.815, 1.305), (0.040, 0.085, 0.070), k=0.035, pitch=-8)                                 # ganache
    v.chain([((0.018, 0.900, 1.300), 0.042), ((0.016, 0.970, 1.288), 0.030), ((0.015, 1.035, 1.287), 0.029)], k=0.02)  # babines
    v.chain([((0.030, 0.846, 1.420), 0.013), ((0.060, 0.832, 1.4165), 0.0135), ((0.068, 0.790, 1.407), 0.012)], k=0.016)  # arcade
    v.chain([((0.040, 0.865, 1.352), 0.012), ((0.062, 0.825, 1.355), 0.014), ((0.062, 0.775, 1.362), 0.014)], k=0.018)   # pommette
    v.cut_ell((0.076, 0.822, 1.3880), (0.030, 0.029, 0.0165), k=0.006, pitch=-14)                          # orbite
    v.chain([((0.040, 0.762, 1.440), 0.030), ((0.052, 0.758, 1.472), 0.027)], k=0.02)                      # pivots des bois
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    v.plane((0, 0.700, 1.40), (0, -1, -0.15), k=0.02)
    return v


def tete():
    v = crane()
    museau = lambda p: p.y - (0.990 + 0.55 * max(0.0, p.z - 1.300) - 0.25 * max(0.0, 1.300 - p.z))

    def cerne(p):
        a, b = p.y - OEIL[1] - 0.002, p.z - OEIL[2] - 0.003
        a, b = a * 0.96 + b * 0.27, b * 0.96 - a * 0.27
        return 0.030 * (1 - math.hypot(a / 0.045, b / (0.032 if b > 0 else 0.027))) if p.x > 0.03 else -0.01
    front = lambda p: min(0.030 + 0.25 * max(0.0, p.z - 1.38) - abs(p.x), p.z - 1.352)

    def face(p, n):
        if p.z < lev(p.y) + 0.0022 and p.y > 0.935:
            return NOIR
        if museau(p) > 0:
            return mix(CREME2, FAUVE, 0.25 * pas(1.30, 1.27, p.z))
        if cerne(p) > 0:
            return mix(CREME2, FAUVE, 0.30) if p.z > OEIL[2] - 0.27 * (p.y - OEIL[1]) else mix(CREME, FAUVE, 0.40)
        if front(p) > 0:
            return mix(mix(BRUN, SOMBRE, 0.15 + 0.4 * _al(p, 6)), FAUVE, 0.55 * pas(0.88, 0.97, p.y))
        c = mix(FAUVE, BRUN, 0.70 * pas(1.35, 1.41, p.z))
        return mix(c, CREME, 0.55 * pas(1.29, 1.23, p.z) * pas(0.93, 0.85, p.y))
    m = fini(v, 520, 0.0048, face, doux=0.5, nuance=0.08, regul=0.15,
             limites=[lambda p: p.z - lev(p.y) - 0.0022, museau, front, (cerne, 0.12, 0.010)])
    # truffe large et nue, naseaux ouverts sur les côtés
    t = Volume()
    t.ell((0, 1.045, 1.315), (0.036, 0.027, 0.026), k=0)
    t.ell((0.019, 1.050, 1.318), (0.021, 0.023, 0.022), k=0.008)
    t.chain([((0, 1.064, 1.305), 0.011), ((0, 1.060, 1.283), 0.0085)], k=0.012)
    naseau = lambda p: 0.011 * (1 - math.hypot((p.y - 1.063) / 0.0145, (p.z - 1.3185 - 0.25 * (p.y - 1.063)) / 0.0095)) if p.x > 0.012 else -0.01
    nez = coupe(facettes(t, 90, 0.0024, doux=0.8, regul=0.1), naseau, 0.12, 0.006)
    nez = miroir(peindre(nez, lambda p, n: NOIR if naseau(p) > 0 else mix(TRUFFE, FAUVE, 0.18 * pas(0.3, 0.9, n.z)), 0.10))
    m.add(pose(nez))
    # toupet sombre entre les bois
    m.add(touffe(v, [((dx, 0.775 + dy, 1.462), (dx * 1.5, 0.845 + dy, 1.436 - 0.3 * abs(dx)), 0.040, mix(ROUX, SOMBRE, 0.55)) for dx, dy in ((0.0, 0.01), (0.022, 0.0), (-0.022, 0.0))],
                 graine=2, leve=0.06, epais=0.12, colle=0.0, enfonce=0.006))
    # sous la ganache : premières mèches claires, qui mènent à la fraise
    rang = [((0.055, 0.770, 1.325), (0.085, 0.745, 1.180), 0.066, FAUVE), ((0.050, 0.810, 1.290), (0.070, 0.795, 1.150), 0.064, CREME),
            ((0.030, 0.845, 1.262), (0.040, 0.835, 1.140), 0.056, CREME), ((0.060, 0.745, 1.365), (0.090, 0.690, 1.225), 0.064, mix(ROUX, BRUN, 0.4)),
            ((0.008, 0.862, 1.240), (0.010, 0.850, 1.130), 0.050, CREME)]
    for s in (1, -1):
        m.add(touffe(v, [((a[0] * s, a[1], a[2]), (b[0] * s, b[1], b[2]), w, c) for a, b, w, c in rang], graine=8 + s, leve=0.04, epais=0.13, colle=0.0, enfonce=0.012))
    return m


def bouche():
    v = Volume()
    v.chain([((0.024, 0.830, 1.282), 0.030), ((0.016, 0.905, 1.254), 0.0255), ((0.011, 0.985, 1.258), 0.0215), ((0.009, 1.038, 1.262), 0.0200)], k=0)
    v.ell((0, 1.030, 1.256), (0.028, 0.030, 0.0185), k=0.012)
    v.chain([((0, 0.850, 1.268), 0.034), ((0, 0.99, 1.262), 0.018)], k=0.02)
    lj = courbe([(0.80, 1.300), (0.905, 1.290), (0.940, 1.2835), (0.965, 1.2760), (1.00, 1.2725), (1.09, 1.2750)])
    v.tranche(lambda p: lj(p[..., 1]) + 0.0024 - p[..., 2], k=0.002)

    def face(p, n):
        if p.z > float(lj(p.y)) - 0.0016 and (p.y > 0.935 or n.z > 0.5):
            return NOIR
        return mix(mix(FAUVE, BRUN, 0.15), CREME2, 0.8 * pas(0.985, 1.01, p.y))
    m = fini(v, 200, 0.0042, face, limites=[lambda p: p.z - float(lj(p.y)) + 0.0016], doux=0.4)
    dents = Geo()
    for x in (0.004, 0.0115):
        dents.add(griffe((x, 1.030, 1.262), (x * 1.1, 1.036, 1.2735), 0.0050, col=srgb("#b9ab8c"), pointe=srgb("#cfc3a4"), haut=(0, 1, 0)))
    m.add(dents.both())
    return m


def yeux():
    dehors = [(0.0300, -0.0135), (0.0190, 0.0010), (0.0090, 0.0125), (-0.0030, 0.0165), (-0.0150, 0.0140), (-0.0260, 0.0030),
              (-0.0180, -0.0080), (-0.0070, -0.0135), (0.0060, -0.0155), (0.0180, -0.0150)]
    dedans = [(0.0200, -0.0085), (0.0130, 0.0010), (0.0060, 0.0080), (-0.0030, 0.0108), (-0.0110, 0.0090), (-0.0175, 0.0020),
              (-0.0120, -0.0055), (-0.0050, -0.0095), (0.0040, -0.0112), (0.0120, -0.0108)]
    return oeil_amande(0.0200, srgb("#3a2415"), srgb("#1c110b"), dehors, dedans, srgb("#1a1310"), reflet=0.16, pupille=0.62, galbe=9.0)


def oreilles():
    b, e = (0.070, 0.728, 1.405), (0.310, 0.690, 1.478)
    prof = [(-0.16, 0.044, 0.020, 0.006), (0.0, 0.070, 0.036, 0.007), (0.20, 0.116, 0.042, 0.007), (0.45, 0.138, 0.040, 0.007), (0.68, 0.112, 0.028, 0.006), (0.86, 0.062, 0.014, 0.005), (1.0, 0.004, 0.002, 0.001)]
    return feuille(b, e, (0.05, 0.95, -0.10), prof, mix(ROUX, BRUN, 0.6), mix(CREME, SOMBRE, 0.28), mix(ROUX, SOMBRE, 0.55), mix(SOMBRE, NOIR, 0.15))


def bois():
    """Bois gauche : perche jetée en arrière et dehors, deux andouillers devant, empaumure à sept pointes."""
    bas, clair, pointe = srgb("#543a2c"), srgb("#80593f"), srgb("#d9b78e")

    def ton(t0):
        return lambda t, j, p: mix(mix(bas, clair, pas(0.0, 0.55, t0 + (1 - t0) * t) * (0.75 + 0.25 * (j % 2))), pointe, pas(0.62, 1.05, t) if t0 else 0.0) if t0 else mix(bas, clair, pas(0.1, 0.9, t))
    g = Maille()

    def tige(pts, t0, n=6, bout=True, m=3):
        g.add(boudin(lisse(pts, m), ton(t0), n=n, axe=(0, 1, 0.3), plat=0.88, nuance=0.12))
    # perche, puis pointe maîtresse
    tige([(0.050, 0.765, 1.455, 0.034), (0.085, 0.752, 1.500, 0.031), (0.160, 0.705, 1.523, 0.028), (0.275, 0.640, 1.548, 0.0275), (0.390, 0.545, 1.600, 0.029), (0.470, 0.460, 1.675, 0.032),
          (0.490, 0.390, 1.770, 0.024), (0.470, 0.330, 1.880, 0.017), (0.455, 0.300, 1.985, 0.002)], 0.30, m=2)
    # meule : bourrelet à la racine
    g.add(boudin([(0.044, 0.767, 1.462, 0.030), (0.056, 0.763, 1.472, 0.0385), (0.064, 0.760, 1.480, 0.036), (0.074, 0.757, 1.496, 0.001)], lambda t, j, p: mix(bas, NOIR, 0.10), n=7, axe=(0, 1, 0)))
    # andouiller d'œil, puis second, longs et relevés vers l'avant
    tige([(0.105, 0.740, 1.500, 0.024), (0.160, 0.800, 1.530, 0.022), (0.205, 0.850, 1.600, 0.017), (0.235, 0.850, 1.680, 0.011), (0.245, 0.825, 1.745, 0.0015)], 0.45)
    tige([(0.235, 0.670, 1.535, 0.024), (0.330, 0.700, 1.575, 0.022), (0.420, 0.735, 1.650, 0.018), (0.480, 0.745, 1.745, 0.012), (0.490, 0.715, 1.850, 0.0015)], 0.45)
    # empaumure
    tige([(0.460, 0.475, 1.660, 0.026), (0.505, 0.400, 1.690, 0.024), (0.540, 0.300, 1.690, 0.021), (0.575, 0.200, 1.710, 0.015), (0.600, 0.110, 1.735, 0.0015)], 0.40)
    tige([(0.535, 0.310, 1.690, 0.018), (0.590, 0.250, 1.740, 0.015), (0.610, 0.215, 1.800, 0.010), (0.600, 0.200, 1.865, 0.0015)], 0.55, n=5)
    tige([(0.560, 0.255, 1.698, 0.015), (0.565, 0.190, 1.665, 0.012), (0.590, 0.110, 1.640, 0.0015)], 0.55, n=5, m=2)
    tige([(0.485, 0.430, 1.710, 0.025), (0.500, 0.500, 1.775, 0.021), (0.500, 0.560, 1.850, 0.014), (0.485, 0.570, 1.940, 0.0015)], 0.50)
    tige([(0.485, 0.390, 1.760, 0.019), (0.420, 0.370, 1.810, 0.016), (0.340, 0.335, 1.850, 0.011), (0.270, 0.325, 1.905, 0.0015)], 0.50, n=5)
    return g


# ----------------------------------------------------------------------------- pattes
def _pied(cx, cy, tz, avant=True):
    """Boulet, paturon et sabot fendu, avec ses ergots."""
    v = Volume(sym=False)
    v.chain([((cx, cy + 0.002, tz + 0.050), 0.0330), ((cx, cy, tz + 0.012), 0.0375), ((cx, cy + 0.004, tz - 0.012), 0.0390), ((cx, cy + 0.032, 0.062), 0.0360), ((cx, cy + 0.045, 0.045), 0.0380)], k=0, sx=0.95)
    v.plane((cx, cy + 0.045, 0.040), (0, -0.25, -1), k=0.003)
    m = fini(v, 90, 0.005, lambda p, n: mix(CENDRE, NOIR, 0.25), doux=0.4)
    m.add(sabot(cx, cy + 0.045, 0.104, 0.088, 0.056, CORNE, pente=0.75, ouvre=0.004))
    for s in (1, -1):
        m.add(griffe((cx + 0.017 * s, cy - 0.026, tz - 0.008), (cx + 0.022 * s, cy - 0.052, tz - 0.050), 0.0135, plat=0.8, col=CORNE, courbe_=0.1, haut=(0, -1, 0)))
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.020, 0.335, 0.905), (0.064, 0.115, 0.190), k=0, pitch=-22)                                # épaule
    u.ell((x + 0.002, 0.270, 0.760), (0.056, 0.095, 0.120), k=0.03, pitch=-10)                             # triceps
    u.chain([((x, 0.380, 0.82), 0.070), ((x, 0.324, 0.655), 0.062)], k=0.03)                               # bras
    u.chain([((x + 0.004, 0.240, 0.72), 0.036), ((x + 0.004, 0.224, 0.670), 0.024)], k=0.02)               # pointe du coude
    haut = fini(u, 120, 0.008, plans, doux=0.6, regul=0.05, nuance=0.14)
    b = Volume(sym=False)
    b.chain([((x, 0.314, 0.690), 0.068), ((x, 0.324, 0.580), 0.058), ((x, 0.335, 0.450), 0.043), ((x, 0.340, 0.405), 0.0455), ((x, 0.338, 0.360), 0.039),
             ((x, 0.332, 0.310), 0.0310), ((x, 0.329, 0.200), 0.0300), ((x, 0.330, 0.125), 0.0370)], k=0, sx=0.88)
    b.chain([((x + 0.004, 0.252, 0.685), 0.031), ((x, 0.282, 0.52), 0.026), ((x, 0.308, 0.40), 0.019)], k=0.025)   # tendons
    bas = fini(b, 150, 0.006, jambe, doux=0.3, regul=0.0, nuance=0.10)
    return haut, bas, _pied(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.020, -0.410, 0.860), (0.080, 0.185, 0.215), k=0, pitch=10)                                 # cuisse
    u.chain([((x + 0.002, -0.290, 0.880), 0.075), ((x + 0.004, -0.290, 0.690), 0.062)], k=0.05)            # quadriceps, grasset
    u.chain([((x - 0.010, -0.525, 0.87), 0.080), ((x, -0.500, 0.690), 0.070)], k=0.05)                     # fesse
    haut = fini(u, 120, 0.009, plans, doux=0.9, regul=0.05, nuance=0.14)
    b = Volume(sym=False)
    b.chain([((x + 0.002, -0.345, 0.690), 0.092), ((x, -0.440, 0.605), 0.080), ((x, -0.545, 0.525), 0.058), ((x, -0.622, 0.460), 0.046)], k=0, sx=0.76)
    b.chain([((x, -0.500, 0.690), 0.062), ((x, -0.595, 0.560), 0.036), ((x, -0.652, 0.488), 0.027)], k=0.03)      # corde du jarret
    b.chain([((x, -0.640, 0.475), 0.042), ((x, -0.622, 0.390), 0.037), ((x, -0.600, 0.230), 0.0325), ((x, -0.586, 0.130), 0.0380)], k=0.015, sx=0.92)
    bas = fini(b, 220, 0.0065, jambe, doux=0.3, regul=0.0, nuance=0.10)
    # culotte : grandes mèches miel au bord de la fesse
    return haut, bas, _pied(x, CHEVILLE[1], CHEVILLE[2])


# ----------------------------------------------------------------------------- queue
def queue():
    v = Volume()
    pts = [((0, -0.585, 1.030), 0.040), ((0, -0.640, 0.960), 0.040), ((0, -0.668, 0.890), 0.036), ((0, -0.680, 0.820), 0.016)]
    v.chain(pts, k=0)
    segs = []
    for i in range(3):
        s = Volume()
        s.chain(pts[i:i + 2], k=0)
        segs.append(fini(s, 36, 0.008, lambda p, n: mix(MIEL, FEU, 0.4 * pas(0.3, 0.8, n.z)), doux=0.4))
    def m(k, *l):
        segs[k].add(touffe(v, l, graine=k, leve=0.03, epais=0.14, colle=-1, desordre=0.03))
    m(0, ((0.045, -0.585, 1.02), (0.075, -0.660, 0.87), 0.09, MIEL), ((-0.045, -0.585, 1.02), (-0.075, -0.660, 0.87), 0.09, MIEL), ((0, -0.61, 1.05), (0, -0.700, 0.93), 0.075, mix(MIEL, FEU, 0.4)))
    m(1, ((0.03, -0.65, 0.95), (0.050, -0.710, 0.79), 0.085, MIEL), ((-0.03, -0.65, 0.95), (-0.050, -0.710, 0.79), 0.085, MIEL))
    m(2, ((0.012, -0.68, 0.90), (0.012, -0.715, 0.755), 0.065, mix(MIEL, CREME2, 0.4)), ((-0.012, -0.68, 0.89), (-0.012, -0.705, 0.740), 0.065, mix(MIEL, CREME2, 0.2)))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=20, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 1.085)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", (0, TETE[1], TETE[2] + 0.028), None, dict(pitch=5))])
    if veut("tete") or veut("cornes"):
        t = tete()
        if veut("tete"):
            a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
        if veut("cornes"):
            a.cornes("cornes", bois(), t, SIEGE, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")], [("FootTip", (EPAULE[0], POIGNET[1] + 0.050, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.050, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
