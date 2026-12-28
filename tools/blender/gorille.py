"""Gorille à dos argenté : modèle définitif, d'après l'artwork 09 (en haut à droite). Repère commun : x gauche, y avant, z haut, sol z = 0.

Cotes relevées sur l'image (1 m = 320 px d'origine) : sommet de la crête 1,33 m, creux des reins 0,90 (y = -0,25), croupe 0,89,
yeux (0,625 ; 1,12), articulation de l'épaule 0,98, de la hanche 0,66, dessous du ventre 0,44. Avant-bras large de 0,30 m.
Peu de mèches : de grandes facettes cernées d'un trait clair (`filets`), des touffes aux coudes, aux avant-bras et aux mollets.
"""
import math

import numpy as np

from atelier import *
from atelier import _alea, _unit
from chimpanze import _ongle

A = "gorille"

# ----------------------------------------------------------------------------- robe
NOIR = srgb("#141110")
ARGENT = srgb("#978c87")       # dos, croupe, cuisse
ARGENT_OMBRE = srgb("#645853")
ARDOISE = srgb("#39353a")      # épaules, bras, tibias
ARDOISE_CLAIR = srgb("#544d54")
ARDOISE_SOMBRE = srgb("#211e20")
CRETE = srgb("#41342d")        # calotte rousse
CRETE_CLAIRE = srgb("#694d3e")
POITRINE = srgb("#3b3331")     # peau nue de la poitrine
PEAU = srgb("#4a444a")         # visage, mains, pieds
PEAU_CLAIRE = srgb("#7a7079")
PEAU_SOMBRE = srgb("#231f20")
LEVRE = srgb("#5c5359")
ONGLE = srgb("#3b3335")
OS_CLAIR = srgb("#b3a68c")

# ----------------------------------------------------------------------------- articulations
HANCHE, GENOU, CHEVILLE = (0.175, -0.480, 0.685), (0.175, -0.405, 0.410), (0.175, -0.580, 0.130)
EPAULE, COUDE, POIGNET = (0.275, 0.360, 0.980), (0.275, 0.285, 0.660), (0.275, 0.425, 0.215)
COU, TETE = (0, 0.220, 1.040), (0, 0.440, 1.110)
QUEUE, CORPS = (0, -0.665, 0.740), (0, -0.040, 0.800)
MACHOIRE = (0, 0.545, 1.010)
OEIL = (0.0455, 0.6540, 1.1200)
OREILLE = (0.124, 0.505, 1.130)
DOS, PENTE, ECHELLE_DOS = (0, -0.080, 0.960), 34.0, (0.95, 0.80, 1.0)


def _al(p, graine):
    return 0.5 + 0.5 * _alea(Vector(p), graine)


def robe(p, n=None):
    """Couleur du pelage, la même fonction pour toutes les pièces : argent derrière les épaules, ardoise ailleurs."""
    x, y, z = abs(p[0]), p[1], p[2]
    a = _al(p, 4)
    # argent : reins, flancs, croupe et cuisses ; il remonte en pointe jusqu'à la nuque
    bord = 0.33 - 0.22 * pas(0.06, 0.20, x)
    arg = min(pas(0.05, -0.05, y - bord), pas(0.38, 0.47, z + 0.05 * (a - 0.5)))
    dessous = pas(0.74, 0.54, z - 0.25 * (y + 0.10)) if y > -0.40 else 0.55 * pas(0.62, 0.42, z)
    c = mix(mix(ARGENT, ARGENT_OMBRE, 0.25 * a), ARGENT_OMBRE, 0.85 * dessous)
    c = mix(c, NOIR, 0.55 * pas(0.56, 0.46, z) * pas(-0.44, -0.36, y))
    s = mix(ARDOISE, ARDOISE_CLAIR, 0.55 * pas(0.92, 1.10, z) + 0.25 * a)
    s = mix(s, ARDOISE_SOMBRE, 0.55 * pas(0.50, 0.24, z) + 0.15 * (1 - a))
    c = mix(s, c, arg)
    # poitrine nue, sous la gorge
    nu = pas(0.16, 0.11, x) * pas(0.24, 0.32, y) * pas(0.98, 0.92, z)
    c = mix(c, POITRINE, nu)
    return mix(c, NOIR, 0.62 * _creux_ombre(p))


