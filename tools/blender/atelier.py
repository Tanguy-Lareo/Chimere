"""Atelier : la boîte à outils des modèles « définitifs » (artworks 09 à 11). Voir docs/guide-modeles.md.

Une pièce se fabrique en trois temps :

    vol = Volume(); vol.ell(...); vol.chain(...)          # 1. l'anatomie : masses fondues, creux, plans
    m = facettes(vol, tris=1200, voxel=0.006)             # 2. des facettes franches, larges sur les plats,
    m = coupe(m, masque)                                  #    puis découpées net le long des limites de couleur
    peindre(m, robe)                                      #    une couleur par facette
    m.add(meches(vol, Pelage(...), graine=1))             # 3. mèches, plumes ou écailles posées en couches

Tout se décrit dans UN repère pour l'animal entier (x gauche, y avant, z haut, sol à z = 0) : les pièces
voisines tombent juste, et `Animal` retranche l'origine de chacune à l'export.

Deux matières s'ajoutent à « Peau » et « Dur » :
    ROBE « Robe » : la chair aux couleurs d'origine, soudée aux pièces voisines comme « Peau » ;
    PLUME « Plume » : grandes plumes plates des ailes, de la queue, d'une collerette ; comme « Poil », liseré atténué ;
    POIL « Poil » : mèches, plumes, écailles. Jamais soudées ni décimées ; chacune suit la peau d'un bloc.
                    L'alpha de la couleur va de 0 (racine) à 1 (pointe).
"""
import math

import bmesh
import bpy
import numpy as np
from mathutils import Euler, Vector

import remesh
import sculpt
from chimlib import DUR, PLUME, POIL, ROBE, Geo, Piece, srgb  # noqa: F401
from sculpt import Champ, Sculpt


# ----------------------------------------------------------------------------- petites aides
def mix(a, b, t):
    """Mélange de deux couleurs ou points."""
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def pas(a, b, x):
    """Passage doux de 0 (x <= a) à 1 (x >= b) ; a > b l'inverse."""
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def courbe(pts):
    """Fonction affine par morceaux : courbe([(x0, y0), (x1, y1)...])(x). Accepte un tableau."""
    xs, ys = [p[0] for p in pts], [p[1] for p in pts]
    return lambda x: np.interp(x, xs, ys)


def tuiles(s, c, pas_, large, haut, pointe=0.35, creux=0.12):
    """Relief de plaques qui se chevauchent, pour `Volume.releve`. s, c : coordonnées le long de la pousse et en travers.

    Chaque rang monte doucement sur `pas_` mètres puis retombe d'un coup de `haut` ; son bord est en dents de `large`
    mètres, décalées d'un rang à l'autre (pointe : part du pas). creux : largeur de la retombée, en part du pas."""
    rang = np.floor(s / pas_)
    tri = np.abs(((c / large + 0.5 * rang) % 1.0) * 2 - 1)
    u = s / pas_ + pointe * tri
    f = u - np.floor(u)
    return haut * np.where(f < 1 - creux, 0.15 + 0.85 * f / (1 - creux), 0.15 + 0.85 * (1 - f) / creux)


def _unit(v):
    return v / max(float(np.linalg.norm(v)), 1e-9)


# ----------------------------------------------------------------------------- 1. volumes
class Volume(Sculpt):
    """Sculpt (sculpt.py) sans adoucissement caché : `k` est la largeur réelle du fondu, en mètres."""

    def _push(self, fn, k, cut, lo, hi):
        self.ops.append((fn, k, cut, np.asarray(lo, float), np.asarray(hi, float)))
        return self

    def ajoute(self, autre, k=0.0):
        """Fond un autre volume (déjà complet, avec ses creux) dans celui-ci."""
        adds = [o for o in autre.ops if not o[2]]
        lo, hi = np.min([o[3] for o in adds], axis=0), np.max([o[4] for o in adds], axis=0)
        return self._push(autre.d, k, False, lo, hi)

    def etire(self, e):
        """Copie dilatée par axe (e = facteurs), pour tailler des facettes allongées : voir `fini`."""
        e = np.asarray(e, float)
        adds = [o for o in self.ops if not o[2]]
        v = Volume(self.sym)
        return v._push(lambda p: self.d(p / e) * e.min(), 0, False, np.min([o[3] for o in adds], axis=0) * e, np.max([o[4] for o in adds], axis=0) * e)

    def releve(self, fn, haut):
        """Copie gonflée de fn(points) mètres (0 à `haut`) : plaques qui se recouvrent, plis, bourrelets. Voir `tuiles`."""
        adds = [o for o in self.ops if not o[2]]
        v = Volume(self.sym)
        return v._push(lambda p: self.d(p) - fn(p), 0, False, np.min([o[3] for o in adds], axis=0) - haut, np.max([o[4] for o in adds], axis=0) + haut)

    def tranche(self, fn, k=0.004):
        """Creuse partout où fn(points) < 0 (tableau de distances approchées) : ligne de bouche, plan incurvé."""
        return self._push(fn, k, True, np.zeros(3), np.zeros(3))

    def poser(self, p):
        """Point de la surface le plus proche de p, et sa normale."""
        p = np.asarray(p, float)
        for _ in range(6):
            p = p - self.d(p[None])[0] * self.grad(p[None])[0] * 0.9
        return p, self.grad(p[None])[0]


# ----------------------------------------------------------------------------- 2. facettes
def _decime(v, f, but, agressif=7):
    """Décimation par quadriques (modificateur Decimate) : garde les plis, étale les plats."""
    me = bpy.data.meshes.new("dec")
    me.from_pydata([tuple(p) for p in v], [], f)
    ob = bpy.data.objects.new("dec", me)
    bpy.context.scene.collection.objects.link(ob)
    mod = ob.modifiers.new("dec", 'DECIMATE')
    mod.ratio = min(1.0, but / max(len(f), 1))
    mod.use_collapse_triangulate = True
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    out = ev.to_mesh()
    vv = np.array([tuple(p.co) for p in out.vertices], float).reshape(-1, 3)
    ff = [tuple(p.vertices) for p in out.polygons]
    ev.to_mesh_clear()
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(me)
    return vv, ff


def _moitie(v, quads, sym):
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in v]
    for q in quads:
        if len(set(q)) == 4:
            try:
                bm.faces.new([vs[i] for i in q])
            except ValueError:
                pass
    if sym:
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=(0, 0, 0),
                               plane_no=(1, 0, 0), clear_inner=True)
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='SHORT_EDGE')
    bm.verts.index_update()
    out = (np.array([tuple(p.co) for p in bm.verts], float), [tuple(p.index for p in q.verts) for q in bm.faces])
    bm.free()
    return out


class Maille(Geo):
    """Geo dont on garde le volume d'origine : on peut encore le découper, le peindre, y planter des mèches."""
    champ = None
    sym = False


def facettes(vol, tris, voxel=0.006, doux=0.8, regul=0.35, tours=3, mat=ROBE):
    """Maille le volume en ~tris facettes : larges et allongées sur les plats, fines dans les plis.

    doux : adoucissement avant facettage, en voxels ; regul : 0 = décimation brute (éclats possibles),
    1 = triangles presque égaux. Le volume est symétrisé si vol.sym."""
    v, quads, champ = vol._nets(voxel, doux)
    half = vol.sym
    but = tris / (2 if half else 1)
    vv, ff = _moitie(v, quads, half)
    vv, ff = _decime(vv, ff, but)
    m = remesh._Mesh(vv, ff, half)
    for _ in range(tours):
        remesh._flips(m, champ)
        P = np.array(m.p)
        N = champ.grad(P)
        # Un sommet posé sur un pli ne glisse pas : la normale y tourne vite.
        t, u = remesh._tangents(N)
        h = 0.35 * math.sqrt(4 / math.sqrt(3) * sum(np.linalg.norm(m.normal(t_)) / 2 for t_ in m.f.values()) / len(m.f))
        K = np.zeros(len(P))
        for w in (t, u):
            K = np.maximum(K, np.linalg.norm(champ.grad(P + w * h) - champ.grad(P - w * h), axis=1) / 2)
        libre = np.clip(1.1 - 1.6 * K, 0.0, 1.0) * regul
        Q = P.copy()
        for i in range(len(P)):
            if not m.vf[i] or libre[i] <= 0:
                continue
            ring = [k for k in m.ring(i) if not m.mid[i] or m.mid[k]]
            if len(ring) < 2:
                continue
            d = P[ring].mean(0) - P[i]
            Q[i] = P[i] + libre[i] * (d - N[i] * (d @ N[i]))
        mid = np.array(m.mid, bool)
        if half:
            Q[~mid, 0] = np.maximum(Q[~mid, 0], 1e-4)
        m.p = list(remesh._project(Q, mid, champ))
    vv, ff, _ = m.arrays()
    base = math.sqrt(4 / math.sqrt(3) * sum(np.linalg.norm(np.cross(vv[b] - vv[a], vv[c] - vv[a])) / 2 for a, b, c in ff) / max(len(ff), 1))
    vv = remesh._gonfle(vv, ff, champ, half, base)
    g = Maille()
    g.champ, g.sym = champ, half
    g.v = [Vector(p) for p in np.round(vv, 5)]
    g.c = [(1, 1, 1)] * len(g.v)
    g.f = [(t, mat) for t in ff]
    bord = {}
    for a, b, c in ff:
        for x, y in ((a, b), (b, c), (c, a)):
            bord[(min(x, y), max(x, y))] = bord.get((min(x, y), max(x, y)), 0) + 1
    ouvert = [e for e, n in bord.items() if n == 1 and not (half and all(abs(vv[i][0]) < 2e-5 for i in e))]
    if ouvert:
        print("[atelier] ATTENTION : %d arêtes ouvertes" % len(ouvert))
    return g


# ----------------------------------------------------------------------------- 2 bis. taille en grands plans
def _oreille(P, boucles, n, interdits=()):
    """Triangule un polygone (P : points 3D ; boucles d'indices, la plus longue d'abord, les autres sont des trous).

    Chaque arête du bord sert exactement une fois : le maillage reste fermé quoi qu'il arrive."""
    t = _unit(np.cross(n, (0, 0, 1)) if abs(n[2]) < 0.9 else np.cross(n, (1, 0, 0)))
    u = np.cross(n, t)
    X = {i: (float(P[i] @ t), float(P[i] @ u)) for b in boucles for i in b}
    long_ = lambda b: sum(math.dist(X[i], X[j]) for i, j in zip(b, b[1:] + b[:1]))
    boucles = sorted((list(b) for b in boucles), key=long_, reverse=True)
    b = boucles[0]
    for trou in boucles[1:]:
        i, j = min(((i, j) for i in range(len(b)) for j in range(len(trou))), key=lambda q: math.dist(X[b[q[0]]], X[trou[q[1]]]))
        b = b[:i + 1] + trou[j:] + trou[:j + 1] + b[i:]
    aire = lambda a, c, d: (X[c][0] - X[a][0]) * (X[d][1] - X[a][1]) - (X[c][1] - X[a][1]) * (X[d][0] - X[a][0])
    out = []
    while len(b) > 3:
        best, choix = -1e18, 0
        for k in range(len(b)):
            a, c, d = b[k - 1], b[k], b[(k + 1) % len(b)]
            s = aire(a, c, d)
            l2 = max(math.dist(X[a], X[c]), math.dist(X[c], X[d]), math.dist(X[a], X[d])) ** 2 + 1e-12
            q = s / l2                                              # hauteur relative : évite les éclats
            if s <= 1e-10 or len({a, c, d}) < 3:
                q -= 10
            elif any(p not in (a, c, d) and aire(a, c, p) > 0 and aire(c, d, p) > 0 and aire(d, a, p) > 0 for p in b):
                q -= 5
            if (min(a, d), max(a, d)) in interdits:
                q -= 20
            if q > best:
                best, choix = q, k
        out.append((b[choix - 1], b[choix], b[(choix + 1) % len(b)]))
        del b[choix]
    out.append(tuple(b))
    return [f for f in out if len(set(f)) == 3]


