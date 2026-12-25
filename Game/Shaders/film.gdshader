shader_type spatial;
render_mode unshaded;
// Product films on the wall screen: slow zoom and cross-fade between pictures.
uniform sampler2D a : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D b : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D c : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D d : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D e : source_color, filter_linear_mipmap_anisotropic;
uniform float light = 1.35;

vec3 frame(int i, vec2 uv, float t) {
	uv = (uv - 0.5) / (1.0 + 0.07 * t) + 0.5;
	i = i % 5;
	return i == 0 ? texture(a, uv).rgb : i == 1 ? texture(b, uv).rgb : i == 2 ? texture(c, uv).rgb : i == 3 ? texture(d, uv).rgb : texture(e, uv).rgb;
}

void fragment() {
	float t = TIME / 7.0;
	int i = int(t);
	float f = fract(t);
	ALBEDO = mix(frame(i, UV, f), frame(i + 1, UV, 0.0), smoothstep(0.88, 1.0, f)) * light;
}
