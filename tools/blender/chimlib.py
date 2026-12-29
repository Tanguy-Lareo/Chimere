"""Utilitaires communs de génération des pièces de Chimère (Blender 4.0).

Repère d'AUTEUR utilisé partout dans les scripts d'animaux :
    x = gauche de la créature, y = AVANT, z = haut   (mètres)
La conversion vers Blender (créature face à -Y) est faite ici : (x, y, z) -> (x, -y, z).
L'export glTF (Y-up) donne ensuite dans Godot : face +Z, gauche +X, haut +Y.

Toute la géométrie est décrite en espace « pièce » ; chaque nœud reçoit une origine
et ses sommets sont exprimés relativement à elle : aucun objet n'a de rotation ni
d'échelle (seules les ancres, des Empty, peuvent en porter).
"""
import math
import os

import bpy
import bmesh
from mathutils import Vector

PEAU = "Peau"
DUR = "Dur"
ROBE = "Robe"     # chair aux couleurs d'origine de l'animal (artworks 09 à 11), soudée comme « Peau »
POIL = "Poil"     # mèches, écailles : jamais soudées ; alpha = 0 à la racine, 1 à la pointe
PLUME = "Plume"   # grandes plumes plates : comme « Poil », presque sans liseré de contre-jour
# Zones de la peau : même matériau « Peau », distinguées par l'alpha de COLOR_0 (lu par peau.gdshader).
NUE = "Nue"       # seconde teinte : peau nue, ventre, museau
CRINS = "Crins"   # crinière, toupet, bout de queue
# La peau est au milieu : entre deux zones voisines, la limite se trace en travers des facettes, sans dents de scie.
ZONES = {PEAU: 0.5, CRINS: 0.0, NUE: 1.0}
NUANCE = 0.06   # écart de luminosité maximal d'une facette de peau à l'autre


# --------------------------------------------------------------------------- couleurs
def srgb(hexstr):
    """Couleur « #rrggbb » (sRGB, ce qu'on voit) -> triplet linéaire (ce que stocke COLOR_0)."""
    hexstr = hexstr.lstrip("#")
    out = []
    for i in (0, 2, 4):
        c = int(hexstr[i:i + 2], 16) / 255.0
        out.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return tuple(out)


def lum(v):
    """Modulation de luminosité de la peau (valeur linéaire, 1 = neutre clair)."""
    v = max(0.0, min(1.0, v))
    return (v, v, v)


# Palette « Dur » : tons sombres désaturés.
CORNE = srgb("#1b1917")        # sabots, ongles
CORNE_CLAIRE = srgb("#3a342c")
GRIFFE = srgb("#2a2520")
GRIFFE_POINTE = srgb("#6e6552")
OS = srgb("#a39672")           # dents : os jauni sale
OS_SOMBRE = srgb("#6b5f45")
OEIL_NOIR = srgb("#0b0a09")
OEIL_SCLERE = srgb("#1d1915")


# --------------------------------------------------------------------------- géométrie
def _v(p):
    return Vector(p)


