"""
La cellule : on entend de l'intérieur. Pas d'air, donc presque pas d'aigus ; tout arrive par la membrane, sourd, collé à l'oreille.
Ce qui est loin n'est plus qu'une pression. Le jeu ouvre un peu l'oreille à chaque palier (game/src/Son/SonsCellule.cs).
"""
from noyau import *
from ambiances import onde, balaie, stereo, place, tourne
from bruitages import mouille, souffle_grave


def mele(*l):
    """Comme « suite », mais chaque morceau est d'abord ramené à la même force : les gains disent vraiment qui l'emporte."""
    m = int(.03 * SR)
    return suite(*[(t, x / (np.sqrt(np.convolve(x ** 2, np.ones(m) / m, "same").max()) + 1e-9), g) for t, x, g in l])


def peau(rng, n, fc, q=1.4, brun=-1.):
    """Frottement d'eau épaisse : bruit sourd dont la couleur bouge."""
    return balaye(pente(rng, n, brun, 40), np.broadcast_to(fc, n), q)


def coup(rng, f=70., d=.3, chute=.5):
    """Pression reçue par tout le corps : un choc sans attaque sèche, qui descend."""
    n = int(d * SR)
    t = np.arange(n) / SR
    ph = 2 * np.pi * np.cumsum(f * (1 + chute * np.exp(-t / .035))) / SR
    return (np.sin(ph) + .35 * np.sin(1.62 * ph + 1)) * np.exp(-t / (d * .22)) * attaque(n, .005)


def cede(rng, d, f0, f1, res=(210, 430, 760), grain=22):
    """Membrane qui se tend, colle et lâche par à-coups."""
    n = int(d * SR)
    f = np.geomspace(f0, f1, n) * np.clip(1 + .3 * lent(rng, n, grain), .3, 2)
    p = np.clip(np.sin(2 * np.pi * np.cumsum(f) / SR), 0, 1) ** 10 * np.clip(.7 + .5 * lent(rng, n, 30), 0, 2)
    return sum(g * balaye(p, r * np.clip(1 + .10 * lent(rng, n, 5), .6, 1.5), 6, "bande") for r, g in zip(res, (1, .6, .3))) * courbe([(0, 0), (.12, 1), (.8, .8), (1, 0)], n)


def bulles(rng, d, k, f=(140, 620), tau=(.012, .035), monte=.35):
    n = int((d + .3) * SR)
    y = np.zeros(n)
    for _ in range(k):
        pose(y, bulle(f[0] * (f[1] / f[0]) ** rng.random(), rng.uniform(*tau), monte=monte), rng.random() ** 1.4 * d * SR, rng.uniform(.25, 1))
    return y


def dedans(rng, x, taille=.35, mouille_=.28, sombre=620, haut=2600):
    """Le corps lui-même résonne : une poche d'eau molle."""
    return espace(passe(x, 32, haut), rng, taille, mouille_, sombre, queue=taille * 2.2)


# ---------------------------------------------------------------- nappes

def fond(rng):
    """Le liquide vu du dedans : une masse qui respire, des glissements de gelée, une friture de cils très lointaine."""
    d = 43
    n = d * SR

    def cote(rng):
        y = balaie(pente(rng, n, -1.7, 30), 150 + 45 * onde(rng, n, 2, 8), 1.)
        y += .30 * balaie(pente(rng, n, -.8, 80), 330 + 90 * onde(rng, n, 3, 12), 5, "bande") * np.clip(.35 + .5 * onde(rng, n, 2, 9), 0, 2)
        return y
    y = stereo(rng, cote, .7)
    g = np.zeros((2, n))
    for _ in range(11):
        # Une vésicule monte le long de la paroi.
        p, pan, t = rng.random() * n, rng.uniform(-.8, .8), 0
        f = rng.uniform(120, 330)
        for i in range(int(rng.integers(2, 6))):
            place(g, bulle(f * rng.uniform(.9, 1.2) * 1.08 ** i, rng.uniform(.02, .05), monte=.5), p + t, rng.uniform(.06, .22), pan)
            t += rng.uniform(.06, .22) * SR
    for _ in range(6):
        place(g, passe(cede(rng, rng.uniform(.6, 1.6), rng.uniform(6, 10), rng.uniform(12, 22), (130, 260, 470)), None, 700), rng.random() * n, rng.uniform(.25, .6), rng.uniform(-.9, .9))
    return y + espace(g, rng, 1.2, .8, 620, tour=True)


