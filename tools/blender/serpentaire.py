"""Serpentaire : modèle définitif, d'après l'artwork 16 (en haut à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (320 px d'origine par mètre) : crâne 1,265 m, œil 1,21, dos 0,95, ventre 0,67, talon 0,46.
Un rapace monté sur des échasses : il marche tout le jour et tue du pied. Corps en fuseau, culotte noire, tarses nus, huppe en plumes d'écritoire.
"""
from atelier import *
from oiseau import *
from oiseau import _hasard

A = "serpentaire"

GRIS = srgb("#8f8a8f")
GRIS_C = srgb("#a9a3a5")
GRIS_S = srgb("#69656c")
CREME = srgb("#d0c5bc")
IVOIRE = srgb("#b8aa9f")
OMBRE = srgb("#8a7c71")
SUIE = srgb("#2c272a")
CHARBON = srgb("#413a3d")
FACE = srgb("#c4581f")
BRAISE = srgb("#9c3a14")
CIRE = srgb("#d18f35")
BEC = srgb("#a3a3a2")
CORNE = srgb("#454448")
ROSE = srgb("#b58d80")
ROSE_S = srgb("#8a6259")
GRIFFE = srgb("#1f1b1d")

HANCHE, GENOU, CHEVILLE = (0.070, 0.045, 0.735), (0.074, -0.040, 0.462), (0.078, 0.035, 0.055)
COU, TETE, QUEUE, CORPS = (0, 0.215, 0.930), (0, 0.300, 1.150), (0, -0.215, 0.755), (0, 0, 0.80)
MACHOIRE = (0, 0.392, 1.166)
Q2, Q3 = (0, -0.360, 0.605), (0, -0.500, 0.470)
DOS = (0, 0.060, 0.912)
AILE, MAIN = (0.092, 0.150, 0.925), (0.430, 0.175, 1.075)
OEIL = (0.0440, 0.3785, 1.2090)
OREILLE = (0.040, 0.330, 1.225)


def ligne(z):
    """Limite entre le manteau gris (derrière) et le poitrail ivoire (devant)."""
    return float(courbe([(0.66, -0.16), (0.74, -0.06), (0.82, 0.060), (0.90, 0.120), (0.98, 0.165), (1.06, 0.170)])(z))


def ivoire(p):
    c = mix(IVOIRE, CREME, 0.55 + 0.45 * ondule(p, 2, 2.2))
    return mix(c, OMBRE, 0.45 * pas(0.78, 0.66, p.z))


def gris(p):
    return mix(GRIS, GRIS_C, 0.45 + 0.45 * ondule(p, 1, 2.2))


def noir(p):
    return mix(SUIE, CHARBON, 0.45 + 0.45 * ondule(p, 4, 1.6))


def robe(p):
    d = p.y - ligne(p.z) + 0.014 * ondule(p, 3, 1.5)
    if d > 0:
        return ivoire(p)
    return mix(gris(p), GRIS_S, 0.6 * pas(-0.10, -0.24, p.y))


def tronc():
    v = Volume()
    v.chain([((0, 0.195, 0.865), 0.122), ((0, 0.085, 0.805), 0.132), ((0, -0.060, 0.775), 0.108), ((0, -0.215, 0.725), 0.062)], k=0, sx=0.88)
    v.ell((0.070, 0.130, 0.860), (0.050, 0.105, 0.085), k=0.05)
    v.chain([((0, 0.130, 0.925), 0.075), ((0, -0.010, 0.870), 0.070), ((0, -0.190, 0.765), 0.045)], k=0.06)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.200, 0.925), 0.112), ((0, 0.250, 1.010), 0.082), ((0, 0.280, 1.080), 0.060), ((0, 0.305, 1.150), 0.050)], k=0.02, sx=0.92)
    return v


def crane():
    v = Volume()
    v.ell((0, 0.334, 1.206), (0.0480, 0.080, 0.0530), k=0, pitch=-9)
    v.ell((0, 0.362, 1.222), (0.0360, 0.050, 0.0260), k=0.02, pitch=-20)
    v.chain([((0, 0.375, 1.196), 0.0380), ((0, 0.408, 1.186), 0.0250)], k=0.02, sx=0.92)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.04)
        _tout.ajoute(crane(), 0.02)
    return _tout


