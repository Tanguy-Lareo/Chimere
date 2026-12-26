"""Sculpture par champ de distance (SDF) : des masses (ellipsoïdes, capsules) fondues les unes
dans les autres, maillées puis remaillées (remesh.py) en facettes triangulaires régulières.

C'est ce qui donne le modelé des images 07/08 : des muscles lisibles sur UNE surface continue,
au lieu de prismes empilés. Repère d'auteur : x gauche, y avant, z haut.

    s = Sculpt(sym=True)              # sym : tout ce qui est décrit côté x > 0 est aussi à droite
    s.ell((0.1, 0, 0), (0.2, 0.3, 0.2), k=0.06)
    s.chain([((0, 0, 0), 0.1), ((0, 0.2, -0.3), 0.06)], k=0.05)
    s.cut_ell(...)                    # creux (orbite, naseau)
    geo = s.mesh(tris=500, voxel=0.012)

`k` est la largeur du fondu avec ce qui a déjà été posé : petit = pli marqué, grand = muscle fondu.
"""
import math
import os

for _k in ("OPENBLAS_NUM_THREADS", "OMP_NUM_THREADS", "MKL_NUM_THREADS"):
    os.environ.setdefault(_k, "1")     # calcul reproductible d'une exécution à l'autre

import bmesh
import bpy
import numpy as np
from mathutils import Vector

import remesh
from chimlib import CORNE, DUR, NUE, OEIL_NOIR, OEIL_SCLERE, PEAU, Geo, lum

DENSITE = 0.88   # triangles réels par triangle demandé : peu de facettes, grandes et franches (images 01, 05, 07)
LISSE = 2.0      # élargissement des fondus entre masses : silhouettes simples, muscles sans marche

DOUX = 1.6       # adoucissement des volumes, en voxels : efface creux et bosses plus petits que ça, garde les pointes

OEIL = 1.15      # yeux un peu plus présents que nature : le regard se lit de loin


def _smin(a, b, k):
    if k <= 1e-6:
        return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0.0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def _rot(pitch=0.0, roll=0.0, yaw=0.0):
    """pitch : nez (+y) vers le haut ; roll : +x se relève ; yaw : +x tourne vers +y (degrés)."""
    a, b, c = (math.radians(v) for v in (pitch, roll, yaw))
    rx = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]])
    ry = np.array([[math.cos(b), 0, -math.sin(b)], [0, 1, 0], [math.sin(b), 0, math.cos(b)]])
    rz = np.array([[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]])
    return rz @ ry @ rx


def _flou(a, sigma):
    """Flou gaussien séparable (sigma en cases)."""
    n = int(math.ceil(3 * sigma))
    w = np.exp(-0.5 * (np.arange(-n, n + 1) / sigma) ** 2)
    w /= w.sum()
    for ax in range(3):
        pad = [(0, 0)] * 3
        pad[ax] = (n, n)
        b = np.pad(a, pad, mode="edge")
        out = np.zeros_like(a)
        for i, k in enumerate(w):
            s = [slice(None)] * 3
            s[ax] = slice(i, i + a.shape[ax])
            out += k * b[tuple(s)]
        a = out
    return a


class Champ:
    """Champ de distance adouci, lu dans une grille : ce que le remaillage suit à la place du champ exact."""

    def __init__(self, val, org, vox, doux):
        self.org, self.vox, self.val = np.asarray(org, float), vox, val
        if doux <= 0:
            return
        lisse = _flou(val, doux)
        # Un flou seul maigrit les formes : on rend ce que perdrait un second flou (volume conservé).
        lisse = 2 * lisse - _flou(lisse, doux)
        # Pointes, oreilles, doigts, bords fins : là, le flou change beaucoup la forme, donc on garde l'original.
        e = np.clip((np.abs(lisse - val) / vox - 0.25) / 0.5, 0.0, 1.0)
        e = _flou(e * e * (3 - 2 * e), 1.0)
        self.val = lisse + (val - lisse) * e

    def d(self, p):
        q = (np.asarray(p, float) - self.org) / self.vox
        top = np.array(self.val.shape) - 1.0001
        q = np.clip(q, 0.0, top)
        i = q.astype(int)
        f = q - i
        out = 0.0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    w = (f[..., 0] if a else 1 - f[..., 0]) * (f[..., 1] if b else 1 - f[..., 1]) * (f[..., 2] if c else 1 - f[..., 2])
                    out = out + w * self.val[i[..., 0] + a, i[..., 1] + b, i[..., 2] + c]
        return out

    def grad(self, p):
        h = 0.75 * self.vox
        p = np.asarray(p, float)
        g = np.stack([self.d(p + np.eye(3)[i] * h) - self.d(p - np.eye(3)[i] * h) for i in range(3)], axis=-1)
        return g / np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-9)


