// Paroi du fond de la membrane, vue à travers le corps : quelques facettes sourdes, sans liseré.
// COLOR.rgb : coordonnées barycentriques de la grande facette ; COLOR.a : aléa ; CUSTOM0 : normale lisse, CUSTOM1.xy : bras et position sur le bras.
shader_type spatial;
render_mode unshaded, cull_front, depth_draw_never, shadows_disabled, fog_disabled;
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
	vec3 np = -normalize(plate);
	vec3 L = vers_lumiere(VERTEX);
	float lum = clamp(dot(np, L) * -0.5 + 0.5, 0.0, 1.0);
	float bord = 1.0 - clamp(dot(-normalize(lisse), V), 0.0, 1.0);
	vec3 col = mix(ombre * 0.80, mix(clair, dessous, 0.35) * 0.80, clamp(lum + (alea - 0.5) * 0.45, 0.0, 1.0));
	vec3 w = fwidth(COLOR.rgb);
	vec3 q = smoothstep(vec3(0.0), max(w * 1.4, vec3(0.012)), COLOR.rgb);
	col += lisere * (1.0 - min(min(q.x, q.y), q.z)) * 0.02;
	ALBEDO = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
	ALPHA = clamp(opacite * 0.85 + (alea - 0.5) * 0.25 + bord * 0.15, 0.0, 0.9) * mix(1.0, 0.6, brume_de(VERTEX)) * fondu;
}
