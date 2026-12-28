"""
Fabrique tous les sons du jeu, à partir de rien.

    python3 -m venv .venv && .venv/bin/pip install -r tools/son/requirements.txt      (ffmpeg avec libvorbis est requis)
    .venv/bin/python tools/son/faire.py                       tout refaire
    .venv/bin/python tools/son/faire.py voix/loup corps/      seulement ce qui commence ainsi
    .venv/bin/python tools/son/faire.py --mesure              contrôler les fichiers écrits, sans rien refaire
"""
import glob, os, sys, time
from multiprocessing import Pool
os.environ.setdefault("OPENBLAS_NUM_THREADS", "1")
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from noyau import *
import ambiances, bruitages, cellule, interface, musique, voix

DOSSIERS = dict(corps=("pas/", "corps/"), ambiance=("ambiance/", "loin/"), interface=("interface/",), musique=("musique/",), cellule=("cellule/", "ambiance/cellule", "ambiance/geante"))
MODULES = dict(voix=voix, corps=bruitages, ambiance=ambiances, interface=interface, musique=musique, cellule=cellule)
LOTS = [("voix", fam) for fam in voix.FAMILLES] + [(g, None) for g in MODULES if g != "voix"]


def lot(a):
    genre, fam, choix = a
    module = MODULES[genre]
    k = 0
    for nom, x, reglage in (module.tout([fam]) if fam else module.tout()):
        if choix and not any(nom.startswith(c) for c in choix):
            continue
        ecrit(nom, x, **reglage)
        k += 1
    print(f"  {fam or genre} : {k}", flush=True)
    return k


def mesure():
    """Relit chaque fichier : niveau, crête, continu, clic au raccord des boucles, marches aux bords, taille."""
    total, defauts, fiches = 0, [], {}
    for c in sorted(glob.glob(os.path.join(SORTIE, "**", "*.ogg"), recursive=True)):
        nom = os.path.relpath(c, SORTIE)[:-4]
        x, sr = sf.read(c, always_2d=True)
        total += os.path.getsize(c)
        crete = 20 * np.log10(np.abs(x).max() + 1e-9)
        continu = np.abs(x.mean(axis=0)).max()
        l = lufs(x.T if x.shape[1] == 2 else x[:, 0], sr)
        boucle = nom.startswith("ambiance/")
        if boucle:
            # La marche entre la fin et le début, rapportée aux marches ordinaires du son (99,9e centile) ; et le niveau de part et d'autre.
            pas = np.abs(np.diff(x, axis=0))
            bord = (np.abs(x[0] - x[-1]) / np.percentile(pas, 99.9, axis=0)).max()
            m = int(.05 * sr)
            a, b = np.sqrt((x[-m:] ** 2).mean()), np.sqrt((x[:m] ** 2).mean())
            saut = abs(20 * np.log10((a + 1e-3) / (b + 1e-3)))
        else:
            bord, saut = max(np.abs(x[0]).max(), np.abs(x[-1]).max()) / np.abs(x).max() * 20, 0
        fiches[nom] = (len(x) / sr, l, crete, bord)
        if crete > -.1: defauts.append(f"{nom} : crête {crete:.1f} dBFS")
        # Un choc sourd d'un quart de seconde a une moyenne non nulle sans être décalé : seuil plus large pour les sons brefs.
        if continu > (.006 if len(x) < .8 * sr else .003): defauts.append(f"{nom} : continu {continu:.4f}")
        if bord > 1.3: defauts.append(f"{nom} : marche au bord ({bord:.1f})")
        if saut > 7: defauts.append(f"{nom} : saut de {saut:.1f} dB au raccord")
    groupes = {}
    for nom, f in fiches.items():
        groupes.setdefault(nom.rsplit("_", 1)[0] if nom[-1].isdigit() else nom, []).append(f)
    # Variantes trop inégales entre elles ?
    for g, l in groupes.items():
        e = max(f[1] for f in l) - min(f[1] for f in l)
        if e > 3.5: defauts.append(f"{g} : {e:.1f} LU d'écart entre variantes")
    print(f"{len(fiches)} fichiers, {sum(f[0] for f in fiches.values()):.0f} s, {total / 1e6:.2f} Mo")
    for d in ("voix", "pas", "corps", "ambiance", "loin", "musique", "interface", "cellule"):
        l = [f for n, f in fiches.items() if n.startswith(d + "/")]
        if l: print(f"  {d:10} {len(l):4}  {sum(f[0] for f in l):5.0f} s   niveau {min(f[1] for f in l):6.1f} à {max(f[1] for f in l):6.1f} LUFS   crête max {max(f[2] for f in l):5.1f} dBFS")
    print(f"{len(defauts)} défaut(s)")
    for d in defauts: print("  " + d)
    return len(defauts)


if __name__ == "__main__":
    choix = [a for a in sys.argv[1:] if not a.startswith("--")]
    if "--mesure" not in sys.argv:
        t = time.time()
        lots = [(g, f, choix) for g, f in LOTS if not choix or any(f and c.startswith("voix/") and f.startswith(c[5:].split("_")[0]) or not f and c.startswith(DOSSIERS[g]) for c in choix)]
        with Pool(int(os.environ.get("COEURS", 2))) as p:
            p.map(lot, lots, 1)
        print(f"{time.time() - t:.0f} s")
    sys.exit(1 if mesure() else 0)
