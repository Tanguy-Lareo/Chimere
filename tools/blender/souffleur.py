"""Souffleur d'ailleurs : bête bleue à six pattes grêles, une vessie translucide sur le dos, d'après l'artwork 15 (en bas, deuxième). Repère : x gauche, y avant, z haut, sol z = 0.

- « Vessie1 » : la membrane. Le jeu lui donne une matière translucide (vessie.gdshader), la fait respirer et la gonfle à la menace (LivingSkin.Mou.cs).
  L'alpha des couleurs dit l'épaisseur : 1 pour les nervures et la ponte noire qu'elle abrite, moins pour la peau. L'ordre des triangles compte :
  ce qui est opaque d'abord, la membrane ensuite.
- Les barbillons sont des bras souples (« Bras1 »...), comme les pédoncules du veilleur : ils tâtent l'air, se dressent, fouettent.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from blinde import sym_
from coureur import colore, fend, fut, souligne

A = "souffleur"

NOIR = srgb("#0b0c0c")
BLEU_C, BLEU, BLEU_S = srgb("#667c84"), srgb("#3d505a"), srgb("#1f2b32")
CREME_C, CREME, CREME_S = srgb("#a09981"), srgb("#776f58"), srgb("#3c3729")
VERT_C, VERT = srgb("#8b947f"), srgb("#5c685b")
CHAIR, CHAIR_S = srgb("#4a2430"), srgb("#1c0d12")
DENT, DENT_P = srgb("#9c9276"), srgb("#d8d0b4")
OUTRE_C, OUTRE, OUTRE_S = srgb("#adb694"), srgb("#7b8a62"), srgb("#36472f")
VEINE, VEINE_S = srgb("#c2b27e"), srgb("#5e5a38")
PONTE = srgb("#12170f")

# y, dessus, dessous, demi-largeur, hauteur du plus large
PROFIL = [(-0.600, 0.400, 0.345, 0.040, 0.372), (-0.520, 0.486, 0.300, 0.112, 0.396), (-0.400, 0.556, 0.284, 0.160, 0.430), (-0.220, 0.622, 0.290, 0.188, 0.470), (-0.020, 0.686, 0.308, 0.204, 0.516),
          (0.160, 0.748, 0.346, 0.208, 0.570), (0.320, 0.800, 0.402, 0.192, 0.628), (0.440, 0.830, 0.470, 0.168, 0.682), (0.540, 0.842, 0.536, 0.152, 0.716)]
DEMI = [(0.0, 1.0), (0.42, 0.90), (0.84, 0.54), (1.0, 0.04), (0.88, -0.48), (0.52, -0.86), (0.0, -1.0)]

CORPS, COU, TETE, QUEUE = (0, 0, 0.520), (0, 0.350, 0.660), (0, 0.490, 0.730), (0, -0.500, 0.400)
DOS = (0, -0.130, 0.625)
EPAULE, COUDE, POIGNET = (0.150, 0.235, 0.575), (0.150, 0.130, 0.380), (0.150, 0.290, 0.165)
HANCHE, GENOU, CHEVILLE = (0.135, -0.360, 0.445), (0.135, -0.490, 0.305), (0.135, -0.415, 0.125)
MILIEU = (0.158, -0.030, 0.510)
MACHOIRE = (0, 0.510, 0.690)
OEIL = (0.1590, 0.618, 0.796)
LEVRE = (0.090, 0.742, 0.748)


# La tête est dessinée à plat, puis relevée d'un bloc : menton tendu, comme sur l'artwork.
def leve(p, k=math.radians(13)):
    y, z = p[1] - TETE[1], p[2] - TETE[2]
    return (p[0], TETE[1] + y * math.cos(k) - z * math.sin(k), TETE[2] + y * math.sin(k) + z * math.cos(k))


# ----------------------------------------------------------------------------- tronc
def _rang(y):
    return [float(np.interp(y, [p[0] for p in PROFIL], [p[k] for p in PROFIL])) for k in (1, 2, 3, 4)]


def peau(y, u):
    h, b, w, m = _rang(y)
    a, t = abs(u), range(7)
    x, v = float(np.interp(a, t, [d[0] for d in DEMI])), float(np.interp(a, t, [d[1] for d in DEMI]))
    return np.array((math.copysign(1.0, u) * x * w, y, m + (v * (h - m) if v > 0 else v * (m - b))))


def cuir(k, y, n, c):
    """Dos d'ardoise bleue, ventre crème sale ; la limite, à mi-flanc, est découpée de grandes langues."""
    onde = math.sin(y * 15.0 + 0.6) + 0.5 * math.sin(y * 31.0)      # y : milieu de l'anneau, le même pour ses deux triangles
    bleu = mix(mix(BLEU_S, BLEU, 0.75 + 0.35 * _alea(c, 8)), BLEU_C, 0.40 * pas(0.35, 0.95, n.z) * (0.7 + 0.6 * _alea(c, 5)))
    creme = mix(mix(CREME, CREME_C, 0.40 + 0.4 * _alea(c, 9)), CREME_S, 0.60 * pas(-0.15, -0.95, n.z))
    return bleu if k < 2 or k == 2 and (onde > -0.6 or y > 0.15) or k == 3 and onde > 0.6 and y < 0.25 else creme


