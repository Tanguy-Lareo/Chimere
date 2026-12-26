// Peau unique de la créature : teinte + motif procédural, modulé par la couleur de sommet.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec3 tint : source_color = vec3(0.3, 0.27, 0.22);
uniform int pattern = 0; // 0 cuir, 1 crocodile, 2 chimpanzé, 3 cheval, 4 dromadaire
uniform float pattern_scale = 9.0;
uniform float rough = 0.9;
uniform float highlight = 0.0; // sélection dans le builder

// Articulations (monde) : xyz = centre, w = rayon. L'éclairage y est fondu pour masquer les raccords.
uniform vec4 joints[32];
uniform int joint_count = 0;
uniform float joint_blend = 0.78;

varying vec3 wpos;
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
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	lnrm = NORMAL;
}

void fragment() {
	vec3 p = lpos * pattern_scale;
	float m = 1.0;
	float r = rough;
	float spec = 0.25;
	if (pattern == 1) {
		// Crocodile : écailles en plaques, joints sombres.
		vec2 v = voronoi(p * 1.6);
		m = mix(0.55, 1.0, smoothstep(0.0, 0.12, v.x)) * mix(0.82, 1.1, v.y);
		r = mix(0.55, 0.8, v.y);
	} else if (pattern == 2) {
		// Chimpanzé : poil long et sombre, en mèches.
		float n = vnoise(vec3(p.x * 6.0, p.y * 1.2, p.z * 6.0)) * 0.6 + vnoise(p * 2.0) * 0.4;
		m = mix(0.55, 1.08, n);
		r = 1.0;
		spec = 0.1;
	} else if (pattern == 3) {
		// Cheval : robe rase et lisse, léger lustre, grain fin.
		float n = vnoise(vec3(p.x * 3.0, p.y * 9.0, p.z * 3.0));
		m = mix(0.93, 1.05, n) * mix(0.96, 1.03, vnoise(p * 0.5));
		r = 0.58;
		spec = 0.4;
	} else if (pattern == 4) {
		// Dromadaire : laine courte en touffes mates.
		float n = vnoise(p * 1.5) * 0.55 + vnoise(p * 4.5) * 0.45;
		m = mix(0.76, 1.14, smoothstep(0.2, 0.8, n));
		r = 1.0;
		spec = 0.08;
	} else {
		// Cuir nu.
		m = mix(0.92, 1.06, vnoise(p * 0.8));
	}
	// Fondu des raccords : près d'une articulation, les deux pièces partagent une normale lissée
	// (celle d'une sphère centrée sur l'articulation) et une teinte commune.
	float jw = 0.0;
	vec3 jn = vec3(0.0);
	for (int i = 0; i < joint_count; i++) {
		vec3 d = wpos - joints[i].xyz;
		float dist = length(d);
		float w = 1.0 - smoothstep(joints[i].w * 0.5, joints[i].w, dist);
		jn += w * d / max(dist, 1e-4);
		jw = max(jw, w);
	}
	vec3 vcol = COLOR.rgb;
	if (jw > 0.0 && dot(jn, jn) > 1e-6) {
		vec3 wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
		wn = normalize(mix(wn, normalize(jn), jw * joint_blend));
		NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
		vcol = mix(vcol, vec3(0.86), jw * joint_blend);
		m = mix(m, 1.0, jw * 0.5);
	}
	vec3 col = tint * vcol * m;
	ALBEDO = col;
	ROUGHNESS = r;
	SPECULAR = spec;
	EMISSION = vec3(0.25, 0.85, 0.8) * highlight * 0.35;
}
