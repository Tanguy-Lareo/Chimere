"""Ara : modèle définitif, d'après l'artwork 16 (en bas au centre), vu en plein vol. Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (335 px par mètre) : du crâne au croupion 0,46 m, queue 0,60, aile 0,75. Trois couleurs de guerre, passées et
crasseuses : rouge sang séché, ocre de rouille, bleu d'orage. Le bec est un outil à broyer, la face une peau nue rayée de plumules.
"""
from atelier import *
from oiseau import *

A = "ara"

# ----------------------------------------------------------------------------- robe
ROUGE = srgb("#8e3529")
ROUGE_C = srgb("#a34a3b")
SANG = srgb("#4e1f1c")
OCRE = srgb("#a88038")
OCRE_S = srgb("#855c25")
BLEU = srgb("#364e78")
BLEU_C = srgb("#4d6a90")
BLEU_N = srgb("#22304f")
CENDRE = srgb("#8d8172")       # sous-caudales
CENDRE_S = srgb("#5f564c")
PEAU = srgb("#beb2a3")         # face nue
PEAU_S = srgb("#a19182")
OS = srgb("#bdaf96")
OS_S = srgb("#97866a")
SUIE = srgb("#242022")
CHARBON = srgb("#413a3c")
PATTE = srgb("#6e6258")
PATTE_S = srgb("#443c37")
GRIFFE = srgb("#1f1c1d")

HANCHE, GENOU, CHEVILLE = (0.064, -0.040, 0.222), (0.068, -0.088, 0.118), (0.070, -0.012, 0.032)
COU, TETE, QUEUE, CORPS = (0, 0.070, 0.462), (0, 0.100, 0.562), (0, -0.135, 0.205), (0, 0, 0.32)
MACHOIRE = (0, 0.162, 0.578)
Q2, Q3 = (0, -0.195, 0.182), (0, -0.265, 0.160)
DOS = (0, -0.030, 0.448)
AILE, MAIN = (0.080, 0.018, 0.462), (0.340, 0.040, 0.600)
OEIL = (0.0565, 0.1480, 0.6290)
OREILLE = (0.048, 0.092, 0.625)


def rouge(p, n=None):
    """Rouge sang séché : les plans du dessus gardent un peu de feu, le ventre se perd dans la crasse."""
    c = mix(ROUGE, ROUGE_C, 0.20 + 0.45 * ondule(p, 2, 1.6))
    c = mix(c, SANG, 0.35 * pas(0.30, 0.18, p.z) + 0.34 * ondule(p, 6, 0.7))
    if n is not None:
        c = mix(c, SANG, 0.45 * pas(0.0, -0.9, n.z))
    return c


# ----------------------------------------------------------------------------- volumes
def tronc():
    v = Volume()
    v.chain([((0, 0.056, 0.425), 0.108), ((0, 0.032, 0.348), 0.120), ((0, -0.045, 0.262), 0.098), ((0, -0.135, 0.205), 0.056)], k=0, sx=0.94)
    v.ell((0, 0.088, 0.415), (0.076, 0.076, 0.080), k=0.03)                          # jabot
    v.ell((0.056, 0.012, 0.430), (0.050, 0.080, 0.066), k=0.03)                      # épaule
    v.chain([((0, -0.025, 0.440), 0.066), ((0, -0.105, 0.310), 0.056)], k=0.04)      # dos
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.056, 0.455), 0.100), ((0, 0.072, 0.528), 0.088), ((0, 0.092, 0.592), 0.072)], k=0, sx=0.93)
    v.chain([((0, 0.128, 0.540), 0.046), ((0, 0.112, 0.468), 0.056), ((0, 0.080, 0.390), 0.050)], k=0.03)        # gorge pleine
    return v


def crane():
    v = Volume()
    v.ell((0, 0.100, 0.622), (0.0590, 0.078, 0.0600), k=0)
    v.chain([((0, 0.085, 0.565), 0.056), ((0, 0.128, 0.565), 0.050)], k=0.02)
    v.chain([((0, 0.120, 0.630), 0.053), ((0, 0.168, 0.622), 0.046)], k=0.02, sx=0.98)
    v.chain([((0, 0.120, 0.640), 0.042), ((0, 0.178, 0.640), 0.034)], k=0.02, sx=1.05)      # front bombé, qui coiffe le bec
    v.plane((0, 0.186, 0.60), (0, 1, -0.38), k=0.006)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.015)
    return _tout


def visage(p):
    """Positif dans la peau nue : du sourcil à la gorge, arrondie derrière l'œil."""
    if p.x < 0.022:
        return -0.01
    return min(p.y - 0.112 - 4.6 * (p.z - 0.600) ** 2, 0.6480 - 0.55 * max(0.0, 0.142 - p.y) - 0.35 * max(0.0, p.y - 0.165) - p.z, p.z - 0.545 - 0.45 * max(0.0, 0.140 - p.y), 0.02)


