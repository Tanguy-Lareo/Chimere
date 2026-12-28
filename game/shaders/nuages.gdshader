// Nuages du globe : bancs déchirés, à bords francs, qui dérivent lentement.
shader_type spatial;
render_mode diffuse_burley, specular_disabled, depth_draw_never, shadows_disabled, cull_back;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float graine = 0.0;
uniform float part = 0.5;
uniform vec4 teinte : source_color = vec4(1.0);
varying vec3 o;

void vertex() { o = VERTEX; }

float f3(vec3 p) { return bruit3(p) * 0.52 + bruit3(p * 2.1 + 7.0) * 0.28 + bruit3(p * 4.3 + 3.0) * 0.14 + bruit3(p * 9.1) * 0.06; }

void fragment() {
	float a = TIME * 0.012;
	vec3 p = vec3(cos(a) * o.x - sin(a) * o.z, o.y, sin(a) * o.x + cos(a) * o.z);
	vec3 q = p * vec3(3.0, 5.2, 3.0) + graine;
	float n = f3(q + f3(q * 0.7) * 1.3);
	float s = mix(0.68, 0.53, part);
	ALBEDO = teinte.rgb;
	ROUGHNESS = 1.0;
	ALPHA = smoothstep(s, s + 0.07, n) * 0.55;
}
