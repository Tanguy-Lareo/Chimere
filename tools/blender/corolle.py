"""Corolle d'ailleurs : larve cuirassée à six pattes, d'après l'artwork 15 (en bas, quatrième). Repère : x gauche, y avant, z haut, sol z = 0.

Au repos, on ne voit pas de gueule : un bouton d'os fendu en sept, serré autour d'un trou noir. Il s'ouvre.
- « Volet1 » à « Volet7 » : les pétales, tenus par la pièce de bouche. « Ferme1 » et « Ouvert1 » donnent les deux poses (ProceduralWalker.Petales.cs) ;
  la chair rouge et les crochets sont dessous. « Jaw » est le gosier, qui avance quand les pétales s'écartent.
- Les anneaux sont des tuiles de carapace : chacun suit d'un bloc la chair où il est planté, donc il coulisse sous le précédent quand le corps plie ou rampe.
Le corps suit un axe courbe : « peau(s, u) » donne un point de la chair, s le long de l'échine (de l'avant vers la queue, en mètres), u de 0 (crête) à 6 (ventre).
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from coureur import colore, dalle, fend, fut, souligne

A = "corolle"

NOIR = srgb("#0c0908")
OS_C, OS, OS_S = srgb("#aba795"), srgb("#838070"), srgb("#4a463c")
VERT = srgb("#66685a")
ROUILLE_C, ROUILLE, ROUILLE_S = srgb("#9c7a63"), srgb("#75564a"), srgb("#38291f")
ROSE_C, ROSE, ROSE_S = srgb("#a78a7c"), srgb("#7a5a4c"), srgb("#3c2620")
NU_C, NU, NU_S = srgb("#76574b"), srgb("#4e362e"), srgb("#231713")
SANG_C, SANG, SANG_S = srgb("#a8382a"), srgb("#701d18"), srgb("#2c0c0b")
CROC, CROC_P = srgb("#8d7c60"), srgb("#d8ccae")
FILET = srgb("#cdbfa4")
GRIFFE_C, GRIFFE_S = srgb("#7a5236"), srgb("#2a1a12")

# s, y, z de l'axe ; hauteur au-dessus, au-dessous, demi-largeur
AXE = [(0.780, 0.780, 0.416, 0.180, 0.180, 0.186), (0.700, 0.700, 0.434, 0.198, 0.188, 0.206), (0.580, 0.580, 0.466, 0.218, 0.202, 0.234), (0.460, 0.460, 0.500, 0.244, 0.220, 0.260), (0.320, 0.320, 0.535, 0.268, 0.245, 0.279),
       (0.140, 0.140, 0.562, 0.284, 0.262, 0.290), (-0.060, -0.060, 0.574, 0.284, 0.264, 0.290), (-0.260, -0.260, 0.570, 0.270, 0.250, 0.278), (-0.440, -0.438, 0.548, 0.247, 0.224, 0.254),
       (-0.600, -0.590, 0.512, 0.218, 0.190, 0.222), (-0.740, -0.715, 0.460, 0.184, 0.158, 0.187), (-0.860, -0.810, 0.392, 0.147, 0.125, 0.149), (-0.970, -0.876, 0.308, 0.107, 0.090, 0.108),
       (-1.070, -0.914, 0.218, 0.062, 0.052, 0.062), (-1.150, -0.930, 0.140, 0.006, 0.006, 0.006)]
_AXE = np.array(list(reversed(lisse(AXE, 6))))
# un anneau par ligne : bord avant, bord arrière
COL = (0.716, 0.430)
ANNEAUX = [(0.490, 0.232), (0.302, 0.038), (0.110, -0.152), (-0.080, -0.334), (-0.262, -0.505)]
FIN = [(-0.425, -0.660), (-0.580, -0.795), (-0.715, -0.915), (-0.840, -1.020), (-0.950, -1.100)]


def chaine(s):
    """Point de l'axe, sens de l'échine vers le haut, et mesures."""
    q = [float(np.interp(s, _AXE[:, 0], _AXE[:, k])) for k in range(1, 6)]
    a, b = ([float(np.interp(s + e, _AXE[:, 0], _AXE[:, k])) for k in (1, 2)] for e in (-0.05, 0.05))
    t = _unit(np.array((0, b[0] - a[0], b[1] - a[1])))
    return np.array((0, q[0], q[1])), np.array((0, -t[2], t[1])), t, q[2:]


def peau(s, u, h=0.0, k=1.0):
    """Point de la chair, h mètres au-dessus d'elle."""
    o, n, _, (haut, bas, w) = chaine(s)
    a = math.radians(30.0 * u)
    c, d = math.cos(a), math.sin(a)
    e = (haut if c > 0 else bas)
    return o + n * (c * (e * k + h)) + np.array((d * (w * k + h), 0, 0))


