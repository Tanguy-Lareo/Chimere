"""Sculpture par champ de distance (SDF) : des masses (ellipsoïdes, capsules) fondues les unes
dans les autres, maillées puis décimées en grandes facettes triangulaires irrégulières.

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

from chimlib import PEAU, Geo, lum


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


class Sculpt:
    def __init__(self, sym=True):
        self.sym = sym
        self.ops = []          # (fonction distance, k, signe, bornes)

    # ---- primitives
    def _push(self, fn, k, cut, lo, hi):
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
    def _nets(self, vox):
        adds = [o for o in self.ops if not o[2]]
        lo = np.min([o[3] for o in adds], axis=0) - 3 * vox
        hi = np.max([o[4] for o in adds], axis=0) + 3 * vox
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
            v = v - self.d(v)[:, None] * self.grad(v) * 0.8
        return np.round(v, 5), quads

    def mesh(self, tris=400, voxel=0.012, l=0.9, col=None, ao=0.06, mat=PEAU):
        """Maille, décime à ~tris triangles. col(p) -> luminosité (sinon l) ; ao : distance d'occlusion."""
        v, quads = self._nets(voxel)
        me = bpy.data.meshes.new("sdf")
        bm = bmesh.new()
        vs = [bm.verts.new(p) for p in v]
        for q in quads:
            if len(set(q)) == 4:
                try:
                    bm.faces.new([vs[i] for i in q])
                except ValueError:
                    pass
        bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='SHORT_EDGE')
        n = len(bm.faces)
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new("sdf", me)
        bpy.context.scene.collection.objects.link(ob)
        mod = ob.modifiers.new("dec", 'DECIMATE')
        mod.decimate_type = 'COLLAPSE'
        mod.ratio = min(1.0, tris / max(n, 1))
        mod.use_collapse_triangulate = True
        if self.sym:
            mod.use_symmetry = True
            mod.symmetry_axis = 'X'
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        out = ev.to_mesh()
        vv = np.array([tuple(p.co) for p in out.vertices], float).reshape(-1, 3)
        ff = [tuple(p.vertices) for p in out.polygons]
        ev.to_mesh_clear()
        bpy.data.objects.remove(ob)
        bpy.data.meshes.remove(me)
        nor = self.grad(vv)
        occ = np.clip(self.d(vv + nor * ao) / ao, 0.0, 1.0)
        g = Geo()
        for p, o in zip(vv, occ):
            base = l if col is None else col(Vector(p))
            if isinstance(base, (int, float)):
                c = lum(base * (0.45 + 0.55 * o))
            else:
                c = base
            g.vert(p, c)
        for f in ff:
            g.face(f, mat)
        return g
