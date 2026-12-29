"""Ce que les oiseaux ont en commun : la plume, l'aile à deux articulations, la queue en éventail, le pied.

Repère d'auteur : x gauche, y avant, z haut, sol z = 0. Une aile se modèle à demi ouverte : le vol et le pli en sont déduits
par le jeu (Ailes.cs). « Aile_L » tourne à l'épaule et porte les secondaires, « Main_L » au poignet et porte les primaires.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea

NOIR = srgb("#0e0c0c")
DEVANT = (0.10, 1.0, 0.18)      # le dessous de l'aile, à demi ouverte, regarde devant
BARREE = [(0.0, 0.45), (0.34, 0.90), (0.48, 0.97), (0.62, 1.0), (0.74, 0.97), (0.90, 0.68)]     # rémige barrée : un tronçon sur deux change de ton
DOIGT = [(0.0, 0.45), (0.30, 0.90), (0.62, 1.0), (0.90, 0.60)]     # primaire étroite et arrondie, en doigt


def _hasard(p):
    """Tirage stable de 0 à 1 : deux plumes voisines n'ont pas le même ton."""
    v = math.sin(p.x * 127.1 + p.y * 311.7 + p.z * 74.7) * 43758.5453
    return v - math.floor(v)


REMIGE = [(0.0, 0.40), (0.30, 0.85), (0.76, 1.0), (0.92, 0.62)]
COUVERTURE = [(0.0, 0.55), (0.48, 1.0), (0.80, 0.70)]


def plume(g, base, bout, W, face, c, dos=None, profil=REMIGE, epais=0.07, galbe=0.0, graine=0, barre=None, fleche=0.0, pli=None):
    """Plume fermée à quatre pans autour du rachis, belle des deux côtés. face : direction regardée par le devant.

    galbe : flèche de la plume vers l'arrière, en part de la longueur. fleche : la même vers le haut (m), plume en sabre. dos : couleur de l'autre face. barre : couleurs (devant, dos) d'un tronçon sur deux,
    ou fonction du rang du tronçon qui les renvoie (None : la couleur de base). pli : place de la plume une fois l'aile repliée (Bouclier.tuile)."""
    a, b = np.asarray(base, float), np.asarray(bout, float)
    ax = b - a
    L = np.linalg.norm(ax)
    ax /= L
    n = np.asarray(face, float)
    n = n - ax * n.dot(ax)
    n /= np.linalg.norm(n)
    s = np.cross(ax, n)
    dos = dos or mix(c, (0, 0, 0), 0.12)
    k = 1 + 0.10 * math.sin(graine * 2.7 + 0.6)
    c, dos = tuple(x * k for x in c), tuple(x * k for x in dos)
    rows = []
    for t, w in profil:
        o = a + ax * L * t - n * galbe * L * 4 * t * (1 - t) + np.array((0, 0, fleche * 4 * t * (1 - t)))
        rows.append([g.vert(p, c) for p in (o + s * w * W / 2, o + n * epais * W, o - s * w * W / 2, o - n * epais * W)])
    tip = g.vert(b, c)
    if pli:
        for (t, w), r in zip(profil, rows):
            g.pli.update({i: pli(t, j, w) for j, i in enumerate(r)})
        g.pli[tip] = pli(1.0, None, 0.0)
    tons = [mix(c, (1, 1, 1), 0.035), mix(c, (0, 0, 0), 0.13), mix(dos, (0, 0, 0), 0.13), mix(dos, (1, 1, 1), 0.02)]

    def f(ids, j):
        g.fc[len(g.f)] = tons[j]
        g.face(ids, PLUME)
    r = rows[0]
    f((r[0], r[1], r[2]), 1); f((r[0], r[2], r[3]), 2)
    francs = tons
    for i, (p, q) in enumerate(zip(rows, rows[1:])):
        if barre:
            bande = barre(i) if callable(barre) else barre if i % 2 else None
            d, e = (tuple(x * k for x in b) for b in bande or (c, dos))
            tons = [mix(d, (1, 1, 1), 0.035), mix(d, (0, 0, 0), 0.13), mix(e, (0, 0, 0), 0.13), mix(e, (1, 1, 1), 0.02)] if bande else francs
        for j in range(4):
            m = (j + 1) % 4
            f((p[j], q[m], p[m]), j)
            f((p[j], q[j], q[m]), j)
    tons = francs
    for j in range(4):
        f((rows[-1][j], tip, rows[-1][(j + 1) % 4]), j)