S_COU, S_TETE, S_QUEUE, S_Q2, S_Q3 = 0.440, 0.620, -0.440, -0.700, -0.920
sur_axe = lambda s: tuple(chaine(s)[0])
CORPS, COU, TETE, QUEUE, Q2, Q3 = (0, 0, 0.560), sur_axe(S_COU), sur_axe(S_TETE), sur_axe(S_QUEUE), sur_axe(S_Q2), sur_axe(S_Q3)
DOS = (0, 0.020, 0.840)
EPAULE, COUDE, POIGNET = (0.225, 0.345, 0.420), (0.225, 0.250, 0.262), (0.225, 0.345, 0.082)
HANCHE, GENOU, CHEVILLE = (0.225, -0.285, 0.420), (0.225, -0.382, 0.262), (0.225, -0.300, 0.082)
MILIEU = (0.232, 0.030, 0.420)

# le bouton : centre du cercle des charnières, et son axe, penché vers le sol
BOUTON = np.array((0, 0.758, 0.420))
VERS = np.array((0, math.cos(math.radians(13)), -math.sin(math.radians(13))))
HAUT = np.array((0, math.sin(math.radians(13)), math.cos(math.radians(13))))
MACHOIRE = tuple(BOUTON)
N = 7


def rond(r, a, h):
    """Point du bouton : rayon, angle (degrés, 0 à gauche, 90 en haut), avancée."""
    a = math.radians(a)
    return BOUTON + np.array((math.cos(a) * r, 0, 0)) + HAUT * math.sin(a) * r + VERS * h


OEIL = tuple(rond(0.204, 34, -0.036))


# ----------------------------------------------------------------------------- la chair
def nu(n, c, u, t):
    """Chair de larve, entre les anneaux : brune, plus pâle au flanc, noire au creux des plis."""
    r = mix(NU, NU_C, 0.35 + 0.55 * _alea(c, 9) + 0.25 * math.sin(math.radians(30 * u)))
    r = mix(r, NU_S, 0.70 * pas(0.35, 0.95, t))
    return mix(r, NU_S, 0.45 * pas(4.2, 6.0, u))


def chair(ss, L, k0=None, k1=None):
    """Tronçon fermé ; un pli entre deux anneaux. k0, k1 : (décalage, serrage) d'une section d'about, rentrée dans la pièce voisine."""
    plis = [b + 0.045 for _, b in [COL] + ANNEAUX + FIN]

    def sec(s, k=1.0):
        creux = max(0.0, 1 - min(abs(s - p) for p in plis) / 0.050)
        d = [peau(s, u, 0, k * (1 - 0.055 * creux)) for u in range(7)]
        return d + [p * np.array((-1, 1, 1)) for p in reversed(d[1:-1])]
    ss = sorted(set(ss) | {p for p in plis if min(ss) + 0.03 < p < max(ss) - 0.03})
    q = ([(ss[0] + k0[0], k0[1])] if k0 else []) + [(s, 1.0) for s in ss] + ([(ss[-1] + k1[0], k1[1])] if k1 else [])
    m = cage([sec(*x) for x in q])

    def col(i, j, n, c):
        s = float(np.interp(c.y, _AXE[:, 1], _AXE[:, 0])); s = s if i < 0 else 0.5 * (q[i][0] + q[min(i + 1, len(q) - 1)][0])
        u = j + 0.5 if j < 6 else 11.5 - j
        return nu(n, c, u if i >= 0 else 3, max(0.0, 1 - min(abs(s - p) for p in plis) / 0.060))
    return filets(fend(colore(m, 12, col, 0.10), L))


