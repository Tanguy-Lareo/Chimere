// Corps des apparitions : presque noir, liseré par le ciel ; ce qui est cousu luit (alpha du sommet à 0). « part » : il se défait en
// poussière. UV.x : part de la patte (0 hanche, 1 sol) ; négatif : fil qui suit ; UV.y : temps du pas. Voir SecretsFormes.Marcheur.
shader_type spatial;
render_mode diffuse_burley, specular_disabled, cull_disabled;
#include "res://shaders/monde_commun.gdshaderinc"

uniform float phase = 0.0;    // tours de pas
uniform float marche = 0.0;   // 0 : immobile
uniform float part = 1.0;     // 0 : rien, 1 : entier
uniform float fil = 1.0;
varying vec3 ici;

void vertex() {
	float temps = phase + INSTANCE_CUSTOM.z;
	if (UV.x > 0.0) {
		float a = (temps + UV.y) * TAU;
		// Longue pose, retour vif, genou haut : un pas d'échassier.
		float s = sin(a) + 0.22 * sin(2.0 * a);
		VERTEX.z += s * 0.62 * UV.x * marche;
		VERTEX.y += max(cos(a), 0.0) * 0.46 * UV.x * smoothstep(0.0, 0.5, UV.x) * marche;
	} else if (UV.x > -1.5) {
		// La dernière traîne sa boucle : la place est libre.
		VERTEX.y -= INSTANCE_CUSTOM.x * 2.72 * pow(-UV.x, 0.7);
		VERTEX.x += sin(TIME * 0.9 + UV.x * 5.0 + INSTANCE_CUSTOM.z * 9.0) * 0.10 * -UV.x * (1.0 + UV.x);
	} else if (INSTANCE_CUSTOM.y < 0.5) {
		VERTEX = vec3(0.0, 2.5, 0.0);
	}
	if (UV.x <= 0.0) VERTEX.y += 0.055 * sin(temps * 2.0 * TAU) * marche;
	ici = VERTEX;
}

void fragment() {
	if (part < 0.999 && bruit3(ici * 5.0 + 3.0) * 0.7 + hash31(floor(ici * 26.0)) * 0.3 > part * 1.02) discard;
	vec3 c = pow(max(COLOR.rgb, vec3(0.0)), vec3(2.2));
	float bord = pow(1.0 - clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0), 3.0);
	ALBEDO = c;
	ROUGHNESS = 1.0;
	EMISSION = c * (1.0 - COLOR.a) * 2.1 * fil + ciel_bas * bord * 0.05 * COLOR.a;
}
