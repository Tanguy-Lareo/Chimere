"""Dromadaire : modèle définitif, d'après l'artwork 18 (en haut à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (200 px par mètre) : sommet de la bosse 2,07 m, garrot 1,83, croupe 1,70, ventre 1,05, poitrail y = 0,73,
fesse y = -0,65, creux de l'encolure (0,97 ; 1,46), œil (1,45 ; 1,97), bout du nez y = 1,84, genou 0,66, jarret 0,64.
"""
import math

import numpy as np

from atelier import *

A = "dromadaire"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#17110d")
SABLE = srgb("#bf9266")       # flanc
SABLE_C = srgb("#d0a67c")     # dos, garrot : plans éclairés
SABLE_S = srgb("#976c48")     # bas du flanc
OMBRE = srgb("#64432a")       # ventre, plis
BOSSE = srgb("#a67a50")
BOSSE_S = srgb("#7d5535")
CREME = srgb("#dbc3a0")       # bas des membres, genoux
DORE = srgb("#c9a274")        # pieds, canons arrière
NEZ = srgb("#ccb08d")         # chanfrein
LEVRE = srgb("#a58c6b")
CALE = srgb("#74553a")        # callosités
CALE_S = srgb("#4f3825")
CRIN = srgb("#96693f")        # mèches du cou, dans l'ombre
CRIN_C = srgb("#c89868")
TOUPET = srgb("#5f4029")
ONGLE = srgb("#5f5049")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.155, -0.460, 1.280), (0.155, -0.365, 0.930), (0.155, -0.590, 0.215)     # genou au ras de la chair : plus en avant, le congé de soudure grossit et écrase le jarret
EPAULE, COUDE, POIGNET = (0.155, 0.480, 1.300), (0.155, 0.370, 0.800), (0.155, 0.440, 0.215)
COU, TETE, QUEUE, CORPS = (0, 0.660, 1.450), (0, 1.300, 1.870), (0, -0.660, 1.470), (0, 0, 1.36)
Q2, Q3 = (0, -0.815, 1.240), (0, -0.865, 1.020)
DOS = (0, 0.08, 1.720)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(9 * p.y + 7 * p.z + a) * math.cos(8 * p.z - 7 * x + 2.1 * a) + math.sin(17 * p.y - 14 * p.z + 3.3 * a + 9 * x))


ventre = courbe([(-0.65, 1.20), (-0.35, 1.25), (-0.10, 1.10), (0.15, 1.045), (0.45, 1.07), (0.70, 1.16), (0.90, 1.12), (1.10, 1.14), (1.30, 1.26)])


def robe(p, n=None):
    """Sable : clair sur le dos et le garrot, brun vers le ventre ; plus chaud sur la croupe."""
    c = mix(mix(SABLE, SABLE_S, 0.12 + 0.35 * _al(p, 2)), SABLE_C, 0.60 * pas(1.45, 1.72, p.z))
    v = float(ventre(p.y))
    c = mix(c, SABLE_S, 0.80 * pas(v + 0.30, v + 0.08, p.z))
    return mix(c, OMBRE, 0.55 * pas(v + 0.12, v - 0.02, p.z) * pas(0.16, 0.06, abs(p.x) - 0.10))


def plans(p, n):
    """Robe d'un grand plan : la peinture accentue ce que fait la lumière, comme sur l'artwork."""
    return mix(mix(robe(p), OMBRE, 0.36 * pas(0.10, -0.75, n.z)), SABLE_C, 0.42 * pas(0.10, 0.80, n.z))


def haut_(p, n):
    """Haut des membres : la robe, sans l'ombre du ventre."""
    c = mix(mix(SABLE, SABLE_S, 0.35 + 0.30 * _al(p, 2)), DORE, 0.40 * pas(1.10, 0.86, p.z))
    c = mix(plans(p, n), c, pas(1.24, 1.06, p.z))
    return mix(c, OMBRE, 0.25 * pas(0.10, -0.75, n.z))


