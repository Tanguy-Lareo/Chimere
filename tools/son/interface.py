"""
Interface : on assemble une bête avec de l'os, de la peau et de la pierre, et c'est ce qu'on entend. Aucun bip, aucune note :
des matières mates, courtes, graves. Rien ne félicite.
"""
from noyau import *
from bruitages import craque, mouille, souffle_grave, ventouse


def os(rng, f=420., d=.16, mat=1.):
    """Un os tapé contre un autre : creux, vite éteint."""
    n = int(d * SR)
    x = modes(rng, n, [f, f * 1.71, f * 2.63, f * 4.2], [.016 * mat, .010 * mat, .006 * mat, .003], [1, .7, .5, .25], desaccord=.04)
    return x + .35 * passe(blanc(rng, n), 900, 5000, 1) * expo(n, .0018)


def pierre(rng, f=260., d=.3):
    n = int(d * SR)
    x = modes(rng, n, [f, f * 2.32, f * 3.9, f * 6.1], [.020, .012, .007, .004], [1, .7, .5, .3], desaccord=.05)
    return x + .5 * souffle_grave(rng, n, f * 1.4, .014) + .25 * grains(rng, n, courbe([(0, 900), (.3, 150), (1, 0)], n), 1500, 5000, (.0004, .0018))


def racle(rng, d, f0, f1, grain=60):
    """Pierre sur pierre, ou os sur pierre : un frottement mat."""
    n = int(d * SR)
    x = balaye(blanc(rng, n), courbe([(0, f0), (1, f1)], n), 1.6, "bande") * (1 + .7 * lent(rng, n, grain))
    return passe(x, 120, 4200, 1) * courbe([(0, 0), (.15, 1), (.75, .7), (1, 0)], n)


def peau(rng, d=.22, f=520):
    """Peau tendue qu'on frotte ou qu'on applique."""
    n = int(d * SR)
    return balaye(pente(rng, n, -.7), courbe([(0, f * .6), (.3, f * 1.5), (1, f * .5)], n), 1.1, "bande") * courbe([(0, 0), (.18, 1), (.5, .4), (1, 0)], n)


def pose_os(rng):
    """Une grosse pièce s'emboîte : l'os glisse dans sa cavité, bute, et la chair se referme."""
    h = rng.uniform(.9, 1.1)
    return suite((0, racle(rng, .13, 700, 380), .5), (.11, os(rng, 300 * h, .2, 1.3), 1), (.11, souffle_grave(rng, int(.2 * SR), 130, .035), 1.1), (.145, os(rng, 215 * h, .2), .5), (.15, mouille(rng, int(.22 * SR), 0, .2), .30))


def pose_peau(rng):
    """Une pièce molle ou un détail se colle."""
    return suite((0, peau(rng, .16, 480), .6), (.05, souffle_grave(rng, int(.14 * SR), 190, .022), 1), (.07, mouille(rng, int(.16 * SR), 0, .14), .35), (.09, ventouse(rng, .8), .2))


def retire(rng):
    """On déboîte : un tendon lâche, l'os sort."""
    return suite((0, mouille(rng, int(.2 * SR), 0, .17), .35), (.07, craque(rng), .5), (.09, os(rng, 340 * rng.uniform(.9, 1.1), .16), .8), (.12, racle(rng, .16, 420, 900), .45))


def tourne_(rng):
    """Cran d'articulation, minuscule."""
    return suite((0, os(rng, rng.uniform(560, 720), .06, .5), 1), (.006, racle(rng, .05, 900, 700, 120), .35))


def refuse(rng):
    """Ça ne prend pas : deux os qui butent, sans résonance."""
    x = suite((0, os(rng, 170, .14, .7), 1), (0, souffle_grave(rng, int(.14 * SR), 100, .025), 1.2), (.105, os(rng, 150, .16, .7), .8), (.105, souffle_grave(rng, int(.14 * SR), 85, .025), 1.))
    return passe(x, None, 1500, 1)


def bouton(rng):
    return suite((0, os(rng, rng.uniform(330, 400), .1, .8), 1), (0, souffle_grave(rng, int(.08 * SR), 170, .012), .9))


