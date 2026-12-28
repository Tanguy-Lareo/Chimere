"""Chimpanzé : modèle définitif, d'après l'artwork 18 (en haut à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (1 m = 389 px d'origine) : sommet du crâne 1,10 m, bosse des épaules 0,96, croupe 0,72, yeux (0,575 ; 0,95),
fente des lèvres (0,645 ; 0,823), articulation de l'épaule 0,87, de la hanche 0,62. La tête est tournée de 14° vers la droite.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit

A = "chimpanze"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#120e0c")
SOMBRE = srgb("#332926")       # poil dans l'ombre, avant-bras, tibia
BRUN = srgb("#584a44")         # poil courant
CLAIR = srgb("#866f63")        # pointes éclairées du dos et des épaules
POITRAIL = srgb("#5a3f30")     # poitrine et ventre, poil ras
MAIN = srgb("#6e5242")         # mains et pieds nus
MAIN_SOMBRE = srgb("#46322a")
MAIN_CLAIRE = srgb("#8f6d5a")
ONGLE = srgb("#97806f")
MASQUE = srgb("#6a4d3f")       # tour des yeux, joues
ARCADE = srgb("#b08a72")
NEZ = srgb("#94705c")
MUSEAU = srgb("#bd9172")
LEVRE = srgb("#b98a6d")
OREILLE_C = srgb("#a87a5f")
BLANC = srgb("#c9c0b4")        # barbe
OS_CLAIR = srgb("#d2c6a8")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.120, -0.275, 0.610), (0.120, -0.200, 0.375), (0.120, -0.350, 0.110)
EPAULE, COUDE, POIGNET = (0.205, 0.265, 0.855), (0.205, 0.205, 0.575), (0.205, 0.325, 0.175)
COU, TETE, QUEUE, CORPS = (0, 0.200, 0.885), (0, 0.360, 0.945), (0, -0.395, 0.665), (0, -0.020, 0.700)
MACHOIRE = (0, 0.490, 0.850)
OEIL = (0.0375, 0.5785, 0.9505)
OREILLE = (0.094, 0.452, 0.985)
DOS, PENTE = (0, -0.030, 0.850), 24.0       # ancre du dos : gabarit commun, incliné comme le tronc
ECHELLE_DOS = (0.76, 0.62, 1.0)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(31 * p[1] + 17 * p[2] + a) * math.cos(23 * p[2] - 19 * x + 2.1 * a) + math.sin(53 * p[1] - 41 * p[2] + 3.3 * a + 29 * x))


# hauteur de l'échine et du ventre le long du tronc : sert à la couleur
_echine = courbe([(-0.45, 0.70), (-0.20, 0.82), (0.05, 0.94), (0.30, 1.01), (0.45, 1.09)])


def robe(p, n=None):
    """Couleur de la peau sous le poil : la même fonction pour toutes les pièces."""
    bas = pas(0.30, 0.02, p[2]) if p[2] < 0.45 else 0.0
    haut = pas(_echine(p[1]) - 0.22, _echine(p[1]), p[2])
    c = mix(mix(SOMBRE, BRUN, 0.55 + 0.25 * _al(p, 2)), CLAIR, 0.30 * haut)
    c = mix(c, SOMBRE, 0.5 * bas)
    dessous = pas(0.10, 0.02, p[2] - (0.50 + 0.45 * (p[1] + 0.15))) * pas(0.150, 0.100, abs(p[0]))   # poitrine et ventre ras
    if -0.30 < p[1] < 0.42 and p[2] > 0.44:
        c = mix(c, POITRAIL, dessous)
    return mix(c, NOIR, 0.55 * _creux_ombre(p))


def _creux_ombre(p):
    """0 à 1 : flanc derrière le bras, aine, cou sous l'oreille ; l'artwork y peint une ombre franche."""
    x, y, z = abs(p[0]), p[1], p[2]
    flanc = pas(0.215, 0.165, x) * pas(-0.24, -0.14, y) * pas(0.24, 0.12, y) * pas(0.78, 0.68, z) * pas(0.40, 0.50, z)
    cou_ = pas(0.24, 0.32, y) * pas(0.955, 0.90, z) * pas(0.76, 0.82, z) * pas(0.17, 0.13, x)
    return max(flanc, cou_)


def pans(g, regle, ecart=0.22):
    """Creuse l'écart de clarté entre les deux pans de chaque mèche d'un semis (0,11 dans l'atelier) : un pelage sombre se lit mieux."""
    n = 6 * (len(FORMES[regle.forme]) - 1) + 4
    k = ((1 + ecart) / 1.11, (1 - ecart) / 0.89, 0.85)
    for i, c in list(g.fc.items()):
        j = i % n
        pan = 2 if j == 0 else (((j - 1) % 6) // 2 if j < n - 3 else j - (n - 3))
        g.fc[i] = [tuple(min(1.0, x * k[pan]) for x in t[:3]) + tuple(t[3:]) for t in c]
    return g


def x_membre(p):
    return p[2] < 0.80 and abs(p[0]) > 0.17 and p[1] > 0.05 or p[2] < 0.50


def poil(p):
    """Racine et pointe d'une mèche : racine dans l'ombre, bord clair sur le dos et les épaules."""
    haut = pas(_echine(p[1]) - 0.34, _echine(p[1]) - 0.02, p[2]) if p[2] > 0.45 else 0.0
    a = _al(p, 6)
    o = _creux_ombre(p)
    if x_membre(p):
        haut *= 0.25
        o = max(o, 0.30)
    corps = mix(mix(SOMBRE, BRUN, 0.40 + 0.35 * haut + 0.35 * a), NOIR, 0.55 * o)
    bout = mix(corps, CLAIR, (0.34 + 0.55 * haut + 0.22 * a) * (1 - 0.8 * o))
    return mix(corps, NOIR, 0.50), bout


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.105, 0.755), (0.168, 0.230, 0.172), k=0, pitch=26)                                 # cage
    v.ell((0, -0.120, 0.640), (0.148, 0.205, 0.150), k=0.06, pitch=26)                              # ventre
    v.ell((0, -0.300, 0.610), (0.128, 0.128, 0.122), k=0.06, pitch=24)                              # bassin
    v.ell((0.074, 0.160, 0.890), (0.105, 0.140, 0.072), k=0.05, pitch=24)                           # trapèzes
    v.ell((0.160, 0.235, 0.845), (0.084, 0.110, 0.112), k=0.025, pitch=10)                          # épaule
    v.ell((0.068, 0.262, 0.760), (0.082, 0.070, 0.115), k=0.018, pitch=40)                          # pectoral
    v.ell((0.084, -0.335, 0.592), (0.084, 0.100, 0.118), k=0.025)                                   # fesse
    v.chain([((0, -0.36, 0.665), 0.050), ((0, -0.18, 0.765), 0.055), ((0, 0.04, 0.868), 0.060), ((0, 0.18, 0.922), 0.060)], k=0.05)   # échine
    v.plane((0, 0.290, 0.700), (0, 0.62, -0.78), k=0.05)                                               # le poitrail fuit vers le ventre
    return v


