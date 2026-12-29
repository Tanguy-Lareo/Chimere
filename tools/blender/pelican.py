"""Pélican : modèle définitif, d'après l'artwork 16 (en haut à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (330 px d'origine par mètre, vue de trois quarts) : crâne 1,20 m, œil 1,13, dos 0,75, ventre 0,29.
Grand corps taillé à larges plans, cou en S, bec de cinquante centimètres d'où pend une poche nue. La poche est une chair molle (« Poche »).
"""
from atelier import *
from oiseau import *
from atelier import _alea

A = "pelican"

IVOIRE = srgb("#bbae9e")
CREME = srgb("#cbc0b1")
OMBRE = srgb("#94826d")
TERRE = srgb("#7c6b59")
SUIE = srgb("#2a2527")
CHARBON = srgb("#453d3e")
ROSE = srgb("#c58a83")
ROSE_C = srgb("#d09a8c")
CHAIR = srgb("#b86d5d")
SANG = srgb("#7d3f3a")
OCRE = srgb("#c8952f")
OCRE_S = srgb("#96661f")
PATTE = srgb("#b97b69")
PATTE_S = srgb("#865046")
GRIFFE = srgb("#2b2526")

HANCHE, GENOU, CHEVILLE = (0.095, -0.080, 0.370), (0.100, -0.128, 0.220), (0.100, -0.062, 0.050)
COU, TETE, QUEUE, CORPS = (0, 0.290, 0.690), (0, 0.200, 1.030), (0, -0.235, 0.330), (0, 0, 0.48)
MACHOIRE = (0, 0.232, 1.066)
Q2, Q3 = (0, -0.310, 0.250), (0, -0.390, 0.170)
DOS = (0, 0.100, 0.660)
AILE, MAIN = (0.125, 0.125, 0.680), (0.500, 0.150, 0.830)
OEIL = (0.0560, 0.3180, 1.1330)
OREILLE = (0.050, 0.240, 1.150)

ECHELLE = 0.84      # cotes de l'artwork ramenées à une envergure de deux mètres

# le bec : axe de la commissure à la pointe
B0, U, V = np.array((0, 0.235, 1.066)), np.array((0, 0.862, -0.507)), np.array((0, 0.507, 0.862))
bec_ = lambda s, v, x=0.0: tuple(B0 + U * s + V * v + np.array((x, 0, 0)))


def blanc(p, n=None):
    """Blanc sali : les plans du dessus prennent la lumière, le ventre tire vers la terre."""
    c = mix(IVOIRE, CREME, 0.45 + 0.35 * ondule(p, 2, 2.0))
    # l'ombre du ventre naît derrière le poitrail : devant, le raccord du cou doit se fondre dans le corps
    d = pas(0.20, -0.04, p.y)
    c = mix(c, OMBRE, 0.60 * d * pas(0.50, 0.26, p.z))
    if n is not None:
        c = mix(c, OMBRE, 0.35 * d * pas(0.1, -0.8, n.z))
    return c


# ----------------------------------------------------------------------------- volumes
def tronc():
    v = Volume()
    v.chain([((0, 0.235, 0.590), 0.155), ((0, 0.090, 0.490), 0.180), ((0, -0.090, 0.420), 0.145), ((0, -0.235, 0.330), 0.085)], k=0, sx=0.92)
    v.ell((0.075, 0.110, 0.610), (0.075, 0.140, 0.095), k=0.06)                      # épaule
    v.chain([((0, 0.120, 0.655), 0.085), ((0, -0.040, 0.600), 0.090), ((0, -0.190, 0.440), 0.070)], k=0.06)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.300, 0.650), 0.118), ((0, 0.322, 0.740), 0.084), ((0, 0.310, 0.820), 0.064), ((0, 0.255, 0.905), 0.060), ((0, 0.200, 0.985), 0.060), ((0, 0.190, 1.060), 0.060)], k=0.02, sx=0.90)
    return v


