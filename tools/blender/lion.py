"""Lion : modèle définitif, d'après l'artwork 11 (en haut à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : croupe 1,00 m, garrot 1,03, sommet de la crinière 1,41, truffe (y 0,95 ; z 1,04), œil (0,80 ; 1,145).
"""
import math

import numpy as np

from atelier import *

A = "lion"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#1c1614")
DOS = srgb("#b58455")         # échine, croupe
FAUVE = srgb("#a1724a")       # flancs
OMBRE = srgb("#8d6039")       # bas des flancs, creux
PATTE = srgb("#c18d58")
PIED = srgb("#d3a873")
VENTRE = srgb("#b3966b")
OR = srgb("#926440")          # crinière : couronne du visage
OR_CLAIR = srgb("#aa7a4c")
BRUN = srgb("#644838")        # milieu
SOMBRE = srgb("#44342e")      # étages du dehors
FACE = srgb("#bb895b")
FACE_CLAIRE = srgb("#d9a874")
FACE_OMBRE = srgb("#93683f")
BLANC = srgb("#dcc6a6")
TRUFFE = srgb("#4a332d")
IVOIRE = srgb("#d6c8a6")

HANCHE, GENOU, CHEVILLE = (0.125, -0.45, 0.80), (0.125, -0.375, 0.53), (0.125, -0.640, 0.140)
EPAULE, COUDE, POIGNET = (0.140, 0.34, 0.78), (0.140, 0.225, 0.545), (0.140, 0.345, 0.150)
COU, TETE, QUEUE, CORPS = (0, 0.38, 0.86), (0, 0.63, 1.08), (0, -0.665, 0.895), (0, 0, 0.80)
MACHOIRE = (0, 0.730, 0.985)
Q2, Q3 = (0, -0.885, 0.62), (0, -1.02, 0.345)


def _al(p, g):
    """Variation douce de -1 à 1, attachée à la position : deux pièces voisines donnent la même couleur au même endroit."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(17 * p.y + 11 * p.z + a) * math.cos(13 * p.z - 12 * x + 2.1 * a) + math.sin(29 * p.y - 23 * p.z + 3.3 * a + 17 * x))


_ventre = courbe([(-0.60, 0.40), (-0.42, 0.60), (-0.32, 0.655), (-0.05, 0.545), (0.12, 0.49), (0.40, 0.48)])


def robe(p, n=None):
    z = p.z + 0.03 * _al(p, 3)
    c = mix(FAUVE, DOS, pas(0.86, 0.96, z))
    c = mix(c, OMBRE, 0.75 * pas(0.74, 0.60, z) * pas(-0.42, -0.28, p.y) * pas(0.30, 0.18, p.y))
    if z < _ventre(p.y):
        c = mix(c, VENTRE, 0.9 * pas(-0.50, -0.40, p.y))
    c = mix(c, PATTE, pas(-0.60, -0.70, p.y) * 0.7)
    c = mix(c, PATTE, pas(0.70, 0.50, z) * max(pas(-0.36, -0.44, p.y), pas(0.14, 0.20, p.y)))      # membres : plus clairs vers le bas
    return c


def jambe(p, n=None):
    return mix(mix(PATTE, robe(p), pas(0.40, 0.60, p.z)), PIED, 0.8 * pas(0.34, 0.12, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.17, 0.725), (0.172, 0.38, 0.275), k=0, pitch=4)                                          # cage
    v.chain([((0, 0.05, 0.655), 0.185), ((0, -0.20, 0.735), 0.150), ((0, -0.42, 0.780), 0.150)], k=0.10, sx=0.93)   # ventre
    v.chain([((0, 0.40, 0.925), 0.110), ((0, 0.10, 0.905), 0.095), ((0, -0.20, 0.895), 0.092), ((0, -0.44, 0.905), 0.097),
             ((0, -0.62, 0.865), 0.080)], k=0.07)                                                       # échine
    v.ell((0, 0.46, 0.72), (0.140, 0.145, 0.200), k=0.08)                                               # poitrail
    v.ell((0.110, 0.32, 0.80), (0.090, 0.145, 0.215), k=0.035, pitch=-18)                              # épaule
    v.ell((0.088, -0.47, 0.800), (0.098, 0.215, 0.180), k=0.05, pitch=14)                              # croupe
    v.cut_ell((0.235, -0.215, 0.815), (0.080, 0.10, 0.15), k=0.05, pitch=20)                            # creux du flanc
    return v


def corps():
    return taille(tronc(), 96, 0.0125, robe, nuance=0.15, compact=0.35)


# ----------------------------------------------------------------------------- cou et crinière
FOYER = np.array((0, 0.76, 1.09))       # centre du visage : la crinière en rayonne


def encolure():
    v = Volume()
    v.chain([((0, 0.06, 0.930), 0.110), ((0, 0.23, 1.030), 0.195), ((0, 0.42, 1.115), 0.225), ((0, 0.560, 1.150), 0.180)], k=0, sx=0.96)
    v.chain([((0, 0.52, 1.02), 0.180), ((0, 0.585, 0.82), 0.172), ((0, 0.52, 0.64), 0.150), ((0, 0.44, 0.52), 0.095)], k=0.08, sx=1.0)
    v.plane((0, 0.690, 1.10), (0, 1, 0.12), k=0.03)
    v.ell((0.12, 0.42, 0.86), (0.13, 0.19, 0.22), k=0.08)
    return v


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.05)
        _tout.ajoute(crane(), 0.03)
    return _tout


_tout = None


def sens(p):
    """Les lames partent du visage, filent vers l'arrière sur la nuque et retombent sur les flancs et le poitrail."""
    r = np.array((p.x, p.y, p.z)) - FOYER
    r = r / max(np.linalg.norm(r), 1e-6)
    haut = pas(1.08, 1.28, p.z)
    return 0.8 * r + np.array((0.0, -0.75 * haut - 0.10 * (1 - haut), -1.25 * (1 - haut) - 0.05))


