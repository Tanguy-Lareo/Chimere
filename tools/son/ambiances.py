"""
Ambiances : des nappes en boucle que le jeu superpose selon l'endroit, et des voix lointaines tirées au hasard autour de
la bête. Tout est périodique par construction (bruits de Fourier, filtres passés sur deux tours, événements repliés) :
la fin d'une boucle est déjà son début.
"""
from noyau import *
from voix import Bete, FAMILLES, claque, feule, siffle, pouls, ARC, TOMBE, MEURT, plainte, cri
from bruitages import gerbe, craque, lourd, modes


def onde(rng, n, a=1, b=9):
    """Variation lente, au hasard, qui se referme sur elle-même : somme de cycles entiers (écart type 1)."""
    t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    y = np.zeros(n)
    for k in range(a, b + 1):
        y += rng.standard_normal() / np.sqrt(k) * np.sin(k * t + rng.uniform(0, 6.283))
    return y / y.std()


def rafales(rng, n, d, force=1.):
    """Souffle du vent : longues accalmies, montées franches. De 0 à 1 environ."""
    y = .8 * onde(rng, n, 1, max(3, d // 7)) + .22 * onde(rng, n, max(2, d // 6), d // 2)
    return .12 + .88 / (1 + np.exp(-1.15 * force * y))


def tour2(f, *sons):
    """Applique un traitement sur deux tours de boucle et garde le second."""
    n = len(sons[0])
    return f(*[np.concatenate([s, s]) for s in sons])[n:2 * n]


def balaie(x, fc, q=.7, mode="bas"):
    n = len(x)
    fc, q = np.broadcast_to(fc, n), np.broadcast_to(q, n)
    return tour2(lambda a, f, r: balaye(a, f, r, mode), x, fc, q)


def stereo(rng, f, commun=.35):
    """Deux oreilles : un fond partagé, le reste propre à chacune."""
    c, g, d = f(rng), f(rng), f(rng)
    return np.array([commun * c + g, commun * c + d]) / (1 + commun)


def place(y, x, i, g, pan):
    """Pose un son mono à un endroit de l'image, replié en fin de boucle."""
    for c, k in ((0, np.cos((pan + 1) * np.pi / 4)), (1, np.sin((pan + 1) * np.pi / 4))):
        pose(y[c], x, i, g * k, tour=True)


def loin(rng, x, dist=.7, queue=1.6):
    """Éloigne un son : les aigus se perdent, l'écho reste."""
    x = passe(x, 60, 5200 * (1 - dist) + 500, 1)
    return espace(x, rng, queue * .4, .22 + .42 * dist, 1300, queue=queue * 1.3)


# ---------------------------------------------------------------- vents

def vent(rng, d, bas=(120, 520), haut=(500, 1600), siffle_=0., f_sifflet=(420, 900), air=.25):
    n = d * SR
    r = rafales(rng, n, d)

    def cote(rng):
        r2 = np.clip(r + .10 * onde(rng, n, 3, d), 0, 1.3)
        g = balaie(pente(rng, n, -1.5, 30), bas[0] + (bas[1] - bas[0]) * r2, .8) * (.25 + .9 * r2)
        m = balaie(pente(rng, n, -.8, 60), haut[0] + (haut[1] - haut[0]) * r2, .9, "bande") * r2 ** 1.6 * .8
        y = g + m + air * passe(pente(rng, n, -.6, 200), 1500, None, 1) * r2 ** 2.2 * .35
        if siffle_:
            for k in range(3):
                # Le vent accroche une arête : la hauteur suit sa force.
                f = f_sifflet[0] * (f_sifflet[1] / f_sifflet[0]) ** np.clip(r2 * .8 + .12 * onde(rng, n, 2, d // 2), 0, 1.2) * (1 + .5 * k)
                y += siffle_ * .55 ** k * balaie(pente(rng, n, -.3, 100), f, 26, "bande") * np.clip(r2 - .35, 0, 1) ** 1.5 * 9
        return y
    return stereo(rng, cote), r


def vent_plaine(rng):
    return vent(rng, 31)[0]


def vent_herbes(rng):
    # Herbes sèches et roseaux : un frisson qui court.
    d = 27
    n = d * SR
    y = np.zeros((2, n))
    r = rafales(rng, n, d, 1.3)
    for c in range(2):
        r2 = np.clip(np.roll(r, int(c * .35 * SR)) + .08 * onde(rng, n, 4, 40), 0, 1.2)
        y[c] = tourne(forme(rng, n, [(500, -30), (1200, -8), (2400, 0), (4200, -6), (7000, -18), (10000, -40)]) * (.06 + r2 ** 2.4) * (1 + .35 * onde(rng, n, d * 5, d * 14)), 500)
        y[c] += .35 * grains(rng, n, 26 + 340 * r2 ** 3, 1300, 5200, (.001, .005), tour=True)
    return y


def vent_feuilles(rng):
    d = 29
    n = d * SR
    y, r = vent(rng, d, (110, 380), (350, 900), air=.05)
    for c in range(2):
        r2 = np.clip(np.roll(r, int(c * .5 * SR)) + .1 * onde(rng, n, 4, 30), 0, 1.2)
        y[c] = .7 * y[c] + .55 * forme(rng, n, [(250, -26), (700, -5), (1500, 0), (3000, -7), (6000, -22), (9000, -42)]) * (.10 + r2 ** 2) * (1 + .4 * onde(rng, n, d * 4, d * 11))
    m = [branche(rng) for _ in range(3)]
    for x in m:
        place(y, x, rng.random() * n, .10, rng.uniform(-1, 1))
    return y


def vent_sable(rng):
    d = 29
    n = d * SR
    y, r = vent(rng, d, (90, 420), (600, 2300), siffle_=.18, f_sifflet=(520, 1150), air=.5)
    for c in range(2):
        r2 = np.clip(r + .08 * onde(rng, n, 5, 40), 0, 1.2)
        y[c] += .55 * passe(forme(rng, n, [(900, -30), (2500, -6), (4500, 0), (7500, -8), (11000, -30)]), None, 8000, 1) * r2 ** 3 * (1 + .4 * onde(rng, n, d * 6, d * 20))
    return y


def vent_glace(rng):
    # Blizzard : presque une voix.
    return vent(rng, 33, (90, 460), (420, 1500), siffle_=.75, f_sifflet=(290, 720), air=.35)[0]


def altitude(rng):
    # Très haut : l'air est mince, fort, sans rien pour l'arrêter.
    return vent(rng, 23, (160, 700), (500, 1300), siffle_=.30, f_sifflet=(210, 430), air=.12)[0]


def vol(rng):
    """L'air relatif, pour la bête qui vole : plein, sans rafales. Le jeu le monte et l'ouvre avec la vitesse."""
    d = 11
    n = d * SR

    def cote(rng):
        t = 1 + .22 * onde(rng, n, d, d * 5)
        return balaie(pente(rng, n, -1.2, 35), 620 * t, .75) * t + .4 * balaie(pente(rng, n, -.4, 60), 1250 * t, 1.3, "bande") * t + .3 * passe(pente(rng, n, -1.5, 25), None, 130) * (1 + .5 * onde(rng, n, d * 4, d * 11))
    return stereo(rng, cote, .5)


# ---------------------------------------------------------------- vivant

def stridule(rng, n, f, cadence, rafale, bat, large=.02):
    """Insecte : porteuse aiguë, hachée par les dents de l'archet, par salves."""
    t = np.arange(n) / SR
    d = n / SR
    fc = f * (1 + large * .3 * onde(rng, n, 2, 20))
    y = np.sin(2 * np.pi * np.cumsum(fc) / SR) + .3 * np.sin(4 * np.pi * np.cumsum(fc) / SR + 1)
    k = round(cadence * d)
    dents = np.clip(np.sin(2 * np.pi * k * t / d + rng.uniform(0, 6)), 0, 1) ** .6
    e = dents
    if bat:
        s = np.sin(2 * np.pi * round(bat * d) * t / d + 1.5 * onde(rng, n, 2, 8))
        e = e * np.clip(s * 4 + rafale, 0, 1)
    return y * e * np.clip(.35 + .7 * onde(rng, n, 1, 6), 0, 1.6)      # chacun se tait la moitié du temps


def insectes_secs(rng):
    """Savane et désert : quelques scies lointaines dans la chaleur, sans chœur joyeux."""
    d = 26
    n = d * SR
    y = np.zeros((2, n))
    for f, cad, bat, g, pan in ((3900, 62, .55, .5, -.6), (4650, 88, 0, .22, .5), (3250, 44, 1.3, .35, .9), (5600, 120, .3, .16, -.9)):
        place(y, passe(stridule(rng, n, f, cad, .3, bat), 2000), 0, g, pan)
    for c in range(2):
        y[c] = tourne(y[c], None, 6500, 1) + .05 * forme(rng, n, [(2500, -20), (4200, 0), (6000, -14), (9000, -40)])
    return espace(y, rng, .5, .35, 3500, tour=True)


def insectes_nuit(rng):
    """Marais et jungle : nappe grave d'insectes, bourdons qui passent."""
    d = 28
    n = d * SR
    y = np.zeros((2, n))
    for f, cad, bat, g, pan in ((2350, 33, 1.7, .5, -.5), (2700, 41, .8, .4, .7), (1850, 24, .45, .35, .1), (3400, 70, 0, .14, -.9)):
        place(y, stridule(rng, n, f, cad, .2, bat, .012), 0, g, pan)
    for k in range(4):
        m = int(rng.uniform(2.2, 4) * SR)
        u = np.linspace(-1, 1, m)
        f = rng.uniform(105, 165) * (1 + .05 * lent(rng, m, 3)) * (1 - .06 * np.tanh(3 * u))
        b = signal.sawtooth(2 * np.pi * np.cumsum(f) / SR, .3) * np.exp(-(u * 2.4) ** 2)
        b = passe(b, 150, 1500, 1)
        p = rng.random() * n
        for c, s in ((0, -1), (1, 1)):
            pose(y[c], b * (.5 + .5 * s * np.tanh(2.5 * u) * rng.choice([-1, 1])), p, .35, tour=True)
    return espace(y, rng, .7, .5, 2200, tour=True)


def marais(rng):
    """Eau noire : clapot lent, bulles de vase, un bourdon presque imperceptible."""
    d = 32
    n = d * SR
    y = np.zeros((2, n))
    for c in range(2):
        e = np.clip(.3 + .8 * onde(rng, n, d // 6, d), 0, 3)
        y[c] = balaie(pente(rng, n, -.9, 80), 420 + 260 * e, 1.6, "bande") * (.06 + .13 * e)
    for _ in range(34):
        place(y, bulle(rng.uniform(150, 640), rng.uniform(.012, .035)), rng.random() * n, rng.uniform(.05, .3), rng.uniform(-1, 1))
    for _ in range(5):
        # Chapelet de gaz qui remonte.
        p, pan, f, t = rng.random() * n, rng.uniform(-.8, .8), rng.uniform(170, 300), 0
        for i in range(int(rng.integers(4, 11))):
            place(y, bulle(f * rng.uniform(.9, 1.3), rng.uniform(.015, .03)), p + t, .28 * rng.uniform(.4, 1), pan)
            t += rng.uniform(.05, .16) * SR
    for _ in range(9):
        place(y, goutte(rng), rng.random() * n, rng.uniform(.05, .18), rng.uniform(-1, 1))
    b = pente(rng, n, -2, 40)
    b = tourne(b, 55, 125) * (1 + .5 * onde(rng, n, 1, 5))
    y = espace(y, rng, .9, .55, 1800, tour=True)
    return y + .10 * b


def goutte(rng, f=None):
    f = f or rng.uniform(900, 2100)
    x = np.zeros(int(.12 * SR))
    pose(x, modes(rng, int(.01 * SR), [f * 2.7], [.0012], [1]), 0, .4)
    pose(x, bulle(f, rng.uniform(.006, .014), monte=.35), .009 * SR)
    return x


def champignons(rng):
    """Sous les grands chapeaux : l'air est clos, il goutte, quelque chose respire."""
    d = 34
    n = d * SR
    y = np.zeros((2, n))
    # Respiration : deux cavités qui s'emplissent et se vident.
    for c in range(2):
        for f, k in ((92, 5), (147, 4), (221, 7)):
            e = .5 + .5 * np.sin(2 * np.pi * k * np.arange(n) / n + rng.uniform(0, 6) + c * .5)
            y[c] += balaie(pente(rng, n, -.8, 40), f * (1 + .05 * onde(rng, n, 2, 9)), 9, "bande") * e ** 1.7 * .8
        y[c] += .10 * balaie(pente(rng, n, -.5, 100), 900 + 260 * onde(rng, n, 2, 8), 2.5, "bande")
    g = np.zeros((2, n))
    for _ in range(30):
        place(g, goutte(rng), rng.random() * n, rng.uniform(.1, .5), rng.uniform(-1, 1))
    for _ in range(12):
        # Lamelles qui se décollent : petits claquements mous.
        m = int(.05 * SR)
        place(g, modes(rng, m, [rng.uniform(300, 520), rng.uniform(700, 1100)], [.008, .005], [1, .5]), rng.random() * n, rng.uniform(.1, .3), rng.uniform(-1, 1))
    return y + espace(g, rng, 1.6, .5, 2400, tour=True)


def ressac(rng):
    """Vagues qui arrivent, roulent et se retirent dans les galets."""
    d = 36
    n = d * SR
    y = np.zeros((2, n))
    for k in range(6):
        p = (k + rng.uniform(-.22, .22)) / 6 * n
        m = int(rng.uniform(7, 9.5) * SR)
        pan, g = rng.uniform(-.6, .6), rng.uniform(.65, 1)
        for c in range(2):
            e = courbe([(0, 0), (.22, .18), (.34, 1), (.45, .6), (.7, .22), (1, 0)], m)
            f = courbe([(0, 260), (.26, 700), (.35, 3200), (.55, 2100), (1, 1100)], m)
            x = balaye(pente(rng, m, -1, 40), f, .65) * e
            x += .5 * passe(blanc(rng, m), 1800, 6500, 1) * courbe([(0, 0), (.36, 0), (.5, .16), (.75, .10), (1, 0)], m) * (1 + .4 * lent(rng, m, 30))   # écume
            x += .8 * passe(pente(rng, m, -2, 30), None, 140) * courbe([(0, 0), (.3, 1), (.45, .2), (1, 0)], m)
            pose(y[c], x, p + c * rng.uniform(-.1, .1) * SR, g * (1 + (.35 if c else -.35) * pan), tour=True)
    for c in range(2):
        y[c] += .13 * pente(rng, n, -1.6, 40) * (1 + .3 * onde(rng, n, 1, 8))
    return y


def sous_eau(rng):
    """Dessous : la masse, un grondement sans direction, des craquements lointains."""
    d = 33
    n = d * SR

    def cote(rng):
        return balaie(pente(rng, n, -1.8, 28), 210 + 70 * onde(rng, n, 2, 9), .8) + .22 * balaie(pente(rng, n, -.8, 80), 480 + 120 * onde(rng, n, 3, 14), 3, "bande") * np.clip(.5 + .5 * onde(rng, n, 2, 12), 0, 2)
    y = stereo(rng, cote, .8)
    g = np.zeros((2, n))
    for _ in range(9):
        p, pan, t = rng.random() * n, rng.uniform(-.8, .8), 0
        for i in range(int(rng.integers(3, 9))):
            place(g, bulle(rng.uniform(170, 700), rng.uniform(.01, .025)), p + t, rng.uniform(.05, .22), pan)
            t += rng.uniform(.03, .11) * SR
    # Crevettes, coquilles : une friture très lointaine.
    for c in range(2):
        g[c] += .05 * grains(rng, n, 14, 1500, 4200, (.0006, .002), tour=True)
    return y + espace(g, rng, 1.4, .8, 900, tour=True)


# ---------------------------------------------------------------- terres hostiles

def feu(rng):
    """Terres de feu : la terre gronde en continu, des braises claquent, le vent est brûlant."""
    d = 31
    n = d * SR

    def cote(rng):
        g = tourne(pente(rng, n, -2, 26), None, 95, 2) * (1 + .45 * onde(rng, n, 3, d * 2)) * 1.5
        return g + .28 * balaie(pente(rng, n, -1, 50), 330 + 90 * onde(rng, n, 2, 14), 1.2, "bande") * (1 + .4 * onde(rng, n, 2, 20))
    y = stereo(rng, cote, .7)
    for c in range(2):
        salves = np.clip(onde(rng, n, d, d * 4), 0, 3) ** 3
        y[c] += .75 * grains(rng, n, 3 + 16 * salves, 900, 5200, (.0008, .005), loi=2.6, tour=True)
    for _ in range(10):
        place(y, craque(rng), rng.random() * n, rng.uniform(.05, .25), rng.uniform(-1, 1))
    return y


def soufre(rng):
    """Fumerolles : sifflements de vapeur qui forcent et retombent, boue qui cloque."""
    d = 29
    n = d * SR
    y = np.zeros((2, n))
    for c in range(2):
        for f, q, k in ((2600, 1.4, 3), (4100, 2, 5), (1250, 2.2, 4)):
            e = np.clip(.45 + .5 * onde(rng, n, 1, k * 3), .04, 2)
            y[c] += balaie(pente(rng, n, -.4, 200), f * (.8 + .25 * e), q, "bande") * e ** 1.5 * .32 * (1 + .2 * onde(rng, n, d * 6, d * 15))
        y[c] += .5 * tourne(pente(rng, n, -2, 28), None, 110) * (1 + .4 * onde(rng, n, 2, 20))
    for _ in range(38):
        place(y, cloque(rng), rng.random() * n, rng.uniform(.12, .5), rng.uniform(-1, 1))
    return y


def cloque(rng, f=None):
    """Bulle de boue ou de lave : lente, épaisse, elle crève avec un « plop » sourd."""
    f = f or rng.uniform(85, 210)
    n = int(.28 * SR)
    t = np.arange(n) / SR
    x = np.sin(2 * np.pi * (f * t + f * 1.6 * t * t)) * np.exp(-t / .045) * attaque(n, .006)
    return x + .4 * passe(blanc(rng, n), 180, 900) * np.exp(-t / .02) * attaque(n, .003)


def verre(rng, f, d, rayonne=1.):
    """Cristal effleuré : partiels inharmoniques d'une lame, très peu amortis."""
    n = int(d * SR)
    y = np.zeros(n)
    t = np.arange(n) / SR
    for r, g in ((1, 1), (2.756, .45), (5.404, .20), (8.93, .08)):
        for e in (-1, 1):
            y += g * .5 * np.sin(2 * np.pi * f * r * (1 + e * .0011) * t + rng.uniform(0, 6)) * np.exp(-t / (d * .24 / r ** .55 * rayonne))
    return y * attaque(n, .004)


NOTES = np.array([1, 1.0667, 1.2, 1.3333, 1.4222, 1.6, 1.8, 2.])     # gamme sombre, seconde mineure et triton


def cristal(rng):
    """Forêt de cristal : un souffle froid et des lames qui se répondent, jamais une mélodie."""
    d = 37
    n = d * SR
    y = np.zeros((2, n))
    t = np.arange(n) / SR
    for c in range(2):
        y[c] = .28 * balaie(pente(rng, n, -.7, 80), 780 + 190 * onde(rng, n, 2, 9), 5, "bande") + .14 * balaie(pente(rng, n, 0, 300), 3300 + 500 * onde(rng, n, 2, 9), 9, "bande")
        for f, g in ((131, .10), (131 * 1.0667 * 2, .035), (131 * 3, .03)):
            k = round(f * d)
            y[c] += g * np.sin(2 * np.pi * k / d * t + rng.uniform(0, 6)) * np.clip(.5 + .5 * onde(rng, n, 1, 5), 0, 2)
    g = np.zeros((2, n))
    for _ in range(17):
        f = 524 * rng.choice(NOTES) * rng.choice([1, 1, 2, 2, 4]) * rng.uniform(.996, 1.004)
        place(g, verre(rng, f, rng.uniform(2, 4.5)), rng.random() * n, rng.uniform(.02, .12), rng.uniform(-1, 1))
    return y + espace(g, rng, 2.4, .9, 4500, tour=True)


def pluie(rng):
    """Terres foudroyées : pluie drue et froide sur la pierre."""
    d = 27
    n = d * SR
    y = np.zeros((2, n))
    for c in range(2):
        e = 1 + .22 * onde(rng, n, 2, 14)
        y[c] = forme(rng, n, [(150, -22), (500, -10), (1500, -3), (3500, 0), (6500, -6), (11000, -22), (15000, -40)]) * e * .55 + .30 * grains(rng, n, 420, 1500, 6500, (.0008, .004), loi=3, tour=True)
        y[c] += .5 * tourne(pente(rng, n, -2, 30), None, 160) * (1 + .5 * onde(rng, n, 2, 12))
    for _ in range(120):
        place(y, goutte(rng, rng.uniform(700, 1700)), rng.random() * n, rng.uniform(.03, .16), rng.uniform(-1, 1))
    return y


# Boucles attachées à un endroit (mono, 3D).

def lave(rng):
    d = 13
    n = d * SR
    y = tourne(pente(rng, n, -2, 30), None, 130) * (1 + .4 * onde(rng, n, 3, d * 3)) * .8
    y += .22 * balaie(pente(rng, n, -.6, 200), 1500 + 380 * onde(rng, n, 3, 20), .9, "bande") * (1 + .5 * onde(rng, n, 4, 40))
    for _ in range(30):
        pose(y, cloque(rng, rng.uniform(48, 120)), rng.random() * n, rng.uniform(.4, 1.3), tour=True)
    return y + .5 * grains(rng, n, 16, 900, 4500, (.0008, .004), loi=2.4, tour=True)


def geyser_gronde(rng):
    d = 9
    n = d * SR
    y = tourne(pente(rng, n, -2, 28), None, 120) * (1 + .5 * onde(rng, n, d * 2, d * 9)) * 1.2
    for _ in range(70):
        pose(y, cloque(rng, rng.uniform(70, 260)), rng.random() * n, rng.uniform(.2, .8), tour=True)
    return y


def geyser_jet(rng):
    d = 9
    n = d * SR
    y = forme(rng, n, [(40, -8), (120, -3), (400, -3), (1200, 0), (3000, -2), (6000, -9), (12000, -26)]) * (1 + .22 * onde(rng, n, d * 5, d * 16)) * (1 + .15 * onde(rng, n, 3, 20))
    return y + .8 * tourne(pente(rng, n, -2, 28), None, 100) * (1 + .4 * onde(rng, n, d * 3, d * 9)) + .5 * grains(rng, n, 500, 1200, 5000, (.001, .004), loi=2, tour=True)


# ---------------------------------------------------------------- ponctuels

def tonnerre(rng, pres):
    """La foudre est longue : chaque tronçon du canal arrive à son heure. De près, la déchirure d'abord."""
    d = rng.uniform(5.5, 7.5) if pres else rng.uniform(7, 10)
    n = int(d * SR)
    y = np.zeros(n)
    t = np.arange(n) / SR
    if pres:
        m = int(.42 * SR)
        dech = np.zeros(m)
        for _ in range(130):
            k = int(rng.uniform(.0015, .009) * SR)
            w = np.linspace(1, -1, k) * rng.choice([-1, 1])            # onde en N
            pose(dech, w, (rng.random() ** 1.5) * .36 * SR, rng.uniform(.2, 1) * (.4 + 1.2 * rng.random()))
        pose(y, passe(dech, 90, 9000, 1), 0, .5)
        pose(y, passe(blanc(rng, m), 900, 9000, 1) * courbe([(0, 0), (.1, .3), (.72, 1), (.8, .3), (1, 0)], m), 0, .5)
    # Roulement : des paquets d'ondes de plus en plus sourds.
    k = int(rng.integers(9, 15))
    for i in range(k):
        u = 0 if (i == 0 and pres) else rng.random() ** 1.35
        q = (.32 if pres else .05) + u * d * .72
        m = int(rng.uniform(.5, 1.7) * SR)
        fc = (1400 if pres else 330) * np.exp(-u * 2.4) + 85
        x = balaye(pente(rng, m, -1.5, 24), courbe([(0, fc), (.2, fc * .7), (1, 75)], m), .7) * courbe([(0, 0), (.07 if pres else .25, 1), (.4, .45), (1, 0)], m)
        pose(y, x, q * SR, (1.5 if i == 0 and pres else 1) * np.exp(-u * 1.6) * rng.uniform(.5, 1))
    y += .22 * passe(pente(rng, n, -2, 24), None, 110) * courbe([(0, 0), (.12, 1), (.5, .5), (1, 0)], n)
    y = np.tanh(y / np.abs(y).max() * 1.7)
    return espace(y, rng, 2.2, .35, 500, queue=2.5)


def bete(nom, rng):
    f, L, k = FAMILLES[nom]
    return Bete(nom, rng, L, **k)


def plainte_loin(rng):
    b = bete("loup", rng)
    h = rng.uniform(130, 210)
    return loin(rng, b(rng.uniform(2.6, 3.8), [(0, h * .8), (.25, h * 1.25), (.7, h * 1.1), (1, h * .6)], amp=ARC, oq=.8, tilt=1100, L=46, sub=.15, ouv=.25, vib=(3.5, .012)), .8, 2.4)


def corbeaux(rng):
    m, t = [], 0
    for i in range(int(rng.integers(2, 5))):
        x = cri("corbeau", "menace" if i % 2 else "reponse", int(rng.integers(0, 40)) + 100)
        m.append((t, signal.resample(x, int(len(x) * rng.uniform(.95, 1.2))), rng.uniform(.4, 1)))
        t += rng.uniform(.5, 1.1)
    return loin(rng, suite(*m), .55, 1.6)


def butor(rng):
    """Le butor : trois coups de corne dans la brume, à la limite du souffle."""
    m = []
    for i in range(3):
        n = int(.55 * SR)
        f = courbe([(0, 150), (.3, 178), (1, 158)], n) * rng.uniform(.97, 1.03)
        ph = 2 * np.pi * np.cumsum(f) / SR
        x = (np.sin(ph) + .25 * np.sin(2 * ph) + .1 * np.sin(3 * ph)) * courbe([(0, 0), (.3, 1), (.6, .8), (1, 0)], n)
        a = passe(blanc(rng, int(.18 * SR)), 200, 700) * courbe([(0, 0), (.6, 1), (1, 0)], int(.18 * SR))
        m += [(i * 1.45, a, .10), (i * 1.45 + .2, x, .6 + .2 * i)]
    return loin(rng, suite(*m), .6, 2.)


def grenouilles(rng):
    """Une seule grosse gorge, puis une autre qui répond."""
    def coa(f, k):
        n = int(k / rng.uniform(26, 34) * SR)
        t = np.arange(n) / SR
        p = np.clip(np.sin(2 * np.pi * k * t / t[-1]), 0, 1) ** 1.5
        return passe(p * (np.sin(2 * np.pi * f * t) + .6 * np.sin(2 * np.pi * f * 2.02 * t) + .25 * np.sin(2 * np.pi * f * 3.9 * t)), 90) * courbe([(0, .2), (.4, 1), (1, .3)], n)
    m, t = [], 0
    for i in range(int(rng.integers(3, 6))):
        m.append((t, coa(rng.uniform(210, 260) * (1.35 if i % 2 else 1), int(rng.integers(6, 13))), .5 if i % 2 else 1))
        t += rng.uniform(.6, 1.3)
    return loin(rng, suite(*m), .3, .9)


def plouf(rng):
    return loin(rng, suite((0, lourd(rng), .5), (0, gerbe(rng, .8, 1.5), .8), (rng.uniform(.5, .9), gerbe(rng, .4, .6), .3)), .45, 1.1)


def hurleurs(rng):
    """Singes hurleurs, très loin : un vent rauque qui enfle."""
    b = bete("gorille", rng)
    m = [(rng.uniform(0, 1.2), b(rng.uniform(2.2, 3.4), [(0, 80), (.3, 135 * h), (.7, 125 * h), (1, 70)], amp=ARC, chaos=.4, rug=.5, sub=.5, souffle=.7, L=40, ouv=((0, .2), (.5, .8), (1, .1))), rng.uniform(.5, 1)) for h in (1, 1.2, .85)]
    return loin(rng, suite(*m), .75, 2.4)


def oiseau(rng):
    """Une voix d'oiseau unique, basse et mal placée ; elle ne chante pas, elle prévient."""
    f = rng.uniform(640, 980)
    k = int(rng.integers(1, 4))
    return loin(rng, suite(*[(i * rng.uniform(.75, .95), siffle(rng, rng.uniform(.5, .8), [(0, f * 1.02), (.2, f * 1.10), (.6, f * .98), (1, f * .82)], air=.12, vib=(6, .006)), 1 - .25 * i) for i in range(k)]), .5, 2.6)


def branche(rng):
    m, t = [], 0
    for i in range(int(rng.integers(1, 4))):
        m.append((t, suite((0, craque(rng)), (0, modes(rng, int(.2 * SR), [210, 470, 820], [.03, .018, .01], [1, .6, .4], desaccord=.1), .5)), rng.uniform(.4, 1)))
        t += rng.exponential(.22) + .05
    return loin(rng, suite(*m), .35, 1.)


def grince(rng):
    """Tronc mort qui plie : frottement par saccades."""
    n = int(rng.uniform(1.3, 2.2) * SR)
    f = courbe([(0, 38), (.4, 95), (.7, 62), (1, 30)], n) * (1 + .15 * lent(rng, n, 9))
    p = np.clip(np.sin(2 * np.pi * np.cumsum(f) / SR), 0, 1) ** 12
    y = np.zeros(n)
    for r, q, g in ((260, 14, 1), (540, 18, .8), (910, 20, .5), (1480, 20, .25)):
        y += g * balaye(p, r * (1 + .05 * lent(rng, n, 2)), q, "bande")
    return loin(rng, y * courbe([(0, 0), (.3, 1), (.8, .7), (1, 0)], n), .35, 1.3)


def dune(rng):
    """Dune qui chante : l'avalanche de sable vibre d'un seul bloc, vers 90 Hz."""
    n = int(rng.uniform(5, 7) * SR)
    f = rng.uniform(78, 98) * (1 + .012 * lent(rng, n, 2)) * courbe([(0, 1.05), (.3, 1), (1, .93)], n)
    ph = 2 * np.pi * np.cumsum(f) / SR
    e = courbe([(0, 0), (.35, 1), (.7, .7), (1, 0)], n)
    y = (np.sin(ph) + .5 * np.sin(2 * ph + 1) + .28 * np.sin(3 * ph) + .14 * np.sin(4 * ph)) * (1 + .25 * lent(rng, n, 11))
    return loin(rng, (y + .16 * passe(blanc(rng, n), 900, 4500, 1)) * e, .45, 1.6)


def pierre(rng):
    """Une pierre dévale : quelque chose a bougé là-haut."""
    m, t, g = [], 0, 1.
    for i in range(int(rng.integers(5, 11))):
        h = rng.uniform(.7, 1.4)
        m.append((t, modes(rng, int(.12 * SR), [330 * h, 870 * h, 1650 * h, 2900 * h], [.02, .011, .006, .003], [.8, 1, .6, .3], desaccord=.08), g * rng.uniform(.5, 1)))
        t += rng.uniform(.08, .34)
        g *= .87
    return loin(rng, suite(*m), .4, 1.5)


def glace(rng):
    """La glace travaille : l'onde court dans la plaque, les aigus arrivent avant les graves."""
    n = int(1.6 * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for i in range(int(rng.integers(1, 4))):
        f = 95 + 2600 * np.exp(-t / rng.uniform(.03, .06))
        x = np.sin(2 * np.pi * np.cumsum(f) / SR + 2 * np.sin(2 * np.pi * 63 * t)) * np.exp(-t / rng.uniform(.12, .3))
        pose(y, x, rng.uniform(0, .5) * SR * (i > 0), rng.uniform(.4, 1))
    pose(y, craque(rng), 0, .4)
    return loin(rng, y + .7 * passe(pente(rng, n, -2, 30), None, 120) * np.exp(-t / .5), .35, 2.4)


def avalanche(rng):
    n = int(rng.uniform(5, 7) * SR)
    y = balaye(pente(rng, n, -1.3, 26), courbe([(0, 120), (.4, 720), (1, 110)], n), .7) * courbe([(0, 0), (.35, 1), (.6, .7), (1, 0)], n) * (1 + .3 * lent(rng, n, 7))
    return loin(rng, y, .7, 2.2)


def goutte_creux(rng):
    return espace(suite(*[(i * rng.uniform(.25, .6), goutte(rng), rng.uniform(.4, 1)) for i in range(int(rng.integers(1, 4)))]), rng, 1.7, .45, 2600)


def creux(rng):
    """Gémissement d'une galerie : l'air passe sur une bouche ouverte."""
    n = int(rng.uniform(3.5, 5) * SR)
    f = rng.uniform(105, 160) * courbe([(0, .94), (.4, 1.06), (.7, 1.02), (1, .9)], n)
    y = balaye(blanc(rng, n), f, 30, "bande") + .5 * balaye(blanc(rng, n), f * 2.94, 34, "bande") + .25 * balaye(blanc(rng, n), f * 5.1, 30, "bande")
    return loin(rng, y * courbe([(0, 0), (.4, 1), (1, 0)], n), .3, 3.)


def hulotte(rng):
    """Chouette, une tierce trop bas."""
    f = rng.uniform(430, 520)
    m = [(0, siffle(rng, .75, [(0, f * .94), (.2, f), (1, f * .9)], air=.12), .9)]
    t = 1.9
    for i in range(3):
        m.append((t, siffle(rng, .09, [(0, f * .95), (1, f)], air=.12), .35))
        t += .15
    m.append((t + .08, siffle(rng, 1.15, [(0, f * .96), (.15, f * 1.04), (1, f * .86)], air=.12, vib=(9, .014)), 1))
    return loin(rng, suite(*m), .5, 2.4)


def whoop(rng):
    """Hyène, très loin : la voix casse vers le haut."""
    b = bete("loup", rng)
    k = int(rng.integers(1, 4))
    return loin(rng, suite(*[(i * 1.35, b(.95, [(0, 240), (.55, 330), (.75, 640), (1, 560)], amp=((0, 0), (.3, .6), (.75, 1), (1, 0)), oq=.75, tilt=2200, souffle=.12, ouv=((0, .2), (1, .8))), 1 - .2 * i) for i in range(k)]), .65, 2.2)


def explosion(rng):
    n = int(4.5 * SR)
    y = balaye(pente(rng, n, -1.6, 24), courbe([(0, 900), (.08, 420), (1, 70)], n), .7) * courbe([(0, 0), (.015, 1), (.15, .5), (.5, .2), (1, 0)], n)
    for _ in range(9):
        pose(y, pierre(rng)[:SR], rng.uniform(.8, 3) * SR, .05)
    return loin(rng, y, .6, 2.2)


def boue(rng):
    return espace(suite(*[(i * rng.uniform(.18, .5), cloque(rng, rng.uniform(65, 150)), rng.uniform(.5, 1)) for i in range(int(rng.integers(2, 6)))]), rng, .5, .3, 1400)


def cristal_chante(rng):
    f = 262 * rng.choice(NOTES)
    m = [(0, verre(rng, f, 5, 1.6), .7), (rng.uniform(.1, .5), verre(rng, f * rng.choice([1.0667, 1.4222, 2.1333]), 4, 1.3), .45)]
    for i in range(int(rng.integers(1, 5))):
        m.append((rng.uniform(.4, 2.2), verre(rng, f * 4 * rng.choice(NOTES), 2.2), rng.uniform(.06, .2)))
    return espace(suite(*m), rng, 2.6, .9, 4800)


def baleine(rng):
    """Quelqu'un de très grand, dans le noir."""
    b = bete("abysse", rng)
    f = rng.uniform(75, 130)
    a = plainte(b, rng.uniform(2.6, 4), [(0, f), (.3, f * 1.5), (.65, f * 1.25), (1, f * .7)])
    c = plainte(b, 1.6, [(0, f * 2.2), (.5, f * 3.1), (1, f * 2.4)])
    return loin(rng, suite((0, a), (len(a) / SR + .3, c, .4)), .7, 3.5)


def coque(rng):
    """Roche immergée qui travaille."""
    x = grince(rng)
    return loin(rng, signal.resample(x, int(len(x) * 1.7)), .75, 2.6)


# ---------------------------------------------------------------- le Moissonneur

def moisson(rng):
    """Presque rien : une pression sous le seuil de l'ouïe, qui bat très lentement. Juste assez de second rang pour qu'un petit
    haut-parleur laisse deviner que quelque chose est là."""
    d = 41
    n = d * SR
    t = np.arange(n) / SR
    y = np.zeros((2, n))
    for f, g in ((27.4, 1), (29.05, .9), (36.6, .55), (54.9, .20), (58.2, .17), (87.7, .055)):
        k = round(f * d)
        e = np.clip(.6 + .4 * onde(rng, n, 1, 6), .1, 2)
        for c in range(2):
            y[c] += g * e * np.sin(2 * np.pi * k * t / d + rng.uniform(0, 6))
    for c in range(2):
        y[c] += .22 * tourne(pente(rng, n, -1.5, 40), 45, 115) * np.clip(.5 + .5 * onde(rng, n, 1, 5), 0, 2)
    return y


def faisceau(rng):
    """Sous la lumière : l'herbe se dresse, la poussière monte, l'air tient debout comme dans un tuyau."""
    d = 13
    n = d * SR
    y = np.zeros(n)
    for f, g in ((117, 1), (251, .5), (397, .30), (683, .12)):
        y += g * balaie(pente(rng, n, -.5, 60), f * (1 + .012 * onde(rng, n, 3, 20)), 24, "bande") * np.clip(.7 + .3 * onde(rng, n, 2, 14), .1, 2) * 1.6
    e = np.clip(.5 + .6 * onde(rng, n, 4, 50), 0, 2)
    y += .22 * grains(rng, n, 60 + 240 * e, 1700, 6000, (.0005, .003), loi=2.4, tour=True)
    return y + .16 * balaie(pente(rng, n, -.6, 200), 1300 + 260 * onde(rng, n, 3, 18), 1.2, "bande") * e


def os(rng, f, d=.5):
    """Une très grande plaque d'os qui bouge contre une autre."""
    n = int(d * SR)
    x = modes(rng, n, [f, f * 1.58, f * 2.41, f * 3.9, f * 5.7], [.11, .07, .04, .018, .009], [1, .8, .6, .35, .2], desaccord=.05)
    return x + .4 * balaye(blanc(rng, n), f * 5, 1.5, "bande") * expo(n, .012)


def frotte(rng, d, f0, f1, res=(170, 390, 720)):
    """Os contre os, à force lente : accroche, lâche, accroche."""
    n = int(d * SR)
    f = np.geomspace(f0, f1, n) * (1 + .22 * lent(rng, n, 7))
    p = np.clip(np.sin(2 * np.pi * np.cumsum(f) / SR), 0, 1) ** 16 * (1 + .4 * lent(rng, n, 25))
    return sum(g * balaye(p, r * (1 + .04 * lent(rng, n, 2)), 13, "bande") for r, g in zip(res, (1, .7, .4))) * courbe([(0, 0), (.15, 1), (.8, .8), (1, 0)], n)


def faisceau_ouvre(rng):
    """La gorge s'ouvre : les côtes s'écartent, une membrane se tend et cède, l'air est happé vers le haut."""
    a = frotte(rng, 1.5, 14, 46)
    m = int(1.1 * SR)
    peau = balaye(blanc(rng, m), courbe([(0, 180), (.8, 900), (1, 1500)], m), 3, "bande") * np.linspace(0, 1, m) ** 2.2
    peau[-int(.02 * SR):] *= np.linspace(1, 0, int(.02 * SR))
    k = int(3 * SR)
    air = balaye(pente(rng, k, -1, 40), courbe([(0, 1700), (.15, 700), (1, 130)], k), 1.1) * courbe([(0, 0), (.02, 1), (.25, .5), (1, 0)], k)
    y = suite((0, a, 2.4), (.55, os(rng, 74), .7), (.95, os(rng, 61), .8), (.4, peau, .8), (1.5, os(rng, 49, .9), 1), (1.49, air, .7))
    return espace(y, rng, 1.6, .35, 1100, queue=3)


def faisceau_ferme(rng):
    """Elle se referme : trois plaques, puis l'air qui retombe à sa place."""
    k = int(1.8 * SR)
    air = balaye(pente(rng, k, -1.4, 30), courbe([(0, 90), (.12, 420), (1, 70)], k), .8) * courbe([(0, 0), (.06, 1), (.3, .4), (1, 0)], k)
    y = suite((0, frotte(rng, .55, 40, 17), 2.), (.35, os(rng, 82), .6), (.52, os(rng, 66), .7), (.78, os(rng, 47, 1.), 1), (.8, air, .9))
    return espace(y, rng, 1.6, .3, 900, queue=3)


NAPPES = dict(vent_plaine=(vent_plaine, -27), vent_herbes=(vent_herbes, -30), vent_feuilles=(vent_feuilles, -29), vent_sable=(vent_sable, -27), vent_glace=(vent_glace, -26), altitude=(altitude, -25), vol=(vol, -25),
              insectes_secs=(insectes_secs, -36), insectes_nuit=(insectes_nuit, -34), marais=(marais, -30), champignons=(champignons, -29), ressac=(ressac, -26), sous_eau=(sous_eau, -26),
              feu=(feu, -26), soufre=(soufre, -28), cristal=(cristal, -30), pluie=(pluie, -27), moisson=(moisson, -30))
LIEUX = dict(lave=(lave, -23), geyser_gronde=(geyser_gronde, -22), geyser_jet=(geyser_jet, -19), faisceau=(faisceau, -27))
PONCTUELS = dict(plainte=(plainte_loin, -28, 3), corbeaux=(corbeaux, -30, 3), butor=(butor, -29, 3), grenouilles=(grenouilles, -30, 4), plouf=(plouf, -28, 3), hurleurs=(hurleurs, -28, 3), oiseau=(oiseau, -31, 4),
                 branche=(branche, -28, 4), grince=(grince, -29, 4), dune=(dune, -27, 3), pierre=(pierre, -28, 4), glace=(glace, -26, 4), avalanche=(avalanche, -28, 2), goutte=(goutte_creux, -30, 4), creux=(creux, -29, 3),
                 hulotte=(hulotte, -31, 3), whoop=(whoop, -30, 3), explosion=(explosion, -24, 3), boue=(boue, -27, 4), cristal=(cristal_chante, -29, 4), baleine=(baleine, -27, 3), coque=(coque, -29, 3), faisceau_ouvre=(faisceau_ouvre, -22, 2), faisceau_ferme=(faisceau_ferme, -23, 2))


SOMBRES = ("sous_eau", "feu", "champignons", "altitude", "vol", "vent_plaine", "lave", "geyser_gronde", "moisson")      # rien au-dessus de 11 kHz qui mérite d'être gardé


def tout():
    for nom, (f, l) in NAPPES.items():
        yield f"ambiance/{nom}", niveau(f(alea("nappe " + nom)), l, -4), dict(q=1 if nom == "sous_eau" else 0, sr=24000 if nom in SOMBRES else 32000, boucle=True)
    for nom, (f, l) in LIEUX.items():
        yield f"ambiance/{nom}", niveau(f(alea("lieu " + nom)), l, -2), dict(q=1, sr=24000 if nom in SOMBRES else 32000, boucle=True)
    for nom, (f, l, k) in PONCTUELS.items():
        for i in range(k):
            yield f"loin/{nom}_{i + 1}", np.pad(bords(taille_queue(niveau(f(alea(f"loin {nom} {i}")), l), -48), .004, .15), (int(.012 * SR), 0)), dict(q=0, sr=24000 if nom in ("branche", "plouf") else 16000)      # au loin, plus rien n'arrive au-dessus de 8 kHz (mesuré sous -40 dB)
    for i in range(3):
        yield f"loin/tonnerre_pres_{i + 1}", bords(niveau(tonnerre(alea(f"tonnerre pres {i}"), True), -14, -1), .001, .4), dict(q=1)
    for i in range(4):
        yield f"loin/tonnerre_loin_{i + 1}", bords(niveau(tonnerre(alea(f"tonnerre loin {i}"), False), -22, -2), .05, .6), dict(q=0, sr=24000)
