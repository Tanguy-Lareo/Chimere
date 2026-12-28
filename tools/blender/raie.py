"""Raie manta : modèle définitif, d'après l'artwork 13 (en bas à gauche). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (-50°, 1 m = 387 px de l'image) : lèvre du haut (y 0,44 ; z 0,335), œil (0,335 ; 0,29), dos 0,458,
ventre 0,10, pointe de l'aile (x 1,11 ; y -0,20), départ du fouet (-0,50 ; 0,17). Envergure 2,2 m, 1,6 m du museau au bout du fouet.
Elle flotte : z = 0 est arbitraire. Tout le disque (corps, ailes) sort d'une seule fonction de la position : les raccords tombent juste.
Les ailes sont les pièces « avant », pliées au milieu ; elles sont modelées presque à plat, l'artwork les montre en haut du battement.
Ni cou, ni oreilles, ni membres arrière, ni pièce de dos.
"""
import math

import numpy as np

from atelier import *

A = "raie"

NOIR = srgb("#0f0f11")
CLAIR = srgb("#686e88")        # front, au-dessus de la gueule
DOS = srgb("#484b5e")          # dessus, vers la tête
NUIT = srgb("#383a48")         # dessus des ailes
ENCRE = srgb("#4c4b50")        # dessous des ailes
PALE = srgb("#b0a69d")
PALE_O = srgb("#8a8179")
CORNE = srgb("#c2bab6")
FOUET = srgb("#4b4d59")
FOND = srgb("#1e1d1c")         # fond de la gueule

COU, QUEUE, CORPS = (0, 0.215, 0.300), (0, -0.470, 0.176), (0, 0, 0.28)
EPAULE, COUDE = (0.215, 0.000, 0.285), (0.620, 0.010, 0.395)
MACHOIRE = (0, 0.170, 0.205)
Q2, Q3 = (0, -0.660, 0.086), (-0.012, -0.900, 0.018)
TETE, HANCHE = COU, (0.130, -0.320, 0.170)
OEIL = (0.246, 0.386, 0.294)


def _c(*pts):
    x, y = (np.array(c, float) for c in zip(*pts))
    # Hermite monotone : lisse, sans dépasser les cotes relevées
    d = np.diff(y) / np.diff(x)
    m = np.r_[d[0], np.where(d[1:] * d[:-1] > 0, 2 * d[1:] * d[:-1] / np.where(d[1:] + d[:-1] == 0, 1, d[1:] + d[:-1]), 0), d[-1]]

    def f(q):
        q = np.clip(np.asarray(q, float), x[0], x[-1])
        i = np.clip(np.searchsorted(x, q) - 1, 0, len(x) - 2)
        h = x[i + 1] - x[i]
        t = (q - x[i]) / h
        r = y[i] * (1 + 2 * t) * (1 - t) ** 2 + m[i] * h * t * (1 - t) ** 2 + y[i + 1] * t * t * (3 - 2 * t) + m[i + 1] * h * t * t * (t - 1)
        return r if r.ndim else float(r)
    return f


# corps, le long de y
haut = _c((-0.58, 0.186), (-0.50, 0.208), (-0.40, 0.272), (-0.28, 0.375), (-0.14, 0.455), (0.00, 0.474), (0.16, 0.474), (0.28, 0.450), (0.38, 0.412), (0.46, 0.375), (0.50, 0.350))
bas = _c((-0.58, 0.158), (-0.50, 0.145), (-0.41, 0.132), (-0.25, 0.118), (-0.05, 0.116), (0.10, 0.140), (0.22, 0.172), (0.38, 0.206), (0.50, 0.225))
large = _c((-0.58, 0.016), (-0.50, 0.040), (-0.40, 0.110), (-0.28, 0.185), (-0.10, 0.245), (0.10, 0.262), (0.24, 0.258), (0.36, 0.236), (0.44, 0.212), (0.50, 0.190))
milieu = _c((-0.58, 0.172), (-0.40, 0.200), (-0.20, 0.255), (0.10, 0.300), (0.30, 0.318), (0.50, 0.295))
# aile, le long de x : bord d'attaque, bord de fuite, hauteur, demi-épaisseur
attaque = _c((0.00, 0.360), (0.24, 0.300), (0.43, 0.226), (0.65, 0.172), (0.85, 0.098), (0.98, 0.020), (1.07, -0.036), (1.12, -0.072))
fuite = _c((0.00, -0.440), (0.10, -0.410), (0.18, -0.362), (0.40, -0.268), (0.60, -0.190), (0.80, -0.122), (0.98, -0.100), (1.07, -0.112), (1.12, -0.122))
plan = _c((0.00, 0.272), (0.22, 0.285), (0.40, 0.322), (0.60, 0.388), (0.80, 0.450), (1.00, 0.490), (1.12, 0.500))
mince = _c((0.00, 0.080), (0.22, 0.074), (0.40, 0.054), (0.62, 0.032), (0.85, 0.019), (1.04, 0.010), (1.12, 0.005))


