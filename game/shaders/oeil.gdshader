// L'œil au fond de la fosse : clos et sombre de loin, il s'ouvre quand la bête descend vers lui, et la suit.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
uniform float rayon = 1.0;
uniform float tour = 0.0;
varying vec3 dedans;     // direction depuis le centre, repère de l'orbite
varying flat vec3 vise;
varying flat float ouvert;

void vertex() {
	dedans = normalize(VERTEX);
	vec3 c = MODEL_MATRIX[3].xyz;
	vec3 v = joueur - c;
	float l = length(v);
	vec3 u = normalize((transpose(mat3(MODEL_MATRIX)) * v));
	// Le regard ne quitte pas l'orbite ; il hésite, puis se fixe.
	u = normalize(u + vec3(sin(TIME * 0.37), 0.0, cos(TIME * 0.29)) * 0.05);
	u.y = max(u.y, 0.62);
	vise = normalize(u);
	float clin = smoothstep(0.985, 0.998, sin(TIME * 0.43 + 0.6 * sin(TIME * 0.17)));
	ouvert = smoothstep(40.0, 17.0, l) * (1.0 - clin);
}

void fragment() {
	vec3 d = normalize(dedans);
	// Paupières : elles se ferment l'une vers l'autre selon z, en amande selon x.
	float fente = ouvert * 0.62 * sqrt(max(1.0 - d.x * d.x * 1.25, 0.0));
	float bord = abs(d.z) - fente;
	float a = acos(clamp(dot(d, vise), -1.0, 1.0));
	vec3 col;
	vec3 emi = vec3(0.0);
	float rug = 0.25;
	if (bord > 0.0) {
		float pli = 0.5 + 0.5 * sin(bord * 46.0 + bruit3(d * 7.0) * 5.0);
		col = vec3(0.020, 0.019, 0.024) * (0.6 + 0.8 * pli) * (0.7 + 0.6 * bruit3(d * 19.0));
		emi = vec3(0.05, 0.75, 0.62) * smoothstep(0.030, 0.0, bord) * (0.30 + 0.25 * sin(TIME * 0.9));
		rug = 0.7;
	} else {
		vec3 x = normalize(cross(vise, vec3(0.0, 0.0, 1.0)));
		vec3 y = cross(x, vise);
		vec2 q = vec2(dot(d, x), dot(d, y));
		float an = atan(q.y, q.x);
		float iris = 0.40;
		float fibres = bruit2(vec2(an * 9.0, a * 7.0)) * 0.6 + bruit2(vec2(an * 26.0, a * 3.0)) * 0.4;
		float pupille = length(q * vec2(4.6, 1.25)) - mix(0.30, 0.16, ouvert);
		float veine = smoothstep(0.05, 0.0, abs(bruit3(d * 6.0) - 0.5)) * smoothstep(0.45, 0.8, a);
		col = mix(vec3(0.30, 0.31, 0.27), vec3(0.22, 0.03, 0.03), veine * 0.8);
		float ir = smoothstep(iris + 0.015, iris - 0.015, a);
		vec3 ci = mix(vec3(0.03, 0.42, 0.38), vec3(0.62, 0.46, 0.10), smoothstep(0.34, 0.12, a)) * (0.35 + 0.95 * fibres);
		col = mix(col, ci, ir);
		emi = ci * ir * 0.85 * ouvert;
		float an2 = smoothstep(0.05, 0.0, abs(a - iris));
		col *= 1.0 - 0.8 * an2;
		emi *= 1.0 - 0.7 * an2;
		float noir = smoothstep(0.02, -0.02, pupille) * ir;
		col = mix(col, vec3(0.001), noir);
		emi *= 1.0 - noir;
		// Ombre portée de la paupière.
		float omb = smoothstep(-0.16, 0.0, bord);
		col *= 1.0 - 0.75 * omb;
		emi *= 1.0 - 0.6 * omb;
		emi += vec3(0.02, 0.022, 0.02) * (1.0 - ir) * ouvert;
	}
	ALBEDO = col;
	EMISSION = emi;
	ROUGHNESS = rug;
	SPECULAR = 0.5;
}
