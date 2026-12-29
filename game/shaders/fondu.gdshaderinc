// Changement de forme du décor : dans la bande où deux formes d'un même objet se croisent, l'une s'efface point par point pendant
// que l'autre paraît, selon la distance. Compilé seulement dans les matières de fondu (FONDU) ; ailleurs, rien n'est ajouté.
instance uniform vec2 fondu = vec2(0.0, 1.0); // distance du changement ; +1 : forme de près, -1 : forme suivante
varying flat float fondu_part;

float fondu_grain(vec2 f) { return fract(52.9829189 * fract(dot(floor(f), vec2(0.06711056, 0.00583715)))); }