def corps():
    v = tronc()
    m = fini(v, 300, 0.010, lambda p, n: mix(robe(p), OMBRE, 0.22), doux=0.7, regul=0.0, nuance=0.09)
    # grandes lames du poitrail, couchées vers le bas et l'arrière, comme taillées au ciseau
    r = plumage(lambda p, n: 1.0 if p.z < 0.965 else 0.0, 0.132, 0.098, lambda p: (0.1 * p.x / 0.1, -0.75 - 0.9 * pas(0.14, -0.05, p.y), -1.0), robe, k=0.84, ecart=0.18, leve=0.0, desordre=0.04, pas=(0.50, 0.82), colle=1.0, enfonce=0.008)
    m.add(meches(v, r, nuage(v, 0.011), 3, ensemble()))
    return m


def cou():
    v = encolure()
    m = fini(v, 210, 0.009, lambda p, n: mix(robe(p), OMBRE, 0.20), doux=0.7, regul=0.0, nuance=0.08)
    r = plumage(lambda p, n: 1.0 if 0.900 < p.z < 1.135 else 0.0, lambda p: 0.125 - 0.060 * pas(0.98, 1.12, p.z), lambda p: 0.066 - 0.028 * pas(0.98, 1.12, p.z), lambda p: (0.1 * p.x / 0.08, -0.38, -1.0), robe, k=0.84, ecart=0.18, leve=0.0, desordre=0.04, pas=(0.46, 0.80), colle=1.0, enfonce=0.007)
    m.add(meches(v, r, nuage(v, 0.009), 4, ensemble()))
    return m


def masque(p):
    """Positif dans la peau nue orange : de l'arrière de l'œil à la racine du bec, en amande."""
    y = (p.y - 0.392) / 0.048
    haut = 1.2235 - 0.010 * y - 0.014 * max(0.0, y)
    bas = 1.1790 + 0.010 * max(0.0, -y) + 0.002 * y
    return min(haut - p.z, p.z - bas, (p.y - 0.345 - 14.0 * (p.z - 1.2040) ** 2) * 0.8)


