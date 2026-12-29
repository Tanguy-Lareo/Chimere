"""Chouette effraie : modèle définitif, d'après l'artwork 12 (en haut au milieu). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (610 px par mètre) : crâne 0,60 m, disque facial de 0,405 à 0,575 centré sur z 0,490, yeux à 0,507,
pointe du bec à 0,425. Le masque est creusé dans une tête aplatie devant, puis ourlé d'un bourrelet roux en cœur.
"""
from atelier import *
from oiseau import *
from mathutils import Vector
from oiseau import _hasard, _sur

A = "effraie"

DORE = srgb("#a8743f")
OCRE = srgb("#c0915c")
ROUILLE = srgb("#8a5a31")
TACHE = srgb("#5f473a")       # taches gris brun du dos
BLANC = srgb("#c9c0b8")
CREME = srgb("#b9a695")
OMBRE = srgb("#92806f")
MASQUE = srgb("#d3ccc6")
LARME = srgb("#6e4529")       # ombre rousse au coin de l'œil
GLOBE = srgb("#080707")
VOILE = srgb("#2b2a30")
REFLET = srgb("#74797f")
OURLET = srgb("#94602f")
BEC = srgb("#b08f84")
TARSE = srgb("#aa8763")
PIED = srgb("#8a6343")
GRIFFE = srgb("#1d191a")

HANCHE, GENOU, CHEVILLE = (0.058, -0.012, 0.222), (0.063, -0.080, 0.110), (0.065, 0.004, 0.026)
COU, TETE, QUEUE, CORPS = (0, 0.062, 0.375), (0, 0.095, 0.430), (0, -0.120, 0.185), (0, 0, 0.29)
MACHOIRE = (0, 0.186, 0.446)
Q2, Q3 = (0, -0.165, 0.158), (0, -0.205, 0.130)
DOS = (0, -0.005, 0.375)
AILE, MAIN = (0.066, 0.035, 0.385), (0.272, 0.058, 0.480)
OEIL = (0.0345, 0.1800, 0.5060)
OREILLE = (0.070, 0.110, 0.560)
ZC = 0.490                    # centre du masque
COEUR = [(0.000, -0.080), (0.032, -0.073), (0.062, -0.052), (0.081, -0.014), (0.084, 0.026), (0.071, 0.060), (0.045, 0.077), (0.020, 0.074), (0.000, 0.058)]


def ligne(z):
    """Limite entre le dos doré (derrière) et le ventre blanc (devant)."""
    return float(courbe([(0.12, -0.115), (0.18, -0.070), (0.25, 0.000), (0.34, 0.058), (0.42, 0.095), (0.50, 0.150)])(z))


def dore(p):
    """Un ton par plume : or, ocre, rouille, et une tache sombre de temps en temps."""
    h = _hasard(p)
    c = mix(DORE, OCRE, 0.5 + 0.5 * ondule(p, 1, 0.6))
    if h < 0.24:
        return mix(c, TACHE, 0.75)
    return mix(c, ROUILLE, 0.6) if h > 0.80 else c


def ventre(p):
    c = mix(BLANC, CREME, 0.35 + 0.35 * ondule(p, 2, 0.6))
    return mix(c, OMBRE, 0.35 * pas(0.24, 0.16, p.z))


def robe(p):
    d = pas(0.012, -0.012, p.y - ligne(p.z) + 0.012 * ondule(p, 3, 0.5))
    if 0 < d < 1:
        return mix(OCRE, CREME, 0.5)
    return dore(p) if d else ventre(p)


def tronc():
    v = Volume()
    v.chain([((0, 0.075, 0.375), 0.090), ((0, 0.025, 0.300), 0.096), ((0, -0.050, 0.230), 0.076), ((0, -0.125, 0.180), 0.044)], k=0, sx=0.98)
    v.ell((0.052, 0.035, 0.350), (0.042, 0.066, 0.058), k=0.03)
    v.chain([((0, 0.030, 0.400), 0.060), ((0, -0.040, 0.310), 0.058), ((0, -0.120, 0.205), 0.036)], k=0.04)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.070, 0.385), 0.088), ((0, 0.092, 0.430), 0.084), ((0, 0.108, 0.470), 0.082)], k=0)
    return v


