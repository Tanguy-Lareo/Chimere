"""Bison : modèle définitif, d'après l'artwork 11 (en bas à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : bosse 1,65 m, croupe 1,25, ventre 0,57, œil (1,30 ; 1,10), mufle (1,49 ; 0,87),
barbe jusqu'à 0,53, cornes : base à 1,21, pointes à 1,45. Deux pelages : cape de grandes lames devant, poil ras derrière.
"""
import math

import numpy as np

from atelier import *

A = "bison"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#120e0c")
BOSSE = srgb("#a27049")       # haut de la cape
CAPE = srgb("#835a3f")        # épaule
BRUN = srgb("#563c2d")        # cape basse, cou
SOMBRE = srgb("#37261c")      # dessous, poitrail
CROUPE = srgb("#b8855f")      # échine rase
FLANC = srgb("#785643")       # flanc ras
PATTE = srgb("#4b362b")
MASQUE = srgb("#4a362b")      # face
TOUPET = srgb("#765341")
BARBE = srgb("#4a3427")
MUFLE = srgb("#4a3a32")
CORNE = srgb("#39312d")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.175, -0.50, 0.960), (0.175, -0.410, 0.665), (0.175, -0.740, 0.170)
EPAULE, COUDE, POIGNET = (0.190, 0.45, 0.960), (0.190, 0.390, 0.620), (0.190, 0.450, 0.165)
COU, TETE, QUEUE, CORPS = (0, 0.68, 1.12), (0, 1.09, 1.13), (0, -0.820, 1.110), (0, 0, 0.95)
MACHOIRE = (0, 1.230, 0.930)
Q2, Q3 = (0, -0.960, 0.980), (0, -1.020, 0.810)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(9 * p.y + 7 * p.z + a) * math.cos(8 * p.z - 6 * x + 2.1 * a) + math.sin(17 * p.y - 14 * p.z + 3.3 * a + 9 * x))


_bord = courbe([(0.60, 0.26), (0.80, 0.31), (1.05, 0.33), (1.28, 0.27), (1.38, 0.10), (1.46, -0.10)])


def cape(p):
    """Positif dans la cape de longs poils : elle s'arrête derrière l'épaule et file en pointe sur le dos."""
    return p.y - float(_bord(p.z))


def longue(p):
    """Couleur des longs poils : claire sur la bosse, presque noire au poitrail."""
    c = mix(CAPE, BOSSE, pas(1.18, 1.48, p.z + 0.05 * _al(p, 1)))
    c = mix(c, BRUN, pas(1.12, 0.84, p.z + 0.07 * _al(p, 2)))
    c = mix(c, BRUN, 0.80 * pas(0.62, 0.98, p.y + 0.35 * (1.25 - p.z) + 0.04 * _al(p, 3)) * pas(1.52, 1.30, p.z))
    return mix(c, SOMBRE, 0.75 * pas(0.82, 0.60, p.z))


def rase(p):
    c = mix(FLANC, CROUPE, pas(1.02, 1.27, p.z + 0.05 * _al(p, 4)))
    return mix(c, SOMBRE, 0.88 * pas(1.04, 0.70, p.z + 0.04 * _al(p, 5)))


def robe(p):
    return longue(p) if cape(p) > 0 else rase(p)


def _ombre(c, n):
    return mix(mix(c, SOMBRE, 0.30 * pas(0.0, -0.75, n.z)), CROUPE, 0.22 * pas(0.45, 0.95, n.z))


def plans(p, n):
    """Robe d'un grand plan : la peinture accentue ce que fait la lumière, comme sur l'artwork."""
    return _ombre(mix(robe(p), SOMBRE, 0.12) if cape(p) > 0 else rase(p), n)


