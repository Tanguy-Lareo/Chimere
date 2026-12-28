"""Noyau de synthèse : enveloppes, bruits, résonateurs, source glottique, mise à niveau et écriture.

Tout le son de Chimère sort d'ici : aucun échantillon enregistré, seulement du calcul. Chaque son a sa graine : la
même commande redonne les mêmes fichiers.
"""
import os, subprocess, tempfile, zlib
import numpy as np
from numba import njit
from scipy import signal
from scipy.interpolate import CubicSpline
from scipy.ndimage import maximum_filter1d, uniform_filter1d
import soundfile as sf

SR = 44100
RACINE = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SORTIE = os.path.join(RACINE, "game", "sons")


def alea(nom):
    """Générateur propre à un nom : ajouter un son ne change pas les autres."""
    return np.random.default_rng(zlib.crc32(nom.encode()))


def db(x):
    return 10 ** (x / 20)


# ---------------------------------------------------------------- courbes et enveloppes

def courbe(points, n, doux=0.02):
    """Courbe par points (temps de 0 à 1, valeur), aux angles adoucis."""
    t, v = zip(*points)
    m = min(n, 1500)                       # calculée grossièrement, puis étirée : une courbe est lente par nature
    y = np.interp(np.linspace(0, 1, m), t, v)
    k = int(m * doux)
    if k > 2:
        w = np.hanning(k + 2)[1:-1]
        y = np.convolve(np.pad(y, (k, k), mode="edge"), w / w.sum(), "same")[k:-k]
    return y if m == n else np.interp(np.linspace(0, m - 1, n), np.arange(m), y)


def lent(rng, n, freq, sr=SR):
    """Dérive lente et douce, d'écart type 1 environ : bruit filtré sous « freq »."""
    m = max(8, int(n / sr * freq * 2) + 8)
    return CubicSpline(np.arange(m), rng.standard_normal(m) * 0.9)(np.linspace(1, m - 2, n))


def expo(n, tau, sr=SR):
    return np.exp(-np.arange(n) / (tau * sr))


def attaque(n, a, sr=SR):
    k = max(1, int(a * sr))
    e = np.ones(n)
    e[:min(k, n)] = np.sin(np.linspace(0, np.pi / 2, k))[:n] ** 2
    return e


# ---------------------------------------------------------------- bruits et filtres

def blanc(rng, n):
    return rng.standard_normal(n)


def pente(rng, n, expo_=-1.0, bas=20., sr=SR):
    """Bruit de pente spectrale donnée (−1 : rose, −2 : brun), périodique sur n : il boucle sans raccord."""
    f = np.fft.rfftfreq(n, 1 / sr)
    a = np.zeros_like(f)
    ok = f >= bas
    a[ok] = (f[ok] / 1000.) ** (expo_ / 2)
    x = np.fft.irfft(a * np.exp(2j * np.pi * rng.random(len(f))) * np.sqrt(-2 * np.log(rng.random(len(f)) + 1e-12)), n)
    return x / x.std()


def forme(rng, n, points, sr=SR):
    """Bruit au spectre dessiné : points (Hz, dB). Périodique sur n."""
    f = np.fft.rfftfreq(n, 1 / sr)
    x, y = zip(*points)
    g = np.interp(np.log(np.maximum(f, 1.)), np.log(x), y, left=-120, right=-120)
    s = 10 ** (g / 20) * np.exp(2j * np.pi * rng.random(len(f))) * np.sqrt(-2 * np.log(rng.random(len(f)) + 1e-12))
    s[0] = 0
    x = np.fft.irfft(s, n)
    return x / x.std()


def passe(x, bas=None, haut=None, ordre=2, sr=SR):
    """Passe-bande (l'un des bords peut manquer)."""
    if bas and haut:
        sos = signal.butter(ordre, [bas, min(haut, sr * 0.49)], "band", fs=sr, output="sos")
    elif bas:
        sos = signal.butter(ordre, bas, "high", fs=sr, output="sos")
    else:
        sos = signal.butter(ordre, min(haut, sr * 0.49), "low", fs=sr, output="sos")
    return signal.sosfilt(sos, x)


