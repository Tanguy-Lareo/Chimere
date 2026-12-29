"""Dragon : modèle définitif, d'après l'artwork 11 (en haut à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image par projection (caméra -54°, 3°) : garrot 0,77 m, croupe 0,66, crâne 1,11, museau (y 1,02 ; z 0,94),
œil (0,87 ; 1,02), poignet d'aile (0,42 ; 1,13), bout de l'aile (-0,97 ; 0,55). Robe assombrie : une bête de proie, pas une peluche.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea
from membrane import Voilure, endroit
from oiseau import Bouclier
from varan import trou

A = "dragon"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#12110e")
OLIVE = srgb("#535140")
OLIVE_SOMBRE = srgb("#3a392f")
OLIVE_CLAIR = srgb("#7f7961")
MOUSSE = srgb("#605a45")
OCRE = srgb("#86694c")        # plastron
OCRE_CLAIR = srgb("#ae8f66")
OCRE_SOMBRE = srgb("#4e3a28")
MEMBRANE = srgb("#8f7461")
MEMBRANE_SOMBRE = srgb("#57463b")
CORNE_B, CORNE_P = srgb("#7d6a58"), srgb("#b89c80")
IVOIRE = srgb("#d0ac84")
OS_C = srgb("#d8c9a6")
CHAIR = srgb("#6d3c34")

# Points d'articulation
HANCHE, GENOU, CHEVILLE = (0.190, -0.235, 0.545), (0.190, -0.148, 0.335), (0.190, -0.445, 0.100)
EPAULE, COUDE, POIGNET = (0.190, 0.315, 0.590), (0.190, 0.145, 0.430), (0.190, 0.285, 0.110)
COU, TETE, QUEUE, CORPS = (0, 0.40, 0.660), (0, 0.690, 1.010), (0, -0.400, 0.555), (0, 0, 0.55)
MACHOIRE = (0, 0.790, 0.945)
AILE = (0.125, 0.215, 0.680)
DOS = (0, 0, 0.700)


def _al(p, g):
    x, a = abs(p[0]), g * 1.7
    return 0.5 * (math.sin(29 * p[1] + 17 * p[2] + a) * math.cos(23 * p[2] - 21 * x + 2.1 * a) + math.sin(47 * p[1] - 39 * p[2] + 3.3 * a + 31 * x))


def cuir(p, n=None):
    """Olive sombre, plus clair là où le jour frappe, presque noir dans les creux du dessous."""
    k = _al(p, 3)
    c = mix(OLIVE, MOUSSE, 0.8 * k) if k > 0 else mix(OLIVE, OLIVE_SOMBRE, -0.65 * k)
    if n is not None:
        c = mix(c, OLIVE_CLAIR, 0.30 * pas(0.2, 0.9, n.z))
        c = mix(c, OLIVE_SOMBRE, 0.55 * pas(-0.1, -0.8, n.z))
    return c


def ocre(p):
    k = _al(p, 5)
    return mix(OCRE, OCRE_CLAIR, 0.8 * k) if k > 0 else mix(OCRE, OCRE_SOMBRE, -0.7 * k)


# ----------------------------------------------------------------------------- outils propres au dragon
def epine(p, bout, L, W, col, pointe, mat=POIL):
    """Lame d'échine : base en losange (L le long, W en travers) enfouie en p, pointe en bout."""
    p, b = np.asarray(p, float), np.asarray(bout, float)
    ax = b - p
    lon = np.array((0.0, 1.0, 0.0)) if abs(ax[1]) < 0.9 * np.linalg.norm(ax) else np.array((0.0, 0.0, 1.0))
    lon = lon - ax * lon.dot(ax) / ax.dot(ax); lon /= np.linalg.norm(lon)
    tra = np.cross(ax, lon); tra /= np.linalg.norm(tra)
    g = Geo()
    base = [p + lon * L / 2, p + tra * W / 2, p - lon * L / 2, p - tra * W / 2]
    m = p + ax * 0.45
    mil = [m + lon * L * 0.24, m + tra * W * 0.30, m - lon * L * 0.36, m - tra * W * 0.30]
    r0, r1 = [g.vert(q, col) for q in base], [g.vert(q, col) for q in mil]
    t = g.vert(b, pointe)

    def f(ids, c, a):
        va, vb, vc = (g.v[i] for i in ids)
        if (vb - va).cross(vc - va).dot((va + vb + vc) / 3 - Vector(p + ax * 0.25)) < 0:
            ids = (ids[0], ids[2], ids[1])
        g.fc[len(g.f)] = [tuple(min(1.0, x) for x in c[:3]) + (a,)] * 3
        g.face(ids, mat)
    for i in range(4):
        j = (i + 1) % 4
        e = 1.18 if i in (0, 3) else 0.78
        c0, c1 = tuple(x * e for x in col), tuple(x * e for x in mix(col, pointe, 0.7))
        f((r0[i], r0[j], r1[j]), c0, 0.05); f((r0[i], r1[j], r1[i]), c0, 0.05)
        f((r1[i], r1[j], t), c1, 0.8)
    return g


