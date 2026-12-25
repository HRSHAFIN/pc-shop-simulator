shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Every retail box in the shop. One bevelled unit box is drawn many times; the size, printed sheet and shelf light come with each copy.
#include "shelf_light.gdshaderinc"

uniform sampler2DArray sheets : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
// Three round pictures side by side: opened, refurbished, used.
uniform sampler2D stickers : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float bevel = 0.0016;
varying flat vec3 v_size;
varying flat int v_layer;
varying flat vec4 v_frame;
varying flat int v_kind;
varying flat float v_worn;
varying flat float v_used;
varying vec3 v_face;
varying vec3 wpos;
varying vec3 wnormal;

void vertex() {
	// COLOR: width, height, depth, layer. INSTANCE_CUSTOM: shelf x, z, turn + 4 * kind, 1 for a damaged box plus 2 for an opened, 4 for a refurbished, 6 for a used one.
	v_size = COLOR.rgb;
	v_layer = int(COLOR.a + 0.5);
	int code = int(INSTANCE_CUSTOM.z + 0.5);
	float turn = float(code & 3) * 1.5707963;
	v_frame = vec4(INSTANCE_CUSTOM.xy, sin(turn), cos(turn));
	v_kind = code >> 2;
	v_used = floor(INSTANCE_CUSTOM.w * 0.5 + 0.01);
	v_worn = INSTANCE_CUSTOM.w - 2.0 * v_used;
	v_face = NORMAL;
	vec3 s = sign(VERTEX);
	float b = min(bevel, min(v_size.x, min(v_size.y, v_size.z)) * 0.12);
	VERTEX = s * (v_size * 0.5 - (vec3(1.0) - abs(NORMAL)) * b);
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnormal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
	ALBEDO = texture(sheets, vec3(UV, float(v_layer))).rgb;
	ROUGHNESS = 0.40;
	SPECULAR = 0.5;
	if (v_worn > 0.5) { ALBEDO *= 0.82 + 0.18 * step(0.35, fract((UV.x * 1.7 + UV.y) * 3.0)); ROUGHNESS = 0.6; }
	// Goods that are not new wear a round sticker near the upper right corner of the front and the back, put on by hand and never quite straight.
	float wide = clamp(min(v_size.x, v_size.y) * 0.40, 0.024, 0.075);
	vec2 q = (UV / 0.75 * v_size.xy - vec2(v_size.x - wide * 0.64, wide * 0.64)) / wide;
	float lean = 0.16 * sin(v_frame.x * 7.0 + float(v_layer)) + 0.12;
	q = vec2(cos(lean) * q.x + sin(lean) * q.y, cos(lean) * q.y - sin(lean) * q.x) + 0.5;
	vec2 qx = dFdx(q), qy = dFdy(q);
	if (v_used > 0.5 && abs(v_face.z) > 0.9) {
		vec4 st = textureGrad(stickers, vec2((clamp(q.x, 0.0, 1.0) + v_used - 1.0) / 3.0, clamp(q.y, 0.0, 1.0)), qx / vec2(3.0, 1.0), qy / vec2(3.0, 1.0));
		st.a *= 1.0 - smoothstep(0.485, 0.5, length(q - 0.5)); // seen small, the rim of the round picture must not run on across the box
		ALBEDO = mix(ALBEDO, st.rgb, st.a);
		ROUGHNESS = mix(ROUGHNESS, 0.32, st.a);
	}
	EMISSION = ALBEDO * shelf_led_at(v_frame, v_kind, wpos, normalize(wnormal));
}
