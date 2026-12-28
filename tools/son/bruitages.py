"""
Bruits du corps : pas, souffle, bouche, coups, ailes, eau.

Un pas = la semelle (sabot, patte, griffe, pied, ventouse) sur le sol (herbe, sable, neige, roche, boue, eau). Le poids s'ajoute en
jeu : le pas est transposé, et un coup sourd (« lourd ») le double chez les grosses bêtes.
"""
from noyau import *

SEMELLES = ("sabot", "patte", "griffe", "pied", "ventouse")
SOLS = ("herbe", "sable", "neige", "roche", "boue", "eau")


def souffle_grave(rng, n, f, tau, large=1.6):
    return passe(blanc(rng, n), f / large, f * large) * expo(n, tau) * attaque(n, .002)


def choc(rng, semelle, dur):
    """Ce que fait la semelle elle-même ; « dur » de 0 (vase) à 1 (roche)."""
    n = int(.16 * SR)
    h = rng.uniform(.9, 1.12)
    y = np.zeros(n)
    if semelle == "sabot":
        # Corne creuse : deux arêtes qui touchent l'une après l'autre.
        for k, (t, g) in enumerate(((0, 1), (rng.uniform(.011, .026), rng.uniform(.35, .7)))):
            m = int(.09 * SR)
            c = modes(rng, m, np.array([410, 960, 1730, 2850, 4300]) * h * (1 + .06 * k), np.array([.016, .011, .007, .004, .0025]) * (.35 + .65 * dur), [.8, 1, .7 * dur + .1, .5 * dur, .35 * dur], desaccord=.05)
            c += dur * .5 * passe(blanc(rng, m), 1800, 9000) * expo(m, .0018)
            pose(y, c, t * SR, g * (.35 + .65 * dur))
        y += .9 * modes(rng, n, [135 * h, 210 * h], [.024, .016], [1, .5])
    elif semelle == "patte":
        y += 1.0 * souffle_grave(rng, n, 210 * h, .020) + .8 * modes(rng, n, [92 * h, 170 * h], [.026, .016], [1, .5])
        y += .10 * passe(blanc(rng, n), 900, 3500) * expo(n, .010)
    elif semelle == "griffe":
        y += .8 * souffle_grave(rng, n, 230 * h, .017) + .7 * modes(rng, n, [98 * h, 185 * h], [.022, .015], [1, .5])
        for _ in range(int(rng.integers(2, 5))):
            m = int(.02 * SR)
            pose(y, modes(rng, m, [rng.uniform(2600, 3600), rng.uniform(4600, 6800)], [.0028, .0016], [1, .7]), rng.uniform(0, .035) * SR, (.05 + .5 * dur) * rng.uniform(.3, 1))
    else:
        # Pied large : le talon, puis la plante qui se déroule.
        y += 1.1 * souffle_grave(rng, n, 160 * h, .028) + 1.0 * modes(rng, n, [74 * h, 128 * h, 240 * h], [.034, .024, .014], [1, .7, .3])
        pose(y, souffle_grave(rng, int(.09 * SR), 420 * h, .016), rng.uniform(.03, .05) * SR, .35 + .3 * dur)
    return y