def geante(rng):
    """Une masse énorme passe tout près : l'eau déplacée, et le battement de milliers de cils qui ne vont pas ensemble."""
    d = 17
    n = d * SR
    t = np.arange(n) / SR
    y = np.zeros(n)
    for k, g in ((62, 1), (67, .8), (71, .6)):
        # Trois rangs de cils, chacun à son allure (cycles entiers) : ils se croisent sans jamais s'accorder.
        b = np.clip(.5 + .5 * np.sin(2 * np.pi * k * t / d + rng.uniform(0, 6)), 0, 1) ** 2.5
        y += g * balaie(pente(rng, n, -1., 40), 130 + 160 * b, 2.) * (.2 + b)
    y += 1.5 * balaie(pente(rng, n, -1.8, 28), 85 + 20 * onde(rng, n, 1, 5), 1.) * np.clip(.7 + .4 * onde(rng, n, 1, 4), .1, 2)
    return y


# ---------------------------------------------------------------- le corps

def nage(rng):
    """Un battement de flagelle : l'eau épaisse cède d'un côté, puis de l'autre."""
    n = int(rng.uniform(.34, .44) * SR)
    f = rng.uniform(.85, 1.2)
    a = peau(rng, n, f * courbe([(0, 90), (.25, 420), (.6, 210), (1, 90)], n), 1.6) * courbe([(0, 0), (.22, 1), (.45, .5), (1, 0)], n)
    b = balaye(pente(rng, n, -.6, 60), f * courbe([(0, 200), (.3, 620), (1, 240)], n), 5, "bande") * courbe([(0, 0), (.25, .5), (1, 0)], n)
    return passe(a + .4 * b, 40, 1500)


def elan(rng):
    """Tout le corps se contracte et chasse l'eau."""
    n = int(.8 * SR)
    a = peau(rng, n, courbe([(0, 80), (.12, 900), (.35, 380), (1, 90)], n), 1.3, -.9) * courbe([(0, 0), (.09, 1), (.3, .5), (1, 0)], n)
    return dedans(rng, mele((0, a, 1), (.01, coup(rng, 62, .35, .9), 0.7), (.10, bulles(rng, .35, 5, (180, 700)), 0.35)), haut=2200)


def avale(rng):
    """La bouche s'ouvre, la chose passe, la membrane se referme dessus. Puis elle est dedans, et on l'entend dedans."""
    h = rng.uniform(.88, 1.14)
    n = int(.26 * SR)
    happe = balaye(pente(rng, n, -.7, 60), h * courbe([(0, 180), (.8, 700), (1, 240)], n), 3, "bande") * courbe([(0, 0), (.75, 1), (1, 0)], n)
    glou = mele((0, bulle(150 * h, .045, monte=.9), 1), (.085, bulle(118 * h, .055, monte=.7), 0.85))
    return dedans(rng, mele((0, happe, 0.55), (.20, glou, 1), (.20, coup(rng, 58 * h, .25), 0.8), (.24, mouille(rng, int(.3 * SR), 0, .24), 0.35), (.42, bulles(rng, .4, 4, (160, 420)), 0.3)), .45, .35, 520, 1800)


def broute(rng):
    """Une bouchée d'algue : une paroi qu'on râpe et qui cède."""
    d = rng.uniform(.20, .28)
    n = int((d + .1) * SR)
    g = grains(rng, n, courbe([(0, 0), (.15, 900), (.6, 350), (1, 0)], n), 380, 1900, (.001, .005))
    return dedans(rng, mele((0, cede(rng, d, 34, 60, (260, 520, 900), 40), 1), (.01, g, 0.45), (.04, mouille(rng, int(.2 * SR), 0, .16), 0.35)), .25, .2, 700, 2400)


