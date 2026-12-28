"""Vautour fauve : modèle définitif, d'après l'artwork 12 (en bas à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (460 px par mètre) : crâne 0,82 m, œil (0,325 ; 0,783), crochet du bec (0,450 ; 0,715),
collerette autour de (0,17 ; 0,60), poignet d'aile (x 0,46 ; z 0,745), bouts d'aile à x 0,94. Cou et tête nus, sous un duvet ras.
"""
from atelier import *
from oiseau import *
from oiseau import _hasard

A = "vautour"

CREME = srgb("#d8c6b0")       # collerette
DUVET = srgb("#c4b1a1")       # calotte
CHAIR = srgb("#9c877a")       # peau nue
LIVIDE = srgb("#806d67")
FACE = srgb("#574c50")
BEC = srgb("#544c4e")
BEC_CLAIR = srgb("#82777a")
CORNE = srgb("#231d1f")
ROUX = srgb("#805a3d")
BRUN = srgb("#603f29")
OMBRE = srgb("#3a2719")
BEIGE = srgb("#c09a78")
SABLE = srgb("#977c63")       # couvertures dans l'ombre de l'aile
CULOTTE = srgb("#a98463")
REMIGE_ = srgb("#453834")
REMIGE_B = srgb("#33281f")
TARSE = srgb("#9a877b")
PIED = srgb("#5a463d")
GRIFFE = srgb("#1c1718")

HANCHE, GENOU, CHEVILLE = (0.092, -0.015, 0.375), (0.097, -0.110, 0.185), (0.100, 0.000, 0.040)
COU, TETE, QUEUE, CORPS = (0, 0.165, 0.540), (0, 0.245, 0.705), (0, -0.175, 0.255), (0, 0, 0.40)
MACHOIRE = (0, 0.325, 0.750)
Q2, Q3 = (0, -0.240, 0.215), (0, -0.300, 0.175)
DOS = (0, 0.010, 0.545)
AILE, MAIN = (0.105, 0.065, 0.585), (0.460, 0.090, 0.745)
OEIL = (0.0385, 0.3260, 0.7830)
OREILLE = (0.042, 0.255, 0.775)
AXE_COU = np.array((0, 0.52, 0.854))      # direction du cou à la collerette


def robe(p):
    c = mix(BRUN, ROUX, 0.55 + 0.45 * ondule(p, 1))
    c = mix(c, OMBRE, 0.70 * pas(0.34, 0.18, p.z + 0.03 * ondule(p, 2)))
    return mix(c, ROUX, 0.5 * pas(0.48, 0.58, p.z))


def tronc():
    v = Volume()
    v.chain([((0, 0.145, 0.480), 0.112), ((0, 0.060, 0.410), 0.136), ((0, -0.060, 0.325), 0.112), ((0, -0.175, 0.250), 0.062)], k=0, sx=0.98)
    v.ell((0.075, 0.080, 0.500), (0.055, 0.095, 0.080), k=0.04)
    v.chain([((0, 0.085, 0.545), 0.078), ((0, -0.050, 0.445), 0.082), ((0, -0.170, 0.285), 0.050)], k=0.05)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.160, 0.520), 0.078), ((0, 0.208, 0.560), 0.068), ((0, 0.228, 0.620), 0.054), ((0, 0.238, 0.685), 0.050), ((0, 0.248, 0.745), 0.048)], k=0)
    v.ell((0, 0.235, 0.555), (0.050, 0.050, 0.060), k=0.03)      # jabot
    return v


def crane():
    v = Volume()
    v.ell((0, 0.264, 0.767), (0.048, 0.078, 0.052), k=0)
    v.chain([((0, 0.236, 0.735), 0.047), ((0, 0.290, 0.752), 0.042)], k=0.02)
    v.chain([((0, 0.300, 0.780), 0.036), ((0, 0.362, 0.776), 0.024)], k=0.02)
    v.chain([((0.013, 0.310, 0.752), 0.030), ((0.006, 0.358, 0.760), 0.024)], k=0.02)
    v.chain([((0.020, 0.366, 0.7950), 0.0065), ((0.0365, 0.336, 0.8005), 0.0085), ((0.0400, 0.300, 0.7985), 0.0080)], k=0.007)     # arcade
    v.cut_ell((0.0520, 0.327, 0.7820), (0.018, 0.0185, 0.0140), k=0.004)
    v.plane((0, 0.376, 0.77), (0, 1, 0), k=0.004)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.012)
    return _tout


