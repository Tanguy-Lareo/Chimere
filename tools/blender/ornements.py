"""Cornes et accessoires : pièces libres, qui n'appartiennent à aucun animal.

Elles poussent vers le haut (z d'auteur, Y dans Godot) depuis l'origine, posée à la surface de la créature.
La racine descend un peu sous l'origine pour ne jamais flotter sur une peau à facettes. Les pièces en paire
sont modelées pour le côté gauche (x > 0 = vers l'extérieur) ; l'assembleur fait le miroir.
Style : peu de facettes, silhouettes franches, os sale et corne noire.
"""
import math
from mathutils import Vector
from chimlib import *

A = "ornements"
NOIR = srgb("#1f1b18")
BRUN = srgb("#3b2f25")
OS_CLAIR = srgb("#b3a580")
RACINE = srgb("#2a211b")


def mix(a, b, t):
    return tuple(lerp(x, y, t) for x, y in zip(a, b))


def balaye(pts, rayons, n=6, col=None, mat=DUR, plat=1.0, axe=(1, 0, 0), pointe=True, torsion=0.0):
    """Section polygonale portée le long de pts. plat < 1 aplatit perpendiculairement à `axe`."""
    ps = [Vector(p) for p in pts]
    g = Geo()
    rows = []
    prev = Vector(axe).normalized()
    m = len(ps) - 1
    for i, (p, r) in enumerate(zip(ps, rayons)):
        t = (ps[min(i + 1, m)] - ps[max(i - 1, 0)]).normalized()
        u = (prev - t * prev.dot(t)).normalized()
        prev = u
        v = t.cross(u)
        c = col(i / m) if col else NOIR
        if i == m and pointe:
            rows.append([g.vert(p, c)])
            continue
        a0 = torsion * i
        rows.append([g.vert(p + (u * math.cos(a0 + 2 * math.pi * j / n) + v * plat * math.sin(a0 + 2 * math.pi * j / n)) * r, c)
                     for j in range(n)])
    g.face(rows[0][::-1], mat)
    for a, b in zip(rows, rows[1:]):
        for j in range(n):
            k = (j + 1) % n
            if len(b) == 1:
                g.face((a[j], a[k], b[0]), mat)
            else:
                g.face((a[j], a[k], b[k]), mat)
                g.face((a[j], b[k], b[j]), mat)
    if not pointe:
        g.face(rows[-1], mat)
    return g


def bourrelet(r, h=0.022, x=0.0, y=0.0):
    """Collerette de peau à la racine : la corne sort de la chair au lieu d'être posée dessus."""
    n = 7
    g = Geo()
    bas = [g.vert((x + r * 1.55 * math.cos(2 * math.pi * j / n), y + r * 1.55 * math.sin(2 * math.pi * j / n), -0.030), lum(0.75)) for j in range(n)]
    haut = [g.vert((x + r * 1.08 * math.cos(2 * math.pi * (j + .5) / n), y + r * 1.08 * math.sin(2 * math.pi * (j + .5) / n), h), lum(0.55)) for j in range(n)]
    for j in range(n):
        k = (j + 1) % n
        g.face((bas[j], bas[k], haut[j]), PEAU)
        g.face((haut[j], bas[k], haut[k]), PEAU)
    g.face(bas[::-1], PEAU)
    g.face(haut, PEAU)
    return g


def anneaux(a, b):
    """Couleur en bandes : corne annelée."""
    return lambda t: mix(a, b, t) if round(t * 100) % 2 == 0 else mix(a, b, max(0.0, t - 0.35))


# --------------------------------------------------------------------------- cornes
def corne_belier():
    """Volute lourde qui s'enroule vers l'arrière puis revient sous l'œil."""
    pts, r = [], []
    m = 13
    for i in range(m + 1):
        t = i / m
        a = math.radians(100 - 400 * t)
        rad = lerp(0.135, 0.060, t)
        pts.append((0.015 + 0.150 * t, -0.115 + rad * math.cos(a) * 1.0 + 0.02, 0.0 + rad * math.sin(a) - 0.010))
        r.append(lerp(0.058, 0.004, t ** 1.15) * (1.10 if i % 2 else 0.93))
    pts[0] = (0.0, -0.045, -0.035)
    g = balaye(pts, r, n=6, col=lambda t: mix(BRUN, OS_SOMBRE, 0.75 * t), plat=0.85)
    return single("corne_belier", "Corne", g.add(bourrelet(0.052, y=-0.045)), noise=0.0)


def corne_taureau():
    """Sort sur le côté puis se redresse, pointe claire usée."""
    pts = [(0, 0, -0.03), (0.018, 0, 0.045), (0.070, 0.008, 0.110), (0.140, 0.026, 0.150), (0.200, 0.055, 0.205), (0.225, 0.085, 0.300)]
    g = balaye(pts, [0.050, 0.046, 0.041, 0.034, 0.023, 0.003], n=6, col=lambda t: mix(OS, NOIR, max(0.0, (t - 0.45) / 0.55)))
    return single("corne_taureau", "Corne", g.add(bourrelet(0.046)), noise=0.0)