def tete():
    v = crane()

    def face(p, n):
        if masque(p) > 0:
            c = mix(FACE, BRAISE, 0.30 + 0.35 * ondule(p, 4, 0.5))
            c = mix(c, CIRE, 0.75 * pas(0.398, 0.420, p.y))
            return mix(c, BRAISE, 0.65 * pas(0.022, 0.012, math.hypot(p.y - OEIL[1], p.z - OEIL[2])))
        if p.z > (1.222 - 0.12 * (0.36 - p.y) if p.y < 0.36 else 1.200):
            return mix(GRIS_C, GRIS, 0.35 + 0.35 * ondule(p, 6, 0.8))
        return mix(CREME, IVOIRE, 0.25 + 0.35 * ondule(p, 5, 0.8))
    m = fini(v, 560, 0.0034, face, doux=0.4, nuance=0.09, regul=0.05, limites=[(masque, 0.10, 0.008)])
    # bec : cire orangée, puis corne pâle en crochet profond
    axe = lisse([(0, 0.396, 1.1880, 0.0200), (0, 0.418, 1.1850, 0.0205), (0, 0.437, 1.1795, 0.0200), (0, 0.454, 1.1670, 0.0172), (0, 0.4640, 1.1470, 0.0112), (0, 0.4635, 1.1180, 0.0005)], 2)

    def corne(t, j, p):
        if p.y < 0.4260 + 0.25 * (p.z - 1.180):
            return mix(CIRE, FACE, 0.45 if j in (2, 3, 4) else 0.15)
        return mix(mix(BEC, CREME, 0.35 if j in (0, 1, 7) else 0.0), CORNE, 0.75 * pas(0.70, 1.0, t))
    sec = [(1.0, 0.0), (0.72, 0.42), (0.05, 0.66), (-0.80, 0.58), (-0.98, 0.0), (-0.80, -0.58), (0.05, -0.66), (0.72, -0.42)]
    m.add(boudin(axe, corne, section=sec, axe=(0, 0, 1), nuance=0.05))
    for s in (1, -1):
        # commissure, narine, arcade
        m.add(boudin([(0.0370 * s, 0.366, 1.1770, 0.0006), (0.0345 * s, 0.380, 1.1745, 0.0040), (0.0255 * s, 0.402, 1.1720, 0.0052), (0.0160 * s, 0.424, 1.1700, 0.0046), (0.0090 * s, 0.444, 1.1660, 0.0006)],
                     lambda t, j, p: mix(CIRE, FACE, 0.35), n=5, axe=(0, 0, 1), nuance=0.05))
        m.add(boudin([(0.0118 * s, 0.4200, 1.1880, 0.0005), (0.0134 * s, 0.4240, 1.1895, 0.0036), (0.0128 * s, 0.4285, 1.1900, 0.0032), (0.0114 * s, 0.4320, 1.1900, 0.0004)], lambda t, j, p: GRIFFE, n=5, axe=(1, 0, 0), nuance=0.0))
        m.add(boudin(lisse([(0.0205 * s, 0.4150, 1.2060, 0.0010), (0.0310 * s, 0.4000, 1.2185, 0.0080), (0.0400 * s, 0.3800, 1.2270, 0.0105), (0.0445 * s, 0.3560, 1.2290, 0.0085), (0.0450 * s, 0.3340, 1.2260, 0.0010)], 2),
                     lambda t, j, p: mix(GRIS_C, GRIS, 0.2 if j in (0, 1) else 0.75), n=6, plat=0.7, axe=(1, 0, 0), mat=POIL, nuance=0.07))
    r = plumage(lambda p, n: 1.0 if masque(p) < -0.010 and p.y < 0.352 and p.z < 1.252 else 0.0, 0.056, 0.036, lambda p: (0.3 * p.x / 0.05, -1.0, -0.62), lambda p: mix(GRIS_C, GRIS, 0.4) if p.z > 1.226 - 0.12 * (0.36 - p.y) else mix(CREME, IVOIRE, 0.3 + 0.3 * ondule(p, 7, 0.8)),
                k=0.84, ecart=0.18, leve=0.0, enfonce=0.008, courbure=0.03, desordre=0.04, pas=(0.42, 0.72), colle=1.0)
    m.add(meches(v, r, nuage(v, 0.005), 5, ensemble()))
    # huppe : longues plumes noires en éventail derrière la nuque, minces à la base, en rame au bout
    rame = [(0.0, 0.26), (0.30, 0.34), (0.55, 0.74), (0.76, 1.0), (0.92, 0.62)]
    for i, (x, y, z, bx, by, bz, W) in enumerate([
            (0.000, 0.285, 1.250, 0.000, 0.185, 1.330, 0.026), (0.012, 0.290, 1.247, 0.034, 0.085, 1.326, 0.030), (-0.012, 0.288, 1.244, -0.040, 0.060, 1.300, 0.030),
            (0.020, 0.280, 1.236, 0.058, 0.010, 1.268, 0.033), (-0.020, 0.280, 1.230, -0.056, 0.000, 1.236, 0.033), (0.026, 0.276, 1.220, 0.066, -0.005, 1.196, 0.034), (-0.026, 0.274, 1.212, -0.064, 0.012, 1.150, 0.034),
            (0.026, 0.268, 1.198, 0.056, 0.050, 1.094, 0.034), (-0.025, 0.268, 1.190, -0.050, 0.078, 1.072, 0.032), (0.012, 0.262, 1.180, 0.026, 0.120, 1.064, 0.030)]):
        plume(m, (x, y, z), (bx, by - 0.012, bz), W * 0.80, (0.9 if x >= 0 else -0.9, 0.15, 0.45), mix(SUIE, CHARBON, 0.35 * (i % 2)), mix(SUIE, CHARBON, 0.5), rame, graine=i, epais=0.13, galbe=0.0, fleche=(0.014 + 0.008 * (i % 3)) * (1 if i < 8 else 0.6))
    return m


def bouche():
    v = Volume()
    v.chain([((0.006, 0.366, 1.1665), 0.0130), ((0, 0.392, 1.1680), 0.0100)], k=0, sx=1.10)
    v.tranche(lambda p: 1.1745 - p[..., 2], k=0.001)
    m = fini(v, 60, 0.0030, lambda p, n: mix(CORNE, srgb("#7a3a34"), 0.5) if n.z > 0.8 else mix(CREME, IVOIRE, 0.4), doux=0.4, nuance=0.06)
    sec = [(0.70, 0.62), (0.70, -0.62), (-0.35, -0.95), (-0.95, 0.0), (-0.35, 0.95)]
    m.add(boudin([(0, 0.386, 1.1690, 0.0112), (0, 0.410, 1.1690, 0.0116), (0, 0.430, 1.1680, 0.0098), (0, 0.441, 1.1660, 0.0062), (0, 0.4490, 1.1640, 0.0006)],
                 lambda t, j, p: CORNE if j == 0 else mix(CIRE, CREME, 0.45) if p.y < 0.405 else mix(BEC, CORNE, 0.15), section=sec, axe=(0, 0, 1), nuance=0.05))
    return m


