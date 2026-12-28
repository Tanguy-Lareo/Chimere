"""Poulpe : modèle définitif, d'après l'artwork 13 (en bas au milieu). Repère commun : x gauche, y avant, z haut.

Cotes relevées sur l'artwork agrandi trois fois : 1 pixel = 1 mm. Envergure 1,5 m, 1,1 m du bout des bras au sommet du manteau.
Huit bras : `avant` et `arriere` en portent deux par côté (catégorie « tentacule »). Un bras est un seul volume, fermé, avec une
chaîne de nœuds vides à côté (Os1_0 ... Os1_11) : le jeu y passe une file d'os et le courbe d'un bout à l'autre.
Le corps est l'ombrelle d'où partent les bras ; la tête porte le manteau, les yeux, le siphon et, au bout d'une masse de chair
cachée dans l'ombrelle, le bec. Ni cou, ni oreilles, ni queue.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit

A = "poulpe"

ROUGE = srgb("#7c4f3b")
CLAIR = srgb("#a27459")
SOMBRE = srgb("#573327")
LIE = srgb("#75504f")          # dessus du manteau et des bras, tirant sur le violet
OLIVE = srgb("#6b4a2e")        # dessous du manteau
VENTRE = srgb("#a97c65")
LEVRE_V = srgb("#cdb096")      # bord des ventouses
FLANC_V = srgb("#b18b73")
FOND_V = srgb("#94705a")
NUIT = srgb("#22140f")

COU = TETE = (0.0, 0.0, 0.760)
CORPS = (0.0, 0.0, 0.640)
QUEUE, DOS = (0.0, -0.130, 0.640), (0.0, -0.085, 0.700)
EPAULE, HANCHE = (0.110, 0.110, 0.625), (0.110, -0.110, 0.625)
MACHOIRE = (0.0, 0.012, 0.560)
OEIL = (0.1240, 0.0860, 0.868)
SEG = 11                       # tronçons d'un bras, plus courts vers la pointe, qui s'enroule

# Bras : azimut (degrés, 0 = devant, vers la gauche), puis (rayon, hauteur, écart de côté) du pied à la pointe
BRAS = [
    (17, [(0.080, 0.720, 0), (0.140, 0.650, 0), (0.250, 0.565, 0.004), (0.400, 0.500, 0.020), (0.540, 0.390, 0.036), (0.610, 0.230, 0.036), (0.585, 0.070, 0.014), (0.490, -0.015, -0.010),
          (0.395, 0.000, -0.026), (0.372, 0.070, -0.030), (0.416, 0.088, -0.028)]),
    (53, [(0.080, 0.720, 0), (0.140, 0.650, 0), (0.245, 0.555, -0.006), (0.365, 0.460, -0.030), (0.460, 0.325, -0.072), (0.492, 0.165, -0.108), (0.462, 0.010, -0.104), (0.385, -0.070, -0.052),
          (0.308, -0.056, 0.000), (0.290, 0.010, 0.022), (0.332, 0.032, 0.018)]),
    (101, [(0.080, 0.720, 0), (0.140, 0.650, 0), (0.260, 0.585, 0.004), (0.430, 0.540, 0.010), (0.600, 0.440, 0.010), (0.690, 0.280, 0.000), (0.675, 0.110, -0.014), (0.575, 0.010, -0.026),
           (0.472, 0.030, -0.030), (0.456, 0.106, -0.028), (0.504, 0.122, -0.026)]),
    (148, [(0.080, 0.720, 0), (0.140, 0.650, 0), (0.260, 0.600, 0.004), (0.430, 0.605, 0.014), (0.600, 0.665, 0.020), (0.745, 0.700, 0.014), (0.865, 0.625, 0.002), (0.905, 0.480, -0.010),
           (0.845, 0.378, -0.018), (0.760, 0.396, -0.020), (0.766, 0.458, -0.018)]),
]


def _bruit(p, f, g):
    """Grandes taches : un bruit lisse, le même des deux côtés du corps."""
    x, y, z = abs(p[0]) * f, p[1] * f, p[2] * f
    return (math.sin(1.7 * x + 2.3 * y + g) + math.sin(2.9 * y - 1.9 * z + 2.1 * g) + math.sin(2.3 * z + 1.3 * x - 1.2 * y + 0.7 * g)) / 3


def chair(p, n, haut_=0.0):
    """Peau marbrée : fond brique, plaques claires et sombres, dessus vineux."""
    q = (abs(p[0]), p[1], p[2])
    t = 0.75 * _bruit(p, 26, 1.0) + 0.75 * _alea(q, 7)
    c = mix(ROUGE, CLAIR, max(0.0, min(1.0, 0.75 * t))) if t > 0 else mix(ROUGE, SOMBRE, max(0.0, min(1.0, -0.62 * t)))
    return mix(c, LIE, haut_ * max(0.0, n[2]))


# ----------------------------------------------------------------------------- bras
def rayon(t):
    """Demi-largeur du bras, du pied (0) à la pointe (1)."""
    return 0.0080 + 0.0660 * (1 - t) ** 0.80 * (1 + 0.08 * math.sin(math.pi * min(1, t * 1.4)))


def chemin(k):
    """Axe du bras k : points serrés, abscisse de 0 à 1, longueur, et repère (dessus, côté) porté sans torsion puis tourné vers l'avant."""
    az, pts = BRAS[k]
    a = math.radians(az)
    e, s = np.array((math.sin(a), math.cos(a), 0)), np.array((math.cos(a), -math.sin(a), 0))
    P = np.array(lisse([e * r + s * l + np.array((0, 0, z)) for r, z, l in pts], 10))
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    T = np.gradient(P, d, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    haut_ = [_unit(np.array((0, 0, 1.0)) - T[0] * T[0][2])]
    for t in T[1:]:
        h = haut_[-1] - t * np.dot(haut_[-1], t)
        haut_.append(h / np.linalg.norm(h))
    return P, d / d[-1], d[-1], T, np.array(haut_), e, s


def en(k, u, tour=0.0):
    """Point, tangente, dessus et côté du bras k à l'abscisse u ; les ventouses (dessous) tournent vers l'avant de la bête."""
    P, x, L, T, H, e, s = CHEMINS[k]
    f = lambda M: np.array([np.interp(u, x, M[:, i]) for i in range(3)])
    t = _unit(f(T))
    h = f(H)
    h = _unit(h - t * np.dot(h, t))
    c = np.cross(t, h)
    vers = 1.0 if np.dot(c, (0, 1, 0)) > 0 else -1.0
    w = math.radians(TOUR[k]) * pas(0.18, 0.55, u) * vers
    h, c = h * math.cos(w) - c * math.sin(w), c * math.cos(w) + h * math.sin(w)
    return f(P), t, h, c


TOUR = [26, 34, 34, 30]
CHEMINS = [chemin(k) for k in range(4)]
# section : dos en arête douce, flancs, et dessous creusé d'une gouttière entre les deux rangs de ventouses
COUPE = [(1.0, 0.0), (0.76, 0.62), (0.0, 0.98), (-0.76, 0.62), (-1.0, 0.0), (-0.66, -0.66), (0.0, -0.52), (0.66, -0.66)]


def ventouse(c, n, a, t, fin):
    """Ventouse : un godet à lèvre claire. c : pied, n : sens, a : rayon, t : direction du bras."""
    g = Maille()
    u = _unit(t - n * np.dot(t, n))
    v = np.cross(n, u)
    m = 5 if fin else 7
    tour = lambda r, h: [g.vert(c + (u * math.cos(math.tau * j / m) + v * math.sin(math.tau * j / m)) * r * a + n * h * a, (1, 1, 1)) for j in range(m)]
    anneaux = [(tour(0.92, -0.55), None), (tour(1.0, 0.30), FLANC_V)] + ([] if fin else [(tour(0.50, 0.40), LEVRE_V)])
    e = 1 + 0.10 * _alea((abs(c[0]), c[1], c[2]), 3)

    def f(ids, col):
        g.fc[len(g.f)] = tuple(min(1, q * e) for q in col)
        g.face(ids, ROBE)
    for (r0, _), (r1, col) in zip(anneaux, anneaux[1:]):
        for j in range(m):
            k = (j + 1) % m
            f((r0[j], r0[k], r1[k]), col), f((r0[j], r1[k], r1[j]), col)
    o = g.vert(c + n * a * (0.42 if fin else 0.24), (1, 1, 1))
    r = anneaux[-1][0]
    for j in range(m):
        f((r[j], r[(j + 1) % m], o), mix(LEVRE_V, FLANC_V, 0.3) if fin else FOND_V)
    # face vers l'extérieur
    (i, j, k), _ = g.f[0]
    if (g.v[j] - g.v[i]).cross(g.v[k] - g.v[i]).dot(Vector(tuple((np.array(g.v[i]) + np.array(g.v[k])) / 2 - c))) < 0:
        g.f = [((x, z, y), q) for (x, y, z), q in g.f]
    return g


def bras(k):
    L = CHEMINS[k][2]
    U, u = [0.0], 0.0
    while u < 0.985:                                         # sections de plus en plus serrées vers la pointe
        u += max(0.028, 1.45 * rayon(u) / L)
        U.append(min(u, 0.985))
    secs = []
    for i, u in enumerate(U):
        p, t, h, c = en(k, u)
        r = rayon(u)
        secs.append([p + (c * x * (1 + 0.05 * _alea((i, j, k), 2)) + h * y * (1 + 0.05 * _alea((i, j, k), 4))) * r + t * r * 0.30 * _alea((i, j, k), 6) for j, (x, y) in enumerate(COUPE)])
    m = cage(secs)

    def robe(p, n):
        P, x, _, T, H, e, s = CHEMINS[k]
        i = int(np.argmin(np.linalg.norm(P - np.array(p), axis=1)))
        _, _, h, _ = en(k, x[i])
        d = float(np.dot(h, n))
        q = chair(p, n)
        q = mix(q, LIE, 0.45 * max(0.0, d) * (1 - x[i]))
        return mix(mix(q, VENTRE, 0.75 * pas(-0.25, -0.7, d)), SOMBRE, 0.30 * pas(0.75, 1.0, x[i]))
    g = filets(peindre(m, robe, 0.10))
    # deux rangs de ventouses en quinconce, du bord de l'ombrelle à la pointe
    v, u = Geo(), 0.190
    while u < 0.950:
        for s in (1, -1):
            w = u + (0.0 if s > 0 else 0.62 * rayon(u) / L)
            p, t, h, c = en(k, w)
            r = rayon(w)
            n = _unit(c * s * 0.86 - h * 0.50)
            v.add(ventouse(p + (c * s * 0.86 - h * 0.38) * r, n, r * 0.52 * (0.62 + 0.38 * pas(0.2, 0.36, w)), t, w > 0.62))
        u += 1.26 * rayon(u) / L
    return g.add(pose(v))


def noeuds(k):
    """Articulations du bras k, du bord du corps à la pointe."""
    return [tuple(float(q) for q in en(k, 0.095 + (1 - 0.095) * (1 - (1 - i / SEG) ** 1.5))[0]) for i in range(SEG + 1)]


# ----------------------------------------------------------------------------- ombrelle
def corps():
    v = Volume()
    v.ell((0, 0, 0.735), (0.104, 0.108, 0.130), k=0)
    v.ell((0, 0, 0.650), (0.130, 0.130, 0.080), k=0.05)
    for k in range(4):
        P = [tuple(en(k, u)[0]) for u in (0.0, 0.065, 0.135, 0.200)]
        v.chain([(P[0], 0.050), (P[1], 0.060), (P[2], 0.0670), (P[3], 0.056)], k=0.058)
    v.cut_ell((0, 0, 0.520), (0.170, 0.170, 0.060), k=0.03)
    v.plane((0, 0, 0.830), (0, 0, 1), k=0.02)

    def robe(p, n):
        c = chair(p, n)
        a = math.atan2(abs(p.x), p.y) / math.pi * 180
        entre_ = min(abs(a - b) for b in (0, 35, 77, 125, 180)) / 22.5
        c = mix(c, SOMBRE, 0.35 * max(0.0, 1 - 1.8 * entre_))                  # creux entre deux bras
        return mix(c, mix(VENTRE, SOMBRE, 0.45), pas(-0.45, -0.8, n.z))
    return filets(fini(v, 560, 0.0085, robe, doux=0.5, regul=0.12, nuance=0.12, etire=(1, 1, 0.62)))


# ----------------------------------------------------------------------------- tête, manteau
def crane():
    v = Volume()
    v.ell((0, -0.330, 0.930), (0.172, 0.262, 0.178), k=0, pitch=-9)            # manteau
    v.ell((0, -0.440, 0.950), (0.150, 0.165, 0.160), k=0.05, pitch=-9)
    v.ell((0, -0.085, 0.885), (0.100, 0.130, 0.092), k=0.055)                  # attache
    v.ell((0, 0.000, 0.825), (0.100, 0.100, 0.130), k=0.05)                    # tête
    v.ell((0, 0.030, 0.900), (0.055, 0.060, 0.050), k=0.04)                    # front
    v.ell((0.080, 0.046, 0.868), (0.063, 0.063, 0.068), k=0.022)               # tourelle de l'œil
    v.chain([((0.052, 0.080, 0.918), 0.016), ((0.092, 0.092, 0.921), 0.017), ((0.124, 0.050, 0.908), 0.013)], k=0.018)        # arcade lourde
    v.chain([((0, 0, 0.760), 0.096), ((0, 0.004, 0.680), 0.062), ((0, 0.010, 0.590), 0.046)], k=0.04)      # masse du bec, cachée dans l'ombrelle
    return v


def _tete_t(p, n):
    c = chair(p, n, 0.55)
    if p.y < -0.10:
        c = mix(c, OLIVE, 0.78 * pas(0.30, -0.60, n.z))
    o = math.dist((abs(p.x), p.y, p.z), OEIL)
    c = mix(c, mix(CLAIR, OLIVE, 0.35), 0.45 * pas(0.075, 0.045, o))
    return mix(c, SOMBRE, 0.35 * pas(0.74, 0.62, p.z))


def siphon(v):
    """Entonnoir : une bouche ronde et sombre au bas du manteau, juste derrière l'œil. Posé sur la peau, des deux côtés."""
    p, n = (np.array(q) for q in v.poser((0.120, -0.150, 0.815)))
    n = _unit(n * 0.75 + np.array((0.55, 0.12, -0.10)))
    a = _unit(np.array((0, 1, 0)) - n * n[1])
    b = np.cross(n, a)
    g = Geo()
    for s in (1, -1):
        f = np.array((s, 1, 1))
        secs = [[tuple((p + n * h + (a * math.cos(math.tau * j / 12) * 0.80 + b * math.sin(math.tau * j / 12)) * r) * f) for j in range(12)][::s] for h, r in ((-0.034, 0.062), (0.010, 0.057), (0.024, 0.048), (0.021, 0.041), (0.013, 0.031))]
        m = cage(secs)
        tons = lambda q, k, c=p: mix(mix(OLIVE, ROUGE, 0.20), mix(NUIT, OLIVE, 0.12), pas(0.050, 0.043, math.dist((abs(q.x), q.y, q.z), c)))
        g.add(peindre(m, tons, 0.12))
    return g


def tete():
    v = crane()
    m = filets(fini(v, 520, 0.0080, _tete_t, doux=0.6, regul=0.10, nuance=0.13))
    # verrues : cônes trapus, serrés sur le dessus du manteau et autour des yeux
    g, r = Geo(), np.random.RandomState(4)
    faites = []
    for _ in range(400):
        if len(faites) >= 26:
            break
        y = r.uniform(-0.60, 0.05)
        q = np.array((r.uniform(0.012, 0.16), y, r.uniform(0.90, 1.12)))
        p, n = v.poser(tuple(q))
        p, n = np.array(p), np.array(n)
        if n[2] < 0.05 or p[0] < 0.006 or math.dist(p, OEIL) < 0.056 or any(math.dist(p, o) < 0.045 for o in faites):
            continue
        faites.append(p)
        h = r.uniform(0.006, 0.013)
        for s in (1, -1):
            f = np.array((s, 1, 1))
            g.add(boudin([tuple((p - n * h) * f) + (h * 1.7,), tuple((p + n * h * 0.45) * f) + (h * 1.05,), tuple((p + n * h * 1.05) * f) + (0.0,)],
                         lambda t, j, c: mix(mix(ROUGE, LIE, 0.5), CLAIR, 0.25 + 0.6 * t), n=5, mat=ROBE, nuance=0.12))
    return m.add(pose(g.add(siphon(v))))


def yeux():
    # fente couchée sous une paupière lourde : le regard pèse
    dehors = [(0.049, -0.004), (0.042, 0.020), (0.023, 0.034), (-0.003, 0.038), (-0.031, 0.030), (-0.048, 0.007), (-0.045, -0.022), (-0.026, -0.042), (0.002, -0.047), (0.031, -0.033)]
    dedans = [(0.0395, -0.004), (0.0340, 0.0140), (0.018, 0.0205), (-0.004, 0.0225), (-0.025, 0.0190), (-0.0395, 0.004), (-0.0370, -0.0185), (-0.0210, -0.0345), (0.002, -0.0390), (0.0265, -0.0275)]
    return oeil_amande(0.0475, srgb("#c79a3e"), srgb("#8a6226"), dehors, dedans, srgb("#7c5540"), fente=True, reflet=0.10, pupille=0.70, galbe=5.0)


def bouche():
    """Bec de perroquet, noir, dans un bourrelet de chair."""
    x, y, z = MACHOIRE
    g = Geo()
    tour = [(0.034 * math.cos(math.tau * j / 9), 0.034 * math.sin(math.tau * j / 9)) for j in range(9)]
    secs = [[(x + u * k, y + w * k, z + h) for u, w in tour] for k, h in ((0.9, 0.030), (1.15, 0.004), (0.95, -0.012), (0.55, -0.008))]
    g.add(peindre(cage(secs, ROBE), lambda p, n: mix(VENTRE, SOMBRE, 0.55 + 0.3 * _alea((abs(p.x), p.y, p.z), 2)), 0.1))
    corne, bout = srgb("#2b211c"), srgb("#5a4636")
    g.add(boudin([(x, y - 0.012, z, 0.017), (x, y - 0.010, z - 0.022, 0.0135), (x, y + 0.006, z - 0.040, 0.0)], lambda t, j, p: mix(corne, bout, t), n=6))
    g.add(boudin([(x, y + 0.014, z, 0.013), (x, y + 0.015, z - 0.016, 0.010), (x, y + 0.004, z - 0.028, 0.0)], lambda t, j, p: mix(corne, bout, t), n=6))
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=40, roll=4, pitch=-13)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", (0.070, -0.050, 0.960))])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    for typ, o, rangs in (("avant", EPAULE, (0, 1)), ("arriere", HANCHE, (2, 3))):
        if not veut(typ):
            continue
        n, vides = [], []
        for r, k in enumerate(rangs, 1):
            J = noeuds(k)
            n.append(("Bras%d" % r, bras(k), J[0], None))
            vides += [("Os%d_%d" % (r, i), J[i], "Os%d_%d" % (r, i - 1) if i else None) for i in range(SEG + 1)]
        a.piece(typ, o, n, vides)
    return a


def pieces():
    return animal().pieces
