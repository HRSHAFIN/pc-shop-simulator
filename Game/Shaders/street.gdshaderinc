// Shared by everything outside. Both values are set in Daylight.cs.
global uniform vec4 street; // seconds, how wet, how much snow, how dark (0 day, 1 night)
global uniform vec4 street2; // rain now, hour of the day, wind, lightning
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;

float hash1(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec2 hash2(vec2 p) { vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return fract((q.xx + q.yz) * q.zy); }

// Slope of the rings that drops make on standing water.
vec2 rings(vec2 p, float t) {
	vec2 sum = vec2(0.0);
	for (int i = 0; i < 2; i++) {
		vec2 q = p * (3.1 + float(i) * 1.7) + float(i) * 7.3, cell = floor(q);
		vec2 r = hash2(cell); float a = t * 1.3 + r.x * 5.0, age = fract(a);
		vec2 c = hash2(cell + floor(a) * 0.37) * 0.5 + 0.25, v = fract(q) - c;
		float l = length(v), e = l - age * 0.42;
		sum += v / max(l, 0.01) * sin(e * 52.0) * exp(-abs(e) * 24.0) * (1.0 - age) * step(0.25, r.y);
	}
	return sum;
}
