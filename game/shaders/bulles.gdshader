// Bulles : chapelets qui montent du fond autour de la caméra, chacune un anneau clair.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 boite = vec3(30.0, 18.0, 30.0);
uniform vec3 teinte = vec3(0.4, 0.8, 0.8);
uniform float taille = 0.05;
uniform bool libres = false;      // vrai : posées une à une par le jeu (souffle de la bête)
varying float fondu;

void vertex() {
	vec4 g = INSTANCE_CUSTOM;
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	vec3 c;
	float t = taille * (0.35 + 1.1 * g.w * g.w);
	if (libres) {
		c = MODEL_MATRIX[3].xyz;
		t = taille * g.w;
		fondu = step(0.001, g.w);
	} else {
		// Une poignée de sources ; les bulles d'une même source se suivent en serpentant.
		float k = floor(g.x * 11.0);
		vec3 p = vec3(hash21(vec2(k, 3.0)) * boite.x, g.y * boite.y + TIME * (0.55 + 0.55 * g.w), hash21(vec2(k, 7.0)) * boite.z);
		p.xz += vec2(sin(p.y * 1.9 + g.z * 6.0), cos(p.y * 1.6 + g.z * 9.0)) * (0.10 + 0.18 * g.z);
		vec3 r = mod(p - cam - vec3(defile.x, 0.0, defile.y), boite) - boite * 0.5;
		c = cam + r;
		vec3 u = abs(r) / (boite * 0.5);
		fondu = smoothstep(1.0, 0.75, max(u.x, max(u.y, u.z))) * smoothstep(0.9, 2.5, length(r));
	}
	fondu *= smoothstep(-0.05, -0.5, altitude(c));
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(c, 1.0) + vec4(VERTEX.xy * t * step(0.001, fondu), 0.0, 0.0));
}

void fragment() {
	vec2 u = UV * 2.0 - 1.0;
	float d = length(u);
	if (d > 1.0) discard;
	float bord = smoothstep(0.55, 0.92, d) * (1.0 - smoothstep(0.92, 1.0, d) * 0.6);
	float eclat = smoothstep(0.30, 0.05, distance(u, vec2(-0.35, -0.42)));
	ALBEDO = teinte * (0.9 + 1.2 * eclat);
	ALPHA = clamp(0.10 + 0.62 * bord + eclat, 0.0, 1.0) * fondu * 0.8;
}
