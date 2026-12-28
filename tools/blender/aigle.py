"""Aigle royal : modèle définitif, d'après l'artwork 09 (en haut à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image : crâne 0,815 m, œil (0,295 ; 0,777), pointe du bec (0,41 ; 0,70), épaule d'aile 0,60, poignet
(x 0,47 ; z 0,665), rémiges jusqu'à x 0,97 et presque au sol. Bipède : pas de membre avant, les ailes sont la pièce de dos.
Chaque aile a deux articulations : « Aile_L » à l'épaule, « Main_L » au poignet (rémiges primaires) ; de même à droite.
"""
import math

import numpy as np

from atelier import *

A = "aigle"

# ----------------------------------------------------------------------------- plumage
NOIR = srgb("#14100e")
OR = srgb("#bc865a")          # crâne et nuque
FAUVE = srgb("#8d5b3e")       # nuque basse, bord d'aile
ROUILLE = srgb("#694530")     # culottes, couvertures
BRUN = srgb("#46352d")        # poitrine
SOMBRE = srgb("#2a201c")      # ventre, rémiges
MAUVE = srgb("#604e4a")       # dessus d'aile
PALE = srgb("#937d69")        # base des rémiges
CREME = srgb("#c5a98f")       # bord de queue
JAUNE = srgb("#e0a92c")
OCRE = srgb("#b57a1d")
BEC = srgb("#77727a")
SERRE = srgb("#2e2a2d")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.110, -0.035, 0.375), (0.110, 0.040, 0.235), (0.110, -0.020, 0.062)
COU, TETE, QUEUE, CORPS = (0, 0.105, 0.590), (0, 0.205, 0.735), (0, -0.215, 0.305), (0, 0, 0.42)
MACHOIRE = (0, 0.285, 0.738)
Q2, Q3 = (0, -0.265, 0.262), (0, -0.310, 0.225)
DOS = (0, -0.02, 0.565)
AILE, MAIN = (0.100, 0.035, 0.590), (0.470, 0.085, 0.655)


def _al(p, g):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, a = abs(p.x), g * 1.7
    return 0.5 * (math.sin(21 * p.y + 17 * p.z + a) * math.cos(19 * p.z - 14 * x + 2.1 * a) + math.sin(37 * p.y - 31 * p.z + 3.3 * a + 19 * x))


def robe(p):
    """Poitrine brune à reflets rouille, ventre et flancs presque noirs."""
    c = mix(BRUN, ROUILLE, (0.30 + 0.55 * _al(p, 1)) * pas(0.06, 0.20, p.y))
    c = mix(c, SOMBRE, 0.85 * pas(0.44, 0.30, p.z + 0.03 * _al(p, 2)))
    return mix(c, MAUVE, 0.55 * pas(0.10, -0.02, p.y) * pas(0.44, 0.54, p.z))


def _hasard(p):
    """Tirage stable de 0 à 1 : deux plumes voisines n'ont pas le même ton."""
    v = math.sin(p.x * 127.1 + p.y * 311.7 + p.z * 74.7) * 43758.5453
    return v - math.floor(v)


def _teinte(couleur, k=0.45, ecart=0.48):
    def f(p):
        c = tuple(x * (0.98 - ecart / 2 + ecart * _hasard(p)) for x in couleur(p)[:3])
        return mix((0, 0, 0), c, k), tuple(min(1.0, x * 1.14) for x in c)
    return f


def _plumes(ou, long, large, sens, couleur, k=0.45, ecart=0.48, **kw):
    d = dict(leve=0.07, epais=0.10, pas=(0.38, 0.66), droit=True, courbure=0.03, desordre=0.08, forme="meche", enfonce=0.004, nuance=0.13)
    d.update(kw)
    return Pelage(ou=ou, sens=sens, long=long, large=large, couleur=_teinte(couleur, k, ecart), **d)


# ----------------------------------------------------------------------------- une plume d'aile ou de queue
REMIGE = [(0.0, 0.40), (0.30, 0.85), (0.76, 1.0), (0.92, 0.62)]
COUVERTURE = [(0.0, 0.55), (0.48, 1.0), (0.80, 0.70)]


