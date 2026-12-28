"""Sanglier : modèle définitif, d'après l'artwork 10 (en bas à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : pointe de la crête 0,98 m (peau 0,88), croupe 0,75, ventre 0,31, boutoir (y 0,90 ; z 0,355), œil (0,68 ; 0,60).
"""
import math

import numpy as np

from atelier import *

A = "sanglier"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#14100f")
DOS = srgb("#8b6b57")         # échine, croupe
FLANC = srgb("#6d5647")
BRUN = srgb("#554137")        # bas des flancs, épaule
SOIE = srgb("#5c463a")        # crête
SOIE_C = srgb("#8a6c58")
PATTE = srgb("#372d29")
GRIS = srgb("#887265")        # front, chanfrein
JOUE = srgb("#776253")
MASQUE = srgb("#574840")      # tour de l'œil, bout du groin
OREILLE_C = srgb("#4d413c")
BOUTOIR = srgb("#5d443a")
SABOT = srgb("#3d3835")
IVOIRE = srgb("#d8c7a4")

HANCHE, GENOU, CHEVILLE = (0.095, -0.335, 0.500), (0.095, -0.265, 0.345), (0.095, -0.400, 0.085)
EPAULE, COUDE, POIGNET = (0.110, 0.250, 0.500), (0.110, 0.185, 0.330), (0.110, 0.305, 0.085)
COU, TETE, QUEUE, CORPS = (0, 0.320, 0.620), (0, 0.455, 0.605), (0, -0.520, 0.620), (0, 0, 0.55)
MACHOIRE = (0, 0.600, 0.435)
Q2, Q3 = (0, -0.598, 0.525), (0, -0.625, 0.425)


def _al(p, g):
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(21 * p.y + 14 * p.z + a) * math.cos(17 * p.z - 15 * x + 2.1 * a) + math.sin(37 * p.y - 29 * p.z + 3.3 * a + 21 * x))


def robe(p, n=None):
    z = p.z + 0.04 * _al(p, 3)
    c = mix(FLANC, DOS, pas(0.62, 0.76, z + 0.12 * pas(0.0, -0.40, p.y)))
    c = mix(c, BRUN, pas(0.56, 0.38, z))
    c = mix(c, DOS, 0.7 * pas(-0.44, -0.52, p.y) * pas(0.36, 0.50, p.z))
    return mix(c, PATTE, pas(0.36, 0.24, p.z))


def jambe(p, n=None):
    return mix(robe(p), PATTE, pas(0.42, 0.30, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.120, 0.570), (0.152, 0.340, 0.262), k=0)                                                   # cage, haute et étroite
    v.chain([((0, 0.05, 0.480), 0.150), ((0, -0.20, 0.515), 0.140)], k=0.06, sx=0.95)                      # ventre
    v.ell((0, 0.180, 0.690), (0.108, 0.270, 0.195), k=0.06)                                               # garrot
    v.chain([((0, 0.28, 0.790), 0.066), ((0, 0.02, 0.775), 0.070), ((0, -0.24, 0.700), 0.078), ((0, -0.44, 0.620), 0.070)], k=0.06)   # échine
    v.ell((0.052, -0.350, 0.555), (0.112, 0.195, 0.190), k=0.04, pitch=16)                                 # croupe
    v.ell((0.092, 0.225, 0.545), (0.072, 0.150, 0.205), k=0.035, pitch=-14)                               # épaule
    v.ell((0, 0.330, 0.480), (0.115, 0.120, 0.175), k=0.05)                                               # poitrail
    return v


def corps():
    v = tronc()
    m = taille(v, 74, 0.0105, robe, nuance=0.15, compact=0.25, doux=0.6)
    t = ensemble()
    r = Pelage(ou=lambda p, n: 1.0 if -0.22 < p.y < 0.40 and p.z > 0.50 + 0.65 * max(0.0, 0.10 - p.y) and n.z < 0.80 else 0.0,
               sens=lambda p: (0.05 * (1 if p.x > 0 else -1), -0.85, -0.42 - 0.35 * pas(0.70, 0.55, p.z)), long=0.200, large=0.100,
               couleur=lambda p: (mix(robe(p), NOIR, 0.32), mix(robe(p), DOS, 0.25)), leve=0.12, epais=0.14, deux_tons=0.15, pas=(0.42, 0.66), forme="lame", droit=True,
               courbure=0.05, desordre=0.13, enfonce=0.006, nuance=0.13)
    m.add(meches(v, r, nuage(v, 0.013), 3, t))
    m.add(soies(t, -0.37, 0.275, 0.062, 11, _haut))                                                       # la crête fait partie du corps : toujours présente
    return m


