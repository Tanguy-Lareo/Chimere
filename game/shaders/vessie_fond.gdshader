// Paroi du fond d'une vessie, vue par transparence : voir vessie.gdshader.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, depth_prepass_alpha, cull_front, diffuse_burley, specular_schlick_ggx;
#define FOND
#include "vessie.gdshaderinc"
