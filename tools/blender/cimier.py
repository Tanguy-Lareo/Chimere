"""Cimier : herbivore à long cou et à crête, d'après l'artwork 15 (rangée du haut, 1er). Repère commun : x gauche, y avant, z haut, sol z = 0.

Hautes pattes, mais charnues : l'épaule et la cuisse sont deux masses, tout s'affine sous le genou. Dos vert en dents de scie, ventre d'os,
bec entrouvert même au repos. Crête couchée : pièce « cornes » ; lame dressée sur le front : pièce « plaque » ; lames d'échine : pièce « dos ».
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from avaleur import en_place
from blinde import sym_
from coureur import colore, dalle, fend, fut, souligne

A = "cimier"

VERT, VERT_C, VERT_S = srgb("#566b52"), srgb("#7a9071"), srgb("#38473a")
CREME, CREME_C, CREME_S = srgb("#b5a27b"), srgb("#d6c7a0"), srgb("#87734f")
BRUN, BRUN_S = srgb("#6f5341"), srgb("#46342a")
ROUILLE, ROUILLE_C, ROUILLE_S = srgb("#9a6754"), srgb("#bb8a72"), srgb("#63403a")
SABOT, NOIR, GUEULE = srgb("#3a3832"), srgb("#12100f"), srgb("#4a231d")

COU, TETE, QUEUE, CORPS, DOS = (0, 0.355, 1.010), (0, 0.602, 1.440), (0, -0.400, 0.975), (0, 0, 0.930), (0, 0.020, 1.080)
EPAULE, COUDE, POIGNET = (0.125, 0.250, 0.960), (0.125, 0.140, 0.610), (0.125, 0.235, 0.118)
HANCHE, GENOU, CHEVILLE = (0.125, -0.300, 0.950), (0.125, -0.205, 0.690), (0.125, -0.520, 0.122)
Q2, Q3 = (0, -0.545, 0.880), (0, -0.650, 0.745)
MACHOIRE = (0, 0.665, 1.440)
OEIL = (0.0655, 0.722, 1.508)
NUQUE, FRONT = (0, 0.600, 1.545), (0, 0.858, 1.542)


# ----------------------------------------------------------------------------- tronc
#   y, échine, bord du dos, dent du vert, flanc, ventre, dessous
TRONC = [(-0.470, 1.000, (0.040, 0.990), (0.080, 0.925), (0.082, 0.880), (0.045, 0.835), 0.830), (-0.400, 1.055, (0.058, 1.040), (0.112, 0.930), (0.116, 0.885), (0.062, 0.830), 0.820),
         (-0.300, 1.125, (0.072, 1.100), (0.150, 1.000), (0.160, 0.905), (0.085, 0.815), 0.800), (-0.200, 1.158, (0.078, 1.128), (0.168, 0.940), (0.174, 0.880), (0.095, 0.795), 0.778),
         (-0.100, 1.120, (0.080, 1.092), (0.170, 0.985), (0.178, 0.860), (0.104, 0.768), 0.748), (0.010, 1.082, (0.082, 1.056), (0.174, 0.885), (0.180, 0.840), (0.108, 0.742), 0.722),
         (0.120, 1.112, (0.080, 1.084), (0.170, 0.975), (0.178, 0.850), (0.106, 0.726), 0.706), (0.225, 1.168, (0.072, 1.134), (0.158, 1.005), (0.168, 0.855), (0.100, 0.728), 0.710),
         (0.320, 1.160, (0.066, 1.130), (0.136, 0.955), (0.146, 0.890), (0.088, 0.768), 0.748), (0.395, 1.125, (0.052, 1.100), (0.108, 0.985), (0.116, 0.920), (0.066, 0.820), 0.805)]


def _ring(T):
    return [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]


def corps():
    secs = _ring(TRONC); n = len(secs[0])

    def col(i, j, nn, ce):
        k = (j if j < n // 2 else n - 1 - j) if i >= 0 else 2
        a = 0.5 + 0.5 * _alea(ce, 6)
        if k <= 1:
            return mix(mix(VERT, VERT_C, 0.75 if k == 0 else 0.15 + 0.35 * a), VERT_S, 0.25 * pas(0.3, -0.4, nn.z))
        return mix(CREME, CREME_C, 0.25 + 0.45 * a) if k == 2 else mix(CREME, CREME_S, 0.35 + 0.4 * pas(-0.3, -0.95, nn.z))
    return filets(fend(colore(cage(secs), n, col, 0.08), 0.095))


OCTO = [(1.0, 0.0), (0.74, 0.62), (0.05, 1.0), (-0.70, 0.74), (-1.0, 0.0), (-0.70, -0.74), (0.05, -1.0), (0.74, -0.62)]      # échine, bord, flanc, gorge


def cou():
    """Long cou en S, large au poitrail ; bande verte derrière, os devant ; deux lames pendent de la nuque."""
    axe = [(0, 0.235, 0.950), (0, 0.330, 0.985), (0, 0.425, 1.070), (0, 0.500, 1.185), (0, 0.548, 1.305), (0, 0.586, 1.405), (0, 0.628, 1.460), (0, 0.660, 1.475)]
    t = [(0.160, 0.095), (0.150, 0.112), (0.112, 0.086), (0.084, 0.066), (0.070, 0.056), (0.068, 0.055), (0.056, 0.048), (0.026, 0.024)]

    def col(i, j, n, ce):
        k = (j if j < 4 else 7 - j) if i >= 0 else 2
        dent = k <= (1 if i >= 1 else 0)
        if dent:
            return mix(VERT, VERT_C, 0.60 if k == 0 else 0.20 + 0.25 * _alea(ce, 5))
        return mix(CREME, CREME_C, 0.55 + 0.3 * _alea(ce, 3)) if k <= 2 else mix(CREME, CREME_S, 0.45)
    m = filets(fend(colore(fut(axe, OCTO, t, (0, -0.8, 0.5)), 8, col, 0.08), 0.080))
    g = Geo()
    for b, e, h, c in (((0, 0.552, 1.440), (0, 0.415, 1.375), 0.050, VERT), ((0, 0.520, 1.375), (0, 0.418, 1.330), 0.034, BRUN), ((0, 0.452, 1.210), (0, 0.385, 1.128), 0.030, BRUN)):
        g.add(aileron(b, e, h, 0.022, c))
    return m.add(g)


def aileron(b, e, h, w, c):
    """Lame de nuque à deux pans, plantée au point b, pointe en e ; h : hauteur de la racine, w : demi-épaisseur."""
    b, e = np.array(b, float), np.array(e, float); d = _unit(e - b); v = _unit(np.cross((1, 0, 0), d)); v = v if v[2] > 0 else -v
    P = [b + v * h - d * 0.010, b + (e - b) * 0.45 + v * h * 0.72, e, b + (e - b) * 0.42 - v * h * 0.42, b - v * h - d * 0.010]
    m = Maille(); ar = [m.vert(p, c) for p in P]
    for s in (1, -1):
        f = [m.vert(b + np.array((s * w, 0, 0)) + (e - b) * 0.10, c), m.vert(b + np.array((s * w * 0.75, 0, 0)) + (e - b) * 0.50, c)]
        for t, k in (((ar[0], ar[1], f[0]), 0.7), ((ar[1], f[1], f[0]), 0.6), ((ar[1], ar[2], f[1]), 0.9), ((ar[2], ar[3], f[1]), 0.15), ((ar[3], f[0], f[1]), 0.0), ((ar[3], ar[4], f[0]), 0.0), ((ar[4], ar[0], f[0]), 0.2)):
            p = [np.asarray(tuple(m.v[i])) for i in t]
            if np.cross(p[1] - p[0], p[2] - p[0])[0] * s < 0:
                t = (t[0], t[2], t[1])
            m.fc[len(m.f)] = mix(mix(c, NOIR, 0.35), mix(c, CREME_C, 0.25), k); m.face(t, DUR)
    return souligne(m, large=0.0026)


# ----------------------------------------------------------------------------- lames d'échine
def _haut(y):
    ys = [s[0] for s in TRONC]
    return float(np.interp(y, ys, [s[1] for s in TRONC]))


def lames(liste, sol):
    """Ailerons de rouille, deux pans et une arête : tuiles que le jeu replante sur tout autre dos. liste : (racine avant, longueur, hauteur, décalage)."""
    g = Geo()
    for q, (y, L, h, dx) in enumerate(liste):
        s = lambda t: sol(y - L * t)
        O = [(y, s(0) - 0.014), (y - 0.34 * L, s(0.34) + 0.48 * h), (y - 0.76 * L, s(0.76) + 0.86 * h), (y - 1.30 * L, s(1.0) + 1.12 * h), (y - 1.00 * L, s(0.95) + 0.40 * h), (y - 0.84 * L, s(0.84) - 0.014)]
        dessus = [g.vert((dx * pas(0, 0.6, k / 3) if k < 4 else dx * 0.5, a, b), (1, 1, 1)) for k, (a, b) in enumerate(O)]
        for m in (1, -1):
            c = [g.vert((dx * 0.3 + m * e, y - t * L, s(t) + z), (1, 1, 1)) for e, t, z in ((0.24 * h, 0.42, -0.010), (0.12 * h, 0.60, 0.42 * h))]
            for t, r in (((0, 1, "a"), 0.55), ((1, 2, "b"), 0.75), ((2, 3, "b"), 0.95), ((3, 4, "b"), 0.10), ((4, 5, "b"), 0.05), ((1, "b", "a"), 0.45), (("b", 5, "a"), 0.15)):
                ids = [dessus[k] if isinstance(k, int) else c["ab".index(k)] for k in t]
                p = [np.asarray(tuple(g.v[i])) for i in ids]
                if np.cross(p[1] - p[0], p[2] - p[0])[0] * m < 0:
                    ids = [ids[0], ids[2], ids[1]]
                ce = Vector(sum(p) / 3)
                g.fc[len(g.f)] = [tuple(min(1.0, w * (1 + 0.10 * _alea(ce, 4))) for w in mix(ROUILLE_S, mix(ROUILLE, ROUILLE_C, r), 0.25 + 0.75 * r)[:3]) + (0.5,)] * 3
                g.face(tuple(ids), POIL)
            ids = (dessus[0], c[0], dessus[5]) if m < 0 else (dessus[0], dessus[5], c[0])                    # semelle, sous la peau
            g.fc[len(g.f)] = [tuple(ROUILLE_S[:3]) + (0.5,)] * 3; g.face(ids, POIL)
    return g


def dos():
    return lames([(0.235, 0.270, 0.160, 0.014), (0.080, 0.250, 0.140, -0.014), (-0.095, 0.155, 0.090, 0.008), (-0.205, 0.145, 0.082, -0.006), (-0.305, 0.125, 0.064, 0.004)], _haut)


# ----------------------------------------------------------------------------- queue
def queue():
    """Grosse à la racine, elle tombe en croc."""
    P = [np.array(p) for p in ((0, -0.335, 0.965), QUEUE, (0, -0.475, 0.940), Q2, (0, -0.605, 0.818), Q3, (0, -0.692, 0.660), (0, -0.726, 0.560))]
    r = [(0.080, 0.078), (0.104, 0.098), (0.090, 0.080), (0.074, 0.064), (0.060, 0.050), (0.047, 0.040), (0.030, 0.026), (0.002, 0.002)]

    def col(i, j, n, ce):
        k = (j if j < 4 else 7 - j) if i >= 0 else 2
        if k <= 1 and ce.y > -0.475 + 0.035 * k:
            return mix(VERT, VERT_C, 0.45 if k == 0 else 0.15)
        c = mix(CREME, CREME_C, 0.75 if k == 0 else 0.40) if k <= 1 else mix(CREME, CREME_S, 0.35 if k == 2 else 0.80)
        return mix(c, CREME_C, 0.45 * pas(0.70, 0.58, ce.z))
    k_ = lambda t, f: tuple(x * f for x in t)
    seg = lambda pts, t: filets(fend(colore(fut([tuple(p) for p in pts], OCTO, t, (0, -0.6, 0.8)), 8, col, 0.08), 0.085))
    e = lambda a, b, t: P[a] + (P[b] - P[a]) * t
    s1 = seg(P[0:4] + [e(3, 4, 0.30)], r[0:4] + [k_(r[3], 0.68)])
    s2 = seg([e(3, 2, 0.30)] + P[3:6] + [e(5, 6, 0.30)], [k_(r[3], 0.76), k_(r[3], 0.985), r[4], r[5], k_(r[5], 0.68)])
    s3 = seg([e(5, 4, 0.30)] + P[5:], [k_(r[5], 0.76), k_(r[5], 0.985), r[6], r[7]])
    for g, a, b, h, w in ((s1, (0, -0.430, 1.030), (0, -0.560, 0.985), 0.034, 0.014), (s2, (0, -0.565, 0.925), (0, -0.668, 0.860), 0.026, 0.012), (s3, (0, -0.668, 0.785), (0, -0.735, 0.715), 0.020, 0.009)):
        g.add(aileron(a, b, h, w, ROUILLE))
    return s1, s2, s3


# ----------------------------------------------------------------------------- tête
CRANE = [(0.560, 1.500, (0.028, 1.492), (0.046, 1.462), (0.047, 1.420), (0.028, 1.395), 1.390), (0.625, 1.562, (0.038, 1.548), (0.066, 1.502), (0.068, 1.440), (0.044, 1.405), 1.398),
         (0.700, 1.584, (0.038, 1.569), (0.069, 1.524), (0.071, 1.462), (0.054, 1.436), 1.430), (0.765, 1.577, (0.033, 1.563), (0.058, 1.522), (0.062, 1.476), (0.050, 1.460), 1.462),
         (0.840, 1.550, (0.025, 1.538), (0.043, 1.505), (0.048, 1.472), (0.038, 1.460), 1.464), (0.930, 1.506, (0.017, 1.496), (0.031, 1.470), (0.035, 1.444), (0.026, 1.434), 1.438),
         (1.020, 1.446, (0.010, 1.438), (0.020, 1.418), (0.024, 1.398), (0.017, 1.390), 1.393), (1.100, 1.378, (0.005, 1.372), (0.010, 1.360), (0.013, 1.346), (0.008, 1.341), 1.342),
         (1.158, 1.312, (0.001, 1.310), (0.002, 1.306), (0.003, 1.302), (0.002, 1.300), 1.300)]


def tete():
    secs = _ring(CRANE); n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i >= 2 and k >= 4:
            return GUEULE
        c = mix(CREME, CREME_C, (0.80, 0.50, 0.30, 0.10, 0.0)[k])
        c = mix(c, ROUILLE_C, 0.45 * pas(0.66, 0.58, ce.y)) if k <= 1 else c
        return mix(c, mix(ROUILLE_C, CREME, 0.35), 0.55 * pas(1.00, 1.14, ce.y))
    m = filets(fend(colore(cage(secs), n, col, 0.07), 0.095))
    # arcade basse, et narine en fente
    P = dict(A=(0.040, 0.650, 1.566), B=(0.075, 0.658, 1.538), C=(0.084, 0.724, 1.534), D=(0.058, 0.806, 1.508), E=(0.034, 0.785, 1.560), M=(0.066, 0.718, 1.560))
    g = souligne(dalle(P, [("A B M", 0.45), ("B C M", 0.75), ("C D M", 0.85), ("D E M", 0.6), ("E A M", 0.5)], lambda p: p - np.array((0.022, 0, 0.012)), lambda t, q, ce: mix(CREME_S, CREME_C, t), CREME_S, DUR), large=0.0022)
    g.add(griffe((0.0205, 0.962, 1.470), (0.0245, 0.935, 1.478), 0.0060, col=NOIR, pointe=NOIR, courbe_=0.1, plat=0.8))
    return m.add(g.both())


def bouche():
    """Bec du bas : une pelle étroite qui ne ferme jamais tout à fait."""
    T = [(0.600, 1.424, (0.030, 1.426), (0.062, 1.440), (0.046, 1.378), 1.366), (0.680, 1.428, (0.036, 1.432), (0.073, 1.450), (0.050, 1.374), 1.362), (0.760, 1.408, (0.030, 1.412), (0.060, 1.432), (0.038, 1.356), 1.346),
         (0.860, 1.364, (0.021, 1.368), (0.040, 1.378), (0.026, 1.322), 1.314), (0.960, 1.314, (0.012, 1.317), (0.026, 1.324), (0.016, 1.284), 1.277), (1.045, 1.264, (0.006, 1.266), (0.014, 1.271), (0.009, 1.246), 1.241), (1.112, 1.216, (0.001, 1.217), (0.003, 1.219), (0.002, 1.212), 1.211)]
    secs = _ring(T); n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if k <= 1:
            return mix(GUEULE, BRUN_S, 0.3)
        return mix(mix(CREME, CREME_C, 0.55) if k == 2 else mix(CREME, CREME_S, 0.6), mix(ROUILLE_C, CREME, 0.35), 0.55 * pas(0.98, 1.10, ce.y))
    m = filets(fend(colore(cage(secs), n, col, 0.07), 0.110))
    m.add(teinter(masse((0, 0.735, 1.428), (0.050, 0.075, 0.040)), GUEULE))                                  # fond de gorge
    return m.add(lisere([(0, 0.760, 1.428), (0, 0.880, 1.382), (0, 0.985, 1.335)], [0.013, 0.009, 0.002], srgb("#542721"), sx=1.2))


def yeux():
    """Gros œil noir sous l'arcade, sans iris visible : il ne dit rien."""
    dehors_ = [(0.0330, -0.0085), (0.0215, 0.0085), (0.0010, 0.0155), (-0.0190, 0.0140), (-0.0310, 0.0040), (-0.0205, -0.0125), (-0.0010, -0.0185), (0.0195, -0.0180)]
    dedans = [(0.0255, -0.0070), (0.0165, 0.0052), (0.0005, 0.0105), (-0.0145, 0.0092), (-0.0235, 0.0025), (-0.0155, -0.0088), (-0.0008, -0.0132), (0.0150, -0.0130)]
    gros = lambda l: [(1.32 * a, 1.32 * b) for a, b in l]
    dehors_, dedans = gros(dehors_), gros(dedans)
    return oeil_amande(0.0285, srgb("#33241a"), srgb("#120d0b"), dehors_, dedans, mix(BRUN, NOIR, 0.4), reflet=0.12, pupille=0.80, galbe=6.0)