def crane():
    v = Volume()
    v.ell((0, 0.240, 1.125), (0.0620, 0.115, 0.0700), k=0, pitch=-8)
    v.chain([((0, 0.185, 1.070), 0.056), ((0, 0.250, 1.080), 0.050)], k=0.03)
    v.chain([((0, 0.285, 1.135), 0.054), ((0, 0.335, 1.115), 0.040)], k=0.02, sx=0.95)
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
    m = taille(v, 84, 0.0110, blanc, nuance=0.09, compact=0.20)
    r = plumage(lambda p, n: 1.0 if p.z < 0.40 and p.y < 0.05 else 0.0, 0.130, 0.090, lambda p: (0, -1.0, -0.75), blanc, k=0.90, ecart=0.16, leve=0.0, desordre=0.03, pas=(0.55, 0.90), colle=1.0, enfonce=0.008)
    m.add(meches(v, r, nuage(v, 0.013), 3, ensemble()))
    return m


def cou():
    return taille(encolure(), 54, 0.0085, blanc, nuance=0.12, compact=0.10)


# ----------------------------------------------------------------------------- tête
def orbite(p):
    """Positif dans la peau nue ocre : un losange autour de l'œil, pointu vers le bec."""
    if p.x < 0.010:
        return -0.01
    y = p.y - 0.282
    return min(y, 1.160 - 0.20 * max(0.0, y) - 1.6 * max(0.0, y - 0.045) - p.z + 0.4 * min(0.0, y - 0.02), p.z - 1.096 + 0.15 * y, 0.02)


