"""Rendu de contrôle d'un modèle définitif, sans passer par le jeu (Cycles sur processeur, une dizaine de secondes par vue).

    blender -b --python tools/blender/atelier_rendu.py -- loup trois,profil,tete --out=/dossier [--pieces=tete,bouche] [--gris] [--echelle=1.3]

Vues : trois (l'angle de l'artwork), profil, face, dos, tete, teteprofil, teteface, pattes. --gris : matière unie, pour juger la forme.
"""
import importlib
import math
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import chimlib  # noqa: E402

PAIRES = {"yeux", "oreilles", "cornes", "avant", "arriere"}
# nom : (azimut en degrés, 0 = de face et 90 = côté gauche ; élévation ; centre ; largeur cadrée en m ; pixels)
# « trois » et « tete » reprennent le cadrage du loup de l'artwork 11 : même angle, même échelle.
VUES = {
    "trois": (-52, 6, (0, 0.095, 0.482), 1.70, (850, 575)), "profil": (-90, 2, (0, -0.03, 0.50), 1.75, (850, 575)),
    "face": (0, 4, (0, 0, 0.52), 1.1, (600, 620)), "dos": (-215, 12, (0, 0, 0.52), 1.5, (700, 600)),
    "tete": (-52, 6, (0, 0.54, 0.79), 0.45, (640, 800)), "teteprofil": (-90, 0, (0, 0.55, 0.82), 0.48, (640, 640)),
    "teteface": (0, 0, (0, 0.55, 0.82), 0.48, (640, 640)), "tetehaut": (-40, 50, (0, 0.55, 0.84), 0.46, (640, 640)),
    "pattes": (-52, 6, (0, 0.33, 0.15), 0.62, (700, 640)), "pattesar": (-52, 6, (0, -0.35, 0.28), 0.9, (700, 640)),
    "dessous": (-60, -20, (0, 0.60, 0.76), 0.4, (640, 500)),
}


def scene(res, gris):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 40
    sc.cycles.max_bounces = 2
    sc.cycles.use_denoising = False
    sc.render.threads_mode = 'FIXED'
    sc.render.threads = 3
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new("W")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.42, 0.45, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.62
    sc.world = w
    bpy.ops.mesh.primitive_plane_add(size=60)
    gm = bpy.data.materials.new("Sol")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.11, 0.105, 0.10, 1)
    bpy.context.object.data.materials.append(gm)
    d = bpy.data.lights.new("cle", 'SUN')
    d.energy, d.color, d.angle = 2.6, (1.0, 0.92, 0.80), math.radians(5)
    cle = bpy.data.objects.new("cle", d)
    sc.collection.objects.link(cle)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 70
    sc.collection.objects.link(cam)
    sc.camera = cam
    if gris:
        for m in bpy.data.materials:
            if m.name in ("Robe", "Poil", "Peau"):
                b = m.node_tree.nodes["Principled BSDF"]
                for l in list(b.inputs["Base Color"].links):
                    m.node_tree.links.remove(l)
                b.inputs["Base Color"].default_value = (0.42, 0.40, 0.38, 1)
    return cam, cle


def viser(cam, cle, az, el, centre, large, _=None):
    a, e = math.radians(az), math.radians(el)
    # repère d'auteur -> Blender : y inversé
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    c = Vector((centre[0], -centre[1], centre[2]))
    cam.data.sensor_fit = 'HORIZONTAL'
    dist = 4.2                                  # recul constant : même perspective de près et de loin
    cam.data.lens = 36 * dist / large
    cam.location = c + d * dist
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    # clé : au-dessus, du côté du museau, comme sur les artworks
    k = Vector((math.sin(a - 0.15 + 0.9 * (1 if az < 0 else -1)) * 0.62, -math.cos(a + 0.9 * (1 if az < 0 else -1)) * 0.62, 0.80))
    cle.rotation_euler = k.to_track_quat('Z', 'Y').to_euler()


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    opts = dict(a[2:].split("=", 1) if "=" in a else (a[2:], "1") for a in argv if a.startswith("--"))
    argv = [a for a in argv if not a.startswith("--")]
    nom, vues = argv[0], (argv[1] if len(argv) > 1 else "trois").split(",")
    out = opts.get("out", "/tmp")
    os.makedirs(out, exist_ok=True)
    mod = importlib.import_module(nom)
    types = ["corps", "cou", "tete", "bouche", "yeux", "oreilles", "avant", "arriere", "queue", "dos", "cornes"]
    veut = opts["pieces"].split(",") if "pieces" in opts else types
    a = mod.animal(veut)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = {m: chimlib._material(m) for m in (chimlib.PEAU, chimlib.DUR, chimlib.ROBE, chimlib.POIL)}
    total = 0
    for p in a.pieces:
        typ = p.pid.split("_", 1)[1]
        o = a.origine[typ]
        r = a.rotation.get(typ)
        t = sum(n["geo"].tris() for n in p.nodes if n["kind"] == "mesh")
        total += t * (2 if typ in PAIRES else 1)
        print("[rendu] %-16s %5d triangles" % (p.pid, t))
        for n in p.nodes:
            if n["kind"] != "mesh":
                continue
            g = n["geo"].mapped(lambda q: r @ q).moved(o) if r else n["geo"].moved(o)
            for cote in ((g, g.mirrored()) if typ in PAIRES else (g,)):
                me = chimlib._make_mesh(n["name"], cote, Vector((0, 0, 0)), mats)
                bpy.context.scene.collection.objects.link(bpy.data.objects.new(p.pid + n["name"], me))
    print("[rendu] animal entier : %d triangles" % total)
    cam, cle = scene((100, 100), "gris" in opts)
    e = float(opts.get("echelle", 1))                  # hauteur de l'animal, le loup valant 1
    for v in vues:
        az, el, ce, large, px = VUES[v]
        viser(cam, cle, az, el, [k * e for k in ce], large * e, px)
        r = bpy.context.scene.render
        r.resolution_x, r.resolution_y = VUES[v][4]
        bpy.context.scene.render.filepath = os.path.join(out, "%s_%s%s.png" % (nom, v, "_gris" if "gris" in opts else ""))
        bpy.ops.render.render(write_still=True)


main()