def corps():
    v = tronc()
    m = fini(v, 320, 0.010, lambda p, n: mix(robe(p), OMBRE, 0.25), doux=0.7, regul=0.0, nuance=0.14)
    r = plumage(lambda p, n: 1.0 if math.hypot(p.x, p.y - 0.175) > 0.075 or p.z < 0.50 else 0.0, 0.135, 0.056, lambda p: (0.15 * p.x / 0.1, -0.60 - 0.9 * pas(0.12, -0.08, p.y), -1.0), robe,
                k=0.58, ecart=0.66, leve=0.05, pas=(0.42, 0.74), forme="lame")
    m.add(meches(v, r, nuage(v, 0.010), 3, ensemble()))
    return m


def calotte(p):
    """Positif sous le duvet crème : dessus du crâne et nuque, au-dessus d'une ligne qui descend vers le cou."""
    return p.z - float(courbe([(0.195, 0.630), (0.235, 0.715), (0.270, 0.776), (0.300, 0.7985), (0.380, 0.8000)])(p.y))


def peau(p):
    c = mix(CHAIR, LIVIDE, 0.45 + 0.45 * ondule(p, 5, 0.7))
    c = mix(c, DUVET, 0.55 * pas(0.225, 0.185, p.y) * pas(0.58, 0.66, p.z))
    return mix(c, LIVIDE, 0.5 * pas(0.57, 0.52, p.z))


def cou():
    v = encolure()
    m = fini(v, 260, 0.007, lambda p, n: peau(p), doux=0.45, regul=0.05, nuance=0.16)
    # collerette : trois couronnes de plumes ébouriffées, longues sur la nuque, courtes sous le jabot
    n = AXE_COU / np.linalg.norm(AXE_COU)
    dev = np.array((0, n[2], -n[1]))
    cote = np.array((1.0, 0, 0))
    for r_, (nb, bas, L0, leve, W) in enumerate(((17, -0.010, 0.150, -0.62, 0.044), (17, 0.006, 0.138, -0.28, 0.040), (15, 0.018, 0.112, 0.10, 0.034))):
        for i in range(nb):
            f = 2 * math.pi * (i + 0.5 * (r_ % 2)) / nb
            ca = math.cos(f)            # 1 devant, -1 sur la nuque
            if ca > 0.62:
                continue                # sous le jabot, le poitrail les cacherait
            rad = dev * ca + cote * math.sin(f)
            o = np.array((0, 0.196, 0.604)) + n * (bas - 0.012 * ca) + rad * (0.046 + 0.012 * ca + 0.012 * abs(math.sin(f)))
            h = _hasard(Point(o))
            L = L0 * (0.80 - 0.26 * ca) * (0.82 + 0.36 * h)
            d = rad * (1.0 - 0.45 * max(0.0, ca)) + n * (leve - 0.55 * max(0.0, ca) + 0.25 * (h - 0.5)) + cote * 0.25 * (h - 0.5) + np.array((0, -0.30, -0.42)) * abs(math.sin(f))
            d = d / np.linalg.norm(d)
            c = mix(CREME, SABLE, 0.10 + 0.30 * h if r_ else 0.30 + 0.30 * h)
            plume(m, o, o + d * L + n * -0.022, W * (0.85 + 0.3 * h), tuple(n + rad * 0.35), c, mix(c, SABLE, 0.35), COUVERTURE, graine=i + 20 * r_, epais=0.10, galbe=0.10)
    return m


class Point:
    def __init__(self, a):
        self.x, self.y, self.z = (float(q) for q in a)