def ensemble():
    """Forme de l'animal monté : les mèches s'y posent, pas sur une pièce que sa voisine recouvre."""
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.015)
        _tout.ajoute(epaule_haut(), 0.03)
        _tout.ajoute(cuisse(), 0.03)
    return _tout


_tout = None


def sens_dos(p):
    """Le poil file vers l'arrière sur l'échine, et tombe sur les flancs."""
    c = min(1.0, abs(p[0]) / 0.14)
    return (0.35 * math.copysign(c, p[0]), -1.0 + 0.45 * c, -0.35 - 0.95 * c - 1.6 * pas(-0.22, -0.36, p[1]))


def corps():
    v = tronc()
    m = fini(v, 420, 0.0085, robe, doux=1.0, regul=0.15, nuance=0.09)

    def ou(p, n):
        if p.z < 0.52 + 0.45 * (p.y + 0.15) + 0.06 or n.z < -0.45:            # poitrine et ventre : grands plans ras
            return 0.0
        return 1.0 if p.y < 0.30 else 0.0
    r = Pelage(ou=ou, sens=sens_dos, long=0.175, large=0.108, couleur=poil, leve=0.075, epais=0.14, pas=(0.46, 0.72), forme="meche_courte",
               droit=True, courbure=0.04, desordre=0.10, nuance=0.12, enfonce=0.006)
    m.add(pans(meches(v, r, nuage(v, 0.011), 1, ensemble()), r))
    return m


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.130, 0.855), 0.110), ((0, 0.270, 0.922), 0.102), ((0, 0.385, 0.955), 0.084)], k=0)
    v.chain([((0.090, 0.150, 0.880), 0.070), ((0.050, 0.330, 0.930), 0.066)], k=0.03)                # trapèzes
    v.chain([((0, 0.300, 0.840), 0.060), ((0, 0.420, 0.880), 0.052)], k=0.04)                       # gorge
    return v


def cou():
    v = encolure()
    m = fini(v, 200, 0.0085, robe, doux=0.8)
    r = Pelage(ou=lambda p, n: 1.0 if n.z > -0.35 and p.y < 0.42 else 0.0, sens=sens_dos, long=0.150, large=0.095, couleur=poil, leve=0.07, epais=0.14, pas=(0.40, 0.66),
               forme="meche_courte", droit=True, courbure=0.04, desordre=0.10, nuance=0.12, enfonce=0.006)
    m.add(pans(meches(v, r, nuage(v, 0.010), 3, ensemble()), r))
    return m


