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

// D'où vient la lumière du ciel, soleil ou lune ; vrai soleil (xyz) et obscurité de la nuit (w). Voir Heures.cs.
global uniform vec4 soleil_dir;
global uniform vec4 nuit_ciel;
#define DIR_TROUEE soleil_dir.xyz
#define DIR_SOLEIL soleil_dir.xyz
// Ce qui ne reçoit pas de lumière (écume, vapeurs, flocons) pâlit avec le jour.
#define CLARTE (1.0 - 0.80 * nuit_ciel.w)

// Climat courant, mélangé d'un biome à l'autre par Ambiance.cs (couleurs linéaires).
global uniform vec3 ciel_haut;
global uniform vec3 ciel_bas;
global uniform vec3 nuage_clair;
global uniform vec3 nuage_sombre;
global uniform vec3 astre;
global uniform vec3 brume_air;
global uniform float couvert;
// Biomes spéciaux : étoiles et aurore (0 à 1) ; éclair en cours (direction, force).
global uniform float aurore;
global uniform vec4 eclair;
// Caméra sous l'eau : couleur du lointain (linéaire) et extinction par mètre ; nul à l'air libre.
global uniform vec4 dans_eau;
// Caméra dans une montagne creuse : lumière du jour rendue au dehors (linéaire), obscurité du dedans.
global uniform vec4 jour_dehors;

// Planète : chemin parcouru dans le plan (m), rayon (0 = monde plat), lunes (direction, cosinus du rayon apparent).
global uniform vec2 defile;
global uniform float rayon_planete;
global uniform vec4 lune_a;
global uniform vec4 lune_b;

float hash31(vec3 p) {
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}

