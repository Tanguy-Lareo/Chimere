"""Dromadaire : modèle définitif, d'après l'artwork 18 (en haut à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (200 px par mètre) : sommet de la bosse 2,07 m, garrot 1,83, croupe 1,70, ventre 1,05, poitrail y = 0,73,
fesse y = -0,65, creux de l'encolure (0,97 ; 1,46), œil (1,45 ; 1,97), bout du nez y = 1,84, genou 0,66, jarret 0,64.
"""
import math

import numpy as np
from mathutils.bvhtree import BVHTree

from atelier import *
from atelier import _alea, _unit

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
AXE = [((0, 1.335, 1.890), 0.104), ((0, 1.348, 1.790), 0.126), ((0, 1.330, 1.650), 0.138), ((0, 1.250, 1.490), 0.142), ((0, 1.120, 1.365), 0.150),
       ((0, 0.965, 1.300), 0.166), ((0, 0.800, 1.345), 0.212), ((0, 0.600, 1.440), 0.250)]


def encolure():
    v = Volume()
    v.chain(AXE, k=0, sx=0.74)
    v.chain([((0.050, 1.290, 1.720), 0.052), ((0.064, 1.240, 1.560), 0.056), ((0.085, 1.090, 1.390), 0.070), ((0.120, 0.880, 1.390), 0.092)], k=0.025)   # muscle latéral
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


def _place(v, u, a, leve=0.0):
    """Point sur la peau du cou : u le long de l'axe, a en degrés depuis la gorge (positif : flanc gauche)."""
    c, r, d = _axe(u)
    av = np.cross([1.0, 0, 0], d)
    av = av if av[1] * 0.6 - av[2] > 0 else -av
    hors = math.sin(math.radians(a)) * np.array([1.0, 0, 0]) + math.cos(math.radians(a)) * av
    p, n = v.poser(c + hors * r)
    return p + n * leve, n


def pointe(v, depuis, vers, W, ton, leve=0.030, epaule=0.42, bombe=0.014, cerne=0.0065, base=0.0):
    """Grande mèche plate en fer de lance : deux pans, une arête, un chant sombre qui la détache du rang d'en dessous.

    depuis, vers : (u, angle) de la racine et de la pointe. Peu de facettes et un seul ton, sinon le cou devient un damier."""
    g = Geo()
    en = lambda t: (depuis[0] + (vers[0] - depuis[0]) * t, depuis[1] + (vers[1] - depuis[1]) * t)
    (r, nr), (m, nm), (b, nb) = (_place(v, *en(t)) for t in (0.0, epaule, 1.0))
    ax = _unit(b - r)
    rows = []
    for p, n, w, h in ((r, nr, 0.62, -0.010), (m, nm, 1.0, base + 0.010 + 0.25 * leve)):
        c, l = np.cross(ax, n), []
        for s_ in (1, 0, -1):
            q = p + c * s_ * w * W / 2
            if s_:
                q, k = v.poser(q)
                q = q + k * h
            else:
                q = q + n * (h + bombe * w)
            l.append(q)
        rows.append(l + [v.poser(l[0])[0] + nm * (h - 0.016), v.poser(l[2])[0] + nm * (h - 0.016)])
    leve += base
    T, B = g.vert(b + nb * leve, ton), g.vert(b + nb * (leve - 0.012), ton)
    R, S = ([g.vert(p, ton) for p in l] for l in rows)
    nuit = mix(OMBRE, NOIR, 0.35)

    def f(ids, a, col):
        g.fc[len(g.f)] = [tuple(min(1.0, x) for x in c) + (k,) for c, k in zip(col, a)]
        g.face(ids, POIL)
    for i, j, e in ((0, 1, 1.07), (1, 2, 0.90)):
        clair, fonce = tuple(x * e for x in ton), tuple(x * e for x in mix(ton, OMBRE, 0.85))
        f((R[i], R[j], S[j]), (0, 0, 0.4), (fonce, fonce, clair)); f((R[i], S[j], S[i]), (0, 0.4, 0.4), (fonce, clair, clair))
        f((S[i], S[j], T), (0.4, 0.4, 0.9), (clair,) * 3)
    for i, k, sens in ((0, 3, 1), (2, 4, -1)):
        for t, a in (((R[k], R[i], S[i]), (0, 0, 0.4)), ((R[k], S[i], S[k]), (0, 0.4, 0.4)), ((S[k], S[i], T), (0.4, 0.4, 0.9)), ((S[k], T, B), (0.4, 0.9, 0.9))):
            f(t if sens > 0 else (t[0], t[2], t[1]), a, (nuit,) * 3)
    for t in ((S[3], B, S[4]), (R[3], S[3], S[4]), (R[3], S[4], R[4]), (R[3], R[1], R[0]), (R[3], R[4], R[1]), (R[4], R[2], R[1])):     # dessous et racine : volume fermé
        f(t, tuple(0 if q in R else 0.9 if q == B else 0.4 for q in t), (nuit,) * 3)
    # cerne : la même lame, plus large et noire, juste dessous
    c = np.cross(ax, nm)
    o = [g.vert(q, nuit) for q in (rows[1][0] + c * cerne - nm * 0.006, b + nb * (leve - 0.009) + ax * cerne * 1.9, rows[1][2] - c * cerne - nm * 0.006, r + nr * 0.001, m - nm * 0.012)]
    for t in ((0, 1, 2), (0, 2, 3), (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)):
        f([o[q] for q in t], [(0.4, 0.9, 0.4, 0, 0.3)[q] for q in t], (nuit,) * 3)
    return g