def perle(rng):
    """Un grain d'ADN fond contre la membrane : deux fréquences qui se frottent, et plus rien."""
    n = int(.7 * SR)
    f = rng.uniform(205, 265)
    t = np.arange(n) / SR
    y = sum(g * np.sin(2 * np.pi * f * r * t + rng.uniform(0, 6)) for r, g in ((1, 1), (1.031, .8), (2.12, .25))) * np.exp(-t / .13) * attaque(n, .02)
    return dedans(rng, mele((0, y, 0.6), (0, bulle(f * .7, .03, monte=.8), 0.5), (.05, peau(rng, int(.4 * SR), 420, 2) * courbe([(0, 0), (.2, 1), (1, 0)], int(.4 * SR)), 0.35)), .6, .5, 600, 1700)


# ---------------------------------------------------------------- blesser, être blessé

def mord(rng):
    """Des crochets entrent dans une autre : la paroi tient, tient, puis crève."""
    a = rng.uniform(.06, .09)
    n = int(.10 * SR)
    creve = passe(blanc(rng, n), 160, 2600) * expo(n, .014) * attaque(n, .001)
    return dedans(rng, mele((0, cede(rng, a + .05, 55, 95, (300, 610, 1100), 50), 0.7), (a, creve, 1), (a, coup(rng, 84, .2), 0.9), (a + .02, mouille(rng, int(.26 * SR), 0, .22), 0.6), (a + .06, bulles(rng, .18, 4, (260, 900), (.006, .016)), 0.3)), .28, .22, 700, 2800)


def subit(rng):
    """Le coup vient sur nous : tout le corps est l'oreille. La pression d'abord, la déchirure ensuite, et ce qui fuit."""
    k = int(.75 * SR)
    fuite = balaye(pente(rng, k, -.4, 80), courbe([(0, 1300), (.3, 620), (1, 230)], k), 2.4, "bande") * courbe([(0, 0), (.05, 1), (.3, .4), (1, 0)], k)
    return dedans(rng, mele((0, coup(rng, rng.uniform(46, 56), .55, 1.1), 1.2), (.012, passe(blanc(rng, int(.06 * SR)), 120, 1500) * expo(int(.06 * SR), .012), 0.7), (.03, cede(rng, .24, 90, 38, (190, 390, 820), 40), 0.7), (.06, fuite, 0.45)), .6, .45, 520, 2300)


def pique(rng):
    """Un piquant : bref, net, profond."""
    n = int(.05 * SR)
    return dedans(rng, mele((0, passe(blanc(rng, n), 300, 3200) * expo(n, .006), 1), (.004, coup(rng, 105, .22), 0.9), (.02, cede(rng, .16, 120, 60, (420, 860, 1400), 60), 0.8), (.05, mouille(rng, int(.2 * SR), 0, .16), 0.35)), .25, .2, 700, 3200)


def creve(rng):
    """Une cellule éclate à côté : la paroi lâche et tout ce qu'elle contenait s'en va."""
    k = int(1. * SR)
    vide = balaye(pente(rng, k, -1.), courbe([(0, 1100), (.2, 420), (1, 110)], k), 1.4) * courbe([(0, 0), (.02, 1), (.25, .45), (1, 0)], k)
    return dedans(rng, mele((0, coup(rng, 74, .4, .8), 1), (0, vide, 0.7), (.05, bulles(rng, .7, 13, (130, 800), (.008, .03)), 0.4), (.1, cede(rng, .5, 40, 12), 0.45)), .7, .45, 560, 2200)


def ruee(rng):
    """Une chasseuse se jette : l'eau poussée devant elle arrive avant elle."""
    n = int(.95 * SR)
    a = peau(rng, n, courbe([(0, 70), (.55, 260), (.8, 700), (1, 120)], n), 1.8, -1.1) * courbe([(0, 0), (.6, .55), (.8, 1), (1, 0)], n)
    m = int(.8 * SR)
    cils = balaye(pente(rng, m, -.8, 60), 300., 3, "bande") * np.clip(np.sin(2 * np.pi * np.cumsum(courbe([(0, 13), (1, 34)], m)) / SR), 0, 1) ** 2 * courbe([(0, 0), (.7, 1), (1, 0)], m)
    return dedans(rng, mele((0, a, 1), (.05, cils, 0.55)), .4, .3, 520, 1900)


