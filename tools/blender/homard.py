"""Homard : modèle définitif, d'après l'artwork 14 (en bas au milieu). Repère commun : x gauche, y avant, z haut ;
le sol est ici à z = SOL, sous l'origine : la hauteur en jeu vient des pattes.

Une armure : tout est en plaques rigides à grands plans (Robe cuirassée, alpha 0,8), cernées d'orange. Le sillon qui sépare la tête du
tronc est le vrai sillon cervical. `avant` porte la pince, deux modèles dans le même fichier : broyeuse à gauche (« Foot »), coupeuse à
droite (« FootD ») ; le doigt mobile est un volet. `arriere` porte quatre pattes par côté, chacune une chaîne d'os raide (catégorie
« pattes » : le jeu les fait marcher une à une). `queue` : l'abdomen, six anneaux qui se recouvrent et l'éventail. Antennes en `cornes`.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from hippocampe import cuirasse_
from veilleur import en_place as _en_place  # noqa: F401  (même pose d'une pièce à plusieurs nœuds)

A = "homard"

BLEU = srgb("#333c4d")
BLEU_C = srgb("#525c6d")
BLEU_N = srgb("#1e2530")
BRUN = srgb("#4a3a2f")
ROUILLE = srgb("#72492c")
ORANGE = srgb("#966139")
BOUT = srgb("#b87f50")
CREME = srgb("#b8966f")
NUIT = srgb("#171517")
ROUGE = srgb("#8f4437")
ROUGE_S = srgb("#5c2b26")
DENT = srgb("#d9b48a")

SOL = -0.110
COU = TETE = (0.0, 0.030, 0.345)
CORPS = (0.0, -0.130, 0.350)
QUEUE, DOS = (0.0, -0.290, 0.372), (0.0, -0.130, 0.480)
EPAULE, HANCHE = (0.078, 0.190, 0.262), (0.080, -0.060, 0.240)
COUDE, POIGNET = (0.240, 0.268, 0.322), (0.312, 0.372, 0.268)
MACHOIRE = (0.0, 0.235, 0.285)
OEIL = (0.056, 0.338, 0.398)
FRONT = (0.052, 0.350, 0.335)

HAUT = courbe([(-0.36, 0.480), (-0.28, 0.496), (-0.15, 0.503), (0.0, 0.494), (0.10, 0.478), (0.20, 0.456), (0.30, 0.432), (0.38, 0.418)])
BAS = courbe([(-0.36, 0.262), (-0.28, 0.238), (-0.15, 0.218), (0.0, 0.212), (0.10, 0.216), (0.20, 0.236), (0.30, 0.268), (0.38, 0.305)])
LARGE = courbe([(-0.36, 0.104), (-0.28, 0.122), (-0.15, 0.136), (0.0, 0.136), (0.10, 0.127), (0.20, 0.110), (0.30, 0.084), (0.38, 0.058)])
MILIEU = courbe([(-0.36, 0.360), (-0.15, 0.345), (0.0, 0.340), (0.20, 0.345), (0.38, 0.362)])


def _bruit(p, f, g):
    x, y, z = abs(p[0]) * f, p[1] * f, p[2] * f
    return (math.sin(1.7 * x + 2.3 * y + g) + math.sin(2.9 * y - 1.9 * z + 2.1 * g) + math.sin(2.3 * z + 1.3 * x - 1.2 * y + 0.7 * g)) / 3


def ecaille(p, n, rouge=0.0):
    """Bleu nuit nuancé, éclairé sur le dessus, piqué de rouille ; `rouge` de 0 à 1 : vers l'orange des pointes."""
    q = (abs(p[0]), p[1], p[2])
    t = 0.55 * _bruit(p, 21, 2.0) + 0.75 * _alea(q, 7)
    c = mix(BLEU, BLEU_C, min(1.0, 0.70 * t)) if t > 0 else mix(BLEU, BLEU_N, min(1.0, -0.75 * t))
    c = mix(c, BLEU_C, 0.22 * max(0.0, n[2]))
    c = mix(c, mix(BLEU_N, BRUN, 0.5), 0.75 * pas(-0.15, -0.75, n[2]))
    if _alea(q, 13) > 0.80:
        c = mix(c, ROUILLE, 0.45)
    return mix(c, mix(ROUILLE, ORANGE, 0.35 + 0.65 * _alea(q, 5)), min(1.0, max(0.0, rouge)))


# ----------------------------------------------------------------------------- petites formes
def cone(p, n, h, r, col=None, enfonce=0.3, pan=5):
    """Tubercule ou épine : cône trapu posé sur la plaque. p : pied, n : sens."""
    p, n = np.asarray(p, float), _unit(np.asarray(n, float))
    c = col or (lambda t, j, q: mix(ORANGE, BOUT, 0.2 + 0.8 * t))
    ax = (1, 0, 0) if abs(n[0]) < 0.8 else (0, 1, 0)
    return boudin([tuple(p - n * h * enfonce) + (r,), tuple(p + n * h * 0.45) + (r * 0.62,), tuple(p + n * h) + (0.0,)], c, n=pan, axe=ax, mat=ROBE, nuance=0.14)


def miroite(g):
    return g.copy().add(g.mirrored())


def mouchetures(vol, zone, n, graine, taille_=(0.005, 0.013), tons=(ROUILLE, CREME), haut=0.0010, cote=None):
    """Éclats clairs semés sur la carapace : petits losanges plats, posés. zone : (lo, hi) d'où l'on part, projeté sur la surface."""
    r = np.random.RandomState(graine)
    lo, hi = (np.array(q, float) for q in zone)
    g = Geo()
    for _ in range(n):
        p, no = vol.poser(tuple(lo + (hi - lo) * r.rand(3)))
        p, no = np.array(p), np.array(no)
        if cote and not cote(p, no):
            continue
        u = _unit(np.cross(no, r.normal(size=3)))
        w = np.cross(no, u)
        L = r.uniform(*taille_)
        m = 5
        rr = [L * r.uniform(0.55, 1.1) for _ in range(m)]
        tour = [p + (u * math.cos(math.tau * j / m) * 1.35 + w * math.sin(math.tau * j / m) * 0.75) * rr[j] for j in range(m)]
        c = mix(*tons, float(r.rand()))
        bas = [g.vert(q - no * 0.004, (1, 1, 1)) for q in tour]
        top = [g.vert(q + no * haut, (1, 1, 1)) for q in tour]
        o = g.vert(p + no * haut * 1.6, (1, 1, 1))
        for j in range(m):
            k = (j + 1) % m
            for t in ((bas[j], bas[k], top[k]), (bas[j], top[k], top[j]), (top[j], top[k], o)):
                a, b, d = (g.v[i] for i in t)
                if (b - a).cross(d - a).dot((a + b + d) / 3 - Vector(p - no * 0.003)) < 0:
                    t = (t[0], t[2], t[1])
                g.fc[len(g.f)] = tuple(min(1, x * (1 + 0.08 * float(r.normal()))) for x in c)
                g.face(t, ROBE)
    return g


