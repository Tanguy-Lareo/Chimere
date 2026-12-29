"""Albatros : modèle définitif, d'après l'artwork 16 (en bas à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (377 px par mètre, vue de trois quarts) : crâne 0,91 m, œil 0,87, bec de vingt centimètres, épaule 0,59, ventre 0,24.
Corps lourd taillé à larges plans d'ivoire sale, ailes immenses et étroites. Repliées, elles montrent leurs trois segments : l'humérus sous
sa plaque de plumes claires, l'avant-bras ramené dessous, puis la main, longue lame noire qui croise la queue.
"""
from atelier import *
from oiseau import *

A = "albatros"

IVOIRE = srgb("#b4a89c")
CREME = srgb("#c8bdb1")
OMBRE = srgb("#86796c")
TERRE = srgb("#6f6050")
CENDRE = srgb("#9d9182")       # dessous des ailes
CENDRE_S = srgb("#756a5e")
BRUN = srgb("#574c46")
SUIE = srgb("#2c2629")
CHARBON = srgb("#443b3e")
ROSE = srgb("#a37b75")         # bec et pattes
ROSE_C = srgb("#b18c84")
ROSE_S = srgb("#7e5552")
CORNE = srgb("#a87f5c")
GRIFFE = srgb("#4a3f3d")

HANCHE, GENOU, CHEVILLE = (0.086, -0.050, 0.342), (0.090, -0.126, 0.200), (0.090, -0.060, 0.045)
COU, TETE, QUEUE, CORPS = (0, 0.120, 0.640), (0, 0.120, 0.785), (0, -0.215, 0.330), (0, 0, 0.44)
MACHOIRE = (0, 0.198, 0.826)
Q2, Q3 = (0, -0.300, 0.284), (0, -0.375, 0.244)
DOS = (0, 0.000, 0.610)
AILE, MAIN = (0.112, 0.100, 0.585), (0.5950, 0.0293, 0.735)
RECUL = 0.17         # l'aile entière, tournée vers l'arrière autour de l'épaule (radians)
OEIL = (0.0490, 0.2020, 0.8590)
OREILLE = (0.050, 0.120, 0.860)

ECHELLE = 0.89       # cotes de l'artwork ramenées à deux mètres d'envergure, ailes à demi ouvertes


def blanc(p, n=None):
    """Ivoire sale : le poitrail et l'échine prennent la lumière, le ventre a traîné dans l'écume et la boue."""
    c = mix(IVOIRE, CREME, 0.30 + 0.45 * ondule(p, 2, 1.8))
    c = mix(c, OMBRE, 0.55 * pas(0.44, 0.26, p.z) + 0.16 * ondule(p, 6, 0.8))
    if n is not None:
        c = mix(c, OMBRE, 0.40 * pas(0.1, -0.8, n.z))
    return c


# ----------------------------------------------------------------------------- volumes
def tronc():
    v = Volume()
    v.chain([((0, 0.115, 0.560), 0.128), ((0, 0.055, 0.470), 0.156), ((0, -0.050, 0.385), 0.148), ((0, -0.165, 0.330), 0.098), ((0, -0.225, 0.318), 0.066)], k=0, sx=0.96)
    v.ell((0.074, 0.070, 0.560), (0.066, 0.110, 0.080), k=0.05)                      # épaule
    v.chain([((0, 0.060, 0.600), 0.080), ((0, -0.060, 0.500), 0.084), ((0, -0.180, 0.385), 0.062)], k=0.05)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.120, 0.600), 0.110), ((0, 0.122, 0.680), 0.086), ((0, 0.122, 0.745), 0.074), ((0, 0.128, 0.805), 0.069)], k=0, sx=0.94)
    v.chain([((0, 0.160, 0.690), 0.060), ((0, 0.155, 0.600), 0.076)], k=0.04)
    return v


def crane():
    v = Volume()
    v.ell((0, 0.140, 0.850), (0.0590, 0.092, 0.0600), k=0)
    v.chain([((0, 0.120, 0.800), 0.060), ((0, 0.170, 0.812), 0.047)], k=0.03)        # gorge
    v.chain([((0, 0.170, 0.850), 0.050), ((0, 0.224, 0.838), 0.029)], k=0.025, sx=0.94)
    v.chain([((0.043, 0.150, 0.882), 0.012), ((0.033, 0.232, 0.866), 0.009)], k=0.010)      # arcade : elle lui fait un regard dur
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
    m = taille(v, 78, 0.0105, blanc, nuance=0.10, compact=0.20)
    r = plumage(lambda p, n: 1.0 if p.y < -0.10 and p.z < 0.40 else 0.0, 0.110, 0.078, lambda p: (0, -1.0, -0.42), blanc, k=0.88, ecart=0.18, leve=0.0, desordre=0.03, pas=(0.55, 0.90), colle=1.0, enfonce=0.008)
    m.add(meches(v, r, nuage(v, 0.012), 3, ensemble()))
    return m


