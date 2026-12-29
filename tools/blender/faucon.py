"""Faucon pèlerin : modèle définitif, d'après l'artwork 12 (en haut à droite, en vol). Repère commun : x gauche, y avant, z haut, sol z = 0.

L'artwork le montre en vol ; il est modelé posé et dressé, le jeu le couche et l'étend. Corps en fuseau, tête plate, main de l'aile
plus longue que le bras : la faux vient des primaires, dont les bouts s'alignent sur le bord d'attaque.
"""
from atelier import *
from oiseau import *
from oiseau import _hasard

A = "faucon"

ARDOISE = srgb("#474857")
BLEU = srgb("#5f6072")
CAPUCHON = srgb("#2b2a35")
CREME = srgb("#ab937f")
VENTRE = srgb("#8f7b6d")
BARRE = srgb("#2f2b30")
OMBRE = srgb("#6b5d55")
TAUPE = srgb("#75655b")
BRUN = srgb("#4b413e")
SOMBRE = srgb("#332f31")
JAUNE = srgb("#cf9a35")
OCRE = srgb("#a06f22")
BEC = srgb("#6d727b")
CORNE = srgb("#1d1c21")
GLOBE = srgb("#0a0808")

HANCHE, GENOU, CHEVILLE = (0.048, -0.010, 0.205), (0.052, -0.078, 0.110), (0.054, 0.002, 0.026)
COU, TETE, QUEUE, CORPS = (0, 0.056, 0.378), (0, 0.078, 0.424), (0, -0.108, 0.180), (0, 0, 0.28)
MACHOIRE = (0, 0.122, 0.436)
Q2, Q3 = (0, -0.150, 0.152), (0, -0.190, 0.124)
DOS = (0, -0.012, 0.362)
AILE, MAIN = (0.056, 0.024, 0.368), (0.212, 0.050, 0.446)
OEIL = (0.0365, 0.1165, 0.4590)
OREILLE = (0.034, 0.090, 0.485)
FAUX = [(0.0, 0.42), (0.28, 0.88), (0.38, 0.95), (0.46, 1.0), (0.54, 0.97), (0.62, 0.90), (0.70, 0.78), (0.78, 0.62), (0.86, 0.42)]     # primaire en lame, barrée à pas régulier
LARGE = [(0.0, 0.45), (0.36, 0.90), (0.46, 0.96), (0.56, 1.0), (0.66, 1.0), (0.76, 0.96), (0.86, 0.80)]      # secondaire barrée au même pas


def ligne(z):
    """Limite entre le manteau ardoise (derrière) et le ventre barré (devant)."""
    return float(courbe([(0.12, -0.125), (0.18, -0.090), (0.25, -0.028), (0.32, 0.022), (0.38, 0.050), (0.44, 0.070)])(z))


def manteau(p):
    return mix(ARDOISE, BLEU, 0.45 + 0.45 * ondule(p, 1, 0.6))


def ventre(p):
    c = mix(VENTRE, CREME, 0.30 + 0.35 * ondule(p, 2, 0.6) + 0.45 * pas(0.335, 0.385, p.z))
    return mix(c, OMBRE, 0.45 * pas(0.23, 0.16, p.z))


def robe(p):
    d = p.y - ligne(p.z) + 0.008 * ondule(p, 3, 0.5)
    return ventre(p) if d > 0.010 else manteau(p) if d < -0.006 else mix(ARDOISE, OMBRE, 0.55)


def tronc():
    v = Volume()
    v.chain([((0, 0.052, 0.352), 0.066), ((0, 0.022, 0.300), 0.074), ((0, -0.040, 0.238), 0.060), ((0, -0.108, 0.180), 0.034)], k=0, sx=1.0)
    v.ell((0.042, 0.026, 0.345), (0.034, 0.052, 0.048), k=0.03)
    v.chain([((0, 0.020, 0.378), 0.048), ((0, -0.032, 0.300), 0.048), ((0, -0.105, 0.195), 0.030)], k=0.04)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.054, 0.375), 0.062), ((0, 0.066, 0.400), 0.051), ((0, 0.076, 0.420), 0.043)], k=0)
    return v


