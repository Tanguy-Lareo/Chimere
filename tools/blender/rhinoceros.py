"""Rhinocéros : modèle définitif, d'après l'artwork 10 (en bas à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image par projection (caméra -60°, 3,5°) : garrot 0,92 m, croupe 0,88, ventre 0,24, museau (y 0,92 ; z 0,35),
œil (0,70 ; 0,47), pointe de la grande corne (1,00 ; 0,70). Un bloc : grands plans de cuir, plaque d'épaule en surplomb, plis cernés.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea

A = "rhinoceros"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#120f0d")
CUIR = srgb("#82766c")
CUIR_SOMBRE = srgb("#62574f")
CUIR_CLAIR = srgb("#a59587")
CUIR_CHAUD = srgb("#947a64")
CUIR_FROID = srgb("#7f7976")
PLI = srgb("#251e1a")
CORNE_B, CORNE_M, CORNE_P = srgb("#6e5747"), srgb("#a1866f"), srgb("#d2bca4")
ONGLE = srgb("#8b7a69")
CHAIR = srgb("#5a3f3a")

# Points d'articulation
CORPS, COU, TETE = (0, 0, 0.560), (0, 0.440, 0.620), (0, 0.590, 0.580)
EPAULE, COUDE, POIGNET = (0.185, 0.310, 0.530), (0.185, 0.262, 0.330), (0.185, 0.305, 0.110)
HANCHE, GENOU, CHEVILLE = (0.180, -0.350, 0.510), (0.180, -0.300, 0.335), (0.180, -0.410, 0.115)
QUEUE, Q2, Q3 = (0, -0.575, 0.690), (0, -0.640, 0.560), (0, -0.655, 0.440)
MACHOIRE = (0, 0.665, 0.325)


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(13 * p[1] + 9 * p[2] + a) * math.cos(11 * p[2] - 10 * x + 2.1 * a) + math.sin(23 * p[1] - 19 * p[2] + 3.3 * a + 15 * x))


def cuir(p, n=None):
    """Gris-beige : froid sur le dos, plus chaud sur les flancs, terreux en bas."""
    k = _al(p, 3)
    c = mix(CUIR, CUIR_CLAIR, 0.55 * k) if k > 0 else mix(CUIR, CUIR_SOMBRE, -0.55 * k)
    if n is not None:
        c = mix(c, CUIR_FROID, 0.45 * pas(0.35, 0.9, n.z))
        c = mix(c, CUIR_CHAUD, 0.45 * pas(0.35, -0.3, n.y) * pas(0.7, 0.2, n.z))
        c = mix(c, CUIR_SOMBRE, 0.60 * pas(-0.15, -0.8, n.z))
    return c


def ride(vol, pts, r=0.006, haut=(0, 0, 1), clair=None, m=3, bombe=0.45):
    """Pli de peau : bourrelet effilé posé sur la chair, clair côté `haut`, noir dessous. pts : [(x, y, z)] ramenés sur vol.

    Chaque tronçon est une maille à part : un long pli suit la peau sans rester raide."""
    P, N = [], []
    for q in lisse(pts, m):
        p, n = vol.poser(q)
        P.append(np.asarray(p)); N.append(np.asarray(n))
    P, h, g = np.array(P), np.asarray(haut, float), Geo()
    k, rows = len(P) - 1, []
    for i, (p, n) in enumerate(zip(P, N)):
        ax = P[min(i + 1, k)] - P[max(i - 1, 0)]; ax /= np.linalg.norm(ax)
        t = np.cross(n, ax); t /= np.linalg.norm(t)
        if t.dot(h) < 0:
            t = -t
        e = r * max(0.06, math.sin(math.pi * (0.06 + 0.88 * i / k))) ** 0.6
        rows.append((p + t * e * 2.2 - n * e * 0.35, p + n * e * bombe, p - t * e * 0.45 + n * e * bombe * 0.6, p - t * e * 1.1 - n * e * 0.35))
    for i, (ra, rb) in enumerate(zip(rows, rows[1:])):
        base = clair or cuir(Vector(P[i]), Vector(N[i]))
        a, b = [g.vert(q, base) for q in ra], [g.vert(q, base) for q in rb]
        for j, c in enumerate((mix(base, CUIR_CLAIR, 0.25), mix(base, PLI, 0.45), PLI, PLI)):
            j2 = (j + 1) % 4
            for tri in ((a[j], a[j2], b[j2]), (a[j], b[j2], b[j])):
                va, vb, vc = (g.v[q] for q in tri)
                if (vb - va).cross(vc - va).dot(Vector(N[i])) * (1 if j < 3 else -1) < 0:
                    tri = (tri[0], tri[2], tri[1])
                e = 1 + 0.08 * _alea((va + vb + vc) / 3, 5)
                g.fc[len(g.f)] = [tuple(min(1.0, x * e) for x in c) + (0.5,)] * 3
                g.face(tri, POIL)
    return g


# ----------------------------------------------------------------------------- tronc
EPAULIERE = [(0.150, 0.800), (0.150, 0.610), (0.162, 0.425), (0.215, 0.440), (0.330, 0.470), (0.430, 0.440), (0.500, 0.398), (0.485, 0.560), (0.440, 0.740), (0.390, 0.900), (0.250, 0.920)]
CULOTTE = [(-0.700, 0.900), (-0.400, 0.860), (-0.335, 0.720), (-0.305, 0.560), (-0.290, 0.450), (-0.225, 0.360), (-0.230, 0.300), (-0.400, 0.270), (-0.700, 0.300)]


def _dans(poly):
    """Distance signée (positive dedans) à un contour dessiné dans le plan (y, z)."""
    A_ = np.array(poly, float); B_ = np.roll(A_, -1, axis=0)

    def f(p):
        q = np.asarray(p, float)[..., 1:3]
        d, dedans = np.full(q.shape[:-1], 9.0), np.zeros(q.shape[:-1], bool)
        for a, b in zip(A_, B_):
            e = b - a
            t = np.clip(((q - a) @ e) / (e @ e), 0, 1)
            d = np.minimum(d, np.linalg.norm(q - a - t[..., None] * e, axis=-1))
            c = (a[1] > q[..., 1]) != (b[1] > q[..., 1])
            with np.errstate(divide="ignore", invalid="ignore"):
                dedans ^= c & (q[..., 0] < (b[0] - a[0]) * (q[..., 1] - a[1]) / (b[1] - a[1]) + a[0])
        return np.where(dedans, d, -d)
    return f


_epl, _cul = _dans(EPAULIERE), _dans(CULOTTE)
epl = lambda p: float(_epl(np.array([[p.x, p.y, p.z]]))[0])
cul = lambda p: float(_cul(np.array([[p.x, p.y, p.z]]))[0])
flanc = lambda p: pas(0.03, 0.12, abs(p.x))                                                               # relief nul sur l'échine


def chair():
    v = Volume()
    v.ell((0, -0.060, 0.550), (0.256, 0.420, 0.300), k=0)                                                  # tonneau
    v.ell((0, -0.340, 0.615), (0.228, 0.245, 0.250), k=0.05)                                               # croupe
    v.ell((0.130, -0.360, 0.500), (0.108, 0.185, 0.225), k=0.04)                                           # cuisse
    v.ell((0, 0.300, 0.660), (0.195, 0.235, 0.245), k=0.05)                                                # garrot
    v.ell((0.135, 0.310, 0.570), (0.100, 0.172, 0.245), k=0.04)                                            # épaule
    v.ell((0, 0.400, 0.470), (0.180, 0.170, 0.195), k=0.05)                                                # poitrail
    v.chain([((0, -0.480, 0.745), 0.045), ((0, -0.215, 0.838), 0.040), ((0, 0.000, 0.810), 0.036), ((0, 0.180, 0.836), 0.036), ((0, 0.315, 0.868), 0.050)], k=0.06)   # échine
    return v


def corps():
    v = chair()
    m = fini(v, 330, 0.0110, cuir, doux=0.35, regul=0.12, nuance=0.20)
    # épaulière et culotte : deux grandes plaques en surplomb, qui coiffent la naissance des pattes
    ve, vc = chair(), chair()
    ve.ajoute(haut_avant(), 0.05); vc.ajoute(haut_arriere(), 0.05)
    g = coque(ve, lambda p: min(epl(p), p.x - 0.022), 420, 0.0110, lambda p: 0.003 + 0.023 * flanc(p) * (0.15 + 0.85 * pas(0.86, 0.62, p.z)), cuir, PLI, nuance=0.19)
    g.add(coque(vc, lambda p: min(cul(p), p.x - 0.022), 420, 0.0110, lambda p: 0.003 + 0.017 * flanc(p) * pas(0.88, 0.72, p.z), cuir, PLI, nuance=0.19))
    for pts, r in (([(-0.040, 0.640), (-0.005, 0.520), (0.020, 0.380)], 0.008), ([(0.075, 0.560), (0.090, 0.470), (0.120, 0.360)], 0.007)):
        g.add(ride(v, [(0.30, y, z) for y, z in pts], r, (0, 1, 0)))
    return m.add(g.both())


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.360, 0.630), 0.235), ((0, 0.460, 0.612), 0.232), ((0, 0.520, 0.590), 0.205)], k=0, sx=0.80)
    # deux grands plis en collier, derrière la joue
    for y0, y1, r in ((0.480, 0.475, 0.026), (0.535, 0.530, 0.022)):
        v.chain([((0.060, y0 - 0.035, 0.790 - 2 * (y0 - 0.480)), r * 0.8), ((0.150, y0 - 0.012, 0.690), r), ((0.178, y0, 0.570), r * 1.1), ((0.160, y1 + 0.010, 0.440), r * 1.1), ((0.080, y1 + 0.030, 0.365), r)], k=0.012)
    v.plane((0, 0.600, 0.580), (0, 1, -0.30), k=0.03)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = chair()
        _tout.ajoute(encolure(), 0.02); _tout.ajoute(crane(), 0.02)
    return _tout


def cou():
    v = encolure()
    m = fini(v, 240, 0.0090, cuir, doux=0.35, regul=0.15, nuance=0.18)
    t, g = ensemble(), Geo()
    y0 = lambda p, y: y - 0.55 * max(0.0, p.z - 0.62) - 0.10 * max(0.0, 0.62 - p.z) + 0.04 * math.sin(9 * p.z) * 0.2
    for a, b, h in ((0.440, 0.513, 0.006), (0.516, 0.562, 0.011)):
        g.add(coque(t, lambda p: min(p.y - y0(p, a), y0(p, b) - p.y, p.x - 0.07, p.z - 0.385, 0.800 - p.z), 560, 0.0100, lambda p: 0.001 + h * flanc(p) * pas(0.790, 0.700, p.z) * pas(0.385, 0.435, p.z), cuir, PLI, epais=0.015))
    return m.add(g.both())


# ----------------------------------------------------------------------------- tête
OEIL = (0.1130, 0.697, 0.4760)
OREILLE = (0.0900, 0.600, 0.700)
SIEGE = (0, 0.858, 0.440)
_levre = courbe([(0.55, 0.300), (0.66, 0.300), (0.735, 0.306), (0.765, 0.297), (0.80, 0.284), (0.86, 0.278), (0.95, 0.280)])


def lev(y):
    return float(_levre(y))


NARINE = (0.868, 0.335)


def crane():
    v = Volume()
    v.ell((0, 0.625, 0.615), (0.128, 0.105, 0.135), k=0)                                                  # crâne
    v.ell((0.074, 0.625, 0.455), (0.066, 0.105, 0.168), k=0.03)                                            # ganache
    v.chain([((0, 0.665, 0.560), 0.116), ((0, 0.745, 0.455), 0.102), ((0, 0.815, 0.375), 0.088)], k=0.03)  # face
    v.ell((0, 0.850, 0.330), (0.094, 0.072, 0.076), k=0.03)                                                # mufle carré
    v.chain([((0.066, 0.640, 0.365), 0.062), ((0.070, 0.755, 0.345), 0.054), ((0.060, 0.840, 0.330), 0.050)], k=0.03)     # babine
    v.ell((0, 0.850, 0.425), (0.058, 0.066, 0.048), k=0.03)                                                # socle de la grande corne
    v.ell((0, 0.765, 0.505), (0.050, 0.055, 0.040), k=0.03)
    v.chain([((0.082, 0.655, 0.560), 0.030), ((0.098, 0.700, 0.512), 0.024), ((0.082, 0.750, 0.470), 0.018)], k=0.018)    # arcade
    v.chain([((0.094, 0.640, 0.445), 0.030), ((0.092, 0.720, 0.418), 0.022), ((0.074, 0.780, 0.385), 0.018)], k=0.022)   # pommette
    v.cut_ell((0.126, 0.698, 0.476), (0.024, 0.026, 0.017), k=0.008)                                        # orbite
    v.cut_chain([((0.118, 0.770, 0.365), 0.016), ((0.112, 0.755, 0.420), 0.012)], k=0.02)                   # creux de la joue
    v.ell((0.066, 0.862, 0.332), (0.034, 0.042, 0.040), k=0.012)                                            # naseau
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.004)
    return v


def tete():
    v = crane()
    levre = lambda p: p.z - lev(p.y) - 0.0018

    def narine(p):
        a, b = p.y - NARINE[0], p.z - NARINE[1]
        a, b = a * 0.906 + b * 0.423, b * 0.906 - a * 0.423
        return 0.017 * (1 - math.hypot(a / 0.021, (b - 0.35 * a - 0.002) / 0.0125)) if p.x > 0.045 else -0.01

    def face(p, n):
        if levre(p) < 0 and p.y > 0.70:
            return NOIR
        if narine(p) > 0:
            return NOIR
        c = cuir(p * 1.6, n)
        c = mix(c, CUIR_CLAIR, 0.30 * pas(0.40, 0.55, p.z) * pas(0.5, 1.0, n.y + n.z))
        o = Vector((abs(p.x), p.y, p.z)) - Vector(OEIL)
        return mix(c, PLI, 0.70 * pas(0.034, 0.016, o.length))
    m = fini(v, 360, 0.0062, face, doux=0.40, regul=0.12, nuance=0.20, limites=[levre, (narine, 0.15, 0.009)])
    g = Geo()
    X = 0.125
    for pts, r, haut in (
            # paupières et poches de l'œil
            ([(X, 0.672, 0.478), (X, 0.684, 0.496), (X, 0.704, 0.497), (X, 0.722, 0.482)], 0.0055, (0, 0, 1)),
            ([(X, 0.662, 0.482), (X, 0.680, 0.508), (X, 0.708, 0.508), (X, 0.732, 0.488)], 0.0045, (0, 0, 1)),
            ([(X, 0.670, 0.470), (X, 0.684, 0.456), (X, 0.704, 0.455), (X, 0.728, 0.470)], 0.0050, (0, 0, -1)),
            ([(X, 0.660, 0.468), (X, 0.678, 0.444), (X, 0.704, 0.441), (X, 0.734, 0.458)], 0.0045, (0, 0, -1)),
            ([(X, 0.662, 0.452), (X, 0.682, 0.429), (X, 0.708, 0.427), (X, 0.730, 0.440)], 0.0035, (0, 0, -1)),
            # bourrelet du naseau, puis rides du mufle
            ([(0.10, 0.846, 0.318), (0.10, 0.842, 0.338), (0.10, 0.856, 0.357), (0.09, 0.880, 0.360), (0.08, 0.896, 0.346), (0.08, 0.896, 0.326)], 0.0100, (0, 0, 1)),
            ([(0.09, 0.800, 0.355), (0.09, 0.822, 0.372), (0.07, 0.865, 0.374), (0.03, 0.905, 0.366), (0.012, 0.915, 0.364)], 0.0062, (0, 0, 1)),
            ([(0.09, 0.790, 0.372), (0.08, 0.825, 0.392), (0.06, 0.870, 0.391), (0.02, 0.905, 0.385), (0.012, 0.910, 0.384)], 0.0056, (0, 0, 1)),
            ([(0.09, 0.795, 0.392), (0.075, 0.830, 0.408), (0.05, 0.880, 0.402)], 0.0045, (0, 0, 1)),
            ([(0.06, 0.900, 0.346), (0.03, 0.918, 0.342), (0.012, 0.921, 0.341)], 0.0050, (0, 0, 1)),
            # collerette de la grande corne
            ([(0.010, 0.905, 0.398), (0.060, 0.890, 0.415), (0.080, 0.858, 0.445), (0.060, 0.815, 0.490), (0.015, 0.800, 0.505)], 0.0065, (1, 0, -0.2)),
            # commissure
            ([(0.09, 0.762, 0.330), (0.09, 0.742, 0.322), (0.09, 0.738, 0.306), (0.09, 0.750, 0.300)], 0.0060, (0, -1, 0)),
            ([(0.09, 0.770, 0.342), (0.09, 0.735, 0.334), (0.09, 0.724, 0.310)], 0.0050, (0, -1, 0)),
            # pli derrière le front, à la racine de l'oreille
            ([(0.10, 0.572, 0.690), (0.10, 0.610, 0.672), (0.09, 0.650, 0.682), (0.06, 0.672, 0.700)], 0.0065, (0, 0, 1)),
            ([(0.11, 0.575, 0.665), (0.105, 0.620, 0.648), (0.09, 0.662, 0.660)], 0.0052, (0, 0, 1))):
        g.add(ride(v, pts, r, haut))
    return m.add(g.both())


def bouche():
    v = Volume()
    v.chain([((0.048, 0.660, 0.312), 0.036), ((0.056, 0.760, 0.286), 0.034), ((0.052, 0.835, 0.274), 0.032)], k=0)
    v.ell((0, 0.845, 0.272), (0.074, 0.050, 0.030), k=0.02)
    v.chain([((0, 0.690, 0.300), 0.040), ((0, 0.840, 0.270), 0.028)], k=0.03)
    v.tranche(lambda p: _levre(p[..., 1]) + 0.006 - p[..., 2], k=0.003)
    bord = lambda p: p.z - lev(p.y) - 0.0015

    def col(p, n):
        if bord(p) > 0:
            return CHAIR if abs(p.x) < 0.035 and p.y < 0.85 else NOIR
        return mix(cuir(p * 1.6, n), CUIR_CHAUD, 0.25)
    m = fini(v, 200, 0.0055, col, limites=[bord], doux=0.4, nuance=0.12, regul=0.25)
    g = ride(v, [(0.09, 0.745, 0.284), (0.09, 0.790, 0.268), (0.08, 0.840, 0.262), (0.03, 0.885, 0.262)], 0.0045)
    return m.add(g.both())


def yeux():
    dehors = [(0.0240, -0.0040), (0.0130, 0.0060), (0.0010, 0.0115), (-0.0120, 0.0105), (-0.0210, 0.0010), (-0.0140, -0.0085), (0.0000, -0.0110), (0.0130, -0.0095)]
    dedans = [(0.0165, -0.0030), (0.0090, 0.0030), (0.0005, 0.0065), (-0.0080, 0.0060), (-0.0145, 0.0005), (-0.0090, -0.0055), (0.0000, -0.0075), (0.0090, -0.0062)]
    return oeil_amande(0.0150, srgb("#2a1b12"), srgb("#150d09"), dehors, dedans, srgb("#2a211c"), reflet=0.17, pupille=0.6, galbe=10.0)


def oreilles():
    """Cornet dressé, ouvert vers l'avant, bord échancré."""
    prof = [(-0.18, 0.044, 0.026, 0.006), (0.05, 0.054, 0.036, 0.007), (0.28, 0.086, 0.046, 0.007), (0.55, 0.106, 0.042, 0.007), (0.80, 0.096, 0.028, 0.006), (0.95, 0.062, 0.012, 0.005), (1.0, 0.036, 0.004, 0.002)]
    return feuille((0.088, 0.598, 0.690), (0.180, 0.604, 0.842), (0.34, 0.94, 0.05), prof, lambda t: mix(CUIR, CUIR_CLAIR, 0.2 + 0.5 * t), mix(CUIR_SOMBRE, CUIR_CHAUD, 0.35), CUIR_CLAIR, mix(PLI, NOIR, 0.3))


