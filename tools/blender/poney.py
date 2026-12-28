"""Poney : modèle définitif, d'après l'artwork 18 (en bas à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (282 px par mètre) : croupe 1,20 m, creux du dos 1,15, ventre 0,60, poitrail y = 0,71, fesse y = -0,66,
œil (1,10 ; 1,24), naseau (1,28 ; 0,98), jarret 0,50, genou 0,42, boulet 0,19. La tête se décrit dans son propre repère incliné, `H`.
"""
import math

import numpy as np

from atelier import *

A = "poney"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#171210")
BAI = srgb("#a36343")         # flanc
BAI_C = srgb("#a27055")       # croupe, dos : plans éclairés
BAI_S = srgb("#824b30")       # bas du flanc, encolure
OMBRE = srgb("#5a3420")       # ventre, plis
FEU = srgb("#b97b50")         # chanfrein
CREME = srgb("#cda985")       # bande claire du nez
GRIS = srgb("#6f6054")        # bout du nez
GRIS_S = srgb("#4a3f36")      # lèvres, menton
SUIE = srgb("#383130")        # bas des membres
SUIE_S = srgb("#272120")
CRIN = srgb("#443b3a")
CRIN_C = srgb("#625654")
CRIN_S = srgb("#282223")
CORNE = srgb("#62574e")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.160, -0.42, 0.930), (0.160, -0.275, 0.662), (0.160, -0.560, 0.185)
EPAULE, COUDE, POIGNET = (0.160, 0.485, 0.900), (0.160, 0.430, 0.595), (0.160, 0.495, 0.185)     # coude bas : deux segments proches, la patte se plie assez vite sur les bosses
COU, TETE, QUEUE, CORPS = (0, 0.42, 1.00), (0, 0.930, 1.370), (0, -0.630, 1.080), (0, 0, 0.92)
Q2, Q3 = (0, -0.800, 0.870), (0, -0.892, 0.550)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(11 * p.y + 8 * p.z + a) * math.cos(9 * p.z - 8 * x + 2.1 * a) + math.sin(19 * p.y - 16 * p.z + 3.3 * a + 10 * x))


ventre = courbe([(-0.65, 0.66), (-0.35, 0.70), (-0.2, 0.68), (0.05, 0.600), (0.3, 0.62), (0.5, 0.70), (0.72, 0.82)])


def robe(p, n=None):
    """Bai : clair sur la croupe et le dos, sombre vers le ventre et l'encolure ; bas des membres noirs."""
    z, y = p.z, p.y
    c = mix(mix(BAI, BAI_S, 0.30 + 0.45 * _al(p, 2)), BAI_C, 0.60 * pas(0.98, 1.16, z) * pas(0.62, 0.30, y))
    v = float(ventre(y))
    c = mix(c, BAI_S, 0.75 * pas(v + 0.20, v + 0.05, z))
    c = mix(c, OMBRE, 0.55 * pas(v + 0.07, v - 0.03, z) * pas(0.10, 0.03, abs(p.x) - 0.10))
    c = mix(c, OMBRE, 0.70 * pas(0.50, 0.74, y + 0.5 * (z - 1.0)) * pas(0.90, 1.04, z))                      # encolure, dans l'ombre des crins
    return c


def plans(p, n):
    """Robe d'un grand plan : la peinture accentue ce que fait la lumière, comme sur l'artwork."""
    return mix(mix(robe(p), OMBRE, 0.40 * pas(0.15, -0.70, n.z)), BAI_C, 0.40 * pas(0.10, 0.80, n.z))