# ----------------------------------------------------------------------------- crête
def soies(vol, y0, y1, pas_y, graine, haut):
    """Rangs de soies plantées sur l'échine : trois lignes en quinconce, dressées au garrot, couchées vers la croupe."""
    rng = np.random.default_rng(graine)
    L = []
    y = y1
    k = 0
    while y >= y0:
        for x in ((0.0, 0.046) if k % 2 else (0.022, 0.070)):
            for s in ((1, -1) if x else (1,)):
                h = haut(y) * (1 - 4.5 * x) * (1 + rng.uniform(-0.16, 0.16))
                yy = y + rng.uniform(-0.008, 0.008)
                p, _ = vol.poser((s * x, yy, 1.05))
                l = 0.150 + 0.55 * haut(y) + rng.uniform(-0.012, 0.012)
                e = vol.poser((s * x * 1.25, yy - l, 1.05))[0]
                c = mix(SOIE, SOIE_C, 0.35 + 0.35 * rng.uniform(-1, 1))
                L.append((p, (e[0], yy - l, max(e[2], p[2] - 0.5 * l) + h), 0.088, (mix(c, NOIR, 0.40), mix(c, SOIE_C, 0.45))))
        y -= pas_y
        k += 1
    return touffe(vol, L, graine=graine, forme="lame", epais=0.20, deux_tons=0.17, enfonce=0.010)


_haut = courbe([(-0.46, 0.010), (-0.25, 0.012), (0.0, 0.050), (0.20, 0.100), (0.40, 0.090), (0.52, 0.045), (0.60, 0.018)])


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.230, 0.640), 0.200), ((0, 0.390, 0.620), 0.185), ((0, 0.500, 0.605), 0.150)], k=0, sx=0.80)
    v.chain([((0, 0.250, 0.790), 0.070), ((0, 0.400, 0.760), 0.066), ((0, 0.520, 0.705), 0.050)], k=0.05)     # nuque
    v.chain([((0, 0.360, 0.50), 0.130), ((0, 0.500, 0.505), 0.110)], k=0.05, sx=0.95)                         # gorge
    return v


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.04)
        _tout.ajoute(crane(), 0.03)
    return _tout


_tout = None


def pelt(p, n=None):
    return mix(robe(p), JOUE, 0.55 * pas(0.38, 0.56, p.y) * pas(0.42, 0.55, p.z))


def cou():
    v = encolure()
    m = taille(v, 40, 0.0105, pelt, nuance=0.12, doux=0.6)
    r = Pelage(ou=lambda p, n: 1.0 if 0.26 < p.y < 0.56 and n.z < 0.85 and not (p.y > 0.45 and p.z > 0.60) else 0.0, sens=lambda p: (0.08 * (1 if p.x > 0 else -1), -0.95, -0.40 - 0.4 * pas(0.6, 0.45, p.z)),
               long=0.170, large=0.088, couleur=lambda p: (mix(pelt(p), NOIR, 0.32), mix(pelt(p), DOS, 0.2)), leve=0.13, epais=0.15, deux_tons=0.15, pas=(0.42, 0.66),
               forme="lame", droit=True, courbure=0.05, desordre=0.13, nuance=0.13, enfonce=0.006)
    m.add(meches(v, r, nuage(v, 0.012), 5, ensemble()))
    m.add(soies(ensemble(), 0.30, 0.500, 0.060, 12, _haut))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0790, 0.6780, 0.6130)


def releve(m):
    """Redresse la hure (boutoir un peu plus haut et plus court) : même geste pour la tête et la mâchoire."""
    for p in m.v:
        t = max(0.0, p.y - 0.58)
        p.z += 0.13 * t
        p.y -= 0.35 * max(0.0, t - 0.10) * 0.25
    return m



