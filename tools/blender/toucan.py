"""Toucan : modèle définitif, d'après l'artwork 12 (en bas au centre). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (580 px par mètre, vue de trois quarts à 62°) : crâne 0,636 m, œil (0,131 ; 0,576), bec de y 0,13 à 0,51,
haut de 0,14 à la base. Oiseau lisse : grands plans taillés, presque pas de plumes en relief. Ni membres avant ni oreilles.
"""
from atelier import *
from oiseau import *
from atelier import _alea
from oiseau import _sur

A = "toucan"

# ----------------------------------------------------------------------------- robe
NUIT = srgb("#1f1c20")
NOIR_P = srgb("#322e34")      # plumage
ARDOISE = srgb("#4b4650")     # plans qui prennent la lumière
IVOIRE = srgb("#ded2c1")      # bavette, croupion
IVOIRE_S = srgb("#b9a994")
FEU = srgb("#f4941f")         # tour de l'œil
ROUGE = srgb("#a2341b")       # sous-queue
JAUNE = srgb("#f6c043")
ORANGE = srgb("#f08d1c")
VERMILLON = srgb("#dd5420")
CARMIN = srgb("#b83a1a")
CRETE = srgb("#ee6136")
BEC_NOIR = srgb("#29262b")
BLEU = srgb("#2c62b8")
PATTE = srgb("#7d88a2")
PATTE_S = srgb("#525c74")
GRIFFE = srgb("#262329")

HANCHE, GENOU, CHEVILLE = (0.060, -0.040, 0.205), (0.064, -0.084, 0.112), (0.066, -0.010, 0.030)
COU, TETE, QUEUE, CORPS = (0, 0.062, 0.430), (0, 0.088, 0.520), (0, -0.120, 0.180), (0, 0, 0.30)
MACHOIRE = (0, 0.128, 0.536)
Q2, Q3 = (0, -0.176, 0.150), (0, -0.230, 0.112)
DOS = (0, -0.030, 0.415)
AILE, MAIN = (0.070, 0.015, 0.432), (0.285, 0.035, 0.548)
OEIL = (0.0480, 0.1240, 0.5760)
OREILLE = (0.040, 0.080, 0.580)


def _noir(p, n=None):
    """Noir mat : les plans tournés vers le ciel virent à l'ardoise, le ventre se perd dans la nuit."""
    c = mix(NOIR_P, ARDOISE, 0.22 + 0.22 * ondule(p, 1, 0.8))
    if n is not None:
        c = mix(c, ARDOISE, 0.55 * pas(0.2, 0.9, n.z))
        c = mix(c, NUIT, 0.60 * pas(0.0, -0.8, n.z))
    return c


# ----------------------------------------------------------------------------- volumes
def tronc():
    v = Volume()
    v.chain([((0, 0.050, 0.395), 0.098), ((0, 0.028, 0.325), 0.110), ((0, -0.035, 0.240), 0.092), ((0, -0.110, 0.182), 0.056)], k=0, sx=0.95)
    v.ell((0, 0.078, 0.392), (0.070, 0.076, 0.070), k=0.03)                          # jabot
    v.ell((0.052, 0.010, 0.400), (0.046, 0.075, 0.062), k=0.03)                      # épaule
    v.chain([((0, -0.020, 0.405), 0.062), ((0, -0.090, 0.285), 0.055)], k=0.04)      # dos
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.054, 0.425), 0.094), ((0, 0.062, 0.490), 0.086), ((0, 0.080, 0.548), 0.067)], k=0, sx=0.92)
    v.chain([((0, 0.120, 0.505), 0.044), ((0, 0.096, 0.435), 0.050), ((0, 0.068, 0.365), 0.045)], k=0.03)        # gorge pleine
    return v


