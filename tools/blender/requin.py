"""Requin blanc : modèle définitif, d'après l'artwork 13 (en haut à gauche). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (-55°, 1 m = 294 px) : museau (y 1,09 ; z 0,82), dos 1,04, ventre 0,39, œil (0,825 ; 0,82),
commissure (0,64 ; 0,63), pointe de l'aileron (-0,10 ; 1,31), caudale de z 0,32 à 1,15. Longueur 2,2 m. Il flotte : z = 0 est arbitraire.
"""
import math

import numpy as np

from atelier import *

A = "requin"

NOIR = srgb("#121012")
DOS = srgb("#74778b")
GRIS = srgb("#515259")
SOMBRE = srgb("#3f4047")
VOILE = srgb("#484951")
BLANC = srgb("#bfb2a5")
BLANC_O = srgb("#958b80")
GENCIVE = srgb("#9c5f55")
GUEULE = srgb("#231412")
DENT = srgb("#ddd2c2")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.340, 0.720), (0, 0.530, 0.735), (0, -0.450, 0.660), (0, 0, 0.70), (0, 0.020, 1.000)
EPAULE, COUDE = (0.190, 0.130, 0.560), (0.560, 0.080, 0.400)
HANCHE, GENOU = (0.080, -0.390, 0.535), (0.125, -0.440, 0.498)
MACHOIRE = (0, 0.620, 0.610)
Q2, Q3 = (0, -0.550, 0.665), (0, -0.640, 0.680)     # loin de la caudale : le jeu mesure le congé de soudure sur 12 cm derrière l'articulation
OEIL = (0.153, 0.812, 0.820)
OREILLE = (0.120, 0.640, 0.930)


def _c(*pts):
    x, y = zip(*pts)
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


haut = _c((-1.00, 0.715), (-0.86, 0.722), (-0.75, 0.741), (-0.56, 0.790), (-0.353, 0.868), (-0.145, 0.957), (0.062, 1.022), (0.27, 1.040), (0.477, 1.022), (0.726, 0.973),
          (0.90, 0.917), (1.00, 0.874), (1.06, 0.846), (1.09, 0.828), (1.15, 0.825))
bas = _c((-1.00, 0.655), (-0.86, 0.645), (-0.75, 0.622), (-0.60, 0.582), (-0.498, 0.527), (-0.311, 0.448), (-0.145, 0.402), (0.062, 0.388), (0.27, 0.400), (0.50, 0.445), (0.62, 0.490),
         (0.80, 0.600), (0.90, 0.655), (0.98, 0.690), (1.04, 0.735), (1.075, 0.770), (1.09, 0.788), (1.15, 0.79))
large = _c((-1.00, 0.040), (-0.86, 0.050), (-0.75, 0.064), (-0.56, 0.102), (-0.353, 0.158), (-0.145, 0.215), (0.062, 0.247), (0.27, 0.250), (0.477, 0.228), (0.64, 0.198), (0.80, 0.157),
           (0.92, 0.115), (1.00, 0.078), (1.06, 0.050), (1.09, 0.026), (1.15, 0.026))
milieu = _c((-1.00, 0.685), (-0.75, 0.682), (-0.56, 0.675), (-0.353, 0.665), (-0.145, 0.675), (0.062, 0.690), (0.27, 0.705), (0.477, 0.730), (0.64, 0.755), (0.80, 0.780), (0.95, 0.800), (1.09, 0.808), (1.15, 0.80))
# Limite du gris et du blanc, déchiquetée
_flanc = _c((-1.00, 0.640), (-0.80, 0.660), (-0.62, 0.655), (-0.46, 0.625), (-0.30, 0.548), (-0.05, 0.582), (0.20, 0.590), (0.355, 0.640), (0.45, 0.675), (0.55, 0.697), (0.70, 0.738), (0.90, 0.768), (1.09, 0.782))


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(21 * p[1] + 14 * p[2] + a) * math.cos(17 * p[2] - 15 * x + 2.1 * a) + math.sin(37 * p[1] - 29 * p[2] + 3.3 * a + 21 * x))