def plume(g, base, bout, W, face, c, dos=None, profil=REMIGE, epais=0.07, galbe=0.0, graine=0):
    """Plume fermée à quatre pans autour du rachis, belle des deux côtés. face : direction regardée par le devant.

    galbe : flèche de la plume vers l'arrière, en part de la longueur. dos : couleur de l'autre face."""
    a, b = np.asarray(base, float), np.asarray(bout, float)
    ax = b - a
    L = np.linalg.norm(ax)
    ax /= L
    n = np.asarray(face, float)
    n = n - ax * n.dot(ax)
    n /= np.linalg.norm(n)
    s = np.cross(ax, n)
    dos = dos or mix(c, (0, 0, 0), 0.12)
    k = 1 + 0.10 * math.sin(graine * 2.7 + 0.6)
    c, dos = tuple(x * k for x in c), tuple(x * k for x in dos)
    rows = []
    for t, w in profil:
        o = a + ax * L * t - n * galbe * L * 4 * t * (1 - t)
        rows.append([g.vert(p, c) for p in (o + s * w * W / 2, o + n * epais * W, o - s * w * W / 2, o - n * epais * W)])
    tip = g.vert(b, c)
    tons = [mix(c, (1, 1, 1), 0.035), mix(c, (0, 0, 0), 0.13), mix(dos, (0, 0, 0), 0.13), mix(dos, (1, 1, 1), 0.02)]

    def f(ids, j):
        g.fc[len(g.f)] = tons[j]
        g.face(ids, POIL)
    r = rows[0]
    f((r[0], r[1], r[2]), 1); f((r[0], r[2], r[3]), 2)
    for p, q in zip(rows, rows[1:]):
        for j in range(4):
            m = (j + 1) % 4
            f((p[j], q[m], p[m]), j)
            f((p[j], q[j], q[m]), j)
    for j in range(4):
        f((rows[-1][j], tip, rows[-1][(j + 1) % 4]), j)


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.chain([((0, 0.140, 0.520), 0.112), ((0, 0.070, 0.425), 0.128), ((0, -0.055, 0.350), 0.110), ((0, -0.185, 0.305), 0.076)], k=0, sx=0.98)
    v.ell((0.080, 0.045, 0.530), (0.058, 0.105, 0.085), k=0.03)                                            # épaule
    v.chain([((0, 0.10, 0.585), 0.085), ((0, -0.04, 0.500), 0.085), ((0, -0.18, 0.360), 0.060)], k=0.05)    # dos
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.095, 0.565), 0.100), ((0, 0.138, 0.660), 0.072), ((0, 0.196, 0.738), 0.054)], k=0, sx=0.94)
    v.chain([((0, 0.045, 0.610), 0.050), ((0, 0.125, 0.735), 0.044)], k=0.05)
    v.chain([((0, 0.245, 0.722), 0.036), ((0, 0.196, 0.665), 0.046), ((0, 0.165, 0.590), 0.070)], k=0.03)     # gorge                                # nuque gonflée
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.015)
    return _tout


def corps():
    v = tronc()
    m = fini(v, 260, 0.010, lambda p, n: mix(robe(p), SOMBRE, 0.25), doux=0.7, regul=0.0, nuance=0.12)
    r = _plumes(lambda p, n: 1.0 if p.z < 0.60 else 0.0, lambda p: 0.135 + 0.02 * pas(0.35, 0.50, p.z), 0.092,
                lambda p: (0, -0.35 - 1.2 * pas(0.10, -0.08, p.y), -1.0), robe, k=0.66, leve=0.12, pas=(0.42, 0.72))
    m.add(meches(v, r, nuage(v, 0.010), 3, ensemble()))
    return m


# ----------------------------------------------------------------------------- cou
def devant(p):
    """1 sur la gorge et le devant du cou, 0 sur la nuque dorée."""
    return pas(-0.015, 0.045, p.y - float(courbe([(0.55, 0.13), (0.66, 0.165), (0.76, 0.235)])(p.z)))


def camail(p):
    c = mix(mix(OR, FAUVE, 0.45 + 0.45 * _al(p, 4)), FAUVE, 0.55 * pas(0.70, 0.60, p.z))
    return mix(c, mix(BRUN, ROUILLE, 0.35 + 0.5 * _al(p, 5)), devant(p))


