"""Loup : modèle définitif, d'après l'artwork 11 (en bas à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : garrot 0,80 m, dos 0,75, croupe 0,74, truffe (y 0,735 ; z 0,755), œil (0,555 ; 0,845).
"""
import math

import numpy as np

from atelier import *
from chimlib import single, jitter

A = "loup"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#1d1a1a")
DOS = srgb("#5a5355")        # selle, dessus du cou et de la queue
GRIS = srgb("#837872")       # flancs, épaule
FAUVE = srgb("#a5927d")      # bas des flancs, cuisse
SABLE = srgb("#c4ad95")      # pattes, poitrail
CREME = srgb("#dbc4a4")      # joues, gorge, dessous
BOUT = srgb("#5a4f49")       # bout de queue
CLAIR = srgb("#c5b19a")      # museau, joues, menton
TRUFFE = srgb("#262226")
OS_CLAIR = srgb("#cfc3a4")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.080, -0.29, 0.62), (0.080, -0.215, 0.445), (0.080, -0.430, 0.095)
EPAULE, COUDE, POIGNET = (0.092, 0.285, 0.615), (0.092, 0.215, 0.435), (0.092, 0.275, 0.095)
COU, TETE, QUEUE, CORPS = (0, 0.29, 0.68), (0, 0.475, 0.865), (0, -0.415, 0.695), (0, 0, 0.60)
MACHOIRE = (0, 0.540, 0.772)
Q2, Q3 = (0, -0.565, 0.545), (0, -0.690, 0.385)

haut_selle = courbe([(-0.45, 0.635), (-0.30, 0.635), (-0.05, 0.615), (0.15, 0.635), (0.30, 0.625), (0.38, 0.675), (0.46, 0.80)])
bas_flanc = courbe([(-0.45, 0.56), (-0.30, 0.50), (-0.05, 0.535), (0.15, 0.545), (0.30, 0.545), (0.38, 0.60), (0.46, 0.73)])


def robe(p, n=None, bruit=0.03):
    """Couleur du pelage en un point du tronc ou du cou : selle sombre, flanc gris, dessous fauve puis crème."""
    e = bruit * _al(p, 3)
    z = p.z + e
    if z > haut_selle(p.y):
        c = mix(DOS, GRIS, 0.30 * max(0.0, _al(p, 9)) + 0.25 * pas(haut_selle(p.y) + 0.04, haut_selle(p.y), z))
    elif z > bas_flanc(p.y):
        c = mix(GRIS, FAUVE, pas(haut_selle(p.y), bas_flanc(p.y), z) * 0.8)
    else:
        c = mix(FAUVE, CREME, pas(bas_flanc(p.y), bas_flanc(p.y) - 0.10, z) * pas(-0.22, -0.12, p.y))
    # épaule : plans clairs qui descendent vers la patte
    if z < 0.68:
        c = mix(c, SABLE, 0.65 * pas(0.13, 0.20, p.y) * pas(0.40, 0.33, p.y) * pas(0.67, 0.56, z))
    # culotte claire à l'arrière de la cuisse et au grasset
    if p.y < -0.12 and z < 0.68:
        c = mix(c, SABLE, max(pas(-0.375, -0.43, p.y), pas(-0.19, -0.16, p.y) * pas(0.58, 0.50, p.z), pas(0.50, 0.40, z)))
    return c