# ----------------------------------------------------------------------------- les anneaux
def facette(g, ids, col, vers, mat):
    p, q, r = (np.asarray(g.v[i]) for i in ids)
    if np.cross(q - p, r - p) @ vers < 0:
        ids = (ids[0], ids[2], ids[1])
    c = tuple(max(0.0, min(1.0, x)) for x in col[:3])
    g.fc[len(g.f)] = [c + (0.5,)] * 3 if mat == POIL else c
    g.face(ids, mat)


GLISSE = [(0.0, -0.016), (0.32, -0.002), (0.62, 0.040), (1.0, 0.049)]           # l'avant plonge sous l'anneau précédent
MANCHON = [(0.0, 0.030), (0.18, 0.040), (0.60, 0.042), (1.0, 0.054)]            # le premier : ouvert devant, il coiffe le bouton


def lame(g, a, b, cols, ton, gros=1.0, mat=POIL, T=GLISSE):
    """Plaque cintrée d'un anneau, moitié gauche. a, b : bords avant et arrière sur l'échine ; cols : [(u, pointe, relève, fond)] : de combien le bord
    arrière dépasse et se redresse à cet endroit, et de combien toute la plaque s'y enfonce. Une seule maille : le jeu la porte d'un bloc."""
    L = a - b

    def pt(t, k, dh=0.0, ds=0.0):
        u, dep, rel, creux = cols[k]
        f = max(0.0, (t - 0.55) / 0.45)
        h = float(np.interp(t, [q[0] for q in T], [q[1] for q in T])) * gros + rel * f ** 1.6 + dh - creux
        return peau(a - L * t - dep * f + ds, u, h)
    nc = len(cols)
    dess = [[g.vert(pt(t, k), FILET) for k in range(nc)] for t, _ in T]
    levre = [g.vert(pt(1.0, k, -0.006 * gros, -0.006), FILET) for k in range(nc)]                           # chanfrein clair du bord
    dessous = [g.vert(pt(1.0, k, -0.024 * gros, 0.004), FILET) for k in range(nc)]
    fond = [g.vert(pt(0.45, k, -0.045 * gros), FILET) for k in range(nc)]
    ce = lambda ids: Vector(sum((np.asarray(g.v[i]) for i in ids), np.zeros(3)) / len(ids))
    hors = lambda ids: np.asarray(ce(ids)) - chaine((a + b) / 2)[0]
    for i in range(len(T) - 1):
        for k in range(nc - 1):
            u = (cols[k][0] + cols[k + 1][0]) / 2
            q = (dess[i][k], dess[i][k + 1], dess[i + 1][k + 1], dess[i + 1][k])
            for w, tri in enumerate(((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + k) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3]))):
                facette(g, tri, ton(T[i][0] + 0.12 * (i + w), u, ce(tri)), hors(tri), mat)
    arr = -chaine(b)[2]
    for k in range(nc - 1):
        for x, y, c, v in ((dess[-1], levre, FILET, None), (levre, dessous, mix(ROUILLE, OS_S, 0.35), arr), (dessous, fond, mix(NU_S, NOIR, 0.4), None)):
            q = (x[k], x[k + 1], y[k + 1], y[k]); h = hors(q)
            v = v if v is not None else (h + arr * np.linalg.norm(h) if x is dess[-1] else -h)
            c = tuple(z * (0.80 + 0.25 * _alea(ce(q), 9)) for z in c)
            facette(g, (q[0], q[1], q[2]), c, v, mat); facette(g, (q[0], q[2], q[3]), c, v, mat)
        if T is MANCHON:
            f0 = [g.vert(pt(0.03, i, -0.020 * gros), FILET) for i in (k, k + 1)]
            for x, c, v in (((dess[0][k], dess[0][k + 1], f0[1], f0[0]), FILET, -arr), ((f0[0], f0[1], fond[k + 1], fond[k]), mix(NU_S, NOIR, 0.4), None)):
                v = v if v is not None else -hors(x)
                facette(g, (x[0], x[1], x[2]), c, v, mat); facette(g, (x[0], x[2], x[3]), c, v, mat)
    for k in (0, nc - 1):                                                       # tranches des deux bouts
        if cols[k][0] > 0:
            v = peau(b, cols[k][0] + (0.5 if k else -0.5)) - peau(b, cols[k][0])
            for tri in ((dess[1][k], dess[2][k], fond[k]), (dess[2][k], dess[3][k], fond[k]), (dess[3][k], dessous[k], fond[k])):
                facette(g, tri, mix(ROUILLE_S, OS_S, 0.3), v, mat)
    return g