def corne_bouc():
    """Grand sabre annelé, couché vers l'arrière."""
    pts, r = [], []
    m = 9
    for i in range(m + 1):
        t = i / m
        a = math.radians(125 * t)
        pts.append((0.060 * t, -0.23 + 0.23 * math.cos(a), 0.34 * math.sin(a)))
        r.append(lerp(0.046, 0.003, t ** 1.3) * (1.16 if i % 2 else 0.92))
    pts[0] = (0, 0, -0.03)
    g = balaye(pts, r, n=5, col=lambda t: mix(NOIR, BRUN, t), plat=0.75)
    return single("corne_bouc", "Corne", g.add(bourrelet(0.044)), noise=0.0)


def corne_rhino():
    """Pieu court et massif, à planter sur le museau."""
    pts = [(0, 0.0, -0.035), (0, 0.004, 0.030), (0, -0.006, 0.100), (0, -0.034, 0.175), (0, -0.082, 0.255)]
    g = balaye(pts, [0.076, 0.066, 0.049, 0.030, 0.003], n=6, col=lambda t: mix(BRUN, OS_SOMBRE, t), torsion=0.22)
    return single("corne_rhino", "Corne", g.add(bourrelet(0.068)), noise=0.0)


def corne_spirale():
    """Longue vrille d'antilope, dressée."""
    pts, r = [], []
    m = 12
    for i in range(m + 1):
        t = i / m
        a = math.radians(560 * t)
        w = 0.036 * math.sin(math.pi * min(1.0, t * 1.15)) + 0.004
        pts.append((0.10 * t + w * math.cos(a), -0.09 * t + w * math.sin(a), 0.52 * t - 0.03))
        r.append(lerp(0.043, 0.003, t))
    pts[0] = (0, 0, -0.03)
    g = balaye(pts, r, n=4, col=lambda t: mix(NOIR, OS_SOMBRE, t * 0.8), torsion=0.35)
    return single("corne_spirale", "Corne", g.add(bourrelet(0.040)), noise=0.0)


def corne_bois():
    """Ramure morte : des branches nues, comme les arbres du marais."""
    b = lambda t: mix(RACINE, OS_SOMBRE, t)
    g = balaye([(0, 0, -0.03), (0.030, -0.030, 0.090), (0.105, -0.085, 0.190), (0.150, -0.090, 0.320), (0.140, -0.040, 0.450)],
               [0.036, 0.031, 0.025, 0.018, 0.003], n=5, col=b)
    g.add(balaye([(0.022, -0.022, 0.070), (0.045, 0.045, 0.125), (0.060, 0.105, 0.215)], [0.021, 0.016, 0.003], n=4, col=b))
    g.add(balaye([(0.098, -0.080, 0.180), (0.185, -0.105, 0.235), (0.245, -0.090, 0.340)], [0.021, 0.015, 0.003], n=4, col=b))
    g.add(balaye([(0.146, -0.090, 0.300), (0.130, -0.165, 0.370), (0.150, -0.205, 0.460)], [0.016, 0.011, 0.002], n=4, col=b))
    return single("corne_bois", "Corne", g.add(bourrelet(0.034)), noise=0.0)


# --------------------------------------------------------------------------- accessoires
def acc_epine():
    pts = [(0, 0, -0.03), (0, -0.006, 0.050), (0, -0.030, 0.130), (0, -0.072, 0.215)]
    g = balaye(pts, [0.034, 0.028, 0.017, 0.002], n=4, col=lambda t: mix(OS_SOMBRE, OS_CLAIR, t), torsion=0.3)
    return single("acc_epine", "Epine", g.add(bourrelet(0.029, h=0.014)), noise=0.0)


def acc_plaque():
    """Plaque dorsale : losange d'os épais, ébréché."""
    # contour (y, z) dans le plan médian, épaisseur au centre
    c = [(-0.070, -0.035), (-0.105, 0.060), (-0.075, 0.120), (-0.060, 0.185), (-0.022, 0.235), (0.030, 0.165), (0.082, 0.085), (0.070, -0.035)]
    g = Geo()
    bord = [g.vert((0, y, z), mix(OS_SOMBRE, OS_CLAIR, max(0.0, z / 0.235))) for y, z in c]
    for s in (1, -1):
        m0 = g.vert((0.030 * s, 0.0, -0.035), RACINE)
        m1 = g.vert((0.026 * s, -0.012, 0.085), mix(RACINE, OS_SOMBRE, 0.7))
        tri = [(0, 1, m1), (1, 2, m1), (2, 3, m1), (3, 4, m1), (4, 5, m1), (5, 6, m1), (6, 7, m1), (7, None, m1), (None, 0, m1)]
        for a, b, mm in tri:
            f = (m0 if a is None else bord[a], m0 if b is None else bord[b], mm)
            g.face(f if s < 0 else f[::-1], DUR)
    g.face((bord[0], g.vert((0.030, 0, -0.035), RACINE), bord[7], g.vert((-0.030, 0, -0.035), RACINE)), DUR)
    return single("acc_plaque", "Plaque", g, noise=0.0)