# ----------------------------------------------------------------------------- carapace
def sillon(p):
    """Positif en avant du sillon cervical : il part du dos, recule un peu sur le flanc, puis plonge vers l'avant sous la joue."""
    z = p[..., 2]
    y = np.interp(z, [0.20, 0.25, 0.30, 0.36, 0.42, 0.47, 0.51], [0.185, 0.130, 0.070, 0.020, 0.004, 0.018, 0.034])
    return p[..., 1] - y


def tronc():
    v = fuseau(HAUT, BAS, LARGE, MILIEU, -0.315, 0.26, carre=2.25)
    v.chain([((0, -0.30, 0.492), 0.016), ((0, 0.0, 0.490), 0.012)], k=0.03)          # carène du dos
    # le bord avant suit le sillon ; dessous, le plastron continue jusque sous la bouche
    v.tranche(lambda p: 0.8 * np.maximum(-sillon(p), 0.262 - p[..., 2] - 0.25 * np.abs(p[..., 0])), k=0.004)
    v.ell((0, 0.02, 0.238), (0.088, 0.235, 0.034), k=0.02)
    return v


def corps():
    v = tronc()

    def robe(p, n):
        c = ecaille(p, n)
        c = mix(c, mix(BRUN, NUIT, 0.35), pas(-0.45, -0.8, n.z))
        # rebord arrière et rebord bas : liseré rouille
        c = mix(c, mix(ROUILLE, ORANGE, 0.4), 0.85 * pas(-0.285, -0.305, p.y) * (1 if n.z > -0.5 else 0))
        return mix(c, mix(BRUN, ROUILLE, 0.5), 0.55 * pas(0.262, 0.240, p.z) * pas(-0.8, -0.2, n.z))
    m = cuirasse_(taille(v, 62, 0.0092, robe, nuance=0.13, compact=0.16, doux=0.4))
    g = mouchetures(v, ((0.02, -0.28, 0.27), (0.16, 0.0, 0.50)), 11, 4, taille_=(0.005, 0.017), cote=lambda p, n: n[2] > -0.35 and p[1] < sillon_y(p[2]) - 0.02)
    # hanches des pattes : bourrelets bruns sous le flanc
    for y in (0.085, 0.0, -0.085, -0.170):
        g.add(boudin([(0.050, y, 0.232, 0.030), (0.086, y - 0.004, 0.236, 0.031), (0.104, y - 0.006, 0.236, 0.020)], lambda t, j, p: mix(BRUN, ROUILLE, 0.15 + 0.35 * t), n=6, axe=(0, 1, 0), mat=ROBE, nuance=0.18))
    return m.add(pose(miroite(g)))


def sillon_y(z):
    return float(np.interp(z, [0.20, 0.25, 0.30, 0.36, 0.42, 0.47, 0.51], [0.185, 0.130, 0.070, 0.020, 0.004, 0.018, 0.034]))


def crane():
    v = fuseau(HAUT, BAS, LARGE, MILIEU, -0.045, 0.372, ech=courbe([(-0.05, 0.93), (0.0, 0.965), (0.06, 0.995), (0.4, 1.0)]), carre=2.25)
    v.tranche(lambda p: 0.8 * (sillon(p) + 0.030), k=0.004)
    v.plane((0, 0, 0.250), (0, 0, -1), k=0.01)
    v.cut_ell((0, 0.40, 0.262), (0.075, 0.110, 0.062), k=0.02)                         # chambre de la bouche
    v.cut_ell((0.082, 0.350, 0.398), (0.040, 0.052, 0.030), k=0.012)                   # orbite
    # rostre : lame aiguë, un peu relevée
    v.chain([((0, 0.250, 0.432), 0.030), ((0, 0.340, 0.422), 0.021), ((0, 0.420, 0.424), 0.011), ((0, 0.478, 0.432), 0.004)], k=0.022)
    v.chain([((0.046, 0.215, 0.440), 0.012), ((0.040, 0.300, 0.430), 0.012), ((0.026, 0.380, 0.424), 0.008)], k=0.014)  # arêtes du rostre
    v.ell((0.075, 0.120, 0.330), (0.050, 0.085, 0.060), k=0.05)                       # joue
    return v


def tete():
    v = crane()

    def zone(p, n):
        # plaque crème derrière la joue, le long du sillon
        s = p.y - sillon_y(p.z)
        if 0.004 < s < 0.030 + 0.010 * math.sin(60 * p.z) and 0.268 < p.z < 0.405 and p.x > 0.06:
            return "creme"
        return "bleu"

    def robe(p, n):
        if zone(p, n) == "creme":
            return mix(CREME, ORANGE, 0.25 + 0.2 * _alea((p.x, p.y, p.z), 3))
        c = ecaille(p, n)
        c = mix(c, mix(BRUN, NUIT, 0.3), pas(-0.35, -0.75, n.z))
        c = mix(c, mix(ROUILLE, BRUN, 0.4), 0.75 * pas(0.330, 0.372, p.y) * pas(0.415, 0.40, p.z))
        return mix(c, mix(ORANGE, ROUILLE, 0.35), 0.85 * pas(0.36, 0.45, p.y))
    m = cuirasse_(taille(v, 74, 0.0070, robe, zone, nuance=0.13, compact=0.16, doux=0.35))
    g = Geo()
    # épines du rostre, du front et des joues
    for x, y, z, d, h, r in ((0.024, 0.425, 0.427, (0.75, 0.55, 0.35), 0.020, 0.0060), (0.034, 0.385, 0.429, (0.75, 0.50, 0.42), 0.024, 0.0070), (0.043, 0.340, 0.436, (0.7, 0.45, 0.55), 0.026, 0.0080),
                             (0.050, 0.290, 0.444, (0.6, 0.45, 0.65), 0.022, 0.0075), (0.054, 0.235, 0.452, (0.5, 0.4, 0.75), 0.018, 0.0070), (0.078, 0.300, 0.392, (0.75, 0.65, 0.15), 0.024, 0.0085),
                             (0.098, 0.225, 0.352, (0.8, 0.60, 0.0), 0.020, 0.0085)):
        p, _ = v.poser((x, y, z))
        g.add(cone(p, d, h, r))
    g.add(mouchetures(v, ((0.02, 0.04, 0.28), (0.14, 0.30, 0.48)), 9, 9, taille_=(0.005, 0.014), cote=lambda p, n: n[2] > -0.3 and p[1] > sillon_y(p[2]) + 0.03))
    m.add(pose(miroite(g)))
    return m.add(pose(cone((0, 0.474, 0.4315), (0, 1, 0.18), 0.022, 0.0052)))