def anneau(g, a, b, k=1.0, bas=3.75, T=GLISSE):
    """Un anneau, moitié gauche : grande plaque de dos pointée sur la crête et au flanc, plaque de flanc rouillée dessous. k : taille des reliefs."""
    def dos_(t, u, c):
        r = mix(mix(OS, VERT, 0.25 + 0.5 * _alea(c, 6)), OS_C, 0.72 + 0.35 * _alea(c, 12) - 0.10 * u)
        r = mix(r, ROUILLE_C, 0.65 if u < 0.3 and t > 0.6 else 0.22 if u > 1.2 and t > 0.55 else 0.0)
        if T is MANCHON:
            return r
        return mix(mix(r, OS_S, 0.90 * pas(0.66, 0.58, t)), NU_S, 0.55 * pas(0.50, 0.25, t))                  # l'avant plonge sous l'anneau précédent, dans l'ombre

    def flanc_(t, u, c):
        r = mix(mix(ROUILLE, OS, 0.35), ROUILLE_C, 0.35 + 0.5 * _alea(c, 10))
        r = mix(r, ROUILLE_S, 0.55 * pas(3.0, 4.0, u))
        return r if T is MANCHON else mix(r, NU_S, 0.75 * pas(0.66, 0.50, t))
    lame(g, a - 0.004, b + 0.004, [(2.28, 0.020 * k, 0.004 * k, 0.012), (2.75, 0.030 * k, 0.018 * k, 0.0), *([(4.1, 0.004 * k, 0, 0)] if bas > 4.5 else []), (bas, -0.055 * k, -0.010 * k, 0.006)], flanc_, 0.90 * k, T=T)
    lame(g, a, b, [(0.0, 0.022 * k, 0.012 * k, 0), (0.20, 0.002, 0.0, 0.004), (1.15, -0.006 * k, 0.004 * k, 0), (2.42, 0.040 * k, 0.026 * k, 0)], dos_, k, T=T)
    return g


def carapace():
    g = Geo()
    for a, b in ANNEAUX:
        anneau(g, a, b)
    return g.both()


def corps():
    return chair([-0.520, -0.440, -0.260, -0.060, 0.140, 0.320, 0.460, 0.520], 0.110)


def cou():
    return chair([0.400, 0.520, 0.620, 0.690], 0.100, k0=(-0.040, 0.78)).add(anneau(Geo(), *COL, 0.95, bas=5.7, T=MANCHON).both())


def queue():
    segs = []
    for (s0, s1), ab, about in (((S_QUEUE + 0.030, S_Q2), FIN[:2], None), ((S_Q2, S_Q3), FIN[2:3], 0.045), ((S_Q3, -1.148), FIN[3:], 0.040)):
        m = chair([s1, (s0 + s1) / 2, s0], 0.110, k1=(about, 0.84) if about else (0.040, 0.80))
        g = Geo()
        for a, b in ab:
            anneau(g, a, b, float(np.interp(a, [-0.95, -0.42], [0.42, 0.92])), bas=4.2)
        segs.append(m.add(g.both()))
    return segs


