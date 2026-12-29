"""Enlaceur d'ailleurs : reptile grimpeur, tout en doigts et en queue, d'après l'artwork 15 (en bas, troisième). Repère : x gauche, y avant, z haut, sol z = 0.

- 1 px de l'agrandissement (×4) de l'artwork = 1,1 mm. L'artwork le montre à flanc de tronc ; ici il est à plat, coudes et genoux ouverts.
- La queue vaut une fois et demie le reste : un seul maillage (Seg1) et une file d'os, comme la murène. Un nœud vide « Spire » dit au jeu
  qu'elle sait s'enrouler (ProceduralWalker.Spire.cs) : elle est modelée droite, c'est lui qui la love.
- Robe à grands carreaux : une couleur par pan de la cage, posée avant la recoupe.
- Les antennes sont des bras souples, comme celles du veilleur.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from blinde import sym_
from coureur import colore, fend, fut, lame, souligne
from souffleur import en_place

A = "enlaceur"

NOIR = srgb("#0d0c0b")


def lum(h, k):
    """Teinte de l'artwork ramenée au soleil du jeu, k fois plus claire que le premier jet."""
    return tuple(min(1.0, c * k) for c in srgb(h)[:3])


VERT_C, VERT, VERT_S = lum("#757862", 1.55), lum("#535845", 1.55), lum("#30332a", 1.63)
CREME_C, CREME, CREME_S = lum("#a69a83", 1.50), lum("#7d725e", 1.50), lum("#423b31", 1.58)
ROUILLE_C, ROUILLE, ROUILLE_S = lum("#8c6757", 1.45), lum("#6b493b", 1.45), lum("#3c271f", 1.52)
MAIN_C, MAIN, MAIN_S = lum("#96987e", 1.30), lum("#676b56", 1.30), lum("#383c30", 1.37)
CHAIR, CHAIR_S = srgb("#4a2420"), srgb("#1a0c0b")
DENT, DENT_P = srgb("#9c9276"), srgb("#d8d0b4")

# y, dessus, dessous, demi-largeur, hauteur du plus large
PROFIL = [(-0.580, 0.336, 0.234, 0.050, 0.284), (-0.520, 0.348, 0.226, 0.060, 0.286), (-0.400, 0.390, 0.220, 0.088, 0.300), (-0.250, 0.434, 0.204, 0.108, 0.312), (-0.080, 0.462, 0.206, 0.115, 0.330), (0.100, 0.468, 0.220, 0.113, 0.342),
          (0.250, 0.466, 0.244, 0.105, 0.352), (0.370, 0.490, 0.300, 0.082, 0.392), (0.470, 0.548, 0.385, 0.064, 0.462), (0.550, 0.606, 0.474, 0.057, 0.540), (0.600, 0.636, 0.504, 0.055, 0.572)]
DEMI = [(0.0, 1.0), (0.46, 0.80), (0.94, 0.26), (0.92, -0.34), (0.50, -0.88), (0.0, -1.0)]

CORPS, COU, TETE, QUEUE = (0, 0, 0.330), (0, 0.360, 0.392), (0, 0.555, 0.560), (0, -0.500, 0.288)
DOS = (0, 0.020, 0.460)
# Posture de gecko : coudes et genoux largement de côté, à hauteur du flanc, ventre près du sol. Le jeu plie la patte dans ce plan-là.
EPAULE, COUDE, POIGNET = (0.080, 0.255, 0.345), (0.248, 0.150, 0.285), (0.292, 0.345, 0.085)
HANCHE, GENOU, CHEVILLE = (0.078, -0.360, 0.322), (0.300, -0.225, 0.316), (0.322, -0.385, 0.085)
# La tête est dessinée au repère de l'artwork (TETE0), puis portée au bout du cou, un cinquième plus forte.
TETE0, FORT = (0, 0.555, 0.610), 1.20


def en_tete(p):
    return tuple(t + (a - o) * FORT for a, o, t in zip(p, TETE0, TETE))


def porte(g):
    g.v = [Vector(en_tete(v)) for v in g.v]
    return g


MACHOIRE = (0, 0.655, 0.588)
OEIL = (0.0588, 0.684, 0.648)
NUQUE = (0.040, 0.590, 0.678)
NQ, PAS = 16, 0.144                    # os de la queue et leur longueur (le jeu refuse une queue de plus de 2,40 m)


