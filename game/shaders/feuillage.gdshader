// Houppiers, palmes et grandes feuilles : même matière que le décor, bercée par le vent, traversée par la lumière.
shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_disabled;
#ifdef FONDU
#include "res://shaders/fondu.gdshaderinc"
#endif
#include "res://shaders/monde_commun.gdshaderinc"

uniform float vent = 0.10;
uniform float contre_jour = 0.30;

void vertex() {
#ifdef FONDU
	fondu_part = smoothstep(-1.6, 1.6, distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD) - fondu.x);
#endif
	vec3 o = MODEL_MATRIX[3].xyz;
	float haut = max(VERTEX.y - o.y, 0.0);
	float rafale = bruit2((o.xz + defile) * 0.05 + TIME * 0.35) - 0.4;
	float fremi = sin(TIME * 1.7 + (VERTEX.x + defile.x) * 0.9 + (VERTEX.z + defile.y) * 1.1 + VERTEX.y * 0.7);
	VERTEX.xz += vec2(0.85, 0.5) * (rafale + fremi * 0.22) * vent * min(haut, 7.0) * 0.35;
	VERTEX.y += fremi * vent * 0.12 * min(haut, 3.0);
}

void fragment() {
#ifdef FONDU
	if ((fondu_grain(FRAGCOORD.xy) < fondu_part) == (fondu.y > 0.0)) { discard; }
#endif
	ALBEDO = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	ROUGHNESS = 1.0;
	if (!FRONT_FACING) NORMAL = -NORMAL;
	BACKLIGHT = ALBEDO * contre_jour;
	EMISSION += ALBEDO * jour_dehors.rgb;
}
