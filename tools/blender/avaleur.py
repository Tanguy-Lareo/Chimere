"""Avaleur : poisson à fanons et à collerettes, d'après l'artwork 15 (rangée du haut, 5e). Repère commun : x gauche, y avant, z haut.

Un museau en coin, ouvert sur les côtés même quand il est clos : derrière la lèvre, un rideau de fanons serrés. Derrière la tête, deux
éventails de lames (dessus : pièce « cornes », sous la gorge : pièce « plaque »), plaqués à la nage vive, qui battent lentement au repos et
se dressent à la menace. Le vide « Gouffre » de la mâchoire dit au jeu de l'ouvrir bien plus grand que les autres. Il flotte : z = 0 est arbitraire.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from blinde import sym_
from coureur import colore, dalle, fend, souligne

A = "avaleur"

DOS_C, FLANC, VENTRE = srgb("#6b8c99"), srgb("#456472"), srgb("#2d4551")
CREME, CREME_C, CREME_S = srgb("#b2b1a1"), srgb("#cfcbb8"), srgb("#8d8f7f")
SARC, SARC_S = srgb("#8a9f97"), srgb("#5f7a78")
GUEULE, FANON, FANON_C = srgb("#17191a"), srgb("#4d4d45"), srgb("#8f8b78")

Z = lambda y: 0.105 * max(0.0, (-0.15 - y) / 0.80) ** 1.6
COU, TETE, QUEUE, CORPS, DOS = (0, 0.340, 0.660), (0, 0.500, 0.665), (0, -0.440, 0.685 + Z(-0.44)), (0, 0, 0.660), (0, 0.030, 0.885)
Q2, Q3 = (0, -0.560, 0.708 + Z(-0.56)), (0, -0.670, 0.735 + Z(-0.67))
EPAULE, COUDE = (0.165, 0.150, 0.480), (0.330, 0.020, 0.375)
HANCHE, GENOU = (0.120, -0.270, 0.530), (0.215, -0.370, 0.465)
MACHOIRE = (0, 0.640, 0.530)
OEIL = (0.176, 0.655, 0.800)
HOUPPE, GORGE = (0.075, 0.520, 0.890), (0.075, 0.520, 0.425)


def _c(*pts):
    x, y = zip(*pts)
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


def leve(y):
    """L'arrière se relève, comme si la bête plongeait déjà."""
    return Z(y)


haut_ = _c((-1.02, 0.868), (-0.90, 0.856), (-0.75, 0.848), (-0.55, 0.850), (-0.35, 0.868), (-0.10, 0.892), (0.15, 0.906), (0.40, 0.900), (0.60, 0.880), (0.8, 0.85))
bas_ = _c((-1.02, 0.840), (-0.90, 0.790), (-0.75, 0.718), (-0.55, 0.610), (-0.35, 0.492), (-0.10, 0.402), (0.15, 0.380), (0.40, 0.410), (0.60, 0.450), (0.8, 0.48))
large = _c((-1.02, 0.014), (-0.90, 0.036), (-0.75, 0.066), (-0.55, 0.112), (-0.35, 0.168), (-0.10, 0.222), (0.15, 0.238), (0.40, 0.214), (0.60, 0.190), (0.8, 0.17))
milieu_ = _c((-1.02, 0.855), (-0.90, 0.822), (-0.75, 0.780), (-0.55, 0.722), (-0.35, 0.672), (-0.10, 0.650), (0.15, 0.645), (0.40, 0.650), (0.60, 0.655), (0.8, 0.66))


haut, bas, milieu = (lambda q, f=f: f(q) + leve(q) for f in (haut_, bas_, milieu_))


def releve(axe):
    d = leve(axe[0][0][1])
    return [((p[0], p[1], p[2] + d), *q) for p, *q in axe]


def robe(j, ce, n):
    """Trois tons par bandes, comme sur l'artwork : dos clair, flanc ardoise, ventre d'encre."""
    m = milieu(ce.y); t = (ce.z - m) / ((haut(ce.y) - m) if ce.z > m else (m - bas(ce.y)))
    c = mix(FLANC, DOS_C, 0.15 + 0.80 * pas(0.10, 0.75, t)) if t > 0 else mix(FLANC, VENTRE, pas(-0.05, -0.80, t))
    return mix(c, DOS_C if t > -0.3 else FLANC, 0.22 * _alea(ce, 8) + 0.12)