def crane():
    v = Volume()
    v.ell((0, 0.105, 0.500), (0.097, 0.088, 0.099), k=0)
    v.ell((0, 0.145, ZC + 0.002), (0.095, 0.056, 0.096), k=0.02)
    v.cut_ell((0.040, 0.236, ZC + 0.004), (0.052, 0.056, 0.080), k=0.006)      # deux joues creuses, une arête au milieu
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.02)
    return _tout


def corps():
    v = tronc()
    m = fini(v, 320, 0.008, lambda p, n: mix(robe(p), OMBRE, 0.25), doux=0.7, regul=0.0, nuance=0.10)
    r = plumage(lambda p, n: 1.0 if p.z < 0.405 else 0.0, 0.082, 0.056, lambda p: (0.1 * p.x / 0.08, -0.65 - 0.5 * pas(0.06, -0.04, p.y), -1.0), robe, k=0.80, ecart=0.26, leve=0.015, desordre=0.05, pas=(0.44, 0.76))
    m.add(meches(v, r, nuage(v, 0.008), 3, ensemble()))
    # mouchetures du poitrail
    r = plumage(lambda p, n: 1.0 if p.y > ligne(p.z) + 0.03 and 0.20 < p.z < 0.345 else 0.0, 0.0095, 0.0060, lambda p: (0, -0.8, -1.0), lambda p: mix(TACHE, CREME, 0.25), k=0.9, ecart=0.2, leve=0.10, pas=(4.6, 5.6), desordre=0.5, enfonce=-0.007)
    m.add(meches(v, r, nuage(v, 0.008), 8, ensemble()))
    return m


def cou():
    v = encolure()
    m = fini(v, 200, 0.007, lambda p, n: mix(robe(p), OMBRE, 0.2), doux=0.7, regul=0.0, nuance=0.10)
    r = plumage(lambda p, n: 1.0 if p.z < 0.485 and (p.z < 0.396 or p.y < 0.125) else 0.0, 0.064, 0.044, lambda p: (0.1 * p.x / 0.08, -0.75, -1.0), robe, k=0.80, ecart=0.28, leve=0.04, desordre=0.06, pas=(0.44, 0.74))
    m.add(meches(v, r, nuage(v, 0.007), 4, ensemble()))
    return m


def contour(n=26):
    """Le cœur du masque, côté gauche, du menton à l'échancrure du front : points (x, z)."""
    P = lisse([(x, z) for x, z in COEUR], 4)
    return [tuple(_sur([(a, b, 0) for a, b in P], i / n))[:2] for i in range(n + 1)]


def _bord():
    q = contour(40)
    return [(math.atan2(x, -z), math.hypot(x, z)) for x, z in q]


_rayons = _bord()
_rayon = courbe([(a, r) for a, r in sorted(_rayons)])


def masque(p):
    """Positif dans le cœur du visage."""
    if p.y < 0.120:
        return -0.05
    x, z = abs(p.x), p.z - ZC
    return float(_rayon(math.atan2(x, -z))) - math.hypot(x, z)


def larme(p):
    """Positif dans le cerne roux de l'œil."""
    if p.y < 0.120:
        return -0.05
    return 0.0184 - math.hypot(abs(p.x) - OEIL[0] + 0.0014, p.z - OEIL[2] + 0.0008)


