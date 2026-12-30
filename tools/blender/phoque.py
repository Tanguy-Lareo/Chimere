"""Phoque : modèle définitif, d'après l'artwork 14 (en haut à gauche). Repère commun : x gauche, y avant, z haut.

Cotes relevées avec la caméra de la planche (+50°, 1 m = 318 px) : truffe (y 0,92 ; z 0,99), crâne 1,12, œil (±0,128 ; 0,785 ; 1,033), ventre 0,30,
garrot (0,29 ; 0,92), bout des palmes arrière (±0,20 ; -0,93). Longueur 1,9 m. Un fuseau lourd, un cou épais qui porte la tête, et deux paires de
palmes : celles de devant ont cinq doigts soudés, celles de derrière prolongent la queue. Taches franches : des plaques (« tache »), pas un dégradé.
"""
import math
import random

import numpy as np

from atelier import *

A = "phoque"

CLAIR = srgb("#b3a595")
CLAIR_O = srgb("#8a7e70")
TAUPE = srgb("#706a6a")
DOS = srgb("#4c4b52")
TACHE = srgb("#565152")
TETE_C = srgb("#8b8180")
CERNE = srgb("#b3a698")
CUIR = srgb("#3e3b3b")
NOIR = srgb("#141214")
GENCIVE = srgb("#6d4540")
GUEULE = srgb("#241414")
DENT = srgb("#cfc3a8")
VIBRISSE = srgb("#c9c2b4")

COU, TETE, QUEUE, CORPS, DOS_A = (0, 0.340, 0.690), (0, 0.590, 0.930), (0, -0.470, 0.470), (0, 0, 0.57), (0, 0.030, 0.850)
EPAULE, COUDE = (0.205, 0.300, 0.545), (0.325, 0.235, 0.365)
HANCHE = (0.120, -0.400, 0.440)
MACHOIRE = (0, 0.745, 0.905)
Q2, Q3 = (0, -0.570, 0.430), (0, -0.665, 0.400)
OEIL = (0.1200, 0.790, 1.034)
OREILLE = (0.138, 0.655, 1.040)


def _c(*pts):
    x, y = zip(*sorted(pts))
    return lambda q: float(courbe_douce(x, y, np.array([q]))[0])


haut = _c((-0.90, 0.405), (-0.78, 0.432), (-0.70, 0.462), (-0.60, 0.520), (-0.466, 0.610), (-0.30, 0.712), (-0.07, 0.822), (0.12, 0.880), (0.28, 0.905), (0.40, 0.900), (0.52, 0.870), (0.65, 0.80))
bas = _c((-0.90, 0.345), (-0.78, 0.342), (-0.65, 0.338), (-0.50, 0.328), (-0.30, 0.312), (-0.10, 0.300), (0.10, 0.303), (0.30, 0.316), (0.42, 0.335), (0.55, 0.370), (0.66, 0.44), (0.78, 0.56))
large = _c((-0.90, 0.050), (-0.78, 0.070), (-0.65, 0.105), (-0.50, 0.155), (-0.30, 0.222), (-0.10, 0.268), (0.10, 0.285), (0.28, 0.276), (0.42, 0.255), (0.55, 0.215), (0.66, 0.160), (0.78, 0.10))
milieu = _c((-0.90, 0.375), (-0.70, 0.398), (-0.50, 0.452), (-0.30, 0.500), (-0.07, 0.545), (0.12, 0.570), (0.30, 0.600), (0.50, 0.660), (0.65, 0.69))


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(17 * p[1] + 12 * p[2] + a) * math.cos(15 * p[2] - 13 * x + 2.1 * a) + math.sin(31 * p[1] - 27 * p[2] + 3.3 * a + 19 * x))


def _part(p):
    """0 au ventre, 1 sur l'échine."""
    y, z = p[1], p[2]
    b, h = bas(y), haut(y)
    return min(1.0, max(0.0, (z - b) / max(0.05, h - b)))


def zone(p, n=None):
    if p[1] > 0.36 and p[2] > 0.60:
        return "dos" if p[2] > 1.02 - 0.55 * (p[1] - 0.36) * 0 and p[1] < 0.50 else "flanc"
    return "dos" if _part(p) > 0.70 + 0.06 * math.sin(14 * p[1]) - 0.22 * pas(-0.25, -0.62, p[1]) else "ventre" if _part(p) < 0.24 else "flanc"