def gris(p):
    dents = 0.013 * math.sin(83 * p[1] + 1.0) + 0.009 * math.sin(171 * p[1] + 40 * p[2]) + 0.006 * math.sin(311 * p[1])
    return p[2] - _flanc(p[1]) - dents > 0


def crete(p):
    """Le dessus éclairé, séparé du flanc sombre par une arête qui file du museau au pédoncule."""
    return milieu(p[1]) + (0.50 + 0.07 * math.sin(9 * p[1] + 0.6)) * (haut(p[1]) - milieu(p[1])) < p[2]


def robe(p, n=None):
    if gris(p):
        return mix(DOS, GRIS, 0.22 + 0.25 * _al(p, 3)) if crete(p) else mix(SOMBRE, GRIS, 0.40 + 0.5 * _al(p, 3))
    return mix(BLANC, BLANC_O, 0.75 * pas(0.0, 0.20, _flanc(p[1]) - p[2]) + 0.12 * _al(p, 6))


def zone(p, n):
    return ("dos" if crete(p) else "gris") if gris(p) else "blanc"


# ----------------------------------------------------------------------------- tronc et cou
def tronc(y0=-0.515, y1=0.400, a=-0.450, b=0.340):
    return fuseau(haut, bas, large, milieu, y0, y1, _c((y0 - 0.1, 0.90), (y0, 0.91), (a, 1.0), (b, 1.0), (y1, 0.93), (y1 + 0.1, 0.92)), carre=2.15)


def corps():
    return filets(taille(tronc(), 84, 0.0110, robe, zone, nuance=0.12, compact=0.05, doux=0.3, tol=0.08))


def ouies(v):
    """Cinq fentes branchiales : lèvre de peau claire soulevée, puis un trait noir derrière elle."""
    g = Geo()
    for i in range(5):
        y0 = 0.288 + i * 0.046
        L = []
        for t in (0.0, 0.12, 0.3, 0.5, 0.66, 0.76, 0.86, 1.0):
            z = 0.850 - 0.008 * i + (0.600 + 0.010 * i - 0.850) * t
            y = y0 + 0.020 * (1 - 4 * (t - 0.45) ** 2) * -1 + 0.012 * (t > 0.85)
            e = math.sin(math.pi * min(1, max(0, t * 0.96 + 0.02)))
            l = []
            for dy, h in ((-0.008, 0.0012), (0.000, 0.0016), (0.0045, 0.011), (0.026, 0.0008)):
                p, n = v.poser((0.30, y + dy * (0.25 + 0.75 * e), z))
                l.append(tuple(np.asarray(p) + np.asarray(n) * h * (0.3 + 0.7 * e)))
            L.append(l)
        for a, b in zip(L, L[1:]):
            c = robe(Vector(tuple((np.array(a[3]) + np.array(b[3])) / 2)))
            for j, col in enumerate((NOIR, mix(c, NOIR, 0.65), mix(c, DOS, 0.22))):
                q = [g.vert(x, col) for x in (a[j], a[j + 1], b[j + 1], b[j])]
                g.fc[len(g.f)] = tuple(col)
                g.face((q[0], q[1], q[2]), POIL)
                g.fc[len(g.f)] = tuple(col)
                g.face((q[0], q[2], q[3]), POIL)
    return oriente(g, (0, 0.4, 0.70)).both()


def oriente(g, centre):
    c = Vector(centre)
    for k, (idx, m) in enumerate(g.f):
        p, q, r = (g.v[i] for i in idx)
        if (q - p).cross(r - p).dot((p + q + r) / 3 - c) < 0:
            g.f[k] = ((idx[0], idx[2], idx[1]), m)
    return g


def cou():
    v = tronc(0.24, 0.600, 0.340, 0.530)
    m = filets(taille(v, 52, 0.0100, robe, zone, nuance=0.12, compact=0.05, doux=0.3, tol=0.08))
    m.add(ouies(fuseau(haut, bas, large, milieu, 0.0, 0.8, carre=2.15)))
    return m