def crane():
    v = Volume()
    v.ell((0, 0.092, 0.453), (0.0445, 0.054, 0.041), k=0)
    v.chain([((0, 0.118, 0.449), 0.0300), ((0, 0.140, 0.4475), 0.0190)], k=0.014, sx=1.0)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.025)
        _tout.ajoute(crane(), 0.015)
    return _tout


def barres(g, vol, rangs, tour, ou, large, haut, ecart):
    """Barres du plumage : petits arcs sombres couchés en travers, en rangs décalés, posés « ecart » au-dessus de la peau (sur les plumes).

    rangs : (z, y, x) du centre de chaque rang ; tour : demi-angle couvert de part et d'autre de l'avant. Quatre triangles par barre."""
    tire = lambda a, b: 2 * _hasard(Vector((a * 0.37, b * 0.53, 0.3))) - 1
    for k, (z, y, x) in enumerate(rangs):
        R = abs(vol.poser((x, y + 0.2, z))[0][1] - y)
        dt = 0.0285 / max(R, 0.030)
        for i in range(-12, 13):
            th = dt * (i + 0.5 * (k % 2)) + 0.16 * dt * tire(k, i)
            if abs(th) > tour:
                continue
            p, n = vol.poser((x + 0.12 * math.sin(th), y + 0.12 * math.cos(th), z + 0.0022 * tire(i, k)))
            q = Vector(p)
            if not ou(q):
                continue
            n = Vector(n)
            s = Vector((0, 0, 1)).cross(n).normalized()
            h = n.cross(s)                                          # vers le haut, dans le plan de la peau
            e = 1 + 0.22 * tire(i + 3, k)
            W, H = large(q) * e / 2, haut(q)
            c = q + n * ecart
            # tiret à bouts pointus, à peine arqué
            v = [g.vert(c + s * (W * a) + h * (H * b) - n * (0.0014 * abs(a)), BARRE) for a, b in ((-1, -0.22), (-0.45, 0.42), (0.45, 0.46), (1, -0.18), (0.40, -0.38), (-0.50, -0.42))]
            for a, b in ((1, 2), (2, 3), (3, 4), (4, 5)):
                t = mix(BARRE, OMBRE, 0.10 + 0.12 * (a < 3))
                g.fc[len(g.f)] = [tuple(t[:3]) + (0.5,)] * 3
                ids = (v[0], v[a], v[b])
                pa, pb, pc = (Vector(g.v[j]) for j in ids)
                g.face(ids if (pb - pa).cross(pc - pa).dot(n) > 0 else (ids[0], ids[2], ids[1]), POIL)


def corps():
    v = tronc()
    m = fini(v, 420, 0.006, lambda p, n: mix(robe(p), OMBRE, 0.2), doux=0.7, regul=0.0, nuance=0.08)
    # ventre lisse, taillé à facettes comme sur l'artwork : les plumes ne couvrent que le manteau et mordent sur les flancs
    r = plumage(lambda p, n: 1.0 if p.z < 0.40 and p.y < ligne(p.z) + 0.004 else 0.0, 0.080, 0.056, lambda p: (0.1 * p.x / 0.06, -0.70 - 0.4 * pas(0.03, -0.04, p.y), -1.0), lambda p: robe(Vector((p.x, min(p.y, ligne(p.z) - 0.012), p.z))), k=0.72, ecart=0.20, leve=0.0, desordre=0.04, pas=(0.46, 0.78), colle=1.0, enfonce=0.006)
    m.add(meches(v, r, nuage(v, 0.007), 3, ensemble()))
    # barres du ventre : larges sur les flancs, réduites à des gouttes en haut du poitrail
    axe = courbe([(0.18, -0.100), (0.24, -0.040), (0.30, 0.012), (0.36, 0.040)])
    barres(m, ensemble(), [(z, float(axe(z)), 0.0) for z in np.arange(0.164, 0.366, 0.0118)], 1.75, lambda p: p.y > ligne(p.z) + 0.010,
           lambda p: 0.0240 - 0.0130 * pas(0.305, 0.350, p.z), lambda p: 0.0090 + 0.0010 * pas(0.305, 0.350, p.z), 0.0030)
    return m