def cou():
    # peau : sombre sous la ganache et entre les mèches, claire à la base
    m = taille(encolure(), 62, 0.0125, lambda p, n: mix(plans(p, n), mix(CRIN, OMBRE, 0.55), 0.85 * pas(1.20, 1.34, p.y - 0.25 * (p.z - 1.5))) if p.z < 1.67 else mix(OMBRE, NOIR, 0.45), nuance=0.12)
    v, rng = ensemble(), np.random.default_rng(8)
    # trois rangs, posés du plus bas au plus haut : (racine u, angle), (pointe u, angle), largeur, ton (0 ombre, 1 clair), levée
    rangs = [
        ((0.36, 0), (0.70, 0), 0.130, 0.10, 0.035, 0.000), ((0.33, 40), (0.63, 30), 0.140, 0.25, 0.020, 0.004), ((0.33, 88), (0.60, 74), 0.150, 0.55, 0.008, 0.000),
        ((0.24, 0), (0.54, 0), 0.110, 0.10, 0.045, 0.004), ((0.17, 24), (0.49, 20), 0.120, 0.22, 0.026, 0.018), ((0.16, 62), (0.50, 48), 0.140, 0.42, 0.020, 0.014), ((0.17, 104), (0.46, 92), 0.150, 0.60, 0.012, 0.010),
        ((0.10, 0), (0.33, 0), 0.090, 0.20, 0.044, 0.010), ((0.115, 34), (0.30, 28), 0.110, 0.55, 0.030, 0.020), ((0.085, 72), (0.36, 56), 0.140, 0.95, 0.022, 0.026), ((0.035, 112), (0.30, 98), 0.140, 1.00, 0.020, 0.030)]
    nuque = [((0.30, 150), (0.45, 158), 0.130, 0.45, 0.030, 0.012), ((0.30, 180), (0.47, 180), 0.100, 0.35, 0.040, 0.012), ((0.19, 148), (0.37, 158), 0.140, 0.60, 0.040, 0.030), ((0.18, 180), (0.36, 180), 0.110, 0.40, 0.050, 0.030),
             ((0.08, 146), (0.27, 156), 0.140, 0.75, 0.045, 0.045), ((0.07, 180), (0.26, 180), 0.110, 0.45, 0.055, 0.045), ((0.00, 142), (0.15, 154), 0.120, 0.90, 0.040, 0.050), ((0.00, 180), (0.15, 180), 0.110, 0.50, 0.050, 0.050)]
    for r, b, W, t, h, base in rangs + nuque:
        for c in ((1, -1) if 0 < r[1] < 180 else (1,)):
            j = rng.uniform(-1, 1, 4)
            m.add(pointe(v, (r[0], c * r[1]), (b[0] + 0.020 * j[0], c * (b[1] + 5 * j[1])), W * (1 + 0.08 * j[2]), mix(CRIN, CRIN_C, min(1.0, max(0.0, t + 0.12 * j[3]))), h, base=base))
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


