"""Orque : modèle définitif, d'après l'artwork 13 (en haut au milieu). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (-55°, 1 m = 270 px) : museau (y 1,01 ; z 0,83), dos 1,24, ventre 0,56, pointe de l'aileron
(-0,235 ; 1,61), œil (0,75 ; 0,90), bouts de la caudale (x ±0,42 ; -1,12 ; 0,28). Le dos est arqué, la queue pend. Pas de membres arrière :
l'ancre du corps est là pour ceux qu'on lui greffera. Les taches sont des zones de facettes : leur bord est une arête, jamais un dégradé.
"""
import math

import numpy as np

from atelier import *

A = "orque"

NOIR = srgb("#0f0e10")
DOS = srgb("#393c4b")
GRIS = srgb("#2a2b32")
SOMBRE = srgb("#1d1e23")
BLANC = srgb("#cdc3ba")
BLANC_O = srgb("#a49a8e")
SELLE = srgb("#bdb7b5")
GENCIVE = srgb("#7d5049")
GUEULE = srgb("#241413")
DENT = srgb("#d8cfbd")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.265, 0.880), (0, 0.390, 0.885), (0, -0.660, 0.770), (0, 0, 0.90), (0, -0.060, 1.200)
EPAULE, COUDE = (0.240, 0.300, 0.720), (0.440, 0.215, 0.490)
HANCHE = (0.130, -0.430, 0.700)
MACHOIRE = (0, 0.690, 0.825)
Q2, Q3 = (0, -0.745, 0.725), (0, -0.820, 0.675)
OEIL = (0.1995, 0.750, 0.893)
OREILLE = (0.150, 0.560, 1.080)


def _c(*pts):
    x, y = zip(*pts)
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


haut = _c((-1.12, 0.480), (-1.018, 0.590), (-0.94, 0.710), (-0.86, 0.815), (-0.747, 0.907), (-0.588, 1.022), (-0.362, 1.141), (-0.136, 1.213), (0.09, 1.244), (0.317, 1.228), (0.543, 1.188), (0.769, 1.108),
          (0.89, 1.030), (0.965, 0.945), (1.005, 0.870), (1.03, 0.84))
bas = _c((-1.12, 0.420), (-1.018, 0.465), (-0.94, 0.485), (-0.86, 0.502), (-0.679, 0.567), (-0.543, 0.585), (-0.362, 0.578), (-0.136, 0.562), (0.09, 0.555), (0.317, 0.580), (0.543, 0.625), (0.724, 0.668),
         (0.86, 0.722), (0.94, 0.765), (0.99, 0.800), (1.03, 0.82))
large = _c((-1.12, 0.040), (-1.018, 0.050), (-0.94, 0.058), (-0.86, 0.080), (-0.747, 0.118), (-0.588, 0.175), (-0.362, 0.245), (-0.136, 0.288), (0.09, 0.300), (0.317, 0.288), (0.543, 0.252), (0.769, 0.198),
           (0.89, 0.152), (0.965, 0.100), (1.005, 0.050), (1.03, 0.040))
milieu = _c((-1.12, 0.450), (-1.018, 0.530), (-0.94, 0.600), (-0.86, 0.660), (-0.747, 0.735), (-0.588, 0.800), (-0.362, 0.855), (-0.136, 0.880), (0.09, 0.885), (0.317, 0.880), (0.543, 0.870), (0.769, 0.862),
            (0.965, 0.850), (1.03, 0.830))

# Taches, dessinées de côté : (y, z)
TACHE = [(0.432, 0.978), (0.455, 1.008), (0.500, 1.026), (0.580, 1.034), (0.660, 1.030), (0.715, 1.000), (0.750, 0.962), (0.754, 0.945), (0.690, 0.930), (0.615, 0.910), (0.530, 0.922), (0.462, 0.950)]
FLANC = [(-0.712, 0.602), (-0.705, 0.650), (-0.630, 0.715), (-0.520, 0.780), (-0.465, 0.822), (-0.405, 0.815), (-0.320, 0.715), (-0.240, 0.612), (-0.300, 0.596), (-0.375, 0.602), (-0.450, 0.638), (-0.560, 0.638),
         (-0.660, 0.603)]