class Sculpt:
    def __init__(self, sym=True):
        self.sym = sym
        self.ops = []          # (fonction distance, k, signe, bornes)

    # ---- primitives
    def _push(self, fn, k, cut, lo, hi):
        if not cut and k >= 0.02:
            k = k * LISSE
        self.ops.append((fn, k, cut, np.asarray(lo, float), np.asarray(hi, float)))
        return self

    def ell(self, c, r, k=0.05, pitch=0.0, roll=0.0, yaw=0.0, cut=False):
        c, r = np.asarray(c, float), np.asarray(r, float)
        m = _rot(pitch, roll, yaw)

        def fn(p):
            q = (p - c) @ m
            k0 = np.linalg.norm(q / r, axis=-1)
            k1 = np.linalg.norm(q / (r * r), axis=-1)
            return np.where(k1 > 1e-9, k0 * (k0 - 1.0) / np.maximum(k1, 1e-9), -r.min())
        e = r.max()
        return self._push(fn, k, cut, c - e, c + e)

    def cut_ell(self, c, r, k=0.02, **kw):
        return self.ell(c, r, k, cut=True, **kw)

    def chain(self, pts, k=0.05, sx=1.0, cut=False):
        """Suite de capsules effilées [(point, rayon)] ; sx : écrasement (<1) ou élargissement (>1) en x."""
        ps = [np.asarray(p, float) for p, _ in pts]
        rs = [float(r) for _, r in pts]
        w = np.array([1.0 / sx, 1.0, 1.0])
        safe = min(1.0, sx)

        def fn(p):
            out = None
            for a, b, ra, rb in zip(ps, ps[1:], rs, rs[1:]):
                ab = b - a
                t = np.clip(((p - a) @ ab) / max(ab @ ab, 1e-12), 0.0, 1.0)
                d = np.linalg.norm((p - a - t[..., None] * ab) * w, axis=-1) - (ra + (rb - ra) * t)
                out = d if out is None else np.minimum(out, d)
            return out * safe
        e = max(rs) * max(1.0, sx)
        return self._push(fn, k, cut, np.min(ps, axis=0) - e, np.max(ps, axis=0) + e)

    def cut_chain(self, pts, k=0.015, sx=1.0):
        return self.chain(pts, k, sx, cut=True)

    def box(self, c, h, rnd=0.01, k=0.02, pitch=0.0, roll=0.0, yaw=0.0, cut=False):
        c, h = np.asarray(c, float), np.asarray(h, float)
        m = _rot(pitch, roll, yaw)

        def fn(p):
            q = np.abs((p - c) @ m) - (h - rnd)
            return np.linalg.norm(np.maximum(q, 0.0), axis=-1) + np.minimum(q.max(axis=-1), 0.0) - rnd
        e = np.linalg.norm(h)
        return self._push(fn, k, cut, c - e, c + e)

    def plane(self, point, normal, k=0.01):
        """Coupe plate : supprime tout ce qui est du côté de `normal` (semelle, nuque)."""
        o, n = np.asarray(point, float), np.asarray(normal, float)
        n = n / np.linalg.norm(n)
        return self._push(lambda p: -((p - o) @ n), k, True, o, o)

    # ---- évaluation
    def d(self, p):
        p = np.asarray(p, float)
        if self.sym:
            p = p.copy()
            p[..., 0] = np.abs(p[..., 0])
        out = None
        for fn, k, cut, _, _ in self.ops:
            di = fn(p)
            if out is None:
                out = di
            elif cut:
                out = -_smin(-out, di, k)
            else:
                out = _smin(out, di, k)
        return out

    def grad(self, p, h=1e-3):
        g = np.stack([self.d(p + np.eye(3)[i] * h) - self.d(p - np.eye(3)[i] * h) for i in range(3)], axis=-1)
        return g / np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-9)

    def surface(self, p, direction, far=0.5):
        """Point de surface atteint depuis p (intérieur) en suivant direction : pour poser les ancres."""
        p, u = np.asarray(p, float), np.asarray(direction, float)
        u = u / np.linalg.norm(u)
        ts = np.linspace(0, far, 1000)
        ds = self.d(p + ts[:, None] * u)
        i = int(np.argmax(ds > 0))
        return Vector(p + ts[i] * u)

    # ---- maillage
    def _nets(self, vox, doux):
        adds = [o for o in self.ops if not o[2]]
        lo = np.min([o[3] for o in adds], axis=0) - 5 * vox
        hi = np.max([o[4] for o in adds], axis=0) + 5 * vox
        if self.sym:
            hi[0] = max(hi[0], -lo[0])
            nx = int(math.ceil(hi[0] / vox))
            xs = np.arange(-nx, nx + 1) * vox
            xs = xs + 0.0
        else:
            xs = np.arange(int(math.ceil((hi[0] - lo[0]) / vox)) + 1) * vox + lo[0]
        ys = np.arange(int(math.ceil((hi[1] - lo[1]) / vox)) + 1) * vox + lo[1]
        zs = np.arange(int(math.ceil((hi[2] - lo[2]) / vox)) + 1) * vox + lo[2]
        val = np.empty((len(xs), len(ys), len(zs)), float)
        yy, zz = np.meshgrid(ys, zs, indexing="ij")
        for i, x in enumerate(xs):
            if self.sym and x > 0:
                val[i] = val[len(xs) - 1 - i]
                continue
            val[i] = self.d(np.stack([np.full_like(yy, x), yy, zz], axis=-1))
        champ = Champ(val, (xs[0], ys[0], zs[0]), vox, doux)
        val = champ.val.copy()
        val[np.abs(val) < 1e-7] = 1e-7
        ins = val < 0
        c = np.zeros(tuple(s - 1 for s in val.shape), int)
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    c += ins[dx:val.shape[0] - 1 + dx, dy:val.shape[1] - 1 + dy, dz:val.shape[2] - 1 + dz]
        act = (c > 0) & (c < 8)
        ids = np.full(act.shape, -1, int)
        ids[act] = np.arange(act.sum())
        ii = np.argwhere(act)
        acc = np.zeros((len(ii), 3))
        cnt = np.zeros(len(ii))
        corners = [np.array([a, b, d]) for a in (0, 1) for b in (0, 1) for d in (0, 1)]
        for a in corners:
            for ax in range(3):
                if a[ax]:
                    continue
                b = a.copy()
                b[ax] = 1
                va = val[tuple((ii + a).T)]
                vb = val[tuple((ii + b).T)]
                m = (va < 0) != (vb < 0)
                t = np.where(m, va / np.where(m, va - vb, 1.0), 0.0)
                pt = a + t[:, None] * (b - a)
                acc[m] += pt[m]
                cnt[m] += 1
        org = np.array([xs[0], ys[0], zs[0]])
        v = org + (ii + acc / cnt[:, None]) * vox
        quads = []
        for ax in range(3):
            u, w = [(1, 2), (2, 0), (0, 1)][ax]
            s0 = [slice(None)] * 3
            s1 = [slice(None)] * 3
            s0[ax] = slice(0, -1)
            s1[ax] = slice(1, None)
            cr = ins[tuple(s0)] != ins[tuple(s1)]
            for e in np.argwhere(cr):
                if e[u] == 0 or e[w] == 0 or e[u] >= act.shape[u] or e[w] >= act.shape[w]:
                    continue
                q = []
                for du, dw in ((-1, -1), (0, -1), (0, 0), (-1, 0)):
                    n = e.copy()
                    n[u] += du
                    n[w] += dw
                    q.append(ids[tuple(n)])
                if not ins[tuple(e)]:
                    q.reverse()
                quads.append(q)
        for _ in range(2):         # recale les sommets sur la surface exacte
            v = v - champ.d(v)[:, None] * champ.grad(v) * 0.8
        return np.round(v, 5), quads, champ

    def _start(self, v, quads, tris):
        """Maillage de départ du remaillage : la moitié x >= 0 (si symétrie), décimée grossièrement."""
        bm = bmesh.new()
        vs = [bm.verts.new(p) for p in v]
        for q in quads:
            if len(set(q)) == 4:
                try:
                    bm.faces.new([vs[i] for i in q])
                except ValueError:
                    pass
        if self.sym:
            geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
            bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-5, plane_co=(0, 0, 0), plane_no=(1, 0, 0), clear_inner=True)
        bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='SHORT_EDGE')
        if not self.sym:
            bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if len(e.link_faces) == 1], sides=12)
            bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='SHORT_EDGE')
        n = len(bm.faces)
        me = bpy.data.meshes.new("sdf")
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new("sdf", me)
        bpy.context.scene.collection.objects.link(ob)
        mod = ob.modifiers.new("dec", 'DECIMATE')
        mod.decimate_type = 'COLLAPSE'
        mod.ratio = min(1.0, tris / max(n, 1))
        mod.use_collapse_triangulate = True
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        out = ev.to_mesh()
        vv = np.array([tuple(p.co) for p in out.vertices], float).reshape(-1, 3)
        ff = [tuple(p.vertices) for p in out.polygons]
        ev.to_mesh_clear()
        bpy.data.objects.remove(ob)
        bpy.data.meshes.remove(me)
        return vv, ff

    def mesh(self, tris=400, voxel=0.012, l=0.9, col=None, ao=0.06, mat=PEAU, adapt=1.0, zone=None, doux=1.0):
        """Maille à ~tris × DENSITE triangles réguliers. col(p) -> luminosité (sinon l) ; ao : distance
        d'occlusion ; adapt : 0 = facettes toutes égales, 1 = plus fines là où la forme est serrée ;
        zone(p) -> PEAU ou NUE ; doux : part de DOUX, 0 pour les pièces fines et creuses (oreilles)."""
        # les petites pièces perdent proportionnellement moins de facettes : sinon la forme disparaît
        goal = tris * DENSITE * min(1.9, max(1.0, (250.0 / tris) ** 0.4)) / (2 if self.sym else 1)
        v, quads, champ = self._nets(voxel, DOUX * doux)
        for essai in range(4):
            vv, ff = self._start(v, quads, goal * 3)
            vv, ff = remesh.run(vv, ff, champ, goal, half=self.sym, adapt=adapt)
            if self.sym:
                n = len(vv)
                mid = np.abs(vv[:, 0]) < 1e-6
                twin = np.where(mid, np.arange(n), -1)
                twin[~mid] = n + np.arange((~mid).sum())
                vv = np.concatenate([vv, vv[~mid] * np.array([-1.0, 1.0, 1.0])])
                ff = ff + [(int(twin[a]), int(twin[c]), int(twin[b])) for a, b, c in ff]
            mal = remesh.defauts(vv, ff, v)
            if not mal:
                break
            print("[maille] %d triangles demandés, essai %d : %s" % (tris, essai + 1, ", ".join(mal)))
            goal *= 1.3                # trop grossier pour cette forme : un peu plus de facettes
        nor = champ.grad(vv)
        occ = np.clip(self.d(vv + nor * ao) / ao, 0.0, 1.0)
        g = Geo()
        nue = None
        if zone is not None:
            # Part de peau nue autour de chaque sommet : la limite entre deux teintes passe au bon endroit
            # à l'intérieur des facettes au lieu de suivre leurs bords.
            e = np.array([np.linalg.norm(vv[a] - vv[b]) for a, b, _ in ff]).mean() * 0.8
            gr = np.linspace(-1, 1, 7)
            boule = np.array([(x, y, z) for x in gr for y in gr for z in gr if x * x + y * y + z * z <= 1.0]) * e
            nue = [sum(zone(Vector(p + b)) == NUE for b in boule) / len(boule) for p in vv]
        for i, (p, o) in enumerate(zip(vv, occ)):
            base = l if col is None else col(Vector(p))
            if isinstance(base, (int, float)):
                c = lum(base * (0.45 + 0.55 * o))
            else:
                c = base
            g.vert(p, c if nue is None else tuple(c[:3]) + (0.5 + 0.5 * nue[i],))
        for f in ff:
            g.face(f, mat)
        return g