def chair(ys, L, k0=None, k1=None):
    def sec(y, k=1.0, dy=0.0):
        c = np.array((0, y, _rang(y)[3]))
        d = [c + (peau(y, u) - c) * k + np.array((0, dy, 0)) for u in range(7)]
        return d + [p * np.array((-1, 1, 1)) for p in reversed(d[1:-1])]
    s = ([sec(ys[0], k0[1], k0[0])] if k0 else []) + [sec(y) for y in ys] + ([sec(ys[-1], k1[1], k1[0])] if k1 else [])
    Y = ([ys[0]] if k0 else []) + [(a + b) / 2 for a, b in zip(ys, ys[1:])] + [ys[-1]]
    return filets(fend(colore(cage(s), len(s[0]), lambda i, j, n, c: cuir(min(j, 11 - j) if 0 <= i < len(s) - 1 and abs(n.y) < 0.95 else 5, Y[max(0, min(i, len(Y) - 1))], n, c), 0.08), L, lambda p: L))


def corps():
    return chair([-0.600, -0.520, -0.400, -0.300, -0.200, -0.100, 0.000, 0.100, 0.200, 0.320, 0.410], 0.115)


def cou():
    return chair([0.270, 0.340, 0.430, 0.520, 0.560], 0.100, k0=(-0.030, 0.75))


# ----------------------------------------------------------------------------- la vessie
OUTRES = [(-0.120, 0.560, 0.290, 0.140, 0.33), (-0.130, 0.672, 0.250, 0.156, 0.30), (-0.170, 0.772, 0.284, 0.238, 0.22), (-0.212, 0.886, 0.342, 0.306, 0.14), (-0.240, 1.004, 0.336, 0.304, 0.08), (-0.250, 1.110, 0.256, 0.234, 0.02), (-0.246, 1.176, 0.130, 0.120, 0.0)]
COTES = 11


def outre(v, a, k=1.0, d=0.0):
    """Point de la membrane : v de 0 (racine) à 6 (sommet), a en tours. k : resserre vers l'axe ; d : dehors."""
    t = range(len(OUTRES))
    cy, cz, ry, rx, pente = (float(np.interp(v, t, [o[i] for o in OUTRES])) for i in range(5))
    b = 1 + 0.045 * math.sin(a * 31.4 + v * 2.3) * (1 if v > 1 else 0)            # bosselée
    q = 2 * math.pi * a
    y = math.cos(q) * (ry * b * k + d)
    haut = max(0.0, v - 4.0) / 2.0
    return np.array((math.sin(q) * (rx * b * k + d), cy + y, cz + y * pente + d * haut))


def nervure(g, chemin, r0, r1, pose):
    """Veine en relief : tube à trois pans, opaque, couché sur les facettes de la membrane."""
    n0 = len(chemin)
    k = np.linspace(0, n0 - 1, 2 * n0 - 1)
    P, N = zip(*[pose(float(np.interp(t, range(n0), [c[0] for c in chemin])), float(np.interp(t, range(n0), [c[1] for c in chemin]))) for t in k])
    rows = []
    for i, p in enumerate(P):
        t = _unit(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]); n = _unit(N[i] - t * (N[i] @ t)); b = np.cross(t, n)
        r = r0 + (r1 - r0) * i / (len(P) - 1)
        rows.append([g.vert(p + n * r * h + b * r * w, VEINE) for h, w in ((0.75, 0), (-0.35, 0.95), (-0.35, -0.95))])
    for i, (x, y) in enumerate(zip(rows, rows[1:])):
        c = mix(VEINE_S, VEINE, 0.15 + 0.85 * pas(0.72, 0.92, float(P[i][2])))
        for j in range(3):
            q = (j + 1) % 3
            for ids in ((x[j], x[q], y[q]), (x[j], y[q], y[j])):
                g.fc[len(g.f)] = tuple(c) + (1.0,); g.face(ids, DUR)
    return g


