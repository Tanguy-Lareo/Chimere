"""Blindé d'ailleurs : prédateur bas à six pattes sous une carapace de tuiles, d'après l'artwork 15 (en haut, deuxième). Repère : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image par projection (caméra -62°, 11°, 217 px par mètre) : crête 0,82 m, museau à y = 0,86, œil à 0,48 ; hanches à y = 0,37, 0,03 et -0,31.
Cou, tronc et queue sortent d'un seul profil (« PROFIL ») : « peau(y, u) » donne un point de la peau, et les tuiles s'y posent (« tuile »).
La carapace est une pièce de dos : le corps nu, dessous, est complet. Greffée ailleurs, le jeu repose chaque tuile sur le nouveau corps (Carapace.cs).
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from coureur import colore, dalle, fend, fut, griffe_pans, souligne

A = "blinde"

NOIR = srgb("#0d0b0a")
BLEU_C, BLEU, BLEU_S = srgb("#9aa8a5"), srgb("#6c807f"), srgb("#3c4b4c")
ROUILLE_C, ROUILLE, ROUILLE_S = srgb("#b48c6c"), srgb("#8a6248"), srgb("#3e2e22")
OS_C, OS, OS_S = srgb("#c4b498"), srgb("#978a70"), srgb("#5a523f")
VERT = srgb("#5c6557")
FILET = srgb("#c0a88a")
CHAIR = srgb("#43211d")
CERNE = srgb("#2c211b")

# y, dessus, dessous, demi-largeur, hauteur du plus large
PROFIL = [(-1.340, 0.066, 0.040, 0.012, 0.052), (-1.150, 0.130, 0.036, 0.048, 0.080), (-0.960, 0.225, 0.052, 0.090, 0.124), (-0.780, 0.350, 0.108, 0.142, 0.200), (-0.620, 0.470, 0.176, 0.196, 0.290),
          (-0.480, 0.572, 0.226, 0.236, 0.340), (-0.310, 0.672, 0.250, 0.272, 0.400), (-0.100, 0.742, 0.254, 0.294, 0.430), (0.120, 0.758, 0.254, 0.298, 0.446), (0.300, 0.722, 0.262, 0.280, 0.452),
          (0.430, 0.660, 0.284, 0.240, 0.450), (0.530, 0.608, 0.324, 0.196, 0.452), (0.620, 0.560, 0.350, 0.150, 0.454)]
DEMI = [(0.0, 1.0), (0.42, 0.93), (0.80, 0.66), (1.0, 0.18), (0.93, -0.38), (0.60, -0.82), (0.0, -1.0)]

CORPS, COU, TETE, QUEUE, Q2, Q3 = (0, 0, 0.420), (0, 0.440, 0.460), (0, 0.565, 0.480), (0, -0.500, 0.350), (0, -0.760, 0.215), (0, -1.020, 0.125)
DOS = (0, 0.020, 0.720)
EPAULE, COUDE, POIGNET = (0.262, 0.370, 0.460), (0.262, 0.262, 0.296), (0.262, 0.372, 0.080)
HANCHE, GENOU, CHEVILLE = (0.262, -0.310, 0.440), (0.262, -0.418, 0.286), (0.262, -0.326, 0.078)
MACHOIRE = (0, 0.590, 0.415)
OEIL = (0.1385, 0.676, 0.482)
FRONT, JOUE = (0, 0.640, 0.570), (0.150, 0.560, 0.440)


# ----------------------------------------------------------------------------- la peau : cou, tronc, queue
def _rang(y):
    return [float(np.interp(y, [p[0] for p in PROFIL], [p[k] for p in PROFIL])) for k in (1, 2, 3, 4)]


def peau(y, u):
    """Point de la peau : y le long de l'échine, u de 0 (arête du dos) à 6 (milieu du ventre), par la gauche ; u < 0 passe à droite."""
    h, b, w, m = _rang(y)
    a, t = abs(u), range(7)
    x, v = float(np.interp(a, t, [d[0] for d in DEMI])), float(np.interp(a, t, [d[1] for d in DEMI]))
    return np.array((math.copysign(1.0, u) * x * w, y, m + (v * (h - m) if v > 0 else v * (m - b))))


