"""Linceul d'ailleurs : voile flottante à longs filaments, d'après l'artwork 15 (en bas, cinquième). Repère : x gauche, y avant, z haut, sol z = 0.

- Rien ne la porte que sa voile : un moyeu gros comme une tête, dix nervures, et dix filaments qui traînent jusqu'au sol.
- La voile est la pièce de dos : un seul maillage « Voile » et, par nervure, une file de nœuds vides « Nerf1_0 » … « Nerf1_3 ». Le jeu la fait battre
  quand elle porte la bête, et la laisse tomber en suaire sur le dos de toute autre (ProceduralWalker.Voile.cs). Elle est modelée ouverte.
- Alpha de la voile : sous 0,97, membrane qu'on traverse du regard ; 1, nervure pleine.
- Les filaments sont des bras souples, comme les antennes du veilleur ; le nœud vide « Pend » dit au jeu qu'ils tombent au lieu de se tenir.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from coureur import colore, fend, fut

A = "linceul"

NOIR = srgb("#0d0c0b")
ECRU_C, ECRU, ECRU_S = srgb("#c9bfa6"), srgb("#a2957c"), srgb("#5c5141")
ROSE_C, ROSE, ROSE_S = srgb("#b4937c"), srgb("#8b6a57"), srgb("#4b352b")
ROUILLE_C, ROUILLE, ROUILLE_S = srgb("#83584a"), srgb("#613e34"), srgb("#321f1a")
SARCELLE, SARCELLE_S, BRUME, OS_V = srgb("#5c7a71"), srgb("#3a5751"), srgb("#8f9a86"), srgb("#b5b49c")
CHAIR, CHAIR_S = srgb("#4a2420"), srgb("#160a09")
DENT, DENT_P = srgb("#9c9276"), srgb("#d8d0b4")

Z = 1.020                                     # milieu du moyeu
CORPS, DOS, COU, QUEUE = (0, 0, Z), (0, 0, Z + 0.060), (0, 0.026, Z - 0.036), (0, -0.092, Z - 0.010)
EPAULE, HANCHE = (0.082, 0.050, Z - 0.015), (0.082, -0.050, Z - 0.015)
TETE = COU
AXE = _unit(np.array((0, 0.60, -0.80)))        # la tête regarde devant et sous elle
MACHOIRE = tuple(np.array(TETE) + AXE * 0.112 + np.cross((1.0, 0, 0), AXE) * -0.030)

# Nervures du côté gauche : azimut (0 : avant, 90 : gauche), longueur. Les cinq autres en miroir.
NERFS = [(17, 0.560), (52, 0.660), (88, 0.690), (125, 0.640), (161, 0.545)]
TOUTES = sorted([(a, r) for a, r in NERFS] + [(-a, r) for a, r in NERFS])
RHO = (0.105, 0.42, 0.72, 1.0)                 # articulations : la première en mètres, puis en parts de la longueur


# ----------------------------------------------------------------------------- moyeu
def corps():
    """Cloche de chair rouille à dix côtes ; les nervures y prennent racine."""
    s = []
    for z, r in ((-0.052, 0.034), (-0.044, 0.068), (-0.020, 0.094), (0.010, 0.106), (0.044, 0.098), (0.068, 0.066), (0.076, 0.028)):
        s.append([np.array((r * (1 + 0.10 * math.cos(10 * q)) * math.sin(q), r * (1 + 0.10 * math.cos(10 * q)) * math.cos(q), Z + z)) for q in (2 * math.pi * k / 20 for k in range(20))])

    def col(i, j, n, c):
        r = mix(ROUILLE, ROUILLE_C if j % 2 else ROSE, 0.45 + 0.25 * _alea(c, 3))
        return mix(r, ROUILLE_S, 0.6 * pas(0.1, -0.9, n.z))
    return filets(colore(cage(s), 20, col, 0.08))


# ----------------------------------------------------------------------------- voile
def _long(q):
    """Longueur des nervures à l'azimut q (degrés), et place entre deux d'entre elles (0 et 1 : sur une nervure)."""
    l = TOUTES + [(TOUTES[0][0] + 360, TOUTES[0][1])]
    q = (q - l[0][0]) % 360 + l[0][0]
    for (a, r), (b, t) in zip(l, l[1:]):
        if a <= q <= b:
            s = (q - a) / (b - a)
            return r + (t - r) * s, s
    return l[0][1], 0.0


def _haut(f):
    """Profil d'une nervure : elle monte raide du moyeu, s'étale, puis la pointe se relève."""
    return Z + float(np.interp(f, [0, 0.12, 0.24, 0.40, 0.58, 0.76, 0.90, 1.0], [0.046, 0.070, 0.140, 0.200, 0.232, 0.258, 0.296, 0.345]))


def nappe(q, f):
    """Point de la toile à l'azimut q, à la part f du bord. Entre deux nervures le bord rentre en croc et la toile se gonfle."""
    R, s = _long(q); m = 4 * s * (1 - s)
    r = R * f * (1 - 0.40 * m ** 0.62 * f ** 1.4)
    a = math.radians(q)
    return np.array((r * math.sin(a), r * math.cos(a), _haut(f) + 0.040 * m * math.sin(math.pi * min(1.0, f * 0.95)) - 0.020 * m * f ** 3))


