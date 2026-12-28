// Faisceau du visiteur : colonne de lumière froide où la poussière remonte. « ouvert » : de fermé (0) à plein (1).
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

uniform float ouvert = 1.0;
uniform vec3 teinte = vec3(0.62, 0.90, 0.86);
varying float h;

float hasard(vec2 p) { return fract(sin(dot(p, vec2(41.7, 289.3))) * 43758.5); }

void vertex() { h = UV.y; }

void fragment() {
	// Plein de face, éteint sur les bords : on lit un volume, pas un cône.
	float bord = pow(abs(dot(normalize(NORMAL), normalize(VIEW))), 1.6);
	vec2 c = vec2(floor(UV.x * 90.0), floor(UV.y * 46.0 + TIME * (1.6 + 1.8 * hasard(vec2(floor(UV.x * 90.0), 3.0)))));
	float grain = step(0.965, hasard(c)) * smoothstep(0.0, 0.5, bord);
	float onde = 0.82 + 0.18 * sin(UV.y * 40.0 + TIME * 5.0);
	float a = (0.20 * onde + 0.55 * grain) * bord * smoothstep(1.0, 0.9, h + (1.0 - ouvert)) * mix(1.0, 0.45, h) * ouvert;
	ALBEDO = teinte * a;
}