def tronc(y0, y1, rangs, a=None, b=None, bouts=(0.90, 0.92)):
    """Fuseau à grands losanges : dix pans, décalés d'un demi-pan d'une couronne à l'autre. a, b : au-delà, le bout se resserre et se cache dans la pièce voisine."""
    ys = np.linspace(y0, y1, rangs + 1); N, secs = 10, []
    for i, y in enumerate(ys):
        e = 1.0
        if a is not None and y < a: e = 1 - (1 - bouts[0]) * (a - y) / (a - y0)
        if b is not None and y > b: e = 1 - (1 - bouts[1]) * (y - b) / (y1 - b)
        h, l, w, m = haut(y), bas(y), large(y), milieu(y); s = []
        for k in range(N):
            t = math.tau * (k + 0.5 * (i % 2)) / N; q = lambda v: math.copysign(abs(v) ** 0.86, v)
            z = q(math.cos(t)); s.append((q(math.sin(t)) * w * e * 1.03, y, m + z * e * ((h - m) if z > 0 else (m - l))))
        secs.append(s)
    return filets(fend(colore(cage(secs), N, lambda i, j, n, ce: robe(j, ce, n), 0.09), 0.130))


def corps():
    return tronc(-0.520, 0.400, 8, -0.440, 0.340)


def cou():
    return tronc(0.240, 0.590, 4, 0.340, 0.500)


# ----------------------------------------------------------------------------- nageoires en feuille
def feuille(axe, vers, tige=0.0, graine=1):
    """Nageoire en feuille : une nervure en relief, deux pans de chaque côté, un bord mince et clair.

    axe : [(point de la nervure, largeur devant, largeur derrière, épaisseur)] ; vers : normale du plan ; tige : part d'envergure couleur de peau."""
    P = [np.array(a[0], float) for a in axe]
    s = np.r_[0, np.cumsum([np.linalg.norm(b - a) for a, b in zip(P, P[1:])])]; s /= s[-1]
    secs = []
    for i, (p, la, lb, e) in enumerate(axe):
        d = _unit(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]); v = np.array(vers, float); v = _unit(v - d * (v @ d)); c = np.cross(v, d)
        q = lambda w, h: tuple(P[i] + c * w + v * h * e)
        secs.append([q(0, 1.0), q(0.52 * la, 0.60), q(la, 0), q(0.52 * la, -0.60), q(0, -1.0), q(-0.50 * lb, -0.60), q(-lb, 0), q(-0.50 * lb, 0.60)])

    def col(i, j, n, ce):
        t = s[min(max(i, 0), len(s) - 1)] if i != -2 else 1.0
        k = j if j < 4 else 7 - j                                   # 0, 3 : contre la nervure ; 1, 2 : le bord
        c = mix(SARC, CREME_C, 0.25 + 0.55 * t) if j in (0, 3, 4, 7) else mix(CREME_C, srgb("#ece7d6"), 0.2 + 0.6 * t)
        c = mix(c, SARC_S, 0.35 * (0.5 + 0.5 * _alea(Vector((i, j, graine)), 7)) * (1 - 0.6 * t))
        lim = tige + (0.24 if j in (0, 3, 4, 7) else -0.24)          # la peau descend en langue le long de la nervure
        return mix(c, mix(FLANC, DOS_C, 0.35), pas(lim + 0.36, lim - 0.10, t)) if tige > 0 else mix(c, SARC_S, 0.5 * pas(0.25, 0.0, t)) if tige == 0 else c
    return filets(colore(cage(secs), 8, col, 0.10))


def coupe(axe, a, b):
    """Tronçon d'une feuille, entre deux places d'envergure."""
    P = np.array([x[0] for x in axe], float); W = np.array([x[1:] for x in axe], float)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; s /= s[-1]
    q = sorted({a, b, *[float(x) for x in s if a < x < b]})
    f = lambda C, t: [float(np.interp(t, s, C[:, i])) for i in range(C.shape[1])]
    return [(tuple(f(P, t)), *f(W, t)) for t in q]


