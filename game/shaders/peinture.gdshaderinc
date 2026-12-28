// Peinture posée sur la peau : lit la toile (src/Creature/Toile.cs). Chaque facette a un semis de points, rangés dans deux images ;
// CUSTOM0.w dit où il commence et combien de mailles il a par côté. Entre les points, la zone peinte se coupe en ligne droite.
uniform sampler2D peinture : source_color, filter_nearest, repeat_disable;   // teinte, couverture
uniform sampler2D enduit : filter_nearest, repeat_disable;                   // proximité du bord, lueur, lustre, nuance
uniform bool peint = false;
// Pinceau de l'atelier : place au repos et rayon, sa teinte (alpha : force de l'aperçu), et s'il se reflète de l'autre côté.
uniform vec4 curseur = vec4(0.0);
uniform vec4 curseur_teinte : source_color = vec4(0.0);
uniform bool curseur_double = false;

// Sous la lumière du jeu, une teinte posée paraît plus claire que dans le nuancier : on la retient d'autant (repris dans Builder.Peinture.cs).
const float PIGMENT = 0.72;

ivec2 toile_case(int i) { return ivec2(i & 1023, i >> 10); }
float parent(vec4 a, vec4 b) { vec4 d = abs(a - b); return max(max(d.r, d.g), max(d.b, d.a)) < 0.02 ? 1.0 : 0.0; }

// Teinte et couverture en un point de la facette ; « corps » : lueur, lustre, nuance.
vec4 toile_lit(float code, vec3 coin, out vec3 corps) {
	corps = vec3(0.0, 0.0, 0.5);
	if (code < 0.0) {
		// Aperçu pendant un réglage : une teinte par facette, portée par le sommet (sept bits par couleur, trois de couverture).
		int c = int(-code + 0.5) - 1;
		vec3 t = vec3(float(c & 127), float((c >> 7) & 127), float((c >> 14) & 127)) / 127.0;
		return vec4(pow(t, vec3(2.2)), float((c >> 21) & 7) / 7.0);
	}
	int n = int(code + 0.5) & 31; int debut = int(code + 0.5) >> 5;
	if (!peint || n < 1) return vec4(0.0);
	vec2 u = clamp(coin.yz, 0.0, 1.0) * float(n);
	ivec2 k = ivec2(floor(u)); k.x = min(k.x, n - 1); k.y = min(k.y, n - 1 - k.x);
	vec2 f = clamp(u - vec2(k), 0.0, 1.0);
	ivec2 a; ivec2 b; ivec2 c; vec3 w;
	if (f.x + f.y <= 1.0 || k.x + k.y >= n - 1) { a = k; b = k + ivec2(1, 0); c = k + ivec2(0, 1); w = vec3(max(0.0, 1.0 - f.x - f.y), f.x, f.y); }
	else { a = k + ivec2(1, 1); b = k + ivec2(0, 1); c = k + ivec2(1, 0); w = vec3(f.x + f.y - 1.0, 1.0 - f.x, 1.0 - f.y); }
	int ia = debut + a.y * (2 * n + 3 - a.y) / 2 + a.x; int ib = debut + b.y * (2 * n + 3 - b.y) / 2 + b.x; int ic = debut + c.y * (2 * n + 3 - c.y) / 2 + c.x;
	vec4 ta = texelFetch(peinture, toile_case(ia), 0); vec4 tb = texelFetch(peinture, toile_case(ib), 0); vec4 tc = texelFetch(peinture, toile_case(ic), 0);
	vec4 ea = texelFetch(enduit, toile_case(ia), 0); vec4 eb = texelFetch(enduit, toile_case(ib), 0); vec4 ec = texelFetch(enduit, toile_case(ic), 0);
	// Deux points sans couverture se valent, quelle que soit leur teinte.
	if (ta.a < 0.01) ta = vec4(0.0); if (tb.a < 0.01) tb = vec4(0.0); if (tc.a < 0.01) tc = vec4(0.0);
	float ab = parent(ta, tb); float bc = parent(tb, tc); float ca = parent(tc, ta);
	// Chaque point pèse par sa place et par sa distance au bord : la zone la plus lourde gagne, et la frontière est exacte.
	vec3 s = w * (vec3(ea.r, eb.r, ec.r) + 0.02);
	float pa = s.x + ab * s.y + ca * s.z; float pb = s.y + ab * s.x + bc * s.z; float pc = s.z + ca * s.x + bc * s.y;
	vec4 t1; vec4 t2; float p1; float p2; vec3 e1; vec3 e2;
	if (pa >= pb && pa >= pc) { t1 = ta; p1 = pa; e1 = ea.gba; float qb = ab > 0.5 ? -1.0 : pb; float qc = ca > 0.5 ? -1.0 : pc; if (qb > qc) { t2 = tb; e2 = eb.gba; p2 = qb; } else { t2 = tc; e2 = ec.gba; p2 = qc; } }
	else if (pb >= pc) { t1 = tb; p1 = pb; e1 = eb.gba; float qa = ab > 0.5 ? -1.0 : pa; float qc = bc > 0.5 ? -1.0 : pc; if (qa > qc) { t2 = ta; e2 = ea.gba; p2 = qa; } else { t2 = tc; e2 = ec.gba; p2 = qc; } }
	else { t1 = tc; p1 = pc; e1 = ec.gba; float qa = ca > 0.5 ? -1.0 : pa; float qb = bc > 0.5 ? -1.0 : pb; if (qa > qb) { t2 = ta; e2 = ea.gba; p2 = qa; } else { t2 = tb; e2 = eb.gba; p2 = qb; } }
	corps = e1;
	if (p2 < 0.0) return t1;
	// Lissage d'un pixel, mesuré en travers de la frontière : une facette longue et mince ne la bave pas. De loin, quand une maille
	// n'en fait plus qu'un, les teintes se fondent.
	vec3 cote = vec3(ea.r, eb.r, ec.r) + 0.02;
	cote *= vec3(parent(ta, t1) - parent(ta, t2), parent(tb, t1) - parent(tb, t2), parent(tc, t1) - parent(tc, t2));
	vec2 dx = dFdx(coin.yz) * float(n); vec2 dy = dFdy(coin.yz) * float(n);
	float px = abs(dot(cote, vec3(-dx.x - dx.y, dx))) + abs(dot(cote, vec3(-dy.x - dy.y, dy)));
	float m = clamp(0.5 - 0.5 * (p1 - p2) / max(px, 1e-4), 0.0, 0.5);
	corps = mix(e1, e2, m); float a2 = mix(t1.a, t2.a, m);
	return vec4(a2 > 0.001 ? mix(t1.rgb * t1.a, t2.rgb * t2.a, m) / a2 : vec3(0.0), a2);
}