# ----------------------------------------------------------------------------- yeux, bouche
def yeux():
    """Globe noir sur un pédoncule court, cerné d'un anneau d'écaille."""
    g = Geo()
    R, n = 0.0225, 12

    def rang(x, r, col):
        return [g.vert((x, r * math.cos(math.tau * j / n), r * math.sin(math.tau * j / n)), col) for j in range(n)]
    noir, eclat = srgb("#0c0b0d"), srgb("#2c2d36")
    rows = [rang(-0.030, 0.013, BRUN), rang(-0.004, 0.0165, BRUN), rang(-0.003, 0.0265, ROUILLE), rang(0.006, 0.0255, ORANGE), rang(0.007, 0.0205, NUIT)]
    for a in (8, 34, 60):
        t = math.radians(a)
        rows.append(rang(0.009 + R * math.sin(t) * 1.02, R * math.cos(t), noir if a > 10 else eclat))
    for a, b in zip(rows, rows[1:]):
        for j in range(n):
            k = (j + 1) % n
            g.face((a[j], a[k], b[k]), DUR), g.face((a[j], b[k], b[j]), DUR)
    o = g.vert((0.009 + R * 1.03, 0, 0), noir)
    for j in range(n):
        g.face((rows[-1][j], rows[-1][(j + 1) % n], o), DUR)
    d = Vector((0.72, 0.30, 0.62)).normalized()
    c = Vector((0.009, 0, 0)) + d * R * 1.035
    e1 = d.cross(Vector((0, 0, 1))).normalized() * R * 0.15
    e2 = d.cross(e1).normalized() * R * 0.15
    g.face([g.vert(c + w, (0.62, 0.64, 0.68)) for w in (e1, e2, -e1, -e2)], DUR)
    return g


def bouche():
    """Pièces buccales : deux mandibules sombres sous un labre, et les grandes pattes-mâchoires repliées devant, qui pendent."""
    v = Volume()
    v.ell((0, 0.225, 0.286), (0.058, 0.055, 0.030), k=0)
    v.ell((0, 0.275, 0.292), (0.040, 0.034, 0.024), k=0.02)
    m = cuirasse_(taille(v, 14, 0.0068, lambda p, n: mix(BRUN, NUIT, 0.35 + 0.3 * _alea((abs(p.x), p.y, p.z), 2)), nuance=0.15, compact=0.3))
    g = Geo()
    ton = lambda a, b: lambda t, j, p: mix(a, b, 0.5 + 0.5 * _alea((abs(p[0]), p[1], p[2]), 8)) if t < 0.80 else ORANGE
    P = [(0.044, 0.215, 0.280), (0.052, 0.268, 0.244), (0.040, 0.318, 0.238), (0.022, 0.336, 0.272), (0.014, 0.330, 0.300)]
    for i, r in enumerate((0.0190, 0.0175, 0.0135, 0.0095)):
        a, b = np.array(P[i]), np.array(P[i + 1])
        q = lambda t: tuple(a + (b - a) * t)
        k = [(q(0.0), 0.70), (q(0.16), 1.0), (q(0.78), 0.96), (q(0.98), 0.72 if i < 3 else 0.10)]
        g.add(boudin([p + (r * s,) for p, s in k], ton(BRUN, BLEU_N if i < 2 else ROUILLE), n=5, axe=(1, 0, 0), mat=ROBE, nuance=0.16))
    # petites pattes-mâchoires derrière
    g.add(boudin([(0.020, 0.250, 0.272, 0.010), (0.026, 0.290, 0.250, 0.009), (0.016, 0.310, 0.262, 0.006), (0.010, 0.306, 0.282, 0.0)], ton(ROUILLE, BRUN), n=5, mat=ROBE, nuance=0.16))
    g = miroite(g)
    m.add(pose(g))
    d = Geo()
    for s in (1, -1):
        d.add(boudin([(s * 0.026, 0.262, 0.274, 0.012), (s * 0.018, 0.288, 0.268, 0.010), (s * 0.004, 0.300, 0.270, 0.0)], lambda t, j, p: mix(NUIT, DENT, t * 0.9), n=5))
    return m.add(d)


# ----------------------------------------------------------------------------- antennes
ANT = [(0.052, 0.352, 0.334), (0.078, 0.410, 0.352), (0.098, 0.520, 0.440), (0.128, 0.660, 0.545), (0.178, 0.820, 0.610), (0.245, 0.985, 0.600), (0.320, 1.120, 0.520), (0.390, 1.215, 0.400), (0.440, 1.270, 0.270)]
ANTL = [(0.022, 0.385, 0.372), (0.030, 0.425, 0.400), (0.048, 0.490, 0.480), (0.076, 0.555, 0.575), (0.112, 0.610, 0.665), (0.150, 0.650, 0.735)]