def dehors(y, u):
    """Normale adoucie : les tuiles voisines doivent s'aligner malgré les pans."""
    n = np.cross(peau(y, u + 0.8) - peau(y, u - 0.8), peau(y + 0.07, u) - peau(y - 0.07, u))
    return _unit(n if n @ (peau(y, u) - np.array((0, y, _rang(y)[3]))) > 0 else -n)


def tronc(ys, k0=None, k1=None):
    """Sections d'un tronçon. k0, k1 : (décalage, serrage) d'une section d'about, rentrée dans la pièce voisine."""
    def sec(y, k=1.0, dy=0.0):
        d = [peau(y, u) for u in range(7)]
        c = np.array((0, y, _rang(y)[3]))
        d = [c + (p - c) * k + np.array((0, dy, 0)) for p in d]
        return d + [p * np.array((-1, 1, 1)) for p in reversed(d[1:-1])]
    s = [sec(y) for y in ys]
    return ([sec(ys[0], k0[1], k0[0])] if k0 else []) + s + ([sec(ys[-1], k1[1], k1[0])] if k1 else [])


def cuir(n, c):
    """Peau nue : ardoise sur l'échine, rouille au flanc, brun sombre au ventre."""
    h, b, w, m = _rang(c.y)
    t = (c.z - m) / max(1e-6, h - m) if c.z > m else (c.z - m) / max(1e-6, m - b)
    r = mix(ROUILLE, ROUILLE_C, 0.30 + 0.45 * _alea(c, 8))
    r = mix(r, mix(BLEU_S, VERT, 0.45), pas(0.18, 0.62, t + 0.16 * _alea(c, 4)))
    r = mix(r, ROUILLE_S, 0.70 * pas(-0.25, -0.85, t))
    return mix(r, NOIR, 0.22 * pas(0.1, -0.9, n.z))


def chair(ys, L, k0=None, k1=None):
    s = tronc(ys, k0, k1)
    return filets(fend(colore(cage(s), len(s[0]), lambda i, j, n, c: cuir(n, c), 0.09), L))


