"""Narval : modèle définitif, d'après l'artwork 14 (en haut au milieu). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (-50°), puis redressées des 20° dont l'artwork cabre la bête : dent (de y 1,08 à 2,18 ; z 0,68), crâne 0,86,
échine 0,99, ventre 0,30, caudale (±0,40 ; -1,42). Longueur 2,4 m sans la dent. Un seul volume lisse, sans dorsale, au dos sombre moucheté de clair et
aux flancs pâles éclaboussés de gris. La dent torsadée est une corne libre : elle se monte sur n'importe quel front.
"""
import math
import random

import numpy as np

from atelier import *

A = "narval"

DOS = srgb("#403f4a")
DOS_O = srgb("#33323b")
GRIS = srgb("#68646a")
TACHE = srgb("#4c494f")
FLANC = srgb("#aaa196")
FLANC_O = srgb("#8b8379")
VENTRE = srgb("#938a7d")
CLAIR = srgb("#b9aea2")
CUIR = srgb("#29272b")
NOIR = srgb("#131113")
GUEULE = srgb("#231516")
GENCIVE = srgb("#5f403d")
IVOIRE = srgb("#c4aa84")
IVOIRE_C = srgb("#e0d5bd")
SILLON = srgb("#553a24")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.470, 0.640), (0, 0.720, 0.635), (0, -0.600, 0.640), (0, 0, 0.64), (0, -0.050, 0.985)
EPAULE, COUDE = (0.262, 0.420, 0.440), (0.335, 0.225, 0.300)
HANCHE = (0.120, -0.500, 0.500)
MACHOIRE = (0, 0.905, 0.565)
Q2, Q3 = (0, -0.830, 0.605), (0, -1.040, 0.555)
OEIL = (0.190, 0.868, 0.652)
SIEGE = (0.0, 1.085, 0.682)


def _c(*pts):
    x, y = zip(*sorted(pts))
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


haut = _c((-1.32, 0.545), (-1.224, 0.592), (-1.12, 0.650), (-1.01, 0.722), (-0.766, 0.850), (-0.445, 0.945), (-0.087, 0.989), (0.248, 0.982), (0.50, 0.952), (0.678, 0.922), (0.80, 0.898), (0.922, 0.858), (1.02, 0.800),
          (1.075, 0.745), (1.115, 0.690))
bas = _c((-1.32, 0.425), (-1.224, 0.440), (-1.107, 0.452), (-0.916, 0.448), (-0.685, 0.418), (-0.38, 0.356), (0.022, 0.308), (0.25, 0.298), (0.445, 0.308), (0.694, 0.362), (0.85, 0.425), (0.95, 0.482), (1.03, 0.548), (1.115, 0.620))
large = _c((-1.32, 0.042), (-1.15, 0.060), (-0.95, 0.105), (-0.65, 0.190), (-0.30, 0.275), (0.10, 0.312), (0.50, 0.290), (0.72, 0.252), (0.88, 0.205), (0.98, 0.160), (1.06, 0.108), (1.115, 0.060))
milieu = _c((-1.32, 0.485), (-1.10, 0.545), (-0.766, 0.625), (-0.40, 0.640), (0.10, 0.640), (0.60, 0.635), (0.90, 0.650), (1.115, 0.660))


def cambre(q):
    """L'échine de l'artwork est un arc : la queue plonge, la tête se lève. Tout est modelé droit, puis cambré à la fin, attaches comprises ;
    le crâne monte d'un bloc, pour que la dent garde son siège. Pas davantage : échouée, la caudale s'enfoncerait dans la grève."""
    y = q[1]
    dz = 0.080 * pas(-0.10, 0.60, y) - 0.170 * max(0.0, (-0.10 - y) / 1.30) ** 1.6
    return (q[0], y, q[2] + dz)


def _arc(m):
    m.v = [Vector(cambre(p)) for p in m.v]
    return m


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(15 * p[1] + 11 * p[2] + a) * math.cos(14 * p[2] - 12 * x + 2.1 * a) + math.sin(29 * p[1] - 25 * p[2] + 3.3 * a + 17 * x))


def _part(p):
    """0 au ventre, 1 sur l'échine."""
    b, h = bas(p[1]), haut(p[1])
    return min(1.0, max(0.0, (p[2] - b) / max(0.05, h - b)))


