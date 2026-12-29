// Oiseaux noirs qui tournent au-dessus d'un point : une eau, ou une charogne. VERTEX : la silhouette, ailes selon x, tête vers -z.
// COLOR : trois hasards propres à l'oiseau.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;

uniform float force = 0.0;
uniform float haut = 30.0;
uniform float rayon = 12.0;
varying float opaque;

void vertex() {
	vec3 g = COLOR.rgb;
	float w = 0.42 + 0.22 * g.y, a = g.x * 6.2832 + TIME * w, r = rayon * (0.55 + 0.9 * g.z) * (1.0 + 0.16 * sin(TIME * 0.23 + g.y * 20.0));
	vec3 c = vec3(cos(a) * r, haut * (0.75 + 0.5 * g.y) + sin(TIME * 0.37 + g.x * 30.0) * 1.4, sin(a) * r);
	vec3 av = vec3(-sin(a), 0.0, cos(a)), cote = normalize(vec3(cos(a), -0.45, sin(a))), dessus = cross(av, cote);
	float d = length((MODELVIEW_MATRIX * vec4(c, 1.0)).xyz), k = max(1.0, d * 0.0125);
	// Il plane, puis bat des ailes quelques coups.
	float bat = smoothstep(0.35, 0.8, sin(TIME * 0.5 + g.z * 40.0)), aile = abs(VERTEX.x) * (0.22 + bat * 0.55 * sin(TIME * 9.0 + g.x * 50.0));
	vec3 p = c + (cote * VERTEX.x - av * VERTEX.z + dessus * (VERTEX.y + aile)) * k;
	opaque = force * smoothstep(900.0, 600.0, d);
	VERTEX = p;
}

void fragment() {
	ALBEDO = vec3(0.012, 0.012, 0.014);
	ALPHA = opaque * 0.94;
}
