"""Rascasse volante : modèle définitif, d'après l'artwork 14 (en bas à droite). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (+62°, 1 m = 376 px) : lèvre (y 0,56 ; z 0,56), dos 0,85, ventre 0,43, œil (±0,11 ; 0,40 ; 0,67),
bouts des épines et des rayons un à un. Le corps est petit ; ce sont les rayons libres qui font la bête. Chaque épine et chaque rayon est une
lame annelée (`lame`), posée sans soudure : seule la chair de leur base se fond dans la peau. Les nageoires molles sont des nappes minces à rayons roses.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea

A = "rascasse"

CREME = srgb("#e8cdb4")
CREME_O = srgb("#c39a7e")
ROUX = srgb("#a85a34")
BRUN = srgb("#7a3b26")
SOMBRE = srgb("#4d241b")
ROSE = srgb("#c08a72")
VITRE = srgb("#7f868c")
VITRE_O = srgb("#676c73")
POINT = srgb("#2b2a2e")
NOIR = srgb("#151213")
GUEULE = srgb("#2a1512")
GENCIVE = srgb("#8a4c40")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.140, 0.640), (0, 0.235, 0.630), (0, -0.270, 0.620), (0, -0.05, 0.64), (0, -0.010, 0.846)
EPAULE, COUDE = (0.108, 0.125, 0.575), (0.185, 0.030, 0.530)
HANCHE, GENOU = (0.045, 0.170, 0.445), (0.075, 0.165, 0.375)
MACHOIRE = (0, 0.375, 0.510)
Q2, Q3 = (0, -0.400, 0.605), (0, -0.500, 0.597)
OEIL = (0.120, 0.404, 0.676)
CIL = (0.082, 0.375, 0.735)


def _c(*pts):
    x, y = zip(*sorted(pts))
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


haut = _c((-0.62, 0.665), (-0.584, 0.666), (-0.53, 0.660), (-0.458, 0.680), (-0.40, 0.720), (-0.277, 0.782), (-0.145, 0.830), (0.0, 0.853), (0.145, 0.850), (0.24, 0.818), (0.313, 0.772), (0.40, 0.725),
          (0.46, 0.692), (0.505, 0.655), (0.545, 0.612), (0.575, 0.585))
bas = _c((-0.62, 0.518), (-0.566, 0.518), (-0.458, 0.532), (-0.30, 0.488), (-0.15, 0.448), (0.0, 0.428), (0.18, 0.424), (0.325, 0.440), (0.40, 0.458), (0.446, 0.474), (0.52, 0.510), (0.554, 0.536), (0.575, 0.55))
large = _c((-0.62, 0.020), (-0.56, 0.026), (-0.458, 0.040), (-0.30, 0.074), (-0.15, 0.103), (0.0, 0.118), (0.15, 0.127), (0.28, 0.130), (0.40, 0.116), (0.48, 0.100), (0.535, 0.078), (0.575, 0.050))
milieu = _c((-0.62, 0.592), (-0.458, 0.605), (-0.30, 0.630), (0.0, 0.640), (0.20, 0.625), (0.40, 0.590), (0.50, 0.570), (0.575, 0.560))


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(23 * p[1] + 17 * p[2] + a) * math.cos(21 * p[2] - 19 * x + 2.1 * a) + math.sin(41 * p[1] - 37 * p[2] + 3.3 * a + 23 * x))


# ----------------------------------------------------------------------------- robe : bandes verticales
BANDES = [-0.590, -0.560, -0.538, -0.508, -0.484, -0.452, -0.426, -0.388, -0.362, -0.318, -0.292, -0.248, -0.226, -0.176, -0.152, -0.102, -0.078, -0.028, -0.004, 0.046, 0.071, 0.118, 0.142, 0.186, 0.209, 0.246,
          0.268, 0.296, 0.315, 0.340, 0.358, 0.381, 0.398, 0.420, 0.437, 0.458, 0.475, 0.496, 0.512, 0.532]
_pente = _c((-0.60, -0.10), (0.0, -0.20), (0.235, -0.36), (0.40, 0.0), (0.55, 0.60), (0.62, 0.62))


def phi(p):
    """Les bandes suivent cette valeur : elles fuient vers l'arrière sur le flanc, tombent droit sous l'œil, filent vers la lèvre sur le museau."""
    return p[1] + _pente(p[1]) * (p[2] - 0.66)


def _bande(p):
    """Rang de la bande : impair = brune (large), pair = crème (étroite)."""
    return int(np.searchsorted(BANDES, phi(p)))


def robe(p, n=None):
    k = _bande(p)
    if p[2] < bas(p[1]) + 0.022:
        return mix(CREME, CREME_O, 0.45 + 0.3 * _al(p, 4))
    if k % 2 == 0:
        return mix(CREME, CREME_O, 0.15 + 0.30 * _al(p, 5) + 0.3 * pas(0.60, 0.46, p[2]))
    c = mix(BRUN, SOMBRE, 0.30 + 0.35 * _al(p, 3)) if k % 4 == 1 else mix(BRUN, ROUX, 0.55 + 0.35 * _al(p, 3))
    return mix(c, ROUX, 0.45 * pas(0.62, 0.46, p[2]))


def raye(m, coul=robe, colle=0.24):
    """Découpe la peau le long de chaque bande : la rayure est une arête nette, pas une file de facettes au hasard."""
    v = [phi(p) for p in m.v]
    for b in BANDES:
        if min(v) < b < max(v):
            m = coupe(m, lambda p, b=b: phi(p) - b, colle=colle)
    for k, (f, mat) in enumerate(m.f):
        ce = sum((m.v[i] for i in f), Vector()) / 3
        q = Vector((abs(ce.x), ce.y, ce.z))
        n = (m.v[f[1]] - m.v[f[0]]).cross(m.v[f[2]] - m.v[f[0]])
        n = n.normalized() if n.length > 0 else Vector((0, 0, 1))
        m.fc[k] = tuple(min(1.0, x * (1 + 0.09 * _alea(q, 5))) for x in coul(q, n)[:3])
    for k, (_, mat) in enumerate(m.f):                                # comme l'hippocampe : congé réduit au minimum entre ses propres pièces, la rayure passe
        m.fc[k] = m.fc[k][:3] + (0.8,)
    return m


def tronc(y0, y1, a, b, k_bout=0.02):
    return fuseau(haut, bas, large, milieu, y0, y1, _c((y0 - 0.1, 0.89), (y0, 0.90), (a, 1.0), (b, 1.0), (y1, 0.92), (y1 + 0.1, 0.91)), carre=2.05, k_bout=k_bout)


def corps():
    return raye(taille(tronc(-0.320, 0.205, -0.270, 0.140), 70, 0.0070, robe, nuance=0.12, compact=0.10, doux=0.3, tol=0.10))


def cou():
    return raye(taille(tronc(0.070, 0.300, 0.140, 0.235), 34, 0.0070, robe, nuance=0.12, compact=0.10, doux=0.3, tol=0.10))


# ----------------------------------------------------------------------------- lames : épines et rayons
def lame(axe, larg, plat, dehors, anneaux, c1, c2, decale=0.0, fin=True):
    """Lame annelée posée le long d'axe (points). larg(t) : demi-largeur ; plat : épaisseur / largeur ; dehors : normale de la lame.

    anneaux : nombre de bandes, alternées c1 (base) et c2 ; un rang de sommets par bord d'anneau : la limite est une arête."""
    P = [np.asarray(p, float) for p in lisse(axe, 6)]
    L = np.r_[0, np.cumsum([np.linalg.norm(b - a) for a, b in zip(P, P[1:])])]
    L /= L[-1]
    au = lambda t: np.array([np.interp(t, L, [p[i] for p in P]) for i in range(3)])
    ts = [(i, i / anneaux) for i in range(anneaux)]
    if fin:
        ts += [(i, (i + 0.5) / anneaux) for i in (anneaux - 2, anneaux - 1)]
    ts = sorted(ts, key=lambda q: q[1]) + [(anneaux - 1, 0.985)]
    N = _un(dehors)
    g = Maille()
    rows = []
    for i, (_, t) in enumerate(ts):
        t2 = min(0.99, max(0.0, t + 0.25 / anneaux * _alea((t, axe[0][1], axe[-1][2]), 3) * (0 < i < anneaux)))
        d = _un(au(min(1, t2 + 0.02)) - au(max(0, t2 - 0.02)))
        w = _un(np.cross(N, d))
        n = np.cross(d, w)
        r = larg(t2)
        c = au(t2) + w * decale * r
        rows.append([g.vert(c + v, (1, 1, 1)) for v in (w * r, n * r * plat, -w * r, -n * r * plat)])
    tip, pied = g.vert(P[-1], (1, 1, 1)), g.vert(P[0], (1, 1, 1))
    ce = lambda f: sum((g.v[i] for i in f), Vector()) / len(f)

    def face(f, k):
        col = c1 if k % 2 == 0 else c2
        q = ce(f)
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.13 * _alea(q, 4))) for x in col[:3])
        g.face(f, ROBE)
    for k, (a, b) in enumerate(zip(rows, rows[1:])):
        for j in range(4):
            j2 = (j + 1) % 4
            face((a[j], a[j2], b[j2]), ts[k][0])
            face((a[j], b[j2], b[j]), ts[k][0])
    for j in range(4):
        face((rows[0][(j + 1) % 4], rows[0][j], pied), 0)
        face((rows[-1][j], rows[-1][(j + 1) % 4], tip), anneaux - 1)
    return pose(g)