def teinte_(p, n):
    if visage(p) > 0:
        return mix(PEAU, PEAU_S, 0.15 + 0.30 * ondule(p, 4, 0.5) + 0.35 * pas(0.2, -0.7, n.z))
    return rouge(p, n)


def zone(p, n):
    return "peau" if visage(p) > 0 else "rouge"


def corps():
    v = tronc()
    m = taille(v, 84, 0.0080, rouge, nuance=0.16, compact=0.16)
    r = plumage(lambda p, n: 0.8 if p.z < 0.40 and p.x > 0.02 and p.y < 0.10 else 0.0, 0.085, 0.056, lambda p: (0, -0.75, -1.0), lambda p: rouge(p), k=0.85, ecart=0.28, leve=0.03, desordre=0.05, pas=(0.55, 0.95))
    m.add(meches(v, r, nuage(v, 0.010), 3, ensemble()))
    return m


def cou():
    v = encolure()
    m = taille(v, 44, 0.0078, teinte_, zone, nuance=0.16, compact=0.08)
    r = plumage(lambda p, n: 1.0 if p.y < 0.030 + 0.40 * (p.z - 0.45) and 0.488 < p.z < 0.580 else 0.0, 0.082, 0.060, lambda p: (0.8 * p.x, -0.85, -1.0), lambda p: rouge(p), k=0.82, ecart=0.28, leve=0.0, desordre=0.04, enfonce=0.008, pas=(0.50, 0.85))
    m.add(meches(v, r, nuage(v, 0.008), 4, ensemble()))
    return m


# ----------------------------------------------------------------------------- tête
def tete():
    v = crane()
    m = taille(v, 84, 0.0048, teinte_, zone, nuance=0.12, compact=0.15, doux=0.4)
    r = plumage(lambda p, n: 1.0 if p.y < 0.075 and 0.570 < p.z < 0.655 else 0.0, 0.060, 0.052, lambda p: (0, -0.9, -1.0), lambda p: rouge(p), k=0.85, ecart=0.25, leve=0.02, enfonce=0.010, pas=(0.46, 0.76))
    m.add(meches(v, r, nuage(v, 0.006), 5, ensemble()))

    def corne(t, j, p):
        if p.z < 0.526 or (j in (3, 4) and t < 0.62) or (t < 0.22 and p.z < 0.602):
            return mix(SUIE, CHARBON, 0.45 if j in (0, 6) else 0.12)
        return mix(OS, OS_S, (0.05 if j in (0, 6) else 0.30) + 0.45 * pas(0.550, 0.526, p.z) + 0.12 * (int(t * 9) % 2))
    # le croc du dessus : aussi haut que long, il plonge devant la mandibule
    m.add(lame([(0.160, 0.6440, 0.152, 0.5920, 0.0340), (0.202, 0.6450, 0.178, 0.5900, 0.0350), (0.226, 0.6330, 0.190, 0.5820, 0.0335), (0.240, 0.6120, 0.196, 0.5700, 0.0295),
                (0.247, 0.5860, 0.199, 0.5560, 0.0245), (0.246, 0.5600, 0.202, 0.5440, 0.0185), (0.240, 0.5310, 0.206, 0.5260, 0.0115), (0.229, 0.5050, 0.209, 0.5030, 0.0055), (0.216, 0.4880, 0.210, 0.4900, 0.0008)], corne, nuance=0.05))
    for s in (1, -1):
        # rides de plumules rouge sombre sur la peau nue
        for i, (y0, z0, y1, z1) in enumerate([(0.134, 0.606, 0.170, 0.598), (0.136, 0.594, 0.168, 0.583), (0.140, 0.581, 0.166, 0.568), (0.146, 0.567, 0.166, 0.555)]):
            pts = []
            for q in range(4):
                y, z = y0 + (y1 - y0) * q / 3, z0 + (z1 - z0) * q / 3
                x = v.poser((0.060, y, z))[0][0]
                pts.append((s * (x + 0.0004), y, z, 0.0011 if 0 < q < 3 else 0.0003))
            m.add(boudin(pts, lambda t, j, p: mix(SANG, ROUGE, 0.35), n=4, axe=(1, 0, 0), nuance=0.0))
    return m