def eloigne(p):
    """Rang dans la crinière : 0 contre le visage, 1 au bord du dehors."""
    d = np.array((p.x * 1.1, (p.y - FOYER[1]) * 0.95, (p.z - FOYER[2]) * (0.80 if p.z < FOYER[2] else 0.9)))
    return float(np.linalg.norm(d))


def ton(p):
    e = eloigne(p) + 0.035 * _al(p, 5)
    c = OR if e < 0.225 else BRUN if e < 0.375 else SOMBRE
    if p.z > 1.20:
        c = mix(c, BRUN, 0.55 if e < 0.40 else 0.35)
    v = 1 + 0.10 * _al(p, 8)
    c = tuple(x * v for x in c)
    return mix((0, 0, 0), c, 0.62), mix(c, OR_CLAIR if e < 0.225 else (1, 0.8, 0.65), 0.05)


def cou():
    v = encolure()
    m = taille(v, 40, 0.016, lambda p, n: mix((0, 0, 0), ton(p)[1], 0.75))
    t = ensemble()
    zone = Volume()                                  # la crinière déborde sur l'épaule et le poitrail
    zone.ajoute(encolure())
    bas = courbe([(0.00, 1.06), (0.12, 0.95), (0.22, 0.80), (0.34, 0.62), (0.44, 0.52), (0.60, 0.50)])
    pts = nuage(t, 0.016)
    r = Pelage(ou=lambda p, n: 1.0 if p.z > bas(p.y) and p.y > 0.00 and eloigne(p) > 0.17 and not (p.y > 0.67 and p.z > 0.93) else 0.0,
               sens=sens, long=lambda p: 0.205 + 0.075 * pas(0.18, 0.42, eloigne(p)), large=lambda p: 0.100 + 0.034 * pas(0.18, 0.40, eloigne(p)),
               couleur=ton, leve=0.19, epais=0.23, deux_tons=0.20, pas=(0.36, 0.60), forme="lame", droit=True, courbure=0.05,
               desordre=0.10, enfonce=0.012, nuance=0.10)
    m.add(meches(v, r, pts, 3, t))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0700, 0.806, 1.1420)
OREILLE = (0.128, 0.640, 1.185)

# Fente de la bouche : basse à la commissure, elle remonte en pointe sous la truffe.
_levre = courbe([(0.70, 0.975), (0.80, 0.952), (0.835, 0.944), (0.870, 0.944), (0.905, 0.957), (0.935, 0.974), (1.0, 0.985)])


def lev(y):
    return float(_levre(y))


# Derrière la commissure, la joue descend et couvre la mâchoire : pas de jour sur le côté.
_babine = courbe([(0.70, 0.900), (0.805, 0.915), (0.828, 0.944), (0.870, 0.944), (0.905, 0.957), (0.935, 0.974), (1.0, 0.985)])


