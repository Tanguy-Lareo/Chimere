"""Crocodile : modèle définitif, d'après l'artwork 18 (en bas à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image par projection (caméra -56°, 7°) : dos 0,60 m, ventre à 0,04 du sol, sommet du crâne 0,63, œil (0,54 ; 0,60),
bout du museau (0,87 ; 0,49), ganache (0,38 ; 0,40), appuis à 0,33 de l'axe, queue de 2,3 m enroulée vers la droite.
"""
import math

import numpy as np

from atelier import *
from varan import oeil_rond, trou

A = "crocodile"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#15130d")
JOINT = srgb("#2c281b")       # fond sombre entre les plaques
VERT = srgb("#6d694f")        # dos, dessus des pattes
VERT_SOMBRE = srgb("#484836")
VERT_CLAIR = srgb("#968e70")
OLIVE = srgb("#7f7447")       # taches des flancs
OCRE = srgb("#937b4c")        # bas des flancs
SABLE = srgb("#a88e62")       # ventre, gorge, mâchoire
SABLE_CLAIR = srgb("#c2a77a")
SABLE_SOMBRE = srgb("#77603a")
GRIFFE_C, GRIFFE_P = srgb("#2e2b2b"), srgb("#5e5856")
OS_C = srgb("#e2d3b2")
CHAIR = srgb("#7d4a3c")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.275, -0.450, 0.352), (0.275, -0.335, 0.192), (0.275, -0.490, 0.057)
EPAULE, COUDE, POIGNET = (0.265, 0.195, 0.358), (0.265, 0.085, 0.215), (0.265, 0.235, 0.085)
COU, TETE, QUEUE, CORPS = (0, 0.300, 0.400), (0, 0.440, 0.485), (0, -0.620, 0.295), (0, 0, 0.31)
MACHOIRE = (0, 0.440, 0.500)
DOS = (0, -0.05, 0.530)      # sous la peau : sur une autre échine, les écus affleurent au lieu de s'enfoncer


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(23 * p[1] + 17 * p[2] + a) * math.cos(19 * p[2] - 21 * x + 2.1 * a) + math.sin(41 * p[1] - 37 * p[2] + 3.3 * a + 29 * x))


# Hauteur où le vert laisse la place au sable, de la queue à la gorge
_flanc = courbe([(-2.6, 0.02), (-1.5, 0.12), (-1.0, 0.165), (-0.6, 0.205), (-0.1, 0.215), (0.15, 0.27), (0.30, 0.36), (0.42, 0.44)])


def teinte_flanc(p, n, i=0, j=0):
    """Robe de camouflage : vert de vase en haut, olive et ocre par plaques entières sur le flanc, sable dessous."""
    h = p.z - float(_flanc(p.y))
    k = _al((p.x, p.y * 1.0, p.z), 3 + 0.37 * i + 1.9 * j)
    if h < 0:
        return mix(mix(SABLE, SABLE_CLAIR, 0.55 * max(0.0, k)), SABLE_SOMBRE, 0.55 * pas(-0.03, -0.20, h) + 0.25 * max(0.0, -k))
    if h < 0.075:
        return mix(OCRE, SABLE, 0.6) if k > 0.12 else mix(OLIVE, OCRE, 0.5) if k > -0.20 else VERT
    if h < 0.155:
        return mix(OLIVE, OCRE, 0.35) if k > 0.30 else OLIVE if k > 0.05 else mix(VERT, VERT_SOMBRE, min(1.0, 1.7 * max(0.0, -k)))
    c = mix(VERT, VERT_CLAIR, min(1.0, 0.9 * k)) if k > 0 else mix(VERT, VERT_SOMBRE, min(1.0, -1.7 * k))
    return mix(c, VERT_CLAIR, 0.30 * pas(0.3, 1.0, n.z))


def fond(p, n):
    """Peau sous les plaques : la teinte du flanc, en ombre."""
    return mix(teinte_flanc(p, n), JOINT, 0.45)