# ----------------------------------------------------------------------------- tronc
def _rang(y):
    return [float(np.interp(y, [p[0] for p in PROFIL], [p[k] for p in PROFIL])) for k in (1, 2, 3, 4)]


def peau(y, u):
    h, b, w, m = _rang(y)
    a, t = abs(u), range(len(DEMI))
    x, v = float(np.interp(a, t, [d[0] for d in DEMI])), float(np.interp(a, t, [d[1] for d in DEMI]))
    return np.array((math.copysign(1.0, u) * x * w, y, m + (v * (h - m) if v > 0 else v * (m - b))))


def ton(t, k, n, c):
    """t : V vert, v vert sombre, C crème, R rouille, r rouille claire ; k : rang du pan, 0 échine, 4 ventre."""
    clair, moyen, sombre = {"V": (VERT_C, VERT, VERT_S), "v": (VERT, mix(VERT, VERT_S, 0.45), VERT_S), "C": (CREME_C, mix(CREME, CREME_C, 0.55), CREME_S), "R": (ROUILLE_C, ROUILLE, ROUILLE_S), "r": (ROUILLE_C, mix(ROUILLE, ROUILLE_C, 0.6), ROUILLE_S)}[t]
    r = mix(moyen, clair, 0.55 * pas(0.25, 0.95, n.z))
    return mix(r, sombre, 0.62 * pas(-0.05, -0.90, n.z))


# Carreaux du flanc, de l'arrière vers l'avant : une ligne par pan de la cage, une lettre par rang (échine … ventre).
CARREAUX = ["CCVvC", "VVVvC", "vVvCC", "VCCvC", "VvVvC", "vVVvC", "VCCVC", "VVvCC", "VVvCC", "VVvCC", "VVvCC", "CVvCC", "VVvCC"]


def chair(ys, L, k0=None, k1=None, de=0):
    def sec(y, k=1.0, dy=0.0):
        c = np.array((0, y, _rang(y)[3]))
        d = [c + (peau(y, u) - c) * k + np.array((0, dy, 0)) for u in range(6)]
        return d + [p * np.array((-1, 1, 1)) for p in reversed(d[1:-1])]
    s = ([sec(ys[0], k0[1], k0[0])] if k0 else []) + [sec(y) for y in ys] + ([sec(ys[-1], k1[1], k1[0])] if k1 else [])

    def col(i, j, n, c):
        k = min(j, 9 - j)
        return ton(CARREAUX[max(0, min(len(CARREAUX) - 1, de + i - (1 if k0 else 0)))][k], k, n, c)
    return filets(fend(colore(cage(s), 10, col, 0.05), L, lambda p: L))


YS = [-0.580, -0.500, -0.400, -0.290, -0.180, -0.060, 0.060, 0.180, 0.290, 0.390]


def corps():
    return chair(YS, 0.100)


def cou():
    return chair([0.300, 0.370, 0.450, 0.530, 0.600], 0.090, k0=(-0.030, 0.75), de=9)


BAGUES = "VCRCRrCRRCRrCRRrR" + "R" * 8


def queue():
    """Une bague par os. Deux sections par os : la spire doit rester ronde."""
    y0, m0 = QUEUE[1] + 0.060, _rang(QUEUE[1])
    n = NQ * 2 + 1

    def rayon(t):
        return float(np.interp(t, [0, 0.10, 0.30, 0.55, 0.80, 0.95, 1.0], [1.0, 0.95, 0.84, 0.69, 0.47, 0.27, 0.05]))
    s = []
    for i in range(-1, n):
        y = QUEUE[1] - max(i, 0) * PAS / 2 if i >= 0 else y0
        t = max(i, 0) / (n - 1); k = rayon(t)
        rond = pas(0.0, 0.35, t); h, b, w, m = m0
        haut_, bas_, larg = (h - m) * k, (m - b) * k, (w * (1 - rond) + 0.5 * (h - b) * 0.88 * rond) * k
        d = [np.array((x * larg, y, m + (v * haut_ if v > 0 else v * bas_))) for x, v in DEMI]
        s.append(d + [p * np.array((-1, 1, 1)) for p in reversed(d[1:-1])])

    def col(i, j, nn, c):
        k = min(j, 9 - j) if i >= 0 else 2
        o = max(0, min(NQ, int((QUEUE[1] - c.y) / PAS)))
        lettre = BAGUES[o]
        return mix(ton(lettre, k, nn, c), ton("C", k, nn, c), 0.28 if k == 4 else 0.0)
    return filets(fend(colore(cage(s), 10, col, 0.05), 0.110))