def crane():
    v = Volume()
    v.ell((0, 0.690, 1.125), (0.122, 0.135, 0.120), k=0)                                                 # crâne
    v.chain([((0.030, 0.735, 1.190), 0.058), ((0.032, 0.798, 1.152), 0.044)], k=0.03)                   # front
    v.chain([((0, 0.790, 1.150), 0.050), ((0, 0.860, 1.100), 0.048), ((0, 0.918, 1.060), 0.037)], k=0.03, sx=1.10)  # chanfrein large
    v.ell((0.080, 0.760, 1.065), (0.050, 0.075, 0.062), k=0.035)                                        # pommette
    v.ell((0.070, 0.705, 1.010), (0.062, 0.090, 0.075), k=0.04)                                         # joue
    v.ell((0.036, 0.888, 1.004), (0.043, 0.058, 0.050), k=0.018, pitch=8)                               # babine
    v.ell((0.040, 0.822, 0.992), (0.045, 0.062, 0.056), k=0.020)                                        # commissure : la joue couvre la mâchoire
    v.chain([((0.030, 0.832, 1.176), 0.016), ((0.066, 0.822, 1.172), 0.017), ((0.098, 0.780, 1.158), 0.014)], k=0.016)     # arcade
    v.chain([((0.050, 0.838, 1.112), 0.014), ((0.082, 0.808, 1.112), 0.014), ((0.104, 0.770, 1.122), 0.012)], k=0.018)     # paupière du bas
    v.cut_ell((0.086, 0.822, 1.142), (0.034, 0.036, 0.0145), k=0.008, pitch=-14)                         # orbite
    v.cut_ell((0.052, 0.862, 1.112), (0.016, 0.034, 0.016), k=0.014, pitch=-35)                          # larmier
    v.plane((0, 0.88, 1.120), (0, 0.55, 0.85), k=0.012)                                                  # dessus du nez, plat
    v.plane((0, 0.953, 1.02), (0, 1, 0.10), k=0.012)                                                     # bout du museau
    v.cut_chain([((0, 0.957, 1.012), 0.004), ((0, 0.952, 0.965), 0.004)], k=0.004)                       # philtrum
    v.tranche(lambda p: p[..., 2] - _babine(p[..., 1]), k=0.004)
    v.plane((0, 0.58, 1.10), (0, -1, 0), k=0.02)
    return v


def _zone_face(p, n):
    x = abs(p.x)
    if p.y > 0.822 and p.z < lev(p.y) + 0.0042 or n.z < -0.92 and p.y > 0.82 and p.z < 1.0:
        return "noir"
    if x < 0.0032 and p.y > 0.93 and p.z < 1.02:
        return "noir"
    # babine blanche : limitée en haut par une ligne qui descend de la truffe vers la commissure
    if p.y > 0.815 and p.z < 1.030 - 0.42 * (0.935 - p.y) + 0.04 * (x - 0.03):
        return "blanc"
    q = Vector((x - 0.074, p.y - 0.815, p.z - 1.142))
    a, b = q.y * 0.97 + q.z * 0.24, q.z * 0.97 - q.y * 0.24
    if (a / 0.043) ** 2 + (b / 0.0215) ** 2 < 1 and x > 0.035:
        return "contour" if b < 0.004 else "paupiere"
    if 0.034 < x < 0.041 and 1.168 < p.z < 1.205 and p.y > 0.77:
        return "ride"
    if 0.041 <= x < 0.078 and 1.158 < p.z < 1.184 and p.y > 0.79:
        return "sourcil"
    if x < 0.028 + 0.10 * max(0.0, 0.90 - p.y) and p.y > 0.80:
        return "nez"
    if x < 0.040 and p.z > 1.19:
        return "front"
    return "face"


def face(p, n):
    z = _zone_face(p, n)
    if z == "noir":
        return NOIR
    if z == "blanc":
        return mix(BLANC, FACE_CLAIRE, 0.55 * pas(0.985, 1.015, p.z))
    if z == "contour":
        return mix(BLANC, FACE_CLAIRE, 0.35)
    if z == "paupiere":
        return FACE_OMBRE
    if z == "ride":
        return mix(OMBRE, SOMBRE, 0.35)
    if z == "sourcil":
        return FACE_CLAIRE
    if z == "nez":
        return mix(FACE_CLAIRE, FACE, 0.45 + 0.4 * _al(p, 2))
    if z == "front":
        return mix(FACE, OMBRE, 0.45)
    c = mix(FACE, FACE_OMBRE, 0.75 * pas(1.09, 1.03, p.z) * pas(0.86, 0.80, p.y))
    c = mix(c, FACE_CLAIRE, 0.6 * pas(1.17, 1.21, p.z))
    return mix(c, FACE_OMBRE, 0.35 * max(0.0, _al(p, 12)))