# ----------------------------------------------------------------------------- tête
_sup = _c((0.50, 0.40), (0.600, 0.480), (0.638, 0.632), (0.690, 0.664), (0.775, 0.680), (0.86, 0.668), (0.92, 0.656), (1.10, 0.640))     # lèvre du haut
_inf = _c((0.45, 0.655), (0.600, 0.640), (0.638, 0.631), (0.70, 0.622), (0.775, 0.606), (0.86, 0.592), (0.95, 0.600))                    # lèvre du bas


def crane():
    # La nuque et la gorge se resserrent en col derrière la tête : noyé dans le tronc du requin, il s'emmanche sur un cou de loup.
    v = fuseau(col_de_nuque(haut, (0.53, 0), (0.45, 0.955), (0.36, 0.865), (0.26, 0.800)), col_de_nuque(bas, (0.53, 0), (0.45, 0.452), (0.36, 0.458), (0.26, 0.475)),
               col_de_nuque(large, (0.53, 0), (0.45, 0.202), (0.36, 0.168), (0.26, 0.145)), col_de_nuque(milieu, (0.53, 0), (0.45, 0.705), (0.36, 0.665), (0.26, 0.640)), 0.260, 1.088, _c((0.1, 1.0), (1.055, 1.0), (1.088, 0.62), (1.2, 0.6)), carre=2.15)
    sup = np.vectorize(_sup)
    v.tranche(lambda p: p[..., 2] - sup(np.clip(p[..., 1], 0.5, 1.09)), k=0.004)
    v.cut_ell((0.0, 0.76, 0.655), (0.110, 0.130, 0.045), k=0.012)                                          # voûte de la gueule
    return v


_cache = {}


def _plein():
    """Le crâne avant la coupe de la gueule : ce qui est sous sa peau est de la bouche."""
    if "v" not in _cache:
        _cache["v"] = fuseau(haut, bas, large, milieu, 0.46, 1.088, carre=2.15)
    return _cache["v"]


def _zone_t(p, n):
    if p.y > 0.63 and n.z < 0.2 and p.z < _sup(p.y) + 0.06 and (_plein().d(np.array([tuple(p)]))[0] < -0.006 or (p.z < _sup(p.y) + 0.003 and p.y < 0.90)):
        return "gueule"
    return zone(p, n)


def _peau_t(p, n):
    return GUEULE if _zone_t(p, n) == "gueule" else robe(p, n)


def tete():
    v = crane()
    m = filets(taille(v, 80, 0.0075, _peau_t, _zone_t, nuance=0.10, compact=0.06, doux=0.3, tol=0.08))
    d, P = arcade(v, 0.925, _sup, 0.004, 8)
    g = Geo()
    for i, (p, s) in enumerate(d):
        L = 0.022 + 0.012 * i / 7 + 0.004 * math.sin(i * 2.4)
        g.add(dent(p + (0, 0, 0.006), p + np.array((-0.10 * p[0], -0.006, -L)), 0.036, s, mix(DENT, GENCIVE, 0.25), DENT))
    g.add(lisere([tuple(q - np.array((0.02 * q[0], 0, 0.000))) for q in P[::7]] + [tuple(P[-1])], 0.0065, GENCIVE, n=4))
    # narine : virgule noire sur la limite du blanc
    fond = v.poser((0.10, 0.955, 0.775))[0]
    g.add(lisere([tuple(v.poser(q)[0]) for q in ((0.12, 0.930, 0.790), (0.11, 0.944, 0.785), (0.105, 0.946, 0.768), (0.10, 0.938, 0.755))], [0.004, 0.009, 0.007, 0.002], NOIR, n=4))
    m.add(g.both())
    m.add(teinter(masse((0, 0.655, 0.640), (0.130, 0.060, 0.050)), GUEULE))     # fond de gorge
    return m


