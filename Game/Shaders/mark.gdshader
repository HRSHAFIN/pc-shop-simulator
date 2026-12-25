shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Marks what the player looks at or is about to place: a light box with bright edges.
uniform vec4 tint : source_color = vec4(0.12, 0.76, 0.69, 1.0);
uniform float fill = 0.10;
instance uniform vec3 size = vec3(1.0);
varying vec3 at;
varying vec3 nor;

void vertex() { at = VERTEX; nor = NORMAL; }

void fragment() {
	vec3 edge = (vec3(0.5) - abs(at)) * size;
	vec3 an = abs(nor);
	float e = an.x > 0.5 ? min(edge.y, edge.z) : an.y > 0.5 ? min(edge.x, edge.z) : min(edge.x, edge.y);
	float w = fwidth(e) * 1.2 + 0.0025;
	ALBEDO = tint.rgb * 1.5;
	ALPHA = tint.a * max(fill, (1.0 - smoothstep(w * 0.6, w * 1.4, e)) * 0.85);
}
