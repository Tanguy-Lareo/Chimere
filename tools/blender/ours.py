"""Ours brun : modèle définitif, d'après l'artwork 10 (en haut à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : bosse du garrot 1,25 m, reins 1,12, front 1,12, truffe (y 1,20 ; z 0,81), œil (1,03 ; 0,92), ventre 0,37.
"""
import math

import numpy as np

from atelier import *

A = "ours"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#17110f")
MIEL = srgb("#a27650")        # échine, croupe, bord éclairé
ROUX = srgb("#7f5b44")        # flancs, épaule
BRUN = srgb("#604638")        # bas des flancs, cuisse
SOMBRE = srgb("#443530")      # pattes
PIED = srgb("#4c3a33")
TETE_C = srgb("#99734f")
TETE_O = srgb("#6e503b")
MUSEAU = srgb("#b48860")
ORBITE = srgb("#543c30")
TRUFFE = srgb("#3d3a3c")
GRIFFE = srgb("#6f6053")
IVOIRE = srgb("#cdbda0")

HANCHE, GENOU, CHEVILLE = (0.180, -0.420, 0.720), (0.180, -0.300, 0.460), (0.180, -0.620, 0.140)
EPAULE, COUDE, POIGNET = (0.225, 0.345, 0.780), (0.225, 0.215, 0.480), (0.225, 0.390, 0.140)
COU, TETE, QUEUE, CORPS = (0, 0.480, 0.900), (0, 0.750, 0.920), (0, -0.720, 0.810), (0, 0, 0.75)
MACHOIRE = (0, 0.915, 0.790)
Q2, Q3 = (0, -0.755, 0.760), (0, -0.775, 0.715)


def _al(p, g):
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(14 * p.y + 9 * p.z + a) * math.cos(11 * p.z - 10 * x + 2.1 * a) + math.sin(25 * p.y - 19 * p.z + 3.3 * a + 15 * x))


def robe(p, n=None):
    """Miel sur l'échine, roux aux flancs, brun sombre vers le bas : un dégradé vertical cassé par de grands plans."""
    z = p.z + 0.06 * _al(p, 3) - 0.10 * pas(-0.10, 0.30, p.y) * pas(0.75, 1.10, p.z)
    c = mix(ROUX, MIEL, pas(0.90, 1.08, z))
    c = mix(c, BRUN, pas(0.82, 0.60, z))
    c = mix(c, SOMBRE, pas(0.62, 0.36, z))
    c = mix(c, MIEL, 0.55 * pas(-0.62, -0.74, p.y) * pas(0.45, 0.70, p.z))                     # fesses éclairées
    return c


def jambe(p, n=None):
    return mix(robe(p), mix(SOMBRE, BRUN, 0.35 + 0.35 * _al(p, 6)), pas(0.55, 0.38, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.10, 0.730), (0.262, 0.50, 0.355), k=0)                                                    # cage
    v.ell((0, -0.24, 0.735), (0.255, 0.36, 0.345), k=0.10)                                                # ventre
    v.ell((0.085, -0.450, 0.745), (0.190, 0.300, 0.330), k=0.08, pitch=10)                               # croupe
    v.chain([((0, 0.42, 1.000), 0.170), ((0, 0.05, 0.965), 0.160), ((0, -0.30, 0.945), 0.165), ((0, -0.56, 0.86), 0.16)], k=0.12)   # échine
    v.ell((0, 0.350, 1.020), (0.140, 0.270, 0.225), k=0.09)                                               # bosse
    v.ell((0.180, 0.345, 0.815), (0.140, 0.240, 0.300), k=0.06, pitch=-12)                                # épaule
    v.ell((0, 0.560, 0.720), (0.235, 0.200, 0.290), k=0.10)                                               # poitrail
    v.cut_ell((0.345, -0.120, 0.800), (0.100, 0.13, 0.26), k=0.07, pitch=12)                               # creux derrière l'épaule
    return v