def bouche():
    w = _c((0.40, 0.150), (0.55, 0.178), (0.62, 0.180), (0.70, 0.166), (0.78, 0.134), (0.83, 0.098), (0.865, 0.055), (0.885, 0.010), (1.0, 0.010))
    b = _c((0.40, 0.46), (0.52, 0.475), (0.62, 0.492), (0.70, 0.507), (0.80, 0.536), (0.85, 0.560), (0.885, 0.592), (1.0, 0.592))
    v = fuseau(lambda y: 0.66, b, w, lambda y: 0.615, 0.50, 0.93, _c((0.40, 0.86), (0.50, 0.88), (0.60, 0.975), (0.66, 1.0), (1.0, 1.0)), carre=2.3)
    inf = np.vectorize(_inf)
    v.tranche(lambda p: inf(np.clip(p[..., 1], 0.46, 0.94)) - p[..., 2], k=0.004)
    v.cut_ell((0, 0.72, 0.618), (0.115, 0.125, 0.035), k=0.010)
    zone = lambda p, n: "gueule" if n.z > 0.4 else "peau"
    m = taille(v, 40, 0.0080, lambda p, n: GUEULE if n.z > 0.4 else robe((p.x, p.y, min(p.z, 0.60)), n), zone, nuance=0.08, compact=0.08, doux=0.3)
    filets(m)
    d, P = arcade(v, 0.880, _inf, -0.004, 8)
    g = Geo()
    for i, (p, s) in enumerate(d):
        L = 0.022 + 0.010 * i / 7 + 0.003 * math.sin(i * 1.9)
        g.add(dent(p - (0, 0, 0.004), p + np.array((-0.05 * p[0], -0.004, L)), 0.032, s, mix(DENT, GENCIVE, 0.3), DENT))
    g.add(lisere([tuple(q) for q in P[::7]] + [tuple(P[-1])], 0.0075, GENCIVE, n=4))
    m.add(g.both())
    m.add(teinter(masse((0, 0.725, 0.612), (0.098, 0.115, 0.040)), mix(GUEULE, GENCIVE, 0.18)))     # langue
    return m


