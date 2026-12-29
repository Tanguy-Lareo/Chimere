#include "peinture.gdshaderinc"

varying flat float code;
varying vec3 coin;
varying vec3 repos;

void vertex() {
	code = CUSTOM0.w; repos = CUSTOM0.xyz;
	int c = VERTEX_ID % 3; coin = vec3(c == 0 ? 1.0 : 0.0, c == 1 ? 1.0 : 0.0, c == 2 ? 1.0 : 0.0);
}

void fragment() {
	float peau = 1.0 - smoothstep(0.97, 0.985, COLOR.a);
	float face_ = clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0);
	vec3 pas_ = max(fwidth(coin), vec3(1e-5)); vec3 e = smoothstep(vec3(0.0), pas_ * 1.4, coin); float arete = 1.0 - min(e.x, min(e.y, e.z));
	// Peinte, elle reste une peau qu'on traverse : la couleur change, l'épaisseur non. Nervures claires et ponte sombre gardent leur valeur.
	vec3 corps; vec4 t = toile_lit(code, coin, corps); float clair = clamp(sqrt(dot(COLOR.rgb, vec3(0.2126, 0.7152, 0.0722)) / 0.20), 0.18, 1.5);
	vec3 c = mix(COLOR.rgb, t.rgb * PIGMENT * clair * (0.90 + 0.20 * corps.z), t.a);
#ifdef FOND
	// Le jour entre par le fond : la chair y rougeoie d'un vert de vase.
	ALBEDO = c * 0.75; ALPHA = mix(1.0, 0.62 * COLOR.a + 0.10, peau);
	BACKLIGHT = c * 0.55 * peau;
	if (IN_SHADOW_PASS) ALPHA = 1.0;   // l'outre porte une ombre pleine
#else
	// Prise de biais, la membrane est plus épaisse : le contour se ferme, le milieu laisse voir le dedans.
	float mince = COLOR.a * mix(1.0, 0.80, face_);
	ALBEDO = mix(c, min(c * 1.45 + 0.02, vec3(1.0)), 0.30 * arete * peau);
	ALPHA = mix(1.0, clamp(mince + pow(1.0 - face_, 3.0) * 0.55 + 0.10 * arete, 0.0, 0.97), peau);
	BACKLIGHT = c * 0.40 * peau;
	vec4 k = toile_curseur(repos); ALBEDO = mix(ALBEDO, k.rgb, k.a); ALPHA = max(ALPHA, k.a);
#endif
	EMISSION = t.rgb * corps.x * t.a * 0.85;
	ROUGHNESS = mix(0.60, 0.34, peau); SPECULAR = 0.45;
}