def membre(p, n):
    """Bas du membre : la suie monte en dents dans le bai, plus haut derrière que devant."""
    arr = p.y < 0
    lim = (0.545 - 0.45 * (p.y + 0.55) if arr else 0.500) + 0.030 * _al(p, 7)
    c = mix(mix(SUIE, SUIE_S, 0.35 + 0.5 * _al(p, 5)), SUIE_S, 0.35 * pas(0.2, -0.6, n.z))
    return mix(c, mix(plans(p, n), BAI_S, 0.25), pas(lim - 0.055, lim + 0.045, p.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.10, 0.895), (0.240, 0.44, 0.290), k=0, pitch=2)                                             # cage et ventre rond
    v.chain([((0, 0.42, 0.90), 0.215), ((0, 0.10, 0.82), 0.215), ((0, -0.22, 0.875), 0.190), ((0, -0.42, 0.96), 0.180)], k=0.05, sx=0.98)
    v.chain([((0, 0.44, 1.120), 0.080), ((0, 0.28, 1.130), 0.078), ((0, 0.0, 1.068), 0.080), ((0, -0.20, 1.098), 0.088), ((0, -0.37, 1.118), 0.095),
             ((0, -0.535, 1.030), 0.090)], k=0.06)                                                          # garrot, dos, croupe
    v.ell((0.070, 0.565, 0.850), (0.112, 0.125, 0.185), k=0.035, pitch=-14)                                  # pectoral, sillon médian
    v.ell((0.150, 0.465, 0.900), (0.100, 0.130, 0.225), k=0.012, pitch=-20)                                 # épaule
    v.ell((0.172, 0.395, 0.775), (0.094, 0.122, 0.135), k=0.012, pitch=-10)                                 # triceps
    v.ell((0.116, -0.420, 0.965), (0.146, 0.215, 0.235), k=0.022, pitch=22)                                 # croupe
    v.ell((0.146, -0.400, 0.800), (0.114, 0.165, 0.165), k=0.03, pitch=20)                                  # cuisse
    v.ell((0.110, -0.545, 0.870), (0.105, 0.130, 0.180), k=0.03, pitch=8)                                            # fesse
    v.ell((0.155, -0.235, 1.030), (0.050, 0.060, 0.045), k=0.04)                                            # pointe de hanche
    v.cut_ell((0.285, -0.180, 0.900), (0.105, 0.040, 0.230), k=0.022, pitch=-6)                               # creux du flanc
    v.cut_chain([((0.275, 0.262, 1.000), 0.045), ((0.282, 0.262, 0.760), 0.056)], k=0.022)                  # derrière l'épaule
    v.cut_chain([((0.235, 0.590, 0.960), 0.032), ((0.262, 0.545, 0.790), 0.038)], k=0.025)                  # entre épaule et poitrail
    return v


def corps():
    return fini(tronc(), 330, 0.0125, plans, doux=0.8, regul=0.0, nuance=0.27)


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.36, 0.985), 0.205), ((0, 0.52, 1.060), 0.190), ((0, 0.68, 1.175), 0.160), ((0, 0.890, 1.290), 0.120)], k=0, sx=0.80)
    v.chain([((0, 0.30, 1.130), 0.070), ((0, 0.47, 1.260), 0.075), ((0, 0.64, 1.360), 0.075), ((0, 0.92, 1.405), 0.062)], k=0.05, sx=0.85)   # chignon
    v.chain([((0.050, 0.590, 0.900), 0.110), ((0.045, 0.680, 1.035), 0.082), ((0.040, 0.800, 1.170), 0.060)], k=0.025)                      # sterno
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.02)
    return _tout


crete = courbe([(0.02, 1.155), (0.16, 1.185), (0.30, 1.205), (0.42, 1.290), (0.50, 1.345), (0.60, 1.400), (0.70, 1.435), (0.80, 1.452), (0.98, 1.462)])


def _ton(k, e):
    """Ton d'une mèche : k = 0 rang du dessous, sombre ; 2 rang du dessus, clair. e : écart de -1 à 1."""
    c = (CRIN_S, CRIN, mix(CRIN, CRIN_C, 0.6))[k]
    c = tuple(x * (1 + 0.28 * e) for x in c)
    return mix(c, NOIR, 0.45), mix(c, CRIN_C, 0.18)