def corps():
    v = tronc()
    m = taille(v, 80, 0.017, robe, nuance=0.21, compact=0.25, doux=0.7)
    t = ensemble()
    # l'épaule et la bosse : grandes mèches plates étagées, qui descendent vers l'arrière
    r = Pelage(ou=lambda p, n: 1.0 if 0.02 < p.y < 0.56 and p.z > 0.56 + 0.5 * max(0.0, 0.12 - p.y) and abs(p.x) > 0.05 and n.z < 0.90 else 0.0,
               sens=lambda p: (0.15 * (1 if p.x > 0 else -1), -0.55 - 0.3 * pas(0.9, 1.1, p.z), -1.0), long=0.235, large=0.128,
               couleur=lambda p: (mix(robe(p), NOIR, 0.32), mix(robe(p), MIEL, 0.12)), leve=0.13, epais=0.13, deux_tons=0.17, pas=(0.42, 0.68), forme="lame", droit=True,
               courbure=0.05, desordre=0.12, enfonce=0.010, nuance=0.12)
    m.add(meches(v, r, nuage(v, 0.020), 3, t))
    # crête de la bosse et fesses : quelques pointes qui cassent la silhouette
    r2 = Pelage(ou=lambda p, n: 1.0 if (p.y < -0.60 and n.y < -0.45 and 0.55 < p.z < 0.88 and abs(p.x) > 0.08) else 0.0, sens=(0, -0.35, -1), long=0.22, large=0.120,
                couleur=lambda p: (mix(robe(p), NOIR, 0.18), mix(robe(p), MIEL, 0.25)), leve=0.07, epais=0.13, pas=(0.45, 0.75), forme="lame", droit=True, courbure=0.04, desordre=0.08)
    m.add(meches(v, r2, nuage(v, 0.022), 4, t))
    return m


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.36, 0.935), 0.240), ((0, 0.58, 0.915), 0.232), ((0, 0.78, 0.905), 0.190)], k=0, sx=0.98)
    v.chain([((0, 0.52, 0.80), 0.18), ((0, 0.72, 0.795), 0.160)], k=0.08, sx=1.1)                          # gorge
    return v


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.06)
        _tout.ajoute(crane(), 0.04)
    return _tout


_tout = None


def pelt(p, n=None):
    """Couleur du cou : celle du dos, plus claire en approchant de la tête, sombre sous la gorge."""
    c = mix(robe(p), TETE_O, 0.5 * pas(0.45, 0.65, p.y))
    c = mix(c, TETE_C, 0.75 * pas(0.90, 1.05, p.z) * pas(0.45, 0.70, p.y))
    return mix(c, SOMBRE, 0.45 * pas(0.78, 0.64, p.z))


def cou():
    v = encolure()
    m = taille(v, 40, 0.016, pelt, nuance=0.10, doux=0.7)
    r = Pelage(ou=lambda p, n: 0.0 if p.y > 0.83 or p.y < 0.42 or p.z < 0.68 else 1.0, sens=lambda p: (0.12 * (1 if p.x > 0 else -1), -0.9 + 0.55 * pas(0.95, 0.75, p.z), -0.95),
               long=0.200, large=0.108, couleur=lambda p: (mix(pelt(p), NOIR, 0.32), mix(pelt(p), MIEL, 0.10)), leve=0.14, epais=0.14, deux_tons=0.17, pas=(0.42, 0.66),
               forme="lame", droit=True, courbure=0.05, desordre=0.12, nuance=0.12)
    m.add(meches(v, r, nuage(v, 0.018), 5, ensemble()))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0800, 1.030, 0.9230)
OREILLE = (0.140, 0.872, 1.026)

_levre = courbe([(0.90, 0.796), (0.985, 0.783), (1.010, 0.773), (1.045, 0.755), (1.085, 0.744), (1.150, 0.7425), (1.20, 0.747)])


def lev(y):
    return float(_levre(y))


# Devant la commissure la babine s'arrête à la fente ; derrière, la joue descend et couvre la mâchoire : pas de jour sur le côté.
_babine = courbe([(0.90, 0.690), (0.990, 0.710), (1.012, 0.7715), (1.045, 0.755), (1.085, 0.744), (1.150, 0.7425), (1.20, 0.747)])