float bruit3(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash31(i), hash31(i + vec3(1, 0, 0)), f.x), mix(hash31(i + vec3(0, 1, 0)), hash31(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash31(i + vec3(0, 0, 1)), hash31(i + vec3(1, 0, 1)), f.x), mix(hash31(i + vec3(0, 1, 1)), hash31(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

// Altitude d'un point de la scène au-dessus du niveau de l'eau.
float altitude(vec3 p) {
	if (rayon_planete < 1.0) return p.y;
	return length(p + vec3(0.0, rayon_planete, 0.0)) - rayon_planete;
}

// Lune pâle dans le ciel de jour : croissant éclairé par le soleil, mers sombres.
vec3 lune(vec3 col, vec3 d, vec4 l) {
	if (l.w > 1.0) return col;
	float c = dot(d, l.xyz);
	if (c < l.w) return col;
	vec3 u = normalize(cross(l.xyz, vec3(0.13, 0.99, 0.07)));
	vec3 v = cross(u, l.xyz);
	float r = sqrt(max(1.0 - l.w * l.w, 1e-6));
	vec2 q = vec2(dot(d, u), dot(d, v)) / r;
	float z = sqrt(max(1.0 - dot(q, q), 0.0));
	vec3 n = normalize(u * q.x + v * q.y - l.xyz * z);
	float jour = smoothstep(-0.08, 0.45, dot(n, nuit_ciel.xyz));
	float mers = 0.72 + 0.28 * smoothstep(0.42, 0.58, fbm2(q * 2.6 + l.xz * 40.0, 3));
	float bord = smoothstep(0.0, 0.05, 1.0 - length(q));
	return mix(col, mix(mix(nuage_clair, vec3(0.92), 0.4), vec3(0.60, 0.68, 0.76), nuit_ciel.w) * mers, jour * bord * mix(0.62, 0.96, nuit_ciel.w));
}

// Étoiles et voiles d'aurore : fixes, pour que le reflet du ciel ne soit pas recalculé sans fin.
vec3 etoiles(vec3 d) {
	vec3 g = floor(d * 150.0);
	vec3 f = fract(d * 150.0) - 0.5;
	float h = hash31(g);
	return vec3(1.0) * smoothstep(0.985, 1.0, h) * smoothstep(0.34, 0.05, length(f)) * (0.35 + 0.9 * fract(h * 917.0));
}

vec3 voiles(vec3 d, float y) {
	vec2 q = d.xz / (y + 0.30);
	float onde = fbm2(q * 0.55 + 4.0, 3);
	float l = abs(fbm2(vec2(q.x * 0.8 + q.y * 0.5, q.y * 0.35 - q.x * 0.2) + onde * 1.6, 3) - 0.5);
	float rideau = smoothstep(0.13, 0.0, l) * (0.55 + 0.45 * bruit2(vec2(atan(d.x, d.z) * 26.0, y * 2.0)));
	rideau *= smoothstep(0.05, 0.22, y) * smoothstep(0.95, 0.45, y);
	return rideau * mix(vec3(0.05, 0.62, 0.52), vec3(0.36, 0.12, 0.72), smoothstep(0.18, 0.55, y + 0.35 * (onde - 0.5))) * 0.62;
}

// Ciel peint : dégradé, nuages à bords francs quand il est dégagé, plafond lourd et trouée pâle quand il est couvert.
vec3 ciel(vec3 d, int octaves) {
	float y = max(d.y, 0.0);
	vec2 uv = d.xz / (y + 0.42);
	vec2 q = uv * 1.35 + vec2(3.1, 7.7);
	float lourd = smoothstep(0.62, 1.0, couvert);
	float g = fbm2(q * 0.6, 2);
	float n = fbm2(q + g * mix(0.9, 1.7, lourd), octaves);
	float detail = fbm2(q * 2.3 + n * 2.2, max(octaves - 2, 1));
	vec2 az = normalize(d.xz + 1e-5);
	float c = dot(az, normalize(DIR_TROUEE.xz));
	float vers = max(dot(d, DIR_SOLEIL), 0.0);

	vec3 col = mix(ciel_bas, ciel_haut, smoothstep(0.0, 0.62, pow(y, 0.72)));
	float astres = max(aurore, nuit_ciel.w * 0.75 * (1.0 - smoothstep(0.78, 0.95, couvert)));
	if (astres > 0.002) col += etoiles(d) * astres;
	col = lune(lune(col, d, lune_b), d, lune_a);
	if (aurore > 0.002) col += voiles(d, y) * aurore;
	float seuil = mix(0.66, 0.40, couvert);
	float franc = smoothstep(seuil, seuil + 0.055, n);
	float mou = clamp(smoothstep(0.36, 0.66, n) * 0.92 + (detail - 0.5) * 0.42, 0.0, 1.0);
	// Ventre des nuages à l'ombre, crêtes tournées vers le soleil.
	float ombre = clamp((n - seuil) * 5.0 + (detail - 0.5) * 1.1, 0.0, 1.0);
	vec3 nuage = mix(nuage_clair, nuage_sombre, ombre * (1.0 - 0.45 * pow(vers, 6.0)));
	col = mix(col, nuage, mix(franc * smoothstep(0.02, 0.16, y) * 0.94, mou, lourd));
	col *= mix(1.0, mix(0.86, 0.62, lourd), smoothstep(0.25, 0.95, y));

	// Soleil bas dans le ciel dégagé.
	float libre = (1.0 - lourd) * (1.0 - 0.7 * franc);
	col += astre * ((pow(vers, 900.0) * 2.4 + smoothstep(0.99930, 0.99955, vers) * 2.0) * (1.0 - nuit_ciel.w) + pow(vers, 24.0) * mix(0.22, 0.34, nuit_ciel.w)) * libre;

	// Trouée : bande basse, étirée, déchirée par les nuages.
	float lat = exp(-(1.0 - c) * 11.0);
	float bande = exp(-pow((y - 0.135) / 0.075, 2.0));
	float dechire = smoothstep(0.62, 0.30, fbm2(vec2(atan(d.x, -d.z) * 5.0, y * 34.0) + g * 2.0, octaves));
	col += astre * lat * bande * dechire * mix(0.22, 1.0, lourd);
	col += astre * vec3(0.30, 0.33, 0.42) * exp(-(1.0 - c) * 4.0) * exp(-y * 5.0) * 0.55;

	// Voile de brume sur l'horizon, un peu plus clair vers la lumière.
	vec3 voile = brume_air * (1.0 + mix(0.35, 0.9, lourd) * exp(-(1.0 - c) * 3.0));
	col = mix(voile, col, smoothstep(0.0, mix(0.11, 0.20, lourd), y));
	// L'éclair allume les nuages de l'intérieur.
	if (eclair.w > 0.002) col += vec3(0.50, 0.60, 0.95) * eclair.w * (0.06 + 1.7 * pow(max(dot(d, eclair.xyz), 0.0), 9.0)) * (0.35 + 1.5 * smoothstep(0.35, 0.75, n * 0.6 + detail * 0.4));
	return col;
}
