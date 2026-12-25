shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// The street floor: slabs on both sides, small setts in the driving lane, asphalt in the cross streets; puddles, drops and snow.
#include "street.gdshaderinc"
uniform sampler2D slab_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D slab_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D slab_r : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D sett_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D sett_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D sett_r : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D road_c : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D road_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D road_r : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wpos;

void vertex() { wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; TANGENT = vec3(1.0, 0.0, 0.0); BINORMAL = vec3(0.0, 0.0, -1.0); }

void fragment() {
	vec2 p = wpos.xz;
	float w = fwidth(p.y) + 0.004;
	float lane = smoothstep(4.0 - w, 4.0 + w, p.y) * smoothstep(7.6 + w, 7.6 - w, p.y);
	float line = max(smoothstep(0.15 + w, 0.15 - w, abs(p.y - 4.0)), smoothstep(0.15 + w, 0.15 - w, abs(p.y - 7.6)));
	float cross_street = smoothstep(33.8, 34.0, abs(p.x));
	vec3 c = texture(slab_c, p / 2.6).rgb * vec3(0.93, 0.92, 0.90), n = texture(slab_n, p / 2.6).rgb;
	float r = texture(slab_r, p / 2.6).r;
	vec2 q = p / 1.9;
	c = mix(c, texture(sett_c, q).rgb * vec3(1.02, 0.98, 0.94), lane); n = mix(n, texture(sett_n, q).rgb, lane); r = mix(r, texture(sett_r, q).r, lane);
	q = p / 3.4;
	c = mix(c, texture(road_c, q).rgb * 0.62, cross_street); n = mix(n, texture(road_n, q).rgb, cross_street); r = mix(r, texture(road_r, q).r, cross_street);
	line *= 1.0 - cross_street;
	// Along the houses of the cross streets: a strip of pavement behind a kerb, and parking bays in front of it.
	float ax = abs(p.x), fx = fwidth(p.x) + 0.004, walk = smoothstep(42.62 - fx, 42.62 + fx, ax);
	c = mix(c, texture(slab_c, p.yx / 2.6).rgb * vec3(0.90, 0.89, 0.87), walk); n = mix(n, texture(slab_n, p.yx / 2.6).rgb, walk); r = mix(r, texture(slab_r, p.yx / 2.6).r, walk);
	c = mix(c, vec3(0.34, 0.335, 0.325), smoothstep(0.08 + fx, 0.08 - fx, abs(ax - 42.66)));
	float bay = abs(fract((p.y + 8.2) / 6.4 + 0.5) - 0.5) * 6.4;
	float paint = max(smoothstep(0.055 + w, 0.055 - w, bay) * smoothstep(40.05 - fx, 40.05 + fx, ax) * (1.0 - walk), smoothstep(0.055 + fx, 0.055 - fx, abs(ax - 40.1)) * smoothstep(1.05 + w, 1.05 - w, bay));
	paint *= mix(0.35, 0.95, smoothstep(0.25, 0.55, texture(noise, p * 0.55).g)) * (1.0 - 0.5 * smoothstep(0.62, 0.85, texture(noise, p * 1.7).r));
	c = mix(c, vec3(0.70, 0.69, 0.66), paint); n = mix(n, vec3(0.5, 0.5, 1.0), paint * 0.5); r = mix(r, 0.55, paint);
	float joint = smoothstep(0.012 + w, 0.012 - w, abs(fract(p.x) - 0.5));
	c = mix(c, vec3(0.30, 0.295, 0.285) * mix(0.9, 1.1, hash1(vec2(floor(p.x + 0.5), step(6.0, p.y)))) * (1.0 - joint * 0.5), line); n = mix(n, vec3(0.5, 0.5, 1.0), line * 0.8); r = mix(r, 0.75, line);
	float wide = texture(noise, p * 0.031).b, fine = texture(noise, p * 0.17).g, dots = texture(noise, p * 0.9 + 0.3).r;
	c *= mix(0.80, 1.10, wide) * mix(0.90, 1.06, fine) * mix(1.0, 0.80, smoothstep(0.80, 0.88, dots) * 0.7);
	// Water stays in the low places and along the gutters.
	float low = texture(noise, p * 0.052 + 0.21).b * 0.92 + fine * 0.08 + line * 0.07;
	float puddle = smoothstep(0.0, 0.16, low - mix(1.02, 0.58, street.y)) * smoothstep(0.35, 0.6, street.y);
	c *= mix(1.0, mix(0.56, 0.42, puddle), street.y);
	r = mix(mix(r, 0.24, street.y * 0.85), 0.03, puddle);
	vec2 ring = rings(p, street.x) * street2.x;
	n = mix(n, vec3(0.5, 0.5, 1.0), puddle * 0.92);
	n.xy += ring * mix(0.04, 0.16, puddle) * smoothstep(16.0, 4.0, length(p - CAMERA_POSITION_WORLD.xz));
	// Snow, with trodden paths where people walk.
	float path = max(smoothstep(1.7, 0.6, abs(p.y - 2.3)), smoothstep(1.5, 0.5, abs(p.y - 11.6))) * 0.42 + lane * 0.25;
	float snow = street.z * smoothstep(0.34, 0.62, 1.0 - path * 1.05 - (1.0 - street.z) * 0.6 + (fine - 0.5) * 0.42 + (wide - 0.5) * 0.18);
	float slush = street.z * path * (1.0 - snow);
	c = mix(c, vec3(0.56, 0.57, 0.60), slush * 0.72);
	c = mix(c, vec3(0.82, 0.86, 0.92) * mix(0.93, 1.03, dots), snow);
	ALBEDO = c;
	ROUGHNESS = mix(r, 0.68, snow);
	SPECULAR = mix(0.5, 0.35, snow);
	NORMAL_MAP = vec3(n.xy + (vec2(fine, texture(noise, p * 0.17 + 0.5).g) - 0.5) * snow * 0.35, n.z);
	NORMAL_MAP_DEPTH = 1.0;
	AO = mix(0.70, 1.0, smoothstep(0.0, 1.6, min(p.y, 16.0 - p.y)));
	AO_LIGHT_AFFECT = 0.0;
}
