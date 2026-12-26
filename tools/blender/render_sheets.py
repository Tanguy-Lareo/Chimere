"""Planches de contrôle : assemble les .glb EXPORTÉS (ancres, miroirs) et rend avec Cycles CPU.

Utilisé par generate_all.py ; seul :
    blender -b --python tools/blender/render_sheets.py -- poney chimeres
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
PARTS = os.path.join(ROOT, "game", "parts")
OUT = os.path.join(ROOT, "docs", "captures")
TMP = os.environ.get("CHIMERE_TMP", "/tmp")

TINTS = {
    "poney": (0.20, 0.15, 0.115),
    "crocodile": (0.13, 0.16, 0.10),
    "dromadaire": (0.33, 0.27, 0.19),
    "chimpanze": (0.075, 0.065, 0.06),
    "chimere": (0.19, 0.18, 0.145),
}

SLOTS = ["corps", "cou", "tete", "bouche", "yeux", "oreilles", "avant", "arriere", "queue", "dos"]
PARENT = {"cou": ("corps", "Anchor_cou"), "tete": ("cou", "Anchor_tete"), "bouche": ("tete", "Anchor_bouche"),
          "yeux": ("tete", "Anchor_yeux_L"), "oreilles": ("tete", "Anchor_oreilles_L"),
          "avant": ("corps", "Anchor_avant_L"), "arriere": ("corps", "Anchor_arriere_L"),
          "queue": ("corps", "Anchor_queue"), "dos": ("corps", "Anchor_dos")}
PAIRED = {"yeux", "oreilles", "avant", "arriere"}
MIRROR = Matrix.Diagonal((-1, 1, 1, 1))


def pure(animal):
    return {s: (animal, 1.0) for s in SLOTS}


CHIMERES = [
    # (nom, {slot: (animal, échelle)})
    ("rodeur", {"corps": ("dromadaire", 1.0), "cou": ("poney", 1.2), "tete": ("crocodile", 1.0),
                "bouche": ("crocodile", 1.0), "yeux": ("crocodile", 1.0), "oreilles": ("chimpanze", 1.2),
                "avant": ("poney", 1.25), "arriere": ("poney", 1.25), "queue": ("crocodile", 1.0),
                "dos": ("dromadaire", 0.9)}),
    ("guetteur", {"corps": ("chimpanze", 1.2), "cou": ("dromadaire", 0.8), "tete": ("poney", 1.0),
                  "bouche": ("poney", 1.0), "yeux": ("chimpanze", 1.3), "oreilles": ("poney", 1.0),
                  "avant": ("chimpanze", 1.2), "arriere": ("chimpanze", 1.3), "queue": ("poney", 1.0),
                  "dos": ("crocodile", 1.0)}),
    ("fouisseur", {"corps": ("crocodile", 1.0), "cou": ("chimpanze", 1.3), "tete": ("dromadaire", 1.0),
                   "bouche": ("chimpanze", 1.3), "yeux": ("poney", 1.0), "oreilles": ("dromadaire", 1.0),
                   "avant": ("dromadaire", 0.7), "arriere": ("chimpanze", 1.3), "queue": ("dromadaire", 1.2),
                   "dos": ("chimpanze", 1.0)}),
]


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_piece(pid, world, coll):
    """Importe un glb sous un porteur placé à `world`. Renvoie (porteur, {nom d'origine: objet})."""
    animal = pid.split("_")[0]
    path = os.path.join(PARTS, animal, pid + ".glb")
    if not os.path.exists(path):
        return None, {}
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    holder = bpy.data.objects.new("H_" + pid, None)
    bpy.context.scene.collection.objects.link(holder)
    holder.matrix_world = world
    names = {}
    for o in new:
        names[o.name.split(".")[0]] = o
        if o.parent is None:
            o.parent = holder
    bpy.context.view_layer.update()
    coll.extend(new)
    return holder, names


def assemble(spec, offset=Vector((0, 0, 0))):
    """Assemble une créature ; la pose au sol (hauteur + tangage) d'après les FootTip."""
    objs = []
    root = bpy.data.objects.new("Creature", None)
    bpy.context.scene.collection.objects.link(root)
    placed = {}
    tips = {}
    for slot in SLOTS:
        if slot not in spec:
            continue
        animal, scale = spec[slot]
        pid = "%s_%s" % (animal, slot)
        sc = Matrix.Scale(scale, 4)
        if slot == "corps":
            h, names = import_piece(pid, sc, objs)
            placed[slot] = [(h, names)]
            continue
        pslot, aname = PARENT[slot]
        if pslot not in placed and pslot == "cou":      # tête directement sur le corps
            pslot, aname = "corps", "Anchor_cou"
        res = []
        for (ph, pnames), mirror in zip(placed.get(pslot, []), (False, True)):
            if aname not in pnames:
                continue
            aw = pnames[aname].matrix_world.copy()
            sides = [False, True] if slot in PAIRED and len(placed[pslot]) == 1 else [mirror]
            for m in sides:
                w = aw @ sc
                if m:
                    w = MIRROR @ w
                h, names = import_piece(pid, w, objs)
                if h is None:
                    continue
                res.append((h, names))
                if "FootTip" in names and not m:
                    tips[slot] = names["FootTip"].matrix_world.translation.copy()
        if res:
            placed[slot] = res
    for o in bpy.context.scene.collection.objects:
        if o.name.startswith("H_"):
            o.parent = root
    bpy.context.view_layer.update()
    f, r = tips.get("avant"), tips.get("arriere")
    phi = 0.0
    if f and r:
        phi = math.atan2(-(f.z - r.z), (f.y - r.y)) if abs(f.y - r.y) > 1e-3 else 0.0
        if phi > math.pi / 2:
            phi -= math.pi
        if phi < -math.pi / 2:
            phi += math.pi
    rot = Matrix.Rotation(phi, 4, 'X')
    ref = r or f or Vector((0, 0, 0))
    h = -(rot @ ref).z
    root.matrix_world = Matrix.Translation(offset + Vector((0, 0, h))) @ rot
    bpy.context.view_layer.update()
    return root, [o for o in objs if o.type == 'MESH'], placed


def make_materials(tint):
    out = {}
    for name in ("Peau", "Dur"):
        m = bpy.data.materials.new("R_" + name)
        m.use_nodes = True
        nt = m.node_tree
        bsdf = nt.nodes.get("Principled BSDF")
        att = nt.nodes.new("ShaderNodeVertexColor")
        if name == "Peau":
            mix = nt.nodes.new("ShaderNodeMix")
            mix.data_type = 'RGBA'
            mix.blend_type = 'MULTIPLY'
            mix.inputs[0].default_value = 1.0
            mix.inputs[6].default_value = (tint[0], tint[1], tint[2], 1)
            nt.links.new(att.outputs["Color"], mix.inputs[7])
            nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
            bsdf.inputs["Roughness"].default_value = 0.85
        else:
            nt.links.new(att.outputs["Color"], bsdf.inputs["Base Color"])
            bsdf.inputs["Roughness"].default_value = 0.4
        out[name] = m
    return out


def apply_materials(meshes, tint):
    mats = make_materials(tint)
    for o in meshes:
        for slot in o.material_slots:
            base = slot.material.name.split(".")[0]
            slot.link = 'OBJECT'
            slot.material = mats.get(base, mats["Peau"])


def setup_scene(res):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 24
    sc.cycles.max_bounces = 3
    try:
        sc.cycles.use_denoising = True
        sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception:
        sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'PNG'
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.02, 0.026, 0.035, 1)
    bg.inputs[1].default_value = 1.0
    sc.world = world
    # sol sombre
    bpy.ops.mesh.primitive_plane_add(size=80)
    plane = bpy.context.object
    gm = bpy.data.materials.new("Sol")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.02, 0.02, 0.019, 1)
    gm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.95
    plane.data.materials.append(gm)

    def sun(name, energy, color, rot):
        d = bpy.data.lights.new(name, 'SUN')
        d.energy = energy
        d.color = color
        d.angle = math.radians(4)
        o = bpy.data.objects.new(name, d)
        o.rotation_euler = [math.radians(a) for a in rot]
        sc.collection.objects.link(o)
        return o
    key = sun("Cle", 3.2, (1.0, 0.93, 0.82), (62, 0, 0))
    fill = sun("Appoint", 0.5, (0.6, 0.72, 0.9), (55, 0, 180))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = 70
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam, key, fill


