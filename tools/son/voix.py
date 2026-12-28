"""
Les voix du bestiaire : vingt-six familles, cinq cris (appel, menace, douleur, mort, réponse), à la taille naturelle
de l'animal. Le jeu les transpose selon le poids de la bête et les greffe l'une sur l'autre quand elle est mêlée.

Repères acoustiques (ordres de grandeur connus) : lion 40-250 Hz, formants serrés ; loup, hurlement 150-780 Hz presque
pur ; cerf rouge, raire de 100-140 Hz avec premier formant abaissé ; crocodile, grondement sous 60 Hz et souffle ; cheval,
deux fréquences à la fois et trémolo de 10-15 Hz ; aigle et buse, cri de 2-4 kHz qui descend ; orque, impulsions de
500-1500 par seconde ; roussette, criailleries au-delà de 3 kHz.
"""
from noyau import *

N = dict(appel=3, menace=4, douleur=4, mort=2, reponse=3)
# Niveau perçu de chaque cri (LUFS approché) : l'appel et la mort portent, la réponse est plus retenue.
NIVEAU = dict(appel=-17, menace=-18, douleur=-17, mort=-18, reponse=-20)


class Bete:
    """Une famille : longueur du conduit vocal, réglages communs, et la façon de chaque cri."""

    def __init__(s, nom, rng, L, **commun):
        s.r, s.L, s.commun = rng, L, commun
        # Le même animal garde les mêmes formants d'un cri à l'autre.
        s.nom = nom

    def u(s, a, b):
        return s.r.uniform(a, b)

    def __call__(s, d, f0, **k):
        """Un souffle : durée et courbe de hauteur bougent un peu à chaque prise."""
        q = {**s.commun, **k}
        L = q.pop("L", s.L)
        d *= s.u(.88, 1.14)
        h = s.u(.94, 1.06)
        f = f0 * h if np.isscalar(f0) else [(t, v * h * s.u(.965, 1.035)) for t, v in f0]
        return voix(s.r, d, f, longueur=L, timbre=alea("timbre " + s.nom), **q)

    def souffle(s, d, amp=((0, 0), (.15, 1), (.5, .5), (1, 0)), **k):
        """Souffle sans voix : feulement, ébrouement, sifflement."""
        return s(d, 90, amp=amp, voise=0, souffle=1, **k)


def pouls(b, n, dt, son, monte=0.0, t0=0.0, gains=None):
    """Répète un son court à intervalles vivants."""
    t, m = t0, []
    for i in range(n):
        x = son(i)
        m.append((t, x, (gains(i / max(1, n - 1)) if gains else 1) * b.u(.8, 1)))
        t += dt * (1 - monte * i / n) * b.u(.86, 1.16)
    return suite(*m)


FEU = ((0, 0), (.08, .8), (.3, 1), (.75, .75), (1, 0))      # rugissement : monte vite, tient
TOMBE = ((0, 0), (.06, 1), (.35, .8), (1, 0))               # cri de douleur
MEURT = ((0, 0), (.05, 1), (.3, .8), (.6, .35), (.8, .22), (1, 0))
ARC = ((0, .15), (.3, 1), (.7, .85), (1, .1))


# ---------------------------------------------------------------- fauves et ours

def lion(b, cri):
    if cri == "appel":
        # Deux plaintes, un grand rugissement, puis des ahans qui s'éteignent.
        m = [(0, b(1.0, [(0, 85), (.5, 135), (1, 80)], amp=ARC, rug=.35, sub=.35, ouv=((0, .1), (.5, .6), (1, .1))), .5)]
        m.append((1.05, b(1.75, [(0, 105), (.25, 190), (.55, 170), (1, 70)], amp=FEU, rug=.6, frug=38, sub=.5, chaos=((0, .05), (.4, .3), (1, .15)), ouv=((0, .2), (.3, 1.25), (.7, 1.05), (1, .2)), pousse=1.8), 1.))
        for i in range(3):
            m.append((2.85 + i * .5, b(.42, [(0, 120), (.3, 135), (1, 62)], amp=((0, 0), (.15, 1), (1, 0)), rug=.5, sub=.5, chaos=.15, souffle=.4, ouv=((0, .3), (.3, .8), (1, .1))), .62 - i * .15))
        return suite(*m)
    if cri == "menace":
        return b(b.u(1.2, 1.7), [(0, 42), (.4, 52), (.7, 48), (1, 38)], amp=((0, 0), (.25, .8), (.6, 1), (1, 0)), rug=.75, frug=27, sub=.6, chaos=.2, souffle=.45, ouv=((0, .1), (.6, .5), (1, .15)))
    if cri == "douleur":
        return b(.62, [(0, 190), (.2, 330), (.5, 260), (1, 110)], amp=TOMBE, rug=.6, frug=60, sub=.4, chaos=.45, ouv=((0, .6), (.2, 1.3), (1, .4)), pousse=2)
    if cri == "mort":
        return suite((0, b(1.7, [(0, 200), (.2, 230), (.6, 110), (1, 48)], amp=MEURT, rug=.6, sub=.6, chaos=((0, .4), (1, .25)), ouv=((0, 1.1), (.5, .7), (1, .1)))), (1.9, b.souffle(1.1, L=44, ouv=.3), .22))
    return b(.75, [(0, 80), (.4, 120), (1, 62)], amp=ARC, rug=.4, sub=.5, souffle=.35, ouv=((0, .1), (.4, .6), (1, .1)))


def ours(b, cri):
    if cri == "appel":
        return suite((0, b(1.5, [(0, 90), (.3, 150), (.65, 165), (1, 78)], amp=FEU, rug=.5, frug=46, sub=.35, chaos=.18, ouv=((0, .1), (.35, .9), (1, .2)))), (1.6, b(.8, [(0, 100), (1, 60)], amp=TOMBE, rug=.6, sub=.5, souffle=.5), .55))
    if cri == "menace":
        # Souffles saccadés, claquement de mâchoire, grondement.
        m = [(i * .3 * b.u(.9, 1.1), b.souffle(.24, ouv=.5, tilt=1500), .55) for i in range(2)]
        m.append((.62, b(1.1, [(0, 60), (.5, 84), (1, 52)], rug=.7, frug=30, sub=.5, chaos=.25, souffle=.5), 1.))
        return suite(*m, (.58, claque(b.r, 900), .35))
    if cri == "douleur":
        return b(.8, [(0, 170), (.25, 290), (.6, 240), (1, 120)], amp=TOMBE, rug=.55, chaos=.4, sub=.4, ouv=((0, .5), (.3, 1.2), (1, .3)), pousse=1.8)
    if cri == "mort":
        return suite((0, b(2.0, [(0, 210), (.25, 180), (.6, 105), (1, 55)], amp=MEURT, rug=.5, sub=.5, chaos=.3, ouv=((0, 1), (1, .1)))), (2.1, b.souffle(1.0, ouv=.2), .2))
    return pouls(b, 2, .42, lambda i: b(.36, [(0, 95), (.4, 112), (1, 70)], rug=.4, sub=.4, souffle=.5))


def claque(rng, f=1200, d=.06):
    """Claquement de mâchoire : deux rangées de dents, sec, un peu creux."""
    n = int(SR * d)
    x = modes(rng, n, [f, f * 1.72, f * 2.9, f * 4.3], [.009, .006, .004, .002], [1, .8, .5, .4], desaccord=.06)
    x += .5 * passe(blanc(rng, n) * expo(n, .0025), 1500, 9000)
    return x / np.abs(x).max()


# ---------------------------------------------------------------- loup

