#!/usr/bin/env python3
"""Fabrique le jeu prêt à jouer, sans Godot ni .NET à installer pour le joueur.

    python3 tools/exporter.py                      les trois systèmes, dans dist/
    python3 tools/exporter.py windows linux        seulement ceux-là
    python3 tools/exporter.py --sortie /ailleurs --godot /chemin/godot

Il faut Godot 4.5.1 .NET (« godot » dans le PATH, ou --godot) et le SDK .NET 8. Les modèles d'export officiels manquants sont
pris dans l'archive publiée par Godot : seuls les fichiers utiles sont téléchargés, pas les 1,3 Go. Rien n'est publié.
"""
import argparse, io, os, pathlib, platform, shutil, subprocess, sys, time, urllib.error, urllib.request, zipfile

VERSION = "4.5.1"
ARCHIVE = f"https://github.com/godotengine/godot/releases/download/{VERSION}-stable/Godot_v{VERSION}-stable_mono_export_templates.tpz"
RACINE = pathlib.Path(__file__).resolve().parent.parent
JEU = RACINE / "game"
# système : (préréglage, fichier produit, modèles nécessaires)
CIBLES = {
    "windows": ("Windows", "Chimere.exe", ["windows_release_x86_64.exe"]),
    "linux": ("Linux", "Chimere.x86_64", ["linux_release.x86_64"]),
    "macos": ("macOS", "Chimere.zip", ["macos.zip"]),
}


class Distant(io.RawIOBase):
    """Fichier lu par morceaux à travers le réseau, assez pour que zipfile n'aille chercher que ce qu'il ouvre."""

    def __init__(self, url):
        with urllib.request.urlopen(urllib.request.Request(url, method="HEAD")) as r:
            self.url, self.taille = r.geturl(), int(r.headers["Content-Length"])
        self.ou, self.debut, self.bloc = 0, 0, b""

    def readable(self): return True
    def seekable(self): return True
    def tell(self): return self.ou

    def seek(self, n, d=0):
        self.ou = n + (0 if d == 0 else self.ou if d == 1 else self.taille)
        return self.ou

    def readinto(self, b):
        if self.ou >= self.taille or not len(b): return 0
        if not self.debut <= self.ou < self.debut + len(self.bloc):
            fin = min(self.taille, self.ou + max(len(b), 8 << 20)) - 1
            for essai in range(5):
                try:
                    with urllib.request.urlopen(urllib.request.Request(self.url, headers={"Range": f"bytes={self.ou}-{fin}"}), timeout=120) as r:
                        if r.status != 206: raise OSError("le serveur ne rend pas de morceaux")
                        self.bloc = r.read()
                    break
                except (OSError, urllib.error.URLError):
                    if essai == 4: raise
                    time.sleep(2 ** essai)
            self.debut = self.ou
        i = self.ou - self.debut; m = self.bloc[i:i + len(b)]; b[:len(m)] = m; self.ou += len(m)
        return len(m)


def dossier_modeles():
    if platform.system() == "Windows": base = pathlib.Path(os.environ["APPDATA"]) / "Godot"
    elif platform.system() == "Darwin": base = pathlib.Path.home() / "Library/Application Support/Godot"
    else: base = pathlib.Path(os.environ.get("XDG_DATA_HOME", pathlib.Path.home() / ".local/share")) / "godot"
    return base / "export_templates" / f"{VERSION}.stable.mono"


def installe(noms):
    d = dossier_modeles(); manquent = [n for n in noms + ["version.txt"] if not (d / n).exists()]
    if not manquent: return
    d.mkdir(parents=True, exist_ok=True); print(f"modèles d'export à télécharger : {', '.join(manquent)}", flush=True)
    with zipfile.ZipFile(io.BufferedReader(Distant(ARCHIVE), 1 << 20)) as z:
        for n in manquent:
            t = d / (n + ".tmp")
            with z.open("templates/" + n) as a, open(t, "wb") as b: shutil.copyfileobj(a, b, 1 << 20)   # la somme de contrôle est vérifiée à la lecture
            t.replace(d / n); print(f"  {n} : {(d / n).stat().st_size / 1e6:.0f} Mo", flush=True)