def crane():
    v = Volume()
    v.ell((0, 0.870, 0.955), (0.162, 0.165, 0.150), k=0)                                                   # crâne large
    v.chain([((0.035, 0.920, 1.040), 0.070), ((0.040, 1.000, 0.975), 0.062)], k=0.04)                     # front
    v.ell((0.100, 0.890, 0.875), (0.088, 0.125, 0.120), k=0.05)                                           # joue
    v.chain([((0, 1.000, 0.925), 0.068), ((0, 1.090, 0.865), 0.058), ((0, 1.158, 0.825), 0.045)], k=0.03, sx=0.98)    # chanfrein
    v.chain([((0.042, 1.000, 0.815), 0.066), ((0.030, 1.085, 0.783), 0.055), ((0.016, 1.150, 0.782), 0.042)], k=0.025)  # babines
    v.chain([((0.030, 1.045, 0.962), 0.018), ((0.070, 1.040, 0.960), 0.022), ((0.110, 0.995, 0.950), 0.020)], k=0.022)  # arcade
    v.cut_ell((0.092, 1.050, 0.922), (0.038, 0.040, 0.019), k=0.012, pitch=-22)                            # orbite
    v.plane((0, 1.10, 0.922), (0, 0.55, 0.84), k=0.014)
    v.plane((0, 1.196, 0.80), (0, 1, 0.12), k=0.012)
    v.tranche(lambda p: p[..., 2] - _babine(p[..., 1]), k=0.004)
    v.plane((0, 0.735, 0.92), (0, -1, 0), k=0.02)
    return v


def _zone(p, n):
    x = abs(p.x)
    if p.y > 1.008 and p.z < lev(p.y) + 0.0036 or n.z < -0.92 and p.y > 1.0 and p.z < 0.80:
        return "noir"
    # tache sombre de l'orbite, plus basse vers la joue
    q, r = p.y - 1.022, p.z - 0.915
    if x > 0.045 and (q / 0.044) ** 2 + ((r + 0.010 + 0.35 * (1.02 - p.y)) / 0.030) ** 2 < 1:
        return "orbite"
    if p.y > 1.055 - 0.25 * max(0.0, 0.86 - p.z) and p.z < 0.925:
        return "museau"
    if x < 0.024 and p.z > 0.95 and p.y > 0.90:
        return "sillon"
    return "face"


def face(p, n):
    z = _zone(p, n)
    if z == "noir":
        return NOIR
    if z == "orbite":
        return mix(ORBITE, TETE_O, 0.20)
    if z == "museau":
        return mix(MUSEAU, TETE_O, 0.55 * pas(0.82, 0.75, p.z))
    if z == "sillon":
        return mix(TETE_C, TETE_O, 0.35)
    c = mix(TETE_O, TETE_C, pas(0.84, 0.97, p.z + 0.03 * _al(p, 4)))
    return mix(c, MIEL, 0.35 * pas(1.00, 1.08, p.z))


def truffe():
    t = Volume()
    t.ell((0, 1.190, 0.826), (0.047, 0.034, 0.035), k=0)
    t.ell((0.022, 1.198, 0.820), (0.026, 0.022, 0.026), k=0.016)
    t.plane((0, 1.19, 0.856), (0, 0.25, 1), k=0.008)
    t.chain([((0, 1.200, 0.806), 0.017), ((0, 1.196, 0.784), 0.010)], k=0.012)
    t.cut_ell((0.025, 1.222, 0.819), (0.0155, 0.014, 0.0115), k=0.002, yaw=-25, roll=-15)
    return pose(taille(t, 30, 0.0030, lambda p, n: mix(TRUFFE, MUSEAU, 0.18) if n.z > 0.7 else mix(TRUFFE, NOIR, 0.6 * pas(0.25, -0.2, n.z)), doux=0.8, nuance=0.03))