def truffe():
    t = Volume()
    t.chain([((0.016, 0.944, 1.046), 0.021), ((0.034, 0.932, 1.050), 0.014)], k=0)
    t.chain([((0, 0.948, 1.036), 0.022), ((0, 0.953, 1.005), 0.009)], k=0.012)
    t.plane((0, 0.95, 1.0610), (0, 0.30, 1), k=0.004)
    t.cut_ell((0.026, 0.961, 1.036), (0.0120, 0.014, 0.0080), k=0.003, roll=-18, yaw=-35)
    return pose(taille(t, 34, 0.0022, lambda p, n: mix(NOIR, TRUFFE, pas(1.025, 1.045, p.z)) if n.z < 0.6 else mix(TRUFFE, BLANC, 0.12), doux=0.3))


def tete():
    v = crane()
    m = taille(v, 135, 0.0055, face, _zone_face, nuance=0.085, compact=0.22, doux=0.6)
    m.add(truffe())
    dents = griffe((0.030, 0.918, 0.965), (0.031, 0.920, 0.922), 0.0088, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0))
    for y in (0.875, 0.850):
        dents.add(griffe((0.036, y, 0.955), (0.034, y, 0.932), 0.008, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0), plat=0.5))
    for x in (0.006, 0.0165):
        dents.add(griffe((x, 0.928, 0.965), (x, 0.929, 0.947), 0.0052, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0)))
    m.add(dents.both())
    vib = Geo()                                                                                          # vibrisses
    for a, b, h in ((0.905, 1.004, 0.012), (0.890, 0.993, -0.012), (0.880, 0.982, -0.040)):
        p0 = np.array((0.072, a, b))
        vib.add(lisere([p0, p0 + (0.055, -0.020, h * 0.6), p0 + (0.105, -0.060, h * 0.6 - 0.030)], [0.0016, 0.0013, 0.0004], srgb("#e6dcc8"), n=3))
    m.add(vib.both())
    # couronne du visage : lames d'or posées à la main, du front au menton, sur deux rangs
    t = ensemble()
    rangs = []
    c1 = lambda k, b=OR: (mix((0, 0, 0), b, 0.66 * k), tuple(x * k for x in mix(b, OR_CLAIR, 0.35)))
    #        racine (x, y, z)        pointe (x, y, z)        largeur  clarté
    for a, b, w, k in (
            # contre la joue, de la tempe au menton
            ((0.104, 0.752, 1.195), (0.170, 0.672, 1.165), 0.052, 1.12), ((0.118, 0.745, 1.150), (0.178, 0.680, 1.020), 0.070, 1.08), ((0.120, 0.752, 1.095), (0.172, 0.705, 0.930), 0.078, 1.14),
            ((0.112, 0.762, 1.040), (0.152, 0.728, 0.860), 0.080, 1.0), ((0.096, 0.768, 0.995), (0.125, 0.750, 0.805), 0.080, 1.08), ((0.070, 0.775, 0.960), (0.088, 0.780, 0.770), 0.078, 0.96),
            ((0.026, 0.780, 0.940), (0.032, 0.812, 0.750), 0.080, 0.90),
            # deuxième rang, qui dépasse sous le premier
            ((0.130, 0.700, 1.170), (0.215, 0.590, 1.045), 0.090, 0.92), ((0.138, 0.700, 1.105), (0.222, 0.620, 0.910), 0.098, 0.98), ((0.136, 0.712, 1.035), (0.205, 0.655, 0.820), 0.100, 0.90),
            ((0.122, 0.722, 0.965), (0.172, 0.695, 0.735), 0.100, 0.95), ((0.090, 0.735, 0.920), (0.122, 0.735, 0.685), 0.098, 0.86), ((0.040, 0.740, 0.900), (0.052, 0.785, 0.665), 0.098, 0.84)):
        for s in (1, -1):
            rangs.append(((s * a[0], a[1], a[2]), (s * b[0], b[1], b[2]), w, c1(k)))
    m.add(touffe(v, rangs, graine=4, forme="lame", epais=0.23, enfonce=0.012, deux_tons=0.18))
    # toupet : des lames brunes et or qui se dressent sur le front et filent en arrière
    haut = []
    for a, b, w, k, col in (((0.000, 0.785, 1.205), (0.000, 0.640, 1.340), 0.100, 1.0, mix(OR, BRUN, 0.75)), ((0.042, 0.778, 1.208), (0.074, 0.605, 1.300), 0.092, 1.05, mix(OR, BRUN, 0.35)),
                            ((0.078, 0.755, 1.200), (0.135, 0.605, 1.245), 0.085, 1.08, OR), ((0.022, 0.735, 1.235), (0.036, 0.500, 1.385), 0.120, 1.0, BRUN),
                            ((0.066, 0.715, 1.225), (0.115, 0.485, 1.325), 0.115, 1.0, mix(OR, BRUN, 0.7)), ((0.098, 0.690, 1.200), (0.185, 0.480, 1.230), 0.105, 1.0, mix(OR, BRUN, 0.4)),
                            ((0.020, 0.680, 1.240), (0.030, 0.440, 1.405), 0.125, 0.95, BRUN), ((0.070, 0.665, 1.225), (0.115, 0.420, 1.350), 0.120, 0.95, BRUN)):
        for s in ((1, -1) if a[0] > 0 else (1,)):
            haut.append(((s * a[0], a[1], a[2]), (s * b[0], b[1], b[2]), w, c1(k, col)))
    m.add(touffe(v, haut, graine=5, forme="lame", epais=0.23, enfonce=0.012, deux_tons=0.18))
    return m


