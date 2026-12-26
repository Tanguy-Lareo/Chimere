"""Remaillage : des triangles presque équilatéraux posés sur la surface du champ de distance.

La décimation seule laisse des éclats longs et des arêtes en dents de scie. Ici on reprend le maillage
en boucle : couper les arêtes trop longues, réduire les trop courtes, retourner celles qui font des
triangles plats, étaler les sommets le long de la surface puis les y recoller. Le résultat se lit
comme les images 07/08 : de grandes facettes propres, plus fines là où la forme est serrée.

`half` : on ne traite que la moitié x >= 0 ; les sommets du plan médian y restent.
"""
import numpy as np


def _tangents(n):
    a = np.where(np.abs(n[:, :1]) < 0.8, np.array([[1.0, 0, 0]]), np.array([[0, 1.0, 0]]))
    t = np.cross(n, a)
    t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    return t, np.cross(n, t)


class _Mesh:
    def __init__(self, v, f, half):
        self.p = [np.array(x) for x in v]
        self.f = {}
        self.vf = [set() for _ in v]
        self.nf = 0
        for t in f:
            self.add(t)
        self.half = half
        # le plan médian se reconnaît à son bord ouvert, pas à la position : la décimation l'a décalé
        n = {}
        for i, j, k in self.f.values():
            for x, y in ((i, j), (j, k), (k, i)):
                n[(min(x, y), max(x, y))] = n.get((min(x, y), max(x, y)), 0) + 1
        bord = {i for e, c in n.items() if c == 1 for i in e} if half else set()
        self.mid = [i in bord for i in range(len(v))]
        for i in range(len(v)):
            if half:
                self.p[i][0] = 0.0 if self.mid[i] else max(self.p[i][0], 1e-4)

    def add(self, t):
        if len(set(t)) < 3:
            return
        self.f[self.nf] = tuple(t)
        for i in t:
            self.vf[i].add(self.nf)
        self.nf += 1

    def rem(self, i):
        for k in self.f.pop(i):
            self.vf[k].discard(i)

    def edges(self):
        out = set()
        for a, b, c in self.f.values():
            out.update((min(x, y), max(x, y)) for x, y in ((a, b), (b, c), (c, a)))
        return sorted(out)

    def around(self, a, b):
        return sorted(self.vf[a] & self.vf[b])

    def ring(self, a):
        r = set()
        for i in self.vf[a]:
            r.update(self.f[i])
        r.discard(a)
        return r

    def normal(self, t):
        a, b, c = (self.p[i] for i in t)
        return np.cross(b - a, c - a)

    def split(self, a, b):
        fs = self.around(a, b)
        m = len(self.p)
        self.p.append((self.p[a] + self.p[b]) / 2)
        self.vf.append(set())
        self.mid.append(self.mid[a] and self.mid[b] and len(fs) == 1)
        for i in fs:
            t = self.f[i]
            self.rem(i)
            self.add(tuple(m if k == a else k for k in t))
            self.add(tuple(m if k == b else k for k in t))

    def collapse(self, a, b, lmax, sharp):
        """Ramène b sur a (au milieu, ou sur le plan médian)."""
        fs = self.around(a, b)
        if self.mid[a] and self.mid[b] and len(fs) != 1:
            return False
        if not self.half and len(fs) != 2:
            return False
        if len(self.ring(a) & self.ring(b)) != len(fs):
            return False
        if self.mid[b] and not self.mid[a]:
            a, b = b, a
        if self.mid[a] and not self.mid[b]:
            # b rejoindrait le plan médian par une seconde arête : les deux moitiés se toucheraient dedans
            if any(self.mid[k] for k in self.ring(b) - self.ring(a) - {a}):
                return False
            pos = self.p[a]
        else:
            # le sommet posé sur une arête ou une pointe reste en place : la forme ne s'use pas
            w = np.clip(0.5 + 1.5 * (sharp[b] - sharp[a]), 0.0, 1.0)
            pos = self.p[a] * (1 - w) + self.p[b] * w
        sa = max(sharp[a], sharp[b])
        for k in (self.ring(a) | self.ring(b)) - {a, b}:
            if np.linalg.norm(self.p[k] - pos) > lmax[k]:
                return False
        olda, oldb = self.p[a], self.p[b]
        for i in (self.vf[a] | self.vf[b]) - set(fs):
            t = self.f[i]
            n0 = self.normal(t)
            q = [pos if k in (a, b) else self.p[k] for k in t]
            n1 = np.cross(q[1] - q[0], q[2] - q[0])
            if n0 @ n1 < 0.35 * np.linalg.norm(n0) * np.linalg.norm(n1) or n1 @ n1 < 1e-18:
                self.p[a], self.p[b] = olda, oldb
                return False
        self.p[a] = pos
        sharp[a] = sa
        for i in fs:
            self.rem(i)
        for i in list(self.vf[b]):
            t = self.f[i]
            self.rem(i)
            self.add(tuple(a if k == b else k for k in t))
        return True

    def arrays(self):
        used = sorted({i for t in self.f.values() for i in t})
        new = {o: n for n, o in enumerate(used)}
        return np.array([self.p[i] for i in used]), [tuple(new[i] for i in self.f[k]) for k in sorted(self.f)], used


