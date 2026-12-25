shader_type spatial;
render_mode cull_disabled, blend_mix, depth_draw_never, diffuse_burley, specular_schlick_ggx;
// The see-through ends of hair, drawn over the solid part and only from near.

uniform sampler2D color_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;

void vertex() {
	if (length((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz) > 7.0) VERTEX = vec3(0.0);
}

void fragment() {
	vec4 t = texture(color_map, UV);
	if (t.a > 0.5 || t.a < 0.03) discard;
	if (!FRONT_FACING) NORMAL = -NORMAL;
	ALBEDO = t.rgb * mix(0.30, 1.12, COLOR.r);
	ROUGHNESS = 0.74;
	SPECULAR = 0.10;
	ALPHA = t.a * 1.6;
}