def acc_defense():
    """Défense : sort de la surface, plonge puis remonte vers l'avant."""
    pts = [(0, 0, -0.035), (0.012, 0.010, 0.045), (0.020, 0.050, 0.110), (0.016, 0.125, 0.145), (0.004, 0.210, 0.130)]
    g = balaye(pts, [0.030, 0.029, 0.025, 0.017, 0.002], n=5, col=lambda t: mix(OS_SOMBRE, OS_CLAIR, t))
    return single("acc_defense", "Defense", g.add(bourrelet(0.028, h=0.016)), noise=0.0)


def acc_voile():
    """Aileron : trois rayons d'os tendus de peau déchirée."""
    g = Geo()
    ray = [((0.085, -0.03), (0.105, 0.110)), ((0.0, -0.03), (-0.030, 0.265)), ((-0.095, -0.03), (-0.175, 0.170))]
    for (y0, z0), (y1, z1) in ray:
        g.add(balaye([(0, y0, z0), (0, lerp(y0, y1, .55) + 0.006, lerp(z0, z1, .55)), (0, y1, z1)], [0.014, 0.010, 0.002], n=4,
                     col=lambda t: mix(RACINE, OS_SOMBRE, t)))
    for (a0, a1), (b0, b1) in zip(ray, ray[1:]):
        p = lambda q, t: (0, lerp(q[0][0], q[1][0], t), lerp(q[0][1], q[1][1], t))
        A0, A1, B0, B1 = p((a0, a1), 0), p((a0, a1), 0.93), p((b0, b1), 0), p((b0, b1), 0.93)
        creux = (0, (A1[1] + B1[1]) / 2, min(A1[2], B1[2]) * 0.80)
        for s in (0.004, -0.004):
            ids = [g.vert((s, q[1], q[2]), lum(l)) for q, l in ((A0, 0.55), (A1, 0.9), (creux, 0.95), (B1, 0.9), (B0, 0.55))]
            for f in ((0, 1, 2), (0, 2, 4), (4, 2, 3)):
                f = tuple(ids[k] for k in f)
                g.face(f if s > 0 else f[::-1], NUE)
    return single("acc_voile", "Voile", g, noise=0.0)


def acc_crins():
    """Touffe de crins raides."""
    g = Geo()
    for y, x, h, lean in ((0.040, 0.010, 0.165, 0.030), (0.0, -0.014, 0.215, 0.075), (-0.035, 0.012, 0.185, 0.130), (0.015, 0.024, 0.140, 0.060), (-0.012, -0.030, 0.150, 0.100)):
        g.add(meche([(x, y, -0.03), (x * 1.4, y - lean * 0.15, h * 0.35), (x * 1.9, y - lean * 0.55, h * 0.75), (x * 2.2, y - lean, h)], 0.028, 0.014, (0.3, 1, 0)))
    return single("acc_crins", "Crins", g, noise=0.0)


def acc_bubons():
    """Grappe de bubons : peau tendue, sommet à vif."""
    g = Geo()
    n = 6
    for x, y, r in ((0, 0, 0.050), (0.052, 0.030, 0.032), (-0.030, 0.052, 0.028), (-0.020, -0.056, 0.036), (0.046, -0.040, 0.023)):
        rows = []
        for a, z, c in ((1.10, -0.35, lum(0.7)), (0.98, 0.35, lum(0.95)), (0.52, 0.86, lum(0.5))):
            rows.append([g.vert((x + r * a * math.cos(2 * math.pi * (j + z) / n), y + r * a * math.sin(2 * math.pi * (j + z) / n), r * z), c) for j in range(n)])
        # Le sommet a ses propres points : sa couleur ne doit pas se mêler au gris de la peau.
        vif = [g.vert((x + r * 0.52 * math.cos(2 * math.pi * (j + 0.86) / n), y + r * 0.52 * math.sin(2 * math.pi * (j + 0.86) / n), r * 0.86), srgb("#3d1714")) for j in range(n)]
        top = g.vert((x, y, r * 1.06), srgb("#6e2a22"))
        for k, (a, b) in enumerate(zip(rows, rows[1:])):
            for j in range(n):
                q = (j + 1) % n
                g.face((a[j], a[q], b[q]), PEAU)
                g.face((a[j], b[q], b[j]), PEAU)
        for j in range(n):
            g.face((vif[j], vif[(j + 1) % n], top), DUR)
        g.face(rows[0][::-1], PEAU)
    return single("acc_bubons", "Bubons", g, noise=0.0)


def pieces():
    return [corne_belier(), corne_taureau(), corne_bouc(), corne_rhino(), corne_spirale(), corne_bois(),
            acc_epine(), acc_plaque(), acc_defense(), acc_voile(), acc_crins(), acc_bubons()]
