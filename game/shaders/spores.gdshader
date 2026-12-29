// Spores des profondeurs : chaque triangle part du même point et trouve seul sa place, sa chute et son balancement.
// CUSTOM0 : hauteur de chute, rayon, vitesse, taille. COLOR.a : graine.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled, cull_disabled;
#include "res://shaders/creux_vie.gdshaderinc"
varying float eclat;

void vertex() {
	float g = COLOR.a, chute = CUSTOM0.x;
	vec3 haut = normalize(VERTEX), x = normalize(cross(haut, vec3(0.31, 0.22, 0.93))), z = cross(haut, x);
	float t = fract(g * 7.31 + TIME * CUSTOM0.z / chute), a = g * 97.0, l = CUSTOM0.y * sqrt(fract(g * 53.7));
	vec3 p = VERTEX + (x * cos(a) + z * sin(a)) * l - haut * t * chute;
	p += x * 0.22 * sin(TIME * 0.31 + g * 41.0) + z * 0.22 * cos(TIME * 0.27 + g * 67.0);
	// Les pas les soulèvent.
	vec3 v = p - creux_bete.xyz; float dv = length(v); p += (v / max(dv, 0.2) + haut) * 0.9 * creux_bete.w * exp(-dv * dv * 0.12);
	mat3 m = transpose(mat3(MODEL_MATRIX));
	float d = length((VIEW_MATRIX * MODEL_MATRIX * vec4(p, 1.0)).xyz), s = max(CUSTOM0.w, d * 0.0011);
	eclat = smoothstep(0.0, 0.08, t) * smoothstep(1.0, 0.75, t) * smoothstep(55.0, 25.0, d) * smoothstep(0.5, 1.5, d) * (CUSTOM0.w / s) * (0.6 + 0.4 * sin(TIME * 0.9 + g * 211.0)) * vie_creux(p);
	VERTEX = p + (m * INV_VIEW_MATRIX[0].xyz * UV.x + m * INV_VIEW_MATRIX[1].xyz * UV.y) * s;
}

void fragment() {
	float r = clamp(1.0 - length(UV), 0.0, 1.0);
	ALBEDO = pow(COLOR.rgb, vec3(2.2)) * 1.6;
	ALPHA = r * r * eclat;
}