def crane():
    v = Volume()
    v.ell((0, 0.082, 0.577), (0.0480, 0.066, 0.0590), k=0)
    v.chain([((0, 0.075, 0.535), 0.050), ((0, 0.112, 0.540), 0.046)], k=0.02)
    v.chain([((0, 0.110, 0.580), 0.046), ((0, 0.140, 0.565), 0.040)], k=0.02, sx=0.92)
    v.plane((0, 0.152, 0.56), (0, 1, 0), k=0.006)
    return v


_tout = None


def ensemble():
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.03)
        _tout.ajoute(crane(), 0.015)
    return _tout


# ----------------------------------------------------------------------------- taches : la bavette, le tour de l'œil
_bav = courbe([(0.340, 0.150), (0.372, 0.110), (0.405, 0.088), (0.450, 0.078), (0.500, 0.072), (0.540, 0.078), (0.580, 0.081)])


def bavette(p):
    """Positif dans la bavette ivoire."""
    return min(p.y - float(_bav(p.z)), p.z - 0.346 - 0.40 * abs(p.x) - 5.0 * p.x * p.x, 0.572 - 0.30 * (p.y - 0.085) - p.z)


def orbite(p):
    """Positif dans la peau orange autour de l'œil : pointue vers la nuque, haute contre le bec."""
    if p.x < 0.012:
        return -0.01
    haut = 0.5800 + 0.0265 * min(1.0, max(0.0, (p.y - 0.082) / 0.045)) ** 0.6
    return min(p.z - (0.566 - 0.30 * (p.y - 0.085)), p.y - 0.083, haut - p.z, 0.02)


def teinte_(p, n):
    if orbite(p) > 0:
        return mix(FEU, JAUNE, 0.25 * pas(0.575, 0.600, p.z))
    if bavette(p) > 0:
        return mix(IVOIRE, IVOIRE_S, 0.35 * pas(0.3, -0.5, n.z) + 0.25 * ondule(p, 5) * 0.5 + 0.10)
    return _noir(p, n)


def zone(p, n):
    return "orange" if orbite(p) > 0 else "ivoire" if bavette(p) > 0 else "noir"


def corps():
    v = tronc()
    m = taille(v, 72, 0.0070, teinte_, zone, nuance=0.18, compact=0.16)
    # plumes du poitrail et des flancs, à peine détachées
    r = plumage(lambda p, n: 0.8 if p.z < 0.215 and p.x > 0.03 else 0.0, 0.075, 0.050, lambda p: (0, -0.55, -1.0), lambda p: _noir(p), k=0.85, ecart=0.30, leve=0.04, pas=(0.60, 1.0))
    m.add(meches(v, r, nuage(v, 0.009), 3, ensemble()))
    return m


def cou():
    v = encolure()
    m = taille(v, 40, 0.0070, teinte_, zone, nuance=0.18, compact=0.08)
    # nuque : quelques plumes couchées dont les pointes brisent la ligne du dos
    r = plumage(lambda p, n: 1.0 if p.y < 0.010 + 0.35 * (p.z - 0.42) and 0.41 < p.z < 0.535 else 0.0, 0.075, 0.056, lambda p: (0.1 * p.x / 0.1, -0.85, -1.0), lambda p: _noir(p, Vector((0, 0, 0.7))), k=0.82, ecart=0.30, leve=0.03, pas=(0.50, 0.85))
    m.add(meches(v, r, nuage(v, 0.007), 4, ensemble()))
    return m