def tete():
    v = crane()
    m = taille(v, 120, 0.0075, face, _zone, nuance=0.09, compact=0.20, doux=0.6)
    m.add(truffe().moved((0, -0.006, 0)))
    dents = griffe((0.028, 1.130, 0.765), (0.029, 1.134, 0.718), 0.0100, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0))
    for y in (1.095, 1.065):
        dents.add(griffe((0.032, y, 0.772), (0.030, y, 0.740), 0.009, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0), plat=0.6))
    for x in (0.007, 0.0195):
        dents.add(griffe((x * 0.8, 1.145, 0.765), (x * 0.8, 1.146, 0.735), 0.0060, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0)))
    m.add(dents.both())
    # collerette : mèches des joues sur trois rangs, couchées vers l'arrière et le bas
    L = []
    for a, b, w, c in (((0.150, 0.940, 0.955), (0.205, 0.810, 0.880), 0.075, TETE_C), ((0.152, 0.950, 0.905), (0.200, 0.845, 0.790), 0.080, mix(TETE_C, TETE_O, 0.3)),
                       ((0.140, 0.965, 0.855), (0.170, 0.890, 0.725), 0.078, mix(TETE_C, TETE_O, 0.55)), ((0.110, 0.980, 0.810), (0.125, 0.930, 0.695), 0.075, TETE_O),
                       ((0.150, 0.880, 0.990), (0.215, 0.740, 0.925), 0.085, TETE_C), ((0.170, 0.870, 0.930), (0.232, 0.745, 0.810), 0.092, mix(TETE_C, TETE_O, 0.2)),
                       ((0.170, 0.880, 0.870), (0.215, 0.790, 0.725), 0.092, mix(TETE_C, TETE_O, 0.6)), ((0.145, 0.890, 0.805), (0.165, 0.820, 0.660), 0.090, TETE_O),
                       ((0.095, 0.900, 0.775), (0.105, 0.855, 0.635), 0.088, mix(TETE_O, SOMBRE, 0.3)), ((0.035, 0.930, 0.775), (0.040, 0.900, 0.650), 0.080, mix(TETE_O, SOMBRE, 0.4)),
                       ((0.120, 1.000, 0.985), (0.180, 0.900, 0.985), 0.060, TETE_C), ((0.050, 0.975, 1.055), (0.080, 0.835, 1.085), 0.080, mix(TETE_C, MIEL, 0.4)),
                       ((0.030, 0.900, 1.095), (0.042, 0.740, 1.125), 0.090, mix(TETE_C, MIEL, 0.4)), ((0.090, 0.900, 1.075), (0.130, 0.750, 1.070), 0.085, TETE_C)):
        for s in (1, -1):
            L.append(((s * a[0], a[1], a[2]), (s * b[0], b[1], b[2]), w, (mix(c, NOIR, 0.34), mix(c, MIEL, 0.18))))
    m.add(touffe(v, L, graine=6, forme="lame", epais=0.20, deux_tons=0.19, enfonce=0.012, desordre=0.09))
    return m


def bouche():
    v = Volume()
    v.chain([((0.072, 0.930, 0.785), 0.050), ((0.036, 1.030, 0.745), 0.045), ((0.016, 1.106, 0.738), 0.039)], k=0)
    v.chain([((0, 0.970, 0.760), 0.055), ((0, 1.120, 0.738), 0.036)], k=0.03)
    v.tranche(lambda p: _levre(p[..., 1]) + 0.004 - p[..., 2], k=0.003)
    zone = lambda p, n: "noir" if p.z > lev(p.y) - 0.0010 else "dessous"
    m = taille(v, 42, 0.0060, lambda p, n: NOIR if zone(p, n) == "noir" else mix(TETE_O, MUSEAU, 0.35 * pas(1.03, 1.10, p.y)), zone, doux=0.5)
    L = [((s * x, y, 0.710), (s * x * 0.9, y - 0.045, 0.705 - h), 0.058, (mix(TETE_O, NOIR, 0.25), TETE_O)) for x, y, h in ((0.016, 1.035, 0.040), (0.046, 1.010, 0.040), (0.018, 0.985, 0.050), (0.066, 0.965, 0.045)) for s in (1, -1)]
    m.add(touffe(v, L, graine=2, forme="lame", epais=0.15, enfonce=0.006))
    dents = griffe((0.026, 1.110, 0.745), (0.027, 1.117, 0.780), 0.0090, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0))
    for x in (0.006, 0.016):
        dents.add(griffe((x, 1.125, 0.738), (x, 1.126, 0.752), 0.0050, col=IVOIRE, pointe=IVOIRE, haut=(0, 1, 0)))
    m.add(dents.both())
    return m


def yeux():
    """Petit œil brun, enfoncé : presque noir, un seul reflet chaud."""
    k = 1.0
    dehors = [(0.0260, -0.0130), (0.0160, -0.0040), (0.0080, 0.0050), (-0.0020, 0.0095), (-0.0120, 0.0090), (-0.0240, 0.0035),
              (-0.0150, -0.0070), (-0.0060, -0.0110), (0.0040, -0.0118), (0.0150, -0.0120)]
    dedans = [(0.0122, -0.0056), (0.0096, -0.0020), (0.0060, 0.0022), (-0.0010, 0.0046), (-0.0078, 0.0040), (-0.0122, 0.0004),
              (-0.0098, -0.0048), (-0.0040, -0.0076), (0.0025, -0.0084), (0.0085, -0.0074)]
    return oeil(0.0175 * k, [(a * k, b * k) for a, b in dehors], [(a * k, b * k) for a, b in dedans], srgb("#7a4a22"), srgb("#3a2212"), NOIR, prof=0.0058, pupille=17)