# ----------------------------------------------------------------------------- tête : un moignon creux
def tete():
    T = [(-0.165, 0.160), (-0.095, 0.190), (-0.030, 0.203), (-0.006, 0.196), (-0.004, 0.176), (-0.045, 0.160), (-0.085, 0.110), (-0.105, 0.040)]
    secs = [[rond(r, 90 + 360 * j / 14, h) for j in range(14)] for h, r in T]

    def col(i, j, n, c):
        if i == -1 or i >= 4 or i == -2:
            return mix(SANG_S, NOIR, 0.35 + 0.15 * max(0, i - 3))
        return mix(mix(NU, NU_S, 0.45 + 0.4 * _alea(c, 9)), SANG_S, 0.7 if i == 3 else 0.0)
    return filets(fend(colore(cage(secs), 14, col, 0.09), 0.100))


def yeux():
    """Trois grains noirs enfoncés dans la chair : elle ne regarde pas, elle distingue l'ombre."""
    g = Geo()
    for y, z, r in ((0.014, 0.004, 0.0125), (-0.012, 0.012, 0.0095), (-0.006, -0.014, 0.0080)):
        for a0, a1, c0, c1 in ((90, 52, srgb("#2a1a14"), NOIR), (52, 16, NOIR, NOIR), (16, 0, srgb("#4a2a1c"), srgb("#7a4a30"))):
            for j in range(7):
                q = [((r * math.cos(math.radians(a)) * 0.75 - 0.007, y + r * math.sin(math.radians(a)) * math.cos(2 * math.pi * i / 7), z + r * math.sin(math.radians(a)) * math.sin(2 * math.pi * i / 7))) for a, i in ((a0, j), (a0, j + 1), (a1, j + 1), (a1, j))]
                ids = [g.vert(p, c0) for p in q]
                facette(g, ids[:3], c1, np.array((1.0, 0, 0)), DUR)
                if a1 > 0:
                    facette(g, (ids[0], ids[2], ids[3]), c1, np.array((1.0, 0, 0)), DUR)
    return g


# ----------------------------------------------------------------------------- la gueule
def crochet(g, base, bout, r, c0=CROC, c1=CROC_P, cote=None):
    """Dent à trois pans, sans fond."""
    B, T = np.asarray(base, float), np.asarray(bout, float)
    ax = _unit(T - B); u = _unit(np.cross(ax, cote if cote is not None else (0.31, 0.52, 0.79))); v = np.cross(ax, u)
    b = [g.vert(B + (u * math.cos(a) + v * math.sin(a)) * r, c0) for a in (0.3, 2.4, 4.5)]
    t = g.vert(T, c1)
    for i in range(3):
        ids = (b[i], b[(i + 1) % 3], t)
        facette(g, ids, mix(c0, c1, (0.15, 0.55, 0.85)[i]), np.mean([np.asarray(g.v[x]) for x in ids], axis=0) - (B * 0.67 + T * 0.33), DUR)
    return g


# le long d'un pétale : (rayon, avancée) de l'arête, puis largeur (part du septième de tour)
MERIDIEN = [(0.214, -0.032, 0.86), (0.216, 0.030, 0.965), (0.186, 0.098, 0.955), (0.106, 0.150, 0.92), (0.016, 0.170, 0.50)]


