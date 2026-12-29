// Des yeux au fond de la carcasse. Ils clignent par paires ; de tout près, il n'y a plus personne.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
varying float ouvert;
varying vec2 q;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	int paire = INSTANCE_ID / 2;
	float s = float(paire) * 1.713;
	float l = distance(o, joueur);
	float clin = smoothstep(0.965, 0.99, sin(TIME * (0.5 + 0.23 * fract(s * 0.37)) + s * 4.0));
	ouvert = smoothstep(2.6, 4.2, l) * smoothstep(34.0, 20.0, l) * (1.0 - clin);
	q = VERTEX.xy;
	VERTEX.y *= max(ouvert, 0.02);
	VERTEX *= step(0.02, ouvert);
}

void fragment() {
	float fente = smoothstep(0.10, 0.20, abs(q.x));
	ALBEDO = vec3(0.02);
	EMISSION = vec3(0.62, 0.70, 0.34) * fente * smoothstep(1.0, 0.35, length(q)) * ouvert * 0.9;
	ROUGHNESS = 0.2;
	SPECULAR = 0.6;
}
