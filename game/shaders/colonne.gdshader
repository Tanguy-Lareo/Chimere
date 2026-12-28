// Colonne de cendres, plafond d'orage : même fumée, mais qui se lit à travers la brume, à l'horizon.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
#define LOIN
#include "res://shaders/panache.gdshaderinc"