def _al(p, g):
    """Variation douce de -1 à 1 : deux pièces qui se recouvrent donnent la même couleur au même endroit."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(31 * p.y + 17 * p.z + a) * math.cos(23 * p.z - 19 * x + 2.1 * a) + math.sin(53 * p.y - 41 * p.z + 3.3 * a + 29 * x))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.10, 0.600), (0.122, 0.27, 0.172), k=0, pitch=-3)                                   # cage
    v.chain([((0, 0.06, 0.560), 0.130), ((0, -0.18, 0.600), 0.100), ((0, -0.27, 0.62), 0.098)], k=0.06, sx=0.92)  # ventre, flanc creux
    v.chain([((0, 0.28, 0.715), 0.078), ((0, 0.10, 0.695), 0.075), ((0, -0.12, 0.672), 0.072), ((0, -0.30, 0.665), 0.076),
             ((0, -0.40, 0.655), 0.058)], k=0.05)                                                     # échine
    v.ell((0, 0.335, 0.605), (0.092, 0.095, 0.130), k=0.05)                                          # poitrail
    v.ell((0.080, 0.26, 0.635), (0.070, 0.100, 0.150), k=0.018, pitch=-18)                             # épaule
    v.ell((0.066, -0.295, 0.625), (0.066, 0.130, 0.120), k=0.035, pitch=12)                          # croupe
    return v


def corps():
    v = tronc()
    m = fini(v, 460, 0.0085, lambda p, n: robe(p), doux=1.0, regul=0.15, nuance=0.04)
    pts = nuage(v, 0.012)
    dos = Pelage(ou=lambda p, n: (1.0 if p.y > 0.02 else 0.5 if p.y > -0.2 else 0.25) if n.z > 0.62 and p.z > 0.70 and p.y > -0.36 else 0.0, sens=(0, -1, -0.1),
                 long=lambda p: 0.125 + 0.03 * pas(0.0, 0.25, p.y), large=lambda p: 0.082, couleur=lambda p: mix(DOS, GRIS, 0.42 + 0.42 * _al(p, 7)), leve=0.075,
                 epais=0.12, desordre=0.10, nuance=0.10, droit=True, courbure=0.04, enfonce=0.006)
    m.add(meches(v, dos, pts, 1, ensemble()))
    poit = Pelage(ou=lambda p, n: 1.0 if n.y > 0.30 and p.z > 0.49 and p.y > 0.30 else 0.0, sens=(0, 0.0, -1), long=0.130, large=0.082,
                  couleur=lambda p: mix(robe(p), CREME, 0.4), leve=0.14, epais=0.15, pas=(0.40, 0.60), droit=True, courbure=0.04, desordre=0.10, enfonce=0.004)
    m.add(meches(v, poit, pts, 2, ensemble()))
    return m


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.20, 0.655), 0.115), ((0, 0.31, 0.710), 0.116), ((0, 0.40, 0.790), 0.096), ((0, 0.465, 0.860), 0.074)], k=0, sx=0.93)
    v.chain([((0, 0.36, 0.64), 0.080), ((0, 0.45, 0.715), 0.072), ((0, 0.505, 0.780), 0.050)], k=0.05, sx=1.05)   # gorge
    v.chain([((0, 0.20, 0.745), 0.05), ((0, 0.32, 0.815), 0.055), ((0, 0.43, 0.905), 0.055)], k=0.04)            # crinière
    return v


def ensemble():
    """Forme de l'animal monté, autour du cou : les mèches s'y posent, pas sur une pièce que sa voisine recouvre."""
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.02)
    return _tout


_tout = None


def cou():
    v = encolure()
    m = fini(v, 420, 0.0085, lambda p, n: robe(p), doux=0.6)
    pts = nuage(v, 0.011)

    def col(p):
        gorge = pas(0.80, 0.62, p.z - 0.55 * (p.y - 0.40)) * pas(0.105, 0.055, abs(p.x))
        return mix(mix(robe(p), GRIS, 0.42 + 0.2 * _al(p, 11)), CREME, 0.6 * gorge)
    r = Pelage(ou=lambda p, n: 0.0 if p.y > 0.475 and p.z > 0.800 else 1.0, sens=lambda p: (0.10 * (1 if p.x > 0 else -1), -0.75 + 1.0 * pas(0.90, 0.68, p.z), -0.25 - 1.2 * pas(0.90, 0.68, p.z)),
               long=0.135, large=0.090, couleur=col, leve=0.15, epais=0.15, pas=(0.38, 0.58), droit=True, courbure=0.04, desordre=0.10, enfonce=0.004, nuance=0.14)
    m.add(meches(v, r, pts, 3, ensemble()))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0500, 0.594, 0.859)
OREILLE = (0.058, 0.492, 0.925)

# Fente de la bouche : la commissure remonte sous l'œil, la lèvre plonge puis file droit vers la truffe.
_levre = courbe([(0.50, 0.776), (0.560, 0.764), (0.580, 0.752), (0.605, 0.739), (0.635, 0.7325), (0.69, 0.7320), (0.74, 0.7365)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.510, 0.890), (0.076, 0.082, 0.080), k=0)                                              # crâne
    v.chain([((0.012, 0.525, 0.930), 0.040), ((0.014, 0.592, 0.880), 0.030)], k=0.03, sx=1.2)         # front, sillon au milieu
    v.ell((0.052, 0.530, 0.830), (0.043, 0.066, 0.056), k=0.03)                                       # joue
    v.chain([((0.0, 0.590, 0.842), 0.036), ((0, 0.650, 0.811), 0.030), ((0, 0.700, 0.783), 0.025)], k=0.025, sx=0.9)  # chanfrein
    v.chain([((0.024, 0.580, 0.792), 0.043), ((0.017, 0.64, 0.760), 0.036), ((0.011, 0.692, 0.750), 0.026)], k=0.02)  # babines
    v.chain([((0.014, 0.600, 0.886), 0.012), ((0.040, 0.598, 0.883), 0.0125), ((0.066, 0.570, 0.876), 0.011)], k=0.014)  # arcade
    v.chain([((0.040, 0.604, 0.838), 0.012), ((0.064, 0.583, 0.840), 0.012), ((0.078, 0.553, 0.846), 0.014)], k=0.016)  # pommette
    v.cut_ell((0.062, 0.602, 0.859), (0.030, 0.026, 0.0105), k=0.007, pitch=-20)                      # orbite
    # méplats : dessus du museau, flancs du museau
    v.plane((0, 0.65, 0.8405), (0, 0.62, 0.80), k=0.012)
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.004)
    v.plane((0, 0.445, 0.85), (0, -1, -0.25), k=0.02)
    return v


def tete():
    v = crane()
    # limites de couleur, en distance signée (positif = zone)
    dos_nez = lambda p: (0.0135 + 0.05 * max(0.0, 0.70 - p.y)) - abs(p.x) if p.y > 0.60 else -0.01
    masque = lambda p: p.z - float(courbe([(0.44, 0.842), (0.52, 0.836), (0.575, 0.838), (0.605, 0.850), (0.64, 0.858), (0.76, 0.868)])(p.y))
    # sourcil clair : une goutte penchée au coin interne, prolongée par la paupière du haut
    paup = [Vector(q) for q in ((0.030, 0.608, 0.879), (0.046, 0.604, 0.8795), (0.062, 0.590, 0.878), (0.072, 0.573, 0.872))]

    def sourcil(p):
        q = Vector((abs(p.x), p.y, p.z))
        a, b = (q.x - 0.0300) * 0.90 - (q.z - 0.8860) * 0.44, (q.x - 0.0300) * 0.44 + (q.z - 0.8860) * 0.90
        goutte = 0.0105 * (1.0 - math.hypot(a / 0.0090, b / 0.0170))
        ligne = min((q - (u + (v_ - u) * max(0.0, min(1.0, (q - u).dot(v_ - u) / (v_ - u).length_squared)))).length for u, v_ in zip(paup, paup[1:]))
        return max(goutte, 0.0056 - ligne) if q.y > 0.565 else -0.01
    raie = lambda p: 0.006 + 0.10 * max(0.0, p.z - 0.875) - abs(p.x)
    bandeau = lambda p: min(p.z - (0.853 + 0.10 * (0.57 - p.y)), 0.884 + 0.16 * (0.57 - p.y) - p.z, 0.576 - p.y)

    # cerne gris sous l'œil, en crochet vers la joue ; joue claire dessous
    cerne = lambda p: 1.0 - math.hypot((p.y - 0.588 + 0.5 * (p.z - 0.840)) / 0.026, (p.z - 0.840) / 0.0125) if abs(p.x) > 0.035 else -1.0

    def zone(p, n):
        if p.y > 0.702 and p.z > 0.744 and abs(p.x) < 0.027:
            return "truffe"                                                      # sous la truffe rapportée
        if p.z < lev(p.y) + 0.0028 and (p.y > 0.570 or n.z < -0.5) or n.z < -0.93 and p.y > 0.55 and p.z < 0.76:
            return "noir"
        if sourcil(p) > 0:
            return "sourcil"
        if dos_nez(p) > 0 and p.z < 0.874:
            return "nez"
        if masque(p) > 0:
            return "bandeau" if bandeau(p) > 0 else "raie" if raie(p) > 0 else "masque"
        return "cerne" if cerne(p) > 0 else "joue"

    def face(p, n):
        z = zone(p, n)
        if z == "masque":
            return mix(GRIS, DOS, 0.25 + 0.45 * pas(0.90, 0.95, p.z) + 0.25 * _al(p, 6))
        if z == "joue":
            return mix(mix(CLAIR, SABLE, 0.45 * pas(0.79, 0.832, p.z)), GRIS, 0.75 * pas(0.600, 0.575, p.y) * pas(0.806, 0.828, p.z))
        return {"truffe": TRUFFE, "noir": NOIR, "sourcil": mix(CREME, GRIS, 0.22), "nez": mix(FAUVE, GRIS, 0.45),
                "bandeau": mix(DOS, NOIR, 0.30), "raie": mix(DOS, NOIR, 0.28), "cerne": mix(GRIS, DOS, 0.35)}[z]
    m = taille(v, 130, 0.0040, face, zone, nuance=0.10, compact=0.20, doux=0.4)
    # truffe
    t = Volume()
    t.ell((0, 0.7215, 0.7600), (0.0278, 0.0245, 0.0225), k=0)
    t.ell((0.0165, 0.730, 0.7535), (0.0155, 0.0150, 0.0160), k=0.006)
    t.plane((0, 0.725, 0.7785), (0, 0.18, 1), k=0.004)
    t.chain([((0, 0.737, 0.745), 0.0075), ((0, 0.731, 0.731), 0.0045)], k=0.006)
    t.cut_ell((0.0155, 0.7470, 0.7545), (0.0068, 0.0065, 0.0056), k=0.002, yaw=-25)
    t.cut_ell((0.0290, 0.733, 0.7515), (0.006, 0.011, 0.0022), k=0.002)
    t.cut_chain([((0, 0.7525, 0.760), 0.0016), ((0, 0.7455, 0.730), 0.0016)], k=0.002)
    nez = miroir(peindre(facettes(t, 90, 0.0018, doux=1.2, regul=0.1), lambda p, n: mix(TRUFFE, GRIS, 0.28) if n.z > 0.75 else mix(TRUFFE, NOIR, 0.7 * pas(0.2, -0.3, n.z)), 0.10))
    m.add(pose(nez).moved((0, -0.017, 0.013)))
    # crocs et incisives, cachés dans la mâchoire quand la gueule est fermée
    dents = griffe((0.0165, 0.694, 0.724), (0.0170, 0.700, 0.702), 0.0048, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0))
    for y in (0.665, 0.645, 0.625):
        dents.add(griffe((0.0215, y, 0.724), (0.0205, y, 0.713), 0.0050, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0), plat=0.5))
    for x in (0.0035, 0.0100):
        dents.add(griffe((x, 0.7085, 0.723), (x, 0.709, 0.713), 0.0032, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0)))
    m.add(dents.moved((0, -0.017, 0.013)).both())
    # favoris : deux rangs de grandes mèches posées à la main, crème devant, grises sous l'oreille
    rang = [((0.505, 0.858), (0.390, 0.820), 0.052, DOS), ((0.500, 0.828), (0.392, 0.782), 0.052, mix(GRIS, SABLE, 0.4)),
            ((0.505, 0.803), (0.405, 0.745), 0.054, SABLE), ((0.520, 0.780), (0.435, 0.715), 0.052, SABLE), ((0.540, 0.762), (0.475, 0.692), 0.046, SABLE),
            ((0.540, 0.866), (0.432, 0.850), 0.046, mix(DOS, GRIS, 0.3)), ((0.533, 0.842), (0.425, 0.808), 0.048, mix(GRIS, CREME, 0.45)),
            ((0.538, 0.820), (0.435, 0.772), 0.052, CREME), ((0.550, 0.796), (0.458, 0.735), 0.052, CREME), ((0.562, 0.776), (0.495, 0.712), 0.048, CREME),
            ((0.500, 0.895), (0.400, 0.880), 0.050, GRIS),
            ((0.578, 0.778), (0.522, 0.700), 0.044, CREME, 0.082), ((0.590, 0.768), (0.552, 0.702), 0.036, CREME, 0.062)]
    for cote in (1, -1):
        m.add(touffe(v, [((0.09 * cote, a[0], a[1]), ((x[0] if x else 0.136 if b[1] > 0.735 else 0.118) * cote, b[0], b[1]), w, c) for a, b, w, c, *x in rang], graine=8 + cote, leve=0.05, epais=0.13, colle=0.0, enfonce=0.012))
    L = []
    for a, b, w, c in (((0.022, 0.588, 0.898), (0.030, 0.490, 0.950), 0.032, GRIS), ((0.044, 0.572, 0.905), (0.058, 0.480, 0.930), 0.034, mix(GRIS, DOS, 0.4)),
                       ((0.066, 0.565, 0.890), (0.092, 0.470, 0.915), 0.034, GRIS), ((0.072, 0.560, 0.868), (0.104, 0.455, 0.872), 0.034, mix(DOS, NOIR, 0.15)),
                       ((0.070, 0.575, 0.838), (0.098, 0.480, 0.838), 0.032, mix(GRIS, CREME, 0.3)), ((0.062, 0.600, 0.812), (0.092, 0.505, 0.790), 0.034, mix(CLAIR, SABLE, 0.5))):
        for s in (1, -1):
            L.append(((s * a[0], a[1], a[2]), (s * b[0], b[1], b[2]), w, (mix(c, NOIR, 0.22), mix(c, CREME, 0.15))))
    m.add(touffe(v, L, graine=12, forme="lame", epais=0.14, deux_tons=0.15, enfonce=0.005))
    pts = nuage(v, 0.0065)
    nuque = Pelage(ou=lambda p, n: 1.0 if p.y < 0.50 and p.z > 0.90 else 0.0, sens=(0, -1, -0.5), long=0.110, large=0.075, leve=0.08, epais=0.14, droit=True, courbure=0.04,
                   couleur=lambda p: mix(GRIS, DOS, 0.4 + 0.4 * _al(p, 4)))
    m.add(meches(v, nuque, pts, 5, ensemble()))
    return m


def bouche():
    v = Volume()
    v.chain([((0.032, 0.535, 0.782), 0.026), ((0.021, 0.59, 0.736), 0.024), ((0.011, 0.674, 0.730), 0.0185)], k=0)
    v.ell((0, 0.676, 0.729), (0.020, 0.018, 0.016), k=0.012)
    v.chain([((0, 0.56, 0.752), 0.030), ((0, 0.665, 0.731), 0.018)], k=0.02)
    v.tranche(lambda p: _levre(p[..., 1]) - 0.0004 - p[..., 2], k=0.002)
    m = fini(v, 300, 0.0034, lambda p, n: NOIR if p.z > lev(p.y) - 0.0036 and (p.y > 0.570 or n.z > 0.5) else CLAIR, limites=[lambda p: p.z - lev(p.y) + 0.0036], doux=0.4)
    dents = griffe((0.0140, 0.700, 0.715), (0.0145, 0.704, 0.733), 0.0042, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0))
    for x in (0.0030, 0.0085):
        dents.add(griffe((x, 0.7055, 0.716), (x, 0.706, 0.7235), 0.0028, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0)))
    m.add(dents.moved((0, -0.017, 0.013)).both())
    return m


def yeux():
    """Œil gauche : globe ambré au fond d'une amande noire, coin avant plus bas. x sort de la tête."""
    g = Geo()
    R = 0.0175
    cx = -0.0148

    def anneau(a, k, col, n=14, dy=0.0, dz=0.0):
        t = math.radians(a)
        x, q = cx + R * k * math.cos(t), R * k * math.sin(t)
        return [g.vert((x, dy + q * math.cos(2 * math.pi * j / n), dz + q * math.sin(2 * math.pi * j / n)), col) for j in range(n)]

    def disque(rows, col_c, x):
        c = g.vert((x, 0, 0), col_c)
        for j in range(14):
            g.face((c, rows[0][j], rows[0][(j + 1) % 14]), DUR)
        for a, b in zip(rows, rows[1:]):
            for j in range(14):
                k = (j + 1) % 14
                g.face((a[j], b[j], b[k]), DUR)
                g.face((a[j], b[k], a[k]), DUR)
    IRIS, IRIS2 = srgb("#f2ae2c"), srgb("#9c6114")
    fond = [anneau(100, 1.0, NOIR), anneau(60, 1.0, NOIR), anneau(41, 1.0, NOIR)]
    for a, b in zip(fond, fond[1:]):
        for j in range(14):
            k = (j + 1) % 14
            g.face((a[j], a[k], b[k]), DUR)
            g.face((a[j], b[k], b[j]), DUR)
    disque([anneau(12, 1.03, IRIS), anneau(25, 1.025, IRIS), anneau(34, 1.012, IRIS2)], IRIS, cx + R * 1.035)
    pup = [anneau(11, 1.06, NOIR)]
    disque(pup, NOIR, cx + R * 1.075)
    d = Vector((0.86, 0.30, 0.42)).normalized()
    c = Vector((cx, 0, 0)) + d * R * 1.075
    e1 = d.cross(Vector((0, 0, 1))).normalized() * R * 0.13
    e2 = d.cross(e1).normalized() * R * 0.13
    g.face([g.vert(c + w, (0.80, 0.78, 0.70)) for w in (e1, e2, -e1, -e2)], DUR)
    # amande : bord extérieur, bord intérieur, puis repli derrière le globe
    dehors = [(0.0310, -0.0185), (0.0175, -0.0055), (0.0080, 0.0050), (-0.0020, 0.0100), (-0.0120, 0.0095), (-0.0275, 0.0060),
              (-0.0150, -0.0035), (-0.0060, -0.0085), (0.0040, -0.0108), (0.0150, -0.0125)]
    dedans = [(0.0125, -0.0062), (0.0100, -0.0030), (0.0060, 0.0006), (-0.0010, 0.0032), (-0.0075, 0.0034), (-0.0125, 0.0016),
              (-0.0095, -0.0035), (-0.0040, -0.0066), (0.0025, -0.0076), (0.0085, -0.0068)]
    X = lambda y, z, k: k + 0.0015 - 22.0 * (y * y + z * z) * 0.45
    secs = [[(X(y, z, 0.0) - 0.010, y * 0.9, z * 0.9) for y, z in dehors], [(X(y, z, 0.0010), y, z) for y, z in dehors],
            [(X(y, z, 0.0052), y, z) for y, z in dedans], [(X(y, z, -0.004), y * 0.95, z * 0.95) for y, z in dedans]]
    g.add(teinter(cage(secs, DUR), srgb("#17130f")))
    return g