def jambe(p, n=None):
    return mix(PATTE, SOMBRE, 0.25 + 0.25 * _al(p, 6))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.24, 0.940), (0.285, 0.480, 0.330), k=0)                                                    # cage
    v.chain([((0, 0.32, 0.850), 0.275), ((0, -0.05, 0.850), 0.268), ((0, -0.38, 0.905), 0.235)], k=0.08, sx=0.95)       # panse
    v.chain([((0, 0.64, 1.250), 0.215), ((0, 0.45, 1.385), 0.220), ((0, 0.20, 1.310), 0.205), ((0, -0.10, 1.205), 0.170)], k=0.10, sx=0.78)   # bosse
    v.chain([((0, -0.10, 1.200), 0.165), ((0, -0.38, 1.185), 0.140), ((0, -0.62, 1.130), 0.125), ((0, -0.775, 1.030), 0.118)], k=0.08)        # dos, croupe
    v.ell((0.120, -0.580, 0.970), (0.135, 0.265, 0.235), k=0.04, pitch=12)                                 # fesse
    v.chain([((0.120, -0.330, 1.180), 0.045), ((0.165, -0.375, 1.115), 0.055)], k=0.06)                     # pointe de hanche
    v.ell((0.155, 0.440, 1.030), (0.135, 0.230, 0.320), k=0.04, pitch=-10)                                 # épaule
    v.ell((0, 0.680, 0.870), (0.200, 0.200, 0.250), k=0.08)                                              # poitrail
    v.cut_ell((0.330, -0.215, 1.010), (0.085, 0.090, 0.140), k=0.07)                                     # creux du flanc
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.05)
        _tout.ajoute(crane(), 0.03)
    return _tout


def _toison(ou, long, large, sens, couleur=longue, **kw):
    teinte = lambda p: (mix((0, 0, 0), couleur(p), 0.74), couleur(p))      # racine à peine plus sombre : pas de fentes noires entre les lames
    d = dict(leve=0.07, epais=0.10, pas=(0.36, 0.66), droit=True, courbure=0.05, desordre=0.12, forme="lame", enfonce=0.006, nuance=0.13)
    d.update(kw)
    return Pelage(ou=ou, sens=sens, long=long, large=large, couleur=teinte, **d)


def corps():
    v = tronc()
    m = fini(v, 280, 0.016, plans, limites=[(cape, 0.15, 0.10)], doux=0.8, regul=0.0, nuance=0.14)
    # cape : grandes lames tombantes, couchées vers l'arrière sur la bosse, courtes en haut, longues en bas
    r = _toison(lambda p, n: 1.0 if cape(p) > 0.02 and p.y < 0.86 and p.z > 0.62 else 0.0,
                lambda p: 0.20 + 0.08 * pas(1.35, 0.95, p.z) - 0.05 * pas(1.44, 1.54, p.z), lambda p: 0.180 + 0.03 * pas(1.35, 0.95, p.z),
                lambda p: (0, -1.05 * pas(1.05, 1.42, p.z) - 0.18, -1.0), leve=lambda p: 0.07 - 0.06 * pas(1.42, 1.52, p.z))      # plaquées au sommet : dressées, elles flotteraient
    m.add(meches(v, r, nuage(v, 0.020), 3, ensemble()))
    # touffe du fourreau sous le ventre
    m.add(touffe(v, [((dx, -0.02 + dy, 0.60), (dx * 1.2, -0.06 + dy, 0.475), 0.075, SOMBRE) for dx, dy in ((0.02, 0.0), (-0.02, 0.03), (0.0, -0.04))], graine=8, leve=0.02, epais=0.2, colle=-1))
    return m


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.62, 1.150), 0.310), ((0, 0.86, 1.120), 0.290), ((0, 1.08, 1.120), 0.225)], k=0, sx=0.82)
    v.chain([((0, 0.58, 1.360), 0.175), ((0, 0.84, 1.330), 0.145), ((0, 1.05, 1.270), 0.120)], k=0.08)       # nuque
    v.chain([((0, 0.78, 0.870), 0.200), ((0, 0.98, 0.860), 0.165), ((0, 1.12, 0.930), 0.120)], k=0.08, sx=0.85)       # fanon
    return v