# ----------------------------------------------------------------------------- tête
_levre = courbe([(0.44, 0.905), (0.500, 0.868), (0.555, 0.842), (0.585, 0.8325), (0.610, 0.8265), (0.635, 0.8230), (0.66, 0.8225)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.448, 0.990), (0.092, 0.106, 0.088), k=0)                                              # boîte crânienne
    v.ell((0, 0.400, 0.950), (0.084, 0.070, 0.086), k=0.03)                                           # nuque
    v.ell((0.036, 0.500, 0.895), (0.056, 0.070, 0.075), k=0.03)                                       # mâchoire haute, joue
    v.ell((0, 0.535, 0.940), (0.086, 0.048, 0.070), k=0.02)                                           # plan de la face
    v.chain([((0.0, 0.578, 0.982), 0.0170), ((0.036, 0.588, 0.987), 0.0220), ((0.069, 0.562, 0.979), 0.0180), ((0.088, 0.528, 0.956), 0.0145), ((0.092, 0.512, 0.935), 0.0130)], k=0.018)  # arcade
    v.chain([((0.046, 0.560, 0.918), 0.0170), ((0.074, 0.538, 0.926), 0.0165), ((0.090, 0.512, 0.940), 0.013)], k=0.015)     # pommette
    v.ell((0.013, 0.572, 0.846), (0.052, 0.052, 0.048), k=0.03)                                       # museau
    v.ell((0, 0.592, 0.858), (0.044, 0.038, 0.042), k=0.025)                                          # lèvre haute, bombée
    v.ell((0, 0.580, 0.902), (0.032, 0.028, 0.034), k=0.02)                                           # base du nez, large et plate
    v.ell((0.0150, 0.6060, 0.8860), (0.0155, 0.0125, 0.0135), k=0.007)                                 # ailes du nez
    v.cut_ell((0.0385, 0.5950, 0.9500), (0.0250, 0.0240, 0.0155), k=0.012, pitch=-8)                  # orbite
    v.chain([((0.018, 0.5740, 0.9370), 0.0052), ((0.037, 0.5760, 0.9285), 0.0060), ((0.057, 0.5630, 0.9365), 0.0052)], k=0.006)   # poche sous l'œil
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    v.plane((0, 0.345, 0.94), (0, -1, 0), k=0.02)
    return v


def _face(p):
    """Masque de peau nue, distance approchée (positif = nu) : cœur ouvert au-dessus des arcades."""
    x = abs(p[0])
    haut = 1.0100 - 0.35 * max(0.0, 0.020 - x) - 0.9 * max(0.0, x - 0.045) - 9.0 * max(0.0, x - 0.055) ** 2
    cote = float(np.interp(p[2], [0.80, 0.84, 0.90, 0.95, 0.985], [0.072, 0.074, 0.077, 0.088, 0.094])) - x
    return min(haut - p[2], cote, p[1] - 0.503 - 0.032 * pas(0.925, 0.965, p[2]))


def visage(p):
    """Peau du visage : arcade claire, orbites sombres, joues brunes, museau chaud et clair."""
    x, y, z = abs(p[0]), p[1], p[2]
    c = mix(MASQUE, NEZ, 0.45 * pas(0.050, 0.075, x) + 0.30 * pas(0.03, 0.01, x))
    arc = pas(0.962, 0.985, z + 0.25 * max(0.0, x - 0.055))
    c = mix(c, ARCADE, arc * (0.80 - 0.45 * pas(0.018, 0.004, x)) * (1 - 0.55 * pas(0.060, 0.090, x)))
    orb = pas(0.042, 0.022, math.hypot((x - 0.0385) * 0.90, (z - 0.9530) * 1.20))
    c = mix(c, mix(MASQUE, NOIR, 0.62), 1.0 * orb)
    nez = pas(0.036, 0.020, x) * pas(0.930, 0.905, z) * pas(0.866, 0.880, z)
    c = mix(c, NEZ, 0.9 * nez)
    mus = pas(0.905 - 0.25 * max(0.0, x - 0.02), 0.862 - 0.25 * max(0.0, x - 0.02), z)
    c = mix(c, MUSEAU, mus)
    c = mix(c, MASQUE, 0.6 * pas(0.560, 0.525, y) * pas(0.90, 0.87, z))
    if z < lev(y) + 0.0135 and y > 0.565:
        c = LEVRE
    return c