JOUE = [(0.365, 0.628), (0.372, 0.655), (0.387, 0.685), (0.415, 0.735), (0.450, 0.768), (0.520, 0.793), (0.600, 0.822), (0.665, 0.850), (0.708, 0.866), (0.735, 0.850), (0.705, 0.805), (0.620, 0.760), (0.520, 0.680), (0.430, 0.615)]
# Sur la peau elle-même, le blanc s'arrête sous les plaques : ventre et gorge
VENTRE = [(-0.62, 0.45), (-0.56, 0.578), (-0.40, 0.588), (-0.12, 0.594), (0.10, 0.590), (0.260, 0.605), (0.330, 0.632), (0.385, 0.670), (0.450, 0.750), (0.600, 0.808), (0.700, 0.846), (0.745, 0.832), (1.10, 0.800), (1.10, 0.40), (-0.62, 0.40)]
SELLE_P = [(-0.480, 1.095), (-0.440, 1.040), (-0.355, 1.066), (-0.315, 1.018), (-0.262, 0.985), (-0.222, 0.990), (-0.246, 1.070), (-0.225, 1.130), (-0.190, 1.165), (-0.190, 1.30), (-0.48, 1.30)]


TACHE = [(0.612 + (y - 0.595) * 0.90, 0.968 + (z - 0.970) * 0.90) for y, z in TACHE]
_CF = np.mean(FLANC, axis=0)
COEUR = [tuple(_CF + (np.array(q) - _CF) * 0.86) for q in FLANC]      # le même blanc sous la plaque : une facette qui perce ne se voit pas


def _dans(poly, y, z):
    d = False
    for (a, b), (c, e) in zip(poly, poly[1:] + poly[:1]):
        if (b > z) != (e > z) and y < (c - a) * (z - b) / (e - b) + a:
            d = not d
    return d


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(21 * p[1] + 14 * p[2] + a) * math.cos(17 * p[2] - 15 * x + 2.1 * a) + math.sin(37 * p[1] - 29 * p[2] + 3.3 * a + 21 * x))


def zone(p, n=None):
    y, z = p[1], p[2]
    if _dans(COEUR, y, z) or _dans(VENTRE, y, z):
        return "blanc"
    if _dans(SELLE_P, y, z) and abs(p[0]) > 0.012:
        return "selle"
    return "dos" if z > milieu(y) + (0.60 + 0.05 * math.sin(9 * y)) * (haut(y) - milieu(y)) else "noir"


def robe(p, n=None):
    k = zone(p)
    if k == "blanc":
        return mix(BLANC, BLANC_O, 0.8 * pas(0.80, 0.60, p[2]) + 0.12 * _al(p, 6))
    if k == "selle":
        return mix(SELLE, BLANC, 0.5 + 0.4 * _al(p, 2))
    return mix(DOS, GRIS, 0.35 + 0.3 * _al(p, 3)) if k == "dos" else mix(SOMBRE, GRIS, 0.35 + 0.5 * _al(p, 3))


# ----------------------------------------------------------------------------- tronc et cou
def tronc(y0, y1, a, b, **kw):
    return fuseau(haut, bas, large, milieu, y0, y1, _c((y0 - 0.1, 0.90), (y0, 0.91), (a, 1.0), (b, 1.0), (y1, 0.93), (y1 + 0.1, 0.92)), carre=2.1, **kw)


def _blanc(p):
    return mix(BLANC, BLANC_O, 0.8 * pas(0.80, 0.60, p.z) + 0.12 * _al(p, 6))


def corps():
    v = tronc(-0.72, 0.330, -0.660, 0.265)
    m = filets(taille(v, 92, 0.0120, robe, zone, nuance=0.16, compact=0.08, doux=0.3, tol=0.10))
    m.add(tache(fuseau(haut, bas, large, milieu, -0.90, 0.330, carre=2.1), FLANC, _blanc, haut=0.0110, pas_=0.085).both())
    return m


def cou():
    return filets(taille(tronc(0.155, 0.460, 0.265, 0.390), 40, 0.0110, robe, zone, nuance=0.16, compact=0.08, doux=0.3, tol=0.10))


# ----------------------------------------------------------------------------- tête
_sup = _c((0.10, 0.45), (0.30, 0.50), (0.655, 0.60), (0.690, 0.838), (0.740, 0.834), (0.86, 0.820), (0.97, 0.803), (1.10, 0.790))
_inf = _c((0.40, 0.860), (0.690, 0.836), (0.740, 0.831), (0.86, 0.815), (0.97, 0.797), (1.10, 0.790))
_NEZ = ((0, 1), (0.12, 0.150), (0.06, 0.105), (0.018, 0.055), (0, 0.0))
_cache = {}


def _plein():
    if "v" not in _cache:
        _cache["v"] = fuseau(haut, bas, large, milieu, 0.20, 1.012, carre=2.1)
    return _cache["v"]