def criniere(us, graine, longs=1.0, frise=0.165, haut=0.0):
    """Trois rangs de grandes mèches tombant de la crête, des deux côtés ; us : racines le long de la crête (y)."""
    v, rng = ensemble(), np.random.default_rng(graine)              # haut : décollement de plus, là où la soudure gonfle la peau
    g = Geo()
    for rang, (chute, recul, W, leve, dz) in enumerate(((0.400, 0.09, 0.135, 0.024, -0.030), (0.300, 0.10, 0.125, 0.042, -0.012), (0.190, 0.12, 0.105, 0.058, 0.004))):
        for i, u in enumerate(us):
            for s in (1, -1):
                y = u + (0.33 * rang + (0.0 if s > 0 else 0.5)) * (us[0] - us[1]) + rng.uniform(-0.010, 0.010)
                w = pas(0.45, 0.00, y)                                        # vers le garrot : mèches rejetées en arrière
                L = chute * longs * (1 - 0.30 * w) * (1 - 0.45 * pas(0.66, 0.92, y)) * (1 + rng.uniform(-0.20, 0.16))
                z = float(crete(y)) + dz
                h = haut + 0.022 * pas(0.62, 0.42, y) * (1 - w)
                a = (s * (0.012 + 0.018 * (2 - rang)), y, z)
                b = (s * (0.17 + 0.03 * w), y - recul * (0.5 + 1.6 * w) * L / 0.3 + rng.uniform(-0.035, 0.035), z - L * (1 - 0.25 * w))
                g.add(crin(drape(v, a, b, leve + h, 0.006 + 0.010 * rang + h), W * (1 + rng.uniform(-0.12, 0.15)), _ton(rang, rng.uniform(-1, 1)), v, epais=0.20))
    # crête : mèches courtes qui frisent la silhouette
    for i, u in enumerate(us):
        y = u + rng.uniform(-0.012, 0.012)
        z = float(crete(y))
        s = 1 if i % 2 else -1
        g.add(crin(drape(v, (0.004 * s, y + 0.02, z), (0.030 * s, y - frise, float(crete(y - frise))), 0.30 * frise + haut, 0.014 + haut), 0.080, _ton(2, rng.uniform(-0.4, 1)), v, epais=0.22))
    return g


def cou():
    # sous les crins, la peau est sombre : pas de bai entre deux racines
    m = fini(encolure(), 230, 0.0115, lambda p, n: CRIN_S if p.z > float(crete(p.y)) - 0.10 and p.y > 0.28 else plans(p, n), doux=0.9, regul=0.05, nuance=0.20)
    m.add(criniere([0.90 - 0.096 * i for i in range(6)], 3))
    return m


def dos():
    """Crinière du garrot : elle prolonge celle du cou et meurt en pointe sur le dos."""
    return criniere([0.370 - 0.075 * i for i in range(3)], 8, 0.95, 0.10, 0.014)


# ----------------------------------------------------------------------------- tête
PENTE = -57.0
CP, SP = math.cos(math.radians(PENTE)), -math.sin(math.radians(PENTE))
NUQUE = (0.985, 1.420)
COURT = 0.83      # le bout du nez, tassé : bouche large et ronde de poney


def H(t, d, x=0.0):
    """Repère de la tête : t descend le long du chanfrein depuis la nuque, d va vers le front, x vers la gauche."""
    t = t if t < 0.30 else 0.30 + (t - 0.30) * COURT
    return (x, NUQUE[0] + CP * t + SP * d, NUQUE[1] - SP * t + CP * d)


def td(p):
    y, z = p[1] - NUQUE[0], p[2] - NUQUE[1]
    t = CP * y - SP * z
    return t if t < 0.30 else 0.30 + (t - 0.30) / COURT, SP * y + CP * z


