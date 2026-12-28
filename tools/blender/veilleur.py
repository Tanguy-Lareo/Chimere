"""Veilleur d'ailleurs : quadrupède massif caché derrière un bouclier d'os, d'après l'artwork 15 (en bas à gauche). Repère : x gauche, y avant, z haut, sol z = 0.

Fermé, on ne voit qu'un masque : une étrave, une collerette plaquée sur les épaules, six pédoncules à bourgeon qui guettent. Tout s'ouvre :
- « Volet1 », « Volet2 »... : pans mobiles (collerette, et les deux portes qui cachent la gueule). Chacun porte deux nœuds vides, « Ferme1 » et
  « Ouvert1 » : le jeu tourne le volet de la première direction vers la seconde (ProceduralWalker.Antennes.cs).
- « Bras1 » et ses « Os1_0 »... : bras souples, comme ceux du poulpe, mais portés par une pièce de tête : ils ondulent au lieu de ramper.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from blinde import sym_, tuile
from coureur import colore, dalle, fend, fut, griffe_pans, souligne

A = "veilleur"

NOIR = srgb("#0d0a09")
OS_C, OS, OS_S = srgb("#b3a48b"), srgb("#867864"), srgb("#4f4539")
ROUILLE_C, ROUILLE, ROUILLE_S = srgb("#8f5b4b"), srgb("#6d4236"), srgb("#38231d")
VERT_C, VERT, VERT_S = srgb("#68745e"), srgb("#465240"), srgb("#283027")
BRUN_C, BRUN, BRUN_S = srgb("#8a6c48"), srgb("#5c4730"), srgb("#2c2118")
PIED_C, PIED = srgb("#7a5647"), srgb("#553b31")
CHAIR, CHAIR_S = srgb("#6b211c"), srgb("#30100e")
DENT, DENT_P = srgb("#a3967c"), srgb("#d9ceb4")

# y, dessus, dessous, demi-largeur, hauteur du plus large
PROFIL = [(-0.929, 0.395, 0.340, 0.022, 0.368), (-0.826, 0.505, 0.375, 0.080, 0.436), (-0.705, 0.640, 0.420, 0.142, 0.530), (-0.585, 0.765, 0.440, 0.205, 0.600), (-0.456, 0.855, 0.415, 0.262, 0.630),
          (-0.310, 0.912, 0.380, 0.304, 0.640), (-0.138, 0.938, 0.355, 0.328, 0.640), (0.060, 0.942, 0.350, 0.332, 0.644), (0.240, 0.926, 0.365, 0.312, 0.650), (0.380, 0.895, 0.410, 0.265, 0.662),
          (0.480, 0.865, 0.470, 0.212, 0.675), (0.580, 0.835, 0.520, 0.160, 0.688), (0.660, 0.810, 0.545, 0.135, 0.690)]
DEMI = [(0.0, 1.0), (0.40, 0.93), (0.78, 0.66), (1.0, 0.14), (0.94, -0.40), (0.60, -0.84), (0.0, -1.0)]

CORPS, COU, TETE, QUEUE, Q2, Q3 = (0, 0, 0.640), (0, 0.420, 0.670), (0, 0.570, 0.690), (0, -0.480, 0.640), (0, -0.670, 0.545), (0, -0.800, 0.455)
DOS = (0, 0.020, 0.900)
EPAULE, COUDE, POIGNET = (0.270, 0.300, 0.610), (0.270, 0.235, 0.385), (0.270, 0.315, 0.125)
HANCHE, GENOU, CHEVILLE = (0.270, -0.290, 0.610), (0.270, -0.215, 0.385), (0.270, -0.335, 0.125)
MACHOIRE = (0, 0.655, 0.500)
OEIL = (0.1280, 0.772, 0.668)
FRONT, NUQUE = (0.110, 0.660, 0.830), (0.150, 0.610, 0.740)


# ----------------------------------------------------------------------------- la peau : cou, tronc, queue
def _rang(y):
    return [float(np.interp(y, [p[0] for p in PROFIL], [p[k] for p in PROFIL])) for k in (1, 2, 3, 4)]


def peau(y, u):
    """Point de la peau : y le long de l'échine, u de 0 (arête du dos) à 6 (milieu du ventre), par la gauche."""
    h, b, w, m = _rang(y)
    a, t = abs(u), range(7)
    x, v = float(np.interp(a, t, [d[0] for d in DEMI])), float(np.interp(a, t, [d[1] for d in DEMI]))
    return np.array((math.copysign(1.0, u) * x * w, y, m + (v * (h - m) if v > 0 else v * (m - b))))