def _un(v):
    v = np.asarray(v, float)
    return v / max(1e-9, np.linalg.norm(v))


def nappe(G, e, col):
    """Nappe mince à deux faces sur une grille de points G[i][j] ; e : demi-épaisseur, nulle sur les bords. col(i, j, tri, cote)."""
    G = [[np.asarray(p, float) for p in r] for r in G]
    n, m = len(G), len(G[0])
    N = [[None] * m for _ in range(n)]
    for i in range(n):
        for j in range(m):
            du = G[min(i + 1, n - 1)][j] - G[max(i - 1, 0)][j]
            dv = G[i][min(j + 1, m - 1)] - G[i][max(j - 1, 0)]
            N[i][j] = _un(np.cross(du, dv))
    g = Maille()
    bord = [[g.vert(p, (1, 1, 1)) for p in r] for r in G]              # les deux faces partagent leur bord : la nappe est close
    for s in (1, -1):
        V = [[bord[i][j] if i in (0, n - 1) or j in (0, m - 1) else g.vert(G[i][j] + N[i][j] * s * e, (1, 1, 1)) for j in range(m)] for i in range(n)]
        for i in range(n - 1):
            for j in range(m - 1):
                for t, f in enumerate(((V[i][j], V[i + 1][j], V[i + 1][j + 1]), (V[i][j], V[i + 1][j + 1], V[i][j + 1]))):
                    q = sum((g.v[k] for k in f), Vector()) / 3
                    g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.10 * _alea(q, 6))) for x in col(i, j, t, s)[:3])
                    g.face(f if s > 0 else (f[0], f[2], f[1]), ROBE)
    return pose(g)


