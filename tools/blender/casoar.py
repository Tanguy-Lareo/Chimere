"""Casoar : modèle définitif, d'après l'artwork 16 (en bas à gauche). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (277 px d'origine par mètre) : casque 1,55 m, œil 1,31, dos 1,19, bas des plumes 0,30 à 0,60, talon 0,40.
Une masse de plumes noires sur deux colonnes d'écailles, un cou nu bleu et rouge, un casque de corne : il ne vole pas, il éventre.
"""
from atelier import *
from oiseau import *
from oiseau import _hasard

A = "casoar"

# Le noir n'est jamais noir : trois ardoises, pour que chaque lame garde ses deux pans même au crépuscule.
NOIR = srgb("#2f2b2c")
ARDOISE = srgb("#484244")
REFLET = srgb("#605a5b")
FOND = srgb("#221e20")
CIEL = srgb("#7fb0bf")
AZUR = srgb("#4f86ad")
BLEU = srgb("#3f58a0")
BLEU_S = srgb("#2c3a70")
ROUGE = srgb("#b4453a")
ROUGE_C = srgb("#cb6a58")
SANG = srgb("#7e2b2a")
CASQUE = srgb("#7c6350")
CASQUE_C = srgb("#a88f78")
CASQUE_S = srgb("#4f3f35")
MASQUE = srgb("#37322f")
BEC = srgb("#4a4441")
BEC_C = srgb("#857a6c")
CUIR = srgb("#7d6f62")
CUIR_C = srgb("#968877")
CUIR_S = srgb("#4d443d")
GRIFFE = srgb("#3b393d")
GRIFFE_C = srgb("#8a8a8e")

HANCHE, GENOU, CHEVILLE = (0.105, 0.020, 0.720), (0.110, -0.050, 0.405), (0.114, 0.020, 0.085)
COU, TETE, QUEUE, CORPS = (0, 0.345, 0.960), (0, 0.455, 1.225), (0, -0.270, 0.830), (0, 0, 0.82)
MACHOIRE = (0, 0.512, 1.262)
Q2, Q3 = (0, -0.360, 0.680), (0, -0.415, 0.520)
DOS = (0, 0.060, 1.080)
OEIL = (0.0590, 0.5340, 1.3130)
OREILLE = (0.046, 0.470, 1.330)


def noir(p):
    """Ton d'une lame : ardoise sur le dos, plus sourd vers le bas, avec de grandes plages lentes."""
    q = _hasard(p)
    c = mix(NOIR, ARDOISE, 0.20 + 0.75 * q + 0.20 * ondule(p, 4, 1.6))
    c = mix(c, REFLET, 0.25 * (q > 0.72) + 0.45 * pas(0.86, 1.12, p.z))
    return mix(c, FOND, 0.30 * pas(0.62, 0.42, p.z))


def tronc():
    v = Volume()
    v.chain([((0, 0.330, 0.890), 0.150), ((0, 0.160, 0.850), 0.245), ((0, -0.040, 0.835), 0.285), ((0, -0.240, 0.790), 0.205)], k=0, sx=0.80)
    v.chain([((0, 0.330, 0.980), 0.090), ((0, 0.100, 1.010), 0.120), ((0, -0.150, 0.970), 0.120)], k=0.08)
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.330, 0.930), 0.135), ((0, 0.415, 1.010), 0.082), ((0, 0.455, 1.090), 0.060), ((0, 0.462, 1.160), 0.0555), ((0, 0.456, 1.235), 0.0560)], k=0.03, sx=0.92)
    return v


def crane():
    v = Volume()
    v.ell((0, 0.478, 1.296), (0.0560, 0.080, 0.0560), k=0, pitch=-8)
    v.ell((0, 0.535, 1.306), (0.0500, 0.055, 0.0380), k=0.03, pitch=-16)
    v.chain([((0, 0.540, 1.278), 0.0420), ((0, 0.600, 1.270), 0.0320)], k=0.03, sx=0.90)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.05)
        _tout.ajoute(crane(), 0.02)
    return _tout


def tombe(p):
    """Les plumes coulent de l'échine vers l'arrière, puis pendent presque droit sur les flancs."""
    return (0.35 * p.x / 0.2, -0.20 - 1.5 * pas(0.90, 1.10, p.z), -1.0)