def tete():
    v = crane()

    def coul(p, n):
        if p.z < lev(p.y) + 0.0036 and (p.y > 0.57 or n.z < -0.4):
            return NOIR
        if _face(p) > 0:
            return visage(p)
        return mix(robe(p), mix(SOMBRE, NOIR, 0.4), 0.75)

    m = fini(v, 860, 0.0036, coul, doux=0.6, nuance=0.06, regul=0.2,
             limites=[(lambda p: p.z - lev(p.y) - 0.0036, 0.2, 0.02), (_face, 0.2, 0.016), (lambda p: p.z - lev(p.y) - 0.0135 if p.y > 0.55 else 0.01, 0.15, 0.012)])
    # narines en V, rides : cernes, sillon du nez, plis du front
    trait = mix(MASQUE, NOIR, 0.55)
    for pts, r, col in ((((0.0215, 0.630, 0.8985), (0.0175, 0.630, 0.8905), (0.0100, 0.630, 0.8800), (0.0025, 0.630, 0.8735)), 0.0066, NOIR),
                        (((0.012, 0.588, 0.9330), (0.030, 0.596, 0.9195), (0.050, 0.588, 0.9195), (0.066, 0.572, 0.9290)), 0.0011, trait),
                        (((0.022, 0.602, 0.9160), (0.036, 0.604, 0.8940), (0.050, 0.598, 0.8780)), 0.0013, trait),
                        (((0.006, 0.612, 1.0000), (0.0045, 0.614, 0.9860), (0.007, 0.606, 0.9720)), 0.0012, trait)):
        q = [v.poser(a) for a in lisse(pts, 2)]
        k = [0.55, 1.0, 1.15, 1.1, 0.9, 0.7, 0.35] if col is NOIR else [0.4] + [1.0] * (len(q) - 2) + [0.4]
        m.add(lisere([a - n * r * (0.55 if col is NOIR else 0.2) for a, n in q], [r * x for x in k], col, mat=DUR, n=4).both())
    # dents : incisives larges, canines ; à l'abri derrière la lèvre
    d = Geo()
    for x, w in ((0.0055, 0.0055), (0.0165, 0.0050)):
        d.add(griffe((x, 0.5990, 0.8320), (x, 0.6010, 0.8170), w, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0), plat=1.0, courbe_=0.1))
    d.add(griffe((0.0290, 0.5880, 0.8330), (0.0300, 0.5930, 0.8080), 0.0058, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0)))
    m.add(d.both())
    # coiffure : les mèches partent d'un épi au-dessus du front, filent en arrière et tombent sur les joues
    epi = np.array((0, 0.575, 1.035))

    def sens(p):
        q = np.array(p) - epi
        c = min(1.0, abs(p[0]) / 0.085)
        return (q[0] * 9.0, -0.60 + 0.10 * c, 0.25 * pas(0.50, 0.56, p[1]) - 1.25 * c * pas(1.05, 0.98, p[2]))
    r = Pelage(ou=lambda p, n: 1.0 if _face(p) < (-0.004 if p.z < 1.0 else 0.001) and p.z > 0.862 and not (p.y > 0.535 and p.z < 1.0) and (p - Vector(epi)).length > 0.045 else 0.0, sens=sens,
               long=lambda p: 0.108 + 0.02 * pas(0.44, 0.38, p.y), large=0.060,
               couleur=lambda p: poil((p.x, p.y, p.z + 0.02)) if p.y < 0.45 else (mix(SOMBRE, NOIR, 0.40), mix(BRUN, SOMBRE, 0.30 + 0.35 * _al(p, 3))),
               leve=0.030, epais=0.13, pas=(0.38, 0.62), forme="meche_courte", colle=0.8, courbure=0.05, desordre=0.07, nuance=0.13, enfonce=0.004)
    m.add(pans(meches(v, r, nuage(v, 0.0055), 5, ensemble()), r))
    for k, (a, L) in enumerate(((0.05, 0.090), (0.62, 0.098), (1.10, 0.100), (1.42, 0.096))):           # front : l'éventail part de l'épi
        for cote in ((1,) if k == 0 else (1, -1)):
            q, n = v.poser((0.010 * cote * math.sin(a), 0.572 - 0.008 * k, 1.026 - 0.002 * k))
            m.add(meche(v, q, (cote * math.sin(a), -math.cos(a) - 0.1, 0.5 * math.cos(a) - 0.25 * math.sin(a)), L, 0.050, leve=0.02, epais=0.14, colle=0.9, n=n, enfonce=0.003,
                        c0=mix(SOMBRE, NOIR, 0.3), c1=mix(BRUN, SOMBRE, 0.25 + 0.12 * k)))
    # favoris : cadre du visage, posé à la main
    cadre = [((0.080, 0.552, 1.012), (0.110, 0.510, 0.935), 0.040), ((0.092, 0.546, 0.975), (0.112, 0.506, 0.895), 0.042), ((0.088, 0.542, 0.935), (0.104, 0.508, 0.855), 0.042),
             ((0.078, 0.546, 0.898), (0.092, 0.516, 0.822), 0.040), ((0.071, 0.546, 0.864), (0.080, 0.522, 0.790), 0.036), ((0.090, 0.495, 0.935), (0.118, 0.440, 0.860), 0.050),
             ((0.084, 0.495, 0.885), (0.106, 0.455, 0.800), 0.050), ((0.070, 0.505, 0.850), (0.080, 0.480, 0.772), 0.044)]
    for s in (1, -1):
        m.add(touffe(v, [((a[0] * s, a[1], a[2]), (b[0] * s, b[1], b[2]), w, (mix(SOMBRE, NOIR, 0.4), mix(BRUN, SOMBRE, 0.35))) for a, b, w in cadre], graine=8 + s,
                     leve=0.04, epais=0.15, colle=0.0, enfonce=0.006, forme="meche_courte"))
    return m


def brins(vol, liste, graine=1):
    """Poils fins : pointes à trois pans sans fond, [(racine, pointe, largeur, couleur racine, couleur pointe)]. Trois triangles chacune."""
    g = Geo()
    for a, b, W, c0, c1 in liste:
        p, n = vol.poser(a)
        d = _unit(np.asarray(b, float) - p)
        n = _unit(n - d * np.dot(n, d))
        s = np.cross(d, n)
        r = [g.vert(p - n * 0.004 + (s * math.cos(t) + n * math.sin(t)) * W / 2 * k, c0) for t, k in ((math.pi * 1.1, 1.0), (math.pi * 0.5, 0.8), (-math.pi * 0.1, 1.0))]
        t = g.vert(b, c1)
        for i, e in ((0, 0.88), (1, 1.12), (2, 0.6)):
            g.fc[len(g.f)] = [tuple(min(1.0, x * e) for x in c0) + (0.0,)] * 2 + [tuple(min(1.0, x * e) for x in c1) + (1.0,)]
            q = (r[i], r[(i + 1) % 3], t)
            if (g.v[q[1]] - g.v[q[0]]).cross(g.v[q[2]] - g.v[q[0]]).dot(sum((g.v[k] for k in r), Vector()) / 3 - sum((g.v[k] for k in q), Vector()) / 3) > 0:
                q = (q[1], q[0], q[2])
            g.face(q, POIL)
    return g