def _creux_ombre(p):
    """0 à 1 : flanc sous l'aisselle, aine, cou sous la mâchoire ; l'artwork y peint une ombre franche."""
    x, y, z = abs(p[0]), p[1], p[2]
    flanc = pas(0.30, 0.24, x) * pas(0.02, 0.12, y) * pas(0.40, 0.30, y) * pas(0.92, 0.80, z)
    cou_ = pas(0.36, 0.44, y) * pas(1.02, 0.96, z) * pas(0.84, 0.90, z) * pas(0.17, 0.12, x)
    return max(flanc, cou_)


# ----------------------------------------------------------------------------- tronc
def tronc():
    v = Volume()
    v.ell((0, 0.160, 0.860), (0.250, 0.260, 0.265), k=0, pitch=35)                                  # cage
    v.ell((0, -0.140, 0.665), (0.236, 0.300, 0.228), k=0.07, pitch=28)                               # ventre rond
    v.ell((0, -0.480, 0.715), (0.185, 0.195, 0.195), k=0.07, pitch=10)                               # bassin
    v.ell((0.100, 0.170, 1.010), (0.150, 0.200, 0.115), k=0.06, pitch=38)                            # trapèzes
    v.ell((0.225, 0.330, 0.960), (0.135, 0.150, 0.160), k=0.04, pitch=10)                            # épaule
    v.ell((0.095, 0.390, 0.810), (0.115, 0.095, 0.150), k=0.025, pitch=20)                           # pectoral
    v.ell((0.110, -0.560, 0.660), (0.110, 0.125, 0.155), k=0.03)                                     # fesse
    v.chain([((0, -0.55, 0.840), 0.078), ((0, -0.30, 0.850), 0.088), ((0, -0.02, 1.010), 0.110), ((0, 0.17, 1.100), 0.120)], k=0.07)   # échine
    return v


def encolure():
    v = Volume()
    v.chain([((0, 0.140, 1.030), 0.168), ((0, 0.320, 1.130), 0.158), ((0, 0.370, 1.160), 0.108)], k=0)
    v.chain([((0.140, 0.190, 1.020), 0.105), ((0.062, 0.320, 1.095), 0.088)], k=0.05)                # trapèzes
    v.chain([((0, 0.360, 0.960), 0.105), ((0, 0.500, 0.990), 0.090)], k=0.06)                       # gorge
    return v


_tout = None


def ensemble():
    """Forme de l'animal monté : les touffes s'y posent, pas sur une pièce que sa voisine recouvre."""
    global _tout
    if _tout is None:
        _tout = tronc()
        _tout.ajoute(encolure(), 0.04)
        _tout.ajoute(crane(), 0.02)
        _tout.ajoute(epaule_haut(), 0.03)
        _tout.ajoute(cuisse(), 0.03)
    return _tout


def corps():
    return filets(fini(tronc(), 330, 0.0110, robe, doux=1.0, regul=0.30, nuance=0.13))


def cou():
    return filets(fini(encolure(), 120, 0.0100, robe, doux=0.9, regul=0.25, nuance=0.12))


# ----------------------------------------------------------------------------- tête
_levre = courbe([(0.44, 0.860), (0.53, 0.880), (0.565, 0.910), (0.600, 0.950), (0.632, 0.9715), (0.675, 0.9800), (0.705, 0.9870), (0.74, 0.9890)])


def lev(y):
    return float(_levre(y))