PECTO = [((0.125, 0.180, 0.505), 0.075, 0.075, 0.036), ((0.215, 0.112, 0.446), 0.062, 0.064, 0.030), ((0.330, 0.020, 0.375), 0.085, 0.100, 0.024), ((0.450, -0.090, 0.298), 0.098, 0.128, 0.019),
         ((0.560, -0.215, 0.224), 0.080, 0.106, 0.014), ((0.645, -0.345, 0.160), 0.040, 0.052, 0.009), ((0.700, -0.455, 0.112), 0.003, 0.003, 0.003)]
PELV = [((0.085, -0.225, 0.560), 0.052, 0.052, 0.028), ((0.150, -0.300, 0.510), 0.040, 0.042, 0.022), ((0.215, -0.370, 0.465), 0.054, 0.062, 0.017), ((0.290, -0.465, 0.415), 0.060, 0.070, 0.013),
        ((0.355, -0.570, 0.370), 0.032, 0.040, 0.008), ((0.395, -0.660, 0.340), 0.003, 0.003, 0.003)]


def rame(axe, vers, tige, k):
    fin = lambda s, m: s[:-1] + [(s[-1][0], s[-1][1] * m, s[-1][2] * m, s[-1][3] * m)]
    debut = lambda s, m: [(s[0][0], s[0][1] * m, s[0][2] * m, s[0][3] * m)] + s[1:]
    h, b = fin(coupe(axe, 0, k + 0.10), 0.80), debut(coupe(axe, k - 0.03, 1.0), 0.94)
    # la couleur suit l'envergure entière : on repeint chaque tronçon à sa place
    return feuille(h, vers, 0.98), feuille(b, vers, tige, 4)


def dos():
    return feuille([((0, 0.180, 0.860), 0.030, 0.050, 0.034), ((0, 0.090, 0.960), 0.052, 0.090, 0.026), ((0, -0.005, 1.055), 0.052, 0.110, 0.019), ((0, -0.105, 1.140), 0.042, 0.092, 0.013),
                    ((0, -0.200, 1.200), 0.020, 0.040, 0.008), ((0, -0.262, 1.226), 0.002, 0.003, 0.003)], (1, 0, 0))


def queue():
    s1 = tronc(-0.610, -0.370, 3, -0.560, -0.440)
    s1.add(feuille(releve([((0, -0.420, 0.840), 0.018, 0.028, 0.018), ((0, -0.485, 0.892), 0.030, 0.055, 0.012), ((0, -0.565, 0.930), 0.020, 0.042, 0.008), ((0, -0.650, 0.950), 0.002, 0.003, 0.003)]), (1, 0, 0)))
    s2 = tronc(-0.720, -0.510, 3, -0.670, -0.560)
    s3 = tronc(-1.015, -0.620, 5, None, -0.670)
    s3.add(feuille(releve([((0, -0.850, 0.815), 0.034, 0.030, 0.028), ((0, -0.920, 0.920), 0.078, 0.095, 0.021), ((0, -1.015, 1.045), 0.092, 0.140, 0.016), ((0, -1.130, 1.160), 0.078, 0.128, 0.012),
                           ((0, -1.260, 1.250), 0.042, 0.070, 0.008), ((0, -1.385, 1.315), 0.002, 0.003, 0.003)]), (1, 0, 0), graine=2))
    s3.add(feuille(releve([((0, -0.860, 0.825), 0.030, 0.034, 0.025), ((0, -0.965, 0.780), 0.088, 0.074, 0.018), ((0, -1.080, 0.722), 0.106, 0.074, 0.014), ((0, -1.200, 0.655), 0.066, 0.046, 0.010), ((0, -1.320, 0.585), 0.002, 0.003, 0.003)]),
                   (1, 0, 0), graine=3))
    return s1, s2, s3