OEIL = H(0.222, 0.026, 0.0985)
OREILLE = H(0.035, 0.030, 0.090)
MACHOIRE = H(0.190, -0.110)

_lev = courbe([(0.0, -0.40), (0.400, -0.30), (0.448, -0.120), (0.470, -0.1130), (0.530, -0.1130), (0.570, -0.1010), (0.606, -0.0760), (0.68, -0.060)])
_lej = courbe([(0.0, -0.02), (0.400, -0.075), (0.448, -0.108), (0.470, -0.1130), (0.530, -0.1130), (0.570, -0.1010), (0.606, -0.0760), (0.68, -0.060)])


def _dl(p, f):
    """Écart à la ligne des lèvres, dans le repère de la tête (tableau de points)."""
    y, z = p[..., 1] - NUQUE[0], p[..., 2] - NUQUE[1]
    t = CP * y - SP * z
    return SP * y + CP * z - f(np.where(t < 0.30, t, 0.30 + (t - 0.30) / COURT))


def crane():
    v = Volume()
    v.ell(H(0.045, -0.035), (0.088, 0.110, 0.095), k=0, pitch=PENTE)                                        # nuque
    v.chain([(H(0.02, 0.005, 0.030), 0.058), (H(0.13, 0.018, 0.048), 0.058), (H(0.235, 0.014, 0.040), 0.050)], k=0.05)      # front large et plat
    v.chain([(H(0.20, 0.005), 0.070), (H(0.34, 0.006), 0.054), (H(0.46, -0.006), 0.045), (H(0.545, -0.018), 0.042)], k=0.03, sx=0.95)   # chanfrein
    v.ell(H(0.178, -0.138, 0.040), (0.056, 0.158, 0.142), k=0.018, pitch=PENTE + 8)                               # ganache ronde
    v.chain([(H(0.22, -0.075, 0.020), 0.072), (H(0.36, -0.072, 0.015), 0.056), (H(0.48, -0.062, 0.016), 0.052), (H(0.555, -0.052, 0.018), 0.050)], k=0.03)   # joue, babine
    v.ell(H(0.545, -0.022, 0.032), (0.042, 0.058, 0.046), k=0.02, pitch=PENTE)                                # aile du naseau
    v.chain([(H(0.150, 0.050, 0.062), 0.020), (H(0.200, 0.050, 0.083), 0.0215), (H(0.262, 0.032, 0.076), 0.017)], k=0.016)     # arcade
    v.chain([(H(0.165, -0.020, 0.084), 0.022), (H(0.250, -0.024, 0.076), 0.021), (H(0.350, -0.032, 0.052), 0.016)], k=0.016)   # crête de la joue
    v.cut_ell(H(0.226, 0.024, 0.112), (0.030, 0.044, 0.026), k=0.010, pitch=PENTE + 22)                       # orbite
    v.cut_chain([(H(0.300, 0.010, 0.082), 0.016), (H(0.420, -0.016, 0.072), 0.014)], k=0.03)                # creux sous l'œil
    v.chain([(H(0.520, -0.036, 0.055), 0.012), (H(0.512, 0.000, 0.052), 0.014), (H(0.540, 0.020, 0.048), 0.014), (H(0.578, 0.008, 0.046), 0.013)], k=0.008)   # bourrelet
    v.cut_ell(H(0.548, -0.018, 0.080), (0.030, 0.0345, 0.0265), k=0.006, pitch=PENTE + 95, yaw=-12)           # naseau
    v.tranche(lambda p: _dl(p, _lev), k=0.004)
    v.plane((0, 0.845, 1.33), (0, -1, 0.0), k=0.02)
    return v


def _naseau(p):
    t, d = td(p)
    a, b = (t - 0.548) * COURT, d + 0.018
    a, b = b * 0.99 - a * 0.09, a * 0.99 + b * 0.09
    return 0.020 * (1 - math.hypot(a / 0.0340, b / 0.0260)) if p.x > 0.035 else -0.01