def crane():
    v = Volume()
    v.ell((0, 0.485, 1.150), (0.121, 0.135, 0.128), k=0)                                              # boîte crânienne
    v.chain([((0, 0.612, 1.205), 0.056), ((0, 0.555, 1.246), 0.072), ((0, 0.465, 1.264), 0.080), ((0, 0.360, 1.215), 0.090)], k=0.060)  # crête sagittale
    v.ell((0.064, 0.510, 1.045), (0.078, 0.105, 0.118), k=0.04)                                       # joue, masséter
    v.ell((0.052, 0.545, 0.955), (0.066, 0.075, 0.062), k=0.03)                                       # bajoue, devant laquelle bouge le menton
    v.ell((0, 0.605, 1.085), (0.088, 0.060, 0.095), k=0.025)                                          # plan de la face
    v.chain([((0, 0.658, 1.150), 0.022), ((0.046, 0.664, 1.166), 0.0275), ((0.088, 0.642, 1.166), 0.0260), ((0.113, 0.596, 1.135), 0.0190), ((0.112, 0.568, 1.095), 0.0150)], k=0.016)  # arcade
    v.chain([((0.050, 0.640, 1.083), 0.0190), ((0.082, 0.612, 1.090), 0.0190), ((0.104, 0.580, 1.105), 0.015)], k=0.015)   # pommette
    v.ell((0, 0.650, 1.012), (0.072, 0.062, 0.050), k=0.03)                                           # museau
    v.ell((0.018, 0.676, 1.002), (0.044, 0.034, 0.028), k=0.015)                                      # lèvre haute
    v.ell((0, 0.668, 1.078), (0.030, 0.028, 0.048), k=0.015)                                          # arête du nez
    v.ell((0.0280, 0.690, 1.0560), (0.0330, 0.0250, 0.0310), k=0.008)                                  # ailes du nez, en cœur
    v.cut_ell((0.0480, 0.6850, 1.1200), (0.0320, 0.0300, 0.0175), k=0.012, pitch=-8)                  # orbite
    v.tranche(lambda p: p[..., 2] - _levre(p[..., 1]), k=0.003)
    v.plane((0, 0.360, 1.10), (0, -1, 0), k=0.02)
    return v


def _face(p):
    """Masque de peau nue, distance approchée (positif = nu)."""
    x = abs(p[0])
    haut = 1.1880 - 0.10 * max(0.0, 0.020 - x) - 1.2 * max(0.0, x - 0.094)
    cote = float(np.interp(p[2], [0.90, 0.98, 1.05, 1.09, 1.12, 1.17], [0.072, 0.076, 0.080, 0.098, 0.122, 0.122])) - x
    return min(haut - p[2], cote, p[1] - 0.572)


def visage(p):
    """Peau du visage : arcade claire, orbites noires, nez et lèvres luisants."""
    x, y, z = abs(p[0]), p[1], p[2]
    c = mix(PEAU, PEAU_SOMBRE, 0.45 * pas(0.050, 0.085, x) * pas(1.10, 1.06, z))
    c = mix(c, PEAU_CLAIRE, pas(1.138, 1.156, z + 0.45 * max(0.0, x - 0.07)) * (0.95 - 0.35 * pas(0.018, 0.004, x)))
    orb = pas(0.046, 0.024, math.hypot((x - 0.050) * 0.80, (z - 1.1210) * 1.35))
    c = mix(c, mix(PEAU_SOMBRE, NOIR, 0.55), orb)
    nez = pas(0.062, 0.046, x) * pas(1.105, 1.080, z) * pas(1.018, 1.030, z)
    c = mix(c, PEAU_CLAIRE, 0.70 * nez)
    c = mix(c, PEAU, 0.8 * pas(1.030, 1.015, z))
    if z < lev(y) + 0.0130 and y > 0.630:
        c = LEVRE
    return c


def calotte(p):
    """Pelage de la tête : roux sur la crête, ardoise aux joues et à la nuque."""
    a = _al(p, 9)
    c = robe((0.22, max(p[1], 0.30), p[2]))
    c = mix(c, mix(ARDOISE, POITRINE, 0.5 * a), 0.5)
    r = pas(1.165, 1.225, p[2] + 0.10 * (p[1] - 0.50) + 0.03 * (a - 0.5)) * pas(0.33, 0.40, p[1])
    r *= 1 - 0.8 * pas(0.062, 0.088, abs(p[0]) + 0.25 * (1.21 - p[2]))
    c = mix(c, mix(CRETE, CRETE_CLAIRE, 0.75 * a), r)
    return mix(c, ARDOISE_SOMBRE, 0.55 * pas(1.02, 0.94, p[2]))