FS = [0.0, 0.15, 0.31, 0.49, 0.68, 0.86, 0.970, 1.0]
PARTS = (0.0, 0.16, 0.50, 0.84)


def voile_():
    qs = [a + (b - a) * s for (a, _), (b, _) in zip(TOUTES, TOUTES[1:] + [(TOUTES[0][0] + 360, 0)]) for s in PARTS]
    n = len(qs); g = Geo(); e = 0.0035

    def bouge(i, j):                          # facettes irrégulières, bord et nervures exceptés
        return (0.070 * _alea((i * 0.37, j * 0.21, 0.4), 3)) if 1 < i < len(FS) - 2 and j % len(PARTS) == 2 else 0.0
    P = [[nappe(q, f + bouge(i, j)) for j, q in enumerate(qs)] for i, f in enumerate(FS)]

    def teinte(i, j, c, nn, dessus):
        f = FS[i] + 0.5 * (FS[i + 1] - FS[i]); s = j % len(PARTS); al = _alea(tuple(c), 11); al2 = _alea((c[0] * 0.5, c[1] * 0.5, 0.3), 7)
        if i == len(FS) - 2:
            return tuple(mix(ECRU_C, ECRU, 0.25)[:3]) + (0.95,)
        # de grands pans : brume au milieu, sarcelle vers les crocs, rouille au cœur
        r = mix(BRUME, OS_V, 0.55 + 0.45 * al)
        pointe = pas(0.40, 0.86, f) * (1.0 if s in (0, 3) else 0.35)
        r = mix(r, mix(SARCELLE, SARCELLE_S, 0.5 + 0.5 * al2), min(1.0, 0.16 + 0.84 * pointe) * (0.60 + 0.40 * al2))
        r = mix(r, mix(ROUILLE_C, ROSE, 0.30 + 0.3 * al), 0.95 * pas(0.50, 0.24, f + 0.05 * al))
        if dessus:
            r = mix(r, OS_V, 0.30 * pas(0.3, 0.7, f))
        return tuple(min(1.0, x * (1 + 0.10 * al)) for x in r[:3]) + (0.94 - 0.26 * pas(0.25, 0.60, f) + 0.03 * al,)
    faces = []
    for sens in (1, -1):
        V = [[g.vert(tuple(p + np.array((0, 0, sens * e * (0.35 if i >= len(FS) - 2 else 1.0)))), (1, 1, 1)) for p in l] for i, l in enumerate(P) if i > 0]
        centre = g.vert((0, 0, _haut(0) + sens * e), (1, 1, 1))

        def pose_(ids, i, j):
            a, b, c = (np.asarray(tuple(g.v[k])) for k in ids); nn = np.cross(b - a, c - a)
            if nn[2] * sens < 0:
                ids = (ids[0], ids[2], ids[1]); nn = -nn
            g.fc[len(g.f)] = teinte(i, j, (a + b + c) / 3, _unit(nn), sens > 0); g.face(tuple(ids), ROBE)
        for j in range(n):
            k = (j + 1) % n
            pose_((centre, V[0][j], V[0][k]), 0, j)
            for i in range(len(V) - 1):
                a, b, c, d = V[i][j], V[i][k], V[i + 1][k], V[i + 1][j]
                if (i + j) % 2:
                    pose_((a, b, c), i + 1, j); pose_((a, c, d), i + 1, j)
                else:
                    pose_((a, b, d), i + 1, j); pose_((b, c, d), i + 1, j)
        faces.append(V)
    # le bord : une tranche fine ferme le volume
    H, B = faces[0][-1], faces[1][-1]
    for j in range(n):
        k = (j + 1) % n
        for ids in ((H[j], B[j], B[k]), (H[j], B[k], H[k])):
            a, b, c = (np.asarray(tuple(g.v[q])) for q in ids); nn = np.cross(b - a, c - a); ce = (a + b + c) / 3
            if nn[0] * ce[0] + nn[1] * ce[1] < 0:
                ids = (ids[0], ids[2], ids[1])
            g.fc[len(g.f)] = tuple(ECRU_C[:3]) + (0.95,); g.face(ids, ROBE)
    for a, R in TOUTES:
        g.add(nerf(a, R))
    return g