def cou():
    v = encolure()
    m = fini(v, 200, 0.017, lambda p, n: mix(longue(p), SOMBRE, 0.15), doux=0.8, regul=0.0, nuance=0.12)
    r = _toison(lambda p, n: 1.0 if 0.70 < p.y < 1.12 and p.z > 0.66 else 0.0, lambda p: 0.24 + 0.06 * pas(1.25, 0.85, p.z), 0.205,
                lambda p: (0.05 * (1 if p.x > 0 else -1), -0.75 * pas(1.15, 1.42, p.z) - 0.10, -1.0), leve=0.05, pas=(0.30, 0.56), forme="meche", desordre=0.08)
    m.add(meches(v, r, nuage(v, 0.020), 4, ensemble()))
    # frange du fanon : dents de scie qui pendent sous la gorge
    c = lambda t: mix(BRUN, SOMBRE, t)
    m.add(touffe(v, [((dx, y, 0.72), (dx * 1.25, y - 0.05, z), 0.165, c(0.35 + 0.25 * ((i * 7) % 3 - 1)))
                     for i, (dx, y, z) in enumerate([(0.09, 0.74, 0.50), (-0.09, 0.74, 0.49), (0.07, 0.86, 0.49), (-0.07, 0.86, 0.51), (0.06, 0.97, 0.52), (-0.06, 0.97, 0.53),
                                                     (0.0, 0.80, 0.46), (0.0, 0.92, 0.47), (0.0, 1.04, 0.52), (0.07, 1.06, 0.58), (-0.07, 1.06, 0.57)])],
                 graine=6, leve=0.02, epais=0.12, colle=-1, enfonce=0.01, forme="lame"))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.1330, 1.318, 1.1000)
OREILLE = (0.160, 1.200, 1.070)
SIEGE = (0.150, 1.215, 1.215)

_levre = courbe([(1.10, 0.68), (1.330, 0.755), (1.375, 0.783), (1.420, 0.793), (1.470, 0.787), (1.60, 0.784)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 1.200, 1.170), (0.165, 0.150, 0.170), k=0)                                                   # crâne
    v.ell((0, 1.235, 1.285), (0.158, 0.140, 0.150), k=0.03)                                               # chignon
    v.chain([((0, 1.310, 1.150), 0.122), ((0, 1.385, 1.010), 0.098), ((0, 1.404, 0.920), 0.077)], k=0.04, sx=1.04)     # chanfrein droit et large
    v.chain([((0.045, 1.225, 1.000), 0.105), ((0.035, 1.340, 0.880), 0.080)], k=0.05)                       # ganache
    v.chain([((0.085, 1.265, 1.010), 0.080), ((0.068, 1.345, 0.910), 0.064)], k=0.05)                       # joue pleine sous l'œil
    v.chain([((0.105, 1.200, 0.960), 0.080), ((0.100, 1.215, 0.850), 0.066), ((0.090, 1.200, 0.770), 0.040)], k=0.04)       # fond des favoris
    v.chain([((0.036, 1.385, 0.848), 0.072), ((0.036, 1.424, 0.842), 0.055)], k=0.025)                      # mufle
    v.chain([((0.060, 1.405, 1.140), 0.028), ((0.128, 1.362, 1.139), 0.030), ((0.158, 1.300, 1.136), 0.025), ((0.150, 1.245, 1.120), 0.022)], k=0.016)  # arcade
    v.chain([((0.080, 1.385, 1.030), 0.024), ((0.112, 1.325, 1.020), 0.030), ((0.122, 1.240, 1.030), 0.036)], k=0.060)  # pommette
    v.cut_ell((0.158, 1.324, 1.1000), (0.050, 0.052, 0.0290), k=0.010, pitch=-8)                           # orbite
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.005)
    v.plane((0, 1.060, 1.15), (0, -1, 0), k=0.03)
    return v