def plastron(vol, stations, col, n=7, leve=0.015, filet=0.0045):
    """Plaques ventrales en travers, qui se recouvrent vers le bas. stations : [((y, z), demi-largeur, relevé des bords)]
    le long de la ligne de gorge ; la plaque i va de la station i à la station i + 1 et déborde un peu."""
    g = Geo()
    us = np.linspace(-1, 1, n)

    def rang(st, dh):
        (y, z), w, r = st
        w *= 1.38; r *= 1.45
        out = []
        for u in us:
            q, nn = vol.poser((u * w, y - 0.5 * w * u * u, z + r * abs(u) ** 1.5))
            out.append(np.asarray(q) + np.asarray(nn) * dh)
        return out
    for i in range(len(stations) - 1):
        a, b = stations[i], stations[i + 1]
        c = tuple((b[0][k] - a[0][k]) * 0.16 for k in (0, 1))
        b2 = ((b[0][0] + c[0], b[0][1] + c[1]), b[1], b[2])
        f_ = min(0.4, filet / max(1e-5, math.hypot(b[0][0] - a[0][0], b[0][1] - a[0][1])))
        m = tuple((x + (y_ - x) * (1 - f_)) for x, y_ in zip(a[0], b2[0])), a[1] + (b[1] - a[1]) * (1 - f_), a[2] + (b[2] - a[2]) * (1 - f_)
        R = [rang(a, 0.0005), rang(m, leve * 0.92), rang(b2, leve), rang(b2, -0.004)]
        ids = [[g.vert(p, col(Vector(p))) for p in r] for r in R]
        for j in (0, n - 1):                                                                       # flancs, pour une lame close
            for tri in ((ids[0][j], ids[1][j], ids[2][j]), (ids[0][j], ids[2][j], ids[3][j])):
                g.fc[len(g.f)] = [OCRE_SOMBRE + (0.3,)] * 3
                g.face(tri, POIL)
        for k, (r, s) in enumerate(zip(ids, ids[1:] + ids[:1])):
            for j in range(n - 1):
                ce = Vector(sum(R[k][j:j + 2]) / 2)
                t = (j + 0.5) / (n - 1) * 2 - 1
                cc = tuple(x * (1.04 - 0.34 * abs(t)) * (1 + 0.10 * math.sin(9.1 * i) + 0.04 * math.sin(5 * j)) for x in col(ce))
                cc = cc if k == 0 else tuple(x * 1.45 for x in cc) if k == 1 else tuple(x * 0.22 for x in cc)
                for tri, al in (((r[j], r[j + 1], s[j + 1]), 0.3), ((r[j], s[j + 1], s[j]), 0.3)):
                    va, vb, vc = (g.v[q] for q in tri)
                    nn = (vb - va).cross(vc - va)
                    ref = Vector(vol.grad(np.asarray(ce)[None])[0]) if k < 2 else Vector((0, b2[0][0] - a[0][0], b2[0][1] - a[0][1]))
                    g.fc[len(g.f)] = [tuple(min(1.0, x) for x in cc) + (al,)] * 3
                    g.face(tri if nn.dot(ref) > 0 else (tri[0], tri[2], tri[1]), POIL)
    return g


def _touche(vol, y, z, x=0.4):
    """Point du flanc gauche au droit de (y, z), ou None si le regard passe à côté."""
    for _ in range(40):
        d = float(vol.d(np.array([[x, y, z]]))[0])
        if d < 0.0008:
            return np.array((x, y, z))
        x -= d
        if x < 0:
            return None
    return None


def ecailles(vol, axe, ou, L=0.080, W=0.074, sur=None, graine=1, col=None, leve=0.011):
    """Écus rangés en quinconce sur le flanc gauche, tendus sur la peau. axe : [(y, z)] que suivent les rangs, dans le sens
    où les écus se couchent ; ou(p) : zone couverte. Chaque écu est cerné d'un filet clair (`pan`)."""
    ax = [np.asarray(p, float) for p in lisse(axe, 4)]
    s = np.concatenate([[0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(ax, ax[1:])])])
    plaques, k, u = [], 0, 0.0
    while u < s[-1]:
        c = np.array([np.interp(u, s, [p[a] for p in ax]) for a in (0, 1)])
        c2 = np.array([np.interp(min(u + 0.02, s[-1]), s, [p[a] for p in ax]) for a in (0, 1)])
        c1 = np.array([np.interp(max(u - 0.02, 0), s, [p[a] for p in ax]) for a in (0, 1)])
        d = (c2 - c1) / np.linalg.norm(c2 - c1)
        t = np.array((-d[1], d[0]))
        for j in range(-6, 7):
            o = c + t * (j + 0.5 * (k % 2)) * W * 0.90
            q = _touche(sur or vol, *o)
            if q is None:
                continue
            q, n = Vector(q), (sur or vol).grad(q[None])[0]
            if n[0] < 0.30 or not ou(q) or abs(vol.d(np.asarray(q)[None])[0]) > 0.02:
                continue
            al = _alea(q, graine)
            b = mix(OLIVE, MOUSSE, 0.5 + 0.5 * al) if al > -0.2 else mix(OLIVE, OLIVE_SOMBRE, -0.32 * al)
            b = mix(b, OLIVE_CLAIR, 0.16 + 0.25 * pas(0.0, 0.8, n[2]))

            def P(a, w, h):
                m = np.array((q.y, q.z)) + d * a * L * (1 + 0.10 * al) + t * w * W
                e = _touche(sur or vol, *m)
                return (tuple(e) if e is not None and abs(e[0] - q.x) < 0.05 else (q.x - 0.01, *m)), h
            plaques.append(([P(-0.50, -0.30, 0.000), P(-0.50, 0.30, 0.000), P(0.12, 0.50, 0.45 * leve), P(0.56, 0.03, leve), P(0.12, -0.50, 0.45 * leve)], col(q, b) if col else b))
        u += L * 0.66
        k += 1
    return pan(sur or vol, plaques, epais=0.004, filet=0.0032, eclat=1.55)


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.270, 0.545), (0.165, 0.235, 0.215), k=0, pitch=-14)                                       # cage
    v.chain([((0, 0.20, 0.590), 0.150), ((0, 0.00, 0.585), 0.128), ((0, -0.13, 0.575), 0.112), ((0, -0.28, 0.555), 0.118), ((0, -0.42, 0.545), 0.092)], k=0.05, sx=1.05)
    v.chain([((0, 0.33, 0.665), 0.135), ((0, 0.42, 0.690), 0.128)], k=0.06)                               # base du cou
    v.chain([((0, 0.30, 0.735), 0.040), ((0, 0.05, 0.700), 0.034), ((0, -0.20, 0.655), 0.034), ((0, -0.38, 0.610), 0.030)], k=0.04)   # échine
    v.ell((0, 0.44, 0.545), (0.120, 0.150, 0.160), k=0.05)                                                # poitrail large
    v.ell((0.105, 0.315, 0.590), (0.080, 0.120, 0.135), k=0.045)                                          # épaule
    v.ell((0.095, 0.175, 0.665), (0.060, 0.110, 0.055), k=0.04)                                           # muscle de l'aile
    v.ell((0.100, -0.245, 0.555), (0.075, 0.120, 0.110), k=0.045)                                         # hanche
    v.cut_ell((0.17, 0.03, 0.44), (0.055, 0.12, 0.075), k=0.05)                                           # flanc creusé
    return v


