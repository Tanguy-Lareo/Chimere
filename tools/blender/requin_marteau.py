"""Requin-marteau : modèle définitif, d'après l'artwork 14 (en haut à droite). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (-55°, 1 m = 527 px sur l'agrandi) : front du marteau y 1,02 ; dos 1,15, ventre 0,44 ;
œil au bout de chaque aile (0,58 ; 0,86 ; 0,80), commissure (0,74 ; 0,63), pointe de l'aileron (-0,12 ; 1,62), caudale de z 0,20 à 1,18.
Longueur 2,4 m. Il flotte : z = 0 est arbitraire. Même découpe que le requin blanc, dont il partage les outils.
"""
import math

import numpy as np

from atelier import *
from requin import _c, oriente

A = "requin_marteau"

NOIR = srgb("#121012")
DOS = srgb("#6c6a73")
GRIS = srgb("#54525b")
SOMBRE = srgb("#46454d")
BRUN = srgb("#5c4f4b")
VOILE = srgb("#47464d")
BORD = srgb("#7b7375")
BLANC = srgb("#b9ae9d")
BLANC_O = srgb("#8b8175")
GENCIVE = srgb("#63403b")
GUEULE = srgb("#231412")
DENT = srgb("#ddd2c2")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.340, 0.765), (0, 0.560, 0.770), (0, -0.450, 0.690), (0, 0, 0.75), (0, 0.050, 1.080)
EPAULE, COUDE = (0.190, 0.130, 0.545), (0.500, 0.060, 0.360)
HANCHE, GENOU = (0.075, -0.400, 0.555), (0.120, -0.450, 0.505)
MACHOIRE = (0, 0.755, 0.640)
Q2, Q3 = (0, -0.550, 0.685), (0, -0.645, 0.680)
OEIL = (0.608, 0.900, 0.800)
OREILLE = (0.110, 0.720, 0.985)
H = 0.592          # demi-envergure du marteau

haut = _c((-1.05, 0.715), (-0.93, 0.728), (-0.86, 0.742), (-0.74, 0.778), (-0.62, 0.820), (-0.39, 0.920), (-0.16, 1.040), (0.05, 1.112), (0.20, 1.142), (0.29, 1.140), (0.465, 1.096),
          (0.65, 1.026), (0.80, 0.960), (0.90, 0.915), (0.97, 0.878), (1.01, 0.850), (1.10, 0.84))
bas = _c((-1.05, 0.640), (-0.93, 0.618), (-0.86, 0.606), (-0.74, 0.580), (-0.55, 0.536), (-0.20, 0.468), (0.10, 0.440), (0.30, 0.445), (0.50, 0.468), (0.65, 0.498),
         (0.80, 0.545), (0.90, 0.600), (0.97, 0.672), (1.01, 0.725), (1.10, 0.73))
large = _c((-1.05, 0.038), (-0.93, 0.046), (-0.86, 0.056), (-0.74, 0.078), (-0.55, 0.118), (-0.35, 0.168), (-0.145, 0.220), (0.06, 0.250), (0.27, 0.254), (0.477, 0.234), (0.64, 0.205),
           (0.80, 0.172), (0.92, 0.140), (1.00, 0.105), (1.10, 0.10))
milieu = _c((-1.05, 0.680), (-0.75, 0.678), (-0.55, 0.680), (-0.35, 0.695), (-0.145, 0.722), (0.06, 0.748), (0.27, 0.762), (0.477, 0.768), (0.64, 0.775), (0.80, 0.785), (0.95, 0.798), (1.10, 0.80))
# Limite du gris et du blanc : elle monte du ventre jusque sous l'aile du marteau
_flanc = _c((-1.05, 0.665), (-0.80, 0.668), (-0.62, 0.640), (-0.46, 0.590), (-0.30, 0.535), (-0.05, 0.522), (0.20, 0.545), (0.355, 0.605), (0.47, 0.668), (0.56, 0.715), (0.70, 0.745), (0.85, 0.765), (1.10, 0.790))


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(21 * p[1] + 14 * p[2] + a) * math.cos(17 * p[2] - 15 * x + 2.1 * a) + math.sin(37 * p[1] - 29 * p[2] + 3.3 * a + 21 * x))