def corps():
    v = tronc()
    m = fini(v, 300, 0.014, lambda p, n: mix(noir(p), FOND, 0.55), doux=0.7, regul=0.0, nuance=0.09)
    # à la naissance du cou, des plumes courtes : le raccord les entraîne quand la bête se penche
    court = lambda p: pas(0.12, 0.26, p.y) * pas(0.90, 1.00, p.z)
    r = plumage(lambda p, n: 1.0 if p.z > 0.600 and court(p) < 0.95 else 0.0, lambda p: 0.275 - 0.180 * court(p), lambda p: 0.140 - 0.070 * court(p), tombe, noir, k=0.84, ecart=0.24, leve=0.01, desordre=0.04, pas=(0.38, 0.72), colle=1.0, enfonce=0.008)
    m.add(meches(v, r, nuage(v, 0.013), 3, ensemble()))
    # frange : les longues lames du bas pendent sous le ventre, inégales
    n = 26
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        x, y = 0.185 * math.sin(a), 0.030 + 0.300 * math.cos(a)
        bas = float(courbe([(-0.30, 0.390), (-0.10, 0.490), (0.12, 0.520), (0.35, 0.620)])(y)) + 0.045 * math.sin(i * 2.4)
        z = bas + 0.250
        plume(m, (x, y, z), (x * 1.03, y - 0.045, bas), 0.108, (math.sin(a), math.cos(a), 0.15), mix(NOIR, ARDOISE, 0.25 + 0.45 * (i % 2)), FOND, COUVERTURE, graine=i, epais=0.10)
    return m


def nuque(p):
    """Positif dans la bande rouge qui remonte derrière le cou."""
    return (0.388 + 0.034 * pas(1.12, 1.02, p.z) + 0.012 * math.sin(p.z * 95) - p.y - 1.2 * max(0.0, p.z - 1.13)) * 0.8


def cou():
    v = encolure()

    def peau(p, n):
        if p.z < 1.000 + 0.10 * (p.y - 0.40):
            return mix(noir(p), FOND, 0.4)
        if nuque(p) > 0:
            return mix(ROUGE, SANG, 0.45 + 0.4 * ondule(p, 5, 0.6))
        c = mix(BLEU, BLEU_S, 0.30 + 0.35 * ondule(p, 4, 0.7) + 0.35 * pas(0.50, 0.53, p.y))
        c = mix(c, AZUR, 0.55 * pas(1.17, 1.24, p.z))
        return mix(c, FOND, 0.75 * pas(0.488, 0.512, p.y) * pas(1.12, 1.22, p.z))      # gorge sombre sous le bec
    m = fini(v, 320, 0.0060, peau, doux=0.4, regul=0.0, nuance=0.14, limites=[(nuque, 0.10, 0.010)])
    # caroncules : grains rouges serrés, un filet sur la nuque qui s'étale à la base du cou
    for i in range(34):
        t = (i / 33) ** 0.75
        z = 1.185 - 0.185 * t
        x = (-1) ** i * (0.003 + 0.070 * t * ((i * 7) % 6) / 5)
        y = 0.400 - 0.045 * pas(1.10, 1.00, z) + 0.9 * abs(x) * t
        o = np.array(ensemble().poser((x, y, z))[0])
        e = np.array((x * 6, -1.0, 0.25)); e /= np.linalg.norm(e)
        q = 0.0110 + 0.0070 * t * (0.6 + 0.4 * math.sin(i * 1.9))
        m.add(boudin([tuple(o - e * 0.006) + (q,), tuple(o + e * q * 0.45) + (q * 0.80,), tuple(o + e * q * 0.95) + (q * 0.1,)], lambda t, j, p, i=i: mix(ROUGE_C, ROUGE, 0.25 + 0.6 * (i % 3) / 2), n=4, axe=(1, 0, 0), nuance=0.12))
    # pas de lames sur la nuque : elles se dresseraient quand la bête baisse la tête
    r = plumage(lambda p, n: 1.0 if p.z < 1.035 - 0.05 * pas(0.40, 0.48, p.y) and p.y > 0.345 + 0.5 * max(0.0, 0.09 - abs(p.x)) else 0.0, 0.135, 0.066, lambda p: (0.35 * p.x / 0.08, -0.55, -1.0), noir, k=0.84, ecart=0.24, leve=0.03, desordre=0.05, pas=(0.52, 0.90), colle=1.0, enfonce=0.007)
    m.add(meches(v, r, nuage(v, 0.009), 4, ensemble()))
    return m