def tete():
    v = crane()
    m = taille(v, 74, 0.0052, lambda p, n: mix(OCRE, OCRE_S, 0.30 + 0.25 * ondule(p, 4, 0.5)) if orbite(p) > 0 else blanc(p, n), lambda p, n: "ocre" if orbite(p) > 0 else "blanc", nuance=0.12, compact=0.15, doux=0.4)
    # mandibule du dessus : longue lame plate, arête rose, bords ocre, crochet au bout
    sec = [(1.0, 0.0), (0.74, 0.40), (-0.10, 0.72), (-0.62, 0.90), (-0.92, 0.74), (-0.86, 0.0), (-0.92, -0.74), (-0.62, -0.90), (-0.10, -0.72), (0.74, -0.40)]
    ax = [(0.060, 0.060, 0.0500), (0.110, 0.058, 0.0500), (0.180, 0.050, 0.0440), (0.280, 0.040, 0.0360), (0.390, 0.031, 0.0290), (0.490, 0.024, 0.0240), (0.575, 0.020, 0.0225), (0.625, 0.017, 0.0225), (0.655, 0.008, 0.0185), (0.668, -0.012, 0.0120), (0.662, -0.042, 0.0008)]

    def c(t, j, p):
        s = float(np.dot(np.asarray(p, float) - B0, U))
        if s > 0.605:
            return mix(OCRE, OCRE_S, 0.15 + 0.35 * (j % 2))
        if j in (3, 6):
            return mix(mix(OCRE, ROSE_C, 0.25), OCRE_S, 0.30)
        if j in (4, 5):
            return mix(ROSE, SANG, 0.5)
        return mix(mix(ROSE_C if j in (0, 9) else ROSE, CHAIR, 0.20 * (int(s * 14) % 2)), CHAIR if j in (2, 7) else ROSE, 0.55)
    m.add(boudin([bec_(s, v_) + (r,) for s, v_, r in ax], c, section=sec, axe=(0, 0, 1), nuance=0.06))
    for s in (1, -1):
        # le bourrelet ocre de la commissure, la narine en fente
        m.add(boudin([bec_(0.010, 0.014, 0.0540 * s) + (0.0010,), bec_(0.040, 0.020, 0.0560 * s) + (0.0170,), bec_(0.100, 0.018, 0.0460 * s) + (0.0180,), bec_(0.180, 0.012, 0.0370 * s) + (0.0125,), bec_(0.280, 0.008, 0.0300 * s) + (0.0020,)],
                     lambda t, j, p: mix(OCRE, OCRE_S, 0.10 if j in (0, 1) else 0.45), n=6, plat=0.7, axe=(0, 0, 1), nuance=0.06))
        m.add(boudin([bec_(0.140, 0.0850, 0.0215 * s) + (0.0004,), bec_(0.158, 0.0820, 0.0225 * s) + (0.0034,), bec_(0.188, 0.0750, 0.0210 * s) + (0.0004,)], lambda t, j, p: SUIE, n=4, axe=(1, 0, 0), nuance=0.0))
    # huppe hirsute : de longues lames couchées vers l'arrière, puis un rang court qui cache leur racine
    H = [(0.000, 0.240, 1.186, 0.000, 0.128, 1.232), (0.022, 0.215, 1.182, 0.030, 0.078, 1.202), (-0.022, 0.220, 1.180, -0.034, 0.096, 1.216), (0.000, 0.190, 1.176, 0.004, 0.028, 1.170),
         (0.032, 0.185, 1.160, 0.042, 0.012, 1.136), (-0.032, 0.185, 1.158, -0.044, 0.030, 1.156), (0.004, 0.170, 1.150, 0.006, 0.010, 1.094), (0.038, 0.168, 1.132, 0.050, 0.036, 1.052),
         (-0.038, 0.168, 1.130, -0.050, 0.040, 1.070), (0.004, 0.155, 1.120, 0.008, 0.040, 1.012), (0.036, 0.158, 1.096, 0.044, 0.064, 0.984), (-0.036, 0.158, 1.094, -0.046, 0.062, 1.000), (0.004, 0.150, 1.080, 0.006, 0.090, 0.944)]
    for i, (x, y, z, X, Y, Z) in enumerate(H):
        for q, (L, W, e) in enumerate(((1.0, 0.044, 0.0), (0.55, 0.050, 0.010))):
            b = np.array((x, y, z)) + (np.array((X, Y, Z)) - (x, y, z)) * L + (x * 0.4 * q, 0, 0)
            plume(m, (x * (1 + 0.2 * q), y + 0.030 * q, z - 0.004 * q), tuple(b), W, (0.9 if x >= 0 else -0.9, -0.1, 0.5), mix(IVOIRE, CREME, 0.15 + 0.35 * ((i + q) % 3)), None, COUVERTURE, graine=i + 13 * q, epais=0.13, fleche=0.010)
    return m


# ----------------------------------------------------------------------------- mandibule et poche
_fond = courbe([(-0.02, 0.0), (0.05, 0.030), (0.11, 0.068), (0.217, 0.120), (0.313, 0.170), (0.40, 0.168), (0.478, 0.146), (0.56, 0.066), (0.615, 0.012)])
_bord = courbe([(-0.02, 0.046), (0.05, 0.050), (0.15, 0.044), (0.30, 0.036), (0.45, 0.027), (0.56, 0.020), (0.62, 0.012)])
SP = [-0.015, 0.045, 0.110, 0.175, 0.245, 0.320, 0.395, 0.465, 0.530, 0.585, 0.618]
NP = 9
COUTURE = -0.004