def oreilles():
    """Cornet : dos à trois pans, bord épais, intérieur creux. Chaque section : 6 points dehors, 4 dedans."""
    b, bout = np.array((0.058, 0.486, 0.893)), np.array((0.094, 0.518, 1.034))
    ouvre = np.array((0.34, 0.94, 0.0))                       # l'ouverture regarde devant et un peu dehors
    ouvre /= np.linalg.norm(ouvre)
    cote = np.array((ouvre[1], -ouvre[0], 0.0))               # vers l'extérieur de la tête
    secs = []
    for t, w, pr, e in ((-0.20, 0.028, 0.026, 0.0070), (0.0, 0.064, 0.046, 0.0095), (0.24, 0.072, 0.046, 0.0095), (0.50, 0.064, 0.038, 0.0090), (0.72, 0.0470, 0.025, 0.0075), (0.89, 0.0290, 0.014, 0.0060), (0.965, 0.0175, 0.008, 0.0040), (1.0, 0.0070, 0.003, 0.0015)):
        c = b + (bout - b) * t + ouvre * (0.004 - 0.010 * math.sin(math.pi * max(t, 0.0))) + cote * ((-0.022 if t < 0 else 0.0) + 0.012 * math.sin(math.pi * max(t, 0.0)) - 0.010 * t * t)
        P = lambda u, d: tuple(c + cote * u * w + ouvre * d)
        secs.append([P(1.0, 0.0), P(0.80, -pr * 0.62), P(0.30, -pr), P(-0.30, -pr), P(-0.80, -pr * 0.62), P(-1.0, 0.0),
                     P(-1.0 + e / w * 1.3, e * 0.4), P(-0.36, -pr + e * 2.0), P(0.36, -pr + e * 2.0), P(1.0 - e / w * 1.3, e * 0.4)])
    m = cage(secs)

    # couleur par pan : dos, bord sombre, flancs clairs du pavillon, fond noir
    dehors, bord = mix(mix(DOS, FAUVE, 0.25), NOIR, 0.15), mix(DOS, NOIR, 0.35)
    pans = [dehors] * 5 + [bord, mix(SABLE, FAUVE, 0.5), mix(NOIR, FAUVE, 0.18), mix(SABLE, FAUVE, 0.5), bord]
    for k in range(len(m.f)):
        t = (k // 20) / (len(secs) - 1)
        c = pans[(k // 2) % 10] if k < 20 * (len(secs) - 1) else bord
        m.fc[k] = mix(c, NOIR, 0.25 * pas(0.6, 1.0, t))
    # poils clairs dans le pavillon
    v = Volume(sym=False)
    v.ell(tuple(b + (0, 0, 0.02)), (0.02, 0.02, 0.02), k=0)
    for u, z0, L in ((-0.62, 0.006, 0.070),):
        r0 = b + cote * u * 0.043 + ouvre * (-0.016) + np.array((0, 0, z0))
        ax = np.array((bout - b)) / np.linalg.norm(bout - b) - cote * u * 0.16
        m.add(meche(v, r0, ax, L, 0.040, leve=0.02, epais=0.08, colle=-1, c0=mix(SABLE, FAUVE, 0.5), c1=CREME, n=ouvre, enfonce=0.0))
    return m


# ----------------------------------------------------------------------------- pattes
def _patte(cx, cy, tz):
    """Patte à quatre doigts, posée à z = 0. (cx, cy) : aplomb de la cheville ; tz : hauteur de cheville."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.012), 0.032), ((cx, cy + 0.010, 0.060), 0.034)], k=0)
    v.ell((cx, cy + 0.012, 0.034), (0.042, 0.044, 0.034), k=0.02)
    # (écart, avancée du bout, rayon) de chaque doigt : les deux du milieu devancent les autres
    doigts = [(-0.0405, 0.070, 0.0165), (-0.0145, 0.093, 0.0185), (0.0145, 0.093, 0.0185), (0.0405, 0.070, 0.0165)]
    for dx, dy, r in doigts:
        v.chain([((cx + dx * 0.78, cy + 0.022, 0.050), r * 0.80), ((cx + dx, cy + dy - 0.028, 0.044), r * 1.06), ((cx + dx * 1.05, cy + dy - 0.003, 0.021), r * 1.0)], k=0.0015)
    v.plane((0, 0, 0.0015), (0, 0, -1), k=0.002)
    m = fini(v, 520, 0.0028, lambda p, n: NOIR if p.z < 0.004 else mix(SABLE, CREME, 0.6), doux=0.2, regul=0.05)
    for dx, dy, r in doigts:
        b = (cx + dx * 1.03, cy + dy + r * 0.60, 0.022)
        m.add(griffe(b, (b[0] + dx * 0.03, b[1] + 0.012, 0.003), 0.0105, plat=0.55, courbe_=0.55, col=srgb("#3a322e")))
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.008, 0.265, 0.625), (0.050, 0.100, 0.130), k=0, pitch=-18)
    u.ell((x + 0.004, 0.215, 0.535), (0.044, 0.070, 0.095), k=0.03, pitch=-8)                          # triceps
    u.chain([((x, 0.30, 0.58), 0.055), ((x, 0.235, 0.440), 0.044)], k=0.03)
    u.chain([((x, 0.20, 0.50), 0.03), ((x + 0.002, 0.180, 0.445), 0.018)], k=0.02)                     # pointe du coude
    haut = fini(u, 230, 0.0065, lambda p, n: mix(robe(p), SABLE, pas(0.58, 0.48, p.z)), doux=0.5)
    b = Volume(sym=False)
    b.chain([((x, 0.228, 0.445), 0.045), ((x, 0.238, 0.365), 0.043), ((x, 0.257, 0.215), 0.030), ((x, 0.264, 0.165), 0.0345),
             ((x, 0.273, 0.085), 0.029)], k=0, sx=0.94)
    b.chain([((x, 0.226, 0.175), 0.011), ((x, 0.222, 0.150), 0.007)], k=0.012)                          # coussinet du carpe
    b.chain([((x + 0.002, 0.186, 0.448), 0.016), ((x, 0.205, 0.34), 0.020), ((x, 0.226, 0.165), 0.013)], k=0.02)
    bas = fini(b, 170, 0.005, jambe, doux=0.25, regul=0.0)
    return haut, bas, _patte(x, POIGNET[1], POIGNET[2])


def cuisse(p, n):
    """Cuisse grise dehors, claire vers la fesse et le grasset ; le bas de la patte est sable."""
    return robe(p)


def jambe(p, n):
    return mix(mix(SABLE, FAUVE, 0.55 * pas(0.26, 0.42, p.z)), CREME, 0.55 * pas(0.26, 0.10, p.z))


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.010, -0.300, 0.575), (0.056, 0.135, 0.155), k=0, pitch=6)                              # cuisse
    u.chain([((x + 0.004, -0.225, 0.585), 0.058), ((x + 0.006, -0.225, 0.455), 0.056)], k=0.05)         # quadriceps, grasset
    u.chain([((x, -0.375, 0.56), 0.055), ((x, -0.345, 0.43), 0.055)], k=0.05)                           # fesse
    haut = fini(u, 230, 0.0065, cuisse, doux=1.0, regul=0.15, nuance=0.04)
    b = Volume(sym=False)
    b.chain([((x + 0.003, -0.240, 0.455), 0.062), ((x, -0.320, 0.385), 0.055), ((x, -0.400, 0.310), 0.038), ((x, -0.455, 0.262), 0.033)], k=0, sx=0.82)
    b.chain([((x, -0.340, 0.43), 0.045), ((x, -0.415, 0.335), 0.024), ((x, -0.492, 0.280), 0.017)], k=0.025)   # mollet, corde du jarret
    b.chain([((x, -0.470, 0.265), 0.031), ((x, -0.452, 0.18), 0.029), ((x, -0.432, 0.085), 0.032)], k=0.015, sx=0.95)
    bas = fini(b, 190, 0.005, jambe, doux=0.25, regul=0.0)
    m = Pelage(ou=lambda p, n: 1.0 if n.y < -0.45 and p.z > 0.45 else 0.0, sens=(0, -0.25, -1), long=0.115, large=0.072, leve=0.09, epais=0.12, couleur=lambda p: mix(SABLE, CREME, 0.6))
    haut.add(meches(u, m, nuage(u, 0.008), 6))
    return haut, bas, _patte(x, CHEVILLE[1], CHEVILLE[2])


# ----------------------------------------------------------------------------- queue
def queue():
    pts = [((0, -0.40, 0.700), 0.040), ((0, -0.49, 0.630), 0.058), ((0, -0.58, 0.530), 0.078), ((0, -0.68, 0.400), 0.080),
           ((0, -0.750, 0.290), 0.060), ((0, -0.800, 0.205), 0.014)]
    v = Volume()
    v.chain(pts, k=0)
    segs = []
    P = nuage(v, 0.010)

    def col(p):
        t = p.z
        if t < 0.385:
            return mix(BOUT, FAUVE, 0.35 * pas(0.34, 0.385, t))
        return mix(mix(SABLE, CREME, 0.4), DOS, pas(0.47, 0.64, t + 0.9 * (p.y + 0.80) * 0.4))
    d = Vector((0, -0.62, -0.78)).normalized()
    for a, b, tris, lim in ((0, 2, 110, (1.0, 0.545)), (2, 3, 110, (0.545, 0.385)), (3, 5, 110, (0.385, 0.0))):
        s = Volume()
        s.chain(pts[a:b + 1] if a else pts[0:3], k=0)
        m = fini(s, tris, 0.007, lambda p, n: col(p), doux=0.4)
        r = Pelage(ou=lambda p, n, lim=lim: 1.0 if max(lim[1], 0.300) <= p.z < lim[0] else 0.0, sens=tuple(d), long=0.175, large=0.092, leve=0.10, epais=0.14, couleur=col, pas=(0.36, 0.60), desordre=0.08, droit=True, courbure=0.03, enfonce=0.004)
        m.add(meches(v, r, P, 7 + a))
        if a == 3:                                                                                     # pinceau du bout
            m.add(touffe(v, [((dx, -0.735 + dy, 0.330 + dz), (dx * 0.35, -0.840 + dy * 0.4, 0.120 + e), 0.105, mix(BOUT, GRIS, 0.12 * i / 3))
                             for i, (dx, dy, dz, e) in enumerate(((0.05, 0, 0, 0.018), (-0.05, 0, 0, 0.012), (0.03, 0.045, -0.01, 0.045), (-0.03, 0.045, -0.01, 0.035),
                                                                  (0.022, -0.045, 0.02, 0.020), (-0.022, -0.045, 0.02, 0.026), (0, 0.0, -0.01, -0.012)))],
                         graine=3, leve=0.02, colle=-1, epais=0.16, desordre=0.02))
        segs.append(m)
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=43, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 0.745)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.035, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.035, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
