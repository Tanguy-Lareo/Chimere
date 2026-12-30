// Empreintes d'une foule de bêtes : deux onglons ou une patte griffue, creusés dans la terre, plus sombres et luisants près de l'eau.
// INSTANCE_CUSTOM : x 0 = onglons, 1 = patte ; y profondeur ; z humidité.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, diffuse_burley, specular_schlick_ggx;

uniform float force = 0.0;
varying vec3 q;
varying float loin;

void vertex() {
	q = INSTANCE_CUSTOM.xyz;
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	loin = smoothstep(120.0, 45.0, length(v));
	// Rapprochée de l'œil sans bouger à l'écran : les facettes du sol ne la recouvrent pas.
	POSITION = PROJECTION_MATRIX * vec4(v * (1.0 - 0.10 / max(length(v), 1.0)), 1.0);
}

float ovale(vec2 p, vec2 c, vec2 r) { return 1.0 - length((p - c) / r); }

void fragment() {
	vec2 u = UV * 2.0 - 1.0;
	float onglons = max(ovale(u, vec2(-0.30, 0.05 + 0.10 * u.x), vec2(0.27, 0.78)), ovale(u, vec2(0.30, 0.05 - 0.10 * u.x), vec2(0.27, 0.78)));
	float patte = ovale(u, vec2(0.0, 0.34), vec2(0.46, 0.38));
	for (int i = 0; i < 4; i++) {
		float a = (float(i) - 1.5) * 0.46;
		patte = max(patte, ovale(u, vec2(sin(a) * 0.72, 0.18 - cos(a) * 0.68), vec2(0.17, 0.24)));
	}
	float f = mix(onglons, patte, step(0.5, q.x));
	float a = smoothstep(0.0, 0.28, f);
	ALBEDO = mix(vec3(0.020, 0.016, 0.012), vec3(0.006, 0.007, 0.008), q.z);
	ROUGHNESS = mix(0.95, 0.22, q.z);
	SPECULAR = mix(0.1, 0.5, q.z);
	ALPHA = a * (0.45 + 0.45 * q.y) * loin * force;
}
