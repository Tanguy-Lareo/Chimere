// Peau unique de la créature : teinte + motif procédural, modulé par la couleur de sommet.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/caustiques.gdshaderinc"
global uniform vec2 defile;
global uniform float rayon_planete;
#include "peinture.gdshaderinc"

uniform vec3 tint : source_color = vec3(0.3, 0.27, 0.22);
uniform vec3 tint_nue : source_color = vec3(0.4, 0.34, 0.28);   // ventre, museau, visage, mains
uniform vec3 tint_crins : source_color = vec3(0.14, 0.12, 0.10); // crinière, toupet
uniform float lisere = 0.10; // contre-jour du ciel sur la silhouette
uniform int pattern = 0; // 0 cuir, 1 crocodile, 2 chimpanzé, 3 cheval, 4 dromadaire
uniform float pattern_scale = 9.0;
uniform float rough = 0.9;
uniform float highlight = 0.0; // sélection dans le builder
uniform float filet = 0.0021;  // demi-largeur (m) des traits clairs posés sur les arêtes du cuir et des écailles
uniform float herisse = 0.0;   // menace : pelage et tuiles se dressent, de 0 à 1
uniform float echine = 0.5;    // hauteur du dos au repos (m)
uniform float naturel = 0.0;   // 1 : les pièces « Robe » et « Poil » gardent les couleurs de leur modèle ; 0 : la teinte les recouvre

// Articulations (monde) : xyz = centre, w = rayon. L'éclairage y est fondu pour masquer les raccords.
uniform vec4 joints[32];
uniform int joint_count = 0;
uniform float joint_blend = 0.78;

varying flat vec3 fpos;   // un point par facette : le fondu des raccords reste taillé à facettes
varying vec3 lpos;
varying flat vec3 lnrm;   // une direction par facette : le motif ne se tord pas quand la lumière est adoucie
varying vec3 snrm;
varying flat float matiere;   // 0-1 peau, 2 robe, 3 poil (mèche, écaille : alpha de 0 à la racine à 1 à la pointe), 4 plume

varying flat float code;      // rang de la facette dans la toile du peintre
varying vec3 coin;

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
	// Peau articulée : la place et l'orientation au repos sont gardées à part, le motif ne glisse pas quand elle plie.
	bool vivante = CUSTOM1.w > 0.5;
	if (herisse > 0.0 && CUSTOM1.w > 2.5 && UV2.y < 0.5) {
		// La mèche s'écarte du corps par la pointe, sur l'échine et le cou ; le ventre reste lisse. Un frisson la parcourt.
		vec3 q = CUSTOM0.xyz; float haut = smoothstep(echine - 0.22, echine + 0.02, q.y);
		VERTEX += normalize(vec3(q.x * 1.6, max(q.y - echine, 0.0) + 0.12, 0.0)) * UV2.x * haut * herisse * (1.0 + 0.10 * sin(TIME * 38.0 + q.z * 17.0 + q.x * 9.0));
	}
	lpos = vivante ? CUSTOM0.xyz : VERTEX;
	fpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	lnrm = vivante ? CUSTOM1.xyz : NORMAL;
	snrm = NORMAL;
	matiere = CUSTOM1.w;
	code = CUSTOM0.w; int c = VERTEX_ID % 3; coin = vec3(c == 0 ? 1.0 : 0.0, c == 1 ? 1.0 : 0.0, c == 2 ? 1.0 : 0.0);
}

// Pelage : hauteur d'un brin au point (u en travers des poils, v le long).
float strands(float u, float v, float w, float freq, float stretch) {
	vec3 q = vec3(u * freq, v * freq * stretch, w * freq * 0.5);
	return vnoise(q) * 0.65 + vnoise(q * 2.3 + 7.1) * 0.35;
}