def tete():
    v = crane()

    def coul(p, n):
        if p.z < lev(p.y) + 0.0026 and (p.y > 0.630 or (n.z < -0.7 and p.y > 0.595)):
            return NOIR
        return visage(p) if _face(p) > 0 else calotte(p)
    m = fini(v, 820, 0.0042, coul, doux=1.2, nuance=0.045, regul=0.15,
             limites=[(lambda p: p.z - lev(p.y) - 0.0026, 0.2, 0.02), (_face, 0.2, 0.018)])
    filets(m)
    for k, (idx, _) in enumerate(m.f):                                   # le trait clair s'arrête au visage nu
        if k in m.fc and (_face(sum((m.v[i] for i in idx), Vector()) / 3) > 0 or max(m.v[i].z for i in idx) < 1.13):
            m.fc[k] = tuple(m.fc[k][:3])
    trait = mix(PEAU, PEAU_SOMBRE, 0.8)
    q = [v.poser(a) for a in lisse(((0.0400, 0.708, 1.0590), (0.0310, 0.715, 1.0610), (0.0200, 0.716, 1.0550), (0.0085, 0.708, 1.0430)), 3)]
    k = [0.45, 0.75, 0.95, 1.05, 1.08, 1.05, 0.95, 0.80, 0.60, 0.35]
    m.add(lisere([a - n * 0.0075 for a, n in q], [0.0100 * 1.20 * k[min(9, round(i * 9 / (len(q) - 1)))] for i in range(len(q))], mix(NOIR, (0, 0, 0), 0.4), mat=DUR, n=5).both())
    for pts, r, col in ((((0.040, 0.690, 1.0920), (0.0580, 0.690, 1.0800), (0.0650, 0.685, 1.0580), (0.0560, 0.690, 1.0340), (0.038, 0.700, 1.0230)), 0.0020, trait),       # aile du nez
                        (((0.020, 0.680, 1.0980), (0.040, 0.680, 1.0930), (0.060, 0.660, 1.0960), (0.078, 0.640, 1.1060)), 0.0018, trait),   # cerne
                        (((0.007, 0.700, 1.1820), (0.006, 0.700, 1.1650), (0.010, 0.690, 1.1450)), 0.0018, trait)):                          # plis du front
        q = [v.poser(a) for a in lisse(pts, 2)]
        m.add(lisere([a - n * r * 0.2 for a, n in q], [r * x for x in [0.4] + [1.0] * (len(q) - 2) + [0.4]], col, mat=DUR, n=4).both())
    d = Geo()                                                             # dents, à l'abri derrière la lèvre
    for x, w in ((0.0070, 0.0068), (0.0210, 0.0062)):
        d.add(griffe((x, 0.6800, 0.9940), (x, 0.6820, 0.9740), w, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0), plat=1.0, courbe_=0.1))
    d.add(griffe((0.0370, 0.6660, 0.9940), (0.0385, 0.6720, 0.9530), 0.0085, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0)))
    m.add(d.both())
    return m


def bouche():
    v = Volume()
    v.chain([((0.066, 0.540, 0.965), 0.046), ((0.054, 0.605, 0.938), 0.046), ((0.018, 0.645, 0.925), 0.046)], k=0)
    v.ell((0, 0.640, 0.915), (0.050, 0.048, 0.040), k=0.03)                                           # menton
    v.ell((0.012, 0.667, 0.9710), (0.049, 0.040, 0.0170), k=0.012)                                    # lèvre du bas
    v.ell((0.030, 0.605, 0.975), (0.056, 0.070, 0.030), k=0.012)                                     # monte jusqu'à la lèvre du haut
    v.tranche(lambda p: _levre(p[..., 1]) + 0.0020 + 0.010 * np.clip((0.640 - p[..., 1]) / 0.05, 0, 1) - p[..., 2], k=0.002)

    def coul(p, n):
        if n.z > 0.75 and p.z > lev(p.y) - 0.001 and abs(p.x) < 0.052 and p.y < 0.690:
            return NOIR
        if p.z > lev(p.y) - 0.0095 and p.y > 0.625:
            return LEVRE
        c = mix(PEAU, ARDOISE_SOMBRE, 0.30 + 0.4 * _al(p, 2))
        return mix(c, NOIR, 0.35 * pas(0.93, 0.89, p.z))
    m = fini(v, 230, 0.0045, coul, doux=0.6, nuance=0.12, limites=[lambda p: p.z - lev(p.y) + 0.0095])
    d = griffe((0.0075, 0.6700, 0.9600), (0.0075, 0.6710, 0.9830), 0.0070, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0), plat=1.0, courbe_=0.0)
    d.add(griffe((0.0280, 0.6620, 0.9600), (0.0290, 0.6670, 0.9930), 0.0078, col=OS_CLAIR, pointe=OS_CLAIR, haut=(0, 1, 0)))
    m.add(d.both())
    return m