def molle(base, bouts, creux=0.0, dehors=(1, 0, 0), points=True, graine=1):
    """Nageoire molle : une nappe gris bleuté, des rayons roses en relief, des points noirs en rangs. base, bouts : un point par rayon."""
    B, T = [np.asarray(p, float) for p in base], [np.asarray(p, float) for p in bouts]
    n = len(B)
    U = (0.0, 0.34, 0.70, 1.0)
    g = Maille()
    # Un panneau clos par intervalle : d'un seul tenant, la nappe serait le plus grand morceau du segment et le jeu la prendrait pour la chair.
    for i in range(n - 1):
        bm, tm = (B[i] + B[i + 1]) / 2, (T[i] + T[i + 1]) / 2
        G = [[B[i] * 0.98 + bm * 0.02 + (T[i] * 0.98 + tm * 0.02 - B[i] * 0.98 - bm * 0.02) * u for u in U], [bm + (tm - bm) * u * (1 if u < 1 else 0.945) for u in U], [B[i + 1] * 0.98 + bm * 0.02 + (T[i + 1] * 0.98 + tm * 0.02 - B[i + 1] * 0.98 - bm * 0.02) * u for u in U]]
        g.add(nappe(G, 0.0028, lambda a, j, t, s, i=i: mix(VITRE, VITRE_O, 0.35 + 0.30 * ((i * 7 + a * 5 + j * 3 + t) % 3)) if j else mix(VITRE_O, ROSE, 0.35)))
    for b, t in zip(B, T):
        g.add(pose(_rayon(b, b + (t - b) * 1.02, 0.0052, ROSE, dehors)))
    if points:
        X = _un(dehors)
        for i in range(n - 1):
            for k, u in enumerate((0.36, 0.56, 0.76, 0.92)):
                if (i * 5 + k * 3 + graine) % 7 == 0:
                    continue
                f = 0.5 + 0.18 * _alea((i, k, graine), 3)
                b, t = B[i] + (B[i + 1] - B[i]) * f, T[i] + (T[i + 1] - T[i]) * f
                c, d = b + (t - b) * (u - 0.03 * (i % 2)), _un(t - b)
                w = np.cross(X, d)
                r = 0.0095 * (1 + 0.25 * _alea((k, i, graine), 5))
                for s in (1, -1):
                    P = [c + X * s * 0.0042 + (d * math.cos(a) * 1.15 + w * math.sin(a)) * r for a in (0.3, 1.5, 2.8, 4.1, 5.3)]
                    h = Maille()
                    I = [h.vert(p, (1, 1, 1)) for p in P]
                    for a in range(1, 4):
                        h.fc[len(h.f)] = POINT
                        h.face((I[0], I[a], I[a + 1]) if s > 0 else (I[0], I[a + 1], I[a]), ROBE)
                    g.add(pose(_vers(h, X * s)))
    return g