def voilure(e0=None):
    """Les deux ailes, de l'axe à la pointe. e0(x) : amincit le bout d'un tronçon qui se cache dans son voisin."""
    def fn(p):
        x = np.abs(p[..., 0])
        a, f, z, t = attaque(x), fuite(x), plan(x), mince(x)
        if e0:
            e = e0(x)
            a, f, t = a - (1 - e) * 0.45 * (a - f), f + (1 - e) * 0.45 * (a - f), t * e
        c = np.maximum(a - f, 1e-3)
        y0 = a - 0.30 * c
        u = np.where(p[..., 1] > y0, (p[..., 1] - y0) / (0.30 * c), (y0 - p[..., 1]) / (0.70 * c))
        w = (p[..., 2] - z) / t
        q = np.sqrt(u * u + w * w)
        return (q - 1) * np.minimum(t, 0.30 * c) * 0.95
    v = Volume()
    v._push(fn, 0, False, (-1.12, -0.46, 0.18), (1.12, 0.34, 0.53))
    v.plane((1.115, 0, 0), (1, 0, 0), k=0.004)
    return v


def fuseau(e=None, k=1.0):
    def fn(p):
        y = p[..., 1]
        h, b, w, m = haut(y), bas(y), large(y), milieu(y)
        s = (e(y) if e else 1.0) * k
        dz = p[..., 2] - m
        rz, rx = np.maximum(np.where(dz > 0, h - m, m - b) * s, 1e-3), np.maximum(w * s, 1e-3)
        q = (np.abs(p[..., 0] / rx) ** 2.1 + np.abs(dz / rz) ** 2.1) ** (1 / 2.1)
        return (q - 1) * np.minimum(rx, rz) * 0.9
    v = Volume()
    v._push(fn, 0, False, (-0.28, -0.58, 0.09), (0.28, 0.50, 0.47))
    return v


def disque(e=None):
    v = fuseau(e)
    v.ajoute(voilure(), 0.075)
    return v


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(15 * p[1] + 11 * x + a) * math.cos(13 * x - 12 * p[1] + 2.1 * a) + math.sin(27 * p[1] - 23 * x + 3.3 * a + 19 * p[2]))


def _dent(s, g):
    """Bord déchiqueté, comme au couteau."""
    return 0.55 * math.sin(61 * s + g) + 0.30 * math.sin(127 * s + 2 * g) + 0.25 * math.sin(233 * s + 3 * g)


_flanc = _c((-0.60, 0.150), (-0.45, 0.190), (-0.30, 0.205), (-0.21, 0.235), (-0.15, 0.222), (-0.08, 0.227), (0.00, 0.280), (0.08, 0.305), (0.20, 0.318), (0.30, 0.330))
_bande = _c((0.10, 0.10), (0.20, 0.140), (0.40, 0.145), (0.60, 0.090), (0.80, 0.062), (0.94, -0.01), (1.12, -0.02))