def robe(p, n=None):
    u = _part(p)
    ar = pas(-0.20, -0.70, p[1])
    if zone(p) == "dos":
        return mix(DOS, TAUPE, 0.45 + 0.45 * _al(p, 3))
    c = mix(CLAIR, CLAIR_O, 0.40 + 0.35 * _al(p, 6) + 0.35 * pas(0.25, 0.0, u))
    c = mix(c, TAUPE, 0.55 * pas(0.35, 0.72, u) + 0.25 * pas(0.2, 0.8, _al(p, 8)))
    return mix(c, mix(TAUPE, DOS, 0.55 + 0.3 * _al(p, 4)), ar)


def _semis(vol, n, cadre, graine, dense=None, cote=1, taille_=(0.030, 0.052), long=1.0):
    """Taches semées au hasard, sans se toucher : [contours (y, z)] sur un flanc. Beaucoup de petites, quelques grandes soudées en rosettes de
    deux à quatre lobes, plus serrées vers l'échine : une robe de phoque n'est pas un semis de pois."""
    r = random.Random(graine)
    y0, y1, z0, z1 = cadre
    C, out = [], []
    for _ in range(9000):
        if len(out) == n:
            break
        y, z = r.uniform(y0, y1), r.uniform(z0, z1)
        # les grandes d'abord : elles trouvent encore la place
        gros = max(0.0, 1.0 - len(out) / (0.45 * n))
        t = taille_[0] * 0.62 + (taille_[1] * 1.25 - taille_[0] * 0.62) * r.uniform(0.45, 1.0) * gros + (taille_[1] - taille_[0]) * 0.55 * r.random() * (1 - gros)
        if dense and r.random() > dense(y, z):
            continue
        lobes = [(0.0, 0.0, t * 0.80)]
        for _k in range(r.choice((1, 2, 3)) if gros > 0.15 else r.choice((0, 0, 1))):
            a, q = r.uniform(0, math.tau), t * r.uniform(0.55, 0.95)
            lobes.append((q * math.cos(a), q * math.sin(a), t * r.uniform(0.42, 0.72)))
        R = max(math.hypot(a, b) + c for a, b, c in lobes)
        if any(math.hypot((y - a) / long, z - b) < 0.90 * (R + s) for a, b, s in C):
            continue
        C.append((y, z, R))
        k = 11 if len(lobes) > 1 else 7
        a0 = r.uniform(0, 6)
        pts = []
        for m in range(k):
            a = a0 + math.tau * (m + r.uniform(-0.22, 0.22)) / k
            ca, sa = math.cos(a), math.sin(a)
            # jusqu'où va la rosette dans cette direction : la sortie du lobe le plus lointain
            loin = 0.0
            for lx, ly, lr in lobes:
                b = lx * ca + ly * sa
                d = lr * lr - (lx * lx + ly * ly - b * b)
                if d > 0:
                    loin = max(loin, b + math.sqrt(d))
            loin *= r.uniform(0.84, 1.10)
            # couchée le long du corps, un peu vers le bas de la croupe
            dy, dz = long * loin * ca, loin * sa
            pts.append((y + dy * 0.96 + dz * 0.28, z + dz * 0.96 - dy * 0.10))
        out.append(pts)
    return out


def _taches(vol, listes, col, haut_=0.0045, pas_=0.075):
    """Chaque flanc a les siennes : la robe d'un phoque n'est pas symétrique."""
    g = Geo()
    for cote, l in zip((1, -1), listes):
        for i, q in enumerate(l):
            c = np.mean(q, axis=0)
            petite = max(math.hypot(y - c[0], z - c[1]) for y, z in q) < 0.047
            m = _eclat(vol, q, col, haut_, i) if petite else tache(vol, q, col, haut=haut_, pas_=max(pas_, 0.09), graine=3 + i, nuance=0.12)
            if cote < 0:
                m = _reflet(m)
            g.add(m)
    return g