def bbox(meshes):
    lo = Vector((1e9, 1e9, 1e9))
    hi = -lo
    for o in meshes:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            for k in range(3):
                lo[k] = min(lo[k], w[k])
                hi[k] = max(hi[k], w[k])
    return lo, hi


def aim(cam, lights, lo, hi, az, el, margin=1.12):
    """Place la caméra à l'azimut az (0 = devant la créature, 90 = son côté gauche) et cadre la boîte."""
    sc = bpy.context.scene
    center = (lo + hi) / 2
    a, e = math.radians(az), math.radians(el)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    fwd = -d
    right = fwd.cross(Vector((0, 0, 1))).normalized()
    up = right.cross(fwd).normalized()
    corners = [Vector((x, y, z)) for x in (lo.x, hi.x) for y in (lo.y, hi.y) for z in (lo.z, hi.z)]
    w = max(abs((c - center).dot(right)) for c in corners) * margin
    h = max(abs((c - center).dot(up)) for c in corners) * margin
    aspect = sc.render.resolution_x / sc.render.resolution_y
    fov_x = 2 * math.atan(36 / 2 / cam.data.lens)
    fov_y = 2 * math.atan(math.tan(fov_x / 2) / aspect)
    dist = max(w / math.tan(fov_x / 2), h / math.tan(fov_y / 2)) + max(abs((c - center).dot(d)) for c in corners)
    cam.location = center + d * dist
    cam.rotation_euler = fwd.to_track_quat('-Z', 'Y').to_euler()
    key, fill = lights
    # lumière rasante venant de l'avant-côté de la caméra
    key.rotation_euler = (math.radians(64), 0, math.radians(az) + math.radians(55))
    fill.rotation_euler = (math.radians(50), 0, math.radians(az) - math.radians(120))