OREILLE = (0.082, 0.530, 0.700)
_levre = courbe([(0.55, 0.445), (0.66, 0.428), (0.730, 0.412), (0.780, 0.385), (0.840, 0.342), (0.880, 0.324), (0.95, 0.318)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.555, 0.620), (0.112, 0.140, 0.140), k=0)                                                    # crâne
    v.chain([((0, 0.575, 0.670), 0.085), ((0, 0.700, 0.550), 0.072), ((0, 0.810, 0.435), 0.056), ((0, 0.880, 0.366), 0.049)], k=0.03, sx=0.95)   # hure en coin
    v.ell((0.074, 0.570, 0.525), (0.072, 0.120, 0.105), k=0.04)                                            # joue
    v.chain([((0.050, 0.660, 0.470), 0.062), ((0.034, 0.770, 0.405), 0.050), ((0.018, 0.855, 0.362), 0.040)], k=0.025)   # babines
    v.chain([((0.045, 0.706, 0.632), 0.016), ((0.084, 0.688, 0.633), 0.021), ((0.104, 0.640, 0.624), 0.016)], k=0.018)     # arcade
    v.cut_ell((0.095, 0.692, 0.600), (0.028, 0.026, 0.016), k=0.008, pitch=-25)                             # orbite
    v.plane((0, 0.76, 0.548), (0, 0.72, 0.69), k=0.015)
    v.plane((0, 0.900, 0.36), (0, 1, 0.05), k=0.008)
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.004)
    v.plane((0, 0.440, 0.60), (0, -1, 0), k=0.02)
    return v


def _zone(p, n):
    if p.y > 0.735 and p.z < lev(p.y) + 0.0028 or n.z < -0.92 and p.y > 0.60 and p.z < 0.45:
        return "noir"
    q, r = p.y - 0.672, p.z - 0.592
    if abs(p.x) > 0.045 and (q / 0.031) ** 2 + (r / 0.027) ** 2 < 1:
        return "orbite"
    if p.y > 0.842 + 0.10 * (0.44 - p.z) or (p.y > 0.74 and p.z < lev(p.y) + 0.030):
        return "groin"
    if abs(p.x) < 0.034 and p.z > 0.50:
        return "front"
    return "face"


def face(p, n):
    z = _zone(p, n)
    if z == "noir":
        return NOIR
    if z == "orbite" or z == "groin":
        return MASQUE if z == "groin" else mix(MASQUE, JOUE, 0.22)
    if z == "front":
        return mix(GRIS, JOUE, 0.4 + 0.5 * _al(p, 2))
    return mix(mix(JOUE, GRIS, pas(0.55, 0.68, p.z)), BRUN, 0.55 * pas(0.50, 0.42, p.z) * pas(0.74, 0.64, p.y) + 0.2 * max(0.0, _al(p, 5)))


def groin():
    """Boutoir : disque nu, bourrelet au bord, deux narines."""
    t = Volume()
    t.ell((0, 0.898, 0.356), (0.066, 0.030, 0.048), k=0)
    t.plane((0, 0.912, 0.358), (0, 1, 0.10), k=0.003)
    t.ell((0, 0.896, 0.394), (0.030, 0.020, 0.018), k=0.010)
    t.cut_ell((0.026, 0.920, 0.352), (0.0135, 0.020, 0.0155), k=0.002, roll=25)
    zone = lambda p, n: "trou" if ((abs(p.x) - 0.026) / 0.0145) ** 2 + ((p.z - 0.352) / 0.0165) ** 2 < 1 and p.y > 0.895 else "disque" if n.y > 0.80 else "bord"
    c = {"trou": NOIR, "disque": BOUTOIR, "bord": mix(BOUTOIR, MASQUE, 0.55)}
    return pose(taille(t, 48, 0.0030, lambda p, n: c[zone(p, n)], zone, doux=0.3, nuance=0.06))


