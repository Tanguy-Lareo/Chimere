// Fond d'eau plein écran, derrière tout.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"

void vertex() { POSITION = vec4(VERTEX.xy, 0.00001, 1.0); }

void fragment() {
	vec4 regl = amb(6);
	vec3 c = eau(SCREEN_UV, VIEWPORT_SIZE.x / VIEWPORT_SIZE.y, TIME);
	// Nuit : seul un halo reste autour du joueur (projeté).
	vec4 p = PROJECTION_MATRIX * VIEW_MATRIX * vec4(amb(5).xyz, 1.0);
	vec2 u = p.xy / p.w * vec2(0.5, -0.5) + 0.5;
	float r = length((SCREEN_UV - u) * vec2(VIEWPORT_SIZE.x / VIEWPORT_SIZE.y, 1.0)) * regl.y * 0.73 / max(amb(5).w, 0.1);
	c *= mix(1.0, mix(1.0, 0.05, smoothstep(0.35, 1.0, r)), regl.z);
	ALBEDO = c;
}