def bouche():
    v = Volume()
    v.chain([((0.048, 0.740, 0.985), 0.034), ((0.034, 0.825, 0.940), 0.035), ((0.022, 0.905, 0.942), 0.036)], k=0)
    v.ell((0, 0.906, 0.930), (0.037, 0.039, 0.044), k=0.015)                                              # menton
    v.chain([((0, 0.78, 0.950), 0.040), ((0, 0.89, 0.930), 0.036)], k=0.03)
    v.tranche(lambda p: _levre(p[..., 1]) + 0.0035 - p[..., 2], k=0.003)
    zone = lambda p, n: "noir" if p.z > lev(p.y) - 0.0055 else "menton" if p.y > 0.845 else "gorge"
    m = taille(v, 48, 0.0050, lambda p, n: {"noir": NOIR, "menton": BLANC, "gorge": mix(BLANC, OR, 0.6)}[zone(p, n)], zone, doux=0.3)
    # barbiche : courtes mèches blanches sous le menton
    b = []
    for x, y, dz, w in ((0.012, 0.938, -0.056, 0.042), (0.034, 0.922, -0.050, 0.042), (0.044, 0.892, -0.040, 0.044), (0.016, 0.905, -0.062, 0.050), (0.026, 0.872, -0.044, 0.050)):
        for s in (1, -1):
            b.append(((s * x, y, 0.925), (s * x * 0.80, y - 0.006, 0.925 + 0.80 * dz), w, (mix(BLANC, OR, 0.12), mix(BLANC, OR, 0.22))))
    m.add(touffe(v, b, graine=2, forme="lame", epais=0.14, enfonce=0.004))
    dents = griffe((0.0225, 0.904, 0.948), (0.0230, 0.912, 0.986), 0.0080, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0))
    for x in (0.005, 0.0135):
        dents.add(griffe((x, 0.912, 0.955), (x, 0.913, 0.966), 0.0045, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0)))
    m.add(dents.both())
    return m


def yeux():
    k = 1.35
    dehors = [(0.0290, -0.0185), (0.0170, -0.0060), (0.0080, 0.0046), (-0.0020, 0.0100), (-0.0120, 0.0095), (-0.0260, 0.0070),
              (-0.0150, -0.0040), (-0.0060, -0.0092), (0.0040, -0.0110), (0.0150, -0.0130)]
    dedans = [(0.0130, -0.0064), (0.0100, -0.0026), (0.0060, 0.0016), (-0.0010, 0.0044), (-0.0078, 0.0044), (-0.0130, 0.0018),
              (-0.0098, -0.0040), (-0.0040, -0.0072), (0.0025, -0.0082), (0.0085, -0.0072)]
    return oeil(0.0175 * k, [(a * k, b * k) for a, b in dehors], [(a * k, b * k) for a, b in dedans], srgb("#e8a62c"), srgb("#8f5a14"), NOIR, prof=0.0062)


