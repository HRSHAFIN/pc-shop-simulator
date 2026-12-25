shader_type spatial;
render_mode unshaded;
// The demo station's game: an endless drive through neon hills, drawn here.
uniform float light = 1.6;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }

void fragment() {
	vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y);
	p.x *= 1.78;
	float t = TIME, hz = 0.52;
	vec3 col = mix(vec3(0.95, 0.35, 0.45), vec3(0.10, 0.04, 0.28), smoothstep(hz, 1.0, p.y));
	vec2 sun = p - vec2(0.25 * sin(t * 0.07), hz + 0.16);
	float r = length(sun);
	if (r < 0.24 && fract(sun.y * 26.0 + t * 0.4) > 0.35 * (1.0 - sun.y * 4.0)) col = mix(vec3(1.0, 0.85, 0.35), vec3(1.0, 0.25, 0.5), 0.5 - sun.y * 2.0);
	for (int i = 0; i < 3; i++) {
		float k = float(i), h = hz + 0.02 + (0.17 - 0.05 * k) * noise(vec2(p.x * (2.0 + k) + t * (0.05 + 0.05 * k), k * 7.0));
		if (p.y < h) col = mix(vec3(0.30, 0.10, 0.42), vec3(0.05, 0.03, 0.14), k * 0.5);
	}
	if (p.y < hz) {
		float z = 0.16 / (hz - p.y + 0.004), bend = sin(t * 0.35) * 0.05 * z, x = (p.x - bend) * z * 1.9;
		vec2 g = abs(fract(vec2(x * 1.3, z * 2.0 + t * 5.0)) - 0.5);
		col = vec3(0.04, 0.02, 0.10) + vec3(0.1, 0.9, 0.95) * smoothstep(0.44, 0.5, max(g.x, g.y)) / (1.0 + z * 0.35);
		if (abs(x) < 0.75) { col = vec3(0.05, 0.05, 0.08); if (abs(x) > 0.68) col = vec3(1.0, 0.3, 0.55); if (abs(x) < 0.03 && fract(z * 1.2 + t * 3.0) > 0.5) col = vec3(0.95); }
	}
	vec2 c = p - vec2(0.18 * sin(t * 0.9), 0.13 + 0.004 * sin(t * 13.0));
	if (abs(c.x) < 0.17 && abs(c.y) < 0.045) col = vec3(0.08, 0.75, 0.70);
	if (abs(c.x) < 0.11 && c.y > 0.04 && c.y < 0.095) col = vec3(0.03, 0.10, 0.14);
	if (abs(abs(c.x) - 0.125) < 0.03 && abs(c.y - 0.008) < 0.014) col = vec3(1.0, 0.15, 0.20);
	if (abs(abs(c.x) - 0.13) < 0.035 && c.y < -0.03 && c.y > -0.07) col = vec3(0.02);
	if (p.x > 1.15 && p.y < 0.17 && p.y > 0.07) col = mix(col, step(fract(p.x * 22.0), 0.7) * (p.x < 1.15 + 0.45 * (0.7 + 0.25 * sin(t * 0.8)) ? vec3(1.0, 0.8, 0.3) : vec3(0.2)), 0.9);
	ALBEDO = col * light;
}
