"""Bouquetin : modèle définitif, d'après l'artwork 09 (en bas à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : garrot 0,92 m, dos 0,85, ventre 0,41, œil (0,72 ; 1,03), nez (0,89 ; 0,945),
cornes : sommet à 1,35 m, pointes redescendues à 1,03 derrière le garrot.
"""
import math

import numpy as np

from atelier import *

A = "bouquetin"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#1a1512")
CLAIR = srgb("#b98a69")       # échine, arêtes
BRUN = srgb("#9c7052")        # flanc
TERRE = srgb("#75523b")       # épaule, cuisse
SOMBRE = srgb("#4d372a")      # bande du flanc, dessous du cou
PATTE = srgb("#523e33")       # canons
SABLE = srgb("#c4a37d")       # ventre
BLANC = srgb("#dcc3a8")       # fesses, liseré des pattes
CREME = srgb("#c9a686")       # museau
FAUVE = srgb("#a97c5c")       # tête
CORNE = srgb("#403733")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.100, -0.29, 0.665), (0.100, -0.225, 0.470), (0.100, -0.430, 0.105)
EPAULE, COUDE, POIGNET = (0.105, 0.255, 0.665), (0.105, 0.235, 0.455), (0.105, 0.275, 0.105)
COU, TETE, QUEUE, CORPS = (0, 0.27, 0.77), (0, 0.635, 1.000), (0, -0.465, 0.735), (0, 0, 0.65)
MACHOIRE = (0, 0.690, 0.930)
Q2, Q3 = (0, -0.520, 0.675), (0, -0.540, 0.610)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(17 * p.y + 12 * p.z + a) * math.cos(14 * p.z - 11 * x + 2.1 * a) + math.sin(29 * p.y - 24 * p.z + 3.3 * a + 15 * x))


bas_bande = courbe([(-0.40, 0.500), (-0.20, 0.512), (0.05, 0.512), (0.25, 0.515), (0.40, 0.45)])


def ventre(p):
    """Positif sous la limite du ventre clair."""
    return min(float(bas_bande(p.y)) - p.z, 0.28 - p.y, p.y + 0.33)


def bande(p):
    """Positif dans la bande sombre au bas du flanc, qui remonte vers le coude."""
    return min(0.605 + 0.10 * p.y - p.z, p.y + 0.215, 0.33 - p.y)


def fesse(p):
    """Positif dans le miroir blanc de l'arrière-train."""
    return min(-0.365 - p.y - 0.30 * max(0.0, p.z - 0.70) + 0.25 * max(0.0, 0.62 - p.z), p.z - 0.30, 0.80 - p.z)


def robe(p, n=None, tronc=True):
    """Échine claire, flanc brun, épaule et cuisse terre, bande sombre au bas du flanc, poitrail presque noir."""
    z, y = p.z, p.y
    c = mix(BRUN, TERRE, 0.40 + 0.45 * _al(p, 2))
    c = mix(c, CLAIR, 0.75 * pas(0.74, 0.86, z) * pas(0.30, 0.16, y) + 0.35 * pas(0.62, 0.74, z) * pas(0.10, -0.05, y))
    c = mix(c, mix(TERRE, SOMBRE, 0.28), 0.85 * pas(0.08, 0.16, y) * pas(0.90, 0.80, z))
    if tronc and bande(p) > 0:
        c = mix(SOMBRE, TERRE, 0.12 + 0.12 * _al(p, 3))
    c = mix(c, SOMBRE, 0.80 * pas(0.64, 0.50, z) * pas(0.12, 0.22, y))
    c = mix(c, SOMBRE, 0.90 * pas(0.36, 0.48, y - 0.55 * (z - 0.62)) * pas(0.95, 0.80, z))
    if tronc and ventre(p) > 0:
        c = mix(SABLE, BRUN, 0.25 + 0.2 * _al(p, 4))
    if fesse(p) > 0:
        c = BLANC
    return c


def plans(p, n):
    """Robe d'un grand plan : la peinture accentue ce que fait la lumière, comme sur l'artwork."""
    return _ombre(robe(p), n)