def tete():
    v = crane()

    def face(p, n):
        if masque(p) <= 0:
            return robe(p) if p.z < 0.47 else dore(p)
        x, z = abs(p.x), p.z - ZC
        c = mix(MASQUE, CREME, 0.30 + 0.35 * ondule(p, 4, 0.5))
        if larme(p) > 0:
            return mix(LARME, TACHE, 0.35)
        sourcil = math.hypot((x - 0.043) / 0.030, (p.z - 0.519) / 0.013)       # ombre au-dessus de l'œil : le regard se ferme
        c = mix(c, mix(OMBRE, TACHE, 0.45), 0.75 * pas(1.25, 0.6, sourcil))
        return mix(c, OMBRE, 0.30 * pas(0.050, 0.075, math.hypot(x, z)))
    m = fini(v, 640, 0.0035, face, doux=0.4, nuance=0.10, regul=0.05, limites=[(masque, 0.10, 0.010), (larme, 0.10, 0.006)])
    # ourlet : bourrelet roux piqué de sombre, posé sur le bord du cœur
    for s in (1, -1):
        pts = []
        q = contour(26)
        for x, z in [(-0.006, q[0][1] + 0.0008)] + q:       # les deux moitiés se croisent au menton
            pts.append(tuple(_devant(v, s * x, ZC + z)) + (0.0052,))
        m.add(boudin(pts, lambda t, j, p: mix(OURLET, TACHE, 0.55 if _hasard(p) < 0.25 else 0.0) if j != 1 else mix(OURLET, OCRE, 0.7), n=5, axe=(0, 1, 0), mat=POIL, nuance=0.14))
        # larme rousse, du coin de l'œil à la racine du bec : trop fine pour les facettes du masque, posée dessus
        pts = [tuple(_devant(v, s * x, z) + np.array((0, 0.0030, 0))) + (r,) for x, z, r in ((0.0270, 0.4970, 0.0052), (0.0225, 0.4860, 0.0060), (0.0175, 0.4740, 0.0052), (0.0120, 0.4620, 0.0030), (0.0085, 0.4540, 0.0008))]
        m.add(boudin(pts, lambda t, j, p: mix(mix(LARME, TACHE, 0.30), CREME, 0.15 + 0.60 * t), n=6, plat=0.30, axe=(1, 0, 0), mat=POIL, nuance=0.08))
    # arête blanche du front au bec, puis le bec, étroit et plongeant
    m.add(boudin([(0, 0.186, 0.548, 0.0030), (0, 0.197, 0.524, 0.0062), (0, 0.202, 0.497, 0.0070), (0, 0.206, 0.472, 0.0062), (0, 0.206, 0.458, 0.0025)], lambda t, j, p: mix(MASQUE, CREME, 0.10 if j in (0, 4) else 0.45), section=[(1.0, 0.0), (0.0, 1.5), (-0.9, 1.7), (-0.9, -1.7), (0.0, -1.5)], axe=(0, 1, 0), mat=POIL, nuance=0.08))
    m.add(boudin(lisse([(0, 0.196, 0.474, 0.0060), (0, 0.205, 0.461, 0.0088), (0, 0.209, 0.446, 0.0078), (0, 0.2065, 0.432, 0.0046), (0, 0.200, 0.420, 0.0005)], 2), lambda t, j, p: mix(BEC, GRIFFE, 0.10 + 0.45 * pas(0.6, 1.0, t)), n=6, plat=0.95, axe=(0, 1, 0), nuance=0.06))
    r = plumage(lambda p, n: 1.0 if masque(p) < -0.012 and p.y < 0.110 and 0.455 < p.z < 0.560 else 0.0, 0.044, 0.042, lambda p: (0.4 * p.x / 0.09, -1.0, -0.85), lambda p: dore(p) if p.y < ligne(p.z) else mix(OCRE, CREME, 0.5), k=0.85, ecart=0.24, leve=0.0, enfonce=0.010, courbure=0.07, desordre=0.04, pas=(0.42, 0.70))
    m.add(meches(v, r, nuage(v, 0.005), 5, ensemble()))
    return m


def _devant(v, x, z):
    """Point de la surface vu de face en (x, z)."""
    y = 0.26
    for _ in range(40):
        d = float(v.d(np.array([[x, y, z]]))[0])
        if d < 0.0004:
            break
        y -= max(0.0006, d * 0.8)
        if y < 0.10:
            break
    return np.array((x, y, z))


def bouche():
    v = Volume()
    v.chain([((0.002, 0.170, 0.440), 0.0085), ((0, 0.180, 0.439), 0.0055)], k=0)
    v.tranche(lambda p: 0.4465 - p[..., 2], k=0.002)
    m = fini(v, 60, 0.0022, lambda p, n: mix(NOIR, srgb("#6a3238"), 0.6) if n.z > 0.8 else mix(MASQUE, CREME, 0.5), doux=0.4, nuance=0.08)
    m.add(boudin([(0, 0.190, 0.4480, 0.0034), (0, 0.2005, 0.4455, 0.0027), (0, 0.2050, 0.4390, 0.0005)], lambda t, j, p: mix(BEC, GRIFFE, 0.25), n=5, axe=(1, 0, 0), nuance=0.06))
    return m