def cou():
    v = encolure()
    m = fini(v, 200, 0.009, lambda p, n: mix(camail(p), SOMBRE, 0.35), doux=0.7, regul=0.0, nuance=0.10)
    r = _plumes(lambda p, n: 1.0 if 0.545 < p.z < 0.762 - 0.072 * devant(p) else 0.0, lambda p: 0.112 + 0.02 * pas(0.72, 0.62, p.z) - 0.045 * devant(p) * pas(0.60, 0.68, p.z), 0.048,
                lambda p: (0.12 * p.x / 0.1, -1.05 * (1 - devant(p)) - 0.62 * devant(p), -0.95), camail, ecart=0.62, leve=0.13, pas=(0.44, 0.74), forme="lame", desordre=0.07)
    m.add(meches(v, r, nuage(v, 0.008), 4, ensemble()))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0435, 0.2930, 0.7745)
OREILLE = (0.045, 0.235, 0.770)


def crane():
    v = Volume()
    v.ell((0, 0.215, 0.755), (0.054, 0.092, 0.056), k=0)                                                   # crâne
    v.chain([((0, 0.175, 0.778), 0.040), ((0, 0.255, 0.782), 0.034), ((0, 0.318, 0.773), 0.024)], k=0.02)     # calotte plate
    v.chain([((0.018, 0.285, 0.742), 0.030), ((0.008, 0.325, 0.750), 0.024)], k=0.02)                       # lores
    v.chain([((0.022, 0.318, 0.787), 0.0080), ((0.040, 0.308, 0.7945), 0.0105), ((0.047, 0.268, 0.791), 0.0100), ((0.046, 0.230, 0.783), 0.010)], k=0.007)   # arcade
    v.cut_ell((0.056, 0.2955, 0.7735), (0.020, 0.0205, 0.0145), k=0.004)                                    # orbite
    v.plane((0, 0.332, 0.76), (0, 1, 0), k=0.004)
    v.plane((0, 0.130, 0.74), (0, -1, -0.3), k=0.02)
    return v