def tete():
    v = crane()
    cerne = lambda p: 0.02 * (1 - math.hypot((p.y - OEIL[1]) / 0.027, (p.z - OEIL[2]) / 0.022)) if p.x > 0.018 else -0.01

    def face(p, n):
        if calotte(p) > 0:
            return mix(DUVET, CREME, 0.35 + 0.35 * ondule(p, 3, 0.6))
        if cerne(p) > 0:
            return mix(FACE, CORNE, 0.35)
        return mix(peau(p), FACE, 0.90 * pas(0.285, 0.325, p.y + 0.35 * (p.z - 0.77)))
    m = fini(v, 420, 0.0032, face, doux=0.4, nuance=0.12, regul=0.05, limites=[(cerne, 0.12, 0.008), (calotte, 0.10, 0.012)])
    r = plumage(lambda p, n: 1.0 if calotte(p) > 0.004 and p.y < 0.250 and p.z > 0.68 else 0.0, 0.034, 0.030, lambda p: (0, -0.75, -1.0), lambda p: mix(DUVET, CREME, 0.4), k=0.90, ecart=0.20, leve=0.0, enfonce=0.006, pas=(0.46, 0.78))
    m.add(meches(v, r, nuage(v, 0.005), 5, ensemble()))
    # bec : haut, bossu, crochet sombre
    axe = lisse([(0, 0.352, 0.7670, 0.0290), (0, 0.388, 0.7655, 0.0290), (0, 0.420, 0.7580, 0.0250), (0, 0.442, 0.7440, 0.0175), (0, 0.4515, 0.7270, 0.0090), (0, 0.4495, 0.7110, 0.0006)], 2)
    sec = [(1.0, 0.0), (0.76, 0.40), (0.15, 0.58), (-0.58, 0.54), (-0.62, 0.0), (-0.58, -0.54), (0.15, -0.58), (0.76, -0.40)]
    m.add(boudin(axe, lambda t, j, p: NOIR if j in (3, 4) else mix(BEC_CLAIR if j in (0, 7) else mix(BEC, BEC_CLAIR, 0.35), CORNE, 0.85 * pas(0.62, 0.86, t)), section=sec, axe=(0, 0, 1), nuance=0.06))
    for s in (1, -1):
        m.add(boudin([(0.0125 * s, 0.3790, 0.7750, 0.0010), (0.0140 * s, 0.3850, 0.7795, 0.0046), (0.0128 * s, 0.3920, 0.7840, 0.0010)], lambda t, j, p: NOIR, n=5, axe=(1, 0, 0), nuance=0.02))     # narine
        m.add(boudin([(0.0345 * s, 0.318, 0.7480, 0.0008), (0.0290 * s, 0.340, 0.7500, 0.0042), (0.0190 * s, 0.375, 0.7490, 0.0036), (0.0150 * s, 0.402, 0.7455, 0.0006)], lambda t, j, p: mix(LIVIDE, BEC_CLAIR, 0.5), n=5, axe=(0, 0, 1), nuance=0.05))
    return m


def bouche():
    v = Volume()
    v.chain([((0.010, 0.300, 0.735), 0.017), ((0, 0.350, 0.738), 0.016)], k=0, sx=1.2)
    v.tranche(lambda p: 0.7465 - p[..., 2], k=0.002)
    m = fini(v, 70, 0.0035, lambda p, n: mix(NOIR, srgb("#6e353a"), 0.55) if n.z > 0.8 else mix(LIVIDE, FACE, 0.5), doux=0.4, nuance=0.08)
    sec = [(0.62, 0.66), (0.62, -0.66), (-0.45, -0.80), (-0.95, 0.0), (-0.45, 0.80)]
    m.add(boudin([(0, 0.330, 0.7400, 0.0150), (0, 0.370, 0.7400, 0.0165), (0, 0.405, 0.7375, 0.0130), (0, 0.428, 0.7345, 0.0070), (0, 0.440, 0.7320, 0.0008)],
                 lambda t, j, p: NOIR if j == 0 else mix(BEC, BEC_CLAIR, 0.25 if j in (1, 4) else 0.0), section=sec, axe=(0, 0, 1), nuance=0.06))
    return m


def yeux():
    return oeil_rond(0.0152, srgb("#7a5532"), srgb("#432a1a"), srgb("#3a3133"), pupille=0.60)


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.006, 0.010, 0.345), 0.080), ((x, -0.045, 0.262), 0.058), ((x + 0.004, -0.085, 0.200), 0.032)], k=0)
    col = lambda p: mix(CULOTTE, BEIGE, 0.35 + 0.45 * ondule(p, 4))
    haut = fini(u, 100, 0.008, lambda p, n: mix(col(p), BRUN, 0.45), doux=0.5, regul=0.0, nuance=0.12)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.185 < p.z < 0.385 else 0.0, 0.112, 0.052, lambda p: (0.10 * (p.x - x) / 0.05, -0.12, -1.0), col, k=0.60, ecart=0.40, leve=0.09, pas=(0.38, 0.66)), nuage(u, 0.008), 6))
    c = lambda t, j, p: mix(TARSE, CHAIR, (0.0 if j in (0, 1, 6) else 0.45) + 0.25 * (int(t * 9) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.003, -0.095, 0.225, 0.020), GENOU + (0.022,), (0.0985, -0.065, 0.135, 0.0165), (0.0995, -0.024, 0.078, 0.0160), (0.100, -0.002, 0.040, 0.0185)], 2), c, n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, pied(0.100, CHEVILLE[1], CHEVILLE[2], lambda t, j, p: mix(mix(PIED, TARSE, 0.55 * pas(0.030, 0.045, p.z)), CORNE, 0.0 if j in (0, 1) else 0.25), GRIFFE, srgb("#564c4b"), k=1.08,
                           doigts=((2, 0.088, 0.0165), (42, 0.076, 0.0155), (-40, 0.076, 0.0155), (177, 0.056, 0.0155)), griffe_=0.050)