void fragment() {
	vec3 p = lpos * pattern_scale;
	float m = 1.0;
	float r = rough;
	float spec = 0.25;
	// Réglages du pelage : fréquence des brins, étirement, relief, contraste racine/pointe, duvet en contre-jour.
	bool robe = matiere > 1.5;
	bool nue = !robe && COLOR.a > 0.75; bool crins = !robe && COLOR.a < 0.25;   // 0,5 = peau ; valeurs mêlées au passage d'une zone à l'autre
	float f_freq = 0.0; float f_stretch = 0.06; float f_bump = 0.0; float f_dark = 1.0; float f_rim = 0.0;
	// Direction artistique : la couleur se lit par grandes facettes. Le motif n'est qu'un coup de pinceau
	// large et discret, jamais une photo de poil ou d'écaille.
	if (pattern == 1) {
		// Crocodile : quelques grandes plaques, joints à peine plus sombres.
		vec2 v = voronoi(p * 0.75);
		m = mix(0.88, 1.0, smoothstep(0.0, 0.07, v.x)) * mix(0.93, 1.06, v.y);
		r = 0.72;
	} else if (pattern == 2) {
		// Chimpanzé : mèches larges et sombres.
		f_freq = 26.0; f_stretch = 0.10; f_bump = 0.05; f_dark = 0.86; f_rim = 0.25;
		r = 1.0; spec = 0.12;
	} else if (pattern == 3) {
		// Cheval : robe unie, léger lustre.
		f_freq = 30.0; f_stretch = 0.08; f_bump = 0.02; f_dark = 0.95; f_rim = 0.12;
		r = 0.7; spec = 0.3;
	} else if (pattern == 4) {
		// Dromadaire : laine courte et mate.
		f_freq = 24.0; f_stretch = 0.16; f_bump = 0.03; f_dark = 0.93; f_rim = 0.2;
		r = 1.0; spec = 0.08;
	} else {
		// Cuir nu.
		m = mix(0.96, 1.03, vnoise(p * 0.5));
	}
	if (robe && naturel > 0.5) { f_freq = 26.0; f_stretch = 0.07; f_bump = 0.02; f_dark = 0.94; f_rim = 0.10; m = 1.0; r = 0.92; spec = 0.15; }
	if (nue) { f_freq = 0.0; f_rim = 0.0; if (pattern != 1) { m = 1.0; r = 0.78; spec = 0.25; } }
	if (crins) { f_freq = 24.0; f_stretch = 0.05; f_bump = 0.08; f_dark = 0.80; m = 1.0; r = 0.8; }
	if (f_freq > 0.0) {
		// Les poils tombent vers le bas et l'arrière, couchés sur la facette.
		vec3 n = normalize(lnrm);
		vec3 flow = vec3(0.0, -1.0, -0.55);
		flow = flow - n * dot(flow, n);
		flow = dot(flow, flow) > 1e-4 ? normalize(flow) : normalize(cross(n, vec3(1.0, 0.0, 0.0)));
		vec3 side = cross(n, flow);
		float u = dot(lpos, side); float v = dot(lpos, flow); float w = dot(lpos, n);
		float h = strands(u, v, w, f_freq, f_stretch);
		float e = 0.35 / f_freq;
		float dh = strands(u + e, v, w, f_freq, f_stretch) - strands(u - e, v, w, f_freq, f_stretch);
		m *= mix(f_dark, 1.05, smoothstep(0.3, 0.7, h));
		// Relief : chaque brin accroche la lumière d'un côté.
		vec3 sn = normalize(snrm);
		vec3 travers = cross(sn, vec3(0.0, -1.0, -0.55));
		travers = dot(travers, travers) > 1e-4 ? normalize(travers) : vec3(1.0, 0.0, 0.0);
		vec3 bumped = normalize(sn - travers * dh * f_bump);
		NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(bumped, 0.0)).xyz);
	}
	// Fondu des raccords : près d'une articulation, les deux pièces partagent une normale lissée
	// (celle d'une sphère centrée sur l'articulation) et une teinte commune.
	float jw = 0.0;
	vec3 jn = vec3(0.0);
	for (int i = 0; i < joint_count; i++) {
		vec3 d = fpos - joints[i].xyz;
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
	float bz = max(fwidth(COLOR.a), 1e-4);
	vec3 base = crins ? tint_crins : mix(tint, tint_nue, smoothstep(0.75 - bz, 0.75 + bz, COLOR.a));
	vec3 col = base * vcol * m;
	if (robe) {
		// Robe d'origine telle quelle ; ou, sous une autre peau, son clair-obscur seul, teinté comme le reste.
		float clair = dot(COLOR.rgb, vec3(0.2126, 0.7152, 0.0722));
		base = mix(tint * clamp(sqrt(clair / 0.28), 0.35, 1.5), COLOR.rgb, naturel);
		col = base * m;
	}
	// Peinture : elle recouvre la robe, mais le modelé reste (brins, racine sombre et pointe claire des mèches, nuance des facettes).
	vec3 corps; vec4 pt = toile_lit(code, coin, corps);
	if (pt.a > 0.0) {
		float nuance = 0.90 + 0.20 * corps.z;
		if (matiere > 2.5) nuance *= mix(0.74, 1.12, COLOR.a) * (0.94 + 0.12 * corps.z);
		vec3 pose = pt.rgb * nuance * PIGMENT;
		base = mix(base, pose, pt.a); col = mix(col, pose * mix(m, 1.0, 0.35), pt.a);
		toile_lustre(corps.y * pt.a, corps.z, VERTEX, NORMAL, col, r, spec);
	}
	if (robe) {
		if (UV2.y > 0.5) {
			// Filets : distance aux trois côtés de la facette, et côtés à tracer (clair sur une arête, sombre dans un pli).
			vec3 d = vec3(UV, UV2.x); vec3 px = max(fwidth(d), vec3(1e-6));
			int traits = int(UV2.y + 0.5); float clairs = 0.0; float ombres = 0.0;
			float main = mix(0.35, 1.0, vnoise(lpos * 23.0));   // le trait s'épaissit et s'efface comme au pinceau
			for (int i = 0; i < 3; i++) {
				float w = filet * main;
				if ((traits & (1 << i)) != 0) clairs = max(clairs, (1.0 - smoothstep(w - 0.5 * px[i], w + 0.5 * px[i], d[i])) * min(1.0, 2.0 * w / px[i]));
				w *= 1.8;
				if ((traits & (8 << i)) != 0) ombres = max(ombres, (1.0 - smoothstep(0.0, w + px[i], d[i])) * min(1.0, 2.0 * w / px[i]));
			}
			col = mix(col, col * 1.75 + vec3(0.012, 0.009, 0.006), clairs * main * 0.8);
			col *= 1.0 - 0.60 * ombres;
		}
	}
	// Duvet : le pelage s'éclaircit en contre-jour, sur les bords de la silhouette.
	float tranche = matiere > 3.5 ? 0.18 : 1.0;   // une plume plate vue par la tranche est tout entière un bord : elle blanchirait
	float rimf = tranche * pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 2.5);
	col += base * rimf * f_rim;
	ALBEDO = col;
	ROUGHNESS = r;
	SPECULAR = matiere > 3.5 ? spec * 0.3 : spec;
	vec4 pinceau = toile_curseur(lpos);
	ALBEDO = mix(col, pinceau.rgb, pinceau.a);
	vec3 nw = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	float bord = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 3.0) * smoothstep(-0.2, 0.7, nw.y);
	vec3 ou = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float prof = rayon_planete < 1.0 ? -ou.y : rayon_planete - length(ou + vec3(0.0, rayon_planete, 0.0));
	EMISSION = col * vec3(0.85, 1.05, 0.98) * caustiques(ou.xz + defile, prof) * max(nw.y, 0.0) * 1.8;
	EMISSION += vec3(0.62, 0.70, 0.78) * bord * lisere * tranche + vec3(0.25, 0.85, 0.8) * highlight * 0.35 + pt.rgb * corps.x * pt.a * 0.85;
}
