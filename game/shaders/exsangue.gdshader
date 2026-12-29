// Posé sur la peau d'une bête morte : la couleur s'en va, le dessous s'assombrit.
shader_type spatial;
render_mode unshaded, blend_mul, shadows_disabled, depth_draw_never, fog_disabled;

uniform float force = 1.0;

void fragment() {
	vec3 n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	ALBEDO = mix(vec3(1.0), vec3(0.56, 0.66, 0.68) * mix(0.60, 1.0, smoothstep(-0.6, 0.7, n.y)), force);
}