def membre(p, n):
    """La même robe sans le ventre ni la bande du flanc, qui appartiennent au tronc seul."""
    return _ombre(mix(robe(p, tronc=False), mix(TERRE, SOMBRE, 0.35), pas(0.62, 0.50, p.z) if fesse(p) <= 0 else 0.0), n)


def _ombre(c, n):
    return mix(mix(c, SOMBRE, 0.25 * pas(0.0, -0.75, n.z)), CLAIR, 0.35 * pas(0.35, 0.95, n.z))


def lisere(p):
    """Bande claire à l'arrière des pattes postérieures."""
    return min(-0.020 - (p.y - float(courbe([(0.10, -0.420), (0.20, -0.432), (0.30, -0.445), (0.36, -0.40), (0.47, -0.33)])(p.z))), p.z - 0.115)


def jambe(p, n=None):
    c = mix(mix(TERRE, SOMBRE, 0.30), PATTE, pas(0.52, 0.38, p.z))
    return mix(c, SOMBRE, 0.35 * pas(0.20, 0.10, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.085, 0.640), (0.138, 0.285, 0.185), k=0, pitch=2)                                          # cage
    v.chain([((0, 0.10, 0.580), 0.158), ((0, -0.08, 0.578), 0.150), ((0, -0.26, 0.625), 0.125)], k=0.05, sx=0.88)    # panse
    v.chain([((0, 0.32, 0.840), 0.058), ((0, 0.185, 0.856), 0.054), ((0, 0.075, 0.790), 0.048), ((0, -0.04, 0.772), 0.048), ((0, -0.27, 0.774), 0.056),
             ((0, -0.41, 0.735), 0.052)], k=0.045)                                                        # garrot saillant, dos, croupe
    v.ell((0, 0.360, 0.660), (0.105, 0.145, 0.150), k=0.05)                                              # poitrail
    v.ell((0.084, 0.245, 0.690), (0.062, 0.105, 0.180), k=0.012, pitch=-20)                                # épaule
    v.ell((0.072, -0.295, 0.680), (0.076, 0.150, 0.130), k=0.022, pitch=12)                               # croupe
    v.chain([((0.070, -0.175, 0.765), 0.032), ((0.082, -0.205, 0.735), 0.034)], k=0.035)                  # pointe de hanche
    v.cut_ell((0.170, -0.125, 0.690), (0.045, 0.055, 0.090), k=0.04)                                     # creux du flanc
    return v


def corps():
    return fini(tronc(), 220, 0.009, plans, limites=[(bande, 0.1, 0.05), (ventre, 0.0, 0.03), (fesse, 0.1, 0.05)], doux=0.8, regul=0.0, nuance=0.15)


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.265, 0.742), 0.122), ((0, 0.375, 0.790), 0.120), ((0, 0.520, 0.880), 0.095), ((0, 0.635, 0.990), 0.076)], k=0, sx=0.84)
    v.chain([((0, 0.430, 0.700), 0.092), ((0, 0.545, 0.800), 0.078), ((0, 0.640, 0.900), 0.056)], k=0.04, sx=0.80)     # gorge
    v.chain([((0, 0.31, 0.845), 0.046), ((0, 0.40, 0.872), 0.046), ((0, 0.52, 0.965), 0.042), ((0, 0.595, 1.040), 0.040)], k=0.04)                # nuque
    return v


def cou():
    def col(p, n):
        dessous = pas(0.02, 0.07, p.y - float(courbe([(0.65, 0.42), (0.80, 0.535), (0.90, 0.615), (1.0, 0.70)])(p.z)))
        c = mix(mix(FAUVE, TERRE, 0.45 + 0.45 * _al(p, 6)), CLAIR, 0.45 * pas(0.2, 0.9, n.z))
        return mix(mix(robe(p), c, pas(0.26, 0.38, p.y)), SOMBRE, 0.95 * dessous)
    return fini(encolure(), 170, 0.009, col, doux=0.8, regul=0.0, nuance=0.14)


# ----------------------------------------------------------------------------- tête
OEIL = (0.0555, 0.722, 1.0320)
OREILLE = (0.058, 0.655, 1.040)
SIEGE = (0.050, 0.675, 1.105)