def tourne(x, bas=None, haut=None, ordre=2, sr=SR):
    """Comme <passe>, mais sur un son en boucle : on filtre deux tours et on garde le second."""
    return passe(np.concatenate([x, x]), bas, haut, ordre, sr)[len(x):]


@njit(cache=True)
def _balaye(x, fc, q, sr, mode):
    """Filtre d'état variable (TPT) : la coupure bouge à chaque échantillon sans souffler ni claquer."""
    y = np.empty_like(x)
    a = 0.0
    b = 0.0
    for i in range(len(x)):
        g = np.tan(np.pi * min(fc[i], sr * 0.45) / sr)
        k = 1.0 / q[i]
        h = 1.0 / (1.0 + g * (g + k))
        v3 = x[i] - b
        v1 = h * a + g * h * v3
        v2 = b + g * v1
        a = 2 * v1 - a
        b = 2 * v2 - b
        y[i] = v2 if mode == 0 else v1 * k if mode == 1 else x[i] - k * v1 - v2
    return y


def balaye(x, fc, q=0.7, mode="bas", sr=SR):
    n = len(x)
    return _balaye(np.asarray(x, float), np.broadcast_to(np.asarray(fc, float), n).copy(),
                   np.broadcast_to(np.asarray(q, float), n).copy(), sr, {"bas": 0, "bande": 1, "haut": 2}[mode])


def modes(rng, n, freqs, taus, gains, excite=None, sr=SR, desaccord=0.0):
    """Corps frappé : somme de modes amortis, chacun excité au même instant."""
    t = np.arange(n) / sr
    y = np.zeros(n)
    for f, tau, g in zip(freqs, taus, gains):
        f *= 1 + desaccord * rng.standard_normal()
        if f < sr * 0.45:
            y += g * np.exp(-t / tau) * np.sin(2 * np.pi * f * t + rng.uniform(0, 0.6))
    return y if excite is None else signal.fftconvolve(excite, y)[:n]


def grains(rng, n, densite, fmin, fmax, tau=(0.001, 0.006), sr=SR, loi=1.6, env=None, tour=False):
    """Poussière de petits chocs résonants : crépitement, gravier, sable, neige. densite : grains par seconde (ou courbe)."""
    y = np.zeros(n)
    d = np.broadcast_to(np.asarray(densite, float), n)
    total = rng.poisson(d.mean() * n / sr)
    if total == 0:
        return y
    p = np.cumsum(d)
    ou = np.searchsorted(p, rng.random(total) * p[-1])
    for i in ou:
        f = fmin * (fmax / fmin) ** rng.random()
        k = int(sr * rng.uniform(*tau) * 6)
        t = np.arange(k) / sr
        g = rng.random() ** loi * np.exp(-t * 6 * sr / k) * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.28))
        g[:8] *= np.linspace(0, 1, 8)[:len(g[:8])]
        if env is not None:
            g = g * env[i]
        if tour:
            idx = (i + np.arange(k)) % n
            y[idx] += g
        else:
            m = min(k, n - i)
            y[i:i + m] += g[:m]
    return y


def pose(y, x, i, gain=1.0, tour=False):
    """Ajoute x dans y à partir de l'échantillon i."""
    i = int(i)
    if tour:
        np.add.at(y, (i + np.arange(len(x))) % len(y), gain * x)
        return y
    m = min(len(x), len(y) - i)
    if m > 0:
        y[i:i + m] += gain * x[:m]
    return y


def bulle(f, tau, sr=SR, monte=0.22):
    """Bulle d'air (Minnaert) : sinus amorti dont la hauteur monte quand la bulle gagne la surface."""
    n = int(sr * tau * 7)
    t = np.arange(n) / sr
    ph = 2 * np.pi * f * (t + monte * t * t / (2 * tau * 7))
    return np.sin(ph) * np.exp(-t / tau) * np.minimum(1, t / 0.0012)