def membre(p, n):
    """Du sable au crème en descendant ; derrière, plus doré."""
    bas_ = DORE if p.y < 0 else CREME
    c = mix(bas_, mix(DORE, SABLE, 0.4), 0.22 + 0.30 * _al(p, 5))
    c = mix(c, SABLE_S, 0.30 * pas(0.1, -0.7, n.z) + 0.16 * pas(0.10, 0.03, p.z))
    return mix(c, haut_(p, n), pas(0.68, 0.94, p.z + 0.03 * _al(p, 7)))


def _cale(p, c, n, ry, rz):
    """Champ d'une callosité : positif dedans. c : centre, n : direction de la peau à cet endroit."""
    d = Vector((p.x - c[0], p.y - c[1], p.z - c[2]))
    h = d.x * n[1] - d.y * n[0]
    if d.x * n[0] + d.y * n[1] < -0.045:
        return -0.01
    return 0.045 * (1 - math.hypot(h / ry, (d.z + 0.25 * abs(h)) / rz))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.chain([((0, 0.46, 1.420), 0.295), ((0, 0.12, 1.385), 0.320), ((0, -0.22, 1.470), 0.255), ((0, -0.45, 1.470), 0.185)], k=0, sx=0.93)   # cage, ventre qui remonte
    v.chain([((0, 0.58, 1.700), 0.105), ((0, 0.36, 1.725), 0.110), ((0, 0.05, 1.680), 0.110), ((0, -0.24, 1.630), 0.110), ((0, -0.42, 1.570), 0.110),
             ((0, -0.56, 1.455), 0.095), ((0, -0.63, 1.380), 0.080)], k=0.06)                                # garrot, dos, croupe avalée
    v.ell((0.075, 0.640, 1.330), (0.125, 0.125, 0.210), k=0.04, pitch=-10)                                   # poitrail
    v.ell((0.165, 0.530, 1.500), (0.112, 0.160, 0.290), k=0.014, pitch=-12)                                  # épaule
    v.ell((0.185, 0.470, 1.250), (0.098, 0.145, 0.150), k=0.012, pitch=-8)                                   # triceps
    v.ell((0.120, -0.430, 1.440), (0.145, 0.215, 0.205), k=0.025, pitch=36)                                  # croupe
    v.ell((0.155, -0.485, 1.270), (0.115, 0.190, 0.220), k=0.025)                                            # cuisse
    v.ell((0.110, -0.570, 1.265), (0.095, 0.090, 0.180), k=0.03)                                             # fesse
    v.ell((0.165, -0.270, 1.565), (0.050, 0.065, 0.050), k=0.045)                                            # pointe de hanche
    v.ell((0, 0.470, 1.110), (0.095, 0.120, 0.045), k=0.04)                                                  # callosité du sternum
    v.cut_ell((0.325, -0.225, 1.330), (0.145, 0.046, 0.280), k=0.022, pitch=-8)                              # creux du flanc
    v.cut_chain([((0.315, 0.310, 1.580), 0.048), ((0.325, 0.290, 1.230), 0.060)], k=0.025)                   # derrière l'épaule
    v.cut_chain([((0.255, 0.735, 1.600), 0.040), ((0.270, 0.690, 1.280), 0.048)], k=0.028)                   # entre épaule et encolure
    return v


def corps():
    return fini(tronc(), 340, 0.0160, plans, doux=0.8, regul=0.0, nuance=0.24)


# ----------------------------------------------------------------------------- bosse
def _bosse():
    v = Volume()
    v.ell((0, 0.070, 1.645), (0.168, 0.405, 0.150), k=0)                                                     # jupe noyée dans l'échine
    v.ell((0, 0.075, 1.780), (0.160, 0.335, 0.180), k=0.06)
    v.ell((0, 0.110, 1.920), (0.095, 0.150, 0.150), k=0.09)
    return v


