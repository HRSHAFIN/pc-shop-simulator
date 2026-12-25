shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// Leaf cards of trees and balcony plants. Light shines through them, the wind moves them, and in snow most are gone.
#include "street.gdshaderinc"
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 crown = vec3(0.0, 3.6, 0.0);
uniform float round_light = 1.0;
uniform float sway = 1.0;
varying float shade;
varying float rnd;

void vertex() {
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	rnd = UV2.x;
	float t = street.x, gust = 0.55 + 0.45 * sin(t * 0.31 + w.x * 0.12), a = (0.35 + street2.z) * gust * sway;
	float high = round_light > 0.5 ? clamp((VERTEX.y - 1.4) / 4.0, 0.0, 1.0) : 0.3;
	VERTEX.x += (sin(t * 1.1 + w.z * 0.35) * 0.035 * high + sin(t * 3.7 + rnd * 40.0 + w.y * 2.0) * 0.012) * a;
	VERTEX.z += (cos(t * 0.9 + w.x * 0.30) * 0.026 * high + cos(t * 4.3 + rnd * 60.0) * 0.012) * a;
	VERTEX.y += sin(t * 5.1 + rnd * 80.0) * 0.008 * a;
	if (street.z > 0.05 && rnd > 0.16 && round_light > 0.5) VERTEX = crown; // bare branches in winter
	if (round_light > 0.5) {
		vec3 out_dir = normalize((VERTEX - crown) * vec3(1.0, 1.2, 1.0) + vec3(0.0, 0.25, 0.0));
		NORMAL = normalize(mix(NORMAL, out_dir, 0.82));
		shade = clamp(length((VERTEX - crown) / vec3(1.8, 1.9, 1.8)), 0.0, 1.0);
	} else shade = 1.0;
}

void fragment() {
	vec4 t = texture(albedo_tex, UV);
	ALPHA = t.a;
	ALPHA_SCISSOR_THRESHOLD = 0.42;
	vec3 c = t.rgb * mix(vec3(0.40, 0.50, 0.33), vec3(0.66, 0.62, 0.40), rnd) * mix(0.40, 1.0, shade);
	c = mix(c, vec3(0.42, 0.26, 0.10) * (0.6 + rnd * 3.0), step(0.05, street.z) * round_light);
	ALBEDO = c * mix(1.0, 0.75, street.y);
	ROUGHNESS = mix(0.80, 0.50, street.y);
	SPECULAR = mix(0.12, 0.22, street.y);
	BACKLIGHT = c * vec3(0.90, 1.0, 0.42) * 0.60;
	if (!FRONT_FACING) NORMAL = round_light > 0.5 ? -NORMAL : NORMAL;
	AO = mix(0.45, 1.0, shade);
	AO_LIGHT_AFFECT = 0.25;
}
