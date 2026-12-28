// Membrane translucide à facettes douces : silhouette lisse, ombrage par grande facette, liseré crème en haut et doré en bas.
// COLOR.rgb : coordonnées barycentriques de la grande facette ; COLOR.a : aléa ; CUSTOM0 : normale lisse, CUSTOM1.xy : bras et position sur le bras.
shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"
#include "res://shaders/cellule_corps.gdshaderinc"

uniform vec3 clair = vec3(0.84, 0.77, 0.66);
uniform vec3 ombre = vec3(0.40, 0.42, 0.37);
uniform vec3 lisere = vec3(1.0, 0.94, 0.80);
uniform vec3 dessous = vec3(0.90, 0.70, 0.42);
uniform float opacite = 0.50;
uniform float epaisseur = 0.0;             // membrane épaisse : liseré plus large
uniform float choc = 0.0;                  // rougeoiement bref quand le corps est blessé
uniform float fondu = 1.0;

varying vec3 lisse;
varying vec3 plate;
varying vec3 monde;
varying float alea;

void vertex() {
	monde = vec3(0.0);
	alea = COLOR.a;
	VERTEX = deforme(VERTEX, CUSTOM1.xy);
	plate = normalize((MODELVIEW_MATRIX * vec4(deforme_n(NORMAL), 0.0)).xyz);
	lisse = normalize((MODELVIEW_MATRIX * vec4(deforme_n(CUSTOM0.xyz), 0.0)).xyz);
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 V = normalize(-VERTEX);
	vec3 nl = normalize(lisse);
	vec3 np = normalize(plate);
	vec3 n = normalize(mix(nl, np, 0.80));
	vec3 L = vers_lumiere(VERTEX);
	float bord = 1.0 - clamp(dot(nl, V), 0.0, 1.0);
	float face = 1.0 - clamp(dot(np, V), 0.0, 1.0);
	float lum = clamp(dot(n, L) * 0.5 + 0.5, 0.0, 1.0);
	lum = smoothstep(0.08, 0.95, lum);
	float hasard = alea - 0.5;
	vec3 col = mix(ombre, clair, clamp(lum + hasard * 0.46, 0.0, 1.0));
	float bas = smoothstep(0.20, -0.70, nl.y);
	// Facettes tournées vers le contour : crème presque opaque ; de face : voile gris-vert.
	float creme = smoothstep(0.30, 0.86, face * 0.86 + bord * 0.14);
	col = mix(col, mix(clair * 1.03, dessous, bas * 0.75), creme * 0.80);
	float a = mix(opacite, 0.92, smoothstep(0.28, 0.92, face * 0.65 + bord * 0.35));
	a += hasard * 0.26 + (lum - 0.5) * 0.24;
	// Arêtes des grandes facettes : fil clair à peine visible.
	vec3 w = fwidth(COLOR.rgb);
	vec3 q = smoothstep(vec3(0.0), max(w * 1.2, vec3(0.008)), COLOR.rgb);
	float arete = 1.0 - min(min(q.x, q.y), q.z);
	col += lisere * arete * 0.030;
	// Liseré.
	float seuil = 0.66 - epaisseur * 0.22;
	float li = smoothstep(seuil, 0.93, bord);
	col = mix(col, mix(lisere, dessous * 1.14, bas * 0.80), li * 0.85);
	a = mix(a, 1.0, li * 0.9);
	col = mix(col, vec3(0.62, 0.16, 0.10), choc * (0.35 + 0.4 * bord));
		float f = brume_de(VERTEX);
	ALBEDO = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
	ALPHA = clamp(a, 0.0, 1.0) * mix(1.0, 0.72, f) * fondu;
}
