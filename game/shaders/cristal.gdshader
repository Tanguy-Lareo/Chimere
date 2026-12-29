// Cristal : facettes polies, décor vu au travers et dévié, cœur lumineux. L'alpha du sommet porte la matité (0 = lumière).
// Les gerbes s'éveillent quand la bête approche ; toutes chantent quand elle fait du bruit. Ce qui rôde dans la forêt n'existe que
// dans le verre : on ne le voit qu'au travers (Dangers.Cristal.cs).
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, depth_draw_always;
#include "res://shaders/monde_commun.gdshaderinc"

uniform sampler2D ecran : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform vec3 joueur = vec3(0.0, -100.0, 0.0);
uniform float rayon = 1.0;
global uniform vec4 verre_hote;    // où il se tient (scène), et sa présence
global uniform vec4 verre_casse;   // pied du cristal menacé (scène) ; w : charge de 0 à 1, négatif : mort
global uniform float verre_chant;  // de 0 (silence) à 1 (près de rompre)
varying vec3 ici;
varying vec3 monde;

void vertex() {
	ici = VERTEX;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float trait(vec2 p, vec2 a, vec2 b, float ra, float rb) {
	vec2 v = b - a;
	float t = clamp(dot(p - a, v) / dot(v, v), 0.0, 1.0);
	return length(p - a - v * t) - mix(ra, rb, t);
}

// Distance à sa silhouette (m), de face, pied à zéro : une masse basse entre des genoux trop hauts.
float hote(vec2 p) {
	float d = trait(p, vec2(-0.55, 3.35), vec2(0.60, 3.75), 0.52, 0.66);
	d = min(d, trait(p, vec2(0.0, 3.5), vec2(0.05, 2.45), 0.34, 0.27));
	d = min(d, trait(p, vec2(0.05, 2.45), vec2(-0.04, 1.75), 0.36, 0.13));
	float s = sin(TIME * 0.31) * 0.12;
	d = min(d, min(trait(p, vec2(-0.6, 3.5), vec2(-1.75, 5.55 + s), 0.24, 0.13), trait(p, vec2(-1.75, 5.55 + s), vec2(-2.55, -0.4), 0.13, 0.05)));
	d = min(d, min(trait(p, vec2(0.6, 3.7), vec2(1.55, 6.05 - s), 0.26, 0.13), trait(p, vec2(1.55, 6.05 - s), vec2(2.75, -0.4), 0.13, 0.05)));
	d = min(d, min(trait(p, vec2(-0.5, 3.2), vec2(-2.75, 4.35 - s), 0.20, 0.11), trait(p, vec2(-2.75, 4.35 - s), vec2(-3.75, -0.4), 0.11, 0.05)));
	d = min(d, min(trait(p, vec2(0.6, 3.4), vec2(2.75, 4.75 + s), 0.20, 0.11), trait(p, vec2(2.75, 4.75 + s), vec2(3.95, -0.4), 0.11, 0.05)));
	d = min(d, min(trait(p, vec2(-0.2, 3.2), vec2(-1.05, 4.45), 0.16, 0.10), trait(p, vec2(-1.05, 4.45), vec2(-1.30, -0.4), 0.10, 0.04)));
	d = min(d, min(trait(p, vec2(0.3, 3.3), vec2(1.10, 4.15), 0.16, 0.10), trait(p, vec2(1.10, 4.15), vec2(1.45, -0.4), 0.10, 0.04)));
	return d;
}

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	// Plus froid et plus sale que sa couleur : la clarté reste au cœur et aux arêtes.
	c = mix(vec3(dot(c, vec3(0.25, 0.55, 0.20))) * vec3(0.80, 0.98, 1.10), c, 0.62);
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
	float suie = smoothstep(0.50, 0.68, bruit3((ici - oeil * 0.9) * vec3(0.55, 0.22, 0.55) + 5.0));
	float eveil = smoothstep(11.0, 2.5, length(monde - joueur));
	float souffle = 0.86 + 0.14 * sin(TIME * 0.8 + (NODE_POSITION_WORLD.x + defile.x) * 0.23 + (NODE_POSITION_WORLD.z + defile.y) * 0.19);
	// Le chant : un frisson de lumière qui court du pied à la pointe, de plus en plus serré.
	float frisson = verre_chant * verre_chant * (0.35 + 0.65 * smoothstep(0.55, 1.0, sin(ici.y * 1.1 - TIME * (3.0 + 9.0 * verre_chant) + NODE_POSITION_WORLD.x * 0.7)));
	eveil = max(eveil, frisson);
	ALBEDO = c * 0.30;
	ROUGHNESS = 0.32;
	SPECULAR = 0.45;
	METALLIC = 0.0;
	vec3 e = fond * mix(vec3(0.75), teint, 0.75) * (0.26 + 0.24 * face)
		+ c * (0.03 + (0.24 + 0.50 * eveil) * lum * lum * souffle + (0.24 + 0.60 * eveil) * veine * lum) * (1.0 - 0.72 * suie)
		+ mix(c, vec3(0.72, 0.86, 0.95), 0.45) * bord * (0.24 + 0.16 * eveil);
	// Lui.
	if (verre_hote.w > 0.01) {
		vec3 vers = verre_hote.xyz - CAMERA_POSITION_WORLD;
		vec3 n = normalize(vec3(vers.x, 0.0, vers.z));
		vec3 d = normalize(monde - CAMERA_POSITION_WORLD);
		float dn = dot(d, n);
		if (dn > 0.05) {
			vec3 q = CAMERA_POSITION_WORLD + d * (dot(vers, n) / dn);
			// La facette le décale et le brise ; les voiles le troublent.
			vec2 p = vec2(dot(q - verre_hote.xyz, vec3(n.z, 0.0, -n.x)), q.y - verre_hote.y) + NORMAL.xy * 0.34 + (voile - 0.5) * 0.30;
			if (abs(p.x) < 5.0 && p.y > -1.0 && p.y < 7.5) {
				float f = hote(p);
				float flou = 0.05 + 0.10 * (1.0 - verre_hote.w);
				float la = smoothstep(flou, -flou, f) * verre_hote.w * smoothstep(60.0, 40.0, length(monde - verre_hote.xyz));
				e *= 1.0 - 0.93 * la;
				ALBEDO *= 1.0 - 0.9 * la;
				SPECULAR *= 1.0 - la;
				// Un halo pâle derrière lui : sans quoi l'ombre se perdrait dans le verre sombre.
				e += vec3(0.13, 0.22, 0.24) * smoothstep(1.0, 0.0, f) * smoothstep(1.0, 0.0, f) * (1.0 - la) * verre_hote.w * smoothstep(60.0, 40.0, length(monde - verre_hote.xyz)) * 0.34;
				vec2 y1 = (p - vec2(-0.135, 2.30)) * vec2(1.0, 1.5);
				vec2 y2 = (p - vec2(0.165, 2.36)) * vec2(1.0, 1.5);
				float clin = smoothstep(0.995, 0.96, sin(TIME * 0.61 + 1.3 * sin(TIME * 0.23)));
				float y = max(smoothstep(0.075, 0.035, length(y1)), smoothstep(0.075, 0.035, length(y2))) + 0.35 * max(exp(-length(y1) * 11.0), exp(-length(y2) * 11.0));
				e += vec3(0.80, 0.95, 0.88) * y * clin * verre_hote.w * 1.5;
			}
		}
	}
	// Celui qui va rompre blanchit ; après, il est mort.
	float pres = smoothstep(4.2, 2.6, length(monde.xz - verre_casse.xz));
	if (verre_casse.w > 0.0) e += vec3(0.75, 0.92, 1.0) * pres * verre_casse.w * verre_casse.w * (0.45 + 0.55 * step(0.5, fract(TIME * (5.0 + 13.0 * verre_casse.w)))) * (0.5 + 1.6 * veine + bord);
	else e *= 1.0 + 0.80 * pres * verre_casse.w;
	EMISSION = e;
}