def dos():
    """La bosse : des plans raides, et des mèches sombres couchées sur la crête."""
    v = _bosse()

    def face(p, n):
        c = mix(robe(p), mix(BOSSE, BOSSE_S, 0.25 + 0.45 * _al(p, 4)), pas(1.72, 1.86, p.z))
        return mix(c, SABLE_C, 0.35 * pas(0.35, 0.95, n.z) * pas(2.02, 1.90, p.z))
    m = fini(v, 170, 0.0130, face, doux=0.7, regul=0.0, nuance=0.22)
    rng = np.random.default_rng(5)
    # de la crête vers l'arrière et vers l'avant, sur trois files
    for y0, z0, sens, L, k in ((0.150, 2.075, 1, 0.200, 0), (0.060, 2.080, -1, 0.220, 0), (-0.060, 2.000, -1, 0.200, 1), (-0.150, 1.920, -1, 0.190, 2), (0.235, 2.010, 1, 0.170, 1)):
        for x, dx in ((0.0, 0.0), (0.045, 0.055), (-0.045, -0.055)):
            a = (x, y0 + rng.uniform(-0.02, 0.02), z0 - 0.02 - abs(x) * 0.5)
            b = (x + dx, y0 + sens * L * 0.75, z0 - L * (0.75 if x else 0.55))
            m.add(crin(drape(v, a, b, 0.016, 0.004), 0.085 * (1 + rng.uniform(-0.12, 0.12)), (BOSSE_S, mix(BOSSE, BOSSE_S, 0.25 + 0.3 * rng.random())), v, epais=0.16))
    return m


# ----------------------------------------------------------------------------- cou
AXE = [((0, 1.335, 1.890), 0.104), ((0, 1.342, 1.790), 0.118), ((0, 1.312, 1.650), 0.124), ((0, 1.235, 1.490), 0.132), ((0, 1.115, 1.360), 0.145),
       ((0, 0.965, 1.300), 0.166), ((0, 0.800, 1.345), 0.212), ((0, 0.600, 1.440), 0.250)]


def encolure():
    v = Volume()
    v.chain(AXE, k=0, sx=0.82)
    v.chain([((0.060, 1.300, 1.760), 0.055), ((0.066, 1.240, 1.560), 0.056), ((0.085, 1.090, 1.390), 0.066), ((0.120, 0.880, 1.390), 0.085)], k=0.025)   # muscle latéral
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = encolure()
        _tout.ajoute(tronc(), 0.03)
    return _tout


def _axe(u):
    """Centre, rayon et direction de l'axe du cou ; u de 0 (nuque) à 1 (poitrail)."""
    P, R = [np.array(q[0]) for q in AXE], [q[1] for q in AXE]
    s = np.concatenate([[0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(P, P[1:])])])
    s /= s[-1]
    en = lambda t: np.array([np.interp(t, s, [q[k] for q in P]) for k in range(3)])
    d = en(min(1, u + 0.05)) - en(max(0, u - 0.05))
    return en(u), float(np.interp(u, s, R)), d / np.linalg.norm(d)


