shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Windows of the houses. Behind the glass of a flat is a small room that exists only here: walls, furniture shapes and curtains, lit in the evening.
// Behind the windows of a shop stand three pictures (ArtSource/scripts/shopwindows.py): the display, the middle of the room and its back wall.
#include "street.gdshaderinc"
uniform sampler2DArray shops : source_color, filter_linear_mipmap, repeat_disable;
const int LINE[16] = { 0, 1, 2, 3, 4, 0, 0, 5, 6, 7, 8, 9, 0, 10, 0, 0 }; // row of the sign: row of the pictures
const vec3 GROUND[16] = { vec3(0.16, 0.09, 0.05), vec3(0.24, 0.15, 0.09), vec3(0.13, 0.07, 0.04), vec3(0.24, 0.22, 0.19), vec3(0.30, 0.24, 0.18), vec3(0.2), vec3(0.2), vec3(0.09, 0.06, 0.04), vec3(0.08, 0.04, 0.025), vec3(0.24, 0.12, 0.07), vec3(0.10, 0.055, 0.03), vec3(0.20, 0.19, 0.18), vec3(0.2), vec3(0.38, 0.27, 0.15), vec3(0.2), vec3(0.2) };
const float CLOSES[16] = { 22.0, 19.0, 20.5, 20.0, 19.5, 20.0, 20.0, 21.0, 25.0, 23.4, 19.0, 19.5, 20.0, 19.2, 20.0, 20.0 };
varying vec3 wpos;
varying vec3 wn;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wn = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

vec3 warm(float r) { return mix(vec3(1.0, 0.66, 0.34), vec3(1.0, 0.86, 0.66), r); }