def limite(p):
    """Bord inférieur du capuchon, positif dans le noir : nuque, pointe derrière la joue, joue claire, moustache sous l'œil, gorge."""
    u = p.y - 0.092
    lim = float(courbe([(-0.070, -0.090), (-0.036, -0.046), (-0.027, -0.030), (-0.021, -0.008), (-0.013, 0.001), (-0.003, -0.001), (0.0025, -0.012), (0.0052, -0.028), (0.0115, -0.043),
                        (0.022, -0.044), (0.0295, -0.022), (0.034, -0.0085), (0.060, -0.007)])(u))
    return (p.z - 0.453 - lim) * 0.6


def cou():
    v = encolure()

    bord = courbe([(0.36, 0.044), (0.40, 0.056), (0.44, 0.070), (0.48, 0.085)])

    def col(p):
        if p.z > 0.404 and p.y > 0.066 and limite(p) > 0:
            return mix(CAPUCHON, CORNE, 0.3)                    # bas de la moustache et pointe de la nuque
        d = p.y - float(bord(p.z)) + 0.005 * ondule(p, 5, 0.4)
        return mix(CREME, VENTRE, 0.25 + 0.35 * ondule(p, 2, 0.5)) if d > 0 else mix(manteau(p), CAPUCHON, 0.55 * pas(0.385, 0.420, p.z))
    m = fini(v, 180, 0.006, lambda p, n: mix(col(p), OMBRE, 0.15), doux=0.7, regul=0.0, nuance=0.08)
    r = plumage(lambda p, n: 1.0 if (0.345 if p.y > 0.03 else 0.365) < p.z < 0.408 and p.y < float(bord(p.z)) + 0.004 else 0.0, 0.042, 0.038, lambda p: (0.1 * p.x / 0.05, -0.80, -1.0), lambda p: col(Vector((p.x, min(p.y, float(bord(p.z)) - 0.012), p.z))), k=0.72, ecart=0.22, leve=0.0, desordre=0.04, pas=(0.44, 0.76), colle=1.0, enfonce=0.006)
    m.add(meches(v, r, nuage(v, 0.006), 4, ensemble()))
    return m


