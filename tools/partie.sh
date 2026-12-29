#!/bin/bash
# Joue trois parties entières (terre, eau, air), de l'écran titre à la reprise d'une partie quittée, sans affichage.
# Chaque partie est suivie d'un vrai redémarrage du jeu. Code de sortie 0 si aucun échec.
# Chaque partie laisse son déroulé complet (« nom.trace ») : au moindre échec, la cause s'y lit.
#   tools/partie.sh [dossier des journaux]
cd "$(dirname "$0")/.." || exit 1
D=${1:-$(mktemp -d)}; mkdir -p "$D"; mal=0
joue() { # nom, options…
  local n=$1; shift; timeout 3600 godot --headless --path game --fixed-fps 30 res://scenes/Partie.tscn -- "$@" --journal="$D/$n.trace" > "$D/$n.log" 2>&1; local c=$?
  local x; x=$(grep -cE "^(SCRIPT )?ERROR: .*(Exception|null)" "$D/$n.log"); grep "ÉCHEC\|échec(s)" "$D/$n.log"; [ $c -eq 0 ] && [ "$x" -eq 0 ] || { mal=$((mal+1)); echo "ÉCHEC $n : code $c, $x erreur(s) de script (voir $D/$n.log ; tout le déroulé dans $D/$n.trace)"; }
}
joue terre --milieu=terre --bouche=chair --clavier=azerty; joue terre-reprise --milieu=terre --reprise --clavier=azerty
joue eau --milieu=eau --bouche=algues --clavier=qwerty;    joue eau-reprise --milieu=eau --reprise --clavier=qwerty
joue air --milieu=air --bouche=deux --clavier=azerty;      joue air-reprise --milieu=air --reprise --clavier=azerty
joue cellule --milieu=goutte --bouche=deux --quitte-cellule --clavier=azerty; joue cellule-reprise --milieu=goutte --reprise --quitte-cellule --clavier=azerty
echo "$mal partie(s) en échec, journaux dans $D"; [ $mal -eq 0 ]