# ----------------------------------------------------------------------------- bec
_gueule = courbe([(0.100, 0.545), (0.132, 0.544), (0.221, 0.540), (0.319, 0.527), (0.380, 0.511), (0.417, 0.497), (0.469, 0.468), (0.498, 0.443), (0.512, 0.426)])
_faite = courbe([(0.100, 0.622), (0.130, 0.6275), (0.180, 0.6305), (0.221, 0.6290), (0.270, 0.6235), (0.319, 0.6135), (0.370, 0.5960), (0.417, 0.5725), (0.455, 0.5455), (0.485, 0.5130), (0.505, 0.4760), (0.512, 0.4300)])
_dessous = courbe([(0.100, 0.500), (0.150, 0.4940), (0.221, 0.4865), (0.319, 0.4800), (0.400, 0.4680), (0.452, 0.4510), (0.482, 0.4370), (0.499, 0.4270), (0.510, 0.4200)])
_large = courbe([(0.100, 0.0330), (0.132, 0.0345), (0.221, 0.0360), (0.319, 0.0330), (0.400, 0.0285), (0.452, 0.0235), (0.482, 0.0175), (0.500, 0.0105), (0.511, 0.0030)])


def coque(ys, rangs, pointe, couleur, fond):
    """Coque de corne en grille : ys = ordonnées des tranches, rangs(i, y) = [(décalage en y, z, demi-largeur)] du bord de la gueule
    à la ligne médiane. Les arêtes suivent la grille, donc les taches de couleur aussi : couleur(i, j, p, n), fond = face de la gueule."""
    g = Maille()
    T = []
    for i, y in enumerate(ys):
        T.append([(w, y + dy, z) for dy, z, w in rangs(i, y)])
    n = len(T[0])
    L = [[g.vert(p, (1, 1, 1)) for p in t] for t in T]
    R = [[a if j == n - 1 else g.vert((-p[0], p[1], p[2]), (1, 1, 1)) for j, (a, p) in enumerate(zip(l, t))] for l, t in zip(L, T)]
    b = g.vert(pointe, (1, 1, 1))

    def f(ids, i, j, dehors):
        a_, b_, c_ = (g.v[k] for k in ids)
        nn = (b_ - a_).cross(c_ - a_)
        if nn.length < 1e-10:
            return
        ce = (a_ + b_ + c_) / 3
        if nn.dot(dehors(ce)) < 0:
            ids, nn = (ids[0], ids[2], ids[1]), -nn
        q = fond(ce) if j < 0 else couleur(i, j, ce, nn.normalized())
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + 0.07 * _alea(Vector((abs(ce.x), ce.y, ce.z)), 5))) for x in q[:3])
        g.face(ids, DUR)
    milieu = lambda y: 0.5 * (T[0][0][2] + T[0][-1][2]) if y < ys[0] else 0.5 * (rangs(0, y)[0][1] + rangs(0, y)[-1][1])
    flanc = lambda ce: Vector((ce.x * 3, 0, ce.z - milieu(ce.y)))
    gueule = lambda ce: Vector((0, 0, T[0][0][2] - T[0][-1][2]))
    for i in range(len(ys)):
        for S in (L, R):
            for j in range(n - 1):
                if i == len(ys) - 1:
                    f((S[i][j], S[i][j + 1], b), i, j, flanc)
                elif (i + j) % 2:
                    f((S[i][j], S[i + 1][j], S[i + 1][j + 1]), i, j, flanc)
                    f((S[i][j], S[i + 1][j + 1], S[i][j + 1]), i, j, flanc)
                else:
                    f((S[i][j], S[i + 1][j], S[i][j + 1]), i, j, flanc)
                    f((S[i][j + 1], S[i + 1][j], S[i + 1][j + 1]), i, j, flanc)
        if i == len(ys) - 1:
            f((L[i][0], R[i][0], b), i, -1, gueule)
        else:
            f((L[i][0], R[i][0], L[i + 1][0]), i, -1, gueule)
            f((R[i][0], R[i + 1][0], L[i + 1][0]), i, -1, gueule)
    bout = L[0] + R[0][-2::-1]
    for k in range(1, len(bout) - 1):
        f((bout[0], bout[k], bout[k + 1]), 0, 0, lambda ce: Vector((0, -1, 0)))
    return g


YS = [0.126, 0.1515, 0.186, 0.206, 0.224, 0.242, 0.260, 0.278, 0.296, 0.314, 0.332, 0.350, 0.368, 0.396, 0.428, 0.458, 0.482, 0.500]
I_TACHE, I_FEU = 13, (3, 12)


