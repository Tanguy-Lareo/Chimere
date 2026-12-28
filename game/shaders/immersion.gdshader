// L'eau vue de l'intérieur : un voile plein écran calculé depuis la profondeur de l'image. Chaque rayon s'éteint avec la
// distance et reçoit la lumière qui descend de la surface : clair vers le haut, noir vers le fond, rais près du jour.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_test_disabled, depth_draw_never, fog_disabled, blend_premul_alpha;
#include "res://shaders/monde_commun.gdshaderinc"

uniform sampler2D profondeur : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec3 teinte = vec3(0.02, 0.10, 0.12);   // linéaire
uniform float trouble = 0.045;                  // extinction par mètre
uniform float nuit = 0.050;                     // perte de lumière par mètre de profondeur
uniform float rais = 1.0;
uniform float fond_noir = 0.065;                 // lumière qui reste tout au fond

void vertex() {
	POSITION = vec4(VERTEX.xy * 2.0, 1.0, 1.0);
}

void fragment() {
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(profondeur, SCREEN_UV).r, 1.0);
	float dist = v.w > 1e-6 ? length(v.xyz / v.w) : 900.0;
	vec4 l = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, 1.0, 1.0);
	vec3 dv = normalize(l.xyz / l.w);
	vec3 d = normalize((INV_VIEW_MATRIX * vec4(dv, 0.0)).xyz);
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	float z = max(-altitude(cam), 0.0);
	if (d.y > 0.001) dist = min(dist, z / d.y);
	dist = min(dist, 500.0);
	// Lumière ramassée le long du rayon : elle croît vers la surface, meurt vers le fond.
	float kk = trouble - nuit * d.y;
	if (abs(kk) < 1e-3) kk = 1e-3;
	float jour = exp(-nuit * z) * trouble * (1.0 - exp(-kk * dist)) / kk;
	float voile = 1.0 - exp(-trouble * dist);
	vec3 soleil = normalize(vec3(DIR_SOLEIL.x, 1.15, DIR_SOLEIL.z));   // réfracté : plus proche de l'aplomb
	float vers = max(dot(d, soleil), 0.0);
	vec3 col = teinte * (jour * (0.80 + 1.1 * pow(vers, 3.0)) + fond_noir * voile);
	// Rais : nappes de clarté qui descendent des creux des vagues.
	if (rais > 0.01) {
		float portee = min(dist, 34.0);
		float grain = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
		float s = 0.0;
		for (int i = 0; i < 14; i++) {
			float t = portee * (float(i) + 0.25 + 0.5 * grain) / 14.0;
			vec3 q = cam + d * t;
			float p = max(-altitude(q), 0.0);
			vec2 o = q.xz + defile + soleil.xz / soleil.y * p;
			float n = bruit2(o * 0.30 + vec2(TIME * 0.08, -TIME * 0.06)) * bruit2(o * 0.72 - vec2(TIME * 0.10, TIME * 0.04));
			s += smoothstep(0.26, 0.60, n) * exp(-t * trouble * 0.9 - p * (nuit * 1.7 + 0.02));
		}
		col += teinte * s / 14.0 * portee * 0.105 * rais * (0.35 + 1.5 * pow(vers, 2.0));
	}
	ALBEDO = col;
	ALPHA = voile;
}