def _vers(h, n):
    for k, (i, mat) in enumerate(h.f):
        p, q, r = (h.v[a] for a in i)
        if (q - p).cross(r - p).dot(Vector(n)) < 0:
            h.f[k] = ((i[0], i[2], i[1]), mat)
    return h


def _rayon(a, b, r, col, dehors):
    """Rayon de nageoire molle : prisme à trois pans."""
    g = Maille()
    a, b = np.asarray(a, float), np.asarray(b, float)
    d = _un(b - a)
    X = _un(dehors)
    w = _un(np.cross(X, d))
    A_ = [g.vert(a + v * r, (1, 1, 1)) for v in (X * 1.1, -X * 1.1, w * 0.9)]
    B_ = [g.vert(b + v * r * 0.35, (1, 1, 1)) for v in (X * 1.1, -X * 1.1, w * 0.9)]
    for j in range(3):
        k = (j + 1) % 3
        for f in ((A_[j], A_[k], B_[k]), (A_[j], B_[k], B_[j])):
            p, q, s = (g.v[i] for i in f)
            m = Vector((a + b) / 2)
            o = (q - p).cross(s - p).dot((p + q + s) / 3 - m) > 0
            g.fc[len(g.f)] = col
            g.face(f if o else (f[0], f[2], f[1]), ROBE)
    return g


# ----------------------------------------------------------------------------- dos : épines venimeuses
EPINES = [((0.259, 0.385), (0.340, 0.880), 0.983, 0.0187, 5), ((0.217, 0.325), (0.265, 0.960), 1.095, 0.0231, 7), ((0.150, 0.123), (0.148, 1.020), 1.196, 0.0294, 7), ((0.060, -0.082), (0.010, 1.030), 1.212, 0.0281, 7),
          ((-0.006, -0.210), (-0.095, 1.000), 1.162, 0.0244, 7), ((-0.072, -0.335), (-0.195, 0.980), 1.132, 0.0219, 7), ((-0.139, -0.420), (-0.275, 0.950), 1.087, 0.0194, 7), ((-0.187, -0.484), (-0.330, 0.915), 1.047, 0.0169, 7),
          ((-0.240, -0.524), (-0.380, 0.880), 1.010, 0.0156, 7)]


def dos():
    m = Maille()
    # gaine de chair commune : c'est elle qui se soude au dos
    v = Volume(True)
    v.chain([((0, y, haut(y) - 0.014), 0.021) for y in np.linspace(0.262, -0.250, 9)], k=0.0, sx=0.8)
    for (yb, yt), (ym, zm), zt, r, n in EPINES:
        b, t = np.array((0, yb, haut(yb))), np.array((0, yt, zt))
        v.chain([(tuple(b), 0.019), (tuple(b + (np.array((0, ym, zm)) - b) * 0.36), 0.0100)], k=0.010, sx=0.6)
    g = taille(v, 48, 0.0055, lambda p, n: mix(BRUN, SOMBRE, 0.35 + 0.4 * _al(p, 3)), nuance=0.13, compact=0.05, doux=0.3)
    m.add(filets(g))
    for i, ((yb, yt), (ym, zm), zt, r, n) in enumerate(EPINES):
        b = (0, yb, haut(yb) - 0.006)
        # la gaine s'évase avant la pointe : lambeau de peau, large sur les premières épines
        ev = 0.75 if 1 <= i <= 3 else 0.35 if i in (0, 4) else 0.12
        w = lambda t, r=r, ev=ev: r * (1.0 - 0.42 * t + ev * math.exp(-((t - 0.82) / 0.13) ** 2)) * (1 if t < 0.88 else ((1 - t) / 0.12) ** 0.8 * 0.92 + 0.06)
        m.add(lame([b, (0, ym, zm), (0, yt, zt)], w, 0.55, (1, 0, 0), n, CREME, BRUN if i % 2 else mix(BRUN, ROUX, 0.6)))
    return m