class Geo:
    """Accumulateur de triangles : sommets (position + couleur) et faces (indices + matériau)."""

    def __init__(self):
        self.v = []
        self.c = []
        self.f = []
        self.fc = {}      # facette -> couleur unie, ou liste de trois couleurs (prime sur celle des sommets)
        self.pli = {}     # sommet -> place aile repliée (arrière, haut, dehors, dehors sans les plumes), depuis l'épaule : voir oiseau.py

    def vert(self, p, col):
        self.v.append(Vector(p))
        self.c.append(tuple(col))
        return len(self.v) - 1

    def face(self, idx, mat):
        self.f.append((tuple(idx), mat))

    def add(self, *others):
        for o in others:
            if o is None:
                continue
            base = len(self.v)
            self.fc.update({k + len(self.f): c for k, c in o.fc.items()})
            self.pli.update({k + base: p for k, p in o.pli.items()})
            self.v.extend(Vector(p) for p in o.v)
            self.c.extend(o.c)
            self.f.extend((tuple(i + base for i in idx), m) for idx, m in o.f)
        return self

    def copy(self):
        return Geo().add(self)

    def moved(self, d):
        g = self.copy()
        d = Vector(d)
        g.v = [p + d for p in g.v]
        return g

    def mapped(self, fn):
        g = self.copy()
        g.v = [Vector(fn(p)) for p in g.v]
        return g

    def mirrored(self):
        """Copie miroir en x (les normales sont recalculées à la construction)."""
        return self.mapped(lambda p: (-p.x, p.y, p.z))

    def both(self):
        """La géométrie + son miroir (pour les détails pairs d'une pièce centrale)."""
        return self.copy().add(self.mirrored())

    def shaded(self, k):
        g = self.copy()
        g.c = [tuple(max(0.0, min(1.0, x * k)) for x in c[:3]) + tuple(c[3:]) for c in g.c]
        return g

    def tris(self):
        return sum(len(i) - 2 for i, _ in self.f)


def _hash(ix, iy, iz, seed):
    n = (ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791) ^ (seed * 2654435761)
    n &= 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    n ^= n >> 16
    return (n & 0xFFFF) / 65535.0 * 2.0 - 1.0


def jitter(geo, amp, seed=1, sym=True):
    """Bruit déterministe sur les sommets (symétrique en x si sym) pour casser la régularité."""
    if amp <= 0:
        return geo
    g = geo.copy()
    for i, p in enumerate(g.v):
        ax = abs(p.x) if sym else p.x
        k = (int(round(ax * 5000)), int(round(p.y * 5000)), int(round(p.z * 5000)))
        dx = _hash(k[0], k[1], k[2], seed) * amp
        dy = _hash(k[0], k[1], k[2], seed + 7) * amp
        dz = _hash(k[0], k[1], k[2], seed + 13) * amp
        if sym:
            if abs(p.x) < 1e-5:
                dx = 0.0
            elif p.x < 0:
                dx = -dx
        g.v[i] = Vector((p.x + dx, p.y + dy, p.z + dz))
    return g


def R(c, rx, rt, rb=None, l=0.9, sq=1.0, col=None):
    """Anneau d'un loft : centre, demi-largeur, rayon « dessus » (dorsal/avant), rayon « dessous »."""
    return dict(c=Vector(c), rx=rx, rt=rt, rb=rt if rb is None else rb, l=l, sq=sq, col=col)