def nez(p):
    """Bout du nez : bai doré, bande crème, puis gris des naseaux et des lèvres."""
    t, d = td(p)
    return t - 0.18 * d, t, d


def tete():
    v = crane()
    levre = lambda p: _dl(np.asarray(p, float)[None], _lev)[0]

    def cerne(p):
        t, d = td(p)
        a, b = t - 0.226, d - 0.027
        a, b = a * 0.93 + b * 0.37, b * 0.93 - a * 0.37
        return 0.050 * (1 - math.hypot(a / 0.062, b / 0.040)) if p.x > 0.05 else -0.01

    def face(p, n):
        t, d = td(p)
        if levre(p) < 0.0060 and t > 0.44:
            return NOIR
        if _naseau(p) > 0:
            return NOIR
        if _naseau(p) > -0.007:
            return GRIS_S
        if cerne(p) > 0:
            return mix(BAI_S, SUIE, 0.55)
        q = nez(p)[0] + 0.012 * _al(p, 3)
        if q > 0.455:
            g = mix(GRIS, GRIS_S, 0.85 * pas(-0.05, -0.11, d))
            return mix(CREME, g, max(pas(0.480, 0.540, q), 0.8 * pas(-0.03, -0.09, d)))
        if q > 0.385:
            return mix(FEU, CREME, pas(0.385, 0.470, q) * pas(-0.12, -0.02, d))
        c = mix(mix(BAI, BAI_S, 0.12 + 0.4 * _al(p, 6)), FEU, 0.75 * pas(0.28, 0.42, t) * pas(-0.10, 0.03, d))
        return mix(mix(c, BAI_S, 0.40 * pas(-0.10, -0.20, d)), BAI_C, 0.35 * pas(0.35, 0.95, n.z))
    m = fini(v, 520, 0.0058, face, doux=0.5, nuance=0.13, regul=0.12,
             limites=[lambda p: levre(p) - 0.0060, (cerne, 0.12, 0.018), (_naseau, 0.12, 0.011)])
    # toupet : grandes mèches qui passent entre les oreilles et tombent sur le front
    rng = np.random.default_rng(4)
    L = [(-0.020, 0.30, -0.075, 0.045, 0), (0.020, 0.30, 0.075, 0.045, 0), (0.000, 0.36, 0.030, 0.070, 0), (0.050, 0.265, 0.110, 0.045, 0), (-0.050, 0.270, -0.110, 0.045, 0), (0.030, 0.315, 0.065, 0.075, 1), (-0.030, 0.320, -0.060, 0.075, 1),
         (0.062, 0.215, 0.132, 0.030, 1), (-0.062, 0.210, -0.132, 0.030, 1), (0.012, 0.300, 0.012, 0.095, 2), (0.045, 0.235, 0.095, 0.065, 2), (-0.042, 0.240, -0.095, 0.065, 2)]
    for x0, t1, x1, h, k in L:
        pts = [H(-0.045 - 0.01 * k, 0.000, x0 * 0.4), H(0.010, 0.060 + 0.012 * k, x0 * 0.7), H(t1 * 0.45, 0.080 + 0.45 * h + 0.012 * k, (x0 + x1) * 0.52), H(t1 * 0.72, 0.050 + h, x1 * 0.97), H(t1, 0.020 + h, x1)]
        m.add(crin(pts, 0.088, _ton(k, rng.uniform(-1, 1)), dehors=lambda q: np.asarray(H(0, 1, q[0] * 9)) - np.asarray(H(0, 0)), epais=0.20))
    return m