# ----------------------------------------------------------------------------- tronc et cou
def tronc():
    v = Volume()
    v.chain([((0, 0.360, 0.420), 0.160), ((0, 0.240, 0.380), 0.196), ((0, 0.0, 0.338), 0.225), ((0, -0.280, 0.327), 0.238),
             ((0, -0.540, 0.325), 0.203), ((0, -0.660, 0.365), 0.135)], k=0, sx=1.17)      # croupe relevée : en porte-à-faux, elle raclait les bosses
    v.ell((0.140, 0.175, 0.390), (0.105, 0.135, 0.120), k=0.05)                                           # épaule
    v.ell((0.140, -0.460, 0.375), (0.105, 0.150, 0.125), k=0.05)                                          # hanche
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.230, 0.385), 0.192), ((0, 0.360, 0.445), 0.160), ((0, 0.455, 0.500), 0.120)], k=0, sx=1.08)
    v.chain([((0, 0.26, 0.330), 0.150), ((0, 0.42, 0.425), 0.092), ((0, 0.540, 0.440), 0.045)], k=0.05, sx=1.15)          # gorge
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
    return _tout


# Axe des anneaux, de la nuque au bassin ; les anneaux de la queue prolongent la série.
AXE = [(0, 0.460, 0.480), (0, 0.360, 0.430), (0, 0.240, 0.380), (0, 0.0, 0.334), (0, -0.280, 0.327), (0, -0.540, 0.323), (0, -0.700, 0.302)]
PAS = 0.098
ANNEAUX = [0.175 + PAS * i for i in range(11)]
FLANC = [(61, 78, 0), (78, 95, 0), (95, 113, 0), (113, 140, 0), (140, 179, 0)]


def _rang3(p):
    """Troisième rang de carènes : au milieu du tronc seulement."""
    return 0.034 * pas(-0.52, -0.40, p.y) * pas(0.20, 0.08, p.y)


def _sous(v, e=0.008):
    """La peau, en retrait de e sous les plaques : une facette plate ne doit pas les traverser."""
    return v.releve(lambda P: -e, 0.0)


def _flancs():
    """Tronc et pattes fondus : les plaques montent sur l'arrondi que le jeu taille à la naissance des membres."""
    v = Volume()
    v.ajoute(ensemble(), 0)
    for m in (haut_avant(), haut_arriere()):
        v.ajoute(m, 0.05)
    return v


def _hors(*vols, marge=0.004):
    return lambda p: all(v.d(np.array([[abs(p[0]), p[1], p[2]]]))[0] > marge for v in vols)


def corps():
    v = tronc()
    pres = _hors(haut_avant(), haut_arriere(), marge=0.055)
    # au ras des membres, la peau reste nue : mêmes taches, sans l'ombre des joints
    peau = lambda p, n: fond(p, n) if pres(p) else mix(teinte_flanc(p, n, int(p.y * 11 + 40), int(p.z * 13)), JOINT, 0.10)
    m = filets(fini(_sous(v), 480, 0.0110, peau, doux=0.5, regul=0.4, nuance=0.10))
    m.add(cuirasse(_flancs(), AXE, ANNEAUX, [(2, 22, 0.022), (22, 43, 0.020), (43, 61, _rang3)] + FLANC, teinte_flanc, haut=0.006, joint=0.004, eclat=1.15, coins=_hors(haut_avant(), haut_arriere(), marge=0.010)))
    return m


def dos():
    """Cuirasse dorsale : deux doubles rangs d'écus carénés. Sur une autre échine, chaque écu garde sa jupe."""
    k = lambda h: lambda p: h * (0.75 + 0.25 * pas(-0.55, -0.2, p.y) * pas(0.30, 0.1, p.y))
    sombre = lambda p, n, i, j: mix(teinte_flanc(p, n, i, j), OCRE, 0.18)
    return cuirasse(ensemble(), AXE, ANNEAUX, [(1, 22.5, k(0.046)), (22.5, 43.5, k(0.042))], sombre, joint=0.004, haut=0.007, jupe=0.055)