# ----------------------------------------------------------------------------- pectorales : onze rayons libres
RACINE = np.array((0.128, 0.120, 0.575))
RAYONS = [((0.270, -0.292, 0.742), 0.055, 0.0256), ((0.325, -0.375, 0.600), 0.045, 0.0306), ((0.350, -0.352, 0.450), 0.030, 0.0319), ((0.365, -0.302, 0.318), 0.022, 0.0319), ((0.362, -0.196, 0.205), 0.016, 0.0331),
          ((0.350, -0.138, 0.1125), 0.010, 0.0294), ((0.330, -0.034, 0.0825), 0.006, 0.0281), ((0.292, 0.110, 0.1100), 0.002, 0.0250), ((0.255, 0.196, 0.100), -0.004, 0.0225), ((0.215, 0.254, 0.168), -0.010, 0.0200),
          ((0.175, 0.292, 0.268), -0.014, 0.0169)]


def _pectorale(t0, t1):
    """Rayons entre les parts t0 et t1 de leur longueur, et la palmure qui les tient jusqu'à mi-course."""
    m = Maille()
    ax = []
    n_ = _un((0.80, 0.55, 0.12))
    for i, (bout, arc, r) in enumerate(RAYONS):
        b = np.array(bout)
        a = RACINE + _un(b - RACINE) * 0.018
        lg = np.linalg.norm(b - a)
        h = _un(np.cross(b - a, n_))                         # dans le plan de l'éventail : le rayon s'arque vers le haut ou l'avant, sa pointe retombe
        P1, P2, P3 = (a + (b - a) * u + h * lg * q * (1 if i < 5 else 1 - 0.26 * (i - 4)) + np.array((0.035 * v, 0, 0)) for u, q, v in ((0.33, 0.060, 0.8), (0.66, 0.090, 1.0), (0.88, 0.064, 0.6)))
        P = [np.asarray(p, float) for p in lisse([a, P1, P2, P3, b], 4)]
        L = np.r_[0, np.cumsum([np.linalg.norm(q - p) for p, q in zip(P, P[1:])])]
        L /= L[-1]
        ax.append((lambda t, P=P, L=L: np.array([np.interp(t, L, [p[i] for p in P]) for i in range(3)]), r))
    for i, (f, r) in enumerate(ax):
        tot = 9 if i < 7 else 7
        ks = [k for k in range(tot) if t0 - 1e-6 <= k / tot < t1 - 1e-6]
        a, b = ks[0] / tot, min(1.0, (ks[-1] + 1) / tot)
        larg = lambda t, a=a, b=b, r=r: r * (0.50 + 1.05 * (a + (b - a) * t) - 0.50 * (a + (b - a) * t) ** 3) * (1.0 if a + (b - a) * t < 0.70 else max(0.06, (1 - (a + (b - a) * t)) / 0.30) ** 0.75)
        pts = [tuple(f(a + (b - a) * t)) for t in (0, 0.25, 0.5, 0.75, 1.0)]
        pair = ks[0] % 2 == 0
        brun = mix(BRUN, ROUX, 0.25 + 0.5 * (i % 2))
        m.add(lame(pts, larg, 0.26, n_, len(ks), CREME if pair else brun, brun if pair else CREME, fin=b == 1.0))
    # palmure : du brun, tachée, entre les rayons
    T = [t for t in (0.10, 0.27, 0.42, 0.56) if t0 - 0.02 <= t <= max(t1, 0.27) + (0.32 if t1 >= 1 else 0.0)]
    if len(T) > 1:
        for i in range(len(ax) - 1):
            G = []
            for h in (0.0, 0.5, 1.0):
                q = [ax[i][0](t) * (1 - h) + ax[i + 1][0](t) * h for t in T]
                if h == 0.5:
                    q[-1] = q[-1] * 0.7 + q[-2] * 0.3 if t1 >= 1 else q[-1]
                G.append([p - n_ * 0.003 for p in q])
            m.add(nappe(G, 0.0025, lambda a, j, t, s, i=i: mix(CREME_O, ROUX, 0.45) if (j + i) % 3 == 0 else mix(BRUN, SOMBRE, 0.25 + 0.25 * ((i + j) % 2))))
    return m


