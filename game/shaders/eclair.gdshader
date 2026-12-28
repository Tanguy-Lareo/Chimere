// Éclair : ruban tourné vers l'œil, cœur blanc et halo bleu.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

uniform float force = 0.0;
uniform vec3 teinte = vec3(0.42, 0.58, 1.0);

void fragment() {
	float x = abs(UV.x * 2.0 - 1.0);
	float coeur = smoothstep(0.22, 0.05, x);
	float halo = pow(1.0 - x, 3.0);
	ALBEDO = (vec3(3.2, 3.4, 3.8) * coeur + teinte * halo * 1.25) * COLOR.a * force;
}
