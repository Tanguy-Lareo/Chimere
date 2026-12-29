"""Grand corbeau : modèle définitif, d'après l'artwork 12 (en haut à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (580 px par mètre) : crâne 0,60 m, œil (0,257 ; 0,560), pointe du bec (0,425 ; 0,522),
épaule d'aile 0,43, poignet (x 0,30 ; z 0,57), bouts d'aile à x 0,68. Bipède : pas de membre avant ni d'oreilles.
"""
from atelier import *
from oiseau import *

A = "corbeau"

# ----------------------------------------------------------------------------- plumage : noir à reflets violets
VIOLET = srgb("#524e61")
MAUVE = srgb("#3a3743")
CHARBON = srgb("#29262d")
SUIE = srgb("#1a181c")
BRUNI = srgb("#403836")       # rémiges un peu brunies par-dessous
BEC = srgb("#38353a")
BEC_CLAIR = srgb("#5f5a62")
PEAU = srgb("#3b383f")
GRIFFE = srgb("#1b181a")
NAPPE = [(0.0, 0.80), (0.45, 1.0), (0.82, 0.72)]

HANCHE, GENOU, CHEVILLE = (0.078, -0.020, 0.228), (0.084, -0.094, 0.112), (0.086, 0.006, 0.026)
COU, TETE, QUEUE, CORPS = (0, 0.115, 0.415), (0, 0.172, 0.520), (0, -0.155, 0.185), (0, 0, 0.30)
MACHOIRE = (0, 0.262, 0.534)
Q2, Q3 = (0, -0.198, 0.158), (0, -0.236, 0.130)
DOS = (0, 0.000, 0.410)
AILE, MAIN = (0.070, 0.045, 0.428), (0.300, 0.070, 0.560)
OEIL = (0.0345, 0.2570, 0.5600)
OREILLE = (0.040, 0.200, 0.555)
_ond = lambda p, g: ondule(p, g, 0.72)


def robe(p):
    c = mix(CHARBON, MAUVE, 0.30 + 0.45 * _ond(p, 1))
    c = mix(c, VIOLET, 0.55 * pas(0.06, -0.02, p.y) * pas(0.32, 0.40, p.z))      # épaules et dos luisants
    return mix(c, SUIE, 0.75 * pas(0.30, 0.20, p.z + 0.02 * _ond(p, 2)))


def tronc():
    v = Volume()
    v.chain([((0, 0.140, 0.385), 0.092), ((0, 0.055, 0.310), 0.106), ((0, -0.060, 0.235), 0.086), ((0, -0.160, 0.180), 0.050)], k=0, sx=0.96)
    v.ell((0.058, 0.055, 0.385), (0.044, 0.075, 0.062), k=0.03)
    v.chain([((0, 0.075, 0.420), 0.060), ((0, -0.040, 0.335), 0.062), ((0, -0.150, 0.215), 0.042)], k=0.04)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.115, 0.410), 0.094), ((0, 0.150, 0.470), 0.079), ((0, 0.195, 0.532), 0.056)], k=0, sx=0.95)
    v.chain([((0, 0.040, 0.425), 0.050), ((0, 0.122, 0.518), 0.052)], k=0.04)       # nuque épaisse, d'un seul trait avec le crâne
    v.chain([((0, 0.242, 0.508), 0.026), ((0, 0.222, 0.455), 0.045), ((0, 0.195, 0.400), 0.060)], k=0.03)     # gorge hirsute
    return v


def crane():
    v = Volume()
    v.ell((0, 0.205, 0.550), (0.045, 0.068, 0.047), k=0)
    v.chain([((0, 0.158, 0.552), 0.043), ((0, 0.225, 0.566), 0.032), ((0, 0.280, 0.560), 0.020)], k=0.02)
    v.chain([((0.014, 0.250, 0.538), 0.026), ((0.006, 0.292, 0.544), 0.024)], k=0.02)
    v.chain([((0.022, 0.284, 0.5715), 0.0060), ((0.0345, 0.262, 0.5745), 0.0070), ((0.037, 0.232, 0.5725), 0.0065)], k=0.006)     # arcade
    v.cut_ell((0.047, 0.258, 0.5595), (0.016, 0.0150, 0.0125), k=0.003)
    v.plane((0, 0.300, 0.55), (0, 1, 0), k=0.004)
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
    m = fini(v, 300, 0.008, lambda p, n: mix(robe(p), SUIE, 0.15), doux=0.7, regul=0.0, nuance=0.14)
    r = plumage(lambda p, n: 1.0 if p.z < 0.42 else 0.0, 0.110, 0.092, lambda p: (0, -0.95, -0.72), lambda p: mix(robe(p), SUIE, 0.35), k=0.82, ecart=0.36, leve=0.02, desordre=0.05, pas=(0.42, 0.74))
    m.add(meches(v, r, nuage(v, 0.008), 3, ensemble()))
    return m