# ----------------------------------------------------------------------------- tête
#   y, dessus, arête du dessus, flanc, lèvre dehors, lèvre dedans, palais, milieu du dessous
CRANE = [(0.270, 0.850, (0.080, 0.835), (0.140, 0.740), (0.150, 0.640), (0.120, 0.540), (0.060, 0.480), 0.470),
         (0.360, 0.880, (0.090, 0.862), (0.168, 0.760), (0.182, 0.640), (0.140, 0.510), (0.070, 0.450), 0.440),
         (0.480, 0.908, (0.092, 0.890), (0.186, 0.780), (0.206, 0.640), (0.160, 0.500), (0.080, 0.438), 0.428),
         (0.590, 0.916, (0.086, 0.898), (0.186, 0.790), (0.216, 0.660), (0.186, 0.530), (0.090, 0.452), 0.442),
         (0.655, 0.900, (0.080, 0.882), (0.170, 0.800), (0.186, 0.732), (0.176, 0.560), (0.090, 0.480), 0.470),
         (0.685, 0.888, (0.077, 0.870), (0.166, 0.790), (0.188, 0.740), (0.168, 0.734), (0.080, 0.755), 0.760),
         (0.800, 0.826, (0.062, 0.810), (0.136, 0.752), (0.155, 0.704), (0.140, 0.698), (0.066, 0.720), 0.726),
         (0.920, 0.746, (0.046, 0.732), (0.101, 0.692), (0.116, 0.652), (0.104, 0.646), (0.048, 0.664), 0.670),
         (1.040, 0.662, (0.030, 0.652), (0.064, 0.624), (0.076, 0.592), (0.064, 0.588), (0.030, 0.604), 0.608),
         (1.130, 0.596, (0.014, 0.589), (0.031, 0.570), (0.036, 0.554), (0.028, 0.551), (0.013, 0.558), 0.560),
         (1.185, 0.552, (0.004, 0.549), (0.008, 0.543), (0.009, 0.538), (0.006, 0.535), (0.003, 0.536), 0.536)]


def _ring(T):
    return [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]


def tete():
    secs = _ring(CRANE); n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i >= 4 and k >= 4 or i == 4 and k == 3 and ce.z < 0.66:
            return GUEULE
        if i < 0:
            return GUEULE if i == -1 else CREME
        masque = i >= 6 or i == 5 and k <= 3 or i == 4 and k == 0 or i >= 4 and k == 3                    # le museau crème finit en pointe sur le front
        if masque:
            c = mix(CREME, CREME_C, 0.55 * pas(0.2, 0.9, nn.z) + 0.25 * pas(0.9, 1.15, ce.y)) if k <= 1 else mix(CREME, SARC, 0.45) if k == 2 else CREME_C
            return mix(c, SARC_S, 0.22 * pas(0.95, 0.70, ce.y))
        c = mix(DOS_C, FLANC, 0.25) if k == 0 else mix(DOS_C, FLANC, 0.55) if k == 1 else mix(FLANC, DOS_C, 0.18) if k == 2 else mix(VENTRE, FLANC, 0.45)
        return mix(c, DOS_C, 0.35 * pas(0.35, 1.0, nn.z))
    m = filets(fend(colore(cage(secs), n, col, 0.09), 0.150))
    # bajoue bleue : le muscle qui ferme la gueule, en pan saillant derrière la commissure
    P = dict(A=(0.203, 0.712, 0.745), B=(0.208, 0.600, 0.775), C=(0.206, 0.440, 0.650), D=(0.196, 0.545, 0.530), E=(0.206, 0.680, 0.560), M=(0.232, 0.610, 0.665))
    j = dalle(P, [("A B M", 0.9), ("B C M", 0.6), ("C D M", 0.35), ("D E M", 0.30), ("E A M", 0.55)], lambda p: p - np.array((0.045, 0, 0)), lambda t, nn, ce: mix(VENTRE, DOS_C, 0.25 + 0.50 * t), mix(VENTRE, FLANC, 0.5), DUR)
    d = souligne(j, large=0.0030, eclat=0.30)
    return m.add(d.both()).add(fanons())


def _bord(k):
    """Lèvre du haut : k = 3 dehors, 4 dedans."""
    ys = [s[0] for s in CRANE[5:]]
    return lambda y: (float(np.interp(y, ys, [s[k + 1 - 1][0] for s in CRANE[5:]])), float(np.interp(y, ys, [s[k + 1 - 1][1] for s in CRANE[5:]])))