def matiere(rng, sol):
    """Ce que fait le sol sous le poids."""
    n = int(dict(herbe=.24, sable=.22, neige=.30, roche=.36, boue=.34, eau=.42)[sol] * rng.uniform(.85, 1.15) * SR)
    if sol == "herbe":
        e = courbe([(0, 0), (.06, .8), (.2, 1), (.45, .3), (1, 0)], n)
        x = passe(passe(blanc(rng, n), 1300, 4200, 1), None, 5200, 1) * e * (1 + .5 * lent(rng, n, 45)) * .20
        return x + grains(rng, n, courbe([(0, 200), (.3, 420), (.7, 60), (1, 0)], n), 1100, 5200, (.0008, .003)) * .30
    if sol == "sable":
        e = courbe([(0, 0), (.05, 1), (.2, .55), (.5, .15), (1, 0)], n)
        x = balaye(passe(blanc(rng, n), None, 4500, 1), courbe([(0, 2600), (.3, 1600), (1, 700)], n), 1., "bande") * e * .55
        return x + grains(rng, n, courbe([(0, 1800), (.25, 1200), (.6, 150), (1, 0)], n), 1900, 6500, (.0003, .0012)) * .14
    if sol == "neige":
        # Croûte qui cède, puis neige qui se tasse en crissant.
        e = courbe([(0, 0), (.04, .9), (.14, .4), (.32, 1), (.55, .35), (1, 0)], n)
        x = grains(rng, n, 3800 * e + 1, 900, 4200, (.0008, .004), loi=1.2) * .30
        f = courbe([(0, 210), (.5, 330), (1, 260)], n) * (1 + .1 * lent(rng, n, 20))
        scie = np.maximum(0, np.sin(2 * np.pi * np.cumsum(f) / SR)) ** 6 * passe(blanc(rng, n), 700, 3000)
        return x + scie * courbe([(0, 0), (.15, .2), (.35, 1), (.65, .3), (1, 0)], n) * .55 + passe(blanc(rng, n), 250, 900) * e * .15
    if sol == "roche":
        x = np.zeros(n)
        for _ in range(int(rng.integers(3, 9))):
            m = int(.03 * SR)
            pose(x, modes(rng, m, [rng.uniform(1400, 3200), rng.uniform(3300, 6500)], [.0035, .002], [1, .6]), (.012 + rng.exponential(.06)) * SR, .22 * rng.random() ** 1.5)
        return x + grains(rng, n, courbe([(0, 500), (.2, 250), (.5, 20), (1, 0)], n), 1800, 6500, (.0005, .002)) * .14
    if sol == "boue":
        # Le pied s'enfonce, la vase le retient, puis lâche.
        a = balaye(blanc(rng, n), courbe([(0, 900), (.15, 380), (.45, 300), (.6, 950), (1, 1400)], n), 2.5, "bande") * courbe([(0, 0), (.04, 1), (.2, .45), (.38, .25), (.52, .9), (.7, .2), (1, 0)], n) * .9
        for _ in range(int(rng.integers(3, 7))):
            pose(a, bulle(rng.uniform(260, 800), rng.uniform(.006, .014)), rng.uniform(.02, .26) * SR, rng.uniform(.15, .5))
        return a
    # eau
    return gerbe(rng, .42, .8)


def gerbe(rng, d, force):
    """Éclaboussure : l'eau s'ouvre, retombe en gouttes, l'air enfermé chante."""
    n = int(d * SR)
    x = balaye(blanc(rng, n), courbe([(0, 1400), (.1, 4200), (.5, 2600), (1, 1500)], n), .6) * courbe([(0, 0), (.03, 1), (.16, .55), (.45, .2), (1, 0)], n) * .34 * force
    x = passe(x, 260)
    x += grains(rng, n, courbe([(0, 100), (.2, 420 * force), (.6, 140), (1, 10)], n), 1800, 7000, (.0008, .003)) * .22
    for _ in range(int(rng.integers(5, 9) * force + d * 8)):
        pose(x, bulle(300 * 6 ** rng.random(), rng.uniform(.004, .016)), min(.9, rng.exponential(.28)) * n, rng.uniform(.08, .4))
    return x


DURETE = dict(herbe=.12, sable=.05, neige=.10, roche=1., boue=.0, eau=.08)


def ventouse(rng, h=1., douce=1.):
    """Une ventouse lâche : la peau se tend, puis l'air rentre d'un coup sous le bourrelet."""
    n = int(.05 * SR)
    t = np.arange(n) / SR
    f = rng.uniform(340, 760) * h
    x = np.sin(2 * np.pi * (f * t + f * 5 * t * t)) * np.exp(-t / rng.uniform(.005, .010)) * attaque(n, .0015)
    return x + .35 * douce * balaye(blanc(rng, n), f * 2.6, 3, "bande") * np.exp(-t / .004)


