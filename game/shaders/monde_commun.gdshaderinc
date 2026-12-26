// Fonctions partagées par le ciel, l'eau, la brume et le sol du monde.

float hash21(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float bruit2(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash21(i), hash21(i + vec2(1, 0)), f.x), mix(hash21(i + vec2(0, 1)), hash21(i + vec2(1, 1)), f.x), f.y);
}

float fbm2(vec2 p, int octaves) {
	float s = 0.0;
	float a = 0.5;
	float n = 0.0;
	mat2 m = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	for (int i = 0; i < octaves; i++) {
		s += bruit2(p) * a;
		n += a;
		a *= 0.52;
		p = m * p * 2.07 + 11.3;
	}
	return s / n;
}

// Direction (azimut) de la trouée de lumière ; doit correspondre à Ambiance.DirLumiere.
const vec3 DIR_TROUEE = vec3(0.6225, 0.10, -0.7762);
const vec3 BRUME = vec3(0.064, 0.0735, 0.0825);

// Ciel lourd : masses nuageuses sombres, trouée pâle à l'horizon. d : direction normalisée, linéaire.
vec3 ciel(vec3 d, int octaves) {
	float y = max(d.y, 0.0);
	vec2 uv = d.xz / (y + 0.42);
	vec2 q = uv * 1.35 + vec2(3.1, 7.7);
	float g = fbm2(q * 0.6, 2);
	float n = fbm2(q + g * 1.7, octaves);
	float masse = smoothstep(0.36, 0.66, n);
	float detail = fbm2(q * 2.3 + n * 2.2, max(octaves - 2, 1));
	vec3 clair = vec3(0.118, 0.129, 0.142);
	vec3 sombre = vec3(0.017, 0.020, 0.0235);
	vec3 col = mix(clair, sombre, clamp(masse * 0.92 + (detail - 0.5) * 0.42, 0.0, 1.0));
	col *= mix(1.0, 0.62, smoothstep(0.25, 0.95, y));

	// Trouée : bande basse, étirée, déchirée par les nuages.
	vec2 az = normalize(d.xz + 1e-5);
	float c = dot(az, normalize(DIR_TROUEE.xz));
	float lat = exp(-(1.0 - c) * 11.0);
	float bande = exp(-pow((y - 0.135) / 0.075, 2.0));
	float dechire = smoothstep(0.62, 0.30, fbm2(vec2(atan(d.x, -d.z) * 5.0, y * 34.0) + g * 2.0, octaves));
	col += vec3(1.05, 0.90, 0.66) * lat * bande * dechire * 0.85;
	col += vec3(0.30, 0.28, 0.25) * exp(-(1.0 - c) * 4.0) * exp(-y * 5.0) * 0.55;

	// Voile de brume sur l'horizon, un peu plus clair vers la lumière.
	vec3 voile = BRUME * (1.0 + 0.9 * exp(-(1.0 - c) * 3.0));
	col = mix(voile, col, smoothstep(0.0, 0.20, y));
	return col;
}