_levre = courbe([(0.60, 0.80), (0.760, 0.860), (0.782, 0.905), (0.800, 0.9170), (0.825, 0.9085), (0.860, 0.9035), (0.92, 0.9055)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.675, 1.040), (0.060, 0.075, 0.068), k=0)                                                  # crâne
    v.chain([((0.030, 0.670, 1.080), 0.038), ((0.044, 0.668, 1.112), 0.042)], k=0.025)                      # pivots des cornes
    v.chain([((0.012, 0.735, 1.070), 0.036), ((0.010, 0.800, 1.012), 0.035), ((0, 0.862, 0.957), 0.026)], k=0.02, sx=1.05)   # front et chanfrein busqués
    v.chain([((0, 0.735, 0.985), 0.052), ((0, 0.810, 0.950), 0.040), ((0, 0.866, 0.930), 0.030)], k=0.03, sx=0.95)
    v.ell((0.031, 0.705, 0.965), (0.036, 0.075, 0.058), k=0.02, pitch=-10)                                 # ganache
    v.chain([((0.016, 0.795, 0.930), 0.037), ((0.016, 0.862, 0.923), 0.029)], k=0.015)                      # babines
    v.chain([((0.024, 0.768, 1.056), 0.012), ((0.052, 0.744, 1.060), 0.0135), ((0.061, 0.700, 1.053), 0.012)], k=0.010)     # arcade
    v.chain([((0.040, 0.770, 0.995), 0.010), ((0.056, 0.735, 1.000), 0.012), ((0.058, 0.690, 1.005), 0.012)], k=0.012)      # pommette
    v.cut_ell((0.067, 0.726, 1.0320), (0.026, 0.031, 0.0160), k=0.005, pitch=-10)                          # orbite
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    v.plane((0, 0.608, 1.02), (0, -1, -0.15), k=0.02)
    return v


def tete():
    v = crane()
    museau = lambda p: p.y - (0.824 + 1.1 * max(0.0, p.z - 0.930) - 0.30 * max(0.0, 0.930 - p.z))

    def arcade(p):
        a, b = p.y - 0.735, p.z - 1.055
        return 0.012 * (1 - math.hypot((a * 0.97 + b * 0.24) / 0.044, (b * 0.97 - a * 0.24) / 0.019)) if p.x > 0.018 else -0.01
    arete = lambda p: min(0.017 - abs(p.x), p.y - 0.755)

    def face(p, n):
        if p.z < lev(p.y) + 0.0020 and p.y > 0.798:
            return NOIR
        if museau(p) > 0:
            return CREME
        if arcade(p) > 0:
            return mix(CREME, FAUVE, 0.40)
        if arete(p) > 0:
            return mix(CREME, FAUVE, 0.55)
        c = mix(FAUVE, TERRE, 0.25 + 0.35 * _al(p, 6))
        return mix(c, TERRE, 0.7 * pas(0.955, 0.915, p.z))
    m = fini(v, 400, 0.0042, face, doux=0.35, nuance=0.12, regul=0.05,
             limites=[lambda p: p.z - lev(p.y) - 0.0020, museau, arete, (arcade, 0.12, 0.010)])
    # nez : triangle sombre, deux fentes, sillon jusqu'à la lèvre
    t = Volume()
    t.ell((0, 0.880, 0.950), (0.030, 0.019, 0.016), k=0)
    t.chain([((0.010, 0.888, 0.953), 0.0150), ((0.031, 0.860, 0.961), 0.0095)], k=0.006)
    t.chain([((0, 0.893, 0.942), 0.0100), ((0, 0.891, 0.925), 0.0055), ((0, 0.888, 0.910), 0.0040)], k=0.007)
    nez = miroir(peindre(facettes(t, 60, 0.0020, doux=0.6, regul=0.1), lambda p, n: mix(srgb("#3b302c"), NOIR, 0.75 * pas(0.45, -0.1, n.z)), 0.10))
    m.add(pose(nez))
    return m


