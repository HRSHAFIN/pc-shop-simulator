shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Skin, clothes and painted hair. The gloss picture says what shines: eyes and lips do, skin a little, hair and cloth hardly.

uniform sampler2D color_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D normal_map : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D gloss_map : filter_linear_mipmap_anisotropic, repeat_disable, hint_default_black;
uniform float metal = 0.0; // how much the very brightest parts are metal: buckles, zips and watches

void fragment() {
	float gloss = texture(gloss_map, UV).r;
	gloss *= gloss * 0.6;
	ALBEDO = texture(color_map, UV).rgb;
	NORMAL_MAP = texture(normal_map, UV).rgb;
	NORMAL_MAP_DEPTH = 0.85;
	ROUGHNESS = mix(0.93, 0.14, pow(clamp(gloss * 2.0, 0.0, 1.0), 0.55));
	SPECULAR = clamp(0.10 + gloss * 2.0, 0.0, 0.5);
	METALLIC = metal * smoothstep(0.24, 0.45, gloss);
}