# ---------------------------------------------------------------- lieu

def espace(x, rng, taille=0.6, mouille=0.18, sombre=2600., sr=SR, queue=None, tour=False):
    """Queue diffuse : bruit amorti, plus sourd avec le temps. Donne l'air et la distance, pas une salle."""
    n = int(sr * (queue or taille * 2.2))
    t = np.arange(n) / sr
    out = []
    for c in (x if x.ndim == 2 else x[None]):
        h = balaye(rng.standard_normal(n), sombre * np.exp(-t / (taille * 1.2)) + 180, 0.6) * np.exp(-t * 6.9 / (taille * 2.2))
        h *= np.minimum(1, t / 0.012)
        h /= np.sqrt((h ** 2).sum())
        if tour:
            w = np.fft.irfft(np.fft.rfft(c) * np.fft.rfft(h if len(h) <= len(c) else h[:len(c)], len(c)), len(c))
            out.append(c + mouille * w)
        else:
            w = signal.fftconvolve(np.concatenate([c, np.zeros(n)]), h)[:len(c) + n]
            out.append(np.concatenate([c, np.zeros(n)]) + mouille * w)
    out = np.array(out)
    return out if x.ndim == 2 else out[0]


# ---------------------------------------------------------------- la voix

@njit(cache=True)
def _source(f0, amp, voise, souffle, rug, frug, sub, chaos, oq, tilt, air, seed, sr):
    """Dérivée du débit glottique + turbulence, cycle par cycle : gigue, sous-harmoniques et chaos se jouent ici."""
    np.random.seed(seed)
    n = len(f0)
    y = np.empty(n)
    ph = 0.0
    k = 0
    t_cycle = 1.0
    a_cycle = 1.0
    avant = 0.0
    lp = 0.0
    r1 = 0.0
    r2 = 0.0
    prug = 0.0
    marche = 0.0
    cair = 1.0 - np.exp(-6.2831853 * air / sr)      # le souffle d'une grande bête est sourd
    gair = 0.65 * np.sqrt((2.0 - cair) / cair) * 0.75
    for i in range(n):
        ph += f0[i] * t_cycle / sr
        if ph >= 1.0:
            ph -= 1.0
            k += 1
            marche = 0.72 * marche + chaos[i] * (np.random.random() - 0.5)
            t_cycle = 1.0 + 0.012 * np.random.randn() + marche
            a_cycle = 1.0 + 0.05 * np.random.randn() + 0.7 * chaos[i] * (np.random.random() - 0.5)
            if k % 2 == 1:
                t_cycle *= 1.0 + 0.09 * sub[i]
                a_cycle *= 1.0 - 0.72 * sub[i]
            t_cycle = min(1.9, max(0.5, t_cycle))
        o = oq[i]
        tp = 0.66 * o
        if ph < tp:
            g = 0.5 - 0.5 * np.cos(np.pi * ph / tp)
        elif ph < o:
            g = np.cos(0.5 * np.pi * (ph - tp) / (o - tp))
        else:
            g = 0.0
        # Rugosité : le larynx bat irrégulièrement, l'intensité tremble entre 30 et 120 fois par seconde.
        prug += frug[i] / sr * (1.0 + 0.5 * r1 * 14.0)
        r1 += 0.004 * (np.random.randn() * 0.12 - r1)
        am = 1.0 - rug[i] * (0.5 + 0.5 * np.sin(6.2831853 * prug)) ** 1.6
        d = (g - avant) * sr / (f0[i] * 6.0)
        avant = g
        c = 1.0 - np.exp(-6.2831853 * tilt[i] / sr)
        lp += c * (d * a_cycle - lp)
        w = np.random.randn()
        r2 += cair * (w * gair - r2)
        y[i] = amp[i] * am * (voise[i] * lp + souffle[i] * r2 * (0.35 + 1.1 * g * a_cycle * voise[i] + 0.65 * (1 - voise[i])))
    return y


