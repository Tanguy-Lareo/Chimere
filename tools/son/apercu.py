"""
Montage d'écoute : docs/sons-apercu.ogg, et son minutage à recopier dans docs/sons.md.

    godot --headless --path game res://scenes/Son.tscn -- --out=/tmp/greffes      (voix mêlées, calculées par le jeu lui-même)
    python tools/son/apercu.py /tmp/greffes
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from noyau import *

D = 89
y, table, t = np.zeros((2, D * SR)), [], 0.


def lit(nom):
    c = nom if os.path.isabs(nom) else os.path.join(SORTIE, nom + ".ogg")
    x, sr = sf.read(c, always_2d=True)
    return signal.resample(x, int(len(x) * SR / sr)).T


def met(nom, a, g=0., pan=0., ton=1.):
    x = lit(nom)
    if ton != 1:
        x = signal.resample(x, int(x.shape[1] / ton), axis=1)
    if len(x) == 1:
        x = np.array([x[0] * np.cos((pan + 1) * np.pi / 4), x[0] * np.sin((pan + 1) * np.pi / 4)]) * 1.2
    i = int(a * SR)
    n = min(x.shape[1], y.shape[1] - i)
    if n > 0:
        y[:, i:i + n] += x[:, :n] * db(g)
    return x.shape[1] / SR


def fond(nom, a, b, g=0., fondu=1.2):
    x = lit(nom)
    n = int((b - a) * SR)
    x = np.tile(x, (1, n // x.shape[1] + 1))[:, :n] * db(g)
    m = int(fondu * SR)
    e = np.ones(n)
    e[:m], e[-m:] = np.sin(np.linspace(0, np.pi / 2, m)), np.cos(np.linspace(0, np.pi / 2, m))
    i = int(a * SR)
    x = x[:, :max(0, y.shape[1] - i)]
    y[:, i:i + x.shape[1]] += x * e[:x.shape[1]]


def titre(quoi):
    table.append((t, quoi))


def file(*noms, g=-4., trou=.25):
    """Des sons l'un après l'autre."""
    global t
    for n in noms:
        t += met(n, t, g) * .68 + trou      # la traîne d'un cri recouvre le début du suivant


greffes = sys.argv[1] if len(sys.argv) > 1 else None
titre("voix pures, cri d'appel : loup, lion, cerf, poney")
file("voix/loup_appel_1", "voix/lion_appel_1", "voix/cerf_appel_1", "voix/poney_appel_1")
titre("menaces : ours, crocodile, vautour, orque")
file("voix/ours_menace_1", "voix/crocodile_menace_1", "voix/vautour_menace_1", "voix/orque_menace_1")
if greffes:
    for p, quoi in (("crocodile+dromadaire", "tête de crocodile, corps de dromadaire"), ("aigle+lion", "tête d'aigle, corps de lion"), ("cerf+loup", "tête de cerf, corps de loup"), ("orque+corbeau", "tête d'orque, corps de corbeau")):
        titre(f"voix mêlée, {quoi} : appel, puis menace")
        file(*[f"{greffes}/greffe_{p}_{c}.wav" for c in ("appel", "menace")], trou=.15)
titre("même appel de bison : léger, normal, énorme")
for ton in (1.5, 1, .68):
    t += met("voix/bison_appel_1", t, -5, 0, ton) * .7 + .2
titre("pas : sabot sur roche, patte sur neige, pied dans la boue, griffe dans l'eau")
for s in ("sabot_roche", "patte_neige", "pied_boue", "griffe_eau"):
    for i in range(4):
        met(f"pas/{s}_{i + 1}", t, 2, -.2 if i % 2 else .2)
        t += .30
    t += .2
titre("combat : élan, morsure, coup reçu, douleur, mort, chute")
met("corps/elan_1", t, 0); met("corps/morsure_1", t + .3, 0); met("corps/recu_1", t + .3, 0); met("voix/sanglier_douleur_1", t + .4, -4)
met("corps/cornes_2", t + 1.6, 0); met("corps/recu_2", t + 1.6, 0); met("voix/sanglier_mort_1", t + 1.7, -4); met("corps/chute_1", t + 2.6, 0)
t += 4.2
SCENES = [("bosquet, une branche casse", [("vent_feuilles", 2)], [("loin/branche_1", 1.5, 2), ("loin/hulotte_1", 2.6, 2)], 5.5), ("marais, le butor", [("marais", 2), ("insectes_nuit", -3)], [("loin/butor_1", 1, 3)], 5.5),
          ("neige, la glace travaille", [("vent_glace", 1)], [("loin/glace_1", 1.8, 0)], 5), ("caverne de champignons", [("champignons", 2)], [("loin/creux_1", 1, 1)], 5),
          ("cristal", [("cristal", 3)], [("loin/cristal_1", 1, 2)], 5), ("terres foudroyées : la foudre tombe tout près", [("pluie", 0)], [("loin/tonnerre_pres_1", 1.3, -3)], 6.5),
          ("rivage, puis sous l'eau avec une plainte lointaine", [("ressac", 2)], [("corps/plonge_1", 3, 0)], 3.6), ("", [("sous_eau", 1)], [("loin/baleine_1", .6, 3)], 5)]
for quoi, nappes, points, d in SCENES:
    if quoi:
        titre(quoi)
    for n, g in nappes:
        fond("ambiance/" + n, max(0, t - .5), t + d + .5, g)
    for n, a, g in points:
        met(n, t + a, g)
    t += d
n = min(int((t + .8) * SR), y.shape[1])
y = y[:, :n]
y[:, -int(.8 * SR):] *= np.linspace(1, 0, int(.8 * SR))
SORTIE_DOCS = os.path.join(SORTIE, "..", "..", "docs", "sons-apercu")
c = ecrit(SORTIE_DOCS, limite(y, db(-1.5)), q=1, sr=32000)
print(f"{n / SR:.1f} s, {os.path.getsize(c) / 1e6:.2f} Mo" + (" — TROP LONG, coupé" if t > D else ""))
for a, quoi in table:
    print(f"| {int(a // 60)}:{a % 60:04.1f} | {quoi} |")
