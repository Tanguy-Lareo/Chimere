"""Flamant : modèle définitif, d'après l'artwork 16 (en haut au milieu). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (326 px d'origine par mètre, presque de profil) : crâne 1,30 m, œil 1,23, dos 1,02, ventre 0,67, talon 0,43.
Un petit corps sur des échasses, un cou en S fait de huit os (ancres « Vert » : le jeu le déplie), un bec coudé à la pointe noire.
Le rose est celui de la vase et du sel, pas celui des bonbons : terreux dans l'ombre, sanguin sous l'aile.
"""
from atelier import *
from oiseau import *

A = "flamant"

ROSE = srgb("#c07d6f")
ROSE_C = srgb("#d39d90")
OMBRE = srgb("#8c5344")
TERRE = srgb("#7a4a3d")
CORAIL = srgb("#b5503a")
BRIQUE = srgb("#87382a")
SUIE = srgb("#1f1b1e")
CHARBON = srgb("#3a3335")
OS = srgb("#c3ada0")
OS_S = srgb("#957d70")
PATTE = srgb("#b56a5e")
PATTE_S = srgb("#7e423b")
GRIFFE = srgb("#241f20")

HANCHE, GENOU, CHEVILLE = (0.046, 0.000, 0.745), (0.050, -0.072, 0.428), (0.050, -0.040, 0.046)
COU, TETE, QUEUE, CORPS = (0, 0.150, 0.805), (0, 0.268, 1.243), (0, -0.215, 0.790), (0, 0, 0.84)
VERT = [(0, 0.270, 0.768), (0, 0.345, 0.830), (0, 0.342, 0.912), (0, 0.290, 0.985), (0, 0.218, 1.060), (0, 0.182, 1.145), (0, 0.206, 1.213)]
MACHOIRE = (0, 0.352, 1.180)
Q2, Q3 = (0, -0.290, 0.730), (0, -0.360, 0.670)
DOS = (0, 0.060, 0.950)
AILE, MAIN = (0.080, 0.125, 0.900), (0.391, 0.150, 1.050)
OEIL = (0.0405, 0.3540, 1.2350)
OREILLE = (0.036, 0.300, 1.240)


def rose(p, n=None):
    """Rose sali : le dessus prend la lumière, le dessous tire vers la terre."""
    c = mix(ROSE, ROSE_C, 0.42 + 0.40 * ondule(p, 2, 1.6))
    if n is not None:
        c = mix(c, OMBRE, 0.78 * pas(0.10, -0.75, n.z))
    return c


# ----------------------------------------------------------------------------- volumes
def tronc():
    v = Volume()
    v.chain([((0, 0.135, 0.845), 0.100), ((0, 0.030, 0.842), 0.140), ((0, -0.110, 0.825), 0.112), ((0, -0.230, 0.780), 0.062)], k=0, sx=0.84)
    v.ell((0.060, 0.090, 0.850), (0.050, 0.100, 0.090), k=0.05)                      # épaule
    v.chain([((0, 0.090, 0.915), 0.075), ((0, -0.030, 0.915), 0.080), ((0, -0.200, 0.830), 0.050)], k=0.05)
    return v


def encolure():
    v = Volume()
    r = [0.0630, 0.0530, 0.0425, 0.0405, 0.0365, 0.0340, 0.0345]
    v.chain([((0, 0.090, 0.835), 0.090), ((0, 0.165, 0.802), 0.074)] + list(zip(VERT, r)) + [(TETE, 0.0390)], k=0.012, sx=0.94)
    return v


def crane():
    v = Volume()
    v.chain([((0, 0.235, 1.234), 0.0380), ((0, 0.285, 1.243), 0.0440)], k=0, sx=0.92)
    v.ell((0, 0.318, 1.241), (0.0420, 0.069, 0.0540), k=0.02, pitch=-28)
    v.chain([((0, 0.320, 1.205), 0.036), ((0, 0.352, 1.188), 0.031)], k=0.02, sx=0.92)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.015)
    return _tout


def corps():
    v = tronc()
    m = taille(v, 80, 0.0095, rose, nuance=0.10, compact=0.20)
    # flancs et culotte : larges plumes pâles couchées vers l'arrière
    r = plumage(lambda p, n: 1.0 if p.y < 0.17 - 0.09 * pas(0.88, 0.94, p.z) else 0.0, 0.120, 0.082, lambda p: (0, -1.0, -0.35 - 0.6 * pas(0.10, -0.10, p.y)), lambda p: mix(rose(p), ROSE_C, 0.40), k=0.84, ecart=0.20, leve=0.0, desordre=0.05, pas=(0.50, 0.82), colle=1.0, enfonce=0.008)
    m.add(meches(v, r, nuage(v, 0.011), 3, ensemble()))
    return m


def cou():
    return taille(encolure(), 120, 0.0065, rose, nuance=0.13, compact=0.12)