def tete():
    v = crane()
    mufle = lambda p: p.y - (1.400 + 0.55 * max(0.0, p.z - 0.860) - 0.35 * max(0.0, 0.860 - p.z))

    def cerne(p):
        a, b = p.y - OEIL[1] - 0.004, p.z - OEIL[2] + 0.012
        return 0.05 * (1 - math.hypot(a / 0.058, b / 0.052)) if p.x > 0.05 else -0.02
    chanfrein = lambda p: min(0.070 + 0.10 * (p.z - 0.95) - abs(p.x), p.y - 1.33, p.z - 0.93)

    def face(p, n):
        if p.z < lev(p.y) + 0.0035 and p.y > 1.375:
            return NOIR
        if mufle(p) > 0:
            return mix(MUFLE, TOUPET, 0.30 * pas(0.0, 0.8, n.z))
        if cerne(p) > 0:
            return mix(MASQUE, SOMBRE, 0.55)
        if chanfrein(p) > 0:
            return mix(TOUPET, MASQUE, 0.55 + 0.35 * _al(p, 7))
        c = mix(MASQUE, SOMBRE, 0.25 + 0.35 * _al(p, 6))
        return mix(c, TOUPET, 0.55 * pas(1.12, 1.18, p.z))
    m = fini(v, 420, 0.0085, face, doux=0.5, nuance=0.11, regul=0.05,
             limites=[lambda p: p.z - lev(p.y) - 0.0035, mufle, chanfrein, (cerne, 0.12, 0.022)])
    # truffe large, naseaux en virgule
    t = Volume()
    t.chain([((0, 1.450, 0.874), 0.052), ((0.058, 1.432, 0.872), 0.048)], k=0)                             # barre du mufle
    t.chain([((0, 1.462, 0.845), 0.042), ((0, 1.460, 0.812), 0.026)], k=0.020)                             # philtrum
    t.plane((0, 1.494, 0.87), (0, 1, 0.16), k=0.006)
    t.plane((0, 1.45, 0.913), (0, 0.34, 1), k=0.006)

    def naseau(p):
        a, b = p.x - 0.066, p.z - 0.872
        a, b = a * 0.90 - b * 0.43, b * 0.90 + a * 0.43
        return 0.02 * (1 - math.hypot(a / 0.030, b / max(0.008, 0.0155 + 0.30 * a))) if p.y > 1.42 else -0.02
    nez = coupe(facettes(t, 60, 0.0042, doux=0.25, regul=0.0), naseau, 0.05, 0.007)
    nez = miroir(peindre(nez, lambda p, n: NOIR if naseau(p) > 0 else mix(MUFLE, srgb("#8f7462"), 0.80 * pas(0.25, 0.85, n.z)), 0.06))
    m.add(pose(nez))
    # chignon : lames du sommet qui tombent sur le front
    r = _toison(lambda p, n: 1.0 if p.z > 1.175 and n.y > -0.30 and not (p.z < 1.25 and abs(p.x) > 0.085) else 0.0, 0.145, 0.130,
                lambda p: (0.55 * p.x / 0.15, 1.0 * pas(1.22, 1.38, p.z) + 0.10, -0.75), leve=0.025, pas=(0.40, 0.64),
                couleur=lambda p: mix(TOUPET, mix(BRUN, SOMBRE, 0.2), 0.40 + 0.55 * _al(p, 9)), desordre=0.22)
    m.add(meches(v, r, nuage(v, 0.010), 5))
    # favoris : longues lames le long de la ganache
    b = lambda t: mix(BARBE, SOMBRE, t)
    L = []
    for s in (1, -1):
        # rang du dessous, puis rang du dessus qui descend de la joue : le rideau est continu de la crinière au menton
        L += [((0.130 * s, y, 0.900), (0.140 * s, y - 0.01, z), 0.135, b(t)) for y, z, t in ((1.120, 0.640, 0.55), (1.190, 0.625, 0.35), (1.260, 0.645, 0.55), (1.325, 0.660, 0.40))]
        L += [((0.155 * s, 1.150, 1.060), (0.185 * s, 1.120, 0.800), 0.150, b(0.05)), ((0.152 * s, 1.215, 1.020), (0.172 * s, 1.200, 0.745), 0.145, b(0.25)),
              ((0.142 * s, 1.280, 0.965), (0.150 * s, 1.285, 0.715), 0.135, b(0.0)), ((0.118 * s, 1.338, 0.900), (0.116 * s, 1.350, 0.690), 0.115, b(0.2))]
    m.add(touffe(v, L, graine=7, leve=0.04, epais=0.12, colle=-1, enfonce=0.008, desordre=0.05))
    return m