def bouche():
    lj = courbe([(0.60, 0.95), (0.782, 0.925), (0.800, 0.9170), (0.825, 0.9085), (0.860, 0.9035), (0.92, 0.9055)])
    v = Volume()
    v.chain([((0.022, 0.700, 0.932), 0.032), ((0.014, 0.780, 0.905), 0.028), ((0.010, 0.858, 0.893), 0.0195)], k=0)
    v.ell((0, 0.852, 0.890), (0.030, 0.034, 0.0200), k=0.012)
    v.tranche(lambda p: lj(p[..., 1]) + 0.0018 - p[..., 2], k=0.002)

    def face(p, n):
        if p.z > float(lj(p.y)) - 0.0018 and (p.y > 0.798 or n.z > 0.5):
            return NOIR
        return mix(TERRE, mix(CREME, SABLE, 0.4), pas(0.806, 0.822, p.y))
    m = fini(v, 170, 0.0038, face, limites=[lambda p: p.z - float(lj(p.y)) + 0.0018, lambda p: p.y - 0.814], doux=0.4, nuance=0.09)
    dents = Geo()
    for x in (0.0035, 0.0105):
        dents.add(griffe((x, 0.858, 0.897), (x * 1.1, 0.864, 0.906), 0.0045, col=srgb("#b9ab8c"), pointe=srgb("#cfc3a4"), haut=(0, 1, 0)))
    m.add(dents.both())
    # barbiche : lames étagées, serrées sous le menton
    c = lambda t: mix(srgb("#6d4e3c"), SOMBRE, t)
    L = [((0.020, 0.806, 0.892), (0.026, 0.792, 0.786), 0.056, c(0.1)), ((-0.020, 0.806, 0.892), (-0.026, 0.792, 0.780), 0.056, c(0.2)),
         ((0.014, 0.836, 0.884), (0.016, 0.842, 0.770), 0.054, c(0.4)), ((-0.014, 0.836, 0.884), (-0.015, 0.840, 0.763), 0.054, c(0.3)),
         ((0.0, 0.822, 0.888), (0.002, 0.820, 0.718), 0.066, c(0.0)), ((0.004, 0.850, 0.882), (0.004, 0.862, 0.800), 0.046, c(0.5)), ((0.0, 0.796, 0.896), (0.0, 0.776, 0.813), 0.056, c(0.6))]
    m.add(touffe(v, L, graine=5, leve=0.02, epais=0.22, colle=-1, enfonce=0.006, desordre=0.04))
    return m


def yeux():
    dehors = [(0.0300, -0.0125), (0.0165, -0.0010), (0.0080, 0.0075), (-0.0020, 0.0110), (-0.0120, 0.0098), (-0.0240, 0.0035),
              (-0.0150, -0.0055), (-0.0060, -0.0095), (0.0050, -0.0110), (0.0160, -0.0110)]
    dedans = [(0.0140, -0.0056), (0.0105, 0.0000), (0.0060, 0.0044), (-0.0015, 0.0068), (-0.0085, 0.0058), (-0.0130, 0.0016),
              (-0.0095, -0.0038), (-0.0040, -0.0066), (0.0030, -0.0076), (0.0090, -0.0072)]
    g = lambda l: [(x * 1.28, z * 1.28) for x, z in l]
    return oeil_amande(0.0205, srgb("#e09a26"), srgb("#93590f"), g(dehors), g(dedans), srgb("#1a130f"), fente=True, reflet=0.12, pupille=0.50, galbe=10.0)


def oreilles():
    b, e = (0.062, 0.652, 1.030), (0.192, 0.628, 1.122)
    prof = [(-0.18, 0.030, 0.016, 0.005), (0.0, 0.048, 0.027, 0.006), (0.22, 0.068, 0.030, 0.006), (0.48, 0.072, 0.027, 0.006), (0.72, 0.054, 0.018, 0.005), (0.90, 0.026, 0.008, 0.004), (1.0, 0.003, 0.002, 0.001)]
    return feuille(b, e, (0.15, 0.95, -0.15), prof, mix(FAUVE, TERRE, 0.3), mix(FAUVE, SOMBRE, 0.25), CLAIR, mix(SOMBRE, NOIR, 0.5))