def _angle(p, q, r):
    """Angle en q."""
    a, b = p - q, r - q
    return np.arccos(np.clip((a @ b) / max(np.linalg.norm(a) * np.linalg.norm(b), 1e-12), -1, 1))


def _flips(m, sdf):
    n = 0
    todo = []
    for a, b in m.edges():
        fs = m.around(a, b)
        if len(fs) != 2:
            continue
        c = next(k for k in m.f[fs[0]] if k not in (a, b))
        d = next(k for k in m.f[fs[1]] if k not in (a, b))
        if c == d or d in m.ring(c) or (m.mid[c] and m.mid[d]):
            continue
        todo.append((a, b, c, d))
    if not todo:
        return 0
    p = np.array(m.p)
    t = np.array(todo)
    old = np.abs(sdf.d((p[t[:, 0]] + p[t[:, 1]]) / 2))
    new = np.abs(sdf.d((p[t[:, 2]] + p[t[:, 3]]) / 2))
    for (a, b, c, d), eo, en in zip(todo, old, new):
        fs = m.around(a, b)
        if len(fs) != 2 or d in m.ring(c):
            continue
        if {k for i in fs for k in m.f[i]} != {a, b, c, d}:
            continue
        P = m.p
        gain = _angle(P[a], P[c], P[b]) + _angle(P[a], P[d], P[b]) - np.pi
        length = np.linalg.norm(P[a] - P[b])
        # la forme d'abord (l'arête suit mieux la surface), puis la régularité des triangles
        if gain * 0.10 + (eo - en) / length < 0.012:
            continue
        t0 = m.f[fs[0]]
        i = t0.index(a)
        if t0[(i + 1) % 3] != b:
            a, b = b, a
        # t0 = (a, b, c) ; l'autre = (b, a, d)
        c0 = next(k for k in t0 if k not in (a, b))
        d0 = d if c0 == c else c
        n0 = m.normal(t0) + m.normal(m.f[fs[1]])
        t1, t2 = (a, d0, c0), (d0, b, c0)
        n1, n2 = m.normal(t1), m.normal(t2)
        if n1 @ n0 < 0.3 * np.linalg.norm(n1) * np.linalg.norm(n0) or n2 @ n0 < 0.3 * np.linalg.norm(n2) * np.linalg.norm(n0):
            continue
        for i in fs:
            m.rem(i)
        m.add(t1)
        m.add(t2)
        n += 1
    return n


def _sizes(p, sdf, base, adapt):
    """Longueur d'arête voulue en chaque point : courte où la surface tourne vite."""
    n = sdf.grad(p)
    t, u = _tangents(n)
    h = base * 0.45
    k = np.zeros(len(p))
    for w in (t, u, (t + u) * 0.7071, (t - u) * 0.7071):
        k = np.maximum(k, np.linalg.norm(sdf.grad(p + w * h) - sdf.grad(p - w * h), axis=1) / 2)
    if adapt <= 0:
        return np.full(len(p), base), k
    # k ~ angle (rad) dont la normale tourne sur la moitié d'une arête
    return base * np.clip((0.42 / np.maximum(k, 0.05)) ** (0.6 * adapt), 0.50, 1.35), k


def _project(p, mid, sdf, steps=3):
    for _ in range(steps):
        step = -sdf.d(p)[:, None] * sdf.grad(p)
        p = p + np.clip(step, -0.02, 0.02)
        p[mid, 0] = 0.0
    return p