def vessie():
    g = Geo()
    # la ponte : des grains noirs, serrés au fond, qu'on devine à travers la peau
    for k in range(13):
        q, r = 2.399 * k, 0.034 * math.sqrt(k) * 1.15
        c = np.array((r * math.cos(q) * 0.95, -0.165 + r * math.sin(q) * 1.25, 0.735 + 0.075 * (k % 3) - 0.10 * (r / 0.14) ** 2 * 0.4 + 0.02 * _alea(Vector((k, 1, 2)), 5)))
        e = 0.030 + 0.012 * abs(_alea(Vector((k, 3, 1)), 7))
        s = [[c + np.array((math.cos(a) * e * w, math.sin(a) * e * w, h * e * 1.35)) for a in [2 * math.pi * j / 6 + h for j in range(6)]] for h, w in ((-0.95, 0.25), (-0.35, 0.95), (0.40, 0.90), (0.98, 0.20))]
        m = cage(s, DUR)
        for f in range(len(m.f)):
            m.fc[f] = tuple(mix(PONTE, srgb("#33402a"), 0.5 * abs(_alea(Vector((f, k, 0)), 3)))) + (1.0,)
        g.add(m)
    peau_ = Geo()
    rows = [[peau_.vert(outre(v, (j + 0.5 * (i % 2)) / COTES), OUTRE) for j in range(COTES)] for i, v in enumerate(range(7))]
    som = peau_.vert(outre(6, 0, 0) + np.array((0, 0, 0.022)), OUTRE)
    T = []
    for i in range(6):
        for j in range(COTES):
            n = (j + 1) % COTES
            a, b, c, d = rows[i][j], rows[i][n], rows[i + 1][n], rows[i + 1][j]
            T += [((a, b, c), i + 0.4), ((a, c, d), i + 0.6)] if i % 2 else [((a, b, d), i + 0.4), ((b, c, d), i + 0.6)]
    T += [((rows[6][j], rows[6][(j + 1) % COTES], som), 6.2) for j in range(COTES)]
    tri = [[np.array(tuple(peau_.v[i])) for i in ids] for ids, _ in T]

    def pose(v, a):
        """Point de la facette que perce le rayon parti de l'axe, et sa normale."""
        q = outre(v, a); o = outre(v, 0, 0); d = _unit(q - o); best = None
        for A_, B_, C_ in tri:
            n = np.cross(B_ - A_, C_ - A_); den = d @ n
            if abs(den) < 1e-9:
                continue
            t = ((A_ - o) @ n) / den; p = o + d * t
            if t > 0 and all(np.cross(y - x, p - x) @ n >= -1e-9 for x, y in ((A_, B_), (B_, C_), (C_, A_))) and (best is None or t > best[0]):
                best = (t, p, _unit(n) * math.copysign(1, den))
        return (best[1], best[2]) if best else (q, d)
    # les nervures : trois troncs par flanc, qui se ramifient comme un arbre d'hiver
    for a0, sens, h in ((0.135, -1, 4.6), (0.275, 1, 5.2), (0.405, 1, 4.4)):
        for m in (1, -1):
            tr = [(0.45 + (h - 0.45) * t, m * (a0 + sens * 0.030 * math.sin(t * 3.4 + a0 * 9))) for t in (0, 0.22, 0.44, 0.64, 0.82, 1.0)]
            nervure(g, tr, 0.0165, 0.0030, pose)
            for i, s, L in ((1, -1, 1.5), (2, 1, 1.5), (3, -1, 1.0)):
                v, a = tr[i]
                br = [(v + L * t, a + m * s * (0.062 * t ** 0.8)) for t in (0, 0.33, 0.68, 1.0)]
                nervure(g, br, 0.0095 - 0.0012 * i, 0.0022, pose)
                nervure(g, [br[1], (br[1][0] + 0.30 * L, br[1][1] + m * s * 0.040), (br[1][0] + 0.46 * L, br[1][1] + m * s * 0.058)], 0.0050, 0.0016, pose)

    def col(v, n):
        c = mix(OUTRE_S, OUTRE, pas(0.9, 3.4, v + 0.5 * _alea(n, 8)))
        c = mix(c, OUTRE_C, 0.80 * pas(3.2, 5.6, v + 0.9 * _alea(n, 6)))
        c = mix(c, mix(BLEU_S, BLEU, 0.5), pas(1.15, 0.45, v))
        return tuple(min(1.0, x) for x in c) + (min(0.96, 0.50 + 0.14 * _alea(n, 9) + 0.42 * pas(2.7, 1.0, v)),)
    base = len(g.v)
    for p in peau_.v:
        g.vert(p, OUTRE)
    for ids, v in T:
        g.fc[len(g.f)] = col(v, sum((peau_.v[i] for i in ids), Vector()) / 3); g.face(tuple(base + i for i in ids), DUR)
    return g