def _bas(p):
    """Positif sur le ventre et le poitrail."""
    lim = float(_ligne(p.y))
    return lim - p.z - (0.55 * abs(p.x) + 0.080) * pas(0.18, 0.36, p.y) + 0.010 * math.sin(60 * p.y)


_ligne = courbe([(-0.60, 0.44), (-0.30, 0.490), (-0.10, 0.500), (0.15, 0.430), (0.30, 0.440), (0.42, 0.62), (0.52, 0.84), (0.60, 1.00)])


def corps():
    v = tronc()
    m = filets(fini(v, 520, 0.0110, lambda p, n: ocre(p) if _bas(p) > 0 else cuir(p, n), limites=[(_bas, 0.15, 0.06)], doux=0.5, regul=0.3, nuance=0.16))
    t = ensemble()
    m.add(ecailles(v, [(0.44, 0.80), (0.33, 0.73), (0.20, 0.64), (0.10, 0.56)], lambda p: 0.10 < p.y < 0.42 and p.z > 0.62 and _bas(p) < -0.03 and p.x > 0.05, graine=4, sur=t).both())
    m.add(plastron(t, GORGE[8:], ocre))
    for (y, z, h) in ((0.335, 0.785, 0.070), (0.265, 0.770, 0.066), (0.190, 0.752, 0.058)):
        m.add(epine((0, y, z - 0.012), (0, y - 0.050, z + h), 0.075, 0.034, mix(OLIVE, MOUSSE, 0.5), CORNE_B))
    for i in range(6):
        y = -0.12 - 0.055 * i
        z = float(_echine(y))
        m.add(epine((0, y, z - 0.012), (0, y - 0.050, z + 0.034 + 0.003 * i), 0.055, 0.028, OLIVE, mix(OLIVE_CLAIR, CORNE_B, 0.5)))
    return m


_echine = courbe([(-0.45, 0.625), (-0.38, 0.640), (-0.20, 0.688), (0.05, 0.733), (0.30, 0.775)])

# Ligne de gorge : (y, z) de l'avant du cou jusqu'au ventre, demi-largeur de plaque, relevé des bords
GORGE = [((0.730, 0.905), 0.044, 0.020), ((0.708, 0.868), 0.052, 0.022), ((0.694, 0.828), 0.060, 0.024), ((0.682, 0.786), 0.066, 0.026), ((0.670, 0.742), 0.073, 0.028),
         ((0.656, 0.696), 0.081, 0.032), ((0.640, 0.648), 0.090, 0.035), ((0.622, 0.598), 0.099, 0.040), ((0.602, 0.546), 0.106, 0.045), ((0.572, 0.490), 0.110, 0.050), ((0.520, 0.432), 0.112, 0.052),
         ((0.445, 0.375), 0.110, 0.045), ((0.355, 0.340), 0.104, 0.035), ((0.255, 0.330), 0.094, 0.025), ((0.150, 0.350), 0.084, 0.015), ((0.045, 0.395), 0.072, 0.010)]


# ----------------------------------------------------------------------------- cou
def encolure():
    v = Volume()
    v.chain([((0, 0.360, 0.660), 0.150), ((0, 0.470, 0.735), 0.132), ((0, 0.550, 0.845), 0.110), ((0, 0.605, 0.940), 0.097), ((0, 0.680, 1.010), 0.082)], k=0, sx=0.88)
    v.chain([((0, 0.52, 0.600), 0.105), ((0, 0.595, 0.720), 0.080), ((0, 0.632, 0.830), 0.066), ((0, 0.690, 0.930), 0.050)], k=0.05)     # gorge
    v.chain([((0, 0.300, 0.755), 0.034), ((0, 0.390, 0.815), 0.030), ((0, 0.455, 0.920), 0.026), ((0, 0.545, 1.040), 0.024)], k=0.04)       # crête de nuque
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
    return _tout


def cou():
    v = encolure()
    m = filets(fini(v, 420, 0.0085, lambda p, n: ocre(p) if _bas(p) > 0 else mix(cuir(p, n), OLIVE_SOMBRE, 0.35), limites=[(_bas, 0.15, 0.05)], doux=0.5, regul=0.3, nuance=0.14))
    t = ensemble()
    m.add(ecailles(v, [(0.655, 1.060), (0.575, 0.985), (0.530, 0.890), (0.480, 0.790), (0.400, 0.690)], lambda p: _bas(p) < 0.012 and p.z > 0.68 and p.y < 0.70 and p.y > 0.34 and p.x > 0.018, L=0.082, W=0.070, graine=2, sur=t).both())
    m.add(plastron(t, GORGE[:9], ocre))
    # crête : lames recourbées vers l'arrière, plus longues à la nuque
    for y, z, h in ((0.585, 1.060, 0.075), (0.535, 1.012, 0.080), (0.492, 0.955, 0.080), (0.455, 0.895, 0.078), (0.420, 0.838, 0.072), (0.375, 0.795, 0.068)):
        q, n = t.poser((0, y - 0.10, z + 0.02))
        d = Vector((0, n[1], n[2])) * 0.62 + Vector((0, -0.45, -0.25))
        d.normalize()
        q = np.array((0, q[1], q[2]))
        m.add(epine(q - np.asarray(n) * 0.012, q + np.asarray(d) * h, 0.088, 0.036, mix(OLIVE, OLIVE_CLAIR, 0.30), mix(CORNE_P, OLIVE_CLAIR, 0.35)))
    return m