def _eclat(vol, q, col, haut_, i):
    """Une petite tache : un éventail de facettes à fleur de peau, cinq fois moins cher qu'une plaque."""
    g = Geo()

    def pt(y, z, h):
        p, n = vol.poser((0.6, y, z))
        for _ in range(3):
            p, n = vol.poser((p[0], y, z))
        return tuple(np.array((p[0], y, z)) + np.asarray(n) * h)
    o = g.vert(pt(*np.mean(q, axis=0), haut_ * 1.2), (1, 1, 1))
    r = [g.vert(pt(*p, haut_ * 0.6), (1, 1, 1)) for p in q]
    c = col(g.v[o])
    for k in range(len(r)):
        a, b = r[k], r[(k + 1) % len(r)]
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.10 * math.sin(5.1 * k + i))) for x in c[:3])
        g.face((o, a, b) if (g.v[a] - g.v[o]).cross(g.v[b] - g.v[o]).x > 0 else (o, b, a), ROBE)
    return pose(g)


def _reflet(m):
    m.v = [Vector((-p.x, p.y, p.z)) for p in m.v]
    m.f = [((i[0], i[2], i[1]), mat) for i, mat in m.f]
    return m


AXE = [((0, 0.330, 0.605), 0.268), ((0, 0.490, 0.705), 0.240), ((0, 0.610, 0.845), 0.192), ((0, 0.680, 0.950), 0.145)]


# ----------------------------------------------------------------------------- tronc et cou
def tronc(y0, y1, ech=None, k_bout=0.03):
    return fuseau(haut, bas, large, milieu, y0, y1, ech, k_bout=k_bout, carre=2.05)


def corps():
    v = tronc(-0.550, 0.600, _c((-0.70, 0.90), (-0.55, 0.91), (-0.47, 1.0), (0.46, 1.0), (0.60, 0.92), (0.8, 0.8)), k_bout=0.12)
    v.chain([(p, r * 0.93) for p, r in AXE[:2]], k=0.07, sx=0.98)          # le départ du cou : aucune arête au poitrail
    m = filets(taille(v, 95, 0.0120, robe, zone, nuance=0.17, compact=0.10, doux=0.4, tol=0.10))
    sombre = lambda p: mix(TACHE, DOS, 0.25 + 0.4 * _al(p, 2))
    d = lambda y, z: 0.12 + 1.1 * _part((0, y, z)) ** 1.5
    bon = lambda y, z: (d(y, z) if 0.10 < _part((0, y, z)) < 0.84 else 0)
    m.add(_taches(v, [_semis(v, 34, (-0.46, 0.46, 0.36, 0.86), g, bon, long=1.25) for g in (4, 11)], sombre))
    # sur le dos sombre, quelques jours de robe claire
    jour = lambda y, z: 1 if 0.70 < _part((0, y, z)) < 0.88 else 0
    m.add(_taches(v, [_semis(v, 5, (-0.40, 0.34, 0.50, 0.88), g, jour, taille_=(0.024, 0.042), long=1.7) for g in (7, 23)], lambda p: mix(CLAIR, TAUPE, 0.80 + 0.2 * _al(p, 5)), haut_=0.0030))
    return m




def encolure(fin=1.0):
    return Volume(True).chain([(p, r * fin) for p, r in AXE], k=0.0, sx=0.98)


def robe_c(p, n=None):
    """Nuque sombre, gorge claire."""
    e = (p[2] - 0.93) - 0.95 * (p[1] - 0.59)          # au-dessus (+) ou au-dessous (-) de l'axe du cou
    c = mix(CLAIR, CLAIR_O, 0.40 + 0.35 * _al(p, 6))
    return mix(c, mix(TAUPE, DOS, 0.30 + 0.35 * _al(p, 3)), pas(-0.02, 0.14, e + 0.04 * _al(p, 9)))


def cou():
    v = encolure()
    v.plane((0, 0.300, 0.600), (0, -0.70, -0.71), k=0.05)
    v.plane((0, 0.640, 0.975), (0, 0.75, 0.66), k=0.04)
    m = filets(taille(v, 52, 0.0110, robe_c, lambda p, n: "nuque" if (p.z - 0.93) - 0.95 * (p.y - 0.59) > 0.07 else "gorge", nuance=0.15, compact=0.12, doux=0.4, tol=0.10))
    bon = lambda y, z: 1 if -0.20 < (z - 0.93) - 0.95 * (y - 0.59) < 0.10 else 0
    m.add(_taches(v, [_semis(v, 15, (0.36, 0.66, 0.60, 0.98), g, bon, taille_=(0.020, 0.038)) for g in (5, 17)], lambda p: mix(TACHE, DOS, 0.3 + 0.4 * _al(p, 2))))
    return m