def gris(p):
    dents = 0.013 * math.sin(47 * p[1] + 1.0) + 0.012 * math.sin(143 * p[1] + 40 * p[2])
    return p[2] - _flanc(p[1]) - dents > 0


def crete(p):
    return milieu(p[1]) + (0.42 + 0.08 * math.sin(9 * p[1] + 0.6)) * (haut(p[1]) - milieu(p[1])) < p[2]


def robe(p, n=None):
    if gris(p):
        c = mix(DOS, GRIS, 0.25 + 0.30 * _al(p, 3)) if crete(p) else mix(SOMBRE, GRIS, 0.95 + 0.7 * _al(p, 3))
        return mix(c, BRUN, 0.40 * pas(0.25, 0.75, _al(p, 8)))
    return mix(BLANC, BLANC_O, 0.70 * pas(0.0, 0.18, _flanc(p[1]) - p[2]) + 0.15 * _al(p, 6))


def zone(p, n):
    return ("dos" if crete(p) else "gris") if gris(p) else "blanc"


# ----------------------------------------------------------------------------- tronc et cou
def tronc(y0=-0.515, y1=0.400, a=-0.450, b=0.340):
    return fuseau(haut, bas, large, milieu, y0, y1, _c((y0 - 0.1, 0.90), (y0, 0.91), (a, 1.0), (b, 1.0), (y1, 0.93), (y1 + 0.1, 0.92)), carre=2.1)


def corps():
    return filets(taille(tronc(), 84, 0.0110, robe, zone, nuance=0.13, compact=0.05, doux=0.3, tol=0.08))


def ouies(v):
    """Cinq fentes branchiales penchées : lèvre claire soulevée, puis un trait noir derrière elle."""
    g = Geo()
    for i in range(5):
        y0 = 0.262 + i * 0.043
        L = []
        for t in (0.0, 0.12, 0.3, 0.5, 0.66, 0.78, 0.89, 1.0):
            z = 0.862 - 0.010 * i + (0.590 + 0.018 * i - 0.862) * t
            y = y0 + 0.030 * t * t - 0.020 * (1 - 4 * (t - 0.45) ** 2)
            e = math.sin(math.pi * min(1, max(0, t * 0.96 + 0.02)))
            l = []
            for dy, h in ((-0.009, 0.0012), (0.000, 0.0016), (0.0050, 0.012), (0.026, 0.0008)):
                p, n = v.poser((0.30, y + dy * (0.25 + 0.75 * e), z))
                l.append(tuple(np.asarray(p) + np.asarray(n) * h * (0.3 + 0.7 * e)))
            L.append(l)
        for a, b in zip(L, L[1:]):
            c = robe(Vector(tuple((np.array(a[3]) + np.array(b[3])) / 2)))
            for j, col in enumerate((NOIR, mix(c, NOIR, 0.65), mix(c, BORD, 0.35))):
                q = [g.vert(x, col) for x in (a[j], a[j + 1], b[j + 1], b[j])]
                for t in ((0, 1, 2), (0, 2, 3)):
                    g.fc[len(g.f)] = tuple(col)
                    g.face(tuple(q[k] for k in t), POIL)
    return oriente(g, (0, 0.4, 0.75)).both()


def cou():
    v = tronc(0.24, 0.630, 0.340, 0.560)
    m = filets(taille(v, 54, 0.0100, robe, zone, nuance=0.13, compact=0.05, doux=0.3, tol=0.08))
    m.add(ouies(fuseau(haut, bas, large, milieu, 0.0, 0.8, carre=2.1)))
    return m


