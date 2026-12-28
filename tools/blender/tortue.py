"""Tortue verte marine : modèle définitif, d'après l'artwork 13 (en haut à droite). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (-55°, 1 m = 360 px) : carapace de y -0,58 à 0,56, dôme à 0,93, bord entre 0,55 et 0,77
(l'avant est relevé), bec (0,95 ; 0,72), bouts des battoirs avant (±0,75 ; 0,17 ; 0,08), arrière (±0,35 ; -0,58 ; 0,32).
La carapace est faite d'écus dessinés un par un (vertébraux, costaux, marginaux) et posés sur le dôme ; les écailles de la tête et des
battoirs sont des plaques sombres posées sur une peau crème, qui fait les joints. Rien de cela n'est soudé : le bord reste net.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea

A = "tortue"

NOIR = srgb("#17130f")
OLIVE = srgb("#53573a")
OLIVE_SOMBRE = srgb("#35392c")
ARDOISE = srgb("#4a4f49")
JAUNE = srgb("#7d7040")
BRUN = srgb("#5a4431")
ROUX = srgb("#6b4c38")
OCRE = srgb("#8a6c38")
FILET = srgb("#b9ab8c")
CREME = srgb("#ada07a")
CREME_O = srgb("#7d725a")
PEAU = srgb("#8d7f61")
PLI = srgb("#4b3d2e")
ECAILLE = srgb("#3c3f36")
BEC = srgb("#ab9258")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.440, 0.610), (0, 0.600, 0.715), (0, -0.440, 0.535), (0, 0, 0.62), (0, -0.050, 0.905)
EPAULE, COUDE = (0.210, 0.370, 0.565), (0.490, 0.370, 0.355)
HANCHE, GENOU = (0.150, -0.330, 0.530), (0.275, -0.430, 0.440)
MACHOIRE = (0, 0.745, 0.678)
Q2, Q3 = (0, -0.520, 0.530), (0, -0.590, 0.520)
OEIL = (0.104, 0.846, 0.803)
OREILLE = (0.080, 0.680, 0.840)


def _c(*pts):
    x, y = zip(*pts)
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


def _av(y):
    """Museau ramassé : tout ce qui est devant l'œil est resserré."""
    return y if y < 0.85 else 0.85 + (y - 0.85) * 0.86


def _m(*pts):
    return _c(*((_av(y), v) for y, v in pts))


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(21 * p[1] + 14 * p[2] + a) * math.cos(17 * p[2] - 15 * x + 2.1 * a) + math.sin(37 * p[1] - 29 * p[2] + 3.3 * a + 21 * x))


# ----------------------------------------------------------------------------- carapace : un dôme sur un pourtour en cœur
_larg = _c((-0.585, 0.0), (-0.560, 0.045), (-0.50, 0.135), (-0.40, 0.240), (-0.25, 0.335), (-0.05, 0.400), (0.15, 0.418), (0.30, 0.395), (0.42, 0.330), (0.50, 0.240), (0.545, 0.135), (0.565, 0.0))
_rive = _c((-0.585, 0.580), (-0.45, 0.558), (-0.20, 0.555), (0.05, 0.568), (0.20, 0.592), (0.33, 0.632), (0.44, 0.685), (0.52, 0.735), (0.565, 0.768))
_CY = 0.08
_ANN = 0.905     # rayon relatif du joint entre écus costaux et marginaux
_ang = np.linspace(0, math.pi, 400)


def _rayons():
    """Distance du centre au pourtour, selon la direction (0 = vers l'avant)."""
    ys = np.linspace(-0.585, 0.565, 1200)
    xs = np.array([_larg(y) for y in ys])
    t = np.arctan2(xs, ys - _CY)
    o = np.argsort(t)
    return np.interp(_ang, t[o], np.hypot(xs, ys - _CY)[o])


_R = _rayons()


def rayon(x, y):
    return float(np.interp(math.atan2(abs(x), y - _CY), _ang, _R))


def dome(x, y, h=0.0):
    """Point de la carapace au-dessus de (x, y), décollé de h."""
    d = math.hypot(x, y - _CY)
    R = rayon(x, y)
    r = min(1.0, d / R)
    k = R / max(d, 1e-6)
    bord = _rive(_CY + (y - _CY) * k) if d > 1e-6 else 0.63
    return np.array((x, y, bord * r + 0.605 * (1 - r) + (0.318 + h) * (1 - r ** 2.1) ** 0.78 + h * r))


def anneau(t, r):
    """Point du plan à la direction t (0 avant, 1 arrière) et au rayon relatif r."""
    a = t * math.pi
    R = float(np.interp(a, _ang, _R)) * r
    return (R * math.sin(a), _CY + R * math.cos(a))


def _t_de_y(y, r=_ANN):
    ts = np.linspace(0, 1, 400)
    return float(ts[np.argmin([abs(anneau(t, r)[1] - y) for t in ts])])


