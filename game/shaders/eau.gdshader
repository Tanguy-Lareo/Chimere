// Eau : teinte et turbidité lues sur la carte des biomes (noire au marais, turquoise au lagon), reflets de l'écran (marche de rayon) complétés par le ciel procédural.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform sampler2D ecran : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform sampler2D profondeur : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D carte : source_color, repeat_disable, filter_linear;
uniform float demi = 360.0;       // demi-côté de la carte (m)
uniform bool globe = false;
uniform samplerCube carte_globe : source_color, filter_linear;
uniform samplerCube mer_globe : filter_linear;
uniform mat3 vers_planete;
uniform int pas_reflet = 26;
uniform vec4 sillage = vec4(0.0, 0.0, 0.0, 0.0); // xz joueur, z = rayon, w = force

varying vec3 monde;

float prof_vue(vec2 uv, mat4 inv_proj) {
	vec4 v = inv_proj * vec4(uv * 2.0 - 1.0, texture(profondeur, uv).r, 1.0);
	return v.z / v.w;
}

float onde(vec2 p) {
	return bruit2(p + vec2(TIME * 0.21, TIME * 0.13)) + 0.6 * bruit2(p * 2.1 + vec2(-TIME * 0.32, TIME * 0.19));
}

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float dist = length(VERTEX);
	vec4 eau;
	float large;
	vec3 radiale = vec3(0.0, 1.0, 0.0);
	if (globe) {
		radiale = normalize(monde + vec3(0.0, rayon_planete, 0.0));
		vec3 d = vers_planete * radiale;
		eau = textureLod(carte_globe, d, 0.0);
		large = textureLod(mer_globe, d, 0.0).r;
	} else {
		eau = texture(carte, monde.xz / (2.0 * demi) + 0.5);
		large = smoothstep(255.0, 320.0, length(monde.xz));
	}
	vec2 sol = monde.xz + defile;
	vec3 teinte = eau.rgb;
	float absorption = eau.a * 3.0;
	// Risées : plaques ridées entre des plages lisses comme un miroir.
	float risee = smoothstep(0.38, 0.68, fbm2(sol * 0.075 + TIME * 0.018, 3));
	float force = mix(0.007 + 0.040 * risee, globe ? 0.085 : 0.13, large);
	vec2 p = sol * vec2(2.1, 2.9) * mix(1.0, 0.45, large);
	float e = 0.12;
	float o0 = onde(p);
	vec2 pente = vec2(onde(p + vec2(e, 0.0)) - o0, onde(p + vec2(0.0, e)) - o0) / e;
	// Ronds dans l'eau autour de la créature.
	vec2 s = monde.xz - sillage.xy;
	float ds = length(s);
	float cercle = sin(ds * 9.0 - TIME * 7.0) * exp(-ds * 0.55) * smoothstep(sillage.z * 0.4, sillage.z, ds) * sillage.w;
	pente += s / max(ds, 0.01) * cercle * 2.2;
	// Au rasant, les rides sont plus fines qu'un pixel : on les lisse au lieu de les laisser grouiller.
	vec2 grain = fwidth(sol * 2.9);
	float net_ride = 1.0 - smoothstep(0.35, 1.3, max(grain.x, grain.y));
	vec3 n = normalize(radiale + vec3(-pente.x * force, 0.0, -pente.y * force));

	vec3 vue = normalize(VERTEX);                                   // caméra → surface, repère vue
	vec3 nv = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	// Vue de dessous : une fenêtre sur le ciel à l'aplomb (réfraction), un miroir sombre et moiré au-delà.
	vec3 vm = normalize((INV_VIEW_MATRIX * vec4(vue, 0.0)).xyz);
	if (dot(vm, radiale) > 0.0) {
		// Hors de l'eau, ce dessous est celui de la mer aux antipodes, vu à travers le globe : il repeindrait la surface proche.
		if (globe && altitude(INV_VIEW_MATRIX[3].xyz) > 0.0) discard;
		pente *= net_ride;
		vec3 nd = normalize(radiale + vec3(-pente.x, 0.0, -pente.y) * (0.10 + force * 1.6));
		float c = dot(vm, nd);
		vec3 dehors = normalize(vm + (vm - nd * c) * 0.33 * smoothstep(1.0, 0.7, c));
		dehors.y = abs(dehors.y) + 0.02;
		float moire = pow(clamp(0.5 + 0.55 * (pente.x + pente.y), 0.0, 1.0), 3.0);
		vec3 miroir = teinte * (0.42 + 0.9 * moire * smoothstep(0.05, 0.6, c));
		ALBEDO = mix(miroir, ciel(dehors, 3) * vec3(0.72, 0.98, 0.98) * (0.85 + 0.5 * moire), smoothstep(0.58, 0.76, c));
		ALPHA = 1.0;
	} else {
		vec3 r = reflect(vue, nv);
		vec3 rm = normalize((INV_VIEW_MATRIX * vec4(r, 0.0)).xyz);
		rm.y = abs(rm.y) + 0.004;

		vec3 reflet = ciel(normalize(rm), 4);
		// Marche de rayon dans l'espace écran.
		float pas = 0.18 + dist * 0.012;
		vec3 q = VERTEX + r * pas ;
		for (int i = 0; i < pas_reflet; i++) {
			vec4 c = PROJECTION_MATRIX * vec4(q, 1.0);
			vec2 uv = c.xy / c.w * 0.5 + 0.5;
			if (c.w <= 0.0 || uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) break;
			float z = prof_vue(uv, INV_PROJECTION_MATRIX);
			float ecart = z - q.z;                                      // > 0 : le rayon passe derrière l'objet
			if (ecart > 0.0 && ecart < pas * 2.2 + 0.4) {
				// Affinage par dichotomie : supprime l'effet de marches.
				vec3 a = q - r * pas;
				vec3 b = q;
				for (int k = 0; k < 5; k++) {
					vec3 mi = (a + b) * 0.5;
					vec4 cm = PROJECTION_MATRIX * vec4(mi, 1.0);
					vec2 um = cm.xy / cm.w * 0.5 + 0.5;
					if (prof_vue(um, INV_PROJECTION_MATRIX) > mi.z) { b = mi; uv = um; } else { a = mi; }
				}
				// Un écart résiduel trahit un objet mince traversé : on fond vers le ciel au lieu de moucheter.
				float net = 1.0 - smoothstep(0.25, 1.3, prof_vue(uv, INV_PROJECTION_MATRIX) - b.z);
				float bord = net * smoothstep(0.0, 0.10, min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)));
				reflet = mix(reflet, textureLod(ecran, uv, 0.5).rgb, bord);
				break;
			}
			q += r * pas;
			pas *= 1.17;
		}

		float fres = 0.035 + 0.965 * pow(1.0 - clamp(dot(-vue, nv), 0.0, 1.0), 4.0);
		vec2 decal = nv.xy * 0.02 / (1.0 + dist * 0.08);
		vec2 uvr = SCREEN_UV + decal;
		float fond = prof_vue(uvr, INV_PROJECTION_MATRIX);
		if (fond > VERTEX.z) { uvr = SCREEN_UV; fond = prof_vue(uvr, INV_PROJECTION_MATRIX); }
		float epais = max(VERTEX.z - fond, 0.0);
		vec3 dessous = mix(teinte * mix(1.0, 0.32, nuit_ciel.w), textureLod(ecran, uvr, 0.0).rgb * mix(vec3(0.75), vec3(0.62, 0.95, 0.95), smoothstep(0.05, 0.25, teinte.g)), exp(-epais * absorption));
		vec3 col = mix(dessous, reflet * 0.92, fres);
		// Liseré d'écume grise, seulement côté mer.
		float ecume = large * smoothstep(0.75, 0.0, epais) * smoothstep(0.5, 0.75, bruit2(sol * 1.7 + TIME * 0.35));
		col += mix(brume_air, vec3(0.75) * CLARTE, 0.3) * ecume;
		// Bord fondu contre la rive.
		ALBEDO = col;
		ALPHA = smoothstep(0.0, 0.07, epais);
	}
}