def barbillon(s, L):
    """Barbillon : une chair molle à part, qui pend de la gorge et balance (nœud « Mou »)."""
    z = lambda q: 1.085 - 0.400 * L * q
    pts = [(0.016 * s, 0.492, z(0.00), 0.012), (0.019 * s, 0.516, z(0.16), 0.017), (0.021 * s, 0.533, z(0.36), 0.020), (0.022 * s, 0.538, z(0.62), 0.025), (0.022 * s, 0.536, z(0.84), 0.025), (0.021 * s, 0.532, z(0.95), 0.016), (0.020 * s, 0.530, z(1.0), 0.002)]
    g = Geo()
    g.add(boudin(lisse(pts, 2), lambda t, j, p: mix(mix(BLEU, ROUGE, pas(0.0, 0.26, t)), ROUGE_C if j in (0, 1) else SANG, 0.15 if j in (0, 1) else 0.30), n=6, plat=0.72, axe=(0, 1, 0), nuance=0.09))
    return g


def noire(p):
    """Positif dans la peau noire : autour de l'œil et jusqu'à la racine du bec, au-dessus de la commissure."""
    return min(p.y - (0.500 + 0.55 * abs(p.z - 1.305)), p.z - (1.262 - 0.10 * (p.y - 0.500))) * 0.8


def loft(rangs, couleur, nuance=0.08):
    """Bloc taillé : anneaux fermés de même nombre de points, fermés aux deux bouts par un éventail."""
    g = Maille()
    n = len(rangs[0])
    R = [[g.vert(p, (1, 1, 1)) for p in r] for r in rangs]

    def f(ids, i, j):
        ce = sum((g.v[k] for k in ids), Vector()) / 3
        k = 1 + nuance * math.sin(ce.x * 311 + ce.y * 173 + ce.z * 237)
        g.fc[len(g.f)] = tuple(min(1.0, x * k) for x in couleur(i, j, ce)[:3])
        g.face(ids, DUR)
    for i, (a, b) in enumerate(zip(R, R[1:])):
        for j in range(n):
            k = (j + 1) % n
            if (i + j) % 2:
                f((a[j], a[k], b[k]), i, j); f((a[j], b[k], b[j]), i, j)
            else:
                f((a[j], a[k], b[j]), i, j); f((a[k], b[k], b[j]), i, j)
    for j in range(1, n - 1):
        f((R[0][0], R[0][j + 1], R[0][j]), 0, 0)
        f((R[-1][0], R[-1][j], R[-1][j + 1]), len(R), 0)
    return g


def casque():
    """Lame de corne posée sur le crâne : large en bas, bord d'attaque en faucille, sommet rejeté en arrière."""
    # (y arrière, z arrière, y avant, z avant, demi-largeur)
    coupes = [(0.430, 1.322, 0.655, 1.292, 0.050), (0.434, 1.342, 0.652, 1.306, 0.053), (0.428, 1.385, 0.637, 1.352, 0.047), (0.414, 1.436, 0.606, 1.418, 0.038), (0.404, 1.488, 0.560, 1.482, 0.029), (0.418, 1.527, 0.506, 1.530, 0.015)]
    rangs = []
    for i, (ya, za, yb, zb, w) in enumerate(coupes):
        q = lambda t, x: (x * w, ya + (yb - ya) * t, za + (zb - za) * t + 0.008 * math.sin(3 * t + i * 1.7) * (0 < t < 1))
        t1, t2 = 0.34 + 0.09 * math.sin(i * 2.1), 0.72 + 0.06 * math.cos(i * 1.7)
        rangs.append([q(0, 0.30), q(t1, 1.0), q(t2, 0.92), q(1, 0.24), q(1, -0.24), q(t2, -0.92), q(t1, -1.0), q(0, -0.30)])

    def c(i, j, p):
        if i == len(coupes) or j == 3:
            return mix(CASQUE_C, CASQUE_S, 0.10 + 0.75 * pas(1.50, 1.40, p.z))
        if i == 0:
            return mix(CASQUE_S, FOND, 0.25)
        k = mix(CASQUE, CASQUE_C, 0.45 * pas(1.36, 1.50, p.z))
        if j in (2, 4):
            return mix(k, CASQUE_S, 0.45)
        return mix(k, CASQUE_S, 0.40 * pas(1.40, 1.33, p.z) + (0.35 if j == 7 else 0.0))
    return loft(rangs, c, 0.10)