def poche():
    """Sac de peau nue cousu sous les branches de la mandibule : facettes tendues, plis qui descendent."""
    g = Maille()

    def tour(i, s, dedans):
        d, w, l = float(_fond(s)), float(_bord(s)), []
        for j in range(NP):
            a = math.pi * j / (NP - 1)
            pli = 0.0 if dedans or j in (0, NP - 1) else 0.017 * d / 0.17 * (1 if (i + j) % 2 else -1)
            q = math.sin(a)
            x = w * (math.cos(a) * (1.0 + 0.45 * q * min(1.0, d / 0.10)))
            e = 0.004 if dedans else 0.0
            l.append(bec_(s + 0.10 * d * q, COUTURE - (d + pli - e) * q ** 0.85, x * (1 - e * 8)))
        return l
    ext = [[g.vert(p, CHAIR) for p in tour(i, s, False)] for i, s in enumerate(SP)]
    int_ = [[g.vert(p, SANG) for p in tour(i, s, True)] for i, s in enumerate(SP)]

    def f(ids, c):
        ce = sum((g.v[k] for k in ids), Vector((0, 0, 0))) / 3
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.24 * _alea(Vector((abs(ce.x), ce.y, ce.z)), 5))) for x in c[:3])
        g.face(ids, DUR)
    for i in range(len(SP) - 1):
        for j in range(NP - 1):
            haut = min(j, NP - 2 - j)
            c = mix(mix(ROSE_C, CHAIR, 0.30 + 0.22 * haut), OCRE, 0.65 * pas(0.16, 0.02, SP[i]) * (1.0 if haut == 0 else 0.45))
            c = mix(c, SANG, 0.30 * pas(0.05, -0.02, SP[i]))
            for S, sens, k in ((ext, 1, c), (int_, -1, mix(SANG, SUIE, 0.25))):
                p, q, r, t = S[i][j], S[i + 1][j], S[i + 1][j + 1], S[i][j + 1]
                for tri in (((p, q, r), (p, r, t)) if (i + j) % 2 else ((p, q, t), (q, r, t))):
                    f(tri[::sens], k)
    return g


def machoire():
    """Les deux branches ocre, minces et souples, réunies à la pointe."""
    g = Geo()
    c = lambda t, j, p: mix(OCRE, OCRE_S, 0.15 if j in (0, 1) else 0.50)
    for s in (1, -1):
        g.add(boudin([bec_(-0.020, 0.000, 0.0470 * s) + (0.0050,), bec_(0.050, -0.002, 0.0500 * s) + (0.0100,), bec_(0.150, -0.002, 0.0430 * s) + (0.0100,), bec_(0.300, -0.002, 0.0350 * s) + (0.0095,), bec_(0.450, -0.002, 0.0260 * s) + (0.0090,),
                      bec_(0.560, -0.002, 0.0180 * s) + (0.0090,), bec_(0.620, -0.003, 0.0080 * s) + (0.0085,), bec_(0.644, -0.004, 0.0) + (0.0010,)], c, n=6, plat=0.75, axe=(0, 0, 1), nuance=0.06))
    return g


def yeux():
    return oeil_rond(0.0165, srgb("#a59a72"), srgb("#4d4534"), mix(OCRE_S, SUIE, 0.55), pupille=0.55)


