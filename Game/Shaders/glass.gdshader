shader_type spatial;
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, specular_schlick_ggx, shadows_disabled;
// Panes of the shop front. The street side and the shop side are drawn apart, because each mirrors its own surroundings.
// In the rain the street side carries drops that can be seen from both sides.
#include "street.gdshaderinc"
uniform bool street_side = false;
global uniform vec4 skylight : source_color;
varying vec3 wpos;
varying vec3 wn;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wn = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

// Drops as small bumps: xy slope, z how much of the pane they cover.
vec3 drops(vec2 p, float t) {
	vec3 sum = vec3(0.0);
	for (int i = 0; i < 2; i++) { // resting drops
		float size = i == 0 ? 0.034 : 0.017;
		vec2 q = p / size + float(i) * 11.0, cell = floor(q), r = hash2(cell);
		vec2 v = fract(q) - 0.5 - (r - 0.5) * 0.55;
		float R = 0.08 + 0.24 * hash1(cell + 5.1) * step(0.45, hash1(cell + 9.7)), l = length(v * vec2(1.0, 0.86));
		float m = smoothstep(R, R * 0.7, l);
		sum = mix(sum, vec3(v / max(R, 0.02), 1.0), m);
	}
	// Drops that run down and leave a wet line.
	vec2 q = vec2(p.x / 0.085, p.y / 0.9);
	float col = floor(q.x), r = hash1(vec2(col, 3.0));
	float fall = t * (0.10 + 0.16 * r) + r * 9.0, y = fract(q.y + fall), stop = 0.12 * sin(fall * 9.0);
	float x = fract(q.x) - 0.5 + 0.16 * sin(p.y * 21.0 + r * 30.0) * 0.5;
	float head = smoothstep(0.17, 0.10, length(vec2(x, (y - 0.12 + stop * 0.2) * 9.0))), tail = smoothstep(0.07, 0.02, abs(x)) * smoothstep(0.12, 0.16, y) * smoothstep(0.75, 0.2, y);
	if (r > 0.45) { sum = mix(sum, vec3(x / 0.17, (y - 0.12) * 6.0, 1.0), head); sum.z = max(sum.z, tail * 0.35); }
	return sum;
}

void fragment() {
	bool out_face = wn.z > 0.5 && wpos.z > -0.12;
	if (out_face != street_side) discard;
	bool wet = street_side && street2.x > 0.05 && street.z < 0.1;
	if (!FRONT_FACING && !wet) discard;
	ALBEDO = vec3(0.0);
	ROUGHNESS = 0.02;
	SPECULAR = 0.5;
	float a = FRONT_FACING ? 0.035 : 0.0;
	vec3 shine = vec3(0.0);
	if (wet) {
		vec3 d = drops(wpos.xy, street.x) * clamp(street2.x * 1.4, 0.0, 1.0);
		d.z *= smoothstep(7.0, 3.0, distance(wpos, CAMERA_POSITION_WORLD)); // from far away they would only flicker
		vec3 sky = skylight.rgb * (0.06 + skylight.a * 0.55);
		a += d.z * 0.26 * smoothstep(-0.4, 0.9, d.y);
		shine = sky * d.z * smoothstep(0.2, -0.9, d.y) * 0.42;
		if (FRONT_FACING) NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(d.x, d.y, 0.0, 0.0)).xyz * 0.55 * d.z);
	}
	if (!FRONT_FACING) { SPECULAR = 0.0; ROUGHNESS = 1.0; }
	EMISSION = shine;
	ALPHA = a;
	PREMUL_ALPHA_FACTOR = 1.0;
}