def _rangs_haut(i, y):
    dent = I_FEU[0] < i < I_FEU[1] and (i - I_FEU[0]) % 2 == 1
    crete_ = 1.0 - float(courbe([(0.18, 0.02), (0.23, 0.07), (0.32, 0.13), (0.42, 0.15), (0.50, 0.16)])(y))
    q = [(0.0, 0.88), ((0.40, 0.52, 0.44, 0.33, 0.22)[(i - I_FEU[0]) // 2 % 5] if dent else 0.09, 1.0 if dent else 0.94), (0.60, 0.97), (0.5 * (0.60 + crete_) + 0.04, 0.84), (crete_, 0.46 + 0.10 * (1 - crete_) / 0.16), (1.0, 0.0)]
    # la tache du bout commence en arrondi
    d = (0.016, 0.004, 0.0, 0.010, 0.030, 0.030) if i == I_TACHE else (0.006, 0.0, 0.0, 0.0, 0.006, 0.010) if i == I_TACHE + 1 else (0,) * 6
    out = []
    for (h, w), dy in zip(q, d):
        yy = y + dy
        z0, z1 = float(_gueule(yy)) + 0.0008, float(_faite(yy))
        out.append((dy, z0 + (z1 - z0) * h, float(_large(yy)) * w))
    return out


def bec():
    def c(i, j, p, n):
        if i == 0 or (i >= I_TACHE and j < 4) or i >= I_TACHE + 3:
            return mix(BEC_NOIR, ARDOISE, 0.50 * pas(0.1, 0.9, n.z))
        if j == 4:
            return mix(CRETE, VERMILLON, 0.45 * (i % 2)) if i > 2 else mix(JAUNE, ORANGE, 0.35)
        if j == 0 and I_FEU[0] <= i < I_FEU[1]:
            return mix(VERMILLON, ORANGE, 0.38 + 0.16 * (i % 3))
        q = (ORANGE, mix(ORANGE, JAUNE, 0.12 + 0.16 * (i % 2)), mix(ORANGE, JAUNE, 0.62), JAUNE)[min(j, 3)]
        return mix(q, IVOIRE, 0.18 * pas(0.5, 1.0, n.z))
    return coque(YS, _rangs_haut, (0, 0.5125, 0.4240), c, lambda p: mix(BEC_NOIR, CARMIN, 0.35))


YB = [0.128, 0.155, 0.190, 0.225, 0.262, 0.300, 0.338, 0.376, 0.412, 0.444, 0.472, 0.494]


def _rangs_bas(i, y):
    out = []
    for h, w, dy in ((0.0, 0.86, 0.010), (0.36, 0.93, 0.022), (0.72, 0.70, 0.038), (1.0, 0.0, 0.052)):
        yy = y + (dy if i == 1 else 0.6 * dy if i == 2 else 0.25 * dy if i == 3 else 0.0)
        z0, z1 = float(_gueule(yy)) - 0.0010, float(_dessous(yy))
        out.append((yy - y, z0 + (z1 - z0) * h, float(_large(yy)) * w))
    return out


def bouche():
    def c(i, j, p, n):
        if i == 0:
            return mix(BEC_NOIR, ARDOISE, 0.10 + 0.15 * (j % 2))
        k = pas(1, 8, i)
        return (mix(mix(ORANGE, VERMILLON, 0.35), CARMIN, 0.55 * k), mix(VERMILLON, CARMIN, 0.15 + 0.65 * k), mix(CARMIN, NUIT, 0.05 + 0.15 * k))[j]
    return coque(YB, _rangs_bas, (0, 0.5080, 0.4215), c, lambda p: mix(BEC_NOIR, CARMIN, 0.35))


def tete():
    v = crane()
    m = taille(v, 84, 0.0046, teinte_, zone, nuance=0.12, compact=0.15, doux=0.4)
    r = plumage(lambda p, n: 1.0 if p.y < 0.045 and 0.535 < p.z < 0.585 and bavette(p) < -0.012 else 0.0, 0.055, 0.050, lambda p: (0, -0.9, -1.0), lambda p: _noir(p, Vector((0, 0, 0.6))), k=0.85, ecart=0.25, leve=0.0, enfonce=0.010, pas=(0.46, 0.76))
    m.add(meches(v, r, nuage(v, 0.005), 5, ensemble()))
    m.add(bec())
    return m


def yeux():
    """Iris presque noir dans un large anneau de peau bleue."""
    n, R = 10, 0.0118
    an = lambda r: [(r * math.cos(2 * math.pi * j / n + 0.3), r * 0.97 * math.sin(2 * math.pi * j / n + 0.3)) for j in range(n)]
    return oeil_amande(R, srgb("#2a1c16"), srgb("#120d0c"), an(0.0158), an(0.0094), BLEU, reflet=0.24, pupille=1.10, galbe=14.0)


# ----------------------------------------------------------------------------- pattes
def arriere():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.chain([((x - 0.004, -0.018, 0.215), 0.056), ((x, -0.050, 0.160), 0.043), ((x + 0.003, -0.078, 0.120), 0.024)], k=0)
    haut = taille(u, 26, 0.0055, _noir, nuance=0.14)
    haut.add(meches(u, plumage(lambda p, n: 1.0 if 0.115 < p.z < 0.175 else 0.0, 0.055, 0.032, lambda p: (0.10 * (p.x - x) / 0.05, -0.30, -1.0), lambda p: _noir(p), k=0.70, ecart=0.30, leve=0.06, pas=(0.50, 0.80)), nuage(u, 0.006), 6))
    # tarse à scutelles : un anneau clair, un anneau sombre
    ecaille_ = lambda t, j, p: mix(PATTE, PATTE_S, (0.0 if j in (0, 1, 6) else 0.40) + 0.28 * (int(t * 11) % 2))
    bas = Geo()
    bas.add(boudin(lisse([(x + 0.002, -0.074, 0.138, 0.0105), (GENOU[0], GENOU[1], GENOU[2], 0.0135), (0.065, -0.056, 0.082, 0.0108), (0.066, -0.026, 0.050, 0.0108), (0.066, -0.011, 0.030, 0.0130)], 2), ecaille_, n=7, axe=(0, 1, 0), nuance=0.06))
    # deux doigts devant, deux derrière : une prise de grimpeur
    return haut, bas, pied(0.066, CHEVILLE[1], CHEVILLE[2], ecaille_, GRIFFE, srgb("#5d5862"), k=0.72, doigts=((12, 0.098, 0.0125), (-26, 0.094, 0.0120), (164, 0.066, 0.0118), (-150, 0.062, 0.0115)), griffe_=0.046)


# ----------------------------------------------------------------------------- queue
def queue():
    """Croupion ivoire dessus, rouge sang dessous, rectrices noires serrées."""
    segs = [Geo(), Geo(), Geo()]
    v = Volume()
    v.chain([((0, -0.095, 0.195), 0.052), ((0, -0.160, 0.152), 0.043), ((0, -0.225, 0.115), 0.026)], k=0, sx=1.0)
    dessus = lambda p: p.z - (0.146 + 0.62 * (p.y + 0.160)) - 0.004
    segs[0].add(taille(v, 30, 0.0055, lambda p, n: _noir(p, n) if p.y > -0.110 else mix(IVOIRE, IVOIRE_S, 0.25 * pas(0.5, -0.2, n.z)) if dessus(p) > 0 else mix(ROUGE, NUIT, 0.30 * pas(0.0, -0.9, n.z)),
                       lambda p, n: "noir" if p.y > -0.110 else "ivoire" if dessus(p) > 0 else "rouge", nuance=0.12))
    for i, (x, y, z, X, Y, Z, c) in enumerate([(0.0, -0.140, 0.196, 0.0, -0.262, 0.128, IVOIRE), (0.026, -0.135, 0.188, 0.030, -0.255, 0.122, IVOIRE), (0.043, -0.140, 0.168, 0.044, -0.245, 0.108, mix(IVOIRE, IVOIRE_S, 0.4)),
                                               (0.0, -0.130, 0.112, 0.0, -0.250, 0.072, ROUGE), (0.026, -0.130, 0.116, 0.026, -0.245, 0.078, ROUGE), (0.042, -0.130, 0.136, 0.040, -0.236, 0.090, mix(ROUGE, NUIT, 0.15))]):
        for s in ((1, -1) if x else (1,)):
            plume(segs[0], (s * x, y, z), (s * X, Y, Z), 0.048, (s * x * 14, -0.35 if z > 0.15 else 0.2, 0.9 if z > 0.15 else -0.7), c, None, COUVERTURE, graine=i, epais=0.10)
    eventail(segs, (-0.165, 0.160), (-0.300, 0.034), 0.050, 0.066, lambda u, i: (mix(NOIR_P, ARDOISE, 0.15 + 0.35 * (i % 2)), mix(NUIT, NOIR_P, 0.5 + 0.3 * (i % 2))),
             lambda dessus_, i: mix(NOIR_P, ARDOISE, 0.4) if dessus_ else NUIT, n=6, k=0.75, creux=0.004, tombe=0.006)
    return segs


# ----------------------------------------------------------------------------- ailes
def _de(k):
    """Tirage fixe de 0 à 1 pour le rang k."""
    return (math.sin(12.9898 * k + 4.1) * 43758.5453) % 1.0


def nappe(g, os_, bouts, rayon, rangs, n, graine, a=0.35, b=0.85):
    """Couvertures fondues en une nappe à grands plans, posée sur le dos de l'aile, de l'os vers le bout des rémiges.

    Repliée, l'aile resserre ses plumes en rayures : la nappe reste unie et fait l'épaule lisse de l'artwork.
    rangs : [(part de la corde, relief au-dessus de l'os)] ; le dernier bord est festonné, en larges bouts de plumes."""
    T = []
    for i in range(n + 1):
        t = i / n
        o, e = _sur(os_, t), _sur(bouts, t)
        d, u = e - o, np.asarray(os_[-1], float) - np.asarray(os_[0], float)
        m = np.cross(d, u)
        m /= np.linalg.norm(m) * (1 if m[1] < 0 else -1)
        l = []
        for k, (w, r) in enumerate(rangs):
            fin = k == len(rangs) - 1
            w += 0.10 * (i % 2) if fin else 0.05 * _de(graine + 7 * i + k) if 0 < k else 0.0
            l.append(o + d * w + m * r * rayon + (u / n * 0.22 * (_de(graine + 3 * i + 11 * k) - 0.5) if 0 < i < n else 0))
        T.append((l, [p - m * (0.0 if k in (0, len(rangs) - 1) else 0.006) for k, p in enumerate(l)]))
    H = [[g.vert(p, NOIR_P) for p in h] for h, _ in T]
    B = [[h[k] if k in (0, len(rangs) - 1) else g.vert(p, NOIR_P) for k, p in enumerate(b_)] for h, (_, b_) in zip(H, T)]

    def f(ids, c):
        g.fc[len(g.f)] = c
        g.face(ids, PLUME)
    for i in range(n):
        for k in range(len(rangs) - 1):
            for S, sens in ((H, 1), (B, -1)):
                p, q, r, s_ = S[i][k], S[i + 1][k], S[i + 1][k + 1], S[i][k + 1]
                for h, tri in enumerate(((p, q, r), (p, r, s_)) if (i + k) % 2 else ((p, q, s_), (q, r, s_))):
                    f(tri[::sens], mix(NOIR_P, ARDOISE, (a + (b - a) * _de(graine + 5 * i + 13 * k + h)) * (1.0 - 0.5 * k / len(rangs))))


def ailes():
    """Ailes courtes et rondes, larges plumes lisses sans motif."""
    t_ = lambda a, b: (lambda t, i: mix(NOIR_P, ARDOISE, a + b * (i % 2)))
    bras_ = [(0.050, 0.015, 0.418, 0.024), AILE + (0.036,), (0.126, 0.014, 0.455, 0.036), (0.182, 0.016, 0.484, 0.032), (0.238, 0.024, 0.520, 0.030), MAIN + (0.032,), (0.308, 0.035, 0.544, 0.014)]
    main_ = [(0.262, 0.033, 0.537, 0.020), MAIN + (0.033,), (0.366, 0.014, 0.508, 0.025), (0.415, -0.006, 0.460, 0.014), (0.462, -0.028, 0.400, 0.001)]
    sec = [(0.108, -0.125, 0.225), (0.180, -0.130, 0.206), (0.250, -0.134, 0.200), (0.306, -0.136, 0.200)]
    pri = [(0.362, -0.138, 0.196), (0.424, -0.146, 0.176), (0.484, -0.154, 0.166), (0.538, -0.158, 0.176), (0.576, -0.156, 0.212), (0.592, -0.148, 0.268), (0.572, -0.122, 0.345)]
    B, M = aile(bras_, main_, sec, pri, (0.076, 0.068, 0.082),
                dict(sec=t_(0.10, 0.12), pri=t_(0.02, 0.12), dessus=t_(0.18, 0.06), peau=lambda t, j, p: mix(NOIR_P, ARDOISE, 0.75 if j in (0, 1, 7) else 0.30)),
                [(0.60, 0.50, t_(0.10, 0.25), t_(0.10, 0.25), 1), (0.32, 0.28, t_(0.25, 0.30), t_(0.25, 0.30), 1), (0.72, 0.60, t_(0.24, 0.08), t_(0.20, 0.08), -1)],
                [(0.352, -0.134, 0.214), (0.402, -0.138, 0.216), (0.448, -0.136, 0.232)], k=0.75, n_sec=6, profil=REMIGE, charniere=(4, 45))
    nappe(B, [q[:3] for q in bras_[1:6]], sec, 0.036, [(-0.07, -0.25), (-0.09, 0.45), (0.02, 1.20), (0.24, 1.40), (0.48, 1.20), (0.74, 0.95)], 5, 1)
    nappe(M, [q[:3] for q in main_[1:4]], pri[:5], 0.030, [(-0.06, -0.25), (-0.08, 0.45), (0.04, 1.25), (0.30, 1.35), (0.70, 1.0)], 4, 60, 0.25, 0.70)
    return B, M


def dos():
    g = Geo()
    for i, (x, y, z) in enumerate([(0.000, 0.005, 0.470), (0.042, 0.006, 0.452), (-0.042, 0.006, 0.452), (0.070, 0.000, 0.434), (-0.070, 0.000, 0.434), (0.022, -0.065, 0.408), (-0.022, -0.065, 0.408), (0.055, -0.070, 0.382), (-0.055, -0.070, 0.382)]):
        plume(g, (x, y, z), (x * 1.12, y - 0.092, z - 0.105), 0.074, (0.6 * x / 0.07, -0.72, 0.70), mix(NOIR_P, ARDOISE, 0.35 + 0.35 * (i % 2)), None, COUVERTURE, graine=i, epais=0.09)
    return g


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=10, roll=4)
    veut = lambda t: not seulement or t in seulement
    x = HANCHE[0]                     # les articulations de la patte restent dans le plan de la hanche
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS), ("Anchor_avant_L", (0.075, 0.080, 0.350)), ("Anchor_arriere_L", HANCHE)])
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
