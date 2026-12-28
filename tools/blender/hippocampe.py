"""Hippocampe : modèle définitif, d'après l'artwork 13 (en bas à droite). Repère commun : x gauche, y avant, z haut.

Le corps est dressé et cuirassé d'anneaux. Tout est tracé point par point : chaque anneau est relevé sur l'artwork (agrandi trois fois)
par son arête dorsale et son arête ventrale, puis `tube` tend les plaques d'un anneau au suivant, creusées au milieu comme une étoffe
sur des baleines. Hauteur 1,2 m, de la couronne à la boucle de la queue. Il flotte : z = 0 est le bas de la boucle.
Pièces : corps, cou (l'encolure arquée), tête, gueule (la lèvre du bas, au bout du museau), queue enroulée, dorsale en `dos`,
minuscules pectorales en `avant`. Ni oreilles ni membres arrière.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit

A = "hippocampe"

BRUN = srgb("#9a6d40")         # dos
BRUN_R = srgb("#96683e")       # dos de l'encolure, plus rouge
OR = srgb("#ab8449")           # flancs
OR_S = srgb("#865f30")
VENTRE = srgb("#bca07a")
ARETE = srgb("#cbb48c")        # crêtes, épines
MUSEAU = srgb("#b89d74")
VOILE = srgb("#aea491")        # nageoires
RAIE = srgb("#cdb286")
FOND = srgb("#2a1c12")


def P(X, Y, x=0.0):
    """Point relevé sur l'artwork agrandi trois fois -> repère de l'animal. x : écart au plan de symétrie."""
    return np.array((x, (X - 400) * 0.001007, (1342 - Y) * 0.000933))


# (arête dorsale), (arête ventrale), demi-largeur, (pointe de l'épine dorsale) ou None
COU_ = [((512, 102), (528, 285), 0.052, (505, 58)), ((432, 118), (495, 290), 0.054, (416, 86)), ((360, 158), (478, 305), 0.058, (342, 138)), ((308, 215), (472, 330), 0.064, (290, 195))]
TRONC = [((266, 285), (487, 365), 0.072, (238, 268)), ((250, 378), (525, 420), 0.082, (214, 357)), ((262, 490), (570, 505), 0.090, (232, 470)),
         ((280, 598), (580, 605), 0.092, (262, 575)), ((276, 690), (550, 727), 0.086, None), ((265, 768), (470, 822), 0.068, (252, 758))]
QUEUE_ = [((238, 824), (352, 890), 0.052, (227, 817)), ((187, 886), (290, 960), 0.048, (174, 877)), ((143, 942), (240, 1018), 0.046, (128, 932)), ((108, 1002), (207, 1080), 0.045, (91, 993)),
          ((92, 1076), (200, 1140), 0.045, (74, 1069)), ((96, 1160), (207, 1188), 0.045, (78, 1161)), ((126, 1235), (238, 1228), 0.045, (110, 1244)), ((176, 1294), (276, 1250), 0.043, (166, 1309)),
          ((240, 1326), (308, 1254), 0.041, (236, 1342)), ((312, 1330), (337, 1235), 0.039, (315, 1344)), ((370, 1310), (354, 1207), 0.037, (377, 1322)), ((408, 1273), (362, 1183), 0.035, (418, 1283)),
          ((430, 1213), (360, 1163), 0.033, (442, 1217)), ((424, 1150), (346, 1148), 0.030, (433, 1145)), ((380, 1099), (326, 1146), 0.027, (386, 1090)), ((330, 1084), (304, 1150), 0.025, (329, 1075)),
          ((282, 1101), (291, 1160), 0.022, (276, 1094)), ((251, 1136), (289, 1171), 0.020, None), ((246, 1172), (292, 1180), 0.018, None), ((260, 1206), (298, 1187), 0.016, None),
          ((288, 1224), (307, 1190), 0.014, None), ((316, 1219), (315, 1190), 0.012, None), ((336, 1196), (319, 1183), 0.009, None), ((333, 1170), (316, 1174), 0.006, None)]
RANG = COU_ + TRONC + QUEUE_
NC, NT = len(COU_), len(COU_) + len(TRONC)


def centre(i, f=0.5):
    d, v = RANG[i][:2]
    return P(d[0] + (v[0] - d[0]) * f, d[1] + (v[1] - d[1]) * f)


def milieu(i, j, f=0.5):
    return tuple(float(x) for x in (centre(i, f) + centre(j, f)) / 2)


COU, TETE = milieu(NC - 1, NC, 0.45), tuple(float(x) for x in P(548, 205))
QUEUE = milieu(NT - 1, NT)
Q2, Q3 = tuple(float(x) for x in centre(NT + 3)), tuple(float(x) for x in centre(NT + 7))
CORPS = tuple(float(x) for x in centre(NC + 3))
EPAULE, COUDE = (0.074, float(P(418, 345)[1]), float(P(418, 345)[2])), (0.086, float(P(418, 345)[1]) - 0.026, float(P(418, 345)[2]) - 0.004)
HANCHE = (0.050, float(P(370, 770)[1]), float(P(370, 770)[2]))
DOS = tuple(float(x) for x in P(276, 678))
MACHOIRE = tuple(float(x) for x in P(822, 462))
OEIL = tuple(float(x) for x in P(704, 272, 0.074))


def _b(p, g):
    return _alea(Vector(p), g)


def cuirasse_(m):
    """Plaques rigides : trait clair des `filets`, et congé réduit au minimum entre deux pièces cuirassées (alpha 0,8, lu par LivingSkin)."""
    filets(m)
    for k, c in m.fc.items():
        if len(c) == 4:
            m.fc[k] = c[:3] + (0.8,)
    return m


# ----------------------------------------------------------------------------- anneaux
def anneau(i, k=1.0):
    """Six coins, de l'arête dorsale à l'arête ventrale et retour ; k < 1 : resserré, pour se cacher dans la pièce voisine."""
    (d, v, w, _) = RANG[i]
    d, v = P(*d), P(*v)
    ax = v - d
    n = np.array((0, ax[2], -ax[1]))                         # perpendiculaire à l'anneau, vers le bas du corps
    n = n / np.linalg.norm(n)
    creux = 0.05 * n * np.linalg.norm(ax)
    s = 1 if n[2] < 0 or i >= NT else -1
    X = np.array((1.0, 0, 0))
    R1, R2 = d + 0.47 * ax + creux * s, d + 0.86 * ax + creux * s
    pts = [d, R1 + X * w, R2 + X * w * 0.80, v, R2 - X * w * 0.80, R1 - X * w]
    c = (d + v) / 2
    return [c + (p - c) * k for p in pts]


PANS = ["dos", "flanc", "ventre", "ventre", "flanc", "dos"]


def _teinte(pan_, i, ce, bord, g):
    rouge = pas(NC + 1, NC - 2, i)
    base = {"dos": mix(BRUN, BRUN_R, rouge), "flanc": OR, "ventre": VENTRE}[pan_]
    if i >= NT:                                              # la queue est plus unie
        base = {"dos": mix(BRUN, OR, 0.45), "flanc": mix(OR, OR_S, 0.35), "ventre": mix(OR, BRUN, 0.40)}[pan_]
        base = mix(base, OR, 0.6 * pas(NT + 8, NT + 14, i))
    elif i < NC and pan_ == "flanc":
        base = mix(OR, BRUN_R, 0.45)
    t = _b(ce, g)
    c = mix(base, OR_S if pan_ != "dos" else srgb("#7a5230"), max(0.0, 0.60 * t))
    c = mix(c, ARETE, max(0.0, -0.42 * t))
    return mix(c, ARETE, 0.32 if bord else 0.0)


def tube(i0, i1, avant_=0.0, apres=0.0, taille_=0.90, grain=3):
    """Gaine cuirassée de l'anneau i0 à l'anneau i1. avant_, apres : anneau voisin ajouté à cette échelle, noyé dans la pièce d'à côté."""
    rangs = ([(i0 - 1, avant_)] if avant_ else []) + [(i, 1.0) for i in range(i0, i1 + 1)] + ([(i1 + 1, apres)] if apres else [])
    g = Maille()
    rows = [[g.vert(p, (1, 1, 1)) for p in anneau(i, k)] for i, k in rangs]

    def f(ids, pan_, i, bord):
        ce = sum((g.v[a] for a in ids), Vector()) / 3
        q = Vector((abs(ce.x), ce.y, ce.z))
        g.fc[len(g.f)] = _teinte(pan_, i, q, bord, grain)
        g.face(ids, ROBE)
    for r, (a, b) in enumerate(zip(rows, rows[1:])):
        i = rangs[r][0]
        c = sum((g.v[k] for k in a + b), Vector()) / 12
        # taille entre deux anneaux : chaque arête plonge vers l'axe
        m = [g.vert(c + ((g.v[a[j]] + g.v[b[j]]) / 2 - c) * taille_, (1, 1, 1)) for j in range(6)]
        for j in range(6):
            k = (j + 1) % 6
            mi = (g.v[a[j]] + g.v[a[k]] + g.v[b[j]] + g.v[b[k]]) / 4
            q = Vector((abs(mi.x), mi.y, mi.z))
            de = 0.5 + 0.30 * _b(q, 5)
            s_ = 1 if j < 3 else -1                          # même décalage des deux côtés du corps
            w = g.v[m[j]].lerp(g.v[m[k]], de if s_ > 0 else 1 - de)
            w = w.lerp((g.v[(a if _b(q, 12) > 0 else b)[j]] + g.v[(a if _b(q, 12) > 0 else b)[k]]) / 2, 0.45 * abs(_b(q, 12)))
            w = c + (w - c) * (0.985 + 0.05 * _b(q, 9))
            o = g.vert(w, (1, 1, 1))
            for ids, bord in (((a[j], a[k], o), True), ((a[k], m[k], o), False), ((m[k], b[k], o), False), ((b[k], b[j], o), True), ((b[j], m[j], o), False), ((m[j], a[j], o), False)):
                f(ids, PANS[j], i, bord)
    for r, inv in ((rows[0], True), (rows[-1], False)):
        o = g.vert(sum((g.v[k] for k in r), Vector()) / 6, (1, 1, 1))
        for j in range(6):
            a, b = r[j], r[(j + 1) % 6]
            f((b, a, o) if inv else (a, b, o), PANS[j], rangs[0 if inv else -1][0], False)
    if sum(g.v[a].dot(g.v[b].cross(g.v[c])) for (a, b, c), _ in g.f) < 0:
        g.f = [((a, c, b), m) for (a, b, c), m in g.f]
    cuirasse_(g)
    for i in range(i0, i1 + 1):
        g.add(pose(epines(i)))
        if i < NT + 13:
            g.add(pose(baleines(i, i < i1, taille_)))
    return g