def accroche(rng):
    """Une suceuse se colle et perce."""
    n = int(.22 * SR)
    prise = balaye(pente(rng, n, -.5, 80), courbe([(0, 900), (.7, 260), (1, 200)], n), 5, "bande") * courbe([(0, 0), (.3, 1), (.85, .8), (1, 0)], n)
    return dedans(rng, mele((0, prise, 0.8), (.17, coup(rng, 120, .16), 0.9), (.19, cede(rng, .34, 70, 28, (330, 700, 1200), 50), 0.8), (.3, bulle(170, .03, monte=-.35), 0.4)), .3, .25, 700, 2700)


def succion(rng):
    """Elle boit. Une gorgée, contre l'oreille."""
    n = int(.42 * SR)
    f = rng.uniform(.88, 1.12)
    a = balaye(pente(rng, n, -.7, 60), f * courbe([(0, 170), (.5, 420), (1, 150)], n), 6, "bande") * courbe([(0, 0), (.45, 1), (.6, .3), (1, 0)], n)
    return dedans(rng, mele((0, a, 1), (.21, bulle(125 * f, .035, monte=.6), 0.6)), .25, .25, 520, 1500)


def decharge(rng):
    """La poche de toxine se vide d'un coup : contraction, jet épais, puis une brûlure diffuse qui s'étale."""
    n, k = int(.55 * SR), int(2.1 * SR)
    jet = peau(rng, n, courbe([(0, 140), (.1, 1300), (.5, 520), (1, 160)], n), 2.2, -.8) * courbe([(0, 0), (.06, 1), (.5, .6), (1, 0)], n)
    ronge = grains(rng, k, courbe([(0, 0), (.12, 520), (.5, 190), (1, 0)], k), 500, 2300, (.0008, .006)) + .5 * balaye(pente(rng, k, -.5, 100), courbe([(0, 700), (1, 330)], k), 3, "bande") * courbe([(0, 0), (.15, 1), (1, 0)], k)
    return dedans(rng, mele((0, coup(rng, 88, .3, .9), 0.9), (0, cede(rng, .2, 80, 30), 0.6), (.03, jet, 0.9), (.18, ronge, 0.32)), .8, .4, 700, 2900)


# ---------------------------------------------------------------- changer

def mue(rng):
    """Un organite pousse : la membrane s'ouvre, se retourne, se recoud autour."""
    f = rng.uniform(.9, 1.1)
    return dedans(rng, mele((0, cede(rng, .75, 16 * f, 48 * f, (180, 370, 690), 18), 0.8), (.62, bulle(135 * f, .05, monte=1.), 0.6), (.66, coup(rng, 66 * f, .3), 0.8), (.7, cede(rng, .55, 60 * f, 20 * f, (240, 470, 820), 30), 0.6), (.75, mouille(rng, int(.45 * SR), 0, .4), 0.35)), .5, .35, 560, 2000)


def perd(rng):
    """On s'en défait : ça se décolle, et la place se comble."""
    return dedans(rng, mele((0, cede(rng, .4, 52, 17, (220, 450, 800), 30), 0.9), (.33, bulle(180, .04, monte=-.4), 0.6), (.36, mouille(rng, int(.3 * SR), 0, .25), 0.4)), .35, .3, 560, 1900)


def enkyste(rng):
    """La cellule s'enferme : le dehors s'éloigne, il ne reste que le dedans."""
    n = int(1.5 * SR)
    a = peau(rng, n, courbe([(0, 900), (.35, 260), (1, 80)], n), 1.6, -1.) * courbe([(0, 0), (.15, 1), (.5, .4), (1, 0)], n)
    return dedans(rng, mele((0, a, 0.8), (.1, cede(rng, .9, 26, 9, (150, 310, 560), 14), 0.6), (.8, coup(rng, 48, .6, .3), 0.8)), .7, .4, 420, 1600)