def sombre(p):
    """Positif sur le dessus et sous les ailes (bleu nuit), négatif sur le ventre et le long du bord de fuite (pâles)."""
    x, y, z = abs(p[0]), p[1], p[2]
    corps_ = z - _flanc(y) - 0.011 * pas(0.14, 0.06, y) * _dent(y, 1.0) + (2.2 - 1.75 * pas(0.0, 0.2, y)) * max(0.0, x - 0.235)
    aile = max(z - plan(x) - 0.1 * mince(x), 0.8 * (y - fuite(x) - _bande(x) - 0.009 * _dent(x, 2.0))) + 3.0 * max(0.0, 0.30 - x)
    return aile if x > 0.36 else min(corps_, aile)


def bleu(p, n):
    """Teinte d'une facette sombre : le dessous des ailes est presque noir, le bord d'attaque et le front accrochent la lumière."""
    x, y = abs(p[0]), p[1]
    if n is not None and n[2] < -0.05 and x > 0.21 and not (n[1] > 0.62):
        return mix(ENCRE, NUIT, 0.16 + 0.26 * _al(p, 5))
    c = mix(NUIT, DOS, 0.25 + 0.45 * pas(-0.25, 0.30, y) * pas(0.55, 0.15, x) + 0.35 * (n is not None and n[1] > 0.45) + 0.22 * _al(p, 3))
    c = mix(c, CLAIR, 0.75 * pas(0.40, 0.47, y) * pas(0.26, 0.20, x))
    return mix(c, NOIR, 0.42 * pas(0.075, 0.045, math.hypot(y - 0.315, x - 0.150)))      # tache sombre au-dessus de l'œil


def pale(p):
    return mix(PALE, PALE_O, 0.18 + 0.20 * _al(p, 6) + 0.40 * pas(0.19, 0.12, p[2]) * pas(0.30, 0.12, abs(p[0])))


def robe(p, n=None):
    return bleu(p, n) if sombre(p) > 0 else pale(p)


# ----------------------------------------------------------------------------- corps
def corps():
    v = disque(_c((-0.60, 0.92), (-0.47, 1.0), (0.215, 1.0), (0.30, 0.93)))
    v.plane((0.275, 0, 0), (1, 0, 0), k=0.030)
    v.plane((0, 0.245, 0), (0, 1, 0), k=0.030)
    v.plane((0, -0.520, 0), (0, -1, 0), k=0.02)
    m = filets(fini(v, 230, 0.0095, robe, limites=[(sombre, 0.22, 0.050)], doux=0.5, regul=0.12, nuance=0.15))
    m.add(ouies(v).both())
    return m


def ouies(v):
    """Fentes des branchies : trois entailles sombres sous le flanc."""
    F = [((0.165, -0.140, 0.165), (0.180, -0.030, 0.200), 0.021), ((0.120, -0.150, 0.140), (0.135, 0.030, 0.155), 0.016), ((0.085, -0.120, 0.120), (0.095, 0.060, 0.135), 0.013)]
    plaques = []
    for a, b, l in F:
        a, b = np.array(a), np.array(b)
        q = lambda t, h: tuple(a + (b - a) * t + np.array((0, 0, h)))
        plaques.append(([(q(0, 0), 0.0015), (q(0.35, -l), 0.0015), (q(0.75, -l * 0.6), 0.0015), (q(1, 0), 0.0015), (q(0.60, l), 0.0015), (q(0.25, l * 0.7), 0.0015)], ENCRE))
    return pan(v, plaques, epais=0.002, filet=0.0004, eclat=1.0)


# ----------------------------------------------------------------------------- tête : gueule ouverte devant, deux nageoires en cornes
# (bord avant, bord arrière, demi-épaisseur) de la joue à la pointe : la corne s'avance, plonge et se referme devant la gueule
LAME = [((0.180, 0.462, 0.372), (0.206, 0.318, 0.330), 0.020), ((0.196, 0.500, 0.300), (0.208, 0.362, 0.262), 0.021), ((0.202, 0.532, 0.232), (0.188, 0.432, 0.176), 0.018),
        ((0.164, 0.562, 0.158), (0.134, 0.492, 0.108), 0.015), ((0.116, 0.584, 0.106), (0.088, 0.536, 0.074), 0.011), ((0.096, 0.580, 0.086), (0.080, 0.556, 0.070), 0.006)]