# ----------------------------------------------------------------------------- tête
_sup = _c((0.50, 0.40), (0.735, 0.500), (0.778, 0.634), (0.820, 0.655), (0.88, 0.671), (0.93, 0.676), (0.98, 0.676), (1.15, 0.660))     # lèvre du haut
_inf = _c((0.45, 0.660), (0.735, 0.638), (0.778, 0.634), (0.820, 0.633), (0.88, 0.638), (0.93, 0.645), (1.05, 0.648))                    # lèvre du bas

# Le marteau, en fonction de la distance à l'axe : dessus, dessous, demi-corde et milieu de la corde. Le bout s'enfle autour de l'œil.
M_HAUT = _c((0, 0.900), (0.12, 0.902), (0.24, 0.882), (0.38, 0.866), (0.46, 0.868), (0.53, 0.884), (0.59, 0.874), (0.65, 0.86))
M_BAS = _c((0, 0.725), (0.12, 0.735), (0.24, 0.756), (0.38, 0.756), (0.46, 0.738), (0.53, 0.716), (0.59, 0.726), (0.65, 0.74))
M_CORDE = _c((0, 0.130), (0.12, 0.122), (0.24, 0.108), (0.38, 0.100), (0.46, 0.106), (0.53, 0.116), (0.59, 0.106), (0.65, 0.09))
M_AXE = _c((0, 0.900), (0.12, 0.903), (0.24, 0.896), (0.38, 0.880), (0.51, 0.864), (0.65, 0.856))


def marteau():
    """Aile taillée comme un fuseau couché en travers : son axe suit x, sa corde suit y."""
    f = fuseau(M_HAUT, M_BAS, M_CORDE, lambda x: 0.5 * (M_HAUT(x) + M_BAS(x)) - 0.008, -0.05, H + 0.02, _c((-0.1, 1.0), (0.505, 1.0), (0.558, 0.93), (0.588, 0.74), (0.608, 0.42), (0.72, 0.3)), carre=2.25)
    xs = np.linspace(0, 0.67, 80)
    axe = np.array([M_AXE(x) for x in xs])
    v = Volume(True)

    def fn(p):
        x = np.abs(p[..., 0])
        return f.d(np.stack([p[..., 1] - np.interp(x, xs, axe), x, p[..., 2]], -1))
    return v._push(fn, 0, False, (-H - 0.03, 0.72, 0.69), (H + 0.03, 1.05, 0.93))


def crane():
    # La nuque et la gorge se resserrent en col derrière la tête : noyé dans le tronc du requin, il s'emmanche sur un cou de loup.
    v = fuseau(col_de_nuque(haut, (0.56, 0), (0.48, 1.000), (0.38, 0.895), (0.28, 0.820)), col_de_nuque(bas, (0.56, 0), (0.48, 0.488), (0.38, 0.500), (0.28, 0.520)),
               col_de_nuque(large, (0.56, 0), (0.48, 0.200), (0.38, 0.165), (0.28, 0.142)), col_de_nuque(milieu, (0.56, 0), (0.48, 0.745), (0.38, 0.705), (0.28, 0.680)), 0.280, 1.005,
               _c((0.1, 1.0), (0.93, 1.0), (0.98, 0.86), (1.005, 0.62), (1.2, 0.6)), carre=2.1)
    v.ajoute(marteau(), k=0.055)
    sup = np.vectorize(_sup)
    v.tranche(lambda p: p[..., 2] - sup(np.clip(p[..., 1], 0.5, 1.09)) + 1.1 * np.maximum(0, np.abs(p[..., 0]) - 0.205), k=0.012)
    v.cut_ell((0.0, 0.855, 0.662), (0.095, 0.095, 0.032), k=0.012)                                          # voûte de la gueule
    return v


_cache = {}


def _plein():
    if "v" not in _cache:
        _cache["v"] = fuseau(haut, bas, large, milieu, 0.50, 1.005, carre=2.1)
    return _cache["v"]