# ----------------------------------------------------------------------------- tête
OEIL = (0.0560, 0.868, 1.0230)
OREILLE = (0.0660, 0.752, 1.000)
_levre = courbe([(0.70, 0.955), (0.79, 0.960), (0.835, 0.9560), (0.88, 0.9360), (0.93, 0.9240), (0.975, 0.9180), (1.005, 0.9050), (1.05, 0.8900)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.765, 1.020), (0.074, 0.095, 0.084), k=0)                                                  # crâne
    v.chain([((0, 0.800, 1.018), 0.066), ((0, 0.890, 0.985), 0.052), ((0, 0.970, 0.955), 0.044), ((0, 1.000, 0.943), 0.038)], k=0.02, sx=0.95)
    v.ell((0.052, 0.800, 0.975), (0.032, 0.065, 0.044), k=0.02)                                            # masséter
    v.chain([((0.052, 0.770, 1.010), 0.022), ((0.055, 0.860, 0.990), 0.016), ((0.040, 0.930, 0.965), 0.012)], k=0.012)     # pommette
    v.chain([((0.038, 0.850, 0.965), 0.030), ((0.032, 0.940, 0.940), 0.024), ((0.018, 0.998, 0.926), 0.024)], k=0.012)     # lèvre
    v.chain([((0.046, 0.755, 1.070), 0.020), ((0.055, 0.815, 1.068), 0.022), ((0.060, 0.872, 1.052), 0.020), ((0.042, 0.925, 1.020), 0.012)], k=0.007)  # arcade en surplomb
    v.chain([((0.016, 0.900, 1.020), 0.016), ((0.014, 0.965, 0.985), 0.014)], k=0.012)                     # chanfrein
    v.ell((0.026, 0.996, 0.966), (0.018, 0.028, 0.018), k=0.008)                                           # naseau
    v.cut_ell((0.074, 0.875, 1.020), (0.024, 0.030, 0.0150), k=0.005, yaw=-12)                             # orbite
    v.cut_chain([((0.070, 0.905, 0.990), 0.012), ((0.050, 0.965, 0.962), 0.008)], k=0.012)                # creux du museau
    v.cut_chain([((0, 0.850, 1.108), 0.022), ((0, 0.760, 1.125), 0.026)], k=0.02)                          # gouttière du front
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    return v


def tete():
    v = crane()
    levre = lambda p: p.z - lev(p.y) - 0.0030

    def face(p, n):
        if levre(p) < 0 or n.z < -0.80:
            return NOIR
        k = _al((p.x * 1.6, p.y * 1.6, p.z * 1.6), 3)
        c = mix(OLIVE, OLIVE_CLAIR, 0.30 + 0.60 * max(0.0, k)) if k > -0.1 else mix(OLIVE, OLIVE_SOMBRE, 0.7)
        c = mix(c, OCRE, 0.10 * pas(0.96, 1.02, p.y))                                                      # bout du museau
        o = Vector((abs(p.x), p.y, p.z)) - Vector(OEIL)
        return mix(c, NOIR, 0.72 * pas(0.034, 0.014, o.length))
    m = filets(fini(v, 640, 0.0042, face, doux=0.45, nuance=0.15, regul=0.30, limites=[levre]))
    for s in (1, -1):
        q, n = v.poser((0.052 * s, 1.004, 0.970))
        m.add(trou(q, n, (0.0, -0.75, 0.75), 0.0072, OLIVE_CLAIR, 1.7))
    d = Geo()
    clair = mix(OCRE, OLIVE_CLAIR, 0.72)
    pointe = mix(clair, IVOIRE, 0.55)
    # épines de joue, de sourcil, du front, du nez
    for a, b, L, W, c, e in (((0.062, 0.752, 0.985), (0.100, 0.676, 0.970), 0.070, 0.026, clair, pointe), ((0.060, 0.772, 0.952), (0.094, 0.708, 0.916), 0.066, 0.026, clair, pointe),
                             ((0.054, 0.806, 0.930), (0.074, 0.758, 0.892), 0.054, 0.022, clair, pointe), ((0.056, 0.800, 1.082), (0.074, 0.755, 1.122), 0.034, 0.018, OLIVE_CLAIR, CORNE_P),
                             ((0.056, 0.862, 1.066), (0.068, 0.836, 1.096), 0.028, 0.015, OLIVE_CLAIR, CORNE_P), ((0.017, 1.000, 0.972), (0.020, 0.992, 0.996), 0.022, 0.013, OLIVE_CLAIR, CORNE_P),
                             ((0.016, 0.930, 1.014), (0.018, 0.912, 1.036), 0.026, 0.013, OLIVE_CLAIR, CORNE_P)):
        d.add(epine(a, b, L, W, c, e))
    # crocs : la grande canine déborde sur la lèvre du bas, même gueule fermée
    for y, L, r in ((0.998, 0.020, 0.0046), (0.974, 0.040, 0.0080), (0.946, 0.020, 0.0048), (0.922, 0.029, 0.0060), (0.896, 0.019, 0.0046), (0.872, 0.016, 0.0042)):
        x = 0.026 + 0.026 * pas(1.0, 0.90, y)
        d.add(griffe((x, y, lev(y) + 0.006), (x + 0.013, y - 0.008, lev(y) + 0.006 - L), r, col=OS_C, pointe=mix(OS_C, (1, 1, 1), 0.3), haut=(0, 1, 0), plat=0.8))
    m.add(d.both())
    m.add(epine((0, 0.730, 1.092), (0, 0.660, 1.140), 0.055, 0.030, OLIVE, CORNE_P))
    return m


