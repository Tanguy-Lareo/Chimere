// Rochers, vase et algues à facettes : couleur au sommet, or vers la lumière, brun noir à l'ombre. UV.y : souplesse des plantes.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"

uniform float fondu = 1.0;                 // 0 : dissous dans l'eau (changement d'échelle)
varying vec3 monde;

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float s = UV.y;
	float t = TIME * 0.7 + UV.x * 6.28 + monde.x * 0.15;
	VERTEX.x += (sin(t) + 0.4 * sin(t * 2.3 + monde.y * 0.4)) * s * 0.55;
	VERTEX.z += cos(t * 0.8) * s * 0.2;
}

void fragment() {
	vec3 n = normalize(NORMAL);
	if (!FRONT_FACING) n = -n;
	vec3 L = vers_trouee(VERTEX);
	float lum = dot(n, L);
	vec3 base = COLOR.rgb;
	float feuille = step(0.001, UV.y);                          // les plantes laissent passer la lumière
	lum = mix(lum, abs(lum) * 0.75 + 0.18, feuille);
	vec3 col = mix(base * vec3(0.24, 0.25, 0.28), base * vec3(0.66, 0.62, 0.59), smoothstep(-0.45, 0.45, lum));
	col = mix(col, base * vec3(1.36, 1.24, 1.02), smoothstep(0.38, 0.92, lum));
	// Matière peinte : grandes nuances douces, jamais du grain d'image.
	col *= 0.95 + 0.10 * grain(monde.xy * 0.5 + monde.z * vec2(0.23, 0.31));
	vec3 lc = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
	ALBEDO = mix(eau(SCREEN_UV, VIEWPORT_SIZE.x / VIEWPORT_SIZE.y, TIME) * mix(1.0, 0.05, amb(6).z * 0.8), lc, fondu);
}