@njit(cache=True)
def _formants(x, F, B, pas, sr):
    """Conduit vocal : résonateurs en cascade, réglés tous les « pas » échantillons avec fondu des coefficients."""
    nf, nb = F.shape
    y = x.copy()
    n = len(x)
    for j in range(nf):
        y1 = 0.0
        y2 = 0.0
        for i in range(n):
            q = i / pas
            b = min(int(q), nb - 2)
            u = q - b
            f = F[j, b] * (1 - u) + F[j, b + 1] * u
            bw = B[j, b] * (1 - u) + B[j, b + 1] * u
            if i % 8 == 0:
                r = np.exp(-np.pi * bw / sr)
                a2 = -r * r
                a1 = 2 * r * np.cos(2 * np.pi * min(f, 0.46 * sr) / sr)
                a0 = 1 - a1 - a2
            v = a0 * y[i] + a1 * y1 + a2 * y2
            y2 = y1
            y1 = v
            y[i] = v
    return y


def conduit(longueur, nmax=26, fmax=9000., rng=None, irreg=0.05):
    """Formants d'un tube fermé à un bout, de « longueur » cm : une grande bête a des formants bas et serrés."""
    f = np.array([(2 * i - 1) * 35000. / (4 * longueur) for i in range(1, nmax + 1)])
    f = f[f < fmax]
    if rng is not None:
        # L'écart se compte en pas de formants : deux résonances ne doivent jamais se superposer.
        f = f + 35000. / (2 * longueur) * np.clip(irreg * 3 * rng.standard_normal(len(f)), -.3, .3) * np.minimum(1, .4 + .3 * np.arange(len(f))) * np.where(np.arange(len(f)) < 6, 1, .4)
    return f


def _compense(y, x, base, large, sr):
    """Un vrai conduit a des résonances jusqu'en haut du spectre. Celles que l'on ne calcule pas manquent dans
    l'aigu : on le relève d'autant, et tout en haut, où les formants se confondent, la source passe nue."""
    f = np.fft.rfftfreq(len(y), 1 / sr)
    g = np.linspace(0, sr / 2, 4000)
    c = np.zeros_like(g)
    for b in base:
        r = np.exp(-np.pi * large * (50 + .045 * b) / sr)
        w = 2 * np.pi * g / sr
        a1, a2 = 2 * r * np.cos(2 * np.pi * b / sr), -r * r
        c += 20 * np.log10(np.abs((1 - a1 - a2) / (1 - a1 * np.exp(-1j * w) - a2 * np.exp(-2j * w))) + 1e-12)
    k = max(3, int(2.2 * (base[1] - base[0]) / (g[1] - g[0])))
    c = uniform_filter1d(uniform_filter1d(c, k, mode="nearest"), k, mode="nearest")
    but = -4.0 * np.log2(np.maximum(g, 1000) / 1000)                     # pertes aux parois, rayonnement
    e = np.clip(but - c, -30, 45) * np.clip((g - 300) / 900, 0, 1)
    haut = .44 * base[-1]
    m = np.clip((f - haut) / (.3 * haut) + .5, 0, 1)
    fin = 10 ** ((but - np.maximum(0, g - 9000) / 1000 * 8) / 20)
    n = 2 * len(y)
    m = np.interp(np.fft.rfftfreq(n, 1 / sr), f, m)
    f = np.fft.rfftfreq(n, 1 / sr)
    x = np.concatenate([np.zeros(int(.0013 * sr)), x])[:len(y)]           # décalée : les deux voies ne s'annulent pas au raccord
    return np.fft.irfft(np.fft.rfft(y, n) * 10 ** (np.interp(f, g, e) / 20) * np.cos(m * np.pi / 2) + np.fft.rfft(x, n) * np.interp(f, g, fin) * np.sin(m * np.pi / 2), n)[:len(y)]