def bouche():
    v = Volume()
    v.chain([(H(0.215, -0.120, 0.030), 0.054), (H(0.360, -0.124, 0.022), 0.043), (H(0.470, -0.130, 0.014), 0.034), (H(0.545, -0.122, 0.012), 0.035)], k=0)
    v.ell(H(0.548, -0.128), (0.043, 0.040, 0.034), k=0.02, pitch=PENTE)                                       # menton
    v.tranche(lambda p: -_dl(p, _lej) - 0.003, k=0.003)

    def lim(p):
        return _dl(np.asarray(p, float)[None], _lej)[0] - 0.0030

    def face(p, n):
        t, d = td(p)
        if lim(p) > 0:
            return NOIR
        if t > 0.455:
            return mix(GRIS_S, GRIS, 0.35 * pas(0.2, 0.9, n.y))
        return mix(BAI_S, OMBRE, 0.3 + 0.3 * _al(p, 4))
    m = fini(v, 210, 0.0055, face, limites=[lim, lambda p: td(p)[0] - 0.455], doux=0.5, nuance=0.12)
    dents = Geo()
    for x in (0.007, 0.020):
        dents.add(griffe(H(0.548, -0.130, x), H(0.556, -0.094, x * 1.1), 0.0080, col=srgb("#b9ab8c"), pointe=srgb("#cfc3a4"), haut=(0, 1, 0)))
    m.add(dents.both())
    return m


def yeux():
    dehors = [(0.0430, -0.0080), (0.0300, 0.0110), (0.0150, 0.0215), (-0.0030, 0.0240), (-0.0200, 0.0180), (-0.0360, 0.0020),
              (-0.0240, -0.0125), (-0.0080, -0.0185), (0.0100, -0.0195), (0.0280, -0.0170)]
    dedans = [(0.0290, -0.0065), (0.0205, 0.0060), (0.0105, 0.0125), (-0.0030, 0.0143), (-0.0150, 0.0110), (-0.0245, 0.0010),
              (-0.0170, -0.0090), (-0.0065, -0.0136), (0.0075, -0.0145), (0.0195, -0.0125)]
    return oeil_amande(0.0270, srgb("#5a3318"), srgb("#28160d"), dehors, dedans, srgb("#1d1614"), reflet=0.13, pupille=0.60, galbe=7.0)


def oreilles():
    b, e = H(0.030, 0.034, 0.092), H(-0.055, 0.122, 0.128)
    prof = [(-0.25, 0.050, 0.030, 0.007), (0.0, 0.078, 0.042, 0.008), (0.25, 0.092, 0.042, 0.008), (0.50, 0.086, 0.034, 0.008), (0.74, 0.058, 0.021, 0.007), (0.90, 0.028, 0.009, 0.005), (1.0, 0.003, 0.002, 0.001)]
    return feuille(b, e, (0.45, 0.88, -0.10), prof, mix(BAI, BAI_S, 0.25), mix(OMBRE, SUIE_S, 0.5), mix(BAI, FEU, 0.35), NOIR)