def yeux():
    """Œil gauche : braise ambre au fond d'une orbite noire, paupière haute qui tombe."""
    dehors = [(0.0235, -0.0060), (0.0155, 0.0050), (0.0045, 0.0105), (-0.0070, 0.0115), (-0.0175, 0.0075), (-0.0235, 0.0005), (-0.0165, -0.0105), (-0.0045, -0.0145), (0.0070, -0.0140), (0.0165, -0.0110)]
    # la paupière coupe le tiers haut de l'iris et descend vers le nez
    dedans = [(0.0145, -0.0042), (0.0105, -0.0002), (0.0035, 0.0020), (-0.0045, 0.0032), (-0.0110, 0.0026), (-0.0142, -0.0008), (-0.0100, -0.0062), (-0.0030, -0.0082), (0.0042, -0.0080), (0.0105, -0.0062)]
    return oeil_amande(0.0156, srgb("#c0741e"), srgb("#4a240b"), dehors, dedans, mix(PEAU_SOMBRE, NOIR, 0.55), reflet=0.20, pupille=0.50, galbe=11.0)


def oreilles():
    """Petite oreille ronde plaquée au crâne : ourlet, gouttière, conque noire."""
    b = math.radians(28)
    n, w = np.array((math.cos(b), math.sin(b), 0.0)), np.array((math.sin(b), -math.cos(b), 0.0))
    c, h = np.array(OREILLE) + w * 0.010 + n * 0.008, np.array((0.0, -0.12, 0.993))
    N = 14

    def P(rho, j, d, dx=0.0):
        a = 2 * math.pi * j / N
        u, v_ = math.cos(a), math.sin(a)
        return tuple(c + w * (u * 0.0265 * rho + dx) + h * v_ * 0.037 * rho + n * (d + 0.006 * max(0.0, u) * rho))
    secs = [[P(0.40, j, -0.026, -0.008) for j in range(N)], [P(0.80, j, -0.014) for j in range(N)], [P(1.0, j, 0.000) for j in range(N)],
            [P(0.92, j, 0.0060) for j in range(N)], [P(0.76, j, -0.004) for j in range(N)], [P(0.58, j, 0.0015) for j in range(N)],
            [P(0.40, j, -0.010, -0.003) for j in range(N)], [P(0.15, j, -0.014, -0.004) for j in range(N)]]
    m = cage(secs)
    tons = [PEAU, PEAU, PEAU_CLAIRE, mix(PEAU, PEAU_SOMBRE, 0.4), mix(PEAU, PEAU_CLAIRE, 0.4), PEAU_SOMBRE, NOIR]
    for k in range(len(m.f)):
        i = k // (2 * N)
        t = tons[i] if i < len(tons) else (PEAU if k < 2 * N * len(tons) + N else NOIR)
        ce = sum((m.v[q] for q in m.f[k][0]), Vector()) / 3
        m.fc[k] = tuple(min(1.0, x * (1 + 0.08 * _alea(ce, 6))) for x in t[:3])
    return m


# ----------------------------------------------------------------------------- mains et pieds
def _peau(p, n, z0, z1):
    c = mix(mix(PEAU, PEAU_SOMBRE, 0.35), PEAU_CLAIRE, 0.12 * max(0.0, n.z) + 0.12 * _al(p, 8))
    return mix(c, ARDOISE_SOMBRE, 0.60 * pas(z0, z1, p.z) + 0.55 * pas(0.014, 0.003, p.z))


