// Source brûlante : anneaux de couleur du bleu profond à la rouille, eau lisse où monte la chaleur.
// UV = mètres dans le plan ; UV2 = distance signée à la rive, rayon ; COLOR.r = teinte.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

varying vec3 monde;
varying float avance;

void vertex() {
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz;
	avance = smoothstep(110.0, 380.0, length(v));
	POSITION = PROJECTION_MATRIX * vec4(v * (1.0 - 0.015 * avance), 1.0);
}

void fragment() {
	if (UV2.x > mix(0.35 + 0.7 * bruit2(UV * 0.7), 0.6, avance)) discard;
	float x = -UV2.x / UV2.y;
	vec2 u = normalize(UV + 1e-4);
	// Filaments rayonnants de bactéries, comme des flammes figées.
	float fil = fbm2(u * 7.0 + vec2(x * 1.3, 4.0), 3) - 0.5;
	float n = fbm2(UV * 0.55 + 3.0, 3) - 0.5;
	float s = x + fil * 0.16 * smoothstep(0.75, 0.1, x) + n * 0.07;
	vec3 fond = mix(vec3(0.004, 0.055, 0.17), vec3(0.004, 0.10, 0.12), COLOR.r);
	vec3 clair = mix(vec3(0.02, 0.42, 0.52), vec3(0.03, 0.46, 0.36), COLOR.r);
	vec3 c = mix(clair, fond, smoothstep(0.40, 0.95, s));
	c = mix(vec3(0.34, 0.46, 0.10), c, smoothstep(0.27, 0.40, s));
	c = mix(vec3(0.80, 0.52, 0.06), c, smoothstep(0.17, 0.28, s));
	c = mix(vec3(0.62, 0.17, 0.025), c, smoothstep(0.075, 0.17, s));
	c = mix(vec3(0.20, 0.055, 0.02), c, smoothstep(0.0, 0.075, s));
	c *= 0.62 + 0.25 * bruit2(UV * 0.9);
	// Rides qui partent du bouillonnement central.
	float r = length(UV);
	vec2 pente = u * sin(r * 5.0 - TIME * 3.2) * 0.020 * smoothstep(0.35, 0.95, x);
	pente += (vec2(bruit2(UV * 1.4 + TIME * 0.4), bruit2(UV * 1.4 + 9.0 - TIME * 0.35)) - 0.5) * 0.05;
	vec3 haut = rayon_planete > 1.0 ? normalize(monde + vec3(0.0, rayon_planete, 0.0)) : vec3(0.0, 1.0, 0.0);
	vec3 nm = normalize(haut + vec3(pente.x, 0.0, pente.y));
	vec3 vm = normalize(monde - INV_VIEW_MATRIX[3].xyz);
	vec3 rm = reflect(vm, nm);
	rm.y = abs(rm.y) + 0.004;
	float fres = 0.02 + 0.55 * pow(1.0 - clamp(dot(-vm, nm), 0.0, 1.0), 4.0);
	ALBEDO = mix(c, ciel(normalize(rm), 3), fres);
}