HEXA = [(1.0, 0.0), (0.25, 1.0), (-0.60, 0.80), (-1.0, 0.0), (-0.60, -0.80), (0.25, -1.0)]


def eclat(axe, tailles, dessus, c0, c1, ombre):
    m = fut(axe, HEXA, tailles, dessus, DUR); L = len(axe)
    return souligne(colore(m, 6, lambda i, j, n, ce: mix(mix(c0, c1, max(0, i) / (L - 1)), ombre, 0.05 if j in (0, 5) else 0.38 if j in (1, 4) else 0.80), 0.10), large=0.0036, eclat=0.45)


def crete():
    """Le cimier : une grande lame à étage couchée au-dessus de la nuque, et un éclat brun dessous."""
    g = eclat([(0, 0.775, 1.574), (0, 0.700, 1.590), (0, 0.605, 1.612), (0, 0.500, 1.655), (0, 0.415, 1.668), (0, 0.315, 1.640), (0, 0.215, 1.606)],
              [(0.010, 0.012), (0.034, 0.042), (0.054, 0.060), (0.056, 0.056), (0.046, 0.040), (0.024, 0.020), (0.001, 0.001)], (0, 0.1, 1), mix(CREME, ROUILLE_C, 0.6), ROUILLE, ROUILLE_S)
    return g.add(eclat([(0, 0.640, 1.520), (0, 0.560, 1.535), (0, 0.490, 1.532), (0, 0.418, 1.512)], [(0.026, 0.040), (0.034, 0.044), (0.022, 0.028), (0.001, 0.001)], (0, 0.1, 1), ROUILLE, BRUN, ROUILLE_S))