def main_poing(x):
    """Énorme main en appui sur les phalanges : quatre doigts repliés comme des poutres, pouce court devant l'index."""
    y = POIGNET[1]
    v = Volume(sym=False)
    v.chain([((x, y - 0.010, 0.265), 0.080), ((x, y, 0.190), 0.072)], k=0, sx=1.12)
    v.chain([((x, y + 0.002, 0.190), 0.058), ((x, y + 0.016, 0.132), 0.046)], k=0.03, sx=1.90)              # dos de la main
    v.ell((x, y - 0.016, 0.095), (0.080, 0.036, 0.058), k=0.02)                                              # paume
    doigts = [(0.0880, -0.018, 0.0250), (0.0300, 0.002, 0.0285), (-0.0300, 0.006, 0.0290), (-0.0880, -0.004, 0.0268)]
    for dx, dy, r in doigts:
        v.chain([((x + dx * 0.94, y + 0.028 + dy, 0.130), r * 0.98), ((x + dx, y + 0.044 + dy, 0.080), r * 1.03), ((x + dx, y + 0.040 + dy, 0.042), r * 1.06),
                 ((x + dx, y - 0.012 + dy, 0.0265), r * 0.94)], k=0.0008)
    for a, b in zip(doigts, doigts[1:]):
        m = x + (a[0] + b[0]) / 2
        v.cut_chain([((m, y + 0.060 + a[1], 0.128), 0.0010), ((m, y + 0.068 + a[1], 0.088), 0.0070), ((m, y + 0.060 + a[1], 0.025), 0.0095), ((m, y - 0.026, 0.005), 0.0080)], k=0.003, sx=0.8)
    v.chain([((x - 0.072, y - 0.004, 0.200), 0.0330), ((x - 0.122, y + 0.006, 0.142), 0.0270), ((x - 0.138, y + 0.034, 0.082), 0.0240), ((x - 0.116, y + 0.066, 0.045), 0.0205)], k=0.005)
    v.plane((0, 0, 0.0012), (0, 0, -1), k=0.002)

    def coul(p, n):
        e = min(abs(p.x - x - (a[0] + b[0]) / 2) for a, b in zip(doigts, doigts[1:]))
        c = _peau(p, n, 0.160, 0.230)
        return mix(c, mix(PEAU_SOMBRE, NOIR, 0.65), 0.9 * pas(0.0115, 0.0060, e) * pas(0.132, 0.108, p.z) * pas(0.0, 0.020, p.y - y))
    m = fini(v, 640, 0.0040, coul, doux=0.0, regul=0.0, nuance=0.10)
    # manchette : le poil du poignet descend sur le dos de la main
    L = [((x + a, y + 0.07, z), (x + a * 1.18, y + 0.084 - abs(a) * 0.35, z - l), 0.092, (ARDOISE_SOMBRE, mix(ARDOISE, ARDOISE_CLAIR, t)))
         for a, z, l, t in ((-0.040, 0.275, 0.115, 0.3), (0.050, 0.275, 0.120, 0.1), (0.006, 0.255, 0.112, 0.5), (0.090, 0.255, 0.105, 0.0))]
    m.add(touffe(v, L, graine=6, leve=0.02, epais=0.12, colle=0.0, enfonce=0.006, forme="meche_courte"))
    return m


def pied(x):
    """Pied large et plat : talon, quatre orteils courts et épais, gros orteil écarté vers l'intérieur."""
    y = CHEVILLE[1]
    v = Volume(sym=False)
    v.chain([((x, y, 0.165), 0.066), ((x, y - 0.006, 0.105), 0.062)], k=0)
    v.ell((x, y - 0.034, 0.048), (0.050, 0.062, 0.050), k=0.025)                                             # talon
    v.chain([((x, y + 0.014, 0.100), 0.056), ((x + 0.008, y + 0.130, 0.055), 0.042)], k=0.035, sx=1.60)      # cou-de-pied
    orteils = [(0.0820, 0.216, 0.0205), (0.0340, 0.248, 0.0230), (-0.0140, 0.258, 0.0235), (-0.0620, 0.248, 0.0228)]
    for dx, L, r in orteils:
        v.chain([((x + dx * 0.82, y + 0.120, 0.058), r * 1.08), ((x + dx, y + L - 0.066, 0.056), r * 1.06), ((x + dx * 1.06, y + L - 0.014, 0.0240), r)], k=0.0012)
    v.chain([((x - 0.040, y + 0.050, 0.060), 0.040), ((x - 0.092, y + 0.120, 0.046), 0.0300), ((x - 0.116, y + 0.190, 0.0260), 0.0250)], k=0.010)
    v.plane((0, 0, 0.0012), (0, 0, -1), k=0.002)
    m = fini(v, 480, 0.0042, lambda p, n: _peau(p, n, 0.090, 0.150), doux=0.3, regul=0.05, nuance=0.10)
    for dx, L, r in orteils:
        q, n = v.poser((x + dx * 1.06, y + L - 0.006, 0.046))
        m.add(_ongle(q + n * 0.0008, (dx * 0.2, 1.0, -0.75), n, 0.0200, 0.0230, ONGLE))
    q, n = v.poser((x - 0.118, y + 0.198, 0.050))
    m.add(_ongle(q + n * 0.0008, (-0.25, 1.0, -0.45), n, 0.0225, 0.0260, ONGLE))
    return m


