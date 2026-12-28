// Particules en suspension : perles à facettes minuscules, plus pâles au loin. Position et taille par instance.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"
varying vec3 monde;
void vertex() { monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float lum = clamp(dot(normalize(NORMAL), vers_lumiere(VERTEX)) * 0.5 + 0.5, 0.0, 1.0);
	vec3 col = mix(vec3(0.42, 0.38, 0.31), vec3(0.93, 0.82, 0.64), smoothstep(0.1, 0.95, lum));
	ALBEDO = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
}
