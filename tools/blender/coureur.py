"""Coureur d'ailleurs : bipède à trois paires d'yeux, d'après l'artwork 15 (en haut, quatrième). Repère : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image par projection (caméra -65°, 6°, 900 px par mètre dans l'agrandissement) : dos 1,19 m, front 1,33,
hanche 0,95, jarret 0,51. Un manteau rouille en grandes plaques coiffe un corps d'os ; longues échasses brunes à genouillères.
Presque tout est modelé pan par pan (« cage », « dalle »), car l'artwork n'a que de longs plans francs. La patte a trois segments mais le jeu n'en plie que deux : « Upper » porte cuisse et jambe, « Lower » le métatarse. Le pli est au jarret.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit

A = "coureur"

NOIR = srgb("#0f0c0b")
OS_C, OS, OS_S = srgb("#c2b9a8"), srgb("#a39883"), srgb("#6f634e")
ROSE_C, ROSE, ROUILLE, ROUILLE_S = srgb("#c6b5ae"), srgb("#ab8f84"), srgb("#8b6353"), srgb("#5b4137")
BRUN_C, BRUN, BRUN_S = srgb("#82715f"), srgb("#5a4e43"), srgb("#3b332b")
CORNE_C, GRIFFE_B, GRIFFE_P = srgb("#9c8c78"), srgb("#574a40"), srgb("#29221e")
CERNE, CHAIR = srgb("#8a5f46"), srgb("#4a2a26")

CORPS, COU, TETE = (0, 0, 0.965), (0, 0.440, 0.985), (0, 0.560, 1.225)
QUEUE, Q2, Q3 = (0, -0.300, 0.960), (0, -0.430, 0.925), (0, -0.545, 0.875)
DOS = (0, 0.050, 1.170)
HANCHE, CHEVILLE = (0.128, -0.020, 0.945), (0.128, 0.030, 0.105)


def debout(p, a=math.radians(13)):
    """L'artwork montre la patte en arrière, en pleine foulée : au repos, cuisse et jambe pivotent de 13° vers l'avant sur la hanche."""
    y, z = p[1] - HANCHE[1], p[2] - HANCHE[2]
    return (p[0], HANCHE[1] + y * math.cos(a) - z * math.sin(a), HANCHE[2] + z * math.cos(a) + y * math.sin(a))


JARRET = debout((0.128, -0.262, 0.535))
EPAULE, COUDE, POIGNET = (0.150, 0.320, 0.985), (0.150, 0.225, 0.815), (0.150, 0.310, 0.768)
MACHOIRE = (0, 0.585, 1.215)


def vu(u, v, x):
    """Point relevé sur l'agrandissement du flanc de l'artwork (u, v), à x mètres de l'axe : repère de l'animal."""
    return (x, ((u / 2 - 550) / 900 + 0.42 * x) / 0.906, (1250 - v / 2) / 900 + 0.09 * x)


def dalle(pts, faces, retrait, col, chant, mat, nuance=0.07):
    """Plaque ou masse dessinée pan par pan. pts : {nom: point} ; faces : « A B C » ou « A B C D » ; col(ton, normale, centre).

    Une face peut porter un ton : ("A B C", 0.8). retrait(p) : où tombe le point de la face cachée. chant : couleur des tranches."""
    g = Maille()
    noms = list(pts)
    P = {k: np.asarray(pts[k], float) for k in noms}
    h = {k: g.vert(P[k], (1, 1, 1)) for k in noms}
    b = {k: g.vert(retrait(P[k]), (1, 1, 1)) for k in noms}
    tris = []
    for f in faces:
        f, t = f if isinstance(f, tuple) else (f, 0.5)
        q = f.split()
        tris += [((q[0], q[i], q[i + 1]), t) for i in range(1, len(q) - 1)]
    dehors = np.mean([P[k] - np.asarray(retrait(P[k])) for k in noms], axis=0)

    def pose_(ids, c):
        g.fc[len(g.f)] = [tuple(min(1.0, x) for x in c) + (0.5,)] * 3 if mat == POIL else tuple(min(1.0, x) for x in c)
        g.face(ids, mat)
    bord = {}
    for (x, y, z), t in tris:
        n = np.cross(P[y] - P[x], P[z] - P[x])
        if n @ dehors < 0:
            y, z, n = z, y, -n
        ce = Vector((P[x] + P[y] + P[z]) / 3)
        c = col(t, Vector(_unit(n)), ce)
        e = 1 + nuance * _alea(ce, 5)
        pose_((h[x], h[y], h[z]), tuple(v * e for v in c))
        pose_((b[x], b[z], b[y]), chant)
        for q in ((x, y), (y, z), (z, x)):
            if (q[1], q[0]) in bord:
                del bord[(q[1], q[0])]
            else:
                bord[q] = 1
    for x, y in bord:
        if max(P[x][0], P[y][0]) < 1e-6:                                    # au milieu du dos, les deux moitiés se touchent
            continue
        pose_((h[x], b[x], b[y]), chant); pose_((h[x], b[y], h[y]), chant)
    return g


def colore(m, n, col, nuance=0.07):
    """Peint une « cage » : col(tronçon, colonne, normale, centre) ; tronçon -1 et -2 pour les deux bouts."""
    corps_ = len(m.f) - 2 * n
    for k, (t, _) in enumerate(m.f):
        a, b, c = (m.v[i] for i in t)
        nn = (b - a).cross(c - a); nn = nn.normalized() if nn.length > 1e-12 else Vector((0, 0, 1))
        ce = (a + b + c) / 3
        i, j = (k // (2 * n), (k // 2) % n) if k < corps_ else (-1 if k < corps_ + n else -2, 0)
        r = col(i, j, nn, ce)
        e = 1 + nuance * _alea(ce, 5)
        m.fc[k] = tuple(min(1.0, x * e) for x in r[:3])
    return m


def fend(m, L=0.042, fin=None):
    """Recoupe les grands pans sans les déformer : la soudure du jeu arrondit les jonctions sommet par sommet, il lui en faut assez.
    fin(p) : longueur admise autour d'un point, si elle varie."""
    for _ in range(6):
        mil, f, fc = {}, [], {}

        def milieu(a, b):
            k = (min(a, b), max(a, b))
            if (m.v[a] - m.v[b]).length <= (fin((m.v[a] + m.v[b]) / 2) if fin else L):
                return None
            if k not in mil:
                mil[k] = m.vert((m.v[a] + m.v[b]) / 2, (1, 1, 1))
            return mil[k]
        for k, ((a, b, c), mat) in enumerate(m.f):
            t = [(a, b, c)]
            e = [(milieu(a, b), a, b, c), (milieu(b, c), b, c, a), (milieu(c, a), c, a, b)]
            n = sum(x[0] is not None for x in e)
            if n == 3:
                x, y, z = e[0][0], e[1][0], e[2][0]; t = [(a, x, z), (x, b, y), (z, y, c), (x, y, z)]
            elif n == 1:
                q, i, j, o = next(x for x in e if x[0] is not None); t = [(i, q, o), (q, j, o)]
            elif n == 2:
                h = next(i for i in range(3) if e[i][0] is None)
                _, i, j, o = e[h]; p, q = e[(h + 1) % 3][0], e[(h + 2) % 3][0]                # p sur j-o, q sur o-i
                t = [(q, p, o)] + ([(i, j, p), (i, p, q)] if (m.v[i] - m.v[p]).length < (m.v[j] - m.v[q]).length else [(i, j, q), (j, p, q)])
            for x in t:
                if k in m.fc:
                    fc[len(f)] = m.fc[k]
                f.append((x, mat))
        fini_ = len(f) == len(m.f)
        m.f, m.fc = f, fc
        if fini_:
            break
    return m