def fouet(J, r0, r1, n=5, m=2):
    pts = lisse([p + (r0 + (r1 - r0) * (i / (len(J) - 1)) ** 0.75,) for i, p in enumerate(J)], m)
    g = cage([_ronde(pts, i, n) for i in range(len(pts))])
    L = len(pts) - 1
    for k in range(len(g.f)):
        t = (k // (2 * n)) / L
        c = mix(ROUGE_S, ROUGE, pas(0.0, 0.25, t)) if k // (2 * n) % 2 else mix(ROUGE, ORANGE, 0.18)
        g.fc[k] = tuple(x * (1 + 0.10 * _alea((k, 1, 2), 3)) for x in mix(c, ROUGE_S, 0.45 * pas(0.6, 1.0, t)))
    return cuirasse_(g)


def _ronde(pts, i, n, sx=1.0, haut=(0, 0, 1)):
    p = np.asarray(pts[i], float)
    a, b = np.asarray(pts[max(i - 1, 0)], float)[:3], np.asarray(pts[min(i + 1, len(pts) - 1)], float)[:3]
    ax = _unit(b - a)
    s = _unit(np.cross(ax, haut))
    u = np.cross(s, ax)
    return [p[:3] + (s * math.cos(math.tau * j / n) * sx + u * math.sin(math.tau * j / n)) * p[3] for j in range(n)]


def pedoncule():
    """Base des antennes : trois gros articles crème et rouille, et l'écaille pointue qui les couvre."""
    g = Geo()
    P = [(0.040, 0.318, 0.334, 0.022), (0.060, 0.352, 0.334, 0.0225), (0.071, 0.383, 0.341, 0.0190), (0.079, 0.412, 0.353, 0.0150)]
    for i, (a, b) in enumerate(zip(P, P[1:])):
        a, b = np.array(a), np.array(b)
        k = [(0.0, 0.78), (0.18, 1.02), (0.82, 1.05), (1.0, 0.74)]
        g.add(boudin([tuple(a[:3] + (b - a)[:3] * t) + (a[3] * s,) for t, s in k], lambda t, j, p, i=i: mix(CREME, ORANGE, 0.4) if t > 0.6 else mix(BRUN, ROUILLE, 0.3 + 0.25 * i), n=6, axe=(0, 0, 1), mat=ROBE, nuance=0.18))
    g.add(boudin([(0.066, 0.340, 0.346, 0.013), (0.090, 0.378, 0.354, 0.012), (0.103, 0.418, 0.366, 0.0)], lambda t, j, p: mix(BLEU, ORANGE, 0.25 + 0.6 * t), n=5, plat=0.45, axe=(0.8, -0.5, 0), mat=ROBE, nuance=0.14))
    g.add(boudin([(0.016, 0.352, 0.366, 0.0105), (0.024, 0.392, 0.378, 0.0105), (0.030, 0.424, 0.399, 0.0080)], lambda t, j, p: mix(BRUN, ROUILLE, 0.3 + 0.4 * t), n=5, axe=(1, 0, 0), mat=ROBE, nuance=0.16))
    return cuirasse_(g)


# ----------------------------------------------------------------------------- pattes articulées
# Quatre pattes par côté : hanche, bout du trochanter, genou, cheville, bout du propode, pointe
PATTES = [
    [(0.088, 0.085, 0.236), (0.152, 0.104, 0.228), (0.284, 0.160, 0.230), (0.348, 0.186, 0.150), (0.388, 0.206, -0.028), (0.384, 0.212, SOL)],
    [(0.090, 0.000, 0.238), (0.156, 0.004, 0.232), (0.306, 0.026, 0.250), (0.380, 0.036, 0.168), (0.430, 0.044, -0.020), (0.430, 0.046, SOL)],
    [(0.090, -0.085, 0.240), (0.154, -0.098, 0.236), (0.298, -0.148, 0.260), (0.368, -0.176, 0.178), (0.418, -0.206, -0.016), (0.420, -0.216, SOL)],
    [(0.086, -0.170, 0.244), (0.142, -0.198, 0.242), (0.256, -0.286, 0.262), (0.312, -0.332, 0.182), (0.354, -0.380, -0.012), (0.358, -0.396, SOL)],
]
GROS = [0.0275, 0.0225, 0.0190, 0.0150, 0.0095]       # demi-épaisseur de chaque article


def patte(k):
    """Une patte : cinq articles à section carrée, étranglés aux jointures, chacun fini par un anneau orange ; une griffe au bout."""
    J = [np.array(p) for p in PATTES[k]]
    secs, tons = [], []
    for i in range(5):
        a, b = J[i], J[i + 1]
        r = GROS[i] * (0.96 if k in (0, 3) else 1.0)
        L = np.linalg.norm(b - a)
        if i == 4:
            prof = [(0.03, 0.80, "joint"), (0.14, 1.05, "griffe"), (0.55, 0.62, "griffe"), (1.0, 0.10, "griffe")]
        else:
            c = 0.018 / L
            prof = [(0.6 * c, 0.70, "joint"), (1.3 * c, 0.98, "ecaille"), (0.45, 1.02, "ecaille"), (1 - 2.0 * c, 0.94, "ecaille"), (1 - 1.7 * c, 1.12, "anneau"), (1 - 0.7 * c, 1.04, "anneau"), (1 - 0.3 * c, 0.70, "joint")]
            if i == 0:
                prof = [(-0.25, 0.90, "coxa"), (0.10, 1.02, "coxa"), (0.60, 0.96, "coxa"), (0.74, 1.06, "anneau"), (0.92, 0.98, "anneau"), (0.97, 0.70, "joint")]
        ax = _unit(b - a)
        s = _unit(np.cross(ax, (0, 0.15, 1.0)) if abs(ax[2]) < 0.9 else np.cross(ax, (0.9, 0, 0.1)))
        if secs and np.dot(s, vieux) < 0:
            s = -s
        vieux = s
        u = np.cross(ax, s)
        for t, e, nom in prof:
            p = a + (b - a) * t
            secs.append([p + (s * math.cos(math.tau * (j + 0.5) / 6) * 0.86 + u * math.sin(math.tau * (j + 0.5) / 6)) * r * e for j in range(6)])
            tons.append(nom)
    # l'ordre des coins tourne avec l'article : on recale chaque section sur la précédente
    for q in range(1, len(secs)):
        a, b = secs[q - 1], secs[q]
        ca, cb = sum(a) / 6, sum(b) / 6
        best = min(((d, sens) for d in range(6) for sens in (1, -1)), key=lambda o: sum(np.linalg.norm((a[j] - ca) - (b[(o[1] * j + o[0]) % 6] - cb)) for j in range(6)))
        secs[q] = [b[(best[1] * j + best[0]) % 6] for j in range(6)]
    m = cage(secs)
    for f, (idx, _) in enumerate(m.f):
        r = min(f // 12, len(tons) - 2)
        nom = tons[r + 1] if tons[r + 1] != "joint" or tons[r] == "joint" else tons[r]
        nom = "joint" if tons[r + 1] == "joint" or (tons[r] == "joint" and tons[r + 1] == "joint") else nom
        ce = sum((m.v[i] for i in idx), Vector()) / 3
        q = (ce.x, ce.y, ce.z)
        n = (m.v[idx[1]] - m.v[idx[0]]).cross(m.v[idx[2]] - m.v[idx[0]])
        n = n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))
        c = {"joint": mix(NUIT, BRUN, 0.6), "coxa": mix(BRUN, ROUILLE, 0.30 + 0.25 * _alea(q, 4)), "anneau": mix(ORANGE, CREME, 0.25 + 0.25 * _alea(q, 6)),
             "griffe": mix(ORANGE, ROUILLE, pas(0.045, 0.0, ce.z - SOL) * 0.7), "ecaille": ecaille(q, n, 0.35 if _alea(q, 9) > 0.62 else 0.0)}[nom]
        m.fc[f] = tuple(min(1.0, x * (1 + 0.13 * _alea(q, 3))) for x in c)
    return cuirasse_(m)


