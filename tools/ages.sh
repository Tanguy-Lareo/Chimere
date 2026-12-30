#!/bin/bash
# Relève la durée des âges dans un milieu : une partie d'essai par âge de départ, chacune menée jusqu'à l'âge suivant ou au bout du temps donné.
# Les réglages mesurés sont ceux de game/src/Core/Rythme.cs.
#   tools/ages.sh milieu [âges de départ] [minutes de jeu] [dossier des journaux] [graine]
#   tools/ages.sh terre "3 4 5" 45
cd "$(dirname "$0")/.." || exit 1
M=${1:-terre}; A=${2:-"3 4 5"}; N=${3:-45}; D=${4:-$(mktemp -d)}; G=${5:-7}; mkdir -p "$D"
case $M in eau) B=algues;; air) B=deux;; *) B=chair;; esac
for a in $A; do
  l="$D/$M-$a-$G"; timeout 5400 godot --headless --path game --fixed-fps 30 res://scenes/Partie.tscn -- --milieu=$M --bouche=$B --palier=4 --depuis=$a --un-age --ages=$N --graine=$G --journal="$l.trace" > "$l.log" 2>&1
  echo "== $M, départ à l'âge $a, graine $G"; grep "\[rythme\]\|lignée vieillie\|ÉCHEC" "$l.log" | cut -c1-260
done
echo "journaux dans $D"