def dehors(y, u):
    n = np.cross(peau(y, u + 0.8) - peau(y, u - 0.8), peau(y + 0.07, u) - peau(y - 0.07, u))
    return _unit(n if n @ (peau(y, u) - np.array((0, y, _rang(y)[3]))) > 0 else -n)


def cuir(n, c):
    """Peau nue : terre sombre, presque noire sous le ventre, tachée d'ocre au flanc."""
    h, b, w, m = _rang(c.y)
    t = (c.z - m) / max(1e-6, h - m) if c.z > m else (c.z - m) / max(1e-6, m - b)
    r = mix(BRUN, BRUN_C, max(0.0, 0.30 + 0.75 * _alea(c, 8)))
    r = mix(r, VERT_S, pas(0.15, 0.70, t + 0.16 * _alea(c, 4)))
    r = mix(r, BRUN_S, 0.60 * pas(-0.35, -0.95, t))
    return mix(r, NOIR, 0.20 * pas(0.1, -0.9, n.z))


def chair(ys, L, k0=None, k1=None):
    """Tronçon fermé. k0, k1 : (décalage, serrage) d'une section d'about, rentrée dans la pièce voisine."""
    def sec(y, k=1.0, dy=0.0):
        c = np.array((0, y, _rang(y)[3]))
        d = [c + (peau(y, u) - c) * k + np.array((0, dy, 0)) for u in range(7)]
        return d + [p * np.array((-1, 1, 1)) for p in reversed(d[1:-1])]
    s = ([sec(ys[0], k0[1], k0[0])] if k0 else []) + [sec(y) for y in ys] + ([sec(ys[-1], k1[1], k1[0])] if k1 else [])
    return filets(fend(colore(cage(s), len(s[0]), lambda i, j, n, c: cuir(n, c), 0.09), L))


# ----------------------------------------------------------------------------- les plaques du dos
RANG_HAUT = [(0.0, 0.30), (0.26, 0.52), (0.66, 0.46), (1.0, 0.0), (0.74, -0.44), (0.36, -0.60), (0.0, -0.34)]
RANG_BAS = [(0.0, 0.34), (0.30, 0.52), (0.68, 0.44), (1.0, 0.0), (0.62, -0.52), (0.26, -0.58), (0.0, -0.30)]


def feuille(g, a, b, W, leve, sorte, biais=0.0, **k):
    """Plaque en feuille : rouille pour le rang d'échine (0), vert de bronze pour le rang de flanc (1)."""
    C, M, S = ((ROUILLE_C, ROUILLE, ROUILLE_S), (VERT_C, VERT, VERT_S))[sorte]

    def teinte(t, bas, al):
        return mix(mix(S, M, 0.72 + 0.30 * al), C, 0.20 * t) if bas else mix(M, C, max(0.0, 0.45 + 0.45 * al - 0.15 * t))
    return tuile(g, a, b, W, leve, 0, biais, peau=peau, dehors=dehors, teinte=teinte, forme=(RANG_HAUT, RANG_BAS)[sorte], **k)


def plaques():
    g = Geo()
    for y, L, W, h in ((0.330, 0.430, 0.330, 0.075), (0.050, 0.420, 0.350, 0.090), (-0.220, 0.380, 0.310, 0.080)):
        feuille(g, (y, 0.95), (y - L, 0.45), W, h, 0, 0.10, dos=0.045, epais=0.020)
    for y, L, u, v, W, h in ((0.330, 0.500, 2.10, 2.45, 0.420, 0.055), (-0.030, 0.480, 2.05, 2.35, 0.400, 0.065)):
        feuille(g, (y, u), (y - L, v), W, h, 1, -0.12, dos=0.040, epais=0.018)
    feuille(g, (0.130, 3.15), (-0.170, 3.40), 0.250, 0.030, 1, -0.10, dos=0.030, epais=0.015)           # entre les pattes
    return g.both()


def corps():
    return chair([-0.550, -0.456, -0.310, -0.138, 0.060, 0.240, 0.380, 0.470], 0.125)