def bouche():
    v = Volume()
    v.chain([((0.048, 0.785, 0.945), 0.028), ((0.040, 0.860, 0.925), 0.026), ((0.030, 0.935, 0.902), 0.021), ((0.012, 0.990, 0.892), 0.019)], k=0)
    v.chain([((0, 0.795, 0.925), 0.032), ((0, 0.890, 0.905), 0.028), ((0, 0.982, 0.888), 0.021)], k=0.02)
    v.tranche(lambda p: _levre(p[..., 1]) - 0.0004 - p[..., 2], k=0.002)
    bord = lambda p: p.z - lev(p.y) + 0.0030

    def col(p, n):
        if bord(p) > 0:
            return CHAIR if abs(p.x) < 0.022 and p.y < 0.97 else NOIR
        k = _al((p.x * 2, p.y * 2, p.z * 2), 5)
        return mix(mix(OLIVE, OLIVE_CLAIR, 0.5 + 0.5 * k), OCRE, 0.22 + 0.30 * pas(-0.012, -0.040, bord(p)))
    m = fini(v, 300, 0.0042, col, limites=[bord], doux=0.35, nuance=0.13, regul=0.25)
    d = Geo()
    for y, L, r in ((0.984, 0.022, 0.0056), (0.958, 0.014, 0.0044), (0.932, 0.018, 0.0050), (0.908, 0.017, 0.0048), (0.884, 0.014, 0.0044)):
        x = 0.014 + 0.024 * pas(1.0, 0.90, y)
        d.add(griffe((x, y, lev(y) - 0.006), (x, y - 0.004, lev(y) - 0.006 + L), r, col=OS_C, pointe=OS_C, haut=(0, 1, 0), plat=0.6))
    # barbillons du menton et de la ganache
    clair = mix(OCRE, OLIVE_CLAIR, 0.5)
    for a, b in (((0.010, 0.990, 0.880), (0.012, 0.986, 0.836)), ((0.018, 0.966, 0.882), (0.024, 0.950, 0.842)), ((0.026, 0.930, 0.888), (0.032, 0.905, 0.862)), ((0.042, 0.835, 0.905), (0.056, 0.790, 0.880))):
        d.add(epine(a, b, 0.030, 0.016, clair, mix(clair, IVOIRE, 0.5)))
    m.add(d.both())
    m.add(epine((0, 0.996, 0.876), (0, 0.992, 0.832), 0.022, 0.014, clair, IVOIRE))
    return m


def yeux():
    """Œil gauche : amande étroite, iris d'ambre, pupille en fente verticale. x sort de la tête, y vers le museau."""
    R = 0.0150
    g = Geo()
    cx, n = -0.85 * R, 14
    IRIS, IRIS2 = srgb("#f0ab2c"), srgb("#8a4710")

    def anneau(a, k, col, ey=1.0, ez=1.0, dx=0.0):
        t = math.radians(a)
        q = R * k * math.sin(t)
        return [g.vert((cx + dx + R * k * math.cos(t), ey * q * math.cos(2 * math.pi * j / n), ez * q * math.sin(2 * math.pi * j / n)), col) for j in range(n)]
    r = [anneau(100, 1.0, NOIR), anneau(64, 1.0, NOIR), anneau(54, 1.0, IRIS2), anneau(40, 1.01, IRIS), anneau(12, 1.03, IRIS)]
    for a, b in zip(r, r[1:]):
        for j in range(n):
            k = (j + 1) % n
            g.face((a[j], a[k], b[k]), DUR); g.face((a[j], b[k], b[j]), DUR)
    for a, c, x in ((anneau(12, 1.03, IRIS), IRIS, cx + R * 1.035), (anneau(40, 1.0, NOIR, 0.24, 1.0, dx=R * 0.26), NOIR, cx + R * 1.09)):
        o = g.vert((x, 0, 0), c)
        for j in range(n):
            g.face((o, a[j], a[(j + 1) % n]), DUR)
    c = Vector((cx + R * 1.0, R * 0.30, R * 0.34))
    g.face([g.vert(c + Vector(w) * R * 0.13, (0.9, 0.86, 0.75)) for w in ((0, 1, 0), (0.1, 0, 1), (0, -1, 0), (-0.1, 0, -1))], DUR)
    # paupières : amande, le haut descend droit sur l'iris vers le museau
    dehors = [(0.0300, -0.0030), (0.0160, 0.0085), (0.0020, 0.0125), (-0.0140, 0.0120), (-0.0250, 0.0050), (-0.0180, -0.0085), (-0.0020, -0.0135), (0.0150, -0.0120)]
    dedans = [(0.0200, -0.0030), (0.0110, 0.0030), (0.0010, 0.0062), (-0.0090, 0.0070), (-0.0165, 0.0030), (-0.0115, -0.0050), (-0.0010, -0.0082), (0.0110, -0.0075)]
    X = lambda y, z, k: k + 0.10 * R - 10.0 * (y * y + z * z)
    secs = [[(X(y, z, 0) - 0.8 * R, y * 0.9, z * 0.9) for y, z in dehors], [(X(y, z, 0.001), y, z) for y, z in dehors],
            [(X(y, z, 0.0045), y, z) for y, z in dedans], [(X(y, z, -0.006), y * 0.95, z * 0.95) for y, z in dedans]]
    return g.add(teinter(cage(secs, DUR), mix(OLIVE_SOMBRE, NOIR, 0.45)))


def oreilles():
    """Cornet pointu, couché vers l'arrière, creux de chair sombre."""
    return feuille((0.062, 0.760, 0.998), (0.122, 0.625, 1.052), (0.75, 0.45, 0.05), [(-0.12, 0.030, 0.004, 0.003), (0.10, 0.050, 0.012, 0.004), (0.35, 0.060, 0.016, 0.004), (0.70, 0.036, 0.010, 0.003), (1.0, 0.004, 0.001, 0.001)],
                   lambda t: mix(OLIVE, OLIVE_CLAIR, 0.3 + 0.4 * t), mix(MEMBRANE, CORNE_B, 0.4), OLIVE_CLAIR, MEMBRANE_SOMBRE)


SIEGE = (0.046, 0.750, 1.080)


def corne():
    """Longue corne annelée, couchée vers l'arrière puis relevée du bout."""
    pts = lisse([(0.042, 0.775, 1.058, 0.034), (0.052, 0.715, 1.092, 0.0315), (0.064, 0.645, 1.120, 0.0265), (0.076, 0.580, 1.152, 0.0185), (0.084, 0.520, 1.182, 0.0110), (0.084, 0.475, 1.214, 0.001)], 3)
    for i in (3, 6, 9):
        pts[i] = pts[i].copy(); pts[i][3] *= 1.13                                                          # anneaux
    return boudin(pts, lambda t, j, p: mix(mix(CORNE_B, OLIVE_SOMBRE, 0.45), CORNE_B, pas(0, 0.25, t)) if t < 0.25 else mix(CORNE_B, CORNE_P, pas(0.25, 1.0, t)), n=7, axe=(0, 0.4, 1), plat=0.9, nuance=0.14)