OEIL, OREILLE, MACHOIRE = H(0.244, 0.014, 0.094), H(0.075, 0.030, 0.080), H(0.130, -0.085)
_lev = courbe([(0.0, -0.40), (0.350, -0.28), (0.402, -0.082), (0.415, -0.0700), (0.460, -0.0860), (0.510, -0.1000), (0.590, -0.1150), (0.630, -0.1220), (0.680, -0.1200)])
_lej = courbe([(0.0, 0.02), (0.350, -0.040), (0.402, -0.066), (0.415, -0.0700), (0.460, -0.0860), (0.510, -0.1000), (0.590, -0.1100), (0.680, -0.1080)])


def _dl(p, f):
    p = np.asarray(p, float)
    return p[..., 2] - 1.970 - _monte(p[..., 1] - 1.215) - f(p[..., 1] - 1.215)


def crane():
    v = Volume()
    v.ell(H(0.095, 0.008), (0.082, 0.095, 0.098), k=0)                                                       # nuque
    v.ell(H(0.158, 0.046), (0.084, 0.112, 0.090), k=0.03)                                                    # crâne haut, front bombé
    v.chain([(H(0.238, 0.048), 0.075), (H(0.350, 0.016), 0.060), (H(0.470, 0.011), 0.056), (H(0.542, 0.000), 0.052)], k=0.025)        # chanfrein droit
    v.chain([(H(0.210, -0.050, 0.020), 0.078), (H(0.350, -0.052, 0.016), 0.058), (H(0.490, -0.052, 0.020), 0.055), (H(0.552, -0.062, 0.020), 0.052)], k=0.03)   # joue, babine
    v.ell(H(0.175, -0.100, 0.036), (0.052, 0.090, 0.106), k=0.015, pitch=-10)                                # sous la ganache
    v.chain([(H(0.200, -0.146, 0.026), 0.054), (H(0.350, -0.120, 0.022), 0.046)], k=0.025)
    v.chain([(H(0.155, 0.068, 0.070), 0.022), (H(0.235, 0.082, 0.082), 0.022), (H(0.325, 0.046, 0.064), 0.016)], k=0.014)             # arcade
    v.ell(H(0.408, -0.058, 0.048), (0.016, 0.020, 0.024), k=0.010)                                           # bourrelet de la commissure
    v.ell(H(0.578, -0.072, 0.027), (0.030, 0.046, 0.056), k=0.012, pitch=-8)                                 # lèvre supérieure : deux lobes qui débordent
    v.cut_ell(H(0.244, 0.014, 0.118), (0.028, 0.080, 0.042), k=0.012)                                        # orbite
    v.cut_chain([(H(0.600, 0.020), 0.006), (H(0.632, -0.040), 0.014), (H(0.634, -0.120), 0.016)], k=0.006)   # lèvre fendue
    v.tranche(lambda p: _dl(p, _lev), k=0.004)
    v.plane(H(0.020, 0.0), (0, -1, 0.05), k=0.02)
    return v


def _sur(m):
    """(t, d) -> point de la maille m vu de profil, flanc gauche : pour dessiner sur les facettes elles-mêmes."""
    arbre = BVHTree.FromPolygons([Vector(p) for p in m.v], [f for f, _ in m.f])

    def en(t, d, x=None):
        o, r = (Vector(H(t, d, 0.3)), Vector((-1, 0, 0))) if x is None else (Vector(H(0.9, d, x)), Vector((0, -1, 0)))
        p, n, _, _ = arbre.ray_cast(o, r)
        return (np.array(H(t, d, 0.04)), np.array((1.0, 0, 0))) if p is None else (np.array(p), np.array(n if n.dot(r) < 0 else -n))
    return en