def pointe(base, bout, r, col=ARETE, n=5):
    """Épine : pied large noyé dans l'arête, cou mince, bout mousse."""
    b, t = np.asarray(base, float), np.asarray(bout, float)
    e = b + (b - t) * 0.45
    q = lambda k, r_: tuple(b + (t - b) * k) + (r_,)
    return boudin([tuple(e) + (r * 1.15,), q(0.0, r * 0.90), q(0.18, r * 0.58), q(0.50, r * 0.40), q(0.92, r * 0.30), q(1.04, 0.0)], lambda u, j, p: mix(OR, col, max(0.0, min(1.0, 1.7 * u - 0.5))), n=n, mat=ROBE, nuance=0.10)


def epines(i):
    d, v, w, bout = RANG[i]
    a = anneau(i)
    c = (P(*d) + P(*v)) / 2
    g = Geo()
    h = np.linalg.norm(P(*v) - P(*d))
    if bout:
        g.add(pointe(P(*d), P(*bout), 0.016 if i < NT else 0.052 * h + 0.005, n=5 if i < NT + 6 else 4))
    if 0 < i < NT:                                       # simples boutons aux coins des plaques
        for m in (1, 2, 4, 5) + ((3,) if NC <= i < NT else ()):
            n = _unit(a[m] - c)
            r = 0.035 * h + 0.003
            g.add(boudin([tuple(a[m] - n * r) + (r * 1.3,), tuple(a[m] + n * r * 0.20) + (r * 0.75,), tuple(a[m] + n * r * 0.62) + (0.0,)], lambda u, j, p: mix(OR, ARETE, 0.6), n=4, mat=ROBE, nuance=0.08))
    return g