def petale(k):
    """Pétale k, vers l'angle a : os rose dehors, chair à crochets dedans. Rend la maille, sa charnière, sa pointe fermée, sa pointe ouverte."""
    a = -90 + 360 * k / N
    demi = 180 / N
    pt = lambda r, h, e, dr=0.0: rond(r + dr, a + math.degrees(math.atan2(e, r)), h)
    secs = []
    for i, (r, h, l) in enumerate(MERIDIEN):
        e = r * math.tan(math.radians(demi)) * l - 0.0012
        n = _unit(np.array((1.0, 0.0) if i < 1 else (0.95, 0.25) if i == 1 else (0.75, 0.65) if i == 2 else (0.35, 0.95) if i == 3 else (0.1, 1.0)))     # dehors, dans le plan (rayon, avancée)
        ep = (0.018, 0.024, 0.026, 0.020, 0.009)[i]
        q = lambda e_, d: pt(r + n[0] * d, h + n[1] * d, e_)
        z = (0.008, 0.012, 0.012, 0.008, 0.004)[i]
        secs.append([q(-e, -0.006), q(-0.05 * e, z), q(e, -0.006), q(0.90 * e, -0.008 - ep), q(0.40 * e, -0.002 - ep), q(0, -0.011 - ep), q(-0.40 * e, -0.002 - ep), q(-0.90 * e, -0.008 - ep)])

    def col(i, j, n, c):
        if j in (3, 4, 5, 6) or i == -2:                                        # dedans : chair vive, veine claire au milieu, bords violacés
            t = i / 3 if i >= 0 else 0
            r = mix(SANG, SANG_C, (0.65 if j in (4, 5) else 0.05) + 0.5 * _alea(c, 13) + 0.3 * t)
            r = mix(r, srgb("#33121c"), 0.55 if j in (3, 6) else 0.0)
            return mix(r, SANG_S, 0.35 * pas(0.35, 0.0, t))
        if j in (2, 7) or i < 0:
            return mix(ROSE_S, SANG_S, 0.5)
        r = mix(ROSE, ROSE_C, (0.95, 0.50)[j] + 0.4 * _alea(c, 11) - 0.35)
        r = mix(r, OS, 0.30 * pas(0.1, 0.8, n.z))
        return mix(mix(r, ROSE_S, 0.40 * pas(0.0, -0.9, n.z)), ROUILLE, 0.6 if i == 0 else 0.0)
    m = colore(cage(secs, DUR), 8, col, 0.09)
    nb = 2 * 8 * (len(secs) - 1); g = souligne(m, large=0.0036, eclat=0.50, seuil=34)
    # le dehors est de la chair, il prend la peinture de la bête ; le dedans et les crochets restent « Dur »
    for i, (ids, _) in enumerate(g.f):
        p = [np.asarray(tuple(g.v[x])) for x in ids]; no = np.cross(p[1] - p[0], p[2] - p[0])
        if i < nb and i // 2 % 8 in (0, 1) or i >= nb + 16 and no @ (np.mean(p, axis=0) - np.asarray(rond(0.02, a, -0.02))) > 0:
            g.f[i] = (ids, ROBE)
    # épine de rouille au dos du pétale : elle dépasse du bouton comme une couronne basse
    L = (0.060, 0.044, 0.054, 0.040, 0.056, 0.042, 0.050)[k]
    b = [pt(0.212, 0.072, 0), pt(0.206, 0.004, 0.044), pt(0.196, -0.030, 0), pt(0.206, 0.004, -0.044)]; t = pt(0.220 + 0.55 * L, -0.012 - 0.35 * L, 0)
    ib = [g.vert(p, ROUILLE) for p in b]; it = g.vert(t, ROUILLE_C); ce = np.mean(b + [t], axis=0)
    for i in range(4):
        ids = (ib[i], ib[(i + 1) % 4], it)
        facette(g, ids, mix(ROUILLE, ROUILLE_C, (0.8, 0.0, 0.0, 0.55)[i]), np.mean([np.asarray(g.v[x]) for x in ids], axis=0) - ce, DUR)
    # crochets : deux rangs le long des bords, tournés vers le gosier ; le dernier au bout
    M = np.array([q[:2] for q in MERIDIEN])
    for i, (t, L) in enumerate(((0.75, 0.040), (1.15, 0.056), (1.60, 0.062), (2.10, 0.052), (2.65, 0.040), (3.20, 0.026))):
        r, h = (float(np.interp(t, range(5), M[:, z])) for z in (0, 1))
        for s in (-1, 1):
            e = r * math.tan(math.radians(demi)) * (0.70 + 0.10 * (i % 2)) * s
            u = _unit(np.array((-1.0, -0.55 - 0.1 * i)))                         # vers l'axe et vers le fond
            crochet(g, pt(r - 0.026, h - 0.012 * t / 3, e), pt(r - 0.026 + u[0] * L, h - 0.012 * t / 3 + u[1] * L, e * 0.86), 0.0056 + 0.06 * L)
    return g, rond(0.204, a, -0.004), rond(0.016, a, 0.164), rond(0.204 + 0.215, a, 0.095)


