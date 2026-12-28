// Vapeur et embruns : panneau tourné vers la caméra, bruit qui monte. Le pied du panneau est à l'origine du nœud.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;
#include "res://shaders/monde_commun.gdshaderinc"
#include "res://shaders/merveille_commun.gdshaderinc"

uniform sampler2D profondeur : hint_depth_texture, repeat_disable, filter_nearest;
instance uniform float graine = 0.0;
instance uniform float force = 0.4;
instance uniform float montee = 0.1;
instance uniform float periode = 0.0;
instance uniform float phase = 0.0;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	vec3 h = normalize(MODEL_MATRIX[1].xyz);
	vec3 v = INV_VIEW_MATRIX[3].xyz - o;
	vec3 d = normalize(cross(h, v) + vec3(1e-4, 0.0, 0.0));
	vec3 w = o + d * VERTEX.x * length(MODEL_MATRIX[0].xyz) + h * (VERTEX.y + 0.46) * length(MODEL_MATRIX[1].xyz);
	VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz;
}

void fragment() {
	float y = 1.0 - UV.y;
	float x = (UV.x * 2.0 - 1.0) / mix(mix(0.38, 1.0, y), 1.0, smoothstep(0.09, 0.04, montee));
	float forme = smoothstep(1.0, 0.10, abs(x)) * smoothstep(1.0, 0.35, y) * smoothstep(0.0, mix(0.34, 0.07, smoothstep(0.45, 0.6, force)), y);
	float n = fbm2(vec2(UV.x * 3.1 + graine * 17.0 + TIME * 0.02, y * 2.6 - TIME * montee * 2.6 + graine * 31.0), 4);
	// Les panaches de geyser sont denses et blancs ; les brumes restent des voiles.
	float dense = smoothstep(0.55, 1.0, force);
	float a = forme * smoothstep(0.26 - 0.16 * dense, 0.74 - 0.24 * dense, n + 0.12 * (1.0 - y));
	if (periode > 0.5) a *= bouffee(TIME, periode, phase);
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(profondeur, SCREEN_UV).r, 1.0);
	float ecart = VERTEX.z - v.z / v.w;
	a *= smoothstep(0.0, 3.5, ecart) * smoothstep(2.0, 11.0, -VERTEX.z) * force;
	ALBEDO = mix(brume_air * 1.35, nuage_clair, 0.7) * (0.72 + 0.62 * n);
	ALBEDO = mix(ALBEDO, vec3(0.93, 0.95, 0.97) * (0.58 + 0.75 * n), 0.65 * dense);
	ALPHA = (a > 0.0 && a < 1.0) ? a : 0.0;
}