def epines():
    """Six lames couchées le long de l'échine, vert sombre au pied, tranchant rouille : tuiles que le jeu replante sur tout autre dos."""
    g = Geo()
    for y, L, h in ((0.330, 0.200, 0.050), (0.175, 0.225, 0.066), (0.010, 0.225, 0.070), (-0.150, 0.200, 0.062), (-0.290, 0.170, 0.050)):
        s = lambda t: _rang(y - L * t)[0]
        O = [(y, s(0) - 0.012), (y - 0.34 * L, s(0.34) + 0.50 * h), (y - 0.72 * L, s(0.72) + 0.90 * h), (y - 1.26 * L, s(1.26) + 1.15 * h), (y - 0.92 * L, s(0.92) + 0.30 * h), (y - 0.80 * L, s(0.80) - 0.012)]
        dessus = [g.vert((0, a, b), (1, 1, 1)) for a, b in O]
        for m in (1, -1):
            c = [g.vert((m * e, y - q * L, s(q) + z), (1, 1, 1)) for e, q, z in ((0.017, 0.42, -0.008), (0.011, 0.58, 0.50 * h))]
            for t, r in (((0, 1, "a"), "r"), ((1, 2, "b"), "r"), ((2, 3, "b"), "r"), ((3, 4, "b"), "R"), ((4, 5, "b"), "v"), ((1, "b", "a"), "v"), (("b", 5, "a"), "v")):
                ids = [dessus[k] if isinstance(k, int) else c["ab".index(k)] for k in t]
                p = [np.asarray(tuple(g.v[i])) for i in ids]; nn = np.cross(p[1] - p[0], p[2] - p[0])
                if nn[0] * m < 0:
                    ids = [ids[0], ids[2], ids[1]]; nn = -nn
                ce = Vector(sum(p) / 3)
                g.fc[len(g.f)] = [tuple(min(1.0, q * (1 + 0.09 * _alea(ce, 4))) for q in ton(r, 0, Vector(_unit(nn)), ce)[:3]) + (0.5,)] * 3
                g.face(tuple(ids), POIL)
            for ids in ((dessus[0], c[0], dessus[5]),):                       # semelle, sous la peau
                ids = ids if m < 0 else (ids[0], ids[2], ids[1])
                g.fc[len(g.f)] = [tuple(VERT_S[:3]) + (0.5,)] * 3; g.face(ids, POIL)
    return g