def loup(b, cri):
    if cri == "appel":
        h = b.u(330, 420)
        m = [(0, b(b.u(2.9, 3.6), [(0, h * .55), (.09, h * .9), (.16, h * 1.18), (.45, h * 1.12), (.75, h * 1.02), (.92, h * .82), (1, h * .6)], amp=((0, 0), (.1, .7), (.3, 1), (.75, .85), (1, 0)),
                souffle=.05, oq=.8, tilt=1300, ouv=((0, .1), (.15, .45), (.8, .3), (1, .05)), vib=(5.2, .008), derive=.012), 1.)]
        # Une seconde bête, plus loin, prend le relais un peu plus haut.
        if b.r.random() < .67:
            g = h * b.u(1.12, 1.3)
            x = b(2.4, [(0, g * .6), (.15, g), (.7, g * .95), (1, g * .7)], amp=ARC, souffle=.03, oq=.8, tilt=900, ouv=.25, vib=(4.6, .01))
            m.append((b.u(1.1, 1.6), passe(x, None, 1400), .3))
        return suite(*m)
    if cri == "menace":
        return b(b.u(1.1, 1.6), [(0, 52), (.5, 74), (1, 58)], amp=((0, 0), (.2, .7), (.65, 1), (1, 0)), rug=.65, frug=33, sub=.5, chaos=.28, souffle=.5, tilt=3500, ouv=((0, .2), (.6, .45), (1, .3)))
    if cri == "douleur":
        return suite((0, b(.26, [(0, 620), (.25, 1150), (1, 480)], amp=TOMBE, chaos=.12, souffle=.2, ouv=((0, .4), (.3, 1), (1, .4)))), (.3, b(.34, [(0, 560), (.3, 900), (1, 380)], amp=TOMBE, chaos=.2, souffle=.25, ouv=.7), .7))
    if cri == "mort":
        return b(1.9, [(0, 700), (.12, 880), (.4, 520), (.75, 340), (1, 190)], amp=MEURT, chaos=((0, .25), (.5, .1), (1, .3)), sub=((0, .2), (1, .5)), souffle=.3, ouv=((0, .9), (1, .1)))
    return pouls(b, int(b.r.integers(1, 3)), .3, lambda i: b(.19, [(0, 260), (.3, 420), (1, 210)], amp=TOMBE, rug=.3, chaos=.2, souffle=.35, tilt=3500, ouv=((0, .2), (.3, .9), (1, .2))))


# ---------------------------------------------------------------- porteurs de sabots

def cerf(b, cri):
    if cri == "appel":
        # Le raire : la gorge descend, les formants avec elle ; voix rauque, puis une ou deux reprises.
        m = [(0, b(2.0, [(0, 78), (.18, 122), (.6, 136), (.9, 112), (1, 80)], amp=((0, 0), (.12, .8), (.4, 1), (.8, .8), (1, 0)), rug=.3, sub=((0, .5), (.3, .15), (.8, .3), (1, .6)), chaos=((0, .2), (.4, .06), (1, .2)),
                ouv=((0, 1.0), (.35, .35), (.8, .2), (1, .1)), tilt=3200, souffle=.25, pousse=1.5), 1.)]
        for i in range(int(b.r.integers(1, 3))):
            m.append((2.15 + i * .72, b(.55, [(0, 96), (.4, 118), (1, 82)], amp=ARC, rug=.5, sub=.4, chaos=.15, souffle=.35, ouv=((0, .7), (1, .2))), .7 - .2 * i))
        return suite(*m)
    if cri == "menace":
        return pouls(b, 3, .26, lambda i: b(.2, [(0, 110), (.3, 128), (1, 76)], amp=TOMBE, rug=.5, sub=.5, souffle=.7, tilt=4000, chaos=.2))
    if cri == "douleur":
        return b(.7, [(0, 380), (.2, 640), (.6, 540), (1, 260)], amp=TOMBE, chaos=.3, sub=.2, ouv=((0, .5), (.3, 1.1), (1, .3)), rug=.4, L=36)
    if cri == "mort":
        return suite((0, b(1.6, [(0, 420), (.2, 380), (.6, 170), (1, 80)], amp=MEURT, chaos=.3, sub=.4, rug=.3, ouv=((0, 1), (1, .1)))), (1.75, b.souffle(.9, ouv=.2), .2))
    return b(.6, [(0, 105), (.4, 140), (1, 92)], amp=ARC, sub=.3, souffle=.3, ouv=((0, .2), (.5, .5), (1, .1)), nasal=.5)


def bison(b, cri):
    if cri == "appel":
        return b(b.u(2.0, 2.6), [(0, 48), (.3, 72), (.6, 80), (1, 44)], amp=FEU, rug=.7, frug=24, sub=.55, chaos=.22, souffle=.5, ouv=((0, .1), (.4, .7), (1, .2)), pousse=1.7)
    if cri == "menace":
        return suite((0, b.souffle(.55, amp=((0, 0), (.08, 1), (.4, .6), (1, 0)), ouv=.3, rug=.6, frug=24, tilt=2000)), (.5, b(.9, [(0, 44), (.5, 58), (1, 38)], rug=.8, frug=22, sub=.6, souffle=.4), .8))
    if cri == "douleur":
        return b(.85, [(0, 105), (.25, 190), (.6, 160), (1, 80)], amp=TOMBE, rug=.5, chaos=.4, sub=.5, ouv=((0, .4), (.3, 1.1), (1, .2)), pousse=1.8)
    if cri == "mort":
        return suite((0, b(2.2, [(0, 130), (.25, 110), (.7, 58), (1, 34)], amp=MEURT, rug=.6, sub=.6, chaos=.3, ouv=((0, .9), (1, .05)))), (2.35, b.souffle(1.2, ouv=.15), .25))
    return pouls(b, 2, .5, lambda i: b(.42, [(0, 50), (.4, 60), (1, 42)], amp=ARC, rug=.6, frug=22, sub=.5, souffle=.4, nasal=.4))


def bouquetin(b, cri):
    chevrote = dict(tremolo=(11, .65), vib=(11, .035))
    if cri == "appel":
        return suite((0, b(1.25, [(0, 210), (.2, 285), (.7, 262), (1, 190)], amp=((0, 0), (.08, .9), (.6, 1), (1, 0)), ouv=((0, .1), (.2, .9), (.8, .7), (1, .2)), nasal=.5, tilt=3800, chaos=.05, **chevrote)),
                     (1.5, b(.8, [(0, 240), (.3, 270), (1, 180)], amp=ARC, ouv=.6, nasal=.5, tilt=3500, **chevrote), .6))
    if cri == "menace":
        # Sifflement d'alarme par les naseaux, puis ébrouement.
        x = siffle(b.r, .22, [(0, 2300), (.3, 3100), (1, 2700)], air=.5)
        return suite((0, x, .8), (.3, b.souffle(.35, ouv=.6, tilt=4000, rug=.5, frug=30), .8))
    if cri == "douleur":
        return b(.6, [(0, 330), (.2, 620), (.6, 520), (1, 300)], amp=TOMBE, ouv=((0, .3), (.3, 1.2), (1, .4)), chaos=.25, sub=.2, tilt=5000, tremolo=(13, .4))
    if cri == "mort":
        return b(1.7, [(0, 520), (.2, 430), (.6, 230), (1, 120)], amp=MEURT, ouv=((0, 1.1), (1, .1)), chaos=.2, sub=.35, tremolo=(9, .5))
    return b(.55, [(0, 225), (.4, 260), (1, 190)], amp=ARC, ouv=.4, nasal=.6, **chevrote)