def render_to(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def stitch(paths, out, cols=None):
    import numpy as np
    imgs = []
    for p in paths:
        im = bpy.data.images.load(p)
        w, h = im.size
        arr = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
        imgs.append(arr)
        bpy.data.images.remove(im)
    cols = cols or len(imgs)
    rows = []
    for i in range(0, len(imgs), cols):
        rows.append(np.concatenate(imgs[i:i + cols], axis=1))
    full = np.concatenate(rows[::-1], axis=0)
    h, w, _ = full.shape
    res = bpy.data.images.new("planche", w, h, alpha=False)
    res.pixels = full.ravel()
    res.filepath_raw = out
    res.file_format = 'PNG'
    sc = bpy.context.scene
    sc.view_settings.view_transform = 'Standard'
    res.save()


def head_meshes(placed):
    out = []
    for slot in ("tete", "bouche", "yeux", "oreilles"):
        for h, names in placed.get(slot, []):
            out.extend(o for o in names.values() if o.type == 'MESH')
    return out


def sheet(name, spec, tint, out, res=(800, 600)):
    reset()
    cam, key, fill = setup_scene(res)
    root, meshes, placed = assemble(spec)
    apply_materials(meshes, tint)
    lo, hi = bbox(meshes)
    lo.z = 0
    paths = []
    views = [("profil", 90, 4, None), ("trois_quarts", 38, 14, None), ("arriere", 215, 18, None),
             ("tete", 55, 8, "tete")]
    only = os.environ.get("CHIMERE_VIEWS")
    if only:
        views = [v for v in views if v[0] in only.split(",")]
    for vn, az, el, focus in views:
        if focus:
            hm = head_meshes(placed)
            l2, h2 = bbox(hm) if hm else (lo, hi)
            aim(cam, (key, fill), l2, h2, az, el, margin=1.25)
        else:
            aim(cam, (key, fill), lo, hi, az, el)
        p = os.path.join(TMP, "chim_%s_%s.png" % (name, vn))
        render_to(p)
        paths.append(p)
    stitch(paths, out, cols=2)
    print("[planche] " + out)


def chimeres_sheet(out, res=(800, 600)):
    paths = []
    for name, spec in CHIMERES:
        reset()
        cam, key, fill = setup_scene(res)
        if os.environ.get("CHIMERE_VIEWS") and name == "fouisseur":
            continue
        root, meshes, placed = assemble(spec)
        apply_materials(meshes, TINTS["chimere"])
        lo, hi = bbox(meshes)
        lo.z = 0
        for vn, az, el in (("a", 90, 4), ("b", 40, 14)):
            aim(cam, (key, fill), lo, hi, az, el)
            p = os.path.join(TMP, "chim_%s_%s.png" % (name, vn))
            render_to(p)
            paths.append(p)
    stitch(paths, out, cols=2)
    print("[planche] " + out)


def render_all(wanted):
    os.makedirs(OUT, exist_ok=True)
    for a in wanted:
        if a in TINTS and a != "chimere":
            sheet(a, pure(a), TINTS[a], os.path.join(OUT, "pieces-%s.png" % a))
    if len(wanted) >= 4 or "chimeres" in wanted:
        chimeres_sheet(os.path.join(OUT, "chimeres-blender.png"))


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    render_all(argv or ["poney", "crocodile", "dromadaire", "chimpanze", "chimeres"])
