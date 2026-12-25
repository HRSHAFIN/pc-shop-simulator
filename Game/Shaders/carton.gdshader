shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Closed delivery cartons: kraft board, tape along the seam and a printed label on every side.
// One that was dropped on the way has a corner pushed in, with folds and torn board around it.
#include "shelf_light.gdshaderinc"

uniform sampler2D kraft : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D kraft_nor : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D labels : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec2 grid = vec2(8.0, 13.0);
varying flat vec3 v_size;
varying flat int v_layer;
varying flat float v_crushed;
varying float v_blow;
varying vec3 lpos;
varying vec3 lnor;

float hash(vec3 p) { p = fract(p * 0.3183099 + vec3(0.71, 0.113, 0.419)); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
	vec3 i = floor(x), f = fract(x);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

void vertex() {
	v_size = COLOR.rgb;
	v_layer = int(COLOR.a + 0.5);
	v_crushed = mod(INSTANCE_CUSTOM.w, 2.0);
	v_blow = 0.0;
	VERTEX = VERTEX * 2.0 * (v_size * 0.5 - (vec3(1.0) - abs(NORMAL)) * 0.004);
	lpos = VERTEX;
	lnor = NORMAL;
	if (v_crushed > 0.5) {
		// The same corner and reach as in OpenCarton.Blow.
		float seed = fract(COLOR.a * 0.137);
		vec3 side = vec3(seed < 0.5 ? 1.0 : -1.0, 1.0, fract(seed * 7.0) < 0.5 ? 1.0 : -1.0);
		float reach = clamp(0.62 * min(v_size.x, min(v_size.y, v_size.z)), 0.10, 0.24);
		vec3 away = VERTEX - side * v_size * 0.5;
		float far = length(away) / reach;
		v_blow = exp(-far * far * 1.6);
		float folds = noise(VERTEX * 34.0 + seed * 40.0) - 0.5;
		VERTEX -= side * (v_blow * reach * 0.34 + folds * v_blow * 0.030);
		// The board next to it is no longer flat either; the edges stay where they are.
		vec3 in_face = (vec3(1.0) - abs(lpos) / (v_size * 0.5)) * (vec3(1.0) - abs(NORMAL)) + abs(NORMAL);
		float inside = clamp(min(in_face.x, min(in_face.y, in_face.z)) * 4.0, 0.0, 1.0);
		VERTEX -= NORMAL * inside * noise(lpos * 8.0 + seed * 20.0) * 0.014;
	}
}

// How much of a pixel lies inside something that ends at 0.
float cover(float inside, float pixel) { return clamp(inside / max(pixel, 1e-6) + 0.5, 0.0, 1.0); }

void fragment() {
	vec3 an = abs(lnor);
	bool side_x = an.x > an.z;
	vec2 uv = an.y > 0.7 ? lpos.xz : vec2(side_x ? -lpos.z * sign(lnor.x) : lpos.x * sign(lnor.z), -lpos.y);
	float id = float(v_layer);
	vec3 c = texture(kraft, uv / 0.5 + vec2(fract(id * 0.37), fract(id * 0.61))).rgb;
	float rough = 0.86;
	NORMAL_MAP = texture(kraft_nor, uv / 0.5).rgb;
	NORMAL_MAP_DEPTH = 0.7;
	vec3 h = v_size * 0.5, pix = fwidth(lpos);
	vec2 ux = dFdx(uv), uy = dFdy(uv);
	float tape = cover(0.026 - abs(lpos.z), pix.z);
	if (an.y > 0.7) {
		float seam = smoothstep(0.0022, 0.0008, abs(lpos.z));
		c *= 1.0 - 0.6 * seam;
		c = mix(c, vec3(0.62, 0.44, 0.25), 0.72 * tape); rough = mix(rough, 0.30, tape);
	} else {
		float across = side_x ? h.z : h.x, y = lpos.y;
		tape *= side_x ? cover(0.065 - h.y + y, pix.y) : 0.0;
		c = mix(c, vec3(0.62, 0.44, 0.25), 0.72 * tape); rough = mix(rough, 0.30, tape);
		// The label sits in the lower right corner, as large as the side allows.
		float w = min(0.21, min(across * 1.5, (v_size.y - 0.03) * 1.6)), l = w * 0.625;
		vec2 wl = vec2(w, l), q = (uv - vec2(across - 0.018 - w, h.y - 0.018 - l)) / wl;
		vec2 gx = ux / wl, gy = uy / wl, step_q = abs(gx) + abs(gy);
		float on = cover(0.5 - abs(q.x - 0.5), step_q.x) * cover(0.5 - abs(q.y - 0.5), step_q.y);
		if (on > 0.0) {
			vec2 rim = min(step_q * 0.5 + 0.004, vec2(0.45));
			c = mix(c, textureGrad(labels, (vec2(mod(id, grid.x), floor(id / grid.x)) + clamp(q, rim, 1.0 - rim)) / grid, gx / grid, gy / grid).rgb, on);
			rough = mix(rough, 0.55, on);
			NORMAL_MAP_DEPTH = mix(0.7, 0.15, on);
		}
	}
	if (v_crushed > 0.5) {
		// Every fold catches the light on its own.
		vec3 facet = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)));
		facet *= dot(facet, NORMAL) < 0.0 ? -1.0 : 1.0;
		NORMAL = normalize(mix(NORMAL, facet, smoothstep(0.02, 0.12, v_blow)));
		float grain = noise(lpos * 90.0), torn = smoothstep(0.80, 0.86, v_blow + (grain - 0.5) * 0.35);
		c *= 1.0 - 0.28 * smoothstep(0.10, 0.75, v_blow) * (0.55 + 0.45 * noise(lpos * 30.0));
		// Where the outer paper is gone the waves of the board show, unless they are too fine to see.
		float wave = dot(lpos, vec3(1.0, 0.0, 1.0)) * 150.0, fine = clamp(1.6 - 3.0 * fwidth(wave), 0.0, 1.0);
		c = mix(c, mix(vec3(0.27, 0.165, 0.085), vec3(0.35, 0.22, 0.12), 0.5 + 0.5 * sin(wave * TAU) * fine) * (0.8 + 0.3 * grain), torn);
		rough = mix(rough, 0.95, torn);
	}
	ALBEDO = c;
	ROUGHNESS = rough;
	SPECULAR = 0.35;
}