def dard():
    """La lame du front : large à la racine, dressée puis rabattue vers l'arrière."""
    return eclat([(0, 0.905, 1.510), (0, 0.862, 1.548), (0, 0.800, 1.618), (0, 0.732, 1.684), (0, 0.660, 1.722), (0, 0.585, 1.742)],
                 [(0.030, 0.012), (0.050, 0.024), (0.044, 0.024), (0.034, 0.018), (0.017, 0.010), (0.001, 0.001)], (0, 0.75, 0.65), mix(ROUILLE, CREME, 0.25), ROUILLE_C, ROUILLE_S)


# ----------------------------------------------------------------------------- pattes
PANS = [(1.0, 0.18), (0.42, 0.95), (-0.55, 0.92), (-1.0, 0.05), (-0.62, -0.88), (0.45, -0.92)]                  # devant, dehors, derrière, dedans


def _membre(l, col, L=0.100):
    return filets(fend(colore(fut([p for p, *_ in l], PANS, [(a, b) for _, a, b in l], (0, 1, 0.15)), 6, col, 0.07), L))


def _teinte(j, n, ce, haut, bas_):
    """Os en haut, brun sous la limite, qui descend en dent sur le devant."""
    c = mix(CREME, CREME_C, 0.75) if j in (0, 5) else mix(CREME, CREME_C, 0.45) if j == 1 else mix(CREME, CREME_S, 0.22)
    d = mix(BRUN, CREME_S, 0.25) if j in (0, 1, 5) else mix(BRUN, BRUN_S, 0.6)
    return mix(d, c, pas(bas_, haut, ce.z - (0.05 if j in (0, 1) else 0.0)))