def fut(axe, profil, tailles, dessus, mat=ROBE):
    """Os à pans : axe [(points)], profil [(a, b)] (a : vers « dessus », b : vers l'extérieur), tailles [(ra, rb)] par point.
    Un profil peut porter un troisième nombre, un décalage le long de l'axe (bords en dents)."""
    A_ = [np.asarray(p, float) for p in axe]
    secs = []
    for i, (p, (ra, rb)) in enumerate(zip(A_, tailles)):
        t = _unit(A_[min(i + 1, len(A_) - 1)] - A_[max(i - 1, 0)])
        b = np.array((1.0, 0, 0)); b = _unit(b - t * (b @ t))
        a = np.cross(b, t); a = a if a @ np.asarray(dessus, float) > 0 else -a
        prof = profil[i] if isinstance(profil[0], list) else profil
        secs.append([p + a * q[0] * ra + b * q[1] * rb + (t * q[2] if len(q) > 2 else 0) for q in prof])
    return cage(secs, mat)


def os_(n, k=0.5):
    """Os nu : clair dessus, brun verdâtre dessous."""
    c = mix(OS, OS_C, k)
    c = mix(c, OS_C, 0.45 * pas(0.2, 0.9, n.z))
    return mix(c, OS_S, 0.60 * pas(-0.10, -0.85, n.z))


def rouille(n, k=0.5):
    c = mix(ROUILLE, ROSE, max(0.0, 2 * k - 1)) if k > 0.5 else mix(ROUILLE_S, ROUILLE, 2 * k)
    c = mix(c, ROSE_C, 0.75 * pas(0.45, 0.95, n.z))
    return mix(c, ROUILLE_S, 0.55 * pas(0.0, -0.8, n.z))


# ----------------------------------------------------------------------------- tronc et cou
def sym_(demi, milieu_bas=True):
    """Demi-section (x croissant du dos au ventre, premier point au milieu) -> section entière."""
    d = [tuple(p) for p in demi]
    return d + [(-x, y, z) for x, y, z in reversed(d[1:-1] if milieu_bas else d[1:])]


def tronc():
    T = [(-0.350, 1.005, (0.045, 0.995), (0.075, 0.928), (0.060, 0.890), (0.026, 0.878), 0.872),
         (-0.200, 1.080, (0.070, 1.060), (0.122, 0.945), (0.105, 0.868), (0.045, 0.832), 0.826),
         (-0.020, 1.142, (0.085, 1.118), (0.146, 1.010), (0.140, 0.900), (0.060, 0.782), 0.772),
         (0.120, 1.158, (0.090, 1.130), (0.156, 1.005), (0.150, 0.892), (0.065, 0.762), 0.750),
         (0.260, 1.108, (0.085, 1.082), (0.152, 0.975), (0.142, 0.880), (0.060, 0.756), 0.742),
         (0.375, 1.050, (0.070, 1.032), (0.128, 0.950), (0.116, 0.852), (0.050, 0.792), 0.780),
         (0.430, 0.985, (0.032, 0.975), (0.060, 0.940), (0.055, 0.895), (0.024, 0.872), 0.868)]
    return [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]