def cou():
    return taille(encolure(), 46, 0.0085, blanc, nuance=0.11, compact=0.10)


# ----------------------------------------------------------------------------- tête
def tete():
    v = crane()

    def face(p, n):
        c = blanc(p, n)
        d = math.hypot((p.y - OEIL[1] - 0.012) / 1.7, p.z - OEIL[2] - 0.004)
        return mix(c, TERRE, 0.62 * pas(0.024, 0.008, d))                             # suie autour de l'œil, tirée vers le bec
    m = taille(v, 86, 0.0052, face, nuance=0.11, compact=0.15, doux=0.4)

    def corne(t, j, p):
        if p.y > 0.397:
            return mix(CORNE, ROSE_S, 0.10 + 0.30 * (j % 2) + 0.35 * pas(0.790, 0.770, p.z))
        return mix(mix(ROSE_C, ROSE, 0.15 if j in (0, 6) else 0.75), ROSE_S, 0.10 * (int(t * 9) % 2) + (0.55 if j == 3 else 0.0))
    m.add(lame([(0.206, 0.8800, 0.200, 0.8340, 0.0300), (0.258, 0.8730, 0.253, 0.8290, 0.0270), (0.315, 0.8580, 0.313, 0.8180, 0.0220), (0.367, 0.8460, 0.367, 0.8070, 0.0190), (0.397, 0.8430, 0.391, 0.8000, 0.0185),
                (0.420, 0.8330, 0.402, 0.7930, 0.0175), (0.433, 0.8130, 0.410, 0.7830, 0.0140), (0.435, 0.7900, 0.417, 0.7720, 0.0085), (0.427, 0.7680, 0.422, 0.7640, 0.0010)], corne))
    for s in (1, -1):
        # narine en tube, le long du sillon
        m.add(boudin([(0.0150 * s, 0.255, 0.8580, 0.0020), (0.0165 * s, 0.278, 0.8545, 0.0060), (0.0155 * s, 0.303, 0.8480, 0.0054), (0.0155 * s, 0.307, 0.8465, 0.0010)], lambda t, j, p: mix(ROSE_C, ROSE_S, 0.95 if t > 0.75 else 0.25), n=6, axe=(0, 0, 1), nuance=0.05))
        # sillon entre les plaques de corne : à peine plus sombre qu'elles, sinon il passe de loin pour un bec entrouvert
        m.add(boudin([(0.0235 * s, 0.237, 0.8430, 0.0004), (0.0215 * s, 0.298, 0.8300, 0.0020), (0.0175 * s, 0.361, 0.8190, 0.0020), (0.0165 * s, 0.393, 0.8140, 0.0004)], lambda t, j, p: mix(ROSE, ROSE_S, 0.70), n=4, axe=(1, 0, 0), nuance=0.0))
    return m


def bouche():
    def corne(t, j, p):
        if p.y > 0.373:
            return mix(CORNE, ROSE_S, 0.35 + 0.15 * (j % 2))
        return SUIE if j == 6 else mix(ROSE, ROSE_S, 0.15 + 0.35 * (j in (2, 4)) + 0.10 * (int(t * 7) % 2))
    return lame([(0.196, 0.8365, 0.190, 0.8020, 0.0285), (0.258, 0.8310, 0.254, 0.7990, 0.0250), (0.315, 0.8200, 0.313, 0.7900, 0.0200), (0.367, 0.8090, 0.367, 0.7810, 0.0160), (0.393, 0.8020, 0.391, 0.7780, 0.0110), (0.408, 0.7945, 0.407, 0.7850, 0.0020)], corne, section=BEC_BAS)


def yeux():
    return oeil_rond(0.0120, srgb("#3a2c22"), srgb("#1a1311"), mix(TERRE, SUIE, 0.55), pupille=0.70, reflet=0.30)