void fragment() {
	float rnd = UV2.x, kind = 1.0 - UV2.y, night = street.w, hour = street2.y;
	vec2 p = vec2(UV.x, 1.0 - UV.y);
	vec3 v = normalize(wpos - CAMERA_POSITION_WORLD), right = normalize(cross(vec3(0.0, 1.0, 0.0), wn));
	vec3 d = vec3(dot(v, right), v.y, -dot(v, wn));
	d.z = max(d.z, 0.02);
	d.xy = mix(d.xy, vec2(0.002) * (step(0.0, d.xy) * 2.0 - 1.0), lessThan(abs(d.xy), vec2(0.002))); // no division by zero at eye level
	bool home = kind < 0.15, shop = kind > 0.15 && kind < 0.35, paper = kind > 0.35 && kind < 0.55;
	vec3 surface = vec3(0.0), e = vec3(0.0);
	vec2 dx = dFdx(p), dy = dFdy(p);
	if (shop) {
		const float high = 3.0, deep = 4.1;
		int row = int(rnd); float wide = fract(rnd) * 16.0, page = float(LINE[row] * 3);
		vec2 size = vec2(1.0 / wide, 1.0 / high), px = vec2(textureSize(shops, 0).xy) * size;
		float far = length(wpos - CAMERA_POSITION_WORLD), grain = max(length(dx * px), length(dy * px));
		float tx = ((d.x > 0.0 ? wide : 0.0) - p.x) / d.x, ty = ((d.y > 0.0 ? high : 0.0) - p.y) / d.y, tz = deep / d.z, t = min(tx, min(ty, tz));
		vec3 h = vec3(p, 0.0) + d * t;
		vec3 c;
		if (t == ty) c = d.y > 0.0 ? vec3(0.46, 0.42, 0.36) : GROUND[row] * (0.75 + 0.5 * exp(-abs(h.z - 1.6)));
		else c = textureLod(shops, vec3(t == tx ? (d.x > 0.0 ? 0.995 : 0.005) : h.x * size.x, 1.0 - h.y * size.y, page + 2.0), t == tx ? 4.0 : log2(max(grain * (1.0 + tz / far), 0.01))).rgb * (t == tx ? 0.8 : 1.0);
		vec4 one = vec4(0.0);
		for (int i = 1; i >= 0; i--) {
			float z = i == 1 ? 2.0 : 0.5;
			vec2 q = (p + d.xy / d.z * z) * size;
			one = textureLod(shops, vec3(q.x, 1.0 - q.y, page + float(i)), log2(max(grain * (1.0 + z / d.z / far), 0.01)));
			one.a *= step(0.0, min(min(q.x, 1.0 - q.x), min(q.y, 1.0 - q.y)));
			c = mix(c, one.rgb, one.a);
		}
		float open = step(hour, CLOSES[row]) * step(7.5, hour);
		e = c * mix(0.022 + 0.05 * (1.0 - night), mix(0.42, 0.95, night), open);
		surface = one.rgb * one.a * 0.30; // the display also stands in the light of the street
	} else {
		float hw = 1.7, lo = -0.85, hi = 1.85, deep = 3.6;
		// Where the line of sight meets a wall of the room.
		float tx = ((d.x > 0.0 ? hw : -hw) - p.x) / d.x, ty = ((d.y > 0.0 ? hi : lo) - p.y) / d.y, tz = deep / d.z;
		float t = min(tx, min(ty, tz));
		vec3 h = vec3(p, 0.0) + d * t;
		float r2 = fract(rnd * 17.31), r3 = fract(rnd * 53.7), r4 = fract(rnd * 91.3);
		vec3 c = mix(vec3(0.62, 0.55, 0.45), mix(vec3(0.45, 0.52, 0.55), vec3(0.66, 0.60, 0.52), r3), r2);
		if (t == ty) c = d.y > 0.0 ? vec3(0.75) : vec3(0.24, 0.17, 0.11);
		else if (t == tz) {
			// A picture, a shelf or a wardrobe on the far wall.
			vec2 a = abs(h.xy - vec2(mix(-0.8, 0.8, r2), 0.75)) - vec2(0.38, 0.28);
			if (max(a.x, a.y) < 0.0) c = mix(vec3(0.20, 0.27, 0.32), vec3(0.55, 0.30, 0.18), r4) * (0.8 + 0.4 * texture(noise, h.xy * 0.4 + rnd).r);
			if (h.x * (r4 - 0.5) > 0.35 && h.y < 1.25) c = vec3(0.27, 0.18, 0.11) * (abs(fract(h.x * 1.6) - 0.5) < 0.02 ? 0.6 : 1.0);
		}
		// Light inside: from the window by day, from a lamp in the evening. Every flat has its own habits.
		float on = step(r3 * 0.95, night * 0.75) * step(hour, 21.6 + r2 * 3.0) * night;
		vec3 lamp_at = vec3(0.0, hi - 0.35, deep * 0.45), lamp = warm(r4) * 1.35;
		e = c * (vec3(0.05, 0.055, 0.06) * (1.0 - night) * (0.4 + 0.6 * exp(-h.z * 0.6)) + lamp * on / (0.55 + dot(h - lamp_at, h - lamp_at) * 0.38));
		if (r2 > 0.4) { vec3 b = lamp_at - vec3(p, 0.0); e += lamp * smoothstep(0.12, 0.09, length(b - d * dot(b, d))) * on * 1.6; } // the lamp itself
		if (home) {
			// Curtains: open at the sides, sometimes closed, sometimes thin white cloth over the lower part.
			float half_w = 0.46, drawn = r4 > 0.86 ? 0.0 : mix(0.20, 0.34, r2), fold = 0.72 + 0.28 * sin(p.x * 46.0 + sin(p.y * 2.0) * 0.8);
			vec3 cloth = r3 < 0.5 ? vec3(0.62, 0.59, 0.53) : r3 < 0.7 ? vec3(0.40, 0.18, 0.14) : r3 < 0.86 ? vec3(0.17, 0.27, 0.33) : vec3(0.44, 0.40, 0.22);
			float cur = smoothstep(drawn - 0.01, drawn + 0.01, abs(p.x));
			surface = mix(vec3(0.0), cloth * fold * 0.42, cur);
			e = mix(e, cloth * fold * lamp * 0.30 * on, cur);
			if (r2 < 0.35) { float net = 0.62 * smoothstep(0.98, 0.94, p.y); surface = mix(surface, vec3(0.42) * (0.85 + 0.15 * sin(p.x * 90.0)), net * (1.0 - cur)); e = mix(e, vec3(0.75, 0.68, 0.55) * lamp * 0.35 * on, net * (1.0 - cur)); }
		} else if (paper) {
			float seam = min(abs(fract(p.x * 0.72 + 0.5) - 0.5), abs(fract(p.y * 0.80 + floor(p.x * 0.72 + 0.5) * 0.37) - 0.5));
			surface = vec3(0.46, 0.35, 0.23) * (0.80 + 0.30 * texture(noise, p * 0.6 + rnd).r) * mix(0.72, 1.0, smoothstep(0.004, 0.012, seam)); e = vec3(0.0);
		} else {
			float blind = 0.6 + 0.4 * sin(p.y * 120.0); surface = vec3(0.34, 0.36, 0.37) * blind; e = vec3(0.10, 0.12, 0.13) * night * blind;
		}
	}
	ALBEDO = surface;
	EMISSION = e + vec3(0.75, 0.82, 1.0) * street2.w * 0.02;
	ROUGHNESS = paper ? 0.12 : 0.045;
	SPECULAR = 0.62;
	METALLIC = 0.0;
}