def gosier():
    """Ce que cachent les pétales : un anneau de lèvre, deux couronnes de crocs, un trou."""
    T = [(-0.090, 0.110), (-0.034, 0.150), (-0.010, 0.176), (0.002, 0.160), (-0.008, 0.128), (-0.040, 0.095), (-0.050, 0.080), (-0.078, 0.052), (-0.090, 0.020)]
    secs = [[rond(r * (1 + (0.05 if j % 2 else -0.03) * (1 if 1 < i < 6 else 0)), 360 * j / 14 + 13, h) for j in range(14)] for i, (h, r) in enumerate(T)]

    def col(i, j, n, c):
        r = mix(SANG, SANG_C, (0.0, 0.2, 0.65, 0.9, 0.55, 0.35, 0.1, 0.0)[max(i, 0)] + 0.4 * _alea(c, 14)) if i >= 0 else NOIR
        if i in (-1, 0):
            return mix(ROSE_S, NOIR, 0.35)
        return mix(r, NOIR, 0.0 if i < 5 else (0.40, 0.75, 0.95)[min(i - 5, 2)])
    g = colore(cage(secs, DUR), 14, col, 0.10)
    for n_, r0, h0, r1, h1, ep in ((13, 0.142, -0.006, 0.078, 0.052, 0.0095), (9, 0.086, -0.048, 0.034, -0.012, 0.0065)):
        for j in range(n_):
            a = 360 * j / n_ + (7 if n_ == 13 else 0); f = 1 + 0.22 * _alea(Vector((j, n_, 1)), 7)
            crochet(g, rond(r0, a, h0), rond(r0 + (r1 - r0) * f, a + 5, h0 + (h1 - h0) * f), ep)
    return g


# ----------------------------------------------------------------------------- pattes : deux tronçons d'os et une pointe
PANS = [(0.95, 0.32), (0.26, 1.0), (-0.72, 0.80), (-1.0, -0.12), (-0.52, -0.88), (0.60, -0.82)]


def patte(H, K, C, gros):
    H, K, C = (np.array(p, float) for p in (H, K, C))
    k_ = np.array((H[0] + 0.118, K[1], K[2])); c_ = np.array((H[0] + 0.112, C[1], C[2]))
    h_ = H + np.array((-0.060, 0.016, 0.034))
    sur = lambda a, b, t: tuple(a + (b - a) * t)

    def ch(i, j, n, c):
        r = mix(mix(OS_C, OS, 0.35), ROUILLE_C, 0.32) if j in (0, 5) else mix(OS, ROUILLE_C, 0.35) if j == 1 else mix(OS_S, ROUILLE, 0.35)
        r = mix(r, NU, 0.6 * pas(0.365, 0.415, c.z + 0.03 * _alea(c, 6)))
        return mix(r, ROUILLE_S, 0.50 * pas(-0.2, -0.9, n.z))
    haut = filets(fend(colore(fut([sur(h_, k_, 0.0), sur(h_, k_, 0.30), sur(h_, k_, 0.68), sur(h_, k_, 0.96), sur(h_, k_, 1.09)], PANS,
                                  [(0.080 * gros, 0.076 * gros), (0.108 * gros, 0.094 * gros), (0.102 * gros, 0.088 * gros), (0.084 * gros, 0.076 * gros), (0.046 * gros, 0.044 * gros)], (0, 1, 0.5)), 6, ch, 0.09), 0.170))

    def cb(i, j, n, c):
        r = mix(mix(OS_C, OS, 0.35), ROUILLE_C, 0.25) if j in (0, 1) else mix(OS, VERT, 0.35) if j == 5 else mix(OS_S, ROUILLE, 0.40)
        return mix(mix(r, ROUILLE, 0.55 * pas(0.20, 0.13, c.z + 0.02 * _alea(c, 8))), ROUILLE_S, 0.40 * pas(-0.2, -0.9, n.z))
    bas_ = filets(fend(colore(fut([sur(k_, c_, -0.13), sur(k_, c_, 0.10), sur(k_, c_, 0.50), sur(k_, c_, 0.86), sur(k_, c_, 1.02)], PANS,
                                  [(0.044 * gros, 0.042 * gros), (0.078 * gros, 0.072 * gros), (0.072 * gros, 0.066 * gros), (0.057 * gros, 0.054 * gros), (0.049 * gros, 0.047 * gros)], (0, 1, 0.6)), 6, cb, 0.09), 0.170))
    return haut, bas_, pointe(c_, gros)


