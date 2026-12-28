// Nappe de brume : grand panneau vertical tourné vers la caméra, fondu contre le décor.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;
#include "res://shaders/monde_commun.gdshaderinc"

uniform sampler2D profondeur : hint_depth_texture, repeat_disable, filter_nearest;
uniform float opacite = 0.34;
instance uniform float graine_nappe = -1.0;
varying flat float graine;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	graine = graine_nappe < 0.0 ? hash21(o.xz) * 57.0 : graine_nappe;
	vec3 v = INV_VIEW_MATRIX[3].xyz - o;
	vec2 f = normalize(v.xz + 1e-4);
	vec2 taille = vec2(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz));
	vec3 w = o + vec3(f.y, 0.0, -f.x) * VERTEX.x * taille.x + vec3(0.0, 1.0, 0.0) * VERTEX.y * taille.y;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz;
}

void fragment() {
	vec2 u = UV * 2.0 - 1.0;
	float forme = smoothstep(1.0, 0.15, abs(u.x)) * smoothstep(1.0, 0.0, abs(u.y));
	float n = fbm2(vec2(UV.x * 5.0 + graine + TIME * 0.025, UV.y * 2.2 - TIME * 0.012 + graine), 4);
	float a = forme * smoothstep(0.28, 0.75, n);
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(profondeur, SCREEN_UV).r, 1.0);
	float ecart = VERTEX.z - v.z / v.w;
	a *= smoothstep(0.0, 7.0, ecart) * smoothstep(7.0, 26.0, -VERTEX.z);
	ALBEDO = brume_air * 1.28;
	// La nappe flotte sur l'eau : sa moitié immergée, que la surface ne sait pas masquer, blanchirait la mer.
	a *= smoothstep(0.0, 1.6, altitude((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz));
	a *= opacite;
	ALPHA = (a > 0.0 && a < 1.0) ? a : 0.0; // écarte aussi les NaN
}
