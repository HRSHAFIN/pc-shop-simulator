// Light from the LED strips built into shelves. Worked out per pixel from the strip above, so it costs almost
// nothing however many shelves there are. shelf_frame: x, z of the unit and sine, cosine of its turn.
// kind: 0 none, 1 wall shelf, 2 gondola, 3 job shelf, 4 glass cabinet, 5 table, 6 bulk shelf
global uniform float shelf_leds;
// For a gaming evening: x runs through the colours, w is how much of them shows.
global uniform vec4 shelf_party;

vec3 party_colour(float led_at) {
	vec3 pink = vec3(1.0, 0.10, 0.62), violet = vec3(0.28, 0.22, 1.0), blue = vec3(0.05, 0.72, 1.0);
	float led_t = fract(led_at) * 3.0, led_f = smoothstep(0.0, 1.0, fract(led_t));
	return led_t < 1.0 ? mix(pink, violet, led_f) : led_t < 2.0 ? mix(violet, blue, led_f) : mix(blue, pink, led_f);
}

vec3 shelf_led_at(vec4 shelf_frame, int shelf_kind, vec3 wp, vec3 wn) {
	if (shelf_kind == 0) return vec3(0.0);
	float s = shelf_frame.z, c = shelf_frame.w;
	vec2 d = wp.xz - shelf_frame.xy;
	vec3 p = vec3(c * d.x - s * d.y, wp.y, s * d.x + c * d.y);
	vec3 n = vec3(c * wn.x - s * wn.z, wn.y, s * wn.x + c * wn.z);
	vec4 ys = vec4(0.5955, 1.0455, 1.4655, 1.927);
	vec2 zs = vec2(0.218, 0.12);
	float half_len = 0.56;
	if (shelf_kind == 2) { ys = vec4(0.5355, 0.9555, 1.3935, 1.3935); zs = vec2(0.370, 0.20); if (p.z < 0.0) { p.z = -p.z; n.z = -n.z; } }
	else if (shelf_kind == 3) { ys = vec4(0.6955, 1.2955, 1.981, 1.981); zs = vec2(0.225); half_len = 0.54; }
	else if (shelf_kind == 4) { ys = vec4(0.612, 1.052, 1.492, 1.918); zs = vec2(0.19); half_len = 0.40; }
	else if (shelf_kind == 5) { ys = vec4(0.857); zs = vec2(0.35); half_len = 0.72; }
	else if (shelf_kind == 6) { ys = vec4(0.7315, 1.3715, 1.969, 1.969); zs = vec2(0.245); half_len = 0.55; }
	if (p.y > ys.w) return vec3(0.0);
	float y = p.y < ys.x ? ys.x : p.y < ys.y ? ys.y : p.y < ys.z ? ys.z : ys.w;
	vec2 r = vec2((y == ys.w ? zs.y : zs.x) - p.z, y - p.y);
	float rho = max(length(r), 0.025);
	r /= rho;
	float facing = dot(vec2(n.z, n.y), r);
	float ndl = max(facing, 0.0) * 0.8 + clamp(facing * 0.5 + 0.5, 0.0, 1.0) * 0.2;
	float a = (p.x + half_len) / rho, b = (half_len - p.x) / rho;
	float ends = 0.5 * (a / sqrt(1.0 + a * a) + b / sqrt(1.0 + b * b));
	vec3 led_colour = vec3(1.0, 0.915, 0.80);
	if (shelf_party.w > 0.0) led_colour = mix(led_colour, party_colour(shelf_party.x + (shelf_frame.x + shelf_frame.y * 1.7) * 0.055 + p.y * 0.10) * 1.9, shelf_party.w);
	return led_colour * shelf_leds * ndl * max(ends, 0.0) * 0.085 / rho;
}
