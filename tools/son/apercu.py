"""
Montage d'écoute : docs/sons-apercu.ogg, et son minutage à recopier dans docs/sons.md.

    godot --headless --path game res://scenes/Son.tscn -- --out=/tmp/greffes --greffes=coureur+loup      (voix mêlées, calculées par le jeu lui-même)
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
    x = np.tile(x if len(x) == 2 else np.repeat(x * .7, 2, 0), (1, n // x.shape[1] + 1))[:, :n] * db(g)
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
titre("le coureur : appel, menace, mort")
file("voix/coureur_appel_1", "voix/coureur_menace_1", "voix/coureur_mort_1", trou=.1)
if greffes:
    titre("voix mêlée, tête de coureur, corps de loup : appel")
    file(f"{greffes}/greffe_coureur+loup_appel.wav", trou=.1)
titre("le poulpe : appel, puis ses bras sur la roche et dans la boue, reptation, jet d'eau, étreinte")
file("voix/poulpe_appel_1", trou=0)
for i in range(6):
    met(f"pas/ventouse_{'roche' if i < 3 else 'boue'}_{i % 3 + 1}", t + .34 * i, 5, -.3 if i % 2 else .3)
met("corps/rampe_1", t + .2, 4); met("corps/jet_1", t + 2.3, 0); met("corps/etreinte_1", t + 3.4, 0)
t += 5
titre("le Moissonneur : la plaine vit, se tait ; infragrave ; le faisceau s'ouvre, tient, se ferme ; le vent revient")
fond("ambiance/vent_herbes", t, t + 4.5, 4, 2.4); fond("ambiance/insectes_secs", t, t + 3.2, 3, 1.4)
met("voix/cerf_reponse_1", t + .8, -12)
fond("ambiance/moisson", t + 3, t + 14.5, 4, 2.2)
met("loin/faisceau_ouvre_1", t + 6, 0); fond("ambiance/faisceau", t + 7, t + 11.5, 2, .8); met("loin/faisceau_ferme_1", t + 11, 0)
fond("ambiance/vent_herbes", t + 13.5, t + 18, 2, 2.6)
t += 17
titre("atelier : poser un os, une peau, tourner, retirer, refuser ; bouton")
for n, d in (("pose_os_1", .7), ("pose_peau_1", .6), ("tourne_1", .14), ("tourne_2", .14), ("tourne_3", .3), ("retire_1", .7), ("refuse_1", .6), ("bouton_1", .4)):
    met("interface/" + n, t, 2); t += d
titre("ADN gagné, puis changement d'âge")
met("interface/adn_1", t, 2); met("interface/age_1", t + 1.1, 0); t += 7
titre("musique, exploration : une phrase, une nappe dessous")
met("musique/phrase_1", t, 3); met("musique/nappe_2", t - 1.5, 1); t += 13
titre("musique, le danger monte, puis la mort")
rng, u, k = alea("apercu danger"), t, 0
while u < t + 10:
    f = (u - t) / 10
    met(f"musique/coup_{rng.integers(1, 7)}", u, -8 + 8 * f); k += 1
    u += (.95 - .45 * f) * (.52 if k % 3 == 1 else 1.5 if k % 3 == 2 else 1.1)
met("musique/tenue_2", t + 2.5, 0); met("musique/raclure_1", t + 5.6, 0); met("musique/mort_1", t + 10.6, 0)
t += 20.5
n = min(int((t + 2) * SR), y.shape[1])
y = y[:, :n]
y[:, -int(2 * SR):] *= np.linspace(1, 0, int(2 * SR))
SORTIE_DOCS = os.path.join(SORTIE, "..", "..", "docs", "sons-apercu")
c = ecrit(SORTIE_DOCS, limite(y, db(-1.5)), q=1, sr=32000)
print(f"{n / SR:.1f} s, {os.path.getsize(c) / 1e6:.2f} Mo" + (" — TROP LONG, coupé" if t > D else ""))
for a, quoi in table:
    print(f"| {int(a // 60)}:{a % 60:04.1f} | {quoi} |")