def cou():
    m = fini(encolure(), 240, 0.0125, lambda p, n: mix(plans(p, n), mix(CRIN, OMBRE, 0.35), 0.75 * pas(1.24, 1.36, p.y - 0.25 * (p.z - 1.5))), doux=0.8, regul=0.0, nuance=0.20)
    v, rng = ensemble(), np.random.default_rng(8)
    # (place sur l'axe, angles depuis la gorge, longueur, largeur, ton) : du bas vers le haut, chaque rang recouvre le précédent
    for u, angles, L, W, t in ((0.62, (0,), 0.190, 0.140, 0.35), (0.545, (24, -24), 0.210, 0.150, 0.3), (0.47, (0, 48, -48), 0.220, 0.150, 0.2),
                               (0.39, (25, -25), 0.240, 0.155, 0.2), (0.31, (0, 50, -50, 172, -172), 0.240, 0.150, 0.3),
                               (0.225, (26, -26, 76, -76, 180, 142, -142), 0.240, 0.155, 0.55), (0.14, (0, 50, -50, 165, -165), 0.240, 0.155, 0.75), (0.05, (30, -30, 76, -76, 122, -122, 180), 0.230, 0.160, 1.0)):
        for a in angles:
            c, r, d = _axe(max(0.0, u + rng.uniform(-0.025, 0.025)))
            av = np.cross([1.0, 0, 0], d)                                     # vers la gorge
            av = av if av[1] * 0.6 - av[2] > 0 else -av
            a = math.radians(a + rng.uniform(-6, 6))
            hors = math.sin(a) * np.array([1.0, 0, 0]) + math.cos(a) * av
            p0 = c + hors * r
            l = L * (1 + rng.uniform(-0.18, 0.15)) * (0.75 if abs(a) > 2.2 else 1.0)
            bas_ = pas(0.45, 0.65, u)                                         # sous l'encolure, la mèche file vers le poitrail et pend
            p1 = p0 + ((0.50 + 0.35 * bas_) * d + np.array([0, 0.0, -0.50 + 0.25 * bas_]) + 0.05 * hors) * l
            q = min(1.0, max(0.0, t + rng.uniform(-0.18, 0.25)))
            col = mix(CRIN, CRIN_C, q)
            m.add(crin(drape(v, p0, p1, 0.050 + 0.022 * pas(0.9, 0.3, abs(a)) * (1 - bas_), -0.004), W * (1 + rng.uniform(-0.12, 0.12)), (mix(col, OMBRE, 0.65), mix(col, SABLE_C, 0.20)), v, epais=0.20, deux_tons=0.18, forme=((0.0, 0.35, 0.4), (0.42, 1.0, 1.0), (0.72, 0.72, 0.9))))
    return m


# ----------------------------------------------------------------------------- tête
def H(t, d, x=0.0):
    """Repère de la tête : t depuis la nuque vers le nez, d au-dessus de la ligne de l'œil."""
    return (x, 1.215 + t, 1.970 + d + _monte(t))


def _monte(t):
    """Le museau se relève un peu : port de tête hautain."""
    return 0.075 * (np.sqrt((t - 0.18) ** 2 + 0.0016) + (t - 0.18)) / 2


def td(p):
    return p[1] - 1.215, p[2] - 1.970 - float(_monte(p[1] - 1.215))


OEIL, OREILLE, MACHOIRE = H(0.244, 0.000, 0.094), H(0.075, 0.030, 0.080), H(0.130, -0.085)
_lev = courbe([(0.0, -0.40), (0.350, -0.28), (0.402, -0.082), (0.415, -0.0700), (0.460, -0.0860), (0.510, -0.1000), (0.590, -0.1100), (0.680, -0.1080)])
_lej = courbe([(0.0, 0.02), (0.350, -0.040), (0.402, -0.066), (0.415, -0.0700), (0.460, -0.0860), (0.510, -0.1000), (0.590, -0.1100), (0.680, -0.1080)])


def _dl(p, f):
    p = np.asarray(p, float)
    return p[..., 2] - 1.970 - _monte(p[..., 1] - 1.215) - f(p[..., 1] - 1.215)