def toit(g, p, q, c_, r):
    """Nervure en petit toit : deux pans de part et d'autre de l'arête p-q, qui s'élève hors de la peau en s'éloignant de c_."""
    t = _unit(q - p)
    h = _unit((p + q) / 2 - c_)
    h = _unit(h - t * h.dot(t))
    l = np.cross(t, h)
    haut_ = [g.vert(x + h * r * 0.75, (1, 1, 1)) for x in (p, q)]
    for s_ in (1, -1):
        bas_ = [g.vert(x + l * s_ * r - h * r * 0.7, (1, 1, 1)) for x in (p, q)]
        m = (p + q) / 2
        for ids in ((haut_[0], haut_[1], bas_[1]), (haut_[0], bas_[1], bas_[0])):
            g.fc[len(g.f)] = mix(OR, ARETE, 0.62 + 0.25 * _b((abs(m[0]), m[1], m[2]), 14))
            g.face(ids if s_ < 0 else ids[::-1], ROBE)


def baleines(i, suite, taille_):
    """Nervures claires en petit toit : le tour de l'anneau, et l'arête qui file de coin en coin jusqu'à l'anneau suivant."""
    a = anneau(i)
    d, v = P(*RANG[i][0]), P(*RANG[i][1])
    r = 0.024 * np.linalg.norm(v - d) + 0.0020
    c = (d + v) / 2
    g = Maille()
    for j in range(6):
        toit(g, a[j], a[(j + 1) % 6], c, r)
    if suite and i < NT:
        b = anneau(i + 1)
        cc = sum(a + b) / 12
        for j in (1, 2, 4, 5):
            m = cc + ((a[j] + b[j]) / 2 - cc) * taille_
            toit(g, a[j], m, cc, r * 0.75)
            toit(g, m, b[j], cc, r * 0.75)
    return g