def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.150, 0.275), 0.060), ((0, -0.230, 0.222), 0.046), ((0, -0.300, 0.176), 0.028)], k=0, sx=1.1)
    segs[0].add(fini(v, 60, 0.008, lambda p, n: mix(BRUN, OMBRE, 0.5), doux=0.5, nuance=0.10))
    segs[0].add(meches(v, plumage(lambda p, n: 1.0, 0.105, 0.070, lambda p: (0.3 * p.x / 0.05, -1.0, -0.62), lambda p: mix(BRUN, ROUX, 0.4 + 0.4 * ondule(p, 3)), k=0.55, ecart=0.5), nuage(v, 0.008), 2))
    eventail(segs, (-0.225, 0.232), (-0.445, 0.085), 0.130, 0.076, lambda u, i: (mix(OMBRE, BRUN, 0.55 + 0.35 * (i % 2)), mix(OMBRE, REMIGE_B, 0.4 + 0.3 * (i % 2))),
             lambda dessus, i: mix(BRUN, ROUX, 0.4 + 0.4 * (i % 2)) if dessus else mix(OMBRE, BRUN, 0.7), n=10, k=1.1, creux=0.022, tombe=0.058)
    return segs


def ailes():
    entre = lambda a, b, q, e: (lambda t, i: mix(a, b, q + e * (i % 2)))
    return aile(
        [(0.080, 0.065, 0.565, 0.034), AILE + (0.050,), (0.190, 0.050, 0.595, 0.050), (0.285, 0.030, 0.625, 0.045), (0.385, 0.058, 0.700, 0.042), MAIN + (0.044,), (0.495, 0.090, 0.738, 0.020)],
        [(0.425, 0.086, 0.728, 0.028), MAIN + (0.045,), (0.580, 0.055, 0.695, 0.034), (0.665, 0.025, 0.620, 0.019), (0.740, -0.010, 0.530, 0.001)],
        [(0.170, -0.135, 0.275), (0.280, -0.145, 0.240), (0.385, -0.150, 0.222), (0.480, -0.152, 0.215)],
        [(0.560, -0.165, 0.200), (0.650, -0.188, 0.158), (0.740, -0.208, 0.128), (0.820, -0.220, 0.126), (0.885, -0.222, 0.165), (0.932, -0.215, 0.238), (0.945, -0.190, 0.340), (0.900, -0.130, 0.475)],
        (0.092, 0.080, 0.092),
        dict(sec=entre(REMIGE_B, REMIGE_, 0.15, 0.40), pri=entre(REMIGE_B, REMIGE_, 0.55, 0.40), dessus=entre(REMIGE_, REMIGE_B, 0.10, 0.40),
             peau=lambda t, j, p: mix(BEIGE, CREME, 0.25) if j in (0, 1, 7) else mix(SABLE, BEIGE, 0.55)),
        [(0.60, 0.48, entre(SABLE, BRUN, 0.0, 0.16), entre(ROUX, SABLE, 0.15, 0.45), 1), (0.42, 0.33, entre(SABLE, BEIGE, 0.15, 0.25), entre(BEIGE, SABLE, 0.0, 0.35), 1), (0.25, 0.20, entre(SABLE, BEIGE, 0.55, 0.3), entre(BEIGE, CREME, 0.05, 0.30), 1),
         (0.58, 0.46, entre(ROUX, SABLE, 0.2, 0.4), entre(ROUX, BRUN, 0.2, 0.4), -1), (0.38, 0.34, entre(BEIGE, SABLE, 0.15, 0.4), entre(BEIGE, ROUX, 0.15, 0.35), -1), (0.22, 0.21, entre(BEIGE, CREME, 0.0, 0.3), entre(BEIGE, CREME, 0.05, 0.35), -1)],
        [(0.560, -0.160, 0.228), (0.630, -0.168, 0.235), (0.695, -0.165, 0.262)], k=1.12, profil=DOIGT, alule=((0.565, 0.082, 0.715), (0.760, 0.000, 0.520), mix(BEIGE, ROUX, 0.35)))


def dos():
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.045, 0.628), (0.055, 0.045, 0.614), (-0.055, 0.045, 0.614), (0.100, 0.040, 0.588), (-0.100, 0.040, 0.588),
                                   (0.032, -0.050, 0.548), (-0.032, -0.050, 0.548), (0.082, -0.055, 0.520), (-0.082, -0.055, 0.520)]):
        plume(g, (x, y, z), (x * 1.15, y - 0.140, z - 0.115), 0.092, (0.6 * x / 0.10, -0.62, 0.75), mix(ROUX, BEIGE if abs(x) > 0.09 else BRUN, 0.15 + 0.45 * (i % 2)), None, COUVERTURE, graine=i, epais=0.09)
    return g


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=12, roll=0)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.100, 0.130, 0.420)), ("Anchor_arriere_L", HANCHE)])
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
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.028, 0.0), "Foot")])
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