def avant():
    v = Volume(True)
    v.chain([(tuple(RACINE + (-0.040, 0.012, 0.0)), 0.040), (tuple(RACINE + (0.022, -0.028, -0.010)), 0.030)], k=0.0)
    v.chain([(tuple(RACINE + (0.0, 0.0, 0.012)), 0.026), (tuple(RACINE + (0.040, -0.060, 0.018)), 0.012)], k=0.02)
    v.chain([(tuple(RACINE + (0.0, 0.005, -0.020)), 0.026), (tuple(RACINE + (0.045, 0.012, -0.090)), 0.012)], k=0.02)
    v.sym = False
    h = filets(taille(v, 22, 0.0060, lambda p, n: mix(ROUX, CREME, 0.5 + 0.5 * math.copysign(1, math.sin(60 * p.z + 25 * p.y))) if p.x > 0.12 else mix(CREME, CREME_O, 0.5), nuance=0.12, compact=0.1, doux=0.3))
    h.add(_pectorale(0.0, 0.28))
    return h, _pectorale(0.27, 1.0)


# ----------------------------------------------------------------------------- pelviennes
PELV = [((0.105, 0.345, 0.312), 0.0120), ((0.118, 0.300, 0.262), 0.0135), ((0.128, 0.252, 0.226), 0.0145), ((0.130, 0.178, 0.212), 0.0145), ((0.122, 0.110, 0.240), 0.0130)]


def arriere():
    r0 = np.array((0.048, 0.178, 0.430))
    v = Volume(False)
    v.chain([(tuple(r0 + (-0.012, 0, 0.035)), 0.027), (tuple(r0 + (0.008, 0.002, -0.022)), 0.017)], k=0.0)
    h = filets(taille(v, 14, 0.0055, lambda p, n: mix(CREME, ROUX, 0.35), nuance=0.12))
    b = Maille()
    for i, (t, r) in enumerate(PELV):
        t = np.array(t)
        a = r0 + _un(t - r0) * 0.012
        mi = a + (t - a) * 0.5 + np.array((0.022, 0.012, 0.0))
        w = lambda u, r=r: r * (0.62 + 0.6 * u) * (1 if u < 0.72 else max(0.1, (1 - u) / 0.28))
        c = lisse([a, mi, t], 6)
        h.add(lame([c[0], c[2], c[4]], lambda u, w=w: w(0.33 * u), 0.30, (0.9, 0.25, 0.2), 2, CREME, ROUX))
        b.add(lame([c[3], c[6], c[9], c[12]], lambda u, w=w: w(0.25 + 0.75 * u), 0.30, (0.9, 0.25, 0.2), 5, CREME, ROUX if i % 2 else BRUN))
    return h, b


# ----------------------------------------------------------------------------- queue
def queue():
    s1 = raye(taille(tronc(-0.450, -0.215, -0.400, -0.270), 25, 0.0065, robe, nuance=0.12, compact=0.10, doux=0.3))
    s2 = raye(taille(tronc(-0.545, -0.355, -0.500, -0.400), 15, 0.0060, robe, nuance=0.12, compact=0.10, doux=0.3))
    s3 = raye(taille(tronc(-0.605, -0.460, -0.590, -0.500, k_bout=0.012), 13, 0.0055, robe, nuance=0.12, compact=0.10, doux=0.3))
    y = lambda X: (620 - X) / 830.0
    z = lambda Z: 0.6 + (600 - Z) / 940.0
    P = lambda L: [(0, y(a), z(b)) for a, b in L]
    # seconde dorsale et anale, en éventail arrondi
    s1.add(molle(P([(838, 440), (862, 448), (888, 458), (912, 470), (936, 484), (958, 498), (978, 512), (992, 524)]), P([(925, 335), (985, 304), (1045, 300), (1098, 325), (1135, 372), (1145, 425), (1120, 482), (1062, 522)]), graine=2))
    s1.add(molle(P([(850, 700), (872, 696), (896, 690), (920, 684), (944, 677), (966, 670), (990, 664)]), P([(915, 860), (970, 903), (1035, 917), (1090, 890), (1122, 835), (1115, 775), (1070, 720)]), graine=4))
    s3.add(molle(P([(1098, 545), (1100, 560), (1102, 575), (1103, 590), (1104, 605), (1104, 620), (1103, 635), (1100, 650), (1096, 668)]),
                 P([(1262, 418), (1302, 462), (1325, 515), (1334, 570), (1332, 628), (1328, 680), (1310, 735), (1278, 780), (1232, 790)]), graine=1))
    return s1, s2, s3


