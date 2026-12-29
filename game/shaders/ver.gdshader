// Vers plantés dans la carcasse : ils se balancent ensemble, et rentrent d'un coup quand une bête approche.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
uniform float rayon = 1.0;
varying float haut;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	float h = VERTEX.y;
	haut = h;
	float ph = dot(o + vec3(defile.x, 0.0, defile.y), vec3(0.9, 1.7, 1.3));
	float peur = smoothstep(rayon * 1.2 + 3.4, rayon * 1.2 + 1.5, distance(o, joueur) + 0.7 * sin(ph * 3.0));
	// La houle passe dans le tas ; chacun fouille un peu pour son compte.
	float a = sin(TIME * 0.8 + ph * 0.35 - h * 1.6) * 0.30 + sin(TIME * 1.9 + ph * 2.1 - h * 2.4) * 0.10;
	float b = sin(TIME * 0.6 + ph * 0.5 - h * 1.3 + 2.0) * 0.26;
	VERTEX.xz += vec2(a, b) * h * h;
	VERTEX.xz *= 1.0 + 0.35 * peur;
	VERTEX.y = h * mix(1.0 + 0.05 * sin(TIME * 2.3 + ph * 5.0), 0.10, peur);
	// La couronne s'ouvre et se referme.
	if (COLOR.a > 0.5) { VERTEX.xz *= 0.85 + 0.30 * sin(TIME * 1.3 + ph * 4.0); }
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	ALBEDO = c * mix(0.45, 1.05, clamp(haut, 0.0, 1.0));
	ROUGHNESS = 0.42;
	SPECULAR = 0.4;
	BACKLIGHT = c * vec3(0.35, 0.18, 0.14);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
}
