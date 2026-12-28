"""Murène géante : modèle définitif, d'après l'artwork 14 (en bas à gauche). Repère commun : x gauche, y avant, z haut.

Modelée droite et gueule fermée ; c'est le jeu qui love, ondule et fait bâiller (ProceduralWalker.Ondule.cs). Longueur 2,4 m.
La queue porte plus de la moitié du corps : un seul maillage (Seg1) et une file de nœuds vides (Seg2 à Seg10), où le jeu passe les os,
donc ni soudure ni marche le long du corps. Un serpent se fait de la même façon, sans la voile dorsale.
Tronc, nuque et queue sont tendus d'anneau en anneau dans les mêmes courbes ; la robe est faite de mouchetures posées, taillées au bord de
chaque facette : les grands plans restent lisibles dessous.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit

A = "murene"

DOS = srgb("#695c4e")          # dessus gris violacé
FLANC = srgb("#70614c")
SOMBRE = srgb("#4d4236")
VENTRE = srgb("#64533a")
JOUE = srgb("#8d7049")
OR = srgb("#d3a44f")           # mouchetures
OCRE = srgb("#a87a44")
PALE = srgb("#cbab72")
VIOLET = srgb("#83766f")
VOILE = srgb("#5e5042")
LISERE = srgb("#b09c82")
NOIR = srgb("#14100e")
GUEULE = srgb("#281c1a")
GENCIVE = srgb("#5a4038")
DENT = srgb("#e6dcc8")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.317, 0.198), (0, 0.458, 0.198), (0, -0.270, 0.198), (0, 0, 0.198), (0, 0.020, 0.320)
EPAULE, COUDE = (0.094, 0.200, 0.152), (0.106, 0.184, 0.156)
HANCHE = (0.060, -0.200, 0.150)
MACHOIRE = (0, 0.462, 0.166)
OEIL = (0.0715, 0.590, 0.256)
OREILLE = (0.070, 0.458, 0.336)
NQ, PAS = 9, 0.150             # os de la queue et leur longueur
BOUT = QUEUE[1] - NQ * PAS


def _c(*pts):
    x, y = zip(*pts)
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


haut = _c((-1.620, 0.206), (-1.540, 0.232), (-1.400, 0.266), (-1.200, 0.295), (-0.900, 0.308), (-0.550, 0.314), (-0.270, 0.317), (-0.066, 0.322), (0.083, 0.328), (0.247, 0.350), (0.364, 0.368), (0.458, 0.362),
          (0.539, 0.337), (0.610, 0.303), (0.680, 0.272), (0.718, 0.254), (0.740, 0.234), (0.752, 0.204), (0.800, 0.198))
bas = _c((-1.620, 0.196), (-1.540, 0.168), (-1.400, 0.134), (-1.200, 0.103), (-0.900, 0.088), (-0.550, 0.082), (-0.270, 0.079), (-0.066, 0.078), (0.040, 0.068), (0.177, 0.040), (0.294, 0.018), (0.399, 0.014),
         (0.481, 0.036), (0.575, 0.072), (0.656, 0.102), (0.709, 0.120), (0.736, 0.137), (0.745, 0.152), (0.800, 0.155))
large = _c((-1.620, 0.004), (-1.540, 0.019), (-1.400, 0.041), (-1.200, 0.061), (-0.900, 0.077), (-0.550, 0.087), (-0.270, 0.092), (-0.066, 0.096), (0.060, 0.099), (0.200, 0.110), (0.317, 0.127), (0.411, 0.123),
           (0.493, 0.104), (0.575, 0.081), (0.645, 0.063), (0.697, 0.049), (0.729, 0.036), (0.748, 0.018), (0.800, 0.018))
milieu = _c((-1.620, 0.201), (-0.900, 0.198), (-0.270, 0.197), (0.060, 0.190), (0.270, 0.178), (0.411, 0.180), (0.551, 0.192), (0.750, 0.190), (0.800, 0.190))


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(19 * p[1] + 23 * p[2] + a) * math.cos(27 * p[2] - 17 * x + 2.1 * a) + math.sin(41 * p[1] - 33 * p[2] + 3.3 * a + 21 * x))


def _h(p):
    """Hauteur relative sur la section : -1 ventre, 0 flanc, 1 dos."""
    m = milieu(p[1])
    return (p[2] - m) / max(1e-3, (haut(p[1]) - m) if p[2] > m else (m - bas(p[1])))


def _avant_(y):
    """Ce qui est doré à la tête s'éteint vers la queue."""
    return pas(-0.75, 0.20, y)


