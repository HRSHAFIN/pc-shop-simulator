shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// The solid part of hair cards. Their normals follow the head, not the card, and the vertex colour darkens the roots.

uniform sampler2D color_map : source_color, filter_linear_mipmap_anisotropic, repeat_disable;

void fragment() {
	vec4 t = texture(color_map, UV);
	if (!FRONT_FACING) NORMAL = -NORMAL;
	ALBEDO = t.rgb * mix(0.30, 1.12, COLOR.r);
	AO = mix(0.4, 1.0, COLOR.r);
	ROUGHNESS = 0.74;
	SPECULAR = 0.16;
	// Smaller pictures blur the strands away: keep them as dense from far as from near.
	vec2 px = UV * vec2(textureSize(color_map, 0));
	float level = max(0.0, 0.5 * log2(max(dot(dFdx(px), dFdx(px)), dot(dFdy(px), dFdy(px)))));
	ALPHA = t.a * (1.0 + level * 0.3);
	ALPHA_SCISSOR_THRESHOLD = 0.5;
}