def cou():
    m = chair([0.330, 0.400, 0.480, 0.580, 0.650], 0.110, k0=(-0.030, 0.75))
    return m


def queue():
    segs = []
    P = ((-0.470, 0.300, 0.95, 0.50, 0.230, 0.060, 0), (-0.480, 0.340, 2.15, 2.30, 0.290, 0.050, 1), (-0.650, 0.230, 0.95, 0.55, 0.170, 0.045, 0), (-0.660, 0.260, 2.10, 2.20, 0.210, 0.040, 1),
         (-0.785, 0.215, 1.20, 0.75, 0.130, 0.022, 1))
    for ys, about in (([-0.430, -0.480, -0.585, -0.670], None), ([-0.670, -0.740, -0.800], 0.050), ([-0.800, -0.860, -0.928], 0.045)):
        m = chair(list(reversed(ys)), 0.120, k1=(about, 0.84) if about else (0.040, 0.80))
        g = Geo()
        for y, L, u, v, W, h, s in P:
            if ys[0] + 0.02 >= y - 0.001 > ys[-1]:
                feuille(g, (y, u), (y - L, v), W, h, s, 0.06 if u < 1.5 else -0.10, dos=0.034 if y > -0.6 else 0.024, epais=0.015 if y > -0.6 else 0.010)
        segs.append(m.add(g.both()))
    return segs


# ----------------------------------------------------------------------------- tête
def os_(n, k=0.5):
    c = mix(mix(OS, OS_C, k), OS_C, 0.40 * pas(0.2, 0.9, n.z))
    return mix(c, OS_S, 0.55 * pas(-0.10, -0.85, n.z))