def nerf(a, R):
    """Nervure en relief sous la toile, à quatre pans, épaisse au moyeu ; une arête fine en affleure le dessus."""
    q = math.radians(a); u = np.array((math.sin(q), math.cos(q), 0)); t = np.array((math.cos(q), -math.sin(q), 0)); secs = []
    for f, l, h in ((0.080, 0.0120, 0.030), (0.16, 0.0175, 0.040), (0.27, 0.0170, 0.037), (0.42, 0.0140, 0.028), (0.58, 0.0110, 0.020), (0.74, 0.0085, 0.0145), (0.89, 0.0062, 0.0100), (1.0, 0.0040, 0.0060), (1.035, 0.0012, 0.0016)):
        c = u * R * f + np.array((0, 0, _haut(min(f, 1.0)) + (0.008 if f > 1 else 0)))
        up = np.array((0, 0, 1.0))
        secs.append([c + up * 0.0060 * min(1, l / 0.006), c + t * l - up * 0.10 * h, c + t * l * 0.55 - up * h * 0.85, c - up * h, c - t * l * 0.55 - up * h * 0.85, c - t * l - up * 0.10 * h])

    def col(i, j, n, c):
        k = max(0, min(8, i)) / 7.0
        r = mix(ROSE, ROSE_C, 0.55 + 0.45 * pas(0.05, 0.35, k)); r = mix(r, ECRU_C, 0.90 * pas(0.15, 0.75, k))
        r = mix(r, ROUILLE_C, 0.35 * pas(0.15, 0.0, k))
        return mix(r, ECRU_S if k > 0.4 else ROSE_S, 0.28 if j in (1, 4) else 0.0)
    m = colore(cage(secs), 6, col, 0.06)
    for k, c in list(m.fc.items()):
        m.fc[k] = tuple(c[:3]) + (1.0,)
    return m


def os_nerf(a, R):
    q = math.radians(a)
    return [(r * math.sin(q), r * math.cos(q), _haut(r / R) - 0.008) for r in [RHO[0]] + [k * R for k in RHO[1:]]]


# ----------------------------------------------------------------------------- tête : le bouton qui pend
CX = np.array((1.0, 0, 0)); CY = np.cross(CX, AXE)          # repère de la section : gauche, « haut » du bouton
CY = CY if CY[2] > 0 else -CY


def _anneau(d, r, n=20, creux=0.0, e=0.0):
    o = np.array(TETE) + AXE * d
    return [o + (CX * math.sin(q) + CY * math.cos(q)) * r * (1 + creux * math.cos(5 * q)) + CY * e for q in (2 * math.pi * k / n for k in range(n))]


def tete():
    """Bourgeon rouille à cinq côtes, percé devant d'une ventouse ; la babine du haut porte trois rangs de crochets."""
    s = [_anneau(d, r, creux=c) for d, r, c in ((-0.045, 0.034, 0.05), (-0.012, 0.062, 0.07), (0.030, 0.080, 0.09), (0.070, 0.080, 0.09), (0.102, 0.064, 0.06), (0.118, 0.050, 0.03), (0.112, 0.039, 0.0), (0.085, 0.030, 0.0))]

    def col(i, j, n, c):
        if i >= 5 or i == -2:
            return mix(CHAIR, CHAIR_S, 0.35 if i == 5 else 0.9)
        r = mix(ROUILLE_C, ROSE, 0.40 + 0.35 * _alea(c, 4) + (0.35 if j % 4 in (0, 3) else -0.1))
        r = mix(r, ECRU, 0.45 * pas(0.090, 0.125, float((np.asarray(tuple(c)) - np.array(TETE)) @ AXE)))
        return mix(r, ROUILLE_S, 0.55 * pas(0.0, -0.9, n.z))
    m = filets(colore(cage(s), 20, col, 0.07))
    return m.add(crochets(-75, 75, 7))