# ----------------------------------------------------------------------------- pinces
def repere(a, b, dessus):
    """Repère d'un article : axe de a vers b, travers (vers l'intérieur de la bête), épaisseur (vers le dessus)."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    e = _unit(b - a)
    n = _unit(np.asarray(dessus, float) - e * np.dot(dessus, e))
    w = _unit(np.cross(n, e))
    if w[0] > 0:
        w = -w
    return a, e, w, n


PINCE = {
    # broyeuse : ovale et lourde, molaires rondes
    "Foot": dict(k=1.25, bout=(0.160, 0.860, -0.070), L=0.500, dehors=[(0, -0.036), (0.05, -0.072), (0.12, -0.100), (0.20, -0.108), (0.28, -0.098), (0.36, -0.074), (0.44, -0.034), (0.50, 0.018)],
                 dedans=[(0, 0.036), (0.05, 0.068), (0.12, 0.092), (0.175, 0.096), (0.205, 0.040), (0.25, 0.004), (0.32, -0.010), (0.40, -0.004), (0.46, 0.012), (0.50, 0.026)],
                 epais=[(0, 0.034), (0.06, 0.050), (0.14, 0.060), (0.22, 0.054), (0.30, 0.040), (0.40, 0.026), (0.50, 0.006)],
                 pivot=(0.185, 0.070), d_dehors=[(0.165, 0.092), (0.21, 0.112), (0.27, 0.118), (0.34, 0.106), (0.41, 0.076), (0.475, 0.036)],
                 d_dedans=[(0.165, 0.052), (0.21, 0.056), (0.27, 0.060), (0.34, 0.054), (0.41, 0.040), (0.475, 0.030)], d_epais=[(0.165, 0.030), (0.21, 0.034), (0.30, 0.028), (0.40, 0.018), (0.475, 0.005)],
                 dents=(0.235, 0.455, 9, 0.013, 0.0105)),
    # coupeuse : longue, étroite, dents fines et serrées
    "FootD": dict(k=1.24, bout=(0.215, 0.870, -0.050), L=0.480, dehors=[(0, -0.033), (0.05, -0.058), (0.12, -0.072), (0.20, -0.074), (0.29, -0.064), (0.38, -0.042), (0.45, -0.014), (0.48, 0.008)],
                  dedans=[(0, 0.033), (0.05, 0.054), (0.12, 0.066), (0.165, 0.068), (0.195, 0.024), (0.24, -0.006), (0.32, -0.014), (0.40, -0.010), (0.48, 0.016)],
                  epais=[(0, 0.031), (0.06, 0.043), (0.14, 0.048), (0.22, 0.041), (0.30, 0.031), (0.40, 0.020), (0.48, 0.005)],
                  pivot=(0.172, 0.050), d_dehors=[(0.155, 0.066), (0.20, 0.080), (0.27, 0.082), (0.35, 0.070), (0.42, 0.046), (0.462, 0.024)],
                  d_dedans=[(0.155, 0.034), (0.20, 0.036), (0.27, 0.036), (0.35, 0.032), (0.42, 0.024), (0.462, 0.018)], d_epais=[(0.155, 0.024), (0.20, 0.028), (0.30, 0.022), (0.40, 0.014), (0.462, 0.004)],
                  dents=(0.215, 0.445, 15, 0.0095, 0.0060)),
}
DESSUS = (0.42, -0.10, 1.0)


def _lame(dehors, dedans, epais, y0, y1, carre=1.75):
    """Volume plat aux bords en arête, dans le repère de la pince : y le long, x en travers (vers l'intérieur), z l'épaisseur."""
    d, i, e = courbe(dehors), courbe(dedans), courbe(epais)
    ys = np.linspace(y0 - 0.03, y1 + 0.03, 120)
    D, I, E = (np.array([float(f(y)) for y in ys]) for f in (d, i, e))

    def fn(p):
        y = np.clip(p[..., 1], y0, y1)
        a, b, t = (np.interp(y, ys, c) for c in (D, I, E))
        c, r, t = (a + b) / 2, np.maximum((b - a) / 2, 6e-3), np.maximum(t, 7e-3)
        q = (np.abs((p[..., 0] - c) / r) ** carre + np.abs(p[..., 2] / t) ** carre) ** (1 / carre)
        bout = np.maximum(p[..., 1] - y1, y0 - p[..., 1])
        return np.maximum((q - 1) * np.minimum(r, t) * 0.85, bout)
    v = Volume(False)
    v._push(fn, 0, False, (D.min(), y0, -E.max()), (I.max(), y1, E.max()))
    return v


def pince(nom):
    q = PINCE[nom]
    o, e, w, n = repere(POIGNET, q["bout"], DESSUS)
    k = q["k"]
    ici = lambda p: Vector(tuple(o + (w * p[0] + e * p[1] + n * p[2]) * k))
    L = q["L"]
    fixe = _lame(q["dehors"], q["dedans"], q["epais"], -0.012, L)
    fixe.ell((q["pivot"][1] - 0.012, q["pivot"][0] - 0.010, 0), (0.034, 0.034, courbe(q["epais"])(q["pivot"][0]) * 0.86), k=0.012)    # charnière
    y0 = q["d_dehors"][0][0]
    y1 = q["d_dehors"][-1][0]
    doigt = _lame(q["d_dedans"], q["d_dehors"], q["d_epais"], y0, y1)
    bord_d, bord_i = courbe(q["dehors"]), courbe(q["d_dehors"])

    def robe(p, no):
        c = ecaille((p.x + 3, p.y, p.z), no, 0.92 * pas(0.12, 0.95, p.y / L) + 0.42 * _alea((p.x, p.y, p.z), 6) * pas(0.0, 0.4, p.y / L))
        c = mix(c, mix(BRUN, NUIT, 0.3), 0.55 * pas(-0.2, -0.8, no.z))
        c = mix(c, ORANGE, 0.75 * pas(0.020, 0.006, p.x - float(bord_d(p.y))))
        return mix(c, BOUT, pas(0.86, 1.0, p.y / L))

    def robe_d(p, no):
        t = (p.y - y0) / (y1 - y0)
        c = ecaille((p.x + 3, p.y, p.z), no, 0.35 + 0.55 * t)
        c = mix(c, ORANGE, 0.75 * pas(0.018, 0.005, float(bord_i(p.y)) - p.x))
        return mix(c, BOUT, pas(0.84, 1.0, t))
    grosse = nom == "Foot"
    m = cuirasse_(taille(fixe, 88 if grosse else 72, 0.0056 if grosse else 0.0050, robe, nuance=0.13, compact=0.14, doux=0.3))
    f = cuirasse_(taille(doigt, 26 if grosse else 24, 0.0050 if grosse else 0.0044, robe_d, nuance=0.13, compact=0.14, doux=0.3))
    g, h = Geo(), Geo()
    # tubercules le long du bord interne de la paume, et sur la charnière
    di, de = courbe(q["dedans"]), courbe(q["dehors"])
    for y in (0.030, 0.065, 0.100, 0.135):
        g.add(cone((float(di(y)) - 0.006, y, 0.012), (1, 0.15, 0.5), 0.022, 0.0095))
    for s in (1, -1):
        g.add(cone((q["pivot"][1] - 0.010, q["pivot"][0] - 0.006, s * float(courbe(q["epais"])(q["pivot"][0])) * 0.72), (0.1, 0.1, s), 0.016, 0.017, pan=6))
    d = Geo()
    a, b, N, ht, r = q["dents"]
    ton = lambda t, j, p: mix(ORANGE, DENT, 0.35 + 0.65 * t)
    for i in range(N):
        y = a + (b - a) * (i + 0.5) / N
        g_ = (1.0 - 0.45 * i / N) * (1 + 0.25 * _alea((i, 2, 3), 4 if grosse else 8))
        d.add(cone((float(di(y)) - 0.004, y, 0), (1, -0.1, 0), ht * g_, r * g_, ton))
        y2 = y - 0.35 * (b - a) / N
        if y0 + 0.05 < y2 < y1 - 0.012:
            h.add(cone((float(courbe(q["d_dedans"])(y2)) + 0.004, y2, 0), (-1, -0.1, 0), ht * 0.85 * g_, r * 0.85 * g_, ton))
    g.add(d)
    g.add(mouchetures(fixe, ((-0.09, 0.03, 0.03), (0.08, 0.30, 0.06)), 6, 21, taille_=(0.004, 0.011), cote=lambda p, no: no[2] > 0.3))
    m.add(pose(g))
    f.add(pose(h))
    px, py = q["pivot"][1], q["pivot"][0]
    P = lambda x, y, z=0.0: tuple(float(k) for k in ici((x, y, z)))
    pivot = P(px, py)
    angle = math.radians(30)
    ferme, ouvert = P(px, py + 0.2), P(px + 0.2 * math.sin(angle), py + 0.2 * math.cos(angle))
    return m.mapped(ici), f.mapped(ici), pivot, ferme, ouvert, P(0.0, L)


def bras():
    """Bras de la pince : le mérus, à trois pans, puis le carpe, noueux et épineux."""
    v = Volume(False)
    S, K, W = (np.array(q) for q in (EPAULE, COUDE, POIGNET))
    d = K - S
    v.chain([(tuple(S - d * 0.12), 0.030), (tuple(S + d * 0.25), 0.036), (tuple(S + d * 0.72), 0.047), (tuple(K - d * 0.04), 0.044)], k=0.02)
    h = taille(v, 24, 0.0072, lambda p, n: mix(ecaille(p, n, 0.08), mix(BRUN, ROUILLE, 0.4), pas(0.45, 0.0, float(np.dot(np.array(p) - S, d) / np.dot(d, d)))), nuance=0.14, compact=0.18, doux=0.3)
    e = _unit(d)
    haut = _unit(np.array((0, 0, 1.0)) - e * e[2])
    cote = np.cross(e, haut)
    g = Geo()
    for t, a in ((0.96, 0.4), (0.92, 2.2), (0.94, -0.9), (0.62, 0.9)):
        n = haut * math.cos(a) + cote * math.sin(a)
        p, no = v.poser(tuple(S + d * t + n * 0.045))
        g.add(cone(p, n + e * 0.5, 0.026, 0.0115))
    u = Volume(False)
    c = W - K
    u.chain([(tuple(K - c * 0.02), 0.043), (tuple(K + c * 0.42), 0.056), (tuple(W - c * 0.05), 0.045)], k=0.02)
    b = taille(u, 26, 0.0068, lambda p, n: mix(ecaille(p, n, 0.10), mix(ROUILLE, ORANGE, 0.5), 0.8 * pas(0.82, 0.98, float(np.dot(np.array(p) - K, c) / np.dot(c, c)))), nuance=0.14, compact=0.18, doux=0.3)
    e = _unit(c)
    haut = _unit(np.array((0, 0, 1.0)) - e * e[2])
    cote = np.cross(e, haut)
    k = Geo()
    for t, a, r in ((0.80, 0.5, 0.012), (0.82, 1.4, 0.013), (0.45, 1.0, 0.012), (0.78, -0.5, 0.012), (0.36, 0.1, 0.011), (0.80, 2.4, 0.012)):
        n = haut * math.cos(a) + cote * math.sin(a)
        p, no = u.poser(tuple(K + c * t + n * 0.055))
        k.add(cone(p, n + e * 0.35, 0.026, r))
    return cuirasse_(h).add(pose(g)), cuirasse_(b).add(pose(k))


# ----------------------------------------------------------------------------- abdomen
# Bords avant des six anneaux puis du telson : (y, z) du dos, demi-largeur, hauteur du flanc
ARC = [(-0.285, 0.490, 0.114, 0.152), (-0.385, 0.520, 0.120, 0.162), (-0.488, 0.530, 0.119, 0.160), (-0.588, 0.514, 0.114, 0.152), (-0.680, 0.474, 0.107, 0.142), (-0.756, 0.414, 0.099, 0.128), (-0.812, 0.338, 0.088, 0.106)]
# demi-section d'un anneau : (part de la largeur, part de la hauteur sous le dos), du dos au dessous
ARCHE = [(0.0, 0.0), (0.46, 0.055), (0.82, 0.26), (1.0, 0.60), (0.90, 0.92), (0.46, 0.97), (0.0, 0.97)]


def _cadre(u):
    """Dos, sens vers le bas de l'anneau, largeur, hauteur à l'abscisse u (0 : premier anneau, 6 : telson)."""
    x = range(len(ARC))
    y, z, w, h = (float(np.interp(u, x, [a[i] for a in ARC])) for i in range(4))
    y1, z1, _, _ = (float(np.interp(u + 0.25, x, [a[i] for a in ARC])) for i in range(4))
    y0, z0, _, _ = (float(np.interp(u - 0.25, x, [a[i] for a in ARC])) for i in range(4))
    t = _unit(np.array((0, y1 - y0, z1 - z0)))
    if np.linalg.norm((y1 - y0, z1 - z0)) < 1e-6:
        t = np.array((0, -1.0, 0))
    bas = np.array((0, -t[2], t[1]))
    return np.array((0, y, z)), (bas if bas[2] < 0 else -bas), t, w, h


def _anneau(u, k=1.0, enfle=0.0):
    d, b, t, w, h = _cadre(u)
    c = d + b * h * 0.5
    pts = [np.array((x * w, 0, 0)) + d + b * z * h for x, z in ARCHE]
    pts += [p * np.array((-1, 1, 1)) for p in pts[-2:0:-1]]
    return [c + (p - c) * k + _unit(p - c) * enfle for p in pts]


def abdomen(i0, i1):
    """Anneaux i0 à i1 : chacun part étroit sous le précédent, s'évase et finit par un rebord orange."""
    secs, tons = [], []
    if i0 > 0:
        secs.append(_anneau(i0 - 0.10, 0.86)), tons.append("creux")
    for i in range(i0, i1):
        for u, k, nom in ((i + 0.02, 0.880, "creux"), (i + 0.28, 0.985, "plaque"), (i + 0.80, 1.050, "plaque"), (i + 0.95, 1.070, "bord"), (i + 0.975, 0.890, "creux")):
            secs.append(_anneau(u, k)), tons.append(nom)
    secs.append(_anneau(i1 + 0.12, 0.84)), tons.append("creux")
    m = cage(secs)
    n = len(secs[0])
    for f, (idx, _) in enumerate(m.f):
        r = min(f // (2 * n), len(tons) - 2)
        nom = tons[r + 1]
        j = (f % (2 * n)) // 2
        ce = sum((m.v[i] for i in idx), Vector()) / 3
        no = (m.v[idx[1]] - m.v[idx[0]]).cross(m.v[idx[2]] - m.v[idx[0]])
        no = no.normalized() if no.length > 1e-12 else Vector((0, 0, 1))
        dessous = 4 <= j <= 7
        q = (abs(ce.x), ce.y, ce.z)
        c = mix(BRUN, ROUILLE, 0.25 + 0.2 * _alea(q, 3)) if dessous else {"creux": mix(NUIT, BLEU_N, 0.4), "plaque": ecaille(q, no), "bord": mix(ORANGE, ROUILLE, 0.35 + 0.3 * _alea(q, 8))}[nom]
        m.fc[f] = tuple(min(1.0, x * (1 + 0.13 * _alea(q, 5))) for x in c)
    cuirasse_(m)
    # plèvres : lobes pointus qui débordent sous le flanc ; dessous, les petites rames
    g = Geo()
    for i in range(i0, i1):
        d, b, t, w, h = _cadre(i + 0.50)
        lob = lambda a, z, x: np.array((x * w, 0, 0)) + d + t * a + b * z * h
        L = 0.060 if i else 0.046
        C = [lob(-0.70 * L, 0.36, 0.86), lob(0.90 * L, 0.36, 0.90), lob(1.12 * L, 0.80, 1.08), lob(0.85 * L, 1.12, 1.04), lob(0.22 * L, 1.30, 0.98), lob(-0.45 * L, 1.14, 0.99), lob(-0.85 * L, 0.78, 1.03)]
        g.add(_ecusson(C, 0.012, lambda p, bord: mix(ORANGE, ROUILLE, 0.35) if bord else ecaille((abs(p[0]), p[1], p[2]), (0.7, 0, 0.3), 0.10)))
        if 0 < i < 5:
            a, z = d + b * h * 0.92, 0.0
            p = a + np.array((0.045, 0, 0))
            g.add(boudin([tuple(p) + (0.012,), tuple(p + b * 0.050 - t * 0.012 + np.array((0.014, 0, 0))) + (0.020,), tuple(p + b * 0.098 + t * 0.004 + np.array((0.020, 0, 0))) + (0.0,)], lambda s, j, q: mix(BRUN, ROUILLE, 0.35 + 0.3 * s), n=5, plat=0.28, axe=(1, 0, 0), mat=ROBE, nuance=0.16))
    return m.add(pose(miroite(g)))


def _ecusson(C, ep, ton, vers=None):
    """Plaque bombée au contour donné, bord franc : cœur, liseré, tranche. Épaisse de `ep`, tournée vers les x positifs."""
    C = [np.asarray(p, float) for p in C]
    n = len(C)
    c = sum(C) / n
    no = np.zeros(3)
    for a, b in zip(C, C[1:] + C[:1]):
        no += np.cross(a - c, b - c)
    no = _unit(no)
    no = no if np.dot(no, vers if vers is not None else (1, 0, 0.001)) > 0 else -no
    g = Geo()
    rangs = [[p - no * ep for p in C], C, [c + (p - c) * 0.87 + no * ep * 0.40 for p in C]]
    ids = [[g.vert(p, (1, 1, 1)) for p in r] for r in rangs]
    o, o2 = g.vert(c + no * ep * 0.75, (1, 1, 1)), g.vert(c - no * ep, (1, 1, 1))
    tris = []
    for r, (a, b) in enumerate(zip(ids, ids[1:])):
        for j in range(n):
            k = (j + 1) % n
            tris += [((a[j], a[k], b[k]), r < 2), ((a[j], b[k], b[j]), r < 2)]
    tris += [((ids[-1][j], ids[-1][(j + 1) % n], o), False) for j in range(n)] + [((ids[0][(j + 1) % n], ids[0][j], o2), True) for j in range(n)]
    for t, bord in tris:
        a, b, d = (g.v[i] for i in t)
        ce = (a + b + d) / 3
        if (b - a).cross(d - a).dot(ce - Vector(tuple(c - no * ep * 0.4))) < 0:
            t = (t[0], t[2], t[1])
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.12 * _alea((abs(ce.x), ce.y, ce.z), 6))) for x in ton(ce, bord))
        g.face(t, ROBE)
    return g


