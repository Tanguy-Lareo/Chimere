"""Aile de peau repliée (dragon, roussette) : comme les plumes de `oiseau.Bouclier`, chaque sommet a une seconde place contre le flanc.

Les doigts se rassemblent en faisceau du poignet vers la croupe et font les arêtes ; entre eux la membrane rentre en soufflet, plis visibles.
Un point du bouclier se repère par a, de l'épaule (0) à la pointe (1), et q, du dos (0) au ventre (1).
"""
import math

import numpy as np

from atelier import lisse
from oiseau import Bouclier


class Voilure:
    """bouclier : contour et bombé. lignes : nom -> [(u, a, q)], trajet replié d'un doigt, d'un bras ou d'un bord, u de 0 à 1 le long de sa ligne ouverte.

    prof : hauteur des arêtes au-dessus du fond des plis, en part de L.
    ech : échelle entre le modèle décrit et la pièce exportée."""

    def __init__(self, bouclier, lignes, prof=0.040, ech=1.0, feston=0.06):
        self.B, self.prof, self.ech, self.feston = bouclier, prof, ech, feston
        self.B.cran = 1.0                                                # les étages se disent en part de L
        self.lignes = {n: np.array(lisse(l, 6)) for n, l in lignes.items()}

    def en(self, nom, u):
        l = self.lignes[nom]
        return np.array([np.interp(u, l[:, 0], l[:, k]) for k in (1, 2)])

    def sens(self, A, B, retourne):
        """Face de la voile A-B qui se retrouve dehors : 1, celle de la normale du modèle (« retourne » : on l'a inversée après le produit A x B)."""
        p, a, b = self.en(A, 0), self.en(A, 0.5), self.en(B, 0.5)
        return (1 if (a[0] - p[0]) * (b[1] - p[1]) > (a[1] - p[1]) * (b[0] - p[0]) else -1) * (-1 if retourne else 1)

    def toile(self, A, B, u, v, cote=0, feston=0.0, plis=2, etage=0.0):
        """Place d'un point de la membrane tendue de la ligne A à la ligne B ; feston : celui de l'aile ouverte, presque effacé une fois replié."""
        s = math.sin(math.pi * v) ** 0.65 if 0 < v < 1 else 0.0
        u = u / (1 - feston * s) * (1 - self.feston * s)
        a, q = self.en(A, u) * (1 - v) + self.en(B, u) * v
        creux = max(abs(math.sin(math.pi * plis * v)) ** 0.8, 0.40 * math.sin(math.pi * v)) if 0 < v < 1 else 0.0
        return self.B.point(a, q, etage + self.prof * (1 - 0.92 * creux * min(1.0, u / 0.28)) + 0.0012 * cote)

    def tube(self, g, i0, n, chemin, plat=0.8, dehors=False, etage=0.0, gros=1.0):
        """Os (boudin à n pans ajouté à g depuis le sommet i0) couché le long de chemin(t) -> (a, q). dehors : son premier pan regarde dehors, et non vers le dos. etage(t), gros(t) : relief et grosseur, constants ou non."""
        P = np.array([tuple(p) for p in g.v[i0:]])
        rangs = [P[k:k + n] for k in range(0, len(P), n)]
        C = np.array([r.mean(0) for r in rangs])
        l = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))])
        l = l / l[-1]
        e = etage if callable(etage) else lambda t: etage
        ici = lambda t: np.array(self.B.point(*chemin(t), e(t) + self.prof))
        for i, r in enumerate(rangs):
            c, d = ici(l[i]), ici(min(1, l[i] + 0.02)) - ici(max(0, l[i] - 0.02))
            d = d[:2] / (np.linalg.norm(d[:2]) + 1e-9)
            d = np.array((d[0], d[1], 0.0))
            un = np.array((0.0, 0.0, 1.0)) if dehors else np.array((-d[1], d[0], 0.0)) * (1 if d[0] >= 0 else -1)      # dehors, ou vers le dos
            deux = -np.cross(d, un)                                                          # le modèle est décrit en repère de main gauche
            R = (gros(l[i]) if callable(gros) else gros) * self.ech * float(np.mean(np.linalg.norm(r - C[i], axis=1)))
            for j in range(len(r)):
                th = 2 * math.pi * j / n
                x = R * (math.cos(th) * un + math.sin(th) * deux)
                g.pli[i0 + i * n + j] = (c[0] + x[0], c[1] + x[1], c[2] + plat * x[2], c[3])

    def rigide(self, g, i0, centre, ou, etage=0.0, k=1.0, tangage=0.0):
        """Griffe : portée d'un bloc du point « centre » du modèle au point (a, q) du bouclier. tangage : vers le bas, en degrés."""
        c = np.array(self.B.point(*ou, etage + self.prof))
        s, co = math.sin(math.radians(tangage)), math.cos(math.radians(tangage))
        for i in range(i0, len(g.v)):
            x, y, z = (np.array(tuple(g.v[i])) - np.asarray(centre, float)) * self.ech * k
            y, z = y * co + z * s, z * co - y * s
            g.pli[i] = (c[0] - y, c[1] + z, c[2] + x, c[3])


def endroit(g, dit=""):
    """Contrôle : chaque morceau fermé garde son endroit une fois replié, sinon ses facettes seraient retournées. Renvoie les morceaux fautifs."""
    up = list(range(len(g.v)))

    def f(x):
        while up[x] != x:
            up[x] = up[up[x]]
            x = up[x]
        return x
    for ids, _ in g.f:
        for i in ids[1:]:
            up[f(i)] = f(ids[0])
    vol = {}
    for ids, _ in g.f:
        for k in range(1, len(ids) - 1):
            t = (ids[0], ids[k], ids[k + 1])
            a = [np.array(tuple(g.v[i])) for i in t]
            b = [np.array(g.pli[i][:3]) for i in t]
            w = vol.setdefault(f(ids[0]), [0.0, 0.0])
            w[0] += np.dot(a[0], np.cross(a[1], a[2]))
            w[1] += np.dot(b[0], np.cross(b[1], b[2]))
    faux = [(k, w) for k, w in vol.items() if w[0] * w[1] > 1e-13]
    if faux or len(g.pli) != len(g.v):
        print("REPLI", dit, "morceaux retournés :", [(k, "%.2e %.2e" % tuple(w)) for k, w in faux], "sommets sans place :", len(g.v) - len(g.pli))
    return faux