# ----------------------------------------------------------------------------- pattes
def _pied(cx, cy, tz, doigts):
    """Serre : quatre doigts épais, griffes ivoire en faucille."""
    v = Volume(sym=False)
    v.chain([((cx, cy, tz + 0.035), 0.052), ((cx, cy + 0.012, 0.060), 0.056)], k=0)
    v.ell((cx, cy + 0.045, 0.044), (0.058, 0.060, 0.040), k=0.03)
    bouts = []
    for ang, L, r in doigts:
        a = math.radians(ang)
        d = np.array((math.sin(a), math.cos(a), 0.0))
        o = np.array((cx, cy + 0.030, 0.0)) + d * 0.022
        v.chain([(tuple(o + (0, 0, 0.046)), r * 1.05), (tuple(o + d * L * 0.60 + (0, 0, 0.050)), r * 1.12), (tuple(o + d * L + (0, 0, 0.030)), r)], k=0.005)
        bouts.append((o + d * L, d, r))
    v.plane((0, 0, 0.0015), (0, 0, -1), k=0.002)
    m = filets(fini(v, 360, 0.0048, lambda p, n: NOIR if p.z < 0.004 else mix(cuir(p, n), OLIVE_CLAIR, 0.15), doux=0.25, regul=0.15, nuance=0.16))
    for o, d, r in bouts:
        b = o + d * r * 0.35 + (0, 0, 0.034)
        m.add(griffe(b, b + d * 0.074 + (0, 0, -0.0335), 0.0235, plat=0.66, courbe_=0.55, col=mix(IVOIRE, OCRE_SOMBRE, 0.45), pointe=IVOIRE))
    return m


def haut_avant():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x - 0.025, 0.325, 0.585), (0.078, 0.120, 0.135), k=0, pitch=-20)                               # deltoïde
    u.chain([((x - 0.005, 0.300, 0.560), 0.090), ((x + 0.004, 0.160, 0.440), 0.069)], k=0.04)
    return u


def bas_avant():
    x = EPAULE[0]
    b = Volume(sym=False)
    b.chain([((x + 0.004, 0.155, 0.435), 0.076), ((x + 0.006, 0.195, 0.350), 0.076), ((x + 0.003, 0.250, 0.230), 0.059), ((x, 0.280, 0.120), 0.053)], k=0, sx=0.95)
    b.ell((x + 0.004, 0.118, 0.435), (0.034, 0.036, 0.044), k=0.02)                                        # pointe du coude
    return b


def haut_arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x - 0.020, -0.240, 0.505), (0.080, 0.130, 0.165), k=0, pitch=16)                                # cuisse
    u.chain([((x - 0.004, -0.200, 0.500), 0.092), ((x + 0.004, -0.158, 0.355), 0.079)], k=0.04)
    return u


def bas_arriere():
    x = HANCHE[0]
    b = Volume(sym=False)
    b.chain([((x + 0.004, -0.162, 0.342), 0.078), ((x + 0.004, -0.285, 0.292), 0.066), ((x, -0.410, 0.240), 0.050), ((x, -0.462, 0.205), 0.045)], k=0, sx=0.88)
    b.chain([((x, -0.470, 0.205), 0.043), ((x, -0.462, 0.140), 0.040), ((x, -0.448, 0.095), 0.043)], k=0.015)
    b.chain([((x, -0.300, 0.370), 0.045), ((x, -0.420, 0.285), 0.026), ((x, -0.492, 0.225), 0.020)], k=0.025)   # corde du jarret
    return b


def _membre(u, b, zmin, axe, axe_bas, doigts, cheville, coude):
    haut = filets(fini(u, 110, 0.0080, cuir, doux=0.5, regul=0.4, nuance=0.16))
    bas = filets(fini(b, 170, 0.0065, cuir, doux=0.35, regul=0.35, nuance=0.15))
    x = cheville[0]
    haut.add(ecailles(u, axe, lambda p: p.z > zmin and p.x > x - 0.03, L=0.084, W=0.076, graine=6))
    bas.add(ecailles(b, axe_bas, lambda p: p.z > 0.17 and p.x > x + 0.004, L=0.072, W=0.062, graine=3, leve=0.007))
    for a, c in coude:
        bas.add(epine(a, c, 0.030, 0.018, OLIVE_CLAIR, IVOIRE))
    return haut, bas, _pied(cheville[0], cheville[1], cheville[2], doigts)


def avant():
    x = EPAULE[0]
    return _membre(haut_avant(), bas_avant(), 0.43, [(0.36, 0.72), (0.33, 0.60), (0.24, 0.49), (0.16, 0.40)], [(0.15, 0.42), (0.20, 0.33), (0.255, 0.21), (0.28, 0.15)], [(-42, 0.066, 0.0275), (-8, 0.088, 0.0300), (24, 0.084, 0.0290), (62, 0.056, 0.0250)], POIGNET,
                   [((x + 0.012, 0.090, 0.440), (x + 0.020, 0.038, 0.462)), ((x + 0.012, 0.112, 0.395), (x + 0.020, 0.062, 0.398)), ((x + 0.012, 0.142, 0.345), (x + 0.018, 0.098, 0.335))])


def arriere():
    x = HANCHE[0]
    return _membre(haut_arriere(), bas_arriere(), 0.35, [(-0.275, 0.68), (-0.175, 0.34)], [(-0.17, 0.35), (-0.30, 0.29), (-0.42, 0.235), (-0.46, 0.17)], [(-42, 0.064, 0.0270), (-8, 0.084, 0.0290), (24, 0.080, 0.0285), (60, 0.054, 0.0245)], CHEVILLE,
                   [((x + 0.004, -0.498, 0.225), (x + 0.006, -0.548, 0.246))])


# ----------------------------------------------------------------------------- queue
PTS_QUEUE = [((0, -0.330, 0.565), 0.104), ((0, -0.460, 0.510), 0.092), ((-0.010, -0.600, 0.400), 0.086), ((-0.035, -0.740, 0.300), 0.077), ((-0.085, -0.870, 0.222), 0.067),
             ((-0.175, -0.985, 0.166), 0.058), ((-0.300, -1.065, 0.130), 0.050), ((-0.445, -1.090, 0.106), 0.043), ((-0.590, -1.045, 0.086), 0.037),
             ((-0.705, -0.940, 0.068), 0.031), ((-0.765, -0.800, 0.052), 0.022), ((-0.770, -0.650, 0.040), 0.004)]