def eventail():
    """Telson et uropodes : cinq pales en éventail, bordées d'orange, qui plongent vers le sol."""
    d, b, t, w, h = _cadre(6)
    a = _unit(np.array((0, -0.72, -0.69)))                         # sens de l'éventail
    n = np.array((0, -a[2], a[1]))
    n = n if n[2] > 0 else -n
    o = d + b * h * 0.42
    g = Geo()
    ton = lambda p, bord: mix(ORANGE, ROUILLE, 0.30) if bord else ecaille((abs(p[0]), p[1], p[2]), (0.1, 0, 0.6), 0.10)

    def pale(ang, L, la, dz, x0):
        s = math.sin(ang)
        e = _unit(a * math.cos(ang) + np.array((s, 0, 0)))
        c = _unit(np.cross(n, e))
        q = o + np.array((x0, 0, 0)) + n * dz
        return [q + c * la * 0.42, q + e * L * 0.35 + c * la * 0.86, q + e * L * 0.72 + c * la * 0.98, q + e * L * 0.95 + c * la * 0.62, q + e * L,
                q + e * L * 0.95 - c * la * 0.62, q + e * L * 0.72 - c * la * 0.98, q + e * L * 0.35 - c * la * 0.86, q - c * la * 0.42]
    paires = Geo()
    paires.add(_ecusson(pale(0.78, 0.262, 0.072, -0.016, 0.036), 0.011, ton, n))
    paires.add(_ecusson(pale(0.38, 0.285, 0.070, -0.006, 0.024), 0.011, ton, n))
    g.add(miroite(paires))
    g.add(_ecusson(pale(0.0, 0.275, 0.066, 0.006, 0.0), 0.013, ton, n))
    return pose(g)