def siffle(rng, d, f, air=.3, amp=((0, 0), (.1, 1), (.6, .8), (1, 0)), vib=(0, 0), large=.03):
    """Sifflement : un son presque pur, posé sur son propre souffle."""
    n = int(d * SR)
    fc = courbe(f, n) * (1 + .006 * lent(rng, n, 9))
    if vib[1]:
        fc = fc * (1 + vib[1] * np.sin(2 * np.pi * vib[0] * np.arange(n) / SR))
    y = np.sin(2 * np.pi * np.cumsum(fc) / SR)
    y = y * (1 - air * .6) + air * 5 * balaye(blanc(rng, n), fc, 1 / large, "bande")
    return y * courbe(amp, n) * (1 + .12 * lent(rng, n, 14))


def poney(b, cri):
    if cri == "appel":
        # Hennissement : une voix qui monte en glissant, une seconde fréquence sifflée au-dessus, puis la descente en cascade.
        d = b.u(1.9, 2.3)
        f = [(0, 380), (.08, 760), (.3, 900), (.55, 720), (.8, 470), (1, 260)]
        x = b(d, f, amp=((0, 0), (.06, .9), (.3, 1), (.7, .7), (1, 0)), vib=(11.5, .05), tremolo=(11.5, [(0, .1), (.35, .55), (1, .85)]), ouv=((0, .3), (.2, 1), (1, .3)), chaos=((0, .2), (.2, .04), (1, .08)), rug=.2, tilt=4200)
        y = siffle(b.r, d * .62, [(0, 1500), (.15, 2300), (.6, 1900), (1, 1500)], vib=(11.5, .03))
        return suite((0, x), (.08, y, .16))
    if cri == "menace":
        return ebroue(b, .7)
    if cri == "douleur":
        return b(.65, [(0, 520), (.15, 1150), (.6, 900), (1, 480)], amp=TOMBE, ouv=((0, .4), (.2, 1.2), (1, .5)), chaos=.28, rug=.4, tilt=5000)
    if cri == "mort":
        return suite((0, b(1.5, [(0, 880), (.15, 760), (.55, 380), (1, 130)], amp=MEURT, vib=(8, .06), ouv=((0, 1.1), (1, .1)), chaos=.25, sub=.3)), (1.6, ebroue(b, .9), .3))
    # Ronflement doux des naseaux.
    return b(.75, [(0, 82), (.5, 105), (1, 74)], amp=ARC, tremolo=(15, .8), ouv=.1, nasal=.6, souffle=.35, tilt=900)


def ebroue(b, d):
    """Ébrouement : l'air fait battre les lèvres, de plus en plus lentement."""
    n = int(d * b.u(.9, 1.15) * SR)
    f = courbe([(0, 34), (1, 17)], n) * (1 + .1 * lent(b.r, n, 6))
    bat = np.maximum(0, np.sin(2 * np.pi * np.cumsum(f) / SR)) ** .7
    x = b.souffle(n / SR * 1.0, amp=((0, 0), (.05, 1), (.5, .7), (1, 0)), ouv=.4, tilt=3500)
    n = min(len(x), n)
    return x[:n] * (.15 + .85 * bat[:n]) + .35 * modes(b.r, n, [70, 140], [.05, .03], [1, .4]) * bat[:n]


def dromadaire(b, cri):
    # Voix de gorge pleine de bulles.
    gargouille = dict(rug=.6, frug=((0, 14), (.5, 22), (1, 12)), sub=.45, chaos=.22)
    if cri == "appel":
        return b(b.u(2.0, 2.6), [(0, 88), (.25, 150), (.5, 125), (.7, 165), (1, 80)], amp=((0, 0), (.1, .8), (.45, .7), (.7, 1), (1, 0)), ouv=((0, .2), (.3, 1), (.5, .5), (.7, 1.1), (1, .2)), **gargouille)
    if cri == "menace":
        return suite((0, b(1.1, [(0, 78), (.5, 96), (1, 66)], souffle=.5, ouv=.4, **gargouille)), (.2, bulles(b.r, .9, 180, 420, 16), .35))
    if cri == "douleur":
        return b(.9, [(0, 190), (.2, 340), (.6, 280), (1, 150)], amp=TOMBE, ouv=((0, .5), (.3, 1.2), (1, .3)), rug=.55, frug=24, chaos=.35, pousse=1.6)
    if cri == "mort":
        return suite((0, b(2.2, [(0, 260), (.2, 210), (.6, 110), (1, 58)], amp=MEURT, ouv=((0, 1), (1, .1)), **gargouille)), (1.3, bulles(b.r, 1.1, 140, 320, 12), .25))
    return b(.8, [(0, 92), (.5, 118), (1, 78)], amp=ARC, ouv=.3, nasal=.4, **gargouille)


def bulles(rng, d, fmin, fmax, par_s):
    n = int(d * SR)
    y = np.zeros(n)
    t = 0
    while t < d - .08:
        pose(y, bulle(fmin * (fmax / fmin) ** rng.random(), rng.uniform(.01, .03)), t * SR, rng.uniform(.3, 1))
        t += rng.exponential(1 / par_s)
    return y


def sanglier(b, cri):
    grogne = lambda i=0, h=1.: b(b.u(.16, .3), [(0, 62 * h), (.3, 88 * h), (1, 48 * h)], amp=TOMBE, rug=.5, frug=44, sub=.4, chaos=.3, souffle=.6, ouv=((0, .2), (.4, .6), (1, .1)), tilt=2600)
    if cri == "appel":
        return suite((0, pouls(b, 4, .36, grogne)), (1.5, b(.75, [(0, 160), (.3, 420), (.7, 380), (1, 140)], amp=ARC, chaos=.3, rug=.4, souffle=.3), .7))
    if cri == "menace":
        return suite((0, pouls(b, 3, .2, lambda i: grogne(i, 1.1))), (.5, claque(b.r, 1300), .5), (.62, claque(b.r, 1500), .4))
    if cri == "douleur":
        return b(.75, [(0, 700), (.15, 1450), (.6, 1250), (1, 620)], amp=((0, 0), (.05, 1), (.7, .9), (1, 0)), chaos=((0, .4), (.4, .15), (1, .35)), rug=.35, frug=75, tilt=6000, ouv=((0, .5), (.2, 1.2), (1, .6)))
    if cri == "mort":
        return b(2.0, [(0, 1300), (.2, 1150), (.5, 620), (.75, 240), (1, 70)], amp=MEURT, chaos=.3, rug=.4, sub=((0, .1), (1, .6)), tilt=5000, ouv=((0, 1.1), (1, .1)))
    return pouls(b, 2, .28, grogne)


def rhinoceros(b, cri):
    if cri == "appel":
        # Halètements puissants, puis un beuglement étranglé très bas.
        return suite((0, pouls(b, 3, .38, lambda i: b(.3, [(0, 60), (1, 46)], amp=TOMBE, souffle=.9, voise=.6, rug=.5, sub=.4, tilt=2400))), (1.15, b(1.5, [(0, 52), (.3, 96), (.6, 88), (1, 40)], amp=FEU, rug=.6, frug=20, sub=.6, chaos=.25, ouv=((0, .2), (.4, .9), (1, .1)), pousse=1.8)))
    if cri == "menace":
        return suite((0, b.souffle(.42, amp=((0, 0), (.04, 1), (.3, .6), (1, 0)), ouv=.7, tilt=3500, rug=.5, frug=28)), (.45, b.souffle(.6, amp=((0, 0), (.05, 1), (.3, .5), (1, 0)), ouv=.5, tilt=2600, rug=.6, frug=22), .85))
    if cri == "douleur":
        return b(.8, [(0, 260), (.2, 620), (.55, 480), (1, 170)], amp=TOMBE, chaos=.35, rug=.5, sub=.3, L=48, ouv=((0, .3), (.25, 1.1), (1, .2)), pousse=1.7)
    if cri == "mort":
        return suite((0, b(2.1, [(0, 420), (.18, 300), (.5, 95), (1, 32)], amp=MEURT, chaos=.3, rug=.5, sub=.6, ouv=((0, 1), (1, .05)))), (2.2, b.souffle(1.3, ouv=.2), .3))
    return b(.8, [(0, 38), (.5, 47), (1, 34)], amp=ARC, rug=.7, frug=17, sub=.5, souffle=.5, ouv=.15)