def oreilles():
    v = Volume(sym=False)
    c = Vector(OREILLE)
    v.ell(c + Vector((0.012, 0, 0.040)), (0.070, 0.036, 0.076), k=0, yaw=-24, roll=-24)
    v.cut_ell(c + Vector((0.012 + 0.016, 0.042, 0.036)), (0.054, 0.044, 0.061), k=0.006, yaw=-24, roll=-24)
    creux = c + Vector((0.028, 0.042, 0.036))
    zone = lambda p, n: "dedans" if (p - creux).length < 0.066 and n.y > 0.05 and p.y < c.y + 0.022 else "dehors"
    return taille(v, 44, 0.0050, lambda p, n: mix(NOIR, BRUN, 0.45) if zone(p, n) == "dedans" else mix(TETE_C, TETE_O, 0.35 * pas(0.3, -0.6, n.y)), zone, doux=0.2)


# ----------------------------------------------------------------------------- pattes
def _patte(cx, cy, tz, arr=False):
    """Patte plantigrade large à cinq doigts, longues griffes claires."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.02), 0.098), ((cx, cy + 0.015, 0.085), 0.100)], k=0)
    v.ell((cx, cy + 0.055, 0.062), (0.108, 0.125, 0.066), k=0.04)
    if arr:
        v.ell((cx, cy - 0.055, 0.055), (0.078, 0.085, 0.060), k=0.04)                                     # talon posé
    doigts = [(-0.088, 0.118, 0.028), (-0.046, 0.156, 0.032), (0.0, 0.168, 0.033), (0.046, 0.156, 0.032), (0.088, 0.118, 0.028)]
    for dx, dy, r in doigts:
        v.chain([((cx + dx * 0.85, cy + 0.060, 0.082), r * 0.9), ((cx + dx, cy + dy - 0.040, 0.070), r * 1.08), ((cx + dx * 1.02, cy + dy, 0.042), r)], k=0.003, sx=0.88)
    v.plane((0, 0, 0.002), (0, 0, -1), k=0.002)
    zone = lambda p, n: p.z < 0.007
    m = taille(v, 100, 0.0062, lambda p, n: NOIR if p.z < 0.007 else mix(PIED, SOMBRE, 0.5 + 0.5 * _al(p, 2)), zone, doux=0.15, nuance=0.10, compact=0.35)
    for dx, dy, r in doigts:
        b = (cx + dx * 1.02, cy + dy + r * 0.62, 0.052)
        m.add(griffe(b, (b[0] + dx * 0.10, b[1] + 0.080, 0.004), 0.0190, plat=0.66, courbe_=0.42, col=GRIFFE, pointe=mix(IVOIRE, GRIFFE, 0.25)))
    return m


def _pointes(vol, regle_ou, graine, couleur, long=0.17, large=0.095, sens=(0, -0.30, -1)):
    r = Pelage(ou=regle_ou, sens=sens, long=long, large=large, couleur=couleur, leve=0.13, epais=0.14, deux_tons=0.17, pas=(0.44, 0.72), forme="lame", droit=True, courbure=0.04, desordre=0.10, nuance=0.10)
    return meches(vol, r, nuage(vol, 0.015), graine)


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.020, 0.310, 0.760), (0.125, 0.205, 0.260), k=0, pitch=-12)
    u.ell((x, 0.215, 0.600), (0.112, 0.150, 0.180), k=0.07, pitch=-6)
    u.chain([((x, 0.36, 0.70), 0.150), ((x, 0.285, 0.48), 0.150)], k=0.07)
    haut = taille(u, 38, 0.0135, robe, nuance=0.13)
    # racines claires, et aucune sous le tronc : la patte qui recule les sortirait de la toison
    poil = lambda p: (mix(robe(p), NOIR, 0.12), mix(robe(p), MIEL, 0.10))
    haut.add(_pointes(u, lambda p, n: 1.0 if n.x > -0.2 and 0.46 < p.z < 0.80 - 0.18 * pas(0.30, 0.18, p.y) else 0.0, 7, poil, 0.205, 0.115))
    b = Volume(sym=False)
    b.chain([((x, 0.255, 0.500), 0.155), ((x, 0.290, 0.390), 0.150), ((x, 0.345, 0.240), 0.128), ((x, 0.380, 0.125), 0.108)], k=0, sx=0.94)
    b.chain([((x, 0.150, 0.490), 0.070), ((x, 0.205, 0.340), 0.068), ((x, 0.300, 0.170), 0.055)], k=0.05)
    bas = taille(b, 40, 0.0110, jambe, nuance=0.13, compact=0.15, doux=0.4)
    bas.add(_pointes(b, lambda p, n: 1.0 if n.y < 0.15 and 0.22 < p.z < 0.52 else 0.0, 8, lambda p: (mix(jambe(p), NOIR, 0.2), mix(jambe(p), ROUX, 0.25))))
    return haut, bas, _patte(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.020, -0.450, 0.660), (0.135, 0.270, 0.270), k=0, pitch=8)
    u.chain([((x + 0.004, -0.33, 0.68), 0.140), ((x + 0.006, -0.310, 0.47), 0.125)], k=0.09)
    u.chain([((x, -0.600, 0.68), 0.130), ((x, -0.570, 0.45), 0.120)], k=0.09)
    haut = taille(u, 40, 0.0140, robe, nuance=0.13)
    poil = lambda p: (mix(robe(p), NOIR, 0.18), mix(robe(p), MIEL, 0.22))
    haut.add(_pointes(u, lambda p, n: 1.0 if n.y < -0.40 and 0.40 < p.z < 0.80 else 0.0, 9, poil, 0.20, 0.11))
    b = Volume(sym=False)
    b.chain([((x, -0.375, 0.480), 0.155), ((x, -0.470, 0.370), 0.140), ((x, -0.580, 0.235), 0.112), ((x, -0.620, 0.125), 0.100)], k=0, sx=0.90)
    b.chain([((x, -0.560, 0.44), 0.090), ((x, -0.665, 0.270), 0.075), ((x, -0.700, 0.130), 0.055)], k=0.06)
    bas = taille(b, 40, 0.0110, jambe, nuance=0.13, compact=0.15, doux=0.4)
    bas.add(_pointes(b, lambda p, n: 1.0 if n.y < -0.35 and 0.20 < p.z < 0.50 else 0.0, 10, lambda p: (mix(jambe(p), NOIR, 0.2), mix(jambe(p), MIEL, 0.40))))
    return haut, bas, _patte(x, CHEVILLE[1], CHEVILLE[2], True)


# ----------------------------------------------------------------------------- queue
def queue():
    """Moignon de queue sous une touffe : trois segments courts, comme l'exige le squelette commun."""
    pts = [((0, -0.670, 0.830), 0.070), ((0, -0.720, 0.795), 0.058), ((0, -0.750, 0.755), 0.048), ((0, -0.770, 0.715), 0.036), ((0, -0.780, 0.680), 0.022)]
    segs = []
    for a, b, k in ((0, 3, 12), (1, 4, 10), (2, 5, 10)):
        s = Volume()
        s.chain(pts[a:b], k=0)
        segs.append(taille(s, k, 0.0075, robe, nuance=0.1, doux=0.3))
    v = Volume(sym=False)
    v.chain(pts, k=0)
    c = lambda p: (mix(robe(p), NOIR, 0.2), mix(robe(p), MIEL, 0.3))
    segs[0].add(touffe(v, [((dx, -0.735, 0.83), (dx * 1.2, -0.805, 0.700), 0.09, c(Vector((0, -0.7, 0.86)))) for dx in (0.035, -0.035)], forme="lame", epais=0.15))
    segs[2].add(touffe(v, [((dx, -0.765 + dy, 0.74), (dx * 0.4, -0.800 + dy, 0.620), 0.08, c(Vector((0, -0.7, 0.80)))) for dx, dy in ((0.03, 0), (-0.03, 0), (0, -0.03), (0, 0.03))], forme="lame", epais=0.18))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=46, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 1.13)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.075, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.060, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
