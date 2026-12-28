"""
Musique : peu de notes, beaucoup de vide. Des fragments que le jeu assemble (game/src/Son/Musique.cs) et n'enchaîne jamais.

Tout est accordé sur le même ré grave et le même mode (ré, mi bémol, fa, sol, la bémol, si bémol, do) : n'importe quels fragments
peuvent se superposer. Seule la découverte d'un lieu s'offre une quinte juste. Quatre matières : une corde frottée trop lentement, un os percé dans lequel on souffle, du métal effleuré,
et une peau très détendue. Aucune mélodie ne se conclut.
"""
from noyau import *

RE = 36.708


def note(k):
    """Demi-tons au-dessus du ré 1."""
    return RE * 2 ** (k / 12)


def corde(rng, f, d, amp=((0, 0), (.3, 1), (.7, .8), (1, 0)), brille=1., glisse=None, serre=0., voix_=2):
    """Corde grave frottée : l'archet accroche mal, la hauteur ne tient pas tout à fait, le souffle du crin reste."""
    n = int(d * SR)
    e = courbe(amp, n)
    y = np.zeros(n)
    for v in range(voix_):
        g = f * (1 + rng.uniform(-.0035, .0035)) * (1 + .0022 * lent(rng, n, 2.5) + .0012 * lent(rng, n, 11))
        if glisse:
            g = g * 2 ** (courbe(glisse, n, .08) / 12)
        ph = 2 * np.pi * np.cumsum(g) / SR + rng.uniform(0, 6)
        pression = np.clip(.65 + .22 * lent(rng, n, .8) + .10 * lent(rng, n, 6), .15, 1.4)
        kmax = int(min(26, 3600 / f))
        for k in range(1, kmax + 1):
            # Plus l'archet appuie, plus les partiels hauts sortent.
            a = 1 / k ** 1.05 * np.exp(-k * f / (900 * brille) * (1.6 - pression)) * (1 + .25 * np.sin(k * 1.9 + v))
            y += a * np.sin(k * ph + .3 * k * k * .02) / voix_
        if serre:
            # Archet près du chevalet : ça racle.
            y += serre * balaye(blanc(rng, n), g * 9, 9, "bande") * pression ** 3
    y += .05 * balaye(blanc(rng, n), 1500 * brille, .8, "bande") * np.clip(.6 + .5 * lent(rng, n, 14), 0, 2)
    y = y * .5 + .5 * balaye(y, 290, 1.6, "bande") + .35 * balaye(y, 520, 2, "bande") + .15 * balaye(y, 1150, 2, "bande")
    return y * e


def flute(rng, f, d, amp=((0, 0), (.12, .8), (.4, 1), (.8, .7), (1, 0)), casse=0.):
    """Os percé : presque que du souffle, et la note au milieu, qui met du temps à prendre."""
    n = int(d * SR)
    e = courbe(amp, n)
    prise = courbe([(0, -.9), (.07, -.25), (.16, 0), (.85, -.05), (1, -.7)], n)
    g = f * 2 ** (prise / 12) * (1 + .0035 * lent(rng, n, 3) + .004 * np.clip(np.linspace(-1, 1.4, n), 0, 1) * np.sin(2 * np.pi * 4.3 * np.arange(n) / SR + rng.uniform(0, 6)))
    ph = 2 * np.pi * np.cumsum(g) / SR
    s = np.clip(.8 + .25 * lent(rng, n, 5), .2, 1.6)
    y = np.sin(ph) + .16 * np.sin(2 * ph + .4) + .07 * np.sin(3 * ph)
    y += casse * np.clip(lent(rng, n, 1.3) - .4, 0, 1) * np.sin(ph * 1.498)
    b = blanc(rng, n)
    y = .55 * y + s * (2.6 * balaye(b, g, 30, "bande") + .9 * balaye(b, g * 2.01, 24, "bande") + .07 * passe(b, 400, 4200, 1))
    return y * e