def _dessous(p):
    """Limite du blanc sous le marteau : le bord d'attaque reste gris, le dessous est pâle."""
    x = min(abs(p[0]), 0.63)
    return _flanc(p[1]) * (1 - pas(0.12, 0.24, x)) + (M_BAS(x) + 0.36 * (M_HAUT(x) - M_BAS(x)) + 0.006 * math.sin(70 * x)) * pas(0.12, 0.24, x)


def _zone_t(p, n):
    if 0.76 < p.y < 0.955 and abs(p.x) < 0.2 and n.z < 0.2 and p.z < _sup(p.y) + 0.06 and (_plein().d(np.array([tuple(p)]))[0] < -0.006 or (p.z < _sup(p.y) + 0.003 and p.y < 0.94)):
        return "gueule"
    if abs(p.x) > 0.13:
        return "blanc" if p.z < _dessous(p) else "dos" if n.z > 0.35 else "gris"
    return zone(p, n)


def _peau_t(p, n):
    z = _zone_t(p, n)
    if z == "gueule":
        return GUEULE
    if abs(p.x) > 0.13:
        if z == "blanc":
            return mix(BLANC, BLANC_O, 0.35 + 0.25 * _al(p, 6) + 0.25 * pas(0.3, 0.55, abs(p.x)))
        return mix(mix(DOS, GRIS, (0.12 if z == "dos" else 0.45) + 0.28 * _al(p, 3)), BRUN, 0.35 * pas(0.25, 0.75, _al(p, 8)))
    return robe(p, n)


def tete():
    v = crane()
    m = filets(taille(v, 108, 0.0080, _peau_t, _zone_t, nuance=0.11, compact=0.12, doux=0.6, tol=0.08))
    d, P = arcade(v, 0.975, _sup, 0.004, 8, y0=0.790, xs1=0.20)
    g = Geo()
    for i, (p, s) in enumerate(d):
        L = 0.013 + 0.005 * i / 7 + 0.003 * math.sin(i * 2.4)
        g.add(dent(p + (0, 0, 0.005), p + np.array((-0.10 * p[0], -0.006, -L)), 0.019, s, mix(DENT, GENCIVE, 0.25), DENT))
    g.add(lisere([tuple(q - np.array((0.02 * q[0], 0, 0.000))) for q in P[::7]] + [tuple(P[-1])], 0.0048, GENCIVE, n=4))
    # narine : une fente sur le bord d'attaque, près de l'œil, prolongée d'un sillon vers le milieu
    sillon = [tuple(v.poser((x, 1.02, 0.785 + 0.012 * math.sin(9 * x)))[0]) for x in (0.475, 0.440, 0.395, 0.340, 0.280)]
    g.add(lisere(sillon, [0.002, 0.0050, 0.0035, 0.0025, 0.0008], NOIR, n=4))
    m.add(g.both())
    m.add(teinter(masse((0, 0.800, 0.656), (0.110, 0.050, 0.036)), GUEULE))     # fond de gorge
    return m