def division(rng):
    """Mourir n'arrête pas la lignée : une cellule se pince, se tord, et il y en a deux."""
    return dedans(rng, mele((0, cede(rng, 1.7, 9, 44, (140, 290, 560), 12), 0.8), (1.55, passe(blanc(rng, int(.05 * SR)), 150, 1800) * expo(int(.05 * SR), .012), 0.7), (1.55, coup(rng, 60, .5, .8), 1), (1.62, bulles(rng, .7, 7, (120, 420)), 0.35), (1.7, cede(rng, .8, 34, 11), 0.45)), .9, .45, 520, 1900)


def mort(rng):
    """La nôtre : la paroi cède, le dedans se mêle au dehors, l'ouïe s'en va avec."""
    k = int(3.4 * SR)
    fuit = balaye(pente(rng, k, -1.), courbe([(0, 1300), (.12, 520), (.5, 190), (1, 60)], k), 1.5) * courbe([(0, 0), (.015, 1), (.2, .55), (1, 0)], k)
    n = int(3. * SR)
    t = np.arange(n) / SR
    plonge = np.sin(2 * np.pi * np.cumsum(62 * 2 ** (-t / 2.2)) / SR) * courbe([(0, 0), (.08, 1), (.5, .5), (1, 0)], n)
    return dedans(rng, mele((0, coup(rng, 50, .7, 1.2), 1.2), (0, cede(rng, .5, 110, 22), 0.8), (.05, fuit, 0.7), (.1, plonge, 0.7), (.15, bulles(rng, 1.8, 15, (90, 560), (.012, .04)), 0.35)), 1.3, .5, 420, 2000)


def palier(rng):
    """L'échelle change : la pression monte, tout ce qui était grand rétrécit d'un coup, et le monde s'élargit autour."""
    n = int(3.2 * SR)
    t = np.linspace(0, 1, n)
    f = 92 * 2 ** (-1.5 * np.interp(t, [0, .25, .75, 1], [0, .1, .9, 1]))
    corps = sum(g * np.sin(2 * np.pi * np.cumsum(f * r * (1 + .004 * lent(rng, n, 3))) / SR + rng.uniform(0, 6)) for r, g in ((1, 1), (1.013, .8), (1.51, .4), (2.27, .18))) * courbe([(0, 0), (.3, 1), (.75, .8), (1, 0)], n)
    eau = peau(rng, n, courbe([(0, 90), (.35, 260), (.62, 1500), (1, 240)], n), 1.5, -1.) * courbe([(0, 0), (.3, .35), (.62, 1), (1, 0)], n)
    return dedans(rng, mele((0, corps, 0.8), (0, eau, 0.6), (.4, cede(rng, 1.5, 8, 30, (120, 250, 470), 10), 0.45), (1.95, coup(rng, 44, .9, .9), 1.2), (2., bulles(rng, 1.2, 12, (110, 640)), 0.3)), 1.7, .5, 760, 2600)


def passage(rng):
    """Sortir de l'eau. Tout pousse vers le haut, la surface crève, et pour la première fois il y a de l'air : un seul souffle."""
    n = int(4.6 * SR)
    monte = peau(rng, n, courbe([(0, 70), (.5, 220), (.9, 1100), (1, 2400)], n), 1.5, -1.1) * courbe([(0, 0), (.4, .3), (.93, 1), (1, 0)], n)
    k = int(.5 * SR)
    rompt = passe(blanc(rng, k), 120, 5200) * expo(k, .07) * attaque(k, .002)
    m = int(3.4 * SR)
    air = forme(rng, m, [(80, -24), (240, -6), (430, 0), (900, -7), (1700, -6), (3200, -16), (8000, -34)])
    air = balaye(air, courbe([(0, 500), (.42, 3200), (.5, 1500), (1, 320)], m), .8) * courbe([(0, 0), (.36, 1), (.47, .06), (.6, .75), (1, 0)], m)
    gouttes = grains(rng, int(1.6 * SR), courbe([(0, 260), (.4, 60), (1, 0)], int(1.6 * SR)), 700, 3600, (.001, .005))
    y = mele((0, dedans(rng, mele((0, monte, 1), (.6, cede(rng, 2.9, 6, 34, (110, 230, 430), 9), 0.6), (1.2, bulles(rng, 3.2, 26, (100, 620)), 0.35)), 1., .4, 600, 2600), 0.8), (4.5, coup(rng, 52, .8, .9), 1.1), (4.52, rompt, 0.7), (4.6, gouttes, 0.3), (6., air, 0.5))
    return espace(y, rng, 1.6, .22, 1700, queue=2.6)


