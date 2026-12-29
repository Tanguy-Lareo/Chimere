// Lac noir des montagnes creuses : une eau opaque, sans fond, où ne traînent que les reflets des champignons.
shader_type spatial;
render_mode unshaded, shadows_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

const int NB = 10;
uniform vec4 foyers[NB];   // position (repère de la planète), portée
uniform vec4 teintes[NB];  // teinte, force
uniform vec4 onde = vec4(0.0, 0.0, 0.0, 0.0);   // la bête dans l'eau : position, vigueur
varying vec3 ici;
varying vec3 oeil;

void vertex() {
	ici = VERTEX;
	oeil = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
}

void fragment() {
	vec3 h = normalize(ici), x = normalize(cross(h, vec3(0.31, 0.22, 0.93))), z = cross(h, x);
	vec2 q = vec2(dot(ici, x), dot(ici, z));
	// Une eau presque morte : deux houles très lentes, et les ronds de la bête.
	vec2 g = vec2(sin(q.x * 0.9 + TIME * 0.35) + 0.6 * sin(q.y * 2.3 - TIME * 0.5 + q.x), cos(q.y * 1.1 - TIME * 0.3) + 0.6 * sin(q.x * 2.7 + TIME * 0.45 - q.y)) * 0.010;
	vec3 o = ici - onde.xyz; float d = length(o);
	g += vec2(dot(o, x), dot(o, z)) / max(d, 0.1) * sin(d * 5.0 - TIME * 6.0) * 0.07 * onde.w * exp(-d * 0.32) * smoothstep(0.2, 0.9, d);
	vec3 n = normalize(h + x * g.x + z * g.y), v = normalize(ici - oeil), r = reflect(v, n);
	float f = 0.06 + 0.94 * pow(1.0 - clamp(dot(-v, n), 0.0, 1.0), 4.0);
	vec3 c = vec3(0.0025, 0.0035, 0.0045);
	for (int i = 0; i < NB; i++) {
		if (teintes[i].a <= 0.0) continue;
		vec3 l = foyers[i].xyz - ici; float dl = length(l); l /= dl;
		// Le reflet s'étire vers l'œil : on resserre l'écart en hauteur.
		vec3 e = r - l; float haut = dot(e, h); e -= h * haut;
		float s = exp(-(dot(e, e) * 60.0 + haut * haut * 7.0));
		vec3 t = pow(teintes[i].rgb, vec3(2.2));
		c += t * teintes[i].a * (s * f * 2.6 + 0.012 / (1.0 + dl * dl * 0.05));
	}
	ALBEDO = c;
}