def corps():
    return tube(NC, NT - 1, 0.80, 0.965)


def cou():
    return tube(0, NC - 1, 0.0, 0.965, grain=4)


# ----------------------------------------------------------------------------- tête
# (dessus), (dessous), demi-largeur, hauteur de l'arête de la joue (0 dessus, 1 dessous)
CRANE = [((496, 150), (505, 262), 0.034, 0.5), ((560, 112), (520, 300), 0.062, 0.55), ((612, 95), (552, 325), 0.080, 0.56), ((668, 134), (622, 333), 0.080, 0.60), ((708, 190), (682, 356), 0.068, 0.62),
         ((746, 240), (716, 384), 0.052, 0.55), ((770, 296), (742, 408), 0.036, 0.5), ((800, 358), (778, 440), 0.027, 0.5), ((838, 408), (808, 468), 0.025, 0.5)]
LEVRE = [((862, 428), (832, 474), 0.032, 0.5), ((892, 438), (862, 474), 0.037, 0.5), ((903, 453), (886, 471), 0.027, 0.5)]
SOUS = [((800, 420), (792, 446), 0.018, 0.5), ((822, 452), (806, 474), 0.024, 0.5), ((842, 460), (822, 494), 0.031, 0.5), ((868, 464), (846, 502), 0.035, 0.5), ((890, 466), (878, 490), 0.025, 0.5)]


def _huit(s, k=1.0):
    d, v, w, m = s
    d, v = P(*d), P(*v)
    ax = v - d
    X = np.array((1.0, 0, 0))
    h = [(0.0, 0.0), (m * 0.42, 0.68), (m, 1.0), (m + (1 - m) * 0.66, 0.62), (1.0, 0.0)]
    pts = [d + ax * a + X * w * b for a, b in h] + [d + ax * a - X * w * b for a, b in h[3:0:-1]]
    c = (d + v) / 2
    return [c + (p - c) * k for p in pts]