def avant():
    x = EPAULE[0]; v = lambda dx, y, z, a, b: ((x + dx, y, z), a, b)
    t = lambda i, j, n, ce: _teinte(j, n, ce, 0.420, 0.400)
    haut = _membre([v(-0.045, 0.255, 1.030, 0.040, 0.030), v(-0.004, 0.255, 0.985, 0.104, 0.062), v(0.006, 0.232, 0.880, 0.104, 0.068), v(0.004, 0.190, 0.755, 0.074, 0.055), v(0, 0.150, 0.655, 0.051, 0.045), v(0, 0.140, 0.608, 0.047, 0.042), v(0, 0.146, 0.575, 0.028, 0.026)], t)
    bas_ = _membre([v(0, 0.132, 0.648, 0.032, 0.030), v(0, 0.140, 0.606, 0.049, 0.044), v(0, 0.158, 0.520, 0.043, 0.038), v(0, 0.178, 0.420, 0.030, 0.027), v(0, 0.194, 0.372, 0.041, 0.036), v(0, 0.196, 0.325, 0.034, 0.031), v(0, 0.212, 0.255, 0.0200, 0.019), v(0, 0.226, 0.180, 0.0200, 0.019), v(0, 0.228, 0.140, 0.036, 0.030), v(0, 0.237, 0.104, 0.022, 0.022)], t)
    return haut, bas_, pied(POIGNET)