def tete():
    v = crane()

    def face(p, n):
        if noire(p) > 0:
            return mix(MASQUE, BEC, 0.25 + 0.5 * ondule(p, 4, 0.5))
        if p.y > 0.505 and p.z < 1.275:
            return mix(MASQUE, FOND, 0.35)
        c = mix(CIEL, AZUR, 0.30 + 0.35 * ondule(p, 5, 0.7))
        return mix(c, BLEU, pas(1.288 - 0.5 * max(0.0, p.y - 0.50), 1.240, p.z))
    m = fini(v, 520, 0.0040, face, doux=0.4, nuance=0.09, regul=0.05, limites=[(noire, 0.10, 0.008)])
    m.add(casque())
    # bec : fort, arête bombée, bout qui plonge
    axe = lisse([(0, 0.572, 1.2850, 0.0330), (0, 0.615, 1.2785, 0.0300), (0, 0.655, 1.2670, 0.0255), (0, 0.692, 1.2500, 0.0195), (0, 0.718, 1.2330, 0.0120), (0, 0.7340, 1.2150, 0.0006)], 2)
    sec = [(1.0, 0.0), (0.66, 0.50), (-0.10, 0.78), (-0.72, 0.74), (-0.80, 0.0), (-0.72, -0.74), (-0.10, -0.78), (0.66, -0.50)]
    m.add(boudin(axe, lambda t, j, p: mix(mix(MASQUE, BEC, 0.35 + 0.5 * t), BEC_C, 0.65 * pas(0.62, 1.0, t) if j in (0, 7) else 0.55 if j in (2, 5) else 0.10), section=sec, axe=(0, 0, 1), nuance=0.06))
    for s in (1, -1):
        o, e = ensemble().poser((0.055 * s, 0.446, 1.294))
        m.add(boudin([tuple(o - e * 0.004) + (0.0125,), tuple(o + e * 0.0015) + (0.0110,), tuple(o + e * 0.0018) + (0.0005,)], lambda t, j, p: FOND, n=7, plat=0.66, axe=(0, 0, 1), nuance=0.0))
        # liseré de la commissure, narine, arcade
        m.add(boudin([(0.0500 * s, 0.492, 1.2660, 0.0006), (0.0440 * s, 0.530, 1.2640, 0.0050), (0.0330 * s, 0.580, 1.2600, 0.0060), (0.0220 * s, 0.640, 1.2490, 0.0050), (0.0110 * s, 0.700, 1.2320, 0.0006)],
                     lambda t, j, p: mix(BEC_C, BEC, 0.25), n=5, axe=(0, 0, 1), nuance=0.05))
        m.add(boudin([(0.0160 * s, 0.6480, 1.2720, 0.0005), (0.0185 * s, 0.6560, 1.2700, 0.0048), (0.0170 * s, 0.6680, 1.2650, 0.0042), (0.0140 * s, 0.6760, 1.2610, 0.0004)], lambda t, j, p: FOND, n=5, axe=(1, 0, 0), nuance=0.0))
        m.add(boudin(lisse([(0.0270 * s, 0.5800, 1.3080, 0.0010), (0.0400 * s, 0.5600, 1.3270, 0.0090), (0.0480 * s, 0.5350, 1.3350, 0.0110), (0.0540 * s, 0.5050, 1.3330, 0.0080), (0.0560 * s, 0.4800, 1.3280, 0.0010)], 2),
                     lambda t, j, p: mix(MASQUE, BEC, 0.7 if j in (0, 1) else 0.3), n=6, plat=0.7, axe=(1, 0, 0), nuance=0.07))
    return m