def gaine(secs, coul, creux=0.97, grain=6):
    """Comme `tube`, à huit pans et peu creusée : la tête."""
    g = Maille()
    rows = [[g.vert(p, (1, 1, 1)) for p in s] for s in secs]

    def f(ids):
        ce = sum((g.v[a] for a in ids), Vector()) / 3
        q = Vector((abs(ce.x), ce.y, ce.z))
        g.fc[len(g.f)] = coul(q, grain)
        g.face(ids, ROBE)
    for a, b in zip(rows, rows[1:]):
        c = sum((g.v[k] for k in a + b), Vector()) / 16
        for j in range(8):
            k = (j + 1) % 8
            mi = (g.v[a[j]] + g.v[a[k]] + g.v[b[j]] + g.v[b[k]]) / 4
            q = Vector((abs(mi.x), mi.y, mi.z))
            u, v = 0.5 + 0.22 * _b(q, 5), 0.5 + 0.22 * _b(q, 8)
            if j >= 4:
                u = 1 - u
            w = g.v[a[j]].lerp(g.v[a[k]], u).lerp(g.v[b[j]].lerp(g.v[b[k]], u), v)
            o = g.vert(c + (w - c) * (creux + 0.05 * _b(q, 9)), (1, 1, 1))
            for ids in ((a[j], a[k], o), (a[k], b[k], o), (b[k], b[j], o), (b[j], a[j], o)):
                f(ids)
    for r, inv in ((rows[0], True), (rows[-1], False)):
        o = g.vert(sum((g.v[k] for k in r), Vector()) / 8, (1, 1, 1))
        for j in range(8):
            a, b = r[j], r[(j + 1) % 8]
            f((b, a, o) if inv else (a, b, o))
    if sum(g.v[a].dot(g.v[b].cross(g.v[c])) for (a, b, c), _ in g.f) < 0:
        g.f = [((a, c, b), m) for (a, b, c), m in g.f]
    return g


def _tete_t(p, g):
    y0, y1 = P(690, 0)[1], P(800, 0)[1]
    t = _b(p, g)
    haut_ = pas(P(0, 200)[2], P(0, 120)[2], p.z) * pas(P(720, 0)[1], P(640, 0)[1], p.y)
    c = mix(OR, OR_S, max(0.0, 0.25 + 0.55 * t))
    c = mix(c, BRUN_R, 0.55 * haut_)
    c = mix(c, MUSEAU, pas(y0, y1, p.y) * 0.9)
    return mix(c, ARETE, max(0.0, -0.65 * t))


def tete():
    g = cuirasse_(gaine([_huit(CRANE[0])] + [_huit(s) for s in CRANE[1:]] + [_huit(s) for s in LEVRE], _tete_t))
    e = Geo()
    e.add(pointe(P(612, 108), P(604, 38), 0.026), pointe(P(682, 152), P(708, 74), 0.022), pointe(P(742, 236), P(764, 216), 0.013))
    for s in (1, -1):
        e.add(pointe(P(530, 232, 0.066 * s), P(508, 226, 0.086 * s), 0.018), pointe(P(562, 312, 0.036 * s), P(546, 328, 0.050 * s), 0.014),
              pointe(P(676, 336, 0.034 * s), P(664, 340, 0.050 * s), 0.012),
              pointe(P(676, 236, 0.070 * s), P(668, 222, 0.088 * s), 0.011), pointe(P(728, 232, 0.056 * s), P(730, 216, 0.070 * s), 0.011))
    # arêtes de la plaque de joue et du museau
    h, n = [_huit(s) for s in CRANE], Maille()
    ax = [sum(s) / 8 for s in h]
    for s_ in (0, 1):
        k = lambda j: (8 - j) % 8 if s_ else j
        for i, a, l, b, r in ((1, 0, 1, 1, 0.0050), (1, 1, 1, 2, 0.0050), (1, 2, 1, 3, 0.0050), (1, 3, 1, 4, 0.0045), (2, 0, 2, 1, 0.0050), (2, 1, 2, 2, 0.0045),
                              (1, 2, 2, 2, 0.0045), (2, 2, 3, 2, 0.0040), (5, 1, 6, 1, 0.0036), (6, 1, 7, 1, 0.0034), (7, 1, 8, 1, 0.0034)):
            toit(n, h[i][k(a)], h[l][k(b)], (ax[i] + ax[l]) / 2, r)
    return g.add(pose(e), pose(n))


def bouche():
    return cuirasse_(gaine([_huit(s) for s in SOUS], lambda p, g: mix(FOND, MUSEAU, 1.0 if p.z < P(0, 466)[2] else 0.55), grain=2))


