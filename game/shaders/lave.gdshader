// Lave : plaques de croûte noire qui dérivent sur un fond en fusion. UV = mètres (le long de la coulée, en travers) ;
// UV2 = distance signée à la rive (m), vitesse (m/s).
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

varying vec3 vue;
varying float avance;

void vertex() {
	vec4 v = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	vue = v.xyz;
	// De loin le relief se simplifie : la nappe passe un peu devant pour rester entière.
	avance = smoothstep(110.0, 420.0, length(v.xyz));
	POSITION = PROJECTION_MATRIX * vec4(v.xyz * (1.0 - 0.018 * avance), 1.0);
}

vec2 graine2(vec2 p) { return vec2(hash21(p), hash21(p + 37.2)); }

// Cellules : x = distance à la frontière la plus proche, y = aléa de la plaque.
vec2 plaques(vec2 p) {
	vec2 n = floor(p);
	vec2 f = fract(p);
	vec2 mr = vec2(0.0);
	vec2 mg = vec2(0.0);
	float md = 8.0;
	for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
		vec2 g = vec2(float(i), float(j));
		vec2 r = g + graine2(n + g) - f;
		float d = dot(r, r);
		if (d < md) { md = d; mr = r; mg = g; }
	}
	float b = 8.0;
	for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
		vec2 g = mg + vec2(float(i), float(j));
		vec2 r = g + graine2(n + g) - f;
		if (dot(mr - r, mr - r) > 0.00001) b = min(b, dot(0.5 * (mr + r), normalize(r - mr)));
	}
	return vec2(b, hash21(n + mg + 5.0));
}

vec3 braise(float t) {
	vec3 c = mix(vec3(0.020, 0.014, 0.015), vec3(0.42, 0.030, 0.006), smoothstep(0.0, 0.36, t));
	c = mix(c, vec3(1.75, 0.34, 0.030), smoothstep(0.28, 0.66, t));
	return mix(c, vec3(2.7, 0.98, 0.13), smoothstep(0.70, 1.0, t));
}

void fragment() {
	float q = UV2.x;
	// La rive suit la distance exacte, pas les facettes du relief.
	if (q > mix(0.45 + 0.7 * bruit2(UV * 0.8), 0.7, avance)) discard;
	float loin = smoothstep(70.0, 260.0, length(vue));
	vec2 p = UV;
	p.x -= TIME * UV2.y;
	vec2 g = vec2(fbm2(p * 0.22, 2), fbm2(p * 0.22 + 19.0, 2)) - 0.5;
	vec2 a = plaques(p * vec2(0.30, 0.42) + g * 1.5);
	vec2 b = plaques(p * 1.15 + g * 2.0 + 7.0);
	// Courants chauds : là, la croûte n'a pas le temps de se former.
	float courant = fbm2(p * vec2(0.055, 0.15) + vec2(-TIME * 0.02, 3.0), 3);
	float pouls = 0.5 + 0.5 * sin(TIME * 0.6 + a.y * 6.28);
	float chaud = smoothstep(0.60, 0.80, courant + 0.10 * a.y);
	float fente = smoothstep(0.115, 0.01, a.x) + 0.45 * smoothstep(0.09, 0.0, b.x) * smoothstep(0.75, 0.25, a.y);
	float t = clamp(0.05 + 0.10 * a.y * pouls + 0.86 * fente, 0.0, 1.0);
	t = mix(t, 0.60 + 0.26 * fente + 0.16 * (b.y - 0.5), chaud);
	t = mix(t, 0.58, loin * 0.75);
	// Liseré vif contre la rive, là où la croûte se déchire.
	t = max(t, smoothstep(-1.1, -0.15, q) * (0.52 + 0.3 * bruit2(p * 1.7)) * (1.0 - 0.5 * loin));
	vec3 c = braise(clamp(t, 0.0, 1.0));
	// Reflet terne du ciel sur les plaques froides.
	c += brume_air * 0.10 * (0.5 + a.y) * (1.0 - smoothstep(0.1, 0.4, t));
	ALBEDO = c;
}
