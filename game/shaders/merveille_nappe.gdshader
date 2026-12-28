// Eau en altitude : ruisseaux et vasques. Teinte par sommet, reflet du ciel ; UV.x < 500 : eau courante (y = sens du courant).
shader_type spatial;
render_mode cull_disabled, shadows_disabled, depth_draw_never, diffuse_lambert, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

float onde(vec2 p) { return bruit2(p + vec2(TIME * 0.21, TIME * 0.13)) + 0.6 * bruit2(p * 2.1 + vec2(-TIME * 0.32, TIME * 0.19)); }

void fragment() {
	float court = 1.0 - step(500.0, UV.x);
	vec2 p = mix(UV * 1.6, vec2(UV.x * 2.0, UV.y * 0.8 - TIME * 1.7), court);
	float e = 0.12;
	float o0 = onde(p);
	vec2 pente = vec2(onde(p + vec2(e, 0.0)) - o0, onde(p + vec2(0.0, e)) - o0) / e * mix(0.018, 0.06, court);
	vec3 n = normalize(NORMAL + (VIEW_MATRIX * vec4(pente.x, 0.0, pente.y, 0.0)).xyz);
	vec3 r = (INV_VIEW_MATRIX * vec4(reflect(-VIEW, n), 0.0)).xyz;
	r.y = abs(r.y) + 0.01;
	float fres = 0.03 + 0.80 * pow(1.0 - clamp(dot(VIEW, n), 0.0, 1.0), 4.0);
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float ecume = court * smoothstep(0.60, 0.78, bruit2(vec2(UV.x * 1.3, UV.y * 0.30 - TIME * 0.75)) * 0.6 + bruit2(vec2(UV.x * 3.1, UV.y * 0.7 - TIME * 1.6)) * 0.4);
	ALBEDO = mix(c * (1.0 - fres), vec3(0.75, 0.79, 0.80), ecume * 0.75);
	EMISSION = ciel(normalize(r), 3) * fres * 0.9;
	ROUGHNESS = 0.35;
	SPECULAR = 0.3;
	ALPHA = clamp(mix(COLOR.a, 1.0, max(fres, ecume * 0.6)), 0.0, 1.0);
}
