// Matière dure (corne, griffe, sabot, dent, œil) quand elle est peinte ; mêmes réglages que la matière dure ordinaire.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "peinture.gdshaderinc"

varying flat float code;
varying vec3 coin;
varying vec3 repos;

void vertex() {
	code = CUSTOM0.w; repos = CUSTOM0.xyz;
	int c = VERTEX_ID % 3; coin = vec3(c == 0 ? 1.0 : 0.0, c == 1 ? 1.0 : 0.0, c == 2 ? 1.0 : 0.0);
}

void fragment() {
	vec3 corps; vec4 t = toile_lit(code, coin, corps);
	float relief = clamp(sqrt(dot(COLOR.rgb, vec3(0.2126, 0.7152, 0.0722)) / 0.22), 0.55, 1.35);   // les stries de la corne restent lisibles
	ALBEDO = mix(COLOR.rgb, t.rgb * relief * PIGMENT, t.a);
	float r = 0.55; float spec = 0.4; toile_lustre(corps.y * t.a, corps.z, VERTEX, NORMAL, ALBEDO, r, spec); ROUGHNESS = r; SPECULAR = spec;
	EMISSION = t.rgb * corps.x * t.a * 0.85;
	vec4 k = toile_curseur(repos); ALBEDO = mix(ALBEDO, k.rgb, k.a);
}