def crane():
    # Col fuselé derrière la tête, noyé dans le tronc : elle s'emmanche ainsi sur un cou plus mince.
    v = fuseau(col_de_nuque(haut, (0.39, 0), (0.31, 1.150), (0.20, 1.035), (0.09, 0.950)), col_de_nuque(bas, (0.39, 0), (0.31, 0.598), (0.20, 0.610), (0.09, 0.630)),
               col_de_nuque(large, (0.39, 0), (0.31, 0.252), (0.20, 0.205), (0.09, 0.170)), col_de_nuque(milieu, (0.39, 0), (0.31, 0.865), (0.20, 0.820), (0.09, 0.790)), 0.090, 1.012, _c((0.0, 1.0), (0.975, 1.0), (1.012, 0.80), (1.2, 0.8)), carre=2.1, k_bout=0.03)
    sup = np.vectorize(_sup)
    v.tranche(lambda p: p[..., 2] - sup(np.clip(p[..., 1], 0.12, 1.02)), k=0.004)
    v.cut_ell((0.0, 0.82, 0.815), (0.105, 0.125, 0.040), k=0.012)
    return v


def _zone_t(p, n):
    if p.y > 0.72 and n.z < 0.2 and p.z < _sup(p.y) + 0.06 and (_plein().d(np.array([tuple(p)]))[0] < -0.006 or p.z < _sup(p.y) + 0.002):
        return "gueule"
    k = zone(p, n)
    return "noir" if k == "blanc" and p.y > 0.735 and p.z < 0.90 else k          # la lèvre du haut est noire


def tete():
    v = crane()

    def peau(p, n):
        k = _zone_t(p, n)
        return GUEULE if k == "gueule" else mix(SOMBRE, GRIS, 0.35 + 0.5 * _al(p, 3)) if k == "noir" else robe(p, n)
    m = filets(taille(v, 96, 0.0080, peau, _zone_t, nuance=0.14, compact=0.08, doux=0.3, tol=0.07))
    d, P = arcade(v, 0.985, _sup, 0.005, 7, y0=0.715, nez=_NEZ)
    g = Geo()
    for i, (p, s) in enumerate(d):
        q = p * np.array((0.80, 1, 1)) - (0, 0.034, 0)
        g.add(dent(q + (0, 0, 0.012), q - (0, 0.006, 0.028), 0.017, s, mix(DENT, GENCIVE, 0.2), DENT, epais=1.0))
    m.add(g.both())
    # évent, derrière le melon
    e = [tuple(v.poser((0.026 * math.cos(t), 0.600 + 0.016 * math.sin(t), 1.12))[0]) for t in np.linspace(0, math.pi, 5)]
    m.add(lisere(e, [0.001, 0.002, 0.003, 0.002, 0.001], NOIR, n=4))
    m.add(tache(v, TACHE, lambda p: mix(BLANC, BLANC_O, 0.5 * pas(0.98, 0.93, p.z)), haut=0.0065, pas_=0.075).both())
    m.add(tache(_plein(), JOUE, lambda p: mix(_blanc(p), BLANC_O, 0.5), haut=0.0090, pas_=0.085).both())
    m.add(teinter(masse((0, 0.715, 0.830), (0.145, 0.055, 0.045)), GUEULE))
    return m


def bouche():
    w = _c((0.50, 0.225), (0.62, 0.228), (0.70, 0.212), (0.78, 0.186), (0.86, 0.150), (0.93, 0.105), (0.97, 0.055), (0.985, 0.020), (1.1, 0.020))
    b = _c((0.50, 0.632), (0.60, 0.640), (0.72, 0.665), (0.86, 0.718), (0.93, 0.755), (0.975, 0.785), (1.1, 0.79))
    v = fuseau(lambda y: 0.87, b, w, lambda y: 0.825, 0.560, 0.985, _c((0.45, 0.88), (0.56, 0.92), (0.645, 1.0), (0.72, 1.01), (1.2, 1.0)), carre=2.4)
    inf = np.vectorize(_inf)
    v.tranche(lambda p: inf(np.clip(p[..., 1], 0.5, 1.0)) - p[..., 2], k=0.004)
    v.cut_ell((0, 0.80, 0.822), (0.105, 0.120, 0.030), k=0.010)
    zone_b = lambda p, n: "gueule" if n.z > 0.4 else "peau"
    m = filets(taille(v, 40, 0.0085, lambda p, n: GUEULE if n.z > 0.4 else mix(BLANC, BLANC_O, 0.75 * pas(0.80, 0.66, p.z) + 0.1 * _al(p, 6)), zone_b, nuance=0.07, compact=0.10, doux=0.3))
    d, P = arcade(v, 0.968, _inf, -0.005, 7, y0=0.715, nez=_NEZ)
    g = Geo()
    for i, (p, s) in enumerate(d):
        q = p * np.array((0.74, 1, 1)) - (0, 0.040, 0)
        g.add(dent(q - (0, 0, 0.012), q + (0, -0.006, 0.024), 0.017, s, mix(DENT, GENCIVE, 0.2), DENT, epais=1.0))
    g.add(lisere([tuple(q * np.array((0.985, 1, 1)) - (0, 0.002, 0.001)) for q in P[::7]] + [tuple(P[-1] - (0, 0.002, 0.001))], 0.0040, mix(GENCIVE, NOIR, 0.55), n=3))
    m.add(g.both())
    m.add(teinter(masse((0, 0.800, 0.812), (0.090, 0.120, 0.024)), GENCIVE))
    return m