# ----------------------------------------------------------------------------- membres
def _pied(cx, cy, tz, ar=False):
    """Boulet, fanon, paturon qui s'évase en jupe sur la couronne, sabot plein."""
    v = Volume(sym=False)
    v.chain([((cx, cy - 0.004, tz + 0.055), 0.048), ((cx, cy - 0.006, tz + 0.010), 0.058), ((cx, cy + 0.020, tz - 0.045), 0.051), ((cx, cy + 0.050, 0.095), 0.060)], k=0, sx=0.96)
    v.ell((cx, cy + 0.052, 0.082), (0.086, 0.096, 0.030), k=0.045, pitch=11)                                   # jupe de la couronne
    v.plane((cx, cy + 0.052, 0.068), (0, -0.17, -1), k=0.004)
    m = fini(v, 130, 0.0065, lambda p, n: mix(membre(p, n), NOIR, 0.50 if p.z < 0.082 + 0.17 * (p.y - cy - 0.052) else 0.0), doux=0.4, nuance=0.14)
    m.add(sabot_plein(cx, cy + 0.052, 0.170, 0.156, 0.088, 0.055, CORNE, pente=0.50))
    k = lambda e: mix(SUIE_S, SUIE, e)
    m.add(touffe(v, [((cx + dx, cy - 0.05, tz + dz), (cx + dx * 1.2, cy - 0.105 - e, tz + dz - L), W, k(c)) for dx, dz, e, L, W, c in
                     ((0.030, 0.000, 0.000, 0.095, 0.056, 0.5), (-0.030, 0.000, 0.0, 0.090, 0.056, 0.3), (0.0, 0.012, 0.008, 0.115, 0.060, 0.8), (0.012, 0.050, -0.012, 0.095, 0.056, 1.0), (-0.016, 0.046, -0.012, 0.090, 0.050, 0.7))],
                 graine=3, leve=0.02, epais=0.22, colle=-1, enfonce=0.012))
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.026, 0.475, 0.885), (0.076, 0.115, 0.180), k=0, pitch=-20)                                 # épaule
    u.ell((x - 0.004, 0.405, 0.775), (0.074, 0.105, 0.112), k=0.02, pitch=-10)                              # triceps
    u.chain([((x - 0.005, 0.530, 0.82), 0.074), ((x + 0.002, 0.462, 0.610), 0.078)], k=0.03)                        # bras
    u.chain([((x + 0.004, 0.385, 0.710), 0.045), ((x + 0.004, 0.373, 0.670), 0.034)], k=0.02)               # pointe du coude
    haut = fini(u, 130, 0.010, plans, doux=0.8, regul=0.05, nuance=0.18)
    b = Volume(sym=False)
    b.chain([((x, 0.457, 0.700), 0.094), ((x, 0.467, 0.600), 0.086), ((x, 0.485, 0.495), 0.064), ((x, 0.497, 0.425), 0.072), ((x, 0.493, 0.370), 0.054),
             ((x, 0.489, 0.310), 0.0370), ((x, 0.491, 0.240), 0.0395), ((x, 0.491, 0.180), 0.0560)], k=0, sx=0.94)
    b.chain([((x + 0.010, 0.517, 0.665), 0.050), ((x + 0.006, 0.517, 0.550), 0.034)], k=0.016)               # extenseur
    b.chain([((x, 0.395, 0.690), 0.045), ((x, 0.423, 0.560), 0.034), ((x, 0.439, 0.420), 0.026), ((x, 0.451, 0.310), 0.022), ((x, 0.447, 0.215), 0.026)], k=0.018)   # tendons
    bas = fini(b, 230, 0.0075, membre, doux=0.35, regul=0.25, nuance=0.14)
    return haut, bas, _pied(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.040, -0.420, 0.900), (0.102, 0.200, 0.225), k=0, pitch=12)                                 # cuisse
    u.chain([((x - 0.010, -0.300, 0.900), 0.080), ((x + 0.004, -0.312, 0.690), 0.080)], k=0.04)             # quadriceps, grasset
    u.chain([((x - 0.030, -0.545, 0.88), 0.085), ((x - 0.006, -0.515, 0.700), 0.076)], k=0.03)                      # fesse
    haut = fini(u, 150, 0.0115, plans, doux=0.9, regul=0.05, nuance=0.20)
    b = Volume(sym=False)
    b.chain([((x + 0.004, -0.345, 0.710), 0.108), ((x, -0.425, 0.635), 0.094), ((x, -0.510, 0.555), 0.072), ((x, -0.575, 0.485), 0.060)], k=0, sx=0.80)
    b.chain([((x, -0.500, 0.700), 0.070), ((x, -0.585, 0.590), 0.042), ((x, -0.655, 0.515), 0.032)], k=0.03)   # corde du jarret
    b.chain([((x, -0.600, 0.490), 0.058), ((x, -0.592, 0.410), 0.053), ((x, -0.575, 0.310), 0.0455), ((x, -0.566, 0.235), 0.0455), ((x, -0.564, 0.180), 0.0570)], k=0.015, sx=0.92)
    b.chain([((x, -0.640, 0.480), 0.030), ((x, -0.628, 0.330), 0.022), ((x, -0.612, 0.215), 0.026)], k=0.018)   # tendon
    bas = fini(b, 260, 0.0080, membre, doux=0.35, regul=0.25, nuance=0.14)
    return haut, bas, _pied(x, CHEVILLE[1], CHEVILLE[2], True)


