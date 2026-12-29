"""Roussette géante : modèle définitif, d'après l'artwork 12 (en bas à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (700 px par mètre dans l'agrandissement au double) : tronc de 0,38 m incliné de 43°, tête 0,26 m, poignet
d'aile (0,60 ; 0,19 ; 0,96), envergure 2,5 m. Bipède voûté : ni membres avant ni queue, les ailes sont la pièce de dos.
Les cotes du fichier sont celles de l'image ; l'animal exporté est réduit par TAILLE.
Chaque aile a deux articulations : « Aile_L » à l'épaule, « Main_L » au poignet (l'éventail des doigts) ; de même à droite.
"""
import math

import numpy as np
from mathutils.bvhtree import BVHTree

from atelier import *
from atelier import _alea, _unit
from membrane import Voilure, endroit
from oiseau import Bouclier

A = "roussette"
TAILLE = 0.80                 # tout est décrit aux cotes de l'image puis réduit : une pièce de dos ne doit pas dépasser 2 m (PartValidator)
SERRE = 0.92                  # ailes un peu plus fermées que sur l'image, pour la même raison

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#100c0c")
BRUN = srgb("#4d3830")        # tronc
SOMBRE = srgb("#2b1f1d")      # ventre, cuisses
FAUVE = srgb("#6b4a38")       # reflets du dos et du flanc
FEU = srgb("#c47029")         # collerette
FEU_C = srgb("#dd9444")
FEU_S = srgb("#7d3d17")
FACE = srgb("#604f4e")        # museau
FACE_C = srgb("#7d6967")
FACE_S = srgb("#3a2b29")
OS = srgb("#3f2d2c")          # bras et doigts
OS_C = srgb("#5f4743")
TOILE = srgb("#a27159")       # membrane, au milieu des panneaux
TOILE_S = srgb("#68483b")     # contre les os
GRIFFES = srgb("#231c1e")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.078, -0.120, 0.385), (0.078, -0.005, 0.250), (0.078, -0.045, 0.062)
COU, TETE, QUEUE, CORPS = (0, 0.120, 0.655), (0, 0.215, 0.752), (0, -0.200, 0.420), (0, 0, 0.53)
MACHOIRE = (0, 0.278, 0.722)
DOS = (0, 0.065, 0.672)      # la pente du dos (de DOS à QUEUE) règle le pli des ailes et l'assiette en vol
AILE, COUDE, MAIN = (0.085, 0.100, 0.680), (0.345, 0.050, 0.690), (0.675, 0.200, 0.955)
OREILLE = (0.036, 0.236, 0.800)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(21 * p.y + 17 * p.z + a) * math.cos(19 * p.z - 14 * x + 2.1 * a) + math.sin(37 * p.y - 31 * p.z + 3.3 * a + 19 * x))


