shader_type sky;
// Sky with drifting clouds, sun, moon and stars. Colours come from Daylight.cs.
// The clock is a global value on purpose: it moves the clouds without computing the light of the sky again.
global uniform vec4 street; // seconds, wet, snow, night
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform vec3 zenith = vec3(0.13, 0.32, 0.74);
uniform vec3 horizon = vec3(0.6, 0.74, 0.88);
uniform vec3 horizon_away = vec3(0.4, 0.5, 0.65); // the side of the sky the sun is not on
uniform vec3 ground = vec3(0.2, 0.2, 0.19);
uniform vec3 sun_dir = vec3(0.0, 0.8, 0.6);
uniform vec3 sun_colour = vec3(1.0);
uniform vec3 cloud_light = vec3(1.0);
uniform vec3 cloud_dark = vec3(0.5);
uniform float cover = 0.2;
uniform float stars = 0.0;
uniform float flash = 0.0;

float heap(vec2 p) { return texture(noise, p).r * 0.76 + texture(noise, p * 3.7 + vec2(0.37, 0.11)).g * 0.24; }
float hash(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }

void sky() {
	vec3 d = EYEDIR;
	float up = max(d.y, 0.0);
	float facing = dot(normalize(d.xz + 0.0001), normalize(sun_dir.xz + 0.0001)) * 0.5 + 0.5;
	vec3 rim = mix(horizon_away, horizon, facing * facing);
	vec3 c = mix(rim, zenith, pow(smoothstep(0.0, 0.85, up), 0.62));
	float s = max(dot(d, sun_dir), 0.0);
	float open = 1.0 - smoothstep(0.35, 0.9, cover);
	c += sun_colour * (pow(s, 6.0) * 0.07 + pow(s, 90.0) * 0.30) * open;
	if (stars > 0.01 && up > 0.0) {
		vec3 q = d * 190.0, cell = floor(q);
		float h = hash(cell);
		if (h > 0.9965) c += vec3(0.9, 0.95, 1.0) * stars * smoothstep(0.42, 0.0, length(fract(q) - 0.5)) * (h - 0.9965) * 300.0 * smoothstep(0.02, 0.25, up);
		vec3 moon = normalize(vec3(-0.34, 0.60, 0.72));
		float m = dot(d, moon);
		c += vec3(0.75, 0.82, 0.95) * stars * (smoothstep(0.99955, 0.99965, m) * (0.8 + 0.5 * texture(noise, d.xy * 9.0).b) * 1.6 + pow(max(m, 0.0), 700.0) * 0.10);
	}
	if (!AT_CUBEMAP_PASS) c += sun_colour * smoothstep(0.99985, 0.99996, s) * 40.0 * open;
	if (up > 0.015) {
		vec2 p = d.xz / (up + 0.13) * 0.052 + street.x * vec2(0.0004, 0.00016);
		float n = heap(p), edge = mix(0.70, 0.20, cover);
		float den = smoothstep(edge, edge + mix(0.20, 0.34, cover), n);
		vec2 to = normalize(sun_dir.xz + vec2(0.001)) * 0.016;
		float lit = clamp(0.55 + (n - heap(p + to)) * 3.2, 0.0, 1.0) * mix(1.0, 0.72, den);
		vec3 cc = mix(cloud_dark, cloud_light, lit) + sun_colour * pow(s, 14.0) * 0.35 * (1.0 - den) * open;
		c = mix(c, mix(cc, rim, smoothstep(0.20, 0.015, up) * 0.75), den * smoothstep(0.015, 0.09, up) * 0.96);
	}
	c = mix(c, ground, smoothstep(0.0, -0.05, d.y));
	COLOR = c + vec3(0.75, 0.82, 1.0) * flash * (0.35 + 0.65 * up);
}
