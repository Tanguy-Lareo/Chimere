// Cristal : facettes polies, décor vu au travers et dévié, cœur lumineux. L'alpha du sommet porte la matité (0 = lumière).
// Les gerbes s'éveillent quand la bête approche.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, depth_draw_always;
#include "res://shaders/monde_commun.gdshaderinc"

uniform sampler2D ecran : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform vec3 joueur = vec3(0.0, -100.0, 0.0);
uniform float rayon = 1.0;
varying vec3 ici;
varying vec3 monde;

void vertex() {
	ici = VERTEX;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float lum = 1.0 - COLOR.a;
	float face = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	float bord = pow(1.0 - face, 2.5);
	// Décor réfracté, noyé dans la couleur là où le cristal est épais.
	vec2 uv = clamp(SCREEN_UV + NORMAL.xy * vec2(-0.055, 0.055), vec2(0.002), vec2(0.998));
	vec3 fond = textureLod(ecran, uv, 1.6).rgb;
	vec3 teint = c / max(max(c.r, max(c.g, c.b)), 0.001);
	// Voiles et bulles pris dans la masse : ils glissent avec le regard.
	vec3 oeil = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
	float voile = bruit3((ici - oeil * 0.5) * vec3(2.3, 0.7, 2.3));
	float veine = smoothstep(0.045, 0.0, abs(voile - 0.5)) * 0.6;
	float eveil = smoothstep(11.0, 2.5, length(monde - joueur));
	float souffle = 0.86 + 0.14 * sin(TIME * 0.8 + (NODE_POSITION_WORLD.x + defile.x) * 0.23 + (NODE_POSITION_WORLD.z + defile.y) * 0.19);
	ALBEDO = c * 0.30;
	ROUGHNESS = 0.32;
	SPECULAR = 0.45;
	METALLIC = 0.0;
	EMISSION = fond * mix(vec3(0.75), teint, 0.75) * (0.26 + 0.24 * face)
		+ c * (0.05 + (0.38 + 0.42 * eveil) * lum * lum * souffle + (0.32 + 0.45 * eveil) * veine * lum)
		+ mix(c, vec3(0.75, 0.88, 1.0), 0.35) * bord * (0.24 + 0.14 * eveil);
}