# ----------------------------------------------------------------------------- membres
def epaule_haut():
    x = EPAULE[0]
    u = Volume(sym=False)
    u.ell((x + 0.012, 0.350, 0.935), (0.135, 0.150, 0.165), k=0)                                              # deltoïde
    u.chain([((x + 0.004, 0.335, 0.860), 0.130), ((x, 0.292, 0.680), 0.108)], k=0.05)
    u.ell((x + 0.004, 0.260, 0.780), (0.098, 0.090, 0.140), k=0.03, pitch=12)                                # triceps
    u.ell((x - 0.004, 0.385, 0.790), (0.092, 0.080, 0.120), k=0.025, pitch=12)                               # biceps
    return u


def avant():
    x = EPAULE[0]
    haut = filets(fini(epaule_haut(), 150, 0.0095, robe, doux=0.9, regul=0.25, nuance=0.14))
    b = Volume(sym=False)
    b.chain([((x, 0.290, 0.665), 0.112), ((x, 0.325, 0.540), 0.150), ((x, 0.372, 0.390), 0.122), ((x, 0.405, 0.285), 0.092), ((x, 0.420, 0.210), 0.080)], k=0)
    b.ell((x + 0.030, 0.320, 0.560), (0.134, 0.138, 0.145), k=0.03, pitch=16)                                # massue de l'avant-bras
    b.ell((x - 0.010, 0.255, 0.620), (0.080, 0.070, 0.090), k=0.03)                                          # pointe du coude
    bas = filets(fini(b, 150, 0.0090, robe, doux=0.9, regul=0.25, nuance=0.14))
    # grandes touffes : coude, puis deux rangs qui ceignent le bas de l'avant-bras
    L = []
    cy = lambda z: float(np.interp(z, [0.21, 0.285, 0.39, 0.54], [0.420, 0.405, 0.372, 0.325]))
    cr = lambda z: float(np.interp(z, [0.21, 0.285, 0.39, 0.54], [0.086, 0.100, 0.132, 0.156]))
    for z0, z1, W, angles, t in ((0.470, 0.300, 0.150, (20, 75, 135, 185, 240, 300), 0.42), (0.350, 0.205, 0.120, (-5, 50, 105, 160, 215, 270, 325), 0.22)):
        for i, a in enumerate(angles):
            a = math.radians(a)
            dz = 0.022 * math.sin(i * 2.3)
            q0, q1 = z0 + dz, z1 + 1.4 * dz
            L.append(((x + cr(q0) * math.cos(a), cy(q0) + cr(q0) * math.sin(a), q0), (x + (cr(q1) + 0.020) * math.cos(a), cy(q1) + (cr(q1) + 0.020) * math.sin(a), q1), W,
                      (mix(ARDOISE_SOMBRE, ARDOISE, 0.45), mix(ARDOISE, ARDOISE_CLAIR, t + 0.25 * math.sin(i * 1.7)))))
    L += [((x + s, 0.200, 0.640 - 0.02 * abs(s) / 0.05), (x + s * 1.2, 0.160, 0.485), 0.110, (ARDOISE_SOMBRE, mix(ARDOISE, ARDOISE_CLAIR, 0.3))) for s in (-0.045, 0.050)]
    bas.add(touffe(b, L, graine=4, leve=0.02, epais=0.13, colle=0.0, enfonce=0.010, forme="meche"))
    return haut, bas, main_poing(x)