def robe(p, n=None):
    h, y = _h(p), p[1]
    c = mix(FLANC, DOS, pas(0.45, 0.85, h))
    c = mix(c, VENTRE, pas(-0.35, -0.80, h))
    c = mix(c, JOUE, 0.50 * pas(0.20, 0.42, y) * pas(-0.8, -0.2, h) * pas(0.95, 0.55, h))
    c = mix(c, PALE, 0.42 * pas(0.215, 0.245, y) * pas(0.36, 0.28, y) * pas(-0.7, -0.2, h) * pas(0.8, 0.4, h))      # joue claire devant le pli des ouïes
    c = mix(c, PALE, 0.20 * _joue(p))
    c = mix(c, VIOLET, 0.42 * pas(0.27, 0.50, y) * pas(0.35, 0.70, h))
    c = mix(c, OCRE, max(0.0, 0.38 * _al(p, 11)) * (0.4 + 0.6 * _avant_(y)) * pas(-0.9, -0.3, h) * pas(0.95, 0.6, h))
    return mix(c, SOMBRE, 0.55 * (1 - _avant_(y)) + 0.14 * pas(0.30, 0.45, y) + 0.30 * _al(p, 3))


# ----------------------------------------------------------------------------- tronc, nuque et queue
def cuirasse_(m, part=0.62):
    """Congé réduit au minimum entre deux pièces de murène (alpha 0,8) : elles se prolongent déjà. Trait clair des `filets` sur une
    part des facettes seulement (alpha 0,7 : sans trait) ; partout, il ferait des coutures sur une peau aussi petite."""
    filets(m)
    for k, c in m.fc.items():
        if len(c) == 4:
            ce = sum((m.v[i] for i in m.f[k][0]), Vector()) / 3
            m.fc[k] = c[:3] + (0.8 if 0.5 + 0.5 * _alea((abs(ce.x), ce.y, ce.z), 31) < part else 0.7,)
    return m


COINS = [(0.10, 1.0), (0.52, 0.88), (0.88, 0.50), (1.0, 0.04), (0.92, -0.46), (0.58, -0.86), (0.16, -1.0)]      # demi-section, du dos au ventre


def anneau(y, k=1.0, g=0.0, desordre=1.0):
    h, b, w, m = haut(y), bas(y), large(y), milieu(y)
    L = []
    for cote in (1, -1):
        P = []
        for j, (u, v) in enumerate(COINS):
            t = desordre * g * _alea((y * 3.1, j * 0.37, cote * 0.21), 4)
            q = np.array((cote * u * w, y + t * (0.35 if 0 < j < 6 else 0.1), m + v * ((h - m) if v > 0 else (m - b)) + t * 0.16 * (0 < j < 6)))
            P.append(np.array((0, y, m)) + (q - (0, y, m)) * (k, 1, k))
        L += P if cote > 0 else P[::-1]
    return L