def gorge(p):
    """1 sur le devant du cou, 0 sur la nuque."""
    return pas(-0.012, 0.035, p.y - float(courbe([(0.38, 0.100), (0.47, 0.150), (0.54, 0.215)])(p.z)))


def camail(p):
    c = mix(CHARBON, MAUVE, 0.40 + 0.45 * _ond(p, 4))
    c = mix(c, VIOLET, 0.45 * pas(0.45, 0.40, p.z) * (1 - gorge(p)))
    return mix(c, mix(MAUVE, VIOLET, 0.45 + 0.4 * _ond(p, 5)), 0.6 * gorge(p))


def cou():
    v = encolure()
    m = fini(v, 200, 0.007, lambda p, n: mix(camail(p), SUIE, 0.30), doux=0.7, regul=0.0, nuance=0.12)
    r = plumage(lambda p, n: 1.0 if gorge(p) < 0.25 and p.z < 0.535 else 0.0, 0.078, 0.062, lambda p: (0.1 * p.x / 0.1, -1.05, -0.95), camail, k=0.80, ecart=0.38, leve=0.015, desordre=0.05, pas=(0.46, 0.76))
    m.add(meches(v, r, nuage(v, 0.007), 4, ensemble()))
    # gorge : lames étroites et pointues, courtes et couchées sur le cou
    r = plumage(lambda p, n: 1.0 if gorge(p) >= 0.25 and 0.402 < p.z < 0.530 else 0.0, 0.056, 0.027, lambda p: (0.10 * p.x / 0.05, -0.80, -1.0), lambda p: mix(camail(p), VIOLET, 0.35), k=0.42, ecart=0.60, leve=0.025, pas=(0.40, 0.66), forme="lame", desordre=0.08)
    m.add(meches(v, r, nuage(v, 0.006), 6, ensemble()))
    return m


def tete():
    v = crane()
    cerne = lambda p: 0.02 * (1 - math.hypot((p.y - OEIL[1]) / 0.021, (p.z - OEIL[2]) / 0.018)) if p.x > 0.015 else -0.01

    def face(p, n):
        if cerne(p) > 0:
            return SUIE
        c = mix(CHARBON, MAUVE, 0.35 + 0.45 * _ond(p, 6))
        c = mix(c, VIOLET, 0.60 * pas(0.572, 0.590, p.z))
        return mix(c, SUIE, 0.65 * pas(0.255, 0.285, p.y) * pas(0.575, 0.565, p.z))
    m = fini(v, 340, 0.0030, face, doux=0.4, nuance=0.13, regul=0.05, limites=[(cerne, 0.12, 0.007)])
    # bec : long, haut, à peine crochu ; soies couchées sur sa base
    axe = lisse([(0, 0.272, 0.5545, 0.0280), (0, 0.312, 0.5565, 0.0272), (0, 0.352, 0.5545, 0.0248), (0, 0.388, 0.5450, 0.0190), (0, 0.412, 0.5310, 0.0115), (0, 0.4235, 0.5130, 0.0006)], 2)
    sec = [(1.0, 0.0), (0.74, 0.40), (0.15, 0.56), (-0.58, 0.52), (-0.62, 0.0), (-0.58, -0.52), (0.15, -0.56), (0.74, -0.40)]
    m.add(boudin(axe, lambda t, j, p: NOIR if j in (3, 4) else mix(BEC_CLAIR if j in (0, 7) else mix(BEC, BEC_CLAIR, 0.22), SUIE, 0.20 + 0.25 * pas(0.75, 1.0, t)), section=sec, axe=(0, 0, 1), nuance=0.06))
    # duvet couché sur la base du bec : une seule nappe qui descend jusqu'à la narine
    for s in (1, -1):
        plume(m, (0.0165 * s, 0.258, 0.5700), (0.0150 * s, 0.338, 0.5640), 0.036, (1.0 * s, 0.05, 0.35), mix(CHARBON, MAUVE, 0.25), None, NAPPE, epais=0.10)
        m.add(boudin([(0.0142 * s, 0.334, 0.5610, 0.0008), (0.0152 * s, 0.341, 0.5630, 0.0034), (0.0140 * s, 0.349, 0.5640, 0.0008)], lambda t, j, p: NOIR, n=5, axe=(1, 0, 0), nuance=0.02))
    plume(m, (0, 0.256, 0.5820), (0, 0.326, 0.5790), 0.030, (0, 0.1, 1), mix(CHARBON, MAUVE, 0.55), None, NAPPE, epais=0.10)
    # commissure
    for s in (1, -1):
        m.add(boudin([(0.0290 * s, 0.262, 0.5350, 0.0008), (0.0245 * s, 0.280, 0.5375, 0.0036), (0.0165 * s, 0.312, 0.5395, 0.0030), (0.0125 * s, 0.335, 0.5390, 0.0006)], lambda t, j, p: mix(BEC, BEC_CLAIR, 0.25), n=5, axe=(0, 0, 1), nuance=0.05))
    r = plumage(lambda p, n: 1.0 if 0.150 < p.y < 0.215 and 0.530 < p.z < 0.578 else 0.0, 0.046, 0.044, lambda p: (0.10 * p.x / 0.05, -1.0, -0.70), lambda p: mix(camail(p), VIOLET, 0.4 * pas(0.570, 0.590, p.z)), k=0.82, ecart=0.34, leve=0.0, desordre=0.04, courbure=0.06, enfonce=0.010, pas=(0.40, 0.66))
    m.add(meches(v, r, nuage(v, 0.0045), 5, ensemble()))
    return m