def bandes(rangs, cols, fond, mat=DUR, alpha=1.0):
    """Relief posé entre rangs de points successifs, une couleur par ruban. fond : décalage du dos caché.

    Le volume est fermé : l'export recalcule les normales, une nappe ouverte y perdrait une facette sur deux."""
    g = Geo()
    dos_ = [(np.asarray(a, float) + np.asarray(b, float)) / 2 + np.asarray(fond, float) for a, b in zip(rangs[0], rangs[-1])]
    ids = [[g.vert(q, NOIR) for q in r] for r in list(rangs) + [dos_]]
    n, m = len(ids), len(dos_)

    def f(t, col, e=1.0):
        g.fc[len(g.f)] = tuple(min(1.0, x * e) for x in col[:3]) + (alpha,)
        g.face(t, mat)
    for k in range(n):
        a, b, col = ids[k], ids[(k + 1) % n], cols[min(k, len(cols) - 1)]
        for i in range(m - 1):
            for t in ((a[i], a[i + 1], b[i + 1]), (a[i], b[i + 1], b[i])):
                f(t, col, 1 + 0.06 * _alea(sum((g.v[q] for q in t), Vector()) / 3, 4))
    for i in (0, m - 1):
        for k in range(1, n - 1):
            f((ids[0][i], ids[k][i], ids[k + 1][i]), NOIR)
    return g


def ganache(face):
    """L'écu de la mâchoire : une coque à part (matière Poil, que le jeu ne soude pas), en surplomb sur le cou, chant noir."""
    v = Volume()
    v.ell(H(0.176, -0.106, 0.072), (0.046, 0.108, 0.120), k=0, pitch=-10)
    v.chain([(H(0.205, -0.170, 0.060), 0.054), (H(0.300, -0.148, 0.041), 0.048), (H(0.345, -0.130, 0.018), 0.040)], k=0.020)
    v.plane(H(0.0, -0.236), (0, 0.10, -1), k=0.004)
    v.plane(H(0.074, 0.0), (0, -1, 0), k=0.004)
    cote = lambda p, n: "chant" if n.y < -0.62 or n.z < -0.72 or p.x < 0.050 else "ecu"
    g = taille(v, 34, 0.0070, lambda p, n: mix(OMBRE, NOIR, 0.35) if cote(p, n) == "chant" else face(p, n), cote, nuance=0.11, compact=0.25, doux=0.3, mat=POIL)
    for k in range(len(g.f)):
        c = g.fc[k]
        g.fc[k] = [tuple(q[:3]) + (0.5,) for q in (c if isinstance(c, list) else [c] * 3)]
    # trait d'ombre sous l'écu : l'arête se lit même quand la lumière est à plat
    bord = [(0.090, -0.020), (0.080, -0.065), (0.066, -0.110), (0.073, -0.165), (0.105, -0.206), (0.165, -0.236), (0.230, -0.231), (0.300, -0.210), (0.345, -0.182)]
    dehors, dedans = [], []
    for t, d in bord:
        x = float(np.interp(t, (0.066, 0.230, 0.300, 0.345), (0.098, 0.094, 0.066, 0.045)))
        dehors.append(H(t, d, x))
        dedans.append(H(t + 0.35 * (0.19 - t), d + 0.35 * (-0.10 - d), x))
    g.add(bandes([dehors, dedans], (mix(OMBRE, NOIR, 0.5),), (-0.02, 0, 0), POIL, 0.5).both())
    return g


