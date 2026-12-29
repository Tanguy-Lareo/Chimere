#!/usr/bin/env python3
"""
Dessine l'icône du jeu : une chimère à contre-jour (gueule de crocodile, corne de bouquetin, oreille de singe),
taillée en facettes, devant un astre bas dans la brume. Concepts 07 et 08.

    python3 tools/icone.py            écrit game/icone.svg

Tout est du texte : contours et facettes sortent d'ici, sans image d'appui. À 32 pixels il doit rester trois choses :
la gueule ouverte, la corne, l'œil.
"""
import math, os, random

ICI = os.path.dirname(os.path.abspath(__file__))
SORTIE = os.path.join(ICI, "..", "game", "icone.svg")

# Contours, sur 256 × 256 ; la bête regarde à gauche.
CRANE = [(20, 116), (24, 103), (36, 97), (47, 103), (72, 101), (96, 93), (110, 79), (128, 74), (150, 80), (176, 92), (200, 116), (222, 150), (246, 178), (256, 190),
         (256, 256), (118, 256), (124, 226), (133, 200), (140, 178), (146, 160), (136, 149), (112, 146), (84, 142), (58, 138), (34, 134), (22, 128)]
MACHOIRE = [(36, 162), (60, 162), (88, 164), (114, 164), (134, 158), (146, 160), (152, 178), (146, 196), (134, 204), (110, 198), (80, 188), (52, 179), (38, 172)]
CORNE = [(136, 78), (141, 56), (153, 35), (172, 20), (196, 14), (216, 20), (230, 34), (212, 31), (195, 34), (182, 44), (173, 60), (170, 90)]
OREILLE = [(168, 104), (173, 92), (186, 88), (197, 95), (199, 110), (192, 124), (181, 129), (172, 120)]
CROCS = [[(33, 133), (43, 135), (37, 152)], [(52, 136), (61, 137), (57, 149)], [(71, 139), (83, 141), (77, 159)], [(95, 143), (104, 144), (100, 155)],
         [(48, 163), (56, 163), (51, 148)], [(86, 165), (95, 165), (90, 151)], [(112, 165), (120, 163), (115, 153)]]


def dedans(p, poly):
    x, y = p; r = False
    for i in range(len(poly)):
        (a, b), (c, d) = poly[i], poly[i - 1]
        if (b > y) != (d > y) and x < (c - a) * (y - b) / (d - b) + a: r = not r
    return r


def bord(p, poly):
    """Distance au contour : elle donne le bombé."""
    m = 1e9
    for i in range(len(poly)):
        (a, b), (c, d) = poly[i], poly[i - 1]; dx, dy = c - a, d - b
        t = max(0, min(1, ((p[0] - a) * dx + (p[1] - b) * dy) / (dx * dx + dy * dy or 1)))
        m = min(m, math.hypot(p[0] - a - t * dx, p[1] - b - t * dy))
    return m


def delaunay(pts):
    n = len(pts); P = pts + [(-4000, -4000), (4000, -4000), (0, 6000)]; T = [(n, n + 1, n + 2)]
    def cercle(t):
        (ax, ay), (bx, by), (cx, cy) = (P[i] for i in t); d = 2 * (ax * (by - cy) + bx * (cy - ay) + cx * (ay - by))
        if abs(d) < 1e-9: return 0, 0, 1e18
        u = ((ax**2 + ay**2) * (by - cy) + (bx**2 + by**2) * (cy - ay) + (cx**2 + cy**2) * (ay - by)) / d
        v = ((ax**2 + ay**2) * (cx - bx) + (bx**2 + by**2) * (ax - cx) + (cx**2 + cy**2) * (bx - ax)) / d
        return u, v, (ax - u) ** 2 + (ay - v) ** 2
    for i in range(n):
        mauvais = [t for t in T if (lambda c: (P[i][0] - c[0]) ** 2 + (P[i][1] - c[1]) ** 2 < c[2])(cercle(t))]
        aretes = [(t[k], t[(k + 1) % 3]) for t in mauvais for k in range(3)]
        T = [t for t in T if t not in mauvais] + [(a, b, i) for a, b in aretes if (b, a) not in aretes]
    return [t for t in T if max(t) < n]