def tube(rings, n=8, mat=PEAU, cap0=0.0, cap1=0.0, belly=0.08, phase=0.0, hint=None):
    """Loft de sections le long d'une courbe.

    Chaque anneau est perpendiculaire à la tangente ; l'axe « dessus » est transporté
    parallèlement le long de la courbe (dessus = +z pour un trajet horizontal, = avant
    pour un trajet qui descend). cap0/cap1 : avancée (m) du sommet de fermeture.
    belly : éclaircissement du dessous (peau). Les couleurs d'anneau `col` priment.
    """
    g = Geo()
    m = len(rings)
    cs = [r["c"] for r in rings]
    tans = []
    for i in range(m):
        a = cs[max(i - 1, 0)]
        b = cs[min(i + 1, m - 1)]
        t = (b - a)
        tans.append(t.normalized())
    if hint is None:
        hint = Vector((0, 1, 0)) if abs(tans[0].z) > 0.8 else Vector((0, 0, 1))
    else:
        hint = Vector(hint)
    nv = None
    idx = []
    for i, r in enumerate(rings):
        t = tans[i]
        src = hint if nv is None else nv
        nv = (src - t * src.dot(t))
        if nv.length < 1e-6:
            nv = Vector((0, 0, 1)) - t * t.z
        nv.normalize()
        s = t.cross(nv).normalized()
        e = 1.0 / r["sq"]
        row = []
        for k in range(n):
            a = 2 * math.pi * (k / n) + phase
            sx, cz = math.sin(a), math.cos(a)
            sx = math.copysign(abs(sx) ** e, sx)
            cz = math.copysign(abs(cz) ** e, cz)
            p = r["c"] + s * (r["rx"] * sx) + nv * ((r["rt"] if cz > 0 else r["rb"]) * cz)
            if r["col"] is not None:
                col = r["col"]
            else:
                col = lum(r["l"] * (1.0 + belly * max(0.0, -cz) - 0.5 * belly * max(0.0, cz)))
            row.append(g.vert(p, col))
        idx.append(row)
    for i in range(m - 1):
        a, b = idx[i], idx[i + 1]
        for k in range(n):
            k2 = (k + 1) % n
            if (i + k) % 2 == 0:
                g.face((a[k], a[k2], b[k2]), mat)
                g.face((a[k], b[k2], b[k]), mat)
            else:
                g.face((a[k], a[k2], b[k]), mat)
                g.face((a[k2], b[k2], b[k]), mat)
    for end, cap, sign in ((0, cap0, -1.0), (m - 1, cap1, 1.0)):
        r = rings[end]
        col = r["col"] if r["col"] is not None else lum(r["l"])
        c = g.vert(r["c"] + tans[end] * (cap * sign), col)
        row = idx[end]
        for k in range(n):
            g.face((row[k], row[(k + 1) % n], c), mat)
    return g


def hull(points, mat=PEAU, col=0.9):
    """Enveloppe convexe d'un nuage de points. col : luminosité, triplet, ou fonction(p)."""
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    lone = [v for v in bm.verts if not v.link_faces]
    if lone:
        bmesh.ops.delete(bm, geom=lone, context='VERTS')
    bmesh.ops.triangulate(bm, faces=bm.faces)
    g = Geo()
    ids = {}
    for v in bm.verts:
        if callable(col):
            c = col(v.co)
            c = lum(c) if isinstance(c, (int, float)) else c
        elif isinstance(col, (int, float)):
            c = lum(col)
        else:
            c = col
        ids[v.index] = g.vert(v.co.copy(), c)
    for f in bm.faces:
        g.face([ids[v.index] for v in f.verts], mat)
    bm.free()
    return g


def cone(base, tip, r, r2=None, n=4, mat=PEAU, col_base=0.9, col_tip=None, side=None):
    """Pointe (dent, griffe, écaille, mèche) : base polygonale fermée + sommet."""
    base, tip = Vector(base), Vector(tip)
    r2 = r if r2 is None else r2
    ax = (tip - base).normalized()
    s = Vector(side) if side is not None else Vector((1, 0, 0))
    s = s - ax * s.dot(ax)
    if s.length < 1e-4:
        s = Vector((0, 1, 0)) - ax * ax.y
    s.normalize()
    o = ax.cross(s)
    cb = lum(col_base) if isinstance(col_base, (int, float)) else col_base
    if col_tip is None:
        ct = cb
    else:
        ct = lum(col_tip) if isinstance(col_tip, (int, float)) else col_tip
    g = Geo()
    ring = [g.vert(base + s * (r * math.cos(2 * math.pi * k / n)) + o * (r2 * math.sin(2 * math.pi * k / n)), cb)
            for k in range(n)]
    t = g.vert(tip, ct)
    b = g.vert(base, cb)
    for k in range(n):
        k2 = (k + 1) % n
        g.face((ring[k], ring[k2], t), mat)
        g.face((ring[k2], ring[k], b), mat)
    return g