def cou():
    v = encolure()

    def col(p, n):
        return mix(fond(p, n), NOIR, 0.35 * pas(0.40, 0.44, p.y))
    m = filets(fini(_sous(v), 380, 0.0085, col, doux=0.5, regul=0.4, nuance=0.08))
    m.add(cuirasse(ensemble(), AXE, [0.0, 0.080, 0.175], [(3, 24, 0.040), (24, 45, 0.036), (45, 61, 0)] + FLANC, teinte_flanc, joint=0.004))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.1010, 0.545, 0.5930)
OREILLE = (0.1080, 0.455, 0.592)
_levre = courbe([(0.34, 0.515), (0.40, 0.528), (0.44, 0.533), (0.48, 0.522), (0.52, 0.498), (0.57, 0.485), (0.62, 0.487), (0.665, 0.476), (0.70, 0.476),
                 (0.745, 0.491), (0.785, 0.481), (0.83, 0.482), (0.90, 0.490)])
_large = courbe([(0.36, 0.150), (0.42, 0.158), (0.50, 0.140), (0.56, 0.113), (0.62, 0.094), (0.70, 0.078), (0.745, 0.071), (0.80, 0.080), (0.84, 0.068), (0.875, 0.040)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.465, 0.545), (0.135, 0.115, 0.074), k=0)                                                  # arrière du crâne, plat
    v.chain([((0, 0.500, 0.545), 0.074), ((0, 0.600, 0.525), 0.060), ((0, 0.710, 0.508), 0.046), ((0, 0.815, 0.508), 0.043)], k=0.03, sx=1.45)
    for y, z, r in ((0.560, 0.510, 0.034), (0.625, 0.510, 0.030), (0.690, 0.500, 0.028), (0.800, 0.505, 0.030)):    # lèvre en festons
        v.ell((float(_large(y)) - r * 0.9, y, z), (r * 0.95, 0.046, r), k=0.018)
    v.ell((0.030, 0.845, 0.505), (0.042, 0.032, 0.032), k=0.012)
    v.ell((0.030, 0.812, 0.546), (0.027, 0.036, 0.018), k=0.014)                                          # naseaux en bosse
    v.chain([((0.100, 0.430, 0.597), 0.024), ((0.104, 0.490, 0.609), 0.024), ((0.098, 0.548, 0.6125), 0.021), ((0.074, 0.600, 0.588), 0.013)], k=0.010)   # arcade
    v.chain([((0.045, 0.600, 0.578), 0.012), ((0.038, 0.700, 0.548), 0.010), ((0.034, 0.780, 0.545), 0.009)], k=0.014)      # crêtes du chanfrein
    v.cut_ell((0.128, 0.547, 0.594), (0.026, 0.034, 0.0185), k=0.006, yaw=-14)                            # orbite
    v.cut_chain([((0.150, 0.420, 0.578), 0.012), ((0.140, 0.500, 0.580), 0.010)], k=0.010)                # sillon de la tempe
    v.cut_chain([((0, 0.42, 0.655), 0.040), ((0, 0.58, 0.640), 0.034)], k=0.03)                           # front creux entre les yeux
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    return v