def _bord(y):
    """Où finit le manteau sombre : il descend sur la face, remonte vers la queue."""
    return 0.70 - 0.24 * pas(0.62, 0.92, y) + 0.045 * math.sin(11 * y) + 0.035 * math.sin(26 * y + 1) + 0.035 * math.sin(47 * y + 2) - 0.45 * pas(0.90, 0.98, y) + 0.10 * pas(-0.55, -1.10, y)


def zone(p, n=None):
    u = _part(p)
    return "dos" if u > _bord(p[1]) else "ventre" if u < 0.20 else "flanc"


def robe(p, n=None):
    z = zone(p)
    if z == "dos":
        c = mix(DOS, DOS_O, 0.4 + 0.5 * _al(p, 3))
        return mix(c, GRIS, 0.55 * pas(0.25, 0.75, _al(p, 8)) + 0.35 * pas(0.98, 0.72, _part(p)))
    if z == "ventre":
        return mix(VENTRE, FLANC_O, 0.5 + 0.5 * _al(p, 6))
    c = mix(FLANC, FLANC_O, 0.35 + 0.45 * _al(p, 6))
    return mix(c, GRIS, 0.40 * pas(-0.70, -1.15, p[1]) + 0.35 * pas(0.35, 0.8, _al(p, 11)))


def tronc(y0, y1, ech=None, k_bout=0.03):
    return fuseau(haut, bas, large, milieu, y0, y1, ech, k_bout=k_bout, carre=2.05)


# ----------------------------------------------------------------------------- taches semées, chaque flanc a les siennes
def _semis(n, cadre, graine, dense, taille_, long=1.25, ecart=1.0):
    r = random.Random(graine)
    y0, y1, z0, z1 = cadre
    C, out = [], []
    for _ in range(9000):
        if len(out) == n:
            break
        y, z = r.uniform(y0, y1), r.uniform(z0, z1)
        t = r.uniform(*taille_) if r.random() < 0.6 else taille_[0]
        if r.random() > dense(y, z) or any(math.hypot((y - a) / long, z - b) < ecart * (t + s) for a, b, s in C):
            continue
        C.append((y, z, t))
        k = r.choice((6, 7, 9)) if t > 0.016 else 5
        a0 = r.uniform(0, 6)
        # allongées vers le haut et l'arrière, comme des coulures
        pts = []
        for j in range(k):
            a, q = a0 + math.tau * (j + r.uniform(-0.25, 0.25)) / k, r.uniform(0.45, 1.35)
            dy, dz = long * t * q * math.cos(a), t * q * math.sin(a)
            pts.append((y + dy * 0.94 - dz * 0.34, z + dy * 0.34 + dz * 0.94))
        out.append(pts)
    return out


def _taches(vol, listes, col, haut_=0.0040):
    """Éclaboussures : un simple éventail de facettes à fleur de peau, sept fois moins cher qu'une « tache » ; il en faut des centaines."""
    g = Geo()
    for cote, l in zip((1, -1), listes):
        for i, q in enumerate(l):
            c = np.mean(q, axis=0)

            def pt(y, z, h):
                p, n = vol.poser((0.6, y, z))
                for _ in range(3):
                    p, n = vol.poser((p[0], y, z))
                p = np.array((p[0], y, z)) + np.asarray(n) * h
                return (p[0] * cote, p[1], p[2])
            o = g.vert(pt(*c, haut_ * 1.35), (1, 1, 1))
            r = [g.vert(pt(*p, haut_ * 0.75), (1, 1, 1)) for p in q]
            co = col(Vector((abs(g.v[o].x), g.v[o].y, g.v[o].z + 0.31 * i)))
            for k in range(len(r)):
                a, b = r[k], r[(k + 1) % len(r)]
                sens = (g.v[a] - g.v[o]).cross(g.v[b] - g.v[o]).x * cote > 0
                g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.10 * math.sin(5.1 * k + i))) for x in co[:3])
                g.face((o, a, b) if sens else (o, b, a), ROBE)
    return pose(g)


def bordure(m):
    """Le bas du manteau sombre est une arête : la peau est découpée le long de sa limite."""
    f = lambda p: _part(p) - _bord(p[1])
    if min(map(f, m.v)) < 0 < max(map(f, m.v)):
        m = coupe(m, f, colle=0.28)
    for k, (i, _) in enumerate(m.f):
        ce = sum((m.v[a] for a in i), Vector()) / 3
        q = Vector((abs(ce.x), ce.y, ce.z))
        n = (m.v[i[1]] - m.v[i[0]]).cross(m.v[i[2]] - m.v[i[0]])
        m.fc[k] = tuple(min(1.0, x * (1 + 0.12 * math.sin(43 * q.y + 31 * q.z))) for x in robe(q, n)[:3])
    return filets(m)