def ball(c, r, n=6, lat=2, mat=PEAU, l=0.9, col=None, belly=0.0):
    """Ellipsoïde low poly d'axe y. r = (rx, ry, rz)."""
    c = Vector(c)
    rings = []
    for j in range(1, lat + 1):
        phi = math.pi * j / (lat + 1)
        rings.append(R(c + Vector((0, -r[1] * math.cos(phi), 0)), r[0] * math.sin(phi), r[2] * math.sin(phi),
                       l=l, col=col))
    d = r[1] * (1 - math.cos(math.pi / (lat + 1)))
    return tube(rings, n=n, mat=mat, cap0=d, cap1=d, belly=belly)


def lerp(a, b, t):
    return a + (b - a) * t


def meche(pts, w, t, side, mat=None, l=0.9):
    """Mèche de poils : lame effilée à section en losange le long de pts (racine -> pointe).
    w : demi-largeur, t : épaisseur, side : axe de la largeur."""
    mat = CRINS if mat is None else mat
    ps = [Vector(p) for p in pts]
    side = Vector(side).normalized()
    g = Geo()
    m = len(ps) - 1
    prof = [0.72, 1.0, 0.80, 0.55, 0.3]
    rows = []
    for i in range(m):
        ax = (ps[i + 1] - ps[max(i - 1, 0)]).normalized()
        s = (side - ax * side.dot(ax)).normalized()
        o = ax.cross(s)
        k = prof[i] if m > 2 else (0.8, 1.0)[i]
        c = lum(l * (1.0 - 0.10 * i / m))
        rows.append([g.vert(ps[i] + d, c) for d in (s * w * k, o * t * k, -s * w * k, -o * t * k * 0.7)])
    tip = g.vert(ps[-1], lum(l * 0.85))
    g.face(rows[0][::-1], mat)
    for a, b in zip(rows, rows[1:]):
        for j in range(4):
            j2 = (j + 1) % 4
            g.face((a[j], a[j2], b[j2]), mat)
            g.face((a[j], b[j2], b[j]), mat)
    for j in range(4):
        g.face((rows[-1][j], rows[-1][(j + 1) % 4], tip), mat)
    return g


# --------------------------------------------------------------------------- pièces
class Piece:
    """Description d'une pièce : nœuds mesh (origine + géométrie) et Empty (ancres, FootTip)."""

    def __init__(self, pid):
        self.pid = pid
        self.nodes = []

    def mesh(self, name, geo, origin=(0, 0, 0), parent=None, noise=0.0, seed=1, sym=True):
        self.nodes.append(dict(kind="mesh", name=name, geo=jitter(geo, noise, seed, sym),
                               origin=Vector(origin), parent=parent))
        return name

    def empty(self, name, pos, parent=None, pitch=0.0, roll=0.0, yaw=0.0, scale=(1, 1, 1)):
        """Ancre. pitch : nez vers le haut ; roll : l'axe extérieur +x se relève ;
        yaw : l'axe extérieur +x tourne vers l'avant (degrés). scale : (latéral, avant-arrière, haut)."""
        self.nodes.append(dict(kind="empty", name=name, origin=Vector(pos), parent=parent,
                               rot=(pitch, roll, yaw), scale=tuple(scale)))
        return name

    def scaled(self, k):
        """Met toute la pièce à l'échelle k (géométrie, origines, ancres) : sert à grossir une tête."""
        for n in self.nodes:
            n["origin"] = n["origin"] * k
            if n["kind"] == "mesh":
                n["geo"] = n["geo"].mapped(lambda p: p * k)
                n["geo"].pli = {i: tuple(x * k for x in p) for i, p in n["geo"].pli.items()}
        return self

    def origin_of(self, name):
        for n in self.nodes:
            if n["name"] == name:
                return n["origin"]
        raise KeyError(name)


def _to_bl(p):
    return Vector((p[0], -p[1], p[2]))


