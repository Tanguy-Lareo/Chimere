// Une odeur : des filets pâles qui rampent vers la bête, au ras du sol, depuis ce qu'elle cherche. NORMAL : sens du filet.
// UV.x : distance à la bête (m), UV.y : travers (-1 à 1), UV2.x : hasard du filet, UV2.y : demi-largeur.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 teinte = vec3(0.55, 0.78, 0.80);
uniform float force = 0.0;
uniform float age = 0.0;
uniform float longueur = 30.0;
varying vec2 u;
varying float hasard;
varying float proche;

void vertex() {
	u = UV; hasard = UV2.x;
	vec3 t = normalize(NORMAL), v = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, s = normalize((MODELVIEW_MATRIX * vec4(t, 0.0)).xyz);
	v += (MODELVIEW_MATRIX * vec4(normalize(VERTEX), 0.0)).xyz * 0.16 * sin(UV.x * 0.7 - TIME * -1.1 + hasard * 20.0);
	vec3 travers = normalize(cross(s, normalize(v)));
	v += travers * UV.y * UV2.y * (0.6 + 0.5 * bruit2(vec2(UV.x * 0.5 + TIME * 0.8, hasard * 50.0)));
	proche = smoothstep(0.6, 2.2, length(v));
	POSITION = PROJECTION_MATRIX * vec4(v, 1.0);
}

void fragment() {
	// Le motif glisse de la source vers la bête.
	vec2 p = vec2(u.x * 0.55 + TIME * 1.15 + hasard * 31.0, u.y * 1.1 + 0.6 * sin(u.x * 0.4 + TIME * 0.7 + hasard * 9.0) + hasard * 17.0);
	float n = fbm2(p, 3), fil = smoothstep(0.34, 0.72, n + 0.25 * bruit2(p * vec2(0.6, 3.5)));
	float bord = 1.0 - abs(u.y);
	float arrive = smoothstep(0.0, 6.0, u.x - (longueur - age * 16.0));   // elle vient de loin, et n'atteint la bête qu'au bout d'un instant
	float bouts = smoothstep(0.3, 2.5, u.x) * smoothstep(longueur, longueur * 0.72, u.x);
	ALBEDO = teinte * 0.8;
	ALPHA = clamp(fil * smoothstep(0.0, 0.65, bord) * arrive * bouts * force * proche * 0.42, 0.0, 1.0);
}