Q2, Q3 = (0.0, -0.488, 0.450), (0.0, -0.680, 0.404)


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=38, roll=4, pitch=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    t = tete() if veut("tete") or veut("cornes") else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.062, 0.170, 0.452))])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("cornes"):
        n, vides = [("Corne", pedoncule(), FRONT, None)], []
        for k, (J, r0, r1) in enumerate(((ANT, 0.0125, 0.0022), (ANTL, 0.0070, 0.0016)), 1):
            n.append(("Bras%d" % k, fouet(J, r0, r1), J[0], None))
            vides += [("Os%d_%d" % (k, i), p, "Os%d_%d" % (k, i - 1) if i else None) for i, p in enumerate(J)]
        pose_sur(a, "cornes", n, vides, t, FRONT)
    if veut("avant"):
        h, b = bras()
        noeuds, vides = [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper")], []
        for nom, volet in (("Foot", 1), ("FootD", 2)):
            m, f, pivot, ferme, ouvert, bout = pince(nom)
            noeuds += [(nom, m, POIGNET, "Lower"), ("Volet%d" % volet, f, pivot, nom)]
            vides += [("Ferme%d" % volet, ferme, "Volet%d" % volet), ("Ouvert%d" % volet, ouvert, "Volet%d" % volet)]
            if nom == "Foot":
                vides.append(("FootTip", bout, "Foot"))
        a.piece("avant", EPAULE, noeuds, vides)
    if veut("arriere"):
        n, vides = [], []
        for k in range(4):
            J = PATTES[k]
            n.append(("Bras%d" % (k + 1), patte(k), J[0], None))
            vides += [("Os%d_%d" % (k + 1, i), J[i], "Os%d_%d" % (k + 1, i - 1) if i else None) for i in range(6)]
        a.piece("arriere", HANCHE, n, vides)
    if veut("queue"):
        a.piece("queue", QUEUE, [("Seg1", abdomen(0, 2), QUEUE, None), ("Seg2", abdomen(2, 4), Q2, "Seg1"), ("Seg3", abdomen(4, 6).add(eventail()), Q3, "Seg2")])
    for p in a.pieces:
        for n in p.nodes:
            if n["kind"] == "mesh":
                n["geo"].dehors = True
    return a


def pose_sur(a, typ, noeuds, vides, t, p):
    """`veilleur.en_place` mesure le siège depuis sa propre tête : on affiche ici celui du homard."""
    _en_place(a, typ, noeuds, vides, t, p)
    s = a.origine[typ] - Vector(TETE)
    print("[cornes] homard, a recopier : siege=(%.4f, %.4f, %.4f)" % (s.x, s.z, s.y))


def pieces():
    return animal().pieces
