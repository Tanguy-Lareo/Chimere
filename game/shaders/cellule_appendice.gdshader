// Cils, flagelles, piquants, crochets : enracinés sur le corps mou, animés dans le repère du corps.
// CUSTOM0.xyz : racine ; CUSTOM1 : x angle de sortie, y phase, z signe du crochet, w genre (0 cil, 1 flagelle, 2 rigide, 3 crochet, 4 trompe).
// UV.x : position le long de l'appendice, 0 à la racine.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled, fog_disabled;
#include "res://shaders/cellule_commun.gdshaderinc"
#include "res://shaders/cellule_corps.gdshaderinc"

uniform float phase = 0.0;                 // avance avec l'effort de nage
uniform float ampleur = 0.5;               // 0 au repos, 1 en pleine poussée
uniform float morsure = 0.0;               // 0 ouvert, 1 fermé
uniform float traine = 0.0;                // courbure du flagelle au virage

varying vec3 monde;
varying float le_long;

void vertex() {
	float s = UV.x;
	le_long = s;
	vec3 racine = deforme(CUSTOM0.xyz, vec2(0.0));
	float genre = CUSTOM1.w;
	vec3 n = NORMAL;
	vec3 loc = VERTEX - CUSTOM0.xyz;
	if (genre < 0.5) {
		// Battement en onde : coup vif, retour lent.
		float o = phase * 1.6 - CUSTOM1.y;
		float b = sin(o) + 0.35 * sin(2.0 * o + 0.6);
		float a = b * mix(0.16, 0.55, ampleur) * s + 0.10 * b;
		loc.xy = tourne(loc.xy, a);
		n.xy = tourne(n.xy, a);
		loc = tourne_x(loc, roulis);
	} else if (genre < 1.5 || genre > 3.5) {
		// Flagelle : maillage construit droit selon +x, onde qui court vers la pointe.
		float trompe = step(3.5, genre);
		float lg = CUSTOM0.w;
		float x = VERTEX.x;
		float u = x / lg;
		float k = mix(7.6, 4.0, trompe);
		float amp = lg * mix(mix(0.045, 0.125, ampleur), 0.03, trompe) * pow(u, 0.75);
		float an = k * u - phase + CUSTOM1.y;
		float y = amp * sin(an) + traine * u * u * lg * 0.55;
		float dy = amp * k / lg * cos(an) + 0.75 * amp / max(x, 0.08) * sin(an) * step(0.05, u) + traine * u * 1.1;
		float pente = atan(dy);
		vec2 perp = tourne(vec2(0.0, VERTEX.y), pente);
		vec3 q = vec3(x * mix(1.0, 0.90, ampleur) + perp.x, y + perp.y, VERTEX.z);
		n.xy = tourne(n.xy, pente);
		float a = CUSTOM1.x + courbe * 0.5 * sign(CUSTOM0.x) * -1.0;
		q.xy = tourne(q.xy, a);
		n.xy = tourne(n.xy, a);
		loc = q;
	} else if (genre > 2.5) {
		float a = CUSTOM1.z * mix(0.42, -0.30, morsure);
		loc.xy = tourne(loc.xy, a);
		n.xy = tourne(n.xy, a);
	}
	VERTEX = racine + loc;
	NORMAL = n;
	monde = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 n = normalize(NORMAL);
	vec3 V = normalize(-VERTEX);
	float lum = clamp(dot(n, vers_lumiere(VERTEX)) * 0.5 + 0.5, 0.0, 1.0);
	vec3 base = COLOR.rgb;
	vec3 col = mix(base * vec3(0.62, 0.62, 0.55), base * 1.10, smoothstep(0.10, 0.85, lum));
	col = mix(col, base * 1.18 + vec3(0.04, 0.03, 0.0), smoothstep(0.45, 1.0, 1.0 - clamp(dot(n, V), 0.0, 1.0)) * 0.55);
	ALBEDO = dans_eau(lin(col), VERTEX, monde, SCREEN_UV, VIEWPORT_SIZE, TIME);
}
