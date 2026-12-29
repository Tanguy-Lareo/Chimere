"""Cisaille : planeur à ailes de peau et double queue, d'après l'artwork 15 (rangée du haut, 3e). Repère commun : x gauche, y avant, z haut, sol z = 0.

Un bipède voûté, comme la roussette : ni membres avant ni oreilles, les ailes sont la pièce de dos. Bec en stylet, crête couchée en arrière, et
une queue fine qui se fend en deux lames (volets de la pièce de queue) : jointes au vol rapide, ouvertes en ciseaux à la menace.
Chaque aile a deux articulations : « Aile_L » à l'épaule, « Main_L » au poignet ; un seul doigt tend la voile entre la pointe et le flanc.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from avaleur import en_place
from blinde import sym_
from coureur import colore, dalle, fend, fut, souligne
from membrane import Voilure, endroit
from oiseau import Bouclier

A = "cisaille"

BLEU, BLEU_C, BLEU_S = srgb("#48616b"), srgb("#728c96"), srgb("#2b3d45")
CREME, CREME_C, CREME_S = srgb("#b3a98a"), srgb("#d2c9ab"), srgb("#857a5d")
OS, OS_C = srgb("#36464f"), srgb("#66808c")
TOILE, TOILE_S = srgb("#c07f59"), srgb("#744635")
ROUILLE, ROUILLE_S = srgb("#a4644c"), srgb("#6e3b2e")
NOIR, GUEULE = srgb("#141113"), srgb("#2a1517")

HANCHE, GENOU, CHEVILLE = (0.086, -0.120, 0.405), (0.086, 0.015, 0.250), (0.086, -0.050, 0.062)
COU, TETE, QUEUE, CORPS = (0, 0.125, 0.665), (0, 0.262, 0.935), (0, -0.215, 0.405), (0, 0, 0.540)
Q2, Q3 = (0, -0.400, 0.285), (0, -0.560, 0.200)
MACHOIRE = (0, 0.345, 0.930)
OEIL = (0.040, 0.352, 0.976)
CRETE = (0, 0.232, 0.985)
DOS = (0, 0.060, 0.690)
B_ = np.array((0, -0.60, -0.80))                       # l'axe du tronc, de l'épaule vers la croupe : les ailes s'étalent dans son plan
AILE, COUDE, MAIN = (0.080, 0.095, 0.680), (0.245, 0.062, 0.652), (0.500, 0.165, 0.768)


# ----------------------------------------------------------------------------- tronc
OCTO = [(1.0, 0.0), (0.72, 0.72), (0.0, 1.0), (-0.66, 0.80), (-1.0, 0.0), (-0.66, -0.80), (0.0, -1.0), (0.72, -0.72)]     # dos, épaule, flanc, poitrail, bréchet, et retour


def _tronc(axe, tailles, col, n=0.10, L=0.085):
    return filets(fend(colore(fut(axe, OCTO, tailles, (0, -0.8, 0.6)), 8, col, n), L))


def peau(j, ce, n):
    """Dos et flancs bleus, bande de ventre crème qui se rétrécit vers la queue."""
    k = j if j < 4 else 7 - j                                                                            # 0 dos … 3 bréchet
    if k == 3:
        return mix(CREME, CREME_C, 0.55 + 0.4 * _alea(ce, 4))
    c = BLEU_C if k == 0 else BLEU if k == 1 else mix(BLEU_S, BLEU, 0.45)
    return mix(c, BLEU_C, 0.18 * _alea(ce, 7) + 0.08)


def corps():
    axe = [(0, 0.150, 0.705), (0, 0.105, 0.655), (0, 0.040, 0.592), (0, -0.050, 0.515), (0, -0.140, 0.450), (0, -0.215, 0.405), (0, -0.262, 0.374)]
    t = [(0.058, 0.066), (0.092, 0.112), (0.112, 0.126), (0.098, 0.106), (0.072, 0.080), (0.048, 0.050), (0.030, 0.030)]
    return _tronc(axe, t, lambda i, j, n, ce: peau(j, ce, n), L=0.070)


def cou():
    """Cou en S : il part du poitrail, recule, puis porte la tête en avant."""
    axe = [(0, 0.070, 0.610), (0, 0.125, 0.665), (0, 0.178, 0.735), (0, 0.196, 0.808), (0, 0.206, 0.876), (0, 0.250, 0.935), (0, 0.290, 0.955)]
    t = [(0.070, 0.074), (0.072, 0.078), (0.050, 0.052), (0.040, 0.038), (0.038, 0.034), (0.038, 0.036), (0.022, 0.022)]
    return _tronc(axe, t, lambda i, j, n, ce: peau(j, ce, n), L=0.060)


# ----------------------------------------------------------------------------- tête
#   y, dessus, arête, tempe, babine dehors, babine dedans, dessous
CRANE = [(0.215, 0.972, (0.016, 0.966), (0.026, 0.948), (0.026, 0.922), (0.014, 0.906), 0.902), (0.262, 1.000, (0.026, 0.992), (0.042, 0.966), (0.044, 0.928), (0.026, 0.900), 0.894),
         (0.318, 1.012, (0.029, 1.003), (0.049, 0.976), (0.051, 0.938), (0.036, 0.916), 0.912), (0.372, 1.005, (0.025, 0.996), (0.041, 0.972), (0.045, 0.942), (0.036, 0.926), 0.928),
         (0.440, 0.985, (0.017, 0.977), (0.029, 0.958), (0.034, 0.934), (0.027, 0.923), 0.926), (0.530, 0.956, (0.010, 0.950), (0.018, 0.936), (0.023, 0.918), (0.017, 0.910), 0.912),
         (0.630, 0.920, (0.005, 0.916), (0.010, 0.908), (0.013, 0.896), (0.009, 0.891), 0.892), (0.715, 0.884, (0.001, 0.883), (0.003, 0.880), (0.004, 0.876), (0.003, 0.874), 0.874)]


def _ring(T):
    return [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]


def tete():
    secs = _ring(CRANE); n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i >= 3 and k >= 4:
            return GUEULE
        c = mix(CREME, CREME_C, (0.85, 0.45, 0.20, 0.05, 0.0)[k])
        c = mix(c, ROUILLE, 0.55 * pas(0.44, 0.30, ce.y)) if k == 0 else c                                   # la rouille de la crête coule sur le front
        if i <= 1:
            c = mix(c, mix(BLEU, BLEU_C, 0.3), pas(0.300, 0.235, ce.y + (0.03 if k == 0 else 0)) if k < 4 else 0.3)
        return mix(c, CREME_S, 0.30 * pas(0.55, 0.70, ce.y))
    m = filets(fend(colore(cage(secs), n, col, 0.08), 0.090))
    # l'arcade : une lame qui descend sur l'œil et durcit le regard ; un trait noir de l'œil vers le bec
    P = dict(A=(0.026, 0.300, 1.006), B=(0.046, 0.298, 0.984), C=(0.057, 0.352, 0.989), D=(0.040, 0.420, 0.972), E=(0.024, 0.400, 0.992), M=(0.046, 0.350, 1.000))
    g = souligne(dalle(P, [("A B M", 0.4), ("B C M", 0.7), ("C D M", 0.8), ("D E M", 0.6), ("E A M", 0.5)], lambda p: p - np.array((0.020, 0, 0.010)), lambda t, nn, ce: mix(CREME_S, CREME_C, t), CREME_S, DUR), large=0.0018)
    g.add(lisere([(0.041, 0.372, 0.966), (0.0335, 0.410, 0.957), (0.028, 0.452, 0.948)], [0.0050, 0.0042, 0.0008], NOIR, n=4))
    return m.add(g.both())


def crete():
    """Crête : deux éclats de rouille couchés l'un sur l'autre, qui prolongent le front en arrière."""
    def eclat(axe, col, k):
        secs = []
        for y, z, w, h in axe:
            secs.append([(0, y, z + h), (w, y, z + 0.15 * h), (w * 0.72, y, z - 0.55 * h), (0, y, z - h), (-w * 0.72, y, z - 0.55 * h), (-w, y, z + 0.15 * h)])
        m = cage(secs, DUR)
        return souligne(colore(m, 6, lambda i, j, n, ce: mix(col, CREME, 0.45 * pas(0.30, 0.42, ce.y)) if j in (0, 5) else mix(col, ROUILLE_S, 0.35 if j in (1, 4) else 0.75), 0.10), large=0.0026, eclat=0.45)
    long_ = eclat([(0.455, 0.978, 0.006, 0.006), (0.380, 1.000, 0.020, 0.013), (0.300, 1.018, 0.031, 0.022), (0.200, 1.038, 0.034, 0.026), (0.090, 1.046, 0.024, 0.021), (-0.010, 1.032, 0.012, 0.011), (-0.070, 1.012, 0.001, 0.001)], ROUILLE, 0)
    haut_ = eclat([(0.400, 1.006, 0.004, 0.004), (0.330, 1.032, 0.012, 0.014), (0.240, 1.064, 0.015, 0.018), (0.150, 1.088, 0.009, 0.012), (0.085, 1.098, 0.001, 0.001)], mix(ROUILLE, CREME, 0.18), 1)
    return long_.add(haut_)


def bouche():
    T = [(0.300, 0.918, (0.018, 0.920), (0.034, 0.924), (0.026, 0.902), 0.898), (0.350, 0.928, (0.024, 0.930), (0.042, 0.934), (0.030, 0.898), 0.890), (0.440, 0.918, (0.017, 0.920), (0.030, 0.925), (0.020, 0.898), 0.893),
         (0.530, 0.904, (0.011, 0.906), (0.020, 0.910), (0.013, 0.890), 0.886), (0.630, 0.885, (0.005, 0.887), (0.011, 0.890), (0.007, 0.877), 0.874), (0.700, 0.868, (0.001, 0.869), (0.003, 0.871), (0.002, 0.866), 0.865)]
    secs = _ring(T); n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        return GUEULE if k <= 1 and i >= 1 else mix(mix(CREME, CREME_S, 0.35 if k == 2 else 0.75), BLEU, 0.4 * pas(0.36, 0.31, ce.y))
    m = filets(colore(cage(secs), n, col, 0.08))
    # langue : un dard mince
    return m.add(lisere([(0, 0.370, 0.922), (0, 0.470, 0.920), (0, 0.560, 0.908)], [0.009, 0.006, 0.001], srgb("#6e2f2c"), sx=1.3))


def yeux():
    """Amande presque noire, un seul éclat."""
    dehors_ = [(0.0230, -0.0065), (0.0135, 0.0060), (0.0010, 0.0100), (-0.0120, 0.0090), (-0.0200, 0.0030), (-0.0130, -0.0080), (-0.0010, -0.0120), (0.0120, -0.0125)]
    dedans = [(0.0185, -0.0055), (0.0110, 0.0030), (0.0005, 0.0060), (-0.0095, 0.0052), (-0.0155, 0.0015), (-0.0100, -0.0055), (-0.0010, -0.0085), (0.0095, -0.0090)]
    return oeil_amande(0.0150, srgb("#3a2a20"), srgb("#171013"), dehors_, dedans, NOIR, reflet=0.16, pupille=0.66, galbe=7.0)


# ----------------------------------------------------------------------------- pattes
def arriere():
    H_, G_, C_ = (np.array(q) for q in (HANCHE, GENOU, CHEVILLE))
    P6 = [(1, 0), (0.45, 0.9), (-0.6, 0.8), (-1, 0), (-0.6, -0.8), (0.45, -0.9)]
    haut = filets(fend(colore(fut([tuple(H_ + (-0.022, -0.030, 0.050)), tuple(H_), tuple(H_ * 0.55 + G_ * 0.45), tuple(G_ + (0, 0.004, 0.006)), tuple(G_ + (0, 0.006, -0.018))], P6,
                                  [(0.040, 0.030), (0.074, 0.050), (0.062, 0.042), (0.032, 0.027), (0.016, 0.014)], (0, 1, 0.4)), 6,
                              lambda i, j, n, ce: mix(BLEU, BLEU_C, 0.45) if j in (0, 5) else mix(BLEU_S, BLEU, 0.55 + 0.3 * _alea(ce, 3)), 0.10), 0.075))
    bas = filets(colore(fut([tuple(G_ + (0, 0.000, 0.016)), tuple(G_ + (0, -0.002, -0.010)), tuple(G_ * 0.55 + C_ * 0.45 + (0, -0.010, 0)), tuple(C_ + (0, 0, 0.018)), tuple(C_ + (0, 0.004, -0.012))], P6,
                            [(0.020, 0.018), (0.030, 0.025), (0.021, 0.017), (0.016, 0.014), (0.012, 0.012)], (0, 1, 0.3)), 6,
                        lambda i, j, n, ce: mix(mix(BLEU_S, OS, 0.5), OS_C, 0.35 if j in (0, 5) else 0.0), 0.10))
    g, (x, y, _) = Geo(), C_
    ton = lambda t, j, p: mix(OS, OS_C, 0.40 if j in (0, 1) else 0.05)
    g.add(boudin([(x, y, 0.082, 0.0150), (x, y + 0.004, 0.050, 0.0195), (x, y + 0.012, 0.024, 0.0205), (x, y + 0.018, 0.008, 0.0120)], ton, n=6, axe=(0, 1, 0), nuance=0.10))
    for a, L, r in ((-32, 0.088, 0.0110), (2, 0.106, 0.0118), (36, 0.086, 0.0110), (180, 0.052, 0.0100)):
        u = np.array((math.sin(math.radians(a)), math.cos(math.radians(a)))); o = np.array((x, y + 0.010)); q = lambda s, z: tuple(o + u * s) + (z,)
        g.add(boudin([q(0.004, 0.024) + (r,), q(0.50 * L, 0.030) + (r * 0.80,), q(L, 0.017) + (r * 0.85,)], ton, n=5, axe=(0, 0, 1), nuance=0.10))
        g.add(griffe(q(L - 0.004, 0.019), q(L + 0.042, 0.001), r * 0.95, col=CREME_S, pointe=CREME_C, haut=(0, 0, 1)))
    return haut, bas, g


# ----------------------------------------------------------------------------- queue
def lame():
    """Lame gauche de la queue : une feuille de corne, renflée au tiers, à fil clair. Rend la lame, sa charnière, sa pointe au repos et ouverte."""
    o = np.array((0.010, -0.598, 0.180)); d = _unit(np.array((0.30, -0.86, -0.16))); v = np.array((0.0, -0.18, 0.98)); c = _unit(np.cross(d, v)); c = c if c[0] > 0 else -c; v = np.cross(c, d); v = v if v[2] > 0 else -v
    T = [(0.0, 0.012, 0.012, 0.0), (0.12, 0.019, 0.017, 0.004), (0.30, 0.052, 0.046, 0.016), (0.44, 0.068, 0.050, 0.030), (0.66, 0.050, 0.034, 0.030), (0.86, 0.026, 0.016, 0.008), (1.0, 0.001, 0.001, -0.030)]
    L, P, F = 0.560, {}, []
    for i, (t, a, b, w) in enumerate(T):
        p = o + d * L * t + c * w
        P.update({"a%d" % i: p + c * a, "n%d" % i: p + v * (0.013 * (1 - t) + 0.004), "b%d" % i: p - c * b})
        if i:
            F += [("a%d n%d n%d a%d" % (i - 1, i - 1, i, i), 0.85), ("n%d b%d b%d n%d" % (i - 1, i - 1, i, i), 0.35)]
    base = lambda p: p - v * 0.012 * (1 - 0.8 * min(1, np.linalg.norm(p - o) / L))
    g = souligne(dalle({k: tuple(p) for k, p in P.items()}, F, base, lambda t, n, ce: mix(mix(CREME, CREME_C, t), BLEU_S, 0.55 * pas(0.14, 0.0, np.linalg.norm(np.array(ce) - o))), CREME_S, DUR), large=0.0030, eclat=0.50, seuil=12)
    ouvert = _unit(np.array((0.94, -0.40, 0.10)))
    return g, tuple(o), tuple(o + d * L), tuple(o + ouvert * L), tuple(o + _unit(np.array((0.05, -0.97, -0.20))) * L)


def queue():
    P = [np.array(p) for p in ((0, -0.150, 0.445), QUEUE, (0, -0.310, 0.340), Q2, (0, -0.480, 0.240), Q3, (0, -0.618, 0.172))]
    r = [0.036, 0.046, 0.033, 0.025, 0.020, 0.018, 0.017]
    sur = lambda a, b: [tuple(P[k]) for k in range(a, b + 1)]
    ton = lambda i, j, n, ce: mix(peau(j, ce, n), CREME, 0.75 * pas(-0.42, -0.60, ce.y))
    seg = lambda pts, t: _tronc(pts, [(q, q * 1.02) for q in t], ton, L=0.080)
    s1 = seg(sur(0, 3) + [tuple(P[3] + (P[4] - P[3]) * 0.22)], [r[0], r[1], r[2], r[3], r[3] * 0.72])
    s2 = seg([tuple(P[3] + (P[2] - P[3]) * 0.22)] + sur(3, 5) + [tuple(P[5] + (P[6] - P[5]) * 0.3)], [r[3] * 0.80, r[3] * 0.98, r[4], r[5], r[5] * 0.7])
    s3 = seg([tuple(P[5] + (P[4] - P[5]) * 0.25)] + sur(5, 6) + [(0, -0.640, 0.165)], [r[5] * 0.8, r[5] * 0.98, r[6] * 1.15, 0.006])
    return s1, s2, s3


# ----------------------------------------------------------------------------- ailes
_p = lambda o, b, h=0.0: tuple(np.array(MAIN) + np.array((o, 0, 0)) + B_ * b + np.array((0, 0.80, -0.60)) * h)
F1 = [MAIN, _p(0.170, -0.012, 0.012), _p(0.345, 0.045, 0.006), _p(0.492, 0.160, -0.020)]
F2 = [MAIN, _p(0.052, 0.130, 0.012), _p(0.090, 0.270, 0.010), _p(0.105, 0.430, -0.012)]
FLANC = [MAIN, (0.372, 0.110, 0.708), COUDE, (0.140, 0.034, 0.612), (0.082, -0.050, 0.532), (0.058, -0.150, 0.446), (0.060, -0.225, 0.372)]
DEVANT = [(0.080, 0.128, 0.705), (0.215, 0.125, 0.700), (0.370, 0.150, 0.738), MAIN]

CONTOUR = dict(avant=((0.10, 0.110), (-0.02, 0.070), (-0.075, -0.04), (-0.06, -0.17), (0.05, -0.285)), haut=((0.10, 0.110), (0.36, 0.095), (0.68, 0.020), (0.97, -0.110)),
               bas=((0.05, -0.285), (0.34, -0.335), (0.66, -0.300), (1.0, -0.170)), bout=((0.97, -0.110), (0.995, -0.140), (1.0, -0.170)))
REPLI = Voilure(Bouclier(0.44, bombe=0.20, rentre=(0.10, 0.06), **CONTOUR), {
    "F1": [(0, 0.02, 0.82), (0.30, 0.28, 0.93), (0.65, 0.67, 0.90), (1, 1.06, 0.58)],
    "F2": [(0, 0.02, 0.82), (0.30, 0.26, 0.60), (0.65, 0.58, 0.52), (1, 0.92, 0.30)],
    "flanc": [(0, 0.02, 0.82), (0.18, 0.13, 0.55), (0.40, 0.31, 0.20), (0.62, 0.45, 0.08), (1, 0.66, 0.02)],
    "devant": [(0, 0.02, 0.82), (0.5, -0.01, 0.55), (1, 0.05, 0.32)],
    "coude": [(0, 0.02, 0.82), (0.55, 0.31, 0.18), (1, 0.07, 0.30)],
    "bras": [(0, 0.06, 0.34), (0.5, 0.18, 0.24), (1, 0.32, 0.16)],
    "avant-bras": [(0, 0.32, 0.14), (0.5, 0.17, 0.48), (0.92, 0.02, 0.83), (1, 0.00, 0.88)]}, ech=1.0)


def _le_long(P, u):
    P = np.asarray(P, float); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    return np.array([np.interp(u * l[-1], l, P[:, k]) for k in range(3)])


def toile(A_, C_, feston, creux, nu, nv, noms, graine=0, sombre=0.0, etage=0.0, plis=2):
    """Membrane tendue de la ligne A_ à la ligne C_, deux nappes à grands éclats cousues au bord ; orange au milieu, brune contre les os.

    Dans l'épaisseur des lignes, les éclats dessinent les nervures en étoile de l'artwork."""
    g, rng = Geo(), np.random.default_rng(graine)
    A_, C_ = lisse(A_, 3), lisse(C_, 3)
    nrm = _unit(np.cross(_le_long(A_, 0.9) - A_[0], _le_long(C_, 0.9) - C_[0]))
    s = REPLI.sens(*noms, nrm[1] < 0); nrm = -nrm if nrm[1] < 0 else nrm
    R = []
    for i in range(nu + 1):
        R.append([])
        for j in range(nv + 1):
            dedans = 0 < i < nu and 0 < j < nv
            v = (j + (rng.uniform(-0.30, 0.30) if dedans else 0)) / nv
            u = 0.03 + 0.97 * ((i + (rng.uniform(-0.28, 0.28) if dedans else 0)) / nu) ** 0.9 * (1 - feston * math.sin(math.pi * v) ** 0.70)
            q = _le_long(A_, u) * (1 - v) + _le_long(C_, u) * v
            R[-1].append((q - nrm * (creux * math.sin(math.pi * v) * u), u, v))
    bord, ids = (lambda i, j: i in (0, nu) or j in (0, nv)), None
    for cote in (1, -1):
        ids = [[ids[i][j] if ids and bord(i, j) else g.vert(q[0] + nrm * (0 if bord(i, j) else 0.0022 * cote), TOILE) for j, q in enumerate(r)] for i, r in enumerate(R)]
        g.pli.update({ids[i][j]: REPLI.toile(*noms, q[1], q[2], 0 if bord(i, j) else cote * s, feston, plis, etage) for i, r in enumerate(R) for j, q in enumerate(r)})
        for i in range(nu):
            for j in range(nv):
                q = ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))
                for k, tri in enumerate(((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + j + graine) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3]))):
                    u, v = (sum(R[a][b][w] for a, b in tri) / 3 for w in (1, 2))
                    c = mix(TOILE_S, TOILE, pas(0.0, 0.17, min(v, 1 - v) * u) * (0.55 + 0.45 * pas(0.20, 0.65, u)))
                    c = mix(mix(c, TOILE_S, sombre), mix(TOILE_S, BLEU_S, 0.35), 0.12 if cote < 0 else 0.0)
                    e = 1 + 0.11 * math.sin(12.9 * i + 7.7 * j + 3.1 * k + 4.7 * graine)
                    t = [ids[a][b] for a, b in tri]
                    va, vb, vc = (g.v[x] for x in t)
                    if (vb - va).cross(vc - va).dot(Vector(nrm)) * cote < 0:
                        t = [t[0], t[2], t[1]]
                    g.fc[len(g.f)] = tuple(min(1.0, x * e) for x in c); g.face(t, ROBE)
    return g


def aile():
    os_ = lambda t, j, p: mix(OS, OS_C, 0.80 if j in (0, 1) else 0.05)
    chair = lambda t, j, p: mix(BLEU_S, BLEU, 0.6) if j not in (0, 1) else mix(BLEU, BLEU_C, 0.6)
    bras, main = Geo(), Geo()

    def pose(g, o, n, nom, **k):
        i0 = len(g.v); g.add(o); REPLI.tube(g, i0, n, lambda t: REPLI.en(nom, t), dehors=True, **k)

    def doigt(P, r0, r1):
        L = lisse(P, 2); k = len(L) - 1
        return boudin([tuple(p) + ((r0 + (r1 - r0) * (i / k) ** 0.8) * (1.18 if i in (2, 4) else 1.0),) for i, p in enumerate(L)], os_, n=5, axe=(0, 1, 0), mat=ROBE, nuance=0.12)
    pose(bras, boudin([(0.030, 0.062, 0.640, 0.054), AILE + (0.052,), (0.170, 0.078, 0.668, 0.040), COUDE + (0.029,), (0.266, 0.066, 0.658, 0.002)], chair, n=7, axe=(0, 0, 1), mat=ROBE, nuance=0.12), 7, "bras",
         etage=lambda t: 0.004 - 0.16 * max(0.0, 1 - t / 0.55) ** 1.5, gros=lambda t: 0.55 + 0.45 * min(1.0, t / 0.5))
    pose(bras, boudin([(0.228, 0.056, 0.645, 0.012), (0.250, 0.064, 0.656, 0.0290), (0.330, 0.098, 0.694, 0.0250), (0.420, 0.132, 0.732, 0.0180), MAIN + (0.0210,), (0.516, 0.172, 0.776, 0.004)], chair, n=7, axe=(0, 1, 0), mat=ROBE, nuance=0.12), 7, "avant-bras", etage=0.022)
    bras.add(toile(DEVANT[::-1], [MAIN, (0.372, 0.110, 0.708), COUDE, (0.170, 0.078, 0.668), AILE], 0.0, 0.010, 4, 3, ("devant", "coude"), graine=2, sombre=0.6, etage=-0.012, plis=0))
    bras.add(toile(F2, FLANC, 0.33, 0.040, 6, 8, ("F2", "flanc"), graine=5, etage=-0.004))
    for P, r, nom in ((F1, (0.0190, 0.0030), "F1"), (F2, (0.0145, 0.0026), "F2")):
        pose(main, doigt(P, *r), 5, nom, gros=1.15, plat=1.0)
    main.add(toile(F1, F2, 0.26, 0.034, 6, 7, ("F1", "F2"), graine=11))
    i0 = len(main.v)                                                                                    # l'ongle clair du poignet
    o = lambda dx, dy, dz, r: (MAIN[0] + dx, MAIN[1] + dy, MAIN[2] + dz, r)
    main.add(boudin([o(-0.004, 0, 0, 0.013), o(-0.002, 0.012, 0.022, 0.0100), o(0, 0.018, 0.032, 0.0085)], os_, n=5, axe=(0, 1, 0), mat=ROBE, nuance=0.1))
    main.add(boudin(lisse([o(0, 0.016, 0.030, 0.0088), o(0.002, 0.026, 0.048, 0.0072), o(0.004, 0.044, 0.054, 0.0045), o(0.005, 0.060, 0.044, 0.0004)], 2), lambda t, j, p: mix(CREME, CREME_C, t), n=5, axe=(1, 0, 0), nuance=0.05))
    REPLI.rigide(main, i0, MAIN, (0.02, 0.84), 0.025)
    for g, dit in ((bras, "bras"), (main, "main")):
        endroit(g, A + " " + dit)
    return bras, main


def dos():
    """Garrot en selle : trois plaques de cuir bleu qui recouvrent l'attache des ailes."""
    axe = [(0, 0.118, 0.735), (0, 0.075, 0.728), (0, 0.005, 0.690), (0, -0.075, 0.622), (0, -0.140, 0.560)]
    m = fut(axe, [(1, 0), (0.55, 0.62), (-0.35, 1.0), (-1.0, 0.5), (-1.0, -0.5), (-0.35, -1.0), (0.55, -0.62)], [(0.012, 0.030), (0.030, 0.090), (0.034, 0.096), (0.026, 0.070), (0.006, 0.012)], (0, -0.7, 0.7))
    return filets(colore(m, 7, lambda i, j, n, ce: mix(BLEU, BLEU_C, 0.85 if j in (0, 6) else 0.35), 0.10))


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=16, roll=-6)
    veut = lambda t: not seulement or t in seulement
    m_ = lambda p: (-p[0], p[1], p[2])
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.100, 0.110, 0.600)), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if veut("tete") or veut("cornes") else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.040, 0.262, 0.980))])
    if veut("cornes"):
        en_place(a, "cornes", [("Corne", crete(), CRETE, None)], [], t, CRETE, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.045, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue(); g, o, f, v, w = lame()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2"), ("Volet1", g, o, "Seg3"), ("Volet2", g.mirrored(), m_(o), "Seg3")],
                [("Ferme1", f, "Volet1"), ("Ouvert1", v, "Volet1"), ("Couche1", w, "Volet1"), ("Ferme2", m_(f), "Volet2"), ("Ouvert2", m_(v), "Volet2"), ("Couche2", m_(w), "Volet2")])
    if veut("dos"):
        b, m = aile()
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", b, AILE, None), ("Main_L", m, MAIN, "Aile_L"), ("Aile_R", b.mirrored(), m_(AILE), None), ("Main_R", m.mirrored(), m_(MAIN), "Aile_R")])
    return a


def pieces():
    return animal().pieces