def corps():
    S_ = tronc(); n = len(S_[0])
    demi = lambda j: j if j < n // 2 else n - 1 - j

    def col(i, j, nn, ce):
        k = demi(j)
        if k >= 3 or (k == 2 and i not in (2, 3)):
            return mix(os_(nn, 0.15), mix(OS_S, BRUN, 0.4), 0.50 * pas(0.42, 0.30, ce.y))
        return rouille(nn, 0.42 + 0.14 * _alea(ce, 2))
    m = filets(fend(colore(cage(S_), n, col), 0.080))
    g = Geo()
    vers = lambda e: (lambda p: p + e * _unit(np.array((0 if p[0] < 1e-6 else -0.8 * p[0] / 0.13, 0, 0.93 - p[2])) + 1e-9))
    # manteau du dos : une arête, deux longs pans par côté, et sous le rebord un pan sombre rentrant
    D = dict(C0=vu(490, 612, 0), C1=vu(730, 492, 0), C2=vu(1250, 357, 0), C3=vu(1620, 515, 0), C4=vu(1735, 640, 0),
             R1=vu(805, 487, 0.060), R2=vu(1075, 447, 0.112), R3=vu(1400, 606, 0.146), M=vu(1530, 535, 0.082), F=vu(1604, 640, 0.092),
             L1=vu(650, 602, 0.062), L2=vu(835, 575, 0.106), L3=vu(1055, 495, 0.128), L4=vu(1396, 645, 0.152))
    g.add(dalle(D, [("C0 C1 R1", 0.80), ("C1 C2 R2", 0.75), ("C1 R2 R1", 0.70), ("C2 M R2", 0.85), ("R2 M R3", 0.95), ("C2 C3 M", 1.0), ("C3 C4 F", 0.80), ("C3 F M", 0.70), ("M F R3", 0.80),
                    ("C0 R1 L1", 0.36), ("R1 L2 L1", 0.40), ("R1 R2 L2", 0.32), ("R2 L3 L2", 0.38), ("R2 R3 L3", 0.25), ("R3 L4 L3", 0.28)],
                lambda p: vers(0.004 + 0.026 * pas(-0.40, -0.15, p[1]) * pas(0.42, 0.28, p[1]))(p), lambda t, n_, c: rouille(n_, t), mix(ROUILLE_S, ROUILLE, 0.3), POIL))
    # selle : la plaque de hanche, échancrée autour de la cuisse
    H = dict(A=vu(728, 768, 0.112), B=vu(818, 600, 0.104), C=vu(1045, 488, 0.112), D=vu(1112, 518, 0.126), E=vu(1402, 648, 0.150), F=vu(1414, 836, 0.166), G=vu(1290, 942, 0.160),
             I=vu(1216, 905, 0.184), J=vu(1194, 765, 0.192), K=vu(1022, 655, 0.192), L=vu(762, 747, 0.158), m=vu(1020, 545, 0.162), n=vu(1150, 650, 0.192), o=vu(1282, 727, 0.198))
    g.add(dalle(H, [("A B L", 0.45), ("B m L", 0.40), ("L m K", 0.50), ("B C m", 0.62), ("C D m", 0.70), ("D n m", 0.58), ("K m n", 0.45), ("K n J", 0.40), ("D E n", 0.60), ("E o n", 0.52), ("E F o", 0.44), ("F G o", 0.36), ("G I o", 0.34), ("I J o", 0.38), ("J n o", 0.48)],
                vers(0.034), lambda t, n_, c: rouille(n_, t), mix(ROUILLE_S, ROUILLE, 0.3), POIL))
    return m.add(souligne(g).both())


COL_ = [((0.300, 1.060), (0.400, 0.815), 0.112), ((0.385, 1.050), (0.490, 0.885), 0.102), ((0.425, 1.070), (0.562, 0.972), 0.084), ((0.456, 1.115), (0.598, 1.052), 0.069),
        ((0.470, 1.175), (0.607, 1.130), 0.060), ((0.488, 1.245), (0.612, 1.195), 0.055), ((0.512, 1.285), (0.600, 1.232), 0.045)]


def cou():
    secs = []
    for (y0, z0), (y1, z1), w in COL_:
        P = lambda t, k: (w * k, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t)
        secs.append(sym_([P(0, 0), P(0.13, 0.60), P(0.46, 1.0), P(0.80, 0.82), P(1.0, 0.34)], False))
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = min(j, n - 1 - j)
        return rouille(nn, (0.72, 0.46)[k] + 0.1 * _alea(ce, 2)) if k < 2 else os_(nn, (0.30, 0.62, 0.45)[k - 2])
    m = filets(fend(colore(cage(secs), n, col), fin=lambda p: 0.050 + 0.050 * pas(0.46, 0.54, p.y)))
    for y, z, L in ((0.482, 1.218, 0.105), (0.466, 1.160, 0.070)):                                          # courtes lames de nuque
        m.add(lame((0, y + 0.020, z + 0.015), (0, y - L * 0.72, z - L * 0.62), 0.034, 0.018))
    return m