def corne():
    """Grand sabre annelé : quinze bourrelets en marches d'escalier, arête à l'avant, pointe lisse redescendue."""
    axe = lisse([(0.046, 0.666, 1.085, 0.054), (0.070, 0.660, 1.150, 0.0560), (0.110, 0.622, 1.232, 0.0565), (0.160, 0.545, 1.302, 0.0560), (0.205, 0.430, 1.338, 0.0540), (0.232, 0.300, 1.334, 0.0500),
                 (0.246, 0.170, 1.286, 0.0440), (0.246, 0.070, 1.205, 0.0350), (0.234, 0.012, 1.110, 0.0230), (0.220, -0.012, 1.030, 0.0020)], 12)
    P = np.array(axe)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[:, :3], axis=0), axis=1))])
    s /= s[-1]
    en = lambda t: np.array([np.interp(t, s, P[:, k]) for k in range(4)])
    bords = [0.0, 0.055, 0.110, 0.170, 0.225, 0.285, 0.345, 0.405, 0.465, 0.525, 0.585, 0.640, 0.695, 0.750, 0.805, 0.855, 0.900]
    pts, sombre = [], []
    for i, (a, b) in enumerate(zip(bords, bords[1:])):          # chaque anneau se gonfle vers le haut puis retombe d'un coup
        for t, k in ((a + 0.004, 0.925), (b - 0.004, 1.075)):
            q = en(t)
            q[3] *= k
            pts.append(q)
        sombre += [i % 2 == 0, None]
    for t in (0.925, 0.96, 1.0):
        pts.append(en(t))
        sombre.append(False)
    a, b, c = srgb("#a9805f"), srgb("#7d5b44"), srgb("#5c4230")
    n = len(pts) - 1

    def col(t, j, p):
        i = min(int(t * n), n - 1)
        if sombre[i] is None:
            return mix(c, NOIR, 0.12)                            # le creux entre deux anneaux
        dessus = j in (0, 5)
        k = mix(a, b, 0.85 if sombre[i] else 0.10) if dessus else mix(b, c, 0.75 if sombre[i] else 0.30)
        return mix(k, c, 0.45 * pas(0.25, 0.0, t) + 0.25 * pas(0.90, 1.0, t))
    # section : arête vive devant, deux pans avant, deux flancs, dos étroit
    sec = [(1.0, 0.0), (0.50, 0.74), (-0.62, 0.60), (-0.98, 0.0), (-0.62, -0.60), (0.50, -0.74)]
    return boudin(pts, col, section=sec, axe=(0, 1, 0), nuance=0.09)


