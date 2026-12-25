shader_type spatial;
render_mode unshaded, shadows_disabled;
// The LED strips in shelves and counters. Without power they are dark; on a gaming evening they take on the colours of the light they give.
// They are about 10 mm high. Where that is less than two or three pixels, a bright line breaks into flickering dashes, so it fades before.
#include "shelf_light.gdshaderinc"
varying vec3 at;
varying vec2 unit;
varying float fine;

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	unit = MODEL_MATRIX[3].xz;
	float away = max(0.05, -(MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).z);
	fine = smoothstep(1.2, 3.5, 0.010 * 0.5 * VIEWPORT_SIZE.y * abs(PROJECTION_MATRIX[1][1]) / away);
}

void fragment() {
	vec3 white = vec3(1.0, 0.847, 0.638) * 1.25;
	vec3 lit = mix(white, party_colour(shelf_party.x + (unit.x + unit.y * 1.7) * 0.055 + at.y * 0.10) * 3.2, shelf_party.w) * shelf_leds;
	ALBEDO = lit * mix(0.05, 1.0, fine) + vec3(0.02);
}
