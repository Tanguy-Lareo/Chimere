// Ciel lourd procédural (statique : le mouvement vient de la brume et de l'eau, et le reflet du ciel n'est calculé qu'une fois).
shader_type sky;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float energie = 1.0;

void sky() {
	COLOR = ciel(EYEDIR, AT_CUBEMAP_PASS ? 3 : 6) * energie;
}