def tete():
    v = crane()

    def lore(p):
        return min(p.y - 0.314, 0.785 - p.z, p.z - 0.744)

    def cerne(p):
        return 0.02 * (1 - math.hypot((p.y - OEIL[1]) / 0.030, (p.z - OEIL[2] + 0.002) / 0.022)) if p.x > 0.02 else -0.01

    def face(p, n):
        if cerne(p) > 0:
            return mix(BRUN, SOMBRE, 0.55)
        if lore(p) > 0:
            return mix(srgb("#75675b"), BRUN, 0.35)
        c = mix(OR, FAUVE, 0.20 + 0.35 * _al(p, 6))
        c = mix(c, mix(FAUVE, BRUN, 0.55), pas(0.778, 0.750, p.z + 0.25 * (0.25 - p.y)))
        c = mix(c, BRUN, 0.75 * pas(0.295, 0.325, p.y) * pas(0.785, 0.795, p.z))
        return mix(c, SOMBRE, 0.55 * pas(0.735, 0.705, p.z))
    m = fini(v, 340, 0.0036, face, doux=0.4, nuance=0.10, regul=0.05, limites=[(lore, 0.15, 0.012), (cerne, 0.12, 0.009)])
    # bec : cire jaune, puis corne grise en crochet
    axe = lisse([(0, 0.300, 0.7655, 0.0250), (0, 0.334, 0.7660, 0.0255), (0, 0.362, 0.7615, 0.0232), (0, 0.384, 0.7485, 0.0175), (0, 0.3935, 0.7290, 0.0105), (0, 0.3885, 0.7000, 0.0007)], 2)

    def corne(t, j, p):
        if p.y < 0.356 + 0.35 * (p.z - 0.755) and p.z > 0.735:
            return mix(JAUNE, OCRE, 0.45 if j in (2, 3, 4) else 0.05)
        c = mix(srgb("#a19da3"), BEC, pas(0.35, 0.60, t)) if j in (0, 6, 7) or j in (1,) else BEC
        return mix(c, SERRE, pas(0.55, 0.88, t))
    sec = [(1.0, 0.0), (0.72, 0.46), (0.05, 0.70), (-0.80, 0.62), (-0.98, 0.0), (-0.80, -0.62), (0.05, -0.70), (0.72, -0.46)]
    m.add(boudin(axe, corne, section=sec, axe=(0, 0, 1), nuance=0.05))
    for s in (1, -1):                                       # commissure jaune, fendue jusque sous l'œil ; narine
        m.add(boudin([(0.0490 * s, 0.268, 0.7400, 0.0010), (0.0470 * s, 0.281, 0.7408, 0.0050), (0.0370 * s, 0.306, 0.7430, 0.0066), (0.0215 * s, 0.334, 0.7455, 0.0074), (0.0110 * s, 0.360, 0.7440, 0.0010)],
                     lambda t, j, p: mix(JAUNE, OCRE, 0.15), n=5, axe=(0, 0, 1), nuance=0.05))
        m.add(boudin([(0.0150 * s, 0.3330, 0.7625, 0.0010), (0.0158 * s, 0.3375, 0.7655, 0.0046), (0.0156 * s, 0.3430, 0.7690, 0.0042), (0.0140 * s, 0.3475, 0.7712, 0.0008)],
                     lambda t, j, p: NOIR, n=5, axe=(1, 0, 0), nuance=0.0))
    # calotte et joues : lames dorées couchées vers l'arrière
    r = _plumes(lambda p, n: 1.0 if 0.168 < p.y < 0.258 and p.z > 0.730 else 0.0, 0.092, 0.040, lambda p: (0.10 * p.x / 0.05, -1.0, -0.42 - 0.5 * pas(0.78, 0.74, p.z)),
                lambda p: mix(mix(OR, FAUVE, 0.35 + 0.45 * _al(p, 7)), mix(FAUVE, BRUN, 0.5), 0.8 * pas(0.758, 0.735, p.z)), leve=0.10, pas=(0.42, 0.62), forme="lame", desordre=0.06)
    m.add(meches(v, r, nuage(v, 0.005), 5, ensemble()))
    return m


def bouche():
    v = Volume()
    v.chain([((0.010, 0.270, 0.722), 0.022), ((0, 0.315, 0.725), 0.018)], k=0, sx=1.15)
    v.tranche(lambda p: 0.7385 - p[..., 2], k=0.002)
    m = fini(v, 60, 0.0035, lambda p, n: mix(NOIR, srgb("#7a3a34"), 0.5) if n.z > 0.8 else mix(BRUN, SOMBRE, 0.55), doux=0.4, nuance=0.08)
    sec = [(0.55, 0.62), (0.55, -0.62), (-0.35, -0.95), (-0.95, 0.0), (-0.35, 0.95)]
    m.add(boudin([(0, 0.292, 0.7315, 0.0150), (0, 0.325, 0.7315, 0.0155), (0, 0.350, 0.7322, 0.0130), (0, 0.366, 0.7332, 0.0080), (0, 0.375, 0.7345, 0.0010)],
                 lambda t, j, p: (NOIR if j == 0 else mix(JAUNE, OCRE, 0.35)) if p.y < 0.340 else (NOIR if j == 0 else mix(BEC, SERRE, 0.35)), section=sec, axe=(0, 0, 1), nuance=0.05))
    return m


def yeux():
    k = 0.92
    dehors = [(0.0215, -0.0040), (0.0150, 0.0060), (0.0060, 0.0110), (-0.0050, 0.0115), (-0.0150, 0.0080), (-0.0205, 0.0010),
              (-0.0165, -0.0090), (-0.0070, -0.0145), (0.0040, -0.0150), (0.0140, -0.0115)]
    dedans = [(0.0150, -0.0020), (0.0115, 0.0050), (0.0050, 0.0088), (-0.0040, 0.0090), (-0.0110, 0.0060), (-0.0148, 0.0000),
              (-0.0118, -0.0078), (-0.0050, -0.0118), (0.0035, -0.0120), (0.0110, -0.0085)]
    return oeil_amande(0.0165, srgb("#f0b429"), srgb("#a86a10"), [(a * k, b * k) for a, b in dehors], [(a * k, b * k) for a, b in dedans], NOIR, reflet=0.18, pupille=0.50, galbe=14.0)