def tete():
    v = crane()

    def face(p, n):
        if limite(p) <= 0:
            return mix(CREME, VENTRE, 0.15 + 0.30 * ondule(p, 4, 0.5))
        if p.y > 0.133 and 0.447 < p.z < 0.468:
            return mix(TAUPE, CAPUCHON, 0.35)                  # lores, entre l'œil et la cire
        c = mix(CAPUCHON, ARDOISE, 0.75 * pas(0.468, 0.482, p.z) * (0.6 + 0.4 * ondule(p, 6, 0.6)))
        return mix(c, CORNE, 0.45 * pas(0.452, 0.440, p.z))
    m = fini(v, 520, 0.0026, face, doux=0.4, nuance=0.10, regul=0.05, limites=[(limite, 0.10, 0.006)])
    # bec : cire jaune enflée, puis corne bleutée en crochet court
    axe = lisse([(0, 0.137, 0.4530, 0.0130), (0, 0.153, 0.4540, 0.0137), (0, 0.167, 0.4515, 0.0126), (0, 0.178, 0.4445, 0.0094), (0, 0.1825, 0.4340, 0.0056), (0, 0.1795, 0.4190, 0.0004)], 2)

    def corne(t, j, p):
        if p.y < 0.1645 + 0.35 * (p.z - 0.448) and p.z > 0.436:
            return mix(JAUNE, OCRE, 0.45 if j in (2, 3, 4) else 0.05)
        return mix(mix(BEC, srgb("#8d929b"), 0.4 if j in (0, 1, 7) else 0.0), CORNE, pas(0.50, 0.85, t))
    sec = [(1.0, 0.0), (0.72, 0.46), (0.05, 0.70), (-0.80, 0.62), (-0.98, 0.0), (-0.80, -0.62), (0.05, -0.70), (0.72, -0.46)]
    m.add(boudin(axe, corne, section=sec, axe=(0, 0, 1), nuance=0.05))
    for s in (1, -1):
        m.add(boudin([(0.0330 * s, 0.120, 0.4395, 0.0006), (0.0295 * s, 0.128, 0.4402, 0.0027), (0.0210 * s, 0.141, 0.4415, 0.0035), (0.0125 * s, 0.154, 0.4425, 0.0038), (0.0065 * s, 0.167, 0.4420, 0.0006)],
                     lambda t, j, p: mix(JAUNE, OCRE, 0.15), n=5, axe=(0, 0, 1), nuance=0.05))
        m.add(boudin([(0.0078 * s, 0.1535, 0.4545, 0.0005), (0.0088 * s, 0.1560, 0.4555, 0.0025), (0.0084 * s, 0.1590, 0.4562, 0.0022), (0.0074 * s, 0.1612, 0.4566, 0.0004)], lambda t, j, p: CORNE, n=5, axe=(1, 0, 0), nuance=0.0))
        # arcade : l'auvent d'os qui durcit le regard
        m.add(boudin(lisse([(0.0215 * s, 0.1390, 0.4640, 0.0010), (0.0310 * s, 0.1300, 0.4690, 0.0044), (0.0385 * s, 0.1170, 0.4735, 0.0056), (0.0415 * s, 0.1010, 0.4745, 0.0044), (0.0400 * s, 0.0840, 0.4740, 0.0008)], 2),
                     lambda t, j, p: mix(CAPUCHON, ARDOISE, 0.45 if j in (0, 1) else 0.0), n=6, plat=0.7, axe=(1, 0, 0), mat=POIL, nuance=0.08))
    r = plumage(lambda p, n: 1.0 if limite(p) > 0.004 and p.y < 0.072 else 0.0, 0.040, 0.034, lambda p: (0.3 * p.x / 0.05, -1.0, -0.75), lambda p: mix(CAPUCHON, ARDOISE, 0.35 + 0.5 * ondule(p, 7, 0.6)), k=0.8, ecart=0.24, leve=0.0, enfonce=0.007, courbure=0.06, desordre=0.04, pas=(0.42, 0.70))
    m.add(meches(v, r, nuage(v, 0.004), 5, ensemble()))
    return m


def bouche():
    v = Volume()
    v.chain([((0.005, 0.118, 0.4300), 0.0105), ((0, 0.136, 0.4320), 0.0082)], k=0, sx=1.15)
    v.tranche(lambda p: 0.4385 - p[..., 2], k=0.001)
    m = fini(v, 60, 0.0022, lambda p, n: mix(CORNE, srgb("#7a3a34"), 0.5) if n.z > 0.8 else mix(CREME, VENTRE, 0.3), doux=0.4, nuance=0.06)
    sec = [(0.70, 0.62), (0.70, -0.62), (-0.35, -0.95), (-0.95, 0.0), (-0.35, 0.95)]
    m.add(boudin([(0, 0.132, 0.4360, 0.0074), (0, 0.148, 0.4362, 0.0078), (0, 0.160, 0.4366, 0.0064), (0, 0.168, 0.4370, 0.0040), (0, 0.1730, 0.4378, 0.0005)],
                 lambda t, j, p: CORNE if j == 0 else mix(JAUNE, OCRE, 0.35) if p.y < 0.150 else mix(BEC, CORNE, 0.30), section=sec, axe=(0, 0, 1), nuance=0.05))
    return m