def bouche():
    w = _c((0.45, 0.160), (0.60, 0.186), (0.68, 0.186), (0.76, 0.170), (0.84, 0.146), (0.90, 0.112), (0.94, 0.074), (0.965, 0.018), (1.05, 0.015))
    b = _c((0.45, 0.478), (0.58, 0.490), (0.68, 0.508), (0.76, 0.525), (0.86, 0.553), (0.92, 0.578), (0.965, 0.612), (1.05, 0.612))
    v = fuseau(lambda y: 0.690, b, w, lambda y: 0.640, 0.62, 0.99, _c((0.45, 0.86), (0.62, 0.88), (0.73, 0.975), (0.79, 1.0), (1.1, 1.0)), carre=2.3)
    inf = np.vectorize(_inf)
    v.tranche(lambda p: inf(np.clip(p[..., 1], 0.50, 1.0)) - p[..., 2], k=0.004)
    v.cut_ell((0, 0.86, 0.647), (0.098, 0.088, 0.026), k=0.010)
    zo = lambda p, n: "gueule" if n.z > 0.4 else "peau"
    m = taille(v, 40, 0.0080, lambda p, n: GUEULE if n.z > 0.4 else robe((p.x, p.y, min(p.z, 0.630)), n), zo, nuance=0.08, compact=0.08, doux=0.3)
    filets(m)
    d, P = arcade(v, 0.960, _inf, -0.004, 8, y0=0.792, xs1=0.20)
    g = Geo()
    for i, (p, s) in enumerate(d):
        L = 0.013 + 0.005 * i / 7 + 0.003 * math.sin(i * 1.9)
        g.add(dent(p - (0, 0, 0.004), p + np.array((-0.05 * p[0], -0.004, L)), 0.018, s, mix(DENT, GENCIVE, 0.3), DENT))
    g.add(lisere([tuple(q) for q in P[::7]] + [tuple(P[-1])], 0.0055, GENCIVE, n=4))
    m.add(g.both())
    m.add(teinter(masse((0, 0.855, 0.638), (0.084, 0.082, 0.028)), mix(GUEULE, GENCIVE, 0.18)))     # langue
    return m


