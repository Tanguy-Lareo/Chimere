"""Varan de Komodo : modèle définitif, d'après l'artwork 09 (en bas à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (1 m = 420 px) : dos à l'épaule 0,49 m, sommet du crâne 0,62, museau (y 0,88 ; z 0,52), œil (0,69 ; 0,56),
ventre à 0,11 du sol, appuis écartés de 0,28 m de l'axe, queue de 1,6 m roulée au sol vers la droite.
"""
import math

import numpy as np

from atelier import *

A = "varan"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#17120f")
ARDOISE = srgb("#463d3e")     # pattes, taches sombres du dos
ARDOISE_CLAIRE = srgb("#6b6061")
BRUN = srgb("#6c5042")        # dos
BRUN_SOMBRE = srgb("#3f2f2a")
BRUN_CLAIR = srgb("#96735e")
OCRE = srgb("#7a5532")        # ventre, gorge
OCRE_CLAIR = srgb("#9c7146")
OCRE_SOMBRE = srgb("#553b24")
CRANE = srgb("#706a69")
CRANE_CLAIR = srgb("#968d8a")
GRIFFE_C, GRIFFE_P = srgb("#1f1c1d"), srgb("#5d585e")
ROSE = srgb("#e59a86")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.205, -0.31, 0.285), (0.205, -0.225, 0.208), (0.205, -0.345, 0.075)
EPAULE, COUDE, POIGNET = (0.205, 0.285, 0.330), (0.205, 0.185, 0.235), (0.205, 0.235, 0.080)
COU, TETE, QUEUE, CORPS = (0, 0.31, 0.385), (0, 0.565, 0.540), (0, -0.40, 0.270), (0, 0, 0.28)
MACHOIRE = (0, 0.595, 0.508)
AVANCEE = (0.035, 0.040)      # la tête, modelée plus près, est portée plus haut et plus loin par le cou
Q2, Q3 = (-0.090, -0.615, 0.193), (-0.320, -0.775, 0.105)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(31 * p[1] + 17 * p[2] + a) * math.cos(23 * p[2] - 19 * x + 2.1 * a) + math.sin(53 * p[1] - 41 * p[2] + 3.3 * a + 29 * x))


def _bande(p):
    """Taches sombres étirées de haut en bas, en travers du dos : -1 à 1."""
    return 0.62 * math.sin(34 * p[1] + 9 * p[2] + 2.0 * math.sin(11 * p[2] + 5 * abs(p[0]))) + 0.38 * math.sin(71 * p[1] - 13 * p[2] + 1.3)


# Limite entre le dos brun et le ventre ocre : elle court du menton à la queue, déchiquetée.
_flanc = courbe([(-1.60, 0.03), (-1.10, 0.066), (-0.70, 0.118), (-0.45, 0.200), (-0.20, 0.225), (0.05, 0.255), (0.22, 0.300), (0.34, 0.365),
                 (0.42, 0.410), (0.50, 0.455), (0.60, 0.505)])


def _plaques(P):
    """Hauteur des plaques de cuir du dos et de la nuque (m) ; elles s'arrêtent net en jupe au-dessus de la gorge."""
    y, z = P[..., 1], P[..., 2]
    dents = 0.026 * np.sin(41 * y + 1.0) + 0.018 * np.sin(97 * y + 23 * z)
    f = np.clip((z - _flanc(y) - dents + 0.004) / 0.008, 0, 1)
    nuque = np.clip((y - 0.18) / 0.10, 0, 1)
    fin = np.clip((0.50 - y) / 0.14, 0, 1)
    s = -(y - 0.62 * (z - 0.45))
    a = tuiles(s, z + 0.4 * y, 0.056, 0.13, 0.016, pointe=0.30)
    b = tuiles(s, z + 0.4 * y, 0.088, 0.11, 0.009, pointe=0.40)
    return f * fin * (nuque * a * 0.6 + (1 - nuque) * b)


def flanc(p):
    """Positif au-dessus de la limite."""
    dents = 0.026 * math.sin(41 * p.y + 1.0) + 0.018 * math.sin(97 * p.y + 23 * p.z)
    return p.z - float(_flanc(p.y)) - dents


