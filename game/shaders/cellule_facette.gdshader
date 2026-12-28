// Corps pleins à facettes franches : noyaux, vacuoles, algues, perles, débris. Couleur : dégradé ombre → clair selon l'éclairement.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"

uniform vec3 clair = vec3(0.80, 0.60, 0.44);
uniform vec3 moyen = vec3(0.58, 0.42, 0.34);
uniform vec3 ombre = vec3(0.32, 0.25, 0.21);
uniform float contour = 0.25;
uniform float lueur = 0.0;                 // débris d'organite : pulsation
uniform float disparite = 0.30;

varying vec3 monde;

void vertex() { monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec3 n = normalize(NORMAL);
	vec3 V = normalize(-VERTEX);
	float lum = dot(n, vers_lumiere(VERTEX)) * 0.5 + 0.5 + (COLOR.a - 0.5) * disparite;
	lum = clamp(lum, 0.0, 1.0);
	vec3 col = mix(ombre, moyen, smoothstep(0.18, 0.66, lum));
	col = mix(col, clair, smoothstep(0.62, 1.0, lum));
	vec3 w = fwidth(COLOR.rgb);
	vec3 q = smoothstep(vec3(0.0), max(w * 1.3, vec3(0.01)), COLOR.rgb);
	col += clair * (1.0 - min(min(q.x, q.y), q.z)) * 0.035;
	col += clair * smoothstep(0.55, 1.0, 1.0 - clamp(dot(n, V), 0.0, 1.0)) * contour * 0.5;
	col += clair * lueur * (0.55 + 0.45 * sin(TIME * 2.6 + monde.x));
	ALBEDO = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
}