# ----------------------------------------------------------------------------- tête et bec coudé
def tete():
    v = crane()

    def face(p, n):
        c = rose(p, n)
        # l'orbite s'assombrit, sourcil d'ombre vers la nuque
        return mix(c, BRIQUE, 0.55 * pas(0.030, 0.012, math.hypot(p.y - OEIL[1] + 0.008, p.z - OEIL[2] - 0.004)))
    m = taille(v, 66, 0.0045, face, nuance=0.12, compact=0.15, doux=0.4)

    def corne(t, j, p):
        if p.z < 1.128 - 0.012 * (j in (2, 5)):
            return mix(SUIE, CHARBON, 0.55 if j in (0, 6) else 0.10)
        c = mix(OS, OS_S, 0.10 if j in (0, 6) else 0.45)
        return mix(c, mix(ROSE_C, CORAIL, 0.25), pas(1.200, 1.150, p.z))
    m.add(lame([(0.350, 1.262, 0.330, 1.196, 0.0300), (0.385, 1.234, 0.356, 1.186, 0.0245), (0.408, 1.200, 0.386, 1.172, 0.0200), (0.430, 1.168, 0.408, 1.152, 0.0180), (0.445, 1.128, 0.420, 1.124, 0.0170), (0.441, 1.084, 0.417, 1.088, 0.0150), (0.424, 1.042, 0.404, 1.052, 0.0110), (0.400, 1.014, 0.392, 1.026, 0.0050), (0.392, 1.010, 0.390, 1.014, 0.0010)], corne))
    for s in (1, -1):
        m.add(boudin([(0.0165 * s, 0.392, 1.1895, 0.0004), (0.0180 * s, 0.402, 1.1840, 0.0036), (0.0165 * s, 0.416, 1.1720, 0.0004)], lambda t, j, p: BRIQUE, n=4, axe=(1, 0, 0), nuance=0.0))
    return m


def bouche():
    """Mandibule profonde, coudée comme le dessus : pâle à la commissure, rose, puis noire."""
    def corne(t, j, p):
        if p.z < 1.100 + 0.010 * (j in (1, 5)):
            return mix(SUIE, CHARBON, 0.10 + 0.25 * (j in (2, 4)))
        if j == 6:
            return SUIE
        return mix(mix(OS, OS_S, 0.35), mix(ROSE, CORAIL, 0.45), pas(1.165, 1.145, p.z + 0.3 * (0.36 - p.y)))
    return lame([(0.334, 1.200, 0.334, 1.168, 0.0250), (0.362, 1.187, 0.356, 1.146, 0.0265), (0.391, 1.172, 0.375, 1.129, 0.0235), (0.411, 1.150, 0.385, 1.106, 0.0205), (0.421, 1.122, 0.390, 1.083, 0.0175), (0.417, 1.087, 0.391, 1.057, 0.0135), (0.405, 1.052, 0.390, 1.034, 0.0085), (0.394, 1.024, 0.389, 1.019, 0.0010)], corne, section=BEC_BAS)


def yeux():
    return oeil_rond(0.0112, srgb("#b9a878"), srgb("#6b5a35"), mix(OS_S, TERRE, 0.45), pupille=0.42)


# ----------------------------------------------------------------------------- pattes
def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, 0.004, 0.752), 0.066), ((x, -0.014, 0.690), 0.040), ((x + 0.002, -0.024, 0.650), 0.021)], k=0, sx=0.88)
    haut = taille(u, 26, 0.0060, lambda p, n: mix(rose(p, n), ROSE_C, 0.3), nuance=0.12)
    peau = lambda t, j, p: mix(PATTE, PATTE_S, (0.0 if j in (0, 1, 6) else 0.45) + 0.22 * (int(t * 21) % 2))
    X = lambda y, z, r: (x + 0.004, y, z, r)
    haut.add(boudin(lisse([X(-0.018, 0.675, 0.0165), X(-0.036, 0.590, 0.0135), X(-0.056, 0.500, 0.0130), X(-0.070, 0.440, 0.0165)], 3), peau, n=7, axe=(0, 1, 0), nuance=0.07))
    bas = Geo()
    bas.add(boudin(lisse([X(-0.068, 0.458, 0.0160), X(-0.074, 0.432, 0.0245), X(-0.073, 0.400, 0.0205), X(-0.067, 0.365, 0.0135), X(-0.056, 0.230, 0.0115), X(-0.046, 0.105, 0.0130), X(-0.040, 0.050, 0.0185)], 4), lambda t, j, p: mix(peau(t, j, p), PATTE_S, 0.55 * pas(0.036, 0.012, abs(p.z - 0.405))), n=7, axe=(0, 1, 0), nuance=0.07))
    pied_ = palmes(CHEVILLE[0] + 0.004, CHEVILLE[1], CHEVILLE[2], lambda t, j, p: mix(PATTE, PATTE_S, 0.10 if j in (0, 1) else 0.50), PATTE, PATTE_S, GRIFFE, srgb("#5a4a48"), k=0.86,
                   doigts=((2, 0.158, 0.0145), (36, 0.140, 0.0135), (-34, 0.140, 0.0135), (176, 0.034, 0.0120)), griffe_=0.024, creux=0.74)
    return haut, bas, pied_