def robe(p, n=None):
    """Brun de cave : flancs un peu roux, ventre et bassin presque noirs."""
    c = mix(BRUN, FAUVE, 0.25 + 0.45 * _al(p, 1))
    if n is not None:
        c = mix(c, SOMBRE, 0.65 * pas(0.0, -0.8, n.z))
        c = mix(c, FAUVE, 0.35 * pas(0.3, 0.9, n.z))
    return mix(c, SOMBRE, 0.60 * pas(0.50, 0.34, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.chain([((0, 0.120, 0.625), 0.098), ((0, 0.040, 0.560), 0.106), ((0, -0.060, 0.470), 0.092), ((0, -0.145, 0.385), 0.072), ((0, -0.185, 0.340), 0.046)], k=0, sx=0.98)
    v.ell((0.070, 0.085, 0.640), (0.048, 0.072, 0.060), k=0.03)                                                 # épaule
    v.chain([((0.028, 0.150, 0.575), 0.062), ((0.024, 0.075, 0.505), 0.058)], k=0.03)                           # poitrine
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.012)
    return _tout


def corps():
    v = tronc()
    m = taille(v, 74, 0.0085, robe, nuance=0.14, compact=0.18)
    r = Pelage(ou=lambda p, n: 0.75 if p.z < 0.63 and p.x > 0.0 else 0.0, sens=lambda p: (0.25 * p.x / 0.1, -0.9, -1.0), long=0.105, large=0.044,
               couleur=lambda p: (mix(robe(p), NOIR, 0.55), mix(robe(p), FAUVE, 0.30)), droit=True, leve=0.10, epais=0.16, pas=(0.70, 1.15), forme="lame", desordre=0.12, enfonce=0.005)
    m.add(meches(v, r, nuage(v, 0.009), 3, ensemble()))
    return m


# ----------------------------------------------------------------------------- cou et collerette
def encolure():
    v = Volume()
    v.chain([((0, 0.085, 0.630), 0.098), ((0, 0.150, 0.692), 0.088), ((0, 0.208, 0.742), 0.062)], k=0, sx=1.0)
    v.ell((0, 0.128, 0.652), (0.112, 0.104, 0.092), k=0.02)                                                     # la boule de la collerette
    v.chain([((0, 0.178, 0.628), 0.062), ((0, 0.222, 0.690), 0.048)], k=0.04)                                   # gorge
    return v


def fuseau(g, p, n, d, L, W, c0, c1, haut=0.34, graine=0):
    """Mèche fine à six triangles : racine enfouie, ventre au tiers, pointe. Assez légère pour une fourrure pleine."""
    s = np.cross(d, n)
    m = p + d * L * 0.42
    A0, A1 = tuple(c0) + (0.0,), tuple(mix(c0, c1, 0.62)) + (0.36,)
    ids = [g.vert(q, c) for q, c in ((p - n * 0.006, A0), (m + s * W / 2, A1), (m - s * W / 2, A1), (m + n * W * haut, A1), (p + d * L, tuple(c1) + (1.0,)))]
    ton = 0.07 if graine % 2 else -0.07
    for tri, k in (((0, 1, 3), 1 + ton), ((0, 3, 2), 1 - ton), ((0, 2, 1), 0.7), ((4, 3, 1), 1 + ton), ((4, 2, 3), 1 - ton), ((4, 1, 2), 0.7)):
        g.fc[len(g.f)] = [tuple(min(1.0, x * k) for x in g.c[ids[t]][:3]) + (g.c[ids[t]][3],) for t in tri]
        g.face(tuple(ids[t] for t in tri), POIL)


def gorge(p):
    """1 sous la gorge, 0 à la nuque."""
    return pas(-0.05, 0.07, p.y - 0.62 * (p.z - 0.62) - 0.115)


def cou():
    v = encolure()
    m = fini(v, 150, 0.009, lambda p, n: mix(FEU_S, FEU, 0.42 + 0.2 * _al(p, 2)), doux=0.7, regul=0.0, nuance=0.12)
    # une boule de fourrure : fuseaux serrés, couchés vers l'arrière et le bas, du bord de la crinière vers la tête
    s, rng = ensemble(), np.random.default_rng(12)
    r = Pelage(ou=lambda p, n: 1.0 if p.z > 0.575 + 0.02 * gorge(p) and p.y < 0.268 and not (p.z > 0.695 and p.y > 0.222) else 0.0, sens=lambda p: (0.25 * p.x / 0.1, -1.0 + 0.72 * gorge(p), -0.62 - 0.38 * gorge(p)),
               long=0.074, large=0.0185, couleur=FEU, pas=(0.23, 0.84), desordre=0.16)
    racines, _ = semer(v, r, nuage(v, 0.005), 7)
    for i, (p, n, d, t, L, W) in enumerate(racines):
        e = s.d(p[None])[0]
        if e < (-0.010 if p[2] < 0.66 else -0.026):
            continue
        n = s.grad(p[None])[0]
        p = p - n * e
        a = rng.normal(0, 0.17)
        d = _unit(d - n * np.dot(d, n))
        d = _unit(d * math.cos(a) + np.cross(n, d) * math.sin(a) + n * rng.uniform(0.06, 0.26))
        q = Vector(p)
        # clair à la nuque et aux pointes du bord, roux profond sous la mâchoire et entre les couches
        cl = 0.55 * (1 - gorge(q)) + 0.25 * pas(0.70, 0.60, q.z) + rng.uniform(-0.42, 0.34)
        c = mix(mix(FEU_S, FEU, min(1.0, max(0.0, 0.62 + cl))), FEU_C, min(1.0, max(0.0, cl - 0.30) * 1.1))
        c = mix(c, FEU_S, 0.45 * pas(0.028, 0.0, abs(q.y - 0.255) if q.z < 0.72 else 1.0))
        l = L * rng.uniform(0.80, 1.28) * (1.18 - 0.25 * gorge(q))
        fuseau(m, p, n, d, l, W * rng.uniform(0.80, 1.20), mix(c, FEU_S, 0.42), c, graine=i)
    return m


# ----------------------------------------------------------------------------- tête de renard
_lev = courbe([(0.20, 0.690), (0.310, 0.706), (0.335, 0.7165), (0.360, 0.7155), (0.395, 0.7190), (0.440, 0.7240)])


def crane():
    v = Volume()
    v.ell((0, 0.260, 0.7755), (0.0565, 0.069, 0.0625), k=0)
    v.chain([((0, 0.275, 0.772), 0.048), ((0, 0.335, 0.756), 0.0335), ((0, 0.385, 0.742), 0.0245), ((0, 0.412, 0.738), 0.0190)], k=0.02)
    v.chain([((0.030, 0.250, 0.738), 0.034), ((0.021, 0.325, 0.733), 0.026), ((0.010, 0.394, 0.730), 0.0175)], k=0.012)      # joue, babine
    v.chain([((0.022, 0.262, 0.815), 0.012), ((0.038, 0.312, 0.796), 0.012), ((0.026, 0.365, 0.772), 0.008)], k=0.010)      # arcade
    v.ell((0, 0.417, 0.743), (0.0165, 0.0125, 0.0125), k=0.004)                                                 # truffe
    v.chain([((0.0095, 0.416, 0.745), 0.0085), ((0.0120, 0.4255, 0.744), 0.0075)], k=0.003)                      # narines en tubes
    v.cut_chain([((0.0125, 0.434, 0.7455), 0.0036), ((0.0150, 0.421, 0.7470), 0.0030)], k=0.001)
    v.cut_chain([((0, 0.440, 0.752), 0.004), ((0, 0.435, 0.730), 0.004)], k=0.004)                              # sillon
    v.cut_ell((0.053, 0.328, 0.774), (0.020, 0.024, 0.020), k=0.006)                                            # orbite
    v.tranche(lambda p: p[..., 2] - _lev(p[..., 1]), k=0.002)
    v.plane((0, 0.185, 0.76), (0, -1, -0.2), k=0.02)
    return v


OEIL = (0.0400, 0.3280, 0.7745)


def _court(g):
    """Raccourcit le museau en avant de l'œil."""
    g.v = [Vector((p[0], 0.335 + (p[1] - 0.335) * 0.84 if p[1] > 0.335 else p[1], p[2])) for p in g.v]
    return g


def tete():
    v = crane()

    def zone(p, n):
        if p.z < _lev(p.y) + 0.0022 and p.y > 0.325:
            return "noir"
        if p.y > 0.4215 - 0.4 * max(0.0, 0.738 - p.z):
            return "truffe"
        if math.hypot((p.y - OEIL[1]) / 0.030, (p.z - OEIL[2]) / 0.024) < 1 and p.x > 0.015:
            return "orbite"
        return "face"

    def face(p, n):
        z = zone(p, n)
        if z == "noir":
            return NOIR
        if z == "truffe":
            return mix(FACE_S, FACE, 0.45 * pas(0.2, 0.9, n.z))
        c = mix(FACE, FACE_C, 0.75 * pas(0.35, 0.95, n.z) * pas(0.25, 0.33, p.y) + 0.15 * _al(p, 6))
        c = mix(c, FACE_S, 0.65 * pas(0.0, -0.7, n.z) + 0.30 * pas(0.300, 0.240, p.y))
        c = mix(c, mix(FEU, FEU_S, 0.35), 0.75 * pas(0.798, 0.822, p.z) * pas(0.335, 0.285, p.y))                # couronne rousse entre les oreilles
        return mix(c, NOIR, 0.40) if z == "orbite" else c
    m = taille(v, 120, 0.0036, face, zone, nuance=0.10, compact=0.22, doux=0.4)
    # poil court du front et des joues, puis des mèches de feu qui remontent derrière l'oreille
    liste = []
    for x, y, z, X, Y, Z, w, c in ((0.000, 0.300, 0.826, 0.000, 0.215, 0.842, 0.030, mix(FACE, FEU, 0.55)), (0.020, 0.288, 0.826, 0.026, 0.205, 0.836, 0.028, mix(FACE, FEU, 0.45)), (0.012, 0.262, 0.830, 0.014, 0.165, 0.826, 0.034, FEU)):
        for s in ((1, -1) if x else (1,)):
            liste.append(((s * x, y, z), (s * X, Y, Z), w, (mix(c, NOIR, 0.35), c)))
    m.add(touffe(v, liste, graine=9, forme="lame", epais=0.16, enfonce=0.004, deux_tons=0.12))
    # joue : poil fin et sombre qui se perd dans la collerette
    r = Pelage(ou=lambda p, n: 1.0 if 0.215 < p.y < 0.285 - 0.25 * max(0.0, 0.735 - p.z) and 0.690 < p.z < 0.800 and p.x > 0.012 else 0.0, sens=lambda p: (0.12, -1.0, -0.42 - 4 * max(0.0, 0.75 - p.z)),
               long=0.044, large=0.0135, couleur=FACE, pas=(0.30, 0.86))
    rng = np.random.default_rng(3)
    for i, (p, n, d, t, L, W) in enumerate(semer(v, r, nuage(v, 0.004), 5)[0]):
        c = mix(FACE_S, FACE, 0.15 + 0.75 * rng.random())
        c = mix(c, FEU_S, 0.35 * pas(0.240, 0.215, p[1]))
        for s in (1, -1):
            w = np.array((s, 1.0, 1.0))
            fuseau(m, p * w, n * w, _unit(d + n * (0.10 + 0.10 * (i % 3))) * w, L * (0.85 + 0.12 * (i % 4)), W, mix(c, NOIR, 0.30), c, graine=i)
    crocs = griffe((0.0125, 0.402, 0.724), (0.0128, 0.406, 0.7065), 0.0042, col=srgb("#c8b894"), pointe=srgb("#d8ccb0"), haut=(0, 1, 0))
    m.add(crocs.both())
    return _court(m)


def bouche():
    v = Volume()
    v.chain([((0.020, 0.268, 0.714), 0.024), ((0.013, 0.330, 0.710), 0.0185), ((0.004, 0.388, 0.7135), 0.0130), ((0, 0.409, 0.7165), 0.0100)], k=0)
    v.tranche(lambda p: _lev(p[..., 1]) - 0.001 - p[..., 2], k=0.0015)
    zone = lambda p, n: "noir" if p.z > _lev(p.y) - 0.0035 else "menton"
    m = taille(v, 40, 0.0034, lambda p, n: mix(NOIR, srgb("#5a2622"), 0.6) if zone(p, n) == "noir" else mix(FACE_S, FACE, 0.25 + 0.3 * pas(0.35, 0.42, p.y)), zone, nuance=0.09, doux=0.3)
    m.add(griffe((0.0085, 0.396, 0.7135), (0.0098, 0.400, 0.7290), 0.0032, col=srgb("#c8b894"), pointe=srgb("#d8ccb0"), haut=(0, 1, 0)).both())
    return _court(m)


def yeux():
    dehors = [(0.0225, -0.0050), (0.0165, 0.0080), (0.0065, 0.0145), (-0.0050, 0.0150), (-0.0160, 0.0105), (-0.0215, 0.0015),
              (-0.0175, -0.0105), (-0.0075, -0.0165), (0.0045, -0.0170), (0.0150, -0.0130)]
    dedans = [(0.0165, -0.0030), (0.0125, 0.0050), (0.0050, 0.0092), (-0.0040, 0.0095), (-0.0118, 0.0065), (-0.0158, 0.0005),
              (-0.0125, -0.0085), (-0.0052, -0.0130), (0.0038, -0.0132), (0.0118, -0.0095)]
    return oeil_amande(0.0180, srgb("#94683a"), srgb("#3c2412"), dehors, dedans, mix(FACE, FACE_C, 0.45), reflet=0.20, pupille=0.66, galbe=12.0)


def oreilles():
    b, e = OREILLE, (0.066, 0.206, 0.872)
    prof = [(-0.25, 0.034, 0.018, 0.004), (0.0, 0.052, 0.027, 0.005), (0.28, 0.068, 0.028, 0.005), (0.55, 0.066, 0.022, 0.005), (0.78, 0.046, 0.013, 0.004), (0.93, 0.028, 0.006, 0.003), (1.0, 0.004, 0.001, 0.001)]
    return feuille(b, e, (0.62, 0.78, 0.05), prof, mix(FACE_S, BRUN, 0.4), mix(srgb("#7a4a40"), FACE_S, 0.45), mix(FACE, FACE_S, 0.35), mix(srgb("#4a2a26"), NOIR, 0.35))


# ----------------------------------------------------------------------------- pattes
def _orteils(cx, cy):
    g = Geo()
    peau = lambda t, j, p: mix(OS, OS_C, 0.35 if j in (0, 1) else 0.0)
    g.add(boudin([(cx, cy, 0.080, 0.0150), (cx, cy + 0.002, 0.052, 0.0190), (cx, cy + 0.012, 0.026, 0.0200), (cx, cy + 0.022, 0.010, 0.0120)], peau, n=6, axe=(0, 1, 0), nuance=0.10))
    for a, L, r in ((-34, 0.070, 0.0085), (-15, 0.084, 0.0092), (4, 0.088, 0.0095), (23, 0.082, 0.0092), (43, 0.066, 0.0085), (178, 0.046, 0.0085)):
        u = np.array((math.sin(math.radians(a)), math.cos(math.radians(a))))
        o = np.array((cx, cy + 0.012))
        q = lambda s, z: tuple(o + u * s) + (z,)
        g.add(boudin([q(0.004, 0.026) + (r,), q(0.42 * L, 0.030) + (r * 0.82,), q(0.72 * L, 0.024) + (r * 0.95,), q(L, 0.018) + (r * 0.70,)], peau, n=5, axe=(0, 0, 1), nuance=0.10))
        g.add(boudin(lisse([q(L * 0.94, 0.019) + (r * 0.80,), q(L + 0.014, 0.027) + (r * 0.72,), q(L + 0.030, 0.018) + (r * 0.45,), q(L + 0.036, 0.001) + (0.0004,)], 2),
                     lambda t, j, p: mix(GRIFFES, srgb("#6b5f60"), 0.45 if j in (0, 1) else 0.0), n=5, plat=0.8, axe=(0, 0, 1), nuance=0.05))
    return g


def arriere():
    H_, G_, C_ = (np.array(q) for q in (HANCHE, GENOU, CHEVILLE))
    u = Volume(sym=False)
    u.chain([(tuple(H_ + (-0.004, -0.012, 0.004)), 0.056), (tuple(H_ * 0.5 + G_ * 0.5 + (0, -0.006, 0)), 0.044), (tuple(G_), 0.030)], k=0)
    cuisse = lambda p, n: mix(mix(SOMBRE, BRUN, 0.45 + 0.35 * _al(p, 8)), NOIR, 0.30 * pas(0.0, -0.8, n.z))
    haut = taille(u, 26, 0.0065, cuisse, nuance=0.13)
    r = Pelage(ou=lambda p, n: 0.7 if p.z > 0.27 else 0.0, sens=lambda p: (0.05, 0.25, -1.0), long=0.085, large=0.036, couleur=lambda p: (NOIR, mix(SOMBRE, FAUVE, 0.35 + 0.3 * _al(p, 3))),
               droit=True, leve=0.10, epais=0.16, pas=(0.70, 1.1), forme="lame", desordre=0.10, enfonce=0.004)
    haut.add(meches(u, r, nuage(u, 0.008), 6))
    b = Volume(sym=False)
    b.chain([(tuple(G_), 0.030), (tuple(G_ * 0.6 + C_ * 0.4 + (0, -0.006, 0)), 0.0215), (tuple(C_ + (0, 0, 0.012)), 0.0165)], k=0)
    bas = taille(b, 22, 0.0045, lambda p, n: mix(mix(OS, SOMBRE, pas(0.19, 0.27, p.z)), OS_C, 0.25 * pas(0.1, 0.8, n.y)), nuance=0.12)
    return haut, bas, _orteils(CHEVILLE[0], CHEVILLE[1])


# ----------------------------------------------------------------------------- ailes
F1 = [MAIN, (0.885, 0.235, 1.010), (1.125, 0.220, 0.970), (1.345, 0.150, 0.825)]
F2 = [MAIN, (0.830, 0.180, 0.895), (1.000, 0.145, 0.800), (1.205, 0.040, 0.625)]
F3 = [MAIN, (0.755, 0.140, 0.815), (0.822, 0.070, 0.660), (0.880, -0.085, 0.375)]
FLANC = [MAIN, (0.505, 0.120, 0.805), COUDE, (0.210, 0.045, 0.660), (0.098, -0.010, 0.560), (0.082, -0.130, 0.430), (0.090, -0.215, 0.290)]      # du doigt au flanc, puis à la cuisse
DEVANT = [(0.085, 0.120, 0.700), (0.260, 0.155, 0.755), (0.480, 0.180, 0.855), MAIN]


# Aile repliée, vue de profil : le poignet en bas de l'épaule, contre la poitrine ; l'avant-bras remonte au coude, les doigts filent vers la croupe
CONTOUR = dict(avant=((0.10, 0.110), (-0.02, 0.070), (-0.075, -0.04), (-0.06, -0.17), (0.05, -0.285)), haut=((0.10, 0.110), (0.36, 0.095), (0.68, 0.020), (0.97, -0.110)),
               bas=((0.05, -0.285), (0.34, -0.335), (0.66, -0.300), (1.0, -0.170)), bout=((0.97, -0.110), (0.995, -0.140), (1.0, -0.170)))
REPLI = Voilure(Bouclier(0.42, bombe=0.22, rentre=(0.10, 0.06), **CONTOUR), {
    "F1": [(0, 0.02, 0.82), (0.30, 0.28, 0.93), (0.65, 0.67, 0.90), (1, 1.06, 0.58)],
    "F2": [(0, 0.02, 0.82), (0.30, 0.27, 0.70), (0.65, 0.62, 0.64), (1, 0.97, 0.40)],
    "F3": [(0, 0.02, 0.82), (0.30, 0.25, 0.48), (0.65, 0.53, 0.38), (1, 0.85, 0.18)],
    "flanc": [(0, 0.02, 0.82), (0.18, 0.13, 0.55), (0.40, 0.31, 0.20), (0.62, 0.45, 0.08), (1, 0.66, 0.02)],
    "devant": [(0, 0.02, 0.82), (0.5, -0.01, 0.55), (1, 0.05, 0.32)],
    "coude": [(0, 0.02, 0.82), (0.55, 0.31, 0.18), (1, 0.07, 0.30)],
    "bras": [(0, 0.06, 0.34), (0.5, 0.18, 0.24), (1, 0.32, 0.16)],
    "avant-bras": [(0, 0.32, 0.14), (0.5, 0.17, 0.48), (0.92, 0.02, 0.83), (1, 0.00, 0.88)]}, ech=TAILLE)


def _le_long(P, u):
    P = np.asarray(P, float)
    l = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    return np.array([np.interp(u * l[-1], l, P[:, k]) for k in range(3)])


def toile(A_, B_, feston, creux, nu=4, nv=5, graine=0, sombre=0.0, bords=(1, 1), nerfs=0, noms=None, etage=0.0, plis=2):
    """Membrane tendue de A_ à B_ (deux lignes qui partent du même point), à grands éclats irréguliers. Deux nappes cousues au bord.

    feston : creux du bord libre ; creux : ventre de la voile, vers l'arrière."""
    g, rng = Geo(), np.random.default_rng(graine)
    A_, B_ = lisse(A_, 3), lisse(B_, 3)
    nrm = _unit(np.cross(_le_long(A_, 0.9) - A_[0], _le_long(B_, 0.9) - B_[0]))
    s = REPLI.sens(*noms, nrm[1] < 0)
    nrm = -nrm if nrm[1] < 0 else nrm                                                                           # vers l'avant : le dessous de l'aile
    R = []
    for i in range(nu + 1):
        row = []
        for j in range(nv + 1):
            dedans = 0 < i < nu and 0 < j < nv
            v = (j + (rng.uniform(-0.30, 0.30) if dedans else 0)) / nv
            u = 0.03 + 0.97 * ((i + (rng.uniform(-0.28, 0.28) if dedans else 0)) / nu) ** 0.9 * (1 - feston * math.sin(math.pi * v) ** 0.70)
            q = _le_long(A_, u) * (1 - v) + _le_long(B_, u) * v
            row.append((q - nrm * (creux * math.sin(math.pi * v) * u), u, v))
        R.append(row)
    bord = lambda i, j: i in (0, nu) or j in (0, nv)
    ids = None
    for cote in (1, -1):
        ids = [[ids[i][j] if ids and bord(i, j) else g.vert(q[0] + nrm * (0 if bord(i, j) else 0.0022 * cote), TOILE) for j, q in enumerate(r)] for i, r in enumerate(R)]
        g.pli.update({ids[i][j]: REPLI.toile(*noms, q[1], q[2], 0 if bord(i, j) else cote * s, feston, plis, etage) for i, r in enumerate(R) for j, q in enumerate(r)})
        for i in range(nu):
            for j in range(nv):
                q = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
                for k, tri in enumerate(((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + j + graine) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3]))):
                    u, v = (sum(R[a][b][w] for a, b in tri) / 3 for w in (1, 2))
                    pres = min(v if bords[0] else 1.0, (1 - v) if bords[1] else 1.0) * u                       # distance aux os : la lumière passe au milieu
                    c = mix(TOILE_S, TOILE, pas(0.0, 0.20, pres) * (0.60 + 0.40 * pas(0.25, 0.7, u)))
                    c = mix(mix(c, TOILE_S, sombre), TOILE_S, 0.18 if cote < 0 else 0.0)
                    e = 1 + 0.10 * math.sin(12.9 * i + 7.7 * j + 3.1 * k + 4.7 * graine)
                    t = [ids[a][b] for a, b in tri]
                    va, vb, vc = (g.v[x] for x in t)
                    if (vb - va).cross(vc - va).dot(Vector(nrm)) * cote < 0:
                        t = [t[0], t[2], t[1]]
                    g.fc[len(g.f)] = tuple(min(1.0, x * e) for x in c)
                    g.face(t, ROBE)
    # nervures : fins cordons sombres couchés sur les facettes, dessus et dessous
    sol = BVHTree.FromPolygons([tuple(p) for p in g.v], [f for f, _ in g.f]) if nerfs else None
    for k in range(nerfs):
        w, l, ou = (k + 0.5) / nerfs, [], []
        for i in range(6):
            t = i / 5
            v = min(0.95, max(0.05, 0.5 + (w - 0.5) * (0.35 + 0.75 * t) + 0.035 * math.sin(4.1 * k + 1.9 * i + graine)))
            u = (0.22 + 0.73 * t) * (1 - feston * math.sin(math.pi * v) ** 0.70)
            q = _le_long(A_, u) * (1 - v) + _le_long(B_, u) * v - nrm * (creux * math.sin(math.pi * v) * u)
            touche = sol.find_nearest(Vector(q))[0]
            l.append((np.array(touche), 0.0046 - 0.0022 * t))
            ou.append((u, v))
        for d in (-0.0022, 0.0026):
            i0 = len(g.v)
            g.add(boudin([tuple(q + nrm * d) + (r,) for q, r in l], lambda t, j, p: mix(TOILE_S, OS, 0.55), n=3, axe=tuple(nrm), mat=ROBE, nuance=0.05))
            for i in range(i0, len(g.v)):                                                                       # repliées, elles s'effacent dans le fond des plis
                g.pli[i] = REPLI.toile(*noms, *ou[min(5, (i - i0) // 3)], 0, feston, etage=etage - 0.004)
    return g


def aile():
    """Aile gauche ouverte. Renvoie (bras, main) : le bras porte la grande voile du flanc, la main l'éventail des doigts."""
    os_ = lambda t, j, p: mix(OS, OS_C, 0.75 if j in (0, 1) else 0.05)
    bras, main = Geo(), Geo()

    def pose(g, o, n, nom, **k):
        i0 = len(g.v)
        g.add(o)
        REPLI.tube(g, i0, n, lambda t: REPLI.en(nom, t), dehors=True, **k)

    def doigt(P, r0, r1):
        L, n = lisse(P, 2), 3 * 2
        k = len(L) - 1
        # un nœud à chaque phalange
        rs = [(r0 + (r1 - r0) * (i / k) ** 0.8) * (1.35 if i in (2, 4) else 1.0) for i in range(k + 1)]
        return boudin([tuple(p) + (r,) for p, r in zip(L, rs)], os_, n=5, axe=(0, 1, 0), mat=ROBE, nuance=0.12)
    poil = lambda t, j, p: mix(mix(SOMBRE, BRUN, 0.5), FAUVE, 0.45 if j in (0, 1) else 0.0) if t < 0.45 else os_(t, j, p)
    pose(bras, boudin([(0.050, 0.075, 0.640, 0.050), AILE + (0.046,), (0.205, 0.080, 0.692, 0.034), COUDE + (0.026,), (0.368, 0.042, 0.690, 0.002)], poil, n=7, axe=(0, 0, 1), mat=ROBE, nuance=0.14), 7, "bras", etage=lambda t: 0.004 - 0.16 * max(0.0, 1 - t / 0.55) ** 1.5, gros=lambda t: 0.55 + 0.45 * min(1.0, t / 0.5))
    pose(bras, boudin([(0.330, 0.046, 0.674, 0.012), (0.350, 0.054, 0.696, 0.0250), (0.450, 0.100, 0.775, 0.0200), (0.570, 0.153, 0.872, 0.0150), MAIN + (0.0195,), (0.686, 0.206, 0.972, 0.004)], os_, n=7, axe=(0, 1, 0), mat=ROBE, nuance=0.14), 7, "avant-bras", etage=0.022)
    bras.add(toile(DEVANT[::-1], [MAIN, (0.505, 0.120, 0.805), COUDE, (0.205, 0.080, 0.692), AILE], 0.0, 0.010, 4, 3, graine=2, sombre=0.25, noms=("devant", "coude"), etage=-0.012, plis=0))
    bras.add(toile(F3, FLANC, 0.30, 0.045, 6, 8, graine=5, nerfs=3, noms=("F3", "flanc"), etage=-0.004))
    for P, r, nom in ((F1, (0.0150, 0.0025), "F1"), (F2, (0.0135, 0.0022), "F2"), (F3, (0.0130, 0.0022), "F3")):
        pose(main, doigt(P, *r), 5, nom, gros=1.15, plat=1.0)
    main.add(toile(F1, F2, 0.22, 0.032, 5, 6, graine=11, nerfs=2, noms=("F1", "F2")), toile(F2, F3, 0.24, 0.036, 5, 6, graine=14, nerfs=2, noms=("F2", "F3")))
    i0 = len(main.v)
    # pouce : crochet dressé au poignet
    o = lambda dx, dy, dz, r: (MAIN[0] + dx, MAIN[1] + dy, MAIN[2] + dz, r)
    main.add(boudin([o(-0.003, 0, 0, 0.012), o(0, 0.010, 0.022, 0.0085), o(0.003, 0.014, 0.036, 0.0075)], os_, n=5, axe=(0, 1, 0), mat=ROBE, nuance=0.1))
    main.add(boudin(lisse([o(0.003, 0.014, 0.034, 0.0075), o(0.004, 0.021, 0.050, 0.0060), o(0.002, 0.036, 0.057, 0.0040), o(0.001, 0.048, 0.048, 0.0004)], 2), lambda t, j, p: GRIFFES, n=5, axe=(1, 0, 0), nuance=0.05))
    REPLI.rigide(main, i0, MAIN, (0.02, 0.84), 0.025)
    for g, dit in ((bras, "bras"), (main, "main")):
        endroit(g, A + " " + dit)
        g.v = [Vector(_serre(p)) for p in g.v]
    return bras, main


def dos():
    """Poil dressé entre les épaules, qui cache l'attache des ailes."""
    liste = []
    for x, y, z, L, c in ((0.0, 0.070, 0.720, 0.13, 0.55), (0.034, 0.060, 0.715, 0.13, 0.40), (0.066, 0.055, 0.695, 0.12, 0.30), (0.0, 0.010, 0.670, 0.14, 0.25), (0.040, 0.000, 0.655, 0.14, 0.15), (0.075, 0.000, 0.630, 0.13, 0.10),
                          (0.018, -0.055, 0.610, 0.14, 0.05), (0.058, -0.060, 0.590, 0.13, 0.0)):
        for s in ((1, -1) if x else (1,)):
            f = mix(BRUN, FEU, c)
            liste.append(((s * x, y, z), (s * x * 1.25, y - 0.74 * L, z - 0.58 * L), 0.052, (mix(f, NOIR, 0.5), f)))
    return touffe(ensemble(), liste, graine=6, forme="lame", epais=0.18, enfonce=0.006, deux_tons=0.14)


# ----------------------------------------------------------------------------- pièces
def _serre(p):
    x = AILE[0]
    return (x + (p[0] - x) * SERRE if p[0] > x else p[0], p[1], p[2])


class Reduit(Animal):
    """Animal décrit aux cotes de l'image, exporté à l'échelle TAILLE."""

    def piece(self, typ, origine, noeuds, ancres=()):
        k = lambda p: tuple(TAILLE * x for x in p)
        for n in noeuds:
            n[1].v = [Vector(k(p)) for p in n[1].v]
        return super().piece(typ, k(origine), [(n[0], n[1], k(n[2]), n[3]) for n in noeuds], [(a[0], k(a[1])) + tuple(a[2:]) for a in ancres])


def animal(seulement=None):
    a = Reduit(A)
    regard = a.pose("yeux", tuple(TAILLE * x for x in OEIL), yaw=20, roll=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.085, 0.120, 0.580)), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.040, 0.0), "Foot")])
    if veut("dos"):
        b, m = aile()
        r = lambda p: (-p[0], p[1], p[2])
        poignet = _serre(MAIN)
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", b, AILE, None), ("Main_L", m, poignet, "Aile_L"),
                             ("Aile_R", b.mirrored(), r(AILE), None), ("Main_R", m.mirrored(), r(poignet), "Aile_R")])
    return a


def pieces():
    return animal().pieces
