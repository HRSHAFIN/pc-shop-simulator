shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
// Little crowns where drops hit the paving. Each one jumps to a new place when its turn is over.
#include "street.gdshaderinc"
uniform vec3 light = vec3(0.6);
varying float age;
varying float luck;

void vertex() {
	float seed = INSTANCE_CUSTOM.x * 91.7, a = street.x * 3.1 + INSTANCE_CUSTOM.y * 13.0, turn = floor(a);
	age = fract(a);
	vec3 cam = INV_VIEW_MATRIX[3].xyz, ahead = -INV_VIEW_MATRIX[2].xyz;
	vec2 mid = cam.xz + normalize(ahead.xz + 0.0001) * 4.0, r = hash2(vec2(seed, mod(turn, 977.0))) - 0.5;
	vec2 p = mid + r * 13.0;
	bool gone = INSTANCE_CUSTOM.w > street2.x || p.y < 0.55 || p.y > 15.5;
	vec3 side = normalize(INV_VIEW_MATRIX[0].xyz);
	float size = 0.055 + 0.03 * r.x;
	luck = r.y * 17.0;
	VERTEX = gone ? vec3(0.0, -50.0, 0.0) : vec3(p.x, 0.004, p.y) + side * VERTEX.x * size * 1.5 + vec3(0.0, (VERTEX.y + 0.5) * size * 1.2, 0.0);
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	// Four tiny drops that jump up and fall back.
	vec2 q = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y);
	float a = 0.0;
	for (int i = 0; i < 4; i++) {
		float r = hash1(vec2(float(i), floor(luck * 50.0)));
		vec2 at = vec2((float(i) - 1.5) * 0.5 * (0.25 + age) + (r - 0.5) * 0.2, sin(age * PI) * (0.30 + 0.55 * r));
		a += smoothstep(0.13, 0.05, length((q - at) * vec2(0.75, 1.0)));
	}
	a += smoothstep(0.16, 0.0, q.y) * smoothstep(0.9, 0.2, abs(q.x)) * (1.0 - age) * 0.5;
	ALBEDO = light;
	ALPHA = clamp(a, 0.0, 1.0) * (1.0 - age * 0.6) * 0.42;
}
