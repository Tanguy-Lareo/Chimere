// Flocons, spores, pollen, sable : des losanges accrochés au monde et repris sans fin autour de la caméra.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;

global uniform vec2 defile;
uniform vec3 boite = vec3(36.0, 14.0, 36.0);
uniform vec3 vent = vec3(0.9, -1.7, 0.5);
uniform float taille = 0.045;
uniform vec4 teinte : source_color = vec4(1.0);
uniform float part = 1.0;
uniform float force = 1.0;       // > 1 : lumineux
global uniform vec4 nuit_ciel;
uniform float etire = 0.0;       // > 0 : traits de pluie, de cette longueur (m)
uniform float scintille = 0.0;
uniform bool eau = false;           // neige marine : rien au-dessus de la surface
global uniform float rayon_planete;
varying float fondu;

void vertex() {
	vec3 g = INSTANCE_CUSTOM.xyz;
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	float t = TIME;
	vec3 p = g * boite + vent * t * (0.6 + 0.8 * INSTANCE_CUSTOM.w);
	p += vec3(sin(t * 0.7 + g.y * 40.0), 0.4 * sin(t * 0.9 + g.x * 50.0), cos(t * 0.6 + g.z * 45.0)) * 0.5;
	vec3 r = mod(p - cam - vec3(defile.x, 0.0, defile.y), boite) - boite * 0.5;
	vec3 u = abs(r) / (boite * 0.5);
	fondu = smoothstep(1.0, 0.7, max(u.x, max(u.y, u.z))) * smoothstep(1.2, 4.0, length(r)) * step(INSTANCE_CUSTOM.w, part);
	if (eau) fondu *= step(length(cam + r + vec3(0.0, rayon_planete, 0.0)) - rayon_planete, -0.15);
	float a = t * 1.3 + g.x * 60.0;
	vec2 q = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * VERTEX.xy * taille * (0.5 + 0.9 * g.y) * step(0.001, fondu);
	if (etire > 0.0) {
		vec2 ax = normalize((VIEW_MATRIX * vec4(vent, 0.0)).xy + 1e-4);
		q = (ax * VERTEX.y * etire + vec2(-ax.y, ax.x) * VERTEX.x * taille) * step(0.001, fondu);
	}
	if (scintille > 0.0) fondu *= mix(1.0, pow(0.5 + 0.5 * sin(t * 2.6 + g.x * 90.0), 5.0), scintille);
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(cam + r, 1.0) + vec4(q, 0.0, 0.0));
}

void fragment() {
	ALBEDO = teinte.rgb * (force > 1.0 ? force : 1.0 - 0.72 * nuit_ciel.w);
	ALPHA = teinte.a * fondu;
}
