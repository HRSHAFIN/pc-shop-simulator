shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Fronts, kerbs and everything else in the street: stains, rain and snow on top of a normal surface.
#include "street.gdshaderinc"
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
uniform float own = 1.0; // 1: colours of the picture, 0: only its light and dark detail
uniform float stains = 1.0;
uniform vec3 glow : source_color = vec3(0.0);
varying vec3 wpos;
varying vec3 wn;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wn = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
	vec2 uv = UV * uv_scale;
	vec3 pic = texture(albedo_tex, uv).rgb;
	float mean = dot(textureLod(albedo_tex, uv, 12.0).rgb, vec3(0.299, 0.587, 0.114));
	vec3 c = mix(vec3(mix(1.0, clamp(dot(pic, vec3(0.299, 0.587, 0.114)) / max(mean, 0.02), 0.4, 1.7), 0.6)), pic, own) * tint;
	vec2 at = vec2(wpos.x + wpos.z, wpos.y);
	float wide = texture(noise, at * 0.047).b, streak = texture(noise, vec2(at.x * 0.55, at.y * 0.035)).g;
	c *= mix(1.0, mix(0.84, 1.08, wide) * mix(0.90, 1.05, streak) * mix(0.74, 1.0, smoothstep(0.0, 1.0, wpos.y + (wide - 0.5) * 0.8)), stains);
	float r = clamp(texture(rough_tex, uv).r * roughness + rough_shift, 0.03, 1.0);
	float open = clamp(wn.y * 0.9 + 0.28, 0.0, 1.0), wet = street.y * open;
	c *= mix(1.0, 0.62, wet * (1.0 - metallic));
	r = mix(r, 0.16, wet * 0.75);
	float snow = street.z * smoothstep(0.32, 0.62, wn.y + (wide - 0.5) * 0.45);
	c = mix(c, vec3(0.83, 0.87, 0.92), snow);
	ALBEDO = c;
	ROUGHNESS = mix(r, 0.7, snow);
	METALLIC = metallic * (1.0 - snow);
	SPECULAR = specular;
	NORMAL_MAP = texture(normal_tex, uv).rgb;
	NORMAL_MAP_DEPTH = normal_strength * (1.0 - snow * 0.8);
	EMISSION = glow * street.w * pic;
	// Less sky reaches the lower floors of a street.
	AO = mix(0.84, 1.0, clamp(wpos.y / 11.0, 0.0, 1.0));
	AO_LIGHT_AFFECT = 0.0;
}
