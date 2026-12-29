// Chair qui respire : le gouffre s'ouvre, retient, puis se resserre. L'alpha du sommet dit de combien il suit le souffle.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
#include "res://shaders/monde_commun.gdshaderinc"
#include "res://shaders/caustiques.gdshaderinc"

// -1 : gorge serrée, tout est sorti ; 1 : grande ouverte. Donné par Respiration.cs.
uniform float souffle = 0.0;
varying vec3 ici;
varying vec3 monde;

void vertex() {
	ici = VERTEX;
	float a = COLOR.a;
	float r = length(VERTEX.xz);
	// La gorge s'écarte en aspirant ; au souffle, le bourrelet se gonfle et la bouche se ferme presque.
	float onde = sin(VERTEX.y * 1.5 + TIME * 1.1) * 0.035;
	VERTEX.xz *= 1.0 + a * (souffle * 0.20 - 0.06 + onde);
	VERTEX.y += a * (-souffle * 0.55 + 0.10 * sin(atan(VERTEX.z, VERTEX.x) * 3.0 + TIME * 0.7));
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float g = bruit3(ici * 2.1) * 0.6 + bruit3(ici.zxy * 8.0) * 0.4;
	c *= 0.75 + 0.5 * g;
	float veine = smoothstep(0.05, 0.0, abs(bruit3(ici * 0.9) - 0.5));
	c = mix(c, c * vec3(1.5, 0.45, 0.42), veine * 0.8 * COLOR.a);
	ALBEDO = c;
	ROUGHNESS = mix(0.9, 0.38, COLOR.a);
	SPECULAR = 0.4;
	float prof = -altitude(monde);
	// Tout au fond, quelque chose rougeoie à peine quand elle s'ouvre.
	float fond = smoothstep(5.2, 1.4, ici.y) * smoothstep(4.6, 1.0, length(ici.xz));
	// Pas une lueur de feu : des vaisseaux qui se remplissent quand elle s'ouvre.
	float vaisseau = smoothstep(0.07, 0.0, abs(bruit3(ici * vec3(1.3, 0.7, 1.3) + 7.0) - 0.5));
	EMISSION = vec3(0.30, 0.022, 0.014) * fond * vaisseau * (0.05 + 0.24 * max(souffle, 0.0));
	EMISSION += c * vec3(0.85, 1.05, 0.98) * caustiques(monde.xz + defile, prof) * max((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y, 0.0) * 2.0 * (1.0 - fond);
	if (!FRONT_FACING) { NORMAL = -NORMAL; }
}