def lame(base, bout, h, e, milieu=0.42):
    """Lame osseuse à six pans, effilée, tranchant dessus : base, bout, demi-hauteur et demi-épaisseur au plus large."""
    B, T = np.asarray(base, float), np.asarray(bout, float)
    ax = _unit(T - B); cote = _unit(np.cross(ax, (0, 0, 1.0))); haut = np.cross(cote, ax); L = np.linalg.norm(T - B)
    secs = []
    for t, k, q in ((0.0, 0.30, 0.0), (milieu * 0.45, 0.92, 0.12), (milieu, 1.0, 0.10), (milieu + 0.62 * (1 - milieu), 0.46, 0.02), (1.0, 0.03, 0.0)):
        o = B + ax * L * t + haut * h * q
        secs.append([o + haut * h * k * a_ + cote * e * k * b_ for a_, b_ in ((1.0, 0.0), (0.18, 1.0), (-0.45, 0.72), (-0.95, 0.0), (-0.45, -0.72), (0.18, -1.0))])

    def col(i, j, n, c):
        t = (0.85, 0.45, 0.22, 0.22, 0.45, 0.85)[j]
        return mix(rouille(n, t), srgb("#a8604f"), 0.25)
    return souligne(colore(cage(secs, DUR), 6, col, 0.12))


# ----------------------------------------------------------------------------- tête
OEIL, OEIL2, OEIL3 = (0.0670, 0.645, 1.284), (0.0605, 0.750, 1.261), (0.0505, 0.836, 1.234)
OREILLE = (0.036, 0.500, 1.290)
FRONT = (0, 0.640, 1.330)