def bras(rng, sol):
    """Un bras souple se pose, colle, et se décolle ventouse après ventouse. Pas de choc : de la peau mouillée."""
    n = int(rng.uniform(.42, .56) * SR)
    y = .55 * souffle_grave(rng, n, 180, .035) + .35 * modes(rng, n, [88, 150], [.03, .02], [1, .5])
    # La peau glisse et s'étale.
    y += .8 * balaye(blanc(rng, n), courbe([(0, 420), (.3, 900), (1, 380)], n), 2.2, "bande") * courbe([(0, 0), (.12, .8), (.35, .35), (.7, .5), (1, 0)], n) * (1 + .5 * lent(rng, n, 26))
    # Le décollement court le long du bras : les grosses d'abord, les petites ensuite.
    k = int(rng.integers(5, 11) * dict(roche=1.3, neige=.7, sable=.5, eau=.6).get(sol, 1.))
    t0, d = rng.uniform(.12, .20), rng.uniform(.16, .26)
    for i in range(k):
        u = i / max(1, k - 1)
        pose(y, ventouse(rng, .8 + .8 * u), (t0 + d * u ** .8 + rng.uniform(-.008, .008)) * SR, rng.uniform(.25, .8) * (1 - .45 * u))
    return y


def pas(rng, semelle, sol):
    if semelle == "ventouse":
        m = matiere(rng, sol)
        b = bras(rng, sol)
        return suite((0, b / np.abs(b).max(), 1), (.01, m / np.abs(m).max(), dict(eau=.7, boue=.6, roche=.10).get(sol, .3)))
    c, m = choc(rng, semelle, DURETE[sol]), matiere(rng, sol)
    kc = dict(herbe=.75, sable=.55, neige=.5, roche=1., boue=.5, eau=.45)[sol]
    km = dict(sabot=1., patte=.6, griffe=.75, pied=1.1)[semelle] * dict(roche=.8).get(sol, 1.)
    # Une patte se pose sans bruit ; un sabot tranche.
    y = suite((0, c / np.abs(c).max(), kc), (rng.uniform(0, .008), m / np.abs(m).max(), km * .7))
    if sol == "roche":
        y = espace(y, rng, .12, .12, 3500)
    return y


# ---------------------------------------------------------------- corps

def lourd(rng):
    """Poids d'une grosse bête : la terre répond. Harmoniques comprises, pour les petits haut-parleurs."""
    n = int(.5 * SR)
    t = np.arange(n) / SR
    f = rng.uniform(44, 56)
    ph = 2 * np.pi * (f * t + 38 * .03 * (1 - np.exp(-t / .03)))
    x = (np.sin(ph) + .35 * np.sin(2 * ph) + .18 * np.sin(3 * ph)) * np.exp(-t / .085) * attaque(n, .003)
    return x + .45 * passe(blanc(rng, n), 70, 380) * np.exp(-t / .05)


def halete(rng, entre):
    """Une respiration : l'air entre (clair, court) ou sort (plus sourd, plus long)."""
    d = rng.uniform(.34, .44) if entre else rng.uniform(.45, .62)
    n = int(d * SR)
    x = forme(rng, n, [(120, -26), (350, -6), (620, 0), (1100, -8), (1700, -4), (2600, -14), (5000, -26), (9000, -44)])
    f = courbe([(0, 700), (.5, 2400), (1, 1100)] if entre else [(0, 1900), (.3, 1500), (1, 500)], n)
    e = courbe([(0, 0), (.45, 1), (.8, .6), (1, 0)] if entre else [(0, 0), (.14, 1), (.5, .5), (1, 0)], n)
    return balaye(x, f, .8) * e * (1 + .12 * lent(rng, n, 16))


def respiration(rng):
    a, b = halete(rng, True), halete(rng, False)
    return suite((0, a, .55), (len(a) / SR + rng.uniform(.03, .09), b, 1))