def cuisse():
    x = HANCHE[0]
    u = Volume(sym=False)
    u.ell((x + 0.010, -0.500, 0.650), (0.122, 0.170, 0.180), k=0)
    u.chain([((x + 0.006, -0.450, 0.580), 0.128), ((x + 0.002, -0.412, 0.415), 0.100)], k=0.05)
    u.ell((x + 0.006, -0.550, 0.545), (0.092, 0.088, 0.135), k=0.04, pitch=16)                               # arrière de la cuisse
    return u


def arriere():
    x = HANCHE[0]
    u = cuisse()
    haut = filets(fini(u, 140, 0.0095, robe, doux=0.9, regul=0.25, nuance=0.13))
    b = Volume(sym=False)
    b.chain([((x, -0.412, 0.405), 0.098), ((x, -0.472, 0.290), 0.098), ((x, -0.542, 0.195), 0.076), ((x, -0.575, 0.140), 0.066)], k=0)
    b.ell((x + 0.006, -0.515, 0.300), (0.088, 0.080, 0.105), k=0.03, pitch=-24)                              # mollet
    bas = filets(fini(b, 120, 0.0085, robe, doux=0.9, regul=0.25, nuance=0.14))
    L = []
    for i, a in enumerate((-20, 40, 100, 165, 225, 285)):
        a = math.radians(a)
        dz = 0.018 * math.sin(i * 2.1)
        L.append(((x + 0.092 * math.cos(a), -0.505 + 0.092 * math.sin(a), 0.265 + dz), (x + 0.092 * math.cos(a), -0.560 + 0.092 * math.sin(a), 0.130 + 1.5 * dz), 0.110,
                  (ARDOISE_SOMBRE, mix(ARDOISE, ARDOISE_CLAIR, 0.15 + 0.25 * math.sin(i * 1.9)))))
    bas.add(touffe(b, L, graine=5, leve=0.02, epais=0.13, colle=0.0, enfonce=0.010, forme="meche"))
    return haut, bas, pied(x)


# ----------------------------------------------------------------------------- pièces
def animal(seulement=None):
    a = Animal(A)
    regard = a.pose("yeux", OEIL, yaw=74, pitch=0, roll=-4)
    veut = lambda t: not seulement or t in seulement
    if veut("corps"):
        a.piece("corps", CORPS, [("Corps", corps(), CORPS, None)], [
            ("Anchor_cou", COU), ("Anchor_queue", QUEUE), ("Anchor_dos", DOS, None, dict(pitch=PENTE, scale=ECHELLE_DOS)),
            ("Anchor_avant_L", EPAULE), ("Anchor_arriere_L", HANCHE)])
    if veut("cou"):
        a.piece("cou", COU, [("Cou", cou(), COU, None)], [("Anchor_tete", TETE)])
    if veut("tete"):
        a.piece("tete", TETE, [("Tete", tete(), TETE, None)], [
            ("Anchor_bouche", MACHOIRE), ("Anchor_yeux_L", OEIL, None, regard), ("Anchor_oreilles_L", OREILLE)])
    if veut("bouche"):
        a.piece("bouche", MACHOIRE, [("Jaw", bouche(), MACHOIRE, None)])
    if veut("yeux"):
        a.piece("yeux", (0, 0, 0), [("Oeil", yeux(), (0, 0, 0), None)])
    if veut("oreilles"):
        a.piece("oreilles", OREILLE, [("Oreille", oreilles(), OREILLE, None)])
    if veut("avant"):
        h, b, p = avant()
        a.piece("avant", EPAULE, [("Upper", h, EPAULE, None), ("Lower", b, COUDE, "Upper"), ("Foot", p, POIGNET, "Lower")],
                [("FootTip", (EPAULE[0], POIGNET[1] + 0.050, 0.0), "Foot")])
    if veut("arriere"):
        h, b, p = arriere()
        a.piece("arriere", HANCHE, [("Upper", h, HANCHE, None), ("Lower", b, GENOU, "Upper"), ("Foot", p, CHEVILLE, "Lower")],
                [("FootTip", (HANCHE[0], CHEVILLE[1] + 0.070, 0.0), "Foot")])
    return a


def pieces():
    # pas de queue : pièce vide ; pas de pièce dos : l'argent fait partie du corps
    return animal().pieces
