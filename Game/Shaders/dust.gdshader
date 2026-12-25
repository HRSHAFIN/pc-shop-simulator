shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_lambert, specular_disabled;
// Dust: an even grey film everywhere, a thick coat on whatever looks up, and fluff that gathers in places.
uniform sampler2D noise : repeat_enable, filter_linear_mipmap_anisotropic;
instance uniform float amount = 0.5;
instance uniform float fine = 1.0; // small things need smaller flakes
varying vec3 at;
varying vec3 up;

float around(vec3 p, vec3 w) { return texture(noise, p.zy).r * w.x + texture(noise, p.xz).r * w.y + texture(noise, p.xy).r * w.z; }

void vertex() {
	VERTEX += NORMAL * 0.0003;
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz * fine;
	up = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
	vec3 w = up * up;
	float broad = around(at * 2.7, w), spots = around(at * 8.0, w), grain = around(at * 43.0, w);
	float top = smoothstep(0.1, 0.95, up.y);
	float film = mix(0.17, 0.60, top) * (0.45 + 1.1 * broad) * (0.72 + 0.56 * grain);
	float fluff = smoothstep(0.54, 0.72, spots * 0.75 + broad * 0.25) * mix(0.07, 0.50, top) * (0.5 + grain);
	ALBEDO = mix(vec3(0.25, 0.235, 0.21), vec3(0.45, 0.43, 0.39), grain * 0.7 + 0.3 * top);
	ROUGHNESS = 1.0;
	ALPHA = clamp((film + fluff) * amount * 1.3, 0.0, 0.93);
}