def corne():
    secs = []
    for f, r, t in LAME:
        f, r = np.array(f), np.array(r)
        h = np.array((t, 0, 0))
        secs.append([f, f * 0.62 + r * 0.38 + h, f * 0.22 + r * 0.78 + h * 0.8, r, f * 0.25 + r * 0.75 - h * 0.8, f * 0.68 + r * 0.32 - h])
    m = cage(secs)
    return pose(filets(peindre(m, _peau_c, 0.10)))


def _peau_c(p, n):
    """Corne céphalique : blanche, le bleu nuit coule sur le haut du bord avant."""
    y, z = p[1], p[2]
    if z > 0.300:
        return bleu(p, n)
    return mix(CORNE, PALE_O, 0.06 + 0.20 * _al(p, 2) + (0.25 if n[0] < -0.2 else 0.0)) if n[0] < 0.3 else mix(CORNE, (1, 1, 1), 0.16 + 0.10 * _al(p, 4))


def _gueule(p):
    """Positif dans le creux de la gueule (points numpy ou Vector)."""
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    return 0.08 * (1 - np.sqrt((x / 0.176) ** 2 + ((y - 0.500) / 0.235) ** 2 + ((z - 0.274) / 0.082) ** 2))


def crane():
    v = fuseau(_c((0.10, 0.90), (0.16, 0.92), (0.215, 1.0), (0.50, 1.0)))
    v.plane((0, 0.150, 0), (0, -1, 0), k=0.02)
    v.plane((0, 0.484, 0.34), (0, 1, 0.15), k=0.010)
    v.ell((0.212, 0.384, 0.296), (0.036, 0.064, 0.060), k=0.03)                                           # bosse de l'œil
    v._push(_gueule, 0.008, True, np.zeros(3), np.zeros(3))
    v.ops[-1] = (lambda p: -_gueule(p),) + v.ops[-1][1:]
    v.tranche(lambda p: np.maximum(p[..., 2] - bas(p[..., 1]) - 0.050, np.abs(p[..., 0]) - 0.160), k=0.004)       # place de la mâchoire
    return v


_lim = _c((0.10, 0.306), (0.20, 0.316), (0.30, 0.320), (0.325, 0.318), (0.360, 0.270), (0.400, 0.250), (0.440, 0.294), (0.500, 0.236), (0.60, 0.20))


def _haut(p):
    """Positif sur le bleu nuit ; le blanc remonte derrière l'œil et sur la racine de la corne."""
    return p.z - _lim(p.y)


def _creux(p):
    p = np.array(p)
    return max(float(_gueule(p)) + 0.004, 0.0 - max(p[2] - bas(p[1]) - 0.054, abs(p[0]) - 0.164, p[1] - 0.40))


def _peau_t(p, n):
    if _creux(p) > 0:
        return mix(FOND, PALE_O, 0.80 * pas(0.35, 0.49, p.y) + 0.25 * pas(0.26, 0.20, p.z) * pas(0.30, 0.40, p.y))
    if _haut(p) > 0:
        return bleu(p, n)
    if p.y > 0.40 or p.z < 0.10:
        return mix(CORNE, PALE_O, 0.15 + 0.22 * _al(p, 2) + (0.28 if n.x < -0.2 else 0.0))
    return pale(p)


def tete():
    m = filets(fini(crane(), 250, 0.0070, _peau_t, limites=[(_creux, 0.30), (_haut, 0.30, 0.05)], doux=0.6, regul=0.10, nuance=0.13))
    m.add(corne().both())
    return m


def bouche():
    v = Volume()

    def f(p):
        x, y = np.abs(p[..., 0]), p[..., 1]
        return np.maximum(np.maximum(np.abs(p[..., 2] - bas(y) - 0.028 + 0.30 * x * x) - 0.017, 0.92 * (x - 0.178)), 0.75 * (y - 0.380 - 0.5 * x * x + 0.9 * (p[..., 2] - bas(y) - 0.028)))
    v._push(f, 0, False, (-0.18, 0.15, 0.10), (0.18, 0.44, 0.27))
    v.plane((0, 0.168, 0), (0, -1, 0), k=0.01)
    return filets(fini(v, 70, 0.0065, lambda p, n: mix(FOND, PALE_O, 0.45 * pas(0.26, 0.38, p.y)) if n.z > 0.3 else mix(pale(p), PALE_O, 0.55), doux=0.2, regul=0.2, nuance=0.10))