def _material(name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    att = nt.nodes.new("ShaderNodeVertexColor")
    att.layer_name = "Col"
    nt.links.new(att.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.55 if name == DUR else 0.9
    return m


def _soft(v):
    """Modulation DOUCE de la peau : les luminosités d'auteur (0.3..1) sont ramenées dans 0.75..1."""
    return 0.75 + 0.25 * max(0.0, min(1.0, (v - 0.3) / 0.7))


def _dehors(bm):
    """Blender se trompe parfois de côté sur un volume mince et pointu (rostre) : tout îlot de volume négatif est retourné.

    À demander pièce par pièce (« geo.dehors = True »), pour ne rien changer aux animaux déjà exportés."""
    reste = set(bm.faces)
    while reste:
        ilot, pile = [], [reste.pop()]
        while pile:
            f = pile.pop()
            ilot.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g in reste:
                        reste.discard(g)
                        pile.append(g)
        c = ilot[0].verts[0].co.copy()
        if sum((l[0].vert.co - c).dot((l[1].vert.co - c).cross(l[2].vert.co - c)) for l in (f.loops for f in ilot)) < 0:
            bmesh.ops.reverse_faces(bm, faces=ilot)


def _make_mesh(name, geo, origin, mats):
    bm = bmesh.new()
    lay = bm.loops.layers.float_color.new("Col")
    # aile repliée : la seconde place de chaque sommet voyage dans deux jeux d'UV (le jeu ne s'en sert pas autrement)
    uv = [bm.loops.layers.uv.new("Pli%d" % k) for k in (0, 1)] if geo.pli else None
    used = []
    for _, m in geo.f:
        m = PEAU if m in ZONES else m
        if m not in used:
            used.append(m)
    used.sort(key=[PEAU, ROBE, DUR, POIL, PLUME].index)
    verts = [bm.verts.new(_to_bl(p - origin)) for p in geo.v]
    for fi, (idx, m) in enumerate(geo.f):
        if len(set(idx)) < 3:
            continue
        try:
            f = bm.faces.new([verts[i] for i in idx])
        except ValueError:
            continue
        alpha = ZONES.get(m, 1.0)
        m = PEAU if m in ZONES else m
        f.material_index = used.index(m)
        f.smooth = False
        for lp, i in zip(f.loops, idx):
            if uv:
                a, h, e, nu = geo.pli[i]
                lp[uv[0]].uv, lp[uv[1]].uv = (a, 1.0 - h), (e, 1.0 - nu)      # l'export retourne les V
            c = geo.c[i]
            if fi in geo.fc:
                c = geo.fc[fi]
                c = c[idx.index(i)] if isinstance(c, list) else c
                lp[lay] = (c[0], c[1], c[2], c[3] if len(c) > 3 else alpha)
                continue
            if m == PEAU:
                c = tuple(_soft(x) for x in c[:3])
            lp[lay] = (c[0], c[1], c[2], geo.c[i][3] if len(geo.c[i]) > 3 else alpha)
    lone = [v for v in bm.verts if not v.link_faces]
    if lone:
        bmesh.ops.delete(bm, geom=lone, context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if getattr(geo, "dehors", False):
        _dehors(bm)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    # nuance propre à chaque facette de peau (images 07/08) : très légère, déterministe
    for f in bm.faces:
        if used[f.material_index] != PEAU:
            continue
        ce = f.calc_center_median()
        k = 1.0 - NUANCE * (0.5 + 0.5 * _hash(int(round(abs(ce.x) * 2000)), int(round(ce.y * 2000)),
                                              int(round(ce.z * 2000)), 21))
        for lp in f.loops:
            c = lp[lay]
            lp[lay] = tuple(max(0.62, x * k) for x in c[:3]) + (c[3],)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in used:
        me.materials.append(mats[m])
    ca = me.color_attributes.get("Col")
    me.color_attributes.active_color = ca
    me.color_attributes.render_color_index = list(me.color_attributes).index(ca)
    return me


def build(piece):
    """Construit la pièce dans une scène vide. Renvoie {nom: objet}."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = piece.pid
    mats = {m: _material(m) for m in (PEAU, DUR, ROBE, POIL, PLUME)}
    objs = {}
    for n in piece.nodes:
        assert "." not in n["name"], n["name"]
        if n["kind"] == "mesh":
            ob = bpy.data.objects.new(n["name"], _make_mesh(n["name"], n["geo"], n["origin"], mats))
        else:
            ob = bpy.data.objects.new(n["name"], None)
            ob.empty_display_size = 0.05
            p, r, y = n["rot"]
            ob.rotation_euler = (-math.radians(p), -math.radians(r), -math.radians(y))
            ob.scale = n["scale"]
        scene.collection.objects.link(ob)
        po = Vector((0, 0, 0))
        if n["parent"]:
            ob.parent = objs[n["parent"]]
            po = piece.origin_of(n["parent"])
        ob.location = _to_bl(n["origin"] - po)
        objs[n["name"]] = ob
    for m in list(bpy.data.materials):
        if m.users == 0:
            bpy.data.materials.remove(m)
    bpy.context.view_layer.update()
    return objs


def export(piece, path):
    build(piece)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=path, export_format='GLB', use_selection=False, export_yup=True,
        export_apply=False, export_colors=True, export_normals=True, export_texcoords=any(n["kind"] == "mesh" and n["geo"].pli for n in piece.nodes),
        export_materials='EXPORT', export_animations=False, export_skins=False,
        export_cameras=False, export_lights=False, export_extras=False)
    return sum(n["geo"].tris() for n in piece.nodes if n["kind"] == "mesh")


# --------------------------------------------------------------------------- gabarits
def V(y, z, rx, rf, rb=None, l=0.9, x=0.0, sq=1.0, col=None):
    """Anneau d'un membre (trajet descendant) : rf = rayon vers l'avant, rb = vers l'arrière."""
    return R((x, y, z), rx, rf, rb, l=l, sq=sq, col=col)


def H(y, z, rx, rt, rb=None, l=0.9, sq=1.0, col=None):
    """Anneau d'un volume horizontal centré en x = 0 : rt = dessus, rb = dessous."""
    return R((0, y, z), rx, rt, rb, l=l, sq=sq, col=col)


def fat(rings, k, kx=None):
    """Épaissit une liste d'anneaux (k : avant/arrière, kx : latéral)."""
    kx = k if kx is None else kx
    for r in rings:
        r["rx"] *= kx
        r["rt"] *= k
        r["rb"] *= k
    return rings


def limb_piece(pid, upper, lower, foot, knee, ankle, tip, noise=0.004):
    """Membre gauche : Upper (épaule/hanche à l'origine) -> Lower -> Foot -> FootTip."""
    p = Piece(pid)
    p.mesh("Upper", upper, (0, 0, 0), noise=noise, seed=3, sym=False)
    p.mesh("Lower", lower, knee, parent="Upper", noise=noise, seed=4, sym=False)
    p.mesh("Foot", foot, ankle, parent="Lower", noise=noise * 0.5, seed=5, sym=False)
    p.empty("FootTip", tip, parent="Foot")
    return p


def tail_piece(pid, s1, s2, s3, j2, j3, noise=0.004):
    """Queue : Seg1 (base à l'origine) -> Seg2 -> Seg3."""
    p = Piece(pid)
    p.mesh("Seg1", s1, (0, 0, 0), noise=noise, seed=6)
    p.mesh("Seg2", s2, j2, parent="Seg1", noise=noise, seed=7)
    p.mesh("Seg3", s3, j3, parent="Seg2", noise=noise, seed=8)
    return p


def single(pid, name, geo, anchors=(), noise=0.004, seed=2, sym=True):
    """Pièce à un seul mesh + ancres [(nom, pos, {options})]."""
    p = Piece(pid)
    p.mesh(name, geo, (0, 0, 0), noise=noise, seed=seed, sym=sym)
    for a in anchors:
        p.empty(a[0], a[1], **(a[2] if len(a) > 2 else {}))
    return p
