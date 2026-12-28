// Jet de geyser : des éclats d'eau à facettes lancés en cloche. COLOR = tirages de l'éclat, UV.x = taille.
shader_type spatial;
render_mode shadows_disabled, diffuse_lambert_wrap, specular_disabled;
#include "res://shaders/merveille_commun.gdshaderinc"

instance uniform float haut = 20.0;
instance uniform float rayon = 0.8;
instance uniform float periode = 20.0;
instance uniform float phase = 0.0;

void vertex() {
	const float G = 13.0;
	float h = haut * mix(0.35, 1.0, sqrt(COLOR.b));
	float vol = 2.0 * sqrt(2.0 * h / G);
	float t = fract(TIME / vol + COLOR.r);
	float force = eruption(TIME - t * vol, periode, phase);
	float s = t * vol;
	float f = sqrt(max(force, 0.0));
	float y = (sqrt(2.0 * h * G) * s - 0.5 * G * s * s) * f;
	float a = COLOR.g * 6.2832;
	float ecart = rayon * (0.35 + 0.65 * COLOR.a) * (0.7 + t * 0.13 * haut * COLOR.a);
	vec3 o = vec3(cos(a) * ecart, max(y, -0.6), sin(a) * ecart);
	float v = abs(sqrt(2.0 * h * G) - G * s);
	vec3 p = VERTEX * (UV.x * (0.7 + 1.3 * t)) * step(0.06, force);
	p.y *= 1.0 + v * 0.06;
	VERTEX = o + p;
}

void fragment() {
	ALBEDO = vec3(0.83, 0.87, 0.89);
	ROUGHNESS = 0.7;
	EMISSION = vec3(0.05, 0.06, 0.065);
}
