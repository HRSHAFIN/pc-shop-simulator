shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// General surface for furniture and packaging: colour, relief and gloss maps plus light from shelf strips.
#include "shelf_light.gdshaderinc"
instance uniform vec4 shelf_frame = vec4(0.0);
instance uniform int shelf_kind = 0;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rough_tex : filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform vec3 tint : source_color = vec3(1.0);
uniform float uv_scale = 1.0;
uniform float roughness = 1.0;
uniform float rough_shift = 0.0;
uniform float metallic = 0.0;
uniform float specular = 0.5;
uniform float normal_strength = 1.0;
varying vec3 wpos;
varying vec3 wnormal;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnormal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
	vec2 uv = UV * uv_scale;
	ALBEDO = texture(albedo_tex, uv).rgb * tint;
	ROUGHNESS = clamp(texture(rough_tex, uv).r * roughness + rough_shift, 0.03, 1.0);
	METALLIC = metallic;
	SPECULAR = specular;
	NORMAL_MAP = texture(normal_tex, uv).rgb;
	NORMAL_MAP_DEPTH = normal_strength;
	EMISSION = ALBEDO * (1.0 - metallic * 0.7) * shelf_led_at(shelf_frame, shelf_kind, wpos, normalize(wnormal));
}