def _sur(P, t):
    """Point à la part t d'une ligne brisée."""
    P = [np.asarray(p, float) for p in P]
    d = [np.linalg.norm(b - a) for a, b in zip(P, P[1:])]
    s = t * sum(d)
    for a, b, l in zip(P, P[1:], d):
        if s <= l or b is P[-1]:
            return a + (b - a) * min(1.0, s / l)
        s -= l


def teinte(couleur, k=0.5, ecart=0.4):
    """Couleur d'une plume de couverture : racine assombrie (k), ton tiré au hasard plume par plume (écart)."""
    def f(p):
        c = tuple(x * (1.0 - ecart / 2 + ecart * _hasard(p)) for x in couleur(p)[:3])
        return mix((0, 0, 0), c, k), tuple(min(1.0, x * 1.12) for x in c)
    return f


def plumage(ou, long, large, sens, couleur, k=0.5, ecart=0.4, **kw):
    """Règle de plumes couchées, à passer à meches()."""
    d = dict(leve=0.07, epais=0.10, pas=(0.40, 0.70), droit=True, courbure=0.03, desordre=0.08, forme="meche", enfonce=0.004, nuance=0.10)
    d.update(kw)
    return Pelage(ou=ou, sens=sens, long=long, large=large, couleur=teinte(couleur, k, ecart), **d)


def ondule(p, g, ech=1.0):
    """Variation douce de -1 à 1, la même pour deux pièces qui se recouvrent."""
    x, y, z, a = abs(p.x) / ech, p.y / ech, p.z / ech, g * 1.7
    return 0.5 * (math.sin(21 * y + 17 * z + a) * math.cos(19 * z - 14 * x + 2.1 * a) + math.sin(37 * y - 31 * z + 3.3 * a + 19 * x))


# ----------------------------------------------------------------------------- aile repliée
def _spline(P, t):
    """Courbe douce qui passe par les points P, régulièrement espacés ; t de 0 à 1, prolongée au-delà."""
    P = np.asarray(P, float)
    n = len(P) - 1
    i = min(max(int(math.floor(t * n)), 0), n - 1)
    u = t * n - i
    b, c = P[i], P[i + 1]
    a = P[i - 1] if i > 0 else 2 * b - c
    d = P[i + 2] if i + 2 <= n else 2 * c - b
    if not 0 <= t <= 1:
        return b + (c - b) * u
    return 0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3)