# ----------------------------------------------------------------------------- pattes
def _serre(base, bout, r):
    """Griffe en faucille : elle monte un peu, puis plonge vers le sol."""
    a, b = np.asarray(base, float), np.asarray(bout, float)
    h = np.array((0, 0, 1.0))
    L = np.linalg.norm(b - a)
    pts = [tuple(p) + (q,) for p, q in ((a, r), (a + (b - a) * 0.38 + h * L * 0.26, r * 0.92), (a + (b - a) * 0.78 + h * L * 0.20, r * 0.60), (b, 0.0004))]
    return boudin(lisse(pts, 2), lambda t, j, p: mix(SERRE, srgb("#6b666c"), 0.45 if j in (0, 1) else 0.0), n=6, plat=0.8, axe=(0, 0, 1), nuance=0.05)


def _pied(cx, cy):
    jaune = lambda t, j, p: mix(JAUNE, OCRE, (0.10 if j in (0, 1, 5) else 0.65) + 0.14 * (int(t * 40) % 2))
    g = Geo()
    g.add(boudin([(cx, cy, 0.080, 0.0220), (cx, cy + 0.002, 0.052, 0.0265), (cx, cy + 0.006, 0.030, 0.0280), (cx, cy + 0.006, 0.010, 0.0180)], jaune, n=7, axe=(0, 1, 0), nuance=0.06))
    for a, L, r in ((4, 0.082, 0.0165), (62, 0.074, 0.0155), (-58, 0.074, 0.0155), (176, 0.058, 0.0155)):
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a))))
        o = np.array((cx, cy + 0.004))
        q = lambda s, z: tuple(o + d * s) + (z,)
        # phalanges renflées, puis la griffe
        g.add(boudin([q(0.008, 0.031) + (r * 1.05,), q(0.36 * L, 0.028) + (r * 0.92,), q(0.52 * L, 0.024) + (r * 0.80,), q(0.74 * L, 0.026) + (r * 1.02,), q(L, 0.026) + (r * 0.98,), q(L * 1.16, 0.022) + (r * 0.35,)],
                     jaune, n=6, plat=0.95, axe=(0, 0, 1), nuance=0.06))
        g.add(_serre(q(L * 1.02, 0.028), q(L + 0.056, 0.0), r * 0.80))
    return g