def bouche():
    lj = courbe([(1.10, 0.900), (1.310, 0.850), (1.350, 0.806), (1.375, 0.785), (1.420, 0.793), (1.470, 0.787), (1.60, 0.784)])
    v = Volume()
    v.chain([((0.050, 1.250, 0.870), 0.085), ((0.036, 1.350, 0.805), 0.064), ((0.022, 1.430, 0.778), 0.034)], k=0)
    v.ell((0, 1.425, 0.774), (0.056, 0.046, 0.026), k=0.02)
    v.chain([((0.050, 1.270, 0.800), 0.070), ((0.036, 1.310, 0.710), 0.046), ((0.0, 1.330, 0.640), 0.022)], k=0.03)       # noyau de la barbe
    v.tranche(lambda p: lj(p[..., 1]) + 0.0060 - p[..., 2], k=0.003)

    def face(p, n):
        if p.z > float(lj(p.y)) + 0.0010 and (p.y > 1.375 or n.z > 0.5):
            return NOIR
        return mix(mix(BARBE, SOMBRE, 0.45), srgb("#5c4131"), pas(1.385, 1.415, p.y) * pas(0.745, 0.760, p.z))
    m = fini(v, 150, 0.0065, face, limites=[lambda p: p.z - float(lj(p.y)) - 0.0010], doux=0.4, nuance=0.10)
    dents = Geo()
    for x in (0.007, 0.021):
        dents.add(griffe((x, 1.430, 0.772), (x * 1.1, 1.438, 0.790), 0.009, col=srgb("#a89a7c"), pointe=srgb("#c4b796"), haut=(0, 1, 0)))
    m.add(dents.both())
    # barbe : lames serrées, la plus longue sous le menton
    c = lambda t: mix(BARBE, SOMBRE, t)
    L = []
    for s in (1, -1):
        L += [((0.095 * s, 1.235, 0.810), (0.112 * s, 1.225, 0.600), 0.130, c(0.45)), ((0.088 * s, 1.300, 0.790), (0.098 * s, 1.300, 0.580), 0.125, c(0.05)),
              ((0.070 * s, 1.355, 0.775), (0.080 * s, 1.365, 0.590), 0.105, c(0.35)), ((0.046 * s, 1.400, 0.762), (0.058 * s, 1.418, 0.610), 0.085, mix(BARBE, BRUN, 0.6)),
              ((0.040 * s, 1.340, 0.750), (0.048 * s, 1.345, 0.535), 0.110, c(0.15))]
    L += [((0.0, 1.330, 0.740), (0.006, 1.335, 0.495), 0.120, c(0.0)), ((0.0, 1.405, 0.752), (-0.004, 1.420, 0.560), 0.100, c(0.1)), ((0.0, 1.265, 0.760), (0.0, 1.240, 0.560), 0.140, c(0.5))]
    m.add(touffe(v, L, graine=5, leve=0.02, epais=0.16, colle=-1, enfonce=0.008, desordre=0.05))
    return m


def yeux():
    g = lambda l: [(x * 2.25, z * 2.25) for x, z in l]
    dehors = [(0.0200, -0.0085), (0.0130, 0.0010), (0.0060, 0.0068), (-0.0020, 0.0088), (-0.0110, 0.0070), (-0.0190, 0.0010),
              (-0.0140, -0.0065), (-0.0060, -0.0105), (0.0040, -0.0115), (0.0130, -0.0110)]
    dedans = [(0.0100, -0.0040), (0.0080, 0.0010), (0.0040, 0.0042), (-0.0015, 0.0052), (-0.0070, 0.0040), (-0.0100, 0.0004),
              (-0.0075, -0.0040), (-0.0035, -0.0062), (0.0020, -0.0066), (0.0070, -0.0060)]
    return oeil_amande(0.0265, srgb("#c98a24"), srgb("#7d4c10"), g(dehors), [(x * 0.86, z * 0.88) for x, z in g(dedans)], srgb("#17110e"), reflet=0.14, pupille=0.52, galbe=6.0)


def oreilles():
    b, e = (0.160, 1.200, 1.070), (0.325, 1.170, 1.030)
    prof = [(-0.15, 0.044, 0.030, 0.010), (0.0, 0.062, 0.050, 0.010), (0.20, 0.104, 0.062, 0.010), (0.45, 0.132, 0.058, 0.010), (0.70, 0.116, 0.040, 0.009), (0.90, 0.062, 0.018, 0.007), (1.0, 0.008, 0.003, 0.002)]
    return feuille(b, e, (0.38, 0.92, 0.02), prof, mix(MASQUE, SOMBRE, 0.1), mix(MASQUE, SOMBRE, 0.7), mix(MASQUE, TOUPET, 0.7), mix(SOMBRE, NOIR, 0.6))