# ----------------------------------------------------------------------------- queue
def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.190, 0.800), 0.062), ((0, -0.270, 0.745), 0.044), ((0, -0.350, 0.680), 0.022)], k=0, sx=1.05)
    segs[0].add(taille(v, 26, 0.0070, rose, nuance=0.12))
    eventail(segs, (-0.250, 0.755), (-0.455, 0.575), 0.066, 0.064, lambda u, i: (mix(CORAIL, ROSE, 0.15 + 0.35 * (i % 2)), mix(BRIQUE, CORAIL, 0.35 + 0.3 * (i % 2))),
             lambda dessus, i: mix(ROSE, ROSE_C, 0.35 + 0.4 * (i % 2)) if dessus else mix(ROSE, OMBRE, 0.35), n=8, k=0.8, creux=0.012, tombe=0.018)
    return segs


# ----------------------------------------------------------------------------- ailes
def ailes():
    """Rémiges noires, grandes couvertures corail, petites couvertures d'un rose pâle : trois bandes, ouvertes comme repliées."""
    entre = lambda a, b, q, e: (lambda t, i: mix(a, b, q + e * (i % 2)))
    T = lambda x, y, z, *r: (0.080 + (x - 0.092) * 0.92, 0.125 + (y - 0.150) * 1.0, 0.900 + (z - 0.925) * 1.0) + tuple(k * 0.88 for k in r)
    S = Bouclier(0.660, avant=((0.10, 0.100), (-0.02, 0.060), (-0.06, -0.020), (-0.030, -0.105), (0.09, -0.165)), bas=((0.09, -0.165), (0.34, -0.225), (0.62, -0.225), (0.90, -0.155)), bombe=0.17, rentre=(0.26, 0.14), biais=0.66, cran=0.014, rangs=((0.30, 0.66), (0.16, 0.44), (0.05, 0.27)), sec=(0.98, -0.06), pri=(0.94, 1.03))
    bras_ = [T(0.066, 0.150, 0.905, 0.034), AILE + (0.044,), T(0.165, 0.137, 0.935, 0.050), T(0.255, 0.117, 0.960, 0.045), T(0.350, 0.145, 1.035, 0.042), MAIN + (0.037,), T(0.462, 0.175, 1.068, 0.020)]
    main_ = [T(0.396, 0.171, 1.060, 0.028), MAIN + (0.037,), T(0.545, 0.140, 1.025, 0.033), T(0.628, 0.110, 0.950, 0.018), T(0.700, 0.075, 0.865, 0.001)]
    sec = [T(0.150, -0.055, 0.640), T(0.255, -0.065, 0.605), T(0.355, -0.071, 0.580), T(0.445, -0.073, 0.565)]
    pri = [T(0.545, -0.110, 0.470), T(0.640, -0.135, 0.410), T(0.745, -0.155, 0.370), T(0.840, -0.170, 0.360), T(0.910, -0.175, 0.385), T(0.958, -0.170, 0.440), T(0.985, -0.155, 0.520), T(0.980, -0.125, 0.620)]
    noir, corail, pale = entre(SUIE, CHARBON, 0.05, 0.45), entre(CORAIL, BRIQUE, 0.00, 0.35), entre(ROSE, ROSE_C, 0.45, 0.65)
    return aile(bras_, main_, sec, pri, (0.092, 0.076, 0.112),
                dict(sec=noir, pri=noir, dessus=noir, peau=lambda t, j, p: mix(ROSE, ROSE_C, 0.55 if j in (0, 1, 7) else 0.25)),
                [(0.62, 0.46, corail, corail, 1), (0.42, 0.33, pale, pale, 1), (0.25, 0.20, pale, pale, 1),
                 (0.74, 0.46, corail, corail, -1), (0.52, 0.32, pale, pale, -1), (0.28, 0.20, pale, pale, -1)],
                [T(0.535, -0.080, 0.545), T(0.605, -0.088, 0.548), T(0.670, -0.086, 0.575)], k=1.0, profil=DOIGT, charniere=(3, 40), alule=(T(0.535, 0.167, 1.042), T(0.725, 0.085, 0.850), CORAIL), pli=S)


def dos():
    """Scapulaires : longues plumes pâles qui retombent sur l'aile."""
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.100, 0.978), (0.044, 0.092, 0.966), (-0.044, 0.092, 0.966), (0.078, 0.085, 0.938), (-0.078, 0.085, 0.938),
                                   (0.024, 0.030, 0.992), (-0.024, 0.030, 0.992), (0.062, 0.018, 0.968), (-0.062, 0.018, 0.968), (0.000, -0.070, 0.965), (0.040, -0.080, 0.940), (-0.040, -0.080, 0.940)]):
        plume(g, (x, y, z), (x * 1.15, y - 0.160, z - 0.062 - 0.040 * (i > 4)), 0.078, (0.6 * x / 0.08, -0.25, 0.95), mix(ROSE, ROSE_C, 0.35 + 0.5 * (i % 2)), None, COUVERTURE, graine=i, epais=0.09)
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=16, roll=8)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.082, 0.140, 0.830)), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)] + [(f"Vert{i + 1}", p) for i, p in enumerate(VERT)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("arriere"):
        h, b, p = arriere()
        x = HANCHE[0]
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.050, 0.0), "Foot")])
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