def culotte(p):
    c = mix(ROUILLE, BRUN, 0.40 + 0.55 * _al(p, 8))
    c = mix(c, FAUVE, 0.45 * pas(0.30, 0.38, p.z))
    return mix(c, SOMBRE, 0.35 * pas(0.20, 0.10, p.z))


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.008, -0.010, 0.320), (0.062, 0.082, 0.105), k=0, pitch=-8)                                # cuisse
    u.chain([((x, 0.020, 0.290), 0.058), ((x, 0.030, 0.225), 0.046)], k=0.03)
    pl = lambda ou, long: _plumes(ou, long, 0.062, lambda p: (0.10 * (p.x - x) / 0.05, -0.18, -1.0), culotte, leve=0.10, pas=(0.40, 0.68))
    haut = fini(u, 70, 0.007, lambda p, n: mix(culotte(p), SOMBRE, 0.25), doux=0.5, regul=0.0, nuance=0.12)
    haut.add(meches(u, pl(lambda p, n: 1.0 if 0.195 < p.z < 0.40 else 0.0, 0.092), nuage(u, 0.008), 6))
    b = Volume(sym=False)
    b.chain([((x, 0.030, 0.235), 0.046), ((x, 0.004, 0.175), 0.036), ((x, -0.014, 0.125), 0.024)], k=0)
    bas = fini(b, 50, 0.006, lambda p, n: mix(culotte(p), SOMBRE, 0.25), doux=0.4, regul=0.0, nuance=0.12)
    bas.add(meches(b, pl(lambda p, n: 1.0 if 0.115 < p.z < 0.235 else 0.0, 0.070), nuage(b, 0.006), 7))
    bas.add(boudin([(x, -0.008, 0.140, 0.0200), (x, -0.016, 0.105, 0.0190), (x, -0.020, 0.078, 0.0205), (x, -0.020, 0.058, 0.0215)],
                   lambda t, j, p: mix(JAUNE, OCRE, (0.10 if j in (0, 1, 6) else 0.60) + 0.14 * (int(t * 12) % 2)), n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, _pied(x, CHEVILLE[1])


# ----------------------------------------------------------------------------- queue
def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.185, 0.310), 0.064), ((0, -0.260, 0.262), 0.046), ((0, -0.330, 0.215), 0.030)], k=0, sx=1.1)
    segs[0].add(fini(v, 60, 0.007, lambda p, n: mix(BRUN, SOMBRE, 0.5), doux=0.5, nuance=0.10))
    segs[0].add(meches(v, _plumes(lambda p, n: 1.0 if n.z > -0.3 else 0.0, 0.100, 0.066, lambda p: (0.35 * p.x / 0.05, -1.0, -0.75), lambda p: mix(MAUVE, BRUN, 0.4 + 0.4 * _al(p, 3))), nuage(v, 0.007), 2))
    haut = (0, 0.62, 0.78)
    # douze rectrices en éventail ; les deux du bord sont claires
    for i in range(12):
        u = (i - 5.5) / 5.5
        x, z = 0.030 * u, 0.248 - 0.010 * abs(u)
        k = 0.004 * (5.5 - abs(i - 5.5))
        base = (x, -0.262, z + k)
        bout = (0.190 * u, -0.500 + 0.030 * abs(u), 0.046 + 0.030 * abs(u) + k)
        c = mix(SOMBRE, ROUILLE, 0.35 + 0.15 * (i % 2))
        if abs(u) > 0.95:
            c = CREME
        plume(segs[1] if abs(u) > 0.5 else segs[2], base, bout, 0.062, haut, c, mix(c, SOMBRE, 0.15), graine=i, epais=0.05)
    # sus et sous-caudales claires, qui couvrent la moitié de l'éventail
    for i in range(8):
        u = (i - 3.5) / 3.5
        for s, dz, L in ((1, 0.022, 0.62), (-1, -0.020, 0.55)):
            base = (0.028 * u, -0.250, 0.250 + dz)
            bout = (0.135 * u * L / 0.6, -0.250 - 0.245 * L, 0.250 - 0.185 * L + dz * 0.7)
            plume(segs[1], base, bout, 0.060, haut, mix(PALE, CREME, 0.25 + 0.25 * (i % 2)) if s < 0 else mix(MAUVE, PALE, 0.35), profil=COUVERTURE, graine=i + 20 * s, epais=0.05)
    return segs


# ----------------------------------------------------------------------------- ailes
COUDE = (0.265, 0.020, 0.585)
DOIGT = (0.610, 0.050, 0.590)
DEVANT = (0.10, 1.0, 0.18)      # le dessous de l'aile, à demi ouverte, regarde devant


def _sur(P, t):
    """Point à la part t d'une ligne brisée."""
    P = [np.asarray(p, float) for p in P]
    d = [np.linalg.norm(b - a) for a, b in zip(P, P[1:])]
    s = t * sum(d)
    for a, b, l in zip(P, P[1:], d):
        if s <= l or b is P[-1]:
            return a + (b - a) * min(1.0, s / l)
        s -= l


def _rang(g, os_, bouts, n, long, W, dy, couleur, dos, profil=COUVERTURE, graine=0, t0=0.0, t1=1.0):
    """Un rang de plumes le long de l'os : bases sur os_, orientées vers les points de « bouts », longueur en part de l'écart."""
    for i in range(n):
        t = t0 + (t1 - t0) * (i + 0.5) / n
        a, b = _sur(os_, t), _sur(bouts, t)
        o = np.array((0, dy + 0.0025 * (i % 2), 0))
        L = long(t) if callable(long) else long
        c = couleur(t, i)
        plume(g, a + o, a + (b - a) * L + o * 1.15, W(t) if callable(W) else W, DEVANT, c, dos(t, i) if dos else None, profil, graine=graine + i, epais=0.05)