# ----------------------------------------------------------------------------- queue
def queue():
    """Longue queue portée loin derrière : une âme sombre, et des rangs de grandes mèches qui retombent."""
    axe = [((0, -0.600, 1.080), 0.050), ((0, -0.700, 1.015), 0.066), ((0, -0.800, 0.870), 0.084), ((0, -0.865, 0.700), 0.094), ((0, -0.895, 0.530), 0.094), ((0, -0.905, 0.360), 0.080), ((0, -0.890, 0.200), 0.040)]
    v = Volume()
    v.chain(axe, k=0, sx=0.9)
    segs = []
    for a, b, tris in ((0, 2, 60), (2, 4, 60), (4, 6, 60)):
        s = Volume()
        s.chain(axe[a:b + 1], k=0, sx=0.9)
        segs.append(fini(s, tris, 0.012, lambda p, n: mix(CRIN_S, NOIR, 0.3 + 0.2 * _al(p, 2)), doux=0.4))
    rng = np.random.default_rng(6)
    ys, zs, rs = [q[0][1] for q in axe], [q[0][2] for q in axe], [q[1] for q in axe]
    sab = np.linspace(0, 1, len(axe))
    en = lambda t: np.array([np.interp(t, sab, ys), np.interp(t, sab, zs), np.interp(t, sab, rs)])

    for rang in range(12):                                          # du bout vers la racine : chaque rang recouvre le précédent
        t = 0.80 - 0.80 * rang / 11
        y, z, r = en(t)
        n = 6 if rang < 10 else 4
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * (rang % 2) + rng.uniform(-0.15, 0.15)) / n       # autour de l'âme ; 0 = arrière
            c, s = math.cos(a), math.sin(a)
            if rang > 8 and c < -0.3:
                continue
            L = (0.33 + 0.10 * pas(1.0, 0.6, t) * pas(0.0, 0.3, t)) * (1 + rng.uniform(-0.15, 0.15))
            ax = _tang(en, t)
            hors = np.array([s, -c * ax[1], c * ax[0]]) if False else np.array([s, c * ax[1], -c * ax[0]])
            p0 = np.array([0, y, z]) + hors * r * 0.80
            aval = en(min(1.0, t + 0.16))
            p1 = np.array([0, *(np.array([y, z]) + ax * L * 0.45)]) + hors * (r * 1.25 + 0.015)
            bas = np.array([0, *(np.array([y, z]) + ax * L * 0.55)]) + np.array([0, -0.05, -0.42]) * L
            p2 = bas + hors * (r * 1.30 + 0.060) * (1.0 - 0.45 * pas(0.70, 0.80, t))
            k = 0 if c < -0.35 or (rang + i) % 3 == 1 else 2 if (rang + i) % 3 == 0 and rang > 5 else 1
            m_ = crin([p0, p1, p2], 0.150 * (1 + rng.uniform(-0.12, 0.15)), _ton(k, rng.uniform(-1, 1)), dehors=hors, epais=0.20)
            segs[0 if t < 0.33 else 1 if t < 0.66 else 2].add(m_)
    return segs


def _tang(en, t):
    a, b = en(max(0.0, t - 0.06)), en(min(1.0, t + 0.06))
    d = (b - a)[:2]
    return d / np.linalg.norm(d)


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=3, pitch=-24)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 1.160)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
        a.piece("dos", (0, 0, 1.160), [("Dos", dos(), (0, 0, 1.160), None)])
    return a


def pieces():
    return animal().pieces