def bouche():
    v = Volume()
    v.chain([((0.046, 0.500, 0.840), 0.026), ((0.040, 0.545, 0.812), 0.027), ((0.014, 0.580, 0.796), 0.027)], k=0)
    v.ell((0.009, 0.585, 0.8130), (0.047, 0.035, 0.0125), k=0.010)                                    # lèvre du bas
    v.ell((0.013, 0.560, 0.828), (0.049, 0.053, 0.022), k=0.006)                                      # monte jusqu'à la lèvre du haut
    v.ell((0, 0.574, 0.782), (0.036, 0.032, 0.028), k=0.015)                                          # menton
    v.tranche(lambda p: _levre(p[..., 1]) + 0.0022 - p[..., 2], k=0.002)

    def coul(p, n):
        if n.z > 0.75 and p.z > lev(p.y) - 0.001 and abs(p.x) < 0.052 and p.y < 0.618:
            return NOIR
        if p.z > lev(p.y) - 0.0075 and p.y > 0.560:
            return LEVRE
        c = mix(mix(MUSEAU, NEZ, 0.35), mix(BLANC, NEZ, 0.45), pas(0.800, 0.780, p.z))
        return mix(c, SOMBRE, pas(0.545, 0.515, p.y))
    m = fini(v, 210, 0.0034, coul, doux=0.5, limites=[lambda p: p.z - lev(p.y) + 0.0075])
    d = griffe((0.0065, 0.5900, 0.8080), (0.0065, 0.5910, 0.8270), 0.0062, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0), plat=1.0, courbe_=0.0)
    d.add(griffe((0.0225, 0.5850, 0.8080), (0.0235, 0.5890, 0.8340), 0.0056, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0)))
    m.add(d.both())
    # barbe blanche : poils fins en éventail sur quatre rangs, de la commissure au menton
    rng, L = np.random.default_rng(3), []
    for n, z0, r0, z1, r1, t in ((34, 0.802, 0.057, 0.781, 0.066, 0.55), (36, 0.792, 0.058, 0.766, 0.067, 0.35), (34, 0.780, 0.052, 0.753, 0.061, 0.15), (26, 0.769, 0.040, 0.744, 0.048, 0.10)):
        for a in np.linspace(-1.60, 1.60, n):
            a += rng.uniform(-0.05, 0.05)
            s_, c_, e = math.sin(a), math.cos(a), rng.uniform(-0.008, 0.007)
            if t == 0.55 and abs(a) < 0.75:
                continue
            haut = 0.022 * abs(a / 1.6) ** 2
            L.append(((r0 * s_, 0.552 + 0.85 * r0 * c_, z0 + haut), (r1 * s_, 0.546 + 0.85 * r1 * c_, z1 + haut + e), 0.0105,
                      mix(BLANC, NEZ, 0.75), mix(BLANC, NEZ, min(1.0, t + 0.3 * rng.uniform(0, 1)))))
    m.add(brins(v, L))
    return m


def yeux():
    """Œil gauche : iris ambre dans une sclère brune presque noire, paupières lourdes."""
    dehors = [(0.0240, -0.0055), (0.0160, 0.0060), (0.0045, 0.0120), (-0.0070, 0.0125), (-0.0180, 0.0075), (-0.0240, -0.0005), (-0.0168, -0.0110), (-0.0045, -0.0150), (0.0070, -0.0145), (0.0168, -0.0112)]
    # la paupière coupe le tiers haut de l'iris : regard lourd, pas surpris
    dedans = [(0.0150, -0.0034), (0.0110, 0.0012), (0.0036, 0.0032), (-0.0045, 0.0036), (-0.0114, 0.0024), (-0.0147, -0.0010), (-0.0104, -0.0064), (-0.0031, -0.0086), (0.0044, -0.0084), (0.0109, -0.0062)]
    return oeil_amande(0.0162, srgb("#a5611c"), srgb("#3a1c0b"), dehors, dedans, mix(MASQUE, NOIR, 0.68), reflet=0.20, pupille=0.50, galbe=11.0)