def bouche():
    v = Volume()
    v.chain([((0.008, 0.245, 0.524), 0.015), ((0, 0.280, 0.527), 0.0135)], k=0, sx=1.2)
    v.tranche(lambda p: 0.5345 - p[..., 2], k=0.002)
    m = fini(v, 60, 0.0030, lambda p, n: mix(NOIR, srgb("#5e3038"), 0.5) if n.z > 0.8 else CHARBON, doux=0.4, nuance=0.08)
    sec = [(0.92, 0.60), (0.92, -0.60), (-0.45, -0.80), (-0.95, 0.0), (-0.45, 0.80)]
    m.add(boudin([(0, 0.264, 0.5280, 0.0150), (0, 0.310, 0.5290, 0.0168), (0, 0.355, 0.5290, 0.0142), (0, 0.390, 0.5265, 0.0084), (0, 0.411, 0.5215, 0.0008)],
                 lambda t, j, p: NOIR if j == 0 else mix(BEC, BEC_CLAIR, 0.45 if j in (1, 4) else 0.1), section=sec, axe=(0, 0, 1), nuance=0.06))
    return m


def yeux():
    return oeil_rond(0.0132, srgb("#21140f"), srgb("#120c0a"), srgb("#2b2729"), pupille=0.72)


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.006, 0.000, 0.225), 0.055), ((x, -0.046, 0.168), 0.040), ((x + 0.004, -0.084, 0.126), 0.020)], k=0)
    col = lambda p: mix(robe(p), SUIE, 0.25)
    haut = fini(u, 90, 0.006, lambda p, n: mix(col(p), SUIE, 0.2), doux=0.5, regul=0.0, nuance=0.12)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.112 < p.z < 0.275 else 0.0, 0.066, 0.042, lambda p: (0.10 * (p.x - x) / 0.05, -0.42, -1.0), col, k=0.65, ecart=0.35, leve=0.08, pas=(0.42, 0.72)), nuage(u, 0.006), 6))
    ecaille_ = lambda t, j, p: mix(PEAU, SUIE, (0.05 if j in (0, 1, 6) else 0.55) + 0.22 * (int(t * 9) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.002, -0.080, 0.142, 0.0105), (GENOU[0], GENOU[1], GENOU[2], 0.0125), (0.085, -0.060, 0.082, 0.0098), (0.086, -0.018, 0.048, 0.0100), (0.086, 0.004, 0.026, 0.0118)], 2), ecaille_, n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, pied(0.086, CHEVILLE[1], CHEVILLE[2], ecaille_, GRIFFE, srgb("#5c565c"), k=0.72, doigts=((2, 0.092, 0.0135), (40, 0.082, 0.0125), (-38, 0.082, 0.0125), (177, 0.066, 0.0135)), griffe_=0.050)