def robe(p, n=None):
    if flanc(p) > 0:
        b = _bande(p)
        haut = pas(0.0, 0.16, flanc(p))
        c = mix(BRUN, BRUN_CLAIR, 0.55 * haut + 0.25 * _al(p, 4)) if b < -0.05 else mix(mix(BRUN_SOMBRE, ARDOISE, 0.5 + 0.5 * _al(p, 2)), BRUN, 0.34)
        if b >= -0.05:
            c = mix(c, BRUN, 0.32 * haut)
        return c
    k = _al(p, 6)
    if p.y > 0.22:                                                               # ombre portée de la jupe de plaques
        return mix(mix(OCRE, OCRE_CLAIR, max(0.0, k)), mix(NOIR, OCRE_SOMBRE, 0.35), 0.75 * pas(-0.055, -0.004, flanc(p)))
    c = mix(OCRE, OCRE_CLAIR, max(0.0, k)) if k > 0 else mix(OCRE, OCRE_SOMBRE, -k)
    return mix(c, OCRE_SOMBRE, 0.35 * pas(0.0, -0.18, flanc(p)))


def patte_col(p, n):
    k = _al(p, 8)
    return mix(ARDOISE, ARDOISE_CLAIRE, 0.45 * max(0.0, k) + 0.30 * pas(0.0, 0.8, n.z))


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.chain([((0, -0.42, 0.270), 0.108), ((0, -0.30, 0.272), 0.126), ((0, -0.08, 0.262), 0.160), ((0, 0.14, 0.285), 0.165),
             ((0, 0.30, 0.335), 0.146), ((0, 0.38, 0.380), 0.124)], k=0, sx=1.06)
    v.chain([((0, -0.35, 0.325), 0.056), ((0, -0.05, 0.370), 0.062), ((0, 0.20, 0.408), 0.070), ((0, 0.36, 0.472), 0.070)], k=0.06, sx=1.25)   # échine
    v.ell((0, -0.03, 0.205), (0.172, 0.290, 0.115), k=0.05)                                            # ventre lourd
    v.ell((0.115, 0.275, 0.355), (0.070, 0.110, 0.098), k=0.045)                                       # épaule
    v.ell((0.110, -0.300, 0.300), (0.070, 0.110, 0.078), k=0.045)                                      # hanche
    return v


def corps():
    v = tronc().releve(_plaques, 0.03)
    m = fini(v, 760, 0.0085, lambda p, n: robe(p), limites=[(flanc, 0.18, 0.05)], doux=0.35, regul=0.25, nuance=0.13, etire=(1.0, 1.4, 1.0))
    return filets(m)


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.24, 0.355), 0.136), ((0, 0.36, 0.425), 0.124), ((0, 0.47, 0.505), 0.102), ((0, 0.590, 0.578), 0.075)], k=0, sx=0.98)
    v.chain([((0, 0.34, 0.325), 0.090), ((0, 0.48, 0.412), 0.070), ((0, 0.63, 0.500), 0.046), ((0, 0.71, 0.514), 0.026)], k=0.05, sx=0.95)       # fanon
    v.chain([((0.070, 0.34, 0.325), 0.038), ((0.066, 0.45, 0.405), 0.030), ((0.045, 0.58, 0.482), 0.018)], k=0.008)      # repli de gorge
    v.cut_chain([((0.135, 0.35, 0.375), 0.012), ((0.100, 0.46, 0.438), 0.011), ((0.066, 0.56, 0.492), 0.008)], k=0.010)
    return v


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
    return _tout


_tout = None