def tete():
    v = crane()
    levre = lambda p: p.z - lev(p.y) - 0.0012 - 0.0028 * pas(0.50, 0.58, p.y)
    bas = lambda p: p.z - lev(p.y) - 0.026 - 0.006 * math.sin(75 * p.y)

    def face(p, n):
        if (levre(p) < 0 or n.z < -0.80) and p.y > 0.43:
            return NOIR
        if p.y < 0.40 and p.z < 0.56:
            return mix(VERT, JOINT, 0.35)                                                                # nuque : se perd dans le cou
        k = _al((p.x * 1.3, p.y * 1.3, p.z * 1.3), 4)
        if bas(p) < 0 and p.y > 0.50:
            return mix(OLIVE, OCRE, 0.65 + 0.35 * k)
        c = mix(VERT, VERT_CLAIR, 0.45 + 0.55 * k) if k > -0.25 else mix(VERT, VERT_SOMBRE, 0.5)
        c = mix(c, OLIVE, 0.30 * pas(0.57, 0.52, p.z))
        o = Vector((abs(p.x), p.y, p.z)) - Vector(OEIL)
        return mix(c, NOIR, 0.75 * pas(0.040, 0.018, o.length))
    m = filets(fini(v, 900, 0.0050, face, doux=0.4, nuance=0.13, regul=0.35, limites=[levre, (bas, 0.2, 0.012)]))
    ids = mosaique(m, lambda p: 0.040 if p.y < 0.74 else 0.032, lambda p, n: levre(p) > 0.001 and p.y > 0.41, graine=3, ecart=0.16)
    m.add(nervures(m, 0.0020, eclat=0.45, mini=0.004, groupes=ids))
    for s in (1, -1):
        q, n = v.poser((0.034 * s, 0.812, 0.572))
        m.add(trou(q, n, (-0.5 * s, 1.0, 0.0), 0.0075, VERT_CLAIR, 1.6))
    d = Geo()
    for y, L, r in ((0.560, 0.015, 0.0045), (0.586, 0.022, 0.0060), (0.683, 0.040, 0.0095), (0.713, 0.022, 0.0062), (0.790, 0.040, 0.0095), (0.824, 0.022, 0.0064), (0.848, 0.018, 0.0055)):
        x = float(_large(y)) - 0.010
        d.add(griffe((x, y, lev(y) + 0.007), (x + 0.007, y - 0.002, lev(y) + 0.005 - L), r, col=OS_C, pointe=mix(OS_C, (1, 1, 1), 0.3), haut=(0, 1, 0), plat=0.85, courbe_=0.10))
    d.add(griffe((0.018, 0.872, lev(0.87) + 0.007), (0.019, 0.878, lev(0.87) - 0.020), 0.0060, col=OS_C, pointe=OS_C, haut=(1, 0, 0), plat=0.85, courbe_=0.05))
    m.add(d.both())
    return m


def machoire():
    v = Volume()
    v.ell((0.098, 0.432, 0.460), (0.084, 0.100, 0.074), k=0)                                              # muscle de la mâchoire, énorme
    v.chain([((0.085, 0.480, 0.455), 0.058), ((0.070, 0.600, 0.445), 0.040), ((0.052, 0.720, 0.458), 0.031), ((0.040, 0.835, 0.466), 0.027)], k=0.03)
    v.chain([((0, 0.440, 0.440), 0.055), ((0, 0.580, 0.432), 0.045), ((0, 0.720, 0.450), 0.032), ((0, 0.840, 0.464), 0.026)], k=0.04, sx=1.4)
    v.ell((0.030, 0.846, 0.468), (0.040, 0.026, 0.024), k=0.012)
    v.tranche(lambda p: _levre(p[..., 1]) - 0.0010 - 0.006 * np.clip((p[..., 1] - 0.55) / 0.05, 0, 1) - p[..., 2], k=0.002)
    return v


def bouche():
    v = machoire()
    bord = lambda p: p.z - lev(p.y) + 0.0020 + 0.0085 * pas(0.52, 0.60, p.y)

    def col(p, n):
        if bord(p) > 0:
            return mix(NOIR, CHAIR, 0.35)
        k = _al((p.x * 1.3, p.y * 1.3, p.z * 1.3), 7)
        c = mix(SABLE, SABLE_CLAIR, 0.8 * k) if k > 0 else mix(SABLE, OCRE, -0.7 * k)
        c = mix(c, mix(OLIVE, VERT, 0.4), 0.85 * pas(-0.012, 0.006, p.z - 0.452 + 0.10 * (p.y - 0.42) + 0.012 * k) * pas(0.60, 0.50, p.y))
        c = mix(c, JOINT, 0.65 * pas(0.366, 0.346, p.y))                                                  # l'angle de la mâchoire se détache du cou
        return mix(c, SABLE_SOMBRE, 0.45 * pas(-0.2, -0.9, n.z))
    m = filets(fini(v, 270, 0.0055, col, limites=[bord], doux=0.4, nuance=0.12, regul=0.35))
    ids = mosaique(m, 0.062, lambda p, n: bord(p) < 0, graine=5, ecart=0.14)
    m.add(nervures(m, 0.0018, eclat=0.55, mini=0.004, groupes=ids))
    d = Geo()
    for y, L, r in ((0.612, 0.024, 0.0050), (0.640, 0.036, 0.0070), (0.735, 0.028, 0.0052), (0.760, 0.040, 0.0072)):
        x = float(_large(y)) - 0.016
        d.add(griffe((x, y, lev(y) - 0.012), (x + 0.004, y - 0.002, lev(y) - 0.010 + L), r, col=OS_C, pointe=mix(OS_C, (1, 1, 1), 0.3), haut=(0, 1, 0), plat=0.85, courbe_=0.08))
    m.add(d.both())
    return m