def arriere():
    x = HANCHE[0]; v = lambda dx, y, z, a, b: ((x + dx, y, z), a, b)
    t = lambda i, j, n, ce: _teinte(j, n, ce, 0.440, 0.420)
    haut = _membre([v(-0.050, -0.300, 1.035, 0.045, 0.030), v(-0.004, -0.300, 0.985, 0.120, 0.070), v(0.010, -0.282, 0.865, 0.132, 0.080), v(0.007, -0.242, 0.755, 0.100, 0.066), v(0, -0.208, 0.690, 0.077, 0.056), v(0, -0.240, 0.650, 0.045, 0.040)], t)
    bas_ = _membre([v(0, -0.188, 0.712, 0.046, 0.040), v(0, -0.214, 0.682, 0.074, 0.054), v(0, -0.318, 0.612, 0.054, 0.043), v(0, -0.408, 0.555, 0.038, 0.033), v(0, -0.466, 0.518, 0.055, 0.040), v(0, -0.464, 0.450, 0.036, 0.030), v(0, -0.480, 0.350, 0.0215, 0.020), v(0, -0.504, 0.205, 0.0200, 0.019), v(0, -0.522, 0.148, 0.038, 0.031), v(0, -0.518, 0.106, 0.022, 0.022)], t)
    return haut, bas_, pied(CHEVILLE)


