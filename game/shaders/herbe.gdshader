// Herbes et roseaux : vent, écartement autour du joueur, disparition progressive avec la distance.
shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float vent = 0.10;
uniform float portee = 60.0;      // distance à laquelle la touffe a entièrement disparu
uniform float approche = 0.0;      // en deçà, la touffe s'efface (relais par la couche dense)
uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
uniform float rayon = 1.0;        // rayon d'écartement
uniform float contre_jour = 0.35;
uniform vec4 foulees[24];          // herbe arrachée par une grosse bête, ou couchée par le passage de toutes : point (monde) et rayon
uniform int nb_foulees = 0;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	float d = distance(o.xz, cam.xz);
	float alea = COLOR.a; // tiré à la pose : stable quand la planète roule
	float ech = 1.0 - smoothstep(portee * 0.7, portee, d + alea * portee * 0.15);
	ech *= approche > 0.0 ? smoothstep(approche * 0.6, approche, d) : 1.0;
	ech *= smoothstep(0.5, 1.7, distance(o.xz, cam.xz)); // rien devant l'objectif
	for (int i = 0; i < nb_foulees; i++) ech *= 0.12 + 0.88 * smoothstep(0.65, 1.05, distance(o.xz, foulees[i].xz) / foulees[i].w + alea * 0.2);
	vec3 w = mix(o, VERTEX, ech);
	float haut = max(w.y - o.y, 0.0);
	float rafale = bruit2((o.xz + defile) * 0.07 + vec2(TIME * 0.55, TIME * 0.21));
	float fremi = sin(TIME * 2.3 + alea * 40.0 + (VERTEX.x - o.x) * 5.0);
	vec2 v = vec2(0.85, 0.5) * (rafale * 1.7 - 0.35) + vec2(fremi, -fremi) * 0.16;
	w.xz += v * vent * haut * haut * 2.4 / (0.45 + haut);
	vec2 e = w.xz - joueur.xz;
	float pres = 1.0 - smoothstep(rayon * 0.35, rayon, length(e));
	pres *= step(abs(joueur.y - o.y), 2.5);
	w.xz += normalize(e + 1e-4) * pres * haut * 0.75;
	w.y -= pres * haut * 0.55;
	VERTEX = w;
}

void fragment() {
	ALBEDO = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	ROUGHNESS = 1.0;
	if (!FRONT_FACING) NORMAL = -NORMAL;
	// Normale tirée vers le haut : éclairage proche de celui du sol, sans scintillement.
	NORMAL = normalize(mix(NORMAL, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, 0.55));
	BACKLIGHT = ALBEDO * contre_jour;
	EMISSION += ALBEDO * jour_dehors.rgb;
	// La nuit, les fleurs bleues et violettes gardent une lueur.
	EMISSION += ALBEDO * smoothstep(0.03, 0.12, ALBEDO.b - ALBEDO.g) * nuit_ciel.w * 0.45;
}