_sombre = lambda p: mix(mix(TACHE, DOS, 0.35), GRIS, 0.35 + 0.5 * _al(p, 2))
_clair = lambda p: mix(CLAIR, GRIS, 0.50 + 0.40 * _al(p, 5))


def _eclabousse(v, y0, y1, n, graine, clairs, t=(0.010, 0.040)):
    """Le manteau s'effiloche : gris serré près de lui, rare vers le ventre ; et des mouchetures claires dans le sombre."""
    z0, z1 = min(bas(y0), bas(y1)), max(haut(y0), haut(y1))

    def gris(y, z):
        d = _bord(y) - _part((0, y, z))
        return 0 if d < 0.0 or d > 0.55 else math.exp(-d * 6.5)

    def jour(y, z):
        d = _part((0, y, z)) - _bord(y)
        return 1 if 0.0 < d and _part((0, y, z)) < 0.90 else 0
    m = _taches(v, [_semis(n, (y0, y1, z0, z1), graine + k, gris, t, ecart=0.82) for k in (0, 50)], _sombre)
    m.add(_taches(v, [_semis(clairs, (y0, y1, z0, z1), graine + k, jour, (0.006, 0.017), long=2.2, ecart=1.5) for k in (7, 61)], _clair, haut_=0.0030))
    return m


def corps():
    v = tronc(-0.690, 0.590, _c((-0.80, 0.90), (-0.69, 0.91), (-0.60, 1.0), (0.47, 1.0), (0.59, 0.92), (0.7, 0.9)))
    m = bordure(taille(v, 88, 0.0130, robe, zone, nuance=0.13, compact=0.10, doux=0.4, tol=0.10))
    m.add(_eclabousse(v, -0.58, 0.45, 78, 4, 34))
    return m


def cou():
    v = tronc(0.360, 0.820, _c((0.2, 0.90), (0.36, 0.91), (0.47, 1.0), (0.72, 1.0), (0.82, 0.92), (0.9, 0.9)))
    m = bordure(taille(v, 40, 0.0120, robe, zone, nuance=0.13, compact=0.10, doux=0.4, tol=0.10))
    m.add(_eclabousse(v, 0.48, 0.71, 17, 21, 9))
    return m


# ----------------------------------------------------------------------------- tête
_levre = _c((0.80, 0.553), (0.905, 0.560), (0.945, 0.575), (0.985, 0.586), (1.04, 0.590), (1.12, 0.594))


def crane():
    v = tronc(0.600, 1.118, _c((0.5, 0.88), (0.60, 0.90), (0.72, 1.0), (1.2, 1.0)), k_bout=0.055)
    v.ell((0, 0.985, 0.735), (0.120, 0.118, 0.105), k=0.050)                                       # melon : le front bombe au-dessus de la gueule
    v.ell((0, 1.050, 0.618), (0.074, 0.056, 0.030), k=0.030)                                        # lèvre du haut
    v.ell((0, 1.090, 0.680), (0.050, 0.026, 0.050), k=0.022)                                        # bourrelet d'où sort la dent
    v.chain([((0.176, 0.835, 0.690), 0.018), ((0.178, 0.880, 0.690), 0.018), ((0.160, 0.915, 0.672), 0.012)], k=0.020)      # paupière lourde
    lev = np.vectorize(_levre)
    v.tranche(lambda p: np.where(p[..., 1] > 0.895, p[..., 2] - lev(np.clip(p[..., 1], 0.80, 1.12)), 1.0), k=0.004)
    v.cut_ell((0, 1.000, 0.583), (0.070, 0.070, 0.016), k=0.008)
    return v


def _zone_t(p, n):
    if 0.90 < p.y < 1.05 and n.z < -0.5 and p.z < _levre(p.y) + 0.018 and abs(p.x) < 0.070:
        return "gueule"
    if math.hypot(p.y - OEIL[1], p.z - OEIL[2]) < 0.036 and p.x > 0.10:
        return "cerne"
    if p.y > 1.055 and math.hypot(p.z - 0.684, p.x) < 0.050:
        return "gencive"
    if p.y > 0.90 and p.z < _levre(p.y) + 0.035:
        return "levre"
    return zone(p)


