// Mode cellule : eau, lumière et brume partagées par tous les shaders « cellule_ ».
// « ambiance » : texture de 16 × 1 texels flottants écrite par Ambiance (Eau.cs), une seule par scène.
//  0 haut   1 milieu   2 bas   3 lueur de surface (a : force)   4 fond de vase
//  5 joueur (repère monde, a : rayon de vue)   6 densité de brume, distance du plan de jeu, obscurité, altitude 0-1
uniform sampler2D ambiance : filter_nearest, repeat_disable;

vec4 amb(int i) { return texelFetch(ambiance, ivec2(i, 0), 0); }

float alea21(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float grain(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(alea21(i), alea21(i + vec2(1, 0)), f.x), mix(alea21(i + vec2(0, 1)), alea21(i + vec2(1, 1)), f.x), f.y);
}

// Rais de lumière en éventail depuis un point au-dessus de l'écran.
float rais(vec2 uv, float aspect, float t) {
	vec2 d = (uv - vec2(0.50, -0.42)) * vec2(aspect, 1.0);
	float a = atan(d.x, d.y);
	float l = length(d);
	float n = grain(vec2(a * 9.0 + t * 0.040, t * 0.05)) * 0.45 + grain(vec2(a * 31.0 - t * 0.06, 9.0 + t * 0.08)) * 0.55;
	float r = smoothstep(0.42, 0.95, n);
	return r * exp(-pow(max(l - 0.40, 0.0) * 1.65, 1.5)) * smoothstep(1.35, 0.25, abs(a));
}

// Couleur de l'eau derrière tout, pour un point de l'écran (uv : 0 en haut).
vec3 eau(vec2 uv, float aspect, float t) {
	vec4 regl = amb(6);
	float h = regl.w;                                         // 1 : près de la surface, 0 : près du fond
	float y = uv.y + (0.62 - h) * 0.55;
	vec3 c = mix(amb(0).rgb, amb(1).rgb, smoothstep(-0.05, 0.50, y));
	c = mix(c, amb(2).rgb, smoothstep(0.55, 1.05, y));
	vec4 lu = amb(3);
	float pres = smoothstep(0.05, 0.85, h);
	vec2 d = (uv - vec2(0.50, -0.06 - (1.0 - pres) * 0.35)) * vec2(aspect * 0.62, 1.0);
	float halo = exp(-dot(d, d) * 15.0);
	// Nappes de surface, étirées, seulement tout en haut.
	float nappe = grain(vec2(uv.x * aspect * 9.0 + t * 0.12, uv.y * 60.0 - t * 0.10));
	nappe = smoothstep(0.52, 0.72, nappe) * smoothstep(0.075, 0.0, uv.y + (1.0 - pres) * 0.3) * exp(-pow((uv.x - 0.5) * 2.6, 2.0));
	c += lu.rgb * lu.a * (halo * 0.80 + nappe * 0.55);
	c += lu.rgb * lu.a * rais(uv, aspect, t) * mix(0.11, 0.30, pres);
	// Assombrissement latéral.
	vec2 v = (uv - vec2(0.5, 0.42)) * vec2(1.0, 0.8);
	c *= 1.0 - 1.05 * dot(v, v);
	return c;
}

// Ce que l'eau fait à un objet : fondu vers la couleur du fond selon la distance au plan de jeu, puis nuit autour du joueur.
vec3 dans_eau(vec3 col, vec3 vertex_vue, vec3 monde, vec2 uv, vec2 ecran, float t) {
	vec4 regl = amb(6);
	float d = max(-vertex_vue.z - regl.y - 1.5, 0.0);
	float f = 1.0 - exp(-d * regl.x);
	vec3 fond = eau(uv, ecran.x / ecran.y, t);
	col = mix(col, fond, f);
	vec4 j = amb(5);
	float r = length(monde.xy - j.xy) / max(j.w, 0.1);
	col *= mix(1.0, mix(1.0, 0.05, smoothstep(0.35, 1.0, r)), regl.z);
	return col;
}

float brume_de(vec3 vertex_vue) {
	vec4 regl = amb(6);
	return 1.0 - exp(-max(-vertex_vue.z - regl.y - 1.5, 0.0) * regl.x);
}

// Lumière venue du haut de l'écran, au centre ; un peu vers la caméra pour lire les facettes de face.
vec3 vers_lumiere(vec3 vertex_vue) {
	vec2 q = vertex_vue.xy / max(-vertex_vue.z, 0.1);
	return normalize(vec3(-q.x * 1.4, 1.0, 0.30));
}

// Décor : contre-jour, la lumière tombe derrière le plan de jeu ; les faces tournées vers nous restent sombres.
vec3 vers_trouee(vec3 vertex_vue) {
	vec2 q = vertex_vue.xy / max(-vertex_vue.z, 0.1);
	return normalize(vec3(-q.x * 2.4, 0.80, -0.50));
}

vec3 lin(vec3 c) { return pow(max(c, vec3(0.0)), vec3(2.2)); }