def oreilles():
    """Grand pavillon rond et décollé : ourlet clair, gouttière, pli en Y, conque sombre."""
    b = math.radians(38)
    n, w = np.array((math.cos(b), math.sin(b), 0.0)), np.array((math.sin(b), -math.cos(b), 0.0))
    c, h = np.array(OREILLE) + w * 0.021 + n * 0.006, np.array((0.0, -0.10, 0.995))
    N = 16

    def P(rho, j, d, dx=0.0):
        a = 2 * math.pi * j / N
        u, v_ = math.cos(a), math.sin(a)                            # u : vers le bord libre ; v : vers le haut
        W = 0.040 * (1.0 - 0.14 * pas(0.2, -1.0, v_)) * (1.0 if u > 0 else 0.86)
        H = 0.056 * (1.0 if v_ > 0 else 0.98)
        return tuple(c + w * (u * W * rho + dx) + h * v_ * H * rho + n * (d + 0.010 * max(0.0, u) * rho))
    antihelix = lambda j: max(0.0, math.cos(2 * math.pi * j / N - 0.25)) ** 0.7
    secs = [[P(0.30, j, -0.030, -0.012) for j in range(N)], [P(0.74, j, -0.018) for j in range(N)], [P(0.97, j, -0.006) for j in range(N)], [P(1.0, j, 0.003) for j in range(N)],
            [P(0.91, j, 0.0065) for j in range(N)], [P(0.80, j, -0.005) for j in range(N)], [P(0.62 - 0.05 * antihelix(j), j, -0.008 + 0.017 * antihelix(j)) for j in range(N)],
            [P(0.40, j, -0.014, -0.004) for j in range(N)], [P(0.16, j, -0.018, -0.006) for j in range(N)]]
    m = cage(secs)
    dos, creux, fond = mix(OREILLE_C, MASQUE, 0.45), mix(OREILLE_C, MASQUE, 0.55), mix(MASQUE, NOIR, 0.45)
    tons = [dos, dos, mix(OREILLE_C, MASQUE, 0.2), OREILLE_C, mix(OREILLE_C, MASQUE, 0.35), creux, mix(MASQUE, NOIR, 0.15), fond]
    for k in range(len(m.f)):
        i, j = k // (2 * N), (k // 2) % N
        t = tons[i] if i < len(tons) else (dos if k < 2 * N * len(tons) + N else fond)
        if i == 5 and antihelix(j) > 0.45:
            t = mix(OREILLE_C, (1, 1, 1), 0.06)
        if i in (5, 6) and 6 <= j <= 9:                              # tragus : la lèvre avant de la conque
            t = mix(OREILLE_C, MASQUE, 0.30)
        ce = sum((m.v[q] for q in m.f[k][0]), Vector()) / 3
        m.fc[k] = tuple(min(1.0, x * (1 + 0.07 * _alea(ce, 6))) for x in t[:3])
    return m


# ----------------------------------------------------------------------------- mains et pieds
def _ongle(p, axe, n, L, W, col=ONGLE):
    """Ongle plat : un losange bombé posé sur la dernière phalange."""
    p, axe, n = (np.asarray(v, float) for v in (p, axe, n))
    axe = _unit(axe)
    n = _unit(n - axe * np.dot(n, axe))
    s = np.cross(axe, n)
    g = Geo()
    q = [g.vert(p + axe * L * a + s * W * b + n * c, col) for a, b, c in ((-0.5, -0.38, 0.0), (0.45, -0.42, 0.0), (0.45, 0.42, 0.0), (-0.5, 0.38, 0.0), (0.0, 0.0, W * 0.28))]
    for i in range(4):
        g.face((q[i], q[(i + 1) % 4], q[4]), DUR)
    return g


def _peau(p, n, z0, z1):
    """Peau des mains et des pieds : sombre sous le poignet, chaude et claire sur les phalanges."""
    c = mix(MAIN, MAIN_CLAIRE, 0.45 * max(0.0, n.z) + 0.25 * _al(p, 8))
    c = mix(c, MAIN_SOMBRE, 0.75 * pas(z0, z1, p.z) + 0.55 * pas(0.012, 0.003, p.z))
    return c


def main_poing(x):
    """Appui sur les phalanges : dos de la main dressé, quatre doigts repliés, pouce qui revient devant l'index."""
    y = POIGNET[1]
    v = Volume(sym=False)
    v.chain([((x, y - 0.006, 0.205), 0.050), ((x, y + 0.000, 0.150), 0.047)], k=0, sx=1.10)
    v.chain([((x, y + 0.002, 0.150), 0.042), ((x, y + 0.014, 0.102), 0.034)], k=0.02, sx=1.80)              # dos de la main
    v.ell((x, y - 0.012, 0.075), (0.056, 0.026, 0.044), k=0.015)                                             # paume
    doigts = [(0.0630, -0.014, 0.0185), (0.0215, 0.002, 0.0208), (-0.0215, 0.005, 0.0212), (-0.0630, -0.004, 0.0196)]
    for dx, dy, r in doigts:                                                                             # jointure, pli, phalange au sol
        v.chain([((x + dx * 0.94, y + 0.022 + dy, 0.094), r * 0.98), ((x + dx, y + 0.034 + dy, 0.058), r * 1.02), ((x + dx, y + 0.032 + dy, 0.034), r * 1.08),
                 ((x + dx, y - 0.008 + dy, 0.0200), r * 0.92)], k=0.0006)
    for a, b in zip(doigts, doigts[1:]):                                                                 # sillons entre les doigts
        m = x + (a[0] + b[0]) / 2
        v.cut_chain([((m, y + 0.044 + a[1], 0.096), 0.0010), ((m, y + 0.050 + a[1], 0.065), 0.0055), ((m, y + 0.044 + a[1], 0.020), 0.0075), ((m, y - 0.02, 0.004), 0.0060)], k=0.002, sx=0.8)
    v.chain([((x - 0.050, y - 0.002, 0.160), 0.0250), ((x - 0.088, y + 0.006, 0.112), 0.0200), ((x - 0.100, y + 0.034, 0.062), 0.0180), ((x - 0.080, y + 0.062, 0.030), 0.0155)], k=0.004)
    v.plane((0, 0, 0.0012), (0, 0, -1), k=0.002)

    def coul(p, n):
        e = min(abs(p.x - x - (a[0] + b[0]) / 2) for a, b in zip(doigts, doigts[1:]))
        c = _peau(p, n, 0.120, 0.170)
        return mix(c, mix(MAIN_SOMBRE, NOIR, 0.65), 0.9 * pas(0.0085, 0.0045, e) * pas(0.100, 0.080, p.z) * pas(0.0, 0.015, p.y - y))
    m = fini(v, 640, 0.0030, coul, doux=0.0, regul=0.0, nuance=0.09)
    # manchette : le poil descend sur le dos de la main
    L = [((x + a, y + 0.05, z), (x + a * 1.20, y + 0.062 - abs(a) * 0.35, z - l), 0.064, (mix(SOMBRE, NOIR, 0.35), mix(SOMBRE, BRUN, t)))
         for a, z, l, t in ((-0.026, 0.205, 0.092, 0.5), (0.036, 0.205, 0.095, 0.35), (0.006, 0.190, 0.090, 0.7), (0.062, 0.190, 0.082, 0.3))]
    m.add(touffe(v, L, graine=6, leve=0.02, epais=0.12, colle=0.0, enfonce=0.004, forme="meche_courte"))
    return m