def yeux():
    """Globe noir et nu, bombé, sans iris visible : un éclat du ciel en haut, rien d'autre."""
    R, n, g = 0.0180, 14, Geo()
    rangs = []
    for a in (0.30, 0.62, 0.95, 1.30, 1.75):
        r, x = R * math.sin(a), R * math.cos(a) - 0.0105
        rangs.append([g.vert((x, r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n)), GLOBE) for k in range(n)])
    c = g.vert((R - 0.0105, 0, 0), GLOBE)

    def f(ids, i, k):
        haut = math.sin(2 * math.pi * (k + 0.5) / n)
        g.fc[len(g.f)] = REFLET if i == 1 and k == 3 else mix(GLOBE, VOILE, 0.10 + 0.35 * max(0.0, haut) * (i >= 1)) if i < 3 else mix(GLOBE, LARME, 0.35)
        g.face(ids, DUR)
    for k in range(n):
        m = (k + 1) % n
        f((c, rangs[0][k], rangs[0][m]), 0, k)
        for i, (p, q) in enumerate(zip(rangs, rangs[1:])):
            f((p[k], q[k], q[m]), i + 1, k)
            f((p[k], q[m], p[m]), i + 1, k)
    return g


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, 0.000, 0.215), 0.046), ((x, -0.040, 0.160), 0.034), ((x + 0.004, -0.070, 0.122), 0.021)], k=0)
    col = lambda p: mix(BLANC, CREME, 0.30 + 0.4 * ondule(p, 4, 0.5))
    haut = fini(u, 90, 0.006, lambda p, n: mix(col(p), OMBRE, 0.35), doux=0.5, regul=0.0, nuance=0.10)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.112 < p.z < 0.258 else 0.0, 0.060, 0.038, lambda p: (0.10 * (p.x - x) / 0.05, -0.42, -1.0), col, k=0.74, ecart=0.22, leve=0.05, pas=(0.42, 0.72)), nuage(u, 0.006), 6))
    c = lambda t, j, p: mix(TARSE, PIED, (0.05 if j in (0, 1, 6) else 0.45) + 0.20 * (int(t * 9) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.002, -0.066, 0.140, 0.0140), GENOU + (0.0155,), (0.0642, -0.050, 0.081, 0.0115), (0.065, -0.018, 0.048, 0.0108), (0.065, 0.002, 0.026, 0.0125)], 2), c, n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, pied(0.065, CHEVILLE[1], CHEVILLE[2], lambda t, j, p: mix(PIED, TARSE, 0.35 if j in (0, 1) else 0.0), GRIFFE, srgb("#5a5052"), k=0.72, doigts=((2, 0.086, 0.0140), (42, 0.074, 0.0130), (-40, 0.074, 0.0130), (177, 0.056, 0.0135)), griffe_=0.052)


def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.100, 0.200), 0.042), ((0, -0.160, 0.162), 0.033), ((0, -0.205, 0.132), 0.020)], k=0, sx=1.1)
    segs[0].add(fini(v, 60, 0.006, lambda p, n: mix(OCRE, OMBRE, 0.5), doux=0.5, nuance=0.10))
    segs[0].add(meches(v, plumage(lambda p, n: 1.0, 0.066, 0.046, lambda p: (0.3 * p.x / 0.05, -1.0, -0.62), lambda p: dore(p) if p.z > 0.165 - 0.6 * (-0.16 - p.y) else mix(CREME, OMBRE, 0.4), k=0.75, ecart=0.25), nuage(v, 0.006), 2))
    eventail(segs, (-0.150, 0.178), (-0.325, 0.072), 0.088, 0.048, lambda u, i: (mix(OCRE, CREME, 0.25), mix(OMBRE, CREME, 0.70)), lambda dessus, i: mix(DORE, OCRE, 0.3 + 0.5 * (i % 2)) if dessus else mix(OMBRE, CREME, 0.6),
             n=10, k=0.72, creux=0.018, tombe=0.050, barre=(mix(DORE, TACHE, 0.45), mix(OMBRE, TACHE, 0.15)))
    return segs