# ----------------------------------------------------------------------------- tête
_levre = _c((0.30, 0.500), (0.400, 0.505), (0.445, 0.518), (0.500, 0.542), (0.545, 0.562), (0.60, 0.572))


def crane():
    v = tronc(0.170, 0.572, 0.235, 0.560, k_bout=0.030)
    v.ell((0.082, 0.405, 0.680), (0.040, 0.058, 0.056), k=0.030)                                    # l'œil saille
    v.chain([((0.092, 0.352, 0.738), 0.017), ((0.092, 0.400, 0.728), 0.017), ((0.066, 0.452, 0.700), 0.012)], k=0.012)                          # arcade
    v.ell((0, 0.540, 0.580), (0.076, 0.036, 0.018), k=0.014)                                        # lèvre du haut, en bourrelet
    v.ell((0.102, 0.250, 0.560), (0.036, 0.070, 0.095), k=0.030)                                    # opercule
    v.cut_ell((0, 0.470, 0.715), (0.030, 0.080, 0.020), k=0.020)                                    # front creusé entre les yeux
    lev = np.vectorize(_levre)
    v.tranche(lambda p: np.where(p[..., 1] > 0.378, p[..., 2] - lev(np.clip(p[..., 1], 0.30, 0.60)), 1.0), k=0.004)
    v.cut_ell((0, 0.485, 0.535), (0.060, 0.070, 0.020), k=0.008)
    return v


def _zone_t(p, n):
    if 0.39 < p.y < 0.50 and n.z < -0.55 and abs(p.x) < 0.055 and p.z < _levre(p.y) + 0.018:
        return "gueule"
    if p.z < _levre(p.y) + 0.030 and p.y > 0.47:
        return "levre"
    d = math.hypot(p.y - OEIL[1], p.z - OEIL[2])
    if d < 0.049 and p.x > 0.05:
        return "cerne"
    return "peau"


def _peau_t(p, n):
    z = _zone_t(p, n)
    if z == "gueule":
        return GUEULE
    if z == "levre":
        return mix(ROSE, CREME_O, 0.5 + 0.4 * _al(p, 4))
    if z == "cerne":
        return mix(ROUX, CREME_O, 0.45) if p.z > OEIL[2] + 0.018 else mix(CREME, CREME_O, 0.35 + 0.3 * _al(p, 4))
    return robe(p, n)


def tete():
    v = crane()
    m = raye(taille(v, 66, 0.0056, _peau_t, _zone_t, nuance=0.11, compact=0.08, doux=0.3, tol=0.08), _peau_t, colle=0.32)
    g = Geo()
    # épines des joues et du sourcil
    for a, d, L in (((0.120, 0.352, 0.500), (0.55, -0.55, -0.35), 0.036), ((0.128, 0.300, 0.500), (0.55, -0.70, -0.25), 0.036), ((0.130, 0.250, 0.545), (0.50, -0.85, 0.0), 0.030),
                    ((0.070, 0.445, 0.720), (0.35, 0.10, 0.95), 0.030), ((0.040, 0.520, 0.640), (0.30, 0.45, 0.85), 0.022)):
        p, n = v.poser(a)
        g.add(griffe(p - n * 0.006, p + _un(d) * L, 0.0085, col=ROSE, pointe=CREME, courbe_=0.15, plat=0.7))
    # narine
    p, n = v.poser((0.045, 0.535, 0.610))
    g.add(lisere([tuple(p - n * 0.003), tuple(p + n * 0.0015)], [0.0055, 0.0030], NOIR, n=5))
    m.add(g.both())
    m.add(teinter(masse((0, 0.420, 0.535), (0.070, 0.045, 0.030)), GUEULE))
    return m