def tete():
    """Crâne d'oiseau fouisseur, penché vers le sol. Par section : dessus, arcade, orbite, pommette, lèvre, dessous ; l'étrave d'os claire le coiffe."""
    T = [(0.520, 0.842, (0.066, 0.832), (0.128, 0.760), (0.150, 0.670), (0.132, 0.560), (0.086, 0.520), 0.510),
         (0.590, 0.868, (0.074, 0.856), (0.142, 0.776), (0.170, 0.670), (0.156, 0.556), (0.106, 0.514), 0.505),
         (0.660, 0.872, (0.078, 0.856), (0.146, 0.770), (0.168, 0.655), (0.154, 0.530), (0.108, 0.492), 0.484),
         (0.715, 0.838, (0.076, 0.820), (0.142, 0.738), (0.146, 0.630), (0.144, 0.500), (0.102, 0.468), 0.460),
         (0.770, 0.776, (0.066, 0.760), (0.114, 0.704), (0.120, 0.612), (0.126, 0.474), (0.088, 0.446), 0.438),
         (0.820, 0.700, (0.054, 0.686), (0.094, 0.632), (0.102, 0.550), (0.098, 0.446), (0.068, 0.424), 0.417),
         (0.862, 0.612, (0.042, 0.600), (0.070, 0.552), (0.074, 0.490), (0.066, 0.418), (0.046, 0.402), 0.397),
         (0.892, 0.510, (0.026, 0.502), (0.042, 0.464), (0.043, 0.420), (0.036, 0.380), (0.024, 0.368), 0.364),
         (0.900, 0.420, (0.012, 0.414), (0.018, 0.390), (0.018, 0.366), (0.014, 0.340), (0.008, 0.334), 0.332)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i < 0:
            return os_(nn, 0.3)
        if k == 5:
            return mix(CHAIR_S, NOIR, 0.35)
        c = mix(BRUN, VERT_S, 0.45) if k <= 2 else mix(BRUN, CHAIR_S, 0.55)                 # sous le masque : une chair sombre
        c = mix(c, OS, 0.75 * pas(0.835, 0.875, ce.y))                                      # le bec
        o = math.hypot(ce.y - OEIL[1], ce.z - OEIL[2])
        return mix(c, NOIR, 0.80 * pas(0.085, 0.035, o))
    m = filets(fend(colore(cage(secs), n, col, 0.08), 0.120))
    d = Geo()
    for y, L in ((0.880, 0.050), (0.852, 0.036), (0.826, 0.044), (0.798, 0.028), (0.770, 0.036), (0.742, 0.024), (0.714, 0.026)):      # aiguilles derrière les portes
        x = float(np.interp(y, [0.715, 0.770, 0.820, 0.862, 0.892], [0.126, 0.104, 0.080, 0.052, 0.028]))
        z = float(np.interp(y, [0.715, 0.770, 0.820, 0.862, 0.892], [0.482, 0.458, 0.434, 0.408, 0.374]))
        d.add(griffe((x, y, z + 0.010), (x * 0.92, y - 0.004, z - L), 0.0050 + 0.07 * L, col=DENT, pointe=DENT_P, haut=(0, 1, 0), plat=0.75))
    return m.add(d.both()).add(etrave())


def masque(t, n, c):
    """Os du masque : clair vers l'arête, terreux vers le bord, veiné de brun."""
    r = mix(mix(OS_S, OS, min(1.0, 2 * t)), OS_C, max(0.0, 2 * t - 1))
    return mix(r, mix(BRUN, VERT, 0.35), 0.34 * pas(-0.25, 0.60, _alea(c, 13)))


def etrave():
    """Plaque de front en losange : l'arête descend de la nuque au bec, les arcades couvrent les yeux."""
    P = dict(N=(0, 0.560, 0.920), M=(0, 0.690, 0.885), G=(0, 0.795, 0.775), B=(0, 0.888, 0.590),
             P=(0.074, 0.570, 0.905), Q=(0.128, 0.655, 0.850), R=(0.168, 0.716, 0.752), S=(0.108, 0.806, 0.690), T=(0.056, 0.858, 0.610), U=(0.072, 0.745, 0.800))
    F = [("N P M", 0.80), ("P Q U", 0.55), ("P U M", 0.92), ("M U G", 1.0), ("Q R U", 0.42), ("R S U", 0.62), ("U S G", 0.80), ("S T G", 0.68), ("G T B", 0.95)]

    def retrait(p):
        return p + _unit(np.array((0 if p[0] < 1e-6 else -0.35 * p[0] / 0.16, -0.75, -0.65))) * 0.030
    return souligne(dalle(P, F, retrait, masque, mix(BRUN, NOIR, 0.35), DUR), large=0.0040, eclat=0.60).both()


def pan_(P, F, vers, epais=0.017):
    """Un volet d'os : face claire dehors, tranche terreuse, chair de gorge dedans."""
    v = _unit(np.asarray(vers, float)) * epais
    g, n = dalle(P, F, lambda p: p - v, masque, mix(CHAIR, CHAIR_S, 0.35), DUR), len(P)
    for k, (t, _) in enumerate(g.f):
        if 0 < sum(i < n for i in t) < 3:
            g.fc[k] = mix(OS_S, BRUN_S, 0.4)
    return souligne(g, large=0.0042, eclat=0.60)


def lame(base, bout, large, vers):
    """Lame de chair cachée sous la collerette : elle ne paraît qu'entre les volets ouverts, rouge, plus sombre vers la gorge."""
    B, T, v = np.array(base, float), np.array(bout, float), _unit(np.asarray(vers, float))
    d = _unit(T - B); c = _unit(np.cross(d, v)); v = np.cross(c, d) * (1 if np.cross(c, d) @ v > 0 else -1); L = np.linalg.norm(T - B)
    q = lambda t, s, h=0.0: tuple(B + d * L * t + c * large * s + v * h)
    P = dict(A=q(0, 0.30), B=q(0, -0.30), C=q(0.42, 0.62), D=q(0.40, -0.62), E=q(0.62, 0.36), F=q(0.60, -0.36), G=q(0.80, 0.44), H=q(0.78, -0.42), T=q(1, 0), M=q(0.30, 0, 0.010), N=q(0.74, 0, 0.007))
    F = [("A B M", 0.1), ("A M C", 0.3), ("B D M", 0.3), ("C M E", 0.6), ("D F M", 0.6), ("M N E", 0.75), ("M F N", 0.75), ("E N G", 0.9), ("F H N", 0.9), ("G N T", 1.0), ("H T N", 1.0)]
    VIF = srgb("#8a2a20")
    return souligne(dalle(P, F, lambda p: p - v * 0.007, lambda t, n, ce: mix(CHAIR_S, VIF, 0.25 + 0.65 * t + 0.25 * _alea(ce, 11)), CHAIR_S, DUR), large=0.0030, eclat=0.30)


def porte():
    """Volet gauche du bas du masque : les deux se joignent devant la gueule, et s'écartent comme des mandibules."""
    P = dict(A=(0.001, 0.900, 0.612), B=(0.062, 0.872, 0.640), C=(0.146, 0.806, 0.606), D=(0.206, 0.735, 0.500), I=(0.196, 0.735, 0.418), E=(0.116, 0.852, 0.350), F=(0.001, 0.972, 0.262), G=(0.001, 0.950, 0.450), H=(0.094, 0.886, 0.500))
    F = [("A B H", 0.72), ("A H G", 0.90), ("B C H", 0.52), ("C D H", 0.40), ("D I H", 0.30), ("I E H", 0.36), ("E F H", 0.50), ("F G H", 0.78)]
    return pan_(P, F, (0.55, 0.75, 0.10), 0.014), (0.176, 0.760, 0.530), (0.001, 0.972, 0.280), (0.370, 0.950, 0.470)


def collerette():
    """Trois volets d'un côté, et trois lames de chair dessous, plaqués sur l'épaule : nuque, flanc, joue. Pour chacun : volet, charnière, pointe fermée, pointe ouverte."""
    haut_ = (dict(A=(0.002, 0.640, 0.912), B=(0.112, 0.640, 0.868), C=(0.300, 0.300, 0.955), D=(0.215, 0.215, 1.040), E=(0.002, 0.270, 1.062), M=(0.115, 0.450, 1.010)),
             [("A B M", 0.80), ("B C M", 0.50), ("C D M", 0.56), ("D E M", 0.70), ("E A M", 0.92)], (0.25, 0.10, 1.0))
    flanc = (dict(A=(0.104, 0.655, 0.866), B=(0.166, 0.690, 0.735), C=(0.345, 0.460, 0.590), D=(0.405, 0.270, 0.700), E=(0.420, 0.080, 0.925), F=(0.275, 0.260, 0.985), M=(0.290, 0.460, 0.800)),
             [("A B M", 0.62), ("B C M", 0.42), ("C D M", 0.34), ("D E M", 0.48), ("E F M", 0.66), ("F A M", 0.78)], (0.85, 0.15, 0.50))
    joue = (dict(A=(0.160, 0.704, 0.752), G=(0.152, 0.752, 0.640), B=(0.176, 0.762, 0.560), C=(0.204, 0.720, 0.408), D=(0.305, 0.540, 0.480), E=(0.372, 0.410, 0.615), M=(0.250, 0.620, 0.610)),
            [("A G M", 0.60), ("G B M", 0.50), ("B C M", 0.40), ("C D M", 0.30), ("D E M", 0.40), ("E A M", 0.60)], (0.90, 0.35, 0.10))
    b1, t1 = (0.105, 0.625, 0.838), (0.262, 0.215, 0.960)
    b2, t2 = (0.142, 0.690, 0.700), (0.366, 0.260, 0.735)
    b3, t3 = (0.152, 0.725, 0.560), (0.300, 0.440, 0.530)
    return [(pan_(*haut_), (0.056, 0.640, 0.880), (0.100, 0.230, 1.040), (0.220, 0.600, 1.300)),
            (pan_(*flanc), (0.135, 0.665, 0.800), (0.420, 0.090, 0.900), (0.700, 0.680, 1.000)),
            (pan_(*joue), (0.154, 0.735, 0.640), (0.350, 0.420, 0.570), (0.500, 0.780, 0.480)),
            (lame(b1, t1, 0.085, (0.35, 0.10, 1.0)), b1, t1, (0.440, 0.690, 1.200)),
            (lame(b2, t2, 0.090, (0.85, 0.15, 0.30)), b2, t2, (0.660, 0.760, 0.730)),
            (lame(b3, t3, 0.075, (0.90, 0.30, -0.10)), b3, t3, (0.420, 0.820, 0.250))]


def bouche():
    T = [(0.640, 0.492, (0.102, 0.498), (0.070, 0.440), 0.430), (0.715, 0.456, (0.102, 0.466), (0.070, 0.396), 0.384), (0.770, 0.432, (0.086, 0.442), (0.058, 0.368), 0.357),
         (0.820, 0.410, (0.064, 0.419), (0.042, 0.350), 0.341), (0.856, 0.386, (0.040, 0.394), (0.026, 0.342), 0.335), (0.874, 0.364, (0.018, 0.369), (0.012, 0.340), 0.336)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        return mix(CHAIR, NOIR, 0.30) if k == 0 and i >= 0 else mix(os_(nn, 0.10), BRUN, 0.45)
    m = filets(colore(cage(secs), n, col, 0.07))
    d = Geo()
    for y, L in ((0.866, 0.040), (0.838, 0.026), (0.810, 0.034), (0.780, 0.020), (0.750, 0.026), (0.720, 0.018)):
        x = float(np.interp(y, [0.715, 0.770, 0.820, 0.856, 0.874], [0.090, 0.074, 0.052, 0.029, 0.014]))
        z = float(np.interp(y, [0.715, 0.770, 0.820, 0.856, 0.874], [0.462, 0.438, 0.415, 0.390, 0.367]))
        d.add(griffe((x, y, z - 0.010), (x * 0.90, y - 0.004, z + L), 0.0065, col=DENT, pointe=DENT_P, haut=(0, 1, 0), plat=0.7))
    return m.add(d.both())


def yeux():
    """Œil étroit au fond de l'ombre de l'arcade : une fente jaune sale, sans regard."""
    dehors_ = [(0.0360, -0.0100), (0.0230, 0.0060), (0.0010, 0.0130), (-0.0210, 0.0150), (-0.0380, 0.0110), (-0.0260, -0.0080), (-0.0030, -0.0170), (0.0200, -0.0190)]
    dedans = [(0.0270, -0.0080), (0.0170, 0.0020), (0.0005, 0.0060), (-0.0160, 0.0080), (-0.0290, 0.0070), (-0.0190, -0.0060), (-0.0020, -0.0110), (0.0150, -0.0130)]
    return oeil_amande(0.0225, srgb("#a88a3c"), srgb("#4a3214"), dehors_, dedans, srgb("#1d1511"), fente=True, reflet=0.10, pupille=0.50, galbe=6.0)


# ----------------------------------------------------------------------------- pédoncules
TIGES = [[(0.092, 0.672, 0.838), (0.140, 0.652, 0.930), (0.176, 0.610, 1.050), (0.208, 0.566, 1.170), (0.262, 0.516, 1.222), (0.310, 0.472, 1.262), (0.356, 0.432, 1.296), (0.424, 0.372, 1.322)],
         [(0.118, 0.690, 0.800), (0.212, 0.662, 0.830), (0.258, 0.616, 0.926), (0.302, 0.572, 1.022), (0.356, 0.524, 1.054), (0.406, 0.480, 1.078), (0.456, 0.438, 1.096), (0.524, 0.380, 1.098)],
         [(0.146, 0.728, 0.742), (0.240, 0.722, 0.736), (0.300, 0.692, 0.788), (0.352, 0.652, 0.862), (0.410, 0.606, 0.882), (0.462, 0.566, 0.892), (0.514, 0.526, 0.896), (0.584, 0.474, 0.884)]]
HEXA = [(math.cos(math.radians(a)), math.sin(math.radians(a))) for a in (90, 30, -30, -90, -150, 150)]


def tige(k):
    """Pédoncule coudé, à arêtes vives, fini par un bourgeon ovale fendu d'une bouche."""
    J = [np.array(p) for p in TIGES[k]]
    ax = _unit(J[7] - J[5])
    bout = [(J[5] + (J[7] - J[5]) * t, r) for t, r in ((0.12, 0.0135), (0.34, 0.0300), (0.62, 0.0325), (0.86, 0.0190), (1.0, 0.0035))]
    axe = [J[0] - (J[1] - J[0]) * 0.18] + J[:5] + [J[5]] + [p for p, _ in bout]
    r = [0.0260, 0.0245, 0.0185, 0.0170, 0.0165, 0.0150, 0.0125] + [q for _, q in bout]
    m = fut([tuple(p) for p in axe], HEXA, [(a, a * (1.0 if i < 7 else 0.86)) for i, a in enumerate(r)], (0, 0.15, 1), ROBE)

    def col(i, j, n, c):
        if i >= 7 and j in (2, 3) and i <= 9:
            return mix(CHAIR, CHAIR_S, 0.35 if j == 2 else 0.75)                              # le dessous du bourgeon : la fente humide
        return mix(os_(n, 0.70 if i >= 6 else 0.45), BRUN, 0.40 * pas(2, 0, i))
    return filets(colore(m, 6, col, 0.09))


def bourrelet():
    """Arcade d'où sortent les trois pédoncules : elle les tient ensemble quand on les plante sur une autre bête."""
    P = [TIGES[0][0], TIGES[1][0], TIGES[2][0]]
    P = [np.array(p) for p in P]
    axe = [P[0] + (P[0] - P[1]) * 0.75, P[0], (P[0] + P[1]) / 2 + (0.006, 0.004, 0.004), P[1], (P[1] + P[2]) / 2 + (0.006, 0.006, 0), P[2], P[2] + (P[2] - P[1]) * 0.55]
    m = fut([tuple(p) for p in axe], [(1, 0), (0.3, 1), (-1, 0.6), (-1, -0.6), (0.3, -1)], [(0.010, 0.010), (0.031, 0.031), (0.021, 0.025), (0.031, 0.031), (0.021, 0.025), (0.030, 0.030), (0.008, 0.008)], (0.7, 0.4, 0.6), ROBE)
    return filets(colore(m, 5, lambda i, j, n, c: mix(os_(n, 0.35), BRUN, 0.30), 0.09))


# ----------------------------------------------------------------------------- pattes
PANS = [(0.94, 0.34), (0.22, 1.0), (-0.80, 0.72), (-1.0, -0.16), (-0.48, -0.90), (0.62, -0.78)]


def patte(H, K, C, gros, avant):
    """Pilier en deux longs blocs, l'un emboîté dans l'autre ; le bas brûlé de rouille, trois ongles en coin."""
    H, K, C = (np.array(p, float) for p in (H, K, C))
    k_, c_ = K + (0.030, 0, 0), C + (0.036, 0, 0)
    h_ = H + np.array((-0.020, 0.004, 0.055))
    sur = lambda a, b, t: tuple(a + (b - a) * t)
    devant = (0, 1, 0.3) if avant else (0, 1, 0.55)

    def ch(i, j, n, c):
        r = mix(OS, OS_C, 0.35) if j in (0, 5) else mix(OS, VERT, 0.30) if j == 1 else mix(OS_S, VERT_S, 0.35)
        r = mix(r, VERT_S, 0.60 * pas(0.60, 0.72, c.z + 0.03 * _alea(c, 6)))
        return mix(r, BRUN_S, 0.45 * pas(-0.2, -0.9, n.z))
    haut = filets(fend(colore(fut([sur(h_, k_, 0.0), sur(h_, k_, 0.30), sur(h_, k_, 0.68), sur(h_, k_, 0.97), sur(h_, k_, 1.10)], PANS,
                                  [(0.112 * gros, 0.084 * gros), (0.150 * gros, 0.112 * gros), (0.144 * gros, 0.112 * gros), (0.106 * gros, 0.094 * gros), (0.064 * gros, 0.058 * gros)], devant), 6, ch, 0.08), 0.190))

    def cb(i, j, n, c):
        r = mix(OS, OS_C, 0.20) if j in (0, 5) else mix(OS, VERT, 0.35) if j == 1 else mix(OS_S, BRUN, 0.4)
        r = mix(r, mix(PIED, PIED_C, 0.35 + 0.5 * _alea(Vector((i, j, 2)), 9)), pas(0.262, 0.222, c.z + 0.03 * _alea(Vector((0, j, 1)), 5)))
        return mix(r, BRUN_S, 0.40 * pas(-0.2, -0.9, n.z))
    bas_ = filets(fend(colore(fut([sur(k_, c_, -0.12), sur(k_, c_, 0.10), sur(k_, c_, 0.45), sur(k_, c_, 0.74), sur(k_, c_, 1.04)], PANS,
                                  [(0.060 * gros, 0.058 * gros), (0.110 * gros, 0.098 * gros), (0.102 * gros, 0.092 * gros), (0.084 * gros, 0.082 * gros), (0.086 * gros, 0.086 * gros)], devant), 6, cb, 0.08), 0.180))
    return haut, bas_, pied(c_, gros)


def pied(c, gros):
    """Pied court et rond, trois ongles en coin plantés devant."""
    x, y, z = c
    s = [[(x + math.sin(a) * r * gros, y + 0.012 + math.cos(a) * r * 1.02 * gros, h) for a in [2 * math.pi * (j + 0.5) / 8 for j in range(8)]] for r, h in ((0.060, 0.170), (0.090, 0.122), (0.106, 0.050), (0.102, 0.004))]
    m = colore(cage(s), 8, lambda i, j, n, ce: mix(mix(PIED, PIED_C, 0.35 + 0.4 * _alea(ce, 9)), BRUN_S, 0.6 * pas(-0.1, -0.9, n.z)), 0.10)
    g = Geo()
    for a, L in ((-46, 1.06), (0, 1.16), (48, 1.06)):
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)); t = np.array((d[1], -d[0], 0)); o = np.array((x, y + 0.012, 0)); L *= gros
        P = dict(H=o + d * 0.070 * L + (0, 0, 0.122), G=o + d * 0.082 * L + t * 0.044 * gros + (0, 0, 0.050), D=o + d * 0.082 * L - t * 0.044 * gros + (0, 0, 0.050), M=o + d * 0.122 * L + (0, 0, 0.058),
                 A=o + d * 0.092 * L + t * 0.048 * gros + (0, 0, 0.002), B=o + d * 0.092 * L - t * 0.048 * gros + (0, 0, 0.002), P=o + d * 0.152 * L + (0, 0, 0.002))
        g.add(dalle({k: tuple(p) for k, p in P.items()}, [("H G M", 0.8), ("H M D", 0.7), ("G A P", 0.45), ("G P M", 0.6), ("D M P", 0.5), ("D P B", 0.35)], lambda p, q=o + d * 0.030 * L: (q[0], q[1], min(p[2], 0.080)),
                    lambda k, n, ce: mix(mix(PIED, OS, 0.55), OS_C, 0.55 * k * pas(-0.2, 0.7, n.z)), BRUN_S, DUR))
    return filets(m).add(souligne(g, seuil=30))


