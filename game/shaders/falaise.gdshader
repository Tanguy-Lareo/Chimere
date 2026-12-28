// Orgues basaltiques lointains : brume propre, dense au pied et plus légère au sommet, pour garder la silhouette (image 07).
shader_type spatial;
render_mode diffuse_burley, specular_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

varying vec3 monde;
varying flat vec3 nm;

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	nm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	// Stries verticales et joints horizontaux.
	float joint = bruit2(vec2(monde.x * 0.9 + monde.z * 0.7, monde.y * 0.16));
	ALBEDO = c * (0.65 + 0.7 * joint);
	ROUGHNESS = 1.0;
	float d = length(VERTEX);
	float n = fbm2(vec2(monde.x + monde.z, monde.y * 2.2) * 0.013 + TIME * 0.004, 3);
	float pied = exp(-max(monde.y - 8.0 - n * 34.0, 0.0) / 26.0);
	float a = 1.0 - exp(-d * 0.0055);
	a = clamp(mix(a, 1.0, pied * 0.9), 0.0, 1.0) * smoothstep(30.0, 160.0, d);
	vec3 az = normalize((INV_VIEW_MATRIX * vec4(VERTEX, 0.0)).xyz);
	float c2 = dot(normalize(az.xz), normalize(DIR_TROUEE.xz));
	// Les pans restent lisibles à travers la brume : chaque face de prisme a sa valeur.
	float pan = 0.5 + 0.5 * dot(nm, normalize(vec3(0.75, 0.25, 0.35)));
	float relief = mix(0.34 + 0.52 * pan * (0.75 + 0.5 * joint), 1.0, max(pied * 0.95, smoothstep(230.0, 620.0, d) * 0.6));
	FOG = vec4(brume_air * relief * (1.0 + 0.4 * exp(-(1.0 - c2) * 3.0)), a);
}