def bouche():
    """Mandibule noire, courte et profonde : un étau."""
    return lame([(0.142, 0.600, 0.138, 0.552, 0.0325), (0.161, 0.592, 0.156, 0.537, 0.0340), (0.179, 0.583, 0.176, 0.530, 0.0300), (0.191, 0.570, 0.190, 0.534, 0.0220), (0.200, 0.557, 0.199, 0.544, 0.0110), (0.204, 0.551, 0.204, 0.549, 0.0010)],
                lambda t, j, p: mix(SUIE, CHARBON, 0.20 + 0.45 * (j in (1, 5)) + 0.12 * (int(t * 5) % 2)), section=BEC_BAS)


def yeux():
    return oeil_rond(0.0105, srgb("#b7ab72"), srgb("#5e5630"), mix(PEAU_S, SUIE, 0.20), pupille=0.44)


# ----------------------------------------------------------------------------- pattes
def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, -0.014, 0.236), 0.062), ((x, -0.048, 0.176), 0.048), ((x + 0.003, -0.080, 0.128), 0.027)], k=0)
    haut = taille(u, 26, 0.0058, rouge, nuance=0.14)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.122 < p.z < 0.200 else 0.0, 0.064, 0.040, lambda p: (0.10 * (p.x - x) / 0.05, -0.30, -1.0), lambda p: rouge(p), k=0.75, ecart=0.30, leve=0.06, pas=(0.50, 0.80)), nuage(u, 0.007), 6))
    ecaille_ = lambda t, j, p: mix(PATTE, PATTE_S, (0.05 if j in (0, 1, 6) else 0.45) + 0.40 * (int(t * 11) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.002, -0.076, 0.142, 0.0130), (GENOU[0], GENOU[1], GENOU[2], 0.0170), (0.069, -0.058, 0.086, 0.0140), (0.070, -0.027, 0.052, 0.0140), (0.070, -0.012, 0.032, 0.0165)], 2), ecaille_, n=7, axe=(0, 1, 0), nuance=0.07))
    # deux doigts devant, deux derrière, griffes noires en crochet
    return haut, bas, pied(0.070, CHEVILLE[1], CHEVILLE[2], ecaille_, GRIFFE, srgb("#4d4745"), k=0.82, doigts=((12, 0.102, 0.0150), (-26, 0.096, 0.0145), (164, 0.070, 0.0140), (-150, 0.064, 0.0135)), griffe_=0.056)


# ----------------------------------------------------------------------------- queue
def queue():
    """Longues lames étagées : rouges au milieu, bleues dehors, sous-caudales couleur de cendre."""
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.112, 0.216), 0.055), ((0, -0.175, 0.188), 0.040), ((0, -0.240, 0.168), 0.022)], k=0, sx=1.05)
    segs[0].add(taille(v, 28, 0.0055, lambda p, n: rouge(p, n) if p.y > -0.125 else mix(BLEU, BLEU_N, 0.35) if p.z > 0.186 + 0.42 * (p.y + 0.18) else mix(CENDRE, CENDRE_S, 0.35), nuance=0.12))
    n = np.array((0, -0.26, 0.97))
    L_ = [(0.0, 0.50), (0.18, 0.86), (0.45, 1.0), (0.72, 0.86), (0.90, 0.46)]
    #        demi-écart, y du bout, z du bout, largeur, bleu ?
    for i, (x, y, z, w, b) in enumerate([(0.0, -0.745, 0.046, 0.054, 0), (0.066, -0.700, 0.050, 0.052, 0), (0.104, -0.590, 0.066, 0.050, 0), (0.140, -0.500, 0.084, 0.046, 1), (0.158, -0.420, 0.102, 0.044, 1), (0.160, -0.345, 0.122, 0.042, 1)]):
        for s in ((1, -1) if x else (1,)):
            d = 0.016 * (s < 0) * (i in (1, 3))
            c = mix(BLEU, BLEU_C, 0.15 + 0.3 * (i % 2)) if b else mix(ROUGE, ROUGE_C, 0.15 + 0.25 * (i % 2))
            plume(segs[1 if b else 2], (0.18 * x * s, -0.175 - 0.012 * (5 - i) * 0.5, 0.186 - 0.0030 * i), (x * s, y + d, z), w, n + np.array((0.9 * x * s / 0.14, 0, 0)), c, mix(c, BLEU_N if b else SANG, 0.12), L_, graine=i + 7 * (s < 0), epais=0.06)
    # couvertures : bleues dessus, cendrées dessous
    for i in range(5):
        u = (i - 2) / 2
        plume(segs[1], (0.030 * u, -0.140, 0.222 - 0.012 * abs(u)), (0.058 * u, -0.300 + 0.03 * abs(u), 0.176 - 0.012 * abs(u)), 0.050, n + np.array((0.5 * u, 0, 0)), mix(BLEU, BLEU_C, 0.2 + 0.4 * (i % 2)), None, COUVERTURE, graine=i, epais=0.08)
        plume(segs[1], (0.030 * u, -0.135, 0.170), (0.056 * u, -0.335 + 0.04 * abs(u), 0.116 + 0.008 * abs(u)), 0.054, (0.5 * u, 0.2, -1.0), mix(CENDRE, CENDRE_S, 0.10 + 0.40 * (i % 2)), None, COUVERTURE, graine=i + 9, epais=0.08)
    return segs