def crochets(a0, a1, n):
    """Aiguilles rentrantes, en rangs, de part et d'autre du gosier (0 : le haut)."""
    d = Geo(); o = np.array(TETE)
    for rang, (dd, r, L) in enumerate(((0.114, 0.045, 0.019), (0.105, 0.036, 0.015))):
        k = n - rang
        for i in range(k):
            q = math.radians(a0 + (a1 - a0) * (i + 0.5) / k); w = CX * math.sin(q) + CY * math.cos(q)
            b = o + AXE * dd + w * r
            d.add(griffe(tuple(b), tuple(b - w * L * 0.80 + AXE * L * 0.55), 0.0036, col=DENT, pointe=DENT_P, haut=tuple(AXE), plat=0.8))
    return d


def bouche():
    """Lèvre du bas : un demi-anneau charnu qui bâille."""
    s = []
    for a in (98, 122, 150, 180, 210, 238, 262):
        q = math.radians(a); w = CX * math.sin(q) + CY * math.cos(q); o = np.array(TETE) + AXE * 0.108 + w * 0.052
        k = 0.55 if a in (98, 262) else 1.0
        s.append([o + (w * math.cos(t) + AXE * math.sin(t)) * 0.0150 * k for t in (2 * math.pi * i / 6 for i in range(6))])
    m = filets(colore(cage(s), 6, lambda i, j, n, c: mix(mix(ROSE, ROSE_C, 0.4), CHAIR, 0.8 if j in (2, 3) else 0.0), 0.07))
    return m.add(crochets(110, 250, 6))


def yeux():
    """Trois ocelles noirs, sans blanc ni pupille : ils ne regardent rien, ils perçoivent."""
    g = Geo()
    for y, z, r in ((0.000, 0.000, 0.0150), (-0.027, 0.010, 0.0105), (-0.046, 0.004, 0.0075)):
        for k, (x0, rr, c) in enumerate(((-0.004, 1.38, ECRU), (0.0035, 0.98, NOIR))):
            pts = [[(x0 + rr * r * h, y + rr * r * w * math.sin(q), z + rr * r * w * math.cos(q)) for q in (2 * math.pi * i / 8 for i in range(8))] for h, w in ((-0.5, 0.95), (0.0, 1.0), (0.38 if k else 0.22, 0.72), (0.55 if k else 0.26, 0.30))]
            m = cage(pts, DUR)
            for i in range(len(m.f)):
                m.fc[i] = tuple(mix(c, srgb("#3a4440") if k else ROSE, 0.25 * max(0, _alea((i * 0.31, y, z), 5)) + (0.15 if k == 0 else 0))[:3])
            g.add(m)
    return g


# ----------------------------------------------------------------------------- filaments
# Un côté : départ sur le collier du bouton, dérive (x, y) au bas, longueur.
FILS = [(20, 0.030, -0.34, 1.02), (62, 0.120, -0.10, 0.66), (100, 0.200, -0.30, 0.86), (138, 0.100, -0.46, 0.94), (168, 0.045, -0.24, 0.56)]
NOS = 9


def _fil(k):
    a, dx, dy, L = FILS[k]; q = math.radians(a)
    p0 = np.array((0.052 * math.sin(q), TETE[1] + 0.052 * math.cos(q), TETE[2] - 0.004)); out = np.array((math.sin(q), math.cos(q), 0))
    pts = []
    for i in range(NOS + 1):
        u = i / NOS
        ecart = out * 0.110 * math.sin(math.pi * min(1.0, u * 1.25)) * (0.6 if k in (0, 4) else 1.0)       # ils s'évasent, puis retombent
        pts.append(p0 + ecart + np.array((dx * u ** 1.6, dy * u ** 1.8, -L * (0.10 * u + 0.90 * u ** 1.12))) + out * 0.02 * math.sin(6.0 * u + k))
    return pts


