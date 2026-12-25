shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// A strip of paper that grows out of the receipt printer and curls backwards. It is printed on the side that faces the cashier.
uniform sampler2D slip : source_color, filter_linear, repeat_disable;
// Length of the whole picture in metres.
uniform float tall = 0.19;
uniform float curl = 5.5;
// How much paper has come out, and whether there is print on it.
instance uniform float fed = 0.007;
instance uniform float printed : hint_range(0.0, 1.0) = 0.0;
varying vec3 face;
varying float down;

void vertex() {
	float s = UV.y * fed, a0 = 0.10, a = a0 + s * curl;
	VERTEX = vec3(VERTEX.x, (sin(a) - sin(a0)) / curl, (cos(a0) - cos(a)) / curl);
	NORMAL = vec3(0.0, sin(a), -cos(a));
	TANGENT = vec3(1.0, 0.0, 0.0);
	BINORMAL = vec3(0.0, cos(a), sin(a));
	face = (MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	down = fed - s;
}

void fragment() {
	bool front = dot(face, VIEW) > 0.0;
	NORMAL = normalize(front ? face : -face);
	vec3 paper = vec3(0.86, 0.85, 0.80);
	if (front && printed > 0.5) {
		// The print is much finer than the pixels of the screen: take the average over each of them.
		vec2 uv = vec2(UV.x, down / tall), dx = dFdx(uv), dy = dFdy(uv);
		vec3 sum = vec3(0.0);
		for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) sum += texture(slip, uv + dx * (float(i) - 1.5) * 0.25 + dy * (float(j) - 1.5) * 0.25).rgb;
		paper = sum / 16.0;
	}
	ALBEDO = paper;
	ROUGHNESS = 0.55;
	SPECULAR = 0.35;
	// Thin paper lets a little light through.
	BACKLIGHT = vec3(0.16, 0.15, 0.13);
}