def cou():
    v = encolure().releve(_plaques, 0.03)

    def col(p, n=None):
        ombre = pas(0.555, 0.590, p.y) * pas(0.640, 0.610, p.z)                  # la tête sort d'un pli
        return mix(robe(p), NOIR, 0.62 * ombre)
    m = filets(fini(v, 620, 0.0065, col, limites=[(flanc, 0.18, 0.04)], doux=0.4, regul=0.3, nuance=0.13, etire=(1.0, 1.3, 1.0)))
    # Jupe : grandes plaques pointues couchées vers l'arrière et le bas, qui débordent sur la gorge ; un second rang au-dessus
    t, plaques = ensemble(), []
    P = lambda y, dz, h: ((0.16, y, float(_flanc(y)) + dz), h)
    for y, l, k, c in ((0.500, 0.050, 0.72, BRUN_SOMBRE), (0.445, 0.058, 0.85, BRUN), (0.385, 0.062, 1.0, BRUN_SOMBRE), (0.320, 0.064, 1.05, BRUN), (0.255, 0.066, 1.0, BRUN_SOMBRE)):
        plaques.append(([P(y + 0.055, 0.052 * k, 0.001), P(y + 0.052 * k, 0.012 * k, 0.007), P(y - 0.012, -0.042 * k, 0.024), P(y - 0.032, 0.008 * k, 0.017), P(y + l - 0.075, 0.062 * k, 0.003)],
                        mix(c, BRUN_CLAIR, 0.42)))
    for y, k, c in ((0.470, 0.7, BRUN), (0.412, 0.9, BRUN_SOMBRE), (0.350, 1.0, BRUN), (0.285, 1.0, BRUN_SOMBRE)):
        plaques.append(([P(y + 0.050, 0.105 * k, 0.001), P(y + 0.048 * k, 0.062 * k, 0.005), P(y - 0.020, 0.026 * k, 0.012), P(y - 0.040, 0.070 * k, 0.008), P(y - 0.018, 0.118 * k, 0.001)],
                        mix(c, BRUN_CLAIR, 0.30)))
    g = pan(t, plaques)
    m.add(g.both())
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0545, 0.706, 0.5700)
OREILLE = (0.0700, 0.600, 0.545)

# Bouche : longue ligne qui remonte à la commissure, plonge sous l'œil puis file vers le bout du museau.
_levre = courbe([(0.50, 0.512), (0.585, 0.512), (0.625, 0.5145), (0.665, 0.5125), (0.71, 0.5045), (0.76, 0.4965), (0.82, 0.4930), (0.90, 0.4960)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.610, 0.556), (0.074, 0.095, 0.066), k=0)                                                 # arrière du crâne
    v.chain([((0, 0.640, 0.560), 0.058), ((0, 0.730, 0.545), 0.050), ((0, 0.820, 0.528), 0.0435), ((0, 0.848, 0.525), 0.0405)], k=0.02, sx=1.02)
    v.ell((0.052, 0.620, 0.528), (0.030, 0.060, 0.042), k=0.02)                                            # muscle de la joue
    v.chain([((0.036, 0.66, 0.512), 0.034), ((0.030, 0.76, 0.502), 0.028), ((0.016, 0.845, 0.500), 0.026)], k=0.015)  # lèvre
    v.chain([((0.050, 0.590, 0.588), 0.016), ((0.052, 0.650, 0.590), 0.020), ((0.060, 0.706, 0.5945), 0.0175), ((0.042, 0.758, 0.570), 0.013)], k=0.009) # arcade
    v.chain([((0.022, 0.745, 0.565), 0.018), ((0.018, 0.830, 0.540), 0.016)], k=0.018)                    # bord du chanfrein
    v.cut_ell((0.070, 0.706, 0.568), (0.020, 0.026, 0.0165), k=0.006)                                      # orbite
    v.cut_chain([((0.078, 0.735, 0.540), 0.010), ((0.062, 0.810, 0.530), 0.008)], k=0.016)               # creux du museau
    v.plane((0, 0.70, 0.6060), (0, 0.42, 1), k=0.012)
    v.plane((0, 0.60, 0.6170), (0, 0.0, 1), k=0.015)
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    return v