# ----------------------------------------------------------------------------- pattes
def palme():
    """Trois longs doigts tendus de peau, un pouce derrière."""
    cx, cy, h = CHEVILLE
    peau = lambda t, j, p: mix(PATTE, PATTE_S, (0.05 if j in (0, 1) else 0.42) + 0.16 * (int(t * 9) % 2))
    doigts = ((2, 0.190, 0.0150), (40, 0.170, 0.0140), (-38, 0.170, 0.0140), (168, 0.055, 0.0125))
    g = pied(cx, cy, h, peau, GRIFFE, srgb("#6a5752"), k=1.0, doigts=doigts, griffe_=0.026)
    m = Maille()
    o = np.array((cx, cy + 0.004, 0))
    d = lambda a, L: o + np.array((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)) * L
    for a, b, La, Lb in ((-38, 2, 0.170, 0.190), (2, 40, 0.190, 0.170)):
        # la peau creuse entre deux doigts, son bord en arc
        haut = [d(0.5 * (a + b), 0.010) + (0, 0, 0.024), d(a, 0.55 * La) + (0, 0, 0.020), d(0.5 * (a + b), 0.55 * La) + (0, 0, 0.013), d(b, 0.55 * Lb) + (0, 0, 0.020), d(a, 0.98 * La) + (0, 0, 0.016), d(0.5 * (a + b), 0.88 * La) + (0, 0, 0.009), d(b, 0.98 * Lb) + (0, 0, 0.016)]
        H = [m.vert(tuple(p), PATTE) for p in haut]
        B = [m.vert(tuple(p - np.array((0, 0, 0.005))), PATTE_S) for p in haut]
        for q, tri in enumerate([(0, 2, 1), (0, 3, 2), (1, 2, 5), (1, 5, 4), (2, 3, 5), (3, 6, 5)]):
            m.fc[len(m.f)] = mix(PATTE, PATTE_S, 0.25 + 0.14 * (q % 3))
            m.face(tuple(H[k] for k in tri), DUR)
            m.fc[len(m.f)] = PATTE_S
            m.face(tuple(B[k] for k in tri[::-1]), DUR)
        for i, j in ((4, 5), (5, 6)):
            for tri in ((H[i], H[j], B[j]), (H[i], B[j], B[i])):
                m.fc[len(m.f)] = PATTE_S
                m.face(tri, DUR)
    g.add(m)
    return g


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.006, -0.065, 0.385), 0.098), ((x, -0.098, 0.300), 0.074), ((x + 0.004, -0.122, 0.230), 0.042)], k=0, sx=0.88)
    haut = taille(u, 34, 0.0080, blanc, nuance=0.12)
    c = lambda t, j, p: mix(PATTE, PATTE_S, (0.0 if j in (0, 1, 6) else 0.42) + 0.20 * (int(t * 15) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.004, -0.120, 0.250, 0.0230), (GENOU[0], GENOU[1], GENOU[2], 0.0290), (0.101, -0.113, 0.165, 0.0215), (0.100, -0.088, 0.110, 0.0200), (0.100, -0.063, 0.055, 0.0250)], 3), c, n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, palme()


# ----------------------------------------------------------------------------- queue
def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.200, 0.345), 0.082), ((0, -0.300, 0.265), 0.060), ((0, -0.390, 0.185), 0.030)], k=0, sx=1.10)
    segs[0].add(taille(v, 30, 0.0080, blanc, nuance=0.12))
    eventail(segs, (-0.280, 0.275), (-0.500, 0.062), 0.080, 0.092, lambda u, i: (mix(IVOIRE, CREME, 0.3 + 0.4 * (i % 2)), mix(IVOIRE, OMBRE, 0.35 + 0.25 * (i % 2))),
             lambda dessus, i: mix(IVOIRE, CREME, 0.5 + 0.3 * (i % 2)) if dessus else mix(IVOIRE, OMBRE, 0.45), n=8, k=1.0, creux=0.010, tombe=0.020)
    return segs


