// La masse prise dans la paroi : même lumière cuite que la roche, mais elle se gonfle et se vide, très lentement.
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
#include "res://shaders/monde_commun.gdshaderinc"
#include "res://shaders/creux_vie.gdshaderinc"

uniform vec3 centre;
uniform float souffle = 0.0;
uniform float oeil = 0.0;
varying vec4 cuite;
varying vec3 ici;

void vertex() {
	cuite = CUSTOM0;
	ici = VERTEX;
	float b = sin(souffle * 0.85); b = sign(b) * pow(abs(b), 0.7);
	vec3 d = VERTEX - centre;
	VERTEX = centre + d * (1.0 + 0.045 * b + 0.012 * sin(souffle * 0.85 - length(d) * 0.9));
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	c *= 1.0 + (bruit3(ici * 3.1) - 0.5) * 0.4;
	// Dessous la paupière, rien ne luit tant qu'elle dort.
	c *= mix(1.0, mix(0.03, 1.0, oeil), smoothstep(0.02, 0.2, cuite.w));
	ALBEDO = c; ROUGHNESS = 1.0; AO = 0.0; AO_LIGHT_AFFECT = 1.0;
	EMISSION = c * (cuite.rgb * cuite.rgb * 1.6 + cuite.rgb * 0.45 + vec3(0.010, 0.014, 0.0165)) * 2.6 * vie_creux(ici) + c * cuite.w * 3.2 * oeil;
}
