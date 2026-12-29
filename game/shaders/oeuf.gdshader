// Œuf clair comme de l'eau, sans vraie transparence : le regard est suivi dans la coquille jusqu'à ce qui y est enroulé.
// L'embryon dort loin de la bête ; quand elle approche il ouvre l'œil et se tourne vers elle.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/monde_commun.gdshaderinc"

uniform vec3 joueur = vec3(0.0, -1000.0, 0.0);
uniform float portee = 46.0;
varying vec3 ici;
varying vec3 oeil;
varying flat float graine;
varying flat float eveil;
varying flat vec2 cap;
varying flat float loin;

void vertex() {
	mat4 inv = inverse(MODEL_MATRIX);
	vec3 o = MODEL_MATRIX[3].xyz;
	graine = fract(float(INSTANCE_ID) * 0.61803);
	oeil = (inv * vec4(INV_VIEW_MATRIX[3].xyz, 1.0)).xyz;
	vec3 j = (inv * vec4(joueur, 1.0)).xyz;
	float l = distance(o, joueur);
	eveil = smoothstep(13.0, 6.0, l + graine * 3.0) * step(graine, 0.93);
	loin = smoothstep(portee * 0.7, portee, distance(o, INV_VIEW_MATRIX[3].xyz));
	float a0 = graine * 40.0;
	vec2 d0 = vec2(cos(a0), sin(a0));
	cap = normalize(mix(d0, normalize(j.xz + vec2(1e-4)), eveil));
	// La gelée tremble quand on passe.
	float t = sin(TIME * 2.2 + graine * 50.0 + VERTEX.y * 5.0) * 0.012 * (1.0 + 2.0 * eveil);
	VERTEX.xz *= 1.0 + t * VERTEX.y;
	ici = VERTEX;
}

float lie(float a, float b, float k) {
	float h = max(k - abs(a - b), 0.0) / k;
	return min(a, b) - h * h * k * 0.25;
}

// L'embryon, dans son plan : une échine en croissant, une grosse tête, une queue qui revient. x : distance ; y : 1 sur l'œil, 2 au cœur.
vec2 petit(vec3 p) {
	p.y -= 0.47;
	vec3 q = vec3(p.x * cap.y - p.z * cap.x, p.y, p.x * cap.x + p.z * cap.y);
	float bat = 0.012 * sin(TIME * (1.1 + graine) + graine * 30.0);
	float soub = pow(max(sin(TIME * 0.7 + graine * 60.0), 0.0), 24.0) * 0.05;
	q.z += soub * sin(q.y * 12.0);
	float a = atan(q.y, q.z);
	float r = length(q.yz);
	float t = clamp((a + 2.6) / 4.0, 0.0, 1.0);
	float ep = mix(0.018, 0.085 + bat, smoothstep(0.0, 0.75, t));
	float at = -2.6 + 4.0 * t;
	vec2 c = vec2(cos(at), sin(at)) * 0.185;
	float d = length(vec3(q.x, q.y - c.y, q.z - c.x)) - ep;
	d += 0.006 * sin(a * 34.0) * smoothstep(0.1, 0.4, t);
	// Tête, museau, membres en bourgeon.
	d = lie(d, length((q - vec3(0.0, 0.165, 0.075)) * vec3(1.15, 1.0, 0.95)) - 0.112, 0.07);
	d = lie(d, length(q - vec3(0.0, 0.10, 0.185)) - 0.042, 0.06);
	vec3 m = vec3(abs(q.x), q.yz);
	d = lie(d, length(m - vec3(0.075, -0.04, 0.07)) - 0.026, 0.05);
	d = lie(d, length(m - vec3(0.06, -0.17, 0.03)) - 0.024, 0.05);
	float o = length(m - vec3(0.078, 0.165, 0.135)) - 0.040;
	if (o < d) { return vec2(o, 1.0); }
	return vec2(d, 0.0);
}