def taille(vol, plans, voxel, robe, zone=None, compact=0.25, nuance=0.08, tol=0.20, doux=0.5, graine=1, mat=ROBE, plat=1.0, _v0=None):
    """Taille le volume en `plans` grands plans à bords droits, comme sur les artworks : quelques polygones irréguliers
    qui suivent les muscles, chacun d'un seul ton, au lieu de triangles réguliers.

    Les facettes fines du volume sont regroupées par orientation (approximation variationnelle), chaque groupe est
    aplati, puis on ne garde que ses coins. zone(p, n) -> étiquette : un plan ne chevauche jamais deux zones, la limite
    devient donc une arête. robe(p, n) -> couleur, moyennée sur le plan. compact : 0 = longs éclats le long des formes,
    1 = plans trapus. `plans` compte la moitié x >= 0 si le volume est symétrique ; compter 2 à 3 triangles par plan."""
    import heapq
    demande = plans
    v, quads, champ = vol._nets(voxel, doux)
    sym = vol.sym
    P, F = _moitie(v, quads, sym)
    F = np.array(F, int)
    a, b, c = P[F[:, 0]], P[F[:, 1]], P[F[:, 2]]
    cr = np.cross(b - a, c - a)
    A = np.maximum(np.linalg.norm(cr, axis=1) / 2, 1e-12)
    C = (a + b + c) / 3
    N = champ.grad(C)
    nf = len(F)
    # voisinage
    ar = {}
    for f, t in enumerate(F.tolist()):
        for x, y in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
            ar.setdefault((min(x, y), max(x, y)), []).append(f)
    sain = all(len(l) == 2 or (len(l) == 1 and sym and abs(P[x][0]) < 2e-5 and abs(P[y][0]) < 2e-5) for (x, y), l in ar.items())
    if not sain and voxel > 0.6 * (_v0 or voxel):      # deux nappes se touchent dans la grille : on la décale
        return taille(vol, plans, voxel * 0.93, robe, zone, compact, nuance, tol, doux, graine, mat, plat, _v0 or voxel)
    vois = [[] for _ in range(nf)]
    for l in ar.values():
        for x in l:
            vois[x] += [y for y in l if y != x]
    L = [zone(Vector(p), Vector(n)) for p, n in zip(C, N)] if zone else [0] * nf
    # morceaux d'une même zone ; les miettes rejoignent leur voisine
    for passe in range(3):
        comp, morceaux = [-1] * nf, []
        for s in range(nf):
            if comp[s] >= 0:
                continue
            pile, comp[s], m = [s], len(morceaux), []
            while pile:
                x = pile.pop()
                m.append(x)
                for y in vois[x]:
                    if comp[y] < 0 and L[y] == L[x]:
                        comp[y] = comp[s]
                        pile.append(y)
            morceaux.append(m)
        petits = [m for m in morceaux if A[m].sum() < 6 * voxel * voxel]
        if not petits or len(petits) == len(morceaux):
            break
        for m in petits:
            autres = [L[y] for x in m for y in vois[x] if L[y] != L[x]]
            if autres:
                e = max(sorted(set(map(str, autres))), key=lambda k: sum(str(o) == k for o in autres))
                e = next(o for o in autres if str(o) == e)
                for x in m:
                    L[x] = e
    R2 = A.sum() / max(plans, 1)
    graines = [m[int(np.argmin(((C[m] - C[m].mean(0)) ** 2).sum(1)))] for m in morceaux]
    rng = np.random.default_rng(graine)
    cout = lambda f, K, M: A[f] * (((N[f] - K) ** 2).sum(-1) + compact * ((C[f] - M) ** 2).sum(-1) / R2)

    def pousse(graines, K, M):
        de = np.full(nf, -1)
        tas = []
        for k, s in enumerate(graines):
            tas.append((-1.0, k, s, k))
        heapq.heapify(tas)
        cpt = len(tas)
        while tas:
            _, _, f, k = heapq.heappop(tas)
            if de[f] >= 0:
                continue
            de[f] = k
            libres = [y for y in vois[f] if de[y] < 0 and L[y] == L[f]]
            for y in libres:
                heapq.heappush(tas, (float(cout(y, K[k], M[k])), cpt, y, k))
                cpt += 1
        return de

    def ajuste(de, n):
        K = np.stack([np.bincount(de, N[:, i] * A, n) for i in range(3)], 1)
        K /= np.maximum(np.linalg.norm(K, axis=1, keepdims=True), 1e-12)
        s = np.maximum(np.bincount(de, A, n), 1e-15)
        return K, np.stack([np.bincount(de, C[:, i] * A, n) for i in range(3)], 1) / s[:, None]

    def recentre(de, K, M):
        e = cout(np.arange(nf), K[de], M[de]) / A
        o = np.lexsort((e, de))
        return [int(o[i]) for i in np.unique(de[o], return_index=True)[1]]
    K, M = N[graines], C[graines]
    tour = 0
    while True:
        de = pousse(graines, K, M)
        K, M = ajuste(de, len(graines))
        manque = plans - len(graines)
        if manque <= 0:
            tour += 1
            if tour > 7:
                break
            graines = recentre(de, K, M)
            continue
        # nouvelles graines là où l'erreur est la plus forte
        e = cout(np.arange(nf), K[de], M[de])
        tot = np.bincount(de, e, len(graines))
        graines = recentre(de, K, M)
        for k in np.argsort(-tot, kind="stable")[:max(1, min(manque, len(graines) // 3 + 1))]:
            m = np.flatnonzero(de == k)
            if len(m) > 4:
                f = int(m[np.argmax(e[m] / A[m])])
                if f not in graines:
                    graines.append(f)
                    K, M = np.vstack([K, N[f]]), np.vstack([M, C[f]])
        if len(graines) == len(tot):
            plans = len(graines)
    n = len(graines)
    # bords entre plans
    bord, au_bord = {}, {}
    for (x, y), l in ar.items():
        g = sorted({int(de[f]) for f in l} | ({-1} if len(l) == 1 else set()))
        if len(g) > 1:
            bord.setdefault(x, []).append(y)
            bord.setdefault(y, []).append(x)
            for i in (x, y):
                au_bord.setdefault(i, set()).update(g)
    coin = {i for i, l in bord.items() if len(l) != 2 or len(au_bord[i]) > 2}

    def chaines():
        vus = set()
        for s in sorted(coin):
            for y in bord[s]:
                if (s, y) in vus:
                    continue
                ch = [s, y]
                while ch[-1] not in coin:
                    x = ch[-1]
                    ch.append(next(k for k in bord[x] if k != ch[-2]))
                vus.add((ch[0], ch[1]))
                vus.add((ch[-1], ch[-2]))
                yield ch
    # boucles sans coin : trois points répartis
    for passe in range(2):
        atteint = {i for ch in chaines() for i in ch}
        for s in sorted(bord):
            if s in atteint or s in coin:
                continue
            tr = [s]
            while True:
                suite = [k for k in bord[tr[-1]] if len(tr) < 2 or k != tr[-2]]
                if suite[0] == s or suite[0] in tr:
                    break
                tr.append(suite[0])
            atteint |= set(tr)
            coin |= {tr[0], tr[len(tr) // 3], tr[2 * len(tr) // 3]}
    # coins de plus là où la corde s'écarte du bord
    r = math.sqrt(R2)
    for ch in list(chaines()):
        g = [k for k in au_bord[ch[len(ch) // 2]] if k >= 0]
        pli = float(np.linalg.norm(np.cross(K[g[0]], K[g[1]]))) if len(g) > 1 else 1.0
        pile = [(0, len(ch) - 1)]
        while pile:
            i, j = pile.pop()
            if j - i < 2:
                continue
            p0, p1 = P[ch[i]], P[ch[j]]
            q = P[ch[i + 1:j]] - p0
            u = p1 - p0
            lg = np.linalg.norm(u)
            h = np.linalg.norm(q - np.outer(np.clip(q @ u / max(lg * lg, 1e-12), 0, 1), u), axis=1)
            m = int(np.argmax(h))
            if h[m] * (0.45 + 0.55 * pli) > tol * max(lg, 0.45 * r) or (ch[i] == ch[j] and j - i > 2):
                coin.add(ch[i + 1 + m])
                pile += [(i, i + 1 + m), (i + 1 + m, j)]
    # chaque coin va à la rencontre de ses plans
    Q, places = P.copy(), set()

    def place():
        for i in coin - places:
            g = [k for k in au_bord[i] if k >= 0]
            H, w = np.eye(3) * 0.12, np.zeros(3)
            for k in g:
                H += plat * np.outer(K[k], K[k])
                w += plat * K[k] * (K[k] @ (M[k] - P[i]))
            d = np.linalg.solve(H, w)
            d *= min(1.0, 0.30 * r / max(np.linalg.norm(d), 1e-9))
            milieu = sym and abs(P[i][0]) < 2e-5
            if milieu:
                d[0] = 0.0
            Q[i] = P[i] + d
            if sym:
                Q[i][0] = 0.0 if milieu else max(Q[i][0], 4e-4)
        places.update(coin)
    # polygones
    contours = []
    for k in range(n):
        contours.append([])
    suiv = [dict() for _ in range(n)]
    for f, t in enumerate(F.tolist()):
        k = int(de[f])
        for x, y in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
            l = ar[(min(x, y), max(x, y))]
            if len(l) == 1 or any(de[o] != k for o in l):
                suiv[k].setdefault(x, []).append(y)
    for k in range(n):
        S = suiv[k]
        while S:
            tr = [min(S)]
            while True:
                x = tr[-1]
                y = S[x].pop()
                if not S[x]:
                    del S[x]
                if y == tr[0]:
                    break
                tr.append(y)
            contours[k].append(tr)
    interdits = set()
    for essai in range(14):                          # le jeu exige une surface stricte : chaque arête sert deux fois, pas quatre
        place()
        faces_, emploi = [], {}
        for k in range(n):
            boucles = [t for t in ([i for i in tr if i in coin] for tr in contours[k]) if len(t) >= 3]
            for t in _oreille(Q, boucles, K[k], interdits) if boucles else ():
                faces_.append((t, k))
                for x, y in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
                    e = (min(x, y), max(x, y))
                    emploi[e] = emploi.get(e, 0) + 1
        surface = lambda i: sym and abs(P[i][0]) < 2e-5
        trop = {e for e, q in emploi.items() if q > 2 or (q == 2 and surface(e[0]) and surface(e[1]))}
        if not trop:
            break
        neufs = set()
        for ch in chaines():
            e = (min(ch[0], ch[-1]), max(ch[0], ch[-1]))
            if e in trop and len(ch) > 2:
                neufs.add(ch[len(ch) // 2])
        if essai > 3 and not neufs:                   # polygone trop pauvre : on rend un point à ses bords
            bouts = {i for e in trop for i in e}
            neufs = {ch[len(ch) // 2] for ch in chaines() if len(ch) > 2 and (ch[0] in bouts or ch[-1] in bouts)}
        interdits |= trop
        coin |= neufs
    else:
        if graine < 900:                             # autre tirage : une pièce non stricte disparaîtrait à la soudure
            return taille(vol, demande, voxel, robe, zone, compact, nuance, tol, doux, graine + 300, mat, plat)
        print("[atelier] ATTENTION : %d arêtes servent plus de deux fois (taille)" % len(trop))
    g = Maille()
    g.champ, g.sym = champ, sym
    ids = {}

    def ident(i):
        if i not in ids:
            ids[i] = g.vert(tuple(np.round(Q[i], 5)), (1, 1, 1))
        return ids[i]
    couleurs = np.array([robe(Vector(p), Vector(q))[:3] for p, q in zip(C, N)], float)
    teinte = {}
    for k in range(n):
        m = de == k
        teinte[k] = tuple(float(min(1.0, x)) for x in (couleurs[m] * A[m][:, None]).sum(0) / A[m].sum() * (1 + nuance * rng.uniform(-1, 1)))
    for t, k in faces_:
        g.fc[len(g.f)] = teinte[k]
        g.face([ident(i) for i in t], mat)
    dem = {}
    for t, _ in g.f:
        for x, y in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
            dem[(x, y)] = dem.get((x, y), 0) + 1
    trous = [e for e, q in dem.items() if dem.get((e[1], e[0]), 0) != q and not (sym and abs(g.v[e[0]].x) < 2e-5 and abs(g.v[e[1]].x) < 2e-5)]
    if trous:
        print("[atelier] ATTENTION : %d arêtes ouvertes (taille)" % len(trous))
    return miroir(g)


def _affine(m, fn, fin):
    """Recoupe, sans les déformer, les facettes que la limite traverse, jusqu'à des arêtes de longueur `fin`."""
    for _ in range(5):
        coupees = {}
        for idx, _m in m.f:
            P = [m.v[i] for i in idx]
            ts = [P[a].lerp(P[b], t) for a, b in ((0, 1), (1, 2), (2, 0)) for t in (0.0, 0.25, 0.5, 0.75)] + [(P[0] + P[1] + P[2]) / 3]
            s = [fn(p) for p in ts]
            if min(s) * max(s) >= 0:
                continue
            for a, b in zip(idx, idx[1:] + idx[:1]):
                if (m.v[a] - m.v[b]).length > fin * 1.4:
                    coupees[(min(a, b), max(a, b))] = None
        if not coupees:
            return
        for a, b in coupees:
            coupees[(a, b)] = m.vert((m.v[a] + m.v[b]) / 2, m.c[a])
        out = []
        for (a, b, c), mat in m.f:
            x, y, z = (coupees.get((min(i, j), max(i, j))) for i, j in ((a, b), (b, c), (c, a)))
            n = sum(k is not None for k in (x, y, z))
            if n == 0:
                out.append(((a, b, c), mat))
            elif n == 3:
                out += [((a, x, z), mat), ((x, b, y), mat), ((z, y, c), mat), ((x, y, z), mat)]
            else:
                while x is None or (n == 2 and z is not None):     # ramène au cas : x coupée (et y si deux)
                    a, b, c, x, y, z = b, c, a, y, z, x
                if n == 1:
                    out += [((a, x, c), mat), ((x, b, c), mat)]
                else:
                    out += [((x, b, y), mat), ((a, x, y), mat), ((a, y, c), mat)]
        m.f = out


def coupe(m, fn, colle=0.22, fin=0.0):
    """Découpe les facettes le long de fn(p) = 0 : la limite entre deux couleurs devient une arête nette.

    fn reçoit un Vector (côté x >= 0 si le volume est symétrique). colle : un sommet plus proche de la limite que
    cette part d'arête est ramené dessus, ce qui évite les éclats. fin : pour une petite tache ou une courbe serrée,
    longueur d'arête voulue le long de la limite (les facettes traversées sont recoupées à plat)."""
    if fin > 0:
        _affine(m, fn, fin)
    val = [fn(p) for p in m.v]
    vv = [Vector(p) for p in m.v]
    # sommets presque sur la limite : on les y amène
    for idx, _ in m.f:
        for a, b in zip(idx, idx[1:] + idx[:1]):
            if val[a] * val[b] < 0:
                t = val[a] / (val[a] - val[b])
                for i, j, s in ((a, b, t), (b, a, 1 - t)):
                    if s < colle and not (m.sym and abs(vv[i].x) < 2e-5 and abs(vv[j].x) > 2e-5):
                        vv[i] = vv[i].lerp(vv[j], s)
                        val[i] = 0.0
                        break
    out = Maille()
    out.champ, out.sym = m.champ, m.sym
    out.v, out.c = vv, list(m.c)
    cut = {}

    def au_milieu(a, b):
        e = (min(a, b), max(a, b))
        if e not in cut:
            t = val[a] / (val[a] - val[b])
            cut[e] = out.vert(vv[a].lerp(vv[b], t), m.c[a])
        return cut[e]
    for idx, mat in m.f:
        s = [0 if abs(val[i]) < 1e-9 else (1 if val[i] > 0 else -1) for i in idx]
        if not (1 in s and -1 in s):
            out.face(idx, mat)
            continue
        for sign in (1, -1):
            poly = []
            for k in range(3):
                a, b = idx[k], idx[(k + 1) % 3]
                if s[k] != -sign:
                    poly.append(a)
                if s[k] * s[(k + 1) % 3] < 0:
                    poly.append(au_milieu(a, b))
            for k in range(1, len(poly) - 1):
                out.face((poly[0], poly[k], poly[k + 1]), mat)
    return out


def coque(vol, fn, tris, voxel, haut, robe, tranche_, epais=0.012, nuance=0.10, doux=0.4, regul=0.15, graine=5, fin=0.045):
    """Grande plaque de cuir posée sur la chair (flanc gauche ; .both() pour l'autre) : elle recouvre la soudure des membres,
    ses bords sont francs et elle suit la peau d'un bloc (matière Poil). C'est le moyen d'avoir un surplomb : un relief
    taillé dans la « Robe » est lissé par le jeu près des jonctions.

    fn(p) > 0 : zone couverte (découpée net) ; tris : facettes si la plaque couvrait tout `vol` ; haut(p) : décollement en
    mètres ; robe(p, n) : couleur ; tranche_ : couleur du chant, sombre ; fin : finesse de la découpe."""
    m = coupe(facettes(vol, tris, voxel, doux=doux, regul=regul), fn, 0.30, fin)
    g, ids, bord = Geo(), {}, {}

    def som(i):
        if i not in ids:
            p = m.v[i]
            n = Vector(m.champ.grad(np.asarray(p, float)[None])[0])
            ids[i] = (g.vert(p + n * haut(p), (1, 1, 1)), g.vert(p - n * epais, (1, 1, 1)))
        return ids[i]

    def face(t, c):
        g.fc[len(g.f)] = [tuple(min(1.0, x) for x in c[:3]) + (0.5,)] * 3
        g.face(t, POIL)
    for (a, b, c), _ in m.f:
        ce = (m.v[a] + m.v[b] + m.v[c]) / 3
        if ce.x < 0 or fn(ce) <= 0:
            continue
        n = (m.v[b] - m.v[a]).cross(m.v[c] - m.v[a])
        if n.length < 1e-10:
            continue
        e = 1 + nuance * _alea(ce, graine)
        face(tuple(som(i)[0] for i in (a, b, c)), tuple(x * e for x in robe(ce, n.normalized())))
        for x, y in ((a, b), (b, c), (c, a)):
            if (y, x) in bord:
                del bord[(y, x)]
            else:
                bord[(x, y)] = None
    for x, y in bord:
        (a, a2), (b, b2) = som(x), som(y)
        ce = (m.v[x] + m.v[y]) / 2
        c = mix(robe(ce, Vector(m.champ.grad(np.asarray(ce, float)[None])[0])), tranche_, pas(0.004, 0.011, haut(ce)))   # invisible où la plaque affleure
        face((a, a2, b2), c); face((a, b2, b), c)
    return g


def miroir(m):
    """Complète la moitié x >= 0 par son reflet (les sommets du plan médian sont partagés)."""
    if not m.sym:
        return m
    out = Maille()
    out.champ = m.champ
    out.v, out.c, out.f = list(m.v), list(m.c), list(m.f)
    out.fc = dict(m.fc)
    twin = []
    for i, p in enumerate(m.v):
        twin.append(i if abs(p.x) < 2e-5 else out.vert((-p.x, p.y, p.z), m.c[i]))
    for k, (idx, mat) in enumerate(m.f):
        if k in m.fc:
            c = m.fc[k]
            out.fc[len(out.f)] = [c[0], c[2], c[1]] if isinstance(c, list) else c
        out.face((twin[idx[0]], twin[idx[2]], twin[idx[1]]), mat)
    return out


def _alea(p, graine):
    """Aléa déterministe attaché à un point, dans [-1, 1]."""
    q = np.sin(np.dot((round(p[0], 4), round(p[1], 4), round(p[2], 4)), (127.1, 311.7, 74.7)) * 43.0 + graine * 17.3) * 43758.5453
    return float((q - math.floor(q)) * 2 - 1)


def peindre(m, robe, nuance=0.07, graine=5):
    """Une couleur par facette : robe(centre, normale) -> couleur linéaire. nuance : écart d'une facette à l'autre."""
    for k, (idx, mat) in enumerate(m.f):
        a, b, c = (m.v[i] for i in idx)
        ce = (a + b + c) / 3
        n = (b - a).cross(c - a)
        n = n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))
        r = robe(ce, n)
        e = 1.0 + nuance * _alea(ce, graine)
        m.fc[k] = tuple(min(1.0, x * e) for x in r[:3])
    return m


def fini(vol, tris, voxel, robe, limites=(), **kw):
    """Raccourci : facettes + coupes + peinture + miroir. Une limite est une fonction, ou (fonction, colle, fin).

    etire=(1, 2, 1) : facettes deux fois plus courtes le long de y, donc dressées en travers du corps (flanc de reptile)."""
    nuance = kw.pop("nuance", 0.07)
    e = kw.pop("etire", None)
    if e:
        m = facettes(vol.etire(e), tris, voxel, **kw)
        m.v = [Vector((p.x / e[0], p.y / e[1], p.z / e[2])) for p in m.v]
        m.champ = vol
    else:
        m = facettes(vol, tris, voxel, **kw)
    for fn in limites:
        m = coupe(m, *fn) if isinstance(fn, tuple) else coupe(m, fn)
    return miroir(peindre(m, robe, nuance))


# ----------------------------------------------------------------------------- 3. mèches, plumes, écailles
class Pelage:
    """Règle de pousse d'une zone. Chaque champ est une valeur ou une fonction du point (Vector).

    ou      : p, n -> densité de présence 0..1 (0 = rien ne pousse)
    sens    : direction de pousse (projetée sur la peau)
    long, large : dimensions d'une mèche (m) ; leve : décollement de la pointe, en part de la longueur
    epais   : hauteur de l'arête centrale, en part de la largeur
    pas     : (le long, en travers) écart entre racines, en part de la longueur et de la largeur
    couleur : p -> couleur, ou p -> (racine, pointe)
    forme   : profil de largeur, voir FORMES
    droit   : lames tendues de la racine à la pointe, posée elle aussi près de la peau : étages nets, comme des
              tuiles (cou, poitrail, queue, crinière). Sinon la mèche épouse la peau (poil couché, écailles).
    deux_tons : écart de clarté entre les deux pans d'une mèche (0,2 et plus : grandes lames bien détachées)
    """

    def __init__(self, ou, sens, long, large, couleur, leve=0.10, epais=0.28, pas=(0.42, 0.75), forme="meche",
                 courbure=0.10, desordre=0.18, nuance=0.15, enfonce=0.010, colle=0.65, droit=False, deux_tons=0.11):
        self.__dict__.update({k: v for k, v in locals().items() if k != "self"})


# Profil : (position le long de la mèche, demi-largeur relative, relief de l'arête). La pointe s'ajoute au bout.
FORMES = {
    "meche": [(0.0, 0.62, 0.6), (0.36, 1.0, 1.0), (0.70, 0.66, 0.75)],       # poil : feuille pointue
    "lame": [(0.0, 0.50, 0.6), (0.52, 1.0, 1.0)],                            # large feuille : crinières, 10 triangles
    "meche_courte": [(0.0, 0.70, 0.6), (0.45, 1.0, 1.0)],                    # petite mèche, deux fois moins de triangles
    "lame": [(0.0, 0.16, 0.3), (0.30, 0.80, 1.0), (0.62, 1.0, 0.85)],         # racine effilée elle aussi : grandes lames d'une fraise
    "plume": [(0.0, 0.55, 0.5), (0.30, 1.0, 0.8), (0.78, 0.92, 0.6)],        # plume : bords parallèles, bout ogival
    "ecaille": [(0.0, 0.85, 0.5), (0.55, 1.0, 1.0)],                         # écaille : losange bombé
    "plaque": [(0.0, 0.75, 0.4), (0.30, 1.0, 0.7), (0.58, 1.05, 0.9), (0.80, 0.82, 0.9)],   # longue plaque de cuir qui épouse la peau
}


def meche(vol, racine, sens, L, W, leve=0.1, epais=0.28, forme="meche", courbure=0.0, enfonce=0.01, colle=0.65,
          c0=(1, 1, 1), c1=None, mat=POIL, n=None, droit=False, deux_tons=0.11):
    """Une mèche posée sur le volume : dessus à deux pans, dessous fermé, racine enfoncée dans la peau.

    colle : part de la longueur qui épouse la peau ; au-delà la pointe file tout droit et dépasse de la silhouette.
    droit : la mèche va tout droit de la racine à la pointe demandée, sans suivre la peau (touffes placées à la main).
    deux_tons : écart de clarté entre les deux pans du dessus, comme peint ; le dessous est toujours dans l'ombre."""
    prof = FORMES[forme]
    c1 = c0 if c1 is None else c1
    racine = np.asarray(racine, float)
    if n is None:
        n = vol.grad(racine[None])[0]
    d = _unit(np.asarray(sens, float) - (0 if droit else n * np.dot(sens, n)))
    if droit:
        n = _unit(n - d * np.dot(n, d))
    s0 = np.cross(d, n)
    ts = [p[0] for p in prof] + [1.0]
    pts, nor = [], []
    q, prev = racine.copy(), 0.0
    for t in ts:
        dt = t - prev
        q = q + d * L * dt + s0 * courbure * L * (t * t - prev * prev)
        if droit:
            nn = n
        elif t <= colle or t < 0.5:
            e = vol.d(q[None])[0]
            nn = vol.grad(q[None])[0]
            q = q - nn * np.clip(e, -0.3 * L, 0.3 * L)
            d = _unit(d - nn * np.dot(d, nn))
        else:
            nn = nor[-1]
        prev = t
        pts.append(q.copy())
        nor.append(nn)
    g = Geo()
    rows = []
    for i, (t, w, r) in enumerate(prof):
        ax = _unit(pts[i + 1] - pts[max(i - 1, 0)])
        nn = _unit(nor[i] - ax * np.dot(nor[i], ax))
        s = np.cross(ax, nn)
        c = pts[i] + nn * (-enfonce * (1 - t) ** 2 + leve * L * t ** 1.4)
        w *= W / 2
        rows.append([g.vert(p, c0) for p in (c + s * w - nn * w * 0.25, c + nn * epais * W * r, c - s * w - nn * w * 0.25)])
    tip = g.vert(pts[-1] + nor[-1] * leve * L, c1)

    ton = (1 + deux_tons, 1 - deux_tons, 0.55)

    def f(ids, k, pan=2):
        g.fc[len(g.f)] = [tuple(min(1.0, x * ton[pan]) for x in mix(c0, c1, a)) + (a,) for a in k]
        g.face(ids, mat)
    a, u = rows[0], ts[0]
    f((a[0], a[2], a[1]), (u, u, u))
    for i in range(len(rows) - 1):
        a, b, u, v = rows[i], rows[i + 1], ts[i], ts[i + 1]
        for j, k in ((0, 1), (1, 2), (2, 0)):
            f((a[j], a[k], b[k]), (u, u, v), j)
            f((a[j], b[k], b[j]), (u, v, v), j)
    a, u = rows[-1], ts[-2]
    for j, k in ((0, 1), (1, 2), (2, 0)):
        f((a[j], a[k], tip), (u, u, 1.0), j)
    return g


def semer(vol, regle, points, graine=1, cote=None):
    """Racines réparties sans rangées visibles : jamais deux mèches à moins d'un pas l'une de l'autre.

    points : nuage dense posé sur la peau (vol.nuage()). Renvoie [(p, n, sens, L, W)]."""
    rng = np.random.default_rng(graine)
    val = lambda f, p: f(p) if callable(f) else f
    P, N = points
    out, C, D, S = [], [], [], []
    for i in rng.permutation(len(P)):
        p, n = Vector(P[i]), Vector(N[i])
        dens = regle.ou(p, n)
        if dens <= 0 or rng.random() > dens:
            continue
        L, W = val(regle.long, p), val(regle.large, p)
        d = np.asarray(val(regle.sens, p), float)
        d = _unit(d - N[i] * np.dot(d, N[i]))
        s = np.cross(d, N[i])
        if C:
            q = P[i] - np.array(C)
            u, w = np.abs(q @ d) / (regle.pas[0] * L), np.abs(q @ s) / (regle.pas[1] * W)
            h = np.abs(q @ N[i]) / (0.5 * W)
            if np.any(u * u + w * w + h * h < 1.0):
                continue
        C.append(P[i])
        out.append((P[i], N[i], d, s, L, W))
    return out, rng


def _tendre(vol, p, n, d, L, leve, marge=0.004):
    """Racine et pointe d'une lame droite qui survole la peau : la pointe est posée sur la peau plus loin, puis levée."""
    q, h = p.copy(), d
    for _ in range(4):                                    # suit la courbure jusqu'au point que couvrira la pointe
        q = q + h * L / 4
        g = vol.grad(q[None])[0]
        q = q - g * vol.d(q[None])[0]
        h = _unit(h - g * np.dot(h, g))
    bout = q + vol.grad(q[None])[0] * leve * L
    for t in (0.3, 0.5, 0.7):                             # une peau bombée ne doit pas percer la lame
        m = p + (bout - p) * t
        creux = marge - vol.d(m[None])[0]
        if creux > 0:
            bout = bout + n * creux / t
    return bout


def meches(vol, regle, points, graine=1, sur=None):
    """Sème et pose les mèches d'une règle. Renvoie une Geo (matière Poil).

    sur : volume de l'animal assemblé (cou + tronc + crâne). Les racines enfouies sous une autre pièce sont remontées
    ou écartées, et les lames survolent la forme finale au lieu de celle de leur seule pièce."""
    g = Geo()
    racines, rng = semer(vol, regle, points, graine)
    val = lambda f, p: f(p) if callable(f) else f
    for p, n, d, s, L, W in racines:
        q = Vector(p)
        a = rng.normal(0, regle.desordre)
        d = d * math.cos(a) + s * math.sin(a)
        if sur is not None:
            e = sur.d(p[None])[0]
            if e < -0.035:
                continue
            n = sur.grad(p[None])[0]
            p = p - n * e
            d = _unit(d - n * np.dot(d, n))
        L *= 1 + rng.uniform(-0.22, 0.22)
        W *= 1 + rng.uniform(-0.15, 0.18)
        c = val(regle.couleur, q)
        c0, c1 = c if isinstance(c[0], tuple) else (mix((0, 0, 0), c, 0.52), c)
        e = 1 + rng.uniform(-regle.nuance, regle.nuance)
        c0, c1 = (tuple(min(1.0, x * e) for x in k) for k in (c0, c1))
        if regle.droit:
            bout = _tendre(sur or vol, p, n, d, L, val(regle.leve, q) * (1 + rng.uniform(-0.35, 0.30)))
            g.add(meche(vol, p, bout - p, float(np.linalg.norm(bout - p)), W, leve=0.0, epais=regle.epais, forme=regle.forme, droit=True,
                        courbure=rng.normal(0, regle.courbure), enfonce=regle.enfonce, deux_tons=regle.deux_tons, c0=c0, c1=c1, n=n))
            continue
        g.add(meche(vol, p, d, L, W, leve=val(regle.leve, q) * (1 + rng.uniform(-0.35, 0.30)), epais=regle.epais, forme=regle.forme,
                    courbure=rng.normal(0, regle.courbure), enfonce=regle.enfonce, colle=regle.colle, deux_tons=regle.deux_tons, c0=c0, c1=c1, n=n))
    return g


def touffe(vol, liste, graine=1, desordre=0.05, **kw):
    """Mèches placées à la main : [(racine, pointe, largeur, couleur)]. La racine est ramenée sur la peau.

    Pour ce qui fait le caractère d'une tête (favoris, barbe, sourcils) : le semis ne remplace pas l'œil."""
    rng = np.random.default_rng(graine)
    g = Geo()
    for a, b, W, c in liste:
        p, n = vol.poser(a)
        d = np.asarray(b, float) - p
        c0, c1 = c if isinstance(c[0], tuple) else (mix((0, 0, 0), c, 0.58), c)
        e = 1 + rng.uniform(-desordre, desordre)
        c0, c1 = (tuple(min(1.0, x * e) for x in k) for k in (c0, c1))
        g.add(meche(vol, p, d, float(np.linalg.norm(d)), W, n=n, c0=c0, c1=c1, droit=True, courbure=rng.normal(0, desordre), **kw))
    return g


def nuage(vol, voxel=0.008):
    """Points denses sur la peau et leurs normales, pour semer."""
    v, _, _ = vol._nets(voxel, 0)
    return v, vol.grad(v)


def nervures(m, largeur=0.0035, seuil=14.0, eclat=1.45, ou=None, mini=0.02, graine=3, vers=None, groupes=None):
    """Filets posés sur les arêtes d'une peau : le trait de pinceau des artworks sur le cuir et l'écaille.

    m : maille peinte (après `fini`). seuil : angle minimal entre deux facettes, arêtes saillantes seulement.
    eclat : clarté du filet par rapport aux facettes voisines (< 1 : joint sombre) ; vers : teinte vers laquelle il tire.
    ou : fonction du milieu de l'arête -> False pour s'abstenir (près d'une soudure, voir `loin`). groupes : "facettes"
    pour cerner chaque facette d'un filet d'épaisseur constante, ou : numéro d'écaille par
     facette (`mosaique`) ; seuls les bords d'écailles reçoivent un filet. Deux triangles par arête, en matière Poil."""
    bord = {}
    nor = []
    if groupes == "facettes":
        groupes = list(range(len(m.f)))
    for k, (idx, mat) in enumerate(m.f):
        a, b, c = (m.v[i] for i in idx)
        n = (b - a).cross(c - a)
        nor.append(n.normalized() if n.length > 1e-12 else None)
        if mat == ROBE and k < (len(groupes) if groupes else 1 << 30):
            for i, j in zip(idx, idx[1:] + idx[:1]):
                bord.setdefault((min(i, j), max(i, j)), []).append(k)
    g = Geo()
    cs = math.cos(math.radians(seuil))
    for (i, j), ks in bord.items():
        if len(ks) != 2 or nor[ks[0]] is None or nor[ks[1]] is None:
            continue
        n1, n2 = nor[ks[0]], nor[ks[1]]
        if groupes:
            if groupes[ks[0]] == groupes[ks[1]] or min(groupes[k] for k in ks) < 0:
                continue
        elif n1.dot(n2) > cs:
            continue
        p, q = m.v[i], m.v[j]
        e = q - p
        if e.length < mini:
            continue
        mid = (p + q) / 2
        autre = [sum((m.v[v] for v in m.f[k][0]), Vector()) / 3 for k in ks]
        creux = n1.dot(autre[1] - mid) > 0
        if creux and not groupes:                            # creux : pas de lumière
            continue
        if ou is not None and not ou(mid):
            continue
        e.normalize()
        nm = (n1 + n2).normalized()
        w = largeur * (1 + 0.35 * _alea(mid, graine))
        t = nm.cross(e)
        haut = w * math.sqrt(max(0.0, (1 - n1.dot(n2)) / 2)) * (0.5 if groupes else 1.0) + 0.0006
        c = [m.fc.get(k, (0.5, 0.5, 0.5)) for k in ks]
        c = [x[0] if isinstance(x, list) else x for x in c]
        c = tuple(min(1.0, (x + y) / 2 * eclat) for x, y in zip(c[0][:3], c[1][:3]))
        if vers is not None:
            c = mix(c, vers, 0.35)
        base = nm * haut
        if groupes:                                          # joint : bande d'épaisseur constante
            d = e * 0.0002
            pts = (p + d - t * w * 0.5, q - d - t * w * 0.5, q - d + t * w * 0.5, p + d + t * w * 0.5)
        else:                                                # arête : fuseau effilé, comme un coup de pinceau
            d = (q - p) * 0.03
            pts = (p + d, mid + t * w * 0.5, q - d, mid - t * w * 0.5)
        ids = [g.vert(x + base, c) for x in pts]
        for tri in ((0, 2, 1), (0, 3, 2)):
            a, b, d = (g.v[ids[x]] for x in tri)
            if (b - a).cross(d - a).dot(nm) < 0:
                tri = (tri[0], tri[2], tri[1])
            g.fc[len(g.f)] = [c + (0.0,)] * 3
            g.face(tuple(ids[x] for x in tri), POIL)
    return g


def loin(marge, *vols):
    """Condition pour `nervures` : le point est à plus de `marge` des pièces voisines, hors du congé que le jeu y remaille."""
    return lambda p: all(v.d(np.asarray(p, float)[None])[0] > marge for v in vols)


def mosaique(m, pas_, ou=None, graine=1, ecart=0.16, etire=(1, 1, 1)):
    """Écailles polygonales peintes dans la peau : les facettes voisines se groupent en cellules d'une seule couleur.

    m : maille peinte et complète, assez fine (4 à 6 facettes par écaille). pas_ : taille d'une écaille, nombre ou
    fonction du point. ou(p, n) : zone. Renvoie le numéro d'écaille de chaque facette (-1 hors zone), à donner à
    `nervures(m, ..., eclat=0.5, groupes=ids)` pour tracer les joints."""
    ce, nn = [], []
    for idx, _ in m.f:
        a, b, c = (m.v[i] for i in idx)
        ce.append((a + b + c) / 3)
        n = (b - a).cross(c - a)
        nn.append(n.normalized() if n.length > 1e-12 else Vector((0, 0, 1)))
    dedans = [k for k, (_, mat) in enumerate(m.f) if mat == ROBE and (ou is None or ou(ce[k], nn[k]))]
    ids = [-1] * len(m.f)
    if not dedans:
        return ids
    rng = np.random.default_rng(graine)
    P = np.array([tuple(p) for p in ce]) * np.asarray(etire, float)
    val = (lambda p: pas_(p)) if callable(pas_) else (lambda p: pas_)
    # germes tirés du côté gauche, reflétés à droite : une tête reste symétrique
    G = []
    for k in rng.permutation(dedans):
        if ce[k].x < -1e-6:
            continue
        d = val(ce[k])
        if all(np.linalg.norm(P[k] - q) > d for q in G):
            G.append(P[k])
    G = np.array(G if G else [P[dedans[0]]])
    for k in dedans:
        q = P[k].copy()
        cote = q[0] < 0
        q[0] = abs(q[0])
        i = int(np.argmin(np.linalg.norm(G - q, axis=1)))
        ids[k] = i * 2 + (1 if cote and G[i][0] > val(ce[k]) * 0.5 else 0)
    # bords d'écailles plus francs : une facette cernée par l'écaille voisine la rejoint
    voisin = {}
    for k in dedans:
        idx = m.f[k][0]
        for i, j in zip(idx, idx[1:] + idx[:1]):
            voisin.setdefault((min(i, j), max(i, j)), []).append(k)
    autour = {k: [] for k in dedans}
    for ks in voisin.values():
        if len(ks) == 2:
            autour[ks[0]].append(ks[1]); autour[ks[1]].append(ks[0])
    for _ in range(3):
        for k in dedans:
            v = [ids[q] for q in autour[k]]
            for i in set(v):
                if i != ids[k] and v.count(i) >= 2:
                    ids[k] = i
    somme = {}
    for k in dedans:
        c = m.fc[k]
        s_ = somme.setdefault(ids[k], [0.0, 0.0, 0.0, 0])
        for a in range(3):
            s_[a] += c[a]
        s_[3] += 1
    for k in dedans:
        s_ = somme[ids[k]]
        e = 1 + ecart * _alea(G[ids[k] // 2], graine)
        m.fc[k] = tuple(min(1.0, (0.25 * m.fc[k][a] + 0.75 * s_[a] / s_[3]) * e) for a in range(3))
    return ids


# ----------------------------------------------------------------------------- 4. sections libres, griffes
def cage(sections, mat=ROBE, ferme=True):
    """Volume modelé section par section : chaque section est une liste de points (même nombre partout),
    dans le même ordre. Les quads sont coupés selon la diagonale la plus courte. Renvoie une Maille fermée."""
    g = Maille()
    rows = [[g.vert(p, (1, 1, 1)) for p in s] for s in sections]
    n = len(rows[0])
    for a, b in zip(rows, rows[1:]):
        for k in range(n):
            k2 = (k + 1) % n
            if (g.v[a[k]] - g.v[b[k2]]).length <= (g.v[a[k2]] - g.v[b[k]]).length:
                g.face((a[k], a[k2], b[k2]), mat); g.face((a[k], b[k2], b[k]), mat)
            else:
                g.face((a[k], a[k2], b[k]), mat); g.face((a[k2], b[k2], b[k]), mat)
    if ferme:
        for r, inv in ((rows[0], True), (rows[-1], False)):
            c = g.vert(sum((g.v[i] for i in r), Vector()) / n, (1, 1, 1))
            for k in range(n):
                i, j = r[k], r[(k + 1) % n]
                g.face((j, i, c) if inv else (i, j, c), mat)
    # enroulement vers l'extérieur, quel que soit l'ordre des points
    if sum(g.v[a].dot(g.v[b].cross(g.v[c])) for (a, b, c), _ in g.f) < 0:
        g.f = [((a, c, b), m) for (a, b, c), m in g.f]
    return g


def pan(vol, plaques, epais=0.006, filet=0.003, eclat=1.6):
    """Pans de peau posés, dessinés point par point : jupe d'un cou de reptile, pli de cuir, plaque d'armure (matière Poil).

    plaques : [(contour, couleur)] ; contour : [(point, décollement en m), ...] dans l'ordre, ramené sur `vol`. Chaque plaque
    est bombée (facettes en éventail), épaisse, sombre dessous, et cernée d'un filet clair. Premier point : racine."""
    g = Geo()
    for contour, coul in plaques:
        haut, nor = [], []
        for q, h in contour:
            p, n = vol.poser(q)
            haut.append(np.asarray(p) + np.asarray(n) * h); nor.append(np.asarray(n))
        nm = _unit(sum(nor))
        c = sum(haut) / len(haut) + nm * epais * 0.9
        N = len(haut)
        h = [g.vert(p, coul) for p in haut]
        b = [g.vert(p - n * (epais + max(0.0, l) * 0.6), coul) for p, n, (_, l) in zip(haut, nor, contour)]
        m = g.vert(c, coul)
        gen = [g.vert(p + (c - p) * min(0.45, filet / max(1e-6, np.linalg.norm(c - p))) + nm * 0.0004, coul) for p in haut]
        sens = np.cross(haut[1] - haut[0], haut[2] - haut[0]).dot(nm) > 0

        def f(ids, col):
            g.fc[len(g.f)] = [tuple(min(1.0, x) for x in col) + (0.5,)] * 3
            g.face(ids if sens else (ids[0], ids[2], ids[1]), POIL)
        for i in range(N):
            j = (i + 1) % N
            e = 1 + 0.16 * _alea(Vector((haut[i] + haut[j]) / 2), 7)
            bord = tuple(x * eclat for x in coul) if contour[i][1] + contour[j][1] > 0.004 else tuple(x * 1.1 for x in coul)
            f((gen[i], gen[j], m), tuple(x * e for x in coul))
            f((h[i], h[j], gen[j]), bord); f((h[i], gen[j], gen[i]), bord)
            f((b[i], b[j], h[j]), tuple(x * 0.45 for x in coul)); f((b[i], h[j], h[i]), tuple(x * 0.45 for x in coul))
    return g


def cuirasse(vol, axe, anneaux, rangs, col, ref=(0, 0, 1), cotes=(1, -1), ou=None, joint=0.006, haut=0.005, leve=0.004, eclat=1.35, jupe=0.0, biseau=True, coins=None):
    """Plaques rangées en anneaux autour d'un axe, joints sombres entre elles : crocodile, tortue, tatou (matière Poil).

    axe : points 3D, de la tête vers la queue. anneaux : abscisses des joints en travers (m le long de l'axe). rangs :
    [(a0, a1, carène)], angles en degrés depuis `ref` ; carène : hauteur (m) de l'arête, ou fonction (point) -> hauteur,
    0 pour une plaque plate. cotes : (1, -1) des deux côtés, (1,) à gauche seulement (puis `.both()`). ou(p) : zone couverte,
    jugée au centre de la plaque ; coins(p) : la même chose, exigée des quatre coins (près d'un membre).
    col(p, n, i, j) : teinte de la plaque de l'anneau i, rang j ; la peau dessous, peinte sombre et un peu en retrait
    (`Volume.releve` négatif), fait le joint. jupe : profondeur des chants, pour un écu posé sur une autre échine.
    Triangles par plaque : 12 plate, 4 sans biseau, 8 carénée (14 avec jupe)."""
    P = [np.asarray(p, float) for p in lisse(axe, 6)]
    s = np.concatenate([[0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(P, P[1:])])])
    P = np.array(P)
    ref = np.asarray(ref, float)
    en = lambda u: np.array([np.interp(u, s, P[:, a]) for a in range(3)])

    def repere(u):
        T = _unit(en(min(u + 0.03, s[-1])) - en(max(u - 0.03, 0)))
        S = _unit(np.cross(ref, T))
        return en(u), S, np.cross(T, S)

    def sur(u, a):
        c, S, U = repere(u)
        d = U * math.cos(a) + S * math.sin(a)
        r = 0.0
        for _ in range(40):
            e = float(vol.d((c + d * r)[None])[0])
            r += -e
            if abs(e) < 0.0006:
                break
        return c + d * r, r
    g = Geo()
    for i, (u0, u1) in enumerate(zip(anneaux, anneaux[1:])):
        for j, (a0, a1, kar) in enumerate(rangs):
            for cote in cotes:
                m, r = sur((u0 + u1) / 2, cote * math.radians((a0 + a1) / 2))
                if r <= 0 or (ou is not None and not ou(Vector(m))):
                    continue
                da = min(0.35 * math.radians(a1 - a0), joint / 2 / max(r, 0.01))
                b0, b1 = math.radians(a0) + da, math.radians(a1) - da
                v0, v1 = u0 + joint / 2, u1 - joint / 2
                q = [sur(v, cote * b)[0] for v, b in ((v0, b0), (v0, b1), (v1, b1), (v1, b0))]        # avant-haut, avant-bas, arrière-bas, arrière-haut
                if coins is not None and not all(coins(Vector(p)) for p in q):
                    continue
                n = _unit(vol.grad(m[None])[0])
                k = kar(Vector(m)) if callable(kar) else kar
                c = col(Vector(m), Vector(n), i, j)
                pied = -(jupe or 0.003)
                bas = [g.vert(p + n * pied, c) for p in q]
                e = 1 + 0.10 * _alea(Vector(m), 3)
                ce = sum(q) / 4

                def f(ids, tons, vers):
                    va, vb, vc = (np.array(g.v[x]) for x in ids)
                    t = list(tons)
                    if np.cross(vb - va, vc - va).dot(vers) < 0:
                        ids, t = (ids[0], ids[2], ids[1]), [t[0], t[2], t[1]]
                    g.fc[len(g.f)] = [tuple(min(1.0, x) for x in y[:3]) + (0.95,) for y in t]          # 0,95 : chaque coin suit la peau (LivingSkin.Epouse)
                    g.face(ids, POIL)
                teinte = lambda x: tuple(y * x * e for y in c)
                if k > 0:                                    # écu caréné : arête qui monte vers l'arrière et déborde
                    cr = mix(tuple(min(1.0, x * 1.35) for x in c), (0.62, 0.50, 0.36), 0.35)
                    h = [g.vert(p + n * x, c) for p, x in zip(q, (haut,) * 4 if jupe else (pied, pied, haut, haut))]
                    F = g.vert((q[0] + q[1]) / 2 + n * (haut + 0.35 * k), c)
                    K = g.vert((q[2] + q[3]) / 2 + n * (haut + k) + (q[3] - q[0]) * 0.10, c)
                    f((h[0], F, K), (teinte(0.95), teinte(1.1), cr), n); f((h[0], K, h[3]), (teinte(0.95), cr, teinte(0.85)), n)
                    f((h[1], F, K), (teinte(0.76), teinte(0.95), cr), n); f((h[1], K, h[2]), (teinte(0.76), cr, teinte(0.62)), n)
                    f((h[3], K, h[2]), (teinte(0.42), teinte(0.85), teinte(0.42)), q[3] - q[0])
                    f((h[0], F, h[1]), (teinte(0.9),) * 3, q[0] - q[3])
                    top = h
                else:
                    z = (haut, haut * 0.8, haut + leve, haut + leve)
                    top = [g.vert(p + n * x, c) for p, x in zip(q, (pied, pied, haut + leve, haut + leve) if biseau else z)]
                    b = min(0.30, 0.0045 / max(1e-5, min(np.linalg.norm(q[1] - q[0]), np.linalg.norm(q[3] - q[0]))))
                    ded = [g.vert(p + (ce - p) * 2 * b + n * (x + 0.0012), c) for p, x in zip(q, z)] if biseau else top
                    d = 0.10 * _alea(Vector(m), 11)
                    if (i + j) % 2:
                        f((ded[0], ded[1], ded[2]), (teinte(1 + d),) * 3, n); f((ded[0], ded[2], ded[3]), (teinte(1 - d),) * 3, n)
                    else:
                        f((ded[0], ded[1], ded[3]), (teinte(1 + d),) * 3, n); f((ded[1], ded[2], ded[3]), (teinte(1 - d),) * 3, n)
                    for x, (y, w) in enumerate(((0, 1), (1, 2), (2, 3), (3, 0)) if biseau else ()):
                        t = teinte((1.12, 0.78, 0.80, eclat)[x])
                        f((top[y], top[w], ded[w]), (t,) * 3, n); f((top[y], ded[w], ded[y]), (t,) * 3, n)
                for y, w in ((1, 2), (2, 3), (3, 0)) if jupe else ((2, 3),):
                    t = teinte(0.40 if (y, w) == (2, 3) else 0.62)
                    vers = (q[y] + q[w]) / 2 - ce
                    f((bas[y], bas[w], top[w]), (t,) * 3, vers); f((bas[y], top[w], top[y]), (t,) * 3, vers)
    return g


def lisere(pts, r, col, mat=DUR, sx=1.0, n=5):
    """Cordon fin le long de points : ligne de lèvre, bord de paupière, moustache. r : rayon, ou un par point."""
    rs = r if isinstance(r, (list, tuple)) else [r] * len(pts)
    ps = [np.asarray(p, float) for p in pts]
    secs = []
    for i, (p, k) in enumerate(zip(ps, rs)):
        ax = _unit(ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)])
        s = _unit(np.cross(ax, (0, 0, 1)) if abs(ax[2]) < 0.9 else np.cross(ax, (1, 0, 0)))
        u = np.cross(s, ax)
        secs.append([p + s * k * sx * math.cos(2 * math.pi * j / n) + u * k * math.sin(2 * math.pi * j / n) for j in range(n)])
    return teinter(cage(secs, mat), col)


def griffe(base, bout, r, plat=0.62, col=None, pointe=None, courbe_=0.25, haut=(0, 0, 1)):
    """Griffe courbe à cinq pans (matière Dur) : base, bout, rayon à la base."""
    base, bout = np.asarray(base, float), np.asarray(bout, float)
    ax = bout - base
    L = np.linalg.norm(ax)
    ax = ax / L
    up = _unit(np.asarray(haut, float) - ax * np.dot(haut, ax))
    s = np.cross(ax, up)
    secs = []
    for t, k in ((0.0, 1.0), (0.35, 0.92), (0.72, 0.52)):
        c = base + ax * L * t + up * courbe_ * L * math.sin(math.pi * t) * 0.6
        secs.append([c + s * r * k * plat * math.cos(a) + up * r * k * math.sin(a) for a in [math.radians(x) for x in (90, 18, -54, -126, 162)]])
    g = Geo()
    col = col or srgb("#2b2623")
    pointe = pointe or mix(col, (1, 1, 1), 0.08)
    rows = [[g.vert(p, mix(col, pointe, i / 2)) for p in q] for i, q in enumerate(secs)]
    tip = g.vert(bout, pointe)
    c0 = g.vert(base - ax * r * 0.3, col)
    for a, b in zip(rows, rows[1:]):
        for k in range(5):
            k2 = (k + 1) % 5
            g.face((a[k], a[k2], b[k2]), DUR); g.face((a[k], b[k2], b[k]), DUR)
    for k in range(5):
        g.face((rows[-1][k], rows[-1][(k + 1) % 5], tip), DUR)
        g.face((rows[0][(k + 1) % 5], rows[0][k], c0), DUR)
    return g


def filets(m):
    """Demande au jeu de cerner cette peau comme sur les artworks : trait clair sur les arêtes, sombre dans les plis (alpha 0,6).

    Pour le cuir et l'écaille, pas pour le pelage. Tracé par peau.gdshader sur la peau déjà soudée (Filets.cs)."""
    for k, (_, mat) in enumerate(m.f):
        if mat == ROBE and k in m.fc and not isinstance(m.fc[k], list) and len(m.fc[k]) == 3:
            m.fc[k] = tuple(m.fc[k]) + (0.6,)
    return m


def oeil(R, dehors, dedans, iris, iris2, contour, prof=0.0052, pupille=11, cote=14):
    """Œil gauche modelé à l'origine, x sortant de la tête : globe au fond d'une amande sombre.

    dehors, dedans : dix points (avant, haut) du bord extérieur de la paupière puis de la fente, coin avant d'abord.
    prof : saillie du bord de la fente, qui met le globe dans l'ombre. pupille : demi-angle en degrés."""
    g = Geo()
    noir = srgb("#120f0e")
    cx = -0.85 * R

    def anneau(a, k, col):
        t = math.radians(a)
        x, q = cx + R * k * math.cos(t), R * k * math.sin(t)
        return [g.vert((x, q * math.cos(2 * math.pi * j / cote), q * math.sin(2 * math.pi * j / cote)), col) for j in range(cote)]

    def disque(rows, col, x):
        c = g.vert((x, 0, 0), col)
        for j in range(cote):
            g.face((c, rows[0][j], rows[0][(j + 1) % cote]), DUR)
        for a, b in zip(rows, rows[1:]):
            for j in range(cote):
                k = (j + 1) % cote
                g.face((a[j], b[j], b[k]), DUR)
                g.face((a[j], b[k], a[k]), DUR)
    disque([anneau(pupille + 2, 1.03, iris), anneau(26, 1.025, iris), anneau(38, 1.012, iris2), anneau(75, 1.0, noir)], iris, cx + R * 1.035)
    disque([anneau(pupille, 1.06, noir)], noir, cx + R * 1.075)
    d = Vector((0.86, 0.30, 0.42)).normalized()                       # reflet
    c = Vector((cx, 0, 0)) + d * R * 1.075
    e1 = d.cross(Vector((0, 0, 1))).normalized() * R * 0.12
    e2 = d.cross(e1).normalized() * R * 0.12
    g.face([g.vert(c + w, (0.80, 0.78, 0.70)) for w in (e1, e2, -e1, -e2)], DUR)
    X = lambda y, z, k: k + 0.0015 - (y * y + z * z) * 0.17 / R
    secs = [[(X(y, z, 0.0) - 0.6 * R, y * 0.9, z * 0.9) for y, z in dehors], [(X(y, z, 0.0010), y, z) for y, z in dehors],
            [(X(y, z, prof), y, z) for y, z in dedans], [(X(y, z, -0.004), y * 0.95, z * 0.95) for y, z in dedans]]
    g.add(teinter(cage(secs, DUR), contour))
    return g


def fentes(vol, lignes, r, col):
    """Traits sombres posés au fond des creux (entre les doigts, pli de peau) : lignes de points ramenés sur la peau."""
    g = Geo()
    for l in lignes:
        g.add(lisere([vol.poser(p)[0] for p in l], [r] * (len(l) - 1) + [r * 0.6], col, n=3))
    return g


def pose(g):
    """Marque une pièce de Robe rapportée (truffe, corne tendre) : le jeu la pose sur la chair sans la souder (alpha 0,1)."""
    for k in range(len(g.f)):
        c = g.fc[k]
        g.fc[k] = [tuple(q[:3]) + (0.1,) for q in c] if isinstance(c, list) else tuple(c[:3]) + (0.1,)
    return g


def teinter(g, col):
    """Couleur unie, ou col(p), sur les sommets d'une Geo sans couleur de facette (matière Dur)."""
    g.c = [tuple(col(p) if callable(col) else col) for p in g.v]
    return g


# ----------------------------------------------------------------------------- 5. assemblage de l'animal
class Animal:
    """Pièces d'un animal décrites dans un seul repère (sol à z = 0) ; chacune est exportée depuis son origine."""

    def __init__(self, nom):
        self.nom, self.pieces, self.origine, self.rotation = nom, [], {}, {}

    def piece(self, typ, origine, noeuds, ancres=()):
        """noeuds : [(nom, Geo, articulation, parent)] ; ancres : [(nom, position)]. Positions dans le repère commun.

        Pour un membre, l'origine est l'épaule ou la hanche gauche, et les articulations gardent le même x."""
        o = Vector(origine)
        p = Piece("%s_%s" % (self.nom, typ))
        for nom, geo, art, parent in noeuds:
            p.mesh(nom, geo.moved(-o), Vector(art) - o, parent=parent)
        for a in ancres:
            p.empty(a[0], Vector(a[1]) - o, parent=a[2] if len(a) > 2 else None, **(a[3] if len(a) > 3 else {}))
        self.pieces.append(p)
        self.origine.setdefault(typ, o)
        return p

    def cornes(self, typ, corne, tete, p, origine_tete):
        """Corne décrite sur l'animal, posée sur sa tête au point p. Affiche le « Siege » à recopier dans gen_fiches.py."""
        g, at = sur_siege(corne, tete, p)
        n = siege(tete, p)[1]
        self.piece(typ, (0, 0, 0), [("Corne", g, (0, 0, 0), None)])
        self.origine[typ], self.rotation[typ] = at, Vector((0, 0, 1)).rotation_difference(n).to_matrix()
        s = at - Vector(origine_tete)
        print("[cornes] %s_%s : siege=(%.4f, %.4f, %.4f)" % (self.nom, typ, s.x, s.z, s.y))

    def pose(self, typ, origine, pitch=0.0, roll=0.0, yaw=0.0):
        """Pièce modelée à l'origine (œil) : où et comment l'ancre la pose. Sert au rendu de contrôle et à l'ancre."""
        self.origine[typ] = Vector(origine)
        self.rotation[typ] = (Euler((math.radians(pitch), -math.radians(roll), math.radians(yaw)))).to_matrix()
        return dict(pitch=pitch, roll=roll, yaw=yaw)


# ----------------------------------------------------------------------------- 6. ongulés : cornes, sabots, oreilles, yeux
def lisse(pts, m=4):
    """Points passant par pts, m par intervalle (Catmull-Rom). Un point peut porter plus de trois valeurs (rayon...)."""
    P = [np.asarray(p, float) for p in pts]
    out = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        for j in range(m):
            t = j / m
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-1]]


def boudin(pts, couleur, n=6, plat=1.0, axe=(1, 0, 0), section=None, mat=DUR, nuance=0.10, tour=0.0, graine=3):
    """Corne, andouiller : section portée le long de pts = [(x, y, z, rayon)], pointe au dernier point.

    couleur(t, j, p) -> couleur d'une facette (t de 0 à 1, j = côté). axe : direction du premier point de la section.
    section : [(u, v)] à la place d'un polygone régulier. plat < 1 : écrasée dans l'autre sens."""
    P = [np.asarray(p, float) for p in pts]
    if section is None:
        section = [(math.cos(2 * math.pi * (j + tour) / n), plat * math.sin(2 * math.pi * (j + tour) / n)) for j in range(n)]
    n, m = len(section), len(P) - 1
    g = Maille()
    rows, prev = [], _unit(np.asarray(axe, float))
    for i, q in enumerate(P):
        ax = _unit(P[min(i + 1, m)][:3] - P[max(i - 1, 0)][:3])
        prev = _unit(prev - ax * np.dot(prev, ax))
        w = np.cross(ax, prev)
        rows.append([g.vert(q[:3], (1, 1, 1))] * n if i == m else [g.vert(q[:3] + (prev * u + w * v) * q[3], (1, 1, 1)) for u, v in section])

    def f(ids, i, j):
        if len(set(ids)) < 3:
            return
        ce = sum((g.v[k] for k in ids), Vector()) / 3
        g.fc[len(g.f)] = tuple(min(1.0, x * (1 + nuance * _alea(ce, graine))) for x in couleur((i + 0.5) / m, j, ce)[:3])
        g.face(ids, mat)
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        for j in range(n):
            k = (j + 1) % n
            f((a[j], a[k], b[k]), i, j)
            f((a[j], b[k], b[j]), i, j)
    for j in range(1, n - 1):
        f((rows[0][0], rows[0][j + 1], rows[0][j]), 0, 0)
    return g


def sabot(cx, cy, long, large, haut, col, pente=0.55, ecart=0.004, recul=0.42, ouvre=0.0):
    """Sabot fendu : deux onglons (matière Dur), pointe en avant, posés à z = 0. cy : milieu de la couronne.

    pente : avancée du bout en part de la hauteur ; ouvre : écartement des pointes ; recul : part de la longueur derrière cy."""
    g = Maille()
    for s in (1, -1):
        secs = []
        for z, k, fwd in ((0.0, 1.0, 1.0), (0.45 * haut, 0.97, 0.55), (haut, 0.84, 0.0)):
            y0, y1 = cy - recul * long * k + fwd * pente * haut * 0.35, cy + (1 - recul) * long * k + (fwd - 0.35) * pente * haut
            w, o = large / 2 * k, ouvre * fwd
            f = lambda t: y0 + (y1 - y0) * t
            secs.append([(cx + s * (x + o * tt), f(tt), z) for x, tt in ((ecart, 0.02), (w * 0.62, 0.0), (w, 0.26), (w * 0.94, 0.58), (w * 0.55, 0.93), (ecart + w * 0.16, 1.0), (ecart, 0.90))])
        m = cage(secs, DUR)
        for k in range(len(m.f)):
            ce = sum((m.v[i] for i in m.f[k][0]), Vector()) / 3
            m.fc[k] = tuple(min(1.0, x * (0.80 + 0.45 * pas(0.0, haut, ce.z)) * (1 + 0.12 * _alea(ce, 4))) for x in col[:3])
        g.add(m)
    return g


def feuille(base, bout, ouvre, profil, dos, dedans, bord, fond):
    """Oreille en feuille creuse. profil : [(t, largeur, creux, épaisseur du bord)] ; t < 0 : racine enfouie.

    ouvre : direction où regarde le pavillon. Couleurs : dos (ou f(t)), dedans, bord, fond du creux."""
    b, e, ouvre = (np.asarray(v, float) for v in (base, bout, ouvre))
    ax = _unit(e - b)
    ouvre = _unit(ouvre - ax * np.dot(ouvre, ax))
    cote = np.cross(ax, ouvre)
    secs = []
    for t, w, pr, ep in profil:
        c = b + (e - b) * t
        w = w / 2
        P = lambda u, d: tuple(c + cote * u * w + ouvre * d)
        r = min(0.45, ep / max(w, 1e-6) * 1.3)
        secs.append([P(1.0, 0.0), P(0.80, -pr * 0.62), P(0.30, -pr), P(-0.30, -pr), P(-0.80, -pr * 0.62), P(-1.0, 0.0),
                     P(-1.0 + r, ep * 0.4), P(-0.36, -pr + ep * 1.6), P(0.36, -pr + ep * 1.6), P(1.0 - r, ep * 0.4)])
    m = cage(secs)
    for k in range(len(m.f)):
        i = k // 20
        if k >= 20 * (len(secs) - 1):
            m.fc[k] = bord
            continue
        t, j = (profil[i][0] + profil[i + 1][0]) / 2, (k // 2) % 10
        c = (dos(t) if callable(dos) else dos) if j < 5 else bord if j in (5, 9) else fond if j == 7 else dedans
        if j in (6, 8):
            c = mix(c, fond, 0.25 * pas(0.45, 0.0, t))
        if j == 7:
            c = mix(fond, dedans, pas(0.35, 0.85, t))
        ce = sum((m.v[q] for q in m.f[k][0]), Vector()) / 3
        m.fc[k] = tuple(min(1.0, x * (1 + 0.07 * _alea(ce, 6))) for x in c[:3])
    return m


def oeil_amande(R, iris, iris2, dehors, dedans, bord, fente=False, reflet=0.14, pupille=0.55, galbe=10.0):
    """Œil gauche : globe au fond d'une amande. x sort de la tête, y vers le museau, z haut. Matière Dur.

    dehors, dedans : contours (y, z) de la paupière, même nombre de points. pupille : part de l'iris ; fente : pupille
    couchée de chèvre. galbe : courbure de la paupière autour du globe."""
    NOIR_ = srgb("#0e0b0a")
    g = Geo()
    cx, n = -0.85 * R, 14

    def anneau(a, k, col, ey=1.0, ez=1.0):
        t = math.radians(a)
        x, q = cx + R * k * math.cos(t), R * k * math.sin(t)
        return [g.vert((x, ey * q * math.cos(2 * math.pi * j / n), ez * q * math.sin(2 * math.pi * j / n)), col) for j in range(n)]

    def bande(rows):
        for a, b in zip(rows, rows[1:]):
            for j in range(n):
                k = (j + 1) % n
                g.face((a[j], a[k], b[k]), DUR)
                g.face((a[j], b[k], b[j]), DUR)

    def disque(ring, col, x):
        c = g.vert((x, 0, 0), col)
        for j in range(n):
            g.face((c, ring[j], ring[(j + 1) % n]), DUR)
    bande([anneau(100, 1.0, NOIR_), anneau(62, 1.0, NOIR_), anneau(48, 1.0, mix(iris2, NOIR_, 0.6)), anneau(40, 1.01, iris2), anneau(24, 1.02, iris), anneau(10, 1.03, iris)])
    disque(anneau(10, 1.03, iris), iris, cx + R * 1.035)
    ey, ez = (1.35, 0.42) if fente else (1.0, 1.0)
    disque(anneau(40 * pupille, 1.055, NOIR_, ey, ez), NOIR_, cx + R * 1.085)
    d = Vector((0.88, 0.25, 0.40)).normalized()
    c = Vector((cx, 0, 0)) + d * R * 1.09
    e1 = d.cross(Vector((0, 0, 1))).normalized() * R * reflet
    e2 = d.cross(e1).normalized() * R * reflet
    g.face([g.vert(c + w, (0.80, 0.78, 0.72)) for w in (e1, e2, -e1, -e2)], DUR)
    X = lambda y, z, k: k + 0.18 * R - galbe * (y * y + z * z)
    secs = [[(X(y, z, 0.0) - 0.7 * R, y * 0.9, z * 0.9) for y, z in dehors], [(X(y, z, 0.001), y, z) for y, z in dehors],
            [(X(y, z, 0.0045), y, z) for y, z in dedans], [(X(y, z, -0.006), y * 0.95, z * 0.95) for y, z in dedans]]
    g.add(teinter(cage(secs, DUR), bord))
    return g


def siege(peau, p, rayon=0.05):
    """Point et normale où le jeu posera un détail libre (Surface.Closest, SpineCurve.cs) sur une pièce de chair."""
    from mathutils.geometry import closest_point_on_tri
    p = Vector(p)
    tris = [[peau.v[i] for i in idx] for idx, m in peau.f if m != POIL]
    at = min((closest_point_on_tri(p, *t) for t in tris), key=lambda q: (q - p).length)
    n = Vector()
    for a, b, c in tris:
        d = (closest_point_on_tri(at, a, b, c) - at).length
        w = (b - a).cross(c - a)
        if d <= rayon and w.length > 1e-12:
            n += w.normalized() * (1 - d / rayon + 0.01)
    return at, n.normalized()


def sur_siege(corne, peau, p):
    """Corne décrite sur l'animal -> pièce libre qui pousse vers le haut depuis l'origine, et son point de pose.

    Le jeu la remet exactement en place sur cette tête ; ailleurs elle sort de la surface touchée, comme les autres cornes."""
    at, n = siege(peau, p)
    r = Vector((0, 0, 1)).rotation_difference(n).to_matrix().transposed()
    return corne.mapped(lambda q: r @ (q - at)), at


# ----------------------------------------------------------------------------- 7. crins et sabot plein (poney, dromadaire)
def crin(pts, W, couleur, vol=None, dehors=(0, 0, 1), epais=0.16, forme=((0.0, 0.45, 0.5), (0.30, 1.0, 1.0), (0.64, 0.82, 0.85)), deux_tons=0.13, mat=POIL):
    """Mèche épaisse portée par une courbe libre (crinière, toupet, queue) : là où `meche` ne sait que suivre la peau ou filer droit.

    pts : points de passage, racine d'abord ; W : plus grande largeur ; couleur : une couleur, ou (racine, pointe).
    Le dessus regarde vers le dehors de `vol`, ou vers `dehors` (vecteur, ou fonction du point)."""
    c0, c1 = couleur if isinstance(couleur[0], tuple) else (mix((0, 0, 0), couleur, 0.62), couleur)
    P = lisse(pts, 8)
    s = np.concatenate([[0.0], np.cumsum([np.linalg.norm(b - a) for a, b in zip(P, P[1:])])])
    s = s / s[-1]
    en = lambda t: np.array([np.interp(t, s, [q[k] for q in P]) for k in range(3)])
    g = Geo()
    rows = []
    for t, w, r in forme:
        q, ax = en(t), _unit(en(min(1.0, t + 0.06)) - en(max(0.0, t - 0.06)))
        n = vol.grad(q[None])[0] if vol is not None else np.asarray(dehors(q) if callable(dehors) else dehors, float)
        n = _unit(n - ax * np.dot(n, ax))
        c = np.cross(ax, n)
        w *= W / 2
        rows.append([g.vert(p, c0) for p in (q + c * w - n * w * 0.25, q + n * epais * W * r, q - c * w - n * w * 0.25)])
    tip = g.vert(P[-1], c1)
    ts = [f[0] for f in forme]
    ton = (1 + deux_tons, 1 - deux_tons, 0.5)

    def f(ids, k, pan):
        g.fc[len(g.f)] = [tuple(min(1.0, x * ton[pan]) for x in mix(c0, c1, a)) + (a,) for a in k]
        g.face(ids, mat)
    f((rows[0][0], rows[0][2], rows[0][1]), (ts[0],) * 3, 2)
    for a, b, u, v in zip(rows, rows[1:], ts, ts[1:]):
        for j, k in ((0, 1), (1, 2), (2, 0)):
            f((a[j], a[k], b[k]), (u, u, v), j)
            f((a[j], b[k], b[j]), (u, v, v), j)
    for j, k in ((0, 1), (1, 2), (2, 0)):
        f((rows[-1][j], rows[-1][k], tip), (ts[-1], ts[-1], 1.0), j)
    return g


def drape(vol, racine, pointe, leve=0.02, base=0.0, n=4):
    """Chemin d'une mèche qui tombe de `racine` à `pointe` par-dessus un volume : points à donner à `crin`.

    base, leve : hauteur au-dessus de la peau, à la racine et à la pointe (m)."""
    a, b = np.asarray(racine, float), np.asarray(pointe, float)
    out = []
    for i in range(n):
        t = i / (n - 1)
        q, m = vol.poser(a + (b - a) * t)
        out.append(q + m * (base + (leve - base) * t))
    return out


def sabot_plein(cx, cy, long, large, haut, talon, col, pente=0.60, n=10):
    """Sabot de cheval, d'une pièce (matière Dur), posé à z = 0. cy : milieu de la couronne ; haut, talon : hauteur devant et derrière.

    pente : avancée de la pince en part de la hauteur."""
    secs = []
    for t, k in ((0.0, 1.0), (0.5, 0.94), (1.0, 0.86)):
        s = []
        for j in range(n):
            a = 2 * math.pi * (j + 0.5) / n
            u, v = math.sin(a), math.cos(a)                       # u : côté, v : avant
            z = (haut + (talon - haut) * (0.5 - 0.5 * v)) * t
            s.append((cx + u * large / 2 * k, cy + v * long / 2 * k * (1.0 if v > 0 else 0.92) + (1 - t) * pente * haut * (0.6 + 0.4 * v), z))
        secs.append(s)
    m = cage(secs, DUR)
    for k in range(len(m.f)):
        ce = sum((m.v[i] for i in m.f[k][0]), Vector()) / 3
        m.fc[k] = tuple(min(1.0, x * (0.86 + 0.30 * pas(0.0, haut, ce.z)) * (1 + 0.13 * _alea((round(ce.x, 2), round(ce.y, 2), 0), 4))) for x in col[:3])
    return m


# ----------------------------------------------------------------------------- 8. marins : fuseau, nageoires, dents
def fuseau(haut, bas, large, milieu, y0, y1, ech=None, sym=True, k_bout=0.02, carre=2.0):
    """Corps profilé décrit par ses contours : haut(y), bas(y), demi-largeur large(y), hauteur du point le plus large milieu(y).

    Toutes les pièces d'un poisson se taillent dans les mêmes courbes, entre y0 et y1 : les raccords tombent juste.
    ech(y) : facteur d'échelle, à faire descendre vers 0,9 sur le bout caché dans la pièce voisine. carre > 2 : flancs pleins."""
    ys = np.linspace(y0 - 0.05, y1 + 0.05, 160)
    H, B, W, M = (np.array([float(f(y)) for y in ys]) for f in (haut, bas, large, milieu))
    E_ = np.array([float(ech(y)) if ech else 1.0 for y in ys])

    def fn(p):
        y = np.clip(p[..., 1], ys[0], ys[-1])
        h, b, w, m = (np.interp(y, ys, c) for c in (H, B, W, M))
        e = np.interp(y, ys, E_)
        dz = p[..., 2] - m
        rz = np.maximum(np.where(dz > 0, h - m, m - b) * e, 1e-3)
        rx = np.maximum(w * e, 1e-3)
        q = (np.abs(p[..., 0] / rx) ** carre + np.abs(dz / rz) ** carre) ** (1 / carre)
        return (q - 1) * np.minimum(rx, rz) * 0.9
    v = Volume(sym)
    v._push(fn, 0, False, (-W.max(), y0, B.min()), (W.max(), y1, H.max()))
    v.plane((0, y0, 0), (0, -1, 0), k=k_bout)
    v.plane((0, y1, 0), (0, 1, 0), k=k_bout)
    return v


def voile(sections, rangs, robe, epais=1.0, nuance=0.10, graine=3, desordre=0.10, n=3, mat=ROBE):
    """Nageoire, aileron, caudale : profil d'aile à facettes, bord d'attaque rond et bord de fuite mince.

    sections : [(bord d'attaque, bord de fuite, épaisseur)] de la racine à la pointe, resserrées en `rangs` rangées.
    robe(p, n, u, v) : u = place sur la corde (0 attaque, 1 fuite), v = place sur l'envergure. Surface fermée, soudable."""
    A, B = (np.array([s[i] for s in sections], float) for i in (0, 1))
    T = np.array([s[2] for s in sections], float) * epais
    s0 = np.r_[0, np.cumsum(np.linalg.norm(np.diff((A + B) / 2, axis=0), axis=1))]
    s0 /= s0[-1]
    vs = np.linspace(0, 1, rangs + 1)
    vs[1:-1] += desordre * 0.5 / rangs * np.array([_alea((v, 0.3, 0.7), graine) for v in vs[1:-1]])
    doux = lambda C: np.array([courbe_douce(s0, C[:, i], vs) for i in range(3)]).T
    a, b, t = doux(A), doux(B), np.interp(vs, s0, T)
    us = {2: (0.12, 0.45), 3: (0.07, 0.30, 0.64), 4: (0.05, 0.20, 0.46, 0.75)}[n]
    prof = {2: (0.75, 1.0), 3: (0.62, 1.0, 0.62), 4: (0.55, 0.95, 0.95, 0.5)}[n]
    secs, plan = [], []
    for i in range(rangs + 1):
        env = _unit((a + b)[min(i + 1, rangs)] - (a + b)[max(i - 1, 0)])
        c = b[i] - a[i]
        no = _unit(np.cross(c, env))
        ligne = [(a[i], 0.0)]
        for cote in (1, -1):
            pts = []
            for u, f in zip(us, prof):
                bouge = 0.0 if i in (0, rangs) else desordre * _alea((i * 0.37, u, cote * 0.2), graine)
                uu = min(0.92, max(0.03, u + bouge * (u > 0.1)))
                pts.append((a[i] + c * uu + no * cote * t[i] * f * 0.5, uu))
            ligne += pts if cote > 0 else [None] + pts[::-1]
        ligne = [(b[i], 1.0) if q is None else q for q in ligne]
        secs.append([q[0] for q in ligne])
        plan += [(q[1], vs[i]) for q in ligne]
    m = cage(secs, mat)
    plan += [(0.5, 0.0), (0.5, 1.0)]
    for k, (idx, _) in enumerate(m.f):
        p, q, r = (m.v[i] for i in idx)
        nn = (q - p).cross(r - p)
        nn = nn.normalized() if nn.length > 1e-12 else Vector((0, 0, 1))
        uv = [sum(plan[i][j] for i in idx) / 3 for j in (0, 1)]
        c = robe((p + q + r) / 3, nn, *uv)
        m.fc[k] = tuple(min(1.0, x * (1 + nuance * _alea((p + q + r) / 3, graine))) for x in c[:3])
    return m


def courbe_douce(x, y, q):
    """Interpolation cubique monotone (Fritsch-Carlson) : pas de rebond entre deux points relevés."""
    x, y, q = np.asarray(x, float), np.asarray(y, float), np.asarray(q, float)
    h, d = np.diff(x), np.diff(y) / np.maximum(np.diff(x), 1e-9)
    m = np.r_[d[0], [0 if a * b <= 0 else 2 * a * b / (a + b) for a, b in zip(d, d[1:])], d[-1]]
    i = np.clip(np.searchsorted(x, q) - 1, 0, len(h) - 1)
    t = np.clip((q - x[i]) / h[i], 0, 1)
    return (2 * t**3 - 3 * t**2 + 1) * y[i] + (t**3 - 2 * t**2 + t) * h[i] * m[i] + (3 * t**2 - 2 * t**3) * y[i + 1] + (t**3 - t**2) * h[i] * m[i + 1]


def dent(base, bout, large, sens, col, pointe, epais=0.5):
    """Dent de requin : lame triangulaire plate. sens : direction de la largeur (le long de la mâchoire)."""
    b, t = np.asarray(base, float), np.asarray(bout, float)
    s = _unit(np.asarray(sens, float))
    n = _unit(np.cross(t - b, s)) * large * epais * 0.5
    g = Geo()
    i = [g.vert(p, col) for p in (b + s * large / 2, b + n, b - s * large / 2, b - n)]
    h = g.vert(t, pointe)
    for k in range(4):
        g.face((i[k], i[(k + 1) % 4], h), DUR)
    return g


def arcade(vol, y1, z, dz, n, y0=0.652, xs1=0.26, nez=((0, 1), (0.10, 0.150), (0.045, 0.098), (0.012, 0.045), (0, 0.0))):
    """Points réguliers de la commissure au milieu, pris sur la peau de `vol` au bord de la lèvre : [(position, tangente)], tracé.

    z(y) : hauteur de la lèvre ; dz : où la peau est mesurée. nez : [(recul depuis la pointe y1, demi-largeur la plus grande)]."""
    ys = np.r_[np.linspace(y0, y1 - 0.08, 30), y1 - 0.08 + 0.08 * np.sin(np.linspace(0.06, math.pi / 2, 30))]
    P = []
    for y in ys:
        xs = np.linspace(0, xs1, 260)
        q = vol.d(np.stack([xs, np.full(260, y), np.full(260, z(y) + dz)], 1))
        P.append((float(xs[q < 0].max()) if (q < 0).any() else 0.0, y, z(y)))
    P = np.array(P)
    P[:, 0] = np.minimum(P[:, 0], np.interp(ys, [y0 - 0.05] + [y1 - q[0] for q in nez[1:]], [q[1] for q in nez]))
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    q = (np.arange(n) + 0.5) / n * s[-1]
    pts = np.array([np.interp(q, s, P[:, i]) for i in range(3)]).T
    return [(p, np.array([np.interp(x + 0.004, s, P[:, i]) - np.interp(x - 0.004, s, P[:, i]) for i in range(3)])) for p, x in zip(pts, q)], P


def masse(c, r, n=10):
    """Ellipsoïde simple, matière Dur : fond de gorge, langue."""
    secs = [[(c[0] + r[0] * math.cos(a) * math.cos(math.tau * j / n), c[1] + r[1] * math.cos(a) * math.sin(math.tau * j / n), c[2] + r[2] * math.sin(a)) for j in range(n)] for a in (-1.35, -0.8, 0.0, 0.8, 1.35)]
    return cage(secs, DUR)


def entre(sec, x0, x1):
    """Tronçon d'une nageoire entre deux places d'envergure (0 à 1)."""
    A_, B_, T = (np.array([s[i] for s in sec], float) for i in (0, 1, 2))
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff((A_ + B_) / 2, axis=0), axis=1))]
    s /= s[-1]
    q = sorted({x0, x1, *[float(x) for x in s if x0 < x < x1]})
    f = lambda C: np.array([courbe_douce(s, C[:, i], q) for i in range(3)]).T
    return [(tuple(a), tuple(b), t) for a, b, t in zip(f(A_), f(B_), np.interp(q, s, T))]


def rentre(sec, fin=False, k=0.035):
    """Rétrécit la première section (ou la dernière), pour que le bout du tronçon se cache dans l'autre."""
    if fin:
        return rentre(sec[::-1], False, k)[::-1]
    a, b, t = (np.array(x) if i < 2 else x for i, x in enumerate(sec[0]))
    return [(tuple(a + (b - a) * k), tuple(b + (a - b) * k), t * max(0.6, 1 - 4 * abs(k)))] + sec[1:]


def tache(vol, contour, col, haut=0.004, pas_=0.055, nuance=0.08, graine=2, cote=0.6):
    """Tache nette posée sur la peau (œil et flanc de l'orque) : plaque mince au contour dessiné de côté, en (y, z).

    Là où deux pièces se soudent, le jeu retaille les facettes et mange le bord des zones ; une plaque garde le sien."""
    C = [np.array(p, float) for p in contour]
    n = len(C)
    c = sum(C) / n
    kr = max(1, int(round(max(np.linalg.norm(p - c) for p in C) / pas_ / 1.6)))
    anneaux = [[c + (p - c) * (1 - i / (kr + 0.6)) for p in C] for i in range(kr + 1)]
    g = Geo()

    def point(q, h):
        p, no = vol.poser((cote, q[0], q[1]))
        for _ in range(4):                       # reste à la place voulue vu de côté
            p, no = vol.poser((p[0], q[0], q[1]))
        return tuple(np.array((p[0], q[0], q[1])) + np.asarray(no) * h)
    rangs = [[point(p, -haut * 1.5) for p in C]] + [[point(p, haut * (0.55 if i == 0 else 1.0)) for p in a] for i, a in enumerate(anneaux)]
    ids = [[g.vert(p, (1, 1, 1)) for p in r] for r in rangs]
    o = g.vert(point(c, haut), (1, 1, 1))
    for a, b in zip(ids, ids[1:]):
        for j in range(n):
            k = (j + 1) % n
            g.face((a[j], a[k], b[k]), ROBE)
            g.face((a[j], b[k], b[j]), ROBE)
    for j in range(n):
        g.face((ids[-1][j], ids[-1][(j + 1) % n], o), ROBE)
    for k, (t, m) in enumerate(g.f):
        p, q, r = (g.v[i] for i in t)
        if (q - p).cross(r - p).x < 0:
            g.f[k] = ((t[0], t[2], t[1]), m)
        ce = (p + q + r) / 3
        g.fc[k] = tuple(min(1.0, x * (1 + nuance * _alea(ce, graine))) for x in (col(ce) if callable(col) else col)[:3])
    return pose(g)


def col_de_nuque(f, *pts):
    """Prolonge vers l'arrière une courbe de fuseau : f devant le premier point, puis la courbe des points (y décroissant).

    La tête d'un marin est plus large que tout cou de terre : sa nuque et sa gorge doivent se resserrer derrière elle."""
    x, y = zip(*sorted(pts))
    y = y[:-1] + (float(f(x[-1])),)
    return lambda q: float(f(q)) if q >= x[-1] else float(courbe_douce(x, y, np.array([max(q, x[0])]))[0])