def crane():
    v = Volume()
    v.ell(H(0.095, 0.005), (0.084, 0.095, 0.098), k=0)                                                       # nuque
    v.ell(H(0.175, 0.026), (0.088, 0.120, 0.086), k=0.03)                                                    # crâne bombé
    v.chain([(H(0.230, 0.022), 0.076), (H(0.350, 0.014), 0.060), (H(0.470, 0.018), 0.055), (H(0.555, 0.002), 0.050)], k=0.03)         # chanfrein droit
    v.chain([(H(0.210, -0.050, 0.020), 0.078), (H(0.350, -0.052, 0.016), 0.058), (H(0.490, -0.052, 0.020), 0.054), (H(0.578, -0.062, 0.018), 0.050)], k=0.03)   # joue, babine
    v.ell(H(0.160, -0.100, 0.040), (0.056, 0.112, 0.126), k=0.016, pitch=-12)                                # ganache
    v.chain([(H(0.190, -0.140, 0.030), 0.058), (H(0.350, -0.108, 0.022), 0.040)], k=0.03)
    v.chain([(H(0.150, 0.040, 0.070), 0.024), (H(0.225, 0.054, 0.096), 0.027), (H(0.310, 0.030, 0.076), 0.019)], k=0.014)              # lourde arcade
    v.chain([(H(0.170, -0.046, 0.090), 0.021), (H(0.265, -0.058, 0.084), 0.022), (H(0.390, -0.050, 0.056), 0.015)], k=0.016)          # pommette
    v.chain([(H(0.478, 0.044, 0.044), 0.014), (H(0.535, 0.032, 0.046), 0.015), (H(0.590, 0.006, 0.036), 0.014)], k=0.010)             # aile du naseau
    v.cut_ell(H(0.244, 0.002, 0.120), (0.030, 0.052, 0.032), k=0.010)                                        # orbite
    v.cut_chain([(H(0.330, 0.000, 0.084), 0.018), (H(0.450, -0.010, 0.072), 0.013)], k=0.03)                 # creux du chanfrein
    v.cut_chain([(H(0.484, 0.026, 0.068), 0.0095), (H(0.535, 0.012, 0.066), 0.0120), (H(0.584, -0.012, 0.050), 0.0090)], k=0.005)     # naseau en fente
    v.cut_chain([(H(0.618, 0.010), 0.008), (H(0.640, -0.050), 0.012), (H(0.636, -0.115), 0.013)], k=0.006)   # lèvre fendue
    v.tranche(lambda p: _dl(p, _lev), k=0.004)
    v.plane(H(0.020, 0.0), (0, -1, 0.05), k=0.02)
    return v


def _fente(p):
    """Distance au creux du naseau, positive dedans."""
    t, d = td(p)
    if p.x < 0.030 or not 0.44 < t < 0.63:
        return -0.01
    m = 0.026 + (t - 0.484) * -0.38
    return 0.0125 * min(1.0, 8 * (t - 0.470), 8 * (0.602 - t)) - abs(d - m)


def tete():
    levre = lambda p: _dl(np.asarray(p, float)[None], _lev)[0]

    def cerne(p):
        t, d = td(p)
        return 0.050 * (1 - math.hypot((t - 0.246) / 0.072, (d + 0.002) / 0.043)) if p.x > 0.05 else -0.01

    def face(p, n):
        t, d = td(p)
        if (levre(p) < 0.0055 and t > 0.405) or _fente(p) > 0:
            return NOIR
        if cerne(p) > 0:
            return mix(SABLE_S, CALE_S, 0.12)
        c = mix(mix(SABLE, SABLE_S, 0.10 + 0.40 * _al(p, 6)), SABLE_C, 0.55 * pas(0.10, 0.90, n.z))
        c = mix(c, NEZ, 0.85 * pas(0.30, 0.44, t))
        c = mix(c, LEVRE, 0.75 * pas(0.47, 0.58, t - 0.5 * d) * pas(0.6, -0.1, n.z))
        return mix(c, OMBRE, 0.35 * pas(-0.12, -0.22, d))
    m = fini(crane(), 540, 0.0066, face, doux=0.5, nuance=0.13, regul=0.10,
             limites=[lambda p: levre(p) - 0.0055, (cerne, 0.12, 0.018), (_fente, 0.12, 0.010)])
    # quelques mèches courtes sur le crâne, entre les oreilles
    v = crane()
    for x, t0, t1, d1 in ((0.0, 0.060, 0.190, 0.120), (0.030, 0.050, 0.160, 0.110), (-0.030, 0.050, 0.165, 0.110), (0.012, 0.030, 0.110, 0.115)):
        m.add(crin(drape(v, H(t0, 0.09, x), H(t1, d1, x * 1.6), 0.012, 0.002), 0.052, (SABLE_S, SABLE), v, epais=0.16))
    return m


