// Membrane d'une vessie (pièce « Vessie1 ») : une peau mince qu'on traverse du regard. L'alpha des couleurs dit l'épaisseur ; 1 : opaque (nervures, ponte).
// Dessinée deux fois : la paroi du fond (vessie_fond.gdshader), puis celle de devant.
shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_back, diffuse_burley, specular_schlick_ggx;
#include "vessie.gdshaderinc"