// Peau luisante : humide plutôt que vernie. Le reflet se casse d'une facette à l'autre, certaines sèches, d'autres trempées ;
// la teinte s'assombrit là où l'eau la gorge. « vue » : place dans le repère de la caméra.
void toile_lustre(float lustre, float hasard, vec3 vue, inout vec3 normale, inout vec3 teinte, inout float rugueux, inout float reflet) {
	if (lustre <= 0.0) return;
	vec3 facette = normalize(cross(dFdx(vue), dFdy(vue))); facette = dot(facette, normale) < 0.0 ? -facette : facette;
	normale = normalize(mix(normale, facette, 0.65 * lustre));
	float trempe = smoothstep(0.15, 0.85, fract(hasard * 7.31));
	rugueux = mix(rugueux, mix(0.62, 0.36, trempe), lustre); reflet = mix(reflet, mix(0.18, 0.34, trempe), lustre); teinte *= 1.0 - lustre * mix(0.06, 0.24, trempe);
}

// Trait du pinceau posé sur la peau : il en épouse chaque pli. Rend la teinte du trait et sa force.
vec4 toile_curseur(vec3 repos) {
	if (curseur.w <= 0.0) return vec4(0.0);
	float d = distance(repos, curseur.xyz); if (curseur_double) d = min(d, distance(repos, curseur.xyz * vec3(-1.0, 1.0, 1.0)));
	float px = max(fwidth(d), 1e-5); float anneau = 1.0 - smoothstep(0.6, 1.5, abs(d - curseur.w) / px); float cerne = 1.0 - smoothstep(1.4, 3.0, abs(d - curseur.w) / px);
	float dedans = step(d, curseur.w) * curseur_teinte.a;
	return vec4(mix(mix(curseur_teinte.rgb, vec3(0.0), cerne), vec3(0.85, 0.95, 0.92), anneau), max(max(anneau, cerne * 0.55), dedans));
}