# ---------------------------------------------------------------- singes

def gorille(b, cri):
    if cri == "appel":
        # Hou-hou qui s'accélèrent, puis le poitrail frappé à mains creuses.
        m = pouls(b, 7, .24, lambda i: b(.15 + .012 * i, [(0, 175 + 10 * i), (.4, 230 + 14 * i), (1, 170 + 8 * i)], amp=ARC, oq=.75, tilt=1300, souffle=.25, ouv=.15), monte=.35, gains=lambda u: .35 + .65 * u)
        return suite((0, m, .8), (1.45, pouls(b, 9, .098, lambda i: poitrail(b.r), gains=lambda u: 1 - .5 * u), .95))
    if cri == "menace":
        return b(b.u(.8, 1.1), [(0, 120), (.25, 260), (.6, 220), (1, 95)], amp=FEU, rug=.6, frug=52, chaos=.4, sub=.4, souffle=.4, ouv=((0, .3), (.3, 1.3), (1, .4)), pousse=2)
    if cri == "douleur":
        return b(.65, [(0, 420), (.2, 820), (.6, 640), (1, 300)], amp=TOMBE, chaos=.35, rug=.4, ouv=((0, .5), (.25, 1.3), (1, .4)), tilt=5000, pousse=1.6)
    if cri == "mort":
        return suite((0, b(1.9, [(0, 620), (.2, 480), (.55, 210), (1, 78)], amp=MEURT, chaos=.3, sub=.4, rug=.4, ouv=((0, 1.2), (1, .1)))), (2.0, b.souffle(.9, ouv=.3), .2))
    return pouls(b, 2, .4, lambda i: b(.3, [(0, 90), (.5, 118), (1, 76)], amp=ARC, rug=.45, sub=.4, souffle=.45, ouv=.2))


def poitrail(rng):
    n = int(.13 * SR)
    h = rng.uniform(.93, 1.07)
    x = modes(rng, n, [118 * h, 232 * h, 415 * h, 610 * h], [.032, .024, .014, .008], [1, .8, .5, .3], desaccord=.03)
    return (x + .35 * passe(blanc(rng, n), 250, 1600) * expo(n, .006)) * attaque(n, .001) * .5


def chimpanze(b, cri):
    if cri == "appel":
        # Hululement haleté : inspiré, expiré, de plus en plus fort, jusqu'au cri.
        m = []
        t = 0
        k = int(b.r.integers(5, 8))
        for i in range(k):
            u = i / k
            m.append((t, b(.2, [(0, 290 + 130 * u), (.5, 380 + 220 * u), (1, 300 + 130 * u)], amp=ARC, oq=.75, tilt=1700, souffle=.2, ouv=.2 + .3 * u), .3 + .5 * u))
            m.append((t + .19, b(.11, [(0, 420 + 150 * u), (1, 520 + 150 * u)], amp=ARC, voise=.5, souffle=.8, ouv=.3), .14 + .2 * u))
            t += .33 - .08 * u
        for i in range(2):
            m.append((t + i * .55, b(.5, [(0, 700), (.25, 1250), (.7, 1150), (1, 700)], amp=FEU, chaos=((0, .1), (.5, .25), (1, .1)), rug=.3, frug=80, tilt=6000, ouv=((0, .4), (.3, 1.3), (1, .5)), pousse=1.6), 1 - .3 * i))
        return suite(*m)
    if cri == "menace":
        return pouls(b, 3, .25, lambda i: b(.17, [(0, 260), (.3, 420), (1, 230)], amp=TOMBE, chaos=.35, rug=.4, souffle=.5, tilt=4500, ouv=((0, .3), (.4, 1), (1, .3))))
    if cri == "douleur":
        return b(.6, [(0, 900), (.15, 1650), (.6, 1450), (1, 850)], amp=((0, 0), (.05, 1), (.7, .85), (1, 0)), chaos=.28, rug=.35, frug=95, tilt=7000, ouv=((0, .6), (.2, 1.3), (1, .6)), pousse=1.5)
    if cri == "mort":
        return b(1.8, [(0, 1500), (.2, 1200), (.5, 620), (.8, 300), (1, 150)], amp=MEURT, chaos=.25, sub=((0, 0), (1, .5)), tilt=5000, ouv=((0, 1.2), (1, .1)), souffle=.3)
    return pouls(b, 3, .3, lambda i: b(.2, [(0, 270), (.5, 340), (1, 250)], amp=ARC, oq=.78, tilt=1300, souffle=.3, ouv=.15))


# ---------------------------------------------------------------- écailles

def crocodile(b, cri):
    # Le grondement tient surtout dans les impulsions : trente à cinquante par seconde, à la limite du ressenti.
    if cri == "appel":
        m = [(i * 1.15, b(1.05, [(0, 26), (.3, 44), (.7, 40), (1, 24)], amp=FEU, rug=.35, frug=9, sub=.2, chaos=.1, oq=.4, tilt=2200, souffle=.3, ouv=((0, .1), (.4, .5), (1, .1)), pousse=2.2), 1 - .3 * i) for i in range(2)]
        return suite(*m)
    if cri == "menace":
        return feule(b, b.u(1.3, 1.8), 500, 5200) + 0
    if cri == "douleur":
        return suite((0, b(.5, [(0, 60), (.3, 95), (1, 42)], amp=TOMBE, oq=.45, rug=.4, chaos=.4, souffle=.8, pousse=2, ouv=((0, .4), (.3, 1), (1, .2)))), (.08, feule(b, .5, 700, 6000), .45))
    if cri == "mort":
        return suite((0, b(1.8, [(0, 80), (.3, 58), (1, 20)], amp=MEURT, oq=.4, rug=.4, chaos=.3, souffle=.6, pousse=2)), (.5, feule(b, 1.8, 400, 3500), .35))
    return b(.55, [(0, 34), (.4, 52), (1, 30)], amp=ARC, oq=.42, chaos=.12, souffle=.3, ouv=.2, pousse=1.8)


def feule(b, d, bas, haut):
    """Souffle de reptile : la gorge s'ouvre, l'air passe en force, avec un râle au fond."""
    n = int(d * SR)
    r = b.r
    x = forme(r, n, [(bas * .6, -30), (bas, -8), (bas * 2.4, 0), (haut * .6, -4), (haut, -14), (haut * 1.8, -34)])
    x = balaye(x, courbe([(0, haut * .5), (.25, haut * 1.4), (1, haut * .45)], n), .8)
    e = courbe([(0, 0), (.12, .7), (.3, 1), (.75, .6), (1, 0)], n) * (1 + .16 * lent(r, n, 22)) * (1 + .1 * lent(r, n, 4))
    y = x * e
    k = b(d * .8, 31, amp=ARC, oq=.4, chaos=.3, souffle=.4, ouv=.2)
    return suite((0, y * .5), (.05, k, .22))[:n]