def pointe(c, gros):
    """Pied sans doigts : un sabot conique, planté comme un pieu."""
    x, y, z = c
    ax = [(x, y - 0.004, 0.118), (x, y, 0.096), (x, y + 0.006, 0.062), (x, y + 0.010, 0.044)]
    m = filets(fend(colore(fut(ax, PANS, [(0.034 * gros, 0.032 * gros), (0.049 * gros, 0.047 * gros), (0.040 * gros, 0.039 * gros), (0.024 * gros, 0.024 * gros)], (0, 1, 0)), 6,
                           lambda i, j, n, ce: mix(ROUILLE, ROUILLE_C, 0.4 + 0.5 * _alea(ce, 9)) if n.z > -0.3 else ROUILLE_S, 0.10), 0.075))
    g = Geo()
    S = [((x, y + 0.004, 0.100), 0.028), ((x, y + 0.006, 0.084), 0.040), ((x + 0.002, y + 0.014, 0.036), 0.031), ((x + 0.004, y + 0.026, 0.001), 0.003)]
    g.add(colore(fut([p for p, _ in S], PANS, [(r * gros, r * gros * 0.94) for _, r in S], (0, 1, 0), DUR), 6, lambda i, j, n, ce: mix(GRIFFE_C, GRIFFE_S, (0.05, 0.25, 0.65, 0.9, 0.7, 0.3)[j] * 0.8 + 0.25 * pas(0.05, 0.0, ce.z)), 0.10))
    return m.add(souligne(g, seuil=30, eclat=0.35))


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, roll=-38, yaw=8)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_milieu_L", MILIEU), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        a.piece("dos", DOS, [("Anneaux", carapace(), DOS, None)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", tuple(rond(0.200, 62, -0.060)))])
    if veut("bouche"):
        n, vides = [("Jaw", gosier(), MACHOIRE, None)], []
        for k in range(N):
            g, o, f, v = petale(k)
            n.append(("Volet%d" % (k + 1), g, tuple(o), None)); vides += [("Ferme%d" % (k + 1), tuple(f), "Volet%d" % (k + 1)), ("Ouvert%d" % (k + 1), tuple(v), "Volet%d" % (k + 1))]
        a.piece("bouche", MACHOIRE, n, vides)
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, H, K, C, gros in (("avant", EPAULE, COUDE, POIGNET, 1.0), ("arriere", HANCHE, GENOU, CHEVILLE, 1.05)):
        if veut(typ):
            h, b, p = patte(H, K, C, gros)
            a.piece(typ, H, [("Upper", h, H, None), ("Lower", b, K, "Upper"), ("Foot", p, C, "Lower")], [("FootTip", (H[0], C[1] + 0.026, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    return a


def pieces():
    return animal().pieces
