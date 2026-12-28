// Gerbe : gouttes lancées en l'air qui retombent. Geysers (eau) et bouches de lave (braises).
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;

uniform float haut = 12.0;
uniform float ouverture = 0.12;
uniform float force = 0.0;       // 0 : rien ; 1 : plein jet
uniform float rafale = 0.0;      // > 0 : bouffées spontanées, de cette période (s)
uniform float taille = 0.16;
uniform vec4 teinte : source_color = vec4(1.0);
uniform vec4 fin : source_color = vec4(1.0);
uniform float eclat = 1.0;
const float G = 11.0;
varying float vie;
varying float visible_;

void vertex() {
	vec4 g = INSTANCE_CUSTOM;
	float f = force;
	if (rafale > 0.0) f = 0.12 + 0.88 * pow(0.5 + 0.5 * sin(TIME * 6.283 / rafale + 2.0 * sin(TIME * 1.7 / rafale)), 5.0);
	float v = sqrt(2.0 * G * haut * max(f, 0.001)) * (0.45 + 0.55 * sqrt(g.w));
	float T = 2.0 * v / G;
	float c = TIME / T + g.x;
	float t = fract(c) * T;
	float a = g.y * 6.283 + floor(c) * 2.4;
	float e = ouverture * (0.15 + g.z) * v;
	vec3 y = normalize(MODEL_MATRIX[1].xyz);
	vec3 l = normalize(MODEL_MATRIX[0].xyz) * cos(a) + normalize(MODEL_MATRIX[2].xyz) * sin(a);
	vec3 p = MODEL_MATRIX[3].xyz + y * (v * t - 0.5 * G * t * t) + l * e * t;
	vec3 vit = y * (v - G * t) + l * e;
	vie = t / T;
	visible_ = step(0.004, f);
	vec3 pv = (VIEW_MATRIX * vec4(p, 1.0)).xyz;
	vec3 av = mat3(VIEW_MATRIX) * vit;
	vec2 ax = normalize(av.xy + 1e-4);
	float tl = taille * (0.5 + g.w) * visible_ * mix(0.4, 1.0, smoothstep(0.05, 0.5, f));
	vec2 q = ax * VERTEX.y * tl * (1.0 + 0.16 * length(vit)) + vec2(-ax.y, ax.x) * VERTEX.x * tl;
	POSITION = PROJECTION_MATRIX * vec4(pv + vec3(q, 0.0), 1.0);
}

void fragment() {
	vec2 u = abs(UV * 2.0 - 1.0);
	if (u.x + u.y > 1.0) discard;
	ALBEDO = mix(teinte.rgb, fin.rgb, vie) * eclat;
	ALPHA = mix(teinte.a, fin.a, vie) * smoothstep(1.0, 0.86, vie);
}