def varan(b, cri):
    if cri == "appel":
        return suite((0, feule(b, 1.5, 900, 7000)), (1.35, b(.5, [(0, 70), (.4, 105), (1, 55)], amp=ARC, oq=.45, chaos=.25, souffle=.6, rug=.4), .6))
    if cri == "menace":
        return feule(b, b.u(.9, 1.5), 1100, 8000)
    if cri == "douleur":
        return suite((0, feule(b, .45, 1300, 9000)), (0, b(.35, [(0, 240), (.3, 420), (1, 160)], amp=TOMBE, chaos=.5, souffle=.8, rug=.4, tilt=5000), .8))
    if cri == "mort":
        return suite((0, b(.8, [(0, 300), (.3, 180), (1, 70)], amp=MEURT, chaos=.4, souffle=.8)), (.25, feule(b, 1.9, 600, 4500), .6))
    return feule(b, .6, 800, 6000)


def dragon(b, cri):
    # Trois bêtes en une : un ventre d'orgue, un rugissement, une lame aiguë qui racle au-dessus.
    def crache(d, h, chaud=1., aigu=1., fin=.5):
        f = [(0, 58 * h), (.22, 112 * h), (.6, 98 * h), (1, 58 * h * fin)]
        a = FEU
        v = b(d, f, amp=a, rug=.6, frug=31, sub=.55, chaos=((0, .1), (.4, .32), (1, .2)), ouv=((0, .2), (.3, 1.2), (.7, .9), (1, .2)), pousse=2.2, souffle=.3)
        n = len(v)
        haut = b(d * .8, [(t, x * 7.1) for t, x in f], amp=((0, 0), (.2, .7), (.5, 1), (1, 0)), L=26, chaos=.38, rug=.5, frug=67, tilt=7000, ouv=((0, .4), (.4, 1.3), (1, .5)), pousse=1.6)
        bas = b(d, [(t, x * .5) for t, x in f], amp=a, L=120, rug=.3, frug=11, sub=.3, oq=.5, tilt=700, pousse=1.5)
        feu = balaye(pente(b.r, n, -1), courbe([(0, 400), (.4, 2600), (1, 500)], n), .7) * courbe(a, n) * (1 + .25 * lent(b.r, n, 18))
        return suite((0, v, 1.), (d * .07, haut, .30 * aigu), (0, bas, .7), (0, feu, .10 * chaud))
    if cri == "appel":
        return suite((0, crache(2.6, 1.1)), (2.55, b(1.2, [(0, 60), (1, 38)], amp=TOMBE, rug=.6, sub=.6, souffle=.5), .4))
    if cri == "menace":
        return suite((0, b(b.u(1.3, 1.7), [(0, 34), (.5, 44), (1, 32)], amp=((0, 0), (.3, .8), (.7, 1), (1, 0)), rug=.8, frug=19, sub=.6, souffle=.55, chaos=.2, ouv=((0, .1), (.7, .5), (1, .1)))), (.15, feule(b, 1.1, 700, 5000), .25))
    if cri == "douleur":
        return crache(.85, 2.0, .5, 1.6, .4)
    if cri == "mort":
        return suite((0, crache(2.7, 1.5, .7, 1.3, .22)), (2.7, b.souffle(1.5, ouv=.2), .25))
    return crache(.8, .9, .4, .25, .6)


# ---------------------------------------------------------------- oiseaux et ailes de peau

def aigle(b, cri):
    crie = lambda d, h=1., r=.3, c=.10: b(d, [(0, 1500 * h), (.08, 1950 * h), (.3, 1850 * h), (.7, 1500 * h), (1, 1080 * h)], amp=((0, 0), (.05, .9), (.35, 1), (.8, .7), (1, 0)), rug=r, frug=115, chaos=c,
                                          souffle=.3, tilt=9000, formants=[2900, 4300, 6400, 8800], large=6., ouv=((0, .5), (.2, .9), (1, .5)), derive=.012)
    if cri == "appel":
        return suite((0, crie(1.45)), (1.7, crie(1.0, .95), .55))
    if cri == "menace":
        return pouls(b, int(b.r.integers(4, 7)), .19, lambda i: crie(.14, 1.08, .4, .16))
    if cri == "douleur":
        return crie(.5, 1.25, .5, .35)
    if cri == "mort":
        return suite((0, crie(1.5, 1.15, .5, .28)), (1.35, crie(.5, .7, .6, .3), .35))
    return crie(.55, .9, .2, .06)


def corbeau(b, cri):
    croa = lambda d=.34, h=1., c=.22: b(d, [(0, 330 * h), (.25, 420 * h), (.7, 390 * h), (1, 280 * h)], amp=((0, 0), (.1, 1), (.7, .8), (1, 0)), rug=.6, frug=72, chaos=c, sub=.4, souffle=.45, tilt=6500,
                                        formants=[1150, 1750, 2900, 4300, 6200], large=2.2, ouv=((0, .3), (.4, .8), (1, .4)), pousse=1.6)
    if cri == "appel":
        return pouls(b, 3, .55, lambda i: croa(.38), gains=lambda u: 1 - .25 * u)
    if cri == "menace":
        return pouls(b, 4, .2, lambda i: croa(.15, 1.1, .35))
    if cri == "douleur":
        return croa(.45, 1.7, .5)
    if cri == "mort":
        return b(1.2, [(0, 620), (.2, 520), (.6, 300), (1, 120)], amp=MEURT, rug=.6, chaos=.35, sub=.5, souffle=.6, tilt=5000, formants=[1100, 1700, 2900, 4300], large=2.4)
    # « Tok » creux du bec et de la gorge.
    return pouls(b, 2, .3, lambda i: croa(.2, .7, .1))


def vautour(b, cri):
    rale = lambda d, h=1., c=.4: b(d, [(0, 150 * h), (.3, 240 * h), (1, 120 * h)], amp=TOMBE, rug=.7, frug=48, chaos=c, sub=.5, souffle=1.1, tilt=7000, formants=[950, 1900, 3100, 4700, 6600], large=2.6, ouv=((0, .3), (.4, 1), (1, .3)))
    if cri == "appel":
        return suite((0, rale(1.1)), (1.2, rale(.7, .85), .6))
    if cri == "menace":
        return suite((0, feule(b, 1.0, 1300, 7000)), (.2, rale(.5, .8), .5))
    if cri == "douleur":
        return rale(.45, 2.4, .5)
    if cri == "mort":
        return suite((0, rale(1.3, 1.7, .5)), (.7, feule(b, 1.4, 900, 5000), .5))
    return rale(.4, .8, .3)


def effraie(b, cri):
    # Chuintement hurlé : du souffle d'abord, une voix brisée dedans.
    crisse = lambda d, h=1.: b(d, [(0, 1100 * h), (.2, 1750 * h), (.7, 1900 * h), (1, 1500 * h)], amp=((0, 0), (.15, .6), (.7, 1), (.95, .8), (1, 0)), rug=.7, frug=135, chaos=.5, sub=.3, souffle=1.3, tilt=12000,
                               formants=[2300, 3700, 5600, 8200], large=4., ouv=.7)
    if cri == "appel":
        return crisse(b.u(1.5, 2.0))
    if cri == "menace":
        return suite((0, feule(b, .9, 2200, 9000)), (.35, claque(b.r, 2600, .03), .7), (.52, claque(b.r, 2500, .03), .6))
    if cri == "douleur":
        return crisse(.5, 1.25)
    if cri == "mort":
        return b(1.5, [(0, 2100), (.3, 1600), (1, 500)], amp=MEURT, rug=.6, chaos=.45, souffle=1.2, tilt=9000, formants=[2200, 3600, 5500], large=4.)
    return crisse(.5, .85)