def yeux():
    return oeil_rond(0.0190, srgb("#b3a45c"), srgb("#6a5828"), mix(BRAISE, SUIE, 0.45), pupille=0.40)


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, 0.050, 0.735), 0.072), ((x, 0.020, 0.625), 0.049), ((x + 0.003, -0.018, 0.525), 0.033), ((x + 0.004, -0.036, 0.478), 0.026)], k=0, sx=0.82)
    haut = fini(u, 110, 0.008, lambda p, n: mix(noir(p), SUIE, 0.3), doux=0.5, regul=0.0, nuance=0.10)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.500 < p.z < 0.790 else 0.0, 0.110, 0.056, lambda p: (0.10 * (p.x - x) / 0.05, -0.32, -1.0), noir, k=0.86, ecart=0.24, leve=0.01, pas=(0.42, 0.72), colle=1.0, enfonce=0.007), nuage(u, 0.008), 6))
    # tarse nu : écussons devant, talon noueux
    c = lambda t, j, p: mix(ROSE, ROSE_S, (0.0 if j in (0, 1, 6) else 0.45) + 0.24 * (int(t * 23) % 2))
    X = lambda y, z, r, e=0.0: (x + 0.004 + e, y, z, r)
    bas = Geo()
    bas.add(boudin(lisse([X(-0.028, 0.500, 0.0200), X(-0.042, 0.466, 0.0285), X(-0.036, 0.425, 0.0215), X(-0.016, 0.330, 0.0150), X(0.006, 0.210, 0.0140), X(0.025, 0.105, 0.0165), X(0.035, 0.055, 0.0215)], 4), c, n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, pied(CHEVILLE[0], CHEVILLE[1], CHEVILLE[2], lambda t, j, p: mix(ROSE, ROSE_S, 0.15 if j in (0, 1) else 0.55), GRIFFE, srgb("#5a5254"), k=1.10, doigts=((3, 0.092, 0.0165), (40, 0.080, 0.0155), (-38, 0.080, 0.0155), (178, 0.048, 0.0150)), griffe_=0.046)


def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.185, 0.755), 0.062), ((0, -0.280, 0.675), 0.046), ((0, -0.360, 0.605), 0.026)], k=0, sx=1.15)
    segs[0].add(fini(v, 60, 0.008, lambda p, n: mix(IVOIRE, OMBRE, 0.4), doux=0.5, nuance=0.08))
    segs[0].add(meches(v, plumage(lambda p, n: 1.0, 0.125, 0.066, lambda p: (0.2 * p.x / 0.06, -1.0, -0.90), lambda p: mix(gris(p), GRIS_S, 0.5) if p.z > 0.700 + 0.9 * (p.y + 0.260) else ivoire(p), k=0.74, ecart=0.22), nuage(v, 0.008), 2))
    n = np.array((0, 0.70, -0.72))        # le dessous regarde devant et vers le bas
    large = [(0.0, 0.42), (0.26, 0.86), (0.44, 1.0), (0.56, 1.0), (0.68, 0.98), (0.80, 0.96), (0.92, 0.80)]
    blanc = lambda i: (mix(CREME, IVOIRE, 0.25 + 0.3 * (i % 2)), mix(IVOIRE, GRIS_C, 0.35))
    # rectrices latérales : blanches, puis une large bande noire et un bout clair ; les plus externes sont les plus courtes
    for i in range(10):
        u = (2 * i - 9) / 9
        a = (0.034 * u, -0.265, 0.690 - 0.020 * abs(u))
        L = 1.0 - 0.34 * abs(u)
        b = (0.098 * u, -0.265 - 0.345 * L, 0.690 - 0.330 * L - 0.060 * abs(u))
        plume(segs[1], a, b, 0.068, n + np.array((1.1 * u, 0, 0)), SUIE, SUIE, large, graine=i, epais=0.05, barre=lambda k, i=i: blanc(i) if k < 3 else None)
    # couvertures sous la queue, longues et claires
    for i in range(6):
        u = (2 * i - 5) / 5
        plume(segs[0], (0.034 * u, -0.205, 0.690 - 0.02 * abs(u)), (0.074 * u, -0.445 + 0.03 * abs(u), 0.488 - 0.03 * abs(u)), 0.072, n + np.array((1.1 * u, 0, 0)), blanc(i)[0], None, COUVERTURE, graine=i + 20, epais=0.07)
    # les deux longues plumes du milieu : blanches, bout noir
    for s in (1, -1):
        plume(segs[2], (0.014 * s, -0.440, 0.530), (0.040 * s, -0.770 + 0.02 * (s < 0), 0.205 + 0.045 * (s < 0)), 0.050, n + np.array((1.0 * s, 0, 0)), SUIE, mix(SUIE, CHARBON, 0.4), [(0.0, 0.62), (0.22, 0.86), (0.44, 0.94), (0.64, 1.0), (0.78, 1.0), (0.90, 0.82)],
              graine=s + 3, epais=0.06, barre=lambda k: blanc(1) if k < 3 else None)
    return segs