# ----------------------------------------------------------------------------- pièces
def en_place(a, typ, noeuds, vides, t, p):
    """Comme « Animal.cornes », pour une pièce à plusieurs nœuds : tout est ramené au point de pose, poussée vers le haut."""
    at, n = siege(t, p)
    q = Vector((0, 0, 1)).rotation_difference(n).to_matrix(); r = q.transposed()
    ici = lambda v: tuple(r @ (Vector(v) - at))
    a.piece(typ, (0, 0, 0), [(nom, g.mapped(lambda v: r @ (v - at)), ici(o), parent) for nom, g, o, parent in noeuds], [(nom, ici(v), parent) for nom, v, parent in vides])
    a.origine[typ], a.rotation[typ] = at, q
    s = at - Vector(TETE)
    print("[cornes] %s_%s : siege=(%.4f, %.4f, %.4f)" % (a.nom, typ, s.x, s.z, s.y))


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=30, roll=-8)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS, [("Carapace", plaques(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if any(veut(k) for k in ("tete", "cornes", "plaque")) else None
    if veut("tete"):
        g, o, f, v = porte()
        m = lambda p: (-p[0], p[1], p[2])
        a.piece("tete", TETE, [("Tete", t, TETE, None), ("Volet1", g, o, None), ("Volet2", g.mirrored(), m(o), None)],
                [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.120, 0.600, 0.800)),
                 ("Ferme1", f, "Volet1"), ("Ouvert1", v, "Volet1"), ("Ferme2", m(f), "Volet2"), ("Ouvert2", m(v), "Volet2")])
    if veut("cornes"):
        n, vides = [("Corne", bourrelet(), FRONT, None)], []
        for k, J in enumerate(TIGES):
            n.append(("Bras%d" % (k + 1), tige(k), J[0], None))
            vides += [("Os%d_%d" % (k + 1, i), p, "Os%d_%d" % (k + 1, i - 1) if i else None) for i, p in enumerate(J)]
        en_place(a, "cornes", n, vides, t, FRONT)
    if veut("plaque"):
        n, vides = [], []
        for k, (g, o, f, v) in enumerate(collerette(), 1):
            n.append(("Volet%d" % k, g, o, None)); vides += [("Ferme%d" % k, f, "Volet%d" % k), ("Ouvert%d" % k, v, "Volet%d" % k)]
        en_place(a, "plaque", n, vides, t, NUQUE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, H, K, C, gros in (("avant", EPAULE, COUDE, POIGNET, 1.0), ("arriere", HANCHE, GENOU, CHEVILLE, 1.04)):
        if veut(typ):
            h, b, p = patte(H, K, C, gros, typ == "avant")
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper"), ("Foot", p, C, "Lower")], [("FootTip", (H[0], C[1] + 0.045, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
