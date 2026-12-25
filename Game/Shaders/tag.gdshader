shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Price labels and carton labels: small quads that pick one cell of a drawn sheet.
#include "shelf_light.gdshaderinc"

uniform sampler2D sheet : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 wpos;
varying vec3 wnormal;
varying flat vec4 v_frame;
varying flat int v_kind;

void vertex() {
	// COLOR: the cell on the sheet (x, y, w, h). INSTANCE_CUSTOM as for goods.
	UV = COLOR.xy + UV * COLOR.zw;
	int code = int(INSTANCE_CUSTOM.z + 0.5);
	float turn = float(code & 3) * 1.5707963;
	v_frame = vec4(INSTANCE_CUSTOM.xy, sin(turn), cos(turn));
	v_kind = code >> 2;
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnormal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
	vec4 t = texture(sheet, UV);
	ALBEDO = t.rgb;
	ROUGHNESS = 0.55;
	EMISSION = t.rgb * (shelf_led_at(v_frame, v_kind, wpos, normalize(wnormal)));
}