def tete():
    v = crane()
    levre = lambda p: p.z - lev(p.y) - 0.0030
    bas = lambda p: p.z - lev(p.y) - 0.013 - 0.004 * math.sin(150 * p.y)
    tempe = lambda p: min(p.z - (0.578 + 0.10 * (0.62 - p.y)), 0.598 - p.z, 0.668 - p.y, abs(p.x) - 0.045)

    def face(p, n):
        if levre(p) < 0 or n.z < -0.75:
            return NOIR
        k = _al((p.x * 2, p.y * 2, p.z * 2), 3)
        if bas(p) < 0:
            return mix(mix(CRANE_CLAIR, OCRE_CLAIR, 0.55), ARDOISE, 0.35 * max(0.0, -k))
        if tempe(p) > 0:
            return mix(ARDOISE, NOIR, 0.10)
        c = mix(CRANE, CRANE_CLAIR, 0.7 * max(0.0, k)) if k > 0 else mix(CRANE, ARDOISE, -0.9 * k)
        c = mix(c, BRUN, 0.45 * pas(0.575, 0.60, p.z) * pas(0.68, 0.60, p.y))
        return mix(c, ARDOISE, 0.55 * pas(0.60, 0.53, p.z) * pas(0.77, 0.70, p.y) * pas(0.60, 0.66, p.y))
    m = fini(v, 1000, 0.0040, face, doux=0.35, nuance=0.08, regul=0.45, limites=[levre, (bas, 0.2, 0.012), (tempe, 0.15, 0.02)])
    ids = mosaique(m, lambda p: 0.017 if p.y > 0.77 or p.z < 0.53 else 0.027, lambda p, n: levre(p) > 0.001 and p.y > 0.555, graine=2, ecart=0.20)
    m.add(nervures(m, 0.0014, eclat=0.42, mini=0.003, groupes=ids))                                     # joints d'écailles
    for cote in (1, -1):                                                                                # narines : trou cerné d'un bourrelet
        q, n = v.poser((0.045 * cote, 0.833, 0.5375))
        m.add(trou(q, n, (0.0, -0.45, 1.0), 0.0060, CRANE_CLAIR, 1.25))
    # dents en lames, cachées par la lèvre
    d = Geo()
    for i in range(1, 6):
        y = 0.835 - i * 0.034
        x = 0.026 + 0.012 * pas(0.84, 0.72, y)
        d.add(griffe((x, y, lev(y) + 0.004), (x, y - 0.005, lev(y) - 0.0125), 0.0050, col=OS_C, pointe=OS_C, haut=(0, 1, 0), plat=0.45))
    m.add(d.both())
    # langue fourchue
    m.add(langue())
    return m


OS_C = srgb("#d4c8a8")


def langue():
    base = [(0, 0.835, 0.4945), (0, 0.868, 0.4930), (0, 0.893, 0.4830), (0, 0.914, 0.4660), (0, 0.931, 0.4450), (0, 0.941, 0.4290)]
    g = lisere(base, [0.0080, 0.0080, 0.0072, 0.0064, 0.0058, 0.0040], ROSE, sx=1.2, n=6)
    for s in (1, -1):
        g.add(lisere([(0.0020 * s, 0.929, 0.4480), (0.0058 * s, 0.944, 0.4260), (0.0115 * s, 0.956, 0.4010), (0.0190 * s, 0.963, 0.3770), (0.0270 * s, 0.966, 0.3560)],
                     [0.0036, 0.0042, 0.0035, 0.0024, 0.0005], ROSE))
    return g


def bouche():
    v = Volume()
    v.chain([((0.048, 0.580, 0.508), 0.026), ((0.041, 0.68, 0.497), 0.024), ((0.030, 0.77, 0.485), 0.020), ((0.012, 0.838, 0.479), 0.0175)], k=0)
    v.chain([((0, 0.60, 0.494), 0.030), ((0, 0.72, 0.481), 0.026), ((0, 0.832, 0.478), 0.019)], k=0.02)
    v.tranche(lambda p: _levre(p[..., 1]) - 0.0004 - p[..., 2], k=0.002)
    bord = lambda p: p.z - lev(p.y) + 0.0032

    def col(p, n):
        if bord(p) > 0:
            return NOIR
        k = _al((p.x * 2, p.y * 2, p.z * 2), 5)
        c = mix(OCRE, OCRE_CLAIR, 0.5 + 0.5 * k) if k > -0.3 else mix(OCRE_SOMBRE, ARDOISE, 0.4)
        return mix(c, CRANE_CLAIR, 0.35 * pas(-0.018, -0.006, bord(p)))
    m = fini(v, 320, 0.0040, col, limites=[bord], doux=0.4, nuance=0.08, regul=0.4)
    ids = mosaique(m, 0.021, lambda p, n: bord(p) < 0 and p.y > 0.60, graine=5, ecart=0.22)
    m.add(nervures(m, 0.0016, eclat=0.42, mini=0.004, groupes=ids, ou=lambda p: p.z > 0.466 or abs(p.x) > 0.02))
    d = Geo()
    for i in range(1, 5):
        y = 0.824 - i * 0.034
        x = 0.020 + 0.012 * pas(0.83, 0.70, y)
        d.add(griffe((x, y, lev(y) - 0.006), (x, y - 0.004, lev(y) + 0.0100), 0.0042, col=OS_C, pointe=OS_C, haut=(0, 1, 0), plat=0.45))
    m.add(d.both())
    return m