def yeux():
    return oeil_rond(0.0225, IRIS=srgb("#d9a91c"), IRIS2=srgb("#8a5a12"), PAUP=srgb("#45412f"), PAUP2=srgb("#8a8062"), haut=0.52, pupille=13)


def oreilles():
    """Clapet auriculaire : repli couché derrière l'œil. Origine : le conduit."""
    o = np.array(OREILLE)
    return boudin([tuple(o + (0.012, 0.045, 0.000)) + (0.004,), tuple(o + (0.018, 0.015, 0.004)) + (0.011,), tuple(o + (0.018, -0.020, 0.002)) + (0.011,), tuple(o + (0.010, -0.055, -0.006)) + (0.003,)],
                  lambda t, j, p: VERT, n=6, plat=0.7, axe=(0, 0, 1), mat=ROBE, nuance=0.10)


def _avance(g):
    """Museau allongé d'un dixième devant l'œil, mesure prise sur l'image."""
    for v in g.v:
        v.y += 0.11 * max(0.0, v.y - 0.545)
    return g


# ----------------------------------------------------------------------------- pattes
def patte_col(p, n, i=0, j=0):
    k = _al(p, 8 + 0.41 * i + 1.3 * j)
    c = mix(VERT, OLIVE, 0.55 * max(0.0, k)) if k > 0 else mix(VERT, VERT_SOMBRE, -0.75 * k)
    return mix(c, VERT_CLAIR, 0.40 * pas(0.1, 0.9, n.z))


def _membre(haut, bas, axe_b, ann_b):
    """Haut à grands pans, d'une peau que le jeu soude au tronc ; bas cerclé de plaques, comme le corps."""
    h = filets(fini(haut, 130, 0.0075, patte_col, doux=0.45, regul=0.35, nuance=0.16))
    rangs = [(a, a + 60, 0) for a in range(-210, 150, 60)]
    b = filets(fini(_sous(bas, 0.005), 80, 0.0075, lambda p, n: mix(patte_col(p, n), JOINT, 0.45), doux=0.5, regul=0.4, nuance=0.08))
    return h, b.add(cuirasse(bas, axe_b, ann_b, rangs, patte_col, ref=(1, 0, 0), cotes=(1,), ou=_hors(tronc()), joint=0.003, haut=0.003, leve=0.005))