def yeux():
    """Gros œil rond au bout de l'aile : iris brun sombre, anneau de peau bistre."""
    rond = lambda r: [(r * math.cos(math.tau * j / 10), r * math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.043, rond(0.0480), rond(0.0385), srgb("#33241b"), srgb("#1d1512"), srgb("#4b3d35"), prof=0.0080, pupille=24, cote=14)


# ----------------------------------------------------------------------------- nageoires
def _peau_n(p, n, u, v):
    if u < 0.10:
        return mix(BORD, GRIS, 0.35 + 0.3 * _al(p, 4))
    if n.z > 0.0 or v > 0.72 - 0.06 * math.sin(40 * p[1]):
        return mix(mix(VOILE, GRIS, 0.5 + 0.5 * _al(p, 5)), DOS, 0.35 * max(0.0, n.z) * (1 - v))
    return mix(BLANC, BLANC_O, 0.45 + 0.35 * _al(p, 4))


PECTO = [((0.130, 0.295, 0.560), (0.130, -0.010, 0.565), 0.080), ((0.290, 0.265, 0.470), (0.310, -0.020, 0.470), 0.068), ((0.500, 0.200, 0.335), (0.520, -0.050, 0.335), 0.050),
         ((0.690, 0.095, 0.210), (0.690, -0.095, 0.212), 0.033), ((0.800, -0.020, 0.115), (0.795, -0.130, 0.118), 0.018), ((0.858, -0.140, 0.050), (0.852, -0.165, 0.053), 0.005)]


def avant():
    c = lambda a, b: lambda p, n, u, v: _peau_n(p, n, u, a + (b - a) * v)
    return voile(rentre(entre(PECTO, 0, 0.52), True, k=0.015), 5, c(0, 0.52), graine=4), voile(rentre(entre(PECTO, 0.42, 1.0), k=0.015), 6, c(0.42, 1.0), graine=9)


PELV = [((0.050, -0.345, 0.560), (0.050, -0.480, 0.565), 0.036), ((0.110, -0.400, 0.508), (0.112, -0.522, 0.500), 0.026), ((0.160, -0.520, 0.440), (0.158, -0.565, 0.438), 0.005)]


def arriere():
    return voile(rentre(entre(PELV, 0, 0.6), True), 2, _peau_n, n=2), voile(rentre(entre(PELV, 0.45, 1)), 2, _peau_n, n=2, graine=8)


def dos():
    """La grande faux dorsale, plus haute que le corps n'est épais."""
    s = [((0, 0.285, 1.085), (0, -0.170, 0.990), 0.074), ((0, 0.240, 1.200), (0, -0.128, 1.130), 0.058), ((0, 0.170, 1.330), (0, -0.102, 1.280), 0.044), ((0, 0.080, 1.460), (0, -0.098, 1.420), 0.030),
         ((0, -0.010, 1.555), (0, -0.108, 1.525), 0.018), ((0, -0.080, 1.602), (0, -0.120, 1.585), 0.009), ((0, -0.122, 1.616), (0, -0.130, 1.608), 0.004)]
    return voile(s, 7, lambda p, n, u, v: BORD if u < 0.10 else mix(mix(SOMBRE, GRIS, 0.5 + 0.5 * _al(p, 5)), BRUN, 0.45 * pas(0.1, 0.7, _al(p, 9))), graine=6)


def queue():
    def tr(y0, y1, a, b, k):
        return filets(taille(tronc(y0, y1, a, b), k, 0.0075, robe, zone, nuance=0.11, compact=0.06, doux=0.3, tol=0.14))
    s1 = tr(-0.600, -0.380, -0.550, -0.450, 24)
    s2 = tr(-0.695, -0.500, -0.645, -0.550, 16)
    s3 = filets(taille(fuseau(haut, bas, large, milieu, -0.990, -0.590, _c((-1.05, 0.30), (-0.990, 0.42), (-0.92, 1.0), (-0.645, 1.0), (-0.59, 0.92), (-0.5, 0.9)), carre=2.1), 28, 0.0070,
                       robe, lambda p, n: zone(p, n) if p.y > -0.85 else gris(p), nuance=0.11, compact=0.06, doux=0.3))
    petit = lambda p, n, u, v: mix(SOMBRE, GRIS, 0.35)
    # seconde dorsale et anale, sur le pédoncule
    s2.add(voile([((0, -0.555, 0.822), (0, -0.690, 0.775), 0.024), ((0, -0.632, 0.862), (0, -0.708, 0.838), 0.014), ((0, -0.708, 0.905), (0, -0.722, 0.898), 0.004)], 2, petit, n=2))
    s2.add(voile([((0, -0.580, 0.560), (0, -0.690, 0.590), 0.022), ((0, -0.655, 0.510), (0, -0.712, 0.522), 0.012), ((0, -0.725, 0.470), (0, -0.738, 0.474), 0.004)], 2, petit, n=2, graine=5))

    def peau(p, n, u, v):
        if u < 0.09:
            return mix(BORD, GRIS, 0.3)
        return mix(mix(SOMBRE, GRIS, 0.5 + 0.5 * _al(p, 5)), BRUN, 0.35 * pas(0.1, 0.7, _al(p, 9)))
    haute = [((0, -0.810, 0.700), (0, -1.050, 0.690), 0.052), ((0, -0.880, 0.790), (0, -1.082, 0.745), 0.042), ((0, -0.990, 0.930), (0, -1.150, 0.875), 0.030), ((0, -1.115, 1.045), (0, -1.236, 0.995), 0.020),
             ((0, -1.250, 1.125), (0, -1.322, 1.070), 0.012), ((0, -1.362, 1.170), (0, -1.392, 1.145), 0.007), ((0, -1.420, 1.186), (0, -1.426, 1.180), 0.003)]
    basse = [((0, -0.830, 0.680), (0, -1.050, 0.665), 0.048), ((0, -0.880, 0.590), (0, -1.070, 0.600), 0.038), ((0, -0.950, 0.460), (0, -1.105, 0.480), 0.026), ((0, -1.050, 0.330), (0, -1.150, 0.350), 0.015),
             ((0, -1.200, 0.205), (0, -1.208, 0.212), 0.003)]
    s3.add(voile(basse[:0:-1] + [((0, -0.815, 0.690), (0, -1.050, 0.680), 0.054)] + haute[1:], 12, peau, graine=7))     # une seule nappe, d'une pointe à l'autre
    return s1, s2, s3


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=24, roll=3)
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
