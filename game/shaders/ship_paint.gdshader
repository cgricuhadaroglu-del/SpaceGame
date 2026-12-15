// İç oda ve koridor katmanı (ışıksız) için boya dokusu (v0.70). Ayrıntı: paint.gdshaderinc.
shader_type canvas_item;
render_mode unshaded;

uniform float paint_k = 0.0;
uniform float paint_unit = 32.0;
#include "res://shaders/paint.gdshaderinc"
varying vec2 lp;

void vertex() {
	lp = VERTEX / paint_unit;
}

void fragment() {
	vec4 c = texture(TEXTURE, UV) * COLOR;
	c.rgb = paint_apply(c.rgb, lp, paint_k, max(fwidth(lp.x), fwidth(lp.y)));
	COLOR = c;
}
