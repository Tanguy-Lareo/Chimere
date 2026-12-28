// Planète vue de l'espace : facettes éclairées, mer brillante (alpha du sommet = matité).
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;

void fragment() {
	ALBEDO = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	ROUGHNESS = mix(0.32, 0.95, COLOR.a);
	SPECULAR = mix(0.55, 0.15, COLOR.a);
	if (!FRONT_FACING) NORMAL = -NORMAL;
}