def aile():
    """Aile gauche à demi ouverte. Renvoie (bras, main) : le bras porte les secondaires, la main les primaires."""
    bras, main = Geo(), Geo()
    axe_b = [(0.060, 0.035, 0.575), AILE, COUDE, MAIN]
    axe_m = [MAIN, DOIGT]
    # bouts des rémiges, relevés sur l'artwork (du corps vers l'extrémité)
    sec = [(0.150, -0.110, 0.280), (0.245, -0.110, 0.258), (0.340, -0.110, 0.246), (0.430, -0.115, 0.238)]
    pri = [(0.480, -0.125, 0.236), (0.545, -0.145, 0.218), (0.615, -0.170, 0.192), (0.690, -0.195, 0.166), (0.765, -0.220, 0.142),
           (0.840, -0.240, 0.126), (0.910, -0.248, 0.118), (0.965, -0.235, 0.160), (0.960, -0.170, 0.285)]
    brun = lambda k: mix(SOMBRE, BRUN, k)
    # rémiges : les externes passent devant les internes
    for i in range(7):
        t = (i + 0.5) / 7
        a = _sur([(0.115, 0.010, 0.560), (0.265, -0.005, 0.550), (0.455, 0.060, 0.615)], t)
        plume(bras, a, _sur(sec, t) + np.array((0, 0.003 * i, 0)), 0.084, DEVANT, brun(0.30 + 0.22 * (i % 2)), mix(MAUVE, SOMBRE, 0.45), graine=i, epais=0.05, galbe=0.02)
    for i, b in enumerate(pri):
        t = i / 8
        a = _sur([(0.470, 0.062, 0.620), (0.545, 0.055, 0.610), (0.605, 0.040, 0.580)], t)
        c = mix(brun(0.45 + 0.25 * (i % 2)), ROUILLE, 0.10 if i < 8 else 0.55)
        plume(main, a, np.asarray(b) + np.array((0, 0.004 * i, 0)), 0.082 - 0.018 * t, DEVANT, c, mix(MAUVE, SOMBRE, 0.40), graine=i + 9, epais=0.05, galbe=0.03 * t)
    # plumes de jonction : portées par le bras, cachées sous la main au repos, elles comblent l'écart quand le poignet s'ouvre
    for i, (b, k) in enumerate((((0.505, -0.128, 0.222), 0.40), ((0.585, -0.140, 0.236), 0.55), ((0.655, -0.140, 0.270), 0.45))):
        o = np.array((0.452 + 0.008 * i, 0.052, 0.618))
        b = np.asarray(b)
        plume(bras, o, b, 0.088, DEVANT, brun(k), mix(MAUVE, SOMBRE, 0.40), graine=i + 20, epais=0.04)
        for dy, L, W, c in ((0.008, 0.56, 0.070, mix(PALE, BRUN, 0.20 + 0.15 * (i % 2))), (-0.034, 0.56, 0.086, mix(MAUVE, BRUN, 0.55))):
            e = np.array((0, dy, 0))
            plume(bras, o + e, o + (b - o) * L + e, W, DEVANT, c, None, COUVERTURE, graine=i + 24, epais=0.05)
    # dessous (devant) : grandes couvertures, pâles à la main, sombres au bras ; moyennes rouille ; petites dorées
    ob, om = axe_b[1:], [(0.470, 0.080, 0.640), (0.610, 0.050, 0.592)]
    _rang(bras, ob, sec, 5, 0.62, 0.084, 0.012, lambda t, i: brun(0.55 + 0.3 * (i % 2)) if t < 0.60 else mix(PALE, BRUN, 0.25), None, graine=30)
    _rang(main, om, pri, 7, lambda t: 0.56 + 0.05 * math.sin(9 * t) - 0.14 * t, 0.062, 0.014, lambda t, i: mix(mix(PALE, CREME, 0.10 + 0.25 * (i % 2)), BRUN, 0.55 * pas(0.60, 0.95, t)), None, REMIGE, graine=40)
    _rang(bras, ob, sec, 6, 0.43, 0.082, 0.024, lambda t, i: mix(ROUILLE, BRUN, 0.55 + 0.25 * (i % 2)), None, graine=50)
    _rang(main, om, pri, 5, 0.34, 0.062, 0.026, lambda t, i: mix(BRUN, ROUILLE, 0.35 + 0.3 * (i % 2)), None, graine=60)
    _rang(bras, ob, sec, 6, 0.28, 0.078, 0.036, lambda t, i: mix(ROUILLE, FAUVE, 0.35 + 0.35 * (i % 2)), None, graine=70)
    _rang(main, om, pri, 4, 0.20, 0.052, 0.036, lambda t, i: mix(ROUILLE, FAUVE, 0.55 + 0.3 * (i % 2)), None, graine=80)
    # dessus (derrière) : mêmes étages, brun violacé puis doré au bord d'attaque
    d = lambda k: (lambda t, i: mix(MAUVE, BRUN, k + 0.3 * (i % 2)))
    for g, o, b, n, gr in ((bras, ob, sec, 5, 100), (main, om, pri, 5, 140)):
        _rang(g, o, b, n, 0.58, 0.092, -0.030, d(0.45), d(0.30), graine=gr)
        _rang(g, o, b, n, 0.40, 0.088, -0.042, d(0.10), d(0.05), graine=gr + 10)
        _rang(g, o, b, n, 0.24, 0.080, -0.050, lambda t, i: mix(FAUVE, MAUVE, 0.35), lambda t, i: mix(FAUVE, MAUVE, 0.30 + 0.3 * (i % 2)), graine=gr + 20)
    # bras charnu et bord d'attaque doré
    peau = lambda t, j, p: mix(mix(FAUVE, OR, 0.65 if j in (0, 1, 7) else 0.15), ROUILLE, 0.55 if j in (3, 4, 5) else 0.0)
    bras.add(boudin(lisse([axe_b[0] + (0.040,), AILE + (0.052,), (0.180, 0.030, 0.590, 0.046), COUDE + (0.040,), (0.370, 0.055, 0.622, 0.038), MAIN + (0.042,), (0.500, 0.085, 0.650, 0.020)], 2), peau, n=8, plat=0.85, axe=(0, 0, 1), mat=POIL, nuance=0.26))
    main.add(boudin(lisse([(0.440, 0.082, 0.650, 0.026), MAIN + (0.043,), (0.535, 0.078, 0.632, 0.037), (0.600, 0.058, 0.592, 0.027), (0.668, 0.030, 0.520, 0.016), (0.730, 0.000, 0.440, 0.001)], 2), peau, n=8, plat=0.75, axe=(0, 0, 1), mat=POIL, nuance=0.26))
    # alule
    plume(main, (0.545, 0.080, 0.640), (0.755, 0.000, 0.440), 0.050, DEVANT, mix(FAUVE, ROUILLE, 0.4), mix(MAUVE, FAUVE, 0.3), COUVERTURE, graine=3)
    return bras, main