def mache(rng, quoi):
    """Deux ou trois coups de mâchoire."""
    m, t = [], 0
    for i in range(int(rng.integers(2, 4))):
        n = int(.20 * SR)
        if quoi == "herbe":
            x = grains(rng, n, courbe([(0, 100), (.25, 1700), (.7, 500), (1, 0)], n), 1000, 5200, (.0006, .003)) * .8 + balaye(blanc(rng, n), courbe([(0, 700), (.4, 1800), (1, 600)], n), 1., "bande") * courbe([(0, 0), (.3, 1), (1, 0)], n) * .35
            x += .4 * souffle_grave(rng, n, 190, .03)
        elif quoi == "chair":
            # Chair mouillée qu'on déchire, tendon qui claque.
            x = balaye(blanc(rng, n), courbe([(0, 300), (.35, 1100), (.6, 500), (1, 260)], n), 2.8, "bande") * courbe([(0, 0), (.2, 1), (.5, .5), (.7, .9), (1, 0)], n)
            f = courbe([(0, 60), (.5, 130), (1, 70)], n) * (1 + .2 * lent(rng, n, 25))
            x += .8 * np.maximum(0, np.sin(2 * np.pi * np.cumsum(f) / SR)) ** 8 * passe(blanc(rng, n), 600, 3200) * courbe([(0, 0), (.4, 1), (1, 0)], n)
            for _ in range(3):
                pose(x, bulle(rng.uniform(350, 1100), rng.uniform(.004, .01)), rng.uniform(.1, .8) * n, .25)
        else:
            # Fruit ou plante dure : ça craque net, puis ça jute.
            x = grains(rng, n, courbe([(0, 2600), (.12, 1200), (.4, 250), (1, 0)], n), 700, 4200, (.001, .006), loi=1.) * .9 + .5 * souffle_grave(rng, n, 330, .02)
            x += balaye(blanc(rng, n), courbe([(0, 500), (.5, 1300), (1, 700)], n), 2.2, "bande") * courbe([(0, 0), (.4, .4), (.7, .5), (1, 0)], n) * .4
        m.append((t, x / np.abs(x).max(), rng.uniform(.6, 1)))
        t += rng.uniform(.27, .36)
    return suite(*m)


def boit(rng):
    m, t = [], 0
    for i in range(int(rng.integers(2, 4))):
        n = int(.16 * SR)
        x = balaye(blanc(rng, n), courbe([(0, 600), (.4, 2100), (1, 900)], n), 1.4, "bande") * courbe([(0, 0), (.2, 1), (1, 0)], n) * .35
        for _ in range(3):
            pose(x, bulle(rng.uniform(420, 1500), rng.uniform(.005, .012)), rng.uniform(0, .6) * n, rng.uniform(.3, .8))
        m.append((t, x, rng.uniform(.6, 1)))
        t += rng.uniform(.2, .28)
    return suite(*m)


def impact(rng, genre):
    n = int(.45 * SR)
    t = np.arange(n) / SR
    corps = modes(rng, n, [82, 131, 205], [.055, .035, .022], [1, .7, .4], desaccord=.08) + .8 * souffle_grave(rng, n, 260, .03)
    if genre == "morsure":
        # Dents qui claquent, chair, os peut-être.
        y = .75 * corps
        c = modes(rng, int(.05 * SR), [1250, 2150, 3400, 5200], [.007, .005, .003, .002], [1, .8, .5, .3], desaccord=.08)
        pose(y, c, .004 * SR, .55)
        y += mouille(rng, n, .03, .16) * .8
        if rng.random() < .6:
            pose(y, craque(rng), rng.uniform(.03, .07) * SR, .5)
        return y
    if genre == "cornes":
        y = 1.0 * corps
        pose(y, modes(rng, int(.12 * SR), [340, 790, 1420, 2300], [.022, .014, .008, .005], [1, .8, .5, .3], desaccord=.07), 0, .7)
        pose(y, craque(rng), rng.uniform(.01, .03) * SR, .35)
        return y
    if genre == "griffes":
        y = .45 * corps
        for i in range(3):
            m = int(.10 * SR)
            r = balaye(blanc(rng, m), courbe([(0, 1800), (.4, 4800), (1, 2200)], m), 1.3, "bande") * courbe([(0, 0), (.15, 1), (1, 0)], m)
            pose(y, r, (.006 + i * rng.uniform(.012, .02)) * SR, .42)
        return y + mouille(rng, n, .05, .14) * .4
    if genre == "recu":
        return 1.0 * corps + .5 * souffle_grave(rng, n, 620, .018) + .35 * mouille(rng, n, .01, .1)
    # chute : la masse, puis les membres
    y = np.zeros(int(1.1 * SR))
    for k, (q, g) in enumerate(((0, 1), (rng.uniform(.10, .16), .7), (rng.uniform(.26, .38), .4), (rng.uniform(.45, .6), .18))):
        pose(y, lourd(rng) * .8 + .5 * np.pad(corps, (0, max(0, int(.5 * SR) - n)))[:int(.5 * SR)] * expo(int(.5 * SR), .1), q * SR, g)
    m = len(y)
    return y + passe(blanc(rng, m), 600, 4500, 1) * courbe([(0, 0), (.03, .5), (.2, .35), (.5, .12), (1, 0)], m) * (1 + .5 * lent(rng, m, 30)) * .16


