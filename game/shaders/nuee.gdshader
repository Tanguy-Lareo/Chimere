// Nuée d'insectes au-dessus d'une eau : une colonne de points noirs qui bout sur place. Chaque grain trouve seul son vol.
// COLOR : quatre hasards. UV : coin du grain.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

uniform float force = 0.0;
uniform float hauteur = 15.0;
uniform float large = 2.6;
varying float opaque;

void vertex() {
	vec4 g = COLOR;
	float t = TIME * (0.55 + 0.9 * g.w), h = pow(g.x, 1.25);
	// Un fuseau : étroit à fleur d'eau, renflé au milieu, effiloché en haut ; toute la colonne ondule.
	float r = large * (0.25 + 1.1 * sin(3.14159 * clamp(h * 0.85 + 0.12, 0.0, 1.0))) * (0.25 + 0.75 * g.y);
	float a = g.z * 6.2832 + t * (g.w > 0.5 ? 1.3 : -1.7);
	vec3 p = vec3(cos(a) * r, 0.25 + h * hauteur, sin(a) * r);
	p += vec3(sin(t * 7.3 + g.y * 40.0), sin(t * 5.1 + g.z * 40.0) * 1.3, cos(t * 6.7 + g.x * 40.0)) * 0.22;
	p.xz += vec2(sin(TIME * 0.41 + h * 2.2), cos(TIME * 0.33 + h * 1.7)) * h * 1.5;
	vec3 v = (MODELVIEW_MATRIX * vec4(p, 1.0)).xyz;
	float d = length(v), s = 0.040 + 0.040 * g.w, m = max(s, d * 0.0017);
	opaque = force * clamp(s / m * 1.8, 0.45, 1.0) * smoothstep(420.0, 260.0, d) * smoothstep(0.4, 1.2, d);
	POSITION = PROJECTION_MATRIX * vec4(v + vec3(UV * m, 0.0), 1.0);
}

void fragment() {
	float r = 1.0 - length(UV);
	ALBEDO = vec3(0.010, 0.010, 0.012);
	ALPHA = smoothstep(0.0, 0.4, r) * opaque;
}