def lance(*c):
    print("$", " ".join(map(str, c)), flush=True)
    r = subprocess.run([str(x) for x in c], text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8", errors="replace")
    return r.returncode, r.stdout


def rendu(godot):
    """De quoi exporter avec une carte graphique (même simulée) : les shaders sont alors préparés d'avance et le premier lancement
    est plus court. Rien si la machine n'a pas d'écran, même virtuel : l'export se fait quand même, sans eux."""
    if platform.system() == "Darwin": return None   # Metal ne sait pas préparer les shaders de Vulkan
    vide = platform.system() == "Linux" and not (os.environ.get("DISPLAY") or os.environ.get("WAYLAND_DISPLAY"))
    if vide and not shutil.which("xvfb-run"): return None
    return [*(["xvfb-run", "-a"] if vide else []), godot, "--rendering-driver", "vulkan", "--rendering-method", "forward_plus", "--audio-driver", "Dummy"]


def contient(f, mot):
    return f.exists() and mot in f.read_bytes()


def main():
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("cibles", nargs="*", help="windows, linux, macos (toutes par défaut)")
    a.add_argument("--sortie", type=pathlib.Path, default=RACINE / "dist"); a.add_argument("--godot", default="godot")
    a.add_argument("--dossier", action="store_true", help="laisser les dossiers, sans les ranger dans des archives .zip")
    a.add_argument("--sans-shaders", action="store_true", help="exporter sans affichage : plus rapide, mais premier lancement plus long")
    o = a.parse_args(); cibles = o.cibles or list(CIBLES)
    if inconnues := [c for c in cibles if c not in CIBLES]: a.error(f"système inconnu : {', '.join(inconnues)}")
    if not shutil.which(o.godot): sys.exit(f"Godot introuvable : « {o.godot} ». Indique son chemin avec --godot.")
    if not shutil.which("dotnet"): sys.exit("Le SDK .NET 8 est introuvable (commande « dotnet »).")
    code, dit = lance(o.godot, "--version")
    if not dit.strip().split("\n")[-1].startswith(f"{VERSION}.stable.mono"): sys.exit(f"Il faut Godot {VERSION} .NET ; trouvé : {dit.strip()}")
    installe([m for c in cibles for m in CIBLES[c][2]])
    # Importer d'abord : sans cela, un projet fraîchement cloné s'exporte sans ses modèles.
    lance("dotnet", "build", JEU / "Chimere.csproj", "-v", "q"); lance(o.godot, "--headless", "--path", JEU, "--import")
    avec = None if o.sans_shaders else rendu(o.godot)
    rates = []; o.sortie = o.sortie.resolve(); o.sortie.mkdir(parents=True, exist_ok=True)
    for c in cibles:
        nom, fichier, _ = CIBLES[c]; d = o.sortie / f"Chimere-{c}"; shutil.rmtree(d, ignore_errors=True); d.mkdir()
        quoi = ["--path", JEU, "--export-release", nom, d / fichier]; prets = False
        if avec and c != "macos":
            projet = (JEU / "project.godot").read_bytes(); code, dit = lance(*avec, *quoi)
            if (JEU / "project.godot").read_bytes() != projet: (JEU / "project.godot").write_bytes(projet)   # l'éditeur le réordonne en l'ouvrant
            prets = not code and contient(d / "Chimere.pck", b".vulkan.cache")
        if not prets:
            if c != "macos": print("  shaders non préparés : le premier lancement du jeu sera plus long", flush=True)
            shutil.rmtree(d); d.mkdir(); code, dit = lance(o.godot, "--headless", *quoi)
        # Godot rend parfois 0 malgré une erreur : c'est le fichier produit qui fait foi.
        # Sans Chimere.sln, il réussit même en oubliant tout le code C# : d'où le contrôle du dossier data_.
        if c == "macos" and (d / fichier).exists():
            with zipfile.ZipFile(d / fichier) as z: sans_code = not any("data_Chimere" in n for n in z.namelist())
        else: sans_code = not list(d.glob("data_Chimere*"))
        if code or sans_code or not (d / fichier).exists():
            rates.append(c); print(dit[-4000:]); continue
        if c == "macos":
            (d / fichier).replace(o.sortie / "Chimere-macos.zip"); d.rmdir(); fini = o.sortie / "Chimere-macos.zip"
            with zipfile.ZipFile(fini, "a", zipfile.ZIP_DEFLATED) as z: z.write(RACINE / "tools" / "lisez-moi.txt", "LISEZ-MOI.txt")
        else:
            shutil.copy(RACINE / "tools" / "lisez-moi.txt", d / "LISEZ-MOI.txt")
            if c == "linux": shutil.copy(JEU / "icone.svg", d / "icone.svg")   # un exécutable Linux ne porte pas d'icône
            fini = d
            if not o.dossier:
                fini = o.sortie / f"Chimere-{c}.zip"; fini.unlink(missing_ok=True)
                with zipfile.ZipFile(fini, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:   # les droits d'exécution sont gardés
                    for f in sorted(d.rglob("*")): z.write(f, f.relative_to(o.sortie))
        def poids(p): return sum(f.stat().st_size for f in p.rglob("*") if f.is_file()) if p.is_dir() else p.stat().st_size
        print(f"{c} : {fini} ({poids(fini) / 1e6:.0f} Mo{f', {poids(d) / 1e6:.0f} Mo une fois ouvert' if d.exists() and fini != d else ''})", flush=True)
    if rates: sys.exit(f"échec : {', '.join(rates)}")


if __name__ == "__main__": main()