def naseau(m):
    """Fente en virgule, ourlée, qui file vers la fente de la lèvre."""
    en = _sur(m)
    #        t      haut    bas    ourlet du haut, du bas (largeur)
    L = [(0.458, 0.0365, 0.0355, 0.004, 0.004), (0.472, 0.0420, 0.0300, 0.015, 0.012), (0.496, 0.0395, 0.0250, 0.017, 0.013),
         (0.524, 0.0290, 0.0165, 0.016, 0.013), (0.550, 0.0130, 0.0035, 0.012, 0.010), (0.570, -0.0050, -0.0100, 0.008, 0.007), (0.586, -0.0220, -0.0250, 0.004, 0.004)]
    r = [[], [], [], [], [], []]
    for t, h, b, oh, ob in L:
        plein = min(1.0, (h - b) / 0.010)
        for k, (d, e) in enumerate(((h + oh, -0.002), (h, 0.0085 * plein), (h - 0.0005, 0.0035), (b + 0.0005, 0.0035), (b, 0.0070 * plein), (b - ob, -0.002))):
            p, n = en(t, d)
            r[k].append(p + n * e)
    clair, noir = mix(NEZ, SABLE_C, 0.35), NOIR
    g = bandes(r, (clair, noir, noir, noir, clair), (-0.012, 0, -0.004))
    # de la narine à la fente de la lèvre : un sillon noir bordé d'un filet clair
    r = [[], [], [], []]
    for d in np.linspace(-0.034, -0.119, 12):
        x, w = float(np.interp(-d, (0.034, 0.058, 0.088, 0.119), (0.036, 0.024, 0.012, 0.004))), 0.0010 + 0.022 * -d
        for k, (dx, e) in enumerate(((w + 0.0075, 0.001), (w, 0.0050), (w * 0.9, 0.0025), (-w, 0.0025))):
            p, n = en(0, d, max(0.0005, x + dx))
            r[k].append(p + n * e)
    return g.add(bandes(r, (clair, noir, noir), (0, -0.012, 0)))


def tete():
    levre = lambda p: _dl(np.asarray(p, float)[None], _lev)[0]

    def zone(p, n):
        t, d = td(p)
        if levre(p) < 0.0075 and t > 0.405:
            return "noir"
        if abs(p.x) < 0.0055 and t > 0.585 and d < -0.055:
            return "fente"
        if p.x > 0.04 and math.hypot((t - 0.246) / 0.082, d / 0.062) < 1:
            return "orbite"
        return "museau" if t - 0.4 * d > 0.44 else "face"

    def face(p, n):
        t, d = td(p)
        z = zone(p, n)
        if z == "noir":
            return NOIR
        c = mix(mix(SABLE, SABLE_S, 0.12 + 0.35 * _al(p, 6)), SABLE_C, 0.65 * pas(0.10, 0.90, n.z))
        c = mix(c, NEZ, 0.85 * pas(0.30, 0.46, t))
        c = mix(c, LEVRE, 0.60 * pas(0.47, 0.58, t - 0.5 * d) * pas(0.6, -0.1, n.z))
        if z == "fente":
            c = mix(LEVRE, OMBRE, 0.65)
        if z == "orbite":
            c = mix(c, SABLE_S, 0.45)
        return mix(c, OMBRE, 0.55 * pas(-0.05, -0.65, n.z) * pas(-0.05, -0.12, d) * pas(0.60, 0.45, t))
    v = crane()
    m = taille(v, 92, 0.0058, face, zone, nuance=0.12, compact=0.25, doux=0.85)
    m.add(naseau(m).both())
    m.add(ganache(face))
    return m


