// Corps commun des fumées et vapeurs : voir panache.gdshader (près) et colonne.gdshader (loin).
#include "res://shaders/monde_commun.gdshaderinc"

uniform sampler2D profondeur : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec4 bas : source_color = vec4(1.0);
uniform vec4 haut : source_color = vec4(1.0);
uniform float hauteur = 10.0;
uniform float largeur = 3.0;
uniform float pied = 0.3;       // largeur au départ, en part de la largeur finale
uniform float derive = 0.25;    // penchant du vent, en part de la hauteur
uniform float duree = 6.0;
uniform float opacite = 0.5;
uniform float orage = 0.0;       // part de l'éclair qui l'allume
uniform float etale = 0.0;       // rayon de la surface d'où monte la fumée (m)
uniform float dense = 1.0;       // < 1 : bouffées pleines
uniform float part = 1.0;       // débit, de 0 à 1
uniform vec4 braise : source_color = vec4(0.0);  // lueur reçue d'en bas
varying float age;
varying flat float graine;
varying vec3 vue;

void vertex() {
	vec4 g = INSTANCE_CUSTOM;
	float c = TIME / duree + g.x;
	age = fract(c);
	graine = g.y * 57.0 + mod(floor(c), 19.0) * 3.7;
	vec3 o = MODEL_MATRIX[3].xyz;
	vec3 y = normalize(MODEL_MATRIX[1].xyz);
	vec3 x = normalize(MODEL_MATRIX[0].xyz);
	vec3 z = normalize(MODEL_MATRIX[2].xyz);
	float a = g.z * 6.28;
	float t = largeur * mix(pied, 1.0, pow(age, 0.7)) * (0.75 + 0.5 * g.w);
	vec3 p = o + y * hauteur * pow(age, 0.8) + x * hauteur * derive * age * age + (x * cos(a) + z * sin(a)) * largeur * (0.06 + 0.34 * age) * g.w;
	float ae = fract(g.y * 7.31 + floor(c) * 0.618) * 6.28;
	p += (x * cos(ae) + z * sin(ae)) * etale * sqrt(g.w);
	p += (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * 2.0 * t * step(g.w * 0.999, part + 0.001);
	vue = (VIEW_MATRIX * vec4(p, 1.0)).xyz;
	POSITION = PROJECTION_MATRIX * vec4(vue, 1.0);
}

void fragment() {
	vec2 u = UV * 2.0 - 1.0;
	float d = dot(u, u);
	if (d > 1.0) discard;
	float n = fbm2(UV * 3.1 + vec2(graine, graine * 0.7 + age * 1.4), 4);
	float a = smoothstep(0.30, 0.78, (1.0 - d * d) * (1.75 * n - 0.10)) * pow(1.0 - d, dense);
	a *= smoothstep(0.0, 0.025, age) * (1.0 - smoothstep(0.45, 1.0, age)) * opacite * min(part * 1.5, 1.0);
	vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(profondeur, SCREEN_UV).r, 1.0);
	a *= smoothstep(0.0, 0.35 * largeur, vue.z - v.z / v.w) * smoothstep(0.6, 4.0, -vue.z);
	// Ventre sombre, crête claire : la bouffée prend du volume.
	float jour = 0.62 + 0.55 * smoothstep(0.30, 0.75, n + 0.32 * -u.y * 0.8);
	vec3 c = mix(bas.rgb, haut.rgb, smoothstep(0.0, 0.6, age)) * jour;
	c += braise.rgb * braise.a * 1.5 * exp(-age * 9.0) * (0.35 + 0.9 * smoothstep(0.65, 0.3, n)) * (0.6 + 0.5 * u.y);
	c += vec3(0.55, 0.66, 1.0) * eclair.w * orage * smoothstep(0.35, 0.75, n);
#ifdef LOIN
	// Vue de loin, la masse perce la brume au lieu de s'y noyer.
	c = mix(c, brume_air, 0.42 * smoothstep(60.0, 420.0, -vue.z));
#endif
	if (dans_eau.w > 0.0) a *= exp(vue.z * dans_eau.w);
	ALBEDO = c;
	ALPHA = (a > 0.0 && a < 1.01) ? min(a, 1.0) : 0.0;
}