def tete():
    """Crâne étroit et long. Par section : dessus, arête du front, arcade, ligne sous les yeux, pommette, lèvre, dessous."""
    T = [(0.482, 1.292, (0.022, 1.290), (0.036, 1.276), (0.042, 1.246), (0.038, 1.222), (0.028, 1.208), 1.202),
         (0.525, 1.314, (0.030, 1.312), (0.049, 1.298), (0.060, 1.250), (0.056, 1.216), (0.044, 1.198), 1.192),
         (0.590, 1.331, (0.030, 1.330), (0.053, 1.318), (0.070, 1.248), (0.067, 1.222), (0.055, 1.204), 1.198),
         (0.648, 1.334, (0.027, 1.334), (0.057, 1.324), (0.0735, 1.244), (0.070, 1.236), (0.063, 1.2285), 1.226),
         (0.700, 1.322, (0.024, 1.325), (0.049, 1.311), (0.0690, 1.234), (0.066, 1.226), (0.060, 1.2175), 1.214),
         (0.752, 1.309, (0.022, 1.312), (0.050, 1.301), (0.0660, 1.223), (0.063, 1.214), (0.057, 1.2065), 1.203),
         (0.796, 1.293, (0.019, 1.296), (0.041, 1.283), (0.0605, 1.212), (0.058, 1.204), (0.052, 1.1970), 1.194),
         (0.838, 1.276, (0.016, 1.279), (0.040, 1.268), (0.0555, 1.203), (0.052, 1.194), (0.046, 1.1875), 1.185),
         (0.878, 1.255, (0.012, 1.256), (0.028, 1.247), (0.0430, 1.196), (0.041, 1.186), (0.036, 1.1800), 1.178),
         (0.897, 1.243, (0.008, 1.243), (0.018, 1.237), (0.0280, 1.197), (0.027, 1.184), (0.023, 1.1785), 1.177)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if k == 5 and i >= 3:
            return NOIR
        c = os_(nn, (1.0, 1.0, 0.85, 0.45, 0.25, 0.2)[k])
        c = mix(c, srgb("#b59c80"), 0.30 if k in (3, 4) else 0.10)
        if k == 2:                                                                                      # peau brunie autour des yeux
            o = min(math.hypot(ce.y - q[1], ce.z - q[2]) for q in (OEIL, OEIL2, OEIL3))
            c = mix(c, CERNE, 0.16 * pas(0.050, 0.028, o))
        return c
    m = filets(fend(colore(cage(secs), n, col, 0.06), 0.075))
    d = Geo()
    for y, L, r in ((0.882, 0.012, 0.0036), (0.858, 0.018, 0.0046), (0.830, 0.012, 0.0036), (0.800, 0.016, 0.0042), (0.770, 0.011, 0.0034), (0.740, 0.013, 0.0036)):
        x = float(np.interp(y, [0.75, 0.838, 0.897], [0.041, 0.031, 0.013]))
        z = float(np.interp(y, [0.75, 0.838, 0.897], [1.205, 1.186, 1.178]))
        d.add(griffe((x, y, z + 0.006), (x - 0.002, y - 0.005, z - L), r, col=srgb("#a99c80"), pointe=srgb("#d8cdb4"), haut=(0, 1, 0), plat=0.7))
    return m.add(d.both())


def bouche():
    T = [(0.565, 1.214, (0.046, 1.214), (0.040, 1.184), 1.178), (0.645, 1.214, (0.0600, 1.2230), (0.046, 1.176), 1.169), (0.752, 1.190, (0.0540, 1.2005), (0.040, 1.158), 1.153),
         (0.838, 1.171, (0.0430, 1.1810), (0.030, 1.146), 1.143), (0.890, 1.172, (0.0250, 1.1745), (0.017, 1.150), 1.148)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        return (NOIR if i == 3 else mix(CHAIR, NOIR, 0.35)) if k == 0 and i >= 0 else mix(os_(nn, 0.30), srgb("#a38c70"), 0.35)
    m = filets(colore(cage(secs), n, col, 0.05))
    d = Geo()
    for y, L, r in ((0.870, 0.012, 0.0038), (0.844, 0.010, 0.0034), (0.815, 0.012, 0.0036), (0.785, 0.009, 0.0032)):
        x = float(np.interp(y, [0.752, 0.838, 0.888], [0.037, 0.028, 0.012]))
        z = float(np.interp(y, [0.752, 0.838, 0.888], [1.197, 1.178, 1.170]))
        d.add(griffe((x, y, z - 0.006), (x - 0.002, y - 0.004, z + L), r, col=srgb("#a99c80"), pointe=srgb("#d8cdb4"), haut=(0, 1, 0), plat=0.7))
    return m.add(d.both())


def oeil_noir(k):
    """Œil sans blanc ni iris lisible, au fond d'un bourrelet de peau : on ne sait pas ce qu'il regarde."""
    dehors = [(0.0375, 0.0000), (0.0235, 0.0150), (0.0020, 0.0232), (-0.0205, 0.0215), (-0.0370, 0.0060), (-0.0270, -0.0150), (-0.0040, -0.0255), (0.0220, -0.0210)]
    dedans = [(0.0290, 0.0000), (0.0185, 0.0088), (0.0010, 0.0148), (-0.0170, 0.0148), (-0.0295, 0.0040), (-0.0210, -0.0115), (-0.0025, -0.0185), (0.0170, -0.0150)]
    s = lambda l: [(a * k, b * k) for a, b in l]
    R = 0.0365 * k
    g = oeil_amande(R, srgb("#33241b"), srgb("#120d0b"), s(dehors), s(dedans), CERNE, reflet=0.10, pupille=0.62, galbe=5.0 / k)
    for y, z, l, h, t in ((0.0060, 0.0065, 0.0050, 0.0038, 0.95), (-0.0090, -0.0075, 0.0060, 0.0022, 0.22)):   # deux reflets : le ciel, le sol
        x = -0.85 * R + math.sqrt((1.095 * R) ** 2 - (y * y + z * z) * k * k)
        c = (0.95 * t, 0.93 * t, 0.88 * t)
        q = [g.vert((x, (y + a) * k, (z + b) * k), c) for a, b in ((l, 0), (0, h), (-l, 0), (0, -h))]
        g.face(q[:3], DUR); g.face((q[0], q[2], q[3]), DUR)
    fond = [g.vert((0.0004 * k, a, b), NOIR) for a, b in s(dedans)]                                       # orbite sombre derrière le globe
    c = g.vert((0.0004 * k, 0, 0), NOIR)
    for i in range(len(fond)):
        g.face((c, fond[i], fond[(i + 1) % len(fond)]), DUR)
    return g


def oreilles():
    """Lame de nuque, une de chaque côté, couchée vers l'arrière."""
    return lame((0.030, 0.530, 1.284), (0.068, 0.290, 1.330), 0.046, 0.024)


def cornes():
    """Lame de front, au milieu."""
    return lame((0, 0.735, 1.292), (0, 0.470, 1.432), 0.040, 0.028, milieu=0.5)


# ----------------------------------------------------------------------------- pattes
def haut_patte():
    """Cuisse et jambe d'une seule peau. Cinq points par section, relevés sur l'image, de l'arrière à l'avant ; le dedans les suit."""
    S_ = [((900, 640, 0.095), (960, 600, 0.105), (1010, 580, 0.110), (1070, 600, 0.110), (1120, 640, 0.100), 0.060),
          ((735, 755, 0.122), (880, 680, 0.146), (1022, 640, 0.156), (1120, 690, 0.156), (1192, 755, 0.146), 0.062),
          ((842, 980, 0.138), (930, 930, 0.176), (1018, 888, 0.200), (1118, 906, 0.204), (1214, 945, 0.166), 0.068),
          ((948, 1096, 0.140), (1012, 1108, 0.160), (1058, 1120, 0.170), (1112, 1154, 0.180), (1190, 1192, 0.150), 0.082),
          ((915, 1112, 0.136), (965, 1125, 0.158), (1010, 1160, 0.172), (1030, 1215, 0.170), (1040, 1288, 0.144), 0.086),
          ((815, 1205, 0.132), (822, 1222, 0.152), (838, 1250, 0.170), (890, 1300, 0.160), (945, 1342, 0.134), 0.090),
          ((690, 1318, 0.130), (694, 1335, 0.146), (706, 1366, 0.162), (750, 1410, 0.154), (782, 1440, 0.132), 0.096),
          ((585, 1428, 0.128), (588, 1442, 0.142), (602, 1476, 0.156), (628, 1500, 0.148), (652, 1512, 0.130), 0.100),
          ((556, 1470, 0.128), (560, 1480, 0.138), (572, 1500, 0.148), (588, 1514, 0.142), (606, 1524, 0.128), 0.106)]
    secs = []
    for i, (*d, xi) in enumerate(S_):
        P = [debout(vu(*q)) for q in d]
        if 1 <= i <= 3:                                                      # chair en retrait sous la plaque de cuisse
            c = np.mean(P, axis=0)
            P = [tuple(c + (np.array(q) - c) * 0.90 - (0.012, 0, 0)) for q in P]
        secs.append(P + [(xi, P[k][1], P[k][2]) for k in (3, 2, 1)])

    def col(i, j, n, c):
        if 0 <= i <= 3 or i == -1:
            return os_(n, (0.75, 0.55, 0.95, 0.75, 0.55, 0.35, 0.35, 0.35)[j] if i != 1 else (0.30, 0.55, 0.95, 0.80, 0.55, 0.35, 0.35, 0.35)[j])
        return mix(BRUN_C, BRUN, 0.35 + 0.25 * _alea(c, 3)) if j in (0, 1, 6, 7) else mix(BRUN_S, BRUN, 0.28 if j == 2 else 0.05)
    # les grands pans de la cuisse sont posés sur la chair : le congé de soudure les aurait fondus
    P = dict(z=(1010, 590, 0.140), a=(738, 758, 0.130), b=(1022, 648, 0.160), c=(1192, 762, 0.152), d=(1217, 900, 0.170), e=(1206, 1040, 0.166), f=(1190, 1190, 0.154), g=(1112, 1156, 0.188),
             h=(1056, 1124, 0.176), i=(950, 1096, 0.150), j=(840, 980, 0.146), k=(1018, 888, 0.212), l=(1116, 906, 0.216))
    P = {k: debout(vu(*q)) for k, q in P.items()}
    g = dalle(P, [("z b a", 0.6), ("z c b", 0.6), ("a b k", 0.72), ("a k j", 0.38), ("b l k", 0.95), ("b c l", 0.82), ("c d l", 0.62), ("d e l", 0.66), ("k l g", 0.86), ("l e g", 0.98), ("e f g", 0.55), ("k g h", 0.55), ("k h j", 0.42), ("h i j", 0.18)],
              lambda p: (p[0] - 0.024, p[1], p[2]), lambda t, n, c: os_(n, t), mix(OS, OS_S, 0.5), DUR)
    return filets(fend(colore(cage(secs), 8, col), 0.088)).add(souligne(g))


def souligne(g, large=0.0022, seuil=14.0, eclat=0.42):
    """Trait clair sur les arêtes saillantes et les bords des plaques, comme au pinceau sur l'artwork (matières Dur et Poil ;
    sur la « Robe », c'est « filets » qui s'en charge)."""
    ar, nor = {}, []
    for k, (t, m) in enumerate(g.f):
        a, b, c = (np.asarray(g.v[i]) for i in t)
        n = np.cross(b - a, c - a); nor.append(n / max(1e-12, np.linalg.norm(n)))
        if m != ROBE:
            for x, y in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
                ar.setdefault((min(x, y), max(x, y)), []).append(k)
    for (x, y), l in ar.items():
        if len(l) != 2 or nor[l[0]] @ nor[l[1]] > math.cos(math.radians(seuil)):
            continue
        a, b = np.asarray(g.v[x]), np.asarray(g.v[y])
        L = np.linalg.norm(b - a)
        ce = [np.mean([np.asarray(g.v[i]) for i in g.f[k][0]], axis=0) for k in l]
        if L < 0.020 or nor[l[0]] @ (ce[1] - a) > -1e-5:                    # pli rentrant
            continue
        e = (b - a) / L
        for k, c in zip(l, ce):
            q = c - a; q = q - e * (q @ e); dq = np.linalg.norm(q)
            w = q / dq * min(large, dq)
            col = g.fc.get(k, (0.3, 0.3, 0.3)); col = col[0] if isinstance(col, list) else col
            r = mix(col[:3], tuple(min(1.0, v * 1.9 + 0.05) for v in col[:3]), eclat)
            o = (nor[l[0]] + nor[l[1]]) * 0.0004
            i = [g.vert(p + o, r) for p in (a, b, b + w, a + w)]
            m = g.f[k][1]
            for t in ((i[0], i[1], i[2]), (i[0], i[2], i[3])):
                p = [np.asarray(g.v[z]) for z in t]
                if np.cross(p[1] - p[0], p[2] - p[0]) @ nor[k] < 0:
                    t = (t[0], t[2], t[1])
                g.fc[len(g.f)] = [tuple(r) + (0.5,)] * 3 if m == POIL else tuple(r)
                g.face(t, m)
    return g


OS5 = [(1.0, 0.10), (0.22, 1.0), (-0.85, 0.62), (-0.85, -0.62), (0.22, -1.0)]        # arête dessus, arête dehors, dessous plat


def genouillere(c, haut, bas_, devant, r, dents):
    """Manchon d'os dentelé qui coiffe une articulation : col, renflement, bord en pointes. Matière Dur."""
    c, H, B = (np.asarray(x, float) for x in (c, haut, bas_))
    n = len(dents)
    ang = [2 * math.pi * (j + 0.5) / n for j in range(n)]
    anneau = lambda k, d: [(k * math.cos(a), k * math.sin(a), q) for a, q in zip(ang, d)]
    m = fut([H, c, c + (B - c) * 0.62], [anneau(0.68, [0.0] * n), anneau(1.0, [0.006 * (-1) ** j for j in range(n)]), anneau(0.84, dents)],
            [(r, r * 0.92)] * 3, devant, DUR)
    return souligne(colore(m, n, lambda i, j, nn, ce: mix(mix(CORNE_C, OS_C, 0.55 * pas(-0.1, 0.8, nn.z)), BRUN, 0.5 * pas(0.0, -0.9, nn.z)) if i in (0, 1) else BRUN_S, 0.12), seuil=26)


def arriere():
    x = HANCHE[0]
    haut = haut_patte()
    J, C = np.array(JARRET), np.array(CHEVILLE)
    sur = lambda t, d=0.0: tuple(J + (C - J) * t + np.array((0, d * 0.89, d * 0.45)))
    T = fut([sur(-0.05, -0.010), sur(0.18, -0.004), sur(0.48, 0.002), sur(0.76, 0.002), sur(0.95), sur(1.03, 0.004)], OS5,
            [(0.036, 0.034), (0.042, 0.037), (0.034, 0.031), (0.036, 0.033), (0.044, 0.039), (0.030, 0.028)], (0, 0.8, 0.4))

    def ct(i, j, n, c):
        if j == 1 and i in (1, 2, 3):
            return mix(BRUN_C, CORNE_C, 0.45) if i == 2 else mix(BRUN_S, BRUN, 0.7)
        return mix(BRUN, BRUN_C, 0.55 if i in (1, 2) else 0.25) if j in (0, 4) else mix(BRUN_S, BRUN, 0.25)
    bas_ = filets(fend(colore(T, 5, ct), 0.180))
    ja = _unit(np.array(debout(vu(706, 1400, 0.128))) - J)                                             # direction de la jambe
    bas_.add(genouillere(J + (0, -0.004, 0), J + ja * 0.045 + (0, -0.004, 0.012), sur(0.20, 0.004), (0, 1, 0.3), 0.058, [0.034, -0.016, -0.004, -0.018, -0.018, -0.004, -0.016, 0.034]))
    bas_.add(genouillere(sur(0.93, 0.0), sur(0.82, -0.004), sur(1.04, 0.004), (0, 1, 0.4), 0.050, [0.0, -0.012, 0.008, -0.006, -0.006, 0.008, -0.012, 0.0]))
    return haut, bas_, serre_(x, CHEVILLE[1], CHEVILLE[2])


def griffe_pans(base, bout, r, haut=(0, 0, 1)):
    """Griffe à quatre pans : arête claire dessus, flancs bruns, pointe presque noire."""
    B, T = np.asarray(base, float), np.asarray(bout, float)
    ax = _unit(T - B); c = _unit(np.cross(ax, haut)); h = np.cross(c, ax); L = np.linalg.norm(T - B)
    c = c if c[0] > 0 else -c
    secs = []
    for t, k, f in ((-0.10, 0.80, 0.0), (0.12, 1.0, 0.06), (0.55, 0.62, 0.10), (1.0, 0.05, 0.0)):
        o = B + ax * L * t + h * L * f
        secs.append([o + h * r * k, o + c * r * k * 0.78, o - h * r * k * 0.8, o - c * r * k * 0.78])
    return colore(cage(secs, DUR), 4, lambda i, j, n, ce: mix(GRIFFE_B, GRIFFE_P, 0.75 if i == 2 else 0.1) if n.z > 0.1 else mix(GRIFFE_B, GRIFFE_P, 0.65), 0.10)


def serre_(x, y, z):
    """Pied de coureur : deux longs doigts devant, un éperon derrière ; phalanges cuirassées, griffes sombres."""
    PH = [(1.0, 0.0), (0.45, 0.92), (-0.75, 0.80), (-0.75, -0.80), (0.45, -0.92)]
    g = Geo()
    ton = lambda i, j, n, c: mix(BRUN_C, CORNE_C, 0.10) if n.z > 0.35 else mix(BRUN, BRUN_C, 0.15) if n.z > -0.2 else BRUN_S
    v = Volume(sym=False)
    v.ell((x, y + 0.002, z - 0.008), (0.032, 0.036, 0.034), k=0)
    for dx, k in ((0.024, 1.0), (-0.030, 0.94)):
        P = [np.array((x + dx * t, y + a * k, h)) for t, a, h in ((0.45, 0.004, 0.106), (0.95, 0.046, 0.068), (1.35, 0.094, 0.038), (1.55, 0.128, 0.027))]
        v.chain([(tuple(p - (0, 0, 0.004)), q) for p, q in zip(P, (0.022, 0.019, 0.017, 0.013))], k=0.006)
        for i, (a, b) in enumerate(zip(P, P[1:])):                                       # chaque phalange recouvre la suivante, en tuile
            u, r = _unit(b - a), 0.0285 - 0.0025 * i
            m = fut([a - u * 0.006, a + (b - a) * 0.30, b + u * 0.007, b + u * 0.004], PH, [(r * 0.80, r * 0.80), (r, r), (r * 0.94, r * 0.96), (r * 0.6, r * 0.6)], (0, 0.5, 1), DUR)
            g.add(colore(m, 5, ton, 0.14))
        e = P[-1]
        g.add(griffe_pans(e + (0, -0.004, 0.0), e + (dx * 0.35, 0.098 * k, -0.0255), 0.0285))
    v.chain([((x, y - 0.018, 0.086), 0.024), ((x, y - 0.040, 0.066), 0.020)], k=0.006)     # éperon
    g.add(griffe_pans((x, y - 0.044, 0.070), (x, y - 0.054, 0.004), 0.0280, (0, -1, 0.1)))
    v.plane((0, 0, 0.004), (0, 0, -1), k=0.002)
    return filets(fini(v, 56, 0.0060, lambda p, n: mix(BRUN, BRUN_S, 0.5 * pas(0.3, -0.7, n.z)), doux=0.3, regul=0.2, nuance=0.12)).add(souligne(g, seuil=58))


def avant():
    x = EPAULE[0]
    U = fut([(x - 0.050, 0.330, 1.010), (x - 0.026, 0.305, 0.930), (x + 0.004, 0.250, 0.840), (x + 0.010, 0.222, 0.806)], OS5, [(0.060, 0.030), (0.056, 0.034), (0.034, 0.026), (0.020, 0.016)], (0, 1, 0.2))
    haut = filets(fend(colore(U, 5, lambda i, j, n, c: rouille(n, 0.30)), 0.03))
    P = dict(A=vu(1400, 618, 0.146), B=vu(1545, 572, 0.100), C=vu(1615, 665, 0.108), D=vu(1640, 760, 0.124), E=vu(1645, 850, 0.126), F=vu(1482, 1000, 0.158), G=vu(1328, 1046, 0.160), H=vu(1420, 838, 0.168),
             I=vu(1412, 706, 0.176), J=vu(1520, 816, 0.200), K=vu(1566, 832, 0.200), N=vu(1545, 655, 0.188))
    haut.add(souligne(dalle(P, [("A B N", 0.95), ("A N I", 0.90), ("I N J", 0.85), ("N K J", 0.95), ("B C N", 0.80), ("C D N", 0.78), ("N D K", 0.86), ("I J H", 0.45), ("H J G", 0.55), ("J K G", 0.60), ("K F G", 0.46), ("K E F", 0.40), ("D E K", 0.42)],
                   lambda p: (p[0] - 0.012 - 0.033 * pas(0.36, 0.30, p[1]), p[1], p[2]), lambda t, n, c: rouille(n, t), mix(ROUILLE_S, ROUILLE, 0.3), POIL)))
    B = fut([(x + 0.010, 0.216, 0.822), (x + 0.010, 0.246, 0.792), (x + 0.010, 0.290, 0.770), (x + 0.010, 0.318, 0.764)], OS5, [(0.026, 0.022), (0.043, 0.028), (0.033, 0.024), (0.018, 0.015)], (0, 0.4, 1))
    bas_ = filets(colore(B, 5, lambda i, j, n, c: os_(n, 0.7 if j in (0, 4) else 0.25)))
    M = fut([(x + 0.010, 0.300, 0.768), (x + 0.010, 0.330, 0.764), (x + 0.010, 0.352, 0.758)], OS5, [(0.017, 0.015), (0.019, 0.017), (0.010, 0.010)], (0, 0.2, 1))
    main = filets(colore(M, 5, lambda i, j, n, c: os_(n, 0.45)))
    for dx in (0.010, -0.010):
        main.add(griffe((x + 0.010 + dx, 0.342, 0.762), (x + 0.010 + dx * 1.4, 0.392, 0.728), 0.0135, col=OS, pointe=GRIFFE_B, courbe_=0.40, plat=0.7))
    return haut, bas_, main


# ----------------------------------------------------------------------------- queue
def queue():
    T = [(-0.230, 1.070, 0.945, 0.852, 0.100), (-0.330, 1.030, 0.935, 0.864, 0.086), (-0.430, 0.982, 0.906, 0.862, 0.067), (-0.530, 0.916, 0.868, 0.843, 0.044), (-0.610, 0.858, 0.834, 0.820, 0.023), (-0.680, 0.806, 0.801, 0.797, 0.004)]

    def sec(y, h, e, b, w, k=1.0, dy=0.0):
        m = (h + b) / 2
        q = lambda x, z: (x * k, y + dy, m + (z - m) * k)
        return sym_([q(0, h), q(w * 0.60, h - 0.30 * (h - e)), q(w, e), q(w * 0.60, b + 0.18 * (e - b)), q(0, b)])
    segs = []
    for a, b in ((0, 2), (2, 3), (3, 5)):
        L = ([sec(*T[a], k=0.86, dy=0.045)] if a else []) + [sec(*t) for t in T[a:b + 1]]
        n = len(L[0])

        def col(i, j, nn, ce):
            k = j if j < n // 2 else n - 1 - j
            return rouille(nn, (0.85, 0.62)[k] + 0.12 * _alea(ce, 4)) if k < 2 else mix(os_(nn, 0.15), mix(OS_S, BRUN, 0.4), 0.50)
        segs.append(filets(fend(colore(cage(L), n, col), 0.095)))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=9, roll=11)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if any(veut(k) for k in ("tete", "cornes", "yeux2", "yeux3")) else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("cornes"):
        a.cornes("cornes", cornes(), t, FRONT, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    for nom, k, q in (("yeux", 1.14, OEIL), ("yeux2", 0.95, OEIL2), ("yeux3", 0.80, OEIL3)):
        if veut(nom):
            a.piece(nom, (0, 0, 0), [("Oeil", oeil_noir(k), (0, 0, 0), None)])
            if nom != "yeux":
                s = Vector(siege(t, q)[0]) - Vector(TETE)
                a.pose(nom, q, yaw=9, roll=11)
                print("[siege] %s (%.4f, %.4f, %.4f)" % (nom, s.x, s.z, s.y))
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")], [("FootTip", (EPAULE[0], 0.385, 0.735), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, JARRET, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.055, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