def yeux():
    """Globe sombre et bombé, serti dans un anneau de peau jaune."""
    n, g = 12, Geo()

    def tour(r, x, col):
        return [g.vert((x, r * math.cos(2 * math.pi * k / n), 0.94 * r * math.sin(2 * math.pi * k / n)), col) for k in range(n)]

    def bande(p, q, col):
        for k in range(n):
            m = (k + 1) % n
            for ids in ((p[k], q[k], q[m]), (p[k], q[m], p[m])):
                g.fc[len(g.f)] = col(k)
                g.face(ids, DUR)
    haut = lambda k: max(0.0, math.sin(2 * math.pi * (k + 0.5) / n))
    c = g.vert((0.0060, 0, 0), GLOBE)
    a, b, d = tour(0.0036, 0.0056, GLOBE), tour(0.0078, 0.0040, GLOBE), tour(0.0112, 0.0008, GLOBE)
    for k in range(n):
        g.fc[len(g.f)] = GLOBE
        g.face((c, a[k], a[(k + 1) % n]), DUR)
    bande(a, b, lambda k: srgb("#7d8086") if k == 3 else mix(GLOBE, srgb("#33241d"), 0.25 + 0.4 * haut(k)))
    bande(b, d, lambda k: mix(GLOBE, srgb("#3d2a20"), 0.35 + 0.4 * haut(k)))
    e, h, l = tour(0.0108, 0.0022, JAUNE), tour(0.0132, 0.0026, JAUNE), tour(0.0156, -0.0030, JAUNE)
    bande(e, h, lambda k: mix(JAUNE, OCRE, 0.05 + 0.25 * (k % 2)))
    bande(h, l, lambda k: mix(JAUNE, OCRE, 0.45 + 0.25 * (k % 2)))
    return g


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, 0.000, 0.202), 0.044), ((x, -0.040, 0.158), 0.034), ((x + 0.003, -0.070, 0.122), 0.019)], k=0)
    haut = fini(u, 130, 0.005, lambda p, n: mix(ventre(p), OMBRE, 0.10), doux=0.5, regul=0.0, nuance=0.08)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.104 < p.z < 0.140 else 0.0, 0.046, 0.036, lambda p: (0.10 * (p.x - x) / 0.05, -0.45, -1.0), ventre, k=0.70, ecart=0.20, leve=0.0, pas=(0.42, 0.72), colle=1.0, enfonce=0.006), nuage(u, 0.006), 6))
    axe = courbe([(0.12, -0.070), (0.16, -0.038), (0.24, 0.000)])
    barres(haut, u, [(z, float(axe(z)), x) for z in np.arange(0.122, 0.236, 0.0150)], 3.0, lambda p: p.x > x - 0.020, lambda p: 0.0215, lambda p: 0.0088, 0.0032)
    c = lambda t, j, p: mix(JAUNE, OCRE, (0.05 if j in (0, 1, 6) else 0.50) + 0.20 * (int(t * 9) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.002, -0.066, 0.138, 0.0130), GENOU + (0.0140,), (0.0530, -0.050, 0.080, 0.0108), (0.054, -0.018, 0.048, 0.0104), (0.054, 0.002, 0.026, 0.0125)], 2), c, n=7, axe=(0, 1, 0), nuance=0.06))
    return haut, bas, pied(0.054, CHEVILLE[1], CHEVILLE[2], lambda t, j, p: mix(JAUNE, OCRE, 0.15 if j in (0, 1) else 0.55), CORNE, srgb("#55525a"), k=0.70, doigts=((2, 0.090, 0.0135), (44, 0.074, 0.0125), (-42, 0.074, 0.0125), (177, 0.052, 0.0135)), griffe_=0.046)


def queue():
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.092, 0.194), 0.036), ((0, -0.148, 0.156), 0.027), ((0, -0.190, 0.126), 0.016)], k=0, sx=1.1)
    segs[0].add(fini(v, 60, 0.005, lambda p, n: mix(OMBRE, BRUN, 0.4), doux=0.5, nuance=0.08))
    segs[0].add(meches(v, plumage(lambda p, n: 1.0, 0.060, 0.040, lambda p: (0.3 * p.x / 0.05, -1.0, -0.66), lambda p: manteau(p) if p.z > 0.158 - 0.65 * (-0.145 - p.y) else mix(VENTRE, OMBRE, 0.4), k=0.72, ecart=0.22), nuage(v, 0.005), 2))
    eventail(segs, (-0.135, 0.170), (-0.345, 0.030), 0.094, 0.046, lambda u, i: (SOMBRE, mix(SOMBRE, ARDOISE, 0.45)), lambda dessus, i: mix(ARDOISE, BLEU, 0.3 + 0.5 * (i % 2)) if dessus else mix(OMBRE, TAUPE, 0.4),
             n=10, k=0.66, creux=0.014, tombe=0.036, barre=(mix(ARDOISE, BLEU, 0.75), mix(TAUPE, OMBRE, 0.2)))
    return segs


