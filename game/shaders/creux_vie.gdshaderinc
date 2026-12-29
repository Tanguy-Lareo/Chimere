// Ce qui éteint les lueurs des profondeurs : la course de la bête, et ce qui la suit. Positions dans le repère de la planète.
global uniform vec4 creux_bete;      // la bête ; w : effroi des lueurs, 0 à 1
global uniform vec4 creux_sillage;   // là où elle était ; w : calme, 0 à 1
global uniform vec4 creux_nuit;      // la nuit qui marche ; w : son rayon

float vie_creux(vec3 p) {
	vec3 ab = creux_sillage.xyz - creux_bete.xyz, ap = p - creux_bete.xyz;
	float t = clamp(dot(ap, ab) / max(dot(ab, ab), 0.01), 0.0, 1.0), d = length(ap - ab * t), l = length(ap);
	float peur = creux_bete.w * (1.0 - smoothstep(3.0, 10.0, d));
	float calme = creux_sillage.w * 0.42 * sin(TIME * 1.5 - l * 0.55) * (1.0 - smoothstep(6.0, 20.0, l));
	// Une à une : chaque coin de galerie s'éteint à son heure.
	float grain = fract(sin(dot(floor(p / 7.0), vec3(12.99, 78.23, 37.72))) * 43758.5) * 9.0;
	float nuit = creux_nuit.w < 0.5 ? 0.0 : 1.0 - smoothstep(creux_nuit.w - 5.0, creux_nuit.w + 2.0, length(p - creux_nuit.xyz) + grain * step(20.0, creux_nuit.w));
	return max(0.05, (1.0 - 0.86 * peur) * (1.0 + calme) * (1.0 - 0.95 * nuit));
}