# ----------------------------------------------------------------------------- tête
def tete():
    """Petit crâne pointu. Par section : dessus, bord du crâne, arcade, joue, babine, palais."""
    T = [(0.535, 0.656, (0.028, 0.652), (0.048, 0.622), (0.050, 0.582), (0.034, 0.553), 0.545), (0.595, 0.690, (0.034, 0.686), (0.058, 0.654), (0.061, 0.604), (0.045, 0.565), 0.557),
         (0.648, 0.704, (0.036, 0.702), (0.063, 0.673), (0.063, 0.622), (0.053, 0.586), 0.582), (0.700, 0.704, (0.034, 0.701), (0.059, 0.678), (0.057, 0.628), (0.049, 0.595), 0.592),
         (0.748, 0.695, (0.027, 0.692), (0.046, 0.668), (0.047, 0.632), (0.041, 0.603), 0.600), (0.800, 0.677, (0.019, 0.675), (0.033, 0.655), (0.036, 0.634), (0.031, 0.612), 0.610),
         (0.842, 0.658, (0.011, 0.656), (0.021, 0.644), (0.025, 0.633), (0.021, 0.618), 0.616), (0.864, 0.643, (0.005, 0.642), (0.010, 0.638), (0.013, 0.631), (0.011, 0.623), 0.621)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i >= 2 and k == 4:
            return mix(CHAIR, NOIR, 0.4)
        c = mix(CREME, CREME_C, 0.55 + 0.35 * pas(0.60, 0.82, ce.y) + 0.10 * _alea(ce, 6))
        c = mix(c, CREME_C, 0.4 * pas(0.3, 0.95, nn.z))
        if k <= 1 and i in (0, 1):
            c = mix(VERT, VERT_C, 0.5)
        elif k == 2 and i in (1, 2):
            c = mix(c, VERT_C, 0.55)
        c = mix(c, CREME_S, 0.5 * pas(-0.1, -0.9, nn.z))
        return mix(c, ROUILLE, 0.55 * pas(0.046, 0.022, math.hypot(ce.y - OEIL[1], ce.z - OEIL[2])))
    m = filets(fend(colore(cage(secs), n, col, 0.06), 0.075))
    d = Geo()
    d.add(griffe((0.0150, 0.834, 0.6500), (0.0215, 0.824, 0.6530), 0.0062, col=NOIR, pointe=NOIR, courbe_=0.1, plat=0.8))
    for i in range(13):
        y = 0.848 - 0.0128 * i
        x = 0.80 * float(np.interp(y, [0.648, 0.700, 0.748, 0.800, 0.842, 0.864], [0.053, 0.049, 0.041, 0.031, 0.021, 0.011]))
        z = float(np.interp(y, [0.648, 0.700, 0.748, 0.800, 0.842, 0.864], [0.586, 0.595, 0.603, 0.612, 0.618, 0.623]))
        d.add(griffe((x, y, z + 0.005), (x * 0.96, y - 0.005, z - (0.017 if i % 3 == 1 else 0.011)), 0.0027, col=DENT, pointe=DENT_P, haut=(0, 1, 0), plat=0.7))
    return m.add(d.both())


def bouche():
    T = [(0.612, 0.572, (0.040, 0.574), (0.028, 0.562), 0.558), (0.668, 0.584, (0.046, 0.586), (0.036, 0.552), 0.545), (0.735, 0.598, (0.038, 0.599), (0.028, 0.570), 0.563),
         (0.800, 0.608, (0.028, 0.609), (0.020, 0.588), 0.583), (0.848, 0.615, (0.016, 0.616), (0.010, 0.602), 0.599)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        return mix(CHAIR, CHAIR_S, 0.3) if k == 0 and i >= 0 else mix(mix(CREME, CREME_C, 0.6 + 0.1 * _alea(ce, 9)), CREME_S, 0.45 * pas(-0.2, -0.95, nn.z))
    m = filets(fend(colore(cage(secs), n, col, 0.06), 0.080))
    d = Geo()
    for i in range(11):
        y = 0.840 - 0.0135 * i
        x = 0.78 * float(np.interp(y, [0.668, 0.735, 0.800, 0.848], [0.046, 0.038, 0.028, 0.016]))
        z = float(np.interp(y, [0.668, 0.735, 0.800, 0.848], [0.584, 0.598, 0.608, 0.615]))
        d.add(griffe((x, y, z - 0.005), (x * 0.96, y - 0.004, z + (0.015 if i % 3 == 0 else 0.009)), 0.0026, col=DENT, pointe=DENT_P, haut=(0, 1, 0), plat=0.7))
    return m.add(d.both())


def yeux():
    """Œil d'encre dans une fente cernée de rouille."""
    dehors_ = [(0.0400, -0.0075), (0.0240, 0.0090), (0.0000, 0.0185), (-0.0230, 0.0165), (-0.0380, 0.0040), (-0.0230, -0.0120), (0.0000, -0.0180), (0.0240, -0.0165)]
    dedans = [(0.0310, -0.0060), (0.0190, 0.0058), (0.0000, 0.0128), (-0.0175, 0.0110), (-0.0290, 0.0026), (-0.0175, -0.0086), (0.0000, -0.0130), (0.0185, -0.0120)]
    gros = lambda l: [(a * FORT, b * FORT) for a, b in l]
    return oeil_amande(0.0255 * FORT, srgb("#33291d"), srgb("#0f0d0b"), gros(dehors_), gros(dedans), mix(ROUILLE_S, ROUILLE, 0.5), reflet=0.22, pupille=0.74, galbe=8.0 / FORT)


# Trois antennes par côté : la basse, très longue et onduleuse, celle du milieu, et la haute qui rebique.
TIGES = [[(0.046, 0.582, 0.672), (0.058, 0.525, 0.690), (0.066, 0.468, 0.694), (0.072, 0.412, 0.684), (0.078, 0.356, 0.678), (0.084, 0.300, 0.682), (0.088, 0.250, 0.682), (0.090, 0.212, 0.666)],
         [(0.036, 0.612, 0.692), (0.046, 0.572, 0.718), (0.053, 0.530, 0.735), (0.058, 0.488, 0.742), (0.062, 0.444, 0.740), (0.066, 0.396, 0.728)],
         [(0.020, 0.660, 0.702), (0.025, 0.630, 0.730), (0.029, 0.596, 0.753), (0.033, 0.560, 0.768), (0.036, 0.522, 0.774), (0.038, 0.482, 0.770)]]
GROS = (0.0135, 0.0122, 0.0110)


def tige(k):
    J = [np.array(p) for p in TIGES[k]]; n = len(J)
    r = [GROS[k] * float(np.interp(i / (n - 1), [0, 0.5, 1], [1.0, 0.62, 0.16])) for i in range(n)]
    m = fut([tuple(p) for p in [J[0] - (J[1] - J[0]) * 0.30] + J], [(math.cos(q), math.sin(q)) for q in (0.3, 1.56, 2.8, 4.1, 5.35)], [(a, a) for a in [GROS[k] * 0.95] + r], (0, 0.3, 1), ROBE)
    return colore(m, 5, lambda i, j, nn, c: mix(mix(CREME, CREME_C, 0.75), ROUILLE_C, 0.55 * pas(2, 7, i)), 0.07)


def ergot():
    """Ergot de la joue et pied des antennes."""
    m = lame((0.050, 0.612, 0.606), (0.082, 0.500, 0.618), 0.0150, 0.0100)
    base = fut([(0.014, 0.682, 0.692), (0.022, 0.656, 0.697), (0.037, 0.610, 0.687), (0.047, 0.578, 0.668), (0.050, 0.556, 0.652)], [(1, 0), (0.3, 1), (-1, 0.6), (-1, -0.6), (0.3, -1)],
               [(0.003, 0.003), (0.0095, 0.012), (0.0110, 0.013), (0.0115, 0.013), (0.003, 0.003)], (0.4, 0, 1), ROBE)
    return colore(base, 5, lambda i, j, nn, c: mix(CREME, CREME_C, 0.5), 0.06).add(m)


# ----------------------------------------------------------------------------- pattes
PANS = [(0.95, 0.30), (0.24, 1.0), (-0.76, 0.78), (-1.0, -0.10), (-0.50, -0.88), (0.60, -0.80)]


def patte(H, K, C, avant):
    """Bras et cuisse charnus : gros à la racine, le muscle bombe puis fond au coude ; l'avant-bras et le mollet renflent à leur tour."""
    H, K, C = (np.array(p, float) for p in (H, K, C))
    h_ = H + np.array((-0.050, 0.0, 0.0))
    sur = lambda a, b, t: tuple(a + (b - a) * t)
    k = 1.14 if avant else 1.28
    T = lambda *l: [(a * k, b * k) for a, b in l]

    def col(lettres):
        return lambda i, j, n, c: ton(lettres[max(0, min(i, len(lettres) - 1))], j, n, c)
    haut = filets(fend(colore(fut([sur(h_, K, 0.0), sur(h_, K, 0.22), sur(h_, K, 0.48), sur(h_, K, 0.76), sur(h_, K, 0.97), sur(h_, K, 1.10)], PANS,
                                  T((0.052, 0.054), (0.060, 0.058), (0.056, 0.053), (0.045, 0.043), (0.039, 0.037), (0.021, 0.020)), (0, 0, 1)), 6, col("VVCrR" if avant else "VRRCC"), 0.06), 0.100))
    bas_ = filets(fend(colore(fut([sur(K, C, -0.12), sur(K, C, 0.03), sur(K, C, 0.26), sur(K, C, 0.55), sur(K, C, 0.84), sur(K, C, 1.05)], PANS,
                                  T((0.021, 0.020), (0.038, 0.037), (0.046, 0.043), (0.037, 0.035), (0.029, 0.029), (0.022, 0.023)), (0.6, 0, 1)), 6, col("RCCVV" if avant else "CCRCC"), 0.06), 0.100))
    return haut, bas_, main(C, avant)


def main(c, avant):
    """Cinq doigts en étoile, chacun fini par un gros disque : ils se posent à plat et ne lâchent plus."""
    v = Volume(sym=False)
    x, y, z = c; k = 1.0 if avant else 1.12
    v.chain([((x, y - 0.004, z + 0.014), 0.0290 * k), ((x, y + 0.010, z * 0.62), 0.0270 * k), ((x, y + 0.028, 0.036), 0.0280 * k)], k=0.010)
    v.chain([((x, y + 0.020, 0.038), 0.027 * k), ((x, y + 0.066 * k, 0.029), 0.0275 * k)], k=0.012)
    bouts = []
    for a, L in ((-92, 0.094), (-45, 0.122), (0, 0.134), (45, 0.122), (92, 0.094)):
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)); L *= k; o0 = np.array((x, y + 0.052 * k, 0))
        P = [o0 + d * s * L + np.array((0, 0, h)) for s, h in ((0.10, 0.026), (0.50, 0.027), (0.92, 0.016))]
        v.chain([(tuple(p), r) for p, r in zip(P, (0.0180, 0.0135, 0.0125))], k=0.006)
        o = o0 + d * (L + 0.030)
        v.ell(tuple(o + (0, 0, 0.0115)), (0.0425, 0.0425, 0.0175), k=0.004)
        v.ell(tuple(o + (0, 0, 0.0240)), (0.0190, 0.0190, 0.0125), k=0.006)
        bouts.append(o)
    v.plane((0, 0, 0.002), (0, 0, -1), k=0.002)

    def robe(p, n):
        q = min(math.hypot(p.x - o[0], p.y - o[1]) for o in bouts)
        r = mix(mix(MAIN, MAIN_C, 0.55), mix(CREME, CREME_C, 0.6), 0.55 * pas(0.050, 0.100, p.z))
        r = mix(r, MAIN_C, 0.45 * pas(0.050, 0.034, q))
        return mix(r, MAIN_S, 0.55 * pas(0.10, -0.9, n.z))
    return filets(fini(v, 470, 0.0048, robe, doux=0.10, regul=0.2, nuance=0.07))


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", en_tete(OEIL), yaw=12, roll=-4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE), ("Sinue", CORPS)])
    if veut("dos"):
        a.piece("dos", DOS, [("Epines", epines(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("queue"):
        J = [(0, QUEUE[1] - i * PAS, QUEUE[2]) for i in range(NQ + 1)]
        a.piece("queue", QUEUE, [("Seg1", queue(), J[0], None)], [("Seg%d" % (i + 1), J[i], "Seg%d" % i) for i in range(1, NQ + 1)] + [("Spire", QUEUE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", porte(tete()), TETE, None)], [("Anchor_bouche", en_tete(MACHOIRE)), ("Anchor_yeux_L", en_tete(OEIL), None, regard), ("Anchor_oreilles_L", en_tete((0.044, 0.580, 0.672)))])
    if veut("cornes"):
        n, vides = [("Corne", porte(ergot()), en_tete(NUQUE), None)], []
        for k, J in enumerate(TIGES):
            n.append(("Bras%d" % (k + 1), porte(tige(k)), en_tete(J[0]), None))
            vides += [("Os%d_%d" % (k + 1, i), en_tete(p), "Os%d_%d" % (k + 1, i - 1) if i else None) for i, p in enumerate(J)]
        en_place(a, "cornes", n, vides, porte(tete()), en_tete(NUQUE))
    if veut("bouche"):
        a.piece("bouche", en_tete(MACHOIRE), [("Jaw", porte(bouche()), en_tete(MACHOIRE), None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, H, K, C in (("avant", EPAULE, COUDE, POIGNET), ("arriere", HANCHE, GENOU, CHEVILLE)):
        if veut(typ):
            h, b, p = patte(H, K, C, typ == "avant")
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper"), ("Foot", p, C, "Lower")], [("FootTip", (C[0], C[1] + 0.070, 0.0), "Foot")])
    return a


def pieces():
    return animal().pieces