def cornes():
    """Les deux cornes du nez, d'une pièce : la grande porte l'emplacement, la petite suit derrière."""
    ton = lambda t, j, p: mix(mix(CORNE_B, CORNE_M, pas(-0.15, 0.40, t)), CORNE_P, pas(0.35, 1.05, t))
    g = boudin([(0, 0.838, 0.418, 0.070), (0, 0.868, 0.458, 0.073), (0, 0.904, 0.498, 0.058), (0, 0.936, 0.545, 0.043), (0, 0.966, 0.600, 0.029), (0, 0.988, 0.652, 0.017), (0, 1.004, 0.706, 0.002)], ton, n=7, axe=(1, 0, 0), plat=1.0, nuance=0.16, tour=0.25)
    g.add(boudin([(0, 0.757, 0.498, 0.046), (0, 0.780, 0.532, 0.049), (0, 0.802, 0.566, 0.034), (0, 0.822, 0.604, 0.018), (0, 0.837, 0.642, 0.002)], ton, n=6, axe=(1, 0, 0), plat=1.0, nuance=0.16, tour=0.25))
    return g


# ----------------------------------------------------------------------------- pattes
def _pied(cx, cy, tz):
    """Pied d'éléphant : colonne évasée, trois gros ongles en dôme."""
    v = Volume(sym=False)
    v.chain([((cx, cy - 0.004, tz + 0.045), 0.078), ((cx, cy + 0.004, tz - 0.015), 0.086), ((cx, cy + 0.015, 0.040), 0.098)], k=0, sx=0.94)
    ongles = [(0, 0.080, 0.050, 0.046), (66, 0.082, 0.040, 0.040), (-66, 0.082, 0.040, 0.040)]
    P = []
    for ang, L, r, h in ongles:
        a = math.radians(ang)
        c = np.array((cx + math.sin(a) * L, cy + 0.018 + math.cos(a) * L, 0.0))
        v.ell((c[0] - math.sin(a) * 0.022, c[1] - math.cos(a) * 0.022, 0.034), (r * 0.98, r * 0.98, h + 0.010), k=0.012)
        P.append((c, a, r, h))
    v.plane((0, 0, 0.0015), (0, 0, -1), k=0.002)
    m = fini(v, 130, 0.0068, lambda p, n: NOIR if p.z < 0.004 else mix(cuir(p, n), CUIR_CHAUD, 0.25), doux=0.4, regul=0.25, nuance=0.18)
    for c, a, r, h in P:
        o = Volume(sym=False)
        o.ell((c[0] - math.sin(a) * 0.004, c[1] - math.cos(a) * 0.004, 0.010), (r * 1.0, r * 1.0, h + 0.008), k=0, yaw=0)
        o.plane((0, 0, 0.001), (0, 0, -1), k=0.002)
        k = facettes(o, 34, 0.0055, doux=0.3, regul=0.2, mat=DUR)
        peindre(k, lambda p, n: mix(mix(ONGLE, CUIR_SOMBRE, 0.35 * pas(0.03, 0.0, p.z)), CUIR_CLAIR, 0.5 * max(0.0, n.z)), 0.12)
        m.add(k)
        # sillon noir qui cerne l'ongle
        arc = [(c[0] + math.cos(t) * math.cos(a) * r * 1.10 - math.sin(a) * 0.006, c[1] - math.cos(t) * math.sin(a) * r * 1.10 - math.cos(a) * 0.006, 0.010 + math.sin(t) * (h + 0.018)) for t in np.linspace(0.15, math.pi - 0.15, 5)]
        m.add(ride(v, arc, 0.0075, m=2))
    return m