def yeux():
    """Œil gauche : globe ambré, pupille ronde, anneau de paupières ardoise. x sort de la tête."""
    return oeil_rond(0.0168, IRIS=srgb("#c47d20"), IRIS2=srgb("#7a3f10"), PAUP=srgb("#4b403d"), PAUP2=srgb("#7b6c66"), haut=0.36, pupille=14)


def oeil_rond(R, IRIS, IRIS2, PAUP, PAUP2, pupille=11, ovale=0.82, haut=0.25):
    """Globe enchâssé dans deux anneaux de paupière. haut : la paupière du haut descend sur l'iris (regard dur)."""
    g = Geo()
    cx, N = -R * 0.62, 14

    def anneau(a, k, col):
        t = math.radians(a)
        x, q = cx + R * k * math.cos(t), R * k * math.sin(t)
        return [g.vert((x, q * math.cos(2 * math.pi * j / N), q * math.sin(2 * math.pi * j / N)), col) for j in range(N)]

    def bande(a, b):
        for j in range(N):
            k = (j + 1) % N
            g.face((a[j], b[j], b[k]), DUR); g.face((a[j], b[k], a[k]), DUR)
    r = [anneau(14, 1.02, IRIS), anneau(28, 1.01, IRIS), anneau(38, 1.0, IRIS2), anneau(50, 1.0, NOIR), anneau(80, 1.0, NOIR)]
    for a, b in zip(r, r[1:]):
        bande(a, b)
    for a, x, col in ((anneau(14, 1.02, IRIS), cx + R * 1.02, IRIS), (anneau(pupille * 1.35, 1.05, NOIR), cx + R * 1.06, NOIR)):
        c = g.vert((x, 0, 0), col)
        for j in range(N):
            g.face((c, a[j], a[(j + 1) % N]), DUR)
    d = Vector((0.88, 0.22, 0.42)).normalized()
    c = Vector((cx, 0, 0)) + d * R * 1.07
    e1 = d.cross(Vector((0, 0, 1))).normalized() * R * 0.12
    e2 = d.cross(e1).normalized() * R * 0.12
    g.face([g.vert(c + w, (0.85, 0.83, 0.75)) for w in (e1, e2, -e1, -e2)], DUR)
    # paupières : tore à quatre pans, ovale, le haut plus bas
    secs = []
    for j in range(N):
        t = 2 * math.pi * j / N
        y, z = math.cos(t), math.sin(t) * ovale
        z2 = z * (1 - haut) if z > 0 else z
        P = lambda k, x: (x, y * R * k, z2 * R * k)
        secs.append([P(0.80, cx + R * 0.70), P(0.88, cx + R * 1.02), P(1.22, cx + R * 0.86), P(1.52, cx + R * 0.30), P(1.1, cx - R * 0.1)])
    m = cage(secs + [secs[0]], DUR, ferme=False)
    vv = [PAUP, PAUP2, PAUP, PAUP, NOIR]
    m.c = [vv[i % 5] for i in range(len(m.v))]
    return g.add(m)


def oreilles():
    """Tympan : ovale sombre cerné d'un bourrelet, à plat derrière la joue. Origine : le conduit."""
    return trou(OREILLE, (0.94, -0.30, 0.10), (0.0, -0.25, 1.0), 0.0074, CRANE, 1.45)