# ----------------------------------------------------------------------------- pattes
def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.006, -0.030, 0.350), 0.084), ((x, -0.076, 0.270), 0.062), ((x + 0.003, -0.114, 0.215), 0.036)], k=0, sx=0.92)
    haut = taille(u, 26, 0.0075, blanc, nuance=0.11)
    peau = lambda t, j, p: mix(ROSE, ROSE_S, (0.0 if j in (0, 1, 6) else 0.38) + 0.22 * (int(t * 13) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.003, -0.111, 0.228, 0.0190), (GENOU[0], GENOU[1], GENOU[2], 0.0240), (0.090, -0.111, 0.160, 0.0185), (0.090, -0.082, 0.095, 0.0170), (0.090, -0.062, 0.050, 0.0220)], 3), peau, n=7, axe=(0, 1, 0), nuance=0.07))
    pied_ = palmes(CHEVILLE[0], CHEVILLE[1], CHEVILLE[2], lambda t, j, p: mix(ROSE, ROSE_S, 0.05 if j in (0, 1) else 0.45), ROSE, ROSE_S, GRIFFE, srgb("#7a6a64"), k=0.98,
                   doigts=((2, 0.196, 0.0150), (34, 0.186, 0.0140), (-32, 0.180, 0.0140), (172, 0.026, 0.0110)), griffe_=0.026, creux=0.86)
    return haut, bas, pied_


# ----------------------------------------------------------------------------- queue
def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.190, 0.330), 0.084), ((0, -0.285, 0.288), 0.058), ((0, -0.360, 0.254), 0.030)], k=0, sx=1.08)
    segs[0].add(taille(v, 28, 0.0080, blanc, nuance=0.12))
    eventail(segs, (-0.265, 0.298), (-0.490, 0.182), 0.088, 0.078, lambda u, i: (mix(CREME, IVOIRE, 0.3 + 0.4 * (i % 2)), mix(IVOIRE, OMBRE, 0.35 + 0.3 * (i % 2))),
             lambda dessus, i: mix(IVOIRE, CREME, 0.25 + 0.5 * (i % 2)) if dessus else mix(IVOIRE, OMBRE, 0.45), n=9, k=0.95, creux=0.020, tombe=0.016)
    return segs


