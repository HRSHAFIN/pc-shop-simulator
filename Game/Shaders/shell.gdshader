shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Walls, floors and ceilings. Bounced light comes from three baked layers mixed by the time of day and the
// light switches. Direct light and shadows stay live, so furniture and people still ground themselves.

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rough_tex : filter_linear_mipmap_anisotropic, repeat_enable, hint_default_white;
uniform sampler2D lm_sales : filter_linear, repeat_disable, hint_default_black;
uniform sampler2D lm_back : filter_linear, repeat_disable, hint_default_black;
uniform sampler2D lm_day : filter_linear, repeat_disable, hint_default_black;
uniform vec3 tint : source_color = vec3(1.0);
uniform float tint_mix = 0.0;
uniform float uv_scale = 1.0;
uniform float rough_scale = 1.0;
uniform float rough_shift = 0.0;
uniform float normal_strength = 1.0;
uniform float specular = 0.5;
uniform float lamp_gain = 1.0;
uniform float day_gain = 1.0;
global uniform vec3 lamps_sales;
global uniform vec3 lamps_back;
global uniform vec4 skylight : source_color;
global uniform vec4 shelf_party;
uniform float cut = 99.0;
varying float high;

void vertex() { high = (MODEL_MATRIX * vec4(VERTEX, 1.0)).y; }

void fragment() {
	//CUT if (high > cut) discard;
	vec2 uv = UV * uv_scale;
	vec3 tex = texture(albedo_tex, uv).rgb;
	// Keep the texture's light and dark detail when it is tinted.
	float lum = dot(tex, vec3(0.299, 0.587, 0.114));
	float mean = dot(textureLod(albedo_tex, uv, 12.0).rgb, vec3(0.299, 0.587, 0.114));
	ALBEDO = mix(tex * tint, tint * clamp(lum / max(mean, 0.02), 0.5, 1.6), tint_mix);
	ROUGHNESS = clamp(texture(rough_tex, uv).r * rough_scale + rough_shift, 0.03, 1.0);
	NORMAL_MAP = texture(normal_tex, uv).rgb;
	NORMAL_MAP_DEPTH = normal_strength;
	SPECULAR = specular;
	vec3 light = (texture(lm_sales, UV2).rgb * lamps_sales + texture(lm_back, UV2).rgb * lamps_back) * lamp_gain
		+ texture(lm_day, UV2).rgb * skylight.rgb * skylight.a * day_gain;
	// White balance, as a camera would do: keep a hint of the bounce colour, not all of it.
	light = mix(vec3(dot(light, vec3(0.2126, 0.7152, 0.0722))), light, 0.35);
	// On a gaming evening the lamps of the sales rooms are coloured, and so is what the walls throw back.
	if (shelf_party.w > 0.0) light *= mix(vec3(1.0), vec3(0.98, 0.52, 1.75), shelf_party.w * clamp(texture(lm_sales, UV2).g * lamps_sales.g * lamp_gain / max(light.g, 1e-4), 0.0, 1.0));
	IRRADIANCE = vec4(light, 1.0);
}
