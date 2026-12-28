// Marque au sol d'un danger qui vient : bord net, remplissage qui se referme. UV de -1 à 1.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float avancee = 0.0;     // 0 : rien, 1 : imminent
uniform float reste = 0.0;       // lueur après le coup
uniform float foudre = 1.0;      // 1 : arcs électriques ; 0 : eau qui gronde
uniform vec3 teinte = vec3(0.45, 0.65, 1.0);

void vertex() {
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(v * 0.988, 1.0);
}

void fragment() {
	float r = length(UV);
	if (r > 1.0) discard;
	float a = atan(UV.y, UV.x);
	float bord = smoothstep(0.86, 0.95, r) * smoothstep(1.0, 0.97, r);
	float front = 1.0 - avancee;
	float onde = smoothstep(front - 0.02, front + 0.05, r) * smoothstep(front + 0.38, front + 0.05, r);
	// Arcs : lignes de bruit très fines, retirées dix fois par seconde.
	float t = floor(TIME * 11.0);
	float n = bruit2(vec2(a * 3.0 + t * 7.3, r * 6.0 - t * 1.7)) * 0.65 + bruit2(vec2(a * 8.0 - t * 3.1, r * 15.0 + t)) * 0.35;
	float arc = smoothstep(0.045, 0.0, abs(n - 0.5)) * smoothstep(1.0, 0.7, r) * smoothstep(0.02, 0.2, avancee);
	float vague = 0.5 + 0.5 * sin(r * 26.0 + TIME * 9.0);
	float x = bord * (0.35 + 0.65 * avancee) * smoothstep(0.0, 0.12, avancee) + onde * 0.20 * avancee + mix(vague * 0.10 * avancee, arc * (0.35 + 0.9 * avancee), foudre);
	x += reste * (0.9 * exp(-r * 5.0) + 0.7 * smoothstep(0.06, 0.0, abs(n - 0.5)) * exp(-r * 2.2));
	ALBEDO = mix(teinte, vec3(1.0), clamp(x * 0.5, 0.0, 0.6)) * x;
}