def mouille(rng, n, t0, d):
    m = int(d * SR)
    x = np.zeros(n)
    pose(x, balaye(blanc(rng, m), courbe([(0, 1400), (.5, 600), (1, 350)], m), 2.6, "bande") * courbe([(0, 0), (.15, 1), (1, 0)], m), t0 * SR)
    return x


def craque(rng):
    """Os ou bois sec : une salve de ruptures très serrées."""
    n = int(.07 * SR)
    x = np.zeros(n)
    t = 0.
    while t < .05:
        m = int(.012 * SR)
        pose(x, modes(rng, m, [rng.uniform(900, 1500), rng.uniform(2100, 3600)], [.003, .0018], [1, .7]), t * SR, rng.uniform(.3, 1))
        t += rng.exponential(.006)
    return x / np.abs(x).max()


def elan(rng):
    """Le corps qui se jette : air déplacé."""
    n = int(rng.uniform(.3, .4) * SR)
    return balaye(pente(rng, n, -1), courbe([(0, 260), (.45, 1300), (1, 300)], n), 1.2, "bande") * courbe([(0, 0), (.45, 1), (.7, .5), (1, 0)], n)


# ---------------------------------------------------------------- ailes

def aile(rng, peau):
    """Un battement : l'air écrasé à l'abattée, le froissement des plumes ou la toile qui claque."""
    d = rng.uniform(.36, .46)
    n = int(d * SR)
    bas = passe(pente(rng, n, -1.6), 45, 420) * courbe([(0, 0), (.22, 1), (.5, .45), (1, 0)], n) * 1.3
    air = balaye(pente(rng, n, -.6), courbe([(0, 420), (.28, 1500), (.6, 650), (1, 300)], n), .9, "bande") * courbe([(0, 0), (.25, 1), (.6, .3), (1, 0)], n) * .8
    if peau:
        y = bas * 1.2 + air * .8
        pose(y, modes(rng, int(.12 * SR), [96, 178, 305, 520], [.03, .02, .012, .007], [1, .8, .6, .4], desaccord=.08) + .5 * souffle_grave(rng, int(.12 * SR), 900, .008), rng.uniform(.07, .1) * SR, .8)
        return y
    pl = passe(blanc(rng, n), 2200, 8000, 1) * courbe([(0, 0), (.2, .8), (.4, .4), (.62, .55), (1, 0)], n) * (1 + .6 * lent(rng, n, 60)) * .13
    return bas + air + pl


def envol(rng, peau):
    m, t = [], 0
    for i in range(4):
        m.append((t, aile(rng, peau), 1 - .15 * i))
        t += .20 + .035 * i
    return suite(*m)


# ---------------------------------------------------------------- eau

def brasse(rng):
    """Un coup de nage en surface."""
    n = int(rng.uniform(.6, .8) * SR)
    x = balaye(pente(rng, n, -.8), courbe([(0, 300), (.35, 1500), (.7, 800), (1, 350)], n), .9, "bande") * courbe([(0, 0), (.3, 1), (.6, .4), (1, 0)], n) * .9
    for _ in range(int(rng.integers(6, 12))):
        pose(x, bulle(260 * 5 ** rng.random(), rng.uniform(.006, .02)), rng.uniform(.15, .8) * n, rng.uniform(.1, .45))
    return x


