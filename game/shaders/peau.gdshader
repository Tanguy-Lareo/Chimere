// Peau unique de la créature : teinte + motif procédural, modulé par la couleur de sommet.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec3 tint : source_color = vec3(0.3, 0.27, 0.22);
uniform int pattern = 0; // 0 uni, 1 écailles, 2 pelage, 3 taches
uniform float pattern_scale = 9.0;
uniform float rough = 0.9;
uniform float highlight = 0.0; // sélection dans le builder

varying vec3 lpos;
varying vec3 lnrm;

vec3 hash3(vec3 p) {
	p = vec3(dot(p, vec3(127.1, 311.7, 74.7)), dot(p, vec3(269.5, 183.3, 246.1)), dot(p, vec3(113.5, 271.9, 124.6)));
	return fract(sin(p) * 43758.5453);
}

float vnoise(vec3 p) {
	vec3 i = floor(p); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	float n = mix(mix(mix(hash3(i).x, hash3(i + vec3(1, 0, 0)).x, f.x), mix(hash3(i + vec3(0, 1, 0)).x, hash3(i + vec3(1, 1, 0)).x, f.x), f.y),
		mix(mix(hash3(i + vec3(0, 0, 1)).x, hash3(i + vec3(1, 0, 1)).x, f.x), mix(hash3(i + vec3(0, 1, 1)).x, hash3(i + vec3(1, 1, 1)).x, f.x), f.y), f.z);
	return n;
}

// Voronoï : x = distance au bord, y = aléa de la cellule
vec2 voronoi(vec3 p) {
	vec3 i = floor(p); vec3 f = fract(p);
	float d1 = 8.0; float d2 = 8.0; float id = 0.0;
	for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) {
		vec3 g = vec3(float(x), float(y), float(z));
		vec3 o = hash3(i + g);
		float d = length(g + o - f);
		if (d < d1) { d2 = d1; d1 = d; id = o.x; } else if (d < d2) { d2 = d; }
	}
	return vec2(d2 - d1, id);
}

void vertex() {
	lpos = VERTEX;
	lnrm = NORMAL;
}

void fragment() {
	vec3 p = lpos * pattern_scale;
	float m = 1.0;
	float r = rough;
	if (pattern == 1) {
		vec2 v = voronoi(p * 1.6);
		m = mix(0.55, 1.0, smoothstep(0.0, 0.12, v.x)) * mix(0.82, 1.1, v.y);
		r = mix(0.55, 0.8, v.y);
	} else if (pattern == 2) {
		float n = vnoise(vec3(p.x * 6.0, p.y * 1.2, p.z * 6.0)) * 0.6 + vnoise(p * 2.0) * 0.4;
		m = mix(0.7, 1.12, n);
		r = 1.0;
	} else if (pattern == 3) {
		float n = vnoise(p * 0.55) * 0.7 + vnoise(p * 1.7) * 0.3;
		m = mix(1.05, 0.45, smoothstep(0.5, 0.58, n));
	} else {
		m = mix(0.92, 1.06, vnoise(p * 0.8));
	}
	vec3 col = tint * COLOR.rgb * m;
	ALBEDO = col;
	ROUGHNESS = r;
	SPECULAR = 0.25;
	EMISSION = vec3(0.25, 0.85, 0.8) * highlight * 0.35;
}