def roussette(b, cri):
    trille = lambda k, h=1., dt=.085: pouls(b, k, dt, lambda i: b(b.u(.045, .09), [(0, 2600 * h), (.3, 3900 * h), (1, 2300 * h)], amp=TOMBE, chaos=.35, rug=.5, frug=150, souffle=.4, tilt=14000, formants=[3600, 5800, 8600], large=5.))
    if cri == "appel":
        return suite((0, trille(5)), (.65, trille(6, 1.12), .8), (1.45, trille(3, .9), .5))
    if cri == "menace":
        return trille(int(b.r.integers(5, 9)), .85, .06)
    if cri == "douleur":
        return b(.3, [(0, 3200), (.3, 5200), (1, 3000)], amp=TOMBE, chaos=.4, rug=.4, frug=160, tilt=14000, formants=[4200, 6500, 9000], large=5.)
    if cri == "mort":
        return suite((0, b(.8, [(0, 4600), (.4, 3200), (1, 1300)], amp=MEURT, chaos=.4, rug=.4, souffle=.6, tilt=12000, formants=[3800, 6200], large=5.)), (.75, trille(3, .6, .16), .3))
    return trille(3, .95)


# ---------------------------------------------------------------- la mer

def orque(b, cri):
    # Appel pulsé : quelques centaines d'impulsions par seconde ; l'oreille y entend une hauteur, et un grain.
    pulse = lambda d, f, a=ARC: b(d, f, amp=a, oq=.35, tilt=16000, souffle=.05, formants=[1500, 3400, 5600, 8400], large=3., ouv=((0, .2), (.4, 1), (1, .5)), derive=.008)
    if cri == "appel":
        h = b.u(.9, 1.1)
        m = suite((0, pulse(1.0, [(0, 520 * h), (.12, 760 * h), (.6, 820 * h), (.8, 1250 * h), (1, 1150 * h)])), (.25, siffle(b.r, .8, [(0, 4300 * h), (.6, 5200 * h), (1, 6400 * h)], air=.1), .10))
        return suite((0, m), (1.35, pulse(.8, [(0, 700 * h), (.5, 640 * h), (1, 420 * h)]), .55), (2.2, clics(b.r, .8, 18, 42), .3))
    if cri == "menace":
        return clics(b.r, b.u(.8, 1.2), 25, 170)
    if cri == "douleur":
        return pulse(.55, [(0, 900), (.2, 1700), (1, 800)], TOMBE)
    if cri == "mort":
        return b(2.4, [(0, 980), (.25, 760), (.7, 330), (1, 110)], amp=MEURT, oq=.4, tilt=9000, formants=[900, 2100, 3900, 6000], large=2.6, sub=((0, 0), (1, .5)), chaos=.08)
    return pulse(.6, [(0, 640), (.5, 900), (1, 760)])


def clics(rng, d, r0, r1):
    """Train de clics qui se resserre."""
    n = int(d * SR)
    y = np.zeros(n)
    t = 0.
    while t < d - .02:
        k = int(.006 * SR)
        c = np.sin(2 * np.pi * rng.uniform(2600, 3400) * np.arange(k) / SR) * expo(k, .0009) + .5 * np.sin(2 * np.pi * 7100 * np.arange(k) / SR) * expo(k, .0005)
        pose(y, c, t * SR, rng.uniform(.7, 1) * np.sin(np.pi * min(1, t / d * .9 + .08)))
        t += 1 / (r0 * (r1 / r0) ** (t / d)) * rng.uniform(.93, 1.07)
    return y


def abysse(b, cri):
    # Ceux qui n'ont pas de voix (requin, raie, poulpe, murène) : coups de ventre, masse d'eau chassée, dents.
    def coup(h=1., t=.16):
        n = int(.6 * SR)
        s = np.arange(n) / SR
        ph = 2 * np.pi * (52 * h * s + 60 * h * .05 * (1 - np.exp(-s / .05)))
        x = (np.sin(ph) + .5 * np.sin(2 * ph + .4) + .3 * np.sin(3 * ph) + .2 * np.sin(5 * ph)) * np.exp(-s / t) * attaque(n, .008)
        return x + .8 * passe(blanc(b.r, n), 90, 900) * np.exp(-s / (t * .4)) * attaque(n, .01)
    if cri == "appel":
        return suite((0, pouls(b, 4, .55, lambda i: coup(1 + .05 * i, .2))), (.2, plainte(b, 2.4, [(0, 74), (.4, 112), (.7, 98), (1, 61)]), .5))
    if cri == "menace":
        return suite((0, pouls(b, 3, .21, lambda i: coup(1.2, .1))), (.6, claque(b.r, 620, .09), .5))
    if cri == "douleur":
        return suite((0, coup(1.8, .1)), (.03, plainte(b, .6, [(0, 210), (.2, 330), (1, 120)]), .8), (.1, bulles(b.r, .5, 260, 900, 40), .35))
    if cri == "mort":
        return suite((0, plainte(b, 2.6, [(0, 190), (.3, 130), (1, 42)])), (.3, bulles(b.r, 2.2, 150, 700, 14), .3), (2.0, coup(.8, .3), .5))
    return pouls(b, 2, .4, lambda i: coup(1.1, .15))


def plainte(b, d, f):
    """Chant de grand fond : lent, sombre, à peine rugueux."""
    return b(d, f, amp=ARC, oq=.7, tilt=1600, souffle=.12, sub=.25, rug=.25, frug=13, L=90, ouv=.2, vib=(3.1, .012))


def phoque(b, cri):
    # Chanteurs marins à poumons (phoque, tortue, narval) et repli des bêtes de l'eau : longue plainte modulée.
    if cri == "appel":
        return suite((0, b(b.u(2.4, 3.0), [(0, 180), (.2, 260), (.45, 235), (.7, 330), (1, 150)], amp=ARC, oq=.8, tilt=1500, souffle=.1, vib=(4.5, .02), ouv=((0, .1), (.5, .5), (1, .1)))), (2.3, bulles(b.r, .7, 200, 700, 12), .2))
    if cri == "menace":
        return b(.9, [(0, 95), (.4, 140), (1, 80)], rug=.6, frug=34, chaos=.3, sub=.4, souffle=.6, ouv=((0, .3), (.4, 1), (1, .3)))
    if cri == "douleur":
        return b(.6, [(0, 360), (.2, 620), (1, 280)], amp=TOMBE, chaos=.3, rug=.3, ouv=((0, .4), (.3, 1.1), (1, .3)))
    if cri == "mort":
        return b(2.2, [(0, 420), (.25, 360), (.7, 170), (1, 75)], amp=MEURT, chaos=.12, sub=((0, .1), (1, .5)), ouv=((0, .8), (1, .1)))
    return b(.8, [(0, 210), (.5, 280), (1, 190)], amp=ARC, oq=.8, tilt=1300, ouv=.2, vib=(5, .015))


# ---------------------------------------------------------------- ceux que ce monde n'a pas faits

FAUX = np.array([1, 2.13, 3.41, 4.87, 6.52, 8.29, 10.4, 12.6])        # partiels étirés : aucune corde, aucune gorge d'ici ne donne cela