def tube(ys, ks=None, grain=3):
    """Peau tendue sur des anneaux ; chaque quadrilatère coupé d'un côté ou de l'autre, au hasard, comme taillé au couteau."""
    g = Maille()
    pas_ = min(abs(a - b) for a, b in zip(ys, ys[1:]))
    rows = [[g.vert(p, (1, 1, 1)) for p in anneau(y, ks[i] if ks else 1.0, pas_, 0.0 if i in (0, len(ys) - 1) else 1.0)] for i, y in enumerate(ys)]
    n = len(rows[0])
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        for j in range(n):
            k = (j + 1) % n
            if _alea((ys[i] * 2.3, j * 0.71, 0.4), 8) > 0:
                g.face((a[j], a[k], b[k]), ROBE); g.face((a[j], b[k], b[j]), ROBE)
            else:
                g.face((a[j], a[k], b[j]), ROBE); g.face((a[k], b[k], b[j]), ROBE)
    for r, inv in ((rows[0], True), (rows[-1], False)):
        c = g.vert(sum((g.v[i] for i in r), Vector()) / n, (1, 1, 1))
        for k in range(n):
            i, j = r[k], r[(k + 1) % n]
            g.face((j, i, c) if inv else (i, j, c), ROBE)
    if sum(g.v[a].dot(g.v[b].cross(g.v[c])) for (a, b, c), _ in g.f) < 0:
        g.f = [((a, c, b), m) for (a, b, c), m in g.f]
    return cuirasse_(peindre(g, robe, 0.09, grain))


def crete(y):
    """Hauteur de la voile dorsale au-dessus du dos."""
    f = _voile_h(y)
    return f * (1 + 0.10 * math.sin(11.0 * y + 0.7) + 0.05 * math.sin(23 * y))


_voile_h = _c((-1.62, 0.002), (-1.56, 0.022), (-1.45, 0.046), (-1.25, 0.062), (-0.90, 0.069), (-0.40, 0.074), (-0.05, 0.084), (0.10, 0.090), (0.18, 0.082), (0.25, 0.060), (0.317, 0.022), (0.362, 0.000), (0.5, 0.0))


def ruban(y0, y1, n, grain=5):
    """Voile dorsale d'un seul tenant : pied noyé dans le dos, deux rangs de facettes, bord clair."""
    ys = np.linspace(y0, y1, n + 1)
    rows = []
    for i, y in enumerate(ys):
        z, c = haut(y), crete(y)
        d = 0.35 * c * _alea((y * 5, 0.2, 0.3), grain) if 0 < i < n else 0.0
        e = 0.0065 if c > 0.03 else 0.0025 + 0.13 * c
        cote = [(e * 1.1, -0.014), (e * 0.85, c * 0.46 + d * 0.5), (e * 0.42, c * 0.93), (0.0007, c)]
        rows.append([(x, y - 0.10 * q, z + q) for x, q in cote] + [(-x, y - 0.10 * q, z + q) for x, q in cote[::-1]])
    m = cage(rows, ROBE)
    for k, (idx, _) in enumerate(m.f):
        ce = sum((m.v[i] for i in idx), Vector()) / 3
        q = (ce.z - haut(ce.y)) / max(crete(ce.y), 1e-3)
        c = mix(VOILE, OCRE, 0.14 * _avant_(ce.y) + 0.10 * _alea((ce.y, ce.z, 0.1), grain))
        m.fc[k] = LISERE if q > 0.90 else mix(c, SOMBRE, 0.55 * pas(0.35, 0.0, q) + 0.25 * max(0, _al(ce, 7)))

    def tache_(p, n, rng):
        q = (p[2] - haut(p[1])) / max(crete(p[1]), 1e-3)
        if not 0.12 < q < 0.80 or abs(n[0]) < 0.5 or rng.random() > 0.25 + 0.75 * _avant_(p[1]):
            return None
        return mix(VOILE, OR if rng.random() < 0.5 else OCRE, rng.uniform(0.2, 0.75) * (0.4 + 0.6 * _avant_(p[1]))), rng.uniform(0.014, 0.036), rng.uniform(0.006, 0.012), rng.normal(1.3, 0.3)
    return m.add(mouchetures(m, int(260 * (y1 - y0)), tache_, grain + 20, voile_=True))


