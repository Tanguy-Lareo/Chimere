// Une bête changée en pierre : grain, coulures, lichen sur ce qui regarde le ciel. Aucune couleur de la vraie ne reste.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float taille = 1.6;
varying vec3 ici;

void vertex() { ici = VERTEX * taille; }

void fragment() {
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	float g = bruit3(ici * 3.1) * 0.6 + bruit3(ici * 11.0) * 0.4;
	float coule = bruit3(ici * vec3(5.0, 0.7, 5.0));
	float fente = smoothstep(0.022, 0.0, abs(bruit3(ici * 1.35 + 7.0) - 0.5));
	float lichen = smoothstep(0.52, 0.66, bruit3(ici * 2.2 + 19.0)) * smoothstep(0.0, 0.7, n.y);
	vec3 c = mix(vec3(0.070, 0.068, 0.066), vec3(0.155, 0.150, 0.140), g) * mix(0.62, 1.0, smoothstep(0.35, 0.6, coule));
	c = mix(c, vec3(0.17, 0.165, 0.10), lichen * 0.6);
	c *= 1.0 - 0.75 * fente;
	ALBEDO = c;
	ROUGHNESS = 0.95;
	SPECULAR = 0.15;
}