def bouche():
    v = Volume()
    v.chain([(H(0.190, -0.128, 0.026), 0.052), (H(0.330, -0.106, 0.024), 0.050), (H(0.440, -0.110, 0.018), 0.044), (H(0.535, -0.126, 0.014), 0.040)], k=0)
    v.ell(H(0.540, -0.134), (0.047, 0.048, 0.038), k=0.02)                                                   # lèvre pendante
    v.tranche(lambda p: -_dl(p, _lej) - 0.003, k=0.003)
    lim = lambda p: _dl(np.asarray(p, float)[None], _lej)[0] - 0.0030 + 0.001

    def face(p, n):
        t, d = td(p)
        if lim(p) > 0:
            return NOIR
        c = mix(SABLE, SABLE_S, 0.70 + 0.3 * _al(p, 4))
        return mix(c, mix(LEVRE, NEZ, 0.45 * pas(-0.2, 0.7, n.y)), pas(0.37, 0.45, t))
    m = fini(v, 210, 0.0062, face, limites=[lim], doux=0.5, nuance=0.12)
    dents = Geo()
    for x in (0.008, 0.023):
        dents.add(griffe(H(0.552, -0.150, x), H(0.562, -0.106, x * 1.1), 0.0095, col=srgb("#a8946c"), pointe=srgb("#c9b98f"), haut=(0, 1, 0)))
    m.add(dents.both())
    return m


def yeux():
    dehors = [(0.0563, -0.0050), (0.0396, 0.0143), (0.0194, 0.0244), (-0.0035, 0.0260), (-0.0264, 0.0193), (-0.0493, 0.0050),
              (-0.0317, -0.0176), (-0.0106, -0.0269), (0.0132, -0.0277), (0.0370, -0.0202)]
    dedans = [(0.0430, -0.0050), (0.0300, 0.0070), (0.0150, 0.0135), (-0.0040, 0.0145), (-0.0220, 0.0110), (-0.0370, 0.0020),
              (-0.0255, -0.0150), (-0.0095, -0.0235), (0.0110, -0.0245), (0.0290, -0.0175)]
    return oeil_amande(0.0400, srgb("#6a4022"), srgb("#2c190e"), dehors, dedans, srgb("#1c1410"), reflet=0.17, pupille=0.58, galbe=4.5)


def oreilles():
    b, e = H(0.075, 0.030, 0.080), H(0.020, 0.128, 0.120)
    prof = [(-0.25, 0.050, 0.030, 0.007), (0.0, 0.080, 0.046, 0.009), (0.25, 0.102, 0.046, 0.009), (0.52, 0.104, 0.036, 0.009), (0.78, 0.078, 0.022, 0.008), (0.93, 0.042, 0.010, 0.006), (1.0, 0.008, 0.003, 0.002)]
    return feuille(b, e, (0.72, 0.68, -0.05), prof, mix(SABLE, SABLE_S, 0.35), mix(OMBRE, CALE_S, 0.5), SABLE_C, CALE_S)