def ondule(rng):
    """Sous l'eau : une nageoire pousse, tout est grave."""
    n = int(rng.uniform(.7, .95) * SR)
    x = balaye(pente(rng, n, -1.5), courbe([(0, 90), (.35, 420), (1, 110)], n), 1.1) * courbe([(0, 0), (.35, 1), (.65, .4), (1, 0)], n)
    for _ in range(int(rng.integers(0, 4))):
        pose(x, bulle(rng.uniform(180, 520), rng.uniform(.01, .03)), rng.uniform(.3, .8) * n, rng.uniform(.1, .3))
    return x


def plonge(rng):
    """La surface se referme, puis tout devient sourd : un nuage de bulles remonte."""
    a = gerbe(rng, .7, 1.3)
    n = int(1.6 * SR)
    x = np.zeros(n)
    x += .9 * modes(rng, n, [64, 103], [.12, .07], [1, .6])
    t = np.arange(n) / SR
    x += balaye(pente(rng, n, -1.3), 1600 * np.exp(-t / .22) + 170, .8) * courbe([(0, 0), (.04, 1), (.3, .5), (1, 0)], n) * 1.2
    for _ in range(46):
        u = rng.exponential(.38)
        if u < 1.4:
            pose(x, bulle(200 * 4.5 ** rng.random(), rng.uniform(.008, .028)), u * SR, rng.uniform(.08, .35))
    return suite((0, a, .8), (.02, x, 1))


def surface(rng):
    """Elle crève la surface : l'eau se soulève, ruisselle."""
    n = int(1.3 * SR)
    x = balaye(blanc(rng, n), courbe([(0, 500), (.12, 5200), (.4, 3400), (1, 1800)], n), .6) * courbe([(0, 0), (.1, 1), (.25, .5), (.6, .18), (1, 0)], n) * .4
    x += grains(rng, n, courbe([(0, 50), (.2, 700), (.6, 260), (1, 20)], n), 1500, 6500, (.0008, .0035)) * .3
    for _ in range(26):
        pose(x, bulle(420 * 4 ** rng.random(), rng.uniform(.004, .012)), min(.93, .1 + rng.exponential(.25)) * n, rng.uniform(.06, .3))
    return passe(x, 180) + .5 * modes(rng, n, [88, 140], [.07, .04], [1, .5])


def retombe(rng):
    """Une bête entière retombe à l'eau."""
    return suite((0, lourd(rng), .9), (.004, gerbe(rng, 1.2, 2.2), 1), (.12, gerbe(rng, .9, 1.), .5))


def bulles_(rng):
    n = int(.8 * SR)
    x = np.zeros(n)
    t = 0.
    while t < .62:
        pose(x, bulle(230 * 4 ** rng.random(), rng.uniform(.01, .028)), t * SR, rng.uniform(.25, 1))
        t += rng.exponential(.055)
    return x


def rampe(rng):
    """Des bras qui se traînent : peau humide sur le sol, tendue puis relâchée."""
    n = int(rng.uniform(.8, 1.05) * SR)
    g = np.clip(.5 + .7 * lent(rng, n, 5), 0, 2)
    x = balaye(blanc(rng, n), np.clip(560 + 240 * lent(rng, n, 4), 180, 1400), 1.8, "bande") * g * .8 + passe(blanc(rng, n), 180, 700, 1) * .35 * g
    for _ in range(int(rng.integers(3, 8))):
        pose(x, ventouse(rng, rng.uniform(.7, 1.3)), rng.uniform(.1, .85) * n, rng.uniform(.08, .3))
    return x * courbe([(0, 0), (.25, 1), (.75, .8), (1, 0)], n)


