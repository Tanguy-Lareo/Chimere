// Champignons lumineux : l'alpha du sommet porte la lueur (1 = mat, 0 = pleine lueur), qui respire lentement.
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform float force = 1.5;
global uniform vec2 defile;

void fragment() {
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	ALBEDO = c;
	ROUGHNESS = 0.6;
	SPECULAR = 0.25;
	float souffle = 0.8 + 0.2 * sin(TIME * 0.9 + (NODE_POSITION_WORLD.x + defile.x) * 0.7 + NODE_POSITION_WORLD.z + defile.y);
	EMISSION = c * (1.0 - COLOR.a) * force * souffle;
}