# ----------------------------------------------------------------------------- ailes
def ailes():
    """Trois bandes : épaule rouge, couvertures ocre, rémiges bleues, plus sombres vers la main."""
    entre = lambda a, b, q, e: (lambda t, i: mix(a, b, q + e * (i % 2)))
    S = Bouclier(0.490, bas=((0.09, -0.270), (0.34, -0.310), (0.62, -0.285), (0.88, -0.195)), biais=0.25, sec=(0.94, -0.06), pri=(0.93, 1.03), rangs=((0.32, 0.70), (0.18, 0.50), (0.04, 0.40)))
    bras_ = [(0.058, 0.018, 0.446, 0.030), AILE + (0.044,), (0.142, 0.016, 0.484, 0.044), (0.208, 0.018, 0.518, 0.040), (0.278, 0.028, 0.566, 0.037), MAIN + (0.038,), (0.372, 0.040, 0.594, 0.016)]
    main_ = [(0.312, 0.038, 0.586, 0.024), MAIN + (0.039,), (0.446, 0.016, 0.556, 0.031), (0.512, -0.008, 0.498, 0.017), (0.572, -0.034, 0.428, 0.001)]
    sec = [(0.130, -0.155, 0.200), (0.216, -0.162, 0.178), (0.298, -0.166, 0.170), (0.366, -0.168, 0.170)]
    pri = [(0.440, -0.172, 0.158), (0.524, -0.182, 0.140), (0.602, -0.190, 0.138), (0.676, -0.196, 0.156), (0.728, -0.194, 0.200), (0.758, -0.186, 0.268), (0.766, -0.166, 0.350), (0.742, -0.140, 0.430)]
    bleu, bleu_n, jaune, rouge_ = entre(BLEU, BLEU_C, 0.05, 0.40), entre(BLEU_N, BLEU, 0.25, 0.45), entre(OCRE, OCRE_S, 0.05, 0.35), entre(ROUGE, ROUGE_C, 0.10, 0.45)
    roux = lambda t, i: mix(jaune(t, i), ROUGE_C, 0.55 * pas(0.60, 1.0, t))
    dessus = lambda t, i: mix(BLEU_N, BLEU, 0.45 + 0.35 * (i % 2))
    B, M = aile(bras_, main_, sec, pri, (0.088, 0.070, 0.092),
                dict(sec=bleu, pri=bleu_n, dessus=dessus, peau=lambda t, j, p: mix(ROUGE, ROUGE_C, 0.65 if j in (0, 1, 7) else 0.25)),
                [(0.62, 0.42, jaune, roux, 1), (0.40, 0.27, rouge_, rouge_, 1), (0.24, 0.17, rouge_, rouge_, 1),
                 (0.72, 0.52, jaune, jaune, -1), (0.48, 0.34, rouge_, rouge_, -1), (0.26, 0.20, rouge_, rouge_, -1)],
                [(0.428, -0.158, 0.188), (0.486, -0.162, 0.188), (0.540, -0.160, 0.206)], k=0.88, n_sec=7, profil=DOIGT, profil_sec=REMIGE, charniere=(4, 45), pli=S)
    return B, M


def dos():
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.002, 0.485), (0.046, 0.004, 0.472), (-0.046, 0.004, 0.472), (0.078, -0.002, 0.455), (-0.078, -0.002, 0.455), (0.024, -0.072, 0.442), (-0.024, -0.072, 0.442), (0.060, -0.078, 0.415), (-0.060, -0.078, 0.415), (0.000, -0.110, 0.400)]):
        plume(g, (x, y, z), (x * 1.12, y - 0.080, z - 0.128), 0.080, (0.6 * x / 0.07, -0.72, 0.70), mix(ROUGE, ROUGE_C, 0.20 + 0.45 * (i % 2)), None, COUVERTURE, graine=i, epais=0.09)
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=12, roll=4)
    veut = lambda t: not seulement or t in seulement
    x = HANCHE[0]
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.082, 0.085, 0.380)), ("Anchor_arriere_L", HANCHE)])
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
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, (x,) + GENOU[1:], "Upper"), ("Foot", p, (x,) + CHEVILLE[1:], "Lower")], [("FootTip", (x, CHEVILLE[1] + 0.024, 0.0), "Foot")])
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