def tete():
    v = crane()
    m = taille(v, 112, 0.0055, face, _zone, nuance=0.10, compact=0.20, doux=0.5)
    m.add(groin())
    dents = griffe((0.034, 0.800, 0.385), (0.034, 0.803, 0.360), 0.0065, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0))
    for x in (0.006, 0.017):
        dents.add(griffe((x, 0.862, 0.345), (x, 0.864, 0.318), 0.0050, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0)))
    m.add(dents.both())
    # poil de la face : mèches plates couchées vers l'arrière ; favoris en éventail, plus longs vers la ganache
    L = []
    for a, b, w, c in (((0.004, 0.590, 0.730), (0.004, 0.500, 0.862), 0.060, SOIE_C), ((0.010, 0.545, 0.745), (0.012, 0.420, 0.895), 0.070, mix(SOIE_C, SOIE, 0.6)), ((0.026, 0.560, 0.742), (0.030, 0.450, 0.872), 0.064, mix(SOIE_C, SOIE, 0.4)), ((0.108, 0.640, 0.560), (0.165, 0.500, 0.520), 0.062, JOUE), ((0.112, 0.650, 0.520), (0.170, 0.525, 0.445), 0.066, mix(JOUE, GRIS, 0.5)),
                       ((0.105, 0.670, 0.485), (0.150, 0.565, 0.390), 0.064, JOUE), ((0.095, 0.700, 0.460), (0.128, 0.615, 0.362), 0.058, mix(JOUE, GRIS, 0.4)),
                       ((0.075, 0.725, 0.440), (0.098, 0.655, 0.345), 0.052, JOUE), ((0.108, 0.585, 0.600), (0.160, 0.430, 0.585), 0.066, JOUE),
                       ((0.125, 0.590, 0.545), (0.178, 0.450, 0.485), 0.070, mix(JOUE, BRUN, 0.3)), ((0.125, 0.600, 0.490), (0.170, 0.485, 0.400), 0.070, mix(JOUE, BRUN, 0.4)),
                       ((0.110, 0.625, 0.450), (0.140, 0.540, 0.350), 0.066, mix(JOUE, BRUN, 0.4)), ((0.085, 0.655, 0.425), (0.100, 0.590, 0.330), 0.060, mix(JOUE, BRUN, 0.5)),
                       ((0.096, 0.712, 0.532), (0.130, 0.610, 0.490), 0.050, mix(JOUE, GRIS, 0.5)), ((0.012, 0.635, 0.705), (0.018, 0.500, 0.800), 0.056, mix(GRIS, SOIE_C, 0.5)), ((0.045, 0.600, 0.725), (0.052, 0.475, 0.800), 0.056, mix(GRIS, SOIE_C, 0.6)), ((0.040, 0.790, 0.500), (0.060, 0.690, 0.590), 0.040, mix(GRIS, JOUE, 0.3)), ((0.085, 0.760, 0.500), (0.112, 0.670, 0.440), 0.046, mix(JOUE, GRIS, 0.6)),
                       ((0.030, 0.735, 0.590), (0.045, 0.630, 0.690), 0.046, GRIS), ((0.064, 0.690, 0.648), (0.076, 0.612, 0.690), 0.046, mix(GRIS, JOUE, 0.5)),
                       ((0.022, 0.680, 0.650), (0.030, 0.565, 0.755), 0.052, mix(GRIS, SOIE_C, 0.3)), ((0.044, 0.650, 0.680), (0.052, 0.545, 0.745), 0.046, mix(GRIS, SOIE_C, 0.4))):
        for s in (1, -1):
            L.append(((s * a[0], a[1], a[2]), (s * b[0], b[1], b[2]), w, (mix(c, NOIR, 0.34), mix(c, GRIS, 0.25))))
    m.add(touffe(v, L, graine=6, forme="lame", epais=0.17, deux_tons=0.17, enfonce=0.007, desordre=0.09))
    return releve(m)


def defense():
    """Défense : grès ivoire qui sort de la babine, monte et se recourbe vers l'arrière."""
    pts = [((0.036, 0.806, 0.380), 0.0165), ((0.060, 0.820, 0.374), 0.0195), ((0.079, 0.830, 0.390), 0.0195), ((0.090, 0.832, 0.417), 0.0165), ((0.093, 0.822, 0.447), 0.0115), ((0.088, 0.803, 0.480), 0.0016)]
    ps = [np.array(p) for p, _ in pts]
    secs = []
    for i, (_, r) in enumerate(pts):                                                                       # sections calées sur l'axe y : pas de vrille quand l'arc se redresse
        ax = ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)]
        ax /= np.linalg.norm(ax)
        a = np.cross(ax, (0, 1, 0))
        a /= np.linalg.norm(a)
        b = np.cross(a, ax)
        secs.append([ps[i] + a * r * 0.85 * math.cos(math.tau * k / 8) + b * r * math.sin(math.tau * k / 8) for k in range(8)])
    return teinter(cage(secs, DUR), lambda p: mix(mix(IVOIRE, BOUTOIR, 0.45), IVOIRE, pas(0.375, 0.420, p.z)))