# ----------------------------------------------------------------------------- les tuiles
def tuile(g, a, b, W, leve, ton, biais=0.0, dos=0.035, epais=0.015, mat=POIL, peau=peau, dehors=dehors, teinte=None, forme=None):
    """Une tuile : feuille de pierre à arête, rebord clair, tranche épaisse, pointe décollée vers l'arrière.

    a, b : (y, u) de la racine et de la pointe sur la peau. W : largeur (m). leve : décollement de la pointe. biais : pointe rejetée
    vers le haut (+) ou le bas (-), en part de W. ton : 0 ardoise, 1 rouille en bas de tuile, 2 rouille. Une seule maille : le jeu la porte d'un bloc.
    Pour une autre bête : peau, dehors (sa peau), teinte(t, bas, alea) à la place de ton, forme : contour [(t, s)] de 7 points."""
    ech = lambda y, u: max(0.02, float(np.linalg.norm(peau(y, u + 0.5) - peau(y, u - 0.5))))
    L = float(np.linalg.norm(peau(*a) - peau(*b)))
    e0 = ech((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    du, dy = (b[1] - a[1]) * e0, b[0] - a[0]
    tx = _unit(np.array((dy, du)))                                              # sens de la pointe, dans le plan de la peau (y, travers)
    ty = np.array((-tx[1], tx[0]))
    ty = ty if ty[1] < 0 else -ty                                               # + : vers l'échine

    def pt(t, s, h):
        y = a[0] + tx[0] * L * t + ty[0] * W * s
        u = a[1] + (tx[1] * L * t + ty[1] * W * s) / e0
        if a[1] > 0:
            u = max(u, 0.015)                                                   # l'échine se partage entre les deux rangs
        return peau(y, u) + dehors(y, u) * h
    ha = lambda t: -0.012 + (dos - 0.002) * pas(0, 0.45, t) + leve * max(0.0, (t - 0.35) / 0.65) ** 1.5
    C = [(0.0, 0.36), (0.34, 0.56), (0.72, 0.38 + 0.50 * biais), (1.0, biais), (0.70, -0.40 + 0.45 * biais), (0.34, -0.54), (0.0, -0.36)]
    C = [(t, s + (biais if t == 1.0 else 0.0)) for t, s in forme] if forme else C
    P = [pt(t, s, ha(t) - 0.010 * (abs(s) > 0.3 and 0 < t < 1)) for t, s in C]
    R = [pt(t, s, ha(t) + k) for t, s, k in ((0.05, 0, 0.004), (0.42, 0.04, 0.017), (0.80, 0.55 * biais, 0.012))]
    ce = sum(P) / len(P)
    nm = _unit(np.cross(P[1] - P[5], P[3] - P[0]))
    nm = nm if nm @ dehors((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) > 0 else -nm
    I = [p + (ce - p) * min(0.4, 0.0085 / max(1e-6, np.linalg.norm(ce - p))) + nm * 0.0010 for p in P]
    B = [p + (ce - p) * 0.10 - nm * epais * (0.6 if t == 0 else 1.0) for p, (t, _) in zip(P, C)]
    al = lambda k: _alea(Vector(ce), 20 + k)
    vP, vI, vB, vR = ([g.vert(p, FILET) for p in q] for q in (P, I, B, R))

    def f(ids, col, vers):
        p, q, r = (np.asarray(g.v[i]) for i in ids)
        if np.cross(q - p, r - p) @ vers < 0:
            ids = (ids[0], ids[2], ids[1])
        c = tuple(max(0.0, min(1.0, x)) for x in col[:3])
        g.fc[len(g.f)] = [c + (0.5,)] * 3 if mat == POIL else c
        g.face(ids, mat)

    def pierre(t, k, bas):
        """Ton d'un pan : t avance vers la pointe ; bas : côté du ventre."""
        if teinte:
            return tuple(x * (1 + 0.10 * al(k + 7)) for x in teinte(t, bas, al(k)))
        c = mix(BLEU_S, BLEU, 0.75 + 0.35 * al(k)) if bas else mix(BLEU, BLEU_C, 0.42 + 0.40 * al(k))
        r = mix(ROUILLE, ROUILLE_C, 0.35 + 0.35 * al(k + 3)) if not bas else mix(ROUILLE_S, ROUILLE, 0.70 + 0.3 * al(k + 3))
        part = {0: 0.10 if t > 0.7 else 0.0, 1: (0.0, 0.42, 0.95)[int(t * 2.9)], 2: 0.90}[ton]
        return tuple(x * (1 + 0.10 * al(k + 7)) for x in mix(c, r, part))
    r0, r1, r2 = vR
    pans = [((r0, vI[0], vI[1]), 0.1, 0), ((r0, vI[1], r1), 0.2, 0), ((r1, vI[1], vI[2]), 0.5, 0), ((r1, vI[2], r2), 0.6, 0), ((r2, vI[2], vI[3]), 0.9, 0),
            ((r0, vI[6], vI[5]), 0.1, 1), ((r0, vI[5], r1), 0.2, 1), ((r1, vI[5], vI[4]), 0.5, 1), ((r1, vI[4], r2), 0.6, 1), ((r2, vI[4], vI[3]), 0.9, 1), ((r0, vI[0], vI[6]), 0.0, 1)]
    for ids, t, bas in pans:
        f(ids, pierre(t, 2 * int(t * 3) + bas, bas), nm)
    n = len(P)
    for i in range(n):
        j = (i + 1) % n
        rebord = tuple(x * (0.80 + 0.22 * _alea(Vector(P[i]), 9)) for x in FILET) if i not in (n - 1,) else BLEU_S
        f((vP[i], vP[j], vI[j]), rebord, nm); f((vP[i], vI[j], vI[i]), rebord, nm)
        vers = (P[i] + P[j]) / 2 - ce
        t = mix(ROUILLE_S, OS_S, 0.35)
        f((vB[i], vB[j], vP[j]), t, vers); f((vB[i], vP[j], vP[i]), t, vers)
    c = g.vert(sum(B) / n, FILET)
    for i in range(n):
        f((vB[i], vB[(i + 1) % n], c), mix(NOIR, ROUILLE_S, 0.35), -nm)
    return g


def rang(g, racines, L, u0, u1, W, leve, tons, biais=0.0):
    """Rang de tuiles, de l'avant vers l'arrière. L, W, leve : valeurs, ou fonctions de y."""
    v = lambda q, y: q(y) if callable(q) else q
    for k, y in enumerate(racines):
        tuile(g, (y, u0), (y - v(L, y), u1), v(W, y), v(leve, y), tons[k % len(tons)], biais)
    return g


def carapace():
    g = Geo()
    fl = lambda y: 1.0 - 0.22 * pas(-0.10, -0.42, y) - 0.10 * pas(0.30, 0.52, y)
    for y, b in ((0.410, 0.30), (0.262, 0.30), (0.114, 0.24), (-0.034, 0.16), (-0.182, 0.08), (-0.325, 0.04)):
        tuile(g, (y, 1.00), (y - 0.315 * fl(y), 0.66), 0.250 * fl(y), 0.080 * fl(y), 0, b)
    rang(g, (0.440, 0.290, 0.120, -0.050, -0.220, -0.375), lambda y: 0.290 * fl(y), 1.95, 2.12, lambda y: 0.225 * fl(y), lambda y: 0.048 * fl(y), (0, 1, 1, 1, 1, 0), -0.24)
    for y, t in ((0.265, 1), (-0.075, 1), (-0.400, 0)):                        # entre les pattes seulement : les cuisses sortent de sous la carapace
        tuile(g, (y, 2.95), (y - 0.200, 3.10), 0.170, 0.024, t, -0.14)
    return g.both()


# ----------------------------------------------------------------------------- tronc, cou, queue
def corps():
    return chair([-0.560, -0.480, -0.310, -0.200, -0.100, 0.020, 0.120, 0.210, 0.300, 0.430, 0.490], 0.105)


def cou():
    m = chair([0.360, 0.430, 0.480, 0.530, 0.575, 0.620], 0.100, k0=(-0.030, 0.72))
    g = Geo()
    tuile(g, (0.560, 0.95), (0.410, 0.60), 0.165, 0.062, 0, 0.20)
    tuile(g, (0.565, 2.10), (0.440, 2.15), 0.135, 0.030, 0, -0.05)
    return m.add(g.both())


def queue():
    segs = []
    for ys, about in (([-0.450, -0.500, -0.620, -0.760], None), ([-0.760, -0.870, -1.020], 0.045), ([-1.020, -1.150, -1.250, -1.340], 0.040)):
        m = chair(list(reversed(ys)), 0.110, k1=(about, 0.84) if about else (0.040, 0.80))
        g = Geo()
        for y, L, u0, u1, W, h, t in ((-0.475, 0.215, 0.98, 0.70, 0.185, 0.056, 0), (-0.605, 0.200, 0.98, 0.72, 0.160, 0.050, 0), (-0.520, 0.190, 2.10, 2.15, 0.160, 0.032, 1), (-0.645, 0.175, 2.10, 2.15, 0.135, 0.028, 0),
                                      (-0.560, 0.150, 3.05, 3.15, 0.120, 0.018, 1), (-0.780, 0.180, 0.98, 0.75, 0.130, 0.044, 0), (-0.900, 0.165, 0.98, 0.75, 0.104, 0.038, 0), (-0.815, 0.155, 2.15, 2.20, 0.108, 0.024, 1),
                                      (-1.035, 0.150, 0.98, 0.78, 0.080, 0.032, 0), (-1.150, 0.135, 0.98, 0.80, 0.056, 0.026, 0)):
            if ys[0] + (0.0 if about else 0.03) >= y > ys[-1]:
                tuile(g, (y, u0), (y - L, u1), W, h, t, 0.15 if u0 < 1.5 else -0.05, dos=0.026 if y > -0.75 else 0.020, epais=0.011 if y > -0.75 else 0.008)
        segs.append(m.add(g.both()))
    return segs


# ----------------------------------------------------------------------------- tête
def sym_(demi):
    d = [tuple(p) for p in demi]
    return d + [(-x, y, z) for x, y, z in reversed(d[1:-1])]


def os_(n, k=0.5):
    c = mix(mix(OS, OS_C, k), OS_C, 0.40 * pas(0.2, 0.9, n.z))
    return mix(c, OS_S, 0.60 * pas(-0.10, -0.85, n.z))


def tete():
    """Coin bas et long, penché vers le sol. Par section : dessus, arête du front, orbite, pommette, lèvre, dessous."""
    T = [(0.500, 0.572, (0.062, 0.564), (0.112, 0.520), (0.138, 0.455), (0.120, 0.398), (0.080, 0.372), 0.366),
         (0.560, 0.584, (0.070, 0.576), (0.134, 0.524), (0.160, 0.464), (0.146, 0.414), (0.104, 0.396), 0.390),
         (0.620, 0.574, (0.074, 0.569), (0.148, 0.520), (0.158, 0.464), (0.148, 0.426), (0.112, 0.414), 0.410),
         (0.650, 0.560, (0.072, 0.556), (0.144, 0.514), (0.144, 0.456), (0.140, 0.413), (0.106, 0.403), 0.398),
         (0.695, 0.534, (0.064, 0.531), (0.128, 0.492), (0.131, 0.436), (0.126, 0.393), (0.094, 0.384), 0.380),
         (0.750, 0.492, (0.050, 0.489), (0.090, 0.446), (0.109, 0.405), (0.103, 0.366), (0.076, 0.358), 0.354),
         (0.800, 0.455, (0.042, 0.453), (0.066, 0.416), (0.085, 0.381), (0.081, 0.343), (0.058, 0.335), 0.332),
         (0.842, 0.424, (0.032, 0.422), (0.047, 0.392), (0.061, 0.359), (0.057, 0.324), (0.040, 0.317), 0.315),
         (0.872, 0.386, (0.016, 0.384), (0.027, 0.366), (0.037, 0.345), (0.033, 0.316), (0.022, 0.311), 0.310)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i < 0:
            return os_(nn, 0.6)
        if k == 5 and i >= 2:
            return NOIR
        c = os_(nn, (0.75, 0.70, 0.62, 0.45, 0.25, 0.2)[k])
        if k <= 1 and i < 5 or k == 2 and i < 4:                                # sous le casque et autour de l'œil : ardoise verdâtre
            c = mix(c, mix(BLEU_S, VERT, 0.5), 0.82 if k <= 1 else 0.62)
        o = math.hypot(ce.y - OEIL[1], ce.z - OEIL[2])
        c = mix(c, CERNE, 0.75 * pas(0.060, 0.022, o))
        if k in (3, 4) and i < 3:
            c = mix(c, ROUILLE, 0.45)
        return c
    m = filets(fend(colore(cage(secs), n, col, 0.08), 0.110))
    d = Geo()
    for x, y, z in ((0.0335, 0.852, 0.383),):                                    # naseau : une fente
        d.add(griffe_noire((x - 0.002, y + 0.008, z + 0.004), (x + 0.007, y - 0.016, z - 0.006), 0.0085))
    for y, L in ((0.858, 0.020), (0.838, 0.034), (0.812, 0.018), (0.788, 0.027), (0.760, 0.017), (0.732, 0.022), (0.704, 0.015), (0.676, 0.017)):
        x = float(np.interp(y, [0.695, 0.750, 0.800, 0.842, 0.872], [0.121, 0.099, 0.077, 0.053, 0.030]))
        z = float(np.interp(y, [0.650, 0.695, 0.750, 0.800, 0.842, 0.872], [0.413, 0.393, 0.366, 0.343, 0.324, 0.316]))
        d.add(griffe((x, y, z + 0.006), (x + 0.001, y - 0.006, z - L), 0.0040 + 0.10 * L, col=srgb("#a3967c"), pointe=srgb("#d9ceb4"), haut=(0, 1, 0), plat=0.75))
    return m.add(d.both())


def griffe_noire(a, b, r):
    return griffe(a, b, r, col=NOIR, pointe=NOIR, courbe_=0.1, plat=0.6)


def bouche():
    T = [(0.555, 0.396, (0.108, 0.396), (0.074, 0.362), 0.354), (0.620, 0.406, (0.128, 0.419), (0.090, 0.357), 0.346), (0.695, 0.372, (0.112, 0.386), (0.078, 0.332), 0.322),
         (0.750, 0.346, (0.092, 0.359), (0.062, 0.311), 0.302), (0.800, 0.324, (0.071, 0.336), (0.047, 0.294), 0.287), (0.840, 0.308, (0.048, 0.318), (0.032, 0.284), 0.279), (0.862, 0.304, (0.026, 0.311), (0.016, 0.287), 0.283)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        return mix(CHAIR, NOIR, 0.45) if k == 0 and i >= 0 else mix(os_(nn, 0.35), ROUILLE, 0.25)
    m = filets(colore(cage(secs), n, col, 0.07))
    d = Geo()
    for y, L in ((0.848, 0.026), (0.822, 0.016), (0.798, 0.022), (0.772, 0.014), (0.744, 0.017), (0.716, 0.012)):
        x = float(np.interp(y, [0.695, 0.750, 0.800, 0.840, 0.862], [0.100, 0.081, 0.061, 0.038, 0.018]))
        z = float(np.interp(y, [0.695, 0.750, 0.800, 0.840, 0.862], [0.384, 0.357, 0.334, 0.316, 0.309]))
        d.add(griffe((x, y, z - 0.008), (x - 0.002, y - 0.004, z + L), 0.0065, col=srgb("#a3967c"), pointe=srgb("#d9ceb4"), haut=(0, 1, 0), plat=0.7))
    return m.add(d.both())


def yeux():
    """Petit œil de braise au fond d'une orbite noire, la paupière haute posée dessus : il guette."""
    dehors_ = [(0.0330, -0.0050), (0.0200, 0.0100), (0.0010, 0.0165), (-0.0190, 0.0160), (-0.0340, 0.0060), (-0.0240, -0.0115), (-0.0030, -0.0190), (0.0190, -0.0165)]
    dedans = [(0.0250, -0.0040), (0.0150, 0.0050), (0.0005, 0.0085), (-0.0150, 0.0090), (-0.0255, 0.0040), (-0.0180, -0.0080), (-0.0020, -0.0130), (0.0140, -0.0110)]
    return oeil_amande(0.0215, srgb("#a05a26"), srgb("#3a1a0f"), dehors_, dedans, CERNE, fente=True, reflet=0.12, pupille=0.62, galbe=6.0)


def casque():
    """Grande tuile de front : une étrave, deux arcades qui couvrent les yeux, des pointes couchées au-dessus de la nuque."""
    P = dict(A=(0, 0.800, 0.480), B=(0.040, 0.748, 0.512), C=(0.092, 0.722, 0.530), D=(0.150, 0.672, 0.548), E=(0.166, 0.606, 0.546), F=(0.198, 0.470, 0.560), G=(0.122, 0.512, 0.612),
             H=(0.092, 0.396, 0.712), I=(0, 0.468, 0.652), M=(0, 0.632, 0.618), N=(0.078, 0.622, 0.604))
    F = [("A B M", 0.95), ("B N M", 0.85), ("B C N", 0.60), ("C D N", 0.52), ("D E N", 0.36), ("E F G", 0.30), ("E G N", 0.42), ("N G H", 0.62), ("N H I", 0.90), ("N I M", 1.0)]

    def retrait(p):
        d = _unit(np.array((0 if p[0] < 1e-6 else -0.45 * p[0] / 0.17, -0.10, -1.0)))
        return p + d * (0.012 + 0.020 * pas(0.80, 0.62, p[1]) * pas(0.40, 0.52, p[1]))

    def ton(t, n, c):
        r = mix(mix(BLEU_S, BLEU, min(1.0, 2 * t)), BLEU_C, max(0.0, 2 * t - 1) * 0.9)
        return mix(r, ROUILLE, 0.55 * pas(0.60, 0.70, t) * 0 + 0.35 * pas(0.56, 0.48, c.y))
    return souligne(dalle(P, F, retrait, ton, mix(ROUILLE, FILET, 0.35), DUR), large=0.0042, eclat=0.55).both()


def plaque():
    """Une tuile isolée : plaque de joue du blindé, à poser où l'on veut sur les autres bêtes."""
    return tuile(Geo(), (0.590, 3.05), (0.425, 2.86), 0.130, 0.052, 1, 0.12, dos=0.030, epais=0.014, mat=DUR)


# ----------------------------------------------------------------------------- pattes
PANS = [(0.92, 0.30), (0.20, 1.0), (-0.78, 0.74), (-1.0, -0.10), (-0.50, -0.86), (0.58, -0.80)]        # l'arête forte court sur le dehors


def patte(H, K, C, gros, x1, x2):
    """Membre en longs pans : bras vers l'arrière et le dehors, avant-bras vers l'avant, poignet cerclé. x1, x2 : place du coude et du poignet, de côté."""
    H, K, C = (np.array(p, float) for p in (H, K, C))
    k_ = np.array((x1, K[1], K[2])); c_ = np.array((x2, C[1], C[2]))
    h_ = H + np.array((-0.030, 0.012, 0.030))
    sur = lambda a, b, t: tuple(a + (b - a) * t)

    def ch(i, j, n, c):                                                          # bras : os clair devant l'arête, ombre derrière
        r = mix(OS, OS_C, 0.75) if j in (0, 5) else mix(OS, VERT, 0.30) if j == 1 else mix(OS_S, VERT, 0.45)
        r = mix(r, VERT, 0.55 * pas(0.36, 0.44, c.z + 0.02 * _alea(c, 6)))
        return mix(r, OS_S, 0.45 * pas(-0.2, -0.9, n.z))
    haut = filets(fend(colore(fut([sur(h_, k_, -0.05), sur(h_, k_, 0.28), sur(h_, k_, 0.62), sur(h_, k_, 0.92), sur(h_, k_, 1.06)], PANS,
                                  [(0.084 * gros, 0.068 * gros), (0.112 * gros, 0.092 * gros), (0.106 * gros, 0.090 * gros), (0.082 * gros, 0.074 * gros), (0.050 * gros, 0.046 * gros)], (0, 1, 0.5)), 6, ch, 0.10), 0.180))

    def cb(i, j, n, c):                                                          # avant-bras : ardoise verte, plaques de rouille
        r = mix(VERT, BLEU, 0.35) if j in (0, 1) else mix(OS, VERT, 0.35) if j == 5 else mix(BLEU_S, VERT, 0.4)
        return mix(r, ROUILLE, 0.65 * pas(0.05, 0.45, _alea(Vector((round(c.y, 2), i, j)), 12))) if i in (1, 2) else mix(r, ROUILLE, 0.35)
    bas_ = filets(fend(colore(fut([sur(k_, c_, -0.10), sur(k_, c_, 0.10), sur(k_, c_, 0.42), sur(k_, c_, 0.80), sur(k_, c_, 1.02)], PANS,
                                  [(0.048 * gros, 0.046 * gros), (0.086 * gros, 0.078 * gros), (0.086 * gros, 0.077 * gros), (0.074 * gros, 0.068 * gros), (0.056 * gros, 0.054 * gros)], (0, 1, 0.6)), 6, cb, 0.10), 0.180))
    return haut, bas_, main(c_, gros * 1.12)


def main(c, gros):
    """Large patte à quatre doigts écartés, griffes brunes à pointe sombre."""
    v = Volume(sym=False)
    x, y, z = c
    v.ell((x, y + 0.012, 0.050), (0.054 * gros, 0.056 * gros, 0.046), k=0)
    g = Geo()
    for a, L in ((-34, 0.88), (-6, 1.0), (22, 1.0), (54, 0.84)):
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)); L *= gros
        P = [np.array((x, y + 0.010, 0)) + d * s * L + np.array((0, 0, h)) for s, h in ((0.020, 0.058), (0.062, 0.052), (0.098, 0.030))]
        v.chain([(tuple(p), r * gros) for p, r in zip(P, (0.026, 0.0215, 0.0170))], k=0.005)
        g.add(griffe_pans(P[-1] - d * 0.008 + (0, 0, 0.004), P[-1] + d * 0.062 * L + (0, 0, -0.028), 0.0235 * gros))
    for k, c_ in g.fc.items():
        g.fc[k] = mix(c_, ROUILLE_C, 0.42)
    v.plane((0, 0, 0.003), (0, 0, -1), k=0.002)
    return (fini(v, 210, 0.0060, lambda p, n: mix(os_(n, 0.45), ROUILLE, 0.30 * pas(0.03, 0.07, p.z)), doux=0.2, regul=0.2, nuance=0.13)).add(souligne(g, seuil=50))


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=17, roll=-6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE),
                                                                    ("Anchor_milieu_L", (0.268, 0.030, 0.455)), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS, [("Carapace", carapace(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if any(veut(k) for k in ("tete", "cornes", "plaque")) else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.120, 0.560, 0.530))])
    if veut("cornes"):
        a.cornes("cornes", casque(), t, FRONT, TETE)
    if veut("plaque"):
        a.cornes("plaque", plaque(), t, JOUE, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, H, K, C, gros, x1, x2 in (("avant", EPAULE, COUDE, POIGNET, 1.0, 0.368, 0.372), ("arriere", HANCHE, GENOU, CHEVILLE, 1.06, 0.374, 0.376)):
        if veut(typ):
            h, b, p = patte(H, K, C, gros, x1, x2)
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper"), ("Foot", p, C, "Lower")], [("FootTip", (H[0], C[1] + 0.045, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