# ----------------------------------------------------------------------------- ailes
class TroisSegments(Bouclier):
    """Bouclier d'une aile à trois os : la plaque humérale, le long du dos, recouvre l'avant-bras ; la main dépasse derrière, étroite.

    couture : hauteur (q) du bord de la plaque humérale ; avance : ce qu'elle gagne vers l'arrière ; epais : sa saillie, en part de L."""

    def __init__(self, L, couture=0.40, avance=0.20, epais=0.016, **kw):
        super().__init__(L, **kw)
        self.couture, self.avance, self.epais = couture, avance, epais

    def point(self, a, q, etage=0.0):
        x, y, z, e = super().point(a, q, etage)
        # au-dessus de la couture le bras fait un étage de plus ; vers l'avant, les trois os se rejoignent à l'épaule
        z += self.epais * self.L * pas(self.couture + 0.05, self.couture - 0.03, q) * pas(0.06, 0.24, a) * pas(0.98, 0.74, a)
        # et le poignet, ramené devant, gonfle le bas de l'aile
        z += 0.60 * self.epais * self.L * math.exp(-((a - 0.10) / 0.10) ** 2 - ((q - 0.66) / 0.20) ** 2)
        return x, y, z, e

    def tuile(self, q, large, a0, a1, etage, crete=0.55):
        if etage >= 1.0 and a1 < 0.80:
            if etage % 1.0:             # rangs de la main : jamais par-dessus la plaque humérale
                etage -= 2.0 if q < self.couture + 0.08 else 0.0
            elif q < self.couture:
                a1 += self.avance
        return super().tuile(q, large, a0, a1, etage, crete)

    def primaire(self, i, n):
        t = min(2, 3 * i // n) / 2
        return self.tuile(0.66 - 0.22 * t, 0.56, 0.44, self.pri[0] + (self.pri[1] - self.pri[0]) * t, -0.06 * i, 0.3)


def ailes():
    """Deux lames : dessus noir et brun que l'humérus éclaircit, dessous cendré bordé de suie."""
    entre = lambda a, b, q, e: (lambda t, i: mix(a, b, q + e * (i % 2)))
    S = TroisSegments(0.860, haut=((0.10, 0.090), (0.38, 0.085), (0.67, 0.020), (0.95, -0.075)), avant=((0.10, 0.090), (-0.02, 0.050), (-0.06, -0.040), (-0.030, -0.135), (0.09, -0.205)),
                      bas=((0.09, -0.205), (0.34, -0.240), (0.60, -0.205), (0.92, -0.135)), bout=((0.95, -0.075), (0.995, -0.105), (0.92, -0.135)), bombe=0.20, rentre=(0.24, 0.06), cran=0.0125,
                      rangs=((0.30, 0.58), (0.16, 0.43), (0.05, 0.29)), sec=(0.76, -0.04), pri=(0.93, 1.05))
    bras_ = [(0.082, 0.098, 0.590, 0.034), AILE + (0.048,), (0.200, 0.094, 0.580, 0.041), (0.300, 0.092, 0.606, 0.034), (0.410, 0.098, 0.656, 0.031), (0.510, 0.106, 0.704, 0.030), (0.600, 0.112, 0.735, 0.035), (0.632, 0.112, 0.728, 0.016)]
    main_ = [(0.566, 0.110, 0.718, 0.025), (0.600, 0.112, 0.735, 0.036), (0.800, 0.064, 0.560, 0.025), (0.890, 0.030, 0.436, 0.016), (0.982, -0.008, 0.326, 0.001)]
    sec = [(0.160, -0.075, 0.310), (0.285, -0.082, 0.328), (0.405, -0.086, 0.385), (0.520, -0.086, 0.448)]
    pri = [(0.612, -0.092, 0.448), (0.696, -0.100, 0.388), (0.780, -0.104, 0.318), (0.866, -0.102, 0.262), (0.946, -0.096, 0.208), (1.016, -0.086, 0.166), (1.076, -0.072, 0.142), (1.122, -0.052, 0.142)]
    # l'aile du modèle part un peu vers l'arrière : au repos le jeu la ramène en avant
    c_, s_ = math.cos(RECUL), math.sin(RECUL)
    R = lambda p: p if p[:3] == AILE else (AILE[0] + (p[0] - AILE[0]) * c_ + (p[1] - AILE[1]) * s_, AILE[1] - (p[0] - AILE[0]) * s_ + (p[1] - AILE[1]) * c_) + tuple(p[2:])
    # sur le dessus, la plaque de l'humérus garde l'ivoire du dos ; il se salit puis noircit vers le poignet
    dessus = lambda q: (lambda t, i: mix(mix(IVOIRE, CREME, 0.2 + 0.4 * (i % 2)), mix(CHARBON, BRUN, q + 0.35 * (i % 2)), pas(0.26, 0.52, t)))
    noir = entre(SUIE, CHARBON, 0.10, 0.45)
    bras_, main_, sec, pri = ([R(p) for p in l] for l in (bras_, main_, sec, pri))
    return aile(bras_, main_, sec, pri, (0.092, 0.066, 0.094),
                dict(sec=entre(CENDRE_S, BRUN, 0.15, 0.45), pri=entre(BRUN, CHARBON, 0.35, 0.45), dessus=dessus(0.10), peau=lambda t, j, p: mix(CHARBON, SUIE, 0.10 if j in (0, 1, 7) else 0.55)),
                [(0.70, 0.52, entre(CENDRE, CENDRE_S, 0.05, 0.35), entre(CENDRE, CENDRE_S, 0.15, 0.35), 1), (0.44, 0.33, entre(CENDRE, CREME, 0.15, 0.40), entre(CENDRE, CREME, 0.05, 0.40), 1),
                 (0.74, 0.50, dessus(0.15), noir, -1), (0.50, 0.34, dessus(0.30), noir, -1), (0.28, 0.20, dessus(0.10), noir, -1)],
                [R(p) for p in ((0.560, -0.088, 0.462), (0.622, -0.094, 0.432), (0.684, -0.096, 0.392))], k=0.95, n_sec=8, profil=DOIGT, profil_sec=REMIGE, charniere=(3, 30), pli=S)


def dos():
    """Scapulaires : elles prolongent l'ivoire du dos sur la racine des ailes."""
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.070, 0.672), (0.052, 0.066, 0.656), (-0.052, 0.066, 0.656), (0.092, 0.056, 0.628), (-0.092, 0.056, 0.628),
                                   (0.028, -0.030, 0.600), (-0.028, -0.030, 0.600), (0.074, -0.040, 0.572), (-0.074, -0.040, 0.572), (0.000, -0.110, 0.530), (0.046, -0.120, 0.505), (-0.046, -0.120, 0.505)]):
        plume(g, (x, y, z), (x * 1.12, y - 0.140, z - 0.118), 0.094, (0.6 * x / 0.08, -0.45, 0.85), mix(IVOIRE, CREME, 0.25 + 0.45 * (i % 2)), None, COUVERTURE, graine=i, epais=0.08)
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=6)
    veut = lambda t: not seulement or t in seulement
    x = HANCHE[0]
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.100, 0.130, 0.510)), ("Anchor_arriere_L", HANCHE)])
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
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.056, 0.0), "Foot")])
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