# ----------------------------------------------------------------------------- ailes
def ailes():
    """Longues ailes de planeur : couvertures blanches en nappe, rémiges noires."""
    noir = lambda a, b: (lambda t, i: mix(SUIE, CHARBON, a + b * (i % 2)))
    clair = lambda a, b: (lambda t, i: mix(OMBRE, CREME, a + b * (i % 2)))
    T = lambda x, y, z, *r: (0.125 + (x - 0.092) * 1.11, 0.125 + (y - 0.150) * 1.05, 0.680 + (z - 0.925) * 1.0) + tuple(k * 1.12 for k in r)
    S = Bouclier(0.86, biais=0.66, cran=0.014, rangs=((0.32, 0.63), (0.18, 0.54), (0.06, 0.39)))
    bras_ = [T(0.066, 0.150, 0.905, 0.034), AILE + (0.056,), T(0.165, 0.137, 0.935, 0.050), T(0.255, 0.117, 0.960, 0.045), T(0.350, 0.145, 1.035, 0.042), MAIN + (0.046,), T(0.462, 0.175, 1.068, 0.020)]
    main_ = [T(0.396, 0.171, 1.060, 0.028), MAIN + (0.046,), T(0.545, 0.140, 1.025, 0.033), T(0.628, 0.110, 0.950, 0.018), T(0.700, 0.075, 0.865, 0.001)]
    sec = [T(0.150, -0.085, 0.590), T(0.255, -0.095, 0.560), T(0.355, -0.100, 0.540), T(0.445, -0.100, 0.530)]
    pri = [T(0.545, -0.135, 0.425), T(0.655, -0.165, 0.360), T(0.770, -0.190, 0.318), T(0.880, -0.205, 0.312), T(0.965, -0.205, 0.345), T(1.020, -0.198, 0.415), T(1.045, -0.180, 0.510), T(1.030, -0.140, 0.625)]
    B, M = aile(bras_, main_, sec, pri, (0.120, 0.090, 0.130),
                dict(sec=noir(0.10, 0.45), pri=noir(0.0, 0.40), dessus=noir(0.15, 0.40), peau=lambda t, j, p: mix(IVOIRE, OMBRE, 0.22 if j in (0, 1, 7) else 0.12)),
                [(0.62, 0.44, clair(0.45, 0.25), clair(0.40, 0.25), 1), (0.36, 0.26, clair(0.65, 0.25), clair(0.60, 0.25), 1), (0.70, 0.42, clair(0.70, 0.20), clair(0.65, 0.20), -1)],
                [T(0.535, -0.100, 0.505), T(0.605, -0.110, 0.510), T(0.670, -0.108, 0.540)], k=1.15, profil=DOIGT, charniere=(3, 40), pli=S)
    teint = lambda q, h: mix(mix(IVOIRE, OMBRE, 0.35 + 0.30 * pas(0.25, 0.0, q)), CREME, (0.25 + 0.65 * h) * pas(-0.1, 0.35, q))
    nappe(B, [q[:3] for q in bras_[1:6]], sec, 0.056, [(-0.07, -0.25), (-0.09, 0.45), (0.02, 1.20), (0.22, 1.40), (0.46, 1.20), (0.70, 1.00)], 6, 1, teint, feston=0.13, pli=(S, 4.0, (0.03, 0.06, 0.14, 0.28, 0.42, 0.54)))
    nappe(M, [q[:3] for q in main_[1:4]], pri[:5], 0.046, [(-0.06, -0.25), (-0.08, 0.45), (0.04, 1.25), (0.28, 1.30), (0.62, 1.00)], 5, 60, teint, feston=0.12, pli=(S, 2.6, (0.10, 0.14, 0.22, 0.34, 0.48)))
    return B, M


def dos():
    """Scapulaires : de larges plumes claires en tuiles sur la racine des ailes."""
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.110, 0.752), (0.058, 0.100, 0.738), (-0.058, 0.100, 0.738), (0.104, 0.085, 0.704), (-0.104, 0.085, 0.704),
                                   (0.030, 0.000, 0.700), (-0.030, 0.000, 0.700), (0.080, -0.015, 0.672), (-0.080, -0.015, 0.672), (0.000, -0.090, 0.640), (0.050, -0.105, 0.612), (-0.050, -0.105, 0.612)]):
        plume(g, (x, y, z), (x * 1.12, y - 0.175, z - 0.110), 0.118, (0.6 * x / 0.10, -0.50, 0.86), mix(IVOIRE, CREME, 0.30 + 0.45 * (i % 2)), None, COUVERTURE, graine=i, epais=0.08)
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=5)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.120, 0.230, 0.560)), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", machoire(), MACHOIRE, None), ("Poche1", poche(), bec_(0.330, COUTURE), "Jaw")])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("arriere"):
        h, b, p = arriere()
        x = HANCHE[0]
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.060, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        b, m = ailes()
        r = lambda p: (-p[0], p[1], p[2])
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", b, AILE, None), ("Main_L", m, MAIN, "Aile_L"),
                             ("Aile_R", b.mirrored(), r(AILE), None), ("Main_R", m.mirrored(), r(MAIN), "Aile_R")])
    for p in a.pieces:
        p.scaled(ECHELLE)
    return a


def pieces():
    return animal().pieces