def _rogne(poly, tri):
    """Polygone convexe rogné par un triangle, dans le plan (u, v)."""
    a = sum((tri[i][0] * tri[(i + 1) % 3][1] - tri[(i + 1) % 3][0] * tri[i][1]) for i in range(3))
    t = tri if a > 0 else tri[::-1]
    for i in range(3):
        p, q = t[i], t[(i + 1) % 3]
        d = lambda r: (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
        out = []
        for r, s in zip(poly, poly[1:] + poly[:1]):
            x, y = d(r), d(s)
            if x >= 0:
                out.append(r)
            if (x > 0 > y) or (x < 0 < y):
                out.append(r + (s - r) * (x / (x - y)))
        poly = out
        if len(poly) < 3:
            return []
    return poly


def mouchetures(m, nombre, regle, graine=1, haut_=0.0012, garde=None, voile_=False, fines=False):
    """Taches allongées posées sur les facettes d'une peau, rognées au bord de chacune : le plan reste net dessous.

    regle(p, n, rng) -> (couleur, longueur, largeur, penchant en radians) ou None. Alpha 0,95 : chaque coin suit la peau.
    fines : coups de pinceau, en fuseau à quatre coins, au lieu de gouttes.
    voile_ : taches de la dorsale, qui ne touche pas la peau ; elles suivent les os comme elle."""
    rng = np.random.default_rng(graine)
    T = [(k, [np.array(m.v[i]) for i in idx]) for k, (idx, mat) in enumerate(m.f) if mat == ROBE and len(idx) == 3]
    T = [(k, t) for k, t in T if garde is None or garde(sum(t) / 3)]
    aire = np.array([np.linalg.norm(np.cross(t[1] - t[0], t[2] - t[0])) for _, t in T])
    g, posees = Geo(), 0
    for i in rng.choice(len(T), size=nombre * 4, p=aire / aire.sum()):
        if posees >= nombre:
            break
        k, t = T[i]
        a, b = rng.random(2)
        a, b = (1 - a, 1 - b) if a + b > 1 else (a, b)
        p = t[0] + (t[1] - t[0]) * a + (t[2] - t[0]) * b
        n = _unit(np.cross(t[1] - t[0], t[2] - t[0]))
        r = regle(p, n, rng)
        if r is None:
            continue
        col, L, W, pen = r
        u = _unit(np.array((0, 1.0, 0)) - n * n[1])
        v = np.cross(n, u)
        if v[2] < 0 or (abs(v[2]) < 0.2 and v[0] < 0):
            v = -v
        d, e = u * math.cos(pen) + v * math.sin(pen), -u * math.sin(pen) + v * math.cos(pen)
        # goutte irrégulière à cinq ou six coins
        S = []
        nb = 4 if fines else int(rng.integers(4, 6))
        for q in range(nb):
            an = 2 * math.pi * (q + rng.uniform(-0.28, 0.28) * (0.5 if fines and q % 2 == 0 else 1)) / nb
            S.append(np.array((0.5 * L * math.cos(an) * rng.uniform(0.75, 1.15), 0.5 * W * math.sin(an) * rng.uniform(0.75, 1.15))))
        tri = [np.array((np.dot(x - p, d), np.dot(x - p, e))) for x in t]
        S = _rogne(S, tri)
        if len(S) < 3:
            continue
        aire_ = 0.5 * abs(sum(x[0] * y[1] - y[0] * x[1] for x, y in zip(S, S[1:] + S[:1])))
        if aire_ < 0.18 * L * W:
            continue
        h = haut_ * rng.uniform(0.8, 1.25)
        ids = [g.vert(tuple(p + d * q[0] + e * q[1] + n * h), col) for q in S]
        for q in range(1, len(ids) - 1):
            f = (ids[0], ids[q], ids[q + 1])
            x, y, z = (np.array(g.v[w]) for w in f)
            if np.dot(np.cross(y - x, z - x), n) < 0:
                f = (f[0], f[2], f[1])
            g.fc[len(g.f)] = tuple(col[:3]) + (0.1,) if voile_ else [tuple(col[:3]) + (0.95,)] * 3
            g.face(f, ROBE if voile_ else POIL)
        posees += 1
    return g


def _tache(p, n, rng):
    """Mouchetures de l'artwork : or et ocre sur les flancs, brun sombre entre elles, traits gris violacé sur le dessus."""
    h, y = _h(p), p[1]
    if y > 0.30 and rng.random() < pas(0.30, 0.44, y):      # la nuque passe peu à peu aux traits fins de la tête
        return _tache_t(p, n, rng)
    av = _avant_(y)
    amas = 0.5 + 0.5 * _al(p * np.array((1, 0.8, 0.8)), 11)
    pen = rng.normal(0.95, 0.35)
    if rng.random() < 0.16:
        return mix(robe(p), srgb("#2d261f"), 0.42), rng.uniform(0.024, 0.052), rng.uniform(0.007, 0.014), pen
    if h > 0.72:
        if rng.random() > 0.75:
            return None
        return mix(robe(p), mix(VIOLET, PALE, 0.4 * av), rng.uniform(0.30, 0.65)), rng.uniform(0.018, 0.04), rng.uniform(0.005, 0.010), rng.normal(0.3, 0.4)
    dense = (0.22 + 1.55 * amas) * (0.55 + 0.45 * av) * (0.35 + 0.65 * pas(-0.95, -0.45, h))
    if rng.random() > dense:
        return None
    vif = rng.uniform(0.55, 1.0) * (0.45 + 0.55 * av) * (0.6 + 0.4 * pas(-0.9, -0.4, h))
    return mix(robe(p), OR if rng.random() < 0.6 else OCRE, vif), rng.uniform(0.020, 0.058), rng.uniform(0.0055, 0.0135), pen


def _anneaux(y0, y1, p):
    n = max(2, int(round((y1 - y0) / p)))
    return list(np.linspace(y0, y1, n + 1))


def sur(y, t, h=0.0):
    """Point de la peau du tronc à l'abscisse y ; t : de 0 (dos) à 1 (ventre), côté gauche ; h : écart vers le dehors."""
    P = [np.array(p) for p in anneau(y, desordre=0.0)[:len(COINS)]]
    x = t * (len(P) - 1)
    i = min(int(x), len(P) - 2)
    p = P[i] + (P[i + 1] - P[i]) * (x - i)
    return p + _unit(p - (0, y, milieu(y))) * h


def ouie():
    """Pli arqué des ouïes, derrière la joue."""
    g = Geo()
    arc = [(0.268, 0.17), (0.250, 0.27), (0.236, 0.38), (0.229, 0.50), (0.230, 0.61), (0.241, 0.72)]
    P = [(y + (y1 - y) * k, t + (t1 - t) * k) for (y, t), (y1, t1) in zip(arc, arc[1:]) for k in (0.0, 0.5)] + [arc[-1]]
    n = len(P)
    g.add(lisere([sur(y, t, 0.0006) for y, t in P], [0.0004 + 0.0015 * math.sin(math.pi * (i + 0.3) / n) for i in range(n)], mix(SOMBRE, NOIR, 0.35), n=4))
    g.add(lisere([sur(y + 0.0050, t, 0.0006) for y, t in P], [0.0002 + 0.0014 * math.sin(math.pi * (i + 0.3) / n) for i in range(n)], mix(JOUE, PALE, 0.35), n=4))
    return g.both()


def corps():
    ys = [-0.330] + _anneaux(-0.275, 0.322, 0.060) + [0.375]
    m = tube(ys, [0.90] + [1.0] * (len(ys) - 2) + [0.90])
    dedans = lambda p: -0.272 < p[1] < 0.319
    m.add(ouie())
    return m.add(mouchetures(m, 1150, _tache, 3, garde=dedans), pose(ruban(-0.270, 0.317, 12)))


def cou():
    ys = [0.262, 0.312, 0.385, 0.463, 0.510]
    m = tube(ys, [0.90, 1.0, 1.0, 1.0, 0.90], 4)
    dedans = lambda p: 0.315 < p[1] < 0.460
    m.add(mouchetures(m, 330, _tache, 4, garde=dedans), pose(ruban(0.317, 0.362, 2)))
    return m


def queue():
    ys = [BOUT] + [BOUT + 0.030, BOUT + 0.085] + _anneaux(BOUT + 0.150, -0.265, 0.062) + [-0.215]
    m = tube(ys, [1.0] * (len(ys) - 1) + [0.90], 6)
    dedans = lambda p: p[1] < -0.268
    return m.add(mouchetures(m, 1000, _tache, 5, garde=dedans), pose(ruban(BOUT, -0.270, 25)))


# ----------------------------------------------------------------------------- tête
_sup = _c((0.224, -0.02), (0.413, 0.04), (0.450, 0.150), (0.472, 0.172), (0.528, 0.180), (0.610, 0.181), (0.692, 0.180), (0.732, 0.183), (0.800, 0.185))     # lèvre du haut
_inf = _c((0.341, 0.185), (0.450, 0.176), (0.493, 0.176), (0.575, 0.1765), (0.692, 0.1755), (0.732, 0.178), (0.800, 0.178))                                # lèvre du bas


def crane():
    # La nuque et la gorge se resserrent derrière la tête : noyées dans la murène, elles s'emmanchent sur un cou étranger.
    v = fuseau(col_de_nuque(haut, (0.458, 0), (0.376, 0.326), (0.294, 0.295)), col_de_nuque(bas, (0.458, 0), (0.376, 0.060), (0.294, 0.095)),
               col_de_nuque(large, (0.458, 0), (0.376, 0.100), (0.294, 0.078)), milieu, 0.317, 0.751, _c((0.3, 1.0), (0.735, 1.0), (0.751, 0.75), (0.900, 0.7)), carre=2.2)
    sup = np.vectorize(_sup)
    # arcade au-dessus de l'œil, puis creux de la tempe
    v.tranche(lambda p: p[..., 2] - sup(np.clip(p[..., 1], 0.36, 0.76)), k=0.004)
    v.cut_ell((0.0, 0.585, 0.178), (0.050, 0.140, 0.036), k=0.008)
    return v


def _bouche(p, n):
    return p.y > 0.452 and n.z < -0.35 and p.z < _sup(p.y) + 0.035 and abs(p.x) < 0.84 * large(p.y)


def _zone_t(p, n):
    if _bouche(p, n):
        return "gueule"
    h = _h(p)
    return "dessus" if h > 0.55 else "joue" if p.y < 0.575 else "museau"


def tete():
    v = crane()
    m = taille(v, 74, 0.0062, lambda p, n: GUEULE if _bouche(p, n) else robe(p, n), _zone_t, nuance=0.12, compact=0.06, doux=0.3, tol=0.10)
    cuirasse_(m, 0.45)
    ok = lambda p: p[1] > 0.365 and (p[2] > _sup(p[1]) + 0.008) and math.dist(p[1:], OEIL[1:]) > 0.030 and math.dist(p[1:], (0.722, 0.222)) > 0.016
    m.add(mouchetures(m, 640, _tache_t, 7, garde=ok, fines=True))
    g = Geo()
    # crocs : effilés, espacés, inclinés vers la gorge
    d, P = arcade(v, 0.746, _sup, 0.004, 24, y0=0.48, xs1=0.12, nez=((0, 1), (0.05, 0.05), (0.02, 0.036), (0.006, 0.020), (0, 0.0)))
    for i, L in ((5, 0.011), (8, 0.014), (11, 0.017), (14, 0.022), (17, 0.026), (20, 0.031), (23, 0.026)):
        p = d[i][0]
        g.add(croc(p * (0.86, 1, 1) + (0, -0.003, 0.005), L, -1))
    g.add(lisere([tuple(q * (0.985, 1, 1)) for q in P[::6]] + [tuple(P[-1])], 0.0050, mix(GENCIVE, VIOLET, 0.40), n=4))
    # narine tubulaire au bout du museau, l'autre devant l'œil
    for c, r in (((0.0300, 0.722, 0.222), 0.0070), ((0.040, 0.622, 0.277), 0.0040)):
        p, n = v.poser(c)
        p, n = np.asarray(p), np.asarray(n)
        t = _unit(np.cross(n, (0, 0, 1.0)))
        u = np.cross(n, t)
        R = lambda k, h: [tuple(p + n * h + (t * math.cos(a) + u * math.sin(a)) * r * k) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
        g.add(teinter(cage([R(1.55, -0.003), R(1.35, 0.0035), R(0.95, 0.0045)], DUR), mix(JOUE, VIOLET, 0.5)))
        g.add(teinter(cage([R(0.95, 0.0030), R(0.90, 0.0049)], DUR), NOIR))
    # pli qui prolonge la commissure, et rides de la joue
    pli = [v.poser((0.12, y, z)) for y, z in ((0.462, 0.171), (0.440, 0.168), (0.415, 0.171), (0.390, 0.178), (0.365, 0.187), (0.335, 0.192))]
    g.add(lisere([np.asarray(p) + np.asarray(n) * 0.0012 for p, n in pli], [0.0012, 0.0021, 0.0023, 0.0021, 0.0016, 0.0006], mix(SOMBRE, NOIR, 0.45), n=4))
    m.add(g.both())
    m.add(teinter(masse((0, 0.462, 0.160), (0.088, 0.066, 0.070)), GUEULE))
    return m


def _joue(p):
    """Tache claire de l'artwork, derrière la joue : au fond de la tête et sur la nuque, qu'elles se suivent ou non."""
    h, y = _h(p), p[1]
    return pas(0.33, 0.39, y) * pas(0.54, 0.47, y) * pas(-0.75, -0.25, h) * pas(0.62, 0.25, h)


def _tache_t(p, n, rng):
    """Tête : coups de pinceau fins et fondus, en amas, penchés vers l'arrière ; quelques traits vifs seulement. Une tête gonflée les agrandit
    d'autant : plus gros ou plus francs, ils deviendraient des éclats."""
    h, y = _h(p), p[1]
    L, W = rng.uniform(0.016, 0.040), rng.uniform(0.0038, 0.0080)
    amas = 0.5 + 0.5 * _al(p * np.array((1, 1.3, 1.3)), 5)
    j = _joue(p)
    if h > 0.55:
        if rng.random() > 0.35 + 0.5 * amas:
            return None
        return mix(robe(p), OCRE if rng.random() < 0.55 else SOMBRE, rng.uniform(0.25, 0.50)), L, W * 0.8, rng.normal(0.35, 0.3)
    if rng.random() < 0.26 * (1 - j):
        return mix(robe(p), srgb("#33281f"), rng.uniform(0.35, 0.60)), L, W, rng.normal(0.85, 0.3)
    if rng.random() > 0.10 + 1.1 * max(amas ** 1.5, j):
        return None
    vif = rng.uniform(0.60, 0.80) if rng.random() < 0.25 else rng.uniform(0.32, 0.60)
    return mix(robe(p), PALE if rng.random() < 0.25 + 0.6 * j else OCRE if rng.random() < 0.6 else OR, min(0.8, vif + 0.12 * j)), L * (1 + 0.3 * j), W * (1 + 0.4 * j), rng.normal(0.85, 0.3)


def croc(p, L, sens):
    p = np.asarray(p, float)
    r = 0.16 * L + 0.0010
    q = [p - (0, 0, sens * 0.003), p + (0, 0.02 * L, sens * L * 0.40), p + (-0.06 * L, -0.10 * L, sens * L * 0.78), p + (-0.10 * L, -0.26 * L, sens * L)]
    return boudin([tuple(q[0]) + (r,), tuple(q[1]) + (r * 0.74,), tuple(q[2]) + (r * 0.36,), tuple(q[3]) + (0.0,)], lambda t, j, c: mix(mix(DENT, GENCIVE, 0.35), DENT, min(1, 2.5 * t)), n=5, nuance=0.05)


def bouche():
    w = _c((0.294, 0.084), (0.411, 0.111), (0.493, 0.099), (0.575, 0.0745), (0.645, 0.0575), (0.692, 0.050), (0.717, 0.043), (0.737, 0.028), (0.800, 0.020))
    b = _c((0.294, 0.080), (0.411, 0.028), (0.493, 0.040), (0.575, 0.068), (0.656, 0.090), (0.688, 0.096), (0.714, 0.106), (0.731, 0.121), (0.739, 0.141), (0.800, 0.15))
    v = fuseau(lambda y: 0.215, b, w, lambda y: 0.170, 0.375, 0.742, _c((0.29, 0.86), (0.37, 0.88), (0.458, 0.965), (0.516, 1.0), (0.80, 1.0)), carre=2.1)
    inf = np.vectorize(_inf)
    v.tranche(lambda p: inf(np.clip(p[..., 1], 0.40, 0.76)) - p[..., 2], k=0.004)
    v.cut_ell((0, 0.585, 0.180), (0.052, 0.138, 0.036), k=0.008)
    dedans = lambda p, n: n.z > 0.40 and p.z > 0.130 and p.y < 0.722 and abs(p.x) < 0.84 * w(p.y)
    m = taille(v, 62, 0.0062, lambda p, n: GUEULE if dedans(p, n) else robe((p.x, p.y, min(p.z, 0.168)), n), lambda p, n: "gueule" if dedans(p, n) else "peau", nuance=0.10, compact=0.08, doux=0.3)
    cuirasse_(m, 0.45)
    ok = lambda p: p[1] > 0.455 and p[2] < 0.163
    m.add(mouchetures(m, 230, _tache_t, 9, garde=ok, fines=True))
    g = Geo()
    d, P = arcade(v, 0.739, _inf, -0.004, 24, y0=0.48, xs1=0.12, nez=((0, 1), (0.05, 0.048), (0.02, 0.034), (0.006, 0.018), (0, 0.0)))
    for i, L in ((7, 0.012), (10, 0.016), (13, 0.022), (16, 0.019), (19, 0.031), (22, 0.026)):
        p = d[i][0]
        g.add(croc(p * (0.84, 1, 1) + (0, -0.004, -0.004), L, 1))
    g.add(lisere([tuple(q * (0.985, 1, 1)) for q in P[::6]] + [tuple(P[-1])], 0.0060, mix(GENCIVE, VIOLET, 0.40), n=4))
    m.add(g.both())
    return m


def yeux():
    rond = lambda r: [(r * math.cos(math.tau * j / 10), r * math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0250, rond(0.0272), rond(0.0230), srgb("#dda53c"), srgb("#b0701e"), srgb("#4e4034"), prof=0.0030, pupille=19, cote=16)


# ----------------------------------------------------------------------------- pectorale
def _peau_n(p, n, u, v):
    return LISERE if u < 0.05 and v > 0.25 else mix(srgb("#645a4e"), srgb("#4c443b"), 0.5 + 0.5 * _al(p, 2))


PECTO = [((0.092, 0.222, 0.186), (0.090, 0.196, 0.118), 0.016), ((0.116, 0.196, 0.200), (0.113, 0.156, 0.126), 0.011), ((0.138, 0.146, 0.216), (0.135, 0.102, 0.156), 0.007),
         ((0.152, 0.092, 0.226), (0.148, 0.062, 0.188), 0.004), ((0.158, 0.048, 0.229), (0.157, 0.042, 0.220), 0.002)]


def avant():
    """Un moignon de chair, soudé au flanc ; la lame, en matière Dur, garde ses bords nets."""
    e, c = np.array(EPAULE), np.array(COUDE)
    u = _unit(c - e)
    h = _unit(np.array((0.05, 0.25, 1.0)))
    n = _unit(np.cross(u, h))
    k = lambda p, a, b: [p + s_ * h * a + t * n * b for s_, t in ((1, 0), (0, 1), (-1, 0), (0, -1))]
    m = cage([k(e - u * 0.030, 0.030, 0.012), k(e + u * 0.006, 0.026, 0.008), k(c, 0.018, 0.003)])
    return cuirasse_(peindre(m, robe, 0.1)), voile(PECTO, 7, _peau_n, n=2, graine=4, mat=DUR)


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=30, roll=12)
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
        h, b = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper")])
    if veut("queue"):
        a.piece("queue", QUEUE, [("Seg1", queue(), QUEUE, None)], [("Seg%d" % (i + 1), (0, QUEUE[1] - i * PAS, QUEUE[2]), "Seg%d" % i) for i in range(1, NQ + 1)])
    return a


def pieces():
    return animal().pieces