def _peau_t(p, n):
    z = _zone_t(p, n)
    if z == "gueule":
        return GUEULE
    if z == "cerne":
        return mix(DOS_O, GRIS, 0.35 + 0.3 * _al(p, 4))
    if z == "gencive":
        return mix(CUIR, DOS_O, 0.5 + 0.4 * _al(p, 4))
    if z == "levre":
        return mix(DOS, GRIS, 0.55 + 0.4 * _al(p, 4))
    return robe(p, n)


def tete():
    v = crane()
    m = filets(taille(v, 92, 0.0080, _peau_t, _zone_t, nuance=0.12, compact=0.12, doux=0.4, tol=0.08))
    loin_ = lambda f: lambda y, z: 0 if math.hypot(y - OEIL[1], z - OEIL[2]) < 0.075 or z < _levre(y) + 0.045 and y > 0.86 or y > 1.00 else f(y, z)
    d = lambda y, z: _bord(y) - _part((0, y, z))
    cadre = (0.74, 1.00, 0.40, 0.86)
    m.add(_taches(v, [_semis(16, cadre, g, loin_(lambda y, z: 0.9 if -0.02 < d(y, z) < 0.40 else 0), (0.007, 0.024)) for g in (5, 14)], _sombre, haut_=0.0032))
    m.add(_taches(v, [_semis(15, cadre, g, loin_(lambda y, z: 1 if d(y, z) < 0 and _part((0, y, z)) < 0.90 else 0), (0.005, 0.014), long=1.9, ecart=1.5) for g in (3, 9)], _clair, haut_=0.0026))
    g = Geo()
    # évent, tout en haut
    p, n = v.poser((0, 0.745, 0.93))
    g.add(lisere([tuple(p + np.array((-0.024, 0.004, -0.006))), tuple(p + np.array((0, -0.006, -0.0035))), tuple(p + np.array((0.024, 0.004, -0.006)))], [0.003, 0.0085, 0.003], NOIR, n=5))
    m.add(g)
    # pli de la commissure
    g = Geo()
    q = [v.poser(a) for a in ((0.160, 0.918, 0.566), (0.178, 0.886, 0.560), (0.190, 0.848, 0.576))]
    g.add(lisere([tuple(p + n * 0.0005) for p, n in q], [0.0032, 0.0036, 0.0010], CUIR, n=4))
    m.add(g.both())
    m.add(teinter(masse((0, 0.930, 0.585), (0.080, 0.045, 0.026)), GUEULE))
    return m


def bouche():
    w = _c((0.70, 0.178), (0.86, 0.186), (0.95, 0.156), (1.02, 0.112), (1.06, 0.074), (1.085, 0.040), (1.2, 0.03))
    b = _c((0.70, 0.445), (0.80, 0.440), (0.88, 0.462), (0.95, 0.492), (1.02, 0.532), (1.07, 0.560), (1.2, 0.57))
    v = fuseau(lambda y: 0.640, b, w, lambda y: _levre(y) - 0.014, 0.810, 1.088, _c((0.7, 0.84), (0.81, 0.86), (0.90, 1.0), (1.2, 1.0)), carre=2.2)
    lev = np.vectorize(_levre)
    v.tranche(lambda p: lev(np.clip(p[..., 1], 0.80, 1.12)) - 0.001 - p[..., 2], k=0.004)
    v.cut_ell((0, 0.985, 0.588), (0.080, 0.070, 0.016), k=0.008)

    def zo(p, n):
        return "gueule" if n.z > 0.7 and p.y < 1.03 and abs(p.x) < w(p.y) * 0.8 else "levre" if p.z > _levre(p.y) - 0.020 and p.y > 0.90 else "gorge"
    c = {"gueule": lambda p: GUEULE, "levre": lambda p: mix(DOS, GRIS, 0.45 + 0.4 * _al(p, 4)), "gorge": lambda p: mix(FLANC_O, GRIS, 0.35 + 0.45 * _al(p, 6))}
    m = filets(taille(v, 40, 0.0075, lambda p, n: c[zo(p, n)](p), zo, nuance=0.10, compact=0.10, doux=0.4))
    m.add(teinter(masse((0, 0.960, 0.570), (0.060, 0.070, 0.010)), GENCIVE))
    return m