def bouche():
    v = Volume()
    v.chain([(H(0.190, -0.128, 0.026), 0.052), (H(0.330, -0.114, 0.024), 0.052), (H(0.440, -0.114, 0.018), 0.045), (H(0.535, -0.126, 0.014), 0.040)], k=0)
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
    """Grand œil sombre sous une paupière lourde ; les cils font une visière noire. Repère de la pièce : x dehors, y avant, z haut."""
    Y = np.linspace(-1, 1, 9)
    ligne = lambda pts: [np.interp(Y, [q[0] for q in pts], [q[k] for q in pts]) for k in (1, 2)]
    #                 place   y       z
    pli = ligne([(-1, -0.070, 0.016), (-0.6, -0.046, 0.040), (0, 0.000, 0.052), (0.55, 0.040, 0.041), (1, 0.072, 0.010)])
    cil = ligne([(-1, -0.068, 0.010), (-0.6, -0.040, 0.0155), (0, 0.000, 0.0180), (0.55, 0.036, 0.0130), (1, 0.068, 0.004)])
    sous = ligne([(-1, -0.066, 0.008), (-0.6, -0.038, -0.018), (0, 0.004, -0.032), (0.55, 0.040, -0.021), (1, 0.066, 0.002)])
    cerne = ligne([(-1, -0.068, 0.002), (-0.6, -0.046, -0.036), (0, 0.004, -0.057), (0.55, 0.045, -0.044), (1, 0.070, -0.006)])
    X = lambda y, z: -2.4 * y * y - 1.5 * z * z
    P = lambda l, x, dz=0.0, k=1.0: [np.array((X(y, z) + (x[i] if isinstance(x, list) else x), y * k, z + dz)) for i, (y, z) in enumerate(zip(*l))]
    bosse = [0.004 + 0.009 * (1 - abs(y) ** 3) for y in Y]
    milieu = [(np.asarray(pli[k]) * 0.45 + np.asarray(cil[k]) * 0.55) for k in (0, 1)]
    noir, brun = srgb("#120d0b"), srgb("#8a6340")
    # paupière haute, cils, fond, paupière basse, poche
    g = bandes([P(pli, -0.010, 0.007), P(pli, -0.002), P(milieu, [b + 0.002 for b in bosse]), P(cil, bosse), P(cil, [b + 0.007 for b in bosse], -0.007, 1.04), P(cil, -0.001, -0.004)],
               (OMBRE, mix(SABLE, SABLE_C, 0.4), mix(SABLE, SABLE_S, 0.35), noir, noir), (-0.012, 0, 0))
    g.add(bandes([P(cil, -0.001, 0.0), P(sous, -0.001, -0.002)], (noir,), (-0.015, 0, 0)))
    g.add(bandes([P(sous, -0.005, 0.0), P(sous, 0.0045), P(sous, 0.0055, -0.006, 1.02), P(cerne, -0.006)], (noir, noir, brun), (-0.012, 0, 0)))
    # globe
    R, cx, n = 0.036, -0.028, 14

    def disque(a, k, col, dx=0.0, bord=None):
        x, q = cx + R * k * math.cos(math.radians(a)) + dx, R * k * math.sin(math.radians(a))
        r = [np.array((x, q * math.cos(2 * math.pi * j / n), q * math.sin(2 * math.pi * j / n) - 0.004)) for j in range(n)]
        ids = [g.vert(q_, col) for q_ in r + [np.array((cx + R * k + dx, 0, -0.004)), np.array((x - 0.004, 0, -0.004))]]
        for j in range(n):
            bas_ = 0.5 - 0.5 * math.sin(2 * math.pi * (j + 0.5) / n)                                          # l'iris s'éclaire vers le bas
            for c in (n, n + 1):
                g.fc[len(g.f)] = mix(col, bord, bas_) if bord else col
                g.face((ids[c], ids[j], ids[(j + 1) % n]), DUR)
    disque(54, 1.00, srgb("#170f0b"), 0.0, srgb("#643b22"))
    disque(27, 1.05, srgb("#0a0706"))
    for y, z, r in ((-0.008, 0.0050, 0.0050), (0.011, -0.013, 0.0024)):
        c = np.array((cx + R * 1.085, y, z - 0.002))
        ids = [g.vert(c + q_, (0.8, 0.8, 0.74)) for q_ in ((0, r, 0), (0, 0, r), (0, -r, 0), (0, 0, -r), (-0.004, 0, 0))]
        for t in ((0, 1, 2), (0, 2, 3), (0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)):
            g.fc[len(g.f)] = (0.82, 0.80, 0.74)
            g.face([ids[q_] for q_ in t], DUR)
    return g


def oreilles():
    b, e = H(0.075, 0.030, 0.080), H(0.020, 0.128, 0.120)
    prof = [(-0.25, 0.050, 0.030, 0.007), (0.0, 0.080, 0.046, 0.009), (0.25, 0.102, 0.046, 0.009), (0.52, 0.104, 0.036, 0.009), (0.78, 0.078, 0.022, 0.008), (0.93, 0.042, 0.010, 0.006), (1.0, 0.008, 0.003, 0.002)]
    return feuille(b, e, (0.72, 0.68, -0.05), prof, mix(SABLE, SABLE_S, 0.35), mix(SABLE_S, OMBRE, 0.55), SABLE_C, CALE_S)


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