def yeux():
    rond = lambda r: [(r * math.cos(math.tau * j / 10), r * math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0225, rond(0.0385), rond(0.0225), srgb("#1b1512"), srgb("#0d0b0a"), srgb("#8a6c4b"), prof=0.0095, pupille=16)


# ----------------------------------------------------------------------------- nageoires : éventails de rayons
def eventail(pied, bord, epais=0.006, r=0.0032, x=None):
    """Voile tendue entre des rayons. pied, bord : autant de points l'un que l'autre ; x : direction de l'épaisseur."""
    X = np.array((1.0, 0, 0)) if x is None else _unit(np.asarray(x, float))
    pied, bord = [np.asarray(p, float) for p in pied], [np.asarray(p, float) for p in bord]
    secs = [[p + X * epais * 0.5, p + (q - p) * 0.4 + X * epais * 0.4, q + X * epais * 0.22, q - X * epais * 0.22, p + (q - p) * 0.4 - X * epais * 0.4, p - X * epais * 0.5] for p, q in zip(pied, bord)]
    m = cage(secs, DUR)
    for k, (idx, _) in enumerate(m.f):
        ce = sum((m.v[i] for i in idx), Vector()) / 3
        pres = min(np.linalg.norm(np.array(ce) - (p + (q - p) * 0.2)) / np.linalg.norm(q - p) for p, q in zip(pied, bord))
        m.fc[k] = mix(VOILE, OR, (0.50 if pres < 0.22 else 0.08) + 0.14 * _b((abs(ce.x), ce.y, ce.z), 4))
    for p, q in zip(pied, bord):
        m.add(boudin([tuple(p) + (r * 1.5,), tuple(p + (q - p) * 0.5) + (r * 1.1,), tuple(q + (q - p) * 0.03) + (r * 0.5,)], lambda t, j, p_: RAIE, n=4, nuance=0.08))
    return m


def dos():
    pied = [P(300 - 34 * math.sin(math.pi * (0.15 + 0.7 * t)) + 0, 606 + 146 * t) for t in np.linspace(0, 1, 10)]
    bord = [P(*q) for q in ((158, 521), (134, 556), (110, 600), (91, 641), (93, 680), (98, 716), (110, 776), (134, 812), (162, 847), (200, 826))]
    return eventail([p + np.array((0, 0.022, 0)) for p in pied], bord, epais=0.008, r=0.0058)


def avant():
    e, c = np.array(EPAULE), np.array(COUDE)
    u = _unit(c - e)
    haut_ = np.array((0, 0.25, 1.0)) / math.hypot(0.25, 1.0)
    n = np.cross(u, haut_)
    # moignon de chair, soudé au flanc, puis l'éventail
    m = cuirasse_(peindre(cage([[e - u * 0.022 + s * haut_ * 0.020 + t * n * 0.012 for s, t in ((1, 0), (0, 1), (-1, 0), (0, -1))], [e + u * 0.012 + s * haut_ * 0.017 + t * n * 0.009 for s, t in ((1, 0), (0, 1), (-1, 0), (0, -1))],
                             [c + u * 0.004 + s * haut_ * 0.015 + t * n * 0.005 for s, t in ((1, 0), (0, 1), (-1, 0), (0, -1))]]), lambda p, n_: mix(OR, BRUN_R, 0.5), 0.1))
    T = np.linspace(-1, 1, 7)
    b = eventail([c - u * 0.006 + haut_ * 0.014 * t for t in T], [c + u * (0.044 - 0.012 * t * t) + haut_ * 0.032 * t for t in T], epais=0.005, r=0.0022, x=n)
    return m, b


def queue():
    k = NT
    return tube(k, k + 3, 0.82, 0.965, grain=7), tube(k + 4, k + 7, 0.84, 0.965, grain=8), tube(k + 8, len(RANG) - 1, 0.84, 0.0, taille_=0.95, grain=9)


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", tuple(float(x) for x in P(640, 130, 0.045)))])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("dos"):
        a.piece("dos", DOS, [("Dos", dos(), DOS, None)])
    if veut("avant"):
        h, b = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
