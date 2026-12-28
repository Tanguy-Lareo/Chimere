// Halo d'air autour du globe, plus vif du côté du soleil.
shader_type spatial;
render_mode unshaded, blend_add, cull_front, depth_draw_never, shadows_disabled;

uniform vec4 teinte : source_color = vec4(0.5, 0.7, 1.0, 1.0);
uniform vec3 soleil = vec3(0.55, 0.45, 0.70);
varying vec3 nm;

void vertex() { nm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }

void fragment() {
	float f = clamp(dot(normalize(NORMAL), -normalize(VIEW)), 0.0, 1.0);
	float halo = pow(clamp(f * 2.1, 0.0, 1.0), 2.6);
	ALBEDO = teinte.rgb * halo * (0.16 + 0.85 * smoothstep(-0.45, 0.8, dot(nm, normalize(soleil))));
}