def socle():
    """Bourrelet de chair d'où sort la membrane ; le jeu le soude au dos qui la porte."""
    s = []
    for dz, k in ((-0.060, 0.70), (-0.012, 1.14), (0.020, 1.12), (0.044, 0.98), (0.050, 0.80)):
        r = []
        for j in range(12):
            q = 2 * math.pi * j / 12; y = -0.130 + math.cos(q) * 0.262 * k
            r.append((math.sin(q) * 0.146 * k, y, _rang(max(-0.42, y))[0] - 0.030 * math.sin(q) ** 2 + dz))
        s.append(r)
    return filets(fend(colore(cage(s), 12, lambda i, j, n, c: mix(mix(BLEU_S, BLEU, 0.45 + 0.5 * _alea(c, 7)), OUTRE_S, 0.45 if i >= 1 else 0.1), 0.08), 0.10))


# ----------------------------------------------------------------------------- tête
def tete():
    """Large tête plate de salamandre. Par section : dessus, bord du crâne, tempe, babine, dessous de la babine, palais."""
    T = [(0.450, 0.836, (0.066, 0.830), (0.136, 0.784), (0.160, 0.708), (0.140, 0.650), 0.640), (0.540, 0.852, (0.078, 0.850), (0.150, 0.812), (0.172, 0.728), (0.152, 0.672), 0.664),
         (0.585, 0.858, (0.086, 0.862), (0.156, 0.838), (0.170, 0.742), (0.152, 0.688), 0.680), (0.645, 0.858, (0.084, 0.862), (0.152, 0.838), (0.162, 0.758), (0.146, 0.706), 0.698),
         (0.690, 0.846, (0.072, 0.846), (0.130, 0.816), (0.150, 0.764), (0.136, 0.718), 0.710), (0.738, 0.836, (0.060, 0.834), (0.108, 0.806), (0.127, 0.766), (0.116, 0.727), 0.720),
         (0.780, 0.822, (0.045, 0.820), (0.080, 0.798), (0.094, 0.766), (0.086, 0.734), 0.728), (0.806, 0.796, (0.020, 0.794), (0.038, 0.783), (0.050, 0.764), (0.046, 0.743), 0.739), (0.816, 0.776, (0.008, 0.775), (0.018, 0.772), (0.030, 0.762), (0.028, 0.747), 0.744)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        if i < 0:
            return mix(CREME, CREME_C, 0.6) if ce.y > 0.7 else CREME
        if k == 5:
            return mix(CHAIR, NOIR, 0.4)
        if k == 4 or k == 3 and i >= 1 or k == 2 and i >= 5:
            return mix(mix(CREME, CREME_C, 0.65), CREME_S, 0.35 * pas(0.62, 0.50, ce.y))
        c = mix(mix(BLEU_S, BLEU, 0.65 + 0.5 * _alea(ce, 7)), BLEU_C, 0.55 * pas(0.66, 0.80, ce.y) + 0.25 * pas(0.5, 0.95, nn.z))
        return mix(c, NOIR, 0.70 * pas(0.085, 0.030, math.hypot(ce.y - OEIL[1], ce.z - OEIL[2])))
    m = filets(fend(colore(cage(secs), n, col, 0.08), 0.105))
    d = Geo()
    d.add(griffe((0.034, 0.792, 0.812), (0.040, 0.782, 0.816), 0.0055, col=NOIR, pointe=NOIR, courbe_=0.1, plat=0.8))
    for i in range(15):                                                          # un peigne d'aiguilles, caché par la babine
        y = 0.788 - 0.0160 * i
        x = 0.86 * float(np.interp(y, [0.540, 0.645, 0.738, 0.780, 0.806], [0.152, 0.146, 0.116, 0.086, 0.046]))
        z = float(np.interp(y, [0.540, 0.645, 0.738, 0.780, 0.806], [0.672, 0.706, 0.727, 0.734, 0.743]))
        L = 0.024 if i % 3 else 0.034
        d.add(griffe((x, y, z + 0.006), (x * 0.95, y - 0.004, z - L), 0.0042, col=DENT, pointe=DENT_P, haut=(0, 1, 0), plat=0.7))
    return m.add(d.both()).mapped(lambda v: Vector(leve(v)))


def bouche():
    T = [(0.480, 0.654, (0.136, 0.656), (0.108, 0.570), 0.540), (0.580, 0.676, (0.146, 0.684), (0.114, 0.596), 0.566), (0.645, 0.694, (0.138, 0.702), (0.106, 0.622), 0.596),
         (0.710, 0.710, (0.118, 0.718), (0.088, 0.654), 0.632), (0.760, 0.722, (0.088, 0.729), (0.064, 0.684), 0.668), (0.792, 0.732, (0.046, 0.738), (0.032, 0.710), 0.700)]
    secs = [sym_([(0, y, z)] + [(x, y, q) for x, q in pts] + [(0, y, b)]) for y, z, *pts, b in T]
    n = len(secs[0])

    def col(i, j, nn, ce):
        k = j if j < n // 2 else n - 1 - j
        return mix(CHAIR, CHAIR_S, 0.3) if k == 0 and i >= 0 else mix(mix(CREME, CREME_C, 0.30 + 0.5 * _alea(ce, 9)), CREME_S, 0.45 * pas(-0.2, -0.95, nn.z))
    m = filets(fend(colore(cage(secs), n, col, 0.07), 0.110))
    d = Geo()
    for i in range(14):
        y = 0.780 - 0.0160 * i
        x = 0.84 * float(np.interp(y, [0.580, 0.645, 0.710, 0.760, 0.792], [0.146, 0.138, 0.118, 0.088, 0.046]))
        z = float(np.interp(y, [0.580, 0.645, 0.710, 0.760, 0.792], [0.680, 0.698, 0.714, 0.726, 0.735]))
        d.add(griffe((x, y, z - 0.006), (x * 0.96, y - 0.004, z + (0.020 if i % 3 else 0.030)), 0.0042, col=DENT, pointe=DENT_P, haut=(0, 1, 0), plat=0.7))
    return m.add(d.both()).mapped(lambda v: Vector(leve(v)))


def yeux():
    """Gros œil noir et mouillé, cerné de nuit : rien n'y bouge."""
    dehors_ = [(1.18 * a, 1.18 * b) for a, b in [(0.0400, -0.0060), (0.0270, 0.0130), (0.0020, 0.0230), (-0.0230, 0.0190), (-0.0420, 0.0020), (-0.0270, -0.0160), (-0.0010, -0.0230), (0.0250, -0.0190)]]
    dedans = [(1.20 * a, 1.20 * b) for a, b in [(0.0270, -0.0040), (0.0185, 0.0095), (0.0010, 0.0160), (-0.0170, 0.0125), (-0.0275, 0.0010), (-0.0180, -0.0110), (-0.0010, -0.0160), (0.0165, -0.0130)]]
    return oeil_amande(0.0300, srgb("#2f2a22"), srgb("#0c0b0a"), dehors_, dedans, srgb("#5a5442"), reflet=0.20, pupille=0.72, galbe=7.0)


# ----------------------------------------------------------------------------- barbillons
TIGES = [[(0.026, 0.788, 0.738), (0.036, 0.826, 0.734), (0.046, 0.862, 0.712), (0.052, 0.886, 0.676), (0.056, 0.896, 0.632), (0.062, 0.910, 0.590), (0.070, 0.932, 0.552)],
         [(0.074, 0.756, 0.732), (0.096, 0.786, 0.720), (0.116, 0.804, 0.692), (0.128, 0.810, 0.654), (0.132, 0.812, 0.612), (0.138, 0.824, 0.572), (0.150, 0.848, 0.540)],
         [(0.112, 0.700, 0.720), (0.136, 0.708, 0.704), (0.152, 0.710, 0.680), (0.160, 0.708, 0.650), (0.163, 0.708, 0.620), (0.168, 0.716, 0.592), (0.178, 0.732, 0.570)]]


def tige(k):
    J = [np.array(p) for p in TIGES[k]]
    r = [0.0105, 0.0092, 0.0078, 0.0066, 0.0055, 0.0044, 0.0020]
    axe = [J[0] - (J[1] - J[0]) * 0.35] + J
    m = fut([tuple(p) for p in axe], [(math.cos(q), math.sin(q)) for q in (0.3, 1.56, 2.8, 4.1, 5.35)], [(a, a) for a in [0.0100] + r], (1, 0, 0.1), ROBE)
    return colore(m, 5, lambda i, j, n, c: mix(mix(CREME, CREME_C, 0.75), VEINE, 0.35 * pas(1, 6, i)), 0.08)


def lippe():
    """Fin repli de babine où s'enracinent les barbillons d'un côté."""
    P = [np.array(t[0]) for t in TIGES]
    axe = [P[0] + (P[0] - P[1]) * 0.35, P[0], P[1], P[2], P[2] + (P[2] - P[1]) * 0.45]
    m = fut([tuple(p + np.array((0, 0, 0.003))) for p in axe], [(1, 0), (0.3, 1), (-1, 0.6), (-1, -0.6), (0.3, -1)], [(0.005, 0.005), (0.012, 0.014), (0.013, 0.015), (0.012, 0.014), (0.004, 0.004)], (0.3, 0.3, 1), ROBE)
    return colore(m, 5, lambda i, j, n, c: mix(CREME, CREME_C, 0.45), 0.08)


# ----------------------------------------------------------------------------- pattes
PANS = [(0.95, 0.30), (0.24, 1.0), (-0.76, 0.78), (-1.0, -0.10), (-0.50, -0.88), (0.60, -0.80)]


def patte(H, K, C, gros, dx1, dx2, avant):
    H, K, C = (np.array(p, float) for p in (H, K, C))
    k_, c_ = np.array((H[0] + dx1, K[1], K[2])), np.array((H[0] + dx2, C[1], C[2]))
    h_ = H + np.array((-0.050, 0.010, 0.020))
    sur = lambda a, b, t: tuple(a + (b - a) * t)

    def teint(j, c, n, bas):
        """Bleu sur l'arête du dessus, crème dessous ; les taches coulent le long du membre."""
        t = 0.5 + _alea(c, 5)
        r = mix(BLEU, BLEU_C, 0.25 + 0.5 * t) if j == 1 or j == 0 and not bas else mix(mix(CREME, VERT_C, 0.45), CREME_C, 0.40 + 0.4 * t)
        r = mix(r, mix(VERT_C, CREME_C, 0.4), 0.75 * pas(0.30, 0.20, c.z)) if bas else r
        return mix(r, CREME_S, 0.45 * pas(-0.2, -0.9, n.z))
    haut = filets(fend(colore(fut([sur(h_, k_, 0.0), sur(h_, k_, 0.28), sur(h_, k_, 0.66), sur(h_, k_, 0.96), sur(h_, k_, 1.08)], PANS,
                                  [(0.066 * gros, 0.060 * gros), (0.078 * gros, 0.066 * gros), (0.066 * gros, 0.056 * gros), (0.054 * gros, 0.048 * gros), (0.030 * gros, 0.028 * gros)], (0, 1, 0.5)), 6, lambda i, j, n, c: teint(j, c, n, False), 0.08), 0.150))
    bas_ = filets(fend(colore(fut([sur(k_, c_, -0.11), sur(k_, c_, 0.08), sur(k_, c_, 0.45), sur(k_, c_, 0.82), sur(k_, c_, 1.05)], PANS,
                                  [(0.030 * gros, 0.028 * gros), (0.056 * gros, 0.049 * gros), (0.052 * gros, 0.046 * gros), (0.041 * gros, 0.038 * gros), (0.030 * gros, 0.029 * gros)], (0, 1, 0.6)), 6, lambda i, j, n, c: teint(j, c, n, True), 0.08), 0.150))
    return haut, bas_, main(c_, gros, avant)


def main(c, gros, avant):
    """Métacarpe grêle, quatre longs doigts écartés, une ventouse en losange au bout de chacun."""
    v = Volume(sym=False)
    x, y, z = c
    v.chain([((x, y - 0.002, z + 0.015), 0.030 * gros), ((x, y + 0.004, z * 0.62), 0.028 * gros), ((x, y + 0.008, 0.046), 0.026 * gros)], k=0.010)
    bouts = []
    for a, L in ((-58, 0.84), (-17, 1.0), (22, 1.0), (62, 0.86)):
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)); L *= gros * (1.0 if avant else 0.94)
        P = [np.array((x, y + 0.004, 0)) + d * s * L + np.array((0, 0, h)) for s, h in ((0.012, 0.050), (0.060, 0.046), (0.108, 0.022), (0.142, 0.0125))]
        v.chain([(tuple(p), r * gros) for p, r in zip(P, (0.018, 0.0140, 0.0118, 0.0110))], k=0.006)
        o = P[-1] + d * 0.010
        # disque : un galet pointu, étiré dans le sens du doigt
        for s, r in ((-0.012, 0.0165), (0.006, 0.0215), (0.022, 0.0140)):
            v.ell(tuple(o + d * s + (0, 0, 0.0)), (r * gros, r * gros, 0.0125), k=0.005)
        bouts.append(o)
    v.plane((0, 0, 0.002), (0, 0, -1), k=0.002)

    def robe(p, n):
        q = min(math.hypot(p.x - o[0], p.y - o[1]) for o in bouts)
        r = mix(mix(VERT, VERT_C, 0.55), BLEU, 0.45 * pas(0.06, 0.14, p.z))
        return mix(mix(r, CREME_C, 0.75 * pas(0.034, 0.018, q)), CREME_S, 0.45 * pas(0.0, -0.9, n.z))
    return filets(fini(v, 330, 0.0055, robe, doux=0.15, regul=0.2, nuance=0.10))