def voix(rng, duree, f0, amp=((0, 0), (.12, 1), (.7, .8), (1, 0)), ouv=((0, .3), (.3, 1), (1, .3)), longueur=30., souffle=.15, voise=1., rug=0., frug=55.,
         sub=0., chaos=0., oq=.6, tilt=5500., derive=.02, vib=(0., 0.), tremolo=(0., 0.), pousse=1., nasal=0., formants=None, large=1., ecart=.05, timbre=None):
    """
    Un souffle de bête : source glottique et bruit, à travers un conduit vocal qui s'ouvre et se ferme.

    f0, amp, ouv… : nombre ou points (temps 0 à 1, valeur). longueur : conduit vocal en cm. ouv : ouverture de la gueule.
    sub : sous-harmoniques (une fermeture sur deux avorte). chaos : la période part à la dérive. rug : tremblement rapide.
    """
    sr = SR * 2
    n = int(duree * sr)
    c = lambda p, doux=0.03: np.full(n, float(p)) if np.isscalar(p) else courbe(p, n, doux)
    F0 = c(f0) * (1 + derive * lent(rng, n, 5, sr))
    t = np.arange(n) / sr
    if vib[1]:
        F0 = F0 * (1 + c(vib[1]) * np.sin(2 * np.pi * np.cumsum(c(vib[0]) * (1 + .08 * lent(rng, n, 4, sr))) / sr))
    A = c(amp) * (1 + 0.10 * lent(rng, n, 7, sr))
    if tremolo[1]:
        A = A * (1 - c(tremolo[1]) * (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(c(tremolo[0]) * (1 + .12 * lent(rng, n, 5, sr))) / sr)))
    x = _source(np.maximum(F0, 6.), np.maximum(A, 0), c(voise), c(souffle), c(rug), c(frug), c(sub), c(chaos), c(oq), c(tilt), float(np.clip(150000. / longueur, 1800, 15000)), int(rng.integers(1 << 31)), sr)
    pas = 256
    nb = n // pas + 2
    o = courbe(ouv, nb) if not np.isscalar(ouv) else np.full(nb, float(ouv))
    o = o * (1 + 0.04 * lent(rng, nb, 5, sr / pas))
    base = np.asarray(formants, float) if formants is not None else conduit(longueur, rng=timbre if timbre is not None else rng, irreg=ecart)
    F = np.empty((len(base), nb))
    for j, f in enumerate(base):
        # Gueule ouverte : le premier formant monte beaucoup, les suivants un peu.
        k = [0.95, 0.30, 0.12][j] if j < 3 else 0.05
        F[j] = f * (1 - k * 0.45 + k * o)
    B = large * (50 + 0.045 * F) * (1.25 - 0.35 * np.clip(o, 0, 1.3))
    y = _formants(x, F, B, pas, sr)
    if formants is None:
        k = int(.012 * sr)
        y[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2
        x[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2
        y = _compense(y, x, base, large, sr)
    if nasal:
        y = y - nasal * passe(y, 700, 1300, 1, sr)
    y = passe(y, 24, None, 2, sr)
    y /= np.abs(y).max() + 1e-9
    y = np.tanh(y * 1.6 * pousse) / np.tanh(1.6 * pousse)
    y = signal.resample_poly(y, 1, 2)
    k = 200
    y[:k] *= np.linspace(0, 1, k)
    y[-k:] *= np.linspace(1, 0, k)
    return y


def suite(*morceaux, queue=0.05):
    """Place des sons bout à bout : (instant en s, son, gain)."""
    n = max(int(t * SR) + len(x) for t, x, *_ in morceaux) + int(queue * SR)
    y = np.zeros(n)
    for t, x, *g in morceaux:
        pose(y, x, t * SR, g[0] if g else 1.0)
    return y


# ---------------------------------------------------------------- mesures et écriture

def lufs(x, sr=SR):
    """Niveau perçu, approché (pondération K, moyenne sur les passages audibles)."""
    x = np.atleast_2d(x.T).T if x.ndim == 1 else x.T
    b1, a1 = signal.bilinear([1.585, 2 * np.pi * 1681 * 1.7 * 1.0, (2 * np.pi * 1681) ** 2], [1, 2 * np.pi * 1681 * 1.42, (2 * np.pi * 1681) ** 2], sr)
    y = signal.lfilter(b1, a1, x, axis=0)
    y = signal.sosfilt(signal.butter(2, 38, "high", fs=sr, output="sos"), y, axis=0)
    p = (y ** 2).sum(axis=1)
    w = min(len(p), int(0.4 * sr))
    if w < len(p):
        q = np.concatenate([[0], np.cumsum(p)])
        p = ((q[w:] - q[:-w]) / w)[:: max(1, w // 4)]
    else:
        p = np.array([p.mean()])
    l = -0.691 + 10 * np.log10(p + 1e-12)
    l = l[l > l.max() - 12]
    return -0.691 + 10 * np.log10(np.mean(10 ** ((l + 0.691) / 10)))


def limite(x, crete):
    """Limiteur doux : réduit le gain autour des crêtes, sans écrêter."""
    a = np.abs(x) if x.ndim == 1 else np.abs(x).max(axis=0)
    if a.max() <= crete:
        return x
    k = int(0.004 * SR)
    g = crete / np.maximum(maximum_filter1d(a, 2 * k + 1), crete)
    g = uniform_filter1d(g, k)
    return x * g


def niveau(x, cible, crete=-1.5):
    """Amène au niveau perçu voulu (LUFS approché) sans dépasser la crête (dBFS)."""
    x = x - x.mean(axis=-1, keepdims=True)
    for _ in range(3):
        x = limite(x * db(cible - lufs(x)), db(crete) * 0.97)
    return x


def bords(x, debut=0.002, fin=0.02):
    """Aucun son ne commence ni ne finit sur une marche."""
    a, b = max(2, int(debut * SR)), max(2, int(fin * SR))
    x = x.copy()
    x[..., :a] *= np.linspace(0, 1, a)
    x[..., -b:] *= np.cos(np.linspace(0, np.pi / 2, b)) ** 2
    return x


def taille_queue(x, seuil=-58):
    """Coupe le silence final."""
    a = np.abs(x) if x.ndim == 1 else np.abs(x).max(axis=0)
    i = np.nonzero(a > a.max() * db(seuil))[0]
    return x[..., :min(len(a), i[-1] + int(0.02 * SR))]


def referme(x, sr):
    """Prépare une boucle : rééchantillonnage périodique (un filtre ordinaire partirait du silence et ferait un clic au
    raccord), puis rotation pour que le raccord tombe à l'instant le plus calme et le plus près de zéro."""
    n = x.shape[-1]
    x = signal.resample(np.atleast_2d(x), int(round(n * sr / SR)), axis=-1)
    m = int(.02 * sr)
    e = np.abs(np.fft.irfft(np.fft.rfft((x ** 2).sum(axis=0)) * np.conj(np.fft.rfft(np.ones(m), x.shape[-1])), x.shape[-1]))
    marche = np.abs(np.roll(x, -m // 2, axis=-1)).max(axis=0) + np.abs(np.roll(x, 1 - m // 2, axis=-1)).max(axis=0)
    i = int(np.argmin(np.sqrt(e / m) * .5 + marche)) + m // 2
    return np.roll(x, -i, axis=-1).squeeze()


def ecrit(nom, x, q=2, sr=32000, boucle=False):
    """Écrit game/sons/<nom>.ogg (Vorbis), toujours octet pour octet identique."""
    depart = SR
    if boucle:
        x, depart = referme(x, sr), sr
    chemin = os.path.join(SORTIE, nom + ".ogg")
    os.makedirs(os.path.dirname(chemin), exist_ok=True)
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as f:
        tmp = f.name
    sf.write(tmp, x.T if x.ndim == 2 else x, depart, subtype="FLOAT")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-ar", str(sr), "-map_metadata", "-1", "-flags:a", "+bitexact", "-fflags", "+bitexact",
                    "-c:a", "libvorbis", "-q:a", str(q), chemin], check=True)
    os.unlink(tmp)
    return chemin
