// Banc de poissons : chaque bête est placée ici, sans calcul côté jeu. Le banc tourne sur lui-même, s'étire dans sa course et
// s'ouvre autour de la créature qui approche.
shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 forme = vec3(5.0, 2.2, 5.0);   // demi-axes (m)
uniform vec3 course = vec3(0.0, 0.0, 1.0);  // vitesse du centre (m/s, scène)
uniform float ronde = 0.35;                 // tours : 0 = tous dans le même sens, 1 = pelote
uniform float taille = 1.0;
uniform float effroi = 0.0;                 // 0 calme, 1 panique
uniform float horloge = 0.0;                // temps propre du banc : il s'accélère sans saut
uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
uniform float rayon = 1.0;
uniform vec3 dos : source_color = vec3(0.16, 0.22, 0.25);
uniform vec3 flanc : source_color = vec3(0.62, 0.68, 0.68);
uniform float luisant = 0.0;
varying vec3 teinte;
varying float eclat;

vec3 place(vec4 g, float t) {
	float r = sqrt(g.y) * (1.0 + 0.9 * effroi);
	float a = g.x * 6.2831853 + t * (0.55 + 0.35 * g.z) * ronde * (1.25 - 0.6 * g.y);
	vec3 p = vec3(cos(a) * r, (g.w * 2.0 - 1.0) * sqrt(max(1.0 - r * r * 0.6, 0.08)), sin(a) * r) * forme;
	p += vec3(sin(t * 0.9 + g.z * 30.0), sin(t * 0.7 + g.x * 25.0) * 0.6, cos(t * 0.8 + g.w * 28.0)) * 0.32 * taille;
	p.y += sin(a * 2.0 + t * 0.4) * forme.y * 0.25;
	// Le banc s'étire dans sa course.
	vec3 v = normalize(course + vec3(1e-4));
	p += v * dot(p, v) * 0.55 * (1.0 - ronde * 0.6);
	return p;
}

vec3 fuite(vec3 p) {
	vec3 e = p - joueur;
	float l = length(e);
	float portee = rayon * 1.6 + 2.6;
	return e / max(l, 0.05) * smoothstep(portee, 0.4, l) * portee * 0.85;
}

void vertex() {
	vec3 c = MODEL_MATRIX[3].xyz;
	vec4 g = INSTANCE_CUSTOM;
	vec3 p0 = c + place(g, horloge);
	vec3 p1 = c + place(g, horloge + 0.12);
	vec3 f0 = fuite(p0);
	vec3 av = normalize((p1 + fuite(p1) - p0 - f0) / 0.12 + course + f0 * 0.8);
	av.y *= 0.6;
	av = normalize(av);
	vec3 p = p0 + f0;
	p.y -= max(altitude(p) + 0.35, 0.0);
	vec3 dr = normalize(cross(vec3(0.0, 1.0, 0.0), av));
	vec3 ha = cross(av, dr);
	vec3 m = (inverse(MODEL_MATRIX) * vec4(VERTEX, 1.0)).xyz;
	vec3 n = (inverse(MODEL_MATRIX) * vec4(NORMAL, 0.0)).xyz;
	float e = taille * (0.75 + 0.5 * fract(g.x * 7.7 + g.w * 3.1));
	// Coup de queue.
	float bat = sin(horloge * (9.0 + 5.0 * effroi) / max(taille, 0.6) + g.x * 50.0 - m.z * 5.0);
	m.x += bat * 0.11 * smoothstep(0.12, -0.45, m.z);
	VERTEX = p + (dr * m.x + ha * m.y + av * m.z) * e;
	NORMAL = normalize(dr * n.x + ha * n.y + av * n.z);
	teinte = mix(flanc, dos, smoothstep(-0.25, 0.55, n.y)) * (0.8 + 0.4 * fract(g.z * 9.1));
	eclat = luisant * step(m.y, 0.02) * step(-0.12, m.z);
}

void fragment() {
	ALBEDO = teinte;
	METALLIC = 0.25;
	ROUGHNESS = 0.38;
	SPECULAR = 0.6;
	if (!FRONT_FACING) NORMAL = -NORMAL;
	EMISSION = vec3(0.10, 0.75, 0.85) * eclat * 1.6;
}