def jet(rng):
    """Nage par à-coups : les bras se ferment, le siphon chasse l'eau. Sous l'eau, donc sourd."""
    n = int(rng.uniform(.75, .95) * SR)
    x = balaye(pente(rng, n, -1.1), courbe([(0, 130), (.13, 1050), (.4, 520), (1, 140)], n), 1.1) * courbe([(0, 0), (.1, 1), (.3, .55), (1, 0)], n)
    x += .5 * balaye(pente(rng, n, -.8), courbe([(0, 300), (.13, 1250), (.5, 700), (1, 300)], n), 3, "bande") * courbe([(0, 0), (.1, 1), (.35, .3), (1, 0)], n)
    for _ in range(int(rng.integers(5, 11))):
        pose(x, bulle(210 * 3.5 ** rng.random(), rng.uniform(.008, .022)), rng.uniform(.12, .7) * n, rng.uniform(.08, .3))
    return x


def etreinte(rng):
    """Le coup des bras : ils claquent en se refermant, puis serrent."""
    n = int(.5 * SR)
    x = 1. * souffle_grave(rng, n, 260, .03) + .7 * modes(rng, n, [96, 170], [.04, .025], [1, .6])
    x += .9 * balaye(blanc(rng, n), courbe([(0, 1700), (.2, 700), (1, 300)], n), 1.6, "bande") * courbe([(0, 0), (.03, 1), (.25, .3), (1, 0)], n)
    for i in range(int(rng.integers(6, 12))):
        pose(x, ventouse(rng, rng.uniform(.7, 1.5)), (.05 + rng.exponential(.09)) * SR, rng.uniform(.15, .6))
    return x


def glisse(rng):
    """Ventre qui se traîne à terre."""
    n = int(.7 * SR)
    return passe(passe(blanc(rng, n), 260, 1400, 1), None, 2600, 2) * courbe([(0, 0), (.3, 1), (.55, .5), (.75, .8), (1, 0)], n) * (1 + .5 * lent(rng, n, 28)) * .5 + .7 * souffle_grave(rng, n, 150, .06)


# Nom, nombre de variantes, façon, niveau perçu, qualité.
CORPS = [
    ("lourd", 4, lourd, -20), ("respire", 5, respiration, -25),
    ("mache_herbe", 5, lambda r: mache(r, "herbe"), -25), ("mache_chair", 5, lambda r: mache(r, "chair"), -23), ("mache_fruit", 4, lambda r: mache(r, "fruit"), -23), ("boit", 5, boit, -25),
    ("morsure", 5, lambda r: impact(r, "morsure"), -18), ("cornes", 4, lambda r: impact(r, "cornes"), -18), ("griffes", 4, lambda r: impact(r, "griffes"), -19),
    ("recu", 5, lambda r: impact(r, "recu"), -18), ("chute", 4, lambda r: impact(r, "chute"), -18), ("elan", 4, elan, -26),
    ("aile_plume", 6, lambda r: aile(r, False), -23), ("aile_peau", 5, lambda r: aile(r, True), -22), ("envol_plume", 3, lambda r: envol(r, False), -20), ("envol_peau", 3, lambda r: envol(r, True), -20),
    ("brasse", 6, brasse, -24), ("ondule", 5, ondule, -25), ("plonge", 3, plonge, -19), ("surface", 3, surface, -20), ("retombe", 3, retombe, -18), ("bulles", 5, bulles_, -27), ("glisse", 4, glisse, -25),
    ("rampe", 5, rampe, -28), ("jet", 5, jet, -23), ("etreinte", 4, etreinte, -19),
]


def tout():
    for s in SEMELLES:
        for g in SOLS:
            for i in range(4):
                r = alea(f"pas {s} {g} {i}")
                yield f"pas/{s}_{g}_{i + 1}", bords(taille_queue(niveau(pas(r, s, g), {"patte": -29, "griffe": -28, "pied": -26, "ventouse": -28}.get(s, -25)), -50), .0008, .03), dict(q=1)
    for nom, k, f, l in CORPS:
        for i in range(k):
            r = alea(f"{nom} {i}")
            yield f"corps/{nom}_{i + 1}", bords(taille_queue(niveau(f(r), l), -50), .001, .04), dict(q=1)
