// Nuage de toxine : volutes violettes à bords découpés, qui se dissipent.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"
uniform float age = 0.0;
varying vec3 monde;
void vertex() { monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float n = grain(monde.xy * 1.1 + TIME * 0.25) * 0.55 + grain(monde.xy * 2.7 - TIME * 0.35) * 0.45;
	float d = smoothstep(1.0, 0.25, r + (n - 0.5) * 0.9);
	d = floor(d * 4.0 + 0.5) / 4.0 * 0.6 + d * 0.4;             // paliers francs, comme des facettes
	vec3 col = mix(vec3(0.24, 0.12, 0.30), vec3(0.62, 0.36, 0.66), n);
	ALBEDO = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
	ALPHA = d * 0.62 * (1.0 - age * age);
}