def _teinte_ecu(j, graine, calme, bas=0.0):
    """Rayons peints de l'écu : chaque secteur a sa teinte, comme de la corne striée."""
    a, b = _alea((j * 0.713, graine * 0.37, 0.11), graine), _alea((graine * 0.61, 0.3, 0.7), 2)
    a *= 0.45 if calme else 1.0
    c = mix(OLIVE, ARDOISE, 0.45 + 0.35 * b)                                 # ton de l'écu, puis variation de chaque rayon
    c = mix(c, OLIVE_SOMBRE, 0.9 * pas(0.25, -0.45, a))
    c = mix(c, JAUNE, 0.62 * pas(0.25, 0.75, a))
    return mix(c, ROUX, bas)


def ecu(contour, graine, bas=0.0, bombe=0.007, joint=0.0043, pas_=0.075, rive=False):
    """Un écu : liseré clair, puis deux couronnes de facettes rayonnantes. contour : (x, y) du plan, dans l'ordre."""
    C = []
    for a, b in zip(contour, contour[1:] + contour[:1]):
        a, b = np.array(a, float), np.array(b, float)
        n = max(1, int(round(np.linalg.norm(b - a) / pas_)))
        C += [a + (b - a) * i / n for i in range(n)]
    n, c = len(C), sum(C) / len(C)
    # couronne intérieure : décalée d'une largeur de joint, mesurée en travers du bord
    I = []
    for i, p in enumerate(C):
        t = C[(i + 1) % n] - C[i - 1]
        no = np.array((-t[1], t[0])) / max(1e-9, np.linalg.norm(t))
        no = no if no @ (c - p) > 0 else -no
        I.append(p + no * joint)
    M = [c + (p - c) * 0.50 for p in C]
    g = Geo()
    ext = [rive and math.hypot(q[0], q[1] - _CY) > 0.985 * rayon(*q) for q in C]       # bord libre de la carapace : ocre, sans liseré clair
    P = [[dome(*q, 0.0) for q in C], [dome(*q, 0.0022) for q in I], [dome(*q, bombe) for q in M]]
    v = [[g.vert(p, FILET) for p in r] for r in P]
    o = g.vert(dome(*c, bombe * 1.15), FILET)

    def f(ids, col):
        p, q, r = (g.v[i] for i in ids)
        if (q - p).cross(r - p).z < 0:
            ids = (ids[0], ids[2], ids[1])
        g.fc[len(g.f)] = [tuple(min(1.0, x) for x in col[:3]) + (0.5,)] * 3
        g.face(ids, POIL)
    for i in range(n):
        j = (i + 1) % n
        e = lambda k: 1 + 0.10 * _alea((i * 0.31, k * 0.17, graine * 0.05), 5)
        clair = tuple(x * e(9) for x in (OCRE if ext[i] and ext[j] else FILET))
        or_ = 0.18 if ext[i] and ext[j] else 0.0
        m_ = (C[i] + C[j]) / 2                                 # le pied des écus, vers le bord, tire sur le roux
        b_ = bas + (0 if rive else 0.34 * pas(0.76, 0.93, math.hypot(m_[0], m_[1] - _CY) / rayon(*m_)))
        f((v[0][i], v[0][j], v[1][j]), clair); f((v[0][i], v[1][j], v[1][i]), clair)
        f((v[1][i], v[1][j], v[2][j]), tuple(x * e(1) for x in mix(_teinte_ecu(i // 2 * 2, graine, rive, b_), OCRE, or_)))
        f((v[1][i], v[2][j], v[2][i]), tuple(x * e(2) for x in mix(_teinte_ecu(i, graine, rive, b_ * 0.8), OCRE, or_ * 0.8)))
        f((v[2][i], v[2][j], o), tuple(x * e(3) * 0.99 for x in _teinte_ecu(i // 2 * 2 + 0.5, graine, rive, bas * 0.5)))
    return g


def marginal(t0, t1, graine):
    """Écu du bord : dessus ardoise et roux, tranche ocre en surplomb, dessous sombre."""
    g = ecu([anneau(t0, _ANN), anneau((t0 + t1) / 2, _ANN), anneau(t1, _ANN), anneau(t1, 1.0), anneau((t0 + t1) / 2, 1.0), anneau(t0, 1.0)], graine, bas=0.70 if t0 < 0.35 else 0.12, bombe=0.004, pas_=0.5, rive=True, joint=0.0034)
    ts = [t0, (t0 + t1) / 2, t1]
    haut = [dome(*anneau(t, 1.0)) for t in ts]
    lev = [np.array((*anneau(t, 0.985), h[2] - 0.026)) for t, h in zip(ts, haut)]
    des = [np.array((*anneau(t, 0.80), h[2] - 0.020)) for t, h in zip(ts, haut)]
    # sommets partagés avec l'écu : l'export oriente les faces par pièce d'un seul tenant, un triangle isolé partirait à l'envers
    rangs = [[5, 4, 3], [g.vert(tuple(p), OCRE) for p in lev], [g.vert(tuple(p), OCRE) for p in des]]
    for a, b, col in zip(rangs, rangs[1:], (OCRE, mix(PLI, OCRE, 0.25))):
        for i in range(2):
            for q in ((a[i], b[i], b[i + 1]), (a[i], b[i + 1], a[i + 1])):
                g.fc[len(g.f)] = [tuple(mix(col, FILET, 0.10 * i)[:3]) + (0.5,)] * 3
                g.face(q, POIL)
    return g


def carapace():
    g = Geo()
    # vertébraux : (y arrière, y avant, demi-largeur au joint arrière, au milieu, au joint avant)
    av, ar = anneau(0.115, _ANN), anneau(0.930, _ANN)
    m = lambda q: (-q[0], q[1])
    s = [(0.075, 0.195), (0.085, 0.045), (0.080, -0.120), (0.068, -0.310)]
    l = [(0.165, 0.330), (0.185, 0.125), (0.175, -0.040), (0.145, -0.205)]
    sym = lambda pts: pts + [m(q) for q in reversed(pts)]
    g.add(ecu(sym([(0.045, anneau(0.04, _ANN)[1]), av, l[0], s[0]]), 11))
    for i in range(3):
        g.add(ecu(sym([s[i], l[i + 1], s[i + 1]]), 12 + i))
    g.add(ecu(sym([s[3], ar]), 16))
    # costaux
    T = [_t_de_y(y) for y in (0.400, 0.130, -0.065, -0.235)]
    t0, t9 = 0.115, 0.930
    arc = lambda a, b: [anneau(a + (b - a) * i / 3, _ANN) for i in range(4)]
    demi = Geo()
    demi.add(ecu([l[0]] + arc(t0, T[0]), 21))
    for i, k in enumerate((23, 24, 29)):
        demi.add(ecu([l[i + 1], s[i], l[i]] + arc(T[i], T[i + 1]), k))
    demi.add(ecu([s[3], l[3]] + arc(T[3], t9), 27))
    # marginaux
    bornes = [0.060, 0.165, 0.270, 0.372, 0.475, 0.580, 0.690, 0.800, 0.905, 1.0]
    for i, (a, b) in enumerate(zip(bornes, bornes[1:])):
        demi.add(marginal(a, b, 40 + i))
    g.add(demi.both())
    n = marginal(0.0, 0.060, 60)
    g.add(n.both())
    return g


# ----------------------------------------------------------------------------- tronc : ce qu'on voit sous la carapace
_bas = _c((-0.62, 0.550), (-0.52, 0.522), (-0.40, 0.480), (-0.25, 0.440), (-0.05, 0.415), (0.15, 0.408), (0.30, 0.420), (0.42, 0.452), (0.50, 0.500), (0.56, 0.560), (0.65, 0.60))


def tronc():
    toit = lambda y: dome(0, float(np.clip(y, -0.57, 0.55)))[2] - 0.035
    flanc = lambda y: max(0.03, _larg(float(np.clip(y, -0.58, 0.56))) * 0.80)
    v = fuseau(toit, _bas, flanc, lambda y: _rive(float(np.clip(y, -0.585, 0.565))) - 0.055, -0.555, 0.530, carre=2.3)
    dx = np.vectorize(lambda x, y: dome(x, y)[2])
    v.tranche(lambda p: dx(p[..., 0], np.clip(p[..., 1], -0.58, 0.56)) - 0.030 - p[..., 2], k=0.010)
    return v


def robe(p, n=None):
    c = mix(CREME, CREME_O, 0.35 + 0.35 * _al(p, 3) + 0.35 * pas(0.50, 0.42, p[2]))
    if p[1] > 0.10:                                    # aisselles et base du cou : peau plissée
        c = mix(c, mix(mix(PEAU, PLI, 0.85 + 0.15 * _al(p, 8)), NOIR, 0.35 * pas(0.54, 0.62, p[2])), pas(0.445, 0.505, p[2] - 0.15 * max(0.0, p[1] - 0.20)) * pas(0.12, 0.24, p[1]))
    if p[1] < -0.30:
        c = mix(c, PLI, 0.6 * pas(0.49, 0.54, p[2]))
    return c


def corps():
    v = tronc()
    m = filets(taille(v, 90, 0.0125, robe, None, nuance=0.10, compact=0.10, doux=0.4))
    m.add(carapace())
    # plis de peau autour de l'épaule
    g = Geo()
    for k in range(6):
        r = 0.098 + 0.021 * k
        pts = [tuple(v.poser((0.34, 0.375 + r * math.cos(a) * 0.95, 0.545 + r * math.sin(a)))[0]) for a in np.linspace(math.pi * 0.35, math.pi * 1.12, 7)]
        g.add(lisere(pts, [0.002, 0.009, 0.012, 0.012, 0.012, 0.009, 0.002], mix(PLI, PEAU, 0.18 + 0.16 * (k % 2)), n=4))
    m.add(g.both())
    return m


# ----------------------------------------------------------------------------- tête et cou, dans les mêmes courbes
haut = _m((0.28, 0.660), (0.42, 0.705), (0.50, 0.750), (0.56, 0.795), (0.61, 0.832), (0.68, 0.857), (0.78, 0.872), (0.86, 0.866), (0.905, 0.838), (0.935, 0.792), (0.952, 0.742), (0.965, 0.728))
bas = _m((0.28, 0.450), (0.42, 0.455), (0.48, 0.500), (0.54, 0.550), (0.61, 0.592), (0.66, 0.607), (0.78, 0.632), (0.864, 0.667), (0.915, 0.700), (0.945, 0.722), (0.965, 0.73))
large = _m((0.28, 0.150), (0.42, 0.140), (0.50, 0.120), (0.56, 0.104), (0.61, 0.098), (0.68, 0.106), (0.76, 0.110), (0.84, 0.093), (0.90, 0.062), (0.935, 0.037), (0.952, 0.018), (0.965, 0.016))
milieu = _m((0.28, 0.555), (0.42, 0.575), (0.50, 0.625), (0.56, 0.675), (0.61, 0.715), (0.70, 0.745), (0.80, 0.757), (0.90, 0.760), (0.955, 0.742))
_sup = _m((0.30, 0.40), (0.690, 0.560), (0.742, 0.672), (0.80, 0.683), (0.86, 0.700), (0.92, 0.716), (0.945, 0.712), (0.97, 0.700))
_inf = _m((0.60, 0.650), (0.742, 0.671), (0.80, 0.680), (0.86, 0.696), (0.92, 0.711), (0.97, 0.716))
_cache = {}


def _plein():
    if "v" not in _cache:
        _cache["v"] = fuseau(haut, bas, large, milieu, 0.30, _av(0.953), carre=2.08)
    return _cache["v"]


def peau_cou(p, n=None):
    t = (p[2] - bas(p[1])) / max(0.05, haut(p[1]) - bas(p[1]))
    c = mix(CREME_O, CREME, pas(0.02, 0.35, t) * (0.6 + 0.4 * _al(p, 4)))
    c = mix(c, PEAU, 0.8 * pas(0.45, 0.80, t))
    c = mix(c, PLI, (0.80 + 0.20 * _al(p, 7)) * pas(0.18, 0.55, t) * pas(0.62, 0.50, p[1]))
    return mix(c, NOIR, 0.40 * pas(0.35, 0.75, t) * pas(0.545, 0.47, p[1]))


def _leve(v, q, h=0.002):
    p, n = v.poser(q)
    return tuple(p[i] + n[i] * h for i in range(3))


def cou():
    v = fuseau(haut, bas, large, milieu, 0.300, 0.680, _c((0.20, 0.88), (0.30, 0.90), (0.44, 1.0), (0.60, 1.0), (0.680, 0.90), (0.8, 0.9)), carre=2.1)
    m = filets(taille(v, 84, 0.0085, peau_cou, None, nuance=0.13, compact=0.05, doux=0.3))
    g = Geo()
    for k, y in enumerate((0.462, 0.478, 0.494, 0.511, 0.529, 0.548)):         # plis qui sortent de la carapace
        pts = [_leve(v, (0.20 * math.sin(a), y + 0.030 * math.cos(a) - 0.05 * (1 - math.sin(a)) * (a > 1.57), milieu(y) + 0.16 * math.cos(a))) for a in np.linspace(0.30, 2.1 - 0.13 * k, 7)]
        g.add(lisere(pts, [0.001, 0.0050, 0.0070, 0.0075, 0.0065, 0.004, 0.001], mix(PLI, PEAU, 0.10 + 0.15 * (k % 2)), n=4))
    m.add(g.both())
    return m


# Écailles relevées sur l'artwork, en pixels : (contour, teinte)
_PX = [([(1553, 141), (1557, 133), (1565, 133), (1568, 140), (1563, 148), (1556, 148)], ECAILLE), ([(1569, 138), (1573, 132), (1582, 133), (1583, 142), (1576, 146), (1570, 143)], OLIVE),
       ([(1542, 153), (1547, 147), (1553, 149), (1555, 157), (1549, 160), (1544, 158)], ECAILLE), ([(1539, 163), (1544, 157), (1550, 163), (1551, 170), (1545, 172), (1540, 168)], ECAILLE),
       ([(1562, 157), (1566, 149), (1574, 149), (1574, 159), (1567, 160)], ECAILLE), ([(1576, 155), (1580, 146), (1588, 148), (1590, 154), (1584, 160), (1577, 159)], mix(ECAILLE, BRUN, 0.4)),
       ([(1555, 163), (1560, 161), (1563, 165), (1561, 168), (1556, 167)], ECAILLE), ([(1564, 165), (1568, 164), (1577, 165), (1578, 169), (1570, 172), (1565, 170)], ECAILLE),
       ([(1554, 172), (1560, 169), (1565, 173), (1563, 178), (1556, 178)], ECAILLE), ([(1567, 176), (1578, 172), (1581, 177), (1576, 181), (1569, 181)], ECAILLE),
       ([(1583, 170), (1588, 160), (1598, 157), (1603, 160), (1598, 170), (1591, 174), (1585, 173)], mix(ECAILLE, OLIVE, 0.3)),
       ([(1541, 144), (1546, 139), (1551, 141), (1548, 146), (1543, 150)], ECAILLE), ([(1605, 166), (1612, 158), (1624, 153), (1632, 157), (1628, 165), (1615, 169)], mix(ARDOISE, BEC, 0.55)),
       ([(1622, 151), (1627, 142), (1634, 141), (1637, 150), (1633, 160), (1624, 159)], mix(ARDOISE, BEC, 0.22)),
       ([(1564, 131), (1572, 125), (1586, 121), (1583, 129), (1573, 132)], mix(ROUX, OLIVE, 0.4)), ([(1588, 120.5), (1598, 119), (1604, 120), (1601, 124), (1590, 125)], ROUX), ([(1607, 120), (1620, 121), (1637, 131), (1632, 137), (1624, 134), (1615, 126)], ROUX)]
# Dessus du crâne : (x, y) vus de haut, pour le côté gauche
_SUS = [([(0.006, 0.690), (0.040, 0.695), (0.050, 0.740), (0.030, 0.770), (0.006, 0.765)], ROUX),
        ([(0.006, 0.778), (0.026, 0.780), (0.036, 0.800), (0.034, 0.838), (0.024, 0.858), (0.006, 0.850)], mix(ROUX, BRUN, 0.4)), ([(0.006, 0.862), (0.036, 0.872), (0.030, 0.905), (0.006, 0.915)], ROUX),
        ([(0.006, 0.622), (0.036, 0.626), (0.042, 0.680), (0.006, 0.680)], mix(ECAILLE, ROUX, 0.4)), ([(0.050, 0.625), (0.078, 0.632), (0.080, 0.688), (0.052, 0.690)], ECAILLE)]


def plaque(points, normales, col, h=0.0020, graine=1):
    """Petite écaille posée : contour déjà sur la peau, bombée au centre, chant sombre."""
    P = [np.asarray(p) + np.asarray(n) * h for p, n in zip(points, normales)]
    B = [np.asarray(p) - np.asarray(n) * 0.005 for p, n in zip(points, normales)]
    nm = _u(sum(np.asarray(n) for n in normales))
    c = sum(P) / len(P) + nm * h * 0.8
    g = Geo()
    n = len(P)
    p, b, o = [g.vert(q, col) for q in P], [g.vert(q, col) for q in B], g.vert(c, col)
    sens = np.cross(P[1] - P[0], P[2] - P[0]) @ nm > 0

    def f(ids, k):
        g.fc[len(g.f)] = [tuple(min(1.0, x * k) for x in col[:3]) + (0.5,)] * 3
        g.face(ids if sens else (ids[0], ids[2], ids[1]), POIL)
    for i in range(n):
        j = (i + 1) % n
        f((p[i], p[j], o), 1 + 0.16 * _alea((i * 0.3, graine * 0.1, 0.2), 5))
        f((b[i], b[j], p[j]), 0.7); f((b[i], p[j], p[i]), 0.7)
    return g


def _u(v):
    return v / max(1e-12, np.linalg.norm(v))


def crane():
    v = fuseau(haut, bas, large, milieu, 0.440, _av(0.953), _c((0.38, 0.78), (0.440, 0.82), (0.540, 0.94), (0.600, 1.0), (1.2, 1.0)), carre=2.08, k_bout=0.016)
    sup = np.vectorize(_sup)
    v.tranche(lambda p: p[..., 2] - sup(np.clip(p[..., 1], 0.31, 0.968)), k=0.003)
    v.cut_ell((0.0, 0.840, 0.690), (0.062, 0.075, 0.024), k=0.006)
    v.ell((0.058, 0.840, 0.798), (0.040, 0.070, 0.047), k=0.016)                    # orbite saillante
    return v


def tete():
    v = crane()

    def zone(p, n):
        if p.y > 0.755 and n.z < 0.1 and p.z < _sup(p.y) + 0.05 and (_plein().d(np.array([tuple(p)]))[0] < -0.005 or p.z < _sup(p.y) + 0.0015):
            return "gueule"
        return "bec" if p.y > 0.880 + 0.4 * max(0.0, p.z - 0.79) else "peau"

    def col(p, n):
        z = zone(p, n)
        if z == "gueule":
            return mix(NOIR, PLI, 0.3)
        if z == "bec":
            return mix(BEC, CREME, 0.35 + 0.3 * _al(p, 2) + 0.3 * pas(0.75, 0.80, p.z))
        if (p - Vector(OEIL)).length < 0.075 and abs(p.x) > 0.03 or (Vector((-p.x, p.y, p.z)) - Vector(OEIL)).length < 0.075 and p.z > 0.76:
            return mix(PEAU, JAUNE, 0.45 + 0.2 * _al(p, 6))
        return mix(CREME, PEAU, 0.35 + 0.35 * _al(p, 5)) if p.y > 0.62 else peau_cou(p)
    m = filets(taille(v, 125, 0.0062, col, zone, nuance=0.08, compact=0.12, doux=0.3))
    g = Geo()
    for i, (px, c) in enumerate(_PX):
        pts, nor = [], []
        m0 = np.mean(px, axis=0)
        px = [m0 + (np.array(q) - m0) * 1.07 for q in px]
        for x, y in px:
            x = x if x < 1601 else 1601 + (x - 1601) * 0.88
            xs = np.linspace(0.0, 0.14, 281)                     # le long du regard de la planche, premier point de peau
            q = np.stack([xs, (x - 1370 + 207 * xs) / 295, np.full(281, (430 - y) / 360)], 1)
            d = v.d(q)
            p, n = v.poser(q[np.nonzero(d < 0)[0].max()] if (d < 0).any() else q[int(np.argmin(d))])
            pts.append(p); nor.append(n)
        g.add(plaque(pts, nor, mix(c, (OLIVE, BRUN, ARDOISE)[i % 3], 0.38), h=0.0038 if i < len(_PX) - 3 else 0.0022, graine=i))
    for i, (xy, c) in enumerate(_SUS):
        pts, nor = zip(*[v.poser((x, _av(y), haut(_av(y)) + 0.02)) for x, y in xy])
        g.add(plaque(pts, nor, c, graine=30 + i))
    d, P = arcade(v, _av(0.948), _sup, 0.004, 5, y0=0.750, xs1=0.14, nez=((0, 1), (0.05, 0.075), (0.02, 0.040), (0.006, 0.02), (0, 0.0)))
    g.add(lisere([tuple(q) for q in P[::8]] + [tuple(P[-1])], 0.0030, PLI, n=3))
    g.add(lisere([tuple(v.poser(q)[0]) for q in ((0.030, _av(0.940), 0.812), (0.026, _av(0.946), 0.806))], [0.006, 0.004], NOIR, n=5))      # narine
    m.add(g.both())
    m.add(teinter(masse((0, 0.780, 0.683), (0.075, 0.040, 0.022)), mix(NOIR, PLI, 0.3)))
    return m


def bouche():
    w = _m((0.60, 0.098), (0.70, 0.104), (0.76, 0.103), (0.84, 0.086), (0.89, 0.056), (0.925, 0.026), (0.940, 0.012), (1.0, 0.012))
    b = _m((0.60, 0.588), (0.66, 0.606), (0.78, 0.631), (0.864, 0.666), (0.915, 0.697), (0.940, 0.708), (1.0, 0.71))
    v = fuseau(lambda y: 0.72, b, w, lambda y: 0.685, 0.640, _av(0.926), _c((0.60, 0.88), (0.64, 0.90), (0.715, 1.0), (1.2, 1.0)), carre=2.3)
    inf = np.vectorize(_inf)
    v.tranche(lambda p: inf(np.clip(p[..., 1], 0.6, 0.96)) - p[..., 2], k=0.003)
    zone = lambda p, n: "gueule" if n.z > 0.5 else "peau"
    m = filets(taille(v, 34, 0.0068, lambda p, n: mix(NOIR, PLI, 0.4) if n.z > 0.5 else mix(CREME, CREME_O, 0.15 + 0.5 * pas(0.69, 0.63, p.z) + 0.2 * _al(p, 6)), zone, nuance=0.08, compact=0.12, doux=0.3))
    m.add(teinter(masse((0, 0.810, 0.674), (0.050, 0.070, 0.016)), mix(ROUX, PLI, 0.4)))
    return m


def yeux():
    """Gros œil noir sous une lourde paupière ridée."""
    dehors = [(0.058, -0.012), (0.050, 0.020), (0.026, 0.037), (-0.010, 0.041), (-0.040, 0.028), (-0.052, 0.002), (-0.042, -0.026), (-0.012, -0.042), (0.022, -0.042), (0.046, -0.032)]
    dedans = [(0.034, -0.020), (0.025, -0.004), (0.011, 0.008), (-0.008, 0.0155), (-0.024, 0.0145), (-0.032, 0.004), (-0.028, -0.011), (-0.012, -0.021), (0.008, -0.025), (0.024, -0.025)]
    R, prof = 0.0400, 0.0105
    g = oeil(R, dehors, dedans, srgb("#241e19"), srgb("#1a1613"), mix(JAUNE, PEAU, 0.55), prof=prof, pupille=24, cote=14)
    for t, r, c in ((0.96, 0.0026, NOIR), (0.62, 0.0014, mix(PLI, PEAU, 0.25)), (0.30, 0.0014, mix(PLI, OLIVE, 0.5))):      # cerne sombre et rides de la paupière
        an = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(dehors, dedans)]
        pts = [(0.0022 + prof * t - (y * y + z * z) * 0.17 / R, y, z) for y, z in an + an[:1]]
        g.add(lisere(pts, [r] * len(pts), c, n=3))
    return g


# ----------------------------------------------------------------------------- battoirs
AVANT = [((0.150, 0.440, 0.625), (0.170, 0.262, 0.605), 0.130), ((0.215, 0.480, 0.575), (0.255, 0.268, 0.540), 0.112), ((0.330, 0.505, 0.480), (0.385, 0.268, 0.458), 0.082), ((0.459, 0.510, 0.350), (0.530, 0.245, 0.350), 0.056),
         ((0.604, 0.422, 0.205), (0.672, 0.208, 0.228), 0.034), ((0.705, 0.330, 0.132), (0.742, 0.215, 0.150), 0.018), ((0.750, 0.275, 0.108), (0.755, 0.245, 0.112), 0.006)]
ARRIERE = [((0.110, -0.215, 0.535), (0.110, -0.420, 0.555), 0.080), ((0.215, -0.268, 0.470), (0.215, -0.478, 0.515), 0.058), ((0.290, -0.370, 0.392), (0.300, -0.560, 0.438), 0.036),
           ((0.335, -0.490, 0.332), (0.340, -0.602, 0.365), 0.018), ((0.350, -0.565, 0.312), (0.352, -0.598, 0.322), 0.006)]


class Nappe:
    """La même aile que `voile`, mais en fonction : point et normale en (corde u, envergure v, face)."""
    _U = (0.0, 0.07, 0.30, 0.64, 1.0)
    _E = (0.0, 0.62, 1.0, 0.62, 0.0)

    def __init__(self, sec):
        self.A, self.B = (np.array([s[i] for s in sec], float) for i in (0, 1))
        self.T = np.array([s[2] for s in sec], float)
        self.s = np.r_[0, np.cumsum(np.linalg.norm(np.diff((self.A + self.B) / 2, axis=0), axis=1))]
        self.L = float(self.s[-1])
        self.s /= self.L

    def bords(self, v):
        d = lambda C: np.array([float(courbe_douce(self.s, C[:, i], np.array([v]))[0]) for i in range(3)])
        return d(self.A), d(self.B)

    def __call__(self, u, v, face=1, h=0.0):
        a, b = self.bords(v)
        a1, b1 = self.bords(min(1, v + 0.02)); a0, b0 = self.bords(max(0, v - 0.02))
        n = _u(np.cross(b - a, (a1 + b1) - (a0 + b0)))
        n = (n if n[2] + 0.3 * n[0] > 0 else -n) * face
        return a + (b - a) * u + n * (0.5 * float(np.interp(v, self.s, self.T)) * float(np.interp(u, self._U, self._E)) + h), n


def _cellules(n_u, n_v, graine, serre=0.10):
    """Pavage irrégulier du carré (corde, envergure) : cellules de Voronoï en quinconce, resserrées pour laisser un joint."""
    rng = np.random.default_rng(graine)
    G = []
    for j in range(-1, n_v + 1):
        for i in range(-1, n_u + 1):
            G.append(((i + 0.5 + 0.5 * (j % 2) + rng.uniform(-0.36, 0.36)) / n_u, (j + 0.5 + rng.uniform(-0.34, 0.34)) / n_v))
    G = np.array(G)
    asp = np.array((1.0, n_v / n_u * 1.0))
    out = []
    for k, g in enumerate(G):
        if not (-0.05 < g[0] < 1.05 and -0.02 < g[1] < 1.02):
            continue
        poly = [np.array(q, float) for q in ((0.035, 0.0), (0.965, 0.0), (0.965, 1.0), (0.035, 1.0))]
        for o in np.argsort(np.linalg.norm((G - g) * asp, axis=1))[1:14]:
            h = G[o]
            m, d = (g + h) / 2, (h - g) * asp * asp
            neuf = []
            for p, q in zip(poly, poly[1:] + poly[:1]):
                a, b = (p - m) @ d, (q - m) @ d
                if a <= 0:
                    neuf.append(p)
                if a * b < 0:
                    neuf.append(p + (q - p) * a / (a - b))
            poly = neuf
            if len(poly) < 3:
                break
        if len(poly) >= 3:
            out.append(poly)
    return out


def ecailles_nappe(f, n_u, n_v, graine, face, v0, v1, joint, col, vmin=0.0):
    g = Geo()
    for k, poly in enumerate(_cellules(n_u, n_v, graine)):
        c = sum(poly) / len(poly)
        if not (v0 <= c[1] < v1) or c[1] < vmin:
            continue
        P = [f(q[0], q[1], face) for q in poly]
        cen = f(c[0], c[1], face)[0]
        R = np.mean([np.linalg.norm(p - cen) for p, _ in P])
        if R < 0.010:
            continue
        s = max(0.45, 1 - joint / R)
        fin = []
        for q in poly:                                      # coins trop proches : un seul
            q = c + (q - c) * s
            if not fin or np.linalg.norm(f(*q, face)[0] - f(*fin[-1], face)[0]) > 0.008:
                fin.append(q)
        if len(fin) < 3:
            continue
        P = [f(q[0], q[1], face) for q in fin]
        g.add(plaque([p for p, _ in P], [n for _, n in P], col(c, k), h=0.0020, graine=k))
    return g


def battoir(sec, joint_v, n_u, n_v, rangs, graine, vmin):
    f = Nappe(sec)

    def peau(p, n, u, v):
        if n.z < -0.05:
            return mix(CREME_O, PEAU, 0.5 + 0.4 * _al(p, 3))
        c = mix(CREME, PEAU, 0.25 + 0.25 * _al(p, 4))
        return mix(mix(c, BEC, 0.55 * pas(0.25, 0.0, u) + 0.3 * pas(0.8, 1.0, u)), PLI, 0.55 * pas(vmin + 0.03, vmin - 0.10, v))

    def dessus(c, k):
        a = _alea((k * 0.31, 0.2, 0.7), 9)
        t = mix(ECAILLE, ARDOISE, 0.4 + 0.5 * a) if a < 0.6 else mix(ECAILLE, BRUN, 0.35)
        return mix(t, OCRE, 0.65 * pas(0.24, 0.08, c[0]) + 0.35 * pas(0.90, 1.0, c[0]))
    dessous = lambda c, k: mix(CREME_O, ECAILLE, 0.30 + 0.45 * pas(0.3, 0.9, c[1]) + 0.1 * _alea((k * 0.3, 0.1, 0.1), 4))
    pieces_ = []
    for (a, b, bout), (v0, v1), r in zip(((0.0, joint_v + 0.05, True), (joint_v - 0.05, 1.0, False)), ((-1, joint_v), (joint_v, 2)), rangs):
        m = voile(rentre(entre(sec, a, b), bout, k=0.012), r, lambda p, n, u, v, a=a, b=b: peau(p, n, u, a + (b - a) * v), graine=graine, desordre=0.0, nuance=0.07)
        m.add(ecailles_nappe(f, n_u, n_v, graine, 1, v0, v1, 0.0050, dessus, vmin))
        m.add(ecailles_nappe(f, max(2, n_u - 1), n_v - 2, graine + 5, -1, v0, v1, 0.0060, dessous, max(vmin, 0.35)))
        pieces_.append(m)
    return pieces_


def queue():
    v = Volume().chain([((0, -0.40, 0.545), 0.060), ((0, -0.50, 0.535), 0.044), ((0, -0.60, 0.522), 0.026), ((0, -0.665, 0.505), 0.010)], k=0, sx=1.15)
    out = []
    for y0, y1, k in ((-0.545, -0.36, 12), (-0.610, -0.500, 9), (-0.70, -0.575, 7)):
        t = Volume().chain([((0, -0.40, 0.545), 0.060), ((0, -0.50, 0.535), 0.044), ((0, -0.60, 0.522), 0.026), ((0, -0.665, 0.505), 0.010)], k=0, sx=1.15)
        t.plane((0, y0, 0), (0, -1, 0), k=0.004).plane((0, y1, 0), (0, 1, 0), k=0.004)
        out.append(filets(taille(t, k, 0.0060, lambda p, n: mix(PEAU, PLI, 0.3 + 0.3 * _al(p, 2)) if n.z > -0.2 else CREME_O, None, nuance=0.12, compact=0.1, doux=0.3)))
    return out


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=12, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS_A), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("avant"):
        h, b = battoir(AVANT, 0.50, 4, 13, (6, 6), 4, 0.17)
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper")])
    if veut("arriere"):
        h, b = battoir(ARRIERE, 0.45, 4, 9, (4, 4), 8, 0.22)
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
