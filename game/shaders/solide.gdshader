// Matière unique du sol, des rochers et du bois : couleur de sommet (sRGB) par facette, grain léger, humidité près de l'eau.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#ifdef FONDU
#include "res://shaders/fondu.gdshaderinc"
#endif
#include "res://shaders/monde_commun.gdshaderinc"
#include "res://shaders/caustiques.gdshaderinc"

uniform float grain = 0.16;
uniform float humidite = 1.0;

varying vec3 ici;
varying vec3 monde;

void vertex() {
#ifdef FONDU
	fondu_part = smoothstep(-1.6, 1.6, distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD) - fondu.x);
#endif
	ici = VERTEX;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
#ifdef FONDU
	if ((fondu_grain(FRAGCOORD.xy) < fondu_part) == (fondu.y > 0.0)) { discard; }
#endif
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float g = bruit3(ici * 2.4) * 0.6 + bruit3(ici.zxy * 9.0) * 0.4;
	c *= 1.0 + (g - 0.5) * 2.0 * grain;
	float mouille = humidite * smoothstep(0.55, 0.0, altitude(monde) + (g - 0.5) * 0.3) * (dans_eau.w > 0.0 ? 1.0 - 0.65 * smoothstep(-0.4, -1.6, altitude(monde)) : 1.0);
	c *= mix(1.0, 0.45, mouille);
	ALBEDO = c;
	ROUGHNESS = mix(0.95, 0.52, mouille);
	SPECULAR = mix(0.18, 0.28, mouille);
	// Glace et cristaux : l'alpha du sommet porte la matité.
	ROUGHNESS = mix(0.16, ROUGHNESS, COLOR.a);
	SPECULAR = mix(0.55, SPECULAR, COLOR.a);
	EMISSION += ALBEDO * jour_dehors.rgb;
	float prof = -altitude(monde);
	if (prof > 0.12) {
		ROUGHNESS = 0.92; SPECULAR = 0.12;
		EMISSION += ALBEDO * vec3(0.85, 1.05, 0.98) * caustiques(monde.xz + defile, prof) * max((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, 0.0) * 2.6 * (1.0 - 0.45 * couvert);
	}
	// Lueurs du sol des biomes spéciaux : rougeoiement au bord de la lave, veines sous le verre du cristal.
	if (UV.x > 0.004) {
		float f = UV.x * (0.86 + 0.14 * sin(TIME * 1.3 + ici.x * 0.21 + ici.z * 0.17));
		EMISSION += vec3(1.0, 0.20, 0.028) * f * f * (0.35 + 1.1 * g);
	}
	if (UV.y > 0.01) {
		float v = abs(bruit3(ici * 0.40) - 0.5);
		float large = smoothstep(0.48, 0.66, bruit3(ici * 0.085 + 3.0));
		EMISSION += (vec3(0.05, 0.34, 0.62) * smoothstep(0.018, 0.0, v) + vec3(0.010, 0.05, 0.12) * smoothstep(0.10, 0.0, v)) * large * UV.y;
		// Dalles vitrifiées : le ciel et l'aurore s'y reflètent.
		vec3 vm = -(INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz;
		vec3 rm = reflect(vm, normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz));
		rm.y = abs(rm.y) + 0.02;
		SPECULAR *= mix(1.0, 0.2, UV.y);
		EMISSION += ciel(normalize(rm), 2) * (0.03 + 0.42 * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0)) * UV.y;
	}
}