def _pied(cx, cy, tz, doigts):
    """Pied ventru et plat ; doigts courts, plissés, à grosses griffes sombres."""
    v = Volume(sym=False)
    v.chain([((cx, cy - 0.005, tz + 0.015), 0.064), ((cx + 0.002, cy + 0.020, 0.058), 0.066)], k=0)
    v.ell((cx + 0.004, cy + 0.040, 0.044), (0.094, 0.082, 0.048), k=0.03)
    bouts = []
    for ang, L, r in doigts:
        a = math.radians(ang)
        d = np.array((math.sin(a), math.cos(a), 0.0))
        o = np.array((cx + 0.003, cy + 0.025, 0.0)) + d * 0.045
        v.chain([(tuple(o + (0, 0, 0.046)), r * 1.12), (tuple(o + d * L * 0.55 + (0, 0, 0.042)), r * 1.05), (tuple(o + d * L + (0, 0, 0.028)), r * 0.95)], k=0.005)
        bouts.append((o, d, L, r))
    v.plane((0, 0, 0.0015), (0, 0, -1), k=0.002)

    def col(p, n):
        if p.z < 0.004:
            return NOIR
        loin_ = min((np.linalg.norm(np.array((p.x, p.y, 0.0)) - o - d * L) for o, d, L, r in bouts))
        return mix(patte_col(p, n), VERT_SOMBRE, 0.45 * pas(0.040, 0.012, loin_))
    m = filets(fini(v, 460, 0.0045, col, doux=0.3, regul=0.25, nuance=0.12))
    for o, d, L, r in bouts:
        b = o + d * (L + r * 0.45) + (0, 0, 0.027)
        m.add(griffe(b, b + d * 0.060 + (0, 0, -0.0255), 0.0205, plat=0.70, courbe_=0.55, col=GRIFFE_C, pointe=GRIFFE_P))
    return m


def haut_avant():
    x = EPAULE[0]
    h = Volume(sym=False)
    h.ell((x + 0.004, 0.205, 0.365), (0.090, 0.092, 0.098), k=0, pitch=25)
    return h.chain([((x + 0.014, 0.200, 0.355), 0.088), ((x + 0.040, 0.135, 0.285), 0.086), ((x + 0.058, 0.080, 0.225), 0.083)], k=0.04)


def avant():
    x, h = EPAULE[0], haut_avant()
    b = Volume(sym=False).chain([((x + 0.055, 0.080, 0.235), 0.083), ((x + 0.066, 0.115, 0.170), 0.080), ((x + 0.062, 0.205, 0.105), 0.063), ((x + 0.060, 0.232, 0.080), 0.060)], k=0)
    m = _membre(h, b, [(x + 0.052, 0.062, 0.275), (x + 0.060, 0.092, 0.205), (x + 0.064, 0.160, 0.135), (x + 0.060, 0.232, 0.080), (x + 0.060, 0.255, 0.060)],
                [0.030, 0.088, 0.146, 0.205])
    return m[0], m[1], _pied(x + 0.060, POIGNET[1], POIGNET[2], [(-54, 0.052, 0.0250), (-20, 0.074, 0.0265), (13, 0.078, 0.0270), (48, 0.064, 0.0250)])


def haut_arriere():
    x = HANCHE[0]
    h = Volume(sym=False)
    h.ell((x + 0.014, -0.460, 0.350), (0.104, 0.112, 0.122), k=0, pitch=-20)
    return h.chain([((x + 0.016, -0.450, 0.340), 0.104), ((x + 0.055, -0.338, 0.205), 0.084)], k=0.04)


def arriere():
    x, h = HANCHE[0], haut_arriere()
    b = Volume(sym=False).chain([((x + 0.055, -0.338, 0.208), 0.086), ((x + 0.064, -0.372, 0.155), 0.081), ((x + 0.062, -0.455, 0.092), 0.066), ((x + 0.060, -0.485, 0.066), 0.062)], k=0)
    m = _membre(h, b, [(x + 0.052, -0.322, 0.255), (x + 0.060, -0.348, 0.188), (x + 0.063, -0.410, 0.122), (x + 0.060, -0.475, 0.072), (x + 0.060, -0.490, 0.055)],
                [0.025, 0.080, 0.135, 0.190])
    return m[0], m[1], _pied(x + 0.060, CHEVILLE[1], CHEVILLE[2], [(-50, 0.052, 0.0250), (-18, 0.080, 0.0265), (14, 0.086, 0.0270), (48, 0.070, 0.0250)])