def yeux():
    rond = lambda r: [(r * math.cos(math.tau * j / 10), r * math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0190, rond(0.0400), rond(0.0185), srgb("#26221f"), NOIR, srgb("#444857"), prof=0.0075, pupille=16)


# ----------------------------------------------------------------------------- ailes
def avant():
    h = voilure(_c((0.10, 0.80), (0.17, 0.84), (0.24, 1.0), (0.600, 1.0), (0.645, 0.74), (1.12, 0.74)))
    b = voilure(_c((0.10, 0.70), (0.565, 0.72), (0.605, 1.0), (1.12, 1.0)))
    for v in (h, b):
        v.sym = False
    h.plane((0.160, 0, 0), (-1, 0, 0), k=0.02); h.plane((0.690, 0, 0), (1, 0, 0), k=0.01)
    b.plane((0.545, 0, 0), (-1, 0, 0), k=0.01)
    return tuple(filets(fini(v, k, vox, robe, limites=[(sombre, 0.22, fin)], doux=0.4, regul=0.08, nuance=0.16)) for v, k, vox, fin in ((h, 110, 0.0080, 0.050), (b, 110, 0.0060, 0.040)))


# ----------------------------------------------------------------------------- fouet
# Le bout part de côté : trop droit et si mince, le jeu le prendrait pour une caudale (PrepareNage) et les ailes ne battraient plus.
FIL = lisse([(0, -0.440, 0.182, 0.037), (0, -0.500, 0.160, 0.028), (0, -0.565, 0.125, 0.0210), (0, -0.660, 0.086, 0.0170), (-0.003, -0.780, 0.054, 0.0140), (-0.012, -0.900, 0.018, 0.0112),
             (-0.062, -1.005, -0.050, 0.0076), (-0.142, -1.090, -0.152, 0.0015)], 3)


def queue():
    """Racine en chair, soudée au corps ; au-delà le fouet est trop mince pour la soudure du jeu : matière dure, pliée par les mêmes os."""
    P = [tuple(p) for p in FIL]
    c = lambda t, j, p: mix(FOUET, DOS, 0.45 if j in (0, 1, 5) else 0.0) if j != 3 else ENCRE
    def tr(a, b, mat=DUR, k=1.0):
        q = [p[:3] + (p[3] * k,) for p in P if b - 1e-6 <= p[1] <= a + 1e-6]
        return boudin(q + [q[-1][:3] + (0.0,)] if b > -1.5 else q, c, n=6, axe=(0, 0, 1), mat=mat, nuance=0.0)
    y = [p[1] for p in P]
    pres = lambda v: min(y, key=lambda q: abs(q - v))
    a, b = pres(Q2[1]), pres(Q3[1])
    s1, s2, s3 = tr(0, pres(-0.60), ROBE), tr(a, b), tr(b, -2)
    s1.add(tr(pres(-0.532), a, k=1.03))
    # petit aileron couché au départ du fouet
    s1.add(boudin([(0, -0.430, 0.196, 0.024), (0, -0.485, 0.215, 0.027), (0, -0.530, 0.228, 0.018), (0, -0.556, 0.222, 0.002)], lambda t, j, p: ENCRE, n=5, plat=0.30, axe=(0, 0, 1), nuance=0.10))
    return s1, s2, s3


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    global OEIL
    q, n = crane().poser(OEIL)
    OEIL = tuple(q + 0.007 * n)          # les facettes du crâne débordent un peu de la surface lisse
    regard = a.pose("yeux", OEIL, yaw=16, roll=2)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, -0.02, 0.445)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("tete"):
        a.piece("tete", COU, [("Tete", tete(), COU, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.110, 0.270, 0.405))])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("avant"):
        h, b = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