def oreilles():
    v = Volume(sym=False)
    c = Vector(OREILLE)
    v.ell(c + Vector((0.012, 0, 0.035)), (0.060, 0.026, 0.066), k=0, yaw=-28, roll=-22)
    v.cut_ell(c + Vector((0.012 + 0.014, 0.030, 0.034)), (0.047, 0.032, 0.052), k=0.006, yaw=-28, roll=-22)
    dedans = lambda p, n: "dedans" if (Vector(p) - c - Vector((0.026, 0.030, 0.034))).length < 0.052 and n.y > 0.1 and p.y < c.y + 0.012 else "dehors"
    m = taille(v, 46, 0.0042, lambda p, n: mix(NOIR, OMBRE, 0.35) if dedans(p, n) == "dedans" else mix(OR, OR_CLAIR, 0.4), dedans, doux=0.2)
    m.add(touffe(v, [(c + Vector((-0.030, 0.012, 0.020)), c + Vector((0.030, 0.038, 0.045)), 0.034, OR), (c + Vector((-0.026, 0.014, 0.000)), c + Vector((0.040, 0.040, 0.010)), 0.036, OR_CLAIR)],
                 forme="lame", epais=0.12, enfonce=0.004))
    return m


# ----------------------------------------------------------------------------- pattes
def _patte(cx, cy, tz, k=1.0):
    """Patte ronde à quatre doigts, griffes à demi rentrées. (cx, cy) : aplomb de la cheville ; tz : sa hauteur."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.015), 0.056 * k), ((cx, cy + 0.015, 0.085), 0.060 * k)], k=0)
    v.ell((cx, cy + 0.030, 0.052), (0.070 * k, 0.080, 0.054), k=0.03)
    doigts = [(-0.058 * k, 0.092, 0.025), (-0.0205 * k, 0.128, 0.028), (0.0205 * k, 0.128, 0.028), (0.058 * k, 0.092, 0.025)]
    for dx, dy, r in doigts:
        v.chain([((cx + dx * 0.80, cy + 0.040, 0.080), r * 0.85), ((cx + dx, cy + dy - 0.035, 0.066), r * 1.10), ((cx + dx * 1.03, cy + dy, 0.034), r * 1.05)], k=0.002, sx=0.86)
    v.plane((0, 0, 0.002), (0, 0, -1), k=0.002)
    zone = lambda p, n: "sol" if p.z < 0.006 else "dessus"
    m = taille(v, 105, 0.0042, lambda p, n: NOIR if p.z < 0.006 else mix(PIED, PATTE, 0.35 * pas(0.10, 0.16, p.z)), zone, doux=0.15, nuance=0.09, compact=0.35)
    m.add(fentes(v, [[(cx + f, cy + y, 0.092), (cx + f, cy + y + 0.035, 0.066), (cx + f, cy + y + 0.050, 0.030), (cx + f, cy + y + 0.050, 0.006)]
                     for f, y in ((-0.0393 * k, 0.045), (0.0, 0.066), (0.0393 * k, 0.045))], 0.0045, mix(NOIR, OMBRE, 0.35)))
    for dx, dy, r in doigts:
        b = (cx + dx * 1.03, cy + dy + r * 0.80, 0.036)
        m.add(griffe(b, (b[0] + dx * 0.02, b[1] + 0.016, 0.006), 0.013, plat=0.50, courbe_=0.55, col=srgb("#4a3a30")))
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.012, 0.310, 0.780), (0.078, 0.140, 0.190), k=0, pitch=-18)
    u.ell((x + 0.004, 0.245, 0.660), (0.070, 0.105, 0.135), k=0.05, pitch=-8)                              # triceps
    u.chain([((x, 0.350, 0.74), 0.085), ((x, 0.270, 0.55), 0.078)], k=0.05)
    u.chain([((x + 0.005, 0.190, 0.60), 0.045), ((x + 0.006, 0.150, 0.555), 0.034)], k=0.03)                # coude
    haut = taille(u, 40, 0.0095, lambda p, n: mix(robe(p), PATTE, pas(0.72, 0.55, p.z)), nuance=0.13)
    b = Volume(sym=False)
    b.chain([((x, 0.255, 0.560), 0.078), ((x, 0.270, 0.460), 0.080), ((x, 0.310, 0.300), 0.062), ((x, 0.328, 0.215), 0.060), ((x, 0.345, 0.130), 0.058)], k=0, sx=0.95)
    b.chain([((x + 0.004, 0.175, 0.560), 0.036), ((x, 0.220, 0.42), 0.040), ((x, 0.270, 0.235), 0.030)], k=0.03)                 # cubitus
    b.chain([((x, 0.278, 0.245), 0.022), ((x, 0.272, 0.215), 0.014)], k=0.015)                              # carpe
    bas = taille(b, 46, 0.0080, jambe, nuance=0.12, compact=0.15, doux=0.3)
    m = Pelage(ou=lambda p, n: 1.0 if n.y < -0.35 and 0.40 < p.z < 0.52 else 0.0, sens=(0, -0.2, -1), long=0.11, large=0.055, leve=0.15, epais=0.16, forme="lame",
               droit=True, couleur=lambda p: (mix(SOMBRE, NOIR, 0.4), SOMBRE), pas=(0.35, 0.7))
    bas.add(meches(b, m, nuage(b, 0.012), 6))
    return haut, bas, _patte(x, POIGNET[1], POIGNET[2], 1.05)


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.012, -0.465, 0.740), (0.085, 0.200, 0.205), k=0, pitch=8)                                  # cuisse
    u.chain([((x + 0.004, -0.365, 0.76), 0.082), ((x + 0.006, -0.375, 0.56), 0.080)], k=0.07)                # quadriceps
    u.chain([((x, -0.590, 0.74), 0.085), ((x, -0.545, 0.54), 0.078)], k=0.07)                                # fesse
    haut = taille(u, 40, 0.0100, robe, nuance=0.13)
    b = Volume(sym=False)
    b.chain([((x + 0.004, -0.405, 0.560), 0.090), ((x, -0.500, 0.470), 0.084), ((x, -0.585, 0.390), 0.062), ((x, -0.655, 0.330), 0.052)], k=0, sx=0.80)
    b.chain([((x, -0.540, 0.52), 0.060), ((x, -0.630, 0.415), 0.036), ((x, -0.712, 0.350), 0.027)], k=0.035)
    b.chain([((x, -0.668, 0.335), 0.048), ((x, -0.665, 0.24), 0.047), ((x, -0.642, 0.130), 0.054)], k=0.02, sx=0.95)
    bas = taille(b, 48, 0.0080, jambe, nuance=0.12, compact=0.15, doux=0.3)
    return haut, bas, _patte(x, CHEVILLE[1], CHEVILLE[2], 0.98)


# ----------------------------------------------------------------------------- queue
def queue():
    pts = [((0, -0.640, 0.905), 0.060), ((0, -0.745, 0.835), 0.044), ((0, -0.830, 0.720), 0.037), ((0, -0.885, 0.620), 0.034), ((0, -0.935, 0.480), 0.032),
           ((0, -1.020, 0.345), 0.031), ((0, -1.110, 0.285), 0.029), ((0, -1.190, 0.300), 0.026)]
    col = lambda p, n=None: mix(robe(p), mix(FAUVE, SOMBRE, 0.35), pas(-0.75, -1.05, p.y))
    segs = []
    for a, b, k in ((0, 4, 16), (3, 6, 14), (5, 8, 12)):
        s = Volume()
        s.chain(pts[a:b], k=0)
        segs.append(taille(s, k, 0.0060, col, compact=0.05, nuance=0.10, doux=0.3))
    v = Volume(sym=False)
    v.chain(pts[6:], k=0)
    c = [((dx, -1.185 + dy, 0.290), (dx * 0.25, -1.215 + dy * 0.45, 0.520 - e), 0.105, 0) for dx, dy, e in
         ((0.030, 0.0, 0.02), (-0.030, 0.0, 0.03), (0.0, -0.034, 0.06), (0.0, 0.030, 0.0), (0.024, -0.026, 0.09), (-0.024, -0.026, 0.10), (0.024, 0.024, 0.07), (-0.024, 0.024, 0.06))]
    segs[2].add(touffe(v, [(p, q, w, (mix(SOMBRE, NOIR, 0.35), mix(SOMBRE, BRUN, 0.25))) for p, q, w, _ in c], graine=3, epais=0.26, desordre=0.03, enfonce=0.012, forme="lame"))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=46, roll=6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 0.995)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.055, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.055, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