def sol(y):
    """Fond de la mâchoire close, sous les fanons."""
    return float(np.interp(y, [0.60, 0.80, 1.00, 1.18], [0.530, 0.526, 0.528, 0.534]))


def fanons():
    """Le rideau : lames sombres serrées, pendues sous la lèvre, usées et inégales, claires sur la tranche."""
    g, lev = Geo(), _bord(5)
    N = 19
    for i in range(N):
        y = 0.700 + (1.135 - 0.700) * (i / (N - 1)) ** 0.94
        x, z = lev(y); h = z - sol(y) - 0.004
        x -= 0.006; e = 0.0072 * (1 - 0.35 * i / N); r = min(0.034, 0.30 * x + 0.006); a = _alea(Vector((i, 1, 2)), 4)
        bas_ = z - h * (0.97 + 0.03 * a)
        v = [(x, y - e, z + 0.012), (x, y + e, z + 0.012), (x - r, y, z + 0.016), (x - 0.006, y - e * 0.75, z - h * 0.55), (x - 0.006, y + e * 0.75, z - h * 0.55), (x - r * 0.95, y, z - h * 0.5),
             (x - 0.012 - 0.004 * a, y - 0.002, bas_), (x - 0.012 - 0.004 * a, y + 0.002, bas_)]
        c = mix(FANON, FANON_C, 0.40 + 0.35 * a)
        q = [g.vert(p, c) for p in v]
        for t, cl in (((0, 1, 4), c), ((0, 4, 3), c), ((3, 4, 7), mix(c, FANON_C, 0.35)), ((3, 7, 6), mix(c, FANON_C, 0.35)), ((1, 2, 4), mix(c, GUEULE, 0.6)), ((2, 5, 4), mix(c, GUEULE, 0.7)), ((4, 5, 7), mix(c, GUEULE, 0.6)),
                      ((2, 0, 3), mix(c, GUEULE, 0.6)), ((2, 3, 5), mix(c, GUEULE, 0.7)), ((5, 3, 6), mix(c, GUEULE, 0.6))):
            g.fc[len(g.f)] = tuple(cl); g.face(tuple(q[k] for k in t), DUR)
    return g.both()


def bouche():
    """Mâchoire en pelle : une lèvre crème, un fond noir ; l'arrière remonte en pointe sur la bajoue."""
    T = [(0.560, 0.470, (0.080, 0.480), (0.150, 0.520), (0.120, 0.446), 0.424), (0.640, 0.510, (0.100, 0.512), (0.214, 0.574), (0.168, 0.450), 0.418), (0.700, 0.500, (0.120, 0.505), (0.204, 0.548), (0.156, 0.452), 0.424),
         (0.800, 0.492, (0.110, 0.500), (0.164, 0.534), (0.122, 0.462), 0.440), (0.920, 0.494, (0.082, 0.500), (0.122, 0.530), (0.088, 0.474), 0.460), (1.040, 0.502, (0.050, 0.506), (0.078, 0.530), (0.052, 0.488), 0.480),
         (1.130, 0.514, (0.020, 0.517), (0.038, 0.533), (0.022, 0.507), 0.502), (1.190, 0.529, (0.004, 0.530), (0.009, 0.534), (0.005, 0.524), 0.522)]
    secs = _ring(T); n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if k <= 1 and nn.z > -0.2:
            return GUEULE if k == 0 else mix(GUEULE, CREME_S, 0.35)
        if i == 0:
            return mix(FLANC, VENTRE, 0.5)
        return mix(CREME, CREME_C, 0.6) if k == 2 else mix(CREME_S, SARC_S, 0.45 * pas(0.95, 0.70, ce.y))
    m = filets(colore(cage(secs), n, col, 0.08))
    return m.add(teinter(masse((0, 0.790, 0.570), (0.098, 0.190, 0.095)), mix(GUEULE, srgb("#4a2a2c"), 0.35)))     # la langue, une outre sombre qui bouche la vue