def yeux():
    """Petit œil noir, presque perdu dans la robe : seul le bourrelet de paupière l'accroche."""
    amande = lambda a, b: [(a * math.cos(math.tau * j / 10), b * math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0165, amande(0.0235, 0.0205), amande(0.0150, 0.0130), srgb("#241f1d"), srgb("#161312"), srgb("#393940"), prof=0.0050, pupille=20, cote=12)


# ----------------------------------------------------------------------------- nageoires
def _peau_n(p, n, u, v):
    return mix(mix(SOMBRE, GRIS, 0.5 + 0.5 * _al(p, 5)), DOS, 0.45 * max(0.0, n.z)) if n.z > -0.2 and 0.08 < u else SOMBRE


PECTO = [((0.200, 0.430, 0.760), (0.200, 0.170, 0.760), 0.120), ((0.330, 0.415, 0.625), (0.320, 0.110, 0.640), 0.095), ((0.460, 0.360, 0.485), (0.450, 0.040, 0.500), 0.070),
         ((0.555, 0.265, 0.375), (0.545, 0.000, 0.385), 0.044), ((0.600, 0.170, 0.310), (0.590, 0.010, 0.315), 0.022), ((0.615, 0.105, 0.280), (0.610, 0.045, 0.282), 0.008)]


def avant():
    return voile(rentre(entre(PECTO, 0, 0.55), True, k=0.012), 5, _peau_n, graine=4), voile(rentre(entre(PECTO, 0.45, 1.0), k=0.012), 5, _peau_n, graine=9)


def dos():
    s = [((0, 0.170, 1.190), (0, -0.270, 1.105), 0.090), ((0, 0.085, 1.270), (0, -0.212, 1.215), 0.074), ((0, 0.040, 1.370), (0, -0.206, 1.330), 0.056), ((0, -0.020, 1.470), (0, -0.206, 1.435), 0.040),
         ((0, -0.095, 1.552), (0, -0.220, 1.525), 0.026), ((0, -0.170, 1.600), (0, -0.236, 1.582), 0.014), ((0, -0.220, 1.614), (0, -0.240, 1.608), 0.004)]
    return voile(s, 7, lambda p, n, u, v: mix(mix(SOMBRE, GRIS, 0.5 + 0.5 * _al(p, 5)), DOS, 0.7 * pas(0.25, 0.08, u)), graine=6)


def queue():
    def tr(y0, y1, a, b, k):
        return filets(taille(tronc(y0, y1, a, b), k, 0.0090, robe, zone, nuance=0.16, compact=0.08, doux=0.3, tol=0.10))
    s1 = tr(-0.790, -0.590, -0.745, -0.660, 22)
    s2 = tr(-0.865, -0.695, -0.820, -0.745, 14)
    s3 = filets(taille(fuseau(haut, bas, large, milieu, -1.040, -0.770, _c((-1.12, 0.60), (-1.040, 0.75), (-0.98, 1.0), (-0.82, 1.0), (-0.77, 0.92), (-0.6, 0.9)), carre=2.1), 20, 0.0080, robe, zone, nuance=0.16,
                       compact=0.08, doux=0.3))
    # caudale à plat, d'un bout à l'autre ; les pointes retombent
    demi = [((0.0, -0.930, 0.565), (0.0, -1.062, 0.400), 0.050), ((0.075, -0.938, 0.555), (0.060, -1.088, 0.375), 0.044), ((0.180, -0.970, 0.515), (0.170, -1.092, 0.350), 0.032),
            ((0.290, -1.022, 0.440), (0.280, -1.098, 0.305), 0.020), ((0.375, -1.075, 0.330), (0.368, -1.112, 0.250), 0.010), ((0.395, -1.105, 0.195), (0.393, -1.111, 0.188), 0.003)]
    m = lambda q: (-q[0], q[1], q[2])
    toute = [(m(a), m(b), e) for a, b, e in demi[:0:-1]] + demi

    def peau(p, n, u, v):
        if abs(p[0]) < 0.07 and n.z < 0 and u > 0.35:
            return BLANC_O
        return _peau_n(p, n, u, v)
    s3.add(voile(toute, 12, peau, graine=7, desordre=0.07))
    return s1, s2, s3


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=20, roll=2)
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
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