class Bouclier:
    """Aile repliée : un bouclier bombé couché contre le flanc, sur lequel chaque sommet de l'aile a sa seconde place.

    Un point s'y repère par a, de l'épaule (0) à la pointe (1), et q, du dos (0) au ventre (1). Les places sont données depuis
    l'articulation de l'épaule : (vers l'arrière, vers le haut, vers l'extérieur), en mètres ; le jeu les incline dans la pente du
    dos et les plaque sur le flanc (Ailes.cs). L'épaule est faite du bras charnu étalé en coussin ; les couvertures du dessus font
    les rangs de tuiles, les rémiges dépassent derrière ; tout le dessous s'aplatit en secret contre le corps.

    L : longueur. hauteur : facteur sur la hauteur du contour. haut, bas, avant, bout : contour, en part de L. bombe : relief, en part de la hauteur. rentre : le bord du dos et
    celui du ventre reviennent vers le corps. cran : épaisseur d'un étage de plumes. biais : les rangs descendent plus loin côté dos."""

    AVANT = ((0.10, 0.100), (-0.02, 0.060), (-0.07, -0.055), (-0.035, -0.190), (0.09, -0.285))
    HAUT = ((0.10, 0.100), (0.38, 0.100), (0.67, 0.045), (0.94, -0.060))
    BAS = ((0.09, -0.285), (0.34, -0.325), (0.62, -0.270), (0.90, -0.155))
    BOUT = ((0.94, -0.060), (0.985, -0.110), (0.90, -0.155))

    def __init__(self, L, avant=AVANT, haut=HAUT, bas=BAS, bout=BOUT, bombe=0.24, rentre=(0.24, 0.02), cran=0.012, biais=0.0, coussin=0.27, rangs=((0.32, 0.72), (0.18, 0.54), (0.06, 0.39)), sec=(0.92, -0.10), pri=(0.90, 1.04), hauteur=1.0):
        self.L, (self.avant, self.haut, self.bas, self.bout) = L, ([(x, y * hauteur) for x, y in c] for c in (avant, haut, bas, bout))
        self.bombe, self.rentre, self.cran, self.biais, self.coussin, self.rangs, self.sec, self.pri = bombe, rentre, cran, biais, coussin, rangs, sec, pri

    def point(self, a, q, etage=0.0):
        q = min(1.0, max(0.0, q))
        F, R, H, D = _spline(self.avant, q), _spline(self.bout, q), _spline(self.haut, a), _spline(self.bas, a)
        c = [np.asarray(p, float) for p in (self.avant[0], self.avant[-1], self.bout[0], self.bout[-1])]
        p = F * (1 - a) + R * a + H * (1 - q) + D * q - ((c[0] * (1 - q) + c[1] * q) * (1 - a) + (c[2] * (1 - q) + c[3] * q) * a)
        u, h = 2 * q - 1, np.linalg.norm(H - D)
        plein = 0.15 + 0.85 * math.sin(math.pi / 2 * min(1.0, max(0.0, a) / 0.38))        # le bord de l'épaule se referme sur le corps
        e = h * (self.bombe * plein * (1 - u * u) - (self.rentre[0] if u < 0 else self.rentre[1]) * u * u) - 0.05 * h * max(0.0, 1 - a / 0.16) ** 2
        return (float(p[0] * self.L), float(p[1] * self.L), float((e + self.cran * etage) * self.L), float(e * self.L))

    def tuile(self, q, large, a0, a1, etage, crete=0.55):
        """Place d'une plume : axe q, de a0 à a1. Son bord du dos passe sous la voisine, son bord du ventre la recouvre."""
        a1 = min(max(a1, 0.96), a1 - self.biais * (q - 0.5))

        def f(t, j, w):
            cote = {0: 1, 2: -1}.get(j, 0)
            w = max(w, 0.92) if t < 0.55 else w
            return self.point(a0 + (a1 - a0) * t, q + cote * large * w / 2, etage - 2.4 * max(0.0, 1 - t / 0.6) + 0.35 * cote * w + {1: -crete, 3: crete}.get(j, 0.0) * min(1.0, 1.6 * (1 - t)))
        return f

    def primaire(self, i, n):
        """Primaire i sur n : rangées par paquets, elles ne montrent que trois larges pointes étagées au bout de l'aile."""
        t = min(2, 3 * i // n) / 2
        return self.tuile(0.74 - 0.30 * t, 0.62, 0.42, self.pri[0] + (self.pri[1] - self.pri[0]) * t, -0.06 * i, 0.3)

    def cache(self, q, a0=0.20, a1=0.58):
        """Place d'une plume du dessous : aplatie contre le corps, invisible."""
        return self.tuile(0.18 + 0.64 * q, 0.20, a0, a1 + self.biais * (0.18 + 0.64 * q - 0.5), -1.2, 0.15)

    def manche(self, g, i0, n, epaule=True):
        """Bras charnu (boudin à n pans, ajouté à g depuis le sommet i0) : étalé en coussin d'épaule, ou caché dessous."""
        m = (len(g.v) - i0 - 1) // n
        for k in range(i0, len(g.v)):
            r, j = divmod(k - i0, n)
            t = r / m
            c = math.cos(2 * math.pi * j / n) if r < m else 0.0
            dessus = r < m and 0 < j < n / 2
            if epaule:
                a = self.coussin * ((1 - c) / 2) ** 0.8 * (1 - 0.25 * abs(2 * t - 1) ** 3) + 0.05 * (r % 2) * (1 - c) / 2
                g.pli[k] = self.point(a, t, 5.0 if dessus or r == m else 1.0 if j == 0 else -1.0)
            else:
                g.pli[k] = self.point(0.10 + 0.07 * (1 - c), 0.2 + 0.6 * t, -1.0 if dessus else -1.4)


# ----------------------------------------------------------------------------- aile
def rang(g, os_, bouts, n, long, W, dy, couleur, dos=None, profil=COUVERTURE, graine=0, pli=0.0025, place=None):
    """Un rang de plumes : bases le long de os_, enfouies dans l'os, orientées vers les points de « bouts », longueur en part de l'écart."""
    for i in range(n):
        t = (i + 0.5) / n
        a, b = _sur(os_, t), _sur(bouts, t)
        o = np.array((0, dy + pli * (i % 2), 0))
        L = long(t) if callable(long) else long
        plume(g, a + o * (0.5 if dy < 0 else 0.85), a + (b - a) * L + o * 1.15, W(t) if callable(W) else W, DEVANT, couleur(t, i), dos(t, i) if dos else None, profil, graine=graine + i, epais=0.05, pli=place(t, i) if place else None)


def aile(bras_, main_, sec, pri, larges, couleurs, etages, jonction, k=1.0, n_sec=7, profil=REMIGE, alule=None, profil_sec=None, charniere=None, pli=None):
    """Aile gauche à demi ouverte -> (bras, main).

    bras_, main_ : points (x, y, z, rayon) de l'os charnu ; bras_[1] est l'épaule, main_[1] le poignet.
    sec, pri : bouts des secondaires (du corps vers le poignet) et des primaires (du poignet vers l'extérieur).
    larges : (secondaires, primaires, couvertures). k : échelle des épaisseurs.
    couleurs : fonctions (t, i) « sec », « pri », « dessus » (dos des rémiges) et « peau »(t, j, p) ; « barre », facultatif : (devant, dos) des barres.
    etages : [(longueur bras, longueur main, couleur bras, couleur main, côté)] ; côté 1 dessous, -1 dessus, du plus long au plus court.
    jonction : bouts des plumes portées par le bras sous la main, qui comblent l'écart quand le poignet s'ouvre.
    charniere : (nombre, angle) de plumes de la main cachées sous les secondaires ; en vol, le poignet tendu les étale et ferme l'échancrure.
    pli : Bouclier de l'aile repliée."""
    S = pli
    cache = (lambda q, *a: S.cache(q, *a)) if S else (lambda q, *a: None)
    B, M = Geo(), Geo()
    barre = couleurs.get("barre")
    prof_sec = profil_sec or (BARREE if barre else REMIGE)
    P = lambda q: np.asarray(q[:3], float)
    ob = [P(q) for q in bras_[1:] if q[0] <= main_[1][0] + 1e-6]
    om = [P(q) for q in main_[1:3]]
    bas = np.array((0, -0.02, -0.035)) * k
    ws, wp, wc = larges
    for i in range(n_sec):
        t = (i + 0.5) / n_sec
        plume(B, _sur(ob, t) + bas, _sur(sec, t) + np.array((0, 0.003 * i * k, 0)), ws, DEVANT, couleurs["sec"](t, i), couleurs["dessus"](t, i), prof_sec, graine=i, epais=0.05, galbe=0.02, barre=barre,
              pli=S and S.tuile(t, 1.7 / n_sec, 0.34, S.sec[0] + S.sec[1] * t, 1.0))
    n = len(pri)
    for i, b in enumerate(pri):
        t = i / (n - 1)
        plume(M, _sur(om, 0.94 * t) + bas * (1 - 0.4 * t), P(b) + np.array((0, 0.004 * i * k, 0)), wp * (1 - 0.20 * t), DEVANT, couleurs["pri"](t, i), couleurs["dessus"](1 + t, i),
              profil, graine=i + 9, epais=0.05, galbe=0.03 * t, barre=barre, pli=S and S.primaire(i, n))
    o0 = P(main_[1]) + bas * 1.2 + np.array((-0.018, -0.004, 0)) * k
    for i, b in enumerate(jonction):
        o = o0 + np.array((0.008 * i * k, 0, 0))
        b = P(b)
        plume(B, o, b, ws, DEVANT, couleurs["sec"](1, i), couleurs["dessus"](1, i), prof_sec, graine=i + 20, epais=0.04, barre=barre, pli=S and S.tuile(0.3 + 0.2 * i, 0.30, 0.36, 0.86, 0.6))
        for lb, lm, cb, cm, cote in (etages[0], next(e for e in etages if e[4] < 0)):
            e = np.array((0, (0.008 if cote > 0 else -0.034) * k, 0))
            plume(B, o + e * (0.5 if cote < 0 else 1.0), o + (b - o) * lb * 0.95 + e, wc, DEVANT, cb(1, i), None, COUVERTURE, graine=i + 24, epais=0.05, pli=cache(0.3 + 0.2 * i))
    if charniere:
        nc, ouvre = charniere
        d0 = P(pri[0]) - o0
        u = om[0] - ob[0]
        L0, L1 = np.linalg.norm(d0), np.linalg.norm(P(sec[-1]) - o0)
        d0 = d0 / L0
        u = u - d0 * u.dot(d0)
        u /= np.linalg.norm(u)
        for i in range(nc):
            q = (i + 1) / (nc + 0.6)
            a = math.radians(ouvre) * q
            for lg, w, prof, c, d, br, dy in ((1.0, ws, prof_sec, couleurs["sec"](1, i), couleurs["dessus"](1, i), barre, -0.004), (etages[0][0], wc, COUVERTURE, etages[0][2](1, i), None, None, 0.004), (0.5, wc, COUVERTURE, couleurs["dessus"](1, i), None, None, -0.012)):
                o = o0 + np.array((0, (dy - 0.0015 * i) * k, 0))
                plume(M, o, o + (d0 * math.cos(a) - u * math.sin(a)) * (L0 + (L1 - L0) * q) * lg, w, DEVANT, c, d, prof, graine=i + 50, epais=0.04, barre=br, pli=cache(0.2 + 0.6 * q, 0.30, 0.74))
    rgs = {1: 0, -1: 0}
    for q, (lb, lm, cb, cm, cote) in enumerate(etages):
        r = rgs[cote]
        rgs[cote] += 1
        dy = ((0.012, 0.024, 0.036)[r] if cote > 0 else (-0.030, -0.042, -0.050)[r]) * k
        w = wc * (1.0 - 0.06 * r) * (1.0 if cote > 0 else 1.12)
        nb, nm = (5 if r == 0 else 6, 6 if r == 0 else 5) if cote > 0 else (5, 5)
        dessus = lambda n_, f, recul: (lambda t, i: S.tuile(t, 1.45 / n_, S.rangs[r][0], S.rangs[r][1] - recul, 2.0 + r - 0.5 * f)) if S and cote < 0 else (lambda t, i: cache(t)) if S else None
        rang(B, ob, sec, nb, lb, w, dy, cb, graine=30 + 20 * q, place=dessus(nb, 0, 0.0))
        rang(M, om, pri, nm, lm, w * 0.84, dy, cm, graine=40 + 20 * q, place=dessus(nm, 1, 0.05))
    ib, im = len(B.v), len(M.v)
    B.add(boudin(lisse(bras_, 2), couleurs["peau"], n=8, plat=0.85, axe=(0, 0, 1), mat=POIL, nuance=0.22))
    M.add(boudin(lisse(main_, 2), couleurs["peau"], n=8, plat=0.75, axe=(0, 0, 1), mat=POIL, nuance=0.22))
    if S:
        S.manche(B, ib, 8)
        S.manche(M, im, 8, epaule=False)
    if alule:
        plume(M, alule[0], alule[1], wc * 0.75, DEVANT, alule[2], alule[2], COUVERTURE, graine=3, pli=cache(0.5))
    return B, M


def _de(k):
    """Tirage fixe de 0 à 1 pour le rang k."""
    return (math.sin(12.9898 * k + 4.1) * 43758.5453) % 1.0


def nappe(g, os_, bouts, rayon, rangs, n, graine, couleur, feston=0.10, pli=None):
    """Couvertures fondues en une nappe à grands plans, posée sur le dos de l'aile, de l'os vers le bout des rémiges.

    Repliée, l'aile resserre ses plumes en rayures : la nappe reste unie et fait l'épaule lisse de l'artwork.
    rangs : [(part de la corde, relief au-dessus de l'os)] ; couleur(part de la nappe, tirage de 0 à 1) ; le dernier bord est festonné, en larges bouts de plumes.
    pli : (Bouclier, étage, [a de chaque rang]) : place de la nappe sur l'aile repliée."""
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
            w += feston * (i % 2) if fin else 0.05 * _de(graine + 7 * i + k) if 0 < k else 0.0
            l.append(o + d * w + m * r * rayon + (u / n * 0.22 * (_de(graine + 3 * i + 11 * k) - 0.5) if 0 < i < n else 0))
        T.append((l, [p - m * (0.0 if k in (0, len(rangs) - 1) else 0.006) for k, p in enumerate(l)]))
    H = [[g.vert(p, couleur(0.5, 0.5)) for p in h] for h, _ in T]
    B = [[h[k] if k in (0, len(rangs) - 1) else g.vert(p, couleur(0.5, 0.5)) for k, p in enumerate(b_)] for h, (_, b_) in zip(H, T)]
    if pli:
        S, etage, A = pli
        for i, (h, b_) in enumerate(zip(H, B)):
            for k in range(len(rangs)):
                creux = 1.6 * max(0.0, 1 - A[k] / S.coussin)      # sous le coussin, la nappe s'efface
                a = A[k] + (0.06 * (i % 2) - S.biais * (i / n - 0.5) if k == len(rangs) - 1 else 0.0)
                g.pli[b_[k]] = S.point(a, i / n, etage - 0.5 - creux)
                g.pli[h[k]] = S.point(a, i / n, etage - creux)

    def f(ids, c):
        g.fc[len(g.f)] = c
        g.face(ids, PLUME)
    for i in range(n):
        for k in range(len(rangs) - 1):
            for S, sens in ((H, 1), (B, -1)):
                p, q, r, s_ = S[i][k], S[i + 1][k], S[i + 1][k + 1], S[i][k + 1]
                for h, tri in enumerate(((p, q, r), (p, r, s_)) if (i + k) % 2 else ((p, q, s_), (q, r, s_))):
                    f(tri[::sens], couleur(k / (len(rangs) - 1), _de(graine + 5 * i + 13 * k + h)))


# ----------------------------------------------------------------------------- queue
def eventail(segs, base, bout, ouvre, W, couleur, couvre, n=12, k=1.0, creux=0.03, tombe=0.0, barre=None):
    """Rectrices en éventail de base (y, z) à bout (y, z), demi-largeur « ouvre » au bout, bords abaissés de « tombe » ; puis leurs couvertures.

    couleur(u, i) et couvre(dessus, i) : u de -1 à 1. Remplit segs[1] et segs[2]."""
    (y0, z0), (y1, z1) = base, bout
    haut = np.array((0, -(z1 - z0), y1 - y0))
    haut = haut / np.linalg.norm(haut) * (1 if haut[2] > 0 else -1)
    for i in range(n):
        u = (2 * i - n + 1) / (n - 1)
        e = 0.004 * k * (1 - abs(u)) * n / 2
        a = (0.030 * k * u, y0, z0 + e - (0.010 * k + 0.3 * tombe) * abs(u))
        b = (ouvre * u, y1 + creux * abs(u), z1 + (creux - tombe) * abs(u) + e)
        c, d = couleur(u, i)
        plume(segs[1] if abs(u) > 0.5 else segs[2], a, b, W, haut, c, d, graine=i, epais=0.05, profil=BARREE if barre else [(0.0, 0.45), (0.35, 0.85), (0.86, 1.0), (0.96, 0.66)], barre=barre)
    m = max(5, n // 2)
    for i in range(m):
        u = (2 * i - m + 1) / (m - 1)
        for s, L in ((1, 0.55), (-1, 0.48)):
            o = haut * 0.021 * k * s
            a = np.array((0.026 * k * u, y0 + 0.01 * k, z0)) + o
            b = np.array((ouvre * u * L * 1.05, y0 + (y1 - y0) * L, z0 + (z1 - z0) * L)) + o * 0.7
            plume(segs[1], a, b, W * 1.05, haut, couvre(s > 0, i), None, COUVERTURE, graine=i + 20 * s, epais=0.05)


# ----------------------------------------------------------------------------- patte
def serre(base, bout, r, col, clair):
    """Griffe en faucille : elle monte un peu, puis plonge vers le sol."""
    a, b = np.asarray(base, float), np.asarray(bout, float)
    h = np.array((0, 0, 1.0))
    L = np.linalg.norm(b - a)
    pts = [tuple(p) + (q,) for p, q in ((a, r), (a + (b - a) * 0.38 + h * L * 0.26, r * 0.92), (a + (b - a) * 0.78 + h * L * 0.20, r * 0.60), (b, 0.0004))]
    return boudin(lisse(pts, 2), lambda t, j, p: mix(col, clair, 0.45 if j in (0, 1) else 0.0), n=6, plat=0.8, axe=(0, 0, 1), nuance=0.05)


def pied(cx, cy, haut, peau, col, clair, k=1.0, doigts=((4, 0.082, 0.0165), (52, 0.074, 0.0155), (-48, 0.074, 0.0155), (176, 0.058, 0.0155)), griffe_=0.056):
    """Pied d'oiseau : trois doigts devant, un derrière, phalanges renflées. haut : hauteur de la cheville. peau(t, j, p) : couleur."""
    g = Geo()
    g.add(boudin([(cx, cy - 0.004 * k, haut + 0.010 * k, 0.0150 * k), (cx, cy, haut * 0.75, 0.0190 * k), (cx, cy + 0.006 * k, 0.028 * k, 0.0240 * k), (cx, cy + 0.006 * k, 0.010 * k, 0.0160 * k)], peau, n=7, axe=(0, 1, 0), nuance=0.06))
    for a, L, r in doigts:
        L, r = L * k, r * k
        d = np.array((math.sin(math.radians(a)), math.cos(math.radians(a))))
        o = np.array((cx, cy + 0.004 * k))
        q = lambda s, z: tuple(o + d * s) + (z * k,)
        g.add(boudin([q(0.008 * k, 0.029) + (r * 1.05,), q(0.36 * L, 0.026) + (r * 0.92,), q(0.52 * L, 0.022) + (r * 0.80,), q(0.74 * L, 0.024) + (r * 1.02,), q(L, 0.024) + (r * 0.98,), q(L * 1.16, 0.020) + (r * 0.35,)],
                     peau, n=6, plat=0.95, axe=(0, 0, 1), nuance=0.06))
        g.add(serre(q(L * 1.02, 0.026), q(L + griffe_ * k, 0.0), r * 0.80, col, clair))
    return g


def palmes(cx, cy, haut, peau, ton, ombre, col, clair, k=1.0, doigts=((2, 0.190, 0.0150), (40, 0.170, 0.0140), (-38, 0.170, 0.0140), (168, 0.055, 0.0125)), griffe_=0.026, creux=0.88):
    """Pied palmé : trois doigts (angle, longueur, rayon) tendus de peau, le premier au milieu, un pouce derrière. creux : bord de la palme, en part des doigts."""
    g = pied(cx, cy, haut, peau, col, clair, k=k, doigts=doigts, griffe_=griffe_)
    m = Maille()
    o = np.array((cx, cy + 0.004 * k, 0))
    d = lambda a, L, z: o + np.array((math.sin(math.radians(a)) * L, math.cos(math.radians(a)) * L, z)) * k
    (am, Lm, _), (ae, Le, _), (ai, Li, _) = doigts[:3]
    for a, b, La, Lb in ((ai, am, Li, Lm), (am, ae, Lm, Le)):
        c = 0.5 * (a + b)
        haut_ = [d(c, 0.010, 0.024), d(a, 0.55 * La, 0.020), d(c, 0.55 * La, 0.013), d(b, 0.55 * Lb, 0.020), d(a, 0.98 * La, 0.016), d(c, creux * min(La, Lb), 0.009), d(b, 0.98 * Lb, 0.016)]
        H = [m.vert(tuple(p), ton) for p in haut_]
        B = [m.vert(tuple(p - np.array((0, 0, 0.005 * k))), ombre) for p in haut_]
        for q, tri in enumerate([(0, 2, 1), (0, 3, 2), (1, 2, 5), (1, 5, 4), (2, 3, 5), (3, 6, 5)]):
            m.fc[len(m.f)] = mix(ton, ombre, 0.25 + 0.14 * (q % 3))
            m.face(tuple(H[i] for i in tri), DUR)
            m.fc[len(m.f)] = ombre
            m.face(tuple(B[i] for i in tri[::-1]), DUR)
        for i, j in ((4, 5), (5, 6)):
            for tri in ((H[i], H[j], B[j]), (H[i], B[j], B[i])):
                m.fc[len(m.f)] = ombre
                m.face(tri, DUR)
    g.add(m)
    return g


BEC_HAUT = ((1.0, 0.0), (0.55, 0.62), (-0.25, 1.0), (-1.0, 0.72), (-1.0, -0.72), (-0.25, -1.0), (0.55, -0.62))       # arête vive dessus, dessous plat
BEC_BAS = ((1.0, 0.72), (0.25, 1.0), (-0.55, 0.66), (-1.0, 0.0), (-0.55, -0.66), (0.25, -1.0), (1.0, -0.72))


def lame(stations, couleur, section=BEC_HAUT, nuance=0.06, graine=3, mat=DUR):
    """Moitié de bec dessinée de profil : stations (y, z du bord du dessus, y, z du bord du dessous, demi-largeur), de la base à la pointe.

    section : tour en (hauteur de 1, dessus, à -1, dessous ; part de la demi-largeur). couleur(t, j, p) comme boudin."""
    g = Maille()
    rows = []
    for ya, za, yb, zb, w in stations:
        rows.append([g.vert((w * x, (ya + yb) / 2 + v * (ya - yb) / 2, (za + zb) / 2 + v * (za - zb) / 2), (1, 1, 1)) for v, x in section])
    n, m = len(section), len(rows) - 1
    tri = [(t, i, j) for i, (a, b) in enumerate(zip(rows, rows[1:])) for j in range(n) for k in ((j + 1) % n,) for t in ((a[j], a[k], b[k]), (a[j], b[k], b[j]))]
    tri += [((rows[0][0], rows[0][j + 1], rows[0][j]), 0, j) for j in range(1, n - 1)] + [((rows[-1][0], rows[-1][j], rows[-1][j + 1]), m - 1, j) for j in range(1, n - 1)]
    P = lambda i: np.asarray(g.v[i], float)
    vol = sum(float(np.dot(P(a), np.cross(P(b), P(c)))) for (a, b, c), _, _ in tri)
    for t, i, j in tri:
        ce = sum((g.v[k] for k in t), Vector((0, 0, 0))) / 3
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + nuance * _alea(ce, graine))) for x in couleur((i + 0.5) / m, j, ce)[:3])
        g.face(t if vol > 0 else t[::-1], mat)
    return g


def oeil_rond(R, iris, iris2, cerne, k=0.86, pupille=0.62, reflet=0.22):
    """Œil d'oiseau presque rond, cerné d'un anneau de peau."""
    n = 10
    anneau = lambda r, e: [(r * R * math.cos(2 * math.pi * j / n + 0.3), r * R * e * math.sin(2 * math.pi * j / n + 0.3)) for j in range(n)]
    return oeil_amande(R, iris, iris2, anneau(1.12 * k, 0.94), anneau(0.90 * k, 0.90), cerne, reflet=reflet, pupille=pupille, galbe=14.0)