def haut_avant():
    x = EPAULE[0]
    return Volume(sym=False).chain([((x - 0.050, 0.310, 0.560), 0.100), ((x - 0.022, 0.294, 0.440), 0.108), ((x - 0.004, 0.268, 0.325), 0.098)], k=0, sx=0.92)


def bas_avant():
    x = EPAULE[0]
    v = Volume(sym=False)
    v.chain([((x, 0.265, 0.335), 0.100), ((x + 0.002, 0.285, 0.235), 0.090), ((x, 0.303, 0.150), 0.079), ((x, 0.305, 0.110), 0.080)], k=0, sx=0.94)
    v.ell((x, 0.205, 0.330), (0.050, 0.045, 0.060), k=0.03)
    return v


def haut_arriere():
    x = HANCHE[0]
    v = Volume(sym=False)
    v.ell((x - 0.045, -0.370, 0.480), (0.100, 0.165, 0.175), k=0)
    v.chain([((x - 0.022, -0.340, 0.440), 0.114), ((x, -0.315, 0.330), 0.100)], k=0.03, sx=0.92)
    return v


def bas_arriere():
    x = HANCHE[0]
    v = Volume(sym=False)
    v.chain([((x, -0.318, 0.340), 0.100), ((x, -0.390, 0.245), 0.088), ((x, -0.412, 0.155), 0.078), ((x, -0.410, 0.115), 0.079)], k=0, sx=0.92)
    v.chain([((x, -0.400, 0.330), 0.050), ((x, -0.478, 0.245), 0.036)], k=0.03)                            # pointe du jarret
    return v


