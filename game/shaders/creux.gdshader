// Dedans des montagnes creuses : la lumière des champignons est cuite aux sommets (CUSTOM0 : couleur reçue, lueur propre),
// UV.x dit ce qui reste du jour. Seul le soleil éclaire en plus, par la bouche ; les lampes des bêtes n'y comptent pas deux fois.
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
#include "res://shaders/monde_commun.gdshaderinc"
#include "res://shaders/creux_vie.gdshaderinc"

uniform float force = 2.6;
varying vec4 cuite;
varying vec3 ici;

void vertex() {
	cuite = CUSTOM0;
	ici = VERTEX;
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float g = bruit3(ici * 2.4) * 0.6 + bruit3(ici.zxy * 9.0) * 0.4;
	c *= 1.0 + (g - 0.5) * 0.36;
	ALBEDO = c;
	ROUGHNESS = 1.0;
	AO = clamp(UV.x, 0.0, 1.0);
	AO_LIGHT_AFFECT = 0.0;
	float souffle = 0.9 + 0.1 * sin(TIME * 0.8 + ici.x * 0.13 + ici.z * 0.11);
	souffle *= vie_creux(ici);
	EMISSION = c * (cuite.rgb * cuite.rgb * 1.6 + cuite.rgb * 0.45 + vec3(0.010, 0.014, 0.0165)) * force * souffle + c * cuite.w * 1.9 * souffle;
}

void light() {
	if (LIGHT_IS_DIRECTIONAL) DIFFUSE_LIGHT += clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI * smoothstep(0.0, 0.25, UV.x);
}
