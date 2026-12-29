// Yeux dans le noir : deux points qui renvoient la lune, et se ferment un instant.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

uniform float part = 1.0;
varying float eclat;

void vertex() {
	// INSTANCE_CUSTOM : taille de l'œil (m), graine de la bête, part tournée vers la caméra, portée (m).
	vec3 o = (VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0)).xyz;
	float d = length(o), g = INSTANCE_CUSTOM.y;
	float t = TIME * (0.16 + 0.10 * g) + g * 31.0;
	float clos = smoothstep(0.022, 0.008, fract(t)) + step(0.6, fract(floor(t) * 0.37 + g)) * smoothstep(0.022, 0.008, abs(fract(t) - 0.05));
	// De loin, un œil ne descend jamais sous un pixel ou deux ; de près, on voit la bête et non plus ses yeux.
	float r = max(INSTANCE_CUSTOM.x * 1.6, 0.0052 * d);
	eclat = part * INSTANCE_CUSTOM.z * smoothstep(3.0, 9.0, d) * smoothstep(INSTANCE_CUSTOM.w, INSTANCE_CUSTOM.w * 0.6, d);
	o *= 1.0 - (INSTANCE_CUSTOM.x * 1.5 + 0.05) / max(d, 0.1);
	POSITION = PROJECTION_MATRIX * vec4(o + vec3(VERTEX.x * r * 2.0, VERTEX.y * r * 2.0 * (1.0 - min(clos, 0.94)), 0.0) * step(0.004, eclat), 1.0);
}

void fragment() {
	vec2 u = UV * 2.0 - 1.0; float l = length(u);
	ALBEDO = COLOR.rgb * (smoothstep(0.55, 0.36, l) * 1.15 + 0.40 * smoothstep(1.0, 0.1, l)) * eclat;
}
