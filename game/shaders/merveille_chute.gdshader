// Eau qui tombe et écume : lés de facettes, filets blancs qui défilent (UV en mètres, y = hauteur de chute). À plat : écume qui bouillonne.
shader_type spatial;
render_mode cull_disabled, shadows_disabled, depth_draw_never, diffuse_lambert_wrap, specular_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 eau : source_color = vec3(0.30, 0.42, 0.43);
varying float plat;

void vertex() {
	plat = smoothstep(0.75, 0.95, abs(NORMAL.y));
	VERTEX += NORMAL * sin(TIME * 3.1 + UV.x * 1.9 + UV.y * 0.55) * 0.07 * min(UV.y * 0.3, 1.0) * (1.0 - plat);
}

void fragment() {
	// L'eau accélère : les filets s'étirent vers le bas.
	float y = sqrt(max(UV.y, 0.0) + 0.6) * 2.1;
	float a = bruit2(vec2(UV.x * 1.25, y - TIME * 2.6));
	float b = bruit2(vec2(UV.x * 3.6 + 7.0, y * 1.9 - TIME * 4.4));
	float c = bruit2(vec2(UV.x * 0.42 + 3.0, y * 0.35 - TIME * 0.5));
	float filet = a * 0.45 + b * 0.30 + c * 0.25;
	float haut = smoothstep(2.6, 0.0, UV.y);
	float blanc = smoothstep(0.36, 0.60, filet) * mix(1.0, 0.45, haut);
	// Les bords se défont en mèches.
	float bord = smoothstep(0.18, 0.62, COLOR.a + (bruit2(vec2(UV.x * 2.3, y * 0.9 - TIME * 2.0)) - 0.5) * 0.75);
	float voile = bord * clamp(smoothstep(0.24, 0.50, filet) + haut * 0.55, 0.0, 1.0);
	// Écume au sol.
	float m = bruit2(UV * 0.9 + vec2(TIME * 0.7, -TIME * 0.5)) * 0.55 + bruit2(UV * 2.4 - vec2(TIME * 0.9, TIME * 0.6)) * 0.45;
	blanc = mix(blanc, 0.9, plat);
	voile = mix(voile, smoothstep(0.62 - 0.55 * COLOR.a, 0.80 - 0.45 * COLOR.a, m) * smoothstep(0.0, 0.25, COLOR.a), plat);
	ALBEDO = mix(eau, vec3(0.86, 0.89, 0.90), blanc);
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(0.0, 0.7, 0.0, 0.0)).xyz);
	ROUGHNESS = 0.8;
	ALPHA = clamp(voile * 0.94, 0.0, 1.0);
}