def pied(x):
    """Pied préhensile : talon, quatre longs orteils séparés, gros orteil écarté vers l'intérieur."""
    y = CHEVILLE[1]
    v = Volume(sym=False)
    v.chain([((x, y, 0.135), 0.048), ((x, y - 0.006, 0.085), 0.046)], k=0)
    v.ell((x, y - 0.026, 0.040), (0.038, 0.050, 0.040), k=0.02)                                              # talon
    v.chain([((x, y + 0.010, 0.080), 0.042), ((x + 0.006, y + 0.110, 0.044), 0.032)], k=0.03, sx=1.60)       # cou-de-pied
    orteils = [(0.0640, 0.206, 0.0152), (0.0265, 0.238, 0.0170), (-0.0110, 0.250, 0.0174), (-0.0480, 0.238, 0.0168)]
    for dx, L, r in orteils:
        v.chain([((x + dx * 0.80, y + 0.105, 0.045), r * 1.08), ((x + dx, y + L - 0.060, 0.046), r * 1.05), ((x + dx * 1.08, y + L - 0.012, 0.0175), r)], k=0.0010)
    v.chain([((x - 0.030, y + 0.040, 0.050), 0.031), ((x - 0.070, y + 0.104, 0.038), 0.0225), ((x - 0.088, y + 0.166, 0.0205), 0.0185)], k=0.008)
    v.plane((0, 0, 0.0012), (0, 0, -1), k=0.002)
    m = fini(v, 520, 0.0033, lambda p, n: _peau(p, n, 0.070, 0.120), doux=0.3, regul=0.05, nuance=0.08)
    for dx, L, r in orteils:
        q, n = v.poser((x + dx * 1.08, y + L - 0.006, 0.034))
        m.add(_ongle(q + n * 0.0008, (dx * 0.2, 1.0, -0.75), n, 0.0155, 0.0165))
    q, n = v.poser((x - 0.091, y + 0.172, 0.040))
    m.add(_ongle(q + n * 0.0008, (-0.25, 1.0, -0.45), n, 0.0175, 0.0200))
    return m


# ----------------------------------------------------------------------------- membres
def epaule_haut():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x + 0.004, 0.262, 0.850), (0.082, 0.102, 0.108), k=0)                                              # deltoïde
    u.chain([((x + 0.002, 0.255, 0.80), 0.086), ((x, 0.212, 0.590), 0.071)], k=0.04)
    u.ell((x + 0.002, 0.195, 0.700), (0.062, 0.062, 0.105), k=0.025, pitch=10)                               # triceps
    u.ell((x, 0.290, 0.710), (0.056, 0.050, 0.090), k=0.02, pitch=10)                                        # biceps
    return u


def _pousse(a, b, x, ecart=0.25):
    """Poil d'un membre : le long de l'os, en s'ouvrant un peu vers l'extérieur et l'arrière."""
    d = Vector(b) - Vector(a)
    d.normalize()

    def f(p):
        return (d.x + ecart * (p[0] - x) / 0.08, d.y - 0.10, d.z)
    return f


def avant():
    x = EPAULE[0]
    u = epaule_haut()
    haut = fini(u, 150, 0.0070, robe, doux=0.7)
    # l'intérieur du bras reste ras : les mèches y sont enfouies dans le flanc
    r = Pelage(ou=lambda p, n: 1.0 if n.z < 0.90 and p.z > 0.60 and not (n.x < -0.55 and p.z > 0.72) else 0.0, sens=_pousse(EPAULE, COUDE, x), long=0.172, large=0.108,
               couleur=poil, leve=0.05, epais=0.17, pas=(0.44, 0.70), forme="meche_courte", droit=True, courbure=0.04, desordre=0.09, nuance=0.13, enfonce=0.006)
    haut.add(pans(meches(u, r, nuage(u, 0.009), 11), r))
    b = Volume(sym=False)
    b.chain([((x, 0.210, 0.580), 0.074), ((x, 0.246, 0.440), 0.078), ((x, 0.296, 0.255), 0.056), ((x, 0.318, 0.165), 0.045)], k=0)
    b.ell((x + 0.012, 0.225, 0.490), (0.074, 0.076, 0.105), k=0.03, pitch=16)
    bas = fini(b, 130, 0.0065, robe, doux=0.6)
    r = Pelage(ou=lambda p, n: 1.0 if 0.190 < p.z < 0.60 else 0.0, sens=_pousse(COUDE, POIGNET, x, 0.18), long=lambda p: 0.155 - 0.045 * pas(0.38, 0.24, p.z), large=lambda p: 0.098 - 0.030 * pas(0.38, 0.24, p.z),
               couleur=poil, leve=0.06, epais=0.17, pas=(0.44, 0.70), forme="meche_courte", droit=True, courbure=0.04, desordre=0.09, nuance=0.13, enfonce=0.006)
    bas.add(pans(meches(b, r, nuage(b, 0.008), 12), r))
    return haut, bas, main_poing(x)


