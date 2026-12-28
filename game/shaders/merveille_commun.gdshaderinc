// Rythme des geysers, commun au jet et à sa vapeur.
uniform float toujours = 0.0;

// Force du jet à un instant : montée brusque, tenue, puis déclin.
float eruption(float t, float periode, float phase) {
	float c = fract(t / periode + phase) * periode;
	float d = 4.5 + periode * 0.07;
	return max(smoothstep(0.0, 1.4, c) * smoothstep(d, d - 2.8, c), toujours);
}

// Vapeur : elle suit le jet et s'attarde.
float bouffee(float t, float periode, float phase) {
	float c = fract(t / periode + phase) * periode;
	float d = 4.5 + periode * 0.07;
	return max(smoothstep(0.4, 3.0, c) * smoothstep(d + 7.0, d - 0.5, c), toujours);
}