def yeux():
    """Petit œil d'eau profonde, enfoncé au-dessus de la commissure : un disque pâle percé d'un point."""
    dehors_ = [(0.0260, -0.0040), (0.0170, 0.0090), (0.0010, 0.0140), (-0.0160, 0.0125), (-0.0290, 0.0040), (-0.0190, -0.0085), (-0.0020, -0.0130), (0.0150, -0.0125)]
    dedans = [(0.0185, -0.0030), (0.0120, 0.0045), (0.0005, 0.0075), (-0.0110, 0.0066), (-0.0205, 0.0024), (-0.0135, -0.0052), (-0.0015, -0.0080), (0.0105, -0.0076)]
    return oeil_amande(0.0190, srgb("#9c8a4c"), srgb("#3f3318"), dehors_, dedans, srgb("#1b2a31"), reflet=0.12, pupille=0.58, galbe=6.0)


# ----------------------------------------------------------------------------- collerettes
def lame(o, r, L, large_, recul, bas_=False, graine=1):
    """Une lame de l'éventail : étroite à la racine, large aux deux tiers, coupée de biais au bout, pliée le long de trois nervures.

    o : racine ; r : sens du rayon ; recul : angle vers la queue. Rend la lame, sa pointe au repos et sa pointe dressée."""
    o, r = np.array(o, float), _unit(np.array(r, float))
    sens = lambda a: r * math.cos(math.radians(a)) + np.array((0, -math.sin(math.radians(a)), 0))
    trav = _unit(np.cross((0, 1, 0), r))                                                                # largeur, en travers du corps
    trav = trav if trav[0] * r[2] >= 0 else -trav
    rangs = [(0.0, 0.16, 0.20), (0.16, 0.40, 0.44), (0.40, 0.78, 0.80), (0.66, 1.0, 1.0), (0.88, 0.84, 0.92), (1.0, 0.34, 0.60)]
    p, P, F = o.copy(), {}, []
    prec = 0.0
    for i, (t, g_, d_) in enumerate(rangs):
        a = recul - 12 + 46 * t                                                                          # elle s'arque vers l'arrière
        p = p + sens(a) * (t - prec) * L; prec = t
        av = np.cross(sens(a), trav); av = av if av[1] > 0 else -av
        W = large_ * 0.5
        biais = sens(a) * L * (0.06 if i == 5 else 0.0)
        for nom, u, h in (("a", g_, 0.0), ("b", 0.48 * g_, 0.018), ("c", 0.0, -0.006), ("d", -0.48 * d_, 0.018), ("e", -d_, 0.0)):
            P["%s%d" % (nom, i)] = p + trav * W * u + av * h * min(1, 3 * W * max(g_, d_) / 0.06) * 0.8 - biais * (u < 0) + biais * (nom == "b")
        if i:
            for x, y, ton in (("a", "b", 0.92), ("b", "c", 0.26), ("c", "d", 0.05), ("d", "e", 0.80)):
                F.append(("%s%d %s%d %s%d %s%d" % (x, i - 1, y, i - 1, y, i, x, i), ton))
    der = np.array((0, -0.009, 0.0))

    def col(t, n, ce):
        f = pas(0.0, 0.45, np.linalg.norm(np.array(ce) - o) / L)
        c = mix(mix(SARC_S, SARC, f), mix(CREME, CREME_C, 0.6 * f), t)
        return mix(c, SARC_S, 0.20 * (0.5 + 0.5 * _alea(ce, graine)) + 0.35 * (1 - f))
    g = souligne(dalle({k: tuple(v) for k, v in P.items()}, F, lambda q: q + der, col, mix(CREME, SARC_S, 0.35), DUR), large=0.0036, eclat=0.55, seuil=17)
    b = p
    k = _unit(b - o) * L
    droit = _unit(r * 0.97 + np.array((0, 0.26, 0))) * L
    return g, tuple(o), tuple(o + k), tuple(o + droit)