def facettes(poly, pas, bombe, sombre, clair, graine, lumiere=(0.62, -0.62, 0.48)):
    """Remplit un contour de triangles éclairés d'en haut à droite, par-derrière."""
    r = random.Random(graine); pts = []
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]; k = max(1, round(math.dist(a, b) / (pas * 1.1)))
        pts += [(a[0] + (b[0] - a[0]) * j / k, a[1] + (b[1] - a[1]) * j / k) for j in range(k)]
    x0, y0, x1, y1 = min(p[0] for p in poly), min(p[1] for p in poly), max(p[0] for p in poly), max(p[1] for p in poly); y = y0
    while y < y1:
        x = x0 + (pas / 2 if int((y - y0) / pas) % 2 else 0)
        while x < x1:
            p = (x + r.uniform(-.3, .3) * pas, y + r.uniform(-.3, .3) * pas)
            if dedans(p, poly) and bord(p, poly) > pas * 0.42: pts.append(p)
            x += pas
        y += pas
    pts = [(p[0] + r.uniform(-1e-3, 1e-3), p[1] + r.uniform(-1e-3, 1e-3)) for p in pts]
    z = [bombe * math.sqrt(min(1, bord(p, poly) / (pas * 2.4))) + r.uniform(-.09, .09) * bombe for p in pts]
    L = math.sqrt(sum(c * c for c in lumiere)); s = []
    for t in delaunay(pts):
        g = (sum(pts[i][0] for i in t) / 3, sum(pts[i][1] for i in t) / 3)
        if not dedans(g, poly): continue
        a, b, c = ((*pts[i], z[i]) for i in t); u = [b[i] - a[i] for i in range(3)]; v = [c[i] - a[i] for i in range(3)]
        n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]; l = math.sqrt(sum(q * q for q in n)) or 1
        if n[2] < 0: l = -l
        e = max(0, sum(n[i] / l * lumiere[i] / L for i in range(3))) ** 1.7
        q = tuple(round(sombre[i] + (clair[i] - sombre[i]) * min(1, e * 1.05)) for i in range(3)); f = "#%02x%02x%02x" % q
        s.append(f'<path d="M{pts[t[0]][0]:.1f} {pts[t[0]][1]:.1f}L{pts[t[1]][0]:.1f} {pts[t[1]][1]:.1f}L{pts[t[2]][0]:.1f} {pts[t[2]][1]:.1f}Z" fill="{f}" stroke="{f}" stroke-width=".7"/>')
    return "\n".join(s)


def trace(pts, **k):
    return f'<path d="M{"L".join(f"{x} {y}" for x, y in pts)}{"" if k.pop("ouvert", False) else "Z"}" ' + " ".join(f'{a.replace("_", "-")}="{b}"' for a, b in k.items()) + "/>"


def colonnes():
    """Les orgues de basalte de la plaine, deux plans dans la brume."""
    r = random.Random(4); s = []
    for couleur, base, haut, x, fin in (("#4a5152", 206, 78, -4, 104), ("#20292c", 236, 176, -6, 150)):
        while x < fin:
            l = r.uniform(13, 21); h = haut + (x / fin) ** 2 * (base - haut) * 0.75 + r.uniform(-12, 12)
            s.append(trace([(round(x, 1), 256), (round(x, 1), round(h + 4, 1)), (round(x + l * .35, 1), round(h, 1)), (round(x + l, 1), round(h + 3, 1)), (round(x + l, 1), 256)], fill=couleur)); x += l
    return "\n".join(s)


def dessine():
    corps = facettes(CRANE, 25, 26, (11, 14, 15), (92, 88, 73), 11)
    arete = CRANE[1:14]
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
<!-- Dessinée par tools/icone.py -->
<defs>
<linearGradient id="ciel" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#12191d"/><stop offset=".55" stop-color="#3a4648"/><stop offset="1" stop-color="#161b1b"/></linearGradient>
<radialGradient id="lueur" cx="98" cy="84" r="158" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#f0dcae"/><stop offset=".42" stop-color="#c0ac86" stop-opacity=".88"/><stop offset=".74" stop-color="#7c7c70" stop-opacity=".42"/><stop offset="1" stop-color="#3a4648" stop-opacity="0"/></radialGradient>
<linearGradient id="nuit" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#07090a" stop-opacity="0"/><stop offset="1" stop-color="#07090a" stop-opacity=".82"/></linearGradient>
<clipPath id="cadre"><rect width="256" height="256" rx="46"/></clipPath>
</defs>
<g clip-path="url(#cadre)">
<rect width="256" height="256" fill="url(#ciel)"/>
<rect width="256" height="256" fill="url(#lueur)"/>
{colonnes()}
{facettes(CORNE, 17, 13, (14, 14, 14), (104, 92, 72), 5)}
{"".join(trace([a, b], fill="none", stroke="#0b0d0e", stroke_width=2.6, ouvert=True) for a, b in (((141, 60), (171, 66)), ((151, 40), (176, 54)), ((167, 25), (184, 43)), ((186, 17), (197, 34))))}
{trace(CORNE[1:7], fill="none", stroke="#efdcb0", stroke_width=2.6, stroke_linejoin="round", ouvert=True)}
{facettes(MACHOIRE, 20, 15, (9, 11, 12), (66, 64, 55), 3)}
{trace([(34, 134), (146, 148), (146, 162), (36, 163)], fill="#2a0d0a")}
{corps}
{"".join(trace(c, fill="#d9cba6") for c in CROCS)}
{trace(arete, fill="none", stroke="#e9d5a8", stroke_width=3, stroke_linejoin="round", ouvert=True)}
{facettes(OREILLE, 14, 9, (44, 31, 26), (146, 102, 78), 8)}
{trace([(176, 108), (181, 98), (189, 98), (191, 108), (185, 118)], fill="#1d1210")}
{trace([(98, 102), (113, 89), (135, 91), (142, 102), (123, 110)], fill="#070809")}
{trace([(105, 101), (115, 92.5), (132, 95), (123, 106)], fill="#ff8a2a")}
{trace([(118, 93.4), (121, 94), (120, 105), (117, 104)], fill="#1a0a04")}
{trace([(30, 107), (38, 105), (40, 110), (33, 112)], fill="#060708")}
<rect y="150" width="256" height="106" fill="url(#nuit)"/>
</g>
</svg>
'''


if __name__ == "__main__":
    with open(SORTIE, "w", encoding="utf-8") as f: f.write(dessine())
    print(os.path.normpath(SORTIE), os.path.getsize(SORTIE) // 1024, "Ko")