def oeil(r, iris, fente=1.0, lid_l=0.62, out=0.30, colere=16.0, hood=1.0, mat=PEAU):
    """Œil gauche complet : globe lisse (blanc sombre, iris, pupille, éclat) dans des paupières en amande.

    out : part du rayon dont le globe dépasse du point de fixation ; fente : largeur de la pupille
    (1 = ronde, 0.3 = fente verticale) ; colere : inclinaison de l'amande, coin avant vers le bas ;
    hood : poids de la paupière du haut.
    """
    r *= OEIL
    cx = r * out
    n = 14
    g = Geo()

    def bande(a0, a1, col, e=1.0, k=1.0):
        """Calotte ou bande de sphère entre deux angles comptés depuis le regard (+x)."""
        rows = []
        for a in (a0, a1):
            t = math.radians(a)
            x, q = cx + r * k * math.cos(t), r * k * math.sin(t)
            rows.append([g.vert((x, q * e * math.cos(2 * math.pi * j / n), q * math.sin(2 * math.pi * j / n)), col)
                         for j in range(n if q > 1e-6 else 1)])
        lo, hi = rows
        for j in range(n):
            j2 = (j + 1) % n
            if len(lo) == 1:
                g.face((lo[0], hi[j], hi[j2]), DUR)
            else:
                g.face((lo[j], hi[j], hi[j2]), DUR)
                g.face((lo[j], hi[j2], lo[j2]), DUR)
    clair = tuple(min(1.0, c * 1.25) for c in iris)
    bande(0, 24, OEIL_NOIR, e=fente, k=1.035)
    bande(0, 40, clair, k=1.018)
    bande(38, 50, tuple(c * 0.55 for c in iris), k=1.006)
    bande(48, 75, OEIL_SCLERE)
    bande(75, 105, OEIL_SCLERE)
    # éclat : petite facette claire, en haut à l'avant de la pupille
    d = Vector((0.90, 0.20, 0.30)).normalized()
    c = Vector((cx, 0, 0)) + d * r * 1.05
    e1 = Vector((0, 1, 0)) * r * 0.10
    e2 = d.cross(e1).normalized() * r * 0.10
    ids = [g.vert(c + v, (0.75, 0.75, 0.70)) for v in (e1, e2, -e1, -e2)]
    g.face(ids, DUR)

    s = Sculpt(sym=False)
    s.ell((cx - r * 0.25, 0, 0), (r * 1.22, r * 1.62, r * 1.22), k=0, pitch=-colere)
    t = math.radians(-colere)

    def rot(x, y, z):
        return (x, y * math.cos(t) - z * math.sin(t), y * math.sin(t) + z * math.cos(t))
    if hood > 0:                                                       # paupière du haut, lourde
        q = 0.27 * hood
        s.chain([(rot(cx + r * 0.10, -r * 1.25, r * 0.30), r * 0.20), (rot(cx + r * 0.70, -r * 0.35, r * 0.66), r * q),
                 (rot(cx + r * 0.70, r * 0.45, r * 0.60), r * q), (rot(cx + r * 0.10, r * 1.30, r * 0.18), r * 0.18)], k=r * 0.25)
    s.cut_ell(rot(cx + r * 1.25, 0, -r * 0.13), (r * 1.30, r * 1.40, r * 0.50), k=r * 0.10, pitch=-colere)
    g.add(s.mesh(110, r * 0.13, l=lid_l, ao=r * 0.6, mat=mat))
    return g