def bouche():
    v = Volume()
    v.chain([((0.012, 0.505, 1.2500), 0.0250), ((0, 0.560, 1.2500), 0.0210)], k=0, sx=1.25)
    v.tranche(lambda p: 1.2700 - p[..., 2], k=0.001)
    m = fini(v, 90, 0.0040, lambda p, n: mix(SANG, MASQUE, 0.35) if n.z > 0.8 else mix(MASQUE, BEC, 0.3), doux=0.4, nuance=0.06)
    sec = [(0.60, 0.72), (0.60, -0.72), (-0.45, -0.85), (-0.95, 0.0), (-0.45, 0.85)]
    m.add(boudin([(0, 0.545, 1.2570, 0.0275), (0, 0.600, 1.2520, 0.0240), (0, 0.650, 1.2420, 0.0170), (0, 0.690, 1.2320, 0.0100), (0, 0.7160, 1.2230, 0.0006)],
                 lambda t, j, p: SANG if j == 0 and t < 0.6 else mix(BEC, BEC_C, 0.55 if j in (1, 4) else 0.1), section=sec, axe=(0, 0, 1), nuance=0.05))
    return m


def yeux():
    return oeil_rond(0.0230, srgb("#c07a2a"), srgb("#6e3c14"), mix(MASQUE, FOND, 0.4), pupille=0.44)


def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, 0.030, 0.720), 0.112), ((x, 0.005, 0.620), 0.088), ((x + 0.004, -0.030, 0.510), 0.064), ((x + 0.005, -0.045, 0.430), 0.050)], k=0, sx=0.86)
    haut = fini(u, 130, 0.010, lambda p, n: mix(CUIR, CUIR_S, 0.5) if p.z < 0.490 else mix(noir(p), FOND, 0.4), doux=0.5, regul=0.0, nuance=0.10)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.590 < p.z < 0.780 else 0.0, 0.150, 0.090, lambda p: (0.10 * (p.x - x) / 0.08, -0.22, -1.0), noir, k=0.86, ecart=0.26, leve=0.03, pas=(0.40, 0.72), colle=1.0, enfonce=0.007), nuage(u, 0.010), 6))

    # tarse : une colonne, larges écussons étagés devant, talon noueux
    def c(t, j, p):
        q = mix(CUIR, CUIR_S, 0.05 if j in (0, 1, 7) else 0.42)
        return mix(q, CUIR_C, 0.24 + 0.3 * _hasard(p)) if int(t * 22) % 2 and j in (0, 1, 2, 6, 7) else q
    X = lambda y, z, r: (x + 0.006, y, z, r)
    bas = Geo()
    P = lisse([X(-0.040, 0.475, 0.0430), X(-0.052, 0.440, 0.0545), X(-0.054, 0.400, 0.0580), X(-0.040, 0.345, 0.0480), X(-0.018, 0.260, 0.0355), X(0.002, 0.170, 0.0340), X(0.014, 0.110, 0.0410), X(0.020, 0.070, 0.0450)], 4)
    # ressauts : chaque écusson recouvre un peu le suivant
    P = [(a, b, z, r * (1.0 + (0.035 if i % 2 else -0.025))) for i, (a, b, z, r) in enumerate(P)]
    bas.add(boudin(P, c, n=8, plat=0.88, axe=(0, 1, 0), nuance=0.09))
    return haut, bas, serres()


def serres():
    """Trois doigts, pas de pouce. L'interne porte la dague."""
    g = Geo()
    cx, cy = CHEVILLE[0], CHEVILLE[1]
    ecu = lambda t, j, p: mix(mix(CUIR, CUIR_S, 0.10 if j in (0, 1, 5) else 0.50), CUIR_C, 0.45 if int(t * 15) % 2 and j in (0, 1, 5) else 0.0)
    g.add(boudin([(cx, cy - 0.002, 0.105, 0.036), (cx, cy + 0.002, 0.080, 0.044), (cx, cy + 0.008, 0.045, 0.050), (cx, cy + 0.010, 0.012, 0.040)], ecu, n=8, axe=(0, 1, 0), nuance=0.07))
    for a, L, r, griffe in ((3, 0.205, 0.0330, 0.066), (40, 0.160, 0.0290, 0.058), (-38, 0.150, 0.0290, 0.102)):
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a))))
        o = np.array((cx, cy + 0.008))
        q = lambda s, z, k: tuple(o + d * s) + (z, r * k)
        g.add(boudin([q(0.012, 0.052, 1.15), q(0.34 * L, 0.044, 1.05), q(0.44 * L, 0.036, 0.90), q(0.62 * L, 0.036, 1.04), q(0.72 * L, 0.031, 0.88), q(0.90 * L, 0.031, 0.98), q(1.04 * L, 0.028, 0.80), q(1.12 * L, 0.024, 0.30)],
                     ecu, n=6, plat=0.95, axe=(0, 0, 1), nuance=0.08))
        g.add(serre(tuple(o + d * L * 1.00) + (0.036,), tuple(o + d * (L + griffe)) + (0.0,), r * 0.66, GRIFFE, GRIFFE_C))
    return g