def bouche():
    v = Volume()
    v.chain([((0.062, 0.610, 0.425), 0.046), ((0.044, 0.735, 0.375), 0.044), ((0.020, 0.845, 0.318), 0.028)], k=0)
    v.chain([((0, 0.640, 0.410), 0.055), ((0, 0.840, 0.318), 0.028)], k=0.03)
    v.tranche(lambda p: _levre(p[..., 1]) + 0.003 - p[..., 2], k=0.003)
    zone = lambda p, n: "noir" if p.z > lev(p.y) - 0.0008 else "dessous"
    m = taille(v, 38, 0.0048, lambda p, n: NOIR if zone(p, n) == "noir" else mix(MASQUE, NOIR, 0.35), zone, doux=0.4)
    m.add(defense().both())
    L = [((s * x, y, lev(y) - 0.045), (s * x * 1.05, y - 0.045, lev(y) - 0.045 - h), w, (mix(BRUN, NOIR, 0.4), mix(BRUN, JOUE, 0.4)))
         for x, y, h, w in ((0.022, 0.800, 0.022, 0.030), (0.040, 0.755, 0.028, 0.036), (0.016, 0.740, 0.030, 0.036), (0.058, 0.700, 0.034, 0.042), (0.025, 0.680, 0.036, 0.042)) for s in (1, -1)]
    m.add(touffe(v, L, graine=2, forme="lame", epais=0.16, enfonce=0.004))
    d = Geo()
    for x in (0.005, 0.014):
        d.add(griffe((x, 0.835, 0.322), (x, 0.842, 0.338), 0.0042, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0)))
    m.add(d.both())
    return releve(m)


def yeux():
    k = 0.92
    dehors = [(0.0250, -0.0140), (0.0160, -0.0045), (0.0080, 0.0060), (-0.0020, 0.0110), (-0.0120, 0.0100), (-0.0240, 0.0045),
              (-0.0150, -0.0070), (-0.0060, -0.0115), (0.0040, -0.0125), (0.0150, -0.0130)]
    dedans = [(0.0125, -0.0060), (0.0100, -0.0020), (0.0060, 0.0030), (-0.0010, 0.0058), (-0.0080, 0.0050), (-0.0125, 0.0008),
              (-0.0098, -0.0050), (-0.0040, -0.0082), (0.0025, -0.0090), (0.0085, -0.0080)]
    return oeil(0.0175 * k, [(a * k, b * k) for a, b in dehors], [(a * k, b * k) for a, b in dedans], srgb("#a4622c"), srgb("#4a2814"), NOIR, prof=0.0050, pupille=15)


