// Lumière du ciel repliée par les vagues et projetée sur ce qui est sous l'eau. « q » : plan du sol (m) ; « prof » : profondeur (m).
float caustiques(vec2 q, float prof) {
	if (prof < 0.12 || prof > 30.0) return 0.0;
	// Le motif suit la lumière, donc glisse avec la profondeur ; il grandit et se brouille en descendant.
	vec2 p = mod((q + vec2(0.8, -1.0) * prof) * 6.2831853 / mix(6.5, 11.0, smoothstep(1.0, 18.0, prof)), 6.2831853) - 250.0;
	vec2 i = p;
	float c = 1.0;
	for (int n = 0; n < 4; n++) {
		float t = TIME * 0.55 * (1.0 - 3.5 / float(n + 1));
		i = p + vec2(cos(t - i.x) + sin(t + i.y), sin(t - i.y) + cos(t + i.x));
		c += 1.0 / length(vec2(p.x / (sin(i.x + t) / 0.005), p.y / (cos(i.y + t) / 0.005)));
	}
	c = 1.17 - pow(c / 4.0, 1.4);
	return min(pow(abs(c), 8.0), 1.6) * smoothstep(0.12, 0.9, prof) * exp(-prof * 0.13);
}