def bouche():
    w = _c((0.30, 0.100), (0.40, 0.106), (0.46, 0.100), (0.52, 0.080), (0.552, 0.060), (0.576, 0.036), (0.62, 0.03))
    b = _c((0.30, 0.440), (0.36, 0.446), (0.44, 0.462), (0.51, 0.486), (0.555, 0.510), (0.62, 0.525))
    v = fuseau(lambda y: 0.620, b, w, lambda y: _levre(y) - 0.012, 0.320, 0.582, _c((0.2, 0.86), (0.32, 0.88), (0.38, 1.0), (0.8, 1.0)), carre=2.2)
    v.ell((0, 0.546, 0.544), (0.070, 0.038, 0.020), k=0.012)                                        # lèvre boudeuse
    lev = np.vectorize(_levre)
    v.tranche(lambda p: lev(np.clip(p[..., 1], 0.30, 0.60)) - 0.001 - p[..., 2], k=0.004)
    v.cut_ell((0, 0.470, 0.540), (0.058, 0.070, 0.018), k=0.008)

    def zo(p, n):
        if n.z > 0.75 and p.y < 0.505 and abs(p.x) < w(p.y) * 0.8:
            return "gueule"
        return "levre" if p.z > _levre(p.y) - 0.022 and p.y > 0.47 else int(p.y / 0.024)
    c = lambda p, n: GUEULE if zo(p, n) == "gueule" else mix(ROSE, CREME_O, 0.4) if zo(p, n) == "levre" else mix(CREME, CREME_O, 0.4 + 0.3 * _al(p, 5)) if zo(p, n) % 2 else mix(ROUX, CREME_O, 0.62)
    m = filets(taille(v, 27, 0.0060, c, zo, nuance=0.09, compact=0.08, doux=0.3))
    m.add(teinter(masse((0, 0.455, 0.522), (0.052, 0.060, 0.010)), GENCIVE))
    # commissure : trait sombre sous la lèvre, qui tombe vers l'arrière
    bord = [v.poser((x, y, _levre(y) - 0.004)) for x, y in ((0.0, 0.590), (0.035, 0.578), (0.062, 0.550), (0.086, 0.510), (0.104, 0.460), (0.112, 0.415))]
    m.add(Geo().add(lisere([tuple(p + n * 0.0008) for p, n in bord], [0.0045, 0.0048, 0.0050, 0.0050, 0.0045, 0.0015], SOMBRE, n=3)).both())
    # barbillons ramifiés, comme des algues
    g = Geo()
    for (a, d, L) in (((0.078, 0.455, 0.500), (0.45, 0.05, -1.0), 0.090), ((0.045, 0.535, 0.525), (0.35, 0.35, -1.0), 0.070), ((0.040, 0.450, 0.470), (0.15, 0.05, -1.0), 0.045)):
        p, n = v.poser(a)
        d = _un(d)
        s = _un(np.cross(d, (1, 0.2, 0)))
        q = lambda t: p - n * 0.004 + d * L * t + s * 0.010 * math.sin(5 * t)
        g.add(lisere([tuple(q(t)) for t in (0, 0.4, 0.75, 1.0)], [0.0085, 0.0070, 0.0050, 0.0010], mix(ROUX, CREME, 0.45), n=4))
        for t, c_ in ((0.35, 1), (0.50, -1), (0.70, 1), (0.82, -1)):
            if L > 0.05:
                g.add(lisere([tuple(q(t)), tuple(q(t) + (s * c_ * 0.85 + d * 0.55) * L * 0.30)], [0.0055, 0.0010], CREME_O, n=3))
    m.add(g.both())
    return m


def oreilles():
    """Tentacule au-dessus de l'œil : une lanière annelée qui se recourbe vers l'avant."""
    a = np.array(CIL)
    P = [a - (0.004, 0, 0.012), a + (0.012, 0.050, 0.055), a + (0.030, 0.125, 0.088), a + (0.045, 0.180, 0.072)]
    w = lambda t: 0.0160 * (1 - 0.40 * t) * (1 if t < 0.8 else max(0.12, (1 - t) / 0.2))
    m = Maille()
    v = Volume(False).ell(tuple(a - (0.004, 0.0, 0.008)), (0.016, 0.020, 0.020), k=0)
    m.add(taille(v, 8, 0.0050, lambda p, n: mix(ROUX, CREME_O, 0.4), nuance=0.1))
    m.add(lame(P, w, 0.55, (1, 0, 0.1), 7, CREME, ROUX))
    return m


def yeux():
    """Œil noir dans un anneau de chair crème barré de brun."""
    b = [(math.cos(math.tau * j / 10), math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0300, [(0.0410 * a, 0.0390 * c) for a, c in b], [(0.0285 * a, 0.0250 * c) for a, c in b], srgb("#1d1a1c"), srgb("#141214"), srgb("#a98c74"), prof=0.0060, pupille=30, cote=14)


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    p, n = crane().poser(OEIL)
    ou = tuple(p + n * 0.003)
    regard = a.pose("yeux", ou, yaw=14, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS_A), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS_A, [("Dos", dos(), DOS_A, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", ou, None, regard), ("Anchor_oreilles_L", CIL)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", CIL, [("Oreille", oreilles(), CIL, None)])
    if veut("avant"):
        h, b = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper")])
    if veut("arriere"):
        h, b = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
