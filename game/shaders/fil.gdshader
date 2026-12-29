// Le fil tendu vers le ciel : on ne le voit que de tout près. « tire » : il remonte.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

uniform vec3 teinte = vec3(0.10, 0.62, 0.52);
uniform float portee = 40.0;
uniform float tire = 0.0;
varying float loin;
varying float haut;

void vertex() {
	vec3 pied = (MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	loin = length(pied);
	haut = VERTEX.y;
	// Il vibre, comme une corde que l'on tient à l'autre bout.
	float a = sin(TIME * 23.0 + VERTEX.y * 0.9) * 0.012 + sin(TIME * 0.7 + VERTEX.y * 0.05) * 0.05;
	VERTEX.x += a * smoothstep(0.0, 6.0, VERTEX.y) * (1.0 + tire * 6.0);
	// Jamais plus fin qu'un pixel.
	float d = length((MODELVIEW_MATRIX * vec4(0.0, VERTEX.y, 0.0, 1.0)).xyz);
	VERTEX.xz += NORMAL.xz * d * 0.0011;
}

void fragment() {
	float vu = smoothstep(portee, portee * 0.25, loin);
	float onde = 0.55 + 0.45 * sin(haut * 0.55 - TIME * (1.6 + 14.0 * tire));
	float cime = exp(-haut * 0.016);
	ALBEDO = teinte * vu * cime * (0.5 + 1.1 * onde * onde + 2.0 * tire);
}