def pied(c):
    """Boulet, paturon court, deux onglons fendus, sombres et tranchants."""
    x, y, z = c
    g = filets(colore(fut([(x, y - 0.004, z + 0.030), (x, y - 0.002, z + 0.004), (x, y + 0.016, z - 0.034), (x, y + 0.034, 0.052), (x, y + 0.040, 0.034)], PANS, [(0.022, 0.022), (0.035, 0.033), (0.026, 0.027), (0.034, 0.036), (0.020, 0.022)], (0, 1, 0.3)), 6,
                      lambda i, j, n, ce: mix(BRUN, BRUN_S, 0.15 if j in (0, 1) else 0.6), 0.09))
    for s in (1, -1):
        o = x + s * 0.020
        F = lambda h, a, b, w, d: [(o + s * w, y + (a + b) / 2, h), (o + s * w * 0.8, y + b * 0.75, h), (o - s * d * 0.2, y + b, h), (o - s * d, y + b * 0.6, h), (o - s * d, y + a, h), (o + s * w * 0.7, y + a, h)]
        g.add(souligne(colore(cage([F(0.064, 0.002, 0.060, 0.012, 0.010), F(0.040, -0.004, 0.082, 0.020, 0.0155), F(0.002, -0.006, 0.112, 0.026, 0.0160)], DUR), 6, lambda i, j, n, ce: mix(SABOT, BRUN, 0.45 if i == 0 else 0.10 + 0.3 * (j in (1, 2))), 0.09), large=0.0022))
    return g


