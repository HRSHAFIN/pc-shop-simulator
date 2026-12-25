shader_type spatial;
render_mode unshaded, shadows_disabled;
// The groove under a counter top: an LED strip hides behind the edge, and only its light runs down the panel. A visible strip would be
// thinner than a pixel from most places and break into flickering dashes.
#include "shelf_light.gdshaderinc"
uniform float top = 0.98; // underside of the counter top
varying vec3 at;
varying vec2 unit;

void vertex() {
	at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	unit = MODEL_MATRIX[3].xz;
}

void fragment() {
	float down = max(0.0, top - at.y) / 0.040;
	float light = 0.12 + 0.88 / (1.0 + 7.0 * down * down);
	vec3 white = vec3(1.0, 0.78, 0.54) * 0.95;
	ALBEDO = mix(white, party_colour(shelf_party.x + (unit.x + unit.y * 1.7) * 0.055 + at.y * 0.10) * 2.2, shelf_party.w) * light * shelf_leds + vec3(0.02);
}
