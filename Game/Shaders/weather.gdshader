shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Falling rain or snow around the viewer, only between the house fronts. Nothing is simulated: every drop follows a fixed line and wraps around.
#include "street.gdshaderinc"
uniform bool flakes = false;
uniform vec3 light = vec3(0.6);
varying float fade;

void vertex() {
	vec3 seed = INSTANCE_CUSTOM.xyz, box = flakes ? vec3(20.0, 9.0, 20.0) : vec3(24.0, 11.0, 24.0);
	float t = street.x;
	vec3 cam = INV_VIEW_MATRIX[3].xyz, ahead = -INV_VIEW_MATRIX[2].xyz;
	vec3 mid = cam + normalize(vec3(ahead.x, 0.0, ahead.z) + 0.0001) * box.x * 0.32 + vec3(0.0, 1.5, 0.0);
	vec3 fall = flakes ? vec3(street2.z * 1.1 + 0.15, -1.05 - seed.x * 0.5, 0.12) : vec3(street2.z * 2.2 + 0.3, -8.6 - seed.x * 2.0, 0.3);
	vec3 p = seed.zxy * box * vec3(1.0, 7.0, 1.0) + fall * t;
	if (flakes) p += vec3(sin(t * 1.3 + seed.x * 40.0), 0.0, cos(t * 1.1 + seed.y * 40.0)) * 0.22;
	p = mod(p - mid + box * 0.5, box) + mid - box * 0.5;
	bool gone = INSTANCE_CUSTOM.w > (flakes ? street.z * street2.x : street2.x) || p.z < 0.25 || p.z > 15.75 || p.y < 0.0;
	// Awnings, signs and ledges keep the strip along the fronts dry.
	if (p.z < 0.45 && p.y < 3.4) gone = true;
	vec3 to = normalize(cam - p), dir = normalize(fall), side = normalize(cross(dir, to));
	float far = distance(cam, p);
	vec3 w = flakes ? p + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * (0.0085 + seed.y * 0.0085)
		: p + side * VERTEX.x * max(0.0040, far * 0.0013) - dir * (VERTEX.y + 0.5) * (0.26 + seed.y * 0.22);
	fade = smoothstep(0.35, flakes ? 2.2 : 1.2, far) * smoothstep(box.x * 0.82, box.x * 0.5, far);
	VERTEX = gone ? vec3(0.0, -50.0, 0.0) : w;
	NORMAL = to;
}

void fragment() {
	vec2 q = UV * 2.0 - 1.0;
	float a = flakes ? smoothstep(1.0, 0.25, length(q)) * 0.92 : (1.0 - q.x * q.x) * smoothstep(1.0, 0.2, abs(q.y)) * 0.55;
	ALBEDO = light;
	ALPHA = a * fade;
}