def lame(b, d, f, amp=ARC, raye=0., gl=1.):
    """Deux séries de partiels faux, à un cheveu l'une de l'autre : le son bat, tourne, et ne se pose jamais sur une note."""
    n = int(d * SR)
    f = courbe(f, n, .05) * (1 + .006 * lent(b.r, n, 7))
    ph = 2 * np.pi * np.cumsum(f) / SR
    e = courbe(amp, n)
    y = np.zeros(n)
    for i, r in enumerate(FAUX):
        # Chaque partiel vit sa vie : ils n'entrent pas ensemble, comme si la bête avait plusieurs gorges.
        g = np.clip(.55 + .6 * lent(b.r, n, 2.2), 0, 1.6) / (i + 1) ** 1.05 * gl ** i
        # Hauteur qui tremble, chacun pour soi, et du souffle collé au partiel : de la chair, pas un oscillateur.
        tr = np.cumsum(lent(b.r, n, 38) * .011 + lent(b.r, n, 170) * .012) * 2 * np.pi / SR * f.mean() * r
        gr = np.clip(1 + .55 * lent(b.r, n, 90 + 25 * i), 0, 3)
        y += g * gr * (np.sin(ph * r + tr + b.u(0, 6)) + .8 * np.sin(ph * r * (1.0095 + .002 * i) - .7 * tr + b.u(0, 6)))
        y += 2.2 * g * balaye(blanc(b.r, n), f * r, 22, "bande") * gr
    if raye:
        # Membrane qui racle : des impulsions très inégales ouvrent et ferment le son.
        t = courbe([(0, 23), (.5, 41), (1, 17)], n) * (1 + .22 * lent(b.r, n, 12))
        y *= 1 - raye + raye * 1.8 * np.clip(np.sin(2 * np.pi * np.cumsum(t) / SR), 0, 1) ** 3
    # Un long crâne vide autour : deux creux qui ne bougent pas.
    y = y * .45 + .8 * balaye(y, 870, 2.2, "bande") + .6 * balaye(y, 2350, 3, "bande")
    return y * e


def clics(b, dts, f=1500., creux=1.):
    """Des plaques qui s'entrechoquent au fond d'un crâne long : sec, puis une résonance creuse, toujours la même."""
    m, t = [], 0.
    n = int(.09 * SR)
    for i, dt in enumerate(dts):
        h = b.u(.97, 1.03) * (1.18 if i % 3 == 1 else 1)
        x = modes(b.r, n, [f * h, f * 1.83 * h, f * 3.37 * h, 415, 690], [.0035, .0022, .0014, .012, .008], [1, .7, .45, .55 * creux, .4 * creux]) + .5 * passe(blanc(b.r, n), 2500, 11000, 1) * expo(n, .0007)
        m.append((t, x, b.u(.55, 1)))
        t += dt * b.u(.93, 1.07)
    return suite(*m)


def rebours(b, d, bas=700, haut=2900):
    """Souffle avalé : il enfle et se coupe net, à l'envers d'un souffle de bête."""
    n = int(d * SR)
    e = np.linspace(0, 1, n) ** 2.6
    e[-int(.012 * SR):] *= np.linspace(1, 0, int(.012 * SR))
    x = blanc(b.r, n)
    f = courbe([(0, bas), (.7, (bas + haut) / 2.4), (1, haut)], n)
    return (balaye(x, f, 5, "bande") + .7 * balaye(x, f * 1.62, 7, "bande") + .3 * passe(x, 300, 6000, 1)) * e


def coureur(b, cri):
    # Deux choses à la fois, jamais accordées : un crâne qui claque, une gorge qui sonne faux. Entre les deux, l'air entre au lieu de sortir.
    if cri == "appel":
        k = int(b.r.integers(5, 9))
        c = clics(b, np.linspace(.30, .055, k), 1350)
        t = len(c) / SR - .05
        h = b.u(150, 185)
        d = b.u(1.9, 2.5)
        return suite((0, c, .55), (t, rebours(b, .45), .45), (t + .47, lame(b, d, [(0, h), (.3, h * 1.06), (.32, h * 1.5), (.7, h * 1.42), (1, h * 1.19)], ((0, 0), (.06, .9), (.3, .7), (.4, 1), (.8, .6), (1, 0)), raye=.25), 1),
                     (t + .47 + d * .8, clics(b, (.12, .12, .5), 1350), .4))
    if cri == "menace":
        n = int(b.r.integers(12, 18))
        # Un crépitement régulier comme une machine, qui se resserre ; dessous, un grondement faux.
        return suite((0, clics(b, np.geomspace(.11, .036, n), 1150, 1.3), .8), (.15, lame(b, 1.15, [(0, 61), (.6, 66), (1, 58)], ((0, 0), (.4, .7), (.85, 1), (1, 0)), raye=.8, gl=1.12), .75), (.75, rebours(b, .5, 500, 3800), .5))
    if cri == "douleur":
        h = b.u(560, 700)
        return suite((0, clics(b, (.03,), 1900), .8), (.015, lame(b, .55, [(0, h * .7), (.08, h * 1.35), (.5, h * 1.28), (.52, h * .9), (1, h * .84)], TOMBE, raye=.45, gl=1.1), 1), (.02, passe(blanc(b.r, int(.3 * SR)), 1500, 9000) * expo(int(.3 * SR), .06), .25))
    if cri == "mort":
        h = b.u(330, 390)
        # Les gorges se taisent l'une après l'autre ; restent les plaques, qui claquent encore un moment, toutes seules.
        return suite((0, lame(b, 2.1, [(0, h), (.15, h * 1.2), (.5, h * .62), (1, h * .21)], MEURT, raye=.5), 1), (1.7, rebours(b, .7, 400, 1500), .35), (2.45, clics(b, (.09, .16, .34, .7, .1), 1050, 1.6), .5))
    k = int(b.r.integers(2, 5))
    return suite((0, clics(b, [.09] * k, 1350), .7), (.09 * k + .08, lame(b, .5, [(0, 210), (.5, 236), (1, 224)], ARC), .5))


def jet(b, d=.7, force=1.):
    """Siphon : l'eau chassée d'un coup par un trou étroit, puis qui bave."""
    n = int(d * SR)
    f = courbe([(0, 350), (.12, 1900 * force), (.45, 1100), (1, 380)], n)
    x = (balaye(pente(b.r, n, -.6), f, 1.8, "bande") + .5 * balaye(pente(b.r, n, -.6), f * 2.2, 2, "bande")) * courbe([(0, 0), (.08, 1), (.35, .6), (1, 0)], n) * (1 + .25 * lent(b.r, n, 40))
    return suite((0, passe(x, None, 2600, 1)), (.05, bulles(b.r, d * .8, 220, 1100, 22), .10))


def plaques(b, dts, f=215., poids=1., gains=None):
    """Des tuiles de pierre qui retombent l'une sur l'autre : un choc mat, une résonance d'os épais, jamais deux fois la même tuile."""
    m, t, n = [], 0., int(.26 * SR)
    for i, dt in enumerate(dts):
        h = b.u(.80, 1.26)
        x = modes(b.r, n, [f * h, f * 1.62 * h, f * 2.71 * h, f * 4.9 * h, f * 8.3 * h], [.050, .034, .020, .010, .005], [1, .8, .6, .42, .28], desaccord=.05)
        x += .80 * passe(blanc(b.r, n), 300, 5200) * expo(n, .0050) + .30 * passe(blanc(b.r, n), 900, 5200) * expo(n, .030) * poids
        m.append((t, x / np.abs(x).max(), b.u(.6, 1) * (gains(i / max(1, len(dts) - 1)) if gains else 1)))
        t += dt * b.u(.84, 1.16)
    return suite(*m)