def yeux():
    """Œil rond, noir, sans blanc : un globe sombre dans un anneau de peau."""
    rond = lambda r: [(r * math.cos(math.tau * j / 10), r * math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0225, rond(0.0285), rond(0.0200), srgb("#26231f"), srgb("#171412"), srgb("#38363b"), prof=0.0050, pupille=20, cote=12)


# ----------------------------------------------------------------------------- nageoires
def _peau_n(p, n, u, v):
    if n.z > 0.0 or v > 0.86 - 0.05 * math.sin(40 * p[1]):
        return mix(VOILE, DOS, 0.45 * max(0.0, n.z) + 0.2 * _al(p, 2))
    if u < 0.14:
        return SOMBRE
    return mix(BLANC_O, SOMBRE, 0.35 + 0.15 * _al(p, 4))


PECTO = [((0.130, 0.300, 0.590), (0.130, -0.060, 0.590), 0.085), ((0.300, 0.285, 0.520), (0.330, -0.055, 0.508), 0.075), ((0.560, 0.248, 0.415), (0.590, -0.058, 0.392), 0.055),
         ((0.780, 0.160, 0.300), (0.780, -0.070, 0.292), 0.036), ((0.900, 0.045, 0.190), (0.890, -0.080, 0.186), 0.020), ((0.946, -0.062, 0.120), (0.940, -0.090, 0.122), 0.006)]


def avant():
    c = lambda a, b: lambda p, n, u, v: _peau_n(p, n, u, a + (b - a) * v)
    return voile(rentre(entre(PECTO, 0, 0.52), True, k=0.015), 5, c(0, 0.52), graine=4), voile(rentre(entre(PECTO, 0.42, 1.0), k=0.015), 6, c(0.42, 1.0), graine=9)


PELV = [((0.055, -0.340, 0.553), (0.055, -0.465, 0.548), 0.038), ((0.120, -0.385, 0.508), (0.122, -0.508, 0.494), 0.028), ((0.172, -0.490, 0.456), (0.170, -0.540, 0.452), 0.006)]


def arriere():
    return voile(rentre(entre(PELV, 0, 0.6), True), 2, _peau_n, n=2), voile(rentre(entre(PELV, 0.45, 1)), 2, _peau_n, n=2, graine=8)


def dos():
    s = [((0, 0.200, 0.985), (0, -0.215, 0.900), 0.075), ((0, 0.135, 1.050), (0, -0.172, 0.985), 0.060), ((0, 0.065, 1.150), (0, -0.118, 1.085), 0.044), ((0, 0.000, 1.245), (0, -0.108, 1.195), 0.028),
         ((0, -0.060, 1.298), (0, -0.108, 1.272), 0.014), ((0, -0.098, 1.316), (0, -0.110, 1.306), 0.004)]
    return voile(s, 6, lambda p, n, u, v: mix(mix(SOMBRE, GRIS, 0.5 + 0.5 * _al(p, 5)), DOS, 0.5 * pas(0.25, 0.08, u)), graine=6)


def queue():
    def tr(y0, y1, a, b, k):
        return filets(taille(tronc(y0, y1, a, b), k, 0.0075, robe, zone, nuance=0.10, compact=0.06, doux=0.3, tol=0.14))
    s1 = tr(-0.600, -0.380, -0.550, -0.450, 24)
    s2 = tr(-0.690, -0.500, -0.640, -0.550, 16)
    petit = lambda p, n, u, v: mix(SOMBRE, GRIS, 0.4)
    s2.add(voile([((0, -0.520, 0.785), (0, -0.640, 0.750), 0.024), ((0, -0.588, 0.820), (0, -0.648, 0.795), 0.014), ((0, -0.632, 0.845), (0, -0.650, 0.838), 0.004)], 2, petit, n=2))
    s2.add(voile([((0, -0.600, 0.600), (0, -0.690, 0.628), 0.022), ((0, -0.655, 0.562), (0, -0.698, 0.572), 0.012), ((0, -0.695, 0.538), (0, -0.708, 0.542), 0.004)], 2, lambda p, n, u, v: mix(BLANC, BLANC_O, 0.4), n=2, graine=5))
    s3 = filets(taille(fuseau(haut, bas, large, milieu, -0.935, -0.590, _c((-1.0, 0.30), (-0.935, 0.42), (-0.87, 1.0), (-0.64, 1.0), (-0.59, 0.92), (-0.5, 0.9)), carre=2.15), 26, 0.0070,
                       robe, lambda p, n: zone(p, n) if p.y > -0.80 else gris(p), nuance=0.10, compact=0.06, doux=0.3))

    def peau(p, n, u, v):
        if p[2] < 0.62 and u < 0.42 + 0.12 * math.sin(60 * p[2]) and p[2] > 0.44:
            return BLANC
        return mix(mix(SOMBRE, GRIS, 0.5 + 0.5 * _al(p, 5)), DOS, 0.45 * pas(0.25, 0.08, u) * pas(0.7, 0.8, p[2]))
    haute = [((0, -0.750, 0.700), (0, -0.972, 0.690), 0.055), ((0, -0.785, 0.790), (0, -0.982, 0.755), 0.044), ((0, -0.872, 0.950), (0, -1.036, 0.900), 0.030), ((0, -0.978, 1.066), (0, -1.076, 1.020), 0.018),
             ((0, -1.060, 1.128), (0, -1.096, 1.105), 0.009), ((0, -1.108, 1.150), (0, -1.114, 1.142), 0.003)]
    basse = [((0, -0.780, 0.690), (0, -0.962, 0.715), 0.050), ((0, -0.800, 0.610), (0, -0.958, 0.640), 0.040), ((0, -0.850, 0.510), (0, -0.968, 0.555), 0.026), ((0, -0.925, 0.415), (0, -0.998, 0.450), 0.015),
             ((0, -1.052, 0.318), (0, -1.058, 0.328), 0.003)]
    s3.add(voile(basse[:0:-1] + [((0, -0.755, 0.692), (0, -0.968, 0.692), 0.056)] + haute[1:], 11, peau, graine=7))     # une seule nappe, d'une pointe à l'autre
    return s1, s2, s3


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=22, roll=4)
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
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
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