# ----------------------------------------------------------------------------- membres
def _pied(cx, cy, tz):
    """Boulet qui s'évase, large coussin à deux doigts, un ongle sombre au bout de chacun."""
    v = Volume(sym=False)
    v.chain([((cx, cy - 0.004, tz + 0.050), 0.060), ((cx, cy, tz), 0.074), ((cx, cy + 0.020, 0.120), 0.070)], k=0, sx=0.98)
    v.ell((cx, cy - 0.010, 0.045), (0.100, 0.095, 0.058), k=0.04)                                            # talon
    for s in (1, -1):
        v.chain([((cx + 0.034 * s, cy + 0.030, 0.105), 0.056), ((cx + 0.058 * s, cy + 0.090, 0.082), 0.062), ((cx + 0.068 * s, cy + 0.138, 0.054), 0.058)], k=0.018)
    v.cut_ell((cx, cy + 0.165, 0.050), (0.013, 0.130, 0.120), k=0.016)                                       # entre les doigts
    v.plane((cx, cy, 0.0), (0, 0, -1), k=0.004)
    m = fini(v, 170, 0.0075, membre, doux=0.4, nuance=0.13)
    g = Geo()
    for s in (1, -1):
        g.add(griffe((cx + 0.070 * s, cy + 0.140, 0.052), (cx + 0.077 * s, cy + 0.236, 0.008), 0.049, plat=1.0, col=mix(ONGLE, NOIR, 0.25), pointe=mix(ONGLE, (1, 1, 1), 0.16), courbe_=0.16))
    m.add(g)
    a = math.radians(-12)                                                                                     # pointes légèrement en dehors
    m.v = [Vector((cx + (p.x - cx) * math.cos(a) - (p.y - cy) * math.sin(a), cy + (p.x - cx) * math.sin(a) + (p.y - cy) * math.cos(a), p.z)) for p in m.v]
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.014, 0.520, 1.440), (0.086, 0.140, 0.230), k=0, pitch=-12)                                  # épaule
    u.ell((x + 0.004, 0.460, 1.235), (0.080, 0.128, 0.130), k=0.02, pitch=-8)                                # triceps
    u.chain([((x, 0.460, 1.150), 0.104), ((x, 0.435, 0.980), 0.092), ((x, 0.415, 0.830), 0.076)], k=0.03, sx=0.92)      # avant-bras
    haut = fini(u, 170, 0.0125, haut_, doux=0.8, regul=0.05, nuance=0.18)
    cale = lambda p: _cale(p, (x + 0.022, 0.505, 0.638), (0.42, 0.91), 0.046, 0.054)
    b = Volume(sym=False)
    b.chain([((x, 0.428, 0.960), 0.090), ((x, 0.412, 0.820), 0.072), ((x, 0.420, 0.730), 0.070), ((x, 0.428, 0.665), 0.084), ((x, 0.426, 0.590), 0.064), ((x, 0.424, 0.480), 0.050),
             ((x, 0.428, 0.340), 0.050), ((x, 0.436, 0.215), 0.068)], k=0, sx=0.94)
    b.ell((x + 0.016, 0.478, 0.642), (0.058, 0.040, 0.064), k=0.012)                                                 # genouillère
    b.chain([((x + 0.030, 0.440, 0.930), 0.050), ((x + 0.020, 0.445, 0.760), 0.034)], k=0.014)               # extenseur
    b.chain([((x, 0.372, 0.640), 0.030), ((x, 0.382, 0.480), 0.022), ((x, 0.386, 0.300), 0.026)], k=0.018)   # tendons
    bas = fini(b, 270, 0.0088, lambda p, n: mix(CALE, CALE_S, 0.35 + 0.5 * _al(p, 9)) if cale(p) > 0 else membre(p, n), limites=[(cale, 0.12, 0.012)], doux=0.35, regul=0.2, nuance=0.13)
    return haut, bas, _pied(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.022, -0.475, 1.280), (0.094, 0.182, 0.270), k=0, pitch=4)                                   # cuisse
    u.chain([((x - 0.004, -0.370, 1.250), 0.090), ((x + 0.004, -0.385, 1.020), 0.102), ((x, -0.415, 0.930), 0.090)], k=0.04, sx=0.95)      # quadriceps, grasset
    u.chain([((x - 0.016, -0.590, 1.240), 0.082), ((x - 0.004, -0.555, 1.000), 0.086)], k=0.03)              # fesse
    u.ell((x + 0.046, -0.375, 1.000), (0.050, 0.056, 0.070), k=0.014)
    haut = fini(u, 260, 0.0125, haut_, doux=0.8, regul=0.05, nuance=0.18)
    c = Volume(sym=False)                                                                                     # callosité : plaque de corne, que la soudure ne touche pas
    c.ell((x + 0.082, -0.350, 0.992), (0.026, 0.040, 0.056), k=0, yaw=-38)
    c.cut_chain([((x + 0.115, -0.375, 1.004), 0.010), ((x + 0.105, -0.310, 0.998), 0.010)], k=0.008)
    haut.add(fini(c, 44, 0.0055, lambda p, n: mix(CALE, CALE_S, 0.75 * pas(0.35, -0.5, n.z)), doux=0.3, nuance=0.16, mat=DUR))
    b = Volume(sym=False)
    b.chain([((x, -0.425, 0.985), 0.112), ((x, -0.480, 0.860), 0.096), ((x, -0.540, 0.750), 0.076), ((x, -0.590, 0.640), 0.068), ((x, -0.590, 0.540), 0.054), ((x, -0.582, 0.400), 0.047),
             ((x, -0.582, 0.300), 0.050), ((x, -0.588, 0.215), 0.068)], k=0, sx=0.90)
    b.chain([((x, -0.540, 0.930), 0.056), ((x, -0.625, 0.760), 0.034), ((x, -0.660, 0.665), 0.032)], k=0.022)   # corde du jarret
    b.chain([((x, -0.650, 0.650), 0.030), ((x, -0.632, 0.480), 0.022), ((x, -0.628, 0.290), 0.026)], k=0.018)   # tendon
    bas = fini(b, 270, 0.0095, membre, doux=0.35, regul=0.2, nuance=0.13)
    return haut, bas, _pied(x, CHEVILLE[1], CHEVILLE[2])