Q2, Q3 = (-0.020, -0.660, 0.355), (-0.175, -0.985, 0.166)
_axe = np.array([p for p, _ in PTS_QUEUE])
_ray = np.array([r for _, r in PTS_QUEUE])


def _sur_axe(p):
    """Point le plus proche de l'axe de la queue, rayon local et abscisse."""
    q, best = np.asarray(p, float), None
    for i in range(len(_axe) - 1):
        e = _axe[i + 1] - _axe[i]
        t = min(1.0, max(0.0, float((q - _axe[i]) @ e / (e @ e))))
        c = _axe[i] + t * e
        d = float(np.linalg.norm(q - c))
        if best is None or d < best[0]:
            best = (d, c, _ray[i] + t * (_ray[i + 1] - _ray[i]), i + t)
    return best[1:]


def _dessous(p):
    c, r, _ = _sur_axe(p)
    return (c[2] - p.z) / r - 0.42


def queue():
    """Fouet posé au sol, roulé vers la droite ; le jeu le déroule en marche."""
    segs = []
    for a, b, tris in ((0, 4, 190), (3, 6, 110), (5, 12, 190)):
        s = Volume(sym=False).chain(PTS_QUEUE[a:b], k=0)
        segs.append(filets(fini(s, tris, 0.0080, lambda p, n: mix(ocre(p), OCRE_SOMBRE, 0.35) if _dessous(p) > 0 else cuir(p, n), limites=[(_dessous, 0.15, 0.05)], doux=0.35, regul=0.3, nuance=0.17)))
    # lames d'échine, de plus en plus petites
    u = 1.0
    while u < 10.2:
        i = int(u); t = u - i
        c = _axe[i] + (_axe[i + 1] - _axe[i]) * t
        r = _ray[i] + (_ray[i + 1] - _ray[i]) * t
        d = _axe[i + 1] - _axe[i]; d /= np.linalg.norm(d)
        h = np.array((0, 0, 1.0)) - d * d[2]; h /= np.linalg.norm(h)
        L = 0.036 + 0.34 * r
        g = Geo()
        # la lame se couche dans l'axe de la queue
        p, bout = c + h * (r - 0.006), c + h * (r + L * 0.52) + d * L * 0.80
        col = mix(OLIVE, OLIVE_CLAIR, 0.3)
        lat = np.cross(d, h)
        ba = [p - d * L * 0.85, p + lat * L * 0.24, p + d * L * 0.50, p - lat * L * 0.24]
        ids = [g.vert(q, col) for q in ba]; ti = g.vert(bout, CORNE_B)
        for j in range(4):
            k = (j + 1) % 4
            e = 1.15 if j in (0, 3) else 0.65
            tri = (ids[j], ids[k], ti)
            va, vb, vc = (g.v[q] for q in tri)
            if (vb - va).cross(vc - va).dot((va + vb + vc) / 3 - Vector(p)) < 0:
                tri = (tri[0], tri[2], tri[1])
            cc = tuple(min(1.0, x * e) for x in mix(col, CORNE_B, 0.35))
            g.fc[len(g.f)] = [cc + (0.05,), cc + (0.05,), cc + (0.05,)]
            g.face(tri, POIL)
        segs[0 if u < 2.5 else 1 if u < 5 else 2].add(g)
        u += 0.46 + 0.012 * u
    return segs


# ----------------------------------------------------------------------------- ailes
W0 = (0.125, 0.215, 0.665)
W1 = (0.300, 0.030, 0.800)      # coude
W2 = (0.275, 0.415, 1.125)      # poignet
F1 = [W2, (0.420, 0.160, 1.130), (0.580, -0.186, 1.064), (0.720, -0.598, 0.883), (0.800, -0.967, 0.553)]
F2 = [W2, (0.340, 0.067, 0.964), (0.460, -0.263, 0.758), (0.560, -0.753, 0.429)]
F3 = [W2, (0.275, 0.106, 0.905), (0.320, -0.111, 0.728), (0.360, -0.330, 0.572)]
BORD = [W2, (0.285, 0.200, 0.945), W1, (0.225, -0.120, 0.715), (0.130, -0.300, 0.640)]


def _poly(P, u):
    P = np.asarray(P, float)
    l = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    s = u * l[-1]
    return np.array([np.interp(s, l, P[:, k]) for k in range(3)])


# Aile repliée, vue de profil : le poignet en haut de l'épaule, les doigts couchés vers la croupe, l'avant-bras en travers devant
CONTOUR = dict(avant=((0.06, 0.105), (-0.05, 0.060), (-0.085, -0.04), (-0.05, -0.165), (0.08, -0.265)), haut=((0.06, 0.105), (0.36, 0.080), (0.68, -0.015), (1.0, -0.190)),
               bas=((0.08, -0.265), (0.36, -0.315), (0.64, -0.310), (0.95, -0.245)), bout=((1.0, -0.190), (0.995, -0.215), (0.95, -0.245)))
REPLI = Voilure(Bouclier(1.08, bombe=0.20, rentre=(0.10, 0.02), **CONTOUR), {
    "F1": [(0, 0.03, 0.16), (0.30, 0.30, 0.08), (0.65, 0.68, 0.11), (1, 1.06, 0.45)],
    "F2": [(0, 0.03, 0.16), (0.30, 0.28, 0.32), (0.65, 0.62, 0.37), (1, 0.97, 0.62)],
    "F3": [(0, 0.03, 0.16), (0.30, 0.25, 0.54), (0.65, 0.53, 0.64), (1, 0.85, 0.84)],
    "bord": [(0, 0.03, 0.16), (0.22, 0.13, 0.46), (0.46, 0.27, 0.80), (0.75, 0.45, 0.93), (1, 0.64, 0.99)],
    "bras": [(0, 0.15, 0.40), (0.5, 0.21, 0.66), (1, 0.30, 0.84)],
    "avant-bras": [(0, 0.30, 0.86), (0.5, 0.16, 0.50), (0.9, 0.03, 0.15), (1, 0.00, 0.09)]})