def survol(rng):
    return peau(rng, rng.uniform(.07, .10), 900)


def curseur(rng):
    return racle(rng, rng.uniform(.045, .07), 620, 520, 140)


def adn(rng):
    """Un peu de l'autre passe en soi : une goutte épaisse, avalée, et un nerf d'os qui répond."""
    f = rng.uniform(190, 260)
    return espace(suite((0, bulle(f, .022, monte=.5), .9), (.03, mouille(rng, int(.3 * SR), 0, .26), .4), (.10, bulle(f * .7, .03, monte=.4), .6), (.17, os(rng, 235, .25, 2.2), .22)), rng, .35, .16, 1100, queue=.7)


def decouverte(rng):
    """Une dalle glisse sur une autre ; derrière, il y a un vide, et de l'air qui n'avait pas bougé depuis longtemps."""
    k = int(3.2 * SR)
    vide = balaye(blanc(rng, k), 108 * rng.uniform(.94, 1.06) * courbe([(0, .96), (.4, 1.04), (1, .93)], k), 22, "bande") * courbe([(0, 0), (.35, 1), (1, 0)], k)
    vide += .4 * balaye(blanc(rng, k), 300 * rng.uniform(.94, 1.06), 26, "bande") * courbe([(0, 0), (.45, 1), (1, 0)], k)
    x = suite((0, racle(rng, 1.15, 210, 330, 24), 1.), (0, passe(racle(rng, 1.15, 120, 170, 13), None, 300), 1.6), (1.12, pierre(rng, 118, .6), 1.5), (1.2, pierre(rng, 170, .4), .4), (.7, vide, 1.8))
    return espace(x, rng, 1.5, .4, 1300, queue=2.8)


def age(rng):
    """La lignée change d'âge : le sol cogne, des os se redressent les uns après les autres, puis une seule grande respiration."""
    n = int(1.1 * SR)
    t = np.arange(n) / SR
    coup = (np.sin(2 * np.pi * (46 * t + 1.6 * (1 - np.exp(-t / .03)))) + .4 * np.sin(2 * np.pi * 93 * t) + .2 * np.sin(2 * np.pi * 141 * t)) * np.exp(-t / .28) * attaque(n, .003) + .5 * passe(blanc(rng, n), 60, 420) * np.exp(-t / .07)
    m = [(0, coup, 1), (1.55, coup, .8)]
    for i in range(17):
        u = i / 16
        m.append((.35 + 2.2 * u ** 1.25 + rng.uniform(-.03, .03), os(rng, 150 * 2.4 ** u * rng.uniform(.93, 1.07), .3, 2.2 - u), .10 + .22 * u))
    k = int(2.6 * SR)
    air = forme(rng, k, [(80, -20), (230, -4), (420, 0), (800, -10), (1500, -8), (3000, -22), (8000, -46)])
    m += [(2.5, balaye(air, courbe([(0, 300), (.4, 1500), (1, 260)], k), .8) * courbe([(0, 0), (.38, 1), (.5, .5), (.62, .7), (1, 0)], k), .26), (3.1, coup, 1.1)]
    return espace(suite(*m), rng, 1.9, .4, 1000, queue=3.4)


SONS = [("pose_os", 5, pose_os, -23), ("pose_peau", 5, pose_peau, -25), ("retire", 5, retire, -25), ("tourne", 6, tourne_, -33), ("refuse", 4, refuse, -25), ("bouton", 5, bouton, -28), ("survol", 5, survol, -39),
        ("curseur", 5, curseur, -36), ("adn", 5, adn, -25), ("decouverte", 3, decouverte, -23), ("age", 2, age, -19)]


def tout():
    for nom, k, f, l in SONS:
        for i in range(k):
            yield f"interface/{nom}_{i + 1}", bords(taille_queue(niveau(f(alea(f"interface {nom} {i}")), l, -3), -50), .001, .04), dict(q=1, sr=24000 if nom in ("decouverte", "age", "adn") else 32000)