def oreilles():
    """Cornet dressé, large à la base, pointu, bord velu : l'ouverture regarde devant et dehors."""
    b, bout = np.array((0.090, 0.520, 0.680)), np.array((0.178, 0.455, 0.846))
    ouvre = np.array((0.50, 0.86, 0.0))
    ouvre /= np.linalg.norm(ouvre)
    ax = (bout - b) / np.linalg.norm(bout - b)
    cote = np.cross(ouvre, ax)
    cote /= np.linalg.norm(cote)
    if cote[0] < 0:
        cote = -cote
    secs = []
    for t, w, pr, e, dec in ((-0.12, 0.034, 0.030, 0.006, 0.0), (0.05, 0.062, 0.046, 0.009, 0.008), (0.28, 0.082, 0.050, 0.009, 0.016), (0.52, 0.078, 0.040, 0.008, 0.018), (0.75, 0.054, 0.023, 0.007, 0.008),
                              (0.91, 0.019, 0.008, 0.004, -0.004), (1.0, 0.003, 0.002, 0.001, -0.008)):
        c = b + (bout - b) * t + cote * dec
        P = lambda u, d: tuple(c + cote * u * w + ouvre * d)
        secs.append([P(1.0, 0.0), P(0.72, -pr * 0.70), P(0.20, -pr), P(-0.45, -pr * 0.90), P(-1.0, 0.0), P(-1.0 + 1.4 * e / w, e * 0.5), P(-0.35, -pr + 1.8 * e), P(0.35, -pr + 1.8 * e), P(1.0 - 1.4 * e / w, e * 0.5)])
    m = cage(secs)
    dehors, bord = mix(OREILLE_C, DOS, 0.35), mix(OREILLE_C, DOS, 0.55)
    pans = [dehors, mix(dehors, OREILLE_C, 0.4), dehors, mix(dehors, OREILLE_C, 0.4), bord, mix(OREILLE_C, NOIR, 0.30), mix(OREILLE_C, NOIR, 0.65), mix(OREILLE_C, NOIR, 0.45), bord]
    q = 2 * len(pans)
    for k in range(len(m.f)):
        m.fc[k] = pans[(k // 2) % len(pans)] if k < q * (len(secs) - 1) else bord
    v = Volume(sym=False)                                                                                  # poils du bord
    v.ell(tuple(b), (0.02, 0.02, 0.02), k=0)
    for t, w, u, L in ((0.10, 0.064, 1, 0.050), (0.32, 0.082, 1, 0.048), (0.54, 0.077, 1, 0.042)):
        c = b + (bout - b) * t + cote * (0.010 + u * w * 0.92)
        m.add(meche(v, c, cote * u * 0.55 - ax * 0.45 - ouvre * 0.2, L, 0.024, leve=0.0, epais=0.2, forme="lame", droit=True, c0=OREILLE_C, c1=DOS, n=ouvre, enfonce=0.0))
    return m


# ----------------------------------------------------------------------------- pattes
def _pied(cx, cy, tz):
    """Pied fourchu : deux onglons, deux gardes à l'arrière."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.004), 0.036), ((cx, cy + 0.012, 0.060), 0.040)], k=0)
    v.ell((cx, cy + 0.024, 0.052), (0.042, 0.040, 0.026), k=0.015)
    m = taille(v, 24, 0.0040, lambda p, n: PATTE, doux=0.3, nuance=0.10)
    for s in (1, -1):
        o = Volume(sym=False)
        o.chain([((cx + s * 0.024, cy + 0.008, 0.038), 0.030), ((cx + s * 0.026, cy + 0.036, 0.034), 0.029), ((cx + s * 0.022, cy + 0.074, 0.010), 0.013)], k=0)
        o.plane((0, 0, 0.0015), (0, 0, -1), k=0.001)
        o.plane((cx + s * 0.0035, 0, 0), (-s, 0, 0), k=0.001)
        o.plane((cx, cy + 0.038, 0.062), (0, 0.72, 0.69), k=0.002)
        m.add(taille(o, 14, 0.0032, lambda p, n: mix(SABOT, NOIR, 0.35 * pas(0.05, 0.0, p.z)), doux=0.1, nuance=0.12))
        m.add(griffe((cx + s * 0.022, cy - 0.022, 0.056), (cx + s * 0.029, cy - 0.040, 0.012), 0.0125, plat=0.8, courbe_=0.2, col=mix(PATTE, NOIR, 0.4), haut=(0, -1, 0)))
    return m


def _franges(vol, ou, graine, long=0.10, large=0.052):
    r = Pelage(ou=ou, sens=(0, -0.35, -1), long=long, large=large, couleur=lambda p: (mix(jambe(p), NOIR, 0.32), mix(jambe(p), FLANC, 0.40)), leve=0.14, epais=0.15,
               deux_tons=0.15, pas=(0.44, 0.70), forme="lame", droit=True, courbure=0.04, desordre=0.10, nuance=0.12, enfonce=0.005)
    return meches(vol, r, nuage(vol, 0.010), graine)


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.016, 0.235, 0.500), (0.062, 0.120, 0.165), k=0, pitch=-14)
    u.ell((x - 0.002, 0.185, 0.415), (0.056, 0.085, 0.105), k=0.03, pitch=-8)
    u.chain([((x, 0.265, 0.450), 0.066), ((x, 0.215, 0.330), 0.060)], k=0.03)
    haut = taille(u, 32, 0.0080, robe, nuance=0.14)
    haut.add(_franges(u, lambda p, n: 1.0 if 0.32 < p.z < 0.52 and n.x > -0.2 else 0.0, 7, 0.115, 0.060))
    b = Volume(sym=False)
    b.chain([((x, 0.205, 0.345), 0.068), ((x, 0.230, 0.270), 0.060), ((x, 0.268, 0.175), 0.049), ((x, 0.280, 0.140), 0.048), ((x, 0.300, 0.075), 0.042)], k=0, sx=0.92)
    b.ell((x, 0.284, 0.160), (0.046, 0.052, 0.060), k=0.03)                                                 # carpe
    b.chain([((x, 0.150, 0.335), 0.030), ((x, 0.195, 0.240), 0.026), ((x, 0.252, 0.150), 0.018)], k=0.02)
    bas = taille(b, 58, 0.0060, jambe, nuance=0.13, compact=0.12, doux=0.3)
    bas.add(_franges(b, lambda p, n: 1.0 if n.y < 0.1 and 0.22 < p.z < 0.36 else 0.0, 8))
    return haut, bas, _pied(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.010, -0.350, 0.475), (0.066, 0.145, 0.150), k=0, pitch=12)
    u.chain([((x + 0.002, -0.275, 0.490), 0.060), ((x + 0.004, -0.270, 0.350), 0.058)], k=0.04)
    u.chain([((x, -0.430, 0.490), 0.062), ((x, -0.390, 0.350), 0.058)], k=0.04)
    haut = taille(u, 32, 0.0085, robe, nuance=0.15)
    b = Volume(sym=False)
    b.chain([((x + 0.002, -0.300, 0.355), 0.076), ((x, -0.355, 0.310), 0.068), ((x, -0.408, 0.265), 0.056), ((x, -0.434, 0.240), 0.050)], k=0, sx=0.80)
    b.chain([((x, -0.385, 0.335), 0.040), ((x, -0.440, 0.290), 0.024), ((x, -0.474, 0.262), 0.018)], k=0.022)
    b.chain([((x, -0.440, 0.245), 0.050), ((x, -0.428, 0.160), 0.045), ((x, -0.405, 0.075), 0.043)], k=0.014, sx=0.95)
    bas = taille(b, 56, 0.0060, jambe, nuance=0.13, compact=0.12, doux=0.3)
    return haut, bas, _pied(x, CHEVILLE[1], CHEVILLE[2])


# ----------------------------------------------------------------------------- queue
def queue():
    pts = [((0, -0.490, 0.640), 0.040), ((0, -0.560, 0.590), 0.030), ((0, -0.598, 0.525), 0.026), ((0, -0.618, 0.460), 0.024), ((0, -0.628, 0.405), 0.021), ((0, -0.632, 0.360), 0.017)]
    segs = []
    c = (mix(DOS, NOIR, 0.40), mix(DOS, SOIE_C, 0.4))
    v = Volume(sym=False)
    v.chain(pts, k=0)
    for a, b, k in ((0, 3, 12), (2, 5, 10), (4, 6, 8)):
        s = Volume()
        s.chain(pts[a:b], k=0)
        segs.append(taille(s, k, 0.0042, lambda p, n: DOS, nuance=0.12, doux=0.2))
    def poils(L):
        return touffe(v, [(p, q, w, c) for p, q, w in L], graine=4, forme="lame", epais=0.20, enfonce=0.006)
    segs[0].add(poils([((0.014 * s, -0.560, 0.60), (0.018 * s, -0.640, 0.465), 0.056) for s in (1, -1)]))
    segs[1].add(poils([((0.012 * s, -0.608, 0.52), (0.018 * s, -0.658, 0.380), 0.056) for s in (1, -1)]))
    segs[2].add(poils([((0.012 * s, -0.630 + d, 0.42), (0.008 * s, -0.650 + d, 0.270 + 0.03 * s), 0.054) for s in (1, -1) for d in (0.008, -0.008)]))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=30, roll=8)
    veut = lambda t: not seulement or t in seulement
    DOS_A = (0, 0, 0.840)
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS_A), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")],
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.040, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.040, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