def run(v, f, sdf, goal, half, adapt=1.0, rounds=16):
    v = np.array(v, float)
    m = _Mesh(v, f, half)
    area = sum(np.linalg.norm(m.normal(t)) / 2 for t in m.f.values())
    base = np.sqrt(4 / np.sqrt(3) * area / max(goal, 1))
    for r in range(rounds):
        P = np.array(m.p)
        L, K = _sizes(P, sdf, base, adapt)
        L, K = list(L), list(K)
        if r < rounds - 3:
            for a, b in m.edges():
                if np.linalg.norm(m.p[a] - m.p[b]) > 1.36 * (L[a] + L[b]) / 2:
                    if m.around(a, b):
                        m.split(a, b)
                        L.append((L[a] + L[b]) / 2)
                        K.append(min(K[a], K[b]))
            lm = [1.5 * x for x in L]
            for a, b in m.edges():
                if m.vf[a] and m.vf[b] and m.around(a, b) and np.linalg.norm(m.p[a] - m.p[b]) < 0.74 * (L[a] + L[b]) / 2:
                    m.collapse(a, b, lm, K)
        _flips(m, sdf)
        _flips(m, sdf)
        # étalement tangentiel, pondéré pour respecter la taille voulue, puis recollage
        P = np.array(m.p)
        N = sdf.grad(P)
        _, K = _sizes(P, sdf, base, adapt)
        soft = np.clip(1.25 - 1.35 * K, 0.0, 1.0)     # 0 sur les pointes et les arêtes vives
        Q = P.copy()
        for i in range(len(P)):
            if not m.vf[i]:
                continue
            ring = [k for k in m.ring(i) if not m.mid[i] or m.mid[k]]
            if len(ring) < 2:
                continue
            w = np.array([1.0 / L[k] ** 2 for k in ring])
            g = (P[ring] * w[:, None]).sum(0) / w.sum()
            d = g - P[i]
            Q[i] = P[i] + 0.55 * soft[i] * (d - N[i] * (d @ N[i]))
        mid = np.array(m.mid, bool)
        if half:
            Q[~mid, 0] = np.maximum(Q[~mid, 0], 1e-4)
        Q = _project(Q, mid, sdf)
        m.p = [q for q in Q]
        if r < rounds - 4:
            base *= np.clip(np.sqrt(len(m.f) / goal), 0.85, 1.18)
    vv, ff, _ = m.arrays()
    return np.round(_gonfle(vv, ff, sdf, half, base), 5), ff


def _gonfle(v, f, sdf, half, base):
    """Compense la perte de volume des grandes facettes : leurs sommets sont sur la surface, donc leurs
    milieux sont dedans. On écarte chaque sommet jusqu'à ce que ses facettes soient en moyenne à fleur."""
    f = np.array(f)
    mid = np.abs(v[:, 0]) < 2e-5 if half else np.zeros(len(v), bool)
    _, k = _sizes(v, sdf, base, 0.0)
    doux = np.clip(1.3 - k, 0.15, 1.0)            # pointes et arêtes vives : déjà à leur place
    for _ in range(3):
        e = sdf.d(v[f].mean(axis=1))
        acc = np.zeros(len(v))
        cnt = np.zeros(len(v))
        for k in range(3):
            np.add.at(acc, f[:, k], e)
            np.add.at(cnt, f[:, k], 1)
        v = v - (doux * np.clip(0.7 * acc / np.maximum(cnt, 1), -0.12 * base, 0.05 * base))[:, None] * sdf.grad(v)
        v[mid, 0] = 0.0
        if half:
            v[~mid, 0] = np.maximum(v[~mid, 0], 1e-4)
    return v


def defauts(v, f, ref):
    """Ce qui cloche dans un maillage : bord ouvert, ou forme rognée par rapport à la surface fine `ref`."""
    n = {}
    for a, b, c in f:
        for x, y in ((a, b), (b, c), (c, a)):
            k = (min(x, y), max(x, y))
            n[k] = n.get(k, 0) + 1
    out = []
    ouvert = sum(1 for c in n.values() if c == 1)
    if ouvert:
        out.append("%d arêtes ouvertes" % ouvert)
    size = ref.max(0) - ref.min(0)
    rogne = np.maximum(np.abs(v.max(0) - ref.max(0)), np.abs(v.min(0) - ref.min(0))) / size.max()
    if rogne.max() > 0.085:
        out.append("rogné de %d %%" % round(100 * rogne.max()))
    return out