# ----------------------------------------------------------------------------- pièces
PLUS = 0.085


def haut_perche(p):
    """Tout ce qui est décrit au-dessus du ventre monte d'un cran, et les pattes s'étirent d'autant."""
    return (p[0], p[1], p[2] + PLUS * min(1.0, max(0.0, (p[2] - 0.13) / 0.56)))


def tendu(p):
    """Le cou s'étire à partir de sa base ; la tête monte d'un bloc."""
    k = min(1.0, max(0.0, (p[2] - 1.02) / 0.34))
    return haut_perche((p[0], p[1] + 0.045 * k, p[2] + 0.120 * k))


class Perche(Animal):
    def piece(self, typ, origine, noeuds, ancres=()):
        if tuple(origine) == (0, 0, 0):                    # yeux, crêtes : décrits autour de leur point de pose
            return super().piece(typ, origine, noeuds, ancres)
        f = tendu if typ in ("cou", "tete", "bouche") else haut_perche
        for q in noeuds:
            q[1].v = [Vector(f(p)) for p in q[1].v]
        return super().piece(typ, f(origine), [(q[0], q[1], f(q[2]), q[3]) for q in noeuds], [(q[0], f(q[1])) + tuple(q[2:]) for q in ancres])


def animal(seulement=None):
    a = Perche(A)
    regard = a.pose("yeux", tendu(OEIL), yaw=16, roll=-4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS, [("Epines", dos(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if any(veut(k) for k in ("cornes", "plaque")) else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.055, 0.620, 1.530))])
    for typ, f, p in (("cornes", crete, NUQUE), ("plaque", dard, FRONT)):
        if veut(typ):
            en_place(a, typ, [("Corne", f(), p, None)], [], t, p, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, f, H, K, C in (("avant", avant, EPAULE, COUDE, POIGNET), ("arriere", arriere, HANCHE, GENOU, CHEVILLE)):
        if veut(typ):
            h, b, p = f()
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper"), ("Foot", p, C, "Lower")], [("FootTip", (H[0], C[1] + 0.050, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