# ----------------------------------------------------------------------------- tête
_levre = _c((0.60, 0.900), (0.745, 0.902), (0.790, 0.904), (0.840, 0.909), (0.880, 0.911), (0.93, 0.904))     # ligne de bouche, un peu relevée au milieu


def crane():
    v = Volume(True)
    v.ell((0, 0.695, 1.000), (0.145, 0.165, 0.122), k=0.0)
    v.chain([((0, 0.500, 0.880), 0.108), ((0, 0.620, 0.950), 0.128)], k=0.05)                      # col noyé dans le cou
    v.ell((0, 0.750, 0.955), (0.120, 0.135, 0.092), k=0.05)                                         # joues
    v.ell((0, 0.845, 0.968), (0.076, 0.092, 0.066), k=0.055)                                        # museau
    v.ell((0.036, 0.888, 0.944), (0.045, 0.043, 0.041), k=0.014)                                    # coussinets des moustaches
    v.ell((0.100, 0.762, 1.066), (0.030, 0.046, 0.016), k=0.040, roll=38)                           # arcade : elle pèse sur l'œil
    v.cut_ell((0.138, 0.796, 1.034), (0.027, 0.036, 0.030), k=0.022)                                # orbite
    v.cut_ell((0, 0.900, 1.058), (0.050, 0.060, 0.020), k=0.035)                                    # chanfrein creusé
    lev = np.vectorize(_levre)
    v.tranche(lambda p: np.where(p[..., 1] > 0.735, p[..., 2] - lev(np.clip(p[..., 1], 0.60, 0.95)), 1.0), k=0.004)
    v.cut_ell((0, 0.835, 0.904), (0.050, 0.060, 0.016), k=0.008)
    return v


def _zone_t(p, n):
    if p.y > 0.74 and n.z < -0.45 and p.z < _levre(p.y) + 0.020 and abs(p.x) < 0.045 and p.y < 0.895:
        return "gueule"
    if math.hypot(p.y - 0.795, (p.z - 1.036) * 1.1) < 0.050 and abs(p.x) > 0.075:
        return "cerne"
    if p.y > 0.835 and p.z < 0.985:
        return "museau"
    return "dessus" if p.z > 1.045 else "joue"


def _peau_t(p, n):
    z = _zone_t(p, n)
    if z == "gueule":
        return GUEULE
    if z == "cerne":
        return mix(CERNE, TETE_C, 0.65 + 0.3 * _al(p, 4))
    if z == "museau":
        return mix(CLAIR, TETE_C, 0.45 + 0.3 * _al(p, 5))
    if z == "dessus":
        return mix(TETE_C, TAUPE, 0.55 + 0.45 * _al(p, 3))
    return mix(mix(TETE_C, TAUPE, 0.45 + 0.4 * _al(p, 4)), CLAIR_O, 0.55 * pas(0.96, 0.88, p.z))


