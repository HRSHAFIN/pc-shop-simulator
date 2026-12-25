shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, unshaded;
// The blur of running fan blades, with a coloured ring when the fan has lights.
instance uniform vec4 glow : source_color = vec4(0.0);

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p), a = atan(p.y, p.x);
	float ring = smoothstep(0.28, 0.32, r) * (1.0 - smoothstep(0.94, 0.98, r));
	float s = 0.5 + 0.5 * sin(a * 9.0 + r * 3.0 - TIME * 23.0);
	float t = 0.5 + 0.5 * sin(a * 5.0 - r * 2.0 + TIME * 9.0);
	ALBEDO = mix(vec3(0.028, 0.030, 0.034) + 0.035 * s, glow.rgb * (0.55 + 0.45 * t), glow.a * 0.65);
	ALPHA = ring * mix(0.62, 0.80, s);
}