def ailes():
    entre = lambda a, b, q, e: (lambda t, i: mix(a, b, q + e * (i % 2)))
    return aile(
        [(0.068, 0.150, 0.905, 0.034), AILE + (0.050,), (0.165, 0.137, 0.935, 0.050), (0.255, 0.117, 0.960, 0.045), (0.350, 0.145, 1.035, 0.042), MAIN + (0.042,), (0.462, 0.175, 1.068, 0.020)],
        [(0.396, 0.171, 1.060, 0.028), MAIN + (0.043,), (0.545, 0.140, 1.025, 0.033), (0.628, 0.110, 0.950, 0.018), (0.700, 0.075, 0.865, 0.001)],
        [(0.150, -0.065, 0.625), (0.255, -0.075, 0.590), (0.355, -0.081, 0.565), (0.445, -0.083, 0.550)],
        [(0.535, -0.127, 0.435), (0.635, -0.152, 0.381), (0.735, -0.175, 0.342), (0.824, -0.189, 0.337), (0.890, -0.193, 0.365), (0.938, -0.188, 0.425), (0.968, -0.172, 0.505), (0.970, -0.140, 0.605)],
        (0.096, 0.082, 0.122),
        dict(sec=entre(SUIE, CHARBON, 0.10, 0.45), pri=entre(SUIE, CHARBON, 0.00, 0.40), dessus=entre(SUIE, CHARBON, 0.15, 0.45),
             peau=lambda t, j, p: mix(GRIS, GRIS_C, 0.35) if j in (0, 1, 2, 7) else mix(GRIS, CREME, 0.4)),
        [(0.58, 0.46, entre(CREME, IVOIRE, 0.4, 0.4), entre(CHARBON, GRIS_S, 0.1, 0.4), 1), (0.42, 0.33, entre(CREME, IVOIRE, 0.1, 0.4), entre(CREME, IVOIRE, 0.3, 0.4), 1), (0.25, 0.20, entre(CREME, IVOIRE, 0.0, 0.3), entre(CREME, IVOIRE, 0.0, 0.3), 1),
         (0.66, 0.40, entre(GRIS_S, GRIS, 0.45, 0.40), entre(GRIS_S, CHARBON, 0.2, 0.4), -1), (0.44, 0.30, entre(GRIS, GRIS_C, 0.10, 0.45), entre(GRIS, GRIS_S, 0.1, 0.4), -1), (0.25, 0.20, entre(GRIS, GRIS_C, 0.45, 0.45), entre(GRIS, GRIS_C, 0.2, 0.4), -1)],
        [(0.525, -0.091, 0.530), (0.595, -0.099, 0.536), (0.660, -0.097, 0.560)], k=1.12, profil=DOIGT, charniere=(3, 40), alule=((0.535, 0.167, 1.042), (0.725, 0.085, 0.850), mix(GRIS_S, CHARBON, 0.35)), pli=Bouclier(0.88, biais=0.16, rangs=((0.26, 0.55), (0.16, 0.43), (0.06, 0.32))))


def dos():
    """Scapulaires : elles couvrent la racine des ailes repliées."""
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.135, 0.985), (0.046, 0.128, 0.968), (-0.046, 0.128, 0.968), (0.082, 0.118, 0.935), (-0.082, 0.118, 0.935),
                                   (0.026, 0.040, 0.945), (-0.026, 0.040, 0.945), (0.066, 0.028, 0.915), (-0.066, 0.028, 0.915), (0.000, -0.050, 0.905), (0.040, -0.060, 0.880), (-0.040, -0.060, 0.880)]):
        plume(g, (x, y, z), (x * 1.12, y - 0.150, z - 0.078), 0.092, (0.6 * x / 0.08, -0.42, 0.90), mix(GRIS, GRIS_C, 0.15 + 0.6 * (i % 2)) if i < 9 else mix(GRIS_S, GRIS, 0.4), None, COUVERTURE, graine=i, epais=0.08)
    return g


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=17, roll=6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.092, 0.200, 0.840)), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("arriere"):
        h, b, p = arriere()
        x = HANCHE[0]      # les articulations restent dans le plan de la hanche
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.030, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        b, m = ailes()
        r = lambda p: (-p[0], p[1], p[2])
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", b, AILE, None), ("Main_L", m, MAIN, "Aile_L"),
                             ("Aile_R", b.mirrored(), r(AILE), None), ("Main_R", m.mirrored(), r(MAIN), "Aile_R")])
    return a


def pieces():
    return animal().pieces