# ----------------------------------------------------------------------------- pièces
def en_place(a, typ, noeuds, vides, t, p):
    """Voir veilleur.en_place : pièce à plusieurs nœuds ramenée au point de pose, poussée vers le haut."""
    at, n = siege(t, p)
    q = Vector((0, 0, 1)).rotation_difference(n).to_matrix(); r = q.transposed()
    ici = lambda v: tuple(r @ (Vector(v) - at))
    a.piece(typ, (0, 0, 0), [(nom, g.mapped(lambda v: r @ (v - at)), ici(o), parent) for nom, g, o, parent in noeuds], [(nom, ici(v), parent) for nom, v, parent in vides])
    a.origine[typ], a.rotation[typ] = at, q
    s = at - Vector(TETE)
    print("[cornes] %s_%s : siege=(%.4f, %.4f, %.4f)" % (a.nom, typ, s.x, s.z, s.y))


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", leve(OEIL), yaw=12, roll=-10)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_milieu_L", MILIEU), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS, [("Socle", socle(), DOS, None), ("Vessie1", vessie(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    t = tete() if any(veut(k) for k in ("tete", "cornes")) else None
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", t, TETE, None)], [("Anchor_bouche", leve(MACHOIRE)), ("Anchor_yeux_L", leve(OEIL), None, regard), ("Anchor_oreilles_L", leve((0.110, 0.540, 0.830)))])
    if veut("cornes"):
        n, vides = [("Corne", lippe().mapped(lambda v: Vector(leve(v))), leve(LEVRE), None)], []
        for k, J in enumerate(TIGES):
            J = [leve(p) for p in J]
            n.append(("Bras%d" % (k + 1), tige(k).mapped(lambda v: Vector(leve(v))), J[0], None))
            vides += [("Os%d_%d" % (k + 1, i), p, "Os%d_%d" % (k + 1, i - 1) if i else None) for i, p in enumerate(J)]
        en_place(a, "cornes", n, vides, t, leve(LEVRE))
    if veut("bouche"):
        a.piece("bouche", leve(MACHOIRE), [("Jaw", bouche(), leve(MACHOIRE), None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, H, K, C, gros, d1, d2 in (("avant", EPAULE, COUDE, POIGNET, 1.20, 0.165, 0.180), ("arriere", HANCHE, GENOU, CHEVILLE, 1.24, 0.110, 0.120)):
        if veut(typ):
            h, b, p = patte(H, K, C, gros, d1, d2, typ == "avant")
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper"), ("Foot", p, C, "Lower")], [("FootTip", (H[0], C[1] + 0.060, 0.0), "Foot")])
    return a


def pieces():
    return animal().pieces