def trou(o, n, haut, r0, bord, ovale):
    """Ouverture sombre cernée d'un bourrelet de peau, posée sur la chair (tympan, narine)."""
    o, n, a = np.asarray(o, float), np.array(n, float), np.array(haut, float)
    n /= np.linalg.norm(n)
    a -= n * a.dot(n); a /= np.linalg.norm(a)
    b = np.cross(n, a)
    secs, N = [], 10
    for j in range(N):
        t = 2 * math.pi * j / N
        d = a * math.cos(t) * ovale + b * math.sin(t)
        secs.append([o + d * r0 * r + n * r0 * h for r, h in ((0.95, 0.30), (1.06, 0.70), (1.65, 0.42), (2.0, -0.8))])
    m = cage(secs + [secs[0]], ROBE, ferme=False)
    for k in range(len(m.f)):
        m.fc[k] = [mix(NOIR, ARDOISE, 0.3), bord, mix(bord, ARDOISE, 0.4), NOIR][(k // 2) % 4]
    c = m.vert(o + n * r0 * 0.30, NOIR)
    r = [m.vert(s[0], NOIR) for s in secs]
    for j in range(N):
        i, k = r[j], r[(j + 1) % N]
        t = (c, i, k) if (m.v[i] - m.v[c]).cross(m.v[k] - m.v[c]).dot(Vector(n)) > 0 else (c, k, i)
        m.fc[len(m.f)] = NOIR
        m.face(t, ROBE)
    return pose(m)


# ----------------------------------------------------------------------------- pattes
def _patte(cx, cy, tz, doigts, dos):
    """Pied étalé, cinq doigts à longues griffes. (cx, cy) : aplomb de la cheville ; doigts : (angle, longueur, rayon)."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.025), 0.056), ((cx + 0.002, cy + 0.018, 0.050), 0.058)], k=0)
    v.ell((cx + 0.004, cy + 0.045, 0.036), (0.070, 0.062, 0.036), k=0.03)
    bouts = []
    for ang, L, r in doigts:
        a = math.radians(ang)
        d = np.array((math.sin(a), math.cos(a), 0.0))
        o = np.array((cx + 0.003, cy + 0.030, 0.0)) + d * 0.030
        v.chain([(tuple(o + (0, 0, 0.040)), r * 1.15), (tuple(o + d * L * 0.55 + (0, 0, 0.046)), r * 1.02), (tuple(o + d * L + (0, 0, 0.026)), r * 0.92)], k=0.006)
        bouts.append((o + d * L, d, r))
    v.plane((0, 0, 0.0015), (0, 0, -1), k=0.002)

    def col(p, n):
        if p.z < 0.004:
            return NOIR
        loin = min(np.linalg.norm(np.array((p.x, p.y)) - b[0][:2]) for b in bouts)
        return mix(mix(patte_col(p, n), ARDOISE, 0.35), mix(ARDOISE_CLAIRE, BRUN_CLAIR, 0.6), 0.14 * pas(0.026, 0.012, loin))
    m = fini(v, 440, 0.0042, col, doux=0.25, regul=0.10, nuance=0.12)
    filets(m)
    for o, d, r in bouts:
        b = o + d * r * 0.45 + (0, 0, 0.026)
        m.add(griffe(b, b + d * 0.058 + (0, 0, -0.0255), 0.0150, plat=0.62, courbe_=0.62, col=GRIFFE_C, pointe=GRIFFE_P))
    return m


def haut_avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.040, 0.275, 0.335), (0.075, 0.095, 0.095), k=0, pitch=25)                          # deltoïde
    return u.chain([((x - 0.010, 0.280, 0.325), 0.082), ((x + 0.030, 0.190, 0.245), 0.070)], k=0.04)


def bas_avant():
    x = EPAULE[0]
    return Volume(sym=False).chain([((x + 0.030, 0.185, 0.248), 0.072), ((x + 0.038, 0.195, 0.180), 0.071), ((x + 0.036, 0.225, 0.110), 0.056), ((x + 0.035, 0.240, 0.070), 0.053)], k=0)


def haut_arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.030, -0.295, 0.285), (0.078, 0.105, 0.098), k=0, pitch=-20)
    return u.chain([((x - 0.010, -0.290, 0.285), 0.082), ((x + 0.028, -0.225, 0.218), 0.072)], k=0.04)


def bas_arriere():
    x = HANCHE[0]
    return Volume(sym=False).chain([((x + 0.028, -0.225, 0.220), 0.072), ((x + 0.032, -0.270, 0.165), 0.067), ((x + 0.034, -0.325, 0.105), 0.055), ((x + 0.034, -0.345, 0.065), 0.052)], k=0)


def _membre(u, b, cheville, doigts):
    """Haut et bas à grands plans, cernés d'un filet clair hors des plis, et pied griffu."""
    haut = fini(u, 120, 0.0070, patte_col, doux=0.5, regul=0.45, nuance=0.14)
    bas = fini(b, 110, 0.0060, patte_col, doux=0.4, regul=0.45, nuance=0.14)
    return filets(haut), filets(bas), _patte(cheville[0] + 0.040, cheville[1] + 0.003, cheville[2], doigts, 0)


def avant():
    return _membre(haut_avant(), bas_avant(), POIGNET, [(-48, 0.052, 0.0190), (-20, 0.075, 0.0200), (6, 0.082, 0.0205), (32, 0.075, 0.0200), (62, 0.055, 0.0185)])


def arriere():
    return _membre(haut_arriere(), bas_arriere(), CHEVILLE, [(-50, 0.045, 0.0180), (-22, 0.066, 0.0195), (6, 0.078, 0.0200), (34, 0.074, 0.0195), (66, 0.055, 0.0180)])


# ----------------------------------------------------------------------------- queue
PTS_QUEUE = [((0, -0.30, 0.270), 0.116), ((-0.010, -0.44, 0.255), 0.110), ((-0.055, -0.565, 0.215), 0.097), ((-0.125, -0.665, 0.170), 0.083),
             ((-0.215, -0.735, 0.132), 0.069), ((-0.320, -0.775, 0.105), 0.057), ((-0.420, -0.770, 0.088), 0.048), ((-0.530, -0.720, 0.075), 0.040),
             ((-0.620, -0.630, 0.066), 0.033), ((-0.685, -0.510, 0.058), 0.026), ((-0.715, -0.370, 0.050), 0.018), ((-0.710, -0.220, 0.042), 0.005)]
_axe = np.array([p[:2] for p, _ in PTS_QUEUE])
_long = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(_axe, axis=0), axis=1))])