void fragment() {
	vec3 n = NORMAL;
	float bord = pow(1.0 - clamp(dot(n, VIEW), 0.0, 1.0), 2.2);
	bool vide = graine > 0.93;
	float veine = smoothstep(0.045, 0.0, abs(bruit3(ici * 6.0 + graine * 20.0) - 0.5)) * smoothstep(0.75, 0.2, ici.y);
	vec3 peau = mix(vec3(0.150, 0.155, 0.105), vec3(0.20, 0.17, 0.095), graine);
	vec3 col;
	vec3 emi = vec3(0.0);
	vec3 rd = normalize(ici - oeil);
	vec3 p = ici;
	// Longueur de gelée traversée, le long du regard.
	vec3 ra = vec3(0.40, 0.52, 0.40);
	vec3 u = (ici - vec3(0.0, 0.52, 0.0)) / ra;
	vec3 w = rd / ra;
	float corde = clamp(-2.0 * dot(u, w) / dot(w, w), 0.05, 1.1);
	float pres = 1.0;
	float s = 0.0;
	bool touche = false;
	float quoi = 0.0;
	if (!vide && loin < 0.99) {
		for (int i = 0; i < 20; i++) {
			vec2 d = petit(p + rd * s);
			pres = min(pres, d.x);
			if (d.x < 0.006) { touche = true; quoi = d.y; break; }
			s += max(d.x * 0.85, 0.012);
			if (s > corde) { break; }
		}
	}
	// La gelée : claire où elle est mince, trouble et jaune où elle est épaisse.
	float jour = 0.5 + 0.5 * (INV_VIEW_MATRIX * vec4(n, 0.0)).y;
	col = peau * (0.55 + 0.9 * jour);
	emi = peau * vec3(0.95, 1.05, 0.62) * (0.16 + 0.42 * corde) * (0.45 + 0.55 * smoothstep(0.0, 0.9, ici.y));
	if (vide) { emi *= 0.35; col *= 0.8; }
	emi *= 1.0 - 0.75 * smoothstep(0.10, 0.0, pres);
	if (touche) {
		vec3 h = p + rd * s;
		vec2 e = vec2(0.012, 0.0);
		float d0 = petit(h).x;
		vec3 nn = normalize(vec3(petit(h + e.xyy).x - d0, petit(h + e.yxy).x - d0, petit(h + e.yyx).x - d0));
		float voile = exp(-s * 2.4);
		vec3 chair = mix(vec3(0.16, 0.065, 0.045), vec3(0.055, 0.030, 0.032), smoothstep(0.35, 0.7, h.y));
		float l = 0.30 + 0.70 * max(nn.y * 0.8 + 0.2, 0.0);
		vec3 v = chair * l;
		if (quoi > 0.5) {
			// L'œil : un point noir sous la peau, puis un iris qui luit quand il s'ouvre.
			float f = clamp(-dot(nn, rd), 0.0, 1.0);
			v = mix(vec3(0.006), vec3(0.72, 0.56, 0.16) * smoothstep(0.30, 0.62, f) * (1.0 - smoothstep(0.86, 0.93, f)) * 0.9, eveil);
			voile = max(voile, 0.75);
		}
		// Le cœur, sous les côtes.
		float cb = smoothstep(0.13, 0.02, distance(h, vec3(cap.x * 0.05, 0.42, cap.y * 0.05)));
		v += vec3(0.42, 0.03, 0.02) * cb * (0.25 + 0.55 * pow(0.5 + 0.5 * sin(TIME * (2.0 + 2.6 * eveil) + graine * 40.0), 4.0));
		emi = mix(emi * 0.7, v, voile);
		col *= 1.0 - 0.8 * voile;
	}
	emi += vec3(0.30, 0.36, 0.26) * bord * 0.22;
	col = mix(col, vec3(0.16, 0.05, 0.035), veine * 0.6);
	emi *= 1.0 - veine * 0.45;
	ALBEDO = col;
	EMISSION = emi * mix(1.0, 0.8, loin);
	ROUGHNESS = 0.14;
	SPECULAR = 0.55;
}