def dos():
    """Scapulaires : plumes couchées entre les ailes, qui cachent leur attache."""
    g = Geo()
    for i, (x, y, z, L) in enumerate([(0.000, 0.030, 0.612, 0.17), (0.050, 0.020, 0.600, 0.16), (-0.050, 0.020, 0.600, 0.16), (0.092, 0.010, 0.580, 0.17), (-0.092, 0.010, 0.580, 0.17),
                                      (0.028, -0.060, 0.560, 0.17), (-0.028, -0.060, 0.560, 0.17), (0.078, -0.070, 0.525, 0.17), (-0.078, -0.070, 0.525, 0.17)]):
        plume(g, (x, y, z), (x * 1.15, y - 0.72 * L, z - 0.66 * L), 0.085, (0.6 * x / 0.09, -0.65, 0.72), mix(MAUVE, BRUN, 0.25 + 0.35 * (i % 2)), None, COUVERTURE, graine=i, epais=0.09)
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.105, 0.120, 0.470)), ("Anchor_arriere_L", HANCHE)])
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
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")], [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.030, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        b, m = aile()
        r = lambda p: (-p[0], p[1], p[2])
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", b, AILE, None), ("Main_L", m, MAIN, "Aile_L"),
                             ("Aile_R", b.mirrored(), r(AILE), None), ("Main_R", m.mirrored(), r(MAIN), "Aile_R")])
    return a


def pieces():
    return animal().pieces