def _membre(u, b, cheville, plis):
    haut = fini(u, 100, 0.0105, cuir, doux=0.40, regul=0.15, nuance=0.20)
    bas = fini(b, 110, 0.0080, cuir, doux=0.40, regul=0.15, nuance=0.20)
    for z, dy, r in plis:                                                                                 # bracelets de peau au-dessus du pied
        x, y = cheville[0], cheville[1] + dy
        arc = [(x + math.cos(t) * 0.10, y + math.sin(t) * 0.10, z + 0.012 * math.sin(3 * t)) for t in np.linspace(-0.9, math.pi * 0.95, 7)]
        bas.add(ride(b, arc, r, m=2))
    return haut, bas, _pied(cheville[0], cheville[1] + 0.012, cheville[2])


def avant():
    return _membre(haut_avant(), bas_avant(), POIGNET, ((0.188, -0.006, 0.0070), (0.168, -0.004, 0.0062), (0.272, -0.020, 0.0050)))


def arriere():
    return _membre(haut_arriere(), bas_arriere(), CHEVILLE, ((0.196, -0.004, 0.0070), (0.176, -0.002, 0.0060)))


# ----------------------------------------------------------------------------- queue
def queue():
    """Corde de cuir terminée par un plumeau raide et noir."""
    P = [((0, -0.555, 0.720), 0.034), ((0, -0.605, 0.640), 0.027), ((0, -0.640, 0.560), 0.021), ((0, -0.652, 0.500), 0.018), ((0, -0.655, 0.440), 0.0155), ((0, -0.652, 0.385), 0.013)]
    segs = [fini(Volume(sym=False).chain(P[a:b], k=0), t, 0.0050, cuir, doux=0.4, regul=0.3, nuance=0.13) for a, b, t in ((0, 3, 60), (2, 5, 50), (4, 6, 36))]
    bout = Volume(sym=False).chain(P[4:6], k=0)
    segs[2].add(touffe(bout, [((dx, -0.652 + dy, 0.400 + dz), (dx * 2.6, -0.652 + dy * 2.4, 0.290 + dz), 0.026, mix(PLI, NOIR, 0.3)) for dx, dy, dz in
                              ((0.010, 0, 0.01), (-0.010, 0, 0.01), (0, 0.010, 0.0), (0, -0.010, 0.0), (0.007, 0.007, -0.02), (-0.007, -0.007, -0.02))], graine=4, leve=0.03, epais=0.25, colle=0.0, enfonce=0.006))
    return segs


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=8)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 0.845)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete") or veut("cornes"):
        t = tete()
        if veut("tete"):
            a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
        if veut("cornes"):
            a.cornes("cornes", cornes(), t, SIEGE, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    for typ, fn, h, k, c in (("avant", avant, EPAULE, COUDE, POIGNET), ("arriere", arriere, HANCHE, GENOU, CHEVILLE)):
        if veut(typ):
            u, b, p = fn()
            a.piece(typ, h, [("Upper", u, h, None), ("Lower", b, k, "Upper"), ("Foot", p, c, "Lower")], [("FootTip", (h[0], c[1] + 0.040, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
