// Matière unique du sol, des rochers et du bois : couleur de sommet (sRGB) par facette, grain léger, humidité près de l'eau.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float grain = 0.16;
uniform float humidite = 1.0;

varying vec3 ici;
varying vec3 monde;

void vertex() {
	ici = VERTEX;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float g = bruit3(ici * 2.4) * 0.6 + bruit3(ici.zxy * 9.0) * 0.4;
	c *= 1.0 + (g - 0.5) * 2.0 * grain;
	float mouille = humidite * smoothstep(0.55, 0.0, altitude(monde) + (g - 0.5) * 0.3);
	c *= mix(1.0, 0.45, mouille);
	ALBEDO = c;
	ROUGHNESS = mix(0.95, 0.52, mouille);
	SPECULAR = mix(0.18, 0.28, mouille);
	// Glace et cristaux : l'alpha du sommet porte la matité.
	ROUGHNESS = mix(0.16, ROUGHNESS, COLOR.a);
	SPECULAR = mix(0.55, SPECULAR, COLOR.a);
}