# ---------------------------------------------------------------- au loin

def geant(rng):
    """Quelque chose de très grand vient de bouger. On ne l'entend pas : on est poussé."""
    n = int(rng.uniform(3., 3.8) * SR)
    t = np.linspace(0, 1, n)
    f0 = rng.uniform(33, 41)
    f = f0 * (1 + .22 * np.sin(np.pi * t)) * (1 + .02 * lent(rng, n, 2))
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = (np.sin(ph) + .6 * np.sin(2.02 * ph) + .3 * np.sin(3.05 * ph) + .15 * np.sin(4.9 * ph)) * courbe([(0, 0), (.3, 1), (.65, .7), (1, 0)], n) * np.clip(.8 + .3 * lent(rng, n, 5), .2, 1.6)
    flanc = cede(rng, 2.2, 5, 13, (95, 190, 340), 8)
    return espace(passe(mele((0, y, 1), (.4, flanc, 0.5), (0, peau(rng, n, 150, 1.5, -1.4) * courbe([(0, 0), (.4, 1), (1, 0)], n), 0.35)), 28, 900), rng, 1.8, .5, 380, queue=3)


def ailleurs(rng):
    """Bruit isolé, loin dans l'eau : on ne saura pas."""
    u = rng.random()
    if u < .4:
        x = cede(rng, rng.uniform(.9, 1.8), rng.uniform(5, 14), rng.uniform(9, 40), (150, 320, 540), 12)
    elif u < .7:
        x = bulles(rng, 1.1, int(rng.integers(4, 9)), (90, 330), (.025, .06), .6)
    else:
        n = int(1.8 * SR)
        x = balaye(pente(rng, n, -1.), 230 * courbe([(0, .8), (.4, 1.3), (1, .7)], n), 14, "bande") * courbe([(0, 0), (.4, 1), (1, 0)], n)
    return espace(passe(x, 50, 650), rng, 1.8, .9, 420, queue=3.2)


#        nom          n  son  niveau  cadence d'échantillonnage
SONS = [("nage", 6, nage, -31), ("elan", 5, elan, -25), ("avale", 6, avale, -24), ("broute", 6, broute, -27), ("perle", 4, perle, -28), ("mord", 6, mord, -22), ("subit", 5, subit, -18), ("pique", 4, pique, -21), ("creve", 4, creve, -24),
        ("ruee", 4, ruee, -23), ("accroche", 4, accroche, -22), ("succion", 5, succion, -29), ("decharge", 4, decharge, -21), ("mue", 4, mue, -23), ("perd", 4, perd, -25), ("enkyste", 2, enkyste, -25), ("division", 2, division, -22),
        ("mort", 2, mort, -18), ("palier", 2, palier, -18), ("passage", 1, passage, -17), ("geant", 4, geant, -24), ("ailleurs", 6, ailleurs, -31)]


def tout():
    for nom, f, l in (("cellule", fond, -26), ("geante", geante, -25)):
        yield f"ambiance/{nom}", niveau(f(alea("nappe " + nom)), l, -4), dict(q=0, sr=12000, boucle=True)
    for nom, k, f, l in SONS:
        for i in range(k):
            yield f"cellule/{nom}_{i + 1}", np.pad(bords(taille_queue(niveau(f(alea(f"cellule {nom} {i}")), l, -2), -48), .003, .06), (int(.006 * SR), 0)), dict(q=0, sr=22050 if nom == "passage" else 12000 if nom in ("geant", "ailleurs") else 16000)