def corne():
    """Croissant court et épais : sort à l'horizontale, remonte, pointe grise tournée vers l'intérieur."""
    axe = lisse([(0.130, 1.222, 1.222, 0.054), (0.190, 1.225, 1.195, 0.0570), (0.265, 1.218, 1.180, 0.0550), (0.330, 1.208, 1.205, 0.0490), (0.368, 1.200, 1.265, 0.0400), (0.374, 1.198, 1.335, 0.0290),
                 (0.352, 1.202, 1.400, 0.0170), (0.318, 1.208, 1.455, 0.0015)], 2)
    a, b, c, d = srgb("#b2946e"), srgb("#80654a"), srgb("#85786f"), srgb("#cbb8a2")

    def col(t, j, p):
        k = mix(a, b, 0.35 + 0.30 * math.sin(3 * j + 9 * t))
        k = mix(k, c, pas(0.45, 0.80, t))
        return mix(mix(k, BRUN, 0.45 * pas(0.14, 0.0, t)), d, 0.7 * pas(0.88, 1.0, t))
    return boudin(axe, col, n=7, axe=(0, 1, 0), nuance=0.08)


# ----------------------------------------------------------------------------- pattes
def _pied(cx, cy, tz):
    """Boulet massif, paturon court, large sabot fendu et ergots."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.055), 0.054), ((cx, cy, tz + 0.005), 0.064), ((cx, cy + 0.032, 0.108), 0.062), ((cx, cy + 0.055, 0.085), 0.066)], k=0, sx=0.98)
    v.plane((cx, cy + 0.055, 0.066), (0, -0.25, -1), k=0.004)
    m = fini(v, 80, 0.008, lambda p, n: mix(PATTE, SOMBRE, 0.15 + 0.25 * _al(p, 3)), doux=0.2, regul=0.0, nuance=0.13)
    m.add(sabot(cx, cy + 0.058, 0.185, 0.155, 0.092, CORNE, pente=0.70, ouvre=0.012))
    for s in (1, -1):
        m.add(griffe((cx + 0.030 * s, cy - 0.046, tz - 0.018), (cx + 0.036 * s, cy - 0.078, tz - 0.070), 0.021, plat=0.8, col=CORNE, courbe_=0.1, haut=(0, -1, 0)))
    return m


def avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.035, 0.440, 0.920), (0.105, 0.170, 0.190), k=0, pitch=-15)                                # épaule
    u.chain([((x, 0.460, 0.860), 0.115), ((x, 0.400, 0.610), 0.090)], k=0.05)                              # bras
    u.chain([((x, 0.330, 0.720), 0.060), ((x + 0.004, 0.305, 0.640), 0.042)], k=0.04)                      # coude
    haut = fini(u, 110, 0.012, lambda p, n: mix(_ombre(longue(p), n), SOMBRE, 0.35), doux=0.5, regul=0.0, nuance=0.14)
    # manchon : jupe de lames étagées autour du bras, jusqu'à mi-canon
    r = _toison(lambda p, n: 1.0 if 0.54 < p.z < 0.90 and n.z > -0.6 else 0.0, lambda p: 0.25 + 0.03 * pas(0.8, 0.6, p.z), 0.145,
                lambda p: (0, -0.22, -1), couleur=lambda p: mix(mix(BRUN, SOMBRE, 0.45 + 0.4 * _al(p, 8)), CAPE, 0.25 * pas(0.70, 0.88, p.z)), leve=0.10, pas=(0.34, 0.66))
    haut.add(meches(u, r, nuage(u, 0.014), 9))
    b = Volume(sym=False)
    b.chain([((x, 0.395, 0.640), 0.098), ((x, 0.410, 0.520), 0.082), ((x, 0.440, 0.410), 0.068), ((x, 0.446, 0.360), 0.070), ((x, 0.446, 0.310), 0.060),
             ((x, 0.440, 0.240), 0.056), ((x, 0.448, 0.165), 0.064)], k=0, sx=0.90)
    bas = fini(b, 120, 0.009, jambe, doux=0.15, regul=0.0, nuance=0.14)
    # bas du manchon : seconde couronne de lames, portée par l'avant-bras
    r = _toison(lambda p, n: 1.0 if 0.43 < p.z < 0.70 else 0.0, 0.24, 0.150, lambda p: (0.10 * (p.x - x) / 0.09, -0.30, -1),
                couleur=lambda p: mix(BRUN, SOMBRE, 0.50 + 0.4 * _al(p, 8)), leve=0.22, pas=(0.28, 0.58))
    bas.add(meches(b, r, nuage(b, 0.012), 4))
    return haut, bas, _pied(x, POIGNET[1], POIGNET[2])


def arriere():
    x = HANCHE[0]
    coul = lambda p, n: _ombre(mix(mix(rase(p), FLANC, 0.35 * pas(0.60, 0.85, p.z)), PATTE, pas(0.72, 0.52, p.z)), n)
    u = Volume(sym=False)
    u.ell((x - 0.030, -0.520, 0.900), (0.125, 0.235, 0.260), k=0, pitch=8)                                  # cuisse
    u.chain([((x, -0.390, 0.930), 0.105), ((x + 0.004, -0.390, 0.680), 0.090)], k=0.06)                    # grasset
    u.chain([((x - 0.015, -0.650, 0.900), 0.100), ((x, -0.600, 0.670), 0.090)], k=0.06)                    # fesse
    haut = fini(u, 120, 0.013, coul, doux=0.7, regul=0.0, nuance=0.14)
    b = Volume(sym=False)
    b.chain([((x + 0.004, -0.440, 0.680), 0.118), ((x, -0.560, 0.590), 0.102), ((x, -0.680, 0.505), 0.078), ((x, -0.770, 0.445), 0.066)], k=0, sx=0.80)
    b.chain([((x, -0.600, 0.670), 0.082), ((x, -0.735, 0.540), 0.050), ((x, -0.820, 0.465), 0.037)], k=0.035)       # corde du jarret
    b.chain([((x, -0.785, 0.445), 0.066), ((x, -0.770, 0.350), 0.058), ((x, -0.750, 0.240), 0.056), ((x, -0.740, 0.165), 0.064)], k=0.02, sx=0.94)
    bas = fini(b, 150, 0.009, coul, doux=0.15, regul=0.0, nuance=0.14)
    return haut, bas, _pied(x, CHEVILLE[1], CHEVILLE[2])


# ----------------------------------------------------------------------------- queue
def queue():
    pts = [((0, -0.800, 1.130), 0.044), ((0, -0.960, 0.980), 0.032), ((0, -1.020, 0.810), 0.028), ((0, -1.030, 0.690), 0.022)]
    segs = []
    for i in range(3):
        s = Volume()
        s.chain(pts[i:i + 2], k=0)
        segs.append(fini(s, 32, 0.008, lambda p, n: mix(CAPE, BRUN, pas(1.05, 0.80, p.z)), doux=0.4))
    v = Volume()
    v.chain(pts, k=0)
    c = lambda t: mix(BRUN, SOMBRE, t)
    segs[1].add(touffe(v, [((0.018, -1.018, 0.860), (0.030, -1.053, 0.690), 0.055, c(0.1)), ((-0.018, -1.018, 0.860), (-0.030, -1.053, 0.680), 0.055, c(0.3))], graine=1, leve=0.03, epais=0.16, colle=-1, forme="lame"))
    segs[2].add(touffe(v, [((0.018, -1.028, 0.780), (0.035, -1.038, 0.550), 0.075, c(0.4)), ((-0.018, -1.028, 0.780), (-0.035, -1.043, 0.530), 0.075, c(0.6)), ((0, -1.043, 0.790), (0, -1.078, 0.570), 0.075, c(0.2)),
                           ((0, -1.008, 0.750), (0, -1.013, 0.500), 0.075, c(0.8))], graine=2, leve=0.03, epais=0.16, colle=-1, forme="lame"))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=26, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, -0.15, 1.360)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete") or veut("cornes"):
        t = tete()
        if veut("tete"):
            a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
        if veut("cornes"):
            a.cornes("cornes", corne(), t, SIEGE, TETE)
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")], [("FootTip", (EPAULE[0], POIGNET[1] + 0.065, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.065, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