# ----------------------------------------------------------------------------- queue
PTS_QUEUE = [((0, -0.500, 0.325), 0.208), ((0, -0.700, 0.302), 0.192), ((-0.010, -0.880, 0.262), 0.180), ((-0.050, -1.050, 0.228), 0.155), ((-0.140, -1.190, 0.190), 0.131),
             ((-0.280, -1.265, 0.155), 0.110), ((-0.440, -1.260, 0.125), 0.091), ((-0.600, -1.190, 0.100), 0.075), ((-0.710, -1.080, 0.080), 0.061),
             ((-0.765, -0.945, 0.060), 0.048), ((-0.760, -0.810, 0.045), 0.034), ((-0.700, -0.700, 0.030), 0.018), ((-0.645, -0.655, 0.022), 0.009)]
Q2, Q3 = (-0.085, -1.110, 0.213), (-0.440, -1.260, 0.125)
_axe = np.array([p[:2] for p, _ in PTS_QUEUE])
_long = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(_axe, axis=0), axis=1))])


def deroule(p):
    """Point de la queue ramené sur une queue droite, pour que la robe suive la courbe."""
    q, best = np.array((p.x, p.y)), None
    for i in range(len(_axe) - 1):
        e = _axe[i + 1] - _axe[i]
        t = min(1.0, max(0.0, float((q - _axe[i]) @ e / (e @ e))))
        d = float(np.linalg.norm(q - _axe[i] - t * e))
        if best is None or d < best[0]:
            best = (d, _long[i] + t * (_long[i + 1] - _long[i]))
    return Vector((best[0], -0.50 - best[1], p.z))


def queue():
    """Lourde, cerclée de plaques, deux crêtes qui s'effilent ; roulée vers la droite, le jeu la déroule en marche."""
    segs = []
    nu = lambda p, n: fond(deroule(p), n)
    plaque = lambda p, n, i, j: teinte_flanc(deroule(p), n, i, j)
    # joints en travers : pas proportionnel au rayon, suite unique pour les trois tronçons
    L3 = np.concatenate([[0], np.cumsum([np.linalg.norm(np.subtract(b[0], a[0])) for a, b in zip(PTS_QUEUE, PTS_QUEUE[1:])])])
    joints, u = [], 0.150
    while u < L3[-1] + 0.03:
        joints.append(min(u, L3[-1] - 0.004))
        u += max(0.055, 0.038 + 0.32 * float(np.interp(u, L3, [r for _, r in PTS_QUEUE])))
    c2, c3 = float(np.interp(3.4, range(13), L3)), float(L3[6])
    entier = Volume(sym=False).chain(PTS_QUEUE, k=0)
    axe = [p for p, _ in PTS_QUEUE]
    for a, b, tris, u0, u1 in ((0, 4, 75, 0, c2), (3, 7, 58, c2, c3), (6, 13, 105, c3, 9)):
        s = Volume(sym=False).chain(PTS_QUEUE[a:b + 1], k=0)
        m = filets(fini(_sous(s, 0.006 if a < 6 else 0.002), tris, 0.0090 if a < 6 else 0.0060, nu, doux=0.4, regul=0.4, nuance=0.08))
        i0 = max(0, sum(1 for j in joints if (j < u0)) - 0)
        ann = [j for j in joints if u0 <= j < u1] + [j for j in joints if j >= u1][:1]
        r = float(np.interp(ann[0], L3, [r for _, r in PTS_QUEUE]))
        k = 0.26 * r if a else 0.046
        rangs = [(2, 24, lambda p, k=k: k), (24, 48, lambda p, k=k: 0.9 * k), *([(48, 76, 0), (76, 106, 0), (106, 142, 0)] if a < 6 else [(48, 92, 0), (92, 140, 0)])] + ([(142, 179, 0)] if a < 3 else [])
        m.add(cuirasse(entier, axe, ann, rangs, lambda p, n, i, j, i0=i0: plaque(p, n, i + i0, j), biseau=a == 0, haut=0.005 if a < 6 else 0.002, leve=0.004 if a < 6 else 0.002, joint=0.005))
        segs.append(m)
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=16, roll=6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", (0, TETE[1], TETE[2] + 0.018))])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", _avance(tete()), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", _avance(bouche()), MACHOIRE, None)])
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
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.045, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        a.piece("dos", DOS, [("Dos", dos(), DOS, None)])
    return a


def pieces():
    return animal().pieces