def ailes():
    pale = lambda q, e: (lambda t, i: mix(OMBRE, CREME, q + e * (i % 2)))

    def dessus(q):
        def f(t, i):
            h = _hasard(Vector((t + q, i * 0.37, q * 3.1)))
            return mix(DORE, TACHE, 0.72) if h < 0.26 else mix(DORE, OCRE, h)
        return f
    return aile(
        [(0.050, 0.035, 0.372, 0.021), AILE + (0.031,), (0.120, 0.026, 0.394, 0.033), (0.175, 0.014, 0.412, 0.030), (0.228, 0.036, 0.454, 0.028), MAIN + (0.029,), (0.294, 0.058, 0.476, 0.013)],
        [(0.250, 0.056, 0.470, 0.018), MAIN + (0.030,), (0.352, 0.036, 0.446, 0.022), (0.402, 0.015, 0.398, 0.012), (0.452, -0.010, 0.335, 0.001)],
        [(0.102, -0.088, 0.190), (0.175, -0.094, 0.170), (0.242, -0.097, 0.160), (0.296, -0.099, 0.158)],
        [(0.345, -0.108, 0.150), (0.394, -0.124, 0.126), (0.444, -0.142, 0.106), (0.492, -0.156, 0.096), (0.538, -0.162, 0.098), (0.572, -0.158, 0.122), (0.590, -0.142, 0.168), (0.584, -0.110, 0.236)],
        (0.066, 0.060, 0.064),
        dict(sec=pale(0.40, 0.25), pri=pale(0.55, 0.25), dessus=lambda t, i: mix(CREME, OCRE, 0.35 + 0.35 * (i % 2)), barre=(mix(OMBRE, TACHE, 0.12), mix(DORE, TACHE, 0.50)),
             peau=lambda t, j, p: mix(OCRE, DORE, 0.5) if j in (0, 1, 2, 7) else mix(CREME, OMBRE, 0.25)),
        [(0.60, 0.50, pale(0.45, 0.25), pale(0.60, 0.25), 1), (0.42, 0.33, pale(0.60, 0.25), pale(0.72, 0.2), 1), (0.25, 0.20, pale(0.75, 0.2), pale(0.85, 0.15), 1),
         (0.62, 0.54, dessus(0.1), dessus(0.7), -1), (0.42, 0.37, dessus(1.3), dessus(1.9), -1), (0.24, 0.22, dessus(2.3), dessus(2.9), -1)],
        [(0.342, -0.106, 0.172), (0.392, -0.112, 0.176), (0.438, -0.112, 0.196)], k=0.72, profil=BARREE, alule=((0.340, 0.050, 0.462), (0.470, -0.010, 0.345), mix(DORE, OCRE, 0.4)), pli=Bouclier(0.42))


def dos():
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.020, 0.438), (0.038, 0.016, 0.424), (-0.038, 0.016, 0.424), (0.064, 0.010, 0.402), (-0.064, 0.010, 0.402),
                                   (0.021, -0.040, 0.378), (-0.021, -0.040, 0.378), (0.053, -0.048, 0.356), (-0.053, -0.048, 0.356)]):
        c = mix(DORE, TACHE, 0.65) if i in (1, 4, 6) else mix(DORE, OCRE, 0.2 + 0.5 * (i % 2))
        plume(g, (x, y, z), (x * 1.15, y - 0.090, z - 0.082), 0.060, (0.6 * x / 0.064, -0.62, 0.75), c, None, COUVERTURE, graine=i, epais=0.09)
    return g


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=72, roll=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.072, 0.080, 0.310)), ("Anchor_arriere_L", HANCHE)])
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
        x = HANCHE[0]      # les articulations restent dans le plan de la hanche
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.022, 0.0), "Foot")])
    if veut("queue"):
        s1, s2, s3 = queue()
        a.piece("queue", QUEUE, [("Seg1", s1, QUEUE, None), ("Seg2", s2, Q2, "Seg1"), ("Seg3", s3, Q3, "Seg2")])
    if veut("dos"):
        b, m = ailes()
        r = lambda p: (-p[0], p[1], p[2])
        a.piece("dos", DOS, [("Dos", dos(), DOS, None), ("Aile_L", b, AILE, None), ("Main_L", m, MAIN, "Aile_L"),
                             ("Aile_R", b.mirrored(), r(AILE), None), ("Main_R", m.mirrored(), r(MAIN), "Aile_R")])
    return a


def pieces():
    return animal().pieces