def deroule(p):
    """Point de la queue ramené sur une queue droite (y = -0,30 - longueur), pour que la robe suive la courbe."""
    q, best = np.array((p.x, p.y)), None
    for i in range(len(_axe) - 1):
        e = _axe[i + 1] - _axe[i]
        t = min(1.0, max(0.0, float((q - _axe[i]) @ e / (e @ e))))
        d = float(np.linalg.norm(q - _axe[i] - t * e))
        if best is None or d < best[0]:
            best = (d, _long[i] + t * (_long[i + 1] - _long[i]))
    return Vector((best[0], -0.30 - best[1], p.z))


def chaine_queue(a=0, b=12):
    return Volume(sym=False).chain(PTS_QUEUE[a:b], k=0)


def queue():
    """Roulée au sol vers la droite, comme sur l'artwork ; le jeu la déroule quand l'animal avance (UpdateSecondary)."""
    segs = []
    for a, b, tris in ((0, 4, 210), (3, 6, 130), (5, 12, 210)):
        s = chaine_queue(a, b)
        segs.append(filets(fini(s, tris, 0.0075, lambda p, n: robe(deroule(p)), limites=[(lambda p: flanc(deroule(p)), 0.18, 0.05)] if a < 5 else [],
                                doux=0.3, regul=0.35, nuance=0.17)))
    return segs


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=20, roll=6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", (0, 0, 0.425)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", (0, TETE[1] + AVANCEE[0], TETE[2] + AVANCEE[1]))])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")],
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.045, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.045, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