def ailes():
    ton = lambda a, b, q: (lambda t, i: mix(a, b, q + 0.12 * (i % 2)))
    bleu = lambda q: (lambda t, i: mix(ARDOISE, BLEU, q + 0.35 * (i % 2)))
    return aile(
        [(0.040, 0.026, 0.356, 0.018), AILE + (0.026,), (0.098, 0.018, 0.378, 0.027), (0.140, 0.010, 0.394, 0.024), (0.180, 0.030, 0.424, 0.022), MAIN + (0.023,), (0.232, 0.050, 0.444, 0.010)],
        [(0.194, 0.048, 0.438, 0.015), MAIN + (0.024,), (0.296, 0.022, 0.378, 0.018), (0.350, -0.004, 0.306, 0.011), (0.408, -0.040, 0.222, 0.001)],
        [(0.084, -0.098, 0.206), (0.135, -0.103, 0.194), (0.182, -0.105, 0.192), (0.222, -0.102, 0.200)],
        [(0.246, -0.102, 0.206), (0.278, -0.112, 0.184), (0.312, -0.120, 0.162), (0.348, -0.126, 0.142), (0.386, -0.128, 0.125), (0.424, -0.124, 0.114), (0.460, -0.112, 0.112), (0.488, -0.094, 0.122), (0.500, -0.072, 0.146)],
        (0.054, 0.056, 0.050),
        dict(sec=ton(BRUN, TAUPE, 0.05), pri=ton(BRUN, SOMBRE, 0.05), dessus=bleu(0.15), barre=(mix(TAUPE, OMBRE, 0.15), mix(ARDOISE, BLEU, 0.75)),
             peau=lambda t, j, p: mix(ARDOISE, BLEU, 0.75) if j in (0, 1, 2, 7) else mix(OMBRE, BRUN, 0.4)),
        [(0.60, 0.46, ton(BRUN, TAUPE, 0.2), ton(BRUN, TAUPE, 0.4), 1), (0.42, 0.31, ton(OMBRE, BRUN, 0.3), ton(OMBRE, BRUN, 0.2), 1), (0.25, 0.18, ton(OMBRE, TAUPE, 0.2), ton(TAUPE, OMBRE, 0.2), 1),
         (0.60, 0.48, bleu(0.05), bleu(0.0), -1), (0.41, 0.33, bleu(0.30), bleu(0.25), -1), (0.23, 0.19, bleu(0.55), bleu(0.50), -1)],
        [(0.240, -0.102, 0.214), (0.268, -0.106, 0.212), (0.296, -0.106, 0.220)], k=0.62, profil=FAUX, profil_sec=LARGE, charniere=(5, 52), alule=((0.262, 0.040, 0.424), (0.372, -0.012, 0.300), mix(ARDOISE, SOMBRE, 0.5)), pli=Bouclier(0.415, hauteur=0.86))


def dos():
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.012, 0.412), (0.032, 0.008, 0.400), (-0.032, 0.008, 0.400), (0.054, 0.002, 0.382), (-0.054, 0.002, 0.382),
                                   (0.018, -0.042, 0.352), (-0.018, -0.042, 0.352), (0.045, -0.048, 0.334), (-0.045, -0.048, 0.334)]):
        plume(g, (x, y, z), (x * 1.10, y - 0.082, z - 0.084), 0.050, (0.6 * x / 0.054, -0.66, 0.70), mix(ARDOISE, BLEU, 0.20 + 0.5 * (i % 2)), None, COUVERTURE, graine=i, epais=0.08)
    return g


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=17, roll=6)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.058, 0.070, 0.310)), ("Anchor_arriere_L", HANCHE)])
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