def blinde(b, cri):
    # Une masse creuse sous des tuiles : la voix vient de très bas, presque un éboulement ; ce sont les plaques qui parlent au-dessus.
    def fond(d, f0, **k):
        q = dict(amp=((0, 0), (.25, .8), (.6, 1), (1, 0)), oq=.42, rug=.55, frug=13, sub=.55, chaos=.16, souffle=.30, tilt=1500, ouv=((0, .05), (.5, .35), (1, .05)), pousse=2.)
        x = b(d, f0, **{**q, **k})
        x = x + .5 * passe(x, 90, 420)
        return x / np.abs(x).max()
    if cri == "appel":
        d = b.u(1.5, 1.9)
        onde = plaques(b, np.geomspace(.16, .055, int(b.r.integers(9, 13))), 190, gains=lambda t: .45 + .55 * np.sin(np.pi * min(1, t * 1.1)))
        return suite((0, fond(d, [(0, 27), (.35, 43), (.7, 39), (1, 23)]), .75), (d * .72, onde, .95), (d * .72 + len(onde) / SR + .10, plaques(b, (.3,), 120, 1.6), 1.), (d * .85, fond(.9, [(0, 31), (1, 21)]), .4))
    if cri == "menace":
        # La carapace se dresse : un frisson de tuiles qui court de la nuque à la queue, puis claque.
        n = int(b.r.integers(13, 18))
        r = plaques(b, np.geomspace(.105, .040, n), 235, gains=lambda t: .35 + .65 * t)
        return suite((0, fond(len(r) / SR + .35, [(0, 29), (.6, 41), (1, 34)], rug=.8, chaos=.24), .5), (.10, r, 1.), (.10 + len(r) / SR - .16, plaques(b, (.05, .3), 135, 1.5), 1.))
    if cri == "douleur":
        return suite((0, plaques(b, (.028, .05, .2), 170, 1.5), .85), (.02, b(.55, [(0, 74), (.22, 128), (.6, 92), (1, 44)], amp=TOMBE, rug=.6, frug=36, sub=.55, chaos=.42, souffle=.45, oq=.45, pousse=2., ouv=((0, .3), (.25, .9), (1, .1))), 1.))
    if cri == "mort":
        # Les tuiles retombent une à une, de plus en plus tard.
        return suite((0, fond(1.9, [(0, 78), (.25, 56), (.7, 32), (1, 17)], amp=MEURT, chaos=.32), .7), (.45, plaques(b, np.geomspace(.07, .46, 8), 175, 1.2, gains=lambda t: 1 - .55 * t), 1.))
    return suite((0, fond(.5, [(0, 32), (.4, 49), (1, 27)], amp=ARC), .8), (.34, plaques(b, (.09, .13, .1)[:int(b.r.integers(2, 4))], 225), .8))


def poulpe(b, cri):
    # Pas de poumon, pas de gorge : un sac de muscle, un siphon, un bec. On entend de l'eau forcée, de la peau, et de la corne.
    def bec(k, dt, f=880):
        n = int(.06 * SR)
        return pouls(b, k, dt, lambda i: modes(b.r, n, [f, f * 1.9, f * 3.1], [.006, .003, .002], [1, .6, .35], desaccord=.05) + .35 * passe(blanc(b.r, n), 1200, 6000) * expo(n, .002))

    def sac(d, f):
        """Le manteau se gonfle ou se vide : une peau mouillée qui vibre en s'ouvrant."""
        n = int(d * SR)
        g = courbe(f, n) * (1 + .2 * lent(b.r, n, 9))
        p = np.clip(np.sin(2 * np.pi * np.cumsum(g) / SR), 0, 1) ** 5 * (1 + .6 * lent(b.r, n, 30))
        return passe((balaye(p, 330 + 90 * lent(b.r, n, 5), 5, "bande") + .8 * balaye(p, 780 + 160 * lent(b.r, n, 6), 6, "bande") + .3 * passe(blanc(b.r, n), 300, 1800, 1) * p) * courbe([(0, 0), (.2, 1), (.7, .6), (1, 0)], n), None, 1500, 1)
    if cri == "appel":
        return suite((0, sac(.9, [(0, 24), (.6, 48), (1, 30)]), .8), (.75, jet(b, .8), .9), (1.5, sac(.6, [(0, 34), (1, 17)]), .5))
    if cri == "menace":
        return suite((0, sac(.7, [(0, 30), (1, 74)]), .8), (.5, jet(b, .5, 1.5), 1), (.85, bec(3, .11), .8))
    if cri == "douleur":
        return suite((0, jet(b, .45, 1.9), 1), (.02, sac(.4, [(0, 130), (1, 46)]), .9), (.25, bec(1, .1, 1100), .5))
    if cri == "mort":
        return suite((0, jet(b, .7, 1.4), .8), (.3, sac(2.0, [(0, 70), (.4, 32), (1, 7)]), 1), (.8, bulles(b.r, 1.8, 140, 600, 13), .3))
    return suite((0, sac(.45, [(0, 28), (1, 40)]), .8), (.35, bec(2, .16), .45))


# Famille : (façon, longueur du conduit vocal en cm, réglages communs)
FAMILLES = dict(
    lion=(lion, 40, {}), ours=(ours, 36, {}), loup=(loup, 23, {}), cerf=(cerf, 52, {}), bison=(bison, 58, {}), bouquetin=(bouquetin, 24, {}), poney=(poney, 46, {}),
    dromadaire=(dromadaire, 54, {}), sanglier=(sanglier, 34, {}), rhinoceros=(rhinoceros, 66, {}), gorille=(gorille, 25, {}), chimpanze=(chimpanze, 18, {}),
    crocodile=(crocodile, 48, {}), varan=(varan, 24, {}), dragon=(dragon, 74, {}), aigle=(aigle, 10, {}), corbeau=(corbeau, 13, {}), vautour=(vautour, 16, {}),
    effraie=(effraie, 10, {}), roussette=(roussette, 7, {}), orque=(orque, 20, {}), abysse=(abysse, 70, {}), phoque=(phoque, 30, {}), coureur=(coureur, 30, {}), blinde=(blinde, 82, {}), poulpe=(poulpe, 30, {}),
)
GRAVES = {"blinde", "lion", "ours", "bison", "rhinoceros", "gorille", "crocodile", "abysse", "dragon", "dromadaire", "phoque", "sanglier", "loup", "cerf", "chimpanze", "bouquetin", "corbeau"}      # rien d'utile au-dessus de 11 kHz
LARGE_BANDE = {"aigle", "effraie", "roussette", "orque", "vautour", "varan", "coureur"}


def cri(famille, genre, i):
    f, L, k = FAMILLES[famille]
    b = Bete(famille, alea(f"voix {famille} {genre} {i}"), L, **k)
    x = f(b, genre)
    # Dehors, un cri laisse toujours une trace : plus longue pour ce qui porte loin.
    x = espace(x, b.r, *((.55, .16) if genre in ("appel", "mort") else (.22, .10)))
    return bords(taille_queue(niveau(x, NIVEAU[genre], -3 if famille == "poulpe" else -1.5)), .003, .04)


def tout(seulement=None):
    for fam in FAMILLES:
        if seulement and fam not in seulement:
            continue
        for genre, n in N.items():
            for i in range(n):
                yield f"voix/{fam}_{genre}_{i + 1}", cri(fam, genre, i), dict(q=0 if fam not in LARGE_BANDE else 1, sr=24000 if fam in GRAVES else 32000)