def _moustaches(v):
    """Vibrisses raides, en éventail : longues, arquées vers l'arrière et le bas, comme sur l'artwork."""
    g = Geo()
    r = random.Random(8)
    for i in range(11):
        u, w = (i % 4) / 3, (i // 4) / 2
        p, n = v.poser((0.075, 0.905 - 0.050 * u - 0.008 * w, 0.958 - 0.030 * w + 0.004 * u))
        L = (0.150 + 0.085 * u) * r.uniform(0.80, 1.12) * (1 - 0.18 * w)
        d = np.array((0.80 + 0.15 * u, 0.35 - 0.75 * u, -0.22 - 0.42 * w + r.uniform(-0.1, 0.1)))
        d /= np.linalg.norm(d)
        c = np.array((0.0, -0.18, -0.42))
        g.add(lisere([tuple(p - n * 0.004 + d * L * t + c * L * t * t) for t in (0.0, 0.33, 0.68, 1.0)], [0.0021, 0.0018, 0.0012, 0.0004], VIBRISSE, n=3))
    for i in range(3):                                                                              # sourcils
        p, n = v.poser((0.085 + 0.012 * i, 0.805 - 0.018 * i, 1.090))
        d = np.array((0.45 + 0.25 * i, 0.10 - 0.15 * i, 0.9))
        g.add(lisere([tuple(p - n * 0.003 + d * 0.075 * t + np.array((0, -0.03, -0.02)) * t * t) for t in (0.0, 0.5, 1.0)], [0.0017, 0.0013, 0.0004], VIBRISSE, n=3))
    return g


def tete():
    v = crane()
    m = filets(taille(v, 59, 0.0062, _peau_t, _zone_t, nuance=0.13, compact=0.14, doux=0.4, tol=0.07))
    # truffe : deux fentes en V dans un cuir sombre
    t = Volume(True).ell((0, 0.930, 0.988), (0.031, 0.020, 0.021), k=0.0).ell((0, 0.932, 0.966), (0.012, 0.016, 0.020), k=0.012)
    m.add(pose(taille(t, 12, 0.0045, lambda p, n: mix(CUIR, NOIR, 0.25 + 0.3 * _al(p, 4)), nuance=0.12)))
    g = Geo()
    f = [tuple(t.poser(q)[0]) for q in ((0.0245, 0.938, 0.998), (0.017, 0.950, 0.988), (0.0085, 0.953, 0.976))]
    g.add(lisere(f, [0.0025, 0.0050, 0.0022], NOIR, n=4))
    # rangs de points à la racine des moustaches
    for i in range(7):
        p, n = v.poser((0.070, 0.915 - 0.018 * (i % 4) - 0.006 * (i // 4), 0.959 - 0.018 * (i // 4)))
        g.add(lisere([tuple(p - n * 0.003), tuple(p + n * 0.0014)], [0.0044, 0.0024], CUIR, n=3))
    # trou d'oreille
    p, n = v.poser(OREILLE)
    g.add(lisere([tuple(p + np.array((0, 0.004, 0.013))), tuple(p + n * 0.001), tuple(p - np.array((0, 0.004, 0.012)))], [0.003, 0.0085, 0.003], NOIR, n=5))
    g.add(_moustaches(v))
    # crocs : un phoque reste un carnassier
    lx = _levre
    for x, y, L in ((0.030, 0.893, 0.026), (0.010, 0.902, 0.011), (0.044, 0.862, 0.014), (0.050, 0.838, 0.013), (0.053, 0.815, 0.012)):
        g.add(griffe((x, y - 0.010, lx(y) + 0.010), (x * 0.96, y - 0.012, lx(y) - L), 0.0062 if L > 0.02 else 0.0050, col=DENT, pointe=DENT, haut=(0, 1, 0), plat=0.7))
    m.add(g.both())
    m.add(teinter(masse((0, 0.765, 0.905), (0.080, 0.050, 0.030)), GUEULE))
    m.add(_taches(v, [_semis(v, 3, (0.60, 0.80, 0.90, 1.07), g_, lambda y, z: 0 if math.hypot(y - 0.795, z - 1.036) < 0.085 or math.hypot(y - 0.655, z - 1.04) < 0.04 else 1, taille_=(0.016, 0.027)) for g_ in (3, 9)],
                  lambda p: mix(TACHE, TAUPE, 0.35 + 0.3 * _al(p, 2)), haut_=0.0030, pas_=0.06))
    return m


def bouche():
    w = _c((0.60, 0.098), (0.70, 0.100), (0.77, 0.096), (0.83, 0.088), (0.875, 0.076), (0.910, 0.052), (0.930, 0.024), (1.0, 0.02))
    b = _c((0.60, 0.830), (0.70, 0.838), (0.78, 0.852), (0.85, 0.868), (0.895, 0.885), (1.0, 0.89))
    v = fuseau(lambda y: 0.955, b, w, lambda y: 0.908, 0.660, 0.930, _c((0.5, 0.86), (0.66, 0.88), (0.74, 1.0), (1.2, 1.0)), carre=2.2)
    lev = np.vectorize(_levre)
    v.tranche(lambda p: lev(np.clip(p[..., 1], 0.60, 0.95)) - 0.0005 - p[..., 2], k=0.004)
    v.cut_ell((0, 0.820, 0.912), (0.056, 0.070, 0.018), k=0.008)
    zo = lambda p, n: "gueule" if n.z > 0.4 else "peau"
    m = filets(taille(v, 34, 0.0070, lambda p, n: GUEULE if n.z > 0.4 else mix(CLAIR_O, TAUPE, 0.45 + 0.35 * _al(p, 5)), zo, nuance=0.09, compact=0.12, doux=0.4))
    g = Geo()
    for x, y, L in ((0.024, 0.878, 0.024), (0.008, 0.884, 0.010), (0.043, 0.848, 0.013), (0.050, 0.825, 0.013), (0.055, 0.800, 0.011)):
        z = _levre(y)
        g.add(griffe((x, y - 0.006, z - 0.010), (x * 1.02, y - 0.006, z + L), 0.0060 if L > 0.02 else 0.0048, col=DENT, pointe=DENT, haut=(0, 1, 0), plat=0.7))
    m.add(g.both())
    m.add(teinter(masse((0, 0.800, 0.898), (0.046, 0.075, 0.012)), GENCIVE))
    return m


def yeux():
    """Gros œil noir et mouillé, sans blanc ni iris lisible, au fond d'une paupière lourde."""
    b = [(math.cos(math.tau * j / 10), math.sin(math.tau * j / 10)) for j in range(10)]
    return oeil(0.0275, [(0.0370 * a, 0.0325 * c * (0.88 if c > 0 else 1)) for a, c in b], [(0.0258 * a, 0.0225 * c * (0.62 if c > 0 else 1)) for a, c in b],
                srgb("#201a18"), srgb("#151112"), srgb("#4a4341"), prof=0.0060, pupille=26, cote=14)


# ----------------------------------------------------------------------------- palmes
def palme(o, u, w, doigts, flat, k=0.010, base=None):
    """Palme à doigts soudés : capsules aplaties, dans le plan (u : vers le bout, w : vers le bord de fuite) posé en o.

    doigts : [[(a, b, rayon)...]] le long de u et de w. Les creux entre les doigts et le bord festonné viennent du fondu étroit."""
    o, u, w = np.asarray(o, float), _u(u), np.asarray(w, float)
    w = _u(w - u * (w @ u))
    n = np.cross(u, w)
    M = np.stack([u, w, n], -1)
    v = Volume(False)
    for d in doigts:
        P = [np.array((a, b, 0.0)) for a, b, _ in d]
        R = [r for *_, r in d]

        def fn(p, P=P, R=R):
            q = (p - o) @ M
            q[..., 2] /= flat
            s = None
            for a, b, ra, rb in zip(P, P[1:], R, R[1:]):
                ab = b - a
                t = np.clip(((q - a) @ ab) / max(ab @ ab, 1e-12), 0.0, 1.0)
                e = np.linalg.norm(q - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)
                s = e if s is None else np.minimum(s, e)
            return s * (flat ** 0.5)
        W = [o + M @ np.array((a, b, 0.0)) for a, b, _ in d]
        e = max(R)
        v._push(fn, k, False, np.min(W, axis=0) - e, np.max(W, axis=0) + e)
    return v


def _u(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


def _peau_p(o, u, L, sombre=0.35):
    o, u = np.asarray(o, float), _u(u)

    def f(p, n):
        t = float((np.array(tuple(p)) - o) @ u) / L
        if _al(p, 13) > 0.34 - 0.5 * (t - 0.4):
            return mix(TACHE, DOS, 0.3 + 0.4 * _al(p, 3))
        c = mix(CLAIR_O, TAUPE, 0.35 + 0.4 * _al(p, 6) + 0.35 * max(0.0, n.x))
        return mix(c, mix(DOS, TACHE, 0.4 + 0.4 * _al(p, 3)), min(1.0, sombre * 0.6 + 0.45 * pas(0.35, 0.95, t)))
    return f


# bras : plonge vers l'arrière et le dehors ; w regarde vers l'arrière
P_U, P_W = (0.265, -0.150, -0.390), (0.10, -1.0, 0.30)
P_L = float(np.linalg.norm(P_U))


def _main(a0, a1):
    """Cinq doigts dans l'éventail ; seule la tranche a0-a1 est gardée (bras, puis palme)."""
    d = [[(-0.06, 0.006, 0.078), (0.10, 0.004, 0.076), (0.28, -0.012, 0.056), (0.430, -0.008, 0.038), (0.535, 0.020, 0.0200)],
         [(-0.06, 0.030, 0.074), (0.12, 0.034, 0.070), (0.28, 0.032, 0.044), (0.420, 0.042, 0.030), (0.520, 0.060, 0.0195)],
         [(0.00, 0.050, 0.064), (0.14, 0.064, 0.054), (0.28, 0.074, 0.037), (0.400, 0.086, 0.027), (0.485, 0.100, 0.0185)],
         [(0.02, 0.066, 0.054), (0.15, 0.090, 0.044), (0.27, 0.108, 0.033), (0.370, 0.124, 0.025), (0.435, 0.137, 0.0175)],
         [(0.04, 0.076, 0.044), (0.15, 0.108, 0.036), (0.25, 0.134, 0.028), (0.330, 0.154, 0.022), (0.372, 0.166, 0.0165)]]
    v = palme(EPAULE, P_U, P_W, d, 0.40)
    u, e = _u(P_U), np.array(EPAULE)
    v.plane(e + u * a0, -u, k=0.02)
    v.plane(e + u * a1, u, k=0.02)
    return v


def avant():
    peau = _peau_p(EPAULE, P_U, P_L)
    c = float((np.array(COUDE) - np.array(EPAULE)) @ _u(P_U))
    h = filets(taille(_main(-0.12, c + 0.055), 34, 0.0085, peau, nuance=0.16, compact=0.10, doux=0.4, tol=0.10))
    b = filets(taille(_main(c - 0.045, 0.60), 74, 0.0062, peau, nuance=0.16, compact=0.06, doux=0.3, tol=0.08))
    # griffes au bout des doigts : elles mordent la glace et la roche
    u, w = _u(P_U), np.asarray(P_W, float)
    w = _u(w - u * (w @ u))
    e, g = np.array(EPAULE), Geo()
    for a, q in ((0.546, 0.022), (0.532, 0.062), (0.496, 0.102), (0.445, 0.140), (0.382, 0.170)):
        p = e + u * a + w * q
        d = _u(u + 0.22 * w)
        g.add(griffe(p - d * 0.004, p + d * 0.026, 0.0070, col=CUIR, pointe=NOIR, haut=tuple(np.cross(w, u)), courbe_=0.12))
    b.add(g)
    return h, b


def queue():
    def tr(y0, y1, a, b, k):
        return filets(taille(tronc(y0, y1, _c((y0 - 0.1, 0.89), (y0, 0.90), (a, 1.0), (b, 1.0), (y1, 0.93), (y1 + 0.1, 0.92))), k, 0.0095, robe, zone, nuance=0.17, compact=0.10, doux=0.4, tol=0.10))
    s1 = tr(-0.615, -0.400, -0.570, -0.470, 26)
    s2 = tr(-0.710, -0.520, -0.665, -0.570, 20)
    s3 = tr(-0.800, -0.615, -0.740, -0.665, 16)
    # palmes arrière : deux éventails de cinq doigts, à demi ouverts, soudés à la croupe
    o, U, W = (0.030, -0.700, 0.392), (0.46, -0.90, -0.26), (0.55, 0.10, -0.80)
    d = [[(-0.03, 0.000, 0.052), (0.08, 0.050, 0.046), (0.19, 0.100, 0.036), (0.290, 0.142, 0.0220)],
         [(-0.03, 0.000, 0.050), (0.09, 0.020, 0.040), (0.19, 0.048, 0.031), (0.272, 0.070, 0.0200)],
         [(-0.03, -0.004, 0.048), (0.09, -0.010, 0.038), (0.18, -0.006, 0.030), (0.258, 0.000, 0.0195)],
         [(-0.03, -0.008, 0.046), (0.09, -0.040, 0.038), (0.18, -0.060, 0.030), (0.262, -0.070, 0.0200)],
         [(-0.03, -0.012, 0.044), (0.09, -0.066, 0.040), (0.18, -0.108, 0.032), (0.275, -0.140, 0.0215)]]
    v = palme(o, U, W, d, 0.36, k=0.008)
    m = filets(taille(v, 44, 0.0062, _peau_p(o, U, 0.26, 0.6), nuance=0.16, compact=0.06, doux=0.3, tol=0.08))
    s3.add(m.both())
    return s1, s2, s3


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, pitch=0, yaw=38, roll=14)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS_A, None, dict(pitch=17)), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
