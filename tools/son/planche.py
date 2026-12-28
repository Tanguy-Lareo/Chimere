"""Planches de contrôle : spectrogrammes de sons, pour juger avec les yeux. python planche.py sortie.png fichier.ogg …"""
import sys, os
import numpy as np
import soundfile as sf
from scipy import signal
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt


def dessine(sons, sortie, colonnes=4, fmax=8000, n=1024, h=2.3):
    """sons : liste de (titre, signal, sr)."""
    k = len(sons)
    lignes = (k + colonnes - 1) // colonnes
    fig, axes = plt.subplots(lignes, colonnes, figsize=(4.2 * colonnes, h * lignes), squeeze=False)
    for a in axes.flat:
        a.axis("off")
    for a, (titre, x, sr) in zip(axes.flat, sons):
        x = x.mean(axis=0) if x.ndim == 2 else x
        f, t, S = signal.spectrogram(x, sr, nperseg=n, noverlap=n * 7 // 8, window="hann")
        S = 10 * np.log10(S + 1e-14)
        a.axis("on")
        a.pcolormesh(t, f, S, vmin=S.max() - 70, vmax=S.max(), cmap="magma", shading="auto", rasterized=True)
        a.set_ylim(0, fmax)
        b = a.twinx()
        b.plot(np.arange(0, len(x), 32) / sr, x[::32], color="#7fd6ff", lw=.3, alpha=.7)
        b.set_ylim(-1, 6)
        b.axis("off")
        a.set_title(titre, fontsize=8)
        a.tick_params(labelsize=6)
    fig.tight_layout(pad=.4)
    fig.savefig(sortie, dpi=75)
    plt.close(fig)


if __name__ == "__main__":
    l = []
    for c in sys.argv[2:]:
        x, sr = sf.read(c)
        l.append((os.path.splitext(os.path.basename(c))[0], x.T, sr))
    dessine(l, sys.argv[1], fmax=float(os.environ.get("FMAX", 8000)), n=int(os.environ.get("FEN", 1024)))