def metal(rng, f, d, attaque_=.25):
    """Plaque de métal frôlée : partiels faux, très longs, qui battent."""
    n = int(d * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for r, g in ((1, 1), (1.503, .25), (2.76, .5), (4.07, .16), (5.41, .22), (7.9, .06)):
        for e in (-1, 1):
            y += .5 * g * np.sin(2 * np.pi * f * r * (1 + e * rng.uniform(.0006, .0016)) * t + rng.uniform(0, 6)) * np.exp(-t / (d * .30 / r ** .45))
    return y * attaque(n, attaque_) * courbe([(0, 1), (.8, 1), (1, 0)], n)


def tambour(rng, f=52., d=1.7, mou=1.):
    """Peau très détendue, frappée du plat : le son baisse et s'étale."""
    n = int(d * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for r, g, tau in ((1, 1, .42), (1.59, .5, .2), (2.14, .35, .14), (2.65, .25, .10), (3.5, .15, .06)):
        y += g * np.sin(2 * np.pi * f * r * (t + .055 * (1 - np.exp(-t / .05))) + rng.uniform(0, .5)) * np.exp(-t / (tau * mou))
    y += .55 * passe(blanc(rng, n), 60, 700) * np.exp(-t / .035) + .10 * passe(blanc(rng, n), 700, 2600) * np.exp(-t / .012)
    return y * attaque(n, .002)


def gorge(rng, f, d, amp=((0, 0), (.35, 1), (.7, .8), (1, 0))):
    """Une gorge immense, loin sous terre. On ne sait pas si c'est une voix."""
    return voix(rng, d, [(0, f * .985), (.4, f), (1, f * .97)], amp=amp, ouv=((0, .05), (.5, .35), (1, .05)), longueur=62, souffle=.25, sub=.45, rug=.2, frug=11, oq=.75, tilt=900)


def scene(d, *sons, taille=2.4, mouille=.55, sombre=1500, seche=.55, rng=None):
    """Place des sons mono (instant, son, gain, côté) dans une grande salle vide ; deux oreilles, deux réverbérations."""
    n = int(d * SR)
    y = np.zeros((2, n))
    for t, x, g, pan in sons:
        x = passe(x, 28)
        x = x / (np.sqrt((x ** 2).mean()) + 1e-9) * .1 * g
        a = (pan + 1) * np.pi / 4
        for c, k in ((0, np.cos(a)), (1, np.sin(a))):
            pose(y[c], x, t * SR, k)
    z = np.array([espace(y[c] * seche + .25 * y[1 - c], rng, taille, mouille, sombre, queue=taille * 1.5) for c in range(2)])
    m = z.shape[1]
    # La fin s'efface dans la salle, sans coupure.
    return z * courbe([(0, 1), (max(.1, (n / m) * .92), 1), (1, 0)], m)


LONG = ((0, 0), (.38, 1), (.62, .85), (1, 0))
VIENT = ((0, 0), (.7, 1), (.85, .7), (1, 0))


def nappe(rng, i):
    d = (24, 26, 23, 27)[i]
    a, b, c = ((0, 17, 24), (0, 13, 20), (0, 15, 22), (-2, 18, 25))[i]
    return scene(d, (0, corde(rng, note(a), d, LONG, .6), 1, -.2), (d * .12, corde(rng, note(a + 12), d * .8, LONG, .5), .55, .3), (d * .25, corde(rng, note(b), d * .62, VIENT, .55), .42, -.5), (d * .42, corde(rng, note(c), d * .5, LONG, .5), .28, .6),
                 (d * .3, gorge(rng, note(12), d * .45), .22, 0), rng=rng, taille=2.8)


# (matière, [(instant, demi-tons au-dessus du ré 1, durée, force)])
PHRASES = [
    ("flute", [(0, 41, 3.4, 1), (3.1, 39, 2.2, .7), (5.4, 36, 4.6, .9)]),
    ("corde", [(0, 24, 4.2, .9), (3.6, 25, 4.8, 1), (8.0, 22, 4.4, .7)]),
    ("metal", [(0, 36, 6, 1), (2.7, 42, 5, .5), (6.2, 37, 6, .7)]),
    ("flute", [(0, 36, 2.4, .8), (2.7, 37, 4.8, 1), (8.6, 34, 3.6, .6)]),
    ("corde", [(0, 27, 5.0, 1), (4.4, 24, 3.2, .7), (7.2, 18, 5.6, .9)]),
    ("flute", [(0, 44, 2.0, .6), (2.4, 42, 2.0, .7), (4.8, 41, 5.6, 1)]),
    ("metal", [(0, 41, 5, .8), (4.0, 36, 6, 1), (5.1, 46, 5, .3)]),
    ("corde", [(0, 29, 3.6, .7), (3.0, 30, 5.4, 1), (9.2, 24, 3.6, .6)]),
]


def joue(rng, matiere, f, d):
    if matiere == "flute":
        return flute(rng, f, d, casse=.25)
    if matiere == "metal":
        return metal(rng, f, d + 2)
    return corde(rng, f, d, brille=.9)


def phrase(rng, i):
    m, l = PHRASES[i]
    pan = rng.uniform(-.5, .5)
    s = [(t * rng.uniform(.96, 1.06), joue(rng, m, note(k), d), g, pan + rng.uniform(-.15, .15)) for t, k, d, g in l]
    # Quelqu'un tient une note dessous, à peine.
    s.append((2, corde(rng, note(l[-1][1] - 12), 9, VIENT, .5), .30, -pan))
    return scene(13, *s, rng=rng, taille=2.6, mouille=.6, sombre=1900)


def nuit(rng, i):
    """L'obscurité : un amas grave qui glisse d'un demi-ton sans qu'on l'entende bouger."""
    d = (18, 17, 19)[i]
    k = (12, 8, 10)[i]
    s = [(0, corde(rng, note(k), d, LONG, .55, glisse=((0, 0), (.4, 0), (.8, -1), (1, -1))), 1, -.4), (1.5, corde(rng, note(k + 1), d - 2, LONG, .5, glisse=((0, 0), (.5, 0), (.9, 1), (1, 1))), .8, .4),
         (d * .35, gorge(rng, note(k), d * .5), .6, 0), (d * .2, tambour(rng, 41, 2.4), .35, .1), (d * .72, tambour(rng, 38, 2.4), .28, -.2)]
    s.append((d * .45, (flute(rng, note((49, 44, 54)[i]), 4.5, casse=.8) if i != 1 else metal(rng, note(37), 7)), .20, .7 * (-1) ** i))
    return scene(d, *s, rng=rng, taille=3., mouille=.6, sombre=1100)


def lieu(rng, i):
    """On découvre quelque chose de plus vieux que tout le reste : l'espace s'ouvre d'un coup, puis se referme."""
    a, b, c = ((0, 19, 31), (3, 22, 34), (-2, 17, 32), (1, 20, 30))[i]
    s = [(0, metal(rng, note(b + 12), 9, .02), .8, -.5), (.12, metal(rng, note(c + 12), 9, .03), .55, .5), (0, tambour(rng, 44, 2.6, 1.4), .8, 0), (.2, corde(rng, note(a), 10, ((0, 0), (.15, 1), (.5, .7), (1, 0)), .8), 1, 0),
         (.5, corde(rng, note(b), 8.5, ((0, 0), (.25, 1), (.6, .6), (1, 0)), .7), .55, .4), (1.6, corde(rng, note(c), 7.5, ((0, 0), (.4, 1), (1, 0)), .7), .40, -.4), (3.4, flute(rng, note(c + 12), 4.2), .20, .2)]
    return scene(10, *s, rng=rng, taille=3.2, mouille=.7, sombre=2200)


def mort(rng, i):
    """Ça descend, et rien ne vient après."""
    k = (24, 20)[i]
    s = [(0, tambour(rng, 40, 2.8, 1.5), 1, 0), (.3, corde(rng, note(k), 7, ((0, 0), (.12, 1), (.6, .7), (1, 0)), .8, glisse=((0, 0), (.25, 0), (.55, -2), (1, -6))), .8, -.3), (.5, corde(rng, note(k + 1), 7.5, ((0, 0), (.2, .9), (1, 0)), .7, glisse=((0, 0), (.4, -1), (1, -8))), .6, .3),
         (4.5, corde(rng, note(0), 7.5, VIENT, .5), 1, 0), (5.8, flute(rng, note(36 + i), 4.8, casse=.6), .28, .3), (9.6, tambour(rng, 35, 2.8, 1.5), .6, 0)]
    return scene(12, *s, rng=rng, taille=3.4, mouille=.65, sombre=1000)


def titre(rng, i):
    """Écran titre : une planète, une bête à contre-jour. Trois phrases plus longues, la même question posée autrement."""
    l = ([(4, 24, 5, 1), (8.4, 25, 3.4, .8), (11.4, 29, 6.4, 1), (17.5, 27, 5, .7)], [(4, 29, 4.4, .8), (8, 30, 3.2, .7), (10.8, 24, 5.2, 1), (16, 18, 6, .8)], [(4.5, 22, 4, .8), (8, 24, 6, 1), (14.2, 25, 7.4, .9)])[i]
    s = [(0, corde(rng, note((0, -2, 0)[i]), 24, LONG, .6), 1, 0), (1, gorge(rng, note(12), 15), .32, -.2)]
    s += [(t, corde(rng, note(k), d, brille=1.), .75 * g, -.25) for t, k, d, g in l]
    s += [(t + .15, flute(rng, note(k + 12), d * .9, casse=.2), .22 * g, .45) for t, k, d, g in l[1:]]
    s += [(2.5, metal(rng, note(43 - i), 9), .22, .6), (13, metal(rng, note(37), 9), .22, -.6), (.2, tambour(rng, 39, 2.8, 1.5), .5, 0)]
    return scene(24, *s, rng=rng, taille=3.2, mouille=.6, sombre=1700)


# Le danger n'est pas un morceau : des coups, des tenues, des raclures que le jeu sème un à un, plus serrés quand la mort approche.

def coup(rng, i):
    y = tambour(rng, (50, 46, 55, 43, 61, 48)[i] * rng.uniform(.98, 1.02), 1.4, (1, 1.2, .8, 1.3, .6, .9)[i])
    if i in (2, 4):
        n = len(y)
        y += .4 * modes(rng, n, [310, 742, 1180], [.03, .02, .01], [1, .6, .3], desaccord=.05)      # du bois sur le bord
    return scene(1.4, (0, y, 1, rng.uniform(-.3, .3)), rng=rng, taille=1.1, mouille=.28, sombre=1200)


def tenue(rng, i):
    k = (0, 1, 0, 6, -2, 1)[i]
    d = (7.5, 6.5, 8, 6, 7, 7.5)[i]
    haut = ((0, 0), (.75, 1), (.88, .5), (1, 0)) if i % 2 else ((0, 0), (.12, 1), (.5, .5), (1, 0))
    return scene(d, (0, corde(rng, note(k), d, haut, 1.2, serre=.10), 1, -.3), (.1, corde(rng, note(k + 12), d, haut, 1.1, serre=.16, glisse=((0, 0), (.6, 0), (1, 1 if i % 2 else 0))), .6, .35), rng=rng, taille=1.5, mouille=.35)


def raclure(rng, i):
    """Aigus d'archet écrasé : un nerf qui se tend."""
    d = (4.5, 5, 4, 5.5, 4.5)[i]
    k = (48, 49, 54, 44, 51)[i]
    s = [(j * .05, corde(rng, note(k + j), d - .2, ((0, 0), (.65, .7), (.86, 1), (1, 0)), 3., serre=.9, glisse=((0, 0), (.5, .2), (1, 1.2 - .9 * j))), 1 - .25 * j, (-.6, .5, 0)[j]) for j in range(3)]
    return scene(d, *s, rng=rng, taille=1.6, mouille=.4, sombre=2800)


FRAGMENTS = [("nappe", 4, nappe, -27), ("phrase", 8, phrase, -26), ("nuit", 3, nuit, -26), ("lieu", 4, lieu, -22), ("mort", 2, mort, -21), ("titre", 3, titre, -22), ("coup", 6, coup, -22), ("tenue", 6, tenue, -26), ("raclure", 5, raclure, -29)]


def tout():
    for nom, k, f, l in FRAGMENTS:
        for i in range(k):
            x = f(alea(f"musique {nom} {i}"), i)
            m = int(.003 * SR)
            x[:, :m] *= np.linspace(0, 1, m)
            x[:, -int(.3 * SR):] *= np.linspace(1, 0, int(.3 * SR))
            yield f"musique/{nom}_{i + 1}", niveau(x, l, -3), dict(q=0, sr=24000)