def queue():
    """Pas de vraie queue : le croupion disparaît sous une chute de longues plumes."""
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.215, 0.850), 0.165), ((0, -0.310, 0.740), 0.130), ((0, -0.370, 0.640), 0.075)], k=0, sx=1.0)
    segs[0].add(fini(v, 80, 0.012, lambda p, n: mix(noir(p), FOND, 0.5), doux=0.5, nuance=0.08))
    r = plumage(lambda p, n: 1.0 if p.y < -0.17 else 0.0, 0.235, 0.105, lambda p: (0.40 * p.x / 0.12, -0.62 - 0.5 * pas(0.90, 1.0, p.z), -1.0), noir, k=0.86, ecart=0.26, leve=0.03, desordre=0.06, pas=(0.40, 0.72))
    segs[0].add(meches(v, r, nuage(v, 0.011), 2))
    # trois étages de lames pendantes, de plus en plus basses
    for e, (n, y0, z0, R, L, W) in enumerate([(9, -0.300, 0.790, 0.150, 0.320, 0.135), (8, -0.330, 0.680, 0.138, 0.300, 0.125), (7, -0.330, 0.590, 0.115, 0.270, 0.110)]):
        for i in range(n):
            u = (2 * i - n + 1) / (n - 1)
            a = u * 1.45
            x, y = R * math.sin(a), y0 - R * 0.62 * math.cos(a)
            l = L * (1.0 - 0.12 * abs(u) + 0.10 * math.sin(i * 2.3 + e))
            g = segs[min(2, e)]
            plume(g, (x, y, z0), (x * 1.18, y - (0.085 - 0.02 * e) * math.cos(a) - 0.012, z0 - l), W, (math.sin(a), -math.cos(a), 0.25), mix(NOIR, ARDOISE, 0.35 + 0.65 * ((i + e) % 2)), mix(FOND, NOIR, 0.5), COUVERTURE, graine=i + 9 * e, epais=0.10, galbe=-0.05)
    return segs


def dos():
    """Manteau : grandes lames couchées sur l'échine, en trois rangs qui se recouvrent."""
    g = Geo()
    k = 0
    v = ensemble()
    for y, n, L, large in ((-0.150, 5, 0.230, 0.150), (-0.030, 5, 0.260, 0.160), (0.090, 5, 0.260, 0.155), (0.210, 5, 0.250, 0.130), (0.300, 3, 0.210, 0.060)):
        for i in range(n):
            u = (2 * i - n + 1) / (n - 1)
            x = large * u
            a, na = v.poser((x, y, 1.130 - 1.6 * x * x))
            b, nb = v.poser((x * 1.45, y - L * 0.86, 1.110 - 1.1 * max(0.0, 0.10 - y) - 0.95 * abs(x)))
            c = mix(ARDOISE, REFLET, 0.05 + 0.75 * _hasard(Vector((x, y, 0.3))))
            plume(g, a - na * 0.012, b + nb * (0.012 + 0.010 * (k % 3)), 0.125, na, c, mix(NOIR, FOND, 0.4), COUVERTURE, graine=k, epais=0.12, galbe=-0.05)
            k += 1
    return g


def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=14, roll=4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.170, 0.250, 0.840)), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None), ("Mou1", barbillon(1, 1.0), (0.016, 0.492, 1.085), None), ("Mou2", barbillon(-1, 0.93), (-0.016, 0.492, 1.085), None)], [("Anchor_tete", TETE)])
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
        a.piece("dos", DOS, [("Dos", dos(), DOS, None)])
    return a


def pieces():
    return animal().pieces