def voile(A_, B_, feston, creux, nu=4, nv=6, teinte=0.0, noms=None, etage=0.0):
    """Membrane tendue entre deux doigts : bord libre festonné, ventre gonflé vers l'intérieur. Deux faces."""
    g = Geo()
    A_, B_ = lisse(A_, 3), lisse(B_, 3)
    nrm = np.cross(_poly(A_, 0.9) - np.asarray(A_[0]), _poly(B_, 0.9) - np.asarray(B_[0])); nrm /= np.linalg.norm(nrm)
    envers = nrm[0] < 0
    if envers:
        nrm = -nrm
    s = REPLI.sens(*noms, envers)
    R = []
    for i in range(nu + 1):
        row = []
        for j in range(nv + 1):
            v = j / nv
            u = 0.04 + 0.96 * (i / nu) * (1 - feston * math.sin(math.pi * v) ** 0.65)
            row.append(_poly(A_, u) * (1 - v) + _poly(B_, u) * v - nrm * creux * math.sin(math.pi * v) * u)
        R.append(row)
    bord = lambda i, j: i in (0, nu) or j in (0, nv)
    ids = None
    place = lambda i, j, cote: REPLI.toile(*noms, i / nu * (1 - feston * (math.sin(math.pi * j / nv) ** 0.65 if 0 < j < nv else 0)), j / nv, 0 if bord(i, j) else cote * s, feston, etage=etage)
    for cote in (1, -1):                                                                           # deux nappes cousues au bord
        ids = [[ids[i][j] if ids and bord(i, j) else g.vert(p + nrm * (0 if bord(i, j) else 0.002 * cote), MEMBRANE) for j, p in enumerate(r)] for i, r in enumerate(R)]
        g.pli.update({ids[i][j]: place(i, j, cote) for i in range(nu + 1) for j in range(nv + 1)})
        for i in range(nu):
            for j in range(nv):
                q = (ids[i][j], ids[i + 1][j], ids[i + 1][j + 1], ids[i][j + 1])
                for k, tri in enumerate(((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + j) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3]))):
                    va, vb, vc = (g.v[x] for x in tri)
                    if (vb - va).cross(vc - va).dot(Vector(nrm)) * cote < 0:
                        tri = (tri[0], tri[2], tri[1])
                    b = min(j + 0.5, nv - j - 0.5) / nv                                       # plus sombre contre les doigts
                    c = mix(MEMBRANE_SOMBRE, MEMBRANE, pas(0.0, 0.42, b) * (0.55 + 0.45 * (i + 0.5) / nu))
                    c = mix(c, MEMBRANE_SOMBRE, teinte)
                    e = 1 + 0.13 * math.sin(12.9 * i + 7.7 * j + 3.1 * k + 40 * teinte)
                    g.fc[len(g.f)] = tuple(min(1.0, x * e) for x in c)
                    g.face(tri, ROBE)
    return g


def aile():
    """Aile gauche, à demi déployée : bras, avant-bras, trois doigts, quatre voiles, griffe au poignet."""
    os_ = lambda t, j, p: mix(mix(OLIVE, OLIVE_SOMBRE, 0.25), OLIVE_CLAIR, 0.95 if j in (0, 1) else 0.2)
    g = Geo()

    def pose(o, n, nom, **k):
        i0 = len(g.v)
        g.add(o)
        REPLI.tube(g, i0, n, lambda t: REPLI.en(nom, t), **k)

    def doigt(P, r0, r1, n=5, m=2):
        L = lisse(P, m)
        k = len(L) - 1
        return boudin([tuple(p) + (r0 + (r1 - r0) * (i / k) ** 0.8,) for i, p in enumerate(L)], os_, n=n, axe=(0, 0, 1), mat=ROBE, nuance=0.12)
    pose(boudin([W0[:2] + (W0[2] - 0.03, 0.078), (0.180, 0.150, 0.735, 0.064), (0.250, 0.070, 0.785, 0.047), W1 + (0.036,), (0.318, -0.005, 0.812, 0.002)], os_, n=7, axe=(0, 0, 1), mat=ROBE, nuance=0.14), 7, "bras", etage=lambda t: 0.004 - 0.10 * max(0.0, 1 - t / 0.55) ** 1.5, gros=lambda t: 0.45 + 0.55 * min(1.0, t / 0.5))
    pose(boudin([(0.300, 0.015, 0.785, 0.030), (0.300, 0.080, 0.868, 0.048), (0.290, 0.230, 1.000, 0.037), (0.278, 0.380, 1.110, 0.026), W2[:1] + (0.440, 1.138, 0.030), W2[:1] + (0.480, 1.130, 0.003)], os_, n=7, axe=(1, 0, 0), mat=ROBE, nuance=0.14), 7, "avant-bras", etage=0.014, dehors=True)
    for P, r, nom in ((F1, (0.0230, 0.0035), "F1"), (F2, (0.0185, 0.0030), "F2"), (F3, (0.0160, 0.0030), "F3")):
        pose(doigt(P, *r), 5, nom, gros=1.35, plat=1.0)
    g.add(voile(F1, F2, 0.30, 0.050, noms=("F1", "F2")), voile(F2, F3, 0.24, 0.040, teinte=0.12, noms=("F2", "F3")), voile(F3, BORD, 0.10, 0.030, teinte=0.25, noms=("F3", "bord")))
    i0 = len(g.v)
    g.add(griffe((0.278, 0.470, 1.132), (0.300, 0.560, 1.072), 0.0190, col=CORNE_B, pointe=IVOIRE, courbe_=0.45))
    REPLI.rigide(g, i0, (0.278, 0.440, 1.128), (0.005, 0.11), 0.020, k=1.2, tangage=10)
    endroit(g, A)
    return g


def dos():
    g = Geo()
    for i in range(4):
        y = 0.125 - 0.062 * i
        z = float(_echine(y))
        g.add(epine((0, y, z - 0.012), (0, y - 0.050, z + 0.046 - 0.004 * i), 0.062, 0.030, mix(OLIVE, MOUSSE, 0.5), CORNE_B))
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=17, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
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
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")],
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.060, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.060, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        w = aile()
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", w, AILE, None), ("Aile_R", w.mirrored(), (-AILE[0], AILE[1], AILE[2]), None)])
    return a


def pieces():
    return animal().pieces