def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.130, 0.200), 0.050), ((0, -0.195, 0.165), 0.037), ((0, -0.245, 0.128), 0.022)], k=0, sx=1.1)
    segs[0].add(fini(v, 60, 0.006, lambda p, n: mix(CHARBON, SUIE, 0.5), doux=0.5, nuance=0.10))
    segs[0].add(meches(v, plumage(lambda p, n: 1.0, 0.078, 0.054, lambda p: (0.3 * p.x / 0.05, -1.0, -0.62), lambda p: mix(CHARBON, MAUVE, 0.5 + 0.4 * _ond(p, 3)), k=0.6), nuage(v, 0.006), 2))
    eventail(segs, (-0.185, 0.190), (-0.400, 0.066), 0.112, 0.056, lambda u, i: (mix(SUIE, MAUVE, 0.35 + 0.25 * (i % 2)), mix(SUIE, CHARBON, 0.4 + 0.3 * (i % 2))),
             lambda dessus, i: mix(CHARBON, MAUVE, 0.5 + 0.3 * (i % 2)) if dessus else mix(SUIE, CHARBON, 0.6), n=10, k=0.8, creux=0.020, tombe=0.062)
    return segs


def ailes():
    sombre = lambda a, b: (lambda t, i: mix(CHARBON, MAUVE, a + b * (i % 2)))
    violet = lambda a, b: (lambda t, i: mix(MAUVE, VIOLET, a + b * (i % 2)))
    return aile(
        [(0.052, 0.045, 0.414, 0.022), AILE + (0.033,), (0.130, 0.035, 0.440, 0.036), (0.190, 0.022, 0.465, 0.032), (0.250, 0.045, 0.525, 0.030), MAIN + (0.032,), (0.325, 0.070, 0.556, 0.014)],
        [(0.275, 0.068, 0.548, 0.020), MAIN + (0.033,), (0.390, 0.045, 0.520, 0.024), (0.445, 0.022, 0.465, 0.013), (0.500, -0.005, 0.395, 0.001)],
        [(0.110, -0.100, 0.205), (0.190, -0.105, 0.190), (0.265, -0.108, 0.186), (0.325, -0.110, 0.186)],
        [(0.385, -0.120, 0.176), (0.455, -0.140, 0.140), (0.525, -0.165, 0.108), (0.595, -0.185, 0.092), (0.655, -0.195, 0.108), (0.690, -0.190, 0.165), (0.690, -0.170, 0.245), (0.655, -0.120, 0.345)],
        (0.070, 0.060, 0.064),
        dict(sec=lambda t, i: mix(SUIE, CHARBON, 0.45 + 0.35 * (i % 2)), pri=lambda t, i: mix(mix(CHARBON, BRUNI, 0.35), MAUVE, 0.20 * (i % 2)), dessus=sombre(0.25, 0.3),
             peau=lambda t, j, p: mix(MAUVE, VIOLET, 0.60) if j in (0, 1, 7) else mix(MAUVE, VIOLET, 0.35) if j in (2, 3) else mix(CHARBON, MAUVE, 0.35)),
        [(0.62, 0.52, sombre(0.0, 0.25), lambda t, i: mix(BRUNI, MAUVE, 0.25 + 0.3 * (i % 2)), 1), (0.42, 0.34, sombre(0.15, 0.25), sombre(0.45, 0.35), 1), (0.26, 0.20, sombre(0.35, 0.3), violet(0.1, 0.4), 1),
         (0.58, 0.56, sombre(0.45, 0.3), sombre(0.4, 0.35), -1), (0.38, 0.38, violet(0.0, 0.3), violet(0.1, 0.35), -1), (0.22, 0.22, violet(0.35, 0.3), violet(0.45, 0.35), -1)],
        [(0.375, -0.118, 0.200), (0.430, -0.125, 0.205), (0.480, -0.125, 0.225)], k=0.75, profil=DOIGT, charniere=(4, 45), alule=((0.372, 0.074, 0.542), (0.520, 0.008, 0.400), mix(MAUVE, VIOLET, 0.5)), pli=Bouclier(0.50))


def dos():
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.045, 0.452), (0.040, 0.040, 0.440), (-0.040, 0.040, 0.440), (0.068, 0.030, 0.425), (-0.068, 0.030, 0.425),
                                   (0.022, -0.025, 0.404), (-0.022, -0.025, 0.404), (0.056, -0.035, 0.382), (-0.056, -0.035, 0.382)]):
        plume(g, (x, y, z), (x * 1.15, y - 0.100, z - 0.086), 0.066, (0.6 * x / 0.068, -0.62, 0.75), mix(MAUVE, VIOLET, 0.25 + 0.45 * (i % 2)), None, COUVERTURE, graine=i, epais=0.09)
    return g


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=12, roll=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.075, 0.110, 0.330)), ("Anchor_arriere_L", HANCHE)])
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
