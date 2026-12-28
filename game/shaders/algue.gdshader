// Varech, herbes marines, gorgones : bercés par la houle, écartés par la bête, couchés sous la surface quand ils l'atteignent.
// L'alpha du sommet dit à quel point il flotte (0 = tige, 1 = bout de lame).
shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_disabled;
#include "res://shaders/monde_commun.gdshaderinc"
#include "res://shaders/caustiques.gdshaderinc"

uniform float houle = 1.0;
uniform float portee = 60.0;
uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
uniform float rayon = 1.0;
uniform float contre_jour = 0.55;
varying float jeu;
varying vec3 ou;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	float ech = 1.0 - smoothstep(portee * 0.72, portee, distance(o, cam));
	vec3 w = mix(o, VERTEX, ech);
	jeu = COLOR.a;
	float h = max(w.y - o.y, 0.0);
	float ph = dot(o.xz + defile, vec2(0.071, 0.053));
	float amp = houle * h / (3.0 + h * 0.45);
	float onde = sin(TIME * 0.55 + ph * 3.0 - h * 0.20) + 0.35 * sin(TIME * 1.15 + ph * 7.0 - h * 0.55);
	float travers = sin(TIME * 0.38 + ph * 5.0 - h * 0.13);
	w.xz += (vec2(0.86, 0.51) * (0.45 + onde) + vec2(-0.51, 0.86) * travers * 0.6) * amp * 0.62;
	w += vec3(sin(TIME * 1.5 + w.y * 1.7 + ph * 9.0), 0.6 * sin(TIME * 1.2 + w.y * 1.1), cos(TIME * 1.3 + w.y * 1.4)) * jeu * 0.10 * min(h, 1.0);
	// La bête ouvre un passage.
	vec3 e = w - joueur;
	e.y -= clamp(e.y, 0.0, rayon * 1.4);
	float pres = smoothstep(rayon * 2.0, 0.0, length(e)) * min(h * 1.5, 1.0);
	w.xz += normalize(e.xz + 1e-4) * pres * rayon * 1.1;
	// Rien ne vient barrer l'objectif : ce qui le touche s'écarte aussi.
	vec3 l = w - cam;
	l.y *= 0.4;
	w.xz += normalize(l.xz + 1e-4) * smoothstep(1.9, 0.3, length(l)) * 1.7 * min(h * 2.0, 1.0);
	// Ce qui dépasse s'étale en nappe sous la surface.
	float a = altitude(w);
	if (a > -0.10) w.y -= a + 0.10 + 0.05 * jeu;
	VERTEX = w;
	ou = w;
}

void fragment() {
	ALBEDO = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	ROUGHNESS = 1.0;
	if (!FRONT_FACING) NORMAL = -NORMAL;
	NORMAL = normalize(mix(NORMAL, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, 0.40));
	BACKLIGHT = ALBEDO * contre_jour;
	EMISSION = ALBEDO * vec3(0.85, 1.05, 0.9) * caustiques(ou.xz + defile, -altitude(ou)) * 1.5 * (1.0 - 0.45 * couvert);
}