def fil(k):
    J = _fil(k); fin = J[-1] - J[-2]
    r = [0.0110 * float(np.interp(i / NOS, [0, 0.12, 0.5, 0.9, 1], [1.35, 1.0, 0.78, 0.60, 0.62])) for i in range(NOS + 1)]
    r[-1] = 0.0060
    lb = 0.105 + 0.015 * _alea((k, 0.2, 0.1), 2); d = _unit(fin); d = _unit(d + np.array((0, 0, -0.6)))
    tige, rt = [], []
    for i in range(2 * (NOS - 1) - 1):                                                                         # deux sections par os : courbé, il reste rond
        u, k0 = i / 2, i // 2; a_, b_, c_, d_ = J[max(0, k0 - 1)], J[k0], J[k0 + 1], J[min(NOS, k0 + 2)]
        tige.append(b_ if i % 2 == 0 else (9 * (b_ + c_) - a_ - d_) / 16); rt.append(float(np.interp(u, range(NOS + 1), r)))
    axe = [J[0] - (J[1] - J[0]) * 0.18] + tige + [J[-1] - d * lb, J[-1] - d * lb * 0.72, J[-1] - d * lb * 0.40, J[-1] - d * lb * 0.14, J[-1]]
    ra = [0.0125] + rt + [0.0062, 0.0185, 0.0270, 0.0195, 0.0050]; q0 = len(axe) - 5
    m = fut([tuple(p) for p in axe], [(math.cos(q), math.sin(q)) for q in (0.3, 1.35, 2.4, 3.44, 4.49, 5.54)], [(x, x * (0.80 if i >= q0 else 1.0)) for i, x in enumerate(ra)], (0.2, 1, 0.1), ROBE)

    def col(i, j, n, c):
        t = (i if i >= 0 else 0) / (len(axe) - 2)
        r = mix(ROSE_C, ECRU_C, 0.25 + 0.55 * pas(0.05, 0.6, t)); r = mix(r, ROSE, 0.55 * pas(0.20, 0.0, t))
        if i >= q0:
            r = mix(ECRU_C, ROSE_C, (0.0, 0.30, 0.10, 0.42, 0.05, 0.30)[j % 6])
        return mix(r, ECRU_S, 0.22 if j in (1, 4) else 0.0)
    return colore(m, 6, col, 0.06)


def collier():
    """Repli de chair d'où sortent les filaments d'un côté : c'est lui qui se greffe."""
    P = [np.array((0.047 * math.sin(math.radians(a)), TETE[1] + 0.047 * math.cos(math.radians(a)), TETE[2] - 0.002)) for a in (6, 40, 80, 120, 155, 176)]
    m = fut([tuple(p) for p in P], [(1, 0), (0.3, 1), (-1, 0.6), (-1, -0.6), (0.3, -1)], [(0.007, 0.007), (0.015, 0.016), (0.016, 0.018), (0.016, 0.018), (0.014, 0.016), (0.007, 0.007)], (0, 0, 1), ROBE)
    return colore(m, 5, lambda i, j, n, c: mix(ROSE, ROUILLE_C, 0.4), 0.08)


SOUCHE = (0.047, 0.030, TETE[2] + 0.004)


# ----------------------------------------------------------------------------- pièces
def en_place(a, typ, noeuds, vides, t, p):
    at, n = siege(t, p)
    q = Vector((0, 0, 1)).rotation_difference(n).to_matrix(); r = q.transposed()
    ici = lambda v: tuple(r @ (Vector(v) - at))
    a.piece(typ, (0, 0, 0), [(nom, g.mapped(lambda v: r @ (v - at)), ici(o), parent) for nom, g, o, parent in noeuds], [(nom, ici(v), parent) for nom, v, parent in vides])
    a.origine[typ], a.rotation[typ] = at, q
    s = at - Vector(TETE)
    print("[cornes] %s_%s : siege=(%.4f, %.4f, %.4f)" % (a.nom, typ, s.x, s.z, s.y))


OEIL = tuple(np.array(TETE) + AXE * 0.066 + (CX * math.sin(math.radians(58)) + CY * math.cos(math.radians(58))) * 0.0795)


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, pitch=-50, yaw=16, roll=-28)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("dos"):
        vides = []
        for k, (q, R) in enumerate(TOUTES):
            vides += [("Nerf%d_%d" % (k + 1, i), p, "Nerf%d_%d" % (k + 1, i - 1) if i else None) for i, p in enumerate(os_nerf(q, R))]
        a.piece("dos", DOS, [("Voile", voile_(), DOS, None)], vides)
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", tuple(np.array(TETE) + AXE * 0.02 + CX * 0.05 + CY * 0.05))])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("cornes"):
        n, vides = [("Corne", collier(), SOUCHE, None)], [("Pend", SOUCHE, None)]
        for k in range(len(FILS)):
            J = [tuple(p) for p in _fil(k)]
            n.append(("Bras%d" % (k + 1), fil(k), J[0], None))
            vides += [("Os%d_%d" % (k + 1, i), p, "Os%d_%d" % (k + 1, i - 1) if i else None) for i, p in enumerate(J)]
        en_place(a, "cornes", n, vides, tete(), SOUCHE)
    return a


def pieces():
    return animal().pieces