# ----------------------------------------------------------------------------- queue
def queue():
    """Queue mince qui pend, bordée de mèches couchées, terminée par un toupet sombre."""
    axe = [((0, -0.610, 1.500), 0.060), ((0, -0.735, 1.390), 0.046), ((0, -0.815, 1.240), 0.036), ((0, -0.850, 1.120), 0.031), ((0, -0.865, 1.010), 0.030), ((0, -0.868, 0.900), 0.022)]
    segs = []
    for a, b, tris in ((0, 2, 60), (2, 4, 40), (4, 5, 24)):
        s = Volume()
        s.chain(axe[a:b + 1], k=0)
        segs.append(fini(s, tris, 0.0085, lambda p, n: mix(TOUPET, SABLE_S, pas(1.10, 1.35, p.z)), doux=0.4))
    rng = np.random.default_rng(3)
    zs, ys = [q[0][2] for q in axe][::-1], [q[0][1] for q in axe][::-1]
    for z, n, L, W, t, i in ((0.930, 5, 0.150, 0.060, 0.0, 2), (0.990, 6, 0.180, 0.066, 0.1, 2), (1.060, 6, 0.170, 0.066, 0.25, 1), (1.150, 4, 0.150, 0.060, 0.5, 1), (1.250, 4, 0.150, 0.060, 0.7, 0), (1.350, 3, 0.150, 0.062, 0.9, 0)):
        y = float(np.interp(z, zs, ys))
        for k in range(n):
            a = 2 * math.pi * (k + 0.5 * (i % 2)) / n + rng.uniform(-0.2, 0.2)
            h = np.array([math.sin(a), -math.cos(a), 0.0])
            p0, l = np.array([0, y, z]) + h * 0.022, L * (1 + rng.uniform(-0.15, 0.2))
            y1 = float(np.interp(z - l * 0.6, zs, ys))
            p1, p2 = np.array([0, y1, z - l * 0.55]) + h * 0.048, np.array([0, y1 - 0.004, z - l]) + h * (0.052 if z > 1 else 0.022)
            c = mix(TOUPET, CRIN_C, min(1, max(0, t + rng.uniform(-0.15, 0.15))))
            segs[i].add(crin([p0, p1, p2], W, (mix(c, NOIR, 0.35), c), dehors=h, epais=0.20))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=12, roll=4, pitch=-4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")], [("FootTip", (EPAULE[0], POIGNET[1] + 0.060, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.060, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        a.piece("dos", DOS, [("Dos", dos(), DOS, None)])
    return a


def pieces():
    return animal().pieces