def eventail(bas_=False):
    """Un côté d'un éventail : trois lames, du milieu vers le flanc."""
    cz, R, S = (0.655, 0.235, -1) if bas_ else (0.665, 0.232, 1)
    J = ((11, 0.48, 0.165, 14), (34, 0.57, 0.200, 18), (60, 0.44, 0.165, 28)) if bas_ else ((10, 0.55, 0.165, 6), (32, 0.64, 0.210, 14), (57, 0.45, 0.165, 28))
    l = []
    for k, (a, L, w, rec) in enumerate(J):
        s, c = math.sin(math.radians(a)), math.cos(math.radians(a))
        l.append(lame((s * 0.185, 0.560 - 0.030 * k, cz + S * c * R), (s, 0, S * c), L, w, rec, bas_, 3 + k))
    return l


def bourrelet(bas_):
    """L'ouïe charnue d'où partent les lames : elle les tient ensemble une fois plantées ailleurs."""
    axe = [np.array(o) for _, o, _, _ in eventail(bas_)]
    axe = [axe[0] - (axe[1] - axe[0]) * 0.42] + axe + [axe[2] + (axe[2] - axe[1]) * 0.45]
    P = [axe[0], axe[1], (axe[1] + axe[2]) / 2, axe[2], (axe[2] + axe[3]) / 2, axe[3], axe[4]]
    r = [0.010, 0.030, 0.026, 0.034, 0.026, 0.030, 0.008]
    secs = []
    for i, p in enumerate(P):
        d = _unit(P[min(i + 1, 6)] - P[max(i - 1, 0)]); u = np.cross(d, (0, 1, 0)); u = _unit(u)
        secs.append([tuple(p + np.array((0, 1, 0)) * math.cos(t) * r[i] * 1.5 + u * math.sin(t) * r[i]) for t in [math.tau * j / 6 for j in range(6)]])
    return filets(colore(cage(secs), 6, lambda i, j, n, ce: mix(mix(FLANC, DOS_C, 0.45 * pas(-0.2, 0.8, abs(n.y))), VENTRE, 0.5 * bas_), 0.10))


# ----------------------------------------------------------------------------- pièces
def en_place(a, typ, noeuds, vides, t, p, tete_):
    """Pièce à plusieurs nœuds ramenée au point où le jeu la posera, poussée vers le haut."""
    at, n = siege(t, p)
    if abs(p[0]) < 1e-6:                                                                                # au milieu : le jeu remet la pièce dans l'axe
        at, n = Vector((0, at.y, at.z)), Vector((0, n.y, n.z)).normalized()
    q = Vector((0, 0, 1)).rotation_difference(n).to_matrix(); r = q.transposed()
    ici = lambda v: tuple(r @ (Vector(v) - at))
    a.piece(typ, (0, 0, 0), [(nom, g.mapped(lambda v: r @ (v - at)), ici(o), parent) for nom, g, o, parent in noeuds], [(nom, ici(v), parent) for nom, v, parent in vides])
    a.origine[typ], a.rotation[typ] = at, q
    s = at - Vector(tete_)
    print("[siege] %s_%s : siege=(%.4f, %.4f, %.4f)" % (a.nom, typ, s.x, s.z, s.y))


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=30, roll=6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS, [("Dos", dos(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if any(veut(k) for k in ("tete", "cornes", "plaque")) else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.150, 0.560, 0.840))])
    for typ, p, b in (("cornes", HOUPPE, False), ("plaque", GORGE, True)):
        if veut(typ):
            n, vides = [("Corne", bourrelet(b), p, None)], []
            for k, (g, o, f, v) in enumerate(eventail(b), 1):
                n.append(("Volet%d" % k, g, o, None)); vides += [("Ferme%d" % k, f, "Volet%d" % k), ("Ouvert%d" % k, v, "Volet%d" % k), ("Couche%d" % k, f, "Volet%d" % k)]
            en_place(a, typ, n, vides, t, p, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)], [("Gouffre", (0, 0.900, 0.500), "Jaw")])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, axe, vers, H, K, k in (("avant", PECTO, (0.72, 0.15, 0.55), EPAULE, COUDE, 0.36), ("arriere", PELV, (0.66, 0.10, 0.60), HANCHE, GENOU, 0.40)):
        if veut(typ):
            h, b = rame(axe, vers, 0.17, k)
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