def cuisse():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x + 0.006, -0.285, 0.590), (0.084, 0.118, 0.125), k=0)
    u.chain([((x + 0.004, -0.250, 0.560), 0.096), ((x + 0.002, -0.208, 0.395), 0.078)], k=0.04)
    u.ell((x + 0.004, -0.325, 0.500), (0.070, 0.066, 0.110), k=0.03, pitch=16)                               # arrière de la cuisse
    return u


def arriere():
    x = HANCHE[0]
    u = cuisse()
    haut = fini(u, 150, 0.0070, robe, doux=0.7)
    r = Pelage(ou=lambda p, n: 1.0 if n.z < 0.90 and p.z > 0.40 and not (n.x < -0.55 and p.z > 0.50) else 0.0, sens=_pousse(HANCHE, GENOU, x), long=0.172, large=0.108,
               couleur=poil, leve=0.05, epais=0.17, pas=(0.44, 0.70), forme="meche_courte", droit=True, courbure=0.04, desordre=0.09, nuance=0.13, enfonce=0.006)
    haut.add(pans(meches(u, r, nuage(u, 0.009), 13), r))
    b = Volume(sym=False)
    b.chain([((x, -0.206, 0.385), 0.074), ((x, -0.262, 0.270), 0.074), ((x, -0.325, 0.170), 0.054), ((x, -0.345, 0.115), 0.046)], k=0)
    b.ell((x + 0.004, -0.300, 0.270), (0.064, 0.062, 0.085), k=0.03, pitch=-24)                              # mollet
    bas = fini(b, 120, 0.0065, robe, doux=0.6)
    r = Pelage(ou=lambda p, n: 1.0 if 0.155 < p.z < 0.40 else 0.0, sens=_pousse(GENOU, CHEVILLE, x, 0.18), long=lambda p: 0.150 - 0.045 * pas(0.30, 0.18, p.z), large=lambda p: 0.096 - 0.026 * pas(0.30, 0.18, p.z),
               couleur=poil, leve=0.06, epais=0.17, pas=(0.44, 0.70), forme="meche_courte", droit=True, courbure=0.04, desordre=0.09, nuance=0.13, enfonce=0.006)
    bas.add(pans(meches(b, r, nuage(b, 0.008), 14), r))
    return haut, bas, pied(x)


# ----------------------------------------------------------------------------- dos
_R = Euler((math.radians(PENTE), 0, 0)).to_matrix()


def dos_monte(q):
    """Du gabarit commun du dos (y -0,5 à 0,5 ; demi-largeur 0,25) au chimpanzé monté."""
    return _R @ Vector((q[0] * ECHELLE_DOS[0], q[1] * ECHELLE_DOS[1], q[2] * ECHELLE_DOS[2])) + Vector(DOS)


def dos_gabarit(p):
    q = _R.transposed() @ (Vector(p) - Vector(DOS))
    return Vector((q.x / ECHELLE_DOS[0], q.y / ECHELLE_DOS[1], q.z / ECHELLE_DOS[2]))


def dos():
    """Cape dorsale : grandes lames étagées des épaules aux reins, à bord clair. Sur un autre corps, un voile de peau les porte."""
    v = tronc()
    pts = nuage(v, 0.010)
    r = Pelage(ou=lambda p, n: 1.0 if n.z > 0.45 and abs(p.x) < 0.125 and -0.25 < p.y < 0.26 else 0.0, sens=sens_dos, long=0.190, large=0.118,
               couleur=lambda p: (poil(p)[0], mix(poil(p)[1], CLAIR, 0.35)), leve=0.10, epais=0.15, pas=(0.44, 0.70), droit=True, courbure=0.04, desordre=0.09, nuance=0.13, enfonce=0.004)
    g = Geo()
    voile = Volume()                                                   # enfoui dans le dos du chimpanzé, visible ailleurs
    voile.ell((0, 0.02, -0.085), (0.150, 0.44, 0.060), k=0)
    g.add(fini(voile, 90, 0.016, lambda p, n: robe(dos_monte(p))))
    g.add(pans(meches(v, r, pts, 21, ensemble()), r).mapped(dos_gabarit))
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=74, pitch=0, roll=-2)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS, None, dict(pitch=PENTE, scale=ECHELLE_DOS)),
            ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.045, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.060, 0.0), "Foot")])
    if veut("dos"):
        a.piece("dos", (0, 0, 0), [("Dos", dos(), (0, 0, 0), None)])
    return a


def pieces():
    # pas de queue : pièce vide (fiche sans modèle)
    return animal().pieces
