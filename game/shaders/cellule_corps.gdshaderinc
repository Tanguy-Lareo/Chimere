// Corps mou : la même déformation sert à la membrane, aux cils et au flagelle.
uniform float anneau[24];                 // écart relatif du rayon, par secteur de 15° autour de l'axe de vue (0 = nez)
uniform float etire = 1.0;                // allongement selon l'axe du corps
uniform float courbe = 0.0;               // flexion de l'arrière (retard au virage)
uniform float roulis = 0.0;               // rotation autour de l'axe du corps
uniform vec4 bras[5];                     // amibe : écart du bout de chaque pseudopode (xy), gonflement (z)
uniform int nb_bras = 0;

float ecart_anneau(float a) {
	float u = fract(a / TAU) * 24.0;
	int i = int(floor(u));
	float f = u - float(i);
	int i0 = (i + 23) % 24;
	int i1 = i % 24;
	int i2 = (i + 1) % 24;
	int i3 = (i + 2) % 24;
	// Spline de Catmull-Rom : pas d'angle entre deux secteurs.
	float a0 = anneau[i0]; float a1 = anneau[i1]; float a2 = anneau[i2]; float a3 = anneau[i3];
	return a1 + 0.5 * f * (a2 - a0 + f * (2.0 * a0 - 5.0 * a1 + 4.0 * a2 - a3 + f * (3.0 * (a1 - a2) + a3 - a0)));
}

vec3 tourne_x(vec3 p, float a) {
	float c = cos(a); float s = sin(a);
	return vec3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
}

vec2 tourne(vec2 p, float a) {
	float c = cos(a); float s = sin(a);
	return vec2(p.x * c - p.y * s, p.x * s + p.y * c);
}

vec3 deforme(vec3 p, vec2 bras_t) {
	p = tourne_x(p, roulis);
	if (nb_bras > 0) {
		int k = int(bras_t.x + 0.5);
		float w = bras_t.y * bras_t.y * (3.0 - 2.0 * bras_t.y);
		vec4 b = bras[k];
		p.xy += b.xy * w;
		p.z *= 1.0 + b.z * w;
	}
	float l = length(p.xy);
	float plan = l / max(length(p), 1e-4);
	float e = ecart_anneau(atan(p.y, p.x)) * plan;
	p.xy *= 1.0 + e;
	p.z *= 1.0 + e * 0.35;
	p.x *= etire;
	p.yz *= 1.0 / sqrt(max(etire, 0.2));
	// Flexion : l'arrière traîne.
	float ar = max(0.4 - p.x, 0.0);
	p.y += courbe * ar * ar * 0.45;
	return p;
}

vec3 deforme_n(vec3 n) {
	n = tourne_x(n, roulis);
	n.x /= etire;
	n.yz *= sqrt(max(etire, 0.2));
	return normalize(n);
}