def yeux():
    """Petit œil noir et fixe, noyé dans une paupière grise."""
    b = [(math.cos(math.tau * j / 10), math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0240, [(0.0390 * a, 0.0330 * c * (0.85 if c > 0 else 1)) for a, c in b], [(0.0225 * a, 0.0195 * c * (0.52 if c > 0 else 1)) for a, c in b],
                srgb("#191618"), srgb("#120f11"), srgb("#454147"), prof=0.0055, pupille=26, cote=14)


# ----------------------------------------------------------------------------- dent
def dent_torse(L=1.10, R=0.041, tours=5.5, rangs=46):
    """Ivoire torsadé : deux cordons et deux sillons qui tournent à gauche, du bourrelet jusqu'à la pointe polie. Droite le long de +y, base en SIEGE."""
    g = Geo()
    coins = [(0, 1.0), (52, 1.0), (90, 0.80), (128, 0.80), (180, 1.0), (232, 1.0), (270, 0.80), (308, 0.80)]          # (degrés, rayon) : cordon, sillon, cordon, sillon
    o = np.array(SIEGE) - (0, 0.030, 0)

    def rang(i):
        t = i / rangs
        r = R * (1 - t) ** 0.80 * (1 - 0.10 * math.exp(-t * 14)) + 0.0012
        a0 = -360 * tours * (t ** 0.92)
        return t, [o + np.array((r * q * math.sin(math.radians(a + a0)), (L + 0.03) * t, 0.075 * L * t + r * q * math.cos(math.radians(a + a0)))) for a, q in coins]
    n = len(coins)
    rs = [rang(i) for i in range(rangs)]

    def tri(k, col):
        g.fc[len(g.f)] = col
        g.face(k, DUR)
    # sommets partagés : l'export remet les faces dans le bon sens volume par volume, des triangles isolés tireraient au sort
    rs = [(t, [g.vert(p, IVOIRE) for p in P]) for t, P in rs]
    for (t, a), (_, b) in zip(rs, rs[1:]):
        for j in range(n):
            k = (j + 1) % n
            fond = j in (2, 6)
            flanc = j in (1, 3, 5, 7)
            base = mix(IVOIRE, IVOIRE_C, pas(0.15, 0.85, t))
            c = mix(base, SILLON, (0.95 if fond else 0.45 if flanc else 0.0) * (1 - 0.65 * pas(0.55, 1.0, t)) + 0.30 * pas(0.10, 0.0, t))
            c = tuple(min(1.0, x * (1 + 0.10 * math.sin(7.3 * j + 2.1 * t * rangs))) for x in c)
            tri((a[j], b[k], a[k]), c)
            tri((a[j], b[j], b[k]), c)
    p, pied = g.vert(o + np.array((0, L + 0.03, 0.075 * L)), IVOIRE_C), g.vert(o, SILLON)
    for j in range(n):
        tri((rs[-1][1][j], p, rs[-1][1][(j + 1) % n]), IVOIRE_C)
        tri((rs[0][1][j], rs[0][1][(j + 1) % n], pied), SILLON)
    # la gencive qui la tient
    v = Volume(True).ell(SIEGE, (0.056, 0.022, 0.056), k=0.0)
    m = pose(taille(v, 14, 0.0070, lambda p, n: mix(CUIR, DOS_O, 0.4 + 0.4 * _al(p, 4)), nuance=0.12))
    m.add(g)
    return m


# ----------------------------------------------------------------------------- nageoires
def _u(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


def _peau_n(p, n, u, v):
    c = mix(mix(DOS, GRIS, 0.60 + 0.40 * _al(p, 5)), FLANC, 0.65 * pas(0.25, 0.75, _al(p, 9)))
    return mix(c, DOS_O, 0.75 * pas(0.12, 0.04, u) + 0.45 * pas(0.80, 1.0, u))


def _pecto():
    """Courte rame ovale, au bout arrondi et un peu relevé."""
    o, d = np.array(EPAULE), _u((0.30, -0.78, -0.55))
    w = np.array((0.10, 0.60, -0.70))
    w = _u(w - d * (w @ d))
    rel = np.array((0.75, 0.0, 0.30))
    secs = []
    for t, av, ar, e in ((-0.10, 0.075, 0.070, 0.085), (0.06, 0.074, 0.070, 0.074), (0.22, 0.080, 0.084, 0.054), (0.36, 0.076, 0.092, 0.040), (0.46, 0.058, 0.074, 0.028), (0.525, 0.030, 0.042, 0.017), (0.548, 0.006, 0.012, 0.006)):
        c = o + d * t + rel * max(0.0, t - 0.2) ** 2 * 0.55
        secs.append((tuple(c + w * av), tuple(c - w * ar), e))
    return secs


def avant():
    s = _pecto()
    return voile(rentre(entre(s, 0, 0.55), True, k=0.012), 6, _peau_n, graine=4), voile(rentre(entre(s, 0.45, 1.0), k=0.012), 7, _peau_n, graine=9)


def queue():
    def tr(y0, y1, a, b, k):
        v = tronc(y0, y1, _c((y0 - 0.1, 0.89), (y0, 0.90), (a, 1.0), (b, 1.0), (y1, 0.93), (y1 + 0.1, 0.92)))
        return v, bordure(taille(v, k, 0.0100, robe, zone, nuance=0.13, compact=0.10, doux=0.4, tol=0.10))
    v1, s1 = tr(-0.920, -0.500, -0.830, -0.600, 34)
    s1.add(_eclabousse(v1, -0.80, -0.62, 15, 33, 6, t=(0.012, 0.034)))
    v2, s2 = tr(-1.110, -0.740, -1.040, -0.830, 24)
    s2.add(_eclabousse(v2, -1.02, -0.85, 9, 41, 2, t=(0.010, 0.026)))
    _, s3 = tr(-1.300, -0.960, -1.200, -1.040, 20)
    # caudale à plat : deux lobes au bord de fuite bombé, une encoche au milieu
    demi = [((0.0, -1.150, 0.560), (0.0, -1.352, 0.415), 0.052), ((0.060, -1.165, 0.552), (0.055, -1.392, 0.395), 0.044), ((0.150, -1.205, 0.532), (0.150, -1.435, 0.372), 0.032),
            ((0.250, -1.265, 0.500), (0.250, -1.455, 0.362), 0.023), ((0.340, -1.342, 0.455), (0.340, -1.462, 0.366), 0.014), ((0.405, -1.425, 0.402), (0.403, -1.466, 0.372), 0.005)]
    m = lambda q: (-q[0], q[1], q[2])
    toute = [(m(a), m(b), e) for a, b, e in demi[:0:-1]] + demi
    s3.add(voile(toute, 14, lambda p, n, u, v: mix(_peau_n(p, n, u, v), FLANC_O, 0.35 * pas(0.2, 0.5, u) * pas(1.0, 0.75, u)), graine=7, desordre=0.07))
    return s1, s2, s3


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    p, n = crane().poser(OEIL)
    ou = cambre(p + n * 0.006)
    cou_, tete_, queue_, dos_, epaule, coude, hanche, machoire, siege, q2, q3 = map(cambre, (COU, TETE, QUEUE, DOS_A, EPAULE, COUDE, HANCHE, MACHOIRE, SIEGE, Q2, Q3))
    regard = a.pose("yeux", ou, pitch=0, yaw=22, roll=2)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", _arc(corps()), CORPS, None)], [
            ("Anchor_cou", cou_), ("Anchor_queue", queue_), ("Anchor_dos", dos_), ("Anchor_avant_L", epaule), ("Anchor_arriere_L", hanche)])
    if veut("cou"):
        a.piece("cou", cou_, [("Cou", _arc(cou()), cou_, None)], [("Anchor_tete", tete_)])
    if veut("tete") or veut("cornes"):
        t = _arc(tete())
        if veut("tete"):
            a.piece("tete", tete_, [("Tete", t, tete_, None)], [("Anchor_bouche", machoire), ("Anchor_yeux_L", ou, None, regard), ("Anchor_oreilles_L", cambre((0.200, 0.800, 0.700)))])
        if veut("cornes"):
            a.cornes("cornes", _arc(dent_torse()), t, siege, tete_)
    if veut("bouche"):
        a.piece("bouche", machoire, [("Jaw", _arc(bouche()), machoire, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("avant"):
        h, b = avant()
        a.piece("avant", epaule, [("Upper", _arc(h), epaule, None), ("Lower", _arc(b), coude, "Upper")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", queue_, [("Seg1", _arc(s1), queue_, None), ("Seg2", _arc(s2), q2, "Seg1"), ("Seg3", _arc(s3), q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
