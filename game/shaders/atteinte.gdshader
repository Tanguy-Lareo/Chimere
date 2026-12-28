// Bords de l'écran quand la bête est blessée : la couleur dit la cause.
shader_type canvas_item;

uniform float force = 0.0;
uniform vec4 teinte : source_color = vec4(0.9, 0.25, 0.05, 1.0);

void fragment() {
	vec2 u = (UV - 0.5) * 2.0;
	float r = length(u * vec2(0.82, 0.95));
	COLOR = vec4(teinte.rgb, clamp(smoothstep(0.55, 1.25, r) * force * (0.85 + 0.15 * sin(TIME * 9.0)), 0.0, 0.9));
}
