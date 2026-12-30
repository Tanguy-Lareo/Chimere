// Trait de lumière au-dessus d'un lieu inconnu : discret, il s'efface quand on approche.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

global uniform vec3 astre;
global uniform vec4 nuit_ciel;
varying float loin;

void vertex() {
	loin = length((MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz);
}

void fragment() {
	float bord = pow(abs(dot(normalize(NORMAL), normalize(VIEW))), 1.6);
	float haut = smoothstep(0.0, 0.55, UV.y) * smoothstep(1.0, 0.9, UV.y);
	float onde = 0.72 + 0.28 * sin(UV.y * 38.0 - TIME * 0.8);
	ALBEDO = mix(vec3(0.75, 0.88, 1.0), astre, 0.45) * bord * haut * onde * 0.42 * smoothstep(35.0, 90.0, loin) * (1.0 - 0.55 * nuit_ciel.w);
}