# ----------------------------------------------------------------------------- pattes
def _pied(cx, cy, tz):
    """Boulet épais, paturon court, sabot large de grimpeur et ses ergots."""
    v = Volume(sym=False)
    v.chain([((cx, cy + 0.002, tz + 0.035), 0.0330), ((cx, cy, tz + 0.004), 0.0385), ((cx, cy + 0.022, 0.060), 0.0370), ((cx, cy + 0.036, 0.046), 0.0390)], k=0, sx=0.98)
    v.plane((cx, cy + 0.036, 0.038), (0, -0.25, -1), k=0.003)
    m = fini(v, 80, 0.005, lambda p, n: mix(PATTE, SOMBRE, 0.55), doux=0.2, regul=0.0, nuance=0.12)
    m.add(sabot(cx, cy + 0.036, 0.104, 0.090, 0.054, CORNE, pente=0.70, ouvre=0.007))
    for s in (1, -1):
        m.add(griffe((cx + 0.018 * s, cy - 0.028, tz - 0.012), (cx + 0.022 * s, cy - 0.046, tz - 0.042), 0.0125, plat=0.8, col=CORNE, courbe_=0.1, haut=(0, -1, 0)))
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.018, 0.250, 0.650), (0.056, 0.098, 0.118), k=0, pitch=-20)                                # épaule
    u.ell((x - 0.002, 0.215, 0.555), (0.052, 0.080, 0.095), k=0.02, pitch=-8)                              # triceps
    u.chain([((x, 0.285, 0.610), 0.058), ((x, 0.250, 0.450), 0.054)], k=0.02)                              # bras
    u.chain([((x + 0.003, 0.185, 0.510), 0.030), ((x + 0.003, 0.172, 0.462), 0.020)], k=0.015)             # coude
    haut = fini(u, 110, 0.007, membre, doux=0.5, regul=0.0, nuance=0.15)
    b = Volume(sym=False)
    b.chain([((x, 0.245, 0.480), 0.062), ((x, 0.255, 0.400), 0.053), ((x, 0.270, 0.325), 0.0440), ((x, 0.276, 0.290), 0.0470), ((x, 0.274, 0.255), 0.0400),
             ((x, 0.268, 0.215), 0.0350), ((x, 0.270, 0.150), 0.0345), ((x, 0.275, 0.100), 0.0400)], k=0, sx=0.90)
    b.chain([((x + 0.003, 0.188, 0.475), 0.028), ((x, 0.215, 0.37), 0.022), ((x, 0.238, 0.29), 0.017)], k=0.018)
    bas = fini(b, 130, 0.0055, jambe, doux=0.15, regul=0.0, nuance=0.14)
    return haut, bas, _pied(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.020, -0.300, 0.615), (0.070, 0.145, 0.160), k=0, pitch=8)                                  # cuisse
    u.chain([((x, -0.210, 0.640), 0.060), ((x + 0.002, -0.210, 0.480), 0.054)], k=0.035)                   # quadriceps, grasset
    u.chain([((x - 0.010, -0.385, 0.62), 0.062), ((x, -0.355, 0.475), 0.056)], k=0.035)                     # fesse
    haut = fini(u, 120, 0.0075, membre, limites=[(fesse, 0.1, 0.05)], doux=0.7, regul=0.0, nuance=0.15)
    b = Volume(sym=False)
    b.chain([((x + 0.002, -0.245, 0.480), 0.072), ((x, -0.320, 0.415), 0.064), ((x, -0.395, 0.360), 0.049), ((x, -0.452, 0.318), 0.041)], k=0, sx=0.80)
    b.chain([((x, -0.350, 0.475), 0.050), ((x, -0.430, 0.385), 0.030), ((x, -0.482, 0.335), 0.022)], k=0.022)       # corde du jarret
    b.chain([((x, -0.462, 0.320), 0.041), ((x, -0.452, 0.260), 0.036), ((x, -0.437, 0.160), 0.0345), ((x, -0.430, 0.100), 0.0400)], k=0.012, sx=0.94)
    coul = lambda p, n: BLANC if lisere(p) > 0 or fesse(p) > 0 and p.z > 0.44 else jambe(p)
    bas = fini(b, 170, 0.0055, coul, limites=[(fesse, 0.1, 0.04), (lisere, 0.1, 0.03)], doux=0.15, regul=0.0, nuance=0.14)
    return haut, bas, _pied(x, CHEVILLE[1], CHEVILLE[2])


# ----------------------------------------------------------------------------- queue
def queue():
    pts = [((0, -0.465, 0.745), 0.030), ((0, -0.525, 0.675), 0.032), ((0, -0.545, 0.610), 0.026), ((0, -0.550, 0.555), 0.012)]
    v = Volume()
    v.chain(pts, k=0)
    segs = []
    for i in range(3):
        s = Volume()
        s.chain(pts[i:i + 2], k=0)
        segs.append(fini(s, 32, 0.007, lambda p, n: BLANC if p.z > 0.665 else SOMBRE, doux=0.4))
    def m(k, *l):
        segs[k].add(touffe(v, l, graine=k, leve=0.03, epais=0.14, colle=-1, desordre=0.03))
    m(0, ((0.022, -0.47, 0.75), (0.036, -0.560, 0.655), 0.052, BLANC), ((-0.022, -0.47, 0.75), (-0.036, -0.560, 0.655), 0.052, BLANC), ((0, -0.48, 0.765), (0, -0.575, 0.672), 0.055, mix(BLANC, CLAIR, 0.2)))
    m(1, ((0.020, -0.53, 0.675), (0.024, -0.572, 0.560), 0.048, SOMBRE), ((-0.020, -0.53, 0.675), (-0.024, -0.572, 0.565), 0.048, SOMBRE))
    m(2, ((0.008, -0.545, 0.620), (0.006, -0.575, 0.505), 0.046, mix(SOMBRE, NOIR, 0.3)), ((-0.008, -0.545, 0.615), (-0.008, -0.568, 0.495), 0.046, mix(SOMBRE, NOIR, 0.2)))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=22, roll=3)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 0.835)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete") or veut("cornes"):
        t = tete()
        if veut("tete"):
            a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
        if veut("cornes"):
            a.cornes("cornes", corne(), t, SIEGE, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")], [("FootTip", (EPAULE[0], POIGNET[1] + 0.040, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.040, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
